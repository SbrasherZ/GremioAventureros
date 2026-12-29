using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

// What the hall tells of its own: the card with good news, the welcome to whoever comes back, the Gazette and the Crown's
// inspector. The first test runs anywhere; the second leaves a picture of each one in Logs/screenshots/novedades, to look at.
public class HallNewsTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "novedades"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    object Call(string method, params object[] with) => typeof(GuildBootstrap).GetMethod(method, Any).Invoke(Game, with);
    T Get<T>(string property) => (T)typeof(GuildBootstrap).GetProperty(property, Any).GetValue(Game);
    MilestoneQueue Cards => (MilestoneQueue)typeof(GuildBootstrap).GetField("milestones", Any).GetValue(Game);

    static MissionReport Back(MissionResult result, params Adventurer[] party) => new MissionReport
    {
        Mission = new Mission("Limpiar la cantera", Rank.F, false, 100), Party = party, Outcome = new Outcome { Result = result },
    };

    // Three idle ones by the counter: the first has just come back, the second is a friend.
    IEnumerator Gather(List<AdventurerNpc> cast)
    {
        List<AdventurerNpc> Idle() => Npcs().Where(n => n && !n.IsViewer && !n.PlayerAvatar && n.Current == AdventurerNpc.State.Idle).ToList();
        Time.timeScale = 10f;
        float until = Time.realtimeSinceStartup + 120f;
        while (Idle().Count < 3 && Time.realtimeSinceStartup < until) yield return null;
        Time.timeScale = 1f;
        cast.AddRange(Idle().Take(3));
        Assert.AreEqual(3, cast.Count, "expected three idle adventurers in the hall");
        PutBossAt(InFrontOfCounter);
        Boss.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        for (int i = 0; i < 3; i++)
        {
            cast[i].transform.position = new Vector3(InFrontOfCounter.x + (i - 1) * 1.6f, cast[i].transform.position.y, InFrontOfCounter.z - 4.5f);
            cast[i].HoldFor(60f);
        }
        Game.Guild.SetAffinity(cast[0].Data, cast[1].Data, Guild.FriendAffinity + 10);
        yield return null;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ThePaperTheInspectorAndTheWelcome()
    {
        var cast = new List<AdventurerNpc>();
        yield return Gather(cast);

        Call("ExpectHome", Back(MissionResult.Success, cast[0].Data));
        bool greeted = false, answered = false;
        for (float until = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < until && !(greeted && answered);)
        {
            greeted |= Game.BubbleTextOf(cast[1]) != null;
            answered |= Game.BubbleTextOf(cast[0]) != null;
            yield return null;
        }
        Assert.IsTrue(greeted, "a friend says something to whoever comes back");
        Assert.IsTrue(answered, "and gets an answer");

        var paper = Get<GazettePanel>("Paper");
        yield return null; // it starts to look at this guild
        yield return Press(Key.P);
        Assert.AreEqual(GuildBootstrap.Panel.None, Game.OpenedPanel, "no paper yet: the key does nothing");
        paper.Hear(Back(MissionResult.Success, cast[0].Data, cast[1].Data));
        Assert.IsTrue(paper.Print(1));
        yield return Press(Key.P);
        Assert.AreEqual(GuildBootstrap.Panel.Gazette, Game.OpenedPanel);
        yield return Press(Key.P);
        Assert.AreEqual(GuildBootstrap.Panel.None, Game.OpenedPanel, "the same key closes it");

        yield return Press(Key.F11);
        Assert.AreEqual(GuildBootstrap.Panel.World, Game.OpenedPanel);
        Assert.IsTrue(Game.OpenPanel(GuildBootstrap.Panel.Inspection));
        yield return null;
        Assert.AreEqual(GuildBootstrap.Panel.Inspection, Game.OpenedPanel);
        yield return Press(Key.Escape);
        Assert.AreEqual(GuildBootstrap.Panel.None, Game.OpenedPanel);
    }

    // The hall's scene is made anew after an outing: the paper goes on, and tells who went.
    [UnityTest, Timeout(300000)]
    public IEnumerator TheOutingLedInPersonIsInThePaper()
    {
        yield return null;
        var mission = Game.Guild.Board.First(m => m.IsDungeon && !m.IsAscension && Game.Guild.Available(m));
        var party = Npcs().Where(n => OutingRules.CanJoin(n.Data, mission, Game.Guild)).Take(2).Select(n => n.Data).ToArray();
        Assert.AreEqual(2, party.Length);
        party[0].Name = party[0].Alias = "Prueba Uno"; // names the generator cannot repeat
        party[1].Name = party[1].Alias = "Prueba Dos";
        var paper = Get<GazettePanel>("Paper");
        paper.Hear(Back(MissionResult.Success, party[0]));
        Assert.IsTrue(paper.Print(1));
        yield return null;
        Game.Save();
        ArenaBootstrap.ReturningBoss = Game.Guild;
        Outing.PendingReturn = new OutingReturn(new Outing(mission, party, 123), won: true, abandoned: false, fallen: new Adventurer[0], elapsedSeconds: 30.0);
        try
        {
            yield return BootScene();
            paper = Get<GazettePanel>("Paper");
            Assert.IsTrue(paper.HasIssue, "yesterday's paper can still be read");
            Assert.IsTrue(paper.Print(2));
            var issue = ((Gazette)typeof(GazettePanel).GetField("gazette", Any).GetValue(paper)).Last;
            Assert.AreEqual(2, issue.Number);
            Assert.GreaterOrEqual(issue.Done, 1, "the outing");
        }
        finally
        {
            Outing.PendingReturn = null;
            ArenaBootstrap.ReturningBoss = null;
        }
    }

    [UnityTest]
    public IEnumerator AFinishedHouseThatIsBoughtHasItsCard()
    {
        yield return null;
        Cards.Clear();
        var owner = Game.Guild.Adventurers.First(a => a != null && Game.Guild.HomeOf(a) == null);
        Call("CardForFinishedHome", new Home { Owner = owner, Stage = HomeStage.House });
        Call("CardForFinishedHome", new Home { Owner = owner, Stage = HomeStage.Frame });
        Assert.AreEqual(1, Cards.Waiting + (Cards.Shown == null ? 0 : 1), "one card: the frame of a house is not a house");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureThem()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
        var cast = new List<AdventurerNpc>();
        yield return Gather(cast);
        var (a, b) = (cast[0].Data, cast[1].Data);
        var paper = Get<GazettePanel>("Paper");
        yield return null;
        var found = Back(MissionResult.Success, a, b);
        found.Found.Add((a, "Arco del Alba", Rarity.Rare, "Rara"));
        paper.Hear(found);
        paper.Hear(Back(MissionResult.Success, b, a));
        paper.Hear(Back(MissionResult.Failure, cast[2].Data));
        Assert.IsTrue(paper.Print(1));

        foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            Call("ExpectHome", Back(MissionResult.Success, a));
            yield return new WaitForSecondsRealtime(2.6f);
            yield return Shot($"{h}_bienvenida");
            foreach (var m in new[]
            {
                new Milestone(MilestoneKind.RankUp, new[] { a, b }, rank: Rank.E), new Milestone(MilestoneKind.Find, new[] { a }, thing: "Arco del Alba", rarity: Rarity.Rare),
                new Milestone(MilestoneKind.Couple, new[] { a, b }), new Milestone(MilestoneKind.Skill, new[] { b }, 5),
            })
            {
                Cards.Clear();
                Cards.Add(m);
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Shot($"{h}_tarjeta_{m.Kind}");
            }
            Cards.Clear();
            foreach (var (panel, name) in new[] { (GuildBootstrap.Panel.Gazette, "gaceta"), (GuildBootstrap.Panel.World, "mundo_hoy"), (GuildBootstrap.Panel.Inspection, "inspector"), (GuildBootstrap.Panel.Help, "ayuda") })
            {
                Assert.IsTrue(Game.OpenPanel(panel), name);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Shot($"{h}_{name}");
                yield return Press(Key.Escape);
            }
        }
    }

    IEnumerator Shot(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Object.Destroy(tex);
    }
}
