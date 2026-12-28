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
        Appraiser,
    }

    public enum ShowcaseTab { Resources, Books, Utensils }

    public static class ShowcaseTuning
    {
        public const int MainJobCount = 8;
        public const string AppraiserBookId = "libro_tasador";
        public const int MaxMainJobLevel = 100;
        public const int BookPrice = 200;
        public const int CanteenPrice = 40;
        public const int CanteenCarry = 3;
        public const int TorchPrice = 12;
        public const float TorchBurnSeconds = 240f;
        public const int AxePrice = 60;
        public const int RodPrice = 50;   // fishing rod (cana_pescar)
        public const int BaitPrice = 2;   // worms (lombrices), each
        public const int ResourceCrownMarkup = 25;
        public const int ResourcePriceFactor = 2;
        public const int CookWishPercent = 25, CraftWishPercent = 15; // of the NPCs: the cook's book; each of the smith's, tanner's, tailor's and alchemist's
        public const int NpcBookComfort = 2;
        public const string CookBookId = "libro_cocinero", SmithBookId = "libro_herrero", TannerBookId = "libro_curtidor", TailorBookId = "libro_sastre", AlchemistBookId = "libro_alquimista";
        public const string CanteenId = "cantimplora"; // empty
        public const string FullCanteenId = "cantimplora_llena"; // Goods "agua": never sold, listed or looted
        public const string TorchId = "antorcha"; // equippable in OffHand, throwable to floor, finite burn duration
        public const string AxeId = "hacha_lenador"; // woodcutter's axe: felling a tree needs one in the backpack
        public const string RodId = "cana_pescar", BaitId = "lombrices"; // fishing on an outing needs both in the backpack
        public const string GoodsBook = "libro";
        public const string GoodsUtensil = "utensilio";
    }

    // What the guild shop and the Crown trade in, its prices, and principal jobs. The goods themselves: ShopShelves.cs.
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
            return r == null ? 0 : ShopTuning.Wholesale(ListPrice(r));
        }

        // Before the kingdom's sale rate.
        int ListPrice(Resource r) => Ammo.IsAmmo(r.Id) ? r.Price
            : IsBook(r) ? ShowcaseTuning.BookPrice
            : IsUtensil(r) ? r.Id switch
            {
                ShowcaseTuning.TorchId => ShowcaseTuning.TorchPrice,
                ShowcaseTuning.AxeId => ShowcaseTuning.AxePrice,
                ShowcaseTuning.RodId => ShowcaseTuning.RodPrice,
                ShowcaseTuning.BaitId => ShowcaseTuning.BaitPrice,
                _ => ShowcaseTuning.CanteenPrice,
            }
            : Math.Max(1, PriceToday(r) * (100 + ShowcaseTuning.ResourceCrownMarkup) / 100) * ShowcaseTuning.ResourcePriceFactor;

        public int ShowcasePrice(Resource r)
        {
            int crownCost = ShowcaseCrownCost(r);
            if (crownCost <= 0) return 0;
            if (Ammo.IsAmmo(r.Id)) return Math.Max(crownCost, r.Price); // the approved unit price, the same in every kingdom
            return Math.Max(crownCost, Kingdoms.ApplySalePrice(Kingdom, ListPrice(r)));
        }

        public bool PlayerHasAxe => PlayerGear.CountResource(ShowcaseTuning.AxeId) > 0;

        // Unit price the current player pays at the counter: the sale price for an adventurer; the Boss, no more than the Crown's cost.
        public int ShowcasePlayerPrice(Resource r) => AdventurerMode ? ShopPrice(r) : Math.Min(ShopPrice(r), ShowcaseCrownCost(r));

        // What a customer pays for a unit: the price the Boss set, or the list price.
        public int ShopPrice(Resource r) =>
            r == null ? 0 : ListingPrice(r.Id) is int set && set > 0 ? Kingdoms.ApplySalePrice(Kingdom, set) : ShowcasePrice(r);

        // Buys units from the counter's slots into PlayerGear, with the player's own money. All or nothing. The till keeps it all,
        // but for what the Crown supplies in adventurer mode (CrownRunsShop).
        public bool BuyFromShowcase(Resource resource, int units)
        {
            if (resource == null || units <= 0 || CanSell(resource.Id, units) < units) return false;
            if (OnShelf(resource.Id) < units && !IsSoldInShowcase(resource)) return false;
            if (resource.Id == ShowcaseTuning.CanteenId && PlayerCanteens() + units > ShowcaseTuning.CanteenCarry)
                return false;
            if (PlayerGear.RoomFor(resource.Id) < units) return false;

            if (AdventurerMode && !GuildShopOpen) return false;
            int unitPrice = ShowcasePlayerPrice(resource);
            long total = (long)unitPrice * units;
            if (unitPrice <= 0 || total > int.MaxValue || PlayerCopper < total) return false;
            int fromShelf = Math.Min(units, OnShelf(resource.Id));
            int margin = (int)(total - (long)ShowcaseCrownCost(resource) * (units - fromShelf));
            if (PlayerGear.AddResource(resource.Id, units, resource.Rarity) != units) return false;
            if (fromShelf > 0) Take(ShelfUnits, resource.Id, fromShelf);
            PlayerCopper -= (int)total;
            Copper += margin;
            ShopIncomeToday += margin;
            return true;
        }

        public bool BuyFromShowcase(string resourceId, int units) =>
            BuyFromShowcase(Story?.FindResource(resourceId), units);

        public static MainJob? JobForBook(string resourceId) => resourceId switch
        {
            ShowcaseTuning.CookBookId => MainJob.Cook,
            ShowcaseTuning.SmithBookId => MainJob.Blacksmith,
            ShowcaseTuning.TannerBookId => MainJob.Tanner,
            ShowcaseTuning.TailorBookId => MainJob.Tailor,
            ShowcaseTuning.AlchemistBookId => MainJob.Alchemist,
            ShowcaseTuning.AppraiserBookId => MainJob.Appraiser,
            _ => null,
        };

        static readonly string[] CraftBooks = { ShowcaseTuning.SmithBookId, ShowcaseTuning.TannerBookId, ShowcaseTuning.TailorBookId, ShowcaseTuning.AlchemistBookId };

        // The beginner book an NPC would buy: the cook's by wish; a shopkeeper's, its trade's; otherwise a crafter's by wish. Null: none.
        public string WantedBook(Adventurer a)
        {
            if (a == null) return null;
            if (WantsCookBook(a)) return ShowcaseTuning.CookBookId;
            if (ShopOf(a) is Home shop) return Array.Find(CraftBooks, b => JobForBook(b) == JobOf(shop.Trade));
            int wish = (SaveFormat.StableHash(a.Name) % 100 - ShowcaseTuning.CookWishPercent) / ShowcaseTuning.CraftWishPercent;
            if (wish == 4) return ShowcaseTuning.AlchemistBookId; // 85..99 -> 15% alchemist wish, leaving 70..84 without a book
            return wish < 3 ? CraftBooks[wish] : null;
        }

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
            Math.Max(ShopTuning.Wholesale(ShowcaseTuning.BookPrice), Kingdoms.ApplySalePrice(Kingdom, ShowcaseTuning.BookPrice));

        // Eligible NPCs with no principal job buy their beginner book (WantedBook) at the guild counter when open and they can comfortably afford it.
        public bool TryBuyJobBook(Adventurer adventurer) => TryBuyJobBook(adventurer, out _);

        public bool TryBuyJobBook(Adventurer adventurer, out int price)
        {
            price = 0;
            if (!BuysByItself || !(BookDeal(adventurer) is TradeOffer deal)) return false;
            CompletePurchase(deal);
            price = deal.Price;
            return true;
        }

        // An NPC (a viewer's too) with no canteen at all buys an empty one at the guild counter when open and it can pay.
        public bool TryBuyCanteen(Adventurer adventurer) => TryBuyCanteen(adventurer, out _);

        public bool TryBuyCanteen(Adventurer adventurer, out int price)
        {
            price = 0;
            if (!BuysByItself || !(CanteenDeal(adventurer) is TradeOffer deal)) return false;
            CompletePurchase(deal);
            price = deal.Price;
            return true;
        }

        // Experienced NPCs stock up to CanteenCarry canteens when they can comfortably pay.
        public bool TryBuySpareCanteen(Adventurer adventurer, out int price)
        {
            price = 0;
            if (!BuysByItself || !(SpareCanteenDeal(adventurer) is TradeOffer deal)) return false;
            CompletePurchase(deal);
            price = deal.Price;
            return true;
        }

        public bool TryBuyTorch(Adventurer adventurer) => TryBuyTorch(adventurer, out _);

        public bool TryBuyTorch(Adventurer adventurer, out int price)
        {
            price = 0;
            if (!BuysByItself || !(TorchDeal(adventurer) is TradeOffer deal)) return false;
            CompletePurchase(deal);
            price = deal.Price;
            return true;
        }
    }
}
