using System.Collections;
using System.Collections.Generic;
using System.IO;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The school uniform (civil 3D pieces, author 2026-11-25) on women at bust 0 and 100 and on men, worn over and tucked in,
// and on a new adventurer: three pieces each, the skirt on Cloth, the top marking the nipple at its secret share.
// Sheet: docs/galeria/personajes/unity_uniforme.png (rows top to bottom as Cases; front, side, three quarters).
public partial class ArmourGalleryTests
{
    const float UniformSettleSeconds = 1.0f; // standing: the skirt comes to rest before the shots
    static readonly Color UniformSkin = new Color(0.96f, 0.84f, 0.74f);
    static readonly Color UniformHair = new Color(0.25f, 0.16f, 0.1f);
    static readonly Color UniformEyes = new Color(0.3f, 0.45f, 0.7f);

    static readonly (string label, bool female, int chest, bool tucked, bool adventurer)[] UniformCases =
    {
        ("mujer_busto0_afuera", true, 0, false, false),
        ("mujer_busto100_afuera", true, 100, false, false),
        ("mujer_busto100_dentro", true, 100, true, false),
        ("hombre_afuera", false, 50, false, false),
        ("hombre_dentro", false, 50, true, false),
        ("aventurera_nueva", true, 50, false, true),
        ("tunica_mujer_busto0", true, 0, false, false),
        ("tunica_mujer_busto100", true, 100, false, false),
        ("tunica_hombre", false, 50, false, false),
    };

    [UnityTest, Timeout(600000)]
    public IEnumerator SchoolUniformOnWomenAndMen()
    {
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var shots = new Texture2D[UniformCases.Length * 3];
        float projectTimeScale = Time.timeScale;
        Time.timeScale = 1f; // the guild scene open in the editor pauses at its main menu
        try
        {
            BuildStageAndLights(cleanup);
            for (int c = 0; c < UniformCases.Length; c++)
            {
                var (label, female, chest, tucked, adventurer) = UniformCases[c];
                var rootGo = new GameObject("Uniforme_" + label);
                rootGo.transform.SetPositionAndRotation(Stage + new Vector3(0f, KnightRootHeight, 0f), Quaternion.Euler(0f, WalkInitialYaw, 0f));
                cleanup.Add(rootGo);
                AdventurerFigure figure;
                bool robeCase = label.StartsWith("tunica");
                if (adventurer)
                    figure = AdventurerFigure.Create(rootGo.transform, new Adventurer("Alumna nueva", Rank.F) { Class = AdventurerClass.Sorcerer, Gender = Gender.Female });
                else
                {
                    var look = new CharacterLook { Name = "Uniforme " + label, Female = female, Values = new Dictionary<string, int> { { "chest", chest }, { "height", 50 } } };
                    figure = AdventurerFigure.CreatePlayer(rootGo.transform, Attire.Warrior, look, UniformSkin, UniformHair, UniformEyes,
                        robeCase ? (female ? new[] { HeavyArmour.RobePiece, "uniforme_zapatos" } : new[] { HeavyArmour.RobePiece, "uniforme_pantalon", "uniforme_zapatos" })
                        : AdventurerFigure.SchoolUniform(female, tucked));
                }
                var body = rootGo.GetComponentInChildren<HumanBody>();
                var worn = rootGo.GetComponentInChildren<HeavyArmour>();
                if (body == null || worn == null) { problems.Add($"{label}: no body or no uniform."); continue; }
                worn.SetClothActive(true);
                worn.ResetCloth();

                // thick arms do not swell the skirt: it came out through the vest (2026-12-28)
                int arms = body.SkinRenderer.sharedMesh.GetBlendShapeIndex("Arms_Thick"), heavy = body.SkinRenderer.sharedMesh.GetBlendShapeIndex("Weight_Heavy");
                float armsWere = body.SkinRenderer.GetBlendShapeWeight(arms);
                body.SkinRenderer.SetBlendShapeWeight(arms, 60f);
                worn.SyncShapes();
                foreach (var r in worn.Renderers)
                    if (r.name.StartsWith("uniforme_falda") && Mathf.Abs(r.GetBlendShapeWeight(r.sharedMesh.GetBlendShapeIndex("Weight_Heavy")) - body.SkinRenderer.GetBlendShapeWeight(heavy)) > 0.1f)
                        problems.Add($"{label}: thick arms swell the skirt.");
                body.SkinRenderer.SetBlendShapeWeight(arms, armsWere);
                worn.SyncShapes();

                var names = new List<string>();
                foreach (var r in worn.Renderers) names.Add(r.name);
                string sx = female ? "_f" : "_m";
                // the tunic hides the civil top and, on a woman, the skirt; it is two renderers: what hangs (Cloth) and its fitted part
                int pieces = robeCase ? (female ? 3 : 4) : 3;
                if (worn.Renderers.Count != pieces) problems.Add($"{label}: {worn.Renderers.Count} pieces ({string.Join(", ", names)}), expected {pieces}.");
                string topName = robeCase ? HeavyArmour.RobePiece + sx : "uniforme_arriba" + (tucked ? "_dentro" : "") + sx;
                if (!adventurer && !names.Contains(topName)) problems.Add($"{label}: {topName} missing ({string.Join(", ", names)}).");
                int clothCount = rootGo.GetComponentsInChildren<Cloth>(true).Length;
                int wantCloth = female || robeCase ? 1 : 0;
                if (clothCount != wantCloth) problems.Add($"{label}: {clothCount} Cloth, expected {wantCloth}.");
                if (female && chest == 100)
                {
                    // The top's nipple key follows the body's, at the uniform's share of the full key.
                    var top = worn.Renderers[0];
                    float bodyNipple = 0f, topNipple = 0f;
                    for (int i = 0; i < top.sharedMesh.blendShapeCount; i++)
                        if (top.sharedMesh.GetBlendShapeName(i).StartsWith("Pezon")) topNipple += top.GetBlendShapeWeight(i);
                    var skin = body.SkinRenderer;
                    for (int i = 0; i < skin.sharedMesh.blendShapeCount; i++)
                        if (skin.sharedMesh.GetBlendShapeName(i).StartsWith("Pezon")) bodyNipple += skin.GetBlendShapeWeight(i);
                    float want = GarmentStyles.Nipple(GearSlot.Chest, GarmentStyles.UniformTop) * 100f;
                    if (Mathf.Abs(topNipple - want) > 0.5f || Mathf.Abs(bodyNipple - want) > 0.5f)
                        problems.Add($"{label}: nipple keys top {topNipple:0.0} body {bodyNipple:0.0}, expected {want:0.0}.");
                }

                for (float t = 0f; t < UniformSettleSeconds; t += Time.deltaTime)
                {
                    yield return null;
                    figure.Tick(Time.deltaTime, null, false);
                }
                // How far each piece stands out around the waist (horizontal, from the hips bone): a ruffle shows here.
                var hipsBone = body.Bone("Hips");
                var spread = new List<string>();
                foreach (var r in worn.Renderers)
                {
                    var bakedPiece = new Mesh();
                    r.BakeMesh(bakedPiece, true);
                    float far = 0f;
                    int farAt = -1, wide = 0;
                    var bv = bakedPiece.vertices;
                    for (int i = 0; i < bv.Length; i++)
                    {
                        var w = r.transform.position + r.transform.rotation * bv[i];
                        float dy = w.y - hipsBone.position.y;
                        float d = Vector2.Distance(new Vector2(w.x, w.z), new Vector2(hipsBone.position.x, hipsBone.position.z));
                        if (dy > -0.12f && dy < 0.10f && d > 0.2f) wide++;
                        if (dy > -0.12f && dy < 0.10f && d > far) { far = d; farAt = i; }
                    }
                    Object.Destroy(bakedPiece);
                    string who = "";
                    if (farAt >= 0)
                    {
                        var bw = r.sharedMesh.boneWeights[farAt];
                        who = $" (vertex {farAt}: {r.bones[bw.boneIndex0].name} {bw.weight0:0.00}, {r.bones[bw.boneIndex1].name} {bw.weight1:0.00}; rest y {r.sharedMesh.vertices[farAt].y:0.000}; {wide} vertices past 20 cm)";
                        float keys = 0f; string keyList = "";
                        var dv = new Vector3[bv.Length]; var dn = new Vector3[bv.Length]; var dt = new Vector3[bv.Length];
                        for (int k = 0; k < r.sharedMesh.blendShapeCount; k++)
                        {
                            float wgt = r.GetBlendShapeWeight(k);
                            if (wgt < 1f) continue;
                            r.sharedMesh.GetBlendShapeFrameVertices(k, 0, dv, dn, dt);
                            float mm = dv[farAt].magnitude * wgt / 100f * 1000f;
                            keys += mm;
                            if (mm > 5f) keyList += $" {r.sharedMesh.GetBlendShapeName(k)} {wgt:0}%={mm:0}mm";
                        }
                        who += $" keys{keyList}";
                    }
                    spread.Add($"{r.name} {far * 1000f:0} mm{who}");
                }
                Debug.Log($"[Uniform] {label} waist spread: {string.Join(", ", spread)}");
                var three = new Texture2D[3];
                ShootRow(three, 0, rootGo.transform.position - Vector3.up * KnightRootHeight, "uniforme_" + label, problems);
                for (int k = 0; k < 3; k++) shots[c * 3 + k] = three[k];
                // Body keys on that a piece does not carry: the piece does not follow that part of the body.
                var skinMesh = body.SkinRenderer.sharedMesh;
                var lacking = new List<string>();
                for (int i = 0; i < skinMesh.blendShapeCount; i++)
                {
                    string key = skinMesh.GetBlendShapeName(i);
                    if (body.SkinRenderer.GetBlendShapeWeight(i) < 1f || key.StartsWith("Fcl_") || key == "Blink") continue;
                    foreach (var r in worn.Renderers)
                        if (r.sharedMesh.GetBlendShapeIndex(key) < 0) lacking.Add($"{r.name}:{key}={body.SkinRenderer.GetBlendShapeWeight(i):0}");
                }
                Debug.Log($"[Uniform] {label}: {string.Join(", ", names)}; body keys a piece lacks: {string.Join(" ", lacking)}");
                Object.Destroy(rootGo);
                yield return null;
            }

            // Two sheets (uniform, tunic): one tall texture of every row was tens of MB on the GPU, where Unity has been crashing.
            int robeRows = System.Array.FindAll(UniformCases, c => c.label.StartsWith("tunica")).Length, uniformRows = UniformCases.Length - robeRows;
            foreach (var (file, from, rows) in new[] { ("unity_uniforme.png", 0, uniformRows), ("unity_tunica.png", uniformRows, robeRows) })
            {
                var sheet = Grid(shots[(from * 3)..((from + rows) * 3)], 3, rows);
                string path = Path.Combine(Folder, file);
                File.WriteAllBytes(path, sheet.EncodeToPNG());
                File.Copy(path, Path.Combine(GalleryFolder, file), true);
                Object.Destroy(sheet);
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            Time.timeScale = projectTimeScale;
            foreach (var s in shots) if (s != null) Object.Destroy(s);
            CleanupObjects(cleanup);
        }
    }
}
