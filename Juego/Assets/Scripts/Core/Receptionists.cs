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

        public static readonly int[] ReceptionistTierPrices = { 100, 200, 400, 800 };
        public static readonly double[] ReceptionistProcessSeconds = { 30, 25, 20, 15 };

        static readonly (int windows, int maxTier)[] ReceptionistLadder =
        {
            (1, 0), // F
            (2, 0), // E
            (2, 1), // D
            (3, 1), // C
            (3, 2), // B
            (4, 2), // A
            (4, 3), // S
        };

        readonly List<ReceptionistShift> receptionists = new List<ReceptionistShift>();

        public IReadOnlyList<ReceptionistShift> Receptionists => receptionists;
        public bool ReceptionistHired => receptionists.Count > 0;
        public int MaxWindows => ReceptionistLadder[(int)Rank].windows;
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

        public int ExpireReceptionists()
        {
            double now = ElapsedHours;
            return receptionists.RemoveAll(r => now >= r.ShiftEnd - 1e-9);
        }

        internal void RestoreReceptionist(ReceptionistShift shift) => receptionists.Add(shift);
    }
}
