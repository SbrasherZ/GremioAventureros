using System;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The guild's day, the Crown's daily contracts and the receptionist (Guild.Day.cs).
    public class DayTests
    {
        static string Name(Rank tier, bool dungeon) => dungeon ? $"Mazmorra {tier}" : $"Encargo {tier}";

        [Test]
        public void TheFirstDayDawnsAtOnceAndTheClockGoesThroughThePhases()
        {
            var g = new Guild();
            var rng = new Random(1);
            var dawn = g.Advance(5, rng, Name);
            Assert.IsNotNull(dawn, "a guild without a day starts day 1 on the first call");
            Assert.AreEqual((1, 1, 0.0), (dawn.Day, g.Day, g.DayTime), "the first call does not also move the clock");
            Assert.AreEqual(DayPhase.Morning, g.Phase);
            Assert.IsNull(g.Advance(Guild.DaySeconds * 0.2, rng, Name));
            Assert.AreEqual(DayPhase.Day, g.Phase);
            Assert.IsNull(g.Advance(Guild.DaySeconds * 0.45, rng, Name));
            Assert.AreEqual(DayPhase.Evening, g.Phase);
            Assert.IsNull(g.Advance(Guild.DaySeconds * 0.2, rng, Name));
            Assert.AreEqual(DayPhase.Night, g.Phase);
            Assert.AreEqual(Guild.DaySeconds * 0.15, g.PhaseSecondsLeft, 1e-6, "the night ends at the next dawn");

            dawn = g.Advance(Guild.DaySeconds * 0.2, rng, Name);
            Assert.AreEqual(2, dawn.Day);
            Assert.AreEqual(Guild.DaySeconds * 0.05, g.DayTime, 1e-6, "the time past dawn carries over");
            dawn = g.Advance(Guild.DaySeconds * 5, rng, Name);
            Assert.AreEqual(3, dawn.Day, "a huge step dawns only once");
            Assert.Less(g.DayTime, Guild.DaySeconds);
        }

        [Test]
        public void EachMorningTheCrownPostsABatchSizedByTheGuildsRankAndItsMissionBoards()
        {
            var g = new Guild { Copper = 1000 };
            var rng = new Random(2);
            var dawn = g.Advance(0, rng, Name);
            Assert.AreEqual(Guild.DailyJobs + Guild.DailyDungeons, dawn.Posted.Count);
            Assert.AreEqual(Guild.DailyDungeons, dawn.Posted.Count(m => m.IsDungeon));
            CollectionAssert.AreEquivalent(dawn.Posted, g.Board);
            Assert.IsTrue(dawn.Posted.TrueForAll(m => m.PostedDay == 1 && m.Rank == Rank.F && !m.IsAscension));
            Assert.AreEqual(dawn.Posted.Count, g.OpenContracts);

            // At rank C with two Mission Boards: three more of each, two more dungeons; tiers C, D or E; prices as before.
            g.Rank = Rank.C;
            g.Build(Building.MissionBoard);
            g.Build(Building.MissionBoard);
            g.Board.Clear();
            dawn = g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreEqual(Guild.DailyJobs + 3, dawn.Posted.Count(m => !m.IsDungeon));
            Assert.AreEqual(Guild.DailyDungeons + 3 + 2, dawn.Posted.Count(m => m.IsDungeon));
            foreach (var m in dawn.Posted)
            {
                Assert.That(m.Rank, Is.InRange(Rank.E, Rank.C));
                Assert.AreEqual(Name(m.Rank, m.IsDungeon), m.Name);
                if (!m.IsDungeon) Assert.AreEqual((int)(100 * ((int)m.Rank + 1) * 1.4), m.Reward);
                else
                {
                    Assert.That(m.Difficulty, Is.InRange(Mission.MinDifficulty, Mission.MaxDifficulty));
                    Assert.AreEqual((int)(400 * ((int)m.Rank + 1) * m.Difficulty * 1.4), m.Reward);
                }
            }
            Assert.AreEqual(1.4, g.RewardMultiplier, 1e-9, "the boards' +20 % reward is unchanged");
        }

        [Test]
        public void UnfinishedContractsCarryOverOneDayThenExpireWithAReputationCost()
        {
            var g = new Guild { Reputation = 10 };
            var rng = new Random(3);
            g.Advance(0, rng, Name);
            var first = g.Board.ToList();
            var onDemand = g.Job(Rank.F, "Encargo");
            g.Board.Add(onDemand); // a job on demand: not a contract
            var dawn = g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreEqual(0, dawn.Expired, "day 1's contracts stay on day 2");
            Assert.IsTrue(first.TrueForAll(g.Board.Contains));

            var kept = first[first.Count - 1]; // a party is forming for it
            g.Board.Remove(first[0]); // taken by someone
            dawn = g.Advance(Guild.DaySeconds, rng, Name, kept);
            Assert.AreEqual(first.Count - 2, dawn.Expired, "the rest of day 1's expire at the dawn of day 3");
            Assert.AreEqual(dawn.Expired * Guild.ExpiredContractReputation, dawn.Reputation);
            Assert.AreEqual(10 + dawn.Reputation, g.Reputation);
            CollectionAssert.Contains(g.Board, kept);
            CollectionAssert.Contains(g.Board, onDemand, "jobs on demand never expire");
            Assert.IsTrue(g.Board.Exists(m => m.PostedDay == 2) && g.Board.Exists(m => m.PostedDay == 3));
        }

        [Test]
        public void TheReceptionistIsPaidAtEachDawnAfterTheFirstAndLeavesIfTheTillCannotPay()
        {
            var g = new Guild { Copper = Guild.ReceptionistWage + 10 };
            var rng = new Random(4);
            Assert.AreEqual(0, g.Advance(0, rng, Name).Wage, "nothing on the first day");
            Assert.AreEqual(Guild.ReceptionistWage + 10, g.Copper);
            var dawn = g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreEqual(Guild.ReceptionistWage, dawn.Wage);
            Assert.AreEqual(10, g.Copper);
            dawn = g.Advance(Guild.DaySeconds, rng, Name);
            Assert.IsTrue(dawn.ReceptionistQuit);
            Assert.AreEqual((0, 10, false), (dawn.Wage, g.Copper, g.ReceptionistHired), "the till never goes into the red");
            g.Copper = 1000;
            dawn = g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreEqual((0, false), (dawn.Wage, dawn.ReceptionistQuit), "not paid while she is not hired");
            g.ReceptionistDismissed = false;
            Assert.AreEqual(Guild.ReceptionistWage, g.Advance(Guild.DaySeconds, rng, Name).Wage);
        }

        [Test]
        public void TheReceptionistApprovesAccordingToHerPolicy()
        {
            var g = new Guild();
            var dungeon = new Mission("Mazmorra", Rank.E, true, 400);
            var atTier = new[] { new Adventurer("Ana", Rank.E), new Adventurer("Ren", Rank.D) };
            var below = new[] { new Adventurer("Ana", Rank.E), new Adventurer("Bram", Rank.F) };
            // (policy, party, estimate) -> approves
            var table = new (ReceptionPolicy, Adventurer[], int, bool)[]
            {
                (ReceptionPolicy.Cautious, atTier, 0, true), (ReceptionPolicy.Cautious, atTier, 1, true), (ReceptionPolicy.Cautious, atTier, 2, false),
                (ReceptionPolicy.Cautious, below, 0, false),
                (ReceptionPolicy.Trusting, atTier, 2, true), (ReceptionPolicy.Trusting, below, 1, true), (ReceptionPolicy.Trusting, below, 2, false),
                (ReceptionPolicy.BossOnly, atTier, 0, false),
            };
            foreach (var (policy, party, estimate, approves) in table)
            {
                g.Policy = policy;
                var v = g.Review(party, dungeon, estimate);
                Assert.AreEqual(approves, v.Approve, $"{policy} with estimate {estimate}, {(party == below ? "someone below" : "all at the tier")}");
                Assert.AreEqual(estimate == 2, v.High);
                Assert.AreEqual(party == below ? party[1] : null, v.Below);
            }
        }

        [Test]
        public void DaysContractsAndTheReceptionistSurviveASaveAndOlderSavesStartTheirFirstDay()
        {
            var g = new Guild { Copper = 500, Policy = ReceptionPolicy.BossOnly, ReceptionistDismissed = true };
            g.Advance(0, new Random(5), Name);
            g.Advance(Guild.DaySeconds * 1.37, new Random(5), Name);
            var r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g, new Mission[0]))));
            Assert.AreEqual((g.Day, g.DayTime, g.Policy, g.ReceptionistHired), (r.Day, r.DayTime, r.Policy, r.ReceptionistHired));
            CollectionAssert.AreEqual(g.Board.Select(m => (m.Name, m.PostedDay)), r.Board.Select(m => (m.Name, m.PostedDay)));

            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":6,\"Copper\":42,\"Board\":[{\"Name\":\"Encargo\"}]}"));
            Assert.AreEqual((0, 0.0, ReceptionPolicy.Cautious, true, 0), (old.Day, old.DayTime, old.Policy, old.ReceptionistHired, old.Board[0].PostedDay));
            var dawn = old.Advance(0, new Random(6), Name);
            Assert.AreEqual(1, dawn.Day, "an older save starts its first day on loading");
            Assert.AreEqual(42, old.Copper, "and pays no wage for it");
            Assert.AreEqual(1 + dawn.Posted.Count, old.Board.Count, "the old board stays, never expiring");
        }
    }
}
