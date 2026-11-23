using AdventurersGuild.Core;
using UnityEngine;

// The inventory's "Atributos" page: the Boss's seven stats with + and - buttons, like the arena's build panel, and what they give.
public partial class GuildBootstrap
{
    const float InventoryStatsPageRowHeight = 26f, InventoryStatsPageButtonSize = 24f, InventoryStatsPageValueWidth = 70f;

    void DrawInventoryStatsPage(Rect rect, Vector2 mousePos, ref string hoveredTextTip)
    {
        float s = UiTheme.Scale;
        var stats = guild.PlayerStats;
        float pad = Mathf.Round(InventoryStatsPadH * s);
        float headerH = Mathf.Round(InventorySectionHeaderHeight * s);
        float rowH = Mathf.Round(InventoryStatsPageRowHeight * s);
        float btn = Mathf.Round(InventoryStatsPageButtonSize * s);
        float valueW = Mathf.Round(InventoryStatsPageValueWidth * s);

        GUI.Box(rect, GUIContent.none, UiTheme.Window);
        float x = rect.x + pad, w = Mathf.Max(0f, rect.width - pad * 2f), y = rect.y + pad;

        GUI.Label(new Rect(x, y, w, headerH), $"Atributos · Nivel {stats.Level}", inventoryBoxHeadingStyle);
        y += headerH;
        GUI.Label(new Rect(x, y, w, rowH),
            stats.Level >= BossXp.MaxLevel ? "Experiencia: nivel máximo por ahora" : $"Experiencia: {guild.PlayerExperience} de {BossXp.ToNextLevel(stats.Level)}",
            inventoryDimNoteStyle);
        y += rowH;
        GUI.Label(new Rect(x, y, w, rowH),
            $"Puntos sin gastar: {stats.Unspent} de {StatRules.PointsAt(stats.Level)} · máximo por atributo {stats.Cap}", inventoryDimNoteStyle);
        y += rowH;

        for (int i = 0; i < StatBlock.Count; i++)
        {
            var stat = (Stat)i;
            var row = new Rect(x, y, w, rowH);
            float labelW = Mathf.Max(0f, w - valueW - btn * 2f - pad);
            GUI.Label(new Rect(x, y, labelW, rowH), DisplayText.Of(stat), inventoryStatLeftStyle);
            string value = stats[stat] > StatTuning.SoftCapFrom ? $"{stats[stat]} (vale {stats.E(stat):0.#})" : stats[stat].ToString();
            GUI.Label(new Rect(x + labelW, y, valueW, rowH), value, inventoryStatRightStyle);
            float bx = x + labelW + valueW + pad;
            GUI.enabled = stats.CanRefund(stat);
            if (GUI.Button(new Rect(bx, y, btn, btn), "−", UiTheme.Button)) stats.Refund(stat);
            GUI.enabled = stats.CanSpend(stat);
            if (GUI.Button(new Rect(bx + btn, y, btn, btn), "+", UiTheme.Button)) stats.Spend(stat);
            GUI.enabled = true;
            if (row.Contains(mousePos)) hoveredTextTip = StatGives(stat);
            y += rowH;
        }

        y += rowH * 0.5f;
        var main = guild.PlayerGear.MainHand?.Weapon;
        string potency = main != null ? $" · potencia con el arma {StatRules.Potency(stats, main):0.00}" : "";
        GUI.Label(new Rect(x, y, w, rect.yMax - y - pad),
            $"Vida {StatRules.MaxHealth(stats):0} · vigor {StatRules.MaxVigor(stats):0} · maná {StatRules.MaxMana(stats):0}\n"
            + $"Crítico {StatRules.CritChance(stats):P1} (físico ×{StatRules.CritMultiplier(stats, false):0.00}, mágico ×{StatRules.CritMultiplier(stats, true):0.00})" + potency,
            inventoryStatLeftStyle);
    }

    // One line on what each stat gives (docs/borradores/estadisticas.md); the arena's panel C lists the full effects.
    static string StatGives(Stat stat)
    {
        switch (stat)
        {
            case Stat.Strength: return "Fuerza: daño de armas pesadas, empuje, bloqueo y carga.";
            case Stat.Dexterity: return "Destreza: velocidad de ataque, paso rápido, correr y crítico físico.";
            case Stat.Intelligence: return "Inteligencia: maná y daño de hechizos.";
            case Stat.Wisdom: return "Sabiduría: recuperación de maná, curación y resistencia a estados.";
            case Stat.Constitution: return "Constitución: vida, vigor, aplomo y resistencia a estados.";
            case Stat.Charisma: return "Carisma: aún no da nada en combate.";
            default: return "Suerte: probabilidad de crítico.";
        }
    }
}
