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
    // The civil clothes from the Boss's own eyes: a hat only casts its shadow. Pictures in Logs/screenshots (by eye).
    [UnityTest, Timeout(600000)]
    public IEnumerator CivilClothesLeaveTheViewClear()
    {
        foreach (bool woman in new[] { true, false })
            for (int style = 0; style < 2; style++)
            {
                var gear = Gear(false);
                foreach (var slot in new[] { GearSlot.Head, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet })
                    gear.Civil[(int)slot] = GearItem.OfGarment(slot, slot == GearSlot.Head ? style : 0, 0);
                gear.Civil[(int)GearSlot.Chest] = GearItem.OfGarment(GearSlot.Chest, style, 0);
                var look = Look(woman, 100);
                ArenaBootstrap.BossGear = gear;
                ArenaBootstrap.BossLook = look;
                Assert.IsTrue(Arena.SelectBossLoadout());
                Player.AttachBody(look, gear);
                yield return null;
                string hat = GarmentStyles.Piece(GearSlot.Head, style, woman);
                var worn = Player.Body.Figure.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.name.StartsWith(hat)).ToArray();
                Assert.IsNotEmpty(worn, hat + " is worn");
                Assert.IsTrue(worn.All(r => r.shadowCastingMode == ShadowCastingMode.ShadowsOnly), hat + " covers the view");
                float yaw = Player.Yaw;
                var tiles = new List<Texture2D>();
                foreach (float pitch in new[] { 0f, 35f, 75f, -40f })
                {
                    yield return Look(yaw, pitch);
                    tiles.Add(Tile($"civil {pitch}"));
                }
                Sheet(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", $"civil_ojos_{(woman ? "f" : "m")}{style}.jpg"), tiles, 2);
            }
    }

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
        var book = new List<Texture2D>();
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
                // The right button: a guard, a crossbow's aim at the eye, a bow's full draw (a bow or crossbow raises no guard).
                if (what == "guardia" && Player.Loadout.Draws) Player.PoseForDraw(1f);
                else Player.PoseForShot(blow ? ArenaPlayer.Action.Swing : ArenaPlayer.Action.Idle, !blow ? 0 : Player.Loadout.IsRanged ? 0.3f : CombatTuning.LightHitAt, 0, 0, what == "guardia");
                Player.Body.Refresh();
                yield return null;
                Debug.Log($"[QA] {family} {what}: short R {Player.Body.ReachMiss(0):0.000} L {Player.Body.ReachMiss(1):0.000} m");
                if (family is WeaponFamily.RepeatingCrossbow or WeaponFamily.Staff && Mathf.Max(Player.Body.ReachMiss(0), Player.Body.ReachMiss(1)) > HandReachSlack)
                    problems.Add($"{family} {what}: a hand is short of it (R {Player.Body.ReachMiss(0):0.000} L {Player.Body.ReachMiss(1):0.000} m)");
                into.Add(Tile($"{family} {what}"));
                if (family == WeaponFamily.Grimoire && what != "guardia") book.AddRange(BookViews(what == "golpe" ? "abierto" : "cerrado"));
            }
        }
        Player.enabled = true;
        Time.timeScale = 1;
        blows.AddRange(rests);
        blows.AddRange(guards);
        Sheet(Path.Combine(WeaponFolder, "primera_persona_otras_armas.jpg"), blows, 5);
        Sheet(Path.Combine(WeaponFolder, "primera_persona_grimorio.jpg"), book, 3);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    const float MinPalmUnderSpine = 0.7f; // cosine between the palm's way and the book's fore-edge: the palm under the spine, facing up it
    const float MaxFingerInBook = 0.003f; // m a finger or thumb bone may be inside the cradled grimoire
    static readonly Vector3 BookFromRight = new Vector3(0.3f, 0.05f, 0.3f), BookFromLeft = new Vector3(-0.25f, -0.06f, 0.25f); // m from the palm, in the eye's axes

    // The grimoire cradled (primera_persona_grimorio.jpg): from the eye, and near from outside on each side; the palm under its
    // spine and no finger in it.
    List<Texture2D> BookViews(string what)
    {
        var figure = Player.Body.Figure;
        var (book, _) = Player.Rig.HeldBook(0);
        var palm = figure.PalmCentre(0);
        float up = Vector3.Dot(figure.PalmNormal(0), book.right);
        Debug.Log($"[QA] grimoire {what}: palm toward the fore-edge {up:0.00}, deepest bone in the book {figure.CradleDepth(0) * 1000:0.0} mm, furthest finger off it {figure.CradleGap(0) * 1000:0.0} mm, leaf {Player.Rig.BookLeaf:0} deg");
        if (up < MinPalmUnderSpine) problems.Add($"grimoire {what}: the palm is not under the spine ({up:0.00})");
        if (figure.CradleDepth(0) > MaxFingerInBook) problems.Add($"grimoire {what}: a finger is {figure.CradleDepth(0) * 1000:0} mm inside the book");
        var eye = Player.View.transform;
        var tiles = new List<Texture2D> { Tile($"grimorio {what}") };
        foreach (var from in new[] { BookFromRight, BookFromLeft })
        {
            var at = palm + eye.TransformDirection(from);
            tiles.Add(Render($"grimorio {what} fuera", at, Quaternion.LookRotation(palm - at, Vector3.up), HandZoomFov * 1.6f, W, H, 0.03f));
        }
        return tiles;
    }

    const float MaxHandInGrip = 0.002f;  // m the bow hand's skin may be under the surface of the bow's handle
    const float MinStringToArm = 0.01f;  // m between the string and the skin of the bow arm (forearm and hand)
    const int PlayedW = 1600, PlayedH = 1000; // the pictures of the game's own view
    const float BowArmSkin = 0.075f;     // m round the bow arm's bones: the skin that is its forearm and hand
    const float MaxFingerOffGrip = 0.024f; // m between the handle's surface and a finger joint of the hand closed on it (the bone runs up to 19 mm behind the pad; straight fingers end 40 mm off)

    static float ToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        var d = b - a;
        float t = d.sqrMagnitude > 1e-9f ? Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude) : 0;
        return Vector3.Distance(p, a + d * t);
    }

    // The Boss with a bow and no arrows (as the author played it: a Warrior who picked up a bow), a short bow, a long one and a
    // recurve: at rest, half drawn, drawn and just let go, the hand holds the handle round it (its skin not in the wood) and the
    // string passes clear of the bow arm, and its fingers lie round the handle. In docs/galeria/armas: arco_mano_primer_plano.jpg and
    // arco_mano_tensando.jpg (the game's own view, at rest and drawn) and the close-ups in arco_mano_hoja.jpg (from the eye, and from outside).
    [UnityTest, Timeout(600000)]
    public IEnumerator TheBowHandHoldsTheHandleAndTheStringClearsTheArm()
    {
        problems.Clear();
        Weapon Find(System.Func<Weapon, bool> ok) => Enumerable.Range(1, 4000).Select(s => WeaponGenerator.Generate(WeaponFamily.Bow, s * 7919, null, Rarity.Common)).First(ok);
        var bows = new (string what, Weapon bow)[]
        {
            ("corto", Find(w => w.Type == WeaponType.ShortBow)), ("largo", Find(w => w.Type == WeaponType.LongBow)), ("recurvo", Find(w => w.Type == WeaponType.RecurveBow)),
        };
        var tiles = new List<Texture2D>();
        var look = Look(false, 50);
        foreach (var (what, weapon) in bows)
        {
            Player.enabled = true;
            Time.timeScale = 1;
            var gear = new BossGear();
            gear.Backpack[0] = GearItem.OfWeapon(weapon);
            gear.Equip(0);
            ArenaBootstrap.BossGear = gear;
            ArenaBootstrap.BossLook = look;
            Assert.IsTrue(Arena.SelectBossLoadout());
            Player.AttachBody(look, gear);
            Player.Sheath.DrawNow();
            yield return null;
            Assert.IsTrue(Player.Quiver.Empty, "no arrows, as the author played it");
            yield return Look(Player.Yaw, 0, 0.3f);
            Time.timeScale = 0;
            yield return null;
            Player.enabled = false;
            var bow = Player.Rig.BowString;
            var figure = Player.Body.Figure;
            Transform lower = figure.Human.Bone("LeftLowerArm"), hand = figure.Human.Bone("LeftHand");
            foreach (var (moment, drawn) in new[] { ("reposo", 0f), ("medio", 0.5f), ("tensado", 1f), ("soltando", -1f) })
            {
                for (int pass = 0; pass < 3; pass++)
                {
                    if (drawn > 0) Player.PoseForDraw(drawn);
                    else if (drawn < 0) Player.PoseForShot(ArenaPlayer.Action.Swing, CombatTuning.LightHitAt + 0.02f, 0, 0, false);
                    else Player.PoseForShot(ArenaPlayer.Action.Idle, 0, 0, 0, false);
                    Player.Body.Refresh();
                    yield return null;
                }
                // The bow arm's skin: what lies round its forearm and hand bones.
                var fist = figure.FistWorld(1);
                var skin = new List<Vector3>();
                var baked = new Mesh();
                foreach (var smr in figure.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!smr.enabled || !smr.gameObject.activeInHierarchy || !smr.sharedMesh) continue;
                    smr.BakeMesh(baked, true);
                    var toWorld = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                    foreach (var v in baked.vertices)
                    {
                        var p = toWorld.MultiplyPoint3x4(v);
                        if (Mathf.Min(ToSegment(p, lower.position, hand.position), ToSegment(p, hand.position, fist)) < BowArmSkin) skin.Add(p);
                    }
                }
                Object.Destroy(baked);
                Assert.Greater(skin.Count, 50, "the bow arm's skin was found");
                // In the handle: under its surface, between its two ferrules.
                var frame = bow.transform;
                var grip = WeaponModel.GripOf(weapon).Centre;
                float sunk = 0;
                Vector3 deepest = default;
                foreach (var p in skin)
                {
                    var q = frame.InverseTransformPoint(p) - grip;
                    if (Mathf.Abs(q.y) > weapon.GripLength / 2) continue;
                    float d = WeaponModel.BowHandleRadius(weapon, q.y) - new Vector2(q.x, q.z).magnitude;
                    if (d > sunk) { sunk = d; deepest = q; }
                }
                if (moment == "reposo") Debug.Log($"[QA] bow hand {what}: width {weapon.Width:0.0000} grip {weapon.GripLength:0.000} radius {WeaponModel.GripOf(weapon).Radius:0.0000}; deepest at {deepest.ToString("0.000")} (bow frame), in the hand's frame {hand.InverseTransformPoint(frame.TransformPoint(deepest + grip)).ToString("0.000")}; nearest bone {(from f in new[] { "Thumb", "Index", "Middle", "Ring", "Little" } from j in new[] { "Proximal", "Intermediate", "Distal" } let b = figure.Human.Bone("Left" + f + j) where b orderby Vector3.Distance(b.position, frame.TransformPoint(deepest + grip)) select f + j + " " + (Vector3.Distance(b.position, frame.TransformPoint(deepest + grip)) * 1000f).ToString("0") + " mm, bone " + ((Vector2)new Vector2((frame.InverseTransformPoint(b.position) - grip).x, (frame.InverseTransformPoint(b.position) - grip).z)).magnitude.ToString("0.000") + " from the axis").First()}");
                // Closed round it: no finger joint stands off the handle (straight fingers laid across it end 4 cm away).
                float off = 0;
                string loose = "";
                foreach (var f in new[] { "Index", "Middle", "Ring", "Little" })
                    foreach (var j in new[] { "Intermediate", "Distal" })
                    {
                        var q = frame.InverseTransformPoint(figure.Human.Bone("Left" + f + j).position) - grip;
                        float d = new Vector2(q.x, q.z).magnitude - WeaponModel.BowHandleRadius(weapon, q.y);
                        if (d > off) { off = d; loose = f + j; }
                    }
                if (off > MaxFingerOffGrip) problems.Add($"{what} {moment}: {loose} is {off * 1000f:0.0} mm off the handle (the fingers do not close on it)");
                float clear = float.MaxValue;
                for (int run = 0; run < 2; run++)
                    foreach (var p in skin) clear = Mathf.Min(clear, ToSegment(p, bow.TipWorld(run), bow.NockWorld));
                Debug.Log($"[QA] bow hand {what} {moment}: skin {sunk * 1000f:0.0} mm in the handle, fingers at most {off * 1000f:0.0} mm off it ({loose}), string {clear * 100f:0.0} cm from the bow arm, wrist short {Player.Body.ReachMiss(1):0.000} m");
                if (sunk > MaxHandInGrip) problems.Add($"{what} {moment}: the hand is {sunk * 1000f:0.0} mm inside the handle");
                if (clear < MinStringToArm) problems.Add($"{what} {moment}: the string is {clear * 100f:0.0} cm from the bow arm");
                if (moment is "reposo" or "tensado")
                {
                    var eye = Player.View.transform;
                    if (what == "corto")
                    {
                        // As it is seen playing: the game's own view, large.
                        var played = Render($"arco {moment} jugando", eye.position, eye.rotation, Player.View.fieldOfView, PlayedW, PlayedH, Player.View.nearClipPlane);
                        File.WriteAllBytes(Path.Combine(WeaponFolder, moment == "reposo" ? "arco_mano_primer_plano.jpg" : "arco_mano_tensando.jpg"), played.EncodeToJPG(92));
                        Object.Destroy(played);
                    }
                    tiles.Add(Render($"arco {what} {moment} ojo", eye.position, Quaternion.LookRotation(fist - eye.position, eye.up), HandZoomFov * 1.6f, W, H, Player.View.nearClipPlane));
                    var outside = fist - eye.right * 0.34f + eye.forward * 0.1f + eye.up * 0.1f;
                    tiles.Add(Render($"arco {what} {moment} fuera", outside, Quaternion.LookRotation(fist - outside, Vector3.up), HandZoomFov * 1.6f, W, H, 0.03f));
                }
            }
        }
        Player.enabled = true;
        Time.timeScale = 1;
        Sheet(Path.Combine(WeaponFolder, "arco_mano_hoja.jpg"), tiles, 4);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    const float NockInHand = 0.02f;     // m: at full draw the string's middle is in the hand that draws
    const float StraightString = 0.001f; // m: at rest the string's middle is on the line between the limb tips
    const float MaxArrowOffAim = 12f;    // degrees between an archer's nocked arrow and her front
    const float MinArrowOnScreen = 0.25f; // of the picture's height: the drawn arrow as seen from the eye
    const float JustLoosed = 0.1f;        // of the shot's time after the arrow leaves, for the picture
    const float MaxPointOffCrosshair = 6f; // degrees from the eye between the arrow's point and the middle of the view

    static float OffTheLine(BowString s) => Vector3.Cross(s.NockWorld - s.TipWorld(0), (s.TipWorld(1) - s.TipWorld(0)).normalized).magnitude;

    // The bow drawn (docs/galeria/armas/arco_tensado.jpg): at rest, half drawn, fully drawn and just let go, from the Boss's
    // eyes and on an archer seen from the side. Drawn, the string's middle is in the hand that draws and the arrow points where
    // the archer looks; at rest the string is straight; with no arrows left nothing is nocked.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureTheBowDrawn()
    {
        problems.Clear();
        yield return Build(Look(true, 50), false, false, -1, WeaponFamily.Bow);
        ArenaBootstrap.BossGear.AddResource("flecha_madera", 20);
        Player.Equip(Player.Loadout, ArenaBootstrap.BossGear);
        Player.Sheath.DrawNow();
        yield return Look(Player.Yaw, 0, 0.3f);
        Time.timeScale = 0;
        yield return null;
        Player.enabled = false;
        var bow = Player.Rig.BowString;
        Assert.IsNotNull(bow, "the bow in the hand has its string");
        var tiles = new List<Texture2D>();
        var moments = new (string what, float drawn)[] { ("reposo", 0f), ("medio", 0.5f), ("tensado", 1f), ("suelta", 0f) };
        foreach (var (what, drawn) in moments)
        {
            for (int pass = 0; pass < 3; pass++) // the hand goes where the string was a frame ago
            {
                if (drawn > 0) Player.PoseForDraw(drawn);
                else if (what == "suelta") Player.PoseForShot(ArenaPlayer.Action.Swing, CombatTuning.LightHitAt + JustLoosed, 0, 0, false); // the arrow has just left
                else Player.PoseForShot(ArenaPlayer.Action.Idle, 0, 0, 0, false);
                Player.Body.Refresh();
                yield return null;
            }
            if (what == "suelta")
            {
                // A sixth of the shiver in: the string is back between the tips, still moving.
                bow.Apply(BowString.TwangSeconds / 6f);
                if (OffTheLine(bow) < StraightString) problems.Add("just let go, the string does not shiver");
                tiles.Add(Tile("primera persona suelta"));
                bow.Apply(BowString.TwangSeconds);
            }
            float off = OffTheLine(bow), miss = Vector3.Distance(bow.NockWorld, Player.Rig.Hand(0).position);
            Debug.Log($"[QA] bow first person {what}: string {off * 1000f:0.0} mm off the line, nock to hand {miss * 100f:0.0} cm, arrow {bow.ArrowShown}");
            if (drawn == 0 && off > StraightString) problems.Add($"first person {what}: the string is {off * 1000f:0.0} mm off straight");
            if (drawn >= 1 && miss > NockInHand) problems.Add($"first person: fully drawn, the string is {miss * 100f:0.0} cm from the hand");
            if (drawn > 0 != bow.ArrowShown) problems.Add($"first person {what}: arrow shown {bow.ArrowShown}");
            if (drawn >= 1)
            {
                // From the eye, the arrow's point lies by the crosshair.
                var eye = Player.View.transform;
                var point = eye.InverseTransformPoint(bow.NockWorld + bow.ArrowAim * BowString.ArrowLength);
                float aside = Vector3.Angle(point, Vector3.forward);
                Debug.Log($"[QA] bow first person: arrow's point {aside:0.0} degrees off the crosshair, hand {eye.InverseTransformPoint(Player.Rig.Hand(0).position)}, rest {eye.InverseTransformPoint(bow.ArrowRestWorld)}");
                if (aside > MaxPointOffCrosshair) problems.Add($"first person: the arrow's point is {aside:0} degrees off the crosshair");
                // The arrow reads long on the screen: the part of it inside the picture, in picture heights.
                var view = Player.View;
                Vector3 PointAt(float u) => view.WorldToViewportPoint(bow.NockWorld + bow.ArrowAim * BowString.ArrowLength * u);
                float seen = 0;
                const int Steps = 60;
                for (int i = 0; i < Steps; i++)
                {
                    Vector3 a = PointAt(i / (float)Steps), b = PointAt((i + 1) / (float)Steps);
                    bool inside = a.z > 0 && b.z > 0 && a.x >= 0 && a.x <= 1 && a.y >= 0 && a.y <= 1 && b.x >= 0 && b.x <= 1 && b.y >= 0 && b.y <= 1;
                    if (inside) seen += new Vector2((b.x - a.x) * W / H, b.y - a.y).magnitude;
                }
                Debug.Log($"[QA] bow first person: arrow {seen:0.00} of the picture's height, hands short R {Player.Body.ReachMiss(0):0.000} L {Player.Body.ReachMiss(1):0.000} m");
                if (seen < MinArrowOnScreen) problems.Add($"first person: the arrow takes {seen:0.00} of the picture's height");
            }
            if (what != "suelta") tiles.Add(Tile($"primera persona {what}"));
        }
        // Out of arrows: the string still comes back (a pose), nothing on it.
        ArenaBootstrap.BossGear.RemoveResourceUnits("flecha_madera", 20);
        Player.PoseForDraw(1f);
        yield return null;
        if (bow.ArrowShown) problems.Add("an arrow is nocked with the quiver empty");

        // An archer of the duels and the companies, from her side.
        var root = new GameObject("Arquera");
        root.transform.position = Player.transform.position + new Vector3(0, 60, 0);
        var archer = AdventurerFigure.CreateFighter(root.transform, Attire.Marksman, 7, Player.Loadout.Main, null);
        archer.FaceNow(0);
        yield return null;
        var theirs = archer.BowString;
        var at = root.transform.position;
        foreach (var (what, drawn) in moments)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                archer.DrawBow(what == "reposo" ? (Vector3?)null : at + Vector3.forward * 5f, drawn, true);
                archer.Tick(0, at + Vector3.forward * 5f, false);
                archer.SnapBow();
                yield return null;
            }
            if (what == "suelta") theirs.Apply(BowString.TwangSeconds / 6f);
            var shot = Render($"arquera {what}", at + new Vector3(2.6f, 0.45f, 0.25f), Quaternion.LookRotation(new Vector3(-2.6f, -0.1f, 0f)), 30, W, H, 0.05f);
            if (what == "suelta") theirs.Apply(BowString.TwangSeconds);
            float off = OffTheLine(theirs), miss = Vector3.Distance(theirs.NockWorld, archer.FistWorld(archer.BowDrawHand));
            Debug.Log($"[QA] bow third person {what}: string {off * 1000f:0.0} mm off the line, nock to hand {miss * 100f:0.0} cm");
            if (drawn == 0 && off > StraightString) problems.Add($"third person {what}: the string is {off * 1000f:0.0} mm off straight");
            if (drawn >= 1 && miss > NockInHand) problems.Add($"third person: fully drawn, the string is {miss * 100f:0.0} cm from the hand");
            if (drawn >= 1)
            {
                float aside = Vector3.Angle(theirs.ArrowAim, root.transform.forward);
                Debug.Log($"[QA] bow third person: arrow {aside:0.0} degrees off her front");
                if (aside > MaxArrowOffAim) problems.Add($"third person: the arrow points {aside:0} degrees off her front");
            }
            tiles.Add(shot);
        }
        Object.Destroy(root);
        Player.enabled = true;
        Time.timeScale = 1;
        Sheet(Path.Combine(WeaponFolder, "arco_tensado.jpg"), tiles, 4);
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
