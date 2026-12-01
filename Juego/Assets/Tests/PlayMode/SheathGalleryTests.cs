using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// For review by eye, docs/galeria/armas/enfundado_1.jpg and on (six figures a sheet: back, side, front): every weapon family put
// away on the Boss in the clothes the game gives him and her, on adventurers in the school uniform and in the plate kit, and on
// the largest bust, and six moments of drawing a sword and two daggers. Every family is measured on every body. Fails on a blank
// or magenta shot, on a weapon that is not where its state says, and on a sheathed weapon or fitting that stands off the surface
// it hangs on by more than SheathFit.MaxGap at its nearest point, or is sunk into the body or the armour.
public class SheathGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "enfundado"));
    static readonly string SheetFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "armas"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0); // high above the guild: nothing else in the frame
    static readonly Color Background = new Color(0.2f, 0.21f, 0.24f);
    const int TileW = 360, TileH = 760, PerSheet = 6, ClothFrames = 12, CloseW = 640, CloseH = 720;
    const int PostureFrames = 40;   // frames for a posture (aiming, walking) to settle before it is measured
    const float WalkSpeed = 1.4f;   // m/s
    readonly List<string> problems = new List<string>();

    static Weapon Find(WeaponFamily family, Func<Weapon, bool> ok)
    {
        for (int seed = 1; seed < 5000; seed++)
        {
            var w = WeaponGenerator.Generate(family, seed * 7919, null, Rarity.Rare);
            if (ok(w)) return w;
        }
        throw new InvalidOperationException($"no {family} found");
    }

    static bool One(Weapon w) => w.Hands == Handedness.OneHanded;

    static (string name, Weapon main, Weapon off)[] Loadouts() => new[]
    {
        ("espada_escudo", Find(WeaponFamily.Sword, w => w.Type == WeaponType.Sword), Find(WeaponFamily.Shield, w => w.Type == WeaponType.Shield)),
        ("katana", Find(WeaponFamily.Katana, w => true), null),
        ("estoque", Find(WeaponFamily.Rapier, w => true), null),
        ("dos_dagas", Find(WeaponFamily.Dagger, w => true), Find(WeaponFamily.Dagger, w => w.Curve > 0)),
        ("daga", Find(WeaponFamily.Dagger, w => true), null),
        ("hacha", Find(WeaponFamily.Axe, w => w.Type == WeaponType.Axe), null),
        ("maza", Find(WeaponFamily.Mace, One), null),
        ("varita_orbe", Find(WeaponFamily.Wand, w => true), Find(WeaponFamily.Orb, w => true)),
        ("grimorio_orbe", Find(WeaponFamily.Grimoire, w => true), Find(WeaponFamily.Orb, w => w.HeadShape == 1)),
        ("mandoble", Find(WeaponFamily.Sword, w => w.Type == WeaponType.Greatsword), null),
        ("lanza", Find(WeaponFamily.Spear, w => true), null),
        ("baston", Find(WeaponFamily.Staff, w => true), null),
        ("arco", Find(WeaponFamily.Bow, w => true), null),
        ("ballesta", Find(WeaponFamily.Crossbow, w => true), null),
        ("ballesta_repeticion", Find(WeaponFamily.RepeatingCrossbow, w => true), null),
        ("gran_hacha", Find(WeaponFamily.Axe, w => w.Type == WeaponType.GreatAxe), null),
        ("cetro", Find(WeaponFamily.HolySymbol, w => w.Type == WeaponType.Sceptre), null),
        ("totem", Find(WeaponFamily.DarkFocus, w => w.Type == WeaponType.Totem), null),
    };

    static CharacterLook Look(bool female, int chest) =>
        new CharacterLook { Name = "Prueba", Female = female, Values = new Dictionary<string, int> { { "chest", chest }, { "height", 50 } } };

    static readonly Color Skin = new Color(0.93f, 0.78f, 0.68f), Hair = new Color(0.25f, 0.17f, 0.12f), Eyes = new Color(0.3f, 0.45f, 0.7f);

    // An adventurer of the guild (school uniform, or a full plate set): weapons put away, as every NPC goes.
    static AdventurerFigure Npc(bool female, bool plate, Weapon main, Weapon off)
    {
        var a = new Adventurer(female ? "Ana" : "Bruno", Rank.D) { Class = plate ? AdventurerClass.Knight : AdventurerClass.Warrior, Gender = female ? Gender.Female : Gender.Male };
        if (plate) a.Plated();
        a.Equip(main, off);
        var go = new GameObject(a.Name);
        go.transform.position = Stage + Vector3.up;
        var figure = AdventurerFigure.Create(go.transform, a);
        return figure;
    }

    // The Boss as the guild shows him: the clothes a new game starts with (BossGear.Starter), on the creator's sliders.
    static AdventurerFigure Boss(bool female, int chest, Weapon main, Weapon off)
    {
        var go = new GameObject("Jefe");
        go.transform.position = Stage + Vector3.up;
        var figure = AdventurerFigure.CreateBoss(go.transform, Look(female, chest), Skin, Hair, Eyes, BossGear.Starter());
        figure.WearSheathed(main, off);
        return figure;
    }

    // A made character in the plate kit: the bust at its largest under the breastplate.
    static AdventurerFigure Plated(CharacterLook look, Weapon main, Weapon off)
    {
        var go = new GameObject("Hecha");
        go.transform.position = Stage + Vector3.up;
        var figure = AdventurerFigure.CreatePlayer(go.transform, Attire.Knight, look, Skin, Hair, Eyes);
        figure.WearSheathed(main, off);
        return figure;
    }

    static readonly (string name, bool female, Func<Weapon, Weapon, AdventurerFigure> make)[] Bodies =
    {
        ("jefa", true, (m, o) => Boss(true, 50, m, o)),
        ("jefe", false, (m, o) => Boss(false, 50, m, o)),
        ("aventurera", true, (m, o) => Npc(true, false, m, o)),
        ("aventurero", false, (m, o) => Npc(false, false, m, o)),
        ("jefa busto 100", true, (m, o) => Boss(true, 100, m, o)),
        ("hombre placas", false, (m, o) => Npc(false, true, m, o)),
        ("mujer placas", true, (m, o) => Npc(true, true, m, o)),
        ("busto 100 placas", true, (m, o) => Plated(Look(true, 100), m, o)),
    };

    [UnityTest, Timeout(1800000)]
    public IEnumerator CaptureSheathedWeaponsAndTheDraw()
    {
        problems.Clear();
        Time.timeScale = 0;
        Game.Guild.DayTime = Guild.TimeAt(12);
        yield return null;
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(SheetFolder);
        foreach (var old in Directory.GetFiles(SheetFolder, "enfundado*.jpg")) File.Delete(old);
        var set = StageSet();
        var loadouts = Loadouts();
        var figures = new List<Texture2D>();
        var worst = new Dictionary<string, (float gap, float end, float sink)>(); // per weapon, over every body

        // Every family on every body is measured; each is pictured on one woman and one man, the bodies taking turns.
        var women = Bodies.Where(b => b.female).ToArray();
        var men = Bodies.Where(b => !b.female).ToArray();
        for (int i = 0; i < loadouts.Length; i++)
        {
            var (name, main, off) = loadouts[i];
            foreach (var body in Bodies)
            {
                var figure = body.make(main, off);
                string what = $"{name} {body.name}";
                // Measured as it stands when equipped, before a frame goes by: simulated cloth and springs then move on
                // their own and do not know about the weapon (known limit).
                CheckRests(figure, what, worst);
                yield return null;
                figure.FaceNow(0);
                Assert.IsTrue(figure.Sheathed, "everyone goes about the guild with the weapon put away");
                CheckStowed(figure, what);
                if (body.name == women[i % women.Length].name || body.name == men[i % men.Length].name)
                {
                    bool left = Sheath.SpotOf(main) == SheathSpot.Hip;
                    // Skirts and capes are cloth: a few frames of time for them to hang before the pictures.
                    Time.timeScale = 1;
                    for (int frame = 0; frame < ClothFrames; frame++) yield return null;
                    Time.timeScale = 0;
                    figure.FaceNow(0);
                    yield return null;
                    var views = new List<Texture2D> { Back(what + " back"), Side(what + " side", left), Front(what + " front", left) };
                    var tile = Grid(views, 3);
                    File.WriteAllBytes(Path.Combine(Folder, $"{i + 1:00}_{name}_{body.name.Replace(' ', '_')}.jpg"), tile.EncodeToJPG(90));
                    figures.Add(tile);
                    foreach (var v in views) Object.Destroy(v);
                }
                Object.Destroy(figure.gameObject);
                yield return null;
            }
        }
        foreach (var pair in worst)
            Debug.Log($"[QA] rests {pair.Key}: nearest point up to {pair.Value.gap * 1000f:0.0} mm off, far end up to {pair.Value.end * 1000f:0} mm, deepest {pair.Value.sink * 1000f:0.0} mm");
        int sheets = 0;
        for (int i = 0; i < figures.Count; i += PerSheet)
        {
            var sheet = Grid(figures.Skip(i).Take(PerSheet).ToList(), 2);
            File.WriteAllBytes(Path.Combine(SheetFolder, $"enfundado_{++sheets}.jpg"), sheet.EncodeToJPG(88));
            Object.Destroy(sheet);
        }
        foreach (var t in figures) Object.Destroy(t);

        // Six moments of the draw: a sword from the left hip (seen from the front left), two daggers from the waist behind
        // with both hands at once (seen from behind).
        float[] moments = { 0.12f, 0.3f, 0.48f, 0.56f, 0.75f, 0.95f };
        var drawTiles = new List<Texture2D>();
        foreach (var (name, main, off, from) in new[] { ("espada", loadouts[0].main, (Weapon)null, new Vector3(-1.9f, 1.25f, 2.4f)), ("dagas", loadouts[3].main, loadouts[3].off, new Vector3(1.3f, 1.3f, -2.7f)) })
        {
            var figure = Boss(true, 50, main, off);
            var go = figure.gameObject;
            figure.ShowBossHands(main, off);
            figure.SetSheathed(true);
            figure.FaceNow(0);
            yield return null;
            foreach (float t in moments)
            {
                figure.SetSheathed(t < Sheath.SwapAt);
                figure.SheathGesture = t;
                figure.FaceNow(0);
                yield return null; // the old models are gone and the bones are set
                figure.FaceNow(0);
                bool inSheath = figure.SheathGrip(0, out var grip, out _) && HeldNear(figure, grip);
                if (inSheath != t < Sheath.SwapAt) problems.Add($"{name} t={t}: the weapon is {(inSheath ? "in the sheath" : "out of it")}");
                if (Mathf.Abs(t - 0.48f) < 0.01f)
                    for (int slot = 0; slot < (off == null ? 1 : 2); slot++)
                    {
                        figure.SheathGrip(slot, out var at, out _);
                        float miss = Vector3.Distance(figure.FistWorld(figure.SheathHand[slot]), at);
                        Debug.Log($"[QA] {name}: hand {slot} to grip at the swap {miss * 100f:0.0} cm");
                        if (miss > 0.12f) problems.Add($"{name}: hand {slot} is {miss * 100f:0} cm from the grip when the weapon changes place");
                    }
                drawTiles.Add(Shot($"{name} {t}", Stage + from, Stage + new Vector3(0, 1.0f, 0), 30, 480, 640));
            }
            Object.Destroy(go);
            yield return null;
        }
        var draw = Grid(drawTiles, 6);
        File.WriteAllBytes(Path.Combine(SheetFolder, $"enfundado_{++sheets}.jpg"), draw.EncodeToJPG(88));
        Object.Destroy(draw);
        foreach (var t in drawTiles) Object.Destroy(t);

        // Close up: the bow and the crossbow slung (from behind and from the side), and the bow in a fighter's hand (from his
        // side and from the front): string to the archer, prod up.
        var close = new List<Texture2D>();
        foreach (var slung in new[] { loadouts[12].main, loadouts[13].main })
        {
            var figure = Boss(false, 50, slung, null);
            yield return null;
            figure.FaceNow(0);
            close.Add(Shot("slung back", Stage + new Vector3(0.25f, 1.3f, -1.9f), Stage + new Vector3(0, 1.15f, 0), 30, CloseW, CloseH));
            close.Add(Shot("slung side", Stage + new Vector3(1.9f, 1.3f, -0.35f), Stage + new Vector3(0, 1.15f, -0.1f), 30, CloseW, CloseH));
            Object.Destroy(figure.gameObject);
            yield return null;
        }
        var archerRoot = new GameObject("Arquero");
        archerRoot.transform.position = Stage + Vector3.up;
        var archer = AdventurerFigure.CreateFighter(archerRoot.transform, Attire.Marksman, 7, loadouts[12].main, null);
        CheckRests(archer, "arquera en guardia", worst, AdventurerFigure.QuiverName); // her quiver: on the back as a weapon is (her bow is in the hand)
        // The quiver in every posture (carcaj_posturas.jpg: back and side): as she stands when equipped, aiming with the bow
        // fully drawn, and walking. It hangs from the chest: measured again in each, it must still lie on her back.
        var postures = new List<Texture2D>();
        Vector3 Behind(Vector3 at) => at + new Vector3(0.3f, 1.35f, -2.1f);
        Vector3 Beside(Vector3 at) => at + new Vector3(2.1f, 1.35f, -0.4f);
        void Picture(string what)
        {
            var feet = archerRoot.transform.position + Vector3.down;
            postures.Add(Shot($"quiver {what} back", Behind(feet), feet + new Vector3(0, 1.2f, 0), 30, CloseW, CloseH));
            postures.Add(Shot($"quiver {what} side", Beside(feet), feet + new Vector3(0, 1.2f, -0.1f), 30, CloseW, CloseH));
        }
        // Time runs a little: the bow arm takes its clip (the grip follows the hand).
        Time.timeScale = 1;
        for (int frame = 0; frame < ClothFrames; frame++) { archer.FaceNow(0); yield return null; }
        Time.timeScale = 0;
        archer.FaceNow(0);
        yield return null;
        CheckRests(archer, "arquera en reposo", worst, AdventurerFigure.QuiverName);
        Picture("rest");
        close.Add(Shot("quiver back", Stage + new Vector3(0.3f, 1.35f, -2.1f), Stage + new Vector3(0, 1.2f, 0), 30, CloseW, CloseH));
        close.Add(Shot("quiver side", Stage + new Vector3(2.1f, 1.35f, -0.4f), Stage + new Vector3(0, 1.2f, -0.1f), 30, CloseW, CloseH));
        close.Add(Shot("bow in hand side", Stage + new Vector3(2.3f, 1.2f, 0.3f), Stage + new Vector3(0, 1.0f, 0.1f), 30, CloseW, CloseH));
        close.Add(Shot("bow in hand front", Stage + new Vector3(1.0f, 1.3f, 2.2f), Stage + new Vector3(0.1f, 1.0f, 0), 30, CloseW, CloseH));

        // Aiming, the string at her jaw.
        var target = archerRoot.transform.position + Vector3.forward * 6f;
        Time.timeScale = 1;
        for (int frame = 0; frame < PostureFrames; frame++)
        {
            archer.DrawBow(target, 1f, true);
            archer.Tick(Time.deltaTime, target, false);
            archer.SnapBow();
            yield return null;
        }
        Time.timeScale = 0;
        yield return null;
        CheckRests(archer, "arquera en combate", worst, AdventurerFigure.QuiverName);
        Picture("combat");
        archer.DrawBow(null, 0f, false);

        // Walking forward at a villager's pace.
        Time.timeScale = 1;
        for (int frame = 0; frame < PostureFrames; frame++)
        {
            archerRoot.transform.position += Vector3.forward * WalkSpeed * Time.deltaTime;
            archer.Tick(Time.deltaTime, null, false);
            yield return null;
        }
        Time.timeScale = 0;
        yield return null;
        CheckRests(archer, "arquera caminando", worst, AdventurerFigure.QuiverName);
        Picture("walking");
        var postureSheet = Grid(postures, 6);
        File.WriteAllBytes(Path.Combine(SheetFolder, "carcaj_posturas.jpg"), postureSheet.EncodeToJPG(90));
        Object.Destroy(postureSheet);
        foreach (var t in postures) Object.Destroy(t);
        Object.Destroy(archerRoot);
        yield return null;
        var closeSheet = Grid(close, 3);
        File.WriteAllBytes(Path.Combine(SheetFolder, "enfundado_arco_primer_plano.jpg"), closeSheet.EncodeToJPG(90));
        Object.Destroy(closeSheet);
        foreach (var t in close) Object.Destroy(t);
        foreach (var o in set) Object.Destroy(o);
        Time.timeScale = 1;
        File.WriteAllLines(Path.Combine(Folder, "informe.txt"), worst.Select(pair => $"{pair.Key}: nearest {pair.Value.gap * 1000f:0.0} mm, far end {pair.Value.end * 1000f:0} mm, deepest {pair.Value.sink * 1000f:0.0} mm").Concat(problems.Select(p => "PROBLEM " + p)));
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // For review by eye, docs/galeria/personajes/jubon_armar_unity.jpg: a woman in the plate kit with bust 70 and 100, from the
    // front, the side and behind, the torso enlarged. Under the open plates the arming bodice shows, not the bra or bare skin.
    // Third row: bust 100 with the school uniform's top under the plates, which then takes the bodice's place.
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureTheArmingBodice()
    {
        problems.Clear();
        Time.timeScale = 0;
        Game.Guild.DayTime = Guild.TimeAt(12);
        yield return null;
        var set = StageSet();
        var tiles = new List<Texture2D>();
        foreach (var (chest, uniform) in new[] { (70, false), (100, false), (100, true) })
        {
            HeavyArmour.CivilPieces = uniform ? new[] { GarmentStyles.Piece(GearSlot.Chest, GarmentStyles.UniformTop, true) } : null;
            HeavyArmour.OldWomanPlates = true; // the arming bodice goes only with the old plates: the knight's close over any bust
            var figure = Plated(Look(true, chest), null, null);
            HeavyArmour.CivilPieces = null;
            HeavyArmour.OldWomanPlates = false;
            Time.timeScale = 1;
            for (int frame = 0; frame < ClothFrames; frame++) yield return null;
            Time.timeScale = 0;
            figure.FaceNow(0);
            yield return null;
            bool bodice = figure.GetComponentsInChildren<Renderer>().Any(r => r.enabled && (r.name.Contains("jubon_armar") || (r.transform.parent && r.transform.parent.name.Contains("jubon_armar"))));
            if (uniform) { if (bodice) problems.Add($"bust {chest}: the arming bodice is worn over or under the uniform"); }
            else if (!bodice) problems.Add($"bust {chest}: no arming bodice under the plates ({string.Join(", ", figure.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r => r.name).Distinct())})");
            var aim = Stage + new Vector3(0, 1.28f, 0);
            foreach (var (what, from) in new[] { ("front", new Vector3(0.15f, 1.35f, 1.7f)), ("side", new Vector3(1.7f, 1.35f, 0.15f)), ("back", new Vector3(-0.15f, 1.35f, -1.7f)) })
                tiles.Add(Shot($"bodice {chest} {(uniform ? "uniform " : "")}{what}", Stage + from, aim, 30, BodiceW, BodiceH));
            Object.Destroy(figure.gameObject);
            yield return null;
        }
        var sheet = Grid(tiles, 3);
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "personajes"));
        File.WriteAllBytes(Path.Combine(folder, "jubon_armar_unity.jpg"), sheet.EncodeToJPG(92));
        Object.Destroy(sheet);
        foreach (var t in tiles) Object.Destroy(t);
        foreach (var o in set) Object.Destroy(o);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    const int BodiceW = 800, BodiceH = 900;

    // Each sheathed weapon, with its fitting, against the surface it hangs on as it stands (skin, cloth, plate; and for the
    // off hand's, the main hand's weapon under it): the nearest point within SheathFit.MaxGap, nothing deeper than MaxSink.
    void CheckRests(AdventurerFigure figure, string what, Dictionary<string, (float gap, float end, float sink)> worst, string only = null)
    {
        var mounts = figure.GetComponentsInChildren<Transform>().Where(t => t.name == "Enfundada" || t.name == AdventurerFigure.QuiverName).ToList();
        var clouds = mounts.Select(m => SheathFit.SampleMeshes(m)).ToList();
        for (int i = 0; i < mounts.Count; i++)
        {
            var mount = mounts[i];
            if (clouds[i].Count == 0) continue;
            var around = new Bounds(mount.TransformPoint(clouds[i][0]), Vector3.zero);
            foreach (var p in clouds[i]) around.Encapsulate(mount.TransformPoint(p));
            around.Expand(0.5f);
            var surface = SheathFit.Surface(figure, around);
            for (int j = 0; j < i; j++) surface.AddRange(clouds[j].Select(p => mounts[j].TransformPoint(p)));
            var toMount = mount.worldToLocalMatrix;
            for (int k = 0; k < surface.Count; k++) surface[k] = toMount.MultiplyPoint3x4(surface[k]);
            if (only != null && mount.name != only) continue;
            // The body lies on the side of the piece the hips are on.
            float side = Mathf.Sign(toMount.MultiplyPoint3x4(figure.transform.position + Vector3.down * 0.1f).z - clouds[i].Average(p => p.z));
            string weapon = mount.name == AdventurerFigure.QuiverName ? mount.name : mount.Cast<Transform>().First(c => c.name != "Funda").name;
            if (!SheathFit.Gaps(surface, clouds[i], side, out float min, out float top, out _, out float bottom, out _))
            {
                problems.Add($"{what}: {weapon} hangs clear of the body altogether");
                continue;
            }
            float end = Mathf.Max(top > 1f ? 0f : top, bottom > 1f ? 0f : bottom);
            Debug.Log($"[QA] rests {what}: {weapon} nearest {min * 1000f:0.0} mm, ends {top * 1000f:0} / {bottom * 1000f:0} mm");
            string key = what.Substring(0, what.IndexOf(' ')) + " " + weapon;
            worst.TryGetValue(key, out var w);
            worst[key] = (Mathf.Max(w.gap, min), Mathf.Max(w.end, end), Mathf.Max(w.sink, -min));
            if (min > SheathFit.MaxGap) problems.Add($"{what}: {weapon} floats {min * 1000f:0} mm off the surface");
            if (min < -SheathFit.MaxSink) problems.Add($"{what}: {weapon} is {-min * 1000f:0} mm into the surface");
        }
    }

    // A weapon model of the figure lies at the point (its sheath's grip).
    static bool HeldNear(AdventurerFigure figure, Vector3 point)
    {
        foreach (var r in figure.GetComponentsInChildren<MeshRenderer>())
            if (r.enabled && r.transform.parent && r.transform.parent.parent && r.transform.parent.parent.name == "Enfundada" && r.transform.parent.name != "Funda"
                && r.bounds.SqrDistance(point) < 0.03f * 0.03f) return true;
        return false;
    }

    // Put away means on the body: no weapon hangs from a hand.
    void CheckStowed(AdventurerFigure figure, string what)
    {
        var stowed = new HashSet<Transform>();
        foreach (var r in figure.GetComponentsInChildren<MeshRenderer>())
        {
            var root = r.transform.parent;
            if (root && root.parent && root.parent.name == "Enfundada" && root.name != "Funda") stowed.Add(root);
        }
        int want = new[] { figure.HeldMain, figure.HeldOff }.Count(w => w != null && Sheath.SpotOf(w) != SheathSpot.Worn);
        if (stowed.Count != want) problems.Add($"{what}: {stowed.Count} weapons on the body, {want} equipped");
    }

    static readonly Vector3 Aim = new Vector3(0, 0.98f, 0);
    Texture2D Back(string name) => Shot(name, Stage + new Vector3(0.45f, 1.2f, -4.3f), Stage + Aim, 30, TileW, TileH);
    Texture2D Side(string name, bool left) => Shot(name, Stage + new Vector3(left ? -4.3f : 4.3f, 1.15f, -0.5f), Stage + Aim, 30, TileW, TileH);
    Texture2D Front(string name, bool left) => Shot(name, Stage + new Vector3(left ? -2.2f : 2.2f, 1.2f, 3.7f), Stage + Aim, 30, TileW, TileH);

    static List<Object> StageSet()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * 0.01f;
        floor.transform.localScale = new Vector3(14, 0.02f, 8);
        floor.GetComponent<Renderer>().material.color = new Color(0.42f, 0.4f, 0.38f);
        var fill = new GameObject("QA fill light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.7f;
        fill.transform.rotation = Quaternion.Euler(25, 20, 0); // from behind the camera of the back views
        var key = new GameObject("QA key light").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 0.8f;
        key.transform.rotation = Quaternion.Euler(40, 150, 0);
        return new List<Object> { floor, fill.gameObject, key.gameObject };
    }

    static Texture2D Grid(List<Texture2D> tiles, int columns)
    {
        int w = tiles[0].width, h = tiles[0].height, rows = (tiles.Count + columns - 1) / columns;
        var sheet = new Texture2D(w * columns, h * rows, TextureFormat.RGBA32, false);
        sheet.SetPixels32(Enumerable.Repeat((Color32)Background, sheet.width * sheet.height).ToArray());
        for (int i = 0; i < tiles.Count; i++) sheet.SetPixels(i % columns * w, (rows - 1 - i / columns) * h, w, h, tiles[i].GetPixels());
        sheet.Apply();
        return sheet;
    }

    void Save(Texture2D image, string name, bool keep = false)
    {
        File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), image.EncodeToJPG(90));
        if (!keep) Object.Destroy(image);
    }

    Texture2D Shot(string name, Vector3 from, Vector3 lookAt, float fov, int width, int height)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = 600;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        var pixels = image.GetPixels32();
        if (pixels.All(p => p.Equals(pixels[0]))) problems.Add($"{name}: blank image");
        int magenta = pixels.Count(p => p.r > 230 && p.g < 30 && p.b > 230);
        if (magenta > pixels.Length / 200) problems.Add($"{name}: {magenta} magenta pixels (missing shader?)");
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }
}
