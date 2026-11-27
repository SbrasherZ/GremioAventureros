using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Principal jobs unlocked by reading beginner job books; saved by enum index (append only).
    // Level 0 means locked; reading the beginner book sets level 1.
    public enum MainJob
    {
        Blacksmith,
        Tanner,
        Tailor,
        Cook,
        Carpenter,
        Alchemist,
        Builder,
    }

    public enum ShowcaseTab { Resources, Books, Utensils }

    public static class ShowcaseTuning
    {
        public const int MainJobCount = 7;
        public const int MaxMainJobLevel = 100;
        public const int BookCrownCost = 100;
        public const int BookPrice = 200;
        public const int CanteenCrownCost = 20;
        public const int CanteenPrice = 40;
        public const int CanteenCarry = 3;
        public const int ResourceCrownMarkup = 25;
        public const int ResourcePriceFactor = 2;
        public const int CookWishPercent = 25;
        public const int NpcBookComfort = 2;
        public const string CookBookId = "libro_cocinero";
        public const string CanteenId = "cantimplora"; // empty
        public const string FullCanteenId = "cantimplora_llena"; // Goods "agua": never sold, listed or looted
        public const string GoodsBook = "libro";
        public const string GoodsUtensil = "utensilio";
    }

    // The guild's permanent Shop Counter showcase (infinite Crown goods) and principal jobs.
    public partial class Guild
    {
        internal readonly int[] playerMainJobs = new int[ShowcaseTuning.MainJobCount]; // per MainJob for the Boss (in adventurer mode, PlayerAdventurer holds it); internal: SaveFormat reads and restores it
        internal readonly int[] playerMainJobExperience = new int[ShowcaseTuning.MainJobCount]; // per MainJob experience for the Boss (0 while locked); internal: SaveFormat reads and restores it

        public int BossMainJobLevel(MainJob job)
        {
            int index = (int)job;
            return index >= 0 && index < playerMainJobs.Length ? playerMainJobs[index] : 0;
        }

        public int BossMainJobExperience(MainJob job)
        {
            int index = (int)job;
            return index >= 0 && index < playerMainJobExperience.Length && playerMainJobs[index] > 0 ? playerMainJobExperience[index] : 0;
        }

        public int PlayerMainJobLevel(MainJob job) => PlayerAdventurer?.MainJobLevel(job) ?? BossMainJobLevel(job);

        public int PlayerMainJobExperience(MainJob job) => PlayerAdventurer?.MainJobExperience(job) ?? BossMainJobExperience(job);

        public int GainPlayerMainJobExperience(MainJob job, int amount)
        {
            if (PlayerAdventurer is Adventurer me) return me.GainMainJobExperience(job, amount);
            int index = (int)job;
            if (amount <= 0 || index < 0 || index >= playerMainJobs.Length || playerMainJobs[index] <= 0) return 0;
            int before = playerMainJobs[index];
            long next = (long)playerMainJobExperience[index] + amount;
            int maxXp = GatheringRules.MaxExperience;
            playerMainJobExperience[index] = next >= maxXp ? maxXp : (int)next;
            playerMainJobs[index] = GatheringRules.LevelFromExperience(playerMainJobExperience[index]);
            return playerMainJobs[index] - before;
        }

        public void SetBossMainJobLevel(MainJob job, int level)
        {
            int index = (int)job;
            if (index < 0 || index >= playerMainJobs.Length) return;
            int clamped = Math.Clamp(level, 0, ShowcaseTuning.MaxMainJobLevel);
            playerMainJobs[index] = clamped;
            if (clamped == 0) playerMainJobExperience[index] = 0;
            else if (GatheringRules.LevelFromExperience(playerMainJobExperience[index]) != clamped)
                playerMainJobExperience[index] = GatheringRules.ExperienceForLevel(clamped);
        }

        public static bool IsGoods(Resource r) => r != null && !string.IsNullOrEmpty(r.Goods);

        public static bool IsBook(Resource r) => r != null && string.Equals(r.Goods, ShowcaseTuning.GoodsBook, StringComparison.Ordinal);

        public static bool IsUtensil(Resource r) => r != null && string.Equals(r.Goods, ShowcaseTuning.GoodsUtensil, StringComparison.Ordinal);

        public static ShowcaseTab? ShowcaseTabOf(Resource r)
        {
            if (r == null || string.IsNullOrEmpty(r.Id)) return null;
            if (IsBook(r)) return ShowcaseTab.Books;
            if (IsUtensil(r)) return ShowcaseTab.Utensils;
            if (!r.Crafted && string.IsNullOrEmpty(r.Goods)) return ShowcaseTab.Resources;
            return null;
        }

        public bool IsCrownOrdered(string resourceId) =>
            !string.IsNullOrEmpty(resourceId) && ActiveCrownOrder != null && ActiveCrownOrder.ResourceId == resourceId;

        public bool IsSoldInShowcase(Resource r)
        {
            var tab = ShowcaseTabOf(r);
            if (!tab.HasValue) return false;
            if (tab.Value == ShowcaseTab.Resources && IsCrownOrdered(r.Id)) return false;
            return true;
        }

        public List<Resource> ShowcaseItems(ShowcaseTab tab)
        {
            var list = new List<Resource>();
            if (Story?.Resources == null) return list;
            foreach (var r in Story.Resources)
            {
                if (ShowcaseTabOf(r) == tab && IsSoldInShowcase(r))
                    list.Add(r);
            }
            return list;
        }

        public int ShowcaseCrownCost(Resource r)
        {
            if (r == null) return 0;
            if (IsBook(r)) return ShowcaseTuning.BookCrownCost;
            if (IsUtensil(r)) return ShowcaseTuning.CanteenCrownCost;
            return Math.Max(1, PriceToday(r) * (100 + ShowcaseTuning.ResourceCrownMarkup) / 100);
        }

        public int ShowcasePrice(Resource r)
        {
            int crownCost = ShowcaseCrownCost(r);
            if (crownCost <= 0) return 0;
            int basePrice = IsBook(r) ? ShowcaseTuning.BookPrice
                : IsUtensil(r) ? ShowcaseTuning.CanteenPrice
                : crownCost * ShowcaseTuning.ResourcePriceFactor;
            return Math.Max(crownCost, Kingdoms.ApplySalePrice(Kingdom, basePrice));
        }

        // Unit price the current player pays at the counter (Crown cost for the Boss, sale price for an adventurer).
        public int ShowcasePlayerPrice(Resource r) => AdventurerMode ? ShowcasePrice(r) : ShowcaseCrownCost(r);

        // Buys units of a showcase item into PlayerGear. All or nothing.
        // Adventurer mode: needs GuildShopOpen, own Copper and backpack room; till receives (price - crownCost) and ShopIncomeToday adds that margin.
        // Boss mode: pays only crownCost from the till (never into the red).
        public bool BuyFromShowcase(Resource resource, int units)
        {
            if (resource == null || units <= 0 || !IsSoldInShowcase(resource)) return false;
            if (resource.Id == ShowcaseTuning.CanteenId && PlayerCanteens() + units > ShowcaseTuning.CanteenCarry)
                return false;
            if (PlayerGear.RoomFor(resource.Id) < units) return false;

            int unitCrown = ShowcaseCrownCost(resource);
            long totalCrownLong = (long)unitCrown * units;
            if (unitCrown <= 0 || totalCrownLong > int.MaxValue) return false;

            if (AdventurerMode)
            {
                var me = PlayerAdventurer;
                if (me == null || !GuildShopOpen) return false;
                int unitPrice = ShowcasePrice(resource);
                long totalPriceLong = (long)unitPrice * units;
                if (unitPrice <= 0 || totalPriceLong > int.MaxValue || me.Copper < totalPriceLong) return false;
                int totalPrice = (int)totalPriceLong;
                int margin = (int)(totalPriceLong - totalCrownLong);
                if (PlayerGear.AddResource(resource.Id, units, resource.Rarity) != units) return false;
                me.Copper -= totalPrice;
                Copper += margin;
                ShopIncomeToday += margin;
                return true;
            }
            else
            {
                int totalCrown = (int)totalCrownLong;
                if (Copper < totalCrown) return false;
                if (PlayerGear.AddResource(resource.Id, units, resource.Rarity) != units) return false;
                Copper -= totalCrown;
                return true;
            }
        }

        public bool BuyFromShowcase(string resourceId, int units) =>
            BuyFromShowcase(Story?.FindResource(resourceId), units);

        public static MainJob? JobForBook(string resourceId) =>
            resourceId == ShowcaseTuning.CookBookId ? MainJob.Cook : (MainJob?)null;

        // Reads a job book from the player's backpack to unlock that principal job at level 1.
        public bool ReadJobBook(string resourceId) => ReadJobBook(resourceId, out _);

        public bool ReadJobBook(string resourceId, out MainJob learned)
        {
            learned = default;
            var maybeJob = JobForBook(resourceId);
            if (!maybeJob.HasValue) return false;
            var job = maybeJob.Value;
            if (PlayerMainJobLevel(job) > 0) return false;
            if (!PlayerGear.RemoveResourceUnits(resourceId, 1)) return false;
            var me = PlayerAdventurer;
            if (me != null) me.SetMainJobLevel(job, 1);
            else SetBossMainJobLevel(job, 1);
            learned = job;
            return true;
        }

        public static bool WantsCookBook(Adventurer a) =>
            a != null && SaveFormat.StableHash(a.Name) % 100 < ShowcaseTuning.CookWishPercent;

        public int ShowcaseBookSalePrice() =>
            Math.Max(ShowcaseTuning.BookCrownCost, Kingdoms.ApplySalePrice(Kingdom, ShowcaseTuning.BookPrice));

        // Eligible NPCs with no principal job buy the beginner Cook book at the guild counter when open and they can comfortably afford it.
        public bool TryBuyJobBook(Adventurer adventurer) => TryBuyJobBook(adventurer, out _);

        public bool TryBuyJobBook(Adventurer adventurer, out int price)
        {
            price = 0;
            if (adventurer == null || IsChatViewer(adventurer) || adventurer == PlayerAdventurer) return false;
            if (!GuildShopOpen || adventurer.HasMainJob || !WantsCookBook(adventurer)) return false;
            int salePrice = ShowcaseBookSalePrice();
            if (adventurer.Copper < (long)salePrice * ShowcaseTuning.NpcBookComfort) return false;
            int margin = salePrice - ShowcaseTuning.BookCrownCost;
            adventurer.Copper -= salePrice;
            Copper += margin;
            ShopIncomeToday += margin;
            adventurer.SetMainJobLevel(MainJob.Cook, 1);
            adventurer.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            price = salePrice;
            return true;
        }

        // An NPC (a viewer's too) with no canteen at all buys an empty one at the guild counter when open and it can pay.
        public bool TryBuyCanteen(Adventurer adventurer) => TryBuyCanteen(adventurer, out _);

        public bool TryBuyCanteen(Adventurer adventurer, out int price)
        {
            price = 0;
            if (adventurer == null || adventurer == PlayerAdventurer) return false;
            if (!GuildShopOpen || adventurer.Water > 0 || adventurer.EmptyCanteens > 0) return false;
            int salePrice = ShowcasePrice(Story?.FindResource(ShowcaseTuning.CanteenId));
            if (salePrice <= 0 || adventurer.Copper < salePrice) return false;
            int margin = salePrice - ShowcaseTuning.CanteenCrownCost;
            adventurer.Copper -= salePrice;
            Copper += margin;
            ShopIncomeToday += margin;
            adventurer.EmptyCanteens++;
            adventurer.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            price = salePrice;
            return true;
        }
    }
}
