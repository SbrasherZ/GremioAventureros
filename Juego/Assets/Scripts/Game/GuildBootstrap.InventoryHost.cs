using System;
using AdventurersGuild.Core;
using UnityEngine;

// The Tab inventory outside the guild (dungeons and errands): a GuildBootstrap that runs nothing but the inventory screen, on the
// departing guild's own objects (ArenaBootstrap.BossGuild), so every page is the same one the guild shows. It never saves, has no
// body, hall or camera of its own; what the guild would refresh after a change (the body, the holo panel, the save) calls Changed,
// and the arena re-equips its player. Guild-only actions (the store, the house, the Temple, reading a job book) stay off here.
public partial class GuildBootstrap
{
    bool inventoryHost;
    Action inventoryHostChanged;

    public bool IsInventoryHost => inventoryHost;

    public static GuildBootstrap CreateInventoryHost(Guild guild, NarrativeData story, Action changed, CharacterController playerController = null, Transform camTransform = null)
    {
        var go = new GameObject("InventarioJefe");
        go.SetActive(false); // no Unity message before it is marked as a host
        var host = go.AddComponent<GuildBootstrap>();
        host.inventoryHost = true;
        host.guild = guild;
        host.narrative = story ?? NarrativeData.Empty;
        host.inventoryHostChanged = changed;
        host.player = playerController;
        host.cam = camTransform;
        go.SetActive(true);
        return host;
    }

    public void SetHostRefs(CharacterController playerController, Transform camTransform)
    {
        if (!inventoryHost) return;
        player = playerController;
        cam = camTransform;
    }

    public void OpenHostedInventory()
    {
        if (inventoryHost && guild != null)
        {
            OpenInventoryMenu();
            BeginHoloOpening();
        }
    }

    public void CloseHostedInventory()
    {
        if (inventoryHost) CloseInventoryMenu();
    }

    public void MarkInventoryPreviewDirty() => inventoryPreviewDirty = true;

    void InventoryHostChanged() => inventoryHostChanged?.Invoke();

    void DrawInventoryHost()
    {
        if (!showInventoryMenu) return;
        GUI.depth = PauseGuiDepth; // above the arena's HUD
        DrawInventoryMenu();
        if (guild != null) // the bar is drawn here while the window is open: it is where backpack items are dropped
            quickBarHud.Draw(guild.PlayerGear.QuickBar, guild.PlayerGear.CountResource, narrative, quickUse, true, out _);
    }
}
