using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class WolfDenTests
    {
        const int SampleSeeds = 40;
        const int RegressionSeeds = 10;
        const int MinDenSeedsRequired = 24; // 60% of 40

        static readonly string[] ForestProvides =
            { "river", "stream", "bridge", "path", "farm", "clearing", "trees", "herbs", "rocks" };

        static readonly string[] MeadowProvides =
            { "path", "stream", "farm", "ruins", "clearing", "herbs", "rocks", "unknown_tag_ignored" };

        static readonly (int dx, int dz)[] Dir8 =
        {
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1),
        };

        [Test]
        public void ForestMapsPlaceDeterministicValidWolfDenAcross40Seeds()
        {
            int denCount = 0;
            for (int seed = 0; seed < SampleSeeds; seed++)
            {
                var a = ForestGenerator.Generate(ForestProvides, seed);
                var b = ForestGenerator.Generate(ForestProvides, seed);
                string ctx = $"forest seed={seed}";

                AssertDeterminism(a, b, ctx);
                // The generator itself leaves a few sealed pockets on some seeds: the den must not add any.
                WolfDens.Disabled = true;
                int baseline;
                try { baseline = CountUnreachableWalkable(ForestGenerator.Generate(ForestProvides, seed).Nav); }
                finally { WolfDens.Disabled = false; }
                AssertValidForestMap(a, ctx, baseline);
                if (AssertWolfDenGeometryAndReachability(a, ctx))
                    denCount++;
            }

            Assert.GreaterOrEqual(denCount, MinDenSeedsRequired,
                $"Expected wolf den in at least {MinDenSeedsRequired}/{SampleSeeds} forest seeds, got {denCount}");
        }

        [Test]
        public void MeadowMapsPlaceDeterministicValidWolfDenAcross40Seeds()
        {
            int denCount = 0;
            for (int seed = 0; seed < SampleSeeds; seed++)
            {
                var a = MeadowGenerator.Generate(MeadowProvides, seed, out bool validA, out _);
                var b = MeadowGenerator.Generate(MeadowProvides, seed, out bool validB, out _);
                string ctx = $"meadow seed={seed}";

                Assert.IsTrue(validA, $"{ctx}: first generation must be valid");
                Assert.IsTrue(validB, $"{ctx}: second generation must be valid");
                AssertDeterminism(a, b, ctx);
                AssertValidMeadowMap(a, ctx);
                if (AssertWolfDenGeometryAndReachability(a, ctx))
                    denCount++;
            }

            Assert.GreaterOrEqual(denCount, MinDenSeedsRequired,
                $"Expected wolf den in at least {MinDenSeedsRequired}/{SampleSeeds} meadow seeds, got {denCount}");
        }

        [Test]
        public void OldMapsOutsideDenBoxDoNotChangeAcross10Seeds()
        {
            for (int seed = 0; seed < RegressionSeeds; seed++)
            {
                var withDenForest = ForestGenerator.Generate(ForestProvides, seed);
                ForestMap withoutDenForest;
                WolfDens.Disabled = true;
                try { withoutDenForest = ForestGenerator.Generate(ForestProvides, seed); }
                finally { WolfDens.Disabled = false; }
                AssertGroundIdenticalOutsideDenBox(withDenForest, withoutDenForest, $"forest seed={seed}");

                var withDenMeadow = MeadowGenerator.Generate(MeadowProvides, seed, out bool v1, out _);
                ForestMap withoutDenMeadow;
                bool v2;
                WolfDens.Disabled = true;
                try { withoutDenMeadow = MeadowGenerator.Generate(MeadowProvides, seed, out v2, out _); }
                finally { WolfDens.Disabled = false; }
                Assert.IsTrue(v1 && v2, $"meadow seed={seed}: both runs should be valid");
                AssertGroundIdenticalOutsideDenBox(withDenMeadow, withoutDenMeadow, $"meadow seed={seed}");
            }
        }

        static void AssertGroundIdenticalOutsideDenBox(ForestMap withDen, ForestMap withoutDen, string ctx)
        {
            int w = withDen.Nav.Width, h = withDen.Nav.Height;
            bool hasBox = TryGetDenBox(withDen, out int minX, out int maxX, out int minZ, out int maxZ);

            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    if (hasBox && x >= minX && x <= maxX && z >= minZ && z <= maxZ)
                        continue;
                    Assert.AreEqual(withoutDen.At(x, z), withDen.At(x, z),
                        $"{ctx}: ground differed outside den box at ({x},{z})");
                }
        }

        static void AssertDeterminism(ForestMap a, ForestMap b, string ctx)
        {
            Assert.AreEqual(a.Ground, b.Ground, $"{ctx}: Ground differed");
            Assert.AreEqual(a.Props.Count, b.Props.Count, $"{ctx}: Prop count differed");
            for (int i = 0; i < a.Props.Count; i++)
            {
                Assert.AreEqual(a.Props[i].Kind, b.Props[i].Kind, ctx);
                Assert.AreEqual(a.Props[i].X, b.Props[i].X, ctx);
                Assert.AreEqual(a.Props[i].Z, b.Props[i].Z, ctx);
                Assert.AreEqual(a.Props[i].Width, b.Props[i].Width, ctx);
                Assert.AreEqual(a.Props[i].Depth, b.Props[i].Depth, ctx);
                Assert.AreEqual(a.Props[i].Turn, b.Props[i].Turn, 1e-6f, ctx);
            }
            Assert.AreEqual(a.Spots.Count, b.Spots.Count, $"{ctx}: Spot count differed");
            for (int i = 0; i < a.Spots.Count; i++)
            {
                Assert.AreEqual(a.Spots[i].Kind, b.Spots[i].Kind, ctx);
                Assert.AreEqual(a.Spots[i].X, b.Spots[i].X, ctx);
                Assert.AreEqual(a.Spots[i].Z, b.Spots[i].Z, ctx);
            }
        }

        static bool AssertWolfDenGeometryAndReachability(ForestMap map, string ctx)
        {
            var denSpots = map.SpotsOf(ForestSpotKind.Den);
            Assert.LessOrEqual(denSpots.Count, 1, $"{ctx}: At most one Den spot allowed");
            if (denSpots.Count == 0) return false;

            var den = denSpots[0];
            var nav = map.Nav;
            var dist = FloodFillNoCornerCutting(nav);
            int w = nav.Width;

            Assert.IsTrue(nav.Walkable(den.X, den.Z), $"{ctx}: Den spot must be walkable");
            Assert.GreaterOrEqual(dist[den.Z * w + den.X], 0, $"{ctx}: Den spot must be reachable");

            var ent = map.SpotsOf(ForestSpotKind.Entrance)[0];
            int dxEnt = den.X - ent.X, dzEnt = den.Z - ent.Z;
            Assert.GreaterOrEqual(dxEnt * dxEnt + dzEnt * dzEnt,
                WolfDenTuning.MinEntranceDistance * WolfDenTuning.MinEntranceDistance,
                $"{ctx}: Den spot must be >= {WolfDenTuning.MinEntranceDistance} cells from entrance");

            var outcrop = FindDenOutcrop(map, den);
            Assert.IsTrue(WolfDens.TryGetDen(map, out var found, out _, out var hollow), $"{ctx}: TryGetDen must find the den");
            Assert.AreSame(outcrop, found, ctx);
            Assert.AreEqual(WolfDenTuning.HollowWidth * WolfDenTuning.HollowDepth, (hollow.X1 - hollow.X0 + 1) * (hollow.Z1 - hollow.Z0 + 1), $"{ctx}: hollow size");
            Assert.That(den.X, Is.InRange(hollow.X0, hollow.X1), $"{ctx}: the pack sleeps inside the hollow");
            Assert.That(den.Z, Is.InRange(hollow.Z0, hollow.Z1), $"{ctx}: the pack sleeps inside the hollow");
            GetShellBounds(map, outcrop, out int fMinX, out int fMaxX, out int fMinZ, out int fMaxZ);
            Assert.AreEqual(WolfDenTuning.Width * WolfDenTuning.Depth, (fMaxX - fMinX + 1) * (fMaxZ - fMinZ + 1), $"{ctx}: shell size");
            for (int z = fMinZ; z <= fMaxZ; z++)
                for (int x = fMinX; x <= fMaxX; x++)
                {
                    bool inHollow = x >= hollow.X0 && x <= hollow.X1 && z >= hollow.Z0 && z <= hollow.Z1;
                    if (inHollow)
                    {
                        Assert.IsTrue(nav.Walkable(x, z), $"{ctx}: Hollow ({x},{z}) must be walkable");
                        Assert.GreaterOrEqual(dist[z * w + x], 0, $"{ctx}: Hollow ({x},{z}) must be reachable");
                        Assert.AreEqual(ForestGround.Trail, map.At(x, z), $"{ctx}: Hollow ({x},{z}) must be dirt");
                        continue;
                    }
                    Assert.IsFalse(nav.Walkable(x, z), $"{ctx}: Wall ({x},{z}) must not be walkable");
                    Assert.AreEqual(ForestGround.Building, map.At(x, z), $"{ctx}: Wall ({x},{z}) must be Building");
                }

            var stash = WolfDens.StashLoot(map);
            Assert.That(stash.Count, Is.InRange(2, 3), $"{ctx}: prey remains, coins and maybe a trinket");
            foreach (var n in stash)
            {
                Assert.That(n.X, Is.InRange(hollow.X0, hollow.X1), $"{ctx}: stash inside the hollow");
                Assert.That(n.Z, Is.InRange(hollow.Z0, hollow.Z1), $"{ctx}: stash inside the hollow");
                Assert.IsFalse(n.X == den.X && n.Z == den.Z, $"{ctx}: stash off the sleeping spot");
                Assert.IsTrue(n.Copper > 0 || n.Contents.Count == 1, $"{ctx}: each stash node holds something");
            }

            GetApronBounds(map, outcrop, out int aMinX, out int aMaxX, out int aMinZ, out int aMaxZ);
            for (int z = aMinZ; z <= aMaxZ; z++)
                for (int x = aMinX; x <= aMaxX; x++)
                {
                    Assert.IsTrue(nav.Walkable(x, z), $"{ctx}: Apron ({x},{z}) must be walkable");
                    Assert.GreaterOrEqual(dist[z * w + x], 0, $"{ctx}: Apron ({x},{z}) must be reachable");
                    Assert.AreEqual(ForestGround.Trail, map.At(x, z), $"{ctx}: Apron ({x},{z}) must be Trail");
                }

            int bonesInApron = 0;
            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                if (p.Kind != ForestPropKind.Bones) continue;
                if (p.X >= aMinX && p.X <= aMaxX && p.Z >= aMinZ && p.Z <= aMaxZ)
                {
                    bonesInApron++;
                    Assert.IsTrue(nav.Walkable(p.X, p.Z), $"{ctx}: Den bones must be walkable");
                }
            }
            Assert.That(bonesInApron, Is.InRange(WolfDenTuning.MinBones, WolfDenTuning.MaxBones),
                $"{ctx}: Expected {WolfDenTuning.MinBones}-{WolfDenTuning.MaxBones} bones on apron");

            return true;
        }

        static ForestProp FindDenOutcrop(ForestMap map, ForestSpot den)
        {
            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                if (p.Kind != ForestPropKind.CaveOutcrop) continue;
                var door = SiteCatalog.DoorCell(p);
                if (Math.Abs(door.X - den.X) + Math.Abs(door.Z - den.Z) <= 2)
                    return p;
            }
            Assert.Fail($"No CaveOutcrop prop found for Den spot ({den.X},{den.Z})");
            return default;
        }

        // The whole den shell: the back-wall outcrop, the side walls and the hollow between them.
        static void GetShellBounds(ForestMap map, ForestProp outcrop, out int minX, out int maxX, out int minZ, out int maxZ)
        {
            SiteCatalog.PropBounds(outcrop, out minX, out maxX, out minZ, out maxZ);
            Assert.IsTrue(WolfDens.TryGetDen(map, out _, out _, out var hollow));
            minX = Math.Min(minX, hollow.X0); maxX = Math.Max(maxX, hollow.X1);
            minZ = Math.Min(minZ, hollow.Z0); maxZ = Math.Max(maxZ, hollow.Z1);
        }

        static bool TryGetDenBox(ForestMap map, out int minX, out int maxX, out int minZ, out int maxZ)
        {
            minX = maxX = minZ = maxZ = 0;
            var dens = map.SpotsOf(ForestSpotKind.Den);
            if (dens.Count == 0) return false;
            var outcrop = FindDenOutcrop(map, dens[0]);
            GetShellBounds(map, outcrop, out int fMinX, out int fMaxX, out int fMinZ, out int fMaxZ);
            GetApronBounds(map, outcrop, out int aMinX, out int aMaxX, out int aMinZ, out int aMaxZ);
            minX = Math.Min(fMinX, aMinX);
            maxX = Math.Max(fMaxX, aMaxX);
            minZ = Math.Min(fMinZ, aMinZ);
            maxZ = Math.Max(fMaxZ, aMaxZ);
            return true;
        }

        static void GetApronBounds(ForestMap map, ForestProp outcrop, out int minX, out int maxX, out int minZ, out int maxZ)
        {
            GetShellBounds(map, outcrop, out int fMinX, out int fMaxX, out int fMinZ, out int fMaxZ);
            int half = (WolfDenTuning.ApronWidth - 1) / 2, cx = (fMinX + fMaxX) / 2, cz = (fMinZ + fMaxZ) / 2;
            switch (SiteCatalog.TurnToFacing(outcrop.Turn))
            {
                case SiteFacing.North:
                    minX = cx - half; maxX = cx + half; minZ = fMaxZ + 1; maxZ = fMaxZ + WolfDenTuning.ApronDepth; break;
                case SiteFacing.South:
                    minX = cx - half; maxX = cx + half; minZ = fMinZ - WolfDenTuning.ApronDepth; maxZ = fMinZ - 1; break;
                case SiteFacing.East:
                    minX = fMaxX + 1; maxX = fMaxX + WolfDenTuning.ApronDepth; minZ = cz - half; maxZ = cz + half; break;
                default:
                    minX = fMinX - WolfDenTuning.ApronDepth; maxX = fMinX - 1; minZ = cz - half; maxZ = cz + half; break;
            }
        }

        static int CountUnreachableWalkable(CaveMap nav)
        {
            var dist = FloodFillNoCornerCutting(nav);
            int bad = 0;
            for (int z = 0; z < nav.Height; z++)
                for (int x = 0; x < nav.Width; x++)
                    if (nav.Walkable(x, z) && dist[z * nav.Width + x] < 0) bad++;
            return bad;
        }

        static void AssertValidForestMap(ForestMap map, string ctx, int allowedUnreachable)
        {
            var nav = map.Nav;
            var dist = FloodFillNoCornerCutting(nav);
            int w = nav.Width, h = nav.Height;
            int walkable = 0;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                    if (nav.Walkable(x, z)) walkable++;
            Assert.LessOrEqual(CountUnreachableWalkable(nav), allowedUnreachable, $"{ctx}: den added unreachable walkable cells");

            float share = walkable / (float)(w * h);
            Assert.That(share, Is.InRange(ForestTuning.MinWalkableShare, ForestTuning.MaxWalkableShare), ctx);
            Assert.IsTrue(SiteCatalog.BuildingPropsMatchGrid(map), $"{ctx}: BuildingPropsMatchGrid failed");
            for (int i = 0; i < map.Props.Count; i++)
                if (SiteCatalog.HasDoor(map.Props[i].Kind))
                {
                    var door = SiteCatalog.DoorCell(map.Props[i]);
                    Assert.IsTrue(nav.Walkable(door.X, door.Z), $"{ctx}: Door unreachable");
                    Assert.GreaterOrEqual(dist[door.Z * w + door.X], 0, $"{ctx}: Door unreachable");
                }
            for (int i = 0; i < map.Spots.Count; i++)
            {
                var s = map.Spots[i];
                Assert.IsTrue(nav.Walkable(s.X, s.Z), $"{ctx}: Spot {s.Kind} not walkable");
                Assert.GreaterOrEqual(dist[s.Z * w + s.X], 0, $"{ctx}: Spot {s.Kind} unreachable");
            }
        }

        static void AssertValidMeadowMap(ForestMap map, string ctx)
        {
            var nav = map.Nav;
            var dist = FloodFillNoCornerCutting(nav);
            int w = nav.Width, h = nav.Height;
            int walkable = 0, tallGrass = 0;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    if (nav.Walkable(x, z))
                    {
                        walkable++;
                        Assert.GreaterOrEqual(dist[z * w + x], 0, $"{ctx}: Walkable cell ({x},{z}) unreachable");
                        if (map.At(x, z) == ForestGround.TallGrass) tallGrass++;
                    }
                }

            Assert.GreaterOrEqual(walkable / (float)(w * h), MeadowTuning.MinWalkableShare, ctx);
            Assert.That(tallGrass / (float)walkable,
                Is.InRange(MeadowTuning.MinTallGrassShare, MeadowTuning.MaxTallGrassShare), ctx);
            Assert.IsTrue(SiteCatalog.BuildingPropsMatchGrid(map), $"{ctx}: BuildingPropsMatchGrid failed");
            for (int i = 0; i < map.Props.Count; i++)
                if (SiteCatalog.HasDoor(map.Props[i].Kind))
                {
                    var door = SiteCatalog.DoorCell(map.Props[i]);
                    Assert.IsTrue(nav.Walkable(door.X, door.Z), $"{ctx}: Door not walkable");
                    Assert.GreaterOrEqual(dist[door.Z * w + door.X], 0, $"{ctx}: Door unreachable");
                }
            for (int i = 0; i < map.Spots.Count; i++)
            {
                var s = map.Spots[i];
                Assert.IsTrue(nav.Walkable(s.X, s.Z), $"{ctx}: Spot {s.Kind} not walkable");
                Assert.GreaterOrEqual(dist[s.Z * w + s.X], 0, $"{ctx}: Spot {s.Kind} unreachable");
            }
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
                    int nx = cx + Dir8[i].dx, nz = cz + Dir8[i].dz;
                    if (!nav.InBounds(nx, nz) || !nav.Walkable(nx, nz)) continue;
                    if (Dir8[i].dx != 0 && Dir8[i].dz != 0
                        && (!nav.Walkable(cx + Dir8[i].dx, cz) || !nav.Walkable(cx, cz + Dir8[i].dz)))
                        continue;
                    int idx = nz * w + nx;
                    if (dist[idx] >= 0) continue;
                    dist[idx] = d + 1;
                    queue.Enqueue((nx, nz));
                }
            }
            return dist;
        }
    }
}
