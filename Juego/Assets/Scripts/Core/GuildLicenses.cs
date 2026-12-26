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
        public static readonly IReadOnlyList<GuildLicenseDef> All = Array.AsReadOnly(new[]
        {
            new GuildLicenseDef(GuildLicense.GourmetTavern, 1500, 0,
                "Taberna Gourmet", "Gourmet Tavern",
                "+25% duración de buffs de comida elaborada", "+25% elaborated food buff duration"),
            new GuildLicenseDef(GuildLicense.MasterAltar, 3500, 15,
                "Altar Maestro", "Master Altar",
                "+25% ingresos por purificación de Núcleos", "+25% Core purification service revenue"),
            new GuildLicenseDef(GuildLicense.RoyalForge, 6000, 25,
                "Forja Real", "Royal Forge",
                "+15% ancho de bandas Dorada y Azul en Herrería", "+15% Gold & Blue ring width in Blacksmithing"),
            new GuildLicenseDef(GuildLicense.NobleAuctions, 12000, 40,
                "Subastas Nobles", "Noble Auctions",
                "Los NPCs pujan hasta 2.3x en subastas en vivo", "NPCs bid up to 2.3x in live auctions"),
            new GuildLicenseDef(GuildLicense.ArmoredVault, 25000, 55,
                "Bóveda Blindada", "Armored Vault",
                "+25% defensa del gremio en invasiones", "+25% guild defense power during invasions"),
            new GuildLicenseDef(GuildLicense.ImperialGuild, 60000, 80,
                "Gremio Imperial", "Imperial Guild",
                "+20% cobre y reputación en todos los eventos", "+20% copper & reputation across all events"),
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
