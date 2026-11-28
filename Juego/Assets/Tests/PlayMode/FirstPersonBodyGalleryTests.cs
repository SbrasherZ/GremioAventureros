using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

// The Boss's own body seen from its eyes (FirstPersonBody), in docs/galeria/camara: a sheet per character (a woman with the biggest
// bust, a man, each bare and in the heavy plate kit) looking straight, down, up and to the sides, and a sheet of the two ways
// to draw the arms (the body's own reaching for the fists, or the rig's sleeves) through idle, a swing, a charge and a block.
public class FirstPersonBodyGalleryTests : ArenaFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "camara"));
    const int W = 640, H = 400;
    readonly List<string> problems = new List<string>();

    // gloves: a GloveCatalog type worn in the civil slot, or -1 for bare hands. twoHanded: a great sword instead of sword and shield.
    static BossGear Gear(bool plate, bool twoHanded = false, int gloves = -1, WeaponFamily? main = null)
    {
        var gear = new BossGear();
        int n = 0;
        if (main is WeaponFamily family) gear.Backpack[n++] = GearItem.OfWeapon(WeaponGenerator.Generate(family, 7, null, Rarity.Rare));
        else if (twoHanded)
            gear.Backpack[n++] = GearItem.OfWeapon(Enumerable.Range(0, 400).Select(s => WeaponGenerator.Generate(WeaponFamily.Sword, s, null, Rarity.Rare)).First(w => w.Hands == Handedness.TwoHanded));
        else
        {
            gear.Backpack[n++] = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Sword, 7, null, Rarity.Rare));
            gear.Backpack[n++] = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Shield, 8, null, Rarity.Rare));
        }
        if (gloves >= 0) gear.Backpack[n++] = GloveGear.FromCatalog(gloves);
        if (plate)
            for (int i = 0; i < GearTuning.SlotCount; i++) // armour slots only; Stockings and Gloves are civil accessories
                gear.Backpack[n++] = GearItem.OfArmour((GearSlot)i, AdventurersGuild.Core.Armour.Plate, Rarity.Rare, 3 + i);
        for (int i = 0; i < n; i++) gear.Equip(i);
        return gear;
    }

    static CharacterLook Look(bool female, int chest) =>
        new CharacterLook { Name = "Prueba", Female = female, Values = new Dictionary<string, int> { { "chest", chest }, { "height", 50 } } };

    IEnumerator Build(CharacterLook look, bool plate, bool twoHanded = false, int gloves = -1, WeaponFamily? main = null)
    {
        var gear = Gear(plate, twoHanded, gloves, main);
        ArenaBootstrap.BossGear = gear;
        ArenaBootstrap.BossLook = look;
        Assert.IsNotNull(gear.MainHand, "main hand"); Assert.IsTrue(Arena.SelectBossLoadout());
        Player.AttachBody(look, gear);
        yield return null;
        Assert.IsNotNull(Player.Body, "the body is attached");
        foreach (var r in Object.FindObjectsByType<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            foreach (var m in r.sharedMaterials)
                if (m != null && m.name != "EmptySlot" && (m.shader == null || m.shader.name.Contains("Error") || !m.shader.isSupported))
                    Debug.Log($"[QA] bad material on {PathOf(r.transform)} ({(m ? m.shader.name : "null")})");
        }
    }

    static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;

    [TearDown]
    public void ClearBoss()
    {
        ArenaBootstrap.BossGear = null;
        ArenaBootstrap.BossLook = null;
        FirstPersonBody.Arms = FirstPersonBody.ArmStyle.Real;
        FirstPersonBody.BodyOn = true;
    }

    IEnumerator Look(float yaw, float pitchDown, float seconds = 0.6f)
    {
        var cam = Player.View.transform;
        Player.LookAt(cam.position + Quaternion.Euler(pitchDown, yaw, 0) * Vector3.forward * 5f);
        yield return Wait(seconds);
    }

    Texture2D Tile(string what)
    {
        var cam = Player.View.transform;
        return Render(what, cam.position, cam.rotation, Player.View.fieldOfView, W, H, Player.View.nearClipPlane);
    }

    static void Sheet(string file, List<Texture2D> tiles, int columns)
    {
        int rows = (tiles.Count + columns - 1) / columns;
        var sheet = new Texture2D(W * columns, H * rows, TextureFormat.RGBA32, false);
        for (int i = 0; i < tiles.Count; i++)
        {
            sheet.SetPixels(i % columns * W, (rows - 1 - i / columns) * H, W, H, tiles[i].GetPixels());
            Object.Destroy(tiles[i]);
        }
        sheet.Apply();
        Directory.CreateDirectory(Folder);
        File.WriteAllBytes(Path.Combine(Folder, file), sheet.EncodeToJPG(88));
        Object.Destroy(sheet);
    }

    // Straight ahead, down 35 and 80 degrees, up 50, then the head alone 40 to each side and the body following past 50 (100 to each).
    IEnumerator Views(string file, CharacterLook look, bool plate)
    {
        yield return Build(look, plate);
        float baseYaw = Player.Yaw;
        var tiles = new List<Texture2D>();
        var views = new (string what, float yaw, float pitch)[]
        {
            ("recto", 0, 0), ("abajo 35", 0, 35), ("abajo 80", 0, 80), ("arriba 50", 0, -50),
            ("izquierda 40", -40, 0), ("izquierda 100", -100, 0), ("derecha 100", 100, 0), ("derecha 100 abajo 40", 100, 40),
        };
        foreach (var (what, yaw, pitch) in views)
        {
            yield return Look(baseYaw + yaw, pitch);
            tiles.Add(Tile($"{file} {what}"));
        }
        Sheet(file, tiles, 4);
        Debug.Log($"[QA] body yaw {Player.Body.BodyYawDegrees:0.0} eye height {Player.Body.EyeHeightAboveFeet:0.000}");
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureBodyViews()
    {
        problems.Clear();
        yield return Views("cuerpo_mujer_busto_grande.jpg", Look(true, 100), false);
        yield return Views("cuerpo_hombre.jpg", Look(false, 50), false);
        yield return Views("cuerpo_mujer_armadura_pesada.jpg", Look(true, 100), true);
        yield return Views("cuerpo_hombre_armadura_pesada.jpg", Look(false, 50), true);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // Both arm styles with the sword and shield in the plate kit: idle, mid-swing, a charged heavy and the block, the view tilted down a little.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureArmStyles()
    {
        problems.Clear();
        yield return Build(Look(true, 100), true);
        yield return Look(Player.Yaw, 18, 0.3f);
        Time.timeScale = 0;
        yield return null; // the frame that froze the time still had a real deltaTime
        foreach (var style in new[] { FirstPersonBody.ArmStyle.Real, FirstPersonBody.ArmStyle.Procedural })
        {
            FirstPersonBody.Arms = style;
            var tiles = new List<Texture2D>();
            var poses = new (string what, ArenaPlayer.Action action, float progress, int step, int charge, bool block)[]
            {
                ("reposo", ArenaPlayer.Action.Idle, 0, 0, 0, false),
                ("golpe", ArenaPlayer.Action.Swing, CombatTuning.LightHitAt, 0, 0, false),
                ("carga", ArenaPlayer.Action.Charge, 0, 0, CombatTuning.ChargeLevels, false),
                ("bloqueo", ArenaPlayer.Action.Idle, 0, 0, 0, true),
            };
            foreach (var p in poses)
            {
                Player.PoseForShot(p.action, p.progress, p.step, p.charge, p.block);
                Player.Body.Refresh();
                // A frame, so the mesh is skinned to this pose (once a frame); the player off, whose Update would work the frozen swing out as 0 / 0.
                Player.enabled = false;
                yield return null;
                Player.enabled = true;
                tiles.Add(Tile($"brazos {style} {p.what}"));
            }
            Sheet($"brazos_{(style == FirstPersonBody.ArmStyle.Real ? "A_reales" : "B_procedurales")}.jpg", tiles, 2);
        }
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    static readonly string WeaponFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "armas"));
    const float HandZoomFov = 24f;      // degrees: the close view of the right fist from the eye
    const float HandReachSlack = 0.02f; // m the real wrist may be short of the rig's point at rest and in the guard
    const float BlowReachSlack = 0.06f; // the same at the blow, where the arm is straight
    const float MaxFistRollPerFrame = 12f; // degrees the fist may turn about the handle in a frame at 60 a second
    const float ShieldMaxCover = 1f / 3f; // of the picture the shield may take in the guard
    const int FullGloves = 4;           // GloveCatalog: long gloves that cover the whole hand

    // The real arms holding the weapon, looking straight ahead as when playing: the blow, rest, a two-handed blow and the shield's
    // guard (docs/galeria/armas/primera_persona.jpg), and the right fist from near, from the eye and from outside, bare, gloved
    // and in plate (manos_primer_plano.jpg). The fist must be on the rig's point and inside the picture at the blow.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureWeaponHandling()
    {
        problems.Clear();
        var tiles = new Texture2D[4];
        var near = new List<Texture2D>();
        var far = new List<Texture2D>();
        var builds = new (string what, bool plate, bool twoHanded, int gloves)[]
        {
            ("placas", true, false, -1), ("guantes", false, true, FullGloves), ("sin guantes", false, false, -1),
        };
        foreach (var b in builds)
        {
            Time.timeScale = 1;
            yield return Build(Look(true, 100), b.plate, b.twoHanded, b.gloves);
            yield return Look(Player.Yaw, 0, 0.3f);
            Time.timeScale = 0;
            yield return null; // the frame that froze the time still had a real deltaTime
            // A frame after each pose and before its picture: a skinned mesh is skinned once a frame, so two poses rendered in
            // one frame would show the first one's arms. The player is off meanwhile (its Update would end the frozen pose).
            Player.enabled = false;
            var poses = new (string what, ArenaPlayer.Action action, float progress, bool block, int tile)[]
            {
                ("golpe", ArenaPlayer.Action.Swing, CombatTuning.LightHitAt, false, b.plate ? 0 : b.twoHanded ? 2 : -1),
                ("escudo", ArenaPlayer.Action.Idle, 0, true, b.plate ? 3 : -1),
                ("reposo", ArenaPlayer.Action.Idle, 0, false, b.plate ? 1 : -1),
            };
            foreach (var p in poses)
            {
                if (p.block && !b.plate) continue;
                Player.PoseForShot(p.action, p.progress, 0, 0, p.block);
                Player.Body.Refresh();
                yield return null;
                var fist = Player.View.WorldToViewportPoint(Player.Body.Figure.FistWorld(0));
                Debug.Log($"[QA] {b.what} {p.what}: miss R {Player.Body.ReachMiss(0):0.000} L {Player.Body.ReachMiss(1):0.000} fist view ({fist.x:0.00}, {fist.y:0.00}) at {fist.z:0.00} m");
                if (Player.Body.ReachMiss(0) > (p.action == ArenaPlayer.Action.Swing ? BlowReachSlack : HandReachSlack)) problems.Add($"{b.what} {p.what}: the right arm is {Player.Body.ReachMiss(0):0.000} m short of the grip");
                if (p.action == ArenaPlayer.Action.Swing && (fist.x < 0.3f || fist.x > 0.9f || fist.y < 0.2f || fist.y > 0.8f))
                    problems.Add($"{b.what} {p.what}: the fist at the blow is off the middle of the picture ({fist.x:0.00}, {fist.y:0.00})");
                if (p.tile >= 0) tiles[p.tile] = Tile($"armas {b.what} {p.what}");
                if (p.block)
                {
                    if (Player.Body.ReachMiss(1) > 0.005f) problems.Add($"the shield hand is {Player.Body.ReachMiss(1):0.000} m short of its grip in the guard");
                    // How much of the view the shield takes in the guard: the same picture without it, compared.
                    var board = Player.Rig.Hand(1).GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
                    foreach (var r in board) r.enabled = false;
                    var bare = Tile("armas sin escudo");
                    foreach (var r in board) r.enabled = true;
                    Color32[] with = tiles[p.tile].GetPixels32(), without = bare.GetPixels32();
                    bool Differs(int i) => Mathf.Abs(with[i].r - without[i].r) + Mathf.Abs(with[i].g - without[i].g) + Mathf.Abs(with[i].b - without[i].b) > 24;
                    float cover = Enumerable.Range(0, with.Length).Count(Differs) / (float)with.Length;
                    bool middle = Differs(H / 2 * W + W / 2);
                    Object.Destroy(bare);
                    Debug.Log($"[QA] shield in the guard covers {cover:0.00} of the view, the middle {(middle ? "covered" : "clear")}");
                    if (cover > ShieldMaxCover) problems.Add($"the shield covers {cover:0.00} of the view in the guard");
                    if (middle) problems.Add("the shield covers the middle of the view in the guard");
                }
            }
            var eye = Player.View.transform;
            var at = Player.Body.Figure.FistWorld(0);
            near.Add(Render($"mano cerca {b.what}", eye.position, Quaternion.LookRotation(at - eye.position, eye.up), HandZoomFov, W, H, Player.View.nearClipPlane));
            var outside = at + eye.right * 0.3f + eye.forward * 0.35f + eye.up * 0.12f;
            far.Add(Render($"mano fuera {b.what}", outside, Quaternion.LookRotation(at - outside, Vector3.up), HandZoomFov, W, H, 0.03f));
            Player.enabled = true;
        }
        Time.timeScale = 1;
        Sheet(Path.Combine(WeaponFolder, "primera_persona.jpg"), tiles.ToList(), 4);
        near.AddRange(far);
        Sheet(Path.Combine(WeaponFolder, "manos_primer_plano.jpg"), near, 3);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // A light blow of the sword from start to end, a frame apart each (primera_persona_golpe_secuencia.jpg), and the blow and
    // rest of a staff, a bow, a dagger and a grimoire (primera_persona_otras_armas.jpg), all with the real arms.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureBlowSequenceAndOtherWeapons()
    {
        problems.Clear();
        yield return Build(Look(true, 100), true);
        yield return Look(Player.Yaw, 0, 0.3f);
        Time.timeScale = 0;
        yield return null; // the frame that froze the time still had a real deltaTime
        Player.enabled = false; // as in CaptureWeaponHandling
        var tiles = new List<Texture2D>();
        // The swing played at 60 frames a second, as in the game (the body and the rig are stepped by hand, so the fist turns
        // about the handle at its real pace), with a picture at rest, wound up, on the way down, the blow and following through.
        float wound = CombatTuning.LightWindup, hit = CombatTuning.LightHitAt;
        var moments = new[] { 0f, wound * 0.5f, wound, Mathf.Lerp(wound, hit, 0.6f), hit, hit + 0.04f, hit + 0.1f, 0.9f };
        int frames = Mathf.CeilToInt(CombatRules.SwingTime(Player.Loadout) * 60f), next = 0;
        float lastRoll = 0, maxStep = 0;
        Player.Body.enabled = Player.Rig.enabled = false;
        for (int f = 0; f <= frames; f++)
        {
            float t = f / (float)frames;
            Player.PoseForShot(ArenaPlayer.Action.Swing, t, 0, 0, false);
            Player.Body.Refresh(f == 0 ? 0f : 1f / 60f);
            float roll = Player.Body.GripRoll(0);
            if (f > 0) maxStep = Mathf.Max(maxStep, Mathf.Abs(Mathf.DeltaAngle(lastRoll, roll)));
            lastRoll = roll;
            if (next < moments.Length && t >= moments[next] - 1e-4f)
            {
                next++;
                yield return null;
                Debug.Log($"[QA] blow {t:0.00}: short R {Player.Body.ReachMiss(0):0.000} m, fist turned {roll:0} deg");
                tiles.Add(Tile($"golpe {t:0.00}"));
            }
        }
        Player.Body.enabled = Player.Rig.enabled = true;
        Debug.Log($"[QA] blow of {frames} frames: the fist turns about the handle {maxStep:0.0} deg a frame at most");
        if (maxStep > MaxFistRollPerFrame) problems.Add($"the fist turns {maxStep:0.0} degrees about the handle in one frame of the blow");
        Sheet(Path.Combine(WeaponFolder, "primera_persona_golpe_secuencia.jpg"), tiles, 4);

        var blows = new List<Texture2D>();
        var rests = new List<Texture2D>();
        var guards = new List<Texture2D>();
        foreach (var family in new[] { WeaponFamily.Staff, WeaponFamily.Bow, WeaponFamily.Dagger, WeaponFamily.Grimoire, WeaponFamily.RepeatingCrossbow })
        {
            Player.enabled = true;
            Time.timeScale = 1;
            yield return Build(Look(true, 100), false, false, -1, family);
            yield return Look(Player.Yaw, 0, 0.3f);
            Time.timeScale = 0;
            yield return null; // the frame that froze the time still had a real deltaTime
            Player.enabled = false;
            foreach (var (what, into) in new[] { ("golpe", blows), ("reposo", rests), ("guardia", guards) })
            {
                bool blow = what == "golpe";
                Player.PoseForShot(blow ? ArenaPlayer.Action.Swing : ArenaPlayer.Action.Idle, !blow ? 0 : Player.Loadout.IsRanged ? 0.3f : CombatTuning.LightHitAt, 0, 0, what == "guardia");
                Player.Body.Refresh();
                yield return null;
                Debug.Log($"[QA] {family} {what}: short R {Player.Body.ReachMiss(0):0.000} L {Player.Body.ReachMiss(1):0.000} m");
                if (family is WeaponFamily.RepeatingCrossbow or WeaponFamily.Staff && Mathf.Max(Player.Body.ReachMiss(0), Player.Body.ReachMiss(1)) > HandReachSlack)
                    problems.Add($"{family} {what}: a hand is short of it (R {Player.Body.ReachMiss(0):0.000} L {Player.Body.ReachMiss(1):0.000} m)");
                into.Add(Tile($"{family} {what}"));
            }
        }
        Player.enabled = true;
        Time.timeScale = 1;
        blows.AddRange(rests);
        blows.AddRange(guards);
        Sheet(Path.Combine(WeaponFolder, "primera_persona_otras_armas.jpg"), blows, 5);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    Texture2D Render(string name, Vector3 from, Quaternion rotation, float fov, int width, int height, float near)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.nearClipPlane = near;
        cam.farClipPlane = 600;
        cam.transform.SetPositionAndRotation(from, rotation);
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
