using AdventurersGuild.Core;
using UnityEngine;

// Spanish player-facing names, totals and hover tooltips for core HiddenStat values.
public static class HiddenStatText
{
    public static string Name(HiddenStat stat) => stat switch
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
        _ => stat.ToString(),
    };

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
                return FormatSpeedPercent(sheet != null ? sheet.Total(stat) : 0f);
            default:
                return $"{(sheet != null ? sheet.Total(stat) : 0f):0.#}";
        }
    }

    public static string Tip(StatSheet sheet, HiddenStat stat)
    {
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
            default:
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

    static string SpeedTip(string verb, float bonus)
    {
        int pct = Mathf.RoundToInt(bonus * 100f);
        if (pct > 0) return $"{verb} {pct} % más rápido";
        if (pct < 0) return $"{verb} {-pct} % más lento";
        return $"{verb} a velocidad normal";
    }
}
