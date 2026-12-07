using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class ReliefTests
    {
        static readonly (int dx, int dz)[] Dir8 =
        {
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1),
        };

        static readonly string[] FullMeadowTags =
            { "path", "stream", "farm", "ruins", "clearing", "herbs", "rocks", "unknown_tag_ignored" };

        const int MeadowTestSeedCount = 60;
        const int MeadowSiteVarietySeedCount = 100;
        const int MeadowClearingVarietySeedCount = 120;
        const int MeadowForcedSiteSeedCount = 10;
        const int MinWoodcutterWoodpiles = 2;
        const int MinManorToSmallholdingRatio = 4;
        const int MinFarmPerSideCount = 10;
        const int MinFarmDepthSpread = 15;
        const float MinStreamEndDelta = 15f;
        const int MinTiltedStreamSeeds = 15;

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

        static CaveMap BuildOpenCorridorMap(int width, int height, bool relief, float cellSize = 1f)
        {
            int total = width * height;
            var cells = new CaveCell[total];
            var biomes = new CaveBiome[total];
            var chamberGrid = new int[total];
            for (int i = 0; i < total; i++)
            {
                cells[i] = CaveCell.Floor;
                chamberGrid[i] = -1;
            }
            return new CaveMap
            {
                Width = width,
                Height = height,
                CellSize = cellSize,
                Cells = cells,
                Biomes = biomes,
                ChamberGrid = chamberGrid,
                Heights = new float[total],
                SeeOver = new bool[total],
                Entrance = (0, 0),
                EntranceFacing = (0, 1),
                Relief = relief,
            };
        }

        [Test]
        public void MeadowSatisfiesInvariantsAcross60Seeds()
        {
            for (int seed = 0; seed < MeadowTestSeedCount; seed++)
            {
                var map = MeadowGenerator.Generate(FullMeadowTags, seed, out bool valid, out int attempts);
                string ctx = $"meadow seed={seed}";
                var nav = map.Nav;

                Assert.IsTrue(valid, $"{ctx}: Meadow failed validation after {attempts} attempts");
                Assert.That(attempts, Is.InRange(1, MeadowTuning.MaxAttempts), ctx);
                Assert.IsNotNull(nav, ctx);
                Assert.IsTrue(nav.Relief, $"{ctx}: Meadow must set Relief=true");
                Assert.AreEqual(seed, map.Seed, ctx);
                var (expectedW, expectedH) = MeadowGenerator.SizeOverride ?? MeadowGenerator.SizeFor(seed);
                Assert.AreEqual(expectedW, nav.Width, ctx);
                Assert.AreEqual(expectedH, nav.Height, ctx);
                if (!MeadowGenerator.SizeOverride.HasValue)
                {
                    Assert.That(nav.Width, Is.InRange(MeadowTuning.MeadowMinSize, MeadowTuning.MeadowMaxSize), ctx);
                    Assert.That(nav.Height, Is.InRange(MeadowTuning.MeadowMinSize, MeadowTuning.MeadowMaxSize), ctx);
                    Assert.AreEqual(0, nav.Width % 2, ctx);
                    Assert.AreEqual(0, nav.Height % 2, ctx);
                }
                Assert.AreEqual(MeadowTuning.CellSize, nav.CellSize, 1e-5f, ctx);

                int w = nav.Width, h = nav.Height, total = w * h;
                int walkable = 0, tallGrass = 0, ruinsBuildings = 0;
                float minWaterH = float.MaxValue, maxWaterH = float.MinValue;
                int waterCount = 0;

                for (int z = 0; z < h; z++)
                    for (int x = 0; x < w; x++)
                    {
                        int idx = z * w + x;
                        var g = map.Ground[idx];
                        bool border = x < MeadowTuning.Border || x >= w - MeadowTuning.Border
                            || z < MeadowTuning.Border || z >= h - MeadowTuning.Border;
                        if (border)
                        {
                            Assert.IsFalse(nav.Walkable(x, z), $"{ctx}: Border ({x},{z}) must be closed");
                            Assert.AreEqual(ForestGround.Thicket, g, $"{ctx}: Border ({x},{z}) must be Thicket");
                        }

                        if (g == ForestGround.Cliff)
                        {
                            Assert.AreEqual(CaveCell.Rock, nav.Cells[idx], $"{ctx}: Cliff ({x},{z}) must be Rock");
                            Assert.IsTrue(nav.SeeOver[idx], $"{ctx}: Cliff ({x},{z}) must have SeeOver=true");
                        }
                        if (g == ForestGround.TallGrass)
                        {
                            Assert.IsTrue(nav.Walkable(x, z), $"{ctx}: TallGrass ({x},{z}) must be walkable");
                            tallGrass++;
                        }
                        if (g == ForestGround.Shallow)
                        {
                            float wh = nav.Heights[idx];
                            if (wh < minWaterH) minWaterH = wh;
                            if (wh > maxWaterH) maxWaterH = wh;
                            waterCount++;
                        }
                        if (g == ForestGround.Building) ruinsBuildings++;
                        if (nav.Walkable(x, z)) walkable++;
                    }

                float walkShare = walkable / (float)total;
                Assert.GreaterOrEqual(walkShare, MeadowTuning.MinWalkableShare,
                    $"{ctx}: Walkable share {walkShare:P1} below {MeadowTuning.MinWalkableShare:P0}");

                Assert.IsTrue(Relief.WalkableHeightBounds(nav, out float minH, out float maxH), ctx);
                float range = maxH - minH;
                Assert.That(range, Is.InRange(MeadowTuning.MinHeightRange, MeadowTuning.MaxHeightRange),
                    $"{ctx}: Height range {range:0.00}m outside [{MeadowTuning.MinHeightRange}, {MeadowTuning.MaxHeightRange}]");

                // Step limits between every 8-neighbour walkable pair.
                for (int z = 0; z < h; z++)
                    for (int x = 0; x < w; x++)
                    {
                        if (!nav.Walkable(x, z)) continue;
                        float ha = nav.Heights[z * w + x];
                        for (int d = 0; d < Dir8.Length; d++)
                        {
                            int nx = x + Dir8[d].dx, nz = z + Dir8[d].dz;
                            if (!nav.Walkable(nx, nz)) continue;
                            float lim = (Dir8[d].dx == 0 || Dir8[d].dz == 0) ? ReliefTuning.MaxWalkStep : ReliefTuning.MaxDiagStep;
                            float diff = Math.Abs(ha - nav.Heights[nz * w + nx]);
                            Assert.LessOrEqual(diff, lim + 1e-5f,
                                $"{ctx}: Step diff {diff:0.000}m between ({x},{z}) and ({nx},{nz}) exceeds {lim}");
                        }
                    }

                // Water is level.
                Assert.Greater(waterCount, 0, $"{ctx}: Expected stream water cells");
                Assert.LessOrEqual(maxWaterH - minWaterH, MeadowTuning.WaterLevelEpsilon,
                    $"{ctx}: Water must be level, got span {maxWaterH - minWaterH:0.0000}m");

                // Cliff bands: scaled with area, nothing sealed off.
                int minCliffs = MeadowTuning.MinCliffBandsFor(w, h);
                int maxCliffs = MeadowTuning.MaxCliffBandsFor(w, h);
                int cliffBands = MeadowGenerator.CountCliffBands(map);
                Assert.That(cliffBands, Is.InRange(minCliffs, maxCliffs),
                    $"{ctx}: Expected {minCliffs}..{maxCliffs} cliff bands, got {cliffBands}");

                // Tall grass share: 12% to 20% of walkable cells.
                float tgShare = tallGrass / (float)walkable;
                Assert.That(tgShare, Is.InRange(MeadowTuning.MinTallGrassShare, MeadowTuning.MaxTallGrassShare),
                    $"{ctx}: Tall grass share {tgShare:P1} outside [12%, 20%]");

                // Reachability of all walkable cells and all spots.
                var dist = FloodFillNoCornerCutting(nav);
                for (int z = 0; z < h; z++)
                    for (int x = 0; x < w; x++)
                        if (nav.Walkable(x, z))
                            Assert.GreaterOrEqual(dist[z * w + x], 0,
                                $"{ctx}: Walkable cell ({x},{z}) sealed off from entrance");

                var resourceSpots = new List<ForestSpot>();
                foreach (var spot in map.Spots)
                {
                    Assert.IsTrue(nav.Walkable(spot.X, spot.Z), $"{ctx}: Spot {spot.Kind} ({spot.X},{spot.Z}) not walkable");
                    Assert.GreaterOrEqual(dist[spot.Z * w + spot.X], 0, $"{ctx}: Spot {spot.Kind} ({spot.X},{spot.Z}) unreachable");
                    if (IsResourceSpot(spot.Kind)) resourceSpots.Add(spot);
                }

                int minResSq = ForestTuning.MinResourceSpacing * ForestTuning.MinResourceSpacing;
                for (int i = 0; i < resourceSpots.Count; i++)
                    for (int j = i + 1; j < resourceSpots.Count; j++)
                    {
                        int dx = resourceSpots[i].X - resourceSpots[j].X;
                        int dz = resourceSpots[i].Z - resourceSpots[j].Z;
                        Assert.GreaterOrEqual(dx * dx + dz * dz, minResSq,
                            $"{ctx}: Resource spots closer than {ForestTuning.MinResourceSpacing} cells");
                    }

                // Landmark and resource minimums.
                var entrances = map.SpotsOf(ForestSpotKind.Entrance);
                var camps = map.SpotsOf(ForestSpotKind.Camp);
                var patrols = map.SpotsOf(ForestSpotKind.Patrol);
                Assert.AreEqual(1, entrances.Count, ctx);
                Assert.AreEqual(1, camps.Count, ctx);
                Assert.AreEqual(2, patrols.Count, ctx);
                Assert.GreaterOrEqual(dist[camps[0].Z * w + camps[0].X], MeadowTuning.MinCampDistanceFor(h),
                    $"{ctx}: Camp walking distance below {MeadowTuning.MinCampDistanceFor(h)}");

                Assert.GreaterOrEqual(map.SpotsOf(ForestSpotKind.Farm).Count, 1, ctx);
                Assert.GreaterOrEqual(map.SpotsOf(ForestSpotKind.Clearing).Count, 1, ctx);
                Assert.GreaterOrEqual(map.SpotsOf(ForestSpotKind.Herb).Count, ForestTuning.MinHerbsFor(w, h, MeadowTuning.DefaultWidth, MeadowTuning.DefaultHeight), ctx);
                Assert.GreaterOrEqual(map.SpotsOf(ForestSpotKind.Stone).Count, ForestTuning.MinStoneFor(w, h, MeadowTuning.DefaultWidth, MeadowTuning.DefaultHeight), ctx);
                Assert.GreaterOrEqual(map.SpotsOf(ForestSpotKind.Wood).Count, ForestTuning.MinWoodFor(w, h, MeadowTuning.DefaultWidth, MeadowTuning.DefaultHeight), ctx);
                Assert.GreaterOrEqual(map.SpotsOf(ForestSpotKind.Fish).Count, ForestTuning.MinFishFor(w, MeadowTuning.DefaultWidth), ctx);
                Assert.GreaterOrEqual(map.SpotsOf(ForestSpotKind.Item).Count, ForestTuning.MinItemsFor(w, h, MeadowTuning.DefaultWidth, MeadowTuning.DefaultHeight), ctx);

                // Hidden tall grass approach within 20 cells of camp.
                var campW = nav.CellToWorld(camps[0].X, camps[0].Z);
                bool hasHiddenApproach = false;
                for (int dz = -MeadowTuning.CampApproachMaxDist; dz <= MeadowTuning.CampApproachMaxDist && !hasHiddenApproach; dz++)
                    for (int dx = -MeadowTuning.CampApproachMaxDist; dx <= MeadowTuning.CampApproachMaxDist && !hasHiddenApproach; dx++)
                    {
                        if (dx * dx + dz * dz > MeadowTuning.CampApproachMaxDist * MeadowTuning.CampApproachMaxDist) continue;
                        int x = camps[0].X + dx, z = camps[0].Z + dz;
                        if (map.At(x, z) != ForestGround.TallGrass) continue;
                        if (!CaveNav.CanSpot(map, campW, nav.CellToWorld(x, z))) hasHiddenApproach = true;
                    }
                Assert.IsTrue(hasHiddenApproach, $"{ctx}: Missing hidden tall grass approach within 20 cells of camp");

                // No pines in meadow; farm site, ruins, and lair building props match grid cells.
                Assert.IsFalse(map.Props.Any(p => p.Kind == ForestPropKind.Pine), $"{ctx}: Pines must not be used in meadow");
                Assert.IsTrue(map.FarmSite.HasValue, $"{ctx}: Expected FarmSite to be set");
                Assert.IsTrue(map.RuinsSite.HasValue, $"{ctx}: Expected RuinsSite to be set");
                Assert.IsTrue(map.LairSite.HasValue, $"{ctx}: Expected LairSite to be set");
                Assert.IsTrue(map.ClearingSite.HasValue, $"{ctx}: Expected ClearingSite to be set");
                Assert.AreEqual(nav.CoreChamberId, nav.ChamberAt(camps[0].X, camps[0].Z), $"{ctx}: Camp spot must lie in camp chamber");
                Assert.GreaterOrEqual(SiteCatalog.CountOpenCampCells(map), SiteTuning.MinLairOpenInteriorCells, ctx);
                Assert.IsTrue(SiteCatalog.HasAtLeastTwoWaysIntoLair(map, camps[0].X, camps[0].Z), ctx);
                var farmSpot = map.SpotsOf(ForestSpotKind.Farm)[0];
                Assert.AreEqual(ForestGround.Field, map.At(farmSpot.X, farmSpot.Z), $"{ctx}: Farm spot must lie inside a Field cell");
                AssertBuildingPropsMatchGrid(map, MeadowTuning.Border, dist, ctx);
                Assert.GreaterOrEqual(ruinsBuildings,
                    SiteTuning.SmallholdingHouseWidth * SiteTuning.SmallholdingHouseHeight + MeadowTuning.RuinsMinBuildingCells,
                    $"{ctx}: Expected farm and ruins Building cells");
            }
        }

        [Test]
        public void MeadowIsDeterministicAndIgnoresUnknownTags()
        {
            var a = MeadowGenerator.Generate(FullMeadowTags, 17);
            var b = MeadowGenerator.Generate(FullMeadowTags, 17);
            var c = MeadowGenerator.Generate(FullMeadowTags, 18);

            Assert.AreEqual(a.Ground, b.Ground);
            Assert.AreEqual(a.Nav.Cells, b.Nav.Cells);
            Assert.AreEqual(a.Nav.SeeOver, b.Nav.SeeOver);
            Assert.AreEqual(a.Nav.Heights.Length, b.Nav.Heights.Length);
            for (int i = 0; i < a.Nav.Heights.Length; i++)
                Assert.AreEqual(a.Nav.Heights[i], b.Nav.Heights[i], 1e-6f);

            Assert.AreEqual(a.FarmSite, b.FarmSite);
            Assert.AreEqual(a.RuinsSite, b.RuinsSite);
            Assert.AreEqual(a.LairSite, b.LairSite);
            Assert.AreEqual(a.ClearingSite, b.ClearingSite);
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

            bool differs = !a.Ground.SequenceEqual(c.Ground)
                || Enumerable.Range(0, a.Nav.Heights.Length).Any(i => Math.Abs(a.Nav.Heights[i] - c.Nav.Heights[i]) > 1e-4f);
            Assert.IsTrue(differs, "Different seeds must produce different meadow maps");

            var minimal = MeadowGenerator.Generate(Array.Empty<string>(), 5);
            var withUnknown = MeadowGenerator.Generate(new[] { "volcano", "glacier" }, 5);
            Assert.AreEqual(minimal.Ground, withUnknown.Ground);
            Assert.AreEqual(0, minimal.SpotsOf(ForestSpotKind.Fish).Count);
            Assert.AreEqual(0, minimal.SpotsOf(ForestSpotKind.Farm).Count);
            Assert.AreEqual(0, minimal.SpotsOf(ForestSpotKind.Clearing).Count);
            Assert.GreaterOrEqual(minimal.SpotsOf(ForestSpotKind.Wood).Count,
                ForestTuning.MinWoodFor(minimal.Nav.Width, minimal.Nav.Height, MeadowTuning.DefaultWidth, MeadowTuning.DefaultHeight));
            Assert.GreaterOrEqual(minimal.SpotsOf(ForestSpotKind.Item).Count,
                ForestTuning.MinItemsFor(minimal.Nav.Width, minimal.Nav.Height, MeadowTuning.DefaultWidth, MeadowTuning.DefaultHeight));
        }

        [Test]
        public void CrestBlocksSightBetweenLowPointsAndStandingOnCrestSeesBoth()
        {
            var map = BuildOpenCorridorMap(width: 21, height: 5, relief: true);
            // Smooth hill crest along x=10 rising to 5m, sloping linearly down to 0m at x<=2 and x>=18.
            const int crestX = 10;
            const float crestHeight = 5f;
            const float slopeHalfSpan = 8f;
            for (int z = 0; z < map.Height; z++)
                for (int x = 0; x < map.Width; x++)
                {
                    float dist = Math.Abs(x - crestX);
                    float h = dist >= slopeHalfSpan ? 0f : crestHeight * (1f - dist / slopeHalfSpan);
                    map.Heights[z * map.Width + x] = h;
                }

            var lowLeft = map.CellToWorld(1, 2);
            var lowRight = map.CellToWorld(19, 2);
            var crest = map.CellToWorld(crestX, 2);

            Assert.IsFalse(CaveNav.ClearSight(map, lowLeft, lowRight), "Hill crest must block sight between the two low points");
            Assert.IsFalse(CaveNav.ClearSight(map, lowRight, lowLeft), "Hill crest must block sight in reverse too");
            Assert.IsTrue(CaveNav.ClearSight(map, crest, lowLeft), "Observer standing on crest must see left low point");
            Assert.IsTrue(CaveNav.ClearSight(map, crest, lowRight), "Observer standing on crest must see right low point");
            Assert.IsTrue(CaveNav.ClearLine(map, lowLeft, lowRight), "ClearLine must remain unchanged and stay true on walkable ground");
        }

        [Test]
        public void ReliefFalseGivesSameClearSightAsBefore()
        {
            var map = BuildOpenCorridorMap(width: 21, height: 5, relief: false);
            // Put a tall 10m ridge in Heights; with Relief=false it must be ignored.
            for (int z = 0; z < map.Height; z++)
                map.Heights[z * map.Width + 10] = 10f;

            var left = map.CellToWorld(1, 2);
            var right = map.CellToWorld(19, 2);

            Assert.AreEqual(0f, Relief.GroundHeight(map, map.CellToWorld(10, 2).X, map.CellToWorld(10, 2).Z), 1e-6f);
            Assert.IsTrue(CaveNav.ClearSight(map, left, right), "Relief=false must ignore Heights in ClearSight");

            // Blocking rock still blocks sight unless SeeOver is true.
            map.Cells[2 * map.Width + 10] = CaveCell.Rock;
            Assert.IsFalse(CaveNav.ClearSight(map, left, right));
            map.SeeOver[2 * map.Width + 10] = true;
            Assert.IsTrue(CaveNav.ClearSight(map, left, right));
            Assert.IsFalse(CaveNav.ClearLine(map, left, right));
        }

        [Test]
        public void CanSpotHidesTargetInTallGrassBeyondRangeAndSeesWithinRange()
        {
            var nav = BuildOpenCorridorMap(width: 20, height: 5, relief: true);
            var ground = new ForestGround[nav.Width * nav.Height];
            for (int i = 0; i < ground.Length; i++) ground[i] = ForestGround.Grass;
            // Put tall grass patch on x >= 10.
            for (int z = 0; z < nav.Height; z++)
                for (int x = 10; x < nav.Width; x++)
                    ground[z * nav.Width + x] = ForestGround.TallGrass;

            var forest = new ForestMap { Seed = 1, Nav = nav, Ground = ground };

            var obsClose = nav.CellToWorld(7, 2);   // 5m from (12, 2)
            var obsEdge = nav.CellToWorld(6, 2);    // 6m from (12, 2) -> exact TallGrassSpotRange
            var obsFar = nav.CellToWorld(5, 2);     // 7m from (12, 2) -> beyond TallGrassSpotRange
            var targetInGrass = nav.CellToWorld(12, 2);

            Assert.IsTrue(CaveNav.CanSpot(forest, obsClose, targetInGrass), "Target in tall grass within 6m must be spotted");
            Assert.IsTrue(CaveNav.CanSpot(forest, obsEdge, targetInGrass), "Target in tall grass at exactly 6m must be spotted");
            Assert.IsFalse(CaveNav.CanSpot(forest, obsFar, targetInGrass), "Target in tall grass beyond 6m must be hidden");

            // Order matters: observer inside tall grass can still spot a target standing in open grass beyond 6m.
            Assert.IsTrue(CaveNav.CanSpot(forest, targetInGrass, obsFar), "Observer in tall grass must spot open target beyond 6m");

            // Within range, a sight-blocking cell or crest still prevents spotting.
            nav.Cells[2 * nav.Width + 9] = CaveCell.Rock;
            Assert.IsFalse(CaveNav.CanSpot(forest, obsClose, targetInGrass), "Blocking rock must block CanSpot even within range");
        }

        [Test]
        public void GroundHeightPerformsBilinearInterpolationBetweenCellCentres()
        {
            var map = BuildOpenCorridorMap(width: 4, height: 4, relief: true, cellSize: 2f);
            map.Entrance = (1, 1);

            // Set 4 neighbouring cell centres around (1,1) -> (2,2):
            // h(1,1)=0, h(2,1)=2, h(1,2)=4, h(2,2)=8.
            map.Heights[1 * 4 + 1] = 0f;
            map.Heights[1 * 4 + 2] = 2f;
            map.Heights[2 * 4 + 1] = 4f;
            map.Heights[2 * 4 + 2] = 8f;

            var c00 = map.CellToWorld(1, 1); // (0, 0)
            var c10 = map.CellToWorld(2, 1); // (2, 0)
            var c01 = map.CellToWorld(1, 2); // (0, 2)
            var c11 = map.CellToWorld(2, 2); // (2, 2)

            Assert.AreEqual(0f, Relief.GroundHeight(map, c00.X, c00.Z), 1e-5f);
            Assert.AreEqual(2f, Relief.GroundHeight(map, c10.X, c10.Z), 1e-5f);
            Assert.AreEqual(4f, Relief.GroundHeight(map, c01.X, c01.Z), 1e-5f);
            Assert.AreEqual(8f, Relief.GroundHeight(map, c11.X, c11.Z), 1e-5f);

            // Edge midpoints.
            Assert.AreEqual(1f, Relief.GroundHeight(map, 1f, 0f), 1e-5f);
            Assert.AreEqual(2f, Relief.GroundHeight(map, 0f, 1f), 1e-5f);
            Assert.AreEqual(6f, Relief.GroundHeight(map, 1f, 2f), 1e-5f);
            Assert.AreEqual(5f, Relief.GroundHeight(map, 2f, 1f), 1e-5f);

            // Centre of the 4 cells: (0 + 2 + 4 + 8) / 4 = 3.5.
            Assert.AreEqual(3.5f, Relief.GroundHeight(map, 1f, 1f), 1e-5f);

            // Quarter point tx=0.25, tz=0.75 -> wx=0.5, wz=1.5:
            // h0 = 0 + 2*0.25 = 0.5; h1 = 4 + 4*0.25 = 5.0; h = 0.5 + 4.5*0.75 = 3.875.
            Assert.AreEqual(3.875f, Relief.GroundHeight(map, 0.5f, 1.5f), 1e-5f);

            // Out-of-bounds clamps cleanly without throwing.
            Assert.AreEqual(map.HeightAt(0, 0), Relief.GroundHeight(map, -100f, -100f), 1e-5f);
            Assert.AreEqual(map.HeightAt(3, 3), Relief.GroundHeight(map, 100f, 100f), 1e-5f);

            // Relief=false always returns 0.
            map.Relief = false;
            Assert.AreEqual(0f, Relief.GroundHeight(map, 1f, 1f), 1e-6f);
        }

        [Test]
        public void MeadowLayoutVariesAndValidatesAcross60Seeds()
        {
            int farmWest = 0, farmEast = 0;
            int minFarmZ = int.MaxValue, maxFarmZ = int.MinValue;
            int tiltedStreams = 0;
            int westX = MeadowTuning.Border;

            for (int seed = 0; seed < MeadowTestSeedCount; seed++)
            {
                var map = MeadowGenerator.Generate(FullMeadowTags, seed, out bool valid, out int attempts);
                string ctx = $"meadow seed={seed}";
                int eastX = map.Nav.Width - MeadowTuning.Border - 1;

                Assert.IsTrue(valid, $"{ctx}: Meadow exhausted retries ({attempts} attempts) without passing validation");
                Assert.That(attempts, Is.InRange(1, MeadowTuning.MaxAttempts), ctx);

                var entrance = map.SpotsOf(ForestSpotKind.Entrance)[0];
                var farm = map.SpotsOf(ForestSpotKind.Farm)[0];
                if (farm.X < entrance.X) farmWest++;
                else if (farm.X > entrance.X) farmEast++;

                if (farm.Z < minFarmZ) minFarmZ = farm.Z;
                if (farm.Z > maxFarmZ) maxFarmZ = farm.Z;

                Assert.IsTrue(TryColumnStreamCenterZ(map, westX, out float westZ), $"{ctx}: Missing stream at west edge");
                Assert.IsTrue(TryColumnStreamCenterZ(map, eastX, out float eastZ), $"{ctx}: Missing stream at east edge");
                if (Math.Abs(eastZ - westZ) >= MinStreamEndDelta) tiltedStreams++;
            }

            Assert.GreaterOrEqual(farmWest, MinFarmPerSideCount,
                $"Expected farm west of entrance in at least {MinFarmPerSideCount} of {MeadowTestSeedCount} seeds, got {farmWest}");
            Assert.GreaterOrEqual(farmEast, MinFarmPerSideCount,
                $"Expected farm east of entrance in at least {MinFarmPerSideCount} of {MeadowTestSeedCount} seeds, got {farmEast}");
            Assert.GreaterOrEqual(maxFarmZ - minFarmZ, MinFarmDepthSpread,
                $"Expected farm depth spread of at least {MinFarmDepthSpread} cells, got {maxFarmZ - minFarmZ} ({minFarmZ}..{maxFarmZ})");
            Assert.GreaterOrEqual(tiltedStreams, MinTiltedStreamSeeds,
                $"Expected stream west/east end delta >= {MinStreamEndDelta} in at least {MinTiltedStreamSeeds} of {MeadowTestSeedCount} seeds, got {tiltedStreams}");
        }

        [Test]
        public void AllFarmSitesAndRuinsVariantsAppearInMeadowOver100SeedsAndKeepGuarantees()
        {
            var seenFarms = new Dictionary<FarmSiteKind, int>();
            var seenRuins = new Dictionary<RuinsSiteKind, int>();

            for (int seed = 0; seed < MeadowSiteVarietySeedCount; seed++)
            {
                var map = MeadowGenerator.Generate(FullMeadowTags, seed, out bool valid, out int attempts);
                string ctx = $"meadow_sites seed={seed}";
                Assert.IsTrue(valid, $"{ctx}: Meadow failed validation after {attempts} attempts");
                Assert.IsTrue(map.FarmSite.HasValue, ctx);
                Assert.IsTrue(map.RuinsSite.HasValue, ctx);

                var fk = map.FarmSite.Value;
                var rk = map.RuinsSite.Value;
                seenFarms[fk] = seenFarms.TryGetValue(fk, out int fn) ? fn + 1 : 1;
                seenRuins[rk] = seenRuins.TryGetValue(rk, out int rn) ? rn + 1 : 1;

                var farmSpot = map.SpotsOf(ForestSpotKind.Farm)[0];
                Assert.AreEqual(ForestGround.Field, map.At(farmSpot.X, farmSpot.Z), $"{ctx}: Farm spot must lie in Field");

                var dist = FloodFillNoCornerCutting(map.Nav);
                int w = map.Nav.Width, h = map.Nav.Height;
                for (int z = 0; z < h; z++)
                    for (int x = 0; x < w; x++)
                        if (map.Nav.Walkable(x, z))
                            Assert.GreaterOrEqual(dist[z * w + x], 0, $"{ctx}: Walkable cell ({x},{z}) unreachable");

                AssertBuildingPropsMatchGrid(map, MeadowTuning.Border, dist, ctx);
            }

            foreach (FarmSiteKind kind in Enum.GetValues(typeof(FarmSiteKind)))
                Assert.IsTrue(seenFarms.TryGetValue(kind, out int count) && count > 0,
                    $"Farm site {kind} never appeared in meadow across {MeadowSiteVarietySeedCount} seeds");

            foreach (RuinsSiteKind kind in Enum.GetValues(typeof(RuinsSiteKind)))
                Assert.IsTrue(seenRuins.TryGetValue(kind, out int count) && count > 0,
                    $"Ruins variant {kind} never appeared in meadow across {MeadowSiteVarietySeedCount} seeds");

            // Check forced farm sites (without ruins) so ManorFarm vs Smallholding building cells compare cleanly.
            var farmOnlyTags = new[] { "path", "farm", "clearing", "herbs", "rocks" };
            for (int seed = 0; seed < MeadowForcedSiteSeedCount; seed++)
            {
                var small = MeadowGenerator.Generate(farmOnlyTags, seed, out bool sValid, out _, FarmSiteKind.Smallholding);
                var manor = MeadowGenerator.Generate(farmOnlyTags, seed, out bool mValid, out _, FarmSiteKind.ManorFarm);
                Assert.IsTrue(sValid, $"seed={seed}: Smallholding meadow failed validation");
                Assert.IsTrue(mValid, $"seed={seed}: ManorFarm meadow failed validation");

                int smallCells = CountFarmBuildingCells(small);
                int manorCells = CountFarmBuildingCells(manor);
                Assert.GreaterOrEqual(manorCells, smallCells * MinManorToSmallholdingRatio,
                    $"seed={seed}: Meadow ManorFarm ({manorCells}) must cover at least {MinManorToSmallholdingRatio}x Smallholding ({smallCells}) building cells");

                foreach (FarmSiteKind kind in Enum.GetValues(typeof(FarmSiteKind)))
                {
                    var map = MeadowGenerator.Generate(farmOnlyTags, seed, out bool valid, out _, kind);
                    string ctx = $"meadow_forced_{kind} seed={seed}";
                    Assert.IsTrue(valid, ctx);
                    Assert.AreEqual(kind, map.FarmSite, ctx);
                    var farmSpot = map.SpotsOf(ForestSpotKind.Farm)[0];
                    Assert.AreEqual(ForestGround.Field, map.At(farmSpot.X, farmSpot.Z), ctx);
                    var dist = FloodFillNoCornerCutting(map.Nav);
                    AssertBuildingPropsMatchGrid(map, MeadowTuning.Border, dist, ctx);
                }
            }

            // Check every ruins variant forced explicitly.
            var ruinsOnlyTags = new[] { "path", "ruins", "clearing", "herbs", "rocks" };
            foreach (RuinsSiteKind kind in Enum.GetValues(typeof(RuinsSiteKind)))
            {
                for (int seed = 0; seed < MeadowForcedSiteSeedCount; seed++)
                {
                    var map = MeadowGenerator.Generate(ruinsOnlyTags, seed, out bool valid, out _, null, kind);
                    string ctx = $"meadow_ruins_{kind} seed={seed}";
                    Assert.IsTrue(valid, ctx);
                    Assert.AreEqual(kind, map.RuinsSite, ctx);
                    var dist = FloodFillNoCornerCutting(map.Nav);
                    AssertBuildingPropsMatchGrid(map, MeadowTuning.Border, dist, ctx);

                    if (kind == RuinsSiteKind.StoneCircle)
                        Assert.GreaterOrEqual(map.Props.Count(p => p.Kind == ForestPropKind.StandingStone), MeadowTuning.RuinsMinBuildingCells, ctx);
                    else
                        Assert.IsTrue(map.Props.Any(p => p.Kind == ForestPropKind.WallPiece), ctx);
                }
            }
        }

        [Test]
        public void AllLairSitesAppearInMeadowOver100SeedsAndKeepLairGuarantees()
        {
            const int fortSeedCount = 30;
            var lairTags = new[] { "path", "clearing", "herbs", "rocks" };
            var fortTags = new[] { "path", "clearing", "herbs", "rocks", "fort" };
            var seenLairs = new Dictionary<LairSiteKind, int>();

            for (int seed = 0; seed < MeadowSiteVarietySeedCount; seed++)
            {
                var map = MeadowGenerator.Generate(lairTags, seed, out bool valid, out int attempts);
                string ctx = $"meadow_lair_dist seed={seed}";
                Assert.IsTrue(valid, $"{ctx}: Meadow failed validation after {attempts} attempts");
                Assert.IsTrue(map.LairSite.HasValue, ctx);
                var kind = map.LairSite.Value;
                seenLairs[kind] = seenLairs.TryGetValue(kind, out int n) ? n + 1 : 1;
            }

            foreach (LairSiteKind kind in Enum.GetValues(typeof(LairSiteKind)))
                Assert.IsTrue(seenLairs.TryGetValue(kind, out int count) && count > 0,
                    $"Lair site {kind} never appeared in meadow across {MeadowSiteVarietySeedCount} seeds");

            for (int seed = 0; seed < fortSeedCount; seed++)
            {
                var map = MeadowGenerator.Generate(fortTags, seed, out bool valid, out int attempts);
                Assert.IsTrue(valid, $"seed={seed}: fort meadow failed validation after {attempts} attempts");
                Assert.AreEqual(LairSiteKind.StoneFort, map.LairSite, $"seed={seed}: fort tag must force StoneFort");
            }

            foreach (LairSiteKind kind in Enum.GetValues(typeof(LairSiteKind)))
            {
                for (int seed = 0; seed < MeadowForcedSiteSeedCount; seed++)
                {
                    var map = MeadowGenerator.Generate(lairTags, seed, out bool valid, out int attempts, null, null, kind);
                    string ctx = $"meadow_lair_{kind} seed={seed}";
                    Assert.IsTrue(valid, $"{ctx}: failed validation after {attempts} attempts");
                    Assert.AreEqual(kind, map.LairSite, ctx);

                    var nav = map.Nav;
                    var dist = FloodFillNoCornerCutting(nav);
                    int w = nav.Width, h = nav.Height;
                    for (int z = 0; z < h; z++)
                        for (int x = 0; x < w; x++)
                            if (nav.Walkable(x, z))
                                Assert.GreaterOrEqual(dist[z * w + x], 0, $"{ctx}: Walkable cell ({x},{z}) unreachable");

                    var camp = map.SpotsOf(ForestSpotKind.Camp)[0];
                    Assert.IsTrue(nav.Walkable(camp.X, camp.Z), ctx);
                    Assert.GreaterOrEqual(dist[camp.Z * w + camp.X], 0, ctx);
                    Assert.AreEqual(nav.CoreChamberId, nav.ChamberAt(camp.X, camp.Z), ctx);
                    Assert.GreaterOrEqual(SiteCatalog.CountOpenCampCells(map), SiteTuning.MinLairOpenInteriorCells, ctx);
                    AssertBuildingPropsMatchGrid(map, MeadowTuning.Border, dist, ctx);

                    // Level ground under every lair building prop and walkable lair decor stays walkable.
                    float campH = nav.HeightAt(camp.X, camp.Z);
                    // The wolf den's shell (back outcrop and side boulders) follows the meadow, unlike the lair.
                    bool hasDen = WolfDens.TryGetDen(map, out var denOutcrop, out _, out var denHollow);
                    int sx0 = 0, sx1 = -1, sz0 = 0, sz1 = -1;
                    if (hasDen)
                    {
                        SiteCatalog.PropBounds(denOutcrop, out sx0, out sx1, out sz0, out sz1);
                        sx0 = Math.Min(sx0, denHollow.X0); sx1 = Math.Max(sx1, denHollow.X1);
                        sz0 = Math.Min(sz0, denHollow.Z0); sz1 = Math.Max(sz1, denHollow.Z1);
                    }
                    foreach (var p in map.Props)
                    {
                        if (SiteCatalog.IsLairBuildingProp(p.Kind))
                        {
                            SiteCatalog.PropBounds(p, out int minX, out int maxX, out int minZ, out int maxZ);
                            if (hasDen && minX >= sx0 && maxX <= sx1 && minZ >= sz0 && maxZ <= sz1)
                                continue;
                            for (int z = minZ; z <= maxZ; z++)
                                for (int x = minX; x <= maxX; x++)
                                    Assert.AreEqual(campH, nav.HeightAt(x, z), MeadowTuning.WaterLevelEpsilon,
                                        $"{ctx}: Lair building {p.Kind} not level at ({x},{z})");
                        }
                        else if (SiteCatalog.IsWalkableLairProp(p.Kind))
                        {
                            Assert.IsTrue(nav.Walkable(p.X, p.Z), $"{ctx}: Walkable lair prop {p.Kind} must stay walkable");
                            Assert.IsFalse(nav.BlocksSight(p.X, p.Z), $"{ctx}: Walkable lair prop {p.Kind} must not block sight");
                        }
                    }

                    if (kind == LairSiteKind.StoneFort || kind == LairSiteKind.BanditCamp)
                        Assert.IsTrue(SiteCatalog.HasAtLeastTwoWaysIntoLair(map, camp.X, camp.Z),
                            $"{ctx}: {kind} must have at least two ways in");
                }
            }
        }

        [Test]
        public void AllClearingSitesAppearInMeadowOver120SeedsAndKeepGuarantees()
        {
            var clearingTags = new[] { "path", "stream", "clearing", "herbs", "rocks" };
            var seen = new Dictionary<ClearingSiteKind, int>();

            for (int seed = 0; seed < MeadowClearingVarietySeedCount; seed++)
            {
                var map = MeadowGenerator.Generate(clearingTags, seed, out bool valid, out int attempts);
                string ctx = $"meadow_clearing_dist seed={seed}";
                Assert.IsTrue(valid, $"{ctx}: Meadow failed validation after {attempts} attempts");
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
                AssertBuildingPropsMatchGrid(map, MeadowTuning.Border, dist, ctx);

                float clearH = nav.HeightAt(spot.X, spot.Z);
                foreach (var p in map.Props)
                {
                    if (SiteCatalog.IsClearingBuildingProp(p.Kind))
                    {
                        SiteCatalog.PropBounds(p, out int minX, out int maxX, out int minZ, out int maxZ);
                        for (int z = minZ; z <= maxZ; z++)
                            for (int x = minX; x <= maxX; x++)
                                Assert.AreEqual(clearH, nav.HeightAt(x, z), MeadowTuning.WaterLevelEpsilon,
                                    $"{ctx}: Clearing building {p.Kind} not level at ({x},{z})");
                    }
                    else if (SiteCatalog.IsWalkableClearingProp(p.Kind))
                    {
                        Assert.IsTrue(nav.Walkable(p.X, p.Z), $"{ctx}: Walkable clearing prop {p.Kind} must stay walkable");
                        Assert.IsFalse(nav.BlocksSight(p.X, p.Z), $"{ctx}: Walkable clearing prop {p.Kind} must not block sight");
                    }
                }
            }

            foreach (ClearingSiteKind kind in Enum.GetValues(typeof(ClearingSiteKind)))
                Assert.IsTrue(seen.TryGetValue(kind, out int count) && count > 0,
                    $"Clearing site {kind} never appeared in meadow across {MeadowClearingVarietySeedCount} seeds");

            foreach (ClearingSiteKind kind in Enum.GetValues(typeof(ClearingSiteKind)))
            {
                for (int seed = 0; seed < MeadowForcedSiteSeedCount; seed++)
                {
                    var map = MeadowGenerator.Generate(clearingTags, seed, out bool valid, out int attempts, null, null, null, kind);
                    string ctx = $"meadow_clearing_{kind} seed={seed}";
                    Assert.IsTrue(valid, $"{ctx}: Meadow failed validation after {attempts} attempts");
                    Assert.AreEqual(kind, map.ClearingSite, ctx);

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
                    AssertBuildingPropsMatchGrid(map, MeadowTuning.Border, dist, ctx);

                    float clearH = nav.HeightAt(spot.X, spot.Z);
                    foreach (var p in map.Props)
                    {
                        if (SiteCatalog.IsClearingBuildingProp(p.Kind))
                        {
                            SiteCatalog.PropBounds(p, out int minX, out int maxX, out int minZ, out int maxZ);
                            for (int z = minZ; z <= maxZ; z++)
                                for (int x = minX; x <= maxX; x++)
                                    Assert.AreEqual(clearH, nav.HeightAt(x, z), MeadowTuning.WaterLevelEpsilon,
                                        $"{ctx}: Clearing building {p.Kind} not level at ({x},{z})");
                        }
                        else if (SiteCatalog.IsWalkableClearingProp(p.Kind))
                        {
                            Assert.IsTrue(nav.Walkable(p.X, p.Z), $"{ctx}: Walkable clearing prop {p.Kind} must stay walkable");
                            Assert.IsFalse(nav.BlocksSight(p.X, p.Z), $"{ctx}: Walkable clearing prop {p.Kind} must not block sight");
                        }
                    }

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
                        Assert.GreaterOrEqual(map.Props.Count(p => p.Kind == ForestPropKind.Woodpile), MinWoodcutterWoodpiles, ctx);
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

        static bool TryColumnStreamCenterZ(ForestMap map, int x, out float centerZ)
        {
            int h = map.Nav.Height;
            int sum = 0, count = 0;
            for (int z = MeadowTuning.Border; z < h - MeadowTuning.Border; z++)
            {
                if (map.At(x, z) == ForestGround.Shallow)
                {
                    sum += z;
                    count++;
                }
            }
            if (count == 0) { centerZ = 0f; return false; }
            centerZ = sum / (float)count;
            return true;
        }
    }
}
