using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // What an adventurer asks the Boss for at the counter. Not saved.
    public sealed class TradeOffer
    {
        public readonly Adventurer Adventurer;
        public readonly bool Selling; // true: it sells to the guild; false: it buys from it
        public readonly List<(string resourceId, int units)> Items = new List<(string, int)>();
        public int Price; // total, copper
        internal int Margin; // a purchase: what the till keeps (the rest is the Crown's)

        internal TradeOffer(Adventurer adventurer, bool selling)
        {
            Adventurer = adventurer;
            Selling = selling;
        }
    }

    // Purchases and sales at the guild counter: the ones that wait for the Boss's yes while no receptionist answers it, and the
    // effect of a purchase, shared with the automatic path (TryBuyCanteen, TryBuyWheat, TryBuyJobBook).
    public partial class Guild
    {
        public bool CounterApprovalNeeded; // set by Game; not saved
        // A viewer's adventurer cannot walk up and ask, so it keeps buying by itself while the shop is open.
        bool BuysByItself(Adventurer a) => GuildShopOpen && (!CounterApprovalNeeded || IsChatViewer(a));

        // The next thing this adventurer would ask the Boss for, or null.
        public TradeOffer NextTradeOffer(Adventurer a)
        {
            if (!CounterApprovalNeeded || a == null || a == PlayerAdventurer || IsChatViewer(a)) return null;
            if (CanteenDeal(a) is TradeOffer canteen) return canteen;
            if (a.Wheat < NeedsTuning.WheatPerBread && WheatDeal(a) is TradeOffer wheat
                && wheat.Items[0].units >= NeedsTuning.WheatPerBread - a.Wheat) return wheat;
            return BookDeal(a) ?? SaleOffer(a);
        }

        // Why the offer cannot be accepted now (on screen), or null.
        public string TradeBlocker(TradeOffer o)
        {
            if (o == null) return "No hay trato";
            var a = o.Adventurer;
            if (!o.Selling)
            {
                if (a.Copper < o.Price) return "Ya no le alcanza el dinero";
                var (id, units) = o.Items[0];
                var now = id == ShowcaseTuning.CanteenId ? CanteenDeal(a) : id == NeedsTuning.WheatId ? WheatDeal(a) : BookDeal(a);
                if (now == null || now.Items[0].units < units) return "Ya no puede comprarlo";
                return (long)o.Price * now.Items[0].units == (long)now.Price * units ? null : "Cambió el precio";
            }
            int price = 0, count = 0;
            foreach (var (id, units) in o.Items)
            {
                var r = Story.FindResource(id);
                if (PackCount(a, id) < units) return "Ya no lo tiene";
                if (!GuildBuys(r)) return "El gremio ya no lo compra";
                price += BuyPrice(r) * units;
                count += units;
            }
            if (price != o.Price) return "Cambió el precio";
            if (StockUnits + count > StockCapacity) return "Almacén lleno";
            return Copper < price ? "No alcanza la caja" : null;
        }

        public bool AcceptTrade(TradeOffer o)
        {
            if (TradeBlocker(o) != null) return false;
            if (!o.Selling) CompletePurchase(o);
            else
                foreach (var (id, units) in o.Items)
                {
                    var r = Story.FindResource(id);
                    BuyFromPack(o.Adventurer, r, units, BuyPrice(r));
                }
            return true;
        }

        // The three purchases, without asking whether the shop is open; null when the adventurer cannot make it.
        TradeOffer CanteenDeal(Adventurer a)
        {
            if (a == null || a == PlayerAdventurer || a.Water > 0 || a.EmptyCanteens > 0) return null;
            int price = ShowcasePrice(Story?.FindResource(ShowcaseTuning.CanteenId));
            if (price <= 0 || a.Copper < price) return null;
            return Purchase(a, ShowcaseTuning.CanteenId, 1, price, ShowcaseTuning.CanteenCrownCost);
        }

        TradeOffer WheatDeal(Adventurer a)
        {
            if (a == null || a == PlayerAdventurer || a.MainJobLevel(MainJob.Cook) <= 0) return null;
            var wheat = Story?.FindResource(NeedsTuning.WheatId);
            if (wheat == null) return null;
            int unitPrice = ShowcasePrice(wheat);
            if (unitPrice <= 0) return null;
            int count = Math.Min(NeedsTuning.CookWheatBatch, Math.Max(0, a.Copper) / unitPrice);
            if (count <= 0) return null;
            return Purchase(a, NeedsTuning.WheatId, count, count * unitPrice, count * ShowcaseCrownCost(wheat));
        }

        TradeOffer BookDeal(Adventurer a)
        {
            if (a == null || IsChatViewer(a) || a == PlayerAdventurer || a.HasMainJob || !WantsCookBook(a)) return null;
            int price = ShowcaseBookSalePrice();
            if (a.Copper < (long)price * ShowcaseTuning.NpcBookComfort) return null;
            return Purchase(a, ShowcaseTuning.CookBookId, 1, price, ShowcaseTuning.BookCrownCost);
        }

        // Units of a showcase sale the storeroom covers; the Crown supplies the rest.
        public int FromStock(string id, int units) =>
            Math.Max(0, Math.Min(units, id != null && Stock.TryGetValue(id, out int had) ? had : 0));

        static TradeOffer Purchase(Adventurer a, string id, int units, int price, int crownCost)
        {
            var o = new TradeOffer(a, false) { Price = price, Margin = Math.Max(0, price - crownCost) };
            o.Items.Add((id, units));
            return o;
        }

        void CompletePurchase(TradeOffer o)
        {
            var a = o.Adventurer;
            var (id, units) = o.Items[0];
            // Author, 2026-11-28: what the storeroom holds goes first (the guild keeps all it is paid for it);
            // only the rest is ordered from the Crown, which takes its cost out of the price.
            int fromStock = FromStock(id, units);
            TakeStock(id, fromStock);
            int crownCost = (o.Price - o.Margin) / Math.Max(1, units) * (units - fromStock);
            int income = Math.Max(0, o.Price - crownCost);
            a.Copper -= o.Price;
            Copper += income;
            ShopIncomeToday += income;
            if (id == ShowcaseTuning.CanteenId) a.EmptyCanteens += units;
            else if (id == NeedsTuning.WheatId) a.Wheat += units;
            else a.SetMainJobLevel(MainJob.Cook, 1);
            a.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
        }

        // What the guild would buy from the pack (as SellPack), dearest first, as far as the storeroom and the till reach.
        TradeOffer SaleOffer(Adventurer a)
        {
            bool cook = a.MainJobLevel(MainJob.Cook) > 0; // a cook keeps its wheat to bake
            var (woodNeed, stoneNeed) = MaterialsNeeded(a);
            var home = HomeOf(a);
            var wanted = a.Pack.Keys.Select(id => (r: Story?.FindResource(id), n: SpareUnits(a, id, woodNeed, stoneNeed, home)))
                .Where(x => GuildBuys(x.r) && !(cook && x.r.Id == NeedsTuning.WheatId))
                .OrderByDescending(x => BuyPrice(x.r)).ThenBy(x => x.r.Id, StringComparer.Ordinal);
            var offer = new TradeOffer(a, true);
            int room = Math.Max(0, StockCapacity - StockUnits), till = Copper;
            foreach (var (r, n) in wanted)
            {
                int price = BuyPrice(r), units = Math.Min(Math.Min(n, room), till / price);
                if (units <= 0) continue;
                offer.Items.Add((r.Id, units));
                offer.Price += units * price;
                room -= units;
                till -= units * price;
            }
            return offer.Price > 0 ? offer : null;
        }
    }
}
