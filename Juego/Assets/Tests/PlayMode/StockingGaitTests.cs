using System.Collections;
using System.Collections.Generic;
using System.IO;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Stocking and glove mesh parts on a walking and running figure (the captured clips): contact sheets for a person
// to check that bows, trims, bells, straps, leg plates, finger loops and arm straps stay on the limb.
public class StockingGaitTests
{
    const float Dt = 1f / 60f;
    const int Frames = 5;
    const float FrameStep = 0.11f; // between frames: about one stride over the five (s)
    const float WarmUp = 1.2f; // the clip settles in (s)
    const int PanelWidth = 260;
    const int PanelHeight = 340;
    const float LegLookY = -0.45f; // aim under the figure root (its hips): knees and thighs (m)
    const float ArmLookY = 0.15f; // aim over the hips: hands and forearms (m)
    const float CamDist = 1.7f;
    const float CamFov = 34f;
    const float CamSide = 0.6f; // front three-quarter: side share of the camera direction
    const float BackCamDist = 1.0f; // second camera: from the back three-quarter, closer, at thigh height (m)
    const float BackLookY = -0.3f;

    const float BandOffSkin = 0.025f; // a band vertex this far from every skin vertex has come off the limb (m)
    const float PlateOffSkin = 0.035f; // plates stand 9 mm off and span sparse skin (m)
    const float StretchLimit = 3f; // a part edge may grow to this many times its built length (skin stretches far less)
    const float StretchMinEdge = 0.01f; // edges shorter than this posed are not slivers (m)
    const float PartOffSkin = 0.07f; // bows, bells, wings and ruffles reach a few cm out by design (m)

    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);
    static readonly Color Steel = new Color(0.70f, 0.72f, 0.76f, 1f);
    static readonly string GalleryFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes"));

    // Every vertex of the given part flag must stay near some posed skin vertex: a long spike or a flap means a
    // vertex skinned unlike the skin it was built on.
    static void CheckOffSkin(string what, HumanBody body, SkinnedMeshRenderer part, float flag, float limit, List<string> problems)
    {
        if (part == null) return;
        var skin = new Mesh();
        var baked = new Mesh();
        body.SkinRenderer.BakeMesh(skin, true);
        part.BakeMesh(baked, true);
        var sv = skin.vertices;
        var pv = baked.vertices;
        var uv5 = new List<Vector4>();
        part.sharedMesh.GetUVs(5, uv5);
        var partBind = new List<Vector3>();
        var skinBind = new List<Vector3>();
        part.sharedMesh.GetUVs(4, partBind);
        body.SkinRenderer.sharedMesh.GetUVs(4, skinBind); // bind positions: compare each vertex with its own side's skin only
        Matrix4x4 toSkin = body.SkinRenderer.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
        float worst = 0f;
        int worstIndex = -1;
        for (int i = 0; i < pv.Length; i++)
        {
            if (Mathf.Abs(uv5[i].w - flag) > 0.1f) continue;
            Vector3 p = toSkin.MultiplyPoint3x4(pv[i]);
            float best = float.PositiveInfinity;
            bool right = partBind[i].x > 0f;
            for (int j = 0; j < sv.Length && best > 1e-6f; j++)
                if ((skinBind[j].x > 0f) == right) best = Mathf.Min(best, (sv[j] - p).sqrMagnitude);
            if (best > worst) { worst = best; worstIndex = i; }
        }
        worst = Mathf.Sqrt(worst);
        if (worst > limit)
        {
            var w = part.sharedMesh.boneWeights[worstIndex];
            var bones = part.bones;
            string B(int k, float x) => x > 0.01f && k < bones.Length && bones[k] != null ? $"{bones[k].name} {x:0.00} " : "";
            problems.Add($"{what}: {part.name} vertex {worstIndex} is {worst * 100f:0.0} cm off the skin ({B(w.boneIndex0, w.weight0)}{B(w.boneIndex1, w.weight1)}{B(w.boneIndex2, w.weight2)}{B(w.boneIndex3, w.weight3)})");
        }
        Object.Destroy(skin);
        Object.Destroy(baked);
    }

    // No triangle of a part mesh may stretch far past its built size: a long sliver is a vertex skinned unlike its neighbours.
    static void CheckStretch(string what, SkinnedMeshRenderer part, List<string> problems)
    {
        if (part == null) return;
        var baked = new Mesh();
        part.BakeMesh(baked, true);
        var pv = baked.vertices;
        var bv = part.sharedMesh.vertices;
        var tris = part.sharedMesh.triangles;
        var uv5 = new List<Vector4>();
        part.sharedMesh.GetUVs(5, uv5);
        var weights = part.sharedMesh.boneWeights;
        var bones = part.bones;
        float worst = 0f;
        int wa = -1, wb = -1;
        for (int t = 0; t + 2 < tris.Length; t += 3)
            for (int e = 0; e < 3; e++)
            {
                int a = tris[t + e], b = tris[t + (e + 1) % 3];
                float rest = (bv[a] - bv[b]).magnitude;
                float posed = (pv[a] - pv[b]).magnitude / Mathf.Max(part.transform.lossyScale.x, 1e-6f); // baked with the scale, built without
                if (posed < StretchMinEdge) continue;
                float ratio = posed / Mathf.Max(rest, 1e-4f);
                if (ratio > worst) { worst = ratio; wa = a; wb = b; }
            }
        if (worst > StretchLimit)
        {
            string B(int v)
            {
                var w = weights[v];
                string N(int k, float x) => x > 0.01f && k < bones.Length && bones[k] != null ? $"{bones[k].name} {x:0.00} " : "";
                return $"[flag {uv5[v].w:0} {N(w.boneIndex0, w.weight0)}{N(w.boneIndex1, w.weight1)}{N(w.boneIndex2, w.weight2)}{N(w.boneIndex3, w.weight3)}]";
            }
            problems.Add($"{what}: {part.name} edge {wa}-{wb} stretched x{worst:0.0} {B(wa)} {B(wb)}");
        }
        Object.Destroy(baked);
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator PartsOnWalkAndRunSheets()
    {
        Directory.CreateDirectory(GalleryFolder);
        var problems = new List<string>();
        var light = new GameObject("QA Gait Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(35f, -30f, 0f);
        Time.captureDeltaTime = Dt;
        StockingLook Named(string name) => System.Array.Find(StockingCatalog.All, e => e.Name == name).Look;
        GloveLook Glove(string name) => System.Array.Find(GloveCatalog.All, e => e.Name == name).Look;
        var rows = new (string name, StockingLook legs, bool plates, GloveLook arms, bool armShot)[]
        {
            ("mono", Named("Medias con moño"), false, GloveLook.None, false),
            ("cascabel", Named("Medias con cascabel"), false, GloveLook.None, false),
            ("alas", Named("Medias de alas de murciélago"), false, GloveLook.None, false),
            ("piel", Named("Medias con ribete de piel"), false, GloveLook.None, false),
            ("volante", Named("Medias con volante"), false, GloveLook.None, false),
            ("correa", Named("Medias con correa de muslo"), false, GloveLook.None, false),
            ("placas", Named("Medias de lana"), true, GloveLook.None, false),
            ("guante_red", StockingLook.None, false, Glove("Guantes de red con aro"), true),
            ("guante_cuero", StockingLook.None, false, Glove("Guantes de cuero sin dedos"), true),
            ("guante_alitas", StockingLook.None, false, Glove("Guantes con alitas"), true),
        };
        var paces = new[] { ("caminar", GaitTuning.WalkSpeed, Gait.Walk), ("correr", GaitTuning.StandardSpeed * CombatTuning.RunFactorAtBody, Gait.Run) };
        try
        {
            foreach (var (gait, speed, pace) in paces)
            {
                var sheet = new Texture2D(PanelWidth * Frames * 2, PanelHeight * rows.Length, TextureFormat.RGB24, false);
                for (int r = 0; r < rows.Length; r++)
                {
                    var row = rows[r];
                    var a = new Adventurer("GaitTester", Rank.C) { Class = AdventurerClass.Warrior, Gender = Gender.Female };
                    var go = new GameObject(a.Name);
                    go.transform.position = Stage + Vector3.up;
                    var figure = AdventurerFigure.Create(go.transform, a);
                    figure.FaceNow(0f);
                    figure.Pace = pace;
                    var body = figure.Human;
                    body.SetStocking(row.legs);
                    body.SetLegPlates(row.plates, Steel);
                    body.SetGloves(row.arms);
                    if (row.legs.Color.a > 0.5f && body.StockingRingRenderer == null) problems.Add($"{row.name}: no band ring");
                    if (body.StockingRingRenderer != null)
                    {
                        var ringMesh = body.StockingRingRenderer.sharedMesh;
                        var bind = new List<Vector3>();
                        ringMesh.GetUVs(4, bind);
                        var tris = ringMesh.triangles;
                        int across = 0;
                        for (int k = 0; k + 2 < tris.Length; k += 3)
                            if ((bind[tris[k]].x > 0f) != (bind[tris[k + 1]].x > 0f) || (bind[tris[k]].x > 0f) != (bind[tris[k + 2]].x > 0f)) across++;
                        if (across > 0) problems.Add($"{row.name}: {across} band ring triangles join both legs");
                        int flat = 0;
                        foreach (var nv in ringMesh.normals) if (!(nv.sqrMagnitude > 0.5f)) flat++; // a zero normal is NaN in the outline pass: spikes
                        if (flat > 0) problems.Add($"{row.name}: {flat} band ring vertices without a normal");
                    }
                    if (row.plates && body.LegPlatesRenderer == null) problems.Add($"{row.name}: no leg plates");
                    if (row.arms.Color.a > 0.5f && body.GlovePartsRenderer(0) == null) problems.Add($"{row.name}: no glove mesh");
                    float t = 0f, next = WarmUp;
                    int shot = 0;
                    while (shot < Frames)
                    {
                        go.transform.position += Vector3.forward * (speed * Dt);
                        figure.Tick(Dt, null, false);
                        yield return null;
                        t += Dt;
                        if (t < next) continue;
                        next += FrameStep;
                        CheckOffSkin($"{gait} {row.name} frame {shot}", body, body.StockingRingRenderer, 1f, BandOffSkin, problems);
                        CheckStretch($"{gait} {row.name} frame {shot}", body.StockingRingRenderer, problems);
                        CheckOffSkin($"{gait} {row.name} frame {shot}", body, body.LegPlatesRenderer, 6f, PlateOffSkin, problems);
                        for (float part = 2f; part <= 5f; part++)
                            CheckOffSkin($"{gait} {row.name} frame {shot}", body, body.StockingRingRenderer, part, PartOffSkin, problems);
                        for (int arm = 0; arm < 2; arm++)
                            CheckOffSkin($"{gait} {row.name} frame {shot}", body, body.GlovePartsRenderer(arm), 10f, BandOffSkin, problems);
                        var look = go.transform.position + Vector3.up * (row.armShot ? ArmLookY : LegLookY);
                        var from = look + (Vector3.forward + Vector3.right * CamSide).normalized * CamDist;
                        var image = HumanBodyGalleryTests.Shot($"marcha_{gait}_{row.name}_{shot}", from, look, CamFov, PanelWidth, PanelHeight, problems);
                        sheet.SetPixels(PanelWidth * shot, PanelHeight * (rows.Length - 1 - r), PanelWidth, PanelHeight, image.GetPixels());
                        Object.Destroy(image);
                        var backLook = go.transform.position + Vector3.up * (row.armShot ? ArmLookY : BackLookY);
                        var backFrom = backLook + (-Vector3.forward + Vector3.right).normalized * BackCamDist;
                        image = HumanBodyGalleryTests.Shot($"marcha_{gait}_{row.name}_atras_{shot}", backFrom, backLook, CamFov, PanelWidth, PanelHeight, problems);
                        sheet.SetPixels(PanelWidth * (Frames + shot), PanelHeight * (rows.Length - 1 - r), PanelWidth, PanelHeight, image.GetPixels());
                        Object.Destroy(image);
                        shot++;
                    }
                    Object.Destroy(go);
                    yield return null;
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(GalleryFolder, $"unity_medias_piezas_{gait}.png"), sheet.EncodeToPNG());
                Object.Destroy(sheet);
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(light.gameObject);
        }
    }
}
