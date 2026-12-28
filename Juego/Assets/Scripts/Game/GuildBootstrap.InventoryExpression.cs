using AdventurersGuild.Core;
using UnityEngine;

// Inventory page "Expresividad" (DECISIONES 2026-11-24): the player picks the idle stance their figure holds while standing
// still and how it holds the floor sit of "Descansar". The live preview of the inventory plays the choice; it is kept in
// the save (PlayerLook.IdleStance / SitStyle) and applied to the player's body; also the resting face (FaceMoods, 2026-11-25).
public partial class GuildBootstrap
{
    void DrawExpressionPage(Rect page)
    {
        var look = guild.PlayerLook;
        InventoryPreviewDraw(new Rect(page.x, page.y, HudKit.Px(330f), page.height), buttons: false);
        if (look == null) return;
        float x = page.x + HudKit.Px(356f), w = page.xMax - x, y = page.y;

        string stance = IdleStances.ValidStance(look.IdleStance, look.Female), sit = IdleStances.ValidSit(look.SitStyle, look.Female);
        int mood = FaceMoods.ValidMood(look.Get(FaceMoods.LookId));
        y = HudKit.Heading(x, y, w, Loc.T("De pie", "Standing"));
        y = Chips(x, y, w, 4, IdleStances.StancesFor(look.Female), DisplayText.Stance, n => n == stance, ChooseIdleStance);
        y = HudKit.Heading(x, y, w, Loc.T("Sentado al descansar", "Sitting to rest"));
        y = Chips(x, y, w, 4, IdleStances.SitsFor(look.Female), DisplayText.Stance, n => n == sit, ChooseSitStyle);
        y = HudKit.Heading(x, y, w, Loc.T("Cara de reposo", "Resting face"));
        Chips(x, y, w, 5, FaceMoods.Moods, m => DisplayText.FaceMood(m.Id, look.Female), m => m.Id == FaceMoods.Moods[mood].Id, m => ChooseFaceMood(System.Array.IndexOf(FaceMoods.Moods, m)));

        // Temple scar healing: removes battle scars (1, 2, 3, 9) and keeps tattoos.
        if (!ScarRules.HasScars(look)) return;
        int missing = Guild.TempleCureCost - guild.PlayerCopper;
        string no = inventoryHost ? Loc.T("El Templo está en el gremio", "The Temple is in the guild")
            : guild.FinishedSiteCount(GuildSiteKind.Temple) <= 0 ? Loc.T("Hace falta un Templo terminado", "Needs a finished Temple")
            : missing > 0 ? Loc.T($"Te faltan {Currency.Format(missing)}", $"You need {Currency.Format(missing)} more") : null;
        var r = new Rect(x, page.yMax - HudKit.Px(36f), HudKit.Px(330f), HudKit.Px(36f));
        if (HudKit.Button(r, Loc.T($"Curar cicatrices · {Currency.Format(Guild.TempleCureCost)}", $"Heal scars · {Currency.Format(Guild.TempleCureCost)}"), on: no == null)) CureBossScars();
        if (no != null) HudKit.Text(new Rect(r.xMax + HudKit.Px(14f), r.y, page.xMax - r.xMax, r.height), no, 13f, HudKit.Dim);
    }

    // Small choices in columns, the chosen one in gold; returns the y below them.
    static float Chips<T>(float x, float y, float w, int columns, System.Collections.Generic.IReadOnlyList<T> all, System.Func<T, string> name, System.Func<T, bool> chosen, System.Action<T> choose)
    {
        float gap = HudKit.Px(8f), h = HudKit.Px(29f), cell = (w - gap * (columns - 1)) / columns;
        for (int i = 0; i < all.Count; i++)
        {
            bool on = chosen(all[i]);
            var r = new Rect(x + i % columns * (cell + gap), y + i / columns * (h + gap * 0.8f), cell, h);
            if (HudKit.Button(r, name(all[i]), on ? HudKit.Look.Gold : HudKit.Look.Dark, size: 13.5f) && !on) choose(all[i]);
        }
        return y + (all.Count + columns - 1) / columns * (h + gap * 0.8f) + HudKit.Px(12f);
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
