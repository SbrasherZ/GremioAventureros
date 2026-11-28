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
                Assert.IsTrue(map.FarmSite.HasValue, $"{ctx}: Expected FarmSite to be set");
                Assert.GreaterOrEqual(map.Props.Count(p => SiteCatalog.IsBuildingProp(p.Kind)), 1, $"{ctx}: Expected building props on farm map");
                var farmSpots = map.SpotsOf(ForestSpotKind.Farm);
                Assert.GreaterOrEqual(farmSpots.Count, 1, $"{ctx}: Expected Farm spot");
                Assert.AreEqual(ForestGround.Field, map.At(farmSpots[0].X, farmSpots[0].Z), $"{ctx}: Farm spot must lie inside a Field cell");
                Assert.IsTrue(hasFence, $"{ctx}: Expected Fence cells");
                Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.FencePost), $"{ctx}: Expected FencePost props");
            }

            Assert.IsTrue(map.LairSite.HasValue, $"{ctx}: Expected LairSite to be set");
            if (HasTag(provides, "fort"))
                Assert.AreEqual(LairSiteKind.StoneFort, map.LairSite.Value, $"{ctx}: Tag 'fort' must force StoneFort");
            AssertBuildingPropsMatchGrid(map, ForestTuning.Border, dist, ctx);
            Assert.AreEqual(nav.CoreChamberId, nav.ChamberAt(camp.X, camp.Z), $"{ctx}: Camp spot must lie inside camp chamber");
            Assert.GreaterOrEqual(SiteCatalog.CountOpenCampCells(map), SiteTuning.MinLairOpenInteriorCells,
                $"{ctx}: Not enough open camp cells inside stronghold ({map.LairSite})");
            Assert.IsTrue(SiteCatalog.HasAtLeastTwoWaysIntoLair(map, camp.X, camp.Z),
                $"{ctx}: Stronghold {map.LairSite} must have at least two ways in");
            foreach (var p in map.Props)
                if (SiteCatalog.IsWalkableLairProp(p.Kind) || SiteCatalog.IsWalkableClearingProp(p.Kind))
                {
                    Assert.IsTrue(nav.Walkable(p.X, p.Z), $"{ctx}: Walkable site prop {p.Kind} at ({p.X},{p.Z}) must stay walkable");
                    Assert.IsFalse(nav.BlocksSight(p.X, p.Z), $"{ctx}: Walkable site prop {p.Kind} must not block sight");
                }

            if (hasClearing)
            {
                Assert.IsTrue(map.ClearingSite.HasValue, $"{ctx}: Expected ClearingSite to be set");
                Assert.GreaterOrEqual(map.SpotsOf(ForestSpotKind.Clearing).Count, 1, $"{ctx}: Expected Clearing spot");
            }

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

        // Author, 2026-11-28: a bridge ended two cells from the fort's wall, and a tree could be felled from its deck.
        [Test]
        public void SitesAndTreesKeepOffRoadsAndBridgesLeadOnAcross150Seeds()
        {
            var lib = RealLibrary();
            var forestMaps = lib.Maps.Where(m => string.Equals(m.Biome, "forest", StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.IsNotEmpty(forestMaps);
            bool IsRoad(ForestGround g) => g == ForestGround.Path || g == ForestGround.Trail || g == ForestGround.Bridge;
            int bridgesSeen = 0;

            foreach (var recipe in forestMaps)
                for (int seed = 0; seed < 150; seed++)
                {
                    var map = ForestGenerator.Generate(recipe.Provides, seed);
                    string ctx = $"{recipe.Id} seed={seed}";
                    foreach (var prop in map.Props)
                    {
                        if (SiteCatalog.IsBuildingProp(prop.Kind))
                        {
                            SiteCatalog.PropBounds(prop, out int minX, out int maxX, out int minZ, out int maxZ);
                            for (int z = minZ; z <= maxZ; z++)
                                for (int x = minX; x <= maxX; x++)
                                    if (IsRoad(map.At(x, z))) Assert.Fail($"{ctx}: {prop.Kind} stands on a road cell ({x},{z})"); // no Assert with a built message in hot loops: too slow in Unity
                        }
                        if (!FellingRules.IsFellable(prop)) continue;
                        if (IsRoad(map.At(prop.X, prop.Z))) Assert.Fail($"{ctx}: tree on a road cell ({prop.X},{prop.Z})");
                        int c = ForestTuning.BridgeTreeClearance;
                        for (int dz = -c; dz <= c; dz++)
                            for (int dx = -c; dx <= c; dx++)
                                if (map.At(prop.X + dx, prop.Z + dz) == ForestGround.Bridge) Assert.Fail($"{ctx}: tree at ({prop.X},{prop.Z}) within felling reach of a bridge");
                    }

                    var bridges = map.SpotsOf(ForestSpotKind.Bridge);
                    if (bridges.Count == 0) continue;
                    bridgesSeen += bridges.Count;
                    Assert.IsTrue(ForestGenerator.BridgeEndsClear(map), $"{ctx}: a wall, fence or cliff right off a bridge end");
                    var dry = ForestGenerator.DryFlow(map); // from the entrance, the water closed
                    var camp = map.SpotsOf(ForestSpotKind.Camp)[0];
                    Assert.GreaterOrEqual(dry.DistanceAt(camp.X, camp.Z), 0, $"{ctx}: the lair is reached only by wading");
                    foreach (var b in bridges)
                        for (int dir = -1; dir <= 1; dir += 2)
                        {
                            int z = b.Z;
                            while (map.At(b.X, z) == ForestGround.Bridge) z += dir;
                            Assert.GreaterOrEqual(dry.DistanceAt(b.X, z), 0, $"{ctx}: bridge end ({b.X},{z}) is cut off from the entrance");
                        }
                }
            Assert.Greater(bridgesSeen, 0, "no recipe with a bridge was checked");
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

        static void AssertBuildingPropsMatchGrid(ForestMap map, int border, int[] dist, string ctx)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height;
            var covered = new HashSet<(int X, int Z)>();
            int buildingProps = 0;

            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                if (!SiteCatalog.IsBuildingProp(p.Kind)) continue;
                buildingProps++;

                Assert.GreaterOrEqual(p.Width, 1, $"{ctx}: Building prop {p.Kind} must have positive Width");
                Assert.GreaterOrEqual(p.Depth, 1, $"{ctx}: Building prop {p.Kind} must have positive Depth");
                SiteCatalog.PropBounds(p, out int minX, out int maxX, out int minZ, out int maxZ);
                Assert.AreEqual(p.Width, maxX - minX + 1, $"{ctx}: Width mismatch for {p.Kind}");
                Assert.AreEqual(p.Depth, maxZ - minZ + 1, $"{ctx}: Depth mismatch for {p.Kind}");
                Assert.GreaterOrEqual(minX, border, $"{ctx}: Building {p.Kind} clips west border");
                Assert.Less(maxX, w - border, $"{ctx}: Building {p.Kind} clips east border");
                Assert.GreaterOrEqual(minZ, border, $"{ctx}: Building {p.Kind} clips south border");
                Assert.Less(maxZ, h - border, $"{ctx}: Building {p.Kind} clips north border");

                for (int z = minZ; z <= maxZ; z++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        Assert.AreEqual(ForestGround.Building, map.At(x, z),
                            $"{ctx}: Building {p.Kind} cell ({x},{z}) is {map.At(x, z)}, expected Building");
                        Assert.IsFalse(nav.Walkable(x, z), $"{ctx}: Building {p.Kind} cell ({x},{z}) must not be walkable");
                        Assert.IsTrue(nav.BlocksSight(x, z), $"{ctx}: Building {p.Kind} cell ({x},{z}) must block sight");
                        Assert.IsTrue(covered.Add((x, z)), $"{ctx}: Overlapping building prop cell ({x},{z})");
                    }

                if (SiteCatalog.HasDoor(p.Kind))
                {
                    var door = SiteCatalog.DoorCell(p);
                    Assert.IsTrue(nav.Walkable(door.X, door.Z), $"{ctx}: Door of {p.Kind} at ({door.X},{door.Z}) is not walkable");
                    if (dist != null)
                        Assert.GreaterOrEqual(dist[door.Z * w + door.X], 0, $"{ctx}: Door of {p.Kind} at ({door.X},{door.Z}) is unreachable");
                }
            }

            Assert.Greater(buildingProps, 0, $"{ctx}: Expected at least one building prop");
            Assert.AreEqual(CountBuildingCells(map), covered.Count, $"{ctx}: Every Building cell must belong to a building prop");
        }

        static int CountBuildingCells(ForestMap map)
        {
            int count = 0;
            for (int i = 0; i < map.Ground.Length; i++)
                if (map.Ground[i] == ForestGround.Building) count++;
            return count;
        }

        static int CountFarmBuildingCells(ForestMap map)
        {
            int count = 0;
            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                if (SiteCatalog.IsFarmBuildingProp(p.Kind, p.Charred))
                    count += p.Width * p.Depth;
            }
            return count;
        }

        [Test]
        public void AllFarmSitesAppearInForestOver100SeedsAndKeepAllSiteGuarantees()
        {
            const int seedCount = 100;
            const int forcedSeeds = 10;
            const int minManorToSmallholdingRatio = 4;
            var farmTags = new[] { "farm", "path" };
            var seen = new Dictionary<FarmSiteKind, int>();

            for (int seed = 0; seed < seedCount; seed++)
            {
                var map = ForestGenerator.Generate(farmTags, seed);
                string ctx = $"forest_site_dist seed={seed}";
                AssertForestInvariants(map, farmTags, seed, "forest_site_dist");
                Assert.IsTrue(map.FarmSite.HasValue, ctx);

                var kind = map.FarmSite.Value;
                seen[kind] = seen.TryGetValue(kind, out int n) ? n + 1 : 1;

                // Every walkable cell on a road+farm forest must be reachable from the entrance.
                var dist = FloodFillNoCornerCutting(map.Nav);
                int w = map.Nav.Width, h = map.Nav.Height;
                for (int z = 0; z < h; z++)
                    for (int x = 0; x < w; x++)
                        if (map.Nav.Walkable(x, z))
                            Assert.GreaterOrEqual(dist[z * w + x], 0, $"{ctx} ({kind}): Walkable cell ({x},{z}) unreachable");
            }

            foreach (FarmSiteKind kind in Enum.GetValues(typeof(FarmSiteKind)))
                Assert.IsTrue(seen.TryGetValue(kind, out int count) && count > 0,
                    $"Farm site {kind} never appeared in forest across {seedCount} seeds");

            // Check every forced farm site explicitly, including ManorFarm >= 4x Smallholding building cells.
            for (int seed = 0; seed < forcedSeeds; seed++)
            {
                var small = ForestGenerator.Generate(farmTags, seed, FarmSiteKind.Smallholding);
                var manor = ForestGenerator.Generate(farmTags, seed, FarmSiteKind.ManorFarm);
                int smallCells = CountFarmBuildingCells(small);
                int manorCells = CountFarmBuildingCells(manor);
                Assert.GreaterOrEqual(manorCells, smallCells * minManorToSmallholdingRatio,
                    $"seed={seed}: Forest ManorFarm ({manorCells}) must cover at least {minManorToSmallholdingRatio}x Smallholding ({smallCells}) building cells");

                foreach (FarmSiteKind kind in Enum.GetValues(typeof(FarmSiteKind)))
                {
                    var map = ForestGenerator.Generate(farmTags, seed, kind);
                    string ctx = $"forest_forced_{kind} seed={seed}";
                    Assert.AreEqual(kind, map.FarmSite, ctx);
                    AssertForestInvariants(map, farmTags, seed, ctx);

                    var dist = FloodFillNoCornerCutting(map.Nav);
                    int w = map.Nav.Width, h = map.Nav.Height;
                    for (int z = 0; z < h; z++)
                        for (int x = 0; x < w; x++)
                            if (map.Nav.Walkable(x, z))
                                Assert.GreaterOrEqual(dist[z * w + x], 0, $"{ctx}: Walkable cell ({x},{z}) unreachable");

                    if (kind == FarmSiteKind.Hamlet)
                    {
                        int cottages = map.Props.Count(p => p.Kind == ForestPropKind.Cottage);
                        Assert.That(cottages, Is.InRange(SiteTuning.HamletMinCottages, SiteTuning.HamletMaxCottages), ctx);
                        Assert.AreEqual(1, map.Props.Count(p => p.Kind == ForestPropKind.Well), ctx);
                    }
                    else if (kind == FarmSiteKind.Mill)
                    {
                        Assert.AreEqual(1, map.Props.Count(p => p.Kind == ForestPropKind.Mill), ctx);
                        Assert.AreEqual(1, map.Props.Count(p => p.Kind == ForestPropKind.House), ctx);
                        Assert.AreEqual(1, map.Props.Count(p => p.Kind == ForestPropKind.Shed), ctx);
                    }
                    else if (kind == FarmSiteKind.BurntFarm)
                    {
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.WallPiece && p.Charred), ctx);
                    }
                }
            }
        }

        [Test]
        public void AllLairSitesAppearInForestOver100SeedsAndKeepLairGuarantees()
        {
            const int seedCount = 100;
            const int fortSeedCount = 30;
            const int forcedSeeds = 10;
            var baseTags = new[] { "path", "trees", "rocks", "clearing" };
            var fortTags = new[] { "path", "trees", "rocks", "clearing", "fort" };
            var seen = new Dictionary<LairSiteKind, int>();

            for (int seed = 0; seed < seedCount; seed++)
            {
                var map = ForestGenerator.Generate(baseTags, seed);
                string ctx = $"forest_lair_dist seed={seed}";
                AssertForestInvariants(map, baseTags, seed, "forest_lair_dist");
                Assert.IsTrue(map.LairSite.HasValue, ctx);
                var kind = map.LairSite.Value;
                seen[kind] = seen.TryGetValue(kind, out int n) ? n + 1 : 1;
            }

            foreach (LairSiteKind kind in Enum.GetValues(typeof(LairSiteKind)))
                Assert.IsTrue(seen.TryGetValue(kind, out int count) && count > 0,
                    $"Lair site {kind} never appeared in forest across {seedCount} seeds");

            for (int seed = 0; seed < fortSeedCount; seed++)
            {
                var fortMap = ForestGenerator.Generate(fortTags, seed);
                Assert.AreEqual(LairSiteKind.StoneFort, fortMap.LairSite, $"seed={seed}: fort tag must force StoneFort");
                AssertForestInvariants(fortMap, fortTags, seed, "forest_fort_tag");
            }

            foreach (LairSiteKind kind in Enum.GetValues(typeof(LairSiteKind)))
            {
                for (int seed = 0; seed < forcedSeeds; seed++)
                {
                    var map = ForestGenerator.Generate(baseTags, seed, null, kind);
                    string ctx = $"forest_lair_{kind} seed={seed}";
                    Assert.AreEqual(kind, map.LairSite, ctx);
                    AssertForestInvariants(map, baseTags, seed, ctx);

                    var dist = FloodFillNoCornerCutting(map.Nav);
                    int w = map.Nav.Width, h = map.Nav.Height;
                    for (int z = 0; z < h; z++)
                        for (int x = 0; x < w; x++)
                            if (map.Nav.Walkable(x, z))
                                Assert.GreaterOrEqual(dist[z * w + x], 0, $"{ctx}: Walkable cell ({x},{z}) unreachable");

                    var camp = map.SpotsOf(ForestSpotKind.Camp)[0];
                    Assert.IsTrue(map.Nav.Walkable(camp.X, camp.Z), $"{ctx}: Camp spot must be walkable");
                    Assert.GreaterOrEqual(dist[camp.Z * w + camp.X], 0, $"{ctx}: Camp spot must be reachable");
                    Assert.GreaterOrEqual(SiteCatalog.CountOpenCampCells(map), SiteTuning.MinLairOpenInteriorCells, ctx);

                    if (kind == LairSiteKind.StoneFort)
                    {
                        Assert.IsTrue(SiteCatalog.HasAtLeastTwoWaysIntoLair(map, camp.X, camp.Z), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.FortWall), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.RuinedKeep), ctx);
                        int towers = map.Props.Count(p => p.Kind == ForestPropKind.FortTower || p.Kind == ForestPropKind.CollapsedTower);
                        Assert.That(towers, Is.InRange(SiteTuning.FortMinTowers, SiteTuning.FortMaxTowers), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Rubble), ctx);
                    }
                    else if (kind == LairSiteKind.BanditCamp)
                    {
                        Assert.IsTrue(SiteCatalog.HasAtLeastTwoWaysIntoLair(map, camp.X, camp.Z), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Palisade), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Tent), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Lookout), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.CrateStack), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Campfire), ctx);
                    }
                    else if (kind == LairSiteKind.GoblinCamp)
                    {
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.GoblinHut), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.SpikedStakes), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.BoneTotem), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Bonfire), ctx);
                    }
                    else if (kind == LairSiteKind.BeastDen)
                    {
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.CaveOutcrop), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Boulder), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Bones), ctx);
                    }
                    else if (kind == LairSiteKind.OldCrypt)
                    {
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Mausoleum), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.BrokenColumn), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Altar), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Grave), ctx);
                    }
                }
            }
        }

        [Test]
        public void AllClearingSitesAppearInForestOver120SeedsAndKeepGuarantees()
        {
            const int seedCount = 120;
            const int forcedSeeds = 10;
            const int minWoodcutterWoodpiles = 2;
            var clearingTags = new[] { "path", "trees", "rocks", "clearing" };
            var seen = new Dictionary<ClearingSiteKind, int>();

            for (int seed = 0; seed < seedCount; seed++)
            {
                var map = ForestGenerator.Generate(clearingTags, seed);
                string ctx = $"forest_clearing_dist seed={seed}";
                AssertForestInvariants(map, clearingTags, seed, "forest_clearing_dist");
                Assert.IsTrue(map.ClearingSite.HasValue, ctx);

                var kind = map.ClearingSite.Value;
                seen[kind] = seen.TryGetValue(kind, out int n) ? n + 1 : 1;

                var nav = map.Nav;
                var dist = FloodFillNoCornerCutting(nav);
                int w = nav.Width, h = nav.Height;
                for (int z = 0; z < h; z++)
                    for (int x = 0; x < w; x++)
                        if (nav.Walkable(x, z))
                            Assert.GreaterOrEqual(dist[z * w + x], 0, $"{ctx} ({kind}): Walkable cell ({x},{z}) unreachable");

                var spot = map.SpotsOf(ForestSpotKind.Clearing)[0];
                Assert.IsTrue(nav.Walkable(spot.X, spot.Z), $"{ctx} ({kind}): Clearing spot must be walkable");
                Assert.GreaterOrEqual(dist[spot.Z * w + spot.X], 0, $"{ctx} ({kind}): Clearing spot must be reachable");
            }

            foreach (ClearingSiteKind kind in Enum.GetValues(typeof(ClearingSiteKind)))
                Assert.IsTrue(seen.TryGetValue(kind, out int count) && count > 0,
                    $"Clearing site {kind} never appeared in forest across {seedCount} seeds");

            foreach (ClearingSiteKind kind in Enum.GetValues(typeof(ClearingSiteKind)))
            {
                for (int seed = 0; seed < forcedSeeds; seed++)
                {
                    var map = ForestGenerator.Generate(clearingTags, seed, null, null, kind);
                    string ctx = $"forest_clearing_{kind} seed={seed}";
                    Assert.AreEqual(kind, map.ClearingSite, ctx);
                    AssertForestInvariants(map, clearingTags, seed, ctx);

                    var nav = map.Nav;
                    var dist = FloodFillNoCornerCutting(nav);
                    int w = nav.Width, h = nav.Height;
                    for (int z = 0; z < h; z++)
                        for (int x = 0; x < w; x++)
                            if (nav.Walkable(x, z))
                                Assert.GreaterOrEqual(dist[z * w + x], 0, $"{ctx}: Walkable cell ({x},{z}) unreachable");

                    var spot = map.SpotsOf(ForestSpotKind.Clearing)[0];
                    Assert.IsTrue(nav.Walkable(spot.X, spot.Z), $"{ctx}: Clearing spot must be walkable");
                    Assert.GreaterOrEqual(dist[spot.Z * w + spot.X], 0, $"{ctx}: Clearing spot must be reachable");

                    if (kind == ClearingSiteKind.HunterCabin)
                    {
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.LogCabin), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.DryingRack), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Woodpile), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.ColdCampfire), ctx);
                    }
                    else if (kind == ClearingSiteKind.WoodcutterYard)
                    {
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.WoodShed), ctx);
                        Assert.GreaterOrEqual(map.Props.Count(p => p.Kind == ForestPropKind.Woodpile), minWoodcutterWoodpiles, ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.FelledTrunk), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.TreeStump), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.ChoppingBlock), ctx);
                    }
                    else if (kind == ClearingSiteKind.CharcoalBurner)
                    {
                        int mounds = map.Props.Count(p => p.Kind == ForestPropKind.CharcoalMound);
                        Assert.That(mounds, Is.InRange(SiteTuning.CharcoalMinMounds, SiteTuning.CharcoalMaxMounds), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.LeanTo), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.CharcoalSacks), ctx);
                    }
                    else if (kind == ClearingSiteKind.WaysideShrine)
                    {
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.WaysideShrine), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.FlowerBed), ctx);
                    }
                    else if (kind == ClearingSiteKind.WreckedWagon)
                    {
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.WreckedWagon), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.BrokenWheel), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.CargoCrate), ctx);
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.CargoBarrel), ctx);
                    }
                    else if (kind == ClearingSiteKind.Watchtower)
                    {
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.Watchtower), ctx);
                    }
                }
            }
        }

        [Test]
        public void DeterminismMatchesEqualSeedsAndDiffersAcrossSeeds()
        {
            var tags = new[] { "river", "stream", "bridge", "path", "farm", "clearing", "trees", "herbs", "rocks" };
            var a = ForestGenerator.Generate(tags, 42);
            var b = ForestGenerator.Generate(tags, 42);
            var c = ForestGenerator.Generate(tags, 43);

            Assert.AreEqual(a.FarmSite, b.FarmSite);
            Assert.AreEqual(a.LairSite, b.LairSite);
            Assert.AreEqual(a.ClearingSite, b.ClearingSite);
            Assert.AreEqual(a.Ground, b.Ground);
            Assert.AreEqual(a.Props.Count, b.Props.Count);
            for (int i = 0; i < a.Props.Count; i++)
            {
                Assert.AreEqual(a.Props[i].Kind, b.Props[i].Kind);
                Assert.AreEqual(a.Props[i].X, b.Props[i].X);
                Assert.AreEqual(a.Props[i].Z, b.Props[i].Z);
                Assert.AreEqual(a.Props[i].Width, b.Props[i].Width);
                Assert.AreEqual(a.Props[i].Depth, b.Props[i].Depth);
                Assert.AreEqual(a.Props[i].Charred, b.Props[i].Charred);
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
