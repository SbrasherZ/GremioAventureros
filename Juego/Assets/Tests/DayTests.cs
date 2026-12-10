using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The guild's day, the Crown's daily contracts and the receptionist (Guild.Day.cs).
    public class DayTests
    {
        static string Name(Rank tier, bool dungeon, bool night) => (night ? "Nocturna " : "") + (dungeon ? $"Mazmorra {tier}" : $"Encargo {tier}");

        // A day is 24 real minutes: one real minute, one hour on the clock. It dawns at 06:00; night runs from 21:00 to dawn.
        [Test]
        public void TheFirstDayDawnsAtOnceAndTheClockRunsAnHourPerRealMinute()
        {
            Assert.AreEqual(24 * 60, Guild.DaySeconds, "24 in-game hours per 24 real minutes");
            var g = new Guild();
            var rng = new Random(1);
            var dawn = g.Advance(5, rng, Name);
            Assert.IsNotNull(dawn, "a guild without a day starts day 1 on the first call");
            Assert.AreEqual((1, 1, 0.0), (dawn.Day, g.Day, g.DayTime), "the first call does not also move the clock");
            Assert.AreEqual((6.0, DayPhase.Morning), (g.Hour, g.Phase));
            var seen = new List<(double hour, DayPhase phase)>();
            for (int minute = 1; minute < 24; minute++)
            {
                Assert.IsNull(g.Advance(60, rng, Name), $"no dawn after {minute} real minutes");
                seen.Add((g.Hour, g.Phase));
            }
            Assert.AreEqual((7.0, DayPhase.Morning), seen[0]);
            Assert.AreEqual((9.0, DayPhase.Day), seen[2]);
            Assert.AreEqual((14.0, DayPhase.Day), seen[7]);
            Assert.AreEqual((18.0, DayPhase.Evening), seen[11]);
            Assert.AreEqual((21.0, DayPhase.Night), seen[14]);
            Assert.AreEqual((0.0, DayPhase.Night), seen[17]);
            Assert.AreEqual((5.0, DayPhase.Night), seen[22]);
            Assert.AreEqual(Guild.TimeAt(14), 8 * 60, 1e-9);
            Assert.AreEqual(Guild.TimeAt(2), 20 * 60, 1e-9);

            dawn = g.Advance(60 + 30, rng, Name);
            Assert.AreEqual(2, dawn.Day, "the 24th real minute ends the day");
            Assert.AreEqual(30, g.DayTime, 1e-6, "the time past dawn carries over");
            Assert.AreEqual(6.5, g.Hour, 1e-9);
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
            int morningJobsF = Guild.WaveShare(Guild.DailyJobs, (int)DayPhase.Morning);
            int morningDungeonsF = Guild.WaveShare(Guild.DailyDungeons, (int)DayPhase.Morning);
            Assert.AreEqual(morningJobsF + Guild.DailyGatherJobs + morningDungeonsF + Guild.NightJobs + Guild.NightDungeons, dawn.Posted.Count);
            Assert.AreEqual(morningDungeonsF + Guild.NightDungeons, dawn.Posted.Count(m => m.IsDungeon));
            Assert.AreEqual((Guild.NightJobs, Guild.NightDungeons), (dawn.Posted.Count(m => m.Night && !m.IsDungeon), dawn.Posted.Count(m => m.Night && m.IsDungeon)));
            CollectionAssert.AreEquivalent(dawn.Posted, g.Board);
            Assert.IsTrue(dawn.Posted.TrueForAll(m => m.PostedDay == 1 && m.Rank == Rank.F && !m.IsAscension));
            Assert.AreEqual(dawn.Posted.Count, g.OpenContracts);
            Assert.AreEqual(Guild.NightJobs + Guild.NightDungeons, g.OpenNightContracts);

            // Advancing through the rest of day 1 posts the remaining three waves to reach the full daily total.
            g.Advance(Guild.DaySeconds - 1, rng, Name);
            Assert.AreEqual(Guild.DailyJobs + Guild.DailyGatherJobs + Guild.DailyDungeons + Guild.NightJobs + Guild.NightDungeons, g.Board.Count);
            Assert.AreEqual(Guild.DailyDungeons + Guild.NightDungeons, g.Board.Count(m => m.IsDungeon));

            // At rank C with two Mission Boards: three more of each, two more dungeons; tiers F through C; prices as before, and
            // NightReward more for the night contracts.
            g.Rank = Rank.C;
            g.Build(Building.MissionBoard);
            g.Build(Building.MissionBoard);
            g.Board.Clear();
            dawn = g.Advance(1, rng, Name);
            Assert.IsNotNull(dawn);
            g.Advance(Guild.DaySeconds - 1, rng, Name);
            Assert.AreEqual(Guild.DailyJobs + Guild.DailyGatherJobs + 3, g.Board.Count(m => !m.IsDungeon && !m.Night));
            Assert.AreEqual(Guild.DailyDungeons + 3 + 2, g.Board.Count(m => m.IsDungeon && !m.Night));
            foreach (var m in g.Board)
            {
                Assert.That(m.Rank, m.Gathers != null ? Is.EqualTo(Rank.F) : Is.InRange(Rank.F, Rank.C));
                if (m.Gathers == null) Assert.AreEqual(Name(m.Rank, m.IsDungeon, m.Night), m.Name);
                double night = m.Night ? Guild.NightReward : 1;
                if (!m.IsDungeon) Assert.AreEqual((int)(100 * ((int)m.Rank + 1) * 1.4 * night), m.Reward);
                else
                {
                    Assert.That(m.Difficulty, Is.InRange(Mission.MinDifficulty, Mission.MaxDifficulty));
                    Assert.AreEqual((int)(400 * ((int)m.Rank + 1) * m.Difficulty * 1.4 * night), m.Reward);
                }
            }
            Assert.AreEqual(1.4, g.RewardMultiplier, 1e-9, "the boards' +20 % reward is unchanged");
        }

        // Night contracts: posted with the morning's batch, open only from 21:00 to dawn, harder and better paid.
        [Test]
        public void NightContractsAreOpenOnlyAtNightHarderAndBetterPaid()
        {
            var g = new Guild();
            g.Advance(0, new Random(3), Name);
            var night = g.Board.FindAll(m => m.Night);
            Assert.AreEqual(Guild.NightJobs + Guild.NightDungeons, night.Count);
            foreach (var hour in new[] { 6.0, 12, 18, 20.9 })
            {
                g.DayTime = Guild.TimeAt(hour);
                Assert.IsTrue(night.TrueForAll(m => !g.Available(m)) && g.Board.FindAll(m => !m.Night).TrueForAll(g.Available), $"at {hour}:00 only day contracts");
            }
            foreach (var hour in new[] { 21.0, 23.5, 0, 3, 5.9 })
            {
                g.DayTime = Guild.TimeAt(hour);
                Assert.IsTrue(g.Board.TrueForAll(g.Available), $"at {hour}:00 every contract is open");
            }

            var day = g.Dungeon(Rank.F, 1, "Mazmorra");
            var dark = g.Dungeon(Rank.F, 1, "Mazmorra", night: true);
            Assert.AreEqual((int)(day.Reward * Guild.NightReward), dark.Reward);
            Assert.AreEqual(day.Difficulty, dark.Difficulty, "the scout's reading within the tier is the same; the night is on top");
            var party = new[] { new Adventurer("Ana"), new Adventurer("Bram"), new Adventurer("Iris") };
            Assert.Less(Guild.SuccessChance(party, dark), Guild.SuccessChance(party, day));
            var job = g.Job(Rank.F, "Encargo");
            var hunt = g.Job(Rank.F, "Encargo", night: true);
            // A night job is NightDifficulty harder, as a night dungeon is (it was a flat NightJobPenalty before the power ratio).
            Assert.Less(Guild.SuccessChance(party[0], hunt), Guild.SuccessChance(party[0], job));
            Assert.AreEqual((int)(job.Reward * Guild.NightReward), hunt.Reward);
        }

        // Each of the guild's own adventurers sleeps at its own hours; viewers' adventurers never go to bed.
        [Test]
        public void EachAdventurerSleepsAtItsOwnHoursAndABetterHomeShortensIt()
        {
            var g = new Guild { Story = NarrativeData.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources", "Narrativa.json"))) };
            var names = new[] { "Aldric", "Mira", "Tobias", "Sen", "Kaede", "Haruto", "Lyra", "Dorian" };
            var crew = names.Select(n => new Adventurer(n)).ToList();
            g.Adventurers.AddRange(crew);
            var bedHours = crew.Select(Guild.BedHour).ToList();
            Assert.AreEqual(bedHours, crew.Select(a => Guild.BedHour(new Adventurer(a.Name))).ToList(), "same name, same hours");
            Assert.Greater(bedHours.Distinct().Count(), 4, "spread over the day: " + string.Join(",", bedHours));
            Assert.IsTrue(bedHours.Exists(h => h >= 19 || h < 3) && bedHours.Exists(h => h >= 7 && h < 17), "day people and night owls: " + string.Join(",", bedHours));
            int awakeEveryHour = 24;
            for (int hour = 0; hour < 24; hour++)
            {
                g.DayTime = Guild.TimeAt(hour + 0.5);
                awakeEveryHour = Math.Min(awakeEveryHour, crew.Count(a => !g.SleepTime(a)));
            }
            Assert.GreaterOrEqual(awakeEveryHour, Guild.MinAwake, "the default crew alone leaves people up at every hour");

            var ana = crew[0];
            g.DayTime = Guild.TimeAt(Guild.BedHour(ana) + 0.1);
            Assert.IsTrue(g.SleepTime(ana));
            g.DayTime = Guild.TimeAt(Guild.BedHour(ana) + Guild.SleepHours + 0.1);
            Assert.IsFalse(g.SleepTime(ana), "up after SleepHours");
            Assert.AreEqual(Guild.SleepHours, g.SleepLength(ana), 1e-9);
            ana.Traits = new List<string> { "lazy" };
            Assert.Greater(g.SleepLength(ana), Guild.SleepHours, "the lazy one sleeps longer");
            ana.Traits = null;
            ana.Copper = 100000;
            g.BuyPlot(ana, 0, 1);
            g.HomeOf(ana).Stage = HomeStage.Manor;
            Assert.Less(g.SleepLength(ana), Guild.SleepHours, "a manor rests better than a tent");

            var viewer = new Adventurer("Aldric") { ViewerId = "aldric" };
            for (int hour = 0; hour < 24; hour++)
            {
                g.DayTime = Guild.TimeAt(hour);
                Assert.IsFalse(g.SleepTime(viewer), "a viewer's adventurer never goes to bed on its own");
            }
        }

        [Test]
        public void UnfinishedContractsCarryOverOneDayThenExpireWithAReputationCost()
        {
            var g = new Guild { Reputation = 30 }; // room for a whole batch of expiries (reputation never goes below zero), under rank E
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
            // Changed on purpose (pasada 3, n.º 8): a dawn's expiries cost at most MaxExpiredReputationPerDawn.
            Assert.Greater(dawn.Expired, Guild.MaxExpiredReputationPerDawn, "enough expire for the cap to matter");
            Assert.AreEqual(-Guild.MaxExpiredReputationPerDawn, dawn.Reputation);
            Assert.AreEqual(30 + dawn.Reputation, g.Reputation);
            CollectionAssert.Contains(g.Board, kept);
            CollectionAssert.Contains(g.Board, onDemand, "jobs on demand never expire");
            Assert.IsTrue(g.Board.Exists(m => m.PostedDay == 2) && g.Board.Exists(m => m.PostedDay == 3));
        }

        // Pasada 3, n.º 8: idle days neither balloon the board nor sink the reputation.
        [Test]
        public void IdleDaysKeepTheBoardUnderItsCapAndCostLittleReputation()
        {
            var g = new Guild { Reputation = 30, Kingdom = KingdomId.Corvenna }; // the kingdom with the most contracts a day
            var rng = new Random(8);
            g.Advance(0, rng, Name);
            int most = 0;
            for (int day = 0; day < 6; day++)
            {
                for (int hour = 0; hour < 24; hour++)
                {
                    var dawn = g.Advance(Guild.HourSeconds, rng, Name);
                    Assert.LessOrEqual(g.OpenContracts, Guild.MaxBoardContracts, "the Crown stops posting on a full board");
                    most = Math.Max(most, g.OpenContracts);
                    if (dawn == null) continue;
                    Assert.GreaterOrEqual(dawn.Reputation, -Guild.MaxExpiredReputationPerDawn);
                }
            }
            Assert.AreEqual(Guild.MaxBoardContracts, most, "a busy kingdom fills the board up to the cap");
            Assert.GreaterOrEqual(g.Reputation, 30 - 6 * Guild.MaxExpiredReputationPerDawn);
        }

        [Test]
        public void DawnDoesNotChargeAReceptionistWage()
        {
            var g = new Guild { Copper = Guild.ReceptionistPrice(0) + 50 };
            var rng = new Random(4);
            Assert.IsTrue(g.HireReceptionist(0, rng));
            Assert.AreEqual(50, g.Copper, "hiring charges upfront");
            g.Advance(0, rng, Name);
            Assert.AreEqual(50, g.Copper, "first dawn charges nothing");
            Assert.IsTrue(g.ReceptionistHired);
            g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreEqual(50, g.Copper, "subsequent dawns charge no receptionist wage");
            Assert.IsFalse(g.ReceptionistHired, "an 8-hour shift has expired after a full day");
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
            var g = new Guild { Copper = 500, Policy = ReceptionPolicy.BossOnly };
            g.Advance(0, new Random(5), Name);
            g.Advance(Guild.DaySeconds * 1.37, new Random(5), Name);
            var r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual((g.Day, g.DayTime, g.Policy, g.ReceptionistHired), (r.Day, r.DayTime, r.Policy, r.ReceptionistHired));
            CollectionAssert.AreEqual(g.Board.Select(m => (m.Name, m.PostedDay, m.Night)), r.Board.Select(m => (m.Name, m.PostedDay, m.Night)));
            Assert.IsTrue(r.Board.Exists(m => m.Night), "night contracts stay night contracts");

            // Version 7 had a 10-minute day: the clock keeps its share of the day (3/4 of the way: 00:00).
            var v7 = SaveFormat.Restore(SaveFormat.Read("{\"Version\":7,\"Day\":4,\"DayTime\":450}"));
            Assert.AreEqual((4, Guild.DaySeconds * 0.75, 0.0), (v7.Day, v7.DayTime, v7.Hour));

            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":6,\"Copper\":42,\"Board\":[{\"Name\":\"Encargo\"}]}"));
            Assert.AreEqual((0, 0.0, ReceptionPolicy.Cautious, true, 0), (old.Day, old.DayTime, old.Policy, old.ReceptionistHired, old.Board[0].PostedDay));
            var dawn = old.Advance(0, new Random(6), Name);
            Assert.AreEqual(1, dawn.Day, "an older save starts its first day on loading");
            Assert.AreEqual(42, old.Copper, "and pays no wage for it");
            Assert.AreEqual(1 + dawn.Posted.Count, old.Board.Count, "the old board stays, never expiring");
        }
    }
}
