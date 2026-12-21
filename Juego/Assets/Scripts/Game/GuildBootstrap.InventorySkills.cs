using AdventurersGuild.Core;
using UnityEngine;

// The inventory's "Habilidades" page (DECISIONES 2026-11-30): the player's five skills, with the ones still to choose, and their
// passives. Choices are final except for "Reasignar", free inside the guild during the beta.
public partial class GuildBootstrap
{
    const float SkillsListShare = 0.5f; // of the page width; the passives take the rest
    const float SkillsButtonWidth = 92f, SkillsButtonHeight = 26f, SkillsKeyWidth = 26f, SkillsRankWidth = 40f, SkillsRowGap = 6f;
    const float SkillsReassignWidth = 110f;
    const float SkillHintHeight = 24f;

    Vector2 skillsScroll, passivesScroll;

    bool PlayerInsideGuild => player && GuildHall.RoomAt(player.transform.position) != null;
    bool CanReassign => ProgressionTuning.FreeReassign && PlayerInsideGuild;

    void DrawInventorySkillsPage(Rect rect, Vector2 mousePos, ref string hoveredTextTip)
    {
        float s = UiTheme.Scale;
        if (guild.ClassPending)
        {
            GUI.Box(rect, GUIContent.none, UiTheme.Window);
            GUI.Label(rect, Loc.T("Primero verifica tu clase en el Cristal de vocación", "Choose your class at the Vocation Crystal first"), inventoryCenteredHeadingStyle);
            return;
        }
        float gap = Mathf.Round(InventoryColGap * s);
        float leftW = Mathf.Round((rect.width - gap) * SkillsListShare);
        DrawSkillList(new Rect(rect.x, rect.y, leftW, rect.height), s, mousePos, ref hoveredTextTip);
        DrawPassiveList(new Rect(rect.x + leftW + gap, rect.y, rect.width - leftW - gap, rect.height), s, mousePos, ref hoveredTextTip);
    }

    void DrawSkillList(Rect rect, float s, Vector2 outerMousePos, ref string hoveredTextTip)
    {
        var body = UiTheme.WindowText;
        float btnW = Mathf.Round(SkillsButtonWidth * s), btnH = Mathf.Round(SkillsButtonHeight * s);
        int level = guild.PlayerStats.Level, chosen = guild.PlayerSkillPicks.Count, pending = guild.PendingSkillChoices;
        var order = SkillChoice.Order(guild.PlayerClass, guild.PlayerSkillPicks);
        bool pointerInPane = rect.Contains(outerMousePos);

        GUILayout.BeginArea(rect, UiTheme.Window);
        GUILayout.BeginHorizontal();
        UiTheme.Figure(
            Loc.IsEnglish ? $"{DisplayText.Of(guild.PlayerClass)} Skills" : $"Habilidades de {DisplayText.Of(guild.PlayerClass)}",
            pending > 0
                ? Loc.IsEnglish ? $"{pending} to pick" : $"{pending} para elegir"
                : Loc.IsEnglish ? $"{Mathf.Min(chosen, SkillChoice.Earned(level))} of {SkillChoice.Options(guild.PlayerClass).Length} picked" : $"{Mathf.Min(chosen, SkillChoice.Earned(level))} de {SkillChoice.Options(guild.PlayerClass).Length} elegidas",
            NextSkillChoice(level), body, pending > 0 ? UiTheme.Tone.Good : UiTheme.Tone.Plain);
        if (ReassignButton(chosen > 0, s) && guild.ReassignSkills()) { Save(); RefreshBossHoloPanel(); }
        GUILayout.EndHorizontal();

        skillsScroll = GUILayout.BeginScrollView(skillsScroll, GUILayout.ExpandHeight(true));
        for (int i = 0; i < order.Length; i++)
        {
            var r = order[i];
            bool last = i == order.Length - 1, option = !last && i > chosen;
            GUILayout.Space(Mathf.Round(SkillsRowGap * s));
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            UiTheme.ButtonRowCell(option ? "·" : (i + 1).ToString(), body, Mathf.Round(SkillsKeyWidth * s), btnH, UiTheme.Tone.Dim, TextAnchor.MiddleCenter, true);
            UiTheme.ButtonRowCell(DisplayText.Skill(r), body, 0f, btnH, option && pending == 0 ? UiTheme.Tone.Dim : UiTheme.Tone.Plain, bold: true);
            if (option && pending > 0)
            {
                if (UiTheme.FitButton(Loc.T("Elegir", "Pick"), UiTheme.Button, btnW, btnH)) ChoosePlayerSkill(r.Id);
            }
            else
            {
                bool ready = last ? level >= SkillTuning.UnlockLevels[i] : !option;
                string state = option
                    ? Loc.T("Sin elegir", "Unpicked")
                    : i == 0 ? Loc.T("Fija", "Core")
                    : !last ? Loc.T("Elegida", "Learned")
                    : ready ? Loc.T("Definitiva", "Ultimate")
                    : Loc.T($"Nivel {SkillTuning.UnlockLevels[i]}", $"Lv. {SkillTuning.UnlockLevels[i]}");
                UiTheme.ButtonRowCell(state, body, btnW, btnH, ready ? UiTheme.Tone.Good : UiTheme.Tone.Dim, TextAnchor.MiddleRight);
            }
            GUILayout.EndHorizontal();
            UiTheme.Note(DisplayText.SkillBlurb(r), body, UiTheme.Tone.Plain);
            UiTheme.Note(DisplayText.SkillFacts(r), body);
            GUILayout.EndVertical();
            Rect rowRect = GUILayoutUtility.GetLastRect();
            if (pointerInPane && Event.current != null && Event.current.type != EventType.Layout && rowRect.Contains(Event.current.mousePosition))
                hoveredTextTip = BossSkillTooltip(r);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // Internal (tests).
    internal bool ChoosePlayerSkill(string id)
    {
        if (!guild.ChooseSkill(id)) return false;
        Save();
        RefreshBossHoloPanel();
        return true;
    }

    static string NextSkillChoice(int level)
    {
        for (int i = 1; i < SkillTuning.UnlockLevels.Length; i++)
            if (level < SkillTuning.UnlockLevels[i])
                return i < SkillTuning.UnlockLevels.Length - 1
                    ? Loc.T($"Próxima elección: nivel {SkillTuning.UnlockLevels[i]}", $"Next unlock: Level {SkillTuning.UnlockLevels[i]}")
                    : Loc.T($"La Definitiva llega en el nivel {SkillTuning.UnlockLevels[i]}", $"Ultimate unlocks at Level {SkillTuning.UnlockLevels[i]}");
        return Loc.T("Teclas 1 a 5, en el orden en que las elegiste", "Keys 1–5 in the order you unlocked them");
    }

    void DrawPassiveList(Rect rect, float s, Vector2 outerMousePos, ref string hoveredTextTip)
    {
        var body = UiTheme.WindowText;
        float btnW = Mathf.Round(SkillsButtonWidth * s), btnH = Mathf.Round(SkillsButtonHeight * s);
        var build = guild.PlayerPassives;
        bool pointerInPane = rect.Contains(outerMousePos);

        GUILayout.BeginArea(rect, UiTheme.Window);
        GUILayout.BeginHorizontal();
        UiTheme.Figure(
            Loc.T("Puntos de pasiva", "Passive points"),
            Loc.T($"{build.Left} sin gastar", $"{build.Left} unspent"),
            Loc.IsEnglish
                ? $"1 per level from Lv. 2 · rank costs: {string.Join(", ", PassiveTuning.RankCost)}"
                : $"Uno por nivel desde el 2 · cada rango cuesta {string.Join(", ", PassiveTuning.RankCost)}",
            body, build.Left > 0 ? UiTheme.Tone.Good : UiTheme.Tone.Plain);
        if (ReassignButton(build.Spent > 0, s) && guild.ReassignPassives()) { Save(); RefreshBossHoloPanel(); }
        GUILayout.EndHorizontal();

        passivesScroll = GUILayout.BeginScrollView(passivesScroll, GUILayout.ExpandHeight(true));
        bool? general = null;
        foreach (var d in PassiveCatalog.All)
        {
            if (!build.Usable(d.Id)) continue;
            if (general != (d.Class == null))
                UiTheme.Block(d.Class == null ? Loc.T("Generales", "General") : Loc.IsEnglish ? DisplayText.Of(guild.PlayerClass) : $"De {DisplayText.Of(guild.PlayerClass)}", body);
            general = d.Class == null;
            int rank = build.Rank(d.Id);
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            UiTheme.ButtonRowCell(DisplayText.Of(d.Id), body, 0f, btnH, rank > 0 ? UiTheme.Tone.Plain : UiTheme.Tone.Dim, bold: true);
            UiTheme.ButtonRowCell($"{rank}/{PassiveTuning.Ranks}", body, Mathf.Round(SkillsRankWidth * s), btnH, rank > 0 ? UiTheme.Tone.Good : UiTheme.Tone.Dim, TextAnchor.MiddleRight);
            GUILayout.Space(Mathf.Round(SkillsRowGap * s));
            if (rank == PassiveTuning.Ranks) UiTheme.ButtonRowCell(Loc.T("Al máximo", "Maxed"), body, btnW, btnH, UiTheme.Tone.Good, TextAnchor.MiddleRight);
            else
            {
                GUI.enabled = build.CanRaise(d.Id);
                if (UiTheme.FitButton(Loc.T($"Subir ({PassiveTuning.RankCost[rank]})", $"Raise ({PassiveTuning.RankCost[rank]})"), GUI.enabled ? UiTheme.Button : UiTheme.ButtonOff, btnW, btnH) && build.Raise(d.Id)) { Save(); RefreshBossHoloPanel(); }
                GUI.enabled = true;
            }
            GUILayout.EndHorizontal();
            UiTheme.Note(Sentence(DisplayText.Describe(d.Id, rank)), body, rank > 0 ? UiTheme.Tone.Plain : UiTheme.Tone.Dim);
            if (rank > 0 && rank < PassiveTuning.Ranks) UiTheme.Note(Loc.T("Próximo: ", "Next: ") + DisplayText.Describe(d.Id, rank + 1), body);
            GUILayout.EndVertical();
            Rect rowRect = GUILayoutUtility.GetLastRect();
            if (pointerInPane && Event.current != null && Event.current.type != EventType.Layout && rowRect.Contains(Event.current.mousePosition))
                hoveredTextTip = DisplayText.PassiveTooltip(d.Id, rank, build.Left);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    static string Sentence(string s) => s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : s;

    // The "Reasignar" button of one list; switched off, with the reason under it, outside the guild.
    bool ReassignButton(bool anything, float s)
    {
        if (!anything || !ProgressionTuning.FreeReassign) return false;
        float w = Mathf.Round(SkillsReassignWidth * s);
        GUILayout.BeginVertical(GUILayout.Width(w));
        bool can = CanReassign;
        GUI.enabled = can;
        bool clicked = UiTheme.FitButton(Loc.T("Reasignar", "Reset"), can ? UiTheme.Button : UiTheme.ButtonOff, w, Mathf.Round(SkillsButtonHeight * s));
        GUI.enabled = true;
        UiTheme.Note(can ? Loc.T("Gratis en el gremio", "Free in the guild") : Loc.T("Solo en el gremio", "Guild only"), UiTheme.WindowText, anchor: TextAnchor.UpperCenter);
        GUILayout.EndVertical();
        return clicked;
    }

    // Over the item bar while a skill is waiting to be chosen.
    void DrawSkillChoiceHint()
    {
        int pending = guild.PendingSkillChoices;
        if (pending == 0) return;
        float s = UiTheme.Scale;
        float w = Mathf.Round(HudXpBarWidth * s), h = Mathf.Round(SkillHintHeight * s);
        var r = new Rect((Screen.width - w) * 0.5f, QuickBarHud.Bounds(false).y - h - Mathf.Round(InventoryHudGap * s), w, h);
        DrawSolidRect(r, XpBarTrackColor);
        DrawRectOutline(r, UiTheme.AccentColor, XpBarBorderWidth);
        EnsureXpBarStyles();
        string msg = Loc.IsEnglish
            ? (pending == 1 ? "New skill unlock ready · Tab → Skills" : $"{pending} skill unlocks ready · Tab → Skills")
            : (pending == 1 ? "Tienes una habilidad para elegir · Tab, Habilidades" : $"Tienes {pending} habilidades para elegir · Tab, Habilidades");
        GUI.Label(r, msg, xpBarLabelStyle);
    }
}
