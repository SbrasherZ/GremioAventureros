using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Only append new values to preserve saved enum indices (0..4 unchanged).
    public enum GuildPetKind
    {
        None,
        AzureSlime,
        EmberFox,
        ArcaneOwl,
        BabyDragon,
        TavernDog,
        GuildCat,
        WolfPup,
        ForestFox,
        GriffinChick,
    }

    public sealed class GuildPetSpec
    {
        public GuildPetKind Kind;
        public Rarity Tier;
        public string NameEs;
        public string NameEn;
        public int CostCopper;
        public int MinReputation;
        public float ExpBonus;
        public float CopperBonus;
        public float ManaRegenBonus;
        public float CritBonus;
        public int InvasionPowerBonus;

        // What the shop says, written from the numbers so that it cannot promise anything else.
        public string Aura(bool english)
        {
            var parts = new List<string>();
            void Add(float share, string es, string en) { if (share > 0f) parts.Add($"+{Math.Round(share * 100)}% {(english ? en : es)}"); }
            Add(ExpBonus, "EXP de combate", "combat XP");
            Add(CopperBonus, "cobre en salidas", "copper on outings");
            Add(ManaRegenBonus, "regeneración de maná", "mana regen");
            Add(CritBonus, "crítico", "crit");
            if (InvasionPowerBonus > 0) parts.Add($"+{InvasionPowerBonus} {(english ? "defence against hordes" : "defensa contra hordas")}");
            return string.Join(", ", parts);
        }
    }

    public sealed partial class Guild
    {
        public GuildPetKind ActivePet = GuildPetKind.None;
        public int PetBond;
    }

    public static class GuildPetRules
    {
        public const float PetCooldownSeconds = 30f;
        public const int BondPerPet = 5;
        public const int MaxBond = 100;
        public const int PetHappinessGain = 4;

        // Ordered naturally from Common to Mythic for UI display.
        static readonly GuildPetSpec[] Specs =
        {
            new GuildPetSpec
            {
                Kind = GuildPetKind.TavernDog,
                Tier = Rarity.Common,
                NameEs = "Cachorro de Taberna",
                NameEn = "Tavern Puppy",
                CostCopper = 1500,
                MinReputation = 0,
                ExpBonus = 0.03f,
                InvasionPowerBonus = 2,
            },
            new GuildPetSpec
            {
                Kind = GuildPetKind.GuildCat,
                Tier = Rarity.Common,
                NameEs = "Gato del Gremio",
                NameEn = "Guild Cat",
                CostCopper = 1500,
                MinReputation = 0,
                CopperBonus = 0.04f,
                InvasionPowerBonus = 1,
            },
            new GuildPetSpec
            {
                Kind = GuildPetKind.WolfPup,
                Tier = Rarity.Uncommon,
                NameEs = "Lobo Bebé",
                NameEn = "Wolf Pup",
                CostCopper = 4500,
                MinReputation = 10,
                CritBonus = 0.05f,
                InvasionPowerBonus = 4,
            },
            new GuildPetSpec
            {
                Kind = GuildPetKind.ForestFox,
                Tier = Rarity.Uncommon,
                NameEs = "Zorro del Bosque",
                NameEn = "Forest Fox",
                CostCopper = 4500,
                MinReputation = 10,
                CopperBonus = 0.05f,
                ExpBonus = 0.04f,
                InvasionPowerBonus = 3,
            },
            new GuildPetSpec
            {
                Kind = GuildPetKind.AzureSlime,
                Tier = Rarity.Rare,
                NameEs = "Slime Celeste Real",
                NameEn = "Royal Azure Slime",
                CostCopper = 15000,
                MinReputation = 25,
                ExpBonus = 0.08f,
                InvasionPowerBonus = 6,
            },
            new GuildPetSpec
            {
                Kind = GuildPetKind.EmberFox,
                Tier = Rarity.Epic,
                NameEs = "Zorro de Brasas",
                NameEn = "Ember Fox",
                CostCopper = 45000,
                MinReputation = 45,
                CritBonus = 0.10f,
                CopperBonus = 0.08f,
                InvasionPowerBonus = 12,
            },
            new GuildPetSpec
            {
                Kind = GuildPetKind.ArcaneOwl,
                Tier = Rarity.Epic,
                NameEs = "Búho Arcano",
                NameEn = "Arcane Owl",
                CostCopper = 50000,
                MinReputation = 50,
                ManaRegenBonus = 0.18f,
                ExpBonus = 0.10f,
                InvasionPowerBonus = 12,
            },
            new GuildPetSpec
            {
                Kind = GuildPetKind.GriffinChick,
                Tier = Rarity.Legendary,
                NameEs = "Grifo Dorado",
                NameEn = "Golden Griffin",
                CostCopper = 150000,
                MinReputation = 80,
                ExpBonus = 0.12f,
                CopperBonus = 0.12f,
                InvasionPowerBonus = 22,
            },
            new GuildPetSpec
            {
                Kind = GuildPetKind.BabyDragon,
                Tier = Rarity.Mythic,
                NameEs = "Dragón Bebé del Gremio",
                NameEn = "Guild Baby Dragon",
                CostCopper = 400000,
                MinReputation = 120,
                ExpBonus = 0.18f,
                CopperBonus = 0.18f,
                CritBonus = 0.12f,
                InvasionPowerBonus = 35,
            },
        };

        public static IReadOnlyList<GuildPetSpec> All => Specs;

        public static GuildPetSpec SpecOf(GuildPetKind kind)
        {
            for (int i = 0; i < Specs.Length; i++)
                if (Specs[i].Kind == kind) return Specs[i];
            return null;
        }

        public static string TierLabel(Rarity r, bool english = false) => r switch
        {
            Rarity.Common => english ? "Common" : "Común",
            Rarity.Uncommon => english ? "Uncommon" : "Poco Común",
            Rarity.Rare => english ? "Rare" : "Raro",
            Rarity.Epic => english ? "Epic" : "Épico",
            Rarity.Legendary => english ? "Legendary" : "Legendario",
            Rarity.Mythic => english ? "Mythic" : "Mítico",
            _ => r.ToString(),
        };

        public static string TierHex(Rarity r) => r switch
        {
            Rarity.Common => "#D8D8D8",
            Rarity.Uncommon => "#5CE67A",
            Rarity.Rare => "#4DB3FF",
            Rarity.Epic => "#C266FF",
            Rarity.Legendary => "#FFC233",
            Rarity.Mythic => "#FF4D6A",
            _ => "#FFFFFF",
        };

        public static bool CanAdopt(Guild guild, GuildPetKind kind)
        {
            var spec = SpecOf(kind);
            if (guild == null || spec == null) return false;
            return guild.Copper >= spec.CostCopper && guild.Reputation >= spec.MinReputation;
        }

        public static bool TryAdopt(Guild guild, GuildPetKind kind)
        {
            if (!CanAdopt(guild, kind)) return false;
            var spec = SpecOf(kind);
            guild.Copper -= spec.CostCopper;
            guild.ActivePet = kind;
            guild.PetBond = Math.Max(guild.PetBond, 10);
            return true;
        }

        public static bool TryPet(Guild guild, float nowSeconds, ref float lastPetTime)
        {
            if (guild == null || guild.ActivePet == GuildPetKind.None) return false;
            if (lastPetTime >= 0f && nowSeconds - lastPetTime < PetCooldownSeconds) return false;
            lastPetTime = nowSeconds;
            guild.PetBond = Math.Min(MaxBond, guild.PetBond + BondPerPet);
            if (guild.Adventurers != null)
            {
                for (int i = 0; i < guild.Adventurers.Count; i++)
                {
                    var a = guild.Adventurers[i];
                    if (a != null) a.Happiness = Math.Min(100, a.Happiness + PetHappinessGain);
                }
            }
            return true;
        }
    }
}