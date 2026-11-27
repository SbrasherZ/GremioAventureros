using System.Collections;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

// The spell caster's combat stance and gestures on a body with clips: stance, wound up, the effect, following through; three views.
public class CasterGestureGalleryTests
{
    const float Dt = 1f / 60f;
    const int W = 360, H = 480;
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "combat"));
    readonly System.Collections.Generic.List<string> problems = new System.Collections.Generic.List<string>();

    [UnityTest, Timeout(300000)]
    public IEnumerator CasterStanceAndGesturesOnBothSexes()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * 0.01f;
        floor.transform.localScale = new Vector3(14, 0.02f, 14);
        var light = new GameObject("QA light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(40, 160, 0);
        Time.captureDeltaTime = Dt;
        try
        {
            foreach (var gender in new[] { Gender.Male, Gender.Female })
                foreach (var take in new[] { FigureClips.CastTake.Palm, FigureClips.CastTake.Heavy, FigureClips.CastTake.Down })
                    foreach (int focus in new[] { 0, 1 })
                        yield return CaptureCast(gender, take, focus);
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(floor);
            Object.Destroy(light.gameObject);
        }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // A gesture covers only the trunk and arms: whatever lets go of the stance under it, the body must not sink to its hips.
    [UnityTest]
    public IEnumerator CastingInAFightingPoseKeepsTheBodyStanding()
    {
        var a = new Adventurer("Caster", Rank.C) { Class = AdventurerClass.Sorcerer, Gender = Gender.Female };
        var go = new GameObject("Caster");
        go.transform.position = Stage;
        var figure = AdventurerFigure.Create(go.transform, a);
        Time.captureDeltaTime = Dt;
        try
        {
            figure.FaceNow(0f);
            figure.SetCombatStance(true);
            for (int i = 0; i < 150; i++) { figure.Tick(Dt, null, false); yield return null; }
            var hips = go.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            figure.Cast(FigureClips.CastTake.Palm, 0.8f, 0.5f, Element.Fire);
            figure.ArmOverride[0] = new Vector3(-35f, 0f, 14f); // not "free" any more, as in a fight: the stance is released
            float lowest = float.MaxValue;
            for (int i = 0; i < 240; i++)
            {
                figure.Tick(Dt, null, false);
                yield return null;
                lowest = Mathf.Min(lowest, hips.position.y - Stage.y);
            }
            // The figure's origin is about a metre above its soles: standing hips sit near it, sunk ones a metre lower.
            Assert.Greater(lowest, -0.5f, "the hips stay up through the whole gesture and its fade");
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(go);
        }
    }

    IEnumerator CaptureCast(Gender gender, FigureClips.CastTake take, int focus)
    {
        var a = new Adventurer("Caster", Rank.C) { Class = AdventurerClass.Sorcerer, Gender = gender };
        var go = new GameObject("Caster");
        go.transform.position = Stage;
        var figure = AdventurerFigure.Create(go.transform, a);
        figure.FaceNow(0f);
        figure.FocusOverride = focus;
        figure.SetCombatStance(true);
        for (int i = 0; i < 150; i++) { figure.Tick(Dt, null, false); yield return null; }
        Assert.AreEqual(FigureClips.CombatCasterStance, figure.Clips.Stance);
        Debug.Log($"[QA] caster {gender}: bounds {BoundsOf(go)}");
        Assert.AreEqual(FigureClips.ClipState.IdleLoop, figure.Clips.State, "the stance's loop should be playing");

        const float Windup = 0.8f, After = 0.5f;
        float[] at = { -1f, Windup - 0.3f, Windup, Windup + 0.15f };   // -1: the stance before casting
        var sheet = new Texture2D(W * 3, H * at.Length, TextureFormat.RGBA32, false);
        float clock = 0f;
        int row = 0;
        foreach (float t in at)
        {
            if (t >= 0f && clock == 0f) { figure.Cast(take, Windup, After, Element.Fire); }
            while (t >= 0f && clock < t) { figure.Tick(Dt, null, false); clock += Dt; yield return null; }
            if (t >= 0f && !figure.Clips.Casting) problems.Add($"{gender} {take}: no gesture playing at {t:0.00}s");
            for (int v = 0; v < 3; v++)
            {
                float yaw = new[] { 0f, 40f, 90f }[v];
                var dir = Quaternion.Euler(0, 180f - yaw, 0) * Vector3.forward;   // the figure faces +Z; the camera looks back at it
                var bounds = new Bounds(go.transform.position + Vector3.up, Vector3.zero);
                foreach (var rend in go.GetComponentsInChildren<Renderer>()) if (!(rend is TextMesh) && !rend.name.Contains("Nombre")) bounds.Encapsulate(rend.bounds);
                var centre = new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * 0.62f, bounds.center.z);
                var image = Render($"{gender}_{take}_{row}_{v}", centre - dir * Mathf.Max(1.6f, bounds.size.y * 1.15f), centre, 26f);
                sheet.SetPixels(v * W, (at.Length - 1 - row) * H, W, H, image.GetPixels());
                Object.Destroy(image);
            }
            row++;
        }
        sheet.Apply();
        File.WriteAllBytes(Path.Combine(Folder, $"13_lanzador_{gender}_{take}_{(focus == 1 ? "orbe" : "libro")}.jpg".ToLowerInvariant()), sheet.EncodeToJPG(88));
        Object.Destroy(sheet);
        Object.Destroy(go);
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    Texture2D Render(string name, Vector3 from, Vector3 lookAt, float fov)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 600;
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
        if (pixels.All(p => p.Equals(pixels[0]))) problems.Add($"{name}: blank image");
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }
}
