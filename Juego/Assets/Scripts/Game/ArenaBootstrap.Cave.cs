using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static ProceduralMesh;

public sealed partial class ArenaBootstrap
{
    sealed class CavePropEntry
    {
        public int ChamberId;
        public DungeonRoom Room;
        public Vector3 Position;
        public GameObject Root;
        public Transform ChestLid;
        public Transform CoreOrb;
        public Light CampfireLight;
        public bool Used;
    }

    sealed class FlowEntry
    {
        public (int X, int Z) Cell;
        public float NextBuildAt;
        public CaveFlow Flow;
    }

    sealed class DripEmitter
    {
        public AudioSource Source;
        public float NextDripAt;
        public System.Random Rng;
    }

    public CaveMap Cave { get; private set; }
    public bool PlayerTorchLit { get; private set; }
    public Light PlayerTorchLight => playerTorchLight;
    public IReadOnlyList<GameObject> CaveFeatureVisualsForTest => caveFeatureVisuals;

    readonly List<CavePropEntry> caveProps = new List<CavePropEntry>();
    readonly List<GameObject> caveFeatureVisuals = new List<GameObject>();
    readonly List<GameObject> secretDoorVisuals = new List<GameObject>();
    readonly List<(ArenaEnemy ally, Light light, float phase)> companionTorches = new List<(ArenaEnemy, Light, float)>();
    readonly List<DripEmitter> dripEmitters = new List<DripEmitter>();
    readonly Dictionary<(int cx0, int cz0), GameObject> caveChunks = new Dictionary<(int, int), GameObject>();
    readonly Dictionary<ArenaEnemy, FlowEntry> targetFlows = new Dictionary<ArenaEnemy, FlowEntry>();
    readonly Dictionary<ArenaEnemy, FlowEntry> investigateFlows = new Dictionary<ArenaEnemy, FlowEntry>();
    FlowEntry playerFlow;
    GameObject caveRoot, playerTorchRoot;
    Light playerTorchLight;
    float playerTorchPhase;
    Material[] caveFloorMats;
    Material caveWaterMat, caveWallMat, caveCeilMat;

    void BeginCaveOuting(Outing outing)
    {
        ClearCaveVisualsAndState();
        ControlsHelpOpen = false;
        Cave = CaveGenerator.Generate(OutingPlan, outing.Seed);
        BuildCave(Cave);

        var (ex, ez) = Cave.CellToWorld(Cave.Entrance.X, Cave.Entrance.Z);
        var entrancePos = new Vector3(ex, 0, ez);
        var face = Cave.EntranceFacing;
        float entranceYaw = (face.X != 0 || face.Z != 0) ? Mathf.Atan2(face.X, face.Z) * Mathf.Rad2Deg : 0f;
        var forward = Quaternion.Euler(0, entranceYaw, 0) * Vector3.forward;
        var side = Quaternion.Euler(0, entranceYaw, 0) * Vector3.right;

        Player.PlaceAt(entrancePos, entranceYaw);
        int livingCount = 0;
        for (int i = 0; i < Party.Length; i++)
            if (Party[i] && Party[i].Alive) livingCount++;
        int livingIndex = 0;
        for (int i = 0; i < Party.Length; i++)
        {
            var c = Party[i];
            if (!c) continue;
            if (c.Alive)
            {
                var spot = Clamp(CompanionSpot(entrancePos, side, forward, livingIndex++, livingCount), 0.6f);
                c.PlaceAt(spot, entranceYaw);
            }
            else
            {
                c.gameObject.SetActive(false);
            }
        }

        SetupCaveTorches(outing.Seed);
        if (Fx) Fx.StartCaveAmbience(CaveTuningGame.CaveAmbienceVolume);
        SpawnCaveContents();
        OutingGateOpen = false;
        outingState = OutingState.RoomActive;
        Banner(outing.Mission.Name, 3f);
        Note(outing.Mission.Name);
    }

    void ClearCaveVisualsAndState()
    {
        if (caveRoot) Destroy(caveRoot);
        if (playerTorchRoot) Destroy(playerTorchRoot);
        for (int i = 0; i < companionTorches.Count; i++)
            if (companionTorches[i].light) Destroy(companionTorches[i].light.gameObject);
        if (Fx) Fx.StopCaveAmbience();
        caveRoot = null;
        playerTorchRoot = null;
        playerTorchLight = null;
        PlayerTorchLit = false;
        secretHoldTime = 0f;
        caveProps.Clear();
        caveFeatureVisuals.Clear();
        secretDoorVisuals.Clear();
        companionTorches.Clear();
        dripEmitters.Clear();
        caveChunks.Clear();
        targetFlows.Clear();
        investigateFlows.Clear();
        playerFlow = null;
    }

    void SetupCaveTorches(int seed)
    {
        PlayerTorchLit = true;
        playerTorchPhase = (seed & 0xff) * 0.13f;
        playerTorchRoot = new GameObject("AntorchaJugador");
        playerTorchRoot.transform.SetParent(Player.transform, false);
        playerTorchRoot.transform.localPosition = new Vector3(
            CaveTuningGame.TorchHandOffsetX,
            CaveTuningGame.TorchHandHeight - 0.9f, // Player.transform sits at CharacterController centre (y = 0.9m)
            CaveTuningGame.TorchHandOffsetZ);
        playerTorchLight = playerTorchRoot.AddComponent<Light>();
        playerTorchLight.type = LightType.Point;
        playerTorchLight.color = CaveTuningGame.TorchColor;
        playerTorchLight.range = CaveTuningGame.TorchRange;
        playerTorchLight.intensity = CaveTuningGame.TorchIntensity;
        playerTorchLight.shadows = LightShadows.None;
        playerTorchLight.enabled = PlayerTorchLit;

        for (int i = 0; i < Party.Length; i++)
        {
            var ally = Party[i];
            if (!ally) continue;
            var torchGo = new GameObject("AntorchaAliado");
            torchGo.transform.SetParent(ally.transform, false);
            torchGo.transform.localPosition = new Vector3(-0.25f, CaveTuningGame.TorchHandHeight, 0.25f);
            var light = torchGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = CaveTuningGame.TorchColor;
            light.range = CaveTuningGame.CompanionTorchRange;
            light.intensity = CaveTuningGame.CompanionTorchIntensity;
            light.shadows = LightShadows.None;
            light.enabled = ally.Alive && ally.gameObject.activeSelf;
            companionTorches.Add((ally, light, ((ally.Spec.Seed + i * 37) & 0xff) * 0.17f));
        }
    }

    public void TogglePlayerTorch()
    {
        if (Cave == null) return;
        PlayerTorchLit = !PlayerTorchLit;
        if (playerTorchLight) playerTorchLight.enabled = PlayerTorchLit;
        Note(PlayerTorchLit ? "Antorcha encendida" : "Antorcha apagada");
    }

    public bool CompanionTorchLit(ArenaEnemy ally)
    {
        if (Cave == null || !ally || !ally.Alive) return false;
        for (int i = 0; i < companionTorches.Count; i++)
            if (companionTorches[i].ally == ally)
                return companionTorches[i].light && companionTorches[i].light.enabled;
        return false;
    }

    public bool IsLitByTorchOrCampfire(Vector3 worldPos)
    {
        if (Cave == null) return true;
        if (PlayerTorchLit && Player && FlatDistance(Player.transform.position, worldPos) <= CaveTuningGame.TorchRange
            && HasClearLine(Player.transform.position, worldPos))
            return true;
        for (int i = 0; i < companionTorches.Count; i++)
        {
            var (ally, light, _) = companionTorches[i];
            if (ally && ally.Alive && light && light.enabled
                && FlatDistance(ally.transform.position, worldPos) <= CaveTuningGame.CompanionTorchRange
                && HasClearLine(ally.transform.position, worldPos))
                return true;
        }
        for (int i = 0; i < caveProps.Count; i++)
        {
            var p = caveProps[i];
            if (p.CampfireLight && p.CampfireLight.enabled && p.CampfireLight.intensity > 0f
                && FlatDistance(p.Position, worldPos) <= p.CampfireLight.range
                && HasClearLine(p.Position, worldPos))
                return true;
        }
        return false;
    }

    public float SightLightFactorAt(Vector3 targetPos, bool carriesLitTorch)
    {
        if (Cave == null || CaveFullyLitForTest) return 1f;
        if (carriesLitTorch || IsLitByTorchOrCampfire(targetPos)) return 1f;
        return SenseTuning.DarkSightFactor;
    }

    void SpawnCaveContents()
    {
        for (int i = 0; i < Cave.Chambers.Count; i++)
        {
            var ch = Cave.Chambers[i];
            DungeonRoom room = null;
            if (ch.Secret)
            {
                if (ch.SecretIndex >= 0 && ch.SecretIndex < OutingPlan.Secrets.Count)
                    room = OutingPlan.Secrets[ch.SecretIndex];
            }
            else if (ch.PlanRoom >= 0 && ch.PlanRoom < OutingPlan.Rooms.Count)
            {
                room = OutingPlan.Rooms[ch.PlanRoom];
            }
            if (room == null) continue;

            var (wx, wz) = Cave.CellToWorld(ch.X, ch.Z);
            var centre = new Vector3(wx, 0, wz);

            if (room.Enemies.Count > 0 && (room.Kind is DungeonRoomKind.Combat or DungeonRoomKind.Boss || ch.Secret))
                SpawnCaveChamberEnemies(ch, room);

            switch (room.Kind)
            {
                case DungeonRoomKind.Safe:
                {
                    var (root, light) = BuildCampfireProp(centre);
                    root.transform.SetParent(caveRoot.transform, true);
                    caveProps.Add(new CavePropEntry { ChamberId = ch.Id, Room = room, Position = centre, Root = root, CampfireLight = light });
                    break;
                }
                case DungeonRoomKind.Chest:
                {
                    var (root, lid) = BuildChestProp(centre, room.Loot?.Rarity ?? Rarity.Common);
                    root.transform.SetParent(caveRoot.transform, true);
                    caveProps.Add(new CavePropEntry { ChamberId = ch.Id, Room = room, Position = centre, Root = root, ChestLid = lid });
                    break;
                }
                case DungeonRoomKind.Core:
                {
                    var (root, orb) = BuildCoreProp(centre);
                    root.transform.SetParent(caveRoot.transform, true);
                    caveProps.Add(new CavePropEntry { ChamberId = ch.Id, Room = room, Position = centre, Root = root, CoreOrb = orb });
                    break;
                }
            }
        }
    }

    void SpawnCaveChamberEnemies(CaveChamber ch, DungeonRoom room)
    {
        var openCells = new List<Vector3>();
        var edgeCells = new List<Vector3>();
        for (int z = 0; z < Cave.Height; z++)
        {
            for (int x = 0; x < Cave.Width; x++)
            {
                if (!Cave.Walkable(x, z) || Cave.ChamberAt(x, z) != ch.Id) continue;
                var (wx, wz) = Cave.CellToWorld(x, z);
                var p = new Vector3(wx, 0, wz);
                bool interior = Cave.Walkable(x - 1, z) && Cave.Walkable(x + 1, z) && Cave.Walkable(x, z - 1) && Cave.Walkable(x, z + 1);
                if (interior) openCells.Add(p);
                else edgeCells.Add(p);
            }
        }

        var roomRng = new System.Random(unchecked(ActiveOuting.Seed * 397 ^ (ch.Id * 7919 + 13)));
        Shuffle(openCells, roomRng);
        Shuffle(edgeCells, roomRng);
        var candidates = new List<Vector3>(openCells.Count + edgeCells.Count);
        candidates.AddRange(openCells);
        candidates.AddRange(edgeCells);

        var (cx, cz) = Cave.CellToWorld(ch.X, ch.Z);
        var chamberCentre = Clamp(new Vector3(cx, 0, cz), 0.6f);
        var spots = new List<Vector3>(room.Enemies.Count);

        for (int i = 0; i < room.Enemies.Count; i++)
        {
            var spec = room.Enemies[i];
            Vector3 spot;
            if (room.Kind == DungeonRoomKind.Boss && spec.IsBoss)
            {
                spot = chamberCentre;
            }
            else
            {
                spot = PickCaveEnemySpot(candidates, spots, CaveTuningGame.MinEnemySpawnSpread)
                    ?? PickCaveEnemySpot(candidates, spots, 1.1f)
                    ?? PickCaveEnemySpot(candidates, spots, 0.2f)
                    ?? chamberCentre;
            }
            spots.Add(spot);
            var e = Spawn(spec, spot);
            e.SetDormant(ch.Id);
        }
    }

    static Vector3? PickCaveEnemySpot(List<Vector3> candidates, List<Vector3> used, float minSpread)
    {
        float minSq = minSpread * minSpread;
        for (int i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i];
            bool ok = true;
            for (int j = 0; j < used.Count; j++)
            {
                if ((used[j] - c).sqrMagnitude < minSq) { ok = false; break; }
            }
            if (ok) return c;
        }
        return null;
    }

    static void Shuffle<T>(List<T> list, System.Random r)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = r.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // Builds the walkable cave geometry in chunks of at most 32x32 cells: floor (tinted by biome), water, jittered rock walls, ceiling, features, veins, and secret doors.
    // shortcut: the cave is walked flat at y = 0; upgrade when slopes are built.
    void BuildCave(CaveMap map)
    {
        caveRoot = new GameObject("Cueva");

        ApplyCaveLighting();
        foreach (var l in FindObjectsByType<Light>())
            if (l.type == LightType.Directional) l.enabled = false;

        caveFloorMats = new[]
        {
            MaterialFor(CaveTuningGame.FloorColor, 0f, Color.black, false, Furniture.Plaster, 0.15f),
            MaterialFor(CaveTuningGame.FungusFloorColor, 0f, Color.black, false, Furniture.Plaster, 0.18f),
            MaterialFor(CaveTuningGame.CrystalFloorColor, 0.1f, CaveTuningGame.CrystalFloorColor * 0.12f, false, Furniture.Plaster, 0.45f),
            MaterialFor(CaveTuningGame.MossFloorColor, 0f, Color.black, false, Furniture.Plaster, 0.12f),
            MaterialFor(CaveTuningGame.RubbleFloorColor, 0f, Color.black, false, Furniture.Plaster, 0.10f),
        };
        caveWaterMat = MaterialFor(CaveTuningGame.WaterColor, 0f, Color.black, false, null, 0.75f);
        caveWallMat = MaterialFor(CaveTuningGame.RockColor, 0f, Color.black, false, Furniture.Plaster, 0.1f);
        caveCeilMat = MaterialFor(CaveTuningGame.CeilingColor, 0f, Color.black, false, Furniture.Plaster, 0.08f);

        int chunkSize = CaveTuningGame.CaveMeshChunkSize;
        for (int cz0 = 0; cz0 < map.Height; cz0 += chunkSize)
        {
            int cz1 = Math.Min(map.Height, cz0 + chunkSize);
            for (int cx0 = 0; cx0 < map.Width; cx0 += chunkSize)
            {
                int cx1 = Math.Min(map.Width, cx0 + chunkSize);
                BuildCaveChunk(map, cx0, cz0, cx1, cz1);
            }
        }

        BuildCaveFeatures(map);
        BuildCaveVeins(map);
        BuildCaveSecretDoors(map);
    }

    static void ApplyCaveLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        if (CaveFullyLitForTest)
        {
            RenderSettings.fog = false;
            RenderSettings.ambientLight = CaveTuningGame.TemporaryAmbientColor;
            return;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = CaveTuningGame.CaveFogColor;
        RenderSettings.fogDensity = CaveTuningGame.CaveFogDensity;
        RenderSettings.ambientLight = CaveTuningGame.CaveDarkAmbient;
    }

    static readonly string[] BiomeMeshPrefixes = { "Suelo", "Hongos", "Cristal", "Musgo", "Escombros" };

    void BuildCaveChunk(CaveMap map, int cx0, int cz0, int cx1, int cz1)
    {
        var chunkGo = new GameObject($"Bloque_{cx0}_{cz0}");
        chunkGo.transform.SetParent(caveRoot.transform, false);
        var owned = chunkGo.AddComponent<OwnedMeshes>();
        caveChunks[(cx0, cz0)] = chunkGo;

        var floorBuilders = new MeshBuilder[caveFloorMats.Length];
        var hasFloor = new bool[caveFloorMats.Length];
        for (int b = 0; b < floorBuilders.Length; b++) floorBuilders[b] = new MeshBuilder();
        var waterB = new MeshBuilder();
        var wallB = new MeshBuilder();
        var ceilB = new MeshBuilder();
        bool hasWater = false, hasWall = false, hasCeil = false;

        float cellSize = map.CellSize;
        float half = cellSize * 0.5f;
        float wallH = CaveTuningGame.CaveWallHeight;
        float waterDrop = CaveTuningGame.WaterFloorDrop;

        for (int cz = cz0; cz < cz1; cz++)
        {
            for (int cx = cx0; cx < cx1; cx++)
            {
                var cell = map.Cell(cx, cz);
                if (cell == CaveCell.Rock) continue;

                var (wx, wz) = map.CellToWorld(cx, cz);
                float x0 = wx - half, x1 = wx + half;
                float z0 = wz - half, z1 = wz + half;
                bool isWater = cell == CaveCell.Water;
                float yBot = isWater ? -waterDrop : 0f;

                int biomeIdx = isWater ? 0 : Math.Clamp((int)map.Biome(cx, cz), 0, floorBuilders.Length - 1);
                var fb = isWater ? waterB : floorBuilders[biomeIdx];
                int fa = fb.Add(new Vector3(x0, yBot, z0));
                int fbv = fb.Add(new Vector3(x0, yBot, z1));
                int fc = fb.Add(new Vector3(x1, yBot, z1));
                int fd = fb.Add(new Vector3(x1, yBot, z0));
                fb.Quad(fa, fbv, fc, fd);
                if (isWater) hasWater = true;
                else hasFloor[biomeIdx] = true;

                // Small vertical step skirt where dry floor borders recessed water.
                if (isWater)
                {
                    AddWaterSkirtIfFloor(map, cx, cz, 0, 1, x0, z1, x1, z1, -waterDrop, 0f, floorBuilders, hasFloor);
                    AddWaterSkirtIfFloor(map, cx, cz, 0, -1, x1, z0, x0, z0, -waterDrop, 0f, floorBuilders, hasFloor);
                    AddWaterSkirtIfFloor(map, cx, cz, 1, 0, x1, z1, x1, z0, -waterDrop, 0f, floorBuilders, hasFloor);
                    AddWaterSkirtIfFloor(map, cx, cz, -1, 0, x0, z0, x0, z1, -waterDrop, 0f, floorBuilders, hasFloor);
                }

                // Ceiling quad shares top corner positions with walls so there are no gaps.
                Vector3 c00 = CaveTopCorner(map, cx, cz, wallH);
                Vector3 c01 = CaveTopCorner(map, cx, cz + 1, wallH);
                Vector3 c11 = CaveTopCorner(map, cx + 1, cz + 1, wallH);
                Vector3 c10 = CaveTopCorner(map, cx + 1, cz, wallH);
                int ca = ceilB.Add(c00);
                int cb = ceilB.Add(c10);
                int cc = ceilB.Add(c11);
                int cd = ceilB.Add(c01);
                ceilB.Quad(ca, cb, cc, cd);
                hasCeil = true;

                // Rock walls wherever a walkable cell borders rock; floor edge stays unjittered.
                if (map.Cell(cx, cz + 1) == CaveCell.Rock)
                {
                    AddWallQuad(wallB, new Vector3(x0, yBot, z1), new Vector3(x1, yBot, z1), c01, c11);
                    hasWall = true;
                }
                if (map.Cell(cx, cz - 1) == CaveCell.Rock)
                {
                    AddWallQuad(wallB, new Vector3(x1, yBot, z0), new Vector3(x0, yBot, z0), c10, c00);
                    hasWall = true;
                }
                if (map.Cell(cx + 1, cz) == CaveCell.Rock)
                {
                    AddWallQuad(wallB, new Vector3(x1, yBot, z1), new Vector3(x1, yBot, z0), c11, c10);
                    hasWall = true;
                }
                if (map.Cell(cx - 1, cz) == CaveCell.Rock)
                {
                    AddWallQuad(wallB, new Vector3(x0, yBot, z0), new Vector3(x0, yBot, z1), c00, c01);
                    hasWall = true;
                }
            }
        }

        for (int b = 0; b < floorBuilders.Length; b++)
            if (hasFloor[b]) AttachCaveMesh($"{BiomeMeshPrefixes[b]}_{cx0}_{cz0}", floorBuilders[b].Build(BiomeMeshPrefixes[b], true), caveFloorMats[b], owned, chunkGo.transform);
        if (hasWater) AttachCaveMesh($"Agua_{cx0}_{cz0}", waterB.Build("AguaCueva", true), caveWaterMat, owned, chunkGo.transform);
        if (hasWall) AttachCaveMesh($"Roca_{cx0}_{cz0}", wallB.Build("RocaCueva", true), caveWallMat, owned, chunkGo.transform);
        if (hasCeil) AttachCaveMesh($"Techo_{cx0}_{cz0}", ceilB.Build("TechoCueva", true), caveCeilMat, owned, chunkGo.transform);
    }

    static void AddWaterSkirtIfFloor(CaveMap map, int cx, int cz, int dx, int dz, float ax, float az, float bx, float bz, float yLow, float yHigh, MeshBuilder[] floorBuilders, bool[] hasFloor)
    {
        if (map.Cell(cx + dx, cz + dz) != CaveCell.Floor) return;
        int biomeIdx = Math.Clamp((int)map.Biome(cx + dx, cz + dz), 0, floorBuilders.Length - 1);
        AddWallQuad(floorBuilders[biomeIdx], new Vector3(ax, yLow, az), new Vector3(bx, yLow, bz), new Vector3(ax, yHigh, az), new Vector3(bx, yHigh, bz));
        hasFloor[biomeIdx] = true;
    }

    void RebuildCaveChunksForCells(IReadOnlyList<(int X, int Z)> cells)
    {
        if (Cave == null || !caveRoot || cells == null || cells.Count == 0) return;
        int cs = CaveTuningGame.CaveMeshChunkSize;
        var dirty = new HashSet<(int cx0, int cz0)>();
        void Mark(int gx, int gz)
        {
            if (!Cave.InBounds(gx, gz)) return;
            dirty.Add(((gx / cs) * cs, (gz / cs) * cs));
        }
        for (int i = 0; i < cells.Count; i++)
        {
            var (x, z) = cells[i];
            Mark(x, z);
            Mark(x + 1, z);
            Mark(x - 1, z);
            Mark(x, z + 1);
            Mark(x, z - 1);
        }
        foreach (var (cx0, cz0) in dirty)
        {
            if (caveChunks.TryGetValue((cx0, cz0), out var oldChunk) && oldChunk)
                Destroy(oldChunk);
            int cx1 = Math.Min(Cave.Width, cx0 + cs);
            int cz1 = Math.Min(Cave.Height, cz0 + cs);
            BuildCaveChunk(Cave, cx0, cz0, cx1, cz1);
        }
    }

    static void AddWallQuad(MeshBuilder b, Vector3 botLeft, Vector3 botRight, Vector3 topLeft, Vector3 topRight)
    {
        int p0 = b.Add(botLeft);
        int t0 = b.Add(topLeft);
        int t1 = b.Add(topRight);
        int p1 = b.Add(botRight);
        b.Quad(p0, t0, t1, p1);
    }

    static Vector3 CaveTopCorner(CaveMap map, int vx, int vz, float wallH)
    {
        float ux = (vx - map.Entrance.X - 0.5f) * map.CellSize;
        float uz = (vz - map.Entrance.Z - 0.5f) * map.CellSize;
        float jx = (CaveCornerHash(map.Seed, vx, vz, 17) * 2f - 1f) * CaveTuningGame.WallVertexJitter;
        float jz = (CaveCornerHash(map.Seed, vx, vz, 53) * 2f - 1f) * CaveTuningGame.WallVertexJitter;
        return new Vector3(ux + jx, wallH, uz + jz);
    }

    static float CaveCornerHash(int seed, int vx, int vz, int salt)
    {
        unchecked
        {
            uint h = (uint)seed * 374761393u + (uint)vx * 668265263u + (uint)vz * 2147483647u + (uint)salt * 1274126177u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffffu) / 65535f;
        }
    }

    void AttachCaveMesh(string name, Mesh mesh, Material mat, OwnedMeshes owned, Transform parent)
    {
        owned.Meshes.Add(mesh);
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---------- Procedural cave features, ore veins, and secret doors ----------

    void BuildCaveFeatures(CaveMap map)
    {
        var featuresRoot = new GameObject("Rasgos");
        featuresRoot.transform.SetParent(caveRoot.transform, false);
        var featuresOwned = featuresRoot.AddComponent<OwnedMeshes>();

        var rockFinish = Furniture.Plain(CaveTuningGame.RockColor, 0f, 0.15f);
        var darkRockFinish = Furniture.Plain(CaveTuningGame.RockColor * 0.8f, 0f, 0.12f);
        var boneFinish = Furniture.Plain(new Color(0.84f, 0.80f, 0.70f), 0f, 0.35f);
        var wetDiscFinish = Furniture.Plain(new Color(0.11f, 0.24f, 0.35f), 0f, 0.94f);
        var rippleFinish = Furniture.Plain(new Color(0.24f, 0.42f, 0.56f), 0f, 0.90f);
        var bridgeFinish = Furniture.Plain(new Color(0.32f, 0.27f, 0.22f), 0f, 0.22f);
        var trapMarkFinish = Furniture.Plain(new Color(0.36f, 0.18f, 0.14f), 0f, 0.20f);
        var puzzleMarkFinish = Furniture.Plain(new Color(0.24f, 0.34f, 0.44f), 0f, 0.30f);
        var secretHintFinish = Furniture.Plain(Color.Lerp(CaveTuningGame.FloorColor, CaveTuningGame.RockColor, 0.55f), 0f, 0.20f);
        var webMat = MaterialFor(new Color(0.82f, 0.82f, 0.80f), 0f, Color.black, true, null, 0.1f);

        for (int i = 0; i < map.Features.Count; i++)
        {
            var f = map.Features[i];
            var (fx, fz) = map.CellToWorld(f.X, f.Z);
            var cellRng = new System.Random(unchecked(map.Seed * 911 + i * 7919 + (int)f.Kind * 31));

            if (f.Kind == CaveFeatureKind.Alcove)
            {
                var empty = new GameObject($"Rasgo_{i}_Alcove");
                empty.transform.SetParent(featuresRoot.transform, false);
                empty.transform.position = new Vector3(fx, 0f, fz);
                caveFeatureVisuals.Add(empty);
                continue;
            }

            if (f.Kind == CaveFeatureKind.Webs)
            {
                var webGo = BuildWebFeature(map, f, i, webMat, featuresOwned);
                webGo.transform.SetParent(featuresRoot.transform, false);
                caveFeatureVisuals.Add(webGo);
                continue;
            }

            var kit = new FurnitureKit(unchecked(map.Seed + i * 131), null);
            var cells = f.Cells.Count > 0 ? f.Cells : new List<(int X, int Z)> { (f.X, f.Z) };

            switch (f.Kind)
            {
                case CaveFeatureKind.Stalagmites:
                    for (int c = 0; c < cells.Count; c++)
                    {
                        var (cx, cz) = cells[c];
                        var (wx, wz) = map.CellToWorld(cx, cz);
                        // Broad central cone + flanking perimeter cones so tapered tips read around the 1m rock column.
                        float mainH = 2.6f + (float)cellRng.NextDouble() * 0.9f;
                        kit.Shape(rockFinish, kit.Temp(Lathe(new[] { new Vector2(0.72f, 0f), new Vector2(0.40f, mainH * 0.45f), new Vector2(0.06f, mainH) }, 7, true)),
                            new Vector3(wx - fx, 0f, wz - fz));
                        for (int s = 0; s < 3; s++)
                        {
                            float ang = s * (Mathf.PI * 2f / 3f) + (float)cellRng.NextDouble() * 0.6f;
                            float dist = 0.40f + (float)cellRng.NextDouble() * 0.14f;
                            float r = 0.22f + (float)cellRng.NextDouble() * 0.12f;
                            float h = 0.85f + (float)cellRng.NextDouble() * 0.85f;
                            kit.Shape(darkRockFinish, kit.Temp(Lathe(new[] { new Vector2(r, 0f), new Vector2(r * 0.48f, h * 0.55f), new Vector2(0f, h) }, 6, true)),
                                new Vector3(wx - fx + Mathf.Cos(ang) * dist, 0f, wz - fz + Mathf.Sin(ang) * dist));
                        }
                    }
                    break;

                case CaveFeatureKind.FallenRocks:
                    for (int c = 0; c < cells.Count; c++)
                    {
                        var (cx, cz) = cells[c];
                        var (wx, wz) = map.CellToWorld(cx, cz);
                        for (int r = 0; r < 4; r++)
                        {
                            float ox = ((float)cellRng.NextDouble() - 0.5f) * 0.65f;
                            float oz = ((float)cellRng.NextDouble() - 0.5f) * 0.65f;
                            float sx = 0.18f + (float)cellRng.NextDouble() * 0.20f;
                            float sy = 0.09f + (float)cellRng.NextDouble() * 0.12f;
                            float sz = 0.18f + (float)cellRng.NextDouble() * 0.20f;
                            kit.Ball(r % 2 == 0 ? rockFinish : darkRockFinish,
                                new Vector3(wx - fx + ox, sy * 0.35f, wz - fz + oz),
                                new Vector3(sx, sy, sz));
                        }
                    }
                    break;

                case CaveFeatureKind.Bones:
                    for (int b = 0; b < 4; b++)
                    {
                        float ang = (float)cellRng.NextDouble() * Mathf.PI * 2f;
                        float len = 0.28f + (float)cellRng.NextDouble() * 0.22f;
                        float ox = ((float)cellRng.NextDouble() - 0.5f) * 0.45f;
                        float oz = ((float)cellRng.NextDouble() - 0.5f) * 0.45f;
                        var a = new Vector3(ox - Mathf.Cos(ang) * len * 0.5f, 0.025f, oz - Mathf.Sin(ang) * len * 0.5f);
                        var e = new Vector3(ox + Mathf.Cos(ang) * len * 0.5f, 0.025f, oz + Mathf.Sin(ang) * len * 0.5f);
                        kit.Rod(boneFinish, a, e, 0.022f);
                        kit.Ball(boneFinish, a, new Vector3(0.06f, 0.045f, 0.06f));
                        kit.Ball(boneFinish, e, new Vector3(0.06f, 0.045f, 0.06f));
                    }
                    kit.Ball(boneFinish, new Vector3(0.08f, 0.06f, -0.06f), new Vector3(0.14f, 0.11f, 0.16f));
                    break;

                case CaveFeatureKind.DripPool:
                    for (int c = 0; c < cells.Count; c++)
                    {
                        var (cx, cz) = cells[c];
                        var (wx, wz) = map.CellToWorld(cx, cz);
                        float yBase = map.Cell(cx, cz) == CaveCell.Water ? -CaveTuningGame.WaterFloorDrop + 0.012f : 0.012f;
                        kit.Shape(wetDiscFinish, kit.Temp(Lathe(new[] { new Vector2(0.38f, 0f), new Vector2(0.34f, 0.015f), new Vector2(0f, 0.018f) }, 16)),
                            new Vector3(wx - fx, yBase, wz - fz));
                        kit.Shape(rippleFinish, kit.Temp(Ring(0.24f, 0.01f, 16)),
                            new Vector3(wx - fx, yBase + 0.016f, wz - fz), new Vector3(90f, 0f, 0f));
                    }
                    break;

                case CaveFeatureKind.Ledge:
                {
                    float hx = map.Walkable(f.X + 1, f.Z) ? map.HeightAt(f.X + 1, f.Z) - map.HeightAt(f.X, f.Z)
                        : map.Walkable(f.X - 1, f.Z) ? map.HeightAt(f.X, f.Z) - map.HeightAt(f.X - 1, f.Z) : 0f;
                    float hz = map.Walkable(f.X, f.Z + 1) ? map.HeightAt(f.X, f.Z + 1) - map.HeightAt(f.X, f.Z)
                        : map.Walkable(f.X, f.Z - 1) ? map.HeightAt(f.X, f.Z) - map.HeightAt(f.X, f.Z - 1) : 0f;
                    float stepYaw = (Mathf.Abs(hx) + Mathf.Abs(hz)) > 1e-4f ? Mathf.Atan2(hx, hz) * Mathf.Rad2Deg : 0f;
                    kit.Push(Vector3.zero, stepYaw);
                    kit.Box(darkRockFinish, new Vector3(0f, 0.04f, -0.18f), new Vector3(0.92f, 0.08f, 0.42f));
                    kit.Box(rockFinish, new Vector3(0f, 0.08f, 0.20f), new Vector3(0.92f, 0.16f, 0.40f));
                    kit.Pop();
                    break;
                }

                case CaveFeatureKind.NarrowBridge:
                    for (int c = 0; c < cells.Count; c++)
                    {
                        var (cx, cz) = cells[c];
                        var (wx, wz) = map.CellToWorld(cx, cz);
                        float lx = wx - fx, lz = wz - fz;
                        kit.Box(bridgeFinish, new Vector3(lx, 0.025f, lz), new Vector3(0.90f, 0.05f, 0.90f));
                        if (map.Cell(cx + 1, cz) == CaveCell.Water) kit.Box(darkRockFinish, new Vector3(lx + 0.42f, 0.06f, lz), new Vector3(0.08f, 0.08f, 0.92f));
                        if (map.Cell(cx - 1, cz) == CaveCell.Water) kit.Box(darkRockFinish, new Vector3(lx - 0.42f, 0.06f, lz), new Vector3(0.08f, 0.08f, 0.92f));
                        if (map.Cell(cx, cz + 1) == CaveCell.Water) kit.Box(darkRockFinish, new Vector3(lx, 0.06f, lz + 0.42f), new Vector3(0.92f, 0.08f, 0.08f));
                        if (map.Cell(cx, cz - 1) == CaveCell.Water) kit.Box(darkRockFinish, new Vector3(lx, 0.06f, lz - 0.42f), new Vector3(0.92f, 0.08f, 0.08f));
                    }
                    break;

                case CaveFeatureKind.TrapSpot:
                    kit.Box(trapMarkFinish, new Vector3(0f, 0.01f, 0f), new Vector3(0.62f, 0.016f, 0.62f));
                    kit.Box(darkRockFinish, new Vector3(0f, 0.016f, 0f), new Vector3(0.46f, 0.016f, 0.46f));
                    break;

                case CaveFeatureKind.PuzzleSpot:
                    kit.Shape(puzzleMarkFinish, kit.Temp(Ring(0.34f, 0.02f, 16)), new Vector3(0f, 0.012f, 0f), new Vector3(90f, 0f, 0f));
                    kit.Box(puzzleMarkFinish, new Vector3(0f, 0.012f, 0f), new Vector3(0.32f, 0.014f, 0.05f), new Vector3(0f, 45f, 0f));
                    kit.Box(puzzleMarkFinish, new Vector3(0f, 0.012f, 0f), new Vector3(0.32f, 0.014f, 0.05f), new Vector3(0f, -45f, 0f));
                    break;

                case CaveFeatureKind.SecretHint:
                    kit.Box(secretHintFinish, new Vector3(0f, 0.012f, 0f), new Vector3(0.76f, 0.024f, 0.68f), new Vector3(0f, (float)cellRng.NextDouble() * 40f - 20f, 0f));
                    kit.Ball(darkRockFinish, new Vector3(0.18f, 0.03f, -0.14f), new Vector3(0.16f, 0.06f, 0.14f));
                    break;
            }

            var go = kit.Build($"Rasgo_{i}_{f.Kind}");
            go.transform.SetParent(featuresRoot.transform, false);
            go.transform.position = new Vector3(fx, 0f, fz);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                r.shadowCastingMode = ShadowCastingMode.Off;

            if (f.Kind == CaveFeatureKind.DripPool && Fx && Fx.DripClip)
            {
                var src = go.AddComponent<AudioSource>();
                src.clip = Fx.DripClip;
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.minDistance = 1f;
                src.maxDistance = CaveTuningGame.DripAudibleRange;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.volume = CaveTuningGame.DripVolume;
                float firstDelay = (float)cellRng.NextDouble() * CaveTuningGame.DripMaxInterval;
                dripEmitters.Add(new DripEmitter { Source = src, NextDripAt = Time.time + firstDelay, Rng = cellRng });
            }

            caveFeatureVisuals.Add(go);
        }
    }

    static GameObject BuildWebFeature(CaveMap map, CaveFeature f, int index, Material webMat, OwnedMeshes owned)
    {
        var (fx, fz) = map.CellToWorld(f.X, f.Z);
        float half = map.CellSize * 0.5f;
        int rockDx = 1, rockDz = 1;
        if (map.Cell(f.X + 1, f.Z) == CaveCell.Rock) rockDx = 1;
        else if (map.Cell(f.X - 1, f.Z) == CaveCell.Rock) rockDx = -1;
        if (map.Cell(f.X, f.Z + 1) == CaveCell.Rock) rockDz = 1;
        else if (map.Cell(f.X, f.Z - 1) == CaveCell.Rock) rockDz = -1;

        var mb = new MeshBuilder();
        var anchor = new Vector3(rockDx * half, CaveTuningGame.CaveWallHeight - 0.15f, rockDz * half);
        var edgeA = new Vector3(-rockDx * half * 0.6f, CaveTuningGame.CaveWallHeight - 0.25f, rockDz * half);
        var edgeB = new Vector3(rockDx * half, CaveTuningGame.CaveWallHeight - 0.25f, -rockDz * half * 0.6f);
        var edgeDown = new Vector3(rockDx * half, 1.85f, rockDz * half);

        void Strand(Vector3 p, Vector3 q, float w)
        {
            var perp = Vector3.Cross((q - p).normalized, Vector3.up);
            if (perp.sqrMagnitude < 1e-4f) perp = Vector3.right;
            perp = perp.normalized * w;
            int v0 = mb.Add(p - perp);
            int v1 = mb.Add(p + perp);
            int v2 = mb.Add(q + perp);
            int v3 = mb.Add(q - perp);
            mb.Quad(v0, v1, v2, v3);
        }

        const int Spokes = 5;
        var tips = new Vector3[Spokes];
        for (int s = 0; s < Spokes; s++)
        {
            float t = s / (float)(Spokes - 1);
            var across = Vector3.Lerp(edgeA, edgeB, t);
            tips[s] = Vector3.Lerp(across, edgeDown, 0.35f * Mathf.Sin(t * Mathf.PI));
            Strand(anchor, tips[s], 0.012f);
        }
        for (int ring = 1; ring <= 3; ring++)
        {
            float r = ring / 3.5f;
            for (int s = 0; s + 1 < Spokes; s++)
                Strand(Vector3.Lerp(anchor, tips[s], r), Vector3.Lerp(anchor, tips[s + 1], r), 0.009f);
        }

        var mesh = mb.Build($"Telarana_{index}", true);
        owned.Meshes.Add(mesh);
        var go = new GameObject($"Rasgo_{index}_Webs", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.position = new Vector3(fx, 0f, fz);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = webMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    void BuildCaveVeins(CaveMap map)
    {
        if (map.Veins.Count == 0) return;
        var veinsRoot = new GameObject("Vetas");
        veinsRoot.transform.SetParent(caveRoot.transform, false);

        var copperFinish = new Finish(MaterialFor(CaveTuningGame.CopperOreColor, 0.72f, CaveTuningGame.CopperOreColor * CaveTuningGame.OreGlintStrength, false, Furniture.Plaster, 0.80f), 1f);
        var ironFinish = new Finish(MaterialFor(CaveTuningGame.IronOreColor, 0.78f, CaveTuningGame.IronOreColor * CaveTuningGame.OreGlintStrength, false, Furniture.Plaster, 0.82f), 1f);
        var coalFinish = new Finish(MaterialFor(CaveTuningGame.CoalOreColor, 0.25f, new Color(0.10f, 0.11f, 0.14f) * CaveTuningGame.CoalGlintStrength * 8f, false, Furniture.Plaster, 0.68f), 1f);

        float half = map.CellSize * 0.5f;
        (int dx, int dz)[] card = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        for (int i = 0; i < map.Veins.Count; i++)
        {
            var v = map.Veins[i];
            var finish = v.Ore switch
            {
                CaveOre.Copper => copperFinish,
                CaveOre.Iron => ironFinish,
                _ => coalFinish,
            };
            var kit = new FurnitureKit(unchecked(map.Seed * 313 + i * 97), null);
            var vr = new System.Random(unchecked(map.Seed * 521 + i * 7919));
            bool anyPatch = false;

            for (int c = 0; c < v.Cells.Count; c++)
            {
                var (vx, vz) = v.Cells[c];
                var (wx, wz) = map.CellToWorld(vx, vz);
                for (int d = 0; d < card.Length; d++)
                {
                    int nx = vx + card[d].dx;
                    int nz = vz + card[d].dz;
                    if (!map.Walkable(nx, nz)) continue;
                    anyPatch = true;
                    float faceX = wx + card[d].dx * (half - 0.015f);
                    float faceZ = wz + card[d].dz * (half - 0.015f);
                    float yawFace = Mathf.Atan2(card[d].dx, card[d].dz) * Mathf.Rad2Deg;
                    kit.Push(new Vector3(faceX, 0f, faceZ), yawFace);
                    for (int n = 0; n < 3; n++)
                    {
                        float lx = ((float)vr.NextDouble() - 0.5f) * 0.52f;
                        float ly = 0.70f + (float)vr.NextDouble() * 1.15f;
                        float bw = 0.18f + (float)vr.NextDouble() * 0.18f;
                        float bh = 0.14f + (float)vr.NextDouble() * 0.16f;
                        kit.Box(finish, new Vector3(lx, ly, 0.025f), new Vector3(bw, bh, 0.07f),
                            new Vector3((float)vr.NextDouble() * 25f - 12f, (float)vr.NextDouble() * 25f - 12f, (float)vr.NextDouble() * 40f - 20f));
                    }
                    kit.Pop();
                }
            }

            if (!anyPatch) continue;
            var go = kit.Build($"Veta_{i}_{v.Ore}");
            go.transform.SetParent(veinsRoot.transform, false);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    void BuildCaveSecretDoors(CaveMap map)
    {
        if (map.SecretDoors.Count == 0) return;
        var secretsRoot = new GameObject("Secretos");
        secretsRoot.transform.SetParent(caveRoot.transform, false);
        var stoneFinish = Furniture.Plain(CaveTuningGame.RockColor * 0.96f, 0f, 0.12f);
        float half = map.CellSize * 0.5f;
        (int dx, int dz)[] card = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        for (int i = 0; i < map.SecretDoors.Count; i++)
        {
            var door = map.SecretDoors[i];
            GameObject go = null;
            if (!door.IsOpen && door.Cells.Count > 0)
            {
                var (dxCell, dzCell) = door.Cells[0];
                var (wx, wz) = map.CellToWorld(dxCell, dzCell);
                int faceDx = 0, faceDz = 0;
                for (int d = 0; d < card.Length; d++)
                {
                    int nx = dxCell + card[d].dx;
                    int nz = dzCell + card[d].dz;
                    if (!map.Walkable(nx, nz)) continue;
                    if (map.ChamberAt(nx, nz) == door.HostChamberId || faceDx == 0 && faceDz == 0)
                    {
                        faceDx = card[d].dx;
                        faceDz = card[d].dz;
                        if (map.ChamberAt(nx, nz) == door.HostChamberId) break;
                    }
                }
                if (faceDx != 0 || faceDz != 0)
                {
                    var kit = new FurnitureKit(unchecked(map.Seed + i * 71), null);
                    float yawFace = Mathf.Atan2(faceDx, faceDz) * Mathf.Rad2Deg;
                    kit.Push(new Vector3(wx + faceDx * half, 0f, wz + faceDz * half), yawFace);
                    kit.Box(stoneFinish, new Vector3(0f, 1.15f, 0.06f), new Vector3(0.46f, 0.34f, 0.16f), new Vector3(4f, -3f, 2f));
                    kit.Pop();
                    go = kit.Build($"PiedraSecreta_{i}");
                    go.transform.SetParent(secretsRoot.transform, false);
                    foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                        r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            secretDoorVisuals.Add(go);
        }
    }

    // ---------- Cave bounds, water, flow fields, and chamber queries ----------

    static bool InsideCave(CaveMap cave, float wx, float wz, float margin)
    {
        var (cx, cz) = cave.WorldToCell(wx, wz);
        if (!cave.Walkable(cx, cz)) return false;
        if (margin <= 0f) return true;

        float cell = cave.CellSize;
        float half = cell * 0.5f;
        float marginSq = margin * margin;
        int reach = Mathf.CeilToInt(margin / cell) + 1;
        for (int dz = -reach; dz <= reach; dz++)
        {
            for (int dx = -reach; dx <= reach; dx++)
            {
                int nx = cx + dx, nz = cz + dz;
                if (cave.Walkable(nx, nz)) continue;
                var (rx, rz) = cave.CellToWorld(nx, nz);
                float distX = Mathf.Max(0f, Mathf.Abs(wx - rx) - half);
                float distZ = Mathf.Max(0f, Mathf.Abs(wz - rz) - half);
                if (distX * distX + distZ * distZ < marginSq) return false;
            }
        }
        return true;
    }

    Vector3 ClampCave(Vector3 p, float radius, bool hasPrevious, Vector3 previous)
    {
        // Cap wall clearance below half a cell so wider enemies can traverse 1-cell squeeze passages.
        float clearance = Mathf.Clamp(radius, 0f, Cave.CellSize * CaveTuningGame.MaxWallClearanceShare);
        if (InsideCave(Cave, p.x, p.z, clearance)) return p;

        if (hasPrevious)
        {
            var tryX = new Vector3(p.x, p.y, previous.z);
            var tryZ = new Vector3(previous.x, p.y, p.z);
            bool okX = InsideCave(Cave, tryX.x, tryX.z, clearance);
            bool okZ = InsideCave(Cave, tryZ.x, tryZ.z, clearance);
            if (okX && okZ)
                return (tryX - p).sqrMagnitude <= (tryZ - p).sqrMagnitude ? tryX : tryZ;
            if (okX) return tryX;
            if (okZ) return tryZ;
        }

        var (cx, cz) = Cave.WorldToCell(p.x, p.z);
        var nearest = Cave.NearestWalkable(cx, cz, Math.Max(Cave.Width, Cave.Height));
        if (nearest == null) return p;

        var (cellX, cellZ) = Cave.CellToWorld(nearest.Value.X, nearest.Value.Z);
        float half = Cave.CellSize * 0.5f;
        float pushClear = clearance + 1e-3f;
        float x = Mathf.Clamp(p.x, cellX - half, cellX + half);
        float z = Mathf.Clamp(p.z, cellZ - half, cellZ + half);

        if (!Cave.Walkable(nearest.Value.X - 1, nearest.Value.Z)) x = Mathf.Max(x, cellX - (half - pushClear));
        if (!Cave.Walkable(nearest.Value.X + 1, nearest.Value.Z)) x = Mathf.Min(x, cellX + (half - pushClear));
        if (!Cave.Walkable(nearest.Value.X, nearest.Value.Z - 1)) z = Mathf.Max(z, cellZ - (half - pushClear));
        if (!Cave.Walkable(nearest.Value.X, nearest.Value.Z + 1)) z = Mathf.Min(z, cellZ + (half - pushClear));

        for (int dz = -1; dz <= 1; dz += 2)
        {
            for (int dx = -1; dx <= 1; dx += 2)
            {
                if (Cave.Walkable(nearest.Value.X + dx, nearest.Value.Z + dz)) continue;
                float rx = cellX + dx * half;
                float rz = cellZ + dz * half;
                float ox = x - rx, oz = z - rz;
                float dSq = ox * ox + oz * oz;
                if (dSq < pushClear * pushClear)
                {
                    if (dSq > 1e-8f)
                    {
                        float d = Mathf.Sqrt(dSq);
                        x = rx + ox / d * pushClear;
                        z = rz + oz / d * pushClear;
                    }
                    else
                    {
                        x = cellX;
                        z = cellZ;
                    }
                }
            }
        }

        var candidate = new Vector3(x, p.y, z);
        return InsideCave(Cave, candidate.x, candidate.z, clearance) ? candidate : new Vector3(cellX, p.y, cellZ);
    }

    public bool HasClearLine(Vector3 from, Vector3 to) =>
        Cave == null || CaveNav.ClearLine(Cave, from.x, from.z, to.x, to.z);

    public float WaterFactorAt(Vector3 position)
    {
        if (Cave == null) return 1f;
        var (cx, cz) = Cave.WorldToCell(position.x, position.z);
        return Cave.Cell(cx, cz) == CaveCell.Water ? CaveTuningGame.WaterSpeedFactor : 1f;
    }

    public CaveFlow FlowToward(ArenaEnemy target)
    {
        if (Cave == null) return null;
        if (target == null)
        {
            if (!Player) return null;
            return GetOrBuildFlow(ref playerFlow, Player.transform.position);
        }
        if (!target.Alive) return null;

        if (!targetFlows.TryGetValue(target, out var entry))
            entry = null;
        var flow = GetOrBuildFlow(ref entry, target.transform.position);
        targetFlows[target] = entry;
        return flow;
    }

    CaveFlow GetOrBuildFlow(ref FlowEntry entry, Vector3 worldPos)
    {
        var cell = Cave.WorldToCell(worldPos.x, worldPos.z);
        if (!Cave.Walkable(cell.X, cell.Z))
        {
            var snapped = Cave.NearestWalkable(cell.X, cell.Z, 4);
            if (snapped == null) return entry?.Flow;
            cell = snapped.Value;
        }

        if (entry == null)
        {
            entry = new FlowEntry
            {
                Cell = cell,
                NextBuildAt = Time.time + CaveNavTuning.RebuildSeconds,
                Flow = CaveFlow.Build(Cave, cell),
            };
        }
        else if (cell != entry.Cell && Time.time >= entry.NextBuildAt)
        {
            entry.Cell = cell;
            entry.NextBuildAt = Time.time + CaveNavTuning.RebuildSeconds;
            entry.Flow = CaveFlow.Build(Cave, cell);
        }
        return entry.Flow;
    }

    public CaveFlow FlowTowardPoint(ArenaEnemy requester, Vector3 worldPos)
    {
        if (Cave == null || requester == null) return null;
        if (!investigateFlows.TryGetValue(requester, out var entry))
            entry = null;
        var flow = GetOrBuildFlow(ref entry, worldPos);
        investigateFlows[requester] = entry;
        return flow;
    }

    public void CallOthers(ArenaEnemy caller, Vector3 intruderPos)
    {
        if (caller == null || caller.Ally) return;
        var profile = SenseCatalog.Of(caller.Spec.Species);
        if (profile.CallsOthers == AlarmCall.None || profile.CallRange <= 0f) return;

        for (int i = 0; i < Enemies.Count; i++)
        {
            var other = Enemies[i];
            if (!other || other == caller || !other.Alive || other.Ally || !other.Dormant) continue;
            bool clearLine = HasClearLine(caller.transform.position, other.transform.position);
            float maxRange = profile.CallRange * (clearLine ? 1f : SenseTuning.RockDampening);
            float dist = FlatDistance(caller.transform.position, other.transform.position);
            if (dist > maxRange) continue;
            bool sameChamberSeen = caller.ChamberId >= 0 && other.ChamberId == caller.ChamberId && clearLine;
            other.ReceiveAlarm(intruderPos, sameChamberSeen, fromPlayer: caller.AlertedByPlayer);
        }
    }

    public void WakeChamber(int chamberId)
    {
        if (chamberId < 0) return;
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (e && e.Alive && !e.Ally && e.ChamberId == chamberId && e.Dormant)
                e.Wake(propagate: false);
        }
    }

    int CurrentCaveChamberId()
    {
        if (Cave == null || !Player) return -1;
        var (px, pz) = Cave.WorldToCell(Player.transform.position.x, Player.transform.position.z);
        return Cave.ChamberAt(px, pz);
    }

    CaveChamber CurrentCaveChamber()
    {
        int cid = CurrentCaveChamberId();
        return cid >= 0 && cid < Cave.Chambers.Count ? Cave.Chambers[cid] : null;
    }

    CavePropEntry NearestCaveProp(bool unusedOnly = true)
    {
        if (Cave == null || !Player) return null;
        CavePropEntry best = null;
        float bestDist = OutingTuning.InteractRange;
        var p = Player.transform.position;
        for (int i = 0; i < caveProps.Count; i++)
        {
            var entry = caveProps[i];
            if (unusedOnly && entry.Used) continue;
            float d = FlatDistance(p, entry.Position);
            if (d <= bestDist) { bestDist = d; best = entry; }
        }
        return best;
    }

    int NearestClosedSecretDoor()
    {
        if (Cave == null || !Player || Cave.SecretDoors.Count == 0) return -1;
        int bestIdx = -1;
        float bestDist = OutingTuning.InteractRange;
        var p = Player.transform.position;
        for (int i = 0; i < Cave.SecretDoors.Count; i++)
        {
            var door = Cave.SecretDoors[i];
            if (door.IsOpen || door.Cells.Count == 0) continue;
            for (int c = 0; c < door.Cells.Count; c++)
            {
                var (wx, wz) = Cave.CellToWorld(door.Cells[c].X, door.Cells[c].Z);
                float d = FlatDistance(p, new Vector3(wx, 0f, wz));
                if (d <= bestDist) { bestDist = d; bestIdx = i; }
            }
        }
        return bestIdx;
    }

    public bool OpenSecretForTest(int secretIndex) => OpenCaveSecret(secretIndex);

    bool OpenCaveSecret(int secretIndex)
    {
        if (Cave == null || secretIndex < 0 || secretIndex >= Cave.SecretDoors.Count) return false;
        var door = Cave.SecretDoors[secretIndex];
        if (!Cave.OpenSecret(secretIndex)) return false;

        if (secretIndex < secretDoorVisuals.Count && secretDoorVisuals[secretIndex])
        {
            Destroy(secretDoorVisuals[secretIndex]);
            secretDoorVisuals[secretIndex] = null;
        }
        RebuildCaveChunksForCells(door.Cells);
        playerFlow = null;
        targetFlows.Clear();
        investigateFlows.Clear();

        if (door.Cells.Count > 0)
        {
            var (wx, wz) = Cave.CellToWorld(door.Cells[0].X, door.Cells[0].Z);
            Floating(new Vector3(wx, 1.4f, wz), "Pasaje secreto", new Color(1f, 0.9f, 0.45f));
        }
        Note("Pasaje secreto");
        return true;
    }

    static float TorchFlicker(float phase) =>
        1f + CaveTuningGame.TorchFlickerAmplitude * (
            0.6f * Mathf.Sin(Time.time * CaveTuningGame.TorchFlickerSpeed + phase) +
            0.4f * Mathf.Sin(Time.time * (CaveTuningGame.TorchFlickerSpeed * 2.31f) + phase * 1.7f));

    void UpdateCaveOuting()
    {
        ApplyCaveLighting();

        if (playerTorchLight)
        {
            playerTorchLight.enabled = PlayerTorchLit;
            if (PlayerTorchLit)
                playerTorchLight.intensity = CaveTuningGame.TorchIntensity * TorchFlicker(playerTorchPhase);
        }
        for (int i = 0; i < companionTorches.Count; i++)
        {
            var (ally, light, phase) = companionTorches[i];
            if (!light) continue;
            bool on = ally && ally.Alive && ally.gameObject.activeSelf;
            light.enabled = on;
            if (on) light.intensity = CaveTuningGame.CompanionTorchIntensity * TorchFlicker(phase);
        }

        for (int i = 0; i < dripEmitters.Count; i++)
        {
            var emitter = dripEmitters[i];
            if (!emitter.Source || Time.time < emitter.NextDripAt) continue;
            emitter.Source.pitch = 0.85f + (float)emitter.Rng.NextDouble() * 0.35f;
            emitter.Source.Play();
            float span = CaveTuningGame.DripMaxInterval - CaveTuningGame.DripMinInterval;
            emitter.NextDripAt = Time.time + CaveTuningGame.DripMinInterval + (float)emitter.Rng.NextDouble() * span;
        }

        for (int i = 0; i < caveProps.Count; i++)
        {
            var p = caveProps[i];
            if (p.Room.Kind == DungeonRoomKind.Core && p.CoreOrb && p.CoreOrb.gameObject.activeSelf)
            {
                float pulse = 0.38f * (1f + 0.15f * Mathf.Sin(Time.time * 4f));
                p.CoreOrb.localScale = Vector3.one * pulse;
                p.CoreOrb.localPosition = new Vector3(0, 1.58f + 0.06f * Mathf.Sin(Time.time * 2.5f), 0);
            }
        }

        var k = UnityEngine.InputSystem.Keyboard.current;
        if (k != null && Player.Alive && Player.InputEnabled)
        {
            var near = NearestCaveProp();
            if (near != null)
            {
                secretHoldTime = 0f;
                if (near.Room.Kind == DungeonRoomKind.Safe && k.eKey.wasPressedThisFrame)
                    RestAtCaveCampfire(near);
                else if (near.Room.Kind == DungeonRoomKind.Chest && k.eKey.wasPressedThisFrame)
                    OpenCaveChest(near);
                else if (near.Room.Kind == DungeonRoomKind.Core)
                {
                    if (k.eKey.isPressed)
                    {
                        coreHoldTime += Time.deltaTime;
                        if (coreHoldTime >= OutingTuning.CoreTakeSeconds) TakeCaveCore(near);
                    }
                    else coreHoldTime = 0f;
                }
            }
            else
            {
                coreHoldTime = 0f;
                int doorIdx = NearestClosedSecretDoor();
                if (doorIdx >= 0 && k.eKey.isPressed)
                {
                    secretHoldTime += Time.deltaTime;
                    if (secretHoldTime >= CaveTuningGame.SecretOpenSeconds)
                    {
                        secretHoldTime = 0f;
                        OpenCaveSecret(doorIdx);
                    }
                }
                else
                {
                    secretHoldTime = 0f;
                }
            }
        }
        else
        {
            secretHoldTime = 0f;
        }
    }

    void RestAtCaveCampfire(CavePropEntry prop)
    {
        if (prop == null || prop.Used || prop.Room.Kind != DungeonRoomKind.Safe) return;
        prop.Used = true;
        ApplyCampfireRest();
        if (prop.CampfireLight) prop.CampfireLight.intensity = 0.8f;
    }

    void OpenCaveChest(CavePropEntry prop)
    {
        if (prop == null || prop.Used || prop.Room.Kind != DungeonRoomKind.Chest) return;
        prop.Used = true;
        if (prop.ChestLid) prop.ChestLid.localRotation = Quaternion.Euler(-75f, 0, 0);
        ApplyOpenChest(prop.Room);
    }

    void TakeCaveCore(CavePropEntry prop)
    {
        if (prop == null || prop.Used || OutingEnded || prop.Room.Kind != DungeonRoomKind.Core) return;
        prop.Used = true;
        if (prop.CoreOrb) prop.CoreOrb.gameObject.SetActive(false);
        ApplyTakeCore();
    }

    Vector3 FindCaveReinforceSpot(ArenaEnemy caller)
    {
        Vector3 best = caller.transform.position;
        float bestDistSq = -1f;
        var playerPos = Player.transform.position;
        int cid = caller.ChamberId;

        for (int z = 0; z < Cave.Height; z++)
        {
            for (int x = 0; x < Cave.Width; x++)
            {
                if (!Cave.Walkable(x, z)) continue;
                if (cid >= 0 && Cave.ChamberAt(x, z) != cid) continue;
                var (wx, wz) = Cave.CellToWorld(x, z);
                var cand = new Vector3(wx, 0, wz);
                float dSq = (cand - playerPos).sqrMagnitude;
                if (dSq > bestDistSq) { bestDistSq = dSq; best = cand; }
            }
        }
        return Clamp(best, 0.6f);
    }
}
