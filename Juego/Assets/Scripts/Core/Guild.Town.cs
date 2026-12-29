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
        public int ToEat;                       // and the fruits and vegetables they keep in their packs to eat
        public bool NotBought, NoMoney, Full;   // why some were kept: the Boss does not buy them, the till ran short, the stock is full
        public bool AwaitsBoss;                 // or they wait for the Boss to accept them at the counter
        public int SoldAway;                    // units that did not fit in the pack and went to the fair or the merchant

        public int Units => Items.Sum(i => i.units);

        public void Add(Resource r, int units)
        {
            if (r == null || units <= 0) return;
            int i = Items.FindIndex(x => x.resource.Id == r.Id);
            if (i < 0) Items.Add((r, units));
            else Items[i] = (r, Items[i].units + units);
        }

        // "3 pieles de lobo y 1 trozo de mineral de hierro".
        public string Describe()
        {
            var parts = Items.Where(i => i.units > 0).Select(i => $"{i.units} {(i.units == 1 ? i.resource.Unit : i.resource.Units)}").ToList();
            return parts.Count <= 1 ? string.Join("", parts) : string.Join(", ", parts.Take(parts.Count - 1)) + " y " + parts[parts.Count - 1];
        }
    }

    public enum HomeStage { Plot, Foundation, Frame, Cottage, House, Manor }

    public enum GuildSiteKind { Park, Fair, TrainingGround, Temple }

    public class GuildSiteState
    {
        public int SiteId;
        public GuildSiteKind Kind;
        public bool Building;
        public double BuildStartDay;
        public int Level = 1;
        public bool Upgrading;
        public double UpgradeStartDay;

        public bool Finished => !Building;
    }

    // An adventurer's plot and what stands on it. Building: the next stage or upgrade is paid and finishes after Guild.StageBuildDays (an upgrade: UpgradeBuildDays).
    public class Home
    {
        public Adventurer Owner;
        public int Plot;        // index of the plot in the territory (plots are numbered from the centre outwards)
        public HomeStage Stage;
        public bool Building;
        public double BuildStartDay; // Guild.GameDays when the current build or upgrade started
        public int Seed;        // the look of the house (presentation)
        public int DoorTurn;    // side its door faces: quarter turns clockwise from the plot's front (TownPlan.DoorDegrees)
        public bool ForSale;
        public bool IsShop;
        public bool GuildBuilt;
        public Trade Trade;
        public int Owed;
        public readonly Dictionary<string, int> Chest = new Dictionary<string, int>();
        public readonly Dictionary<string, int> ShopStock = new Dictionary<string, int>(); // private shop deposit
        public readonly Dictionary<string, int> ShopForSale = new Dictionary<string, int>(); // public sale list
        public readonly List<Weapon> Weapons = new List<Weapon>(); // spares in a house, private deposit in a shop
        public readonly List<GearItem> Armour = new List<GearItem>(); // a smith's, tanner's or tailor's pieces for sale
        public readonly List<Weapon> Scrap = new List<Weapon>();   // weapons bought by a smith for melting at dawn

        public bool Finished => Stage >= HomeStage.Cottage; // a roof: they sleep here instead of in their tent
    }

    // What the guild does with a resource it is offered: buys it to sell to the Crown (C at the counter), lists it for sale
    // at the guild counter (derived from Listings, never stored in Uses), or does not buy it.
    public enum ResourceUse { Crown, Shop, NotBought }

    // Resources: the adventurers bring them back and sell them to the guild, which sells them to the Crown or lists them at
    // the Shop Counter. And the town: plots the guild sells and the houses built on them.
    public partial class Guild
    {
        // ---- Named resources -------------------------------------------------------------------------------------------
        // shortcut: provisional balance. A job yields JobHaul per member, a dungeon DungeonHaul per member, ±25 %; a failed mission
        // FailureHaul of that. Tuned with the 15-minute simulation so the till grows from its daily contracts (see the report).
        public const int JobHaul = 2, DungeonHaul = 3, GatherHaulMin = 4, GatherHaulMax = 8;
        public const double FailureHaul = 0.25;
        public const string WoodId = "madera_roble", StoneId = "piedra";
        public const int FoundationWood = 10, FoundationStone = 10, FrameWood = 20, FrameStone = 0, CottageWood = 10, CottageStone = 10;
        public const int HouseWood = FoundationWood, HouseStone = FoundationStone;
        public const double PriceSwing = 0.15;  // the Crown's price of each resource moves up to ±15 % from day to day
        public const int PackCapacity = 10;     // resource units carried on the body
        public const int HomeChestCapacity = 30;
        // The guild buys at BuyShare percent of today's Crown price, set by the Boss within the bounds.
        public const int DefaultBuyShare = 50, MinBuyShare = 20, MaxBuyShare = 100, BuyShareStep = 10;
        public const double MerchantPrice = 0.3; // the travelling merchant pays the adventurers 30 % of today's price, at dawn

        public readonly Dictionary<string, int> Stock = new Dictionary<string, int>(); // resource id -> units
        public readonly Dictionary<string, ResourceUse> Uses = new Dictionary<string, ResourceUse>(); // missing: Crown
        public int Seed; // the market's: same seed and day, same prices
        public int BuyShare = DefaultBuyShare;
        // Since dawn: what the Crown paid for resources, what plots and building fees brought, what the Shop Counter sold,
        // what the guild paid adventurers for their resources, and what overflowing packs sold directly to the merchant.
        public int ResourceIncomeToday, TownIncomeToday, ShopIncomeToday, PaidForResourcesToday;
        public int ResourcesToMerchantToday, ResourceMerchantPaidToday;
        public int FairSoldToday, FairPaidToday, FairRentToday;

        public int StockUnits => Stock.Values.Sum();
        public ResourceUse UseOf(string id)
        {
            if (!string.IsNullOrEmpty(id) && Listings.ContainsKey(id)) return ResourceUse.Shop;
            return Uses.TryGetValue(id, out var u) && u == ResourceUse.NotBought ? ResourceUse.NotBought : ResourceUse.Crown;
        }
        // Ammunition is never bought back for more than the Crown sells it at: no buying low from one to sell to the other.
        public int BuyPrice(Resource r) => Math.Max(1, Math.Min(PriceToday(r) * BuyShare / 100, Ammo.IsAmmo(r.Id) ? ShowcaseCrownCost(r) : int.MaxValue));
        public void SetBuyShare(int percent) => BuyShare = Math.Clamp(percent, MinBuyShare, MaxBuyShare);

        public void SetUse(string id, ResourceUse use)
        {
            if (use == ResourceUse.Shop) return;
            if (use == ResourceUse.Crown) Uses.Remove(id);
            else Uses[id] = use;
        }

        public const double WeeklyInflation = 0.005;

        // shortcut: index only follows time; later it also follows the money in circulation and events.
        public double PriceIndexOn(int day) => Math.Pow(1 + WeeklyInflation, Math.Max(0, day) / CalendarRules.DaysPerWeek);
        public double PriceIndex => PriceIndexOn(Day);

        // Deterministic from the guild's seed, the day and the resource, scaled by active price events
        // (Crown orders now; wars, harvests and taxes will plug in later).
        public int PriceOn(Resource r, int day, bool withCrownOrder = true)
        {
            double wave = SaveFormat.StableHash($"{Seed}/{day}/{r.Id}") % 2001 / 1000.0 - 1;
            return Math.Max(1, (int)Math.Round(r.Price * (1 + PriceSwing * wave) * PriceIndexOn(day) * EventMultiplierOn(r.Id, day, withCrownOrder), MidpointRounding.AwayFromZero));
        }

        public int PriceToday(Resource r) => PriceOn(r, Day);

        // What the Crown would pay today for everything in stock (resources the data no longer knows are worth nothing),
        // plus the loose value older saves had. SaleValue: only what C sells (neither what the counter lists nor what the Boss said not to sell).
        public int StockValue => ValueOf(_ => true);
        public int SaleValue => ValueOf(id => UseOf(id) == ResourceUse.Crown);
        public int SaleUnits => Stock.Sum(pair => Story.FindResource(pair.Key) is Resource r && !IsGoods(r) && UseOf(pair.Key) == ResourceUse.Crown ? pair.Value : 0);

        int ValueOf(Func<string, bool> which)
        {
            int value = ResourceValue;
            var order = ActiveCrownOrder;
            foreach (var pair in Stock)
                if (which(pair.Key) && Story.FindResource(pair.Key) is Resource r && !IsGoods(r))
                {
                    // The Crown pays its order's price only for what it still lacks; the rest goes at the day's price.
                    int ordered = order?.ResourceId == pair.Key ? Math.Clamp(order.Wanted - order.Delivered, 0, pair.Value) : 0;
                    value += ordered * PriceToday(r) + (pair.Value - ordered) * PriceOn(r, Day, withCrownOrder: false);
                }
            return Kingdoms.ApplySalePrice(Kingdom, value);
        }

        // Job drops are one or two units, so per-drop rounding would cancel the kingdom's wood penalty: the lost fraction
        // adds up and takes a whole unit once it reaches one. shortcut: not saved, at most one unit forgiven per load.
        double woodShortfall;

        int ReduceWoodDrop(int units)
        {
            woodShortfall += units * (1.0 - Kingdoms.Of(Kingdom).WoodYieldMultiplier);
            int lost = Math.Min(units, (int)(woodShortfall + 1e-9));
            woodShortfall -= lost;
            return units - lost;
        }

        // What a mission brings back: from its place and enemy (the place's resource gets half when both have one). A party
        // brings more; a failed mission a little. The party carries it until it is handed in (HandIn).
        public Haul Gather(Mission m, int partySize, MissionResult result, Random rng)
        {
            var h = new Haul();
            if (m.Gathers != null)
            {
                if (Story.FindResource(m.Gathers) is Resource r)
                {
                    int units = 0;
                    for (int i = 0; i < partySize; i++)
                        units += rng.Next(GatherHaulMin, GatherHaulMax + 1);
                    if (result != MissionResult.Success) units /= 2;
                    if (r.Id == WoodId) units = Kingdoms.ApplyWoodUnits(Kingdom, units);
                    if (units > 0) h.Items.Add((r, units));
                }
                return h;
            }
            var enemies = Story.EnemiesFor(m);
            h.Place = PlaceOf(m);
            if (enemies.Count > 0) h.Enemy = enemies[rng.Next(enemies.Count)];
            double expected = (m.IsDungeon ? DungeonHaul : JobHaul) * partySize * (0.75 + 0.5 * rng.NextDouble())
                * (result == MissionResult.Success ? 1 : FailureHaul);
            int unitsTotal = (int)expected + (rng.NextDouble() < expected - (int)expected ? 1 : 0);
            var fromPlace = Story.FindResource(h.Place?.Drop);
            var fromEnemy = Story.FindResource(h.Enemy?.Drop);
            if (fromPlace != null && (fromPlace.Crafted || !string.IsNullOrEmpty(fromPlace.Goods))) fromPlace = null;
            if (fromEnemy != null && (fromEnemy.Crafted || !string.IsNullOrEmpty(fromEnemy.Goods))) fromEnemy = null;
            int placeUnits = fromPlace == null ? 0 : fromEnemy == null ? unitsTotal : unitsTotal / 2;
            int enemyUnits = unitsTotal - placeUnits;
            if (fromPlace != null && fromPlace.Id == WoodId) placeUnits = ReduceWoodDrop(placeUnits);
            if (fromEnemy != null && fromEnemy.Id == WoodId) enemyUnits = ReduceWoodDrop(enemyUnits);
            if (fromPlace != null && placeUnits > 0) h.Items.Add((fromPlace, placeUnits));
            if (fromEnemy != null && enemyUnits > 0) h.Items.Add((fromEnemy, enemyUnits));
            if (!m.IsDungeon && !m.IsAscension && result != MissionResult.Defeat) BringFood(h, partySize, rng);
            return h;
        }

        // On top of the rest: from a farm, wheat; from any other place, a few fruits or vegetables of one kind.
        void BringFood(Haul h, int partySize, Random rng)
        {
            for (int i = 0; i < partySize; i++)
            {
                if (h.Place != null && h.Place.Farm && rng.Next(100) < NeedsTuning.FarmWheatPercent)
                    h.Add(Story.FindResource(NeedsTuning.WheatId), rng.Next(NeedsTuning.FarmWheatMin, NeedsTuning.FarmWheatMax + 1));
                else if (rng.Next(100) < NeedsTuning.ForagePercent)
                    h.Add(Story.FindResource(ForagedFoods[rng.Next(ForagedFoods.Count)]), rng.Next(NeedsTuning.ForageMin, NeedsTuning.ForageMax + 1));
            }
        }

        // The resources belong to whoever brought them: the units are dealt round the party into their packs, and each one sells
        // what the guild will buy (SellPack). The haul records what was bought, paid and kept.
        public void HandIn(Haul h, IReadOnlyList<Adventurer> party)
        {
            int next = 0;
            foreach (var (r, n) in h.Items)
            {
                var job = GatheringRules.JobForResource(r.Id);
                for (int i = 0; i < n; i++, next++)
                {
                    var adv = party[next % party.Count];
                    Add(adv.Pack, r.Id, 1);
                    if (job is GatherJob j) adv.GainJobExperience(j, GatherTuning.XpPerHauledUnit);
                }
            }
            foreach (var a in party) SellPack(a, h);
        }

        // The guild buys from one adventurer's pack at BuyPrice: money from the till to them, units into the stock. What the
        // owner still needs to start building moves to their home chest; a shop owner's unsold leftover goes to the deposit,
        // and anything over PackCapacity goes to the deposit, then the chest, then directly to the travelling merchant.
        // With CounterApprovalNeeded the guild buys nothing here: what it would buy stays in the pack until the Boss accepts it.
        public int SellPack(Adventurer a, Haul h = null)
        {
            h ??= new Haul();
            if (a == null) return 0;
            if (a != PlayerAdventurer && a.MainJobLevel(MainJob.Cook) > 0
                && a.Pack.TryGetValue(NeedsTuning.WheatId, out int wheatUnits) && wheatUnits > 0)
            {
                a.Wheat += wheatUnits;
                a.Pack.Remove(NeedsTuning.WheatId);
            }
            int paid = 0;
            var (woodNeed, stoneNeed) = MaterialsToKeep(a);
            var home = HomeOf(a);
            var shop = ShopOf(a);
            bool stockedShop = false;
            var kept = new Dictionary<string, int>();
            foreach (var id in a.Pack.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList())
            {
                int n = SpareUnits(a, id, woodNeed, stoneNeed, home), buy = 0;
                var r = Story.FindResource(id);
                if (n > 0)
                {
                    bool waits = false;
                    if (!GuildBuys(r)) h.NotBought |= r != null;
                    else if (CounterApprovalNeeded && a != PlayerAdventurer) waits = h.AwaitsBoss = true;
                    else
                    {
                        int price = a == PlayerAdventurer ? Kingdoms.ApplySalePrice(Kingdom, BuyPrice(r)) : BuyPrice(r);
                        int fit = Math.Max(0, StockCapacity - StockUnits);
                        buy = price > 0 ? Math.Min(Math.Min(n, fit), Math.Max(0, Copper) / price) : 0;
                        h.Full |= fit < n;
                        h.NoMoney |= buy < Math.Min(n, fit);
                        if (buy > 0)
                        {
                            BuyFromPack(a, r, buy, price);
                            paid += buy * price;
                        }
                    }
                    h.Bought += buy;
                    h.Kept += n - buy;
                    if (n > buy) kept[id] = n - buy;
                    int leftover = n - buy;
                    if (!waits && leftover > 0 && r != null && shop != null)
                    {
                        int move = Math.Min(leftover, Math.Max(0, ShopStockCap - shop.ShopStock.Values.Sum()));
                        if (move > 0)
                        {
                            Add(shop.ShopStock, id, move);
                            Take(a.Pack, id, move);
                            stockedShop = true;
                        }
                    }
                }
            }
            if (home != null && (woodNeed > 0 || stoneNeed > 0))
            {
                MoveNeededToChest(a, home, WoodId, woodNeed);
                MoveNeededToChest(a, home, StoneId, stoneNeed);
            }
            // The potions an alchemist brews and nobody buys by hand take no room from its food: they stop at a few of each (CarriesEnough).
            int excess = a.Pack.Values.Sum() - PackCount(a, ManaPotionId) - PackCount(a, VigorPotionId) - PackCapacityOf(a);
            if (excess > 0 && shop != null)
            {
                foreach (var id in FoodLast(a))
                {
                    if (excess <= 0) break;
                    if (Story.FindResource(id) == null) continue;
                    int room = Math.Max(0, ShopStockCap - shop.ShopStock.Values.Sum());
                    int move = Math.Min(Math.Min(excess, a.Pack[id]), room);
                    if (move <= 0) continue;
                    Add(shop.ShopStock, id, move);
                    Take(a.Pack, id, move);
                    excess -= move;
                    stockedShop = true;
                }
            }
            if (excess > 0 && home != null)
            {
                foreach (var id in FoodLast(a))
                {
                    if (excess <= 0) break;
                    int room = Math.Max(0, HomeChestCapacity - home.Chest.Values.Sum());
                    int move = Math.Min(Math.Min(excess, a.Pack[id]), room);
                    if (move <= 0) continue;
                    Add(home.Chest, id, move);
                    Take(a.Pack, id, move);
                    excess -= move;
                }
            }
            var carried = new Dictionary<string, int>(a.Pack);
            if (excess > 0 && shop == null)
                TrySellExcessAtFair(a, ref excess);
            if (excess > 0)
            {
                foreach (var id in FoodLast(a))
                {
                    if (excess <= 0) break;
                    var r = Story.FindResource(id);
                    if (r != null && (r.Crafted || !string.IsNullOrEmpty(r.Goods))) continue;
                    int sell = Math.Min(excess, a.Pack[id]);
                    if (sell <= 0) continue;
                    int merchantPay = r != null ? (int)(sell * PriceToday(r) * MerchantPrice) : 0;
                    if (a == PlayerAdventurer) merchantPay = Kingdoms.ApplySalePrice(Kingdom, merchantPay);
                    a.Copper += merchantPay;
                    ResourcesToMerchantToday += sell;
                    ResourceMerchantPaidToday += merchantPay;
                    Take(a.Pack, id, sell);
                    excess -= sell;
                }
            }
            foreach (var pair in kept) // what was just sold elsewhere is not kept
            {
                int had = carried.TryGetValue(pair.Key, out int c) ? c : 0;
                int sold = Math.Min(pair.Value, had - PackCount(a, pair.Key));
                h.Kept -= sold;
                h.SoldAway += sold;
            }
            h.ToEat += ForagedFoods.Sum(id => ForagedToKeep(a, id));
            if (stockedShop) RefillSaleList(shop);
            h.Paid += paid;
            return paid;
        }

        bool GuildBuys(Resource r) =>
            r != null && !r.Crafted && string.IsNullOrEmpty(r.Goods) && UseOf(r.Id) != ResourceUse.NotBought;

        // Pack units their owner does not need to start building (what the home chest already holds counts) nor keeps to eat.
        int SpareUnits(Adventurer a, string id, int woodNeed, int stoneNeed, Home home)
        {
            int keepGoal = id == WoodId ? woodNeed : id == StoneId ? stoneNeed : 0;
            int inChest = home != null && home.Chest.TryGetValue(id, out int c) ? c : 0;
            return Math.Max(0, a.Pack[id] - Math.Max(0, keepGoal - inChest) - ForagedToKeep(a, id));
        }

        // The till pays for units out of an adventurer's pack, which go into the stock; it remembers whether the price was fair.
        void BuyFromPack(Adventurer a, Resource r, int units, int price)
        {
            Copper -= units * price;
            a.Copper += units * price;
            PaidForResourcesToday += units * price;
            Add(Stock, r.Id, units);
            Take(a.Pack, r.Id, units);
            bool good = price >= r.Price;
            a.Memories.Add(good ? MemoryKind.GoodSale : MemoryKind.BadSale, Memory.BossId, null, Day,
                good ? Feeling.Joy : Feeling.Shame, good ? MemoryWeights.GoodSale : MemoryWeights.BadSale);
            if (good) Feel(a, MoodCause.GoodSale);
        }

        // What does not fit goes out in this order: the food its owner keeps to eat is the last to leave.
        List<string> FoodLast(Adventurer a) =>
            a.Pack.Keys.OrderBy(id => ForagedToKeep(a, id) > 0).ThenBy(id => id, StringComparer.Ordinal).ToList();

        bool TrySellExcessAtFair(Adventurer a, ref int excess)
        {
            if (a == null || excess <= 0) return false;
            bool alreadyRents = RentsStallToday(a);
            int stalls = FairStallCount();
            if (!alreadyRents && fairRentersToday.Count >= stalls) return false;

            int remaining = excess;
            int fairPay = 0, merchantPay = 0;
            var plan = new List<(string id, int sell, int pay)>();
            foreach (var id in FoodLast(a))
            {
                if (remaining <= 0) break;
                var r = Story.FindResource(id);
                if (r != null && r.Crafted) continue;
                int sell = Math.Min(remaining, a.Pack[id]);
                if (sell <= 0) continue;
                int price = r != null ? PriceToday(r) : 0;
                int itemFairPay = r != null ? (int)(sell * price * FairPrice) : 0;
                int itemMerchantPay = r != null ? (int)(sell * price * MerchantPrice) : 0;
                fairPay += itemFairPay;
                merchantPay += itemMerchantPay;
                plan.Add((id, sell, itemFairPay));
                remaining -= sell;
            }

            int rent = alreadyRents ? 0 : FairStallRent;
            if (plan.Count == 0 || fairPay - rent <= merchantPay) return false;

            foreach (var (id, sell, pay) in plan)
            {
                a.Copper += pay;
                FairSoldToday += sell;
                FairPaidToday += pay;
                Take(a.Pack, id, sell);
                excess -= sell;
            }
            if (rent > 0)
            {
                a.Copper -= rent;
                Copper += rent;
                FairRentToday += rent;
                fairRentersToday.Add(a);
            }
            return true;
        }

        static void MoveNeededToChest(Adventurer a, Home home, string id, int goal)
        {
            if (goal <= 0) return;
            int inChest = home.Chest.TryGetValue(id, out int c) ? c : 0;
            int want = Math.Max(0, goal - inChest);
            int have = PackCount(a, id);
            int room = Math.Max(0, HomeChestCapacity - home.Chest.Values.Sum());
            int move = Math.Min(Math.Min(want, have), room);
            if (move <= 0) return;
            Take(a.Pack, id, move);
            Add(home.Chest, id, move);
        }

        internal static void Add(Dictionary<string, int> units, string id, int n) => units[id] = (units.TryGetValue(id, out int had) ? had : 0) + n;

        public static int PackCount(Adventurer a, string id) => a != null && a.Pack.TryGetValue(id, out int n) ? n : 0;

        public int Owned(Adventurer a, string id)
        {
            if (a == null || string.IsNullOrEmpty(id)) return 0;
            int total = PackCount(a, id);
            if (HomeOf(a) is Home h && h.Chest.TryGetValue(id, out int inChest)) total += inChest;
            return total;
        }

        static void Take(Dictionary<string, int> units, string id, int n)
        {
            if (n <= 0 || !units.TryGetValue(id, out int had)) return;
            if (had <= n) units.Remove(id); else units[id] = had - n;
        }

        // Removes exactly n units of a resource from Stock (false if missing or fewer than n).
        public bool TakeStock(string id, int n)
        {
            if (string.IsNullOrEmpty(id) || n <= 0) return false;
            if (!Stock.TryGetValue(id, out int had) || had < n) return false;
            Take(Stock, id, n);
            return true;
        }

        // Adds up to n units of a resource into Stock without exceeding StockCapacity; returns how many fitted.
        public int AddStock(string id, int n)
        {
            if (string.IsNullOrEmpty(id) || n <= 0) return 0;
            int fit = Math.Min(n, Math.Max(0, StockCapacity - StockUnits));
            if (fit <= 0) return 0;
            Add(Stock, id, fit);
            return fit;
        }

        // At dawn the travelling merchant buys whatever the adventurers still hold in their packs and home chests (except
        // materials kept for an unstarted house and the food they gathered to eat), cheaply (MerchantPrice): nothing piles up. The money comes from outside.
        // Never touches shop deposits or sale lists.
        void MerchantBuysPacks(Dawn dawn)
        {
            foreach (var a in Adventurers)
            {
                var (woodNeed, stoneNeed) = MaterialsToKeep(a);
                var home = HomeOf(a);
                var ids = new HashSet<string>(a.Pack.Keys, StringComparer.Ordinal);
                if (home != null) ids.UnionWith(home.Chest.Keys);
                foreach (var id in ids)
                {
                    int keep = id == WoodId ? woodNeed : id == StoneId ? stoneNeed : 0;
                    int toEat = ForagedToKeep(a, id); // in the pack, which is what they eat from
                    int owned = Owned(a, id);
                    int sell = Math.Max(0, owned - keep - toEat);
                    if (sell == 0) continue;
                    var r = Story.FindResource(id);
                    if (r != null && (r.Crafted || !string.IsNullOrEmpty(r.Goods))) continue;
                    int pay = r != null ? (int)(sell * PriceToday(r) * MerchantPrice) : 0;
                    if (a == PlayerAdventurer) pay = Kingdoms.ApplySalePrice(Kingdom, pay);
                    a.Copper += pay;
                    dawn.MerchantPaid += pay;
                    dawn.MerchantUnits += sell;
                    int fromPack = Math.Min(sell, PackCount(a, id) - toEat);
                    if (fromPack > 0) Take(a.Pack, id, fromPack);
                    if (sell > fromPack && home != null) Take(home.Chest, id, sell - fromPack);
                }
            }
        }

        // The Crown buys the stock at today's prices, except what is on the counter's list or marked not to be sold; with debt it withholds 25 % of the sale until it is paid off.
        public int SellResources()
        {
            int amount = SaleValue;
            var order = ActiveCrownOrder;
            int delivered = 0;
            foreach (var id in Stock.Keys.ToList())
                if (Story.FindResource(id) is Resource r && !IsGoods(r) && UseOf(id) == ResourceUse.Crown)
                {
                    if (order != null && id == order.ResourceId) delivered += Stock[id];
                    Stock.Remove(id);
                }
            ResourceValue = 0;
            int collected = CollectFromCrown(amount, amount);
            ResourceIncomeToday += collected;
            if (delivered > 0) RecordCrownOrderDelivery(order, delivered);
            return collected;
        }

        // ---- The guild's resource listings at the Shop Counter ---------------------------------------------------------------
        // A listed resource takes a slot of the counter (ShopShelves.cs) and is excluded from Crown sales.
        // shortcut: placeholder demand until crafting trades exist. Real demand will come from the crafters who need the materials;
        // until then the guild's own NPCs buy a unit as "supplies" after a mission, at most SuppliesPerDay a day each, while the
        // guild shop is open and the listing price does not exceed what they accept (AcceptedMarkup: from their name and thrift).
        public const int SuppliesPerDay = 3, DefaultShopMarkup = 25;
        public const int AcceptedMarkupMin = 15, AcceptedMarkupSpread = 45; // what an adventurer accepts: 15-60 %, divided by their thrift

        public readonly Dictionary<string, int> Listings = new Dictionary<string, int>(); // resource id -> unit price; 0: the list price

        public int DefaultStallPrice(Resource r) => r == null ? 1 : Math.Max(1, PriceToday(r) * (100 + DefaultShopMarkup) / 100);
        public int AcceptedMarkup(Adventurer a) => (int)((AcceptedMarkupMin + SaveFormat.StableHash(a.ViewerId ?? a.Name) % (AcceptedMarkupSpread + 1)) / Thrift(a));

        public bool IsListed(string id) => !string.IsNullOrEmpty(id) && Listings.ContainsKey(id);
        public int ListingPrice(string id) => !string.IsNullOrEmpty(id) && Listings.TryGetValue(id, out int p) ? p : 0;

        public bool ListResource(string id, int? price = null)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var r = Story?.FindResource(id);
            if (price.HasValue && price.Value < 1) return false;
            if (!CanDisplay(r) || (!IsListed(id) && ShopSlotsFree <= 0)) return false;
            Listings[id] = HasListPrice(r) ? 0 : price ?? DefaultStallPrice(r);
            FillSlot(id);
            return true;
        }

        public bool SetListingPrice(string id, int price)
        {
            if (price < 1 || !IsListed(id) || HasListPrice(Story?.FindResource(id))) return false;
            Listings[id] = price;
            return true;
        }

        // What its slot held goes back to the storeroom, even past its capacity.
        public bool UnlistResource(string id)
        {
            if (string.IsNullOrEmpty(id) || !Listings.Remove(id)) return false;
            if (ShelfUnits.Remove(id, out int left) && left > 0) Add(Stock, id, left);
            return true;
        }

        public int ListedResourcePlayerPrice(string id) =>
            IsListed(id) ? ShopPrice(Story?.FindResource(id)) : 0;

        // One unit from the listed resource with the most units on the counter (ties broken by resource id) that the adventurer
        // accepts and can afford, while the guild shop is open; money from them to the till, and the unit is taken from its slot.
        public Resource BuySupplies(Adventurer a, out int price)
        {
            price = 0;
            if (a == null || !GuildShopOpen || a.SuppliesToday >= SuppliesPerDay) return null;
            var candidates = new List<(string id, int units, int listingPrice, Resource r)>();
            foreach (var pair in Listings)
            {
                if (pair.Value < 1 || string.IsNullOrEmpty(pair.Key)) continue;
                int units = OnShelf(pair.Key);
                if (units <= 0 || pair.Key == PotionId && a.Potions >= CarryPotions || pair.Key == AntidoteId && a.Antidotes > 0 || pair.Key == BigPackId && a.BigPack) continue;
                if (Story?.FindResource(pair.Key) is Resource r && !IsGoods(r))
                    candidates.Add((pair.Key, units, pair.Value, r));
            }
            candidates.Sort((x, y) =>
            {
                int cmp = y.units.CompareTo(x.units);
                return cmp != 0 ? cmp : string.CompareOrdinal(x.id, y.id);
            });
            var bought = BuyFirst(a, candidates.ConvertAll(c => (c.id, c.listingPrice, c.r)), out price);
            if (bought != null) a.SuppliesToday++;
            return bought;
        }

        // Hungry, with nothing to eat on them and no bread to be had: the cheapest food on the open counter, a dish or fruit.
        public Resource TryBuyMeal(Adventurer a, out int price)
        {
            price = 0;
            if (a == null || a == PlayerAdventurer || !BuysByItself || a.Hunger >= NeedsTuning.EatBelow || a.Bread > 0
                || ForagedFoods.Any(id => PackCount(a, id) > 0 && !IsCrownOrdered(id))) return null;
            var food = new List<(string id, int listingPrice, Resource r)>();
            foreach (var pair in Listings)
                if (pair.Value >= 1 && !string.IsNullOrEmpty(pair.Key) && OnShelf(pair.Key) > 0 && !IsCrownOrdered(pair.Key) && Story?.FindResource(pair.Key) is Resource r
                    && (ForagedFoods.Contains(pair.Key) || Consumables.Find(pair.Key) is ConsumableDef { Kind: ConsumableKind.Food })) food.Add((pair.Key, pair.Value, r));
            food.Sort((x, y) => x.listingPrice != y.listingPrice ? x.listingPrice.CompareTo(y.listingPrice) : string.CompareOrdinal(x.id, y.id));
            return BuyFirst(a, food, out price);
        }

        // The first of them that the adventurer accepts and can afford, off its slot; the money to the till.
        Resource BuyFirst(Adventurer a, List<(string id, int listingPrice, Resource r)> candidates, out int price)
        {
            price = 0;
            int accepted = AcceptedMarkup(a);
            foreach (var (id, listingPrice, r) in candidates)
            {
                int maxPrice = PriceToday(r) * (100 + accepted) / 100;
                int effectivePrice = Kingdoms.ApplySalePrice(Kingdom, listingPrice);
                if (listingPrice > maxPrice || effectivePrice <= 0 || a.Copper < effectivePrice) continue;
                price = effectivePrice;
                a.Copper -= price;
                Copper += price;
                ShopIncomeToday += price;
                Take(ShelfUnits, id, 1);
                HandOver(a, id);
                a.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
                return r;
            }
            return null;
        }

        // What can serve the buyer reaches it: potions and fruit are carried, a dish is eaten there. Materials are used up, as ever.
        static void HandOver(Adventurer a, string id)
        {
            if (id == PotionId) a.Potions++;
            else if (id == AntidoteId) a.Antidotes++;
            else if (id == BigPackId) a.BigPack = true;
            else if (ForagedFoods.Contains(id)) Add(a.Pack, id, 1);
            else if (Consumables.Find(id) is ConsumableDef def && def.Kind == ConsumableKind.Food) ConsumableRules.ApplyNeeds(def, a);
        }

        // Adventurer mode: buys units of a guild-listed resource from its slot into PlayerGear. All or nothing.
        public bool BuyListedResource(string id, int units) =>
            PlayerAdventurer != null && AdventurerMode && OnShelf(id) >= units && BuyFromShowcase(id, units);

        public bool BuyListedResource(Resource r, int units) => r != null && BuyListedResource(r.Id, units);

        // ---- Plots and houses ------------------------------------------------------------------------------------------
        // The Boss sets the plot price within the bounds. Foundation, Frame and Cottage are built by the guild's workers: they
        // cost their materials plus WorkerFeeShare of the plot's price (which goes to the till). House and Manor are upgrades:
        // they cost UpgradeCostOf (the plot price times UpgradeGrowth^level, leaving the economy) plus the same fee.
        public const int DefaultPlotPrice = 10000, MinPlotPrice = 2000, MaxPlotPrice = 50000, PlotPriceStep = 1000; // 1 gold in the outer district
        public const int UpgradeGrowth = 3; // an upgrade costs the plot's price times 3^level (House 1, Manor 2): exponential on purpose
        public const double WorkerFeeShare = 0.08;
        public const double StageBuildDays = 1.0 / 3, UpgradeBuildDays = 1.0; // the three stages make the cottage in one game day
        // On the rest between missions: a tent (and a house still without a roof) is the baseline; cottage, house and manor
        // shorten it. Applied with the traits' RestFactor.
        static readonly double[] RestByStage = { 1, 1, 1, 0.85, 0.75, 0.65 };
        public const double BuyComfort = 1.1; // the guild's NPCs buy when they hold this many times the price (times their thrift); 1.5 before the 1-5 gold plots: the first plot came only on day 5
        public const double ResaleMarkup = 0.3;
        public const double ShopMarkupOverPrice = 1.5;
        public const double ShopOpenChance = 0.25;
        public const double ShopBuyChance = 0.3;
        public const int ShopStockCap = 40;
        public const int ShopSaleUnits = 15;
        public const double MerchantShare = 0.25;
        public const double ShopDownPayment = 1.0 / 3;
        public const double ShopInstallmentShare = 0.5;

        public int PlotPrice = DefaultPlotPrice;
        public readonly List<Home> Homes = new List<Home>();
        public readonly List<Home> BuiltPending = new List<Home>(); // finished homes waiting to be logged by the Game layer
        public readonly HashSet<int> BusinessPlots = new HashSet<int>();

        public int UpgradeCostOf(HomeStage stage, double priceFactor = 1.0) =>
            IsUpgrade(stage) ? PriceFor(priceFactor) * (int)Math.Pow(UpgradeGrowth, stage - HomeStage.Cottage) : 0;
        public static bool IsUpgrade(HomeStage stage) => stage >= HomeStage.House;

        public static (int wood, int stone) MaterialsFor(HomeStage stage) => stage switch
        {
            HomeStage.Foundation => (FoundationWood, FoundationStone),
            HomeStage.Frame => (FrameWood, FrameStone),
            HomeStage.Cottage => (CottageWood, CottageStone),
            _ => (0, 0),
        };

        public int WorkerFee(double priceFactor = 1.0) =>
            (int)Math.Round(PriceFor(priceFactor) * WorkerFeeShare, MidpointRounding.AwayFromZero);

        public int BuildCost(HomeStage stage, double priceFactor = 1.0) =>
            stage <= HomeStage.Plot || stage > HomeStage.Manor ? 0 : UpgradeCostOf(stage, priceFactor) + WorkerFee(priceFactor);

        public void SetPlotPrice(int copper) => PlotPrice = Math.Clamp(copper, MinPlotPrice, MaxPlotPrice);

        public Home HomeOf(Adventurer a) => a == null ? null : Homes.Find(h => h.Owner == a && !h.IsShop);
        public Home ShopOf(Adventurer a) => a == null ? null : Homes.Find(h => h.Owner == a && h.IsShop);
        public Home ResaleHome(int plot) => Homes.Find(h => h.Plot == plot && h.ForSale);
        public bool PlotTaken(int plot) => Homes.Exists(h => h.Plot == plot);
        public bool IsBusiness(int planId) => BusinessPlots.Contains(planId);

        // Stable merchant trait per NPC, and whoever learns to make armour: they open a shop with a down payment. Viewers' adventurers
        // are never merchants.
        public static bool IsMerchant(Adventurer a) =>
            a != null && a.ViewerId == null
                && (SaveFormat.StableHash(a.Name) % 100 < MerchantShare * 100 || ArmourRecipes.Any(r => a.MainJobLevel(r.Job) > 0));

        public static int ShopDownPaymentFor(int price) => (int)Math.Ceiling(price * ShopDownPayment);

        public bool SetPlotUse(int planId, bool business)
        {
            if (planId < 0 || PlotTaken(planId)) return false;
            if (business) BusinessPlots.Add(planId);
            else BusinessPlots.Remove(planId);
            return true;
        }

        public int PriceFor(double priceFactor) =>
            (int)Math.Round(PlotPrice * priceFactor, MidpointRounding.AwayFromZero);

        public int PriceFor(TownPlot plot) =>
            plot == null ? PlotPrice : PriceFor(IsBusiness(plot.Id) ? TownTuning.PriceFactor(plot.District, true) : plot.PriceFactor);

        public int ResalePrice(Home h, double priceFactor = 1.0)
        {
            if (h == null) return 0;
            int builtCost = 0;
            int fee = WorkerFee(priceFactor);
            int woodPrice = Story?.FindResource(WoodId)?.Price ?? 0;
            int stonePrice = Story?.FindResource(StoneId)?.Price ?? 0;
            if (h.GuildBuilt)
            {
                var (w, st) = GuildBuildMaterials(DistrictForPriceFactor(priceFactor, h.IsShop), h.IsShop);
                builtCost = w * woodPrice + st * stonePrice + GuildBuildWorkerStages * fee;
                for (int s = (int)HomeStage.House; s <= (int)h.Stage; s++)
                    builtCost += fee + UpgradeCostOf((HomeStage)s, priceFactor);
            }
            else
            {
                for (int s = 1; s <= (int)h.Stage; s++)
                {
                    var stage = (HomeStage)s;
                    var (w, st) = MaterialsFor(stage);
                    builtCost += fee + w * woodPrice + st * stonePrice + UpgradeCostOf(stage, priceFactor);
                }
            }
            return (int)Math.Round((PriceFor(priceFactor) + builtCost) * (1 + ResaleMarkup), MidpointRounding.AwayFromZero);
        }

        public int ResalePrice(Home h, TownPlan plan)
        {
            if (h == null) return 0;
            var plot = plan?.Plot(h.Plot);
            return ResalePrice(h, plot != null ? (h.IsShop || IsBusiness(plot.Id) ? TownTuning.PriceFactor(plot.District, true) : plot.PriceFactor) : 1.0);
        }

        // Picks the best plot (preferring affordable resale homes over empty plots) with the highest PriceFactor that the buyer
        // can afford under the existing buying rule (CanComfortablyPay for guild NPCs, raw Copper for viewers); ties break by lowest plan id.
        public int? PickPlotFor(Adventurer a, IEnumerable<(int id, double priceFactor, bool free)> plots, bool comfortably, bool includeResale = true)
        {
            if (a == null || HomeOf(a) != null || plots == null) return null;
            int? bestResaleId = null, bestFreeId = null;
            double bestResaleFactor = double.NegativeInfinity, bestFreeFactor = double.NegativeInfinity;
            foreach (var (id, factor, free) in plots)
            {
                if (id < 0 || IsBusiness(id)) continue;
                var resale = includeResale ? ResaleHome(id) : null;
                if (resale != null && !resale.IsShop)
                {
                    int price = ResalePrice(resale, factor);
                    if (comfortably ? !CanComfortablyPay(a, price) : a.Copper < price) continue;
                    if (bestResaleId == null || factor > bestResaleFactor || (factor == bestResaleFactor && id < bestResaleId.Value))
                    {
                        bestResaleId = id;
                        bestResaleFactor = factor;
                    }
                    continue;
                }
                if (!free || PlotTaken(id)) continue;
                int plotPrice = PriceFor(factor);
                if (comfortably ? !CanComfortablyPay(a, plotPrice) : a.Copper < plotPrice) continue;
                if (bestFreeId == null || factor > bestFreeFactor || (factor == bestFreeFactor && id < bestFreeId.Value))
                {
                    bestFreeId = id;
                    bestFreeFactor = factor;
                }
            }
            return bestResaleId ?? bestFreeId;
        }

        // Picks among open-band free plots and resale homes of the given TownPlan under the buyer's affordability rule.
        public TownPlot PickPlotFor(Adventurer a, TownPlan plan, bool comfortably, bool includeResale = true)
        {
            if (plan == null) return null;
            var choices = plan.PlotsForSale(Homes.ConvertAll(h => h.Plot)).Select(p => (p.Id, p.PriceFactor, true));
            if (includeResale)
                choices = choices.Concat(Homes.Where(h => h.ForSale && !h.IsShop)
                    .Select(h => plan.Plot(h.Plot))
                    .Where(p => p != null)
                    .Select(p => (p.Id, p.PriceFactor, false)));
            int? picked = PickPlotFor(a, choices, comfortably, includeResale);
            return picked is int id ? plan.Plot(id) : null;
        }

        // Picks among open-band free business plots and guild-built shops for sale of the given TownPlan under the buyer's affordability rule.
        public TownPlot PickShopPlotFor(Adventurer a, TownPlan plan, bool comfortably = true)
        {
            if (a == null || plan == null || ShopOf(a) != null) return null;
            bool merchant = IsMerchant(a);
            TownPlot bestResale = null, bestFree = null;
            double bestResaleFactor = double.NegativeInfinity, bestFreeFactor = double.NegativeInfinity;
            foreach (var h in Homes)
            {
                if (!h.IsShop || !h.GuildBuilt || !h.ForSale || h.Owner != null) continue;
                var plot = plan.Plot(h.Plot);
                if (plot == null || !IsBusiness(plot.Id)) continue;
                double factor = TownTuning.PriceFactor(plot.District, true);
                int price = ResalePrice(h, factor);
                int due = merchant ? ShopDownPaymentFor(price) : price;
                if (comfortably ? !CanComfortablyPay(a, due) : a.Copper < due) continue;
                if (bestResale == null || factor > bestResaleFactor || (factor == bestResaleFactor && plot.Id < bestResale.Id))
                {
                    bestResale = plot;
                    bestResaleFactor = factor;
                }
            }
            foreach (var plot in plan.PlotsForSale(Homes.ConvertAll(h => h.Plot)))
            {
                if (!IsBusiness(plot.Id) || PlotTaken(plot.Id)) continue;
                double factor = TownTuning.PriceFactor(plot.District, true);
                int price = PriceFor(factor);
                int due = merchant ? ShopDownPaymentFor(price) : price;
                if (comfortably ? !CanComfortablyPay(a, due) : a.Copper < due) continue;
                if (bestFree == null || factor > bestFreeFactor || (factor == bestFreeFactor && plot.Id < bestFree.Id))
                {
                    bestFree = plot;
                    bestFreeFactor = factor;
                }
            }
            return bestResale ?? bestFree;
        }

        // One home plot per adventurer. Money goes from the adventurer to the till. Also buys a resale home on the plot.
        public bool BuyPlot(Adventurer a, int plot, int seed, double priceFactor = 1.0)
        {
            if (a == null || !Adventurers.Contains(a) || plot < 0 || HomeOf(a) != null || IsBusiness(plot)) return false;
            var resale = ResaleHome(plot);
            if (resale != null) return BuyResale(a, resale, priceFactor);
            int price = PriceFor(priceFactor);
            if (PlotTaken(plot) || a.Copper < price) return false;
            a.Copper -= price;
            Copper += price;
            TownIncomeToday += price;
            Homes.Add(new Home { Owner = a, Plot = plot, Seed = seed });
            a.Memories.Add(MemoryKind.Home, null, null, Day, Feeling.Joy, MemoryWeights.Home);
            AddHappiness(a, OwnHomeHappiness);
            MetGoal(a, GoalKind.Home);
            return true;
        }

        // One shop per adventurer on a free business plot (or a guild-built shop for sale). Open immediately (no construction stages).
        // Merchants pay the down payment and owe the rest.
        public bool BuyShopPlot(Adventurer a, int plot, int seed, double priceFactor = 1.0)
        {
            if (a == null || plot < 0 || ShopOf(a) != null || !IsBusiness(plot)) return false;
            var resale = ResaleHome(plot);
            if (resale != null) return BuyResaleShop(a, resale, priceFactor);
            if (PlotTaken(plot)) return false;
            int price = PriceFor(priceFactor);
            int paid = IsMerchant(a) ? ShopDownPaymentFor(price) : price;
            if (a.Copper < paid) return false;
            a.Copper -= paid;
            Copper += paid;
            TownIncomeToday += paid;
            Homes.Add(new Home { Owner = a, Plot = plot, Stage = HomeStage.Plot, Seed = seed, IsShop = true, Trade = TradeOf(a), Owed = price - paid });
            return true;
        }

        // Pays an installment on the adventurer's shop from mission earnings: min(Owed, earned * ShopInstallmentShare).
        public int PayInstallment(Adventurer a, int earned)
        {
            if (a == null || earned <= 0) return 0;
            var shop = ShopOf(a);
            if (shop == null || shop.Owed <= 0) return 0;
            int pay = Math.Min(a.Copper, Math.Min(shop.Owed, (int)(earned * ShopInstallmentShare)));
            if (pay <= 0) return 0;
            a.Copper -= pay;
            Copper += pay;
            TownIncomeToday += pay;
            shop.Owed -= pay;
            return pay;
        }

        public static int ShopSellPrice(Resource r) =>
            r == null ? 0 : Math.Max(1, (int)Math.Round(r.Price * ShopMarkupOverPrice, MidpointRounding.AwayFromZero));

        // Moves units from the private deposit (ShopStock) to the public sale list (ShopForSale), most expensive first,
        // until ShopForSale holds ShopSaleUnits.
        public void RefillSaleList(Home shop)
        {
            if (shop == null || !shop.IsShop || shop.Owner == null) return;
            int need = ShopSaleUnits - shop.ShopForSale.Values.Sum();
            if (need <= 0 || shop.ShopStock.Count == 0) return;
            int PriceOf(string id) => Story?.FindResource(id) is Resource r ? r.Price : 0;
            foreach (var id in shop.ShopStock.Keys.OrderByDescending(PriceOf).ThenBy(id => id, StringComparer.Ordinal).ToList())
            {
                if (need <= 0) break;
                if (IsOwnInput(shop, id)) continue; // a crafter keeps the materials of its own recipes in the deposit
                int move = Math.Min(SaleRoomFor(shop, id, need), shop.ShopStock[id]);
                if (move <= 0) continue;
                Take(shop.ShopStock, id, move);
                Add(shop.ShopForSale, id, move);
                need -= move;
            }
        }

        // The Boss buys units from an NPC's shop sale list: goods for PlayerGear with their own money, resources for Stock with the till's.
        public bool BossBuysAtShop(Home shop, Resource r, int units)
        {
            if (shop == null || !shop.IsShop || shop.Owner == null || r == null || units <= 0) return false;
            if (!shop.ShopForSale.TryGetValue(r.Id, out int available) || available < units) return false;
            long totalLong = (long)ShopSellPrice(r) * units;
            bool toBackpack = IsGoods(r);
            if (totalLong > (toBackpack ? BossCopper : Copper)
                || (toBackpack ? PlayerGear.RoomFor(r.Id) < units : StockUnits + units > StockCapacity)) return false;
            int total = (int)totalLong;
            if (toBackpack) BossCopper -= total;
            else Copper -= total;
            shop.Owner.Copper += total;
            Take(shop.ShopForSale, r.Id, units);
            if (toBackpack) PlayerGear.AddResource(r.Id, units, r.Rarity);
            else Add(Stock, r.Id, units);
            return true;
        }

        // The player adventurer buys units from an NPC's shop sale list for PlayerGear, paying the owner from PlayerAdventurer.Copper.
        public bool PlayerAdventurerBuysAtShop(Home shop, Resource r, int units)
        {
            var buyer = PlayerAdventurer;
            if (buyer == null || shop == null || !shop.IsShop || shop.Owner == null || shop.Owner == buyer || r == null || units <= 0)
                return false;
            if (!shop.ShopForSale.TryGetValue(r.Id, out int available) || available < units) return false;
            long totalLong = (long)ShopSellPrice(r) * units;
            if (totalLong > buyer.Copper || PlayerGear.RoomFor(r.Id) < units) return false;
            int total = (int)totalLong;
            buyer.Copper -= total;
            shop.Owner.Copper += total;
            Take(shop.ShopForSale, r.Id, units);
            PlayerGear.AddResource(r.Id, units, r.Rarity);
            buyer.Memories.Add(MemoryKind.Purchase, shop.Owner.Name, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            return true;
        }

        // With ShopBuyChance, buys one unit of a random resource from a random non-owned shop's public sale list.
        public (Adventurer owner, Resource resource, int price)? BuyAtShop(Adventurer buyer, Random rng)
        {
            if (buyer == null || rng == null) return null;
            var shops = new List<(Home shop, List<Resource> items)>();
            foreach (var h in Homes)
            {
                if (!h.IsShop || h.Owner == null || h.Owner == buyer) continue;
                var items = new List<Resource>();
                foreach (var pair in h.ShopForSale.OrderBy(p => p.Key, StringComparer.Ordinal))
                    if (pair.Value > 0 && Story.FindResource(pair.Key) is Resource r && !r.Crafted && string.IsNullOrEmpty(r.Goods))
                        items.Add(r);
                if (items.Count > 0) shops.Add((h, items));
            }
            if (shops.Count == 0 || rng.NextDouble() >= ShopBuyChance) return null;
            var (shop, itemsList) = shops[rng.Next(shops.Count)];
            var res = itemsList[rng.Next(itemsList.Count)];
            int basePrice = ShopSellPrice(res);
            int price = shop.Owner == PlayerAdventurer ? Kingdoms.ApplySalePrice(Kingdom, basePrice) : basePrice;
            if (price <= 0 || buyer.Copper < price) return null;
            buyer.Copper -= price;
            shop.Owner.Copper += price;
            Take(shop.ShopForSale, res.Id, 1);
            Add(buyer.Pack, res.Id, 1);
            buyer.Memories.Add(MemoryKind.Purchase, shop.Owner.Name, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            return (shop.Owner, res, price);
        }

        public bool BuyResale(Adventurer a, Home h, double priceFactor = 1.0)
        {
            if (a == null || h == null || h.IsShop || !h.ForSale || h.Owner != null || HomeOf(a) != null || !Homes.Contains(h)) return false;
            int price = ResalePrice(h, priceFactor);
            if (a.Copper < price) return false;
            a.Copper -= price;
            Copper += price;
            TownIncomeToday += price;
            h.Owner = a;
            h.ForSale = false;
            a.Memories.Add(MemoryKind.Home, null, null, Day, Feeling.Joy, MemoryWeights.Home);
            AddHappiness(a, OwnHomeHappiness);
            MetGoal(a, GoalKind.Home);
            return true;
        }

        public bool BuyResale(Adventurer a, Home h, TownPlan plan)
        {
            var plot = h != null ? plan?.Plot(h.Plot) : null;
            return BuyResale(a, h, plot != null ? (IsBusiness(plot.Id) ? TownTuning.PriceFactor(plot.District, true) : plot.PriceFactor) : 1.0);
        }

        public bool BuyResaleShop(Adventurer a, Home h, double priceFactor = 1.0)
        {
            if (a == null || h == null || !h.IsShop || !h.ForSale || h.Owner != null || ShopOf(a) != null || !Homes.Contains(h)) return false;
            int price = ResalePrice(h, priceFactor);
            int paid = IsMerchant(a) ? ShopDownPaymentFor(price) : price;
            if (a.Copper < paid) return false;
            a.Copper -= paid;
            Copper += paid;
            TownIncomeToday += paid;
            h.Owner = a;
            h.Trade = TradeOf(a);
            h.Owed = price - paid;
            h.ForSale = false;
            return true;
        }

        public bool BuyResaleShop(Adventurer a, Home h, TownPlan plan)
        {
            var plot = h != null ? plan?.Plot(h.Plot) : null;
            return BuyResaleShop(a, h, plot != null ? TownTuning.PriceFactor(plot.District, true) : 1.0);
        }

        // Maps saved grid plot indices onto the plan's default sale order (highest price factor first, then id).
        public void MapSavedPlots(TownPlan plan)
        {
            if (plan == null || Homes.Count == 0) return;
            var used = new HashSet<int>();
            for (int i = 0; i < Homes.Count; i++)
            {
                var mapped = plan.MapSavedPlot(Homes[i].Plot);
                if (mapped != null && used.Add(mapped.Id))
                    Homes[i].Plot = mapped.Id;
            }
        }

        // Materials an adventurer needs for the next worker-built stage (Foundation, Frame or Cottage), or (0, 0).
        public (int wood, int stone) MaterialsNeeded(Adventurer a)
        {
            var h = HomeOf(a);
            if (h == null || h.Building || h.Stage >= HomeStage.Cottage) return (0, 0);
            return MaterialsFor(h.Stage + 1);
        }

        // What an adventurer does not sell: the materials above or, while the workers build a stage, those of the one after it.
        (int wood, int stone) MaterialsToKeep(Adventurer a)
        {
            var h = HomeOf(a);
            return h != null && h.Building && h.Stage + 1 < HomeStage.Cottage ? MaterialsFor(h.Stage + 2) : MaterialsNeeded(a);
        }

        // Buys missing wood and stone for an unstarted plot: first from other adventurers who do not need them (at Price),
        // then from the guild's Stock (at DefaultStallPrice). Puts purchases into the buyer's home chest (or pack if homeless).
        // Returns a short Spanish description of what was bought, or null.
        public string BuyMaterials(Adventurer a)
        {
            if (a == null) return null;
            var (woodGoal, stoneGoal) = MaterialsNeeded(a);
            int needWood = Math.Max(0, woodGoal - Owned(a, WoodId));
            int needStone = Math.Max(0, stoneGoal - Owned(a, StoneId));
            if (needWood == 0 && needStone == 0) return null;

            var buyerHome = HomeOf(a);
            void Receive(string id, int units)
            {
                if (buyerHome != null)
                {
                    int room = Math.Max(0, HomeChestCapacity - buyerHome.Chest.Values.Sum());
                    int inChest = Math.Min(units, room);
                    if (inChest > 0) Add(buyerHome.Chest, id, inChest);
                    if (units > inChest) Add(a.Pack, id, units - inChest);
                }
                else Add(a.Pack, id, units);
            }

            int boughtWood = 0, boughtStone = 0, spent = 0;
            void BuyFromAdventurers(string id, ref int need, ref int bought)
            {
                if (need <= 0 || !(Story.FindResource(id) is Resource r) || r.Price <= 0) return;
                foreach (var seller in Adventurers)
                {
                    if (seller == a || need <= 0) continue;
                    var (sWood, sStone) = MaterialsToKeep(seller);
                    int keep = id == WoodId ? sWood : sStone;
                    int avail = Math.Max(0, Owned(seller, id) - keep);
                    int unitPrice = seller == PlayerAdventurer ? Kingdoms.ApplySalePrice(Kingdom, r.Price) : r.Price;
                    if (unitPrice <= 0) continue;
                    int units = Math.Min(Math.Min(need, avail), a.Copper / unitPrice);
                    if (units <= 0) continue;
                    int pay = units * unitPrice;
                    a.Copper -= pay;
                    seller.Copper += pay;
                    int fromPack = Math.Min(units, PackCount(seller, id));
                    if (fromPack > 0) Take(seller.Pack, id, fromPack);
                    if (units > fromPack && HomeOf(seller) is Home sellerHome) Take(sellerHome.Chest, id, units - fromPack);
                    Receive(id, units);
                    need -= units;
                    bought += units;
                    spent += pay;
                    a.Memories.Add(MemoryKind.Purchase, seller.Name, null, Day, Feeling.Joy, MemoryWeights.Purchase);
                }
            }
            void BuyFromStock(string id, ref int need, ref int bought)
            {
                if (need <= 0 || !Stock.TryGetValue(id, out int inStock) || inStock <= 0) return;
                if (!(Story.FindResource(id) is Resource r)) return;
                int price = Kingdoms.ApplySalePrice(Kingdom, DefaultStallPrice(r));
                if (price <= 0) return;
                int units = Math.Min(Math.Min(need, inStock), a.Copper / price);
                if (units <= 0) return;
                int pay = units * price;
                a.Copper -= pay;
                Copper += pay;
                ShopIncomeToday += pay;
                Take(Stock, id, units);
                Receive(id, units);
                need -= units;
                bought += units;
                spent += pay;
                a.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            }

            BuyFromAdventurers(WoodId, ref needWood, ref boughtWood);
            BuyFromAdventurers(StoneId, ref needStone, ref boughtStone);
            BuyFromStock(WoodId, ref needWood, ref boughtWood);
            BuyFromStock(StoneId, ref needStone, ref boughtStone);

            if (boughtWood == 0 && boughtStone == 0) return null;
            var parts = new List<string>();
            if (boughtWood > 0) parts.Add($"{boughtWood} de madera");
            if (boughtStone > 0) parts.Add($"{boughtStone} de piedra");
            return $"{a.ShownName} compró {string.Join(" y ", parts)} por {Currency.Format(spent)}";
        }

        // The stage the owner would pay for next; null when there is none (a manor, or work already under way).
        public HomeStage? NextStage(Home h) => h == null || h.IsShop || h.Owner == null || h.Building || h.Stage == HomeStage.Manor ? (HomeStage?)null : h.Stage + 1;

        public bool StartBuilding(Adventurer a, double priceFactor = 1.0)
        {
            var h = HomeOf(a);
            if (!(NextStage(h) is HomeStage next)) return false;
            int upgradeCost = UpgradeCostOf(next, priceFactor), fee = WorkerFee(priceFactor), total = upgradeCost + fee;
            if (a.Copper < total) return false;
            var (woodNeed, stoneNeed) = MaterialsFor(next);
            if (Owned(a, WoodId) < woodNeed || Owned(a, StoneId) < stoneNeed) return false;
            a.Copper -= total;
            Copper += fee;
            TownIncomeToday += fee;
            if (woodNeed > 0) TakeFromChestThenPack(a, h, WoodId, woodNeed);
            if (stoneNeed > 0) TakeFromChestThenPack(a, h, StoneId, stoneNeed);
            h.Building = true;
            h.BuildStartDay = GameDays;
            return true;
        }

        static void TakeFromChestThenPack(Adventurer a, Home h, string id, int n)
        {
            int inChest = h != null && h.Chest.TryGetValue(id, out int c) ? c : 0;
            int fromChest = Math.Min(n, inChest);
            if (fromChest > 0) Take(h.Chest, id, fromChest);
            if (n > fromChest) Take(a.Pack, id, n - fromChest);
        }

        void FinishBuilding(Dawn dawn)
        {
            double now = GameDays;
            foreach (var h in Homes)
            {
                if (!h.Building) continue;
                if (h.GuildBuilt && h.Owner == null)
                {
                    if (now - h.BuildStartDay < GuildBuildDays - 1e-9) continue;
                    if (!h.IsShop) h.Stage = HomeStage.Cottage;
                    h.Building = false;
                    h.BuildStartDay = 0;
                    h.ForSale = true;
                    dawn?.Built.Add(h);
                    BuiltPending.Add(h);
                    continue;
                }
                if (h.Owner == null) continue;
                if (now - h.BuildStartDay < (IsUpgrade(h.Stage + 1) ? UpgradeBuildDays : StageBuildDays) - 1e-9) continue;
                h.Stage++;
                h.Building = false;
                h.BuildStartDay = 0;
                h.Owner.Memories.Add(MemoryKind.Home, null, null, Day, Feeling.Joy, MemoryWeights.Home);
                MetGoal(h.Owner, GoalKind.Home);
                dawn?.Built.Add(h);
                BuiltPending.Add(h);
            }
            bool siteWorks = false; // runs every Advance: skip the sort while no site is being built or upgraded
            foreach (var site in Sites.Values)
                if (site.Building || site.Upgrading) { siteWorks = true; break; }
            if (!siteWorks) return;
            foreach (var site in Sites.Values.OrderBy(s => s.SiteId))
            {
                if (site.Building)
                {
                    if (now - site.BuildStartDay < SiteCost(site.Kind).days - 1e-9) continue;
                    site.Building = false;
                    site.BuildStartDay = 0;
                    site.Level = 1;
                    dawn?.SitesBuilt.Add(site);
                    continue;
                }
                if (site.Upgrading)
                {
                    int days = FairUpgradeCost(site.Level + 1).days;
                    if (days <= 0 || now - site.UpgradeStartDay < days - 1e-9) continue;
                    site.Level = Math.Min(FairMaxLevel, site.Level + 1);
                    site.Upgrading = false;
                    site.UpgradeStartDay = 0;
                    dawn?.SitesBuilt.Add(site);
                }
            }
        }

        // ---- Guild-built houses and shops on plots ---------------------------------------------------------------------
        // shortcut: provisional guild build costs and build time; upgrade when plot sizes or guild build tiers vary.
        public const int GuildHouseOuterWood = 30, GuildHouseOuterStone = 15;
        public const int GuildHouseMiddleWood = 45, GuildHouseMiddleStone = 25;
        public const int GuildHouseNobleWood = 75, GuildHouseNobleStone = 40;
        public const int GuildShopOuterWood = 40, GuildShopOuterStone = 20;
        public const int GuildShopMiddleWood = 55, GuildShopMiddleStone = 30;
        public const int GuildShopNobleWood = 95, GuildShopNobleStone = 50;
        public const int GuildBuildWorkerStages = 3, GuildBuildDays = 3;

        public static (int wood, int stone) GuildBuildMaterials(District district, bool isShop) => (district, isShop) switch
        {
            (District.Noble, false) => (GuildHouseNobleWood, GuildHouseNobleStone),
            (District.Middle, false) => (GuildHouseMiddleWood, GuildHouseMiddleStone),
            (_, false) => (GuildHouseOuterWood, GuildHouseOuterStone),
            (District.Noble, true) => (GuildShopNobleWood, GuildShopNobleStone),
            (District.Middle, true) => (GuildShopMiddleWood, GuildShopMiddleStone),
            (_, true) => (GuildShopOuterWood, GuildShopOuterStone),
        };

        public static District DistrictForPriceFactor(double priceFactor, bool business)
        {
            if (business)
            {
                if (priceFactor >= TownTuning.BusinessNoblePriceFactor - 1e-6) return District.Noble;
                if (priceFactor >= TownTuning.BusinessMiddlePriceFactor - 1e-6) return District.Middle;
                return District.Outer;
            }
            if (priceFactor >= TownTuning.NoblePriceFactor - 1e-6) return District.Noble;
            if (priceFactor >= TownTuning.MiddlePriceFactor - 1e-6) return District.Middle;
            return District.Outer;
        }

        public (int wood, int stone, int workers, int days) GuildBuildCost(TownPlot plot)
        {
            if (plot == null) return (0, 0, 0, 0);
            bool shop = IsBusiness(plot.Id);
            var (wood, stone) = GuildBuildMaterials(plot.District, shop);
            double factor = shop ? TownTuning.PriceFactor(plot.District, true) : plot.PriceFactor;
            int workers = Kingdoms.ApplyBuildingCost(Kingdom, GuildBuildWorkerStages * WorkerFee(factor));
            return (wood, stone, workers, GuildBuildDays);
        }

        public (int wood, int stone, int copper) MissingForGuildBuild(TownPlot plot)
        {
            if (plot == null) return (0, 0, 0);
            var (wood, stone, workers, _) = GuildBuildCost(plot);
            int haveWood = Stock.TryGetValue(WoodId, out int w) ? w : 0;
            int haveStone = Stock.TryGetValue(StoneId, out int s) ? s : 0;
            return (Math.Max(0, wood - haveWood), Math.Max(0, stone - haveStone), Math.Max(0, workers - Copper));
        }

        public bool StartGuildBuild(TownPlot plot, int seed)
        {
            if (plot == null || plot.Id < 0 || PlotTaken(plot.Id)) return false;
            var (missingWood, missingStone, missingCopper) = MissingForGuildBuild(plot);
            if (missingWood > 0 || missingStone > 0 || missingCopper > 0) return false;
            var (wood, stone, workers, _) = GuildBuildCost(plot);
            Copper -= workers;
            if (wood > 0) Take(Stock, WoodId, wood);
            if (stone > 0) Take(Stock, StoneId, stone);
            Homes.Add(new Home
            {
                Owner = null,
                Plot = plot.Id,
                Seed = seed,
                IsShop = IsBusiness(plot.Id),
                GuildBuilt = true,
                Building = true,
                BuildStartDay = GameDays,
                Stage = HomeStage.Plot,
                ForSale = false,
            });
            return true;
        }

        // ---- Guild building sites on the esplanade ---------------------------------------------------------------------
        // shortcut: provisional site costs, refund divisor and build days; upgrade when site effects and tiers are added.
        public const int ParkWood = 15, ParkStone = 30, ParkCopper = 500, ParkDays = 1;
        public const string TrainingGroundExtraId = "piel_lobo";
        public const int TrainingGroundWood = 45, TrainingGroundStone = 15, TrainingGroundExtra = 3, TrainingGroundCopper = 1000, TrainingGroundDays = 1;
        public const string FairExtraId = "seda_arana";
        public const int FairWood = 60, FairStone = 15, FairExtra = 3, FairCopper = 1500, FairDays = 2;
        public const int FairMaxLevel = 3;
        public static readonly int[] FairStallsByLevel = { 4, 6, 8 };
        public const int FairLevel2Wood = 40, FairLevel2Stone = 10, FairLevel2Extra = 2, FairLevel2Copper = 1000, FairLevel2Days = 1;
        public const int FairLevel3Wood = 60, FairLevel3Stone = 20, FairLevel3Extra = 4, FairLevel3Copper = 2000, FairLevel3Days = 2;
        public const string TempleExtraId = "mineral_hierro";
        public const int TempleWood = 90, TempleStone = 180, TempleExtra = 15, TempleCopper = 5000, TempleDays = 4;
        public const int SiteDemolishRefundDivisor = 2;
        public const int ParkGatherGroups = 2, ParkSocialRestores = 30, ParkAffinityGain = 2;
        public const int TrainingExperience = 3, TrainingsPerDay = 2, SparWinnerExperience = 6, SparLoserExperience = 2, SparAffinityGain = 5;
        public const double SparUpsetChance = 0.3;
        public const int FairStallRent = 20;
        public const double FairPrice = 0.5;
        public const int TempleOffering = 5;
        public const int TempleCureCost = 20;
        public const double TempleBlessDeathFactor = 0.8;

        public static int FairStallsAt(int level) =>
            FairStallsByLevel[Math.Clamp(level, 1, FairMaxLevel) - 1];

        public readonly Dictionary<int, GuildSiteState> Sites = new Dictionary<int, GuildSiteState>();
        public Dictionary<int, GuildSiteState> GuildSites => Sites;
        public int SiteCount { get; private set; }
        readonly Dictionary<Adventurer, (int day, int count)> trainingsToday = new Dictionary<Adventurer, (int, int)>();
        readonly HashSet<Adventurer> fairRentersToday = new HashSet<Adventurer>();

        // Loading a save made today: their trainings so far and whether they rent a fair stall.
        internal void RestoreToday(Adventurer a, int trainings, bool rentsStall)
        {
            if (trainings > 0) trainingsToday[a] = (Day, trainings);
            if (rentsStall) fairRentersToday.Add(a);
        }

        public bool RentsStallToday(Adventurer a) => a != null && fairRentersToday.Contains(a);

        public void SetSiteCount(int n) => SiteCount = Math.Max(0, n);
        public void SetSiteCount(TownPlan plan) => SiteCount = plan?.GuildSites.Count ?? 0;

        public GuildSiteState Site(int siteId) => Sites.TryGetValue(siteId, out var s) ? s : null;

        public int FinishedSiteCount(GuildSiteKind kind)
        {
            int count = 0;
            foreach (var s in Sites.Values)
                if (s != null && s.Kind == kind && !s.Building) count++;
            return count;
        }

        public int FairStallCount()
        {
            int stalls = 0;
            foreach (var s in Sites.Values)
                if (s != null && s.Kind == GuildSiteKind.Fair && !s.Building)
                    stalls += FairStallsAt(s.Level);
            return stalls;
        }

        public void ApplyParkGathering(Adventurer who, IEnumerable<Adventurer> stillThere)
        {
            if (who == null) return;
            who.Social = Math.Min(NeedsTuning.Full, who.Social + ParkSocialRestores);
            if (stillThere == null) return;
            foreach (var other in stillThere)
                if (other != null && other != who)
                    SetAffinity(who, other, Affinity(who, other) + ParkAffinityGain);
        }

        public bool Pray(Adventurer a)
        {
            if (a == null || FinishedSiteCount(GuildSiteKind.Temple) <= 0 || a.Blessed || a.Copper < TempleOffering)
                return false;
            a.Copper -= TempleOffering;
            Copper += TempleOffering;
            a.Blessed = true;
            return true;
        }

        // Heals all battle scars (1, 2, 3, 9) on the player's look at a finished Temple, keeping tattoos intact.
        // Paid with the player's own money.
        public bool CureBossScars()
        {
            if (PlayerLook == null || !ScarRules.HasScars(PlayerLook)
                || FinishedSiteCount(GuildSiteKind.Temple) <= 0)
                return false;
            if (PlayerCopper < TempleCureCost) return false;
            PlayerCopper -= TempleCureCost;
            ScarRules.ClearScars(PlayerLook);
            return true;
        }

        public int TrainingsToday(Adventurer a) =>
            a != null && trainingsToday.TryGetValue(a, out var t) && t.day == Day ? t.count : 0;

        public bool CanTrainToday(Adventurer a) => a != null && TrainingsToday(a) < TrainingsPerDay;

        void CountTraining(Adventurer a)
        {
            if (a != null) trainingsToday[a] = (Day, TrainingsToday(a) + 1);
        }

        public bool ApplyTraining(Adventurer a)
        {
            if (!CanTrainToday(a)) return false;
            a.GainExperience(TrainingExperience);
            CountTraining(a);
            return true;
        }

        public Adventurer ResolveSpar(Adventurer a, Adventurer b, Random rng)
        {
            if (a == null) return b;
            if (b == null) return a;
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            bool aWins = a.Level > b.Level ? true : b.Level > a.Level ? false : rng.Next(2) == 0;
            if (rng.NextDouble() < SparUpsetChance) aWins = !aWins;
            var winner = aWins ? a : b;
            var loser = aWins ? b : a;
            winner.GainExperience(SparWinnerExperience);
            loser.GainExperience(SparLoserExperience);
            SetAffinity(a, b, Affinity(a, b) + SparAffinityGain);
            CountTraining(a);
            CountTraining(b);
            return winner;
        }

        public static (int wood, int stone, string extraId, int extraCount, int copper, int days) SiteCost(GuildSiteKind kind) => kind switch
        {
            GuildSiteKind.Park => (ParkWood, ParkStone, null, 0, ParkCopper, ParkDays),
            GuildSiteKind.TrainingGround => (TrainingGroundWood, TrainingGroundStone, TrainingGroundExtraId, TrainingGroundExtra, TrainingGroundCopper, TrainingGroundDays),
            GuildSiteKind.Fair => (FairWood, FairStone, FairExtraId, FairExtra, FairCopper, FairDays),
            GuildSiteKind.Temple => (TempleWood, TempleStone, TempleExtraId, TempleExtra, TempleCopper, TempleDays),
            _ => (0, 0, null, 0, 0, 0),
        };

        public static (int wood, int stone, string extraId, int extraCount, int copper, int days) FairUpgradeCost(int toLevel) => toLevel switch
        {
            2 => (FairLevel2Wood, FairLevel2Stone, FairExtraId, FairLevel2Extra, FairLevel2Copper, FairLevel2Days),
            3 => (FairLevel3Wood, FairLevel3Stone, FairExtraId, FairLevel3Extra, FairLevel3Copper, FairLevel3Days),
            _ => (0, 0, null, 0, 0, 0),
        };

        public (int wood, int stone, string extraId, int extraCount, int copper, int days) SiteCostOf(GuildSiteKind kind)
        {
            var (wood, stone, extraId, extraCount, copper, days) = SiteCost(kind);
            return (wood, stone, extraId, extraCount, Kingdoms.ApplyBuildingCost(Kingdom, copper), days);
        }

        public (int wood, int stone, string extraId, int extraCount, int copper, int days) FairUpgradeCostOf(int toLevel)
        {
            var (wood, stone, extraId, extraCount, copper, days) = FairUpgradeCost(toLevel);
            return (wood, stone, extraId, extraCount, Kingdoms.ApplyBuildingCost(Kingdom, copper), days);
        }

        (List<(string id, int units)> resources, int copper) MissingForCost((int wood, int stone, string extraId, int extraCount, int copper, int days) cost)
        {
            var (wood, stone, extraId, extraCount, copper, _) = cost;
            var missing = new List<(string id, int units)>();
            void Check(string id, int need)
            {
                if (need <= 0 || string.IsNullOrEmpty(id)) return;
                int have = Stock.TryGetValue(id, out int n) ? n : 0;
                if (have < need) missing.Add((id, need - have));
            }
            Check(WoodId, wood);
            Check(StoneId, stone);
            Check(extraId, extraCount);
            int missingCopper = Math.Max(0, copper - Copper);
            return (missing, missingCopper);
        }

        public (List<(string id, int units)> resources, int copper) MissingForSite(GuildSiteKind kind) =>
            MissingForCost(SiteCostOf(kind));

        public (List<(string id, int units)> resources, int copper) MissingForFairUpgrade(int siteId)
        {
            if (!Sites.TryGetValue(siteId, out var site) || site == null || site.Kind != GuildSiteKind.Fair
                || site.Building || site.Upgrading || site.Level < 1 || site.Level >= FairMaxLevel)
                return (new List<(string id, int units)>(), 0);
            return MissingForCost(FairUpgradeCostOf(site.Level + 1));
        }

        void PaySiteCost((int wood, int stone, string extraId, int extraCount, int copper, int days) cost)
        {
            var (wood, stone, extraId, extraCount, copper, _) = cost;
            Copper -= copper;
            if (wood > 0) Take(Stock, WoodId, wood);
            if (stone > 0) Take(Stock, StoneId, stone);
            if (extraCount > 0 && !string.IsNullOrEmpty(extraId)) Take(Stock, extraId, extraCount);
        }

        public bool StartSite(int siteId, GuildSiteKind kind)
        {
            if (siteId < 0 || siteId >= SiteCount || !Enum.IsDefined(typeof(GuildSiteKind), kind) || Sites.ContainsKey(siteId))
                return false;
            var (missingResources, missingCopper) = MissingForSite(kind);
            if (missingResources.Count > 0 || missingCopper > 0)
                return false;
            PaySiteCost(SiteCostOf(kind));
            Sites[siteId] = new GuildSiteState
            {
                SiteId = siteId,
                Kind = kind,
                Building = true,
                BuildStartDay = GameDays,
                Level = 1,
            };
            return true;
        }

        public bool StartFairUpgrade(int siteId)
        {
            if (!Sites.TryGetValue(siteId, out var site) || site == null || site.Kind != GuildSiteKind.Fair
                || site.Building || site.Upgrading || site.Level < 1 || site.Level >= FairMaxLevel)
                return false;
            var (missingResources, missingCopper) = MissingForFairUpgrade(siteId);
            if (missingResources.Count > 0 || missingCopper > 0)
                return false;
            PaySiteCost(FairUpgradeCostOf(site.Level + 1));
            site.Upgrading = true;
            site.UpgradeStartDay = GameDays;
            return true;
        }

        public static (int wood, int stone, string extraId, int extraCount, int copper) SiteDemolishRefund(GuildSiteState site)
        {
            if (site == null) return (0, 0, null, 0, 0);
            var (wood, stone, extraId, extraCount, copper, _) = SiteCost(site.Kind);
            if (site.Kind == GuildSiteKind.Fair && !site.Building)
            {
                int paidToLevel = Math.Min(FairMaxLevel, Math.Clamp(site.Level, 1, FairMaxLevel) + (site.Upgrading ? 1 : 0));
                for (int level = 2; level <= paidToLevel; level++)
                {
                    var up = FairUpgradeCost(level);
                    wood += up.wood;
                    stone += up.stone;
                    extraCount += up.extraCount;
                    copper += up.copper;
                }
            }
            return (wood / SiteDemolishRefundDivisor, stone / SiteDemolishRefundDivisor, extraId,
                extraCount / SiteDemolishRefundDivisor, copper / SiteDemolishRefundDivisor);
        }

        public (int wood, int stone, string extraId, int extraCount, int copper) SiteDemolishRefundOf(GuildSiteState site)
        {
            if (site == null) return (0, 0, null, 0, 0);
            var (wood, stone, extraId, extraCount, copper, _) = SiteCostOf(site.Kind);
            if (site.Kind == GuildSiteKind.Fair && !site.Building)
            {
                int paidToLevel = Math.Min(FairMaxLevel, Math.Clamp(site.Level, 1, FairMaxLevel) + (site.Upgrading ? 1 : 0));
                for (int level = 2; level <= paidToLevel; level++)
                {
                    var up = FairUpgradeCostOf(level);
                    wood += up.wood;
                    stone += up.stone;
                    extraCount += up.extraCount;
                    copper += up.copper;
                }
            }
            return (wood / SiteDemolishRefundDivisor, stone / SiteDemolishRefundDivisor, extraId,
                extraCount / SiteDemolishRefundDivisor, copper / SiteDemolishRefundDivisor);
        }

        public bool DemolishSite(int siteId)
        {
            if (!Sites.TryGetValue(siteId, out var site)) return false;
            Sites.Remove(siteId);
            var (refundWood, refundStone, extraId, refundExtra, refundCopper) = SiteDemolishRefundOf(site);
            Copper += refundCopper;
            if (refundWood > 0) Add(Stock, WoodId, refundWood);
            if (refundStone > 0) Add(Stock, StoneId, refundStone);
            if (refundExtra > 0 && !string.IsNullOrEmpty(extraId)) Add(Stock, extraId, refundExtra);
            return true;
        }

        // Someone left the guild: the plot goes back to the guild with nothing on it.
        public void ReleaseHome(Adventurer a) { if (a != null) Homes.RemoveAll(h => h.Owner == a); }

        // Someone left the guild on their own: remove them, forget their relationships/couple and release their home/shop plots.
        public bool Depart(Adventurer a)
        {
            if (a == null || !Adventurers.Remove(a)) return false;
            Unlist(a);
            ReleaseHome(a);
            return true;
        }

        // Shared by Depart and Bury: relationships, today's counters, and any party left empty (a custom errand's escrow comes
        // back and its letter can be posted again).
        void Unlist(Adventurer a)
        {
            Forget(a);
            PendingReplies.RemoveAll(p => p != null && a.Name != null && p.AdventurerName == a.Name); // nobody answers a note from the grave
            trainingsToday.Remove(a);
            fairRentersToday.Remove(a);
            foreach (var p in Away) p.Members.Remove(a);
            foreach (var p in Away)
            {
                if (p.Members.Count == 0) FailCustomErrand(p.Mission);
            }
            Away.RemoveAll(p => p.Members.Count == 0);
        }

        // Someone died: remove from the guild and its relationships, record a deed, and put any home up for resale.
        public void Bury(Adventurer a, string deed = null, string place = null)
        {
            if (a == null) return;
            foreach (var other in Adventurers)
            {
                if (other == null || other == a) continue;
                if (Affinity(other, a) >= FriendAffinity || AreCouple(other, a))
                {
                    other.Memories.Add(MemoryKind.FriendDied, a.Name, place, Day, Feeling.Affection, MemoryWeights.FriendDied);
                    AddHappiness(other, FriendDiedHappiness);
                    Feel(other, MoodCause.FriendDied, a.Name);
                }
            }
            Adventurers.Remove(a);
            Unlist(a);
            Record(DeedKind.Death, a.Rank, string.IsNullOrEmpty(deed) ? $"{a.ShownName} ({a.Rank})" : deed);
            var home = HomeOf(a);
            if (home != null)
            {
                home.Owner = null;
                home.Building = false;
                home.BuildStartDay = 0;
                home.ForSale = true;
            }
            var shop = ShopOf(a);
            if (shop != null) Homes.Remove(shop);
        }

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
