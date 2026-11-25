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
        public const int StarterWeaponSeed = 42; // SwordShape length 0.613 < 0.75: ShortSword
        public const int StackMax = 99; // units of one resource per backpack cell

        // Slot shares of a complete armour set's defence; they sum to 1.
        public const float HeadShare = 0.20f;
        public const float ChestShare = 0.35f;
        public const float HandsShare = 0.15f;
        public const float LegsShare = 0.20f;
        public const float FeetShare = 0.10f;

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
        // Slot Stockings: Style is the StockingCatalog type; the crafter's colours as packed 0xRRGGBBAA (knit, stripes, band, bow;
        // band alpha 0 = the knit colour, bow alpha 0 = no bow). Zero for everything else.
        public uint Tint { get; }
        public uint Tint2 { get; }
        public uint BandTint { get; }
        public uint BowTint { get; }

        // Armour rarity maps to metal tier 1..DefenceTuning.MaxTier (Common = iron = 1 .. Mythic = adamantite = 6).
        public int Tier => Kind == GearKind.Armour ? Math.Clamp((int)Rarity + 1, 1, DefenceTuning.MaxTier) : 0;

        public float PhysicalDefence => Kind == GearKind.Armour
            ? DefenceRules.Defence(Weight, Tier, false) * GearTuning.SlotShare(Slot)
            : 0f;

        public float MagicalDefence => Kind == GearKind.Armour
            ? DefenceRules.Defence(Weight, Tier, true) * GearTuning.SlotShare(Slot)
            : 0f;

        GearItem(GearKind kind, Weapon weapon, GearSlot slot, Armour weight, Rarity rarity, int seed, int style, string resourceId = null, int count = 1,
            uint tint = 0, uint tint2 = 0, uint bandTint = 0, uint bowTint = 0)
        {
            Kind = kind;
            Weapon = weapon;
            Slot = slot;
            Weight = weight;
            Rarity = rarity;
            Seed = seed;
            Style = style;
            ResourceId = resourceId;
            Count = count;
            Tint = tint;
            Tint2 = tint2;
            BandTint = bandTint;
            BowTint = bowTint;
        }

        public static GearItem OfWeapon(Weapon weapon)
        {
            if (weapon == null) throw new ArgumentNullException(nameof(weapon));
            return new GearItem(GearKind.Weapon, weapon, default, default, weapon.Rarity, 0, 0);
        }

        public static GearItem OfArmour(GearSlot slot, Armour weight, Rarity rarity, int seed)
        {
            if (!Enum.IsDefined(typeof(GearSlot), slot) || (int)slot >= GearTuning.SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            if (!Enum.IsDefined(typeof(Armour), weight)) throw new ArgumentOutOfRangeException(nameof(weight));
            if (!Enum.IsDefined(typeof(Rarity), rarity)) throw new ArgumentOutOfRangeException(nameof(rarity));
            return new GearItem(GearKind.Armour, null, slot, weight, rarity, seed, 0);
        }

        // A stack of one resource; its rarity (colour) is the resource's own, set by the caller.
        public static GearItem OfResource(string resourceId, int count, Rarity rarity = Rarity.Common)
        {
            if (string.IsNullOrEmpty(resourceId)) throw new ArgumentException("A resource stack needs its id", nameof(resourceId));
            if (count < 1 || count > GearTuning.StackMax) throw new ArgumentOutOfRangeException(nameof(count));
            return new GearItem(GearKind.Resource, null, default, default, rarity, 0, 0, resourceId, count);
        }

        public static GearItem OfGarment(GearSlot slot, int style, int seed)
        {
            if (!Enum.IsDefined(typeof(GearSlot), slot)) throw new ArgumentOutOfRangeException(nameof(slot));
            if (style < 0) throw new ArgumentOutOfRangeException(nameof(style));
            return new GearItem(GearKind.Garment, null, slot, default, Rarity.Common, seed, style);
        }

        // Stockings made by a tailor: a catalog type and the crafter's colours. A civil accessory, so no rarity.
        public static GearItem OfStockings(int type, uint tint, uint tint2 = 0, uint bandTint = 0, uint bowTint = 0)
        {
            if (type < 0) throw new ArgumentOutOfRangeException(nameof(type));
            return new GearItem(GearKind.Garment, null, GearSlot.Stockings, default, Rarity.Common, 0, type, null, 1, tint, tint2, bandTint, bowTint);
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
        // The player's one-leg option for the worn stockings: 0 both legs, 1 left only, 2 right only (the numbers of StockingSides).
        public int StockingSides { get; set; }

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

        public float PhysicalDefence
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < Armour.Length; i++)
                    if (Armour[i] != null) total += Armour[i].PhysicalDefence;
                return total;
            }
        }

        public float MagicalDefence
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < Armour.Length; i++)
                    if (Armour[i] != null) total += Armour[i].MagicalDefence;
                return total;
            }
        }

        // Units of this resource that still fit: the room left in its stacks plus the free cells.
        public int RoomFor(string resourceId)
        {
            int room = FreeCells * GearTuning.StackMax;
            for (int i = 0; i < Backpack.Length; i++)
                if (Backpack[i] != null && Backpack[i].Kind == GearKind.Resource && Backpack[i].ResourceId == resourceId)
                    room += GearTuning.StackMax - Backpack[i].Count;
            return room;
        }

        // Adds as many units as fit (filling its stacks first, then free cells) and returns how many went in.
        public int AddResource(string resourceId, int count, Rarity rarity = Rarity.Common)
        {
            if (string.IsNullOrEmpty(resourceId) || count < 1) return 0;
            int left = count;
            for (int i = 0; i < Backpack.Length && left > 0; i++)
            {
                var cell = Backpack[i];
                if (cell == null || cell.Kind != GearKind.Resource || cell.ResourceId != resourceId || cell.Count >= GearTuning.StackMax) continue;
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

        public bool TryAddToBackpack(GearItem item)
        {
            if (item == null) return false;
            if (item.Kind == GearKind.Resource)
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
                    Backpack[backpackIndex] = null;
                    Armour[slot] = item;
                    if (prev != null) TryAddToBackpack(prev);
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
                        if (newOff != null && !Adventurer.CanHold(newMain.Weapon, newOff.Weapon))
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
                        if (newMain != null && !Adventurer.CanHold(newMain.Weapon, newOff.Weapon))
                        {
                            displaced2 = newMain;
                            newMain = null;
                        }
                    }

                    if (!Adventurer.CanHold(newMain?.Weapon, newOff?.Weapon)) return false;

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
            if (item == null || !TryAddToBackpack(item)) return false;
            if (off) OffHand = null;
            else MainHand = null;
            return true;
        }

        // What the arena fights with: the weapons in hand and the weight class most of the worn armour belongs to (a tie goes to
        // the heavier one; nothing worn: the loadout picks by weapon). The defence itself comes from PhysicalDefence and
        // MagicalDefence, not from this set. Null when the main hand is empty: there is nothing to attack with.
        public Loadout ToLoadout()
        {
            if (MainHand?.Weapon == null) return null;
            var count = new int[CombatTuning.ArmourWeight.Length];
            int tierSum = 0, worn = 0;
            foreach (var piece in Armour)
            {
                if (piece == null) continue;
                count[(int)piece.Weight]++;
                tierSum += piece.Tier;
                worn++;
            }
            AdventurersGuild.Core.Armour? dominant = null;
            if (worn > 0)
            {
                int best = 0;
                for (int w = 0; w < count.Length; w++)
                    if (count[w] >= count[best]) best = w; // >= : a tie goes to the heavier weight
                dominant = (AdventurersGuild.Core.Armour)best;
            }
            return new Loadout(MainHand.Weapon, OffHand?.Weapon, dominant, worn > 0 ? tierSum / worn : 0);
        }

        internal void Clear()
        {
            MainHand = null;
            OffHand = null;
            Array.Clear(Backpack, 0, Backpack.Length);
            Array.Clear(Armour, 0, Armour.Length);
            Array.Clear(Civil, 0, Civil.Length);
            StockingSides = 0;
        }

        public static BossGear Starter() => new BossGear
        {
            MainHand = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Sword, GearTuning.StarterWeaponSeed, null, Rarity.Common)),
        };
    }
}
