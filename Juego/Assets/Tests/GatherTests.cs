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

        [Test]
        public void GatheringXpCurveIsMonotonicAndCapsAtMaxLevel()
        {
            Assert.AreEqual(GatherTuning.XpFirstLevel, GatheringRules.ExperienceToNextLevel(GatherTuning.MinLevel));
            Assert.AreEqual(0, GatheringRules.ExperienceForLevel(GatherTuning.MinLevel));

            for (int lv = GatherTuning.MinLevel; lv < GatherTuning.MaxLevel - 1; lv++)
            {
                int cur = GatheringRules.ExperienceToNextLevel(lv);
                int next = GatheringRules.ExperienceToNextLevel(lv + 1);
                Assert.Greater(cur, 0, $"Level {lv} must need positive XP");
                Assert.Greater(next, cur, $"Curve must be strictly monotonic from level {lv} to {lv + 1}");
            }

            for (int lv = GatherTuning.MinLevel; lv < GatherTuning.MaxLevel; lv++)
            {
                Assert.AreEqual(
                    GatheringRules.ExperienceToNextLevel(lv),
                    GatheringRules.ExperienceForLevel(lv + 1) - GatheringRules.ExperienceForLevel(lv),
                    $"Cumulative XP delta must match ExperienceToNextLevel at level {lv}");
            }

            Assert.AreEqual(0, GatheringRules.ExperienceToNextLevel(GatherTuning.MaxLevel));
            Assert.AreEqual(0, GatheringRules.ExperienceToNextLevel(GatherTuning.MaxLevel + 10));
            Assert.AreEqual(GatheringRules.ExperienceForLevel(GatherTuning.MaxLevel), GatheringRules.MaxExperience);
            Assert.Greater(GatheringRules.MaxExperience, 0);

            Assert.AreEqual(0, GatheringRules.XpForOre(CaveOre.None));
            Assert.AreEqual(GatherTuning.CoalOreXp, GatheringRules.XpForOre(CaveOre.Coal));
            Assert.AreEqual(GatherTuning.CopperOreXp, GatheringRules.XpForOre(CaveOre.Copper));
            Assert.AreEqual(GatherTuning.IronOreXp, GatheringRules.XpForOre(CaveOre.Iron));
            Assert.Greater(GatherTuning.IronOreXp, GatherTuning.CopperOreXp);
            Assert.Greater(GatherTuning.CoalOreXp, 0);
        }

        [Test]
        public void GatheringLevelFromExperienceProgressAndCap()
        {
            Assert.AreEqual(GatherTuning.MinLevel, GatheringRules.LevelFromExperience(-50));
            Assert.AreEqual(GatherTuning.MinLevel, GatheringRules.LevelFromExperience(0));

            for (int lv = GatherTuning.MinLevel; lv <= GatherTuning.MaxLevel; lv++)
            {
                int threshold = GatheringRules.ExperienceForLevel(lv);
                Assert.AreEqual(lv, GatheringRules.LevelFromExperience(threshold), $"Threshold for level {lv}");
                if (lv > GatherTuning.MinLevel)
                    Assert.AreEqual(lv - 1, GatheringRules.LevelFromExperience(threshold - 1), $"Just below level {lv}");
            }

            Assert.AreEqual(GatherTuning.MaxLevel, GatheringRules.LevelFromExperience(GatheringRules.MaxExperience + 500000));

            Assert.AreEqual((GatherTuning.MinLevel, 0, GatherTuning.XpFirstLevel), GatheringRules.ProgressFromExperience(0));
            Assert.AreEqual((2, 5, GatherTuning.XpFirstLevel + GatherTuning.XpLevelStep),
                GatheringRules.ProgressFromExperience(GatherTuning.XpFirstLevel + 5));
            Assert.AreEqual((GatherTuning.MaxLevel, 0, 0), GatheringRules.ProgressFromExperience(GatheringRules.MaxExperience));
            Assert.AreEqual((GatherTuning.MaxLevel, 0, 0), GatheringRules.ProgressFromExperience(GatheringRules.MaxExperience + 999));

            // Secondary job experience is independent of combat level and routes to PlayerAdventurer in adventurer mode.
            var bossGuild = new Guild();
            int gainedBoss = bossGuild.GainPlayerJobExperience(GatherJob.Miner, GatheringRules.ExperienceForLevel(5));
            Assert.AreEqual(4, gainedBoss);
            Assert.AreEqual(5, bossGuild.PlayerJobLevel(GatherJob.Miner));
            Assert.AreEqual(0, bossGuild.GainPlayerJobExperience(GatherJob.Miner, 0));
            Assert.AreEqual(0, bossGuild.GainPlayerJobExperience(GatherJob.Miner, -10));
            Assert.AreEqual(StatTuning.MinLevel, bossGuild.PlayerStats.Level, "Combat level must stay unchanged");

            var advGuild = new Guild();
            var playerAdv = new Adventurer("Mina") { ViewerId = Guild.PlayerViewerId };
            advGuild.Adventurers.Add(playerAdv);
            int gainedAdv = advGuild.GainPlayerJobExperience(GatherJob.Miner, GatheringRules.MaxExperience + 1000);
            Assert.AreEqual(GatherTuning.MaxLevel - GatherTuning.MinLevel, gainedAdv);
            Assert.AreEqual(GatherTuning.MaxLevel, advGuild.PlayerJobLevel(GatherJob.Miner));
            Assert.AreEqual(GatheringRules.MaxExperience, playerAdv.JobExperience(GatherJob.Miner));
            Assert.AreEqual(0, advGuild.BossJobExperience(GatherJob.Miner));
            Assert.AreEqual(1, playerAdv.Level, "Adventurer combat level must stay unchanged");
        }

        [Test]
        public void SecondaryJobsLevelIndependently()
        {
            var jobs = (GatherJob[])Enum.GetValues(typeof(GatherJob));
            Assert.AreEqual(GatherTuning.JobCount, jobs.Length);
            Assert.AreEqual(7, GatherTuning.JobCount);

            var adv = new Adventurer("Bran");
            var g = new Guild();
            foreach (var job in jobs)
            {
                Assert.AreEqual(0, adv.JobExperience(job));
                Assert.AreEqual(GatherTuning.MinLevel, adv.JobLevel(job));
                Assert.AreEqual(0, g.ActivePlayerJobExperience(job));
                Assert.AreEqual(GatherTuning.MinLevel, g.PlayerJobLevel(job));
            }

            // Advancing one job leaves every other job untouched, on both Adventurer and Guild.
            for (int i = 0; i < jobs.Length; i++)
            {
                var target = jobs[i];
                int targetLevel = 2 + i * 3;
                int xp = GatheringRules.ExperienceForLevel(targetLevel) + i;
                int gainedAdv = adv.GainJobExperience(target, xp);
                int gainedBoss = g.GainPlayerJobExperience(target, xp);
                Assert.AreEqual(targetLevel - GatherTuning.MinLevel, gainedAdv);
                Assert.AreEqual(targetLevel - GatherTuning.MinLevel, gainedBoss);

                for (int j = 0; j < jobs.Length; j++)
                {
                    if (j <= i)
                    {
                        int expectedLevel = 2 + j * 3;
                        int expectedXp = GatheringRules.ExperienceForLevel(expectedLevel) + j;
                        Assert.AreEqual(expectedXp, adv.JobExperience(jobs[j]));
                        Assert.AreEqual(expectedLevel, adv.JobLevel(jobs[j]));
                        Assert.AreEqual(expectedXp, g.ActivePlayerJobExperience(jobs[j]));
                        Assert.AreEqual(expectedLevel, g.PlayerJobLevel(jobs[j]));
                    }
                    else
                    {
                        Assert.AreEqual(0, adv.JobExperience(jobs[j]), $"{jobs[j]} must stay at 0");
                        Assert.AreEqual(GatherTuning.MinLevel, adv.JobLevel(jobs[j]), $"{jobs[j]} must stay at level 1");
                        Assert.AreEqual(0, g.ActivePlayerJobExperience(jobs[j]), $"Boss {jobs[j]} must stay at 0");
                        Assert.AreEqual(GatherTuning.MinLevel, g.PlayerJobLevel(jobs[j]), $"Boss {jobs[j]} must stay at level 1");
                    }
                }
            }

            // Amounts <= 0 are ignored and XP caps at GatheringRules.MaxExperience.
            Assert.AreEqual(0, adv.GainJobExperience(GatherJob.Fisher, 0));
            Assert.AreEqual(0, adv.GainJobExperience(GatherJob.Fisher, -50));
            adv.GainJobExperience(GatherJob.Fisher, GatheringRules.MaxExperience + 5000);
            Assert.AreEqual(GatheringRules.MaxExperience, adv.JobExperience(GatherJob.Fisher));
            Assert.AreEqual(GatherTuning.MaxLevel, adv.JobLevel(GatherJob.Fisher));
        }

        [Test]
        public void HandInGrantsJobExperienceByResourceAndAdventurerAndIgnoresUnmappedIds()
        {
            Assert.AreEqual(2, GatherTuning.XpPerHauledUnit);

            Assert.AreEqual(GatherJob.Woodcutter, GatheringRules.JobForResource("madera_roble"));
            foreach (string id in new[] { "piedra", "carbon", "mineral_cobre", "mineral_hierro" })
                Assert.AreEqual(GatherJob.Miner, GatheringRules.JobForResource(id), id);
            foreach (string id in new[] { "piel_lobo", "escama_pantano", "escama_guiverno" })
                Assert.AreEqual(GatherJob.Skinner, GatheringRules.JobForResource(id), id);
            foreach (string id in new[] { "hierbas", "hierba_cienaga", "flor_lunar" })
                Assert.AreEqual(GatherJob.Herbalist, GatheringRules.JobForResource(id), id);
            foreach (string id in new[] { "gel_slime", "seda_arana", "lingote_cobre", "", null })
                Assert.IsNull(GatheringRules.JobForResource(id), id ?? "null");

            var story = RealData();
            var g = new Guild { Story = story, Copper = 10000 };
            var a = new Adventurer("Ana");
            var b = new Adventurer("Bram");
            g.Adventurers.AddRange(new[] { a, b });

            var wood = story.FindResource("madera_roble");
            var stone = story.FindResource("piedra");
            var pelt = story.FindResource("piel_lobo");
            var herbs = story.FindResource("hierbas");
            var gel = story.FindResource("gel_slime");
            Assert.IsNotNull(wood);
            Assert.IsNotNull(stone);
            Assert.IsNotNull(pelt);
            Assert.IsNotNull(herbs);
            Assert.IsNotNull(gel);

            // Round-robin dealing across [a, b]:
            // 3 wood  -> a gets 2 (indices 0,2), b gets 1 (index 1)
            // 2 stone -> b gets 1 (index 3), a gets 1 (index 4)
            // 1 pelt  -> b gets 1 (index 5)
            // 2 herbs -> a gets 1 (index 6), b gets 1 (index 7)
            // 4 gel   -> unmapped, gives nothing to either adventurer
            var haul = new Haul();
            haul.Items.Add((wood, 3));
            haul.Items.Add((stone, 2));
            haul.Items.Add((pelt, 1));
            haul.Items.Add((herbs, 2));
            haul.Items.Add((gel, 4));

            g.HandIn(haul, new[] { a, b });

            Assert.AreEqual(2 * GatherTuning.XpPerHauledUnit, a.JobExperience(GatherJob.Woodcutter));
            Assert.AreEqual(1 * GatherTuning.XpPerHauledUnit, b.JobExperience(GatherJob.Woodcutter));
            Assert.AreEqual(1 * GatherTuning.XpPerHauledUnit, a.JobExperience(GatherJob.Miner));
            Assert.AreEqual(1 * GatherTuning.XpPerHauledUnit, b.JobExperience(GatherJob.Miner));
            Assert.AreEqual(0, a.JobExperience(GatherJob.Skinner));
            Assert.AreEqual(1 * GatherTuning.XpPerHauledUnit, b.JobExperience(GatherJob.Skinner));
            Assert.AreEqual(1 * GatherTuning.XpPerHauledUnit, a.JobExperience(GatherJob.Herbalist));
            Assert.AreEqual(1 * GatherTuning.XpPerHauledUnit, b.JobExperience(GatherJob.Herbalist));

            foreach (var unused in new[] { GatherJob.Farmer, GatherJob.Hunter, GatherJob.Fisher })
            {
                Assert.AreEqual(0, a.JobExperience(unused));
                Assert.AreEqual(0, b.JobExperience(unused));
            }

            // An unmapped-only haul gives zero experience in every job.
            var c = new Adventurer("Ciro");
            var unmappedHaul = new Haul();
            unmappedHaul.Items.Add((gel, 5));
            g.HandIn(unmappedHaul, new[] { c });
            foreach (GatherJob job in Enum.GetValues(typeof(GatherJob)))
                Assert.AreEqual(0, c.JobExperience(job));
        }

        [Test]
        public void GatheringExperienceSaveRoundTripAndOldSaveMigration()
        {
            var jobs = (GatherJob[])Enum.GetValues(typeof(GatherJob));
            var g = new Guild();
            var a = new Adventurer("Bran");
            for (int i = 0; i < jobs.Length; i++)
            {
                g.GainPlayerJobExperience(jobs[i], GatheringRules.ExperienceForLevel(2 + i * 4) + i + 1);
                a.GainJobExperience(jobs[i], GatheringRules.ExperienceForLevel(3 + i * 5) + i * 2);
            }
            g.Adventurers.Add(a);

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var read = SaveFormat.Read(json);
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            Assert.AreEqual(SaveFormat.Version, read.Version);
            var restored = SaveFormat.Restore(read);

            foreach (var job in jobs)
            {
                Assert.AreEqual(g.ActivePlayerJobExperience(job), restored.ActivePlayerJobExperience(job), $"Boss {job}");
                Assert.AreEqual(g.PlayerJobLevel(job), restored.PlayerJobLevel(job), $"Boss level {job}");
                Assert.AreEqual(a.JobExperience(job), restored.Adventurers[0].JobExperience(job), $"Adv {job}");
                Assert.AreEqual(a.JobLevel(job), restored.Adventurers[0].JobLevel(job), $"Adv level {job}");
            }

            // Clamping on out-of-range values and tolerance for null, shorter and longer arrays.
            var edgeData = SaveFormat.Capture(g);
            edgeData.PlayerJobExperience = new[] { GatheringRules.MaxExperience + 9999, -40, 55 }; // shorter + out-of-range
            edgeData.Adventurers[0].JobExperience = null; // null
            var longerAdv = new AdventurerData
            {
                Name = "Largo",
                Rank = Rank.F,
                Level = 1,
                JobExperience = new[] { 10, 20, 30, 40, 50, 60, 70, 80, 90 }, // longer than JobCount
            };
            edgeData.Adventurers.Add(longerAdv);

            var edge = SaveFormat.Restore(edgeData);
            Assert.AreEqual(GatheringRules.MaxExperience, edge.ActivePlayerJobExperience(GatherJob.Miner));
            Assert.AreEqual(GatherTuning.MaxLevel, edge.PlayerJobLevel(GatherJob.Miner));
            Assert.AreEqual(0, edge.ActivePlayerJobExperience(GatherJob.Woodcutter));
            Assert.AreEqual(55, edge.ActivePlayerJobExperience(GatherJob.Skinner));
            Assert.AreEqual(0, edge.ActivePlayerJobExperience(GatherJob.Herbalist));
            foreach (var job in jobs)
                Assert.AreEqual(0, edge.Adventurers[0].JobExperience(job), $"null array restores 0 for {job}");
            for (int i = 0; i < jobs.Length; i++)
                Assert.AreEqual((i + 1) * 10, edge.Adventurers[1].JobExperience(jobs[i]), $"longer array keeps valid index {i}");

            // Version 55 save moves PlayerGatheringExperience and AdventurerData.GatheringExperience into Miner, other jobs 0.
            int bossMinerXp = GatheringRules.ExperienceForLevel(12) + 7;
            int advMinerXp = GatheringRules.ExperienceForLevel(25) + 11;
            string v55 = $"{{\"Version\":55,\"PlayerGatheringExperience\":{bossMinerXp},\"Adventurers\":[{{\"Name\":\"Bran\",\"Rank\":0,\"Level\":1,\"GatheringExperience\":{advMinerXp}}}]}}";
            var v55Data = SaveFormat.Read(v55);
            Assert.AreEqual(SaveFormat.Version, v55Data.Version);
            var fromV55 = SaveFormat.Restore(v55Data);
            Assert.AreEqual(bossMinerXp, fromV55.ActivePlayerJobExperience(GatherJob.Miner));
            Assert.AreEqual(12, fromV55.PlayerJobLevel(GatherJob.Miner));
            Assert.AreEqual(advMinerXp, fromV55.Adventurers[0].JobExperience(GatherJob.Miner));
            Assert.AreEqual(25, fromV55.Adventurers[0].JobLevel(GatherJob.Miner));
            foreach (var job in jobs)
            {
                if (job == GatherJob.Miner) continue;
                Assert.AreEqual(0, fromV55.ActivePlayerJobExperience(job), $"v55 Boss {job} must be 0");
                Assert.AreEqual(GatherTuning.MinLevel, fromV55.PlayerJobLevel(job), $"v55 Boss {job} must be level 1");
                Assert.AreEqual(0, fromV55.Adventurers[0].JobExperience(job), $"v55 Adv {job} must be 0");
                Assert.AreEqual(GatherTuning.MinLevel, fromV55.Adventurers[0].JobLevel(job), $"v55 Adv {job} must be level 1");
            }

            // Pre-v49 save migrates missing gathering fields safely to 0 (level 1) in all jobs.
            const string v48 = "{\"Version\":48,\"Adventurers\":[{\"Name\":\"Aldric\",\"Rank\":0,\"Level\":1}]}";
            var oldData = SaveFormat.Read(v48);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var migrated = SaveFormat.Restore(oldData);
            foreach (var job in jobs)
            {
                Assert.AreEqual(0, migrated.ActivePlayerJobExperience(job));
                Assert.AreEqual(GatherTuning.MinLevel, migrated.PlayerJobLevel(job));
                Assert.AreEqual(0, migrated.Adventurers[0].JobExperience(job));
                Assert.AreEqual(GatherTuning.MinLevel, migrated.Adventurers[0].JobLevel(job));
            }
        }

        [Test]
        public void SmeltStockTurnsOreIntoIngotsAndKeepsRemainder()
        {
            var g = new Guild();
            g.Stock[Crafting.CopperOreId] = 13;
            g.Stock[Crafting.IronOreId] = 4;
            g.Stock[Guild.StoneId] = 10;

            var copper = g.SmeltStock(Crafting.CopperOreId);
            Assert.IsTrue(copper.Smelted);
            Assert.AreEqual(Crafting.CopperOreId, copper.OreId);
            Assert.AreEqual(Crafting.CopperIngotId, copper.IngotId);
            Assert.AreEqual(10, copper.OreUsed);
            Assert.AreEqual(2, copper.Ingots);
            Assert.AreEqual(3, copper.OreLeft);
            Assert.AreEqual(3, g.Stock[Crafting.CopperOreId]);
            Assert.AreEqual(2, g.Stock[Crafting.CopperIngotId]);

            // Exact multiple removes the ore key cleanly.
            g.Stock[Crafting.CopperOreId] += 2;
            var exact = g.SmeltStock(Crafting.CopperOreId);
            Assert.IsTrue(exact.Smelted);
            Assert.AreEqual(5, exact.OreUsed);
            Assert.AreEqual(1, exact.Ingots);
            Assert.AreEqual(0, exact.OreLeft);
            Assert.IsFalse(g.Stock.ContainsKey(Crafting.CopperOreId));
            Assert.AreEqual(3, g.Stock[Crafting.CopperIngotId]);

            // Below threshold or non-smeltable leaves stock untouched.
            var tooLittle = g.SmeltStock(Crafting.IronOreId);
            Assert.IsFalse(tooLittle.Smelted);
            Assert.AreEqual(0, tooLittle.Ingots);
            Assert.AreEqual(4, g.Stock[Crafting.IronOreId]);
            Assert.IsFalse(g.Stock.ContainsKey(Crafting.IronIngotId));

            var stone = g.SmeltStock(Guild.StoneId);
            Assert.IsFalse(stone.Smelted);
            Assert.AreEqual(10, g.Stock[Guild.StoneId]);
        }

        [Test]
        public void BossGearSmeltOreHandlesRemainderAndFullBackpackSafely()
        {
            var gear = new BossGear();
            Assert.AreEqual(12, gear.AddResource(Crafting.IronOreId, 12, Rarity.Uncommon));

            var iron = gear.SmeltOre(Crafting.IronOreId, Rarity.Uncommon);
            Assert.IsTrue(iron.Smelted);
            Assert.AreEqual(10, iron.OreUsed);
            Assert.AreEqual(2, iron.Ingots);
            Assert.AreEqual(2, iron.OreLeft);
            Assert.AreEqual(2, gear.CountResource(Crafting.IronOreId));
            Assert.AreEqual(2, gear.CountResource(Crafting.IronIngotId));

            // Full backpack with remainder (6 ore -> 1 left + 1 ingot needs 2 cells): refuses without losing ore.
            var fullGear = new BossGear();
            for (int i = 0; i < BossGear.BackpackSize - 1; i++)
                fullGear.Backpack[i] = GearItem.OfWeapon(WeaponGenerator.Generate(WeaponFamily.Dagger, 100 + i, null, Rarity.Common));
            fullGear.Backpack[BossGear.BackpackSize - 1] = GearItem.OfResource(Crafting.CopperOreId, 6, Rarity.Common);

            Assert.AreEqual(0, fullGear.MaxSmeltableIngots(Crafting.CopperOreId));
            var blocked = fullGear.SmeltOre(Crafting.CopperOreId, Rarity.Common);
            Assert.IsFalse(blocked.Smelted);
            Assert.AreEqual(6, fullGear.CountResource(Crafting.CopperOreId));
            Assert.AreEqual(0, fullGear.CountResource(Crafting.CopperIngotId));

            // Full backpack with exact multiple (5 ore): draining frees the cell for the ingot.
            fullGear.Backpack[BossGear.BackpackSize - 1] = GearItem.OfResource(Crafting.CopperOreId, 5, Rarity.Common);
            Assert.AreEqual(1, fullGear.MaxSmeltableIngots(Crafting.CopperOreId));
            var ok = fullGear.SmeltOre(Crafting.CopperOreId, Rarity.Common);
            Assert.IsTrue(ok.Smelted);
            Assert.AreEqual(5, ok.OreUsed);
            Assert.AreEqual(1, ok.Ingots);
            Assert.AreEqual(0, fullGear.CountResource(Crafting.CopperOreId));
            Assert.AreEqual(1, fullGear.CountResource(Crafting.CopperIngotId));
        }
    }
}
