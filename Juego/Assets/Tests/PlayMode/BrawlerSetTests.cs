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

// The woman brawler's set "de la Grulla", worn piece by piece, and its pictures (sheets in docs/galeria/personajes/luchador_grulla/unity_*).
public class BrawlerSetTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "luchador"));
    static readonly string RareFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes", "luchador_rara_hydrogen"));
    static readonly string Report = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "luchador_unity.txt"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0); // high above the guild: nothing else in the frame
    static readonly Color Background = new Color(0.36f, 0.38f, 0.42f);
    static readonly Color Skin = new Color(0.93f, 0.78f, 0.68f), Hair = new Color(0.42f, 0.27f, 0.16f), Eyes = new Color(0.85f, 0.35f, 0.15f);
    static readonly GearSlot[] Slots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    static readonly string[] Names = { "luchador_pecho_grulla", "luchador_vendas_grulla", "luchador_piernas_grulla", "luchador_sandalias_grulla" };
    const int W = 900, H = 1600;

    static int SeedOf(int palette) => Enumerable.Range(1, 200).First(s => HeavyArmour.CranePaletteOf(s) == palette);

    static Adventurer Wearer(Rarity rarity = Rarity.Common, int palette = 0, AdventurerClass cls = AdventurerClass.Brawler, Gender gender = Gender.Female, params GearSlot[] slots)
    {
        var a = new Adventurer("Ana", Rank.D) { Class = cls, Gender = gender };
        foreach (var slot in slots.Length > 0 ? slots : Slots) a.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, rarity, SeedOf(palette));
        return a;
    }

    static AdventurerFigure Dress(Adventurer a)
    {
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        return AdventurerFigure.Create(go.transform, a);
    }

    static string[] Worn(AdventurerFigure f) => f.Armour == null ? Array.Empty<string>() : f.Armour.Renderers.Where(r => r).Select(r => r.name).ToArray();
    static bool Any(AdventurerFigure f) => Worn(f).Any(n => n.StartsWith("luchador_"));
    static int Loose<T>() where T : Object => Resources.FindObjectsOfTypeAll<T>().Length;

    [UnityTest]
    public IEnumerator EachPieceShowsItsOwnAndComesOffCleanly()
    {
        var all = Dress(Wearer());
        yield return null;
        foreach (string name in Names) CollectionAssert.Contains(Worn(all), name + "_f");
        Assert.IsFalse(Worn(all).Any(n => n.StartsWith("uniforme") || n.StartsWith(HeavyArmour.RobePiece)), "the set covers the uniform, and no robe");
        Assert.AreEqual(2, all.Armour.GetComponentsInChildren<Cloth>().Length, "the jacket's skirt and cords; the sash's ends and the shin cords");
        Assert.Greater(all.Armour.Heel.Value.hipLift, 0f, "she stands on the sandals' soles");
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
            CollectionAssert.AreEquivalent(new[] { Names[i] + "_f" }, Worn(one).Where(n => n.StartsWith("luchador_") && !n.Contains("_tela_")));
            Assert.AreEqual(Slots[i] == GearSlot.Hands ? 3 : 2, Worn(one).Count(n => n.StartsWith("uniforme")), $"{Slots[i]}: the rest of the uniform stays");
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
    public IEnumerator OnlyABrawlerWearsIt() // the man brawler has his own Grulla since 2026-12-09 (BrawlerManSetTests)
    {
        foreach (var (cls, gender) in new[] { (AdventurerClass.Sorcerer, Gender.Male), (AdventurerClass.Healer, Gender.Female), (AdventurerClass.Sorcerer, Gender.Female) })
        {
            var f = Dress(Wearer(cls: cls, gender: gender));
            yield return null;
            Assert.IsFalse(Any(f), $"{cls} {gender}");
            // a woman's cloth chest is the Common mage set since 2026-12-03; a man keeps the old robe
            string robe = gender == Gender.Female ? HeavyArmour.MageTopPrefix : HeavyArmour.RobePiece;
            Assert.IsTrue(Worn(f).Any(n => n.StartsWith(robe)), $"{cls} {gender}: as before");
            Object.Destroy(f.gameObject);
            yield return null;
        }
    }

    [Test]
    public void SmallSeedsHitEveryPalette()
    {
        var palettes = Enumerable.Range(0, 64).Select(HeavyArmour.CranePaletteOf).ToList();
        for (int p = 0; p < HeavyArmour.CranePaletteCount; p++)
            Assert.GreaterOrEqual(palettes.Count(x => x == p), 64 / HeavyArmour.CranePaletteCount / 2, $"palette {p} in seeds 0..63");
        Assert.AreEqual(palettes, Enumerable.Range(0, 64).Select(HeavyArmour.CranePaletteOf).ToList(), "the same seed, the same palette");
    }

    [UnityTest]
    public IEnumerator SeedsPickThePaletteAndNoRarityRecolours()
    {
        Material Of(AdventurerFigure f, string cloth) => f.Armour.Renderers.SelectMany(r => r.sharedMaterials).First(m => m.name.Contains(cloth));
        var jackets = new HashSet<Color>();
        for (int p = 0; p < HeavyArmour.CranePaletteCount; p++)
        {
            var f = Dress(Wearer(palette: p));
            var twin = Dress(Wearer(palette: p));
            var epic = Dress(Wearer(Rarity.Epic, p));
            yield return null;
            jackets.Add(Of(f, "lino_chaqueta").GetColor("_BaseColor"));
            Assert.AreSame(Of(f, "lino_chaqueta"), Of(twin, "lino_chaqueta"), "one material for all");
            Assert.AreSame(Of(epic, "lino_chaqueta"), Of(f, "lino_chaqueta"), "rarity never recolours");
            Assert.AreSame(Of(epic, "cordon"), Of(f, "cordon"));
            StringAssert.Contains(p == 0 ? "luchador_grulla_base" : $"luchador_grulla_c{p}_base", Of(f, "luchador_grulla").GetTexture("_BaseMap").name);
            foreach (var x in new[] { f, twin, epic }) Object.Destroy(x.gameObject);
            yield return null;
        }
        Assert.AreEqual(HeavyArmour.CranePaletteCount, jackets.Count);
    }

    static CharacterLook Look(int chest, params (string key, int value)[] more)
    {
        var look = new CharacterLook { Name = "Prueba", Female = true, Values = new Dictionary<string, int> { { "chest", chest }, { "height", 50 }, { "hair_style", 3 } } };
        foreach (var (key, value) in more) look.Set(key, value);
        return look;
    }

    static readonly MethodInfo BuildBoss = typeof(GuildBootstrap).GetMethod("BuildBossCombatFigure", BindingFlags.NonPublic | BindingFlags.Static);

    static AdventurerFigure BossFigure(int chest, AdventurerClass? cls, Rarity rarity = Rarity.Common, int palette = 0, params (string key, int value)[] more)
    {
        var go = new GameObject("Jefa");
        go.transform.position = Stage + Vector3.up;
        var gear = BossGear.Starter();
        foreach (var slot in Slots) gear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, rarity, SeedOf(palette));
        return (AdventurerFigure)BuildBoss.Invoke(null, new object[] { go.transform, Look(chest, more), gear, false, cls });
    }

    static AdventurerFigure Model(int chest, Rarity rarity = Rarity.Common, int palette = 0, params (string key, int value)[] more) =>
        BossFigure(chest, AdventurerClass.Brawler, rarity, palette, more);

    [UnityTest]
    public IEnumerator TheBossWearsItInTheArenaAndTheInventoryAsABrawler()
    {
        foreach (var cls in new AdventurerClass?[] { AdventurerClass.Brawler, AdventurerClass.Warrior, null })
        {
            var f = BossFigure(35, cls);
            yield return null;
            Assert.AreEqual(cls == AdventurerClass.Brawler, Any(f), $"{cls}");
            Assert.IsNull(HeavyArmour.CivilPieces);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }

        const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, All);
        void Call(string name) => typeof(GuildBootstrap).GetMethod(name, All, null, Type.EmptyTypes, null).Invoke(Game, null);
        Directory.CreateDirectory(Folder);
        Game.Guild.PlayerLook = Look(35);
        Game.Guild.BossClass = AdventurerClass.Brawler;
        Call("SpawnPlayerBody");
        foreach (var slot in Slots) Game.Guild.PlayerGear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, Rarity.Common, SeedOf(1));
        Time.timeScale = 1f;
        Call("OpenInventoryMenu");
        Field("inventoryCivilTab").SetValue(Game, false);
        Field("inventoryPreviewDirty").SetValue(Game, true);
        for (int i = 0; i < 60; i++) yield return null;
        var figure = (AdventurerFigure)Field("inventoryPreviewFigure").GetValue(Game);
        Assert.IsTrue(figure && Any(figure), "worn in the preview");
        Assert.IsFalse(Worn(figure).Any(n => n.StartsWith(HeavyArmour.RobePiece)), "not the robe");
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
                Close(f, "faja", -30, 0.92f, 0.60f);
                Close(f, "espalda_cerca", 165, 1.25f, 0.65f);
                Close(f, "pies", -30, 0.14f, 0.45f);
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
        // Fists: the guard and the three blows at contact.
        var root = new GameObject("Guardia");
        root.transform.position = Stage + Vector3.up;
        var fighter = AdventurerFigure.CreateFighter(root.transform, Attire.Brawler, 1, null, null, Wearer());
        yield return Run(fighter, 90);
        Body(fighter, "guardia", -25);
        Body(fighter, "guardia_izq", 35);
        Body(fighter, "guardia_atras", 150);
        Close(fighter, "guardia_manos", -25, 1.25f, 0.6f);
        foreach (var take in new[] { FigureClips.ActionTake.Jab, FigureClips.ActionTake.Cross, FigureClips.ActionTake.Hook })
        {
            Assert.IsTrue(fighter.Act(take, 0.4f, 0.3f));
            yield return Run(fighter, 24);
            Body(fighter, $"golpe_{take}", -40);
            Close(fighter, $"golpe_{take}_cerca", -40, 1.25f, 0.8f);
            yield return Run(fighter, 60);
        }
        Object.Destroy(root);
        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureBodiesPalettesAndMixes()
    {
        yield return Open();
        var set = StageSet();
        foreach (var (label, more) in new[]
        {
            ("cadera", new[] { ("hips", 100), ("thighs", 100), ("glutes", 100) }), ("delgada", new[] { ("weight", 0) }), ("pesada", new[] { ("weight", 100), ("belly", 100) }),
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
        for (int p = 0; p < HeavyArmour.CranePaletteCount; p++)
        {
            var f = Model(45, Rarity.Common, p);
            yield return Run(f, 40);
            Body(f, $"paleta{p}", -30);
            Body(f, $"paleta{p}_espalda", 160);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }
        foreach (var rarity in new[] { Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Epic })
        {
            var f = Model(45, rarity);
            yield return Run(f, 40);
            Body(f, $"rareza_{(int)rarity}", -30);
            Object.Destroy(f.transform.root.gameObject);
            yield return null;
        }
        // With the uniform, as one who has bought a piece or two goes.
        foreach (var (label, slots) in new[] { ("pecho", new[] { GearSlot.Chest }), ("vendas", new[] { GearSlot.Hands }), ("piernas_pies", new[] { GearSlot.Legs, GearSlot.Feet }), ("pecho_piernas", new[] { GearSlot.Chest, GearSlot.Legs }) })
        {
            var m = Dress(Wearer(slots: slots));
            yield return Run(m, 60);
            Body(m, $"mezcla_{label}", -30);
            Body(m, $"mezcla_{label}_espalda", 155);
            Object.Destroy(m.gameObject);
            yield return null;
        }
        foreach (int pitch in new[] { 45, 70 }) // first person, looking down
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

    // What dressing costs, and its Cloth a frame: six of them, with and without.
    [UnityTest, Timeout(600000)]
    public IEnumerator MeasureTheSet()
    {
        yield return Open();
        Time.captureDeltaTime = 0;
        for (int i = 0; i < 4; i++)
        {
            var clock = Stopwatch.StartNew();
            var t = Dress(Wearer());
            notes.Add($"figure and set {i}: {clock.Elapsed.TotalMilliseconds:0.0} ms, triangles {t.Armour.Renderers.Sum(r => r.sharedMesh.triangles.Length / 3)}, cloth particles {string.Join("+", t.Armour.GetComponentsInChildren<Cloth>().Select(c => c.vertices.Length))}");
            t.SetDistant(true);
            notes.Add($"  far triangles {t.Armour.Renderers.Sum(r => r.sharedMesh.triangles.Length / 3)}");
            Object.Destroy(t.gameObject);
            yield return null;
            clock.Restart();
            var bare = new Adventurer("Ana", Rank.D) { Class = AdventurerClass.Brawler, Gender = Gender.Female };
            var u = Dress(bare);
            notes.Add($"  in the uniform: {clock.Elapsed.TotalMilliseconds:0.0} ms");
            Object.Destroy(u.gameObject);
            yield return null;
        }
        var crowd = Enumerable.Range(0, 6).Select(i => { var f = Dress(Wearer(palette: i % 4)); f.transform.position += Vector3.right * i; return f; }).ToList();
        foreach (bool on in new[] { true, false, true, false })
        {
            foreach (var f in crowd) f.Armour.SetClothActive(on);
            for (int i = 0; i < 30; i++) { foreach (var f in crowd) f.Tick(Time.deltaTime, null, false); yield return null; }
            var clock = Stopwatch.StartNew();
            for (int i = 0; i < 120; i++) { foreach (var f in crowd) f.Tick(Time.deltaTime, null, false); yield return null; }
            notes.Add($"six, cloth {on}: {clock.Elapsed.TotalMilliseconds / 120:0.00} ms a frame");
        }
        foreach (var f in crowd) Object.Destroy(f.gameObject);
        File.WriteAllLines(Report, notes);
        Debug.Log(string.Join("\n", notes));
    }

    void Body(AdventurerFigure f, string name, float yaw, Vector3? at = null, string folder = null) => Shot(name, at ?? f.transform.position - Vector3.up, yaw, 0.84f, 1.95f, W, H, folder: folder);
    void Close(AdventurerFigure f, string name, float yaw, float height, float span, string folder = null) => Shot(name, f.transform.position - Vector3.up, yaw, height, span, 1200, 1200, folder: folder);
    void Far(AdventurerFigure f, string name) => Shot(name, f.transform.position - Vector3.up, -25, 0.84f, 1.95f, W, H, 13f);

    // yaw as in the Blender sheets: 0 from the front, negative shows her left side.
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
    public void WomanWearsRareCrimsonCrane()
    {
        foreach (var (slot, expected) in new[]
        {
            (GearSlot.Chest, "luchador_pecho_rara_s3"),
            (GearSlot.Hands, "luchador_vendas_rara"),
            (GearSlot.Legs, "luchador_piernas_rara_s3"),
            (GearSlot.Feet, "luchador_sandalias_rara"),
        })
            Assert.AreEqual(expected, HeavyArmour.CranePiece(GearItem.OfArmour(slot, Armour.Cloth, Rarity.Rare, 3), true, AdventurerClass.Brawler), $"Rare {slot}");
        Assert.AreEqual("luchador_pecho_grulla", HeavyArmour.CranePiece(GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Uncommon, 3), true, AdventurerClass.Brawler));
        Assert.IsTrue(HeavyArmour.IsCraneRare("luchador_pecho_rara_f"));
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureWomanRareCrane()
    {
        Directory.CreateDirectory(RareFolder);
        Game.Guild.DayTime = Guild.TimeAt(12);
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        var set = StageSet();

        var f = Model(45, Rarity.Rare, 0);
        yield return Run(f, 60);
        var worn = Worn(f);
        int k = HeavyArmour.CraneManVariantOf(SeedOf(0));
        foreach (var piece in new[] { $"luchador_pecho_rara_s{k}_f", "luchador_vendas_rara_f", $"luchador_piernas_rara_s{k}_f", $"luchador_piernas_tela_rara_s{k}_f", "luchador_sandalias_rara_f" })
            CollectionAssert.Contains(worn, piece);
        foreach (var smr in f.Armour.Renderers.Where(r => r && r.name.StartsWith("luchador_", StringComparison.Ordinal)))
            foreach (var m in smr.sharedMaterials)
                Assert.IsTrue(m != null && m.mainTexture != null, $"{smr.name}: material {(m == null ? "null" : m.name)} has its base map");

        Body(f, "rara_frente", 0, folder: RareFolder);
        Body(f, "rara_espalda", 180, folder: RareFolder);
        Body(f, "rara_34", -35, folder: RareFolder);
        Close(f, "rara_cerca", -20, 1.24f, 0.70f, folder: RareFolder);
        f.Sit();
        yield return Run(f, 120);
        var seat = f.Human.Bone("Hips").position;
        Shot("rara_sentada", new Vector3(seat.x, Stage.y - 0.35f, seat.z), -40, 0.84f, 1.95f, W, H, folder: RareFolder);
        Object.Destroy(f.transform.root.gameObject);
        yield return null;

        var bust = Model(100, Rarity.Rare, 0);
        yield return Run(bust, 45);
        Close(bust, "rara_busto100", -25, 1.24f, 0.70f, folder: RareFolder);
        Object.Destroy(bust.transform.root.gameObject);

        foreach (var o in set) Object.Destroy(o);
        Time.captureDeltaTime = 0;
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureWomanRareCraneSeeds()
    {
        Directory.CreateDirectory(RareFolder);
        Game.Guild.DayTime = Guild.TimeAt(12);
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        var set = StageSet();

        foreach (int seed in new[] { 0, 1, 2, 3, 4, 5, 6, 7 })
        {
            var a = new Adventurer("Ana", Rank.D) { Class = AdventurerClass.Brawler, Gender = Gender.Female };
            foreach (var slot in Slots) a.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Cloth, Rarity.Rare, seed);
            var go = new GameObject($"Rare_s{seed}");
            go.transform.position = Stage + Vector3.up;
            var f = AdventurerFigure.Create(go.transform, a);
            yield return Run(f, 30);
            Body(f, $"rara_seed_{seed}", -30, folder: RareFolder);
            Object.Destroy(go);
            yield return null;
        }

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
