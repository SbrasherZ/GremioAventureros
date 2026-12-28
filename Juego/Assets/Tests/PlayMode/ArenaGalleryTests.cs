using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

// For review by eye, in Logs/screenshots/combat: the training yard, a contact sheet per species with its modifier variants,
// the boss winding up its red blow, the arms in first person with every loadout (mid-swing, charging, guarding) and waves in
// progress. Fails on blank or magenta images and on enemies that sink into the floor.
public class ArenaGalleryTests : ArenaFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "combat"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0);
    static readonly Color Background = new Color(0.2f, 0.21f, 0.24f);
    readonly List<string> problems = new List<string>();

    static EnemySpec S(Species s, Element e = Element.None, EnemyTrait t = EnemyTrait.None, GoblinWeapon w = GoblinWeapon.None, int seed = 1, bool small = false) =>
        new EnemySpec { Species = s, Element = e, Trait = t, Weapon = w, Seed = seed, Small = small };

    // The variants of each sheet, left to right (the same order is listed in docs/galeria/combate/indice.txt).
    public static readonly EnemySpec[] Slimes =
    {
        S(Species.Slime), S(Species.Slime, Element.Fire), S(Species.Slime, Element.Ice), S(Species.Slime, Element.Lightning), S(Species.Slime, Element.Nature),
        S(Species.Slime, t: EnemyTrait.Agile), S(Species.Slime, t: EnemyTrait.Armoured), S(Species.Slime, t: EnemyTrait.Brutish),
        S(Species.Slime, Element.Ice, EnemyTrait.Armoured), S(Species.Slime, Element.Fire, small: true),
    };
    public static readonly EnemySpec[] Goblins =
    {
        S(Species.Goblin, w: GoblinWeapon.Club), S(Species.Goblin, w: GoblinWeapon.Spear, seed: 2), S(Species.Goblin, w: GoblinWeapon.Daggers, seed: 3), S(Species.Goblin, w: GoblinWeapon.Bow, seed: 4),
        S(Species.Goblin, Element.Fire, EnemyTrait.Agile, GoblinWeapon.Spear, 5), S(Species.Goblin, Element.Ice, EnemyTrait.Armoured, GoblinWeapon.Club, 6),
        S(Species.Goblin, Element.Lightning, EnemyTrait.Cowardly, GoblinWeapon.Daggers, 7), S(Species.Goblin, Element.Nature, EnemyTrait.Brutish, GoblinWeapon.Club, 8),
        S(Species.Goblin, t: EnemyTrait.Armoured, w: GoblinWeapon.Spear, seed: 9), S(Species.Goblin, Element.Fire, EnemyTrait.Agile, GoblinWeapon.Bow, 10),
    };
    public static readonly EnemySpec[] Wolves =
    {
        S(Species.Wolf, seed: 1), S(Species.Wolf, seed: 2), S(Species.Wolf, seed: 4), S(Species.Wolf, Element.Fire), S(Species.Wolf, Element.Ice),
        S(Species.Wolf, Element.Lightning), S(Species.Wolf, Element.Nature), S(Species.Wolf, t: EnemyTrait.Agile), S(Species.Wolf, t: EnemyTrait.Brutish), S(Species.Wolf, t: EnemyTrait.Cowardly),
    };

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureEnemySheets()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        Time.timeScale = 0;
        yield return null;
        var set = StageSet();
        Sheet("1_slimes", Slimes, 300, 300, 18);
        Sheet("2_goblins", Goblins, 300, 420, 22);
        Sheet("3_lobos", Wolves, 340, 300, 60);
        foreach (var o in set) Object.Destroy(o);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    void Sheet(string name, EnemySpec[] specs, int tileW, int tileH, float yaw)
    {
        var bodies = new List<GameObject>();
        float height = 0, width = 0;
        foreach (var spec in specs)
        {
            var go = new GameObject("Muestra");
            go.transform.position = Stage;
            var body = EnemyBody.Create(go.transform, spec);
            body.Pose(null, EnemyState.Engage, 0, 0, Stage + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 5); // turned three-quarters to the camera
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(1.5f, true, true);
            var b = BoundsOf(go);
            height = Mathf.Max(height, b.max.y - Stage.y);
            width = Mathf.Max(width, Mathf.Max(b.size.x, b.size.z));
            go.SetActive(false);
            bodies.Add(go);
        }
        const float Fov = 26;
        float span = Mathf.Max(height * 1.15f, width * tileH / (float)tileW) * 0.85f;
        float distance = span / 2 / Mathf.Tan(Fov / 2 * Mathf.Deg2Rad) + width * 0.3f;
        var sheet = new Texture2D(tileW * specs.Length, tileH, TextureFormat.RGBA32, false);
        var look = Quaternion.Euler(10, 180, 0) * Vector3.forward; // from the front, a little above
        for (int i = 0; i < specs.Length; i++)
        {
            bodies[i].SetActive(true);
            var centre = Stage + Vector3.up * height * 0.42f;
            var image = Render($"{name}_{i}", centre - look * distance, centre, Fov, tileW, tileH, Background);
            sheet.SetPixels(i * tileW, 0, tileW, tileH, image.GetPixels());
            Object.Destroy(image);
            foreach (var r in bodies[i].GetComponentsInChildren<MeshRenderer>())
                if (r.bounds.min.y < Stage.y - 0.04f && !r.name.StartsWith("Marca")) problems.Add($"{name} {i} ({DisplayText.EnemyName(specs[i])}): {r.name} sinks {Stage.y - r.bounds.min.y:0.00} m");
            Debug.Log($"[QA] {name} {i}: {DisplayText.EnemyName(specs[i])} {specs[i].Weapon} · {bodies[i].GetComponentsInChildren<Renderer>().Length} renderers");
            bodies[i].SetActive(false);
            Object.Destroy(bodies[i]);
        }
        sheet.Apply();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), sheet.EncodeToPNG());
        Object.Destroy(sheet);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureYardBossAndWaves()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        yield return Wait(0.5f);
        Shot("4_patio_desde_la_entrada", Player.View.transform.position + Vector3.up * 0.3f, new Vector3(0, 1.2f, 6), 70);
        Shot("5_patio_desde_arriba", new Vector3(-11, 9, -11), new Vector3(1.5f, 0, 1.5f), 60);

        // The boss winding up its red, unblockable quake: the glow and the red marker.
        var boss = SpawnInFront(EnemyGenerator.Chief(3), 4.2f);
        boss.Passive = true;
        yield return Ready(boss);
        var help = SpawnInFront(Goblin(GoblinWeapon.Spear, el: Element.None), 5.5f);
        help.transform.position += Player.transform.right * 2.2f;
        yield return Wait(0.8f);
        Shot("6_jefe_en_guardia", Player.View.transform.position, boss.Center + Vector3.up * 0.2f, 60);
        boss.ForceAttack(1);
        // Its two slams wound up from its right, then its left: the side must read from the posture alone.
        foreach (var (step, file) in new[] { (0, "6b_jefe_pesado_desde_su_derecha"), (1, "6c_jefe_pesado_desde_su_izquierda") })
        {
            yield return WaitUntil(() => boss.Step == step && boss.State == EnemyState.Windup && boss.TimeToStrike < 0.2f, 8, $"slam {step}'s wind-up");
            Time.timeScale = 0;
            yield return null;
            Shot(file, Player.View.transform.position, boss.Center + Vector3.up * 0.4f, 70);
            Time.timeScale = 1;
        }
        yield return WaitUntil(() => boss.Step == 2 && boss.State == EnemyState.Windup && boss.TimeToStrike < 0.6f, 8, "the red quake's wind-up");
        Time.timeScale = 0;
        yield return null;
        var side = boss.transform.position + boss.transform.right * 4.5f + Vector3.up * 2.4f - boss.Facing * 1.5f;
        Shot("7_jefe_golpe_rojo", side, boss.Center, 55);
        Shot("8_jefe_golpe_rojo_primera_persona", Player.View.transform.position, boss.Center + Vector3.up * 0.4f, 70);
        Time.timeScale = 1;

        // Waves in progress, the player untouchable so the shot is not of a corpse.
        foreach (var (kind, seed, file) in new[] { (WaveKind.GoblinPack, 5, "9_oleada_goblins"), (WaveKind.Mixed, 77, "10_oleada_mixta") })
        {
            Arena.StartWave(kind, seed);
            Player.GodMode = true;
            yield return Wait(4.5f);
            Time.timeScale = 0;
            yield return null;
            var near = Arena.Enemies.Where(e => e && e.Alive).OrderBy(e => (e.transform.position - Player.transform.position).sqrMagnitude).First();
            Player.LookAt(near.Center);
            Shot(file + "_primera_persona", Player.View.transform.position, Player.View.transform.position + Player.View.transform.forward, 70);
            Shot(file + "_desde_arriba", Player.transform.position + new Vector3(-6, 7, -6), Player.transform.position + Player.Forward * 2, 55);
            Time.timeScale = 1;
        }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // The arms with every loadout, a goblin standing in front: mid-swing, charging a heavy, guarding, and another version mid-swing.
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureFirstPersonLoadouts()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club, EnemyTrait.Armoured), 2.6f);
        yield return Ready(goblin);
        // The Boss's own arms hold every weapon (FirstPersonBody): the sheets show them, and how far each arm is from the grip.
        Player.AttachBody(new CharacterLook { Name = "Prueba", Female = true, Values = new Dictionary<string, int> { { "height", 50 } } }, null);
        yield return Wait(0.3f);
        Time.timeScale = 0;
        yield return null;
        const int W = 640, H = 400;
        Player.enabled = false; // its Update would end the frozen poses during the frame each picture waits
        for (int l = 0; l < ArenaBootstrap.LoadoutNames.Length; l++)
        {
            var tiles = new List<Texture2D>();
            // what, action, progress, combo step, charge, block, loadout variant
            var poses = new (string what, ArenaPlayer.Action action, float progress, int step, int charge, bool block, int variant)[]
            {
                ("swing", ArenaPlayer.Action.Swing, CombatTuning.LightHitAt, 0, 0, false, 0),
                ("swing 2", ArenaPlayer.Action.Swing, CombatTuning.LightHitAt, 1, 0, false, 0), // the dual wield's off hand, the backhand otherwise
                ("charge", ArenaPlayer.Action.Charge, 0, 0, CombatTuning.ChargeLevels, false, 0),
                ("block", ArenaPlayer.Action.Idle, 0, 0, 0, true, 0),
                ("rest v3", ArenaPlayer.Action.Idle, 0, 0, 0, false, 2),
                ("swing v3", ArenaPlayer.Action.Swing, CombatTuning.LightHitAt + 0.03f, 2, 0, false, 2),
            };
            int variant = -1;
            foreach (var p in poses)
            {
                if (p.variant != variant)
                {
                    Arena.SelectLoadout(l, variant = p.variant);
                    Player.LookAt(goblin.Center + Vector3.up * 0.3f);
                }
                bool swing = p.action == ArenaPlayer.Action.Swing;
                Player.PoseForShot(p.action, swing && Player.Loadout.IsRanged ? 0.3f : p.progress, p.step, p.charge, p.block);
                Player.Body.Refresh();
                yield return null; // a skinned mesh is skinned once a frame: the picture waits for this pose's
                Debug.Log($"[QA] arms {ArenaBootstrap.LoadoutNames[l]} {p.what}: short of the grip R {Player.Body.ReachMiss(0):0.000} L {Player.Body.ReachMiss(1):0.000} m, fists turned {Player.Body.GripRoll(0):0} {Player.Body.GripRoll(1):0} deg");
                var cam = Player.View.transform;
                tiles.Add(Render($"loadout {l} {p.what}", cam.position, cam.position + cam.forward, Player.View.fieldOfView, W, H, null, Player.View.nearClipPlane));
            }
            var sheet = new Texture2D(W * 3, H * 2, TextureFormat.RGBA32, false);
            for (int i = 0; i < tiles.Count; i++)
            {
                sheet.SetPixels(i % 3 * W, (1 - i / 3) * H, W, H, tiles[i].GetPixels());
                Object.Destroy(tiles[i]);
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Folder, $"11_armas_{l + 1}_{ArenaBootstrap.LoadoutNames[l].Replace(' ', '_')}.jpg"), sheet.EncodeToJPG(88));
            Object.Destroy(sheet);
            Player.PoseForShot(ArenaPlayer.Action.Idle, 0, 0, 0, false);
        }
        Player.enabled = true;
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // The caster's arms through each spell gesture (wound up, the spell, following through) with every magic loadout.
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureCasterGestures()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club, EnemyTrait.Armoured), 2.6f);
        yield return Ready(goblin);
        yield return Wait(0.3f);
        Time.timeScale = 0;
        yield return null;
        const int W = 480, H = 300;
        var recipes = new[] { SkillCatalog.Sorcerer[0], SkillCatalog.Sorcerer[3], SkillCatalog.Sorcerer[4], SkillCatalog.Sorcerer[1], SkillCatalog.Healer[0] };
        for (int l = 0; l < ArenaBootstrap.LoadoutNames.Length; l++)
        {
            Arena.SelectLoadout(l, 0);
            if (!Player.Loadout.IsMagic) continue;
            Player.LookAt(goblin.Center + Vector3.up * 0.3f);
            var sheet = new Texture2D(W * 3, H * recipes.Length, TextureFormat.RGBA32, false);
            for (int row = 0; row < recipes.Length; row++)
            {
                float hit = Player.PoseForCast(recipes[row], 0);
                float[] times = { hit - 0.15f, hit, hit + 0.15f };
                for (int col = 0; col < 3; col++)
                {
                    Player.PoseForCast(recipes[row], times[col]);
                    var cam = Player.View.transform;
                    var tile = Render($"gesture {l} {row} {col}", cam.position, cam.position + cam.forward, Player.View.fieldOfView, W, H, null, Player.View.nearClipPlane);
                    sheet.SetPixels(col * W, (recipes.Length - 1 - row) * H, W, H, tile.GetPixels());
                    Object.Destroy(tile);
                }
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Folder, $"12_gestos_{l + 1}_{ArenaBootstrap.LoadoutNames[l].Replace(' ', '_')}.jpg"), sheet.EncodeToJPG(88));
            Object.Destroy(sheet);
            Player.PoseForShot(ArenaPlayer.Action.Idle, 0, 0, 0, false);
        }
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // ---------- Helpers ----------

    // Trailer clip: a mixed wave fought in first person, the player swinging at the nearest enemy, then seen from above.
    // Frames in Logs/trailer/4_pelea/f0001.png..., encoded by herramientas/blender/trailer_montaje.py.
    [UnityTest, Timeout(900000)]
    public IEnumerator RecordTrailerFight()
    {
        const int Fps = 30, FirstPersonFrames = 150, AboveFrames = 90, SwingEvery = 14;
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "trailer", "4_pelea"));
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        problems.Clear();
        Arena.StartWave(WaveKind.Mixed, 77);
        Player.GodMode = true;
        yield return Wait(2.5f);
        Time.captureFramerate = Fps;
        Vector3 aim = Player.View.transform.position + Player.View.transform.forward * 5f;
        for (int i = 0; i < FirstPersonFrames + AboveFrames; i++)
        {
            var near = Arena.Enemies.Where(e => e && e.Alive).OrderBy(e => (e.transform.position - Player.transform.position).sqrMagnitude).FirstOrDefault();
            if (near) aim = Vector3.Lerp(aim, near.Center, 0.15f);
            Player.LookAt(aim);
            if (near && (near.Center - Player.transform.position).magnitude > 2.2f) KeyDown(Key.W); else KeyUp(Key.W);
            LeftButton(i % SwingEvery == 0);
            yield return null;
            string name = $"f{i + 1:0000}";
            var view = Player.View.transform;
            float t = Mathf.SmoothStep(0f, 1f, (i - FirstPersonFrames) / (AboveFrames - 1f));
            bool first = i < FirstPersonFrames;
            var orbit = Quaternion.Euler(0f, Mathf.Lerp(-40f, 20f, t), 0f) * new Vector3(-6f, 5f, -6f);
            bool own = first;
            Player.Rig.gameObject.SetActive(own);
            var image = first ? Render(name, view.position, view.position + view.forward, 70, 1920, 1080, null)
                : Render(name, Player.transform.position + orbit, Player.transform.position + Player.Forward * 1.5f, 55, 1920, 1080, null);
            Player.Rig.gameObject.SetActive(true);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
        KeyUp(Key.W);
        LeftButton(false);
        Time.captureFramerate = 0;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // Trailer clip: a guild party of four, skills on, against a goblin band, the camera circling the fight. The player stands
    // out of it in a corner. Frames in Logs/trailer/8_arena_grupo, encoded by herramientas/blender/trailer_montaje.py.
    [UnityTest, Timeout(900000)]
    public IEnumerator RecordTrailerArenaParty()
    {
        const int Fps = 30, Frames = 300, PartyLevel = 15;
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "trailer", "8_arena_grupo"));
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        problems.Clear();
        Player.GodMode = true;
        GameSettings.FigureDetailForTest = true; // the full figures a player sees, not the test runner's cheap ones
        AdventurerClass[] classes = { AdventurerClass.Warrior, AdventurerClass.Sorcerer, AdventurerClass.Marksman, AdventurerClass.Healer };
        string[] names = { "Sakura", "Haruto", "Freya", "Rosalia" };
        Arena.SpawnParty(classes.Select((c, i) => new Duelist
        {
            Class = c, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(c, PartyLevel), Skilled = true,
            Who = new Adventurer(names[i], Rank.D) { Class = c, Level = PartyLevel, Gender = NameGen.StartingGender(names[i]) ?? NameGen.GuessGender(names[i]) },
        }).ToArray(), names);
        Arena.StartWave(WaveKind.GoblinPack, 5);
        Player.Teleport(new Vector3(-10f, 0, -10f));
        Player.Rig.gameObject.SetActive(false);
        yield return Wait(2f);
        Time.captureFramerate = Fps;
        Vector3 centre = Vector3.zero;
        for (int i = 0; i < Frames; i++)
        {
            yield return null;
            var fighters = Arena.Enemies.Where(e => e && e.Alive && Vector3.Distance(e.transform.position, Player.transform.position) > 3f).ToList();
            if (fighters.Count > 0)
                centre = Vector3.Lerp(centre, fighters.Aggregate(Vector3.zero, (s, e) => s + e.transform.position) / fighters.Count, i == 0 ? 1f : 0.05f);
            float yaw = Mathf.Lerp(-30f, 70f, i / (Frames - 1f));
            var from = centre + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 3.2f, -8f);
            var image = Render($"f{i + 1:0000}", from, centre + Vector3.up * 0.9f, 50, 1920, 1080, null);
            File.WriteAllBytes(Path.Combine(folder, $"f{i + 1:0000}.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
        Time.captureFramerate = 0;
        GameSettings.FigureDetailForTest = false;
        Player.Rig.gameObject.SetActive(true);
        Debug.Log($"[QA] trailer party: skills used {string.Join(", ", Arena.Party.Where(p => p).Select(p => $"{p.Name} {p.SkillsUsed}"))}");
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // The goblin model (HumanBody.Creature) for review by eye: its fists on each weapon, close (Logs/screenshots/combat/
    // 11_goblin_manos.png); and (RecordGoblinFight) a band of them fighting an adventurer, walking in and striking, as frames
    // for a video (Logs/screenshots/combat/goblin_pelea/f0001.png..., encoded by herramientas/blender/animacion_encode.py).
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureGoblinHands()
    {
        const int Fps = 30, HandTile = 360;
        Directory.CreateDirectory(Folder);
        GameSettings.FigureDetailForTest = true;
        var set = StageSet();
        var knight = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(AdventurerClass.Knight), Seed = 3, Duelist = new Duelist { Class = AdventurerClass.Knight } };
        var specs = new[] { Goblins[0], Goblins[1], Goblins[2], Goblins[3], EnemyGenerator.Chief(3), knight };
        var hands = new Texture2D(HandTile * specs.Length, HandTile * 3, TextureFormat.RGBA32, false);
        for (int i = 0; i < specs.Length; i++)
        {
            var go = new GameObject("Muestra");
            go.transform.position = Stage;
            var body = (GoblinBody)EnemyBody.Create(go.transform, specs[i]);
            var face = Stage + Vector3.forward * 5;
            for (int k = 0; k < 10; k++) { body.Pose(null, EnemyState.Engage, 0, 1f / Fps, face); yield return null; }
            // Rows: the right fist from the front and outside, the right fist in profile, the left from the front and outside.
            for (int row = 0; row < 3; row++)
            {
                int h = row == 2 ? 1 : 0;
                var fist = body.Figure.Hand(h).position;
                var outside = (h == 0 ? 1 : -1) * Vector3.right;
                // Row 1 in profile from the goblin's right: its front is to the right of the picture.
                var from = fist + (row == 1 ? Vector3.right * 1.1f + Vector3.up * 0.1f : Vector3.forward * 0.75f + outside * 0.55f + Vector3.up * 0.15f);
                var image = Render($"mano_{i}_{row}", from, fist, 34, HandTile, HandTile, Background);
                hands.SetPixels(i * HandTile, (2 - row) * HandTile, HandTile, HandTile, image.GetPixels());
                Object.Destroy(image);
            }
            Object.Destroy(go);
        }
        hands.Apply();
        File.WriteAllBytes(Path.Combine(Folder, "11_goblin_manos.png"), hands.EncodeToPNG());
        Object.Destroy(hands);
        foreach (var o in set) Object.Destroy(o);
        GameSettings.FigureDetailForTest = false;
    }

    // The knight's block, from the front, three-quarters and above: the shield must stand square before the body (the author,
    // 2026-12-08: it sat out to the side) and the weapon wait at the side, clear of the shield hand.
    [UnityTest]
    public IEnumerator CaptureKnightBlock()
    {
        const int Fps = 30, Tile = 480;
        Directory.CreateDirectory(Folder);
        GameSettings.FigureDetailForTest = true;
        var set = StageSet();
        var knight = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(AdventurerClass.Knight), Seed = 3, Duelist = new Duelist { Class = AdventurerClass.Knight } };
        var go = new GameObject("Muestra");
        go.transform.position = Stage;
        var body = (GoblinBody)EnemyBody.Create(go.transform, knight);
        var face = Stage + Vector3.forward * 5;
        for (int k = 0; k < 30; k++) { body.Pose(null, EnemyState.Block, 0.5f, 1f / Fps, face); yield return null; }
        var look = Stage + Vector3.up * 1.1f;
        var views = new[] { new Vector3(0, 1.3f, 3f), new Vector3(-2.2f, 1.4f, 2.2f), new Vector3(0, 3.4f, 0.6f) };
        var sheet = new Texture2D(Tile * views.Length, Tile, TextureFormat.RGBA32, false);
        bool done = false;
        var shot = new GameObject("QA late shot").AddComponent<LateShot>(); // after the figure puts shield and weapon on the bones
        shot.Act = () =>
        {
            if (done) return;
            for (int v = 0; v < views.Length; v++)
            {
                var image = Render($"bloqueo_{v}", Stage + views[v], look, 36, Tile, Tile, Background);
                sheet.SetPixels(v * Tile, 0, Tile, Tile, image.GetPixels());
                Object.Destroy(image);
            }
            done = true;
        };
        while (!done) { body.Pose(null, EnemyState.Block, 0.5f, 1f / Fps, face); yield return null; }
        Object.Destroy(shot.gameObject);
        sheet.Apply();
        File.WriteAllBytes(Path.Combine(Folder, "14_caballero_bloqueo.png"), sheet.EncodeToPNG());
        Object.Destroy(sheet);
        Object.Destroy(go);
        foreach (var o in set) Object.Destroy(o);
        GameSettings.FigureDetailForTest = false;
    }

    // Every combo of every fighter kind, goblins by weapon and the duelists the party brings, filmed through (a tile every few
    // frames, from its right and a little ahead, after LateUpdate); then each one's guards. A sheet per fighter, for review of
    // hands, grips and odd motion; and, every frame, what the hands hold measured against the body (Clipping): a tile with a
    // red frame has the weapon or shield inside the head, trunk or a thigh, and choques.txt lists every pass that lasts
    // MinRun frames or more (shorter ones go unseen: the author, 2026-12-09).
    // GALLERY_FIGHTERS (names, comma separated) films only those, to check a fix without the whole hour.
    [UnityTest, Timeout(3600000)]
    public IEnumerator CaptureEveryBlow()
    {
        const int Fps = 30, Every = 4, Cols = 12, Tile = 240, MinRun = 3, ClipVerts = 2;
        var Side = new Vector3(1.2f, 0.2f, 0.75f); // from its right and a little ahead, in heights
        // GALLERY_FRONT=1: from ahead of it instead (a fighter facing its foe shows the camera its back from the side view).
        if (System.Environment.GetEnvironmentVariable("GALLERY_FRONT") == "1") Side = new Vector3(-0.9f, 0.2f, -1.2f);
        string folder = Path.Combine(Folder, "golpes");
        var only = System.Environment.GetEnvironmentVariable("GALLERY_FIGHTERS");
        // GALLERY_SKIP: frames of each combo left out before its row starts (a long combo's end is past the row's 12 tiles).
        int.TryParse(System.Environment.GetEnvironmentVariable("GALLERY_SKIP"), out int skip);
        if (string.IsNullOrEmpty(only) && Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        GameSettings.FigureDetailForTest = true;
        EnemySpec Duelist(AdventurerClass c) => new EnemySpec
        {
            Species = Species.Goblin, Weapon = DuelRules.Style(c), Seed = 3,
            Duelist = new Duelist { Class = c, Skilled = true, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(c, 12), Who = new Adventurer("Muestra", Rank.E) { Class = c, Level = 12 } },
        };
        var fighters = new (string name, EnemySpec spec)[]
        {
            ("goblin_punos", Goblin(GoblinWeapon.None)), ("goblin_garrote", Goblin(GoblinWeapon.Club)), ("goblin_lanza", Goblin(GoblinWeapon.Spear)),
            ("goblin_dagas", Goblin(GoblinWeapon.Daggers)), ("goblin_arco", Goblin(GoblinWeapon.Bow)), ("jefe", EnemyGenerator.Chief(3)),
            ("caballero", Duelist(AdventurerClass.Knight)), ("guerrero", Duelist(AdventurerClass.Warrior)), ("ladron", Duelist(AdventurerClass.Thief)),
            ("luchador", Duelist(AdventurerClass.Brawler)), ("tirador", Duelist(AdventurerClass.Marksman)),
            ("hechicero", Duelist(AdventurerClass.Sorcerer)), ("brujo", Duelist(AdventurerClass.Warlock)), ("sanador", Duelist(AdventurerClass.Healer)),
        };
        if (!string.IsNullOrEmpty(only)) fighters = fighters.Where(f => only.Split(',').Contains(f.name)).ToArray();
        var report = new System.Text.StringBuilder();
        int passes = 0;
        Time.captureFramerate = Fps;
        Transform filmed = null;
        AdventurerFigure figure = null;
        Animator animator = null;
        float height = 1f;
        string what = "";
        int frame = 0, run = 0, runStart = 0, runWorst = 0;
        string runParts = "", runMoment = "";
        ArenaEnemy current = null; // the fighter being measured, for the moment of its worst frame
        var row = new List<Texture2D>();
        // Each pass's worst frame, from its right and from the front, kept for the last rows of the sheet (in choques.txt order).
        var worst = new List<Texture2D>();
        Texture2D worstSide = null, worstFront = null;
        void EndRun()
        {
            if (run >= MinRun)
            {
                report.AppendLine($"  {what}: cuadros {runStart}-{runStart + run - 1} ({run}), {runParts}, hasta {runWorst} vértices, peor en {runMoment}");
                passes++;
                worst.Add(worstSide);
                worst.Add(worstFront);
            }
            else { Object.Destroy(worstSide); Object.Destroy(worstFront); }
            worstSide = worstFront = null;
            run = 0;
            runWorst = 0;
        }
        var shot = new GameObject("QA late shot").AddComponent<LateShot>();
        shot.Act = () =>
        {
            if (!filmed) return;
            var (verts, parts) = Clipping(figure, animator);
            if (verts >= ClipVerts)
            {
                if (run == 0) { runStart = frame; runParts = parts; }
                if (verts > runWorst)
                {
                    Object.Destroy(worstSide);
                    Object.Destroy(worstFront);
                    runMoment = (current ? $"{current.State} {current.StateTime:0.00} s del golpe {current.Step + 1}" : "guardia") + clipDetail;
                    var middle = filmed.position + Vector3.up * (0.65f * height);
                    worstSide = Render("peor", middle + filmed.rotation * (Side * height), middle, 44, Tile, Tile, Background);
                    worstFront = Render("peor", middle + filmed.rotation * (new Vector3(0, 0.2f, 1.5f) * height), middle, 44, Tile, Tile, Background);
                    Frame(worstSide, Color.red);
                    Frame(worstFront, Color.red);
                }
                run++;
                runWorst = Mathf.Max(runWorst, verts);
                if (!runParts.Contains(parts)) runParts += "+" + parts;
            }
            else EndRun();
            if (frame >= skip && frame % Every == 0 && row.Count < Cols)
            {
                var chest = filmed.position + Vector3.up * (0.65f * height);
                var image = Render($"golpe_{row.Count}", chest + filmed.rotation * (Side * height), chest, 44, Tile, Tile, Background);
                if (verts >= ClipVerts) Frame(image, Color.red);
                row.Add(image);
            }
            frame++;
        };
        bool Attacking(ArenaEnemy e) => e.State is EnemyState.Windup or EnemyState.Strike or EnemyState.Recover;
        foreach (var (name, spec) in fighters)
        {
            var e = SpawnInFront(spec, 4.5f);
            yield return WaitUntil(() => e.State != EnemyState.Spawning, 10, $"{name} finished spawning"); // a dressed duelist can take a while
            yield return Wait(0.4f);
            report.AppendLine(name);
            height = e.Height;
            var rows = new List<List<Texture2D>>();
            for (int c = 0; c < e.Spec.Combos.Length; c++)
            {
                yield return WaitUntil(() => !Attacking(e), 6, $"{name} back from its blow");
                row = new List<Texture2D>();
                frame = 0;
                // Full pools, so each skill is filmed however much the ones before it spent (iron_stomp and breaker, 60 vigor, never
                // started after the cheaper ones: 2026-12-09).
                e.Vigor.Refill(); e.SkillVigor.Refill(); e.Mana.Refill(); e.Ki.Gain(e.Ki.Max);
                current = e;
                e.ForceAttack(c);
                what = $"combo {c} ({string.Join(" > ", e.Spec.Combos[c].Select(a => a.Id))})";
                // A skill waits for the stamina, mana or ki the ones before it spent: asked again until it can pay.
                float waited = 0f, asked = 0f;
                while (!Attacking(e) && waited < 12f)
                {
                    waited += Time.deltaTime;
                    if (waited - asked > 0.5f) { asked = waited; e.ForceAttack(c); }
                    yield return null;
                }
                if (!Attacking(e)) { report.AppendLine($"  {what}: no arranca en 12 s"); continue; }
                figure = e.GetComponentInChildren<AdventurerFigure>();
                animator = e.GetComponentInChildren<Animator>();
                filmed = e.transform;
                float began = Time.time;
                string seen = "";
                EnemyState? was = null;
                while (Attacking(e)) // the whole combo measured, the row's tiles filmed
                {
                    if (Time.time > began + 25f) Assert.Fail($"{name} {what} never ends: {(e ? "" : "DESTROYED ")}{e.State}, {e.StateTime:0.0} s in it, blow {e.Attack?.Id} {e.Step}, time scale {Time.timeScale}, the player {(Player.Alive ? "alive" : "dead")}, {seen}");
                    if (was != e.State) seen += $"{was = e.State} {Time.time - began:0.0} ";
                    yield return null;
                }
                filmed = null;
                EndRun();
                current = null;
                rows.Add(row);
            }
            // Its guards, posed by its body as the fight would (the block a shield squares, the parry, a flinch), from the
            // front, its right and above.
            var guards = new List<Texture2D>();
            e.gameObject.SetActive(false);
            var stand = new GameObject("Guardia");
            stand.transform.SetPositionAndRotation(e.transform.position, e.transform.rotation);
            var posed = (GoblinBody)EnemyBody.Create(stand.transform, e.Spec);
            var face = stand.transform.position + stand.transform.forward * 5;
            foreach (var state in new[] { EnemyState.Block, EnemyState.ParryStance, EnemyState.Flinch })
            {
                for (int k = 0; k < 20; k++) { posed.Pose(null, state, k < 10 ? 0.3f : 0.5f, 1f / Fps, face); yield return null; }
                bool done = false;
                var act = shot.Act;
                shot.Act = () =>
                {
                    if (done) return;
                    var (verts, parts) = Clipping(stand.GetComponentInChildren<AdventurerFigure>(), stand.GetComponentInChildren<Animator>());
                    if (verts >= ClipVerts) { report.AppendLine($"  guardia {state}: {parts}, {verts} vértices"); passes++; }
                    var chest = stand.transform.position + Vector3.up * (0.6f * height);
                    foreach (var v in new[] { new Vector3(0, 0.2f, 1.5f), Side, new Vector3(0, 1.5f, 0.3f) })
                    {
                        var image = Render("guardia", chest + stand.transform.rotation * (v * height), chest, 44, Tile, Tile, Background);
                        if (verts >= ClipVerts) Frame(image, Color.red);
                        guards.Add(image);
                    }
                    done = true;
                };
                while (!done) { posed.Pose(null, state, 0.5f, 1f / Fps, face); yield return null; }
                shot.Act = act;
            }
            rows.Add(guards);
            for (int k = 0; k < worst.Count; k += Cols) rows.Add(worst.Skip(k).Take(Cols).ToList());
            worst.Clear();
            var sheet = new Texture2D(Tile * Cols, Tile * rows.Count, TextureFormat.RGBA32, false);
            var blank = Enumerable.Repeat(new Color(0.1f, 0.1f, 0.1f), Tile * Tile).ToArray();
            for (int r = 0; r < rows.Count; r++)
                for (int k = 0; k < Cols; k++)
                {
                    var y = (rows.Count - 1 - r) * Tile;
                    sheet.SetPixels(k * Tile, y, Tile, Tile, k < rows[r].Count ? rows[r][k].GetPixels() : blank);
                    if (k < rows[r].Count) Object.Destroy(rows[r][k]);
                }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(folder, $"{name}.jpg"), sheet.EncodeToJPG(88));
            Object.Destroy(sheet);
            Object.Destroy(stand);
            Arena.Enemies.Remove(e);
            if (e) Object.Destroy(e.gameObject); // a thief's vanishing skill can leave it already gone
            File.WriteAllText(Path.Combine(folder, "choques.txt"), report.ToString()); // kept as it goes, should a later fighter fail
        }
        Object.Destroy(shot.gameObject);
        Time.captureFramerate = 0;
        GameSettings.FigureDetailForTest = false;
        report.Insert(0, $"Pasadas del arma o el escudo por el cuerpo de {MinRun} cuadros o más (a {Fps} por segundo): {passes}\n");
        File.WriteAllText(Path.Combine(folder, "choques.txt"), report.ToString());
    }

    static void Frame(Texture2D image, Color color, int width = 4)
    {
        for (int k = 0; k < width; k++)
            for (int x = 0; x < image.width; x++)
            {
                image.SetPixel(x, k, color);
                image.SetPixel(x, image.height - 1 - k, color);
            }
        for (int k = 0; k < width; k++)
            for (int y = 0; y < image.height; y++)
            {
                image.SetPixel(k, y, color);
                image.SetPixel(image.width - 1 - k, y, color);
            }
        image.Apply();
    }

    // What the hands hold inside the body: vertices (a few hundred of each mesh) in the head's sphere, the trunk's capsule or a
    // thigh's, all a little inside the skin so only a real pass counts. Sizes in lengths of the upper arm (they scale).
    const float ClipHeadRadius = 0.36f, ClipHeadUp = 0.35f, ClipTrunkRadius = 0.38f, ClipThighRadius = 0.22f, ClipArmRadius = 0.14f, ClipNeckRadius = 0.2f, ClipJawAhead = 0.3f, ClipJawRadius = 0.28f;
    static readonly Dictionary<Mesh, Vector3[]> clipSamples = new Dictionary<Mesh, Vector3[]>();
    static string clipDetail = ""; // the last Clipping's items that went in: where the fist is and where the weapon points
    static (int verts, string parts) Clipping(AdventurerFigure figure, Animator animator)
    {
        clipDetail = "";
        if (!figure || !animator || !animator.isHuman) return (0, "");
        Transform B(HumanBodyBones b) => animator.GetBoneTransform(b);
        Transform head = B(HumanBodyBones.Head), hips = B(HumanBodyBones.Hips), neck = B(HumanBodyBones.Neck), upper = B(HumanBodyBones.RightUpperArm), lower = B(HumanBodyBones.RightLowerArm);
        Transform chest = B(HumanBodyBones.Chest) ?? B(HumanBodyBones.Spine);
        if (!head || !hips || !upper || !lower) return (0, "");
        if (!neck) neck = head;
        if (!chest) chest = hips;
        float limb = Vector3.Distance(upper.position, lower.position);
        var up = (head.position - hips.position).normalized;
        var headMiddle = head.position + up * (ClipHeadUp * limb);
        // The jaw and the throat, ahead of the head's joint: a hunched goblin's spear passed at the chin (2026-12-09).
        var jaw = head.position + animator.transform.forward * (ClipJawAhead * limb);
        float jawR = ClipJawRadius * limb;
        float headR = ClipHeadRadius * limb, trunkR = ClipTrunkRadius * limb, thighR = ClipThighRadius * limb;
        var thighs = new[] { (B(HumanBodyBones.LeftUpperLeg), B(HumanBodyBones.LeftLowerLeg)), (B(HumanBodyBones.RightUpperLeg), B(HumanBodyBones.RightLowerLeg)) };
        // The upper arms too: a spear's shaft went through the shoulder in its wind-up (2026-12-09).
        var arms = new[] { (B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.LeftLowerArm)), (upper, lower) };
        float armR = ClipArmRadius * limb;
        int count = 0;
        var hits = new SortedSet<string>();
        foreach (var held in figure.Held)
        {
            // Only what is in a hand: Held also lists the weapons stowed in their sheaths, which lie against the body.
            if (!held || !held.activeInHierarchy || !(held.transform.IsChildOf(figure.Hand(0)) || held.transform.IsChildOf(figure.Hand(1)))) continue;
            string item = held.transform.IsChildOf(figure.Hand(0)) ? "arma" : "mano izq.";
            int before = count;
            Vector3 firstHit = default;
            // A strapped board lies on its own forearm, by the elbow: only the other arm counts against it.
            bool board = held.GetComponentInChildren<ShieldStraps>() != null;
            var ownUpper = held.transform.IsChildOf(figure.Hand(0)) ? upper : B(HumanBodyBones.LeftUpperArm);
            foreach (var mf in held.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                var renderer = mf.GetComponent<Renderer>();
                if (!mesh || !mesh.isReadable || !renderer || !renderer.enabled) continue; // the imported fists lie on the forearm: nothing to measure
                if (!clipSamples.TryGetValue(mesh, out var points))
                {
                    var v = mesh.vertices;
                    int step = Mathf.Max(1, v.Length / 300);
                    points = v.Where((_, k) => k % step == 0).ToArray();
                    clipSamples[mesh] = points;
                }
                var m = mf.transform.localToWorldMatrix;
                bool drawn = mf.GetComponentInParent<BowString>() && mf.transform != mf.GetComponentInParent<BowString>().transform; // string and arrow: drawn to the chin on purpose
                foreach (var local in points)
                {
                    var p = m.MultiplyPoint3x4(local);
                    string part = null;
                    if ((p - headMiddle).sqrMagnitude < headR * headR || (!drawn && (p - jaw).sqrMagnitude < jawR * jawR)) part = "cabeza";
                    else if (FromSegment(p, hips.position, chest.position) < trunkR || Tapered(p, chest.position, neck.position, trunkR, ClipNeckRadius * limb)) part = "torso"; // the neck is thinner than the chest
                    else foreach (var (a, b) in thighs)
                        if (a && b && FromSegment(p, a.position, b.position) < thighR) { part = "muslo"; break; }
                    if (part == null)
                        foreach (var (a, b) in arms)
                            if (a && b && !(board && a == ownUpper) && FromSegment(p, a.position, b.position) < armR) { part = "brazo"; break; }
                    if (part == null) continue;
                    if (count == before) firstHit = p;
                    count++;
                    hits.Add($"{item} en {part}");
                }
            }
            if (count > before)
            {
                // In the figure's frame (x right, y up, z ahead), in heights: the fist, and the weapon's length (tip first).
                var root = figure.transform;
                var fist = root.InverseTransformPoint(held.transform.parent.position) / Mathf.Max(0.1f, figure.Height);
                var along = root.InverseTransformDirection(held.transform.up);
                clipDetail += $" [{item}: puño {fist.x:0.00} {fist.y:0.00} {fist.z:0.00}, largo {along.x:0.0} {along.y:0.0} {along.z:0.0}";
                if (board)
                {
                    // How the shield was being held: squared to the front (0..1), through an arm strap, its face.
                    int side = held.transform.IsChildOf(figure.Hand(0)) ? 0 : 1;
                    var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                    var front = ((float[])typeof(AdventurerFigure).GetField("shieldFrontSmooth", flags).GetValue(figure))[side];
                    var strap = ((bool[])typeof(AdventurerFigure).GetField("armStrapped", flags).GetValue(figure))[side];
                    var face = root.InverseTransformDirection(-held.transform.forward);
                    clipDetail += $", al frente {front:0.00}, correa {(strap ? "sí" : "no")}, cara {face.x:0.0} {face.y:0.0} {face.z:0.0}";
                }
                Vector3 L(Vector3 x) => root.InverseTransformPoint(x) / Mathf.Max(0.1f, figure.Height);
                var hp = L(hips.position); var cp = L(chest.position);
                var fwd = root.InverseTransformDirection(animator.transform.forward);
                var fh = L(firstHit);
                clipDetail += $", choca en {fh.x:0.00} {fh.y:0.00} {fh.z:0.00}, cadera {hp.x:0.00} {hp.y:0.00} {hp.z:0.00}, pecho {cp.x:0.00} {cp.y:0.00} {cp.z:0.00}, brazo {limb / Mathf.Max(0.1f, figure.Height):0.00}, mira {fwd.x:0.0} {fwd.z:0.0}]";
            }
        }
        return (count, string.Join(", ", hits));
    }

    // Inside a capsule whose radius goes from ra at a to rb at b.
    static bool Tapered(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
    {
        var ab = b - a;
        float t = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return Vector3.Distance(p, a + ab * t) < Mathf.Lerp(ra, rb, t);
    }

    static float FromSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        float t = ab.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return Vector3.Distance(p, a + ab * t);
    }

    [UnityTest, Timeout(900000)]
    public IEnumerator RecordGoblinFight()
    {
        const int Fps = 30, Frames = 360, KnightLevel = 12; // strong enough to last the clip
        const int InsetW = 480, InsetH = 270;
        problems.Clear();
        GameSettings.FigureDetailForTest = true;
        string folder = Path.Combine(Folder, "goblin_pelea");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        Player.GodMode = true;
        Arena.SpawnParty(new[] { new Duelist
        {
            Class = AdventurerClass.Knight, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(AdventurerClass.Knight, KnightLevel),
            Who = new Adventurer("Haruto", Rank.E) { Class = AdventurerClass.Knight, Level = KnightLevel },
        } }, new[] { "Haruto" });
        Arena.StartWave(WaveKind.GoblinPack, 5);
        Player.Teleport(new Vector3(-10f, 0, -10f));
        Player.Rig.gameObject.SetActive(false);
        yield return Wait(0.3f);
        Time.captureFramerate = Fps;
        Vector3 centre = Vector3.zero;
        int i = 0;
        // Rendered in a LateUpdate after the figures': right after Update (a coroutine's step) the held weapons and shields were
        // still on the procedural arms, as ArenaEnemy posed them, and floated off the bones (WaitForEndOfFrame never runs in batch).
        var shot = new GameObject("QA late shot").AddComponent<LateShot>();
        shot.Act = () =>
        {
            if (i >= Frames) return;
            var near = Arena.Enemies.Where(e => e && e.Alive && Vector3.Distance(e.transform.position, Player.transform.position) > 3f).ToList();
            if (near.Count > 0)
                centre = Vector3.Lerp(centre, near.Aggregate(Vector3.zero, (s, e) => s + e.transform.position) / near.Count, i == 0 ? 1f : 0.06f);
            var from = centre + Quaternion.Euler(0f, Mathf.Lerp(-20f, 40f, i / (Frames - 1f)), 0f) * new Vector3(0f, 1.9f, -5.2f);
            var image = Render($"f{i + 1:0000}", from, centre + Vector3.up * 0.6f, 50, 1280, 720, null);
            // Insets on the top corners, each fighter close from its side: right, the knight (his mace and shield, also once
            // down); left, a spear goblin (its thrust reads across the picture).
            void Inset(ArenaEnemy who, int x)
            {
                if (!who) return;
                var at = who.transform.position;
                var side = who.transform.rotation * new Vector3(-3.2f, 1.6f, 0.4f);
                var inset = Render($"i{i + 1:0000}", at + side, at + Vector3.up * 0.75f, 40, InsetW, InsetH, null);
                image.SetPixels(x, 720 - InsetH, InsetW, InsetH, inset.GetPixels());
                Object.Destroy(inset);
            }
            Inset(Arena.Party.FirstOrDefault(p => p), 1280 - InsetW);
            Inset(Arena.Enemies.FirstOrDefault(e => e && e.Alive && e.Spec.Weapon == GoblinWeapon.Spear), 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(folder, $"f{i + 1:0000}.png"), image.EncodeToPNG());
            Object.Destroy(image);
            i++;
        };
        while (i < Frames) yield return null;
        Object.Destroy(shot.gameObject);
        Time.captureFramerate = 0;
        GameSettings.FigureDetailForTest = false;
        Player.Rig.gameObject.SetActive(true);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // Third-person shots hide the first-person arms, which would float in the air.
    void Shot(string name, Vector3 from, Vector3 lookAt, float fov)
    {
        bool own = Vector3.Distance(from, Player.View.transform.position) < 0.5f;
        Player.Rig.gameObject.SetActive(own);
        var image = Render(name, from, lookAt, fov, 1600, 900, null);
        Player.Rig.gameObject.SetActive(true);
        File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), image.EncodeToJPG(88));
        Object.Destroy(image);
    }

    static List<Object> StageSet()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * 0.01f;
        floor.transform.localScale = new Vector3(14, 0.02f, 14);
        floor.GetComponent<Renderer>().material.color = new Color(0.42f, 0.4f, 0.38f);
        var fill = new GameObject("QA fill light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.55f;
        fill.transform.rotation = Quaternion.Euler(25, 160, 0);
        return new List<Object> { floor, fill.gameObject };
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<MeshRenderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    Texture2D Render(string name, Vector3 from, Vector3 lookAt, float fov, int width, int height, Color? background, float near = 0.1f)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.nearClipPlane = near;
        cam.farClipPlane = 600;
        if (background is Color c) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = c; }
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

// Runs Act at the end of each frame's LateUpdates, once the figures have put their weapons back on the bones (their
// LateUpdate, order -10) and the bow strings theirs (1000).
[DefaultExecutionOrder(2000)]
public class LateShot : MonoBehaviour
{
    public System.Action Act;
    void LateUpdate() => Act?.Invoke();
}
