using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// Adventurer mode end to end: the player takes a dungeon paper, invites two guild NPCs, walks to the square and the queue,
// and the automatic receptionist approves (even with the policy "only the Boss") and sends the group to the gate.
public class AdventurerModeFlowTests : GuildSceneFixture
{
    [TearDown]
    public void ResetMode() => Time.timeScale = 1f;

    IEnumerator StartMode()
    {
        Game.StartAdventurerGameForTest("Prueba");
        yield return null;
        yield return null;
    }

    Mission PostDungeon(double difficulty = 0.8)
    {
        var guild = Game.Guild;
        guild.Board.Clear();
        guild.Reserved.Clear();
        var m = guild.Dungeon(Rank.F, difficulty, "Mazmorra de prueba");
        m.PostedDay = guild.Day;
        guild.DayTime = Guild.TimeAt(12);
        guild.Board.Add(m);
        return m;
    }

    // Invites guild NPCs (fed, rank as asked, classes that complete the group) until the group is full; those asleep or busy say no.
    void FillGroup(Rank rank)
    {
        var classes = new[] { AdventurerClass.Healer, AdventurerClass.Sorcerer, AdventurerClass.Thief, AdventurerClass.Marksman };
        int i = 0;
        foreach (var n in Npcs().Where(n => !n.IsViewer))
        {
            n.Data.Hunger = n.Data.Thirst = NeedsTuning.Full;
            n.Data.Rank = rank;
            n.Data.Level = Adventurer.MinLevel(rank);
            n.Data.Class = classes[i++ % classes.Length];
            if (Game.FormingPartyCountForTest < Game.PlayerPartySizeForTest) Game.InviteToGroup(n);
        }
        Assert.AreEqual(Game.PlayerPartySizeForTest, Game.FormingPartyCountForTest, "enough free NPCs said yes: " + string.Join(" | ", Log.TakeLast(10)));
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator ModeHasAnAvatarAnAutomaticReceptionistAndNoBossCounter()
    {
        yield return StartMode();
        Assert.IsTrue(Game.AdventurerMode);
        Assert.IsNotNull(Game.PlayerAvatarNpc);
        Assert.AreEqual(Rank.F, Game.Guild.PlayerAdventurer.Rank);
        Assert.IsTrue(Game.Guild.ReceptionistHired, "the automatic receptionist stands at a window");
        Assert.IsTrue(GuildHall.HallBoard, "an adventurer cannot build: the contract board must already be there");
        Assert.IsTrue(GuildHall.HasCounterPlaced, "and the counter where his groups ask for permission");

        PutBossAt(InFrontOfCounter);
        yield return Press(Key.E);
        Assert.IsFalse(Game.InCounterMode, "the counter mode is the Boss's");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator ModeSurvivesSaveAndReload()
    {
        yield return StartMode();
        Game.Save();
        yield return BootScene();
        yield return null;
        Assert.IsTrue(Game.AdventurerMode);
        Assert.IsNotNull(Game.PlayerAvatarNpc, "the stand-in comes back with the saved adventurer");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator InviteNeedsAPaperAndOnlyTheRightPeopleAccept()
    {
        yield return StartMode();
        var m = PostDungeon();
        var free = Npcs().Where(n => !n.IsViewer).ToList();
        foreach (var n in free) { n.Data.Hunger = n.Data.Thirst = NeedsTuning.Full; n.Data.Class = AdventurerClass.Healer; }
        Game.InviteToGroup(free[0]);
        Assert.AreEqual(0, Game.FormingPartyCountForTest, "without a paper there is no group to join");

        Assert.IsTrue(Game.TakeContractForTest(m));
        Assert.AreEqual(1, Game.FormingPartyCountForTest);
        Assert.IsFalse(Game.TakeContractForTest(m), "one paper at a time");

        foreach (var n in free) n.Data.Hunger = 5; // everyone too hungry (or busy): nobody joins
        foreach (var n in free) Game.InviteToGroup(n);
        Assert.AreEqual(1, Game.FormingPartyCountForTest);
        foreach (var n in free) n.Data.Hunger = NeedsTuning.Full;
        foreach (var n in free) if (Game.FormingPartyCountForTest < 2) Game.InviteToGroup(n); // the ones asleep or busy still say no
        Assert.AreEqual(2, Game.FormingPartyCountForTest, "a fed, free healer says yes");
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator PlayerGroupIsApprovedByTheReceptionistEvenWhenPolicyIsBossOnly()
    {
        yield return StartMode();
        Game.Guild.Policy = ReceptionPolicy.BossOnly;
        // A perfect appraisal: otherwise the lowest-tier receptionist misreads the difficulty at random and refuses a safe dungeon.
        Game.Guild.Copper = 100000;
        for (int i = 0; i < 4; i++) Assert.IsTrue(Game.Guild.Build(Building.AppraisalCrystal));
        var m = PostDungeon(0.1); // low difficulty: a cautious receptionist rightly refuses a dangerous one
        Assert.IsTrue(Game.TakeContractForTest(m));
        FillGroup(Rank.F);

        Time.timeScale = 4f;
        float until = Time.realtimeSinceStartup + 90f;
        while (Game.PreparedOuting == null && Time.realtimeSinceStartup < until)
        {
            // The player walks where the hint says: the square first, then the line at the counter.
            if (Game.PartyStageForTest == "WalkingToSquare") PutBossAt(Game.PartySquareForTest);
            else if (Game.PartyStageForTest != "Recruiting" && Game.PlayerAvatarNpc.Current == AdventurerNpc.State.Waiting) PutBossAt(Game.PlayerAvatarNpc.CounterDestination);
            yield return null;
        }
        Assert.IsNotNull(Game.PreparedOuting, "the receptionist approved and the outing is ready at the gate: " + string.Join(" | ", Log.TakeLast(8)));
        Assert.AreEqual(m, Game.PreparedOuting.Mission);
        Assert.AreEqual(OutingTuning.PartySize, Game.PreparedOuting.Party.Length);
    }

    static readonly string GroupRefused = $"rechaza el grupo de {OutingTuning.PartySize + 1}"; // the player and the companions

    [UnityTest, Timeout(120000)]
    public IEnumerator ReceptionistSendsAnUnderRankedGroupAwayInsteadOfHoldingIt()
    {
        yield return StartMode();
        var guild = Game.Guild;
        guild.Board.Clear();
        var m = guild.Dungeon(Rank.E, 0.8, "Mazmorra E de prueba");
        m.PostedDay = guild.Day;
        guild.DayTime = Guild.TimeAt(12);
        guild.Board.Add(m);
        var me = guild.PlayerAdventurer;
        me.Rank = Rank.E; me.Level = Adventurer.MinLevel(Rank.E);
        Assert.IsTrue(Game.TakeContractForTest(m));
        FillGroup(Rank.E);
        Game.FormingPartyForTest[2].Rank = Rank.F; // drops below the dungeon's tier after saying yes: she must say "andá con alguien más"

        Time.timeScale = 4f;
        float until = Time.realtimeSinceStartup + 90f;
        while (Game.PreparedOuting == null && !Log.Any(l => l.Contains(GroupRefused)) && Time.realtimeSinceStartup < until)
        {
            if (Game.PartyStageForTest == "WalkingToSquare") PutBossAt(Game.PartySquareForTest);
            else if (Game.PartyStageForTest != "Recruiting" && Game.PlayerAvatarNpc.Current == AdventurerNpc.State.Waiting) PutBossAt(Game.PlayerAvatarNpc.CounterDestination);
            yield return null;
        }
        Assert.IsNull(Game.PreparedOuting);
        Assert.IsTrue(Log.Any(l => l.Contains(GroupRefused) && l.Contains("alguien más")), string.Join(" | ", Log.TakeLast(8)));
        Assert.IsTrue(guild.Board.Contains(m) && !guild.Reserved.Contains(m), "the paper goes back to the board");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator BossInvitesTwoNpcsAndTheOutingIsReady()
    {
        Assert.IsFalse(Game.AdventurerMode);
        var m = PostDungeon();
        var guild = Game.Guild;
        foreach (var n in Npcs().Where(n => !n.IsViewer))
        {
            n.Data.Hunger = n.Data.Thirst = NeedsTuning.Full;
            n.Data.Rank = Rank.F;
            n.Data.BossRelation = 0;
            n.Data.Class = AdventurerClass.Warrior;
        }
        guild.DayTime = Guild.TimeAt(12);
        foreach (var n in Npcs().Where(n => !n.IsViewer))
        {
            if (Game.PreparedOuting != null) break;
            if (n.Current is AdventurerNpc.State.Idle or AdventurerNpc.State.Chatting) Game.InviteToGroup(n);
        }
        Assert.IsNotNull(Game.PreparedOuting, "two accepted and the outing prepared itself: " + string.Join(" | ", Log.TakeLast(8)));
        Assert.AreEqual(m, Game.PreparedOuting.Mission);
        yield return null;
    }

    // ---- An NPC leader forming a dungeon group invites the player ----------------------------------------------------

    AdventurerNpc groupLeader;
    Mission groupMission;

    // A perfect appraisal and fed rank F guild NPCs, then the first of them starts a group for a safe dungeon (the player is not in it).
    IEnumerator StartNpcDungeonGroup()
    {
        yield return StartMode();
        Game.Guild.Policy = ReceptionPolicy.BossOnly;
        Game.Guild.Copper = 100000;
        for (int i = 0; i < 4; i++) Assert.IsTrue(Game.Guild.Build(Building.AppraisalCrystal));
        groupMission = PostDungeon(0.1);
        var classes = new[] { AdventurerClass.Healer, AdventurerClass.Sorcerer, AdventurerClass.Thief, AdventurerClass.Marksman };
        int c = 0;
        foreach (var n in Npcs().Where(n => !n.IsViewer))
        {
            n.Data.Hunger = n.Data.Thirst = NeedsTuning.Full;
            n.Data.Rank = Rank.F;
            n.Data.Level = Adventurer.MinLevel(Rank.F);
            n.Data.Class = classes[c++ % classes.Length];
        }
        groupLeader = Npcs().First(n => !n.IsViewer);
        Game.StartNpcDungeonGroupForTest(groupLeader, groupMission);
        Assert.AreEqual(1, Game.FormingPartyCountForTest);
    }

    IEnumerator WaitForPlayerInvite()
    {
        Time.timeScale = 4f;
        float until = Time.realtimeSinceStartup + 60f;
        while (!Game.PlayerInviteOpenForTest && Time.realtimeSinceStartup < until) yield return null;
        Assert.IsTrue(Game.PlayerInviteOpenForTest, "the leader walked to the player and the box opened: " + string.Join(" | ", Log.TakeLast(8)));
        Assert.AreEqual(1, Game.PlayerInviteCountForTest);
    }

    // The group keeps recruiting without the player and never asks him a second time.
    IEnumerator AssertGroupNeverAsksAgain()
    {
        Assert.IsFalse(Game.PlayerInFormingPartyForTest);
        float until = Time.realtimeSinceStartup + 40f;
        while (Game.PartyStageForTest == "Recruiting" && Time.realtimeSinceStartup < until)
        {
            Assert.IsFalse(Game.PlayerInviteOpenForTest, "the group asked the player twice");
            Assert.IsFalse(Game.PlayerInFormingPartyForTest);
            yield return null;
        }
        Assert.AreEqual(1, Game.PlayerInviteCountForTest, "one invitation per group");
        Assert.IsFalse(Game.PlayerInFormingPartyForTest);
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator AcceptingAnNpcGroupInvitationLeadsToAPreparedOutingWithTheLeader()
    {
        yield return StartNpcDungeonGroup();
        yield return WaitForPlayerInvite();
        yield return Press(Key.F);
        Assert.IsFalse(Game.PlayerInviteOpenForTest);
        Assert.IsTrue(Game.PlayerInFormingPartyForTest, "the player joined the leader's group: " + string.Join(" | ", Log.TakeLast(8)));
        Assert.IsTrue(Game.FormingPartyForTest.Contains(Game.Guild.PlayerAdventurer));

        float until = Time.realtimeSinceStartup + 90f;
        while (Game.PreparedOuting == null && Time.realtimeSinceStartup < until)
        {
            // The player only walks to the square; the leader asks for the permission at the counter.
            if (Game.PartyStageForTest == "WalkingToSquare") PutBossAt(Game.PartySquareForTest);
            yield return null;
        }
        Assert.IsNotNull(Game.PreparedOuting, "the receptionist approved and the outing is ready at the gate: " + string.Join(" | ", Log.TakeLast(8)));
        Assert.AreEqual(groupMission, Game.PreparedOuting.Mission);
        Assert.AreEqual(OutingTuning.PartySize, Game.PreparedOuting.Party.Length, "the leader and the other NPCs go with the player");
        Assert.IsTrue(Game.PreparedOuting.Party.Contains(groupLeader.Data));
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator RejectingAnNpcGroupInvitationNeverAsksAgainForThatGroup()
    {
        yield return StartNpcDungeonGroup();
        yield return WaitForPlayerInvite();
        yield return Press(Key.X);
        Assert.IsFalse(Game.PlayerInviteOpenForTest);
        yield return AssertGroupNeverAsksAgain();
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator NoAnswerToAnNpcGroupInvitationCountsAsRejecting()
    {
        yield return StartNpcDungeonGroup();
        yield return WaitForPlayerInvite();
        float asked = Time.time;
        float until = Time.realtimeSinceStartup + 60f;
        while (Game.PlayerInviteOpenForTest && Time.realtimeSinceStartup < until) yield return null;
        Assert.IsFalse(Game.PlayerInviteOpenForTest, "the box closed by itself");
        Assert.GreaterOrEqual(Time.time - asked, GuildBootstrap.PlayerInviteAnswerSeconds - 1f, "it waited for the answer");
        yield return AssertGroupNeverAsksAgain();
    }
}
