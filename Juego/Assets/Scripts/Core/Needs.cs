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
        public const Rarity BreadRarity = Rarity.Common, WaterRarity = Rarity.Common;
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
        public const int CookStockBread = 6; // loaves a cook bakes up to
        public const int CookWheatBatch = 9; // wheat units an NPC cook buys at once
        public const int StartingNpcCooks = 2;
        public const string WheatId = "trigo";
        public const string BreadId = "pan";
    }

    // Adventurer hunger, thirst, social need, cooking and bread trade.
    public partial class Guild
    {
        public event Action<Adventurer, string> NeedsEvent;

        void AdvanceNeeds(double seconds)
        {
            if (seconds <= 0) return;
            double hours = seconds / HourSeconds;
            double hungerLoss = hours * NeedsTuning.HungerPerHour;
            double thirstLoss = hours * NeedsTuning.ThirstPerHour;
            double socialLoss = hours * NeedsTuning.SocialPerHour;
            var player = PlayerAdventurer;
            foreach (var a in Adventurers)
            {
                // The player's own character carries bread and canteens in the backpack, an NPC in its counters.
                int bread = a == player ? PlayerGear.CountResource(NeedsTuning.BreadId) : a.Bread;
                int hadBread = bread;
                AdvanceNeed(a, ref a.Hunger, ref bread, hungerLoss, NeedsTuning.EatBelow, NeedsTuning.BreadRestores, "come pan", "pasa hambre");
                if (bread < hadBread)
                {
                    if (a == player) PlayerGear.RemoveResourceUnits(NeedsTuning.BreadId, 1);
                    else a.Bread--;
                }
                int full = a == player ? PlayerGear.CountResource(ShowcaseTuning.FullCanteenId) : a.Water;
                int had = full;
                AdvanceNeed(a, ref a.Thirst, ref full, thirstLoss, NeedsTuning.DrinkBelow, NeedsTuning.WaterRestores, "bebe agua", "pasa sed");
                if (full < had) EmptyOneCanteen(a);
                a.Social = Math.Max(0, a.Social - socialLoss);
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

        // Whether the adventurer (null = Boss) can bake one loaf right now: Cook level > 0, wheat, and backpack room for player/Boss.
        public bool CanCook(Adventurer a)
        {
            if (IsPlayerCook(a))
            {
                if (PlayerMainJobLevel(MainJob.Cook) <= 0) return false;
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
            if (a == null || a == PlayerAdventurer || a.MainJobLevel(MainJob.Cook) <= 0 || !GuildShopOpen) return false;
            var wheat = Story?.FindResource(NeedsTuning.WheatId);
            if (wheat == null) return false;
            int unitPrice = ShowcasePrice(wheat);
            int crownCost = ShowcaseCrownCost(wheat);
            if (unitPrice <= 0) return false;
            int count = Math.Min(NeedsTuning.CookWheatBatch, Math.Max(0, a.Copper) / unitPrice);
            if (count <= 0) return false;
            int total = count * unitPrice;
            int margin = Math.Max(0, unitPrice - crownCost) * count;
            a.Copper -= total;
            a.Wheat += count;
            Copper += margin;
            ShopIncomeToday += margin;
            a.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            bought = count;
            spent = total;
            return true;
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

        // The player sells one loaf from PlayerGear hand to hand to an NPC. Boss mode pays the till and ShopIncomeToday.
        public bool PlayerOffersBread(Adventurer npc)
        {
            if (npc == null || npc == PlayerAdventurer) return false;
            if (PlayerGear.CountResource(NeedsTuning.BreadId) < 1) return false;
            if (npc.Bread >= NeedsTuning.CarryBread || npc.Copper < NeedsTuning.BreadPrice) return false;
            if (!PlayerGear.RemoveResourceUnits(NeedsTuning.BreadId, 1)) return false;
            npc.Bread++;
            npc.Copper -= NeedsTuning.BreadPrice;
            if (PlayerAdventurer != null) PlayerAdventurer.Copper += NeedsTuning.BreadPrice;
            else
            {
                Copper += NeedsTuning.BreadPrice;
                ShopIncomeToday += NeedsTuning.BreadPrice;
            }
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

        // Ensures at least StartingNpcCooks non-viewer, non-player NPCs know Cook (preferring WantsCookBook, never giving two main jobs).
        // Returns how many became cooks, adding them to promoted when given.
        public int EnsureNpcCooks(List<Adventurer> promoted = null)
        {
            int cooks = 0;
            foreach (var a in Adventurers)
                if (a != null && a.ViewerId == null && a != PlayerAdventurer && a.MainJobLevel(MainJob.Cook) > 0)
                    cooks++;
            int added = 0;
            while (cooks < NeedsTuning.StartingNpcCooks)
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
