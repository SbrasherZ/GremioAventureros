using AdventurersGuild.Core;
using UnityEngine;

// The inventory's "Atributos" page: the Boss's seven stats with + and - buttons, like the arena's build panel, and what they give.
public partial class GuildBootstrap
{
    const float InventoryStatsPageRowHeight = 26f, InventoryStatsPageButtonSize = 24f, InventoryStatsPageValueWidth = 70f;
    const float InventoryStatsXpBarHeight = 22f;
    const float HudXpBarWidth = 360f, HudXpBarHeight = 18f, HudXpBarBottomMargin = 6f, HudXpBarSideMargin = 16f;
    const float XpBarBorderWidth = 1f;

    static readonly Color XpBarTrackColor = new Color(0.05f, 0.08f, 0.13f, 0.85f);
    static readonly Color XpBarFillColor = new Color(0.46f, 0.34f, 0.78f, 0.94f);
    static readonly Color XpBarHighlightColor = new Color(1f, 1f, 1f, 0.22f);
    static readonly Color XpBarShadowColor = new Color(0f, 0f, 0f, 0.85f);

    GUIStyle xpBarLabelStyle, xpBarHudLabelStyle;
    int xpBarStylesVersion = -1;

    void EnsureXpBarStyles()
    {
        if (xpBarLabelStyle != null && xpBarStylesVersion == UiTheme.Version) return;
        xpBarStylesVersion = UiTheme.Version;
        float s = UiTheme.Scale;

        xpBarLabelStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = Mathf.RoundToInt(12f * s),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(4, 4, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(xpBarLabelStyle, Color.white);

        xpBarHudLabelStyle = new GUIStyle(xpBarLabelStyle)
        {
            fontSize = Mathf.RoundToInt(11f * s),
        };
    }

    // Draws the Boss's experience bar (shared by the Atributos page and the thin bottom Guild HUD bar).
    void DrawBossExperienceBar(Rect rect, bool compact)
    {
        if (guild == null || rect.width <= 2f || rect.height <= 2f) return;
        EnsureXpBarStyles();

        var stats = guild.PlayerStats;
        bool atCap = stats.Level >= BossXp.MaxLevel;
        int need = atCap ? 0 : BossXp.ToNextLevel(stats.Level);
        float share = atCap ? 1f : (need > 0 ? Mathf.Clamp01((float)guild.PlayerExperience / need) : 1f);
        string label = atCap
            ? $"Nivel {stats.Level} · máximo por ahora"
            : $"Nivel {stats.Level} · {guild.PlayerExperience} / {need} exp";

        DrawSolidRect(rect, XpBarTrackColor);
        float innerW = Mathf.Max(0f, (rect.width - XpBarBorderWidth * 2f) * share);
        float innerH = Mathf.Max(0f, rect.height - XpBarBorderWidth * 2f);
        if (innerW > 0.5f && innerH > 0.5f)
        {
            DrawSolidRect(new Rect(rect.x + XpBarBorderWidth, rect.y + XpBarBorderWidth, innerW, innerH), XpBarFillColor);
            DrawSolidRect(new Rect(rect.x + XpBarBorderWidth, rect.y + XpBarBorderWidth, innerW, Mathf.Max(1f, innerH / 3f)), XpBarHighlightColor);
        }
        DrawRectOutline(rect, UiTheme.BorderColor, XpBarBorderWidth);

        var style = compact ? xpBarHudLabelStyle : xpBarLabelStyle;
        Color prev = GUI.color;
        GUI.color = XpBarShadowColor;
        GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), label, style);
        GUI.color = Color.white;
        GUI.Label(rect, label, style);
        GUI.color = prev;
    }

    // Thin bottom experience bar visible while playing as the Boss; hides when a full-screen or modal menu is open.
    void DrawHudExperienceBar()
    {
        if (guild == null || showPause || showInventoryMenu || showBossMenu || showStorageMenu
            || openShop != null || openPlotSign != null || CaseMenuShown || showContractsMenu
            || showPartyNote || showPlotNote || counterMode || ReturnSummaryOpen || MapOpen)
            return;

        float s = UiTheme.Scale;
        float barW = Mathf.Min(Mathf.Round(HudXpBarWidth * s), Screen.width - Mathf.Round(HudXpBarSideMargin * 2f * s));
        float barH = Mathf.Round(HudXpBarHeight * s);
        float bottom = Mathf.Round(HudXpBarBottomMargin * s);
        var rect = new Rect((Screen.width - barW) * 0.5f, Screen.height - barH - bottom, barW, barH);
        DrawBossExperienceBar(rect, compact: true);
    }

    void DrawInventoryStatsPage(Rect rect, Vector2 mousePos, ref string hoveredTextTip)
    {
        float s = UiTheme.Scale;
        var stats = guild.PlayerStats;
        float pad = Mathf.Round(InventoryStatsPadH * s);
        float headerH = Mathf.Round(InventorySectionHeaderHeight * s);
        float rowH = Mathf.Round(InventoryStatsPageRowHeight * s);
        float barH = Mathf.Round(InventoryStatsXpBarHeight * s);
        float barGap = Mathf.Round(InventorySmallGap * s);
        float btn = Mathf.Round(InventoryStatsPageButtonSize * s);
        float valueW = Mathf.Round(InventoryStatsPageValueWidth * s);

        GUI.Box(rect, GUIContent.none, UiTheme.Window);
        float x = rect.x + pad, w = Mathf.Max(0f, rect.width - pad * 2f), y = rect.y + pad;

        GUI.Label(new Rect(x, y, w, headerH), $"Atributos · Nivel {stats.Level}", inventoryBoxHeadingStyle);
        y += headerH + barGap * 0.5f;
        DrawBossExperienceBar(new Rect(x, y, w, barH), compact: false);
        y += barH + barGap;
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
