using System;

namespace AdventurersGuild.Core
{
    public sealed class DungeonKeyState
    {
        public const string BossKeyId = "llave_jefe";

        public bool HasBossKey { get; private set; }
        public bool LockedChestOpened { get; private set; }

        public void Reset()
        {
            HasBossKey = false;
            LockedChestOpened = false;
        }

        public bool GrantKey()
        {
            if (HasBossKey) return false;
            HasBossKey = true;
            return true;
        }

        public (bool unlocked, Weapon loot, int bonusCopper, CoreTier shardTier) TryUnlockChest(Rank rank, Random rng, int seed)
        {
            if (!HasBossKey || LockedChestOpened) return (false, null, 0, CoreTier.Common);
            LockedChestOpened = true;
            var r = rng ?? new Random(seed);
            var shardTier = CoreRules.RollTierForRank(rank, r);
            Rarity rarity = shardTier switch
            {
                CoreTier.Mythic => Rarity.Mythic,
                CoreTier.Legendary => Rarity.Legendary,
                CoreTier.Epic => Rarity.Epic,
                _ => Rarity.Rare,
            };
            var families = (WeaponFamily[])Enum.GetValues(typeof(WeaponFamily));
            var weapon = WeaponGenerator.Generate(families[r.Next(families.Length)], seed, r.Next(), rarity);
            if (weapon != null) weapon.AppraisedValue = null; // keeps Appraiser relevant!
            int bonusCopper = Math.Max(80, CoreRules.CrownSellPrice(shardTier));
            return (true, weapon, bonusCopper, shardTier);
        }
    }
}
