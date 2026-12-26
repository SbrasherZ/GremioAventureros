using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum EliteAffix
    {
        None,
        Vampiric,
        Blazing,
        Frostbound,
        Stormcharged,
        Ironhide,
        Frenzied,
        Regenerating,
        Vengeful,
    }

    public static class EliteAffixTuning
    {
        public const float XpBonusPerAffix = 0.40f;
        public const float CopperBonusPerAffix = 0.50f;
        public const float VampiricHealShare = 0.25f;
        public const float IronhideDamageTakenFactor = 0.78f;
        public const float FrenziedSpeedFactor = 1.22f;
        public const float FrenziedDamageFactor = 1.15f;
        public const float RegenHealthSharePerSecond = 0.02f;
        public const float VengefulBlastRadius = 3.5f;
        public const float VengefulBlastDamage = 18f;
    }

    public static class EliteAffixRules
    {
        static readonly EliteAffix[] Pool =
        {
            EliteAffix.Vampiric, EliteAffix.Blazing, EliteAffix.Frostbound, EliteAffix.Stormcharged,
            EliteAffix.Ironhide, EliteAffix.Frenzied, EliteAffix.Regenerating, EliteAffix.Vengeful,
        };

        public static EliteAffix[] Roll(int seed, Rank rank, EliteKind elite)
        {
            if (elite == EliteKind.None) return Array.Empty<EliteAffix>();
            int count = rank >= Rank.D ? 2 : 1;
            var rng = new Random(unchecked(seed * 48611 + 17));
            var picked = new List<EliteAffix>(count);
            for (int tries = 0; tries < 16 && picked.Count < count; tries++)
            {
                var candidate = Pool[rng.Next(Pool.Length)];
                if (!picked.Contains(candidate)) picked.Add(candidate);
            }
            return picked.ToArray();
        }

        public static bool Has(EliteAffix[] affixes, EliteAffix affix)
        {
            if (affixes == null) return false;
            for (int i = 0; i < affixes.Length; i++)
                if (affixes[i] == affix) return true;
            return false;
        }

        public static float XpMultiplier(EliteAffix[] affixes) =>
            1f + (affixes == null ? 0 : affixes.Length) * EliteAffixTuning.XpBonusPerAffix;

        public static float CopperMultiplier(EliteAffix[] affixes) =>
            1f + (affixes == null ? 0 : affixes.Length) * EliteAffixTuning.CopperBonusPerAffix;

        public static Element ElementalHit(EliteAffix[] affixes)
        {
            if (Has(affixes, EliteAffix.Blazing)) return Element.Fire;
            if (Has(affixes, EliteAffix.Frostbound)) return Element.Ice;
            if (Has(affixes, EliteAffix.Stormcharged)) return Element.Lightning;
            return Element.None;
        }

        public static Status? StatusHit(EliteAffix[] affixes)
        {
            if (Has(affixes, EliteAffix.Blazing)) return Status.Burn;
            if (Has(affixes, EliteAffix.Frostbound)) return Status.Chill;
            if (Has(affixes, EliteAffix.Stormcharged)) return Status.Shock;
            return null;
        }

        public static string Label(EliteAffix affix, bool english = false) => affix switch
        {
            EliteAffix.Vampiric => english ? "Vampiric" : "Vampírico",
            EliteAffix.Blazing => english ? "Blazing" : "Ígneo",
            EliteAffix.Frostbound => english ? "Frostbound" : "Glacial",
            EliteAffix.Stormcharged => english ? "Stormcharged" : "Tormentoso",
            EliteAffix.Ironhide => english ? "Ironhide" : "Piel de Hierro",
            EliteAffix.Frenzied => english ? "Frenzied" : "Frenético",
            EliteAffix.Regenerating => english ? "Regenerating" : "Regenerador",
            EliteAffix.Vengeful => english ? "Vengeful" : "Vengativo",
            _ => "",
        };
    }
}
