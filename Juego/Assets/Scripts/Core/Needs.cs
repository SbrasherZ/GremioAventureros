using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    public static class NeedsTuning
    {
        public const double Full = 100;
        public const double HungerPerHour = 4, ThirstPerHour = 6; // per game hour (Guild.HourSeconds)
        public const double EatBelow = 50, DrinkBelow = 50;
        public const double BreadRestores = 40, WaterRestores = 50;
        public const int BreadPrice = 30; // copper; hand-to-hand reference price, fixed (no kingdom modifier)
        public const int CarryBread = 3; // canteens: ShowcaseTuning.CanteenCarry
        public const int ArrivalCanteens = 1; // full canteens a newcomer brings
        public const int ArrivalBread = 2; // loaves a newcomer brings
        public const int BuyBelow = 2; // restock bread when carrying fewer than this
        public const double StarvingPower = 0.8;
        public const double SocialPerHour = 5;
        public const double ChatBelow = 60, ChatRestores = 50;
        public const double ChatMinSeconds = 10, ChatMaxSeconds = 15;
        public const double ChatLeaveTogetherChance = 0.3;
        public const double ChatRadius = 8; // metres
        public const double ChatLineSeconds = 3;
        public const double CookSeconds = 6; // seconds at a campfire to bake one loaf
        public const int CookXp = 10; // Cook main-job experience per loaf baked
        public const int WheatPerBread = 3;
        public const int CookKeepBread = 2; // loaves a cook keeps for itself before selling or stocking
        // Cooks look after the guild's bread: they buy more wheat at a time and bake more to sell (author, 2026-12-29).
        public const int CookStockBread = 12; // loaves a cook bakes up to
        public const int CookWheatBatch = 18; // wheat units an NPC cook buys at once
        public const int FarmWheat = 24; // wheat a cook comes home with from its own trip to the farms: what it did not gather it buys there
        // Food from outside: each member of a job's party may bring wheat from a farm (Place.Farm) or something to eat from elsewhere.
        public const int FarmWheatPercent = 60, FarmWheatMin = 3, FarmWheatMax = 6;
        public const int ForagePercent = 50, ForageMin = 1, ForageMax = 3;
        public const int KeepForaged = 4; // fruits and vegetables an NPC keeps to eat, all kinds together; the rest is sold
        public const int StartingNpcCooks = 2;
        public const int TargetCookPercent = 40; // share of non-player NPCs promoted to Cook as the roster grows (4 of 10)
        public const string WheatId = "trigo";
        public const string BreadId = "pan";
    }

    // Adventurer and Boss hunger, thirst, food buffs, social need, cooking and bread trade.
    public partial class Guild
    {
        public event Action<Adventurer, string> NeedsEvent;
        public double BossHunger = NeedsTuning.Full;
        public double BossThirst = NeedsTuning.Full;
        public readonly FoodBuffState BossFoodBuff = new FoodBuffState();

        // Fruits and vegetables an NPC eats raw, the most filling first; each restores what it does for the player (Consumables).
        public static readonly IReadOnlyList<string> ForagedFoods = Array.AsReadOnly(new[]
        {
            ForestLootTuning.AppleId, ForestLootTuning.PotatoId, ForestLootTuning.CarrotId, ForestLootTuning.CabbageId,
            ForestLootTuning.MushroomId, ForestLootTuning.BerryId,
        });

        // Units of a fruit or vegetable an NPC keeps out of a sale: KeepForaged of all kinds, the most filling first, and none
        // of what the Crown is asking for.
        int ForagedToKeep(Adventurer a, string id)
        {
            if (a == PlayerAdventurer || IsCrownOrdered(id)) return 0;
            int left = NeedsTuning.KeepForaged;
            foreach (var food in ForagedFoods)
            {
                int kept = IsCrownOrdered(food) || !a.Pack.TryGetValue(food, out int n) ? 0 : Math.Min(left, n);
                if (food == id) return kept;
                left -= kept;
            }
            return 0;
        }

        // Hungry and out of bread: an NPC eats what it gathered outside, never what the Crown is asking for.
        void EatForaged(Adventurer a)
        {
            bool ate = false;
            foreach (var id in ForagedFoods)
                while (a.Hunger < NeedsTuning.EatBelow && !IsCrownOrdered(id) && a.Pack.TryGetValue(id, out int n) && n > 0)
                {
                    Take(a.Pack, id, 1);
                    a.Hunger = Math.Min(NeedsTuning.Full, a.Hunger + Consumables.Find(id).Hunger);
                    ate = true;
                }
            if (ate) NeedsEvent?.Invoke(a, "come lo que juntó");
        }

        // An outing gives all its hours at once: they are lived one by one, so that nobody beside the well goes thirsty meanwhile.
        void AdvanceNeeds(double seconds)
        {
            for (; seconds >= HourSeconds; seconds -= HourSeconds)
            {
                AdvanceNeedsStep(HourSeconds);
                foreach (var a in Adventurers)
                    if (NeedsWellTrip(a)) FillCanteens(a);
            }
            AdvanceNeedsStep(seconds);
        }

        void AdvanceNeedsStep(double seconds)
        {
            if (seconds <= 0) return;
            double hours = seconds / HourSeconds;
            double hungerLoss = hours * NeedsTuning.HungerPerHour;
            double thirstLoss = hours * NeedsTuning.ThirstPerHour;
            double socialLoss = hours * NeedsTuning.SocialPerHour;
            BossHunger = Math.Max(0, BossHunger - hungerLoss);
            BossThirst = Math.Max(0, BossThirst - thirstLoss);
            BossFoodBuff.Tick((float)seconds);
            var player = PlayerAdventurer;
            foreach (var a in Adventurers)
            {
                a.FoodBuff.Tick((float)seconds);
                // The player's own character carries bread and canteens in the backpack, an NPC in its counters.
                int bread = a == player ? PlayerGear.CountResource(NeedsTuning.BreadId) : a.Bread;
                int hadBread = bread;
                AdvanceNeed(a, ref a.Hunger, ref bread, hungerLoss, NeedsTuning.EatBelow, NeedsTuning.BreadRestores, "come pan", "pasa hambre");
                if (bread < hadBread)
                {
                    if (a == player) PlayerGear.RemoveResourceUnits(NeedsTuning.BreadId, 1);
                    else a.Bread--;
                }
                if (a != player) EatForaged(a);
                int full = a == player ? PlayerGear.CountResource(ShowcaseTuning.FullCanteenId) : a.Water;
                int had = full;
                AdvanceNeed(a, ref a.Thirst, ref full, thirstLoss, NeedsTuning.DrinkBelow, NeedsTuning.WaterRestores, "bebe agua", "pasa sed");
                if (full < had) EmptyOneCanteen(a);
                a.Social = Math.Max(0, a.Social - socialLoss);
                NoteStarving(a);
            }
        }

        void AdvanceNeed(Adventurer a, ref double value, ref int stock, double loss, double threshold, double restores, string consumeText, string emptyText)
        {
            bool wasZero = value <= 0;
            value = Math.Max(0, value - loss);
            if (value < threshold && stock > 0)
            {
                stock--;
                value = Math.Min(NeedsTuning.Full, value + restores);
                NeedsEvent?.Invoke(a, consumeText);
            }
            else if (!wasZero && value <= 0)
            {
                NeedsEvent?.Invoke(a, emptyText);
            }
        }

        void EmptyOneCanteen(Adventurer a)
        {
            if (a != PlayerAdventurer)
            {
                a.Water--;
                a.EmptyCanteens++;
                return;
            }
            PlayerGear.RemoveResourceUnits(ShowcaseTuning.FullCanteenId, 1); // first, so a freed cell can take the empty one
            // A full backpack whose stack of full canteens survives has no cell for it: to the personal overflow, never lost.
            if (PlayerGear.AddResource(ShowcaseTuning.CanteenId, 1) == 0) PlayerStorage.AddResource(ShowcaseTuning.CanteenId, 1);
        }

        // Canteens in the player's backpack (the Boss's or the player's own character's), empty and full: the carry limit counts both.
        public int PlayerCanteens() =>
            PlayerGear.CountResource(ShowcaseTuning.CanteenId) + PlayerGear.CountResource(ShowcaseTuning.FullCanteenId);

        // A thirsty NPC with nothing left to drink and something to fill.
        public bool NeedsWellTrip(Adventurer a) =>
            a != null && a != PlayerAdventurer && a.Thirst < NeedsTuning.DrinkBelow && a.Water <= 0 && a.EmptyCanteens > 0;

        // At the well: every empty canteen becomes a full one; returns how many. null is the Boss (his backpack, like the player's).
        public int FillCanteens(Adventurer a)
        {
            if (a != null && a != PlayerAdventurer)
            {
                int carried = a.EmptyCanteens;
                a.Water += carried;
                a.EmptyCanteens = 0;
                return carried;
            }
            int empty = PlayerGear.CountResource(ShowcaseTuning.CanteenId);
            if (!PlayerGear.RemoveResourceUnits(ShowcaseTuning.CanteenId, empty)) return 0; // false with none
            PlayerGear.AddResource(ShowcaseTuning.FullCanteenId, empty); // fits: at least one cell has just been freed
            return empty;
        }

        // Starter provisions for a newcomer: full canteen(s) and ArrivalBread loaves.
        public void GiveArrivalKit(Adventurer a)
        {
            if (a == null) return;
            if (a == PlayerAdventurer)
            {
                PlayerGear.AddResource(ShowcaseTuning.FullCanteenId,
                    Math.Min(NeedsTuning.ArrivalCanteens, ShowcaseTuning.CanteenCarry - PlayerCanteens()));
                PlayerGear.AddResource(NeedsTuning.BreadId, NeedsTuning.ArrivalBread);
            }
            else
            {
                a.Water = NeedsTuning.ArrivalCanteens;
                a.Bread = NeedsTuning.ArrivalBread;
            }
        }

        bool IsPlayerCook(Adventurer a) => a == null || a == PlayerAdventurer;

        // Whether the adventurer (null = Boss) can bake one loaf right now: an NPC needs the Cook trade and wheat;
        // the player wheat and room (plain bread needs no book, only the other dishes do).
        public bool CanCook(Adventurer a)
        {
            if (IsPlayerCook(a))
            {
                if (PlayerGear.CountResource(NeedsTuning.WheatId) < NeedsTuning.WheatPerBread) return false;
                int room = PlayerGear.RoomFor(NeedsTuning.BreadId)
                    + PlayerGear.CountCellsFreedByRemoving(NeedsTuning.WheatId, NeedsTuning.WheatPerBread) * GearTuning.StackMax;
                return room >= 1;
            }
            return a.MainJobLevel(MainJob.Cook) > 0 && a.Wheat >= NeedsTuning.WheatPerBread;
        }

        // Bakes one loaf from WheatPerBread wheat and awards CookXp to MainJob.Cook. null is the Boss.
        public bool Cook(Adventurer a)
        {
            if (!CanCook(a)) return false;
            if (IsPlayerCook(a))
            {
                if (!PlayerGear.RemoveResourceUnits(NeedsTuning.WheatId, NeedsTuning.WheatPerBread)) return false;
                PlayerGear.AddResource(NeedsTuning.BreadId, 1);
                GainPlayerMainJobExperience(MainJob.Cook, NeedsTuning.CookXp);
                return true;
            }
            a.Wheat -= NeedsTuning.WheatPerBread;
            a.Bread++;
            a.GainMainJobExperience(MainJob.Cook, NeedsTuning.CookXp);
            return true;
        }

        // An NPC cook buys up to CookWheatBatch units of trigo at ShowcasePrice when the guild shop is open.
        public bool TryBuyWheat(Adventurer a) => TryBuyWheat(a, out _, out _);

        public bool TryBuyWheat(Adventurer a, out int bought, out int spent)
        {
            bought = 0;
            spent = 0;
            if (!BuysByItself || !(WheatDeal(a) is TradeOffer deal)) return false;
            CompletePurchase(deal);
            bought = deal.Items[0].units;
            spent = deal.Price;
            return true;
        }

        // Whether a cook out of wheat leaves for the farms: the counter has none, its purse does not reach, or nobody sold it to it
        // (turnedAway: it asked the Boss, who did not answer or said no, and there is no receptionist).
        public bool CookGoesForWheat(Adventurer a, bool turnedAway)
        {
            if (a == null || a.MainJobLevel(MainJob.Cook) <= 0 || a.Wheat >= NeedsTuning.WheatPerBread || !(Story?.FindResource(NeedsTuning.WheatId) is Resource wheat)) return false;
            int price = ShowcasePrice(wheat), lacking = NeedsTuning.WheatPerBread - a.Wheat;
            if (price <= 0) return false;
            return a.Copper < price * lacking || !AdventurerMode && (OnShelf(NeedsTuning.WheatId) < lacking || CounterApprovalNeeded && turnedAway);
        }

        // An NPC cook back from its own trip for wheat buys from the farmers, at ShowcasePrice, what it lacks to FarmWheat, as far
        // as its purse goes. The money goes to them, not to the till. Returns the units bought.
        public int BuyWheatAtFarm(Adventurer a, Mission trip, MissionResult result, out int spent)
        {
            spent = 0;
            if (a == null || a == PlayerAdventurer || a.MainJobLevel(MainJob.Cook) <= 0 || trip == null || !trip.Personal
                || trip.Gathers != NeedsTuning.WheatId || result != MissionResult.Success
                || !(Story?.FindResource(NeedsTuning.WheatId) is Resource wheat)) return 0;
            int price = ShowcasePrice(wheat);
            if (price <= 0) return 0;
            int units = Math.Min(NeedsTuning.FarmWheat - a.Wheat, Math.Max(0, a.Copper) / price);
            if (units <= 0) return 0;
            spent = units * price;
            a.Copper -= spent;
            a.Wheat += units;
            return units;
        }

        // Buys bread for an NPC whose Bread is below BuyBelow up to CarryBread: first hand to hand from cook NPCs in
        // sellersAround with bread above CookKeepBread, then from any shop selling pan. Money goes buyer -> seller (never the
        // till). Returns one entry per sale, empty when nothing was bought.
        public List<(Adventurer seller, int bought, int spent)> TryBuyBread(Adventurer buyer, IEnumerable<Adventurer> sellersAround)
        {
            var sales = new List<(Adventurer seller, int bought, int spent)>();
            if (buyer == null || buyer == PlayerAdventurer || buyer.Bread >= NeedsTuning.BuyBelow) return sales;

            void Buy(Adventurer seller, int available, int price, Action<int> take)
            {
                if (price <= 0) return; // a free or broken price would divide by zero
                int count = Math.Min(NeedsTuning.CarryBread - buyer.Bread, Math.Min(available, Math.Max(0, buyer.Copper) / price));
                if (count <= 0) return;
                int cost = count * price;
                take(count);
                buyer.Bread += count;
                buyer.Copper -= cost;
                seller.Copper += cost;
                buyer.Memories.Add(MemoryKind.Purchase, seller.Name, null, Day, Feeling.Joy, MemoryWeights.Purchase);
                sales.Add((seller, count, cost));
            }

            if (ShopOf(buyer) is Home own && own.ShopForSale.TryGetValue(NeedsTuning.BreadId, out int loaves)) // a cook eats from its own shop, for nothing
            {
                int mine = Math.Min(loaves, NeedsTuning.CookKeepBread - buyer.Bread);
                if (mine > 0)
                {
                    Take(own.ShopForSale, NeedsTuning.BreadId, mine);
                    buyer.Bread += mine;
                }
                if (buyer.Bread >= NeedsTuning.BuyBelow) return sales;
            }

            foreach (var cook in sellersAround ?? Enumerable.Empty<Adventurer>())
                if (cook != null && cook != buyer && cook != PlayerAdventurer && cook.MainJobLevel(MainJob.Cook) > 0)
                    Buy(cook, cook.Bread - NeedsTuning.CookKeepBread, NeedsTuning.BreadPrice, n => cook.Bread -= n);

            if (Story?.FindResource(NeedsTuning.BreadId) is Resource bread)
                foreach (var h in Homes)
                    if (h.IsShop && h.Owner != null && h.Owner != buyer && h.ShopForSale.TryGetValue(NeedsTuning.BreadId, out int stock))
                        Buy(h.Owner, stock, h.Owner == PlayerAdventurer ? Kingdoms.ApplySalePrice(Kingdom, ShopSellPrice(bread)) : ShopSellPrice(bread),
                            n => Take(h.ShopForSale, NeedsTuning.BreadId, n));
            return sales;
        }

        // The player sells one loaf from PlayerGear hand to hand to an NPC, for their own purse.
        public bool PlayerOffersBread(Adventurer npc)
        {
            if (npc == null || npc == PlayerAdventurer) return false;
            if (PlayerGear.CountResource(NeedsTuning.BreadId) < 1) return false;
            if (npc.Bread >= NeedsTuning.CarryBread || npc.Copper < NeedsTuning.BreadPrice) return false;
            if (!PlayerGear.RemoveResourceUnits(NeedsTuning.BreadId, 1)) return false;
            npc.Bread++;
            npc.Copper -= NeedsTuning.BreadPrice;
            PlayerCopper += NeedsTuning.BreadPrice;
            npc.Memories.Add(MemoryKind.Purchase, PlayerAdventurer?.Name ?? Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            return true;
        }

        // Adventurer mode only: the player buys one spare loaf hand to hand from an NPC cook.
        public bool PlayerAsksBread(Adventurer cook)
        {
            var me = PlayerAdventurer;
            if (me == null || cook == null || cook == me) return false;
            if (cook.MainJobLevel(MainJob.Cook) <= 0 || cook.Bread <= NeedsTuning.CookKeepBread) return false;
            if (me.Copper < NeedsTuning.BreadPrice || PlayerGear.RoomFor(NeedsTuning.BreadId) < 1) return false;
            if (PlayerGear.AddResource(NeedsTuning.BreadId, 1) < 1) return false;
            cook.Bread--;
            me.Copper -= NeedsTuning.BreadPrice;
            cook.Copper += NeedsTuning.BreadPrice;
            me.Memories.Add(MemoryKind.Purchase, cook.Name, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            return true;
        }

        // Moves spare bread above CookKeepBread from a cook into its Trade.Food shop's ShopForSale up to ShopSaleUnits in total.
        public void StockFoodShop(Adventurer cook)
        {
            if (cook == null) return;
            var shop = ShopOf(cook);
            if (shop == null || shop.Trade != Trade.Food) return;
            int spare = cook.Bread - NeedsTuning.CookKeepBread;
            if (spare <= 0) return;
            int room = ShopSaleUnits - shop.ShopForSale.Values.Sum();
            if (room <= 0) return;
            int move = Math.Min(spare, room);
            cook.Bread -= move;
            Add(shop.ShopForSale, NeedsTuning.BreadId, move);
        }

        public static int TargetNpcCooks(int nonPlayerNpcs) =>
            Math.Max(NeedsTuning.StartingNpcCooks, (Math.Max(0, nonPlayerNpcs) * NeedsTuning.TargetCookPercent) / 100);

        // Ensures at least TargetNpcCooks non-viewer, non-player NPCs know Cook (preferring WantsCookBook, never giving two main jobs).
        // Returns how many became cooks, adding them to promoted when given.
        public int EnsureNpcCooks(List<Adventurer> promoted = null)
        {
            int cooks = 0, eligiblePool = 0;
            foreach (var a in Adventurers)
            {
                if (a == null || a.ViewerId != null || a == PlayerAdventurer) continue;
                eligiblePool++;
                if (a.MainJobLevel(MainJob.Cook) > 0) cooks++;
            }
            int target = TargetNpcCooks(eligiblePool);
            int added = 0;
            while (cooks < target)
            {
                Adventurer pick = null;
                foreach (var a in Adventurers)
                {
                    if (a == null || a.ViewerId != null || a == PlayerAdventurer || a.HasMainJob) continue;
                    if (WantsCookBook(a)) { pick = a; break; }
                    pick ??= a;
                }
                if (pick == null) break;
                pick.SetMainJobLevel(MainJob.Cook, 1);
                promoted?.Add(pick);
                cooks++;
                added++;
            }
            return added;
        }
    }
}
