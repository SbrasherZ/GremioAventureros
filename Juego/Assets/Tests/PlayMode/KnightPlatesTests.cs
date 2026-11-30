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

// The woman's plates "del Caballero", slot by slot, and their pictures (sheets in docs/galeria/personajes/placas_caballero/unity_*).
public class KnightPlatesTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "caballero"));
    static readonly string Report = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "caballero_unity.txt"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0); // high above the guild: nothing else in the frame
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly Color SkinTone = new Color(0.93f, 0.78f, 0.68f), Hair = new Color(0.42f, 0.27f, 0.16f), Eyes = new Color(0.85f, 0.35f, 0.15f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet, GearSlot.Head };
    static readonly string[] Names = { HeavyArmour.KnightTop, HeavyArmour.KnightGloves, HeavyArmour.KnightLegs, HeavyArmour.KnightBoots, HeavyArmour.KnightHelm };
    const int W = 900, H = 1600;

    static Adventurer Wearer(Rarity rarity = Rarity.Common, int seed = 0, AdventurerClass cls = AdventurerClass.Knight, Gender gender = Gender.Female, params GearSlot[] slots)
    {
        var a = new Adventurer("Ana", Rank.D) { Class = cls, Gender = gender };
        foreach (var slot in slots.Length > 0 ? slots : Slots) a.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Plate, rarity, seed);
        return a;
    }

    static AdventurerFigure Dress(Adventurer a)
    {
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        return AdventurerFigure.Create(go.transform, a);
    }

    static string[] Worn(AdventurerFigure f) => f.Armour == null ? Array.Empty<string>() : f.Armour.Renderers.Where(r => r).Select(r => r.name).ToArray();
    static SkinnedMeshRenderer Piece(AdventurerFigure f, string name) => f.Armour.Renderers.First(r => r && r.name.StartsWith(name));
    static int Loose<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length;

    static readonly MethodInfo BuildBoss = typeof(GuildBootstrap).GetMethod("BuildBossCombatFigure", BindingFlags.NonPublic | BindingFlags.Static);

    static AdventurerFigure Model(int chest, Rarity rarity = Rarity.Common, bool skirt = true, int seed = 0, params (string key, int value)[] more)
    {
        var look = new CharacterLook { Name = "Prueba", Female = true, Values = new Dictionary<string, int> { { "chest", chest }, { "height", 50 }, { "hair_style", 3 } } };
        foreach (var (key, value) in more) look.Set(key, value);
        var go = new GameObject("Jefa");
        go.transform.position = Stage + Vector3.up;
        var gear = BossGear.Starter();
        foreach (var slot in Slots) gear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Plate, rarity, seed);
        gear.Civil[(int)GearSlot.Legs] = skirt ? GearItem.OfGarment(GearSlot.Legs, GarmentStyles.KnightSkirt, seed) : null;
        return (AdventurerFigure)BuildBoss.Invoke(null, new object[] { go.transform, look, gear, false, AdventurerClass.Knight });
    }

    [UnityTest]
    public IEnumerator EachSlotShowsItsOwnAndComesOffCleanly()
    {
        var all = Dress(Wearer());
        yield return null;
        CollectionAssert.AreEquivalent(Names.Select(n => n + "_f"), Worn(all), "the five and nothing else: no uniform, none of the old plates");
        Assert.Greater(all.Armour.Heel.Value.hipLift, 0f, "she stands on the shoes' soles");
        Assert.IsFalse(all.Human.Jiggle != null && all.Human.Jiggle.ZoneEnabled(JiggleZone.Bust), "a breastplate holds the bust still");
        var human = all.Human;
        var pieces = all.Armour.Renderers.ToArray();
        Object.Destroy(all.Armour);
        yield return null;
        yield return null;
        Assert.IsTrue(pieces.All(p => p == null), "no piece left on the body");
        Assert.IsFalse(human.SkinRenderer.HasPropertyBlock(), "the whole skin drawn again");
        Object.Destroy(all.gameObject);
        yield return null;

        for (int i = 0; i < Slots.Length; i++)
        {
            var one = Dress(Wearer(slots: Slots[i]));
            yield return null;
            CollectionAssert.AreEquivalent(new[] { Names[i] + "_f" }, Worn(one).Where(n => n.StartsWith("placas_")));
            Assert.AreEqual(Slots[i] == GearSlot.Hands || Slots[i] == GearSlot.Head ? 3 : 2, Worn(one).Count(n => n.StartsWith("uniforme")), $"{Slots[i]}: the rest of the uniform stays");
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

        var man = Dress(Wearer(gender: Gender.Male));
        yield return null;
        Assert.IsFalse(Worn(man).Any(n => n.StartsWith("placas_")), "men keep theirs");
        Assert.IsTrue(Worn(man).Any(n => n.StartsWith("peto_placas")));
        Object.Destroy(man.gameObject);
    }

    [UnityTest]
    public IEnumerator RaritiesAndSeedsDyeTheSameMeshesFromSharedMaterials()
    {
        Material Of(AdventurerFigure f, string piece, string name) => Piece(f, piece).sharedMaterials.First(m => m.name == name);
        bool Shows(AdventurerFigure f, string name) => f.Armour.Renderers.SelectMany(r => r.sharedMaterials).Any(m => m.name.Contains(name));
        var common = Dress(Wearer());
        var steels = new HashSet<Color>();
        foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
        {
            var f = Dress(Wearer(rarity));
            var twin = Dress(Wearer(rarity));
            yield return null;
            steels.Add(Of(f, HeavyArmour.KnightTop, "placas_acero").GetColor("_BaseColor"));
            Assert.AreSame(Of(f, HeavyArmour.KnightTop, "placas_acero"), Of(twin, HeavyArmour.KnightTop, "placas_acero"), "one material for all");
            Assert.AreEqual(rarity >= Rarity.Rare, Shows(f, "acero_adorno"), $"{rarity}: ornaments");
            Assert.AreEqual(rarity >= Rarity.Epic, Shows(f, "acero_ala"), $"{rarity}: wings");
            foreach (var name in Names)
            {
                Assert.AreSame(Piece(common, name).sharedMesh, Piece(f, name).sharedMesh, "no mesh of its own");
                if (rarity >= Rarity.Epic) Assert.AreEqual(Piece(f, name).sharedMesh.subMeshCount, Piece(f, name).sharedMaterials.Length, name);
            }
            foreach (var x in new[] { f, twin }) Object.Destroy(x.gameObject);
            yield return null;
        }
        Assert.AreEqual(6, steels.Count, "a metal per rarity");
        int other = Enumerable.Range(1, 50).First(s => HeavyArmour.KnightClothOf(s) != 0);
        var seeded = Dress(Wearer(seed: other));
        yield return null;
        Assert.AreNotEqual(Of(seeded, HeavyArmour.KnightTop, "placas_lienzo").GetColor("_BaseColor"), Of(common, HeavyArmour.KnightTop, "placas_lienzo").GetColor("_BaseColor"));
        Object.Destroy(seeded.gameObject);
        Object.Destroy(common.gameObject);
    }

    // The skin the pieces cover is not drawn (so none can come through them, in any body or pose): bust, belly, hips and seat.
    [UnityTest]
    public IEnumerator NoForbiddenSkinIsDrawnUnderThem()
    {
        foreach (int chest in new[] { 0, 35, 70, 100 })
        {
            var f = Model(chest);
            yield return null;
            Assert.IsTrue(Covers(f, 1.10f, 1.35f, 0.15f), $"bust {chest}: the chest");
            Assert.IsTrue(Covers(f, 0.84f, 1.05f, 0.20f), $"bust {chest}: hips and seat");
            Assert.IsTrue(Covers(f, 0.20f, 0.66f, 0.15f), $"bust {chest}: knees and shins");
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }
        // Mixed with the leather's and the brawler's, the shader's four boxes still hold them all.
        foreach (var mix in Mixes())
        {
            var f = Dress(mix.who);
            yield return null;
            if (mix.who.Armour[(int)GearSlot.Chest].Weight == Armour.Plate) Assert.IsTrue(Covers(f, 1.10f, 1.35f, 0.15f), $"{mix.label}: the bust");
            else Assert.IsTrue(Covers(f, 0.84f, 1.05f, 0.20f), $"{mix.label}: hips and seat");
            Object.Destroy(f.gameObject);
            yield return null;
        }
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

    static IEnumerable<(string label, Adventurer who)> Mixes()
    {
        Adventurer With(AdventurerClass cls, Armour weight, Rarity rarity, params GearSlot[] others)
        {
            var a = Wearer(cls: cls);
            foreach (var slot in others) a.Armour[(int)slot] = GearItem.OfArmour(slot, weight, rarity, 1);
            return a;
        }
        yield return ("pecho_piernas_grulla", With(AdventurerClass.Brawler, Armour.Cloth, Rarity.Common, GearSlot.Legs, GearSlot.Feet));
        yield return ("piernas_pecho_grulla", With(AdventurerClass.Brawler, Armour.Cloth, Rarity.Common, GearSlot.Chest, GearSlot.Hands));
        yield return ("pecho_piernas_zarza", With(AdventurerClass.Warrior, Armour.Leather, Rarity.Rare, GearSlot.Legs, GearSlot.Feet));
        yield return ("piernas_pecho_zarza", With(AdventurerClass.Warrior, Armour.Leather, Rarity.Rare, GearSlot.Chest, GearSlot.Hands));
        yield return ("pecho_piernas_halcon", With(AdventurerClass.Warrior, Armour.Leather, Rarity.Epic, GearSlot.Legs, GearSlot.Head));
    }

    [UnityTest]
    public IEnumerator TheSkirtIsACivilGarmentWornUnderTheTassetsToo()
    {
        foreach (bool skirt in new[] { true, false })
        {
            var f = Model(35, skirt: skirt);
            yield return null;
            Assert.AreEqual(skirt, Worn(f).Contains(HeavyArmour.KnightSkirtPiece + "_f"));
            Assert.AreEqual(skirt ? 1 : 0, f.Armour.GetComponentsInChildren<Cloth>().Length);
            Assert.IsNull(HeavyArmour.CivilPieces);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }
        var gear = BossGear.Starter();
        gear.Civil[(int)GearSlot.Legs] = GearItem.OfGarment(GearSlot.Legs, GarmentStyles.KnightSkirt, 0);
        CollectionAssert.Contains(AdventurerFigure.CivilPieces(gear, true), HeavyArmour.KnightSkirtPiece);
        CollectionAssert.DoesNotContain(AdventurerFigure.CivilPieces(gear, false), HeavyArmour.KnightSkirtPiece);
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
    public IEnumerator CaptureBustsAndPoses()
    {
        yield return Open();
        var set = StageSet();
        foreach (int chest in new[] { 35, 0, 70, 100 })
        {
            var f = Model(chest);
            yield return Run(f, 60);
            Body(f, $"busto{chest}_34", -35);
            Close(f, $"busto{chest}_frente", 0, 1.22f, 0.70f);
            Close(f, $"busto{chest}_perfil", -90, 1.22f, 0.70f);
            if (chest == 35)
            {
                Body(f, "frente", 0);
                Body(f, "perfil", -90);
                Body(f, "espalda", 180);
                Close(f, "cinto", -30, 0.92f, 0.60f);
                Close(f, "yelmo", -35, 1.55f, 0.50f);
                Close(f, "yelmo_espalda", 150, 1.50f, 0.60f);
                Close(f, "pies", -30, 0.30f, 0.65f);
                Close(f, "manos", -60, 0.85f, 0.45f);
                Far(f, "13m_cerca");
                f.SetDistant(true);
                yield return Run(f, 60);
                Far(f, "13m_lejos");
                Close(f, "lejos_de_cerca", -30, 1.0f, 1.2f);
                f.SetDistant(false);
            }
            if (chest == 35 || chest == 100)
            {
                yield return Run(f, 90, 1.4f);
                Body(f, $"busto{chest}_caminando", -60);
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
        foreach (int chest in new[] { 35, 100 }) // arms up, straight from the bones
        {
            var f = Model(chest);
            yield return Run(f, 60);
            foreach (var side in new[] { "Left", "Right" })
            {
                var upper = f.Human.Bone(side + "UpperArm");
                var lower = f.Human.Bone(side + "LowerArm");
                var outward = Vector3.Project(upper.position - f.Human.Bone("Hips").position, f.Human.transform.right).normalized;
                upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, Vector3.up * 0.8f + outward * 0.6f) * upper.rotation;
            }
            Body(f, $"busto{chest}_brazos_arriba", -20);
            Body(f, $"busto{chest}_brazos_arriba_espalda", 160);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }
        var root = new GameObject("Guardia");
        root.transform.position = Stage + Vector3.up;
        var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Common);
        var shield = WeaponGenerator.Generate(WeaponFamily.Shield, 1, null, Rarity.Common);
        var fighter = AdventurerFigure.CreateFighter(root.transform, Attire.Knight, 1, sword, shield, Wearer());
        yield return Run(fighter, 90);
        Body(fighter, "guardia", -25);
        Body(fighter, "guardia_izq", 35);
        Body(fighter, "guardia_atras", 150);
        Object.Destroy(root);
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureRaritiesBodiesAndMixes()
    {
        yield return Open();
        var set = StageSet();
        foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
        {
            var f = Model(45, rarity, seed: rarity >= Rarity.Epic ? Enumerable.Range(1, 99).First(s => HeavyArmour.KnightClothOf(s) == 1) : 0);
            yield return Run(f, 60);
            Body(f, $"rareza_{(int)rarity}", -30);
            Body(f, $"rareza_{(int)rarity}_espalda", 155);
            Close(f, $"rareza_{(int)rarity}_cerca", -25, 1.38f, 0.75f);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }
        foreach (var (label, more) in new[]
        {
            ("cadera", new[] { ("hips", 100), ("thighs", 100), ("glutes", 100) }), ("delgada", new[] { ("weight", 0) }), ("pesada", new[] { ("weight", 100), ("belly", 100) }),
            ("todo", new[] { ("hips", 100), ("thighs", 100), ("weight", 100), ("belly", 100), ("muscle", 100), ("shoulders", 100) }),
        })
        {
            var f = Model(45, Rarity.Common, true, 0, more);
            yield return Run(f, 60);
            Body(f, label + "_34", -35);
            Body(f, label + "_espalda", 180);
            Close(f, label + "_torso", 0, 1.12f, 0.80f);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }
        foreach (var mix in Mixes())
        {
            var m = Dress(mix.who);
            yield return Run(m, 60);
            Body(m, "mezcla_" + mix.label, -30);
            Body(m, $"mezcla_{mix.label}_espalda", 155);
            Object.Destroy(m.gameObject);
            yield return null;
        }
        foreach (var slot in Slots) // with the uniform, as one who has bought a piece goes
        {
            var m = Dress(Wearer(slots: slot));
            yield return Run(m, 60);
            Body(m, $"sola_{slot}", -30);
            Body(m, $"sola_{slot}_espalda", 155);
            Object.Destroy(m.gameObject);
            yield return null;
        }
        foreach (int seed in new[] { 0, 1 }) // before and after
        {
            HeavyArmour.OldWomanPlates = seed == 0;
            try
            {
                var f = Model(35, skirt: false);
                yield return Run(f, 60);
                Body(f, seed == 0 ? "antes" : "despues", -30);
                Body(f, seed == 0 ? "antes_espalda" : "despues_espalda", 155);
                Object.Destroy(f.transform.root.gameObject);
            }
            finally { HeavyArmour.OldWomanPlates = false; }
            yield return null;
        }
        foreach (int pitch in new[] { 10, 45, 70 }) // first person, looking down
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

    // The skirt against the plates over and under it, frame by frame: its particles out through the tassets or fauld, and inside the
    // cuisses and knees.
    [UnityTest, Timeout(600000)]
    public IEnumerator MeasureTheSkirt()
    {
        yield return Open();
        foreach (int chest in new[] { 35 })
        {
            var f = Model(chest);
            yield return Run(f, 60);
            Tell("reposo", f, 1, null);
            yield return Walk("caminar", f, 1.4f);
            yield return Walk("correr", f, 4.5f);
            f.transform.position = Stage + Vector3.up;
            f.Sit();
            yield return Run(f, 180);
            Tell("sentada", f, 1, null);
            Object.Destroy(f.transform.root.gameObject);
        }
        Time.captureDeltaTime = 0;
        File.WriteAllLines(Report.Replace(".txt", "_falda.txt"), notes);
        Debug.Log(string.Join("\n", notes));
    }

    IEnumerator Walk(string label, AdventurerFigure f, float speed)
    {
        yield return Run(f, 60, speed);
        var sum = new int[2];
        var worst = new float[2];
        for (int i = 0; i < 60; i++)
        {
            yield return Run(f, 1, speed);
            var (n, w) = Crossings(f);
            for (int k = 0; k < 2; k++) { sum[k] += n[k]; worst[k] = Mathf.Max(worst[k], w[k]); }
        }
        notes.Add($"{label}: por cuadro fuera de escarcelas {sum[0] / 60f:0.0} (peor {worst[0] * 1000:0} mm), dentro de quijotes y rodillas {sum[1] / 60f:0.0} (peor {worst[1] * 1000:0} mm)");
    }

    void Tell(string label, AdventurerFigure f, int frames, object _)
    {
        var (n, w) = Crossings(f);
        notes.Add($"{label}: fuera de escarcelas {n[0]} (peor {w[0] * 1000:0} mm), dentro de quijotes y rodillas {n[1]} (peor {w[1] * 1000:0} mm) de {f.Armour.GetComponentInChildren<Cloth>().vertices.Length}");
    }

    static (int[] n, float[] worst) Crossings(AdventurerFigure f)
    {
        var legs = Piece(f, HeavyArmour.KnightLegs);
        var skirt = Piece(f, HeavyArmour.KnightSkirtPiece);
        var baked = new Mesh();
        legs.BakeMesh(baked, true);
        var bind = legs.sharedMesh.vertices;
        var up = legs.transform.InverseTransformDirection(f.Human.transform.up);
        var tris = Enumerable.Range(0, legs.sharedMaterials.Length).Where(i => legs.sharedMaterials[i].name.Contains("acero")).SelectMany(i => baked.GetTriangles(i)).ToArray(); // not the breeches and hose
        baked.triangles = tris;
        float floor = bind.Min(v => Vector3.Dot(v, up));
        var go = new GameObject("QA legs") { layer = 2 };
        go.transform.SetPositionAndRotation(legs.transform.position, legs.transform.rotation);
        var col = go.AddComponent<MeshCollider>();
        col.sharedMesh = baked;
        Physics.SyncTransforms();
        var n = new int[2];
        var worst = new float[2];
        var cloth = skirt.GetComponent<Cloth>();
        var rootBone = skirt.rootBone;
        var hips = f.Human.Bone("Hips").position;
        foreach (var local in cloth.vertices)
        {
            var p = rootBone.position + rootBone.rotation * local; // Cloth.vertices are in the root bone's space, unscaled
            var axis = new[] { "Left", "Right" }.Select(s => Nearest(p, f.Human.Bone(s + "UpperLeg").position, f.Human.Bone(s + "LowerLeg").position)).OrderBy(a => (a - p).sqrMagnitude).First();
            var fromHips = Vector3.ProjectOnPlane(p - hips, Vector3.up).normalized;
            if (fromHips == Vector3.zero) continue;
            // Out through a tasset: its outer face lies just behind the particle.
            if (col.Raycast(new Ray(p + fromHips * 0.001f, -fromHips), out var hit, 0.03f) && High(hit) > 0.30f) { n[0]++; worst[0] = Mathf.Max(worst[0], hit.distance); }
            var outward = (p - axis).normalized;
            // In a cuisse: its outer face lies just before the particle.
            if (col.Raycast(new Ray(p + outward * 0.03f, -outward), out hit, 0.03f) && High(hit) < 0.28f) { n[1]++; worst[1] = Mathf.Max(worst[1], 0.03f - hit.distance); }
        }
        Object.Destroy(go);
        Object.Destroy(baked);
        return (n, worst);
        // Height over the piece's lowest point (its lower knee lame, about 0.46 m) at bind: tassets and fauld from 0.75.
        float High(RaycastHit h) => Vector3.Dot(bind[tris[h.triangleIndex * 3]], up) - floor;
    }

    static Vector3 Nearest(Vector3 p, Vector3 a, Vector3 b) => a + (b - a) * Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude);

    // What dressing costs, and six and twenty-five of them a frame, against the plates before.
    [UnityTest, Timeout(900000)]
    public IEnumerator MeasureTheSet()
    {
        yield return Open();
        Time.captureDeltaTime = 0;
        foreach (bool old in new[] { false, true })
        {
            HeavyArmour.OldWomanPlates = old;
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    var clock = Stopwatch.StartNew();
                    var t = Dress(Wearer());
                    notes.Add($"old {old}, figure and set {i}: {clock.Elapsed.TotalMilliseconds:0.0} ms, triangles {Triangles(t)}");
                    t.SetDistant(true);
                    notes.Add($"  far triangles {Triangles(t)}");
                    Object.Destroy(t.gameObject);
                    yield return null;
                    clock.Restart();
                    var u = Dress(new Adventurer("Ana", Rank.D) { Class = AdventurerClass.Knight, Gender = Gender.Female });
                    notes.Add($"  in the uniform: {clock.Elapsed.TotalMilliseconds:0.0} ms");
                    Object.Destroy(u.gameObject);
                    yield return null;
                }
                foreach (int count in new[] { 6, 25 })
                {
                    var crowd = Enumerable.Range(0, count).Select(i => { var f = Dress(Wearer((Rarity)(i % 4), i)); f.transform.position += Vector3.right * (i % 5) + Vector3.forward * (i / 5); return f; }).ToList();
                    foreach (bool distant in new[] { false, true })
                    {
                        foreach (var f in crowd) f.SetDistant(distant);
                        for (int i = 0; i < 30; i++) { foreach (var f in crowd) f.Tick(Time.deltaTime, null, false); yield return null; }
                        var clock = Stopwatch.StartNew();
                        for (int i = 0; i < 120; i++) { foreach (var f in crowd) f.Tick(Time.deltaTime, null, false); yield return null; }
                        notes.Add($"old {old}, {count} figures, far {distant}: {clock.Elapsed.TotalMilliseconds / 120:0.00} ms a frame");
                    }
                    foreach (var f in crowd) Object.Destroy(f.gameObject);
                    yield return null;
                }
            }
            finally { HeavyArmour.OldWomanPlates = false; }
        }
        File.WriteAllLines(Report, notes);
        Debug.Log(string.Join("\n", notes));
    }

    // What is drawn: a renderer shows as many submeshes as it has materials.
    static int Triangles(AdventurerFigure f) => f.Armour.Renderers.Sum(r => Enumerable.Range(0, Mathf.Min(r.sharedMesh.subMeshCount, r.sharedMaterials.Length)).Sum(s => (int)r.sharedMesh.GetIndexCount(s) / 3));

    void Body(AdventurerFigure f, string name, float yaw) => Shot(name, f.transform.position - Vector3.up, yaw, 0.84f, 1.95f, W, H);
    void Close(AdventurerFigure f, string name, float yaw, float height, float span) => Shot(name, f.transform.position - Vector3.up, yaw, height, span, 1200, 1200);
    void Far(AdventurerFigure f, string name) => Shot(name, f.transform.position - Vector3.up, -25, 0.84f, 1.95f, W, H, 13f);

    // yaw as in the Blender sheets: 0 from the front, negative shows her left side.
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
