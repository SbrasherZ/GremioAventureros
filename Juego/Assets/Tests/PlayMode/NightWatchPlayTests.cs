using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using State = AdventurerNpc.State;

// With the whole guild in bed, the night dungeon gets three of them up, and they take it before dawn.
public class NightWatchPlayTests : GuildSceneFixture
{
    [UnityTest, Timeout(300000)]
    public IEnumerator SleepersAreCalledUpAndCloseTheNightDungeon()
    {
        var names = Enumerable.Range(0, 400).Select(i => "Vecino " + i).Where(n => Guild.BedHour(new Adventurer(n)) is 19 or 20).Take(8);
        Saves.Json = SaveFormat.Write(new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = 5000, Day = 1, DayTime = Guild.TimeAt(20.5),
            Adventurers = names.Select((n, i) => new AdventurerData { Name = n, Class = (AdventurerClass)i, Level = 12, Hunger = NeedsTuning.Full, Thirst = NeedsTuning.Full }).ToList(),
        });
        yield return BootScene();
        var g = Game.Guild;
        g.Policy = ReceptionPolicy.Trusting;
        g.HireReceptionist(0, new System.Random(1));
        PutBossAt(GuildHall.EntranceOutside + new Vector3(0, 1.1f, -10f)); // the receptionist decides
        g.Board.Clear();
        var dungeon = g.Dungeon(Rank.F, 1, "Mazmorra nocturna de rango F", night: true);
        dungeon.PostedDay = g.Day;
        g.Board.Add(dungeon);

        foreach (var n in Npcs()) n.SendToBed();
        Time.timeScale = 20;
        float end = Time.time + 300;
        while (Npcs().Any(n => n.Current != State.Home) && Time.time < end)
        {
            g.DayTime = Guild.TimeAt(20.5);
            yield return null;
        }
        Assert.IsTrue(Npcs().All(n => n.Current == State.Home), "everyone in bed before nightfall");
        Assert.IsEmpty(Game.CalledUp, "nobody is called before the dungeon opens");

        g.DayTime = Guild.TimeAt(21.05);
        float called = Time.time + 10;
        while (Game.CalledUp.Count == 0 && Time.time < called) yield return null;
        Assert.AreEqual(Guild.NightWatchParty, Game.CalledUp.Count);
        Assert.IsTrue(Log.Any(l => l.Contains("antes del amanecer")), "the hall is told");
        Assert.AreEqual(3, Log.Count(l => l.Contains(" se levanta: ")));

        while (!Npcs().Any(n => n.Current == State.OnMission && n.Mission == dungeon) && g.IsNight) yield return null;
        Debug.Log($"[QA] night dungeon taken at {g.Hour:0.0}h: " + string.Join(" | ", Log.Skip(System.Math.Max(0, Log.Count - 12))));
        Assert.IsTrue(Npcs().Any(n => n.Current == State.OnMission && n.Mission == dungeon), "nobody went before dawn");
        float back = Time.time + 6;
        while (Time.time < back) yield return null;
        Assert.IsEmpty(Game.CalledUp, "once taken, whoever is left may sleep again");
        Time.timeScale = 1;
    }
}
