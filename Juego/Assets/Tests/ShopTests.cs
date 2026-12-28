using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class ShopTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        [Test]
        public void NpcPicksAndBuysFreeBusinessPlotOnlyAndPaysTill()
        {
            var plan = TownPlan.Generate(1);
            var g = new Guild { PlotPrice = Guild.DefaultPlotPrice, Copper = 100 };
            var noble = plan.Plots.First(p => p.District == District.Noble);
            var outer = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart);

            // Ana can comfortably afford an outer business plot (30000 * 1.5 = 45000), not a noble one (80000 * 1.5 = 120000).
            var ana = new Adventurer("Ana") { Traits = new List<string>(), Copper = 50000 };
            var bram = new Adventurer("Bram") { Traits = new List<string>(), Copper = 50000 };
            g.Adventurers.AddRange(new[] { ana, bram });

            Assert.IsNull(g.PickShopPlotFor(ana, plan), "no business plots marked yet");
            Assert.IsFalse(g.BuyShopPlot(ana, outer.Id, 1, outer.PriceFactor), "cannot buy a residential plot as a shop");

            Assert.IsTrue(g.SetPlotUse(noble.Id, true));
            Assert.IsTrue(g.SetPlotUse(outer.Id, true));

            var picked = g.PickShopPlotFor(ana, plan);
            Assert.IsNotNull(picked);
            Assert.AreEqual(outer.Id, picked.Id);

            int price = g.PriceFor(picked);
            Assert.AreEqual(30000, price);
            Assert.IsTrue(g.BuyShopPlot(ana, picked.Id, 42, TownTuning.PriceFactor(picked.District, true)));

            Assert.AreEqual(50000 - price, ana.Copper);
            Assert.AreEqual(100 + price, g.Copper);
            Assert.AreEqual(price, g.TownIncomeToday);

            var shop = g.ShopOf(ana);
            Assert.IsNotNull(shop);
            Assert.IsTrue(shop.IsShop);
            Assert.AreEqual(HomeStage.Plot, shop.Stage);
            Assert.AreEqual(outer.Id, shop.Plot);
            Assert.IsNull(g.HomeOf(ana), "a shop does not count as a residential home");

            Assert.IsFalse(g.BuyShopPlot(bram, outer.Id, 2, TownTuning.PriceFactor(outer.District, true)), "taken business plot cannot be bought again");
            Assert.IsNull(g.PickShopPlotFor(bram, plan), "no affordable free business plot left");
        }

        [Test]
        public void NobodyOwnsTwoShopsAndHomeOwnerCanOpenOneShop()
        {
            var plan = TownPlan.Generate(2);
            var g = new Guild { PlotPrice = Guild.DefaultPlotPrice };
            var homePlot = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart);
            var biz1 = plan.Plots.Where(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart && p.Id != homePlot.Id).ElementAt(0);
            var biz2 = plan.Plots.Where(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart && p.Id != homePlot.Id).ElementAt(1);

            var ana = new Adventurer("Ana") { Traits = new List<string>(), Copper = 200000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, homePlot.Id, 1, homePlot.PriceFactor));
            Assert.IsNotNull(g.HomeOf(ana));

            Assert.IsTrue(g.SetPlotUse(biz1.Id, true));
            Assert.IsTrue(g.SetPlotUse(biz2.Id, true));

            var picked = g.PickShopPlotFor(ana, plan);
            Assert.IsNotNull(picked);
            Assert.IsTrue(g.BuyShopPlot(ana, picked.Id, 7, TownTuning.PriceFactor(picked.District, true)));

            Assert.IsNotNull(g.HomeOf(ana));
            Assert.IsNotNull(g.ShopOf(ana));
            Assert.AreNotEqual(g.HomeOf(ana).Plot, g.ShopOf(ana).Plot);

            Assert.IsNull(g.PickShopPlotFor(ana, plan), "already owns one shop");
            int otherBiz = picked.Id == biz1.Id ? biz2.Id : biz1.Id;
            Assert.IsFalse(g.BuyShopPlot(ana, otherBiz, 8, TownTuning.PriceFactor(District.Outer, true)), "nobody owns two shops");
        }

        [Test]
        public void UnsoldLootGoesToOwnerShopStockUpToCapKeepingBuildingMaterials()
        {
            var plan = TownPlan.Generate(3);
            var g = new Guild { Story = RealData(), Copper = 1000 };
            var biz = plan.Plots.First(p => p.Band < TownTuning.OpenBandsAtStart);
            var homePlot = plan.Plots.First(p => p.Band < TownTuning.OpenBandsAtStart && p.Id != biz.Id);
            g.SetPlotUse(biz.Id, true);

            var ana = new Adventurer("Ana") { Copper = 200000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyShopPlot(ana, biz.Id, 1, TownTuning.PriceFactor(biz.District, true)));
            Assert.IsTrue(g.BuyPlot(ana, homePlot.Id, 2, homePlot.PriceFactor));
            var shop = g.ShopOf(ana);

            // 1. NotBought goes to ShopStock (and RefillSaleList moves up to ShopSaleUnits to ShopForSale),
            // while needed building materials move to the home chest.
            g.SetUse("gel_slime", ResourceUse.NotBought);
            g.SetUse(Guild.WoodId, ResourceUse.NotBought);
            ana.Pack["gel_slime"] = 5;
            ana.Pack[Guild.WoodId] = Guild.HouseWood + 3;
            g.SellPack(ana);
            Assert.AreEqual(5, shop.ShopForSale["gel_slime"]);
            Assert.AreEqual(3, shop.ShopForSale[Guild.WoodId]);
            Assert.IsEmpty(shop.ShopStock);
            Assert.IsFalse(ana.Pack.ContainsKey("gel_slime"));
            Assert.AreEqual(Guild.HouseWood, g.HomeOf(ana).Chest[Guild.WoodId], "needed building materials move to chest");
            Assert.AreEqual(Guild.HouseWood, g.Owned(ana, Guild.WoodId));

            // 2. NoMoney and Full stock send unsold units to ShopStock up to ShopStockCap (with up to ShopSaleUnits in ShopForSale).
            g.Copper = 0;
            ana.Pack["piel_lobo"] = 10; // 8 in ShopForSale + 10 = 18 -> 15 in ShopForSale, 3 in ShopStock
            g.SellPack(ana);
            Assert.AreEqual(Guild.ShopSaleUnits, shop.ShopForSale.Values.Sum());
            Assert.AreEqual(3, shop.ShopStock["piel_lobo"]);
            Assert.IsFalse(ana.Pack.ContainsKey("piel_lobo"));

            g.Copper = 100000;
            g.Stock["esporas"] = Guild.BaseStockCapacity;
            ana.Pack["mineral_cobre"] = 45; // 3 + 45 = 48 -> capped at 40 in deposit (37 moved, 8 <= PackCapacity left in pack)
            g.SellPack(ana);
            Assert.AreEqual(Guild.ShopStockCap, shop.ShopStock.Values.Sum());
            Assert.AreEqual(37, shop.ShopStock["mineral_cobre"]);
            Assert.AreEqual(8, ana.Pack["mineral_cobre"], "excess over ShopStockCap within PackCapacity remains in Pack for dawn merchant");
        }

        [Test]
        public void BuyAtShopPaysOwnerMarkupPriceAndNeverBuysFromOwnShop()
        {
            var plan = TownPlan.Generate(4);
            var g = new Guild { Story = RealData() };
            var biz = plan.Plots.First(p => p.Band < TownTuning.OpenBandsAtStart);
            g.SetPlotUse(biz.Id, true);

            var owner = new Adventurer("Ana") { Copper = 100000 };
            var buyer = new Adventurer("Bram") { Copper = 1000 };
            g.Adventurers.AddRange(new[] { owner, buyer });
            Assert.IsTrue(g.BuyShopPlot(owner, biz.Id, 1, TownTuning.PriceFactor(biz.District, true)));

            var pelt = g.Story.FindResource("piel_lobo");
            int expectedPrice = (int)Math.Round(pelt.Price * Guild.ShopMarkupOverPrice, MidpointRounding.AwayFromZero);
            g.ShopOf(owner).ShopForSale[pelt.Id] = 3;

            // Owner never buys from own shop.
            for (int seed = 0; seed < 50; seed++)
                Assert.IsNull(g.BuyAtShop(owner, new Random(seed)));
            Assert.AreEqual(3, g.ShopOf(owner).ShopForSale[pelt.Id]);

            // Buyer without enough money buys nothing.
            var broke = new Adventurer("Sen") { Copper = expectedPrice - 1 };
            for (int seed = 0; seed < 50; seed++)
                Assert.IsNull(g.BuyAtShop(broke, new Random(seed)));

            // Find a seed that triggers the purchase (ShopBuyChance = 0.3).
            int ownerBefore = owner.Copper, buyerBefore = buyer.Copper, tillBefore = g.Copper;
            (Adventurer owner, Resource resource, int price)? sale = null;
            for (int seed = 0; seed < 50 && !sale.HasValue; seed++)
                sale = g.BuyAtShop(buyer, new Random(seed));

            Assert.IsTrue(sale.HasValue);
            Assert.AreEqual((owner, pelt, expectedPrice), sale.Value);
            Assert.AreEqual(ownerBefore + expectedPrice, owner.Copper);
            Assert.AreEqual(buyerBefore - expectedPrice, buyer.Copper);
            Assert.AreEqual(tillBefore, g.Copper, "money goes directly to the shop owner");
            Assert.AreEqual(2, g.ShopOf(owner).ShopForSale[pelt.Id]);
            Assert.AreEqual(1, buyer.Pack[pelt.Id]);
        }

        [Test]
        public void ShopsAndStockSurviveSaveRoundTripAndOlderSavesLoadWithNoShops()
        {
            var plan = TownPlan.Generate(5);
            var g = new Guild { Story = RealData() };
            var homePlot = plan.Plots[0];
            var bizPlot = plan.Plots[1];
            g.SetPlotUse(bizPlot.Id, true);

            var ana = new Adventurer("Ana") { Copper = 200000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, homePlot.Id, 11, homePlot.PriceFactor));
            g.HomeOf(ana).Stage = HomeStage.Cottage;
            g.HomeOf(ana).Chest[Guild.WoodId] = 4;
            Assert.IsTrue(g.BuyShopPlot(ana, bizPlot.Id, 22, TownTuning.PriceFactor(bizPlot.District, true)));
            g.ShopOf(ana).ShopStock["piel_lobo"] = 5;
            g.ShopOf(ana).ShopForSale["gel_slime"] = 2;

            var json = SaveFormat.Write(SaveFormat.Capture(g));
            var read = SaveFormat.Read(json);
            Assert.AreEqual(SaveFormat.Version, read.Version);

            var restored = SaveFormat.Restore(read);
            var rAna = restored.Adventurers[0];
            var rHome = restored.HomeOf(rAna);
            var rShop = restored.ShopOf(rAna);
            Assert.IsNotNull(rHome);
            Assert.IsNotNull(rShop);
            Assert.IsFalse(rHome.IsShop);
            Assert.AreEqual((homePlot.Id, HomeStage.Cottage, 11), (rHome.Plot, rHome.Stage, rHome.Seed));
            Assert.AreEqual(4, rHome.Chest[Guild.WoodId]);
            Assert.IsTrue(rShop.IsShop);
            Assert.AreEqual((bizPlot.Id, HomeStage.Plot, 22), (rShop.Plot, rShop.Stage, rShop.Seed));
            Assert.AreEqual(5, rShop.ShopStock["piel_lobo"]);
            Assert.AreEqual(2, rShop.ShopForSale["gel_slime"]);
            Assert.IsTrue(restored.IsBusiness(bizPlot.Id));

            // Older save (version 14): no shops.
            const string v14Json = "{\"Version\":14,\"Adventurers\":[{\"Name\":\"Ana\"}],\"Homes\":[{\"Owner\":0,\"Plot\":0,\"Stage\":3,\"Seed\":10}]}";
            var v14Data = SaveFormat.Read(v14Json);
            Assert.AreEqual(SaveFormat.Version, v14Data.Version);
            Assert.IsFalse(v14Data.Homes[0].IsShop);
            Assert.IsNull(v14Data.Homes[0].ShopStock);
            Assert.IsNull(v14Data.Homes[0].Chest);
            Assert.IsNull(v14Data.Homes[0].ShopForSale);

            var v14Guild = SaveFormat.Restore(v14Data);
            Assert.AreEqual(1, v14Guild.Homes.Count);
            Assert.IsFalse(v14Guild.Homes[0].IsShop);
            Assert.IsEmpty(v14Guild.Homes[0].ShopStock);
            Assert.IsEmpty(v14Guild.Homes[0].Chest);
            Assert.IsEmpty(v14Guild.Homes[0].ShopForSale);
            Assert.IsNull(v14Guild.ShopOf(v14Guild.Adventurers[0]));
        }

        [Test]
        public void IsMerchantShareNear25PercentAndNeverForViewers()
        {
            int merchants = 0;
            for (int i = 0; i < 1000; i++)
            {
                var a = new Adventurer($"Aventurero {i}");
                bool m = Guild.IsMerchant(a);
                Assert.AreEqual(m, Guild.IsMerchant(new Adventurer(a.Name)), "stable from the name");
                if (m) merchants++;
            }
            Assert.GreaterOrEqual(merchants, 200, "merchant share too low: " + merchants);
            Assert.LessOrEqual(merchants, 300, "merchant share too high: " + merchants);

            string merchantName = Enumerable.Range(0, 100).Select(i => $"NPC{i}").First(n => Guild.IsMerchant(new Adventurer(n)));
            Assert.IsFalse(Guild.IsMerchant(new Adventurer(merchantName) { ViewerId = "viewer-1" }));
            Assert.IsFalse(Guild.IsMerchant(null));
        }

        [Test]
        public void MerchantBuysShopWithDownPaymentAndNonMerchantNeedsFullPrice()
        {
            var plan = TownPlan.Generate(6);
            var g = new Guild { PlotPrice = Guild.DefaultPlotPrice, Copper = 500 };
            var outer = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart);
            g.SetPlotUse(outer.Id, true);

            double factor = TownTuning.PriceFactor(outer.District, true);
            int price = g.PriceFor(factor);
            int down = Guild.ShopDownPaymentFor(price);
            Assert.AreEqual(30000, price);
            Assert.AreEqual(10000, down);

            string merchantName = Enumerable.Range(0, 100).Select(i => $"NPC{i}").First(n => Guild.IsMerchant(new Adventurer(n)));
            string nonMerchantName = Enumerable.Range(0, 100).Select(i => $"NPC{i}").First(n => !Guild.IsMerchant(new Adventurer(n)));

            var nonMerchant = new Adventurer(nonMerchantName) { Traits = new List<string>(), Copper = price - 1 };
            Assert.IsNull(g.PickShopPlotFor(nonMerchant, plan), "non-merchant still needs full price comfortably");
            Assert.IsFalse(g.BuyShopPlot(nonMerchant, outer.Id, 1, factor), "non-merchant cannot buy with less than full price");

            int comfortableDown = (int)Math.Ceiling(down * Guild.BuyComfort);
            var merchant = new Adventurer(merchantName) { Traits = new List<string>(), Copper = comfortableDown };
            var picked = g.PickShopPlotFor(merchant, plan);
            Assert.IsNotNull(picked);
            Assert.AreEqual(outer.Id, picked.Id);
            Assert.IsTrue(g.BuyShopPlot(merchant, outer.Id, 2, factor));

            Assert.AreEqual(comfortableDown - down, merchant.Copper);
            Assert.AreEqual(500 + down, g.Copper);
            Assert.AreEqual(down, g.TownIncomeToday);

            var shop = g.ShopOf(merchant);
            Assert.IsNotNull(shop);
            Assert.AreEqual(price - down, shop.Owed);

            // Burying a merchant whose shop still has Owed removes the shop and frees the plot.
            g.Bury(merchant);
            Assert.IsNull(g.ShopOf(merchant));
            Assert.IsFalse(g.PlotTaken(outer.Id));
        }

        [Test]
        public void PayInstallmentPaysHalfOfEarningsUpToOwedToTill()
        {
            var plan = TownPlan.Generate(7);
            var g = new Guild { PlotPrice = Guild.DefaultPlotPrice, Copper = 1000 };
            var outer = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart);
            g.SetPlotUse(outer.Id, true);

            string merchantName = Enumerable.Range(0, 100).Select(i => $"NPC{i}").First(n => Guild.IsMerchant(new Adventurer(n)));
            var merchant = new Adventurer(merchantName) { Traits = new List<string>(), Copper = 20000 };
            g.Adventurers.Add(merchant);
            Assert.IsTrue(g.BuyShopPlot(merchant, outer.Id, 1, TownTuning.PriceFactor(outer.District, true)));

            var shop = g.ShopOf(merchant);
            Assert.AreEqual(20000, shop.Owed);
            int mCopper = merchant.Copper, till = g.Copper, income = g.TownIncomeToday;

            int paid1 = g.PayInstallment(merchant, 1000);
            Assert.AreEqual(500, paid1);
            Assert.AreEqual(mCopper - 500, merchant.Copper);
            Assert.AreEqual(till + 500, g.Copper);
            Assert.AreEqual(income + 500, g.TownIncomeToday);
            Assert.AreEqual(19500, shop.Owed);

            merchant.Copper = 50000;
            int paid2 = g.PayInstallment(merchant, 50000);
            Assert.AreEqual(19500, paid2);
            Assert.AreEqual(0, shop.Owed);
            Assert.AreEqual(50000 - 19500, merchant.Copper);
            Assert.AreEqual(till + 500 + 19500, g.Copper);

            Assert.AreEqual(0, g.PayInstallment(merchant, 1000), "no payment once Owed is 0");
            Assert.AreEqual(0, g.PayInstallment(new Adventurer("Ana") { Copper = 5000 }, 1000), "no shop, no payment");
        }

        [Test]
        public void ShopOwedSurvivesSaveRoundTripAndOlderSavesLoadZeroOwed()
        {
            var plan = TownPlan.Generate(8);
            var g = new Guild { Story = RealData(), PlotPrice = Guild.DefaultPlotPrice };
            var outer = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart);
            g.SetPlotUse(outer.Id, true);

            string merchantName = Enumerable.Range(0, 100).Select(i => $"NPC{i}").First(n => Guild.IsMerchant(new Adventurer(n)));
            var merchant = new Adventurer(merchantName) { Copper = 20000 };
            g.Adventurers.Add(merchant);
            Assert.IsTrue(g.BuyShopPlot(merchant, outer.Id, 5, TownTuning.PriceFactor(outer.District, true)));
            int expectedOwed = g.ShopOf(merchant).Owed;
            Assert.Greater(expectedOwed, 0);

            var json = SaveFormat.Write(SaveFormat.Capture(g));
            var read = SaveFormat.Read(json);
            Assert.AreEqual(SaveFormat.Version, read.Version);
            var restored = SaveFormat.Restore(read);
            Assert.AreEqual(expectedOwed, restored.ShopOf(restored.Adventurers[0]).Owed);

            // Older save (version 15): Owed defaults to 0.
            const string v15Json = "{\"Version\":15,\"Adventurers\":[{\"Name\":\"Ana\"}],\"Homes\":[{\"Owner\":0,\"Plot\":1,\"Stage\":0,\"Seed\":5,\"IsShop\":true}]}";
            var v15Data = SaveFormat.Read(v15Json);
            Assert.AreEqual(SaveFormat.Version, v15Data.Version);
            Assert.AreEqual(0, v15Data.Homes[0].Owed);
            var v15Guild = SaveFormat.Restore(v15Data);
            Assert.AreEqual(0, v15Guild.ShopOf(v15Guild.Adventurers[0]).Owed);
        }

        [Test]
        public void BossBuysAtShopTransfersCopperAndStockAndRejectsInvalidCases()
        {
            var plan = TownPlan.Generate(9);
            var g = new Guild { Story = RealData(), Copper = 1000 };
            var outer = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart);
            g.SetPlotUse(outer.Id, true);

            var owner = new Adventurer("Ana") { Copper = 200000 };
            g.Adventurers.Add(owner);
            Assert.IsTrue(g.BuyShopPlot(owner, outer.Id, 3, TownTuning.PriceFactor(outer.District, true)));
            var shop = g.ShopOf(owner);

            var pelt = g.Story.FindResource("piel_lobo");
            int unitPrice = Guild.ShopSellPrice(pelt);
            Assert.AreEqual((int)Math.Round(pelt.Price * Guild.ShopMarkupOverPrice, MidpointRounding.AwayFromZero), unitPrice);

            shop.ShopForSale[pelt.Id] = 6;
            int ownerBefore = owner.Copper;
            int tillBefore = g.Copper;

            // Copper moves from guild to owner and stock moves from shop sale list to guild.
            Assert.IsTrue(g.BossBuysAtShop(shop, pelt, 4));
            Assert.AreEqual(tillBefore - unitPrice * 4, g.Copper);
            Assert.AreEqual(ownerBefore + unitPrice * 4, owner.Copper);
            Assert.AreEqual(2, shop.ShopForSale[pelt.Id]);
            Assert.AreEqual(4, g.Stock[pelt.Id]);

            // Fails without enough stock (asks for 3 when 2 remain).
            int tillMid = g.Copper, ownerMid = owner.Copper;
            Assert.IsFalse(g.BossBuysAtShop(shop, pelt, 3));
            Assert.AreEqual(tillMid, g.Copper);
            Assert.AreEqual(ownerMid, owner.Copper);
            Assert.AreEqual(2, shop.ShopForSale[pelt.Id]);
            Assert.AreEqual(4, g.Stock[pelt.Id]);

            // Fails without enough copper.
            g.Copper = unitPrice * 2 - 1;
            Assert.IsFalse(g.BossBuysAtShop(shop, pelt, 2));
            Assert.AreEqual(unitPrice * 2 - 1, g.Copper);
            Assert.AreEqual(ownerMid, owner.Copper);
            Assert.AreEqual(2, shop.ShopForSale[pelt.Id]);
            Assert.AreEqual(4, g.Stock[pelt.Id]);

            // Fails if purchase would exceed StockCapacity.
            g.Copper = 10000;
            g.Stock["esporas"] = Guild.BaseStockCapacity - 4 - 1; // total StockUnits = StockCapacity - 1
            Assert.IsFalse(g.BossBuysAtShop(shop, pelt, 2));
            Assert.AreEqual(10000, g.Copper);
            Assert.AreEqual(ownerMid, owner.Copper);
            Assert.AreEqual(2, shop.ShopForSale[pelt.Id]);
            Assert.AreEqual(4, g.Stock[pelt.Id]);

            // Buying the 1 unit that fits succeeds; buying the last remaining unit clears the shop entry.
            Assert.IsTrue(g.BossBuysAtShop(shop, pelt, 1));
            Assert.AreEqual(10000 - unitPrice, g.Copper);
            Assert.AreEqual(ownerMid + unitPrice, owner.Copper);
            Assert.AreEqual(1, shop.ShopForSale[pelt.Id]);
            Assert.AreEqual(5, g.Stock[pelt.Id]);
            Assert.AreEqual(Guild.BaseStockCapacity, g.StockUnits);

            g.Stock.Remove("esporas");
            Assert.IsTrue(g.BossBuysAtShop(shop, pelt, 1));
            Assert.IsFalse(shop.ShopForSale.ContainsKey(pelt.Id));
            Assert.AreEqual(6, g.Stock[pelt.Id]);

            // Fails for a shop without an owner or non-positive units.
            var unownedShop = new Home { IsShop = true, Owner = null };
            unownedShop.ShopForSale[pelt.Id] = 5;
            g.Stock.Clear();
            Assert.IsFalse(g.BossBuysAtShop(unownedShop, pelt, 1));
            Assert.IsFalse(g.BossBuysAtShop(shop, pelt, 0));
            Assert.IsFalse(g.BossBuysAtShop(shop, pelt, -1));
        }

        [Test]
        public void HomelessHaulOverPackCapacitySellsOverflowToMerchantImmediately()
        {
            var g = new Guild { Story = RealData(), Seed = 1, Day = 1, Copper = 0 };
            var ana = new Adventurer("Ana");
            g.Adventurers.Add(ana);
            var pelt = g.Story.FindResource("piel_lobo");
            g.SetUse(pelt.Id, ResourceUse.NotBought);

            var haul = new Haul { Items = { (pelt, 15) } };
            g.HandIn(haul, new[] { ana });

            Assert.AreEqual(Guild.PackCapacity, ana.Pack.Values.Sum());
            Assert.AreEqual(Guild.PackCapacity, ana.Pack[pelt.Id]);
            int overflow = 15 - Guild.PackCapacity;
            int expectedPay = (int)(overflow * g.PriceToday(pelt) * Guild.MerchantPrice);
            Assert.AreEqual(expectedPay, ana.Copper);
            Assert.AreEqual(overflow, g.ResourcesToMerchantToday);
            Assert.AreEqual(expectedPay, g.ResourceMerchantPaidToday);
        }

        [Test]
        public void RefillSaleListTakesAtMostShopSaleUnitsMostExpensiveFirstAndBuyAtShopIgnoresDeposit()
        {
            var plan = TownPlan.Generate(10);
            var g = new Guild { Story = RealData(), Copper = 0 };
            var biz = plan.Plots.First(p => p.Band < TownTuning.OpenBandsAtStart);
            g.SetPlotUse(biz.Id, true);
            var owner = new Adventurer("Ana") { Copper = 200000 };
            var buyer = new Adventurer("Bram") { Copper = 50000 };
            g.Adventurers.AddRange(new[] { owner, buyer });
            Assert.IsTrue(g.BuyShopPlot(owner, biz.Id, 1, TownTuning.PriceFactor(biz.District, true)));
            var shop = g.ShopOf(owner);
            g.Copper = 0; // the plot sale paid the till; empty it so the guild buys nothing

            var ordered = g.Story.Resources.OrderByDescending(r => r.Price).ThenBy(r => r.Id, StringComparer.Ordinal).ToList();
            var expensive = ordered[0];
            var medium = ordered[1];
            var cheap = ordered[ordered.Count - 1];
            Assert.Greater(expensive.Price, cheap.Price);

            owner.Pack[cheap.Id] = 10;
            owner.Pack[medium.Id] = 8;
            owner.Pack[expensive.Id] = 10;
            g.SellPack(owner); // guild has 0 copper -> all 28 move to deposit, then RefillSaleList fills 15 most expensive first

            Assert.AreEqual(Guild.ShopSaleUnits, shop.ShopForSale.Values.Sum());
            Assert.AreEqual(10, shop.ShopForSale[expensive.Id]);
            Assert.AreEqual(5, shop.ShopForSale[medium.Id]);
            Assert.IsFalse(shop.ShopForSale.ContainsKey(cheap.Id));
            Assert.AreEqual(3, shop.ShopStock[medium.Id]);
            Assert.AreEqual(10, shop.ShopStock[cheap.Id]);

            // BuyAtShop never touches ShopStock when ShopForSale is empty.
            shop.ShopForSale.Clear();
            for (int seed = 0; seed < 50; seed++)
                Assert.IsNull(g.BuyAtShop(buyer, new Random(seed)));
            Assert.AreEqual(3, shop.ShopStock[medium.Id]);
            Assert.AreEqual(10, shop.ShopStock[cheap.Id]);
        }

        [Test]
        public void HouseMaterialsMoveToChestAndFoundationTakesFromChestFirst()
        {
            var g = new Guild { Story = RealData(), Copper = 100 };
            var ana = new Adventurer("Ana") { Copper = 50000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, 0, 1));
            var home = g.HomeOf(ana);

            ana.Pack[Guild.WoodId] = Guild.HouseWood;
            ana.Pack[Guild.StoneId] = Guild.HouseStone - 3;
            g.SellPack(ana);
            Assert.IsEmpty(ana.Pack);
            Assert.AreEqual(Guild.HouseWood, home.Chest[Guild.WoodId]);
            Assert.AreEqual(Guild.HouseStone - 3, home.Chest[Guild.StoneId]);

            // Remaining 3 stone stay in pack; StartBuilding takes 7 from chest and 3 from pack.
            ana.Pack[Guild.StoneId] = 4;
            Assert.IsTrue(g.StartBuilding(ana));
            Assert.IsFalse(home.Chest.ContainsKey(Guild.WoodId));
            Assert.IsFalse(home.Chest.ContainsKey(Guild.StoneId));
            Assert.AreEqual(1, ana.Pack[Guild.StoneId]);
        }

        [Test]
        public void DefeatTakesOnlyFromWhatTheyCarryKeepingChestAndShop()
        {
            var plan = TownPlan.Generate(11);
            var g = new Guild { Story = RealData() };
            var homePlot = plan.Plots[0];
            var bizPlot = plan.Plots[1];
            g.SetPlotUse(bizPlot.Id, true);

            var ana = new Adventurer("Ana") { Copper = 200000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, homePlot.Id, 1, homePlot.PriceFactor));
            Assert.IsTrue(g.BuyShopPlot(ana, bizPlot.Id, 2, TownTuning.PriceFactor(bizPlot.District, true)));

            var home = g.HomeOf(ana);
            var shop = g.ShopOf(ana);
            ana.Pack["piel_lobo"] = 4;
            home.Chest[Guild.WoodId] = 6;
            shop.ShopStock["gel_slime"] = 5;
            shop.ShopForSale["esporas"] = 3;

            var hard = g.Dungeon(Rank.E, Mission.MaxDifficulty, "Abismo"); // one rank above: the highest Ana may take, and the only kind that can defeat her
            Outcome defeat = null;
            for (int seed = 0; seed < 500 && defeat == null; seed++)
            {
                ana.Gear = 100;
                ana.Pack["piel_lobo"] = 4;
                var o = g.ResolveAlone(ana, hard, new Random(seed));
                if (o.Result == MissionResult.Defeat) defeat = o;
            }
            Assert.IsNotNull(defeat);
            var theft = defeat.Stolen.Single();
            Assert.AreEqual(theft.ResourceId == "piel_lobo" ? 3 : 4, ana.Pack["piel_lobo"]);
            Assert.AreEqual(6, home.Chest[Guild.WoodId]);
            Assert.AreEqual(5, shop.ShopStock["gel_slime"]);
            Assert.AreEqual(3, shop.ShopForSale["esporas"]);
        }

        [Test]
        public void Version20SaveWithShopLoadsWithFilledSaleListAndEmptyChest()
        {
            const string v20Json = "{\"Version\":20,\"Adventurers\":[{\"Name\":\"Ana\"}],"
                + "\"Homes\":[{\"Owner\":0,\"Plot\":0,\"Stage\":0,\"Seed\":1,\"IsShop\":false},"
                + "{\"Owner\":0,\"Plot\":1,\"Stage\":0,\"Seed\":2,\"IsShop\":true,\"ShopStock\":[{\"Id\":\"piel_lobo\",\"Units\":8},{\"Id\":\"mineral_cobre\",\"Units\":12}]}]}";

            var data = SaveFormat.Read(v20Json);
            Assert.AreEqual(SaveFormat.Version, data.Version);

            var restored = SaveFormat.Restore(data, RealData());
            var ana = restored.Adventurers[0];
            var home = restored.HomeOf(ana);
            var shop = restored.ShopOf(ana);

            Assert.IsEmpty(home.Chest);
            Assert.AreEqual(Guild.ShopSaleUnits, shop.ShopForSale.Values.Sum());
            Assert.AreEqual(5, shop.ShopStock.Values.Sum());
        }
    }
}
