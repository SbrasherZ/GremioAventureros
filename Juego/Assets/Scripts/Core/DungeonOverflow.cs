using System;

namespace AdventurersGuild.Core
{
    public static class DungeonOverflowTuning
    {
        public const int MaxPressure = 100;
        public const int PressurePerLowDungeon = 6;
        public const int PressurePerHighDungeon = 12;
        public const int InterceptReputation = 25;
        public const int ExpireReputationPenalty = -15;
        public const int ExpireRepairCost = 300;
        public const int InterceptCopperReward = 500;
    }

    public static class DungeonOverflowRules
    {
        public static void AdvanceDawn(Guild g)
        {
            if (g == null) return;
            if (g.OverflowActive)
            {
                g.OverflowActive = false;
                g.OverflowPressure = 0;
                g.Earn(DungeonOverflowTuning.ExpireReputationPenalty);
                g.Copper = Math.Max(0, g.Copper - DungeonOverflowTuning.ExpireRepairCost);
                return;
            }
            int gain = 0;
            for (int i = 0; i < g.Board.Count; i++)
            {
                var m = g.Board[i];
                if (m == null || !m.IsDungeon || m.PostedDay <= 0 || m.Rank < Rank.E) continue;
                gain += m.Rank >= Rank.D ? DungeonOverflowTuning.PressurePerHighDungeon : DungeonOverflowTuning.PressurePerLowDungeon;
            }
            if (gain <= 0)
                g.OverflowPressure = Math.Max(0, g.OverflowPressure - 5);
            else
                g.OverflowPressure = Math.Min(DungeonOverflowTuning.MaxPressure, g.OverflowPressure + gain);

            if (g.OverflowPressure >= DungeonOverflowTuning.MaxPressure)
                g.OverflowActive = true;
        }

        public static bool Intercept(Guild g)
        {
            if (g == null || !g.OverflowActive) return false;
            g.OverflowActive = false;
            g.OverflowPressure = 0;
            g.Earn(DungeonOverflowTuning.InterceptReputation);
            g.Copper += DungeonOverflowTuning.InterceptCopperReward;
            return true;
        }
    }
}
