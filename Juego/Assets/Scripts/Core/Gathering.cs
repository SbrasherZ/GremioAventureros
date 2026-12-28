using System;

namespace AdventurersGuild.Core
{
    // Secondary jobs, stored by index in saves: append only.
    public enum GatherJob { Miner, Woodcutter, Skinner, Herbalist, Farmer, Hunter, Fisher }

    public static class GatherTuning
    {
        public const int JobCount = 7;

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

        // Gathering experience per successfully mined vein cell by ore tier.
        public const int CoalOreXp = 4;
        public const int CopperOreXp = 5;
        public const int IronOreXp = 8;

        // Secondary job experience per unit dealt to an adventurer in Guild.HandIn.
        public const int XpPerHauledUnit = 2;

        // Linear gathering level curve (level 1 -> 2 costs XpFirstLevel, each subsequent level adds XpLevelStep).
        // Total 1 -> 100 is 21,384 XP (~8 hours of mining across levels as MineSeconds speeds up from 12 s to 5 s).
        public const int XpFirstLevel = 20;
        public const int XpLevelStep = 4;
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

        public static float OreChanceBonus(int gatheringLevel) =>
            (float)(GatherTuning.OreChanceBonusAtMax * LevelShare(gatheringLevel));

        public static float ExtraOreChance(int gatheringLevel) =>
            (float)(GatherTuning.ExtraOreChanceAtMax * LevelShare(gatheringLevel));

        public static int XpForOre(CaveOre ore) => ore switch
        {
            CaveOre.Copper => GatherTuning.CopperOreXp,
            CaveOre.Coal => GatherTuning.CoalOreXp,
            CaveOre.Iron => GatherTuning.IronOreXp,
            _ => 0,
        };

        // Maps a hauled resource id to the secondary job that gains experience for it, or null when none applies.
        public static GatherJob? JobForResource(string resourceId) => resourceId switch
        {
            "madera_roble" => GatherJob.Woodcutter,
            "piedra" or "carbon" or "mineral_cobre" or "mineral_hierro" => GatherJob.Miner,
            "piel_lobo" or "piel_oso" or "cuero" or "lana" or "escama_pantano" or "escama_guiverno" => GatherJob.Skinner,
            "hierbas" or "hierba_cienaga" or "flor_lunar" => GatherJob.Herbalist,
            Guild.FlaxId => GatherJob.Farmer,
            _ => null,
        };

        // Experience required to advance from level to level + 1; 0 at or above GatherTuning.MaxLevel.
        public static int ExperienceToNextLevel(int level)
        {
            if (level >= GatherTuning.MaxLevel) return 0;
            int clamped = level < GatherTuning.MinLevel ? GatherTuning.MinLevel : level;
            return GatherTuning.XpFirstLevel + GatherTuning.XpLevelStep * (clamped - GatherTuning.MinLevel);
        }

        // Cumulative experience required to reach level (0 at MinLevel, MaxExperience at MaxLevel).
        public static int ExperienceForLevel(int level)
        {
            int clamped = level < GatherTuning.MinLevel
                ? GatherTuning.MinLevel
                : level > GatherTuning.MaxLevel
                    ? GatherTuning.MaxLevel
                    : level;
            int steps = clamped - GatherTuning.MinLevel;
            return steps * GatherTuning.XpFirstLevel + GatherTuning.XpLevelStep * steps * (steps - 1) / 2;
        }

        public static int MaxExperience => ExperienceForLevel(GatherTuning.MaxLevel);

        public static int LevelFromExperience(int totalExperience)
        {
            if (totalExperience <= 0) return GatherTuning.MinLevel;
            if (totalExperience >= MaxExperience) return GatherTuning.MaxLevel;
            int level = GatherTuning.MinLevel;
            int remaining = totalExperience;
            while (level < GatherTuning.MaxLevel)
            {
                int need = ExperienceToNextLevel(level);
                if (remaining < need) break;
                remaining -= need;
                level++;
            }
            return level;
        }

        public static (int level, int current, int toNext) ProgressFromExperience(int totalExperience)
        {
            int clamped = totalExperience <= 0 ? 0 : totalExperience >= MaxExperience ? MaxExperience : totalExperience;
            int level = LevelFromExperience(clamped);
            if (level >= GatherTuning.MaxLevel) return (GatherTuning.MaxLevel, 0, 0);
            int into = clamped - ExperienceForLevel(level);
            return (level, into, ExperienceToNextLevel(level));
        }

        // One rng.NextDouble() per drop roll (plus one for the extra ore unit when ore dropped); if both rolls miss,
        // gives FallbackStoneUnits of Guild.StoneId. The gathering level raises the ore chance and the extra-unit chance;
        // the kingdom modifies the resulting ore chance (Marhold higher, Selvarda lower).
        public static MineDrop RollDrop(CaveVein vein, Random rng, int gatheringLevel = GatherTuning.MinLevel, KingdomId kingdom = KingdomId.None)
        {
            if (vein == null) throw new ArgumentNullException(nameof(vein));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (vein.Ore == CaveOre.None) return default;

            string oreId = !string.IsNullOrEmpty(vein.ResourceId)
                ? vein.ResourceId
                : CaveGenerator.ResourceIdFor(vein.Ore);

            float share = LevelShare(gatheringLevel);
            double oreChance = Kingdoms.ApplyOreChance(kingdom, GatherTuning.OreDropChance + GatherTuning.OreChanceBonusAtMax * share);
            int oreUnits = rng.NextDouble() < oreChance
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

        public static bool TryMineCell(CaveVein vein, int x, int z, Random rng, out MineDrop drop, int gatheringLevel = GatherTuning.MinLevel, KingdomId kingdom = KingdomId.None)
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
            drop = RollDrop(vein, rng, gatheringLevel, kingdom);
            return true;
        }

        public static bool TryMineCell(CaveVein vein, int cellIndex, Random rng, out MineDrop drop, int gatheringLevel = GatherTuning.MinLevel, KingdomId kingdom = KingdomId.None)
        {
            drop = default;
            if (vein == null || cellIndex < 0 || cellIndex >= vein.Cells.Count) return false;
            var (x, z) = vein.Cells[cellIndex];
            return TryMineCell(vein, x, z, rng, out drop, gatheringLevel, kingdom);
        }
    }

    // While E is held on a vein or a trunk, a mark runs along a strip, once every other swing: a click as it crosses the gold
    // counts for a stretch of the work. Not clicking costs nothing; one try per run of the mark.
    public sealed class SwingRhythm
    {
        public const float Gold = 0.70f;
        public const float PerfectShare = 0.09f, GoodShare = 0.05f; // of the whole work

        // The margins at each side of the gold, as wide as the gathering level allows.
        public float PerfectHalf { get; private set; }
        public float GoodHalf { get; private set; }
        public float Phase { get; private set; } // of the mark along the strip, 0 to 1
        public bool Tried { get; private set; }
        public HitGrade Last { get; private set; }
        public float SinceLast { get; private set; } = 99f; // seconds since the last try

        public SwingRhythm(int level = 1) => Restart(level);

        public void Restart(int level = 1)
        {
            Phase = 0f;
            Tried = false;
            SinceLast = 99f;
            PerfectHalf = MinigameQualityRules.Margin(level, 0.022f, 0.060f);
            GoodHalf = MinigameQualityRules.Margin(level, 0.060f, 0.130f);
        }

        public HitGrade GradeAt(float phase)
        {
            float d = Math.Abs(phase - Gold);
            return d <= PerfectHalf ? HitGrade.Perfect : d <= GoodHalf ? HitGrade.Good : HitGrade.Miss;
        }

        // The share of the work a click gains now.
        public float Tick(float dt, float period, bool click)
        {
            SinceLast += dt;
            Phase += dt / Math.Max(0.1f, period);
            if (Phase >= 1f) { Phase -= (float)Math.Floor(Phase); Tried = false; }
            if (!click || Tried) return 0f;
            Tried = true;
            SinceLast = 0f;
            Last = GradeAt(Phase);
            return Last == HitGrade.Perfect ? PerfectShare : Last == HitGrade.Good ? GoodShare : 0f;
        }
    }
}
