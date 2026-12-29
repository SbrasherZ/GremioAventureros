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

    // The arena runs on the departing guild's own objects (ArenaBootstrap.BossGuild) while this guild boots again from the save
    // made at departure: the Boss's pack, stats, skills and passives come back as they are now (what he picked up, used up or
    // changed in the Tab inventory there), and the look options the Expresividad page sets. True when there was one to take.
    bool AdoptReturningBoss()
    {
        var away = ArenaBootstrap.ReturningBoss;
        ArenaBootstrap.ReturningBoss = null;
        ArenaBootstrap.BossGuild = null;
        if (away == null || guild == null || away == guild) return false;
        guild.AdoptBossFrom(away);
        Paper.Follow();
        if (away.PlayerLook != null)
        {
            if (guild.PlayerLook == null)
            {
                guild.PlayerLook = away.PlayerLook;
            }
            else
            {
                guild.PlayerLook.IdleStance = away.PlayerLook.IdleStance;
                guild.PlayerLook.SitStyle = away.PlayerLook.SitStyle;
                guild.PlayerLook.Set(FaceMoods.LookId, away.PlayerLook.Get(FaceMoods.LookId));
                guild.PlayerLook.Set(HumanBody.BindingLookId, away.PlayerLook.Get(HumanBody.BindingLookId));
            }
        }
        SpawnPlayerBody();
        return true;
    }

    // Without an adopted pack (packAdopted false: a test that hands over only BossGear) the units used up in the arena leave the
    // saved pack here, and count for hunger and thirst; with it both are already done. A canteen leaves its empty one, the bar keeps the order it was given there, and each companion loses the potions it drank.
    void CollectOutingConsumables(bool packAdopted)
    {
        bool any = ArenaBootstrap.PendingAmmo.Count > 0 || ArenaBootstrap.PendingConsumed.Count > 0 || ArenaBootstrap.PendingQuickBar != null || ArenaBootstrap.PendingCompanionPotions.Count > 0;
        if (!any || guild == null) return;
        foreach (var id in ArenaBootstrap.PendingConsumed)
        {
            var def = Consumables.Find(id);
            if (!packAdopted && ConsumableRules.Spend(def, guild.PlayerGear, guild.PlayerStorage)) ApplyPlayerConsumableNeeds(def);
        }
        if (packAdopted) // else Spend has just left it in the guild's own
            foreach (var id in ArenaBootstrap.PendingLeftovers) guild.PackOrStock(id, 1);
        if (!packAdopted)
        {
            foreach (var pair in ArenaBootstrap.PendingAmmo) // arrows and bolts shot and not recovered
            {
                int gone = Mathf.Min(pair.Value, guild.PlayerGear.CountResource(pair.Key));
                if (gone > 0) guild.PlayerGear.RemoveResourceUnits(pair.Key, gone);
            }
            if (ArenaBootstrap.PendingQuickBar != null) guild.PlayerGear.QuickBar.Load(ArenaBootstrap.PendingQuickBar);
        }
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
        ApplyPlayerConsumableNeeds(done);
        ShowFloatingNote($"{(done.IsDrink ? "Bebiste" : "Comiste")}: {QuickBarHud.Name(narrative, done.Id)}");
    }

    void ApplyPlayerConsumableNeeds(ConsumableDef def)
    {
        if (guild.PlayerAdventurer != null) ConsumableRules.ApplyNeeds(def, guild.PlayerAdventurer);
        else ConsumableRules.ApplyBossNeeds(def, guild);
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

    // Right click on it in the backpack: in the guild, food and water are taken at once (the window closes: it is done walking);
    // a potion, or anything on an outing, goes to the first free slot of the bar.
    void UseConsumableFromBackpack(ConsumableDef def)
    {
        if (!inventoryHost && def.Kind is (ConsumableKind.Food or ConsumableKind.Water))
        {
            CloseInventoryMenu();
            quickTickFrame = Time.frameCount;
            UseQuickItem(def.Id);
            return;
        }
        var bar = guild.PlayerGear.QuickBar;
        for (int i = 0; i < QuickBar.Size; i++) if (bar[i] == def.Id) { ShowInventoryError(Loc.T("Ya está en la barra", "It is already on the bar")); return; }
        for (int i = 0; i < QuickBar.Size; i++)
            if (bar[i] == null) { bar.Assign(i, def.Id); InventoryHostChanged(); return; }
        ShowInventoryError(Loc.T("La barra está llena: arrástralo sobre lo que quieras cambiar", "The bar is full: drag it over what you want to replace"));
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
        DrawNeedDials(PlayerSurvival(), QuickBarHud.Bounds(false).x - HudKit.Px(16f), QuickBarHud.Bounds(false).yMax);
    }

    SurvivalSnapshot PlayerSurvival() => guild.PlayerAdventurer is Adventurer me
        ? SurvivalRules.Evaluate(me.Hunger, me.Thirst, me.FoodBuff)
        : SurvivalRules.Evaluate(guild.BossHunger, guild.BossThirst, guild.BossFoodBuff);
}
