using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;

// Round pictures of people for the HUD. Each is taken once from the figure itself: a camera before its face sees only that
// figure (its renderers change layer for one frame) with a light of its own, so a dark cave gives the same picture as the hall.
public sealed class HudFaces : MonoBehaviour
{
    const int Size = 128, FaceLayer = 30;
    const float Distance = 1.15f, Fov = 17f, AboveHeadBone = 0.075f, CopyDepth = 700f;

    static HudFaces instance;
    static readonly Dictionary<object, Texture2D> taken = new Dictionary<object, Texture2D>(); // by figure: two people may share a name
    static string playerKey;
    static int playerHash; // of the look: another face, another picture
    static readonly HashSet<object> asked = new HashSet<object>();

    readonly Queue<(object key, AdventurerFigure figure, System.Func<Transform, AdventurerFigure> make)> waiting = new Queue<(object, AdventurerFigure, System.Func<Transform, AdventurerFigure>)>();
    readonly List<(GameObject go, int layer)> moved = new List<(GameObject, int)>();
    Camera cam;
    Light key;
    RenderTexture target;
    object current;
    GameObject copy; // a figure made only for its picture

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget()
    {
        instance = null;
        taken.Clear();
        asked.Clear();
    }

    // The picture, or null while it is not taken.
    public static Texture Of(AdventurerFigure figure)
    {
        if (!figure) return null;
        if (taken.TryGetValue(figure, out var tex) && tex) return tex;
        if (figure.Human != null) Ask(figure, figure, null);
        return null;
    }

    // The player's own: from a copy of the body, as the one on the scene has its head hidden from the camera.
    public static Texture OfPlayer(CharacterLook look, BossGear gear, AdventurerClass? cls)
    {
        int hash = look.Female ? 1 : 2;
        if (look.Values != null) foreach (var v in look.Values) hash ^= (v.Key, v.Value).GetHashCode();
        if (playerKey == null || hash != playerHash) { playerHash = hash; playerKey = "\0" + hash; }
        string who = playerKey;
        if (taken.TryGetValue(who, out var tex) && tex) return tex;
        Ask(who, null, root => GuildBootstrap.BuildBossCombatFigure(root, look, gear, hideHelmet: true, cls));
        return null;
    }

    static void Ask(object who, AdventurerFigure figure, System.Func<Transform, AdventurerFigure> make)
    {
        if (!Application.isPlaying) return;
        if (!instance)
        {
            instance = new GameObject("RetratosHud").AddComponent<HudFaces>();
            asked.Clear(); // another scene, other figures
            foreach (var old in taken.Values) if (old) Destroy(old);
            taken.Clear();
        }
        if (asked.Add(who)) instance.waiting.Enqueue((who, figure, make));
    }

    void Awake()
    {
        target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { name = "Retrato" };
        cam = new GameObject("RetratoCamara").AddComponent<Camera>();
        cam.transform.SetParent(transform, false);
        cam.enabled = false;
        cam.targetTexture = target;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.27f, 0.47f);
        cam.fieldOfView = Fov;
        cam.nearClipPlane = 0.2f;
        cam.farClipPlane = 2.2f;
        cam.cullingMask = 1 << FaceLayer;
        key = new GameObject("RetratoLuz", typeof(StageLight)).AddComponent<Light>();
        key.transform.SetParent(cam.transform, false);
        key.transform.localPosition = new Vector3(0.45f, 0.4f, 0f);
        key.type = LightType.Point;
        key.range = 4f;
        key.intensity = 1.6f;
        key.shadows = LightShadows.None;
        key.enabled = false;
        RenderPipelineManager.beginCameraRendering += Before;
        RenderPipelineManager.endCameraRendering += After;
    }

    void Before(ScriptableRenderContext _, Camera c) { if (key) key.enabled = c == cam; }
    void After(ScriptableRenderContext _, Camera c) { if (key && c == cam) key.enabled = false; }

    // After the poses of the frame; the picture asked for in one frame is read in the next.
    void LateUpdate()
    {
        if (current != null) Keep();
        while (current == null && waiting.Count > 0)
        {
            var (who, figure, make) = waiting.Dequeue();
            if (make != null)
            {
                copy = new GameObject("RetratoCopia");
                copy.transform.position = Vector3.down * CopyDepth;
                figure = make(copy.transform);
            }
            var head = figure && figure.gameObject.activeInHierarchy ? figure.Human?.Bone("Head") : null;
            if (!head) { asked.Remove(who); if (copy) Destroy(copy); continue; }
            current = who;
            if (figure.SimpleLod) figure.SetLod(false); // far away it is a plain silhouette; its owner puts it back next frame
            foreach (var r in figure.GetComponentsInChildren<Renderer>())
            {
                moved.Add((r.gameObject, r.gameObject.layer));
                r.gameObject.layer = FaceLayer;
            }
            // From the eyes: walking or turning, the figure's own forward is not where the face looks.
            Transform left = figure.Human.Bone("LeftEye"), right = figure.Human.Bone("RightEye");
            var front = left && right ? Vector3.Cross(right.position - left.position, Vector3.up).normalized : figure.transform.forward;
            var at = head.position + Vector3.up * AboveHeadBone;
            var from = at + Quaternion.AngleAxis(-14f, Vector3.up) * front * Distance;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            cam.enabled = true;
        }
    }

    void Keep()
    {
        cam.enabled = false;
        foreach (var (go, layer) in moved) if (go) go.layer = layer;
        moved.Clear();
        if (copy) Destroy(copy);
        copy = null;
        var prev = RenderTexture.active;
        RenderTexture.active = target;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        RenderTexture.active = prev;
        var px = tex.GetPixels32();
        float c = (Size - 1) * 0.5f, edge = Size * 0.5f - 0.5f;
        for (int i = 0; i < px.Length; i++)
        {
            float dx = i % Size - c, dy = i / Size - c;
            px[i].a = (byte)(255f * Mathf.Clamp01(edge - Mathf.Sqrt(dx * dx + dy * dy)));
        }
        tex.SetPixels32(px);
        tex.Apply();
        taken[current] = tex;
        current = null;
    }

    void OnDestroy()
    {
        RenderPipelineManager.beginCameraRendering -= Before;
        RenderPipelineManager.endCameraRendering -= After;
        if (target) { target.Release(); Destroy(target); }
    }
}
