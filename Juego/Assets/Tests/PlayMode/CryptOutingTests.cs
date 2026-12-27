using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class CryptOutingTests
{
    ArenaBootstrap Arena;
    ArenaPlayer Player;
    Keyboard Keys;
    Mouse Pointer;
    InputSettings savedSettings, testSettings;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Time.timeScale = 1f;
        ArenaBootstrap.OutingUsesCave = true;
        ArenaBootstrap.CaveFullyLitForTest = false;
        ArenaBootstrap.ClearHandover();
        ArenaBootstrap.ResetForestTestZonesForTest();
        Random.InitState(20261127);
        savedSettings = InputSystem.settings;
        testSettings = Object.Instantiate(savedSettings);
        testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testSettings;
        Keys = InputSystem.AddDevice<Keyboard>();
        Pointer = InputSystem.AddDevice<Mouse>();
        Keys.MakeCurrent();
        Pointer.MakeCurrent();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        ArenaBootstrap.OutingUsesCave = true;
        ArenaBootstrap.CaveFullyLitForTest = false;
        ArenaBootstrap.ClearHandover();
        ArenaBootstrap.ResetForestTestZonesForTest();
        RenderSettings.fog = false;
        Time.timeScale = 1f;
        if (Arena) Object.Destroy(Arena.gameObject);
        foreach (var screen in Object.FindObjectsByType<LoadingScreen>())
            Object.Destroy(screen.gameObject);
        InputSystem.RemoveDevice(Keys);
        InputSystem.RemoveDevice(Pointer);
        InputSystem.settings = savedSettings;
        Object.Destroy(testSettings);
        yield return null;
    }

    IEnumerator BootCryptTestOuting(Rarity rarity, int seed)
    {
        var previous = Arena;
        ArenaBootstrap.StartCryptTestOuting(rarity, seed);
        yield return null;

        float until = Time.unscaledTime + 10f;
        while (true)
        {
            var current = Object.FindAnyObjectByType<ArenaBootstrap>();
            if (current && current != previous && current.InCrypt && current.Player && current.CryptRootForTest)
            {
                Arena = current;
                break;
            }
            if (Time.unscaledTime > until)
                Assert.Fail($"timed out waiting for crypt outing ({rarity}, seed {seed}) to boot");
            yield return null;
        }
        yield return null;
        Player = Arena.Player;
        Player.Sheath.DrawNow(); // as ArenaFixture: the fight is tested with the weapon in hand
        Arena.Fx.HitStopEnabled = false;
        Arena.StayInArenaOnReturnForTest = true;
    }

    IEnumerator BootForestTestOuting(int seed)
    {
        var previous = Arena;
        ArenaBootstrap.StartForestTestOuting(seed);
        yield return null;

        float until = Time.unscaledTime + 10f;
        while (true)
        {
            var current = Object.FindAnyObjectByType<ArenaBootstrap>();
            if (current && current != previous && current.InForestOuting && current.Player && current.ForestRootForTest)
            {
                Arena = current;
                break;
            }
            if (Time.unscaledTime > until)
                Assert.Fail($"timed out waiting for forest outing (seed {seed}) to boot");
            yield return null;
        }
        yield return null;
        Player = Arena.Player;
        Player.Sheath.DrawNow(); // as ArenaFixture: the fight is tested with the weapon in hand
        Arena.Fx.HitStopEnabled = false;
        Arena.StayInArenaOnReturnForTest = true;
    }

    static bool IsWalkable(CaveMap nav, Vector3 pos)
    {
        var (cx, cz) = nav.WorldToCell(pos.x, pos.z);
        return nav.Walkable(cx, cz);
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static int FindOldCryptForestSeed(bool requireSecretCrypt)
    {
        var lib = ArenaBootstrap.GetErrandLibrary();
        for (int seed = 1; seed <= 2000; seed++)
        {
            var probe = ArenaBootstrap.BuildForestTestOuting(seed, new List<ErrandZone>());
            var errand = probe?.Errand;
            if (errand == null) continue;
            if (errand.Enemies == null || errand.Enemies.Sum(g => g.Count) == 0) continue;
            if (errand.Goals == null || !errand.Goals.Any(g => g.Kind == ErrandGoalKind.Bring)) continue;

            var errandMap = lib.FindMap(errand.Zone?.MapId ?? errand.MapId);
            bool hasFort = errandMap?.Provides != null
                && errandMap.Provides.Any(t => string.Equals(t, "fort", StringComparison.OrdinalIgnoreCase));
            int zoneSeed = errand.Zone != null ? errand.Zone.Seed : errand.Seed;
            if (SiteCatalog.PickLairSite(zoneSeed, hasFort, null) != LairSiteKind.OldCrypt) continue;
            if (requireSecretCrypt && CryptTuning.RollRarityFromSeed(zoneSeed) < Rarity.Epic) continue;
            return seed;
        }
        if (requireSecretCrypt) return FindOldCryptForestSeed(requireSecretCrypt: false);
        Assert.Fail("no forest test seed produced an OldCrypt lair with enemies and pickups");
        return 1;
    }

    [UnityTest]
    public IEnumerator EnterCryptOfEachRaritySpawnsPartyAtStairsAndLeavesCleanly()
    {
        Rarity[] rarities =
        {
            Rarity.Common,
            Rarity.Uncommon,
            Rarity.Rare,
            Rarity.Epic,
            Rarity.Legendary,
        };

        for (int r = 0; r < rarities.Length; r++)
        {
            var rarity = rarities[r];
            int seed = 1000 + r * CryptGameTuning.TestCryptSeedStep;
            yield return BootCryptTestOuting(rarity, seed);

            Assert.IsTrue(Arena.InCrypt, $"{rarity}: Arena.InCrypt must be true");
            Assert.IsNotNull(Arena.CryptMap, $"{rarity}: CryptMap must be created");
            Assert.AreEqual(rarity, Arena.CryptMap.Rarity, $"{rarity}: CryptMap rarity matches request");
            Assert.AreSame(Arena.CryptMap.Nav, Arena.Cave, $"{rarity}: Arena.Cave must equal CryptMap.Nav");
            Assert.IsNotNull(Arena.CryptRootForTest, $"{rarity}: crypt root visual must exist");
            Assert.LessOrEqual(Arena.CryptBrazierLightCountForTest, CryptGameTuning.MaxBrazierLights,
                $"{rarity}: brazier lights stay within cap");

            Assert.IsTrue(IsWalkable(Arena.Cave, Player.transform.position),
                $"{rarity}: player stands on a walkable cell");
            Assert.LessOrEqual(FlatDistance(Player.transform.position, Arena.CryptStairsWorld), 2.5f,
                $"{rarity}: player stands at the crypt stairs");

            Assert.Greater(Arena.Party.Length, 0, $"{rarity}: companions spawned");
            foreach (var ally in Arena.Party)
            {
                if (!ally || !ally.Alive) continue;
                Assert.IsTrue(IsWalkable(Arena.Cave, ally.transform.position),
                    $"{rarity}: companion {ally.Name} stands on a walkable cell");
                Assert.LessOrEqual(FlatDistance(ally.transform.position, Arena.CryptStairsWorld), 4.5f,
                    $"{rarity}: companion {ally.Name} starts near the stairs");
            }

            Assert.IsTrue(Arena.PlayerTorchLit, $"{rarity}: torch starts lit in the dark crypt");
            Arena.TogglePlayerTorch();
            Assert.IsFalse(Arena.PlayerTorchLit, $"{rarity}: torch toggles off");
            Arena.TogglePlayerTorch();
            Assert.IsTrue(Arena.PlayerTorchLit, $"{rarity}: torch toggles back on");

            Assert.IsTrue(Arena.ExitCryptForTest(), $"{rarity}: leaving standalone crypt succeeds");
            yield return null;
            Assert.IsFalse(Arena.InCrypt, $"{rarity}: Arena.InCrypt is false after leaving");
            Assert.IsNull(Arena.CryptMap, $"{rarity}: CryptMap cleared after leaving");
            Assert.IsNull(Arena.CryptRootForTest, $"{rarity}: crypt root destroyed after leaving");
        }
    }

    [UnityTest]
    public IEnumerator SecretDoorOpensBecomesWalkableAndRemovesWallVisual()
    {
        yield return BootCryptTestOuting(Rarity.Epic, 20261127);

        var nav = Arena.CryptMap.Nav;
        Assert.Greater(nav.SecretDoors.Count, 0, "Epic crypt must contain at least one secret door");

        var door = nav.SecretDoors[0];
        Assert.IsFalse(door.IsOpen, "secret door starts closed");
        Assert.Greater(door.Cells.Count, 0, "secret door has wall cells");
        foreach (var (x, z) in door.Cells)
            Assert.IsFalse(nav.Walkable(x, z), $"secret door cell ({x},{z}) starts blocked");
        Assert.IsNotNull(Arena.CryptSecretDoorVisualsForTest[0], "closed secret door has a wall visual");

        Assert.IsTrue(Arena.OpenSecretForTest(0), "OpenSecretForTest opens the secret door");
        yield return null;

        Assert.IsTrue(door.IsOpen, "secret door is marked open");
        foreach (var (x, z) in door.Cells)
        {
            Assert.IsTrue(nav.Walkable(x, z), $"secret door cell ({x},{z}) is now walkable");
            Assert.AreEqual(CryptGround.Door, Arena.CryptMap.At(x, z), $"secret door cell ({x},{z}) ground updated to Door");
        }
        Assert.IsNull(Arena.CryptSecretDoorVisualsForTest[0], "secret door wall visual is removed");

        var secretRoom = Arena.CryptMap.RoomById(door.ChamberId);
        Assert.IsNotNull(secretRoom, "secret room exists");
        var flow = new CaveFlow(nav, Arena.CryptMap.Stairs.X, Arena.CryptMap.Stairs.Z, nav.Width * nav.Height);
        Assert.Greater(flow.DistanceAt(secretRoom.CenterX, secretRoom.CenterZ), 0,
            "secret room is reachable from the stairs after opening the door");
    }

    [UnityTest]
    public IEnumerator ForestOldCryptDescentAndAscentPreservesEnemiesPickupsAndReopenedSecrets()
    {
        int seed = FindOldCryptForestSeed(requireSecretCrypt: true);
        ArenaBootstrap.ResetForestTestZonesForTest();
        yield return BootForestTestOuting(seed);

        Assert.IsTrue(Arena.InForestOuting, "starts in forest outing");
        Assert.AreEqual(LairSiteKind.OldCrypt, Arena.ForestMap.LairSite, "forest lair is OldCrypt");
        Assert.IsTrue(Arena.HasForestCryptEntrance, "mausoleum crypt entrance detected");
        Assert.Greater(Arena.ForestRun.Pickups.Count, 0, "forest errand has pickups");

        // Collect one pickup before descending.
        Assert.IsTrue(Arena.TakeForestPickupForTest(0), "collecting first pickup succeeds");
        var takenBefore = Arena.ForestRun.Pickups.Select(p => p.Taken).ToArray();
        Assert.IsTrue(takenBefore[0], "pickup 0 marked taken");

        // Record living hostile enemies and their exact positions.
        Arena.Spectate = true;
        var hostilesBefore = Arena.Enemies.Where(e => e && !e.Ally && e.Alive).ToList();
        Assert.Greater(hostilesBefore.Count, 0, "forest has living hostiles before descending");
        var positionsBefore = new Dictionary<ArenaEnemy, Vector3>(hostilesBefore.Count);
        foreach (var e in hostilesBefore)
        {
            e.Passive = true;
            positionsBefore[e] = e.transform.position;
        }

        // Descend into the crypt from the mausoleum door.
        Player.PlaceAt(Arena.Clamp(Arena.ForestMausoleumDoorWorld, ArenaPlayer.Radius), Player.Yaw);
        Assert.IsTrue(Arena.EnterForestCryptForTest(), "descending into forest crypt succeeds");
        yield return null;

        Assert.IsTrue(Arena.InCrypt, "now inside the crypt");
        Assert.IsFalse(Arena.InForestOuting, "forest outing is suspended while underground");
        Assert.IsTrue(Arena.HasSuspendedForest, "forest is kept suspended");
        Assert.IsNotNull(Arena.ForestRootForTest, "forest root is kept (not destroyed)");
        Assert.IsFalse(Arena.ForestRootForTest.activeSelf, "forest root is hidden while underground");
        Assert.AreSame(Arena.CryptMap.Nav, Arena.Cave, "Cave points to CryptMap.Nav underground");

        int zoneSeed = Arena.ActiveOuting.Errand.Zone != null
            ? Arena.ActiveOuting.Errand.Zone.Seed
            : Arena.ActiveOuting.Errand.Seed;
        Assert.AreEqual(CryptTuning.RollRarityFromSeed(zoneSeed), Arena.CryptMap.Rarity,
            "crypt rarity comes deterministically from the zone seed");
        int firstCryptSeed = Arena.CryptMap.Seed;

        Assert.IsTrue(IsWalkable(Arena.Cave, Player.transform.position), "player stands on walkable crypt stairs");
        foreach (var ally in Arena.Party)
            if (ally && ally.Alive)
                Assert.IsTrue(IsWalkable(Arena.Cave, ally.transform.position),
                    $"companion {ally.Name} stands on walkable crypt cell");

        // The forest stays loaded underground: crypt sight must read the crypt walls, not the forest.
        var from = Player.transform.position;
        for (int z = 0; z < Arena.Cave.Height; z++)
            for (int x = 0; x < Arena.Cave.Width; x++)
            {
                var (wx, wz) = Arena.Cave.CellToWorld(x, z);
                var to = new Vector3(wx, 0f, wz);
                Assert.AreEqual(Arena.HasClearSight(from, to), Arena.CanSpot(from, to), $"crypt sight at {x},{z}");
            }

        bool hadSecret = Arena.CryptMap.Nav.SecretDoors.Count > 0;
        if (hadSecret)
        {
            Assert.IsTrue(Arena.OpenSecretForTest(0), "opening secret door on first visit succeeds");
            yield return null;
        }

        // One of the undead falls; the others stay below.
        var undead = Arena.Enemies.Where(e => e && !e.Ally && e.Alive).ToList();
        Assert.Greater(undead.Count, 1, "the crypt has guardians");
        undead[0].Hurt(99999f, "prueba");
        Assert.IsFalse(undead[0].Alive);

        // Ascend back to the forest.
        Assert.IsTrue(Arena.ExitCryptForTest(), "ascending from crypt restores forest");
        // Enemies are restored exactly. Checked before the next frame: the party reappears at the door and ordinary
        // separation may then shove an enemy standing there.
        var hostilesAfter = Arena.Enemies.Where(e => e && !e.Ally && e.Alive).ToList();
        Assert.AreEqual(hostilesBefore.Count, hostilesAfter.Count, "hostile enemy count preserved");
        foreach (var kv in positionsBefore)
        {
            Assert.IsTrue(kv.Key && kv.Key.Alive && kv.Key.gameObject.activeSelf,
                $"enemy {kv.Key?.Name} restored alive and active");
            Assert.LessOrEqual(Vector3.Distance(kv.Value, kv.Key.transform.position), 0.05f,
                $"enemy {kv.Key.Name} kept its exact forest position");
        }

        yield return null;

        Assert.IsFalse(Arena.InCrypt, "no longer inside crypt");
        Assert.IsTrue(Arena.InForestOuting, "back in forest outing");
        Assert.IsTrue(Arena.ForestRootForTest.activeSelf, "forest root is visible again");
        Assert.AreSame(Arena.ForestMap.Nav, Arena.Cave, "Cave points back to ForestMap.Nav");

        Assert.IsTrue(IsWalkable(Arena.Cave, Player.transform.position), "player returned on walkable forest cell");
        Assert.LessOrEqual(FlatDistance(Player.transform.position, Arena.ForestMausoleumDoorWorld), 2.5f,
            "player returned at the mausoleum door");
        foreach (var ally in Arena.Party)
            if (ally && ally.Alive)
                Assert.IsTrue(IsWalkable(Arena.Cave, ally.transform.position),
                    $"companion {ally.Name} returned on walkable forest cell");

        Assert.AreEqual(takenBefore.Length, Arena.ForestRun.Pickups.Count, "pickup count preserved");
        for (int i = 0; i < takenBefore.Length; i++)
            Assert.AreEqual(takenBefore[i], Arena.ForestRun.Pickups[i].Taken, $"pickup {i} taken state preserved");

        // Visit the crypt a second time: same crypt and opened secret doors remain open.
        Assert.IsTrue(Arena.EnterForestCryptForTest(), "re-entering forest crypt succeeds");
        yield return null;

        Assert.AreEqual(firstCryptSeed, Arena.CryptMap.Seed, "revisiting opens the same crypt");
        Assert.AreEqual(undead.Count - 1, Arena.Enemies.Count(e => e && !e.Ally && e.Alive), "the fallen guardian stays dead, the rest are at their posts");
        if (hadSecret)
        {
            Assert.IsTrue(Arena.CryptMap.Nav.SecretDoors[0].IsOpen, "opened secret door remains open on revisit");
            Assert.IsNull(Arena.CryptSecretDoorVisualsForTest[0], "opened secret door has no wall visual on revisit");
        }

        Assert.IsTrue(Arena.ExitCryptForTest(), "second ascent succeeds");
    }

    // The doorway is a dark opening: walking into it goes down, with no need to find the E key.
    [UnityTest]
    public IEnumerator WalkingIntoTheMausoleumDoorwayDescends()
    {
        yield return BootForestTestOuting(FindOldCryptForestSeed(requireSecretCrypt: false));
        Assert.IsTrue(Arena.HasForestCryptEntrance, "mausoleum crypt entrance detected");
        foreach (var e in Arena.Enemies) if (e) e.Passive = true;
        Player.GodMode = true;
        var mausoleum = Arena.ForestMap.Props.First(p => p.Kind == ForestPropKind.Mausoleum);
        var outward = Quaternion.Euler(0f, mausoleum.Turn, 0f) * Vector3.forward;
        Player.PlaceAt(Arena.ForestMausoleumDoorWorld + outward * 1.6f, mausoleum.Turn + 180f); // between altar and door
        yield return null;
        InputSystem.QueueStateEvent(Keys, new KeyboardState(Key.W));
        float until = Time.time + 5f;
        while (!Arena.InCrypt && Time.time < until) yield return null;
        InputSystem.QueueStateEvent(Keys, new KeyboardState());
        Assert.IsTrue(Arena.InCrypt, "walking into the doorway descends into the crypt");
    }

    // Trailer clip: walking through a procedural crypt/dungeon (Logs/trailer_alfa/08_mazmorra_cripta).
    [UnityTest, Timeout(600000)]
    public IEnumerator RecordAlfa08_DungeonCrypt()
    {
        const int Fps = 30, Frames = 240;
        yield return BootCryptTestOuting(Rarity.Rare, 4242);
        Player.GodMode = true;
        foreach (var e in Arena.Enemies) if (e) e.Passive = true;

        var map = Arena.CryptMap;
        var nav = map.Nav;
        var flow = new CaveFlow(nav, map.Stairs.X, map.Stairs.Z, nav.Width * nav.Height);
        var tomb = map.RoomById(map.TombRoomId) ?? map.Rooms.Last();
        int tx = tomb.CenterX, tz = tomb.CenterZ;

        // Backtrack from tomb center to stairs using CaveFlow distances
        var cells = new List<(int X, int Z)>();
        int cx = tx, cz = tz;
        cells.Add((cx, cz));
        for (int guard = 0; guard < 200; guard++)
        {
            int curD = flow.DistanceAt(cx, cz);
            if (curD <= 1) break;
            int bx = cx, bz = cz, bd = curD;
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int nx = cx + dx, nz = cz + dz;
                if (!nav.InBounds(nx, nz)) continue;
                int nd = flow.DistanceAt(nx, nz);
                if (nd >= 0 && nd < bd) { bd = nd; bx = nx; bz = nz; }
            }
            if (bx == cx && bz == cz) break;
            cx = bx; cz = bz;
            cells.Add((cx, cz));
        }
        cells.Reverse();
        var path = cells.Select(c => { var (wx, wz) = nav.CellToWorld(c.X, c.Z); return new Vector3(wx, 0f, wz); }).ToList();
        if (path.Count < 2) path.Add(Player.transform.position + Vector3.forward * 6f);

        Vector3 At(float t)
        {
            float f = Mathf.Clamp01(t) * (path.Count - 1);
            int idx = Mathf.Min((int)f, path.Count - 2);
            return Vector3.Lerp(path[idx], path[idx + 1], f - idx);
        }

        string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Logs", "trailer_alfa", "08_mazmorra_cripta"));
        if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
        System.IO.Directory.CreateDirectory(folder);

        Time.captureFramerate = Fps;
        Vector3 look = At(0.12f), last = At(0f);
        var bob = new ViewBob();
        for (int i = 0; i < Frames; i++)
        {
            float t = Mathf.Lerp(0.05f, 0.92f, i / (Frames - 1f));
            Vector3 foot = At(t);
            bob.Tick(Vector3.Distance(foot, last) * Fps, true, 1f / Fps);
            last = foot;
            look = Vector3.Lerp(look, At(Mathf.Min(1f, t + 0.12f)), 0.08f);
            Vector3 dir = look - foot; dir.y = 0f;
            float yaw = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir).eulerAngles.y : 0f;
            Player.PlaceAt(foot, yaw);
            Player.LookAt(look + Vector3.up * 1.65f);
            yield return null;
            var view = Player.View.transform;
            var eye = view.position + view.parent.rotation * bob.Offset;
            var cam = new GameObject("AlfaCryptCam").AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            cam.transform.position = eye;
            cam.transform.LookAt(eye + view.forward);
            var rt = new RenderTexture(1920, 1080, 24);
            cam.targetTexture = rt;
            RenderTexture.active = rt;
            cam.Render();
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.Destroy(rt);
            Object.Destroy(cam.gameObject);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, $"f{i + 1:0000}.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
        Time.captureFramerate = 0;
    }
}
