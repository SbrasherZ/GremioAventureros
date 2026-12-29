using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class CraftingTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        static string NameForTrade(Trade trade) =>
            Enumerable.Range(0, 200).Select(i => $"Artesano{i}").First(n => Guild.TradeOf(n) == trade);

        // Without a shop nobody buys mana or vigor potions from it: it emptied its purse and the storeroom's herbs into its pack.
        [Test]
        public void AnAlchemistWithoutAShopStopsBrewingWhatItCannotSell()
        {
            var g = new Guild { Copper = 1000, Story = RealData() };
            var a = new Adventurer("Mira") { Copper = 100000, Potions = Guild.AlchemistStockPotions, Antidotes = 2, Traits = new List<string>() };
            a.SetMainJobLevel(MainJob.Alchemist, 1);
            g.Adventurers.Add(a);
            foreach (var recipe in new[] { Guild.MinorManaPotionRecipe, Guild.MinorVigorPotionRecipe })
                foreach (var (id, _) in recipe.Inputs) g.Stock[id] = 100;
            for (int i = 0; i < 100; i++)
            {
                if (g.PickNpcBrewRecipe(a) == null) g.TryBuyAlchemistReagents(a, out _, out _, out _);
                if (g.PickNpcBrewRecipe(a) is CraftRecipe r) g.NpcBrewPotion(a, r);
            }

            Assert.AreEqual((Guild.AlchemistStockPotions, Guild.AlchemistStockPotions), (Guild.PackCount(a, Guild.ManaPotionId), Guild.PackCount(a, Guild.VigorPotionId)));
            a.Pack.Remove(Guild.ManaPotionId); // a shop took them: it brews again
            Assert.IsTrue(g.TryBuyAlchemistReagents(a, out var again, out _, out _));
            Assert.AreEqual(Guild.MinorManaPotionRecipe, again);
        }

        // The guild's customers buy healing potions and antidotes; the rest filled the shop's list, and by the second week it sold nothing.
        [Test]
        public void AnApothecarysShopGoesOnSellingHealingPotions()
        {
            var g = new Guild { Story = RealData(), Copper = 100000, Kingdom = KingdomId.Marhold };
            var rng = new Random(5);
            g.Advance(0, rng, (r, d, n) => "x");
            Adventurer Npc(string name) => new Adventurer(name) { Traits = new List<string>(), Copper = 1000000 };
            var owner = Npc(NameForTrade(Trade.Apothecary));
            owner.SetMainJobLevel(MainJob.Alchemist, 1);
            g.Adventurers.Add(owner);
            var buyers = Enumerable.Range(0, 6).Select(i => Npc("Cliente" + i)).ToList();
            g.Adventurers.AddRange(buyers);
            g.SetPlotUse(0, true);
            Assert.IsTrue(g.BuyShopPlot(owner, 0, 1));
            int early = 0, late = 0;
            for (int day = 0; day < 90; day++)
            {
                foreach (var r in Guild.AlchemistRecipes)
                    foreach (var (id, _) in r.Inputs) g.Stock[id] = 20;
                g.Advance(Guild.DaySeconds, rng, (r, d, n) => "x");
                foreach (var b in buyers)
                {
                    b.Potions = 0;
                    b.Hunger = b.Thirst = 100;
                    b.Happiness = 60;
                    g.BuyNeeds(b);
                    if (day >= 10 && day < 40) early += b.Potions;
                    if (day >= 60) late += b.Potions;
                }
                owner.Hunger = owner.Thirst = 100;
                owner.Happiness = 60;
            }
            Assert.Greater(early, 0, "by the second week the shop sold no healing potion at all");
            Assert.GreaterOrEqual(late, early, "and it does not choke later on");
        }

        [Test]
        public void ABigPackBoughtAtTheCounterIsWornAndNotBoughtTwice()
        {
            var g = new Guild { BossAtShop = true, Story = RealData(), Copper = 100000, Day = 3 };
            g.Stock[Guild.BigPackId] = 3;
            Assert.IsTrue(g.ListResource(Guild.BigPackId));
            var a = Enumerable.Range(0, 40).Select(i => new Adventurer("Comprador" + i) { Traits = new List<string>(), Copper = 100000 })
                .First(x => g.BuySupplies(x, out _) != null);
            Assert.AreEqual((true, 2), (a.BigPack, g.OnShelf(Guild.BigPackId)));
            a.SuppliesToday = 0;
            Assert.IsNull(g.BuySupplies(a, out _), "one is enough");
        }

        [Test]
        public void RecipePricesMatchCraftMarkupWithinTenPercent()
        {
            var data = RealData();
            foreach (var recipe in Guild.Recipes)
            {
                if (recipe.WeaponRarity != null) continue;
                int inputsPrice = recipe.Inputs.Sum(i => data.FindResource(i.resourceId).Price * i.units);
                var product = data.FindResource(recipe.ProductId);
                Assert.IsNotNull(product, recipe.ProductId);
                Assert.IsTrue(product.Crafted, recipe.ProductId);
                double expected = inputsPrice * Guild.CraftMarkup;
                Assert.LessOrEqual(Math.Abs(product.Price - expected), expected * 0.10 + 1e-9, recipe.ProductId);
            }
        }

        [Test]
        public void BoticaWithDepositInputsCraftsUpToThreeAtDawnAndReachesSaleList()
        {
            var data = RealData();
            var g = new Guild { Story = data, Day = 1, Copper = 1000 };
            g.SetPlotUse(0, true);
            var owner = new Adventurer(NameForTrade(Trade.Apothecary)) { Traits = new List<string>(), Copper = 100000 };
            g.Adventurers.Add(owner);
            Assert.IsTrue(g.BuyShopPlot(owner, 0, 1));
            var shop = g.ShopOf(owner);
            Assert.AreEqual(Trade.Apothecary, shop.Trade);

            // Enough inputs in deposit for 4 potions: caps at CraftsPerDay (3) and moves them to ShopForSale.
            shop.ShopStock["hierbas"] = 8;
            shop.ShopStock["gel_slime"] = 4;

            var dawn = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual(Guild.CraftsPerDay, dawn.Crafted);
            Assert.AreEqual(2, shop.ShopStock["hierbas"]);
            Assert.AreEqual(1, shop.ShopStock["gel_slime"]);
            Assert.AreEqual(Guild.CraftsPerDay, shop.ShopForSale[Guild.PotionId]);

            // With inputs for both recipes, crafts cheapest first and round-robins across recipes.
            shop.ShopForSale.Clear();
            shop.ShopStock.Clear();
            shop.ShopStock["hierbas"] = 4;
            shop.ShopStock["gel_slime"] = 2;
            shop.ShopStock["hierba_cienaga"] = 2;
            shop.ShopStock["flor_lunar"] = 2;

            var dawn2 = g.Advance(Guild.DaySeconds, new Random(2), (r, d, n) => "Contrato");
            Assert.AreEqual(Guild.CraftsPerDay, dawn2.Crafted);
            Assert.AreEqual(2, shop.ShopForSale[Guild.PotionId]);
            Assert.AreEqual(1, shop.ShopForSale[Guild.AntidoteId]);

            // Smith crafts nothing.
            g.SetPlotUse(1, true);
            var smithOwner = new Adventurer(NameForTrade(Trade.Smith)) { Traits = new List<string>(), Copper = 100000 };
            g.Adventurers.Add(smithOwner);
            Assert.IsTrue(g.BuyShopPlot(smithOwner, 1, 2));
            shop.ShopStock.Clear();
            var dawn3 = g.Advance(Guild.DaySeconds, new Random(3), (r, d, n) => "Contrato");
            Assert.AreEqual(0, dawn3.Crafted);
        }

        [Test]
        public void BoticaWithoutInputsBuysFromGuildStockAndPaysTill()
        {
            var data = RealData();
            var g = new Guild { Story = data, Day = 1, Seed = 1, Copper = 500 };
            g.SetPlotUse(0, true);
            var owner = new Adventurer(NameForTrade(Trade.Apothecary)) { Traits = new List<string>(), Copper = 100000 };
            g.Adventurers.Add(owner);
            Assert.IsTrue(g.BuyShopPlot(owner, 0, 1));
            var shop = g.ShopOf(owner);

            g.Stock["hierbas"] = 6;
            g.Stock["gel_slime"] = 3;
            int ownerBefore = owner.Copper, tillBefore = g.Copper;

            var dawn = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            int expectedCost = Guild.CraftsPerDay * (2 * g.DefaultStallPrice(data.FindResource("hierbas")) + g.DefaultStallPrice(data.FindResource("gel_slime")));

            Assert.AreEqual(Guild.CraftsPerDay, dawn.Crafted);
            Assert.IsFalse(g.Stock.ContainsKey("hierbas"));
            Assert.IsFalse(g.Stock.ContainsKey("gel_slime"));
            Assert.AreEqual(ownerBefore - expectedCost - dawn.Rent, owner.Copper);
            Assert.AreEqual(tillBefore + expectedCost + dawn.Rent, g.Copper);
            Assert.AreEqual(expectedCost, g.ShopIncomeToday);
            Assert.AreEqual(Guild.CraftsPerDay, shop.ShopForSale[Guild.PotionId]);

            // Does not buy from guild Stock when owner cannot comfortably pay.
            owner.Copper = 1;
            g.Stock["hierbas"] = 2;
            g.Stock["gel_slime"] = 1;
            var dawn2 = g.Advance(Guild.DaySeconds, new Random(2), (r, d, n) => "Contrato");
            Assert.AreEqual(0, dawn2.Crafted);
            Assert.AreEqual(2, g.Stock["hierbas"]);
            Assert.AreEqual(1, g.Stock["gel_slime"]);
        }

        [Test]
        public void NpcBuysNeededPotionsAntidoteAndBigPackFromOtherShopAndPaysOwner()
        {
            var data = RealData();
            var g = new Guild { Story = data };
            g.SetPlotUse(0, true);
            var owner = new Adventurer("Ana") { Traits = new List<string>(), Copper = 100000 };
            var buyer = new Adventurer("Bram") { Traits = new List<string>(), Copper = 10000 };
            g.Adventurers.AddRange(new[] { owner, buyer });
            Assert.IsTrue(g.BuyShopPlot(owner, 0, 1));
            var shop = g.ShopOf(owner);

            shop.ShopForSale[Guild.PotionId] = 3;
            shop.ShopForSale[Guild.AntidoteId] = 1;
            shop.ShopForSale[Guild.BigPackId] = 1;

            int potionPrice = Guild.ShopSellPrice(data.FindResource(Guild.PotionId));
            int antidotePrice = Guild.ShopSellPrice(data.FindResource(Guild.AntidoteId));
            int bigPackPrice = Guild.ShopSellPrice(data.FindResource(Guild.BigPackId));

            // Owner never buys from own shop.
            Assert.IsNull(g.BuyNeeds(owner));

            // Rank F buyer buys 2 potions and 1 big pack, not antidote.
            int ownerBefore = owner.Copper, buyerBefore = buyer.Copper;
            string note = g.BuyNeeds(buyer);
            Assert.IsNotNull(note);
            int expectedSpent = Guild.CarryPotions * potionPrice + bigPackPrice;
            Assert.AreEqual(Guild.CarryPotions, buyer.Potions);
            Assert.AreEqual(0, buyer.Antidotes);
            Assert.IsTrue(buyer.BigPack);
            Assert.AreEqual(buyerBefore - expectedSpent, buyer.Copper);
            Assert.AreEqual(ownerBefore + expectedSpent, owner.Copper);
            Assert.AreEqual(1, shop.ShopForSale[Guild.PotionId]);
            Assert.AreEqual(1, shop.ShopForSale[Guild.AntidoteId]);
            Assert.IsFalse(shop.ShopForSale.ContainsKey(Guild.BigPackId));

            // Above rank F, buys the antidote as well.
            buyer.Rank = Rank.E;
            string note2 = g.BuyNeeds(buyer);
            Assert.IsNotNull(note2);
            Assert.AreEqual(1, buyer.Antidotes);
            Assert.AreEqual(ownerBefore + expectedSpent + antidotePrice, owner.Copper);
            Assert.IsFalse(shop.ShopForSale.ContainsKey(Guild.AntidoteId));

            // Random BuyAtShop never picks a crafted resource.
            shop.ShopForSale[Guild.PotionId] = 2;
            var other = new Adventurer("Ciro") { Traits = new List<string>(), Copper = 10000 };
            for (int seed = 0; seed < 50; seed++)
                Assert.IsNull(g.BuyAtShop(other, new Random(seed)));
        }

        [Test]
        public void PotionsRaiseDungeonChanceAndAreConsumed()
        {
            var g = new Guild { Story = RealData(), Copper = 10000 };
            var dungeon = g.Dungeon(Rank.F, 1.0, "Cueva");
            var a = new Adventurer("Ana") { Traits = new List<string>() };
            var b = new Adventurer("Bram") { Traits = new List<string>() };
            g.Adventurers.AddRange(new[] { a, b });

            var baseOutcome = g.Resolve(new[] { a, b }, dungeon, new Random(1));
            a.Potions = 1;
            b.Potions = 1;
            var potionOutcome = g.Resolve(new[] { a, b }, dungeon, new Random(1));

            Assert.AreEqual(0, a.Potions);
            Assert.AreEqual(0, b.Potions);
            Assert.AreEqual(2, potionOutcome.PotionsUsed);
            // A carried potion is more health in the party's power (it was a flat +3 points each before the power ratio).
            Assert.Greater(potionOutcome.Chance, baseOutcome.Chance);

            // Jobs do not consume potions.
            var job = g.Job(Rank.F, "Encargo");
            a.Potions = 1;
            var jobOutcome = g.ResolveAlone(a, job, new Random(1));
            Assert.AreEqual(1, a.Potions);
            Assert.AreEqual(0, jobOutcome.PotionsUsed);
        }

        [Test]
        public void AntidoteHalvesDeathChanceAndIsConsumed()
        {
            var g = new Guild { Story = RealData(), Hardcore = true };
            var hardDungeon = g.Dungeon(Rank.E, Mission.MaxDifficulty, "Abismo");
            int savedSeed = -1;
            int defeatedWithout = 0, deathsWithout = 0, defeatedWith = 0, deathsWith = 0;

            for (int seed = 1; seed <= 2000; seed++)
            {
                var noAnti = new Adventurer("Ana") { Traits = new List<string>() };
                var oNo = g.Resolve(new[] { noAnti }, hardDungeon, new Random(seed));
                if (oNo.Defeated.Contains(noAnti))
                {
                    defeatedWithout++;
                    if (oNo.Dead.Contains(noAnti)) deathsWithout++;
                }

                var withAnti = new Adventurer("Ana") { Traits = new List<string>(), Antidotes = 1 };
                var oYes = g.Resolve(new[] { withAnti }, hardDungeon, new Random(seed));
                if (oYes.Defeated.Contains(withAnti))
                {
                    defeatedWith++;
                    Assert.AreEqual(0, withAnti.Antidotes);
                    Assert.AreEqual(1, oYes.AntidotesUsed);
                    if (oYes.Dead.Contains(withAnti)) deathsWith++;
                    else if (oNo.Dead.Contains(noAnti) && savedSeed < 0) savedSeed = seed;
                }
                else
                {
                    Assert.AreEqual(1, withAnti.Antidotes, "antidote kept when not defeated");
                    Assert.AreEqual(0, oYes.AntidotesUsed);
                }
            }

            Assert.Greater(savedSeed, 0, "an antidote saves a member whose death roll falls between 0.5x and 1x DeathChance");
            Assert.AreEqual(defeatedWithout, defeatedWith);
            Assert.Greater(deathsWithout, deathsWith);
            double ratio = (double)deathsWith / deathsWithout;
            Assert.That(ratio, Is.InRange(0.3, 0.7), "antidote roughly halves deaths");
        }

        [Test]
        public void BigPackAllowsSixteenUnitsInPack()
        {
            var data = RealData();
            var g = new Guild { Story = data, Seed = 1, Day = 1, Copper = 0 };
            var a = new Adventurer("Ana") { BigPack = true };
            g.Adventurers.Add(a);

            Assert.AreEqual(Guild.PackCapacity + Guild.BigPackBonus, Guild.PackCapacityOf(a));
            Assert.AreEqual(16, Guild.PackCapacityOf(a));

            g.SetUse("piel_lobo", ResourceUse.NotBought);
            a.Pack["piel_lobo"] = 18;
            g.SellPack(a);

            Assert.AreEqual(16, a.Pack.Values.Sum());
            Assert.AreEqual(2, g.ResourcesToMerchantToday);
        }

        [Test]
        public void CraftedResourcesNeverDropAndNeverBoughtFromPacks()
        {
            var data = RealData();
            Assert.IsFalse(data.Places.Any(p => data.FindResource(p.Drop)?.Crafted == true));
            Assert.IsFalse(data.Enemies.Any(e => data.FindResource(e.Drop)?.Crafted == true));
            var lootTable = DungeonLoot.Table(data);
            Assert.IsFalse(lootTable.Any(e => e.Id != null && data.FindResource(e.Id)?.Crafted == true));

            var g = new Guild { Story = data, Seed = 1, Day = 1, Copper = 100000 };
            var a = new Adventurer("Ana");
            g.Adventurers.Add(a);
            a.Pack[Guild.PotionId] = 5;
            a.Pack[Guild.AntidoteId] = 5;
            a.Pack[Guild.BigPackId] = 5;

            var haul = new Haul();
            int paid = g.SellPack(a, haul);
            Assert.AreEqual(0, paid);
            Assert.AreEqual(0, haul.Bought);
            Assert.AreEqual(0, g.ResourcesToMerchantToday);
            Assert.IsEmpty(g.Stock);
            Assert.AreEqual(5, a.Pack[Guild.PotionId]);
            Assert.AreEqual(5, a.Pack[Guild.AntidoteId]);
            Assert.AreEqual(5, a.Pack[Guild.BigPackId]);

            var dawn = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual(0, dawn.MerchantUnits);
            Assert.AreEqual(0, dawn.MerchantPaid);
            Assert.AreEqual(5, a.Pack[Guild.PotionId]);
            Assert.AreEqual(5, a.Pack[Guild.AntidoteId]);
            Assert.AreEqual(5, a.Pack[Guild.BigPackId]);
        }

        [Test]
        public void CraftingFieldsSurviveSaveRoundTripAndOldSavesDefaultProperly()
        {
            var data = RealData();
            var g = new Guild { Story = data };
            g.SetPlotUse(0, true);
            var ana = new Adventurer("Ana") { Copper = 100000, Potions = 2, Antidotes = 1, BigPack = true };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyShopPlot(ana, 0, 1));
            g.ShopOf(ana).Trade = Trade.Tanner;

            var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))), data);
            var rAna = restored.Adventurers[0];
            Assert.AreEqual((2, 1, true), (rAna.Potions, rAna.Antidotes, rAna.BigPack));
            Assert.AreEqual(Trade.Tanner, restored.ShopOf(rAna).Trade);

            const string v23Json = "{\"Version\":23,\"Adventurers\":[{\"Name\":\"Bram\"}],\"Homes\":[{\"Owner\":0,\"Plot\":0,\"Stage\":0,\"Seed\":1,\"IsShop\":true}]}";
            var oldData = SaveFormat.Read(v23Json);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var oldGuild = SaveFormat.Restore(oldData, data);
            var rBram = oldGuild.Adventurers[0];
            Assert.AreEqual((0, 0, false), (rBram.Potions, rBram.Antidotes, rBram.BigPack));
            Assert.AreEqual(Guild.TradeOf("Bram"), oldGuild.ShopOf(rBram).Trade);
        }

        [Test]
        public void SmithForgesCommonAndUncommonWeaponsAndStopsWhenWeaponsFull()
        {
            var data = RealData();
            var g = new Guild { Story = data, Day = 1, Seed = 1, Copper = 1000 };
            g.SetPlotUse(0, true);
            var smithOwner = new Adventurer(NameForTrade(Trade.Smith)) { Traits = new List<string>(), Copper = 100000 };
            g.Adventurers.Add(smithOwner);
            Assert.IsTrue(g.BuyShopPlot(smithOwner, 0, 1));
            var shop = g.ShopOf(smithOwner);
            Assert.AreEqual(Trade.Smith, shop.Trade);

            // 3 ore + 2 coal forges a Common weapon into shop.Weapons.
            shop.ShopStock["mineral_hierro"] = 3;
            shop.ShopStock["carbon"] = 2;
            var dawn1 = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual(1, dawn1.Crafted);
            Assert.AreEqual(1, shop.Weapons.Count);
            Assert.AreEqual(Rarity.Common, shop.Weapons[0].Rarity);
            Assert.IsEmpty(shop.ShopStock);

            // Uncommon inputs forge an Uncommon weapon into shop.Weapons.
            shop.Weapons.Clear();
            shop.ShopStock["lingote_viejo"] = 4;
            shop.ShopStock["colmillo_ogro"] = 2;
            shop.ShopStock["carbon"] = 2;
            var dawn2 = g.Advance(Guild.DaySeconds, new Random(2), (r, d, n) => "Contrato");
            Assert.AreEqual(1, dawn2.Crafted);
            Assert.AreEqual(1, shop.Weapons.Count);
            Assert.AreEqual(Rarity.Uncommon, shop.Weapons[0].Rarity);
            Assert.IsEmpty(shop.ShopStock);

            // Missing inputs are bought from guild Stock if the smith owner can comfortably pay.
            shop.Weapons.Clear();
            g.Stock["mineral_hierro"] = 3;
            g.Stock["carbon"] = 2;
            int ownerBefore = smithOwner.Copper;
            int ShopPriceTomorrow(string id) => Math.Max(1, g.PriceOn(data.FindResource(id), g.Day + 1) * (100 + Guild.DefaultShopMarkup) / 100); // bought at the next dawn, at that day's price
            int expectedCost = 3 * ShopPriceTomorrow("mineral_hierro") + 2 * ShopPriceTomorrow("carbon");
            var dawn3 = g.Advance(Guild.DaySeconds, new Random(3), (r, d, n) => "Contrato");
            Assert.AreEqual(1, dawn3.Crafted);
            Assert.AreEqual(1, shop.Weapons.Count);
            Assert.AreEqual(ownerBefore - expectedCost - dawn3.Rent, smithOwner.Copper);
            Assert.IsEmpty(g.Stock);

            // Full Weapons list forges nothing and leaves inputs untouched.
            while (shop.Weapons.Count < Guild.ShopDepositWeapons)
                shop.Weapons.Add(WeaponGenerator.Generate(WeaponFamily.Sword, shop.Weapons.Count + 10, null, Rarity.Common));
            shop.ShopStock["mineral_hierro"] = 3;
            shop.ShopStock["carbon"] = 2;
            var dawn4 = g.Advance(Guild.DaySeconds, new Random(4), (r, d, n) => "Contrato");
            Assert.AreEqual(0, dawn4.Crafted);
            Assert.AreEqual(Guild.ShopDepositWeapons, shop.Weapons.Count);
            Assert.AreEqual(3, shop.ShopStock["mineral_hierro"]);
            Assert.AreEqual(2, shop.ShopStock["carbon"]);
        }

        [Test]
        public void CheapLeftoversRecycleToSmithOrFallBackToMerchant()
        {
            var data = RealData();
            var g = new Guild { Story = data, Copper = 100000 };
            var seller = new Adventurer("Ciro") { Traits = new List<string>(), Copper = 0 };
            g.Adventurers.Add(seller);

            // With no smith, a Common leftover goes to the travelling merchant.
            var w1 = WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Common);
            int merchantPay1 = (int)Math.Round(w1.Value * Guild.MerchantWeaponShare);
            g.StashLeftover(seller, w1);
            Assert.AreEqual((1, merchantPay1), (g.WeaponsToMerchantToday, g.WeaponMerchantPaidToday));
            Assert.AreEqual(merchantPay1, seller.Copper);

            // With a smith who cannot pay, it still goes to the merchant.
            g.SetPlotUse(0, true);
            var poorSmithOwner = new Adventurer(NameForTrade(Trade.Smith)) { Traits = new List<string>(), Copper = 100000 };
            g.Adventurers.Add(poorSmithOwner);
            Assert.IsTrue(g.BuyShopPlot(poorSmithOwner, 0, 1));
            var smith = g.ShopOf(poorSmithOwner);
            var w2 = WeaponGenerator.Generate(WeaponFamily.Axe, 2, null, Rarity.Common);
            int recyclePay2 = (int)Math.Round(w2.Value * Guild.RecycleShare);
            poorSmithOwner.Copper = recyclePay2 - 1;
            int merchantPay2 = (int)Math.Round(w2.Value * Guild.MerchantWeaponShare);
            int sellerBefore2 = seller.Copper;
            g.StashLeftover(seller, w2);
            Assert.IsEmpty(smith.Scrap);
            Assert.AreEqual(2, g.WeaponsToMerchantToday);
            Assert.AreEqual(sellerBefore2 + merchantPay2, seller.Copper);

            // With enough copper, the smith buys Common leftovers into Scrap at RecycleShare.
            poorSmithOwner.Copper = 10000;
            int smithBefore = poorSmithOwner.Copper;
            int sellerBefore3 = seller.Copper;
            var w3 = WeaponGenerator.Generate(WeaponFamily.Mace, 3, null, Rarity.Common);
            int recyclePay3 = (int)Math.Round(w3.Value * Guild.RecycleShare);
            g.StashLeftover(seller, w3);
            Assert.AreEqual(1, smith.Scrap.Count);
            Assert.AreSame(w3, smith.Scrap[0]);
            Assert.AreEqual(sellerBefore3 + recyclePay3, seller.Copper);
            Assert.AreEqual(smithBefore - recyclePay3, poorSmithOwner.Copper);
            Assert.AreEqual(2, g.WeaponsToMerchantToday);

            // Owner's own smith shop is preferred first when its Weapons list is full.
            g.SetPlotUse(1, true);
            var sellerSmithName = Enumerable.Range(0, 200).Select(i => $"Herrero{i}").First(n => Guild.TradeOf(n) == Trade.Smith);
            var sellerSmith = new Adventurer(sellerSmithName) { Traits = new List<string>(), Copper = 100000 };
            g.Adventurers.Add(sellerSmith);
            Assert.IsTrue(g.BuyShopPlot(sellerSmith, 1, 2));
            var ownSmith = g.ShopOf(sellerSmith);
            while (ownSmith.Weapons.Count < Guild.ShopDepositWeapons)
                ownSmith.Weapons.Add(WeaponGenerator.Generate(WeaponFamily.Sword, ownSmith.Weapons.Count + 50, null, Rarity.Common));
            var wOwn = WeaponGenerator.Generate(WeaponFamily.Dagger, 4, null, Rarity.Common); // Common: the guild never buys it, so the ask does not matter
            int copperBeforeOwn = sellerSmith.Copper;
            g.StashLeftover(sellerSmith, wOwn);
            Assert.AreEqual(1, ownSmith.Scrap.Count);
            Assert.AreSame(wOwn, ownSmith.Scrap[0]);
            Assert.AreEqual(1, smith.Scrap.Count);
            Assert.AreEqual(copperBeforeOwn, sellerSmith.Copper);
        }

        [Test]
        public void SmithMeltsScrapAtDawnRespectingCapAndSurvivesSave()
        {
            var data = RealData();
            var g = new Guild { Story = data, Day = 1, Copper = 1000 };
            g.SetPlotUse(0, true);
            var smithOwner = new Adventurer(NameForTrade(Trade.Smith)) { Traits = new List<string>(), Copper = 100000 };
            g.Adventurers.Add(smithOwner);
            Assert.IsTrue(g.BuyShopPlot(smithOwner, 0, 1));
            var smith = g.ShopOf(smithOwner);

            var common = WeaponGenerator.Generate(WeaponFamily.Sword, 10, null, Rarity.Common);
            var uncommon = WeaponGenerator.Generate(WeaponFamily.Axe, 11, null, Rarity.Uncommon);
            smith.Scrap.Add(common);
            smith.Scrap.Add(uncommon);

            // Save round-trip keeps Scrap; v24 saves load empty Scrap.
            var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))), data);
            Assert.AreEqual(2, restored.ShopOf(restored.Adventurers[0]).Scrap.Count);

            const string v24Json = "{\"Version\":24,\"Adventurers\":[{\"Name\":\"Herrero\"}],\"Homes\":[{\"Owner\":0,\"Plot\":0,\"Stage\":0,\"Seed\":1,\"IsShop\":true,\"Trade\":2}]}";
            var v24Data = SaveFormat.Read(v24Json);
            Assert.AreEqual(SaveFormat.Version, v24Data.Version);
            var v24Guild = SaveFormat.Restore(v24Data, data);
            Assert.IsEmpty(v24Guild.ShopOf(v24Guild.Adventurers[0]).Scrap);

            // Melting yields: Common -> 1 mineral_hierro + 1 carbon; Uncommon -> 2 mineral_hierro + 1 lingote_viejo.
            var dawn = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual(2, dawn.Recycled);
            Assert.AreEqual(0, dawn.Crafted);
            Assert.IsEmpty(smith.Scrap);
            Assert.AreEqual(3, smith.ShopStock["mineral_hierro"]);
            Assert.AreEqual(1, smith.ShopStock["carbon"]);
            Assert.AreEqual(1, smith.ShopStock["lingote_viejo"]);

            // Does not exceed ShopStockCap when deposit is full.
            smith.ShopStock.Clear();
            smith.ShopStock["carbon"] = Guild.ShopStockCap; // a smith input: it stays in the deposit, off the sale list
            smith.Scrap.Add(WeaponGenerator.Generate(WeaponFamily.Sword, 12, null, Rarity.Common));
            var dawnFull = g.Advance(Guild.DaySeconds, new Random(2), (r, d, n) => "Contrato");
            Assert.AreEqual(0, dawnFull.Recycled);
            Assert.AreEqual(1, smith.Scrap.Count);
            Assert.AreEqual(Guild.ShopStockCap, smith.ShopStock["carbon"]);
        }

        [Test]
        public void AlchemistBookBrewingReagentBuyingShopStockAndHandTradeWork()
        {
            var data = RealData();
            var g = new Guild { Story = data, Day = 1, Copper = 1000, BossCopper = 500 };

            // Reading the beginner book unlocks MainJob.Alchemist and allows Boss brewing with XP gain.
            foreach (var id in new[] { ShowcaseTuning.CookBookId, ShowcaseTuning.SmithBookId, ShowcaseTuning.TannerBookId, ShowcaseTuning.TailorBookId, ShowcaseTuning.AlchemistBookId, ShowcaseTuning.AppraiserBookId })
                Assert.IsNotNull(data.FindResource(id), id + ": a trade whose book does not exist can never be learnt");
            var book = data.FindResource(ShowcaseTuning.AlchemistBookId);
            Assert.IsNotNull(book);
            Assert.AreEqual(MainJob.Alchemist, Guild.JobForBook(ShowcaseTuning.AlchemistBookId));
            Assert.IsTrue(g.WithShelves(book.Id).BuyFromShowcase(book, 1));
            Assert.IsTrue(g.ReadJobBook(ShowcaseTuning.AlchemistBookId, out var learned));
            Assert.AreEqual(MainJob.Alchemist, learned);
            Assert.AreEqual(1, g.PlayerMainJobLevel(MainJob.Alchemist));

            g.AddStock("hierbas", 3);
            g.AddStock("gel_slime", 2);
            Assert.IsTrue(g.BrewPotion(Guild.MinorPotionRecipe, fromGuildStock: true));
            Assert.AreEqual(1, g.PlayerGear.CountResource(Guild.PotionId));
            Assert.AreEqual(Guild.BrewExperience, g.BossMainJobExperience(MainJob.Alchemist));

            // NPC Alchemist buys missing reagents from Guild Stock, brews potions, and trades hand-to-hand & in Trade.Apothecary shop.
            var alchemist = new Adventurer("Alq") { Traits = new List<string>(), Copper = 2000 };
            alchemist.SetMainJobLevel(MainJob.Alchemist, 1);
            var buyer = new Adventurer("Comp") { Traits = new List<string>(), Copper = 2000, Rank = Rank.E };
            g.Adventurers.Add(alchemist);
            g.Adventurers.Add(buyer);
            Assert.AreEqual(Trade.Apothecary, Guild.TradeOf(alchemist));

            g.AddStock("hierbas", 4);
            g.AddStock("gel_slime", 2);
            Assert.IsTrue(g.TryBuyAlchemistReagents(alchemist, out var boughtRecipe, out int reagentsBought, out int spentOnReagents));
            Assert.AreEqual(Guild.MinorPotionRecipe, boughtRecipe);
            Assert.Greater(reagentsBought, 0);
            Assert.Greater(spentOnReagents, 0);

            int brewCount = 0;
            while (alchemist.Potions < Guild.AlchemistKeepPotions + 2 && brewCount < 5)
            {
                alchemist.Pack["hierbas"] = 2;
                alchemist.Pack["gel_slime"] = 1;
                Assert.IsTrue(g.NpcBrewPotion(alchemist, Guild.MinorPotionRecipe));
                brewCount++;
            }
            Assert.GreaterOrEqual(alchemist.Potions, Guild.AlchemistKeepPotions + 2);
            Assert.Greater(alchemist.MainJobExperience(MainJob.Alchemist), 0);

            var sales = g.TryBuyPotions(buyer, new[] { alchemist });
            Assert.AreEqual(1, sales.Count);
            Assert.AreEqual(Guild.PotionId, sales[0].resourceId);
            Assert.AreEqual(Guild.CarryPotions, buyer.Potions);
            Assert.AreEqual(Guild.AlchemistKeepPotions, alchemist.Potions);

            // StockApothecaryShop moves spare brewed potions above AlchemistKeepPotions into Trade.Apothecary ShopForSale.
            g.SetPlotUse(0, true);
            alchemist.Copper = 100000;
            Assert.IsTrue(g.BuyShopPlot(alchemist, 0, 1));
            var shop = g.ShopOf(alchemist);
            Assert.AreEqual(Trade.Apothecary, shop.Trade);
            alchemist.Potions = Guild.AlchemistKeepPotions + 2;
            alchemist.Pack[Guild.ManaPotionId] = 1;
            g.StockApothecaryShop(alchemist);
            Assert.AreEqual(Guild.AlchemistKeepPotions, alchemist.Potions);
            Assert.AreEqual(2, shop.ShopForSale[Guild.PotionId]);
            Assert.AreEqual(1, shop.ShopForSale[Guild.ManaPotionId]);

            // Hand-to-hand player offer/ask potion works as well.
            buyer.Potions = 0;
            buyer.Copper = 1000;
            Assert.IsTrue(g.PlayerOffersPotion(buyer, Guild.PotionId));
            Assert.AreEqual(1, buyer.Potions);
            Assert.AreEqual(0, g.PlayerGear.CountResource(Guild.PotionId));
        }

        // Pelts and goblin ears the owner could not sell took all fifteen places, and a cook's shop had no bread.
        [Test]
        public void LootLeavesRoomForWhatACooksOrAnAlchemistsShopIsFor()
        {
            var g = new Guild { Story = RealData() };
            foreach (var (job, trade) in new[] { (MainJob.Cook, Trade.Food), (MainJob.Alchemist, Trade.Apothecary) })
            {
                var a = new Adventurer(job.ToString()) { Copper = 100000, Bread = 20, Potions = 20 };
                a.SetMainJobLevel(job, 1);
                g.Adventurers.Add(a);
                var shop = new Home { Owner = a, Plot = g.Homes.Count, IsShop = true, Trade = trade };
                g.Homes.Add(shop);
                shop.ShopStock["piel_lobo"] = 20;
                shop.ShopStock["seda_arana"] = 20;
                g.RefillSaleList(shop);
                g.StockFoodShop(a);
                g.StockApothecaryShop(a);
                Assert.AreEqual(Guild.ShopOwnProductUnits, shop.ShopForSale.GetValueOrDefault(trade == Trade.Food ? NeedsTuning.BreadId : Guild.PotionId), trade.ToString());
                Assert.AreEqual(Guild.ShopSaleUnits, shop.ShopForSale.Values.Sum(), trade.ToString());
            }
        }

        // Each adventurer buys one in their life; the tanner went on buying pelts for packs that filled its list for ever.
        [Test]
        public void ATannerStopsAtAFewBigPacks()
        {
            var g = new Guild { Story = RealData() };
            var a = new Adventurer("Curt") { Copper = 100000 };
            g.Adventurers.Add(a);
            var shop = new Home { Owner = a, IsShop = true, Trade = Trade.Tanner };
            g.Homes.Add(shop);
            shop.ShopStock[Guild.BigPackId] = 12;
            shop.ShopStock["hierbas"] = 20;
            g.RefillSaleList(shop);
            Assert.AreEqual((Guild.ShopOtherPotionUnits, Guild.ShopSaleUnits - Guild.ShopOtherPotionUnits),
                (shop.ShopForSale.GetValueOrDefault(Guild.BigPackId), shop.ShopForSale.GetValueOrDefault("hierbas")));
            shop.ShopStock["piel_lobo"] = 8;
            shop.ShopStock["seda_arana"] = 4;
            g.Day = 5;
            g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato"); // its workshop opens at dawn
            Assert.AreEqual(8, shop.ShopStock.GetValueOrDefault("piel_lobo"), "no more packs");
        }
    }
}
