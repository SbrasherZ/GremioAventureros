using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    public enum Trade { Apothecary, Tanner, Smith, Food, Tailor }

    public sealed class CraftRecipe
    {
        public readonly Trade Trade;
        public readonly string ProductId;
        public readonly Rarity? WeaponRarity;
        public readonly IReadOnlyList<(string resourceId, int units)> Inputs;

        public CraftRecipe(Trade trade, string productId, params (string resourceId, int units)[] inputs)
            : this(trade, productId, null, inputs) { }

        public CraftRecipe(Trade trade, Rarity weaponRarity, params (string resourceId, int units)[] inputs)
            : this(trade, null, weaponRarity, inputs) { }

        CraftRecipe(Trade trade, string productId, Rarity? weaponRarity, (string resourceId, int units)[] inputs)
        {
            Trade = trade;
            ProductId = productId;
            WeaponRarity = weaponRarity;
            Inputs = Array.AsReadOnly(inputs);
        }
    }

    public readonly struct SmeltResult
    {
        public readonly string IngotId;
        public readonly int Ingots;
        public readonly int OreLeft;

        public SmeltResult(string ingotId, int ingots, int oreLeft)
        {
            IngotId = ingotId;
            Ingots = ingots;
            OreLeft = oreLeft;
        }
    }

    public readonly struct SmeltOutcome
    {
        public readonly string OreId;
        public readonly string IngotId;
        public readonly int OreUsed;
        public readonly int Ingots;
        public readonly int OreLeft;

        public bool Smelted => Ingots > 0;

        public SmeltOutcome(string oreId, string ingotId, int oreUsed, int ingots, int oreLeft)
        {
            OreId = oreId;
            IngotId = ingotId;
            OreUsed = oreUsed;
            Ingots = ingots;
            OreLeft = oreLeft;
        }
    }

    // Pure ore-smelting rules (NPC smiths keep using raw ore and lingote_viejo as before).
    public static class Crafting
    {
        public const int OrePerIngot = 5;
        public const string CopperOreId = "mineral_cobre";
        public const string IronOreId = "mineral_hierro";
        public const string CopperIngotId = "lingote_cobre";
        public const string IronIngotId = "lingote_hierro";

        public static readonly string[] SmeltableOres = { CopperOreId, IronOreId };
        public const int CraftArrowsPerWood = 5; // wooden arrows, or wooden bolts, out of one plank; iron and steel are not made yet

        // Turns up to `planks` of woodId in a resource dictionary into wooden arrows or bolts (ammoId). No trade is asked for.
        // Returns how many were made: 0 for anything but the wooden ammunition, or with no wood.
        public static int FletchFrom(Dictionary<string, int> stock, string woodId, string ammoId, int planks)
        {
            if (stock == null || planks <= 0 || !(Ammo.KindOf(ammoId) is AmmoKind kind) || Ammo.Ids(kind)[0] != ammoId) return 0;
            int used = Math.Min(planks, stock.TryGetValue(woodId, out int wood) ? wood : 0);
            if (used <= 0) return 0;
            if (wood > used) stock[woodId] = wood - used;
            else stock.Remove(woodId);
            int made = used * CraftArrowsPerWood;
            stock[ammoId] = (stock.TryGetValue(ammoId, out int had) ? had : 0) + made;
            return made;
        }

        public static string IngotForOre(string oreId) => oreId switch
        {
            CopperOreId => CopperIngotId,
            IronOreId => IronIngotId,
            _ => null,
        };

        public static SmeltResult Smelt(string oreId, int oreUnits)
        {
            int available = oreUnits > 0 ? oreUnits : 0;
            string ingotId = IngotForOre(oreId);
            if (ingotId == null || available < OrePerIngot)
                return new SmeltResult(ingotId, 0, available);
            return new SmeltResult(ingotId, available / OrePerIngot, available % OrePerIngot);
        }

        // Smelts all full batches of oreId inside a resource dictionary (such as Guild.Stock) into ingots, keeping the remainder.
        public static SmeltOutcome SmeltFrom(Dictionary<string, int> stock, string oreId)
        {
            if (stock == null || string.IsNullOrEmpty(oreId))
                return new SmeltOutcome(oreId, IngotForOre(oreId), 0, 0, 0);
            int available = stock.TryGetValue(oreId, out int units) && units > 0 ? units : 0;
            var result = Smelt(oreId, available);
            if (result.Ingots <= 0)
                return new SmeltOutcome(oreId, result.IngotId, 0, 0, available);

            int oreUsed = result.Ingots * OrePerIngot;
            if (result.OreLeft > 0) stock[oreId] = result.OreLeft;
            else stock.Remove(oreId);
            stock[result.IngotId] = (stock.TryGetValue(result.IngotId, out int had) ? had : 0) + result.Ingots;
            return new SmeltOutcome(oreId, result.IngotId, oreUsed, result.Ingots, result.OreLeft);
        }
    }

    // Shop trades, crafting recipes, dawn production and NPC needs purchasing.
    public partial class Guild
    {
        public SmeltOutcome SmeltStock(string oreId) => Crafting.SmeltFrom(Stock, oreId);
        // Wooden arrows or bolts from the storeroom's planks; how many were made.
        public int FletchStock(string ammoId, int planks) => Crafting.FletchFrom(Stock, WoodId, ammoId, planks);
        public const string PotionId = "pocion_menor", AntidoteId = "antidoto", BigPackId = "mochila_grande";
        public const string ManaPotionId = "pocion_mana_menor", VigorPotionId = "pocion_vigor_menor";
        public const int CraftsPerDay = 3;
        public const double CraftMarkup = 1.5;
        public const int CarryPotions = 2;
        public const int BigPackBonus = 6;
        public const double AntidoteDeathFactor = 0.5;
        public const double RecycleShare = 0.15;
        public const int ScrapCapacity = 10;

        static readonly WeaponFamily[] AllWeaponFamilies = (WeaponFamily[])Enum.GetValues(typeof(WeaponFamily));
        static readonly (string id, int units)[] CommonMeltYield = { ("mineral_hierro", 1), ("carbon", 1) };
        static readonly (string id, int units)[] UncommonMeltYield = { ("mineral_hierro", 2), ("lingote_viejo", 1) };

        public static readonly CraftRecipe MinorPotionRecipe = new CraftRecipe(Trade.Apothecary, PotionId, ("hierbas", 2), ("gel_slime", 1));
        public static readonly CraftRecipe AntidoteRecipe = new CraftRecipe(Trade.Apothecary, AntidoteId, ("hierba_cienaga", 1), ("flor_lunar", 1));
        public static readonly CraftRecipe BigPackRecipe = new CraftRecipe(Trade.Tanner, BigPackId, ("piel_lobo", 2), ("seda_arana", 1));
        public static readonly CraftRecipe ForgeCommon = new CraftRecipe(Trade.Smith, Rarity.Common, ("mineral_hierro", 3), ("carbon", 2));
        public static readonly CraftRecipe ForgeUncommon = new CraftRecipe(Trade.Smith, Rarity.Uncommon, ("lingote_viejo", 4), ("colmillo_ogro", 2), ("carbon", 2));
        public static readonly CraftRecipe MinorManaPotionRecipe = new CraftRecipe(Trade.Apothecary, ManaPotionId, ("chispa_fatua", 1), ("hierbas", 1));
        public static readonly CraftRecipe MinorVigorPotionRecipe = new CraftRecipe(Trade.Apothecary, VigorPotionId, ("ala_murcielago", 2), ("hierbas", 1));
        public static readonly IReadOnlyList<CraftRecipe> Recipes = Array.AsReadOnly(new[] { MinorPotionRecipe, AntidoteRecipe, MinorManaPotionRecipe, MinorVigorPotionRecipe, BigPackRecipe, ForgeCommon, ForgeUncommon });

        public static Trade TradeOf(string ownerName) => (Trade)(SaveFormat.StableHash(ownerName) % 3);

        // An NPC opens the shop of its job; everyone else (the player's character too) keeps the trade of their name.
        public static Trade TradeOf(Adventurer owner) =>
            owner == null || IsPlayerViewerId(owner.ViewerId) ? TradeOf(owner?.Name) : owner.PrimaryMainJob switch
            {
                MainJob.Cook => Trade.Food,
                MainJob.Blacksmith => Trade.Smith,
                MainJob.Tanner => Trade.Tanner,
                MainJob.Tailor => Trade.Tailor,
                _ => TradeOf(owner.Name),
            };

        static bool IsOwnInput(Home shop, string id)
        {
            foreach (var r in Recipes)
                if (r.Trade == shop.Trade)
                    foreach (var (input, _) in r.Inputs)
                        if (input == id) return true;
            if (shop.Owner?.MainJobLevel(JobOf(shop.Trade)) > 0)
                foreach (var r in ArmourRecipes)
                    if (r.Job == JobOf(shop.Trade) && r.Uses(id)) return true;
            return false;
        }

        public static int PackCapacityOf(Adventurer a) => PackCapacity + (a != null && a.BigPack ? BigPackBonus : 0);

        static (string id, int units)[] MeltYield(Rarity rarity) => rarity switch
        {
            Rarity.Common => CommonMeltYield,
            Rarity.Uncommon => UncommonMeltYield,
            _ => null,
        };

        // At dawn, before crafting, each smith melts its Scrap into ShopStock up to ShopStockCap.
        void MeltAtSmiths(Dawn dawn)
        {
            foreach (var h in Homes)
            {
                if (!h.IsShop || h.Trade != Trade.Smith || h.Owner == null || h.Scrap.Count == 0) continue;
                int stockTotal = h.ShopStock.Values.Sum();
                for (int i = 0; i < h.Scrap.Count; )
                {
                    var yield = MeltYield(h.Scrap[i].Rarity);
                    if (yield == null) { i++; continue; }
                    int yieldUnits = 0;
                    foreach (var (_, units) in yield) yieldUnits += units;
                    if (stockTotal + yieldUnits > ShopStockCap) { i++; continue; }
                    // Gems and their passives come back here once weapons carry gems.
                    foreach (var (id, units) in yield) Add(h.ShopStock, id, units);
                    stockTotal += yieldUnits;
                    h.Scrap.RemoveAt(i);
                    dawn.Recycled++;
                }
            }
        }

        // Common or Uncommon leftovers may be bought by a smith (owner's own first) at RecycleShare of Value for melting.
        bool TryRecycleWeapon(Adventurer seller, Weapon w)
        {
            if (seller == null || w == null || (w.Rarity != Rarity.Common && w.Rarity != Rarity.Uncommon)) return false;
            int pay = (int)Math.Round(w.Value * RecycleShare, MidpointRounding.AwayFromZero);
            bool TryTakeScrap(Home smith)
            {
                if (smith == null || !smith.IsShop || smith.Trade != Trade.Smith || smith.Owner == null) return false;
                if (smith.Scrap.Count >= ScrapCapacity || smith.Owner.Copper < pay) return false;
                smith.Owner.Copper -= pay;
                seller.Copper += pay;
                smith.Scrap.Add(w);
                return true;
            }
            var ownShop = ShopOf(seller);
            if (TryTakeScrap(ownShop)) return true;
            foreach (var h in Homes)
                if (h != ownShop && TryTakeScrap(h)) return true;
            return false;
        }

        // At dawn, each shop crafts up to CraftsPerDay products of its trade (cheapest recipe first, round robin),
        // pulling inputs from ShopStock and buying missing ones from the guild's Stock at DefaultStallPrice if the owner can comfortably pay.
        void CraftAtShops(Dawn dawn, Random rng)
        {
            foreach (var h in Homes)
            {
                if (!h.IsShop || h.Owner == null) continue;
                var recipes = RecipesFor(h.Trade);
                if (recipes.Count == 0) continue;
                int start = 0;
                for (int step = 0; step < CraftsPerDay; step++)
                {
                    bool craftedOne = false;
                    for (int offset = 0; offset < recipes.Count; offset++)
                    {
                        int idx = (start + offset) % recipes.Count;
                        if (!TryCraft(h, recipes[idx], rng)) continue;
                        dawn.Crafted++;
                        start = (idx + 1) % recipes.Count;
                        craftedOne = true;
                        break;
                    }
                    if (!craftedOne) break;
                }
            }
        }

        List<CraftRecipe> RecipesFor(Trade trade)
        {
            var list = new List<CraftRecipe>();
            foreach (var r in Recipes)
                if (r.Trade == trade) list.Add(r);
            if (list.Count <= 1) return list;
            int CostOf(CraftRecipe r)
            {
                int sum = 0;
                foreach (var (id, units) in r.Inputs)
                    sum += (Story?.FindResource(id)?.Price ?? 0) * units;
                return sum;
            }
            list.Sort((a, b) =>
            {
                int cmp = CostOf(a).CompareTo(CostOf(b));
                if (cmp != 0) return cmp;
                cmp = string.CompareOrdinal(a.ProductId, b.ProductId);
                return cmp != 0 ? cmp : Nullable.Compare(a.WeaponRarity, b.WeaponRarity);
            });
            return list;
        }

        bool TryCraft(Home shop, CraftRecipe recipe, Random rng)
        {
            if (shop?.Owner == null) return false;
            if (recipe.WeaponRarity != null)
            {
                if (rng == null || shop.Weapons.Count >= ShopDepositWeapons) return false;
            }
            else if (Story?.FindResource(recipe.ProductId) == null) return false;

            if (!(SuppliesFor(shop, recipe.Inputs) is ShopSupplies supplies)) return false;
            if (recipe.WeaponRarity == null && shop.ShopStock.Values.Sum() - supplies.FromDeposit + 1 > ShopStockCap) return false;
            TakeSupplies(shop, supplies);
            if (recipe.WeaponRarity is Rarity weaponRarity)
            {
                var family = AllWeaponFamilies[rng.Next(AllWeaponFamilies.Length)];
                shop.Weapons.Add(WeaponGenerator.Generate(family, rng.Next(), rng.Next(), weaponRarity));
            }
            else
                Add(shop.ShopStock, recipe.ProductId, 1);
            return true;
        }

        // Where a shop takes the materials of one product from, and what it owes the guild for its part.
        sealed class ShopSupplies
        {
            public readonly List<(string id, int fromDeposit, int fromGuild)> Plan = new List<(string, int, int)>();
            public int FromDeposit, BuyCost;
        }

        // The deposit first, the guild's Stock at DefaultStallPrice for the rest. Null: missing, or the owner cannot comfortably pay.
        ShopSupplies SuppliesFor(Home shop, IReadOnlyList<(string resourceId, int units)> inputs)
        {
            var s = new ShopSupplies();
            foreach (var (id, need) in inputs)
            {
                var inputRes = Story?.FindResource(id);
                if (inputRes == null) return null;
                int inDeposit = shop.ShopStock.TryGetValue(id, out int d) ? d : 0;
                int fromDeposit = Math.Min(need, inDeposit);
                int missing = need - fromDeposit;
                if (missing > 0)
                {
                    int inGuild = Stock.TryGetValue(id, out int g) ? g : 0;
                    if (inGuild < missing) return null;
                    s.BuyCost += missing * Kingdoms.ApplySalePrice(Kingdom, DefaultStallPrice(inputRes));
                }
                s.FromDeposit += fromDeposit;
                s.Plan.Add((id, fromDeposit, missing));
            }
            return s.BuyCost > 0 && (shop.Owner.Copper < s.BuyCost || !CanComfortablyPay(shop.Owner, s.BuyCost)) ? null : s;
        }

        void TakeSupplies(Home shop, ShopSupplies s)
        {
            foreach (var (id, fromDeposit, fromGuild) in s.Plan)
            {
                if (fromDeposit > 0) Take(shop.ShopStock, id, fromDeposit);
                if (fromGuild > 0) Take(Stock, id, fromGuild);
            }
            if (s.BuyCost <= 0) return;
            shop.Owner.Copper -= s.BuyCost;
            Copper += s.BuyCost;
            ShopIncomeToday += s.BuyCost;
        }

        // Buys needed crafted goods from other adventurers' shop sale lists at ShopSellPrice when the buyer can comfortably pay.
        // Returns a short Spanish note or null.
        public string BuyNeeds(Adventurer buyer)
        {
            if (buyer == null) return null;
            int spent = 0;
            int potions = 0, antidotes = 0, bigPacks = 0;

            bool TryBuyOne(string id)
            {
                if (!(Story?.FindResource(id) is Resource r)) return false;
                int basePrice = ShopSellPrice(r);
                if (basePrice <= 0) return false;
                foreach (var h in Homes)
                {
                    if (!h.IsShop || h.Owner == null || h.Owner == buyer) continue;
                    if (!h.ShopForSale.TryGetValue(id, out int avail) || avail <= 0) continue;
                    int price = h.Owner == PlayerAdventurer ? Kingdoms.ApplySalePrice(Kingdom, basePrice) : basePrice;
                    if (price <= 0 || buyer.Copper < price || !CanComfortablyPay(buyer, price)) continue;
                    buyer.Copper -= price;
                    h.Owner.Copper += price;
                    Take(h.ShopForSale, id, 1);
                    spent += price;
                    buyer.Memories.Add(MemoryKind.Purchase, h.Owner.Name, null, Day, Feeling.Joy, MemoryWeights.Purchase);
                    return true;
                }
                return false;
            }

            while (buyer.Potions < CarryPotions && TryBuyOne(PotionId))
            {
                buyer.Potions++;
                potions++;
            }
            if (buyer.Antidotes < 1 && buyer.Rank > Rank.F && TryBuyOne(AntidoteId))
            {
                buyer.Antidotes++;
                antidotes++;
            }
            if (!buyer.BigPack && TryBuyOne(BigPackId))
            {
                buyer.BigPack = true;
                bigPacks++;
            }

            if (spent == 0) return null;
            var parts = new List<string>();
            void AddPart(int count, string id)
            {
                if (count <= 0) return;
                var r = Story?.FindResource(id);
                string name = r != null ? (count == 1 ? r.Unit : r.Units) : id;
                parts.Add($"{count} {name}");
            }
            AddPart(potions, PotionId);
            AddPart(antidotes, AntidoteId);
            AddPart(bigPacks, BigPackId);
            string bought = parts.Count <= 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " y " + parts[parts.Count - 1];
            return $"{buyer.ShownName} compró {bought} por {Currency.Format(spent)}";
        }
    }
}
