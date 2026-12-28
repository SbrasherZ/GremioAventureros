using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using State = AdventurerNpc.State;

// Viewers from the stream chat, fed straight into the simulated chat source (not through the F2 text field).
public class ViewerChatTests : GuildSceneFixture
{
    const float TimeScale = 20f, Cooldown = 3.5f; // a little over the game's per-viewer cooldown
    // Hall to town gate is some 260 m: about 75 game seconds since NPCs walk the last 25 m (paces of 2026-11-25).
    const float GateWalkSeconds = 120f;
    SimulatedChat chat;
    bool eHeld;

    static AdventurerNpc Viewer(string userId) => Npcs().FirstOrDefault(n => n.Data.ViewerId == userId);
    List<string> RepliesTo(string name) => chat.Replies.Where(r => r.StartsWith($"@{name} ")).ToList();
    string LastReplyTo(string name) => RepliesTo(name).LastOrDefault() ?? "";

    // Runs the game until done(), failing after timeout game seconds. Every frame: never above the capacity;
    // with approve, the Boss approves every party that asks.
    IEnumerator Until(Func<bool> done, float timeout, string what, bool approve = false, Action everyFrame = null)
    {
        float end = Time.time + timeout;
        while (!done())
        {
            Assert.Less(Time.time, end, $"timed out waiting for {what}");
            yield return null;
            var guild = Game.Guild;
            Assert.LessOrEqual(guild.Adventurers.Count, guild.Capacity, "adventurers above the capacity");
            // One who left the guild fed up (task 31) is no longer an adventurer of it while it walks out to the gate.
            Assert.LessOrEqual(Npcs().Count(n => guild.Adventurers.Contains(n.Data)), guild.Capacity, "NPCs above the capacity");
            everyFrame?.Invoke();
            if (eHeld) { KeysUp(); eHeld = false; }
            else if (approve && Game.PartyClosed) { if (!Game.InCounterMode) PutBossAt(AtCounter); KeyDown(Key.E); eHeld = true; }
        }
    }

    IEnumerator Wait(float seconds, Action everyFrame = null)
    {
        float end = Time.time + seconds;
        yield return Until(() => Time.time >= end, seconds + 1, "time to pass", false, everyFrame);
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator ViewersBidOnlyTheirOwnCoins()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        foreach (var a in guild.Adventurers) a.Copper = 0; // no NPC competes
        chat.Send("Ana", "!pujar 250");
        chat.Send("Ana", "!invocar guerrero"); // inside the cooldown: ignored
        yield return Wait(Cooldown);
        StringAssert.Contains("no hay subasta activa", LastReplyTo("Ana"));
        chat.Send("Ana", "!invocar guerrero");
        yield return Wait(Cooldown);
        var ana = Viewer("ana").Data;
        ana.Copper = 1000;
        ana.Equip(null, null); // no old sword to sell on: her purse shows only the bid
        var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 11, 22, Rarity.Rare);
        sword.AppraisedValue = 200;
        guild.Storage.Add(sword);
        int till = guild.Copper;
        Game.StartAuction(sword, 200);

        chat.Send("Ana", "!pujar 2000000000");
        chat.Send("Bruno", "!pujar 250");
        yield return Wait(Cooldown);
        StringAssert.Contains("no te alcanza", LastReplyTo("Ana"));
        StringAssert.Contains("!unirse", LastReplyTo("Bruno"));
        chat.Send("Ana", "!pujar 250");
        yield return Wait(Cooldown);
        StringAssert.Contains("registrada", LastReplyTo("Ana"));
        yield return Until(() => !guild.Storage.Contains(sword), 40f, "the hammer to fall");
        Assert.AreEqual(sword, ana.MainHand);
        Assert.LessOrEqual(ana.Copper, 750, "Ana paid her bid");
        Assert.LessOrEqual(guild.Copper, till + 250);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ViewersSummonCommandTheirAdventurersAndFindThemAfterAReboot()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat; // read every frame, so it takes over from the one the boot made
        var guild = Game.Guild;
        Assert.AreEqual((10, 10), (guild.Capacity, guild.Adventurers.Count)); // start population is 10 now
        Assert.IsTrue(guild.Adventurers.TrueForAll(a => a.ViewerId == null));
        Time.timeScale = TimeScale;

        // Three viewers summon with different classes while the guild is full: three of the guild's own NPCs make room.
        chat.Send("Ana", "!invocar guerrero");
        chat.Send("Bruno", "!INVOCAR Hechicero");
        chat.Send("Ceci", "!invoca tirador");
        chat.Send("Dani", "!bailar"); // unknown commands and plain chat: ignored silently
        chat.Send("Dani", "hola a todos");
        yield return Wait(0.5f);
        var expected = new[] { ("ana", "Ana", AdventurerClass.Warrior), ("bruno", "Bruno", AdventurerClass.Sorcerer), ("ceci", "Ceci", AdventurerClass.Marksman) };
        foreach (var (id, name, type) in expected)
        {
            var npc = Viewer(id);
            Assert.IsNotNull(npc, $"{name} was not summoned");
            Assert.AreEqual((name, type, Rank.F, 1), (npc.Data.Name, npc.Data.Class, npc.Data.Rank, npc.Data.Level));
            StringAssert.StartsWith($"@{name} llegaste al gremio: {DisplayText.Of(type)}", RepliesTo(name).Single());
        }
        Assert.AreEqual(10, guild.Adventurers.Count); // start population is 10 now
        Assert.AreEqual(7, guild.Adventurers.Count(a => a.ViewerId == null)); // start population is 10 now (10 - 3 viewers)
        Assert.AreEqual(3, Log.Count(l => l.Contains("vuelve a su mundo para dejar sitio a")));
        Assert.IsEmpty(RepliesTo("Dani"));

        // A hostile name is cleaned before it reaches the HUD, the log or the chat; an unknown class gets a random one and the list.
        chat.Send("<color=red>Ev\nil</color>‮" + new string('x', 40), "!invocar mago");
        yield return Wait(0.5f);
        var evil = Npcs().Single(n => n.IsViewer && n.Data.ViewerId.StartsWith("<color"));
        string evilName = evil.Data.Name;
        Assert.LessOrEqual(evilName.Length, ChatCommands.MaxNameLength);
        Assert.IsFalse(evilName.Any(c => c == '<' || c == '>' || char.IsControl(c) || c == '‮'), evilName);
        StringAssert.StartsWith("color=redEvil/color", evilName);
        StringAssert.Contains("clase al azar", RepliesTo(evilName).Single());
        Assert.AreEqual(10, guild.Adventurers.Count); // start population is 10 now

        // Viewers' adventurers do nothing on their own, while the guild's NPCs go about their business.
        var ids = new[] { "ana", "bruno", "ceci", evil.Data.ViewerId };
        bool othersWorked = false;
        yield return Wait(40, () =>
        {
            foreach (var id in ids) Assert.AreEqual(State.Idle, Viewer(id).Current, $"{id} moved without a command");
            othersWorked |= Npcs().Any(n => !n.IsViewer && n.Current != State.Idle);
        });
        Assert.IsTrue(othersWorked, "the guild's own NPCs should keep working");

        // A second summon reports the adventurer instead of making another.
        chat.Send("Ana", "!invocar caballero");
        yield return null; // let UpdateChat stamp lastCommand before counting Cooldown
        yield return Wait(Cooldown);
        StringAssert.StartsWith("@Ana ya tienes a Ana: Guerrero de rango F, nivel 1", LastReplyTo("Ana"));
        Assert.AreEqual(1, guild.Adventurers.Count(a => a.ViewerId == "ana"));

        // !mision: Ana takes a job of her rank, turns down commands while busy, comes back with a reply and waits again.
        var ana = Viewer("ana");
        chat.Send("Ana", "!misión");
        yield return null; // let UpdateChat stamp lastCommand before counting Cooldown
        yield return Wait(Cooldown);
        Assert.AreNotEqual(State.Idle, ana.Current, "Ana did not leave for the job");
        int repliesBeforeBusy = RepliesTo("Ana").Count;
        chat.Send("Ana", "!grupo");
        yield return null; // processed on the next UpdateChat; check new replies since Ana may also reach the board and reply "pide permiso"
        var busyReplies = RepliesTo("Ana").Skip(repliesBeforeBusy).ToList();
        Assert.IsTrue(busyReplies.Any(r => r.EndsWith("espera a que termine")),
            "expected busy reply ending with 'espera a que termine', got: " + string.Join(" | ", busyReplies));
        // Any job of her rank: rank F board jobs are errands since task 95, so the title varies and the result may be partial.
        string Result(string name) => RepliesTo(name).FirstOrDefault(r => Regex.IsMatch(r, "«[^»]+»: (Exito|Fracaso|Derrota|Parcial)"));
        // Every job goes through the counter note (2026-11-21): the Boss approves the requests while she is out.
        yield return Until(() => Result("Ana") != null, 420, "Ana's job result", approve: true);
        // Expectation changed on purpose: one F job gives 141 exp (JobShare 0.25 of 565) and a gathering trip 56 (GatherTripShare 0.1);
        // level 1 needs 565, so one job must not level up (was "sube a nivel 3"). The real level-up check runs on the F dungeon below.
        StringAssert.DoesNotContain("sube a nivel", Result("Ana"));
        Assert.AreEqual(1, ana.Data.Level, "one F job must not level up from level 1");
        if (Result("Ana").Contains("Exito"))
            Assert.Greater(ana.Data.Experience, 0, "a successful job still grants experience");
        yield return Until(() => ana.Current == State.Idle, GateWalkSeconds, "Ana back in the hall");
        // Since 2026-11-29 a viewer's adventurer may walk to the shop counter on its own, to sell what it brought or to buy.
        yield return Wait(15, () => Assert.That(ana.Current, Is.EqualTo(State.Idle).Or.EqualTo(State.AskingPlot), "Ana left again on her own"));

        // !grupo: the three go to the counter and into a party; the Boss approves every request; each hears how it went.
        // A viewer turned away (another party waiting for the Boss, or a disbanded one) asks again once back in the hall.
        // Three fresh adventurers win about half of their dungeons and each trip takes some 300 s: time for five or six tries.
        PutBossAt(AtCounter);
        var members = new[] { "Ana", "Bruno", "Ceci" };
        var lastSent = members.ToDictionary(m => m, m => Time.time);
        foreach (var name in members) chat.Send(name, "!grupo");
        bool Resolved(string name) => RepliesTo(name).Any(r => Regex.IsMatch(r, "«(Limpiar mazmorra|Mazmorra nocturna|Misión de ascenso)[^»]*»: (Exito|Fracaso|Derrota)"));
        string FirstDungeonWin(string name) => RepliesTo(name).FirstOrDefault(r => Regex.IsMatch(r, "«(Limpiar mazmorra|Mazmorra nocturna|Misión de ascenso)[^»]*»: Exito"));
        yield return Until(() => members.All(Resolved) && members.Any(m => FirstDungeonWin(m) != null), 1800, "the viewers' parties to be approved and resolved with at least one dungeon win", approve: true, everyFrame: () =>
        {
            // The Crown's dungeons for the day may all be taken by now: keep one of their rank posted, as the board used to.
            if (!guild.Board.Exists(m => m.IsDungeon && !m.IsAscension && m.Rank == Rank.F))
                guild.Board.Add(guild.Dungeon(Rank.F, 1, "Limpiar mazmorra de rango F"));
            bool needWin = !members.Any(m => FirstDungeonWin(m) != null);
            foreach (var name in members)
                if ((!Resolved(name) || needWin) && Viewer(name.ToLowerInvariant()).Current == State.Idle && Time.time - lastSent[name] > Cooldown)
                {
                    chat.Send(name, "!grupo");
                    lastSent[name] = Time.time;
                }
        });
        foreach (var name in members)
        {
            Assert.IsTrue(RepliesTo(name).Any(r => r.Contains("se une al grupo para")), $"{name} never joined a party");
            Assert.IsTrue(RepliesTo(name).Any(r => r.Contains("el Jefe aprobó el grupo")), $"{name} never heard of the approval");
            // Expectation changed on purpose: winning one Rank F dungeon (565 exp) from level 1 (with 0..141 leftover job exp)
            // reaches level 2 (565 to level 2, 608 to level 3), keeping a real level-up check in chat.
            if (FirstDungeonWin(name) is string win)
                StringAssert.Contains("sube a nivel 2", win);
        }
        Debug.Log("[QA] chat: " + string.Join(" | ", chat.Replies));

        // Saved and rebooted: the viewers' adventurers come back idle, unchanged and bound to their user ids.
        Time.timeScale = 0;
        yield return null;
        var before = guild.Adventurers.Where(a => a.ViewerId != null).Select(Describe).OrderBy(s => s).ToList();
        Assert.AreEqual(4, before.Count);
        Game.Save();
        yield return BootScene();
        Time.timeScale = TimeScale;
        guild = Game.Guild;
        CollectionAssert.AreEqual(before, guild.Adventurers.Where(a => a.ViewerId != null).Select(Describe).OrderBy(s => s).ToList());
        Assert.GreaterOrEqual(guild.Capacity, 10); // start population is 10 now
        Assert.AreEqual(guild.Capacity, Npcs().Length);
        var viewers = Npcs().Where(n => n.IsViewer).ToList();
        Assert.AreEqual(4, viewers.Count);
        Assert.IsTrue(viewers.All(n => n.Current == State.Idle && n.Mission == null), "loaded viewers start idle");
        yield return Wait(10, () => {
            // It may buy, eat or chat on the square by itself; a contract, only when its viewer says so.
            foreach (var n in viewers)
                Assert.IsTrue(n.Mission == null && n.Current is not (State.ToBoard or State.Waiting or State.ToDoor or State.OnMission), $"{n.Data.Name} took a contract on its own: {n.Current}");
        });
        chat.Send("Bruno", "!invocar");
        yield return Wait(0.5f);
        StringAssert.StartsWith("@Bruno ya tienes a Bruno: Hechicero", LastReplyTo("Bruno"));
        Assert.AreEqual(4, guild.Adventurers.Count(a => a.ViewerId != null));

        // Remaining viewers take the last places of the guild's NPCs (queued while those are busy); the next is told to wait for tables.
        // More names than the start places: the population grows one every few game hours while the test waits.
        var extras = new Queue<string>(new[] { "Eva", "Fede", "Gus", "Hugo", "Ivan", "Javi", "Kike", "Lola", "Mia", "Nico", "Olga", "Pepe", "Quim", "Rosa", "Teo", "Uma" });
        int sentExtras = 0;
        // No more than the summon queue holds: with the NPCs out for hours (task 64) it fills, and a summon past it is turned away.
        int ExtrasIn() => guild.Adventurers.Count(a => a.ViewerId != null) - 4;
        void FillRemainingSpots()
        {
            while (4 + sentExtras < guild.Capacity && sentExtras - ExtrasIn() < GuildBootstrap.MaxPendingSummons && extras.Count > 0)
            {
                chat.Send(extras.Dequeue(), "!invocar");
                sentExtras++;
            }
        }
        FillRemainingSpots();
        yield return Until(() => guild.Adventurers.TrueForAll(a => a.ViewerId != null), 900, "remaining viewers to replace the guild's NPCs (they wait for NPCs walking back from the gate)", approve: true, everyFrame: FillRemainingSpots);
        chat.Send("Iris", "!invocar tirador");
        yield return Wait(0.5f);
        StringAssert.Contains("el Jefe necesita construir más mesas", LastReplyTo("Iris"));
        Assert.AreEqual(guild.Capacity, guild.Adventurers.Count); // start population is 10 now
        Debug.Log("[QA] chat after reboot: " + string.Join(" | ", chat.Replies.Skip(chat.Replies.Count - 10)));

        // The F2 panel's line format: "user: text", or the test user without one.
        int sent = chat.Lines.Count;
        chat.SendLine("pepe: !grupo");
        chat.SendLine("!mision");
        CollectionAssert.AreEqual(new[] { "pepe: !grupo", $"{SimulatedChat.DefaultUser}: !mision" }, chat.Lines.Skip(sent).Take(2));
        Time.timeScale = 1;
    }

    // R on a party smaller than four: it goes back to recruiting exactly one more (the leader leaves the counter for the square)
    // and comes back with that one to ask for the same dungeon, instead of asking again alone half a minute later.
    [UnityTest, Timeout(300000)]
    public IEnumerator WaitingForOneMoreSendsThePartyToRecruitAndBackWithOneMore()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        Time.timeScale = TimeScale;
        chat.Send("Ana", "!invocar guerrero");
        chat.Send("Bruno", "!invocar tirador");
        yield return Wait(0.5f);
        var ana = Viewer("ana");
        var bruno = Viewer("bruno");
        Assert.IsNotNull(ana, "Ana was not summoned");
        Assert.IsNotNull(bruno, "Bruno was not summoned");

        // Ana keeps asking for a party for a rank F dungeon; solo jobs, ascensions and parties of four are turned down (Q keeps the dungeon on the board).
        PutBossAt(AtCounter);
        float end = Time.time + 400, askedAt = float.MinValue;
        bool held = false;
        // Solo non-viewer dungeon NPCs may now resist R on purpose (2026-11-23), so wait for a viewer or multi-member party here.
        bool IsUnresistingWaitParty() => Game.PartyClosed && Game.PartyMission is { IsDungeon: true, IsAscension: false }
            && Game.PartySize < Mission.MaxParty && (Game.PartySize > 1 || (Game.PartyLeader != null && Game.PartyLeader.IsViewer));
        while (!(IsUnresistingWaitParty() && !held))
        {
            Assert.Less(Time.time, end, "no party smaller than four asked at the counter");
            if (!guild.Board.Exists(m => m.IsDungeon && !m.IsAscension && !m.Night && m.Rank == Rank.F)) guild.Board.Add(guild.Dungeon(Rank.F, 1, "Limpiar mazmorra de rango F"));
            if (ana.Current == State.Idle && Time.time - askedAt > Cooldown) { chat.Send("Ana", "!grupo"); askedAt = Time.time; }
            yield return null;
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed && !IsUnresistingWaitParty()) { KeyDown(Key.Q); held = true; }
        }
        int size = Game.PartySize;
        var mission = Game.PartyMission;
        var leader = Game.PartyLeader;

        yield return Press(Key.E);
        Assert.IsTrue(Game.PartyNoteShown, "E at the counter opens the party's request");
        // R needs no other party forming (their fields are shared); several requests can wait now, so give it time to clear.
        yield return Until(() => Game.CanWaitForOneMoreNow, 120, "R available: no other party forming");
        yield return Press(Key.R);
        Assert.IsFalse(Game.TryGetClosedRequest(leader, out _, out _), "R reopens the party");
        Assert.IsFalse(Game.PartyNoteShown && Game.PartyLeader == leader);

        // Early in the day nobody is free to be recruited, so the one more is a viewer who asks for a party at the counter
        // while the leader is out looking, and joins the forming party.
        bool leaderOnSquare = false;
        askedAt = float.MinValue;
        yield return Until(() => Game.TryGetClosedRequest(leader, out _, out _) || !Game.TryGetPartySlot(leader, out _, out _), 200, "the party back at the counter",
            everyFrame: () =>
            {
                leaderOnSquare |= leader && leader.AtPartySquare;
                if (bruno.Current == State.Idle && Time.time - askedAt > Cooldown) { chat.Send("Bruno", "!grupo"); askedAt = Time.time; }
            });
        Assert.IsTrue(leaderOnSquare, "the leader went out to the square instead of waiting at the counter");
        Assert.IsTrue(Game.TryGetClosedRequest(leader, out int newSize, out var newMission), "the party closed again");
        Assert.AreEqual((size + 1, mission), (newSize, newMission), "back with one more, for the same dungeon");
        Time.timeScale = 1;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator SoloJobWaitsAtCounterForBossNoteApprovalBeforeDeparting()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);
        Time.timeScale = TimeScale;
        chat.Send("Ana", "!invocar guerrero");
        yield return Wait(0.5f);
        var ana = Viewer("ana");
        Assert.IsNotNull(ana, "Ana was not summoned");

        PutBossAt(AtCounter);
        float end = Time.time + 400, askedAt = float.MinValue;
        bool held = false;
        bool IsAnasRequest() => Game.PartyClosed && Game.TryGetPartySlot(ana, out _, out _);
        while (!(IsAnasRequest() && !held))
        {
            Assert.Less(Time.time, end, "Ana's solo job request never closed at the counter");
            if (ana.Current == State.Idle && Time.time - askedAt > Cooldown) { chat.Send("Ana", "!mision"); askedAt = Time.time; }
            yield return null;
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed && !IsAnasRequest()) { KeyDown(Key.Q); held = true; }
        }
        Assert.IsTrue(Game.PartyClosed);
        Assert.AreEqual(1, Game.PartySize);
        Assert.IsNotNull(Game.PartyMission);
        Assert.IsFalse(Game.PartyMission.IsDungeon);

        yield return Wait(3f);
        Assert.AreNotEqual(State.ToDoor, ana.Current, "Ana departed before approval");
        Assert.AreNotEqual(State.OnMission, ana.Current, "Ana is on mission before approval");

        yield return Press(Key.E);
        Assert.IsTrue(Game.PartyNoteShown, "first E at the counter opens the solo job note");
        yield return Press(Key.E);
        // Not PartyNoteShown: another adventurer's request may be claimed right after Ana's is approved.
        Assert.IsFalse(IsAnasRequest(), "second E approves Ana's request and closes her note");

        yield return Until(() => ana.Current is State.ToDoor or State.OnMission, 10f, "Ana to depart after approval");
        Assert.IsTrue(Log.Any(l => l.Contains("sale a") && l.Contains("Ana")), "missing departure log line for Ana");
        Time.timeScale = 1;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator OnlyLeaderWaitsAtCounterWhileThreeMemberPartyGoesOnWithItsDay()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        Time.timeScale = TimeScale;
        chat.Send("Ana", "!invocar guerrero");
        chat.Send("Bruno", "!invocar hechicero");
        chat.Send("Ceci", "!invocar tirador");
        yield return Wait(0.5f);
        var partyViewers = new[] { Viewer("ana"), Viewer("bruno"), Viewer("ceci") };
        Assert.IsTrue(partyViewers.All(v => v != null), "expected all three viewers summoned");
        // Keep the guild's own NPCs above rank F so only the three viewers take the rank F dungeon.
        foreach (var a in guild.Adventurers)
            if (a.ViewerId == null) a.Rank = Rank.C;

        PutBossAt(AtCounter);
        float end = Time.time + 400f;
        var askedAt = partyViewers.ToDictionary(v => v, _ => float.MinValue);
        bool held = false;
        // Rank C guild NPCs now form parties of 2..4 for rank C jobs too, so wait specifically for the three viewers' party.
        bool IsViewersThreeParty() => Game.PartyClosed && Game.PartySize == 3 && partyViewers.Contains(Game.PartyLeader);
        while (!(IsViewersThreeParty() && !held))
        {
            Assert.Less(Time.time, end, "no 3-member party closed at the counter");
            if (!guild.Board.Exists(m => m.IsDungeon && !m.IsAscension && !m.Night && m.Rank == Rank.F))
                guild.Board.Add(guild.Dungeon(Rank.F, 1, "Limpiar mazmorra de rango F"));
            foreach (var v in partyViewers)
            {
                if (v.Current == State.Idle && Time.time - askedAt[v] > Cooldown)
                {
                    chat.Send(v.Data.Name, "!grupo");
                    askedAt[v] = Time.time;
                }
            }
            yield return null;
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed && !IsViewersThreeParty()) { KeyDown(Key.Q); held = true; }
        }

        // Guild NPCs may now have their own parties queued (rank C jobs), so look only at the three viewers.
        var leader = partyViewers.Single(n => Game.TryGetPartySlot(n, out int i, out _) && i == 0);
        var members = partyViewers.Where(n => Game.TryGetPartySlot(n, out int i, out _) && i > 0).ToArray();
        Assert.AreEqual(2, members.Length);
        Assert.IsTrue(leader.AtCounterSpot, "the leader should stand at the counter spot");
        Assert.IsFalse(leader.AtPartySquare, "the leader should not stay in the square");
        Assert.AreEqual(1, Npcs().Count(n => n.AtCounterSpot), "only the leader should occupy a counter spot");
        // Since 2026-12-07 only the leader waits: the members go on with their day until the group is approved.
        foreach (var member in members)
        {
            Assert.IsFalse(member.AtPartySquare, $"{member.name} should not stand idle in the square");
            Assert.IsFalse(member.AtCounterSpot, $"{member.name} should not walk to the counter spot");
        }

        yield return Press(Key.E);
        Assert.IsTrue(Game.PartyNoteShown);
        yield return Press(Key.E);
        // Approved: they gather on the square (up to a minute) and then leave together.
        yield return Until(() => partyViewers.All(v => v.Current == State.ToDoor), 70f, "all three members to gather and start walking to the gate");
        yield return Until(() => partyViewers.All(v => v.Current == State.OnMission), GateWalkSeconds, "all three members to reach the gate and start the mission");
        Time.timeScale = 1;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator TierZeroReceptionistTakesAboutThirtySecondsToApproveWhenBossIsAway()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);
        guild.Policy = ReceptionPolicy.Trusting;
        guild.Copper += Guild.ReceptionistPrice(0) * 2;
        Time.timeScale = TimeScale;
        chat.Send("Ana", "!invocar guerrero");
        yield return Wait(0.5f);
        var ana = Viewer("ana");
        Assert.IsNotNull(ana, "Ana was not summoned");

        PutBossAt(AtCounter);
        float end = Time.time + 400f, askedAt = float.MinValue;
        bool held = false;
        bool IsAnasRequest() => Game.PartyClosed && Game.TryGetPartySlot(ana, out _, out _);
        while (!(IsAnasRequest() && !held))
        {
            Assert.Less(Time.time, end, "Ana's solo job request never closed at the counter");
            if (ana.Current == State.Idle && Time.time - askedAt > Cooldown) { chat.Send("Ana", "!mision"); askedAt = Time.time; }
            yield return null;
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed && !IsAnasRequest()) { KeyDown(Key.Q); held = true; }
        }

        // Move the Boss far from the counter and hire a tier-0 receptionist: approval must take ~30 s, not instantly.
        PutBossAt(GuildHall.EntranceOutside + new Vector3(0f, 1.1f, -10f));
        int approvalsBefore = Log.Count(l => l.StartsWith("Recepcionista (confiada): aprueba"));
        Assert.IsTrue(guild.HireReceptionist(0, new System.Random(1)));

        yield return Wait(10f);
        Assert.IsTrue(Game.TryGetClosedRequest(ana, out _, out _), "tier-0 receptionist must not approve instantly");
        Assert.AreEqual(approvalsBefore, Log.Count(l => l.StartsWith("Recepcionista (confiada): aprueba")), "request must still be processing after 10 s");
        Assert.AreNotEqual(State.ToDoor, ana.Current);
        Assert.AreNotEqual(State.OnMission, ana.Current);

        // Dismissing mid-processing returns the request to Queued with a reset timer (never orphaned).
        Assert.IsTrue(guild.DismissReceptionist(0));
        yield return null;
        yield return null;
        Assert.IsTrue(IsAnasRequest(), "dismissing mid-processing must return the request to Queued");

        Assert.IsTrue(guild.HireReceptionist(0, new System.Random(2)));
        float startedAt = Time.time;

        float expected = (float)Guild.ProcessSeconds(0);
        yield return Wait(expected * 0.7f);
        Assert.IsTrue(Game.TryGetClosedRequest(ana, out _, out _), "reset processing timer must still be running after 70% of 30 s");
        Assert.AreEqual(approvalsBefore, Log.Count(l => l.StartsWith("Recepcionista (confiada): aprueba")));

        yield return Until(() => Log.Count(l => l.StartsWith("Recepcionista (confiada): aprueba")) > approvalsBefore,
            expected, "tier-0 receptionist to approve Ana's request");
        float elapsed = Time.time - startedAt;
        Assert.GreaterOrEqual(elapsed, expected - 2f, $"approved too early ({elapsed:0.0} s)");
        Assert.LessOrEqual(elapsed, expected + 5f, $"approved too late ({elapsed:0.0} s)");
        Assert.IsTrue(ana.Current is State.ToDoor or State.OnMission, "Ana should depart once approved");
        Time.timeScale = 1;
    }

    void GiveTwoWindows()
    {
        var guild = Game.Guild;
        guild.Rank = Rank.E;
        guild.Copper += guild.CounterUpgradeCost;
        guild.Stock[Guild.WoodId] = CounterRules.Of(2).Wood;
        Assert.IsTrue(Game.UpgradeCounter(), "the counter grows to two windows");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator TwoTierZeroReceptionistsApproveTwoClosedRequestsInAboutThirtySeconds()
    {
        GiveTwoWindows();
        yield return null;
        int cap = GuildHall.WindowCapacity;
        Assert.GreaterOrEqual(cap, 2, "hall counter must fit at least two receptionist windows");
        for (int i = 0; i < cap; i++)
        {
            var spot = GuildHall.WindowSpot(i);
            Assert.IsTrue(Game.IsWindowSpotClear(spot), $"window spot {i}/{cap} at {spot} is not clear");
            if (i > 0)
                Assert.GreaterOrEqual(Vector3.Distance(GuildHall.WindowSpot(i - 1), spot), 1.0f - 0.001f);
        }

        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);
        guild.Rank = Rank.E; // unlocks 2 receptionist windows
        guild.Policy = ReceptionPolicy.Trusting;
        guild.Copper += Guild.ReceptionistPrice(0) * 4;
        Time.timeScale = TimeScale;

        chat.Send("Ana", "!invocar guerrero");
        chat.Send("Bruno", "!invocar tirador");
        yield return Wait(0.5f);
        var ana = Viewer("ana");
        var bruno = Viewer("bruno");
        Assert.IsNotNull(ana, "Ana was not summoned");
        Assert.IsNotNull(bruno, "Bruno was not summoned");

        PutBossAt(AtCounter);
        bool held = false;
        float readyEnd = Time.time + 30f;
        while (!(GuildHall.IsInReception(ana.transform.position) && GuildHall.IsInReception(bruno.transform.position)))
        {
            Assert.Less(Time.time, readyEnd, "viewers did not enter Reception");
            yield return null;
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed) { KeyDown(Key.Q); held = true; }
        }
        if (held) { KeysUp(); held = false; yield return null; }

        bool InCounter(AdventurerNpc npc) => Game.TryGetPartySlot(npc, out _, out _) && npc.Current == State.Waiting;
        bool IsViewerRequest() => Game.PartyClosed && (Game.TryGetPartySlot(ana, out _, out _) || Game.TryGetPartySlot(bruno, out _, out _));
        float end = Time.time + 400f, anaAskedAt = float.MinValue, brunoAskedAt = float.MinValue;
        while (!(InCounter(ana) && InCounter(bruno) && Game.PartySize + Game.CounterQueueCount == 2 && !held))
        {
            Assert.Less(Time.time, end, "Ana and Bruno's requests never closed together at the counter");
            if (ana.Current == State.Idle && Time.time - anaAskedAt > Cooldown) { chat.Send("Ana", "!mision"); anaAskedAt = Time.time; }
            if (bruno.Current == State.Idle && Time.time - brunoAskedAt > Cooldown) { chat.Send("Bruno", "!mision"); brunoAskedAt = Time.time; }
            yield return null;
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed && (!IsViewerRequest() || (InCounter(ana) && InCounter(bruno) && Game.PartySize + Game.CounterQueueCount > 2)))
            {
                KeyDown(Key.Q);
                held = true;
            }
        }

        // Move the Boss far from the counter and hire two tier-0 receptionists: both requests approve in ~30 s, not 60 s.
        PutBossAt(GuildHall.EntranceOutside + new Vector3(0f, 1.1f, -10f));
        int approvalsBefore = Log.Count(l => l.StartsWith("Recepcionista (confiada): aprueba"));
        Assert.IsTrue(guild.HireReceptionist(0, new System.Random(10)));
        Assert.IsTrue(guild.HireReceptionist(0, new System.Random(20)));
        float startedAt = Time.time;
        yield return null;

        var rec1 = GameObject.Find("Recepcionista")?.GetComponent<AdventurerFigure>();
        var rec2 = GameObject.Find("Recepcionista 2")?.GetComponent<AdventurerFigure>();
        Assert.IsNotNull(rec1, "first receptionist figure missing");
        Assert.IsTrue(rec1.Visible, "first receptionist should be visible");
        Assert.IsNotNull(rec2, "second receptionist figure missing");
        Assert.IsTrue(rec2.Visible, "second receptionist should be visible");
        Assert.GreaterOrEqual(Vector3.Distance(rec1.transform.position, rec2.transform.position), 1.0f - 0.001f);

        float expected = (float)Guild.ProcessSeconds(0);
        yield return Wait(expected * 0.7f);
        Assert.IsTrue(InCounter(ana) && InCounter(bruno), "both requests must still be processing after 70% of 30 s");
        Assert.AreEqual(approvalsBefore, Log.Count(l => l.StartsWith("Recepcionista (confiada): aprueba")));

        yield return Until(() => ana.Current is State.ToDoor or State.OnMission && bruno.Current is State.ToDoor or State.OnMission,
            expected, "two tier-0 receptionists to approve both requests in parallel");
        float elapsed = Time.time - startedAt;
        Assert.GreaterOrEqual(elapsed, expected - 2f, $"approved too early ({elapsed:0.0} s)");
        Assert.LessOrEqual(elapsed, expected + 10f, $"approved too late — expected ~30 s in parallel, not 60 s ({elapsed:0.0} s)");
        Assert.GreaterOrEqual(Log.Count(l => l.StartsWith("Recepcionista (confiada): aprueba")) - approvalsBefore, 2);
        Time.timeScale = 1;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator BossInCounterModeAndOneTierZeroReceptionistResolveTwoRequestsInAboutThirtySeconds()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);
        guild.Policy = ReceptionPolicy.Trusting;
        guild.Copper += Guild.ReceptionistPrice(0) * 2;
        Time.timeScale = TimeScale;

        chat.Send("Ana", "!invocar guerrero");
        chat.Send("Bruno", "!invocar tirador");
        yield return Wait(0.5f);
        var ana = Viewer("ana");
        var bruno = Viewer("bruno");
        Assert.IsNotNull(ana, "Ana was not summoned");
        Assert.IsNotNull(bruno, "Bruno was not summoned");

        PutBossAt(AtCounter);
        bool held = false;
        float readyEnd = Time.time + 30f;
        while (!(GuildHall.IsInReception(ana.transform.position) && GuildHall.IsInReception(bruno.transform.position)))
        {
            Assert.Less(Time.time, readyEnd, "viewers did not enter Reception");
            yield return null;
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed) { KeyDown(Key.Q); held = true; }
        }
        if (held) { KeysUp(); held = false; yield return null; }

        bool InCounter(AdventurerNpc npc) => Game.TryGetPartySlot(npc, out _, out _) && npc.Current == State.Waiting;
        bool IsViewerRequest() => Game.PartyClosed && (Game.TryGetPartySlot(ana, out _, out _) || Game.TryGetPartySlot(bruno, out _, out _));
        float end = Time.time + 400f, anaAskedAt = float.MinValue, brunoAskedAt = float.MinValue;
        while (!(InCounter(ana) && InCounter(bruno) && Game.PartySize + Game.CounterQueueCount == 2 && !held))
        {
            Assert.Less(Time.time, end, "Ana and Bruno's requests never closed together at the counter");
            if (ana.Current == State.Idle && Time.time - anaAskedAt > Cooldown) { chat.Send("Ana", "!mision"); anaAskedAt = Time.time; }
            if (bruno.Current == State.Idle && Time.time - brunoAskedAt > Cooldown) { chat.Send("Bruno", "!mision"); brunoAskedAt = Time.time; }
            yield return null;
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed && (!IsViewerRequest() || (InCounter(ana) && InCounter(bruno) && Game.PartySize + Game.CounterQueueCount > 2)))
            {
                KeyDown(Key.Q);
                held = true;
            }
        }

        // Enter counter mode so the Boss claims one request while one tier-0 receptionist takes the other in parallel.
        Time.timeScale = 1f;
        yield return Press(Key.E);
        Assert.IsTrue(Game.InCounterMode, "E at the counter front should enter counter mode");
        Assert.IsTrue(Game.PartyNoteShown, "Boss in counter mode should claim a queued request");
        var bossLeader = Game.PartyLeader;
        Assert.IsTrue(bossLeader == ana || bossLeader == bruno, "Boss should claim one of the two viewer requests");
        var recLeader = bossLeader == ana ? bruno : ana;

        int bossApprovalsBefore = Log.Count(l => l.StartsWith("Aprobado:"));
        int recApprovalsBefore = Log.Count(l => l.StartsWith("Recepcionista (confiada): aprueba"));
        Assert.IsTrue(guild.HireReceptionist(0, new System.Random(30)));
        float startedAt = Time.time;
        yield return null;

        // Boss approves his claimed request immediately while the receptionist processes the other (~30 s).
        yield return Press(Key.E);
        Assert.Greater(Log.Count(l => l.StartsWith("Aprobado:")), bossApprovalsBefore, "Boss should approve his claimed request at once");
        Assert.IsTrue(bossLeader.Current is State.ToDoor or State.OnMission, "Boss's approved adventurer should depart at once");
        Assert.IsTrue(Game.InCounterMode, "Boss should remain in counter mode");
        Assert.AreNotEqual(recLeader, Game.PartyLeader, "a Processing request belongs to the receptionist and must not be claimed by the Boss");
        Assert.IsTrue(Game.TryGetClosedRequest(recLeader, out _, out _), "second request should still be Processing with the receptionist");
        Assert.AreEqual(recApprovalsBefore, Log.Count(l => l.StartsWith("Recepcionista (confiada): aprueba")));

        Time.timeScale = TimeScale;
        float expected = (float)Guild.ProcessSeconds(0);
        yield return Wait(expected * 0.6f);
        Assert.IsTrue(Game.TryGetClosedRequest(recLeader, out _, out _), "receptionist request must still be Processing at 60% of 30 s");
        Assert.AreEqual(State.Waiting, recLeader.Current);

        yield return Until(() => recLeader.Current is State.ToDoor or State.OnMission,
            expected, "tier-0 receptionist to finish the second request while the Boss stays in counter mode");
        float elapsed = Time.time - startedAt;
        Assert.GreaterOrEqual(elapsed, expected - 2f, $"resolved too early ({elapsed:0.0} s)");
        Assert.LessOrEqual(elapsed, expected + 10f, $"resolved too late — expected ~30 s total in parallel, not 60 s ({elapsed:0.0} s)");
        Assert.Greater(Log.Count(l => l.StartsWith("Recepcionista (confiada): aprueba")), recApprovalsBefore);
        Time.timeScale = 1;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ViewerBalloonShowsOverAdventurerWithCooldownAndTruncation()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        Time.timeScale = TimeScale;

        chat.Send("Ana", "!invocar guerrero");
        chat.Send("Bruno", "!invocar tirador");
        yield return Wait(0.5f);
        var ana = Viewer("ana");
        var bruno = Viewer("bruno");
        Assert.IsNotNull(ana, "Ana was not summoned");
        Assert.IsNotNull(bruno, "Bruno was not summoned");

        yield return Wait(Cooldown); // past the generic 3 s command cooldown that the summons started
        int anaRepliesBefore = RepliesTo("Ana").Count;
        chat.Send("Ana", "!globo hola a todos");
        yield return null;
        Assert.AreEqual("hola a todos", Game.BubbleTextOf(ana));
        Assert.AreEqual(anaRepliesBefore, RepliesTo("Ana").Count, "successful balloon should not reply in chat");
        Assert.IsTrue(Log.Any(l => l.Contains("Ana") && l.Contains("hola a todos")), "balloon should appear in log");

        yield return Wait(Cooldown);
        chat.Send("Ana", "!globo otro mensaje");
        yield return null;
        Assert.AreEqual("hola a todos", Game.BubbleTextOf(ana), "balloon within cooldown must not replace the active one");
        StringAssert.Contains("espera", LastReplyTo("Ana"));

        chat.Send("Bruno", "!globo " + new string('a', 95));
        yield return null;
        Assert.AreEqual(new string('a', BalloonText.MaxLength), Game.BubbleTextOf(bruno));

        chat.Send("Dani", "!globo hola");
        yield return null;
        StringAssert.Contains("!unirse", LastReplyTo("Dani")); // the command shown to viewers since 2026-12-03 (!invocar still works)

        Time.timeScale = 1;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ViewerRequestCommandShowsMessageBubbleWhenBossAttendsAtCounter()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);
        Time.timeScale = TimeScale;

        chat.Send("Ana", "!invocar guerrero");
        yield return Wait(0.5f);
        var ana = Viewer("ana");
        Assert.IsNotNull(ana, "Ana was not summoned");

        yield return Wait(Cooldown);
        chat.Send("Ana", "!pedido hola jefe");

        PutBossAt(AtCounter);
        float end = Time.time + 400f, askedAt = Time.time;
        bool held = false;
        bool IsAnasParty() => Game.PartyClosed && Game.PartyLeader == ana;
        while (!(IsAnasParty() && !held))
        {
            Assert.Less(Time.time, end, "Ana's !pedido party never closed at the counter");
            if (!guild.Board.Exists(m => m.IsDungeon && !m.IsAscension && !m.Night && m.Rank == Rank.F))
                guild.Board.Add(guild.Dungeon(Rank.F, 1, "Limpiar mazmorra de rango F"));
            if (ana.Current == State.Idle && Time.time - askedAt > Cooldown)
            {
                chat.Send("Ana", "!pedido hola jefe");
                askedAt = Time.time;
            }
            yield return null;
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed && Game.PartyLeader != ana) { KeyDown(Key.Q); held = true; }
        }

        Assert.IsTrue(Log.Any(l => l.Contains("Ana pide una mazmorra: «hola jefe»")), "missing !pedido log entry");

        Time.timeScale = 1f;
        yield return Press(Key.E);
        Assert.IsTrue(Game.InCounterMode, "E at the counter should enter counter mode");
        Assert.IsTrue(Game.PartyNoteShown, "Boss in counter mode should see Ana's request");
        Assert.AreEqual(ana, Game.PartyLeader);
        Assert.LessOrEqual(Mathf.Abs(ana.transform.position.x - GuildHall.BossCounterSpotX), 0.4f, "attended party leader should wait in front of the Boss spot");
        Assert.AreEqual("hola jefe", Game.BubbleTextOf(ana));
        Assert.IsNull(ana.PendingRequestMessage, "PendingRequestMessage must be cleared after showing");
        Time.timeScale = 1;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ViewerRequestWithBlockedWordStillGoesToCounterAndWarnsViewer()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        Time.timeScale = TimeScale;

        chat.Send("Ana", "!invocar guerrero");
        yield return Wait(0.5f);
        var ana = Viewer("ana");
        Assert.IsNotNull(ana, "Ana was not summoned");

        yield return Wait(Cooldown);
        Time.timeScale = 1f;
        chat.Send("Ana", "!pedido qué mierda pasa");
        yield return null;

        Assert.AreEqual(State.ToBoard, ana.Current, "blocked message must not stop the NPC from heading to the board");
        Assert.AreEqual(AdventurerNpc.Order.Party, ana.Pending);
        Assert.IsNull(ana.PendingRequestMessage, "blocked message must not be stored");
        StringAssert.Contains("va al tablón a hacer su pedido", LastReplyTo("Ana"));
        StringAssert.Contains("no se pudo mostrar", LastReplyTo("Ana"));
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator RankCJobFormsPartyNeverReachesResolveAloneAndResolvesCleanly()
    {
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);
        guild.Board.Clear();
        var jobC = guild.Job(Rank.C, "Encargo de rango C");
        guild.Board.Add(jobC);
        foreach (var a in guild.Adventurers)
        {
            a.Rank = Rank.C;
            a.Level = Adventurer.MinLevel(Rank.C);
        }

        PutBossAt(AtCounter);
        Time.timeScale = TimeScale;
        yield return Until(() => Game.PartyClosed && Game.PartyMission == jobC, 180f, "rank C job party to close at the counter");

        int partySize = Game.PartySize;
        var leader = Game.PartyLeader;
        Assert.GreaterOrEqual(partySize, jobC.MinParty, "a rank C job must never close with a single member");
        Assert.IsTrue(Game.CanApproveNow, "a rank C job with at least 2 members must be approvable");
        if (partySize < Mission.MaxParty)
            Assert.IsTrue(Game.CanWaitForOneMoreNow, "Esperar a uno más (R) must work for non-dungeon jobs below 4");

        Time.timeScale = 1f;
        yield return Press(Key.E);
        Assert.IsTrue(Game.PartyNoteShown);
        yield return Press(Key.E);

        Time.timeScale = TimeScale;
        yield return Until(() => leader.Current is State.ToDoor or State.OnMission, GuildBootstrap.PartyGatherMaxSeconds + 10f, "approved rank C job party to depart"); // the group gathers on the square first
        Assert.IsNotNull(leader.Party, "approved rank C job must travel as a party so ReturnParty calls Guild.Resolve");
        Assert.GreaterOrEqual(leader.Party.Count, jobC.MinParty);

        Game.ReturnFromMission(leader);
        Assert.IsTrue(Log.Any(l => l.StartsWith($"Grupo de {partySize} · Encargo de rango C · ")),
            "rank C job party must resolve through ReturnParty without throwing");
        Time.timeScale = 1f;
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator MandatoryPartyRankCJobGivesUpInsteadOfGoingAnywayWhenNobodyCanJoin()
    {
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);
        guild.Board.Clear();
        var jobC = guild.Job(Rank.C, "Encargo de rango C");
        guild.Board.Add(jobC);

        var npcs = Npcs();
        var lone = npcs[0];
        lone.Data.Rank = Rank.C;
        lone.Data.Level = Adventurer.MinLevel(Rank.C);
        lone.Data.Hunger = Guild.GoAnywayHunger - 10; // would trigger GoesAnyway on an optional-party mission
        lone.Data.Copper = 0;
        lone.Data.Wheat = NeedsTuning.WheatPerBread; // if it is a cook: with neither wheat nor money it would go to the farms instead
        guild.DayTime = Guild.TimeAt(Guild.BedHour(lone.Data) + 11); // awake for hours
        for (int i = 1; i < npcs.Length; i++)
        {
            npcs[i].Data.Rank = Rank.F;
            npcs[i].Data.Level = Adventurer.MinLevel(Rank.F);
        }

        Game.RequestMission(lone);
        Assert.AreSame(jobC, Game.PartyMission, "rank C job must enter the party-forming path");
        Assert.IsTrue(Game.TryGetPartySlot(lone, out _, out _), "rank C leader must be in the forming party");
        Assert.IsFalse(Game.TryGetClosedRequest(lone, out _, out _), "rank C job with 1 member must not go straight to a closed solo request");

        Time.timeScale = TimeScale;
        yield return Until(() => !Game.TryGetPartySlot(lone, out _, out _), 120f, "lone rank C recruiter to give up when nobody can join");
        Assert.IsTrue(Log.Any(l => l.Contains("nadie se sumó para el encargo")), "expected disband log when nobody joined the rank C job");
        Assert.IsFalse(Game.TryGetClosedRequest(lone, out _, out _), "lone rank C job must not close at the counter");
        Assert.AreNotEqual(State.ToDoor, lone.Current, "lone rank C NPC must not depart solo");
        Assert.AreNotEqual(State.OnMission, lone.Current, "lone rank C NPC must not be on mission solo");
        Assert.AreNotEqual(State.ToHome, lone.Current, "mandatory-party give-up must rest to pick something else, not go to bed");
        Time.timeScale = 1f;
    }

    static string Describe(Adventurer a) => $"{a.ViewerId}|{a.Name}|{a.Class}|{a.Rank}|{a.Level}|{a.Experience}|{a.Copper}|{a.MainHand?.BlueprintSeed}|{a.OffHand?.BlueprintSeed}";
}
