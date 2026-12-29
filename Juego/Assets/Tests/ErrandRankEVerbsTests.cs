using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    // Brief 121: the rank E verbs Nest, Beast, Raid and Cargo (rules only; the scene is in ErrandVerbsOutingTests).
    public class ErrandRankEVerbsTests
    {
        const string ForestMapId = "bosque_granja";
        const int PlacementSeeds = 40;

        static ErrandLibrary RealLibrary()
        {
            string dir = Path.Combine(Application.dataPath, "Resources", "Encargos");
            var files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            return ErrandLibrary.Parse(files.Select(File.ReadAllText));
        }

        static string Json(string enemies, string goals) => ("{"
            + "'Signers': [{ 'Id': 'v', 'Name': 'Vecino' }],"
            + "'Maps': [{ 'Id': 'm', 'Biome': 'forest', 'Provides': ['clearing'] }],"
            + "'Roots': ['Sauce'],"
            + "'Errands': [{ 'Id': 't', 'Type': 'hunt', 'Ranks': 'E', 'Signers': ['v'], 'Distances': ['near'],"
            + "'Enemies': [" + enemies + "], 'Goals': [" + goals + "], 'Titles': ['T'], 'Bodies': ['B'] }]"
            + "}").Replace('\'', '"');

        const string Wolves = "{ 'Species': 'wolf', 'At': 'patrol', 'Min': 2, 'Max': 2 }";
        const string Slimes = "{ 'Species': 'slime', 'At': 'patrol', 'Min': 2, 'Max': 2 }";
        const string Goblins = "{ 'Species': 'goblin', 'At': 'patrol', 'Min': 2, 'Max': 2 }";
        const string BanditCamp = "{ 'Species': 'bandit', 'At': 'camp', 'Min': 3, 'Max': 3 }";
        const string GoblinCamp = "{ 'Species': 'goblin', 'At': 'camp', 'Min': 3, 'Max': 3 }";
        const string BanditPatrol = "{ 'Species': 'bandit', 'At': 'patrol', 'Min': 2, 'Max': 2 }";

        static ErrandGoalKind ParsedKind(string enemies, string goal) =>
            ErrandLibrary.Parse(new[] { Json(enemies, goal) }).FindTemplate("t").Goals[0].Kind;

        // An errand of a rango_e2 template played on a real forest map (whatever map the roll picked).
        static (ErrandRun Run, ForestMap Map, Errand Errand) Play(ErrandLibrary lib, string templateId, int seed)
        {
            var errand = lib.Generate(templateId, Rank.E, seed);
            var map = ForestGenerator.Generate(lib.FindMap(ForestMapId).Provides, unchecked(seed * 7919 + 13));
            return (new ErrandRun(errand, map, seed), map, errand);
        }

        static int[] SitesOf(ErrandRun run, ErrandGoalKind kind) =>
            Enumerable.Range(0, run.Sites.Count).Where(i => run.Sites[i].Kind == kind).ToArray();

        static int GoalIndex(Errand errand, ErrandGoalKind kind) => Array.FindIndex(errand.Goals.ToArray(), g => g.Kind == kind);

        static double Dist((int X, int Z) a, (int X, int Z) b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

        static (int X, int Z) Entrance(ForestMap map)
        {
            var e = map.SpotsOf(ForestSpotKind.Entrance);
            return e.Count > 0 ? (e[0].X, e[0].Z) : map.Nav.Entrance;
        }

        [Test]
        public void ParsesEachNewVerbAndRejectsBadTemplates()
        {
            Assert.AreEqual(ErrandGoalKind.Nest, ParsedKind(Wolves, "{ 'Do': 'nests', 'Min': 2, 'Max': 3 }"));
            Assert.AreEqual(ErrandGoalKind.Nest, ParsedKind(Slimes, "{ 'Do': 'nests', 'Min': 2, 'Max': 3 }"));
            Assert.AreEqual(ErrandGoalKind.Beast, ParsedKind(Wolves, "{ 'Do': 'beast', 'Min': 1, 'Max': 1 }"));
            Assert.AreEqual(ErrandGoalKind.Raid, ParsedKind(BanditCamp, "{ 'Do': 'raid', 'Min': 2, 'Max': 3 }"));
            Assert.AreEqual(ErrandGoalKind.Raid, ParsedKind(GoblinCamp, "{ 'Do': 'raid', 'Min': 2, 'Max': 3 }"));
            Assert.AreEqual(ErrandGoalKind.Cargo, ParsedKind(Goblins, "{ 'Do': 'cargo', 'Min': 1, 'Max': 1 }"));

            Assert.Throws<ArgumentException>(() => ParsedKind(Goblins, "{ 'Do': 'nests', 'Min': 2, 'Max': 3 }"), "nests need a Wolf or Slime group");
            Assert.Throws<ArgumentException>(() => ParsedKind(Wolves, "{ 'Do': 'cargo', 'Min': 2, 'Max': 2 }"), "cargo count must be 1");
            Assert.Throws<ArgumentException>(() => ParsedKind(Wolves, "{ 'Do': 'cargo', 'Min': 1, 'Max': 2 }"), "cargo count must be 1");
            Assert.Throws<ArgumentException>(() => ParsedKind(BanditPatrol, "{ 'Do': 'raid', 'Min': 2, 'Max': 3 }"), "raid needs a camp group");

            Assert.AreEqual(ErrandSpecies.Slime, ErrandRunRules.NestSpecies(new Errand
            {
                Enemies = new[]
                {
                    new ErrandEnemyGroup { Species = ErrandSpecies.Goblin, Spot = ErrandSpot.Patrol, Count = 2 },
                    new ErrandEnemyGroup { Species = ErrandSpecies.Slime, Spot = ErrandSpot.Patrol, Count = 2 },
                },
            }), "a nest breeds the first Wolf or Slime group's species");
        }

        [Test]
        public void SitesArePlacedPerKindOnARealForestMap()
        {
            var lib = RealLibrary();
            int nestSpaced = 0, lairSpaced = 0;
            for (int seed = 0; seed < PlacementSeeds; seed++)
            {
                string ctx = $"seed={seed}";

                var (nestRun, nestMap, nestErrand) = Play(lib, "guaridas_lobos", seed);
                var nests = SitesOf(nestRun, ErrandGoalKind.Nest);
                Assert.AreEqual(nestErrand.Goals[GoalIndex(nestErrand, ErrandGoalKind.Nest)].Count, nests.Length, ctx);
                Assert.That(nests.Length, Is.InRange(2, 3), ctx);
                var ent = Entrance(nestMap);
                Assert.IsTrue(nests.All(i => nestMap.Nav.Walkable(nestRun.Sites[i].Position.X, nestRun.Sites[i].Position.Z)), ctx);
                if (nests.All(i => nests.All(j => i == j || Dist(nestRun.Sites[i].Position, nestRun.Sites[j].Position) >= ErrandRunTuning.NestMinSpacing))
                    && nests.All(i => Dist(nestRun.Sites[i].Position, ent) >= ErrandRunTuning.NestMinEntranceDistance))
                    nestSpaced++;

                var (beastRun, _, _) = Play(lib, "bestia_oreja_partida", seed);
                var lairs = SitesOf(beastRun, ErrandGoalKind.Beast);
                Assert.AreEqual(ErrandRunTuning.BeastLairs, lairs.Length, ctx);
                CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, lairs.Select(i => beastRun.Sites[i].Order), ctx);
                Assert.AreEqual(lairs.First(i => beastRun.Sites[i].Order == 0), beastRun.BeastLair, $"{ctx}: the beast starts at lair 0");
                if (lairs.All(i => lairs.All(j => i == j || Dist(beastRun.Sites[i].Position, beastRun.Sites[j].Position) >= ErrandRunTuning.BeastLairMinSpacing)))
                    lairSpaced++;

                var (raidRun, raidMap, raidErrand) = Play(lib, "contrabandistas_cuerno", seed);
                var raid = SitesOf(raidRun, ErrandGoalKind.Raid);
                var piles = raid.Where(i => raidRun.Sites[i].Order == ErrandRunTuning.RaidPileOrder).ToArray();
                Assert.AreEqual(raidErrand.Goals[GoalIndex(raidErrand, ErrandGoalKind.Raid)].Count, piles.Length, ctx);
                Assert.AreEqual(1, raid.Count(i => raidRun.Sites[i].Order == ErrandRunTuning.RaidHornOrder), $"{ctx}: one horn");
                Assert.AreEqual(raid.First(i => raidRun.Sites[i].Order == ErrandRunTuning.RaidHornOrder), raidRun.HornSite, ctx);
                var camp = raidMap.SpotsOf(ForestSpotKind.Camp)[0];
                foreach (int i in raid)
                {
                    double d = Dist(raidRun.Sites[i].Position, (camp.X, camp.Z));
                    Assert.That(d, Is.InRange(ErrandRunTuning.RaidSiteMinCampDistance, ErrandRunTuning.RaidSiteRadius), $"{ctx}: raid site {i} near the camp");
                }

                var (cargoRun, cargoMap, _) = Play(lib, "remedio_a_tiempo", seed);
                var cargo = SitesOf(cargoRun, ErrandGoalKind.Cargo);
                Assert.AreEqual(2, cargo.Length, ctx);
                var pickup = cargoRun.Sites[cargo.Single(i => cargoRun.Sites[i].Order == 0)].Position;
                var dest = cargoRun.Sites[cargo.Single(i => cargoRun.Sites[i].Order == 1)].Position;
                var cargoEnt = Entrance(cargoMap);
                Assert.Less(Dist(pickup, cargoEnt), Dist(dest, cargoEnt), $"{ctx}: the pickup waits at the entrance, the drop-off is far");
            }
            // Spacing holds "when the map allows" (the placer then fills from the rest): nearly always on a real map.
            Assert.GreaterOrEqual(nestSpaced, PlacementSeeds * 9 / 10, "nests spaced and away from the entrance");
            Assert.GreaterOrEqual(lairSpaced, PlacementSeeds * 9 / 10, "lairs spaced");
        }

        [Test]
        public void NestsAndRaidBurnOnceAndTheHornIsSabotagedOrBlown()
        {
            var lib = RealLibrary();
            var (run, _, errand) = Play(lib, "guaridas_lobos", 3);
            var nests = SitesOf(run, ErrandGoalKind.Nest);
            int g = GoalIndex(errand, ErrandGoalKind.Nest);
            Assert.IsTrue(run.BurnNest(nests[0]));
            Assert.IsFalse(run.BurnNest(nests[0]), "a nest burns once");
            Assert.AreEqual(1, run.Done[g]);
            Assert.IsFalse(run.BurnSupply(nests[1]), "a nest is not a supply pile");
            foreach (int i in nests.Skip(1)) Assert.IsTrue(run.BurnNest(i));
            Assert.AreEqual(errand.Goals[g].Count, run.Done[g]);

            var (raid, _, raidErrand) = Play(lib, "contrabandistas_cuerno", 3);
            int rg = GoalIndex(raidErrand, ErrandGoalKind.Raid);
            int horn = raid.HornSite;
            var piles = SitesOf(raid, ErrandGoalKind.Raid).Where(i => i != horn).ToArray();
            Assert.IsFalse(raid.BurnSupply(horn), "the horn is not a pile");
            Assert.IsTrue(raid.SabotageHorn());
            Assert.IsTrue(raid.HornSabotaged);
            Assert.IsFalse(raid.SabotageHorn(), "broken once");
            Assert.IsFalse(raid.BlowHorn(), "a broken horn cannot blow");
            Assert.AreEqual(0, raid.Done[rg], "the horn does not count as a pile");
            foreach (int i in piles) Assert.IsTrue(raid.BurnSupply(i));
            Assert.IsFalse(raid.BurnSupply(piles[0]), "a pile burns once");
            Assert.AreEqual(raidErrand.Goals[rg].Count, raid.Done[rg]);

            var (blown, _, _) = Play(lib, "despensa_duendes", 3);
            Assert.IsTrue(blown.BlowHorn());
            Assert.IsTrue(blown.HornBlown);
            Assert.IsFalse(blown.BlowHorn(), "it blows once");
            Assert.IsFalse(blown.SabotageHorn(), "too late to break a horn that sounded");
        }

        [Test]
        public void BeastFleesLairToLairAndIsKilledOnce()
        {
            Assert.IsFalse(ErrandRunRules.BeastFleesAt(0, 0.5));
            Assert.IsTrue(ErrandRunRules.BeastFleesAt(0, 0.49));
            Assert.IsFalse(ErrandRunRules.BeastFleesAt(1, 0.3), "the second flight waits for a quarter");
            Assert.IsTrue(ErrandRunRules.BeastFleesAt(1, 0.24));
            Assert.IsFalse(ErrandRunRules.BeastFleesAt(2, 0.01), "it flees twice at most");

            var spec = ErrandEncounters.BeastSpec(new Errand { Rank = Rank.E }, 5);
            Assert.AreEqual(Species.Wolf, spec.Species);
            Assert.AreEqual(EliteKind.Swift, spec.Elite);
            Assert.AreEqual(ErrandRunTuning.BeastEmpower, spec.Empower);
            Assert.AreEqual(spec.Seed, ErrandEncounters.BeastSpec(new Errand { Rank = Rank.E }, 5).Seed, "deterministic");

            var lib = RealLibrary();
            var (run, _, errand) = Play(lib, "lobo_cebado", 8);
            var lair = SitesOf(run, ErrandGoalKind.Beast).OrderBy(i => run.Sites[i].Order).ToArray();
            Assert.AreEqual(lair[0], run.BeastLair);
            Assert.AreEqual(lair[1], run.BeastFled());
            Assert.IsTrue(run.Sites[lair[0]].Done);
            Assert.AreEqual(lair[1], run.BeastLair);
            Assert.AreEqual(lair[2], run.BeastFled());
            Assert.AreEqual(-1, run.BeastFled(), "no lair left: it stands and fights");
            Assert.AreEqual(lair[2], run.BeastLair);
            int g = GoalIndex(errand, ErrandGoalKind.Beast);
            Assert.AreEqual(0, run.Done[g], "fleeing is not killing");
            Assert.AreNotEqual(ErrandResult.Completed, run.Evaluate(false, false).Result, "a beast never killed leaves the goal undone");
            Assert.IsTrue(run.BeastKilled());
            Assert.IsFalse(run.BeastKilled(), "killed once");
            Assert.AreEqual(-1, run.BeastLair);
            Assert.AreEqual(errand.Goals[g].Count, run.Done[g]);
        }

        [Test]
        public void BearBeastSleepsInTheDenFleesAndLeavesItsCarcass()
        {
            var lib = RealLibrary();
            var bearErrand = lib.Generate("oso_de_la_cueva", Rank.E, 3);
            Assert.IsTrue(ErrandRunRules.BeastIsBear(bearErrand));
            Assert.IsFalse(ErrandRunRules.BeastIsBear(lib.Generate("lobo_cebado", Rank.E, 3)), "the wolf errands keep their dire wolf");

            var spec = ErrandEncounters.BeastSpec(bearErrand, 5);
            Assert.AreEqual(Species.Bear, spec.Species);
            Assert.AreEqual(EliteKind.None, spec.Elite);
            Assert.AreEqual(1f, spec.Empower, "a bear is tough already: no Empower");
            Assert.AreEqual(spec.Seed, ErrandEncounters.BeastSpec(bearErrand, 5).Seed, "deterministic");
            var data = EnemyCatalog.Of(Species.Bear);
            Assert.AreEqual(EnemyCatalog.Of(Species.Wolf).Health * 3, data.Health, 1e-3, "three wolves' health");
            Assert.IsTrue(data.Combos.Any(c => c.Any(a => a.Heavy && a.Id == "rear_slam")), "the rearing slam is its heavy");
            Assert.IsFalse(spec.CanDodge);
            Assert.IsTrue(spec.LeavesCarcass);

            int inDen = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                string ctx = $"seed={seed}";
                var (run, map, errand) = Play(lib, "oso_de_la_cueva", seed);
                var lairs = SitesOf(run, ErrandGoalKind.Beast).OrderBy(i => run.Sites[i].Order).ToArray();
                Assert.AreEqual(ErrandRunTuning.BeastLairs, lairs.Length, ctx);
                CollectionAssert.AreEqual(new[] { 0, 1, 2 }, lairs.Select(i => run.Sites[i].Order), ctx);
                Assert.AreEqual(lairs.Select(i => run.Sites[i].Position).Distinct().Count(), lairs.Length, $"{ctx}: three different lairs");
                var dens = map.SpotsOf(ForestSpotKind.Den);
                Assert.AreEqual(dens.Count > 0, run.BeastInDen, ctx);
                if (dens.Count == 0) continue;
                inDen++;
                Assert.AreEqual((dens[0].X, dens[0].Z), run.Sites[lairs[0]].Position, $"{ctx}: it starts asleep in the den");
                Assert.AreEqual(lairs[0], run.BeastLair, ctx);
                Assert.AreEqual(lairs[1], run.BeastFled(), $"{ctx}: wounded, it leaves the den for the next lair");
            }
            Assert.Greater(inDen, 0, "some maps have a den for it");

            var (felled, _, _) = Play(lib, "oso_de_la_cueva", 1);
            int idx = felled.AddLoot(ErrandRunRules.BearCarcass((10, 12)));
            var carcass = felled.OpenLoot(idx);
            Assert.IsNotNull(carcass);
            CollectionAssert.AreEquivalent(new[] { ErrandRunTuning.BearHideId, ErrandRunTuning.BearClawId, ErrandRunTuning.BearMeatId },
                carcass.Contents.Select(c => c.ItemId));
            Assert.IsNull(felled.OpenLoot(idx), "skinned once");

            // "+35% cobre encontrado en salidas" (titles, pets, the Gold Rush) paid the bare coins on every errand.
            int had = felled.LootCopper;
            var purse = felled.OpenLoot(felled.AddLoot(new LootNode { Copper = 20 }), copperFactor: 1.35f);
            Assert.AreEqual((27, had + 27), (purse.Copper, felled.LootCopper), "what the pickup says is what goes home");

            Assert.Throws<ArgumentException>(() => ErrandLibrary.Parse(new[] { Json("", "{ 'Do': 'beast', 'Item': 'dragon', 'Min': 1, 'Max': 1 }") }),
                "a beast goal names only a known beast");
        }

        [Test]
        public void CargoLiftsDropsBreaksRunsLateAndDelivers()
        {
            var lib = RealLibrary();
            int g;

            // Hits: three while carrying break it; a broken crate cannot be lifted or delivered.
            var (hit, _, errand) = Play(lib, "torta_de_bodas", 2);
            g = GoalIndex(errand, ErrandGoalKind.Cargo);
            Assert.IsFalse(hit.DropCargo(), "nothing to drop");
            Assert.IsFalse(hit.DeliverCargo(), "nothing carried");
            Assert.IsFalse(hit.CargoHit(), "a blow on empty arms does nothing");
            hit.TickCargo(100);
            Assert.AreEqual(ErrandRunTuning.CargoSeconds, hit.CargoSecondsLeft, "the clock starts at the first lift");
            Assert.IsTrue(hit.LiftCargo());
            Assert.IsFalse(hit.LiftCargo(), "already carried");
            Assert.IsFalse(hit.CargoHit());
            Assert.IsTrue(hit.DropCargo());
            Assert.IsFalse(hit.CargoHit(), "a crate on the ground takes no blows");
            Assert.IsTrue(hit.LiftCargo(), "E again lifts it");
            Assert.IsFalse(hit.CargoHit());
            Assert.IsTrue(hit.CargoHit(), "the third blow breaks it");
            Assert.AreEqual(ErrandRunTuning.CargoMaxHits, hit.CargoHits);
            Assert.IsTrue(hit.CargoBroken && hit.CargoFailed && !hit.CargoCarrying);
            Assert.IsFalse(hit.LiftCargo());
            Assert.IsFalse(hit.DeliverCargo(), "a broken crate cannot be delivered");
            Assert.AreEqual(0, hit.Done[g]);
            Assert.AreNotEqual(ErrandResult.Completed, hit.Evaluate(false, false).Result);

            // Deadline: CargoSeconds from the first lift, even while it sits on the ground.
            var (late, _, _) = Play(lib, "remedio_a_tiempo", 2);
            Assert.IsTrue(late.LiftCargo());
            late.TickCargo(ErrandRunTuning.CargoSeconds - 1);
            Assert.IsFalse(late.CargoLate);
            Assert.IsTrue(late.DropCargo());
            late.TickCargo(2);
            Assert.IsTrue(late.CargoLate && late.CargoFailed);
            Assert.AreEqual(0, late.CargoSecondsLeft);
            Assert.IsFalse(late.LiftCargo());
            Assert.IsFalse(late.DeliverCargo());

            // Delivered in time.
            var (ok, _, okErrand) = Play(lib, "remedio_a_tiempo", 4);
            g = GoalIndex(okErrand, ErrandGoalKind.Cargo);
            Assert.IsTrue(ok.LiftCargo());
            ok.TickCargo(60);
            Assert.IsTrue(ok.CargoHit() == false && ok.CargoHits == 1);
            Assert.IsTrue(ok.DeliverCargo());
            Assert.IsFalse(ok.DeliverCargo(), "delivered once");
            Assert.IsTrue(ok.CargoDelivered && !ok.CargoCarrying);
            ok.TickCargo(ErrandRunTuning.CargoSeconds);
            Assert.IsFalse(ok.CargoLate, "the clock stops on delivery");
            Assert.AreEqual(1, ok.Done[g]);
            Assert.AreEqual(ErrandResult.Completed, ok.Evaluate(false, false).Result);
        }

        [Test]
        public void RangoE2HasTwoRankETemplatesPerNewVerbWithRaidClearingTheCamp()
        {
            var lib = RealLibrary();
            foreach (var kind in new[] { ErrandGoalKind.Nest, ErrandGoalKind.Beast, ErrandGoalKind.Raid, ErrandGoalKind.Cargo })
            {
                var templates = lib.Templates.Where(t => t.Goals.Any(g => g.Kind == kind)).ToList();
                int expected = kind == ErrandGoalKind.Beast ? 3 : 2; // the beast: two dire wolves and the bear in its den
                Assert.AreEqual(expected, templates.Count, $"{kind}: {expected} templates");
                Assert.IsTrue(templates.All(t => t.Allows(Rank.E) && !t.Allows(Rank.F)), $"{kind}: rank E only");
            }
            foreach (var t in lib.Templates.Where(t => t.Goals.Any(g => g.Kind == ErrandGoalKind.Raid)))
                Assert.IsTrue(t.Goals.Any(g => g.Kind == ErrandGoalKind.Clear && g.Target == ErrandSpot.Camp), $"{t.Id}: raid also clears the camp");
        }
    }
}
