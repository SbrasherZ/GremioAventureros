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
        public const int AlchemistKeepPotions = CarryPotions;
        public const int AlchemistStockPotions = CarryPotions + 4;
        public const double BrewSeconds = 3.0;
        public const int BrewExperience = 15;
        public const int TargetAlchemistPercent = 15;
        public const int StartingNpcAlchemists = 1;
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
        public static readonly IReadOnlyList<CraftRecipe> AlchemistRecipes = Array.AsReadOnly(new[] { MinorPotionRecipe, AntidoteRecipe, MinorManaPotionRecipe, MinorVigorPotionRecipe });

        public static Trade TradeOf(string ownerName) => (Trade)(SaveFormat.StableHash(ownerName) % 3);

        // An NPC opens the shop of its job; everyone else (the player's character too) keeps the trade of their name.
        public static Trade TradeOf(Adventurer owner) =>
            owner == null || IsPlayerViewerId(owner.ViewerId) ? TradeOf(owner?.Name) : owner.PrimaryMainJob switch
            {
                MainJob.Cook => Trade.Food,
                MainJob.Blacksmith => Trade.Smith,
                MainJob.Tanner => Trade.Tanner,
                MainJob.Tailor => Trade.Tailor,
                MainJob.Alchemist => Trade.Apothecary,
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

            if (HoldsEnough(shop, recipe) || !(SuppliesFor(shop, recipe.Inputs) is ShopSupplies supplies)) return false;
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

        public static int TargetNpcAlchemists(int nonPlayerNpcs) =>
            nonPlayerNpcs <= 0 ? 0 : Math.Max(StartingNpcAlchemists, (nonPlayerNpcs * TargetAlchemistPercent) / 100);

        // Ensures at least TargetNpcAlchemists eligible NPCs know Alchemist (preferring Wants Alchemist book).
        public int EnsureNpcAlchemists(List<Adventurer> promoted = null)
        {
            int alchemists = 0, eligiblePool = 0;
            foreach (var a in Adventurers)
            {
                if (a == null || a.ViewerId != null || a == PlayerAdventurer) continue;
                eligiblePool++;
                if (a.MainJobLevel(MainJob.Alchemist) > 0) alchemists++;
            }
            int target = TargetNpcAlchemists(eligiblePool);
            int added = 0;
            while (alchemists < target)
            {
                Adventurer pick = null;
                foreach (var a in Adventurers)
                {
                    if (a == null || a.ViewerId != null || a == PlayerAdventurer || a.HasMainJob) continue;
                    if (WantedBook(a) == ShowcaseTuning.AlchemistBookId) { pick = a; break; }
                    pick ??= a;
                }
                if (pick == null) break;
                pick.SetMainJobLevel(MainJob.Alchemist, 1);
                alchemists++;
                added++;
                promoted?.Add(pick);
            }
            return added;
        }

        public string PotionBrewBlocker(CraftRecipe recipe, bool fromGuildStock)
        {
            if (recipe == null || recipe.Trade != Trade.Apothecary || string.IsNullOrEmpty(recipe.ProductId))
                return "Receta de alquimia no válida.";
            if (PlayerMainJobLevel(MainJob.Alchemist) <= 0)
                return "Necesitas el Libro de Alquimista Principiante.";
            bool guildStock = fromGuildStock && PlayerAdventurer == null;
            foreach (var (id, need) in recipe.Inputs)
            {
                int have = guildStock
                    ? (Stock.TryGetValue(id, out int s) ? s : 0)
                    : PlayerGear.CountResource(id);
                if (have < need)
                {
                    var r = Story?.FindResource(id);
                    string name = r != null ? r.Units : id;
                    return $"Falta {name} ({have}/{need}).";
                }
            }
            if (PlayerGear.RoomFor(recipe.ProductId) < 1 && (guildStock || recipe.Inputs.Sum(i => PlayerGear.CountCellsFreedByRemoving(i.resourceId, i.units)) < 1))
                return "Sin espacio en la mochila.";
            return null;
        }

        // extra: more of the same out of a brew done very well by hand.
        public bool BrewPotion(CraftRecipe recipe, bool fromGuildStock, int extra = 0)
        {
            if (PotionBrewBlocker(recipe, fromGuildStock) != null) return false;
            bool guildStock = fromGuildStock && PlayerAdventurer == null;
            foreach (var (id, need) in recipe.Inputs)
            {
                if (guildStock) Take(Stock, id, need);
                else PlayerGear.RemoveResourceUnits(id, need);
            }
            Rarity rarity = Story?.FindResource(recipe.ProductId)?.Rarity ?? Rarity.Common;
            PlayerGear.AddResource(recipe.ProductId, 1 + extra, rarity);
            GainPlayerMainJobExperience(MainJob.Alchemist, BrewExperience);
            return true;
        }

        public static bool NpcHasPotionInputs(Adventurer alchemist, CraftRecipe recipe)
        {
            if (alchemist == null || recipe == null || recipe.Trade != Trade.Apothecary) return false;
            foreach (var (id, need) in recipe.Inputs)
            {
                int have = alchemist.Pack.TryGetValue(id, out int n) ? n : 0;
                if (have < need) return false;
            }
            return true;
        }

        // Mana and vigor potions go in the pack and only leave through its shop: without one it would brew them for ever.
        static bool CarriesEnough(Adventurer alchemist, CraftRecipe recipe) =>
            (recipe == MinorManaPotionRecipe || recipe == MinorVigorPotionRecipe) && PackCount(alchemist, recipe.ProductId) >= AlchemistStockPotions;

        // Hardly anybody buys these from a shop: without a limit it brews them until its deposit is full, and healing potions no longer fit.
        static bool HoldsEnough(Home shop, CraftRecipe recipe) =>
            (recipe == MinorManaPotionRecipe || recipe == MinorVigorPotionRecipe || recipe == AntidoteRecipe || recipe == BigPackRecipe) // one big pack lasts a life
            && shop.ShopStock.GetValueOrDefault(recipe.ProductId) + shop.ShopForSale.GetValueOrDefault(recipe.ProductId) >= AlchemistStockPotions;

        public CraftRecipe PickNpcBrewRecipe(Adventurer alchemist)
        {
            if (alchemist == null || alchemist.MainJobLevel(MainJob.Alchemist) <= 0) return null;
            if (alchemist.Potions < AlchemistStockPotions && NpcHasPotionInputs(alchemist, MinorPotionRecipe))
                return MinorPotionRecipe;
            if (alchemist.Antidotes < 2 && NpcHasPotionInputs(alchemist, AntidoteRecipe))
                return AntidoteRecipe;
            if (!CarriesEnough(alchemist, MinorManaPotionRecipe) && NpcHasPotionInputs(alchemist, MinorManaPotionRecipe)) return MinorManaPotionRecipe;
            if (!CarriesEnough(alchemist, MinorVigorPotionRecipe) && NpcHasPotionInputs(alchemist, MinorVigorPotionRecipe)) return MinorVigorPotionRecipe;
            if (NpcHasPotionInputs(alchemist, MinorPotionRecipe)) return MinorPotionRecipe;
            if (NpcHasPotionInputs(alchemist, AntidoteRecipe)) return AntidoteRecipe;
            return null;
        }

        public bool NpcBrewPotion(Adventurer alchemist, CraftRecipe recipe)
        {
            if (alchemist == null || alchemist.MainJobLevel(MainJob.Alchemist) <= 0 || !NpcHasPotionInputs(alchemist, recipe))
                return false;
            foreach (var (id, need) in recipe.Inputs)
                Take(alchemist.Pack, id, need);
            if (recipe.ProductId == PotionId) alchemist.Potions++;
            else if (recipe.ProductId == AntidoteId) alchemist.Antidotes++;
            else Add(alchemist.Pack, recipe.ProductId, 1);
            alchemist.GainMainJobExperience(MainJob.Alchemist, BrewExperience);
            return true;
        }

        // Alchemist NPC buys missing reagents for one Apothecary recipe from Guild Stock when comfortably affordable.
        public bool TryBuyAlchemistReagents(Adventurer alchemist, out CraftRecipe targetRecipe, out int bought, out int spent)
        {
            targetRecipe = null;
            bought = 0;
            spent = 0;
            if (alchemist == null || alchemist == PlayerAdventurer || alchemist.MainJobLevel(MainJob.Alchemist) <= 0)
                return false;
            foreach (var recipe in AlchemistRecipes)
            {
                if (recipe == AntidoteRecipe && alchemist.Antidotes >= 2) continue;
                if (recipe == MinorPotionRecipe && alchemist.Potions >= AlchemistStockPotions) continue;
                if (CarriesEnough(alchemist, recipe)) continue;
                var plan = new List<(string id, int missing, int cost)>();
                int totalCost = 0;
                bool possible = true;
                foreach (var (id, need) in recipe.Inputs)
                {
                    int have = alchemist.Pack.TryGetValue(id, out int h) ? h : 0;
                    int missing = Math.Max(0, need - have);
                    if (missing == 0) continue;
                    var res = Story?.FindResource(id);
                    int inGuild = Stock.TryGetValue(id, out int g) ? g : 0;
                    if (res == null || inGuild < missing) { possible = false; break; }
                    int unitPrice = Kingdoms.ApplySalePrice(Kingdom, DefaultStallPrice(res));
                    if (unitPrice <= 0) { possible = false; break; }
                    int cost = unitPrice * missing;
                    totalCost += cost;
                    plan.Add((id, missing, cost));
                }
                if (!possible || plan.Count == 0 || alchemist.Copper < totalCost || !CanComfortablyPay(alchemist, totalCost))
                    continue;
                foreach (var (id, missing, _) in plan)
                {
                    Take(Stock, id, missing);
                    Add(alchemist.Pack, id, missing);
                    bought += missing;
                }
                alchemist.Copper -= totalCost;
                Copper += totalCost;
                ShopIncomeToday += totalCost;
                spent = totalCost;
                targetRecipe = recipe;
                return true;
            }
            return false;
        }

        // Of each potion that is not the healing one, an apothecary's list takes no more than this: they filled it and nobody found a healing potion there any more.
        public const int ShopOtherPotionUnits = ShopSaleUnits / 5;

        // Loot the owner could not sell elsewhere leaves this much of the list to what a cook's or an alchemist's shop is for.
        public const int ShopOwnProductUnits = ShopSaleUnits / 3;

        static bool IsOwnProduct(Home shop, string id) => shop.Trade == Trade.Food ? id == NeedsTuning.BreadId
            : id == PotionId || id == ManaPotionId || id == VigorPotionId || id == AntidoteId;

        static int SaleRoomFor(Home shop, string id, int free)
        {
            if (shop.Trade == Trade.Apothecary && (id == ManaPotionId || id == VigorPotionId || id == AntidoteId) || shop.Trade == Trade.Tanner && id == BigPackId)
                return Math.Min(free, ShopOtherPotionUnits - shop.ShopForSale.GetValueOrDefault(id));
            if (shop.Trade is not (Trade.Food or Trade.Apothecary) || IsOwnProduct(shop, id)) return free;
            return Math.Min(free, ShopSaleUnits - ShopOwnProductUnits - shop.ShopForSale.Where(p => !IsOwnProduct(shop, p.Key)).Sum(p => p.Value));
        }

        // Moves spare brewed potions from an alchemist into its Trade.Apothecary shop's ShopForSale.
        public void StockApothecaryShop(Adventurer alchemist)
        {
            if (alchemist == null) return;
            var shop = ShopOf(alchemist);
            if (shop == null || shop.Trade != Trade.Apothecary) return;
            void MoveIntoShop(string id, int spare, Action<int> take)
            {
                if (spare <= 0) return;
                int room = SaleRoomFor(shop, id, ShopSaleUnits - shop.ShopForSale.Values.Sum());
                if (room <= 0) return;
                int move = Math.Min(spare, room);
                take(move);
                Add(shop.ShopForSale, id, move);
            }
            MoveIntoShop(PotionId, alchemist.Potions - AlchemistKeepPotions, n => alchemist.Potions -= n);
            MoveIntoShop(AntidoteId, alchemist.Antidotes - 1, n => alchemist.Antidotes -= n);
            foreach (var extraId in new[] { ManaPotionId, VigorPotionId })
            {
                int avail = alchemist.Pack.TryGetValue(extraId, out int v) ? v : 0;
                MoveIntoShop(extraId, avail, n => Take(alchemist.Pack, extraId, n));
            }
        }

        // Hand-to-hand & shop potion purchases for an NPC buyer from nearby Alchemist NPCs or Apothecary shops.
        public List<(Adventurer seller, string resourceId, int bought, int spent)> TryBuyPotions(Adventurer buyer, IEnumerable<Adventurer> sellersAround = null)
        {
            var sales = new List<(Adventurer, string, int, int)>();
            if (buyer == null) return sales;

            void TryBuyResource(string resId, int wantUnits, Func<Adventurer, int> availableFromNpc, Action<Adventurer, int> takeFromNpc, Action<int> giveToBuyer)
            {
                if (wantUnits <= 0 || !(Story?.FindResource(resId) is Resource res)) return;
                int price = ShopSellPrice(res);
                if (price <= 0) return;
                int remaining = wantUnits;
                foreach (var seller in sellersAround ?? Enumerable.Empty<Adventurer>())
                {
                    if (remaining <= 0) break;
                    if (seller == null || seller == buyer || seller == PlayerAdventurer || seller.MainJobLevel(MainJob.Alchemist) <= 0) continue;
                    int avail = availableFromNpc(seller);
                    int count = Math.Min(remaining, Math.Min(avail, Math.Max(0, buyer.Copper) / price));
                    if (count <= 0) continue;
                    int cost = count * price;
                    takeFromNpc(seller, count);
                    giveToBuyer(count);
                    buyer.Copper -= cost;
                    seller.Copper += cost;
                    buyer.Memories.Add(MemoryKind.Purchase, seller.Name, null, Day, Feeling.Joy, MemoryWeights.Purchase);
                    sales.Add((seller, resId, count, cost));
                    remaining -= count;
                }
            }

            if (buyer.Potions < CarryPotions)
                TryBuyResource(PotionId, CarryPotions - buyer.Potions, s => Math.Max(0, s.Potions - AlchemistKeepPotions), (s, n) => s.Potions -= n, n => buyer.Potions += n);
            if (buyer.Antidotes < 1 && buyer.Rank > Rank.F)
                TryBuyResource(AntidoteId, 1 - buyer.Antidotes, s => Math.Max(0, s.Antidotes - 1), (s, n) => s.Antidotes -= n, n => buyer.Antidotes += n);
            return sales;
        }

        public bool PlayerOffersPotion(Adventurer npc, string potionId = PotionId)
        {
            if (npc == null || npc == PlayerAdventurer || (potionId != PotionId && potionId != AntidoteId)) return false;
            if (!(Story?.FindResource(potionId) is Resource res)) return false;
            int price = ShopSellPrice(res);
            if (price <= 0 || PlayerGear.CountResource(potionId) < 1 || npc.Copper < price) return false;
            if (potionId == PotionId && npc.Potions >= CarryPotions) return false;
            if (potionId == AntidoteId && npc.Antidotes >= 1) return false;
            if (!PlayerGear.RemoveResourceUnits(potionId, 1)) return false;
            if (potionId == PotionId) npc.Potions++;
            else npc.Antidotes++;
            npc.Copper -= price;
            PlayerCopper += price;
            npc.Memories.Add(MemoryKind.Purchase, PlayerAdventurer?.Name ?? Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            return true;
        }

        public bool PlayerAsksPotion(Adventurer alchemist, string potionId = PotionId)
        {
            var me = PlayerAdventurer;
            if (me == null || alchemist == null || alchemist == me || (potionId != PotionId && potionId != AntidoteId)) return false;
            if (alchemist.MainJobLevel(MainJob.Alchemist) <= 0 || !(Story?.FindResource(potionId) is Resource res)) return false;
            int price = ShopSellPrice(res);
            if (price <= 0 || me.Copper < price || PlayerGear.RoomFor(potionId) < 1) return false;
            if (potionId == PotionId && alchemist.Potions <= AlchemistKeepPotions) return false;
            if (potionId == AntidoteId && alchemist.Antidotes <= 1) return false;
            if (PlayerGear.AddResource(potionId, 1, res.Rarity) < 1) return false;
            if (potionId == PotionId) alchemist.Potions--;
            else alchemist.Antidotes--;
            me.Copper -= price;
            alchemist.Copper += price;
            me.Memories.Add(MemoryKind.Purchase, alchemist.Name, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            return true;
        }
    }
}
