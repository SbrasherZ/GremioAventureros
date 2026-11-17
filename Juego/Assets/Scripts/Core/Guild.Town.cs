using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // What a mission brought back: the place and enemy it was about (from the narrative data) and the resources the party carries,
    // and once handed in (Guild.HandIn), what the guild bought from them and what they kept.
    public class Haul
    {
        public Place Place;
        public Enemy Enemy;
        public readonly List<(Resource resource, int units)> Items = new List<(Resource, int)>();
        public int Bought, Paid, Kept;          // units the guild bought, the copper it paid for them, units the party kept
        public bool NotBought, NoMoney, Full;   // why some were kept: the Boss does not buy them, the till ran short, the stock is full

        public int Units => Items.Sum(i => i.units);

        // "3 pieles de lobo y 1 trozo de mineral de hierro".
        public string Describe()
        {
            var parts = Items.Where(i => i.units > 0).Select(i => $"{i.units} {(i.units == 1 ? i.resource.Unit : i.resource.Units)}").ToList();
            return parts.Count <= 1 ? string.Join("", parts) : string.Join(", ", parts.Take(parts.Count - 1)) + " y " + parts[parts.Count - 1];
        }
    }

    public enum HomeStage { Plot, Foundation, Frame, Cottage, House, Manor }

    // An adventurer's plot and what stands on it. Building: the next stage is paid and is finished at the next dawn.
    public class Home
    {
        public Adventurer Owner;
        public int Plot;        // index of the plot in the territory (plots are numbered from the centre outwards)
        public HomeStage Stage;
        public bool Building;
        public int Seed;        // the look of the house (presentation)

        public bool Finished => Stage >= HomeStage.Cottage; // a roof: they sleep here instead of in their tent
    }

    // What the guild does with a resource it is offered: buys it to sell to the Crown (C at the counter), buys it for its display
    // cases, or does not buy it.
    public enum ResourceUse { Crown, Shop, NotBought }

    // Resources: the adventurers bring them back and sell them to the guild, which sells them to the Crown or in its own display
    // cases. And the town: plots the guild sells and the houses built on them.
    public partial class Guild
    {
        // ---- Named resources -------------------------------------------------------------------------------------------
        // shortcut: provisional balance. A job yields JobHaul units, a dungeon DungeonHaul per member, ±25 %; a failed mission
        // FailureHaul of that. Tuned with the 15-minute simulation so the till grows from its daily contracts (see the report).
        public const int JobHaul = 2, DungeonHaul = 3;
        public const double FailureHaul = 0.25;
        public const double PriceSwing = 0.15;  // the Crown's price of each resource moves up to ±15 % from day to day
        public const int StockCapacity = 150;   // units the guild can keep; there is no storage building yet
        // The guild buys at BuyShare percent of today's Crown price, set by the Boss within the bounds.
        public const int DefaultBuyShare = 50, MinBuyShare = 20, MaxBuyShare = 100, BuyShareStep = 10;
        public const double MerchantPrice = 0.3; // the travelling merchant pays the adventurers 30 % of today's price, at dawn

        public readonly Dictionary<string, int> Stock = new Dictionary<string, int>(); // resource id -> units
        public readonly Dictionary<string, ResourceUse> Uses = new Dictionary<string, ResourceUse>(); // missing: Crown
        public int Seed; // the market's: same seed and day, same prices
        public int BuyShare = DefaultBuyShare;
        // Since dawn: what the Crown paid for resources, what plots and building fees brought, what the display cases sold, and
        // what the guild paid adventurers for their resources.
        public int ResourceIncomeToday, TownIncomeToday, ShopIncomeToday, PaidForResourcesToday;

        public int StockUnits => Stock.Values.Sum();
        public ResourceUse UseOf(string id) => Uses.TryGetValue(id, out var u) ? u : ResourceUse.Crown;
        public int BuyPrice(Resource r) => Math.Max(1, PriceToday(r) * BuyShare / 100);
        public void SetBuyShare(int percent) => BuyShare = Math.Clamp(percent, MinBuyShare, MaxBuyShare);

        // Putting a resource in the cases fills them at once from the stock (and every dawn after).
        public void SetUse(string id, ResourceUse use)
        {
            if (use == ResourceUse.Crown) Uses.Remove(id);
            else Uses[id] = use;
            RestockShop();
        }

        // Deterministic from the guild's seed, the day and the resource.
        public int PriceOn(Resource r, int day)
        {
            double wave = SaveFormat.StableHash($"{Seed}/{day}/{r.Id}") % 2001 / 1000.0 - 1;
            return Math.Max(1, (int)Math.Round(r.Price * (1 + PriceSwing * wave)));
        }

        public int PriceToday(Resource r) => PriceOn(r, Day);

        // What the Crown would pay today for everything in stock (resources the data no longer knows are worth nothing),
        // plus the loose value older saves had. SaleValue: only what C sells (all but what is kept for the display cases).
        public int StockValue => ValueOf(_ => true);
        public int SaleValue => ValueOf(id => UseOf(id) != ResourceUse.Shop);

        int ValueOf(Func<string, bool> which)
        {
            int value = ResourceValue;
            foreach (var pair in Stock)
                if (which(pair.Key) && Story.FindResource(pair.Key) is Resource r) value += pair.Value * PriceToday(r);
            return value;
        }

        // What a mission brings back: from its place and enemy (the place's resource gets half when both have one). A party
        // brings more; a failed mission a little. The party carries it until it is handed in (HandIn).
        public Haul Gather(Mission m, int partySize, MissionResult result, Random rng)
        {
            var h = new Haul();
            var places = Story.PlacesFor(m);
            var enemies = Story.EnemiesFor(m);
            if (places.Count > 0) h.Place = places[rng.Next(places.Count)];
            if (enemies.Count > 0) h.Enemy = enemies[rng.Next(enemies.Count)];
            double expected = (m.IsDungeon ? DungeonHaul * partySize : JobHaul) * (0.75 + 0.5 * rng.NextDouble())
                * (result == MissionResult.Success ? 1 : FailureHaul);
            int units = (int)expected + (rng.NextDouble() < expected - (int)expected ? 1 : 0);
            var fromPlace = Story.FindResource(h.Place?.Drop);
            var fromEnemy = Story.FindResource(h.Enemy?.Drop);
            int placeUnits = fromPlace == null ? 0 : fromEnemy == null ? units : units / 2;
            if (fromPlace != null && placeUnits > 0) h.Items.Add((fromPlace, placeUnits));
            if (fromEnemy != null && units - placeUnits > 0) h.Items.Add((fromEnemy, units - placeUnits));
            return h;
        }

        // The resources belong to whoever brought them: the units are dealt round the party into their packs, and each one sells
        // what the guild will buy (SellPack). The haul records what was bought, paid and kept.
        public void HandIn(Haul h, IReadOnlyList<Adventurer> party)
        {
            int next = 0;
            foreach (var (r, n) in h.Items)
                for (int i = 0; i < n; i++, next++) Add(party[next % party.Count].Pack, r.Id, 1);
            foreach (var a in party) SellPack(a, h);
        }

        // The guild buys from one adventurer's pack at BuyPrice: money from the till to them, units into the stock. What the Boss
        // does not buy, what does not fit and what the till cannot pay stay in their pack (the merchant takes it at dawn).
        public int SellPack(Adventurer a, Haul h = null)
        {
            h ??= new Haul();
            int paid = 0;
            foreach (var id in a.Pack.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList())
            {
                int n = a.Pack[id], buy = 0;
                var r = Story.FindResource(id);
                if (r == null || UseOf(id) == ResourceUse.NotBought) h.NotBought |= r != null;
                else
                {
                    int price = BuyPrice(r), fit = Math.Max(0, StockCapacity - StockUnits);
                    buy = Math.Min(Math.Min(n, fit), Copper / price);
                    h.Full |= fit < n;
                    h.NoMoney |= buy < Math.Min(n, fit);
                    if (buy > 0)
                    {
                        Copper -= buy * price;
                        a.Copper += buy * price;
                        paid += buy * price;
                        Add(Stock, id, buy);
                        if (buy == n) a.Pack.Remove(id); else a.Pack[id] = n - buy;
                    }
                }
                h.Bought += buy;
                h.Kept += n - buy;
            }
            h.Paid += paid;
            PaidForResourcesToday += paid;
            return paid;
        }

        static void Add(Dictionary<string, int> units, string id, int n) => units[id] = (units.TryGetValue(id, out int had) ? had : 0) + n;

        // At dawn the travelling merchant buys whatever the adventurers still carry, cheaply (MerchantPrice): nothing piles up in
        // their packs. Resources the data no longer knows are worth nothing to him, and go too. The money comes from outside.
        void MerchantBuysPacks(Dawn dawn)
        {
            foreach (var a in Adventurers)
            {
                foreach (var pair in a.Pack)
                {
                    int pay = Story.FindResource(pair.Key) is Resource r ? (int)(pair.Value * PriceToday(r) * MerchantPrice) : 0;
                    a.Copper += pay;
                    dawn.MerchantPaid += pay;
                    dawn.MerchantUnits += pair.Value;
                }
                a.Pack.Clear();
            }
        }

        // The Crown buys the stock at today's prices, except what is kept for the display cases; with debt it withholds 25 % of the sale until it is paid off.
        public int SellResources()
        {
            int amount = SaleValue;
            foreach (var id in Stock.Keys.ToList())
                if (Story.FindResource(id) != null && UseOf(id) != ResourceUse.Shop) Stock.Remove(id);
            ResourceValue = 0;
            int collected = CollectFromCrown(amount, amount);
            ResourceIncomeToday += collected;
            return collected;
        }

        // ---- The guild's display cases --------------------------------------------------------------------------------------
        // Each Display Case holds CaseCapacity units of the resources the Boss marks for the shop, refilled from the stock at dawn
        // (and at once when he marks one or builds a case). Adventurers buy from them at ShopMarkup percent over today's Crown
        // price, set by the Boss.
        // shortcut: placeholder demand until crafting trades exist. Real demand will come from the crafters who need the materials;
        // until then the guild's own NPCs buy a unit as "supplies" after a mission, at most SuppliesPerDay a day each, and only
        // while the markup is no more than what they accept (AcceptedMarkup: from their name and their thrift).
        public const int CaseCapacity = 20, SuppliesPerDay = 3;
        public const int DefaultShopMarkup = 25, MaxShopMarkup = 100, ShopMarkupStep = 5;
        public const int AcceptedMarkupMin = 15, AcceptedMarkupSpread = 45; // what an adventurer accepts: 15-60 %, divided by their thrift

        public readonly Dictionary<string, int> Shop = new Dictionary<string, int>(); // resource id -> units on display
        public int ShopMarkup = DefaultShopMarkup;

        public int ShopCapacity => CaseCapacity * BuiltCount(Building.DisplayCase);
        public int ShopUnits => Shop.Values.Sum();
        public int ShopPrice(Resource r) => PriceToday(r) * (100 + ShopMarkup) / 100;
        public void SetShopMarkup(int percent) => ShopMarkup = Math.Clamp(percent, 0, MaxShopMarkup);
        public int AcceptedMarkup(Adventurer a) => (int)((AcceptedMarkupMin + SaveFormat.StableHash(a.ViewerId ?? a.Name) % (AcceptedMarkupSpread + 1)) / Thrift(a));

        public void RestockShop()
        {
            foreach (var id in Stock.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList())
            {
                int move = Math.Min(Stock[id], ShopCapacity - ShopUnits);
                if (UseOf(id) != ResourceUse.Shop || move <= 0) continue;
                Add(Shop, id, move);
                if (move == Stock[id]) Stock.Remove(id); else Stock[id] -= move;
            }
        }

        // One unit of what the cases hold most of, if they accept the markup and can pay; money from them to the till, and the unit
        // is used up. Null when they buy nothing.
        public Resource BuySupplies(Adventurer a)
        {
            if (a.SuppliesToday >= SuppliesPerDay || ShopMarkup > AcceptedMarkup(a)) return null;
            foreach (var pair in Shop.OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal).ToList())
            {
                if (!(Story.FindResource(pair.Key) is Resource r) || a.Copper < ShopPrice(r)) continue;
                int price = ShopPrice(r);
                a.Copper -= price;
                Copper += price;
                ShopIncomeToday += price;
                a.SuppliesToday++;
                if (pair.Value == 1) Shop.Remove(pair.Key); else Shop[pair.Key] = pair.Value - 1;
                return r;
            }
            return null;
        }

        // ---- Plots and houses ------------------------------------------------------------------------------------------
        // shortcut: placeholder prices. The Boss sets the plot price within the bounds; each stage is paid when it starts and
        // is finished at the next dawn. The guild keeps ConstructionFee of each stage as its works fee; the rest pays
        // builders and materials and leaves the economy (the sink for rich adventurers).
        public const int DefaultPlotPrice = 1000, MinPlotPrice = 200, MaxPlotPrice = 5000, PlotPriceStep = 100;
        static readonly int[] StageCosts = { 0, 400, 600, 1000, 4000, 12000 }; // HomeStage order: to build each one
        public const double ConstructionFee = 0.2;
        // On the rest between missions: a tent (and a house still without a roof) is the baseline; cottage, house and manor
        // shorten it. Applied with the traits' RestFactor.
        static readonly double[] RestByStage = { 1, 1, 1, 0.85, 0.75, 0.65 };
        public const double BuyComfort = 1.5; // the guild's NPCs buy when they hold this many times the price (times their thrift)

        public int PlotPrice = DefaultPlotPrice;
        public readonly List<Home> Homes = new List<Home>();

        public static int CostOf(HomeStage stage) => StageCosts[(int)stage];

        public void SetPlotPrice(int copper) => PlotPrice = Math.Clamp(copper, MinPlotPrice, MaxPlotPrice);

        public Home HomeOf(Adventurer a) => Homes.Find(h => h.Owner == a);
        public bool PlotTaken(int plot) => Homes.Exists(h => h.Plot == plot);

        // One home plot per adventurer. Money goes from the adventurer to the till.
        public bool BuyPlot(Adventurer a, int plot, int seed)
        {
            if (plot < 0 || HomeOf(a) != null || PlotTaken(plot) || a.Copper < PlotPrice) return false;
            a.Copper -= PlotPrice;
            Copper += PlotPrice;
            TownIncomeToday += PlotPrice;
            Homes.Add(new Home { Owner = a, Plot = plot, Seed = seed });
            return true;
        }

        // The stage the owner would pay for next; null when there is none (a manor, or work already under way).
        public HomeStage? NextStage(Home h) => h == null || h.Building || h.Stage == HomeStage.Manor ? (HomeStage?)null : h.Stage + 1;

        public bool StartBuilding(Adventurer a)
        {
            var h = HomeOf(a);
            if (!(NextStage(h) is HomeStage next) || a.Copper < CostOf(next)) return false;
            int cost = CostOf(next), fee = (int)(cost * ConstructionFee);
            a.Copper -= cost;
            Copper += fee;
            TownIncomeToday += fee;
            h.Building = true;
            return true;
        }

        void FinishBuilding(Dawn dawn)
        {
            foreach (var h in Homes)
            {
                if (!h.Building) continue;
                h.Stage++;
                h.Building = false;
                dawn.Built.Add(h);
            }
        }

        // Someone left the guild: the plot goes back to the guild with nothing on it.
        public void ReleaseHome(Adventurer a) => Homes.RemoveAll(h => h.Owner == a);

        public double HomeRestFactor(Adventurer a) => RestByStage[(int)(HomeOf(a)?.Stage ?? HomeStage.Plot)];

        // Traits move how much they want saved before spending on property (the greedy one waits for more).
        public double Thrift(Adventurer a)
        {
            double f = 1;
            foreach (var t in TraitsOf(a)) f *= 1 + t.Thrift;
            return Math.Clamp(f, 0.5, 3);
        }

        // Whether one of the guild's NPCs would spend this much now.
        public bool CanComfortablyPay(Adventurer a, int price) => a.Copper >= price * BuyComfort * Thrift(a);
    }
}
