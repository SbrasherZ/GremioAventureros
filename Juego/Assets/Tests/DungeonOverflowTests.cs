using System;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The invasion comes by itself, mid-game, from dungeons left uncleared; it is met once and its outcome stays.
    [TestFixture]
    public class DungeonOverflowTests
    {
        static Mission Dungeon(int day, Rank rank = Rank.E) => new Mission("Cueva", rank, true, 500) { PostedDay = day };

        // Lives through the days leaving dungeonsPerDay on the board and clearing clearedPerDay; the day the horde comes, or 0.
        static int FirstInvasion(int dungeonsPerDay, int clearedPerDay, Rank rank, int days)
        {
            var g = new Guild { Day = 1 };
            for (; g.Day <= days; g.Day++)
            {
                g.Board.RemoveAll(m => m.PostedDay <= g.Day - Guild.ContractDays);
                for (int i = 0; i < dungeonsPerDay; i++) g.Board.Add(Dungeon(g.Day, rank));
                DungeonOverflowRules.AdvanceDawn(g);
                if (g.OverflowActive) return g.Day;
                for (int i = 0; i < clearedPerDay; i++)
                {
                    var m = g.Board.Find(x => x.PostedDay == g.Day);
                    g.Board.Remove(m);
                    DungeonOverflowRules.DungeonCleared(g, m);
                }
            }
            return 0;
        }

        [Test]
        public void NeglectBringsTheHordeAndClearingKeepsItAway()
        {
            int neglected = FirstInvasion(5, 0, Rank.E, 60);
            Assert.GreaterOrEqual(neglected, DungeonOverflowTuning.FirstInvasionDay);
            Assert.LessOrEqual(neglected, 15);
            int halfDone = FirstInvasion(5, 2, Rank.E, 60);
            Assert.IsTrue(halfDone == 0 || halfDone > neglected, $"clearing some must delay it: {halfDone}");
            Assert.AreEqual(0, FirstInvasion(5, 3, Rank.E, 60), "clearing most of them keeps the land clean");
        }

        [Test]
        public void NeverAtTheStartAndEvenBeginnerDungeonsAddTheirBit()
        {
            Assert.GreaterOrEqual(FirstInvasion(30, 0, Rank.S, 60), DungeonOverflowTuning.FirstInvasionDay);
            // Since 2026-12-27 rank F counts too: a few left each day take weeks, and clearing half of them is enough.
            Assert.Greater(FirstInvasion(3, 0, Rank.F, 60), 30);
            Assert.AreEqual(0, FirstInvasion(4, 2, Rank.F, 60));
            for (var r = Rank.F; r < Rank.S; r++) Assert.Less(DungeonOverflowTuning.Pressure(r), DungeonOverflowTuning.Pressure(r + 1));
        }

        [Test]
        public void PendingInvasionSurvivesASaveAndSacksTheTownIfUnanswered()
        {
            var g = new Guild { Day = 20, Copper = 1000, Reputation = 50, OverflowPressure = 95, SecretInvasionPool = 6 };
            g.Board.Add(Dungeon(19, Rank.C));
            DungeonOverflowRules.AdvanceDawn(g);
            Assert.IsTrue(g.OverflowActive);
            g = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.IsTrue(g.OverflowActive);

            g.Day++;
            DungeonOverflowRules.AdvanceDawn(g);
            Assert.IsFalse(g.OverflowActive);
            Assert.AreEqual((0, 0), (g.OverflowPressure, g.SecretInvasionPool));
            Assert.AreEqual(1000 - DungeonOverflowTuning.BreachRepairCost, g.Copper);
            Assert.AreEqual(50 + DungeonOverflowTuning.BreachReputationPenalty, g.Reputation);
        }

        [Test]
        public void AHundredClicksResolveOneInvasion()
        {
            var g = new Guild { Day = 1, Copper = 500 };
            for (int i = 0; i < 4; i++) g.Adventurers.Add(new Adventurer($"H{i}"));
            var rng = new Random(3);
            for (int i = 0; i < 100; i++) Assert.IsNull(GuildInvasionRules.ResolveDefense(g, 0, 0, rng), "no horde, nothing to win");
            Assert.AreEqual((500, 0), (g.Copper, g.Reputation));

            foreach (var a in g.Adventurers) a.Level = 30;
            g.OverflowActive = true;
            int resolved = 0;
            for (int i = 0; i < 100; i++) if (GuildInvasionRules.ResolveDefense(g, 0, 0, rng) != null) resolved++;
            Assert.AreEqual(1, resolved);
            Assert.IsFalse(g.OverflowActive);
            Assert.AreEqual(Rank.E, g.Rank, "50 reputation crosses the first threshold at once");
        }

        [Test]
        public void ACrowdOfBeginnersIsNoWall()
        {
            var g = new Guild { Day = 12 };
            for (int i = 0; i < 40; i++) g.Adventurers.Add(new Adventurer($"H{i}"));
            Assert.Less(GuildInvasionRules.ComputeDefensePower(g, 0, 0), GuildInvasionRules.ComputeThreatPower(g));
        }
    }
}
