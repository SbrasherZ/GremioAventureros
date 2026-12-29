using System;

namespace AdventurersGuild.Core
{
    public static class DungeonOverflowTuning
    {
        public const int MaxPressure = 100;
        // What each dungeon still on the board a day after it was posted adds, by rank F..S; clearing one takes the same away
        // (approved by the author, 2026-12-27). And the most a single dawn can add.
        static readonly int[] PressureByRank = { 1, 2, 4, 7, 11, 16, 22 };
        public static int Pressure(Rank rank) => PressureByRank[Math.Clamp((int)rank, 0, PressureByRank.Length - 1)];
        public const int MaxDailyPressure = 25;
        // Taken away by a dawn with none neglected.
        public const int QuietDawnRelief = 5;
        public const int FirstInvasionDay = 10; // never at the start of a game, however bad it goes
        public const int BreachReputationPenalty = -15;
        public const int BreachRepairCost = 300;
    }

    // Uncleared dungeons corrupt the land (OverflowPressure); at the top a horde stands at the gate (OverflowActive) until it is
    // fought or the next dawn, when it sacks the town. This is the only way an invasion starts.
    public static class DungeonOverflowRules
    {
        static bool Corrupts(Mission m) => m != null && m.IsDungeon && m.PostedDay > 0;

        // Left on the board since before today: it adds to the corruption at dawn, and its enemies come in the siege.
        public static bool Corrupting(Guild g, Mission m) => Corrupts(m) && m.PostedDay < g.Day && !g.Reserved.Contains(m);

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
                if (Corrupting(g, m))
                    gain += DungeonOverflowTuning.Pressure(m.Rank);
            gain = gain > 0 ? Math.Min(gain, DungeonOverflowTuning.MaxDailyPressure) : -DungeonOverflowTuning.QuietDawnRelief;
            g.OverflowPressure = Math.Clamp(g.OverflowPressure + gain, 0, DungeonOverflowTuning.MaxPressure);
            g.OverflowActive = g.OverflowPressure >= DungeonOverflowTuning.MaxPressure && g.Day >= DungeonOverflowTuning.FirstInvasionDay;
        }

        public static void DungeonCleared(Guild g, Mission m)
        {
            if (g == null || g.OverflowActive || !Corrupts(m)) return;
            g.OverflowPressure = Math.Max(0, g.OverflowPressure - DungeonOverflowTuning.Pressure(m.Rank));
        }

        public static void EndInvasion(Guild g)
        {
            g.OverflowActive = false;
            g.OverflowPressure = 0;
            g.SecretInvasionPool = 0;
        }
    }
}
