using System.Collections;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The whole trip: hall -> gate -> hall. The arena plays on the departing guild while the hall boots again from its save, so
// what the siege decided and the kills made there must come back with the Boss.
public class SiegeReturnTests : GuildSceneFixture
{
    IEnumerator WaitFor(System.Func<bool> done, string what)
    {
        float end = Time.realtimeSinceStartup + 60f;
        while (!done())
        {
            Assert.Less(Time.realtimeSinceStartup, end, $"timed out waiting for {what}");
            yield return null;
        }
        yield return null;
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator SiegeOutcomeAndKillsComeBackToTheHall()
    {
        var before = Game.Guild;
        Game.DefendGateInPerson();
        yield return null;
        Assert.IsNull(Object.FindAnyObjectByType<ArenaBootstrap>(), "no horde at the gate: nothing to defend");

        before.OverflowActive = true;
        before.OverflowPressure = 100;
        before.Reputation = 30;
        before.Copper = 5000;
        Game.DefendGateInPerson();
        ArenaBootstrap arena = null;
        yield return WaitFor(() => (arena = Object.FindAnyObjectByType<ArenaBootstrap>()) && arena.InSiege && arena.Enemies.Count > 0, "the siege");
        var foe = arena.Enemies.Find(e => e && e.Alive && !e.Ally);
        var species = foe.Spec.Species;
        foe.Hurt(1e6f, "prueba");
        yield return WaitFor(() => ArenaBootstrap.BossGuild.Bestiary.TotalKills > 0, "the kill");

        ArenaBootstrap.ToGuild(); // walking out of an unfinished siege loses it
        GuildBootstrap hall = null;
        yield return WaitFor(() => (hall = Object.FindAnyObjectByType<GuildBootstrap>()) && hall.Guild != null && hall.Guild != before && ArenaBootstrap.ReturningSiege == null, "the hall");
        yield return null;
        Assert.IsFalse(hall.Guild.OverflowActive);
        Assert.AreEqual(30 - SiegeSession.DefeatReputationLoss, hall.Guild.Reputation);
        Assert.AreEqual(1, hall.Guild.Bestiary.Get(species)?.Kills);
        var saved = SaveFormat.Restore(SaveFormat.Read(Saves.Json));
        Assert.IsFalse(saved.OverflowActive, "the outcome must be saved, not only shown");
        Assert.AreEqual(1, saved.Bestiary.Get(species)?.Kills);
    }

    // It glided along the floor to the gate, and hit it lying down. And a siege is not the practice arena: no wave of it is cleared.
    [UnityTest, Timeout(240000)]
    public IEnumerator AnInvaderOnTheGroundStaysWhereItFell()
    {
        Game.Guild.OverflowActive = true;
        Game.Guild.OverflowPressure = 100;
        Game.DefendGateInPerson();
        ArenaBootstrap arena = null;
        yield return WaitFor(() => (arena = Object.FindAnyObjectByType<ArenaBootstrap>()) && arena.InSiege && arena.Enemies.Exists(e => e && e.Alive && !e.Ally && e.OnItsFeet), "the invaders");
        var foe = arena.Enemies.Find(e => e && e.Alive && !e.Ally && e.OnItsFeet);
        yield return null;
        yield return null;
        foe.Statuses.Apply(Status.Shock, seconds: 2f);
        yield return null;
        Assert.IsFalse(foe.OnItsFeet);
        var at = foe.transform.position;
        for (float end = Time.time + 0.5f; Time.time < end;) yield return null;
        Assert.Less(Vector3.Distance(at, foe.transform.position), 0.6f, "3.1 m/s towards the gate would be 1.5 m");
        ArenaBootstrap.ToGuild();
        yield return WaitFor(() => Object.FindAnyObjectByType<GuildBootstrap>(), "the hall");
    }

    // Falling at the gate is not the end: the fight goes on in the town, with the player whole again.
    [UnityTest, Timeout(240000)]
    public IEnumerator FallingAtTheGateMovesTheFightToTheTown()
    {
        Game.Guild.OverflowActive = true;
        Game.Guild.OverflowPressure = 100;
        Game.DefendGateInPerson();
        ArenaBootstrap arena = null;
        yield return WaitFor(() => (arena = Object.FindAnyObjectByType<ArenaBootstrap>()) && arena.InSiege && arena.Enemies.Count > 0, "the siege");
        Assert.AreEqual(SiegePhase.GateDefense, arena.SiegePhaseNow);

        arena.Player.HurtForTest(1e6f);
        yield return WaitFor(() => arena.SiegePhaseNow != SiegePhase.GateDefense, "the end of the gate defence");
        Assert.AreEqual(SiegePhase.TownDefense, arena.SiegePhaseNow);
        Assert.IsTrue(arena.Player.Alive);
        Assert.Greater(arena.Player.Health, arena.Player.MaxHealth * 0.5f, "whole, less what the invaders took since");

        // Past the practice arena's restart (2.5 s): still the siege and its invaders. That restart would destroy them all.
        var invaders = arena.Enemies.FindAll(e => e && !e.Ally);
        Assert.IsNotEmpty(invaders);
        yield return new WaitForSecondsRealtime(3f);
        Assert.IsTrue(arena.InSiege);
        Assert.IsTrue(invaders.Exists(e => e), "the practice wave replaced the invaders");
        ArenaBootstrap.ToGuild();
        yield return WaitFor(() => Object.FindAnyObjectByType<GuildBootstrap>() && ArenaBootstrap.ReturningSiege == null, "the hall");
    }

    // Two invaders for each defender on their feet, and one comes in for each that falls.
    [UnityTest, Timeout(120000)]
    public IEnumerator InvadersComeInTwoForEachDefender()
    {
        // The Boss and one more: with the whole guild up the wave comes in at once and nobody is left waiting outside.
        var fit = SiegeDefenceRules.Defenders(Game.Guild, null);
        for (int i = 1; i < fit.Count; i++) fit[i].InjuredUntilDay = Game.Guild.Day + 2;
        Game.Guild.OverflowActive = true;
        Game.Guild.OverflowPressure = 100;
        Game.DefendGateInPerson();
        ArenaBootstrap arena = null;
        int Invaders() => arena.Enemies.FindAll(e => e && e.Alive && !e.Ally).Count;
        yield return WaitFor(() => (arena = Object.FindAnyObjectByType<ArenaBootstrap>()) && arena.InSiege && Invaders() > 0, "the siege");
        int limit = SiegeQueue.Limit(1 + arena.Enemies.FindAll(e => e && e.Alive && e.Ally).Count);
        Assert.Less(limit, SiegeWaveRules.WaveEnemies, "some must still be waiting outside");
        Assert.AreEqual(limit, Invaders());
        var first = arena.Enemies.FindAll(e => e && !e.Ally);
        first[0].Hurt(1e6f, "prueba");
        yield return WaitFor(() => arena.Enemies.Exists(e => e && !e.Ally && !first.Contains(e)), "the next one");
        Assert.LessOrEqual(Invaders(), limit);
        ArenaBootstrap.ToGuild();
        yield return WaitFor(() => Object.FindAnyObjectByType<GuildBootstrap>() && ArenaBootstrap.ReturningSiege == null, "the hall");
    }

    // Everyone fit at the guild fights as themselves; whoever falls is hurt and in bed once back, and the rest go on.
    [UnityTest, Timeout(240000)]
    public IEnumerator TheGuildDefendsAndTheFallenEndUpInBed()
    {
        var before = Game.Guild;
        Assert.Greater(before.Adventurers.Count, 1);
        before.OverflowActive = true;
        before.OverflowPressure = 100;
        Game.DefendGateInPerson();
        ArenaBootstrap arena = null;
        yield return WaitFor(() => (arena = Object.FindAnyObjectByType<ArenaBootstrap>()) && arena.InSiege && arena.Enemies.Count > 0, "the siege");
        var defenders = arena.Enemies.FindAll(e => e && e.Ally);
        CollectionAssert.AreEquivalent(SiegeDefenceRules.Defenders(before, null).ConvertAll(a => a.ShownName), defenders.ConvertAll(e => e.Name));
        Assert.IsTrue(defenders.TrueForAll(e => e.Spec.Duelist?.Who != null), "themselves, not goblins with their name");
        var fallen = defenders[0].Spec.Duelist.Who.Name;
        defenders[0].Hurt(1e6f, "prueba");
        yield return WaitFor(() => !defenders[0] || !defenders[0].Alive, "the fall");

        ArenaBootstrap.ToGuild();
        GuildBootstrap hall = null;
        yield return WaitFor(() => (hall = Object.FindAnyObjectByType<GuildBootstrap>()) && hall.Guild != null && hall.Guild != before && ArenaBootstrap.ReturningSiege == null, "the hall");
        var hurt = hall.Guild.Adventurers.Find(a => a.Name == fallen);
        Assert.IsTrue(hall.Guild.IsInjured(hurt));
        var npc = System.Array.Find(Npcs(), n => n.Data == hurt);
        Assert.AreEqual(AdventurerNpc.State.Home, npc.Current);
        Assert.AreEqual(1, hall.Guild.Adventurers.FindAll(hall.Guild.IsInjured).Count);
    }

    // Out when the horde comes, due back while it lasts: they join from behind, and their mission is settled once home.
    [UnityTest, Timeout(240000)]
    public IEnumerator WhoeverIsDueBackJoinsTheDefence()
    {
        var before = Game.Guild;
        var traveller = System.Array.Find(Npcs(), n => SiegeDefenceRules.CanDefend(before, n.Data));
        var mission = new Mission("Encargo de prueba", traveller.Data.Rank, false, 50);
        traveller.ResumeAway(mission, 3f);
        before.OverflowActive = true;
        before.OverflowPressure = 100;
        Game.DefendGateInPerson();
        string name = traveller.Data.ShownName;
        ArenaBootstrap arena = null;
        yield return WaitFor(() => (arena = Object.FindAnyObjectByType<ArenaBootstrap>()) && arena.InSiege && arena.Enemies.Count > 0, "the siege");
        Assert.IsFalse(arena.Enemies.Exists(e => e && e.Ally && e.Name == name), "still out");
        yield return WaitFor(() => arena.Enemies.Exists(e => e && e.Ally && e.Name == name), "the return");

        ArenaBootstrap.ToGuild();
        GuildBootstrap hall = null;
        yield return WaitFor(() => (hall = Object.FindAnyObjectByType<GuildBootstrap>()) && hall.Guild != null && hall.Guild != before && ArenaBootstrap.ReturningSiege == null, "the hall");
        Assert.IsFalse(System.Array.Exists(Npcs(), n => n.Mission?.Name == mission.Name), "the mission was settled");
    }

    // With no wall in the way, whoever nobody stops goes through to the town: the field's edge used to hold them for ever.
    [UnityTest, Timeout(240000)]
    public IEnumerator AnInvaderNobodyStopsGetsIntoTheTown()
    {
        Game.Guild.OverflowActive = true;
        Game.Guild.OverflowPressure = 100;
        Game.Guild.WallLevel = 0;
        Game.DefendGateInPerson();
        ArenaBootstrap arena = null;
        yield return WaitFor(() => (arena = Object.FindAnyObjectByType<ArenaBootstrap>()) && arena.InSiege && arena.Enemies.Count > 0, "the siege");
        foreach (var ally in arena.Enemies.FindAll(e => e && e.Ally)) ally.transform.position = new Vector3(8f, 0f, 9f);
        arena.Player.Teleport(new Vector3(-8f, 0f, 9f));
        arena.Enemies.Find(e => e && e.Alive && !e.Ally).transform.position = new Vector3(0f, 0f, -9.5f);
        var siege = (SiegeSession)typeof(ArenaBootstrap).GetField("activeSiege", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(arena);
        float end = Time.realtimeSinceStartup + 5f;
        while (siege.BreachedEnemies.Count == 0 && Time.realtimeSinceStartup < end) yield return null;
        Assert.Greater(siege.BreachedEnemies.Count, 0);
        ArenaBootstrap.ToGuild();
        yield return WaitFor(() => Object.FindAnyObjectByType<GuildBootstrap>() && ArenaBootstrap.ReturningSiege == null, "the hall");
    }
}
