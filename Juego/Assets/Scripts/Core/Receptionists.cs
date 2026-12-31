using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public sealed class ReceptionistShift
    {
        public readonly int Tier;
        public readonly int Seed;
        public readonly double ShiftEnd; // absolute game time in Guild.ElapsedHours

        public ReceptionistShift(int tier, int seed, double shiftEnd)
        {
            Tier = tier;
            Seed = seed;
            ShiftEnd = shiftEnd;
        }
    }

    // Receptionist shift hiring, rank ladder, pricing and shift expiration.
    public partial class Guild
    {
        public const int MinReceptionistTier = 0, MaxReceptionistTierCap = 3;
        public const double ReceptionistShiftHours = 8;
        public const double CounterPatienceSeconds = 60;
        public const double AwayPatienceSeconds = 180;
        public const double QueuePatienceMultiplier = 2;

        public static readonly int[] ReceptionistTierPrices = { 100, 200, 400, 800 };
        public static readonly double[] ReceptionistProcessSeconds = { 30, 25, 20, 15 };

        // The counter's own level (CounterRules) caps the windows too.
        static readonly (int windows, int maxTier)[] ReceptionistLadder =
        {
            (1, 0), // F
            (2, 0), // E
            (2, 1), // D
            (3, 1), // C
            (3, 2), // B
            (3, 2), // A
            (3, 3), // S
        };

        readonly List<ReceptionistShift> receptionists = new List<ReceptionistShift>();

        public IReadOnlyList<ReceptionistShift> Receptionists => receptionists;
        public bool ReceptionistHired => receptionists.Count > 0;
        public int MaxWindows => Math.Min(ReceptionistLadder[(int)Rank].windows, CounterLevel);
        public int MaxReceptionistTier => ReceptionistLadder[(int)Rank].maxTier;

        public static int ReceptionistPrice(int tier)
        {
            if (tier < MinReceptionistTier || tier >= ReceptionistTierPrices.Length)
                throw new ArgumentOutOfRangeException(nameof(tier));
            return ReceptionistTierPrices[tier];
        }

        public static double ProcessSeconds(int tier)
        {
            if (tier < MinReceptionistTier || tier >= ReceptionistProcessSeconds.Length)
                throw new ArgumentOutOfRangeException(nameof(tier));
            return ReceptionistProcessSeconds[tier];
        }

        // Expected service seconds across active windows: slowest tier on shift divided by window count,
        // or CounterPatienceSeconds when only the Boss serves.
        public static double ExpectedCounterServiceSeconds(IReadOnlyList<ReceptionistShift> shifts, int maxWindows)
        {
            int active = shifts == null ? 0 : Math.Min(shifts.Count, Math.Max(0, maxWindows));
            if (active <= 0) return CounterPatienceSeconds;
            double slowest = 0;
            for (int i = 0; i < active; i++)
                slowest = Math.Max(slowest, ProcessSeconds(shifts[i].Tier));
            return slowest / active;
        }

        // Patience cap scaled to queue depth: max(CounterPatienceSeconds, QueuePatienceMultiplier * (queuedAhead + 1) * expectedServiceSeconds).
        public static double QueuePatienceCap(int queuedAhead, double expectedServiceSeconds)
        {
            int positions = Math.Max(0, queuedAhead) + 1;
            double expectedWait = positions * Math.Max(0, expectedServiceSeconds);
            return Math.Max(CounterPatienceSeconds, QueuePatienceMultiplier * expectedWait);
        }

        public double QueuePatienceCap(int queuedAhead, int windowCapacity) =>
            QueuePatienceCap(queuedAhead, ExpectedCounterServiceSeconds(receptionists, Math.Min(MaxWindows, windowCapacity)));

        public static Rank UnlockRankForReceptionistTier(int tier)
        {
            if (tier < MinReceptionistTier || tier > MaxReceptionistTierCap)
                throw new ArgumentOutOfRangeException(nameof(tier));
            for (int r = 0; r < ReceptionistLadder.Length; r++)
            {
                if (ReceptionistLadder[r].maxTier >= tier)
                    return (Rank)r;
            }
            return Rank.S;
        }

        public bool HireReceptionist(int tier, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (tier < MinReceptionistTier || tier > MaxReceptionistTierCap) return false;
            if (tier > MaxReceptionistTier || receptionists.Count >= MaxWindows) return false;
            int price = ReceptionistTierPrices[tier];
            if (Copper < price) return false;
            Copper -= price;
            receptionists.Add(new ReceptionistShift(tier, rng.Next(), ElapsedHours + ReceptionistShiftHours));
            return true;
        }

        // Early dismissal refunds nothing.
        public bool DismissReceptionist(int index)
        {
            if (index < 0 || index >= receptionists.Count) return false;
            receptionists.RemoveAt(index);
            return true;
        }

        // Of the next hours, those with somebody still at a window.
        double HoursOnDuty(double hours)
        {
            double most = 0;
            foreach (var r in receptionists) most = Math.Max(most, Math.Min(hours, r.ShiftEnd - ElapsedHours));
            return most;
        }

        public int ExpireReceptionists()
        {
            double now = ElapsedHours;
            int removed = 0;
            for (int i = receptionists.Count - 1; i >= 0; i--)
                if (now >= receptionists[i].ShiftEnd - 1e-9) { receptionists.RemoveAt(i); removed++; }
            return removed;
        }

        internal void RestoreReceptionist(ReceptionistShift shift) => receptionists.Add(shift);
    }
}
