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
    }

    // Standard source identifiers for StatSheet modifiers.
    public static class StatSources
    {
        public const string ArmourSource = "armour";
        public const string Fortify = "fortify";
        public const string Haste = "haste", Flurry = "flurry";
    }

    // "Damage taken" buffs and passives (Guardia, Piel Curtida, Espalda con Espalda) multiply directly, after armour and block;
    // together they never take a blow below this share, so stacking them never makes anyone untouchable (section 4.6).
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

        // Sum of every flat amount for the stat, base 0, never below 0.
        public float Total(HiddenStat stat)
        {
            float sum = 0f;
            for (int i = 0; i < modifiers.Count; i++)
                if (modifiers[i].Stat == stat) sum += modifiers[i].Amount;
            return sum > 0f ? sum : 0f;
        }

        public float Reduction(bool magical) =>
            DefenceRules.Reduction(Total(magical ? HiddenStat.MagicalDefence : HiddenStat.PhysicalDefence));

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
        public float AttackSpeedFactor => 1f + Total(HiddenStat.AttackSpeed);
        // Same for movement: bonuses add up, then multiply the rest (sprint, sneak, statuses, passives, water) once.
        public float MoveSpeedFactor => 1f + Total(HiddenStat.MoveSpeed);
        public float ReloadSpeedFactor => 1f + Total(HiddenStat.ReloadSpeed);

        // BuffSet owns buff timers (enemies, passives and skills all write there); this copies the speed shares of the ones
        // active into the sheet and drops the ones gone, so no path that grants Celeridad or Frenesí can skip the sheet.
        public void SyncBuffs(BuffSet buffs)
        {
            foreach (var (b, source) in SpeedBuffs)
            {
                if (buffs.Has(b)) MirrorBuff(b, buffs.Remaining(b));
                else RemoveSource(source);
            }
        }
        static readonly (Buff, string)[] SpeedBuffs = { (Buff.Haste, StatSources.Haste), (Buff.Flurry, StatSources.Flurry) };

        // Mirrors a timed buff's speed shares into the sheet; other buffs add nothing here.
        // Celeridad: attack, move and reload; Frenesí: attack and reload (both already sped the draw before the sheet).
        public void MirrorBuff(Buff b, float seconds)
        {
            if (b == Buff.Haste)
            {
                Add(HiddenStat.AttackSpeed, SkillTuning.HasteSpeed - 1f, StatSources.Haste, seconds);
                Add(HiddenStat.MoveSpeed, SkillTuning.HasteSpeed - 1f, StatSources.Haste, seconds);
                Add(HiddenStat.ReloadSpeed, SkillTuning.HasteSpeed - 1f, StatSources.Haste, seconds);
            }
            else if (b == Buff.Flurry)
            {
                Add(HiddenStat.AttackSpeed, SkillTuning.FlurryAttackSpeed - 1f, StatSources.Flurry, seconds);
                Add(HiddenStat.ReloadSpeed, SkillTuning.FlurryAttackSpeed - 1f, StatSources.Flurry, seconds);
            }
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
