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

// The woman's Rare mage cloth set "de la Bruja" (bruja_maga.py): rules, rarity/seed checks, shape and Sentada keys,
// boss/inventory preview wiring, bounds/floor checks, and gallery screenshots in docs/galeria/personajes/maga_bruja/unity_*.jpg.
public class WitchSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "maga_bruja"));
    static readonly string ArchmageFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "sotana_mago"));
    static readonly string Report = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "bruja_unity.txt"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0);
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    const int W = 900, H = 1600;
    const float FloorToleranceMetres = 0.03f;

    static Adventurer Wearer(Rarity rarity = Rarity.Rare, int seed = 0, AdventurerClass cls = AdventurerClass.Sorcerer,
        Gender gender = Gender.Female, Armour weight = Armour.Cloth, params GearSlot[] slots)
    {
        var a = new Adventurer("Morgana", Rank.D) { Class = cls, Gender = gender };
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
    static bool Any(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsWitch);
    static bool AnyMage(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsMage);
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
        var boots = f.Armour.Renderers.FirstOrDefault(r => r != null && HeavyArmour.IsWitchBoots(r.name));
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

        CollectionAssert.Contains(Worn(all), HeavyArmour.WitchTopPrefix + "0_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.WitchGloves + "_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.WitchLegsPrefix + "0_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.WitchBoots + "_f");
        Assert.IsFalse(AnyMage(all), "woman in Rare cloth wears bruja instead of maga_comun");
        Assert.IsFalse(HasTunic(all), "woman wears bruja instead of tunica_maga");
        Assert.IsFalse(Worn(all).Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), "full witch set covers uniform");
        AssertValidBounds(all, "full s0");

        var chestSmr = all.Armour.Renderers.First(r => HeavyArmour.IsWitchTop(r.name));
        var glovesSmr = all.Armour.Renderers.First(r => HeavyArmour.IsWitchGloves(r.name));
        var legsSmr = all.Armour.Renderers.First(r => HeavyArmour.IsWitchLegs(r.name));
        var bootsSmr = all.Armour.Renderers.First(r => HeavyArmour.IsWitchBoots(r.name));
        Assert.Greater(TrisOf(chestSmr), 0, "chest tris");
        Assert.Greater(TrisOf(glovesSmr), 0, "gloves tris");
        Assert.Greater(TrisOf(legsSmr), 0, "legs tris");
        Assert.Greater(TrisOf(bootsSmr), 0, "boots tris");

        // Plain skinned meshes with bone weights and shape keys: no Unity Cloth component.
        Assert.AreEqual(0, all.Armour.GetComponentsInChildren<Cloth>(true).Length, "no Cloth component in the witch set");

        // Boots stand on the floor; conservative CoverSkin bands cover bust, shorts, forearm and boots without covering belly or thighs.
        AssertBootsStandOnFloor(all, "full s0");
        Assert.IsTrue(Covers(all, 1.15f, 1.16f, 0.15f), "under-bust skin covered"); // a thin band: the cleavage and bare backs show (CoverWitchChest)
        Assert.IsTrue(Covers(all, 0.87f, 0.96f, 0.20f), "shorts zone skin covered");
        Assert.IsTrue(CoversRange(all, 1.25f, 1.45f, 0.38f, 0.57f), "forearm under gloves covered");
        Assert.IsTrue(Covers(all, 0.14f, 0.42f, 0.20f), "boots skin covered");
        Assert.IsFalse(Covers(all, 0.98f, 1.12f, 0.15f), "belly stays uncovered");
        Assert.IsFalse(Covers(all, 0.44f, 0.84f, 0.20f), "thighs above boots stay uncovered");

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

        // Slot by slot: Witch chest does NOT cover legs (skirt+shoes remain); Witch legs hides uniform skirt (top+shoes remain).
        var slotExpected = new (GearSlot slot, string[] expected, int uniformCount)[]
        {
            (GearSlot.Chest, new[] { HeavyArmour.WitchTopPrefix + "0_f" }, 2),
            (GearSlot.Hands, new[] { HeavyArmour.WitchGloves + "_f" }, 3),
            (GearSlot.Legs, new[] { HeavyArmour.WitchLegsPrefix + "0_f" }, 2),
            (GearSlot.Feet, new[] { HeavyArmour.WitchBoots + "_f" }, 2),
            (GearSlot.Head, Array.Empty<string>(), 3),
        };
        foreach (var (slot, expected, uniformCount) in slotExpected)
        {
            var one = Dress(Wearer(slots: slot));
            yield return null;
            CollectionAssert.AreEquivalent(expected, Worn(one).Where(HeavyArmour.IsWitch), $"slot {slot}");
            Assert.IsFalse(AnyMage(one), $"slot {slot} never adds maga_comun on Rare cloth");
            Assert.IsFalse(HasTunic(one), $"slot {slot} never adds tunica_maga on a woman");
            Assert.AreEqual(uniformCount, Worn(one).Count(n => n.StartsWith("uniforme", StringComparison.Ordinal)), $"{slot}: expected uniform piece count");
            Object.Destroy(one.gameObject);
            yield return null;
        }

        // Common mage chest still hides any Legs extra; Witch chest does NOT hide other Legs pieces.
        var mageChestWitchLegs = Wearer(Rarity.Common, slots: GearSlot.Chest);
        mageChestWitchLegs.Armour[(int)GearSlot.Legs] = GearItem.OfArmour(GearSlot.Legs, Armour.Cloth, Rarity.Rare, 0);
        var mcwl = Dress(mageChestWitchLegs);
        yield return null;
        Assert.IsTrue(Worn(mcwl).Any(HeavyArmour.IsMageTop), "Common cloth chest shows maga_comun");
        Assert.IsFalse(Worn(mcwl).Any(HeavyArmour.IsWitchLegs), "Common mage chest still hides Witch legs extra");
        Object.Destroy(mcwl.gameObject);
        yield return null;

        var witchChestLeatherLegs = Wearer(Rarity.Rare, slots: GearSlot.Chest);
        witchChestLeatherLegs.Armour[(int)GearSlot.Legs] = GearItem.OfArmour(GearSlot.Legs, Armour.Leather, Rarity.Rare, 0);
        var wcll = Dress(witchChestLeatherLegs);
        yield return null;
        Assert.IsTrue(Worn(wcll).Any(HeavyArmour.IsWitchTop), "Witch chest shows");
        Assert.IsTrue(Worn(wcll).Any(n => n.StartsWith("cuero_piernas_", StringComparison.Ordinal)), "Witch chest does not hide legs piece");
        Object.Destroy(wcll.gameObject);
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
    public IEnumerator RareAndUpWearWitchCommonKeepsMageMenKeepTunicaBrawlerKeepsCraneAndSeedPicksVariant()
    {
        // Rare and up on a woman Sorcerer in Cloth wear the Witch set; Common and Uncommon keep maga_comun; neither wears tunica_maga.
        foreach (Rarity r in Enum.GetValues(typeof(Rarity)))
        {
            var f = Dress(Wearer(r, seed: 0));
            var boss = Model(35, r, seed: 0);
            yield return null;
            bool expectWitch = r >= Rarity.Rare;
            Assert.AreEqual(expectWitch, Any(f), $"figure in {r} cloth");
            Assert.AreEqual(expectWitch, Any(boss), $"boss in {r} cloth");
            Assert.AreEqual(!expectWitch, AnyMage(f), $"figure in {r} cloth maga_comun");
            Assert.AreEqual(!expectWitch, AnyMage(boss), $"boss in {r} cloth maga_comun");
            Assert.IsFalse(HasTunic(f), $"figure in {r} cloth does not wear tunica_maga");
            Assert.IsFalse(HasTunic(boss), $"boss in {r} cloth does not wear tunica_maga");
            AssertValidBounds(f, $"figure {r}");
            AssertValidBounds(boss, $"boss {r}");
            Object.Destroy(f.gameObject);
            Object.Destroy(boss.transform.root.gameObject);
            yield return null;
        }

        // A man in Rare Cloth still wears tunica_maga and never bruja or maga_comun.
        var man = Dress(Wearer(Rarity.Rare, seed: 0, AdventurerClass.Sorcerer, Gender.Male, Armour.Cloth));
        yield return null;
        Assert.IsFalse(Any(man), "man does not wear bruja");
        Assert.IsFalse(AnyMage(man), "man does not wear maga_comun");
        Assert.IsTrue(HasTunic(man), "man still wears tunica_maga");
        Object.Destroy(man.gameObject);
        yield return null;

        // A woman Brawler keeps her Crane cloth set priority over the Witch set.
        var brawler = Dress(Wearer(Rarity.Rare, seed: 0, AdventurerClass.Brawler, Gender.Female, Armour.Cloth));
        yield return null;
        Assert.IsFalse(Any(brawler), "woman Brawler keeps Crane instead of bruja");
        Assert.IsTrue(Worn(brawler).Any(n => n.StartsWith("luchador_", StringComparison.Ordinal)), "woman Brawler wears Crane pieces");
        Object.Destroy(brawler.gameObject);
        yield return null;

        // Non-Cloth armour weights never wear bruja.
        foreach (var weight in new[] { Armour.Plate, Armour.Mail, Armour.Leather })
        {
            var nonCloth = Dress(Wearer(Rarity.Rare, seed: 0, AdventurerClass.Sorcerer, Gender.Female, weight));
            yield return null;
            Assert.IsFalse(Any(nonCloth), $"woman in {weight} should not wear bruja");
            Object.Destroy(nonCloth.gameObject);
            yield return null;
        }

        // Seed picks chest and legs variants k = seed mod 8.
        var seenChest = new HashSet<string>();
        var seenLegs = new HashSet<string>();
        for (int seed = 0; seed < HeavyArmour.WitchVariantCount; seed++)
        {
            var vf = Dress(Wearer(Rarity.Rare, seed: seed));
            yield return null;
            string expectedChest = $"{HeavyArmour.WitchTopPrefix}{seed}_f";
            string expectedLegs = $"{HeavyArmour.WitchLegsPrefix}{seed}_f";
            CollectionAssert.Contains(Worn(vf), expectedChest, $"seed {seed} chest variant");
            CollectionAssert.Contains(Worn(vf), HeavyArmour.WitchGloves + "_f", $"seed {seed} gloves");
            CollectionAssert.Contains(Worn(vf), expectedLegs, $"seed {seed} legs variant");
            CollectionAssert.Contains(Worn(vf), HeavyArmour.WitchBoots + "_f", $"seed {seed} boots");
            Assert.IsFalse(AnyMage(vf), $"seed {seed} no maga_comun");
            Assert.IsFalse(HasTunic(vf), $"seed {seed} no tunica_maga");
            AssertValidBounds(vf, $"seed {seed}");
            seenChest.Add(vf.Armour.Renderers.First(r => r.name == expectedChest).sharedMesh.name);
            seenLegs.Add(vf.Armour.Renderers.First(r => r.name == expectedLegs).sharedMesh.name);
            Object.Destroy(vf.gameObject);
            yield return null;
        }
        Assert.AreEqual(HeavyArmour.WitchVariantCount, seenChest.Count, "all 8 seeds pick distinct chest variants");
        Assert.AreEqual(HeavyArmour.WitchVariantCount, seenLegs.Count, "all 8 seeds pick distinct legs variants");
    }

    [UnityTest]
    public IEnumerator BodyShapeKeysAndSentadaKeyFollowBody()
    {
        var flat = Model(0);
        var full = Model(100);
        yield return null;

        var chestFlat = flat.Armour.Renderers.First(r => HeavyArmour.IsWitchTop(r.name));
        var chestFull = full.Armour.Renderers.First(r => HeavyArmour.IsWitchTop(r.name));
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

        // Sentada key on witch legs stays 0 when standing or running (one leg forward), engages only when both thighs sit.
        var legsFlat = flat.Armour.Renderers.First(r => HeavyArmour.IsWitchLegs(r.name));
        int sentada = legsFlat.sharedMesh.GetBlendShapeIndex("Sentada");
        Assert.GreaterOrEqual(sentada, 0, "Sentada key present on witch legs");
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

    static AdventurerFigure BossFigure(int chest, AdventurerClass? cls, Rarity rarity = Rarity.Rare, int seed = 0, params (string key, int value)[] more)
    {
        var go = new GameObject("Jefa");
        go.transform.position = Stage + Vector3.up;
        var gear = BossGear.Starter();
        foreach (var slot in Slots) gear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, rarity, seed);
        return (AdventurerFigure)BuildBoss.Invoke(null, new object[] { go.transform, Look(chest, more), gear, false, cls });
    }

    static AdventurerFigure Model(int chest, Rarity rarity = Rarity.Rare, int seed = 0, params (string key, int value)[] more) =>
        BossFigure(chest, AdventurerClass.Sorcerer, rarity, seed, more);

    [UnityTest]
    public IEnumerator TheBossWearsItInTheArenaAndTheInventoryAsAWomanMage()
    {
        foreach (var cls in new AdventurerClass?[] { AdventurerClass.Sorcerer, AdventurerClass.Warrior, AdventurerClass.Brawler, null })
        {
            var f = BossFigure(35, cls);
            yield return null;
            Assert.AreEqual(cls != AdventurerClass.Brawler, Any(f), $"{cls}");
            Assert.IsFalse(AnyMage(f), $"{cls}: no maga_comun");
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
        Game.Guild.BossClass = AdventurerClass.Sorcerer;
        Call("SpawnPlayerBody");
        foreach (var slot in Slots) Game.Guild.PlayerGear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, Rarity.Rare, 2);
        Time.timeScale = 1f;
        Call("OpenInventoryMenu");
        Field("inventoryCivilTab").SetValue(Game, false);
        Field("inventoryPreviewDirty").SetValue(Game, true);
        for (int i = 0; i < 60; i++) yield return null;
        var figure = (AdventurerFigure)Field("inventoryPreviewFigure").GetValue(Game);
        Assert.IsTrue(figure && Any(figure), "worn in the preview");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.WitchTopPrefix + "2_f");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.WitchGloves + "_f");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.WitchLegsPrefix + "2_f");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.WitchBoots + "_f");
        Assert.IsFalse(AnyMage(figure), "preview does not show maga_comun");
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

    // The Rare velvet carries its seed's thread print (ArmourPrints), on a UV laid out at import upright and in metres
    // (ArmourPrintUv), with no re-export. Pictures of three seeds as estampado_s<seed>_*.
    [UnityTest, Timeout(900000)]
    public IEnumerator TheVelvetCarriesTheSeedsPrintUprightAndInMetres()
    {
        yield return Open();
        var set = StageSet();
        foreach (int seed in new[] { 0, 32, 112 }) // one cut (variant 0): rombos gold, enredadera ivory, estrellas crimson
        {
            var f = Model(35, Rarity.Rare, seed);
            yield return Run(f, 60);
            var legs = f.Armour.Renderers.First(r => HeavyArmour.IsWitchLegs(r.name));
            var block = new MaterialPropertyBlock();
            legs.GetPropertyBlock(block);
            uint rgb = ArmourPrints.Thread(seed);
            Assert.AreEqual(((rgb >> 16) & 255) / 255f, block.GetColor("_PrintColor").r, 0.01f, $"seed {seed}: thread colour");
            Assert.AreEqual(1f, block.GetColor("_PrintColor").a, 0.01f);
            StringAssert.Contains(ArmourPrints.Motifs[ArmourPrints.Motif(seed)], block.GetTexture("_PrintMask").name);
            Assert.AreNotEqual(TextureFormat.Alpha8, ((Texture2D)block.GetTexture("_PrintMask")).format, "the shader reads the mask's red");

            var mats = legs.sharedMaterials;
            int s = Array.FindIndex(mats, m => m != null && m.name.StartsWith("bruja_terciopelo", StringComparison.Ordinal));
            Assert.GreaterOrEqual(s, 0);
            Assert.AreEqual("Gremio/ClothPrint", mats[s].shader.name);
            if (seed == 0)
            {
                var (upright, metric) = PrintLayout(legs, s);
                notes.Add($"velvet print UV: upright share {upright:0.00}, metric share {metric:0.00}");
                Assert.Greater(upright, UprightShareMin, "down the cloth is -v on most of its area");
                Assert.Greater(metric, MetricShareMin, "1 UV = 1 m on most of its area");
            }
            Body(f, $"estampado_s{seed}_frente", 0);
            Body(f, $"estampado_s{seed}_espalda", 165);
            Close(f, $"estampado_s{seed}_falda", -15, 0.75f, 0.75f);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
        File.WriteAllLines(Report, notes);
        Debug.Log(string.Join("\n", notes));
    }

    const float UprightShareMin = 0.9f, MetricShareMin = 0.9f; // of the cloth's area (measured 0.99 and 1.00, 2026-12-08)
    const float UprightCone = 40f;  // degrees off -v (islands may turn 25 to meet a neighbour, folds add the rest)
    const float MetricTolerance = 0.2f;

    // Area shares of submesh s, at bind, whose height falls along -v within UprightCone, and whose UV scale is 1 m within MetricTolerance.
    static (float upright, float metric) PrintLayout(SkinnedMeshRenderer r, int s)
    {
        var mesh = r.sharedMesh;
        var tris = mesh.GetTriangles(s);
        var uv = new List<Vector2>();
        mesh.GetUVs(0, uv);
        var p = mesh.vertices;
        Vector3 up = r.transform.root.up;
        float upright = 0f, metric = 0f, total = 0f;
        for (int t = 0; t < tris.Length; t += 3)
        {
            Vector3 p0 = r.transform.TransformPoint(p[tris[t]]), p1 = r.transform.TransformPoint(p[tris[t + 1]]), p2 = r.transform.TransformPoint(p[tris[t + 2]]);
            Vector2 e1 = uv[tris[t + 1]] - uv[tris[t]], e2 = uv[tris[t + 2]] - uv[tris[t]];
            float det = e1.x * e2.y - e1.y * e2.x;
            float a3 = Vector3.Cross(p1 - p0, p2 - p0).magnitude * 0.5f;
            if (Mathf.Abs(det) < 1e-12f || a3 < 1e-10f) continue;
            float h1 = Vector3.Dot(p1 - p0, up), h2 = Vector3.Dot(p2 - p0, up);
            var g = new Vector2((h1 * e2.y - h2 * e1.y) / det, (h2 * e1.x - h1 * e2.x) / det);
            total += a3;
            if (g.y > 0f && Vector2.Angle(g, Vector2.up) < UprightCone) upright += a3;
            if (Mathf.Abs(Mathf.Sqrt(a3 / (Mathf.Abs(det) * 0.5f)) - 1f) < MetricTolerance) metric += a3;
        }
        return (upright / total, metric / total);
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

        for (int seed = 0; seed < HeavyArmour.WitchVariantCount; seed++)
        {
            var v = Model(35, Rarity.Rare, seed);
            yield return Run(v, 30);
            Body(v, $"semilla_{seed}", -35);
            Object.Destroy(v.transform.root.gameObject);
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
            var f = Model(45, Rarity.Rare, 0, more);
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
            ("guantes", new[] { GearSlot.Hands }),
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

    void Shot(string name, Vector3 floor, float yaw, float height, float span, int width, int tall, float distance = 6f, string folder = null)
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
        Save(Render(cam, width, tall), name, folder);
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

    static void Save(Texture2D image, string name, string folder = null)
    {
        File.WriteAllBytes(Path.Combine(folder ?? Folder, "unity_" + name + ".jpg"), image.EncodeToJPG(90));
        Object.Destroy(image);
    }

    [Test]
    public void ManWearsArchmageAtRare()
    {
        for (int seed = 0; seed < HeavyArmour.ArchmageVariantCount; seed++)
        {
            CollectionAssert.AreEqual(new[] { HeavyArmour.ArchmagePrefix + seed },
                HeavyArmour.WitchPieces(GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Rare, seed), false, AdventurerClass.Sorcerer), $"Rare chest seed {seed}");
            Assert.IsTrue(HeavyArmour.IsArchmage(HeavyArmour.ArchmagePrefix + seed));
            Assert.IsTrue(HeavyArmour.IsRobe(HeavyArmour.ArchmagePrefix + seed));
        }
        Assert.IsEmpty(HeavyArmour.WitchPieces(GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Uncommon, 0), false, AdventurerClass.Sorcerer));
        Assert.IsEmpty(HeavyArmour.WitchPieces(GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Rare, 0), false, AdventurerClass.Marksman));
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureManArchmageSet()
    {
        Directory.CreateDirectory(ArchmageFolder);
        Game.Guild.DayTime = Guild.TimeAt(12);
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        var set = StageSet();
        var f = Dress(Wearer(Rarity.Rare, 0, AdventurerClass.Sorcerer, Gender.Male));
        for (int i = 0; i < 45; i++) { f.Tick(Time.deltaTime, f.transform.position + Vector3.forward * 3f, false); yield return null; }

        var worn = Worn(f);
        CollectionAssert.Contains(worn, HeavyArmour.ArchmagePrefix + "0_m");
        Assert.IsFalse(worn.Any(n => n.StartsWith(HeavyArmour.RobePiece, StringComparison.Ordinal)), "no Common tunic under archmage overcoat");
        AssertValidBounds(f, "archmage s0");
        foreach (var smr in f.Armour.Renderers.Where(r => r && r.name.StartsWith(HeavyArmour.ArchmagePrefix, StringComparison.Ordinal)))
            foreach (var m in smr.sharedMaterials)
                Assert.IsTrue(m != null && m.mainTexture != null, $"{smr.name}: material {(m == null ? "null" : m.name)} has its base map");

        var floor = f.transform.position - Vector3.up;
        Shot("archimago_s0_frente", floor, 0f, 0.9f, 2.05f, W, H, 6f, ArchmageFolder);
        Shot("archimago_s0_espalda", floor, 180f, 0.9f, 2.05f, W, H, 6f, ArchmageFolder);
        Shot("archimago_s0_3m", floor, 35f, 0.9f, 2.05f, W, H, 3f, ArchmageFolder);
        Shot("archimago_s0_cerca", floor, 35f, 1.32f, 0.75f, 1200, 1200, 0.9f, ArchmageFolder);

        Object.Destroy(f.gameObject);
        yield return null;
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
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
