using System;

namespace AdventurersGuild.Core
{
    public static class NeedsTuning
    {
        public const double Full = 100;
        public const double HungerPerHour = 4, ThirstPerHour = 6; // per game hour (Guild.HourSeconds)
        public const double EatBelow = 50, DrinkBelow = 50;
        public const double BreadRestores = 40, WaterRestores = 50;
        public const int BreadPrice = 30; // copper
        public const int CarryBread = 3; // canteens: ShowcaseTuning.CanteenCarry
        public const int ArrivalCanteens = 1; // full canteens a newcomer brings
        public const int BuyBelow = 2; // restock bread when carrying fewer than this
        public const double StarvingPower = 0.8;
        public const Rarity BreadRarity = Rarity.Common, WaterRarity = Rarity.Common;
        public const double SocialPerHour = 5;
        public const double ChatBelow = 60, ChatRestores = 50;
        public const double ChatMinSeconds = 10, ChatMaxSeconds = 15;
        public const double ChatLeaveTogetherChance = 0.3;
        public const double ChatRadius = 8; // metres
        public const double ChatLineSeconds = 3;
    }

    // Adventurer hunger, thirst, social need and reception provisions.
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
                AdvanceNeed(a, ref a.Hunger, ref a.Bread, hungerLoss, NeedsTuning.EatBelow, NeedsTuning.BreadRestores, "come pan", "pasa hambre");
                // The player's own character carries its canteens in the backpack, an NPC in its counters.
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

        public void GiveArrivalCanteen(Adventurer a)
        {
            if (a == null) return;
            if (a == PlayerAdventurer)
                PlayerGear.AddResource(ShowcaseTuning.FullCanteenId,
                    Math.Min(NeedsTuning.ArrivalCanteens, ShowcaseTuning.CanteenCarry - PlayerCanteens()));
            else a.Water = NeedsTuning.ArrivalCanteens;
        }

        // Unlimited bread at the reception: restocks below BuyBelow up to CarryBread, as far as Copper pays.
        public (int bread, int spent) BuyProvisions(Adventurer a)
        {
            if (a == null) return (0, 0);
            int bread = BuyProvision(ref a.Bread, NeedsTuning.BuyBelow, NeedsTuning.CarryBread, NeedsTuning.BreadPrice, ref a.Copper);
            int spent = bread * NeedsTuning.BreadPrice;
            if (spent > 0)
            {
                Copper += spent;
                ShopIncomeToday += spent;
                a.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            }
            return (bread, spent);
        }

        static int BuyProvision(ref int stock, int buyBelow, int carryLimit, int price, ref int copper)
        {
            if (stock >= buyBelow) return 0;
            int count = Math.Min(carryLimit - stock, Math.Max(0, copper) / price);
            if (count <= 0) return 0;
            stock += count;
            copper -= count * price;
            return count;
        }
    }
}
