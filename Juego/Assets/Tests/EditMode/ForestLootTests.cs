using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    // Base loot on forest and meadow outing maps: deterministic, inside its caps, on valid cells, and it never changes the map.
    public class ForestLootTests
    {
        const int SeedsPerForestMap = 20, SeedsPerMeadowMap = 4;

        static ErrandLibrary RealLibrary()
        {
            string dir = Path.Combine(Application.dataPath, "Resources", "Encargos");
            var files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            return ErrandLibrary.Parse(files.Select(File.ReadAllText));
        }

        static NarrativeData RealStory() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        // The map ids of biblioteca.json (forest) and the meadow maps of the library.
        static List<ErrandMap> MapsOf(string biome)
        {
            var lib = RealLibrary();
            if (biome == ErrandBoardTuning.ForestBiome)
            {
                var ids = File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Encargos", "biblioteca.json"));
                return lib.Maps.Where(m => string.Equals(m.Biome, biome, StringComparison.OrdinalIgnoreCase) && ids.Contains($"\"{m.Id}\"")).ToList();
            }
            return lib.Maps.Where(m => string.Equals(m.Biome, biome, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        static ForestMap Generate(string biome, IReadOnlyList<string> provides, int seed) =>
            biome == ErrandBoardTuning.MeadowBiome ? MeadowGenerator.Generate(provides, seed) : ForestGenerator.Generate(provides, seed);

        static string Snapshot(ForestMap map)
        {
            var sb = new StringBuilder();
            sb.Append(map.Nav.Width).Append('x').Append(map.Nav.Height).Append('|');
            foreach (var g in map.Ground) sb.Append((char)('A' + (int)g));
            sb.Append('|');
            foreach (var c in map.Nav.Cells) sb.Append((char)('a' + (int)c));
            foreach (var p in map.Props) sb.Append($"|{p.Kind},{p.X},{p.Z},{p.Width},{p.Depth},{p.Turn},{p.Scale}");
            foreach (var s in map.Spots) sb.Append($"|{s.Kind},{s.X},{s.Z}");
            return sb.ToString();
        }

        static string Describe(List<LootNode> nodes) =>
            string.Join(";", nodes.Select(n => $"{n.Kind}@{n.X},{n.Z}:{n.Copper}:{string.Join(",", n.Contents.Select(c => $"{c.ItemId}x{c.Units}"))}"));

        [Test]
        public void PlaceIsDeterministicAndLeavesTheMapIdentical()
        {
            var story = RealStory();
            foreach (var biome in new[] { ErrandBoardTuning.ForestBiome, ErrandBoardTuning.MeadowBiome })
            {
                var def = MapsOf(biome)[0];
                var map = Generate(biome, def.Provides, 4242);
                string before = Snapshot(map);
                var a = ForestLoot.Place(map, Rank.F, 99, story);
                var b = ForestLoot.Place(map, Rank.F, 99, story);
                Assert.AreEqual(Describe(a), Describe(b), $"{biome}: same seed, same loot");
                Assert.AreNotEqual(Describe(a), Describe(ForestLoot.Place(map, Rank.F, 100, story)), $"{biome}: another seed moves the loot");
                Assert.AreEqual(before, Snapshot(map), $"{biome}: Place must not change the map");
                Assert.AreEqual(before, Snapshot(Generate(biome, def.Provides, 4242)), $"{biome}: the generator must give the same map as before");
            }
        }

        [Test]
        public void CountsStayInsideTheCapsAndNodesSitOnValidCells_Forest() =>
            CheckBiome(ErrandBoardTuning.ForestBiome, SeedsPerForestMap, ForestTuning.ForestMinSize, ForestTuning.ForestMaxSize,
                s => ForestGenerator.SizeOverride = s);

        [Test]
        public void CountsStayInsideTheCapsAndNodesSitOnValidCells_Meadow() =>
            CheckBiome(ErrandBoardTuning.MeadowBiome, SeedsPerMeadowMap, MeadowTuning.MeadowMinSize, MeadowTuning.MeadowMaxSize,
                s => MeadowGenerator.SizeOverride = s);

        static void CheckBiome(string biome, int seeds, int minSize, int maxSize, Action<(int, int)?> setSize)
        {
            var story = RealStory();
            var maps = MapsOf(biome);
            Assert.IsNotEmpty(maps, biome);
            var averages = new Dictionary<int, double>();
            try
            {
                foreach (int size in new[] { minSize, maxSize })
                {
                    setSize((size, size));
                    int total = 0, runs = 0;
                    foreach (var def in maps)
                        for (int s = 0; s < seeds; s++)
                        {
                            int seed = 1000 + s * 37;
                            var map = Generate(biome, def.Provides, seed);
                            var nodes = ForestLoot.Place(map, Rank.E, seed, story);
                            CheckNodes(map, nodes, story, $"{biome} {def.Id} {size} seed {seed}");
                            total += nodes.Count(n => n.Kind == LootNodeKind.Ground);
                            runs++;
                        }
                    averages[size] = (double)total / runs;
                }
            }
            finally
            {
                setSize(null);
            }
            Assert.GreaterOrEqual(averages[maxSize], averages[minSize], $"{biome}: a bigger map must not hold less loose loot");
        }

        static void CheckNodes(ForestMap map, List<LootNode> nodes, NarrativeData story, string ctx)
        {
            int ground = nodes.Count(n => n.Kind == LootNodeKind.Ground);
            int containers = nodes.Count(n => n.Kind == LootNodeKind.Crate || n.Kind == LootNodeKind.Barrel);
            int chests = nodes.Count(n => n.Kind == LootNodeKind.Chest);
            Assert.That(ground, Is.InRange(ForestLootTuning.GroundMin, ForestLootTuning.GroundMax), $"{ctx}: ground loot");
            Assert.That(containers, Is.InRange(ForestLootTuning.ContainerMin, ForestLootTuning.ContainerMax), $"{ctx}: crates and barrels");
            Assert.That(chests, Is.InRange(0, ForestLootTuning.ChestMax), $"{ctx}: chests");

            var (ex, ez) = ForestLoot.Entrance(map);
            var valid = ForestLoot.ValidCells(map, ex, ez, out _);
            var spotCells = new HashSet<(int, int)>(map.Spots.Select(s => (s.X, s.Z)));
            var cells = new HashSet<(int, int)>();
            foreach (var n in nodes)
            {
                string at = $"{ctx}: {n.Kind} at {n.X},{n.Z}";
                Assert.IsTrue(valid[n.Z * map.Nav.Width + n.X], $"{at} must be on a walkable, reachable, dry cell off props and spots");
                Assert.IsFalse(spotCells.Contains((n.X, n.Z)), at);
                Assert.IsTrue(cells.Add((n.X, n.Z)), $"{at}: two nodes on one cell");
                foreach (var (id, units) in n.Contents)
                {
                    Assert.Greater(units, 0, at);
                    var res = story.FindResource(id);
                    Assert.IsNotNull(res, $"{at}: {id} must be a Story resource (never a weapon)");
                    if (id == ForestLootTuning.AppleId && n.Kind == LootNodeKind.Ground)
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Tree && Math.Abs(p.X - n.X) <= 1 && Math.Abs(p.Z - n.Z) <= 1),
                            $"{at}: an apple lies next to a broadleaf tree (never a pine)");
                    if (ForestLoot.IsVegetable(id) && n.Kind == LootNodeKind.Ground)
                        Assert.IsTrue(NextToField(map, n.X, n.Z), $"{at}: vegetables only by a field");
                }
                if (n.Kind == LootNodeKind.Ground)
                    Assert.IsTrue(n.Copper > 0 ^ n.Contents.Count > 0, $"{at}: loose loot is either coins or one item");
                if (n.Kind == LootNodeKind.Chest)
                    Assert.Greater(n.Copper, 0, $"{at}: a chest always holds some copper");
            }
        }

        static bool NextToField(ForestMap map, int x, int z)
        {
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                    if (map.At(x + dx, z + dz) == ForestGround.Field) return true;
            return false;
        }

        [Test]
        public void EveryItemPlaceCanEmitIsAStoryResourceWithARarity()
        {
            var story = RealStory();
            foreach (var id in ForestLoot.ItemIds().Distinct())
            {
                var res = story.FindResource(id);
                Assert.IsNotNull(res, id);
                Assert.That((int)res.Rarity, Is.InRange(0, 1), $"{id}: base loot is common or uncommon");
                // hierbas is an older resource that dungeons and events already use; only the new ones must stay out of them.
                if (id != ErrandBoardTuning.HerbsResourceId)
                    Assert.IsTrue(res.Trivial, $"{id}: base loot stays out of dungeon chests and events");
            }
            foreach (var id in new[] { ForestLootTuning.AppleId, ForestLootTuning.CarrotId, ForestLootTuning.CabbageId, ForestLootTuning.PotatoId })
            {
                var food = Consumables.Find(id);
                Assert.IsNotNull(food, $"{id} is edible");
                Assert.AreEqual(ConsumableKind.Food, food.Kind, id);
                Assert.Greater(food.Hunger, 0, id);
            }
        }

        [Test]
        public void OpenLootGivesItsContentsOnceAndCopperGoesToLootCopper()
        {
            var story = RealStory();
            var def = MapsOf(ErrandBoardTuning.ForestBiome)[0];
            var map = ForestGenerator.Generate(def.Provides, 777);
            var errand = new Errand
            {
                Rank = Rank.F, Biome = "forest",
                Goals = new List<ErrandGoal> { new ErrandGoal { Kind = ErrandGoalKind.Bring, ItemId = ForestLootTuning.HerbId, Count = 99 } },
            };
            var run = new ErrandRun(errand, map, 31);
            Assert.IsEmpty(run.Loot, "no loot until PlaceLoot");
            var placed = run.PlaceLoot(story);
            Assert.IsNotEmpty(placed);
            var expected = ForestLoot.Place(map, Rank.F, 31, story);
            expected.AddRange(WolfDens.StashLoot(map));
            Assert.AreEqual(Describe(placed.ToList()), Describe(expected), "the run spreads its loot from its own seed, plus the wolf den's leftovers");

            int item = placed.ToList().FindIndex(n => n.Contents.Count > 0);
            int coins = placed.ToList().FindIndex(n => n.Copper > 0);
            Assert.GreaterOrEqual(item, 0);
            Assert.GreaterOrEqual(coins, 0);

            var (id, units) = placed[item].Contents[0];
            int copperInItem = placed[item].Copper;
            var opened = run.OpenLoot(item);
            Assert.AreSame(placed[item], opened);
            Assert.IsTrue(opened.Opened);
            Assert.GreaterOrEqual(run.GatheredUnits()[id], units, "the contents add to the gathered items");
            Assert.IsNull(run.OpenLoot(item), "a node gives its contents once");
            Assert.AreEqual(copperInItem, run.LootCopper);

            int before = run.LootCopper;
            if (!placed[coins].Opened) run.OpenLoot(coins);
            Assert.AreEqual(before + (coins == item ? 0 : placed[coins].Copper), run.LootCopper, "copper goes to LootCopper");
            Assert.IsNull(run.OpenLoot(-1));
            Assert.IsNull(run.OpenLoot(placed.Count));

            for (int i = 0; i < placed.Count; i++) run.OpenLoot(i);
            Assert.AreEqual(0, run.Done[0], "loot herbs never count toward a Bring goal");
        }

        [Test]
        public void LootCarriedInThePackLeavesTheGatheredItems()
        {
            var story = RealStory();
            var map = ForestGenerator.Generate(MapsOf(ErrandBoardTuning.ForestBiome)[0].Provides, 777);
            var run = new ErrandRun(new Errand { Rank = Rank.F, Biome = "forest", Goals = new List<ErrandGoal>() }, map, 31);
            var placed = run.PlaceLoot(story);
            int item = placed.ToList().FindIndex(n => n.Contents.Count > 0);
            var (id, units) = placed[item].Contents[0];
            run.OpenLoot(item);
            int gathered = run.GatheredUnits()[id];

            run.CarryLoot(id, units - 1);
            Assert.AreEqual(gathered - (units - 1), run.GatheredUnits()[id], "what went into the pack is not handed over again");
            run.CarryLoot(id, units + 50);
            Assert.IsFalse(run.GatheredUnits().ContainsKey(id), "never below zero");
        }

        [Test]
        public void SettleErrandSplitsLootCopperAmongTheSurvivors()
        {
            Guild NewGuild(out Adventurer a, out Adventurer b)
            {
                var g = new Guild { Copper = 500, Story = RealStory() };
                a = new Adventurer("Bram", Rank.F) { Class = AdventurerClass.Warrior };
                b = new Adventurer("Lira", Rank.F) { Class = AdventurerClass.Marksman };
                g.Adventurers.AddRange(new[] { a, b });
                return g;
            }
            var outcome = new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0, Pay = 100 };
            var none = new Dictionary<string, int>();

            var plain = NewGuild(out var pa, out var pb);
            plain.SettleErrand(new[] { pa, pb }, new Mission("Patrulla", Rank.F, false, 100), outcome, Array.Empty<Adventurer>(), none, null, new Random(5));
            var looted = NewGuild(out var la, out var lb);
            looted.SettleErrand(new[] { la, lb }, new Mission("Patrulla", Rank.F, false, 100), outcome, Array.Empty<Adventurer>(), none, null, new Random(5), lootCopper: 7);

            Assert.AreEqual(7, la.Copper + lb.Copper - pa.Copper - pb.Copper, "the found copper is split on top of the pay");
            Assert.AreEqual(plain.Copper, looted.Copper, "the guild's till does not pay for it");

            var bossAlone = new Guild { Copper = 500, Story = RealStory() };
            var baseline = new Guild { Copper = 500, Story = RealStory() };
            baseline.SettleErrand(Array.Empty<Adventurer>(), new Mission("Patrulla", Rank.F, false, 100), outcome, Array.Empty<Adventurer>(), none, null, new Random(5));
            bossAlone.SettleErrand(Array.Empty<Adventurer>(), new Mission("Patrulla", Rank.F, false, 100), outcome, Array.Empty<Adventurer>(), none, null, new Random(5), lootCopper: 7);
            // Changed 2026-12-07 (author): what the Boss picks up lands in the purse his Tab inventory shows, not in the till.
            Assert.AreEqual(baseline.Copper, bossAlone.Copper, "the till does not get it");
            Assert.AreEqual(baseline.BossCopper + 7, bossAlone.BossCopper, "the Boss alone keeps it in his own purse");
        }
    }
}
