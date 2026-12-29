using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The action bar's item slots in the arena and in every outing (yard, cave, forest, crypt share this HUD): keys 6-9 use the item
// of a slot, Q drinks the best health potion carried. The pack is the Boss's own (BossGear), handed over by the guild; the guild
// boots again from its save on the way back, so what was used up here is handed back to it (Pending...).
// Companions with potions drink one when low on health, by the same rule.
public sealed partial class ArenaBootstrap
{
    // Item ids used up since leaving the guild, one entry per unit; the guild takes them out of the saved pack on return.
    public static readonly List<string> PendingConsumed = new List<string>();
    // What an item left behind (an empty canteen) with no room for it in the pack.
    public static readonly List<string> PendingLeftovers = new List<string>();
    // The item slots as rearranged here (null: untouched).
    public static string[] PendingQuickBar;
    // Potions each companion drank, by name.
    public static readonly Dictionary<string, int> PendingCompanionPotions = new Dictionary<string, int>();

    // Arrows and bolts shot and not recovered since leaving the guild, by resource id; the guild takes them out of the saved pack.
    public static readonly Dictionary<string, int> PendingAmmo = new Dictionary<string, int>();

    public static void AmmoSpent(string id, int units) => PendingAmmo[id] = (PendingAmmo.TryGetValue(id, out int n) ? n : 0) + units;

    // Key N: the next arrow or bolt material carried.
    void CycleAmmo()
    {
        if (Player.Quiver == null || Player.Quiver.Endless) return;
        string id = Player.CycleAmmo();
        Floating(Player.transform.position + Player.Forward * 1.2f + Vector3.up * 0.4f,
            id != null ? $"{QuickBarHud.Name(QuickStory, id)} ×{Player.Quiver.Count}" : "No llevas otra munición", id != null ? UiTheme.TextColor : UiTheme.WarningColor);
    }

    public static void ClearConsumableHandover()
    {
        PendingAmmo.Clear();
        PendingConsumed.Clear();
        PendingLeftovers.Clear();
        PendingQuickBar = null;
        PendingCompanionPotions.Clear();
    }

    sealed class CompanionDrink
    {
        public readonly ConsumableUse Use = new ConsumableUse();
        public readonly HealOverTime Heal = new HealOverTime();
    }

    readonly QuickBarHud quickBarHud = new QuickBarHud();
    readonly Dictionary<ArenaEnemy, CompanionDrink> companionDrinks = new Dictionary<ArenaEnemy, CompanionDrink>();
    NarrativeData quickStory; // item names and rarities; the arena has no narrative of its own outside an outing
    ArenaPlayer quickBarPlayer;
    float nextConsumableSound;

    NarrativeData QuickStory => quickStory ??= LoadNarrative();

    static int Carried(string itemId) => BossGear?.CountResource(itemId) ?? 0;

    // Starts using the item from the Boss's pack and tells the player why not when it cannot be.
    public ConsumableBlock UseQuickItem(string itemId)
    {
        if (Player == null) return ConsumableBlock.Unknown;
        var block = Player.UseConsumable(itemId);
        string text = block switch
        {
            ConsumableBlock.NoneCarried => $"No te queda: {QuickBarHud.Name(QuickStory, itemId)}",
            ConsumableBlock.PotionCooldown => $"Poción lista en {Player.Consumable.PotionCooldownLeft:0.0} s",
            ConsumableBlock.Busy => "Ahora no",
            _ => null,
        };
        if (text != null) Floating(Player.transform.position + Player.Forward * 1.2f + Vector3.up * 0.4f, text, UiTheme.WarningColor);
        return block;
    }

    void QuickBarKeys(Keyboard k)
    {
        if (BossGear == null || Player == null || !Player.InputEnabled || BuildPanelOpen) return;
        string id = QuickBarHud.Pressed(k, BossGear.QuickBar, Carried, healthKey: true);
        if (id != null) UseQuickItem(id);
    }

    void TickConsumables(float dt)
    {
        if (Player != null)
        {
            if (quickBarPlayer != Player)
            {
                quickBarPlayer = Player;
                Player.ConsumableEnded += OnConsumableEnded;
            }
            ConsumableSound.Tick(Player.Consumable, ref nextConsumableSound, Player.View.transform.position);
        }
        TickCompanionPotions(dt);
    }

    void OnConsumableEnded(ConsumableDef def, bool used)
    {
        if (!used) Floating(Player.transform.position + Player.Forward * 1.2f + Vector3.up * 0.4f, "Interrumpido", UiTheme.WarningColor);
    }

    void DrawQuickBar()
    {
        if (BossGear == null || Player == null || Duelists != null || InventoryOpen) return; // open, the inventory draws the bar
        if (quickBarHud.Draw(BossGear.QuickBar, Carried, QuickStory, Player.Consumable, true, out string clicked))
            PendingQuickBar = BossGear.QuickBar.ToArray();
        if (clicked != null && Player.InputEnabled) UseQuickItem(clicked);
        quickBarHud.DrawCastBar(Player.Consumable, QuickStory);
    }

    // A companion under CompanionDrinkBelow of its health drinks one of the potions it carries (Adventurer.Potions): the same use
    // time, shared cooldown and heal over time as the player's; knocked down or staggered mid-gulp, the potion is kept.
    // shortcut: no arm pose and it keeps fighting while it drinks; upgrade when third-person bodies get a drinking pose.
    void TickCompanionPotions(float dt)
    {
        if (outingCompanions.Count == 0) return;
        var potion = Consumables.Find(Guild.PotionId);
        foreach (var pair in outingCompanions)
        {
            var e = pair.Key;
            var adv = pair.Value;
            if (!e || adv == null) continue;
            if (!companionDrinks.TryGetValue(e, out var drink))
            {
                if (adv.Potions <= 0) continue;
                companionDrinks[e] = drink = new CompanionDrink();
            }
            if (!e.Alive) { drink.Use.Interrupt(); drink.Heal.Clear(); continue; }
            float healed = drink.Heal.Tick(dt);
            if (healed > 0f) e.Heal(healed);
            if (e.Downed || e.State == EnemyState.Stagger) drink.Use.Interrupt();
            else if (!drink.Use.Active && e.Health < e.MaxHealth * ConsumableTuning.CompanionDrinkBelow
                && drink.Use.Start(potion, adv.Potions) == ConsumableBlock.None)
                Floating(e, Loc.T("bebe una poción", "drinks a potion"), HealthGreen);
            if (drink.Use.Tick(dt) == null || adv.Potions <= 0) continue;
            adv.Potions--;
            if (IsGuildOuting) PendingCompanionPotions[adv.Name] = (PendingCompanionPotions.TryGetValue(adv.Name, out int drunk) ? drunk : 0) + 1;
            drink.Heal.Add(ConsumableRules.HealthTotal(potion, e.MaxHealth), potion.HealSeconds);
        }
    }
}
