using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public static class WolfDenTuning
    {
        // The den is a rocky hillside Width x Depth cells with a walk-in hollow HollowWidth x HollowDepth cut into the
        // middle of its face, where the pack sleeps and a few leftovers lie at the back. The rest is rock: a back block
        // across the whole width and a wing on each side of the hollow.
        public const int Width = 11;
        public const int Depth = 6;
        public const int HollowWidth = 3;
        public const int HollowDepth = 3;
        public const int WingWidth = (Width - HollowWidth) / 2;
        public const int BackDepth = Depth - HollowDepth;
        public const int ApronWidth = 5;
        public const int ApronDepth = 2;
        public const int MinEntranceDistance = 35;
        public const int MinPathClearance = 2;
        public const float OuterBandFraction = 0.28f;
        public const int MinOuterBandMargin = 10;
        public const int BehindScanDepth = 2;
        public const int Attempts = 40;
        public const int MinBones = 2;
        public const int MaxBones = 4;
        public const int MinWalkableApronFallback = 6;
        public const int StashCopperMin = 3, StashCopperMax = 12; // a dead traveller's purse
        public const double StashTrinketChance = 0.5;
        public static readonly string[] StashPreyIds = { "asta", "pluma" }; // what is left of the pack's prey
        public static readonly string[] StashTrinketIds = { "anillo_laton", "pulsera_cobre" };
        public const int SeedPrime = 7919;
        public const int DenSalt = 0x574F4C46;
    }

    public static class WolfDens
    {
        /// <summary>
        /// Disables wolf den placement when true (used by generator regression tests).
        /// </summary>
        public static bool Disabled;

        struct Candidate
        {
            public int Fx0, Fz0, Fw, Fd;
            public int Ax0, Az0, Aw, Ad;
            public int DoorX, DoorZ, DenX, DenZ;
            public SiteFacing Facing;
            public int ThicketBehind;
            public bool Tier2Carve;
        }

        struct BoxBackup
        {
            public int MinX, MaxX, MinZ, MaxZ;
            public ForestGround[] Ground;
            public CaveCell[] Cells;
            public bool[] SeeOver;
            public int[] ChamberGrid;
            public bool[] PropOccupied;
            public List<ForestProp> Props;
            public int SpotCount;
        }

        /// <summary>
        /// Places at most one wolf cave outcrop, dirt apron with bones, and Den spot using <paramref name="denRng"/>.
        /// </summary>
        public static bool TryPlace(ForestMap map, bool[] propOccupied, Random denRng) =>
            TryPlace(map, propOccupied, denRng, ForestTuning.Border, null);

        /// <summary>
        /// Places at most one wolf cave outcrop, dirt apron with bones, and Den spot, rolling back cleanly if
        /// reachability or map validation (<paramref name="extraValidate"/>) would fail.
        /// </summary>
        public static bool TryPlace(ForestMap map, bool[] propOccupied, Random denRng, int border, Func<bool> extraValidate)
        {
            if (Disabled || map == null || map.Nav == null || map.Ground == null || propOccupied == null || denRng == null)
                return false;

            var nav = map.Nav;
            int w = nav.Width, h = nav.Height, total = w * h;
            if (map.Ground.Length != total || propOccupied.Length != total) return false;

            var (entX, entZ) = FindEntrance(map, nav);
            var prevFlow = new CaveFlow(nav, entX, entZ, total);
            int prevReachable = CountReachable(nav, prevFlow);

            BuildMasks(map, w, h, total, out bool[] nearBlocked, out bool[] hasHardProp);
            CollectCandidates(map, propOccupied, prevFlow, nearBlocked, hasHardProp, entX, entZ, border,
                out var tier1, out var tier2);

            var pool = tier1.Count > 0 ? tier1 : tier2;
            if (pool.Count == 0) return false;

            Shuffle(pool, denRng);
            int sampleCount = Math.Min(pool.Count, WolfDenTuning.Attempts);
            var candidates = pool.GetRange(0, sampleCount);

            // Stable sort so preferred spots (more thicket behind) stay ahead while random tie order is kept.
            candidates.Sort((a, b) => b.ThicketBehind.CompareTo(a.ThicketBehind));

            for (int i = 0; i < candidates.Count; i++)
            {
                if (TryStampCandidate(map, propOccupied, denRng, border, entX, entZ, prevReachable, candidates[i], extraValidate))
                    return true;
            }

            return false;
        }

        static (int X, int Z) FindEntrance(ForestMap map, CaveMap nav)
        {
            for (int i = 0; i < map.Spots.Count; i++)
                if (map.Spots[i].Kind == ForestSpotKind.Entrance)
                    return (map.Spots[i].X, map.Spots[i].Z);
            return nav.Entrance;
        }

        static int CountReachable(CaveMap nav, CaveFlow flow)
        {
            int w = nav.Width, h = nav.Height, count = 0;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                    if (nav.Walkable(x, z) && flow.DistanceAt(x, z) >= 0)
                        count++;
            return count;
        }

        static bool IsClearanceBlockedGround(ForestGround g) =>
            g == ForestGround.Path || g == ForestGround.Trail || g == ForestGround.Shallow || g == ForestGround.Deep
            || g == ForestGround.Bridge || g == ForestGround.Field || g == ForestGround.Fence
            || g == ForestGround.Building || g == ForestGround.Cliff;

        static bool IsRemovableVegetation(ForestPropKind kind) =>
            kind == ForestPropKind.Tree || kind == ForestPropKind.Pine || kind == ForestPropKind.Bush;

        static bool IsProtectedSiteProp(ForestPropKind kind) =>
            SiteCatalog.IsBuildingProp(kind) || SiteCatalog.IsWalkableLairProp(kind)
            || SiteCatalog.IsWalkableClearingProp(kind) || kind == ForestPropKind.FencePost;

        static void MarkChebyshevDisk(bool[] mask, int w, int h, int cx, int cz, int radius)
        {
            int x0 = Math.Max(0, cx - radius), x1 = Math.Min(w - 1, cx + radius);
            int z0 = Math.Max(0, cz - radius), z1 = Math.Min(h - 1, cz + radius);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    mask[z * w + x] = true;
        }

        static void BuildMasks(ForestMap map, int w, int h, int total, out bool[] nearBlocked, out bool[] hasHardProp)
        {
            nearBlocked = new bool[total];
            hasHardProp = new bool[total];
            int clearance = WolfDenTuning.MinPathClearance;
            var ground = map.Ground;

            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    if (IsClearanceBlockedGround(ground[idx]) || (map.Nav.ChamberGrid != null && map.Nav.ChamberGrid[idx] >= 0))
                        MarkChebyshevDisk(nearBlocked, w, h, x, z, clearance);
                }

            for (int i = 0; i < map.Spots.Count; i++)
                MarkChebyshevDisk(nearBlocked, w, h, map.Spots[i].X, map.Spots[i].Z, clearance);

            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                SiteCatalog.PropBounds(p, out int minX, out int maxX, out int minZ, out int maxZ);
                bool siteProp = IsProtectedSiteProp(p.Kind);
                bool removableVeg = IsRemovableVegetation(p.Kind);

                for (int z = Math.Max(0, minZ); z <= Math.Min(h - 1, maxZ); z++)
                    for (int x = Math.Max(0, minX); x <= Math.Min(w - 1, maxX); x++)
                    {
                        if (!removableVeg) hasHardProp[z * w + x] = true;
                        if (siteProp) MarkChebyshevDisk(nearBlocked, w, h, x, z, clearance);
                    }
            }
        }

        static void CollectCandidates(ForestMap map, bool[] propOccupied, CaveFlow prevFlow,
            bool[] nearBlocked, bool[] hasHardProp, int entX, int entZ, int border,
            out List<Candidate> tier1, out List<Candidate> tier2)
        {
            tier1 = new List<Candidate>();
            tier2 = new List<Candidate>();

            var nav = map.Nav;
            var ground = map.Ground;
            int w = nav.Width, h = nav.Height;
            bool isMeadow = nav.Relief;
            int minInner = border + 1;
            int maxInnerX = w - border - 2;
            int maxInnerZ = h - border - 2;
            int outerBand = Math.Max(border + WolfDenTuning.MinOuterBandMargin,
                (int)Math.Floor(Math.Min(w, h) * WolfDenTuning.OuterBandFraction));
            int minEntSq = WolfDenTuning.MinEntranceDistance * WolfDenTuning.MinEntranceDistance;

            for (int f = 0; f < SiteTuning.QuarterTurnCount; f++)
            {
                var facing = (SiteFacing)f;
                bool eastWest = facing == SiteFacing.East || facing == SiteFacing.West;
                int fw = eastWest ? WolfDenTuning.Depth : WolfDenTuning.Width;
                int fd = eastWest ? WolfDenTuning.Width : WolfDenTuning.Depth;
                int aw = eastWest ? WolfDenTuning.ApronDepth : WolfDenTuning.ApronWidth;
                int ad = eastWest ? WolfDenTuning.ApronWidth : WolfDenTuning.ApronDepth;

                for (int fz0 = minInner; fz0 + fd - 1 <= maxInnerZ; fz0++)
                {
                    int fx1Max = maxInnerX - fw + 1;
                    for (int fx0 = minInner; fx0 <= fx1Max; fx0++)
                    {
                        ComputeGeometry(facing, fx0, fz0, fw, fd, aw, ad,
                            out int ax0, out int az0, out int doorX, out int doorZ, out int denX, out int denZ);

                        if (ax0 < minInner || az0 < minInner || ax0 + aw - 1 > maxInnerX || az0 + ad - 1 > maxInnerZ)
                            continue;

                        bool inOuter = denX < outerBand || denX >= w - outerBand || denZ < outerBand || denZ >= h - outerBand;
                        if (!inOuter) continue;

                        int dxEnt = denX - entX, dzEnt = denZ - entZ;
                        if (dxEnt * dxEnt + dzEnt * dzEnt < minEntSq) continue;

                        // Footprint validation.
                        bool footprintOk = true;
                        for (int z = fz0; z < fz0 + fd && footprintOk; z++)
                        {
                            int row = z * w;
                            for (int x = fx0; x < fx0 + fw; x++)
                            {
                                int idx = row + x;
                                if (nearBlocked[idx] || hasHardProp[idx]) { footprintOk = false; break; }
                                var g = ground[idx];
                                if (isMeadow)
                                {
                                    if (g != ForestGround.Grass) { footprintOk = false; break; }
                                }
                                else
                                {
                                    if (g != ForestGround.Thicket) { footprintOk = false; break; }
                                }
                            }
                        }
                        if (!footprintOk) continue;

                        // Apron validation.
                        bool apronOk = true;
                        int walkableCleanCount = 0;
                        bool doorOk = false;

                        for (int z = az0; z < az0 + ad && apronOk; z++)
                        {
                            int row = z * w;
                            for (int x = ax0; x < ax0 + aw; x++)
                            {
                                int idx = row + x;
                                if (nearBlocked[idx] || hasHardProp[idx]) { apronOk = false; break; }

                                var g = ground[idx];
                                bool isCleanWalkable = !propOccupied[idx]
                                    && nav.Walkable(x, z)
                                    && prevFlow.DistanceAt(x, z) >= 0
                                    && (!isMeadow || g == ForestGround.Grass);

                                if (isCleanWalkable)
                                {
                                    walkableCleanCount++;
                                    if (x == doorX && z == doorZ) doorOk = true;
                                }
                                else if (isMeadow || g != ForestGround.Thicket)
                                {
                                    apronOk = false;
                                    break;
                                }
                            }
                        }
                        if (!apronOk || !doorOk) continue;

                        int totalApron = aw * ad;
                        bool strict = walkableCleanCount == totalApron;
                        if (!strict && (isMeadow || walkableCleanCount < WolfDenTuning.MinWalkableApronFallback))
                            continue;

                        int behind = isMeadow ? 0 : CountThicketBehind(ground, w, h, facing, fx0, fz0, fw, fd);
                        var cand = new Candidate
                        {
                            Fx0 = fx0, Fz0 = fz0, Fw = fw, Fd = fd,
                            Ax0 = ax0, Az0 = az0, Aw = aw, Ad = ad,
                            DoorX = doorX, DoorZ = doorZ, DenX = denX, DenZ = denZ,
                            Facing = facing,
                            ThicketBehind = behind,
                            Tier2Carve = !strict,
                        };
                        if (strict) tier1.Add(cand);
                        else tier2.Add(cand);
                    }
                }
            }
        }

        static void ComputeGeometry(SiteFacing facing, int fx0, int fz0, int fw, int fd, int aw, int ad,
            out int ax0, out int az0, out int doorX, out int doorZ, out int denX, out int denZ)
        {
            int fCx = fx0 + (fw - 1) / 2;
            int fCz = fz0 + (fd - 1) / 2;
            switch (facing)
            {
                case SiteFacing.North:
                    ax0 = fCx - (aw - 1) / 2; az0 = fz0 + fd;
                    doorX = fCx; doorZ = fz0 + fd;
                    break;
                case SiteFacing.South:
                    ax0 = fCx - (aw - 1) / 2; az0 = fz0 - ad;
                    doorX = fCx; doorZ = fz0 - 1;
                    break;
                case SiteFacing.East:
                    ax0 = fx0 + fw; az0 = fCz - (ad - 1) / 2;
                    doorX = fx0 + fw; doorZ = fCz;
                    break;
                default: // West
                    ax0 = fx0 - aw; az0 = fCz - (ad - 1) / 2;
                    doorX = fx0 - 1; doorZ = fCz;
                    break;
            }
            // The pack sleeps in the middle of the hollow.
            var (hx0, hx1, hz0, hz1) = HollowRect(facing, fx0, fz0, fw, fd);
            denX = (hx0 + hx1) / 2;
            denZ = (hz0 + hz1) / 2;
        }

        // A rect in the den's own frame (u across the width from 0, v from the back row 0 to the face row Depth - 1) as
        // world cells (inclusive), for a footprint fx0, fz0, fw, fd opening towards `facing`.
        static (int X0, int X1, int Z0, int Z1) LocalRect(SiteFacing facing, int fx0, int fz0, int fw, int fd, int u0, int u1, int v0, int v1)
        {
            int fx1 = fx0 + fw - 1, fz1 = fz0 + fd - 1;
            switch (facing)
            {
                case SiteFacing.North: return (fx0 + u0, fx0 + u1, fz0 + v0, fz0 + v1);
                case SiteFacing.South: return (fx0 + u0, fx0 + u1, fz1 - v1, fz1 - v0);
                case SiteFacing.East: return (fx0 + v0, fx0 + v1, fz0 + u0, fz0 + u1);
                default: return (fx1 - v1, fx1 - v0, fz0 + u0, fz0 + u1);
            }
        }

        // Cells of the walk-in hollow (inclusive): the middle of the face, open towards the facing.
        static (int X0, int X1, int Z0, int Z1) HollowRect(SiteFacing facing, int fx0, int fz0, int fw, int fd) =>
            LocalRect(facing, fx0, fz0, fw, fd, WolfDenTuning.WingWidth, WolfDenTuning.WingWidth + WolfDenTuning.HollowWidth - 1,
                WolfDenTuning.BackDepth, WolfDenTuning.Depth - 1);

        // The back block (the cave outcrop prop) and the two wings (boulders) around the hollow, as inclusive rects.
        static (int X0, int X1, int Z0, int Z1)[] WallRects(SiteFacing facing, int fx0, int fz0, int fw, int fd)
        {
            int w = WolfDenTuning.Width, d = WolfDenTuning.Depth, wing = WolfDenTuning.WingWidth, back = WolfDenTuning.BackDepth;
            return new[]
            {
                LocalRect(facing, fx0, fz0, fw, fd, 0, w - 1, 0, back - 1),
                LocalRect(facing, fx0, fz0, fw, fd, 0, wing - 1, back, d - 1),
                LocalRect(facing, fx0, fz0, fw, fd, w - wing, w - 1, back, d - 1),
            };
        }

        static ForestProp RectProp(ForestPropKind kind, (int X0, int X1, int Z0, int Z1) r, float turn) => new ForestProp
        {
            Kind = kind,
            X = r.X0 + (r.X1 - r.X0) / 2,
            Z = r.Z0 + (r.Z1 - r.Z0) / 2,
            Width = r.X1 - r.X0 + 1,
            Depth = r.Z1 - r.Z0 + 1,
            Scale = 1f,
            Turn = turn,
        };

        /// <summary>
        /// The wolf den on a map, if it has one: its back-wall outcrop (whose door cell is the back of the hollow), the
        /// facing it opens towards, and the hollow's cells (inclusive).
        /// </summary>
        public static bool TryGetDen(ForestMap map, out ForestProp outcrop, out SiteFacing facing, out (int X0, int X1, int Z0, int Z1) hollow)
        {
            outcrop = null; facing = SiteFacing.North; hollow = default;
            if (map == null) return false;
            var dens = map.SpotsOf(ForestSpotKind.Den);
            if (dens.Count == 0) return false;
            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                if (p.Kind != ForestPropKind.CaveOutcrop) continue;
                var door = SiteCatalog.DoorCell(p);
                if (Math.Abs(door.X - dens[0].X) + Math.Abs(door.Z - dens[0].Z) > 2) continue;
                outcrop = p;
                facing = SiteCatalog.TurnToFacing(p.Turn);
                SiteCatalog.PropBounds(p, out int minX, out int maxX, out int minZ, out int maxZ);
                int hd = WolfDenTuning.HollowDepth, a0 = WolfDenTuning.WingWidth, a1 = a0 + WolfDenTuning.HollowWidth - 1;
                switch (facing)
                {
                    case SiteFacing.North: hollow = (minX + a0, minX + a1, maxZ + 1, maxZ + hd); break;
                    case SiteFacing.South: hollow = (minX + a0, minX + a1, minZ - hd, minZ - 1); break;
                    case SiteFacing.East: hollow = (maxX + 1, maxX + hd, minZ + a0, minZ + a1); break;
                    default: hollow = (minX - hd, minX - 1, minZ + a0, minZ + a1); break;
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// The leftovers at the back of the den hollow: prey remains, a dead traveller's coins and maybe a trinket.
        /// Rolled from the map seed alone, so the rest of the map's loot does not shift. Empty when the map has no den.
        /// </summary>
        public static List<LootNode> StashLoot(ForestMap map)
        {
            var nodes = new List<LootNode>();
            if (!TryGetDen(map, out var outcrop, out var facing, out _)) return nodes;
            var back = SiteCatalog.DoorCell(outcrop); // middle of the hollow's back row
            var rng = new Random(unchecked(map.Seed * WolfDenTuning.SeedPrime + WolfDenTuning.DenSalt + 1));
            bool alongX = facing == SiteFacing.North || facing == SiteFacing.South;
            (int X, int Z) Side(int k) => alongX ? (back.X + k, back.Z) : (back.X, back.Z + k);

            var prey = new LootNode { Kind = LootNodeKind.Ground, X = Side(-1).X, Z = Side(-1).Z };
            prey.Contents.Add((WolfDenTuning.StashPreyIds[rng.Next(WolfDenTuning.StashPreyIds.Length)], 1));
            nodes.Add(prey);
            nodes.Add(new LootNode { Kind = LootNodeKind.Ground, X = back.X, Z = back.Z,
                Copper = rng.Next(WolfDenTuning.StashCopperMin, WolfDenTuning.StashCopperMax + 1) });
            if (rng.NextDouble() < WolfDenTuning.StashTrinketChance)
            {
                var trinket = new LootNode { Kind = LootNodeKind.Ground, X = Side(1).X, Z = Side(1).Z };
                trinket.Contents.Add((WolfDenTuning.StashTrinketIds[rng.Next(WolfDenTuning.StashTrinketIds.Length)], 1));
                nodes.Add(trinket);
            }
            return nodes;
        }

        static int CountThicketBehind(ForestGround[] ground, int w, int h, SiteFacing facing, int fx0, int fz0, int fw, int fd)
        {
            int x0, x1, z0, z1;
            int depth = WolfDenTuning.BehindScanDepth;
            switch (facing)
            {
                case SiteFacing.North:
                    x0 = fx0; x1 = fx0 + fw - 1; z0 = fz0 - depth; z1 = fz0 - 1; break;
                case SiteFacing.South:
                    x0 = fx0; x1 = fx0 + fw - 1; z0 = fz0 + fd; z1 = fz0 + fd + depth - 1; break;
                case SiteFacing.East:
                    x0 = fx0 - depth; x1 = fx0 - 1; z0 = fz0; z1 = fz0 + fd - 1; break;
                default:
                    x0 = fx0 + fw; x1 = fx0 + fw + depth - 1; z0 = fz0; z1 = fz0 + fd - 1; break;
            }
            x0 = Math.Max(0, x0); x1 = Math.Min(w - 1, x1);
            z0 = Math.Max(0, z0); z1 = Math.Min(h - 1, z1);
            int count = 0;
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    if (ground[z * w + x] == ForestGround.Thicket) count++;
            return count;
        }

        static bool TryStampCandidate(ForestMap map, bool[] propOccupied, Random denRng, int border,
            int entX, int entZ, int prevReachable, Candidate c, Func<bool> extraValidate)
        {
            var nav = map.Nav;
            var ground = map.Ground;
            int w = nav.Width;

            int minX = Math.Min(c.Fx0, c.Ax0);
            int maxX = Math.Max(c.Fx0 + c.Fw - 1, c.Ax0 + c.Aw - 1);
            int minZ = Math.Min(c.Fz0, c.Az0);
            int maxZ = Math.Max(c.Fz0 + c.Fd - 1, c.Az0 + c.Ad - 1);

            var backup = CaptureBox(map, propOccupied, minX, maxX, minZ, maxZ);

            int removedWalkable = 0, addedWalkable = 0;

            // Remove existing tree/bush props inside footprint (or inside Tier 2 carved apron).
            for (int i = map.Props.Count - 1; i >= 0; i--)
            {
                var p = map.Props[i];
                if (!IsRemovableVegetation(p.Kind)) continue;
                bool inFootprint = p.X >= c.Fx0 && p.X < c.Fx0 + c.Fw && p.Z >= c.Fz0 && p.Z < c.Fz0 + c.Fd;
                bool inCarvedApron = c.Tier2Carve && p.X >= c.Ax0 && p.X < c.Ax0 + c.Aw && p.Z >= c.Az0 && p.Z < c.Az0 + c.Ad;
                if (inFootprint || inCarvedApron)
                    map.Props.RemoveAt(i);
            }

            // Stamp the shell walls as Building (same ground value used by BeastDen outcrop) and the hollow as dirt.
            var hollow = HollowRect(c.Facing, c.Fx0, c.Fz0, c.Fw, c.Fd);
            for (int z = c.Fz0; z < c.Fz0 + c.Fd; z++)
                for (int x = c.Fx0; x < c.Fx0 + c.Fw; x++)
                {
                    int idx = z * w + x;
                    propOccupied[idx] = true;
                    if (x >= hollow.X0 && x <= hollow.X1 && z >= hollow.Z0 && z <= hollow.Z1)
                    {
                        if (!nav.Walkable(x, z)) addedWalkable++;
                        ground[idx] = ForestGround.Trail;
                        continue;
                    }
                    if (nav.Walkable(x, z)) removedWalkable++;
                    ground[idx] = ForestGround.Building;
                }

            // Stamp dirt apron as Trail and gather candidates for scattered bones.
            var apronCells = new List<(int X, int Z)>(c.Aw * c.Ad);
            for (int z = c.Az0; z < c.Az0 + c.Ad; z++)
                for (int x = c.Ax0; x < c.Ax0 + c.Aw; x++)
                {
                    int idx = z * w + x;
                    if (!nav.Walkable(x, z)) addedWalkable++;
                    ground[idx] = ForestGround.Trail;
                    apronCells.Add((x, z));
                }

            // Back wall as the cave outcrop (its door is the back of the hollow), side walls as boulders.
            var walls = WallRects(c.Facing, c.Fx0, c.Fz0, c.Fw, c.Fd);
            float turn = SiteCatalog.FacingToTurn(c.Facing);
            map.Props.Add(RectProp(ForestPropKind.CaveOutcrop, walls[0], turn));
            map.Props.Add(RectProp(ForestPropKind.Boulder, walls[1], turn));
            map.Props.Add(RectProp(ForestPropKind.Boulder, walls[2], turn));

            // 2..4 walkable bones props scattered across the apron.
            Shuffle(apronCells, denRng);
            int boneCount = denRng.Next(WolfDenTuning.MinBones, WolfDenTuning.MaxBones + 1);
            int placedBones = 0;
            for (int i = 0; i < apronCells.Count && placedBones < boneCount; i++)
            {
                var (bx, bz) = apronCells[i];
                int bIdx = bz * w + bx;
                if (propOccupied[bIdx]) continue;
                propOccupied[bIdx] = true;
                map.Props.Add(new ForestProp
                {
                    Kind = ForestPropKind.Bones,
                    X = bx,
                    Z = bz,
                    Width = 1,
                    Depth = 1,
                    Scale = 1f,
                    Turn = SiteCatalog.FacingToTurn((SiteFacing)denRng.Next(SiteTuning.QuarterTurnCount)),
                });
                placedBones++;
            }

            map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Den, X = c.DenX, Z = c.DenZ });

            ForestGenerator.EnforceBorderAndSync(ground, nav, border);

            bool ok = nav.Walkable(c.DenX, c.DenZ)
                && nav.Walkable(c.DoorX, c.DoorZ)
                && SiteCatalog.BuildingPropsMatchGrid(map);

            if (ok)
            {
                var flow = new CaveFlow(nav, entX, entZ, w * nav.Height);
                int newReachable = CountReachable(nav, flow);
                int expectedReachable = prevReachable - removedWalkable + addedWalkable;
                ok = flow.DistanceAt(c.DenX, c.DenZ) >= 0
                    && flow.DistanceAt(c.DoorX, c.DoorZ) >= 0
                    && newReachable == expectedReachable;
            }

            if (ok && extraValidate != null)
                ok = extraValidate();

            if (ok) return true;

            RestoreBox(map, propOccupied, backup);
            return false;
        }

        static BoxBackup CaptureBox(ForestMap map, bool[] propOccupied, int minX, int maxX, int minZ, int maxZ)
        {
            var nav = map.Nav;
            int w = nav.Width;
            int bw = maxX - minX + 1, bh = maxZ - minZ + 1, n = bw * bh;
            var b = new BoxBackup
            {
                MinX = minX, MaxX = maxX, MinZ = minZ, MaxZ = maxZ,
                Ground = new ForestGround[n],
                Cells = new CaveCell[n],
                SeeOver = nav.SeeOver != null ? new bool[n] : null,
                ChamberGrid = new int[n],
                PropOccupied = new bool[n],
                Props = new List<ForestProp>(map.Props),
                SpotCount = map.Spots.Count,
            };

            int k = 0;
            for (int z = minZ; z <= maxZ; z++)
                for (int x = minX; x <= maxX; x++, k++)
                {
                    int idx = z * w + x;
                    b.Ground[k] = map.Ground[idx];
                    b.Cells[k] = nav.Cells[idx];
                    if (b.SeeOver != null) b.SeeOver[k] = nav.SeeOver[idx];
                    b.ChamberGrid[k] = nav.ChamberGrid[idx];
                    b.PropOccupied[k] = propOccupied[idx];
                }
            return b;
        }

        static void RestoreBox(ForestMap map, bool[] propOccupied, BoxBackup b)
        {
            var nav = map.Nav;
            int w = nav.Width;
            int k = 0;
            for (int z = b.MinZ; z <= b.MaxZ; z++)
                for (int x = b.MinX; x <= b.MaxX; x++, k++)
                {
                    int idx = z * w + x;
                    map.Ground[idx] = b.Ground[k];
                    nav.Cells[idx] = b.Cells[k];
                    if (b.SeeOver != null && nav.SeeOver != null) nav.SeeOver[idx] = b.SeeOver[k];
                    nav.ChamberGrid[idx] = b.ChamberGrid[k];
                    propOccupied[idx] = b.PropOccupied[k];
                }

            map.Props.Clear();
            map.Props.AddRange(b.Props);
            while (map.Spots.Count > b.SpotCount)
                map.Spots.RemoveAt(map.Spots.Count - 1);
        }

        static void Shuffle<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
