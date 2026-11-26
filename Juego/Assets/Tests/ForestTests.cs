using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    public class ForestTests
    {
        static readonly (int dx, int dz)[] Dir4 = { (1, 0), (-1, 0), (0, 1), (0, -1) };
        static readonly (int dx, int dz)[] Dir8 =
        {
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1)
        };

        static ErrandLibrary RealLibrary()
        {
            string dir = Path.Combine(Application.dataPath, "Resources", "Encargos");
            var files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.IsNotEmpty(files, "Expected JSON files under Resources/Encargos");
            return ErrandLibrary.Parse(files.Select(File.ReadAllText));
        }

        static int[] FloodFillNoCornerCutting(CaveMap nav)
        {
            int w = nav.Width, h = nav.Height;
            var dist = new int[w * h];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            if (!nav.Walkable(nav.Entrance.X, nav.Entrance.Z)) return dist;

            var queue = new Queue<(int X, int Z)>();
            dist[nav.Entrance.Z * w + nav.Entrance.X] = 0;
            queue.Enqueue(nav.Entrance);

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                int d = dist[cz * w + cx];
                for (int i = 0; i < Dir8.Length; i++)
                {
                    int dx = Dir8[i].dx, dz = Dir8[i].dz;
                    int nx = cx + dx, nz = cz + dz;
                    if (!nav.Walkable(nx, nz)) continue;
                    if (dx != 0 && dz != 0 && (!nav.Walkable(cx + dx, cz) || !nav.Walkable(cx, cz + dz))) continue;
                    int idx = nz * w + nx;
                    if (dist[idx] >= 0) continue;
                    dist[idx] = d + 1;
                    queue.Enqueue((nx, nz));
                }
            }
            return dist;
        }

        static bool IsResourceSpot(ForestSpotKind kind) =>
            kind == ForestSpotKind.Herb || kind == ForestSpotKind.Wood || kind == ForestSpotKind.Stone
            || kind == ForestSpotKind.Fish || kind == ForestSpotKind.Item;

        static bool HasTag(IReadOnlyList<string> tags, string wanted) =>
            tags.Any(t => string.Equals(t, wanted, StringComparison.OrdinalIgnoreCase));

        static void AssertBridgeHasWaterOnBothSides(ForestMap map, ForestSpot spot, string ctx)
        {
            Assert.AreEqual(ForestGround.Bridge, map.At(spot.X, spot.Z), $"{ctx}: Bridge spot must be on Bridge ground");
            int lx = spot.X;
            while (map.At(lx, spot.Z) == ForestGround.Bridge) lx--;
            int rx = spot.X;
            while (map.At(rx, spot.Z) == ForestGround.Bridge) rx++;
            var left = map.At(lx, spot.Z);
            var right = map.At(rx, spot.Z);
            Assert.IsTrue(left == ForestGround.Deep || left == ForestGround.Shallow,
                $"{ctx}: Expected water west of bridge at ({lx},{spot.Z}), got {left}");
            Assert.IsTrue(right == ForestGround.Deep || right == ForestGround.Shallow,
                $"{ctx}: Expected water east of bridge at ({rx},{spot.Z}), got {right}");
        }

        static int CountCombatClearingThicket(ForestMap map)
        {
            int w = map.Nav.Width, h = map.Nav.Height, count = 0;
            var c1 = map.Nav.Chambers[1];
            var c2 = map.Nav.Chambers[2];
            var camp = map.Nav.Chambers[3];
            float r1Sq = c1.Radius * c1.Radius, r2Sq = c2.Radius * c2.Radius, rCampSq = camp.Radius * camp.Radius;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    if (map.Ground[z * w + x] != ForestGround.Thicket) continue;
                    if ((x - c1.X) * (x - c1.X) + (z - c1.Z) * (z - c1.Z) <= r1Sq
                        || (x - c2.X) * (x - c2.X) + (z - c2.Z) * (z - c2.Z) <= r2Sq
                        || (x - camp.X) * (x - camp.X) + (z - camp.Z) * (z - camp.Z) <= rCampSq)
                        count++;
                }
            return count;
        }

        static void AssertRoadReachesNorthBorder(ForestMap map, bool hasBridge, string ctx)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            int sx = map.Nav.Entrance.X, sz = map.Nav.Entrance.Z;
            int northZ = h - ForestTuning.Border - 1;
            bool IsRoadCell(ForestGround g) => g == ForestGround.Path || g == ForestGround.Bridge || (!hasBridge && g == ForestGround.Shallow);

            Assert.IsTrue(IsRoadCell(map.At(sx, sz)), $"{ctx}: Entrance ({sx},{sz}) must be on road");
            var visited = new bool[w * h];
            var queue = new Queue<(int X, int Z)>();
            visited[sz * w + sx] = true;
            queue.Enqueue((sx, sz));
            bool reachedNorth = false;

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                if (cz == northZ && map.At(cx, cz) == ForestGround.Path) reachedNorth = true;
                for (int i = 0; i < Dir4.Length; i++)
                {
                    int nx = cx + Dir4[i].dx, nz = cz + Dir4[i].dz;
                    if (!map.Nav.InBounds(nx, nz)) continue;
                    int idx = nz * w + nx;
                    if (visited[idx] || !IsRoadCell(map.Ground[idx])) continue;
                    visited[idx] = true;
                    queue.Enqueue((nx, nz));
                }
            }

            Assert.IsTrue(reachedNorth, $"{ctx}: 4-neighbour road flood fill from entrance failed to reach north border");
            if (hasBridge)
            {
                foreach (var b in map.SpotsOf(ForestSpotKind.Bridge))
                    Assert.IsTrue(visited[b.Z * w + b.X], $"{ctx}: Bridge spot ({b.X},{b.Z}) must lie on the road");
            }
        }

        static void AssertForestInvariants(ForestMap map, IReadOnlyList<string> provides, int seed, string label)
        {
            string ctx = $"{label} seed={seed}";
            var nav = map.Nav;
            Assert.IsNotNull(nav, ctx);
            Assert.AreEqual(seed, map.Seed, ctx);
            Assert.AreEqual(ForestTuning.Width, nav.Width, ctx);
            Assert.AreEqual(ForestTuning.Height, nav.Height, ctx);
            Assert.AreEqual(ForestTuning.CellSize, nav.CellSize, 1e-5f, ctx);
            Assert.AreEqual((0, 1), nav.EntranceFacing, ctx);

            int w = nav.Width, h = nav.Height;
            int walkable = 0;
            bool hasDeep = false, hasFence = false, hasPathCell = false, hasTrailCell = false;

            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    var g = map.Ground[idx];
                    var cell = nav.Cells[idx];
                    var expectedCell = g == ForestGround.Shallow ? CaveCell.Water
                        : (g == ForestGround.Grass || g == ForestGround.Path || g == ForestGround.Bridge || g == ForestGround.Field || g == ForestGround.Trail || g == ForestGround.Woods)
                            ? CaveCell.Floor
                            : CaveCell.Rock;
                    Assert.AreEqual(expectedCell, cell, $"{ctx}: Nav cell mismatch at ({x},{z}) for {g}");
                    Assert.AreEqual(CaveBiome.Bare, nav.Biomes[idx], ctx);
                    Assert.AreEqual(0f, nav.Heights[idx], 1e-6f, ctx);

                    bool border = x < ForestTuning.Border || x >= w - ForestTuning.Border
                        || z < ForestTuning.Border || z >= h - ForestTuning.Border;
                    if (border)
                    {
                        Assert.IsFalse(nav.Walkable(x, z), $"{ctx}: Border cell ({x},{z}) must be blocked");
                        Assert.AreEqual(ForestGround.Thicket, g, $"{ctx}: Border cell ({x},{z}) must be Thicket");
                    }

                    if (nav.Walkable(x, z)) walkable++;
                    if (g == ForestGround.Deep)
                    {
                        hasDeep = true;
                        Assert.IsFalse(nav.Walkable(x, z), $"{ctx}: Deep cell ({x},{z}) must not be walkable");
                    }
                    if (g == ForestGround.Fence) hasFence = true;
                    if (g == ForestGround.Path) hasPathCell = true;
                    if (g == ForestGround.Trail) hasTrailCell = true;
                }
            }

            Assert.IsTrue(hasTrailCell, $"{ctx}: Expected Trail cells connecting clearings");
            float share = walkable / (float)(w * h);
            Assert.That(share, Is.InRange(ForestTuning.MinWalkableShare, ForestTuning.MaxWalkableShare),
                $"{ctx}: Walkable share {share:P1} outside bounds");

            bool hasClearing = HasTag(provides, "clearing");
            int expectedChambers = hasClearing ? 5 : 4;
            Assert.AreEqual(expectedChambers, nav.Chambers.Count, ctx);
            for (int i = 0; i < nav.Chambers.Count; i++)
            {
                Assert.AreEqual(i, nav.Chambers[i].Id, ctx);
                Assert.AreEqual(-1, nav.Chambers[i].PlanRoom, ctx);
            }
            Assert.AreEqual(DungeonRoomKind.Entrance, nav.Chambers[0].Kind, ctx);
            Assert.AreEqual(DungeonRoomKind.Combat, nav.Chambers[1].Kind, ctx);
            Assert.AreEqual(DungeonRoomKind.Combat, nav.Chambers[2].Kind, ctx);
            Assert.AreEqual(DungeonRoomKind.Combat, nav.Chambers[3].Kind, ctx);
            if (hasClearing) Assert.AreEqual(DungeonRoomKind.Safe, nav.Chambers[4].Kind, ctx);

            Assert.GreaterOrEqual(CountCombatClearingThicket(map), ForestTuning.MinCombatClearingThicket,
                $"{ctx}: Expected at least {ForestTuning.MinCombatClearingThicket} thicket cells inside camp and patrol clearings combined");

            var dist = FloodFillNoCornerCutting(nav);
            int woodsCells = 0, woodsTrunks = 0, standingTrunks = 0;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    var g = map.Ground[z * w + x];
                    if (g == ForestGround.Woods)
                    {
                        woodsCells++;
                        Assert.GreaterOrEqual(dist[z * w + x], 0, $"{ctx}: Woods cell ({x},{z}) unreachable from entrance");
                    }
                    else if (g == ForestGround.Thicket)
                    {
                        int walkable8 = 0, woods8 = 0;
                        for (int d = 0; d < Dir8.Length; d++)
                        {
                            int nx = x + Dir8[d].dx, nz = z + Dir8[d].dz;
                            if (!nav.InBounds(nx, nz)) continue;
                            if (nav.Walkable(nx, nz)) walkable8++;
                            if (map.Ground[nz * w + nx] == ForestGround.Woods) woods8++;
                        }
                        if (walkable8 >= ForestTuning.StandingTrunkMinWalkable8)
                        {
                            standingTrunks++;
                            if (woods8 >= ForestTuning.WoodsTrunkMinWoods8) woodsTrunks++;
                        }
                    }
                }
            Assert.GreaterOrEqual(woodsCells, ForestTuning.MinWoodsCells,
                $"{ctx}: Expected at least {ForestTuning.MinWoodsCells} Woods cells");
            float woodsTrunkShare = woodsTrunks / (float)(woodsCells + woodsTrunks);
            Assert.That(woodsTrunkShare, Is.InRange(ForestTuning.MinWoodsTrunkShare, ForestTuning.MaxWoodsTrunkShare),
                $"{ctx}: Woods trunk share {woodsTrunkShare:P1} outside bounds");
            Assert.GreaterOrEqual(standingTrunks, ForestTuning.MinStandingTrunks,
                $"{ctx}: Expected at least {ForestTuning.MinStandingTrunks} standing trunks in grass or woods");

            var resourceSpots = new List<ForestSpot>();
            foreach (var spot in map.Spots)
            {
                Assert.IsTrue(nav.Walkable(spot.X, spot.Z), $"{ctx}: Spot {spot.Kind} at ({spot.X},{spot.Z}) not walkable");
                Assert.GreaterOrEqual(dist[spot.Z * w + spot.X], 0, $"{ctx}: Spot {spot.Kind} at ({spot.X},{spot.Z}) unreachable");
                if (IsResourceSpot(spot.Kind)) resourceSpots.Add(spot);
            }

            int minResSq = ForestTuning.MinResourceSpacing * ForestTuning.MinResourceSpacing;
            for (int i = 0; i < resourceSpots.Count; i++)
                for (int j = i + 1; j < resourceSpots.Count; j++)
                {
                    int dx = resourceSpots[i].X - resourceSpots[j].X;
                    int dz = resourceSpots[i].Z - resourceSpots[j].Z;
                    Assert.GreaterOrEqual(dx * dx + dz * dz, minResSq,
                        $"{ctx}: Resource spots {resourceSpots[i].Kind} and {resourceSpots[j].Kind} closer than 2 cells");
                }

            var entrances = map.SpotsOf(ForestSpotKind.Entrance);
            var camps = map.SpotsOf(ForestSpotKind.Camp);
            var patrols = map.SpotsOf(ForestSpotKind.Patrol);
            Assert.AreEqual(1, entrances.Count, ctx);
            Assert.AreEqual(1, camps.Count, ctx);
            Assert.AreEqual(2, patrols.Count, ctx);

            var camp = camps[0];
            Assert.GreaterOrEqual(camp.Z, ForestTuning.CampRequiredMinZ, ctx);
            Assert.That(camp.X, Is.InRange(ForestTuning.CampMinX, ForestTuning.CampMaxX), ctx);
            Assert.GreaterOrEqual(dist[camp.Z * w + camp.X], ForestTuning.MinCampDistance, ctx);

            if (HasTag(provides, "path"))
            {
                Assert.IsTrue(hasPathCell, $"{ctx}: Expected Path cells");
                AssertRoadReachesNorthBorder(map, HasTag(provides, "bridge"), ctx);
                int minPathSq = ForestTuning.MinCampPathDistance * ForestTuning.MinCampPathDistance;
                for (int z = 0; z < h; z++)
                    for (int x = 0; x < w; x++)
                        if (map.Ground[z * w + x] == ForestGround.Path)
                            Assert.GreaterOrEqual((x - camp.X) * (x - camp.X) + (z - camp.Z) * (z - camp.Z), minPathSq,
                                $"{ctx}: Camp too close to dirt road at ({x},{z})");
            }

            if (HasTag(provides, "herbs"))
            {
                var herbs = map.SpotsOf(ForestSpotKind.Herb);
                Assert.GreaterOrEqual(herbs.Count, ForestTuning.MinHerbs, ctx);
                Assert.Greater(herbs.Count(s => map.At(s.X, s.Z) == ForestGround.Woods), 0,
                    $"{ctx}: Expected Herb spots to favour Woods");
            }

            if (HasTag(provides, "trees"))
            {
                var woods = map.SpotsOf(ForestSpotKind.Wood);
                Assert.GreaterOrEqual(woods.Count, ForestTuning.MinWood, ctx);
                foreach (var s in woods)
                    Assert.IsTrue(Dir4.Any(d => map.At(s.X + d.dx, s.Z + d.dz) == ForestGround.Thicket),
                        $"{ctx}: Wood spot ({s.X},{s.Z}) does not touch thicket");
            }

            if (HasTag(provides, "rocks"))
            {
                var stones = map.SpotsOf(ForestSpotKind.Stone);
                Assert.GreaterOrEqual(stones.Count, ForestTuning.MinStone, ctx);
                var rockCells = new HashSet<(int, int)>(map.Props.Where(p => p.Kind == ForestPropKind.Rock).Select(p => (p.X, p.Z)));
                foreach (var s in stones)
                    Assert.IsTrue(Dir4.Any(d => !nav.Walkable(s.X + d.dx, s.Z + d.dz) && rockCells.Contains((s.X + d.dx, s.Z + d.dz))),
                        $"{ctx}: Stone spot ({s.X},{s.Z}) missing Rock prop on adjacent blocked cell");
            }

            if (HasTag(provides, "river"))
            {
                Assert.IsTrue(hasDeep, $"{ctx}: Expected Deep water cells on river map");
                var fish = map.SpotsOf(ForestSpotKind.Fish);
                Assert.GreaterOrEqual(fish.Count, ForestTuning.MinFish, ctx);
                foreach (var s in fish)
                    Assert.IsTrue(Dir4.Any(d => map.At(s.X + d.dx, s.Z + d.dz) == ForestGround.Deep),
                        $"{ctx}: Fish spot ({s.X},{s.Z}) does not touch deep water");
            }

            if (HasTag(provides, "bridge"))
            {
                var bridges = map.SpotsOf(ForestSpotKind.Bridge);
                Assert.GreaterOrEqual(bridges.Count, 1, $"{ctx}: Expected at least one Bridge spot");
                foreach (var b in bridges) AssertBridgeHasWaterOnBothSides(map, b, ctx);
            }

            if (HasTag(provides, "farm"))
            {
                Assert.AreEqual(1, map.Props.Count(p => p.Kind == ForestPropKind.House), $"{ctx}: Expected one House prop");
                Assert.GreaterOrEqual(map.SpotsOf(ForestSpotKind.Farm).Count, 1, $"{ctx}: Expected Farm spot");
                Assert.IsTrue(hasFence, $"{ctx}: Expected Fence cells");
                Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.FencePost), $"{ctx}: Expected FencePost props");
            }

            if (hasClearing)
                Assert.GreaterOrEqual(map.SpotsOf(ForestSpotKind.Clearing).Count, 1, $"{ctx}: Expected Clearing spot");

            var items = map.SpotsOf(ForestSpotKind.Item);
            Assert.GreaterOrEqual(items.Count, ForestTuning.MinItems, ctx);
            foreach (var it in items)
                Assert.GreaterOrEqual(dist[it.Z * w + it.X], ForestTuning.MinItemDistance,
                    $"{ctx}: Item spot ({it.X},{it.Z}) closer than {ForestTuning.MinItemDistance} cells to entrance");
        }

        [Test]
        public void AllRealForestRecipesSatisfyInvariantsAcross200Seeds()
        {
            var lib = RealLibrary();
            var forestMaps = lib.Maps.Where(m => string.Equals(m.Biome, "forest", StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.IsNotEmpty(forestMaps, "Expected at least one forest map recipe in errand library");

            foreach (var recipe in forestMaps)
            {
                for (int seed = 0; seed < 200; seed++)
                {
                    var map = ForestGenerator.Generate(recipe.Provides, seed);
                    AssertForestInvariants(map, recipe.Provides, seed, recipe.Id);
                }
            }
        }

        [Test]
        public void BridgeWithoutWaterAddsStreamAndRiverWithoutBridgeUsesFord()
        {
            var bridgeOnlyTags = new[] { "bridge", "unknown_tag_ignored" };
            for (int seed = 0; seed < 20; seed++)
            {
                var map = ForestGenerator.Generate(bridgeOnlyTags, seed);
                AssertForestInvariants(map, bridgeOnlyTags, seed, "bridge_only");
                Assert.IsTrue(map.Ground.Any(g => g == ForestGround.Shallow), $"seed={seed}: Bridge without river/stream must add stream");
            }

            var riverOnlyTags = new[] { "river" };
            for (int seed = 0; seed < 20; seed++)
            {
                var map = ForestGenerator.Generate(riverOnlyTags, seed);
                AssertForestInvariants(map, riverOnlyTags, seed, "river_only");
                Assert.IsTrue(map.Ground.Any(g => g == ForestGround.Shallow), $"seed={seed}: River map must have a shallow ford");
                Assert.AreEqual(0, map.SpotsOf(ForestSpotKind.Bridge).Count, $"seed={seed}: River without bridge tag should have no Bridge spot");
            }

            var roadWaterCombos = new[]
            {
                ("path_river_ford", new[] { "path", "river" }),
                ("path_stream_ford", new[] { "path", "stream" }),
                ("path_river_bridge", new[] { "path", "river", "bridge" })
            };
            foreach (var (name, comboTags) in roadWaterCombos)
                for (int seed = 0; seed < 20; seed++)
                    AssertForestInvariants(ForestGenerator.Generate(comboTags, seed), comboTags, seed, name);
        }

        [Test]
        public void FarmMapsHaveHouseFarmSpotAndFences()
        {
            var farmTags = new[] { "farm", "path" };
            for (int seed = 0; seed < 20; seed++)
            {
                var map = ForestGenerator.Generate(farmTags, seed);
                AssertForestInvariants(map, farmTags, seed, "farm_only");
                var farmSpot = map.SpotsOf(ForestSpotKind.Farm)[0];
                Assert.AreEqual(ForestGround.Field, map.At(farmSpot.X, farmSpot.Z), $"seed={seed}: Farm spot should be inside Field");
            }
        }

        [Test]
        public void DeterminismMatchesEqualSeedsAndDiffersAcrossSeeds()
        {
            var tags = new[] { "river", "stream", "bridge", "path", "farm", "clearing", "trees", "herbs", "rocks" };
            var a = ForestGenerator.Generate(tags, 42);
            var b = ForestGenerator.Generate(tags, 42);
            var c = ForestGenerator.Generate(tags, 43);

            Assert.AreEqual(a.Ground, b.Ground);
            Assert.AreEqual(a.Props.Count, b.Props.Count);
            for (int i = 0; i < a.Props.Count; i++)
            {
                Assert.AreEqual(a.Props[i].Kind, b.Props[i].Kind);
                Assert.AreEqual(a.Props[i].X, b.Props[i].X);
                Assert.AreEqual(a.Props[i].Z, b.Props[i].Z);
                Assert.AreEqual(a.Props[i].Scale, b.Props[i].Scale, 1e-6f);
                Assert.AreEqual(a.Props[i].Turn, b.Props[i].Turn, 1e-6f);
            }
            Assert.AreEqual(a.Spots.Count, b.Spots.Count);
            for (int i = 0; i < a.Spots.Count; i++)
            {
                Assert.AreEqual(a.Spots[i].Kind, b.Spots[i].Kind);
                Assert.AreEqual(a.Spots[i].X, b.Spots[i].X);
                Assert.AreEqual(a.Spots[i].Z, b.Spots[i].Z);
            }

            bool groundDiffers = !a.Ground.SequenceEqual(c.Ground);
            bool spotsDiffer = a.Spots.Count != c.Spots.Count
                || a.Spots.Where((s, i) => s.Kind != c.Spots[i].Kind || s.X != c.Spots[i].X || s.Z != c.Spots[i].Z).Any();
            Assert.IsTrue(groundDiffers || spotsDiffer, "Different seeds should produce different forest maps");
        }
    }
}
