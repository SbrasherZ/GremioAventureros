using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class GuildSiteTests
    {
        const double DegToRad = Math.PI / 180.0;

        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        static Point2[] CornersOf(GuildSite site) =>
            new[]
            {
                new Point2(site.Center.X - site.HalfSize, site.Center.Z - site.HalfSize),
                new Point2(site.Center.X + site.HalfSize, site.Center.Z - site.HalfSize),
                new Point2(site.Center.X + site.HalfSize, site.Center.Z + site.HalfSize),
                new Point2(site.Center.X - site.HalfSize, site.Center.Z + site.HalfSize),
            };

        [Test]
        public void EverySeedGeneratesAtLeastThreeValidNonOverlappingSitesAndSameSeedMatches()
        {
            double maxRadius = TownTuning.PlazaRadius - TownTuning.SiteRimClearance;
            double plotHalf = GuildPlanTuning.PlotHalf;

            for (int seed = 1; seed <= 30; seed++)
            {
                var plan = TownPlan.Generate(seed);
                var again = TownPlan.Generate(seed);

                Assert.GreaterOrEqual(plan.GuildSites.Count, 3, $"seed {seed}: expected at least 3 guild sites");
                Assert.AreEqual(plan.GuildSites.Count, again.GuildSites.Count, $"seed {seed}: site count determinism");

                for (int i = 0; i < plan.GuildSites.Count; i++)
                {
                    var s = plan.GuildSites[i];
                    var sAgain = again.GuildSites[i];

                    Assert.AreEqual(i, s.Id, $"seed {seed}: sequential site id");
                    Assert.AreEqual(s.Id, sAgain.Id, $"seed {seed}: site {i} id determinism");
                    Assert.AreEqual(s.Center, sAgain.Center, $"seed {seed}: site {i} center determinism");
                    Assert.AreEqual(s.FacingDegrees, sAgain.FacingDegrees, 1e-12, $"seed {seed}: site {i} facing determinism");
                    Assert.AreEqual(s.HalfSize, sAgain.HalfSize, 1e-12, $"seed {seed}: site {i} half size determinism");
                    Assert.AreEqual(TownTuning.SiteHalfSize, s.HalfSize, 1e-12, $"seed {seed}: site {i} half size");

                    // Never on the south side: only east (0 deg), north (90 deg) or west (180 deg).
                    bool isEast = Math.Abs(s.Center.X - TownTuning.SiteDistance) < 1e-9 && Math.Abs(s.FacingDegrees - TownTuning.SiteEastFacingDegrees) < 1e-9;
                    bool isNorth = Math.Abs(s.Center.Z - TownTuning.SiteDistance) < 1e-9 && Math.Abs(s.FacingDegrees - TownTuning.SiteNorthFacingDegrees) < 1e-9;
                    bool isWest = Math.Abs(s.Center.X + TownTuning.SiteDistance) < 1e-9 && Math.Abs(s.FacingDegrees - TownTuning.SiteWestFacingDegrees) < 1e-9;
                    Assert.IsTrue(isEast || isNorth || isWest, $"seed {seed}: site {i} at {s.Center} facing {s.FacingDegrees} is not on east, north or west side");
                    Assert.Greater(s.Center.Z, -plotHalf, $"seed {seed}: site {i} must not be on the south side");

                    // Outside the reserved guild plot.
                    bool clearOfGuildPlot = Math.Abs(s.Center.X) - s.HalfSize >= plotHalf - 1e-9
                        || Math.Abs(s.Center.Z) - s.HalfSize >= plotHalf - 1e-9;
                    Assert.IsTrue(clearOfGuildPlot, $"seed {seed}: site {i} overlaps guild plot");

                    // Inside the esplanade ring (all corners within PlazaRadius - SiteRimClearance).
                    var corners = CornersOf(s);
                    foreach (var corner in corners)
                    {
                        Assert.LessOrEqual(corner.Length, maxRadius + 1e-9,
                            $"seed {seed}: site {i} corner {corner} exceeds rim limit {maxRadius}");

                    }

                    // Non-overlapping with all other sites in the plan.
                    for (int j = i + 1; j < plan.GuildSites.Count; j++)
                    {
                        var other = plan.GuildSites[j];
                        bool separated = Math.Abs(s.Center.X - other.Center.X) >= s.HalfSize + other.HalfSize - 1e-9
                            || Math.Abs(s.Center.Z - other.Center.Z) >= s.HalfSize + other.HalfSize - 1e-9;
                        Assert.IsTrue(separated, $"seed {seed}: sites {s.Id} and {other.Id} overlap");
                    }
                }
            }
        }

        [Test]
        public void StartSiteValidatesCostAndIdsFinishesAfterItsDaysAndDemolishRefundsHalf()
        {
            var plan = TownPlan.Generate(1);
            var g = new Guild { Day = 1, Copper = 0 };
            g.SetSiteCount(plan.GuildSites.Count);

            Assert.AreEqual((15, 30, (string)null, 0, 500, 1), Guild.SiteCost(GuildSiteKind.Park));
            Assert.AreEqual((45, 15, "piel_lobo", 3, 1000, 1), Guild.SiteCost(GuildSiteKind.TrainingGround));
            Assert.AreEqual((60, 15, "seda_arana", 3, 1500, 2), Guild.SiteCost(GuildSiteKind.Fair));
            Assert.AreEqual((90, 180, "mineral_hierro", 15, 5000, 4), Guild.SiteCost(GuildSiteKind.Temple));

            // Missing everything for Fair.
            var (missingRes, missingCopper) = g.MissingForSite(GuildSiteKind.Fair);
            CollectionAssert.AreEquivalent(
                new[] { (Guild.WoodId, 60), (Guild.StoneId, 15), ("seda_arana", 3) },
                missingRes);
            Assert.AreEqual(1500, missingCopper);
            Assert.IsFalse(g.StartSite(0, GuildSiteKind.Fair), "cannot start without materials and copper");

            // Invalid site ids fail even with abundant resources.
            g.Copper = 10000;
            g.Stock[Guild.WoodId] = 200;
            g.Stock[Guild.StoneId] = 200;
            g.Stock["seda_arana"] = 20;
            g.Stock["piel_lobo"] = 20;
            Assert.IsFalse(g.StartSite(-1, GuildSiteKind.Fair));
            Assert.IsFalse(g.StartSite(plan.GuildSites.Count, GuildSiteKind.Fair));

            // Partial materials still fail.
            g.Stock["seda_arana"] = 2;
            var (shortSilk, shortCopper) = g.MissingForSite(GuildSiteKind.Fair);
            CollectionAssert.AreEqual(new[] { ("seda_arana", 1) }, shortSilk);
            Assert.AreEqual(0, shortCopper);
            Assert.IsFalse(g.StartSite(0, GuildSiteKind.Fair));

            // Exact materials succeed and deduct the exact cost.
            g.Stock["seda_arana"] = 3;
            Assert.IsTrue(g.StartSite(0, GuildSiteKind.Fair));
            Assert.AreEqual(10000 - 1500, g.Copper);
            Assert.AreEqual(200 - 60, g.Stock[Guild.WoodId]);
            Assert.AreEqual(200 - 15, g.Stock[Guild.StoneId]);
            Assert.IsFalse(g.Stock.ContainsKey("seda_arana"));
            Assert.IsFalse(g.StartSite(0, GuildSiteKind.Park), "site already in use");

            var fairSite = g.Sites[0];
            Assert.AreEqual((0, GuildSiteKind.Fair, true, 1.0), (fairSite.SiteId, fairSite.Kind, fairSite.Building, fairSite.BuildStartDay));

            // Fair takes 2 days: not finished after 1 day, finished after 2 days.
            var dawn1 = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.IsTrue(fairSite.Building, "2-day Fair must not finish after 1 day");
            Assert.IsEmpty(dawn1.SitesBuilt);

            var dawn2 = g.Advance(Guild.DaySeconds, new Random(2), (r, d, n) => "Contrato");
            Assert.IsFalse(fairSite.Building, "2-day Fair finishes on day 2");
            CollectionAssert.AreEqual(new[] { fairSite }, dawn2.SitesBuilt);

            // Start TrainingGround on site 1 and demolish both to check half refunds (rounded down).
            int copperBeforetg = g.Copper;
            int woodBeforeTg = g.Stock[Guild.WoodId];
            int stoneBeforeTg = g.Stock[Guild.StoneId];
            int peltBeforeTg = g.Stock["piel_lobo"];
            Assert.IsTrue(g.StartSite(1, GuildSiteKind.TrainingGround));
            Assert.AreEqual(copperBeforetg - 1000, g.Copper);
            Assert.AreEqual(woodBeforeTg - 45, g.Stock[Guild.WoodId]);
            Assert.AreEqual(stoneBeforeTg - 15, g.Stock[Guild.StoneId]);
            Assert.AreEqual(peltBeforeTg - 3, g.Stock["piel_lobo"]);

            Assert.IsFalse(g.DemolishSite(99), "cannot demolish unknown site");
            Assert.IsTrue(g.DemolishSite(1));
            Assert.IsFalse(g.Sites.ContainsKey(1));
            Assert.AreEqual(copperBeforetg - 1000 + 500, g.Copper);
            Assert.AreEqual(woodBeforeTg - 45 + 22, g.Stock[Guild.WoodId]);
            Assert.AreEqual(stoneBeforeTg - 15 + 7, g.Stock[Guild.StoneId]);
            Assert.AreEqual(peltBeforeTg - 3 + 1, g.Stock["piel_lobo"]);

            // Demolishing the finished Fair on site 0 also refunds half and frees site 0.
            int copperBeforeFairDemolish = g.Copper;
            int woodBeforeFairDemolish = g.Stock[Guild.WoodId];
            int stoneBeforeFairDemolish = g.Stock[Guild.StoneId];
            Assert.IsTrue(g.DemolishSite(0));
            Assert.IsFalse(g.Sites.ContainsKey(0));
            Assert.AreEqual(copperBeforeFairDemolish + 750, g.Copper);
            Assert.AreEqual(woodBeforeFairDemolish + 30, g.Stock[Guild.WoodId]);
            Assert.AreEqual(stoneBeforeFairDemolish + 7, g.Stock[Guild.StoneId]);
            Assert.AreEqual(1, g.Stock["seda_arana"]);
        }

        [Test]
        public void SaveAndLoadKeepBuildingAndFinishedSitesAndOlderSavesLoadNone()
        {
            var plan = TownPlan.Generate(2);
            var g = new Guild { Day = 1, Copper = 20000 };
            g.SetSiteCount(plan.GuildSites.Count);
            g.Stock[Guild.WoodId] = 300;
            g.Stock[Guild.StoneId] = 300;
            g.Stock["mineral_hierro"] = 30;

            // Site 0: Park (1 day), finish it.
            Assert.IsTrue(g.StartSite(0, GuildSiteKind.Park));
            g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.IsFalse(g.Sites[0].Building);

            // Site 2: Temple (4 days), advance 1 day so it is still building at day 3.
            Assert.IsTrue(g.StartSite(2, GuildSiteKind.Temple));
            double templeStartDay = g.Sites[2].BuildStartDay;
            g.Advance(Guild.DaySeconds, new Random(2), (r, d, n) => "Contrato");
            Assert.IsTrue(g.Sites[2].Building);

            var data = SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)));
            Assert.AreEqual(36, SaveFormat.Version);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var restored = SaveFormat.Restore(data);
            restored.SetSiteCount(plan.GuildSites.Count);

            Assert.AreEqual(2, restored.Sites.Count);
            Assert.IsTrue(restored.Sites.ContainsKey(0));
            Assert.AreEqual((0, GuildSiteKind.Park, false, 0.0),
                (restored.Sites[0].SiteId, restored.Sites[0].Kind, restored.Sites[0].Building, restored.Sites[0].BuildStartDay));

            Assert.IsTrue(restored.Sites.ContainsKey(2));
            Assert.AreEqual((2, GuildSiteKind.Temple, true),
                (restored.Sites[2].SiteId, restored.Sites[2].Kind, restored.Sites[2].Building));
            Assert.AreEqual(templeStartDay, restored.Sites[2].BuildStartDay, 1e-9);

            // 2 more days (total 3 of 4): still building; 4th day: finished.
            restored.Advance(Guild.DaySeconds, new Random(3), (r, d, n) => "Contrato");
            restored.Advance(Guild.DaySeconds, new Random(4), (r, d, n) => "Contrato");
            Assert.IsTrue(restored.Sites[2].Building);
            var finishDawn = restored.Advance(Guild.DaySeconds, new Random(5), (r, d, n) => "Contrato");
            Assert.IsFalse(restored.Sites[2].Building);
            CollectionAssert.AreEqual(new[] { restored.Sites[2] }, finishDawn.SitesBuilt);

            // Older saves load with no sites.
            var v33 = SaveFormat.Restore(SaveFormat.Read("{\"Version\":33,\"Copper\":100}"));
            Assert.IsEmpty(v33.Sites);
        }

        [Test]
        public void GuildBuildCostByDistrictAndUseAndStartGuildBuildValidation()
        {
            var plan = TownPlan.Generate(1);
            var g = new Guild { Day = 1, PlotPrice = Guild.DefaultPlotPrice, Copper = 0 };
            var outer = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart);
            var middle = plan.Plots.First(p => p.District == District.Middle);
            var noble = plan.Plots.First(p => p.District == District.Noble);

            // House costs by district.
            Assert.AreEqual((30, 15, 3 * g.WorkerFee(outer.PriceFactor), 3), g.GuildBuildCost(outer));
            Assert.AreEqual((45, 25, 3 * g.WorkerFee(middle.PriceFactor), 3), g.GuildBuildCost(middle));
            Assert.AreEqual((75, 40, 3 * g.WorkerFee(noble.PriceFactor), 3), g.GuildBuildCost(noble));
            Assert.AreEqual((2400, 7200, 12000), (g.GuildBuildCost(outer).workers, g.GuildBuildCost(middle).workers, g.GuildBuildCost(noble).workers));

            // Shop costs by district.
            Assert.IsTrue(g.SetPlotUse(outer.Id, true));
            Assert.IsTrue(g.SetPlotUse(middle.Id, true));
            Assert.IsTrue(g.SetPlotUse(noble.Id, true));
            Assert.AreEqual((40, 20, 3 * g.WorkerFee(TownTuning.PriceFactor(District.Outer, true)), 3), g.GuildBuildCost(outer));
            Assert.AreEqual((55, 30, 3 * g.WorkerFee(TownTuning.PriceFactor(District.Middle, true)), 3), g.GuildBuildCost(middle));
            Assert.AreEqual((95, 50, 3 * g.WorkerFee(TownTuning.PriceFactor(District.Noble, true)), 3), g.GuildBuildCost(noble));
            Assert.AreEqual((7200, 12000, 19200), (g.GuildBuildCost(outer).workers, g.GuildBuildCost(middle).workers, g.GuildBuildCost(noble).workers));

            // Switch outer back to house and test MissingForGuildBuild + StartGuildBuild failure when short.
            Assert.IsTrue(g.SetPlotUse(outer.Id, false));
            Assert.IsFalse(g.StartGuildBuild(null, 1));
            Assert.AreEqual((30, 15, 2400), g.MissingForGuildBuild(outer));
            Assert.IsFalse(g.StartGuildBuild(outer, 42));

            g.Stock[Guild.WoodId] = 29;
            g.Stock[Guild.StoneId] = 15;
            g.Copper = 2400;
            Assert.AreEqual((1, 0, 0), g.MissingForGuildBuild(outer));
            Assert.IsFalse(g.StartGuildBuild(outer, 42));

            g.Stock[Guild.WoodId] = 30;
            g.Stock[Guild.StoneId] = 14;
            Assert.AreEqual((0, 1, 0), g.MissingForGuildBuild(outer));
            Assert.IsFalse(g.StartGuildBuild(outer, 42));

            g.Stock[Guild.StoneId] = 15;
            g.Copper = 2399;
            Assert.AreEqual((0, 0, 1), g.MissingForGuildBuild(outer));
            Assert.IsFalse(g.StartGuildBuild(outer, 42));

            // Exact resources and copper succeed and deduct exact cost.
            g.Copper = 2400;
            Assert.AreEqual((0, 0, 0), g.MissingForGuildBuild(outer));
            Assert.IsTrue(g.StartGuildBuild(outer, 42));
            Assert.AreEqual(0, g.Copper);
            Assert.IsFalse(g.Stock.ContainsKey(Guild.WoodId));
            Assert.IsFalse(g.Stock.ContainsKey(Guild.StoneId));
            Assert.IsTrue(g.PlotTaken(outer.Id));
            Assert.IsFalse(g.SetPlotUse(outer.Id, true), "taken plot cannot change use");
            Assert.IsFalse(g.StartGuildBuild(outer, 99), "cannot build on taken plot");

            var builtHome = g.Homes.Single();
            Assert.IsNull(builtHome.Owner);
            Assert.AreEqual((outer.Id, 42, false, true, true, 1.0, HomeStage.Plot, false),
                (builtHome.Plot, builtHome.Seed, builtHome.IsShop, builtHome.GuildBuilt, builtHome.Building, builtHome.BuildStartDay, builtHome.Stage, builtHome.ForSale));
        }

        [Test]
        public void GuildBuildFinishesAfterThreeDaysSetsResalePriceAndSellsToNpcAndMerchant()
        {
            var plan = TownPlan.Generate(2);
            var g = new Guild { Day = 1, PlotPrice = Guild.DefaultPlotPrice, Copper = 50000, Story = RealData() };
            var housePlot = plan.Plots.First(p => p.District == District.Middle);
            var shopPlot = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart);
            Assert.IsTrue(g.SetPlotUse(shopPlot.Id, true));

            g.Stock[Guild.WoodId] = 200;
            g.Stock[Guild.StoneId] = 200;

            Assert.IsTrue(g.StartGuildBuild(housePlot, 11));
            Assert.IsTrue(g.StartGuildBuild(shopPlot, 22));
            var house = g.Homes.Single(h => h.Plot == housePlot.Id);
            var shop = g.Homes.Single(h => h.Plot == shopPlot.Id);

            // Days 1 and 2 elapsed: still building after 2 days.
            var dawn1 = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            var dawn2 = g.Advance(Guild.DaySeconds, new Random(2), (r, d, n) => "Contrato");
            Assert.IsTrue(house.Building);
            Assert.IsFalse(house.ForSale);
            Assert.AreEqual(HomeStage.Plot, house.Stage);
            Assert.IsTrue(shop.Building);
            Assert.IsFalse(shop.ForSale);
            Assert.IsEmpty(dawn1.Built);
            Assert.IsEmpty(dawn2.Built);
            Assert.IsEmpty(g.BuiltPending);

            // Day 3 elapsed: both finish and become ForSale; house is Cottage, shop stays Plot.
            var dawn3 = g.Advance(Guild.DaySeconds, new Random(3), (r, d, n) => "Contrato");
            Assert.IsFalse(house.Building);
            Assert.IsTrue(house.ForSale);
            Assert.AreEqual(HomeStage.Cottage, house.Stage);
            Assert.IsFalse(shop.Building);
            Assert.IsTrue(shop.ForSale);
            Assert.AreEqual(HomeStage.Plot, shop.Stage);
            CollectionAssert.AreEquivalent(new[] { house, shop }, dawn3.Built);
            CollectionAssert.AreEquivalent(new[] { house, shop }, g.BuiltPending);

            // ResalePrice formula for the guild-built middle house:
            // plot 30000 + wood 45*20 (900) + stone 25*15 (375) + workers 3*2400 (7200) = 38475; * 1.3 = 50017.5 -> 50018.
            int woodPrice = g.Story.FindResource(Guild.WoodId).Price;
            int stonePrice = g.Story.FindResource(Guild.StoneId).Price;
            var (hw, hst, hWorkers, _) = g.GuildBuildCost(housePlot);
            int expectedHousePrice = (int)Math.Round(
                (g.PriceFor(housePlot) + hw * woodPrice + hst * stonePrice + hWorkers) * (1 + Guild.ResaleMarkup),
                MidpointRounding.AwayFromZero);
            Assert.AreEqual(50018, expectedHousePrice);
            Assert.AreEqual(expectedHousePrice, g.ResalePrice(house, housePlot.PriceFactor));
            Assert.AreEqual(expectedHousePrice, g.ResalePrice(house, plan));

            // ResalePrice formula for the guild-built outer shop:
            // plot 30000 + wood 40*20 (800) + stone 20*15 (300) + workers 3*2400 (7200) = 38300; * 1.3 = 49790.
            var (sw, sst, sWorkers, _) = g.GuildBuildCost(shopPlot);
            int expectedShopPrice = (int)Math.Round(
                (g.PriceFor(shopPlot) + sw * woodPrice + sst * stonePrice + sWorkers) * (1 + Guild.ResaleMarkup),
                MidpointRounding.AwayFromZero);
            Assert.AreEqual(49790, expectedShopPrice);
            Assert.AreEqual(expectedShopPrice, g.ResalePrice(shop, TownTuning.PriceFactor(shopPlot.District, true)));
            Assert.AreEqual(expectedShopPrice, g.ResalePrice(shop, plan));

            // An NPC with enough copper picks and buys the guild-built house through BuyPlot.
            string npcName = Enumerable.Range(0, 100).Select(i => $"NPC{i}").First(n => !Guild.IsMerchant(new Adventurer(n)));
            var buyer = new Adventurer(npcName) { Traits = new List<string>(), Copper = 100000 };
            g.Adventurers.Add(buyer);
            var pickedHousePlot = g.PickPlotFor(buyer, plan, comfortably: true);
            Assert.IsNotNull(pickedHousePlot);
            Assert.AreEqual(housePlot.Id, pickedHousePlot.Id);

            int tillBeforeHouse = g.Copper;
            Assert.IsTrue(g.BuyPlot(buyer, pickedHousePlot.Id, 999, pickedHousePlot.PriceFactor));
            Assert.AreEqual(100000 - expectedHousePrice, buyer.Copper);
            Assert.AreEqual(tillBeforeHouse + expectedHousePrice, g.Copper);
            Assert.AreSame(buyer, house.Owner);
            Assert.IsFalse(house.ForSale);
            Assert.IsTrue(house.GuildBuilt);
            Assert.AreEqual(HomeStage.Cottage, house.Stage);

            // A merchant picks the guild-built shop through PickShopPlotFor and buys it through BuyResaleShop with Owed set.
            string merchantName = Enumerable.Range(0, 100).Select(i => $"NPC{i}").First(n => Guild.IsMerchant(new Adventurer(n)));
            int down = Guild.ShopDownPaymentFor(expectedShopPrice);
            int comfortableDown = (int)Math.Ceiling(down * Guild.BuyComfort);
            var merchant = new Adventurer(merchantName) { Traits = new List<string>(), Copper = comfortableDown };
            g.Adventurers.Add(merchant);

            var pickedShopPlot = g.PickShopPlotFor(merchant, plan, comfortably: true);
            Assert.IsNotNull(pickedShopPlot);
            Assert.AreEqual(shopPlot.Id, pickedShopPlot.Id);

            int tillBeforeShop = g.Copper;
            Assert.IsTrue(g.BuyResaleShop(merchant, shop, TownTuning.PriceFactor(pickedShopPlot.District, true)));
            Assert.AreEqual(comfortableDown - down, merchant.Copper);
            Assert.AreEqual(tillBeforeShop + down, g.Copper);
            Assert.AreSame(merchant, shop.Owner);
            Assert.IsFalse(shop.ForSale);
            Assert.IsTrue(shop.GuildBuilt);
            Assert.AreEqual(Guild.TradeOf(merchant.Name), shop.Trade);
            Assert.AreEqual(expectedShopPrice - down, shop.Owed);
        }

        [Test]
        public void SaveAndLoadKeepBuildingAndForSaleGuildHomesAndOlderSavesDefaultGuildBuiltFalse()
        {
            var plan = TownPlan.Generate(3);
            var g = new Guild { Day = 1, PlotPrice = Guild.DefaultPlotPrice, Copper = 100000, Story = RealData() };
            var housePlot = plan.Plots.First(p => p.District == District.Outer && p.Band < TownTuning.OpenBandsAtStart);
            var shopPlot = plan.Plots.First(p => p.District == District.Middle);
            Assert.IsTrue(g.SetPlotUse(shopPlot.Id, true));
            g.Stock[Guild.WoodId] = 300;
            g.Stock[Guild.StoneId] = 300;

            // Start house on day 1 and finish it after 3 days so it is ForSale.
            Assert.IsTrue(g.StartGuildBuild(housePlot, 101));
            for (int d = 0; d < Guild.GuildBuildDays; d++)
                g.Advance(Guild.DaySeconds, new Random(10 + d), (r, dn, n) => "Contrato");
            var finishedHouse = g.Homes.Single(h => h.Plot == housePlot.Id);
            Assert.IsTrue(finishedHouse.ForSale);
            Assert.IsFalse(finishedHouse.Building);

            // Start shop and advance 1 day so it is still Building.
            Assert.IsTrue(g.StartGuildBuild(shopPlot, 202));
            double shopStartDay = g.Homes.Single(h => h.Plot == shopPlot.Id).BuildStartDay;
            g.Advance(Guild.DaySeconds, new Random(20), (r, dn, n) => "Contrato");

            var data = SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)));
            Assert.AreEqual(36, SaveFormat.Version);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var restored = SaveFormat.Restore(data, RealData());

            Assert.AreEqual(2, restored.Homes.Count);
            var rHouse = restored.Homes.Single(h => h.Plot == housePlot.Id);
            Assert.IsNull(rHouse.Owner);
            Assert.AreEqual((HomeStage.Cottage, false, true, false, true, 101),
                (rHouse.Stage, rHouse.Building, rHouse.ForSale, rHouse.IsShop, rHouse.GuildBuilt, rHouse.Seed));

            var rShop = restored.Homes.Single(h => h.Plot == shopPlot.Id);
            Assert.IsNull(rShop.Owner);
            Assert.AreEqual((HomeStage.Plot, true, false, true, true, 202),
                (rShop.Stage, rShop.Building, rShop.ForSale, rShop.IsShop, rShop.GuildBuilt, rShop.Seed));
            Assert.AreEqual(shopStartDay, rShop.BuildStartDay, 1e-9);

            // 1 more day (2 of 3): still building; 3rd day: finishes and goes ForSale.
            restored.Advance(Guild.DaySeconds, new Random(21), (r, dn, n) => "Contrato");
            Assert.IsTrue(rShop.Building);
            restored.Advance(Guild.DaySeconds, new Random(22), (r, dn, n) => "Contrato");
            Assert.IsFalse(rShop.Building);
            Assert.IsTrue(rShop.ForSale);

            // Older save loads GuildBuilt false.
            const string v34 = "{\"Version\":34,\"Homes\":[{\"Owner\":-1,\"Plot\":0,\"Stage\":3,\"ForSale\":true,\"Seed\":5}]}";
            var old = SaveFormat.Restore(SaveFormat.Read(v34));
            Assert.AreEqual(1, old.Homes.Count);
            Assert.IsFalse(old.Homes[0].GuildBuilt);
        }

        [Test]
        public void FinishedSiteCountCountsOnlyFinishedParksAndApplyParkGatheringRestoresSocialAndRaisesAffinityOncePerPair()
        {
            var g = new Guild { Day = 1 };
            g.SetSiteCount(4);
            Assert.AreEqual(0, g.FinishedSiteCount(GuildSiteKind.Park));

            g.Sites[0] = new GuildSiteState { SiteId = 0, Kind = GuildSiteKind.Park, Building = true, BuildStartDay = 1 };
            g.Sites[1] = new GuildSiteState { SiteId = 1, Kind = GuildSiteKind.Park, Building = false };
            g.Sites[2] = new GuildSiteState { SiteId = 2, Kind = GuildSiteKind.Fair, Building = false };
            g.Sites[3] = new GuildSiteState { SiteId = 3, Kind = GuildSiteKind.Park, Building = false };

            Assert.AreEqual(2, g.FinishedSiteCount(GuildSiteKind.Park));
            Assert.AreEqual(1, g.FinishedSiteCount(GuildSiteKind.Fair));
            Assert.AreEqual(0, g.FinishedSiteCount(GuildSiteKind.Temple));

            var a = new Adventurer("Ana") { Social = 50 };
            var b = new Adventurer("Beto") { Social = 85 };
            var c = new Adventurer("Carla") { Social = NeedsTuning.Full };
            g.Adventurers.AddRange(new[] { a, b, c });

            // Three adventurers leave the park gathering one by one: each pairs only with those still there.
            g.ApplyParkGathering(a, new[] { b, c });
            Assert.AreEqual(80, a.Social, 1e-9);
            Assert.AreEqual(Guild.ParkAffinityGain, g.Affinity(a, b));
            Assert.AreEqual(Guild.ParkAffinityGain, g.Affinity(a, c));
            Assert.AreEqual(0, g.Affinity(b, c));

            g.ApplyParkGathering(b, new[] { c });
            Assert.AreEqual(NeedsTuning.Full, b.Social, 1e-9);
            Assert.AreEqual(Guild.ParkAffinityGain, g.Affinity(a, b));
            Assert.AreEqual(Guild.ParkAffinityGain, g.Affinity(a, c));
            Assert.AreEqual(Guild.ParkAffinityGain, g.Affinity(b, c));

            g.ApplyParkGathering(c, Array.Empty<Adventurer>());
            Assert.AreEqual(NeedsTuning.Full, c.Social, 1e-9);
            Assert.AreEqual(2, g.Affinity(a, b));
            Assert.AreEqual(2, g.Affinity(a, c));
            Assert.AreEqual(2, g.Affinity(b, c));
        }
    }
}
