using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class GatherTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        [Test]
        public void GatheringLevelRaisesTheOreChanceAndAllowsOneExtraUnitButBaseTimeIsSlow()
        {
            Assert.GreaterOrEqual(GatherTuning.MineSeconds, 10f, "the base time is 10 to 15 s (author, 2026-11-24)");
            Assert.LessOrEqual(GatherTuning.MineSeconds, 15f);
            var vein = new CaveVein { Ore = CaveOre.Copper, ResourceId = Crafting.CopperOreId, Units = 6 };
            int oreLow = 0, oreHigh = 0, maxLow = 0, maxHigh = 0;
            var low = new Random(7);
            var high = new Random(7);
            for (int i = 0; i < 10000; i++)
            {
                var a = GatheringRules.RollDrop(vein, low, 1);
                var b = GatheringRules.RollDrop(vein, high, 100);
                if (a.OreUnits > 0) oreLow++;
                if (b.OreUnits > 0) oreHigh++;
                maxLow = Math.Max(maxLow, a.OreUnits);
                maxHigh = Math.Max(maxHigh, b.OreUnits);
            }
            Assert.Greater(oreHigh, oreLow, "a higher gathering level drops ore more often");
            Assert.AreEqual(GatherTuning.OreMax, maxLow, "level 1 never gets the extra unit");
            Assert.AreEqual(GatherTuning.OreMax + 1, maxHigh, "level 100 sometimes gets one extra unit");
        }

        [Test]
        public void MineSecondsScalesLinearlyAtLevels1_50_100AndClamps()
        {
            Assert.AreEqual(GatherTuning.MineSeconds, GatheringRules.MineSeconds(1), 1e-5f);
            float expected50 = GatherTuning.MineSeconds
                + (GatherTuning.MineSecondsAtMax - GatherTuning.MineSeconds) * ((50f - GatherTuning.MinLevel) / (GatherTuning.MaxLevel - GatherTuning.MinLevel));
            Assert.AreEqual(expected50, GatheringRules.MineSeconds(50), 1e-5f);
            Assert.Greater(GatheringRules.MineSeconds(50), GatherTuning.MineSecondsAtMax);
            Assert.Less(GatheringRules.MineSeconds(50), GatherTuning.MineSeconds);
            Assert.AreEqual(GatherTuning.MineSecondsAtMax, GatheringRules.MineSeconds(100), 1e-5f);

            // Out-of-range levels clamp cleanly to [MinLevel, MaxLevel].
            Assert.AreEqual(GatherTuning.MineSeconds, GatheringRules.MineSeconds(0), 1e-5f);
            Assert.AreEqual(GatherTuning.MineSeconds, GatheringRules.MineSeconds(-20), 1e-5f);
            Assert.AreEqual(GatherTuning.MineSecondsAtMax, GatheringRules.MineSeconds(150), 1e-5f);
        }

        [Test]
        public void RollDropDistributionMatchesRatesYieldRangesAndIsNeverEmpty()
        {
            const int Draws = 10000;
            var copperVein = new CaveVein
            {
                Ore = CaveOre.Copper,
                ResourceId = Crafting.CopperOreId,
                Units = 6,
            };
            var rng = new Random(20261124);
            int oreHits = 0;
            int stoneHits = 0;

            for (int i = 0; i < Draws; i++)
            {
                var drop = GatheringRules.RollDrop(copperVein, rng);
                Assert.IsFalse(drop.IsEmpty, $"draw {i} must never be empty");
                Assert.Greater(drop.TotalUnits, 0);

                if (drop.OreUnits > 0)
                {
                    oreHits++;
                    Assert.AreEqual(Crafting.CopperOreId, drop.OreResourceId);
                    Assert.GreaterOrEqual(drop.OreUnits, GatherTuning.OreMin);
                    Assert.LessOrEqual(drop.OreUnits, GatherTuning.OreMax);
                }
                else
                {
                    Assert.IsNull(drop.OreResourceId);
                }

                if (drop.StoneUnits > 0)
                {
                    stoneHits++;
                    Assert.AreEqual(Guild.StoneId, drop.StoneResourceId);
                    Assert.GreaterOrEqual(drop.StoneUnits, GatherTuning.RockMin);
                    Assert.LessOrEqual(drop.StoneUnits, GatherTuning.RockMax);
                }
                else
                {
                    Assert.IsNull(drop.StoneResourceId);
                }
            }

            double oreRate = (double)oreHits / Draws;
            Assert.AreEqual(GatherTuning.OreDropChance, oreRate, 0.025, $"ore rate {oreRate:0.000} should be near {GatherTuning.OreDropChance}");

            double expectedStoneRate = GatherTuning.RockDropChance + (1.0 - GatherTuning.OreDropChance) * (1.0 - GatherTuning.RockDropChance);
            double stoneRate = (double)stoneHits / Draws;
            Assert.AreEqual(expectedStoneRate, stoneRate, 0.025, $"stone rate {stoneRate:0.000} should be near {expectedStoneRate:0.000}");

            // Determinism with identical seeded Random instances.
            var a = new Random(77);
            var b = new Random(77);
            for (int i = 0; i < 200; i++)
                Assert.AreEqual(GatheringRules.RollDrop(copperVein, a), GatheringRules.RollDrop(copperVein, b));

            // Falls back to CaveGenerator.ResourceIdFor when vein.ResourceId is omitted.
            var ironVein = new CaveVein { Ore = CaveOre.Iron };
            var ironRng = new Random(42);
            bool sawIron = false;
            for (int i = 0; i < 50 && !sawIron; i++)
            {
                var d = GatheringRules.RollDrop(ironVein, ironRng);
                if (d.OreUnits > 0)
                {
                    Assert.AreEqual(Crafting.IronOreId, d.OreResourceId);
                    sawIron = true;
                }
            }
            Assert.IsTrue(sawIron, "iron vein yields mineral_hierro");
        }

        [Test]
        public void SpentVeinCellCannotBeMinedTwiceAndAddsToOutingHaul()
        {
            var vein = new CaveVein
            {
                Ore = CaveOre.Iron,
                ResourceId = Crafting.IronOreId,
                Units = 4,
            };
            vein.Cells.Add((3, 4));
            vein.Cells.Add((4, 4));

            var rng = new Random(12345);
            Assert.IsTrue(GatheringRules.TryMineCell(vein, 3, 4, rng, out var first));
            Assert.IsFalse(first.IsEmpty);
            Assert.IsTrue(vein.IsCellMined(3, 4));

            // Mining the exact same cell again fails and produces nothing.
            Assert.IsFalse(GatheringRules.TryMineCell(vein, 3, 4, rng, out var duplicate));
            Assert.IsTrue(duplicate.IsEmpty);

            // A cell not in the vein cannot be mined.
            Assert.IsFalse(GatheringRules.TryMineCell(vein, 9, 9, rng, out var outside));
            Assert.IsTrue(outside.IsEmpty);

            // Sibling cell on the same vein is still mineable.
            Assert.IsTrue(GatheringRules.TryMineCell(vein, 4, 4, rng, out var sibling));
            Assert.IsFalse(sibling.IsEmpty);
            Assert.IsTrue(vein.IsCellMined(4, 4));

            // OutingHaul accumulates mined drops through the same Resources dictionary used by chests.
            var haul = new OutingHaul();
            haul.AddMineDrop(first);
            haul.AddMineDrop(sibling);
            Assert.AreEqual(first.TotalUnits + sibling.TotalUnits, haul.TotalResourceUnits);
            Assert.IsFalse(haul.IsEmpty);
        }

        [Test]
        public void SmeltingUsesOrePerIngotAndLeavesRemainder()
        {
            Assert.AreEqual(5, Crafting.OrePerIngot);

            var fourCopper = Crafting.Smelt(Crafting.CopperOreId, 4);
            Assert.AreEqual(Crafting.CopperIngotId, fourCopper.IngotId);
            Assert.AreEqual(0, fourCopper.Ingots);
            Assert.AreEqual(4, fourCopper.OreLeft);

            var fiveCopper = Crafting.Smelt(Crafting.CopperOreId, 5);
            Assert.AreEqual(Crafting.CopperIngotId, fiveCopper.IngotId);
            Assert.AreEqual(1, fiveCopper.Ingots);
            Assert.AreEqual(0, fiveCopper.OreLeft);

            var elevenCopper = Crafting.Smelt(Crafting.CopperOreId, 11);
            Assert.AreEqual(Crafting.CopperIngotId, elevenCopper.IngotId);
            Assert.AreEqual(2, elevenCopper.Ingots);
            Assert.AreEqual(1, elevenCopper.OreLeft);

            var fourIron = Crafting.Smelt(Crafting.IronOreId, 4);
            Assert.AreEqual(Crafting.IronIngotId, fourIron.IngotId);
            Assert.AreEqual(0, fourIron.Ingots);
            Assert.AreEqual(4, fourIron.OreLeft);

            var fiveIron = Crafting.Smelt(Crafting.IronOreId, 5);
            Assert.AreEqual(Crafting.IronIngotId, fiveIron.IngotId);
            Assert.AreEqual(1, fiveIron.Ingots);
            Assert.AreEqual(0, fiveIron.OreLeft);

            var elevenIron = Crafting.Smelt(Crafting.IronOreId, 11);
            Assert.AreEqual(Crafting.IronIngotId, elevenIron.IngotId);
            Assert.AreEqual(2, elevenIron.Ingots);
            Assert.AreEqual(1, elevenIron.OreLeft);

            // Non-smeltable resources yield no ingots and preserve input count.
            var stone = Crafting.Smelt(Guild.StoneId, 10);
            Assert.IsNull(stone.IngotId);
            Assert.AreEqual(0, stone.Ingots);
            Assert.AreEqual(10, stone.OreLeft);

            var none = Crafting.Smelt(null, 10);
            Assert.IsNull(none.IngotId);
            Assert.AreEqual(0, none.Ingots);
            Assert.AreEqual(10, none.OreLeft);
        }

        [Test]
        public void IngotResourcesExistWithOreRarityConventionAndPickaxeDefaultsTrue()
        {
            var data = RealData();
            var copperOre = data.FindResource(Crafting.CopperOreId);
            var ironOre = data.FindResource(Crafting.IronOreId);
            var copperIngot = data.FindResource(Crafting.CopperIngotId);
            var ironIngot = data.FindResource(Crafting.IronIngotId);
            var oldIngot = data.FindResource("lingote_viejo");

            Assert.IsNotNull(copperOre);
            Assert.IsNotNull(ironOre);
            Assert.IsNotNull(copperIngot, Crafting.CopperIngotId);
            Assert.IsNotNull(ironIngot, Crafting.IronIngotId);
            Assert.IsNotNull(oldIngot, "lingote_viejo");

            Assert.AreEqual("lingote de cobre", copperIngot.Unit);
            Assert.AreEqual("lingote de hierro", ironIngot.Unit);
            Assert.IsTrue(copperIngot.Crafted);
            Assert.IsTrue(ironIngot.Crafted);
            Assert.AreEqual(copperOre.Rarity, copperIngot.Rarity);
            Assert.AreEqual(ironOre.Rarity, ironIngot.Rarity);

            // Existing old ingot stays untouched.
            Assert.AreEqual(Rarity.Rare, oldIngot.Rarity);
            Assert.IsFalse(oldIngot.Crafted);

            var outing = new Outing();
            Assert.IsTrue(outing.HasPickaxe);
        }
    }
}
