using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum CoreTier { Common, Uncommon, Rare, Epic, Legendary, Abyssal }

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
        public const string CoreAbyssalId = "nucleo_abisal";

        public static readonly IReadOnlyList<string> AllCoreIds = Array.AsReadOnly(new[]
        {
            CoreCommonId, CoreUncommonId, CoreRareId, CoreEpicId, CoreLegendaryId, CoreAbyssalId,
        });

        public static CoreTier TierForRank(Rank r) => r switch
        {
            Rank.F or Rank.E => CoreTier.Common,
            Rank.D => CoreTier.Uncommon,
            Rank.C => CoreTier.Rare,
            Rank.B => CoreTier.Epic,
            Rank.A => CoreTier.Legendary,
            _ => CoreTier.Abyssal,
        };

        public static string IdForTier(CoreTier t) => t switch
        {
            CoreTier.Common => CoreCommonId,
            CoreTier.Uncommon => CoreUncommonId,
            CoreTier.Rare => CoreRareId,
            CoreTier.Epic => CoreEpicId,
            CoreTier.Legendary => CoreLegendaryId,
            _ => CoreAbyssalId,
        };

        public static string IdForRank(Rank r) => IdForTier(TierForRank(r));

        public static CoreTier? TierOfId(string id) => id switch
        {
            CoreCommonId => CoreTier.Common,
            CoreUncommonId => CoreTier.Uncommon,
            CoreRareId => CoreTier.Rare,
            CoreEpicId => CoreTier.Epic,
            CoreLegendaryId => CoreTier.Legendary,
            CoreAbyssalId => CoreTier.Abyssal,
            _ => null,
        };

        public static string DisplayName(CoreTier t, bool english = false) => t switch
        {
            CoreTier.Common => english ? "Common Core (F–E)" : "Núcleo Común (F–E)",
            CoreTier.Uncommon => english ? "Uncommon Core (D)" : "Núcleo Poco Común (D)",
            CoreTier.Rare => english ? "Rare Core (C)" : "Núcleo Raro (C)",
            CoreTier.Epic => english ? "Epic Core (B)" : "Núcleo Épico (B)",
            CoreTier.Legendary => english ? "Legendary Core (A)" : "Núcleo Legendario (A)",
            _ => english ? "Abyssal Core (S)" : "Núcleo Abisal (S)",
        };

        // Safe Crown sell price when players/adventurers don't purify the core.
        public static int CrownSellPrice(CoreTier t) => t switch
        {
            CoreTier.Common => 35,
            CoreTier.Uncommon => 80,
            CoreTier.Rare => 160,
            CoreTier.Epic => 320,
            CoreTier.Legendary => 600,
            _ => 1100,
        };

        // Fee charged by a guild that owns a Purification Altar.
        public static int GuildServiceFee(CoreTier t) => t switch
        {
            CoreTier.Common => 25,
            CoreTier.Uncommon => 50,
            CoreTier.Rare => 100,
            CoreTier.Epic => 180,
            CoreTier.Legendary => 320,
            _ => 550,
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
            bool cursed = rarity >= Rarity.Uncommon && r.NextDouble() < (tier == CoreTier.Abyssal ? 0.25 : 0.12);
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
