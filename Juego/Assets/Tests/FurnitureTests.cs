using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AdventurersGuild.Core.Tests
{
    // Furniture generation (Game layer) and the placement rule, without entering Play mode.
    public class FurnitureTests
    {
        // Every vertex of every part and its material, so any change in the generated piece shows.
        static string Fingerprint(GameObject piece) => string.Join("|", piece.GetComponentsInChildren<MeshFilter>().Select(f =>
            $"{f.sharedMesh.vertexCount}:{f.sharedMesh.vertices.Sum(v => (double)v.x * 1.3 + v.y * 2.1 + v.z * 3.7):F5}:{string.Join(",", f.GetComponent<MeshRenderer>().sharedMaterials.Select(Tint))}"));

        // Foliage shaders (potted flowers, planted trees) have no base colour: their material name stands in.
        static string Tint(Material m) => m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : m.name;

        static Bounds BoundsOf(GameObject piece)
        {
            var renderers = piece.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        [Test]
        public void EveryTypeIsTheSameFromTheSameSeedVariesWithTheSeedAndStandsOnTheFloor([Values] FurnitureType type)
        {
            var style = FurnitureStyle.FromSeed(3);
            {
                var a = Furniture.Create(type, 11, style);
                var b = Furniture.Create(type, 11, style);
                var c = Furniture.Create(type, 12, style);
                var other = Furniture.Create(type, 11, FurnitureStyle.FromSeed(4));
                try
                {
                    Assert.AreEqual(Fingerprint(a), Fingerprint(b), $"{type}: same seed, same piece");
                    if (type is not (FurnitureType.KitchenHearth or FurnitureType.AuctionPodium or FurnitureType.RunicAnvil or FurnitureType.ClassCrystal or FurnitureType.Counter
                        or FurnitureType.StorageRack or FurnitureType.StoreWeaponRack or FurnitureType.StoreArmourStand)) // one look so far; the counter changes with its level, the storeroom's with its goods
                        Assert.AreNotEqual(Fingerprint(a), Fingerprint(c), $"{type}: another seed, another variant");
                    if (!Furniture.IsModelled(type)) // modelled in Blender since 0.3.1, with its own materials
                        Assert.AreNotEqual(Fingerprint(a), Fingerprint(other), $"{type}: another guild style, other materials");
                    var bounds = BoundsOf(a);
                    if (type == FurnitureType.Chandelier) Assert.Greater(bounds.min.y, 2f, "a chandelier hangs above heads");
                    else if (Furniture.OnWall(type)) Assert.Greater(bounds.min.y, 1f, $"{type} hangs on the wall");
                    else if (type == FurnitureType.MissionBoard) Assert.AreEqual(Furniture.MissionBoardBottom, bounds.min.y, 0.011f, "the board hangs on the wall");
                    else Assert.AreEqual(0, bounds.min.y, 0.011f, $"{type} must stand on the floor, neither floating nor buried");
                    // The arch spans the avenue; a planted tree's crown spreads past its ring like the plot trees.
                    float maxSpan = type == FurnitureType.EntranceArch ? 22f : type == FurnitureType.PlantedTree ? 10f : 6.2f;
                    Assert.Less(Mathf.Max(bounds.size.x, bounds.size.z), maxSpan, $"{type} too big");
                    // The statue carries a whole baked adventurer in her Blender armour set, as heavy as one walking the plaza.
                    int maxTriangles = type == FurnitureType.GuildStatue ? 200000
                        : type == FurnitureType.Counter ? 42000 // one in the guild; its high-graphics model as approved (2026-12-27), 18 thousand in low
                        : Furniture.IsModelled(type) ? 25000 : 20000; // the Blender beds, chandeliers and plaza benches run from 20 to 25 thousand
                    Assert.Less(a.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3), maxTriangles, $"{type} too heavy");
                }
                finally
                {
                    foreach (var piece in new[] { a, b, c, other }) Object.DestroyImmediate(piece);
                }
            }
        }

        [Test]
        public void TheDisplayStandTopIsAboutOneMetreForEverySeed()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var stand = Furniture.Create(FurnitureType.Pedestal, seed, FurnitureStyle.FromSeed(seed));
                // 1 m of column plus the 6 cm velvet pad of the Blender model (0.3.1); the weapon floats at 1.6 m.
                Assert.AreEqual(1.03f, BoundsOf(stand).max.y, 0.036f, $"seed {seed}: the weapon floats over a 1 m top");
                Object.DestroyImmediate(stand);
            }
        }

        // The game sets position and rotation on the piece itself: a model whose root carried its own offset sank or lay down.
        [Test]
        public void PiecesKeepTheirPlaceOnTheFloorWhenTheGamePutsThemDown([Values] FurnitureType type)
        {
            var piece = Furniture.Create(type, 11, FurnitureStyle.FromSeed(3));
            Bounds Solid() // without the fire's particles, whose bounds lag behind
            {
                var meshes = piece.GetComponentsInChildren<MeshRenderer>();
                var b = meshes[0].bounds;
                foreach (var m in meshes) b.Encapsulate(m.bounds);
                return b;
            }
            var before = Solid();
            piece.transform.SetPositionAndRotation(new Vector3(5f, 0f, 3f), Quaternion.identity);
            var after = Solid();
            Object.DestroyImmediate(piece);
            Assert.Less(Vector3.Distance(before.center + new Vector3(5f, 0f, 3f), after.center), 0.02f, $"{type} moved off its spot: {before} -> {after}");
            Assert.Less(Vector3.Distance(before.size, after.size), 0.02f, $"{type} turned over: {before} -> {after}");
        }

        [TestCase("Perro")]
        [TestCase("Gato")]
        [TestCase("Lobo")]
        [TestCase("Zorro")]
        [TestCase("Slime")]
        public void MascotsStandUprightAndLookAhead(string name)
        {
            var pet = BlenderPropLoader.Instantiate($"Modelos/Gremio/Mascota{name}_v0");
            try
            {
                pet.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); // as the hall does
                var r = pet.GetComponentInChildren<MeshRenderer>();
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                int eyes = Array.FindIndex(r.sharedMaterials, m => m.name.Contains("Eye"));
                Assert.GreaterOrEqual(eyes, 0, "eyes");
                var at = r.transform.TransformPoint(mesh.GetSubMesh(eyes).bounds.center);
                Assert.Greater(at.z, 0.1f, "the face looks ahead: they walk with LookRotation");
                Assert.Greater(at.y, 0.2f, "the eyes are up");
                Assert.AreEqual(0f, r.bounds.min.y, 0.06f, "on the floor");
            }
            finally { Object.DestroyImmediate(pet); }
        }

        [Test]
        public void TheAuctionPodiumFacesTheRoom()
        {
            var podium = Furniture.Create(FurnitureType.AuctionPodium, 11, FurnitureStyle.FromSeed(3));
            var r = podium.GetComponentInChildren<MeshRenderer>();
            int gold = Array.FindIndex(r.sharedMaterials, m => m.name.Contains("Gold")); // the crest and trims of its front
            float z = r.transform.TransformPoint(r.GetComponent<MeshFilter>().sharedMesh.GetSubMesh(gold).bounds.center).z;
            Object.DestroyImmediate(podium);
            Assert.Less(z, -0.05f, "the front looks towards -z, as every piece");
        }

        [TearDown]
        public void BackToTheBareHall() => GuildHall.StartEmpty = true; // the game's default

        [Test]
        public void PlacementRefusesWallsPathsAndOtherPiecesButPiecesMayTouch()
        {
            GuildHall.StartEmpty = false; // the hall with its counter, board and stand in place
            GuildHall.ApplyPlan(GuildPlan.Starting());
            var freeReception = Rect.MinMaxRect(1.8f, -3.0f, 3.8f, -1.0f);
            Assert.IsTrue(GuildHall.Fits(freeReception, new Rect[0]), "free floor inside Reception");
            Assert.IsTrue(GuildHall.Fits(Rect.MinMaxRect(12.5f, -3.5f, 13.5f, -2.5f), new Rect[0]), "free corner inside BossOffice");
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(8.2f, -3.5f, 9.8f, -2.5f), new Rect[0]), "across the wall between Reception and BossOffice");
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(0f, -8f, 2f, -6f), new Rect[0]), "outside the building");
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(8.5f, 9.0f, 9.5f, 10.0f), new Rect[0]), "in the ClassRoom doorway");
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(-1.0f, -3.7f, 0.0f, -2.7f), new Rect[0]), "in the main entrance");
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(15.5f, 10.0f, 16.5f, 11.0f), new Rect[0]), "on the summoning circle");
            Assert.IsTrue(GuildHall.Fits(Rect.MinMaxRect(-1.5f, 9.8f, -0.5f, 10.8f), new Rect[0]), "the counter is the player's to move: a queue in the way is only pointed out (2026-12-27)");
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(7.6f, 6.4f, 8.4f, 7.4f), new Rect[0]), "in front of the mission board");
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(-6.0f, -2.5f, -5.0f, -1.5f), new Rect[0]), "in front of the display stand");
            Assert.IsFalse(GuildHall.Fits(freeReception, new[] { Rect.MinMaxRect(3.2f, -2.5f, 4.2f, -1.5f) }), "overlapping another piece");
            Assert.IsTrue(GuildHall.Fits(freeReception, new[] { Rect.MinMaxRect(3.8f, -3.0f, 4.4f, -1.0f) }), "side by side is fine");
        }

        [Test]
        public void ClassCrystalAndWideMissionBoardAreDeterministicAndStandOnFloor()
        {
            var style = FurnitureStyle.FromSeed(3);
            var crystalA = Furniture.CreateClassCrystal(11, style);
            var crystalB = Furniture.CreateClassCrystal(11, style);
            var boardA = Furniture.Create(FurnitureType.MissionBoard, 11, style, true, 5, 3.8f);
            var boardB = Furniture.Create(FurnitureType.MissionBoard, 11, style, true, 5, 3.8f);
            try
            {
                Assert.AreEqual(Fingerprint(crystalA), Fingerprint(crystalB));
                Assert.AreEqual(0f, BoundsOf(crystalA).min.y, 0.011f);
                Assert.AreEqual(Fingerprint(boardA), Fingerprint(boardB));
                Assert.AreEqual(Furniture.MissionBoardBottom, BoundsOf(boardA).min.y, 0.011f, "the board hangs on the wall since 0.3.0");
                Assert.Greater(BoundsOf(boardA).size.z + BoundsOf(boardA).size.x, 3.8f);
            }
            finally
            {
                foreach (var go in new[] { crystalA, crystalB, boardA, boardB }) Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TheCounterGrowsWithItsLevelAndDisplayCaseContainsAllGoodsInsideGlass()
        {
            foreach (int seed in new[] { 1, 7, 11, 21, 42 })
            {
                var style = FurnitureStyle.FromSeed(seed);
                var counters = new[] { 1, 2, 3 }.Select(l => Furniture.Create(FurnitureType.Counter, seed, style, width: GuildHall.CounterLength(l))).ToArray();
                var emptyCase = Furniture.Create(FurnitureType.DisplayCase, seed, style, notices: 0);
                var fullCase = Furniture.Create(FurnitureType.DisplayCase, seed, style, notices: 20);
                try
                {
                    for (int l = 1; l <= counters.Length; l++)
                    {
                        float across = BoundsOf(counters[l - 1]).size.x;
                        Assert.GreaterOrEqual(across, GuildHall.CounterLength(l) - 0.02f, $"level {l}: shorter than its queues need");
                        Assert.LessOrEqual(across, GuildHall.CounterLength(l) + 0.8f, $"level {l}: posts included");
                    }

                    var emptyBounds = BoundsOf(emptyCase);
                    var fullBounds = BoundsOf(fullCase);
                    Assert.Less(emptyBounds.size.x, 1.7f, $"seed {seed}: display case too wide");
                    Assert.Less(emptyBounds.size.y, 1.25f, $"seed {seed}: display case too tall");
                    Assert.AreEqual(emptyBounds.min.x, fullBounds.min.x, 0.001f, $"seed {seed}: goods extend min.x");
                    Assert.AreEqual(emptyBounds.min.y, fullBounds.min.y, 0.001f, $"seed {seed}: goods extend min.y");
                    Assert.AreEqual(emptyBounds.min.z, fullBounds.min.z, 0.001f, $"seed {seed}: goods extend min.z");
                    Assert.AreEqual(emptyBounds.max.x, fullBounds.max.x, 0.001f, $"seed {seed}: goods extend max.x");
                    Assert.AreEqual(emptyBounds.max.y, fullBounds.max.y, 0.001f, $"seed {seed}: goods extend max.y");
                    Assert.AreEqual(emptyBounds.max.z, fullBounds.max.z, 0.001f, $"seed {seed}: goods extend max.z");
                }
                finally
                {
                    foreach (var go in counters.Concat(new[] { emptyCase, fullCase })) Object.DestroyImmediate(go);
                }
            }
        }

        [Test]
        public void DisplayCaseSignsStayInsideTheGlassAndRenderEveryResourceSymbol()
        {
            var sampleIds = new[] { "madera_roble", "piedra", "piel_lobo", "pocion_menor", "gel_slime" };
            var style = FurnitureStyle.FromSeed(3);
            var plain = Furniture.Create(FurnitureType.DisplayCase, 11, style, notices: 10);
            var signed = Furniture.Create(FurnitureType.DisplayCase, 11, style, notices: 10, caseSigns: sampleIds);
            try
            {
                var plainBounds = BoundsOf(plain);
                var signedBounds = BoundsOf(signed);
                Assert.AreEqual(plainBounds.min.x, signedBounds.min.x, 0.001f, "signs extend min.x");
                Assert.AreEqual(plainBounds.min.y, signedBounds.min.y, 0.001f, "signs extend min.y");
                Assert.AreEqual(plainBounds.min.z, signedBounds.min.z, 0.001f, "signs extend min.z");
                Assert.AreEqual(plainBounds.max.x, signedBounds.max.x, 0.001f, "signs extend max.x");
                Assert.AreEqual(plainBounds.max.y, signedBounds.max.y, 0.001f, "signs extend max.y");
                Assert.AreEqual(plainBounds.max.z, signedBounds.max.z, 0.001f, "signs extend max.z");
                Assert.Greater(signed.GetComponentsInChildren<Renderer>().Length, plain.GetComponentsInChildren<Renderer>().Length, "signs add renderers");

                var allResources = new[]
                {
                    "gel_slime", "oreja_goblin", "piel_lobo", "colmillo_curvo", "esporas", "mineral_cobre", "carbon",
                    "mineral_hierro", "hierbas", "insignia_clan", "hueso_antiguo", "seda_arana", "escama_pantano",
                    "mercancia_robada", "hierba_cienaga", "madera_roble", "piedra", "colmillo_ogro", "esquirla_gargola",
                    "corazon_piedra", "lingote_viejo", "escama_guiverno", "acero_maldito", "cuerno_demonio",
                    "ala_murcielago", "chispa_fatua", "flor_lunar", "velo_espectral", "garra_necrofago",
                    "esencia_sombra", "pocion_menor", "antidoto", "mochila_grande",
                };
                for (int i = 0; i < allResources.Length; i += 10)
                {
                    var batch = allResources.Skip(i).Take(10).ToArray();
                    var c = Furniture.Create(FurnitureType.DisplayCase, 11, style, notices: 10, caseSigns: batch);
                    try
                    {
                        var b = BoundsOf(c);
                        Assert.GreaterOrEqual(b.min.x, plainBounds.min.x - 0.001f, $"batch {i}: min.x outside plain case");
                        Assert.GreaterOrEqual(b.min.y, plainBounds.min.y - 0.001f, $"batch {i}: min.y outside plain case");
                        Assert.GreaterOrEqual(b.min.z, plainBounds.min.z - 0.001f, $"batch {i}: min.z outside plain case");
                        Assert.LessOrEqual(b.max.x, plainBounds.max.x + 0.001f, $"batch {i}: max.x outside plain case");
                        Assert.LessOrEqual(b.max.y, plainBounds.max.y + 0.001f, $"batch {i}: max.y outside plain case");
                        Assert.LessOrEqual(b.max.z, plainBounds.max.z + 0.001f, $"batch {i}: max.z outside plain case");
                    }
                    finally
                    {
                        Object.DestroyImmediate(c);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(plain);
                Object.DestroyImmediate(signed);
            }
        }

        [Test]
        public void FootprintTurnsWithThePiece()
        {
            var bench = Furniture.Create(FurnitureType.Bench, 5, FurnitureStyle.FromSeed(1));
            bench.transform.position = new Vector3(3, 0, -2);
            var along = Furniture.Footprint(bench);
            bench.transform.rotation = Quaternion.Euler(0, 90, 0);
            var across = Furniture.Footprint(bench);
            Object.DestroyImmediate(bench);
            Assert.Greater(along.width, along.height, "a bench is long along x");
            Assert.AreEqual(along.width, across.height, 0.01f);
            Assert.AreEqual(along.height, across.width, 0.01f);
            Assert.AreEqual(3, along.center.x, 0.3f);
            Assert.AreEqual(-2, along.center.y, 0.3f);
        }

        [Test]
        public void StartingFurnitureHasNoOverlapsClearsDoorsAndLaysOutBossOfficeCleanly()
        {
            GuildHall.StartEmpty = false; // the furnished hall of guilds founded before 0.2.6
            foreach (int seed in new[] { 7, 21, 42, 123, 20261117 })
            {
                var taken = new List<Rect>();
                var salon = GuildHall.Build(GuildPlan.Starting(), seed, taken);
                try
                {
                    Assert.AreEqual(1f, GuildHall.CircleScale, 0.001f, $"seed {seed}: the ClassRoom should allow full CircleScale 1");

                    for (int i = 0; i < taken.Count; i++)
                    {
                        Assert.IsTrue(GuildHall.Inside(taken[i]), $"seed {seed}: starting piece {i} ({taken[i]}) must sit inside a room");
                        for (int j = i + 1; j < taken.Count; j++)
                            Assert.IsFalse(taken[i].Overlaps(taken[j]), $"seed {seed}: starting pieces {i} ({taken[i]}) and {j} ({taken[j]}) overlap");
                    }

                    var reception = GuildHall.CurrentPlan.Reception;
                    var office = GuildHall.CurrentPlan.Rooms.Single(r => r.Kind == RoomKind.BossOffice);
                    foreach (var door in GuildHall.CurrentPlan.Doors)
                    {
                        var dc = GuildHall.DoorCenter(door, 0f);
                        float dHalf = door.IsEntrance ? 1.5f
                            : (door.Connects(reception.Id) && door.Connects(office.Id)) ? 0.9f
                            : GuildHall.InnerDoorClear * 0.5f;
                        Rect clearZone = door.IsEntrance
                            ? Rect.MinMaxRect(dc.x - dHalf, dc.z + GuildHall.Thick * 0.5f, dc.x + dHalf, dc.z + GuildHall.Thick * 0.5f + 1.0f)
                            : door.Edge.IsHorizontal
                                ? Rect.MinMaxRect(dc.x - dHalf, dc.z - GuildHall.Thick * 0.5f - 1.0f, dc.x + dHalf, dc.z + GuildHall.Thick * 0.5f + 1.0f)
                                : Rect.MinMaxRect(dc.x - GuildHall.Thick * 0.5f - 1.0f, dc.z - dHalf, dc.x + GuildHall.Thick * 0.5f + 1.0f, dc.z + dHalf);
                        foreach (var fp in taken)
                            Assert.IsFalse(fp.Overlaps(clearZone), $"seed {seed}: starting piece {fp} blocks door {door.RoomA}<->{door.RoomB} clear zone {clearZone}");
                    }

                    // BossOffice (12 x 10 presidential hall): only the Boss desk in the far half and the BossChair behind it start there;
                    // visitor chairs, bookcases, banners, rug and chandelier are bought now (the cleanup decisions, 2026-12-08).
                    var oInner = GuildHall.InnerRect(office.Rect);
                    var officeRenderers = salon.GetComponentsInChildren<Transform>()
                        .Where(t => t.parent == salon.transform && t.name != "Edificio" && t.name != "Tejado" && t.name != "Colisiones")
                        .Where(t => t.position.x >= oInner.xMin - 0.01f && t.position.x <= oInner.xMax + 0.01f
                            && t.position.z >= oInner.yMin - 0.01f && t.position.z <= oInner.yMax + 0.01f)
                        .ToList();

                    var desk = officeRenderers.Single(t => t.name == "Escritorio del Jefe");
                    var deskFp = Furniture.Footprint(desk.gameObject);
                    Assert.Greater(desk.position.x, oInner.center.x, "desk must stand in the far half of BossOffice");
                    Assert.GreaterOrEqual(oInner.xMax - deskFp.xMax, 1.2f, "at least 1.2 m must remain free behind the desk");
                    Assert.GreaterOrEqual(deskFp.xMin - oInner.xMin, 1.5f, "at least 1.5 m must remain free in front of the desk");

                    var bossChair = officeRenderers.Single(t => t.name == "Sillón del Jefe");
                    Assert.Greater(bossChair.position.x, desk.position.x, "BossChair must sit behind the desk");
                    Assert.IsFalse(officeRenderers.Any(t => t.name is "Silla" or "Estantería" or "Estandarte" or "Alfombra" or "Candelabro"), "the rest of the office is bought");
                }
                finally
                {
                    Object.DestroyImmediate(salon);
                }
            }
        }

        [Test]
        public void EveryDoorsMeshOpeningAndColliderGapAreCentredOnTheSamePointOnAllFourDirections()
        {
            var fourWayPlan = GuildPlan.Starting();
            fourWayPlan.Add(RoomKind.DiningHall, new CellRect(3, 14, 7, 18)); // North door off-center at x = 4.5

            foreach (var plan in new[] { GuildPlan.Starting(), fourWayPlan })
            {
                var taken = new List<Rect>();
                var salon = GuildHall.Build(plan, 21, taken);
                try
                {
                    var edificio = salon.transform.Find("Edificio");
                    var colRoot = salon.transform.Find("Colisiones");
                    var colliders = colRoot.GetComponents<BoxCollider>()
                        .Where(c => c.center.y > 0f)
                        .ToList();

                    var tris = new List<(Bounds bounds, bool exists)>();
                    foreach (var mf in edificio.GetComponentsInChildren<MeshFilter>())
                    {
                        var mesh = mf.sharedMesh;
                        var verts = mesh.vertices;
                        var indices = mesh.triangles;
                        for (int i = 0; i < indices.Length; i += 3)
                        {
                            Vector3 v0 = verts[indices[i]], v1 = verts[indices[i + 1]], v2 = verts[indices[i + 2]];
                            var b = new Bounds(v0, Vector3.zero);
                            b.Encapsulate(v1);
                            b.Encapsulate(v2);
                            if (b.min.y < 1.05f && b.max.y > 0.95f)
                                tris.Add((b, true));
                        }
                    }

                    foreach (var door in plan.Doors)
                    {
                        Vector3 dc = GuildHall.DoorCenter(door, 0f);
                        bool horiz = door.Edge.IsHorizontal;
                        float dcU = horiz ? dc.x : dc.z;
                        float dcV = horiz ? dc.z : dc.x;

                        float meshLeft = float.NegativeInfinity, meshRight = float.PositiveInfinity;
                        foreach (var (b, _) in tris)
                        {
                            float minV = horiz ? b.min.z : b.min.x;
                            float maxV = horiz ? b.max.z : b.max.x;
                            if (maxV < dcV - 0.05f || minV > dcV + 0.05f) continue;
                            float minU = horiz ? b.min.x : b.min.z;
                            float maxU = horiz ? b.max.x : b.max.z;
                            if (maxU <= dcU + 0.05f && maxU > meshLeft) meshLeft = maxU;
                            if (minU >= dcU - 0.05f && minU < meshRight) meshRight = minU;
                        }
                        float hewn = plan == fourWayPlan ? 0.005f : 0.02f; // the modelled building's timber is hewn, not planed
                        float meshCenter = (meshLeft + meshRight) * 0.5f;

                        float colLeft = float.NegativeInfinity, colRight = float.PositiveInfinity;
                        foreach (var c in colliders)
                        {
                            float cV = horiz ? c.center.z : c.center.x;
                            float cVSize = horiz ? c.size.z : c.size.x;
                            if (Mathf.Abs(cV - dcV) > 0.01f || cVSize > GuildHall.Thick + 0.01f) continue;
                            float cU = horiz ? c.center.x : c.center.z;
                            float cUHalf = (horiz ? c.size.x : c.size.z) * 0.5f;
                            float minU = cU - cUHalf, maxU = cU + cUHalf;
                            if (maxU <= dcU + 0.05f && maxU > colLeft) colLeft = maxU;
                            if (minU >= dcU - 0.05f && minU < colRight) colRight = minU;
                        }
                        float colCenter = (colLeft + colRight) * 0.5f;

                        Assert.IsFalse(float.IsInfinity(meshLeft) || float.IsInfinity(meshRight), $"missing mesh jambs for door {door.Edge}");
                        Assert.IsFalse(float.IsInfinity(colLeft) || float.IsInfinity(colRight), $"missing collider gap for door {door.Edge}");
                        Assert.AreEqual(dcU, meshCenter, hewn, $"mesh opening center mismatch for door {door.Edge}");
                        Assert.AreEqual(dcU, colCenter, 0.005f, $"collider gap center mismatch for door {door.Edge}");
                        Assert.AreEqual(meshCenter, colCenter, hewn, $"mesh vs collider center mismatch for door {door.Edge}");
                        Assert.AreEqual(meshRight - meshLeft, colRight - colLeft, hewn, $"mesh vs collider width mismatch for door {door.Edge}");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(salon);
                }
            }
        }

        [Test]
        public void MissionBoardNoticeSlotsAttachContractTextsAndIgnoreExtraRows()
        {
            var style = FurnitureStyle.FromSeed(5);
            var board = Furniture.Create(FurnitureType.MissionBoard, 11, style, notices: 3);
            var smallBoard = Furniture.Create(FurnitureType.MissionBoard, 11, style, notices: 2);
            try
            {
                var rows = new[]
                {
                    new ContractRow("Cueva Oscura", Rank.D, ContractKind.Dungeon, 450, false, false, 2, null),
                    new ContractRow("Patrulla de la Muralla Antigua", Rank.F, ContractKind.Job, 150, true, false, 1, 21),
                    new ContractRow("Cripta Carmesi", Rank.E, ContractKind.Dungeon, 1250, true, true, 2, 21),
                };

                BoardNotices.Attach(board, rows);

                var slots = board.GetComponentsInChildren<NoticeSlot>();
                Assert.AreEqual(3, slots.Length);
                var meshes = board.GetComponentsInChildren<TextMesh>();
                Assert.AreEqual(3, meshes.Length);

                string allText = string.Join("\n", meshes.Select(m => m.text));
                StringAssert.Contains("Cueva Oscura", allText);
                StringAssert.Contains("Patrulla de la", allText);
                StringAssert.Contains("Cripta Carmesi", allText);
                StringAssert.Contains(Currency.Format(450), allText);
                StringAssert.Contains(Currency.Format(150), allText);
                StringAssert.Contains(Currency.Format(1250), allText);

                Assert.DoesNotThrow(() => BoardNotices.Attach(smallBoard, rows));
                Assert.AreEqual(2, smallBoard.GetComponentsInChildren<NoticeSlot>().Length);
                Assert.AreEqual(2, smallBoard.GetComponentsInChildren<TextMesh>().Length);
            }
            finally
            {
                Object.DestroyImmediate(board);
                Object.DestroyImmediate(smallBoard);
            }
        }

        [Test]
        public void ManaLampHasPointLightCompactFootprintAndHeightBetweenThreeAndThreePointFiveMetres()
        {
            foreach (int seed in new[] { 1, 7, 11, 21, 42 })
            {
                var lamp = Furniture.Create(FurnitureType.ManaLamp, seed, FurnitureStyle.FromSeed(seed));
                try
                {
                    var lights = lamp.GetComponentsInChildren<Light>();
                    Assert.AreEqual(1, lights.Length, $"seed {seed}: mana lamp must carry one point light");
                    Assert.AreEqual(LightType.Point, lights[0].type, $"seed {seed}: point light expected");
                    Assert.AreEqual(LightShadows.Soft, lights[0].shadows, $"seed {seed}: the author wants soft shadows from the lamps");
                    Assert.AreEqual(Furniture.ManaLampLightRange, lights[0].range, 0.01f, $"seed {seed}: light range");

                    var bounds = BoundsOf(lamp);
                    Assert.AreEqual(0f, bounds.min.y, 0.011f, $"seed {seed}: plinth must stand on the floor");
                    Assert.GreaterOrEqual(bounds.size.y, 3.0f, $"seed {seed}: lamp shorter than 3.0 m");
                    Assert.LessOrEqual(bounds.size.y, 3.5f, $"seed {seed}: lamp taller than 3.5 m");

                    var fp = Furniture.Footprint(lamp);
                    Assert.Greater(fp.width, 0.2f, $"seed {seed}: non-empty footprint width");
                    Assert.Greater(fp.height, 0.2f, $"seed {seed}: non-empty footprint depth");
                    Assert.Less(fp.width, 0.9f, $"seed {seed}: compact footprint width");
                    Assert.Less(fp.height, 0.9f, $"seed {seed}: compact footprint depth");
                }
                finally
                {
                    Object.DestroyImmediate(lamp);
                }
            }
        }

        [Test]
        public void OutdoorPlacementAllowsSquareAndRoadsidesAndBlocksBuildingPlotsPropsAndLanes()
        {
            GuildHall.ApplyPlan(GuildPlan.Starting());
            var townPlan = TownPlan.Generate(42);
            Rect LampAt(float x, float z) => Rect.MinMaxRect(x - 0.2f, z - 0.2f, x + 0.2f, z + 0.2f);

            var sq = GuildHall.SquareRect();
            float cz = sq.center.y;
            float mainHalf = (float)(townPlan.MainAvenue.Width * 0.5);

            // Allowed outdoor spots: free town square, 12 m guild yard, and main road side verge within 25 m of the square.
            var freeSquare = LampAt(3.0f, cz + 2.0f);
            Assert.IsTrue(GuildHall.FitsOutdoor(freeSquare, townPlan, Array.Empty<Rect>()), "free spot in the town square");
            Assert.IsTrue(GuildHall.FitsOutdoor(LampAt(-22.0f, 5.0f), townPlan, Array.Empty<Rect>()), "inside the 12 m guild perimeter");
            Assert.IsTrue(GuildHall.FitsOutdoor(LampAt(mainHalf + 1.5f, sq.yMin - 10.0f), townPlan, Array.Empty<Rect>()), "along the main road side verge");

            // Blocked spots: inside the guild, on its wall (+0.3 m), entrance strip, road lane, square props, plots, far away, other pieces.
            Assert.IsFalse(GuildHall.FitsOutdoor(LampAt(2.0f, 2.0f), townPlan, Array.Empty<Rect>()), "inside a guild room");
            Assert.IsFalse(GuildHall.FitsOutdoor(LampAt(21.2f, 2.0f), townPlan, Array.Empty<Rect>()), "within 0.3 m of a guild wall");
            Assert.IsFalse(GuildHall.FitsOutdoor(LampAt(GuildHall.EntranceCenter.x, cz + 2.0f), townPlan, Array.Empty<Rect>()), "in the 2.5 m entrance strip");
            Assert.IsFalse(GuildHall.FitsOutdoor(LampAt(0.0f, sq.yMin - 10.0f), townPlan, Array.Empty<Rect>()), "on the main road lane");
            Assert.IsFalse(GuildHall.FitsOutdoor(LampAt(-5.5f, cz + 1.8f), townPlan, Array.Empty<Rect>()), "on the square well");
            Assert.IsFalse(GuildHall.FitsOutdoor(LampAt(-3.2f, cz - 2.4f), townPlan, Array.Empty<Rect>()), "on a square bench");
            // Since 2026-12-02 street verges next to plots are allowed anywhere in town, not only 25 m from the square.
            Assert.IsTrue(GuildHall.FitsOutdoor(LampAt(mainHalf + 1.5f, sq.yMin - 30.0f), townPlan, Array.Empty<Rect>()), "street verge beyond 25 m from the square");
            Assert.IsFalse(GuildHall.FitsOutdoor(freeSquare, townPlan, new[] { freeSquare }), "overlapping another placed floor piece");
            // Since 2026-12-07 the whole town plaza is buildable, not only the square by the guild: some spot 40 m out fits.
            int plazaSpots = 0;
            for (int deg = 0; deg < 360; deg += 10)
            {
                float rad = deg * Mathf.Deg2Rad;
                if (GuildHall.FitsOutdoor(LampAt(40f * Mathf.Cos(rad), 40f * Mathf.Sin(rad)), townPlan, Array.Empty<Rect>())) plazaSpots++;
            }
            Assert.Greater(plazaSpots, 0, "free spots far out in the town plaza");

            var samplePlot = townPlan.Plots[0];
            Assert.IsFalse(GuildHall.FitsOutdoor(LampAt((float)samplePlot.Centre.X, (float)samplePlot.Centre.Z), townPlan, Array.Empty<Rect>()), "on a TownPlan plot");

            // Indoor pieces still cannot be placed outside.
            Assert.IsFalse(GuildHall.Fits(freeSquare, Array.Empty<Rect>()), "indoor rule still rejects outdoor spots");
        }

        [Test]
        public void NewOutdoorPiecesBuildAreOutdoorVaryBySeedAndRespectColliders()
        {
            var newOutdoor = new[]
            {
                FurnitureType.PlazaBench, FurnitureType.FlowerPot, FurnitureType.FlowerPots, FurnitureType.Planter,
                FurnitureType.StreetLamp, FurnitureType.BannerLamp, FurnitureType.Fountain, FurnitureType.GuildStatue,
                FurnitureType.PlantedTree, FurnitureType.EntranceArch,
            };
            var style = FurnitureStyle.FromSeed(3, Crest.FromSeed(5));
            foreach (var type in newOutdoor)
            {
                Assert.IsTrue(Furniture.IsOutdoor(type), $"{type} must be outdoor");
                Assert.IsTrue(Furniture.TakesFloor(type), $"{type} takes floor");
                var a = Furniture.Create(type, 21, style);
                var b = Furniture.Create(type, 22, style);
                try
                {
                    var filters = a.GetComponentsInChildren<MeshFilter>();
                    Assert.Greater(filters.Length, 0, $"{type} must build meshes");
                    Assert.Greater(filters.Sum(f => f.sharedMesh.vertexCount), 0, $"{type} must be non-empty");
                    Assert.AreNotEqual(Fingerprint(a), Fingerprint(b), $"{type} must vary with seed");

                    Furniture.AddCollider(a);
                    if (type == FurnitureType.StreetLamp || type == FurnitureType.BannerLamp)
                    {
                        var lights = a.GetComponentsInChildren<Light>();
                        Assert.AreEqual(1, lights.Length, $"{type} light count");
                        Assert.AreEqual(Furniture.StreetLampLightRange, lights[0].range, 0.01f, $"{type} range");
                        Assert.AreEqual(Furniture.StreetLampLightIntensity, lights[0].intensity, 0.01f, $"{type} intensity");
                        Assert.Less(lights[0].range, Furniture.ManaLampLightRange, $"{type} dimmer than mana lamp");
                        Assert.Less(lights[0].intensity, Furniture.ManaLampLightIntensity, $"{type} lower intensity than mana lamp");
                    }
                    else if (type == FurnitureType.EntranceArch)
                    {
                        var boxes = a.GetComponents<BoxCollider>();
                        Assert.AreEqual(2, boxes.Length, "arch collides on its two pillars only");
                        Assert.Less(boxes[0].center.x, -4f, "left pillar collider");
                        Assert.Greater(boxes[1].center.x, 4f, "right pillar collider");
                        Assert.IsFalse(boxes.Any(c => c.bounds.Contains(new Vector3(0f, 1f, 0f))), "road between arch pillars remains clear");
                    }
                    else if (type == FurnitureType.PlantedTree)
                    {
                        Assert.AreEqual(1, a.GetComponents<CapsuleCollider>().Length, "planted tree uses trunk capsule collider only");
                        Assert.AreEqual(0, a.GetComponents<BoxCollider>().Length, "planted tree has no box collider");
                    }
                    foreach (var plant in a.GetComponentsInChildren<NonCollidingPlant>(true))
                        Assert.AreEqual(0, plant.GetComponents<Collider>().Length, "plants inside pots/tree must never collide");
                }
                finally
                {
                    Object.DestroyImmediate(a);
                    Object.DestroyImmediate(b);
                }
            }
        }

        [Test]
        public void OutdoorPlacementAllowsStreetVergesAndMainAvenueArchOnlyInValidSpan()
        {
            GuildHall.ApplyPlan(GuildPlan.Starting());
            var townPlan = TownPlan.Generate(42);
            Rect PieceAt(float x, float z) => Rect.MinMaxRect(x - 0.25f, z - 0.25f, x + 0.25f, z + 0.25f);

            // Pick a ring-street point just outside the front edge of an outer-band plot (within OutdoorStreetVerge = 1.5 m).
            TownPlot ringPlot = townPlan.Plots.First(p => p.Band == 1 && p.Row == 0);
            var frontMid = 0.5 * (ringPlot.Corners[0] + ringPlot.Corners[1]);
            double facingRad = ringPlot.FacingDegrees * Math.PI / 180.0;
            var facing = new Point2(Math.Cos(facingRad), Math.Sin(facingRad));
            var vergePt = frontMid + facing * 0.75;
            Assert.IsTrue(townPlan.IsStreet(vergePt.X, vergePt.Z), "sample verge point must lie on street");
            Assert.IsTrue(GuildHall.FitsOutdoor(PieceAt((float)vergePt.X, (float)vergePt.Z), townPlan, Array.Empty<Rect>()),
                "street verge within 1.5 m of a plot edge must be buildable");

            // Midpoint of an 8 m ring street (> 1.5 m from every plot) must remain blocked.
            var midStreet = frontMid + facing * 4.0;
            Assert.IsTrue(townPlan.IsStreet(midStreet.X, midStreet.Z), "mid-street point lies on street");
            Assert.IsFalse(GuildHall.FitsOutdoor(PieceAt((float)midStreet.X, (float)midStreet.Z), townPlan, Array.Empty<Rect>()),
                "middle of ring street beyond 1.5 m verge must be blocked");

            // EntranceArch placement constraints.
            float gateZ = -(float)townPlan.WallRadius(TownTuning.MainAvenueAngle);
            float archZ = -((float)TownTuning.PlazaRadius + 14f);
            float span = (float)townPlan.MainAvenue.Width + 1f;
            Assert.IsTrue(GuildHall.FitsEntranceArch(new Vector3(0f, 0f, archZ), 0f, span, townPlan, gateZ, Array.Empty<Rect>()));
            Assert.IsTrue(GuildHall.FitsEntranceArch(new Vector3(0f, 0f, archZ), 180f, span, townPlan, gateZ, Array.Empty<Rect>()));
            Assert.IsFalse(GuildHall.FitsEntranceArch(new Vector3(4f, 0f, archZ), 0f, span, townPlan, gateZ, Array.Empty<Rect>()), "must stand at x = 0");
            Assert.IsFalse(GuildHall.FitsEntranceArch(new Vector3(0f, 0f, -((float)TownTuning.PlazaRadius + 2f)), 0f, span, townPlan, gateZ, Array.Empty<Rect>()), "too close to plaza");
            Assert.IsFalse(GuildHall.FitsEntranceArch(new Vector3(0f, 0f, gateZ + 6f), 0f, span, townPlan, gateZ, Array.Empty<Rect>()), "too close to gate");
            Assert.IsFalse(GuildHall.FitsEntranceArch(new Vector3(0f, 0f, archZ), 90f, span, townPlan, gateZ, Array.Empty<Rect>()), "must face along avenue");
        }
    }
}
