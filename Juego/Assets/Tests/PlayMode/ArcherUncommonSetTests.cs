using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The woman Marksman's Uncommon elven archer cloth set (arquera_poco.py): slot wiring, rarity/class rules, 8 seed variants,
// 5 palettes, URP transparent gauze, bust & Sentada shape keys, inventory preview, and gallery screenshots in
// docs/galeria/personajes/arquera_poco/unity_*.jpg.
public class ArcherUncommonSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "arquera_poco"));
    static readonly Vector3 Stage = new Vector3(0f, 400f, 0f);
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly Color FloorColor = new Color(0.42f, 0.40f, 0.38f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    static readonly int[] HangingChestVariants = { 5, 6 }; // veil cape reaches the lap; tops and the long scarf (tail ends ~1.04 m) stay above sit_drape's 0.942 m

    const int W = 900, H = 1600, CloseSize = 1200, FirstPersonW = 1280, FirstPersonH = 800;
    const int JpgQuality = 90, DepthBits = 24, AntiAliasingSamples = 4;
    const float FloorToleranceMetres = 0.03f;
    const float StageOffsetUp = 1f, FloorThickness = 0.02f, FloorSize = 40f, FarClip = 600f;
    const float BodyAimHeight = 0.84f, BodySpan = 1.95f, ShotDistance = 6f, FarDistance = 13f;
    const float SeatCameraYOffset = -0.35f, HeadShotHeight = 1.52f, HeadShotSpan = 0.5f;
    const float BeltShotY = 0.92f, BeltShotSpan = 0.60f, CapeShotY = 1.38f, CapeShotSpan = 0.62f;
    const float BackShotY = 1.25f, BackShotSpan = 0.65f, FeetShotY = 0.24f, FeetShotSpan = 0.55f;
    const float BustShotY = 1.22f, BustShotSpan = 0.62f, YawForwardLookDist = 3f;
    const float FillIntensity = 0.7f, KeyIntensity = 0.8f;
    const float FillPitch = 25f, FillYaw = 20f, KeyPitch = 40f, KeyYaw = 150f;
    const float YawFront = 0f, YawThreeQuarter = -35f, YawProfile = -90f, YawBack = 180f, YawFar = -25f;
    const float YawWalk = -60f, YawWalkFront = -10f, YawRun = -60f, YawRunFront = -15f, YawRunBack = 150f;
    const float YawBelt = -30f, YawCape = -25f, YawBackClose = 165f, YawFeet = -30f;
    static readonly int[] SitYaws = { -40, 10, 150 };
    static readonly int[] GalleryBusts = { 35, 0, 70, 100 };

    const int BustFlat = 0, BustDefault = 35, BustFull = 100, DefaultHeight = 50, DefaultHairStyle = 3;
    const int SamplePreviewSeed = 2, OffCropCoverSeed = 2, HalterCoverSeed = 0, UncommonPaletteCount = 5;
    const int UniformCountWithFullHeadOnly = 3, UniformCountWithChestOrLegsOrFeet = 2, CoverBoxCount = 4;
    const float BustForwardDeltaMin = 0.01f, BlendZeroMax = 1f, BlendFullMin = 99f, SitEngagedMin = 85f, SitTurnDeg = 90f;
    const float WalkSpeed = 1.4f, RunSpeed = 4.5f, FpsStepScale = 60f, SurfaceTransparent = 1f, ZWriteOff = 0f;
    const int SettleFrames = 60, SeedFrames = 30, MoveFrames = 90, StepFrames = 9, SitFrames = 180, PreviewFrames = 60;
    const float DayNoonHour = 12f;

    static Adventurer Wearer(Rarity rarity = Rarity.Uncommon, int seed = 0, AdventurerClass cls = AdventurerClass.Marksman,
        Gender gender = Gender.Female, Armour weight = Armour.Cloth, params GearSlot[] slots)
    {
        var a = new Adventurer("Lyra", Rank.D) { Class = cls, Gender = gender };
        foreach (var slot in slots.Length > 0 ? slots : Slots) a.Armour[(int)slot] = GearItem.OfArmour(slot, weight, rarity, seed);
        return a;
    }

    static AdventurerFigure Dress(Adventurer a)
    {
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up * StageOffsetUp;
        return AdventurerFigure.Create(go.transform, a);
    }

    static string[] Worn(AdventurerFigure f) => f.Armour == null ? Array.Empty<string>() : f.Armour.Renderers.Where(r => r).Select(r => r.name).ToArray();
    static bool AnyArcher(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsArcher);
    static bool AnyUncommon(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsArcherUncommon);
    static bool AnyRare(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsArcherRare);
    static bool AnyMage(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsMage);
    static bool AnyWitch(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsWitch);
    static bool HasTunic(AdventurerFigure f) => Worn(f).Any(n => n.StartsWith(HeavyArmour.RobePiece, StringComparison.Ordinal));
    static int Loose<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length;
    static int TrisOf(SkinnedMeshRenderer smr) => smr.sharedMesh.triangles.Length / 3;

    static void AssertValidBounds(AdventurerFigure f, string context)
    {
        Assert.IsNotNull(f.Armour, $"{context}: Armour component present");
        foreach (var smr in f.Armour.Renderers)
        {
            if (smr == null) continue;
            var b = smr.bounds;
            Assert.IsFalse(float.IsNaN(b.center.x) || float.IsNaN(b.center.y) || float.IsNaN(b.center.z), $"{context} {smr.name}: NaN bounds center");
            Assert.IsFalse(float.IsNaN(b.extents.x) || float.IsNaN(b.extents.y) || float.IsNaN(b.extents.z), $"{context} {smr.name}: NaN bounds extents");
            Assert.IsFalse(float.IsInfinity(b.extents.sqrMagnitude), $"{context} {smr.name}: infinite bounds");
            Assert.Greater(b.extents.sqrMagnitude, 0f, $"{context} {smr.name}: non-empty bounds");
        }
    }

    static void AssertBootsStandOnFloor(AdventurerFigure f, string context)
    {
        var boots = f.Armour.Renderers.FirstOrDefault(r => r != null && HeavyArmour.IsArcherUncommonBoots(r.name));
        Assert.IsNotNull(boots, $"{context}: Uncommon boots renderer present");
        Assert.IsTrue(f.Armour.Heel.HasValue && f.Armour.Heel.Value.hipLift > 0f && Mathf.Approximately(f.Armour.Heel.Value.footDeg, 0f),
            $"{context}: stands flat on Uncommon boot soles");
        var baked = new Mesh();
        boots.BakeMesh(baked, true);
        float minY = float.PositiveInfinity;
        var tr = boots.transform;
        foreach (var v in baked.vertices)
        {
            Vector3 wp = tr.position + tr.rotation * v;
            Assert.IsFalse(float.IsNaN(wp.x) || float.IsNaN(wp.y) || float.IsNaN(wp.z), $"{context}: NaN boot vertex");
            if (wp.y < minY) minY = wp.y;
        }
        Object.Destroy(baked);
        Assert.That(minY, Is.InRange(Stage.y - FloorToleranceMetres, Stage.y + FloorToleranceMetres),
            $"{context}: boots bottom sits near floor {Stage.y:0.000}, got {minY:0.000}");
    }

    [UnityTest]
    public IEnumerator EachSlotShowsAndComesOffCleanly()
    {
        var all = Dress(Wearer(Rarity.Uncommon, seed: HalterCoverSeed));
        all.Tick(Time.deltaTime, null, false);
        yield return null;

        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherUncommonTopPrefix + "0_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherUncommonBracers + "_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherUncommonLegsPrefix + "0_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherUncommonBoots + "_f");
        Assert.IsTrue(Worn(all).All(n => !n.StartsWith(HeavyArmour.ArcherTopPrefix, StringComparison.Ordinal)), "does not mix Common chest");
        Assert.IsFalse(AnyMage(all), "woman Marksman in Uncommon cloth wears arquera_poco instead of maga_comun");
        Assert.IsFalse(AnyWitch(all), "woman Marksman in Uncommon cloth does not wear bruja");
        Assert.IsFalse(HasTunic(all), "woman wears arquera_poco instead of tunica_maga");
        Assert.IsFalse(Worn(all).Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), "full Uncommon archer set covers uniform");
        AssertValidBounds(all, "Uncommon full s0");

        var chestSmr = all.Armour.Renderers.First(r => HeavyArmour.IsArcherUncommonTop(r.name));
        var bracersSmr = all.Armour.Renderers.First(r => HeavyArmour.IsArcherUncommonBracers(r.name));
        var legsSmr = all.Armour.Renderers.First(r => HeavyArmour.IsArcherUncommonLegs(r.name));
        var bootsSmr = all.Armour.Renderers.First(r => HeavyArmour.IsArcherUncommonBoots(r.name));
        Assert.Greater(TrisOf(chestSmr), 0, "chest tris");
        Assert.Greater(TrisOf(bracersSmr), 0, "bracers tris");
        Assert.Greater(TrisOf(legsSmr), 0, "legs tris");
        Assert.Greater(TrisOf(bootsSmr), 0, "boots tris");

        // What hangs free (libre > 0) is on a Unity Cloth, the rest is not (behaviour changed 2026-12-09: the set had none).
        // s0 legs = two-layer skirt + sash (hangs); k = 2 (seed 26) chest = off_crop, no cape, no scarf (nothing hangs).
        Assert.IsNotNull(legsSmr.GetComponent<Cloth>(), "s0 two-layer skirt hangs on a Cloth");
        Assert.IsNull(bracersSmr.GetComponent<Cloth>(), "bracers hang nothing");
        Assert.IsNull(bootsSmr.GetComponent<Cloth>(), "boots hang nothing");
        var noCape = Dress(Wearer(Rarity.Uncommon, seed: 2, slots: GearSlot.Chest));
        yield return null;
        Assert.IsNull(noCape.Armour.Renderers.First(r => HeavyArmour.IsArcherUncommonTop(r.name)).GetComponent<Cloth>(), "off_crop chest without cape or scarf has no Cloth");
        Object.Destroy(noCape.gameObject);
        yield return null;
        var veil = Dress(Wearer(Rarity.Uncommon, seed: 5, slots: GearSlot.Chest));
        yield return null;
        Assert.IsNotNull(veil.Armour.Renderers.First(r => HeavyArmour.IsArcherUncommonTop(r.name)).GetComponent<Cloth>(), "veil chest (k = 5) hangs on a Cloth");
        Object.Destroy(veil.gameObject);
        yield return null;

        // Boots stand on the floor; halter (s0) leaves upper chest/back uncovered while covering shorts, forearms and boots.
        AssertBootsStandOnFloor(all, "Uncommon full s0");
        Assert.IsFalse(Covers(all, 1.17f, 1.25f, 0.15f), "halter (s0) leaves bust/back skin uncovered");
        Assert.IsTrue(Covers(all, 0.89f, 0.96f, 0.20f), "shorts zone skin covered");
        Assert.IsTrue(CoversRange(all, 1.25f, 1.45f, 0.43f, 0.54f), "forearm under bracers covered");
        Assert.IsTrue(Covers(all, 0.14f, 0.43f, 0.20f), "boots skin covered");
        Assert.IsFalse(Covers(all, 0.46f, 0.84f, 0.20f), "thighs above boots stay uncovered");

        // off_crop (s2) covers the bust band while keeping bare belly uncovered.
        var s2 = Dress(Wearer(Rarity.Uncommon, seed: OffCropCoverSeed));
        yield return null;
        Assert.IsTrue(Covers(s2, 1.17f, 1.25f, 0.15f), "off_crop (s2) covers bust skin");
        Assert.IsFalse(Covers(s2, 0.98f, 1.12f, 0.15f), "off_crop (s2) keeps belly uncovered");
        Object.Destroy(s2.gameObject);
        yield return null;

        // Far LOD meshes swap cleanly.
        int nearTris = all.Armour.Renderers.Sum(TrisOf);
        all.SetDistant(true);
        int farTris = all.Armour.Renderers.Sum(TrisOf);
        Assert.Less(farTris, nearTris, "far LOD lowers triangle count");
        all.SetDistant(false);

        var human = all.Human;
        var pieces = all.Armour.Renderers.ToArray();
        Object.Destroy(all.Armour);
        yield return null;
        yield return null;
        Assert.IsTrue(pieces.All(p => p == null), "no piece left on the body");
        Assert.IsFalse(human.SkinRenderer.HasPropertyBlock(), "the whole skin drawn again");
        Object.Destroy(all.gameObject);
        yield return null;

        // Slot by slot: each Uncommon slot loads the right arquera_poco_* mesh, and Head reuses arquera_cabeza_s0_f.
        var slotExpected = new (GearSlot slot, string[] expected, int uniformCount)[]
        {
            (GearSlot.Chest, new[] { HeavyArmour.ArcherUncommonTopPrefix + "0_f" }, UniformCountWithChestOrLegsOrFeet),
            (GearSlot.Hands, new[] { HeavyArmour.ArcherUncommonBracers + "_f" }, UniformCountWithFullHeadOnly),
            (GearSlot.Legs, new[] { HeavyArmour.ArcherUncommonLegsPrefix + "0_f" }, UniformCountWithChestOrLegsOrFeet),
            (GearSlot.Feet, new[] { HeavyArmour.ArcherUncommonBoots + "_f" }, UniformCountWithChestOrLegsOrFeet),
            (GearSlot.Head, new[] { HeavyArmour.ArcherHeadPrefix + "0_f" }, UniformCountWithFullHeadOnly),
        };
        foreach (var (slot, expected, uniformCount) in slotExpected)
        {
            var one = Dress(Wearer(Rarity.Uncommon, slots: slot));
            yield return null;
            CollectionAssert.AreEquivalent(expected, Worn(one).Where(n => HeavyArmour.IsArcher(n) && !n.EndsWith("_fijo", StringComparison.Ordinal)), $"slot {slot}"); // _fijo: the fitted half Cloth splits off
            Assert.IsFalse(AnyMage(one), $"slot {slot} never adds maga_comun on Marksman Uncommon cloth");
            Assert.IsFalse(AnyWitch(one), $"slot {slot} never adds bruja on Uncommon cloth");
            Assert.IsFalse(HasTunic(one), $"slot {slot} never adds tunica_maga on a woman");
            Assert.AreEqual(uniformCount, Worn(one).Count(n => n.StartsWith("uniforme", StringComparison.Ordinal)), $"{slot}: expected uniform piece count");
            Object.Destroy(one.gameObject);
            yield return null;
        }

        // Uncommon chest does NOT hide other Legs pieces; Sorcerer Uncommon mage chest still hides Uncommon Archer legs.
        var chestLeatherLegs = Wearer(Rarity.Uncommon, slots: GearSlot.Chest);
        chestLeatherLegs.Armour[(int)GearSlot.Legs] = GearItem.OfArmour(GearSlot.Legs, Armour.Leather, Rarity.Rare, 0);
        var cll = Dress(chestLeatherLegs);
        yield return null;
        Assert.IsTrue(Worn(cll).Any(HeavyArmour.IsArcherUncommonTop), "Uncommon Archer chest shows");
        Assert.IsTrue(Worn(cll).Any(n => n.StartsWith("cuero_piernas_", StringComparison.Ordinal)), "Uncommon chest does not hide legs piece");
        Object.Destroy(cll.gameObject);
        yield return null;

        var mageChestArcherLegs = Wearer(Rarity.Uncommon, cls: AdventurerClass.Sorcerer, slots: GearSlot.Chest);
        mageChestArcherLegs.Armour[(int)GearSlot.Legs] = GearItem.OfArmour(GearSlot.Legs, Armour.Cloth, Rarity.Uncommon, 0);
        var mcal = Dress(mageChestArcherLegs);
        yield return null;
        Assert.IsTrue(Worn(mcal).Any(n => HeavyArmour.IsMageTop(n) || HeavyArmour.IsDress(n)), "Sorcerer Uncommon cloth chest shows the mage's own top (dress at Uncommon)");
        Assert.IsFalse(Worn(mcal).Any(HeavyArmour.IsArcherUncommonLegs), "Sorcerer chest covers legs");
        Object.Destroy(mcal.gameObject);
        yield return null;

        int meshes = Loose<Mesh>(), materials = Loose<Material>();
        var again = Dress(Wearer(Rarity.Uncommon));
        yield return null;
        Object.Destroy(again.gameObject);
        yield return null;
        yield return null;
        Assert.LessOrEqual(Loose<Mesh>(), meshes, "loose meshes");
        Assert.LessOrEqual(Loose<Material>(), materials, "loose materials");
    }

    [UnityTest]
    public IEnumerator RarityGateAllEightSeedsTransparentGauzeAndPalettesWork()
    {
        // Common keeps Common arquera_*, Uncommon gets arquera_poco_*, Rare gets arquera_rara_*, Epic+ wears bruja_.
        foreach (Rarity r in Enum.GetValues(typeof(Rarity)))
        {
            var f = Dress(Wearer(r, seed: 0));
            var boss = Model(BustDefault, r, seed: 0);
            yield return null;
            bool expectCommon = r == Rarity.Common;
            bool expectUncommon = r == Rarity.Uncommon;
            bool expectWitch = r > Rarity.Rare;
            Assert.AreEqual(expectCommon, AnyArcher(f) && !AnyUncommon(f) && !AnyRare(f), $"figure Marksman {r} Common");
            Assert.AreEqual(expectUncommon, AnyUncommon(f), $"figure Marksman {r} Uncommon");
            Assert.AreEqual(expectWitch, AnyWitch(f), $"figure Marksman {r} Witch");
            Assert.AreEqual(expectCommon, AnyArcher(boss) && !AnyUncommon(boss) && !AnyRare(boss), $"boss Marksman {r} Common");
            Assert.AreEqual(expectUncommon, AnyUncommon(boss), $"boss Marksman {r} Uncommon");
            Assert.AreEqual(expectWitch, AnyWitch(boss), $"boss Marksman {r} Witch");
            Assert.IsFalse(AnyMage(f), $"figure {r} never wears maga_comun");
            Assert.IsFalse(HasTunic(f), $"figure {r} does not wear tunica_maga");
            AssertValidBounds(f, $"figure {r}");
            AssertValidBounds(boss, $"boss {r}");
            Object.Destroy(f.gameObject);
            Object.Destroy(boss.transform.root.gameObject);
            yield return null;
        }

        // Woman Sorcerer, man Marksman, woman Brawler, and non-Cloth weights in Uncommon do not wear arquera_poco.
        var sorcerer = Dress(Wearer(Rarity.Uncommon, seed: 0, AdventurerClass.Sorcerer, Gender.Female, Armour.Cloth));
        yield return null;
        Assert.IsTrue(AnyMage(sorcerer), "woman Sorcerer in Uncommon cloth keeps maga_comun");
        Assert.IsFalse(AnyUncommon(sorcerer), "woman Sorcerer does not wear arquera_poco");
        Object.Destroy(sorcerer.gameObject);
        yield return null;

        var man = Dress(Wearer(Rarity.Uncommon, seed: 0, AdventurerClass.Marksman, Gender.Male, Armour.Cloth));
        yield return null;
        Assert.IsFalse(AnyUncommon(man), "man does not wear arquera_poco");
        Assert.IsFalse(HasTunic(man), "man wears his ranger set (arquero_poco_m.py), not tunica_maga");
        Object.Destroy(man.gameObject);
        yield return null;

        var brawler = Dress(Wearer(Rarity.Uncommon, seed: 0, AdventurerClass.Brawler, Gender.Female, Armour.Cloth));
        yield return null;
        Assert.IsFalse(AnyUncommon(brawler), "woman Brawler keeps Crane instead of arquera_poco");
        Object.Destroy(brawler.gameObject);
        yield return null;

        foreach (var weight in new[] { Armour.Plate, Armour.Mail, Armour.Leather })
        {
            var nonCloth = Dress(Wearer(Rarity.Uncommon, seed: 0, AdventurerClass.Marksman, Gender.Female, weight));
            yield return null;
            Assert.IsFalse(AnyUncommon(nonCloth), $"woman Marksman in Uncommon {weight} does not wear arquera_poco");
            Object.Destroy(nonCloth.gameObject);
            yield return null;
        }

        // All 8 Uncommon seeds load distinct chest & legs meshes, cover all 5 palettes, keep imported materials untouched,
        // and configure gauze as URP Transparent.
        var prefabS0 = Resources.Load<GameObject>("Armaduras/arquera_poco_pecho_s0_f");
        Assert.IsNotNull(prefabS0, "arquera_poco_pecho_s0_f prefab loaded");
        var importedLinen = prefabS0.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .SelectMany(r => r.sharedMaterials)
            .First(m => m.name.StartsWith(HeavyArmour.ArcherUncommonMatLinen, StringComparison.OrdinalIgnoreCase)
                && !m.name.StartsWith(HeavyArmour.ArcherUncommonMatLinen2, StringComparison.OrdinalIgnoreCase));
        Color beforeImportedLinen = importedLinen.GetColor("_BaseColor");

        var seenChest = new HashSet<string>();
        var seenLegs = new HashSet<string>();
        var seenLinenColors = new HashSet<Color>();
        int gauzeChecked = 0;

        for (int seed = 0; seed < HeavyArmour.ArcherUncommonVariantCount; seed++)
        {
            var vf = Dress(Wearer(Rarity.Uncommon, seed: seed));
            yield return null;
            string expectedChest = $"{HeavyArmour.ArcherUncommonTopPrefix}{seed}_f";
            string expectedLegs = $"{HeavyArmour.ArcherUncommonLegsPrefix}{seed}_f";
            CollectionAssert.Contains(Worn(vf), expectedChest, $"seed {seed} chest variant");
            CollectionAssert.Contains(Worn(vf), HeavyArmour.ArcherUncommonBracers + "_f", $"seed {seed} bracers");
            CollectionAssert.Contains(Worn(vf), expectedLegs, $"seed {seed} legs variant");
            CollectionAssert.Contains(Worn(vf), HeavyArmour.ArcherUncommonBoots + "_f", $"seed {seed} boots");
            AssertValidBounds(vf, $"Uncommon seed {seed}");

            var chestSmr = vf.Armour.Renderers.First(r => r.name == expectedChest);
            var linenMat = chestSmr.sharedMaterials.FirstOrDefault(m =>
                m.name.StartsWith(HeavyArmour.ArcherUncommonMatLinen, StringComparison.OrdinalIgnoreCase)
                && !m.name.StartsWith(HeavyArmour.ArcherUncommonMatLinen2, StringComparison.OrdinalIgnoreCase));
            Assert.IsNotNull(linenMat, $"seed {seed} linen material");
            seenChest.Add(chestSmr.sharedMesh.name);
            seenLegs.Add(vf.Armour.Renderers.First(r => r.name == expectedLegs).sharedMesh.name);
            seenLinenColors.Add(linenMat.GetColor("_BaseColor"));

            foreach (var gauze in vf.Armour.Renderers.SelectMany(r => r.sharedMaterials)
                .Where(m => m != null && m.name.StartsWith(HeavyArmour.ArcherUncommonMatGauze, StringComparison.OrdinalIgnoreCase)))
            {
                gauzeChecked++;
                Assert.IsTrue(Mathf.Approximately(gauze.GetFloat("_Surface"), SurfaceTransparent), $"seed {seed}: gauze _Surface is Transparent");
                Assert.AreEqual((int)RenderQueue.Transparent, gauze.renderQueue, $"seed {seed}: gauze renderQueue is Transparent");
                Assert.AreEqual("Transparent", gauze.GetTag("RenderType", false), $"seed {seed}: gauze RenderType is Transparent");
                Assert.IsTrue(gauze.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"), $"seed {seed}: gauze _SURFACE_TYPE_TRANSPARENT enabled");
                Assert.IsTrue(Mathf.Approximately(gauze.GetFloat("_ZWrite"), ZWriteOff), $"seed {seed}: gauze ZWrite off");
            }

            Object.Destroy(vf.gameObject);
            yield return null;
        }
        Assert.AreEqual(HeavyArmour.ArcherUncommonVariantCount, seenChest.Count, "all 8 seeds pick distinct chest variants");
        Assert.AreEqual(HeavyArmour.ArcherUncommonVariantCount, seenLegs.Count, "all 8 seeds pick distinct legs variants");
        Assert.AreEqual(UncommonPaletteCount, seenLinenColors.Count, "seeds cover all 5 arquera_poco palettes");
        Assert.Greater(gauzeChecked, 0, "gauze materials checked across Uncommon variants");
        Assert.AreEqual(beforeImportedLinen, importedLinen.GetColor("_BaseColor"), "imported linen material was not mutated");
    }

    [UnityTest]
    public IEnumerator HeadSlotReusesCommonShapesAndInventorySlotLookupMatches()
    {
        foreach (int k in new[] { HeavyArmour.ArcherHeadBand, HeavyArmour.ArcherHeadCap, HeavyArmour.ArcherHeadHood, HeavyArmour.ArcherHeadCirclet })
        {
            var a = Wearer(Rarity.Uncommon, slots: GearSlot.Head);
            a.Armour[(int)GearSlot.Head] = GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Uncommon, k, style: k);
            var f = Dress(a);
            f.Tick(Time.deltaTime, null, false);
            yield return null;
            string expected = HeavyArmour.ArcherHeadPrefix + k + "_f";
            CollectionAssert.Contains(Worn(f), expected, $"Uncommon head shape {k} reuses Common head");
            Assert.IsTrue(HeavyArmour.IsArcherHead(expected), $"IsArcherHead matches {expected}");
            AssertValidBounds(f, $"Uncommon head {k}");
            Object.Destroy(f.gameObject);
            yield return null;
        }

        var slotOfPiece = typeof(GuildBootstrap).GetMethod("SlotForArmourPiece", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(slotOfPiece, "SlotForArmourPiece method found");
        Assert.AreEqual(GearSlot.Chest, slotOfPiece.Invoke(null, new object[] { HeavyArmour.ArcherUncommonTopPrefix + "0" }));
        Assert.AreEqual(GearSlot.Hands, slotOfPiece.Invoke(null, new object[] { HeavyArmour.ArcherUncommonBracers }));
        Assert.AreEqual(GearSlot.Legs, slotOfPiece.Invoke(null, new object[] { HeavyArmour.ArcherUncommonLegsPrefix + "0" }));
        Assert.AreEqual(GearSlot.Feet, slotOfPiece.Invoke(null, new object[] { HeavyArmour.ArcherUncommonBoots }));
        Assert.AreEqual(GearSlot.Head, slotOfPiece.Invoke(null, new object[] { HeavyArmour.ArcherHeadPrefix + "0" }));
    }

    [UnityTest]
    public IEnumerator BodyShapeKeysAndSentadaKeysOnAllEightSeedsFollowBody()
    {
        var flat = Model(BustFlat, Rarity.Uncommon, seed: 0);
        var full = Model(BustFull, Rarity.Uncommon, seed: 0);
        yield return null;

        var chestFlat = flat.Armour.Renderers.First(r => HeavyArmour.IsArcherUncommonTop(r.name));
        var chestFull = full.Armour.Renderers.First(r => HeavyArmour.IsArcherUncommonTop(r.name));
        int bustMaxIdx = chestFlat.sharedMesh.GetBlendShapeIndex("Bust_Max");
        Assert.GreaterOrEqual(bustMaxIdx, 0, "Bust_Max shape key present on Uncommon chest");
        Assert.Less(chestFlat.GetBlendShapeWeight(bustMaxIdx), BlendZeroMax, "bust 0 -> Bust_Max at 0");
        Assert.Greater(chestFull.GetBlendShapeWeight(bustMaxIdx), BlendFullMin, "bust 100 -> Bust_Max at 100");

        var meshFlat = new Mesh();
        var meshFull = new Mesh();
        chestFlat.BakeMesh(meshFlat, true);
        chestFull.BakeMesh(meshFull, true);
        float MaxForwardFromSpine(AdventurerFigure f, SkinnedMeshRenderer smr, Mesh baked)
        {
            Vector3 spine = f.Human.Bone("Spine").position;
            Vector3 fwd = f.Facing;
            return baked.vertices.Max(v => Vector3.Dot(smr.transform.position + smr.transform.rotation * v - spine, fwd));
        }
        float maxFwdFlat = MaxForwardFromSpine(flat, chestFlat, meshFlat);
        float maxFwdFull = MaxForwardFromSpine(full, chestFull, meshFull);
        Assert.Greater(maxFwdFull, maxFwdFlat + BustForwardDeltaMin, "bust shape key moves Uncommon chest geometry forward");
        Object.Destroy(meshFlat);
        Object.Destroy(meshFull);
        Object.Destroy(flat.transform.root.gameObject);
        Object.Destroy(full.transform.root.gameObject);
        yield return null;

        for (int seed = 0; seed < HeavyArmour.ArcherUncommonVariantCount; seed++)
        {
            var f = Model(BustDefault, Rarity.Uncommon, seed: seed);
            yield return null;
            var legsSmr = f.Armour.Renderers.First(r => HeavyArmour.IsArcherUncommonLegs(r.name));
            int sentadaLegs = legsSmr.sharedMesh.GetBlendShapeIndex("Sentada");
            Assert.GreaterOrEqual(sentadaLegs, 0, $"Sentada key present on Uncommon legs s{seed}");
            Assert.Less(legsSmr.GetBlendShapeWeight(sentadaLegs), BlendZeroMax, $"s{seed}: standing Sentada is 0");

            var chestSmr = f.Armour.Renderers.First(r => HeavyArmour.IsArcherUncommonTop(r.name));
            int sentadaChest = chestSmr.sharedMesh.GetBlendShapeIndex("Sentada");
            if (Array.IndexOf(HangingChestVariants, seed) >= 0)
                Assert.GreaterOrEqual(sentadaChest, 0, $"Sentada key present on hanging Uncommon chest s{seed}");

            var leftThigh = f.Human.Bone("LeftUpperLeg");
            var rightThigh = f.Human.Bone("RightUpperLeg");
            var restL = leftThigh.rotation;
            var restR = rightThigh.rotation;
            Vector3 axis = Vector3.Cross(Vector3.up, f.Facing);
            float oneLeg = 0f, bothSeated = 0f, bothChestSeated = 0f;
            foreach (float turn in new[] { -SitTurnDeg, SitTurnDeg })
            {
                leftThigh.rotation = Quaternion.AngleAxis(turn, axis) * restL;
                rightThigh.rotation = restR;
                f.Armour.DriveSitKeys();
                oneLeg = Mathf.Max(oneLeg, legsSmr.GetBlendShapeWeight(sentadaLegs));

                rightThigh.rotation = Quaternion.AngleAxis(turn, axis) * restR;
                f.Armour.DriveSitKeys();
                bothSeated = Mathf.Max(bothSeated, legsSmr.GetBlendShapeWeight(sentadaLegs));
                if (sentadaChest >= 0)
                    bothChestSeated = Mathf.Max(bothChestSeated, chestSmr.GetBlendShapeWeight(sentadaChest));
            }
            Assert.Less(oneLeg, BlendZeroMax, $"s{seed}: single-thigh swing keeps Sentada off");
            Assert.Greater(bothSeated, SitEngagedMin, $"s{seed}: both thighs seated engages Sentada on legs");
            if (sentadaChest >= 0)
                Assert.Greater(bothChestSeated, SitEngagedMin, $"s{seed}: both thighs seated engages Sentada on chest");

            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }
    }

    static bool Covers(AdventurerFigure f, float low, float high, float side) => CoversRange(f, low, high, 0f, side);

    static bool CoversRange(AdventurerFigure f, float low, float high, float innerSide, float outerSide)
    {
        var smr = f.Human.SkinRenderer;
        var block = new MaterialPropertyBlock();
        for (int i = 0; i < smr.sharedMaterials.Length; i++)
        {
            if (!smr.sharedMaterials[i].name.Contains("Body")) continue;
            smr.GetPropertyBlock(block, i);
            for (int c = 0; c < CoverBoxCount; c++)
            {
                var box = block.GetVector("_Cover" + c);
                if (box.x <= low && box.y >= high && box.z <= innerSide && box.w >= outerSide) return true;
            }
        }
        return false;
    }

    static CharacterLook Look(int chest, params (string key, int value)[] more)
    {
        var look = new CharacterLook
        {
            Name = "Prueba",
            Female = true,
            Values = new Dictionary<string, int> { { "chest", chest }, { "height", DefaultHeight }, { "hair_style", DefaultHairStyle } }
        };
        foreach (var (key, value) in more) look.Set(key, value);
        return look;
    }

    static readonly MethodInfo BuildBoss = typeof(GuildBootstrap).GetMethod("BuildBossCombatFigure", BindingFlags.NonPublic | BindingFlags.Static);

    static AdventurerFigure BossFigure(int chest, AdventurerClass? cls, Rarity rarity = Rarity.Uncommon, int seed = 0, params (string key, int value)[] more)
    {
        var go = new GameObject("Jefa");
        go.transform.position = Stage + Vector3.up * StageOffsetUp;
        var gear = BossGear.Starter();
        foreach (var slot in Slots) gear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, rarity, seed);
        return (AdventurerFigure)BuildBoss.Invoke(null, new object[] { go.transform, Look(chest, more), gear, false, cls });
    }

    static AdventurerFigure Model(int chest, Rarity rarity = Rarity.Uncommon, int seed = 0, params (string key, int value)[] more) =>
        BossFigure(chest, AdventurerClass.Marksman, rarity, seed, more);

    [UnityTest]
    public IEnumerator TheBossWearsUncommonInArenaAndInventoryAsAWomanMarksman()
    {
        foreach (var cls in new AdventurerClass?[] { AdventurerClass.Marksman, AdventurerClass.Sorcerer, AdventurerClass.Warrior, AdventurerClass.Brawler, null })
        {
            var f = BossFigure(BustDefault, cls);
            yield return null;
            Assert.AreEqual(cls == AdventurerClass.Marksman, AnyUncommon(f), $"{cls} arquera_poco");
            Assert.AreEqual(cls != AdventurerClass.Marksman && cls != AdventurerClass.Brawler, AnyMage(f), $"{cls} maga_comun");
            Assert.IsFalse(AnyWitch(f), $"{cls}: no bruja in Uncommon cloth");
            Assert.IsFalse(HasTunic(f), $"{cls}: no tunica_maga");
            Assert.IsNull(HeavyArmour.CivilPieces);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }

        const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, All);
        void Call(string name) => typeof(GuildBootstrap).GetMethod(name, All, null, Type.EmptyTypes, null).Invoke(Game, null);
        Directory.CreateDirectory(Folder);
        Game.Guild.PlayerLook = Look(BustDefault);
        Game.Guild.BossClass = AdventurerClass.Marksman;
        Call("SpawnPlayerBody");
        foreach (var slot in Slots) Game.Guild.PlayerGear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, Rarity.Uncommon, SamplePreviewSeed);
        Time.timeScale = 1f;
        Call("OpenInventoryMenu");
        Field("inventoryCivilTab").SetValue(Game, false);
        Field("inventoryPreviewDirty").SetValue(Game, true);
        for (int i = 0; i < PreviewFrames; i++) yield return null;
        var figure = (AdventurerFigure)Field("inventoryPreviewFigure").GetValue(Game);
        Assert.IsTrue(figure && AnyUncommon(figure), "Uncommon set worn in inventory preview");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.ArcherUncommonTopPrefix + SamplePreviewSeed + "_f");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.ArcherUncommonBracers + "_f");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.ArcherUncommonLegsPrefix + SamplePreviewSeed + "_f");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.ArcherUncommonBoots + "_f");
        Assert.IsFalse(AnyMage(figure), "preview does not show maga_comun");
        Assert.IsFalse(AnyWitch(figure), "preview does not show bruja");
        Assert.IsFalse(HasTunic(figure), "preview does not show tunica_maga");
        Assert.IsFalse(Worn(figure).Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), "covers uniform");
        AssertValidBounds(figure, "Uncommon inventory preview");
        var rt = (RenderTexture)Field("inventoryPreviewTex").GetValue(Game);
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        Save(image, "inventario");
    }

    // ---------- Gallery screenshots ----------

    static IEnumerator Run(AdventurerFigure f, int frames, float speed = 0f)
    {
        Time.timeScale = 1f;
        for (int i = 0; i < frames; i++)
        {
            f.transform.position += Vector3.forward * (speed * Time.deltaTime);
            f.Tick(Time.deltaTime, speed > 0f ? (Vector3?)null : f.transform.position + Vector3.forward * YawForwardLookDist, false);
            yield return null;
        }
    }

    IEnumerator Open()
    {
        Directory.CreateDirectory(Folder);
        Game.Guild.DayTime = Guild.TimeAt(DayNoonHour);
        Time.captureDeltaTime = 1f / FpsStepScale;
        yield return null;
    }

    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureTheSet()
    {
        yield return Open();
        var set = StageSet();
        foreach (int chest in GalleryBusts)
        {
            var f = Model(chest, Rarity.Uncommon, seed: 0);
            yield return Run(f, SettleFrames);
            Body(f, $"busto{chest}_34", YawThreeQuarter);
            Close(f, $"busto{chest}_frente", YawFront, BustShotY, BustShotSpan);
            Close(f, $"busto{chest}_perfil", YawProfile, BustShotY, BustShotSpan);
            if (chest == BustDefault)
            {
                Body(f, "frente", YawFront);
                Body(f, "34", YawThreeQuarter);
                Body(f, "perfil", YawProfile);
                Body(f, "espalda", YawBack);
                Close(f, "cinturon", YawBelt, BeltShotY, BeltShotSpan);
                Close(f, "capa", YawCape, CapeShotY, CapeShotSpan);
                Close(f, "espalda_cerca", YawBackClose, BackShotY, BackShotSpan);
                Close(f, "pies", YawFeet, FeetShotY, FeetShotSpan);
                Far(f, "13m_cerca");
                f.SetDistant(true);
                yield return Run(f, SettleFrames);
                Far(f, "13m_lejos");
                f.SetDistant(false);
            }
            if (chest == BustDefault || chest == BustFull)
            {
                yield return Run(f, MoveFrames, WalkSpeed);
                Body(f, $"busto{chest}_caminando", YawWalk);
                Body(f, $"busto{chest}_caminando_frente", YawWalkFront);
                yield return Run(f, MoveFrames, RunSpeed);
                Body(f, $"busto{chest}_corriendo", YawRun);
                yield return Run(f, StepFrames, RunSpeed);
                Body(f, $"busto{chest}_corriendo_frente", YawRunFront);
                yield return Run(f, StepFrames, RunSpeed);
                Body(f, $"busto{chest}_corriendo_atras", YawRunBack);
                f.transform.position = Stage + Vector3.up * StageOffsetUp;
                f.Sit();
                yield return Run(f, SitFrames);
                var seat = f.Human.Bone("Hips").position;
                foreach (int yaw in SitYaws)
                    Shot($"busto{chest}_sentada{yaw}", new Vector3(seat.x, Stage.y + SeatCameraYOffset, seat.z), yaw, BodyAimHeight, BodySpan, W, H);
            }
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }

        // All 8 Uncommon seeds: front (frente) plus three-quarter.
        for (int seed = 0; seed < HeavyArmour.ArcherUncommonVariantCount; seed++)
        {
            var v = Model(BustDefault, Rarity.Uncommon, seed);
            yield return Run(v, SeedFrames);
            Body(v, $"semilla_{seed}_frente", YawFront);
            Body(v, $"semilla_{seed}", YawThreeQuarter);
            Object.Destroy(v.transform.root.gameObject);
            yield return null;
        }

        // Reused Common head shapes on the full Uncommon set.
        for (int k = 0; k < HeavyArmour.ArcherHeadShapeCount; k++)
        {
            var a = Wearer(Rarity.Uncommon);
            a.Armour[(int)GearSlot.Head] = GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Uncommon, k, style: k);
            var h = Dress(a);
            yield return Run(h, SeedFrames);
            Close(h, $"cabeza_s{k}_frente", YawFront, HeadShotHeight, HeadShotSpan);
            Close(h, $"cabeza_s{k}_34", YawThreeQuarter, HeadShotHeight, HeadShotSpan);
            Object.Destroy(h.gameObject);
            yield return null;
        }

        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0f;
    }

    void Body(AdventurerFigure f, string name, float yaw, Vector3? at = null) =>
        Shot(name, at ?? f.transform.position - Vector3.up * StageOffsetUp, yaw, BodyAimHeight, BodySpan, W, H);

    void Close(AdventurerFigure f, string name, float yaw, float height, float span) =>
        Shot(name, f.transform.position - Vector3.up * StageOffsetUp, yaw, height, span, CloseSize, CloseSize);

    void Far(AdventurerFigure f, string name) =>
        Shot(name, f.transform.position - Vector3.up * StageOffsetUp, YawFar, BodyAimHeight, BodySpan, W, H, FarDistance);

    void Shot(string name, Vector3 floor, float yaw, float height, float span, int width, int tall, float distance = ShotDistance)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 2f * Mathf.Atan(span * 0.5f / distance) * Mathf.Rad2Deg;
        cam.farClipPlane = FarClip;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        var aim = floor + Vector3.up * height;
        var from = aim + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * distance;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(aim - from));
        Save(Render(cam, width, tall), name);
        Object.Destroy(cam.gameObject);
    }

    static Texture2D Render(Camera cam, int width, int height)
    {
        var rt = new RenderTexture(width, height, DepthBits, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
        {
            antiAliasing = AntiAliasingSamples
        };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        rt.Release();
        Object.Destroy(rt);
        return image;
    }

    static void Save(Texture2D image, string name)
    {
        File.WriteAllBytes(Path.Combine(Folder, "unity_" + name + ".jpg"), image.EncodeToJPG(JpgQuality));
        Object.Destroy(image);
    }

    static List<Object> StageSet()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * (FloorThickness * 0.5f);
        floor.transform.localScale = new Vector3(FloorSize, FloorThickness, FloorSize);
        floor.GetComponent<Renderer>().material.color = FloorColor;
        var fill = new GameObject("QA fill light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = FillIntensity;
        fill.transform.rotation = Quaternion.Euler(FillPitch, FillYaw, 0f);
        var key = new GameObject("QA key light").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = KeyIntensity;
        key.transform.rotation = Quaternion.Euler(KeyPitch, KeyYaw, 0f);
        return new List<Object> { floor, fill.gameObject, key.gameObject };
    }
}
