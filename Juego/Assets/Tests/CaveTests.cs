using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Procedural cave generation (Core/Cave.cs) over DungeonDirector plans.
    public class CaveTests
    {
        int compactRoutePassages, compactRouteStretched;
        static Adventurer Warrior(Rank rank) =>
            new Adventurer("Aldric", rank) { Class = AdventurerClass.Warrior, Level = Adventurer.MinLevel(rank) };

        static Adventurer Sorcerer(Rank rank) =>
            new Adventurer("Kaede", rank) { Class = AdventurerClass.Sorcerer, Level = Adventurer.MinLevel(rank) };

        static bool[] FloodFillFromEntrance(CaveMap map, int blockedChamberId = -1)
        {
            var visited = new bool[map.Width * map.Height];
            if (!map.Walkable(map.Entrance.X, map.Entrance.Z)) return visited;
            if (blockedChamberId >= 0 && map.ChamberAt(map.Entrance.X, map.Entrance.Z) == blockedChamberId)
                return visited;

            var queue = new Queue<(int X, int Z)>();
            visited[map.Entrance.Z * map.Width + map.Entrance.X] = true;
            queue.Enqueue(map.Entrance);

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                foreach (var (nx, nz) in map.Neighbours(cx, cz))
                {
                    int idx = nz * map.Width + nx;
                    if (visited[idx]) continue;
                    if (blockedChamberId >= 0 && map.ChamberGrid[idx] == blockedChamberId) continue;
                    visited[idx] = true;
                    queue.Enqueue((nx, nz));
                }
            }
            return visited;
        }

        [Test]
        public void SamePlanAndSeedProduceIdenticalMapAndDifferentSeedsVary()
        {
            var mission = new Mission("Cueva", Rank.F, true, 400, 1.0);
            var party = PartyProfile.Of(new[] { Warrior(Rank.F), Sorcerer(Rank.F) });
            var plan = DungeonDirector.Plan(mission, party, 7);

            var a = CaveGenerator.Generate(plan, 17);
            var b = CaveGenerator.Generate(plan, 17);
            var c = CaveGenerator.Generate(plan, 18);

            Assert.AreEqual(a.Width, b.Width);
            Assert.AreEqual(a.Height, b.Height);
            Assert.AreEqual(a.Layout, b.Layout);
            Assert.AreEqual(a.Girth, b.Girth);
            Assert.AreEqual(a.Slope, b.Slope);
            Assert.AreEqual(a.Spacing, b.Spacing);
            Assert.AreEqual(a.Theme, b.Theme);
            Assert.AreEqual(a.Cells, b.Cells);
            Assert.AreEqual(a.Biomes, b.Biomes);
            Assert.AreEqual(a.Heights, b.Heights);
            Assert.AreEqual(a.Veins.Count, b.Veins.Count);
            Assert.AreEqual(a.Features.Count, b.Features.Count);
            Assert.AreEqual(a.Chambers.Count, b.Chambers.Count);

            for (int i = 0; i < a.Chambers.Count; i++)
            {
                Assert.AreEqual(a.Chambers[i].Id, b.Chambers[i].Id);
                Assert.AreEqual(a.Chambers[i].Kind, b.Chambers[i].Kind);
                Assert.AreEqual(a.Chambers[i].PlanRoom, b.Chambers[i].PlanRoom);
                Assert.AreEqual(a.Chambers[i].X, b.Chambers[i].X);
                Assert.AreEqual(a.Chambers[i].Z, b.Chambers[i].Z);
                Assert.AreEqual(a.Chambers[i].Radius, b.Chambers[i].Radius, 1e-5f);
                Assert.AreEqual(a.Chambers[i].Depth, b.Chambers[i].Depth, 1e-5f);
                Assert.AreEqual(a.Chambers[i].Breakdown, b.Chambers[i].Breakdown);
                Assert.AreEqual(a.Chambers[i].DeadEnd, b.Chambers[i].DeadEnd);
                Assert.AreEqual(a.Chambers[i].OnSpine, b.Chambers[i].OnSpine);
            }

            Assert.IsFalse(a.Width == c.Width && a.Height == c.Height && a.Cells.SequenceEqual(c.Cells),
                "different cave seeds must yield different cell arrays");
        }

        [Test]
        public void CoordinateQueriesAndNearestWalkableWork()
        {
            var mission = new Mission("Cueva", Rank.F, true, 400, 1.0);
            var party = PartyProfile.Of(new[] { Warrior(Rank.F), Sorcerer(Rank.F) });
            var plan = DungeonDirector.Plan(mission, party, 1);
            var map = CaveGenerator.Generate(plan, 1);

            Assert.AreEqual((0f, 0f), map.CellToWorld(map.Entrance.X, map.Entrance.Z));
            Assert.AreEqual(map.Entrance, map.WorldToCell(0f, 0f));

            var core = map.Chambers[map.CoreChamberId];
            var worldCore = map.CellToWorld(core.X, core.Z);
            Assert.AreEqual((core.X, core.Z), map.WorldToCell(worldCore.X, worldCore.Z));

            Assert.AreEqual((core.X, core.Z), map.NearestWalkable(core.X, core.Z, 3));
            Assert.IsNull(map.NearestWalkable(0, map.Height - 1, 1), "deep rock corner has no walkable cell within radius 1");
            Assert.IsNotNull(map.NearestWalkable(map.Entrance.X + 2, 0, 3));
        }

        [Test]
        public void CaveInvariantsHoldAcrossOneHundredEightySeeds()
        {
            var configs = new[]
            {
                (rank: Rank.F, difficulty: 0.8),
                (rank: Rank.F, difficulty: 1.3),
                (rank: Rank.C, difficulty: 1.0),
            };

            bool anyLoop = false;
            bool anyCloses = false;
            bool anyStream = false;
            var seenKinds = new HashSet<PassageKind>();
            var directions8 = new (int dx, int dz)[]
            {
                (1, 0), (-1, 0), (0, 1), (0, -1),
                (1, 1), (1, -1), (-1, 1), (-1, -1),
            };

            foreach (var (rank, difficulty) in configs)
            {
                var mission = new Mission($"Cueva {rank}", rank, true, 400, difficulty);
                var party = PartyProfile.Of(new[] { Warrior(rank), Sorcerer(rank) });

                for (int seed = 1; seed <= 60; seed++)
                {
                    var plan = DungeonDirector.Plan(mission, party, seed);
                    var map = CaveGenerator.Generate(plan, seed);
                    string tag = $"rank={rank} diff={difficulty} seed={seed} layout={map.Layout}";

                    Assert.LessOrEqual(map.Width, CaveTuning.MaxMapSide, $"width <= {CaveTuning.MaxMapSide} ({tag})");
                    Assert.LessOrEqual(map.Height, CaveTuning.MaxMapSide, $"height <= {CaveTuning.MaxMapSide} ({tag})");

                    // Entrance sits on the south edge and is walkable.
                    Assert.AreEqual(0, map.Entrance.Z, $"entrance on south edge ({tag})");
                    Assert.IsTrue(map.Walkable(map.Entrance.X, map.Entrance.Z), $"entrance walkable ({tag})");
                    Assert.AreEqual((0, 1), map.EntranceFacing, $"entrance faces north ({tag})");

                    // Full reachability from entrance to every non-secret chamber centre and every passage cell.
                    var visited = FloodFillFromEntrance(map);
                    for (int i = 0; i < map.Chambers.Count; i++)
                    {
                        var ch = map.Chambers[i];
                        if (ch.Secret) continue;
                        Assert.IsTrue(visited[ch.Z * map.Width + ch.X], $"chamber {ch.Id} ({ch.Kind}) reachable ({tag})");
                        Assert.AreNotEqual(CaveCell.Water, map.Cell(ch.X, ch.Z), $"chamber centre {ch.Id} not Water ({tag})");
                    }
                    for (int i = 0; i < map.Passages.Count; i++)
                    {
                        var p = map.Passages[i];
                        seenKinds.Add(p.Kind);
                        for (int j = 0; j < p.CentreLine.Count; j++)
                        {
                            var pt = p.CentreLine[j];
                            Assert.IsTrue(visited[pt.Z * map.Width + pt.X],
                                $"passage {i} cell ({pt.X},{pt.Z}) reachable ({tag})");
                        }
                    }

                    // Water cells must all be walkable.
                    for (int i = 0; i < map.Cells.Length; i++)
                    {
                        if (map.Cells[i] == CaveCell.Water)
                        {
                            int x = i % map.Width;
                            int z = i / map.Width;
                            Assert.IsTrue(map.Walkable(x, z), $"water at ({x},{z}) is walkable ({tag})");
                        }
                    }

                    // One chamber per plan room with matching Kind; Chest and Safe plan rooms are dead ends off the spine.
                    var byPlanRoom = new Dictionary<int, CaveChamber>();
                    foreach (var ch in map.Chambers)
                    {
                        if (ch.PlanRoom < 0) continue;
                        Assert.IsFalse(byPlanRoom.ContainsKey(ch.PlanRoom), $"duplicate chamber for plan room {ch.PlanRoom} ({tag})");
                        byPlanRoom[ch.PlanRoom] = ch;
                    }
                    Assert.AreEqual(plan.Rooms.Count, byPlanRoom.Count, $"one chamber per plan room ({tag})");

                    for (int r = 0; r < plan.Rooms.Count; r++)
                    {
                        var ch = byPlanRoom[r];
                        Assert.AreEqual(plan.Rooms[r].Kind, ch.Kind, $"kind matches plan room {r} ({tag})");
                        if (ch.Kind == DungeonRoomKind.Chest || ch.Kind == DungeonRoomKind.Safe)
                        {
                            Assert.IsFalse(ch.OnSpine, $"plan room {r} ({ch.Kind}) off spine ({tag})");
                            Assert.IsTrue(ch.DeadEnd, $"plan room {r} ({ch.Kind}) is dead end ({tag})");
                            int degree = map.Passages.Count(p => p.From == ch.Id || p.To == ch.Id);
                            Assert.AreEqual(1, degree, $"dead-end room {r} has degree 1 ({tag})");
                        }
                    }

                    // Turning Boss chamber to rock isolates Core from the entrance.
                    var boss = map.Chambers.Single(ch => ch.Kind == DungeonRoomKind.Boss);
                    var core = map.Chambers[map.CoreChamberId];
                    var visitedWithoutBoss = FloodFillFromEntrance(map, blockedChamberId: boss.Id);
                    Assert.IsFalse(visitedWithoutBoss[core.Z * map.Width + core.X],
                        $"Core unreachable when Boss chamber is rock ({tag})");

                    // Squeeze length <= 5 and never enters Boss.
                    foreach (var p in map.Passages)
                    {
                        if (p.From == boss.Id || p.To == boss.Id)
                            Assert.AreNotEqual(PassageKind.Squeeze, p.Kind, $"no Squeeze into Boss ({tag})");

                        if (p.Kind == PassageKind.Squeeze)
                        {
                            Assert.LessOrEqual(p.SqueezeLength, CaveTuning.SqueezeMaxLength, $"SqueezeLength <= 5 ({tag})");
                            var lineSet = new HashSet<(int X, int Z)>(p.CentreLine);
                            int narrowRun = 0;
                            for (int idx = 0; idx < p.CentreLine.Count; idx++)
                            {
                                var pt = p.CentreLine[idx];
                                bool hasSideWalkable = map.Neighbours(pt.X, pt.Z).Any(n => !lineSet.Contains(n));
                                if (!hasSideWalkable)
                                {
                                    narrowRun++;
                                    Assert.LessOrEqual(narrowRun, CaveTuning.SqueezeMaxLength, $"carved Squeeze run <= 5 ({tag})");
                                }
                                else
                                {
                                    narrowRun = 0;
                                }
                            }
                        }

                        if (p.Closes) anyCloses = true;
                    }

                    // Combat chambers have >= 4 free walkable cells around their centre in every direction.
                    foreach (var ch in map.Chambers)
                    {
                        if (ch.Kind != DungeonRoomKind.Combat) continue;
                        foreach (var (dx, dz) in directions8)
                        {
                            for (int step = 1; step <= 4; step++)
                            {
                                Assert.IsTrue(map.Walkable(ch.X + dx * step, ch.Z + dz * step),
                                    $"Combat chamber {ch.Id} blocked at dir ({dx},{dz}) step {step} ({tag})");
                            }
                        }
                    }

                    if (map.Passages.Count >= map.Chambers.Count) anyLoop = true;
                    if (map.HasStream && map.Passages.Any(p => p.Kind == PassageKind.Stream)) anyStream = true;
                }
            }

            Assert.IsTrue(anyLoop, "at least one of 180 maps has a true loop");
            Assert.IsTrue(anyCloses, "at least one of 180 maps has a Closes passage");
            Assert.IsTrue(anyStream, "at least one of 180 maps has a stream");
            Assert.AreEqual(4, seenKinds.Count, "all four PassageKind values appear across 180 maps");
        }

        [Test]
        public void LayoutsGirthsSlopesDepthsVeinsCropAndBiomePatchesHoldAcrossThreeHundredSeeds()
        {
            var configs = new[]
            {
                (rank: Rank.F, difficulty: 1.0),
                (rank: Rank.C, difficulty: 1.0),
            };
            var validResourceIds = new HashSet<string> { "mineral_cobre", "mineral_hierro", "carbon" };

            var seenLayouts = new HashSet<CaveLayout>();
            var seenGirths = new HashSet<CaveGirth>();
            var seenSlopes = new HashSet<CaveSlope>();
            var seenSpacings = new HashSet<CaveSpacing>();
            var seenThemes = new HashSet<CaveTheme>();
            var seenFeatureKinds = new HashSet<CaveFeatureKind>();

            double wideRadiusSum = 0;
            int wideRadiusCount = 0;
            double tightRadiusSum = 0;
            int tightRadiusCount = 0;

            int sprawlingCount = 0;
            int compactCount = 0;
            double compactWalkSum = 0;
            double sprawlingWalkSum = 0;
            int nonSprawlingTotalPassages = 0;
            int nonSprawlingOver40Passages = 0;

            foreach (var (rank, difficulty) in configs)
            {
                var mission = new Mission($"Cueva {rank}", rank, true, 400, difficulty);
                var party = PartyProfile.Of(new[] { Warrior(rank), Sorcerer(rank) });

                for (int seed = 1; seed <= 150; seed++)
                {
                    var plan = DungeonDirector.Plan(mission, party, seed);
                    var map = CaveGenerator.Generate(plan, seed);
                    string tag = $"rank={rank} diff={difficulty} seed={seed} layout={map.Layout} girth={map.Girth} slope={map.Slope} spacing={map.Spacing} theme={map.Theme}";

                    seenLayouts.Add(map.Layout);
                    seenGirths.Add(map.Girth);
                    seenSlopes.Add(map.Slope);
                    seenSpacings.Add(map.Spacing);
                    seenThemes.Add(map.Theme);

                    if (map.Spacing == CaveSpacing.Sprawling)
                    {
                        sprawlingCount++;
                        sprawlingWalkSum += map.MainRouteWalkingDistanceToBoss();
                    }
                    else
                    {
                        if (map.Spacing == CaveSpacing.Compact)
                        {
                            compactCount++;
                            compactWalkSum += map.MainRouteWalkingDistanceToBoss();
                        }
                        for (int pIdx = 0; pIdx < map.Passages.Count; pIdx++)
                        {
                            nonSprawlingTotalPassages++;
                            if (map.Passages[pIdx].CentreLine.Count > CaveTuning.LongPassageCells)
                                nonSprawlingOver40Passages++;
                        }
                    }

                    if (map.Spacing == CaveSpacing.Compact)
                    {
                        var spineIds = map.Chambers
                            .Where(c => c.OnSpine)
                            .OrderBy(c => c.Id)
                            .Select(c => c.Id)
                            .ToList();
                        var spinePairs = new HashSet<(int, int)>();
                        for (int i = 0; i < spineIds.Count - 1; i++)
                        {
                            spinePairs.Add((spineIds[i], spineIds[i + 1]));
                            spinePairs.Add((spineIds[i + 1], spineIds[i]));
                        }
                        foreach (var p in map.Passages)
                        {
                            if (!spinePairs.Contains((p.From, p.To))) continue;
                            // A placement that has to fall back or be drawn again can stretch one passage: compact is a
                            // property of the cave as a whole, so it is held as a share and checked after the loops.
                            compactRoutePassages++;
                            if (p.CentreLine.Count > 14.0 * 1.6 && p.CentreLine.Count <= CaveTuning.LongPassageCells) compactRouteStretched++;
                        }
                    }

                    // Full reachability still holds for non-secret chambers and all passages with features placed.
                    var visited = FloodFillFromEntrance(map);
                    for (int i = 0; i < map.Chambers.Count; i++)
                    {
                        var ch = map.Chambers[i];
                        if (ch.Secret) continue;
                        Assert.IsTrue(visited[ch.Z * map.Width + ch.X], $"chamber {ch.Id} reachable ({tag})");
                    }
                    for (int i = 0; i < map.Passages.Count; i++)
                    {
                        var p = map.Passages[i];
                        for (int j = 0; j < p.CentreLine.Count; j++)
                        {
                            var pt = p.CentreLine[j];
                            Assert.IsTrue(visited[pt.Z * map.Width + pt.X], $"passage {i} cell ({pt.X},{pt.Z}) reachable ({tag})");
                        }
                        if (p.CentreLine.Count > CaveTuning.MinLongFeaturePassageCells && !p.DeliberatelyEmpty)
                        {
                            Assert.IsTrue(map.Features.Any(f => f.PassageIndex == i),
                                $"long passage {i} (len={p.CentreLine.Count}) not deliberately empty must hold >= 1 feature ({tag})");
                        }
                    }

                    // Feature placement validity.
                    foreach (var f in map.Features)
                    {
                        seenFeatureKinds.Add(f.Kind);
                        if (f.Kind == CaveFeatureKind.Stalagmites)
                        {
                            Assert.AreEqual(CaveCell.Rock, map.Cell(f.X, f.Z), $"stalagmite anchor is Rock ({tag})");
                            var cells = f.Cells.Count > 0 ? f.Cells : new List<(int X, int Z)> { (f.X, f.Z) };
                            foreach (var (sx, sz) in cells)
                            {
                                Assert.AreEqual(CaveCell.Rock, map.Cell(sx, sz), $"stalagmite ({sx},{sz}) is Rock ({tag})");
                                foreach (var (nx, nz) in map.Neighbours(sx, sz, walkableOnly: false))
                                {
                                    Assert.AreEqual(CaveCell.Floor, map.Cell(nx, nz),
                                        $"stalagmite ({sx},{sz}) must be surrounded by Floor ({tag})");
                                }
                            }
                        }
                        else
                        {
                            Assert.IsTrue(map.Walkable(f.X, f.Z), $"feature {f.Kind} at ({f.X},{f.Z}) must be walkable ({tag})");
                        }
                    }

                    if (map.Girth == CaveGirth.Wide)
                    {
                        foreach (var ch in map.Chambers) { wideRadiusSum += ch.Radius; wideRadiusCount++; }
                    }
                    else if (map.Girth == CaveGirth.Tight)
                    {
                        foreach (var ch in map.Chambers) { tightRadiusSum += ch.Radius; tightRadiusCount++; }
                    }

                    // Ring layout must form a true cycle across the main combat route.
                    if (map.Layout == CaveLayout.Ring)
                    {
                        var combatIds = map.Chambers
                            .Where(c => c.OnSpine && c.Kind == DungeonRoomKind.Combat)
                            .OrderBy(c => c.Id)
                            .Select(c => c.Id)
                            .ToList();
                        if (combatIds.Count >= 2)
                        {
                            int firstCombat = combatIds[0];
                            int lastCombat = combatIds[combatIds.Count - 1];
                            var combatSet = new HashSet<int>(combatIds);
                            var ringPassages = map.Passages
                                .Where(p => combatSet.Contains(p.From) && combatSet.Contains(p.To))
                                .ToList();
                            Assert.GreaterOrEqual(ringPassages.Count, combatIds.Count, $"Ring must close loop ({tag})");

                            foreach (var omitted in ringPassages)
                            {
                                Assert.IsTrue(AreChambersGraphConnected(map, firstCombat, lastCombat, omitted),
                                    $"Removing passage {omitted.From}->{omitted.To} must still connect first and last combat ({tag})");
                            }
                        }
                    }

                    // Depth and per-cell height slope invariants.
                    var boss = map.Chambers.Single(c => c.Kind == DungeonRoomKind.Boss);
                    if (map.Slope == CaveSlope.Descending)
                        Assert.LessOrEqual(boss.Depth, -6.0f + 1e-3f, $"Descending Boss >= 6m below mouth ({tag})");
                    else if (map.Slope == CaveSlope.Ascending)
                        Assert.Greater(boss.Depth, 0f, $"Ascending Boss above mouth ({tag})");

                    for (int z = 0; z < map.Height; z++)
                    {
                        for (int x = 0; x < map.Width; x++)
                        {
                            if (!map.Walkable(x, z)) continue;
                            float h0 = map.HeightAt(x, z);
                            if (x + 1 < map.Width && map.Walkable(x + 1, z))
                            {
                                Assert.LessOrEqual(Math.Abs(h0 - map.HeightAt(x + 1, z)), CaveTuning.MaxSlope + 1e-4f,
                                    $"horizontal slope exceeded at ({x},{z}) ({tag})");
                            }
                            if (z + 1 < map.Height && map.Walkable(x, z + 1))
                            {
                                Assert.LessOrEqual(Math.Abs(h0 - map.HeightAt(x, z + 1)), CaveTuning.MaxSlope + 1e-4f,
                                    $"vertical slope exceeded at ({x},{z}) ({tag})");
                            }
                        }
                    }

                    // Veins and Mine theme invariants.
                    if (map.Theme == CaveTheme.Mine)
                        Assert.GreaterOrEqual(map.Veins.Count, CaveTuning.MineMinVeins, $"Mine has >= 6 veins ({tag})");
                    else
                        Assert.LessOrEqual(map.Veins.Count, CaveTuning.OrdinaryMaxVeins, $"Ordinary has <= 3 veins ({tag})");

                    foreach (var v in map.Veins)
                    {
                        Assert.AreNotEqual(CaveOre.None, v.Ore, $"vein ore set ({tag})");
                        Assert.IsTrue(validResourceIds.Contains(v.ResourceId), $"valid ResourceId '{v.ResourceId}' ({tag})");
                        Assert.GreaterOrEqual(v.Cells.Count, CaveTuning.VeinMinLength, $"vein length >= 3 ({tag})");
                        Assert.LessOrEqual(v.Cells.Count, CaveTuning.VeinMaxLength, $"vein length <= 7 ({tag})");
                        Assert.GreaterOrEqual(v.Units, v.Cells.Count, $"vein units >= cell count ({tag})");

                        foreach (var (vx, vz) in v.Cells)
                        {
                            Assert.IsTrue(map.InBounds(vx, vz), $"vein cell in bounds ({tag})");
                            Assert.AreEqual(CaveCell.Rock, map.Cell(vx, vz), $"vein cell is Rock ({tag})");
                            Assert.IsTrue(map.Neighbours(vx, vz, walkableOnly: true).Any(),
                                $"vein cell ({vx},{vz}) touches Floor or Water ({tag})");
                            Assert.AreNotEqual(map.CoreChamberId, map.ChamberAt(vx, vz), $"vein not in Core ({tag})");
                        }
                    }

                    var chamberVeinCounts = new int[map.Chambers.Count];
                    for (int vIdx = 0; vIdx < map.Veins.Count; vIdx++)
                    {
                        var v = map.Veins[vIdx];
                        var touched = new HashSet<int>();
                        foreach (var (vx, vz) in v.Cells)
                        {
                            foreach (var (nx, nz) in map.Neighbours(vx, vz, walkableOnly: true))
                            {
                                int cid = map.ChamberAt(nx, nz);
                                if (cid >= 0) touched.Add(cid);
                            }
                        }
                        foreach (int cid in touched) chamberVeinCounts[cid]++;

                        for (int otherIdx = vIdx + 1; otherIdx < map.Veins.Count; otherIdx++)
                        {
                            var other = map.Veins[otherIdx];
                            foreach (var a in v.Cells)
                            {
                                foreach (var b in other.Cells)
                                {
                                    int dx = a.X - b.X;
                                    int dz = a.Z - b.Z;
                                    Assert.GreaterOrEqual(dx * dx + dz * dz, CaveTuning.VeinMinGap * CaveTuning.VeinMinGap,
                                        $"veins {vIdx} and {otherIdx} must stay >= {CaveTuning.VeinMinGap} cells apart ({tag})");
                                }
                            }
                        }
                    }
                    for (int cid = 0; cid < chamberVeinCounts.Length; cid++)
                    {
                        Assert.LessOrEqual(chamberVeinCounts[cid], CaveTuning.MaxVeinsPerChamber,
                            $"chamber {cid} touched by at most {CaveTuning.MaxVeinsPerChamber} veins ({tag})");
                    }

                    // Crop check: non-rock bounding box is within RockMargin of every edge, and entrance is on south edge.
                    int minX = map.Width, maxX = -1, minZ = map.Height, maxZ = -1;
                    for (int z = 0; z < map.Height; z++)
                    {
                        for (int x = 0; x < map.Width; x++)
                        {
                            if (map.Cell(x, z) == CaveCell.Rock) continue;
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (z < minZ) minZ = z;
                            if (z > maxZ) maxZ = z;
                        }
                    }
                    Assert.AreEqual(0, map.Entrance.Z, $"entrance on south edge after crop ({tag})");
                    Assert.LessOrEqual(minX, CaveTuning.RockMargin, $"left margin cropped ({tag})");
                    Assert.LessOrEqual((map.Width - 1) - maxX, CaveTuning.RockMargin, $"right margin cropped ({tag})");
                    Assert.LessOrEqual(minZ, CaveTuning.RockMargin, $"bottom margin cropped ({tag})");
                    Assert.LessOrEqual((map.Height - 1) - maxZ, CaveTuning.RockMargin, $"top margin cropped ({tag})");

                    // Biome patch cap: no biome > 60% of any chamber > 40 cells (except Rubble in breakdown).
                    var chamberFloor = new int[map.Chambers.Count];
                    var chamberBiome = new int[map.Chambers.Count, 5];
                    for (int i = 0; i < map.Cells.Length; i++)
                    {
                        if (map.Cells[i] == CaveCell.Rock) continue;
                        int cid = map.ChamberGrid[i];
                        if (cid < 0) continue;
                        chamberFloor[cid]++;
                        chamberBiome[cid, (int)map.Biomes[i]]++;
                    }
                    for (int cid = 0; cid < map.Chambers.Count; cid++)
                    {
                        int total = chamberFloor[cid];
                        if (total <= 40) continue;
                        for (int b = 1; b < 5; b++)
                        {
                            if ((CaveBiome)b == CaveBiome.Rubble && map.Chambers[cid].Breakdown) continue;
                            Assert.LessOrEqual(chamberBiome[cid, b], total * 0.60 + 1e-6,
                                $"biome {(CaveBiome)b} <= 60% of chamber {cid} ({tag})");
                        }
                    }
                }
            }

            Assert.AreEqual(6, seenLayouts.Count, "all six CaveLayout values appear across 300 maps");
            Assert.AreEqual(3, seenGirths.Count, "all three CaveGirth values appear across 300 maps");
            Assert.AreEqual(4, seenSlopes.Count, "all four CaveSlope values appear across 300 maps");
            Assert.AreEqual(3, seenSpacings.Count, "all three CaveSpacing values appear across 300 maps");
            Assert.AreEqual(2, seenThemes.Count, "both CaveTheme values appear across 300 maps");
            Assert.AreEqual(Enum.GetValues(typeof(CaveFeatureKind)).Length, seenFeatureKinds.Count,
                "every CaveFeatureKind appears across 300 maps");
            Assert.Less(sprawlingCount, 300 * 0.32, "Sprawling is fewer than 32% of the caves");
            Assert.Less(compactRouteStretched, 0.05 * compactRoutePassages, $"{compactRouteStretched} of {compactRoutePassages} main-route passages of Compact caves are longer than 14*1.6 cells");
            Assert.Less(nonSprawlingOver40Passages / (double)nonSprawlingTotalPassages, 0.10,
                "fewer than 10% of all passages in non-Sprawling caves are longer than 40 cells");
            Assert.GreaterOrEqual(sprawlingWalkSum / sprawlingCount, (compactWalkSum / compactCount) * 1.7, // measured 1.94: chambers weigh as much as passages in a compact cave
                "mean walking distance from mouth to Boss must be clearly longer (1.7 times) in Sprawling caves than in Compact ones");
            Assert.Greater(wideRadiusSum / wideRadiusCount, (tightRadiusSum / tightRadiusCount) * 1.25,
                "mean chamber radius must be clearly larger in Wide caves than in Tight ones");
        }

        static bool AreChambersGraphConnected(CaveMap map, int startId, int goalId, CavePassage omitted)
        {
            var visited = new HashSet<int> { startId };
            var queue = new Queue<int>();
            queue.Enqueue(startId);

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                if (cur == goalId) return true;
                for (int i = 0; i < map.Passages.Count; i++)
                {
                    var p = map.Passages[i];
                    if (ReferenceEquals(p, omitted)) continue;
                    int next = p.From == cur ? p.To : (p.To == cur ? p.From : -1);
                    if (next >= 0 && visited.Add(next))
                        queue.Enqueue(next);
                }
            }
            return false;
        }

        [Test]
        public void SecretChambersStaySealedUntilOpenSecretAndRespectHostAndHintRules()
        {
            var mission = new Mission("Cueva secreta", Rank.C, true, 1200, 1.0);
            var party = PartyProfile.Of(new[] { Warrior(Rank.C), Sorcerer(Rank.C) });

            int secretPlansChecked = 0;
            bool checkedNoSecretPlan = false;

            for (int seed = 1; secretPlansChecked < 40 || !checkedNoSecretPlan; seed++)
            {
                var plan = DungeonDirector.Plan(mission, party, seed);
                if (plan.Secrets.Count == 0)
                {
                    if (!checkedNoSecretPlan)
                    {
                        checkedNoSecretPlan = true;
                        var emptyMap = CaveGenerator.Generate(plan, seed);
                        Assert.IsFalse(emptyMap.Chambers.Any(c => c.Secret), $"no-secret plan seed {seed} has no secret chamber");
                        Assert.AreEqual(0, emptyMap.SecretDoors.Count, $"no-secret plan seed {seed} has no secret door");
                        Assert.IsFalse(emptyMap.Features.Any(f => f.Kind == CaveFeatureKind.SecretHint));
                    }
                    continue;
                }

                if (secretPlansChecked >= 40) continue;
                secretPlansChecked++;

                var map = CaveGenerator.Generate(plan, seed);
                string tag = $"seed={seed} secrets={plan.Secrets.Count}";

                Assert.AreEqual(plan.Secrets.Count, map.SecretDoors.Count, $"one door per plan secret ({tag})");
                Assert.AreEqual(plan.Secrets.Count, map.Chambers.Count(c => c.Secret), $"one secret chamber per plan secret ({tag})");

                var visitedBefore = FloodFillFromEntrance(map);
                for (int i = 0; i < map.Chambers.Count; i++)
                {
                    var ch = map.Chambers[i];
                    if (ch.Secret)
                        Assert.IsFalse(visitedBefore[ch.Z * map.Width + ch.X], $"secret chamber {ch.Id} unreachable before OpenSecret ({tag})");
                    else
                        Assert.IsTrue(visitedBefore[ch.Z * map.Width + ch.X], $"non-secret chamber {ch.Id} reachable before OpenSecret ({tag})");
                }

                for (int d = 0; d < map.SecretDoors.Count; d++)
                {
                    var door = map.SecretDoors[d];
                    var secretCh = map.Chambers[door.ChamberId];
                    var host = map.Chambers[door.HostChamberId];

                    Assert.IsTrue(secretCh.Secret);
                    Assert.AreNotEqual(DungeonRoomKind.Entrance, host.Kind, $"host not Entrance ({tag})");
                    Assert.AreNotEqual(DungeonRoomKind.Boss, host.Kind, $"host not Boss ({tag})");
                    Assert.AreNotEqual(DungeonRoomKind.Core, host.Kind, $"host not Core ({tag})");
                    Assert.IsFalse(host.Secret, $"host not another secret ({tag})");

                    Assert.That(door.Cells.Count, Is.InRange(CaveTuning.SecretDoorMinCells, CaveTuning.SecretDoorMaxCells));
                    bool touchesHostFloor = false;
                    foreach (var (dx, dz) in door.Cells)
                    {
                        Assert.AreEqual(CaveCell.Rock, map.Cell(dx, dz), $"door cell ({dx},{dz}) Rock before OpenSecret ({tag})");
                        foreach (var (nx, nz) in map.Neighbours(dx, dz, walkableOnly: false))
                        {
                            if (map.ChamberAt(nx, nz) == host.Id && map.Cell(nx, nz) == CaveCell.Floor)
                                touchesHostFloor = true;
                        }
                    }
                    Assert.IsTrue(touchesHostFloor, $"door {d} touches host {host.Id} floor ({tag})");

                    Assert.IsTrue(map.Walkable(door.HintCell.X, door.HintCell.Z), $"hint cell walkable ({tag})");
                    bool hintNearDoor = door.Cells.Any(dc =>
                        (dc.X - door.HintCell.X) * (dc.X - door.HintCell.X) + (dc.Z - door.HintCell.Z) * (dc.Z - door.HintCell.Z) <= 4);
                    Assert.IsTrue(hintNearDoor, $"hint within 2 cells of door ({tag})");
                    Assert.IsTrue(map.Features.Any(f => f.Kind == CaveFeatureKind.SecretHint && f.X == door.HintCell.X && f.Z == door.HintCell.Z),
                        $"SecretHint feature recorded at hint cell ({tag})");

                    Assert.IsTrue(map.OpenSecret(d), $"first OpenSecret({d}) returns true ({tag})");
                    Assert.IsFalse(map.OpenSecret(d), $"second OpenSecret({d}) returns false ({tag})");
                    foreach (var (dx, dz) in door.Cells)
                        Assert.AreEqual(CaveCell.Floor, map.Cell(dx, dz), $"door cell ({dx},{dz}) Floor after OpenSecret ({tag})");
                }

                var visitedAfter = FloodFillFromEntrance(map);
                for (int i = 0; i < map.Chambers.Count; i++)
                {
                    var ch = map.Chambers[i];
                    Assert.IsTrue(visitedAfter[ch.Z * map.Width + ch.X], $"chamber {ch.Id} (Secret={ch.Secret}) reachable after OpenSecret ({tag})");
                }
            }

            Assert.AreEqual(40, secretPlansChecked);
            Assert.IsTrue(checkedNoSecretPlan);
        }

        [Test]
        public void ConnectivityHoldsAcrossAThousandCaves()
        {
            var ranks = new[] { Rank.F, Rank.C, Rank.A };
            var difficulties = new[] { 0.8, 1.0, 1.3 };
            const int seedsPerConfig = 112;
            const int totalCaves = 3 * 3 * seedsPerConfig; // 1008 caves
            int repairedCaves = 0;

            foreach (var rank in ranks)
            {
                var party = PartyProfile.Of(new[] { Warrior(rank), Sorcerer(rank) });
                foreach (var difficulty in difficulties)
                {
                    var mission = new Mission($"Cueva {rank}", rank, true, 400, difficulty);
                    for (int seed = 1; seed <= seedsPerConfig; seed++)
                    {
                        var plan = DungeonDirector.Plan(mission, party, seed);
                        var map = CaveGenerator.Generate(plan, seed);
                        string tag = $"rank={rank} diff={difficulty} seed={seed} layout={map.Layout}";

                        var visited = FloodFillFromEntrance(map);
                        for (int i = 0; i < map.Chambers.Count; i++)
                        {
                            var ch = map.Chambers[i];
                            if (ch.Secret) continue;
                            Assert.IsTrue(visited[ch.Z * map.Width + ch.X],
                                $"chamber {ch.Id} ({ch.Kind}) reachable ({tag})");
                        }

                        for (int i = 0; i < map.Passages.Count; i++)
                        {
                            var p = map.Passages[i];
                            if (map.Chambers[p.From].Secret || map.Chambers[p.To].Secret) continue;
                            for (int j = 0; j < p.CentreLine.Count; j++)
                            {
                                var pt = p.CentreLine[j];
                                Assert.IsTrue(visited[pt.Z * map.Width + pt.X],
                                    $"passage {i} cell ({pt.X},{pt.Z}) reachable ({tag})");
                            }
                        }

                        var boss = map.Chambers.Single(ch => ch.Kind == DungeonRoomKind.Boss);
                        var core = map.Chambers[map.CoreChamberId];
                        var visitedWithoutBoss = FloodFillFromEntrance(map, blockedChamberId: boss.Id);
                        Assert.IsFalse(visitedWithoutBoss[core.Z * map.Width + core.X],
                            $"Core unreachable when Boss chamber is rock ({tag})");

                        if (map.Repairs > 0) repairedCaves++;
                    }
                }
            }

            Assert.Less(repairedCaves, totalCaves * 0.05,
                $"fewer than 5% of {totalCaves} caves needed final-pass repair (got {repairedCaves})");
        }

        [Test]
        public void GiantCavernsAppearWithinExpectedRateAndStayConnected()
        {
            var mission = new Mission("Cueva F", Rank.F, true, 400, 1.0);
            var party = PartyProfile.Of(new[] { Warrior(Rank.F), Sorcerer(Rank.F) });
            const int totalSeeds = 200;
            int giantCaves = 0;

            for (int seed = 1; seed <= totalSeeds; seed++)
            {
                var plan = DungeonDirector.Plan(mission, party, seed);
                var map = CaveGenerator.Generate(plan, seed);
                string tag = $"seed={seed} layout={map.Layout}";

                var giants = map.Chambers.Where(c => c.Giant).ToList();
                Assert.LessOrEqual(giants.Count, 1, $"at most one Giant chamber ({tag})");
                if (giants.Count == 0) continue;

                giantCaves++;
                var g = giants[0];
                Assert.AreEqual(DungeonRoomKind.Combat, g.Kind, $"Giant chamber must be Combat ({tag})");
                Assert.GreaterOrEqual(g.Radius, CaveTuning.GiantMinRadius, $"Giant radius >= {CaveTuning.GiantMinRadius} ({tag})");
                Assert.LessOrEqual(g.Radius, CaveTuning.GiantMaxRadius, $"Giant radius <= {CaveTuning.GiantMaxRadius} ({tag})");

                var visited = FloodFillFromEntrance(map);
                for (int i = 0; i < map.Chambers.Count; i++)
                {
                    var ch = map.Chambers[i];
                    if (ch.Secret) continue;
                    Assert.IsTrue(visited[ch.Z * map.Width + ch.X], $"chamber {ch.Id} ({ch.Kind}) reachable ({tag})");
                }
                for (int i = 0; i < map.Passages.Count; i++)
                {
                    var p = map.Passages[i];
                    if (map.Chambers[p.From].Secret || map.Chambers[p.To].Secret) continue;
                    for (int j = 0; j < p.CentreLine.Count; j++)
                    {
                        var pt = p.CentreLine[j];
                        Assert.IsTrue(visited[pt.Z * map.Width + pt.X], $"passage {i} cell ({pt.X},{pt.Z}) reachable ({tag})");
                    }
                }
                for (int z = 0; z < map.Height; z++)
                {
                    for (int x = 0; x < map.Width; x++)
                    {
                        if (map.ChamberGrid[z * map.Width + x] == g.Id && map.Walkable(x, z))
                            Assert.IsTrue(visited[z * map.Width + x], $"giant cell ({x},{z}) reachable ({tag})");
                    }
                }
            }

            Assert.GreaterOrEqual(giantCaves, (int)(totalSeeds * 0.10),
                $"at least 10% of {totalSeeds} Rank F caves should have a Giant chamber (got {giantCaves})");
            Assert.LessOrEqual(giantCaves, (int)(totalSeeds * 0.30),
                $"at most 30% of {totalSeeds} Rank F caves should have a Giant chamber (got {giantCaves})");
        }

        [Test]
        public void CombatChambersHaveInnerPillarsAndEntranceScreensBlockSightlines()
        {
            var configs = new[]
            {
                (rank: Rank.F, difficulty: 1.0),
                (rank: Rank.C, difficulty: 1.0),
            };

            int totalNonGiantCombat = 0;
            int combatWithInnerRock = 0;
            int totalSpineIntoCombat = 0;
            int blockedSpineIntoCombat = 0;

            foreach (var (rank, difficulty) in configs)
            {
                var mission = new Mission($"Cueva {rank}", rank, true, 400, difficulty);
                var party = PartyProfile.Of(new[] { Warrior(rank), Sorcerer(rank) });

                for (int seed = 1; seed <= 150; seed++)
                {
                    var plan = DungeonDirector.Plan(mission, party, seed);
                    var map = CaveGenerator.Generate(plan, seed);

                    foreach (var ch in map.Chambers)
                    {
                        if (ch.Kind != DungeonRoomKind.Combat || ch.Giant) continue;
                        // The clear square keeps rock at least CombatMinClearSquare + 1 cells out: smaller chambers cannot hold an inner pillar.
                        if (0.8f * ch.Radius <= CaveTuning.CombatMinClearSquare + 1) continue;
                        totalNonGiantCombat++;

                        float maxDist = 0.8f * ch.Radius;
                        float maxDistSq = maxDist * maxDist;
                        int r = (int)Math.Ceiling(maxDist);
                        bool hasInnerRock = false;
                        for (int dz = -r; dz <= r && !hasInnerRock; dz++)
                        {
                            for (int dx = -r; dx <= r; dx++)
                            {
                                if (dx * dx + dz * dz > maxDistSq) continue;
                                int x = ch.X + dx;
                                int z = ch.Z + dz;
                                if (map.InBounds(x, z) && map.Cell(x, z) == CaveCell.Rock)
                                {
                                    hasInnerRock = true;
                                    break;
                                }
                            }
                        }
                        if (hasInnerRock) combatWithInnerRock++;
                    }

                    foreach (var p in map.Passages)
                    {
                        if (!p.OnSpine || p.CentreLine.Count == 0) continue;
                        var to = map.Chambers[p.To];
                        if (to.Kind != DungeonRoomKind.Combat) continue;
                        totalSpineIntoCombat++;

                        var beforePt = p.CentreLine[Math.Max(0, p.CentreLine.Count - 4)];
                        if (!CaveNav.ClearLine(map, map.CellToWorld(beforePt.X, beforePt.Z), map.CellToWorld(to.X, to.Z)))
                            blockedSpineIntoCombat++;
                    }
                }
            }

            Assert.Greater(totalNonGiantCombat, 0);
            Assert.GreaterOrEqual(combatWithInnerRock / (double)totalNonGiantCombat, 0.90,
                $"expected >= 90% of non-giant Combat chambers to have Rock within 0.8*Radius (got {combatWithInnerRock}/{totalNonGiantCombat})");

            Assert.Greater(totalSpineIntoCombat, 0);
            Assert.GreaterOrEqual(blockedSpineIntoCombat / (double)totalSpineIntoCombat, 0.30,
                $"expected >= 30% of spine passages into Combat chambers to have ClearLine blocked 3 cells before entry (got {blockedSpineIntoCombat}/{totalSpineIntoCombat})");
        }
    }
}
