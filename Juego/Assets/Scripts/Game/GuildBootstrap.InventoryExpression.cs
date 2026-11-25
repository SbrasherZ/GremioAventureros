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

        GUI.Label(new Rect(x, y, w, headH), "De pie", inventoryBoxHeadingStyle);
        y += headH;
        string stance = IdleStances.ValidStance(look.IdleStance, look.Female);
        foreach (var name in IdleStances.StancesFor(look.Female))
        {
            if (ExpressionOption(new Rect(x, y, w, rowH), name, name == stance)) ChooseIdleStance(name);
            y += rowH;
        }

        y += pad;
        GUI.Label(new Rect(x, y, w, headH), "Sentado (Descansar)", inventoryBoxHeadingStyle);
        y += headH;
        string sit = IdleStances.ValidSit(look.SitStyle, look.Female);
        foreach (var name in IdleStances.SitsFor(look.Female))
        {
            if (ExpressionOption(new Rect(x, y, w, rowH), name, name == sit)) ChooseSitStyle(name);
            y += rowH;
        }

        // Resting face: two columns, the list is long
        y += pad;
        GUI.Label(new Rect(x, y, w, headH), "Cara de reposo", inventoryBoxHeadingStyle);
        y += headH;
        int mood = FaceMoods.ValidMood(look.Get(FaceMoods.LookId));
        float colW = (w - pad) * 0.5f;
        for (int i = 0; i < FaceMoods.Moods.Length; i++)
        {
            var r = new Rect(x + (i % 2) * (colW + pad), y + (i / 2) * rowH, colW, rowH);
            if (ExpressionChoice(r, DisplayText.FaceMood(FaceMoods.Moods[i].Id, look.Female), i == mood)) ChooseFaceMood(i);
        }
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
