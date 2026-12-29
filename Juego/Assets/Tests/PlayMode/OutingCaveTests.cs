using System;
using System.Collections;
using System.Collections.Generic;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class OutingCaveTests
{
    ArenaBootstrap Arena;
    ArenaPlayer Player;
    Keyboard Keys;
    Mouse Pointer;
    InputSettings savedSettings, testSettings;
    readonly HashSet<Key> heldKeys = new HashSet<Key>();
    bool leftMouseDown;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Time.timeScale = 1f;
        ArenaBootstrap.OutingUsesCave = true;
        Random.InitState(20261119);
        Outing.Current = null;
        Outing.PendingReturn = null;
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
        RenderSettings.fog = false;
        Outing.Current = null;
        Outing.PendingReturn = null;
        Time.timeScale = 1;
        heldKeys.Clear();
        leftMouseDown = false;
        if (Arena) Object.Destroy(Arena.gameObject);
        InputSystem.RemoveDevice(Keys);
        InputSystem.RemoveDevice(Pointer);
        InputSystem.settings = savedSettings;
        Object.Destroy(testSettings);
        yield return null;
    }

    IEnumerator BootWithOuting(Outing outing)
    {
        Outing.Current = outing;
        yield return SceneSwitch.LoadAfterDestroys(ArenaBootstrap.SceneName);
        Arena = Object.FindAnyObjectByType<ArenaBootstrap>();
        if (!Arena)
        {
            typeof(ArenaBootstrap).GetMethod("Boot", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            Arena = Object.FindAnyObjectByType<ArenaBootstrap>();
        }
        yield return null; // Start
        yield return null;
        Player = Arena.Player;
        Player.Sheath.DrawNow(); // as ArenaFixture: the fight is tested with the weapon in hand
        Arena.Fx.HitStopEnabled = false;
        Arena.StayInArenaOnReturnForTest = true;
    }

    IEnumerator WaitUntilUnscaled(Func<bool> condition, float seconds, string what)
    {
        float until = Time.unscaledTime + seconds;
        while (!condition())
        {
            if (Time.unscaledTime > until) Assert.Fail($"timed out waiting for: {what}");
            yield return null;
        }
    }

    static NarrativeData LoadNarrative()
    {
        var asset = Resources.Load<TextAsset>("Narrativa");
        return asset != null ? NarrativeData.Parse(asset.text) : NarrativeData.Empty;
    }

    static Outing SampleOuting(int seed = 42, double difficulty = 1.0)
    {
        var aldric = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior, Level = 5 };
        var kaede = new Adventurer("Kaede", Rank.F) { Class = AdventurerClass.Sorcerer, Level = 5 };
        var mission = new Mission("Cueva de rango F", Rank.F, true, 400, difficulty);
        return new Outing(mission, new[] { aldric, kaede }, seed);
    }

    static int FindSeedWith(Predicate<DungeonPlan> match)
    {
        var story = LoadNarrative();
        for (int seed = 1; seed <= 300; seed++)
        {
            var probe = SampleOuting(seed);
            var plan = OutingRules.PlanFor(probe, story);
            if (match(plan)) return seed;
        }
        Assert.Fail("no seed matched dungeon plan predicate");
        return 1;
    }

    static bool IsWalkable(CaveMap cave, Vector3 pos)
    {
        var (cx, cz) = cave.WorldToCell(pos.x, pos.z);
        return cave.Walkable(cx, cz);
    }

    [UnityTest]
    public IEnumerator CaveOutingBootsAtMouthWithWalkablePartyAndAllHostilesDormant()
    {
        yield return BootWithOuting(SampleOuting(11));

        Assert.IsNotNull(Arena.Cave);
        var cave = Arena.Cave;
        Assert.IsTrue(IsWalkable(cave, Player.transform.position), "player starts on a walkable cell");
        var (ex, ez) = cave.CellToWorld(cave.Entrance.X, cave.Entrance.Z);
        Assert.LessOrEqual(Vector2.Distance(new Vector2(Player.transform.position.x, Player.transform.position.z), new Vector2(ex, ez)), 2f);

        Assert.AreEqual(2, Arena.Party.Length);
        foreach (var ally in Arena.Party)
        {
            Assert.IsTrue(IsWalkable(cave, ally.transform.position), $"{ally.Name} starts on a walkable cell");
            Assert.LessOrEqual(Vector2.Distance(new Vector2(ally.transform.position.x, ally.transform.position.z), new Vector2(ex, ez)), 5f);
        }

        Assert.IsTrue(Arena.Enemies.Exists(e => e && !e.Ally), "cave has hostiles");
        Assert.IsTrue(Arena.AllHostilesDormantForTest, "all hostiles start dormant");
    }

    [UnityTest]
    public IEnumerator PlayerPushedIntoRockReturnsToWalkableCellInOneFrame()
    {
        yield return BootWithOuting(SampleOuting(11));
        var cave = Arena.Cave;

        // Find a rock cell at least 5 metres from the entrance.
        Vector3 rockSpot = Vector3.zero;
        bool found = false;
        for (int z = 0; z < cave.Height && !found; z++)
        {
            for (int x = 0; x < cave.Width && !found; x++)
            {
                if (cave.Walkable(x, z)) continue;
                var (wx, wz) = cave.CellToWorld(x, z);
                var cand = new Vector3(wx, 0, wz);
                if (Vector3.Distance(cand, Player.transform.position) >= 5f)
                {
                    rockSpot = cand;
                    found = true;
                }
            }
        }
        Assert.IsTrue(found, "found a rock cell at least 5 metres away");

        Player.Teleport(rockSpot);
        Assert.IsFalse(IsWalkable(cave, Player.transform.position), "player starts frame in rock");

        yield return null; // one frame of movement / clamping

        Assert.IsTrue(IsWalkable(cave, Player.transform.position), "player clamped back onto walkable cell");
    }

    void KeyDown(Key k) { heldKeys.Add(k); InputSystem.QueueStateEvent(Keys, new KeyboardState(heldKeys.ToArray())); }
    void KeyUp(Key k) { heldKeys.Remove(k); InputSystem.QueueStateEvent(Keys, new KeyboardState(heldKeys.ToArray())); }
    void ClearKeys() { heldKeys.Clear(); InputSystem.QueueStateEvent(Keys, new KeyboardState()); }

    IEnumerator Press(Key k)
    {
        KeyDown(k);
        yield return null;
        KeyUp(k);
        yield return null;
    }

    void LeftButton(bool down)
    {
        leftMouseDown = down;
        var state = new MouseState();
        if (leftMouseDown) state = state.WithButton(MouseButton.Left);
        InputSystem.QueueStateEvent(Pointer, state);
    }

    IEnumerator Click()
    {
        LeftButton(true);
        yield return null;
        LeftButton(false);
        yield return null;
    }

    IEnumerator ClearAllHostiles()
    {
        for (int pass = 0; pass < 16 && Arena.Enemies.Exists(e => e && !e.Ally && e.Alive); pass++)
            foreach (var e in Arena.Enemies.ToArray())
                if (e && !e.Ally && e.Alive) e.KillForTest();
        yield return null;
    }

    static float YawToward(Vector3 from, Vector3 to)
    {
        var d = to - from;
        return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    }

    static (Vector3 a, Vector3 b) FindClearSegment(CaveMap cave, float minDist, float maxDist, float minClearanceFromWalls = 0.7f)
    {
        var cells = new List<Vector3>();
        for (int z = 1; z < cave.Height - 1; z++)
        {
            for (int x = 1; x < cave.Width - 1; x++)
            {
                if (!cave.Walkable(x, z)) continue;
                if (!cave.Walkable(x - 1, z) || !cave.Walkable(x + 1, z) || !cave.Walkable(x, z - 1) || !cave.Walkable(x, z + 1)) continue;
                var (wx, wz) = cave.CellToWorld(x, z);
                cells.Add(new Vector3(wx, 0, wz));
            }
        }
        float minSq = minDist * minDist, maxSq = maxDist * maxDist;
        for (int i = 0; i < cells.Count; i++)
        {
            var a = cells[i];
            for (int j = i + 1; j < cells.Count; j++)
            {
                var b = cells[j];
                float dSq = (b - a).sqrMagnitude;
                if (dSq < minSq || dSq > maxSq) continue;
                if (CaveNav.ClearLine(cave, (a.x, a.z), (b.x, b.z)))
                {
                    _ = minClearanceFromWalls;
                    return (a, b);
                }
            }
        }
        Assert.Fail($"found no clear walkable segment in [{minDist:0.0}, {maxDist:0.0}] m");
        return default;
    }

    [UnityTest]
    public IEnumerator TeleportingIntoCombatChamberWakesOnlyThatChamberWithinTwoSeconds()
    {
        yield return BootWithOuting(SampleOuting(11));
        var cave = Arena.Cave;

        // Adapted for senses: pick a combat chamber with a caller species and orient one spotter toward the party.
        var combatChamber = cave.Chambers.First(c => !c.Secret && c.PlanRoom >= 0 && c.Kind == DungeonRoomKind.Combat
            && Arena.Enemies.Any(e => e && !e.Ally && e.Alive && e.ChamberId == c.Id && SenseCatalog.Of(e.Spec.Species).CallsOthers != AlarmCall.None));
        var farChamber = cave.Chambers.Last(c => !c.Secret && c.PlanRoom >= 0 && c.Id != combatChamber.Id
            && (c.Kind == DungeonRoomKind.Boss || c.Kind == DungeonRoomKind.Combat)
            && Mathf.Sqrt((c.X - combatChamber.X) * (c.X - combatChamber.X) + (c.Z - combatChamber.Z) * (c.Z - combatChamber.Z)) > CaveTuningGame.WakeRange + 4f);

        Arena.TeleportPartyToChamberForTest(combatChamber.Id);
        var spotter = Arena.Enemies.First(e => e && !e.Ally && e.Alive && e.ChamberId == combatChamber.Id
            && SenseCatalog.Of(e.Spec.Species).CallsOthers != AlarmCall.None
            && Arena.HasClearLine(e.transform.position, Player.transform.position));
        spotter.PlaceAt(spotter.transform.position, YawToward(spotter.transform.position, Player.transform.position));

        yield return WaitUntilUnscaled(
            () => Arena.Enemies.Where(e => e && !e.Ally && e.Alive && e.ChamberId == combatChamber.Id
                && Arena.HasClearLine(e.transform.position, spotter.transform.position)).All(e => !e.Dormant),
            2f,
            "combat chamber clear-line hostiles wake within 2 seconds");

        var farHostiles = Arena.Enemies.Where(e => e && !e.Ally && e.Alive && e.ChamberId == farChamber.Id).ToList();
        Assert.Greater(farHostiles.Count, 0, "far chamber has hostiles");
        foreach (var h in farHostiles)
            Assert.IsTrue(h.Dormant, $"far chamber hostile {h.Name} stayed dormant");
    }

    [UnityTest]
    public IEnumerator WokenMeleeHostileNavigatesAroundRockWithoutSteppingOnRock()
    {
        // Find a cave where two connected chambers have rock between their centres (no clear line).
        int chosenSeed = -1;
        CavePassage chosenPassage = null;
        for (int seed = 1; seed <= 80 && chosenPassage == null; seed++)
        {
            var probe = SampleOuting(seed);
            var plan = OutingRules.PlanFor(probe, LoadNarrative());
            var map = CaveGenerator.Generate(plan, seed);
            foreach (var p in map.Passages)
            {
                var a = map.Chambers[p.From];
                var b = map.Chambers[p.To];
                if (a.Secret || b.Secret) continue;
                var wa = map.CellToWorld(a.X, a.Z);
                var wb = map.CellToWorld(b.X, b.Z);
                if (!CaveNav.ClearLine(map, wa, wb) && CaveFlow.Build(map, (a.X, a.Z)).DistanceAt(b.X, b.Z) > 0)
                {
                    chosenSeed = seed;
                    chosenPassage = p;
                    break;
                }
            }
        }
        Assert.IsNotNull(chosenPassage, "found a cave with a curved passage between two chambers");

        var outing = SampleOuting(chosenSeed);
        outing.Party = Array.Empty<Adventurer>();
        yield return BootWithOuting(outing);
        Player.GodMode = true;

        var cave = Arena.Cave;
        var chA = cave.Chambers[chosenPassage.From];
        var chB = cave.Chambers[chosenPassage.To];
        var (ax, az) = cave.CellToWorld(chA.X, chA.Z);
        var (bx, bz) = cave.CellToWorld(chB.X, chB.Z);
        var posA = new Vector3(ax, 0, az);
        var posB = new Vector3(bx, 0, bz);

        // Keep only one woken melee hostile at chB's centre so no other enemies interfere.
        for (int pass = 0; pass < 16 && Arena.Enemies.Exists(e => e && !e.Ally && e.Alive); pass++)
            foreach (var e in Arena.Enemies.ToArray())
                if (e && !e.Ally && e.Alive) e.KillForTest();
        yield return null;

        Player.PlaceAt(posA, 0);
        var spec = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Seed = 7 };
        var melee = Arena.Spawn(spec, posB);
        melee.ChamberId = chB.Id;

        Assert.IsFalse(Arena.HasClearLine(posA, posB), "rock lies between player and hostile");
        float startDist = Vector3.Distance(melee.transform.position, Player.transform.position);
        float minDist = startDist;

        Time.timeScale = 2f;
        float deadline = Time.time + 15f;
        while (Time.time < deadline)
        {
            Assert.IsTrue(IsWalkable(cave, melee.transform.position), "hostile never stood on rock");
            float d = Vector3.Distance(melee.transform.position, Player.transform.position);
            if (d < minDist) minDist = d;
            if (minDist <= startDist - 3f || Arena.HasClearLine(melee.transform.position, Player.transform.position)) break;
            yield return null;
        }
        Time.timeScale = 1f;

        Assert.Less(minDist, startDist - 1.5f, $"woken melee hostile moved closer along passage (start {startDist:0.0}, min {minDist:0.0})");
    }

    [UnityTest]
    public IEnumerator WalkingCaveWithTestHooksWinsAndCollectsChestLoot()
    {
        int seed = FindSeedWith(p =>
            p.Rooms.Exists(r => r.Kind == DungeonRoomKind.Chest) &&
            p.Rooms.Exists(r => r.Kind == DungeonRoomKind.Safe));
        yield return BootWithOuting(SampleOuting(seed));

        var plan = Arena.OutingPlan;
        var cave = Arena.Cave;
        int expectedCopper = 0;
        var expectedResources = new Dictionary<string, int>();
        var expectedWeapons = new List<Weapon>();

        for (int i = 0; i < plan.Rooms.Count; i++)
        {
            var room = plan.Rooms[i];
            var ch = cave.Chambers.First(c => !c.Secret && c.PlanRoom == i);
            Arena.TeleportPartyToChamberForTest(ch.Id);
            yield return null;

            switch (room.Kind)
            {
                case DungeonRoomKind.Combat:
                case DungeonRoomKind.Boss:
                    Arena.ClearRoomForTest();
                    break;
                case DungeonRoomKind.Safe:
                    Arena.InteractForTest();
                    break;
                case DungeonRoomKind.Chest:
                    Arena.InteractForTest();
                    expectedCopper += room.Loot.Copper;
                    foreach (var (id, units) in room.Loot.Resources)
                        expectedResources[id] = (expectedResources.TryGetValue(id, out int had) ? had : 0) + units;
                    if (room.Loot.Weapon != null) expectedWeapons.Add(room.Loot.Weapon);
                    break;
                case DungeonRoomKind.Core:
                    Arena.InteractForTest();
                    break;
            }
        }

        yield return WaitUntilUnscaled(() => Arena.OutingWon, 2f, "cave outing ends won after taking core");
        Assert.IsTrue(Arena.OutingWon);
        Assert.AreEqual(expectedCopper, Arena.OutingHaul.Copper);
        foreach (var pair in expectedResources)
        {
            Assert.IsTrue(Arena.OutingHaul.Resources.ContainsKey(pair.Key));
            Assert.GreaterOrEqual(Arena.OutingHaul.Resources[pair.Key], pair.Value);
        }
        CollectionAssert.AreEqual(expectedWeapons, Arena.OutingHaul.Weapons);

        // A cleared dungeon waits for the player to leave with L (0.2.6).
        Assert.IsNull(Outing.PendingReturn, "still inside until L");
        yield return Press(Key.L);
        yield return WaitUntilUnscaled(() => Outing.PendingReturn != null, OutingTuning.ReturnDelaySeconds + 2f, "pending return populated");
        Assert.IsTrue(Outing.PendingReturn.Won);
    }

    // The banner says «puedes seguir saqueando cofres»: with the core taken, E still opens them until the player leaves with L.
    [UnityTest]
    public IEnumerator AChestStillOpensAfterTakingTheCore()
    {
        int seed = FindSeedWith(p => p.Rooms.Exists(r => r.Kind == DungeonRoomKind.Chest));
        yield return BootWithOuting(SampleOuting(seed));
        yield return ClearAllHostiles();
        const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        var props = (System.Collections.IList)typeof(ArenaBootstrap).GetField("caveProps", any).GetValue(Arena);
        object Prop(DungeonRoomKind kind)
        {
            foreach (var p in props)
                if (((DungeonRoom)p.GetType().GetField("Room").GetValue(p)).Kind == kind) return p;
            return null;
        }
        Arena.TeleportPartyToChamberForTest((int)Prop(DungeonRoomKind.Core).GetType().GetField("ChamberId").GetValue(Prop(DungeonRoomKind.Core)));
        yield return null;
        Arena.InteractForTest();
        Assert.IsTrue(Arena.OutingWon);

        var chest = Prop(DungeonRoomKind.Chest);
        var used = chest.GetType().GetField("Used");
        Assert.IsFalse((bool)used.GetValue(chest));
        Player.Teleport((Vector3)chest.GetType().GetField("Position").GetValue(chest) + Vector3.forward * 0.8f);
        yield return null;
        yield return Press(Key.E);
        Assert.IsTrue((bool)used.GetValue(chest), "the chest opens");
        Assert.IsTrue(Arena.OutingWon, "and the dungeon is still won");
        yield return Press(Key.L);
        yield return WaitUntilUnscaled(() => Outing.PendingReturn != null, OutingTuning.ReturnDelaySeconds + 2f, "pending return populated");
        Assert.IsTrue(Outing.PendingReturn.Won);
    }

    [UnityTest]
    public IEnumerator NpcPartyWalksCavesForTheAuthor()
    {
        const float ChamberGameTimeCap = 180f;
        const float TimeScale = 3f;
        int partyLevel = int.TryParse(Environment.GetEnvironmentVariable("GREMIO_PARTY_LEVEL"), out int envLevel) ? envLevel : 8;
        double[] difficulties = { 0.8, 1.3 };
        int[] seeds = { 11, 12 };

        string logPath = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "cueva_prueba.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath));

        int reportsWritten = 0;
        int runIndex = 0;
        bool anyRockEver = false;

        try
        {
            foreach (double difficulty in difficulties)
            {
                foreach (int seed in seeds)
                {
                    runIndex++;
                    Time.timeScale = 1;
                    var party = new[]
                    {
                        new Adventurer("Guerrero", Rank.F) { Class = AdventurerClass.Warrior, Level = partyLevel },
                        new Adventurer("Tirador", Rank.F) { Class = AdventurerClass.Marksman, Level = partyLevel },
                        new Adventurer("Hechicero", Rank.F) { Class = AdventurerClass.Sorcerer, Level = partyLevel },
                    };
                    var mission = new Mission($"Cueva {difficulty:0.0} #{seed}", Rank.F, true, 400, difficulty);
                    var outing = new Outing(mission, party, seed);

                    yield return BootWithOuting(outing);
                    Arena.Spectate = true;

                    var cave = Arena.Cave;
                    var plan = Arena.OutingPlan;
                    var sb = new StringBuilder();
                    sb.AppendLine($"=== Cueva {runIndex}/4 | nivel del grupo {partyLevel} | dificultad {difficulty:0.0} | semilla {seed} ===");
                    sb.AppendLine($"Disposición: {cave.Layout} | anchura {cave.Girth} | pendiente {cave.Slope} | tema {cave.Theme} | espaciado {cave.Spacing} | mapa {cave.Width}x{cave.Height} | cámaras {cave.Chambers.Count} | arroyo {cave.HasStream}");
                    sb.AppendLine(plan.Describe());

                    bool wiped = false;
                    bool stoodOnRock = false;
                    float maxStuckSeconds = 0f;
                    var stuckTracker = new Dictionary<ArenaEnemy, (float bestDist, float since)>();
                    float totalStartGameTime = Time.time;
                    Time.timeScale = TimeScale;

                    void SampleFrame()
                    {
                        if (!IsWalkable(cave, Player.transform.position)) stoodOnRock = true;
                        for (int p = 0; p < Arena.Party.Length; p++)
                        {
                            var c = Arena.Party[p];
                            if (c && c.Alive && !IsWalkable(cave, c.transform.position)) stoodOnRock = true;
                        }
                        for (int ei = 0; ei < Arena.Enemies.Count; ei++)
                        {
                            var e = Arena.Enemies[ei];
                            if (!e || !e.Alive || e.Ally) continue;
                            if (!IsWalkable(cave, e.transform.position)) stoodOnRock = true;
                            if (e.Dormant) continue;

                            var target = e.Foe ? e.Foe.transform.position : Player.transform.position;
                            if (!Arena.HasClearLine(e.transform.position, target))
                            {
                                float d = Vector3.Distance(e.transform.position, target);
                                if (!stuckTracker.TryGetValue(e, out var rec))
                                {
                                    stuckTracker[e] = (d, Time.time);
                                }
                                else if (d < rec.bestDist - 0.15f)
                                {
                                    stuckTracker[e] = (d, Time.time);
                                }
                                else
                                {
                                    float elapsed = Time.time - rec.since;
                                    if (elapsed > maxStuckSeconds) maxStuckSeconds = elapsed;
                                }
                            }
                            else
                            {
                                stuckTracker.Remove(e);
                            }
                        }
                    }

                    for (int i = 0; i < plan.Rooms.Count && !wiped; i++)
                    {
                        var room = plan.Rooms[i];
                        var ch = cave.Chambers.First(c => !c.Secret && c.PlanRoom == i);
                        float chamberStartGameTime = Time.time;
                        var fallenBefore = new HashSet<Adventurer>(Arena.OutingFallen);

                        // Adapted for senses: wake the room for the combat soak since Spectate keeps the player still at centre.
                        Arena.TeleportPartyToChamberForTest(ch.Id);
                        if (room.Kind is DungeonRoomKind.Combat or DungeonRoomKind.Boss)
                            Arena.WakeChamber(ch.Id);
                        yield return null;
                        SampleFrame();

                        if (room.Kind is DungeonRoomKind.Combat or DungeonRoomKind.Boss)
                        {
                            while (Arena.Enemies.Exists(e => e && !e.Ally && e.Alive && e.ChamberId == ch.Id))
                            {
                                bool anyAlive = Array.Exists(Arena.Party, c => c && c.Alive);
                                if (!anyAlive || Time.time - chamberStartGameTime >= ChamberGameTimeCap)
                                {
                                    wiped = true;
                                    break;
                                }
                                yield return null;
                                SampleFrame();
                            }
                        }
                        else if (room.Kind is DungeonRoomKind.Safe or DungeonRoomKind.Chest or DungeonRoomKind.Core)
                        {
                            Arena.InteractForTest();
                            yield return null;
                            SampleFrame();
                        }

                        float chamberDuration = Time.time - chamberStartGameTime;
                        var shares = new string[Arena.Party.Length];
                        for (int p = 0; p < Arena.Party.Length; p++)
                        {
                            var c = Arena.Party[p];
                            float share = c && c.MaxHealth > 0 ? Mathf.Max(0f, c.Health) / c.MaxHealth : 0f;
                            shares[p] = $"{(c ? c.Name : party[p].Name)}={share:P0}";
                        }

                        var fellHere = new List<string>();
                        foreach (var adv in Arena.OutingFallen)
                            if (!fallenBefore.Contains(adv)) fellHere.Add(adv.Name);

                        sb.AppendLine($"  Cámara {ch.Id} (sala {room.Index}, {room.Kind}): {chamberDuration:0.00} s | salud: {string.Join(", ", shares)} | caídos: {(fellHere.Count > 0 ? string.Join(", ", fellHere) : "ninguno")}");
                    }

                    float totalGameTime = Time.time - totalStartGameTime;
                    Time.timeScale = 1;
                    if (stoodOnRock) anyRockEver = true;

                    var haulParts = new List<string> { $"cobre={Arena.OutingHaul.Copper}" };
                    foreach (var pair in Arena.OutingHaul.Resources)
                        haulParts.Add($"{pair.Value}x {pair.Key}");
                    foreach (var w in Arena.OutingHaul.Weapons)
                        haulParts.Add($"{DisplayText.WeaponName(w)} [{DisplayText.Of(w.Rarity)}]");

                    sb.AppendLine($"Roca pisada: {(stoodOnRock ? "SÍ (BUG)" : "no")} | mayor tiempo atascado sin línea: {maxStuckSeconds:0.00} s");
                    sb.AppendLine($"Resultado: {(wiped ? "DERROTA (wipe)" : "GANADA")} | tiempo total: {totalGameTime:0.00} s | botín: {string.Join(", ", haulParts)}");
                    sb.AppendLine();

                    File.AppendAllText(logPath, sb.ToString(), Encoding.UTF8);
                    reportsWritten++;
                }
            }
        }
        finally
        {
            Time.timeScale = 1;
        }

        Assert.AreEqual(4, reportsWritten);
        Assert.IsFalse(anyRockEver, "nobody ever stood on a rock cell");
        Assert.IsTrue(File.Exists(logPath));
    }

    [UnityTest]
    public IEnumerator DormantHostileFacingAwayStaysNotAlertWhenSneakingBehindAndAlertsFromFront()
    {
        var outing = SampleOuting(11);
        outing.Party = Array.Empty<Adventurer>();
        yield return BootWithOuting(outing);
        yield return ClearAllHostiles();

        var (playerSpot, goblinSpot) = FindClearSegment(Arena.Cave, 5.5f, 6.5f);
        var goblin = Arena.Spawn(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Seed = 5 }, goblinSpot);
        goblin.SetDormant(0);
        goblin.PlaceAt(goblinSpot, YawToward(playerSpot, goblinSpot)); // facing away from playerSpot

        Player.GodMode = true;
        Player.PlaceAt(playerSpot, YawToward(playerSpot, goblinSpot));
        Arena.PlayerSneakingForTest = true;

        Time.timeScale = 2f;
        float deadline = Time.time + 4f;
        while (Time.time < deadline)
        {
            Assert.AreNotEqual(Awareness.Alert, goblin.CurrentAwareness, "sneaking 6m behind never alerts");
            yield return null;
        }
        Time.timeScale = 1f;

        // Place party 6m in front of the goblin without sneaking: alerts within 2 seconds.
        Arena.PlayerSneakingForTest = false;
        goblin.PlaceAt(goblinSpot, YawToward(goblinSpot, playerSpot));
        yield return WaitUntilUnscaled(() => goblin.CurrentAwareness == Awareness.Alert && !goblin.Dormant, 2f, "goblin alerts within 2s when party is 6m in front");
    }

    [UnityTest]
    public IEnumerator PlayerRunningNineMetresBehindGoblinMakesItSuspiciousAndTurnsTowardPlayer()
    {
        var outing = SampleOuting(11);
        outing.Party = Array.Empty<Adventurer>();
        yield return BootWithOuting(outing);
        yield return ClearAllHostiles();

        var (playerSpot, goblinSpot) = FindClearSegment(Arena.Cave, 8.6f, 9.4f);
        var goblin = Arena.Spawn(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Seed = 5 }, goblinSpot);
        goblin.SetDormant(0);
        goblin.PlaceAt(goblinSpot, YawToward(playerSpot, goblinSpot)); // facing away from playerSpot

        Player.GodMode = true;
        Player.PlaceAt(playerSpot, YawToward(playerSpot, goblinSpot));

        Time.timeScale = 2f;
        KeyDown(Key.W);
        KeyDown(Key.LeftShift);
        float deadline = Time.time + 3f;
        while (Time.time < deadline && (goblin.CurrentAwareness < Awareness.Suspicious || Vector3.Angle(goblin.Facing, Player.transform.position - goblin.transform.position) > 45f))
            yield return null;
        ClearKeys();
        Time.timeScale = 1f;

        Assert.GreaterOrEqual(goblin.CurrentAwareness, Awareness.Suspicious, "running 9m behind makes goblin at least Suspicious within 3s");
        Assert.LessOrEqual(Vector3.Angle(goblin.Facing, Player.transform.position - goblin.transform.position), 45f, "goblin turned toward the player");
    }

    [UnityTest]
    public IEnumerator BlowFromBehindOnNotAlertGoblinIsCriticalWithNoteAndFrontOnAlertIsNotForcedCritical()
    {
        var outing = SampleOuting(11);
        outing.Party = Array.Empty<Adventurer>();
        yield return BootWithOuting(outing);
        yield return ClearAllHostiles();

        var (playerSpot, goblinSpot) = FindClearSegment(Arena.Cave, 1.3f, 1.8f);
        var spec = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Seed = 5 };
        var behindGoblin = Arena.Spawn(spec, goblinSpot);
        behindGoblin.Name = "GoblinEspalda";
        behindGoblin.SetDormant(0);
        behindGoblin.PlaceAt(goblinSpot, YawToward(playerSpot, goblinSpot)); // facing away

        Player.GodMode = true;
        Player.PlaceAt(playerSpot, YawToward(playerSpot, goblinSpot));
        Player.LookAt(behindGoblin.Center);
        Player.Rng = new System.Random(1); // first NextDouble ~0.248 >= 0.07 crit chance

        float hpBefore = behindGoblin.Health;
        yield return Click();
        yield return WaitUntilUnscaled(() => !behindGoblin.Alive || behindGoblin.Health < hpBefore, 2f, "behind blow lands");
        yield return WaitUntilUnscaled(() => Player.Current == ArenaPlayer.Action.Idle, 2f, "swing ends");
        float behindDamage = hpBefore - behindGoblin.Health;

        Assert.IsTrue(Arena.Notes.Any(n => n.Contains("GoblinEspalda: ¡por la espalda!")), "shows ¡por la espalda! note");
        Assert.IsTrue(Arena.Notes.Any(n => n.Contains("¡crítico!")), "behind blow is critical");

        // Wait past combo window so the front hit uses the exact same step-0 blow.
        float waitCombo = Time.time + CombatTuning.ComboWindow + 0.1f;
        while (Time.time < waitCombo) yield return null;

        yield return ClearAllHostiles();
        var frontGoblin = Arena.Spawn(spec, goblinSpot);
        frontGoblin.Name = "GoblinFrente";
        frontGoblin.Passive = true;
        frontGoblin.PlaceAt(goblinSpot, YawToward(goblinSpot, playerSpot)); // Alert and facing player
        Assert.AreEqual(Awareness.Alert, frontGoblin.CurrentAwareness);

        Player.PlaceAt(playerSpot, YawToward(playerSpot, goblinSpot));
        Player.LookAt(frontGoblin.Center);
        Player.Rng = new System.Random(1);
        bool frontCrit = false;
        void OnPlayerNote(string s) { if (s == "¡crítico!") frontCrit = true; }
        Player.Note += OnPlayerNote;

        float hpBeforeFront = frontGoblin.Health;
        yield return Click();
        yield return WaitUntilUnscaled(() => !frontGoblin.Alive || frontGoblin.Health < hpBeforeFront, 2f, "front blow lands");
        Player.Note -= OnPlayerNote;
        float frontDamage = hpBeforeFront - frontGoblin.Health;

        Assert.IsFalse(Arena.Notes.Any(n => n.Contains("GoblinFrente: ¡por la espalda!")), "front blow on alert goblin has no backstab note");
        Assert.IsFalse(frontCrit, "front blow is not forced critical");
        Assert.Less(frontDamage, behindDamage, "unforced front blow deals less damage than ambush critical");
    }

    [UnityTest]
    public IEnumerator AlertGoblinCallsChamberMateWhileSlimesDoNot()
    {
        var outing = SampleOuting(11);
        outing.Party = Array.Empty<Adventurer>();
        yield return BootWithOuting(outing);
        Arena.Spectate = true; // isolate from player senses
        yield return ClearAllHostiles();

        var (spotA, spotB) = FindClearSegment(Arena.Cave, 9.5f, 10.5f);
        var goblinSpec = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Seed = 5 };
        var g1 = Arena.Spawn(goblinSpec, spotA);
        var g2 = Arena.Spawn(goblinSpec, spotB);
        g1.SetDormant(99);
        g2.SetDormant(99);
        g1.PlaceAt(spotA, 0f);
        g2.PlaceAt(spotB, 0f);

        g1.Wake(propagate: true, intruderPos: spotA);
        yield return WaitUntilUnscaled(() => g2.CurrentAwareness >= Awareness.Suspicious, 1f, "second goblin hears chamber-mate within 1s");

        yield return ClearAllHostiles();
        var slimeSpec = new EnemySpec { Species = Species.Slime, Seed = 5 };
        var s1 = Arena.Spawn(slimeSpec, spotA);
        var s2 = Arena.Spawn(slimeSpec, spotB);
        s1.SetDormant(99);
        s2.SetDormant(99);
        s1.PlaceAt(spotA, 0f);
        s2.PlaceAt(spotB, 0f);

        s1.Wake(propagate: true, intruderPos: spotA);
        float waitUntil = Time.time + 1f;
        while (Time.time < waitUntil) yield return null;

        Assert.AreEqual(Awareness.Calm, s2.CurrentAwareness, "second slime stays Calm");
        Assert.IsTrue(s2.Dormant, "second slime stays Dormant");
    }

    [UnityTest]
    public IEnumerator SuspiciousHostileWalksHomeWhenStimulusStops()
    {
        var outing = SampleOuting(11);
        outing.Party = Array.Empty<Adventurer>();
        yield return BootWithOuting(outing);
        yield return ClearAllHostiles();

        // Run toward the goblin's back: it faces away, so it cannot see the player, and the noise grows as the
        // gap closes. Running sideways at 5 m/s outruns the 16 m noise radius before the goblin turns Suspicious.
        var (playerSpot, goblinSpot) = FindClearSegment(Arena.Cave, 8.6f, 9.4f);
        var goblin = Arena.Spawn(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Seed = 5 }, goblinSpot);
        goblin.SetDormant(0);
        goblin.PlaceAt(goblinSpot, YawToward(playerSpot, goblinSpot)); // facing away from playerSpot
        Vector3 home = goblin.HomePosition;
        Vector3 runDir = (goblinSpot - playerSpot).normalized;
        float runYaw = Mathf.Atan2(runDir.x, runDir.z) * Mathf.Rad2Deg;

        Player.GodMode = true;
        Player.PlaceAt(playerSpot, runYaw);

        KeyDown(Key.W);
        KeyDown(Key.LeftShift);
        yield return WaitUntilUnscaled(() => goblin.AlertLevel >= 0.55f, 3f, "goblin becomes Suspicious from running noise");
        ClearKeys();

        // Remove stimulus by placing player back at entrance, and wait for goblin to step away then return home.
        // The hiding place is the farthest chamber the goblin has no clear line to: at the mouth it could simply see the player.
        Vector3 hide = playerSpot;
        float hideDistance = -1;
        foreach (var c in Arena.Cave.Chambers)
        {
            var (cx, cz) = Arena.Cave.CellToWorld(c.X, c.Z);
            var spot = new Vector3(cx, 0, cz);
            float far = Vector3.Distance(spot, goblinSpot);
            if (c.Secret || far <= hideDistance || Arena.HasClearLine(goblinSpot, spot)) continue;
            hide = spot;
            hideDistance = far;
        }
        Assert.Greater(hideDistance, 30f, "a chamber out of sight and earshot");
        Player.PlaceAt(hide, 0f);
        Assert.AreEqual(Awareness.Suspicious, goblin.CurrentAwareness);

        Time.timeScale = 2f;
        yield return WaitUntilUnscaled(() => Vector3.Distance(goblin.transform.position, home) > 0.5f, 3f, "suspicious goblin walks toward stimulus");
        yield return WaitUntilUnscaled(
            () => goblin.CurrentAwareness == Awareness.Calm && Vector3.Distance(goblin.transform.position, home) <= 0.45f,
            15f, // the level may be near 1 when the noise stops: up to 5 s of decay before it turns home
            "goblin decays to Calm and walks back to HomePosition");
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator CaveBootsDarkWithPlayerTorchLitTTogglesItAndCaveFullyLitRestoresAmbient()
    {
        ArenaBootstrap.CaveFullyLitForTest = false;
        var outing = SampleOuting(11);
        outing.Party[0].HasTorch = true;
        yield return BootWithOuting(outing);

        Assert.IsTrue(RenderSettings.fog, "fog is enabled in dark cave");
        Assert.AreEqual(CaveTuningGame.CaveFogDensity, RenderSettings.fogDensity, 1e-5f);
        Assert.AreEqual(CaveTuningGame.CaveDarkAmbient, RenderSettings.ambientLight);
        Assert.IsTrue(Arena.PlayerTorchLit, "player torch starts lit");
        Assert.IsNotNull(Arena.PlayerTorchLight);
        Assert.IsTrue(Arena.PlayerTorchLight.enabled, "player torch light starts enabled");
        Assert.AreEqual(CaveTuningGame.TorchRange, Arena.PlayerTorchLight.range, 1e-4f);
        Assert.AreEqual(CaveTuningGame.CompanionTorchRange, Arena.Party[0].GetComponentInChildren<Light>(true).range, 1e-4f);
        yield return null;
        Assert.IsTrue(Player.Rig.TorchHeld, "player rig carries held torch while lit");
        var playerTorchProp = Player.Rig.transform.Find("AntorchaJugadorProp")?.gameObject;
        Assert.IsNotNull(playerTorchProp, "physical player handheld torch mesh exists");
        Assert.IsTrue(playerTorchProp.activeInHierarchy, "physical player torch is visible while lit");
        var fireFx = playerTorchProp.transform.Find("EfectoFuego");
        Assert.IsNotNull(fireFx, "lit torch carries fire effect root");
        var fireSystems = fireFx.GetComponentsInChildren<ParticleSystem>(true);
        Assert.GreaterOrEqual(fireSystems.Length, 2, "lit torch has flame and spark particle systems");
        Assert.IsTrue(fireSystems.All(ps => ps.isPlaying), "fire particle systems play while torch is lit");
        var companionTorchProp = Arena.Party[0].GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "AntorchaAliadoProp")?.gameObject;
        Assert.IsNotNull(companionTorchProp, "companion with HasTorch carries physical handheld torch");
        Assert.IsFalse(Arena.Party[1].GetComponentsInChildren<Transform>(true).Any(t => t.name == "AntorchaAliado" || t.name == "AntorchaAliadoProp"), "companion without HasTorch does not carry a free torch");
        if (Arena.Enemies.Count > 0)
        {
            Arena.Party[0].Foe = Arena.Enemies[0];
            yield return null;
            Assert.IsFalse(companionTorchProp.activeSelf, "companion stows handheld torch while in combat");
            Arena.Party[0].Foe = null;
            yield return null;
            Assert.IsTrue(companionTorchProp.activeSelf, "companion draws handheld torch again when out of combat");
        }

        yield return Press(Key.T);
        Assert.IsFalse(Arena.PlayerTorchLit, "T turns torch off");
        Assert.IsFalse(Arena.PlayerTorchLight.enabled);
        yield return null;
        Assert.IsFalse(Player.Rig.TorchHeld, "player rig stows held torch when off");
        Assert.IsFalse(playerTorchProp.activeInHierarchy, "physical player torch hides when toggled off");
        Assert.AreEqual(CaveTuningGame.CaveTorchOffAmbient, RenderSettings.ambientLight, "torch out keeps a faint ambient so silhouettes read");

        yield return Press(Key.T);
        yield return null;
        Assert.IsTrue(Arena.PlayerTorchLit, "T turns torch back on");
        Assert.IsTrue(Arena.PlayerTorchLight.enabled);
        Assert.IsTrue(playerTorchProp.activeInHierarchy, "physical player torch reappears when toggled back on");

        ArenaBootstrap.CaveFullyLitForTest = true;
        yield return null;
        Assert.IsFalse(RenderSettings.fog, "CaveFullyLitForTest disables fog");
        Assert.AreEqual(CaveTuningGame.TemporaryAmbientColor, RenderSettings.ambientLight);

        ArenaBootstrap.CaveFullyLitForTest = false;
        yield return null;
        Assert.IsTrue(RenderSettings.fog);
        Assert.AreEqual(CaveTuningGame.CaveDarkAmbient, RenderSettings.ambientLight);
    }

    [UnityTest]
    public IEnumerator TorchBurnsDownCanBeThrownToLightFloorAndPickedBackUp()
    {
        ArenaBootstrap.CaveFullyLitForTest = false;
        var outing = SampleOuting(11);
        outing.Party[0].HasTorch = true;
        yield return BootWithOuting(outing);

        yield return null;
        float initialFuel = Arena.PlayerTorchRemainingSeconds;
        Assert.Greater(initialFuel, 60f);
        Assert.IsTrue(Arena.PlayerTorchLit);

        // Advance several frames so the active handheld torch visibly consumes fuel.
        Time.timeScale = 5f;
        for (int i = 0; i < 20; i++) yield return null;
        Time.timeScale = 1f;
        float afterBurn = Arena.PlayerTorchRemainingSeconds;
        Assert.Less(afterBurn, initialFuel, "lit handheld torch consumes burn time");

        // G throws the torch onto the floor while keeping the ground illuminated.
        yield return Press(Key.G);
        yield return null;
        Assert.IsFalse(Arena.PlayerTorchLit, "player hand is empty after throwing torch");
        Assert.IsFalse(Player.Rig.TorchHeld);
        Assert.AreEqual(1, Arena.DroppedTorchesForTest.Count);
        var dropped = Arena.DroppedTorchesForTest[0];
        Assert.IsTrue(dropped.Light != null && dropped.Light.enabled, "dropped torch stays lit");
        Assert.IsNotNull(dropped.Root.transform.Find("EfectoFuego"), "dropped torch carries fire effect");

        Time.timeScale = 5f;
        float waitEnd = Time.realtimeSinceStartup + 1.5f;
        while (!dropped.Settled && Time.realtimeSinceStartup < waitEnd) yield return null;
        Time.timeScale = 1f;
        Assert.IsTrue(dropped.Settled, "thrown torch settles on the floor");
        Assert.IsTrue(Arena.IsLitByTorchOrCampfire(dropped.Root.transform.position), "dropped torch illuminates nearby targets");

        // Move within reach and press E to pick it back up with preserved remaining fuel.
        Vector3 p = dropped.Root.transform.position;
        Player.transform.position = new Vector3(p.x, Player.transform.position.y, p.z);
        Physics.SyncTransforms();
        yield return null;
        Assert.GreaterOrEqual(Arena.NearestDroppedTorch(), 0);
        yield return Press(Key.E);
        yield return null;
        Assert.AreEqual(0, Arena.DroppedTorchesForTest.Count, "picked up torch removed from floor");
        Assert.IsTrue(Arena.PlayerTorchLit, "picked up torch lights in off-hand again");
        Assert.Less(Arena.PlayerTorchRemainingSeconds, afterBurn, "remaining fuel kept decreasing on the floor");
    }

    // With E held, clicks on the gold of the strip shorten the vein's work and never swing the weapon.
    [UnityTest]
    public IEnumerator WellTimedClicksMineAVeinSooner()
    {
        const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Instance;
        T Get<T>(string field) => (T)typeof(ArenaBootstrap).GetField(field, any).GetValue(Arena);
        yield return BootWithOuting(SampleOuting(42));
        yield return ClearAllHostiles();
        var veins = Get<System.Collections.IList>("caveVeinCells");
        Assert.Greater(veins.Count, 0);
        var spot = (Vector3)veins[0].GetType().GetField("WalkableSpot").GetValue(veins[0]);
        var wall = (Vector3)veins[0].GetType().GetField("WallSpot").GetValue(veins[0]);
        Player.Teleport(spot);
        typeof(ArenaPlayer).GetField("yaw", any).SetValue(Player, Quaternion.LookRotation(Vector3.ProjectOnPlane(wall - spot, Vector3.up)).eulerAngles.y);
        yield return null;
        KeyDown(Key.E);
        yield return WaitUntilUnscaled(() => Arena.IsMining, 3f, "mining to start");
        var swing = Get<SwingRhythm>("swing");
        float duration = Get<float>("mineDuration"), started = Time.time;
        int hits = 0;
        bool pictured = Application.isBatchMode;
        while (Arena.IsMining && Time.time - started < duration + 2f)
        {
            if (!swing.Tried && swing.Phase >= SwingRhythm.Gold - 0.02f && swing.Phase < SwingRhythm.Gold + 0.05f)
            {
                yield return Click();
                if (swing.Last is HitGrade.Perfect or HitGrade.Good) hits++;
                Assert.AreEqual(ArenaPlayer.Action.Idle, Player.Current, "the click is the pickaxe's");
                if (hits == 2 && !pictured)
                {
                    pictured = true;
                    yield return new WaitForEndOfFrame();
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "talleres"));
                    System.IO.Directory.CreateDirectory(dir);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "minar.png"), tex.EncodeToPNG());
                    Object.Destroy(tex);
                }
            }
            else yield return null;
        }
        float took = Time.time - started;
        KeyUp(Key.E);
        Assert.GreaterOrEqual(hits, 3);
        Assert.Less(took, duration * 0.9f, "well-timed clicks shorten the work");
    }

    [UnityTest]
    public IEnumerator EveryCaveFeatureHasAVisualObject()
    {
        int seed = FindSeedWith(p => p.Rooms.Count >= 5 && CaveGenerator.Generate(p, p.Seed).Features.Count > 0);
        yield return BootWithOuting(SampleOuting(seed));

        Assert.Greater(Arena.Cave.Features.Count, 0, "cave generated features");
        Assert.AreEqual(Arena.Cave.Features.Count, Arena.CaveFeatureVisualsForTest.Count, "one visual object per feature");
        for (int i = 0; i < Arena.Cave.Features.Count; i++)
        {
            var f = Arena.Cave.Features[i];
            var go = Arena.CaveFeatureVisualsForTest[i];
            Assert.IsNotNull(go, $"feature {i} ({f.Kind}) has a visual GameObject");
            if (f.Kind != CaveFeatureKind.Alcove)
                Assert.IsNotNull(go.GetComponentInChildren<MeshRenderer>(true), $"non-alcove feature {i} ({f.Kind}) has a MeshRenderer");
        }
    }

    [UnityTest]
    public IEnumerator OpeningSecretDoorMakesCellWalkableAndFlowFromEntranceReachesSecretChamber()
    {
        int seed = FindSeedWith(p => p.Secrets.Count > 0 && CaveGenerator.Generate(p, p.Seed).SecretDoors.Count > 0);
        yield return BootWithOuting(SampleOuting(seed));

        var cave = Arena.Cave;
        Assert.Greater(cave.SecretDoors.Count, 0, "cave placed at least one secret door");
        var door = cave.SecretDoors[0];
        var secretChamber = cave.Chambers.First(c => c.Secret && c.SecretIndex == 0);

        Assert.IsFalse(door.IsOpen);
        foreach (var (dx, dz) in door.Cells)
            Assert.IsFalse(cave.Walkable(dx, dz), $"secret door cell ({dx},{dz}) starts unwalkable");

        // Longer caves put the secret past the default 70-cell flow radius: search the whole map.
        var flowBefore = CaveFlow.Build(cave, cave.Entrance, cave.Width * cave.Height);
        Assert.Less(flowBefore.DistanceAt(secretChamber.X, secretChamber.Z), 0, "entrance flow cannot reach closed secret chamber");

        Assert.IsTrue(Arena.OpenSecretForTest(0));
        Assert.IsTrue(door.IsOpen);
        foreach (var (dx, dz) in door.Cells)
            Assert.IsTrue(cave.Walkable(dx, dz), $"secret door cell ({dx},{dz}) is walkable after opening");

        var flowAfter = CaveFlow.Build(cave, cave.Entrance, cave.Width * cave.Height);
        Assert.Greater(flowAfter.DistanceAt(secretChamber.X, secretChamber.Z), 0, "entrance flow reaches opened secret chamber");
        Assert.IsTrue(Arena.Notes.Any(n => n.Contains("Pasaje secreto")), "logs Pasaje secreto note");
    }

    [UnityTest]
    public IEnumerator ArenaControlsPanelStartsHiddenInCaveAndArena()
    {
        yield return BootWithOuting(SampleOuting(11));
        Assert.IsFalse(Arena.ControlsHelpOpen, "arena controls panel is hidden on boot in cave mode");

        yield return Press(Key.H);
        Assert.IsTrue(Arena.ControlsHelpOpen, "H toggles controls panel open in cave mode");
        yield return Press(Key.H);
        Assert.IsFalse(Arena.ControlsHelpOpen, "H toggles controls panel closed again");

        Object.Destroy(Arena.gameObject);
        yield return null;
        yield return BootWithOuting(null);
        Assert.IsNull(Arena.Cave);
        Assert.IsFalse(Arena.ControlsHelpOpen, "the controls panel starts closed in the arena too (H opens it)");
    }

    [UnityTest]
    public IEnumerator HostileBarIsHiddenWhenUnlitAndShownWhenLitOrFullyLit()
    {
        var outing = SampleOuting(11);
        outing.Party = Array.Empty<Adventurer>();
        yield return BootWithOuting(outing);
        yield return ClearAllHostiles();

        var (playerSpot, goblinSpot) = FindClearSegment(Arena.Cave, 6f, 8f);
        var goblin = Arena.Spawn(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Seed = 5 }, goblinSpot);
        goblin.SetDormant(0);
        Player.PlaceAt(playerSpot, YawToward(playerSpot, goblinSpot));

        Assert.IsTrue(Arena.PlayerTorchLit);
        Assert.IsTrue(Arena.ShouldShowEnemyBar(goblin), "lit hostile within torch range shows bar");

        yield return Press(Key.T);
        Assert.IsFalse(Arena.PlayerTorchLit);
        Assert.IsFalse(Arena.ShouldShowEnemyBar(goblin), "unlit hostile in dark cave hides bar");

        ArenaBootstrap.CaveFullyLitForTest = true;
        Assert.IsTrue(Arena.ShouldShowEnemyBar(goblin), "CaveFullyLitForTest shows clear-line hostile bar even with torch off");
    }

    [UnityTest]
    public IEnumerator CaveWallFloorAndCeilingMaterialsHaveBaseTextureAndNormalMap()
    {
        yield return BootWithOuting(SampleOuting(11));

        var caveRoot = Arena.CaveRootForTest;
        Assert.IsNotNull(caveRoot);
        var renderers = caveRoot.GetComponentsInChildren<MeshRenderer>(true);

        int wallCount = 0, floorCount = 0, ceilCount = 0;
        foreach (var mr in renderers)
        {
            string n = mr.gameObject.name;
            bool isWall = n.StartsWith("Roca_");
            bool isWetWall = n.StartsWith("RocaMusgo_");
            bool isFloor = n.StartsWith("Suelo_") || n.StartsWith("Hongos_") || n.StartsWith("Cristal_") ||
                           n.StartsWith("Musgo_") || n.StartsWith("Escombros_") || n.StartsWith("SueloParche_");
            bool isCeil = n.StartsWith("Techo_");
            if (!isWall && !isWetWall && !isFloor && !isCeil) continue;

            if (isWall || isWetWall) wallCount++;
            else if (isFloor) floorCount++;
            else ceilCount++;

            var mat = mr.sharedMaterial;
            Assert.IsNotNull(mat, $"{n} has a material");
            Assert.IsNotNull(mat.GetTexture("_BaseMap"), $"{n} material {mat.name} has _BaseMap");
            Assert.IsNotNull(mat.GetTexture("_BumpMap"), $"{n} material {mat.name} has _BumpMap normal map");
            Assert.IsTrue(mat.IsKeywordEnabled("_NORMALMAP"), $"{n} material {mat.name} enables _NORMALMAP");
        }

        Assert.Greater(wallCount, 0, "cave has wall renderers");
        Assert.Greater(floorCount, 0, "cave has floor renderers");
        Assert.Greater(ceilCount, 0, "cave has ceiling renderers");
    }

    [UnityTest]
    public IEnumerator EveryWallVertexRespectsIntrusionAndRecessConstraintsAgainstCaveMap()
    {
        yield return BootWithOuting(SampleOuting(11));

        var cave = Arena.Cave;
        float half = cave.CellSize * 0.5f;
        var filters = Arena.CaveRootForTest.GetComponentsInChildren<MeshFilter>(true);

        int wallMeshCount = 0;
        int checkedVertices = 0;
        foreach (var mf in filters)
        {
            string n = mf.gameObject.name;
            if (!n.StartsWith("Roca_") && !n.StartsWith("RocaMusgo_")) continue;
            var mesh = mf.sharedMesh;
            Assert.IsNotNull(mesh, $"{n} has mesh");
            wallMeshCount++;

            var verts = mesh.vertices;
            var l2w = mf.transform.localToWorldMatrix;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 w = l2w.MultiplyPoint3x4(verts[i]);
                var (cx, cz) = cave.WorldToCell(w.x, w.z);
                bool inWalkable = cave.Walkable(cx, cz);

                float minDistSq = float.MaxValue;
                Vector2 bestClosest = new Vector2(w.x, w.z);
                for (int dz = -3; dz <= 3; dz++)
                for (int dx = -3; dx <= 3; dx++)
                {
                    int nx = cx + dx, nz = cz + dz;
                    if (cave.Walkable(nx, nz) == inWalkable) continue;
                    var (rx, rz) = cave.CellToWorld(nx, nz);
                    float qx = Mathf.Clamp(w.x, rx - half, rx + half);
                    float qz = Mathf.Clamp(w.z, rz - half, rz + half);
                    float dSq = (w.x - qx) * (w.x - qx) + (w.z - qz) * (w.z - qz);
                    if (dSq < minDistSq)
                    {
                        minDistSq = dSq;
                        bestClosest = new Vector2(qx, qz);
                    }
                }

                float dist = Mathf.Sqrt(minDistSq);
                if (inWalkable)
                {
                    float maxIntrusion = w.y < CaveTuningGame.HeadClearHeight
                        ? CaveTuningGame.WallIntrusionLow
                        : CaveTuningGame.WallOverhangMax;
                    Assert.LessOrEqual(dist, maxIntrusion + 1e-3f,
                        $"{n} vertex {w} (y={w.y:0.00}m) intrudes {dist:0.000}m > {maxIntrusion:0.00}m into walkable cell ({cx},{cz})");
                }
                else
                {
                    float maxRecess = CaveTuningGame.WallRecessMax;
                    if (dist > 1e-5f)
                    {
                        Vector2 intoRock = (new Vector2(w.x, w.z) - bestClosest) / dist;
                        var (wcx, wcz) = cave.WorldToCell(bestClosest.x, bestClosest.y);
                        float minThickness = float.MaxValue;
                        float maxCheckSq = (CaveTuningGame.WallRecessMax * 2f) * (CaveTuningGame.WallRecessMax * 2f);
                        for (int dz = -4; dz <= 4; dz++)
                        for (int dx = -4; dx <= 4; dx++)
                        {
                            int bx = wcx + dx, bz = wcz + dz;
                            if (!cave.Walkable(bx, bz)) continue;
                            var (rx, rz) = cave.CellToWorld(bx, bz);
                            float qx = Mathf.Clamp(bestClosest.x, rx - half, rx + half);
                            float qz = Mathf.Clamp(bestClosest.y, rz - half, rz + half);
                            Vector2 delta = new Vector2(qx - bestClosest.x, qz - bestClosest.y);
                            float dSq = delta.sqrMagnitude;
                            if (dSq < 0.01f || dSq >= maxCheckSq || dSq >= minThickness * minThickness) continue;
                            float d = Mathf.Sqrt(dSq);
                            if (Vector2.Dot(delta / d, intoRock) <= 0.35f) continue;
                            Vector2 mid = bestClosest + delta * 0.5f;
                            var (mx, mz) = cave.WorldToCell(mid.x, mid.y);
                            if (cave.Walkable(mx, mz)) continue;
                            minThickness = d;
                        }
                        if (minThickness < CaveTuningGame.WallRecessMax * 2f)
                            maxRecess = Mathf.Max(0.02f, minThickness * CaveTuningGame.ThinRockRecessShare);
                    }
                    Assert.LessOrEqual(dist, maxRecess + 1e-3f,
                        $"{n} vertex {w} recedes {dist:0.000}m > {maxRecess:0.000}m into rock cell ({cx},{cz})");
                }
                checkedVertices++;
            }
        }

        Assert.Greater(wallMeshCount, 0, "sampled at least one wall chunk");
        Assert.Greater(checkedVertices, 0, "sampled wall vertices");
    }

    [UnityTest]
    public IEnumerator CaveCeilingIsNeverBelowMinimumOverWalkableCellsAndChambersAreHigherThanPassages()
    {
        yield return BootWithOuting(SampleOuting(11));

        var cave = Arena.Cave;
        float half = cave.CellSize * 0.5f;
        float minStandSq = CaveTuningGame.MinCeilingWallClearance * CaveTuningGame.MinCeilingWallClearance - 1e-5f;
        var filters = Arena.CaveRootForTest.GetComponentsInChildren<MeshFilter>(true);

        double chamberSum = 0;
        int chamberCount = 0;
        double passageSum = 0;
        int passageCount = 0;

        foreach (var mf in filters)
        {
            if (!mf.gameObject.name.StartsWith("Techo_")) continue;
            var mesh = mf.sharedMesh;
            Assert.IsNotNull(mesh);
            var verts = mesh.vertices;
            var l2w = mf.transform.localToWorldMatrix;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 w = l2w.MultiplyPoint3x4(verts[i]);
                var (cx, cz) = cave.WorldToCell(w.x, w.z);
                if (!cave.Walkable(cx, cz)) continue;

                float minDistSqToRock = float.MaxValue;
                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = cx + dx, nz = cz + dz;
                    if (cave.Walkable(nx, nz)) continue;
                    var (rx, rz) = cave.CellToWorld(nx, nz);
                    float qx = Mathf.Clamp(w.x, rx - half, rx + half);
                    float qz = Mathf.Clamp(w.z, rz - half, rz + half);
                    float dSq = (w.x - qx) * (w.x - qx) + (w.z - qz) * (w.z - qz);
                    if (dSq < minDistSqToRock) minDistSqToRock = dSq;
                }

                if (minDistSqToRock >= minStandSq)
                    Assert.GreaterOrEqual(w.y, CaveTuningGame.MinCeilingHeight - 1e-4f,
                        $"ceiling vertex at ({w.x:0.0},{w.z:0.0}) is below {CaveTuningGame.MinCeilingHeight}m");

                if (cave.ChamberAt(cx, cz) >= 0)
                {
                    chamberSum += w.y;
                    chamberCount++;
                }
                else
                {
                    passageSum += w.y;
                    passageCount++;
                }
            }
        }

        Assert.Greater(chamberCount, 0, "sampled ceiling vertices over chambers");
        Assert.Greater(passageCount, 0, "sampled ceiling vertices over passages");
        double chamberAvg = chamberSum / chamberCount;
        double passageAvg = passageSum / passageCount;
        Assert.Greater(chamberAvg, passageAvg, $"chamber ceiling avg ({chamberAvg:0.00}m) is higher than passage avg ({passageAvg:0.00}m)");
    }

    [UnityTest]
    public IEnumerator CaveRockPropsRespectCapsAndNeverSitOnWalkableCellCentre()
    {
        int seed = FindSeedWith(p => CaveGenerator.Generate(p, p.Seed).Features.Exists(f => f.Kind == CaveFeatureKind.FallenRocks));
        yield return BootWithOuting(SampleOuting(seed));

        var cave = Arena.Cave;
        var props = Arena.CaveRockPropsForTest;
        Assert.LessOrEqual(props.Count, CaveTuningGame.RockPropsPerCaveMax, "rock props never exceed RockPropsPerCaveMax");

        int boulders = 0;
        foreach (var go in props)
        {
            Assert.IsNotNull(go);
            if (go.name.Contains("boulder_01")) boulders++;

            Vector3 p = go.transform.position;
            var (cx, cz) = cave.WorldToCell(p.x, p.z);
            if (cave.Walkable(cx, cz))
            {
                var (wx, wz) = cave.CellToWorld(cx, cz);
                float distToCentre = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(wx, wz));
                Assert.GreaterOrEqual(distToCentre, CaveTuningGame.RockPropMinCentreClearance - 1e-3f,
                    $"rock prop {go.name} at {p} sits too close ({distToCentre:0.000}m) to walkable cell ({cx},{cz}) centre");
            }
        }

        Assert.LessOrEqual(boulders, CaveTuningGame.BouldersPerCaveMax, "boulders never exceed BouldersPerCaveMax");
    }

    [UnityTest]
    public IEnumerator PassageRoofFormsAnArchWithIntermediateHeightsAndSpan()
    {
        yield return BootWithOuting(SampleOuting(11));

        var cave = Arena.Cave;
        (int X, int Z)? chosenCell = null;
        float bestChamberMargin = -1f;

        for (int p = 0; p < cave.Passages.Count; p++)
        {
            var cl = cave.Passages[p].CentreLine;
            for (int i = 0; i < cl.Count; i++)
            {
                var (px, pz) = cl[i];
                if (!cave.Walkable(px, pz) || cave.ChamberAt(px, pz) >= 0) continue;
                var (wx, wz) = cave.CellToWorld(px, pz);
                float minMargin = float.MaxValue;
                for (int c = 0; c < cave.Chambers.Count; c++)
                {
                    var ch = cave.Chambers[c];
                    var (cx, cz) = cave.CellToWorld(ch.X, ch.Z);
                    float margin = Vector2.Distance(new Vector2(wx, wz), new Vector2(cx, cz)) - ch.Radius * cave.CellSize;
                    if (margin < minMargin) minMargin = margin;
                }
                if (minMargin > bestChamberMargin)
                {
                    bestChamberMargin = minMargin;
                    chosenCell = (px, pz);
                }
            }
        }

        Assert.IsTrue(chosenCell.HasValue, "found a passage cell");
        var (tx, tz) = cave.CellToWorld(chosenCell.Value.X, chosenCell.Value.Z);
        Vector2 sliceCentre = new Vector2(tx, tz);
        const float SliceRadius = 2.2f;

        var roofYs = new List<float>();
        float topWallMaxY = float.MinValue;
        var filters = Arena.CaveRootForTest.GetComponentsInChildren<MeshFilter>(true);

        foreach (var mf in filters)
        {
            string n = mf.gameObject.name;
            bool isRoof = n.StartsWith("Techo_");
            bool isWall = n.StartsWith("Roca_") || n.StartsWith("RocaMusgo_");
            if (!isRoof && !isWall) continue;
            var mesh = mf.sharedMesh;
            if (!mesh) continue;
            var verts = mesh.vertices;
            var l2w = mf.transform.localToWorldMatrix;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 w = l2w.MultiplyPoint3x4(verts[i]);
                if (Vector2.Distance(new Vector2(w.x, w.z), sliceCentre) > SliceRadius) continue;
                if (isRoof) roofYs.Add(w.y);
                else if (w.y > topWallMaxY) topWallMaxY = w.y;
            }
        }

        Assert.Greater(roofYs.Count, 8, "passage cross-section has multiple roof vertices");
        Assert.Greater(topWallMaxY, 0f, "passage cross-section has wall vertices");

        float minY = roofYs.Min();
        float maxY = roofYs.Max();
        float span = maxY - minY;
        Assert.GreaterOrEqual(span, 0.4f, $"passage roof cross-section spans {span:0.00}m (expected >= 0.40m)");
        Assert.LessOrEqual(minY, topWallMaxY + 0.15f, $"lowest roof height ({minY:0.00}m) meets top wall ring ({topWallMaxY:0.00}m)");
        Assert.Greater(maxY, topWallMaxY + 0.20f, $"passage apex ({maxY:0.00}m) rises clearly above top wall ring ({topWallMaxY:0.00}m)");

        bool hasLow = false, hasMid = false, hasHigh = false;
        float t1 = minY + span / 3f;
        float t2 = minY + 2f * span / 3f;
        for (int i = 0; i < roofYs.Count; i++)
        {
            float y = roofYs[i];
            if (y <= t1) hasLow = true;
            else if (y < t2) hasMid = true;
            else hasHigh = true;
        }
        Assert.IsTrue(hasLow && hasMid && hasHigh, $"passage arch has vertices across all height bands [{minY:0.00}..{maxY:0.00}]");
    }

    [UnityTest]
    public IEnumerator CaveWallHasNoStraightRunLongerThanTwoMetres()
    {
        yield return BootWithOuting(SampleOuting(11));

        var adj = new Dictionary<(int, int), List<(int, int)>>();
        var posByKey = new Dictionary<(int, int), Vector2>();
        var filters = Arena.CaveRootForTest.GetComponentsInChildren<MeshFilter>(true);

        (int, int) KeyOf(Vector2 p) => (Mathf.RoundToInt(p.x * 1000f), Mathf.RoundToInt(p.y * 1000f));

        foreach (var mf in filters)
        {
            string n = mf.gameObject.name;
            if (!n.StartsWith("Roca_") && !n.StartsWith("RocaMusgo_")) continue;
            var mesh = mf.sharedMesh;
            if (!mesh) continue;
            var verts = mesh.vertices;
            var tris = mesh.triangles;
            var l2w = mf.transform.localToWorldMatrix;

            void AddEdge(int ia, int ib)
            {
                Vector3 wa = l2w.MultiplyPoint3x4(verts[ia]);
                Vector3 wb = l2w.MultiplyPoint3x4(verts[ib]);
                if (wa.y >= -0.02f || wb.y >= -0.02f) return;
                Vector2 pa = new Vector2(wa.x, wa.z);
                Vector2 pb = new Vector2(wb.x, wb.z);
                if ((pa - pb).sqrMagnitude < 1e-6f) return;
                var ka = KeyOf(pa);
                var kb = KeyOf(pb);
                if (ka == kb) return;
                posByKey[ka] = pa;
                posByKey[kb] = pb;
                if (!adj.TryGetValue(ka, out var la)) adj[ka] = la = new List<(int, int)>(2);
                if (!la.Contains(kb)) la.Add(kb);
                if (!adj.TryGetValue(kb, out var lb)) adj[kb] = lb = new List<(int, int)>(2);
                if (!lb.Contains(ka)) lb.Add(ka);
            }

            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                AddEdge(tris[t], tris[t + 1]);
                AddEdge(tris[t + 1], tris[t + 2]);
                AddEdge(tris[t + 2], tris[t]);
            }
        }

        Assert.Greater(adj.Count, 20, "extracted bottom-ring wall outline points from meshes");

        var visitedEdges = new HashSet<((int, int), (int, int))>();
        int checkedRuns = 0;

        foreach (var startKey in adj.Keys)
        {
            var neighbors = adj[startKey];
            for (int s = 0; s < neighbors.Count; s++)
            {
                var firstNext = neighbors[s];
                var edgeKey = startKey.CompareTo(firstNext) < 0 ? (startKey, firstNext) : (firstNext, startKey);
                if (!visitedEdges.Add(edgeKey)) continue;

                var chain = new List<Vector2> { posByKey[startKey], posByKey[firstNext] };
                var prev = startKey;
                var cur = firstNext;

                while (true)
                {
                    if (!adj.TryGetValue(cur, out var nextList)) break;
                    (int, int)? pick = null;
                    for (int k = 0; k < nextList.Count; k++)
                    {
                        var cand = nextList[k];
                        if (cand == prev) continue;
                        var ek = cur.CompareTo(cand) < 0 ? (cur, cand) : (cand, cur);
                        if (visitedEdges.Contains(ek)) continue;
                        pick = cand;
                        visitedEdges.Add(ek);
                        break;
                    }
                    if (!pick.HasValue) break;
                    chain.Add(posByKey[pick.Value]);
                    prev = cur;
                    cur = pick.Value;
                }

                for (int i = 0; i + 2 < chain.Count; i++)
                {
                    float arcLen = 0f;
                    int j = i;
                    while (j + 1 < chain.Count && arcLen < 2.0f)
                    {
                        arcLen += Vector2.Distance(chain[j], chain[j + 1]);
                        j++;
                    }
                    if (arcLen < 2.0f) break;

                    float totalTurnDeg = 0f;
                    for (int k = i; k + 2 <= j; k++)
                    {
                        Vector2 d0 = chain[k + 1] - chain[k];
                        Vector2 d1 = chain[k + 2] - chain[k + 1];
                        if (d0.sqrMagnitude > 1e-8f && d1.sqrMagnitude > 1e-8f)
                            totalTurnDeg += Vector2.Angle(d0, d1);
                    }
                    Assert.Greater(totalTurnDeg, 2.0f, $"wall outline run starting at {chain[i]} of length {arcLen:0.00}m only turned {totalTurnDeg:0.00} deg");
                    checkedRuns++;
                }
            }
        }

        Assert.Greater(checkedRuns, 20, "verified wall outline direction changes over >= 20 two-metre runs");
    }

    [UnityTest]
    public IEnumerator CaveWaterHasSingleSurfaceHeightAndNoVerticalStepFaces()
    {
        int seed = FindSeedWith(p =>
        {
            var c = CaveGenerator.Generate(p, p.Seed);
            for (int i = 0; i < c.Cells.Length; i++)
                if (c.Cells[i] == CaveCell.Water) return true;
            return false;
        });
        yield return BootWithOuting(SampleOuting(seed));

        var cave = Arena.Cave;
        var filters = Arena.CaveRootForTest.GetComponentsInChildren<MeshFilter>(true);

        int waterMeshCount = 0;
        int waterVerts = 0;
        float expectedY = -CaveTuningGame.WaterSurfaceDrop;
        int checkedBedTris = 0;

        foreach (var mf in filters)
        {
            string n = mf.gameObject.name;
            bool isWater = n.StartsWith("Agua_");
            bool isFloor = n.StartsWith("Suelo_") || n.StartsWith("Hongos_") || n.StartsWith("Cristal_") ||
                           n.StartsWith("Musgo_") || n.StartsWith("Escombros_") || n.StartsWith("SueloParche_");
            if (!isWater && !isFloor) continue;

            var mesh = mf.sharedMesh;
            if (!mesh) continue;
            var verts = mesh.vertices;
            var tris = mesh.triangles;
            var l2w = mf.transform.localToWorldMatrix;

            if (isWater)
            {
                waterMeshCount++;
                for (int i = 0; i < verts.Length; i++)
                {
                    Vector3 w = l2w.MultiplyPoint3x4(verts[i]);
                    Assert.AreEqual(expectedY, w.y, 1e-4f, $"{n} water surface vertex at {w} deviates from {expectedY:0.000}m");
                    waterVerts++;
                }
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    Vector3 a = l2w.MultiplyPoint3x4(verts[tris[t]]);
                    Vector3 b = l2w.MultiplyPoint3x4(verts[tris[t + 1]]);
                    Vector3 c = l2w.MultiplyPoint3x4(verts[tris[t + 2]]);
                    Vector3 norm = Vector3.Cross(b - a, c - a);
                    if (norm.sqrMagnitude > 1e-10f)
                        Assert.Greater(norm.normalized.y, 0.99f, $"{n} water surface triangle is not flat horizontal");
                }
                continue;
            }

            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                Vector3 a = l2w.MultiplyPoint3x4(verts[tris[t]]);
                Vector3 b = l2w.MultiplyPoint3x4(verts[tris[t + 1]]);
                Vector3 c = l2w.MultiplyPoint3x4(verts[tris[t + 2]]);
                Vector3 mid = (a + b + c) / 3f;
                var (cx, cz) = cave.WorldToCell(mid.x, mid.z);

                bool nearWater = false;
                for (int dz = -2; dz <= 2 && !nearWater; dz++)
                for (int dx = -2; dx <= 2; dx++)
                    if (cave.Cell(cx + dx, cz + dz) == CaveCell.Water) { nearWater = true; break; }
                if (!nearWater) continue;

                Vector3 norm = Vector3.Cross(b - a, c - a);
                if (norm.sqrMagnitude > 1e-10f)
                {
                    Assert.Greater(Mathf.Abs(norm.normalized.y), 0.35f,
                        $"{n} floor/bed triangle near water at {mid} has vertical step normal {norm.normalized}");
                    checkedBedTris++;
                }
            }
        }

        Assert.Greater(waterMeshCount, 0, "cave has water surface meshes");
        Assert.Greater(waterVerts, 0, "water surface has vertices");
        Assert.Greater(checkedBedTris, 0, "verified water bed and shore triangles have no vertical steps");
    }

    [UnityTest]
    public IEnumerator CaveBuildForSampleOutingCompletesUnderSixSeconds()
    {
        var sw = Stopwatch.StartNew();
        yield return BootWithOuting(SampleOuting(11));
        sw.Stop();

        Assert.IsNotNull(Arena.Cave);
        Assert.Greater(Arena.LastCaveBuildSeconds, 0f, "LastCaveBuildSeconds is recorded by BuildCave");
        Assert.Less(Arena.LastCaveBuildSeconds, 6f,
            $"BuildCave took {Arena.LastCaveBuildSeconds:0.00}s (budget {CaveTuningGame.CaveBuildBudgetSeconds:0.00}s, test cap 6.00s)");
        Assert.Less((float)sw.Elapsed.TotalSeconds, 10f,
            $"full sample outing boot took {sw.Elapsed.TotalSeconds:0.00}s");
    }

    static readonly string CaveScreenshotFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "cueva"));

    // Trailer clip: walking with the torch down the spine passage into the giant cavern. Frames in Logs/trailer/5_cueva,
    // encoded by herramientas/blender/trailer_montaje.py.
    [UnityTest, Timeout(900000)]
    public IEnumerator RecordTrailerCave()
    {
        const int Fps = 30, Frames = 210;
        int seed = FindSeedWith(p => CaveGenerator.Generate(p, p.Seed).Chambers.Exists(c => c.Giant));
        yield return BootWithOuting(SampleOuting(seed));
        yield return WaitUntilUnscaled(() => Arena.Cave != null && Arena.CaveRootForTest != null, 5f, "cave is built");
        Player.GodMode = true;
        var cave = Arena.Cave;
        var giant = cave.Chambers.First(c => c.Giant);
        var line = cave.Passages.First(p => p.OnSpine && p.To == giant.Id).CentreLine;
        var path = line.Select(c => { var (x, z) = cave.CellToWorld(c.X, c.Z); return new Vector3(x, 0f, z); }).ToList();
        var (gx, gz) = cave.CellToWorld(giant.X, giant.Z);
        path.Add(Vector3.Lerp(path[path.Count - 1], new Vector3(gx, 0f, gz), 0.6f));
        Vector3 At(float t)
        {
            float f = Mathf.Clamp01(t) * (path.Count - 1);
            int i = Mathf.Min((int)f, path.Count - 2);
            return Vector3.Lerp(path[i], path[i + 1], f - i);
        }
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "trailer", "5_cueva"));
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        Time.captureFramerate = Fps;
        Vector3 look = At(0.08f), last = At(0f);
        var bob = new ViewBob(); // the game's step bob, which the player's own walking would drive
        for (int i = 0; i < Frames; i++)
        {
            float t = Mathf.Lerp(0f, 0.8f, i / (Frames - 1f)); // stops at the cavern's mouth, before the dark
            Vector3 foot = At(t);
            bob.Tick(Vector3.Distance(foot, last) * Fps, true, 1f / Fps);
            last = foot;
            look = Vector3.Lerp(look, At(t + 0.12f), 0.08f);
            Player.PlaceAt(foot, YawToward(foot, look)); // the torch walks with the eye
            Player.LookAt(look + Vector3.up * 1.4f);
            yield return null;
            var view = Player.View.transform; // the player's own eye, so the arms sit where they do in play
            var eye = view.position + view.parent.rotation * bob.Offset;
            var image = Render("cave", eye, eye + view.forward, 65f, 1920, 1080, 1000f, null);
            File.WriteAllBytes(Path.Combine(folder, $"f{i + 1:0000}.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
        Time.captureFramerate = 0;
    }

    void Capture(string name, Vector3 from, Vector3 lookAt, float fov = 60f)
    {
        var image = Render(name, from, lookAt, fov, 1600, 900, 1000f, null);
        string path = Path.Combine(CaveScreenshotFolder, name + ".png");
        File.WriteAllBytes(path, image.EncodeToPNG());
        Object.Destroy(image);
        Debug.Log($"[QA] cueva: {path}");
    }

    Texture2D Render(string name, Vector3 from, Vector3 lookAt, float fov, int width, int height, float far, Color? background)
    {
        _ = name;
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = far;
        if (background is Color color) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = color; }
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }

        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        image.Apply();
        RenderTexture.active = null;

        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }

    [UnityTest]
    public IEnumerator CaptureGiantCavernAndStealthEntrance()
    {
        int seed = FindSeedWith(p =>
        {
            var map = CaveGenerator.Generate(p, p.Seed);
            return map.Chambers.Exists(c => c.Giant)
                && map.Chambers.Exists(c => c.OnSpine && !c.Giant && c.Kind == DungeonRoomKind.Combat);
        });
        yield return BootWithOuting(SampleOuting(seed));
        yield return WaitUntilUnscaled(() => Arena.Cave != null && Arena.CaveRootForTest != null, 5f, "cave is built");
        Player.GodMode = true;

        Directory.CreateDirectory(CaveScreenshotFolder);
        var cave = Arena.Cave;
        var giant = cave.Chambers.First(c => c.Giant);
        var firstCombat = cave.Chambers
            .Where(c => c.OnSpine && !c.Giant && c.Kind == DungeonRoomKind.Combat)
            .OrderBy(c => c.Id)
            .First();

        IEnumerator CaptureFromSpineEntrance(CaveChamber chamber, string fileName)
        {
            var passage = cave.Passages.First(p => p.OnSpine && p.To == chamber.Id);
            var entryCell = passage.CentreLine[passage.CentreLine.Count - 1];
            var (ex, ez) = cave.CellToWorld(entryCell.X, entryCell.Z);
            var (cx, cz) = cave.CellToWorld(chamber.X, chamber.Z);
            var floorSpot = new Vector3(ex, 0f, ez);
            var camFrom = new Vector3(ex, 1.6f, ez);
            var camLookAt = new Vector3(cx, 1.6f, cz);
            Player.PlaceAt(floorSpot, YawToward(camFrom, camLookAt));
            yield return null;
            Capture(fileName, camFrom, camLookAt);
        }

        // (a) Eye-height view from the last centre-line cell of the spine passage entering the giant chamber.
        yield return CaptureFromSpineEntrance(giant, "caverna_desde_la_entrada");

        // (b) Overhead view inside the giant chamber with a temporary range-60 point light at the camera.
        var (gx, gz) = cave.CellToWorld(giant.X, giant.Z);
        float southOffset = 0.6f * giant.Radius * cave.CellSize;
        var overheadFrom = new Vector3(gx, 8f, gz - southOffset); // the dome is lower toward the wall: 12 m could be above the roof here
        var overheadLookAt = new Vector3(gx, 0f, gz);
        var tempLightGo = new GameObject("TempGiantCavernLight");
        Light pointLight = null;
        try
        {
            tempLightGo.transform.position = overheadFrom;
            pointLight = tempLightGo.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.range = 60f;
            pointLight.intensity = 150f;
            pointLight.color = Color.white;
            pointLight.shadows = LightShadows.None;
            yield return null;
            Capture("caverna_desde_arriba", overheadFrom, overheadLookAt);
        }
        finally
        {
            if (pointLight) pointLight.enabled = false;
            Object.Destroy(tempLightGo);
        }

        // (c) Eye-height view from the spine passage entering the first non-giant Combat chamber.
        yield return CaptureFromSpineEntrance(firstCombat, "sala_de_combate_entrada");

        Assert.IsTrue(File.Exists(Path.Combine(CaveScreenshotFolder, "caverna_desde_la_entrada.png")), "caverna_desde_la_entrada.png exists");
        Assert.IsTrue(File.Exists(Path.Combine(CaveScreenshotFolder, "caverna_desde_arriba.png")), "caverna_desde_arriba.png exists");
        Assert.IsTrue(File.Exists(Path.Combine(CaveScreenshotFolder, "sala_de_combate_entrada.png")), "sala_de_combate_entrada.png exists");
    }

    int FindClearVeinCellIndex()
    {
        var cave = Arena.Cave;
        float clearRange = OutingTuning.InteractRange + 0.75f;
        for (int i = 0; i < Arena.CaveVeinCellCountForTest; i++)
        {
            if (!Arena.TryGetVeinCellForTest(i, out var walkSpot, out _, out _, out bool mined, out _)) continue;
            if (mined) continue;

            bool blocked = false;
            for (int c = 0; c < cave.Chambers.Count && !blocked; c++)
            {
                var ch = cave.Chambers[c];
                if (ch.Kind != DungeonRoomKind.Safe && ch.Kind != DungeonRoomKind.Chest && ch.Kind != DungeonRoomKind.Core) continue;
                var (cx, cz) = cave.CellToWorld(ch.X, ch.Z);
                if (Vector2.Distance(new Vector2(walkSpot.x, walkSpot.z), new Vector2(cx, cz)) < clearRange)
                    blocked = true;
            }
            for (int d = 0; d < cave.SecretDoors.Count && !blocked; d++)
            {
                var door = cave.SecretDoors[d];
                for (int s = 0; s < door.Cells.Count && !blocked; s++)
                {
                    var (sx, sz) = cave.CellToWorld(door.Cells[s].X, door.Cells[s].Z);
                    if (Vector2.Distance(new Vector2(walkSpot.x, walkSpot.z), new Vector2(sx, sz)) < clearRange)
                        blocked = true;
                }
            }
            if (!blocked) return i;
        }
        return Arena.CaveVeinCellCountForTest > 0 ? 0 : -1;
    }

    void KillAllHostiles()
    {
        foreach (var e in Arena.Enemies.ToArray())
            if (e && !e.Ally && e.Alive) e.KillForTest();
    }

    [UnityTest]
    public IEnumerator MiningVeinCellAddsResourceOrStoneToHaulAndCannotBeMinedTwice()
    {
        int seed = FindSeedWith(p => CaveGenerator.Generate(p, p.Seed).Veins.Count > 0);
        yield return BootWithOuting(SampleOuting(seed));
        yield return WaitUntilUnscaled(() => Arena.Cave != null && Arena.CaveRootForTest != null, 5f, "cave is built");
        KillAllHostiles();
        Arena.OutingHaul.Resources.Clear(); // kills drop loot: these tests count only what mining adds

        int cellIdx = FindClearVeinCellIndex();
        Assert.GreaterOrEqual(cellIdx, 0, "cave has at least one visible mineable vein cell");
        Assert.IsTrue(Arena.TryGetVeinCellForTest(cellIdx, out var walkSpot, out var wallSpot, out _, out bool minedBefore, out var visualBefore));
        Assert.IsFalse(minedBefore);
        Assert.IsNotNull(visualBefore);

        int totalCells = Arena.CaveVeinCellCountForTest;
        var visualsBefore = new GameObject[totalCells];
        var oresBefore = new CaveOre[totalCells];
        for (int i = 0; i < totalCells; i++)
            Arena.TryGetVeinCellForTest(i, out _, out _, out oresBefore[i], out _, out visualsBefore[i]);

        Player.PlaceAt(walkSpot, YawToward(walkSpot, wallSpot));
        yield return null;

        Time.timeScale = 4f;
        KeyDown(Key.E);
        yield return WaitUntilUnscaled(() => Arena.IsMining, 1.5f, "mining starts when holding E next to vein");
        Assert.AreEqual(MoveNoise.Fighting, Player.Noise, "mining produces fighting-level noise");

        yield return WaitUntilUnscaled(() => Arena.OutingHaul.TotalResourceUnits > 0,
            GatherTuning.MineSeconds + 1f, "vein cell finishes mining");

        int minedIdx = -1;
        GameObject visualAfter = null;
        for (int i = 0; i < totalCells; i++)
        {
            if (Arena.TryGetVeinCellForTest(i, out _, out _, out _, out bool isMined, out var vis) && isMined)
            {
                minedIdx = i;
                visualAfter = vis;
                break;
            }
        }
        Assert.GreaterOrEqual(minedIdx, 0, "a vein cell is marked mined");

        int haulAfterFirst = Arena.OutingHaul.TotalResourceUnits;
        Assert.Greater(haulAfterFirst, 0, "mining adds ore and/or stone to OutingHaul");
        string expectedOreId = CaveGenerator.ResourceIdFor(oresBefore[minedIdx]);
        foreach (var pair in Arena.OutingHaul.Resources)
            Assert.IsTrue(pair.Key == expectedOreId || pair.Key == Guild.StoneId,
                $"unexpected mined resource id '{pair.Key}'");

        Assert.IsNotNull(visualAfter);
        Assert.AreNotSame(visualsBefore[minedIdx], visualAfter);
        Assert.IsTrue(visualAfter.name.StartsWith("VetaEscombro_"), $"mined cell replaced by rubble ({visualAfter.name})");

        // Mark any adjacent sibling vein cells within InteractRange as mined so the second hold specifically tests the spent cell.
        float range = OutingTuning.InteractRange + 1.5f;
        for (int v = 0; v < Arena.Cave.Veins.Count; v++)
        {
            var vein = Arena.Cave.Veins[v];
            for (int c = 0; c < vein.Cells.Count; c++)
            {
                var cell = vein.Cells[c];
                var (cx, cz) = Arena.Cave.CellToWorld(cell.X, cell.Z);
                if (Vector2.Distance(new Vector2(walkSpot.x, walkSpot.z), new Vector2(cx, cz)) <= range)
                    vein.MinedCells.Add(cell);
            }
        }

        KeyUp(Key.E);
        yield return null;
        yield return null;

        KeyDown(Key.E);
        float waitUntil = Time.time + 1.2f;
        while (Time.time < waitUntil) yield return null;
        Assert.IsFalse(Arena.IsMining, "spent vein cell cannot be mined a second time");
        Assert.AreEqual(haulAfterFirst, Arena.OutingHaul.TotalResourceUnits, "haul does not grow on a spent cell");
        KeyUp(Key.E);
    }

    [UnityTest]
    public IEnumerator BlowCancelsMiningInProgress()
    {
        int seed = FindSeedWith(p => CaveGenerator.Generate(p, p.Seed).Veins.Count > 0);
        yield return BootWithOuting(SampleOuting(seed));
        yield return WaitUntilUnscaled(() => Arena.Cave != null && Arena.CaveRootForTest != null, 5f, "cave is built");
        KillAllHostiles();
        Arena.OutingHaul.Resources.Clear(); // kills drop loot: these tests count only what mining adds

        int cellIdx = FindClearVeinCellIndex();
        Assert.GreaterOrEqual(cellIdx, 0, "cave has a mineable vein cell");
        Assert.IsTrue(Arena.TryGetVeinCellForTest(cellIdx, out var walkSpot, out var wallSpot, out _, out _, out _));

        Player.PlaceAt(walkSpot, YawToward(walkSpot, wallSpot));
        yield return null;

        Time.timeScale = 4f;
        KeyDown(Key.E);
        yield return WaitUntilUnscaled(() => Arena.IsMining && Arena.MineProgress >= 0.25f, 2f, "mining reaches partial progress");

        var blow = new EnemyAttack { Id = "golpe_prueba", Damage = 10f };
        Player.ReceiveAttack(null, blow, 10f, false, Player.transform.position + Player.Forward);

        Assert.IsFalse(Arena.IsMining, "a blow cancels active mining immediately");
        Assert.AreEqual(0f, Arena.MineProgress, 1e-4f);

        // Even while E stays held, mining remains cancelled until E is released.
        for (int f = 0; f < 5; f++) yield return null;
        Assert.IsFalse(Arena.IsMining, "mining stays cancelled until E is released");
        Assert.AreEqual(0, Arena.OutingHaul.TotalResourceUnits);
        Assert.IsTrue(Arena.TryGetVeinCellForTest(cellIdx, out _, out _, out _, out bool mined, out _));
        Assert.IsFalse(mined);
        KeyUp(Key.E);
    }

    [UnityTest]
    public IEnumerator WithoutPickaxeHoldingEDoesNotMine()
    {
        int seed = FindSeedWith(p => CaveGenerator.Generate(p, p.Seed).Veins.Count > 0);
        var outing = SampleOuting(seed);
        outing.HasPickaxe = false;
        yield return BootWithOuting(outing);
        yield return WaitUntilUnscaled(() => Arena.Cave != null && Arena.CaveRootForTest != null, 5f, "cave is built");
        KillAllHostiles();
        Arena.OutingHaul.Resources.Clear(); // kills drop loot: these tests count only what mining adds

        int cellIdx = FindClearVeinCellIndex();
        Assert.GreaterOrEqual(cellIdx, 0, "cave has a mineable vein cell");
        Assert.IsTrue(Arena.TryGetVeinCellForTest(cellIdx, out var walkSpot, out var wallSpot, out _, out _, out _));

        Player.PlaceAt(walkSpot, YawToward(walkSpot, wallSpot));
        yield return null;

        Time.timeScale = 4f;
        KeyDown(Key.E);
        float waitUntil = Time.time + GatherTuning.MineSeconds + 0.6f;
        while (Time.time < waitUntil)
        {
            Assert.IsFalse(Arena.IsMining, "cannot mine without a pickaxe");
            yield return null;
        }
        KeyUp(Key.E);

        Assert.AreEqual(0, Arena.OutingHaul.TotalResourceUnits);
        Assert.IsTrue(Arena.TryGetVeinCellForTest(cellIdx, out _, out _, out _, out bool mined, out _));
        Assert.IsFalse(mined);
        Assert.IsTrue(Arena.Notes.Any(n => n.Contains("Necesitas un pico")), "logs Spanish no-pickaxe prompt");
    }
}
