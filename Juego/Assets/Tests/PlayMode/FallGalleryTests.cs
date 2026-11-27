using System.Collections;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

// A human fighter of the arena dying, and knocked down and getting up, as the game poses it: a contact sheet and numbered
// frames (herramientas make the video from them) in Logs/screenshots/fall. For review by eye.
public class FallGalleryTests
{
    const float Dt = 1f / 30f;
    const int W = 480, H = 360, FrameStep = 1;
    const float CorpseSeconds = 2.5f, DownSeconds = CombatTuning.HumanDownSeconds, SettleSeconds = 1f, HoldSeconds = 0.5f;
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "fall"));
    static readonly (AdventurerClass cls, int seed)[] Fighters =
        { (AdventurerClass.Knight, 3), (AdventurerClass.Warrior, 4), (AdventurerClass.Thief, 7), (AdventurerClass.Sorcerer, 8) };

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureDeathAndKnockdown()
    {
        Time.timeScale = 1f;
        Directory.CreateDirectory(Folder);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * 0.01f;
        floor.transform.localScale = new Vector3(14, 0.02f, 14);
        var light = new GameObject("QA light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(45, 150, 0);
        Time.captureDeltaTime = Dt;
        try
        {
            foreach (var (cls, seed) in Fighters)
            {
                yield return Capture(cls, seed, EnemyState.Dead, CorpseSeconds);
                yield return Capture(cls, seed, EnemyState.Down, DownSeconds);
            }
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(floor);
            Object.Destroy(light.gameObject);
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator KilledOnTheFloorStaysLying()
    {
        Time.timeScale = 1f;
        var spec = new EnemySpec
        {
            Species = Species.Goblin, Weapon = DuelRules.Style(AdventurerClass.Warrior), Seed = 4,
            Duelist = new Duelist { Class = AdventurerClass.Warrior },
        };
        var root = new GameObject("Fighter");
        root.transform.position = Stage;
        var body = (GoblinBody)EnemyBody.Create(root.transform, spec);
        var face = Stage + Vector3.forward * 4f;
        var head = root.GetComponentInChildren<HumanBody>().Bone("Head");
        const float Step = 1f / 30f, Lying = 0.2f; // of the knockdown: down and not yet rising
        for (float t = 0f; t < Lying; t += Step / CombatTuning.HumanDownSeconds)
        {
            body.Pose(null, EnemyState.Down, t, Step, face);
            yield return null;
        }
        for (float t = 0f; t < 0.5f; t += Step)
        {
            body.Pose(null, EnemyState.Dead, t / CorpseSeconds, Step, face);
            yield return null;
            Assert.Less(head.position.y - Stage.y, 0.5f, "should not stand up to die again");
        }
        Object.Destroy(root);
    }

    IEnumerator Capture(AdventurerClass cls, int seed, EnemyState state, float length)
    {
        var spec = new EnemySpec
        {
            Species = Species.Goblin, Weapon = DuelRules.Style(cls), Seed = seed,
            Duelist = new Duelist { Class = cls },
        };
        var root = new GameObject("Fighter");
        root.transform.position = Stage;
        var body = (GoblinBody)EnemyBody.Create(root.transform, spec);
        var face = Stage + Vector3.forward * 4f;
        body.Pose(null, EnemyState.Engage, 0f, 0f, face);
        for (float t = 0f; t < SettleSeconds; t += Dt) { body.Pose(null, EnemyState.Engage, 0f, Dt, face); yield return null; }

        string name = $"{cls}_{state}";
        string frames = Path.Combine(Folder, name);
        if (Directory.Exists(frames)) Directory.Delete(frames, true);
        Directory.CreateDirectory(frames);
        int count = Mathf.RoundToInt((length + HoldSeconds) / Dt);
        int[] sheetAt = state == EnemyState.Dead
            ? new[] { 0, 4, 9, 14, 20, 27, 40, count - 1 }
            : new[] { 4, 18, 36, 48, 62, 74, 88, count - 1 };
        var sheet = new Texture2D(W * 4, H * 2, TextureFormat.RGBA32, false);
        float lowestToe = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            float time = i * Dt;
            if (time < length) body.Pose(null, state, time / length, Dt, face);
            else body.Pose(null, state == EnemyState.Dead ? state : EnemyState.Engage, state == EnemyState.Dead ? 1f : 0f, Dt, face);
            yield return null; // renders the frame just completed (WaitForEndOfFrame never resumes in a batch run)
            foreach (var toe in new[] { "LeftToes", "RightToes" })
                lowestToe = Mathf.Min(lowestToe, root.GetComponentInChildren<HumanBody>().Bone(toe).position.y - Stage.y);
            if (i % FrameStep != 0) continue;
            // Seen from the figure's front right, low enough to judge the floor contact.
            var image = Render(Stage + new Vector3(3.6f, 1.7f, 1.5f), Stage + new Vector3(0f, 0.75f, -0.35f), 40f);
            File.WriteAllBytes(Path.Combine(frames, $"f{i + 1:0000}.png"), image.EncodeToPNG());
            int cell = System.Array.IndexOf(sheetAt, i);
            if (cell >= 0) sheet.SetPixels(cell % 4 * W, (1 - cell / 4) * H, W, H, image.GetPixels());
            Object.Destroy(image);
        }
        Debug.Log($"[QA] {name} lowest toe joint {lowestToe * 100f:0.0} cm");
        Assert.Greater(lowestToe, 0f, $"{name}: a foot went into the floor");
        if (state == EnemyState.Dead)
        {
            // Lying: seen from the side at floor height, and how far under the floor each mesh reaches.
            var close = Render(Stage + new Vector3(3.2f, 0.35f, -0.4f), Stage + new Vector3(0f, 0.2f, -0.4f), 36f);
            File.WriteAllBytes(Path.Combine(Folder, name + "_lado.jpg"), close.EncodeToJPG(90));
            Object.Destroy(close);
            var above = Render(Stage + new Vector3(0.6f, 3.6f, -0.45f), Stage + new Vector3(0f, 0f, -0.45f), 40f);
            File.WriteAllBytes(Path.Combine(Folder, name + "_arriba.jpg"), above.EncodeToJPG(90));
            Object.Destroy(above);
            Debug.Log($"[QA] {name} under the floor (cm): {UnderFloor(root)}");
            foreach (var held in body.Figure.Held)
                foreach (var r in held.GetComponentsInChildren<Renderer>())
                    Debug.Log($"[QA] {name} held {held.name}/{r.name} centre {r.bounds.center - Stage} size {r.bounds.size}");
        }
        var head = root.GetComponentInChildren<HumanBody>().Bone("Head");
        if (state == EnemyState.Dead)
        {
            Assert.Less(head.position.y - Stage.y, 0.4f, $"{name}: the head should end on the floor");
            // A revived companion is posed with no time passing: standing at once, the take let go.
            body.Pose(null, EnemyState.Engage, 0f, 0f, face);
            yield return null;
        }
        Assert.IsFalse(body.Figure.Clips.Falling, $"{name}: the fall take should be released");
        Assert.Greater(head.position.y - Stage.y, 1f, $"{name}: should be standing again");

        sheet.Apply();
        File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), sheet.EncodeToJPG(90));
        Object.Destroy(sheet);
        Object.Destroy(root);
        yield return null;
    }

    static string UnderFloor(GameObject root)
    {
        var under = new System.Collections.Generic.List<string>();
        var baked = new Mesh();
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            Mesh mesh = null;
            if (r is SkinnedMeshRenderer skin) { skin.BakeMesh(baked, true); mesh = baked; }
            else if (r.TryGetComponent<MeshFilter>(out var filter)) mesh = filter.sharedMesh;
            if (mesh == null || !r.enabled || r.GetComponent<TextMesh>()) continue;
            var vertices = mesh.vertices;
            if (vertices.Length == 0) continue;
            float lowest = vertices.Min(v => r.transform.TransformPoint(v).y) - Stage.y;
            if (lowest < -0.01f) under.Add($"{r.name} {-lowest * 100f:0}");
        }
        Object.Destroy(baked);
        return under.Count == 0 ? "nothing" : string.Join(", ", under);
    }

    static Texture2D Render(Vector3 from, Vector3 lookAt, float fov)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.1f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.2f, 0.21f, 0.24f);
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }
        var image = new Texture2D(W, H, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        var pixels = image.GetPixels32();
        Assert.IsFalse(pixels.All(p => p.Equals(pixels[0])), "blank image");
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }
}
