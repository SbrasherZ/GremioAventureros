using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

// Pictures of the game to show to a streamer, in docs/galeria/demo: the guild and its square on a warm afternoon with
// thirty adventurers coming and going, the Boss's own view from behind the counter with a queue, and the town from afar.
// The scene, the light, the figures, their walk, name tags, plants and post-processing are the game's own: the test only
// writes the save, sends the adventurers on their way and places the camera. It is an enabled main camera, so whatever the
// game draws each frame for the player (GreeneryField) is in the picture.
public partial class DemoShotGalleryTests : GuildSceneFixture
{
    const int Width = 1920, Height = 1080;
    const int AdventurerCount = 30, HomeCount = 26;
    const int SummerDay = CalendarRules.DaysPerMonth + 1; // the deepest blue overhead (SkyPainter)
    const double AfternoonHour = 18.0, CounterHour = 14;
    const float CloudCover = 0.12f;
    const int FrameCount = 90, FramesPerSecond = 30;
    const int MeasuredFrames = 240;

    static readonly Vector3 SquareFrom = new Vector3(-6.5f, 3.4f, -23f), SquareAt = new Vector3(3f, 1.9f, -6f);
    static readonly Vector3 TownFrom = new Vector3(5f, 9f, -76f), TownAt = new Vector3(-1f, -1f, -14f);
    const float SquareFov = 50f, TownFov = 30f;
    const float CrowdSeconds = 1.6f;
    const float CounterSideStep = 1.6f, CounterBackStep = 1.0f;

    // The guild's adventurers wear the school uniform and, the Knights here, a full plate set: a guild shows both.
    static readonly Dictionary<string, (AdventurerClass cls, WeaponFamily weapon)> Uniformed = new Dictionary<string, (AdventurerClass, WeaponFamily)>
    {
        ["Ana"] = (AdventurerClass.Marksman, WeaponFamily.Bow), ["Haruto"] = (AdventurerClass.Sorcerer, WeaponFamily.Staff),
        ["Freya"] = (AdventurerClass.Marksman, WeaponFamily.Bow), ["Sakura"] = (AdventurerClass.Warrior, WeaponFamily.Katana),
        ["Rosalia"] = (AdventurerClass.Healer, WeaponFamily.HolySymbol),
    };
    static readonly HashSet<string> Knights = new HashSet<string> { "Aldric", "Elise", "Yuki", "Bram", "Leo", "Hugo", "Lyra", "Dorian" };
    static readonly (AdventurerClass cls, WeaponFamily weapon)[] UniformRoles =
    {
        (AdventurerClass.Warrior, WeaponFamily.Katana), (AdventurerClass.Marksman, WeaponFamily.Bow), (AdventurerClass.Sorcerer, WeaponFamily.Staff),
        (AdventurerClass.Warrior, WeaponFamily.Axe), (AdventurerClass.Healer, WeaponFamily.HolySymbol),
    };
    static readonly WeaponFamily[] KnightWeapons = { WeaponFamily.Sword, WeaponFamily.Axe, WeaponFamily.Spear, WeaponFamily.Mace, WeaponFamily.Sword };
    static readonly int[] EmptyPlots = { 9, 10 }; // their houses would throw the square into shade at sunset
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "demo"));
    static readonly string GroundFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "town_ground"));
    static readonly string SequenceFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "demo_plaza"));

    static readonly string[] Names =
    {
        "Aldric", "Mira", "Tobias", "Sen", "Kaede", "Haruto", "Lyra", "Dorian", "Yuki", "Bram", "Elise", "Rosalia", "Ana", "Bruno", "Selene",
        "Kenji", "Iris", "Marco", "Nadia", "Oskar", "Freya", "Leo", "Vera", "Hugo", "Sakura", "Emil", "Petra", "Tomas", "Noa", "Gael",
    };

    readonly List<string> problems = new List<string>();
    Camera shotCam;
    RenderTexture target;

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureTheSquareAndTheTown()
    {
        yield return BootTown();
        PlaceCamera(SquareFrom, SquareAt, SquareFov);
        StageTheSquare();
        yield return SettleCloth();
        yield return new WaitForSeconds(CrowdSeconds);
        Save("gremio_plaza");

        yield return RecordSequence();

        PlaceCamera(TownFrom, TownAt, TownFov);
        StageTheTown();
        yield return SettleCloth();
        yield return new WaitForSeconds(CrowdSeconds);
        Save("gremio_lejos");
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // The painted floor and its plants from where a player sees them, for review by eye, in Logs/screenshots/town_ground.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureTheGround()
    {
        yield return BootTown();
        Game.Guild.DayTime = Guild.TimeAt(14);
        Directory.CreateDirectory(GroundFolder);
        var plot = Territory.Plots.First(p => !p.Occupied && p.Band == 1);
        Vector3 facing = plot.FacingDirection, front = plot.Center + facing * Territory.LotHalf, side = Vector3.Cross(Vector3.up, facing);
        float rim = (float)TownTuning.PlazaRadius;
        var views = new (string name, Vector3 from, Vector3 at)[]
        {
            ("parcela_libre", front + facing * 5f + side * 5f + Vector3.up * 1.7f, plot.Center),
            ("calle", front + facing * 4f + Vector3.up * 1.7f, front + facing * 4f + side * 30f + Vector3.up * 0.5f),
            ("borde_plaza", new Vector3(rim * 0.6f, 1.7f, -rim * 0.6f), new Vector3(rim * 0.95f, 0f, -rim * 0.75f)),
            ("avenida", new Vector3(3f, 1.7f, -rim + 4f), new Vector3(-3f, 0.8f, -rim - 40f)),
            ("limite", new Vector3(Territory.BoundaryRadius * 0.8f, 1.7f, Territory.BoundaryRadius * 0.4f), new Vector3(Territory.BoundaryRadius * 1.3f, 2f, Territory.BoundaryRadius * 0.7f)),
            ("campamento", new Vector3(-20f, 2f, -150f), new Vector3(-30f, 1f, -220f)),
            ("suelo_de_cerca", front + facing * 2f + Vector3.up * 1.7f, front - facing * 1f),
            ("cenital", new Vector3(0f, 160f, -120f), new Vector3(0f, 0f, -20f)),
            ("cenital_lejos", new Vector3(120f, 240f, -330f), new Vector3(0f, 0f, 0f)),
        };
        foreach (var v in views)
        {
            PlaceCamera(v.from, v.at, 60f);
            yield return new WaitForSeconds(0.3f);
            Save(v.name, GroundFolder);
        }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // The same view of the square with the flat floor the town had (the fallback without the scans) and with the painted one.
    [UnityTest, Timeout(600000)]
    public IEnumerator MeasureTheSquare([Values(true, false)] bool flat)
    {
        if (flat)
        {
            SetStatic(typeof(OutdoorSurfaces), "looked", true);
            SetStatic(typeof(OutdoorSurfaces), "groundShader", null);
            _ = Greenery.Ready; // loaded, then denied
            SetStatic(typeof(Greenery), "ready", false);
        }
        yield return BootTown();
        Assert.AreNotEqual(flat, Territory.PaintsGround, "the floor the test asked for");
        PlaceCamera(SquareFrom, SquareAt, SquareFov);
        StageTheSquare();
        yield return SettleCloth();
        yield return new WaitForSeconds(2.5f);
        yield return LogBandOpening(flat);
        var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
        var times = new List<float>();
        for (int i = 0; i < MeasuredFrames; i++)
        {
            RenderTexture.active = target; // waits for the GPU
            pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            RenderTexture.active = null;
            yield return null;
            times.Add(Time.unscaledDeltaTime * 1000f);
        }
        times.Sort();
        Debug.Log($"[QA] demo square, {(flat ? "flat floor, no plants" : "painted floor and plants")}: median {times[times.Count / 2]:0.0} ms, "
            + $"95 % {times[times.Count * 95 / 100]:0.0} ms over {MeasuredFrames} frames at {Width}x{Height}, "
            + $"{Npcs().Count(n => n.GetComponent<AdventurerFigure>().Visible)} adventurers, greenery "
            + string.Join(" + ", Object.FindObjectsByType<GreeneryField>().Select(f => $"{f.LastInstances} of {f.InstanceCount} in {f.LastDrawCalls} calls, {f.LastTriangles} triangles")));
        Object.Destroy(pixel);
    }

    // What opening the next band of plots costs on the main thread, as Territory does it.
    IEnumerator LogBandOpening(bool flat)
    {
        typeof(Territory).GetProperty("OpenBands").GetSetMethod(true).Invoke(Territory, new object[] { TownTuning.MaxBands });
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Call(Territory, "RebuildOpenBandTown");
        double first = watch.Elapsed.TotalMilliseconds;
        float usual = Time.unscaledDeltaTime, worst = 0f;
        int frames = 0;
        string slow = "";
        var pending = typeof(Territory).GetField("dressing", BindingFlags.Instance | BindingFlags.NonPublic);
        yield return null; // the frame of the opening itself
        while (pending.GetValue(Territory) != null && frames < 600)
        {
            yield return null;
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (Time.unscaledDeltaTime > 0.05f) slow += $" #{frames} {Time.unscaledDeltaTime * 1000f:0}";
            frames++;
        }
        Debug.Log($"[QA] demo opening a band, {(flat ? "flat floor" : "painted floor")}: {first:0} ms at once, then {frames} frames, the worst {worst * 1000f:0} ms (usual {usual * 1000f:0} ms); over 50 ms:{slow}");
    }

    static void SetStatic(System.Type type, string field, object value) =>
        type.GetField(field, BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, value);

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureTheCounter()
    {
        yield return StageTheCounter();
        // Behind the counter, a step to the side of the queue and looking along it.
        var stand = new Vector3(GuildHall.BossCounterSpotX - CounterSideStep, 1.1f, GuildHall.Counter.z + CounterBackStep);
        PutBossAt(stand);
        var eye = EyeCamera();
        yield return new WaitForSeconds(0.5f);
        var from = eye.transform.position;
        PlaceCamera(from, new Vector3(GuildHall.BossCounterSpotX + 0.6f, from.y - 0.35f, GuildHall.WaitingSpot(2).z), eye.fieldOfView);
        yield return new WaitForSeconds(1f);
        Save("gremio_mostrador");
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // ---------- Trailer clips (Logs/trailer/<clip>/f0001.png..., encoded by herramientas/blender/trailer_montaje.py) ----------

    static readonly string TrailerFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "trailer"));
    const float TrailerSeconds = 6f;

    [UnityTest, Timeout(900000)]
    public IEnumerator RecordTrailerTown()
    {
        walkersOnly = true;
        yield return BootTown();
        FullDetailEverywhere();
        // The town from afar, closing in down the avenue towards the guild.
        PlaceCamera(TownFrom, TownAt, TownFov);
        StageTheTown();
        yield return SettleCloth();
        yield return new WaitForSeconds(CrowdSeconds);
        // Prevent Unity Cloth (including inactive LOD cloths) from stretching into long ribbons across the plaza.
        foreach (var c in Object.FindObjectsByType<Cloth>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c) Object.Destroy(c);
        if (shotCam) shotCam.enabled = false;
        var townTo = new Vector3(2f, 4.5f, -58f);
        yield return Record("1_pueblo", t => PlaceCamera(Vector3.Lerp(TownFrom, townTo, t), Vector3.Lerp(TownAt, new Vector3(0f, 2f, -10f), t), Mathf.Lerp(TownFov, 45f, t)));

        // The square, sliding sideways past the crowd.
        PlaceCamera(SquareFrom, SquareAt, SquareFov);
        StageTheSquare();
        yield return SettleCloth();
        yield return new WaitForSeconds(CrowdSeconds);
        foreach (var c in Object.FindObjectsByType<Cloth>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c) Object.Destroy(c);
        var slide = new Vector3(5f, 0f, 1.5f);
        yield return Record("2_plaza", t => PlaceCamera(SquareFrom - slide * 0.5f + slide * t, SquareAt + slide * 0.3f * t, SquareFov));
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    [UnityTest, Timeout(900000)]
    public IEnumerator RecordTrailerCounter()
    {
        walkersOnly = true;
        yield return StageTheCounter();
        FullDetailEverywhere();
        var stand = new Vector3(GuildHall.BossCounterSpotX - CounterSideStep, 1.1f, GuildHall.Counter.z + CounterBackStep);
        PutBossAt(stand);
        var eye = EyeCamera();
        yield return new WaitForSeconds(0.5f);
        var from = eye.transform.position;
        // The Boss's eye turning slowly from the hall to the queue.
        Vector3 hall = new Vector3(GuildHall.BossCounterSpotX - 4f, from.y - 0.2f, GuildHall.WaitingSpot(3).z);
        Vector3 queue = new Vector3(GuildHall.BossCounterSpotX + 0.6f, from.y - 0.35f, GuildHall.WaitingSpot(2).z);
        yield return Record("3_mostrador", t => PlaceCamera(from, Vector3.Lerp(hall, queue, t), eye.fieldOfView));
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // The town from above, empty at first, houses and shops going up one by one (Territory.SyncTown, as when the guild sells plots).
    [UnityTest, Timeout(900000)]
    public IEnumerator RecordTrailerGrowth()
    {
        const float Seconds = 8f;
        const int Every = 8; // frames between two new houses
        yield return BootTown(0);
        Game.Guild.DayTime = Guild.TimeAt(15);
        HomeStage[] stages = { HomeStage.Cottage, HomeStage.House, HomeStage.Manor, HomeStage.House };
        int added = 0, frame = 0;
        Vector3 from0 = new Vector3(70f, 120f, -160f), from1 = new Vector3(-25f, 75f, -115f), at = new Vector3(0f, 0f, -15f);
        PlaceCamera(from0, at, 50f);
        yield return new WaitForSeconds(1f);
        yield return Record("7_pueblo_crece", t =>
        {
            PlaceCamera(Vector3.Lerp(from0, from1, t), at, 50f);
            if (frame++ % Every != Every - 1) return;
            if (EmptyPlots.Contains(added)) added++;
            if (added >= HomeCount) return;
            var owner = Game.Guild.Adventurers[added % Game.Guild.Adventurers.Count];
            bool shop = added % 4 == 3;
            Game.Guild.Homes.Add(new Home { Owner = owner, Plot = added, Stage = stages[added % stages.Length], Seed = 3000 + 101 * added, IsShop = shop, Trade = (Trade)(added % 5) });
            Territory.SyncTown(Game.Guild);
            added++;
        }, Seconds);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // Trailer clips: no far meshes. Crossing AdventurerNpc.DetailMetres (12 m) swaps a figure's pieces to their far meshes and
    // stops or restarts its Cloth, which reads as a one-frame jerk on everyone walking near that distance as the camera moves.
    static void FullDetailEverywhere()
    {
        GameSettings.FigureDetailForTest = false; // under test that means full detail at any distance
        AdventurerNpc.RefreshAllDistances();
    }

    IEnumerator Record(string clip, System.Action<float> move, float seconds = TrailerSeconds)
    {
        string folder = Path.Combine(TrailerFolder, clip);
        Directory.CreateDirectory(folder);
        foreach (var old in Directory.GetFiles(folder, "f*.png")) File.Delete(old); // the folder itself may be open elsewhere
        int frames = Mathf.RoundToInt(seconds * FramesPerSecond);
        Time.captureFramerate = FramesPerSecond;
        for (int i = 0; i < frames; i++)
        {
            move(Mathf.SmoothStep(0f, 1f, i / (frames - 1f)));
            yield return null;
            var image = Read();
            File.WriteAllBytes(Path.Combine(folder, $"f{i + 1:0000}.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
        Time.captureFramerate = 0;
    }

    IEnumerator StageTheCounter()
    {
        yield return BootTown();
        Game.Guild.DayTime = Guild.TimeAt(CounterHour);
        PutBossAt(AtCounter);
        string[] queue = { "Rosalia", "Elise", "Haruto", "Bram", "Freya" };
        for (int i = 0; i < queue.Length; i++)
        {
            var spot = GuildHall.WaitingSpot(i);
            spot += new Vector3(-0.4f * i, 0f, -0.7f * i); // a looser line than the game's, so each one shows
            var npc = Npc(queue[i], spot.x, spot.z, false);
            npc.Wait(spot);
            Face(npc, spot + Vector3.forward);
        }
        // The rest of the hall: a few standing about, everyone else out on the square.
        var counter = GuildHall.Counter;
        Talk("Dorian", "Hugo", counter.x - 3.2f, counter.z - 7f, 30f);
        Stand("Sakura", GuildHall.MissionBoardSpot.x, GuildHall.MissionBoardSpot.z + 1.6f, GuildHall.HallBoard.transform.position.x, GuildHall.HallBoard.transform.position.z + 1.6f, false);
        Stand("Kaede", GuildHall.MissionBoardSpot.x, GuildHall.MissionBoardSpot.z, GuildHall.HallBoard.transform.position.x, GuildHall.HallBoard.transform.position.z, false);
        Walk("Ana", -0.5f, -2f, -0.5f, -30f);
        int outside = 0;
        foreach (var npc in Npcs().OrderBy(n => n.name))
        {
            if (queue.Contains(npc.name) || "Sakura Dorian Hugo Kaede Ana".Contains(npc.name)) continue;
            Stand(npc.name, -12f + outside % 8 * 3.2f, -13f - outside / 8 * 4f, 0f, -18f);
            outside++;
        }
        yield return SettleCloth();
        yield return new WaitForSeconds(2f);
    }

    [TearDown]
    public void DropCamera()
    {
        SetStatic(typeof(OutdoorSurfaces), "looked", false); // MeasureTheSquare denies the scans: look again
        SetStatic(typeof(Greenery), "loaded", false);
        Time.captureFramerate = 0;
        walkersOnly = false;
        GameSettings.FigureDetailForTest = false;
#if UNITY_EDITOR
        UnityEditor.ShaderUtil.allowAsyncCompilation = true;
#endif
        if (shotCam) Object.Destroy(shotCam.gameObject);
        if (target) target.Release();
        shotCam = null;
        target = null;
    }

    // ---------- The scene ----------

    static (AdventurerClass cls, WeaponFamily weapon) Role(string name, int i)
    {
        if (Knights.Contains(name)) return (AdventurerClass.Knight, KnightWeapons[i % KnightWeapons.Length]);
        return Uniformed.TryGetValue(name, out var fixedRole) ? fixedRole : UniformRoles[i % UniformRoles.Length];
    }

    IEnumerator BootTown(int homeCount = HomeCount)
    {
        problems.Clear();
        GameSettings.FigureDetailForTest = true; // as a player sees and pays for the figures
        Directory.CreateDirectory(Folder);
        var save = ScreenshotTests.FurnishedSave(7);
        save.Adventurers = Names.Take(AdventurerCount).Select((n, i) => new AdventurerData
        {
            Name = n,
            Gender = NameGen.StartingGender(n) ?? NameGen.GuessGender(n),
            Class = Role(n, i).cls,
            Rank = (Rank)(i % 4),
            Level = Adventurer.MinLevel((Rank)(i % 4)) + 1,
            Hunger = NeedsTuning.Full, Thirst = NeedsTuning.Full, Social = NeedsTuning.Full, Bread = 3, Water = 3,
            ViewerId = i % 3 == 0 ? n.ToLowerInvariant() : null,
            Weapon = new WeaponData { Family = Role(n, i).weapon, BlueprintSeed = 900 + 13 * i, ValueSeed = 7 + i, Rarity = (Rarity)(i % 4) },
            Armour = Knights.Contains(n) ? TestArmour.PlateData() : null, // the worst case: full plate on every Knight
            OffHand = Knights.Contains(n) && i % KnightWeapons.Length == 0 ? new WeaponData { Family = WeaponFamily.Shield, BlueprintSeed = 400 + i, Rarity = (Rarity)(i % 3) } : null,
        }).ToList();
        HomeStage[] stages = { HomeStage.House, HomeStage.Cottage, HomeStage.Manor, HomeStage.Cottage, HomeStage.House };
        save.Homes = Enumerable.Range(0, homeCount).Where(i => !EmptyPlots.Contains(i))
            .Select(i => new HomeData { Owner = i, Plot = i, Stage = stages[i % stages.Length], Seed = 3000 + 101 * i, Building = i == 0 }).ToList();
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        Game.Guild.DayTime = Guild.TimeAt(AfternoonHour); // the first day: the Crown has posted its contracts on the board
        Game.Guild.Day = SummerDay;
        Game.Guild.WeatherToday = new WeatherDay { Cover = CloudCover };
        Assert.AreEqual(AdventurerCount, Npcs().Length, "every adventurer of the save must be in the scene");
        for (int i = 0; i < 10; i++) yield return null; // houses and figures finish building over a few frames

        WithPlayerGraphics(GraphicsApplier.ApplyAll);
#if UNITY_EDITOR
        UnityEditor.ShaderUtil.allowAsyncCompilation = false; // nothing left undrawn while its shader compiles
#endif
        Debug.Log($"[QA] demo: graphics {GameSettings.GraphicsLevel}, weather {Game.Guild.Weather}, season {Game.Guild.Season}");
    }

    // The player's own graphics settings and post-processing, which a test run leaves off.
    static void WithPlayerGraphics(System.Action action)
    {
        var underTest = typeof(GameSettings).GetField("testRunner", BindingFlags.NonPublic | BindingFlags.Static);
        object was = underTest.GetValue(null);
        underTest.SetValue(null, false);
        try { action(); }
        finally { underTest.SetValue(null, was); }
    }

    static Camera EyeCamera() => GameObject.Find("Jefe").GetComponentInChildren<Camera>();

    void PlaceCamera(Vector3 from, Vector3 at, float fov)
    {
        if (!shotCam)
        {
            shotCam = new GameObject("QA demo camera").AddComponent<Camera>();
            shotCam.CopyFrom(EyeCamera());
            shotCam.enabled = true;
            shotCam.tag = "MainCamera"; // LODs, hair physics and plants follow the view being photographed
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            shotCam.targetTexture = target;
            WithPlayerGraphics(() => GraphicsApplier.SetGuildCamera(shotCam)); // post-processing on; the figures look at this one
            EyeCamera().enabled = false;
        }
        shotCam.fieldOfView = fov;
        shotCam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        AdventurerNpc.RefreshAllDistances();
    }

    // What each one does, with the game's own states: standing somewhere (held, as while a party gathers), talking in pairs, or
    // walking somewhere (far destinations are trotted to: GaitRules.Npc).
    static AdventurerNpc Npc(string name, float x, float z, bool outside = true)
    {
        var npc = Npcs().First(n => n.name == name);
        npc.CancelChat();
        npc.LeaveGathering(false);
        typeof(AdventurerNpc).GetProperty("InTown").GetSetMethod(true).Invoke(npc, new object[] { outside });
        npc.transform.position = new Vector3(x, 1f, z);
        return npc;
    }

    static void Stand(string name, float x, float z, float atX, float atZ, bool outside = true)
    {
        var npc = Npc(name, x, z, outside);
        npc.HoldForInvite(600f);
        Face(npc, new Vector3(atX, 1f, atZ));
    }

    // Trailer clips: walkers aim at most this far, so they walk (Gait.Npc trots past GaitTuning.FarMetres) and their armour
    // cloth, which stretches into sheets at a trot, stays whole on camera.
    static bool walkersOnly;
    const float TrailerWalkMetres = 20f;

    static void Walk(string name, float x, float z, float toX, float toZ)
    {
        // shortcut: a walking NPC's staff or spear flicks into a long brown sheet for a frame or two (game bug, see the
        // side-session note bug_tela_al_trotar.md); in trailer clips those stand until it is fixed.
        var weapon = Role(name, System.Array.IndexOf(Names, name)).weapon;
        if (walkersOnly && (Knights.Contains(name) || weapon == WeaponFamily.Staff || weapon == WeaponFamily.Spear)) { Stand(name, x, z, toX, toZ); return; }
        if (walkersOnly)
        {
            var leg = new Vector2(toX - x, toZ - z);
            if (leg.magnitude > TrailerWalkMetres) { leg = leg.normalized * TrailerWalkMetres; toX = x + leg.x; toZ = z + leg.y; }
        }
        var npc = Npc(name, x, z);
        typeof(AdventurerNpc).GetField("holdLeft", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(npc, 0f);
        Call(npc, "GoTo", AdventurerNpc.State.Returning, new Vector3(toX, 1f, toZ));
        Face(npc, new Vector3(toX, 1f, toZ));
    }

    static void Talk(string a, string b, float x, float z, float yaw)
    {
        var d = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * 0.55f;
        AdventurerNpc first = Npc(a, x - d.x, z - d.z), second = Npc(b, x + d.x, z + d.z);
        Call(first, "BeginChatMember", second, true, first.transform.position, 600f, ChatTone.Positive);
        Call(second, "BeginChatMember", first, false, second.transform.position, 600f, ChatTone.Positive);
        Face(first, second.transform.position);
        Face(second, first.transform.position);
    }

    static void Ring(float x, float z, params string[] names)
    {
        for (int i = 0; i < names.Length; i++)
        {
            float angle = 2f * Mathf.PI * i / names.Length + 0.4f;
            Stand(names[i], x + Mathf.Cos(angle) * AdventurerNpc.GatherRingRadius, z + Mathf.Sin(angle) * AdventurerNpc.GatherRingRadius, x, z);
        }
    }

    // The Boss in his own clothes, seen from outside as with the V key.
    void ShowBoss(Vector3 at, float yaw)
    {
        if (Game.Guild.PlayerLook == null)
        {
            Game.Guild.PlayerLook = new CharacterLook { Name = "Jefe" };
            Call(Game, "SpawnPlayerBody");
        }
        Set("thirdPerson", true);
        ((FirstPersonBody)typeof(GuildBootstrap).GetField("playerBody", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Game)).SetActive(false);
        PutBossAt(at);
        Boss.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        void Set(string field, object value) =>
            typeof(GuildBootstrap).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Game, value);
    }

    // Seen from SquareFrom: a pair talking in front, a ring of four, someone at the notices, the campfire and the well, and people
    // running and walking across.
    void StageTheSquare()
    {
        ShowBoss(new Vector3(-2.2f, 1.1f, -17.1f), 25f);
        Talk("Rosalia", "Aldric", -6.0f, -15.6f, 10f);
        Ring(1.4f, -14.6f, "Sakura", "Mira", "Dorian", "Elise");
        Stand("Haruto", 5.2f, -12.2f, 5.6f, -13.6f);
        Stand("Bram", 6.6f, -12.3f, 5.7f, -13.6f);
        Stand("Kaede", 2.8f, -11.0f, 4.0f, -10.6f);
        Stand("Tobias", 4.4f, -9.3f, 4.0f, -10.6f);
        Stand("Yuki", -4.0f, -11.2f, -5.5f, -11.4f);
        Stand("Lyra", -2.8f, -8.2f, -1.6f, -7.6f);
        Stand("Hugo", -1.6f, -7.6f, -2.8f, -8.2f);
        Walk("Ana", 6.5f, -16.5f, 12f, -9f);
        Stand("Freya", -0.4f, -19f, 1.4f, -14.6f);
        Walk("Leo", -2.2f, -5.5f, -1f, -70f);
        Walk("Emil", 1.5f, -6.5f, 40f, -2f);
        Walk("Vera", 12f, -16.5f, -0.5f, -6f);
        Walk("Nadia", 14f, -9f, -0.5f, -6f);
        Walk("Marco", 15f, -13f, -0.5f, -6f);
        Walk("Iris", 10.5f, -8f, 40f, 12f);
        Walk("Kenji", 12f, -5.5f, 40f, 14f);
        Talk("Petra", "Oskar", 12.5f, -11.5f, 40f);
        Walk("Bruno", 20f, -8f, 40f, -16f);
        Walk("Selene", 22f, -12f, 0f, -6f);
        Ring(19f, -4f, "Gael", "Noa", "Tomas");
        Stand("Sen", 8.0f, -10.2f, 4.0f, -10.6f);
    }

    // Seen from TownFrom: people on the avenue coming and going, groups on the square, others at the hall's door.
    void StageTheTown()
    {
        ShowBoss(new Vector3(1.6f, 1.1f, -53f), -4f);
        Walk("Ana", 5.6f, -54f, -0.5f, -6f);
        Walk("Freya", -2.2f, -51f, -0.5f, -6f);
        Walk("Haruto", -5f, -48f, -0.5f, -6f);
        Walk("Mira", 7.5f, -44f, 6f, -110f);
        Walk("Dorian", 0.5f, -43f, -1f, -110f);
        Walk("Elise", 3.6f, -41f, 3f, -110f);
        Walk("Marco", -7f, -42f, -5f, -110f);
        Talk("Rosalia", "Aldric", -8f, -39f, 20f);
        Ring(8f, -35f, "Sakura", "Lyra", "Hugo", "Kaede");
        Ring(-10f, -29f, "Petra", "Oskar", "Tobias");
        Stand("Yuki", 2.4f, -30f, 3.6f, -30f);
        Stand("Sen", 3.6f, -30f, 2.4f, -30f);
        Walk("Leo", -14f, -35f, 22f, -29f);
        Walk("Emil", 16f, -27f, -22f, -25f);
        Walk("Vera", -4f, -24f, -0.5f, -6f);
        Walk("Nadia", 10f, -22f, -0.5f, -6f);
        Walk("Iris", -17f, -22f, -0.5f, -6f);
        Walk("Kenji", 14f, -17f, -0.5f, -6f);
        Walk("Bruno", 4.5f, -17f, 4f, -110f);
        Walk("Selene", -1f, -11f, -2f, -110f);
        Walk("Gael", 13f, -43f, -16f, -39f);
        Walk("Noa", -20f, -28f, -0.5f, -6f);
        Walk("Tomas", 18f, -34f, -0.5f, -6f);
        Walk("Bram", -13f, -45f, 16f, -43f);
    }

    // Turned at once, and put on its stand-in for SettleCloth.
    static void Face(AdventurerNpc npc, Vector3 at)
    {
        var d = at - npc.transform.position;
        var figure = npc.GetComponent<AdventurerFigure>();
        figure.FaceNow(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
        figure.SetLod(true); // until SettleCloth
    }

    // Cloth still holds where a figure stood before it was moved by hand, and would stretch there: it starts over when the
    // figure comes back from its stand-in a few physics steps later.
    static IEnumerator SettleCloth()
    {
        for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
        yield return null;
        foreach (var npc in Npcs()) npc.GetComponent<AdventurerFigure>().SetLod(false);
    }

    static object Call(object o, string method, params object[] args) =>
        o.GetType().GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
            .First(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(o, args);

    // ---------- Pictures ----------

    // What the camera drew last frame.
    Texture2D Read()
    {
        if (shotCam && !shotCam.enabled) shotCam.Render();
        var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        RenderTexture.active = target;
        image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        return image;
    }

    void Save(string name, string folder = null)
    {
        var image = Read();
        var pixels = image.GetPixels32();
        if (pixels.All(p => p.Equals(pixels[0]))) problems.Add($"{name}: blank image");
        int magenta = pixels.Count(p => p.r > 230 && p.g < 30 && p.b > 230);
        if (magenta > pixels.Length / 200) problems.Add($"{name}: {magenta} magenta pixels (missing shader?)");
        File.WriteAllBytes(Path.Combine(folder ?? Folder, name + ".jpg"), image.EncodeToJPG(92));
        Object.Destroy(image);
    }

    IEnumerator RecordSequence()
    {
        if (Directory.Exists(SequenceFolder)) Directory.Delete(SequenceFolder, true);
        Directory.CreateDirectory(SequenceFolder);
        StageTheSquare();
        yield return SettleCloth();
        yield return new WaitForSeconds(1f);
        Time.captureFramerate = FramesPerSecond;
        yield return null;
        for (int i = 0; i < FrameCount; i++)
        {
            yield return null;
            var image = Read();
            File.WriteAllBytes(Path.Combine(SequenceFolder, $"plaza_{i:000}.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
        Time.captureFramerate = 0;
    }
}
