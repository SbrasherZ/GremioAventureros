using AdventurersGuild.Core;
using UnityEngine;

// Spanish player-facing names, totals and hover tooltips for core HiddenStat values.
public static class HiddenStatText
{
    public static string Name(HiddenStat stat) => Loc.IsEnglish
        ? stat switch
        {
            HiddenStat.PhysicalDefence => "Phys. Defence",
            HiddenStat.MagicalDefence => "Mag. Defence",
            HiddenStat.AttackSpeed => "Attack Speed",
            HiddenStat.MoveSpeed => "Move Speed",
            HiddenStat.ReloadSpeed => "Reload Speed",
            HiddenStat.PhysicalDamage => "Phys. Damage",
            HiddenStat.MagicalDamage => "Magic Damage",
            HiddenStat.CritChance => "Crit Chance",
            HiddenStat.CritMultiplier => "Crit Damage",
            HiddenStat.HealingDone => "Healing Done",
            HiddenStat.HealingReceived => "Healing Taken",
            HiddenStat.DamageTaken => "Damage Taken",
            HiddenStat.MaxHealth => "Max Health",
            HiddenStat.MaxStamina => "Max Stamina",
            HiddenStat.MaxSkillVigor => "Max Skill Vigor",
            HiddenStat.MaxMana => "Max Mana",
            HiddenStat.StaminaRegen => "Stamina Regen",
            HiddenStat.SkillVigorRegen => "Skill Vigor Regen",
            HiddenStat.ManaRegen => "Mana Regen",
            HiddenStat.SkillCost => "Skill Cost",
            HiddenStat.SkillCooldown => "Cooldowns",
            _ => ResistElement(stat) is Element e ? $"Resist: {DisplayText.DamageOf(e)}" : stat.ToString(),
        }
        : stat switch
    {
        HiddenStat.PhysicalDefence => "Defensa física",
        HiddenStat.MagicalDefence => "Defensa mágica",
        HiddenStat.AttackSpeed => "Velocidad de ataque",
        HiddenStat.MoveSpeed => "Velocidad de movimiento",
        HiddenStat.ReloadSpeed => "Velocidad de recarga",
        HiddenStat.PhysicalDamage => "Daño físico",
        HiddenStat.MagicalDamage => "Daño mágico",
        HiddenStat.CritChance => "Prob. de crítico",
        HiddenStat.CritMultiplier => "Daño crítico",
        HiddenStat.HealingDone => "Curación hecha",
        HiddenStat.HealingReceived => "Curación recibida",
        HiddenStat.DamageTaken => "Daño recibido",
        HiddenStat.MaxHealth => "Vida máxima",
        HiddenStat.MaxStamina => "Resistencia máxima",
        HiddenStat.MaxSkillVigor => "Vigor máximo",
        HiddenStat.MaxMana => "Maná máximo",
        HiddenStat.StaminaRegen => "Regen. de resistencia",
        HiddenStat.SkillVigorRegen => "Regen. de vigor",
        HiddenStat.ManaRegen => "Regen. de maná",
        HiddenStat.SkillCost => "Costo de habilidades",
        HiddenStat.SkillCooldown => "Enfriamiento de habilidades",
        _ => ResistElement(stat) is Element e ? $"Resistencia: {DisplayText.DamageOf(e)}" : stat.ToString(),
    };

    // The element a resistance stat is about; null for any other stat.
    static Element? ResistElement(HiddenStat stat) =>
        stat >= HiddenStat.ResistMana && stat <= HiddenStat.ResistDark ? (Element)(stat - HiddenStat.ResistMana) : (Element?)null;

    public static string Total(StatSheet sheet, HiddenStat stat)
    {
        switch (stat)
        {
            case HiddenStat.PhysicalDefence:
            case HiddenStat.MagicalDefence:
            {
                bool magical = stat == HiddenStat.MagicalDefence;
                int points = Mathf.RoundToInt(sheet != null ? sheet.Total(stat) : 0f);
                int pct = Mathf.RoundToInt((sheet != null ? sheet.Reduction(magical) : 0f) * 100f);
                return $"{points} ({pct} %)";
            }
            case HiddenStat.AttackSpeed:
                return FormatSpeedPercent(sheet != null ? sheet.AttackSpeedFactor - 1f : 0f);
            case HiddenStat.MoveSpeed:
                return FormatSpeedPercent(sheet != null ? sheet.MoveSpeedFactor - 1f : 0f);
            case HiddenStat.ReloadSpeed:
                return FormatSpeedPercent(sheet != null ? sheet.ReloadSpeedFactor - 1f : 0f);
            case HiddenStat.CritMultiplier:
            {
                float bonus = sheet != null ? sheet.Total(stat) : 0f;
                return bonus >= 0f ? $"+{bonus:0.00}×" : $"{bonus:0.00}×";
            }
            case HiddenStat.PhysicalDamage:
            case HiddenStat.MagicalDamage:
            case HiddenStat.CritChance:
            case HiddenStat.HealingDone:
            case HiddenStat.HealingReceived:
            case HiddenStat.DamageTaken:
            case HiddenStat.MaxHealth:
            case HiddenStat.MaxStamina:
            case HiddenStat.MaxSkillVigor:
            case HiddenStat.MaxMana:
            case HiddenStat.StaminaRegen:
            case HiddenStat.SkillVigorRegen:
            case HiddenStat.ManaRegen:
            case HiddenStat.SkillCost:
            case HiddenStat.SkillCooldown:
                return FormatSpeedPercent(sheet != null ? sheet.Total(stat) : 0f);
            default:
                if (ResistElement(stat) is Element e) return FormatSpeedPercent(sheet != null ? sheet.Resistance(e) : 0f);
                return $"{(sheet != null ? sheet.Total(stat) : 0f):0.#}";
        }
    }

    public static string Tip(StatSheet sheet, HiddenStat stat)
    {
        if (Loc.IsEnglish) return TipEn(sheet, stat);
        switch (stat)
        {
            case HiddenStat.PhysicalDefence:
            {
                int points = Mathf.RoundToInt(sheet != null ? sheet.Total(stat) : 0f);
                int pct = Mathf.RoundToInt((sheet != null ? sheet.Reduction(false) : 0f) * 100f);
                return $"Defensa física {points}: reduce {pct} % del daño físico";
            }
            case HiddenStat.MagicalDefence:
            {
                int points = Mathf.RoundToInt(sheet != null ? sheet.Total(stat) : 0f);
                int pct = Mathf.RoundToInt((sheet != null ? sheet.Reduction(true) : 0f) * 100f);
                return $"Defensa mágica {points}: reduce {pct} % del daño mágico";
            }
            case HiddenStat.AttackSpeed:
                return SpeedTip("Ataca", sheet != null ? sheet.AttackSpeedFactor - 1f : 0f);
            case HiddenStat.MoveSpeed:
                return SpeedTip("Se mueve", sheet != null ? sheet.MoveSpeedFactor - 1f : 0f);
            case HiddenStat.ReloadSpeed:
                return SpeedTip("Recarga", sheet != null ? sheet.ReloadSpeedFactor - 1f : 0f);
            case HiddenStat.PhysicalDamage:
                return PercentTip("Golpes físicos", sheet, stat, "más daño", "menos daño");
            case HiddenStat.MagicalDamage:
                return PercentTip("Hechizos y golpes mágicos", sheet, stat, "más daño", "menos daño");
            case HiddenStat.CritChance:
                return PercentTip("Crítico", sheet, stat, "más probable (tope 40 %)", "menos probable");
            case HiddenStat.CritMultiplier:
                return $"Un crítico multiplica {Total(sheet, stat)} más";
            case HiddenStat.HealingDone:
                return PercentTip("Tus curaciones", sheet, stat, "curan más", "curan menos");
            case HiddenStat.HealingReceived:
                return PercentTip("Te curan", sheet, stat, "más", "menos");
            case HiddenStat.DamageTaken:
                return PercentTip("Recibes", sheet, stat, "más daño", "menos daño (tope 75 %)");
            case HiddenStat.MaxHealth:
                return PercentTip("Vida máxima", sheet, stat, "más", "menos");
            case HiddenStat.MaxStamina:
                return PercentTip("Resistencia máxima", sheet, stat, "más", "menos");
            case HiddenStat.MaxSkillVigor:
                return PercentTip("Vigor máximo", sheet, stat, "más", "menos");
            case HiddenStat.MaxMana:
                return PercentTip("Maná máximo", sheet, stat, "más", "menos");
            case HiddenStat.StaminaRegen:
                return PercentTip("Regeneración de resistencia", sheet, stat, "más rápida", "más lenta");
            case HiddenStat.SkillVigorRegen:
                return PercentTip("Regeneración de vigor", sheet, stat, "más rápida", "más lenta");
            case HiddenStat.ManaRegen:
                return PercentTip("Regeneración de maná", sheet, stat, "más rápida", "más lenta");
            case HiddenStat.SkillCost:
                return PercentTip("Costo de habilidades", sheet, stat, "más caro", "más barato");
            case HiddenStat.SkillCooldown:
                return PercentTip("Enfriamiento de habilidades", sheet, stat, "más largo", "más corto");
            default:
                if (ResistElement(stat) is Element e)
                {
                    int pct = Mathf.RoundToInt((sheet != null ? sheet.Resistance(e) : 0f) * 100f);
                    string what = $"Daño de {DisplayText.DamageOf(e)}";
                    return pct > 0 ? $"{what}: recibes {pct} % menos" : pct < 0 ? $"{what}: recibes {-pct} % más (debilidad)" : $"{what}: sin resistencia ni debilidad";
                }
                return $"{Name(stat)}: {Total(sheet, stat)}";
        }
    }

    static string FormatSpeedPercent(float bonus)
    {
        int pct = Mathf.RoundToInt(bonus * 100f);
        return pct >= 0 ? $"+{pct} %" : $"{pct} %";
    }

    static string PercentTip(string what, StatSheet sheet, HiddenStat stat, string more, string less)
    {
        int pct = Mathf.RoundToInt((sheet != null ? sheet.Total(stat) : 0f) * 100f);
        if (pct > 0) return $"{what}: {pct} % {more}";
        if (pct < 0) return $"{what}: {-pct} % {less}";
        return $"{what}: sin cambios";
    }

    static string TipEn(StatSheet sheet, HiddenStat stat)
    {
        switch (stat)
        {
            case HiddenStat.PhysicalDefence:
            {
                int points = Mathf.RoundToInt(sheet != null ? sheet.Total(stat) : 0f);
                int pct = Mathf.RoundToInt((sheet != null ? sheet.Reduction(false) : 0f) * 100f);
                return $"Physical defence {points}: reduces physical damage by {pct}%";
            }
            case HiddenStat.MagicalDefence:
            {
                int points = Mathf.RoundToInt(sheet != null ? sheet.Total(stat) : 0f);
                int pct = Mathf.RoundToInt((sheet != null ? sheet.Reduction(true) : 0f) * 100f);
                return $"Magical defence {points}: reduces magic damage by {pct}%";
            }
            case HiddenStat.AttackSpeed: return SpeedTipEn("Attacks", sheet != null ? sheet.AttackSpeedFactor - 1f : 0f);
            case HiddenStat.MoveSpeed: return SpeedTipEn("Moves", sheet != null ? sheet.MoveSpeedFactor - 1f : 0f);
            case HiddenStat.ReloadSpeed: return SpeedTipEn("Reloads", sheet != null ? sheet.ReloadSpeedFactor - 1f : 0f);
            case HiddenStat.PhysicalDamage: return PercentTipEn("Physical strikes", sheet, stat, "more damage", "less damage");
            case HiddenStat.MagicalDamage: return PercentTipEn("Spells & magic hits", sheet, stat, "more damage", "less damage");
            case HiddenStat.CritChance: return PercentTipEn("Crit chance", sheet, stat, "higher (40% cap)", "lower");
            case HiddenStat.CritMultiplier: return $"Critical hits deal {Total(sheet, stat)} bonus multiplier";
            case HiddenStat.HealingDone: return PercentTipEn("Healing done", sheet, stat, "stronger", "weaker");
            case HiddenStat.HealingReceived: return PercentTipEn("Healing received", sheet, stat, "more", "less");
            case HiddenStat.DamageTaken: return PercentTipEn("Damage taken", sheet, stat, "more", "less (75% cap)");
            case HiddenStat.MaxHealth: return PercentTipEn("Max health", sheet, stat, "higher", "lower");
            case HiddenStat.MaxStamina: return PercentTipEn("Max stamina", sheet, stat, "higher", "lower");
            case HiddenStat.MaxSkillVigor: return PercentTipEn("Max skill vigor", sheet, stat, "higher", "lower");
            case HiddenStat.MaxMana: return PercentTipEn("Max mana", sheet, stat, "higher", "lower");
            case HiddenStat.StaminaRegen: return PercentTipEn("Stamina regen", sheet, stat, "faster", "slower");
            case HiddenStat.SkillVigorRegen: return PercentTipEn("Skill vigor regen", sheet, stat, "faster", "slower");
            case HiddenStat.ManaRegen: return PercentTipEn("Mana regen", sheet, stat, "faster", "slower");
            case HiddenStat.SkillCost: return PercentTipEn("Skill cost", sheet, stat, "higher", "lower");
            case HiddenStat.SkillCooldown: return PercentTipEn("Skill cooldowns", sheet, stat, "longer", "shorter");
            default:
                if (ResistElement(stat) is Element e)
                {
                    int pct = Mathf.RoundToInt((sheet != null ? sheet.Resistance(e) : 0f) * 100f);
                    string what = $"{DisplayText.DamageOf(e)} damage";
                    return pct > 0 ? $"{what}: take {pct}% less" : pct < 0 ? $"{what}: take {-pct}% more (weakness)" : $"{what}: neutral";
                }
                return $"{Name(stat)}: {Total(sheet, stat)}";
        }
    }

    static string PercentTipEn(string what, StatSheet sheet, HiddenStat stat, string more, string less)
    {
        int pct = Mathf.RoundToInt((sheet != null ? sheet.Total(stat) : 0f) * 100f);
        if (pct > 0) return $"{what}: {pct}% {more}";
        if (pct < 0) return $"{what}: {-pct}% {less}";
        return $"{what}: unchanged";
    }

    static string SpeedTipEn(string verb, float bonus)
    {
        int pct = Mathf.RoundToInt(bonus * 100f);
        if (pct > 0) return $"{verb} {pct}% faster";
        if (pct < 0) return $"{verb} {-pct}% slower";
        return $"{verb} at base speed";
    }

    static string SpeedTip(string verb, float bonus)
    {
        int pct = Mathf.RoundToInt(bonus * 100f);
        if (pct > 0) return $"{verb} {pct} % más rápido";
        if (pct < 0) return $"{verb} {-pct} % más lento";
        return $"{verb} a velocidad normal";
    }
}
