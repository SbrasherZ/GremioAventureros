using System;

namespace AdventurersGuild.Core
{
    public static class NeedsTuning
    {
        public const double Full = 100;
        public const double HungerPerHour = 4, ThirstPerHour = 6; // per game hour (Guild.HourSeconds)
        public const double EatBelow = 50, DrinkBelow = 50;
        public const double BreadRestores = 40, WaterRestores = 45;
        public const int BreadPrice = 30, WaterPrice = 10; // copper
        public const int CarryBread = 3, CarryWater = 3;
        public const int BuyBelow = 2; // restock when carrying fewer than this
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
            foreach (var a in Adventurers)
            {
                AdvanceNeed(a, ref a.Hunger, ref a.Bread, hungerLoss, NeedsTuning.EatBelow, NeedsTuning.BreadRestores, "come pan", "pasa hambre");
                AdvanceNeed(a, ref a.Thirst, ref a.Water, thirstLoss, NeedsTuning.DrinkBelow, NeedsTuning.WaterRestores, "bebe agua", "pasa sed");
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

        // Unlimited stock at the reception: restocks below BuyBelow up to CarryBread / CarryWater, as far as Copper pays.
        public (int bread, int water, int spent) BuyProvisions(Adventurer a)
        {
            if (a == null) return (0, 0, 0);
            int bread = BuyProvision(ref a.Bread, NeedsTuning.BuyBelow, NeedsTuning.CarryBread, NeedsTuning.BreadPrice, ref a.Copper);
            int water = BuyProvision(ref a.Water, NeedsTuning.BuyBelow, NeedsTuning.CarryWater, NeedsTuning.WaterPrice, ref a.Copper);
            int spent = bread * NeedsTuning.BreadPrice + water * NeedsTuning.WaterPrice;
            if (spent > 0)
            {
                Copper += spent;
                ShopIncomeToday += spent;
                a.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            }
            return (bread, water, spent);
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
