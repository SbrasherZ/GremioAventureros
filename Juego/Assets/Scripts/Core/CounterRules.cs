using System;

namespace AdventurersGuild.Core
{
    // The guild's one counter (author, 2026-12-27): missions on the customer's left, the shop on the right. Each level adds a queue
    // of missions; a level asks for its guild rank and is paid from the till and the storeroom.
    public static class CounterRules
    {
        public const int MaxLevel = 3;

        public readonly struct Upgrade
        {
            public readonly Rank Rank;
            public readonly int Copper, Wood, Stone;
            public Upgrade(Rank rank, int copper, int wood, int stone) { Rank = rank; Copper = copper; Wood = wood; Stone = stone; }
        }

        // By level, from 1. Approved by the author on 2026-12-27.
        static readonly Upgrade[] Levels =
        {
            new Upgrade(Rank.F, 0, 0, 0),
            new Upgrade(Rank.E, 2000, 40, 0),
            new Upgrade(Rank.C, 8000, 80, 20),
        };

        public static Upgrade Of(int level) => Levels[Math.Clamp(level, 1, MaxLevel) - 1];

        // Guilds from before the counter had levels keep the queues their rank gave them.
        public static int LevelForRank(Rank rank)
        {
            int level = 1;
            while (level < MaxLevel && rank >= Of(level + 1).Rank) level++;
            return level;
        }
    }

    public partial class Guild
    {
        public int CounterLevel = 1; // 1..CounterRules.MaxLevel: as many reception windows

        public int CounterUpgradeCost => CounterLevel >= CounterRules.MaxLevel ? 0 : Kingdoms.ApplyBuildingCost(Kingdom, CounterRules.Of(CounterLevel + 1).Copper);

        public enum UpgradeLack { None, Maxed, Rank, Copper, Materials }

        public UpgradeLack CounterUpgradeLack()
        {
            if (CounterLevel >= CounterRules.MaxLevel) return UpgradeLack.Maxed;
            var next = CounterRules.Of(CounterLevel + 1);
            if (Rank < next.Rank) return UpgradeLack.Rank;
            if (Copper < CounterUpgradeCost) return UpgradeLack.Copper;
            return Held(WoodId) < next.Wood || Held(StoneId) < next.Stone ? UpgradeLack.Materials : UpgradeLack.None;
        }

        public bool UpgradeCounter()
        {
            if (CounterUpgradeLack() != UpgradeLack.None) return false;
            var next = CounterRules.Of(CounterLevel + 1);
            Copper -= CounterUpgradeCost;
            TakeStock(WoodId, next.Wood);
            TakeStock(StoneId, next.Stone);
            CounterLevel++;
            return true;
        }

        int Held(string id) => Stock.TryGetValue(id, out int n) ? n : 0;
    }
}
