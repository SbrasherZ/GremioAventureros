using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum GuildLicense
    {
        GourmetTavern,
        MasterAltar,
        RoyalForge,
        NobleAuctions,
        ArmoredVault,
        ImperialGuild,
    }

    public readonly struct GuildLicenseDef
    {
        public readonly GuildLicense License;
        public readonly int CopperCost;
        public readonly int MinReputation;
        public readonly string TitleEs;
        public readonly string TitleEn;
        public readonly string EffectEs;
        public readonly string EffectEn;

        public GuildLicenseDef(GuildLicense license, int copperCost, int minReputation,
            string titleEs, string titleEn, string effectEs, string effectEn)
        {
            License = license;
            CopperCost = copperCost;
            MinReputation = minReputation;
            TitleEs = titleEs;
            TitleEn = titleEn;
            EffectEs = effectEs;
            EffectEn = effectEn;
        }
    }

    public static class GuildLicenseCatalog
    {
        public const double AltarCopperFactor = 1.25, ImperialRewardFactor = 1.20;

        public static readonly IReadOnlyList<GuildLicenseDef> All = Array.AsReadOnly(new[]
        {
            new GuildLicenseDef(GuildLicense.GourmetTavern, 1500, 0,
                "Taberna Gourmet", "Gourmet Tavern",
                "+25 % al precio de los platos servidos", "+25% price of the dishes you serve"),
            new GuildLicenseDef(GuildLicense.MasterAltar, 3500, 15,
                "Altar Maestro", "Master Altar",
                "+25 % de monedas al purificar núcleos", "+25% copper from purifying Cores"),
            new GuildLicenseDef(GuildLicense.RoyalForge, 6000, 25,
                "Forja Real", "Royal Forge",
                "Es más fácil acertar los golpes en la forja (+15 %)", "Blows at the forge are easier to land (+15 %)"),
            new GuildLicenseDef(GuildLicense.NobleAuctions, 12000, 40,
                "Subastas Nobles", "Noble Auctions",
                "En las subastas ofrecen hasta 2,3 veces el precio inicial", "Bids at auctions reach 2.3 times the starting price"),
            new GuildLicenseDef(GuildLicense.ArmoredVault, 25000, 55,
                "Bóveda Blindada", "Armored Vault",
                "+25 % de defensa contra las invasiones", "+25% guild defense power during invasions"),
            new GuildLicenseDef(GuildLicense.ImperialGuild, 60000, 80,
                "Gremio Imperial", "Imperial Guild",
                "+20 % de monedas y reputación al vencer a una horda", "+20% copper & reputation for beating a horde"),
        });

        public static GuildLicenseDef Of(GuildLicense license)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].License == license) return All[i];
            return All[0];
        }
    }

    public partial class Guild
    {
        public readonly HashSet<GuildLicense> UnlockedLicenses = new HashSet<GuildLicense>();

        public bool HasLicense(GuildLicense license) => UnlockedLicenses.Contains(license);

        public bool CanBuyLicense(GuildLicense license)
        {
            if (HasLicense(license)) return false;
            var def = GuildLicenseCatalog.Of(license);
            return Copper >= def.CopperCost && Reputation >= def.MinReputation;
        }

        public bool TryBuyLicense(GuildLicense license)
        {
            if (!CanBuyLicense(license)) return false;
            var def = GuildLicenseCatalog.Of(license);
            Copper -= def.CopperCost;
            UnlockedLicenses.Add(license);
            return true;
        }
    }
}
