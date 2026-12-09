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

// The woman's Common mage cloth set (maga_comun.py): rules, rarity/seed/colour checks, shape and Sentada keys,
// boss/inventory preview wiring, bounds/floor checks, and gallery screenshots in docs/galeria/personajes/maga_comun/unity_*.jpg.
public class MageSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "maga_comun"));
    static readonly string Report = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "maga_unity.txt"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0);
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly Color Skin = new Color(0.93f, 0.78f, 0.68f), Hair = new Color(0.42f, 0.27f, 0.16f), Eyes = new Color(0.85f, 0.35f, 0.15f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Feet };
    const int W = 900, H = 1600;
    const float FloorToleranceMetres = 0.03f;

    static Adventurer Wearer(Rarity rarity = Rarity.Common, int seed = 0, AdventurerClass cls = AdventurerClass.Sorcerer,
        Gender gender = Gender.Female, Armour weight = Armour.Cloth, params GearSlot[] slots)
    {
        var a = new Adventurer("Lyra", Rank.D) { Class = cls, Gender = gender };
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
    static bool Any(AdventurerFigure f) => Worn(f).Any(HeavyArmour.IsMage);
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
        var boots = f.Armour.Renderers.FirstOrDefault(r => r != null && HeavyArmour.IsMageBoots(r.name));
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

        CollectionAssert.Contains(Worn(all), HeavyArmour.MageTopPrefix + "0_f");
        CollectionAssert.Contains(Worn(all), HeavyArmour.MageBoots + "_f");
        Assert.IsFalse(HasTunic(all), "woman wears maga_comun instead of tunica_maga");
        Assert.IsFalse(Worn(all).Any(n => n.StartsWith("uniforme", StringComparison.Ordinal)), "chest+feet cover uniform");
        AssertValidBounds(all, "full s0");

        var chestSmr = all.Armour.Renderers.First(r => HeavyArmour.IsMageTop(r.name));
        var bootsSmr = all.Armour.Renderers.First(r => HeavyArmour.IsMageBoots(r.name));
        Assert.Greater(TrisOf(chestSmr), 0, "chest tris");
        Assert.Greater(TrisOf(bootsSmr), 0, "boots tris");

        // Plain skinned mesh with bone weights and shape keys: no Unity Cloth component.
        Assert.AreEqual(0, all.Armour.GetComponentsInChildren<Cloth>(true).Length, "no Cloth component in the mage set");

        // Boots stand on the floor; skin under bodice/upper-skirt/boots is hidden while slit legs stay visible.
        AssertBootsStandOnFloor(all, "full s0");
        Assert.IsTrue(Covers(all, 0.96f, 1.30f, 0.15f), "bodice skin covered");
        Assert.IsTrue(Covers(all, 0.74f, 0.94f, 0.20f), "upper skirt skin covered");
        Assert.IsTrue(Covers(all, 0.14f, 0.36f, 0.20f), "boots skin covered");
        Assert.IsFalse(Covers(all, 0.42f, 0.70f, 0.20f), "slit legs below SKIRT_SLIT_Z remain visible");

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

        // Slot by slot: Chest hides uniform top and female skirt (shoes remain); Feet keeps uniform top and skirt.
        var slotExpected = new (GearSlot slot, string[] expected, int uniformCount)[]
        {
            (GearSlot.Chest, new[] { HeavyArmour.MageTopPrefix + "0_f" }, 1),
            (GearSlot.Feet, new[] { HeavyArmour.MageBoots + "_f" }, 2),
            (GearSlot.Legs, Array.Empty<string>(), 3),
            (GearSlot.Hands, Array.Empty<string>(), 3),
            (GearSlot.Head, Array.Empty<string>(), 3),
        };
        foreach (var (slot, expected, uniformCount) in slotExpected)
        {
            var one = Dress(Wearer(slots: slot));
            yield return null;
            CollectionAssert.AreEquivalent(expected, Worn(one).Where(HeavyArmour.IsMage), $"slot {slot}");
            Assert.IsFalse(HasTunic(one), $"slot {slot} never adds tunica_maga on a woman");
            Assert.AreEqual(uniformCount, Worn(one).Count(n => n.StartsWith("uniforme", StringComparison.Ordinal)), $"{slot}: expected uniform piece count");
            Object.Destroy(one.gameObject);
            yield return null;
        }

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
    public IEnumerator WomenWearEveryRarityMenKeepTunicaBrawlerKeepsCraneAndSeedPicksVariant()
    {
        // Common and Uncommon on a woman Sorcerer in Cloth wear maga_comun (Uncommon with the sorceress dress as its chest);
        // Rare and up now wear the Witch set (bruja_) intentionally instead of maga_comun, and neither wears tunica_maga.
        foreach (Rarity r in Enum.GetValues(typeof(Rarity)))
        {
            var f = Dress(Wearer(r, seed: 0));
            var boss = Model(35, r, seed: 0);
            yield return null;
            bool expectMage = r < Rarity.Rare;
            Assert.AreEqual(expectMage, Any(f), $"figure in {r} cloth {(expectMage ? "wears" : "leaves")} maga_comun");
            Assert.AreEqual(expectMage, Any(boss), $"boss in {r} cloth {(expectMage ? "wears" : "leaves")} maga_comun");
            Assert.AreEqual(r == Rarity.Uncommon, Worn(f).Any(HeavyArmour.IsDress), $"figure in {r} cloth {(r == Rarity.Uncommon ? "wears" : "leaves")} the sorceress dress");
            if (!expectMage)
            {
                Assert.IsTrue(Worn(f).Any(HeavyArmour.IsWitch), $"figure in {r} cloth wears the Witch set");
                Assert.IsTrue(Worn(boss).Any(HeavyArmour.IsWitch), $"boss in {r} cloth wears the Witch set");
            }
            Assert.IsFalse(HasTunic(f), $"figure in {r} cloth does not wear tunica_maga");
            Assert.IsFalse(HasTunic(boss), $"boss in {r} cloth does not wear tunica_maga");
            AssertValidBounds(f, $"figure {r}");
            AssertValidBounds(boss, $"boss {r}");
            Object.Destroy(f.gameObject);
            Object.Destroy(boss.transform.root.gameObject);
            yield return null;
        }

        // A man in Cloth still wears tunica_maga and never maga_comun.
        var man = Dress(Wearer(Rarity.Common, seed: 0, AdventurerClass.Sorcerer, Gender.Male, Armour.Cloth));
        yield return null;
        Assert.IsFalse(Any(man), "man does not wear maga_comun");
        Assert.IsTrue(HasTunic(man), "man still wears tunica_maga");
        Object.Destroy(man.gameObject);
        yield return null;

        // A woman Brawler keeps her Crane cloth set priority over maga_comun.
        var brawler = Dress(Wearer(Rarity.Common, seed: 0, AdventurerClass.Brawler, Gender.Female, Armour.Cloth));
        yield return null;
        Assert.IsFalse(Any(brawler), "woman Brawler keeps Crane instead of maga_comun");
        Assert.IsTrue(Worn(brawler).Any(n => n.StartsWith("luchador_", StringComparison.Ordinal)), "woman Brawler wears Crane pieces");
        Object.Destroy(brawler.gameObject);
        yield return null;

        // Non-Cloth armour weights never wear maga_comun.
        foreach (var weight in new[] { Armour.Plate, Armour.Mail, Armour.Leather })
        {
            var nonCloth = Dress(Wearer(Rarity.Common, seed: 0, AdventurerClass.Sorcerer, Gender.Female, weight));
            yield return null;
            Assert.IsFalse(Any(nonCloth), $"woman in {weight} should not wear maga_comun");
            Object.Destroy(nonCloth.gameObject);
            yield return null;
        }

        // Seed picks chest variant k = seed mod 8 and robe colour without mutating imported prefab materials.
        var prefabS0 = Resources.Load<GameObject>("Armaduras/maga_comun_pecho_s0_f");
        Assert.IsNotNull(prefabS0, "maga_comun_pecho_s0_f prefab loaded");
        var importedLinen = prefabS0.GetComponentsInChildren<SkinnedMeshRenderer>(true)
            .SelectMany(r => r.sharedMaterials)
            .First(m => m.name.StartsWith(HeavyArmour.MageMatLinen, StringComparison.OrdinalIgnoreCase));
        Color beforeImportedLinen = importedLinen.GetColor("_BaseColor");

        var seenMeshes = new HashSet<string>();
        var seenLinenColors = new HashSet<Color>();
        for (int seed = 0; seed < HeavyArmour.MageVariantCount; seed++)
        {
            var vf = Dress(Wearer(Rarity.Common, seed: seed));
            yield return null;
            string expectedChest = $"{HeavyArmour.MageTopPrefix}{seed}_f";
            CollectionAssert.Contains(Worn(vf), expectedChest, $"seed {seed} chest variant");
            CollectionAssert.Contains(Worn(vf), HeavyArmour.MageBoots + "_f", $"seed {seed} boots");
            Assert.IsFalse(HasTunic(vf), $"seed {seed} no tunica_maga");
            AssertValidBounds(vf, $"seed {seed}");
            var chestSmr = vf.Armour.Renderers.First(r => r.name == expectedChest);
            var linenMat = chestSmr.sharedMaterials.First(m => m.name.StartsWith(HeavyArmour.MageMatLinen, StringComparison.OrdinalIgnoreCase));
            seenMeshes.Add(chestSmr.sharedMesh.name);
            seenLinenColors.Add(linenMat.GetColor("_BaseColor"));
            Object.Destroy(vf.gameObject);
            yield return null;
        }
        Assert.AreEqual(HeavyArmour.MageVariantCount, seenMeshes.Count, "all 8 seeds pick distinct chest variants");
        Assert.AreEqual(5, seenLinenColors.Count, "seeds cover all 5 robe linen colours");
        Assert.AreEqual(beforeImportedLinen, importedLinen.GetColor("_BaseColor"), "imported linen material was not mutated");
    }

    [UnityTest]
    public IEnumerator BodyShapeKeysAndSentadaKeyFollowBody()
    {
        var flat = Model(0);
        var full = Model(100);
        yield return null;

        var chestFlat = flat.Armour.Renderers.First(r => HeavyArmour.IsMageTop(r.name));
        var chestFull = full.Armour.Renderers.First(r => HeavyArmour.IsMageTop(r.name));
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

        // Sentada key stays 0 when standing or running (one leg forward), engages only when both thighs sit.
        int sentada = chestFlat.sharedMesh.GetBlendShapeIndex("Sentada");
        Assert.GreaterOrEqual(sentada, 0, "Sentada key present on mage chest");
        Assert.Less(chestFlat.GetBlendShapeWeight(sentada), 1f, "standing Sentada is 0");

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
            oneLegOnly = Mathf.Max(oneLegOnly, chestFlat.GetBlendShapeWeight(sentada));

            rightThigh.rotation = Quaternion.AngleAxis(turn, axis) * restR;
            flat.Armour.DriveSitKeys();
            bothSeated = Mathf.Max(bothSeated, chestFlat.GetBlendShapeWeight(sentada));
        }
        Assert.Less(oneLegOnly, 1f, "single-thigh swing keeps Sentada off");
        Assert.Greater(bothSeated, 85f, "both thighs seated engages Sentada");

        Object.Destroy(flat.transform.root.gameObject);
        Object.Destroy(full.transform.root.gameObject);
        yield return null;
    }

    static bool Covers(AdventurerFigure f, float low, float high, float side)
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
                if (box.x <= low && box.y >= high && box.z <= 0f && box.w >= side) return true;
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
        BossFigure(chest, AdventurerClass.Sorcerer, rarity, seed, more);

    [UnityTest]
    public IEnumerator TheBossWearsItInTheArenaAndTheInventoryAsAWomanMage()
    {
        foreach (var cls in new AdventurerClass?[] { AdventurerClass.Sorcerer, AdventurerClass.Warrior, AdventurerClass.Brawler, null })
        {
            var f = BossFigure(35, cls);
            yield return null;
            Assert.AreEqual(cls != AdventurerClass.Brawler, Any(f), $"{cls}");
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
        // Common cloth wears maga_comun (Rare and up now wear the Witch set).
        foreach (var slot in Slots) Game.Guild.PlayerGear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, Rarity.Common, 2);
        Time.timeScale = 1f;
        Call("OpenInventoryMenu");
        Field("inventoryCivilTab").SetValue(Game, false);
        Field("inventoryPreviewDirty").SetValue(Game, true);
        for (int i = 0; i < 60; i++) yield return null;
        var figure = (AdventurerFigure)Field("inventoryPreviewFigure").GetValue(Game);
        Assert.IsTrue(figure && Any(figure), "worn in the preview");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.MageTopPrefix + "2_f");
        CollectionAssert.Contains(Worn(figure), HeavyArmour.MageBoots + "_f");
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

    // The pieces brought in on 2026-12-07 (the sorceress dress as the woman mage's Uncommon, the tunic's and the Common
    // leather's seed variants), front three-quarter and back, on NPC figures; unity_nuevas_*.jpg and the worn pieces in the log.
    // One garment per run: all 33 figures in one run ran the GPU out of memory (d3d12, 2026-12-08).
    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureTheNewSeedVariants([Values("vestido", "tunica_f", "tunica_m", "cuero_f", "cuero_m")] string garment)
    {
        yield return Open();
        var set = StageSet();
        var all = new[] { GearSlot.Head, GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
        var cases = new List<(string name, Adventurer a)>();
        for (int k = 0; k < HeavyArmour.RobeVariantCount; k++)
        {
            int seed = ArmouryTuning.CrownLooks + k + HeavyArmour.RobeVariantCount * k; // cut k, and the colour moves too
            cases.Add(($"vestido_s{k}", Wearer(Rarity.Uncommon, seed, AdventurerClass.Sorcerer, Gender.Female, Armour.Cloth, GearSlot.Chest, GearSlot.Feet)));
            cases.Add(($"tunica_f_s{k}", Wearer(Rarity.Common, seed, AdventurerClass.Warrior, Gender.Female, Armour.Cloth, GearSlot.Chest)));
            cases.Add(($"tunica_m_s{k}", Wearer(Rarity.Common, seed, AdventurerClass.Sorcerer, Gender.Male, Armour.Cloth, GearSlot.Chest)));
            cases.Add(($"cuero_f_s{k}", Wearer(Rarity.Common, seed, AdventurerClass.Warrior, Gender.Female, Armour.Leather, all)));
        }
        cases.Add(("cuero_m", Wearer(Rarity.Common, ArmouryTuning.CrownLooks, AdventurerClass.Warrior, Gender.Male, Armour.Leather, all)));
        foreach (var (name, a) in cases)
        {
            if (!name.StartsWith(garment + "_") && name != garment) continue;
            var f = Dress(a);
            yield return Run(f, 45);
            Debug.Log($"NUEVAS {name}: {string.Join(", ", Worn(f))}");
            Body(f, $"nuevas_{name}", -35);
            Body(f, $"nuevas_{name}_espalda", 160);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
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

        for (int seed = 0; seed < HeavyArmour.MageVariantCount; seed++)
        {
            var v = Model(35, Rarity.Common, seed);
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
            // Common cloth wears maga_comun (Rare and up now wear the Witch set).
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
