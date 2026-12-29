using System;

namespace AdventurersGuild.Core
{
    // Saved by number: only append. Used for both armour pieces and civil garments. The first five are the armour slots;
    // Stockings and Gloves are civil accessories only (no armour, no rarity).
    public enum GearSlot { Head, Chest, Hands, Legs, Feet, Stockings, Gloves }

    // Saved by number: only append.
    public enum GearKind { Weapon, Armour, Garment, Resource }

    // Balance constants for personal equipment pieces and the Boss's starter kit.
    public static class GearTuning
    {
        public const int SlotCount = 5; // armour slots
        public const int CivilSlotCount = 7; // civil slots: the five above plus Stockings and Gloves
        // The guild master's own work clothes: their style numbers in the presentation's civil garment lists (GarmentStyles).
        public const int BossShirtStyle = 5, BossTrousersStyle = 5, BossBootsStyle = 3;
        public const int StarterWeaponSeed = 42; // SwordShape length 0.613 < 0.75: ShortSword
        public const int StackMax = 99; // units of one resource per backpack cell

        // Slot shares of a complete armour set's defence; they sum to 1.
        public const float HeadShare = 0.20f;
        public const float ChestShare = 0.35f;
        public const float HandsShare = 0.15f;
        public const float LegsShare = 0.20f;
        public const float FeetShare = 0.10f;

        // A dress (author, 2026-12-08): a cloth Chest piece sewn in one with its skirt. It takes the Legs armour slot too (civil
        // legs stay free) and counts as Chest + Legs of its weight and rarity, plus this bonus share (none for now).
        public const int DressStyle = 1;
        public const float DressBonusShare = 0f;
        public const float DressShare = ChestShare + LegsShare + DressBonusShare;
        public const double DressChance = 0.5; // cloth Chest pieces found or made by NPCs that come as a dress (6 of the archer's 12 looks)

        // The style a found or NPC-made piece takes: a cloth Chest is a dress by DressChance, everything else the plain one.
        public static int RollStyle(GearSlot slot, Armour weight, Random rng) =>
            slot == GearSlot.Chest && weight == Armour.Cloth && rng.NextDouble() < DressChance ? DressStyle : 0;

        public static float SlotShare(GearSlot slot) => slot switch
        {
            GearSlot.Head => HeadShare,
            GearSlot.Chest => ChestShare,
            GearSlot.Hands => HandsShare,
            GearSlot.Legs => LegsShare,
            GearSlot.Feet => FeetShare,
            _ => 0f,
        };
    }

    // One piece of personal equipment: a weapon, an armour piece or a civil garment. Immutable after creation.
    public class GearItem
    {
        public GearKind Kind { get; }
        public Weapon Weapon { get; }
        public GearSlot Slot { get; }
        public Armour Weight { get; }
        public Rarity Rarity { get; }
        public int Seed { get; }
        public int Style { get; }
        public string ResourceId { get; } // Kind Resource: the narrative resource id
        public int Count { get; }         // Kind Resource: units in this stack (1 for everything else)
        public float Fuel { get; set; }   // Torches: remaining burn seconds (0..ShowcaseTuning.TorchBurnSeconds); 0 otherwise
        public bool IsTorch => Kind == GearKind.Resource && ResourceId == ShowcaseTuning.TorchId;
        public bool HasPartialTorchFuel => IsTorch && Fuel > 0f && Fuel < ShowcaseTuning.TorchBurnSeconds - 0.05f;
        // Slot Stockings: Style is the StockingCatalog type; the crafter's colours as packed 0xRRGGBBAA (knit, stripes, band, bow;
        // band alpha 0 = the knit colour, bow alpha 0 = no bow). Zero for everything else.
        public uint Tint { get; }
        public uint Tint2 { get; }
        public uint BandTint { get; }
        public uint BowTint { get; }
        // Slot Gloves: Style is the GloveCatalog type; Tint, Tint2 and BandTint are fabric, stripes/trim and band, and these four
        // complete the seven glove colours (cuff, ruffle/wings, metal, leather). Alpha 0 = the catalog's default. Zero otherwise.
        public uint CuffTint { get; }
        public uint TrimTint { get; }
        public uint MetalTint { get; }
        public uint LeatherTint { get; }

        // Armour rarity maps to metal tier 1..DefenceTuning.MaxTier (Common = iron = 1 .. Mythic = adamantite = 6).
        public int Tier => Kind == GearKind.Armour ? Math.Clamp((int)Rarity + 1, 1, DefenceTuning.MaxTier) : 0;

        public string Maker { get; } // armour made by somebody: the name people call them by; null when found or the Crown's
        public float Quality { get; } // armour: its own, from its seed (ArmouryTuning.QualityOf)

        // A cloth Chest piece in one with its skirt: it also takes the Legs armour slot (GearTuning.DressStyle).
        public bool IsDress => Kind == GearKind.Armour && Slot == GearSlot.Chest && Weight == Armour.Cloth && Style == GearTuning.DressStyle;

        // Its part of a whole set of its own material: its slot's, a dress's Chest + Legs.
        public float Share => IsDress ? GearTuning.DressShare : GearTuning.SlotShare(Slot);

        public float Kg => Kind == GearKind.Armour ? CombatTuning.ArmourWeight[(int)Weight] * Share : 0f;

        public float PhysicalDefence => Kind == GearKind.Armour
            ? DefenceRules.Defence(Weight, Tier, false, Quality) * Share
            : 0f;

        public float MagicalDefence => Kind == GearKind.Armour
            ? DefenceRules.Defence(Weight, Tier, true, Quality) * Share
            : 0f;

        GearItem(GearKind kind, Weapon weapon, GearSlot slot, Armour weight, Rarity rarity, int seed, int style, string resourceId = null, int count = 1,
            uint tint = 0, uint tint2 = 0, uint bandTint = 0, uint bowTint = 0,
            uint cuffTint = 0, uint trimTint = 0, uint metalTint = 0, uint leatherTint = 0, string maker = null, float? fuel = null)
        {
            Kind = kind;
            Weapon = weapon;
            Slot = slot;
            Weight = weight;
            Rarity = rarity;
            Seed = seed;
            Quality = kind == GearKind.Armour ? ArmouryTuning.QualityOf(seed) : 1f;
            Style = style;
            ResourceId = resourceId;
            Count = count;
            Fuel = fuel ?? (kind == GearKind.Resource && resourceId == ShowcaseTuning.TorchId ? ShowcaseTuning.TorchBurnSeconds : 0f);
            Tint = tint;
            Tint2 = tint2;
            BandTint = bandTint;
            BowTint = bowTint;
            CuffTint = cuffTint;
            TrimTint = trimTint;
            MetalTint = metalTint;
            LeatherTint = leatherTint;
            Maker = maker;
        }

        public static GearItem OfWeapon(Weapon weapon)
        {
            if (weapon == null) throw new ArgumentNullException(nameof(weapon));
            return new GearItem(GearKind.Weapon, weapon, default, default, weapon.Rarity, 0, 0);
        }

        // style: the shape of the piece where its slot has several (Head of the archer set: 0 headband, 1 cap, 2 hood, 3 circlet).
        public static GearItem OfArmour(GearSlot slot, Armour weight, Rarity rarity, int seed, string maker = null, int style = 0)
        {
            if (style < 0) throw new ArgumentOutOfRangeException(nameof(style));
            if (!Enum.IsDefined(typeof(GearSlot), slot) || (int)slot >= GearTuning.SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            if (!Enum.IsDefined(typeof(Armour), weight)) throw new ArgumentOutOfRangeException(nameof(weight));
            if (!Enum.IsDefined(typeof(Rarity), rarity)) throw new ArgumentOutOfRangeException(nameof(rarity));
            return new GearItem(GearKind.Armour, null, slot, weight, rarity, seed, style, maker: maker);
        }

        // A stack of one resource; its rarity (colour) is the resource's own, set by the caller.
        public static GearItem OfResource(string resourceId, int count, Rarity rarity = Rarity.Common)
        {
            if (string.IsNullOrEmpty(resourceId)) throw new ArgumentException("A resource stack needs its id", nameof(resourceId));
            if (count < 1 || count > GearTuning.StackMax) throw new ArgumentOutOfRangeException(nameof(count));
            return new GearItem(GearKind.Resource, null, default, default, rarity, 0, 0, resourceId, count);
        }

        // Single torch with explicit remaining burn duration in seconds.
        public static GearItem OfTorch(float fuel = ShowcaseTuning.TorchBurnSeconds) =>
            new GearItem(GearKind.Resource, null, default, default, Rarity.Common, 0, 0, ShowcaseTuning.TorchId, 1,
                fuel: Math.Clamp(fuel, 0f, ShowcaseTuning.TorchBurnSeconds));

        // seed: its shape and details (0: the plain one). tint: the colour whoever sewed it chose, packed 0xRRGGBBAA; 0: the style's own.
        public static GearItem OfGarment(GearSlot slot, int style, int seed, uint tint = 0)
        {
            if (!Enum.IsDefined(typeof(GearSlot), slot)) throw new ArgumentOutOfRangeException(nameof(slot));
            if (style < 0) throw new ArgumentOutOfRangeException(nameof(style));
            return new GearItem(GearKind.Garment, null, slot, default, Rarity.Common, seed, style, tint: tint);
        }

        // Stockings made by a tailor: a catalog type and the crafter's colours. A civil accessory, so no rarity.
        public static GearItem OfStockings(int type, uint tint, uint tint2 = 0, uint bandTint = 0, uint bowTint = 0)
        {
            if (type < 0) throw new ArgumentOutOfRangeException(nameof(type));
            return new GearItem(GearKind.Garment, null, GearSlot.Stockings, default, Rarity.Common, 0, type, null, 1, tint, tint2, bandTint, bowTint);
        }

        // Gloves, arm warmers or sleeves made by a tailor: a catalog type and the crafter's seven colours. A civil accessory, so no rarity.
        public static GearItem OfGloves(int type, uint tint, uint tint2 = 0, uint bandTint = 0, uint cuffTint = 0, uint trimTint = 0, uint metalTint = 0, uint leatherTint = 0)
        {
            if (type < 0) throw new ArgumentOutOfRangeException(nameof(type));
            return new GearItem(GearKind.Garment, null, GearSlot.Gloves, default, Rarity.Common, 0, type, null, 1, tint, tint2, bandTint, 0, cuffTint, trimTint, metalTint, leatherTint);
        }
    }

    // The Boss's personal equipment and backpack. No class restrictions: only the hands rule (Adventurer.CanHold) applies.
    public class BossGear
    {
        public const int BackpackColumns = 6;
        public const int BackpackRows = 5;
        public const int BackpackSize = BackpackColumns * BackpackRows;

        public readonly GearItem[] Backpack = new GearItem[BackpackSize];
        public GearItem MainHand { get; internal set; }
        public GearItem OffHand { get; internal set; }
        public readonly GearItem[] Armour = new GearItem[GearTuning.SlotCount];
        public readonly GearItem[] Civil = new GearItem[GearTuning.CivilSlotCount];
        // The civil garments kept besides the ones worn (TailorTuning.WardrobeSize at most).
        public readonly System.Collections.Generic.List<GearItem> Wardrobe = new System.Collections.Generic.List<GearItem>();
        // The player's one-leg option for the worn stockings: 0 both legs, 1 left only, 2 right only (the numbers of StockingSides).
        public int StockingSides { get; set; }
        // The same option for the worn gloves: 0 both arms, 1 left only, 2 right only.
        public int GloveSides { get; set; }
        // The uniform top's look option: tucked into the skirt or trousers (true) or worn over them.
        public bool TopTuckedIn { get; set; }
        // The armour shows in the guild and the town too, not only on an outing.
        public bool ArmourAtHome { get; set; }
        // The item slots of the action bar (keys 6-9): ids of consumables in this backpack.
        public readonly QuickBar QuickBar = new QuickBar();
        // The quiver is the pack itself: ammunition stacks in the backpack, at most AmmoTuning.QuiverSize of each kind, and the
        // material chosen per kind (a resource id; null: whatever is carried).
        readonly string[] ammoChoice = new string[2];

        public int AmmoCount(AmmoKind kind)
        {
            int total = 0;
            foreach (var id in Ammo.Ids(kind)) total += CountResource(id);
            return total;
        }

        // What a shot takes: the chosen material while it lasts, else the first one carried; null with none.
        public string ChosenAmmo(AmmoKind kind)
        {
            string chosen = ammoChoice[(int)kind];
            if (chosen != null && CountResource(chosen) > 0) return chosen;
            foreach (var id in Ammo.Ids(kind))
                if (CountResource(id) > 0) return id;
            return null;
        }

        public bool ChooseAmmo(string id)
        {
            if (!(Ammo.KindOf(id) is AmmoKind kind) || CountResource(id) < 1) return false;
            ammoChoice[(int)kind] = id;
            return true;
        }

        // Moves the choice to the next material carried and returns it; null when there is no other.
        public string CycleAmmo(AmmoKind kind)
        {
            var ids = Ammo.Ids(kind);
            string now = ChosenAmmo(kind);
            int start = now == null ? -1 : IndexOf(ids, now);
            for (int i = 1; i < ids.Count; i++)
            {
                string id = ids[(start + i) % ids.Count];
                if (CountResource(id) < 1) continue;
                ammoChoice[(int)kind] = id;
                return id;
            }
            return null;
        }

        static int IndexOf(System.Collections.Generic.IReadOnlyList<string> list, string id)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] == id) return i;
            return -1;
        }

        public string[] AmmoChoices => (string[])ammoChoice.Clone();

        // From a save: ids that are not ammunition of that kind are dropped.
        public void LoadAmmoChoices(System.Collections.Generic.IReadOnlyList<string> ids)
        {
            for (int k = 0; k < ammoChoice.Length; k++)
                ammoChoice[k] = ids != null && k < ids.Count && Ammo.KindOf(ids[k]) == (AmmoKind)k ? ids[k] : null;
        }

        // StarterAmmo wooden arrows or bolts for the weapon in hand (carried: in the backpack too), unless some are carried already.
        public void GrantStarterAmmo(bool carried = false)
        {
            void For(GearItem item)
            {
                if (item?.Weapon != null && Ammo.KindFor(item.Weapon.Family) is AmmoKind kind && AmmoCount(kind) == 0)
                    AddResource(Ammo.Ids(kind)[0], AmmoTuning.StarterAmmo);
            }
            For(MainHand);
            if (carried)
                foreach (var item in (GearItem[])Backpack.Clone()) For(item);
        }

        public int FreeCells
        {
            get
            {
                int free = 0;
                for (int i = 0; i < Backpack.Length; i++)
                    if (Backpack[i] == null) free++;
                return free;
            }
        }

        public float PhysicalDefence => WornArmour.Defence(Armour, false);

        public float MagicalDefence => WornArmour.Defence(Armour, true);

        // Units of this resource that still fit: the room left in its stacks plus the free cells.
        public int RoomFor(string resourceId)
        {
            int room = FreeCells * GearTuning.StackMax;
            for (int i = 0; i < Backpack.Length; i++)
                if (Backpack[i] != null && Backpack[i].Kind == GearKind.Resource && Backpack[i].ResourceId == resourceId && !Backpack[i].HasPartialTorchFuel)
                    room += GearTuning.StackMax - Backpack[i].Count;
            if (Ammo.KindOf(resourceId) is AmmoKind kind) room = Math.Min(room, Math.Max(0, AmmoTuning.QuiverSize - AmmoCount(kind)));
            return room;
        }

        // The other piece that comes off when this one goes on, a dress and leg pieces not being worn together; null when none does.
        public GearItem TakenOffBy(GearItem item) => SlotTakenOffBy(item) is int i && i >= 0 ? Armour[i] : null;

        int SlotTakenOffBy(GearItem item) =>
            item == null || item.Kind != GearKind.Armour ? -1
            : item.IsDress ? (int)GearSlot.Legs
            : item.Slot == GearSlot.Legs && Armour[(int)GearSlot.Chest] is { IsDress: true } ? (int)GearSlot.Chest : -1;

        // Adds as many units as fit (filling its stacks first, then free cells) and returns how many went in.
        public int AddResource(string resourceId, int count, Rarity rarity = Rarity.Common)
        {
            if (string.IsNullOrEmpty(resourceId) || count < 1) return 0;
            if (Ammo.IsAmmo(resourceId)) count = Math.Min(count, RoomFor(resourceId)); // the quiver's limit
            int left = count;
            for (int i = 0; i < Backpack.Length && left > 0; i++)
            {
                var cell = Backpack[i];
                if (cell == null || cell.Kind != GearKind.Resource || cell.ResourceId != resourceId || cell.Count >= GearTuning.StackMax || cell.HasPartialTorchFuel) continue;
                int add = Math.Min(left, GearTuning.StackMax - cell.Count);
                Backpack[i] = GearItem.OfResource(resourceId, cell.Count + add, cell.Rarity);
                left -= add;
            }
            for (int i = 0; i < Backpack.Length && left > 0; i++)
            {
                if (Backpack[i] != null) continue;
                int add = Math.Min(left, GearTuning.StackMax);
                Backpack[i] = GearItem.OfResource(resourceId, add, rarity);
                left -= add;
            }
            return count - left;
        }

        // Takes units out of the stack in a cell (all of them empties the cell); false if it is not a resource or has fewer.
        public bool RemoveResource(int backpackIndex, int count)
        {
            if (backpackIndex < 0 || backpackIndex >= Backpack.Length || count < 1) return false;
            var cell = Backpack[backpackIndex];
            if (cell == null || cell.Kind != GearKind.Resource || cell.Count < count) return false;
            Backpack[backpackIndex] = cell.Count == count ? null : GearItem.OfResource(cell.ResourceId, cell.Count - count, cell.Rarity);
            return true;
        }

        // Total units of resourceId across all backpack cells.
        public int CountResource(string resourceId)
        {
            if (string.IsNullOrEmpty(resourceId)) return 0;
            int total = 0;
            for (int i = 0; i < Backpack.Length; i++)
            {
                var cell = Backpack[i];
                if (cell != null && cell.Kind == GearKind.Resource && cell.ResourceId == resourceId)
                    total += cell.Count;
            }
            return total;
        }

        // Removes count units of resourceId across backpack stacks atomically (draining from the end first).
        public bool RemoveResourceUnits(string resourceId, int count)
        {
            if (string.IsNullOrEmpty(resourceId) || count < 1 || CountResource(resourceId) < count) return false;
            int left = count;
            for (int i = Backpack.Length - 1; i >= 0 && left > 0; i--)
            {
                var cell = Backpack[i];
                if (cell == null || cell.Kind != GearKind.Resource || cell.ResourceId != resourceId) continue;
                int take = Math.Min(left, cell.Count);
                Backpack[i] = cell.Count == take ? null : GearItem.OfResource(cell.ResourceId, cell.Count - take, cell.Rarity);
                left -= take;
            }
            return true;
        }

        internal int CountCellsFreedByRemoving(string resourceId, int takeUnits)
        {
            int left = takeUnits;
            int freed = 0;
            for (int i = Backpack.Length - 1; i >= 0 && left > 0; i--)
            {
                var cell = Backpack[i];
                if (cell == null || cell.Kind != GearKind.Resource || cell.ResourceId != resourceId) continue;
                if (left >= cell.Count) { left -= cell.Count; freed++; }
                else break;
            }
            return freed;
        }

        // How many ingots can currently be smelted from oreId in the backpack without overflowing cells.
        public int MaxSmeltableIngots(string oreId)
        {
            int available = CountResource(oreId);
            var plan = Crafting.Smelt(oreId, available);
            if (plan.Ingots <= 0) return 0;
            int baseIngotRoom = RoomFor(plan.IngotId);
            for (int ingots = plan.Ingots; ingots >= 1; ingots--)
            {
                int freed = CountCellsFreedByRemoving(oreId, ingots * Crafting.OrePerIngot);
                if (ingots <= baseIngotRoom + freed * GearTuning.StackMax)
                    return ingots;
            }
            return 0;
        }

        // Smelts oreId stacks inside the backpack into ingots using Crafting.Smelt; never loses ore if the backpack has no room.
        public SmeltOutcome SmeltOre(string oreId, Rarity ingotRarity = Rarity.Common)
        {
            int available = CountResource(oreId);
            string ingotId = Crafting.IngotForOre(oreId);
            int ingots = MaxSmeltableIngots(oreId);
            if (ingots <= 0)
                return new SmeltOutcome(oreId, ingotId, 0, 0, available);

            int oreUsed = ingots * Crafting.OrePerIngot;
            RemoveResourceUnits(oreId, oreUsed);
            AddResource(ingotId, ingots, ingotRarity);
            return new SmeltOutcome(oreId, ingotId, oreUsed, ingots, available - oreUsed);
        }

        public bool CanHoldTorchInOffHand => MainHand?.Weapon == null || MainHand.Weapon.Hands != Handedness.TwoHanded;
        public float OffHandTorchFuel => OffHand != null && OffHand.IsTorch ? OffHand.Fuel : 0f;

        public bool EquipTorchFromBackpack()
        {
            if (OffHand != null || !CanHoldTorchInOffHand) return false;
            int best = -1;
            float bestFuel = float.PositiveInfinity;
            for (int i = 0; i < Backpack.Length; i++)
            {
                var cell = Backpack[i];
                if (cell == null || !cell.IsTorch) continue;
                if (cell.Fuel <= 0f) { Backpack[i] = null; continue; }
                if (cell.Fuel < bestFuel) { best = i; bestFuel = cell.Fuel; }
            }
            return best >= 0 && Equip(best, offHand: true);
        }

        public float ConsumeOffHandTorch()
        {
            if (OffHand == null || !OffHand.IsTorch) return 0f;
            float fuel = OffHand.Fuel > 0f ? OffHand.Fuel : 0f;
            OffHand = null;
            return fuel;
        }

        public bool EquipTorchDirect(float fuel)
        {
            if (OffHand != null || !CanHoldTorchInOffHand || fuel <= 0f) return false;
            OffHand = GearItem.OfTorch(fuel);
            return true;
        }

        public bool DrainOffHandTorch(float seconds)
        {
            if (OffHand == null || !OffHand.IsTorch || seconds <= 0f) return false;
            OffHand.Fuel = Math.Max(0f, OffHand.Fuel - seconds);
            if (OffHand.Fuel > 0f) return false;
            OffHand = null;
            return true;
        }

        public bool TryAddToBackpack(GearItem item)
        {
            if (item == null) return false;
            if (item.IsTorch && item.Fuel <= 0f) return false;
            if (item.Kind == GearKind.Resource && !item.HasPartialTorchFuel)
                return RoomFor(item.ResourceId) >= item.Count && AddResource(item.ResourceId, item.Count, item.Rarity) == item.Count;
            for (int i = 0; i < Backpack.Length; i++)
            {
                if (Backpack[i] != null) continue;
                Backpack[i] = item;
                return true;
            }
            return false;
        }

        // Equips the item at backpackIndex in its natural slot. Displaced items return to free bag cells
        // after freeing backpackIndex; if there is not enough room, nothing changes and false is returned.
        public bool Equip(int backpackIndex, bool offHand = false)
        {
            if (backpackIndex < 0 || backpackIndex >= Backpack.Length) return false;
            var item = Backpack[backpackIndex];
            if (item == null) return false;

            switch (item.Kind)
            {
                case GearKind.Armour:
                {
                    int slot = (int)item.Slot;
                    var prev = Armour[slot];
                    // A dress takes the Legs piece off, and Legs armour the dress, as a two-handed weapon both hands.
                    int other = SlotTakenOffBy(item);
                    var prev2 = other >= 0 ? Armour[other] : null;
                    if (prev != null && prev2 != null && FreeCells < 1) return false;
                    Backpack[backpackIndex] = null;
                    Armour[slot] = item;
                    if (other >= 0) Armour[other] = null;
                    if (prev != null) TryAddToBackpack(prev);
                    if (prev2 != null) TryAddToBackpack(prev2);
                    return true;
                }
                case GearKind.Garment:
                {
                    int slot = (int)item.Slot;
                    var prev = Civil[slot];
                    Backpack[backpackIndex] = null;
                    Civil[slot] = item;
                    if (prev != null) TryAddToBackpack(prev);
                    return true;
                }
                case GearKind.Resource when item.IsTorch:
                {
                    if (item.Fuel <= 0f)
                    {
                        Backpack[backpackIndex] = null;
                        return false;
                    }
                    GearItem newMain = MainHand;
                    GearItem displaced1 = OffHand;
                    GearItem displaced2 = null;
                    if (newMain != null && newMain.Weapon != null && newMain.Weapon.Hands == Handedness.TwoHanded)
                    {
                        displaced2 = newMain;
                        newMain = null;
                    }
                    int freed = item.Count <= 1 ? 1 : 0;
                    int needed = (displaced1 != null ? 1 : 0) + (displaced2 != null ? 1 : 0);
                    if (needed > FreeCells + freed) return false;

                    float fuel = item.Fuel;
                    Backpack[backpackIndex] = item.Count > 1
                        ? GearItem.OfResource(item.ResourceId, item.Count - 1, item.Rarity)
                        : null;
                    MainHand = newMain;
                    OffHand = GearItem.OfTorch(fuel);
                    if (displaced1 != null) TryAddToBackpack(displaced1);
                    if (displaced2 != null) TryAddToBackpack(displaced2);
                    return true;
                }
                case GearKind.Weapon:
                {
                    if (item.Weapon == null) return false;
                    var hands = item.Weapon.Hands;
                    bool placeOff = hands == Handedness.OffHandOnly || (offHand && hands == Handedness.OneHanded);

                    GearItem newMain, newOff;
                    GearItem displaced1, displaced2 = null;
                    if (!placeOff)
                    {
                        displaced1 = MainHand;
                        newMain = item;
                        newOff = OffHand;
                        if (newOff != null && !CanHoldHands(newMain.Weapon, newOff))
                        {
                            displaced2 = newOff;
                            newOff = null;
                        }
                    }
                    else
                    {
                        displaced1 = OffHand;
                        newMain = MainHand;
                        newOff = item;
                        if (newMain != null && !CanHoldHands(newMain.Weapon, newOff))
                        {
                            displaced2 = newMain;
                            newMain = null;
                        }
                    }

                    if (!CanHoldHands(newMain?.Weapon, newOff)) return false;

                    int needed = (displaced1 != null ? 1 : 0) + (displaced2 != null ? 1 : 0);
                    if (needed > FreeCells + 1) return false;

                    Backpack[backpackIndex] = null;
                    MainHand = newMain;
                    OffHand = newOff;
                    if (displaced1 != null) TryAddToBackpack(displaced1);
                    if (displaced2 != null) TryAddToBackpack(displaced2);
                    return true;
                }
                default:
                    return false;
            }
        }

        static bool CanHoldHands(Weapon main, GearItem off)
        {
            if (off != null && off.IsTorch) return main == null || main.Hands != Handedness.TwoHanded;
            return Adventurer.CanHold(main, off?.Weapon);
        }

        public bool Unequip(GearSlot slot, bool civil = false)
        {
            if (!Enum.IsDefined(typeof(GearSlot), slot)) return false;
            var slots = civil ? Civil : Armour;
            int index = (int)slot;
            if (index >= slots.Length) return false;
            var item = slots[index];
            if (item == null || !TryAddToBackpack(item)) return false;
            slots[index] = null;
            return true;
        }

        public bool UnequipHand(bool off = false)
        {
            var item = off ? OffHand : MainHand;
            if (item == null) return false;
            if (item.IsTorch && item.Fuel <= 0f)
            {
                if (off) OffHand = null;
                else MainHand = null;
                return true;
            }
            if (!TryAddToBackpack(item)) return false;
            if (off) OffHand = null;
            else MainHand = null;
            return true;
        }

        // What the arena fights with: the weapons in hand and the worn armour's set (WornArmour.Set). The defence itself comes
        // from PhysicalDefence and MagicalDefence, not from this set. Null when the main hand is empty: there is nothing to attack with.
        public Loadout ToLoadout()
        {
            if (MainHand?.Weapon == null) return null;
            var (weight, tier) = WornArmour.Set(Armour);
            return new Loadout(MainHand.Weapon, OffHand?.Weapon, weight, tier, WornArmour.Kg(Armour));
        }

        // What the player fights with when the main hand is empty too: a one-handed weapon in the other hand, else the fists.
        // shortcut: a shield alone stays on the arm unused (the punches take both hands); worth it if someone plays shield and fists.
        public Loadout CombatLoadout()
        {
            if (ToLoadout() is Loadout armed) return armed;
            var (weight, tier) = WornArmour.Set(Armour);
            var other = OffHand?.Weapon;
            return new Loadout(other != null && other.Hands == Handedness.OneHanded ? other : Weapon.Fists(), null, weight, tier, WornArmour.Kg(Armour));
        }

        internal void Clear()
        {
            MainHand = null;
            OffHand = null;
            Array.Clear(Backpack, 0, Backpack.Length);
            Array.Clear(Armour, 0, Armour.Length);
            Array.Clear(Civil, 0, Civil.Length);
            Wardrobe.Clear();
            StockingSides = 0;
            GloveSides = 0;
            TopTuckedIn = false;
            ArmourAtHome = false;
            QuickBar.ClearAll();
            Array.Clear(ammoChoice, 0, ammoChoice.Length);
        }

        // Becomes a copy of another pack (the one that came back from an outing): every cell, slot, option and the bar.
        // Items are shared, not cloned: GearItem never changes, and the other pack is dropped.
        public void CopyFrom(BossGear other)
        {
            if (other == null || other == this) return;
            Array.Copy(other.Backpack, Backpack, Backpack.Length);
            Array.Copy(other.Armour, Armour, Armour.Length);
            Array.Copy(other.Civil, Civil, Civil.Length);
            Wardrobe.Clear();
            Wardrobe.AddRange(other.Wardrobe);
            MainHand = other.MainHand;
            OffHand = other.OffHand;
            StockingSides = other.StockingSides;
            GloveSides = other.GloveSides;
            TopTuckedIn = other.TopTuckedIn;
            ArmourAtHome = other.ArmourAtHome;
            QuickBar.Load(other.QuickBar.ToArray());
            Array.Copy(other.ammoChoice, ammoChoice, ammoChoice.Length);
        }

        // Shirt, trousers and boots: separate garments the Boss starts with and may take off or swap (author, 2026-11-26).
        public static GearItem[] BossClothes() => new[]
        {
            GearItem.OfGarment(GearSlot.Chest, GearTuning.BossShirtStyle, 0),
            GearItem.OfGarment(GearSlot.Legs, GearTuning.BossTrousersStyle, 0),
            GearItem.OfGarment(GearSlot.Feet, GearTuning.BossBootsStyle, 0),
        };

        public static BossGear Starter()
        {
            var gear = new BossGear
            {
                MainHand = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Sword, GearTuning.StarterWeaponSeed, null, Rarity.Common)),
            };
            foreach (var garment in BossClothes()) gear.Civil[(int)garment.Slot] = garment;
            return gear;
        }
    }
}
