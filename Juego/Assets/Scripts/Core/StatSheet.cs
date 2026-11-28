using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Hidden combat stats aggregated by StatSheet. Append new stats at the end; never reorder existing entries.
    public enum HiddenStat
    {
        PhysicalDefence,
        MagicalDefence,
        AttackSpeed, // fractions that add up (+0.15 Celeridad, +0.25 Frenesí): factor = 1 + total
        MoveSpeed,   // fractions that add up (+0.15 Celeridad): factor = 1 + total
        ReloadSpeed, // fractions that add up: a bow's or crossbow's draw and a magazine's reload; factor = 1 + total
        PhysicalDamage,  // fractions that add up (+0.15 Fortaleza): × every physical blow, factor = 1 + total
        MagicalDamage,   // fractions that add up (+0.15 Fortaleza): × every magical blow and spell
        CritChance,      // fractions added to StatRules.CritChance (still capped at StatTuning.CritCap)
        CritMultiplier,  // added to the critical multiplier after Dexterity or Intelligence and Pulso Frío
        HealingDone,     // fractions that add up: × the heals the character casts
        HealingReceived, // fractions that add up: × the heals the character receives, floor DamageTakenTuning.Floor
        DamageTaken,     // fractions that add up (−0.20 Guardia): × every blow received after armour and block, floor DamageTakenTuning.Floor
        MaxHealth,       // fractions that add up: × max health, read through StatSheet.Factor
        MaxStamina,      // fractions that add up: × max stamina ("resistencia"), read through StatSheet.Factor
        MaxSkillVigor,   // fractions that add up: × max skill vigor ("vigor"), read through StatSheet.Factor
        MaxMana,         // fractions that add up: × max mana, read through StatSheet.Factor
        StaminaRegen,    // fractions that add up: × stamina ("resistencia") recovery, read through StatSheet.Factor
        SkillVigorRegen, // fractions that add up: × skill vigor ("vigor") recovery, read through StatSheet.Factor
        ManaRegen,       // fractions that add up: × mana recovery, read through StatSheet.Factor
        SkillCost,       // fractions that add up: × skill resource cost, read through StatSheet.Factor
        SkillCooldown,   // fractions that add up: × skill cooldown, read through StatSheet.Factor
        // Resistances, one per Element in its order (ResistMana is Element.None on magic damage): shares that add up, 0 by
        // default, negative is vulnerable; read through StatSheet.Resistance, which keeps them within ResistTuning.Min..Max.
        ResistMana, ResistFire, ResistIce, ResistLightning, ResistNature, ResistLight, ResistDark,
    }

    // Standard source identifiers for StatSheet modifiers.
    public static class StatSources
    {
        public const string ArmourSource = "armour";
        public const string Fortify = "fortify";
        public const string Haste = "haste", Flurry = "flurry", Might = "might", Guard = "guard";
    }

    // "Damage taken" buffs and passives (Guardia, Piel Curtida, Espalda con Espalda) add their reductions (decision D1,
    // docs/borradores/estadisticas_ocultas.md) and multiply the blow after armour and block; together they never take a blow
    // below this share, so stacking them never makes anyone untouchable. Healing received has the same floor.
    public static class DamageTakenTuning
    {
        public const float Floor = 0.25f;
        public static float Clamp(float factor) => Math.Max(Floor, factor);
    }

    // Fortificación, the trial flat-defence buff (docs/borradores/estadisticas_y_danio.md section 4.6): physical only for now.
    public static class FortifyTuning
    {
        public const float Defence = 30f;
        public const float Seconds = 8f;
    }

    // Hidden combat stats and their flat modifiers (docs/borradores/estadisticas_y_danio.md section 4.6).
    public sealed class StatSheet
    {
        struct Modifier
        {
            public HiddenStat Stat;
            public float Amount;
            public string Source;
            public float Remaining;
        }

        readonly List<Modifier> modifiers = new List<Modifier>();

        public bool IsEmpty => modifiers.Count == 0;

        // Adds a modifier, or replaces the existing one with the same stat and source (no stacking).
        public void Add(HiddenStat stat, float amount, string source, float seconds = float.PositiveInfinity)
        {
            if (float.IsNaN(seconds) || seconds <= 0f || float.IsNaN(amount)) return;
            for (int i = 0; i < modifiers.Count; i++)
            {
                if (modifiers[i].Stat == stat && string.Equals(modifiers[i].Source, source, StringComparison.Ordinal))
                {
                    modifiers[i] = new Modifier { Stat = stat, Amount = amount, Source = source, Remaining = seconds };
                    return;
                }
            }
            modifiers.Add(new Modifier { Stat = stat, Amount = amount, Source = source, Remaining = seconds });
        }

        // Removes every modifier coming from the given source, across all stats.
        public void RemoveSource(string source)
        {
            for (int i = modifiers.Count - 1; i >= 0; i--)
                if (string.Equals(modifiers[i].Source, source, StringComparison.Ordinal))
                    modifiers.RemoveAt(i);
        }

        // Advances finite durations by dt and drops expired modifiers; permanent ones stay.
        public void Tick(float dt)
        {
            if (float.IsNaN(dt) || dt <= 0f) return;
            for (int i = modifiers.Count - 1; i >= 0; i--)
            {
                var m = modifiers[i];
                if (float.IsPositiveInfinity(m.Remaining)) continue;
                m.Remaining -= dt;
                if (m.Remaining <= 0f) modifiers.RemoveAt(i);
                else modifiers[i] = m;
            }
        }

        // Sum of every amount for the stat, base 0. Defence is points and never goes below 0; the other stats are fractions
        // that may (a debuff), and their factors below keep them in range.
        public float Total(HiddenStat stat)
        {
            float sum = 0f;
            for (int i = 0; i < modifiers.Count; i++)
                if (modifiers[i].Stat == stat) sum += modifiers[i].Amount;
            bool points = stat is HiddenStat.PhysicalDefence or HiddenStat.MagicalDefence;
            return points && sum < 0f ? 0f : sum;
        }

        // 1 + the stat's fractions; never below MinFactor so a stack of debuffs cannot stop or reverse a character.
        // shortcut: one shared floor for every factor stat, give each its own if a design asks for it.
        public const float MinFactor = 0.1f;
        public float Factor(HiddenStat stat) => Math.Max(MinFactor, 1f + Total(stat));

        public float Reduction(bool magical) =>
            DefenceRules.Reduction(Total(magical ? HiddenStat.MagicalDefence : HiddenStat.PhysicalDefence));

        public static HiddenStat ResistOf(Element e) => HiddenStat.ResistMana + (int)e;

        // The share of that element's damage taken off (negative: vulnerable): every source added, within ResistTuning.Min..Max.
        public float Resistance(Element e) => Math.Clamp(Total(ResistOf(e)), ResistTuning.Min, ResistTuning.Max);

        // Reduction counting only modifiers from one source (used to show before/after percentages).
        public float ReductionOf(bool magical, string onlySource)
        {
            var stat = magical ? HiddenStat.MagicalDefence : HiddenStat.PhysicalDefence;
            float sum = 0f;
            for (int i = 0; i < modifiers.Count; i++)
                if (modifiers[i].Stat == stat && string.Equals(modifiers[i].Source, onlySource, StringComparison.Ordinal))
                    sum += modifiers[i].Amount;
            return DefenceRules.Reduction(sum > 0f ? sum : 0f);
        }

        public IEnumerable<(string source, float amount, float remaining)> Describe(HiddenStat stat)
        {
            for (int i = 0; i < modifiers.Count; i++)
                if (modifiers[i].Stat == stat)
                    yield return (modifiers[i].Source, modifiers[i].Amount, modifiers[i].Remaining);
        }

        // Attack speed bonuses add up, then multiply the rest (Dexterity, passives, statuses) once.
        public float AttackSpeedFactor => Factor(HiddenStat.AttackSpeed);
        // Same for movement: bonuses add up, then multiply the rest (sprint, sneak, statuses, passives, water) once.
        public float MoveSpeedFactor => Factor(HiddenStat.MoveSpeed);
        public float ReloadSpeedFactor => Factor(HiddenStat.ReloadSpeed);
        public float DamageFactor(bool magical) => Factor(magical ? HiddenStat.MagicalDamage : HiddenStat.PhysicalDamage);
        public float HealingDoneFactor => Factor(HiddenStat.HealingDone);
        public float HealingReceivedFactor => DamageTakenTuning.Clamp(1f + Total(HiddenStat.HealingReceived));
        // extra: the conditional reductions of the moment (Piel Curtida, Espalda con Espalda) as fractions, added to the sheet's.
        public float DamageTakenFactor(float extra = 0f) => DamageTakenTuning.Clamp(1f + Total(HiddenStat.DamageTaken) + extra);

        // BuffSet owns buff timers (enemies, passives and skills all write there); this copies the shares of the ones active into
        // the sheet and drops the ones gone, so no path that grants a buff (a skill, a passive, an ally) can skip the sheet.
        public void SyncBuffs(BuffSet buffs)
        {
            foreach (var share in BuffShares)
            {
                if (buffs.Has(share.Buff)) Add(share.Stat, share.Amount, share.Source, buffs.Remaining(share.Buff));
                else RemoveSource(share.Source);
            }
        }

        // What each timed buff gives in the sheet; the numbers stay in SkillTuning.
        static readonly (Buff Buff, string Source, HiddenStat Stat, float Amount)[] BuffShares =
        {
            (Buff.Haste, StatSources.Haste, HiddenStat.AttackSpeed, SkillTuning.HasteSpeed - 1f),
            (Buff.Haste, StatSources.Haste, HiddenStat.MoveSpeed, SkillTuning.HasteSpeed - 1f),
            (Buff.Haste, StatSources.Haste, HiddenStat.ReloadSpeed, SkillTuning.HasteSpeed - 1f),
            (Buff.Flurry, StatSources.Flurry, HiddenStat.AttackSpeed, SkillTuning.FlurryAttackSpeed - 1f),
            (Buff.Flurry, StatSources.Flurry, HiddenStat.ReloadSpeed, SkillTuning.FlurryAttackSpeed - 1f),
            (Buff.Might, StatSources.Might, HiddenStat.PhysicalDamage, SkillTuning.MightDamage - 1f),
            (Buff.Might, StatSources.Might, HiddenStat.MagicalDamage, SkillTuning.MightDamage - 1f),
            (Buff.Guard, StatSources.Guard, HiddenStat.DamageTaken, SkillTuning.GuardTaken - 1f),
        };

        // Mirrors one timed buff's shares into the sheet for that many seconds.
        public void MirrorBuff(Buff b, float seconds)
        {
            foreach (var share in BuffShares)
                if (share.Buff == b) Add(share.Stat, share.Amount, share.Source, seconds);
        }

        // Seconds left on that stat's modifier from the source; 0 if there is none.
        public float Remaining(HiddenStat stat, string source)
        {
            foreach (var m in modifiers)
                if (m.Stat == stat && string.Equals(m.Source, source, StringComparison.Ordinal)) return m.Remaining;
            return 0f;
        }

        public void Clear() => modifiers.Clear();
    }
}
