using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using State = AdventurerNpc.State;

// PlayMode integration tests for chat moderation (!quitar, !renombrar, !globos) and viewer return/death on-screen notices.
public class ModerationAndNoticesTests : GuildSceneFixture
{
    const float TimeScale = 20f;
    const float Cooldown = 3.5f;
    const int MaxDeathAttempts = 120;

    SimulatedChat chat;

    static AdventurerNpc Viewer(string userId) => Npcs().FirstOrDefault(n => n.Data.ViewerId == userId);
    List<string> RepliesTo(string name) => chat.Replies.Where(r => r.StartsWith($"@{name} ", StringComparison.Ordinal)).ToList();
    string LastReplyTo(string name) => RepliesTo(name).LastOrDefault() ?? "";

    IEnumerator Until(Func<bool> done, float timeout, string what, Action everyFrame = null)
    {
        float end = Time.time + timeout;
        while (!done())
        {
            Assert.Less(Time.time, end, $"timed out waiting for {what}");
            yield return null;
            everyFrame?.Invoke();
        }
    }

    IEnumerator Wait(float seconds)
    {
        float end = Time.time + seconds;
        yield return Until(() => Time.time >= end, seconds + 1f, "time to pass");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ModeratorRemovesViewerOnMissionAndAtCounterAndBlocksReSummon()
    {
        chat = new SimulatedChat();
        chat.Moderators.Add("mod1");
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        while (guild.Receptionists.Count > 0) guild.DismissReceptionist(0);
        Time.timeScale = TimeScale;

        chat.Send("Ana", "!invocar guerrero");
        chat.Send("Bruno", "!invocar tirador");
        chat.Send("Ceci", "!invocar hechicero");
        yield return Wait(0.5f);
        var ana = Viewer("ana");
        var bruno = Viewer("bruno");
        var ceci = Viewer("ceci");
        Assert.IsNotNull(ana, "Ana was not summoned");
        Assert.IsNotNull(bruno, "Bruno was not summoned");
        Assert.IsNotNull(ceci, "Ceci was not summoned");

        // Bruno goes to the counter queue first: the away party below is only a few seconds from coming back.
        PutBossAt(AtCounter);
        float askedAt = float.MinValue;
        bool held = false;
        yield return Until(() => Game.TryGetClosedRequest(bruno, out _, out _) && !held, 300f, "Bruno waiting at the counter", () =>
        {
            if (bruno.Current == State.Idle && Time.time - askedAt > Cooldown)
            {
                chat.Send("Bruno", "!mision");
                askedAt = Time.time;
            }
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed && !Game.TryGetClosedRequest(bruno, out _, out _)) { KeyDown(Key.Q); held = true; }
        });

        // Ana + Ceci leave on an away dungeon party.
        var partyDungeon = guild.Dungeon(Rank.F, 1.0, "Mazmorra de Ana y Ceci");
        guild.Board.Add(partyDungeon);
        Assert.IsTrue(guild.Authorize(ana.Data, partyDungeon));
        var awayParty = new List<AdventurerNpc> { ana, ceci };
        ana.ResumeAway(partyDungeon, 8f, awayParty);
        ceci.ResumeAway(partyDungeon, 8f, awayParty);
        Assert.AreEqual(State.OnMission, ana.Current);
        Assert.AreEqual(State.OnMission, ceci.Current);

        // Non-moderator command must be ignored silently.
        chat.Send("Troll", "!quitar @Ana");
        yield return null;
        Assert.IsTrue(guild.Adventurers.Contains(ana.Data), "non-moderator must not remove a viewer");
        Assert.IsEmpty(RepliesTo("Troll"));

        // Guild NPCs cannot be targeted by moderation.
        var guildNpc = guild.Adventurers.First(a => !Guild.IsChatViewer(a));
        chat.Send("Mod1", $"!quitar @{guildNpc.Name}");
        yield return null;
        Assert.IsTrue(guild.Adventurers.Contains(guildNpc), "guild NPC must never be targeted by !quitar");
        StringAssert.Contains("no encuentro a ese aventurero", LastReplyTo("Mod1"));

        // Moderator removes both viewers cleanly (one away on a mission, one waiting at the counter) without cooldown.
        int logBefore = Log.Count;
        chat.Send("Mod1", "!quitar @Ana");
        chat.Send("Mod1", "!quitar @Bruno");
        yield return null;
        yield return null;

        Assert.IsNull(Viewer("ana"), "Ana NPC should be removed");
        Assert.IsNull(Viewer("bruno"), "Bruno NPC should be removed");
        Assert.IsFalse(guild.Adventurers.Any(a => a.ViewerId is "ana" or "bruno"), "removed viewers must leave guild.Adventurers");
        Assert.AreEqual(1, awayParty.Count, "removed member must be stripped from the shared away party");
        Assert.AreSame(ceci, awayParty[0]);
        var removalLines = Log.Skip(logBefore).Where(l => l.Contains("El Jefe quitó a un aventurero del chat")).ToList();
        Assert.AreEqual(2, removalLines.Count, "expected generic removal log lines without viewer names");
        foreach (string line in removalLines)
        {
            StringAssert.DoesNotContain("Ana", line);
            StringAssert.DoesNotContain("Bruno", line);
        }

        // Remaining party member (Ceci) must still resolve the away dungeon cleanly with no exception.
        int ceciRepliesBefore = RepliesTo("Ceci").Count;
        yield return Until(() => RepliesTo("Ceci").Count > ceciRepliesBefore, 15f, "remaining party member Ceci to resolve mission");
        StringAssert.Contains("Mazmorra de Ana y Ceci", LastReplyTo("Ceci"));

        // Removed viewer cannot !invocar again until restart.
        yield return Wait(Cooldown);
        chat.Send("Ana", "!invocar caballero");
        yield return null;
        Assert.IsNull(Viewer("ana"), "removed viewer must not be summoned again");
        StringAssert.Contains("el Jefe te quitó del gremio", LastReplyTo("Ana"));

        Time.timeScale = 1f;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ModeratorRenameUpdatesLogAndKeepsRepliesOnChatName()
    {
        chat = new SimulatedChat();
        chat.Moderators.Add("mod1");
        GuildBootstrap.ChatSource = chat;
        Time.timeScale = TimeScale;

        chat.Send("Ana", "!invocar guerrero");
        yield return Wait(Cooldown);
        chat.Send("Ana", "!globo saludo inicial");
        yield return null;

        var ana = Viewer("ana");
        Assert.IsNotNull(ana, "Ana was not summoned");
        Assert.IsTrue(Game.LogLinesForTest.Any(l => ActivityLog.ContainsWholeWord(l, "Ana")), "expected Ana in short log before rename");

        chat.Send("Mod1", "!renombrar @Ana Lucía");
        yield return null;

        Assert.AreEqual("Lucía", ana.Data.Name);
        Assert.AreEqual("Ana", ana.Data.ChatName);
        Assert.AreEqual("Lucía", ana.gameObject.name);
        Assert.IsFalse(Game.LogLinesForTest.Any(l => ActivityLog.ContainsWholeWord(l, "Ana")), "old name must be replaced in short log");
        Assert.IsTrue(Game.LogLinesForTest.Any(l => ActivityLog.ContainsWholeWord(l, "Lucía")), "new name must appear in short log");

        // Replies through TellViewer must still address the original chat name (@Ana).
        int anaRepliesBefore = RepliesTo("Ana").Count;
        var job = Game.Guild.Job(Rank.F, "Encargo renombrado");
        Game.Guild.Board.Add(job);
        Assert.IsTrue(Game.Guild.Authorize(ana.Data, job));
        ana.ResumeAway(job, 0.05f);
        yield return Until(() => RepliesTo("Ana").Count > anaRepliesBefore, 10f, "reply addressed to original chat name");
        StringAssert.Contains("Encargo renombrado", LastReplyTo("Ana"));
        Assert.IsEmpty(RepliesTo("Lucía"), "replies must use ChatName rather than renamed Name");

        // Can still be targeted by original ChatName after rename.
        chat.Send("Mod1", "!renombrar @Ana Sofía");
        yield return null;
        Assert.AreEqual("Sofía", ana.Data.Name);
        Assert.AreEqual("Ana", ana.Data.ChatName);

        Time.timeScale = 1f;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ModeratorBalloonsOffClearsAndBlocksViewerBalloons()
    {
        bool prevBalloons = GameSettings.ViewerBalloons;
        try
        {
            GameSettings.ViewerBalloons = true;
            chat = new SimulatedChat();
            chat.Moderators.Add("mod1");
            GuildBootstrap.ChatSource = chat;
            Time.timeScale = TimeScale;

            chat.Send("Ana", "!invocar guerrero");
            yield return Wait(Cooldown);
            var ana = Viewer("ana");
            Assert.IsNotNull(ana, "Ana was not summoned");

            chat.Send("Ana", "!globo hola gremio");
            yield return null;
            Assert.AreEqual("hola gremio", Game.BubbleTextOf(ana));

            chat.Send("Mod1", "!globos off");
            yield return null;
            Assert.IsFalse(GameSettings.ViewerBalloons);
            Assert.IsNull(Game.BubbleTextOf(ana), "turning balloons off must remove visible viewer balloons");

            yield return Wait(Cooldown);
            chat.Send("Ana", "!globo no debe salir");
            yield return null;
            Assert.IsNull(Game.BubbleTextOf(ana));
            StringAssert.Contains("los globos están apagados", LastReplyTo("Ana"));

            chat.Send("Mod1", "!globos encender");
            yield return null;
            Assert.IsTrue(GameSettings.ViewerBalloons);
        }
        finally
        {
            GameSettings.ViewerBalloons = prevBalloons;
            Time.timeScale = 1f;
        }
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ViewerMissionReturnShowsNotice()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        Time.timeScale = TimeScale;

        chat.Send("Ana", "!invocar guerrero");
        yield return Wait(0.5f);
        var ana = Viewer("ana");
        Assert.IsNotNull(ana, "Ana was not summoned");

        var job = guild.Job(Rank.F, "Cosecha urgente");
        guild.Board.Add(job);
        Assert.IsTrue(guild.Authorize(ana.Data, job));
        ana.ResumeAway(job, 0.05f);

        yield return Until(() => !string.IsNullOrEmpty(Game.CurrentViewerNotice), 10f, "viewer return notice");
        StringAssert.Contains("Ana volvió:", Game.CurrentViewerNotice);
        StringAssert.Contains("«Cosecha urgente»", Game.CurrentViewerNotice);
        Time.timeScale = 1f;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ViewerDeathShowsNotice()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        guild.Hardcore = true;
        Time.timeScale = TimeScale;

        chat.Send("Bruno", "!invocar guerrero");
        yield return Wait(0.5f);
        var bruno = Viewer("bruno");
        Assert.IsNotNull(bruno, "Bruno was not summoned");
        var brunoData = bruno.Data;

        // Repeat a high-danger Rank E dungeon in hardcore mode until Bruno falls and dies.
        for (int attempt = 0; attempt < MaxDeathAttempts && guild.Adventurers.Contains(brunoData); attempt++)
        {
            brunoData.Blessed = false;
            brunoData.Antidotes = 0;
            brunoData.Potions = 0;
            var dungeon = guild.Dungeon(Rank.E, Mission.MaxDifficulty, "Cripta mortal");
            guild.Board.Add(dungeon);
            Assert.IsTrue(guild.Authorize(brunoData, dungeon));
            bruno.ResumeAway(dungeon, 0.05f);
            yield return Until(() => !guild.Adventurers.Contains(brunoData) || (bruno && bruno.Mission == null), 10f, "dungeon attempt to resolve");
        }

        Assert.IsFalse(guild.Adventurers.Contains(brunoData), "Bruno should have died in hardcore mode");
        // If an earlier non-fatal attempt showed a return notice, wait for the death notice to become active.
        float waitEnd = Time.unscaledTime + GuildBootstrap.NoticeSeconds + 2f;
        while (Time.unscaledTime < waitEnd && (Game.CurrentViewerNotice == null || !Game.CurrentViewerNotice.Contains("murió")))
            yield return null;

        Assert.IsNotNull(Game.CurrentViewerNotice, "death notice must be displayed");
        StringAssert.Contains("Bruno murió en «Cripta mortal»", Game.CurrentViewerNotice);
        Time.timeScale = 1f;
    }
}
