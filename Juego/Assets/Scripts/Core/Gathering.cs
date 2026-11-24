using System;

namespace AdventurersGuild.Core
{
    public static class GatherTuning
    {
        // Slow on purpose (author, 2026-11-24): a vein takes 10 to 15 s at the start; the gathering level only shortens it
        // and raises the yield, it never unlocks anything.
        public const float MineSeconds = 12f;        // seconds holding E to mine one vein cell at gathering level 1
        public const float MineSecondsAtMax = 5f;    // seconds holding E to mine one vein cell at gathering level 100
        public const int MinLevel = 1;
        public const int MaxLevel = 100;

        public const double OreDropChance = 0.75;    // probability a mined vein cell yields ore
        public const int OreMin = 1;
        public const int OreMax = 3;

        public const double RockDropChance = 0.60;   // probability a mined vein cell also yields stone
        public const int RockMin = 1;
        public const int RockMax = 2;

        public const int FallbackStoneUnits = 1;     // guaranteed stone when both rolls miss so a swing is never empty

        // Gathering level 100 adds these to the base rates (linear from level 1): a better chance of ore and of one extra unit.
        public const double OreChanceBonusAtMax = 0.20;
        public const double ExtraOreChanceAtMax = 0.50;
    }

    public readonly struct MineDrop
    {
        public readonly string OreResourceId;
        public readonly int OreUnits;
        public readonly string StoneResourceId;
        public readonly int StoneUnits;

        public int TotalUnits => OreUnits + StoneUnits;
        public bool IsEmpty => TotalUnits <= 0;

        public MineDrop(string oreResourceId, int oreUnits, string stoneResourceId, int stoneUnits)
        {
            OreResourceId = oreUnits > 0 ? oreResourceId : null;
            OreUnits = oreUnits > 0 ? oreUnits : 0;
            StoneResourceId = stoneUnits > 0 ? stoneResourceId : null;
            StoneUnits = stoneUnits > 0 ? stoneUnits : 0;
        }
    }

    // Pure Unity-free rules for mining cave ore veins. Randomness is injected so tests are deterministic.
    public static class GatheringRules
    {
        // 0 at gathering level 1, 1 at level 100.
        static float LevelShare(int gatheringLevel)
        {
            int level = gatheringLevel < GatherTuning.MinLevel
                ? GatherTuning.MinLevel
                : gatheringLevel > GatherTuning.MaxLevel
                    ? GatherTuning.MaxLevel
                    : gatheringLevel;
            return (float)(level - GatherTuning.MinLevel) / (GatherTuning.MaxLevel - GatherTuning.MinLevel);
        }

        public static float MineSeconds(int gatheringLevel) =>
            GatherTuning.MineSeconds + (GatherTuning.MineSecondsAtMax - GatherTuning.MineSeconds) * LevelShare(gatheringLevel);

        // One rng.NextDouble() per drop roll (plus one for the extra ore unit when ore dropped); if both rolls miss,
        // gives FallbackStoneUnits of Guild.StoneId. The gathering level raises the ore chance and the extra-unit chance.
        public static MineDrop RollDrop(CaveVein vein, Random rng, int gatheringLevel = GatherTuning.MinLevel)
        {
            if (vein == null) throw new ArgumentNullException(nameof(vein));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (vein.Ore == CaveOre.None) return default;

            string oreId = !string.IsNullOrEmpty(vein.ResourceId)
                ? vein.ResourceId
                : CaveGenerator.ResourceIdFor(vein.Ore);

            float share = LevelShare(gatheringLevel);
            int oreUnits = rng.NextDouble() < GatherTuning.OreDropChance + GatherTuning.OreChanceBonusAtMax * share
                ? rng.Next(GatherTuning.OreMin, GatherTuning.OreMax + 1)
                : 0;
            if (oreUnits > 0 && rng.NextDouble() < GatherTuning.ExtraOreChanceAtMax * share) oreUnits++;
            int stoneUnits = rng.NextDouble() < GatherTuning.RockDropChance
                ? rng.Next(GatherTuning.RockMin, GatherTuning.RockMax + 1)
                : 0;

            if (oreUnits == 0 && stoneUnits == 0)
                stoneUnits = GatherTuning.FallbackStoneUnits;

            return new MineDrop(
                oreUnits > 0 ? oreId : null,
                oreUnits,
                stoneUnits > 0 ? Guild.StoneId : null,
                stoneUnits);
        }

        public static bool TryMineCell(CaveVein vein, int x, int z, Random rng, out MineDrop drop, int gatheringLevel = GatherTuning.MinLevel)
        {
            drop = default;
            if (vein == null || rng == null || vein.Ore == CaveOre.None) return false;

            bool inVein = false;
            for (int i = 0; i < vein.Cells.Count; i++)
            {
                if (vein.Cells[i].X == x && vein.Cells[i].Z == z)
                {
                    inVein = true;
                    break;
                }
            }
            if (!inVein || vein.IsCellMined(x, z)) return false;

            vein.MinedCells.Add((x, z));
            drop = RollDrop(vein, rng, gatheringLevel);
            return true;
        }

        public static bool TryMineCell(CaveVein vein, int cellIndex, Random rng, out MineDrop drop, int gatheringLevel = GatherTuning.MinLevel)
        {
            drop = default;
            if (vein == null || cellIndex < 0 || cellIndex >= vein.Cells.Count) return false;
            var (x, z) = vein.Cells[cellIndex];
            return TryMineCell(vein, x, z, rng, out drop, gatheringLevel);
        }
    }
}
