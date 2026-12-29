using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
#if UNITY_5_3_OR_NEWER
using Object = UnityEngine.Object;
#endif
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    // Named resources sold to the Crown, plots and houses (Guild.Town.cs), their save, and the town's generated pieces.
    public class TownTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        // The return line says "they keep N (they wait for the Boss at the counter)": it counted what had just been sold for want of room.
        [Test]
        public void WhatTheReturnLineSaysTheyKeepIsStillInTheirPack()
        {
            var g = new Guild { Copper = 1000, Story = RealData(), CounterApprovalNeeded = true };
            var a = new Adventurer("Mira") { Water = 1, Traits = new List<string>() };
            g.Adventurers.Add(a);
            a.Pack[Guild.WoodId] = 8;
            var h = new Haul();
            h.Items.Add((g.Story.FindResource(Guild.StoneId), 8));
            g.HandIn(h, new[] { a });

            Assert.IsTrue(h.AwaitsBoss);
            Assert.AreEqual(a.Pack.Values.Sum(), h.Kept);
            Assert.AreEqual(16, h.Kept + h.SoldAway);
            Assert.Greater(h.SoldAway, 0);
        }

        // Four apples to eat and nine hides that wait for the Boss: what does not fit is hides, not the food the line says they keep.
        [Test]
        public void WhatDoesNotFitGoesBeforeTheFoodTheyKeep()
        {
            var g = new Guild { Copper = 5000, Story = RealData(), CounterApprovalNeeded = true };
            var a = new Adventurer("Mira") { Traits = new List<string>() };
            g.Adventurers.Add(a);
            a.Pack[ForestLootTuning.AppleId] = NeedsTuning.KeepForaged;
            var h = new Haul();
            h.Items.Add((g.Story.FindResource("piel_lobo"), 9));
            g.HandIn(h, new[] { a });

            Assert.AreEqual((NeedsTuning.KeepForaged, NeedsTuning.KeepForaged), (h.ToEat, a.Pack[ForestLootTuning.AppleId]));
            Assert.Greater(h.SoldAway, 0);
            Assert.AreEqual(9, h.Kept + h.SoldAway);
        }

        [Test]
        public void EveryEnemyAndDropOfTheDataNamesAResourceWithAPrice()
        {
            var data = RealData();
            Assert.GreaterOrEqual(data.Resources.Count, 15);
            Assert.AreEqual(data.Resources.Count, data.Resources.Select(r => r.Id).Distinct().Count(), "ids are unique");
            foreach (var e in data.Enemies) Assert.IsNotNull(data.FindResource(e.Drop), $"{e.One} drops nothing known");
            foreach (var p in data.Places.Where(p => p.Drop != null)) Assert.IsNotNull(data.FindResource(p.Drop), $"{p.Name} drops {p.Drop}");
            // Pricier the higher the tier: the cheapest of each tier above F beats the dearest of F.
            int dearestF = data.Enemies.Where(e => e.Ranks == "F").Max(e => data.FindResource(e.Drop).Price);
            Assert.Greater(data.Enemies.Where(e => e.Ranks == "E").Min(e => data.FindResource(e.Drop).Price), dearestF);
        }

        [Test]
        public void MissionsHandInResourcesFromTheirPlaceAndEnemyMoreForAPartyALittleOnFailure()
        {
            var g = new Guild { Story = RealData() };
            var rng = new Random(7);
            int job = 0, dungeon = 0, failed = 0;
            for (int i = 0; i < 200; i++)
            {
                var j = g.Gather(new Mission("Encargo", Rank.F, false, 100), 1, MissionResult.Success, rng);
                job += j.Items.Where(x => x.resource.Id == j.Enemy.Drop || x.resource.Id == j.Place.Drop).Sum(x => x.units); // the food is on top (CookingTests)
                var d = g.Gather(new Mission("Mazmorra", Rank.F, true, 400), 4, MissionResult.Success, rng);
                dungeon += d.Units;
                failed += g.Gather(new Mission("Mazmorra", Rank.F, true, 400), 4, MissionResult.Failure, rng).Units;
                foreach (var (r, _) in d.Items)
                    Assert.IsTrue(r.Id == d.Enemy.Drop || r.Id == d.Place?.Drop, $"{r.Id} came from neither {d.Enemy.One} nor {d.Place?.Name}");
                g.Stock.Clear(); // room for every haul
            }
            Assert.AreEqual(Guild.JobHaul * 200, job, 40, "a job: JobHaul on average");
            Assert.AreEqual(Guild.DungeonHaul * 4 * 200, dungeon, 200, "a dungeon: DungeonHaul per member");
            Assert.AreEqual(Guild.DungeonHaul * 4 * Guild.FailureHaul * 200, failed, 100, "a failure: a little");

            var e = g.Gather(new Mission("Mazmorra", Rank.E, true, 800), 2, MissionResult.Success, new Random(3));
            Assert.IsTrue(e.Enemy.Ranks.Contains("E"), "the enemy is of the mission's tier");
            Assert.IsTrue(new Guild().Gather(new Mission("Encargo", Rank.F, false, 100), 1, MissionResult.Success, new Random(1)).Items.Count == 0, "no data, no resources");
        }

        [Test]
        public void TheCrownBuysTheStockAtTodaysPriceThatMovesALittleEachDay()
        {
            var g = new Guild { Story = RealData(), Seed = 99, Day = 3 };
            var pelt = g.Story.FindResource("piel_lobo");
            var prices = Enumerable.Range(1, 30).Select(day => g.PriceOn(pelt, day)).ToList();
            Assert.IsTrue(prices.All(p => Math.Abs(p - pelt.Price) <= pelt.Price * Guild.PriceSwing + 0.5), string.Join(",", prices));
            Assert.Greater(prices.Distinct().Count(), 3, "prices move from day to day");
            Assert.AreEqual(prices, Enumerable.Range(1, 30).Select(day => new Guild { Seed = 99 }.PriceOn(pelt, day)).ToList(), "same seed and day, same price");

            g.Stock["piel_lobo"] = 10;
            g.Stock["gel_slime"] = 4;
            g.Stock["ya_no_existe"] = 5; // a resource the data no longer has: worth nothing, kept
            g.ResourceValue = 30;        // loose value from an older save
            int value = 10 * g.PriceToday(pelt) + 4 * g.PriceToday(g.Story.FindResource("gel_slime")) + 30;
            Assert.AreEqual(value, g.StockValue);
            Assert.AreEqual(value, g.SellResources());
            Assert.AreEqual((value, 0, value), (g.Copper, g.ResourceValue, g.ResourceIncomeToday));
            CollectionAssert.AreEqual(new[] { "ya_no_existe" }, g.Stock.Keys);

            // With debt the Crown withholds 25 %, as before.
            g.Stock["piel_lobo"] = 20;
            g.Debt = 1000;
            int sale = 20 * g.PriceToday(pelt);
            Assert.AreEqual(sale - sale / 4, g.SellResources());
            Assert.AreEqual(1000 - sale / 4, g.Debt);
        }

        // The storeroom's button reads «No venderlo a la Corona»: what it marks stays, whatever sells the rest.
        [Test]
        public void WhatIsMarkedNotToBeSoldStaysInTheStoreroom()
        {
            var g = new Guild { Story = RealData(), Seed = 99, Day = 3 };
            g.Stock[Guild.WoodId] = 90;
            g.Stock["gel_slime"] = 10;
            g.Stock[ShowcaseTuning.TorchId] = 5; // goods, never the Crown's
            g.SetUse(Guild.WoodId, ResourceUse.NotBought);
            int gel = 10 * g.PriceToday(g.Story.FindResource("gel_slime"));
            Assert.AreEqual((gel, 10), (g.SaleValue, g.SaleUnits), "what the button promises");
            Assert.AreEqual(gel, g.SellResources());
            Assert.AreEqual((90, 5), (g.Stock[Guild.WoodId], g.Stock[ShowcaseTuning.TorchId]));
            Assert.AreEqual((0, 0, 0), (g.SaleValue, g.SaleUnits, g.SellResources()));

            g.SetUse(Guild.WoodId, ResourceUse.Crown);
            Assert.AreEqual(90, g.SaleUnits);
            Assert.Greater(g.SellResources(), 0, "and it sells again when told to");
            Assert.IsFalse(g.Stock.ContainsKey(Guild.WoodId));
        }

        // The resources belong to whoever brought them: the guild buys them at BuyShare of today's Crown price, the money going
        // from the till to them (the total does not change). What the Boss does not buy, what the till cannot pay for and what does
        // not fit stays in their pack, and the travelling merchant buys it cheaply at dawn.
        [Test]
        public void AdventurersSellTheirResourcesToTheGuildAtTheBuyingPriceTheBossSets()
        {
            var g = new Guild { Story = RealData(), Seed = 1, Day = 1, Copper = 1000 };
            var ana = new Adventurer("Ana");
            var iris = new Adventurer("Iris");
            g.Adventurers.AddRange(new[] { ana, iris });
            var pelt = g.Story.FindResource("piel_lobo");
            var gel = g.Story.FindResource("gel_slime");
            Assert.AreEqual(Guild.DefaultBuyShare, g.BuyShare);
            Assert.AreEqual(Math.Max(1, g.PriceToday(pelt) * Guild.DefaultBuyShare / 100), g.BuyPrice(pelt));

            var h = new Haul { Items = { (pelt, 5), (gel, 2) } };
            int total = g.Copper + ana.Copper + iris.Copper, paid = 5 * g.BuyPrice(pelt) + 2 * g.BuyPrice(gel);
            g.HandIn(h, new[] { ana, iris });
            Assert.AreEqual((7, paid, 0), (h.Bought, h.Paid, h.Kept));
            Assert.AreEqual(total, g.Copper + ana.Copper + iris.Copper, "a transfer: no money made or lost");
            Assert.AreEqual((1000 - paid, paid), (g.Copper, g.PaidForResourcesToday));
            Assert.AreEqual(3 * g.BuyPrice(pelt) + g.BuyPrice(gel), ana.Copper, "dealt round the party: each is paid for what they carried");
            Assert.AreEqual((5, 2), (g.Stock["piel_lobo"], g.Stock["gel_slime"]));
            Assert.IsEmpty(ana.Pack);

            // The Boss's price, within its bounds.
            g.SetBuyShare(5);
            Assert.AreEqual(Guild.MinBuyShare, g.BuyShare);
            g.SetBuyShare(500);
            Assert.AreEqual((Guild.MaxBuyShare, g.PriceToday(pelt)), (g.BuyShare, g.BuyPrice(pelt)), "at the top the guild pays what the Crown pays");
            g.SetBuyShare(Guild.DefaultBuyShare);

            // Not bought: they keep it.
            g.SetUse("gel_slime", ResourceUse.NotBought);
            h = new Haul { Items = { (gel, 3) } };
            g.HandIn(h, new[] { ana });
            Assert.AreEqual((0, 3, true, 3), (h.Bought, h.Kept, h.NotBought, ana.Pack["gel_slime"]));

            // The till cannot pay for all of it: it buys what it can, never going below zero, and they keep the rest.
            g.Copper = g.BuyPrice(pelt) * 2 + 1;
            total = g.Copper + iris.Copper;
            h = new Haul { Items = { (pelt, 4) } };
            g.HandIn(h, new[] { iris });
            Assert.AreEqual((2, 2, true, 1), (h.Bought, h.Kept, h.NoMoney, g.Copper));
            Assert.AreEqual(total, g.Copper + iris.Copper);
            Assert.AreEqual(2, iris.Pack["piel_lobo"]);

            // The stock is full: what does not fit stays with them.
            g.Copper = 100000;
            g.Stock["hueso_antiguo"] = Guild.BaseStockCapacity - g.StockUnits - 1;
            h = new Haul();
            g.SellPack(iris, h);
            Assert.AreEqual((1, 1, true, Guild.BaseStockCapacity), (h.Bought, h.Kept, h.Full, g.StockUnits));

            // At dawn the merchant buys whatever they still carry, at MerchantPrice of the new day's price, with money from outside.
            int before = ana.Copper + iris.Copper, till = g.Copper;
            var dawn = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            int expected = (int)(3 * g.PriceToday(gel) * Guild.MerchantPrice) + (int)(1 * g.PriceToday(pelt) * Guild.MerchantPrice);
            Assert.AreEqual((4, expected), (dawn.MerchantUnits, dawn.MerchantPaid));
            Assert.AreEqual(before + expected, ana.Copper + iris.Copper);
            Assert.AreEqual(till, g.Copper, "the till pays nothing for it");
            Assert.IsTrue(ana.Pack.Count == 0 && iris.Pack.Count == 0, "nothing piles up");
        }

        // Resource listings sell directly from Stock at the Boss's unit price while the guild shop is open, exclude listed
        // resources from Crown sales, and respect SuppliesPerDay, AcceptedMarkup, most-units-first tie-breaking and Goods rejection.
        [Test]
        public void ListedResourcesSellFromStockExcludeCrownAndRespectShopOpenAndDemand()
        {
            var g = new Guild { Story = RealData(), Seed = 1, Day = 1, Copper = 2000 };
            var pelt = g.Story.FindResource("piel_lobo");
            var gel = g.Story.FindResource("gel_slime");
            var bone = g.Story.FindResource("hueso_antiguo");
            g.Stock["piel_lobo"] = 15;
            g.Stock["gel_slime"] = 10;

            g.SetUse("piel_lobo", ResourceUse.Shop);
            Assert.AreEqual(ResourceUse.Crown, g.UseOf("piel_lobo"), "SetUse with Shop is ignored");
            Assert.IsFalse(g.ListResource(null));
            Assert.IsFalse(g.ListResource("piel_lobo", 0), "price must be at least 1");
            Assert.IsFalse(g.ListResource(ShowcaseTuning.FullCanteenId), "water is not displayed");
            Assert.IsFalse(g.SetListingPrice("piel_lobo", 10), "cannot change price of unlisted resource");

            // Listing uses DefaultStallPrice by default and excludes the resource from Crown sales.
            Assert.IsTrue(g.ListResource("piel_lobo"));
            Assert.IsTrue(g.IsListed("piel_lobo"));
            Assert.AreEqual(g.DefaultStallPrice(pelt), g.ListingPrice("piel_lobo"));
            Assert.AreEqual(ResourceUse.Shop, g.UseOf("piel_lobo"));
            Assert.AreEqual((15, false), (g.OnShelf("piel_lobo"), g.Stock.ContainsKey("piel_lobo")), "from the storeroom to its slot");

            int sale = 10 * g.PriceToday(gel);
            Assert.AreEqual((sale, sale), (g.SaleValue, g.SellResources()));
            Assert.AreEqual(15, g.OnShelf("piel_lobo"), "listed resource is not sold to the Crown");
            Assert.IsFalse(g.Stock.ContainsKey("gel_slime"));

            var crowd = Enumerable.Range(0, 12).Select(i => new Adventurer($"Cliente {i}") { Copper = 1000, Traits = new List<string>() }).ToList();
            g.Adventurers.AddRange(crowd);
            int unitPrice = g.PriceToday(pelt);
            Assert.IsTrue(g.SetListingPrice("piel_lobo", unitPrice));
            Assert.IsFalse(g.SetListingPrice("piel_lobo", 0), "price must stay at least 1");

            // Closed guild shop prevents BuySupplies.
            Assert.IsFalse(g.GuildShopOpen);
            Assert.IsNull(g.BuySupplies(crowd[0], out int closedPrice));
            Assert.AreEqual(0, closedPrice);
            Assert.AreEqual(15, g.OnShelf("piel_lobo"));

            // Open shop: price above every adventurer's accepted markup still prevents purchases.
            g.BossAtShop = true;
            Assert.IsTrue(g.SetListingPrice("piel_lobo", g.PriceToday(pelt) * 10));
            Assert.IsNull(g.BuySupplies(crowd[0], out int refusedPrice));
            Assert.AreEqual(0, refusedPrice);
            Assert.AreEqual(15, g.OnShelf("piel_lobo"));

            // At today's base price (0 % markup), everyone accepts it and buys until the slot is empty.
            Assert.IsTrue(g.SetListingPrice("piel_lobo", unitPrice));
            int till = g.Copper, total = till + crowd.Sum(a => a.Copper);
            for (int trip = 0; trip < 5; trip++)
                foreach (var a in crowd) g.BuySupplies(a, out _);
            Assert.IsTrue(crowd.TrueForAll(a => a.SuppliesToday <= Guild.SuppliesPerDay), "at most SuppliesPerDay each a day");
            Assert.AreEqual(0, g.OnShelf("piel_lobo"), "the slot is the limit");
            Assert.AreEqual((15 * unitPrice, 15 * unitPrice), (g.Copper - till, g.ShopIncomeToday));
            Assert.AreEqual(total, g.Copper + crowd.Sum(a => a.Copper), "a transfer: no money made or lost");
            Assert.IsTrue(crowd[0].Memories.Entries.Exists(m => m.Kind == MemoryKind.Purchase && m.Other == Memory.BossId));

            // Dawn resets SuppliesToday and ShopIncomeToday.
            g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual(0, g.ShopIncomeToday);
            Assert.IsTrue(crowd.TrueForAll(a => a.SuppliesToday == 0));

            // Picks most units on the counter first, then ordinal id tie-break.
            g.ShelfUnits["piel_lobo"] = 4;
            g.Stock["hueso_antiguo"] = 6;
            Assert.IsTrue(g.SetListingPrice("piel_lobo", g.PriceToday(pelt)));
            Assert.IsTrue(g.ListResource("hueso_antiguo", g.PriceToday(bone)));
            Assert.AreEqual(bone, g.BuySupplies(crowd[0], out int paidBone));
            Assert.AreEqual(g.PriceToday(bone), paidBone);
            Assert.AreEqual(5, g.OnShelf("hueso_antiguo"));

            g.ShelfUnits["piel_lobo"] = 5; // tied 5 vs 5: "hueso_antiguo" < "piel_lobo"
            Assert.AreEqual(bone, g.BuySupplies(crowd[0], out _));
            Assert.AreEqual(4, g.OnShelf("hueso_antiguo"));

            // Unlisting returns UseOf to Crown.
            Assert.IsTrue(g.UnlistResource("hueso_antiguo"));
            Assert.IsFalse(g.IsListed("hueso_antiguo"));
            Assert.AreEqual(4, g.Stock["hueso_antiguo"], "back to the storeroom");
            Assert.AreEqual(ResourceUse.Crown, g.UseOf("hueso_antiguo"));

            // AcceptedMarkup and broke check.
            var plain = new Adventurer("Gus") { Traits = new List<string>() };
            var greedy = new Adventurer("Gus") { Traits = new List<string> { "greedy" } };
            Assert.That(g.AcceptedMarkup(plain), Is.InRange(Guild.AcceptedMarkupMin, Guild.AcceptedMarkupMin + Guild.AcceptedMarkupSpread));
            Assert.Less(g.AcceptedMarkup(greedy), g.AcceptedMarkup(plain));
            var broke = new Adventurer("Sin blanca") { Traits = new List<string>() };
            Assert.IsNull(g.BuySupplies(broke, out int brokePaid), "no money, no sale");
            Assert.AreEqual(0, brokePaid);
        }

        [Test]
        public void AdventurersBuyOnePlotThenPayEachStageWhichTheBuildersFinishAtDawn()
        {
            var g = new Guild { Copper = 100 };
            var ana = new Adventurer("Ana") { Copper = 50000 };
            var bram = new Adventurer("Bram") { Copper = 3000 };
            g.Adventurers.AddRange(new[] { ana, bram });
            Assert.IsTrue(g.BuyPlot(ana, 0, 42));
            Assert.AreEqual((50000 - Guild.DefaultPlotPrice, 100 + Guild.DefaultPlotPrice, Guild.DefaultPlotPrice), (ana.Copper, g.Copper, g.TownIncomeToday));
            Assert.IsFalse(g.BuyPlot(ana, 1, 1), "one home plot each");
            Assert.IsFalse(g.BuyPlot(bram, 0, 1), "plot taken");
            Assert.IsFalse(g.BuyPlot(bram, 1, 1), "cannot afford it");
            g.SetPlotPrice(2500);
            Assert.IsTrue(g.BuyPlot(bram, 1, 1), "the Boss lowered the price");
            g.SetPlotPrice(1);
            Assert.AreEqual(Guild.MinPlotPrice, g.PlotPrice, "within the bounds");

            var home = g.HomeOf(ana);
            Assert.AreEqual((HomeStage.Plot, false), (home.Stage, home.Finished));
            int till = g.Copper, copper = ana.Copper, fee = g.WorkerFee();
            ana.Pack[Guild.WoodId] = Guild.FoundationWood;
            ana.Pack[Guild.StoneId] = Guild.FoundationStone;
            Assert.IsTrue(g.StartBuilding(ana));
            Assert.AreEqual(copper - fee, ana.Copper);
            Assert.AreEqual(till + fee, g.Copper, "the guild keeps the whole workers' fee");
            Assert.IsFalse(g.StartBuilding(ana), "one stage at a time");
            var dawn = g.Advance(0, new Random(1), (r, d, n) => "Contrato"); // day 1 starts; 0 time elapsed
            Assert.IsEmpty(dawn.Built, "a stage does not finish at dawn before StageBuildDays");
            Assert.AreEqual((HomeStage.Plot, true), (home.Stage, home.Building));
            Assert.AreEqual(0, g.TownIncomeToday, "today's income starts again at dawn");
            dawn = g.Advance(Guild.DaySeconds * Guild.StageBuildDays, new Random(1), (r, d, n) => "Contrato"); // a third of a game day
            CollectionAssert.AreEqual(new[] { home }, g.BuiltPending);
            Assert.AreEqual((HomeStage.Foundation, false), (home.Stage, home.Building));

            ana.Copper = 1000000;
            for (var stage = HomeStage.Frame; stage <= HomeStage.Manor; stage++)
            {
                Assert.AreEqual(stage, g.NextStage(home));
                var (w, st) = Guild.MaterialsFor(stage);
                if (w > 0) ana.Pack[Guild.WoodId] = w;
                if (st > 0) ana.Pack[Guild.StoneId] = st;
                Assert.IsTrue(g.StartBuilding(ana));
                g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
                Assert.AreEqual(stage, home.Stage);
            }
            Assert.IsNull(g.NextStage(home), "a manor is the last stage");
            Assert.IsFalse(g.StartBuilding(ana));

            g.ReleaseHome(bram);
            Assert.IsFalse(g.PlotTaken(1), "someone who leaves gives the plot back");
        }

        [Test]
        public void WorkerFeeIsEightPercentOfPlotPriceAndGoesToTill()
        {
            var g = new Guild { PlotPrice = Guild.DefaultPlotPrice, Copper = 100 };
            double factor = TownTuning.MiddlePriceFactor; // 3.0 -> plot price 30000, 8% = 2400
            int expectedFee = (int)Math.Round(g.PriceFor(factor) * Guild.WorkerFeeShare, MidpointRounding.AwayFromZero);
            Assert.AreEqual(2400, expectedFee);
            Assert.AreEqual(expectedFee, g.WorkerFee(factor));

            var ana = new Adventurer("Ana") { Copper = 50000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, 0, 1, factor));
            g.TownIncomeToday = 0;
            int tillBefore = g.Copper, anaBefore = ana.Copper;
            ana.Pack[Guild.WoodId] = Guild.FoundationWood;
            ana.Pack[Guild.StoneId] = Guild.FoundationStone;

            Assert.IsTrue(g.StartBuilding(ana, factor));
            Assert.AreEqual(anaBefore - expectedFee, ana.Copper);
            Assert.AreEqual(tillBefore + expectedFee, g.Copper);
            Assert.AreEqual(expectedFee, g.TownIncomeToday);
        }

        [Test]
        public void FrameNeedsTwentyWoodAndCottageNeedsTenWoodAndTenStone()
        {
            var g = new Guild { Story = RealData(), Day = 1, Copper = 500 };
            var ana = new Adventurer("Ana") { Copper = 50000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, 0, 1));
            var home = g.HomeOf(ana);
            Assert.AreEqual((10, 10), g.MaterialsNeeded(ana));

            home.Stage = HomeStage.Foundation;
            Assert.AreEqual((20, 0), g.MaterialsNeeded(ana));
            ana.Pack[Guild.WoodId] = 19;
            Assert.IsFalse(g.StartBuilding(ana), "Frame needs 20 wood");
            ana.Pack[Guild.WoodId] = 20;
            Assert.IsTrue(g.StartBuilding(ana));
            Assert.AreEqual(0, g.Owned(ana, Guild.WoodId));
            Assert.AreEqual((0, 0), g.MaterialsNeeded(ana));

            home.Building = false;
            home.Stage = HomeStage.Frame;
            Assert.AreEqual((10, 10), g.MaterialsNeeded(ana));
            g.Stock[Guild.WoodId] = 10;
            g.Stock[Guild.StoneId] = 10;
            Assert.IsNotNull(g.BuyMaterials(ana));
            Assert.AreEqual((10, 10), (g.Owned(ana, Guild.WoodId), g.Owned(ana, Guild.StoneId)));
            Assert.IsTrue(g.StartBuilding(ana));
            Assert.AreEqual((0, 0), (g.Owned(ana, Guild.WoodId), g.Owned(ana, Guild.StoneId)));

            home.Building = false;
            home.Stage = HomeStage.Cottage;
            Assert.AreEqual((0, 0), g.MaterialsNeeded(ana), "upgrades need no materials");
        }

        [Test]
        public void StageFinishesAfterAThirdOfAGameDayNotAtDawnAndAnUpgradeAfterADay()
        {
            var g = new Guild { Day = 1, DayTime = Guild.DaySeconds * 0.9, Copper = 100 };
            var ana = new Adventurer("Ana") { Copper = 500000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, 0, 1));
            ana.Pack[Guild.WoodId] = Guild.FoundationWood;
            ana.Pack[Guild.StoneId] = Guild.FoundationStone;

            Assert.IsTrue(g.StartBuilding(ana));
            var home = g.HomeOf(ana);
            Assert.AreEqual(1.9, home.BuildStartDay, 1e-9);

            // A tenth of a day later it dawns: not finished at dawn.
            var dawn = g.Advance(Guild.DaySeconds * 0.1, new Random(1), (r, d, n) => "Contrato");
            Assert.IsNotNull(dawn);
            Assert.AreEqual(2, g.Day);
            Assert.IsEmpty(dawn.Built);
            Assert.AreEqual((HomeStage.Plot, true), (home.Stage, home.Building));

            // 0.3 days in total: still building; a third of a day: finished, mid-day.
            Assert.IsNull(g.Advance(Guild.DaySeconds * 0.2, new Random(1), (r, d, n) => "Contrato"));
            Assert.AreEqual((HomeStage.Plot, true), (home.Stage, home.Building));
            Assert.IsNull(g.Advance(Guild.DaySeconds * 0.04, new Random(1), (r, d, n) => "Contrato"));
            Assert.AreEqual((HomeStage.Foundation, false), (home.Stage, home.Building));
            CollectionAssert.AreEqual(new[] { home }, g.BuiltPending);

            // An upgrade takes a whole day.
            home.Stage = HomeStage.Cottage;
            Assert.IsTrue(g.StartBuilding(ana));
            g.Advance(Guild.DaySeconds * 0.9, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual((HomeStage.Cottage, true), (home.Stage, home.Building), "an upgrade is not done in a third of a day");
            g.Advance(Guild.DaySeconds * 0.11, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual((HomeStage.House, false), (home.Stage, home.Building));
        }

        [Test]
        public void NpcUpgradesCottageToHousePayingUpgradePlusWorkerFee()
        {
            var g = new Guild { Day = 1, PlotPrice = Guild.DefaultPlotPrice, Copper = 100 };
            double factor = TownTuning.NoblePriceFactor; // 5.0 -> plot 50000, fee 4000
            int fee = g.WorkerFee(factor);
            Assert.AreEqual(4000, fee);

            var ana = new Adventurer("Ana") { Copper = 100000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, 0, 1, factor));
            var home = g.HomeOf(ana);
            home.Stage = HomeStage.Cottage;

            int upgrade = g.UpgradeCostOf(HomeStage.House, factor);
            Assert.AreEqual(3 * 50000, upgrade, "a house is three times the plot");
            ana.Copper = upgrade + fee - 1;
            Assert.IsFalse(g.StartBuilding(ana, factor));

            ana.Copper = upgrade + fee + 6000;
            g.TownIncomeToday = 0;
            int tillBefore = g.Copper;
            Assert.IsTrue(g.StartBuilding(ana, factor));
            Assert.AreEqual(6000, ana.Copper);
            Assert.AreEqual(tillBefore + fee, g.Copper, "upgrade cost leaves the game; only the fee goes to the till");
            Assert.AreEqual(fee, g.TownIncomeToday);
            Assert.IsTrue(home.Building);

            g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual((HomeStage.House, false), (home.Stage, home.Building));
            Assert.AreEqual(9 * 50000 + fee, g.BuildCost(HomeStage.Manor, factor), "a manor is nine times the plot");
        }

        [Test]
        public void SaveAndLoadKeepInProgressStageAndStartTimeAndMigrateOldSaves()
        {
            var g = new Guild { Day = 2, DayTime = Guild.DaySeconds * 0.9, Story = RealData() };
            var ana = new Adventurer("Ana") { Copper = 50000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, 0, 1));
            ana.Pack[Guild.WoodId] = Guild.FoundationWood;
            ana.Pack[Guild.StoneId] = Guild.FoundationStone;
            Assert.IsTrue(g.StartBuilding(ana));

            var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            var rHome = restored.Homes.Single();
            Assert.IsTrue(rHome.Building);
            Assert.AreEqual(2.9, rHome.BuildStartDay, 1e-9);

            // Dawn (0.1 days): still building; a third of a day in all: finished.
            restored.Advance(Guild.DaySeconds * 0.1, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual((HomeStage.Plot, true), (rHome.Stage, rHome.Building));
            restored.Advance(Guild.DaySeconds * 0.24, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual((HomeStage.Foundation, false), (rHome.Stage, rHome.Building));

            // Old save (version 29) with a building in progress starts its clock at load time.
            const string v29 = "{\"Version\":29,\"Day\":4,\"DayTime\":360,\"Adventurers\":[{\"Name\":\"Ana\"}],"
                + "\"Homes\":[{\"Owner\":0,\"Plot\":1,\"Stage\":1,\"Building\":true,\"Seed\":9}]}";
            var oldData = SaveFormat.Read(v29);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var oldGuild = SaveFormat.Restore(oldData);
            var oldHome = oldGuild.Homes.Single();
            Assert.IsTrue(oldHome.Building);
            Assert.AreEqual(4.25, oldHome.BuildStartDay, 1e-9);
            oldGuild.Advance(Guild.DaySeconds * 0.3, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual((HomeStage.Foundation, true), (oldHome.Stage, oldHome.Building));
            oldGuild.Advance(Guild.DaySeconds * 0.04, new Random(1), (r, d, n) => "Contrato"); // a third of a day since load
            Assert.AreEqual((HomeStage.Frame, false), (oldHome.Stage, oldHome.Building));
        }

        [Test]
        public void DistrictPricesScaleWithBossPlotPriceAndBuyersPickHighestAffordableFactorThenLowestId()
        {
            var plan = TownPlan.Generate(1);
            var g = new Guild { PlotPrice = 10000 };

            var noble = plan.Plots.First(p => p.District == District.Noble);
            var middle = plan.Plots.First(p => p.District == District.Middle);
            var outerOpen = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart);

            Assert.AreEqual(50000, g.PriceFor(noble));
            Assert.AreEqual(30000, g.PriceFor(middle));
            Assert.AreEqual(10000, g.PriceFor(outerOpen));

            g.SetPlotPrice(20000);
            Assert.AreEqual(100000, g.PriceFor(noble));
            Assert.AreEqual(60000, g.PriceFor(middle));
            Assert.AreEqual(20000, g.PriceFor(outerOpen));

            g.SetPlotPrice(10000);
            // Viewer wallets (comfortably: false -> raw Copper check).
            var richViewer = new Adventurer("Rica") { ViewerId = "v1", Copper = 60000 };
            var midViewer = new Adventurer("Media") { ViewerId = "v2", Copper = 40000 };
            var poorViewer = new Adventurer("Pobre") { ViewerId = "v3", Copper = 12000 };
            var brokeViewer = new Adventurer("SinNada") { ViewerId = "v4", Copper = 9000 };
            g.Adventurers.AddRange(new[] { richViewer, midViewer, poorViewer, brokeViewer });

            var pRich = g.PickPlotFor(richViewer, plan, comfortably: false);
            Assert.IsNotNull(pRich);
            Assert.AreEqual((District.Noble, noble.Id), (pRich.District, pRich.Id));
            Assert.IsTrue(g.BuyPlot(richViewer, pRich.Id, 1, pRich.PriceFactor));
            Assert.AreEqual(60000 - 50000, richViewer.Copper);

            var pMid = g.PickPlotFor(midViewer, plan, comfortably: false);
            Assert.IsNotNull(pMid);
            Assert.AreEqual((District.Middle, middle.Id), (pMid.District, pMid.Id));
            Assert.IsTrue(g.BuyPlot(midViewer, pMid.Id, 2, pMid.PriceFactor));
            Assert.AreEqual(40000 - 30000, midViewer.Copper);

            var pPoor = g.PickPlotFor(poorViewer, plan, comfortably: false);
            Assert.IsNotNull(pPoor);
            Assert.AreEqual((District.Outer, outerOpen.Id), (pPoor.District, pPoor.Id));
            Assert.IsTrue(g.BuyPlot(poorViewer, pPoor.Id, 3, pPoor.PriceFactor));
            Assert.AreEqual(12000 - 10000, poorViewer.Copper);

            Assert.IsNull(g.PickPlotFor(brokeViewer, plan, comfortably: false));

            // Tie breaking among equal PriceFactor picks the lowest plan id; NPC rule respects CanComfortablyPay.
            var richNpc1 = new Adventurer("Aldric") { Traits = new List<string>(), Copper = 80000 }; // >= 50000 * BuyComfort
            var richNpc2 = new Adventurer("Mira") { Traits = new List<string>(), Copper = 80000 };
            var midNpc = new Adventurer("Bram") { Traits = new List<string>(), Copper = 50000 }; // >= 30000 * BuyComfort, < 50000 * BuyComfort
            var poorNpc = new Adventurer("Sen") { Traits = new List<string>(), Copper = (int)(10000 * Guild.BuyComfort) - 1 }; // just short of the comfortable price
            g.Adventurers.AddRange(new[] { richNpc1, richNpc2, midNpc, poorNpc });

            var npcP1 = g.PickPlotFor(richNpc1, plan, comfortably: true);
            Assert.AreEqual(District.Noble, npcP1.District);
            Assert.Greater(npcP1.Id, noble.Id);
            Assert.IsTrue(g.BuyPlot(richNpc1, npcP1.Id, 4, npcP1.PriceFactor));

            var npcP2 = g.PickPlotFor(richNpc2, plan, comfortably: true);
            Assert.AreEqual(District.Noble, npcP2.District);
            Assert.Greater(npcP2.Id, npcP1.Id);

            var npcMid = g.PickPlotFor(midNpc, plan, comfortably: true);
            Assert.AreEqual(District.Middle, npcMid.District);
            Assert.Greater(npcMid.Id, middle.Id);

            Assert.IsNull(g.PickPlotFor(poorNpc, plan, comfortably: true));
        }

        [Test]
        public void BusinessPlotsPriceHigherRefuseOwnedAndAreSkippedByHouseBuyersAndRoundTripInSaves()
        {
            var plan = TownPlan.Generate(1);
            var g = new Guild { PlotPrice = Guild.DefaultPlotPrice };

            var noble = plan.Plots.First(p => p.District == District.Noble);
            var middle = plan.Plots.First(p => p.District == District.Middle);
            var outerOpen = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart);

            Assert.IsTrue(g.SetPlotUse(noble.Id, true));
            Assert.IsTrue(g.SetPlotUse(middle.Id, true));
            Assert.IsTrue(g.SetPlotUse(outerOpen.Id, true));
            Assert.IsTrue(g.IsBusiness(noble.Id));

            // Business prices for the three districts: 8, 5 and 3 gold at DefaultPlotPrice (10000).
            Assert.AreEqual(80000, g.PriceFor(noble));
            Assert.AreEqual(50000, g.PriceFor(middle));
            Assert.AreEqual(30000, g.PriceFor(outerOpen));

            g.SetPlotPrice(20000);
            Assert.AreEqual(160000, g.PriceFor(noble));
            Assert.AreEqual(100000, g.PriceFor(middle));
            Assert.AreEqual(60000, g.PriceFor(outerOpen));
            g.SetPlotPrice(Guild.DefaultPlotPrice);

            // SetPlotUse refuses an owned plot (and negative ids).
            var owner = new Adventurer("Ana") { Copper = 100000 };
            g.Adventurers.Add(owner);
            Assert.IsTrue(g.SetPlotUse(noble.Id, false));
            Assert.IsTrue(g.BuyPlot(owner, noble.Id, 1, noble.PriceFactor));
            Assert.IsFalse(g.SetPlotUse(noble.Id, true), "owned plot cannot switch to business");
            Assert.IsFalse(g.IsBusiness(noble.Id));
            Assert.IsFalse(g.SetPlotUse(-1, true));

            // PickPlotFor skips business plots for both viewers and NPCs.
            var richViewer = new Adventurer("Rica") { ViewerId = "v1", Copper = 500000 };
            var richNpc = new Adventurer("Aldric") { Traits = new List<string>(), Copper = 500000 };
            g.Adventurers.AddRange(new[] { richViewer, richNpc });

            foreach (var p in plan.Plots)
                if (p.District == District.Noble && !g.PlotTaken(p.Id))
                    Assert.IsTrue(g.SetPlotUse(p.Id, true));

            var viewerPick = g.PickPlotFor(richViewer, plan, comfortably: false);
            var npcPick = g.PickPlotFor(richNpc, plan, comfortably: true);
            Assert.IsNotNull(viewerPick);
            Assert.IsNotNull(npcPick);
            Assert.IsFalse(g.IsBusiness(viewerPick.Id));
            Assert.IsFalse(g.IsBusiness(npcPick.Id));
            Assert.AreEqual(District.Middle, viewerPick.District);
            Assert.AreEqual(District.Middle, npcPick.District);

            foreach (var p in plan.Plots)
                if (p.Band < TownTuning.OpenBandsAtStart && !g.PlotTaken(p.Id))
                    g.SetPlotUse(p.Id, true);
            Assert.IsNull(g.PickPlotFor(richViewer, plan, comfortably: false));
            Assert.IsNull(g.PickPlotFor(richNpc, plan, comfortably: true));

            // BusinessPlots survives a save round trip, and a version 9 save loads with none.
            var saveGuild = new Guild();
            Assert.IsTrue(saveGuild.SetPlotUse(middle.Id, true));
            Assert.IsTrue(saveGuild.SetPlotUse(outerOpen.Id, true));
            var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(saveGuild))));
            CollectionAssert.AreEquivalent(new[] { middle.Id, outerOpen.Id }, restored.BusinessPlots);
            Assert.IsTrue(restored.IsBusiness(middle.Id));
            Assert.IsTrue(restored.IsBusiness(outerOpen.Id));
            Assert.IsFalse(restored.IsBusiness(noble.Id));

            var v9 = SaveFormat.Restore(SaveFormat.Read("{\"Version\":9,\"PlotPrice\":10000,\"Adventurers\":[{\"Name\":\"Ana\"}]}"));
            Assert.IsEmpty(v9.BusinessPlots);
            Assert.IsFalse(v9.IsBusiness(middle.Id));
        }

        [Test]
        public void LegacyPlotMappingIsDeterministicAndGivesDistinctPlots()
        {
            foreach (int seed in new[] { 1, 7, 19 })
            {
                var planA = TownPlan.Generate(seed);
                var planB = TownPlan.Generate(seed);
                var mapped = new List<int>();
                for (int n = 0; n < 200; n++)
                {
                    var a = planA.MapSavedPlot(n);
                    var b = planB.MapSavedPlot(n);
                    Assert.IsNotNull(a, $"seed {seed}: saved plot {n} did not map");
                    Assert.AreEqual(a.Id, b.Id, $"seed {seed}: mapping for {n} must be deterministic");
                    mapped.Add(a.Id);
                }
                Assert.AreEqual(200, mapped.Distinct().Count(), $"seed {seed}: mapped plots must be distinct");

                // Highest PriceFactor first, then lowest Id.
                for (int i = 1; i < mapped.Count; i++)
                {
                    var prev = planA.Plot(mapped[i - 1]);
                    var curr = planA.Plot(mapped[i]);
                    Assert.IsTrue(prev.PriceFactor > curr.PriceFactor || (prev.PriceFactor == curr.PriceFactor && prev.Id < curr.Id),
                        $"seed {seed}: sale order broken at {i}");
                }
            }

            // Old save round-trip keeps every owner's mapped plot and house stage.
            var plan = TownPlan.Generate(5);
            var save = new SaveData
            {
                Version = SaveFormat.Version,
                Adventurers = Enumerable.Range(0, 5).Select(i => new AdventurerData { Name = $"Vet{i}" }).ToList(),
                Homes = Enumerable.Range(0, 5).Select(i => new HomeData { Owner = i, Plot = i * 3, Stage = HomeStage.Cottage, Seed = 10 + i }).ToList(),
            };
            var guild = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(save)));
            guild.MapSavedPlots(plan);
            Assert.AreEqual(5, guild.Homes.Count);
            Assert.AreEqual(5, guild.Homes.Select(h => h.Plot).Distinct().Count());
            Assert.IsTrue(guild.Homes.All(h => h.Stage == HomeStage.Cottage && plan.Plot(h.Plot) != null));
        }

        [Test]
        public void ABetterHomeShortensTheRestAndTheGreedyOneSavesMoreBeforeBuying()
        {
            var g = new Guild { Story = RealData() };
            var a = new Adventurer("Ana") { Copper = 100000 };
            g.Adventurers.Add(a);
            Assert.AreEqual(1, g.HomeRestFactor(a), "a tent is the baseline");
            g.BuyPlot(a, 0, 1);
            double previous = 1;
            for (var stage = HomeStage.Foundation; stage <= HomeStage.Manor; stage++)
            {
                g.HomeOf(a).Stage = stage;
                double f = g.HomeRestFactor(a);
                if (stage < HomeStage.Cottage) Assert.AreEqual(1, f, "no roof yet: still sleeping in the tent");
                else Assert.Less(f, previous, $"{stage} rests better than the stage before");
                previous = f;
            }

            var greedy = new Adventurer("Gus") { Traits = new List<string> { "greedy" }, Copper = (int)(Guild.DefaultPlotPrice * Guild.BuyComfort) };
            var plain = new Adventurer("Pia") { Traits = new List<string>(), Copper = greedy.Copper };
            Assert.IsTrue(g.CanComfortablyPay(plain, Guild.DefaultPlotPrice));
            Assert.IsFalse(g.CanComfortablyPay(greedy, Guild.DefaultPlotPrice), "the greedy one waits for more");
            greedy.Copper *= 2;
            Assert.IsTrue(g.CanComfortablyPay(greedy, Guild.DefaultPlotPrice));
        }

        [Test]
        public void StockHomesTentsAndThePlotPriceSurviveASaveAndOlderSavesMigrate()
        {
            var g = new Guild { Copper = 10, Seed = 1234, Story = RealData() };
            var a = new Adventurer("Ana") { Copper = 90000, Tent = 3 };
            var b = new Adventurer("Bram") { Tent = 0 };
            g.Adventurers.AddRange(new[] { a, b });
            g.Stock["piel_lobo"] = 12;
            g.Stock["gel_slime"] = 3;
            g.SetPlotPrice(17000);
            g.SetPlotPrice(17000);
            Assert.IsTrue(g.BuyPlot(a, 4, 777));
            a.Pack[Guild.WoodId] = Guild.HouseWood;
            a.Pack[Guild.StoneId] = Guild.HouseStone;
            Assert.IsTrue(g.StartBuilding(a));
            // Version 59: buying price, uses, counter listings and adventurer packs survive a save round-trip.
            g.SetBuyShare(70);
            g.SetUse("gel_slime", ResourceUse.NotBought);
            g.Stock["hueso_antiguo"] = 9;
            Assert.IsTrue(g.ListResource("hueso_antiguo", 42));
            Assert.IsTrue(g.ListResource("piel_lobo"));
            int peltListingPrice = g.ListingPrice("piel_lobo");
            b.Pack["esporas"] = 2;
            var r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))), RealData());
            CollectionAssert.AreEquivalent(g.Stock, r.Stock);
            CollectionAssert.AreEquivalent(g.ShelfUnits, r.ShelfUnits);
            Assert.AreEqual((1234, 17000), (r.Seed, r.PlotPrice));
            Assert.AreEqual(70, r.BuyShare);
            CollectionAssert.AreEquivalent(g.Uses, r.Uses);
            Assert.AreEqual(2, r.Listings.Count);
            Assert.AreEqual(42, r.ListingPrice("hueso_antiguo"));
            Assert.AreEqual(peltListingPrice, r.ListingPrice("piel_lobo"));
            Assert.AreEqual(ResourceUse.Shop, r.UseOf("hueso_antiguo"));
            Assert.AreEqual(ResourceUse.Shop, r.UseOf("piel_lobo"));
            CollectionAssert.AreEquivalent(b.Pack, r.Adventurers[1].Pack);
            Assert.IsEmpty(r.Adventurers[0].Pack);
            var h = r.Homes.Single();
            Assert.AreEqual((r.Adventurers[0], 4, HomeStage.Plot, true, 777), (h.Owner, h.Plot, h.Stage, h.Building, h.Seed));
            Assert.AreEqual((3, 0), (r.Adventurers[0].Tent.Value, r.Adventurers[1].Tent.Value));

            // Version 6: no stock, no homes, no price; the loose resource value stays and sells with the stock.
            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":6,\"Copper\":5,\"ResourceValue\":40,\"Adventurers\":[{\"Name\":\"Ana\"}]}"));
            Assert.AreEqual((Guild.DefaultPlotPrice, 40, 0, 0), (old.PlotPrice, old.ResourceValue, old.Homes.Count, old.Stock.Count));
            Assert.IsNull(old.Adventurers[0].Tent, "pitched on loading");
            Assert.AreEqual(40, old.SellResources());

            // Version 7: the guild's stock stays the guild's, marked for the Crown; the default price; only the essentials on the counter.
            var v7 = SaveFormat.Restore(SaveFormat.Read("{\"Version\":7,\"Stock\":[{\"Id\":\"piel_lobo\",\"Units\":12}],\"Adventurers\":[{\"Name\":\"Ana\"}]}"));
            v7.Story = RealData();
            Assert.AreEqual((12, ResourceUse.Crown, Guild.DefaultBuyShare, ShopTuning.StartingGoods.Length), (v7.Stock["piel_lobo"], v7.UseOf("piel_lobo"), v7.BuyShare, v7.Listings.Count));
            Assert.AreEqual(12 * v7.PriceToday(v7.Story.FindResource("piel_lobo")), v7.SellResources());
            Assert.IsEmpty(v7.Adventurers[0].Pack);

            // Version 32 migration: old Shop units return to Stock, Shop uses become Crown, built DisplayCases are refunded and count set to 0.
            var v32 = SaveFormat.Restore(SaveFormat.Read("{\"Version\":32,\"Copper\":10,\"Built\":[0,0,0,0,2,0],\"ShopMarkup\":40,"
                + "\"Stock\":[{\"Id\":\"piel_lobo\",\"Units\":5}],\"Shop\":[{\"Id\":\"piel_lobo\",\"Units\":7}],"
                + "\"Uses\":[{\"Id\":\"piel_lobo\",\"Use\":1},{\"Id\":\"gel_slime\",\"Use\":2}]}"));
            Assert.AreEqual(12, v32.Stock["piel_lobo"]);
            Assert.AreEqual(ResourceUse.Crown, v32.UseOf("piel_lobo"));
            Assert.AreEqual(ResourceUse.NotBought, v32.UseOf("gel_slime"));
            Assert.AreEqual(0, v32.BuiltCount(Building.DisplayCase));
            Assert.AreEqual(10 + 2 * Guild.Cost(Building.DisplayCase), v32.Copper);
            CollectionAssert.AreEquivalent(ShopTuning.StartingGoods, v32.Listings.Keys);

            // Hand-edited nonsense: homes without an owner or on a plot twice are dropped; a price out of bounds is clamped.
            var odd = SaveFormat.Restore(SaveFormat.Read("{\"Version\":7,\"PlotPrice\":999999,\"Adventurers\":[{\"Name\":\"A\"},{\"Name\":\"B\"}],"
                + "\"Homes\":[{\"Owner\":0,\"Plot\":2},{\"Owner\":1,\"Plot\":2},{\"Owner\":7,\"Plot\":3},{\"Owner\":0,\"Plot\":5},null],"
                + "\"Stock\":[{\"Id\":\"piel_lobo\",\"Units\":-4},{\"Units\":3},null]}"));
            Assert.AreEqual(Guild.MaxPlotPrice, odd.PlotPrice);
            Assert.AreEqual(1, odd.Homes.Count);
            Assert.IsEmpty(odd.Stock);
        }

        [Test]
        public void TheReportTellsTheResourcesWhereTheyCameFrom()
        {
            var data = RealData();
            var g = new Guild { Story = data };
            var m = new Mission("Mazmorra", Rank.F, true, 400);
            var party = new[] { new Adventurer("Ana"), new Adventurer("Iris") };
            var narrator = new Narrator(data);
            int told = 0;
            for (int seed = 0; seed < 300; seed++)
            {
                var haul = g.Gather(m, 2, MissionResult.Success, new Random(seed));
                g.Stock.Clear();
                var report = new MissionReport { Mission = m, Party = party, Outcome = new Outcome { Result = MissionResult.Success, Chance = 0.9 }, Haul = haul };
                string text = narrator.Report(report, new Random(seed), null);
                if (narrator.LastUsed.Any(t => t.Text.Contains("{M}")))
                    StringAssert.Contains(haul.Place.Name.Substring(1), text, "the place is where the resources came from");
                if (narrator.LastUsed.Any(t => t.Text.Contains("{X}"))) { told++; StringAssert.Contains(haul.Describe(), text); }
            }
            Assert.Greater(told, 0, "the lines with {X} are told");
            Assert.AreEqual("3 pieles de lobo y 1 trozo de mineral de hierro",
                new Haul { Items = { (data.FindResource("piel_lobo"), 3), (data.FindResource("mineral_hierro"), 1) } }.Describe());
            Assert.AreEqual((ChatCommand.Plot, (string)null), (ChatCommands.Parse("!Parcela", out var arg), arg));
            Assert.AreEqual(ChatCommand.Plot, ChatCommands.Parse("!casa", out _));
        }

#if UNITY_5_3_OR_NEWER
        // ---------- The town's generated pieces (Game layer) ----------

        static string Fingerprint(GameObject piece) => string.Join("|", piece.GetComponentsInChildren<MeshFilter>().Select(f =>
            $"{f.sharedMesh.vertexCount}:{f.sharedMesh.vertices.Sum(v => (double)v.x * 1.3 + v.y * 2.1 + v.z * 3.7):F5}"));

        static Bounds BoundsOf(GameObject piece)
        {
            var renderers = piece.GetComponentsInChildren<MeshRenderer>().Where(r => r.GetComponent<TextMesh>() == null).ToArray();
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        [Test]
        public void HousesAndTentsAreTheSameFromTheSameSeedVaryAndStayOnTheirGround()
        {
            var style = FurnitureStyle.FromSeed(3);
            var made = new List<GameObject>();
            GameObject Make(GameObject go) { made.Add(go); return go; }
            try
            {
                foreach (District district in Enum.GetValues(typeof(District)))
                {
                    foreach (HomeStage stage in Enum.GetValues(typeof(HomeStage)))
                        foreach (bool building in new[] { false, true })
                        {
                            if (building && stage == HomeStage.Manor) continue;
                            var looks = new HashSet<string>();
                            for (int seed = 1; seed <= 6; seed++)
                            {
                                var a = Make(Furniture.House(seed, style, stage, building, "Ana", district));
                                Assert.AreEqual(Fingerprint(a), Fingerprint(Make(Furniture.House(seed, style, stage, building, "Ana", district))), $"{district} {stage}: same seed, same house");
                                looks.Add(Fingerprint(a));
                                var b = BoundsOf(a);
                                Assert.GreaterOrEqual(b.min.y, -0.06f, $"{district} {stage} #{seed} sinks into the ground");
                                Assert.LessOrEqual(Mathf.Max(-b.min.x, b.max.x), Furniture.PlotHalfWidth + 0.05f, $"{district} {stage} #{seed} leaves its plot width: {b}");
                                Assert.LessOrEqual(Mathf.Max(-b.min.z, b.max.z), Furniture.PlotHalfDepth + 0.05f, $"{district} {stage} #{seed} leaves its plot depth: {b}");
                                var L = Furniture.Layout(seed, stage, district);
                                Assert.Less(L.DoorStep.z, L.Front, "the door step is in front of the house");
                            }
                            Assert.Greater(looks.Count, 4, $"{district} {stage}: six seeds, as many houses");
                        }

                    // A house keeps its looks as it grows: the same seed has the same walls, roof and paint at every tier,
                    // and foundation/frame follow the cottage's footprint.
                    var foundation = Furniture.Layout(9, HomeStage.Foundation, district);
                    var frame = Furniture.Layout(9, HomeStage.Frame, district);
                    var cottage = Furniture.Layout(9, HomeStage.Cottage, district);
                    var house = Furniture.Layout(9, HomeStage.House, district);
                    var manor = Furniture.Layout(9, HomeStage.Manor, district);
                    Assert.AreEqual((cottage.W, cottage.D), (foundation.W, foundation.D), $"{district}: foundation matches cottage footprint");
                    Assert.AreEqual((cottage.W, cottage.D), (frame.W, frame.D), $"{district}: frame matches cottage footprint");
                    Assert.AreEqual((cottage.Walls, cottage.Tint, cottage.Paint, cottage.Fence), (manor.Walls, manor.Tint, manor.Paint, manor.Fence));
                    Assert.Greater(house.FootprintArea * house.Storeys, cottage.FootprintArea * cottage.Storeys, $"{district}: house adds floor space");
                    Assert.Greater(manor.FootprintArea, house.FootprintArea, $"{district}: manor adds wing(s)");

                    for (int seed = 1; seed <= 6; seed++)
                    {
                        Assert.AreEqual(1, Furniture.Layout(seed, HomeStage.Foundation, district).Storeys, $"{district} #{seed}: foundation has 1 storey");
                        Assert.AreEqual(1, Furniture.Layout(seed, HomeStage.Frame, district).Storeys, $"{district} #{seed}: frame has 1 storey");
                        Assert.AreEqual(1, Furniture.Layout(seed, HomeStage.Cottage, district).Storeys, $"{district} #{seed}: cottage has 1 storey");
                        Assert.AreEqual(2, Furniture.Layout(seed, HomeStage.House, district).Storeys, $"{district} #{seed}: house has 2 storeys");
                        Assert.AreEqual(2, Furniture.Layout(seed, HomeStage.Manor, district).Storeys, $"{district} #{seed}: manor has 2 storeys");
                    }
                }

                // The three districts give clearly different footprints (outer cottage < middle < noble).
                for (int seed = 1; seed <= 12; seed++)
                {
                    var outer = Furniture.Layout(seed, HomeStage.Cottage, District.Outer);
                    var middle = Furniture.Layout(seed, HomeStage.Cottage, District.Middle);
                    var noble = Furniture.Layout(seed, HomeStage.Cottage, District.Noble);
                    Assert.Less(outer.FootprintArea, middle.FootprintArea, $"seed {seed}: outer cottage < middle");
                    Assert.Less(middle.FootprintArea, noble.FootprintArea, $"seed {seed}: middle cottage < noble");
                }

                var tents = new HashSet<string>();
                for (int seed = 0; seed < 12; seed++)
                {
                    var t = Make(Furniture.Tent(seed * 7919, style, "Mira"));
                    tents.Add(Fingerprint(t));
                    var b = BoundsOf(t);
                    Assert.GreaterOrEqual(b.min.y, -0.15f, "a tent stands on the ground, only its stakes driven in (herramientas/blender/carpas.py, peg: 0.14 m)");
                    // The Blender tents (2026-12-07) are larger than the old ones; the pitch is what the camp leaves each one.
                    Assert.LessOrEqual(Mathf.Max(-b.min.x, b.max.x, -b.min.z, b.max.z), (float)TownTuning.CampTentSpacing / 2, $"tent {seed} leaves its pitch: {b}");
                    Assert.Greater(b.size.y, 1.6f, "someone fits inside");
                }
                Assert.Greater(tents.Count, 10);
                Make(Furniture.Square(style)); // the signpost left the square (task 34c): it stands on the main road now
                var signs = Make(Furniture.RoadSignpost(style)).GetComponentsInChildren<TextMesh>();
                CollectionAssert.AreEquivalent(new[] { "Gremio", "Portón", "Campamento" }, System.Linq.Enumerable.Select(signs, m => m.text), "the road signpost has its words");
            }
            finally
            {
                foreach (var go in made) Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TwoStoreyOpenHousesHaveValidStairsAndColliders()
        {
            foreach (District district in Enum.GetValues(typeof(District)))
            {
                for (int seed = 1; seed <= 8; seed++)
                {
                    var cottage = Furniture.Layout(seed, HomeStage.Cottage, district);
                    foreach (var box in Furniture.OpenHouseColliderBoxes(cottage))
                        Assert.LessOrEqual(box.center.y + box.size.y * 0.5f, cottage.Plinth + cottage.Storey + 1e-4f,
                            $"{district} Cottage #{seed}: collider exceeds ground storey ceiling");

                    foreach (var stage in new[] { HomeStage.House, HomeStage.Manor })
                    {
                        var L = Furniture.Layout(seed, stage, district);
                        var steps = Furniture.StairSteps(L);
                        Assert.IsNotEmpty(steps, $"{district} {stage} #{seed}: has stairs");
                        float prevTop = L.Plinth;
                        float innerMinX = L.X - L.W * 0.5f + Furniture.WallThickness;
                        float innerMaxX = L.X + L.W * 0.5f - Furniture.WallThickness;
                        float innerMinZ = L.Front + Furniture.WallThickness;
                        float innerMaxZ = L.Z + L.D * 0.5f - Furniture.WallThickness;
                        var upperFloor = Furniture.UpperFloorBoxes(L);

                        for (int i = 0; i < steps.Count; i++)
                        {
                            var (c, s) = steps[i];
                            float top = c.y + s.y * 0.5f;
                            Assert.LessOrEqual(top - prevTop, 0.2f + 1e-4f, $"{district} {stage} #{seed} step {i}: rise <= 0.2 m");
                            prevTop = top;
                            Assert.GreaterOrEqual(c.x - s.x * 0.5f, innerMinX - 1e-4f, $"{district} {stage} #{seed} step {i}: inside left wall");
                            Assert.LessOrEqual(c.x + s.x * 0.5f, innerMaxX + 1e-4f, $"{district} {stage} #{seed} step {i}: inside right wall");
                            Assert.GreaterOrEqual(c.z - s.z * 0.5f, innerMinZ - 1e-4f, $"{district} {stage} #{seed} step {i}: inside front wall");
                            Assert.LessOrEqual(c.z + s.z * 0.5f, innerMaxZ + 1e-4f, $"{district} {stage} #{seed} step {i}: inside back wall");

                            foreach (var (fc, fs) in upperFloor)
                            {
                                bool overlapX = c.x + s.x * 0.5f > fc.x - fs.x * 0.5f + 1e-4f && c.x - s.x * 0.5f < fc.x + fs.x * 0.5f - 1e-4f;
                                bool overlapZ = c.z + s.z * 0.5f > fc.z - fs.z * 0.5f + 1e-4f && c.z - s.z * 0.5f < fc.z + fs.z * 0.5f - 1e-4f;
                                Assert.IsFalse(overlapX && overlapZ, $"{district} {stage} #{seed} step {i}: stairwell hole leaves step clear in x-z");
                            }
                        }
                        Assert.AreEqual(L.Plinth + L.Storey, prevTop, 0.01f, $"{district} {stage} #{seed}: top step flush with upper floor");

                        var backWins = new List<float>();
                        Furniture.CollectWindows(L, 0, null, backWins, null, null);
                        var (stairMinX, stairMaxX) = Furniture.StairSpanX(L);
                        foreach (float wx in backWins)
                            Assert.IsFalse(wx >= stairMinX && wx <= stairMaxX,
                                $"{district} {stage} #{seed}: back ground window x={wx} outside stair span [{stairMinX}, {stairMaxX}]");
                    }
                }
            }
        }
#endif
    }
}
