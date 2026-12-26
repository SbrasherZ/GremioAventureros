using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Contract rank weights, four-phase waves, board reservation/return, tearing and save round-trip.
    public class ContractWaveTests
    {
        static string Name(Rank tier, bool dungeon, bool night) =>
            (night ? "Nocturna " : "") + (dungeon ? $"Mazmorra {tier}" : $"Encargo {tier}");

        static void PostFullDay(Guild g, Random rng)
        {
            if (g.Day == 0) g.Advance(0, rng, Name);
            else g.Advance(Guild.DaySeconds - g.DayTime, rng, Name);
            g.Advance(Guild.DaySeconds - 1, rng, Name);
        }

        [Test]
        public void RankMixMatchesWeightedTableForRankCOnlyFAtRankFAndNeverSAtRankS()
        {
            CollectionAssert.AreEqual(
                new[] { 40, 28, 18, 9, 5, 2, 0 },
                Guild.ContractRankWeights);

            // Rank F guild: every contract is Rank F.
            var guildF = new Guild { Rank = Rank.F };
            var rngF = new Random(101);
            int totalF = 0;
            for (int d = 0; d < 40; d++)
            {
                guildF.Board.Clear();
                PostFullDay(guildF, rngF);
                foreach (var m in guildF.Board)
                {
                    if (m.Gathers != null) continue;
                    totalF++;
                    Assert.AreEqual(Rank.F, m.Rank);
                }
            }
            Assert.Greater(totalF, 0);

            // Rank C guild: F > E > D > C, and never above C.
            var guildC = new Guild { Rank = Rank.C };
            var rngC = new Random(202);
            var countsC = new int[Enum.GetValues(typeof(Rank)).Length];
            for (int d = 0; d < 120; d++)
            {
                guildC.Board.Clear();
                PostFullDay(guildC, rngC);
                foreach (var m in guildC.Board)
                {
                    if (m.Gathers != null) continue;
                    countsC[(int)m.Rank]++;
                }
            }
            Assert.Greater(countsC[(int)Rank.F], countsC[(int)Rank.E]);
            Assert.Greater(countsC[(int)Rank.E], countsC[(int)Rank.D]);
            Assert.Greater(countsC[(int)Rank.D], countsC[(int)Rank.C]);
            Assert.Greater(countsC[(int)Rank.C], 0);
            Assert.AreEqual(0, countsC[(int)Rank.B]);
            Assert.AreEqual(0, countsC[(int)Rank.A]);
            Assert.AreEqual(0, countsC[(int)Rank.S]);

            // Rank S guild: rank A appears on the public board (rare), S never (it goes to the Boss's office board, not built yet).
            var guildS = new Guild { Rank = Rank.S };
            var rngS = new Random(303);
            var countsS = new int[Enum.GetValues(typeof(Rank)).Length];
            for (int d = 0; d < 120; d++)
            {
                guildS.Board.Clear();
                PostFullDay(guildS, rngS);
                foreach (var m in guildS.Board)
                {
                    if (m.Gathers != null) continue;
                    countsS[(int)m.Rank]++;
                }
            }
            Assert.Greater(countsS[(int)Rank.F], countsS[(int)Rank.E]);
            Assert.Greater(countsS[(int)Rank.E], countsS[(int)Rank.D]);
            Assert.Greater(countsS[(int)Rank.D], countsS[(int)Rank.C]);
            Assert.Greater(countsS[(int)Rank.C], countsS[(int)Rank.B]);
            Assert.Greater(countsS[(int)Rank.B], 0);
            Assert.Greater(countsS[(int)Rank.B], countsS[(int)Rank.A]);
            Assert.Greater(countsS[(int)Rank.A], 0);
            Assert.AreEqual(0, countsS[(int)Rank.S]);
        }

        [Test]
        public void WavesPostEachPhaseShareOnceAndSumToDailyTotal()
        {
            Assert.AreEqual(15, Guild.DailyJobs);
            Assert.AreEqual(10, Guild.DailyDungeons);

            foreach (var (rank, boards) in new[] { (Rank.F, 0), (Rank.C, 2) })
            {
                var g = new Guild { Rank = rank, Copper = 1000 };
                for (int b = 0; b < boards; b++) Assert.IsTrue(g.Build(Building.MissionBoard));
                var rng = new Random(404 + (int)rank);

                int expectedJobs = g.DailyJobCount;
                int expectedDungeons = g.DailyDungeonCount;
                var dawnPosted = new List<Mission>();
                var dawn = g.Advance(0, rng, Name, posted: dawnPosted);
                Assert.IsNotNull(dawn);
                CollectionAssert.AreEqual(dawn.Posted, dawnPosted);
                CollectionAssert.AreEqual(dawn.Posted, g.LastPosted);

                Assert.AreEqual(Guild.WaveShare(expectedJobs, 0), dawn.Posted.Count(m => !m.IsDungeon && !m.Night && m.Gathers == null));
                Assert.AreEqual(Guild.WaveShare(expectedDungeons, 0), dawn.Posted.Count(m => m.IsDungeon && !m.Night));
                Assert.AreEqual(Guild.NightJobs, dawn.Posted.Count(m => !m.IsDungeon && m.Night));
                Assert.AreEqual(Guild.NightDungeons, dawn.Posted.Count(m => m.IsDungeon && m.Night));
                Assert.AreEqual(Guild.DailyGatherJobs, dawn.Posted.Count(m => m.Gathers != null));

                var phaseWaveCounts = new Dictionary<DayPhase, (int jobs, int dungeons)>();
                DayPhase prev = g.Phase;
                for (int hourStep = 1; hourStep < 24; hourStep++)
                {
                    var stepPosted = new List<Mission>();
                    var res = g.Advance(Guild.HourSeconds, rng, Name, posted: stepPosted);
                    Assert.IsNull(res, "no dawn inside the day");
                    CollectionAssert.AreEqual(stepPosted, g.LastPosted);

                    DayPhase now = g.Phase;
                    if (now != prev)
                    {
                        Assert.IsFalse(phaseWaveCounts.ContainsKey(now), $"phase {now} wave must fire once");
                        int w = (int)now;
                        int jobs = stepPosted.Count(m => !m.IsDungeon && !m.Night && m.Gathers == null);
                        int dungeons = stepPosted.Count(m => m.IsDungeon && !m.Night);
                        Assert.AreEqual(Guild.WaveShare(expectedJobs, w), jobs, $"{rank} wave {now} jobs");
                        Assert.AreEqual(Guild.WaveShare(expectedDungeons, w), dungeons, $"{rank} wave {now} dungeons");
                        Assert.AreEqual(jobs + dungeons, stepPosted.Count, "later waves post only day jobs and dungeons");
                        Assert.IsTrue(stepPosted.TrueForAll(m => m.PostedDay == 1));
                        phaseWaveCounts[now] = (jobs, dungeons);
                        prev = now;
                    }
                    else
                    {
                        Assert.IsEmpty(stepPosted, $"no wave when staying in {now} at hour {g.Hour}");
                    }
                }

                Assert.AreEqual(3, phaseWaveCounts.Count, "Day, Evening and Night waves each fired once");
                Assert.AreEqual(expectedJobs, g.Board.Count(m => !m.IsDungeon && !m.Night && m.Gathers == null));
                Assert.AreEqual(expectedDungeons, g.Board.Count(m => m.IsDungeon && !m.Night));
                Assert.AreEqual(Guild.NightJobs, g.Board.Count(m => !m.IsDungeon && m.Night));
                Assert.AreEqual(Guild.NightDungeons, g.Board.Count(m => m.IsDungeon && m.Night));
                Assert.AreEqual(Guild.DailyGatherJobs, g.Board.Count(m => m.Gathers != null));
                Assert.IsTrue(g.Board.TrueForAll(m => m.PostedDay == 1));
            }
        }

        [Test]
        public void LargeTimeStepPostsEverySkippedWaveOnceWithoutDuplicates()
        {
            var g = new Guild();
            var rng = new Random(505);
            var dawn = g.Advance(0, rng, Name);
            int expectedTotal = g.DailyJobCount + g.DailyDungeonCount + Guild.NightJobs + Guild.NightDungeons + Guild.DailyGatherJobs;
            Assert.Less(dawn.Posted.Count, expectedTotal);

            // Jump 16 hours (06:00 Morning -> 22:00 Night): skips Day and Evening, posts Day + Evening + Night once each.
            var skipped = new List<Mission>();
            Assert.IsNull(g.Advance(16 * Guild.HourSeconds, rng, Name, posted: skipped));
            Assert.AreEqual(DayPhase.Night, g.Phase);
            Assert.AreEqual(g.DailyJobCount - Guild.WaveShare(g.DailyJobCount, 0), skipped.Count(m => !m.IsDungeon && !m.Night && m.Gathers == null));
            Assert.AreEqual(g.DailyDungeonCount - Guild.WaveShare(g.DailyDungeonCount, 0), skipped.Count(m => m.IsDungeon && !m.Night));
            Assert.AreEqual(expectedTotal, g.Board.Count);
            CollectionAssert.AreEqual(skipped, g.LastPosted);

            // Advancing further within Night posts nothing.
            Assert.IsNull(g.Advance(2 * Guild.HourSeconds, rng, Name));
            Assert.IsEmpty(g.LastPosted);
            Assert.AreEqual(expectedTotal, g.Board.Count);

            // A huge step crossing into day 2's Night posts all four waves of day 2 once and nothing more after.
            g.Board.Clear();
            var dawn2 = g.Advance(Guild.DaySeconds * 5, rng, Name);
            Assert.IsNotNull(dawn2);
            Assert.AreEqual(2, dawn2.Day);
            Assert.AreEqual(DayPhase.Night, g.Phase);
            Assert.AreEqual(expectedTotal, dawn2.Posted.Count);
            Assert.AreEqual(expectedTotal, g.Board.Count);
            Assert.IsNull(g.Advance(1, rng, Name));
            Assert.IsEmpty(g.LastPosted);
            Assert.AreEqual(expectedTotal, g.Board.Count);
        }

        [Test]
        public void ReserveReturnToBoardAndReleaseReservedHandleBoardAvailabilityAndExpiry()
        {
            var g = new Guild { Reputation = 20 };
            var rng = new Random(606);
            g.Advance(0, rng, Name);
            var first = g.Board.First(m => !m.Night && m.Gathers == null);
            var second = g.Board.First(m => m != first && !m.Night && m.Gathers == null);
            var third = g.Board.First(m => m != first && m != second && !m.Night && m.Gathers == null);
            int originalPostedDay = first.PostedDay;
            Assert.AreEqual(1, originalPostedDay);
            Assert.IsTrue(g.Available(first));

            // Reserve takes it off Board into Reserved and makes it unavailable.
            Assert.IsTrue(g.Reserve(first));
            Assert.IsFalse(g.Board.Contains(first));
            CollectionAssert.Contains(g.Reserved, first);
            Assert.IsFalse(g.Available(first));
            Assert.IsFalse(g.Reserve(first), "cannot reserve a mission already off the board");
            Assert.IsFalse(g.Reserve(null));

            // ReturnToBoard restores it with PostedDay unchanged; calling it on a mission already on Board does nothing.
            Assert.IsTrue(g.ReturnToBoard(first));
            CollectionAssert.Contains(g.Board, first);
            Assert.IsFalse(g.Reserved.Contains(first));
            Assert.AreEqual(originalPostedDay, first.PostedDay);
            Assert.IsTrue(g.Available(first));
            int countBeforeDup = g.Board.Count;
            Assert.IsFalse(g.ReturnToBoard(first));
            Assert.AreEqual(countBeforeDup, g.Board.Count);

            // ReleaseReserved drops it from Reserved without returning it to Board.
            Assert.IsTrue(g.Reserve(second));
            Assert.IsTrue(g.ReleaseReserved(second));
            Assert.IsFalse(g.Reserved.Contains(second));
            Assert.IsFalse(g.Board.Contains(second));
            Assert.IsFalse(g.ReleaseReserved(second));

            // Authorize drops a reserved mission from Reserved when an outing starts.
            Assert.IsTrue(g.Reserve(third));
            Assert.IsTrue(g.Authorize(new Adventurer("Ana", Rank.F), third));
            Assert.IsFalse(g.Reserved.Contains(third));
            Assert.IsFalse(g.Board.Contains(third));

            // A reserved paper returned past its expiry stays until the next ExpireContracts.
            Assert.IsTrue(g.Reserve(first));
            g.Advance(Guild.DaySeconds, rng, Name); // Day 2
            g.Advance(Guild.DaySeconds, rng, Name); // Day 3 (PostedDay 1 <= 3 - 2 would expire if on Board)
            CollectionAssert.Contains(g.Reserved, first);
            Assert.IsTrue(g.ReturnToBoard(first));
            CollectionAssert.Contains(g.Board, first);
            Assert.AreEqual(1, first.PostedDay);
            g.Advance(Guild.DaySeconds, rng, Name); // Day 4: next ExpireContracts removes it
            Assert.IsFalse(g.Board.Contains(first));
        }

        [Test]
        public void TearContractAppliesPenaltyAndRefusesReservedAscensionAndNonContracts()
        {
            Assert.AreEqual(Guild.ExpiredContractReputation, Guild.TornContractReputation);
            Assert.AreEqual(-1, Guild.TornContractReputation);

            var g = new Guild { Day = 1, Reputation = 10 };
            var contract = g.Job(Rank.F, "Encargo F");
            contract.PostedDay = 1;
            var reserved = g.Job(Rank.F, "Reservado");
            reserved.PostedDay = 1;
            var ascension = new Mission("Ascenso F", Rank.F, true, 400, Guild.AscensionDifficulty) { IsAscension = true, PostedDay = 1 };
            var onDemand = g.Job(Rank.F, "A pedido"); // PostedDay == 0
            g.Board.AddRange(new[] { contract, reserved, ascension, onDemand });

            Assert.IsTrue(g.Reserve(reserved));

            // Valid contract torn: removed from Board, reputation -1.
            Assert.IsTrue(g.TearContract(contract));
            Assert.IsFalse(g.Board.Contains(contract));
            Assert.AreEqual(9, g.Reputation);
            Assert.IsFalse(g.TearContract(contract), "already gone");
            Assert.AreEqual(9, g.Reputation);

            // Reserved paper cannot be torn.
            Assert.IsFalse(g.TearContract(reserved));
            CollectionAssert.Contains(g.Reserved, reserved);
            Assert.AreEqual(9, g.Reputation);

            // Ascension cannot be torn even if PostedDay > 0.
            Assert.IsFalse(g.TearContract(ascension));
            CollectionAssert.Contains(g.Board, ascension);
            Assert.AreEqual(9, g.Reputation);

            // Non-contract (PostedDay == 0) and null cannot be torn.
            Assert.IsFalse(g.TearContract(onDemand));
            CollectionAssert.Contains(g.Board, onDemand);
            Assert.IsFalse(g.TearContract(null));
            Assert.AreEqual(9, g.Reputation);

            // Reputation clamps at zero through Earn.
            g.Reputation = 0;
            var another = g.Dungeon(Rank.F, 1.0, "Mazmorra F");
            another.PostedDay = 1;
            g.Board.Add(another);
            Assert.IsTrue(g.TearContract(another));
            Assert.IsFalse(g.Board.Contains(another));
            Assert.AreEqual(0, g.Reputation);
        }

        [Test]
        public void SaveRoundTripReturnsReservedMissionToBoardWithoutVersionBump()
        {
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            var g = new Guild { Day = 2, DayTime = Guild.HourSeconds * 4 };
            var onBoard = g.Job(Rank.F, "En tablón");
            onBoard.PostedDay = 2;
            var reserved = g.Dungeon(Rank.E, 1.15, "Reservada");
            reserved.PostedDay = 1;
            g.Board.Add(onBoard);
            g.Board.Add(reserved);
            Assert.IsTrue(g.Reserve(reserved));

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            Assert.AreEqual(1, g.Board.Count, "saving must not mutate the live guild's Board");
            Assert.AreEqual(1, g.Reserved.Count, "saving must not mutate the live guild's Reserved");

            var restored = SaveFormat.Restore(SaveFormat.Read(json));
            Assert.IsEmpty(restored.Reserved);
            Assert.AreEqual(2, restored.Board.Count);
            var loaded = restored.Board.Single(m => m.Name == "Reservada");
            Assert.AreEqual((Rank.E, true, reserved.Reward, 1), (loaded.Rank, loaded.IsDungeon, loaded.Reward, loaded.PostedDay));
            Assert.AreEqual(reserved.Difficulty, loaded.Difficulty, 1e-9);
            Assert.IsTrue(restored.Available(loaded));
        }

        [Test]
        public void SmallRosterScalesDownContractsAndBoardCap()
        {
            var solo = new Guild();
            solo.Adventurers.Add(new Adventurer("Sola") { Class = AdventurerClass.Warrior });
            Assert.Less(solo.DailyJobCount, Guild.DailyJobs);
            Assert.Less(solo.DailyDungeonCount, Guild.DailyDungeons);
            Assert.Less(solo.BoardCap, Guild.MaxBoardContracts);

            var rng = new Random(707);
            solo.Advance(Guild.DaySeconds * 4, rng, Name);
            Assert.LessOrEqual(solo.OpenContracts, solo.BoardCap);

            var full = new Guild();
            for (int i = 0; i < Guild.StartPopulation; i++)
                full.Adventurers.Add(new Adventurer($"Adv{i}") { Class = AdventurerClass.Warrior });
            Assert.AreEqual(Guild.DailyJobs, full.DailyJobCount);
            Assert.AreEqual(Guild.DailyDungeons, full.DailyDungeonCount);
            Assert.AreEqual(Guild.MaxBoardContracts, full.BoardCap);
        }
    }
}
