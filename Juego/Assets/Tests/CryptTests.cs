using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class CryptTests
    {
        static readonly Rarity[] StandardRarities =
        {
            Rarity.Common,
            Rarity.Uncommon,
            Rarity.Rare,
            Rarity.Epic,
            Rarity.Legendary,
        };

        static readonly (int dx, int dz)[] Dir4 = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        static bool[] FloodFill4Avoiding(CryptMap map, HashSet<(int X, int Z)> blockedCells, int blockedRoomId)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height;
            var visited = new bool[w * h];
            if (!nav.Walkable(map.Stairs.X, map.Stairs.Z)) return visited;
            if (blockedCells != null && blockedCells.Contains(map.Stairs)) return visited;

            var q = new Queue<(int X, int Z)>();
            visited[map.Stairs.Z * w + map.Stairs.X] = true;
            q.Enqueue(map.Stairs);

            while (q.Count > 0)
            {
                var (cx, cz) = q.Dequeue();
                for (int i = 0; i < Dir4.Length; i++)
                {
                    int nx = cx + Dir4[i].dx;
                    int nz = cz + Dir4[i].dz;
                    if (!nav.Walkable(nx, nz)) continue;
                    int idx = nz * w + nx;
                    if (visited[idx]) continue;
                    if (blockedCells != null && blockedCells.Contains((nx, nz))) continue;
                    if (blockedRoomId >= 0 && map.RoomGrid[idx] == blockedRoomId) continue;
                    visited[idx] = true;
                    q.Enqueue((nx, nz));
                }
            }
            return visited;
        }

        [Test]
        public void AllRaritiesSatisfyInvariantsAcrossOneHundredSeeds()
        {
            const int seedsPerRarity = 100;

            foreach (var rarity in StandardRarities)
            {
                var (minRooms, maxRooms) = CryptTuning.RoomCountBounds(rarity);
                float expectedTrapDamage = CryptTuning.TrapDamageFor(rarity);

                for (int seed = 1; seed <= seedsPerRarity; seed++)
                {
                    var map = CryptGenerator.Generate(rarity, seed, out bool valid, out int attempts);
                    string ctx = $"rarity={rarity} seed={seed} attempts={attempts}";

                    Assert.IsNotNull(map, ctx);
                    Assert.IsTrue(valid, $"validation must succeed ({ctx})");
                    Assert.GreaterOrEqual(attempts, 1, ctx);
                    Assert.LessOrEqual(attempts, CryptTuning.MaxAttempts, ctx);

                    Assert.IsNotNull(map.Nav, ctx);
                    Assert.IsFalse(map.Nav.Relief, $"crypt must have Relief=false ({ctx})");
                    Assert.AreEqual(rarity, map.Rarity, ctx);
                    Assert.AreEqual(rarity, map.EffectiveRarity, ctx);

                    // Outer walls close the map.
                    int w = map.Nav.Width, h = map.Nav.Height;
                    for (int x = 0; x < w; x++)
                    {
                        Assert.AreEqual(CryptGround.Wall, map.At(x, 0), $"south edge closed ({ctx})");
                        Assert.AreEqual(CryptGround.Wall, map.At(x, h - 1), $"north edge closed ({ctx})");
                        Assert.IsFalse(map.Nav.Walkable(x, 0), ctx);
                        Assert.IsFalse(map.Nav.Walkable(x, h - 1), ctx);
                    }
                    for (int z = 0; z < h; z++)
                    {
                        Assert.AreEqual(CryptGround.Wall, map.At(0, z), $"west edge closed ({ctx})");
                        Assert.AreEqual(CryptGround.Wall, map.At(w - 1, z), $"east edge closed ({ctx})");
                        Assert.IsFalse(map.Nav.Walkable(0, z), ctx);
                        Assert.IsFalse(map.Nav.Walkable(w - 1, z), ctx);
                    }

                    // Room counts exclude corridors and secret rooms.
                    int mainRooms = map.MainRoomCount;
                    Assert.GreaterOrEqual(mainRooms, minRooms, $"min rooms ({ctx})");
                    Assert.LessOrEqual(mainRooms, maxRooms, $"max rooms ({ctx})");
                    Assert.AreEqual(1, map.RoomsOf(CryptRoomKind.Entrance).Count, ctx);
                    Assert.AreEqual(1, map.RoomsOf(CryptRoomKind.Tomb).Count, ctx);

                    if (rarity >= Rarity.Uncommon)
                        Assert.GreaterOrEqual(map.RoomsOf(CryptRoomKind.TrapHall).Count, 1, $"TrapHall required ({ctx})");

                    if (rarity >= Rarity.Rare)
                    {
                        Assert.GreaterOrEqual(map.RoomsOf(CryptRoomKind.Antechamber).Count, 1, $"Antechamber required ({ctx})");
                        Assert.GreaterOrEqual(map.RoomsOf(CryptRoomKind.SealedChamber).Count, 1, $"SealedChamber required ({ctx})");
                        Assert.GreaterOrEqual(map.RoomsOf(CryptRoomKind.Treasure).Count, 1, $"Treasure required ({ctx})");
                        Assert.IsTrue(map.HasLoop, $"loop required from Rare up ({ctx})");
                        Assert.GreaterOrEqual(map.Corridors.Count, mainRooms, $"cycle requires >= V edges ({ctx})");
                    }

                    if (rarity >= Rarity.Epic)
                    {
                        Assert.GreaterOrEqual(map.RoomsOf(CryptRoomKind.Secret).Count, 1, $"secret room required ({ctx})");
                        Assert.GreaterOrEqual(map.Nav.SecretDoors.Count, 1, $"secret door required ({ctx})");
                    }

                    // Corridors are 2 or 3 cells wide.
                    for (int c = 0; c < map.Corridors.Count; c++)
                    {
                        int cw = map.Corridors[c].Width;
                        Assert.IsTrue(cw == CryptTuning.CorridorNarrowWidth || cw == CryptTuning.CorridorWideWidth,
                            $"corridor width {cw} must be 2 or 3 ({ctx})");
                    }

                    // No overlapping spots, no foes in safe rooms, proper foe & guardian rosters.
                    var spotSet = new HashSet<(int X, int Z)>();
                    var foes = map.SpotsOf(CryptSpotKind.Foe);
                    var traps = map.SpotsOf(CryptSpotKind.Trap);
                    var chests = map.SpotsOf(CryptSpotKind.Chest);
                    var notes = map.SpotsOf(CryptSpotKind.Note);

                    foreach (var s in map.Spots)
                    {
                        Assert.IsTrue(map.Nav.Walkable(s.X, s.Z), $"spot {s.Kind} at ({s.X},{s.Z}) must be walkable ({ctx})");
                        Assert.IsTrue(spotSet.Add((s.X, s.Z)), $"overlapping spot at ({s.X},{s.Z}) ({ctx})");
                    }

                    foreach (var f in foes)
                    {
                        if (f.RoomId >= 0)
                        {
                            var roomKind = map.Rooms[f.RoomId].Kind;
                            Assert.AreNotEqual(CryptRoomKind.Entrance, roomKind, $"no foes in Entrance ({ctx})");
                            Assert.AreNotEqual(CryptRoomKind.Antechamber, roomKind, $"no foes in Antechamber ({ctx})");
                        }
                        if (rarity == Rarity.Common)
                        {
                            Assert.IsTrue(f.Foe == CryptFoe.Zombie || f.Foe == CryptFoe.Skeleton,
                                $"Common foes must be Zombie or Skeleton, got {f.Foe} ({ctx})");
                        }
                    }

                    int specters = foes.Count(f => f.Foe == CryptFoe.Specter);
                    int guardians = foes.Count(f => f.Foe == CryptFoe.Guardian);
                    int greaterGuardians = foes.Count(f => f.Foe == CryptFoe.GreaterGuardian);
                    int bosses = foes.Count(f => f.Foe == CryptFoe.Boss);

                    if (rarity == Rarity.Common || rarity == Rarity.Uncommon)
                    {
                        Assert.AreEqual(0, guardians, ctx);
                        Assert.AreEqual(0, greaterGuardians, ctx);
                        Assert.AreEqual(0, bosses, ctx);
                        Assert.AreEqual(0, specters, ctx);
                    }
                    else if (rarity == Rarity.Rare)
                    {
                        Assert.GreaterOrEqual(specters, 1, $"Rare must include Specter ({ctx})");
                        Assert.AreEqual(1, guardians, $"Rare must have 1 Guardian ({ctx})");
                        Assert.AreEqual(0, greaterGuardians, ctx);
                        Assert.AreEqual(0, bosses, ctx);
                    }
                    else if (rarity == Rarity.Epic)
                    {
                        Assert.GreaterOrEqual(specters, 1, $"Epic must include Specter ({ctx})");
                        Assert.AreEqual(2, guardians, $"Epic must have 2 Guardians ({ctx})");
                        Assert.AreEqual(0, greaterGuardians, ctx);
                        Assert.AreEqual(0, bosses, ctx);
                    }
                    else // Legendary
                    {
                        Assert.GreaterOrEqual(specters, 1, $"Legendary must include Specter ({ctx})");
                        Assert.AreEqual(0, guardians, ctx);
                        Assert.GreaterOrEqual(greaterGuardians, 2, $"Legendary must have GreaterGuardians ({ctx})");
                        Assert.AreEqual(1, bosses, $"Legendary must have 1 Boss ({ctx})");
                        var bossSpot = foes.Single(f => f.Foe == CryptFoe.Boss);
                        Assert.AreEqual(map.TombRoomId, bossSpot.RoomId, $"Boss must be in Tomb ({ctx})");
                    }

                    // Props non-overlap and blocking/walkable semantics.
                    var propCells = new HashSet<(int X, int Z)>();
                    foreach (var p in map.Props)
                    {
                        bool shouldBlock = p.Kind == CryptPropKind.Column || p.Kind == CryptPropKind.Sarcophagus;
                        Assert.AreEqual(shouldBlock, p.Blocking, $"prop blocking mismatch for {p.Kind} ({ctx})");
                        for (int dz = 0; dz < p.Depth; dz++)
                        {
                            for (int dx = 0; dx < p.Width; dx++)
                            {
                                int px = p.X + dx, pz = p.Z + dz;
                                Assert.IsTrue(propCells.Add((px, pz)), $"prop overlap at ({px},{pz}) ({ctx})");
                                Assert.IsFalse(spotSet.Contains((px, pz)), $"prop overlaps spot at ({px},{pz}) ({ctx})");
                                Assert.AreEqual(!shouldBlock, map.Nav.Walkable(px, pz), $"prop walkability at ({px},{pz}) ({ctx})");
                            }
                        }
                    }

                    // Reachability before opening secret doors via CaveFlow.
                    var flow = new CaveFlow(map.Nav, map.Stairs.X, map.Stairs.Z, w * h);
                    var tomb = map.Rooms[map.TombRoomId];
                    int tombDist = flow.DistanceAt(tomb.CenterX, tomb.CenterZ);
                    Assert.Greater(tombDist, 0, $"Tomb must be reachable ({ctx})");

                    int maxRoomDist = 0;
                    foreach (var r in map.Rooms)
                    {
                        int d = flow.DistanceAt(r.CenterX, r.CenterZ);
                        if (r.Secret)
                            Assert.AreEqual(-1, d, $"Secret room {r.Id} must be sealed before OpenSecret ({ctx})");
                        else
                        {
                            Assert.GreaterOrEqual(d, 0, $"Room {r.Id} ({r.Kind}) must be reachable ({ctx})");
                            if (d > maxRoomDist) maxRoomDist = d;
                            if (r.OnSpine && r.Id != tomb.Id)
                                Assert.Less(d, tombDist, $"Tomb must be farthest spine room ({ctx})");
                        }
                    }
                    Assert.GreaterOrEqual(tombDist, (int)(maxRoomDist * CryptTuning.TombMinFarthestRatio),
                        $"Tomb ({tombDist}) must be farthest or near-farthest ({maxRoomDist}) ({ctx})");

                    foreach (var s in map.Spots)
                    {
                        bool inSecret = s.RoomId >= 0 && map.Rooms[s.RoomId].Secret;
                        int d = flow.DistanceAt(s.X, s.Z);
                        if (inSecret) Assert.AreEqual(-1, d, $"Secret spot sealed initially ({ctx})");
                        else Assert.GreaterOrEqual(d, 0, $"Spot {s.Kind} reachable ({ctx})");
                    }

                    // Trap placement, damage share, avoidability, and Uncommon+ trap-before-chest rule.
                    var trapCells = new HashSet<(int X, int Z)>();
                    foreach (var t in traps)
                    {
                        if (t.RoomId >= 0)
                            Assert.AreEqual(CryptRoomKind.TrapHall, map.Rooms[t.RoomId].Kind, $"room trap must be in TrapHall ({ctx})");
                        Assert.AreEqual(expectedTrapDamage, t.TrapDamageShare, 1e-4f, $"trap damage share ({ctx})");
                        trapCells.Add((t.X, t.Z));
                    }

                    if (traps.Count > 0)
                    {
                        var withoutTraps = FloodFill4Avoiding(map, trapCells, blockedRoomId: -1);
                        foreach (var r in map.Rooms)
                        {
                            if (r.Secret) continue;
                            Assert.IsTrue(withoutTraps[r.CenterZ * w + r.CenterX],
                                $"room {r.Id} ({r.Kind}) must remain reachable when avoiding all traps ({ctx})");
                        }
                    }

                    if (rarity >= Rarity.Uncommon)
                    {
                        Assert.GreaterOrEqual(traps.Count, 1, $"Uncommon+ requires at least one trap ({ctx})");
                        int minTrapDist = traps.Min(t => flow.DistanceAt(t.X, t.Z));
                        int maxChestDist = chests
                            .Where(c => c.RoomId < 0 || !map.Rooms[c.RoomId].Secret)
                            .Max(c => flow.DistanceAt(c.X, c.Z));
                        Assert.Less(minTrapDist, maxChestDist, $"at least one trap must precede a chest ({ctx})");
                    }

                    // Guardian stands between route and what it guards; SealedChamber is optional to reach Tomb.
                    foreach (var g in foes.Where(f => f.Foe == CryptFoe.Guardian || f.Foe == CryptFoe.GreaterGuardian))
                    {
                        Assert.GreaterOrEqual(g.GuardsRoomId, 0, ctx);
                        int gDist = flow.DistanceAt(g.X, g.Z);
                        int guardedDist = flow.DistanceAt(g.GuardedX, g.GuardedZ);
                        Assert.Less(gDist, guardedDist, $"guardian must stand between stairs and guarded chest ({ctx})");
                    }

                    foreach (var sc in map.RoomsOf(CryptRoomKind.SealedChamber))
                    {
                        var withoutSealed = FloodFill4Avoiding(map, null, blockedRoomId: sc.Id);
                        Assert.IsTrue(withoutSealed[tomb.CenterZ * w + tomb.CenterX],
                            $"Tomb must remain reachable without entering SealedChamber {sc.Id} ({ctx})");
                    }

                    // Notes and chests.
                    Assert.GreaterOrEqual(notes.Count, 1, $"at least one note per crypt ({ctx})");
                    Assert.GreaterOrEqual(chests.Count, 1, $"at least one chest per crypt ({ctx})");
                    foreach (var ch in chests)
                        Assert.IsNotNull(ch.Loot, $"chest must have rolled ChestLoot ({ctx})");

                    // Opening secret doors through CaveMap.OpenSecret makes all secret rooms and spots reachable.
                    if (map.Nav.SecretDoors.Count > 0)
                    {
                        for (int dIdx = 0; dIdx < map.Nav.SecretDoors.Count; dIdx++)
                            Assert.IsTrue(map.Nav.OpenSecret(dIdx), $"OpenSecret({dIdx}) should succeed ({ctx})");

                        var flowAfter = new CaveFlow(map.Nav, map.Stairs.X, map.Stairs.Z, w * h);
                        foreach (var r in map.Rooms)
                            Assert.GreaterOrEqual(flowAfter.DistanceAt(r.CenterX, r.CenterZ), 0,
                                $"room {r.Id} ({r.Kind}) reachable after opening secrets ({ctx})");
                        foreach (var s in map.Spots)
                            Assert.GreaterOrEqual(flowAfter.DistanceAt(s.X, s.Z), 0,
                                $"spot {s.Kind} reachable after opening secrets ({ctx})");
                    }
                }
            }
        }

        [Test]
        public void MythicBehavesAsLegendary()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var mythic = CryptGenerator.Generate(Rarity.Mythic, seed, out bool validM, out int attemptsM);
                var legend = CryptGenerator.Generate(Rarity.Legendary, seed, out bool validL, out int attemptsL);

                Assert.IsTrue(validM, $"seed={seed}");
                Assert.AreEqual(validL, validM, $"seed={seed}");
                Assert.AreEqual(attemptsL, attemptsM, $"seed={seed}");
                Assert.AreEqual(Rarity.Mythic, mythic.Rarity, $"seed={seed}");
                Assert.AreEqual(Rarity.Legendary, mythic.EffectiveRarity, $"seed={seed}");
                Assert.AreEqual(legend.Nav.Width, mythic.Nav.Width, $"seed={seed}");
                Assert.AreEqual(legend.Nav.Height, mythic.Nav.Height, $"seed={seed}");
                Assert.AreEqual(legend.Ground, mythic.Ground, $"seed={seed}");
                Assert.AreEqual(legend.Nav.Cells, mythic.Nav.Cells, $"seed={seed}");
                Assert.AreEqual(legend.MainRoomCount, mythic.MainRoomCount, $"seed={seed}");
                Assert.AreEqual(1, mythic.SpotsOf(CryptSpotKind.Foe).Count(f => f.Foe == CryptFoe.Boss), $"seed={seed}");
                Assert.GreaterOrEqual(mythic.SpotsOf(CryptSpotKind.Foe).Count(f => f.Foe == CryptFoe.GreaterGuardian), 2, $"seed={seed}");
            }
        }

        [Test]
        public void GenerationIsDeterministicForSameRarityAndSeed()
        {
            foreach (var rarity in StandardRarities)
            {
                var a = CryptGenerator.Generate(rarity, 42);
                var b = CryptGenerator.Generate(rarity, 42);

                Assert.AreEqual(a.Nav.Width, b.Nav.Width, $"{rarity}");
                Assert.AreEqual(a.Nav.Height, b.Nav.Height, $"{rarity}");
                Assert.AreEqual(a.Stairs, b.Stairs, $"{rarity}");
                Assert.AreEqual(a.Ground, b.Ground, $"{rarity}");
                Assert.AreEqual(a.Nav.Cells, b.Nav.Cells, $"{rarity}");
                Assert.AreEqual(a.Rooms.Count, b.Rooms.Count, $"{rarity}");
                Assert.AreEqual(a.Corridors.Count, b.Corridors.Count, $"{rarity}");
                Assert.AreEqual(a.Props.Count, b.Props.Count, $"{rarity}");
                Assert.AreEqual(a.Spots.Count, b.Spots.Count, $"{rarity}");

                for (int i = 0; i < a.Spots.Count; i++)
                {
                    Assert.AreEqual(a.Spots[i].Kind, b.Spots[i].Kind);
                    Assert.AreEqual(a.Spots[i].X, b.Spots[i].X);
                    Assert.AreEqual(a.Spots[i].Z, b.Spots[i].Z);
                    Assert.AreEqual(a.Spots[i].Foe, b.Spots[i].Foe);
                    Assert.AreEqual(a.Spots[i].Trap, b.Spots[i].Trap);
                    Assert.AreEqual(a.Spots[i].ExtraRarityRolls, b.Spots[i].ExtraRarityRolls);
                    if (a.Spots[i].Loot != null)
                    {
                        Assert.AreEqual(a.Spots[i].Loot.Rarity, b.Spots[i].Loot.Rarity);
                        Assert.AreEqual(a.Spots[i].Loot.Copper, b.Spots[i].Loot.Copper);
                    }
                }
            }
        }

        [Test]
        public void LayoutsVaryClearlyAcrossSeeds()
        {
            const int sampleSeeds = 40;
            var rarities = new[] { Rarity.Common, Rarity.Rare, Rarity.Legendary };

            foreach (var rarity in rarities)
            {
                var quadrants = new HashSet<int>();
                var tombVectors = new HashSet<(int dx, int dz)>();
                var entranceFacings = new HashSet<(int X, int Z)>();
                var stylesSeen = new HashSet<CryptRoomStyle>();
                var shapesBySize = new HashSet<(int W, int H)>();

                for (int seed = 1; seed <= sampleSeeds; seed++)
                {
                    var map = CryptGenerator.Generate(rarity, seed);
                    var ent = map.Rooms[map.EntranceRoomId];
                    var tomb = map.Rooms[map.TombRoomId];

                    int dx = tomb.CenterX - ent.CenterX;
                    int dz = tomb.CenterZ - ent.CenterZ;
                    int q = (dx >= 0 ? 1 : 0) | (dz >= 0 ? 2 : 0);
                    quadrants.Add(q);
                    tombVectors.Add((dx, dz));
                    entranceFacings.Add(map.Nav.EntranceFacing);
                    shapesBySize.Add((map.Nav.Width, map.Nav.Height));

                    for (int r = 0; r < map.Rooms.Count; r++)
                        stylesSeen.Add(map.Rooms[r].Style);
                }

                Assert.GreaterOrEqual(entranceFacings.Count, 3, $"{rarity}: entrance direction must vary across seeds");
                Assert.GreaterOrEqual(quadrants.Count, 3, $"{rarity}: tomb relative quadrant must vary across seeds");
                Assert.GreaterOrEqual(tombVectors.Count, sampleSeeds / 2, $"{rarity}: tomb positions must not follow a fixed skeleton");
                Assert.GreaterOrEqual(shapesBySize.Count, sampleSeeds / 3, $"{rarity}: map footprints must vary across seeds");
                Assert.GreaterOrEqual(stylesSeen.Count, 3, $"{rarity}: room styles must vary across seeds");
            }
        }

        [Test]
        public void LootExtraRarityRollsAndNoteCountsGrowWithRarity()
        {
            const int seedsPerRarity = 100;
            var avgExtraRolls = new double[StandardRarities.Length];
            var avgNotes = new double[StandardRarities.Length];
            var uncommonOrBetterShare = new double[StandardRarities.Length];
            var rareOrBetterShare = new double[StandardRarities.Length];

            for (int rIdx = 0; rIdx < StandardRarities.Length; rIdx++)
            {
                var rarity = StandardRarities[rIdx];
                long rollSum = 0;
                long chestCount = 0;
                long noteSum = 0;
                long uncommonPlus = 0;
                long rarePlus = 0;

                for (int seed = 1; seed <= seedsPerRarity; seed++)
                {
                    var map = CryptGenerator.Generate(rarity, seed);
                    noteSum += map.SpotsOf(CryptSpotKind.Note).Count;
                    foreach (var ch in map.SpotsOf(CryptSpotKind.Chest))
                    {
                        chestCount++;
                        rollSum += ch.ExtraRarityRolls;
                        if (ch.Loot.Rarity >= Rarity.Uncommon) uncommonPlus++;
                        if (ch.Loot.Rarity >= Rarity.Rare) rarePlus++;
                    }
                }

                avgExtraRolls[rIdx] = (double)rollSum / chestCount;
                avgNotes[rIdx] = (double)noteSum / seedsPerRarity;
                uncommonOrBetterShare[rIdx] = (double)uncommonPlus / chestCount;
                rareOrBetterShare[rIdx] = (double)rarePlus / chestCount;
            }

            // Extra rarity rolls strictly grow with crypt rarity.
            for (int i = 1; i < StandardRarities.Length; i++)
            {
                Assert.Greater(avgExtraRolls[i], avgExtraRolls[i - 1],
                    $"avg extra rarity rolls should grow from {StandardRarities[i - 1]} ({avgExtraRolls[i - 1]:0.00}) to {StandardRarities[i]} ({avgExtraRolls[i]:0.00})");
            }

            // Loot items stay rare under Rank F DungeonLoot, while Legendary rolls higher rarity than Common.
            Assert.Less(rareOrBetterShare[0], 0.10, $"Common Rare+ chest share should stay rare (got {rareOrBetterShare[0]:0.000})");
            Assert.Less(rareOrBetterShare[StandardRarities.Length - 1], 0.20,
                $"Legendary Rare+ chest share should stay rare (got {rareOrBetterShare[StandardRarities.Length - 1]:0.000})");
            Assert.Greater(uncommonOrBetterShare[StandardRarities.Length - 1], uncommonOrBetterShare[0],
                "Legendary crypts must yield more Uncommon+ chests than Common crypts");

            // Notes grow with rarity.
            Assert.Greater(avgNotes[2], avgNotes[0], "Rare crypts should average more notes than Common");
            Assert.Greater(avgNotes[4], avgNotes[2], "Legendary crypts should average more notes than Rare");
        }

        [Test]
        public void CaveNavSightAndFlowWorkUnchangedOnCryptNav()
        {
            var map = CryptGenerator.Generate(Rarity.Rare, 7);
            var nav = map.Nav;

            Assert.AreEqual((0f, 0f), nav.CellToWorld(map.Stairs.X, map.Stairs.Z));
            Assert.AreEqual(map.Stairs, nav.WorldToCell(0f, 0f));

            var tomb = map.Rooms[map.TombRoomId];
            var flow = CaveFlow.Build(nav, map.Stairs, nav.Width * nav.Height);
            Assert.Greater(flow.DistanceAt(tomb.CenterX, tomb.CenterZ), 0);

            // Walk one step along CaveFlow from Tomb toward Stairs and verify distance strictly decreases.
            var next = flow.Next(tomb.CenterX, tomb.CenterZ);
            Assert.AreEqual(flow.DistanceAt(tomb.CenterX, tomb.CenterZ) - 1, flow.DistanceAt(next.X, next.Z));

            // ClearLine and ClearSight hold inside the Entrance room.
            var ent = map.Rooms[map.EntranceRoomId];
            var fromW = nav.CellToWorld(map.Stairs.X, map.Stairs.Z);
            var toW = nav.CellToWorld(ent.CenterX, ent.CenterZ);
            Assert.IsTrue(CaveNav.ClearLine(nav, fromW, toW));
            Assert.IsTrue(CaveNav.ClearSight(nav, fromW, toW));

            // Sarcophagus blocks movement but allows sight over it (SeeOver = true).
            var sarc = map.Props.First(p => p.Kind == CryptPropKind.Sarcophagus);
            Assert.IsFalse(nav.Walkable(sarc.X, sarc.Z));
            Assert.IsFalse(nav.BlocksSight(sarc.X, sarc.Z));
        }

        [Test]
        public void RollRarityFromSeedCapsAtRareInAlpha()
        {
            for (int seed = 1; seed <= 500; seed++)
                Assert.LessOrEqual(CryptTuning.RollRarityFromSeed(seed), ArmouryTuning.AlphaMaxRarity);
        }
    }
}
