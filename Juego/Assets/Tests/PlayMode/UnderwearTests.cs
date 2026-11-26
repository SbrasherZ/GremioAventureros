using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Painted underwear on HumanBody (HumanBody.Underwear): catalog integrity, default underwear active on new bodies,
// measured body metrics sanity, bust-support jiggle hook, and front+back gallery sheets on pale and dark skin.
public class UnderwearTests
{
    const float StageHeightY = 400f; // elevated stage, as in GloveTests
    const int ViewWidth = 280; // single front or back shot width (px)
    const int PanelWidth = ViewWidth * 2; // front and back side by side (px)
    const int PanelHeight = 520;
    const int PanelsPerRow = 4;
    const int RowsPerSheet = 2; // 8 entries per sheet
    const float ShotDist = 1.85f; // torso + hips + upper thighs camera distance (m)
    const float ShotFov = 36f; // vertical field of view (deg)
    const float MinHipHalfWidth = 0.10f; // sane lower bound for measured HipHalfWidth (m)
    const float MaxHipHalfWidth = 0.25f; // sane upper bound for measured HipHalfWidth (m)

    static readonly Vector3 Stage = new Vector3(0f, StageHeightY, 0f);
    static readonly Color PaleSkin = HumanBody.BaseSkinTone;
    static readonly Color DarkSkin = new Color(0.47f, 0.32f, 0.22f, 1f); // darkest tone in HumanBody.SkinPalette
    static readonly Color DefaultHairColor = new Color(0.22f, 0.16f, 0.12f, 1f);
    static readonly Color DefaultEyeColor = new Color(0.32f, 0.22f, 0.14f, 1f);
    static readonly int[] DarkSkinShowcaseEntries = { 0, 1, 2, 12, 15 }; // black knit, white knit, black lace, white satin, pink babydoll
    static readonly int[] CloseUpEntries = { 0, 2, 10, 12, 15, 19 }; // black knit, black lace, microbikini, white satin, babydoll, old school suit
    const int CloseSize = 360; // close-up shot size (px)
    const float CloseDist = 0.55f; // close-up camera distance (m)
    const float CloseFov = 34f; // close-up vertical field of view (deg)
    const float CloseSideShare = 0.55f; // three-quarter: side share of the close-up camera direction
    const float CloseBustForward = 0.10f; // bust aim in front of the Chest bone (m)
    const float CloseHipDrop = 0.06f; // hip aim below the Hips bone (m)
    static readonly int[] MaleSheetEntries = { 22, 23, 24, 0 }; // slip, boxer, linen braies, default black briefs
    static readonly string GalleryFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes"));

    [Test]
    public void CatalogNamesUniqueAndDefaultIsFirst()
    {
        Assert.IsNotNull(UnderwearCatalog.All);
        Assert.Greater(UnderwearCatalog.All.Length, 0);
        Assert.AreSame(UnderwearCatalog.All[0].Look, UnderwearCatalog.Default, "Default must be All[0].Look.");

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < UnderwearCatalog.All.Length; i++)
        {
            var (name, look) = UnderwearCatalog.All[i];
            Assert.IsFalse(string.IsNullOrWhiteSpace(name), $"Catalog entry {i} has an empty name.");
            Assert.IsTrue(seen.Add(name), $"Duplicate catalog name '{name}' at index {i}.");
            Assert.IsNotNull(look, $"Catalog entry {i} ('{name}') has a null look.");
            Assert.IsTrue(look.HasBottom, $"Catalog entry {i} ('{name}') must have HasBottom = true.");
            var copy = look.Clone();
            Assert.AreNotSame(look, copy);
            Assert.AreEqual(look.Color, copy.Color);
            Assert.AreEqual(look.TopStyle, copy.TopStyle);
        }
    }

    [UnityTest]
    public IEnumerator DefaultUnderwearAndMetricsAreSane()
    {
        var cleanup = new List<Object>();
        try
        {
            foreach (bool female in new[] { true, false })
            {
                var holder = new GameObject(female ? "UnderwearCheckWoman" : "UnderwearCheckMan");
                holder.transform.position = Stage;
                cleanup.Add(holder);

                var body = HumanBody.Create(holder.transform, female);
                yield return null;

                // (b) Default underwear is active on body skin material without calling SetUnderwear.
                Assert.AreSame(UnderwearCatalog.DefaultFor(female), body.Underwear, $"{holder.name}: default underwear not applied.");
                Material bodyMat = FindBodySkinMaterial(body);
                Assert.IsNotNull(bodyMat, $"{holder.name}: body skin material not found.");
                Assert.AreEqual(1f, bodyMat.GetFloat("_UnderOn"), 1e-3f, $"{holder.name}: _UnderOn must be 1 by default.");

                // Apply neutral look so bones sit cleanly above Stage.y for height comparisons.
                body.Apply(new CharacterLook { Female = female }, PaleSkin, DefaultHairColor, DefaultEyeColor);
                yield return null;

                // (c) Measured metrics sanity.
                var m = body.MeasuredUnderwearMetrics;
                Assert.Greater(m.NippleForward, m.HipCentreForward,
                    $"{holder.name}: nipple forward ({m.NippleForward:0.000}) must be ahead of hip centre ({m.HipCentreForward:0.000}).");
                Assert.GreaterOrEqual(m.HipHalfWidth, MinHipHalfWidth,
                    $"{holder.name}: HipHalfWidth ({m.HipHalfWidth:0.000}) below {MinHipHalfWidth}.");
                Assert.LessOrEqual(m.HipHalfWidth, MaxHipHalfWidth,
                    $"{holder.name}: HipHalfWidth ({m.HipHalfWidth:0.000}) above {MaxHipHalfWidth}.");

                float crotchAboveFloor = m.CrotchHeight - body.LegFloor;
                float hipsAboveFloor = body.Bone("Hips").position.y - Stage.y;
                float kneeAboveFloor = body.Bone("LeftLowerLeg").position.y - Stage.y;
                Assert.Less(crotchAboveFloor, hipsAboveFloor,
                    $"{holder.name}: CrotchHeight ({crotchAboveFloor:0.000}) must be below Hips bone ({hipsAboveFloor:0.000}).");
                Assert.Greater(crotchAboveFloor, kneeAboveFloor,
                    $"{holder.name}: CrotchHeight ({crotchAboveFloor:0.000}) must be above knee ({kneeAboveFloor:0.000}).");

                // Bust support hook on female body; male forces no top and zero bust support.
                if (female && body.Jiggle != null)
                {
                    Assert.IsTrue(body.Jiggle.ZoneHeld(JiggleZone.Bust), "Default bra (support 0.7) should hold bust jiggle.");
                    body.SetUnderwear(UnderwearCatalog.All[8].Look); // Bikini de tiras, support 0.2
                    Assert.IsFalse(body.Jiggle.ZoneHeld(JiggleZone.Bust), "String bikini (support 0.2) should release bust jiggle.");
                    body.SetUnderwear(UnderwearCatalog.All[13].Look); // Corset, support 1.0
                    Assert.IsTrue(body.Jiggle.ZoneHeld(JiggleZone.Bust), "Corset (support 1.0) should hold bust jiggle.");
                    body.SetUnderwear(null);
                    Assert.AreSame(UnderwearCatalog.DefaultFor(female), body.Underwear, "SetUnderwear(null) must restore default.");
                }
                else if (!female)
                {
                    body.SetUnderwear(UnderwearCatalog.All[16].Look); // Suit on male -> top forced None
                    Assert.AreEqual(0f, bodyMat.GetVector("_UnderTop0").x, 1e-3f, "Men must never draw a top.");
                    Assert.AreEqual(UnderwearCatalog.Default.WaistFront, bodyMat.GetVector("_UnderBottom0").x, 1e-3f,
                        "Suit on a man must keep a waist at Default.WaistFront.");
                }
            }
        }
        finally
        {
            foreach (var o in cleanup) if (o != null) Object.Destroy(o);
        }
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator GallerySheets()
    {
        Directory.CreateDirectory(GalleryFolder);
        var cleanup = new List<Object>();
        var problems = new List<string>();
        var femalePanels = new List<Texture2D>();
        var malePanels = new List<Texture2D>();
        try
        {
            BuildStageAndLights(cleanup);

            // Woman: every catalog entry on pale skin, plus dark-skin showcase on the final sheet.
            var womanHolder = new GameObject("UnderwearGalleryWoman");
            womanHolder.transform.position = Stage;
            womanHolder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            cleanup.Add(womanHolder);
            var woman = HumanBody.Create(womanHolder.transform, true);
            woman.Apply(new CharacterLook { Female = true }, PaleSkin, DefaultHairColor, DefaultEyeColor);
            yield return null;
            yield return null; // a fresh body is not drawn in its first frame after a domain reload

            var (wFrontFrom, wBackFrom, wLookAt) = FramingFor(woman);
            woman.SetUnderwear(UnderwearCatalog.Default);
            yield return null;
            Object.Destroy(HumanBodyGalleryTests.Shot("ropa_interior_calentar", wFrontFrom, wLookAt, ShotFov, ViewWidth, PanelHeight, problems));

            for (int i = 0; i < UnderwearCatalog.All.Length; i++)
            {
                woman.SetUnderwear(UnderwearCatalog.All[i].Look);
                yield return null;
                femalePanels.Add(CaptureFrontAndBack($"ropa_interior_f_{i}", wFrontFrom, wBackFrom, wLookAt, problems));
            }

            // Close-ups where the fabric reads: the bust from the front three-quarter and the hips from behind.
            var closePanels = new List<Texture2D>();
            Vector3 fwd = Vector3.ProjectOnPlane(woman.Bone("LeftToes").position - woman.Bone("LeftFoot").position, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 bustAt = woman.Bone("Chest").position + fwd * CloseBustForward;
            Vector3 hipAt = woman.Bone("Hips").position + Vector3.down * CloseHipDrop;
            Vector3 bustFrom = bustAt + (fwd + right * CloseSideShare).normalized * CloseDist;
            Vector3 hipFrom = hipAt + (-fwd + right * CloseSideShare).normalized * CloseDist;
            foreach (int idx in CloseUpEntries)
            {
                woman.SetUnderwear(UnderwearCatalog.All[idx].Look);
                yield return null;
                closePanels.Add(HumanBodyGalleryTests.Shot($"ropa_interior_busto_{idx}", bustFrom, bustAt, CloseFov, CloseSize, CloseSize, problems));
                closePanels.Add(HumanBodyGalleryTests.Shot($"ropa_interior_cadera_{idx}", hipFrom, hipAt, CloseFov, CloseSize, CloseSize, problems));
            }
            SaveStrip(closePanels, CloseSize, "unity_ropa_interior_primeros_planos.png");
            foreach (var t in closePanels) Object.Destroy(t);

            // Dark skin tone showcase on the woman (verifies fabric replacement and lace/tulle/crease over dark skin).
            woman.Apply(new CharacterLook { Female = true }, DarkSkin, DefaultHairColor, DefaultEyeColor);
            yield return null;
            foreach (int idx in DarkSkinShowcaseEntries)
            {
                woman.SetUnderwear(UnderwearCatalog.All[idx].Look);
                yield return null;
                femalePanels.Add(CaptureFrontAndBack($"ropa_interior_f_oscura_{idx}", wFrontFrom, wBackFrom, wLookAt, problems));
            }

            womanHolder.SetActive(false);

            // Man: entries 22 to 24 and 0 on pale skin and dark skin.
            var manHolder = new GameObject("UnderwearGalleryMan");
            manHolder.transform.position = Stage;
            manHolder.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            cleanup.Add(manHolder);
            var man = HumanBody.Create(manHolder.transform, false);
            man.Apply(new CharacterLook { Female = false }, PaleSkin, DefaultHairColor, DefaultEyeColor);
            yield return null;
            yield return null;

            var (mFrontFrom, mBackFrom, mLookAt) = FramingFor(man);
            foreach (int idx in MaleSheetEntries)
            {
                man.SetUnderwear(UnderwearCatalog.All[idx].Look);
                yield return null;
                malePanels.Add(CaptureFrontAndBack($"ropa_interior_m_{idx}", mFrontFrom, mBackFrom, mLookAt, problems));
            }

            man.Apply(new CharacterLook { Female = false }, DarkSkin, DefaultHairColor, DefaultEyeColor);
            yield return null;
            foreach (int idx in MaleSheetEntries)
            {
                man.SetUnderwear(UnderwearCatalog.All[idx].Look);
                yield return null;
                malePanels.Add(CaptureFrontAndBack($"ropa_interior_m_oscura_{idx}", mFrontFrom, mBackFrom, mLookAt, problems));
            }

            int perSheet = PanelsPerRow * RowsPerSheet;
            for (int start = 0, sheet = 1; start < femalePanels.Count; start += perSheet, sheet++)
                SaveGrid(femalePanels.GetRange(start, Mathf.Min(perSheet, femalePanels.Count - start)), $"unity_ropa_interior_{sheet}.png");
            SaveGrid(malePanels, "unity_ropa_interior_hombre.png");

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
        finally
        {
            foreach (var t in femalePanels) if (t != null) Object.Destroy(t);
            foreach (var t in malePanels) if (t != null) Object.Destroy(t);
            foreach (var o in cleanup) if (o != null) Object.Destroy(o);
        }
    }

    static Material FindBodySkinMaterial(HumanBody body)
    {
        var mats = body.SkinRenderer != null ? body.SkinRenderer.sharedMaterials : null;
        if (mats == null) return null;
        foreach (var mat in mats)
            if (mat != null && mat.HasProperty("_SkinPart") && Mathf.Abs(mat.GetFloat("_SkinPart") - 1f) < 0.1f)
                return mat;
        return null;
    }

    static (Vector3 frontFrom, Vector3 backFrom, Vector3 lookAt) FramingFor(HumanBody body)
    {
        Vector3 forward = Vector3.ProjectOnPlane(body.Bone("LeftToes").position - body.Bone("LeftFoot").position, Vector3.up).normalized;
        float kneeY = body.Bone("LeftLowerLeg").position.y;
        float hipsY = body.Bone("Hips").position.y;
        float neckY = body.Bone("Neck").position.y;
        float loY = Mathf.Lerp(kneeY, hipsY, 0.25f);
        Vector3 lookAt = new Vector3(Stage.x, 0.5f * (loY + neckY), Stage.z);
        return (lookAt + forward * ShotDist, lookAt - forward * ShotDist, lookAt);
    }

    static Texture2D CaptureFrontAndBack(string label, Vector3 frontFrom, Vector3 backFrom, Vector3 lookAt, List<string> problems)
    {
        var front = HumanBodyGalleryTests.Shot($"{label}_frente", frontFrom, lookAt, ShotFov, ViewWidth, PanelHeight, problems);
        var back = HumanBodyGalleryTests.Shot($"{label}_espalda", backFrom, lookAt, ShotFov, ViewWidth, PanelHeight, problems);
        var pair = new Texture2D(PanelWidth, PanelHeight, TextureFormat.RGBA32, false);
        pair.SetPixels32(0, 0, ViewWidth, PanelHeight, front.GetPixels32());
        pair.SetPixels32(ViewWidth, 0, ViewWidth, PanelHeight, back.GetPixels32());
        pair.Apply();
        Object.Destroy(front);
        Object.Destroy(back);
        return pair;
    }

    static void SaveGrid(List<Texture2D> panels, string file)
    {
        if (panels.Count == 0) return;
        int cols = Mathf.Min(PanelsPerRow, panels.Count);
        int rows = (panels.Count + PanelsPerRow - 1) / PanelsPerRow;
        var grid = new Texture2D(cols * PanelWidth, rows * PanelHeight, TextureFormat.RGBA32, false);
        var fill = new Color32[grid.width * grid.height];
        grid.SetPixels32(fill);
        for (int i = 0; i < panels.Count; i++)
            grid.SetPixels32((i % PanelsPerRow) * PanelWidth, (rows - 1 - i / PanelsPerRow) * PanelHeight, PanelWidth, PanelHeight, panels[i].GetPixels32());
        grid.Apply();
        File.WriteAllBytes(Path.Combine(GalleryFolder, file), grid.EncodeToPNG());
        Object.Destroy(grid);
    }

    static void SaveStrip(List<Texture2D> shots, int size, string file)
    {
        int cols = CloseUpEntries.Length; // one column per entry: bust above, hips below
        var grid = new Texture2D(cols * size, 2 * size, TextureFormat.RGBA32, false);
        for (int i = 0; i < shots.Count; i++)
            grid.SetPixels32((i / 2) * size, (1 - i % 2) * size, size, size, shots[i].GetPixels32());
        grid.Apply();
        File.WriteAllBytes(Path.Combine(GalleryFolder, file), grid.EncodeToPNG());
        Object.Destroy(grid);
    }

    static void BuildStageAndLights(List<Object> cleanup)
    {
        var key = new GameObject("QA Underwear Key Light").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 1f;
        key.transform.rotation = Quaternion.Euler(50f, 25f, 0f);
        cleanup.Add(key.gameObject);
        var fill = new GameObject("QA Underwear Fill Light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.6f;
        fill.transform.rotation = Quaternion.Euler(22f, 155f, 0f);
        cleanup.Add(fill.gameObject);
    }
}
