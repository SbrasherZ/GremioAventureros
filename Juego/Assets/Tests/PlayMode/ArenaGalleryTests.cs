using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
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
