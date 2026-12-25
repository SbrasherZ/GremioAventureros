using System;

namespace AdventurersGuild.Core
{
    // Experience rules for every character (the Boss and guild adventurers; docs/borradores/enemigos.md §6, author decision 2026-11-24).
    public static class BossXp
    {
        // Experience to go from level n to n + 1: F (levels 1 to 15) 565 + 43 per level (1 F dungeon at 1, ~2 at 14),
        // E (from 16) 1500 + 115 per level (1 E dungeon at 16, ~2 at 29).
        public const int FirstLevelCost = 565, FirstLevelCostStep = 43;
        public const int FirstELevel = 16, FirstELevelCost = 1500, FirstELevelCostStep = 115;
        // The beta's top level for everyone (Boss, NPCs, players and viewers); the Boss goes past 15 with no ascension mission.
        public const int MaxLevel = 20;
        public const double KillFactor = 1.2; // × what each enemy gives (EnemySpec.XpFor)

        // Contract or dungeon completed (§6.4, proposed there). shortcut: D and above pay like E until the curve from D exists.
        public const int ContractBonusF = 100, ContractBonusE = 250;
        // Simulated missions without the Boss award a whole dungeon's experience so NPCs keep pace (docs/borradores/enemigos.md §6.4).
        // Scaled proportionally across ranks (F->E ~2.67x, then 2x per rank) matching ToNextLevel.
        public const int MissionExperienceF = 750, MissionExperienceE = 2000;
        // Small sources by rarity (Common..Mythic): almost nothing so experience centres on fighting enemies.
        // No gathering or crafting by the Boss exists yet, so nothing calls these; they are the plug-in point.
        static readonly int[] GatheredByRarity = { 1, 2, 4, 8, 15, 30 };
        static readonly int[] CraftedByRarity = { 5, 10, 20, 40, 80, 150 };

        // shortcut: provisional curve from D (each rank doubles E), replace when enemigos.md designs D and above.
        public static int ToNextLevel(int level)
        {
            int lv = Math.Max(1, level);
            if (lv < FirstELevel) return FirstLevelCost + FirstLevelCostStep * (lv - 1);
            int tier = Math.Min((lv - 1) / Adventurer.LevelsPerTier, (int)Rank.S);
            int scale = 1 << (tier - 1);
            int tierStart = Adventurer.MinLevel((Rank)tier);
            return FirstELevelCost * scale + FirstELevelCostStep * scale * (lv - tierStart);
        }

        public static int ContractBonus(Rank rank) => rank == Rank.F ? ContractBonusF : ContractBonusE;

        public static int Gathered(Rarity rarity) =>
            GatheredByRarity[Math.Clamp((int)rarity, 0, GatheredByRarity.Length - 1)];

        public static int Crafted(Rarity rarity) =>
            CraftedByRarity[Math.Clamp((int)rarity, 0, CraftedByRarity.Length - 1)];

        // shortcut: provisional curve from D (each rank doubles E), replace when enemigos.md designs D and above.
        public static int MissionExperience(Rank rank) =>
            rank <= Rank.F ? MissionExperienceF : MissionExperienceE * (1 << ((int)rank - (int)Rank.E));
    }
}
