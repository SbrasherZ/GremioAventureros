using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // What a mission handed to the guild: the place and enemy it was about (from the narrative data) and the resources they left.
    public class Haul
    {
        public Place Place;
        public Enemy Enemy;
        public readonly List<(Resource resource, int units)> Items = new List<(Resource, int)>();
        public int Overflow;     // units that did not fit in the stock and were sold to the Crown at once, at a discount
        public int OverflowPaid; // what the Crown paid for them (after any debt withholding)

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

    // The resources the guild sells to the Crown, and the town: plots the guild sells and the houses built on them.
    public partial class Guild
    {
        // ---- Named resources -------------------------------------------------------------------------------------------
        // shortcut: provisional balance. A job yields JobHaul units, a dungeon DungeonHaul per member, ±25 %; a failed mission
        // FailureHaul of that. Tuned with the 15-minute simulation so the till grows from its daily contracts (see the report).
        public const int JobHaul = 2, DungeonHaul = 3;
        public const double FailureHaul = 0.25;
        public const double PriceSwing = 0.15;  // the Crown's price of each resource moves up to ±15 % from day to day
        public const int StockCapacity = 150;   // units the guild can keep; there is no storage building yet
        public const double OverflowPrice = 0.5; // what did not fit is sold at once at half today's price

        public readonly Dictionary<string, int> Stock = new Dictionary<string, int>(); // resource id -> units
        public int Seed; // the market's: same seed and day, same prices
        public int ResourceIncomeToday, TownIncomeToday; // what the Crown paid for resources and what plots and building fees brought, since dawn

        public int StockUnits => Stock.Values.Sum();

        // Deterministic from the guild's seed, the day and the resource.
        public int PriceOn(Resource r, int day)
        {
            double wave = SaveFormat.StableHash($"{Seed}/{day}/{r.Id}") % 2001 / 1000.0 - 1;
            return Math.Max(1, (int)Math.Round(r.Price * (1 + PriceSwing * wave)));
        }

        public int PriceToday(Resource r) => PriceOn(r, Day);

        // What the Crown would pay today for everything in stock (resources the data no longer knows are worth nothing),
        // plus the loose value older saves had.
        public int StockValue
        {
            get
            {
                int value = ResourceValue;
                foreach (var pair in Stock)
                    if (Story.FindResource(pair.Key) is Resource r) value += pair.Value * PriceToday(r);
                return value;
            }
        }

        // What a mission hands in: from its place and enemy (the place's resource gets half when both have one). A party
        // brings more; a failed mission a little. Units that do not fit are sold at once at OverflowPrice.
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

            int overflowValue = 0;
            foreach (var (r, n) in h.Items)
            {
                int kept = Math.Min(n, Math.Max(0, StockCapacity - StockUnits));
                if (kept > 0) Stock[r.Id] = (Stock.TryGetValue(r.Id, out int had) ? had : 0) + kept;
                h.Overflow += n - kept;
                overflowValue += (int)Math.Round((n - kept) * PriceToday(r) * OverflowPrice);
            }
            if (overflowValue > 0)
            {
                h.OverflowPaid = CollectFromCrown(overflowValue, overflowValue);
                ResourceIncomeToday += h.OverflowPaid;
            }
            return h;
        }

        // The Crown buys the whole stock at today's prices; with debt it withholds 25 % of the sale until it is paid off.
        public int SellResources()
        {
            int amount = StockValue;
            foreach (var id in Stock.Keys.ToList())
                if (Story.FindResource(id) != null) Stock.Remove(id);
            ResourceValue = 0;
            int collected = CollectFromCrown(amount, amount);
            ResourceIncomeToday += collected;
            return collected;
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
