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
    // saved pack here; with it they are already gone. Either way bread and water count for hunger and thirst (a canteen leaves its
    // empty one), the bar keeps the order it was given there, and each companion loses the potions it drank.
    void CollectOutingConsumables(bool packAdopted)
    {
        bool any = ArenaBootstrap.PendingAmmo.Count > 0 || ArenaBootstrap.PendingConsumed.Count > 0 || ArenaBootstrap.PendingQuickBar != null || ArenaBootstrap.PendingCompanionPotions.Count > 0;
        if (!any || guild == null) return;
        foreach (var id in ArenaBootstrap.PendingConsumed)
        {
            var def = Consumables.Find(id);
            if (packAdopted) ApplyPlayerConsumableNeeds(def);
            else if (ConsumableRules.Spend(def, guild.PlayerGear, guild.PlayerStorage)) ApplyPlayerConsumableNeeds(def);
        }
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
        DrawGuildSurvivalBars();
    }

    // Compact DayZ / Skyrim-style Hunger & Thirst survival bars + active food buff pill for the guild hall.
    void DrawGuildSurvivalBars()
    {
        float s = UiTheme.Scale;
        var adv = guild.PlayerAdventurer;
        var surv = adv != null
            ? SurvivalRules.Evaluate(adv.Hunger, adv.Thirst, adv.FoodBuff)
            : SurvivalRules.Evaluate(guild.BossHunger, guild.BossThirst, guild.BossFoodBuff);

        float w = 138f * s, barH = 14f * s, gap = 10f * s;
        float totalW = w * 2f + gap;
        float x = (Screen.width - totalW) * 0.5f, y = Screen.height - 54f * s;
        DrawSurvivalMeter(new Rect(x, y, w, barH), Loc.T("Hambre", "Hunger"), (float)(surv.Hunger / NeedsTuning.Full),
            new Color(0.92f, 0.58f, 0.16f), surv.IsHungry, surv.IsStarving, s);
        DrawSurvivalMeter(new Rect(x + w + gap, y, w, barH), Loc.T("Sed", "Thirst"), (float)(surv.Thirst / NeedsTuning.Full),
            new Color(0.22f, 0.72f, 0.96f), surv.IsThirsty, surv.IsDehydrated, s);
        if (surv.Buff != FoodBuffKind.None)
        {
            var spec = SurvivalRules.SpecOf(surv.Buff);
            string buffTxt = $"{(Loc.IsEnglish ? spec.DisplayNameEn : spec.DisplayNameEs)} · {surv.BuffRemainingSeconds:0}s";
            var bStyle = new GUIStyle(UiTheme.WindowSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(11f * s) };
            bStyle.normal.textColor = new Color(0.62f, 0.96f, 0.62f);
            GUI.Label(new Rect(x, y - 18f * s, totalW, 16f * s), buffTxt, bStyle);
        }
    }

    static void DrawSurvivalMeter(Rect r, string label, float fill, Color color, bool warn, bool critical, float s)
    {
        float pulse = critical ? 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 8f) : 1f;
        GUI.color = warn ? new Color(0.95f, 0.24f, 0.20f, 0.85f * pulse) : new Color(0.18f, 0.22f, 0.28f, 0.85f);
        GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), Texture2D.whiteTexture);
        GUI.color = new Color(0.06f, 0.08f, 0.11f, 0.90f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = color;
        GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, Mathf.Max(0f, (r.width - 2f) * Mathf.Clamp01(fill)), r.height - 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        var txtStyle = new GUIStyle(UiTheme.WindowSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(10f * s) };
        txtStyle.normal.textColor = Color.white;
        GUI.Label(r, $"{label} {fill * 100f:0}%", txtStyle);
    }
}
