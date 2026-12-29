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

public class OutingArenaTests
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
        ArenaBootstrap.OutingUsesCave = false;
        Random.InitState(20261118);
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
        Outing.Current = null;
        Outing.PendingReturn = null;
        Time.timeScale = 1;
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

    IEnumerator Press(Key k)
    {
        InputSystem.QueueStateEvent(Keys, new KeyboardState(k));
        yield return null;
        InputSystem.QueueStateEvent(Keys, new KeyboardState());
        yield return null;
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
        var mission = new Mission("Limpiar mazmorra de rango F", Rank.F, true, 400, difficulty);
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

    // Panel C and Alt + number are the practice arena's; a real outing fights with the guild's own skills and passives.
    [UnityTest]
    public IEnumerator ARealOutingClosesTheTestPanelAndUsesTheChosenSkillsAndPassives()
    {
        var stats = new StatBlock(6);
        var guild = new Guild();
        guild.AwaitClassChoice();
        guild.ChooseClass(AdventurerClass.Warrior); // its starter sword
        ArenaBootstrap.BossGear = guild.PlayerGear;
        ArenaBootstrap.BossStats = stats;
        ArenaBootstrap.BossClass = AdventurerClass.Warrior;
        ArenaBootstrap.BossSkillPicks = new[] { "breaker" };
        ArenaBootstrap.BossPassives = new Dictionary<string, int> { ["AnvilArm"] = 3 };
        try
        {
            yield return BootWithOuting(SampleOuting());
            Assert.IsFalse(Arena.PracticeArena);
            Assert.AreEqual("breaker", Player.Skills.Slots[1].Id);
            Assert.IsTrue(Player.Skills.Unlocked(1, 6) && Player.Skills.Unchosen(2));
            Assert.AreEqual(3, Player.Passives.Build.Rank(PassiveId.AnvilArm));
            int loadout = Arena.LoadoutIndex;
            yield return Press(Key.C);
            Assert.IsFalse(Arena.BuildPanelOpen);
            InputSystem.QueueStateEvent(Keys, new KeyboardState(Key.LeftAlt, Key.Digit3));
            yield return null;
            InputSystem.QueueStateEvent(Keys, new KeyboardState());
            yield return null;
            Assert.AreEqual(loadout, Arena.LoadoutIndex);
        }
        finally { ArenaBootstrap.ClearHandover(); }
    }

    // Nothing in the hand: the outing is fought with the fists, at the player's own level and passives, never with the test gear.
    [UnityTest]
    public IEnumerator AnOutingWithEmptyHandsKeepsLevelAndPassivesAndFightsWithTheFists()
    {
        ArenaBootstrap.BossGear = new BossGear();
        ArenaBootstrap.BossStats = new StatBlock(6);
        ArenaBootstrap.BossClass = AdventurerClass.Warrior;
        ArenaBootstrap.BossSkillPicks = new[] { "breaker" };
        ArenaBootstrap.BossPassives = new Dictionary<string, int> { ["AnvilArm"] = 3 };
        try
        {
            yield return BootWithOuting(SampleOuting());
            Assert.IsTrue(Player.Loadout.Main.Bare);
            Assert.IsNull(Player.Loadout.Off);
            Assert.AreEqual((int)PowerTuning.UnarmedDamage, Player.Loadout.Main.Damage);
            Assert.AreEqual(6, Player.Stats.Level);
            Assert.AreEqual(3, Player.Passives.Build.Rank(PassiveId.AnvilArm));
            Assert.AreEqual("breaker", Player.Skills.Slots[1].Id);
            Assert.AreEqual("Puños", DisplayText.WeaponName(Player.Loadout.Main));
            yield return new WaitForSeconds(0.5f); // drawn every frame without a model in the hands
        }
        finally { ArenaBootstrap.ClearHandover(); }
    }

    [UnityTest]
    public IEnumerator OutingWalkedFromEntranceToCoreEndsWonVisitsEveryRoomAndCollectsHaul()
    {
        int seed = FindSeedWith(p =>
            p.Rooms.Exists(r => r.Kind == DungeonRoomKind.Chest) &&
            p.Rooms.Exists(r => r.Kind == DungeonRoomKind.Safe));
        var outing = SampleOuting(seed);
        yield return BootWithOuting(outing);

        Assert.AreSame(outing, Arena.ActiveOuting);
        Assert.IsNotNull(Arena.OutingPlan);
        Assert.AreEqual(Arena.OutingPlan.Rooms.Count, Arena.OutingRoomCount);
        Assert.AreEqual(0, Arena.OutingRoomIndex);
        Assert.AreEqual(2, Arena.Party.Length);
        Assert.AreEqual("Aldric", Arena.Party[0].Name);
        Assert.AreEqual("Kaede", Arena.Party[1].Name);

        // Free-practice keys that start waves, duels or toggle the party are ignored during an outing.
        yield return Press(Key.F1);
        yield return Press(Key.V);
        yield return Press(Key.P);
        Assert.IsNull(Arena.Duelists);
        Assert.AreEqual(2, Arena.Party.Length);
        Assert.AreEqual(0, Arena.OutingRoomIndex);

        var plan = Arena.OutingPlan;
        var visited = new List<DungeonRoom>();
        int expectedCopper = 0;
        var expectedResources = new Dictionary<string, int>();
        var expectedWeapons = new List<Weapon>();

        for (int i = 0; i < plan.Rooms.Count; i++)
        {
            var room = Arena.CurrentRoom;
            Assert.IsNotNull(room);
            Assert.AreEqual(i, Arena.OutingRoomIndex);
            visited.Add(room);

            switch (room.Kind)
            {
                case DungeonRoomKind.Entrance:
                    Assert.IsTrue(Arena.OutingGateOpen);
                    break;
                case DungeonRoomKind.Combat:
                case DungeonRoomKind.Boss:
                    Assert.IsFalse(Arena.OutingGateOpen);
                    Arena.ClearRoomForTest();
                    Assert.IsTrue(Arena.OutingGateOpen);
                    break;
                case DungeonRoomKind.Safe:
                    Assert.IsTrue(Arena.OutingGateOpen);
                    Arena.InteractForTest();
                    break;
                case DungeonRoomKind.Chest:
                    Assert.IsTrue(Arena.OutingGateOpen);
                    Arena.InteractForTest();
                    Assert.IsTrue(Arena.Notes.Any(n => n.Contains(DisplayText.Of(room.Loot.Rarity))),
                        $"expected chest note with rarity {DisplayText.Of(room.Loot.Rarity)}");
                    expectedCopper += room.Loot.Copper;
                    foreach (var (id, units) in room.Loot.Resources)
                        expectedResources[id] = (expectedResources.TryGetValue(id, out int had) ? had : 0) + units;
                    if (room.Loot.Weapon != null) expectedWeapons.Add(room.Loot.Weapon);
                    break;
                case DungeonRoomKind.Core:
                    Arena.InteractForTest();
                    break;
            }

            if (room.Kind != DungeonRoomKind.Core)
                Arena.EnterNextRoomForTest();
        }

        yield return WaitUntilUnscaled(() => Arena.OutingWon, 2f, "outing ends won after taking core");
        Assert.IsTrue(Arena.OutingWon);
        Assert.IsFalse(Arena.OutingLost);
        CollectionAssert.AreEqual(plan.Rooms, visited);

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
        Assert.AreSame(Arena.OutingHaul, Outing.PendingReturn.Haul);
    }

    [UnityTest]
    public IEnumerator SafeRoomRestHealsPlayerAndCompanionOnceAndSecondCallDoesNothing()
    {
        int seed = FindSeedWith(p => p.Rooms.Exists(r => r.Kind == DungeonRoomKind.Safe));
        yield return BootWithOuting(SampleOuting(seed));

        var plan = Arena.OutingPlan;
        int safeIndex = plan.Rooms.FindIndex(r => r.Kind == DungeonRoomKind.Safe);
        Assert.Greater(safeIndex, 1, "safe room follows at least one combat room");

        bool companionDamaged = false;
        for (int i = 0; i < safeIndex; i++)
        {
            var room = Arena.CurrentRoom;
            if (room.Kind is DungeonRoomKind.Combat or DungeonRoomKind.Boss)
            {
                if (!companionDamaged)
                {
                    var hostile = Arena.Enemies.Find(e => e && !e.Ally && e.Alive);
                    Assert.IsNotNull(hostile);
                    Arena.Party[0].TakeBlow(new Blow(25, DamageKind.Blunt, Element.None, 0, 2, false, 0),
                        Arena.Party[0].transform.position - Arena.Party[0].Facing, false, by: hostile);
                    Assert.Less(Arena.Party[0].Health, Arena.Party[0].MaxHealth);
                    companionDamaged = true;
                }
                Arena.ClearRoomForTest();
            }
            Arena.EnterNextRoomForTest();
        }

        Assert.AreEqual(DungeonRoomKind.Safe, Arena.CurrentRoom.Kind);
        Assert.Less(Arena.Party[0].Health, Arena.Party[0].MaxHealth, "companion kept damage into safe room");

        var hit = new EnemyAttack { Id = "test_dmg", Damage = 30, Unblockable = true };
        Player.ReceiveAttack(null, hit, hit.Damage, false, Player.transform.position + Player.Forward);
        Assert.Less(Player.Health, Player.MaxHealth);

        Arena.InteractForTest();
        Assert.AreEqual(Player.MaxHealth, Player.Health, 1e-3f);
        Assert.AreEqual(Arena.Party[0].MaxHealth, Arena.Party[0].Health, 1e-3f);

        // Second interaction at the same campfire changes nothing.
        var hitAgain = new EnemyAttack { Id = "test_dmg_2", Damage = 15, Unblockable = true };
        Player.ReceiveAttack(null, hitAgain, hitAgain.Damage, false, Player.transform.position + Player.Forward);
        float damagedHealth = Player.Health;
        Assert.Less(damagedHealth, Player.MaxHealth);

        Arena.InteractForTest();
        Assert.AreEqual(damagedHealth, Player.Health, 1e-3f);
    }

    [UnityTest]
    public IEnumerator DraggedCompanionWakesAtTheCampfireWithAFifthOfItsHealth()
    {
        int seed = FindSeedWith(p => p.Rooms.Exists(r => r.Kind == DungeonRoomKind.Safe));
        yield return BootWithOuting(SampleOuting(seed));
        while (Arena.CurrentRoom.Kind != DungeonRoomKind.Safe)
        {
            Arena.ClearRoomForTest();
            Arena.EnterNextRoomForTest();
        }

        var ally = Arena.Party[0];
        ally.KillForTest();
        Assert.AreEqual(1, Arena.OutingFallen.Count);

        Arena.InteractForTest(); // resting heals the living; it does not lift anyone from afar
        Assert.IsFalse(ally.Alive);
        ally.DragTo(new Vector3(0f, 0f, 8f));
        Arena.TickWakingForTest(OutingTuning.CampfireWakeSeconds);
        Assert.IsFalse(ally.Alive, "too far from the fire");

        // The fire is at the origin; the player stands beside it with the body in front.
        Player.PlaceAt(new Vector3(0f, 0f, -1.5f), 0);
        yield return null;
        ally.DragTo(Player.transform.position + Player.Forward * 1.5f);
        Arena.ToggleDrag();
        Assert.AreSame(ally, Arena.Dragged);
        yield return null;

        Arena.TickWakingForTest(OutingTuning.CampfireWakeSeconds);
        Assert.IsTrue(ally.Alive);
        Assert.AreEqual(ally.MaxHealth * OutingTuning.ReviveHealthShare, ally.Health, 1e-2f);
        Assert.IsNull(Arena.Dragged);
        Assert.IsEmpty(Arena.OutingFallen, "back on their feet: earns again and does not return unconscious");
    }

    [UnityTest]
    public IEnumerator CombatRoomGateIsClosedWhileHostileLivesAndOpenAfterClearRoomForTest()
    {
        yield return BootWithOuting(SampleOuting());

        Assert.AreEqual(DungeonRoomKind.Entrance, Arena.CurrentRoom.Kind);
        Assert.IsTrue(Arena.OutingGateOpen);
        Arena.EnterNextRoomForTest();

        Assert.AreEqual(DungeonRoomKind.Combat, Arena.CurrentRoom.Kind);
        Assert.IsTrue(Arena.Enemies.Exists(e => e && !e.Ally && e.Alive));
        Assert.IsFalse(Arena.OutingGateOpen);

        Arena.ClearRoomForTest();

        Assert.IsFalse(Arena.Enemies.Exists(e => e && !e.Ally && e.Alive));
        Assert.IsTrue(Arena.OutingGateOpen);
    }

    // Esc within a blow's hit-stop kept its frozen speed as the normal one: the rest of the outing ran at 5 %.
    [UnityTest]
    public IEnumerator PausingOnABlowDoesNotLeaveTheOutingInSlowMotion()
    {
        yield return BootWithOuting(SampleOuting());
        Arena.Fx.HitStopEnabled = true;
        Arena.Fx.HitStop(0.5f);
        Assert.Less(Time.timeScale, 0.5f);

        yield return Press(Key.Escape);
        Assert.IsTrue(Arena.OutingPauseOpen, "Esc opens the outing pause");
        for (float t = Time.unscaledTime + 0.7f; Time.unscaledTime < t;) yield return null;
        Assert.AreEqual(0f, Time.timeScale, "the world went on behind the pause");

        yield return Press(Key.Escape);
        Assert.IsFalse(Arena.OutingPauseOpen);
        Assert.AreEqual(1f, Time.timeScale, 1e-4f);
    }

    [UnityTest]
    public IEnumerator PlayerDyingInCombatRoomEndsOutingLostWithEmptyHaulInReturn()
    {
        yield return BootWithOuting(SampleOuting());

        Arena.EnterNextRoomForTest();
        Assert.AreEqual(DungeonRoomKind.Combat, Arena.CurrentRoom.Kind);

        // Put something in the haul first to verify defeat discards it.
        Arena.OutingHaul.Copper += 40;
        Arena.OutingHaul.AddResource("gel_slime", 2);

        var lethal = new EnemyAttack { Id = "test_lethal", Damage = 99999, Unblockable = true };
        Player.ReceiveAttack(null, lethal, lethal.Damage, false, Player.transform.position + Player.Forward);

        yield return WaitUntilUnscaled(() => Arena.OutingLost, 2f, "outing ends lost when player dies");
        Assert.IsTrue(Arena.OutingLost);
        Assert.IsFalse(Arena.OutingWon);
        Assert.AreEqual(1, Arena.Deaths);

        yield return WaitUntilUnscaled(() => Outing.PendingReturn != null, OutingTuning.ReturnDelaySeconds + 2f, "pending return populated after defeat");
        Assert.IsFalse(Outing.PendingReturn.Won);
        Assert.IsFalse(Outing.PendingReturn.Abandoned);
        Assert.IsTrue(Outing.PendingReturn.Haul.IsEmpty);
    }

    [UnityTest]
    public IEnumerator CompanionsKeepDamageFromOneRoomToNext()
    {
        yield return BootWithOuting(SampleOuting());

        Arena.EnterNextRoomForTest();
        Assert.AreEqual(DungeonRoomKind.Combat, Arena.CurrentRoom.Kind);

        var hostile = Arena.Enemies.Find(e => e && !e.Ally && e.Alive);
        Assert.IsNotNull(hostile);
        var companion = Arena.Party[0];
        companion.TakeBlow(new Blow(25, DamageKind.Blunt, Element.None, 0, 2, false, 0),
            companion.transform.position - companion.Facing, false, by: hostile);
        float damagedHealth = companion.Health;
        Assert.Less(damagedHealth, companion.MaxHealth);

        Arena.ClearRoomForTest();
        Arena.EnterNextRoomForTest();

        Assert.AreEqual(damagedHealth, Arena.Party[0].Health, 1e-4f);
    }

    [UnityTest]
    public IEnumerator CompanionSitsBesideRestingPlayerAndStandsWithHim()
    {
        yield return BootWithOuting(SampleOuting());
        Assert.AreEqual(DungeonRoomKind.Entrance, Arena.CurrentRoom.Kind);
        Assert.IsFalse(Arena.Enemies.Exists(e => e && !e.Ally && e.Alive), "no hostiles in the entrance");
        var companion = Arena.Party[0];
        var clips = ((GoblinBody)companion.Body).Figure.Clips;
        Assert.IsNotNull(clips, "companion figure has clips");

        Player.StartRestForTest();
        yield return new WaitForSeconds(3f);
        Assert.IsTrue(companion.Seated, "companion sat beside the resting player");
        Assert.LessOrEqual(Vector3.Distance(companion.transform.position, Player.transform.position), ArenaEnemy.RestGatherRadius + 0.5f);
        Assert.That(clips.State, Is.EqualTo(FigureClips.ClipState.SitDown).Or.EqualTo(FigureClips.ClipState.SitLoop));

        Player.StandUpForTest(fast: false);
        yield return WaitUntilUnscaled(() => clips.State is not (FigureClips.ClipState.SitDown or FigureClips.ClipState.SitLoop), 3f, "companion stands with the player");
        Assert.IsFalse(companion.Seated);
    }

    // Six whole dungeons at 3x: 400 to 560 game seconds depending on how long the party survives,
    // so 135 to 190 real seconds plus six boots. The default 180 s cap sat inside that range.
    [UnityTest, Timeout(360000)]
    public IEnumerator NpcPartyPlaysDungeonsForTheAuthor()
    {
        const float RoomGameTimeCap = 180f;
        const float TimeScale = 3f;
        // The party's level can be raised for a second measurement without editing the test.
        int partyLevel = int.TryParse(System.Environment.GetEnvironmentVariable("GREMIO_PARTY_LEVEL"), out int envLevel) ? envLevel : 8;
        double[] difficulties = { 0.8, 1.0, 1.3 };
        int[] seeds = { 11, 12 };

        string logPath = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "mazmorra_prueba.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath));

        int reportsWritten = 0;
        int runIndex = 0;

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
                    var mission = new Mission($"Prueba {difficulty:0.0} #{seed}", Rank.F, true, 400, difficulty);
                    var outing = new Outing(mission, party, seed);

                    yield return BootWithOuting(outing);
                    Arena.Spectate = true;

                    var sb = new StringBuilder();
                    sb.AppendLine($"=== Salida {runIndex}/6 | nivel del grupo {partyLevel} | dificultad {difficulty:0.0} | semilla {seed} ===");
                    sb.AppendLine(Arena.OutingPlan.Describe());

                    bool wiped = false;
                    float totalStartGameTime = Time.time;
                    Time.timeScale = TimeScale;

                    for (int i = 0; i < Arena.OutingRoomCount && !wiped; i++)
                    {
                        var room = Arena.CurrentRoom;
                        float roomStartGameTime = Time.time;
                        var fallenBefore = new HashSet<Adventurer>(Arena.OutingFallen);

                        if (room.Kind is DungeonRoomKind.Combat or DungeonRoomKind.Boss)
                        {
                            while (!Arena.OutingGateOpen)
                            {
                                bool anyAlive = Array.Exists(Arena.Party, c => c && c.Alive);
                                if (!anyAlive || Time.time - roomStartGameTime >= RoomGameTimeCap)
                                {
                                    wiped = true;
                                    break;
                                }
                                yield return null;
                            }
                        }
                        else if (room.Kind is DungeonRoomKind.Safe or DungeonRoomKind.Chest or DungeonRoomKind.Core)
                        {
                            Arena.InteractForTest();
                        }

                        float roomDuration = Time.time - roomStartGameTime;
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

                        sb.AppendLine($"  Sala {room.Index} ({room.Kind}): {roomDuration:0.00} s | salud: {string.Join(", ", shares)} | caídos: {(fellHere.Count > 0 ? string.Join(", ", fellHere) : "ninguno")}");

                        if (!wiped && room.Kind != DungeonRoomKind.Core)
                            Arena.EnterNextRoomForTest();
                    }

                    float totalGameTime = Time.time - totalStartGameTime;
                    Time.timeScale = 1;

                    var haulParts = new List<string> { $"cobre={Arena.OutingHaul.Copper}" };
                    foreach (var pair in Arena.OutingHaul.Resources)
                        haulParts.Add($"{pair.Value}x {pair.Key}");
                    foreach (var w in Arena.OutingHaul.Weapons)
                        haulParts.Add($"{DisplayText.WeaponName(w)} [{DisplayText.Of(w.Rarity)}]");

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

        Assert.AreEqual(6, reportsWritten);
        Assert.IsTrue(File.Exists(logPath));
    }
}
