using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// A curvy creator body (hips, glutes and thighs at the top of their bars) in each cloth skirt: the skirt's pinned top must sit
// where the renderer's own skinning with the body's shapes puts it, or the hips show through. Saves one sheet: standing and
// running, front / side / 3/4, short skirt then long skirt.
public partial class ArmourGalleryTests
{
    const int CurvySliderMax = 100; // creator bars at the top
    const float SkirtShapeTolerance = 0.002f; // pinned skirt vertices this close (m, median) to the shaped skinning
    const float CurvyRunSeconds = 1.0f; // running before the second row of shots
    static readonly string[] CurvySliders = { "hips", "glutes", "thighs" };
    static readonly string[] CurvyShapes = { "Hips_Wide", "Glutes_Big", "Thighs_Thick" };

    [UnityTest, Timeout(180000)]
    public IEnumerator SkirtsKeepCurvyBodyShapes()
    {
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var report = new StringBuilder();
        var shots = new Texture2D[12];
        Time.captureDeltaTime = SkirtFrameDt;
        try
        {
            BuildStageAndLights(cleanup);
            var mainCamGo = new GameObject("QA Main Camera") { tag = "MainCamera" };
            mainCamGo.AddComponent<Camera>().clearFlags = CameraClearFlags.Skybox;
            cleanup.Add(mainCamGo);
            new SkyPainter().Paint(new Vector3(MiddaySunDirX, MiddaySunDirY, MiddaySunDirZ).normalized, MiddayFraction, Season.Spring,
                SkySeed, ClearCloudCover, ClearRainStrength, false, false, DefaultMoonPhase);

            for (int c = 0; c < SkirtCases.Length; c++)
            {
                var lower = SkirtCases[c].lower;
                CharacterLook look = null;
                for (int n = 0; n < SkirtSeedSearch && look == null; n++)
                {
                    var l = HumanBody.RandomLook(n, true);
                    l.Name = $"Curvas{n}";
                    if (HeavyArmour.LowerFor(SaveFormat.StableHash(l.Name), true) == lower) look = l;
                }
                if (look == null) { problems.Add($"{lower}: no name found"); continue; }
                foreach (var id in CurvySliders) look.Set(id, CurvySliderMax);

                var rootGo = new GameObject($"Curvas_{lower}");
                rootGo.transform.SetPositionAndRotation(Stage + new Vector3(SkirtStartX, KnightRootHeight, 0f), Quaternion.Euler(0f, WalkInitialYaw, 0f));
                cleanup.Add(rootGo);
                var figure = AdventurerFigure.CreatePlayer(rootGo.transform, Attire.Knight, look, new Color(0.93f, 0.78f, 0.66f), new Color(0.3f, 0.2f, 0.15f), Color.blue);
                var body = rootGo.GetComponentInChildren<HumanBody>();
                var armour = rootGo.GetComponentInChildren<HeavyArmour>();
                var cloths = armour != null ? armour.GetComponentsInChildren<Cloth>(true) : new Cloth[0];
                if (cloths.Length != 1) { problems.Add($"{lower}: {cloths.Length} Cloth components"); continue; }
                armour.SetClothActive(true);
                armour.ResetCloth();
                var cloth = cloths[0];
                var smr = cloth.GetComponent<SkinnedMeshRenderer>();

                var skin = body.SkinRenderer;
                var bodyWeights = new List<string>();
                foreach (var shape in CurvyShapes)
                {
                    int i = skin.sharedMesh.GetBlendShapeIndex(shape);
                    bodyWeights.Add($"{shape} {(i >= 0 ? skin.GetBlendShapeWeight(i) : -1f):0}");
                }
                report.AppendLine($"[Curvy] {lower} '{look.Name}': body {string.Join(", ", bodyWeights)}; skirt mesh '{smr.sharedMesh.name}' has {smr.sharedMesh.blendShapeCount} blend shapes");

                float t = 0f;
                for (; t < SkirtSettleSeconds; t += Time.deltaTime)
                {
                    yield return null;
                    figure.Tick(Time.deltaTime, null, false);
                }
                yield return null; // the Cloth now has the last Tick's bones
                var shaped = PinnedError(cloth, HandSkin(smr, true));
                var bare = PinnedError(cloth, HandSkin(smr, false));
                report.AppendLine($"[Curvy] {lower} pinned skirt vertices vs skinning with the renderer's shapes: median {shaped.median * 1000f:0.0} mm, worst {shaped.worst * 1000f:0.0} mm; without shapes: median {bare.median * 1000f:0.0} mm, worst {bare.worst * 1000f:0.0} mm");
                if (!(shaped.median <= SkirtShapeTolerance))
                    problems.Add($"{lower}: pinned skirt top {shaped.median * 1000f:0.0} mm (median) off the shaped body skinning.");

                var p = rootGo.transform.position - Vector3.up * KnightRootHeight;
                ShootRow(shots, c * 2, p, $"curvas_{lower}_quieta", problems);
                for (t = 0f; t < CurvyRunSeconds; t += Time.deltaTime)
                {
                    figure.Tick(Time.deltaTime, null, false);
                    yield return null;
                    rootGo.transform.position += Vector3.right * (SkirtRunSpeed * Time.deltaTime);
                }
                figure.Tick(Time.deltaTime, null, false);
                yield return null;
                ShootRow(shots, c * 2 + 1, rootGo.transform.position - Vector3.up * KnightRootHeight, $"curvas_{lower}_corriendo", problems);
                Object.Destroy(rootGo);
                yield return null;
            }

            var sheet = Grid(shots, 3, 4);
            string sheetPath = Path.Combine(Folder, "unity_faldas_cuerpo_curvo.png");
            File.WriteAllBytes(sheetPath, sheet.EncodeToPNG());
            File.Copy(sheetPath, Path.Combine(GalleryFolder, "unity_faldas_cuerpo_curvo.png"), true);
            Object.Destroy(sheet);
            Debug.Log(report.ToString());
            Assert.IsEmpty(problems, string.Join("\n", problems) + "\n" + report);
        }
        finally
        {
            foreach (var s in shots) if (s != null) Object.Destroy(s);
            Time.captureDeltaTime = 0f;
            CleanupObjects(cleanup);
        }
    }
}
