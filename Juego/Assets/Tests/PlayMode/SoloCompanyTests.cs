using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using State = AdventurerNpc.State;

// Solo dungeon company flow at the counter: resisting R ("Quiero ir solo"), demanding company when disobeying (anger,
// paper returned to board, relation drop, AngryUntil rest), and demanding company when obeying (one-more recruit target 2).
public class SoloCompanyTests : GuildSceneFixture
{
    [TearDown]
    public void ResetOverrides()
    {
        GuildBootstrap.ResistCompanyOverride = null;
        GuildBootstrap.ObeyDemandOverride = null;
    }

    static void HoldOtherNpcs(AdventurerNpc active)
    {
        int i = 0;
        foreach (var npc in Npcs())
        {
            if (npc == active) continue;
            npc.Data.ViewerId ??= $"hold_{i++}";
        }
    }

    (AdventurerNpc npc, Mission dungeon) SetupSoloDungeonRequest(List<string> traits)
    {
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);

        var npc = Npcs().First(n => !n.IsViewer);
        HoldOtherNpcs(npc);

        npc.Data.Rank = Rank.F;
        npc.Data.Level = Adventurer.MinLevel(Rank.F) + 7; // safe solo death risk without triggering CanAscend
        npc.Data.Traits = traits;
        npc.Data.BossRelation = 0;
        npc.Data.Hunger = NeedsTuning.Full;
        npc.Data.Copper = 500;
        npc.AngryUntil = 0f;
        guild.DayTime = Guild.TimeAt(Guild.BedHour(npc.Data) + 11); // awake for hours

        guild.Board.Clear();
        guild.Reserved.Clear();
        var dungeon = guild.Dungeon(Rank.F, 0.8, "Mazmorra de prueba solo");
        dungeon.PostedDay = guild.Day;
        guild.Board.Add(dungeon);

        Game.RequestMission(npc);
        Assert.IsTrue(Game.TryGetClosedRequest(npc, out int size, out var picked), "expected solo dungeon request at the counter");
        Assert.AreEqual(1, size, "solo dungeon request must have Party.Count == 1");
        Assert.AreSame(dungeon, picked);
        Assert.IsFalse(guild.Board.Contains(dungeon), "reserved dungeon paper must leave guild.Board");
        Assert.IsTrue(guild.Reserved.Contains(dungeon));
        return (npc, dungeon);
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator SoloDungeonNpcResistsCompanyRequestAndStaysAtCounter()
    {
        var (npc, dungeon) = SetupSoloDungeonRequest(new List<string> { "reckless" });
        GuildBootstrap.ResistCompanyOverride = true;

        PutBossAt(AtCounter);
        yield return Press(Key.E);
        Assert.IsTrue(Game.InCounterMode, "E at the counter should enter counter mode");
        Assert.IsTrue(Game.PartyNoteShown, "Boss in counter mode should see the solo dungeon request");
        Assert.AreEqual(npc, Game.PartyLeader);
        Assert.IsFalse(Game.PartyResisted);

        yield return Press(Key.R);

        Assert.IsTrue(Game.PartyResisted, "R on a resisting solo dungeon NPC must set req.Resisted");
        Assert.IsTrue(Game.TryGetClosedRequest(npc, out int size, out var mission), "resisted request must stay at the counter");
        Assert.AreEqual(1, size);
        Assert.AreSame(dungeon, mission);
        Assert.AreEqual(0, Game.FormingPartyCount, "resisted request must not start recruiting");
        Assert.AreEqual("Quiero ir solo", Game.BubbleTextOf(npc));
        Assert.IsTrue(Log.Any(l => l.Contains(SpanishText.Polish($"{npc.Data.ShownName} se resiste: quiere ir solo"))), "missing Spanish resist log line");

        // Letting him go solo with E approves the request and adds ApproveRelationGain (+1).
        int relationBefore = npc.Data.BossRelation;
        yield return Press(Key.E);
        Assert.IsFalse(Game.TryGetClosedRequest(npc, out _, out _), "E while resisted must approve the solo dungeon request");
        Assert.IsTrue(npc.Current is State.ToDoor or State.OnMission, "approved solo dungeon NPC must depart");
        Assert.AreEqual(relationBefore + Guild.ApproveRelationGain, npc.Data.BossRelation, "approving must call NoteApproved (+1)");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator DemandingCompanyWhenNpcDisobeysReturnsPaperLowersRelationAndSetsAngryUntil()
    {
        var guild = Game.Guild;
        var (npc, dungeon) = SetupSoloDungeonRequest(new List<string> { "reckless" });
        GuildBootstrap.ResistCompanyOverride = true;
        GuildBootstrap.ObeyDemandOverride = false;

        PutBossAt(AtCounter);
        yield return Press(Key.E);
        yield return Press(Key.R);
        Assert.IsTrue(Game.PartyResisted);

        float beforeDemand = Time.time;
        yield return Press(Key.R);

        Assert.IsFalse(Game.TryGetClosedRequest(npc, out _, out _), "disobeying demand must remove the request from the counter");
        Assert.AreEqual(0, Game.FormingPartyCount, "disobeying demand must not start recruiting");
        Assert.IsTrue(guild.Board.Contains(dungeon), "disobeying demand must return the paper to guild.Board");
        Assert.IsFalse(guild.Reserved.Contains(dungeon), "returned paper must leave guild.Reserved");
        Assert.AreEqual(-(Guild.DemandRelationDropBold + Guild.AngerRelationDrop), npc.Data.BossRelation,
            "disobeying reckless NPC must lose DemandRelationDropBold + AngerRelationDrop");
        Assert.GreaterOrEqual(npc.AngryUntil, beforeDemand + (float)Guild.AngryRestSeconds - 1f,
            "disobeying NPC must set AngryUntil to Time.time + Guild.AngryRestSeconds");
        Assert.IsTrue(npc.IsAngryResting, "disobeying NPC must be in angry rest");
        Assert.AreEqual("Haré lo que yo quiera", Game.BubbleTextOf(npc));
        Assert.IsTrue(Log.Any(l => l.Contains(SpanishText.Polish($"{npc.Data.ShownName} se enoja con el Jefe y se va"))), "missing Spanish anger log line");
        Assert.IsTrue(npc.Current is State.Returning or State.Idle or State.Strolling, "angry NPC must walk away to idle/stroll");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator DemandingCompanyWhenNpcObeysStartsOneMoreRecruitWithTargetTwo()
    {
        var guild = Game.Guild;
        var (npc, dungeon) = SetupSoloDungeonRequest(new List<string>());
        GuildBootstrap.ResistCompanyOverride = true;
        GuildBootstrap.ObeyDemandOverride = true;

        PutBossAt(AtCounter);
        yield return Press(Key.E);
        yield return Press(Key.R);
        Assert.IsTrue(Game.PartyResisted);

        yield return Press(Key.R);

        Assert.IsFalse(Game.TryGetClosedRequest(npc, out _, out _), "obeying demand must move the request off the counter into recruiting");
        Assert.Greater(Game.FormingPartyCount, 0, "obeying demand must start the forming party");
        Assert.AreEqual(2, Game.FormingPartyTarget, "one-more recruit from solo must set partyTarget == 2");
        Assert.AreSame(dungeon, Game.PartyMission);
        Assert.IsTrue(guild.Reserved.Contains(dungeon), "paper must stay reserved while recruiting one more");
        Assert.AreEqual(-Guild.DemandRelationDrop, npc.Data.BossRelation, "obeying non-bold NPC must lose DemandRelationDrop");
        Assert.IsFalse(npc.IsAngryResting, "obeying NPC must not be angry-resting");
        Assert.IsTrue(Log.Any(l => l.Contains(SpanishText.Polish($"{npc.Data.ShownName} acepta ir acompañado"))), "missing Spanish obey log line");
    }
}
