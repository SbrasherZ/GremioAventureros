using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// End-to-end guild -> forest arena -> guild flows for playable rank F forest errands:
// Boss mode with 1 companion (play, return, pay/board/day advance), abandon (contract returned to board),
// and Adventurer mode going alone (take, square, counter, gate, play, return, pay).
public class ErrandBoardFlowTests : GuildSceneFixture
{
    ArenaBootstrap arena;

    [TearDown]
    public void CleanUpErrandFlow()
    {
        Time.timeScale = 1f;
        Outing.Current = null;
        Outing.PendingReturn = null;
        arena = null;
        foreach (var screen in Object.FindObjectsByType<LoadingScreen>())
            Object.Destroy(screen.gameObject);
    }

    Mission PostDayForestErrand()
    {
        var guild = Game.Guild;
        guild.Board.Clear();
        guild.Reserved.Clear();
        guild.DayTime = Guild.TimeAt(12);

        for (int seed = 1; seed <= 250; seed++)
        {
            var candidate = guild.Job(Rank.F, "Encargo de prueba", night: false, rng: new System.Random(seed));
            if (ErrandBoardTuning.IsPlayableErrand(candidate) && !candidate.Night
                && candidate.Errand.Hours >= 1 && candidate.Errand.Hours <= 6
                && candidate.Errand.Goals != null && candidate.Errand.Goals.Count > 0
                // Only goals that TakeAllForestPickupsForTest + KillAllForestEnemiesForTest can finish (no repair/herd/free sites).
                && candidate.Errand.Goals.All(g => g.Kind is ErrandGoalKind.Clear or ErrandGoalKind.Bring))
            {
                candidate.PostedDay = guild.Day;
                guild.Board.Add(candidate);
                return candidate;
            }
        }

        Assert.Fail("no daytime rank F forest errand rolled from library");
        return null;
    }

    Mission PostCaveErrand()
    {
        var guild = Game.Guild;
        var lib = guild.Errands;
        Assert.IsNotNull(lib, "guild Errands library must be loaded");

        foreach (var tpl in lib.Templates)
        {
            if (!tpl.Allows(Rank.F) || tpl.Night) continue;
            var caveMap = lib.CompatibleMaps(tpl.Id)
                .FirstOrDefault(m => string.Equals(m.Biome, "cave", StringComparison.OrdinalIgnoreCase));
            if (caveMap == null) continue;
            for (int seed = 1; seed <= 60; seed++)
            {
                var errand = lib.Generate(tpl.Id, Rank.F, seed, guild.ErrandZones);
                if (errand != null && string.Equals(errand.Biome, "cave", StringComparison.OrdinalIgnoreCase))
                {
                    var mission = new Mission(errand.Title, Rank.F, false, errand.Reward)
                    {
                        Errand = errand,
                        PostedDay = guild.Day,
                    };
                    guild.Board.Add(mission);
                    return mission;
                }
            }
        }

        Assert.Fail("no non-forest rank F errand available in library");
        return null;
    }

    AdventurerNpc PrepareIdleCompanion()
    {
        var npc = Npcs().FirstOrDefault(n => n && !n.IsViewer && !n.PlayerAvatar
            && n.Current is AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting);
        Assert.IsNotNull(npc, "expected an idle non-viewer companion in the hall");
        npc.Data.Hunger = npc.Data.Thirst = NeedsTuning.Full;
        npc.Data.Rank = Rank.F;
        npc.Data.Level = Math.Max(1, npc.Data.Level);
        npc.Data.Class = AdventurerClass.Warrior;
        npc.Data.InjuredUntilDay = 0;
        return npc;
    }

    IEnumerator WaitForArenaForest()
    {
        arena = null;
        float until = Time.unscaledTime + 15f;
        while (true)
        {
            var current = Object.FindAnyObjectByType<ArenaBootstrap>();
            if (current && current.InForestOuting && current.Player && current.ForestRootForTest)
            {
                arena = current;
                break;
            }
            if (Time.unscaledTime > until)
                Assert.Fail("timed out waiting for guild forest errand to boot in Arena");
            yield return null;
        }
        yield return null;
        arena.Fx.HitStopEnabled = false;
    }

    IEnumerator WaitForGuildReload(GuildBootstrap previousGuild)
    {
        float until = Time.unscaledTime + 15f;
        while (true)
        {
            var current = Object.FindAnyObjectByType<GuildBootstrap>();
            if (current && current != previousGuild && current.Guild != null)
            {
                Game = current;
                break;
            }
            if (Time.unscaledTime > until)
                Assert.Fail("timed out waiting for Guild scene to reload after returning from Arena");
            yield return null;
        }
        yield return null;
        Game.Logged += line => { Log.Add(line); Debug.Log("[Guild] " + line); };
        var bossObj = GameObject.Find("Jefe");
        if (bossObj) Boss = bossObj.GetComponent<CharacterController>();
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator BossTakesForestErrandWithOneCompanionPlaysReturnsAndGetsPaid()
    {
        Assert.IsFalse(Game.AdventurerMode);
        var mission = PostDayForestErrand();
        var companion = PrepareIdleCompanion();

        var originalEnemyCounts = mission.Errand.Enemies.Select(e => e.Count).ToArray();
        var originalGoalCounts = mission.Errand.Goals.Select(g => g.Count).ToArray();
        string companionName = companion.Data.Name;
        int expectedReward = mission.Reward;
        int expectedHours = mission.Errand.Hours;
        int expectedSeed = mission.Errand.Seed;
        string expectedTemplateId = mission.Errand.TemplateId;

        Game.PrepareOutingForTest(mission, companion);
        Assert.IsNotNull(Game.PreparedOuting, "Boss must be able to prepare a forest errand with 1 companion");
        Assert.AreEqual(1, Game.PreparedOuting.Party.Length);
        Assert.IsFalse(Game.PreparedOuting.IsTest, "guild errand outing must not be flagged as test");
        Assert.IsNotNull(Game.PreparedOuting.Errand);
        Assert.AreNotSame(mission.Errand, Game.PreparedOuting.Errand, "outing must hold a copy of mission.Errand");

        int companionCopperBefore = companion.Data.Copper;
        int guildCopperBefore = Game.Guild.Copper;
        double gameHoursBefore = Game.Guild.GameDays * 24.0;
        var previousGuild = Game;

        Game.CrossGateForTest();
        Assert.IsTrue(Game.MapOpen, "crossing gate opens the errand departure panel");
        yield return Press(Key.Enter);
        yield return WaitForArenaForest();

        Assert.IsTrue(arena.InForestOuting);
        Assert.IsFalse(arena.ActiveOuting.IsTest);
        Assert.AreEqual(1, arena.Party.Length, "arena spawns the single chosen companion");
        CollectionAssert.AreEqual(originalEnemyCounts, mission.Errand.Enemies.Select(e => e.Count).ToArray(),
            "ScaleToParty in arena must not mutate the board mission's Errand enemies");
        CollectionAssert.AreEqual(originalGoalCounts, mission.Errand.Goals.Select(g => g.Count).ToArray(),
            "ScaleToParty in arena must not mutate the board mission's Errand goals");

        arena.TakeAllForestPickupsForTest();
        arena.KillAllForestEnemiesForTest();
        yield return null;

        var outcome = arena.ReturnFromForestForTest();
        Assert.IsNotNull(outcome);
        Assert.AreEqual(ErrandResult.Completed, outcome.Result);

        yield return Press(Key.Enter);
        yield return WaitForGuildReload(previousGuild);

        Assert.IsTrue(Game.ReturnSummaryOpen, "return summary opens on returning from guild errand");
        StringAssert.Contains("¡ENCARGO CUMPLIDO!", Game.ReturnSummaryText);

        var returnedCompanion = Game.Guild.Adventurers.Find(a => a.Name == companionName);
        Assert.IsNotNull(returnedCompanion);
        // Decision 2026-12-07: the Boss in person takes one wage share like a member (companion first, Boss last).
        Assert.AreEqual(companionCopperBefore + OutingRules.SplitCopper(expectedReward, 2)[0], returnedCompanion.Copper,
            "companion and Boss split the errand pay");
        Assert.Greater(Game.Guild.Copper, guildCopperBefore, "guild collects commission from completed errand");
        Assert.IsFalse(
            Game.Guild.Board.Any(m => m.Errand != null && m.Errand.Seed == expectedSeed && m.Errand.TemplateId == expectedTemplateId),
            "completed errand must be removed from the board");
        Assert.IsEmpty(Game.Guild.Reserved, "completed errand must be cleared from Reserved");

        double elapsedHours = Game.Guild.GameDays * 24.0 - gameHoursBefore;
        Assert.GreaterOrEqual(elapsedHours, expectedHours - 0.01,
            "guild clock must advance by at least errand.Hours");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator BossTakesAPaperFromTheBoardAndRecruitsBeforeLeaving()
    {
        var mission = PostDayForestErrand();
        Assert.IsTrue(Game.TakeContractAsBoss(mission));
        Assert.IsNotNull(Game.PreparedOuting, "the errand is ready to leave at once, no counter");
        Assert.AreEqual(0, Game.PreparedOuting.Party.Length);
        yield return null;

        foreach (var n in Npcs().Where(n => n && !n.IsViewer && n.Current is AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting))
        {
            n.Data.Hunger = n.Data.Thirst = NeedsTuning.Full;
            n.Data.Class = AdventurerClass.Warrior;
            n.Data.BossRelation = 100;
            if (Game.PreparedOuting.Party.Length < 1) Game.InviteToGroup(n);
        }
        Assert.AreEqual(1, Game.PreparedOuting.Party.Length, "someone free joins: " + string.Join(" | ", Log.TakeLast(8)));
        Assert.AreSame(mission, Game.PreparedOuting.Mission);
        // Let the recruit start escorting; ending on the invite itself froze the editor on the next test's scene load.
        for (int f = 0; f < 30; f++) yield return null;
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator BossAloneLeavesFromTheGateAndTheGuildGetsPaid()
    {
        var mission = PostDayForestErrand();
        int seed = mission.Errand.Seed;
        Assert.IsTrue(Game.TakeContractAsBoss(mission));
        int copperBefore = Game.Guild.Copper;
        var previousGuild = Game;

        Game.CrossGateForTest();
        Assert.IsTrue(Game.MapOpen);
        yield return Press(Key.Enter);
        yield return WaitForArenaForest();
        Assert.AreEqual(0, arena.Party.Length);

        arena.TakeAllForestPickupsForTest();
        arena.KillAllForestEnemiesForTest();
        yield return null;
        Assert.AreEqual(ErrandResult.Completed, arena.ReturnFromForestForTest().Result);
        yield return Press(Key.Enter);
        yield return WaitForGuildReload(previousGuild);

        StringAssert.Contains("¡ENCARGO CUMPLIDO!", Game.ReturnSummaryText);
        Assert.Greater(Game.Guild.Copper, copperBefore);
        Assert.IsFalse(Game.Guild.Board.Any(m => m.Errand != null && m.Errand.Seed == seed));
        Assert.IsEmpty(Game.Guild.Reserved);
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator AbandoningForestErrandReturnsContractToBoard()
    {
        var mission = PostDayForestErrand();
        var companion = PrepareIdleCompanion();

        string companionName = companion.Data.Name;
        int expectedSeed = mission.Errand.Seed;
        string expectedTemplateId = mission.Errand.TemplateId;

        Game.PrepareOutingForTest(mission, companion);
        Assert.IsNotNull(Game.PreparedOuting);

        int companionCopperBefore = companion.Data.Copper;
        int guildCopperBefore = Game.Guild.Copper;
        var previousGuild = Game;

        Game.CrossGateForTest();
        Assert.IsTrue(Game.MapOpen);
        yield return Press(Key.Enter);
        yield return WaitForArenaForest();

        // Decision 2026-12-08: K no longer leaves; Esc opens a pause (time stopped) where the outing is abandoned.
        yield return Press(Key.K);
        Assert.IsFalse(arena.OutingEnded, "K must not leave the outing");
        float scaleBefore = Time.timeScale;
        yield return Press(Key.Escape);
        Assert.IsTrue(arena.OutingPauseOpen, "Esc opens the outing pause");
        Assert.AreEqual(0f, Time.timeScale, "the pause stops time");
        arena.AbandonFromPauseForTest();
        Assert.AreEqual(scaleBefore, Time.timeScale, "leaving the pause gives time back");
        yield return WaitForGuildReload(previousGuild);

        Assert.IsTrue(Game.ReturnSummaryOpen);
        StringAssert.Contains("SALIDA ABANDONADA", Game.ReturnSummaryText);
        Assert.IsTrue(
            Game.Guild.Board.Any(m => m.Errand != null && m.Errand.Seed == expectedSeed && m.Errand.TemplateId == expectedTemplateId),
            "abandoned errand must return to the board");
        Assert.IsEmpty(Game.Guild.Reserved);

        var returnedCompanion = Game.Guild.Adventurers.Find(a => a.Name == companionName);
        Assert.IsNotNull(returnedCompanion);
        Assert.AreEqual(companionCopperBefore, returnedCompanion.Copper, "abandoned errand pays no wage");
        Assert.AreEqual(guildCopperBefore, Game.Guild.Copper, "abandoned errand pays no commission");
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator AdventurerErrandWaitsForInvitationsAndLeavesFromTheSquareWithOneCompanion()
    {
        Game.StartAdventurerGameForTest("Pareja");
        yield return null;
        yield return null;
        Game.Guild.Copper = 100000;
        for (int i = 0; i < 4; i++)
            Assert.IsTrue(Game.Guild.Build(Building.AppraisalCrystal));
        var errand = PostDayForestErrand();
        Assert.IsTrue(Game.TakeContractForTest(errand));

        // Longer than the NPC forming time: the player's errand group must still be recruiting.
        Time.timeScale = 8f;
        yield return new WaitForSeconds(15f);
        Time.timeScale = 1f;
        Assert.AreEqual("Recruiting", Game.PartyStageForTest);

        foreach (var n in Npcs().Where(n => n && !n.IsViewer && !n.PlayerAvatar))
        {
            n.Data.Hunger = n.Data.Thirst = NeedsTuning.Full;
            n.Data.Rank = Rank.F;
            n.Data.Level = Adventurer.MinLevel(Rank.F);
            n.Data.Class = AdventurerClass.Healer;
            if (Game.FormingPartyCountForTest < 2) Game.InviteToGroup(n);
        }
        Assert.AreEqual(2, Game.FormingPartyCountForTest, "someone free joins: " + string.Join(" | ", Log.TakeLast(8)));

        Time.timeScale = 4f;
        float until = Time.realtimeSinceStartup + 90f;
        while (Game.PreparedOuting == null && Time.realtimeSinceStartup < until)
        {
            if (Game.PartyStageForTest == "Recruiting" || Game.PartyStageForTest == "WalkingToSquare")
                PutBossAt(Game.PartySquareForTest);
            else if (Game.PlayerAvatarNpc && Game.PlayerAvatarNpc.Current == AdventurerNpc.State.Waiting)
                PutBossAt(Game.PlayerAvatarNpc.CounterDestination);
            yield return null;
        }
        Time.timeScale = 1f;

        Assert.IsNotNull(Game.PreparedOuting, "pair errand approved: " + string.Join(" | ", Log.TakeLast(8)));
        Assert.AreEqual(1, Game.PreparedOuting.Party.Length);
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator AdventurerModeTakesForestErrandAlonePlaysAndGetsPaid()
    {
        Game.StartAdventurerGameForTest("Solitaria");
        yield return null;
        yield return null;
        Assert.IsTrue(Game.AdventurerMode);

        // Perfect appraisal so the automatic receptionist never misreads difficulty at random.
        Game.Guild.Copper = 100000;
        for (int i = 0; i < 4; i++)
            Assert.IsTrue(Game.Guild.Build(Building.AppraisalCrystal));

        var forestErrand = PostDayForestErrand();
        var caveErrand = PostCaveErrand();

        Assert.IsFalse(Game.TakeContractForTest(caveErrand), "non-playable cave errand stays disabled in adventurer mode");
        Assert.IsTrue(Game.TakeContractForTest(forestErrand), "playable rank F forest errand can be taken in adventurer mode");
        Assert.AreEqual(1, Game.FormingPartyCountForTest, "player starts the group alone");

        Time.timeScale = 4f;
        float until = Time.realtimeSinceStartup + 90f;
        while (Game.PreparedOuting == null && Time.realtimeSinceStartup < until)
        {
            if (Game.PartyStageForTest == "Recruiting" || Game.PartyStageForTest == "WalkingToSquare")
                PutBossAt(Game.PartySquareForTest);
            else if (Game.PlayerAvatarNpc && Game.PlayerAvatarNpc.Current == AdventurerNpc.State.Waiting)
                PutBossAt(Game.PlayerAvatarNpc.CounterDestination);
            yield return null;
        }
        Time.timeScale = 1f;

        Assert.IsNotNull(Game.PreparedOuting, "receptionist approved solo forest errand: " + string.Join(" | ", Log.TakeLast(8)));
        Assert.AreEqual(forestErrand, Game.PreparedOuting.Mission);
        Assert.AreEqual(0, Game.PreparedOuting.Party.Length, "solo adventurer errand departs with 0 companions");

        int playerCopperBefore = Game.Guild.PlayerAdventurer.Copper;
        double gameHoursBefore = Game.Guild.GameDays * 24.0;
        int expectedReward = forestErrand.Reward;
        int expectedHours = forestErrand.Errand.Hours;
        int expectedSeed = forestErrand.Errand.Seed;
        string expectedTemplateId = forestErrand.Errand.TemplateId;
        var previousGuild = Game;

        Game.CrossGateForTest();
        Assert.IsTrue(Game.MapOpen, "crossing gate opens departure panel for solo errand");
        yield return Press(Key.Enter);
        yield return WaitForArenaForest();

        Assert.IsTrue(arena.InForestOuting);
        Assert.IsFalse(arena.ActiveOuting.IsTest);
        Assert.AreEqual(0, arena.Party.Length, "solo adventurer mode spawns 0 arena companions");

        arena.TakeAllForestPickupsForTest();
        arena.KillAllForestEnemiesForTest();
        yield return null;

        var outcome = arena.ReturnFromForestForTest();
        Assert.IsNotNull(outcome);
        Assert.AreEqual(ErrandResult.Completed, outcome.Result);

        yield return Press(Key.Enter);
        yield return WaitForGuildReload(previousGuild);

        Assert.IsTrue(Game.AdventurerMode);
        Assert.IsTrue(Game.ReturnSummaryOpen);
        StringAssert.Contains("¡ENCARGO CUMPLIDO!", Game.ReturnSummaryText);
        Assert.AreEqual(playerCopperBefore + expectedReward, Game.Guild.PlayerAdventurer.Copper,
            "solo adventurer receives the full errand reward");
        Assert.IsFalse(
            Game.Guild.Board.Any(m => m.Errand != null && m.Errand.Seed == expectedSeed && m.Errand.TemplateId == expectedTemplateId),
            "completed solo errand must be removed from the board");
        Assert.IsEmpty(Game.Guild.Reserved);

        double elapsedHours = Game.Guild.GameDays * 24.0 - gameHoursBefore;
        Assert.GreaterOrEqual(elapsedHours, expectedHours - 0.01,
            "guild clock must advance by at least errand.Hours");
    }
}
