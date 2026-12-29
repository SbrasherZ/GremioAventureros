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
        // Build a Table (same moves as the build test), step to the south-east and place a decorative barrel, then let the guild play.
        PutBossAt(new Vector3(3.0f, 1.1f, -3.0f));
        yield return Look(new Vector2(0, -450));
        yield return Press(Key.B);
        yield return Click();
        PutBossAt(new Vector3(3.8f, 1.1f, -3.1f));
        // To the right (+x): on the left the guild mailbox (2026-12-06) stands at x 2.4-2.8 and blocks the barrel.
        yield return Look(new Vector2(900, 0));
        // The wheel only steps inside the current tab (build menu tabs, 2026-12-02): X opens "Adentro" on the Chair, two notches reach the Barrel.
        yield return Press(Key.X);
        for (int i = 0; i < 2; i++) yield return Scroll(-120);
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
        // A receptionist on shift handles purchases and sales after the reboot, so nobody goes to the counter to ask the Boss.
        guild.Copper += Guild.ReceptionistPrice(0);
        Assert.IsTrue(guild.HireReceptionist(0, new System.Random(1)));
        var awayBefore = Npcs().Where(n => n.Mission != null)
            .ToDictionary(n => n.Data.Name, n => (mission: n.Mission.Name, wait: n.RemainingMissionSeconds));
        // Approved and still on the square: the paper is theirs, so a load finds them on their way.
        var gatheringBefore = Game.GatheringGroups.SelectMany(g => g.members.Select(n => (n.Data.Name, mission: g.mission.Name))).ToDictionary(x => x.Name, x => x.mission);
        int expectedBoard = guild.Board.Count + guild.Reserved.Count - Game.GatheringGroups.Count();
        // Paced arrivals (2026-12-03): past the first 10, one every Guild.HoursPerSummon, so the Table's 2 places may still be empty.
        int peopleBefore = guild.Adventurers.Count;
        Assert.GreaterOrEqual(peopleBefore, Guild.StartPopulation);
        string before = Snapshot(guild);
        Game.Save();
        var placements = Placements(Saves.Json);
        Assert.AreEqual(3, SaveFormat.Read(Saves.Json).Placements.Count);
        Debug.Log($"[QA] saved {Saves.Json.Length} chars, {awayBefore.Count} adventurers away on missions");

        yield return BootScene();
        Time.timeScale = 1;

        Assert.AreEqual(before, Snapshot(Game.Guild));
        Assert.AreEqual(expectedBoard, Game.Guild.Board.Count, "missions in flight must stay off the board; reserved papers return on load");
        var npcs = Npcs();
        Assert.AreEqual(peopleBefore, npcs.Length, "duplicate or missing adventurers");
        Assert.AreEqual(peopleBefore, npcs.Select(n => n.Data.Name).Distinct().Count());
        // Away adventurers start OnMission (hidden, !InTown) with their remaining wait; others start idle (or ToHome at bedtime).
        foreach (var n in npcs)
        {
            if (awayBefore.TryGetValue(n.Data.Name, out var expected))
            {
                Assert.AreEqual(State.OnMission, n.Current, $"{n.name} should resume OnMission");
                Assert.IsFalse(n.Visible, $"{n.name} should start hidden while OnMission");
                Assert.IsFalse(n.InTown, $"{n.name} should start !InTown while OnMission");
                Assert.AreEqual(expected.mission, n.Mission?.Name, $"{n.name} kept wrong mission");
                Assert.AreEqual(expected.wait, n.RemainingMissionSeconds, 2f, $"{n.name} kept wrong remaining wait");
            }
            else if (gatheringBefore.TryGetValue(n.Data.Name, out string theirs))
            {
                Assert.AreEqual(State.OnMission, n.Current, $"{n.name} should be on the way with its group");
                Assert.AreEqual(theirs, n.Mission?.Name, $"{n.name} lost its approved contract");
            }
            else
            {
                Assert.IsTrue((n.Current == State.Idle || n.Current == State.ToHome && Game.SleepTime(n)) && n.Mission == null,
                    $"everyone else starts idle in the hall: {n.name} {n.Current}");
            }
        }
        var tables = UnityEngine.Object.FindObjectsByType<Transform>().Where(t => t.name == DisplayText.Of(Building.Table)
            && !(t.parent && t.parent.name == t.name)).ToList(); // the imported model's own mesh carries the piece's name too
        Assert.AreEqual(1, tables.Count, "the Table piece did not come back once");
        Assert.AreEqual(tablePosition, tables[0].position);
        Game.Save();
        Assert.AreEqual(placements, Placements(Saves.Json), "pieces, seeds and the hall's seed did not come back the same");

        // N is no shortcut any more (author, 2026-12-08): a new game starts only from the menus.
        yield return Press(Key.N);
        yield return Press(Key.N);
        Assert.AreEqual(1, Game.Guild.BuiltCount(Building.Table), "N twice must not start over");
        typeof(GuildBootstrap).GetMethod("NewGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Invoke(Game, new object[] { false, KingdomId.None, null, false, false, null, false, false });
        yield return null;
        Assert.AreEqual(0, Game.Guild.BuiltCount(Building.Table));
        Assert.AreEqual(500, Game.Guild.Copper);
        Assert.IsEmpty(Game.Guild.Storage);
        Assert.AreEqual(10, Npcs().Length); // start population is 10 now
        Assert.IsNull(GameObject.Find(DisplayText.Of(Building.Table)), "the Table piece is still there");
        Assert.AreEqual(10, SaveFormat.Read(Saves.Json).Adventurers.Count, "the new game was not saved"); // start population is 10 now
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

    [UnityTest, Timeout(60000)]
    public IEnumerator OldSaveWithOutOfBoundsTableMovesItInsideAndKeepsCapacityAndRefundsInvalidDecorations()
    {
        var save = new SaveData
        {
            Version = SaveFormat.Version,
            Copper = 500,
            HallSeed = 7,
            Built = new[] { 1, 0, 0, 0, 0 },
            // Happy veterans: at 0 they fill the 12-line log with complaints and push the refund line out.
            Adventurers = Enumerable.Range(0, 10).Select(i => new AdventurerData { Name = $"Vet {i}", Class = (AdventurerClass)(i % 8), Level = 1, Happiness = Guild.StartHappiness }).ToList(),
            Placements = new System.Collections.Generic.List<PlacementData>
            {
                new PlacementData { Type = Building.Table, X = 0f, Y = 0f, Z = -8f, Yaw = 0f, Seed = 77 },
                new PlacementData { Piece = FurnitureType.Barrel.ToString(), X = 0f, Y = 0f, Z = -8f, Yaw = 0f, Seed = 88 },
            },
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();

        Assert.AreEqual(1, Game.Guild.BuiltCount(Building.Table));
        Assert.AreEqual(12, Game.Guild.Capacity); // start population is 10 now: 10 + 2 per table
        var table = GameObject.Find(DisplayText.Of(Building.Table));
        Assert.IsNotNull(table, "the out-of-bounds table must be moved inside the new rooms");
        Assert.IsTrue(GuildHall.Inside(Furniture.Footprint(table)), "moved table must fit inside a room");
        Assert.AreEqual(515, Game.Guild.Copper, "out-of-bounds decoration cost (15) must be refunded");
        Assert.IsTrue(Game.Guild.Log.Entries(LogTab.Adventures).Any(e => e.Text.Contains("1 pieza") && e.Text.Contains("reembols")), "refund missing from the activity log"); // the 12 lines on screen may already show the new day
        Game.Save();
        Assert.AreEqual(2, SaveFormat.Read(Saves.Json).Placements.Count, "permanent shop counter and moved table remain saved");
    }
}
