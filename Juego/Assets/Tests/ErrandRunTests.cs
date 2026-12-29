using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    public class ErrandRunTests
    {
        static ErrandLibrary RealLibrary()
        {
            string dir = Path.Combine(Application.dataPath, "Resources", "Encargos");
            var files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.IsNotEmpty(files, "Expected JSON files under Resources/Encargos");
            return ErrandLibrary.Parse(files.Select(File.ReadAllText));
        }

        [Test, Timeout(900000)] // every meadow template x 40 bigger maps: past Unity's 180 s default in the editor
        public void MeadowTemplatesPlaceEveryBringGoalAndItsBuilding()
        {
            var lib = RealLibrary();
            int checkedRuns = 0;
            foreach (var template in lib.Templates)
                for (int seed = 0; seed < 40; seed++)
                {
                    var errand = lib.Generate(template.Id, template.Ranks[0], seed);
                    if (errand.Biome != "meadow") continue;
                    var provides = lib.FindMap(errand.MapId).Provides;
                    var map = MeadowGenerator.Generate(provides, errand.Zone.Seed, out bool valid, out _);
                    string ctx = $"{template.Id} {errand.MapId} seed={seed}";
                    Assert.IsTrue(valid, ctx);
                    if (provides.Contains("mill")) Assert.AreEqual(FarmSiteKind.Mill, map.FarmSite, ctx);
                    if (provides.Contains("wagon")) Assert.AreEqual(ClearingSiteKind.WreckedWagon, map.ClearingSite, ctx);
                    var run = new ErrandRun(errand, map, seed);
                    for (int i = 0; i < run.Pickups.Count; i++) run.Take(i);
                    for (int g = 0; g < errand.Goals.Count; g++)
                        if (errand.Goals[g].Kind == ErrandGoalKind.Bring)
                            Assert.AreEqual(errand.Goals[g].Count, run.Done[g], ctx);
                    checkedRuns++;
                }
            Assert.Greater(checkedRuns, 0);
        }

        [Test, Timeout(900000)] // maps are up to 3x bigger now, so each seed takes longer
        public void ForestTemplatesCompleteAllGoalsAcross100Seeds()
        {
            var lib = RealLibrary();
            var forestTemplates = lib.Templates
                .Where(t => lib.CompatibleMaps(t.Id).Any(m => string.Equals(m.Biome, "forest", StringComparison.OrdinalIgnoreCase)))
                .ToList();
            Assert.IsNotEmpty(forestTemplates, "Expected forest errand templates in real library");

            int checkedRuns = 0;
            foreach (var template in forestTemplates)
            {
                var rank = template.Ranks[0];
                for (int seed = 0; seed < 100; seed++)
                {
                    var errand = lib.Generate(template.Id, rank, seed);
                    if (!string.Equals(errand.Biome, "forest", StringComparison.OrdinalIgnoreCase)) continue;

                    var mapDef = lib.FindMap(errand.MapId);
                    Assert.IsNotNull(mapDef);
                    var forest = ForestGenerator.Generate(mapDef.Provides, errand.Zone.Seed);
                    var run = new ErrandRun(errand, forest, seed);
                    int initialPickups = run.Pickups.Count;
                    checkedRuns++;

                    string ctx = $"{template.Id} seed={seed}";
                    var cells = new HashSet<(int X, int Z)>();
                    for (int i = 0; i < run.Pickups.Count; i++)
                    {
                        var p = run.Pickups[i];
                        Assert.IsTrue(forest.Nav.Walkable(p.Position.X, p.Position.Z),
                            $"{ctx}: Pickup {i} at {p.Position} is not walkable");
                        Assert.IsTrue(cells.Add(p.Position),
                            $"{ctx}: Duplicate pickup cell {p.Position}");
                        Assert.Greater(p.Units, 0, $"{ctx}: Pickup {i} must hold positive units");
                        Assert.IsFalse(p.Taken, $"{ctx}: Pickup {i} starts taken");
                    }

                    Assert.IsFalse(run.Take(-1), $"{ctx}: Negative pickup index must return false");
                    Assert.IsFalse(run.Take(run.Pickups.Count), $"{ctx}: Out-of-range pickup index must return false");

                    for (int i = 0; i < run.Pickups.Count; i++)
                    {
                        Assert.IsTrue(run.Take(i), $"{ctx}: Taking pickup {i} failed");
                        Assert.IsTrue(run.Pickups[i].Taken, $"{ctx}: Pickup {i} should be marked taken");
                        Assert.IsFalse(run.Take(i), $"{ctx}: Re-taking pickup {i} must return false");
                    }

                    var doneAfterBring = run.Done;
                    Assert.AreEqual(errand.Goals.Count, doneAfterBring.Length, ctx);
                    for (int g = 0; g < errand.Goals.Count; g++)
                    {
                        if (errand.Goals[g].Kind == ErrandGoalKind.Bring)
                            Assert.AreEqual(errand.Goals[g].Count, doneAfterBring[g],
                                $"{ctx}: Bring goal '{errand.Goals[g].ItemId}' incomplete");
                    }

                    var specs = ErrandEncounters.Specs(errand, seed);
                    int enemyTotal = errand.Enemies.Sum(e => e.Count);
                    Assert.AreEqual(enemyTotal, specs.Count, $"{ctx}: Specs count mismatch");

                    foreach (var (_, spot) in specs)
                        run.EnemyDown(spot);

                    // New goal kinds are completed through their sites (all pickups, including repair material, are taken above).
                    var sites = run.Sites.Select((s, i) => (Site: s, Index: i)).OrderBy(x => x.Site.Order).ToList();
                    bool handledDefend = false, handledEscort = false, hasInvestigate = false;
                    // Rank E verbs (brief 121): the beast and the cargo complete once, not per site.
                    if (run.Sites.Any(s => s.Kind == ErrandGoalKind.Beast)) Assert.IsTrue(run.BeastKilled(), $"{ctx}: BeastKilled failed");
                    if (run.Sites.Any(s => s.Kind == ErrandGoalKind.Cargo)) Assert.IsTrue(run.LiftCargo() && run.DeliverCargo(), $"{ctx}: cargo delivery failed");
                    foreach (var (site, i) in sites)
                    {
                        if (site.Kind == ErrandGoalKind.Defend)
                        {
                            if (!handledDefend)
                            {
                                handledDefend = true;
                                while (run.WavesLeft > 0)
                                    Assert.IsTrue(run.WaveCleared(), $"{ctx}: WaveCleared failed");
                            }
                            continue;
                        }
                        if (site.Kind == ErrandGoalKind.Escort)
                        {
                            if (!handledEscort)
                            {
                                handledEscort = true;
                                Assert.IsTrue(run.Arrived(), $"{ctx}: Escort Arrived failed");
                                Assert.IsFalse(run.Arrived(), $"{ctx}: Duplicate Escort Arrived must return false");
                            }
                            continue;
                        }
                        if (site.Kind == ErrandGoalKind.Investigate)
                        {
                            hasInvestigate = true;
                            Assert.IsNotNull(run.Examine(i), $"{ctx}: Investigate Examine site {i} returned null");
                            continue;
                        }
                        if (site.Kind is ErrandGoalKind.Beast or ErrandGoalKind.Cargo) continue;

                        bool ok = site.Kind == ErrandGoalKind.Nest ? run.BurnNest(i)
                            : site.Kind == ErrandGoalKind.Raid ? (site.Order == ErrandRunTuning.RaidHornOrder ? run.SabotageHorn() : run.BurnSupply(i))
                            : site.Kind == ErrandGoalKind.Herd ? run.PenSheep(i)
                            : site.Kind == ErrandGoalKind.Free ? run.Free(i)
                            : site.Kind == ErrandGoalKind.Repair ? run.Repair(i)
                            : site.Kind == ErrandGoalKind.Track && run.Find(i);
                        Assert.IsTrue(ok, $"{ctx}: {site.Kind} site {i} could not be completed");
                    }
                    if (hasInvestigate)
                    {
                        Assert.IsTrue(run.AllCluesExamined(), $"{ctx}: expected all clues examined");
                        Assert.IsTrue(run.Accuse(run.Culprit), $"{ctx}: Accuse(Culprit) failed");
                    }

                    for (int g = 0; g < errand.Goals.Count; g++)
                    {
                        var goal = errand.Goals[g];
                        if (goal.Kind == ErrandGoalKind.Game)
                        {
                            int added = run.AddPickup(goal.ItemId, goal.Count, forest.Nav.Entrance);
                            Assert.IsTrue(run.Take(added), $"{ctx}: Game pickup take failed");
                        }
                    }

                    var doneAll = run.Done;
                    for (int g = 0; g < errand.Goals.Count; g++)
                        Assert.AreEqual(errand.Goals[g].Count, doneAll[g], $"{ctx}: Goal {g} incomplete");

                    var outcome = run.Evaluate(groupFell: false, expired: false);
                    Assert.AreEqual(ErrandResult.Completed, outcome.Result, ctx);
                    Assert.AreEqual(1.0, outcome.Progress, 1e-9, ctx);
                    Assert.AreEqual(errand.Reward, outcome.Pay, ctx);
                    Assert.AreEqual(ErrandResult.Failed, run.Evaluate(groupFell: true, expired: false).Result, ctx);
                    Assert.AreEqual(ErrandResult.Failed, run.Evaluate(groupFell: false, expired: true).Result, ctx);

                    if (seed == 0)
                    {
                        var repeat = new ErrandRun(errand, forest, seed);
                        Assert.AreEqual(initialPickups, repeat.Pickups.Count, ctx);
                        for (int i = 0; i < initialPickups; i++)
                        {
                            Assert.AreEqual(run.Pickups[i].Position, repeat.Pickups[i].Position, ctx);
                            Assert.AreEqual(run.Pickups[i].ItemId, repeat.Pickups[i].ItemId, ctx);
                            Assert.AreEqual(run.Pickups[i].Units, repeat.Pickups[i].Units, ctx);
                        }
                    }
                }
            }

            Assert.Greater(checkedRuns, 0, "Expected at least one forest errand run to be tested");
        }

        [Test]
        public void Verbos2MeadowRunsCompleteAcrossSeeds()
        {
            var lib = RealLibrary();
            string[] ids = { "defensa_molino", "defensa_aprisco", "escolta_granjas", "escolta_herbolaria", "investigar_ovejas", "investigar_pozo" };
            int checkedMeadowRuns = 0;

            foreach (string id in ids)
            {
                Assert.IsNotNull(lib.FindTemplate(id), $"Missing verbos2 template '{id}'");
                for (int seed = 0; seed < 40; seed++)
                {
                    var errand = lib.Generate(id, Rank.F, seed);
                    if (!string.Equals(errand.Biome, "meadow", StringComparison.OrdinalIgnoreCase)) continue;
                    var map = MeadowGenerator.Generate(lib.FindMap(errand.MapId).Provides, errand.Zone.Seed, out bool valid, out _);
                    Assert.IsTrue(valid, $"{id} meadow seed={seed}");

                    var run = new ErrandRun(errand, map, seed);
                    checkedMeadowRuns++;
                    for (int i = 0; i < run.Sites.Count; i++)
                    {
                        if (run.Sites[i].Kind == ErrandGoalKind.Investigate)
                            Assert.IsNotNull(run.Examine(i));
                    }
                    if (run.Sites.Any(s => s.Kind == ErrandGoalKind.Defend))
                        while (run.WavesLeft > 0) Assert.IsTrue(run.WaveCleared());
                    if (run.Sites.Any(s => s.Kind == ErrandGoalKind.Escort))
                        Assert.IsTrue(run.Arrived());
                    if (run.Sites.Any(s => s.Kind == ErrandGoalKind.Investigate))
                        Assert.IsTrue(run.Accuse(run.Culprit));

                    Assert.AreEqual(ErrandResult.Completed, run.Evaluate(false, false).Result, $"{id} meadow seed={seed}");
                }
            }

            Assert.Greater(checkedMeadowRuns, 0, "Expected meadow-compatible runs in verbos2");
        }

        [Test]
        public void ScaleToPartyMatchesExamplesAndPreservesBringAndPay()
        {
            Errand MakeErrand(int campCount, int patrolCount) => new Errand
            {
                TemplateId = "scale_test",
                Reward = 260,
                Enemies = new List<ErrandEnemyGroup>
                {
                    new ErrandEnemyGroup { Species = ErrandSpecies.Goblin, Spot = ErrandSpot.Patrol, Count = patrolCount },
                    new ErrandEnemyGroup { Species = ErrandSpecies.Goblin, Spot = ErrandSpot.Camp, Count = campCount },
                },
                Goals = new List<ErrandGoal>
                {
                    new ErrandGoal { Kind = ErrandGoalKind.Clear, Spot = ErrandSpot.Camp, Count = campCount },
                    new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = "saco_grano", Count = 3 },
                },
            };

            var solo = MakeErrand(campCount: 5, patrolCount: 1);
            ErrandRunRules.ScaleToParty(solo, partySize: 1);
            Assert.AreEqual(1, solo.Enemies[0].Count, "Group of 1 must stay 1 for solo");
            Assert.AreEqual(4, solo.Enemies[1].Count, "Camp 5 solo should scale to 4");
            Assert.AreEqual(4, solo.Goals[0].Count, "Clear goal should follow scaled camp count");
            Assert.AreEqual(3, solo.Goals[1].Count, "Bring goal must not change");
            Assert.AreEqual(260, solo.Reward, "Pay must not change");

            var pair = MakeErrand(campCount: 5, patrolCount: 1);
            ErrandRunRules.ScaleToParty(pair, partySize: 2);
            Assert.AreEqual(1, pair.Enemies[0].Count, "Group of 1 must stay 1 for pair");
            Assert.AreEqual(4, pair.Enemies[1].Count, "Camp 5 pair should scale to 4");
            Assert.AreEqual(4, pair.Goals[0].Count, "Clear goal should follow scaled camp count");
            Assert.AreEqual(3, pair.Goals[1].Count);
            Assert.AreEqual(260, pair.Reward);

            var trio = MakeErrand(campCount: 5, patrolCount: 1);
            ErrandRunRules.ScaleToParty(trio, partySize: 3);
            Assert.AreEqual(1, trio.Enemies[0].Count);
            Assert.AreEqual(5, trio.Enemies[1].Count, "Camp 5 trio should stay 5");
            Assert.AreEqual(5, trio.Goals[0].Count);
            Assert.AreEqual(3, trio.Goals[1].Count);
            Assert.AreEqual(260, trio.Reward);
        }

        [Test]
        public void SpecsMatchEnemyTotalsDeterminismAndSpeciesRules()
        {
            var lib = RealLibrary();
            string[] templates = { "goblins_granero", "bandidos_camino", "lobos_granja", "slimes_arroyo" };
            var skilledSet = new HashSet<AdventurerClass>(DuelRules.SkilledClasses);

            foreach (string id in templates)
            {
                for (int seed = 0; seed < 20; seed++)
                {
                    var errand = lib.Generate(id, Rank.F, seed);
                    var a = ErrandEncounters.Specs(errand, seed);
                    var b = ErrandEncounters.Specs(errand, seed);

                    int expectedTotal = errand.Enemies.Sum(e => e.Count);
                    Assert.AreEqual(expectedTotal, a.Count, $"{id} seed={seed}");
                    Assert.AreEqual(a.Count, b.Count, $"{id} seed={seed}");

                    var seeds = new HashSet<int>();
                    for (int i = 0; i < a.Count; i++)
                    {
                        Assert.AreEqual(a[i].Spot, b[i].Spot);
                        Assert.AreEqual(a[i].Spec.Species, b[i].Spec.Species);
                        Assert.AreEqual(a[i].Spec.Weapon, b[i].Spec.Weapon);
                        Assert.AreEqual(a[i].Spec.Seed, b[i].Spec.Seed);
                        Assert.IsTrue(seeds.Add(a[i].Spec.Seed), $"{id} seed={seed}: duplicate spec seed");

                        var spec = a[i].Spec;
                        if (id == "bandidos_camino")
                        {
                            Assert.AreEqual(Species.Goblin, spec.Species);
                            Assert.IsNotNull(spec.Duelist, "Bandit must carry a Duelist");
                            Assert.IsTrue(skilledSet.Contains(spec.Duelist.Class), "Bandit class must be in SkilledClasses");
                            Assert.AreEqual(ErrandRunTuning.BanditLevel, spec.Duelist.Stats.Level);
                            Assert.AreEqual(ErrandRunTuning.BanditPericia, spec.Duelist.Pericia);
                            Assert.IsFalse(spec.Duelist.Skilled, "Bandit must not have active skills");
                            Assert.AreEqual(DuelRules.Style(spec.Duelist), spec.Weapon);
                        }
                        else if (id == "goblins_granero")
                        {
                            Assert.AreEqual(Species.Goblin, spec.Species);
                            Assert.IsNull(spec.Duelist);
                            Assert.AreNotEqual(GoblinWeapon.None, spec.Weapon);
                            Assert.AreNotEqual(GoblinWeapon.Focus, spec.Weapon, "Rank F errand goblins must never be shamans");
                        }
                        else if (id == "lobos_granja")
                        {
                            Assert.AreEqual(Species.Wolf, spec.Species);
                            Assert.IsNull(spec.Duelist);
                        }
                        else if (id == "slimes_arroyo")
                        {
                            Assert.AreEqual(Species.Slime, spec.Species);
                            Assert.IsNull(spec.Duelist);
                        }
                    }
                }
            }
        }

        [Test]
        public void ClearSightCrossesSeeOverCellsWhileClearLineAndRockBlock()
        {
            var map = CaveMap.FromText(
                "#######",
                "#E.#..#",
                "#######"
            );

            var from = map.CellToWorld(1, 1);
            var to = map.CellToWorld(5, 1);

            Assert.IsTrue(map.BlocksSight(3, 1), "Normal rock cell with null SeeOver blocks sight");
            Assert.IsFalse(CaveNav.ClearLine(map, from, to), "ClearLine must fail across rock");
            Assert.IsFalse(CaveNav.ClearSight(map, from, to), "ClearSight must fail across normal rock");

            map.SeeOver = new bool[map.Width * map.Height];
            Assert.IsTrue(map.BlocksSight(3, 1), "Rock cell with SeeOver=false still blocks sight");
            Assert.IsFalse(CaveNav.ClearLine(map, from, to));
            Assert.IsFalse(CaveNav.ClearSight(map, from, to));

            map.SeeOver[1 * map.Width + 3] = true;
            Assert.IsFalse(map.Walkable(3, 1), "SeeOver cell must remain non-walkable");
            Assert.IsFalse(map.BlocksSight(3, 1), "SeeOver cell must not block sight");
            Assert.IsFalse(CaveNav.ClearLine(map, from, to), "ClearLine must stay false across SeeOver cell");
            Assert.IsTrue(CaveNav.ClearSight(map, from, to), "ClearSight must be true across SeeOver cell");

            var forest = ForestGenerator.Generate(new[] { "river", "farm", "path" }, 7);
            Assert.IsNotNull(forest.Nav.SeeOver);
            bool sawDeep = false, sawFence = false;
            for (int z = 0; z < forest.Nav.Height; z++)
                for (int x = 0; x < forest.Nav.Width; x++)
                {
                    var g = forest.At(x, z);
                    bool seeOver = forest.Nav.SeeOver[z * forest.Nav.Width + x];
                    if (g == ForestGround.Deep || g == ForestGround.Fence)
                    {
                        if (g == ForestGround.Deep) sawDeep = true;
                        else sawFence = true;
                        Assert.IsTrue(seeOver, $"{g} at ({x},{z}) must have SeeOver=true");
                        Assert.IsFalse(forest.Nav.Walkable(x, z));
                        Assert.IsFalse(forest.Nav.BlocksSight(x, z));
                    }
                    else
                    {
                        Assert.IsFalse(seeOver, $"{g} at ({x},{z}) must have SeeOver=false");
                    }
                }
            Assert.IsTrue(sawDeep, "Expected deep water cells in river+farm forest");
            Assert.IsTrue(sawFence, "Expected fence cells in river+farm forest");
        }

        [Test]
        public void FewSpotsStillReachGoalAndRecoverPrefersCampItemSpots()
        {
            var nav = CaveMap.FromText(
                "#########",
                "#E......#",
                "#.......#",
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
                    new ForestSpot { Kind = ForestSpotKind.Camp, X = 7, Z = 2 },
                    new ForestSpot { Kind = ForestSpotKind.Herb, X = 2, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Herb, X = 4, Z = 1 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 1, Z = 3 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 6, Z = 2 },
                    new ForestSpot { Kind = ForestSpotKind.Item, X = 7, Z = 1 },
                },
            };

            var gather = new Errand
            {
                TemplateId = "short_herbs",
                Type = ErrandType.Gather,
                Reward = 200,
                Enemies = Array.Empty<ErrandEnemyGroup>(),
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = "hierbas", Count = 10 } },
            };
            var gatherRun = new ErrandRun(gather, map, 11);
            Assert.AreEqual(2, gatherRun.Pickups.Count);
            Assert.AreEqual(10, gatherRun.Pickups.Sum(p => p.Units));
            for (int i = 0; i < gatherRun.Pickups.Count; i++) Assert.IsTrue(gatherRun.Take(i));
            Assert.AreEqual(ErrandResult.Completed, gatherRun.Evaluate(false, false).Result);

            var recover = new Errand
            {
                TemplateId = "recover_camp",
                Type = ErrandType.Recover,
                Reward = 200,
                Enemies = new[] { new ErrandEnemyGroup { Species = ErrandSpecies.Bandit, Spot = ErrandSpot.Camp, Count = 2 } },
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = "carga_robada", Count = 2 } },
            };
            var recoverRun = new ErrandRun(recover, map, 12);
            Assert.AreEqual(2, recoverRun.Pickups.Count);
            var picked = new HashSet<(int X, int Z)>(recoverRun.Pickups.Select(p => p.Position));
            Assert.IsTrue(picked.Contains((6, 2)), "Should pick camp-adjacent Item spot (6,2)");
            Assert.IsTrue(picked.Contains((7, 1)), "Should pick camp-adjacent Item spot (7,1)");
        }

        [Test]
        public void RecoverErrandsWithCampEnemiesPlacePickupsInsideStronghold()
        {
            var lib = RealLibrary();
            string[] recoverTemplates = { "carga_mercader", "caja_perdida", "barriles_camino" };
            var forestTags = new[] { "path", "trees", "rocks", "clearing" };
            var meadowTags = new[] { "path", "clearing", "herbs", "rocks" };

            foreach (LairSiteKind lair in Enum.GetValues(typeof(LairSiteKind)))
            {
                var forest = ForestGenerator.Generate(forestTags, 7, null, lair);
                var meadow = MeadowGenerator.Generate(meadowTags, 7, out bool valid, out _, null, null, lair);
                Assert.IsTrue(valid, $"Meadow failed validation for {lair}");

                foreach (var (biome, map) in new[] { ("forest", forest), ("meadow", meadow) })
                {
                    var fireCells = new HashSet<(int X, int Z)>(
                        map.Props.Where(p => SiteCatalog.IsFireProp(p.Kind)).Select(p => (p.X, p.Z)));
                    var flow = new CaveFlow(map.Nav, map.Nav.Entrance.X, map.Nav.Entrance.Z, map.Nav.Cells.Length);

                    foreach (string tplId in recoverTemplates)
                    {
                        var errand = lib.Generate(tplId, Rank.F, 13);
                        var run = new ErrandRun(errand, map, 13);
                        Assert.IsNotEmpty(run.Pickups, $"{biome} {lair} {tplId}: expected pickups");
                        foreach (var pk in run.Pickups)
                        {
                            string ctx = $"{biome} {lair} {tplId} pickup {pk.Position}";
                            Assert.IsTrue(map.Nav.Walkable(pk.Position.X, pk.Position.Z), $"{ctx}: not walkable");
                            Assert.GreaterOrEqual(flow.DistanceAt(pk.Position.X, pk.Position.Z), 0, $"{ctx}: not reachable");
                            Assert.AreEqual(map.Nav.CoreChamberId, map.Nav.ChamberAt(pk.Position.X, pk.Position.Z),
                                $"{ctx}: recovered camp item must spawn inside stronghold chamber");
                            Assert.IsFalse(fireCells.Contains(pk.Position), $"{ctx}: must not spawn on fire prop");
                        }
                    }
                }
            }
        }

        [Test]
        public void GameGoalTracksSkinnedPickupsCompletesAndKeepsSurplus()
        {
            var map = ForestGenerator.Generate(new[] { "path", "trees", "clearing" }, 7);
            var errand = new Errand
            {
                TemplateId = "cuero_para_curtidor",
                Type = ErrandType.Hunt,
                Reward = 110,
                Enemies = Array.Empty<ErrandEnemyGroup>(),
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Game, ItemId = WildlifeTuning.HideId, Count = 5 } },
            };

            var run = new ErrandRun(errand, map, 7);
            Assert.IsEmpty(run.Pickups, "Game goal must not pre-place pickups");
            Assert.IsEmpty(run.Sites, "Game goal must not pre-place sites");

            int nonMatchingIdx = run.AddPickup(WildlifeTuning.WoolId, 2, map.Nav.Entrance);
            Assert.AreEqual(ErrandRunTuning.NoGoalIndex, run.Pickups[nonMatchingIdx].GoalIndex);
            Assert.IsTrue(run.Take(nonMatchingIdx));
            Assert.AreEqual(0, run.Done[0], "Non-matching carcass must not advance Game goal");

            int firstHide = run.AddPickup(WildlifeTuning.HideId, 3, map.Nav.Entrance);
            Assert.AreEqual(0, run.Pickups[firstHide].GoalIndex);
            Assert.IsTrue(run.Take(firstHide));
            Assert.AreEqual(3, run.Done[0]);
            Assert.AreEqual(ErrandResult.Partial, run.Evaluate(groupFell: false, expired: false).Result);

            int secondHide = run.AddPickup(WildlifeTuning.HideId, 4, map.Nav.Entrance);
            Assert.AreEqual(0, run.Pickups[secondHide].GoalIndex);
            Assert.IsTrue(run.Take(secondHide));
            Assert.AreEqual(5, run.Done[0], "Goal progress clamps at Count");

            var outcome = run.Evaluate(groupFell: false, expired: false);
            Assert.AreEqual(ErrandResult.Completed, outcome.Result);
            Assert.AreEqual(1.0, outcome.Progress, 1e-9);
            Assert.AreEqual(110, outcome.Pay);

            var gathered = run.GatheredUnits();
            Assert.AreEqual(7, gathered[WildlifeTuning.HideId]);
            var surplus = ErrandBoardTuning.ComputeSurplus(errand, gathered, outcome.Result, groupFell: false);
            Assert.AreEqual(2, surplus[WildlifeTuning.HideId], "Requested 5 units are delivered; 2 extra remain as surplus");
            Assert.AreEqual(2, surplus[WildlifeTuning.WoolId], "Unrelated wool stays intact");

            // Half the job is paid by half: the client takes the units counted, not all it asked for.
            var bring = errand.Goals.First(g => g.Kind == ErrandGoalKind.Game);
            var partial = ErrandBoardTuning.ComputeSurplus(new Errand { Goals = new[] { bring } }, new Dictionary<string, int> { [bring.ItemId] = bring.Count },
                ErrandResult.Partial, groupFell: false, done: new[] { bring.Count - 1 });
            Assert.AreEqual(1, partial[bring.ItemId]);

            var exactSurplus = ErrandBoardTuning.ComputeSurplus(
                errand,
                new Dictionary<string, int> { [WildlifeTuning.HideId] = 5 },
                ErrandResult.Completed,
                groupFell: false);
            Assert.IsFalse(exactSurplus.ContainsKey(WildlifeTuning.HideId), "Exact delivery leaves zero hide surplus");
        }
    }
}
