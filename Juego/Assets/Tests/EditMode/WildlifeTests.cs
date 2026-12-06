using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class WildlifeTests
    {
        static readonly string[] ForestTags = { "path", "stream", "bridge", "farm", "clearing", "herbs", "rocks" };
        static readonly string[] MeadowTags = { "path", "stream", "farm", "ruins", "clearing", "herbs", "rocks" };
        static readonly Species[] PreySpecies = { Species.Deer, Species.Boar, Species.Rabbit, Species.WildSheep };
        static readonly Species[] CombatSpecies = { Species.Slime, Species.Goblin, Species.Wolf, Species.HobgoblinChief };

        static NarrativeData LoadStory()
        {
            string path = File.Exists("Assets/Resources/Narrativa.json")
                ? "Assets/Resources/Narrativa.json"
                : Path.Combine(Application.dataPath, "Resources", "Narrativa.json");
            return NarrativeData.Parse(File.ReadAllText(path));
        }

        static (int X, int Z) CampCell(ForestMap map)
        {
            var camps = map.SpotsOf(ForestSpotKind.Camp);
            if (camps.Count > 0) return (camps[0].X, camps[0].Z);
            return (map.Nav.Width / 2, ForestTuning.CampRequiredMinZFor(map.Nav.Height));
        }

        static void AssertValidPlacements(ForestMap map, List<(Species species, int X, int Z)> animals, int entX, int entZ, int campX, int campZ, string ctx)
        {
            int minEntSq = WildlifeTuning.MinEntranceDistance * WildlifeTuning.MinEntranceDistance;
            int minCampSq = WildlifeTuning.MinCampDistance * WildlifeTuning.MinCampDistance;
            var seen = new HashSet<(int X, int Z)>();

            foreach (var (species, x, z) in animals)
            {
                Assert.IsTrue(Enum.IsDefined(typeof(Species), species) && new EnemySpec { Species = species }.IsPrey, $"{ctx}: expected prey species, got {species}");
                Assert.IsTrue(map.Nav.InBounds(x, z), $"{ctx}: ({x},{z}) out of bounds");
                Assert.AreEqual(CaveCell.Floor, map.Nav.Cell(x, z), $"{ctx}: ({x},{z}) must be CaveCell.Floor");

                var ground = map.At(x, z);
                Assert.AreNotEqual(ForestGround.Shallow, ground, $"{ctx}: ({x},{z}) must not be Shallow");
                Assert.AreNotEqual(ForestGround.Deep, ground, $"{ctx}: ({x},{z}) must not be Deep");
                Assert.AreNotEqual(ForestGround.Bridge, ground, $"{ctx}: ({x},{z}) must not be Bridge");
                Assert.AreNotEqual(ForestGround.Building, ground, $"{ctx}: ({x},{z}) must not be Building");
                Assert.AreNotEqual(ForestGround.Fence, ground, $"{ctx}: ({x},{z}) must not be Fence");

                int entSq = (x - entX) * (x - entX) + (z - entZ) * (z - entZ);
                int campSq = (x - campX) * (x - campX) + (z - campZ) * (z - campZ);
                Assert.GreaterOrEqual(entSq, minEntSq, $"{ctx}: ({x},{z}) too close to entrance ({entX},{entZ})");
                Assert.GreaterOrEqual(campSq, minCampSq, $"{ctx}: ({x},{z}) too close to camp ({campX},{campZ})");
                Assert.IsTrue(seen.Add((x, z)), $"{ctx}: duplicate animal cell ({x},{z})");
            }
        }

        [Test]
        public void PlaceIsDeterministicForSameSeed()
        {
            var forest = ForestGenerator.Generate(ForestTags, 17);
            var (entX, entZ) = forest.Nav.Entrance;
            var (campX, campZ) = CampCell(forest);

            var first = Wildlife.Place(forest, entX, entZ, campX, campZ, new Random(123));
            var second = Wildlife.Place(forest, entX, entZ, campX, campZ, new Random(123));

            Assert.IsNotEmpty(first);
            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void PlaceRespectsWalkabilityNonWaterDistancesAndBiomes()
        {
            bool sawForestBoar = false;
            bool sawMeadowSheep = false;

            for (int seed = 0; seed < 12; seed++)
            {
                var forest = ForestGenerator.Generate(ForestTags, seed);
                Assert.IsFalse(forest.Nav.Relief);
                var (fEntX, fEntZ) = forest.Nav.Entrance;
                var (fCampX, fCampZ) = CampCell(forest);
                var forestAnimals = Wildlife.Place(forest, fEntX, fEntZ, fCampX, fCampZ, new Random(100 + seed));
                Assert.IsNotEmpty(forestAnimals, $"forest seed={seed}");
                AssertValidPlacements(forest, forestAnimals, fEntX, fEntZ, fCampX, fCampZ, $"forest seed={seed}");
                Assert.IsFalse(forestAnimals.Any(a => a.species == Species.WildSheep), $"forest seed={seed}: no WildSheep");
                if (forestAnimals.Any(a => a.species == Species.Boar)) sawForestBoar = true;

                var meadow = MeadowGenerator.Generate(MeadowTags, seed, out bool valid, out _);
                Assert.IsTrue(valid, $"meadow seed={seed}");
                Assert.IsTrue(meadow.Nav.Relief);
                var (mEntX, mEntZ) = meadow.Nav.Entrance;
                var (mCampX, mCampZ) = CampCell(meadow);
                var meadowAnimals = Wildlife.Place(meadow, mEntX, mEntZ, mCampX, mCampZ, new Random(200 + seed));
                Assert.IsNotEmpty(meadowAnimals, $"meadow seed={seed}");
                AssertValidPlacements(meadow, meadowAnimals, mEntX, mEntZ, mCampX, mCampZ, $"meadow seed={seed}");
                Assert.IsFalse(meadowAnimals.Any(a => a.species == Species.Boar), $"meadow seed={seed}: no Boar");
                if (meadowAnimals.Any(a => a.species == Species.WildSheep)) sawMeadowSheep = true;
            }

            Assert.IsTrue(sawForestBoar, "Expected at least one Boar across sampled forest maps");
            Assert.IsTrue(sawMeadowSheep, "Expected at least one WildSheep across sampled meadow maps");
        }

        [Test]
        public void RabbitsPreferTallGrassCellsWhenNearby()
        {
            const int size = 50;
            int total = size * size;
            var cells = new CaveCell[total];
            var ground = new ForestGround[total];
            for (int i = 0; i < total; i++)
            {
                cells[i] = CaveCell.Floor;
                ground[i] = ForestGround.Grass;
            }
            // Place TallGrass only in a patch well away from entrance (0,0) and camp (0,0).
            for (int z = 25; z <= 35; z++)
                for (int x = 25; x <= 35; x++)
                    ground[z * size + x] = ForestGround.TallGrass;

            var nav = new CaveMap
            {
                Width = size,
                Height = size,
                Cells = cells,
                Biomes = new CaveBiome[total],
                ChamberGrid = new int[total],
                Heights = new float[total],
                SeeOver = new bool[total],
                Entrance = (0, 0),
                Relief = true,
            };
            var map = new ForestMap { Nav = nav, Ground = ground };

            int rabbitCount = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var placed = Wildlife.Place(map, 0, 0, 0, 0, new Random(seed));
                foreach (var (species, x, z) in placed)
                {
                    if (species != Species.Rabbit) continue;
                    rabbitCount++;
                    Assert.AreEqual(ForestGround.TallGrass, map.At(x, z), $"Rabbit at ({x},{z}) should prefer TallGrass when available");
                }
            }
            Assert.Greater(rabbitCount, 0);
        }

        [Test]
        public void YieldReturnsExpectedResourcesAndThrowsForNonWildlife()
        {
            Assert.AreEqual((WildlifeTuning.HideId, WildlifeTuning.DeerYield), Wildlife.Yield(Species.Deer));
            Assert.AreEqual((WildlifeTuning.HideId, WildlifeTuning.BoarYield), Wildlife.Yield(Species.Boar));
            Assert.AreEqual((WildlifeTuning.HideId, WildlifeTuning.RabbitYield), Wildlife.Yield(Species.Rabbit));
            Assert.AreEqual((WildlifeTuning.WoolId, WildlifeTuning.WildSheepYield), Wildlife.Yield(Species.WildSheep));

            foreach (var s in CombatSpecies)
                Assert.Throws<ArgumentOutOfRangeException>(() => Wildlife.Yield(s));
        }

        [Test]
        public void WildlifeSpeciesFlagsSensesGeneratorAndScarsAreConsistent()
        {
            foreach (var s in PreySpecies)
            {
                var spec = EnemyGenerator.Generate(s, 42);
                Assert.IsTrue(spec.IsPrey, s.ToString());
                Assert.AreEqual(s == Species.Boar, spec.FightsWhenHurt, s.ToString());
                Assert.AreEqual(Element.None, spec.Element, s.ToString());
                Assert.AreEqual(EnemyTrait.None, spec.Trait, s.ToString());
                Assert.AreEqual(EliteKind.None, spec.Elite, s.ToString());
                Assert.IsTrue(spec.Allowed, s.ToString());
                Assert.Throws<ArgumentException>(() => EnemyGenerator.Elite(s, EliteKind.Swift, 42));
                Assert.IsFalse(new EnemySpec { Species = s, Element = Element.Fire }.Allowed, s.ToString());
                Assert.IsFalse(new EnemySpec { Species = s, Trait = EnemyTrait.Cowardly }.Allowed, s.ToString());
                Assert.AreEqual(AlarmCall.None, SenseCatalog.Of(s).CallsOthers, s.ToString());
                Assert.Greater(EnemyPericia.Roll(spec), 0, s.ToString());
            }

            Assert.IsFalse(new EnemySpec { Species = Species.Wolf }.IsPrey);
            Assert.IsFalse(new EnemySpec { Species = Species.Wolf }.FightsWhenHurt);
            Assert.AreEqual(ScarSource.Beast, ScarRules.SourceFor(new EnemySpec { Species = Species.Boar }));
        }

        [Test]
        public void AddPickupAddsLoosePickupWithNoGoalIndex()
        {
            var map = ForestGenerator.Generate(ForestTags, 5);
            var errand = new Errand
            {
                Biome = ErrandBoardTuning.ForestBiome,
                Goals = new[]
                {
                    new ErrandGoal { Kind = ErrandGoalKind.Clear, Spot = ErrandSpot.Patrol, Count = 1 },
                },
            };
            var run = new ErrandRun(errand, map, 5);
            int initialCount = run.Pickups.Count;

            int index = run.AddPickup("cuero", 2, (20, 20));
            Assert.AreEqual(initialCount, index);
            Assert.AreEqual(initialCount + 1, run.Pickups.Count);

            var pickup = run.Pickups[index];
            Assert.AreEqual("cuero", pickup.ItemId);
            Assert.AreEqual(2, pickup.Units);
            Assert.AreEqual((20, 20), pickup.Position);
            Assert.AreEqual(ErrandRunTuning.NoGoalIndex, pickup.GoalIndex);
            Assert.IsFalse(pickup.Taken);

            Assert.IsTrue(run.Take(index));
            Assert.IsTrue(run.Pickups[index].Taken);
            Assert.AreEqual(0, run.Done[0]);
            var gathered = run.GatheredUnits();
            Assert.AreEqual(2, gathered["cuero"]);
        }

        [Test]
        public void ResourcesAndRecipesIncludeHideAndWool()
        {
            var story = LoadStory();
            var cuero = story.FindResource("cuero");
            var lana = story.FindResource("lana");

            Assert.IsNotNull(cuero);
            Assert.AreEqual(Rarity.Common, cuero.Rarity);
            Assert.AreEqual(12, cuero.Price);
            Assert.AreEqual(GatherJob.Skinner, GatheringRules.JobForResource("cuero"));

            Assert.IsNotNull(lana);
            Assert.AreEqual(Rarity.Common, lana.Rarity);
            Assert.AreEqual(7, lana.Price);
            Assert.AreEqual(GatherJob.Skinner, GatheringRules.JobForResource("lana"));

            var wolfRecipe = Guild.ArmourRecipes.Single(r => r.Job == MainJob.Tanner && r.Rarity == Rarity.Common && r.Uses("piel_lobo"));
            var hideRecipe = Guild.ArmourRecipes.SingleOrDefault(r => r.Job == MainJob.Tanner && r.Rarity == Rarity.Common && r.Uses("cuero"));
            Assert.IsNotNull(hideRecipe);
            foreach (var slot in ArmouryTuning.BuyOrder)
                // Plain hide is cheaper than a wolf pelt, so a piece takes more of it: never less material worth than the pelt piece.
                Assert.GreaterOrEqual(cuero.Price * hideRecipe.Inputs(slot).Single().units,
                    story.FindResource("piel_lobo").Price * wolfRecipe.Inputs(slot).Single().units, slot.ToString());

            var flaxRecipe = Guild.ArmourRecipes.Single(r => r.Job == MainJob.Tailor && r.Rarity == Rarity.Common && r.Uses(Guild.FlaxId));
            var woolRecipe = Guild.ArmourRecipes.SingleOrDefault(r => r.Job == MainJob.Tailor && r.Rarity == Rarity.Common && r.Uses("lana"));
            Assert.IsNotNull(woolRecipe);
            foreach (var slot in ArmouryTuning.BuyOrder)
                Assert.AreEqual(flaxRecipe.Inputs(slot).Single().units, woolRecipe.Inputs(slot).Single().units, slot.ToString());
        }

        [Test]
        public void PlaceWithRequiredYieldGuaranteesGameGoalSupplyWithoutChangingDefault()
        {
            var forest = ForestGenerator.Generate(ForestTags, 11);
            var (fEntX, fEntZ) = forest.Nav.Entrance;
            var (fCampX, fCampZ) = CampCell(forest);

            CollectionAssert.AreEqual(
                Wildlife.Place(forest, fEntX, fEntZ, fCampX, fCampZ, new Random(77)),
                Wildlife.Place(forest, fEntX, fEntZ, fCampX, fCampZ, new Random(77), null, 0));

            for (int seed = 0; seed < 10; seed++)
            {
                var hidePlaced = Wildlife.Place(forest, fEntX, fEntZ, fCampX, fCampZ, new Random(seed), WildlifeTuning.HideId, 12);
                AssertValidPlacements(forest, hidePlaced, fEntX, fEntZ, fCampX, fCampZ, $"hide forest seed={seed}");
                int hideSum = hidePlaced.Where(p => Wildlife.Yield(p.species).itemId == WildlifeTuning.HideId).Sum(p => Wildlife.Yield(p.species).units);
                Assert.GreaterOrEqual(hideSum, 12, $"hide sum below target on forest seed={seed}");

                var meadow = MeadowGenerator.Generate(MeadowTags, seed, out bool valid, out _);
                Assert.IsTrue(valid);
                var (mEntX, mEntZ) = meadow.Nav.Entrance;
                var (mCampX, mCampZ) = CampCell(meadow);
                var woolPlaced = Wildlife.Place(meadow, mEntX, mEntZ, mCampX, mCampZ, new Random(seed), WildlifeTuning.WoolId, 11);
                AssertValidPlacements(meadow, woolPlaced, mEntX, mEntZ, mCampX, mCampZ, $"wool meadow seed={seed}");
                int woolSum = woolPlaced.Where(p => Wildlife.Yield(p.species).itemId == WildlifeTuning.WoolId).Sum(p => Wildlife.Yield(p.species).units);
                Assert.GreaterOrEqual(woolSum, 11, $"wool sum below target on meadow seed={seed}");
            }
        }
    }
}
