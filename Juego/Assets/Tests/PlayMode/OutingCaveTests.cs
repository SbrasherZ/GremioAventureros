using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
        yield return SceneManager.LoadSceneAsync(ArenaBootstrap.SceneName);
        Arena = Object.FindAnyObjectByType<ArenaBootstrap>();
        if (!Arena)
        {
            typeof(ArenaBootstrap).GetMethod("Boot", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            Arena = Object.FindAnyObjectByType<ArenaBootstrap>();
        }
        yield return null; // Start
        yield return null;
        Player = Arena.Player;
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

        var (playerSpot, goblinSpot) = FindClearSegment(Arena.Cave, 8.6f, 9.4f);
        var goblin = Arena.Spawn(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Seed = 5 }, goblinSpot);
        goblin.SetDormant(0);
        goblin.PlaceAt(goblinSpot, YawToward(playerSpot, goblinSpot)); // facing away from playerSpot
        Vector3 home = goblin.HomePosition;

        // Pick a lateral or backward direction from playerSpot so running does not close into the goblin's face.
        var toGoblin = (goblinSpot - playerSpot).normalized;
        var lateral = Vector3.Cross(Vector3.up, toGoblin).normalized;
        Vector3 runDir = Arena.Inside(playerSpot + lateral * 2f, ArenaPlayer.Radius) ? lateral
            : Arena.Inside(playerSpot - lateral * 2f, ArenaPlayer.Radius) ? -lateral
            : -toGoblin;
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
        yield return BootWithOuting(SampleOuting(11));

        Assert.IsTrue(RenderSettings.fog, "fog is enabled in dark cave");
        Assert.AreEqual(CaveTuningGame.CaveFogDensity, RenderSettings.fogDensity, 1e-5f);
        Assert.AreEqual(CaveTuningGame.CaveDarkAmbient, RenderSettings.ambientLight);
        Assert.IsTrue(Arena.PlayerTorchLit, "player torch starts lit");
        Assert.IsNotNull(Arena.PlayerTorchLight);
        Assert.IsTrue(Arena.PlayerTorchLight.enabled, "player torch light starts enabled");
        Assert.AreEqual(CaveTuningGame.TorchRange, Arena.PlayerTorchLight.range, 1e-4f);
        Assert.AreEqual(CaveTuningGame.CompanionTorchRange, Arena.Party[0].GetComponentInChildren<Light>(true).range, 1e-4f);

        yield return Press(Key.T);
        Assert.IsFalse(Arena.PlayerTorchLit, "T turns torch off");
        Assert.IsFalse(Arena.PlayerTorchLight.enabled);

        yield return Press(Key.T);
        Assert.IsTrue(Arena.PlayerTorchLit, "T turns torch back on");
        Assert.IsTrue(Arena.PlayerTorchLight.enabled);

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

        var flowBefore = CaveFlow.Build(cave, cave.Entrance);
        Assert.Less(flowBefore.DistanceAt(secretChamber.X, secretChamber.Z), 0, "entrance flow cannot reach closed secret chamber");

        Assert.IsTrue(Arena.OpenSecretForTest(0));
        Assert.IsTrue(door.IsOpen);
        foreach (var (dx, dz) in door.Cells)
            Assert.IsTrue(cave.Walkable(dx, dz), $"secret door cell ({dx},{dz}) is walkable after opening");

        var flowAfter = CaveFlow.Build(cave, cave.Entrance);
        Assert.Greater(flowAfter.DistanceAt(secretChamber.X, secretChamber.Z), 0, "entrance flow reaches opened secret chamber");
        Assert.IsTrue(Arena.Notes.Any(n => n.Contains("Pasaje secreto")), "logs Pasaje secreto note");
    }

    [UnityTest]
    public IEnumerator ArenaControlsPanelIsHiddenInCaveModeAndShownInArena()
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
        Assert.IsTrue(Arena.ControlsHelpOpen, "arena controls panel is shown in normal arena mode");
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
}
