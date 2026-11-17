using System;
using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using State = AdventurerNpc.State;

public class SaveLoadTests : GuildSceneFixture
{
    [UnityTest, Timeout(300000)]
    public IEnumerator SavedGuildComesBackAfterRebootingAndNewGameStartsOver()
    {
        // Build a Table (same moves as the build test), turn left and place a decorative barrel, then let the guild play.
        PutBossAt(new Vector3(-4, 1.1f, -6));
        yield return Look(new Vector2(0, -450));
        yield return Press(Key.B);
        yield return Click();
        yield return Look(new Vector2(-900, 0));
        for (int i = 0; i < 6; i++) yield return Scroll(-120);
        yield return Click();
        yield return Press(Key.B);
        Assert.AreEqual(1, Game.Guild.BuiltCount(Building.Table), "the click did not build a Table");
        Assert.AreEqual(500 - Guild.Cost(Building.Table) - 15, Game.Guild.Copper, "the barrel was not placed");
        var tablePosition = GameObject.Find(DisplayText.Of(Building.Table)).transform.position;

        Time.timeScale = 20;
        yield return new WaitForSeconds(90);
        Time.timeScale = 0; // frozen: nothing moves between saving and the reboot
        yield return null;

        var guild = Game.Guild;
        var appraised = WeaponGenerator.Generate(WeaponFamily.Sword, 99, 5, Rarity.Rare); // a known appraised sword, in case no loot reached storage
        appraised.AppraisedValue = 1234;
        guild.Storage.Add(appraised);
        int inFlight = Npcs().Where(n => n.Mission != null).Select(n => n.Mission).Distinct().Count();
        int expectedBoard = guild.Board.Count + inFlight;
        string before = Snapshot(guild);
        Game.Save();
        var placements = Placements(Saves.Json);
        Assert.AreEqual(2, SaveFormat.Read(Saves.Json).Placements.Count);
        Debug.Log($"[QA] saved {Saves.Json.Length} chars, {inFlight} missions in flight go back to the board");

        yield return BootScene();
        Time.timeScale = 1;

        Assert.AreEqual(before, Snapshot(Game.Guild));
        Assert.AreEqual(expectedBoard, Game.Guild.Board.Count, "missions in flight should be back on the board");
        var npcs = Npcs();
        Assert.AreEqual(10, npcs.Length, "duplicate or missing adventurers");
        Assert.AreEqual(10, npcs.Select(n => n.Data.Name).Distinct().Count());
        // Idle in the hall; one whose sleep hours they are heads straight home (the guild never closes, so someone always may).
        Assert.IsTrue(npcs.All(n => (n.Current == State.Idle || n.Current == State.ToHome && Game.SleepTime(n)) && n.Mission == null),
            "everyone starts idle in the hall: " + string.Join(", ", npcs.Select(n => $"{n.name} {n.Current}")));
        var tables = UnityEngine.Object.FindObjectsByType<Transform>().Where(t => t.name == DisplayText.Of(Building.Table)).ToList();
        Assert.AreEqual(1, tables.Count, "the Table piece did not come back once");
        Assert.AreEqual(tablePosition, tables[0].position);
        Game.Save();
        Assert.AreEqual(placements, Placements(Saves.Json), "pieces, seeds and the hall's seed did not come back the same");

        // N then another key cancels; N twice starts over.
        yield return Press(Key.N);
        yield return Press(Key.X);
        yield return Press(Key.N);
        Assert.AreEqual(1, Game.Guild.BuiltCount(Building.Table), "a single N must not start over");
        yield return Press(Key.N);
        Assert.AreEqual(0, Game.Guild.BuiltCount(Building.Table));
        Assert.AreEqual(500, Game.Guild.Copper);
        Assert.IsEmpty(Game.Guild.Storage);
        Assert.AreEqual(8, Npcs().Length);
        Assert.IsNull(GameObject.Find(DisplayText.Of(Building.Table)), "the Table piece is still there");
        Assert.AreEqual(8, SaveFormat.Read(Saves.Json).Adventurers.Count, "the new game was not saved");
    }

    static string Placements(string json)
    {
        var data = SaveFormat.Read(json);
        return $"hall {data.HallSeed}: " + string.Join(", ", data.Placements.Select(p => $"{p.Type}/{p.Piece} #{p.Seed} ({p.X}, {p.Y}, {p.Z}) {p.Yaw}"));
    }

    static string Snapshot(Guild g) => string.Join("\n",
        new[] { $"{g.Copper} {g.Debt} {g.ResourceValue} {g.Rank} {g.Reputation} {g.Deeds.Count} " + string.Join(",", Enum.GetValues(typeof(Building)).Cast<Building>().Select(g.BuiltCount)) }
            .Concat(g.Adventurers.Select(a => $"{a.Name} {a.Class} {a.Rank} {a.Level} {a.Experience} {a.AscensionCooldown} {a.Copper} {a.Gear} {Describe(a.MainHand)} {Describe(a.OffHand)} "
                + string.Join("+", a.Traits ?? Enumerable.Empty<string>()) + " " + string.Join(",", g.Adventurers.Select(b => g.Affinity(a, b)))))
            .Concat(g.Storage.Select(Describe)));

    static string Describe(Weapon s) => s == null ? "-" : $"{s.Family} {s.BlueprintSeed}/{s.ValueSeed} {s.Rarity} {s.Damage} {s.EstimatedValue} {s.AppraisedValue}";
}
