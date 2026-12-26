using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum GuildPetKind { None, AzureSlime, EmberFox, ArcaneOwl, BabyDragon }

    public sealed class GuildPetSpec
    {
        public GuildPetKind Kind;
        public string NameEs;
        public string NameEn;
        public int CostCopper;
        public int MinReputation;
        public string AuraEs;
        public string AuraEn;
        public float ExpBonus;
        public float CopperBonus;
        public float ManaRegenBonus;
        public float CritBonus;
        public int InvasionPowerBonus;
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

        static readonly GuildPetSpec[] Specs =
        {
            new GuildPetSpec
            {
                Kind = GuildPetKind.AzureSlime,
                NameEs = "Slime Celeste Real",
                NameEn = "Royal Azure Slime",
                CostCopper = 250,
                MinReputation = 0,
                AuraEs = "+6% EXP de grupo",
                AuraEn = "+6% party XP",
                ExpBonus = 0.06f,
                InvasionPowerBonus = 4,
            },
            new GuildPetSpec
            {
                Kind = GuildPetKind.EmberFox,
                NameEs = "Zorro de Brasas",
                NameEn = "Ember Fox",
                CostCopper = 450,
                MinReputation = 15,
                AuraEs = "+8% Crítico y +5% Cobre",
                AuraEn = "+8% Crit & +5% Copper",
                CritBonus = 0.08f,
                CopperBonus = 0.05f,
                InvasionPowerBonus = 8,
            },
            new GuildPetSpec
            {
                Kind = GuildPetKind.ArcaneOwl,
                NameEs = "Búho Arcano",
                NameEn = "Arcane Owl",
                CostCopper = 650,
                MinReputation = 35,
                AuraEs = "+15% Regen Maná y +8% EXP",
                AuraEn = "+15% Mana Regen & +8% XP",
                ManaRegenBonus = 0.15f,
                ExpBonus = 0.08f,
                InvasionPowerBonus = 10,
            },
            new GuildPetSpec
            {
                Kind = GuildPetKind.BabyDragon,
                NameEs = "Dragón Bebé del Gremio",
                NameEn = "Guild Baby Dragon",
                CostCopper = 900,
                MinReputation = 60,
                AuraEs = "+10% EXP, +10% Cobre, +20 Defensa",
                AuraEn = "+10% XP, +10% Copper, +20 Defense",
                ExpBonus = 0.10f,
                CopperBonus = 0.10f,
                InvasionPowerBonus = 20,
            },
        };

        public static IReadOnlyList<GuildPetSpec> All => Specs;

        public static GuildPetSpec SpecOf(GuildPetKind kind)
        {
            for (int i = 0; i < Specs.Length; i++)
                if (Specs[i].Kind == kind) return Specs[i];
            return null;
        }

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