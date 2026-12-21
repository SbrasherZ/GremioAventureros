using AdventurersGuild.Core;
using UnityEngine;

// Inventory page "Expresividad" (DECISIONES 2026-11-24): the player picks the idle stance their figure holds while standing
// still and how it holds the floor sit of "Descansar". The live preview of the inventory plays the choice; it is kept in
// the save (PlayerLook.IdleStance / SitStyle) and applied to the player's body; also the resting face (FaceMoods, 2026-11-25).
public partial class GuildBootstrap
{
    const float ExpressionListShare = 0.42f; // of the page width, beside the preview
    const float ExpressionRowHeight = 24f;
    const float ExpressionHeadingHeight = 24f;
    const float ExpressionCureButtonHeight = 28f;
    const float ExpressionNoteHeight = 18f;

    void DrawInventoryExpressionPage(Rect rect)
    {
        float s = UiTheme.Scale;
        float gap = Mathf.Round(InventoryColGap * s);
        float listW = Mathf.Round(rect.width * ExpressionListShare);
        InventoryPreviewDraw(new Rect(rect.x, rect.y, rect.width - listW - gap, rect.height));

        var look = guild?.PlayerLook;
        var list = new Rect(rect.xMax - listW, rect.y, listW, rect.height);
        GUI.Box(list, GUIContent.none, UiTheme.Window);
        if (look == null) return;

        float pad = Mathf.Round(8f * s);
        float rowH = Mathf.Round(ExpressionRowHeight * s);
        float headH = Mathf.Round(ExpressionHeadingHeight * s);
        float x = list.x + pad, w = list.width - pad * 2f, y = list.y + pad;

        GUI.Label(new Rect(x, y, w, headH), Loc.T("De pie", "Standing pose"), inventoryBoxHeadingStyle);
        y += headH;
        string stance = IdleStances.ValidStance(look.IdleStance, look.Female);
        foreach (var name in IdleStances.StancesFor(look.Female))
        {
            if (ExpressionOption(new Rect(x, y, w, rowH), name, name == stance)) ChooseIdleStance(name);
            y += rowH;
        }

        y += pad;
        GUI.Label(new Rect(x, y, w, headH), Loc.T("Sentado (Descansar)", "Sitting pose (Rest)"), inventoryBoxHeadingStyle);
        y += headH;
        string sit = IdleStances.ValidSit(look.SitStyle, look.Female);
        foreach (var name in IdleStances.SitsFor(look.Female))
        {
            if (ExpressionOption(new Rect(x, y, w, rowH), name, name == sit)) ChooseSitStyle(name);
            y += rowH;
        }

        // Resting face: two columns, the list is long
        y += pad;
        GUI.Label(new Rect(x, y, w, headH), Loc.T("Cara de reposo", "Resting expression"), inventoryBoxHeadingStyle);
        y += headH;
        int mood = FaceMoods.ValidMood(look.Get(FaceMoods.LookId));
        float colW = (w - pad) * 0.5f;
        for (int i = 0; i < FaceMoods.Moods.Length; i++)
        {
            var r = new Rect(x + (i % 2) * (colW + pad), y + (i / 2) * rowH, colW, rowH);
            if (ExpressionChoice(r, DisplayText.FaceMood(FaceMoods.Moods[i].Id, look.Female), i == mood)) ChooseFaceMood(i);
        }

        // Temple scar healing: removes battle scars (1, 2, 3, 9) and keeps tattoos.
        int moodRows = (FaceMoods.Moods.Length + 1) / 2;
        y += moodRows * rowH + pad;
        float cureBtnH = Mathf.Round(ExpressionCureButtonHeight * s);
        float noteH = Mathf.Round(ExpressionNoteHeight * s);
        bool hasScars = ScarRules.HasScars(look);
        bool hasTemple = guild.FinishedSiteCount(GuildSiteKind.Temple) > 0;
        int payerCopper = guild.PlayerCopper;
        bool hasCopper = payerCopper >= Guild.TempleCureCost;
        bool canCure = hasScars && hasTemple && hasCopper && !inventoryHost;
        string cureReason = inventoryHost ? Loc.T("El Templo está en el gremio", "Visit the guild Temple to heal")
            : !hasScars ? Loc.T("Sin cicatrices que curar", "No scars to heal")
            : !hasTemple ? Loc.T("Requiere un Templo terminado", "Requires a completed Temple")
            : !hasCopper ? Loc.IsEnglish ? $"Need {Guild.TempleCureCost - payerCopper} more copper" : $"Faltan {Guild.TempleCureCost - payerCopper} cobre"
            : null;
        bool prevEnabled = GUI.enabled;
        GUI.enabled = prevEnabled && canCure;
        if (UiTheme.FitButton(new Rect(x, y, w, cureBtnH),
            Loc.IsEnglish ? $"Heal scars at the Temple ({Guild.TempleCureCost}c)" : $"Curar cicatrices en el Templo ({Guild.TempleCureCost} cobre)",
            UiTheme.Button))
            CureBossScars();
        GUI.enabled = prevEnabled;
        if (cureReason != null)
            GUI.Label(new Rect(x, y + cureBtnH + Mathf.Round(2f * s), w, noteH), cureReason, inventoryDimNoteStyle);
    }

    // Internal (tests): heals battle scars on the player via the guild Temple, refreshes preview and body, and saves.
    internal bool CureBossScars()
    {
        if (guild == null || !guild.CureBossScars()) return false;
        var look = guild.PlayerLook;
        if (inventoryPreviewFigure && inventoryPreviewFigure.Human) inventoryPreviewFigure.Human.RefreshMarks(look);
        else inventoryPreviewDirty = true;
        SpawnPlayerBody();
        Save();
        Log(AdventurerMode
            ? $"El Templo curó las cicatrices de {guild.PlayerAdventurer.ShownName} ({Currency.Format(Guild.TempleCureCost)})"
            : $"El Templo curó las cicatrices del Jefe ({Currency.Format(Guild.TempleCureCost)})");
        return true;
    }

    bool ExpressionChoice(Rect r, string label, bool chosen)
    {
        var prev = GUI.contentColor;
        GUI.contentColor = chosen ? UiTheme.AccentColor : Color.white;
        bool clicked = UiTheme.FitButton(r, (chosen ? "● " : "○ ") + label, UiTheme.Button);
        GUI.contentColor = prev;
        return clicked;
    }

    // Internal (tests): the face the Boss keeps at rest (FaceMoods), on the preview and on the body; kept in the look.
    internal void ChooseFaceMood(int mood)
    {
        var look = guild?.PlayerLook;
        if (look == null) return;
        look.Set(FaceMoods.LookId, FaceMoods.ValidMood(mood));
        if (inventoryPreviewFigure != null) inventoryPreviewFigure.SetFaceMood(mood);
        if (playerFigure != null) playerFigure.SetFaceMood(mood);
        Save();
    }

    bool ExpressionOption(Rect r, string id, bool chosen) => ExpressionChoice(r, DisplayText.Stance(id), chosen);

    // Internal (tests): picking a stance stands the preview up if it was sitting, so it shows the stance.
    internal void ChooseIdleStance(string name)
    {
        var look = guild?.PlayerLook;
        if (look == null) return;
        look.IdleStance = IdleStances.ValidStance(name, look.Female);
        if (inventoryPreviewFigure != null)
        {
            var st = inventoryPreviewFigure.Clips?.State;
            if (st == FigureClips.ClipState.SitDown || st == FigureClips.ClipState.SitLoop) inventoryPreviewFigure.Stand(false);
            inventoryPreviewFigure.SetStance(look.IdleStance);
        }
        if (playerFigure != null) playerFigure.SetStance(look.IdleStance);
        Save();
    }

    // Internal (tests): picking a sit sits the preview down in it and keeps it there, as "Descansar" would.
    internal void ChooseSitStyle(string name)
    {
        var look = guild?.PlayerLook;
        if (look == null) return;
        look.SitStyle = IdleStances.ValidSit(name, look.Female);
        if (inventoryPreviewFigure != null)
        {
            inventoryPreviewFigure.SetSitStyle(look.SitStyle);
            inventoryPreviewFigure.Sit();
        }
        if (playerFigure != null) playerFigure.SetSitStyle(look.SitStyle);
        Save();
    }
}
