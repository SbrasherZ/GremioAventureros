using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // The guild shop's own goods: slots on the counter, refilled from the storeroom, which the Boss stocks by ordering from the
    // Crown (author, 2026-12-27). It replaces the Crown's endless goods.
    public static class ShopTuning
    {
        public const int SlotUnits = 20;                               // of one product; a weapon or a piece of armour takes a whole slot
        static readonly int[] SlotsByLevel = { 10, 15, 20 };           // per counter level
        public const int WholesalePercent = 70;                        // of the list price: what the Crown charges the guild
        public const double UrgentHours = 1;                           // an urgent order, at the list price, takes this long
        public const double RestockHours = 0.5;                        // a receptionist refills one slot this often
        // On the shelves of a new guild, so nobody goes hungry or thirsty the first day.
        public static readonly string[] StartingGoods = { ShowcaseTuning.CanteenId, NeedsTuning.WheatId, ShowcaseTuning.TorchId };

        public static int Slots(int counterLevel) => SlotsByLevel[Math.Clamp(counterLevel, 1, SlotsByLevel.Length) - 1];
        public static int Wholesale(int listPrice) => Math.Max(1, listPrice * WholesalePercent / 100);
    }

    // Paid for and on its way to the storeroom. Id: a resource's, or a kind of armour's (Guild.ArmourKindId).
    public sealed class SupplyOrder
    {
        public string Id;
        public int Units;
        public double DueHours; // Guild.ElapsedHours
    }

    public partial class Guild
    {
        public readonly Dictionary<string, int> ShelfUnits = new Dictionary<string, int>(); // listed resource id -> units on the counter
        public readonly List<SupplyOrder> SupplyOrders = new List<SupplyOrder>();
        public readonly SortedDictionary<string, int> StandingOrders = new SortedDictionary<string, int>(StringComparer.Ordinal); // id -> units, every dawn
        public readonly List<(string id, int units)> SuppliesArrived = new List<(string, int)>(); // by the latest Advance call
        double restockHours;

        // shortcut: in adventurer mode nobody runs the guild, so the Crown still supplies what the shelves lack.
        bool CrownRunsShop => AdventurerMode;

        public int ShopSlots => ShopTuning.Slots(CounterLevel);
        public int ShopSlotsUsed => Listings.Count + SaleList.Count + ArmourSaleList.Count;
        public int ShopSlotsFree => Math.Max(0, ShopSlots - ShopSlotsUsed);

        // Goods and the cooks' wheat always sell at the list price; the Boss sets the price of the rest.
        public static bool HasListPrice(Resource r) => IsGoods(r) || r?.Id == NeedsTuning.WheatId;

        public static bool CanDisplay(Resource r) => !IsGoods(r) || ShowcaseTabOf(r) != null; // no water

        public int OnShelf(string id) => !string.IsNullOrEmpty(id) && ShelfUnits.TryGetValue(id, out int n) ? n : 0;

        // Units of a sale the counter can hand over now.
        int CanSell(string id, int units) => CrownRunsShop ? units : Math.Min(units, OnShelf(id));

        // From the storeroom to a listed product's slot. Returns the units moved.
        public int FillSlot(string id)
        {
            if (!IsListed(id) || !Stock.TryGetValue(id, out int stored)) return 0;
            int move = Math.Min(stored, ShopTuning.SlotUnits - OnShelf(id));
            if (move <= 0) return 0;
            Take(Stock, id, move);
            Add(ShelfUnits, id, move);
            return move;
        }

        public int FillShop() => Listings.Keys.ToList().Sum(FillSlot);

        // A receptionist refills the emptiest slot the storeroom can help, one at a time.
        void RestockByReceptionist(double hours)
        {
            if (!ReceptionistHired) { restockHours = 0; return; }
            for (restockHours += hours; restockHours >= ShopTuning.RestockHours; restockHours -= ShopTuning.RestockHours)
            {
                string next = Listings.Keys.Where(id => OnShelf(id) < ShopTuning.SlotUnits && Stock.ContainsKey(id))
                    .OrderBy(OnShelf).ThenBy(id => id, StringComparer.Ordinal).FirstOrDefault();
                if (next == null) { restockHours = 0; return; }
                FillSlot(next);
            }
        }

        public void StockNewShop()
        {
            foreach (var id in ShopTuning.StartingGoods)
            {
                Listings[id] = 0;
                ShelfUnits[id] = ShopTuning.SlotUnits;
            }
        }

        // ---------- Orders to the Crown ----------

        const string ArmourKindPrefix = "armadura:";
        public static string ArmourKindId(Armour weight, GearSlot slot) => $"{ArmourKindPrefix}{weight}:{slot}";

        public static bool IsArmourKind(string id, out Armour weight, out GearSlot slot)
        {
            weight = default;
            slot = default;
            if (id == null || !id.StartsWith(ArmourKindPrefix, StringComparison.Ordinal)) return false;
            var parts = id.Split(':');
            return parts.Length == 3 && Enum.TryParse(parts[1], out weight) && Enum.TryParse(parts[2], out slot)
                && Array.IndexOf(ArmouryTuning.ShopWeights, weight) >= 0 && Array.IndexOf(ArmouryTuning.BuyOrder, slot) >= 0;
        }

        // What the guild pays the Crown for one; 0: the Crown does not send it.
        public int SupplyCost(string id, bool urgent = false)
        {
            if (IsArmourKind(id, out var weight, out var slot))
                return CrownPiece(weight, slot) is GearItem piece ? (urgent ? ArmourValue(piece) : ArmourCrownCost(piece)) : 0;
            var r = Story?.FindResource(id);
            return !IsSoldInShowcase(r) ? 0 : urgent ? ShowcasePrice(r) : ShowcaseCrownCost(r);
        }

        public int SuppliesPending(string id) => SupplyOrders.Where(o => o.Id == id).Sum(o => o.Units);

        // Units the storeroom has room for, counting what is on its way.
        public int SupplyRoom(string id)
        {
            bool armour = IsArmourKind(id, out _, out _);
            int coming = SupplyOrders.Where(o => IsArmourKind(o.Id, out _, out _) == armour).Sum(o => o.Units);
            return Math.Max(0, (armour ? WeaponStorageCapacity - ArmourStorage.Count : StockCapacity - StockUnits) - coming);
        }

        // Why the order cannot be placed (on screen), or null.
        public string SupplyBlocker(string id, int units, bool urgent = false)
        {
            int cost = SupplyCost(id, urgent);
            if (cost <= 0 || units <= 0 || Day <= 0) return "La Corona no lo envía";
            if (SupplyRoom(id) < units) return "No hay lugar en el almacén";
            return Copper < (long)cost * units ? "No alcanza la caja" : null;
        }

        // Paid now; it reaches the storeroom at the next dawn or, urgent, in an hour.
        public bool OrderSupplies(string id, int units, bool urgent = false)
        {
            if (SupplyBlocker(id, units, urgent) != null || !Spend(SupplyCost(id, urgent) * units)) return false;
            double due = urgent ? ElapsedHours + ShopTuning.UrgentHours : Day * 24.0;
            var same = SupplyOrders.Find(o => o.Id == id && o.DueHours == due);
            if (same != null) same.Units += units;
            else SupplyOrders.Add(new SupplyOrder { Id = id, Units = units, DueHours = due });
            return true;
        }

        public void SetStandingOrder(string id, int units)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (units <= 0) StandingOrders.Remove(id);
            else StandingOrders[id] = units;
        }

        // Skipped the days the till or the storeroom cannot take it, or while the storeroom still holds that much.
        void PlaceStandingOrders()
        {
            foreach (var pair in StandingOrders)
                if (Stored(pair.Key) < pair.Value) OrderSupplies(pair.Key, pair.Value);
        }

        public int Stored(string id) => IsArmourKind(id, out var weight, out var slot)
            ? ArmourStorage.Count(p => IsCrownKind(p, weight, slot))
            : id != null && Stock.TryGetValue(id, out int n) ? n : 0;

        static bool IsCrownKind(GearItem p, Armour weight, GearSlot slot) =>
            p != null && p.Weight == weight && p.Slot == slot && !p.IsDress && p.Rarity == Rarity.Common && ArmouryTuning.IsCrownSeed(p.Seed);

        // What does not fit waits at the door until there is room.
        void ReceiveSupplies()
        {
            for (int i = 0; i < SupplyOrders.Count; i++)
            {
                var o = SupplyOrders[i];
                if (o.DueHours > ElapsedHours) continue;
                int got = 0;
                if (IsArmourKind(o.Id, out var weight, out var slot))
                    for (; got < o.Units && ArmourStorage.Count < WeaponStorageCapacity; got++)
                        ArmourStorage.Add(GearItem.OfArmour(slot, weight, Rarity.Common, ArmouryTuning.CrownLook(Day, (int)weight * 8 + (int)slot, o.Units - got)));
                else got = AddStock(o.Id, o.Units);
                if (got > 0) SuppliesArrived.Add((o.Id, got));
                o.Units -= got;
            }
            SupplyOrders.RemoveAll(o => o.Units <= 0);
        }
    }
}
