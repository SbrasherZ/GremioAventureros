using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum CoreTier { Common, Uncommon, Rare, Epic, Legendary, Mythic }
    public enum PartyCoreLootRule { DiceWithShards, PartySplitAuction, GuildClaim }

    public sealed class CorePurifyResult
    {
        public CoreTier Tier;
        public Rarity Rarity;
        public Weapon Weapon;
        public bool HasHiddenCurse;
        public int BonusCopper;
        public string MaterialId;
        public int MaterialUnits;
        public string DisplayTitle;
    }

    public static class CoreRules
    {
        public const string PurifierSealId = "sello_purificador";
        public const int PurifierSealPrice = 40;
        public const int PurifierSealManaHerbCost = 2;

        public const string CoreCommonId = "nucleo_comun";
        public const string CoreUncommonId = "nucleo_poco_comun";
        public const string CoreRareId = "nucleo_raro";
        public const string CoreEpicId = "nucleo_epico";
        public const string CoreLegendaryId = "nucleo_legendario";
        public const string CoreMythicId = "nucleo_mitico";

        public const string CoreShardId = "fragmento_nucleo";
        public const int ShardsPerCore = 3;

        public const string ShardCommonId = "fragmento_comun";
        public const string ShardUncommonId = "fragmento_poco_comun";
        public const string ShardRareId = "fragmento_raro";
        public const string ShardEpicId = "fragmento_epico";
        public const string ShardLegendaryId = "fragmento_legendario";
        public const string ShardMythicId = "fragmento_mitico";

        public static readonly IReadOnlyList<string> AllCoreIds = Array.AsReadOnly(new[]
        {
            CoreCommonId, CoreUncommonId, CoreRareId, CoreEpicId, CoreLegendaryId, CoreMythicId,
        });

        public static CoreTier TierForRank(Rank r) => r switch
        {
            Rank.F or Rank.E => CoreTier.Common,
            Rank.D => CoreTier.Uncommon,
            Rank.C => CoreTier.Rare,
            Rank.B => CoreTier.Epic,
            Rank.A => CoreTier.Legendary,
            _ => CoreTier.Mythic,
        };

        public static string IdForTier(CoreTier t) => t switch
        {
            CoreTier.Common => CoreCommonId,
            CoreTier.Uncommon => CoreUncommonId,
            CoreTier.Rare => CoreRareId,
            CoreTier.Epic => CoreEpicId,
            CoreTier.Legendary => CoreLegendaryId,
            _ => CoreMythicId,
        };

        public static string ShardIdForTier(CoreTier t) => t switch
        {
            CoreTier.Common => ShardCommonId,
            CoreTier.Uncommon => ShardUncommonId,
            CoreTier.Rare => ShardRareId,
            CoreTier.Epic => ShardEpicId,
            CoreTier.Legendary => ShardLegendaryId,
            _ => ShardMythicId,
        };

        public static bool CanFuseShards(int shardCount) => shardCount >= ShardsPerCore;

        public static string IdForRank(Rank r) => IdForTier(TierForRank(r));

        public static CoreTier? TierOfId(string id) => id switch
        {
            CoreCommonId => CoreTier.Common,
            CoreUncommonId => CoreTier.Uncommon,
            CoreRareId => CoreTier.Rare,
            CoreEpicId => CoreTier.Epic,
            CoreLegendaryId => CoreTier.Legendary,
            CoreMythicId => CoreTier.Mythic,
            _ => null,
        };

        public static string DisplayName(CoreTier t, bool english = false) => t switch
        {
            CoreTier.Common => english ? "Common Core (F–E)" : "Núcleo Común (F–E)",
            CoreTier.Uncommon => english ? "Uncommon Core (D)" : "Núcleo Poco Común (D)",
            CoreTier.Rare => english ? "Rare Core (C)" : "Núcleo Raro (C)",
            CoreTier.Epic => english ? "Epic Core (B)" : "Núcleo Épico (B)",
            CoreTier.Legendary => english ? "Legendary Core (A)" : "Núcleo Legendario (A)",
            _ => english ? "Mythic Core (S)" : "Núcleo Mítico (S)",
        };

        public static string ShardDisplayName(CoreTier t, bool english = false) => t switch
        {
            CoreTier.Common => english ? "Common Core Shard" : "Fragmento Común",
            CoreTier.Uncommon => english ? "Uncommon Core Shard" : "Fragmento Poco Común",
            CoreTier.Rare => english ? "Rare Core Shard" : "Fragmento Raro",
            CoreTier.Epic => english ? "Epic Core Shard" : "Fragmento Épico",
            CoreTier.Legendary => english ? "Legendary Core Shard" : "Fragmento Legendario",
            _ => english ? "Mythic Core Shard" : "Fragmento Mítico",
        };

        // Cross-tier probabilistic core drop based on dungeon rank (so Rank E can roll Uncommon, Rank D can roll Common/Uncommon/Rare, etc.).
        public static CoreTier RollTierForRank(Rank rank, Random rng)
        {
            double r = rng?.NextDouble() ?? 0.5;
            return rank switch
            {
                Rank.F => r < 0.80 ? CoreTier.Common : r < 0.98 ? CoreTier.Uncommon : CoreTier.Rare,
                Rank.E => r < 0.60 ? CoreTier.Common : r < 0.94 ? CoreTier.Uncommon : CoreTier.Rare,
                Rank.D => r < 0.22 ? CoreTier.Common : r < 0.84 ? CoreTier.Uncommon : r < 0.98 ? CoreTier.Rare : CoreTier.Epic,
                Rank.C => r < 0.18 ? CoreTier.Uncommon : r < 0.78 ? CoreTier.Rare : r < 0.97 ? CoreTier.Epic : CoreTier.Legendary,
                Rank.B => r < 0.16 ? CoreTier.Rare : r < 0.74 ? CoreTier.Epic : r < 0.96 ? CoreTier.Legendary : CoreTier.Mythic,
                Rank.A => r < 0.14 ? CoreTier.Epic : r < 0.72 ? CoreTier.Legendary : CoreTier.Mythic,
                _ => r < 0.35 ? CoreTier.Legendary : CoreTier.Mythic,
            };
        }

        // Legacy/alternative party resolution helpers (default dungeon flow now shatters the core so every member gets 1 shard).
        public static (int winnerIndex, int shardsEachLoser) ResolvePartyDiceRoll(int partyCount, Random rng)
        {
            if (partyCount <= 1) return (0, 0);
            int winner = (rng ?? new Random()).Next(partyCount);
            return (winner, 1);
        }

        public static int ResolvePartyAuctionSplit(int winningBidCopper, int partyCount)
        {
            if (partyCount <= 1 || winningBidCopper <= 0) return 0;
            return winningBidCopper / (partyCount - 1);
        }

        // Safe Crown sell price when players/adventurers don't purify the core.
        public static int CrownSellPrice(CoreTier t) => t switch
        {
            CoreTier.Common => 60,
            CoreTier.Uncommon => 140,
            CoreTier.Rare => 320,
            CoreTier.Epic => 650,
            CoreTier.Legendary => 1300,
            _ => 2500,
        };

        // Meaningful economic sink: fee charged by a guild that owns a Purification Altar.
        public static int GuildServiceFee(CoreTier t) => t switch
        {
            CoreTier.Common => 120,
            CoreTier.Uncommon => 280,
            CoreTier.Rare => 600,
            CoreTier.Epic => 1200,
            CoreTier.Legendary => 2400,
            _ => 5000,
        };

        public static Rarity RollRarity(CoreTier tier, Random rng)
        {
            double r = rng.NextDouble();
            return tier switch
            {
                CoreTier.Common => r < 0.65 ? Rarity.Common : r < 0.94 ? Rarity.Uncommon : Rarity.Rare,
                CoreTier.Uncommon => r < 0.25 ? Rarity.Common : r < 0.78 ? Rarity.Uncommon : r < 0.97 ? Rarity.Rare : Rarity.Epic,
                CoreTier.Rare => r < 0.22 ? Rarity.Uncommon : r < 0.76 ? Rarity.Rare : r < 0.96 ? Rarity.Epic : Rarity.Legendary,
                CoreTier.Epic => r < 0.20 ? Rarity.Rare : r < 0.74 ? Rarity.Epic : r < 0.96 ? Rarity.Legendary : Rarity.Mythic,
                CoreTier.Legendary => r < 0.22 ? Rarity.Epic : r < 0.76 ? Rarity.Legendary : Rarity.Mythic,
                _ => r < 0.45 ? Rarity.Legendary : Rarity.Mythic,
            };
        }

        // Purifies a sealed dungeon core into gacha loot: an unappraised weapon (passives/curses already active!) + bonus copper/mats.
        public static CorePurifyResult Purify(CoreTier tier, Random rng, int seed)
        {
            var r = rng ?? new Random(seed);
            var rarity = RollRarity(tier, r);
            var families = (WeaponFamily[])Enum.GetValues(typeof(WeaponFamily));
            var family = families[r.Next(families.Length)];
            var weapon = WeaponGenerator.Generate(family, seed, r.Next(), rarity);
            if (weapon != null)
            {
                // Always starts unappraised so the Appraiser job stays valuable!
                weapon.AppraisedValue = null;
            }
            bool cursed = rarity >= Rarity.Uncommon && r.NextDouble() < (tier == CoreTier.Mythic ? 0.25 : 0.12);
            int bonusCopper = (int)(CrownSellPrice(tier) * (0.25 + r.NextDouble() * 0.45));
            return new CorePurifyResult
            {
                Tier = tier,
                Rarity = rarity,
                Weapon = weapon,
                HasHiddenCurse = cursed,
                BonusCopper = bonusCopper,
                MaterialId = tier >= CoreTier.Rare ? "lingote_viejo" : "mineral_hierro",
                MaterialUnits = tier >= CoreTier.Rare ? 3 : 2,
                DisplayTitle = weapon != null ? $"{rarity} · {weapon.Family}" : $"{rarity}",
            };
        }

        public static bool CanCraftPurifierSeal(Guild g)
        {
            if (g == null) return false;
            return g.PlayerMainJobLevel(MainJob.Alchemist) > 0 && g.Copper >= 15;
        }

        public static bool CraftPurifierSeal(Guild g, int extraUnits = 0)
        {
            if (!CanCraftPurifierSeal(g)) return false;
            g.Copper -= 15;
            g.PlayerGear.AddResource(PurifierSealId, 1 + Math.Max(0, extraUnits));
            g.GainPlayerMainJobExperience(MainJob.Alchemist, 18);
            return true;
        }
    }
}
