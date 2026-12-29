using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static ProceduralMesh;
using Object = UnityEngine.Object;

/// <summary>
/// Named gameplay, lighting, fade, and architectural visual constants for playable crypts.
/// </summary>
public static class CryptGameTuning
{
    // Entry, transitions, and gameplay ranges
    public const int TestCompanionLevel = 1;
    public const int TestCryptSeedStep = 7919;
    public const float StartBannerSeconds = 4f;
    public const float MausoleumInteractRange = 2.6f;
    public const float MausoleumWalkInRange = 0.75f; // standing on the door cell, pressed against the doorway
    public const float MausoleumWalkInAngle = 50f;   // degrees off facing straight in
    public const float StairsInteractRange = 2.6f;
    public const float CryptFadeOutSeconds = 0.25f;
    public const float CryptFadeInSeconds = 0.25f;
    public const float CompanionSpawnRadius = 0.6f;
    public const float FallenBehind = 1.2f; // metres behind the group, where it sets down whoever it carries

    // Dark ambient, fog, stair daylight, and capped wall brazier lights
    public static readonly Color CryptDarkAmbient = new Color(0.025f, 0.028f, 0.038f);
    public static readonly Color CryptTorchOffAmbient = new Color(0.085f, 0.09f, 0.12f); // torch out: faint enough to stay dark, enough to read walls and bodies
    public static readonly Color CryptFogColor = new Color(0.010f, 0.012f, 0.018f);
    public const float CryptFogDensity = 0.055f;

    public const int MaxBrazierLights = 10;
    public const float BrazierHeight = 1.78f;
    public const float BrazierWallOffset = 0.28f;
    public const float BrazierBowlRadius = 0.20f;
    public const float BrazierBowlHeight = 0.16f;
    public const float BrazierLightOffsetY = 0.30f;
    public const float BrazierLightRange = 9.5f;
    public const float BrazierLightIntensity = 2.35f;
    public const float BrazierFlameRadius = 0.10f;
    public const float BrazierFlameHeight = 0.26f;
    public const float BrazierFlickerAmplitude = 0.12f;
    public const float BrazierFlickerSpeed = 6.2f;
    public static readonly Color BrazierLightColor = new Color(1.00f, 0.62f, 0.24f);
    public static readonly Color SealedBrazierLightColor = new Color(0.56f, 0.78f, 1.00f);

    public const float StairLightHeight = 3.55f;
    public const float StairLightBackOffset = 0.65f;
    public const float StairLightRange = 13.5f;
    public const float StairLightIntensity = 3.6f;
    public static readonly Color StairDaylightColor = new Color(0.84f, 0.91f, 1.00f);
    public static readonly Color StairSkyGlowColor = new Color(0.88f, 0.95f, 1.00f);
    public static readonly Color StairBeamColor = new Color(0.76f, 0.86f, 0.98f, 0.13f);

    // Chunking and shell geometry (walls >= 3.2m with full ceiling so first-person camera never sees over)
    public const int ChunkSize = 16;
    public const float WallHeight = 3.20f;
    public const float CeilingHeight = 3.20f;
    public const float CeilingOverlap = 0.08f;
    public const float FloorSink = 0.06f;
    public const float WallFaceInset = 0.005f;
    public const float WallPlinthHeight = 0.26f;
    public const float WallPlinthDepth = 0.07f;
    public const float WallCorniceHeight = 0.20f;
    public const float WallCorniceDepth = 0.09f;
    public const float WallDadoY = 1.22f;
    public const float WallDadoHeight = 0.10f;
    public const float WallDadoDepth = 0.05f;
    public const float WallFriezeY = 2.52f;
    public const float WallFriezeHeight = 0.12f;
    public const float WallFriezeDepth = 0.06f;
    public const float CeilRibHeight = 0.20f;
    public const float CeilRibWidth = 0.24f;
    public const int CorridorRibStep = 3;

    // Texture tiling and procedural flagstone texture
    public const int FlagstoneTexSize = 256;
    public const float WallUvTile = 0.55f;
    public const float FloorUvTile = 0.50f;
    public const float CeilUvTile = 0.45f;
    public const float StoneSmoothness = 0.12f;
    public const float WetStoneSmoothness = 0.34f;
    public const float DrainWaterSmoothness = 0.92f;
    public const float MetalSmoothness = 0.48f;
    public const float GoldSmoothness = 0.72f;

    // Doorway arches
    public const float DoorJambWidth = 0.16f;
    public const float DoorJambDepth = 0.24f;
    public const float DoorArchSpringY = 2.15f;
    public const float DoorArchCrownY = 2.94f;
    public const float DoorArchThick = 0.24f;
    public const float DoorArchDepth = 0.28f;
    public const int DoorArchSegments = 5;
    public const float SealedToothHeight = 0.42f;
    public const float SealedToothSpacing = 0.34f;
    public const float SealedToothY = 2.58f;

    // Burial niches
    public const float NicheLowerShelfY = 0.58f;
    public const float NicheUpperShelfY = 1.38f;
    public const float NicheShelfThick = 0.09f;
    public const float NicheShelfDepth = 0.38f;
    public const float NicheLintelBottomY = 2.34f;
    public const float NicheFrameWidth = 0.12f;

    // Water drains
    public const float DrainBedDepth = 0.16f;
    public const float DrainWaterY = -0.05f;
    public const float DrainCurbWidth = 0.09f;
    public const float DrainCurbHeight = 0.05f;
    public const float DrainGrateBarThick = 0.035f;
    public const int DrainGrateBars = 4;

    // Entrance ascending stairs and daylight shaft
    public const int StairStepCount = 9;
    public const float StairRunTotal = 2.15f;
    public const float StairRiseTotal = 3.15f;
    public const float StairShaftHeight = 5.10f;
    public const float StairCheekWidth = 0.16f;
    public const float StairCheekHeight = 0.65f;

    // Blocking architectural props (columns and sarcophagi)
    public const float ColumnPlinthHeight = 0.28f;
    public const float ColumnPlinthWidth = 0.84f;
    public const float ColumnShaftRadius = 0.30f;
    public const int ColumnShaftSides = 8;
    public const float ColumnCapitalHeight = 0.24f;
    public const float ColumnCapitalWidth = 0.86f;
    public const float ColumnCollarHeight = 0.09f;

    public const float SarcophagusDaisHeight = 0.16f;
    public const float SarcophagusDaisPad = 0.22f;
    public const float SarcophagusBodyHeight = 0.72f;
    public const float SarcophagusLidHeight = 0.22f;
    public const float SarcophagusInset = 0.14f;
    public const float SarcophagusTrimThick = 0.06f;

    // Closed chests (static props in Task 105)
    public const float ChestBaseHeight = 0.08f;
    public const float ChestWidth = 0.78f;
    public const float ChestHeight = 0.42f;
    public const float ChestDepth = 0.52f;
    public const float ChestLidHeight = 0.14f;
    public const float ChestBandWidth = 0.06f;
    public const float ChestClaspSize = 0.11f;

    // Note scrolls on small stone tables (static props in Task 105)
    public const float NoteTableWidth = 0.74f;
    public const float NoteTableDepth = 0.48f;
    public const float NoteTableHeight = 0.74f;
    public const float NoteTableTopThick = 0.09f;
    public const float NoteTableLegSize = 0.11f;
    public const float ScrollLength = 0.26f;
    public const float ScrollRadius = 0.028f;
    public const float ScrollSheetW = 0.24f;
    public const float ScrollSheetD = 0.28f;
    public const float ScrollSealRadius = 0.024f;

    // Traps (subtle but readable static props in Task 105)
    public const float DartPlateSize = 0.68f;
    public const float DartPlateHeight = 0.030f;
    public const float DartPlateInnerSize = 0.52f;
    public const float DartPortHeight = 1.25f;
    public const float DartPortRadius = 0.042f;
    public const int DartWallSearchCells = 3;

    public const float SpikeGrateSize = 0.72f;
    public const float SpikeGrateHeight = 0.022f;
    public const float SpikeTipRadius = 0.026f;
    public const float SpikeTipHeight = 0.105f;
    public const int SpikeGridCount = 3;

    public const float CollapsePlateSize = 0.84f;
    public const float CollapseSlabHeight = 0.022f;
    public const float CollapseCrackWidth = 0.045f;

    public const float BladeSlotLength = 0.88f;
    public const float BladeSlotWidth = 0.070f;
    public const float BladeSlotRimWidth = 0.15f;
    public const float BladeSlotHeight = 0.020f;
    public const float BladeEdgeHeight = 0.055f;

    // Bones, rubble, and secret door hint visuals
    public const int BonePilePieces = 5;
    public const float BoneMinLen = 0.22f;
    public const float BoneMaxLen = 0.40f;
    public const float BoneThick = 0.034f;
    public const float SkullRadius = 0.105f;
    public const int RubblePieceCount = 6;
    public const float RubbleMinSize = 0.16f;
    public const float RubbleMaxSize = 0.34f;
    public const float RubbleMinHeight = 0.06f;
    public const float RubbleMaxHeight = 0.19f;
    public const float SecretHintProtrusion = 0.075f;
    public const float SecretHintWidth = 0.46f;
    public const float SecretHintHeight = 0.32f;
    public const float SecretHintY = 1.15f;
    public const float SecretSeamInset = 0.015f;
    public const float AntechamberBenchHeight = 0.48f;
    public const float AntechamberBenchLength = 1.55f;
    public const float AntechamberBenchDepth = 0.44f;

    // Palette
    public static readonly Color WallBaseColor = new Color(0.37f, 0.36f, 0.35f);
    public static readonly Color WallDarkColor = new Color(0.25f, 0.25f, 0.26f);
    public static readonly Color WallTrimColor = new Color(0.46f, 0.44f, 0.41f);
    public static readonly Color CeilingColor = new Color(0.22f, 0.21f, 0.21f);
    public static readonly Color CorridorFloorColor = new Color(0.36f, 0.35f, 0.33f);
    public static readonly Color EntranceFloorColor = new Color(0.44f, 0.44f, 0.42f);
    public static readonly Color NichesFloorColor = new Color(0.32f, 0.33f, 0.36f);
    public static readonly Color OssuaryFloorColor = new Color(0.29f, 0.27f, 0.25f);
    public static readonly Color TrapFloorAColor = new Color(0.41f, 0.40f, 0.39f);
    public static readonly Color TrapFloorBColor = new Color(0.26f, 0.26f, 0.28f);
    public static readonly Color TreasureFloorColor = new Color(0.46f, 0.41f, 0.32f);
    public static readonly Color AntechamberFloorColor = new Color(0.48f, 0.46f, 0.41f);
    public static readonly Color SealedFloorColor = new Color(0.24f, 0.27f, 0.34f);
    public static readonly Color SealedWallColor = new Color(0.24f, 0.26f, 0.33f);
    public static readonly Color SecretFloorColor = new Color(0.43f, 0.37f, 0.26f);
    public static readonly Color SecretWallColor = new Color(0.40f, 0.35f, 0.27f);
    public static readonly Color TombFloorColor = new Color(0.34f, 0.31f, 0.35f);
    public static readonly Color TombWallColor = new Color(0.36f, 0.33f, 0.37f);
    public static readonly Color TombCarpetColor = new Color(0.44f, 0.11f, 0.15f);
    public static readonly Color DrainBedColor = new Color(0.16f, 0.18f, 0.20f);
    public static readonly Color DrainWaterColor = new Color(0.08f, 0.19f, 0.25f, 0.78f);
    public static readonly Color IronColor = new Color(0.22f, 0.23f, 0.25f);
    public static readonly Color SteelSpikeColor = new Color(0.56f, 0.59f, 0.64f);
    public static readonly Color GoldTrimColor = new Color(0.76f, 0.60f, 0.22f);
    public static readonly Color BrassTrimColor = new Color(0.62f, 0.49f, 0.24f);
    public static readonly Color ChestWoodColor = new Color(0.30f, 0.20f, 0.12f);
    public static readonly Color BoneColor = new Color(0.82f, 0.78f, 0.68f);
    public const float ScannedBoneBoost = 1.2f; // the scanned surface under the bone averages darker than the flat colour it had
    public static readonly Color ParchmentColor = new Color(0.90f, 0.84f, 0.68f);
    public static readonly Color WaxSealColor = new Color(0.66f, 0.12f, 0.11f);
    public static readonly Color CandleWaxColor = new Color(0.88f, 0.83f, 0.70f);
    public static readonly Color CrackDarkColor = new Color(0.04f, 0.04f, 0.05f);
    public static readonly Color EmberColor = new Color(0.90f, 0.30f, 0.06f);
    public static readonly Color EmberEmission = new Color(1.10f, 0.36f, 0.06f);
    public static readonly Color FlameColor = new Color(1.00f, 0.68f, 0.18f);
    public static readonly Color FlameEmission = new Color(1.40f, 0.76f, 0.16f);
    public static readonly Color SealedFlameColor = new Color(0.45f, 0.78f, 1.00f);
    public static readonly Color SealedFlameEmission = new Color(0.55f, 0.95f, 1.35f);

    public static Color ChestAccentFor(Rarity rarity) => rarity switch
    {
        Rarity.Uncommon => new Color(0.28f, 0.78f, 0.36f),
        Rarity.Rare => new Color(0.26f, 0.56f, 0.96f),
        Rarity.Epic => new Color(0.68f, 0.32f, 0.92f),
        Rarity.Legendary => new Color(0.98f, 0.68f, 0.16f),
        Rarity.Mythic => new Color(0.96f, 0.28f, 0.36f),
        _ => new Color(0.76f, 0.74f, 0.70f),
    };
}

/// <summary>
/// Frees per-crypt dynamically allocated meshes, textures, and materials when the crypt root is destroyed.
/// </summary>
sealed class OwnedCryptResources : MonoBehaviour
{
    public readonly List<Object> Assets = new List<Object>();

    void OnDestroy()
    {
        for (int i = 0; i < Assets.Count; i++)
            if (Assets[i]) Destroy(Assets[i]);
        Assets.Clear();
    }
}

/// <summary>
/// Result of building a crypt scene in Unity: root object, removable secret door walls, capped lights, and stair anchor.
/// </summary>
public sealed class CryptVisualBuild
{
    public GameObject Root;
    public GameObject[] SecretDoorVisuals = Array.Empty<GameObject>();
    public readonly List<(Light Light, float Phase)> BrazierLights = new List<(Light, float)>();
    public Light StairLight;
    public Vector3 StairsWorld;
    public Vector3 StairsForward;
}

/// <summary>
/// Procedural builder for a Skyrim-style dressed-stone underground crypt from a CryptMap.
/// Combines static meshes per chunk and material for smooth performance even on Legendary crypts.
/// </summary>
public static class CryptVisuals
{
    static readonly (int dx, int dz)[] Dir4 = { (0, 1), (1, 0), (0, -1), (-1, 0) };

    struct Palette
    {
        public Material WallBase, WallDark, WallTrim, Ceiling;
        public Material SealedWall, SecretWall, TombWall;
        public Material FloorCorridor, FloorEntrance, FloorNiches, FloorOssuary;
        public Material FloorTrapA, FloorTrapB, FloorTreasure, FloorAntechamber;
        public Material FloorSealed, FloorSecret, FloorTomb, TombCarpet;
        public Material DrainBed, DrainWater;
        public Material Iron, SteelSpike, Gold, Brass, ChestWood;
        public Material Bone, Parchment, WaxSeal, CandleWax, CrackDark;
        public Material Ember, Flame, SealedFlame, StairSky, StairBeam;
    }

    struct BrazierCandidate
    {
        public Vector3 Pos;
        public Vector3 Normal;
        public int Priority;
        public bool CoolFlame;
        public int CellX, CellZ;
        public float Phase;
    }

    public static CryptVisualBuild Build(CryptMap map)
    {
        if (map == null || map.Nav == null)
            throw new ArgumentNullException(nameof(map));

        Init();
        var root = new GameObject("Cripta");
        var owned = root.AddComponent<OwnedCryptResources>();
        var pal = CreatePalette(owned);

        var nav = map.Nav;
        int w = nav.Width, h = nav.Height;
        int cs = CryptGameTuning.ChunkSize;
        int chunksX = (w + cs - 1) / cs;
        int chunksZ = (h + cs - 1) / cs;

        var chunkBuckets = new Dictionary<Material, MeshBuilder>[chunksX * chunksZ];
        MeshBuilder Bucket(int gx, int gz, Material mat)
        {
            int cx = Mathf.Clamp(gx / cs, 0, chunksX - 1);
            int cz = Mathf.Clamp(gz / cs, 0, chunksZ - 1);
            int idx = cz * chunksX + cx;
            var dict = chunkBuckets[idx] ?? (chunkBuckets[idx] = new Dictionary<Material, MeshBuilder>());
            if (!dict.TryGetValue(mat, out var mb)) dict[mat] = mb = new MeshBuilder();
            return mb;
        }

        // Index closed secret door cells so the static shell leaves their passage floor/ceiling/side walls ready.
        var secretDoorCells = new HashSet<(int X, int Z)>();
        for (int i = 0; i < nav.SecretDoors.Count; i++)
        {
            var door = nav.SecretDoors[i];
            if (door.IsOpen) continue;
            for (int c = 0; c < door.Cells.Count; c++)
                secretDoorCells.Add(door.Cells[c]);
        }

        bool IsOpenOrSecret(int gx, int gz) =>
            nav.InBounds(gx, gz) && (map.At(gx, gz) != CryptGround.Wall || secretDoorCells.Contains((gx, gz)));

        var (exitDx, exitDz) = nav.EntranceFacing;
        if (exitDx == 0 && exitDz == 0) { exitDx = 0; exitDz = 1; }

        // 1. Stone slab floors, ceilings, 3.2m walls with plinth/cornice/room trim, niches, and water drains.
        for (int z = 0; z < h; z++)
        {
            for (int x = 0; x < w; x++)
            {
                if (!IsOpenOrSecret(x, z)) continue;

                var ground = map.At(x, z);
                var room = map.RoomById(map.RoomAt(x, z));
                var (wx, wz) = nav.CellToWorld(x, z);
                Func<Material, MeshBuilder> get = m => Bucket(x, z, m);

                // Floor (or recessed water drain channel).
                if (ground == CryptGround.WaterDrain)
                {
                    AddWaterDrainCell(map, x, z, wx, wz, pal, get);
                }
                else
                {
                    var floorMat = FloorMaterialFor(room, x, z, pal);
                    AddFloorSlab(get(floorMat), wx, wz, nav.CellSize);
                }

                // Solid ceiling covering every carved cell (stairs cells still open into their enclosed shaft).
                if (ground != CryptGround.Stairs)
                {
                    AddCeilingSlab(get(pal.Ceiling), wx, wz, nav.CellSize);
                }

                // Thick 3.2m stone walls on every boundary against permanent solid Wall.
                for (int d = 0; d < Dir4.Length; d++)
                {
                    int dx = Dir4[d].dx, dz = Dir4[d].dz;
                    int nx = x + dx, nz = z + dz;
                    if (IsOpenOrSecret(nx, nz)) continue;

                    // Leave the back wall behind Entrance stairs open into the enclosed ascending stairwell shaft.
                    if (ground == CryptGround.Stairs && dx == -exitDx && dz == -exitDz)
                        continue;

                    AddWallSegment(map, room, x, z, dx, dz, wx, wz, pal, get);
                }

                // Recessed burial niche shelves, frame, and bones.
                if (ground == CryptGround.Niche)
                {
                    AddBurialNicheDetail(map, x, z, wx, wz, pal, get);
                }
            }
        }

        // 2. Room architectural accents (Tomb carpet & ceiling ribs, corridor ribs, Antechamber bench, Ossuary bone ledges).
        BuildRoomAccents(map, pal, Bucket);

        // 3. Doorway arches framing every CryptGround.Door run.
        BuildDoorwayArches(map, pal, Bucket);

        // 4. Entrance stairs going up into a walled daylight shaft.
        var build = new CryptVisualBuild
        {
            Root = root,
            SecretDoorVisuals = new GameObject[nav.SecretDoors.Count],
        };
        BuildEntranceStairs(map, exitDx, exitDz, pal, Bucket, root.transform, build);

        // 5. Blocking and walkable props (columns, sarcophagi, bones, rubble).
        BuildProps(map, pal, Bucket);

        // 6. Static spot props (closed chests, note scrolls on small stone tables, traps).
        BuildStaticSpots(map, pal, Bucket);

        // 7. Wall braziers with a strict named cap on Point lights (CryptGameTuning.MaxBrazierLights).
        BuildWallBraziers(map, secretDoorCells, pal, Bucket, root.transform, build);

        // 8. Emit combined chunk meshes (one mesh per chunk and material, shadows off for crisp dark performance).
        var chunksRoot = new GameObject("Bloques");
        chunksRoot.transform.SetParent(root.transform, false);
        for (int cz = 0; cz < chunksZ; cz++)
        {
            for (int cx = 0; cx < chunksX; cx++)
            {
                var dict = chunkBuckets[cz * chunksX + cx];
                if (dict == null) continue;
                var chunkGo = new GameObject($"Bloque_{cx}_{cz}");
                chunkGo.transform.SetParent(chunksRoot.transform, false);
                int partIdx = 0;
                foreach (var pair in dict)
                {
                    if (pair.Value.VertexCount == 0) continue;
                    var mesh = pair.Value.Build($"Cripta_{cx}_{cz}_{partIdx}", flat: false);
                    owned.Assets.Add(mesh);
                    ForestVisuals.AttachMesh($"Malla_{cx}_{cz}_{partIdx++}", mesh, pair.Key, ShadowCastingMode.Off, chunkGo.transform);
                }
            }
        }

        // 9. Build individual removable wall plugs for closed secret doors so opening them is instant and seamless.
        BuildSecretDoorWalls(map, pal, root.transform, owned, build);

        return build;
    }

    // ---------- Palette & procedural flagstone texture ----------

    static Palette CreatePalette(OwnedCryptResources owned)
    {
        var flagTex = BuildFlagstoneTexture();
        owned.Assets.Add(flagTex);

        Material StoneMat(Color c, Texture tex, float smooth = CryptGameTuning.StoneSmoothness) =>
            MaterialFor(c, 0f, Color.black, false, tex, smooth);

        var water = new Material(CombatFx.Transparent(CryptGameTuning.DrainWaterColor, Color.black))
        {
            name = "AguaDesagueCripta",
        };
        water.SetFloat("_Smoothness", CryptGameTuning.DrainWaterSmoothness);
        owned.Assets.Add(water);

        var beam = new Material(CombatFx.Transparent(CryptGameTuning.StairBeamColor, CryptGameTuning.StairDaylightColor * 0.25f))
        {
            name = "HazLuzEscalera",
        };
        beam.SetFloat("_Cull", 0f);
        owned.Assets.Add(beam);

        return new Palette
        {
            WallBase = StoneMat(CryptGameTuning.WallBaseColor, Furniture.Masonry),
            WallDark = StoneMat(CryptGameTuning.WallDarkColor, Furniture.Masonry),
            WallTrim = StoneMat(CryptGameTuning.WallTrimColor, Furniture.Rock),
            Ceiling = StoneMat(CryptGameTuning.CeilingColor, Furniture.Rock, 0.08f),
            SealedWall = StoneMat(CryptGameTuning.SealedWallColor, Furniture.Masonry, 0.16f),
            SecretWall = StoneMat(CryptGameTuning.SecretWallColor, Furniture.Masonry),
            TombWall = StoneMat(CryptGameTuning.TombWallColor, Furniture.Masonry, 0.18f),
            FloorCorridor = StoneMat(CryptGameTuning.CorridorFloorColor, flagTex),
            FloorEntrance = StoneMat(CryptGameTuning.EntranceFloorColor, flagTex),
            FloorNiches = StoneMat(CryptGameTuning.NichesFloorColor, flagTex),
            FloorOssuary = StoneMat(CryptGameTuning.OssuaryFloorColor, flagTex),
            FloorTrapA = StoneMat(CryptGameTuning.TrapFloorAColor, flagTex),
            FloorTrapB = StoneMat(CryptGameTuning.TrapFloorBColor, flagTex),
            FloorTreasure = StoneMat(CryptGameTuning.TreasureFloorColor, flagTex, 0.16f),
            FloorAntechamber = StoneMat(CryptGameTuning.AntechamberFloorColor, flagTex, 0.14f),
            FloorSealed = StoneMat(CryptGameTuning.SealedFloorColor, flagTex, 0.18f),
            FloorSecret = StoneMat(CryptGameTuning.SecretFloorColor, flagTex, 0.14f),
            FloorTomb = StoneMat(CryptGameTuning.TombFloorColor, flagTex, 0.22f),
            TombCarpet = StoneMat(CryptGameTuning.TombCarpetColor, Furniture.Weave, 0.06f),
            DrainBed = StoneMat(CryptGameTuning.DrainBedColor, Furniture.Rock, CryptGameTuning.WetStoneSmoothness),
            DrainWater = water,
            Iron = ScannedProps.Metal(CryptGameTuning.IronColor, 0.65f, CryptGameTuning.MetalSmoothness),
            SteelSpike = MaterialFor(CryptGameTuning.SteelSpikeColor, 0.82f, Color.black, false, null, 0.68f),
            Gold = MaterialFor(CryptGameTuning.GoldTrimColor, 0.85f, Color.black, false, null, CryptGameTuning.GoldSmoothness),
            Brass = ScannedProps.Metal(CryptGameTuning.BrassTrimColor, 0.72f, 0.56f),
            ChestWood = MaterialFor(CryptGameTuning.ChestWoodColor, 0f, Color.black, false, Furniture.Grain, 0.18f),
            Bone = MaterialFor(CryptGameTuning.BoneColor * CryptGameTuning.ScannedBoneBoost, 0f, Color.black, false, Furniture.Plaster, 0.28f),
            Parchment = MaterialFor(CryptGameTuning.ParchmentColor, 0f, Color.black, false, Furniture.Plaster, 0.10f),
            WaxSeal = MaterialFor(CryptGameTuning.WaxSealColor, 0f, Color.black, false, null, 0.35f),
            CandleWax = MaterialFor(CryptGameTuning.CandleWaxColor, 0f, Color.black, false, null, 0.35f),
            CrackDark = MaterialFor(CryptGameTuning.CrackDarkColor, 0f, Color.black, false, null, 0.02f),
            Ember = MaterialFor(CryptGameTuning.EmberColor, 0f, CryptGameTuning.EmberEmission, false, null, 0.10f),
            Flame = MaterialFor(CryptGameTuning.FlameColor, 0f, CryptGameTuning.FlameEmission, false, null, 0.10f),
            SealedFlame = MaterialFor(CryptGameTuning.SealedFlameColor, 0f, CryptGameTuning.SealedFlameEmission, false, null, 0.10f),
            StairSky = MaterialFor(CryptGameTuning.StairSkyGlowColor, 0f, CryptGameTuning.StairSkyGlowColor * 1.4f, false, null, 0.05f),
            StairBeam = beam,
        };
    }

    static Texture2D BuildFlagstoneTexture()
    {
        int size = CryptGameTuning.FlagstoneTexSize;
        var pixels = new Color32[size * size];
        int rows = 4;
        int rowH = size / rows;

        for (int y = 0; y < size; y++)
        {
            int row = y / rowH;
            int localY = y % rowH;
            int offset = (row & 1) == 0 ? 0 : size / 4;
            int cols = (row & 1) == 0 ? 2 : 3;
            int colW = size / cols;

            for (int x = 0; x < size; x++)
            {
                int ux = (x + offset) % size;
                int col = ux / colW;
                int localX = ux % colW;

                bool mortar = localY < 3 || localY >= rowH - 2 || localX < 3 || localX >= colW - 2;
                float shade;
                if (mortar)
                {
                    shade = 0.44f;
                }
                else
                {
                    float slab = 0.74f + 0.18f * ForestVisuals.Hash01(row * 17 + col * 31, 97);
                    float grain = (ForestVisuals.Hash01((x / 3) * 19 + (y / 3) * 43, 53) - 0.5f) * 0.09f;
                    bool bevel = localY < 6 || localX < 6;
                    shade = Mathf.Clamp01(slab + grain + (bevel ? 0.04f : 0f));
                }
                byte g = (byte)(shade * 255f);
                pixels[y * size + x] = new Color32(g, g, g, 255);
            }
        }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = "LosasCripta",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear,
            anisoLevel = 4,
        };
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    static Material FloorMaterialFor(CryptRoom room, int x, int z, Palette pal)
    {
        if (room == null) return pal.FloorCorridor;
        switch (room.Kind)
        {
            case CryptRoomKind.Entrance: return pal.FloorEntrance;
            case CryptRoomKind.Niches: return pal.FloorNiches;
            case CryptRoomKind.Ossuary: return pal.FloorOssuary;
            case CryptRoomKind.TrapHall: return ((x + z) & 1) == 0 ? pal.FloorTrapA : pal.FloorTrapB;
            case CryptRoomKind.Treasure: return pal.FloorTreasure;
            case CryptRoomKind.Antechamber: return pal.FloorAntechamber;
            case CryptRoomKind.SealedChamber: return pal.FloorSealed;
            case CryptRoomKind.Secret: return pal.FloorSecret;
            case CryptRoomKind.Tomb: return pal.FloorTomb;
            default: return pal.FloorCorridor;
        }
    }

    static Material WallMaterialFor(CryptRoom room, Palette pal)
    {
        if (room == null) return pal.WallBase;
        switch (room.Kind)
        {
            case CryptRoomKind.SealedChamber: return pal.SealedWall;
            case CryptRoomKind.Secret: return pal.SecretWall;
            case CryptRoomKind.Tomb: return pal.TombWall;
            case CryptRoomKind.Ossuary: return pal.WallDark;
            default: return pal.WallBase;
        }
    }

    // ---------- Shell: floors, ceilings, thick 3.2m walls, niches, drains ----------

    static void AddFloorSlab(MeshBuilder mb, float wx, float wz, float cell)
    {
        float half = cell * 0.5f;
        float uv = CryptGameTuning.FloorUvTile;
        int i0 = mb.Add(new Vector3(wx - half, 0f, wz - half), new Vector2((wx - half) * uv, (wz - half) * uv), Vector3.up);
        int i1 = mb.Add(new Vector3(wx - half, 0f, wz + half), new Vector2((wx - half) * uv, (wz + half) * uv), Vector3.up);
        int i2 = mb.Add(new Vector3(wx + half, 0f, wz + half), new Vector2((wx + half) * uv, (wz + half) * uv), Vector3.up);
        int i3 = mb.Add(new Vector3(wx + half, 0f, wz - half), new Vector2((wx + half) * uv, (wz - half) * uv), Vector3.up);
        mb.Quad(i0, i1, i2, i3);
    }

    static void AddCeilingSlab(MeshBuilder mb, float wx, float wz, float cell)
    {
        float half = cell * 0.5f + CryptGameTuning.CeilingOverlap;
        float y = CryptGameTuning.CeilingHeight;
        float uv = CryptGameTuning.CeilUvTile;
        int i0 = mb.Add(new Vector3(wx - half, y, wz - half), new Vector2((wx - half) * uv, (wz - half) * uv), Vector3.down);
        int i1 = mb.Add(new Vector3(wx + half, y, wz - half), new Vector2((wx + half) * uv, (wz - half) * uv), Vector3.down);
        int i2 = mb.Add(new Vector3(wx + half, y, wz + half), new Vector2((wx + half) * uv, (wz + half) * uv), Vector3.down);
        int i3 = mb.Add(new Vector3(wx - half, y, wz + half), new Vector2((wx - half) * uv, (wz + half) * uv), Vector3.down);
        mb.Quad(i0, i1, i2, i3);
    }

    static void AddWallSegment(CryptMap map, CryptRoom room, int x, int z, int dx, int dz, float wx, float wz,
        Palette pal, Func<Material, MeshBuilder> bucket)
    {
        float cell = map.Nav.CellSize;
        float half = cell * 0.5f;
        float y0 = -CryptGameTuning.FloorSink;
        float y1 = CryptGameTuning.WallHeight + CryptGameTuning.CeilingOverlap;
        float uv = CryptGameTuning.WallUvTile;

        Vector3 inward = new Vector3(-dx, 0f, -dz);
        Vector3 tangent = new Vector3(-dz, 0f, dx); // right-hand tangent facing inward
        Vector3 faceCenter = new Vector3(wx + dx * (half - CryptGameTuning.WallFaceInset), 0f, wz + dz * (half - CryptGameTuning.WallFaceInset));

        Vector3 p0 = faceCenter - tangent * half + Vector3.up * y0;
        Vector3 p1 = faceCenter - tangent * half + Vector3.up * y1;
        Vector3 p2 = faceCenter + tangent * half + Vector3.up * y1;
        Vector3 p3 = faceCenter + tangent * half + Vector3.up * y0;

        float uCoord = dx != 0 ? wz : wx;
        var wallMb = bucket(WallMaterialFor(room, pal));
        int v0 = wallMb.Add(p0, new Vector2((uCoord - half) * uv, y0 * uv), inward);
        int v1 = wallMb.Add(p1, new Vector2((uCoord - half) * uv, y1 * uv), inward);
        int v2 = wallMb.Add(p2, new Vector2((uCoord + half) * uv, y1 * uv), inward);
        int v3 = wallMb.Add(p3, new Vector2((uCoord + half) * uv, y0 * uv), inward);
        wallMb.Quad(v0, v3, v2, v1);

        // Base plinth and top cornice for thick architectural wall depth.
        var trimMat = room != null && room.Kind == CryptRoomKind.SealedChamber ? pal.WallDark : pal.WallTrim;
        var trimMb = bucket(trimMat);
        float pH = CryptGameTuning.WallPlinthHeight;
        float pD = CryptGameTuning.WallPlinthDepth;
        ForestVisuals.AddBox(trimMb, faceCenter + inward * (pD * 0.5f) + Vector3.up * (pH * 0.5f),
            tangent, inward, Vector3.up, cell, pH, pD, uv);

        float cH = CryptGameTuning.WallCorniceHeight;
        float cD = CryptGameTuning.WallCorniceDepth;
        ForestVisuals.AddBox(trimMb, faceCenter + inward * (cD * 0.5f) + Vector3.up * (CryptGameTuning.WallHeight - cH * 0.5f),
            tangent, inward, Vector3.up, cell, cH, cD, uv);

        // Room-kind distinctive wall bands so room types read at a glance.
        if (room == null) return;
        float dH = CryptGameTuning.WallDadoHeight;
        float dD = CryptGameTuning.WallDadoDepth;
        float fH = CryptGameTuning.WallFriezeHeight;
        float fD = CryptGameTuning.WallFriezeDepth;

        switch (room.Kind)
        {
            case CryptRoomKind.Tomb:
                ForestVisuals.AddBox(bucket(pal.Gold), faceCenter + inward * (fD * 0.5f) + Vector3.up * CryptGameTuning.WallFriezeY,
                    tangent, inward, Vector3.up, cell, fH, fD, 1f);
                ForestVisuals.AddBox(bucket(pal.WallTrim), faceCenter + inward * (dD * 0.5f) + Vector3.up * CryptGameTuning.WallDadoY,
                    tangent, inward, Vector3.up, cell, dH, dD, uv);
                break;

            case CryptRoomKind.SealedChamber:
                ForestVisuals.AddBox(bucket(pal.Iron), faceCenter + inward * (dD * 0.5f) + Vector3.up * CryptGameTuning.WallDadoY,
                    tangent, inward, Vector3.up, cell, dH * 1.3f, dD, 1f);
                ForestVisuals.AddBox(bucket(pal.Iron), faceCenter + inward * (fD * 0.5f) + Vector3.up * CryptGameTuning.WallFriezeY,
                    tangent, inward, Vector3.up, cell, fH * 1.1f, fD, 1f);
                break;

            case CryptRoomKind.Secret:
                ForestVisuals.AddBox(bucket(pal.Brass), faceCenter + inward * (fD * 0.5f) + Vector3.up * CryptGameTuning.WallFriezeY,
                    tangent, inward, Vector3.up, cell, fH * 0.85f, fD, 1f);
                break;

            case CryptRoomKind.Treasure:
                ForestVisuals.AddBox(bucket(pal.Brass), faceCenter + inward * (dD * 0.5f) + Vector3.up * CryptGameTuning.WallDadoY,
                    tangent, inward, Vector3.up, cell, dH * 0.85f, dD, 1f);
                break;

            case CryptRoomKind.Antechamber:
                ForestVisuals.AddBox(bucket(pal.WallTrim), faceCenter + inward * (dD * 0.5f) + Vector3.up * CryptGameTuning.WallDadoY,
                    tangent, inward, Vector3.up, cell, dH, dD, uv);
                break;

            case CryptRoomKind.TrapHall:
                ForestVisuals.AddBox(bucket(pal.Iron), faceCenter + inward * (dD * 0.4f) + Vector3.up * CryptGameTuning.WallDadoY,
                    tangent, inward, Vector3.up, cell, dH * 0.65f, dD * 0.7f, 1f);
                break;
        }
    }

    static void AddBurialNicheDetail(CryptMap map, int x, int z, float wx, float wz, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        // Find the open side facing back into the room.
        int openDx = 0, openDz = 1;
        for (int d = 0; d < Dir4.Length; d++)
        {
            var g = map.At(x + Dir4[d].dx, z + Dir4[d].dz);
            if (g != CryptGround.Wall && g != CryptGround.Niche)
            {
                openDx = Dir4[d].dx;
                openDz = Dir4[d].dz;
                break;
            }
        }

        Vector3 outDir = new Vector3(openDx, 0f, openDz);
        Vector3 right = new Vector3(openDz, 0f, -openDx);
        float half = map.Nav.CellSize * 0.5f;
        float shelfD = CryptGameTuning.NicheShelfDepth;
        float shelfT = CryptGameTuning.NicheShelfThick;
        Vector3 backCenter = new Vector3(wx, 0f, wz) - outDir * (half - shelfD * 0.5f - 0.02f);

        var stoneMb = bucket(pal.WallTrim);
        var boneMb = bucket(pal.Bone);

        // Two tiers of burial loculus shelves set against the back wall of the niche.
        float[] shelfYs = { CryptGameTuning.NicheLowerShelfY, CryptGameTuning.NicheUpperShelfY };
        for (int s = 0; s < shelfYs.Length; s++)
        {
            float sy = shelfYs[s];
            ForestVisuals.AddBox(stoneMb, backCenter + Vector3.up * sy, right, outDir, Vector3.up,
                map.Nav.CellSize - 0.08f, shelfT, shelfD, CryptGameTuning.WallUvTile);

            // Skull and crossed bones resting on each shelf.
            float seed = ForestVisuals.Hash01(x * 41 + z * 83 + s * 19, map.Seed);
            float skullOff = (seed - 0.5f) * 0.34f;
            float topY = sy + shelfT * 0.5f;
            ForestVisuals.AddFacetedBlob(boneMb, backCenter + right * skullOff + Vector3.up * (topY + CryptGameTuning.SkullRadius * 0.85f),
                CryptGameTuning.SkullRadius, CryptGameTuning.SkullRadius * 1.9f, 6, 2, seed * 6.28f);

            Vector3 bA = backCenter - right * 0.24f + outDir * 0.04f + Vector3.up * (topY + 0.03f);
            Vector3 bB = backCenter + right * 0.26f - outDir * 0.06f + Vector3.up * (topY + 0.03f);
            ForestVisuals.AddBeam(boneMb, bA, bB, CryptGameTuning.BoneThick, CryptGameTuning.BoneThick, 0.8f);
            ForestVisuals.AddBeam(boneMb, backCenter - right * 0.16f - outDir * 0.05f + Vector3.up * (topY + 0.055f),
                backCenter + right * 0.20f + outDir * 0.06f + Vector3.up * (topY + 0.055f),
                CryptGameTuning.BoneThick * 0.85f, CryptGameTuning.BoneThick * 0.85f, 0.8f);
        }

        // Upper stone lintel framing the top of the burial niche opening.
        float lintelH = CryptGameTuning.WallHeight - CryptGameTuning.NicheLintelBottomY;
        Vector3 frontPos = new Vector3(wx, 0f, wz) + outDir * (half - 0.10f);
        ForestVisuals.AddBox(stoneMb, frontPos + Vector3.up * (CryptGameTuning.NicheLintelBottomY + lintelH * 0.5f),
            right, outDir, Vector3.up, map.Nav.CellSize, lintelH, 0.20f, CryptGameTuning.WallUvTile);
        foreach (float side in new[] { -1f, 1f })
            ForestVisuals.AddBox(stoneMb, frontPos + right * (side * (half - CryptGameTuning.NicheFrameWidth * 0.5f)) + Vector3.up * (CryptGameTuning.NicheLintelBottomY * 0.5f),
                right, outDir, Vector3.up, CryptGameTuning.NicheFrameWidth, CryptGameTuning.NicheLintelBottomY, 0.16f, CryptGameTuning.WallUvTile);
    }

    static void AddWaterDrainCell(CryptMap map, int x, int z, float wx, float wz, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        float half = map.Nav.CellSize * 0.5f;
        float bedY = -CryptGameTuning.DrainBedDepth;
        float waterY = CryptGameTuning.DrainWaterY;
        float uv = CryptGameTuning.FloorUvTile;

        // Depressed dark stone channel bed.
        var bedMb = bucket(pal.DrainBed);
        int b0 = bedMb.Add(new Vector3(wx - half, bedY, wz - half), new Vector2((wx - half) * uv, (wz - half) * uv), Vector3.up);
        int b1 = bedMb.Add(new Vector3(wx - half, bedY, wz + half), new Vector2((wx - half) * uv, (wz + half) * uv), Vector3.up);
        int b2 = bedMb.Add(new Vector3(wx + half, bedY, wz + half), new Vector2((wx + half) * uv, (wz + half) * uv), Vector3.up);
        int b3 = bedMb.Add(new Vector3(wx + half, bedY, wz - half), new Vector2((wx + half) * uv, (wz - half) * uv), Vector3.up);
        bedMb.Quad(b0, b1, b2, b3);

        // Translucent standing drain water sheet.
        var watMb = bucket(pal.DrainWater);
        int w0 = watMb.Add(new Vector3(wx - half, waterY, wz - half), new Vector2(0f, 0f), Vector3.up);
        int w1 = watMb.Add(new Vector3(wx - half, waterY, wz + half), new Vector2(0f, 1f), Vector3.up);
        int w2 = watMb.Add(new Vector3(wx + half, waterY, wz + half), new Vector2(1f, 1f), Vector3.up);
        int w3 = watMb.Add(new Vector3(wx + half, waterY, wz - half), new Vector2(1f, 0f), Vector3.up);
        watMb.Quad(w0, w1, w2, w3);

        // Raised stone curbs along dry neighbors + iron drain grate bars at drain channel ends.
        var curbMb = bucket(pal.WallTrim);
        var ironMb = bucket(pal.Iron);
        float cw = CryptGameTuning.DrainCurbWidth;
        float ch = CryptGameTuning.DrainCurbHeight + CryptGameTuning.DrainBedDepth;
        int waterNeighbors = 0;

        for (int d = 0; d < Dir4.Length; d++)
        {
            int dx = Dir4[d].dx, dz = Dir4[d].dz;
            if (map.At(x + dx, z + dz) == CryptGround.WaterDrain)
            {
                waterNeighbors++;
                continue;
            }
            Vector3 edgeDir = new Vector3(dx, 0f, dz);
            Vector3 tan = new Vector3(dz, 0f, -dx);
            Vector3 pos = new Vector3(wx, bedY + ch * 0.5f, wz) + edgeDir * (half - cw * 0.5f);
            ForestVisuals.AddBox(curbMb, pos, tan, edgeDir, Vector3.up, map.Nav.CellSize, ch, cw, uv);
        }

        if (waterNeighbors <= 1)
        {
            int bars = CryptGameTuning.DrainGrateBars;
            float bt = CryptGameTuning.DrainGrateBarThick;
            for (int i = 0; i < bars; i++)
            {
                float off = -0.32f + i * (0.64f / (bars - 1));
                ForestVisuals.AddBox(ironMb, new Vector3(wx + off, waterY + 0.015f, wz), Vector3.right, Vector3.forward, Vector3.up,
                    bt, 0.03f, 0.72f, 1f);
            }
        }
    }

    // ---------- Room accents, ceiling ribs, Tomb carpet ----------

    static void BuildRoomAccents(CryptMap map, Palette pal, Func<int, int, Material, MeshBuilder> bucket)
    {
        var nav = map.Nav;
        float cell = nav.CellSize;

        // Corridor ceiling stone ribs every CorridorRibStep cells along the centreline.
        for (int c = 0; c < map.Corridors.Count; c++)
        {
            var cor = map.Corridors[c];
            for (int i = 1; i + 1 < cor.CentreLine.Count; i += CryptGameTuning.CorridorRibStep)
            {
                var (x, z) = cor.CentreLine[i];
                if (map.At(x, z) != CryptGround.Floor) continue;
                var prev = cor.CentreLine[i - 1];
                var next = cor.CentreLine[i + 1];
                bool alongX = Math.Abs(next.X - prev.X) >= Math.Abs(next.Z - prev.Z);
                var (wx, wz) = nav.CellToWorld(x, z);
                float span = cor.Width * cell + 0.20f;
                float ry = CryptGameTuning.CeilingHeight - CryptGameTuning.CeilRibHeight * 0.5f;
                Vector3 dirX = alongX ? Vector3.back : Vector3.right;
                Vector3 dirZ = alongX ? Vector3.right : Vector3.forward;
                ForestVisuals.AddBox(bucket(x, z, pal.WallTrim), new Vector3(wx, ry, wz), dirX, dirZ, Vector3.up,
                    span, CryptGameTuning.CeilRibHeight, CryptGameTuning.CeilRibWidth, CryptGameTuning.WallUvTile);
            }
        }

        for (int i = 0; i < map.Rooms.Count; i++)
        {
            var r = map.Rooms[i];
            if (r.Kind == CryptRoomKind.Tomb)
            {
                BuildTombAccents(map, r, pal, bucket);
            }
            else if (r.Kind == CryptRoomKind.SealedChamber)
            {
                // Heavy iron-bound ceiling crossbeams across the Sealed Chamber.
                var (cx, cz) = nav.CellToWorld(r.CenterX, r.CenterZ);
                float ry = CryptGameTuning.CeilingHeight - CryptGameTuning.CeilRibHeight * 0.5f;
                ForestVisuals.AddBox(bucket(r.CenterX, r.CenterZ, pal.Iron), new Vector3(cx, ry, cz), Vector3.right, Vector3.forward, Vector3.up,
                    r.Width * cell, CryptGameTuning.CeilRibHeight * 0.85f, CryptGameTuning.CeilRibWidth * 0.85f, 1f);
                ForestVisuals.AddBox(bucket(r.CenterX, r.CenterZ, pal.Iron), new Vector3(cx, ry, cz), Vector3.back, Vector3.right, Vector3.up,
                    r.Depth * cell, CryptGameTuning.CeilRibHeight * 0.85f, CryptGameTuning.CeilRibWidth * 0.85f, 1f);
            }
            else if (r.Kind == CryptRoomKind.Antechamber)
            {
                TryAddAntechamberBench(map, r, pal, bucket);
            }
        }
    }

    static void BuildTombAccents(CryptMap map, CryptRoom tomb, Palette pal, Func<int, int, Material, MeshBuilder> bucket)
    {
        var nav = map.Nav;
        float cell = nav.CellSize;
        var (cx, cz) = nav.CellToWorld(tomb.CenterX, tomb.CenterZ);

        // Royal crimson-and-gold processional carpet runner from entry door toward the sarcophagus.
        bool alongZ = tomb.EntryDirZ != 0 || tomb.EntryDirX == 0;
        float runnerLen = Math.Max(2f, (alongZ ? tomb.Depth : tomb.Width) * cell - 1.4f);
        float runnerW = 1.65f;
        Vector3 rx = alongZ ? Vector3.right : Vector3.back;
        Vector3 rz = alongZ ? Vector3.forward : Vector3.right;

        ForestVisuals.AddBox(bucket(tomb.CenterX, tomb.CenterZ, pal.TombCarpet), new Vector3(cx, 0.008f, cz),
            rx, rz, Vector3.up, runnerW, 0.016f, runnerLen, 0.6f);
        foreach (float side in new[] { -1f, 1f })
            ForestVisuals.AddBox(bucket(tomb.CenterX, tomb.CenterZ, pal.Gold), new Vector3(cx, 0.011f, cz) + rx * (side * (runnerW * 0.5f - 0.06f)),
                rx, rz, Vector3.up, 0.08f, 0.016f, runnerLen, 1f);

        // Vaulted stone & gold-trimmed ceiling ribs across the Tomb.
        float ry = CryptGameTuning.CeilingHeight - CryptGameTuning.CeilRibHeight * 0.5f;
        int steps = Math.Max(2, (alongZ ? tomb.Depth : tomb.Width) / 3);
        for (int s = 1; s < steps; s++)
        {
            float frac = s / (float)steps - 0.5f;
            float offset = frac * (alongZ ? tomb.Depth : tomb.Width) * cell;
            Vector3 pos = new Vector3(cx, ry, cz) + rz * offset;
            float span = (alongZ ? tomb.Width : tomb.Depth) * cell;
            ForestVisuals.AddBox(bucket(tomb.CenterX, tomb.CenterZ, pal.WallTrim), pos, rx, rz, Vector3.up,
                span, CryptGameTuning.CeilRibHeight, CryptGameTuning.CeilRibWidth * 1.15f, CryptGameTuning.WallUvTile);
            ForestVisuals.AddBox(bucket(tomb.CenterX, tomb.CenterZ, pal.Gold), pos - Vector3.up * (CryptGameTuning.CeilRibHeight * 0.52f),
                rx, rz, Vector3.up, span - 0.4f, 0.04f, 0.08f, 1f);
        }
    }

    static void TryAddAntechamberBench(CryptMap map, CryptRoom r, Palette pal, Func<int, int, Material, MeshBuilder> bucket)
    {
        // Place a small carved stone bench flush against a quiet non-door wall of the safe Antechamber.
        var nav = map.Nav;
        (int x, int z, int wallDx, int wallDz)[] candidates =
        {
            (r.CenterX, r.MaxZ, 0, 1),
            (r.CenterX, r.MinZ, 0, -1),
            (r.MaxX, r.CenterZ, 1, 0),
            (r.MinX, r.CenterZ, -1, 0),
        };
        for (int i = 0; i < candidates.Length; i++)
        {
            var (bx, bz, wdx, wdz) = candidates[i];
            if (map.At(bx + wdx, bz + wdz) != CryptGround.Wall) continue;
            if (map.At(bx, bz) != CryptGround.Floor || !nav.Walkable(bx, bz)) continue;
            // Make sure no spot sits on this cell.
            bool spotHere = false;
            for (int s = 0; s < map.Spots.Count; s++)
                if (map.Spots[s].X == bx && map.Spots[s].Z == bz) { spotHere = true; break; }
            if (spotHere) continue;

            var (wx, wz) = nav.CellToWorld(bx, bz);
            Vector3 inward = new Vector3(-wdx, 0f, -wdz);
            Vector3 tangent = new Vector3(-wdz, 0f, wdx);
            float d = CryptGameTuning.AntechamberBenchDepth;
            float h = CryptGameTuning.AntechamberBenchHeight;
            float len = CryptGameTuning.AntechamberBenchLength;
            Vector3 center = new Vector3(wx, 0f, wz) + new Vector3(wdx, 0f, wdz) * (0.5f - d * 0.5f - 0.08f);
            var mb = bucket(bx, bz, pal.WallTrim);
            ForestVisuals.AddBox(mb, center + Vector3.up * (h - 0.05f), tangent, inward, Vector3.up, len, 0.10f, d, CryptGameTuning.WallUvTile);
            foreach (float sx in new[] { -len * 0.36f, len * 0.36f })
                ForestVisuals.AddBox(mb, center + tangent * sx + Vector3.up * ((h - 0.10f) * 0.5f), tangent, inward, Vector3.up,
                    0.16f, h - 0.10f, d * 0.85f, CryptGameTuning.WallUvTile);
            return;
        }
    }

    // ---------- Doorway arches ----------

    static void BuildDoorwayArches(CryptMap map, Palette pal, Func<int, int, Material, MeshBuilder> bucket)
    {
        var nav = map.Nav;
        int w = nav.Width, h = nav.Height;
        var visited = new bool[w * h];

        for (int z = 0; z < h; z++)
        {
            for (int x = 0; x < w; x++)
            {
                if (map.At(x, z) != CryptGround.Door || visited[z * w + x]) continue;

                // Gather connected Door slice (horizontal or vertical run of 2-3 cells).
                var run = new List<(int X, int Z)>();
                var q = new Queue<(int X, int Z)>();
                visited[z * w + x] = true;
                q.Enqueue((x, z));
                while (q.Count > 0)
                {
                    var (cx, cz) = q.Dequeue();
                    run.Add((cx, cz));
                    for (int d = 0; d < Dir4.Length; d++)
                    {
                        int nx = cx + Dir4[d].dx, nz = cz + Dir4[d].dz;
                        if (!nav.InBounds(nx, nz) || visited[nz * w + nx]) continue;
                        if (map.At(nx, nz) != CryptGround.Door) continue;
                        visited[nz * w + nx] = true;
                        q.Enqueue((nx, nz));
                    }
                }
                if (run.Count == 0) continue;

                int minX = int.MaxValue, maxX = int.MinValue, minZ = int.MaxValue, maxZ = int.MinValue;
                for (int i = 0; i < run.Count; i++)
                {
                    if (run[i].X < minX) minX = run[i].X;
                    if (run[i].X > maxX) maxX = run[i].X;
                    if (run[i].Z < minZ) minZ = run[i].Z;
                    if (run[i].Z > maxZ) maxZ = run[i].Z;
                }

                bool spanX = (maxX - minX) >= (maxZ - minZ);
                int midGX = (minX + maxX) / 2;
                int midGZ = (minZ + maxZ) / 2;
                var (wMinX, wMinZ) = nav.CellToWorld(minX, minZ);
                var (wMaxX, wMaxZ) = nav.CellToWorld(maxX, maxZ);
                float cxW = (wMinX + wMaxX) * 0.5f;
                float czW = (wMinZ + wMaxZ) * 0.5f;
                float span = ((spanX ? (maxX - minX + 1) : (maxZ - minZ + 1))) * nav.CellSize;

                Vector3 spanDir = spanX ? Vector3.right : Vector3.forward;
                Vector3 throughDir = spanX ? Vector3.forward : Vector3.left;

                // Inspect adjacent rooms to theme SealedChamber and Tomb doorways.
                bool isSealed = false, isTomb = false;
                for (int d = -1; d <= 1; d += 2)
                {
                    int rx = spanX ? midGX : midGX + d;
                    int rz = spanX ? midGZ + d : midGZ;
                    var adjRoom = map.RoomById(map.RoomAt(rx, rz));
                    if (adjRoom == null) continue;
                    if (adjRoom.Kind == CryptRoomKind.SealedChamber) isSealed = true;
                    if (adjRoom.Kind == CryptRoomKind.Tomb) isTomb = true;
                }

                AddDoorArchGeometry(new Vector3(cxW, 0f, czW), spanDir, throughDir, span, isSealed, isTomb, pal,
                    m => bucket(midGX, midGZ, m));
            }
        }
    }

    static void AddDoorArchGeometry(Vector3 center, Vector3 spanDir, Vector3 throughDir, float span,
        bool isSealed, bool isTomb, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        float halfSpan = span * 0.5f;
        float jambW = CryptGameTuning.DoorJambWidth;
        float jambD = CryptGameTuning.DoorJambDepth;
        float springY = CryptGameTuning.DoorArchSpringY;
        float crownY = CryptGameTuning.DoorArchCrownY;
        float rise = crownY - springY;
        float archT = CryptGameTuning.DoorArchThick;
        float archD = CryptGameTuning.DoorArchDepth;
        float uv = CryptGameTuning.WallUvTile;

        var stoneMb = bucket(isSealed ? pal.SealedWall : pal.WallTrim);
        var darkMb = bucket(pal.WallDark);
        var accentMb = bucket(isTomb ? pal.Gold : (isSealed ? pal.Iron : pal.WallDark));

        // Flanking jamb piers and impost caps.
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 jambPos = center + spanDir * (side * (halfSpan - jambW * 0.5f));
            ForestVisuals.AddBox(stoneMb, jambPos + Vector3.up * (springY * 0.5f), spanDir, throughDir, Vector3.up,
                jambW, springY, jambD, uv);
            ForestVisuals.AddBox(darkMb, jambPos + Vector3.up * (springY + 0.08f), spanDir, throughDir, Vector3.up,
                jambW + 0.08f, 0.16f, jambD + 0.08f, uv);
        }

        // Segmented voussoir arch spanning from springY to crownY.
        float innerHalf = Mathf.Max(0.45f, halfSpan - jambW);
        int segs = CryptGameTuning.DoorArchSegments;
        Vector3 ArchPt(float ang) =>
            center + spanDir * (innerHalf * Mathf.Cos(ang)) + Vector3.up * (springY + rise * Mathf.Sin(ang));

        for (int s = 0; s < segs; s++)
        {
            float a0 = Mathf.PI * (1f - s / (float)segs);
            float a1 = Mathf.PI * (1f - (s + 1) / (float)segs);
            Vector3 p0 = ArchPt(a0);
            Vector3 p1 = ArchPt(a1);
            Vector3 chord = p1 - p0;
            float segLen = chord.magnitude;
            if (segLen < 0.04f) continue;
            Vector3 tan = chord / segLen;
            Vector3 radial = Vector3.Cross(throughDir, tan).normalized;
            if (radial.y < 0f) { radial = -radial; tan = -tan; }

            bool keystone = s == segs / 2;
            float t = keystone ? archT * 1.18f : archT;
            Vector3 mid = (p0 + p1) * 0.5f + radial * (t * 0.5f);
            ForestVisuals.AddBox(keystone ? accentMb : ((s & 1) == 0 ? stoneMb : darkMb),
                mid, tan, throughDir, radial, segLen + 0.06f, t, archD, uv);
        }

        // Solid masonry spandrel lintel filling cleanly from arch haunches up to CeilingHeight.
        float topFillH = CryptGameTuning.CeilingHeight - crownY + CryptGameTuning.CeilingOverlap;
        if (topFillH > 0.05f)
            ForestVisuals.AddBox(darkMb, center + Vector3.up * (crownY + topFillH * 0.5f), spanDir, throughDir, Vector3.up,
                span, topFillH, archD * 0.90f, uv);

        // Sealed chamber overhead iron portcullis teeth (well above player eye height).
        if (isSealed)
        {
            float usable = innerHalf * 1.75f;
            int teeth = Math.Max(3, Mathf.FloorToInt(usable / CryptGameTuning.SealedToothSpacing));
            for (int t = 0; t < teeth; t++)
            {
                float u = teeth > 1 ? (t / (float)(teeth - 1) - 0.5f) * usable : 0f;
                ForestVisuals.AddBox(accentMb, center + spanDir * u + Vector3.up * CryptGameTuning.SealedToothY,
                    spanDir, throughDir, Vector3.up, 0.06f, CryptGameTuning.SealedToothHeight, 0.06f, 1f);
            }
        }
    }

    // ---------- Entrance stairs with daylight shaft ----------

    static void BuildEntranceStairs(CryptMap map, int exitDx, int exitDz, Palette pal,
        Func<int, int, Material, MeshBuilder> bucket, Transform root, CryptVisualBuild build)
    {
        var nav = map.Nav;
        float cell = nav.CellSize;
        var (sx, sz) = map.Stairs;

        // Gather all CryptGround.Stairs cells (1 or 2 cells wide along the entrance back wall).
        int minX = sx, maxX = sx, minZ = sz, maxZ = sz;
        var ent = map.RoomById(map.EntranceRoomId);
        if (ent != null)
        {
            for (int z = ent.MinZ; z <= ent.MaxZ; z++)
                for (int x = ent.MinX; x <= ent.MaxX; x++)
                    if (map.At(x, z) == CryptGround.Stairs)
                    {
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (z < minZ) minZ = z; if (z > maxZ) maxZ = z;
                    }
        }

        var (wMinX, wMinZ) = nav.CellToWorld(minX, minZ);
        var (wMaxX, wMaxZ) = nav.CellToWorld(maxX, maxZ);
        float midX = (wMinX + wMaxX) * 0.5f;
        float midZ = (wMinZ + wMaxZ) * 0.5f;
        var (anchorX, anchorZ) = nav.CellToWorld(sx, sz);

        Vector3 intoRoom = new Vector3(exitDx, 0f, exitDz).normalized;
        Vector3 upStairs = -intoRoom;
        Vector3 right = Vector3.Cross(Vector3.up, upStairs).normalized;

        build.StairsWorld = new Vector3(anchorX, 0f, anchorZ);
        build.StairsForward = intoRoom;

        float stairSpan = ((exitDz != 0 ? (maxX - minX + 1) : (maxZ - minZ + 1))) * cell;
        float halfSpan = stairSpan * 0.5f;
        float halfCell = cell * 0.5f;

        // Stairwell begins at the back edge of the landing cells and climbs into the solid outer wall border.
        Vector3 stairStart = new Vector3(midX, 0f, midZ) + upStairs * halfCell;
        float runTotal = CryptGameTuning.StairRunTotal;
        float riseTotal = CryptGameTuning.StairRiseTotal;
        float shaftH = CryptGameTuning.StairShaftHeight;
        int steps = CryptGameTuning.StairStepCount;
        float stepRun = runTotal / steps;
        float stepRise = riseTotal / steps;
        float uv = CryptGameTuning.WallUvTile;

        var stepMb = bucket(sx, sz, pal.FloorEntrance);
        var wallMb = bucket(sx, sz, pal.WallBase);
        var trimMb = bucket(sx, sz, pal.WallTrim);
        var skyMb = bucket(sx, sz, pal.StairSky);

        // Dressed stone steps ascending toward the mausoleum exit above.
        for (int i = 0; i < steps; i++)
        {
            float topY = (i + 1) * stepRise;
            float dist = (i + 0.5f) * stepRun;
            Vector3 pos = stairStart + upStairs * dist + Vector3.up * (topY * 0.5f);
            ForestVisuals.AddBox(stepMb, pos, right, upStairs, Vector3.up, stairSpan, topY, stepRun + 0.04f, uv);
        }

        // Low flanking stone cheek walls on the landing edges.
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 cheekPos = new Vector3(midX, CryptGameTuning.StairCheekHeight * 0.5f, midZ)
                + right * (side * (halfSpan - CryptGameTuning.StairCheekWidth * 0.5f));
            ForestVisuals.AddBox(trimMb, cheekPos, right, upStairs, Vector3.up,
                CryptGameTuning.StairCheekWidth, CryptGameTuning.StairCheekHeight, cell, uv);
        }

        // Enclosed stairwell shaft walls up to StairShaftHeight (prevents any view outside the crypt while keeping landing open).
        float shaftLen = runTotal + cell;
        Vector3 shaftCenter = new Vector3(midX, 0f, midZ) + upStairs * (runTotal * 0.5f);
        Vector3 runCenter = stairStart + upStairs * (runTotal * 0.5f);
        float wallThick = 0.16f;
        float upperH = shaftH - CryptGameTuning.CeilingHeight;

        foreach (float side in new[] { -1f, 1f })
        {
            // Full-height side walls along the recessed stair run inside the outer wall border.
            ForestVisuals.AddBox(wallMb, runCenter + right * (side * (halfSpan + wallThick * 0.5f)) + Vector3.up * (shaftH * 0.5f),
                right, upStairs, Vector3.up, wallThick, shaftH, runTotal + 0.16f, uv);
            // Upper skylight side walls above CeilingHeight over the landing cells so the landing stays open to the room.
            ForestVisuals.AddBox(wallMb, new Vector3(midX, CryptGameTuning.CeilingHeight + upperH * 0.5f, midZ)
                + right * (side * (halfSpan + wallThick * 0.5f)),
                right, upStairs, Vector3.up, wallThick, upperH, cell + 0.16f, uv);
        }

        // Back wall behind top of stairs and front upper shaft wall above ceiling height.
        ForestVisuals.AddBox(wallMb, stairStart + upStairs * (runTotal + wallThick * 0.5f) + Vector3.up * (shaftH * 0.5f),
            right, upStairs, Vector3.up, stairSpan + wallThick * 2f, shaftH, wallThick, uv);
        ForestVisuals.AddBox(wallMb, new Vector3(midX, CryptGameTuning.CeilingHeight + upperH * 0.5f, midZ) + intoRoom * (halfCell + wallThick * 0.5f),
            right, upStairs, Vector3.up, stairSpan + wallThick * 2f, upperH, wallThick, uv);

        // Daylight sky-glow opening cap at top of stairwell. No beam planes: they read as flat white panels.
        ForestVisuals.AddBox(skyMb, shaftCenter + Vector3.up * (shaftH - 0.08f), right, upStairs, Vector3.up,
            stairSpan + 0.1f, 0.14f, shaftLen + 0.1f, 1f);

        // Daylight Point light shining down from the stairwell opening.
        var lightGo = new GameObject("LuzEscalera");
        lightGo.transform.SetParent(root, false);
        lightGo.transform.position = stairStart + upStairs * CryptGameTuning.StairLightBackOffset + Vector3.up * CryptGameTuning.StairLightHeight;
        var stairLight = lightGo.AddComponent<Light>();
        stairLight.type = LightType.Point;
        stairLight.color = CryptGameTuning.StairDaylightColor;
        stairLight.range = CryptGameTuning.StairLightRange;
        stairLight.intensity = CryptGameTuning.StairLightIntensity;
        stairLight.shadows = LightShadows.None;
        build.StairLight = stairLight;
    }

    // ---------- Props: columns, sarcophagi, bones, rubble ----------

    static void BuildProps(CryptMap map, Palette pal, Func<int, int, Material, MeshBuilder> bucket)
    {
        var nav = map.Nav;
        for (int i = 0; i < map.Props.Count; i++)
        {
            var p = map.Props[i];
            var room = map.RoomById(p.RoomId);
            bool richTomb = room != null && room.Kind == CryptRoomKind.Tomb;

            switch (p.Kind)
            {
                case CryptPropKind.Column:
                    AddColumn(nav, p, richTomb, pal, m => bucket(p.X, p.Z, m));
                    break;
                case CryptPropKind.Sarcophagus:
                    AddSarcophagus(nav, p, richTomb, pal, m => bucket(p.X, p.Z, m));
                    break;
                case CryptPropKind.Bones:
                    AddBonesPile(nav, p, map.Seed, pal, m => bucket(p.X, p.Z, m));
                    break;
                case CryptPropKind.Rubble:
                    AddRubblePile(nav, p, map.Seed, pal, m => bucket(p.X, p.Z, m));
                    break;
            }
        }
    }

    static void AddColumn(CaveMap nav, CryptProp prop, bool richTomb, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        Vector3 origin = new Vector3(wx, 0f, wz);
        float pH = CryptGameTuning.ColumnPlinthHeight;
        float cH = CryptGameTuning.ColumnCapitalHeight;
        float shaftH = CryptGameTuning.CeilingHeight - pH - cH;
        float uv = CryptGameTuning.WallUvTile;

        var stoneMb = bucket(richTomb ? pal.TombWall : pal.WallBase);
        var trimMb = bucket(pal.WallTrim);

        // Stepped base plinth, octagonal shaft, and capital meeting the ceiling.
        ForestVisuals.AddBox(trimMb, origin + Vector3.up * (pH * 0.5f), Vector3.right, Vector3.forward, Vector3.up,
            CryptGameTuning.ColumnPlinthWidth, pH, CryptGameTuning.ColumnPlinthWidth, uv);
        ForestVisuals.AddTaperedPrism(stoneMb, origin + Vector3.up * pH,
            CryptGameTuning.ColumnShaftRadius, CryptGameTuning.ColumnShaftRadius * 0.94f, shaftH,
            CryptGameTuning.ColumnShaftSides, Mathf.PI / CryptGameTuning.ColumnShaftSides);
        ForestVisuals.AddBox(trimMb, origin + Vector3.up * (CryptGameTuning.CeilingHeight - cH * 0.5f), Vector3.right, Vector3.forward, Vector3.up,
            CryptGameTuning.ColumnCapitalWidth, cH, CryptGameTuning.ColumnCapitalWidth, uv);

        if (richTomb)
        {
            var goldMb = bucket(pal.Gold);
            float colH = CryptGameTuning.ColumnCollarHeight;
            ForestVisuals.AddTaperedPrism(goldMb, origin + Vector3.up * pH,
                CryptGameTuning.ColumnShaftRadius + 0.04f, CryptGameTuning.ColumnShaftRadius + 0.03f, colH,
                CryptGameTuning.ColumnShaftSides, Mathf.PI / CryptGameTuning.ColumnShaftSides);
            ForestVisuals.AddTaperedPrism(goldMb, origin + Vector3.up * (CryptGameTuning.CeilingHeight - cH - colH),
                CryptGameTuning.ColumnShaftRadius + 0.03f, CryptGameTuning.ColumnShaftRadius + 0.05f, colH,
                CryptGameTuning.ColumnShaftSides, Mathf.PI / CryptGameTuning.ColumnShaftSides);
        }
    }

    static void AddSarcophagus(CaveMap nav, CryptProp prop, bool richTomb, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (x0, z0) = nav.CellToWorld(prop.X, prop.Z);
        var (x1, z1) = nav.CellToWorld(prop.X + prop.Width - 1, prop.Z + prop.Depth - 1);
        Vector3 origin = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);

        float cell = nav.CellSize;
        float spanX = prop.Width * cell - CryptGameTuning.SarcophagusInset;
        float spanZ = prop.Depth * cell - CryptGameTuning.SarcophagusInset;
        bool longX = spanX >= spanZ;
        Vector3 right = longX ? Vector3.right : Vector3.forward;
        Vector3 forward = longX ? Vector3.forward : Vector3.left;
        float len = Mathf.Max(spanX, spanZ);
        float wid = Mathf.Min(spanX, spanZ);

        float daisH = CryptGameTuning.SarcophagusDaisHeight;
        float bodyH = CryptGameTuning.SarcophagusBodyHeight;
        float lidH = CryptGameTuning.SarcophagusLidHeight;
        float uv = CryptGameTuning.WallUvTile;

        var stoneMb = bucket(pal.TombWall);
        var trimMb = bucket(pal.WallTrim);
        var accentMb = bucket(richTomb ? pal.Gold : pal.Brass);

        // Stepped funerary dais.
        ForestVisuals.AddBox(trimMb, origin + Vector3.up * (daisH * 0.5f), right, forward, Vector3.up,
            len + CryptGameTuning.SarcophagusDaisPad, daisH, wid + CryptGameTuning.SarcophagusDaisPad, uv);

        // Carved stone sarcophagus body with recessed relief trim.
        float bodyMidY = daisH + bodyH * 0.5f;
        ForestVisuals.AddBox(stoneMb, origin + Vector3.up * bodyMidY, right, forward, Vector3.up, len, bodyH, wid, uv);
        ForestVisuals.AddBox(accentMb, origin + Vector3.up * (daisH + bodyH - 0.05f), right, forward, Vector3.up,
            len + 0.05f, CryptGameTuning.SarcophagusTrimThick, wid + 0.05f, 1f);
        ForestVisuals.AddBox(accentMb, origin + Vector3.up * (daisH + 0.05f), right, forward, Vector3.up,
            len + 0.04f, CryptGameTuning.SarcophagusTrimThick, wid + 0.04f, 1f);

        // Stepped heavy stone lid with central carved ridge and corner finials.
        float lidBaseY = daisH + bodyH;
        ForestVisuals.AddBox(trimMb, origin + Vector3.up * (lidBaseY + lidH * 0.35f), right, forward, Vector3.up,
            len + 0.06f, lidH * 0.70f, wid + 0.06f, uv);
        ForestVisuals.AddBox(stoneMb, origin + Vector3.up * (lidBaseY + lidH * 0.85f), right, forward, Vector3.up,
            len * 0.84f, lidH * 0.45f, wid * 0.62f, uv);
        ForestVisuals.AddBox(accentMb, origin + Vector3.up * (lidBaseY + lidH + 0.025f), right, forward, Vector3.up,
            len * 0.68f, 0.05f, 0.09f, 1f);
        ForestVisuals.AddBox(accentMb, origin + Vector3.up * (lidBaseY + lidH + 0.025f) + right * (len * 0.14f), right, forward, Vector3.up,
            0.09f, 0.05f, wid * 0.46f, 1f);
    }

    static void AddBonesPile(CaveMap nav, CryptProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        var boneMb = bucket(pal.Bone);

        for (int i = 0; i < CryptGameTuning.BonePilePieces; i++)
        {
            int key = prop.X * 89 + prop.Z * 137 + i * 41;
            float ang = ForestVisuals.Hash01(key + 5, mapSeed) * Mathf.PI * 2f;
            float len = Mathf.Lerp(CryptGameTuning.BoneMinLen, CryptGameTuning.BoneMaxLen, ForestVisuals.Hash01(key + 13, mapSeed));
            float ox = (ForestVisuals.Hash01(key + 23, mapSeed) - 0.5f) * 0.44f;
            float oz = (ForestVisuals.Hash01(key + 31, mapSeed) - 0.5f) * 0.44f;
            Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            Vector3 p0 = new Vector3(wx + ox, 0.03f, wz + oz) - dir * (len * 0.5f);
            Vector3 p1 = new Vector3(wx + ox, 0.03f, wz + oz) + dir * (len * 0.5f);
            ForestVisuals.AddBeam(boneMb, p0, p1, CryptGameTuning.BoneThick, CryptGameTuning.BoneThick, 0.8f);
            ForestVisuals.AddFacetedBlob(boneMb, p0, CryptGameTuning.BoneThick * 1.1f, CryptGameTuning.BoneThick * 1.1f, 5, 2, ang);
            ForestVisuals.AddFacetedBlob(boneMb, p1, CryptGameTuning.BoneThick * 1.1f, CryptGameTuning.BoneThick * 1.1f, 5, 2, ang);
        }
        ForestVisuals.AddFacetedBlob(boneMb, new Vector3(wx + 0.07f, CryptGameTuning.SkullRadius * 0.78f, wz - 0.06f),
            CryptGameTuning.SkullRadius, CryptGameTuning.SkullRadius * 1.75f, 6, 2, ForestVisuals.Hash01(prop.X * 13 + prop.Z, mapSeed) * 6.28f);
    }

    static void AddRubblePile(CaveMap nav, CryptProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        var stoneAMb = bucket(pal.WallBase);
        var stoneBMb = bucket(pal.WallDark);

        for (int i = 0; i < CryptGameTuning.RubblePieceCount; i++)
        {
            int key = prop.X * 53 + prop.Z * 97 + i * 29;
            float ang = ForestVisuals.Hash01(key + 3, mapSeed) * Mathf.PI * 2f;
            float dist = ForestVisuals.Hash01(key + 11, mapSeed) * 0.34f;
            float sx = Mathf.Lerp(CryptGameTuning.RubbleMinSize, CryptGameTuning.RubbleMaxSize, ForestVisuals.Hash01(key + 17, mapSeed));
            float sz = Mathf.Lerp(CryptGameTuning.RubbleMinSize, CryptGameTuning.RubbleMaxSize, ForestVisuals.Hash01(key + 23, mapSeed));
            float sy = Mathf.Lerp(CryptGameTuning.RubbleMinHeight, CryptGameTuning.RubbleMaxHeight, ForestVisuals.Hash01(key + 31, mapSeed));
            float yaw = ForestVisuals.Hash01(key + 37, mapSeed) * 360f;
            float tilt = (ForestVisuals.Hash01(key + 43, mapSeed) - 0.5f) * 26f;
            Quaternion q = Quaternion.Euler(tilt, yaw, -tilt * 0.5f);
            Vector3 c = new Vector3(wx + Mathf.Cos(ang) * dist, sy * 0.42f, wz + Mathf.Sin(ang) * dist);
            ForestVisuals.AddBox((i & 1) == 0 ? stoneAMb : stoneBMb, c, q * Vector3.right, q * Vector3.forward, q * Vector3.up,
                sx, sy, sz, CryptGameTuning.WallUvTile);
        }
    }

    // ---------- Static spot props: closed chests, note tables, traps ----------

    static void BuildStaticSpots(CryptMap map, Palette pal, Func<int, int, Material, MeshBuilder> bucket)
    {
        for (int i = 0; i < map.Spots.Count; i++)
        {
            var spot = map.Spots[i];
            switch (spot.Kind)
            {
                case CryptSpotKind.Chest:
                    AddClosedChest(map, spot, pal, m => bucket(spot.X, spot.Z, m));
                    break;
                case CryptSpotKind.Note:
                    AddNoteTable(map, spot, pal, m => bucket(spot.X, spot.Z, m));
                    break;
                case CryptSpotKind.Trap:
                    AddTrapProp(map, spot, pal, bucket);
                    break;
            }
        }
    }

    static Vector3 SpotFaceDirection(CryptMap map, CryptSpot spot)
    {
        var room = map.RoomById(spot.RoomId);
        if (room != null)
        {
            int dx = room.CenterX - spot.X;
            int dz = room.CenterZ - spot.Z;
            if (dx != 0 || dz != 0)
            {
                if (Math.Abs(dx) >= Math.Abs(dz)) return new Vector3(Math.Sign(dx), 0f, 0f);
                return new Vector3(0f, 0f, Math.Sign(dz));
            }
            if (room.EntryDirX != 0 || room.EntryDirZ != 0)
                return new Vector3(-room.EntryDirX, 0f, -room.EntryDirZ);
        }
        return Vector3.forward;
    }

    static void AddClosedChest(CryptMap map, CryptSpot spot, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = map.Nav.CellToWorld(spot.X, spot.Z);
        Vector3 origin = new Vector3(wx, 0f, wz);
        Vector3 forward = SpotFaceDirection(map, spot);
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        var room = map.RoomById(spot.RoomId);

        float baseH = CryptGameTuning.ChestBaseHeight;
        float cw = CryptGameTuning.ChestWidth;
        float ch = CryptGameTuning.ChestHeight;
        float cd = CryptGameTuning.ChestDepth;
        float lh = CryptGameTuning.ChestLidHeight;
        float bw = CryptGameTuning.ChestBandWidth;

        bool ornate = spot.IsSarcophagus || (room != null && (room.Kind == CryptRoomKind.Tomb || room.Kind == CryptRoomKind.Secret || room.Kind == CryptRoomKind.SealedChamber));
        var bandMb = bucket(ornate ? pal.Gold : pal.Iron);
        var woodMb = bucket(pal.ChestWood);
        var baseMb = bucket(pal.WallTrim);

        // Low carved stone plinth beneath the chest (elevates chests visually in vaults and tombs).
        ForestVisuals.AddBox(baseMb, origin + Vector3.up * (baseH * 0.5f), right, forward, Vector3.up,
            cw + 0.14f, baseH, cd + 0.14f, CryptGameTuning.WallUvTile);

        // Chest body, closed lid, and metal strap bands.
        float bodyY = baseH + ch * 0.5f;
        ForestVisuals.AddBox(woodMb, origin + Vector3.up * bodyY, right, forward, Vector3.up, cw, ch, cd, 0.7f);
        float lidY = baseH + ch + lh * 0.5f;
        ForestVisuals.AddBox(woodMb, origin + Vector3.up * lidY, right, forward, Vector3.up, cw + 0.03f, lh, cd + 0.03f, 0.7f);
        ForestVisuals.AddBox(woodMb, origin + Vector3.up * (baseH + ch + lh + 0.03f), right, forward, Vector3.up, cw * 0.94f, 0.06f, cd * 0.72f, 0.7f);

        foreach (float sx in new[] { -cw * 0.34f, cw * 0.34f })
        {
            ForestVisuals.AddBox(bandMb, origin + right * sx + Vector3.up * bodyY, right, forward, Vector3.up, bw, ch + 0.02f, cd + 0.03f, 1f);
            ForestVisuals.AddBox(bandMb, origin + right * sx + Vector3.up * lidY, right, forward, Vector3.up, bw, lh + 0.02f, cd + 0.05f, 1f);
        }

        // Front rarity clasp accent.
        Rarity chestRarity = spot.Loot != null ? spot.Loot.Rarity : map.EffectiveRarity;
        Color accentCol = CryptGameTuning.ChestAccentFor(chestRarity);
        var claspMat = MaterialFor(accentCol, 0.25f, accentCol * 0.45f, false, null, 0.65f);
        float cs = CryptGameTuning.ChestClaspSize;
        ForestVisuals.AddBox(bucket(claspMat), origin + forward * (cd * 0.5f + 0.02f) + Vector3.up * (baseH + ch - 0.02f),
            right, forward, Vector3.up, cs, cs, 0.04f, 1f);
    }

    static void AddNoteTable(CryptMap map, CryptSpot spot, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = map.Nav.CellToWorld(spot.X, spot.Z);
        Vector3 origin = new Vector3(wx, 0f, wz);
        Vector3 forward = SpotFaceDirection(map, spot);
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        float tw = CryptGameTuning.NoteTableWidth;
        float td = CryptGameTuning.NoteTableDepth;
        float th = CryptGameTuning.NoteTableHeight;
        float topT = CryptGameTuning.NoteTableTopThick;
        float legS = CryptGameTuning.NoteTableLegSize;
        float legH = th - topT;
        float uv = CryptGameTuning.WallUvTile;

        var stoneMb = bucket(pal.WallTrim);
        var darkMb = bucket(pal.WallDark);

        // Small dressed-stone table with two slab legs, stretcher bar, and chamfered top.
        ForestVisuals.AddBox(stoneMb, origin + Vector3.up * (th - topT * 0.5f), right, forward, Vector3.up, tw, topT, td, uv);
        foreach (float sx in new[] { -tw * 0.36f, tw * 0.36f })
            ForestVisuals.AddBox(darkMb, origin + right * sx + Vector3.up * (legH * 0.5f), right, forward, Vector3.up, legS, legH, td * 0.76f, uv);
        ForestVisuals.AddBox(darkMb, origin + Vector3.up * (legH * 0.28f), right, forward, Vector3.up, tw * 0.72f, 0.08f, 0.09f, uv);

        // Parchment scroll, unrolled sheet, wax seal, and unlit candle stub resting on the tabletop.
        float topY = th;
        var paperMb = bucket(pal.Parchment);
        var sealMb = bucket(pal.WaxSeal);
        var candleMb = bucket(pal.CandleWax);

        ForestVisuals.AddBox(paperMb, origin - right * 0.06f + Vector3.up * (topY + 0.008f), right, forward, Vector3.up,
            CryptGameTuning.ScrollSheetW, 0.014f, CryptGameTuning.ScrollSheetD, 0.8f);
        Vector3 rollA = origin - right * 0.16f - forward * (CryptGameTuning.ScrollLength * 0.5f) + Vector3.up * (topY + CryptGameTuning.ScrollRadius);
        Vector3 rollB = origin - right * 0.16f + forward * (CryptGameTuning.ScrollLength * 0.5f) + Vector3.up * (topY + CryptGameTuning.ScrollRadius);
        ForestVisuals.AddCylinder(paperMb, rollA, rollB, CryptGameTuning.ScrollRadius, CryptGameTuning.ScrollRadius, 7, true);
        ForestVisuals.AddFacetedBlob(sealMb, origin - right * 0.02f + forward * 0.05f + Vector3.up * (topY + 0.018f),
            CryptGameTuning.ScrollSealRadius, 0.016f, 6, 2, 0f);

        // Small wax candle stub on the corner of the stone table.
        Vector3 candleBase = origin + right * (tw * 0.30f) - forward * (td * 0.20f) + Vector3.up * topY;
        ForestVisuals.AddTaperedPrism(candleMb, candleBase, 0.032f, 0.028f, 0.13f, 6, 0f);
        ForestVisuals.AddTaperedPrism(bucket(pal.Brass), candleBase, 0.055f, 0.048f, 0.025f, 6, 0f);
    }

    static void AddTrapProp(CryptMap map, CryptSpot spot, Palette pal, Func<int, int, Material, MeshBuilder> bucket)
    {
        var nav = map.Nav;
        var (wx, wz) = nav.CellToWorld(spot.X, spot.Z);
        Vector3 origin = new Vector3(wx, 0f, wz);
        Func<Material, MeshBuilder> get = m => bucket(spot.X, spot.Z, m);

        switch (spot.Trap)
        {
            case CryptTrapKind.DartPlate:
            {
                // Subtle raised pressure flagstone with dark seam frame + wall dart ports nearby.
                float s = CryptGameTuning.DartPlateSize;
                float h = CryptGameTuning.DartPlateHeight;
                ForestVisuals.AddBox(get(pal.CrackDark), origin + Vector3.up * (h * 0.35f), Vector3.right, Vector3.forward, Vector3.up,
                    s + 0.06f, h * 0.7f, s + 0.06f, 1f);
                ForestVisuals.AddBox(get(pal.WallTrim), origin + Vector3.up * (h * 0.65f), Vector3.right, Vector3.forward, Vector3.up,
                    s, h, s, CryptGameTuning.FloorUvTile);
                ForestVisuals.AddBox(get(pal.Iron), origin + Vector3.up * (h + 0.004f), Vector3.right, Vector3.forward, Vector3.up,
                    CryptGameTuning.DartPlateInnerSize, 0.010f, CryptGameTuning.DartPlateInnerSize, 1f);

                // Subtle wall dart apertures on the closest wall within DartWallSearchCells.
                for (int dist = 1; dist <= CryptGameTuning.DartWallSearchCells; dist++)
                {
                    bool placedPorts = false;
                    for (int d = 0; d < Dir4.Length; d++)
                    {
                        int nx = spot.X + Dir4[d].dx * dist;
                        int nz = spot.Z + Dir4[d].dz * dist;
                        if (map.At(nx, nz) != CryptGround.Wall) continue;
                        var (px, pz) = nav.CellToWorld(spot.X + Dir4[d].dx * (dist - 1), spot.Z + Dir4[d].dz * (dist - 1));
                        Vector3 wallDir = new Vector3(Dir4[d].dx, 0f, Dir4[d].dz);
                        Vector3 tan = new Vector3(Dir4[d].dz, 0f, -Dir4[d].dx);
                        Vector3 face = new Vector3(px, CryptGameTuning.DartPortHeight, pz) + wallDir * 0.48f;
                        var portMb = bucket(spot.X + Dir4[d].dx * (dist - 1), spot.Z + Dir4[d].dz * (dist - 1), pal.Iron);
                        var holeMb = bucket(spot.X + Dir4[d].dx * (dist - 1), spot.Z + Dir4[d].dz * (dist - 1), pal.CrackDark);
                        foreach (float off in new[] { -0.18f, 0f, 0.18f })
                        {
                            ForestVisuals.AddBox(portMb, face + tan * off, tan, wallDir, Vector3.up, 0.09f, 0.09f, 0.04f, 1f);
                            ForestVisuals.AddBox(holeMb, face + tan * off - wallDir * 0.02f, tan, wallDir, Vector3.up,
                                CryptGameTuning.DartPortRadius, CryptGameTuning.DartPortRadius, 0.02f, 1f);
                        }
                        placedPorts = true;
                        break;
                    }
                    if (placedPorts) break;
                }
                break;
            }

            case CryptTrapKind.Spikes:
            {
                // Recessed dark iron floor grate with subtle glinting steel spike tips peeking out.
                float s = CryptGameTuning.SpikeGrateSize;
                float h = CryptGameTuning.SpikeGrateHeight;
                ForestVisuals.AddBox(get(pal.CrackDark), origin + Vector3.up * (h * 0.4f), Vector3.right, Vector3.forward, Vector3.up,
                    s, h * 0.8f, s, 1f);
                var ironMb = get(pal.Iron);
                var spikeMb = get(pal.SteelSpike);
                int n = CryptGameTuning.SpikeGridCount;
                for (int i = 0; i <= n; i++)
                {
                    float u = -s * 0.5f + s * i / n;
                    ForestVisuals.AddBox(ironMb, origin + new Vector3(u, h, 0f), Vector3.right, Vector3.forward, Vector3.up, 0.045f, 0.018f, s, 1f);
                    ForestVisuals.AddBox(ironMb, origin + new Vector3(0f, h, u), Vector3.right, Vector3.forward, Vector3.up, s, 0.018f, 0.045f, 1f);
                }
                for (int iz = 0; iz < n; iz++)
                    for (int ix = 0; ix < n; ix++)
                    {
                        float sx = -s * 0.5f + s * (ix + 0.5f) / n;
                        float sz = -s * 0.5f + s * (iz + 0.5f) / n;
                        ForestVisuals.AddCone(spikeMb, origin + new Vector3(sx, 0.005f, sz),
                            CryptGameTuning.SpikeTipRadius, CryptGameTuning.SpikeTipHeight, 5, 0f);
                    }
                break;
            }

            case CryptTrapKind.CollapsingFloor:
            {
                // Cracked dark-seamed flagstones slightly uneven with tiny stone fragments.
                float s = CryptGameTuning.CollapsePlateSize;
                float cw = CryptGameTuning.CollapseCrackWidth;
                ForestVisuals.AddBox(get(pal.CrackDark), origin + Vector3.up * 0.006f, Vector3.right, Vector3.forward, Vector3.up, s, 0.012f, s, 1f);
                var slabMb = get(pal.WallDark);
                float sub = (s - cw * 1.6f) * 0.5f;
                for (int iz = -1; iz <= 1; iz += 2)
                    for (int ix = -1; ix <= 1; ix += 2)
                    {
                        Quaternion tilt = Quaternion.Euler(iz * 2.5f, 0f, -ix * 2.5f);
                        Vector3 pos = origin + new Vector3(ix * (sub * 0.5f + cw * 0.45f), CryptGameTuning.CollapseSlabHeight * 0.5f, iz * (sub * 0.5f + cw * 0.45f));
                        ForestVisuals.AddBox(slabMb, pos, tilt * Vector3.right, tilt * Vector3.forward, tilt * Vector3.up,
                            sub, CryptGameTuning.CollapseSlabHeight, sub, CryptGameTuning.FloorUvTile);
                    }
                break;
            }

            case CryptTrapKind.Blade:
            {
                // Narrow dark floor slot with worn iron rims + matching ceiling blade slot directly above.
                bool acrossX = map.At(spot.X - 1, spot.Z) == CryptGround.Wall || map.At(spot.X + 1, spot.Z) == CryptGround.Wall;
                Vector3 slotDir = acrossX ? Vector3.right : Vector3.forward;
                Vector3 perpDir = acrossX ? Vector3.forward : Vector3.left;
                float len = CryptGameTuning.BladeSlotLength;
                float sw = CryptGameTuning.BladeSlotWidth;
                float rimW = CryptGameTuning.BladeSlotRimWidth;
                float sh = CryptGameTuning.BladeSlotHeight;

                ForestVisuals.AddBox(get(pal.Iron), origin + Vector3.up * (sh * 0.5f), slotDir, perpDir, Vector3.up, len + 0.06f, sh, rimW, 1f);
                ForestVisuals.AddBox(get(pal.CrackDark), origin + Vector3.up * (sh + 0.004f), slotDir, perpDir, Vector3.up, len, 0.012f, sw, 1f);
                // Subtle steel blade edge glinting faintly inside the slot.
                ForestVisuals.AddBox(get(pal.SteelSpike), origin + Vector3.up * (CryptGameTuning.BladeEdgeHeight * 0.5f),
                    slotDir, perpDir, Vector3.up, len * 0.72f, CryptGameTuning.BladeEdgeHeight, 0.014f, 1f);
                // Matching overhead pendulum slot in the ceiling.
                ForestVisuals.AddBox(get(pal.CrackDark), origin + Vector3.up * (CryptGameTuning.CeilingHeight - 0.015f),
                    slotDir, perpDir, Vector3.up, len, 0.03f, sw * 1.1f, 1f);
                break;
            }
        }
    }

    // ---------- Capped lit wall braziers ----------

    static void BuildWallBraziers(CryptMap map, HashSet<(int X, int Z)> secretDoorCells, Palette pal,
        Func<int, int, Material, MeshBuilder> bucket, Transform root, CryptVisualBuild build)
    {
        var candidates = new List<BrazierCandidate>();
        var nav = map.Nav;

        for (int rIdx = 0; rIdx < map.Rooms.Count; rIdx++)
        {
            var r = map.Rooms[rIdx];
            int want = r.Kind == CryptRoomKind.Tomb ? 2
                : (r.Kind == CryptRoomKind.Antechamber || r.Kind == CryptRoomKind.SealedChamber) ? 1
                : (r.Kind == CryptRoomKind.Entrance || r.Kind == CryptRoomKind.Treasure || r.Kind == CryptRoomKind.Secret) ? 1
                : (r.OnSpine && (rIdx & 1) == 1 ? 1 : 0);
            if (want <= 0) continue;

            int priority = r.Kind switch
            {
                CryptRoomKind.Tomb => 100,
                CryptRoomKind.Antechamber => 85,
                CryptRoomKind.SealedChamber => 80,
                CryptRoomKind.Entrance => 75,
                CryptRoomKind.Treasure => 70,
                CryptRoomKind.Secret => 65,
                _ => 40,
            };

            int found = 0;
            var wallSpots = CollectRoomWallBrazierSpots(map, r, secretDoorCells);
            for (int k = 0; k < wallSpots.Count && found < want; k++)
            {
                var (bx, bz, wallDx, wallDz) = wallSpots[k];
                var (wx, wz) = nav.CellToWorld(bx, bz);
                Vector3 inward = new Vector3(-wallDx, 0f, -wallDz);
                Vector3 pos = new Vector3(wx, CryptGameTuning.BrazierHeight, wz)
                    + new Vector3(wallDx, 0f, wallDz) * (0.5f - CryptGameTuning.BrazierWallOffset);

                // Keep braziers in the same room well separated.
                bool tooClose = false;
                for (int prev = 0; prev < candidates.Count; prev++)
                    if ((candidates[prev].Pos - pos).sqrMagnitude < 4.5f * 4.5f) { tooClose = true; break; }
                if (tooClose) continue;

                candidates.Add(new BrazierCandidate
                {
                    Pos = pos,
                    Normal = inward,
                    Priority = priority - found,
                    CoolFlame = r.Kind == CryptRoomKind.SealedChamber,
                    CellX = bx,
                    CellZ = bz,
                    Phase = ForestVisuals.Hash01(bx * 37 + bz * 71, map.Seed) * 6.28f,
                });
                found++;
            }
        }

        // Highest priority rooms get the capped Point light slots (strictly <= MaxBrazierLights).
        candidates.Sort((a, b) => b.Priority.CompareTo(a.Priority));

        var lightsRoot = new GameObject("Braseros");
        lightsRoot.transform.SetParent(root, false);

        int litCount = Math.Min(candidates.Count, CryptGameTuning.MaxBrazierLights);
        for (int i = 0; i < candidates.Count; i++)
        {
            var cand = candidates[i];
            bool getsLight = i < litCount;
            AddWallBrazierMesh(cand, getsLight, pal, m => bucket(cand.CellX, cand.CellZ, m));

            if (getsLight)
            {
                var lightGo = new GameObject($"BraseroLuz_{i}");
                lightGo.transform.SetParent(lightsRoot.transform, false);
                lightGo.transform.position = cand.Pos + Vector3.up * CryptGameTuning.BrazierLightOffsetY + cand.Normal * 0.10f;
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = cand.CoolFlame ? CryptGameTuning.SealedBrazierLightColor : CryptGameTuning.BrazierLightColor;
                light.range = CryptGameTuning.BrazierLightRange;
                light.intensity = CryptGameTuning.BrazierLightIntensity;
                light.shadows = LightShadows.None;
                build.BrazierLights.Add((light, cand.Phase));
            }
        }
    }

    static List<(int X, int Z, int WallDx, int WallDz)> CollectRoomWallBrazierSpots(
        CryptMap map, CryptRoom r, HashSet<(int X, int Z)> secretDoorCells)
    {
        var spots = new List<(int X, int Z, int WallDx, int WallDz)>();
        var nav = map.Nav;

        void TryAdd(int x, int z, int wdx, int wdz)
        {
            if (map.At(x, z) != CryptGround.Floor || !nav.Walkable(x, z)) return;
            int nx = x + wdx, nz = z + wdz;
            if (map.At(nx, nz) != CryptGround.Wall || secretDoorCells.Contains((nx, nz))) return;
            // Keep clear of doorways and stairs.
            for (int d = 0; d < Dir4.Length; d++)
            {
                var g = map.At(x + Dir4[d].dx, z + Dir4[d].dz);
                if (g == CryptGround.Door || g == CryptGround.Stairs) return;
            }
            spots.Add((x, z, wdx, wdz));
        }

        // Sample wall midpoints and quarter points first for balanced visual placement.
        int xm = r.CenterX, zm = r.CenterZ;
        TryAdd(xm, r.MaxZ, 0, 1);
        TryAdd(xm, r.MinZ, 0, -1);
        TryAdd(r.MaxX, zm, 1, 0);
        TryAdd(r.MinX, zm, -1, 0);
        TryAdd(r.MinX + 1, r.MaxZ, 0, 1);
        TryAdd(r.MaxX - 1, r.MaxZ, 0, 1);
        TryAdd(r.MinX + 1, r.MinZ, 0, -1);
        TryAdd(r.MaxX - 1, r.MinZ, 0, -1);
        TryAdd(r.MaxX, r.MinZ + 1, 1, 0);
        TryAdd(r.MinX, r.MaxZ - 1, -1, 0);
        return spots;
    }

    static void AddWallBrazierMesh(BrazierCandidate cand, bool lit, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        Vector3 wallPoint = cand.Pos - cand.Normal * CryptGameTuning.BrazierWallOffset;
        Vector3 right = Vector3.Cross(Vector3.up, cand.Normal).normalized;
        var ironMb = bucket(pal.Iron);

        // Wall mounting plate and angled support arm.
        ForestVisuals.AddBox(ironMb, wallPoint, right, cand.Normal, Vector3.up, 0.16f, 0.34f, 0.05f, 1f);
        ForestVisuals.AddBeam(ironMb, wallPoint - Vector3.up * 0.12f, cand.Pos - Vector3.up * 0.04f, 0.05f, 0.05f, 1f);
        ForestVisuals.AddBeam(ironMb, wallPoint + Vector3.up * 0.04f, cand.Pos + Vector3.up * 0.04f, 0.04f, 0.04f, 1f);

        // Iron fire bowl.
        float r = CryptGameTuning.BrazierBowlRadius;
        float h = CryptGameTuning.BrazierBowlHeight;
        ForestVisuals.AddTaperedPrism(ironMb, cand.Pos - Vector3.up * (h * 0.6f), r * 0.55f, r, h, 7, 0f);

        if (lit)
        {
            ForestVisuals.AddFacetedBlob(bucket(pal.Ember), cand.Pos + Vector3.up * (h * 0.38f), r * 0.72f, 0.08f, 6, 2, cand.Phase);
            var flameMat = cand.CoolFlame ? pal.SealedFlame : pal.Flame;
            ForestVisuals.AddCone(bucket(flameMat), cand.Pos + Vector3.up * (h * 0.42f),
                CryptGameTuning.BrazierFlameRadius, CryptGameTuning.BrazierFlameHeight, 5, cand.Phase);
        }
    }

    // ---------- Removable secret door wall blocks ----------

    static void BuildSecretDoorWalls(CryptMap map, Palette pal, Transform root, OwnedCryptResources owned, CryptVisualBuild build)
    {
        var nav = map.Nav;
        if (nav.SecretDoors.Count == 0) return;

        var secretsRoot = new GameObject("PuertasSecretas");
        secretsRoot.transform.SetParent(root, false);

        for (int i = 0; i < nav.SecretDoors.Count; i++)
        {
            var door = nav.SecretDoors[i];
            if (door.IsOpen || door.Cells.Count == 0)
            {
                build.SecretDoorVisuals[i] = null;
                continue;
            }

            int minX = int.MaxValue, maxX = int.MinValue, minZ = int.MaxValue, maxZ = int.MinValue;
            for (int c = 0; c < door.Cells.Count; c++)
            {
                var (x, z) = door.Cells[c];
                if (x < minX) minX = x; if (x > maxX) maxX = x;
                if (z < minZ) minZ = z; if (z > maxZ) maxZ = z;
            }

            var (wMinX, wMinZ) = nav.CellToWorld(minX, minZ);
            var (wMaxX, wMaxZ) = nav.CellToWorld(maxX, maxZ);
            float cx = (wMinX + wMaxX) * 0.5f;
            float cz = (wMinZ + wMaxZ) * 0.5f;
            float sx = (maxX - minX + 1) * nav.CellSize;
            float sz = (maxZ - minZ + 1) * nav.CellSize;
            float fullH = CryptGameTuning.WallHeight + CryptGameTuning.FloorSink + CryptGameTuning.CeilingOverlap;

            var hostRoom = map.RoomById(door.HostChamberId);
            var wallMat = WallMaterialFor(hostRoom, pal);

            var wallMb = new MeshBuilder();
            var trimMb = new MeshBuilder();
            var seamMb = new MeshBuilder();

            // Solid dressed-stone plug matching the room's walls.
            ForestVisuals.AddBox(wallMb, new Vector3(cx, fullH * 0.5f - CryptGameTuning.FloorSink, cz),
                Vector3.right, Vector3.forward, Vector3.up, sx, fullH, sz, CryptGameTuning.WallUvTile);

            // Subtle secret hint on the host-room wall face beside HintCell.
            var (hx, hz) = nav.CellToWorld(door.HintCell.X, door.HintCell.Z);
            Vector3 toHint = new Vector3(hx - cx, 0f, hz - cz);
            Vector3 faceDir = Mathf.Abs(toHint.x) >= Mathf.Abs(toHint.z)
                ? new Vector3(Mathf.Sign(toHint.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(toHint.z));
            if (faceDir.sqrMagnitude < 0.5f) faceDir = Vector3.forward;
            Vector3 tan = new Vector3(faceDir.z, 0f, -faceDir.x);

            float halfDepth = Mathf.Abs(faceDir.x) > 0.5f ? sx * 0.5f : sz * 0.5f;
            float faceSpan = Mathf.Abs(faceDir.x) > 0.5f ? sz : sx;
            Vector3 faceCenter = new Vector3(cx, 0f, cz) + faceDir * halfDepth;

            // Matching plinth and cornice on the host side so the hidden wall blends seamlessly.
            ForestVisuals.AddBox(trimMb, faceCenter + faceDir * (CryptGameTuning.WallPlinthDepth * 0.5f) + Vector3.up * (CryptGameTuning.WallPlinthHeight * 0.5f),
                tan, faceDir, Vector3.up, faceSpan, CryptGameTuning.WallPlinthHeight, CryptGameTuning.WallPlinthDepth, CryptGameTuning.WallUvTile);
            ForestVisuals.AddBox(trimMb, faceCenter + faceDir * (CryptGameTuning.WallCorniceDepth * 0.5f) + Vector3.up * (CryptGameTuning.WallHeight - CryptGameTuning.WallCorniceHeight * 0.5f),
                tan, faceDir, Vector3.up, faceSpan, CryptGameTuning.WallCorniceHeight, CryptGameTuning.WallCorniceDepth, CryptGameTuning.WallUvTile);

            // Subtle protruding trigger stone and hairline vertical seams that reward close inspection with a torch.
            Vector3 hintPos = faceCenter + faceDir * (CryptGameTuning.SecretHintProtrusion * 0.5f) + Vector3.up * CryptGameTuning.SecretHintY;
            ForestVisuals.AddBox(trimMb, hintPos, tan, faceDir, Vector3.up,
                CryptGameTuning.SecretHintWidth, CryptGameTuning.SecretHintHeight, CryptGameTuning.SecretHintProtrusion, CryptGameTuning.WallUvTile);

            foreach (float side in new[] { -1f, 1f })
                ForestVisuals.AddBox(seamMb, faceCenter + tan * (side * (faceSpan * 0.5f - 0.04f)) + faceDir * CryptGameTuning.SecretSeamInset + Vector3.up * (CryptGameTuning.WallHeight * 0.45f),
                    tan, faceDir, Vector3.up, 0.03f, CryptGameTuning.WallHeight * 0.85f, 0.02f, 1f);

            var doorGo = new GameObject($"PuertaSecreta_{i}");
            doorGo.transform.SetParent(secretsRoot.transform, false);

            var wallMesh = wallMb.Build($"MuroSecreto_{i}", flat: false);
            owned.Assets.Add(wallMesh);
            ForestVisuals.AttachMesh("Bloque", wallMesh, wallMat, ShadowCastingMode.Off, doorGo.transform);

            var trimMesh = trimMb.Build($"IndicioSecreto_{i}", flat: false);
            owned.Assets.Add(trimMesh);
            ForestVisuals.AttachMesh("Indicio", trimMesh, pal.WallTrim, ShadowCastingMode.Off, doorGo.transform);

            var seamMesh = seamMb.Build($"JuntaSecreta_{i}", flat: false);
            owned.Assets.Add(seamMesh);
            ForestVisuals.AttachMesh("Junta", seamMesh, pal.CrackDark, ShadowCastingMode.Off, doorGo.transform);

            build.SecretDoorVisuals[i] = doorGo;
        }
    }
}
