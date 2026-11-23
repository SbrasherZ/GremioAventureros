using System;

namespace AdventurersGuild.Core
{
    // The Boss's experience (docs/borradores/enemigos.md §6, author's list of sources of 2026-11-23). Not Adventurer.ExperienceToLevelUp:
    // that is the provisional curve of the simulated NPCs and with it a goblin would give a whole level.
    public static class BossXp
    {
        // Experience to go from level n to n + 1: F (levels 1 to 14) 250 + 12 per level, E (from 16) 1500 + 25 per level (§6.3).
        public const int FirstLevelCost = 250, FirstLevelCostStep = 12;
        public const int FirstELevel = 16, FirstELevelCost = 1500, FirstELevelCostStep = 25;
        // shortcut: the Boss tops out at 15 (the end of F) until the rank promotion and the curve from D are decided.
        public const int MaxLevel = 15;

        // Contract or dungeon completed (§6.4, proposed there). shortcut: D and above pay like E until the curve from D exists.
        public const int ContractBonusF = 100, ContractBonusE = 250;
        // Small sources the author listed; the numbers are the stats chat's proposal, pending the author's confirmation.
        // No gathering or crafting by the Boss exists yet, so nothing calls these; they are the plug-in point.
        public const int PerResourceGathered = 2, PerItemCrafted = 5;

        public static int ToNextLevel(int level) =>
            level < FirstELevel
                ? FirstLevelCost + FirstLevelCostStep * (Math.Max(1, level) - 1)
                : FirstELevelCost + FirstELevelCostStep * (level - FirstELevel);

        public static int ContractBonus(Rank rank) => rank == Rank.F ? ContractBonusF : ContractBonusE;
    }
}
