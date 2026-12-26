using System;

namespace AdventurersGuild.Core
{
    public static class DungeonOverflowTuning
    {
        public const int MaxPressure = 100;
        // Per dungeon of rank E or above still on the board a day after it was posted, and the most a single dawn can add.
        public const int PressurePerLowDungeon = 4;
        public const int PressurePerHighDungeon = 8;
        public const int MaxDailyPressure = 14;
        // Taken away by clearing one, and by a dawn with none neglected.
        public const int ReliefPerLowDungeon = 5;
        public const int ReliefPerHighDungeon = 9;
        public const int QuietDawnRelief = 5;
        public const int FirstInvasionDay = 10; // never at the start of a game, however bad it goes
        public const int BreachReputationPenalty = -15;
        public const int BreachRepairCost = 300;
    }

    // Uncleared dungeons corrupt the land (OverflowPressure); at the top a horde stands at the gate (OverflowActive) until it is
    // fought or the next dawn, when it sacks the town. This is the only way an invasion starts.
    public static class DungeonOverflowRules
    {
        static bool Corrupts(Mission m) => m != null && m.IsDungeon && m.PostedDay > 0 && m.Rank >= Rank.E;

        public static void AdvanceDawn(Guild g)
        {
            if (g == null) return;
            if (g.OverflowActive)
            {
                EndInvasion(g);
                g.Earn(DungeonOverflowTuning.BreachReputationPenalty);
                g.Copper = Math.Max(0, g.Copper - DungeonOverflowTuning.BreachRepairCost);
                return;
            }
            int gain = 0;
            foreach (var m in g.Board)
                if (Corrupts(m) && m.PostedDay < g.Day && !g.Reserved.Contains(m))
                    gain += m.Rank >= Rank.D ? DungeonOverflowTuning.PressurePerHighDungeon : DungeonOverflowTuning.PressurePerLowDungeon;
            gain = gain > 0 ? Math.Min(gain, DungeonOverflowTuning.MaxDailyPressure) : -DungeonOverflowTuning.QuietDawnRelief;
            g.OverflowPressure = Math.Clamp(g.OverflowPressure + gain, 0, DungeonOverflowTuning.MaxPressure);
            g.OverflowActive = g.OverflowPressure >= DungeonOverflowTuning.MaxPressure && g.Day >= DungeonOverflowTuning.FirstInvasionDay;
        }

        public static void DungeonCleared(Guild g, Mission m)
        {
            if (g == null || g.OverflowActive || !Corrupts(m)) return;
            g.OverflowPressure = Math.Max(0, g.OverflowPressure
                - (m.Rank >= Rank.D ? DungeonOverflowTuning.ReliefPerHighDungeon : DungeonOverflowTuning.ReliefPerLowDungeon));
        }

        public static void EndInvasion(Guild g)
        {
            g.OverflowActive = false;
            g.OverflowPressure = 0;
            g.SecretInvasionPool = 0;
        }
    }
}
