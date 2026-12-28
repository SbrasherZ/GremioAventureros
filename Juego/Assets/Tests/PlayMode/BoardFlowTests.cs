using System;
using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using State = AdventurerNpc.State;

// Mission board flow: NPCs walk to the board before going to the square/counter, reserve their picked paper off the board,
// return it on party disband/give-up or counter rejection, refresh OpenContracts, log mid-day waves, and tear contracts.
public class BoardFlowTests : GuildSceneFixture
{
    const float TimeScale = 20f;
    const float Cooldown = 3.5f;
    const float BoardVisitRadius = 2.5f;

    static AdventurerNpc Viewer(string userId) => Npcs().FirstOrDefault(n => n.Data.ViewerId == userId);

    static float FlatDistance(Vector3 a, Vector3 b) =>
        Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    static void HoldOtherNpcs(AdventurerNpc active)
    {
        int i = 0;
        foreach (var npc in Npcs())
        {
            if (npc == active) continue;
            npc.Data.ViewerId ??= $"hold_{i++}";
        }
    }

    IEnumerator Until(Func<bool> done, float timeout, string what, Action everyFrame = null, Func<string> info = null)
    {
        float end = Time.time + timeout;
        while (!done())
        {
            Assert.Less(Time.time, end, $"timed out waiting for {what} {info?.Invoke()}");
            yield return null;
            everyFrame?.Invoke();
        }
    }

    string Snapshot(AdventurerNpc npc, Guild guild) =>
        "[state=" + npc.Current + " party=" + Game.PartyMission?.Name + " reserved=" + guild.Reserved.Count
        + " board=" + string.Join(",", guild.Board.Select(m => m.Name)) + " pos=" + npc.transform.position
        + " log=" + string.Join(" / ", Log.TakeLast(4)) + "]";

    IEnumerator Wait(float seconds)
    {
        float end = Time.time + seconds;
        yield return Until(() => Time.time >= end, seconds + 2f, "time to pass");
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator NpcWalksToBoardBeforeCounterAndReservesPaperWhilePartyForms()
    {
        var chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);
        guild.DayTime = Guild.TimeAt(12); // hours away from any wave or dawn

        chat.Send("Ana", "!invocar guerrero");
        yield return null;
        var ana = Viewer("ana");
        Assert.IsNotNull(ana, "Ana was not summoned");
        HoldOtherNpcs(ana);

        guild.Board.Clear();
        guild.Reserved.Clear();
        var dungeon = guild.Dungeon(Rank.F, 1, "Limpiar mazmorra de rango F");
        dungeon.PostedDay = guild.Day;
        guild.Board.Add(dungeon);

        Time.timeScale = TimeScale;
        yield return Until(() => GuildHall.IsInReception(ana.transform.position) && ana.Current == State.Idle, 30f, "Ana idle in Reception");
        yield return Wait(Cooldown);

        int openBefore = guild.OpenContracts;
        Assert.AreEqual(1, openBefore);
        Assert.IsTrue(guild.Board.Contains(dungeon));

        bool visitedBoard = false;
        bool reachedCounterBeforeBoard = false;
        chat.Send("Ana", "!grupo");
        yield return null;
        // She may already stand at the board (Reception is small), then she picks at once and starts forming the party.
        Assert.IsTrue(ana.Current == State.ToBoard || ana.Current == State.Waiting, "commanded viewer NPC must go to the board, never to the counter first");

        yield return Until(() => Game.PartyMission == dungeon, 60f, "Ana to reach the board and start forming the party", () =>
        {
            if (FlatDistance(ana.transform.position, GuildHall.MissionBoardSpot) <= BoardVisitRadius)
                visitedBoard = true;
            if (!visitedBoard && ana.AtCounterSpot)
                reachedCounterBeforeBoard = true;
        });
        if (FlatDistance(ana.transform.position, GuildHall.MissionBoardSpot) <= BoardVisitRadius)
            visitedBoard = true;

        Assert.IsTrue(visitedBoard, "Ana must walk to the mission board before picking");
        Assert.IsFalse(reachedCounterBeforeBoard, "Ana must never visit the counter before reading the board");
        Assert.IsFalse(guild.Board.Contains(dungeon), "picked paper must leave guild.Board while the party forms");
        Assert.IsTrue(guild.Reserved.Contains(dungeon), "picked paper must be held in guild.Reserved while the party forms");
        Assert.AreEqual(openBefore - 1, guild.OpenContracts, "guild.OpenContracts must drop by one while the paper is reserved");
        Time.timeScale = 1f;
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator AnNpcReadsTheBoardForAWhileAndKeepsTheReasonOfItsPick()
    {
        var guild = Game.Guild;
        guild.DayTime = Guild.TimeAt(12);
        var npc = Npcs()[0];
        npc.Data.Copper = 0;
        guild.DayTime = Guild.TimeAt(Guild.BedHour(npc.Data) + 11);
        HoldOtherNpcs(npc);
        guild.Board.Clear();
        guild.Reserved.Clear();
        guild.Board.Add(new Mission("Encargo barato", Rank.F, false, 20));
        guild.Board.Add(new Mission("Encargo caro", Rank.F, false, 400));

        Time.timeScale = TimeScale;
        yield return Until(() => GuildHall.IsInReception(npc.transform.position) && npc.Current == State.Idle, 30f, "the NPC idle in Reception");
        npc.WhyMission = null;
        npc.GoToBoard();
        float arrived = -1f;
        yield return Until(() => npc.WhyMission != null, 90f, "the NPC to pick a contract", () =>
        {
            if (npc.Current != State.ToBoard) npc.GoToBoard(); // something else called it away
            else if (arrived < 0f && FlatDistance(npc.transform.position, npc.CounterDestination) < 0.3f) arrived = Time.time;
        });
        Assert.Greater(arrived, 0f, "it never stood at the board");
        Assert.GreaterOrEqual(Time.time - arrived, 2.5f, "it picked without reading");
        Assert.IsNotNull(npc.Why);
        Debug.Log($"[QA] {npc.Data.Name} took {npc.WhyMission.Name}: {DisplayText.WhySpanish(npc.Why)}");
        Time.timeScale = 1f;
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator MandatoryPartyGiveUpReturnsReservedPaperAndRestoresOpenContracts()
    {
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);

        guild.Board.Clear();
        guild.Reserved.Clear();
        var jobC = guild.Job(Rank.C, "Encargo de rango C");
        jobC.PostedDay = guild.Day;
        guild.Board.Add(jobC);

        var npcs = Npcs();
        var lone = npcs[0];
        lone.Data.Rank = Rank.C;
        lone.Data.Level = Adventurer.MinLevel(Rank.C);
        lone.Data.Copper = 0;
        lone.Data.Wheat = NeedsTuning.WheatPerBread; // if it is a cook: with neither wheat nor money it would go to the farms instead
        guild.DayTime = Guild.TimeAt(Guild.BedHour(lone.Data) + 11); // awake for hours, like the other mandatory-party test
        for (int i = 1; i < npcs.Length; i++)
        {
            npcs[i].Data.Rank = Rank.F;
            npcs[i].Data.Level = Adventurer.MinLevel(Rank.F);
        }
        HoldOtherNpcs(lone);

        int openBefore = guild.OpenContracts;
        Assert.AreEqual(1, openBefore);

        // The walk to the board is covered by the viewer test above; here the pick is called directly so no other NPC can
        // grab the single forming-party slot first.
        Game.RequestMission(lone);
        Assert.AreSame(jobC, Game.PartyMission, "rank C job must enter the party-forming path: " + Snapshot(lone, guild));
        Time.timeScale = TimeScale;
        Assert.IsFalse(guild.Board.Contains(jobC), "reserved paper must be off guild.Board while recruiting");
        Assert.IsTrue(guild.Reserved.Contains(jobC), "reserved paper must be in guild.Reserved while recruiting");
        Assert.AreEqual(openBefore - 1, guild.OpenContracts, "OpenContracts must drop by one while reserved");

        yield return Until(() => !Game.TryGetPartySlot(lone, out _, out _), 120f, "lone rank C recruiter to give up and disband");
        Assert.IsTrue(Log.Any(l => l.Contains("nadie se sumó para el encargo")), "expected give-up disband log");
        Assert.IsTrue(guild.Board.Contains(jobC), "paper must return to guild.Board after the forming party gives up");
        Assert.IsFalse(guild.Reserved.Contains(jobC), "paper must leave guild.Reserved after returning to the board");
        Assert.AreEqual(openBefore, guild.OpenContracts, "OpenContracts must return to its original count after disband");
        Time.timeScale = 1f;
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator RejectingCounterRequestReturnsPaperAndTearingContractCostsReputation()
    {
        var chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);
        guild.DayTime = Guild.TimeAt(12);

        chat.Send("Ana", "!invocar guerrero");
        yield return null;
        var ana = Viewer("ana");
        Assert.IsNotNull(ana);
        HoldOtherNpcs(ana);

        guild.Board.Clear();
        guild.Reserved.Clear();
        var jobF = guild.Job(Rank.F, "Encargo de rango F");
        jobF.PostedDay = guild.Day;
        guild.Board.Add(jobF);
        var extra = guild.Dungeon(Rank.F, 1, "Mazmorra de prueba");
        extra.PostedDay = guild.Day;
        guild.Board.Add(extra);

        Time.timeScale = TimeScale;
        yield return Until(() => GuildHall.IsInReception(ana.transform.position) && ana.Current == State.Idle, 30f, "Ana idle in Reception");
        yield return Wait(Cooldown);

        int openBefore = guild.OpenContracts;
        Assert.AreEqual(2, openBefore);

        PutBossAt(AtCounter);
        chat.Send("Ana", "!mision");
        yield return Until(() => Game.TryGetClosedRequest(ana, out _, out _), 60f, "Ana's solo job request to reach the counter");
        Assert.IsFalse(guild.Board.Contains(jobF), "solo job paper must be off guild.Board while waiting at the counter");
        Assert.IsTrue(guild.Reserved.Contains(jobF));
        Assert.AreEqual(openBefore - 1, guild.OpenContracts);

        Time.timeScale = 1f;
        yield return Press(Key.Q);
        Assert.IsFalse(Game.TryGetClosedRequest(ana, out _, out _), "Ana's request must be rejected");
        Assert.IsTrue(guild.Board.Contains(jobF), "rejected counter request must return the paper to guild.Board");
        Assert.IsFalse(guild.Reserved.Contains(jobF));
        Assert.AreEqual(openBefore, guild.OpenContracts, "OpenContracts must be restored after rejection");

        guild.Reputation = 10;
        int repBefore = guild.Reputation;
        Assert.IsTrue(Game.TearContractFromBoard(extra), "tearing an open contract from the board must succeed");
        Assert.IsFalse(guild.Board.Contains(extra), "torn contract must leave guild.Board");
        Assert.AreEqual(repBefore + Guild.TornContractReputation, guild.Reputation, "tearing a contract must apply Guild.TornContractReputation");
        Assert.AreEqual(openBefore - 1, guild.OpenContracts);
        Assert.IsTrue(Log.Any(l => l.Contains($"El Jefe rompe el contrato «{extra.Name}»")), "missing log line for torn contract");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator MidDayWavePostsNewContractsAndLogsInSpanish()
    {
        var guild = Game.Guild;
        HoldOtherNpcs(null);
        int openBefore = guild.OpenContracts;
        guild.DayTime = Guild.TimeAt(Guild.PhaseHours[(int)DayPhase.Day]) - 1.5;

        Time.timeScale = 10f;
        yield return Until(() => guild.Phase == DayPhase.Day, 10f, "clock to enter Day phase");
        yield return null;

        Assert.Greater(guild.OpenContracts, openBefore, "mid-day wave must add contracts to the board");
        Assert.IsTrue(Log.Any(l => l.Contains("contratos nuevos al tablón") || l.Contains("1 contrato nuevo al tablón")),
            "expected Spanish log line when a mid-day contract wave arrives");
        Time.timeScale = 1f;
    }
}
