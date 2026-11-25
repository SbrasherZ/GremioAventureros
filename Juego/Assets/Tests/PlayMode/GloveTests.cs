using System.Collections;
using System.Collections.Generic;
using System.IO;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Civil gloves on HumanBody (HumanBody.Gloves): every catalogue glove builds its arm meshes with the parts it
// asks for, the finger loop stays on the middle finger, one-arm and mixed options; gallery sheets.
public class GloveTests
{
    const float StageHeightY = 400f; // elevated stage, as in StockingTests
    const int PanelWidth = 480;
    const int PanelHeight = 400;
    const int PanelsPerRow = 4;
    const float ArmShotDist = 1.05f; // whole-arm camera distance (m)
    const float ArmShotFov = 40f; // shoulder to fingertips in frame (deg)
    const float ArmShotLift = 0.45f; // camera share above the arm: the back of the hand faces up in the bind pose
    const float HandShotDist = 0.6f; // hand close-up camera distance (m; the camera near plane is 0.3 m)
    const float HandShotFov = 20f;
    const float DetailShotDist = 0.5f; // finger loop and studs up close (m)
    const float DetailShotFov = 8f;
    const float LoopBoneShare = 0.5f; // a finger-loop vertex must be led by the middle finger's bones at least this much
    const float GroupFlagTolerance = 0.1f;

    static readonly Vector3 Stage = new Vector3(0f, StageHeightY, 0f);
    static readonly Color DefaultHairColor = new Color(0.22f, 0.16f, 0.12f, 1f);
    static readonly Color DefaultEyeColor = new Color(0.32f, 0.22f, 0.14f, 1f);
    static readonly string GalleryFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes"));

    [UnityTest, Timeout(240000)]
    public IEnumerator CatalogPartsAndGallerySheets()
    {
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var panels = new List<Texture2D>();
        var hands = new List<Texture2D>();
        try
        {
            BuildStageAndLights(cleanup);
            var holder = new GameObject("GloveWoman");
            holder.transform.position = Stage;
            holder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            cleanup.Add(holder);
            var body = HumanBody.Create(holder.transform, true);
            body.Apply(new CharacterLook { Female = true }, HumanBody.BaseSkinTone, DefaultHairColor, DefaultEyeColor);
            yield return null;
            yield return null; // a fresh body is not drawn in its first frame after a domain reload

            Vector3 shoulder = body.Bone("LeftUpperArm").position, wrist = body.Bone("LeftHand").position;
            Vector3 knuckle = body.Bone("LeftMiddleProximal").position;
            Vector3 forward = Vector3.ProjectOnPlane(body.Bone("LeftToes").position - body.Bone("LeftFoot").position, Vector3.up).normalized;
            Vector3 armLook = 0.5f * (shoulder + knuckle);
            Vector3 armFrom = armLook + (forward + Vector3.up * ArmShotLift).normalized * ArmShotDist;
            Vector3 handLook = 0.5f * (wrist + knuckle);
            Vector3 handFrom = handLook + (forward * 0.6f + Vector3.up).normalized * HandShotDist;
            body.SetGloves(GloveCatalog.All[0].Look);
            yield return null;
            Object.Destroy(HumanBodyGalleryTests.Shot("guantes_calentar", armFrom, armLook, ArmShotFov, PanelWidth, PanelHeight, problems));

            for (int i = 0; i < GloveCatalog.All.Length; i++)
            {
                var (name, g) = GloveCatalog.All[i];
                body.SetGloves(g);
                yield return null;
                for (int side = 0; side < 2; side++)
                {
                    var smr = body.GlovePartsRenderer(side);
                    if (smr == null) { problems.Add($"{name}: no glove mesh on arm {side}"); continue; }
                    var uv5 = new List<Vector4>();
                    smr.sharedMesh.GetUVs(5, uv5);
                    int Count(float flag) => uv5.FindAll(u => Mathf.Abs(u.w - flag) < GroupFlagTolerance).Count;
                    if (Count(10f) == 0) problems.Add($"{name}: no band on arm {side}");
                    bool metal = g.FingerLoop || g.Rings > 0 || g.Straps > 0 || g.Studs;
                    if (metal != (Count(11f) > 0)) problems.Add($"{name}: {Count(11f)} metal vertices on arm {side}");
                    if ((g.Ruffle || g.Wings) != (Count(12f) > 0)) problems.Add($"{name}: {Count(12f)} trim vertices on arm {side}");
                    if ((g.Straps > 0) != (Count(13f) > 0)) problems.Add($"{name}: {Count(13f)} leather vertices on arm {side}");
                    CheckWinding(name, smr.sharedMesh, uv5, problems);
                    if (g.FingerLoop && g.Rings == 0 && g.Straps == 0 && !g.Studs)
                        CheckLoopOnMiddleFinger(name, smr, side, problems);
                }
                panels.Add(HumanBodyGalleryTests.Shot($"guantes_{i}", armFrom, armLook, ArmShotFov, PanelWidth, PanelHeight, problems));
                if (g.Hand != GloveHand.None)
                    hands.Add(HumanBodyGalleryTests.Shot($"guantes_mano_{i}", handFrom, handLook, HandShotFov, PanelWidth, PanelHeight, problems));
                if (g.FingerLoop || g.Studs)
                {
                    Vector3 at = g.Studs ? wrist : body.Bone("LeftMiddleProximal").position;
                    hands.Add(HumanBodyGalleryTests.Shot($"guantes_detalle_{i}", at + (forward * 0.6f + Vector3.up).normalized * DetailShotDist, at, DetailShotFov, PanelWidth, PanelHeight, problems));
                }
            }

            // One arm only, a different glove on each arm, and off again.
            var one = GloveCatalog.All[1].Look;
            one.Sides = StockingSides.LeftOnly;
            body.SetGloves(one);
            yield return null;
            if (body.GlovePartsRenderer(0) == null || body.GlovePartsRenderer(1) != null) problems.Add("left-only glove: wrong arm meshes");
            body.SetGloves(GloveCatalog.All[0].Look, GloveCatalog.All[3].Look);
            yield return null;
            if (body.GlovePartsRenderer(0) == null || body.GlovePartsRenderer(1) == null) problems.Add("mixed gloves: an arm mesh is missing");
            body.SetGloves(GloveLook.None);
            yield return null;
            if (body.GlovePartsRenderer(0) != null || body.GlovePartsRenderer(1) != null) problems.Add("gloves off: arm meshes left behind");

            for (int start = 0, sheet = 1; start < panels.Count; start += PanelsPerRow * 2, sheet++)
                SaveGrid(panels.GetRange(start, Mathf.Min(PanelsPerRow * 2, panels.Count - start)), $"unity_guantes_{sheet}.png");
            SaveGrid(hands, "unity_guantes_manos.png");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var t in panels) Object.Destroy(t);
            foreach (var t in hands) Object.Destroy(t);
            foreach (var o in cleanup) if (o != null) Object.Destroy(o);
        }
    }

    // Every metal vertex of a loop-only glove is skinned mostly to the middle finger.
    static void CheckLoopOnMiddleFinger(string name, SkinnedMeshRenderer smr, int side, List<string> problems)
    {
        var mesh = smr.sharedMesh;
        var uv5 = new List<Vector4>();
        mesh.GetUVs(5, uv5);
        var weights = mesh.boneWeights;
        var bones = smr.bones;
        float Share(BoneWeight w, int i, float wi) => i >= 0 && i < bones.Length && bones[i] != null && bones[i].name.Contains("Middle") ? wi : 0f;
        int off = 0, loop = 0;
        for (int k = 0; k < uv5.Count; k++)
        {
            if (Mathf.Abs(uv5[k].w - 11f) > GroupFlagTolerance) continue;
            loop++;
            var w = weights[k];
            float share = Share(w, w.boneIndex0, w.weight0) + Share(w, w.boneIndex1, w.weight1) + Share(w, w.boneIndex2, w.weight2) + Share(w, w.boneIndex3, w.weight3);
            if (share < LoopBoneShare) off++;
        }
        if (loop == 0 || off > 0) problems.Add($"{name}: finger loop on arm {side} has {off} of {loop} vertices off the middle finger");
    }

    // Each part's triangles face the way its normals point (Unity: clockwise is the front), per flag.
    static void CheckWinding(string name, Mesh mesh, List<Vector4> uv5, List<string> problems)
    {
        var v = mesh.vertices;
        var n = mesh.normals;
        var tris = mesh.triangles;
        var bad = new Dictionary<int, int>();
        var all = new Dictionary<int, int>();
        for (int t = 0; t + 2 < tris.Length; t += 3)
        {
            int a = tris[t], b = tris[t + 1], c = tris[t + 2];
            Vector3 face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (face.sqrMagnitude < 1e-16f) continue;
            int flag = Mathf.RoundToInt(uv5[a].w);
            all[flag] = all.TryGetValue(flag, out int k) ? k + 1 : 1;
            if (Vector3.Dot(face, n[a] + n[b] + n[c]) < 0f) bad[flag] = bad.TryGetValue(flag, out int j) ? j + 1 : 1;
        }
        int flat = 0;
        foreach (var nv in n) if (!(nv.sqrMagnitude > 0.5f)) flat++; // a zero normal turns to NaN in the shader and draws black
        if (flat > 0) problems.Add($"{name}: {flat} vertices without a normal");
        foreach (var kv in bad)
            if (kv.Value * 10 > all[kv.Key]) problems.Add($"{name}: {kv.Value} of {all[kv.Key]} triangles with flag {kv.Key} face against their normals");
    }

    static void SaveGrid(List<Texture2D> panels, string file)
    {
        if (panels.Count == 0) return;
        int cols = Mathf.Min(PanelsPerRow, panels.Count), rows = (panels.Count + PanelsPerRow - 1) / PanelsPerRow;
        var grid = new Texture2D(cols * PanelWidth, rows * PanelHeight, TextureFormat.RGBA32, false);
        var fill = new Color32[grid.width * grid.height];
        grid.SetPixels32(fill);
        for (int i = 0; i < panels.Count; i++)
            grid.SetPixels32((i % PanelsPerRow) * PanelWidth, (rows - 1 - i / PanelsPerRow) * PanelHeight, PanelWidth, PanelHeight, panels[i].GetPixels32());
        grid.Apply();
        File.WriteAllBytes(Path.Combine(GalleryFolder, file), grid.EncodeToPNG());
        Object.Destroy(grid);
    }

    static void BuildStageAndLights(List<Object> cleanup)
    {
        var key = new GameObject("QA Glove Key Light").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 1f;
        key.transform.rotation = Quaternion.Euler(50f, 25f, 0f);
        cleanup.Add(key.gameObject);
        var fill = new GameObject("QA Glove Fill Light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.45f;
        fill.transform.rotation = Quaternion.Euler(22f, 155f, 0f);
        cleanup.Add(fill.gameObject);
    }
}
