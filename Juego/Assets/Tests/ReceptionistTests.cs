using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class ReceptionistTests
    {
        static string Name(Rank tier, bool dungeon, bool night) => (night ? "Nocturna " : "") + (dungeon ? $"Mazmorra {tier}" : $"Encargo {tier}");

        [Test]
        public void HireChargesTierPriceAndDrawsSeedFromGuildRng()
        {
            var expectedPrices = new[] { 100, 200, 400, 800 };
            for (int tier = 0; tier <= 3; tier++)
            {
                var g = new Guild { Rank = Rank.S, Copper = 2000 };
                var rng1 = new Random(42 + tier);
                var rng2 = new Random(42 + tier);

                Assert.IsTrue(g.HireReceptionist(tier, rng1), $"tier {tier} should hire at rank S");
                Assert.AreEqual(2000 - expectedPrices[tier], g.Copper, $"tier {tier} price");
                Assert.AreEqual(1, g.Receptionists.Count);
                Assert.IsTrue(g.ReceptionistHired);
                Assert.AreEqual(tier, g.Receptionists[0].Tier);
                Assert.AreEqual(rng2.Next(), g.Receptionists[0].Seed);
                Assert.AreEqual(g.ElapsedHours + Guild.ReceptionistShiftHours, g.Receptionists[0].ShiftEnd, 1e-9);
            }

            var gInvalid = new Guild { Rank = Rank.S, Copper = 2000 };
            Assert.IsFalse(gInvalid.HireReceptionist(-1, new Random(1)));
            Assert.IsFalse(gInvalid.HireReceptionist(4, new Random(1)));
            Assert.AreEqual(2000, gInvalid.Copper);
            Assert.IsEmpty(gInvalid.Receptionists);
        }

        [Test]
        public void HireFailsWithoutCashAndDoesNotConsumeRng()
        {
            var g = new Guild { Rank = Rank.S, Copper = Guild.ReceptionistPrice(1) - 1 };
            var rng = new Random(99);
            var reference = new Random(99);

            Assert.IsFalse(g.HireReceptionist(1, rng));
            Assert.AreEqual(Guild.ReceptionistPrice(1) - 1, g.Copper);
            Assert.IsFalse(g.ReceptionistHired);
            Assert.IsEmpty(g.Receptionists);
            Assert.AreEqual(reference.Next(), rng.Next(), "failed hire must not consume rng");
        }

        [Test]
        public void RankLadderControlsMaxWindowsAndMaxTier()
        {
            var expected = new (Rank rank, int windows, int maxTier)[]
            {
                (Rank.F, 1, 0),
                (Rank.E, 2, 0),
                (Rank.D, 2, 1),
                (Rank.C, 3, 1),
                (Rank.B, 3, 2),
                (Rank.A, 3, 2),
                (Rank.S, 3, 3),
            };

            foreach (var (rank, windows, maxTier) in expected)
            {
                Assert.AreEqual(1, new Guild { Rank = rank }.MaxWindows, "a small counter has one window, whatever the rank");
                var g = new Guild { Rank = rank, Copper = 10000, CounterLevel = CounterRules.MaxLevel };
                Assert.AreEqual(windows, g.MaxWindows, $"{rank} windows");
                Assert.AreEqual(maxTier, g.MaxReceptionistTier, $"{rank} max tier");

                if (maxTier < Guild.MaxReceptionistTierCap)
                {
                    int before = g.Copper;
                    Assert.IsFalse(g.HireReceptionist(maxTier + 1, new Random(7)), $"{rank} cannot hire tier {maxTier + 1}");
                    Assert.AreEqual(before, g.Copper);
                    Assert.IsEmpty(g.Receptionists);
                }

                for (int w = 0; w < windows; w++)
                    Assert.IsTrue(g.HireReceptionist(maxTier, new Random(10 + w)), $"{rank} window {w}");

                int copperWhenFull = g.Copper;
                Assert.AreEqual(windows, g.Receptionists.Count);
                Assert.IsFalse(g.HireReceptionist(0, new Random(99)), $"{rank} rejects hire when all {windows} windows are full");
                Assert.AreEqual(copperWhenFull, g.Copper);
            }
        }

        [Test]
        public void EarlyDismissalRefundsNothing()
        {
            var g = new Guild { Rank = Rank.E, Copper = 500, CounterLevel = CounterRules.MaxLevel };
            var rng = new Random(5);
            Assert.IsTrue(g.HireReceptionist(0, rng));
            Assert.IsTrue(g.HireReceptionist(0, rng));
            int secondSeed = g.Receptionists[1].Seed;
            Assert.AreEqual(300, g.Copper);

            Assert.IsFalse(g.DismissReceptionist(-1));
            Assert.IsFalse(g.DismissReceptionist(2));

            Assert.IsTrue(g.DismissReceptionist(0));
            Assert.AreEqual(300, g.Copper, "dismissal refunds nothing");
            Assert.AreEqual(1, g.Receptionists.Count);
            Assert.AreEqual(secondSeed, g.Receptionists[0].Seed);
            Assert.IsTrue(g.ReceptionistHired);

            Assert.IsTrue(g.DismissReceptionist(0));
            Assert.AreEqual(300, g.Copper);
            Assert.IsEmpty(g.Receptionists);
            Assert.IsFalse(g.ReceptionistHired);
        }

        [Test]
        public void ShiftEndsAfterEightGameHoursWithoutAutoRenew()
        {
            var rng = new Random(11);
            var g = new Guild { Rank = Rank.E, Copper = 1000, CounterLevel = CounterRules.MaxLevel };
            g.Advance(0, rng, Name); // day 1 at 06:00, ElapsedHours = 0
            Assert.IsTrue(g.HireReceptionist(0, rng));
            int copperAfterHire = g.Copper;

            // 7 hours later: still on shift.
            g.Advance(7 * Guild.HourSeconds, rng, Name);
            Assert.IsTrue(g.ReceptionistHired);
            Assert.AreEqual(1, g.Receptionists.Count);

            // Hire a second receptionist at hour 7 (ShiftEnd = 15), then advance 1 hour to hour 8.
            Assert.IsTrue(g.HireReceptionist(0, rng));
            copperAfterHire = g.Copper;
            g.Advance(1 * Guild.HourSeconds, rng, Name);
            Assert.AreEqual(1, g.Receptionists.Count, "first shift ends at 8h; second stays");
            Assert.AreEqual(15.0, g.Receptionists[0].ShiftEnd, 1e-9);
            Assert.AreEqual(copperAfterHire, g.Copper, "no auto-renew charges");

            // 7 more hours (hour 15): second shift ends too.
            g.Advance(7 * Guild.HourSeconds, rng, Name);
            Assert.IsFalse(g.ReceptionistHired);
            Assert.IsEmpty(g.Receptionists);
            Assert.AreEqual(copperAfterHire, g.Copper);

            // Shift hired late at night survives dawn without a dawn wage and expires after 8h total.
            g.Advance(5 * Guild.HourSeconds, rng, Name); // hour 20 (Day 1, DayTime = 20h)
            Assert.IsTrue(g.HireReceptionist(0, rng));   // ShiftEnd = 28
            copperAfterHire = g.Copper;
            var dawn = g.Advance(5 * Guild.HourSeconds, rng, Name); // Day 2, DayTime = 1h (ElapsedHours = 25)
            Assert.IsNotNull(dawn);
            Assert.AreEqual(copperAfterHire, g.Copper, "dawn charges no receptionist wage");
            Assert.AreEqual(1, g.Receptionists.Count, "shift continues past dawn until 8h total");
            g.Advance(3 * Guild.HourSeconds, rng, Name); // ElapsedHours = 28
            Assert.IsEmpty(g.Receptionists);
            Assert.IsFalse(g.ReceptionistHired);
        }

        [Test]
        public void ProcessSecondsMatchesTierTable()
        {
            Assert.AreEqual(30.0, Guild.ProcessSeconds(0));
            Assert.AreEqual(25.0, Guild.ProcessSeconds(1));
            Assert.AreEqual(20.0, Guild.ProcessSeconds(2));
            Assert.AreEqual(15.0, Guild.ProcessSeconds(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => Guild.ProcessSeconds(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Guild.ProcessSeconds(4));
        }

        [Test]
        public void QueuePatienceCapScalesWithQueueAndActiveWindows()
        {
            // Boss only (no receptionists on shift): expected service = CounterPatienceSeconds (60 s).
            var g = new Guild { Rank = Rank.S, Copper = 5000, CounterLevel = CounterRules.MaxLevel };
            Assert.AreEqual(Guild.CounterPatienceSeconds, Guild.ExpectedCounterServiceSeconds(g.Receptionists, g.MaxWindows), 1e-9);
            Assert.AreEqual(120.0, g.QueuePatienceCap(0, g.MaxWindows), 1e-9);
            Assert.AreEqual(360.0, g.QueuePatienceCap(2, g.MaxWindows), 1e-9);

            // One tier-0 receptionist (30 s / 1 = 30 s): 0 ahead -> 60, 1 ahead -> 120, 4 ahead -> 300.
            var rng = new Random(13);
            Assert.IsTrue(g.HireReceptionist(0, rng));
            Assert.AreEqual(30.0, Guild.ExpectedCounterServiceSeconds(g.Receptionists, g.MaxWindows), 1e-9);
            Assert.AreEqual(60.0, g.QueuePatienceCap(0, g.MaxWindows), 1e-9);
            Assert.AreEqual(120.0, g.QueuePatienceCap(1, g.MaxWindows), 1e-9);
            Assert.AreEqual(300.0, g.QueuePatienceCap(4, g.MaxWindows), 1e-9);

            // Two tier-0 receptionists (30 s / 2 = 15 s): floor at CounterPatienceSeconds (60 s), then scales.
            Assert.IsTrue(g.HireReceptionist(0, rng));
            Assert.AreEqual(15.0, Guild.ExpectedCounterServiceSeconds(g.Receptionists, g.MaxWindows), 1e-9);
            Assert.AreEqual(60.0, g.QueuePatienceCap(0, g.MaxWindows), 1e-9);
            Assert.AreEqual(60.0, g.QueuePatienceCap(1, g.MaxWindows), 1e-9);
            Assert.AreEqual(90.0, g.QueuePatienceCap(2, g.MaxWindows), 1e-9);

            // Mixed tiers use the slowest active tier divided by active windows; physical windowCapacity caps active windows.
            var mixed = new Guild { Rank = Rank.S, Copper = 5000, CounterLevel = CounterRules.MaxLevel };
            Assert.IsTrue(mixed.HireReceptionist(1, rng)); // 25 s
            Assert.IsTrue(mixed.HireReceptionist(3, rng)); // 15 s
            Assert.AreEqual(12.5, Guild.ExpectedCounterServiceSeconds(mixed.Receptionists, mixed.MaxWindows), 1e-9);
            Assert.AreEqual(100.0, mixed.QueuePatienceCap(3, mixed.MaxWindows), 1e-9);
            Assert.AreEqual(25.0, Guild.ExpectedCounterServiceSeconds(mixed.Receptionists, 1), 1e-9);
            Assert.AreEqual(Guild.CounterPatienceSeconds, Guild.QueuePatienceCap(-3, 15.0), 1e-9);
        }

        [Test]
        public void UnlockRankForReceptionistTierMatchesLadder()
        {
            Assert.AreEqual(Rank.F, Guild.UnlockRankForReceptionistTier(0));
            Assert.AreEqual(Rank.D, Guild.UnlockRankForReceptionistTier(1));
            Assert.AreEqual(Rank.B, Guild.UnlockRankForReceptionistTier(2));
            Assert.AreEqual(Rank.S, Guild.UnlockRankForReceptionistTier(3));
            foreach (Rank rank in Enum.GetValues(typeof(Rank)))
            {
                var g = new Guild { Rank = rank };
                for (int tier = Guild.MinReceptionistTier; tier <= Guild.MaxReceptionistTierCap; tier++)
                    Assert.AreEqual(g.MaxReceptionistTier >= tier, rank >= Guild.UnlockRankForReceptionistTier(tier),
                        $"rank {rank} vs tier {tier}");
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => Guild.UnlockRankForReceptionistTier(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Guild.UnlockRankForReceptionistTier(4));
        }

        [Test]
        public void SaveRoundTripAndPreV36Migration()
        {
            var g = new Guild { Rank = Rank.S, CounterLevel = CounterRules.MaxLevel, Copper = 2000, Day = 2, DayTime = 4 * Guild.HourSeconds, Seed = 77 };
            var rng = new Random(17);
            Assert.IsTrue(g.HireReceptionist(1, rng));
            Assert.IsTrue(g.HireReceptionist(3, rng));

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var data = SaveFormat.Read(json);
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            Assert.AreEqual(SaveFormat.Version, data.Version);

            var loaded = SaveFormat.Restore(data);
            Assert.AreEqual(2, loaded.Receptionists.Count);
            Assert.IsTrue(loaded.ReceptionistHired);
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(g.Receptionists[i].Tier, loaded.Receptionists[i].Tier);
                Assert.AreEqual(g.Receptionists[i].Seed, loaded.Receptionists[i].Seed);
                Assert.AreEqual(g.Receptionists[i].ShiftEnd, loaded.Receptionists[i].ShiftEnd, 1e-9);
            }

            // Old v35 save with ReceptionistDismissed = false gets one tier-0 receptionist for a full 8h shift from load time.
            const string v35Hired = "{\"Version\":35,\"Day\":3,\"DayTime\":180,\"MarketSeed\":12,\"ReceptionistDismissed\":false}";
            var oldHired = SaveFormat.Restore(SaveFormat.Read(v35Hired));
            Assert.AreEqual(1, oldHired.Receptionists.Count);
            Assert.IsTrue(oldHired.ReceptionistHired);
            Assert.AreEqual(0, oldHired.Receptionists[0].Tier);
            Assert.AreEqual(oldHired.ElapsedHours + Guild.ReceptionistShiftHours, oldHired.Receptionists[0].ShiftEnd, 1e-9);
            oldHired.Advance(Guild.ReceptionistShiftHours * Guild.HourSeconds, new Random(1), Name);
            Assert.IsFalse(oldHired.ReceptionistHired);

            // Old v35 save with ReceptionistDismissed = true gets no receptionists.
            const string v35Dismissed = "{\"Version\":35,\"Day\":3,\"DayTime\":180,\"ReceptionistDismissed\":true}";
            var oldDismissed = SaveFormat.Restore(SaveFormat.Read(v35Dismissed));
            Assert.IsEmpty(oldDismissed.Receptionists);
            Assert.IsFalse(oldDismissed.ReceptionistHired);
        }
    }
}
