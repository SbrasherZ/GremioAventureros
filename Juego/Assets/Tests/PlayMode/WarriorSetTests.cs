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

// The woman warrior's Rare mail set "del Oso Gris" (guerrero_oso.py): rules, slot mixes, shared materials,
// mesh/shape-key checks, and gallery sheets in docs/galeria/personajes/guerrero_oso/unity_*.jpg.
public class WarriorSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "guerrero_oso"));
    static readonly string Report = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "guerrero_unity.txt"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0);
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly Color Skin = new Color(0.93f, 0.78f, 0.68f), Hair = new Color(0.42f, 0.27f, 0.16f), Eyes = new Color(0.85f, 0.35f, 0.15f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    static readonly string[] MeshNames =
    {
        "guerrero_pecho_oso_f", "guerrero_hombrera_oso_f", "guerrero_brazales_oso_f",
        "guerrero_piernas_oso_f", "guerrero_piernas_tela_oso_f", "guerrero_botas_oso_f",
    };
    const int W = 900, H = 1600;

    static Adventurer Wearer(Rarity rarity = Rarity.Common, int seed = 1, AdventurerClass cls = AdventurerClass.Warrior,
        Gender gender = Gender.Female, Armour weight = Armour.Mail, params GearSlot[] slots)
    {
        var a = new Adventurer("Astrid", Rank.D) { Class = cls, Gender = gender };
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
    static bool Any(AdventurerFigure f) => Worn(f).Any(n => n.StartsWith("guerrero_"));
    static int Loose<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length;
    static int TrisOf(SkinnedMeshRenderer smr) => smr.sharedMesh.triangles.Length / 3;

    [UnityTest]
    public IEnumerator EachSlotShowsItsOwnCountsAndComesOffCleanly()
    {
        var full = Wearer(slots: new[] { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet, GearSlot.Head });
        var all = Dress(full);
        yield return null;

        foreach (string name in MeshNames) CollectionAssert.Contains(Worn(all), name);
        Assert.IsFalse(Worn(all).Any(n => n.StartsWith("uniforme") || n.StartsWith(HeavyArmour.RobePiece)), "the set covers the uniform");

        // Exact triangle budgets from Blender guerrero_oso.py.
        Assert.AreEqual(21599, TrisOf(all.Armour.Renderers.First(r => r.name == "guerrero_pecho_oso_f")), "chest tris");
        Assert.AreEqual(20999, TrisOf(all.Armour.Renderers.First(r => r.name == "guerrero_hombrera_oso_f")), "shoulder/mantle tris");
        Assert.AreEqual(6000, TrisOf(all.Armour.Renderers.First(r => r.name == "guerrero_brazales_oso_f")), "bracers tris");
        Assert.AreEqual(8015, TrisOf(all.Armour.Renderers.First(r => r.name == "guerrero_piernas_oso_f")), "legs tris");
        var stripsSmr = all.Armour.Renderers.First(r => r.name == "guerrero_piernas_tela_oso_f");
        Assert.AreEqual(3384, TrisOf(stripsSmr), "strips + wool tela tris");
        Assert.AreEqual(14899, TrisOf(all.Armour.Renderers.First(r => r.name == "guerrero_botas_oso_f")), "boots tris");

        // Whole set uses bone weights and Sit keys only: no Cloth components.
        Assert.AreEqual(0, all.Armour.GetComponentsInChildren<Cloth>(true).Length, "no Cloth component in the warrior set");

        // Flat boot sole lift, free hair (Head slot keeps what is worn today), skin covers active.
        Assert.IsTrue(all.Armour.Heel.HasValue && all.Armour.Heel.Value.hipLift > 0f && Mathf.Approximately(all.Armour.Heel.Value.footDeg, 0f), "stands flat on boot soles");
        if (all.Human.HairRenderer != null && all.Human.HairRenderer.sharedMesh != null)
            Assert.IsFalse(all.Human.HairRenderer.sharedMesh.name.EndsWith("(tucked)"), "head keeps hair untucked");
        Assert.IsTrue(Covers(all, 1.00f, 1.30f, 0.15f), "chest skin covered");
        Assert.IsTrue(Covers(all, 0.86f, 0.92f, 0.20f), "legs skin covered");
        Assert.IsTrue(Covers(all, 0.14f, 0.44f, 0.20f), "boots skin covered");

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

        // Slot by slot: Chest wears pecho + hombrera together; Head adds nothing.
        var slotExpected = new (GearSlot slot, string[] pieces, int uniformCount)[]
        {
            (GearSlot.Chest, new[] { "guerrero_pecho_oso_f", "guerrero_hombrera_oso_f" }, 2),
            (GearSlot.Hands, new[] { "guerrero_brazales_oso_f" }, 3),
            (GearSlot.Legs, new[] { "guerrero_piernas_oso_f", "guerrero_piernas_tela_oso_f" }, 2),
            (GearSlot.Feet, new[] { "guerrero_botas_oso_f" }, 2),
            (GearSlot.Head, Array.Empty<string>(), 3),
        };
        foreach (var (slot, expected, uniformCount) in slotExpected)
        {
            var one = Dress(Wearer(slots: slot));
            yield return null;
            CollectionAssert.AreEquivalent(expected, Worn(one).Where(n => n.StartsWith("guerrero_")), $"slot {slot}");
            Assert.AreEqual(uniformCount, Worn(one).Count(n => n.StartsWith("uniforme")), $"{slot}: the rest of the uniform stays");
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
    public IEnumerator OnlyAWomanWarriorInMailWearsItAndMixesPieceByPiece()
    {
        foreach (var (cls, gender, weight) in new[]
        {
            (AdventurerClass.Warrior, Gender.Male, Armour.Mail),
            (AdventurerClass.Brawler, Gender.Female, Armour.Mail),
            (AdventurerClass.Thief, Gender.Female, Armour.Mail),
            (AdventurerClass.Warrior, Gender.Female, Armour.Plate),
            (AdventurerClass.Warrior, Gender.Female, Armour.Leather),
            (AdventurerClass.Warrior, Gender.Female, Armour.Cloth),
        })
        {
            var f = Dress(Wearer(rarity: Rarity.Rare, cls: cls, gender: gender, weight: weight));
            yield return null;
            Assert.IsFalse(Any(f), $"{cls} {gender} {weight} should not wear guerrero_");
            Object.Destroy(f.gameObject);
            yield return null;
        }

        // Female Knight can also wear Mail (ArmouryTuning.CanWear(Knight, Mail)).
        var knightMail = Dress(Wearer(rarity: Rarity.Common, cls: AdventurerClass.Knight, gender: Gender.Female, weight: Armour.Mail));
        yield return null;
        Assert.IsTrue(Any(knightMail), "Female Knight wearing Mail should display the mail set");
        Object.Destroy(knightMail.gameObject);
        yield return null;

        // Mix piece-by-piece with Knight (Plate) and Leather (Rare/Epic).
        var chestAndKnight = Wearer(slots: GearSlot.Chest);
        chestAndKnight.Armour[(int)GearSlot.Legs] = GearItem.OfArmour(GearSlot.Legs, Armour.Plate, Rarity.Common, 1);
        chestAndKnight.Armour[(int)GearSlot.Head] = GearItem.OfArmour(GearSlot.Head, Armour.Plate, Rarity.Common, 1);
        var mk = Dress(chestAndKnight);
        yield return null;
        CollectionAssert.Contains(Worn(mk), "guerrero_pecho_oso_f");
        CollectionAssert.Contains(Worn(mk), "guerrero_hombrera_oso_f");
        CollectionAssert.Contains(Worn(mk), HeavyArmour.KnightLegs + "_f");
        CollectionAssert.Contains(Worn(mk), HeavyArmour.KnightHelm + "_f");
        Assert.IsTrue(Covers(mk, 1.00f, 1.30f, 0.15f), "mixed chest covered");
        Assert.IsTrue(Covers(mk, 0.84f, 1.05f, 0.20f), "mixed knight legs covered");
        Object.Destroy(mk.gameObject);
        yield return null;

        var legsAndLeather = Wearer(slots: GearSlot.Legs);
        legsAndLeather.Armour[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Rare, 1);
        legsAndLeather.Armour[(int)GearSlot.Head] = GearItem.OfArmour(GearSlot.Head, Armour.Leather, Rarity.Rare, 1);
        var ml = Dress(legsAndLeather);
        yield return null;
        CollectionAssert.Contains(Worn(ml), "guerrero_piernas_oso_f");
        CollectionAssert.Contains(Worn(ml), "guerrero_piernas_tela_oso_f");
        CollectionAssert.Contains(Worn(ml), "cuero_pecho_zarza_f");
        CollectionAssert.Contains(Worn(ml), "cuero_capucha_zarza_f");
        Assert.IsTrue(Covers(ml, 0.86f, 0.92f, 0.20f), "mixed warrior legs covered");
        Object.Destroy(ml.gameObject);
        yield return null;
    }

    [UnityTest]
    public IEnumerator EveryRarityWearsTheCommonSetAndNoSeedOrRarityChangesItsColour()
    {
        var chestPrefab = Resources.Load<GameObject>("Armaduras/guerrero_pecho_oso_f");
        var shoulderPrefab = Resources.Load<GameObject>("Armaduras/guerrero_hombrera_oso_f");
        var importedLeather = chestPrefab.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials.First(m => m.name.StartsWith(HeavyArmour.WarriorMatLeather) && !m.name.StartsWith(HeavyArmour.WarriorMatLeather2) && !m.name.StartsWith(HeavyArmour.WarriorMatLeatherTrim));
        var importedWool = Resources.Load<GameObject>("Armaduras/guerrero_piernas_oso_f").GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r => r.sharedMaterials).First(m => m.name.StartsWith(HeavyArmour.WarriorMatWool));
        var importedFur = shoulderPrefab.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials.First(m => m.name.StartsWith(HeavyArmour.WarriorMatFur));
        Color beforeLeather = importedLeather.GetColor("_BaseColor");
        Color beforeFur = importedFur.GetColor("_BaseColor");
        Color beforeWool = importedWool.GetColor("_BaseColor");
        Vector2 beforeWoolScale = importedWool.GetTextureScale("_BaseMap");
        Assert.AreEqual(0.4f, importedFur.GetFloat("_Cutoff"), 0.001f, "guerrero_pelo alpha clip 0.4");
        Assert.IsTrue(importedFur.IsKeywordEnabled("_ALPHATEST_ON"), "guerrero_pelo alpha clip keyword enabled");

        foreach (Rarity r in Enum.GetValues(typeof(Rarity)))
        {
            var f = Dress(Wearer(r));
            var boss = Model(35, r);
            yield return null;
            Assert.IsTrue(Any(f), $"figure in {r} mail");
            Assert.IsTrue(Any(boss), $"boss in {r} mail");
            Object.Destroy(f.gameObject);
            Object.Destroy(boss.transform.root.gameObject);
            yield return null;
        }

        int[] seeds = { 1, 2, 3, 77 };
        var figures = new AdventurerFigure[seeds.Length];
        for (int i = 0; i < seeds.Length; i++) figures[i] = Dress(Wearer(seed: seeds[i]));
        yield return null;

        var baseline = figures[0].Armour.Renderers.Where(r => r != null && r.name.StartsWith("guerrero_")).ToArray();
        Assert.IsNotEmpty(baseline, "the warrior wears guerrero_ renderers");
        for (int i = 1; i < figures.Length; i++)
        {
            var other = figures[i].Armour.Renderers.Where(r => r != null && r.name.StartsWith("guerrero_")).ToArray();
            Assert.AreEqual(baseline.Length, other.Length, $"seed {seeds[i]} renderer count");
            for (int r = 0; r < baseline.Length; r++)
            {
                var smrA = baseline[r];
                var smrB = other.First(x => x.name == smrA.name);
                var matsA = smrA.sharedMaterials;
                var matsB = smrB.sharedMaterials;
                Assert.AreEqual(matsA.Length, matsB.Length, $"seed {seeds[i]} {smrA.name} slot count");
                for (int s = 0; s < matsA.Length; s++)
                    Assert.AreSame(matsA[s], matsB[s], $"seed {seeds[i]} {smrA.name} slot {s}");
            }
        }
        foreach (var f in figures) Object.Destroy(f.gameObject);
        yield return null;

        Assert.AreEqual(beforeLeather, importedLeather.GetColor("_BaseColor"), "imported leather material was not mutated");
        Assert.AreEqual(beforeFur, importedFur.GetColor("_BaseColor"), "imported fur material was not mutated");
        Assert.AreEqual(beforeWool, importedWool.GetColor("_BaseColor"), "imported wool material was not mutated");
        Assert.AreEqual(beforeWoolScale, importedWool.GetTextureScale("_BaseMap"), "imported wool tiling was not mutated");
    }

    [UnityTest]
    public IEnumerator BodyShapeKeysAndSitKeysFollowBody()
    {
        var flat = Model(0);
        var full = Model(100);
        yield return null;

        var chestFlat = flat.Armour.Renderers.First(r => r.name == "guerrero_pecho_oso_f");
        var chestFull = full.Armour.Renderers.First(r => r.name == "guerrero_pecho_oso_f");
        Assert.AreEqual(25, chestFlat.sharedMesh.blendShapeCount, "25 shape keys in pecho");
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

        // Seated Sit_L / Sit_R engage.
        var legsSmr = flat.Armour.Renderers.First(r => r.name == "guerrero_piernas_oso_f");
        int sitL = legsSmr.sharedMesh.GetBlendShapeIndex("Sit_L");
        Assert.GreaterOrEqual(sitL, 0, "Sit_L key present on legs");
        Assert.Less(legsSmr.GetBlendShapeWeight(sitL), 1f, "standing Sit_L is 0");
        // The thigh bent straight to a seat's 90 degrees: which seat Sit() takes changes from run to run.
        var thigh = flat.Human.Bone("LeftUpperLeg");
        var rest = thigh.rotation;
        float seated = 0;
        foreach (float turn in new[] { -90f, 90f })
        {
            thigh.rotation = Quaternion.AngleAxis(turn, Vector3.Cross(Vector3.up, flat.Facing)) * rest;
            flat.Armour.DriveSitKeys();
            seated = Mathf.Max(seated, legsSmr.GetBlendShapeWeight(sitL));
        }
        Assert.Greater(seated, 85f, "seated Sit_L engages");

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

    static AdventurerFigure BossFigure(int chest, AdventurerClass? cls, Rarity rarity = Rarity.Common, int seed = 1, params (string key, int value)[] more)
    {
        var go = new GameObject("Jefa");
        go.transform.position = Stage + Vector3.up;
        var gear = BossGear.Starter();
        foreach (var slot in Slots) gear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Mail, rarity, seed);
        return (AdventurerFigure)BuildBoss.Invoke(null, new object[] { go.transform, Look(chest, more), gear, false, cls });
    }

    static AdventurerFigure Model(int chest, Rarity rarity = Rarity.Common, int seed = 1, params (string key, int value)[] more) =>
        BossFigure(chest, AdventurerClass.Warrior, rarity, seed, more);

    [UnityTest]
    public IEnumerator TheBossWearsItInTheArenaAndTheInventoryAsAWarrior()
    {
        foreach (var cls in new AdventurerClass?[] { AdventurerClass.Warrior, AdventurerClass.Brawler, AdventurerClass.Knight, null })
        {
            var f = BossFigure(35, cls);
            yield return null;
            Assert.AreEqual(cls == AdventurerClass.Warrior, Any(f), $"{cls}");
            Assert.IsNull(HeavyArmour.CivilPieces);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }

        const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, All);
        void Call(string name) => typeof(GuildBootstrap).GetMethod(name, All, null, Type.EmptyTypes, null).Invoke(Game, null);
        Directory.CreateDirectory(Folder);
        Game.Guild.PlayerLook = Look(35);
        Game.Guild.BossClass = AdventurerClass.Warrior;
        Call("SpawnPlayerBody");
        foreach (var slot in Slots) Game.Guild.PlayerGear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Mail, Rarity.Rare, 1);
        Time.timeScale = 1f;
        Call("OpenInventoryMenu");
        Field("inventoryCivilTab").SetValue(Game, false);
        Field("inventoryPreviewDirty").SetValue(Game, true);
        for (int i = 0; i < 60; i++) yield return null;
        var figure = (AdventurerFigure)Field("inventoryPreviewFigure").GetValue(Game);
        Assert.IsTrue(figure && Any(figure), "worn in the preview");
        Assert.IsFalse(Worn(figure).Any(n => n.StartsWith("uniforme")), "covers uniform");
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
                Close(f, "hombrera", -25, 1.38f, 0.62f);
                Close(f, "espalda_cerca", 165, 1.25f, 0.65f);
                Close(f, "pies", -30, 0.24f, 0.55f);
                Close(f, "manos", -60, 0.85f, 0.45f);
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

        // Sword & shield guard and arms raised / heavy swing.
        var root = new GameObject("Guardia");
        root.transform.position = Stage + Vector3.up;
        var axe = Enumerable.Range(0, 400).Select(s => WeaponGenerator.Generate(WeaponFamily.Axe, s, null, Rarity.Rare)).FirstOrDefault(w => w.Hands == Handedness.TwoHanded)
            ?? WeaponGenerator.Generate(WeaponFamily.Axe, 0, null, Rarity.Rare);
        var shield = WeaponGenerator.Generate(WeaponFamily.Shield, 3, null, Rarity.Rare);
        var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 7, null, Rarity.Rare);
        var fighter = AdventurerFigure.CreateFighter(root.transform, Attire.Warrior, 1, sword, shield, Wearer(Rarity.Rare));
        yield return Run(fighter, 90);
        Body(fighter, "guardia", -25);
        Body(fighter, "guardia_izq", 35);
        Body(fighter, "guardia_atras", 150);
        Close(fighter, "guardia_hombros", -25, 1.35f, 0.65f);
        Object.Destroy(root);
        root = new GameObject("Golpe");
        root.transform.position = Stage + Vector3.up;
        fighter = AdventurerFigure.CreateFighter(root.transform, Attire.Warrior, 1, axe, null, Wearer(Rarity.Rare));
        yield return Run(fighter, 30);
        Assert.IsTrue(fighter.Act(FigureClips.ActionTake.Chop, 0.4f, 0.3f));
        yield return Run(fighter, 24);
        Body(fighter, "golpe_alto", -40);
        Close(fighter, "golpe_alto_cerca", -40, 1.35f, 0.75f);
        Object.Destroy(root);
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
            var f = Model(45, Rarity.Rare, 1, more);
            yield return Run(f, 60);
            Body(f, label + "_34", -35);
            Body(f, label + "_espalda", 180);
            Close(f, label + "_torso", 0, 1.12f, 0.75f);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }

        // Mixed piece by piece with uniform, plus knight/leather mixes.
        foreach (var (label, slots) in new[]
        {
            ("pecho", new[] { GearSlot.Chest }),
            ("brazales", new[] { GearSlot.Hands }),
            ("piernas_botas", new[] { GearSlot.Legs, GearSlot.Feet }),
            ("pecho_piernas", new[] { GearSlot.Chest, GearSlot.Legs }),
        })
        {
            var m = Dress(Wearer(slots: slots));
            yield return Run(m, 60);
            Body(m, $"mezcla_{label}", -30);
            Body(m, $"mezcla_{label}_espalda", 155);
            Object.Destroy(m.gameObject);
            yield return null;
        }
        var mk = Wearer(Rarity.Rare, slots: new[] { GearSlot.Chest, GearSlot.Hands });
        mk.Armour[(int)GearSlot.Legs] = GearItem.OfArmour(GearSlot.Legs, Armour.Plate, Rarity.Rare, 1);
        mk.Armour[(int)GearSlot.Feet] = GearItem.OfArmour(GearSlot.Feet, Armour.Plate, Rarity.Rare, 1);
        var mixedKnight = Dress(mk);
        yield return Run(mixedKnight, 60);
        Body(mixedKnight, "mezcla_caballero", -30);
        Object.Destroy(mixedKnight.gameObject);
        yield return null;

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
            var t = Dress(Wearer());
            notes.Add($"figure and set {i}: {clock.Elapsed.TotalMilliseconds:0.0} ms, triangles {t.Armour.Renderers.Sum(TrisOf)}, cloth particles {string.Join("+", t.Armour.GetComponentsInChildren<Cloth>().Select(c => c.vertices.Length))}");
            t.SetDistant(true);
            notes.Add($"  far triangles {t.Armour.Renderers.Sum(TrisOf)}");
            Object.Destroy(t.gameObject);
            yield return null;
            clock.Restart();
            var bare = new Adventurer("Astrid", Rank.D) { Class = AdventurerClass.Warrior, Gender = Gender.Female };
            var u = Dress(bare);
            notes.Add($"  in the uniform: {clock.Elapsed.TotalMilliseconds:0.0} ms");
            Object.Destroy(u.gameObject);
            yield return null;
        }
        var crowd = Enumerable.Range(0, 6).Select(i => { var f = Dress(Wearer(seed: i + 1)); f.transform.position += Vector3.right * i; return f; }).ToList();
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
