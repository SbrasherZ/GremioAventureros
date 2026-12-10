using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

// The woman Marksman's Common archer cloth set (arquera_comun.py): rules, rarity/seed/colour checks, shape and Sentada keys,
// boss/inventory preview wiring, bounds/floor checks, and gallery screenshots in docs/galeria/personajes/arquera_comun/unity_*.jpg.
public class ArcherSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "arquera_comun"));
    static readonly string Report = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "arquera_unity.txt"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0);
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    const int W = 900, H = 1600;
    const float FloorToleranceMetres = 0.03f;

    static Adventurer Wearer(Rarity rarity = Rarity.Common, int seed = 0, AdventurerClass cls = AdventurerClass.Marksman,
        Gender gender = Gender.Female, Armour weight = Armour.Cloth, params GearSlot[] slots)
    {
        var a = new Adventurer("Sylva", Rank.D) { Class = cls, Gender = gender };
        foreach (var slot in slots.Length > 0 ? slots : Slots) a.Armour[(int)slot] = GearItem.OfArmour(slot, weight, rarity, seed);
        return a;
    }

    static AdventurerFigure Dress(Adventurer a)
    {
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        return AdventurerFigure.Create(go.transform, a);
    }

    static string[] Worn(AdventurerFigure f) => f.Armour == null ? Array.Empty<string>() : f.Armour.Renderers.Where(r => r).Select(r => r.name).ToArray();
    static bool Any(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsArcher);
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
        var boots = f.Armour.Renderers.FirstOrDefault(r => r != null && HeavyArmour.IsArcherBoots(r.name));
        Assert.IsNotNull(boots, $"{context}: boots renderer present");
        Assert.IsTrue(f.Armour.Heel.HasValue && f.Armour.Heel.Value.hipLift > 0f && Mathf.Approximately(f.Armour.Heel.Value.footDeg, 0f),
            $"{context}: stands flat on boot soles");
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
        var all = Dress(Wearer(seed: 0));
        all.Tick(Time.deltaTime, null, false);
        yield return null;

        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherTopPrefix + "0_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherBracers + "_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherLegsPrefix + "0_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.ArcherBoots + "_f");
        Assert.IsFalse(AnyMage(all), "woman Marksman in Common cloth wears arquera instead of maga_comun");
        Assert.IsFalse(AnyWitch(all), "woman Marksman in Common cloth does not wear bruja");
        Assert.IsFalse(HasTunic(all), "woman wears arquera instead of tunica_maga");
        Assert.IsFalse(Worn(all).Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), "full archer set covers uniform");
        AssertValidBounds(all, "full s0");

        var chestSmr = all.Armour.Renderers.First(r => HeavyArmour.IsArcherTop(r.name));
        var bracersSmr = all.Armour.Renderers.First(r => HeavyArmour.IsArcherBracers(r.name));
        var legsSmr = all.Armour.Renderers.First(r => HeavyArmour.IsArcherLegs(r.name));
        var bootsSmr = all.Armour.Renderers.First(r => HeavyArmour.IsArcherBoots(r.name));
        Assert.Greater(TrisOf(chestSmr), 0, "chest tris");
        Assert.Greater(TrisOf(bracersSmr), 0, "bracers tris");
        Assert.Greater(TrisOf(legsSmr), 0, "legs tris");
        Assert.Greater(TrisOf(bootsSmr), 0, "boots tris");

        // Skinned meshes with bone weights and shape keys; what hangs free (libre > 0) is on a Unity Cloth, the rest is not.
        // s0 = tunic + collar + wraps + capelet, leaf skirt: its chest and legs hang cloth (the behaviour changed 2026-12-09: it had none).
        Assert.IsNotNull(chestSmr.GetComponent<Cloth>(), "s0 chest: the capelet and tunic skirt hang on a Cloth");
        Assert.IsNotNull(legsSmr.GetComponent<Cloth>(), "s0 legs: the leaf skirt hangs on a Cloth");
        Assert.IsNull(bracersSmr.GetComponent<Cloth>(), "bracers hang nothing");
        Assert.IsNull(bootsSmr.GetComponent<Cloth>(), "boots hang nothing");
        // seed 25 (k = 1) = crop top + V neck, no sleeves, no capelet: nothing in its chest hangs, so no Cloth
        var crop = Dress(Wearer(seed: 1, slots: GearSlot.Chest));
        yield return null;
        Assert.IsNull(crop.Armour.Renderers.First(r => HeavyArmour.IsArcherTop(r.name)).GetComponent<Cloth>(), "crop chest without capelet has no Cloth");
        Object.Destroy(crop.gameObject);
        yield return null;

        // Boots stand on the floor; conservative CoverSkin bands cover bust, shorts, forearm and boots without covering belly or thighs.
        AssertBootsStandOnFloor(all, "full s0");
        Assert.IsTrue(Covers(all, 1.17f, 1.25f, 0.15f), "collar bust skin covered");
        Assert.IsTrue(Covers(all, 0.89f, 0.96f, 0.20f), "shorts zone skin covered");
        Assert.IsTrue(CoversRange(all, 1.25f, 1.45f, 0.43f, 0.54f), "forearm under bracers covered");
        Assert.IsTrue(Covers(all, 0.14f, 0.43f, 0.20f), "boots skin covered");
        Assert.IsFalse(Covers(all, 0.98f, 1.12f, 0.15f), "belly stays uncovered");
        Assert.IsFalse(Covers(all, 0.46f, 0.84f, 0.20f), "thighs above boots stay uncovered");

        // Halter variant (s3) leaves upper chest/shoulders uncovered so bare shoulders/back are not hidden.
        var s3 = Dress(Wearer(seed: 3));
        yield return null;
        Assert.IsFalse(Covers(s3, 1.17f, 1.25f, 0.15f), "halter variant leaves chest skin uncovered");
        Assert.IsTrue(Covers(s3, 0.89f, 0.96f, 0.20f), "halter variant still covers shorts zone");
        Object.Destroy(s3.gameObject);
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

        // Slot by slot: Archer chest does NOT cover legs (skirt+shoes remain); Archer legs hides uniform skirt (top+shoes remain).
        var slotExpected = new (GearSlot slot, string[] expected, int uniformCount)[]
        {
            (GearSlot.Chest, new[] { HeavyArmour.ArcherTopPrefix + "0_f" }, 2),
            (GearSlot.Hands, new[] { HeavyArmour.ArcherBracers + "_f" }, 3),
            (GearSlot.Legs, new[] { HeavyArmour.ArcherLegsPrefix + "0_f" }, 2),
            (GearSlot.Feet, new[] { HeavyArmour.ArcherBoots + "_f" }, 2),
            (GearSlot.Head, new[] { HeavyArmour.ArcherHeadPrefix + "0_f" }, 3), // Style 0: the headband
        };
        foreach (var (slot, expected, uniformCount) in slotExpected)
        {
            var one = Dress(Wearer(slots: slot));
            yield return null;
            CollectionAssert.AreEquivalent(expected, Worn(one).Where(n => HeavyArmour.IsArcher(n) && !n.EndsWith("_fijo", StringComparison.Ordinal)), $"slot {slot}"); // _fijo: the fitted half Cloth splits off
            Assert.IsFalse(AnyMage(one), $"slot {slot} never adds maga_comun on Marksman Common cloth");
            Assert.IsFalse(AnyWitch(one), $"slot {slot} never adds bruja on Common cloth");
            Assert.IsFalse(HasTunic(one), $"slot {slot} never adds tunica_maga on a woman");
            Assert.AreEqual(uniformCount, Worn(one).Count(n => n.StartsWith("uniforme", StringComparison.Ordinal)), $"{slot}: expected uniform piece count");
            Object.Destroy(one.gameObject);
            yield return null;
        }

        // Archer chest does NOT hide other Legs pieces; Common mage chest still hides Archer legs.
        var archerChestLeatherLegs = Wearer(Rarity.Common, slots: GearSlot.Chest);
        archerChestLeatherLegs.Armour[(int)GearSlot.Legs] = GearItem.OfArmour(GearSlot.Legs, Armour.Leather, Rarity.Rare, 0);
        var acll = Dress(archerChestLeatherLegs);
        yield return null;
        Assert.IsTrue(Worn(acll).Any(HeavyArmour.IsArcherTop), "Archer chest shows");
        Assert.IsTrue(Worn(acll).Any(n => n.StartsWith("cuero_piernas_", StringComparison.Ordinal)), "Archer chest does not hide legs piece");
        Object.Destroy(acll.gameObject);
        yield return null;

        var mageChestArcherLegs = Wearer(Rarity.Common, cls: AdventurerClass.Sorcerer, slots: GearSlot.Chest);
        mageChestArcherLegs.Armour[(int)GearSlot.Legs] = GearItem.OfArmour(GearSlot.Legs, Armour.Cloth, Rarity.Common, 0);
        var mcal = Dress(mageChestArcherLegs);
        yield return null;
        Assert.IsTrue(Worn(mcal).Any(HeavyArmour.IsMageTop), "Sorcerer Common cloth chest shows maga_comun");
        Assert.IsFalse(Worn(mcal).Any(HeavyArmour.IsArcherLegs), "Sorcerer Common mage chest covers legs");
        Object.Destroy(mcal.gameObject);
        yield return null;

        int meshes = Loose<Mesh>(), materials = Loose<Material>();
        var again = Dress(Wearer());
        yield return null;
        Object.Destroy(again.gameObject);
        yield return null;
        yield return null;
        Assert.LessOrEqual(Loose<Mesh>(), meshes, "loose meshes");
        Assert.LessOrEqual(Loose<Material>(), materials, "loose materials");
    }

    [UnityTest]
    public IEnumerator CommonAndUncommonWearArcherRareWearsWitchSorcererKeepsMageBrawlerKeepsCraneAndSeedPicksVariant()
    {
        // Common, Uncommon and Rare on a woman Marksman in Cloth wear arquera_; Epic and up wear the Witch set (bruja_); neither wears maga_comun or tunica_maga.
        foreach (Rarity r in Enum.GetValues(typeof(Rarity)))
        {
            var f = Dress(Wearer(r, seed: 0));
            var boss = Model(35, r, seed: 0);
            yield return null;
            bool expectArcher = r <= Rarity.Rare;
            Assert.AreEqual(expectArcher, Any(f), $"figure Marksman in {r} cloth");
            Assert.AreEqual(expectArcher, Any(boss), $"boss Marksman in {r} cloth");
            Assert.AreEqual(!expectArcher, AnyWitch(f), $"figure Marksman in {r} cloth bruja");
            Assert.AreEqual(!expectArcher, AnyWitch(boss), $"boss Marksman in {r} cloth bruja");
            Assert.IsFalse(AnyMage(f), $"figure Marksman in {r} cloth never wears maga_comun");
            Assert.IsFalse(AnyMage(boss), $"boss Marksman in {r} cloth never wears maga_comun");
            Assert.IsFalse(HasTunic(f), $"figure in {r} cloth does not wear tunica_maga");
            Assert.IsFalse(HasTunic(boss), $"boss in {r} cloth does not wear tunica_maga");
            AssertValidBounds(f, $"figure {r}");
            AssertValidBounds(boss, $"boss {r}");
            Object.Destroy(f.gameObject);
            Object.Destroy(boss.transform.root.gameObject);
            yield return null;
        }

        // A woman Sorcerer in Common Cloth still wears maga_comun and never arquera or bruja.
        var sorcerer = Dress(Wearer(Rarity.Common, seed: 0, AdventurerClass.Sorcerer, Gender.Female, Armour.Cloth));
        yield return null;
        Assert.IsTrue(AnyMage(sorcerer), "woman Sorcerer in Common cloth keeps maga_comun");
        Assert.IsFalse(Any(sorcerer), "woman Sorcerer does not wear arquera");
        Assert.IsFalse(AnyWitch(sorcerer), "woman Sorcerer in Common cloth does not wear bruja");
        Object.Destroy(sorcerer.gameObject);
        yield return null;

        // A man Marksman in Common Cloth wears his own arquera pieces (_m), elven at seed 0 and human at seed 8, no tunica_maga.
        foreach (var (seed, h) in new[] { (0, ""), (8, HeavyArmour.ArcherHumanTag) })
        {
            var man = Dress(Wearer(Rarity.Common, seed, AdventurerClass.Marksman, Gender.Male, Armour.Cloth));
            yield return null;
            var manWorn = Worn(man);
            foreach (var piece in new[] { $"arquera_pecho_s{seed}_m", $"arquera_piernas_s{seed}_m", $"arquera_brazales{h}_m", $"arquera_botas{h}_m" })
                CollectionAssert.Contains(manWorn, piece, $"man seed {seed} wears {piece}");
            Assert.IsFalse(HasTunic(man), $"man seed {seed} no longer wears tunica_maga");
            AssertBootsStandOnFloor(man, $"man seed {seed}");
            // His body keys the workshop pieces lack push their proxies (HeavyArmour.MaleKeyProxies): the belly cannot come through the tunic.
            var skin = man.Human.SkinRenderer;
            float belly = skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex("Belly_Big"));
            var chest = man.Armour.Renderers.First(r => r != null && r.name == $"arquera_pecho_s{seed}_m");
            float heavy = chest.GetBlendShapeWeight(chest.sharedMesh.GetBlendShapeIndex("Weight_Heavy"));
            Assert.GreaterOrEqual(heavy, Mathf.Min(100f, belly * 0.78f) - 0.5f, $"man seed {seed}: Belly_Big {belly:0} pushes the tunic's Weight_Heavy");
            // arms and shoulders copied from the skin, not pushed into his doubled-deltoid Muscle_High (it ballooned the shoulder tips)
            foreach (string key in new[] { "Arms_Thick", "Shoulders_Wide" })
            {
                int k = chest.sharedMesh.GetBlendShapeIndex(key);
                Assert.GreaterOrEqual(k, 0, $"man seed {seed}: the tunic gets the skin's {key}");
                Assert.AreEqual(skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex(key)), chest.GetBlendShapeWeight(k), 0.01f, key);
            }
            Assert.AreEqual(skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex("Muscle_High")),
                chest.GetBlendShapeWeight(chest.sharedMesh.GetBlendShapeIndex("Muscle_High")), 0.01f, "Muscle_High is the body's own");
            Object.Destroy(man.gameObject);
            yield return null;
        }

        // A man Marksman in Uncommon Cloth wears his own ranger set (arquero_poco_m.py, 2026-12-09), not tunica_maga.
        var manUncommon = Dress(Wearer(Rarity.Uncommon, seed: 0, AdventurerClass.Marksman, Gender.Male, Armour.Cloth));
        yield return null;
        Assert.IsFalse(Any(manUncommon), "man in Uncommon does not wear arquera");
        Assert.IsFalse(HasTunic(manUncommon), "man in Uncommon no longer wears tunica_maga");
        Assert.IsTrue(Worn(manUncommon).Any(n => n.StartsWith(HeavyArmour.ArcherManUncommonPrefix, StringComparison.Ordinal)), "man in Uncommon wears the ranger set");
        Object.Destroy(manUncommon.gameObject);
        yield return null;

        // A woman Brawler keeps her Crane cloth set priority over arquera and maga_comun.
        var brawler = Dress(Wearer(Rarity.Common, seed: 0, AdventurerClass.Brawler, Gender.Female, Armour.Cloth));
        yield return null;
        Assert.IsFalse(Any(brawler), "woman Brawler keeps Crane instead of arquera");
        Assert.IsTrue(Worn(brawler).Any(n => n.StartsWith("luchador_", StringComparison.Ordinal)), "woman Brawler wears Crane pieces");
        Object.Destroy(brawler.gameObject);
        yield return null;

        // Non-Cloth armour weights never wear arquera.
        foreach (var weight in new[] { Armour.Plate, Armour.Mail, Armour.Leather })
        {
            var nonCloth = Dress(Wearer(Rarity.Common, seed: 0, AdventurerClass.Marksman, Gender.Female, weight));
            yield return null;
            Assert.IsFalse(Any(nonCloth), $"woman Marksman in {weight} should not wear arquera");
            Object.Destroy(nonCloth.gameObject);
            yield return null;
        }

        // Seed picks chest and legs variants k = seed mod 8 and cloth palette without mutating imported prefab materials.
        var prefabS0 = Resources.Load<GameObject>("Armaduras/arquera_pecho_s0_f");
        Assert.IsNotNull(prefabS0, "arquera_pecho_s0_f prefab loaded");
        var importedLinen = prefabS0.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .SelectMany(r => r.sharedMaterials)
            .First(m => m.name.StartsWith(HeavyArmour.ArcherMatLinen, StringComparison.OrdinalIgnoreCase)
                && !m.name.StartsWith(HeavyArmour.ArcherMatLinen2, StringComparison.OrdinalIgnoreCase));
        Color beforeImportedLinen = importedLinen.GetColor("_BaseColor");

        var seenChest = new HashSet<string>();
        var seenLegs = new HashSet<string>();
        var seenLinenColors = new HashSet<Color>();
        for (int seed = 0; seed < HeavyArmour.ArcherVariantCount; seed++)
        {
            var vf = Dress(Wearer(Rarity.Common, seed: seed));
            yield return null;
            string expectedChest = $"{HeavyArmour.ArcherTopPrefix}{seed}_f";
            string expectedLegs = $"{HeavyArmour.ArcherLegsPrefix}{seed}_f";
            CollectionAssert.Contains(Worn(vf), expectedChest, $"seed {seed} chest variant");
            string tag = seed >= HeavyArmour.ArcherElvenVariants ? HeavyArmour.ArcherHumanTag : "";     // human looks wear plain bracers and boots
            CollectionAssert.Contains(Worn(vf), HeavyArmour.ArcherBracers + tag + "_f", $"seed {seed} bracers");
            CollectionAssert.Contains(Worn(vf), expectedLegs, $"seed {seed} legs variant");
            CollectionAssert.Contains(Worn(vf), HeavyArmour.ArcherBoots + tag + "_f", $"seed {seed} boots");
            Assert.IsFalse(AnyMage(vf), $"seed {seed} no maga_comun");
            Assert.IsFalse(HasTunic(vf), $"seed {seed} no tunica_maga");
            AssertValidBounds(vf, $"seed {seed}");
            var chestSmr = vf.Armour.Renderers.First(r => r.name == expectedChest);
            var linenMat = chestSmr.sharedMaterials.First(m => m.name.StartsWith(HeavyArmour.ArcherMatLinen, StringComparison.OrdinalIgnoreCase)
                && !m.name.StartsWith(HeavyArmour.ArcherMatLinen2, StringComparison.OrdinalIgnoreCase));
            seenChest.Add(chestSmr.sharedMesh.name);
            seenLegs.Add(vf.Armour.Renderers.First(r => r.name == expectedLegs).sharedMesh.name);
            seenLinenColors.Add(linenMat.GetColor("_BaseColor"));
            Object.Destroy(vf.gameObject);
            yield return null;
        }
        Assert.AreEqual(HeavyArmour.ArcherVariantCount, seenChest.Count, "all 12 seeds pick distinct chest variants");
        Assert.AreEqual(HeavyArmour.ArcherVariantCount, seenLegs.Count, "all 12 seeds pick distinct legs variants");
        Assert.AreEqual(8, seenLinenColors.Count, "seeds cover the 4 elven and 4 human archer linen palettes");
        Assert.AreEqual(beforeImportedLinen, importedLinen.GetColor("_BaseColor"), "imported linen material was not mutated");
    }

    // The Head slot (arquera_cabeza.py): Style 0..3 = headband, cap, hood, circlet; the worn piece's Style is not lost on the way.
    static Adventurer WithHead(int style, bool fullSet = false)
    {
        var a = fullSet ? Wearer() : Wearer(slots: GearSlot.Head);
        a.Armour[(int)GearSlot.Head] = GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Common, style, style: style);
        return a;
    }

    const float HeadTopMin = 0.12f, HeadTopMax = 0.45f;   // m over the Head joint: the piece's top reaches over the skull, not into the sky
    const float HeadLowMin = -0.16f, HeadLowMax = 0.20f;  // m over the Head joint: its bottom is by the brow or neckline, not on the chest
    const float HeadHalfWidthMin = 0.07f, HeadHalfWidthMax = 0.25f; // m: wider than the skull inside it, not a plate
    const float HeadCentreOffMax = 0.10f;                 // m: its middle is over the head's axis
    const float HeadWeightedShare = 0.3f;                 // of the vertices that the Head bone leads

    [UnityTest]
    public IEnumerator EachHeadShapeSitsOverTheHeadAndTheHairFollowsItsRule()
    {
        foreach (int k in new[] { HeavyArmour.ArcherHeadBand, HeavyArmour.ArcherHeadCap, HeavyArmour.ArcherHeadHood, HeavyArmour.ArcherHeadCirclet })
        {
            var f = Dress(WithHead(k));
            f.Tick(Time.deltaTime, null, false);
            yield return null;

            string name = HeavyArmour.ArcherHeadPrefix + k + "_f";
            CollectionAssert.Contains(Worn(f), name, $"shape {k} loads");
            var smr = f.Armour.Renderers.First(r => r != null && r.name == name);
            var weights = smr.sharedMesh.boneWeights;
            int head = Array.FindIndex(smr.bones, b => b != null && b.name == "Head");
            Assert.GreaterOrEqual(head, 0, $"shape {k}: skinned to the Head bone");
            Assert.Greater(weights.Count(w => w.boneIndex0 == head) / (float)weights.Length, HeadWeightedShare, $"shape {k}: Head weights");

            var joint = f.Human.Bone("Head").position;
            var b = smr.bounds;
            Assert.That(b.max.y - joint.y, Is.InRange(HeadTopMin, HeadTopMax), $"shape {k}: top over the head");
            Assert.That(b.min.y - joint.y, Is.InRange(HeadLowMin, HeadLowMax), $"shape {k}: bottom by the brow or neck");
            Assert.That(b.extents.x, Is.InRange(HeadHalfWidthMin, HeadHalfWidthMax), $"shape {k}: not inside the skull, not a plate");
            Assert.Less(Vector2.Distance(new Vector2(b.center.x, b.center.z), new Vector2(joint.x, joint.z)), HeadCentreOffMax, $"shape {k}: over the head's axis");

            // The hair: cap tucked under its band, hood tucked inside it; headband and circlet press only the hair at their
            // height inside them (2026-12-06: long hair covered the headband in pieces), and only if some crossed them.
            var hair = f.Human.HairRenderer;
            Assert.IsNotNull(hair, $"shape {k}: has hair");
            bool tucked = hair.sharedMesh.name.EndsWith("(tucked)", StringComparison.Ordinal);
            if (k == HeavyArmour.ArcherHeadCap || k == HeavyArmour.ArcherHeadHood) Assert.IsTrue(tucked, $"shape {k}: hair tucked");
            else Assert.AreEqual(HeavyArmour.BandTucked > 0, tucked, $"shape {k}: hair pressed under the band only when it crossed it");
            if (k == HeavyArmour.ArcherHeadCap) Assert.AreEqual(0, f.Armour.HatCrossings, "cap: no hair through the felt");
            AssertValidBounds(f, $"head shape {k}");

            Object.Destroy(f.gameObject);
            yield return null;
        }

        // Style is kept by the item (and by the save: Save.Of(GearItem) passes it back to OfArmour).
        var saved = GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Common, 5, style: 2);
        Assert.AreEqual(2, saved.Style);
        Assert.AreEqual(HeavyArmour.ArcherHeadHood, HeavyArmour.ArcherHeadShape(saved));
    }

    [UnityTest]
    public IEnumerator BodyShapeKeysAndSentadaKeyFollowBody()
    {
        var flat = Model(0);
        var full = Model(100);
        yield return null;

        var chestFlat = flat.Armour.Renderers.First(r => HeavyArmour.IsArcherTop(r.name));
        var chestFull = full.Armour.Renderers.First(r => HeavyArmour.IsArcherTop(r.name));
        int bustMaxIdx = chestFlat.sharedMesh.GetBlendShapeIndex("Bust_Max");
        Assert.GreaterOrEqual(bustMaxIdx, 0, "Bust_Max shape key present");
        Assert.Less(chestFlat.GetBlendShapeWeight(bustMaxIdx), 1f, "bust 0 -> Bust_Max at 0");
        Assert.Greater(chestFull.GetBlendShapeWeight(bustMaxIdx), 99f, "chest 100 -> Bust_Max at 100");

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
        Assert.Greater(maxFwdFull, maxFwdFlat + 0.01f, "bust shape key moves chest geometry forward");
        Object.Destroy(meshFlat);
        Object.Destroy(meshFull);

        // Sentada key on archer legs stays 0 when standing or running (one leg forward), engages only when both thighs sit.
        var legsFlat = flat.Armour.Renderers.First(r => HeavyArmour.IsArcherLegs(r.name));
        int sentada = legsFlat.sharedMesh.GetBlendShapeIndex("Sentada");
        Assert.GreaterOrEqual(sentada, 0, "Sentada key present on archer legs");
        Assert.Less(legsFlat.GetBlendShapeWeight(sentada), 1f, "standing Sentada is 0");

        var leftThigh = flat.Human.Bone("LeftUpperLeg");
        var rightThigh = flat.Human.Bone("RightUpperLeg");
        var restL = leftThigh.rotation;
        var restR = rightThigh.rotation;
        Vector3 axis = Vector3.Cross(Vector3.up, flat.Facing);
        float oneLegOnly = 0f, bothSeated = 0f;
        foreach (float turn in new[] { -90f, 90f })
        {
            leftThigh.rotation = Quaternion.AngleAxis(turn, axis) * restL;
            rightThigh.rotation = restR;
            flat.Armour.DriveSitKeys();
            oneLegOnly = Mathf.Max(oneLegOnly, legsFlat.GetBlendShapeWeight(sentada));

            rightThigh.rotation = Quaternion.AngleAxis(turn, axis) * restR;
            flat.Armour.DriveSitKeys();
            bothSeated = Mathf.Max(bothSeated, legsFlat.GetBlendShapeWeight(sentada));
        }
        Assert.Less(oneLegOnly, 1f, "single-thigh swing keeps Sentada off");
        Assert.Greater(bothSeated, 85f, "both thighs seated engages Sentada");

        Object.Destroy(flat.transform.root.gameObject);
        Object.Destroy(full.transform.root.gameObject);
        yield return null;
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
            for (int c = 0; c < 4; c++)
            {
                var box = block.GetVector("_Cover" + c);
                if (box.x <= low && box.y >= high && box.z <= innerSide && box.w >= outerSide) return true;
            }
        }
        return false;
    }

    static CharacterLook Look(int chest, params (string key, int value)[] more)
    {
        var look = new CharacterLook { Name = "Prueba", Female = true, Values = new Dictionary<string, int> { { "chest", chest }, { "height", 50 }, { "hair_style", 3 } } };
        foreach (var (key, value) in more) look.Set(key, value);
        return look;
    }

    static readonly MethodInfo BuildBoss = typeof(GuildBootstrap).GetMethod("BuildBossCombatFigure", BindingFlags.NonPublic | BindingFlags.Static);

    static AdventurerFigure BossFigure(int chest, AdventurerClass? cls, Rarity rarity = Rarity.Common, int seed = 0, params (string key, int value)[] more)
    {
        var go = new GameObject("Jefa");
        go.transform.position = Stage + Vector3.up;
        var gear = BossGear.Starter();
        foreach (var slot in Slots) gear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, rarity, seed);
        return (AdventurerFigure)BuildBoss.Invoke(null, new object[] { go.transform, Look(chest, more), gear, false, cls });
    }

    static AdventurerFigure Model(int chest, Rarity rarity = Rarity.Common, int seed = 0, params (string key, int value)[] more) =>
        BossFigure(chest, AdventurerClass.Marksman, rarity, seed, more);

    [UnityTest]
    public IEnumerator TheBossWearsItInTheArenaAndTheInventoryAsAWomanMarksman()
    {
        foreach (var cls in new AdventurerClass?[] { AdventurerClass.Marksman, AdventurerClass.Sorcerer, AdventurerClass.Warrior, AdventurerClass.Brawler, null })
        {
            var f = BossFigure(35, cls);
            yield return null;
            Assert.AreEqual(cls == AdventurerClass.Marksman, Any(f), $"{cls} arquera");
            Assert.AreEqual(cls != AdventurerClass.Marksman && cls != AdventurerClass.Brawler, AnyMage(f), $"{cls} maga_comun");
            Assert.IsFalse(AnyWitch(f), $"{cls}: no bruja in Common cloth");
            Assert.IsFalse(HasTunic(f), $"{cls}: no tunica_maga");
            Assert.IsNull(HeavyArmour.CivilPieces);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }

        const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, All);
        void Call(string name) => typeof(GuildBootstrap).GetMethod(name, All, null, Type.EmptyTypes, null).Invoke(Game, null);
        Directory.CreateDirectory(Folder);
        Game.Guild.PlayerLook = Look(35);
        Game.Guild.BossClass = AdventurerClass.Marksman;
        Call("SpawnPlayerBody");
        foreach (var slot in Slots) Game.Guild.PlayerGear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, Rarity.Common, 2);
        Time.timeScale = 1f;
        Call("OpenInventoryMenu");
        Field("inventoryCivilTab").SetValue(Game, false);
        Field("inventoryPreviewDirty").SetValue(Game, true);
        for (int i = 0; i < 60; i++) yield return null;
        var figure = (AdventurerFigure)Field("inventoryPreviewFigure").GetValue(Game);
        Assert.IsTrue(figure && Any(figure), "worn in the preview");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.ArcherTopPrefix + "2_f");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.ArcherBracers + "_f");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.ArcherLegsPrefix + "2_f");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.ArcherBoots + "_f");
        Assert.IsFalse(AnyMage(figure), "preview does not show maga_comun");
        Assert.IsFalse(AnyWitch(figure), "preview does not show bruja");
        Assert.IsFalse(HasTunic(figure), "preview does not show tunica_maga");
        Assert.IsFalse(Worn(figure).Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), "covers uniform");
        AssertValidBounds(figure, "inventory preview");
        var rt = (RenderTexture)Field("inventoryPreviewTex").GetValue(Game);
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        Save(image, "inventario");
    }

    static Adventurer DressWearer(int seed, AdventurerClass cls = AdventurerClass.Marksman, Gender gender = Gender.Female)
    {
        var a = Wearer(Rarity.Common, seed, cls, gender, Armour.Cloth, GearSlot.Hands, GearSlot.Feet);
        a.Armour[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Common, seed, style: GearTuning.DressStyle);
        return a;
    }

    static AdventurerFigure DressBoss(int chest, int seed)
    {
        var go = new GameObject("Jefa");
        go.transform.position = Stage + Vector3.up;
        var gear = BossGear.Starter();
        foreach (var slot in new[] { GearSlot.Hands, GearSlot.Feet }) gear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, Rarity.Common, seed);
        gear.Armour[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Common, seed, style: GearTuning.DressStyle);
        return (AdventurerFigure)BuildBoss.Invoke(null, new object[] { go.transform, Look(chest), gear, false, (AdventurerClass?)AdventurerClass.Marksman });
    }

    [UnityTest]
    public IEnumerator ADressShowsInOnePieceAndOthersSeeItsChestAndLegs()
    {
        // The woman Marksman: one arquera_vestido model, no separate top or legs, no uniform underneath.
        foreach (int seed in HeavyArmour.ArcherDressLooks)
        {
            var f = Dress(DressWearer(seed));
            yield return null;
            var worn = Worn(f);
            CollectionAssert.Contains(worn, $"{HeavyArmour.ArcherDressPrefix}{seed}_f", $"seed {seed}");
            Assert.IsFalse(worn.Any(HeavyArmour.IsArcherLegs), $"seed {seed}: no separate legs");
            Assert.IsFalse(worn.Any(n => n.StartsWith(HeavyArmour.ArcherTopPrefix, StringComparison.Ordinal)), $"seed {seed}: no separate top");
            Assert.IsFalse(worn.Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), $"seed {seed}: the skirt covers the uniform");
            AssertValidBounds(f, $"dress {seed}");
            Object.Destroy(f.gameObject);
            yield return null;
        }
        // A tunic seed keeps its look; a crop-top seed takes the tunic in its place, elven to elven and human to human.
        CollectionAssert.AreEqual(new[] { 0, 0, 2, 2, 4, 4, 7, 7, 8, 9, 8, 9 }, Enumerable.Range(0, 12).Select(HeavyArmour.ArcherDressLookOf).ToArray());

        // A man Marksman sees the dress as his top and legs of that look.
        var man = Dress(DressWearer(2, gender: Gender.Male));
        yield return null;
        CollectionAssert.Contains(Worn(man), HeavyArmour.ArcherTopPrefix + "2_m");
        CollectionAssert.Contains(Worn(man), HeavyArmour.ArcherLegsPrefix + "2_m");
        Object.Destroy(man.gameObject);
        yield return null;

        // Any other wearer sees a chest and legs: the empty Legs slot is drawn as the dress's twin.
        var sorcerer = DressWearer(0, AdventurerClass.Sorcerer);
        Assert.IsNotNull(HeavyArmour.ShownArmour(sorcerer.Armour, true, AdventurerClass.Sorcerer)[(int)GearSlot.Legs], "a Sorcerer's dress shows legs");
        Assert.IsNull(HeavyArmour.ShownArmour(DressWearer(0).Armour, true, AdventurerClass.Marksman)[(int)GearSlot.Legs], "the archer's dress has its own skirt");
        var mage = Dress(sorcerer);
        yield return null;
        Assert.IsTrue(AnyMage(mage), "the Sorcerer keeps maga_comun");
        AssertValidBounds(mage, "Sorcerer in a dress");
        Object.Destroy(mage.gameObject);
        yield return null;

        // The boss in the arena wears it too.
        var boss = DressBoss(35, 4);
        yield return null;
        CollectionAssert.Contains(Worn(boss), HeavyArmour.ArcherDressPrefix + "4_f");
        Assert.IsFalse(Worn(boss).Any(HeavyArmour.IsArcherLegs), "boss: no separate legs");
        Object.Destroy(boss.transform.root.gameObject);
        yield return null;
    }

    // Before (tunic over a separate skirt, now cut short) and after (the dress), side by side by look.
    [UnityTest, Timeout(1200000)]
    public IEnumerator CaptureTheDresses()
    {
        yield return Open();
        var set = StageSet();
        foreach (int seed in HeavyArmour.ArcherDressLooks)
        {
            var before = Model(35, Rarity.Common, seed);
            yield return Run(before, 30);
            Body(before, $"vestido_s{seed}_antes", -35);
            Object.Destroy(before.transform.root.gameObject);
            var f = Dress(DressWearer(seed));
            yield return Run(f, 30);
            Body(f, $"vestido_s{seed}_34", -35);
            Body(f, $"vestido_s{seed}_espalda", 160);
            if (seed == 0)
            {
                Body(f, "vestido_s0_perfil", -90);
                yield return Run(f, 90, 1.4f);
                Body(f, "vestido_s0_caminando", -60);
                f.transform.position = Stage + Vector3.up;
                f.Sit();
                yield return Run(f, 180);
                var seat = f.Human.Bone("Hips").position;
                Shot("vestido_s0_sentada", new Vector3(seat.x, Stage.y - 0.35f, seat.z), -40, 0.84f, 1.95f, W, H);
            }
            Object.Destroy(f.gameObject);
            yield return null;
        }
        // The same adventurer in the separate set (short tunic and skirt), and the body keys her figure draws with.
        var apart = Dress(Wearer(Rarity.Common, 0));
        yield return Run(apart, 30);
        Body(apart, "vestido_s0_antes_aventurera", -35);
        var skin = apart.Human.SkinRenderer;
        Debug.Log("ARQUERA cuerpo: " + string.Join(", ", Enumerable.Range(0, skin.sharedMesh.blendShapeCount)
            .Where(i => skin.GetBlendShapeWeight(i) > 0.5f).Select(i => $"{skin.sharedMesh.GetBlendShapeName(i)} {skin.GetBlendShapeWeight(i):0}")));
        Object.Destroy(apart.gameObject);
        var bust = DressBoss(100, 0);
        yield return Run(bust, 30);
        Body(bust, "vestido_s0_busto100", -35);
        Close(bust, "vestido_s0_busto100_frente", 0, 1.22f, 0.62f);
        Object.Destroy(bust.transform.root.gameObject);
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    // Sylva's body keys the women's workshop pieces lack (belly, arms...) push Weight_Heavy (HeavyArmour.FemaleKeyProxies).
    // "antes" puts back the plain by-name sync the figure had before, "despues" the real one.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureWomanProxies()
    {
        yield return Open();
        var set = StageSet();
        var outfits = new (string name, Adventurer wearer)[]
        {
            ("arquera", Wearer(Rarity.Common, 0)), ("vestido", DressWearer(0)),
            ("maga", Wearer(Rarity.Common, 0, AdventurerClass.Sorcerer)), ("bruja", Wearer(Rarity.Rare, 0, AdventurerClass.Sorcerer)),
        };
        foreach (var (name, wearer) in outfits)
        {
            var f = Dress(wearer);
            yield return Run(f, 30);
            var skin = f.Human.SkinRenderer;
            float Key(string k) { int i = skin.sharedMesh.GetBlendShapeIndex(k); return i < 0 ? 0f : skin.GetBlendShapeWeight(i); }
            foreach (var smr in f.Armour.Renderers)
                if (smr != null)
                    for (int i = 0; i < smr.sharedMesh.blendShapeCount; i++)
                        smr.SetBlendShapeWeight(i, Key(smr.sharedMesh.GetBlendShapeName(i)));
            yield return null; // the skinned meshes take the new weights on the next frame
            Body(f, $"proxies_{name}_antes", -35);
            Close(f, $"proxies_{name}_antes_frente", 0, 1.15f, 0.8f);
            f.Armour.SyncShapes();
            yield return null;
            Body(f, $"proxies_{name}_despues", -35);
            Close(f, $"proxies_{name}_despues_frente", 0, 1.15f, 0.8f);
            Debug.Log($"PROXIES {name}: " + string.Join(", ", f.Armour.Renderers.Where(r => r != null && r.sharedMesh.GetBlendShapeIndex("Weight_Heavy") >= 0)
                .Select(r => $"{r.name} WH {r.GetBlendShapeWeight(r.sharedMesh.GetBlendShapeIndex("Weight_Heavy")):0}")) + " | body " + string.Join(", ",
                Enumerable.Range(0, skin.sharedMesh.blendShapeCount).Where(i => skin.GetBlendShapeWeight(i) > 0.5f && skin.sharedMesh.GetBlendShapeName(i).Contains("_"))
                .Select(i => $"{skin.sharedMesh.GetBlendShapeName(i)} {skin.GetBlendShapeWeight(i):0}")));
            float need = Mathf.Min(100f, Key("Weight_Heavy") + Mathf.Max(Key("Belly_Big") * 0.64f, Key("Arms_Thick") * 1.47f));
            var top = f.Armour.Renderers.First(r => r != null && (HeavyArmour.IsArcherTop(r.name) || HeavyArmour.IsMageTop(r.name) || HeavyArmour.IsWitchTop(r.name)));
            Assert.Less(top.sharedMesh.GetBlendShapeIndex("Belly_Big"), 0, $"{name}: {top.name} is a workshop piece without Belly_Big");
            float heavy = top.GetBlendShapeWeight(top.sharedMesh.GetBlendShapeIndex("Weight_Heavy"));
            Assert.GreaterOrEqual(heavy, need - 0.5f, $"{name}: belly {Key("Belly_Big"):0} and arms {Key("Arms_Thick"):0} push {top.name}'s Weight_Heavy");
            Object.Destroy(f.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    // ---------- Pictures (by eye) and times ----------

    readonly List<string> notes = new List<string>();

    static IEnumerator Run(AdventurerFigure f, int frames, float speed = 0f)
    {
        Time.timeScale = 1;
        for (int i = 0; i < frames; i++)
        {
            f.transform.position += Vector3.forward * (speed * Time.deltaTime);
            f.Tick(Time.deltaTime, speed > 0f ? (Vector3?)null : f.transform.position + Vector3.forward * 3f, false);
            yield return null;
        }
    }

    IEnumerator Open()
    {
        notes.Clear();
        Directory.CreateDirectory(Folder);
        Game.Guild.DayTime = Guild.TimeAt(12);
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
    }

    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureTheSet()
    {
        yield return Open();
        var set = StageSet();
        foreach (int chest in new[] { 35, 0, 70, 100 })
        {
            var f = Model(chest);
            yield return Run(f, 60);
            Body(f, $"busto{chest}_34", -35);
            Close(f, $"busto{chest}_frente", 0, 1.22f, 0.62f);
            Close(f, $"busto{chest}_perfil", -90, 1.22f, 0.62f);
            if (chest == 35)
            {
                Body(f, "frente", 0);
                Body(f, "perfil", -90);
                Body(f, "espalda", 180);
                Close(f, "cinturon", -30, 0.92f, 0.60f);
                Close(f, "capa", -25, 1.38f, 0.62f);
                Close(f, "espalda_cerca", 165, 1.25f, 0.65f);
                Close(f, "pies", -30, 0.24f, 0.55f);
                Far(f, "13m_cerca");
                f.SetDistant(true);
                yield return Run(f, 60);
                Far(f, "13m_lejos");
                f.SetDistant(false);
            }
            if (chest == 35 || chest == 100)
            {
                yield return Run(f, 90, 1.4f);
                Body(f, $"busto{chest}_caminando", -60);
                Body(f, $"busto{chest}_caminando_frente", -10);
                yield return Run(f, 90, 4.5f);
                Body(f, $"busto{chest}_corriendo", -60);
                yield return Run(f, 9, 4.5f);
                Body(f, $"busto{chest}_corriendo_frente", -15);
                yield return Run(f, 9, 4.5f);
                Body(f, $"busto{chest}_corriendo_atras", 150);
                f.transform.position = Stage + Vector3.up;
                f.Sit();
                yield return Run(f, 180);
                var seat = f.Human.Bone("Hips").position;
                foreach (int yaw in new[] { -40, 10, 150 }) Shot($"busto{chest}_sentada{yaw}", new Vector3(seat.x, Stage.y - 0.35f, seat.z), yaw, 0.84f, 1.95f, W, H);
            }
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }

        for (int seed = 0; seed < HeavyArmour.ArcherVariantCount; seed++)
        {
            var v = Model(35, Rarity.Common, seed);
            yield return Run(v, 30);
            Body(v, $"semilla_{seed}", -35);
            Object.Destroy(v.transform.root.gameObject);
            yield return null;
        }

        // The four head shapes on the full set, front and three-quarter, close on the head.
        for (int k = 0; k < HeavyArmour.ArcherHeadShapeCount; k++)
        {
            var h = Dress(WithHead(k, fullSet: true));
            yield return Run(h, 30);
            Close(h, $"cabeza_s{k}_frente", 0, HeadShotHeight, HeadShotSpan);
            Close(h, $"cabeza_s{k}_34", -35, HeadShotHeight, HeadShotSpan);
            Object.Destroy(h.gameObject);
            yield return null;
        }

        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    const float HeadShotHeight = 1.52f, HeadShotSpan = 0.5f; // m: where and how wide the head close-ups look

    [UnityTest, Timeout(1200000)]
    public IEnumerator CaptureTheMan()
    {
        yield return Open();
        var set = StageSet();
        foreach (int seed in new[] { 0, 8 })
        {
            string tag = seed == 0 ? "elfico" : "humano";
            var f = Dress(Wearer(Rarity.Common, seed, AdventurerClass.Marksman, Gender.Male, Armour.Cloth));
            yield return Run(f, 60);
            Body(f, $"hombre_{tag}_34", -35);
            Body(f, $"hombre_{tag}_frente", 0);
            Body(f, $"hombre_{tag}_perfil", -90);
            Body(f, $"hombre_{tag}_espalda", 180);
            yield return Run(f, 90, 1.4f);
            Body(f, $"hombre_{tag}_caminando", -60);
            f.transform.position = Stage + Vector3.up;
            f.Sit();
            yield return Run(f, 180);
            var seat = f.Human.Bone("Hips").position;
            Shot($"hombre_{tag}_sentado", new Vector3(seat.x, Stage.y - 0.35f, seat.z), -40, 0.84f, 1.95f, W, H);
            Object.Destroy(f.gameObject);
            yield return null;
        }
        for (int seed = 0; seed < HeavyArmour.ArcherVariantCount; seed++)
        {
            var v = Dress(Wearer(Rarity.Common, seed, AdventurerClass.Marksman, Gender.Male, Armour.Cloth));
            yield return Run(v, 30);
            Body(v, $"hombre_semilla_{seed}", -35);
            Object.Destroy(v.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureBodiesAndMixes()
    {
        yield return Open();
        var set = StageSet();
        foreach (var (label, more) in new[]
        {
            ("cadera", new[] { ("hips", 100), ("thighs", 100), ("glutes", 100) }),
            ("delgada", new[] { ("weight", 0) }),
            ("pesada", new[] { ("weight", 100), ("belly", 100) }),
            ("hombros", new[] { ("shoulders", 100), ("arm_thickness", 100) }),
        })
        {
            var f = Model(45, Rarity.Common, 0, more);
            yield return Run(f, 60);
            Body(f, label + "_34", -35);
            Body(f, label + "_espalda", 180);
            Close(f, label + "_torso", 0, 1.12f, 0.75f);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }

        // Mixed piece by piece with uniform.
        foreach (var (label, slots) in new[]
        {
            ("pecho", new[] { GearSlot.Chest }),
            ("brazales", new[] { GearSlot.Hands }),
            ("piernas", new[] { GearSlot.Legs }),
            ("botas", new[] { GearSlot.Feet }),
        })
        {
            var m = Dress(Wearer(slots: slots));
            yield return Run(m, 60);
            Body(m, $"mezcla_{label}", -30);
            Body(m, $"mezcla_{label}_espalda", 155);
            Object.Destroy(m.gameObject);
            yield return null;
        }

        // First person, looking down.
        foreach (int pitch in new[] { 45, 70 })
        {
            var f = Model(35);
            var player = new GameObject("Jugadora").transform;
            player.position = Stage + Vector3.up;
            f.transform.root.SetParent(player, true);
            var camGo = new GameObject("QA eye");
            var cam = camGo.AddComponent<Camera>();
            camGo.transform.SetParent(player, false);
            var body = FirstPersonBody.Create(f, camGo.transform, player);
            camGo.transform.localPosition = new Vector3(0, body.EyeHeightAboveFeet - 1f, 0);
            camGo.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            for (int i = 0; i < 20; i++) yield return null;
            body.Refresh();
            cam.fieldOfView = 70;
            Save(Render(cam, 1280, 800), $"primera_persona_{pitch}");
            Object.Destroy(player.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator MeasureTheSet()
    {
        yield return Open();
        Time.captureDeltaTime = 0;
        for (int i = 0; i < 4; i++)
        {
            var clock = Stopwatch.StartNew();
            var t = Dress(Wearer(seed: i));
            notes.Add($"figure and set {i}: {clock.Elapsed.TotalMilliseconds:0.0} ms, triangles {t.Armour.Renderers.Sum(TrisOf)}");
            t.SetDistant(true);
            notes.Add($"  far triangles {t.Armour.Renderers.Sum(TrisOf)}");
            Object.Destroy(t.gameObject);
            yield return null;
        }
        var crowd = Enumerable.Range(0, 6).Select(i => { var f = Dress(Wearer(seed: i)); f.transform.position += Vector3.right * i; return f; }).ToList();
        for (int i = 0; i < 30; i++) { foreach (var f in crowd) f.Tick(Time.deltaTime, null, false); yield return null; }
        var crowdClock = Stopwatch.StartNew();
        for (int i = 0; i < 120; i++) { foreach (var f in crowd) f.Tick(Time.deltaTime, null, false); yield return null; }
        notes.Add($"six: {crowdClock.Elapsed.TotalMilliseconds / 120:0.00} ms a frame");
        foreach (var f in crowd) Object.Destroy(f.gameObject);
        File.WriteAllLines(Report, notes);
        Debug.Log(string.Join("\n", notes));
    }

    void Body(AdventurerFigure f, string name, float yaw, Vector3? at = null) => Shot(name, at ?? f.transform.position - Vector3.up, yaw, 0.84f, 1.95f, W, H);
    void Close(AdventurerFigure f, string name, float yaw, float height, float span) => Shot(name, f.transform.position - Vector3.up, yaw, height, span, 1200, 1200);
    void Far(AdventurerFigure f, string name) => Shot(name, f.transform.position - Vector3.up, -25, 0.84f, 1.95f, W, H, 13f);

    void Shot(string name, Vector3 floor, float yaw, float height, float span, int width, int tall, float distance = 6f)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 2f * Mathf.Atan(span * 0.5f / distance) * Mathf.Rad2Deg;
        cam.farClipPlane = 600;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        var aim = floor + Vector3.up * height;
        var from = aim + Quaternion.Euler(0, yaw, 0) * Vector3.forward * distance;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(aim - from));
        Save(Render(cam, width, tall), name);
        Object.Destroy(cam.gameObject);
    }

    static Texture2D Render(Camera cam, int width, int height)
    {
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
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
        File.WriteAllBytes(Path.Combine(Folder, "unity_" + name + ".jpg"), image.EncodeToJPG(90));
        Object.Destroy(image);
    }

    static List<Object> StageSet()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * 0.01f;
        floor.transform.localScale = new Vector3(40, 0.02f, 40);
        floor.GetComponent<Renderer>().material.color = new Color(0.42f, 0.4f, 0.38f);
        var fill = new GameObject("QA fill light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.7f;
        fill.transform.rotation = Quaternion.Euler(25, 20, 0);
        var key = new GameObject("QA key light").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 0.8f;
        key.transform.rotation = Quaternion.Euler(40, 150, 0);
        return new List<Object> { floor, fill.gameObject, key.gameObject };
    }
}
