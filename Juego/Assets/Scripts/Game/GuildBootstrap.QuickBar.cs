using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The action bar's item slots in the guild and the town: bread and canteens are eaten and drunk by hand with keys 6-9 (potions are
// for the fight). Items are dragged onto the bar from the inventory's backpack. What the arena used up is taken out of the saved
// pack on the way back (CollectOutingConsumables).
// shortcut: no arm pose in the guild (its first-person body has no hand rig); upgrade with FirstPersonBody reach targets.
public partial class GuildBootstrap
{
    readonly QuickBarHud quickBarHud = new QuickBarHud();
    readonly ConsumableUse quickUse = new ConsumableUse();
    float nextQuickSound;
    int quickTickFrame;

    bool QuickItemInUse => quickUse.Active;

    // The arena and the outings run on a pack handed over by reference while the guild boots again from its save: the units used
    // up there leave the saved pack here (a canteen leaves its empty one, bread and water count for hunger and thirst), the bar
    // keeps the order it was given there, and each companion loses the potions it drank.
    void CollectOutingConsumables()
    {
        bool any = ArenaBootstrap.PendingAmmo.Count > 0 || ArenaBootstrap.PendingConsumed.Count > 0 || ArenaBootstrap.PendingQuickBar != null || ArenaBootstrap.PendingCompanionPotions.Count > 0;
        if (!any || guild == null) return;
        foreach (var id in ArenaBootstrap.PendingConsumed)
        {
            var def = Consumables.Find(id);
            if (ConsumableRules.Spend(def, guild.PlayerGear, guild.PlayerStorage)) ConsumableRules.ApplyNeeds(def, guild.PlayerAdventurer);
        }
        foreach (var pair in ArenaBootstrap.PendingAmmo) // arrows and bolts shot and not recovered
        {
            int gone = Mathf.Min(pair.Value, guild.PlayerGear.CountResource(pair.Key));
            if (gone > 0) guild.PlayerGear.RemoveResourceUnits(pair.Key, gone);
        }
        if (ArenaBootstrap.PendingQuickBar != null) guild.PlayerGear.QuickBar.Load(ArenaBootstrap.PendingQuickBar);
        var me = guild.PlayerAdventurer;
        foreach (var pair in ArenaBootstrap.PendingCompanionPotions)
        {
            var a = guild.Adventurers.Find(x => x != me && x.Name == pair.Key);
            if (a != null) a.Potions = Mathf.Max(0, a.Potions - pair.Value);
        }
        ArenaBootstrap.ClearConsumableHandover();
        Save();
    }

    // Each frame the player walks free (no panel has the keys): the slot keys, and the item at the mouth.
    void QuickBarUpdate(Keyboard keyboard)
    {
        quickTickFrame = Time.frameCount;
        if (guild == null) return;
        if (building || playerCooking) CancelQuickItem();
        else
        {
            string id = QuickBarHud.Pressed(keyboard, guild.PlayerGear.QuickBar, guild.PlayerGear.CountResource, healthKey: false);
            if (id != null) UseQuickItem(id);
        }
        if (cam) ConsumableSound.Tick(quickUse, ref nextQuickSound, cam.position);
        var done = quickUse.Tick(Time.deltaTime);
        if (done == null || !ConsumableRules.Spend(done, guild.PlayerGear, guild.PlayerStorage)) return;
        ConsumableRules.ApplyNeeds(done, guild.PlayerAdventurer);
        ShowFloatingNote($"{(done.IsDrink ? "Bebiste" : "Comiste")}: {QuickBarHud.Name(narrative, done.Id)}");
    }

    void UseQuickItem(string itemId)
    {
        var def = Consumables.Find(itemId);
        if (def == null) return;
        if (def.Kind is not (ConsumableKind.Food or ConsumableKind.Water))
        {
            ShowFloatingNote("Las pociones se guardan para la salida.");
            return;
        }
        if (quickUse.Start(def, guild.PlayerGear.CountResource(itemId)) == ConsumableBlock.NoneCarried)
            ShowFloatingNote($"No te queda: {QuickBarHud.Name(narrative, itemId)}");
    }

    void CancelQuickItem()
    {
        if (quickUse.Interrupt()) ShowFloatingNote("Interrumpido: no se gastó.");
    }

    // A press on a backpack cell holding a consumable starts dragging it toward the bar; the cell keeps its own click.
    void QuickBarDragSource(Rect rect, GearItem item)
    {
        var evt = Event.current;
        if (item != null && item.Kind == GearKind.Resource && evt != null && evt.type == EventType.MouseDown && evt.button == 0 && rect.Contains(evt.mousePosition))
            quickBarHud.BeginDrag(item.ResourceId);
    }

    void DrawQuickBar()
    {
        if (guild == null) return;
        if (Time.frameCount - quickTickFrame > 1) CancelQuickItem(); // a panel took the keys: the hand comes down, nothing is spent
        if (showPause || building || counterMode || showPartyNote || showPlotNote || showTradeNote || showBossMenu || showStorageMenu || showShowcaseMenu || openShop != null
            || showContractsMenu || showClassMenu || TutorialDialogueShown || MapOpen || ReturnSummaryOpen) return;
        quickBarHud.Draw(guild.PlayerGear.QuickBar, guild.PlayerGear.CountResource, narrative, quickUse, false, out _);
        quickBarHud.DrawCastBar(quickUse, narrative);
    }
}
