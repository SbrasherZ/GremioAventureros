using AdventurersGuild.Core;
using UnityEngine;

// Drinking and eating by hand in a fight (Core/Consumables.cs): the item goes to the mouth for its use time, with the player
// walking at most at walk speed; a stagger, a throw, an attack, a guard, a dodge or a skill cuts it short and the item is not
// spent. Done, one unit leaves the Boss's pack (ArenaBootstrap.BossGear) and its effect is applied; health trickles in.
public sealed partial class ArenaPlayer
{
    public readonly ConsumableUse Consumable = new ConsumableUse();
    readonly HealOverTime consumableHeal = new HealOverTime();

    public bool UsingConsumable => Consumable.Active;
    public float ConsumableHealLeft => consumableHeal.Left;
    public event System.Action<ConsumableDef, bool> ConsumableEnded; // the item, and whether it was used up (false: cut short, kept)

    // Starts using one unit of the item from the Boss's pack; says why not otherwise.
    public ConsumableBlock UseConsumable(string itemId)
    {
        var def = Consumables.Find(itemId);
        var gear = ArenaBootstrap.BossGear;
        if (def == null || gear == null) return ConsumableBlock.Unknown;
        if (!Alive || Current != Action.Idle || Cast != null || Blocking || arena.Dragged) return ConsumableBlock.Busy;
        var block = Consumable.Start(def, gear.CountResource(def.Id));
        if (block == ConsumableBlock.None) Note?.Invoke($"usando {def.Id} ({def.UseSeconds:0.#} s)");
        return block;
    }

    // Test hook: a blow's worth of damage with nobody behind it.
    public void HurtForTest(float amount) => Damage(amount, null);

    void TickConsumable(float dt)
    {
        if (!Alive) consumableHeal.Clear();
        else
        {
            float healed = consumableHeal.Tick(dt);
            if (healed > 0f) Heal(healed);
        }

        if (Consumable.Active)
        {
            bool knocked = Statuses.Stunned || Current is Action.Stagger or Action.Airborne or Action.Down;
            bool acting = Current is not (Action.Idle or Action.Stagger or Action.Airborne or Action.Down) || Cast != null || Blocking || arena.Dragged;
            if (acting || (knocked && Consumable.Current.StaggerInterrupts))
            {
                var cut = Consumable.Current;
                Consumable.Interrupt();
                Note?.Invoke($"{cut.Id}: uso cortado, no se gasta");
                ConsumableEnded?.Invoke(cut, false);
            }
        }

        var done = Consumable.Tick(dt);
        if (done != null) FinishConsumable(done);
    }

    void FinishConsumable(ConsumableDef def)
    {
        var gear = ArenaBootstrap.BossGear;
        int empties = gear?.CountResource(def.LeavesId) ?? 0;
        if (gear == null || !ConsumableRules.Spend(def, gear)) { ConsumableEnded?.Invoke(def, false); return; } // the pack changed meanwhile: nothing to apply
        ArenaBootstrap.PendingConsumed.Add(def.Id); // for a guild that takes back no pack (CollectOutingConsumables)
        var guild = ArenaBootstrap.BossGuild;
        if (guild?.PlayerAdventurer != null) ConsumableRules.ApplyNeeds(def, guild.PlayerAdventurer);
        else ConsumableRules.ApplyBossNeeds(def, guild);
        SyncPoolMaxes();
        float health = ConsumableRules.HealthTotal(def, MaxHealth);
        if (health > 0f)
        {
            if (def.HealSeconds > 0f) consumableHeal.Add(health, def.HealSeconds);
            else Heal(health);
        }
        float gained = ConsumableRules.ApplyPools(def, Mana, SkillVigor, Statuses);
        Note?.Invoke($"{def.Id}: +{health:0.#} vida en {def.HealSeconds:0.#} s, efecto {gained:0.#}");
        if (def.LeavesId != null && gear.CountResource(def.LeavesId) == empties) ArenaBootstrap.PendingLeftovers.Add(def.LeavesId); // no room for the empty canteen: the guild finds it on the way back, however the outing ends
        ConsumableEnded?.Invoke(def, true);
    }
}
