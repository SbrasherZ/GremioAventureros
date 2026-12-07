using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class ErrandRankETests
    {
        static ErrandLibrary RealLibrary()
        {
            string dir = Path.Combine(Application.dataPath, "Resources", "Encargos");
            var files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.IsNotEmpty(files, "Expected JSON files under Resources/Encargos");
            return ErrandLibrary.Parse(files.Select(File.ReadAllText));
        }

        static string InvestigateJson(int suspectCount)
        {
            var suspects = Enumerable.Range(0, suspectCount)
                .Select(i => $"{{ 'Id': 's{i}', 'Name': 'Sospechoso {i}', 'Clues': ['A{i}', 'B{i}', 'C{i}', 'D{i}'] }}");
            return ("{"
                + "'Signers': [{ 'Id': 'v', 'Name': 'Vecino' }],"
                + "'Maps': [{ 'Id': 'm', 'Biome': 'forest', 'Provides': ['clearing'] }],"
                + "'Roots': ['Sauce'],"
                + "'Errands': [{ 'Id': 'inv', 'Type': 'gather', 'Ranks': 'E', 'Signers': ['v'], 'Distances': ['near'],"
                + "'Goals': [{ 'Do': 'investigate', 'Min': 4, 'Max': 4 }],"
                + "'Suspects': [" + string.Join(",", suspects) + "], 'Titles': ['T'], 'Bodies': ['B'] }]"
                + "}").Replace('\'', '"');
        }

        [Test]
        public void BoardPlaysRankFAndEButNotD()
        {
            var forest = new Errand { Biome = "forest", Title = "Bosque" };
            Assert.IsTrue(ErrandBoardTuning.IsPlayableErrand(new Mission("F", Rank.F, false, 100) { Errand = forest }));
            Assert.IsTrue(ErrandBoardTuning.IsPlayableErrand(new Mission("E", Rank.E, false, 200) { Errand = forest }));
            Assert.IsFalse(ErrandBoardTuning.IsPlayableErrand(new Mission("D", Rank.D, false, 300) { Errand = forest }));

            var g = new Guild { Errands = RealLibrary() };
            var jobE = g.Job(Rank.E, "Encargo E", rng: new Random(5));
            Assert.IsNotNull(jobE.Errand, "a rank E job rolls a rank E errand");
            Assert.AreEqual(Rank.E, jobE.Errand.Rank);
            Assert.IsTrue(g.Errands.FindTemplate(jobE.Errand.TemplateId).Allows(Rank.E));
            Assert.IsNull(g.Job(Rank.D, "Encargo D", rng: new Random(5)).Errand, "rank D jobs stay plain contracts");
        }

        [Test]
        public void BanditsScaleWithRank()
        {
            Errand Bandits(Rank rank) => new Errand
            {
                Rank = rank,
                Enemies = new[] { new ErrandEnemyGroup { Species = ErrandSpecies.Bandit, Spot = ErrandSpot.Camp, Count = 3 } },
            };
            foreach (var (spec, _) in ErrandEncounters.Specs(Bandits(Rank.F), 9))
                Assert.AreEqual((ErrandRunTuning.BanditLevel, ErrandRunTuning.BanditPericia), (spec.Duelist.Stats.Level, spec.Duelist.Pericia));
            foreach (var (spec, _) in ErrandEncounters.Specs(Bandits(Rank.E), 9))
            {
                Assert.AreEqual((18, 35), (spec.Duelist.Stats.Level, spec.Duelist.Pericia));
                Assert.AreEqual(EliteKind.None, spec.Elite, "bandits never get elite leaders");
            }
        }

        [Test]
        public void WolfGroupOfThreeGetsSwiftEliteLeaderOnlyAtRankE()
        {
            Errand Wolves(Rank rank, int count) => new Errand
            {
                Rank = rank,
                Enemies = new[] { new ErrandEnemyGroup { Species = ErrandSpecies.Wolf, Spot = ErrandSpot.Patrol, Count = count } },
            };
            for (int seed = 0; seed < 20; seed++)
            {
                var e = ErrandEncounters.Specs(Wolves(Rank.E, 3), seed);
                Assert.AreEqual(3, e.Count);
                Assert.AreEqual(EliteKind.Swift, e[0].Spec.Elite);
                Assert.AreEqual(Species.Wolf, e[0].Spec.Species);
                Assert.IsTrue(e[0].Spec.Allowed);
                Assert.IsTrue(e.Skip(1).All(x => x.Spec.Elite == EliteKind.None));
                Assert.AreEqual(e[0].Spec.Seed, ErrandEncounters.Specs(Wolves(Rank.E, 3), seed)[0].Spec.Seed, "deterministic");

                Assert.IsTrue(ErrandEncounters.Specs(Wolves(Rank.F, 3), seed).All(x => x.Spec.Elite == EliteKind.None));
                Assert.IsTrue(ErrandEncounters.Specs(Wolves(Rank.E, 2), seed).All(x => x.Spec.Elite == EliteKind.None),
                    $"groups under {ErrandRunTuning.EliteGroupMinCount} get no leader");
            }

            var goblinDefend = new Errand
            {
                Rank = Rank.E,
                Enemies = new[] { new ErrandEnemyGroup { Species = ErrandSpecies.Goblin, Spot = ErrandSpot.Patrol, Count = 2 } },
            };
            var extra = ErrandEncounters.DefendFinalWaveElite(goblinDefend, 3);
            Assert.IsNotNull(extra);
            Assert.AreEqual(Species.Goblin, extra.Species);
            Assert.AreNotEqual(EliteKind.None, extra.Elite);
            goblinDefend.Rank = Rank.F;
            Assert.IsNull(ErrandEncounters.DefendFinalWaveElite(goblinDefend, 3), "rank F defend keeps its waves unchanged");
        }

        [Test]
        public void LostSheepCannotBePennedAndLeavesPartialProgress()
        {
            var nav = CaveMap.FromText(
                "##############",
                "#E...........#",
                "#............#",
                "#............#",
                "##############"
            );
            var spots = new List<ForestSpot>();
            for (int x = 2; x <= 12; x += 2) spots.Add(new ForestSpot { Kind = ForestSpotKind.Clearing, X = x, Z = 2 });
            spots.Add(new ForestSpot { Kind = ForestSpotKind.Clearing, X = 12, Z = 3 });
            var map = new ForestMap { Seed = 1, Nav = nav, Ground = new ForestGround[nav.Width * nav.Height], Spots = spots };
            var errand = new Errand
            {
                TemplateId = "herd_test",
                Rank = Rank.E,
                Reward = 600,
                Enemies = Array.Empty<ErrandEnemyGroup>(),
                Goals = new[] { new ErrandGoal { Kind = ErrandGoalKind.Herd, Count = 6 } },
            };
            var run = new ErrandRun(errand, map, 4);
            var herd = Enumerable.Range(0, run.Sites.Count).Where(i => run.Sites[i].Kind == ErrandGoalKind.Herd).ToList();
            Assert.AreEqual(6, herd.Count);

            for (int i = 0; i < 4; i++) Assert.IsTrue(run.PenSheep(herd[i]));
            Assert.IsTrue(run.LoseSheep(herd[4]));
            Assert.IsTrue(run.LoseSheep(herd[5]));
            Assert.IsFalse(run.LoseSheep(herd[5]), "a sheep dies once");
            Assert.IsFalse(run.LoseSheep(herd[0]), "a penned sheep is safe");
            Assert.IsFalse(run.PenSheep(herd[4]), "a lost sheep cannot be penned");
            Assert.IsFalse(run.Sites[herd[4]].Done);
            Assert.IsTrue(run.Sites[herd[4]].Lost);

            var outcome = run.Evaluate(groupFell: false, expired: false);
            Assert.AreEqual(ErrandResult.Partial, outcome.Result);
            Assert.AreEqual(4.0 / 6.0, outcome.Progress, 1e-9);
            Assert.AreEqual(400, outcome.Pay);
        }

        [Test]
        public void InvestigateAcceptsFourSuspectsButNotFive()
        {
            var lib = ErrandLibrary.Parse(new[] { InvestigateJson(4) });
            Assert.AreEqual(4, lib.FindTemplate("inv").Suspects.Count);
            Assert.DoesNotThrow(() => ErrandLibrary.Parse(new[] { InvestigateJson(ErrandTuning.MinSuspects) }));
            Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { InvestigateJson(5) }));
        }

        [Test, Timeout(900000)] // maps are up to 3x bigger now, so each seed takes longer
        public void RankETemplatesGenerateAndCompleteAcross100Seeds()
        {
            var lib = RealLibrary();
            var templates = lib.Templates.Where(t => t.Allows(Rank.E)).ToList();
            Assert.AreEqual(21, templates.Count, "one rank E template per older verb (rango_e), two per rank E verb (rango_e2) plus the bear's beast hunt, and three hunt-for-pieces ones (caza)");
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(ErrandGoalKind)),
                templates.SelectMany(t => t.Goals.Select(g => g.Kind)).Distinct());

            foreach (var t in templates)
            {
                Assert.IsFalse(t.Allows(Rank.F), $"{t.Id}: rank E templates are not rank F");
                for (int seed = 0; seed < 100; seed++)
                {
                    string ctx = $"{t.Id} seed={seed}";
                    var errand = lib.Generate(t.Id, Rank.E, seed);
                    var provides = lib.FindMap(errand.MapId).Provides;
                    ForestMap map;
                    if (errand.Biome == "meadow")
                    {
                        map = MeadowGenerator.Generate(provides, errand.Zone.Seed, out bool valid, out _);
                        Assert.IsTrue(valid, ctx);
                    }
                    else map = ForestGenerator.Generate(provides, errand.Zone.Seed);

                    var specs = ErrandEncounters.Specs(errand, seed);
                    Assert.AreEqual(errand.Enemies.Sum(e => e.Count), specs.Count, ctx);
                    int expectedElites = errand.Enemies.Count(g => g.Count >= ErrandRunTuning.EliteGroupMinCount
                        && (g.Species == ErrandSpecies.Goblin || g.Species == ErrandSpecies.Wolf));
                    Assert.AreEqual(expectedElites, specs.Count(s => s.Spec.Elite != EliteKind.None), ctx);

                    var run = new ErrandRun(errand, map, seed);
                    for (int i = 0; i < run.Pickups.Count; i++) Assert.IsTrue(run.Take(i), ctx);
                    // Hunt-for-pieces goals place nothing: the party skins the animals, which adds carcass pickups.
                    foreach (var goal in errand.Goals.Where(g => g.Kind == ErrandGoalKind.Game))
                        Assert.IsTrue(run.Take(run.AddPickup(goal.ItemId, goal.Count, map.Nav.Entrance)), ctx);
                    foreach (var (_, spot) in specs) run.EnemyDown(spot);
                    while (run.WavesLeft > 0) Assert.IsTrue(run.WaveCleared(), ctx);
                    if (run.Sites.Any(s => s.Kind == ErrandGoalKind.Escort)) Assert.IsTrue(run.Arrived(), ctx);
                    if (run.Sites.Any(s => s.Kind == ErrandGoalKind.Beast)) Assert.IsTrue(run.BeastKilled(), ctx);
                    if (run.Sites.Any(s => s.Kind == ErrandGoalKind.Cargo)) Assert.IsTrue(run.LiftCargo() && run.DeliverCargo(), ctx);

                    foreach (int i in Enumerable.Range(0, run.Sites.Count).OrderBy(i => run.Sites[i].Order))
                    {
                        var site = run.Sites[i];
                        switch (site.Kind)
                        {
                            case ErrandGoalKind.Herd: Assert.IsTrue(run.PenSheep(i), ctx); break;
                            case ErrandGoalKind.Free: Assert.IsTrue(run.Free(i), ctx); break;
                            case ErrandGoalKind.Repair: Assert.IsTrue(run.Repair(i), ctx); break;
                            case ErrandGoalKind.Track: Assert.IsTrue(run.Find(i), ctx); break;
                            case ErrandGoalKind.Investigate: Assert.IsNotNull(run.Examine(i), ctx); break;
                            case ErrandGoalKind.Nest: Assert.IsTrue(run.BurnNest(i), ctx); break;
                            case ErrandGoalKind.Raid:
                                Assert.IsTrue(site.Order == ErrandRunTuning.RaidHornOrder ? run.SabotageHorn() : run.BurnSupply(i), ctx);
                                break;
                        }
                    }
                    if (run.Sites.Any(s => s.Kind == ErrandGoalKind.Investigate)) Assert.IsTrue(run.Accuse(run.Culprit), ctx);

                    var outcome = run.Evaluate(groupFell: false, expired: false);
                    Assert.AreEqual(ErrandResult.Completed, outcome.Result, ctx);
                    Assert.AreEqual(errand.Reward, outcome.Pay, ctx);
                }
            }
        }
    }
}
