using AdventurersGuild.Core;
using UnityEngine;

// The player's own menu (Tab), in the HUD's dress: one window, its tabs at the top, a page each (docs/borradores/hud/menu_r6).
// It stops above the item bar, which stays in sight: things are dragged onto it from here.
public partial class GuildBootstrap
{
    const float CharacterWidth = 1180f, CharacterHeight = 600f, CharacterTop = 66f, CharacterPad = 28f;

    // What the mouse is on in the gear page: its tooltip is drawn last, at the size of the screen.
    GearItem hoveredGear;
    bool hoveredGearInBackpack;
    Vector2 hoveredGearAt;

    void DrawCharacterMenu()
    {
        hoveredGear = null;
        var room = new Rect(0f, 0f, Screen.width, QuickBarHud.Bounds(false).y);
        var r = HudKit.BeginMenu(CharacterWidth, CharacterHeight, InventoryInfoValue(InventoryInfoField.Name), out bool close, dim: 0.35f, room: room, size: Mathf.Lerp(0.9f, 1f, holoPop));
        inventoryArea = r;
        DrawCharacterTabs(r.x + r.width * 0.55f, r.y + HudKit.Px(16f));

        float pad = HudKit.Px(CharacterPad);
        var page = new Rect(r.x + pad, r.y + HudKit.Px(CharacterTop), r.width - pad * 2f, r.height - HudKit.Px(CharacterTop) - HudKit.Px(22f));
        ShowPreviewPet(inventoryPage == InventoryPage.Pet ? PetOnShow : GuildPetKind.None);
        switch (inventoryPage)
        {
            case InventoryPage.Stats: DrawStatsPage(page); break;
            case InventoryPage.Character: DrawGearPage(page); break;
            case InventoryPage.Skills: DrawSkillsPage(page); break;
            case InventoryPage.Jobs: DrawJobsPage(page); break;
            case InventoryPage.Bestiary: DrawBestiaryPage(page); break;
            case InventoryPage.Expression: DrawExpressionPage(page); break;
            case InventoryPage.Pet: DrawPetPage(page); break;
            case InventoryPage.Clan: DrawClanPage(page); break;
        }
        HudKit.EndMenu();
        if (hoveredGear != null)
            DrawInventoryItemTooltip(hoveredGear, hoveredGearInBackpack, guild.PlayerGear, GUIUtility.ScreenToGUIPoint(hoveredGearAt));
        if (close) CloseInventoryMenu();
    }

    void DrawCharacterTabs(float centre, float y)
    {
        int at = System.Array.IndexOf(InventoryTabOrder, inventoryPage);
        int now = HudKit.Tabs(centre, y, Loc.Pick(InventoryPageLabels, InventoryPageLabelsEn), at, centre: true, size: 13.5f);
        if (now >= 0 && now != at) SelectInventoryPage(InventoryTabOrder[now]);
    }

    void HoverGear(Rect r, GearItem item, bool backpack, bool forced = false)
    {
        if (item == null || Event.current.type != EventType.Repaint || !(forced || inventoryForcedHover < 0 && r.Contains(Event.current.mousePosition))) return;
        hoveredGear = item;
        hoveredGearInBackpack = backpack;
        hoveredGearAt = GUIUtility.GUIToScreenPoint(forced ? r.center : Event.current.mousePosition);
    }

    // The first line of a detailed text is its title.
    static void DetailTip(Rect r, System.Func<string> text)
    {
        if (!HudKit.Hovered(r)) return; // built only when read
        string all = text();
        int cut = all.IndexOf('\n');
        HudKit.Tip(r, cut < 0 ? all : all.Substring(0, cut), cut < 0 ? null : all.Substring(cut + 1));
    }
}
