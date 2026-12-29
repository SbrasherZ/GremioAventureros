using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class ErrandBoardPlayableTests
    {
        static ErrandLibrary RealLibrary()
        {
            string dir = Path.Combine(Application.dataPath, "Resources", "Encargos");
            var files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.IsNotEmpty(files, "Expected JSON files under Resources/Encargos");
            return ErrandLibrary.Parse(files.Select(File.ReadAllText));
        }

        static NarrativeData RealStory() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        [Test]
        public void IsPlayableErrandMatchesOnlyRankFForestBoardMissions()
        {
            var forestErrand = new Errand { Biome = "forest", Rank = Rank.F, Title = "Hierbas" };
            var upperBiomeErrand = new Errand { Biome = "FOREST", Rank = Rank.F, Title = "Bosque" };
            var caveErrand = new Errand { Biome = "cave", Rank = Rank.F, Title = "Cueva" };

            Assert.IsTrue(ErrandBoardTuning.IsPlayableErrand(new Mission("Hierbas", Rank.F, false, 120) { Errand = forestErrand }));
            Assert.IsTrue(ErrandBoardTuning.IsPlayableErrand(new Mission("Bosque", Rank.F, false, 120) { Errand = upperBiomeErrand }));

            Assert.IsFalse(ErrandBoardTuning.IsPlayableErrand(null));
            Assert.IsFalse(ErrandBoardTuning.IsPlayableErrand(new Mission("Sin encargo", Rank.F, false, 120)));
            Assert.IsFalse(ErrandBoardTuning.IsPlayableErrand(new Mission("Cueva", Rank.F, false, 120) { Errand = caveErrand }));
            Assert.IsFalse(ErrandBoardTuning.IsPlayableErrand(new Mission("Rango D", Rank.D, false, 300) { Errand = forestErrand }));
            Assert.IsFalse(ErrandBoardTuning.IsPlayableErrand(new Mission("Mazmorra", Rank.F, true, 250) { Errand = forestErrand }));
            Assert.IsFalse(ErrandBoardTuning.IsPlayableErrand(new Mission("Ascenso", Rank.F, false, 200) { IsAscension = true, Errand = forestErrand }));
            Assert.IsFalse(ErrandBoardTuning.IsPlayableErrand(new Mission("Personal", Rank.F, false, 0) { Personal = true, Errand = forestErrand }));
        }

        [Test]
        public void CopyDeepClonesErrandAndIsolatesOriginalFromScaleToParty()
        {
            Assert.IsNull(ErrandRunRules.Copy(null));

            var original = new Errand
            {
                TemplateId = "goblins_granero",
                MapId = "forest_edge",
                Biome = "forest",
                SignerId = "miller",
                SignerName = "Tomás el molinero",
                Title = "Goblins en el granero",
                Body = "Anoche saquearon los sacos.",
                Seed = 777,
                Reward = 260,
                Hours = 3,
                Type = ErrandType.Recover,
                Rank = Rank.F,
                Night = false,
                Distance = ErrandDistance.Medium,
                Zone = new ErrandZone
                {
                    Id = 4,
                    Seed = 999,
                    Uses = 2,
                    Root = "Robledal",
                    MapId = "forest_edge",
                    Distance = ErrandDistance.Medium,
                },
                Enemies = new List<ErrandEnemyGroup>
                {
                    new ErrandEnemyGroup { Species = ErrandSpecies.Goblin, Spot = ErrandSpot.Camp, Count = 5 },
                    new ErrandEnemyGroup { Species = ErrandSpecies.Wolf, Spot = ErrandSpot.Patrol, Count = 2 },
                },
                Goals = new List<ErrandGoal>
                {
                    new ErrandGoal { Kind = ErrandGoalKind.Clear, Spot = ErrandSpot.Camp, Count = 5 },
                    new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = "saco_grano", Count = 3 },
                },
            };

            var copy = ErrandRunRules.Copy(original);
            Assert.IsNotNull(copy);
            Assert.AreNotSame(original, copy);
            Assert.AreNotSame(original.Zone, copy.Zone);
            Assert.AreNotSame(original.Enemies, copy.Enemies);
            Assert.AreNotSame(original.Goals, copy.Goals);
            Assert.AreEqual(original.TemplateId, copy.TemplateId);
            Assert.AreEqual(original.SignerName, copy.SignerName);
            Assert.AreEqual(original.Body, copy.Body);
            Assert.AreEqual(original.Reward, copy.Reward);
            Assert.AreEqual(original.Hours, copy.Hours);
            Assert.AreEqual(original.Zone.Seed, copy.Zone.Seed);

            copy.Reward = 410;
            copy.Zone.Uses = 9;
            ErrandRunRules.ScaleToParty(copy, partySize: 1);

            Assert.AreEqual(4, copy.Enemies[0].Count, "solo scaling shrinks camp group on copy");
            Assert.AreEqual(4, copy.Goals[0].Count, "clear goal follows scaled copy");

            Assert.AreEqual(260, original.Reward, "original reward must stay intact");
            Assert.AreEqual(2, original.Zone.Uses, "original zone must stay intact");
            Assert.AreEqual(5, original.Enemies[0].Count, "original enemy count must stay intact");
            Assert.AreEqual(2, original.Enemies[1].Count, "original patrol count must stay intact");
            Assert.AreEqual(5, original.Goals[0].Count, "original clear goal must stay intact");
            Assert.AreEqual(3, original.Goals[1].Count, "original bring goal must stay intact");
        }

        [Test]
        public void GatheredUnitsSumsTakenPickupsPerItemAndIgnoresUntaken()
        {
            var lib = RealLibrary();
            var forestMapDef = lib.Maps.First(m => string.Equals(m.Biome, ErrandBoardTuning.ForestBiome, StringComparison.OrdinalIgnoreCase));
            var forest = ForestGenerator.Generate(forestMapDef.Provides, seed: 42);

            var errand = new Errand
            {
                TemplateId = "gather_sum_test",
                MapId = forestMapDef.Id,
                Biome = ErrandBoardTuning.ForestBiome,
                Rank = Rank.F,
                Reward = 150,
                Hours = 2,
                Type = ErrandType.Gather,
                Goals = new List<ErrandGoal>
                {
                    new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = "hierbas", Count = 6 },
                    new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = "saco_grano", Count = 2 },
                },
            };

            var run = new ErrandRun(errand, forest, seed: 42);
            Assert.IsEmpty(run.GatheredUnits(), "no pickups taken means empty gathered dictionary");

            var herbIndices = new List<int>();
            var sackIndices = new List<int>();
            for (int i = 0; i < run.Pickups.Count; i++)
            {
                if (run.Pickups[i].ItemId == "hierbas") herbIndices.Add(i);
                else if (run.Pickups[i].ItemId == "saco_grano") sackIndices.Add(i);
            }
            Assert.GreaterOrEqual(herbIndices.Count, 2, "6 herbs should split across at least 2 spots");
            Assert.GreaterOrEqual(sackIndices.Count, 2, "2 sacks should occupy 2 spots");

            Assert.IsTrue(run.Take(herbIndices[0]));
            var afterFirst = run.GatheredUnits();
            Assert.AreEqual(1, afterFirst.Count);
            Assert.AreEqual(run.Pickups[herbIndices[0]].Units, afterFirst["hierbas"]);

            Assert.IsTrue(run.Take(herbIndices[1]));
            Assert.IsTrue(run.Take(sackIndices[0]));
            var afterThree = run.GatheredUnits();
            Assert.AreEqual(2, afterThree.Count);
            Assert.AreEqual(
                run.Pickups[herbIndices[0]].Units + run.Pickups[herbIndices[1]].Units,
                afterThree["hierbas"],
                "multiple taken pickups of the same item must be summed");
            Assert.AreEqual(run.Pickups[sackIndices[0]].Units, afterThree["saco_grano"], "untaken sack must not be counted");
        }

        [Test]
        public void ElapsedOutingSecondsTakesLongerOfPlayedTimeAndErrandHours()
        {
            var errand = new Errand { Hours = 3 };
            double threeHoursSeconds = 3 * Guild.HourSeconds;

            Assert.AreEqual(threeHoursSeconds, ErrandBoardTuning.ElapsedOutingSeconds(errand, 15.0), 1e-6);
            Assert.AreEqual(threeHoursSeconds, ErrandBoardTuning.ElapsedOutingSeconds(errand, -5.0), 1e-6);
            Assert.AreEqual(threeHoursSeconds, ErrandBoardTuning.ElapsedOutingSeconds(errand, double.NaN), 1e-6);
            Assert.AreEqual(threeHoursSeconds + 42.5, ErrandBoardTuning.ElapsedOutingSeconds(errand, threeHoursSeconds + 42.5), 1e-6);

            Assert.AreEqual(25.0, ErrandBoardTuning.ElapsedOutingSeconds(null, 25.0), 1e-6);
            Assert.AreEqual(0.0, ErrandBoardTuning.ElapsedOutingSeconds(null, -10.0), 1e-6);
            Assert.AreEqual(0.0, ErrandBoardTuning.ElapsedOutingSeconds(new Errand { Hours = 0 }, double.NaN), 1e-6);
        }

        [Test]
        public void SettleErrandAppliesHardcoreRuleLeavingDeadOutOfPayAndSurplus()
        {
            var story = RealStory();

            // Hardcore with 1 dead companion and 1 living companion: dead is left out of pay/XP/surplus (Game buries them).
            var g = new Guild { Copper = 500, Hardcore = true, Story = story };
            var deadComp = new Adventurer("Bram", Rank.F) { Class = AdventurerClass.Warrior };
            var liveComp = new Adventurer("Lira", Rank.F) { Class = AdventurerClass.Marksman };
            g.Adventurers.AddRange(new[] { deadComp, liveComp });
            var mission = new Mission("Recoger hierbas", Rank.F, false, 120);
            var surplus = new Dictionary<string, int> { ["hierbas"] = 4 };

            var outcome = g.SettleErrand(
                new[] { deadComp, liveComp },
                mission,
                new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0, Pay = 120 },
                new[] { deadComp },
                surplus,
                new Random(11));

            CollectionAssert.Contains(outcome.Dead, deadComp);
            CollectionAssert.DoesNotContain(outcome.Dead, liveComp);
            Assert.AreEqual(0, deadComp.Copper, "dead companion must not receive pay");
            Assert.AreEqual(0, deadComp.Experience, "dead companion must not receive experience");
            Assert.IsEmpty(deadComp.Pack, "dead companion must not receive surplus");

            int sale = 4 * g.BuyPrice(story.FindResource(ErrandBoardTuning.HerbsResourceId));
            Assert.AreEqual(120 + sale, liveComp.Copper, "sole living companion gets the full pay and sells the surplus");
            Assert.Greater(liveComp.Experience, 0);
            Assert.AreEqual(4, g.Stock.TryGetValue(ErrandBoardTuning.HerbsResourceId, out int herbs) ? herbs : 0, "the guild buys the surplus");

            // Hardcore when every companion died (Boss mode): no pay, no profit, no exception.
            var gAllDead = new Guild { Copper = 500, Hardcore = true, Story = story };
            var sole = new Adventurer("Orin", Rank.F) { Class = AdventurerClass.Warrior };
            gAllDead.Adventurers.Add(sole);
            var allDeadOutcome = gAllDead.SettleErrand(
                new[] { sole },
                new Mission("Patrulla", Rank.F, false, 100),
                new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0, Pay = 100 },
                new[] { sole },
                surplus,
                new Random(12));
            CollectionAssert.Contains(allDeadOutcome.Dead, sole);
            Assert.AreEqual(0, sole.Copper);
            Assert.Greater(allDeadOutcome.Profit, 0, "nobody left to pay: the guild keeps it all, as in dungeons");
            Assert.AreEqual(500 + allDeadOutcome.Profit, gAllDead.Copper);

            // Hardcore in Adventurer mode: PlayerAdventurer is never killed by ClaimOutingDead.
            var gAdv = new Guild { Copper = 500, Hardcore = true, Story = story };
            var player = new Adventurer("Solitaria", Rank.F) { ViewerId = Guild.PlayerViewerId, Class = AdventurerClass.Warrior };
            gAdv.Adventurers.Add(player);
            var playerOutcome = gAdv.SettleErrand(
                new[] { player },
                new Mission("Encargo solo", Rank.F, false, 100),
                new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0, Pay = 100 },
                new[] { player },
                surplus,
                new Random(13));
            Assert.IsEmpty(playerOutcome.Dead, "player adventurer cannot die under ClaimOutingDead");
            Assert.AreEqual(100, player.Copper);
        }

        // The Boss finishes the errand on his feet; his only companion came back unconscious.
        [Test]
        public void WhatWasFoundAndWhatTheGuildOrderedComeHomeWhenOnlyTheBossIsStanding([Values] bool companionDown)
        {
            var g = new Guild { Copper = 5000, Story = RealStory() };
            var a = new Adventurer("Bram", Rank.F) { Class = AdventurerClass.Warrior };
            g.Adventurers.Add(a);
            var errand = new Errand
            {
                Rank = Rank.F,
                Reward = 100,
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = Guild.WoodId, Count = 10 } },
            };
            var m = new Mission("Acopio", Rank.F, false, 100) { Errand = errand, Custom = true, DeliverToGuild = true };
            var done = new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0, Pay = 100 };
            int before = g.BossCopper + a.Copper;
            var o = g.SettleErrand(new[] { a }, m, done, companionDown ? new[] { a } : new Adventurer[0], null, null, new Random(1), 60, bossInPerson: true);
            Assert.AreEqual(before + 100 + 60, g.BossCopper + a.Copper + o.Tavern, "the pay and the coins found");
            Assert.AreEqual(10, g.Stock[Guild.WoodId]);
        }

        [Test]
        public void SettleErrandForTheBossAlonePaysTheGuildAndStoresTheSurplus()
        {
            var g = new Guild { Copper = 500, Story = RealStory() };
            var outcome = g.SettleErrand(
                new Adventurer[0],
                new Mission("Encargo del Jefe", Rank.F, false, 100),
                new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0, Pay = 100 },
                new Adventurer[0],
                new Dictionary<string, int> { ["hierbas"] = 4 },
                new Random(14));
            Assert.Greater(outcome.Profit, 0);
            Assert.AreEqual(500 + outcome.Profit, g.Copper);
            Assert.AreEqual(4, g.Stock.TryGetValue(ErrandBoardTuning.HerbsResourceId, out int herbs) ? herbs : 0);
        }

        [Test]
        public void OutingIsTestDefaultsFalseAndOutingReturnStoresErrandFields()
        {
            var mission = new Mission("Encargo F", Rank.F, false, 100);
            var outing = new Outing(mission, Array.Empty<Adventurer>(), seed: 7);
            Assert.IsFalse(outing.IsTest);

            var dungeonReturn = new OutingReturn(outing, true, false, Array.Empty<Adventurer>(), 30.0);
            Assert.IsNull(dungeonReturn.ErrandOutcome);
            Assert.IsEmpty(dungeonReturn.ErrandGathered);
            Assert.IsEmpty(dungeonReturn.ErrandDone);
            Assert.IsFalse(dungeonReturn.GroupFell);

            var errandOutcome = new ErrandOutcome { Result = ErrandResult.Partial, Progress = 0.5, Pay = 50 };
            var gathered = new Dictionary<string, int> { ["hierbas"] = 3 };
            var done = new[] { 1, 0 };
            var errandReturn = new OutingReturn(
                outing, true, false, Array.Empty<Adventurer>(), 45.0,
                errandOutcome: errandOutcome, errandGathered: gathered, errandDone: done, groupFell: true);
            Assert.AreSame(errandOutcome, errandReturn.ErrandOutcome);
            Assert.AreEqual(3, errandReturn.ErrandGathered["hierbas"]);
            CollectionAssert.AreEqual(done, errandReturn.ErrandDone);
            Assert.IsTrue(errandReturn.GroupFell);
        }
    }
}
