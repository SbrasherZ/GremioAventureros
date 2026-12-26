using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum DungeonModifier
    {
        RichVein,
        ArcaneEcho,
        BloodFrenzy,
        CursedMist,
        AncientFortune,
        ShadowVeil,
        IronGolemBlessing,
    }

    public static class DungeonModifierTuning
    {
        public const float RichVeinCopperFactor = 1.45f;
        public const float ArcaneEchoManaCostFactor = 0.78f;
        public const float BloodFrenzyEnemyDamageFactor = 1.20f;
        public const float BloodFrenzyXpFactor = 1.35f;
        public const float CursedMistEnemyHealthFactor = 1.15f;
        public const float CursedMistCopperFactor = 1.25f;
        public const int AncientFortuneRarityRolls = 1; // extra rarity rolls per chest, the best one counts
        public const float ShadowVeilSightFactor = 0.78f;
        public const float IronGolemPoiseBonus = 1.25f;
        public const double MimicChance = 0.12;
        public const float MimicCopperFactor = 2.0f;
    }

    public static class DungeonModifierRules
    {
        static readonly DungeonModifier[] Pool =
        {
            DungeonModifier.RichVein,
            DungeonModifier.ArcaneEcho,
            DungeonModifier.BloodFrenzy,
            DungeonModifier.CursedMist,
            DungeonModifier.AncientFortune,
            DungeonModifier.ShadowVeil,
            DungeonModifier.IronGolemBlessing,
        };

        public static List<DungeonModifier> Roll(int seed, Rank rank, bool bloodMoon)
        {
            var rng = new Random(unchecked(seed * 265443576 + 91));
            int count = bloodMoon || rank >= Rank.D ? 2 : 1;
            var picked = new List<DungeonModifier>(count);
            if (bloodMoon) picked.Add(DungeonModifier.BloodFrenzy);
            for (int tries = 0; tries < 20 && picked.Count < count; tries++)
            {
                var m = Pool[rng.Next(Pool.Length)];
                if (!picked.Contains(m)) picked.Add(m);
            }
            return picked;
        }

        public static float CopperMultiplier(IReadOnlyList<DungeonModifier> mods)
        {
            float f = 1f;
            if (mods == null) return f;
            for (int i = 0; i < mods.Count; i++)
            {
                if (mods[i] == DungeonModifier.RichVein) f *= DungeonModifierTuning.RichVeinCopperFactor;
                if (mods[i] == DungeonModifier.CursedMist) f *= DungeonModifierTuning.CursedMistCopperFactor;
            }
            return f;
        }

        public static float XpMultiplier(IReadOnlyList<DungeonModifier> mods)
        {
            float f = 1f;
            if (mods == null) return f;
            for (int i = 0; i < mods.Count; i++)
                if (mods[i] == DungeonModifier.BloodFrenzy) f *= DungeonModifierTuning.BloodFrenzyXpFactor;
            return f;
        }

        public static float EnemyDamageMultiplier(IReadOnlyList<DungeonModifier> mods)
        {
            float f = 1f;
            if (mods == null) return f;
            for (int i = 0; i < mods.Count; i++)
                if (mods[i] == DungeonModifier.BloodFrenzy) f *= DungeonModifierTuning.BloodFrenzyEnemyDamageFactor;
            return f;
        }

        public static float EnemyHealthMultiplier(IReadOnlyList<DungeonModifier> mods) =>
            Has(mods, DungeonModifier.CursedMist) ? DungeonModifierTuning.CursedMistEnemyHealthFactor : 1f;

        public static float EnemySightMultiplier(IReadOnlyList<DungeonModifier> mods) =>
            Has(mods, DungeonModifier.ShadowVeil) ? DungeonModifierTuning.ShadowVeilSightFactor : 1f;

        public static float PlayerPoiseMultiplier(IReadOnlyList<DungeonModifier> mods) =>
            Has(mods, DungeonModifier.IronGolemBlessing) ? DungeonModifierTuning.IronGolemPoiseBonus : 1f;

        public static int ChestRarityRolls(IReadOnlyList<DungeonModifier> mods) =>
            Has(mods, DungeonModifier.AncientFortune) ? DungeonModifierTuning.AncientFortuneRarityRolls : 0;

        static bool Has(IReadOnlyList<DungeonModifier> mods, DungeonModifier m)
        {
            for (int i = 0; i < (mods?.Count ?? 0); i++)
                if (mods[i] == m) return true;
            return false;
        }

        public static float ManaCostMultiplier(IReadOnlyList<DungeonModifier> mods)
        {
            float f = 1f;
            if (mods == null) return f;
            for (int i = 0; i < mods.Count; i++)
                if (mods[i] == DungeonModifier.ArcaneEcho) f *= DungeonModifierTuning.ArcaneEchoManaCostFactor;
            return f;
        }

        public static string Name(DungeonModifier m, bool english = false) => m switch
        {
            DungeonModifier.RichVein => english ? "Rich Vein" : "Veta Rica",
            DungeonModifier.ArcaneEcho => english ? "Arcane Echo" : "Eco Arcano",
            DungeonModifier.BloodFrenzy => english ? "Blood Frenzy" : "Frenesí de Sangre",
            DungeonModifier.CursedMist => english ? "Cursed Mist" : "Niebla Maldita",
            DungeonModifier.AncientFortune => english ? "Ancient Fortune" : "Fortuna Ancestral",
            DungeonModifier.ShadowVeil => english ? "Shadow Veil" : "Velo Sombrío",
            DungeonModifier.IronGolemBlessing => english ? "Iron Blessing" : "Bendición Férrea",
            _ => "",
        };

        public static string Summary(DungeonModifier m, bool english = false) => m switch
        {
            DungeonModifier.RichVein => english ? "+45% copper" : "+45% cobre",
            DungeonModifier.ArcaneEcho => english ? "-22% mana cost" : "-22% coste de maná",
            DungeonModifier.BloodFrenzy => english ? "+20% enemy dmg, +35% XP" : "+20% daño enemigo, +35% EXP",
            DungeonModifier.CursedMist => english ? "+15% enemy HP, +25% copper" : "+15% vida enemiga, +25% cobre",
            DungeonModifier.AncientFortune => english ? "Chests roll their rarity once more" : "Los cofres tiran su rareza una vez más",
            DungeonModifier.ShadowVeil => english ? "-22% enemy sight" : "-22% vista enemiga",
            DungeonModifier.IronGolemBlessing => english ? "+25% player poise" : "+25% aplomo del jugador",
            _ => "",
        };

        public static bool RollMimic(int seed, Rarity rarity)
        {
            if (rarity < Rarity.Uncommon) return false;
            var rng = new Random(unchecked(seed * 92821 + 31));
            return rng.NextDouble() < DungeonModifierTuning.MimicChance;
        }
    }
}
