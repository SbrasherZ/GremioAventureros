using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class FellingTests
    {
        [Test]
        public void FellSecondsScalesLinearlyFromLevel1To100AndClamps()
        {
            Assert.AreEqual(FellingTuning.FellSeconds, FellingRules.FellSeconds(GatherTuning.MinLevel), 1e-4f);
            Assert.AreEqual(20f, FellingRules.FellSeconds(1), 1e-4f);
            Assert.AreEqual(FellingTuning.FellSecondsAtMax, FellingRules.FellSeconds(GatherTuning.MaxLevel), 1e-4f);
            Assert.AreEqual(8f, FellingRules.FellSeconds(100), 1e-4f);

            // Clamped outside [1, 100].
            Assert.AreEqual(20f, FellingRules.FellSeconds(0), 1e-4f);
            Assert.AreEqual(20f, FellingRules.FellSeconds(-5), 1e-4f);
            Assert.AreEqual(8f, FellingRules.FellSeconds(150), 1e-4f);

            // Linear across levels and strictly decreasing.
            float prev = FellingRules.FellSeconds(1);
            for (int lv = 2; lv <= 100; lv++)
            {
                float cur = FellingRules.FellSeconds(lv);
                float expected = 20f + (8f - 20f) * (lv - 1) / 99f;
                Assert.AreEqual(expected, cur, 1e-4f, $"level {lv}");
                Assert.Less(cur, prev, $"level {lv} must be faster than {lv - 1}");
                prev = cur;
            }
        }

        [Test]
        public void WolfChanceGrowsWithStreakAndResetsAfterSixtySeconds()
        {
            Assert.AreEqual(0.35, FellingRules.WolfChance(0), 1e-9);
            Assert.AreEqual(0.45, FellingRules.WolfChance(1), 1e-9);
            Assert.AreEqual(0.55, FellingRules.WolfChance(2), 1e-9);
            Assert.AreEqual(0.95, FellingRules.WolfChance(6), 1e-9);
            Assert.AreEqual(1.0, FellingRules.WolfChance(7), 1e-9);
            Assert.AreEqual(1.0, FellingRules.WolfChance(20), 1e-9);
            Assert.AreEqual(0.35, FellingRules.WolfChance(-2), 1e-9);

            var streak = new FellingStreak();
            Assert.AreEqual(0, streak.CurrentCount(0.0));
            Assert.AreEqual(0.35, streak.NextWolfChance(0.0), 1e-9);

            // First tree at t=10 -> 0 earlier trees, streak becomes 1.
            int earlier1 = streak.RecordFell(10.0);
            Assert.AreEqual(0, earlier1);
            Assert.AreEqual(1, streak.CurrentCount(10.0));
            Assert.AreEqual(0.45, streak.NextWolfChance(40.0), 1e-9);

            // Second tree 59.9 s later -> still in streak (1 earlier tree).
            int earlier2 = streak.RecordFell(69.9);
            Assert.AreEqual(1, earlier2);
            Assert.AreEqual(2, streak.CurrentCount(69.9));
            Assert.AreEqual(0.55, streak.NextWolfChance(129.8), 1e-9);

            // Exactly 60 s without finishing a tree -> streak resets to 0.
            Assert.AreEqual(0, streak.CurrentCount(129.9));
            Assert.AreEqual(0.35, streak.NextWolfChance(129.9), 1e-9);

            // Next tree after reset starts fresh at 0 earlier trees.
            int earlierAfterReset = streak.RecordFell(130.0);
            Assert.AreEqual(0, earlierAfterReset);
            Assert.AreEqual(1, streak.CurrentCount(130.0));
        }

        [Test]
        public void WolfCapLimitsSpawnsAndFreesSlotsWhenWolvesDie()
        {
            var rng = new Random(20261127);
            bool sawOne = false, sawTwo = false;
            for (int i = 0; i < 64; i++)
            {
                int spawned = FellingRules.RollWolfSpawnCount(0, aliveNoiseWolves: 0, rng, forceTrigger: true);
                Assert.That(spawned, Is.InRange(FellingTuning.MinWolvesPerTrigger, FellingTuning.MaxWolvesPerTrigger));
                if (spawned == 1) sawOne = true;
                if (spawned == 2) sawTwo = true;
            }
            Assert.IsTrue(sawOne && sawTwo, "forced wolf triggers must produce both 1 and 2 wolves");

            // At 3 alive, cap of 4 limits even a 2-wolf trigger to 1.
            for (int i = 0; i < 32; i++)
                Assert.AreEqual(1, FellingRules.RollWolfSpawnCount(0, aliveNoiseWolves: FellingTuning.MaxAliveNoiseWolves - 1, rng, forceTrigger: true));

            // At 4 alive (or above), nothing spawns.
            for (int i = 0; i < 16; i++)
            {
                Assert.AreEqual(0, FellingRules.RollWolfSpawnCount(5, aliveNoiseWolves: FellingTuning.MaxAliveNoiseWolves, rng, forceTrigger: true));
                Assert.AreEqual(0, FellingRules.RollWolfSpawnCount(5, aliveNoiseWolves: FellingTuning.MaxAliveNoiseWolves + 2, rng, forceTrigger: true));
            }

            // Simulating deaths frees capacity back up to the cap.
            int alive = FellingTuning.MaxAliveNoiseWolves;
            alive -= 2; // two noise wolves killed
            int refill = FellingRules.RollWolfSpawnCount(0, alive, new Random(7), forceTrigger: true);
            Assert.That(refill, Is.InRange(1, 2));
            Assert.LessOrEqual(alive + refill, FellingTuning.MaxAliveNoiseWolves);

            // Statistical check: unforced rate at streak 0 (~0.35) is lower than at streak 3 (~0.65).
            const int trials = 2000;
            int triggers0 = 0, triggers3 = 0;
            var r0 = new Random(101);
            var r3 = new Random(101);
            for (int i = 0; i < trials; i++)
            {
                if (FellingRules.RollWolfSpawnCount(0, 0, r0) > 0) triggers0++;
                if (FellingRules.RollWolfSpawnCount(3, 0, r3) > 0) triggers3++;
            }
            Assert.That(triggers0 / (double)trials, Is.InRange(0.30, 0.40));
            Assert.That(triggers3 / (double)trials, Is.InRange(0.60, 0.70));
        }

        [Test]
        public void PickWolfSpawnCellsReturnsWalkableReachableCellsWithinRange()
        {
            var forest = ForestGenerator.Generate(new[] { "path", "trees", "clearing" }, 7);
            ForestProp standing = null;
            for (int i = 0; i < forest.Props.Count; i++)
                if (FellingRules.IsFellable(forest.Props[i])) { standing = forest.Props[i]; break; }
            Assert.IsNotNull(standing, "generated forest must have standing trees");

            var playerCell = forest.Nav.Entrance;
            var cells = FellingRules.PickWolfSpawnCells(forest.Nav, (standing.X, standing.Z), playerCell, 2, new Random(42));
            Assert.AreEqual(2, cells.Count);

            var flow = new CaveFlow(forest.Nav, playerCell.X, playerCell.Z, forest.Nav.Width * forest.Nav.Height);
            var (tx, tz) = forest.Nav.CellToWorld(standing.X, standing.Z);
            for (int i = 0; i < cells.Count; i++)
            {
                var (cx, cz) = cells[i];
                Assert.IsTrue(forest.Nav.Walkable(cx, cz), "wolf spawn cell must be walkable");
                Assert.GreaterOrEqual(flow.DistanceAt(cx, cz), 0, "wolf spawn cell must reach the player");
                var (wx, wz) = forest.Nav.CellToWorld(cx, cz);
                float dist = (float)Math.Sqrt((wx - tx) * (wx - tx) + (wz - tz) * (wz - tz));
                Assert.That(dist, Is.InRange(FellingTuning.WolfSpawnMinMetres, FellingTuning.WolfSpawnMaxMetres));
            }
        }

        [Test]
        public void ErrandRunCountsFelledWoodForGoalsAndSurplus()
        {
            var nav = CaveMap.FromText(
                "#########",
                "#E......#",
                "#.......#",
                "#########"
            );
            var map = new ForestMap
            {
                Seed = 1,
                Nav = nav,
                Ground = new ForestGround[nav.Width * nav.Height],
                Spots = new List<ForestSpot>
                {
                    new ForestSpot { Kind = ForestSpotKind.Wood, X = 3, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Herb, X = 5, Z = 1 },
                },
            };

            // Errand asking for 5 wood: two felled trees (6 wood) complete the goal and leave 1 wood surplus.
            var woodErrand = new Errand
            {
                TemplateId = "acopio_madera",
                Type = ErrandType.Gather,
                Reward = 150,
                Enemies = Array.Empty<ErrandEnemyGroup>(),
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = FellingTuning.WoodItemId, Count = 5 } },
            };
            var woodRun = new ErrandRun(woodErrand, map, 1);

            Assert.IsFalse(woodRun.AddGathered(null, 3));
            Assert.IsFalse(woodRun.AddGathered(FellingTuning.WoodItemId, 0));
            Assert.IsFalse(woodRun.AddGathered(FellingTuning.WoodItemId, -2));

            Assert.IsTrue(woodRun.AddGathered(FellingTuning.WoodItemId, FellingTuning.WoodUnitsPerTree));
            Assert.AreEqual(3, woodRun.Done[0]);
            Assert.AreEqual(3, woodRun.GatheredUnits()[FellingTuning.WoodItemId]);
            Assert.AreEqual(ErrandResult.Partial, woodRun.Evaluate(groupFell: false, expired: false).Result);

            Assert.IsTrue(woodRun.AddGathered(FellingTuning.WoodItemId, FellingTuning.WoodUnitsPerTree));
            Assert.AreEqual(5, woodRun.Done[0], "goal progress clamps at goal count");
            Assert.AreEqual(6, woodRun.GatheredUnits()[FellingTuning.WoodItemId], "gathered units keeps full 6 felled wood");
            var woodOutcome = woodRun.Evaluate(groupFell: false, expired: false);
            Assert.AreEqual(ErrandResult.Completed, woodOutcome.Result);

            var woodSurplus = ErrandBoardTuning.ComputeSurplus(woodErrand, woodRun.GatheredUnits(), woodOutcome.Result, groupFell: false);
            Assert.AreEqual(1, woodSurplus[FellingTuning.WoodItemId], "1 surplus wood after delivering 5");

            // Errand without a wood goal: all felled wood goes straight to surplus unless the group fell.
            var herbErrand = new Errand
            {
                TemplateId = "recoger_hierbas",
                Type = ErrandType.Gather,
                Reward = 150,
                Enemies = Array.Empty<ErrandEnemyGroup>(),
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = "hierbas", Count = 3 } },
            };
            var herbRun = new ErrandRun(herbErrand, map, 2);
            Assert.IsTrue(herbRun.AddGathered(FellingTuning.WoodItemId, FellingTuning.WoodUnitsPerTree));
            Assert.AreEqual(0, herbRun.Done[0], "felled wood does not advance non-wood goals");
            Assert.AreEqual(3, herbRun.GatheredUnits()[FellingTuning.WoodItemId]);

            var herbSurplus = ErrandBoardTuning.ComputeSurplus(herbErrand, herbRun.GatheredUnits(), ErrandResult.Failed, groupFell: false);
            Assert.AreEqual(3, herbSurplus[FellingTuning.WoodItemId]);
            Assert.AreEqual(Guild.WoodId, ErrandBoardTuning.ResourceIdFor(FellingTuning.WoodItemId));

            var fallenSurplus = ErrandBoardTuning.ComputeSurplus(herbErrand, herbRun.GatheredUnits(), ErrandResult.Failed, groupFell: true);
            Assert.IsEmpty(fallenSurplus, "group fall loses gathered wood");
        }
    }
}
