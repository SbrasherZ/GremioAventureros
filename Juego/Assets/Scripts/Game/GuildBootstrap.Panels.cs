using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The hall's panels: one at a time, never over another menu. While one is open the player neither walks nor looks; its own key
// or Esc closes it, another panel's key switches to that one.
public partial class GuildBootstrap
{
    public enum Panel { None, Help, Licenses, Trades, Auction, Forge, Titles, World, Altar, Mannequin }

    public Panel OpenedPanel { get; private set; }
    int panelOpenedFrame = -1;

    static Panel PanelForKey(Keyboard k) =>
        k.shiftKey.isPressed ? Panel.None // Shift + F3 and Shift + F7 are the developer views
        : k.f1Key.wasPressedThisFrame ? Panel.Help
        : k.f3Key.wasPressedThisFrame ? Panel.Licenses
        : k.f5Key.wasPressedThisFrame ? Panel.Trades
        : k.f7Key.wasPressedThisFrame ? Panel.Auction
        : k.f9Key.wasPressedThisFrame ? Panel.Forge
        : k.f10Key.wasPressedThisFrame ? Panel.Titles
        : k.f11Key.wasPressedThisFrame ? Panel.World
        : Panel.None;

    bool CanOpenPanel => !building && !OtherGuildMenuOpen && !showFaceGestures && !chatOpen && !showMainMenu && !showCreator && !showKingdomMenu;

    // From an object of the hall (E) or a key. False when another menu is on screen.
    public bool OpenPanel(Panel panel)
    {
        if (panel == Panel.None || (OpenedPanel == Panel.None && !CanOpenPanel)) return false;
        OpenedPanel = panel;
        panelOpenedFrame = Time.frameCount;
        if (panel == Panel.Trades) tradesFeedback = null;
        else if (panel == Panel.Altar) altarFeedback = null;
        else if (panel == Panel.Titles) AnnounceNewTitles();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        return true;
    }

    public void ClosePanel()
    {
        OpenedPanel = Panel.None;
        Cursor.lockState = chatOpen || OtherGuildMenuOpen || showFaceGestures ? CursorLockMode.None : CursorLockMode.Locked;
    }

    bool PanelOpen(Keyboard k)
    {
        if (CraftingMinigameHud.IsOpen) return true; // it reads its own keys
        var asked = PanelForKey(k);
        if (OpenedPanel == Panel.None) return OpenPanel(asked);
        if (panelOpenedFrame == Time.frameCount) return true; // the E that opened it
        bool closedByE = k.eKey.wasPressedThisFrame
            && OpenedPanel is Panel.Altar or Panel.Mannequin or Panel.Forge or Panel.Trades or Panel.Auction;
        if (k.escapeKey.wasPressedThisFrame || asked == OpenedPanel || closedByE) ClosePanel();
        else OpenPanel(asked);
        return true;
    }
}
