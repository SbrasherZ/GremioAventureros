using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum ConsumableKind { HealthPotion, ManaPotion, VigorPotion, Antidote, Food, Water }

    // Why a consumable cannot be started right now.
    public enum ConsumableBlock { None, Unknown, NoneCarried, Busy, PotionCooldown }

    // Every number of drinking and eating by hand. Mana and vigor amounts stay in PotionRules, hunger and thirst in NeedsTuning.
    public static class ConsumableTuning
    {
        public const float PotionUseSeconds = 1.5f;       // seconds to drink any potion
        public const float PotionCooldownSeconds = 10f;   // shared by health, mana and vigor potions, counted from the last gulp
        public const float MinorHealthShare = 0.35f;      // share of max health a minor potion restores
        public const float MinorHealthSeconds = 4f;       // seconds over which it restores it
        public const float AntidoteUseSeconds = 1.5f;     // seconds to drink an antidote (no shared cooldown)
        public const float BreadUseSeconds = 4f;          // seconds to eat a loaf
        public const float BreadHealthShare = 0.05f;      // share of max health a loaf restores
        public const float BreadHealSeconds = 10f;        // seconds over which it restores it
        public const float CanteenUseSeconds = 2.5f;      // seconds to drink a canteen
        public const float SnackUseSeconds = 2f;          // seconds to eat an apple or a raw vegetable found outdoors
        public const double AppleHunger = 10, VegetableHunger = 8, ForageHunger = 5; // hunger points they restore (a loaf: NeedsTuning.BreadRestores)
        public const float CompanionDrinkBelow = 0.4f;    // health share under which a companion drinks one of its potions
    }

    // One row of the consumable table. Immutable.
    public sealed class ConsumableDef
    {
        public readonly string Id;            // the narrative resource id of the item
        public readonly ConsumableKind Kind;
        public readonly float UseSeconds;     // time with the item at the mouth before it takes effect and is spent
        public readonly float HealthShare;    // share of max health restored
        public readonly float HealSeconds;    // over this long (0: at once)
        public readonly double Hunger, Thirst; // points of the 0-100 needs restored
        public readonly string LeavesId;      // what stays in the pack afterwards (the empty canteen), or null
        public readonly bool MoveWhileUsing;  // walking allowed while using, at walk speed
        public readonly bool StaggerInterrupts; // a stagger cuts the use short; the item is not spent

        public bool SharesPotionCooldown => Kind is ConsumableKind.HealthPotion or ConsumableKind.ManaPotion or ConsumableKind.VigorPotion;
        public bool IsDrink => Kind != ConsumableKind.Food;

        public ConsumableDef(string id, ConsumableKind kind, float useSeconds, float healthShare = 0f, float healSeconds = 0f,
            double hunger = 0, double thirst = 0, string leavesId = null, bool moveWhileUsing = true, bool staggerInterrupts = true)
        {
            Id = id;
            Kind = kind;
            UseSeconds = useSeconds;
            HealthShare = healthShare;
            HealSeconds = healSeconds;
            Hunger = hunger;
            Thirst = thirst;
            LeavesId = leavesId;
            MoveWhileUsing = moveWhileUsing;
            StaggerInterrupts = staggerInterrupts;
        }
    }

    public static class Consumables
    {
        public static readonly IReadOnlyList<ConsumableDef> All = Array.AsReadOnly(new[]
        {
            new ConsumableDef(Guild.PotionId, ConsumableKind.HealthPotion, ConsumableTuning.PotionUseSeconds,
                ConsumableTuning.MinorHealthShare, ConsumableTuning.MinorHealthSeconds),
            new ConsumableDef(Guild.ManaPotionId, ConsumableKind.ManaPotion, ConsumableTuning.PotionUseSeconds),
            new ConsumableDef(Guild.VigorPotionId, ConsumableKind.VigorPotion, ConsumableTuning.PotionUseSeconds),
            new ConsumableDef(Guild.AntidoteId, ConsumableKind.Antidote, ConsumableTuning.AntidoteUseSeconds),
            new ConsumableDef(NeedsTuning.BreadId, ConsumableKind.Food, ConsumableTuning.BreadUseSeconds,
                ConsumableTuning.BreadHealthShare, ConsumableTuning.BreadHealSeconds, hunger: NeedsTuning.BreadRestores),
            new ConsumableDef(ShowcaseTuning.FullCanteenId, ConsumableKind.Water, ConsumableTuning.CanteenUseSeconds,
                thirst: NeedsTuning.WaterRestores, leavesId: ShowcaseTuning.CanteenId),
            new ConsumableDef(ForestLootTuning.AppleId, ConsumableKind.Food, ConsumableTuning.SnackUseSeconds, hunger: ConsumableTuning.AppleHunger),
            new ConsumableDef(ForestLootTuning.CarrotId, ConsumableKind.Food, ConsumableTuning.SnackUseSeconds, hunger: ConsumableTuning.VegetableHunger),
            new ConsumableDef(ForestLootTuning.CabbageId, ConsumableKind.Food, ConsumableTuning.SnackUseSeconds, hunger: ConsumableTuning.VegetableHunger),
            new ConsumableDef(ForestLootTuning.PotatoId, ConsumableKind.Food, ConsumableTuning.SnackUseSeconds, hunger: ConsumableTuning.VegetableHunger),
            new ConsumableDef(ForestLootTuning.MushroomId, ConsumableKind.Food, ConsumableTuning.SnackUseSeconds, hunger: ConsumableTuning.ForageHunger),
            new ConsumableDef(ForestLootTuning.BerryId, ConsumableKind.Food, ConsumableTuning.SnackUseSeconds, hunger: ConsumableTuning.ForageHunger),
            // Elaborated foods that grant timed buffs (bread remains basic with no buff).
            new ConsumableDef(SurvivalTuning.StewId, ConsumableKind.Food, ConsumableTuning.BreadUseSeconds,
                healthShare: 0.12f, healSeconds: 8f, hunger: SurvivalTuning.StewHunger),
            new ConsumableDef(SurvivalTuning.RoastId, ConsumableKind.Food, ConsumableTuning.BreadUseSeconds,
                healthShare: 0.10f, healSeconds: 8f, hunger: SurvivalTuning.RoastHunger),
            new ConsumableDef(SurvivalTuning.ArcaneSoupId, ConsumableKind.Food, ConsumableTuning.CanteenUseSeconds,
                healthShare: 0.08f, healSeconds: 6f, hunger: SurvivalTuning.ArcaneSoupHunger, thirst: SurvivalTuning.ArcaneSoupThirst),
            new ConsumableDef(SurvivalTuning.FeastId, ConsumableKind.Food, ConsumableTuning.BreadUseSeconds,
                healthShare: 0.20f, healSeconds: 10f, hunger: SurvivalTuning.FeastHunger, thirst: SurvivalTuning.FeastThirst),
        });

        public static ConsumableDef Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < All.Count; i++)
                if (All[i].Id == id) return All[i];
            return null;
        }

        // The strongest health potion carried (the dedicated key drinks this one), or null.
        public static ConsumableDef BestHealthPotion(Func<string, int> carried)
        {
            ConsumableDef best = null;
            if (carried == null) return null;
            for (int i = 0; i < All.Count; i++)
            {
                var d = All[i];
                if (d.Kind != ConsumableKind.HealthPotion || carried(d.Id) <= 0) continue;
                if (best == null || d.HealthShare > best.HealthShare) best = d;
            }
            return best;
        }
    }

    // The item being used by one character, and the potion cooldown. Time comes in through Tick: no clock of its own.
    public sealed class ConsumableUse
    {
        public ConsumableDef Current { get; private set; }
        public float Elapsed { get; private set; }
        public float PotionCooldownLeft { get; private set; }
        public bool Active => Current != null;
        public float Progress => Current == null ? 0f : Current.UseSeconds <= 0f ? 1f : Math.Min(1f, Elapsed / Current.UseSeconds);

        public ConsumableBlock CanStart(ConsumableDef def, int carried)
        {
            if (def == null) return ConsumableBlock.Unknown;
            if (carried <= 0) return ConsumableBlock.NoneCarried;
            if (Current != null) return ConsumableBlock.Busy;
            if (def.SharesPotionCooldown && PotionCooldownLeft > 0f) return ConsumableBlock.PotionCooldown;
            return ConsumableBlock.None;
        }

        public ConsumableBlock Start(ConsumableDef def, int carried)
        {
            var block = CanStart(def, carried);
            if (block != ConsumableBlock.None) return block;
            Current = def;
            Elapsed = 0f;
            return ConsumableBlock.None;
        }

        // Advances the use and the cooldown; returns the item whose use just finished (the caller spends it and applies it), else null.
        public ConsumableDef Tick(float dt)
        {
            if (dt <= 0f) return null;
            if (PotionCooldownLeft > 0f) PotionCooldownLeft = Math.Max(0f, PotionCooldownLeft - dt);
            if (Current == null) return null;
            Elapsed += dt;
            if (Elapsed < Current.UseSeconds) return null;
            var done = Current;
            Current = null;
            Elapsed = 0f;
            if (done.SharesPotionCooldown) PotionCooldownLeft = ConsumableTuning.PotionCooldownSeconds;
            return done;
        }

        // Cut short (a stagger, an attack, a menu): nothing is spent and no cooldown starts. False when nothing was in use.
        public bool Interrupt()
        {
            if (Current == null) return false;
            Current = null;
            Elapsed = 0f;
            return true;
        }
    }

    // Health trickling in after a potion or a meal. A new dose joins what is left and spreads the total over its own time.
    public sealed class HealOverTime
    {
        public float Left { get; private set; }
        float rate;

        public void Add(float total, float seconds)
        {
            if (total <= 0f) return;
            Left += total;
            rate = seconds > 0f ? Left / seconds : float.PositiveInfinity;
        }

        // Health to restore this step.
        public float Tick(float dt)
        {
            if (Left <= 0f || dt <= 0f) return 0f;
            float step = Math.Min(Left, float.IsPositiveInfinity(rate) ? Left : rate * dt);
            Left -= step;
            return step;
        }

        public void Clear() { Left = 0f; rate = 0f; }
    }

    public static class ConsumableRules
    {
        // Takes one unit out of the pack; a canteen leaves its empty one (to the overflow when the pack has no cell for it).
        public static bool Spend(ConsumableDef def, BossGear gear, PlayerStorage overflow = null)
        {
            if (def == null || gear == null || !gear.RemoveResourceUnits(def.Id, 1)) return false;
            if (def.LeavesId != null && gear.AddResource(def.LeavesId, 1) == 0) overflow?.AddResource(def.LeavesId, 1);
            return true;
        }

        // Hunger, thirst and elaborated food buffs of whoever ate or drank.
        public static void ApplyNeeds(ConsumableDef def, Adventurer a)
        {
            if (def == null || a == null) return;
            if (def.Hunger > 0) a.Hunger = Math.Min(NeedsTuning.Full, a.Hunger + def.Hunger);
            if (def.Thirst > 0) a.Thirst = Math.Min(NeedsTuning.Full, a.Thirst + def.Thirst);
            var buff = SurvivalRules.BuffForFood(def.Id);
            if (buff != FoodBuffKind.None) a.FoodBuff.Apply(buff, SurvivalRules.SpecOf(buff).DurationSeconds);
        }

        // Hunger, thirst and elaborated food buffs for the Boss (Guild-level survival state).
        public static void ApplyBossNeeds(ConsumableDef def, Guild g)
        {
            if (def == null || g == null) return;
            if (def.Hunger > 0) g.BossHunger = Math.Min(NeedsTuning.Full, g.BossHunger + def.Hunger);
            if (def.Thirst > 0) g.BossThirst = Math.Min(NeedsTuning.Full, g.BossThirst + def.Thirst);
            var buff = SurvivalRules.BuffForFood(def.Id);
            if (buff != FoodBuffKind.None) g.BossFoodBuff.Apply(buff, SurvivalRules.SpecOf(buff).DurationSeconds);
        }

        // The immediate effects on mana, vigor and statuses; returns what was gained (1 for a cured poison).
        public static float ApplyPools(ConsumableDef def, Vigor mana, Vigor skillVigor, StatusSet statuses)
        {
            if (def == null) return 0f;
            switch (def.Kind)
            {
                case ConsumableKind.ManaPotion: return PotionRules.ApplyMana(mana);
                case ConsumableKind.VigorPotion: return PotionRules.ApplyVigor(skillVigor);
                case ConsumableKind.Antidote: return statuses != null && statuses.Remove(Status.Poison) ? 1f : 0f;
                default: return 0f;
            }
        }

        // Health the item restores in total, to feed HealOverTime (or to heal at once when HealSeconds is 0).
        public static float HealthTotal(ConsumableDef def, float maxHealth) =>
            def == null || maxHealth <= 0f ? 0f : maxHealth * def.HealthShare;
    }

    // The item slots of the action bar (keys 6-9): item ids, counted against the real pack when drawn. Saved with the gear.
    public sealed class QuickBar
    {
        public const int Size = 4;
        readonly string[] slots = new string[Size];

        public string this[int slot] => slot >= 0 && slot < Size ? slots[slot] : null;

        // Only consumables go on the bar; an item already on it moves to the new slot.
        public bool Assign(int slot, string itemId)
        {
            if (slot < 0 || slot >= Size || Consumables.Find(itemId) == null) return false;
            for (int i = 0; i < Size; i++)
                if (slots[i] == itemId) slots[i] = null;
            slots[slot] = itemId;
            return true;
        }

        public void Clear(int slot)
        {
            if (slot >= 0 && slot < Size) slots[slot] = null;
        }

        public void ClearAll() => Array.Clear(slots, 0, Size);

        public bool Swap(int a, int b)
        {
            if (a < 0 || a >= Size || b < 0 || b >= Size || a == b) return false;
            (slots[a], slots[b]) = (slots[b], slots[a]);
            return true;
        }

        public string[] ToArray() => (string[])slots.Clone();

        // From a save or a hand-over: unknown ids and repeats are dropped.
        public void Load(IReadOnlyList<string> ids)
        {
            ClearAll();
            if (ids == null) return;
            for (int i = 0; i < Size && i < ids.Count; i++)
                if (ids[i] != null && Array.IndexOf(slots, ids[i]) < 0) Assign(i, ids[i]);
        }
    }
}
