using AdventurersGuild.Core;
using UnityEngine;

// The inventory's "Atributos" page: the Boss's seven stats with + and - buttons, like the arena's build panel, and what they give.
// The jobs moved to their own page (GuildBootstrap.InventoryJobs.cs).
public partial class GuildBootstrap
{
    const float InventoryStatsPageRowHeight = 26f, InventoryStatsPageButtonSize = 24f, InventoryStatsPageValueWidth = 70f;
    const float InventoryStatsXpBarHeight = 22f;
    const int InventoryStatsSummaryColumns = 4;
    const float InventoryJobRowHeight = 18f, InventoryJobMinRowHeight = 12f, InventoryJobRowGap = 2f, InventoryJobBarHeight = 15f;
    const float InventoryJobNameWidth = 96f, InventoryJobLevelWidth = 54f;
    const float HudXpBarWidth = 360f, HudXpBarHeight = 18f, HudXpBarBottomMargin = 6f, HudXpBarSideMargin = 16f;
    const float XpBarBorderWidth = 1f;

    static readonly Color XpBarTrackColor = new Color(0.05f, 0.08f, 0.13f, 0.85f);
    static readonly Color XpBarFillColor = new Color(0.46f, 0.34f, 0.78f, 0.94f);
    static readonly Color GatherXpBarFillColor = new Color(0.76f, 0.52f, 0.22f, 0.94f);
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
        var me = guild.PlayerAdventurer;
        bool atCap = stats.Level >= (me?.LevelCap ?? BossXp.MaxLevel);
        bool byRank = me != null && me.LevelCap < BossXp.MaxLevel;
        int need = atCap ? 0 : BossXp.ToNextLevel(stats.Level);
        float share = atCap ? 1f : (need > 0 ? Mathf.Clamp01((float)guild.PlayerExperience / need) : 1f);
        string label = atCap
            ? Loc.IsEnglish
                ? $"Level {stats.Level} · " + (byRank ? $"promote to Rank {me.Rank + 1} to advance" : "alpha cap reached")
                : $"Nivel {stats.Level} · " + (byRank ? $"asciende a rango {me.Rank + 1} para seguir" : "máximo por ahora")
            : Loc.IsEnglish
                ? $"Level {stats.Level} · {guild.PlayerExperience} / {need} XP"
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

    // Draws one thin job experience bar (the Oficios page).
    void DrawJobExperienceBar(Rect rect, int current, int need, bool atCap)
    {
        if (rect.width <= 2f || rect.height <= 2f) return;
        EnsureXpBarStyles();

        float share = atCap ? 1f : (need > 0 ? Mathf.Clamp01((float)current / need) : 1f);
        string label = atCap ? Loc.T("máximo", "max") : $"{current} / {need}";

        DrawSolidRect(rect, XpBarTrackColor);
        float innerW = Mathf.Max(0f, (rect.width - XpBarBorderWidth * 2f) * share);
        float innerH = Mathf.Max(0f, rect.height - XpBarBorderWidth * 2f);
        if (innerW > 0.5f && innerH > 0.5f)
        {
            DrawSolidRect(new Rect(rect.x + XpBarBorderWidth, rect.y + XpBarBorderWidth, innerW, innerH), GatherXpBarFillColor);
            DrawSolidRect(new Rect(rect.x + XpBarBorderWidth, rect.y + XpBarBorderWidth, innerW, Mathf.Max(1f, innerH / 3f)), XpBarHighlightColor);
        }
        DrawRectOutline(rect, UiTheme.BorderColor, XpBarBorderWidth);

        Color prev = GUI.color;
        GUI.color = XpBarShadowColor;
        GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), label, xpBarHudLabelStyle);
        GUI.color = Color.white;
        GUI.Label(rect, label, xpBarHudLabelStyle);
        GUI.color = prev;
    }

    // Thin bottom experience bar visible while playing as the Boss; hides when a full-screen or modal menu is open.
    void DrawHudExperienceBar()
    {
        if (guild == null || building || showPause || showInventoryMenu || showBossMenu || showStorageMenu || showShowcaseMenu
            || openShop != null || showContractsMenu
            || showPartyNote || showPlotNote || showTradeNote || counterMode || ReturnSummaryOpen || MapOpen)
            return;

        float s = UiTheme.Scale;
        float barW = Mathf.Min(Mathf.Round(HudXpBarWidth * s), Screen.width - Mathf.Round(HudXpBarSideMargin * 2f * s));
        float barH = Mathf.Round(HudXpBarHeight * s);
        float bottom = Mathf.Round(HudXpBarBottomMargin * s);
        var rect = new Rect((Screen.width - barW) * 0.5f, Screen.height - barH - bottom, barW, barH);
        DrawBossExperienceBar(rect, compact: true);
        DrawSkillChoiceHint();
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

        string className = guild.ClassPending ? Loc.T("Sin clase", "Unassigned") : DisplayText.Of(guild.PlayerClass);
        GUI.Label(new Rect(x, y, w, headerH), Loc.IsEnglish ? $"Attributes · {className} · Level {stats.Level}" : $"Atributos · {className} · Nivel {stats.Level}", inventoryBoxHeadingStyle);
        y += headerH + barGap * 0.5f;
        DrawBossExperienceBar(new Rect(x, y, w, barH), compact: false);
        y += barH + barGap;
        GUI.Label(new Rect(x, y, w, rowH),
            Loc.IsEnglish
                ? $"Unspent points: {stats.Unspent} of {StatRules.PointsAt(stats.Level)} · stat cap {stats.Cap}"
                : $"Puntos sin gastar: {stats.Unspent} de {StatRules.PointsAt(stats.Level)} · máximo por atributo {stats.Cap}",
            inventoryDimNoteStyle);
        y += rowH;

        for (int i = 0; i < StatBlock.Count; i++)
        {
            var stat = (Stat)i;
            var row = new Rect(x, y, w, rowH);
            float labelW = Mathf.Min(Mathf.Round(102f * s), w * 0.25f);
            float effectW = Mathf.Max(0f, w - labelW - valueW - btn * 2f - pad * 2f);
            GUI.Label(new Rect(x, y, labelW, rowH), DisplayText.Of(stat), inventoryStatLeftStyle);
            if (effectW > 40f * s)
                GUI.Label(new Rect(x + labelW + pad * 0.5f, y, effectW, rowH), StatShortEffect(stat), inventoryDimNoteStyle);
            string value = stats[stat] > StatTuning.SoftCapFrom
                ? Loc.IsEnglish ? $"{stats[stat]} (eff. {stats.E(stat):0.#})" : $"{stats[stat]} (vale {stats.E(stat):0.#})"
                : stats[stat].ToString();
            GUI.Label(new Rect(x + labelW + effectW + pad, y, valueW, rowH), value, inventoryStatRightStyle);
            float bx = x + labelW + effectW + pad + valueW + pad;
            GUI.enabled = stats.CanRefund(stat);
            if (GUI.Button(new Rect(bx, y, btn, btn), "−", UiTheme.Button) && stats.Refund(stat)) RefreshBossHoloPanel();
            GUI.enabled = stats.CanSpend(stat);
            if (GUI.Button(new Rect(bx + btn, y, btn, btn), "+", UiTheme.Button)) SpendPlayerStat(stat);
            GUI.enabled = true;
            if (row.Contains(mousePos)) hoveredTextTip = StatGives(stat);
            y += rowH;
        }

        // What the points give, as label and value cells in the same two rows the old run-on sentence took.
        y += rowH * 0.5f;
        var main = guild.PlayerGear.MainHand?.Weapon;
        float cellGap = pad * 2f;
        float cellW = Mathf.Max(0f, (w - cellGap * (InventoryStatsSummaryColumns - 1)) / InventoryStatsSummaryColumns);
        Rect SummaryCell(int column, int line) => new Rect(x + column * (cellW + cellGap), y + line * rowH, cellW, rowH);
        DrawStatRow(SummaryCell(0, 0), Loc.T("Vida", "Health"), $"{StatRules.MaxHealth(stats):0}");
        DrawStatRow(SummaryCell(1, 0), Loc.T("Resistencia", "Stamina"), $"{StatRules.MaxStamina(stats):0}");
        var (resource, _, resourceMax) = BossResource();
        if (resource is SkillResource kind)
            DrawStatRow(SummaryCell(2, 0), DisplayText.Of(kind), $"{resourceMax:0}");
        if (main != null)
            DrawStatRow(SummaryCell(3, 0), Loc.T("Potencia arma", "Weapon power"), $"{StatRules.Potency(stats, main):0.00}");
        DrawStatRow(SummaryCell(0, 1), Loc.T("Crítico", "Crit chance"), $"{StatRules.CritChance(stats):P1}");
        DrawStatRow(SummaryCell(1, 1), Loc.T("Crít. físico", "Phys. crit"), $"×{StatRules.CritMultiplier(stats, false):0.00}");
        DrawStatRow(SummaryCell(2, 1), Loc.T("Crít. mágico", "Magic crit"), $"×{StatRules.CritMultiplier(stats, true):0.00}");
    }

    static string StatShortEffect(Stat stat) => Loc.IsEnglish
        ? stat switch
        {
            Stat.Strength => "Heavy weapons, stagger, block",
            Stat.Dexterity => "Attack speed, dodge, phys. crit",
            Stat.Intelligence => "Max mana & spell power",
            Stat.Wisdom => "Mana regen, heals & status res.",
            Stat.Constitution => "Health, poise & status res.",
            Stat.Charisma => "Social (no combat effect yet)",
            _ => "Critical hit chance",
        }
        : stat switch
    {
        Stat.Strength => "Armas pesadas, empuje, bloqueo",
        Stat.Dexterity => "Vel. ataque, esquive, crít. físico",
        Stat.Intelligence => "Maná máx. y daño mágico",
        Stat.Wisdom => "Regen. maná, curación y res.",
        Stat.Constitution => "Vida, aplomo y resistencia",
        Stat.Charisma => "Social / sin efecto en combate",
        _ => "Probabilidad de crítico",
    };

    // One line on what each stat gives (docs/borradores/estadisticas.md); the arena's panel C lists the full effects.
    static string StatGives(Stat stat)
    {
        if (Loc.IsEnglish)
        {
            return stat switch
            {
                Stat.Strength => "Strength: heavy weapon damage, knockback, blocking, and charge speed.",
                Stat.Dexterity => "Dexterity: attack speed, dodge step, sprint speed, and physical crit.",
                Stat.Intelligence => "Intelligence: maximum mana and spell damage.",
                Stat.Wisdom => "Wisdom: mana recovery, healing output, and status resistance.",
                Stat.Constitution => "Constitution: max health, stagger poise, and status resistance.",
                Stat.Charisma => "Charisma: does not affect combat yet.",
                _ => "Luck: critical hit chance.",
            };
        }
        switch (stat)
        {
            case Stat.Strength: return "Fuerza: daño de armas pesadas, empuje, bloqueo y carga.";
            case Stat.Dexterity: return "Destreza: velocidad de ataque, paso rápido, correr y crítico físico.";
            case Stat.Intelligence: return "Inteligencia: maná y daño de hechizos.";
            case Stat.Wisdom: return "Sabiduría: recuperación de maná, curación y resistencia a estados.";
            case Stat.Constitution: return "Constitución: vida, aplomo y resistencia a estados.";
            case Stat.Charisma: return "Carisma: aún no da nada en combate.";
            default: return "Suerte: probabilidad de crítico.";
        }
    }
}
