using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    // Named resources sold to the Crown, plots and houses (Guild.Town.cs), their save, and the town's generated pieces.
    public class TownTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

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
                job += j.Units;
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

        [Test]
        public void WhatDoesNotFitInTheStockIsSoldAtOnceAtADiscount()
        {
            var g = new Guild { Story = RealData(), Seed = 1, Day = 1 };
            g.Stock["piel_lobo"] = Guild.StockCapacity - 1;
            Haul h = null;
            for (int seed = 0; h == null || h.Units < 3; seed++) { g.Stock["piel_lobo"] = Guild.StockCapacity - 1; g.Copper = 0; h = g.Gather(new Mission("Mazmorra", Rank.F, true, 400), 4, MissionResult.Success, new Random(seed)); }
            Assert.AreEqual(Guild.StockCapacity, g.StockUnits, "the stock fills up to its capacity");
            Assert.AreEqual(h.Units - 1, h.Overflow);
            Assert.Greater(h.OverflowPaid, 0);
            Assert.AreEqual(h.OverflowPaid, g.Copper);
            int full = h.Items.Sum(i => i.units * g.PriceToday(i.resource));
            Assert.Less(h.OverflowPaid, full, "sold at a discount");
        }

        [Test]
        public void AdventurersBuyOnePlotThenPayEachStageWhichTheBuildersFinishAtDawn()
        {
            var g = new Guild { Copper = 100 };
            var ana = new Adventurer("Ana") { Copper = 5000 };
            var bram = new Adventurer("Bram") { Copper = 300 };
            g.Adventurers.AddRange(new[] { ana, bram });
            Assert.IsTrue(g.BuyPlot(ana, 0, 42));
            Assert.AreEqual((5000 - Guild.DefaultPlotPrice, 100 + Guild.DefaultPlotPrice, Guild.DefaultPlotPrice), (ana.Copper, g.Copper, g.TownIncomeToday));
            Assert.IsFalse(g.BuyPlot(ana, 1, 1), "one home plot each");
            Assert.IsFalse(g.BuyPlot(bram, 0, 1), "plot taken");
            Assert.IsFalse(g.BuyPlot(bram, 1, 1), "cannot afford it");
            g.SetPlotPrice(250);
            Assert.IsTrue(g.BuyPlot(bram, 1, 1), "the Boss lowered the price");
            g.SetPlotPrice(1);
            Assert.AreEqual(Guild.MinPlotPrice, g.PlotPrice, "within the bounds");

            var home = g.HomeOf(ana);
            Assert.AreEqual((HomeStage.Plot, false), (home.Stage, home.Finished));
            int till = g.Copper, copper = ana.Copper;
            Assert.IsTrue(g.StartBuilding(ana));
            Assert.AreEqual(copper - Guild.CostOf(HomeStage.Foundation), ana.Copper);
            Assert.AreEqual(till + (int)(Guild.CostOf(HomeStage.Foundation) * Guild.ConstructionFee), g.Copper, "the guild keeps its works fee");
            Assert.IsFalse(g.StartBuilding(ana), "one stage at a time");
            var dawn = g.Advance(0, new Random(1), (r, d) => "Contrato"); // day 1
            CollectionAssert.AreEqual(new[] { home }, dawn.Built);
            Assert.AreEqual((HomeStage.Foundation, false), (home.Stage, home.Building));
            Assert.AreEqual(0, g.TownIncomeToday, "today's income starts again at dawn");

            ana.Copper = 1000000;
            for (var stage = HomeStage.Frame; stage <= HomeStage.Manor; stage++)
            {
                Assert.AreEqual(stage, g.NextStage(home));
                Assert.IsTrue(g.StartBuilding(ana));
                g.Advance(Guild.DaySeconds, new Random(1), (r, d) => "Contrato");
                Assert.AreEqual(stage, home.Stage);
            }
            Assert.IsNull(g.NextStage(home), "a manor is the last stage");
            Assert.IsFalse(g.StartBuilding(ana));

            g.ReleaseHome(bram);
            Assert.IsFalse(g.PlotTaken(1), "someone who leaves gives the plot back");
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
            var a = new Adventurer("Ana") { Copper = 9000, Tent = 3 };
            var b = new Adventurer("Bram") { Tent = 0 };
            g.Adventurers.AddRange(new[] { a, b });
            g.Stock["piel_lobo"] = 12;
            g.Stock["gel_slime"] = 3;
            g.SetPlotPrice(1700);
            g.SetPlotPrice(1700);
            Assert.IsTrue(g.BuyPlot(a, 4, 777));
            Assert.IsTrue(g.StartBuilding(a));
            var r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g, new Mission[0]))));
            CollectionAssert.AreEquivalent(g.Stock, r.Stock);
            Assert.AreEqual((1234, 1700), (r.Seed, r.PlotPrice));
            var h = r.Homes.Single();
            Assert.AreEqual((r.Adventurers[0], 4, HomeStage.Plot, true, 777), (h.Owner, h.Plot, h.Stage, h.Building, h.Seed));
            Assert.AreEqual((3, 0), (r.Adventurers[0].Tent.Value, r.Adventurers[1].Tent.Value));

            // Version 6: no stock, no homes, no price; the loose resource value stays and sells with the stock.
            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":6,\"Copper\":5,\"ResourceValue\":40,\"Adventurers\":[{\"Name\":\"Ana\"}]}"));
            Assert.AreEqual((Guild.DefaultPlotPrice, 40, 0, 0), (old.PlotPrice, old.ResourceValue, old.Homes.Count, old.Stock.Count));
            Assert.IsNull(old.Adventurers[0].Tent, "pitched on loading");
            Assert.AreEqual(40, old.SellResources());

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
                foreach (HomeStage stage in Enum.GetValues(typeof(HomeStage)))
                    foreach (bool building in new[] { false, true })
                    {
                        if (building && stage == HomeStage.Manor) continue;
                        var looks = new HashSet<string>();
                        for (int seed = 1; seed <= 6; seed++)
                        {
                            var a = Make(Furniture.House(seed, style, stage, building, "Ana"));
                            Assert.AreEqual(Fingerprint(a), Fingerprint(Make(Furniture.House(seed, style, stage, building, "Ana"))), $"{stage}: same seed, same house");
                            looks.Add(Fingerprint(a));
                            var b = BoundsOf(a);
                            Assert.GreaterOrEqual(b.min.y, -0.06f, $"{stage} #{seed} sinks into the ground");
                            Assert.LessOrEqual(Mathf.Max(-b.min.x, b.max.x, -b.min.z, b.max.z), Furniture.PlotHalf + 0.05f, $"{stage} #{seed} leaves its plot: {b}");
                            var L = Furniture.Layout(seed, stage);
                            Assert.Less(L.DoorStep.z, L.Front, "the door step is in front of the house");
                        }
                        Assert.Greater(looks.Count, 4, $"{stage}: six seeds, as many houses");
                    }
                // A house keeps its looks as it grows: the same seed has the same walls, roof and paint at every tier.
                var cottage = Furniture.Layout(9, HomeStage.Cottage);
                var manor = Furniture.Layout(9, HomeStage.Manor);
                Assert.AreEqual((cottage.Walls, cottage.Tint, cottage.Paint, cottage.Fence), (manor.Walls, manor.Tint, manor.Paint, manor.Fence));
                Assert.Greater(manor.W * manor.D + manor.WingW * manor.WingD, cottage.W * cottage.D);

                var tents = new HashSet<string>();
                for (int seed = 0; seed < 12; seed++)
                {
                    var t = Make(Furniture.Tent(seed * 7919, style, "Mira"));
                    tents.Add(Fingerprint(t));
                    var b = BoundsOf(t);
                    Assert.GreaterOrEqual(b.min.y, -0.01f, "a tent stands on the ground");
                    Assert.LessOrEqual(Mathf.Max(-b.min.x, b.max.x, -b.min.z, b.max.z), 1.6f, $"tent {seed} leaves its pitch: {b}");
                    Assert.Greater(b.size.y, 1.6f, "someone fits inside");
                }
                Assert.Greater(tents.Count, 10);
                Assert.IsNotNull(Make(Furniture.Square(style)).GetComponentInChildren<TextMesh>(), "the signpost has words");
            }
            finally
            {
                foreach (var go in made) Object.DestroyImmediate(go);
            }
        }
    }
}
