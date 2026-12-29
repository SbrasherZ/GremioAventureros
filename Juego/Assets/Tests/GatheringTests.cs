using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    // Gathering missions for wood and stone, keeping house materials, buying materials and Foundation requirements.
    public class GatheringTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        [Test]
        public void PiedraResourceExistsWithRarityAndTrivial()
        {
            var data = RealData();
            var stone = data.FindResource(Guild.StoneId);
            Assert.IsNotNull(stone);
            Assert.AreEqual(15, stone.Price);
            Assert.AreEqual(Rarity.Common, stone.Rarity);
            Assert.IsTrue(stone.Trivial);
            Assert.IsNotNull(data.FindResource(Guild.WoodId));
        }

        [Test]
        public void DawnPostsDailyGatherJobsAlternatingWoodAndStoneAtRankF()
        {
            var g = new Guild { Rank = Rank.B };
            var dawn = g.Advance(0, new Random(1), (r, d, n) => $"C {r}", null,
                id => id == Guild.WoodId ? "Recolectar madera" : "Recolectar piedra");

            var gather = dawn.Posted.FindAll(m => m.Gathers != null);
            Assert.AreEqual(Guild.DailyGatherJobs, gather.Count);
            Assert.IsTrue(gather.TrueForAll(m => !m.IsDungeon && m.Rank == Rank.F && m.PostedDay == 1));
            CollectionAssert.AreEqual(
                new[] { Guild.WoodId, Guild.StoneId, Guild.WoodId },
                gather.Select(m => m.Gathers));
            CollectionAssert.AreEqual(
                new[] { "Recolectar madera", "Recolectar piedra", "Recolectar madera" },
                gather.Select(m => m.Name));
        }

        [Test]
        public void GatherOnGatheringMissionBringsOnlyThatResourceInRangeAndLeavesOtherRngIntact()
        {
            var g = new Guild { Story = RealData() };
            var woodJob = g.Gathering(Rank.F, Guild.WoodId, "Recolectar madera");
            var stoneJob = g.Gathering(Rank.F, Guild.StoneId, "Recolectar piedra");

            for (int seed = 0; seed < 30; seed++)
            {
                var ok = g.Gather(woodJob, 1, MissionResult.Success, new Random(seed));
                Assert.IsNull(ok.Place);
                Assert.IsNull(ok.Enemy);
                Assert.AreEqual(1, ok.Items.Count);
                Assert.AreEqual(Guild.WoodId, ok.Items[0].resource.Id);
                Assert.That(ok.Items[0].units, Is.InRange(Guild.GatherHaulMin, Guild.GatherHaulMax));

                var fail = g.Gather(stoneJob, 1, MissionResult.Failure, new Random(seed));
                Assert.AreEqual(1, fail.Items.Count);
                Assert.AreEqual(Guild.StoneId, fail.Items[0].resource.Id);
                Assert.That(fail.Items[0].units, Is.InRange(Guild.GatherHaulMin / 2, Guild.GatherHaulMax / 2));
            }

            // Non-gathering mission uses the same rng sequence as before.
            var normal = g.Job(Rank.F, "Encargo");
            var r1 = new Random(42);
            var h1 = g.Gather(normal, 1, MissionResult.Success, r1);
            var r2 = new Random(42);
            var h2 = g.Gather(normal, 1, MissionResult.Success, r2);
            Assert.AreEqual((h1.Units, r1.Next()), (h2.Units, r2.Next()));
        }

        [Test]
        public void PlotOwnerKeepsUpToHouseMaterialsAndSellsSurplusAndDawnMerchantSkipsNeeded()
        {
            var g = new Guild { Story = RealData(), Seed = 1, Day = 1, Copper = 5000 };
            var ana = new Adventurer("Ana") { Copper = 20000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, 0, 1));
            Assert.AreEqual((Guild.HouseWood, Guild.HouseStone), g.MaterialsNeeded(ana));

            var wood = g.Story.FindResource(Guild.WoodId);
            var stone = g.Story.FindResource(Guild.StoneId);
            ana.Pack[Guild.WoodId] = 13; // 10 kept in chest, 3 sold
            ana.Pack[Guild.StoneId] = 6; // all 6 kept in chest
            int paid = g.SellPack(ana);
            Assert.AreEqual(3 * g.BuyPrice(wood), paid);
            Assert.AreEqual(Guild.HouseWood, g.Owned(ana, Guild.WoodId));
            Assert.AreEqual(6, g.Owned(ana, Guild.StoneId));
            Assert.IsEmpty(ana.Pack);
            Assert.AreEqual(3, g.Stock[Guild.WoodId]);
            Assert.IsFalse(g.Stock.ContainsKey(Guild.StoneId));

            // Add stone surplus + non-material item, then advance to dawn: merchant buys only surplus and non-materials.
            ana.Pack[Guild.StoneId] = 6;  // 6 in chest + 6 in pack = 12 (10 kept, 2 bought by merchant)
            ana.Pack["gel_slime"] = 2;    // bought by merchant
            var gel = g.Story.FindResource("gel_slime");
            int before = ana.Copper;
            var dawn = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "C");
            int expectedMerchant = (int)(2 * g.PriceOn(stone, 2) * Guild.MerchantPrice)
                + (int)(2 * g.PriceOn(gel, 2) * Guild.MerchantPrice);
            Assert.AreEqual((4, expectedMerchant), (dawn.MerchantUnits, dawn.MerchantPaid));
            Assert.AreEqual(before + expectedMerchant, ana.Copper);
            Assert.AreEqual(Guild.HouseWood, g.Owned(ana, Guild.WoodId));
            Assert.AreEqual(Guild.HouseStone, g.Owned(ana, Guild.StoneId));
            Assert.IsFalse(ana.Pack.ContainsKey("gel_slime"));
        }

        [Test]
        public void FoundationRequiresAndConsumesHouseWoodAndHouseStone()
        {
            var g = new Guild { Story = RealData(), Copper = 100 };
            var ana = new Adventurer("Ana") { Copper = 50000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, 0, 1));

            ana.Pack[Guild.WoodId] = Guild.HouseWood - 1;
            ana.Pack[Guild.StoneId] = Guild.HouseStone;
            int copperBefore = ana.Copper;
            Assert.IsFalse(g.StartBuilding(ana), "missing wood");
            Assert.AreEqual(copperBefore, ana.Copper);

            ana.Pack[Guild.WoodId] = Guild.HouseWood + 2;
            ana.Pack[Guild.StoneId] = Guild.HouseStone;
            Assert.IsTrue(g.StartBuilding(ana));
            Assert.AreEqual(copperBefore - g.WorkerFee(), ana.Copper);
            Assert.AreEqual(2, g.Owned(ana, Guild.WoodId));
            Assert.AreEqual(0, g.Owned(ana, Guild.StoneId));
            Assert.AreEqual((0, 0), g.MaterialsNeeded(ana), "no longer needed once building started");
        }

        [Test]
        public void BuyMaterialsBuysFromOtherAdventurersFirstThenFromStockWithinCopper()
        {
            var g = new Guild { Story = RealData(), Seed = 3, Day = 1, Copper = 100 };
            var buyer = new Adventurer("Ana") { Copper = 20000 };
            var freeSeller = new Adventurer("Bram");
            var plotSeller = new Adventurer("Iris") { Copper = 20000 };
            g.Adventurers.AddRange(new[] { buyer, freeSeller, plotSeller });
            Assert.IsTrue(g.BuyPlot(buyer, 0, 1));
            Assert.IsTrue(g.BuyPlot(plotSeller, 1, 2));

            // plotSeller keeps their own 10 wood and only sells surplus (2); freeSeller has 4 wood and 5 stone.
            freeSeller.Pack[Guild.WoodId] = 4;
            freeSeller.Pack[Guild.StoneId] = 5;
            plotSeller.Pack[Guild.WoodId] = 12;
            // Guild Stock holds the rest.
            g.Stock[Guild.WoodId] = 10;
            g.Stock[Guild.StoneId] = 10;

            var wood = g.Story.FindResource(Guild.WoodId);
            var stone = g.Story.FindResource(Guild.StoneId);
            int expectedSpent = 6 * wood.Price + 5 * stone.Price
                + 4 * g.DefaultStallPrice(wood) + 5 * g.DefaultStallPrice(stone);
            int tillBefore = g.Copper, buyerBefore = buyer.Copper;

            string text = g.BuyMaterials(buyer);
            Assert.IsNotNull(text);
            StringAssert.Contains("madera", text);
            StringAssert.Contains("piedra", text);

            Assert.AreEqual(Guild.HouseWood, g.Owned(buyer, Guild.WoodId));
            Assert.AreEqual(Guild.HouseStone, g.Owned(buyer, Guild.StoneId));
            Assert.AreEqual(Guild.HouseWood, g.HomeOf(buyer).Chest[Guild.WoodId], "purchases go into the buyer's chest");
            Assert.AreEqual(Guild.HouseStone, g.HomeOf(buyer).Chest[Guild.StoneId]);
            Assert.AreEqual(0, g.Owned(freeSeller, Guild.WoodId));
            Assert.AreEqual(0, g.Owned(freeSeller, Guild.StoneId));
            Assert.AreEqual(Guild.HouseWood, g.Owned(plotSeller, Guild.WoodId), "plot owner keeps their own 10");
            Assert.AreEqual(4 * wood.Price + 5 * stone.Price, freeSeller.Copper);
            Assert.AreEqual(20000 - Guild.DefaultPlotPrice + 2 * wood.Price, plotSeller.Copper);
            Assert.AreEqual(6, g.Stock[Guild.WoodId]);
            Assert.AreEqual(5, g.Stock[Guild.StoneId]);
            Assert.AreEqual(tillBefore + 4 * g.DefaultStallPrice(wood) + 5 * g.DefaultStallPrice(stone), g.Copper);
            Assert.AreEqual(buyerBefore - expectedSpent, buyer.Copper);

            // Nothing left to buy once stocked up.
            Assert.IsNull(g.BuyMaterials(buyer));

            // Limited copper: buys only what Copper pays.
            var poor = new Adventurer("Ciro") { Copper = Guild.DefaultPlotPrice };
            g.Adventurers.Add(poor);
            Assert.IsTrue(g.BuyPlot(poor, 2, 3));
            // BuyPlot spent DefaultPlotPrice, so give exact copper for 2 wood from another adventurer.
            freeSeller.Pack[Guild.WoodId] = 5;
            poor.Copper = wood.Price * 2 + 5;
            Assert.IsNotNull(g.BuyMaterials(poor));
            Assert.AreEqual(2, g.Owned(poor, Guild.WoodId));
            Assert.AreEqual(5, poor.Copper);
            Assert.AreEqual(3, g.Owned(freeSeller, Guild.WoodId));
        }

        [Test]
        public void GatheringMissionGathersFieldRoundTripsAndOlderSavesLoadNull()
        {
            var g = new Guild { Day = 1 };
            var wood = g.Gathering(Rank.F, Guild.WoodId, "Recolectar madera");
            wood.PostedDay = 1;
            var normal = g.Job(Rank.F, "Encargo");
            g.Board.Add(wood);
            g.Board.Add(normal);

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var restored = SaveFormat.Restore(SaveFormat.Read(json));
            Assert.AreEqual(2, restored.Board.Count);
            Assert.AreEqual(Guild.WoodId, restored.Board[0].Gathers);
            Assert.AreEqual("Recolectar madera", restored.Board[0].Name);
            Assert.IsNull(restored.Board[1].Gathers);

            // Older version (13) without Gathers loads as null and bumps Version to 14.
            const string v13 = "{\"Version\":13,\"Board\":[{\"Name\":\"Encargo\",\"Rank\":0,\"IsDungeon\":false,\"Reward\":100,\"Difficulty\":1}]}";
            var data = SaveFormat.Read(v13);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var oldGuild = SaveFormat.Restore(data);
            Assert.AreEqual(1, oldGuild.Board.Count);
            Assert.IsNull(oldGuild.Board[0].Gathers);
            Assert.IsFalse(oldGuild.Board[0].Personal);
        }

        [Test]
        public void ForestTripPropertiesAndDurationStayWithinBounds()
        {
            var g = new Guild();
            var woodTrip = g.ForestTrip(Guild.WoodId, "Ir al bosque por madera");
            var stoneTrip = g.ForestTrip(Guild.StoneId, "Ir al bosque por piedra");

            foreach (var (trip, id) in new[] { (woodTrip, Guild.WoodId), (stoneTrip, Guild.StoneId) })
            {
                Assert.IsTrue(trip.Personal);
                Assert.AreEqual(0, trip.Reward);
                Assert.AreEqual(id, trip.Gathers);
                Assert.IsFalse(trip.IsDungeon);
                Assert.AreEqual(0, trip.PostedDay);
                Assert.AreEqual(0, g.GuildShare(trip));
                Assert.AreEqual(0, Guild.ReputationFor(trip, MissionResult.Success));
                Assert.AreEqual(0, Guild.ReputationFor(trip, MissionResult.Failure));
            }

            var rng = new Random(7);
            for (int i = 0; i < 200; i++)
            {
                double hours = Guild.MissionHours(woodTrip, rng);
                Assert.That(hours, Is.InRange(Guild.ForestTripMinHours, Guild.ForestTripMaxHours));
            }
        }

        [Test]
        public void PersonalForestTripPaysNothingAndGivesResourcesToOwner()
        {
            var g = new Guild { Story = RealData(), Copper = 500, Reputation = 10, Day = 1 };
            var ana = new Adventurer("Ana", Rank.D) { Copper = 20000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, 0, 1));
            int anaCopperBefore = ana.Copper, tillBefore = g.Copper; // after the plot: buying it paid the till

            var trip = g.ForestTrip(Guild.WoodId, "Ir al bosque por madera");
            Assert.IsTrue(g.Authorize(ana, trip));
            Assert.IsEmpty(g.Board, "forest trips never touch the board");

            // Find a seed that succeeds and one that triggers a wild-animal encounter.
            Outcome okOutcome = null, encOutcome = null;
            for (int seed = 0; seed < 500 && (okOutcome == null || encOutcome == null); seed++)
            {
                var o = g.ResolveAlone(ana, trip, new Random(seed));
                if (o.Result == MissionResult.Success) okOutcome ??= o;
                else if (o.Result == MissionResult.Failure) encOutcome ??= o;
            }
            Assert.IsNotNull(okOutcome);
            Assert.IsNotNull(encOutcome);

            Assert.AreEqual(0, okOutcome.Profit);
            Assert.AreEqual(0, okOutcome.Reputation);
            Assert.AreEqual(0, encOutcome.Profit);
            Assert.AreEqual(0, encOutcome.Reputation);
            Assert.AreEqual(tillBefore, g.Copper, "till untouched");
            Assert.AreEqual(anaCopperBefore, ana.Copper, "owner unpaid");
            Assert.AreEqual(10, g.Reputation, "guild reputation untouched");
            Assert.IsEmpty(g.Deeds, "no deed recorded");
            Assert.IsNull(g.DistributeLoot(ana, trip, new Random(1)));

            // Resources gathered go into the owner's house chest up to HouseWood (no guild payment for kept units).
            var haul = g.Gather(trip, 1, okOutcome.Result, new Random(2));
            int expectedWood = haul.Units;
            Assert.That(expectedWood, Is.InRange(Guild.GatherHaulMin, Guild.GatherHaulMax));
            g.HandIn(haul, new[] { ana });
            Assert.AreEqual(expectedWood, g.Owned(ana, Guild.WoodId));
            Assert.AreEqual(expectedWood, g.HomeOf(ana).Chest[Guild.WoodId]);
            Assert.AreEqual(tillBefore, g.Copper);
            Assert.AreEqual(anaCopperBefore, ana.Copper);

            // An encounter halves the haul (just like failed gathering).
            var encHaul = g.Gather(trip, 1, encOutcome.Result, new Random(2));
            Assert.AreEqual(expectedWood / 2, encHaul.Units);
        }

        [Test]
        public void ForestTripEncountersOccurAroundFivePercentAndNeverKill()
        {
            var g = new Guild { Story = RealData() };
            var trip = g.ForestTrip(Guild.StoneId, "Ir al bosque por piedra");
            var rookie = new Adventurer("Novato", Rank.F);
            g.Adventurers.Add(rookie);

            const int rolls = 2000;
            int encounters = 0;
            for (int seed = 0; seed < rolls; seed++)
            {
                var o = g.ResolveAlone(rookie, trip, new Random(seed));
                Assert.IsEmpty(o.Dead, "nobody ever dies on a forest trip");
                Assert.IsEmpty(o.Defeated, "nobody loses gear on a forest trip");
                Assert.That(o.Result, Is.EqualTo(MissionResult.Success).Or.EqualTo(MissionResult.Failure));
                if (o.Result == MissionResult.Failure) encounters++;
            }
            Assert.That(encounters, Is.InRange((int)(rolls * 0.02), (int)(rolls * 0.09)));
        }

        [Test]
        public void InFlightForestTripRoundTripsThroughSaveAndLoad()
        {
            var g = new Guild { Day = 1 };
            var ana = new Adventurer("Ana");
            g.Adventurers.Add(ana);
            var trip = g.ForestTrip(Guild.WoodId, "Ir al bosque por madera");
            var away = new AwayParty { Mission = trip, RemainingSeconds = 90 };
            away.Members.Add(ana);

            string json = SaveFormat.Write(SaveFormat.Capture(g, new[] { away }));
            var loaded = SaveFormat.Restore(SaveFormat.Read(json));
            Assert.IsEmpty(loaded.Board);
            Assert.AreEqual(1, loaded.Away.Count);
            var restored = loaded.Away[0].Mission;
            Assert.IsTrue(restored.Personal);
            Assert.AreEqual(Guild.WoodId, restored.Gathers);
            Assert.AreEqual(0, restored.Reward);
            Assert.AreEqual("Ir al bosque por madera", restored.Name);
        }

        // Wood brought home during the 8 hours of the foundation used to be sold, though the frame needs 20 right after.
        [Test]
        public void MaterialsForTheNextStageAreKeptWhileTheHouseIsBeingBuilt()
        {
            var g = new Guild { Story = RealData(), Copper = 100000, Seed = 5 };
            var ana = new Adventurer("Ana") { Copper = 1000000 };
            g.Adventurers.Add(ana);
            Assert.IsTrue(g.BuyPlot(ana, 3, 1));
            ana.Pack[Guild.WoodId] = Guild.FoundationWood;
            ana.Pack[Guild.StoneId] = Guild.FoundationStone;
            Assert.IsTrue(g.StartBuilding(ana));

            ana.Pack[Guild.WoodId] = 8;
            g.SellPack(ana);
            Assert.AreEqual(8, g.Owned(ana, Guild.WoodId));

            ana.Pack[Guild.WoodId] = Guild.FrameWood + 5;
            g.SellPack(ana);
            Assert.AreEqual(Guild.FrameWood, g.Owned(ana, Guild.WoodId), "only what the frame needs");
        }

        // An NPC paid 48 for a potion at the counter and the potion vanished: it stayed hungry beside the apple it had bought.
        [TestCase("pocion_menor")]
        [TestCase("antidoto")]
        [TestCase("manzana")]
        [TestCase(SurvivalTuning.StewId)]
        public void WhatAnNpcBuysAtTheCounterReachesIt(string id)
        {
            var g = new Guild { Story = RealData(), Day = 1, BossAtShop = true };
            var ana = new Adventurer("Ana") { Copper = 5000, Hunger = 10 };
            g.Adventurers.Add(ana);
            g.Stock[id] = 5;
            var r = g.Story.FindResource(id);
            Assert.IsTrue(g.ListResource(id, g.PriceToday(r)));

            Assert.AreEqual(r, g.BuySupplies(ana, out int paid));
            Assert.Greater(paid, 0);
            Assert.AreEqual(1, ana.Potions + ana.Antidotes + Guild.PackCount(ana, id) + (ana.Hunger > 10 ? 1 : 0));
        }

        [Test]
        public void NobodyBuysAPotionTheyHaveNoRoomToCarry()
        {
            var g = new Guild { Story = RealData(), Day = 1, BossAtShop = true };
            var ana = new Adventurer("Ana") { Copper = 5000, Potions = Guild.CarryPotions, Antidotes = 1 };
            g.Adventurers.Add(ana);
            foreach (var id in new[] { Guild.PotionId, Guild.AntidoteId })
            {
                g.Stock[id] = 5;
                Assert.IsTrue(g.ListResource(id, g.PriceToday(g.Story.FindResource(id))));
            }
            Assert.IsNull(g.BuySupplies(ana, out _));
        }
    }
}
