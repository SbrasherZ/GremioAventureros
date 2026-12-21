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
        public GearItem Armour; // a piece of armour instead of Items; it is put on at once
        internal ArmourOffer Listed; // that piece comes from the storeroom's sale list (null: a Common one, from the Crown)
        internal Home Shop; // that piece is an NPC's, in its shop (Guild.BuyArmourAtShop)
        public bool FromStorage => Listed != null;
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
        // Viewers' adventurers queue for everything like the guild's own NPCs (author, 2026-11-29).
        bool BuysByItself => GuildShopOpen && !CounterApprovalNeeded;

        // The next thing this adventurer would ask the Boss for, or null.
        public TradeOffer NextTradeOffer(Adventurer a)
        {
            if (!CounterApprovalNeeded || a == null || a == PlayerAdventurer) return null;
            if (CanteenDeal(a) is TradeOffer canteen) return canteen;
            if (a.Wheat < NeedsTuning.WheatPerBread && WheatDeal(a) is TradeOffer wheat
                && wheat.Items[0].units >= NeedsTuning.WheatPerBread - a.Wheat) return wheat;
            return BookDeal(a) ?? SpareCanteenDeal(a) ?? ArmourDeal(a) ?? TorchDeal(a) ?? SaleOffer(a);
        }

        // Who walks up next out of the free ones: somebody with no canteen first, then a cook out of wheat (the guild's bread), then
        // whoever has waited longest since its last turn: a Boss who never answers does not leave the same few ahead of everyone.
        // cooldownUntil: when each may ask again, in game days (missing: never asked).
        public TradeOffer NextTradeAsker(IReadOnlyDictionary<Adventurer, double> cooldownUntil, double now, Func<Adventurer, bool> free)
        {
            TradeOffer best = null;
            (int need, double since) bestKey = default;
            foreach (var a in Adventurers)
            {
                double until = cooldownUntil.TryGetValue(a, out double u) ? u : double.MinValue;
                if (a.ClassPending || now < until || !(NextTradeOffer(a) is TradeOffer offer)) continue;
                string id = !offer.Selling && offer.Items.Count > 0 ? offer.Items[0].resourceId : null;
                int need = id == ShowcaseTuning.CanteenId ? 0 : id == NeedsTuning.WheatId ? 1 : 2;
                if (best != null && (need == bestKey.need ? until >= bestKey.since : need > bestKey.need)) continue;
                if (!free(a)) continue;
                best = offer;
                bestKey = (need, until);
            }
            return best;
        }

        // Total copper price for a sale offer when buying only chosenUnits per resource (or the full offer when chosenUnits is null).
        public int TradePrice(TradeOffer o, IReadOnlyDictionary<string, int> chosenUnits = null)
        {
            if (o == null) return 0;
            if (!o.Selling || chosenUnits == null) return o.Price;
            int total = 0;
            foreach (var (id, units) in o.Items)
            {
                int take = chosenUnits.TryGetValue(id, out int u) ? Math.Clamp(u, 0, units) : units;
                if (take <= 0) continue;
                var r = Story?.FindResource(id);
                if (r != null) total += BuyPrice(r) * take;
            }
            return total;
        }

        // Why the offer cannot be accepted now (on screen), or null.
        public string TradeBlocker(TradeOffer o, IReadOnlyDictionary<string, int> chosenUnits = null)
        {
            if (o == null) return "No hay trato";
            var a = o.Adventurer;
            if (!o.Selling)
            {
                if (a.Copper < o.Price) return "Ya no le alcanza el dinero";
                if (o.Armour != null)
                {
                    var deal = ArmourDeal(a);
                    if (!SameArmour(o, deal)) return "Ya no puede comprarlo";
                    return deal.Price == o.Price ? null : "Cambió el precio";
                }
                var (id, units) = o.Items[0];
                var now = id == ShowcaseTuning.CanteenId ? (CanteenDeal(a) ?? SpareCanteenDeal(a))
                    : id == NeedsTuning.WheatId ? WheatDeal(a)
                    : id == ShowcaseTuning.TorchId ? TorchDeal(a)
                    : BookDeal(a);
                if (now == null || now.Items[0].units < units) return "Ya no puede comprarlo";
                return (long)o.Price * now.Items[0].units == (long)now.Price * units ? null : "Cambió el precio";
            }
            int fullPrice = 0, price = 0, count = 0;
            foreach (var (id, units) in o.Items)
            {
                var r = Story.FindResource(id);
                int take = chosenUnits != null && chosenUnits.TryGetValue(id, out int u) ? Math.Clamp(u, 0, units) : units;
                int checkUnits = chosenUnits != null ? take : units;
                if (checkUnits > 0)
                {
                    if (PackCount(a, id) < checkUnits) return "Ya no lo tiene";
                    if (!GuildBuys(r)) return "El gremio ya no lo compra";
                }
                int unitPrice = r != null ? BuyPrice(r) : 0;
                fullPrice += unitPrice * units;
                price += unitPrice * take;
                count += take;
            }
            if (fullPrice != o.Price) return "Cambió el precio";
            if (chosenUnits != null && count <= 0) return "Elige al menos 1 unidad";
            if (StockUnits + count > StockCapacity) return "Almacén lleno";
            return Copper < price ? "No alcanza la caja" : null;
        }

        public bool AcceptTrade(TradeOffer o, IReadOnlyDictionary<string, int> chosenUnits = null)
        {
            if (TradeBlocker(o, chosenUnits) != null) return false;
            if (o.Armour != null) CompleteArmour(o);
            else if (!o.Selling) CompletePurchase(o);
            else
                foreach (var (id, units) in o.Items)
                {
                    int take = chosenUnits != null && chosenUnits.TryGetValue(id, out int u) ? Math.Clamp(u, 0, units) : units;
                    if (take <= 0) continue;
                    var r = Story.FindResource(id);
                    BuyFromPack(o.Adventurer, r, take, BuyPrice(r));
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

        // Experienced adventurers with a free off-hand buy a torch for dark caves once they have mission experience and comfortable savings.
        TradeOffer TorchDeal(Adventurer a)
        {
            if (a == null || a == PlayerAdventurer || a.ClassPending || a.HasTorch) return null;
            if (a.OffHand != null || a.MainHand?.Hands == Handedness.TwoHanded) return null;
            if (a.Experience <= 0 && a.Level <= 1 && a.Rank == Rank.F) return null;
            int price = ShowcasePrice(Story?.FindResource(ShowcaseTuning.TorchId));
            if (price <= 0 || !CanComfortablyPay(a, price)) return null;
            return Purchase(a, ShowcaseTuning.TorchId, 1, price, ShowcaseTuning.TorchCrownCost);
        }

        // Experienced adventurers buy spare canteens up to CanteenCarry once they have mission experience and comfortable savings.
        TradeOffer SpareCanteenDeal(Adventurer a)
        {
            if (a == null || a == PlayerAdventurer) return null;
            int total = a.Water + a.EmptyCanteens;
            if (total <= 0 || total >= ShowcaseTuning.CanteenCarry) return null;
            if (a.Experience <= 0 && a.Level <= 1 && a.Rank == Rank.F) return null;
            int price = ShowcasePrice(Story?.FindResource(ShowcaseTuning.CanteenId));
            if (price <= 0 || !CanComfortablyPay(a, price)) return null;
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
            if (a == null || a == PlayerAdventurer || a.HasMainJob || !(WantedBook(a) is string book)) return null;
            int price = ShowcaseBookSalePrice();
            if (a.Copper < (long)price * ShowcaseTuning.NpcBookComfort) return null;
            return Purchase(a, book, 1, price, ShowcaseTuning.BookCrownCost);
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
            else if (id == ShowcaseTuning.TorchId) a.HasTorch = true;
            else if (JobForBook(id) is MainJob job) a.SetMainJobLevel(job, 1);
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
