using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum CaveCell : byte { Rock, Floor, Water }

    public enum CaveBiome : byte { Bare, Fungus, Crystal, Moss, Rubble }

    public enum PassageKind { Tube, Canyon, Squeeze, Stream }

    public enum CaveLayout { Column, Serpent, Branching, Ring, Spiral, Cavern }

    public enum CaveGirth { Tight, Normal, Wide }

    public enum CaveSlope { Level, Descending, Ascending, Rolling }

    public enum CaveOre : byte { None, Copper, Iron, Coal }

    public enum CaveTheme { Ordinary, Mine }

    public enum CaveSpacing { Compact, Roomy, Sprawling }

    public enum SecretTrigger { PressRock, PushBoulder, StrikeWall }

    public enum SecretHintKind { ProtrudingRock, Draft, FungusTrail }

    public enum CaveFeatureKind
    {
        Alcove,
        Stalagmites,
        FallenRocks,
        Bones,
        Webs,
        DripPool,
        Ledge,
        NarrowBridge,
        TrapSpot,
        PuzzleSpot,
        SecretHint,
    }

    /// <summary>
    /// A chamber node in the cave graph with its centre, noisy radius, depth, and role flags.
    /// </summary>
    public sealed class CaveChamber
    {
        public int Id;
        public DungeonRoomKind Kind;
        public int PlanRoom; // index into DungeonPlan.Rooms, or -1 for generator-added nooks
        public int X;
        public int Z;
        public float Radius; // base radius in cells (already scaled by girth/layout/breakdown)
        public float Depth;  // elevation in metres relative to the mouth (negative is below)
        public bool Breakdown;
        public bool Giant;
        public bool DeadEnd;
        public bool OnSpine;
        public bool Secret;
        public int SecretIndex = -1;
    }

    /// <summary>
    /// A passage connecting two chambers along a smoothed centre line.
    /// </summary>
    public sealed class CavePassage
    {
        public int From;
        public int To;
        public bool OnSpine;
        public PassageKind Kind;
        public bool Closes;
        public bool DeliberatelyEmpty;
        public int PairedPassage = -1; // index into CaveMap.Passages of the sibling branch in a closing fork, or -1
        public int SqueezeStart;       // start index in CentreLine of the 1-cell squeeze run (0 when none)
        public int SqueezeLength;      // length in cells of the 1-cell squeeze run (0 when Kind != Squeeze)
        public int HalfWidth;          // carved half-width in cells (0 when unset)
        public readonly List<(int X, int Z)> CentreLine = new List<(int X, int Z)>();
    }

    /// <summary>
    /// A mineable ore vein running along rock wall cells adjacent to walkable floor.
    /// </summary>
    public sealed class CaveVein
    {
        public CaveOre Ore;
        public string ResourceId;
        public int Units;
        public readonly List<(int X, int Z)> Cells = new List<(int X, int Z)>();
        public readonly HashSet<(int X, int Z)> MinedCells = new HashSet<(int X, int Z)>();

        public bool IsCellMined(int x, int z) => MinedCells.Contains((x, z));
    }

    /// <summary>
    /// A point of interest, obstacle, or placement marker along a passage or inside a chamber.
    /// </summary>
    public sealed class CaveFeature
    {
        public CaveFeatureKind Kind;
        public SecretHintKind HintKind;
        public int X;
        public int Z;
        public int PassageIndex = -1;
        public int ChamberId = -1;
        public readonly List<(int X, int Z)> Cells = new List<(int X, int Z)>();
    }

    /// <summary>
    /// A sealed rock doorway hiding a secret chamber, with its trigger, hint cell, and open state.
    /// </summary>
    public sealed class CaveSecretDoor
    {
        public int ChamberId;
        public int HostChamberId;
        public SecretTrigger Trigger;
        public SecretHintKind HintKind;
        public (int X, int Z) HintCell;
        public bool IsOpen;
        public readonly List<(int X, int Z)> Cells = new List<(int X, int Z)>();
    }

    /// <summary>
    /// Grid and graph representation of a procedural cave generated from a DungeonPlan and seed.
    /// </summary>
    public sealed class CaveMap
    {
        public int Seed;
        public int Width;
        public int Height;
        public float CellSize = CaveTuning.CellSize;
        public CaveLayout Layout;
        public CaveGirth Girth;
        public CaveSlope Slope;
        public CaveTheme Theme;
        public CaveSpacing Spacing;
        public CaveCell[] Cells;
        public CaveBiome[] Biomes;
        public int[] ChamberGrid;
        public float[] Heights;
        public bool[] SeeOver;
        public readonly List<CaveChamber> Chambers = new List<CaveChamber>();
        public readonly List<CavePassage> Passages = new List<CavePassage>();
        public readonly List<CaveVein> Veins = new List<CaveVein>();
        public readonly List<CaveFeature> Features = new List<CaveFeature>();
        public readonly List<CaveSecretDoor> SecretDoors = new List<CaveSecretDoor>();
        public (int X, int Z) Entrance;
        public (int X, int Z) EntranceFacing;
        public int CoreChamberId;
        public bool HasStream;
        public bool Relief;
        public int Repairs;

        public bool InBounds(int x, int z) => x >= 0 && x < Width && z >= 0 && z < Height;

        public CaveCell Cell(int x, int z) => InBounds(x, z) ? Cells[z * Width + x] : CaveCell.Rock;

        public CaveBiome Biome(int x, int z) => InBounds(x, z) ? Biomes[z * Width + x] : CaveBiome.Bare;

        public bool Walkable(int x, int z) => Cell(x, z) != CaveCell.Rock;

        public bool BlocksSight(int x, int z)
        {
            if (!InBounds(x, z)) return true;
            int idx = z * Width + x;
            if (Cells[idx] != CaveCell.Rock) return false;
            return SeeOver == null || idx >= SeeOver.Length || !SeeOver[idx];
        }

        public int ChamberAt(int x, int z) => InBounds(x, z) ? ChamberGrid[z * Width + x] : -1;

        // Named HeightAt because CaveMap.Height already stores the grid row count.
        public float HeightAt(int x, int z) => InBounds(x, z) && Heights != null ? Heights[z * Width + x] : 0f;

        /// <summary>
        /// Opens a sealed secret doorway by turning its rock cells into Floor; returns false if already open.
        /// </summary>
        public bool OpenSecret(int doorIndex)
        {
            if (doorIndex < 0 || doorIndex >= SecretDoors.Count) return false;
            var door = SecretDoors[doorIndex];
            if (door.IsOpen) return false;
            door.IsOpen = true;
            for (int i = 0; i < door.Cells.Count; i++)
            {
                var (x, z) = door.Cells[i];
                if (InBounds(x, z))
                    Cells[z * Width + x] = CaveCell.Floor;
            }
            return true;
        }

        public (float X, float Z) CellToWorld(int x, int z) =>
            ((x - Entrance.X) * CellSize, (z - Entrance.Z) * CellSize);

        public (int X, int Z) WorldToCell(float wx, float wz) =>
            ((int)Math.Round(wx / CellSize, MidpointRounding.AwayFromZero) + Entrance.X,
             (int)Math.Round(wz / CellSize, MidpointRounding.AwayFromZero) + Entrance.Z);

        /// <summary>
        /// Returns the closest walkable cell within maxRadius cells (Euclidean), or null if none exists.
        /// </summary>
        public (int X, int Z)? NearestWalkable(int x, int z, int maxRadius)
        {
            if (maxRadius < 0) return null;
            if (Walkable(x, z)) return (x, z);

            int maxDistSq = maxRadius * maxRadius;
            int bestDistSq = int.MaxValue;
            (int X, int Z)? best = null;

            for (int dz = -maxRadius; dz <= maxRadius; dz++)
            {
                int nz = z + dz;
                if (nz < 0 || nz >= Height) continue;
                for (int dx = -maxRadius; dx <= maxRadius; dx++)
                {
                    int nx = x + dx;
                    if (nx < 0 || nx >= Width) continue;
                    int d2 = dx * dx + dz * dz;
                    if (d2 > maxDistSq || d2 >= bestDistSq) continue;
                    if (!Walkable(nx, nz)) continue;
                    bestDistSq = d2;
                    best = (nx, nz);
                }
            }
            return best;
        }

        /// <summary>
        /// Yields 4-connected neighbours inside the map (walkable only by default, for flood fills).
        /// </summary>
        public IEnumerable<(int X, int Z)> Neighbours(int x, int z, bool walkableOnly = true)
        {
            if (x > 0 && (!walkableOnly || Walkable(x - 1, z))) yield return (x - 1, z);
            if (x + 1 < Width && (!walkableOnly || Walkable(x + 1, z))) yield return (x + 1, z);
            if (z > 0 && (!walkableOnly || Walkable(x, z - 1))) yield return (x, z - 1);
            if (z + 1 < Height && (!walkableOnly || Walkable(x, z + 1))) yield return (x, z + 1);
        }

        /// <summary>
        /// Computes total 4-connected walkable distance in cells from the mouth to the Boss chamber along the main spine route.
        /// </summary>
        public int MainRouteWalkingDistanceToBoss()
        {
            var spine = new List<CaveChamber>();
            for (int i = 0; i < Chambers.Count; i++)
            {
                var c = Chambers[i];
                if (c.OnSpine && c.Kind != DungeonRoomKind.Core)
                    spine.Add(c);
            }
            if (spine.Count == 0) return 0;

            spine.Sort((a, b) => a.Id.CompareTo(b.Id));
            int bossPos = spine.FindIndex(c => c.Kind == DungeonRoomKind.Boss);
            if (bossPos < 0) bossPos = spine.Count - 1;

            int total = ShortestWalkableSteps(Entrance, (spine[0].X, spine[0].Z), spine[0].Id, spine[0].Id);
            for (int i = 0; i < bossPos; i++)
            {
                var a = spine[i];
                var b = spine[i + 1];
                int seg = ShortestWalkableSteps((a.X, a.Z), (b.X, b.Z), a.Id, b.Id);
                if (seg < 0) seg = ShortestWalkableSteps((a.X, a.Z), (b.X, b.Z), -1, -1);
                if (seg > 0) total += seg;
            }
            return total;
        }

        int ShortestWalkableSteps((int X, int Z) start, (int X, int Z) goal, int allowedChamberA, int allowedChamberB)
        {
            if (start == goal) return 0;
            if (!Walkable(start.X, start.Z) || !Walkable(goal.X, goal.Z)) return -1;

            var dist = new int[Width * Height];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;

            var queue = new Queue<(int X, int Z)>();
            dist[start.Z * Width + start.X] = 0;
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                int d0 = dist[cz * Width + cx];
                foreach (var (nx, nz) in Neighbours(cx, cz))
                {
                    int nIdx = nz * Width + nx;
                    if (dist[nIdx] >= 0) continue;
                    if (allowedChamberA >= 0)
                    {
                        int cid = ChamberGrid[nIdx];
                        if (cid >= 0 && cid != allowedChamberA && cid != allowedChamberB) continue;
                    }
                    dist[nIdx] = d0 + 1;
                    if (nx == goal.X && nz == goal.Z) return dist[nIdx];
                    queue.Enqueue((nx, nz));
                }
            }
            return -1;
        }

        /// <summary>
        /// Builds a small CaveMap from text rows (# rock, . floor, ~ water, optional E entrance); rows[z][x] maps to cell (x, z).
        /// </summary>
        public static CaveMap FromText(params string[] rows) => FromText((IReadOnlyList<string>)rows);

        /// <summary>
        /// Builds a small CaveMap from text rows (# rock, . floor, ~ water, optional E entrance); rows[z][x] maps to cell (x, z).
        /// </summary>
        public static CaveMap FromText(IReadOnlyList<string> rows, (int X, int Z)? entrance = null, float cellSize = CaveTuning.CellSize)
        {
            if (rows == null || rows.Count == 0) throw new ArgumentException("Rows must not be empty.", nameof(rows));
            int height = rows.Count;
            int width = 0;
            for (int z = 0; z < height; z++)
                if (rows[z] != null && rows[z].Length > width) width = rows[z].Length;
            if (width == 0) throw new ArgumentException("Rows must contain at least one column.", nameof(rows));

            var cells = new CaveCell[width * height];
            var biomes = new CaveBiome[width * height];
            var chambers = new int[width * height];
            var heights = new float[width * height];
            for (int i = 0; i < chambers.Length; i++) chambers[i] = -1;

            (int X, int Z)? markedEntrance = null;
            (int X, int Z)? firstWalkable = null;

            for (int z = 0; z < height; z++)
            {
                string row = rows[z] ?? string.Empty;
                for (int x = 0; x < width; x++)
                {
                    char ch = x < row.Length ? row[x] : '#';
                    CaveCell cell = ch switch
                    {
                        '.' or ' ' => CaveCell.Floor,
                        'E' => CaveCell.Floor,
                        '~' => CaveCell.Water,
                        _ => CaveCell.Rock,
                    };
                    cells[z * width + x] = cell;
                    if (ch == 'E' && markedEntrance == null) markedEntrance = (x, z);
                    if (cell != CaveCell.Rock && firstWalkable == null) firstWalkable = (x, z);
                }
            }

            return new CaveMap
            {
                Width = width,
                Height = height,
                CellSize = cellSize,
                Cells = cells,
                Biomes = biomes,
                ChamberGrid = chambers,
                Heights = heights,
                Entrance = entrance ?? markedEntrance ?? firstWalkable ?? (0, 0),
                EntranceFacing = (0, 1),
            };
        }
    }

    /// <summary>
    /// Balance and geometry constants for procedural cave generation.
    /// </summary>
    public static class CaveTuning
    {
        // Scale and map bounds
        public const float CellSize = 1f;
        public const int InitialWidth = 80;
        public const int HeightPerSpineChamber = 30;
        public const int MaxMapSide = 600;
        public const int RockMargin = 3;
        public const int WidenStep = 16;
        public const int MouthHalfWidth = 1; // 3 cells wide at the south mouth

        // Layout archetype weights
        public const double LayoutColumnWeight = 15.0;
        public const double LayoutSerpentWeight = 22.0;
        public const double LayoutBranchingWeight = 20.0;
        public const double LayoutRingWeight = 13.0;
        public const double LayoutSpiralWeight = 15.0;
        public const double LayoutCavernWeight = 15.0;

        // Layout geometry
        public const float SerpentSwingAngleRadians = 1.00f;   // ~57 degrees from north
        public const float SerpentSwingJitterRadians = 0.25f;
        public const int SerpentMinEdgeGap = 10;
        public const int SerpentMaxEdgeGap = 17;
        public const int BranchingMinEdgeGap = 4;
        public const int BranchingMaxEdgeGap = 8;
        public const float BranchingMaxTurnRadians = 0.95f;
        public const float BranchingMaxHeadingRadians = 1.40f;
        public const double BranchingGalleryChance = 0.85;
        public const int BranchingMinGalleryLength = 1;
        public const int BranchingMaxGalleryLength = 3;
        public const int RingClosingMinGap = 12;
        public const float RingMinRadius = 20f;
        public const float RingInsideBossMinRadius = 38f;
        public const float SpiralStepAngleRadians = 1.12f;     // ~64 degrees per step
        public const float SpiralAngleJitterRadians = 0.12f;
        public const float SpiralLapClearance = 10f;
        public const float CavernRadiusFactor = 1.6f;
        public const int CavernMinSpineEdgeGap = 4;
        public const int CavernMaxSpineEdgeGap = 7;
        public const int CavernMinChamberClearance = 3;
        public const int CavernTubeHalfWidth = 2;

        // Width profile (girth)
        public const double GirthTightWeight = 25.0;
        public const double GirthNormalWeight = 50.0;
        public const double GirthWideWeight = 25.0;
        public const float TightRadiusFactor = 0.8f;
        public const float WideRadiusFactor = 1.3f;
        public const int TightTubeHalfWidth = 1;
        public const int TubeHalfWidth = 1;
        public const int WideTubeMinHalfWidth = 2;
        public const int WideTubeMaxHalfWidth = 3;

        // Slope and depth
        public const double SlopeLevelWeight = 20.0;
        public const double SlopeDescendingWeight = 40.0;
        public const double SlopeAscendingWeight = 15.0;
        public const double SlopeRollingWeight = 25.0;
        public const float LevelMaxDeviation = 1.0f;
        public const float DescendingMinStep = 2.0f;
        public const float DescendingMaxStep = 5.0f;
        public const float AscendingMinStep = 1.0f;
        public const float AscendingMaxStep = 3.0f;
        public const float RollingMaxStep = 3.0f;
        public const float SideDepthJitter = 1.5f;
        public const float MaxSlope = 0.6f;                    // max height delta per 4-neighbour step in metres
        public const float SafeDesignSlope = 0.52f;
        public const int HeightSmoothIterations = 48;
        public const int HeightConstraintIterations = 256;

        // Graph generation probabilities and limits
        public const double ExtraNookChance = 0.35;
        public const double ExtraLoopChance = 0.50;
        public const double ClosingForkChance = 0.25;
        public const int MaxClosingForks = 2;
        public const double RoomBreakdownChance = 0.30;

        // Spine and side chamber placement
        public const int MaxPlacementAttempts = 24;
        public const float MaxStepTurnRadians = 0.7853982f;        // 45 degrees
        public const float MaxHeadingFromNorthRadians = 1.0471976f; // 60 degrees
        public const float BossToCoreMaxAngleRadians = 0.5235988f;  // 30 degrees
        public const int MinSpineEdgeGap = 7;
        public const int MaxSpineEdgeGap = 13;
        public const int MinChamberClearance = 4;
        public const int CoreExtraClearance = 8;
        public const int SideMinOffset = 6;
        public const int SideMaxOffset = 12;
        public const float SideAngleJitterRadians = 0.45f;
        public const int LoopSideClearance = 6;

        // Chamber radii and shapes
        public const float EntranceRadius = 4f;
        public const float CombatMinRadius = 6f;
        public const float CombatMaxRadius = 9f;
        public const int CombatMinClearSquare = 4; // guarantees >= 4 cells free around Combat centre in every direction
        public const float BossRadius = 10f;
        public const float CoreRadius = 5f;
        public const float SideMinRadius = 3f;
        public const float SideMaxRadius = 4f;
        public const int GalleryMinCount = 2;
        public const int GalleryMaxCount = 4;
        public const float GalleryMinRadius = 3f;
        public const float GalleryMaxRadius = 5f;
        public const float ChamberNoiseAmplitude = 0.35f;
        public const float BreakdownRadiusMultiplier = 1.25f;
        public const int BreakdownMinBoulders = 2;
        public const int BreakdownMaxBoulders = 5;
        public const float BoulderMinRadiusRatio = 0.45f;
        public const float BoulderMaxRadiusRatio = 0.80f;

        // Giant caverns and large combat chambers
        public const double GiantCavernChance = 0.20;
        public const float GiantMinRadius = 30f;
        public const float GiantMaxRadius = 45f;
        public const int GiantMinPillars = 6;
        public const int GiantMaxPillars = 12;
        public const int GiantPillarMinRadius = 1;
        public const int GiantPillarMaxRadius = 3;
        public const int GiantMinStalagmites = 2;
        public const int GiantMaxStalagmites = 4;
        public const double GiantLakeChance = 0.40;
        public const int GiantLakeMinRadius = 5;
        public const int GiantLakeMaxRadius = 9;
        public const double LargeCombatChance = 0.15;
        public const float LargeCombatRadiusFactor = 1.8f;

        // Pillars and entrance screens in combat and boss chambers
        public const int CombatMinPillars = 1;
        public const int CombatMaxPillars = 3;
        public const int CombatPillarRadius = 1;
        public const int BossMinPillars = 2;
        public const int BossMaxPillars = 4;
        public const double EntranceScreenChance = 0.60;

        // Passages and smoothed polyline carving
        public const double PassageTubeWeight = 40.0;
        public const double PassageCanyonWeight = 35.0;
        public const double PassageSqueezeWeight = 10.0;
        public const double PassageStreamWeight = 15.0;
        public const double TightTubeWeight = 15.0;
        public const double TightCanyonWeight = 45.0;
        public const double TightSqueezeWeight = 25.0;
        public const double WideTubeWeight = 48.0;
        public const double WideCanyonWeight = 35.0;
        public const double WideSqueezeWeight = 2.0;
        public const int SqueezeMaxLength = 5;
        public const int CanyonWidth = 2;
        public const double StreamContinueChance = 0.35;
        public const double WidePassageChance = 0.15;
        public const int WidePassageMinHalfWidth = 3;
        public const int WidePassageMaxHalfWidth = 5;
        public const float PolylineSegmentSpan = 7.0f;
        public const float PolylineMaxWobble = 3.0f;
        public const int PolylineChaikinRounds = 2;

        // Cellular automaton organic smoothing
        public const int CaveSmoothingPasses = 2;
        public const int SmoothBirthNeighbours = 5;
        public const int SmoothSurviveMinNeighbours = 3;

        // Water
        public const double StreamChance = 0.70;
        public const double PoolChance = 0.25;
        public const int StreamEndPoolMinRadius = 2;
        public const int StreamEndPoolMaxRadius = 3;
        public const int EdgePoolMinRadius = 1;
        public const int EdgePoolMaxRadius = 2;

        // Biomes in patches
        public const int BiomePatchMinCells = 6;
        public const int BiomePatchMaxCells = 25;
        public const double BiomeMaxChamberShare = 0.55; // safely below the 0.60 test threshold
        public const int MossFromMouth = 15;
        public const int MossMinPatches = 1;
        public const int MossMaxPatches = 3;
        public const int FungusNearWaterRadius = 3;
        public const int FungusWaterMaxPatches = 4;
        public const double FungusDeadEndChance = 0.55;
        public const int RubbleMinPatches = 2;
        public const int RubbleMaxPatches = 4;
        public const int CrystalMaxChambers = 2;
        public const int CrystalPatchesPerChamber = 2;

        // Theme and ore veins
        public const double MineChance = 0.20;
        public const int OrdinaryMinVeins = 0;
        public const int OrdinaryMaxVeins = 3;
        public const int MineMinVeins = 6;
        public const int MineMaxVeins = 12;
        public const int MineMinExtraGalleries = 2;
        public const double MineDominantOreShare = 0.70;
        public const double OreCopperWeight = 45.0;
        public const double OreCoalWeight = 35.0;
        public const double OreIronWeight = 20.0;
        public const double IronDepthBonusWeight = 30.0;
        public const int VeinMinLength = 3;
        public const int VeinMaxLength = 7;
        public const int VeinMinUnitsPerCell = 1;
        public const int VeinMaxUnitsPerCell = 3;
        public const int MaxVeinsPerChamber = 3;
        public const int VeinMinGap = 6;

        // Spacing between main-route chambers
        public const double SpacingCompactWeight = 25.0;
        public const double SpacingRoomyWeight = 50.0;
        public const double SpacingSprawlingWeight = 25.0;
        public const int CompactMinEdgeGap = 6;
        public const int CompactMaxEdgeGap = 14;
        public const int RoomyMinEdgeGap = 12;
        public const int RoomyMaxEdgeGap = 28;
        public const int SprawlingMinEdgeGap = 25;
        public const int SprawlingMaxEdgeGap = 60;
        public const int LongPassageCells = 40;
        public const double LongPassageChance = 0.06;
        public const float SprawlingPolylineMaxWobble = 7.0f;

        // Side pockets on long passages
        public const int SidePocketMinPassageCells = 30;
        public const double SidePocketChance = 0.60;
        public const int SidePocketMinRadius = 2;
        public const int SidePocketMaxRadius = 3;
        public const int SidePocketMinStem = 3;
        public const int SidePocketMaxStem = 5;

        // Features along passages and inside large chambers
        public const int FeatureEveryCells = 12;
        public const int FeatureStepMin = 8;
        public const int FeatureStepMax = 16;
        public const int MinLongFeaturePassageCells = 24;
        public const double EmptyPassageChance = 0.10;
        public const int ChamberFeatureMinCells = 60;
        public const int ChamberMinFeatures = 1;
        public const int ChamberMaxFeatures = 3;
        public const int AlcoveMinRadius = 2;
        public const int AlcoveMaxRadius = 3;
        public const int StalagmiteMinCells = 2;
        public const int StalagmiteMaxCells = 5;
        public const int FallenRocksMinLength = 1;
        public const int FallenRocksMaxLength = 2;
        public const int DripPoolMinCells = 1;
        public const int DripPoolMaxCells = 3;
        public const int NarrowBridgeMinLength = 2;
        public const int NarrowBridgeMaxLength = 4;
        public const double BridgePoolChance = 0.15;
        public const float LedgeMinHeightDelta = 0.32f;
        public const double FeatureFarMouthDistance = 60.0;
        public const double FeatureDeadEndBonus = 2.0;
        public const double FeatureFarBonesWebsBonus = 1.8;
        public const double FeatureNearWaterDripMultiplier = 3.0;
        public const int DripPoolNearWaterRadius = 5;

        // Base weights indexed by CaveFeatureKind (Alcove..PuzzleSpot)
        public static readonly double[] FeatureBaseWeights =
        {
            15.0, // Alcove
            13.0, // Stalagmites
            13.0, // FallenRocks
            10.0, // Bones
            10.0, // Webs
            15.0, // DripPool
            10.0, // Ledge
            14.0, // NarrowBridge
            10.0, // TrapSpot
            10.0, // PuzzleSpot
        };

        // Secret chambers, sealed doorways, and hints
        public const int SecretMinRadius = 3;
        public const int SecretMaxRadius = 4;
        public const int SecretMinGap = 5;
        public const int SecretMaxGap = 9;
        public const int SecretDoorMinCells = 1;
        public const int SecretDoorMaxCells = 2;
        public const int SecretChamberRockGap = 2;
        public const int SecretHintMaxDistance = 2;
        public const int SecretFungusTrailLength = 3;
        public const int SecretMaxPlacementAttempts = 64;

        // Final connectivity and Boss-isolation repair pass
        public const int MaxFinalConnectivityRepairRounds = 64;
        public const int FinalHeightSmoothIterations = 24;
        public const float FinalSlopeSafetyFactor = 0.96f;
        public const int CoreSealExtraPadding = 4;
        public const int BossCorePassageSealRadius = 4;
        public const int PocketStemCoreAvoidance = 2;
    }

    /// <summary>
    /// Pure procedural cave generator turning a DungeonPlan and seed into a deterministic CaveMap.
    /// </summary>
    public static class CaveGenerator
    {
        sealed class PlannedEdge
        {
            public int From;
            public int To;
            public bool IsSpine;
            public bool IsLoop;
            public (int X, int Z)? Waypoint;
            public PassageKind Kind;
            public bool Closes;
            public int PairedEdge = -1;
        }

        static readonly (int dx, int dz)[] CardDirs = { (1, 0), (-1, 0), (0, 1), (0, -1) };
        static readonly (int dx, int dz)[] Dir8 =
        {
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1),
        };

        // A layout that cannot be made valid (the final pass throws) is drawn again from the same seed with a different
        // placement stream: same kind of cave, other positions. Deterministic; the last failure is rethrown.
        public const int MaxGenerationAttempts = 12;

        public static CaveMap Generate(DungeonPlan plan, int seed)
        {
            for (int attempt = 0; ; attempt++)
            {
                try { return GenerateOnce(plan, seed, attempt); }
                catch (InvalidOperationException) when (attempt + 1 < MaxGenerationAttempts) { }
            }
        }

        static CaveMap GenerateOnce(DungeonPlan plan, int seed, int attempt)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (plan.Rooms == null || plan.Rooms.Count < 3)
                throw new ArgumentException("DungeonPlan must contain at least Entrance, Boss, and Core.", nameof(plan));

            var rng = new Random(seed);
            var layout = RollLayout(rng);
            var girth = RollGirth(rng);
            var slope = RollSlope(rng);
            var spacing = RollSpacing(rng);
            var theme = rng.NextDouble() < CaveTuning.MineChance ? CaveTheme.Mine : CaveTheme.Ordinary;
            if (attempt > 0) rng = new Random(unchecked(seed * 31 + attempt * 7919));

            var chambers = new List<CaveChamber>();
            var chamberNoises = new List<(double P1, double P2, double P3)>();
            var edges = new List<PlannedEdge>();

            var spineIndices = CollectSpineRoomIndices(plan);
            int width = CaveTuning.InitialWidth;
            int height = Math.Min(CaveTuning.MaxMapSide, Math.Max(CaveTuning.InitialWidth, spineIndices.Count * CaveTuning.HeightPerSpineChamber));

            // (a) Place the main spine route according to the chosen layout archetype and spacing.
            var spineChamberIds = PlaceSpine(plan, spineIndices, layout, girth, spacing, chambers, chamberNoises, edges, ref width, ref height, rng);
            int coreId = spineChamberIds[spineChamberIds.Count - 1];
            int bossId = spineChamberIds[spineChamberIds.Count - 2];

            // (b) Dead-end side chambers, Branching/Mine galleries, and optional loops.
            var mineTipIds = new List<int>();
            PlaceSideChambers(plan, spineIndices, spineChamberIds, layout, girth, theme, chambers, chamberNoises, edges, mineTipIds, ref width, ref height, rng);
            AddTrueLoops(spineChamberIds, layout, spacing, coreId, chambers, edges, ref width, ref height, rng);

            // (c) Closing forks on dead-end branches paired with the outgoing spine passage.
            MarkClosingForks(chambers, edges, rng);

            // Shift and expand bounds cleanly around all chambers and waypoints before rasterizing.
            FitBounds(chambers, edges, ref width, ref height);

            var map = AllocateMap(seed, width, height, layout, girth, slope, spacing, theme, chambers, coreId);

            // (d) Carve noisy chamber blobs and the south daylight mouth.
            for (int i = 0; i < map.Chambers.Count; i++)
                CarveChamber(map, map.Chambers[i], chamberNoises[i]);

            CarveMouth(map, map.Chambers[0]);

            // (e) Assign passage kinds and carve smoothed polyline passages.
            bool hasStream = rng.NextDouble() < CaveTuning.StreamChance;
            map.HasStream = hasStream;
            AssignPassageKinds(edges, bossId, layout, girth, hasStream, rng);

            var squeezeWallProtected = new bool[width * height];
            var centreProtected = new bool[width * height];
            MarkChamberCentresAndMouthProtected(map, map.Chambers, centreProtected);

            int tubeHalfWidth = RollTubeHalfWidth(layout, girth, rng);
            var streamEdgeIndices = new List<int>();
            for (int i = 0; i < edges.Count; i++)
            {
                var passage = CarvePassage(map, edges[i], map.Chambers, coreId, tubeHalfWidth, spacing == CaveSpacing.Sprawling, centreProtected, squeezeWallProtected, rng);
                map.Passages.Add(passage);
                if (passage.Kind == PassageKind.Stream)
                    streamEdgeIndices.Add(i);
            }

            // (e2) Dead-end side pockets hanging off the middle of long passages.
            var pocketParents = PlaceLongRunSidePockets(map, coreId, chamberNoises, centreProtected, squeezeWallProtected, rng);

            // (f) Cellular-automaton smoothing, Combat clear squares, and Breakdown boulders.
            ApplySmoothing(map, coreId, centreProtected, squeezeWallProtected);

            var protectedPassageAndCentres = BuildProtectedPassageAndCentreSet(map);
            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var ch = map.Chambers[i];
                if (ch.Kind == DungeonRoomKind.Combat)
                    EnsureCombatClearCore(map, ch);
                if (ch.Breakdown)
                    PlaceBreakdownBoulders(map, ch, centreProtected, rng);
                if (ch.Giant)
                    PlaceGiantPillars(map, ch, centreProtected, rng);
                else if (ch.Kind == DungeonRoomKind.Combat || ch.Kind == DungeonRoomKind.Boss)
                    PlaceCombatPillars(map, ch, protectedPassageAndCentres, rng);
            }
            PlaceEntranceScreens(map, protectedPassageAndCentres, rng);

            // (g) Water: single continuous stream + optional chamber edge pools.
            if (hasStream && streamEdgeIndices.Count > 0)
                CarveStream(map, streamEdgeIndices, centreProtected, rng);
            CarveEdgePools(map, map.Chambers, centreProtected, rng);

            // (g2) Plan feature slots along passages and large chambers; place terrain-modifying features before height & final connectivity checks.
            var stalagmiteCells = new HashSet<int>();
            var deferredFeatures = PlanAndPlaceTerrainFeatures(map, coreId, tubeHalfWidth, centreProtected, stalagmiteCells, rng);

            // (h) Chamber depths and per-cell heights constrained by MaxSlope.
            AssignDepthsAndHeights(map, spineChamberIds, bossId, slope, pocketParents, rng);

            // (i) Place height-dependent (Ledge) and surface/marker features after heights are finalized.
            PlaceDeferredFeatures(map, deferredFeatures, rng);

            // (j) Ragged biome patches (6-25 cells) and ore veins.
            AssignBiomes(map, map.Chambers, rng);
            PlaceVeins(map, spineChamberIds, mineTipIds, coreId, stalagmiteCells, rng);

            // (j2) Secret chambers sealed behind rock doorways, placed after everything else so nothing depends on them.
            PlaceSecretChambers(map, plan, rng);

            // (k) Single final connectivity & Boss-Core isolation pass after all carving/blocking steps and before crop.
            EnforceFinalConnectivityAndBossRule(map, bossId, coreId);
            // A later step (a boulder, a seal, a repair) may have closed the cell a feature stood on: data follows the cells.
            map.Features.RemoveAll(f => f.Kind != CaveFeatureKind.Stalagmites && !map.Walkable(f.X, f.Z));

            // (l) Crop to non-rock bounding box + RockMargin while keeping Entrance on the south edge.
            CropMap(map);

            return map;
        }

        static CaveSpacing RollSpacing(Random rng)
        {
            double total = CaveTuning.SpacingCompactWeight + CaveTuning.SpacingRoomyWeight + CaveTuning.SpacingSprawlingWeight;
            double roll = rng.NextDouble() * total;
            if ((roll -= CaveTuning.SpacingCompactWeight) < 0) return CaveSpacing.Compact;
            if ((roll -= CaveTuning.SpacingRoomyWeight) < 0) return CaveSpacing.Roomy;
            return CaveSpacing.Sprawling;
        }

        static CaveLayout RollLayout(Random rng)
        {
            double total = CaveTuning.LayoutColumnWeight + CaveTuning.LayoutSerpentWeight + CaveTuning.LayoutBranchingWeight
                         + CaveTuning.LayoutRingWeight + CaveTuning.LayoutSpiralWeight + CaveTuning.LayoutCavernWeight;
            double roll = rng.NextDouble() * total;
            if ((roll -= CaveTuning.LayoutColumnWeight) < 0) return CaveLayout.Column;
            if ((roll -= CaveTuning.LayoutSerpentWeight) < 0) return CaveLayout.Serpent;
            if ((roll -= CaveTuning.LayoutBranchingWeight) < 0) return CaveLayout.Branching;
            if ((roll -= CaveTuning.LayoutRingWeight) < 0) return CaveLayout.Ring;
            if ((roll -= CaveTuning.LayoutSpiralWeight) < 0) return CaveLayout.Spiral;
            return CaveLayout.Cavern;
        }

        static CaveGirth RollGirth(Random rng)
        {
            double total = CaveTuning.GirthTightWeight + CaveTuning.GirthNormalWeight + CaveTuning.GirthWideWeight;
            double roll = rng.NextDouble() * total;
            if ((roll -= CaveTuning.GirthTightWeight) < 0) return CaveGirth.Tight;
            if ((roll -= CaveTuning.GirthNormalWeight) < 0) return CaveGirth.Normal;
            return CaveGirth.Wide;
        }

        static CaveSlope RollSlope(Random rng)
        {
            double total = CaveTuning.SlopeLevelWeight + CaveTuning.SlopeDescendingWeight
                         + CaveTuning.SlopeAscendingWeight + CaveTuning.SlopeRollingWeight;
            double roll = rng.NextDouble() * total;
            if ((roll -= CaveTuning.SlopeLevelWeight) < 0) return CaveSlope.Level;
            if ((roll -= CaveTuning.SlopeDescendingWeight) < 0) return CaveSlope.Descending;
            if ((roll -= CaveTuning.SlopeAscendingWeight) < 0) return CaveSlope.Ascending;
            return CaveSlope.Rolling;
        }

        static int RollTubeHalfWidth(CaveLayout layout, CaveGirth girth, Random rng)
        {
            int hw = girth == CaveGirth.Wide
                ? rng.Next(CaveTuning.WideTubeMinHalfWidth, CaveTuning.WideTubeMaxHalfWidth + 1)
                : (girth == CaveGirth.Tight ? CaveTuning.TightTubeHalfWidth : CaveTuning.TubeHalfWidth);
            if (layout == CaveLayout.Cavern && hw < CaveTuning.CavernTubeHalfWidth)
                hw = CaveTuning.CavernTubeHalfWidth;
            return hw;
        }

        static float GirthFactor(CaveGirth girth)
        {
            switch (girth)
            {
                case CaveGirth.Tight: return CaveTuning.TightRadiusFactor;
                case CaveGirth.Wide: return CaveTuning.WideRadiusFactor;
                default: return 1.0f;
            }
        }

        static float LayoutRadiusFactor(CaveLayout layout) =>
            layout == CaveLayout.Cavern ? CaveTuning.CavernRadiusFactor : 1.0f;

        static List<int> CollectSpineRoomIndices(DungeonPlan plan)
        {
            var indices = new List<int>();
            for (int i = 0; i < plan.Rooms.Count; i++)
            {
                var kind = plan.Rooms[i].Kind;
                if (kind == DungeonRoomKind.Entrance || kind == DungeonRoomKind.Combat
                    || kind == DungeonRoomKind.Boss || kind == DungeonRoomKind.Core)
                {
                    indices.Add(i);
                }
            }
            return indices;
        }

        static float BaseRadiusFor(DungeonRoom room, CaveGirth girth, CaveLayout layout, Random rng, out bool breakdown)
        {
            breakdown = false;
            float baseR;
            switch (room.Kind)
            {
                case DungeonRoomKind.Entrance:
                    baseR = CaveTuning.EntranceRadius;
                    break;
                case DungeonRoomKind.Boss:
                    baseR = CaveTuning.BossRadius;
                    break;
                case DungeonRoomKind.Core:
                    baseR = CaveTuning.CoreRadius;
                    break;
                case DungeonRoomKind.Combat:
                {
                    int span = Math.Max(1, DungeonTuning.MaxEnemies - DungeonTuning.MinEnemies);
                    double t = Math.Clamp((room.Enemies.Count - DungeonTuning.MinEnemies) / (double)span, 0.0, 1.0);
                    baseR = CaveTuning.CombatMinRadius + (float)(t * (CaveTuning.CombatMaxRadius - CaveTuning.CombatMinRadius));
                    if (rng.NextDouble() < CaveTuning.RoomBreakdownChance)
                    {
                        breakdown = true;
                        baseR *= CaveTuning.BreakdownRadiusMultiplier;
                    }
                    if (rng.NextDouble() < CaveTuning.LargeCombatChance)
                        baseR *= CaveTuning.LargeCombatRadiusFactor;
                    break;
                }
                default:
                    baseR = rng.Next((int)CaveTuning.SideMinRadius, (int)CaveTuning.SideMaxRadius + 1);
                    break;
            }
            return baseR * GirthFactor(girth) * LayoutRadiusFactor(layout);
        }

        static float MaxNoisyRadius(float radius) => radius * (1f + CaveTuning.ChamberNoiseAmplitude);

        static float EffectiveFootprintRadius(float radius, DungeonRoomKind kind)
        {
            float noisy = MaxNoisyRadius(radius);
            if (kind == DungeonRoomKind.Combat)
            {
                float combatMin = CaveTuning.CombatMinClearSquare * 1.45f;
                if (noisy < combatMin) return combatMin;
            }
            return noisy;
        }

        static (double P1, double P2, double P3) RollChamberNoise(Random rng) =>
            (rng.NextDouble() * Math.PI * 2.0, rng.NextDouble() * Math.PI * 2.0, rng.NextDouble() * Math.PI * 2.0);

        static (double P1, double P2, double P3) RotateChamberNoise((double P1, double P2, double P3) noise, double rotRadians) =>
            (noise.P1 - 2.0 * rotRadians, noise.P2 - 3.0 * rotRadians, noise.P3 - 5.0 * rotRadians);

        static float LocalChamberRadius(float radius, DungeonRoomKind kind, (double P1, double P2, double P3) noise, float dx, float dz)
        {
            double angle = Math.Atan2(dz, dx);
            double n = 0.50 * Math.Sin(2.0 * angle + noise.P1)
                     + 0.30 * Math.Sin(3.0 * angle + noise.P2)
                     + 0.20 * Math.Sin(5.0 * angle + noise.P3);
            float r = (float)(radius * (1.0 + CaveTuning.ChamberNoiseAmplitude * n));
            if (kind == DungeonRoomKind.Combat)
            {
                double adx = Math.Abs(dx);
                double adz = Math.Abs(dz);
                double maxComp = Math.Max(adx, adz);
                double len = Math.Sqrt(dx * dx + dz * dz);
                if (maxComp > 1e-5 && len > 1e-5)
                {
                    float boxR = (float)(CaveTuning.CombatMinClearSquare * (len / maxComp));
                    if (r < boxR) r = boxR;
                }
            }
            return r;
        }

        static void SpacingGapBounds(CaveSpacing spacing, bool isCore, out int minGap, out int maxGap)
        {
            switch (spacing)
            {
                case CaveSpacing.Compact:
                    minGap = isCore ? Math.Max(CaveTuning.CompactMinEdgeGap, CaveTuning.CoreExtraClearance) : CaveTuning.CompactMinEdgeGap;
                    maxGap = CaveTuning.CompactMaxEdgeGap;
                    break;
                case CaveSpacing.Roomy:
                    minGap = CaveTuning.RoomyMinEdgeGap;
                    maxGap = CaveTuning.RoomyMaxEdgeGap;
                    break;
                default:
                    minGap = CaveTuning.SprawlingMinEdgeGap;
                    maxGap = CaveTuning.SprawlingMaxEdgeGap;
                    break;
            }
        }

        static int RollSpacingGap(CaveSpacing spacing, bool isCore, bool allowRareLong, Random rng, out bool isRareLong)
        {
            if (spacing == CaveSpacing.Sprawling)
            {
                isRareLong = false;
                return rng.Next(CaveTuning.SprawlingMinEdgeGap, CaveTuning.SprawlingMaxEdgeGap + 1);
            }

            if (allowRareLong && rng.NextDouble() < CaveTuning.LongPassageChance)
            {
                isRareLong = true;
                return rng.Next(CaveTuning.LongPassageCells + 4, CaveTuning.SprawlingMaxEdgeGap + 1);
            }

            isRareLong = false;
            SpacingGapBounds(spacing, isCore, out int minG, out int maxG);
            return rng.Next(minG, maxG + 1);
        }

        static List<int> PlaceSpine(
            DungeonPlan plan,
            List<int> spineRoomIndices,
            CaveLayout layout,
            CaveGirth girth,
            CaveSpacing spacing,
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            List<PlannedEdge> edges,
            ref int width,
            ref int height,
            Random rng)
        {
            var spineIds = new List<int>(spineRoomIndices.Count);
            var firstRoom = plan.Rooms[spineRoomIndices[0]];
            float firstR = BaseRadiusFor(firstRoom, girth, layout, rng, out bool firstBreakdown);
            var firstNoise = RollChamberNoise(rng);

            chambers.Add(new CaveChamber
            {
                Id = 0,
                Kind = firstRoom.Kind,
                PlanRoom = spineRoomIndices[0],
                X = width / 2,
                Z = CaveTuning.RockMargin + (int)Math.Ceiling(EffectiveFootprintRadius(firstR, firstRoom.Kind)),
                Radius = firstR,
                Breakdown = firstBreakdown,
                OnSpine = true,
            });
            chamberNoises.Add(firstNoise);
            spineIds.Add(0);

            if (layout == CaveLayout.Ring)
            {
                PlaceRingSpine(plan, spineRoomIndices, girth, layout, spacing, chambers, chamberNoises, edges, spineIds, rng);
                return spineIds;
            }
            if (layout == CaveLayout.Spiral)
            {
                PlaceSpiralSpine(plan, spineRoomIndices, girth, layout, spacing, chambers, chamberNoises, edges, spineIds, rng);
                return spineIds;
            }

            float heading = 0f;
            int swingSign = rng.Next(2) == 0 ? 1 : -1;
            int swingPeriod = rng.Next(2, 4);
            int minX = chambers[0].X, maxX = chambers[0].X;
            int minZ = chambers[0].Z, maxZ = chambers[0].Z;

            var steps = BuildSpineSteps(plan, spineRoomIndices, rng);
            int giantStepIdx = PickGiantSpineStep(steps, layout, rng);
            for (int stepIdx = 0; stepIdx < steps.Count; stepIdx++)
            {
                var (kind, roomIdx) = steps[stepIdx];
                bool isGiant = stepIdx == giantStepIdx;
                bool breakdown = false;
                float r = isGiant
                    ? CaveTuning.GiantMinRadius + (float)rng.NextDouble() * (CaveTuning.GiantMaxRadius - CaveTuning.GiantMinRadius)
                    : (roomIdx < 0
                        ? (CaveTuning.GalleryMinRadius + (float)rng.NextDouble() * (CaveTuning.GalleryMaxRadius - CaveTuning.GalleryMinRadius)) * GirthFactor(girth)
                        : BaseRadiusFor(plan.Rooms[roomIdx], girth, layout, rng, out breakdown));
                var curNoise = RollChamberNoise(rng);
                bool isCore = kind == DungeonRoomKind.Core;
                var prev = chambers[spineIds[spineIds.Count - 1]];
                var prevNoise = chamberNoises[prev.Id];

                int gap = RollSpacingGap(spacing, isCore, allowRareLong: true, rng, out bool isRareLong);
                SpacingGapBounds(spacing, isCore, out int minAllowedGap, out int maxAllowedGap);
                if (isRareLong)
                {
                    minAllowedGap = CaveTuning.LongPassageCells + 4;
                    maxAllowedGap = CaveTuning.SprawlingMaxEdgeGap;
                }
                int clearance = isCore ? CaveTuning.CoreExtraClearance : SpineClearance(layout);

                float targetHeading = heading;
                if (layout == CaveLayout.Serpent && !isCore)
                {
                    int chainPos = spineIds.Count;
                    if (chainPos > 1 && (chainPos - 1) % swingPeriod == 0) swingSign = -swingSign;
                    targetHeading = swingSign * CaveTuning.SerpentSwingAngleRadians;
                }

                // Keep tall Sprawling routes inside MaxMapSide by bending sideways before hitting the Z cap.
                bool bendSideways = !isCore && (maxZ - minZ) > CaveTuning.MaxMapSide - 120;
                float sideDir = (prev.X - (minX + maxX) * 0.5f) > 0 ? -(float)(Math.PI * 0.5) : (float)(Math.PI * 0.5);

                bool placed = false;
                int bestX = prev.X;
                int bestZ = prev.Z + (int)Math.Ceiling(prev.Radius + r + gap);

                for (int attempt = 0; attempt < CaveTuning.MaxPlacementAttempts * 2 && !placed; attempt++)
                {
                    float candidateHeading = bendSideways && attempt < 16
                        ? sideDir + (float)((rng.NextDouble() * 2.0 - 1.0) * 0.45)
                        : RollSpineHeading(layout, isCore, heading, targetHeading, prev.X, width, attempt, rng);
                    float sinH = (float)Math.Sin(candidateHeading);
                    float cosH = (float)Math.Cos(candidateHeading);
                    float prevR = LocalChamberRadius(prev.Radius, prev.Kind, prevNoise, sinH, cosH);
                    float curR = LocalChamberRadius(r, kind, curNoise, -sinH, -cosH);

                    int edgeGap = attempt < 12 ? gap : rng.Next(minAllowedGap, maxAllowedGap + 1);
                    float dist = prevR + curR + edgeGap;

                    int nx = prev.X + (int)Math.Round(sinH * dist, MidpointRounding.AwayFromZero);
                    int nz = prev.Z + (int)Math.Round(cosH * dist, MidpointRounding.AwayFromZero);

                    if (IsInMouthCorridor(nx, nz, r, kind, chambers[0])) continue;
                    if (!HasClearanceWithNoise(nx, nz, r, kind, curNoise, chambers, chamberNoises, clearance, prev.Id)) continue;

                    bestX = nx;
                    bestZ = nz;
                    heading = candidateHeading;
                    placed = true;
                }

                if (!placed)
                {
                    (bestX, bestZ) = FindRadialFallbackWithSpacing(prev, prevNoise, r, kind, curNoise, chambers, chamberNoises,
                        clearance, minAllowedGap, maxAllowedGap, heading);
                    heading = (float)Math.Atan2(bestX - prev.X, bestZ - prev.Z);
                }

                int newId = AddSpineChamber(chambers, chamberNoises, edges, spineIds, kind, roomIdx, bestX, bestZ, r, breakdown, curNoise, prev.Id, isGiant);
                if (bestX < minX) minX = bestX;
                if (bestX > maxX) maxX = bestX;
                if (bestZ < minZ) minZ = bestZ;
                if (bestZ > maxZ) maxZ = bestZ;
                if (isCore && newId > 0)
                    EnsureNonBossClearedFromCore(chambers, chamberNoises, newId, prev.Id, minAllowedGap, maxAllowedGap);
            }

            return spineIds;
        }

        static bool IsGiantEligibleLayout(CaveLayout layout) =>
            layout == CaveLayout.Column || layout == CaveLayout.Serpent
            || layout == CaveLayout.Branching || layout == CaveLayout.Cavern;

        static int PickGiantSpineStep(List<(DungeonRoomKind Kind, int PlanRoomIndex)> steps, CaveLayout layout, Random rng)
        {
            if (!IsGiantEligibleLayout(layout)) return -1;
            var combatSteps = new List<int>();
            for (int s = 0; s < steps.Count; s++)
            {
                if (steps[s].Kind == DungeonRoomKind.Combat && steps[s].PlanRoomIndex >= 0)
                    combatSteps.Add(s);
            }
            if (combatSteps.Count <= 1) return -1;
            if (rng.NextDouble() >= CaveTuning.GiantCavernChance) return -1;
            return combatSteps[rng.Next(1, combatSteps.Count)];
        }

        static List<(DungeonRoomKind Kind, int PlanRoomIndex)> BuildSpineSteps(
            DungeonPlan plan,
            List<int> spineRoomIndices,
            Random rng)
        {
            int availableSlots = Math.Max(0, spineRoomIndices.Count - 2);
            int galleryCount = Math.Min(availableSlots, rng.Next(CaveTuning.GalleryMinCount, CaveTuning.GalleryMaxCount + 1));
            var gallerySlots = new HashSet<int>();
            if (galleryCount > 0)
            {
                var candidateSlots = new List<int>(availableSlots);
                for (int s = 1; s <= availableSlots; s++) candidateSlots.Add(s);
                for (int i = candidateSlots.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (candidateSlots[i], candidateSlots[j]) = (candidateSlots[j], candidateSlots[i]);
                }
                for (int i = 0; i < galleryCount; i++) gallerySlots.Add(candidateSlots[i]);
            }

            var steps = new List<(DungeonRoomKind Kind, int PlanRoomIndex)>(spineRoomIndices.Count - 1 + galleryCount);
            for (int s = 1; s < spineRoomIndices.Count; s++)
            {
                if (gallerySlots.Contains(s))
                    steps.Add((DungeonRoomKind.Safe, -1));
                int roomIdx = spineRoomIndices[s];
                steps.Add((plan.Rooms[roomIdx].Kind, roomIdx));
            }
            return steps;
        }

        static void PlaceRingSpine(
            DungeonPlan plan,
            List<int> spineRoomIndices,
            CaveGirth girth,
            CaveLayout layout,
            CaveSpacing spacing,
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            List<PlannedEdge> edges,
            List<int> spineIds,
            Random rng)
        {
            int bossPlanPos = spineRoomIndices.Count - 2;
            int combatCount = Math.Max(0, bossPlanPos - 1);
            var radii = new float[spineRoomIndices.Count];
            var breakdowns = new bool[spineRoomIndices.Count];
            var noises = new (double P1, double P2, double P3)[spineRoomIndices.Count];
            for (int s = 1; s < spineRoomIndices.Count; s++)
            {
                radii[s] = BaseRadiusFor(plan.Rooms[spineRoomIndices[s]], girth, layout, rng, out breakdowns[s]);
                noises[s] = RollChamberNoise(rng);
            }

            if (combatCount >= 2)
            {
                // Place first combat chamber directly north of Entrance honouring spacing.
                var ent = chambers[0];
                var entNoise = chamberNoises[0];
                var r1 = plan.Rooms[spineRoomIndices[1]];
                float rad1 = radii[1];
                int c1Gap = RollSpacingGap(spacing, isCore: false, allowRareLong: true, rng, out _);
                int c1X = ent.X + rng.Next(-3, 4);
                float entLocalR = LocalChamberRadius(ent.Radius, ent.Kind, entNoise, 0f, 1f);
                float c1LocalR = LocalChamberRadius(rad1, r1.Kind, noises[1], 0f, -1f);
                int c1Z = ent.Z + (int)Math.Ceiling(entLocalR + c1LocalR + c1Gap);
                AddSpineChamber(chambers, chamberNoises, edges, spineIds, r1.Kind, spineRoomIndices[1], c1X, c1Z, rad1, breakdowns[1], noises[1], ent.Id);

                // Size the ring circle from the spacing's target edge gap so Compact rings coil tightly and Sprawling rings sweep wide.
                int ringGap = RollSpacingGap(spacing, isCore: false, allowRareLong: false, rng, out _);
                SpacingGapBounds(spacing, isCore: false, out int minGap, out int maxGap);
                double avgR = 0;
                for (int s = 1; s <= combatCount; s++) avgR += radii[s];
                avgR /= combatCount;

                float targetChord = (float)(2.0 * avgR + ringGap);
                float ringR = combatCount == 2
                    ? targetChord * 0.5f
                    : targetChord / (2f * (float)Math.Sin(Math.PI / combatCount));
                if (spacing == CaveSpacing.Sprawling)
                    ringR = Math.Max(ringR, CaveTuning.RingMinRadius);

                int ringCx = c1X;
                int ringCz = c1Z + (int)Math.Round(ringR, MidpointRounding.AwayFromZero);
                int turnSign = rng.Next(2) == 0 ? 1 : -1;

                for (int i = 1; i < combatCount; i++)
                {
                    int s = 1 + i;
                    var room = plan.Rooms[spineRoomIndices[s]];
                    float r = radii[s];
                    var cNoise = noises[s];
                    var prev = chambers[spineIds[spineIds.Count - 1]];
                    var prevNoise = chamberNoises[prev.Id];
                    double baseAngle = -Math.PI / 2.0 + turnSign * (2.0 * Math.PI * i / combatCount);

                    int bestX = prev.X, bestZ = prev.Z;
                    bool placed = false;
                    for (int attempt = 0; attempt < CaveTuning.MaxPlacementAttempts && !placed; attempt++)
                    {
                        double a = baseAngle + (rng.NextDouble() * 2.0 - 1.0) * 0.12;
                        double rr = ringR * (0.95 + rng.NextDouble() * 0.10);
                        int nx = ringCx + (int)Math.Round(Math.Cos(a) * rr, MidpointRounding.AwayFromZero);
                        int nz = ringCz + (int)Math.Round(Math.Sin(a) * rr, MidpointRounding.AwayFromZero);

                        if (IsInMouthCorridor(nx, nz, r, room.Kind, ent)) continue;
                        if (!HasClearanceWithNoise(nx, nz, r, room.Kind, cNoise, chambers, chamberNoises, CaveTuning.MinChamberClearance, prev.Id)) continue;

                        float dx = nx - prev.X;
                        float dz = nz - prev.Z;
                        float edgeDist = (float)Math.Sqrt(dx * dx + dz * dz)
                                       - LocalChamberRadius(prev.Radius, prev.Kind, prevNoise, dx, dz)
                                       - LocalChamberRadius(r, room.Kind, cNoise, -dx, -dz);
                        if (edgeDist < minGap - 1 || edgeDist > maxGap + 1) continue;

                        bestX = nx; bestZ = nz; placed = true;
                    }
                    if (!placed)
                    {
                        float prefAngle = (float)Math.Atan2(ringCx + Math.Cos(baseAngle) * ringR - prev.X,
                                                            ringCz + Math.Sin(baseAngle) * ringR - prev.Z);
                        (bestX, bestZ) = FindRadialFallbackWithSpacing(prev, prevNoise, r, room.Kind, cNoise,
                            chambers, chamberNoises, CaveTuning.MinChamberClearance, minGap, maxGap, prefAngle);
                    }

                    AddSpineChamber(chambers, chamberNoises, edges, spineIds, room.Kind, spineRoomIndices[s], bestX, bestZ, r, breakdowns[s], cNoise, prev.Id);
                }

                // Close the ring between the last combat chamber and the first combat chamber.
                int firstCombatId = spineIds[1];
                int lastCombatId = spineIds[spineIds.Count - 1];
                (int X, int Z)? closingWp = null;
                if (combatCount == 2)
                {
                    var fa = chambers[firstCombatId];
                    var fb = chambers[lastCombatId];
                    int offset = Math.Clamp(ringGap / 2 + 4, 6, Math.Max(6, maxGap - 2));
                    int mx = (fa.X + fb.X) / 2 - turnSign * offset;
                    int mz = (fa.Z + fb.Z) / 2;
                    closingWp = (mx, mz);
                }
                edges.Add(new PlannedEdge { From = lastCombatId, To = firstCombatId, IsSpine = false, IsLoop = true, Waypoint = closingWp });

                PlaceRingBossAndCore(plan, spineRoomIndices, radii, breakdowns, noises, spacing, ringCx, ringCz, ringR, chambers, chamberNoises, edges, spineIds, rng);
            }
            else
            {
                SpacingGapBounds(spacing, isCore: false, out int minGap, out int maxGap);
                for (int s = 1; s < spineRoomIndices.Count; s++)
                {
                    var room = plan.Rooms[spineRoomIndices[s]];
                    bool isCore = room.Kind == DungeonRoomKind.Core;
                    var prev = chambers[spineIds[spineIds.Count - 1]];
                    SpacingGapBounds(spacing, isCore, out int gMin, out int gMax);
                    var (bx, bz) = FindRadialFallbackWithSpacing(prev, chamberNoises[prev.Id], radii[s], room.Kind, noises[s],
                        chambers, chamberNoises, isCore ? CaveTuning.CoreExtraClearance : CaveTuning.MinChamberClearance, gMin, gMax, 0f);
                    AddSpineChamber(chambers, chamberNoises, edges, spineIds, room.Kind, spineRoomIndices[s], bx, bz, radii[s], breakdowns[s], noises[s], prev.Id);
                }
            }
        }

        static void PlaceRingBossAndCore(
            DungeonPlan plan,
            List<int> spineRoomIndices,
            float[] radii,
            bool[] breakdowns,
            (double P1, double P2, double P3)[] noises,
            CaveSpacing spacing,
            int ringCx,
            int ringCz,
            float ringR,
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            List<PlannedEdge> edges,
            List<int> spineIds,
            Random rng)
        {
            int bossS = spineRoomIndices.Count - 2;
            int coreS = spineRoomIndices.Count - 1;
            var bossRoom = plan.Rooms[spineRoomIndices[bossS]];
            var coreRoom = plan.Rooms[spineRoomIndices[coreS]];
            float bossR = radii[bossS];
            float coreR = radii[coreS];
            var bossNoise = noises[bossS];
            var coreNoise = noises[coreS];
            var lastCombat = chambers[spineIds[spineIds.Count - 1]];
            var lastNoise = chamberNoises[lastCombat.Id];
            var ent = chambers[0];

            int bossGap = RollSpacingGap(spacing, isCore: false, allowRareLong: true, rng, out bool bossRareLong);
            SpacingGapBounds(spacing, isCore: false, out int minBossGap, out int maxBossGap);
            if (bossRareLong)
            {
                minBossGap = CaveTuning.LongPassageCells + 4;
                maxBossGap = CaveTuning.SprawlingMaxEdgeGap;
            }

            int bossX = 0, bossZ = 0;
            bool bossPlaced = false;

            // Place Boss inside the ring only when roomy enough AND within spacing distance of lastCombat.
            if (!bossRareLong && ringR >= CaveTuning.RingInsideBossMinRadius)
            {
                for (int attempt = 0; attempt < 16 && !bossPlaced; attempt++)
                {
                    int nx = ringCx + rng.Next(-6, 7);
                    int nz = ringCz + rng.Next(-6, 7);
                    if (IsInMouthCorridor(nx, nz, bossR, bossRoom.Kind, ent)) continue;
                    if (!HasClearanceWithNoise(nx, nz, bossR, bossRoom.Kind, bossNoise, chambers, chamberNoises, CaveTuning.MinChamberClearance, lastCombat.Id)) continue;
                    float dx = nx - lastCombat.X;
                    float dz = nz - lastCombat.Z;
                    float edgeDist = (float)Math.Sqrt(dx * dx + dz * dz)
                                   - LocalChamberRadius(lastCombat.Radius, lastCombat.Kind, lastNoise, dx, dz)
                                   - LocalChamberRadius(bossR, bossRoom.Kind, bossNoise, -dx, -dz);
                    if (edgeDist < minBossGap || edgeDist > maxBossGap) continue;
                    bossX = nx; bossZ = nz; bossPlaced = true;
                }
            }

            if (!bossPlaced)
            {
                float outwardAngle = (float)Math.Atan2(lastCombat.X - ringCx, lastCombat.Z - ringCz);
                for (int step = 0; step < 24 && !bossPlaced; step++)
                {
                    int sign = (step % 2 == 0) ? 1 : -1;
                    float a = outwardAngle + sign * ((step + 1) / 2) * (float)(Math.PI / 12.0);
                    float sinA = (float)Math.Sin(a);
                    float cosA = (float)Math.Cos(a);
                    float dist = LocalChamberRadius(lastCombat.Radius, lastCombat.Kind, lastNoise, sinA, cosA)
                               + LocalChamberRadius(bossR, bossRoom.Kind, bossNoise, -sinA, -cosA) + bossGap;
                    int nx = lastCombat.X + (int)Math.Round(sinA * dist, MidpointRounding.AwayFromZero);
                    int nz = lastCombat.Z + (int)Math.Round(cosA * dist, MidpointRounding.AwayFromZero);
                    if (nz < ent.Z) continue;
                    if (IsInMouthCorridor(nx, nz, bossR, bossRoom.Kind, ent)) continue;
                    if (!HasClearanceWithNoise(nx, nz, bossR, bossRoom.Kind, bossNoise, chambers, chamberNoises, CaveTuning.MinChamberClearance, lastCombat.Id)) continue;
                    bossX = nx; bossZ = nz; bossPlaced = true;
                }
            }

            if (!bossPlaced)
            {
                float outwardAngle = (float)Math.Atan2(lastCombat.X - ringCx, lastCombat.Z - ringCz);
                (bossX, bossZ) = FindRadialFallbackWithSpacing(lastCombat, lastNoise, bossR, bossRoom.Kind, bossNoise,
                    chambers, chamberNoises, CaveTuning.MinChamberClearance, minBossGap, maxBossGap, outwardAngle);
            }

            int bossId = AddSpineChamber(chambers, chamberNoises, edges, spineIds, bossRoom.Kind, spineRoomIndices[bossS], bossX, bossZ, bossR, breakdowns[bossS], bossNoise, lastCombat.Id);
            var boss = chambers[bossId];

            int coreGap = RollSpacingGap(spacing, isCore: true, allowRareLong: true, rng, out bool coreRareLong);
            SpacingGapBounds(spacing, isCore: true, out int minCoreGap, out int maxCoreGap);
            if (coreRareLong)
            {
                minCoreGap = CaveTuning.LongPassageCells + 4;
                maxCoreGap = CaveTuning.SprawlingMaxEdgeGap;
            }
            float awayAngle = (float)Math.Atan2(boss.X - lastCombat.X, boss.Z - lastCombat.Z);
            var (coreX, coreZ) = TryPlaceAtExactGap(boss, bossNoise, coreR, coreRoom.Kind, coreNoise, chambers, chamberNoises,
                CaveTuning.CoreExtraClearance, coreGap, awayAngle)
                ?? FindRadialFallbackWithSpacing(boss, bossNoise, coreR, coreRoom.Kind, coreNoise,
                    chambers, chamberNoises, CaveTuning.CoreExtraClearance, minCoreGap, maxCoreGap, awayAngle);
            AddSpineChamber(chambers, chamberNoises, edges, spineIds, coreRoom.Kind, spineRoomIndices[coreS], coreX, coreZ, coreR, breakdowns[coreS], coreNoise, bossId);
        }

        static void PlaceSpiralSpine(
            DungeonPlan plan,
            List<int> spineRoomIndices,
            CaveGirth girth,
            CaveLayout layout,
            CaveSpacing spacing,
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            List<PlannedEdge> edges,
            List<int> spineIds,
            Random rng)
        {
            int bossS = spineRoomIndices.Count - 2;
            int coreS = spineRoomIndices.Count - 1;
            int combatCount = Math.Max(0, bossS - 1);

            var radii = new float[spineRoomIndices.Count];
            var breakdowns = new bool[spineRoomIndices.Count];
            var noises = new (double P1, double P2, double P3)[spineRoomIndices.Count];
            for (int s = 1; s < spineRoomIndices.Count; s++)
            {
                radii[s] = BaseRadiusFor(plan.Rooms[spineRoomIndices[s]], girth, layout, rng, out breakdowns[s]);
                noises[s] = RollChamberNoise(rng);
            }

            if (combatCount == 0)
            {
                for (int s = 1; s < spineRoomIndices.Count; s++)
                {
                    var room = plan.Rooms[spineRoomIndices[s]];
                    bool isCore = room.Kind == DungeonRoomKind.Core;
                    var prev = chambers[spineIds[spineIds.Count - 1]];
                    int g = RollSpacingGap(spacing, isCore, true, rng, out bool rareLong);
                    SpacingGapBounds(spacing, isCore, out int gMin, out int gMax);
                    if (rareLong) { gMin = CaveTuning.LongPassageCells + 4; gMax = CaveTuning.SprawlingMaxEdgeGap; }
                    var pos = TryPlaceAtExactGap(prev, chamberNoises[prev.Id], radii[s], room.Kind, noises[s], chambers, chamberNoises,
                        isCore ? CaveTuning.CoreExtraClearance : CaveTuning.MinChamberClearance, g, 0f)
                        ?? FindRadialFallbackWithSpacing(prev, chamberNoises[prev.Id], radii[s], room.Kind, noises[s],
                            chambers, chamberNoises, isCore ? CaveTuning.CoreExtraClearance : CaveTuning.MinChamberClearance, gMin, gMax, 0f);
                    AddSpineChamber(chambers, chamberNoises, edges, spineIds, room.Kind, spineRoomIndices[s], pos.X, pos.Z, radii[s], breakdowns[s], noises[s], prev.Id);
                }
                return;
            }

            // Build spiral from Boss (at local 0,0) outward to Combat_1 so every step honours the chosen spacing.
            int turnSign = rng.Next(2) == 0 ? 1 : -1;
            var localPts = new (int X, int Z)[combatCount + 1]; // 0 = Boss, 1..combatCount = Combat_1..Combat_N
            localPts[0] = (0, 0);

            int bossGap = RollSpacingGap(spacing, isCore: false, allowRareLong: false, rng, out _);
            SpacingGapBounds(spacing, isCore: false, out int minGap, out int maxGap);

            float bossLocalR = LocalChamberRadius(radii[bossS], DungeonRoomKind.Boss, noises[bossS], 1f, 0f);
            float cNLocalR = LocalChamberRadius(radii[combatCount], DungeonRoomKind.Combat, noises[combatCount], -1f, 0f);
            float rN = bossLocalR + cNLocalR + bossGap;
            localPts[combatCount] = ((int)Math.Round(rN, MidpointRounding.AwayFromZero), 0);

            double thetaPrev = 0.0;
            float rPrev = rN;

            // Keep temporary local chambers list for exact clearance checking while coiling outward.
            var localChambers = new List<CaveChamber>
            {
                new CaveChamber { Id = 0, Kind = DungeonRoomKind.Boss, X = 0, Z = 0, Radius = radii[bossS] },
                new CaveChamber { Id = 1, Kind = DungeonRoomKind.Combat, X = localPts[combatCount].X, Z = localPts[combatCount].Z, Radius = radii[combatCount] },
            };
            var localNoises = new List<(double P1, double P2, double P3)> { noises[bossS], noises[combatCount] };

            for (int cIdx = combatCount - 1; cIdx >= 1; cIdx--)
            {
                int gap = RollSpacingGap(spacing, isCore: false, allowRareLong: false, rng, out _);
                float curRadius = radii[cIdx];
                var curNoise = noises[cIdx];
                var prevLocal = localChambers[localChambers.Count - 1];
                var prevNoise = localNoises[localNoises.Count - 1];

                float minBossClearR = EffectiveFootprintRadius(radii[bossS], DungeonRoomKind.Boss)
                                    + EffectiveFootprintRadius(curRadius, DungeonRoomKind.Combat)
                                    + CaveTuning.MinChamberClearance;
                float approxStep = prevLocal.Radius + curRadius + gap;
                float baseR = Math.Max(minBossClearR, rPrev + Math.Max(2f, approxStep * 0.16f));
                if (Math.Abs(thetaPrev) > 1.35 * Math.PI)
                    baseR = Math.Max(baseR, rPrev + curRadius + 4f);

                int chosenX = 0, chosenZ = 0;
                double chosenTheta = thetaPrev + turnSign * 0.85;
                float chosenR = baseR;
                bool placed = false;

                for (int rTry = 0; rTry < 20 && !placed; rTry++)
                {
                    float rCur = baseR + rTry * 2.5f;
                    // Solve chord = approxStep by law of cosines, then refine against LocalChamberRadius.
                    double cosVal = (rPrev * rPrev + rCur * rCur - approxStep * approxStep) / Math.Max(1.0, 2.0 * rPrev * rCur);
                    double baseDTheta = Math.Clamp(Math.Acos(Math.Clamp(cosVal, -0.95, 0.98)), 0.35, 1.35);

                    for (int aTry = 0; aTry < 7 && !placed; aTry++)
                    {
                        double offset = aTry == 0 ? 0.0 : ((aTry % 2 == 1 ? 1 : -1) * ((aTry + 1) / 2) * 0.15);
                        double dTheta = Math.Clamp(baseDTheta + offset, 0.30, 1.45);
                        double theta = thetaPrev + turnSign * dTheta;

                        int nx = (int)Math.Round(Math.Cos(theta) * rCur, MidpointRounding.AwayFromZero);
                        int nz = (int)Math.Round(Math.Sin(theta) * rCur, MidpointRounding.AwayFromZero);
                        if (!HasClearanceWithNoise(nx, nz, curRadius, DungeonRoomKind.Combat, curNoise,
                                localChambers, localNoises, CaveTuning.MinChamberClearance, prevLocal.Id))
                            continue;

                        float dx = nx - prevLocal.X;
                        float dz = nz - prevLocal.Z;
                        float edgeDist = (float)Math.Sqrt(dx * dx + dz * dz)
                                       - LocalChamberRadius(prevLocal.Radius, prevLocal.Kind, prevNoise, dx, dz)
                                       - LocalChamberRadius(curRadius, DungeonRoomKind.Combat, curNoise, -dx, -dz);
                        if (rTry < 10 && (edgeDist < minGap || edgeDist > maxGap)) continue;
                        if (edgeDist > maxGap + 2) continue;

                        chosenX = nx;
                        chosenZ = nz;
                        chosenTheta = theta;
                        chosenR = (float)Math.Sqrt(nx * nx + nz * nz);
                        placed = true;
                    }
                }

                if (!placed)
                {
                    double nextA = thetaPrev + turnSign * 0.8;
                    float tx = (float)(Math.Cos(nextA) * (rPrev + 4f)) - prevLocal.X;
                    float tz = (float)(Math.Sin(nextA) * (rPrev + 4f)) - prevLocal.Z;
                    float prefAngle = (float)Math.Atan2(tx, tz);
                    (chosenX, chosenZ) = FindRadialFallbackWithSpacing(prevLocal, prevNoise, curRadius, DungeonRoomKind.Combat, curNoise,
                        localChambers, localNoises, CaveTuning.MinChamberClearance, minGap, maxGap, prefAngle);
                    chosenTheta = Math.Atan2(chosenZ, chosenX);
                    chosenR = (float)Math.Sqrt(chosenX * chosenX + chosenZ * chosenZ);
                }

                localPts[cIdx] = (chosenX, chosenZ);
                localChambers.Add(new CaveChamber
                {
                    Id = localChambers.Count,
                    Kind = DungeonRoomKind.Combat,
                    X = chosenX,
                    Z = chosenZ,
                    Radius = curRadius,
                });
                localNoises.Add(curNoise);
                thetaPrev = chosenTheta;
                rPrev = chosenR;
            }

            // Rotate the spiral so Combat_1 sits due south of Boss (-PI / 2), keeping every chamber north of Entrance.
            double c1Angle = Math.Atan2(localPts[1].Z, localPts[1].X);
            double rot = -Math.PI / 2.0 - c1Angle;
            double cosRot = Math.Cos(rot);
            double sinRot = Math.Sin(rot);

            var rotPts = new (int X, int Z)[combatCount + 1];
            int minRotZ = int.MaxValue;
            for (int k = 0; k <= combatCount; k++)
            {
                int rx = (int)Math.Round(localPts[k].X * cosRot - localPts[k].Z * sinRot, MidpointRounding.AwayFromZero);
                int rz = (int)Math.Round(localPts[k].X * sinRot + localPts[k].Z * cosRot, MidpointRounding.AwayFromZero);
                rotPts[k] = (rx, rz);
                if (rz < minRotZ) minRotZ = rz;
            }

            var bossRotNoise = RotateChamberNoise(noises[bossS], rot);
            var c1RotNoise = RotateChamberNoise(noises[1], rot);

            var ent = chambers[0];
            var entNoise = chamberNoises[0];
            int gap0 = RollSpacingGap(spacing, isCore: false, allowRareLong: true, rng, out _);
            float entR0 = LocalChamberRadius(ent.Radius, ent.Kind, entNoise, 0f, 1f);
            float c1R0 = LocalChamberRadius(radii[1], DungeonRoomKind.Combat, c1RotNoise, 0f, -1f);
            int targetC1Z = Math.Max(ent.Z + (int)Math.Ceiling(entR0 + c1R0 + gap0),
                                     ent.Z + (int)Math.Ceiling(EffectiveFootprintRadius(ent.Radius, ent.Kind) + EffectiveFootprintRadius(radii[1], DungeonRoomKind.Combat) + 4) + (rotPts[1].Z - minRotZ));
            int shiftX = ent.X - rotPts[1].X;
            int shiftZ = targetC1Z - rotPts[1].Z;

            for (int cIdx = 1; cIdx <= combatCount; cIdx++)
            {
                var room = plan.Rooms[spineRoomIndices[cIdx]];
                var prev = chambers[spineIds[spineIds.Count - 1]];
                var rotNoise = RotateChamberNoise(noises[cIdx], rot);
                AddSpineChamber(chambers, chamberNoises, edges, spineIds, room.Kind, spineRoomIndices[cIdx],
                    rotPts[cIdx].X + shiftX, rotPts[cIdx].Z + shiftZ, radii[cIdx], breakdowns[cIdx], rotNoise, prev.Id);
            }

            var lastCombat = chambers[spineIds[spineIds.Count - 1]];
            int bossId = AddSpineChamber(chambers, chamberNoises, edges, spineIds, plan.Rooms[spineRoomIndices[bossS]].Kind, spineRoomIndices[bossS],
                rotPts[0].X + shiftX, rotPts[0].Z + shiftZ, radii[bossS], breakdowns[bossS], bossRotNoise, lastCombat.Id);

            var boss = chambers[bossId];
            int coreGap = RollSpacingGap(spacing, isCore: true, allowRareLong: true, rng, out bool coreRareLong);
            SpacingGapBounds(spacing, isCore: true, out int minCoreGap, out int maxCoreGap);
            if (coreRareLong) { minCoreGap = CaveTuning.LongPassageCells + 4; maxCoreGap = CaveTuning.SprawlingMaxEdgeGap; }

            float awayAngle = (float)Math.Atan2(boss.X - lastCombat.X, boss.Z - lastCombat.Z);
            var (coreX, coreZ) = TryPlaceAtExactGap(boss, bossRotNoise, radii[coreS], DungeonRoomKind.Core, noises[coreS],
                chambers, chamberNoises, CaveTuning.CoreExtraClearance, coreGap, awayAngle)
                ?? FindRadialFallbackWithSpacing(boss, bossRotNoise, radii[coreS], DungeonRoomKind.Core, noises[coreS],
                    chambers, chamberNoises, CaveTuning.CoreExtraClearance, minCoreGap, maxCoreGap, awayAngle);
            AddSpineChamber(chambers, chamberNoises, edges, spineIds, plan.Rooms[spineRoomIndices[coreS]].Kind, spineRoomIndices[coreS],
                coreX, coreZ, radii[coreS], breakdowns[coreS], noises[coreS], bossId);
        }

        static (int X, int Z)? TryPlaceAtExactGap(
            CaveChamber prev,
            (double P1, double P2, double P3) prevNoise,
            float radius,
            DungeonRoomKind kind,
            (double P1, double P2, double P3) curNoise,
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            int clearance,
            int gap,
            float preferredAngle)
        {
            var ent = chambers[0];
            for (int step = 0; step < 24; step++)
            {
                int sign = (step % 2 == 0) ? 1 : -1;
                float rad = preferredAngle + sign * ((step + 1) / 2) * (float)(Math.PI / 12.0);
                float sinA = (float)Math.Sin(rad);
                float cosA = (float)Math.Cos(rad);
                float d = LocalChamberRadius(prev.Radius, prev.Kind, prevNoise, sinA, cosA)
                        + LocalChamberRadius(radius, kind, curNoise, -sinA, -cosA)
                        + gap;
                int nx = prev.X + (int)Math.Round(sinA * d, MidpointRounding.AwayFromZero);
                int nz = prev.Z + (int)Math.Round(cosA * d, MidpointRounding.AwayFromZero);

                if (IsInMouthCorridor(nx, nz, radius, kind, ent)) continue;
                if (!HasClearanceWithNoise(nx, nz, radius, kind, curNoise, chambers, chamberNoises, clearance, prev.Id)) continue;
                return (nx, nz);
            }
            return null;
        }

        static int SpineClearance(CaveLayout layout) =>
            layout == CaveLayout.Cavern ? CaveTuning.CavernMinChamberClearance : CaveTuning.MinChamberClearance;

        static float RollSpineHeading(
            CaveLayout layout,
            bool isCore,
            float currentHeading,
            float targetHeading,
            int prevX,
            int width,
            int attempt,
            Random rng)
        {
            if (isCore)
            {
                float coreTurn = (float)((rng.NextDouble() * 2.0 - 1.0) * CaveTuning.BossToCoreMaxAngleRadians);
                return currentHeading + coreTurn;
            }

            if (layout == CaveLayout.Serpent)
            {
                float jitter = (float)((rng.NextDouble() * 2.0 - 1.0) * CaveTuning.SerpentSwingJitterRadians);
                return targetHeading + jitter * (1f + attempt * 0.04f);
            }

            float maxTurn = layout == CaveLayout.Branching || layout == CaveLayout.Cavern
                ? CaveTuning.BranchingMaxTurnRadians
                : CaveTuning.MaxStepTurnRadians;
            float maxHead = layout == CaveLayout.Branching || layout == CaveLayout.Cavern
                ? CaveTuning.BranchingMaxHeadingRadians
                : CaveTuning.MaxHeadingFromNorthRadians;

            if (attempt > CaveTuning.MaxPlacementAttempts)
                maxHead = (float)Math.PI; // allow turning any direction if crowded

            float turn = (float)((rng.NextDouble() * 2.0 - 1.0) * maxTurn);
            float centreBias = layout == CaveLayout.Column
                ? ((prevX - width * 0.5f) / Math.Max(1f, width * 0.5f)) * 0.25f
                : 0f;
            return Math.Clamp(currentHeading + turn - centreBias, -maxHead, maxHead);
        }

        static (int X, int Z) FindRadialFallbackWithSpacing(
            CaveChamber prev,
            (double P1, double P2, double P3) prevNoise,
            float radius,
            DungeonRoomKind kind,
            (double P1, double P2, double P3) curNoise,
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            int clearance,
            int minGap,
            int maxGap,
            float preferredAngle = 0f)
        {
            var ent = chambers[0];

            // First sweep all angles within the spacing gap budget before widening further.
            for (int g = minGap; g <= maxGap; g += 2)
            {
                for (int step = 0; step < 24; step++)
                {
                    int sign = (step % 2 == 0) ? 1 : -1;
                    float rad = preferredAngle + sign * ((step + 1) / 2) * (float)(Math.PI / 12.0);
                    float sinA = (float)Math.Sin(rad);
                    float cosA = (float)Math.Cos(rad);
                    float d = LocalChamberRadius(prev.Radius, prev.Kind, prevNoise, sinA, cosA)
                            + LocalChamberRadius(radius, kind, curNoise, -sinA, -cosA) + g;
                    int nx = prev.X + (int)Math.Round(sinA * d, MidpointRounding.AwayFromZero);
                    int nz = prev.Z + (int)Math.Round(cosA * d, MidpointRounding.AwayFromZero);

                    if (IsInMouthCorridor(nx, nz, radius, kind, ent)) continue;
                    if (!HasClearanceWithNoise(nx, nz, radius, kind, curNoise, chambers, chamberNoises, clearance, prev.Id)) continue;
                    return (nx, nz);
                }
            }

            float baseDist = EffectiveFootprintRadius(prev.Radius, prev.Kind)
                           + EffectiveFootprintRadius(radius, kind)
                           + clearance + 2;
            for (int extra = 0; extra <= 80; extra += 4)
            {
                for (int step = 0; step < 24; step++)
                {
                    int sign = (step % 2 == 0) ? 1 : -1;
                    float rad = preferredAngle + sign * ((step + 1) / 2) * (float)(Math.PI / 12.0);
                    float d = baseDist + extra;
                    int nx = prev.X + (int)Math.Round(Math.Sin(rad) * d, MidpointRounding.AwayFromZero);
                    int nz = prev.Z + (int)Math.Round(Math.Cos(rad) * d, MidpointRounding.AwayFromZero);

                    if (IsInMouthCorridor(nx, nz, radius, kind, ent)) continue;
                    if (!HasClearanceWithNoise(nx, nz, radius, kind, curNoise, chambers, chamberNoises, clearance, prev.Id)) continue;
                    return (nx, nz);
                }
            }

            return (prev.X, prev.Z + (int)Math.Ceiling(baseDist + 40));
        }

        static (int X, int Z) FindRadialFallback(
            CaveChamber prev,
            float radius,
            DungeonRoomKind kind,
            List<CaveChamber> chambers,
            int clearance,
            bool isCore,
            float preferredAngle = 0f)
        {
            float baseDist = EffectiveFootprintRadius(prev.Radius, prev.Kind)
                           + EffectiveFootprintRadius(radius, kind)
                           + (isCore ? CaveTuning.CoreExtraClearance : clearance + 2);
            var ent = chambers[0];

            for (int extra = 0; extra <= 80; extra += 4)
            {
                for (int step = 0; step < 24; step++)
                {
                    int sign = (step % 2 == 0) ? 1 : -1;
                    float rad = preferredAngle + sign * ((step + 1) / 2) * (float)(Math.PI / 12.0);
                    float d = baseDist + extra;
                    int nx = prev.X + (int)Math.Round(Math.Sin(rad) * d, MidpointRounding.AwayFromZero);
                    int nz = prev.Z + (int)Math.Round(Math.Cos(rad) * d, MidpointRounding.AwayFromZero);

                    if (IsInMouthCorridor(nx, nz, radius, kind, ent)) continue;
                    if (!HasClearance(nx, nz, radius, kind, chambers, clearance, prev.Id)) continue;
                    return (nx, nz);
                }
            }

            return (prev.X, prev.Z + (int)Math.Ceiling(baseDist + 40));
        }

        static int AddSpineChamber(
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            List<PlannedEdge> edges,
            List<int> spineIds,
            DungeonRoomKind kind,
            int planRoomIndex,
            int x,
            int z,
            float radius,
            bool breakdown,
            (double P1, double P2, double P3) noise,
            int prevId,
            bool giant = false)
        {
            int id = chambers.Count;
            chambers.Add(new CaveChamber
            {
                Id = id,
                Kind = kind,
                PlanRoom = planRoomIndex,
                X = x,
                Z = z,
                Radius = radius,
                Breakdown = breakdown,
                Giant = giant,
                OnSpine = true,
            });
            chamberNoises.Add(noise);
            edges.Add(new PlannedEdge { From = prevId, To = id, IsSpine = true });
            spineIds.Add(id);
            return id;
        }

        static void EnsureNonBossClearedFromCore(
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            int coreId,
            int bossId,
            int minGap,
            int maxGap)
        {
            var core = chambers[coreId];
            float coreFp = EffectiveFootprintRadius(core.Radius, core.Kind);
            for (int i = 0; i < chambers.Count; i++)
            {
                if (i == coreId || i == bossId) continue;
                var o = chambers[i];
                float minDist = coreFp + EffectiveFootprintRadius(o.Radius, o.Kind) + CaveTuning.CoreExtraClearance;
                int dx = core.X - o.X;
                int dz = core.Z - o.Z;
                if (dx * dx + dz * dz < minDist * minDist)
                {
                    var boss = chambers[bossId];
                    float away = (float)Math.Atan2(boss.X - o.X, boss.Z - o.Z);
                    var (cx, cz) = FindRadialFallbackWithSpacing(boss, chamberNoises[bossId], core.Radius, core.Kind, chamberNoises[coreId],
                        chambers, chamberNoises, CaveTuning.CoreExtraClearance, minGap, maxGap, away);
                    core.X = cx;
                    core.Z = cz;
                    return;
                }
            }
        }

        static bool IsInMouthCorridor(int x, int z, float radius, DungeonRoomKind kind, CaveChamber entrance)
        {
            if (entrance == null) return false;
            float fp = EffectiveFootprintRadius(radius, kind);
            if (z - fp > entrance.Z + 1) return false;
            int halfBand = (int)Math.Ceiling(fp) + CaveTuning.MouthHalfWidth + CaveTuning.MinChamberClearance;
            return Math.Abs(x - entrance.X) <= halfBand;
        }

        static void PlaceSideChambers(
            DungeonPlan plan,
            List<int> spineRoomIndices,
            List<int> spineChamberIds,
            CaveLayout layout,
            CaveGirth girth,
            CaveTheme theme,
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            List<PlannedEdge> edges,
            List<int> mineTipIds,
            ref int width,
            ref int height,
            Random rng)
        {
            var spineByPlanRoom = new Dictionary<int, int>(spineRoomIndices.Count);
            for (int i = 0; i < spineChamberIds.Count; i++)
            {
                int id = spineChamberIds[i];
                if (chambers[id].PlanRoom >= 0)
                    spineByPlanRoom[chambers[id].PlanRoom] = id;
            }

            var parentByPlanRoom = new Dictionary<int, int>();
            int currentSpineChamberId = spineChamberIds[0];
            for (int r = 0; r < plan.Rooms.Count; r++)
            {
                if (spineByPlanRoom.TryGetValue(r, out int spineId))
                    currentSpineChamberId = spineId;
                var kind = plan.Rooms[r].Kind;
                if (kind == DungeonRoomKind.Chest || kind == DungeonRoomKind.Safe)
                    parentByPlanRoom[r] = currentSpineChamberId;
            }

            var sideToggle = new Dictionary<int, int>();
            int coreId = spineChamberIds[spineChamberIds.Count - 1];

            // Place required plan Chest and Safe rooms.
            for (int r = 0; r < plan.Rooms.Count; r++)
            {
                var room = plan.Rooms[r];
                if (room.Kind != DungeonRoomKind.Chest && room.Kind != DungeonRoomKind.Safe) continue;
                int parentId = parentByPlanRoom[r];
                float radius = BaseRadiusFor(room, girth, layout, rng, out _);
                int preferredSide = NextPreferredSide(parentId, sideToggle, rng);

                if (TryPlaceSideChamber(parentId, room.Kind, r, radius, preferredSide, required: true,
                        chambers, chamberNoises, edges, coreId, spineChamberIds, rng, out _))
                {
                    sideToggle[parentId] = -preferredSide;
                }
            }

            // Place optional extra nooks or Branching multi-chamber galleries.
            int endMainIdx = spineChamberIds.Count - 3;
            int startMainIdx = layout == CaveLayout.Branching ? 0 : 1;

            for (int s = startMainIdx; s <= endMainIdx; s++)
            {
                int parentId = spineChamberIds[s];
                double chance = layout == CaveLayout.Branching ? CaveTuning.BranchingGalleryChance : CaveTuning.ExtraNookChance;
                if (rng.NextDouble() >= chance) continue;

                int chainLen = layout == CaveLayout.Branching
                    ? rng.Next(CaveTuning.BranchingMinGalleryLength, CaveTuning.BranchingMaxGalleryLength + 1)
                    : 1;
                if (TrySproutGallery(parentId, chainLen, girth, layout, chambers, chamberNoises, edges, coreId, spineChamberIds, sideToggle, rng, out int tipId))
                {
                    if (theme == CaveTheme.Mine) mineTipIds.Add(tipId);
                }
            }

            // Mining caves always get at least two extra dead-end galleries with veins at their ends.
            if (theme == CaveTheme.Mine)
            {
                int attempts = 0;
                while (mineTipIds.Count < CaveTuning.MineMinExtraGalleries && attempts < 16)
                {
                    attempts++;
                    int spanEnd = Math.Max(1, spineChamberIds.Count - 2);
                    int s = rng.Next(0, spanEnd);
                    int parentId = spineChamberIds[s];
                    int chainLen = rng.Next(1, 3);
                    if (TrySproutGallery(parentId, chainLen, girth, layout, chambers, chamberNoises, edges, coreId, spineChamberIds, sideToggle, rng, out int tipId))
                    {
                        mineTipIds.Add(tipId);
                    }
                }
            }
        }

        static bool TrySproutGallery(
            int startParentId,
            int length,
            CaveGirth girth,
            CaveLayout layout,
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            List<PlannedEdge> edges,
            int coreId,
            List<int> spineChamberIds,
            Dictionary<int, int> sideToggle,
            Random rng,
            out int lastTipId)
        {
            lastTipId = -1;
            int currentParent = startParentId;
            for (int step = 0; step < length; step++)
            {
                float radius = rng.Next((int)CaveTuning.SideMinRadius, (int)CaveTuning.SideMaxRadius + 1)
                             * GirthFactor(girth) * LayoutRadiusFactor(layout);
                int preferredSide = NextPreferredSide(currentParent, sideToggle, rng);

                if (!TryPlaceSideChamber(currentParent, DungeonRoomKind.Safe, -1, radius, preferredSide, required: false,
                        chambers, chamberNoises, edges, coreId, spineChamberIds, rng, out int newId))
                {
                    break;
                }

                // Only the leaf chamber at the end of the gallery keeps DeadEnd = true.
                if (step > 0 && !chambers[currentParent].OnSpine)
                    chambers[currentParent].DeadEnd = false;

                sideToggle[currentParent] = -preferredSide;
                currentParent = newId;
                lastTipId = newId;
            }
            return lastTipId >= 0;
        }

        static int NextPreferredSide(int parentId, Dictionary<int, int> sideToggle, Random rng)
        {
            if (sideToggle.TryGetValue(parentId, out int s)) return s;
            return rng.Next(2) == 0 ? -1 : 1;
        }

        static bool TryPlaceSideChamber(
            int parentId,
            DungeonRoomKind kind,
            int planRoom,
            float radius,
            int preferredSide,
            bool required,
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            List<PlannedEdge> edges,
            int coreId,
            List<int> spineChamberIds,
            Random rng,
            out int createdId)
        {
            createdId = -1;
            var parent = chambers[parentId];
            var ent = chambers[0];
            float baseAngle;

            if (parent.OnSpine)
            {
                var (tx, tz) = SpineTangent(parentId, spineChamberIds, chambers);
                baseAngle = (float)Math.Atan2(-tz, tx);
            }
            else
            {
                // Continue outward from the parent's incoming gallery edge.
                int prevId = parentId;
                for (int e = 0; e < edges.Count; e++)
                    if (edges[e].To == parentId) { prevId = edges[e].From; break; }
                var grand = chambers[prevId];
                baseAngle = (float)Math.Atan2(parent.X - grand.X, parent.Z - grand.Z);
                preferredSide = 1;
            }

            int maxAttempts = required ? CaveTuning.MaxPlacementAttempts * 2 : CaveTuning.MaxPlacementAttempts;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                int side = parent.OnSpine ? ((attempt % 2 == 0) ? preferredSide : -preferredSide) : 1;
                float jitter = (float)((rng.NextDouble() * 2.0 - 1.0) * CaveTuning.SideAngleJitterRadians);
                if (attempt >= 8) jitter *= 1.8f;
                float angle = (side > 0 ? baseAngle : baseAngle + (float)Math.PI) + jitter;

                int offset = rng.Next(CaveTuning.SideMinOffset, CaveTuning.SideMaxOffset + 1);
                float dist = EffectiveFootprintRadius(parent.Radius, parent.Kind) + EffectiveFootprintRadius(radius, kind) + offset;

                int nx = parent.X + (int)Math.Round(Math.Sin(angle) * dist, MidpointRounding.AwayFromZero);
                int nz = parent.Z + (int)Math.Round(Math.Cos(angle) * dist, MidpointRounding.AwayFromZero);

                if (IsInMouthCorridor(nx, nz, radius, kind, ent)) continue;
                if (!HasClearanceFromCore(nx, nz, radius, kind, chambers[coreId])) continue;
                if (!HasClearance(nx, nz, radius, kind, chambers, CaveTuning.MinChamberClearance, parentId)) continue;

                createdId = AddSideChamber(chambers, chamberNoises, edges, parentId, kind, planRoom, nx, nz, radius, RollChamberNoise(rng));
                return true;
            }

            if (!required) return false;

            // Radial outward fallback for required Chest / Safe rooms.
            for (int extra = 0; extra <= 60; extra += 4)
            {
                for (int deg = 0; deg < 360; deg += 15)
                {
                    float rad = deg * (float)Math.PI / 180f;
                    float dist = EffectiveFootprintRadius(parent.Radius, parent.Kind) + EffectiveFootprintRadius(radius, kind)
                               + CaveTuning.SideMinOffset + extra;
                    int nx = parent.X + (int)Math.Round(Math.Sin(rad) * dist, MidpointRounding.AwayFromZero);
                    int nz = parent.Z + (int)Math.Round(Math.Cos(rad) * dist, MidpointRounding.AwayFromZero);
                    if (IsInMouthCorridor(nx, nz, radius, kind, ent)) continue;
                    if (!HasClearanceFromCore(nx, nz, radius, kind, chambers[coreId])) continue;
                    if (!HasClearance(nx, nz, radius, kind, chambers, CaveTuning.MinChamberClearance, parentId)) continue;

                    createdId = AddSideChamber(chambers, chamberNoises, edges, parentId, kind, planRoom, nx, nz, radius, RollChamberNoise(rng));
                    return true;
                }
            }
            return false;
        }

        static int AddSideChamber(
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            List<PlannedEdge> edges,
            int parentId,
            DungeonRoomKind kind,
            int planRoom,
            int x,
            int z,
            float radius,
            (double P1, double P2, double P3) noise)
        {
            int id = chambers.Count;
            chambers.Add(new CaveChamber
            {
                Id = id,
                Kind = kind,
                PlanRoom = planRoom,
                X = x,
                Z = z,
                Radius = radius,
                DeadEnd = true,
                OnSpine = false,
            });
            chamberNoises.Add(noise);
            edges.Add(new PlannedEdge { From = parentId, To = id, IsSpine = false });
            return id;
        }

        static bool HasClearanceFromCore(int x, int z, float radius, DungeonRoomKind kind, CaveChamber core)
        {
            int dx = x - core.X;
            int dz = z - core.Z;
            float minDist = EffectiveFootprintRadius(core.Radius, core.Kind)
                          + EffectiveFootprintRadius(radius, kind)
                          + CaveTuning.CoreExtraClearance;
            return dx * dx + dz * dz >= minDist * minDist;
        }

        static (float tx, float tz) SpineTangent(int chamberId, List<int> spineIds, List<CaveChamber> chambers)
        {
            int idx = spineIds.IndexOf(chamberId);
            if (idx < 0 || spineIds.Count < 2) return (0f, 1f);
            var a = idx > 0 ? chambers[spineIds[idx - 1]] : chambers[spineIds[idx]];
            var b = idx + 1 < spineIds.Count ? chambers[spineIds[idx + 1]] : chambers[spineIds[idx]];
            float dx = b.X - a.X;
            float dz = b.Z - a.Z;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            return len > 0.01f ? (dx / len, dz / len) : (0f, 1f);
        }

        static void AddTrueLoops(
            List<int> spineIds,
            CaveLayout layout,
            CaveSpacing spacing,
            int coreId,
            List<CaveChamber> chambers,
            List<PlannedEdge> edges,
            ref int width,
            ref int height,
            Random rng)
        {
            // Ring already creates its own main-route cycle; Cavern is already compact.
            if (layout == CaveLayout.Ring || layout == CaveLayout.Cavern) return;

            for (int i = 0; i <= spineIds.Count - 4; i++)
            {
                if (rng.NextDouble() >= CaveTuning.ExtraLoopChance) continue;

                var a = chambers[spineIds[i]];
                var mid = chambers[spineIds[i + 1]];
                var b = chambers[spineIds[i + 2]];

                float dx = b.X - a.X;
                float dz = b.Z - a.Z;
                float len = (float)Math.Sqrt(dx * dx + dz * dz);
                if (len < 1f) continue;

                float px = -dz / len;
                float pz = dx / len;
                float clearDist = EffectiveFootprintRadius(mid.Radius, mid.Kind) + CaveTuning.LoopSideClearance;

                (int X, int Z)? chosenWp = null;
                int bestSideScore = int.MinValue;

                for (int s = 0; s < 2; s++)
                {
                    int sign = s == 0 ? 1 : -1;
                    int wx = mid.X + (int)Math.Round(px * sign * clearDist, MidpointRounding.AwayFromZero);
                    int wz = mid.Z + (int)Math.Round(pz * sign * clearDist, MidpointRounding.AwayFromZero);
                    if (IsInMouthCorridor(wx, wz, 2f, DungeonRoomKind.Safe, chambers[0])) continue;

                    int minRoomMargin = int.MaxValue;
                    bool hitsChamber = false;
                    for (int c = 0; c < chambers.Count; c++)
                    {
                        var ch = chambers[c];
                        int ddx = wx - ch.X;
                        int ddz = wz - ch.Z;
                        int d = (int)Math.Sqrt(ddx * ddx + ddz * ddz) - (int)Math.Ceiling(EffectiveFootprintRadius(ch.Radius, ch.Kind));
                        int minClear = ch.Id == coreId ? CaveTuning.CoreExtraClearance : 3;
                        if (ch.Id != a.Id && ch.Id != b.Id && d < minClear) { hitsChamber = true; break; }
                        if (d < minRoomMargin) minRoomMargin = d;
                    }
                    if (hitsChamber) continue;

                    if (minRoomMargin > bestSideScore)
                    {
                        bestSideScore = minRoomMargin;
                        chosenWp = (wx, wz);
                    }
                }

                if (!chosenWp.HasValue) continue;

                if (spacing != CaveSpacing.Sprawling)
                {
                    var wp = chosenWp.Value;
                    double d1 = Math.Sqrt((wp.X - a.X) * (wp.X - a.X) + (wp.Z - a.Z) * (wp.Z - a.Z));
                    double d2 = Math.Sqrt((b.X - wp.X) * (b.X - wp.X) + (b.Z - wp.Z) * (b.Z - wp.Z));
                    double estLen = d1 + d2 - a.Radius - b.Radius;
                    if (estLen > CaveTuning.LongPassageCells - 4 && rng.NextDouble() >= CaveTuning.LongPassageChance)
                        continue;
                }

                edges.Add(new PlannedEdge
                {
                    From = a.Id,
                    To = b.Id,
                    IsSpine = false,
                    IsLoop = true,
                    Waypoint = chosenWp.Value,
                });
            }
        }

        static void MarkClosingForks(List<CaveChamber> chambers, List<PlannedEdge> edges, Random rng)
        {
            var outgoingSpineEdge = new Dictionary<int, int>();
            for (int e = 0; e < edges.Count; e++)
            {
                if (edges[e].IsSpine)
                    outgoingSpineEdge[edges[e].From] = e;
            }

            var usedSpineEdges = new HashSet<int>();
            int forks = 0;

            for (int e = 0; e < edges.Count && forks < CaveTuning.MaxClosingForks; e++)
            {
                var edge = edges[e];
                if (edge.IsSpine || edge.IsLoop) continue;
                if (!chambers[edge.To].DeadEnd) continue;
                if (!outgoingSpineEdge.TryGetValue(edge.From, out int spineEdgeIdx)) continue;
                if (usedSpineEdges.Contains(spineEdgeIdx)) continue;

                if (rng.NextDouble() < CaveTuning.ClosingForkChance)
                {
                    edge.Closes = true;
                    edge.PairedEdge = spineEdgeIdx;
                    edges[spineEdgeIdx].PairedEdge = e;
                    usedSpineEdges.Add(spineEdgeIdx);
                    forks++;
                }
            }
        }

        static bool HasClearanceWithNoise(
            int x,
            int z,
            float radius,
            DungeonRoomKind kind,
            (double P1, double P2, double P3) curNoise,
            List<CaveChamber> chambers,
            List<(double P1, double P2, double P3)> chamberNoises,
            int extraGap,
            int ignoreId)
        {
            float rMax = EffectiveFootprintRadius(radius, kind);
            for (int i = 0; i < chambers.Count; i++)
            {
                var o = chambers[i];
                int dx = x - o.X;
                int dz = z - o.Z;
                if (o.Id == ignoreId)
                {
                    float rO = LocalChamberRadius(o.Radius, o.Kind, chamberNoises[i], dx, dz);
                    float rC = LocalChamberRadius(radius, kind, curNoise, -dx, -dz);
                    float minAxis = rO + rC + 4f;
                    if (dx * dx + dz * dz < minAxis * minAxis) return false;
                    continue;
                }
                float minDist = rMax + EffectiveFootprintRadius(o.Radius, o.Kind) + extraGap;
                if (dx * dx + dz * dz < minDist * minDist) return false;
            }
            return true;
        }

        static bool HasClearance(int x, int z, float radius, DungeonRoomKind kind, List<CaveChamber> chambers, int extraGap, int ignoreId)
        {
            float rMax = EffectiveFootprintRadius(radius, kind);
            for (int i = 0; i < chambers.Count; i++)
            {
                var o = chambers[i];
                float minDist = rMax + EffectiveFootprintRadius(o.Radius, o.Kind) + (o.Id == ignoreId ? 2 : extraGap);
                int dx = x - o.X;
                int dz = z - o.Z;
                if (dx * dx + dz * dz < minDist * minDist) return false;
            }
            return true;
        }

        static void FitBounds(List<CaveChamber> chambers, List<PlannedEdge> edges, ref int width, ref int height)
        {
            int minX = int.MaxValue, maxX = int.MinValue;
            int minZ = int.MaxValue, maxZ = int.MinValue;

            for (int i = 0; i < chambers.Count; i++)
            {
                var c = chambers[i];
                int pad = (int)Math.Ceiling(EffectiveFootprintRadius(c.Radius, c.Kind)) + CaveTuning.RockMargin + 2;
                if (c.X - pad < minX) minX = c.X - pad;
                if (c.X + pad > maxX) maxX = c.X + pad;
                if (c.Z - pad < minZ) minZ = c.Z - pad;
                if (c.Z + pad > maxZ) maxZ = c.Z + pad;
            }
            for (int i = 0; i < edges.Count; i++)
            {
                if (!edges[i].Waypoint.HasValue) continue;
                var wp = edges[i].Waypoint.Value;
                int pad = CaveTuning.RockMargin + 4;
                if (wp.X - pad < minX) minX = wp.X - pad;
                if (wp.X + pad > maxX) maxX = wp.X + pad;
                if (wp.Z - pad < minZ) minZ = wp.Z - pad;
                if (wp.Z + pad > maxZ) maxZ = wp.Z + pad;
            }

            int shiftX = minX < 0 ? -minX : 0;
            int shiftZ = minZ < 0 ? -minZ : 0;
            if (shiftX != 0 || shiftZ != 0)
            {
                for (int i = 0; i < chambers.Count; i++)
                {
                    chambers[i].X += shiftX;
                    chambers[i].Z += shiftZ;
                }
                for (int i = 0; i < edges.Count; i++)
                {
                    if (edges[i].Waypoint.HasValue)
                        edges[i].Waypoint = (edges[i].Waypoint.Value.X + shiftX, edges[i].Waypoint.Value.Z + shiftZ);
                }
                maxX += shiftX;
                maxZ += shiftZ;
            }

            width = Math.Min(CaveTuning.MaxMapSide, Math.Max(width, maxX + 1));
            height = Math.Min(CaveTuning.MaxMapSide, Math.Max(height, maxZ + 1));

            for (int i = 0; i < chambers.Count; i++)
            {
                var c = chambers[i];
                int rCeil = (int)Math.Ceiling(EffectiveFootprintRadius(c.Radius, c.Kind)) + CaveTuning.RockMargin;
                if (width > rCeil * 2 + 1)
                    c.X = Math.Clamp(c.X, rCeil, width - 1 - rCeil);
                if (height > rCeil * 2 + 1)
                    c.Z = Math.Clamp(c.Z, rCeil, height - 1 - rCeil);
            }
        }

        static CaveMap AllocateMap(
            int seed,
            int width,
            int height,
            CaveLayout layout,
            CaveGirth girth,
            CaveSlope slope,
            CaveSpacing spacing,
            CaveTheme theme,
            List<CaveChamber> chambers,
            int coreId)
        {
            int count = width * height;
            var cells = new CaveCell[count];
            var biomes = new CaveBiome[count];
            var chamberGrid = new int[count];
            var heights = new float[count];
            for (int i = 0; i < count; i++) chamberGrid[i] = -1;

            var map = new CaveMap
            {
                Seed = seed,
                Width = width,
                Height = height,
                Layout = layout,
                Girth = girth,
                Slope = slope,
                Spacing = spacing,
                Theme = theme,
                Cells = cells,
                Biomes = biomes,
                ChamberGrid = chamberGrid,
                Heights = heights,
                Entrance = (chambers[0].X, 0),
                EntranceFacing = (0, 1),
                CoreChamberId = coreId,
            };
            map.Chambers.AddRange(chambers);
            return map;
        }

        static void CarveChamber(CaveMap map, CaveChamber c, (double P1, double P2, double P3) noise)
        {
            double p1 = noise.P1;
            double p2 = noise.P2;
            double p3 = noise.P3;

            int maxR = (int)Math.Ceiling(EffectiveFootprintRadius(c.Radius, c.Kind)) + 1;
            for (int dz = -maxR; dz <= maxR; dz++)
            {
                int gz = c.Z + dz;
                if (gz < CaveTuning.RockMargin || gz >= map.Height - CaveTuning.RockMargin) continue;
                for (int dx = -maxR; dx <= maxR; dx++)
                {
                    int gx = c.X + dx;
                    if (gx < CaveTuning.RockMargin || gx >= map.Width - CaveTuning.RockMargin) continue;

                    double dist = Math.Sqrt(dx * dx + dz * dz);
                    double angle = Math.Atan2(dz, dx);
                    double n = 0.50 * Math.Sin(2.0 * angle + p1)
                             + 0.30 * Math.Sin(3.0 * angle + p2)
                             + 0.20 * Math.Sin(5.0 * angle + p3);
                    double localR = c.Radius * (1.0 + CaveTuning.ChamberNoiseAmplitude * n);

                    bool inside = dist <= localR;
                    if (c.Kind == DungeonRoomKind.Combat &&
                        Math.Abs(dx) <= CaveTuning.CombatMinClearSquare &&
                        Math.Abs(dz) <= CaveTuning.CombatMinClearSquare)
                    {
                        inside = true;
                    }

                    if (inside)
                    {
                        int idx = gz * map.Width + gx;
                        map.Cells[idx] = CaveCell.Floor;
                        map.ChamberGrid[idx] = c.Id;
                    }
                }
            }
        }

        static void CarveMouth(CaveMap map, CaveChamber entranceChamber)
        {
            for (int z = 0; z <= entranceChamber.Z; z++)
            {
                for (int dx = -CaveTuning.MouthHalfWidth; dx <= CaveTuning.MouthHalfWidth; dx++)
                {
                    int x = entranceChamber.X + dx;
                    if (!map.InBounds(x, z)) continue;
                    int idx = z * map.Width + x;
                    map.Cells[idx] = CaveCell.Floor;
                    if (map.ChamberGrid[idx] < 0) map.ChamberGrid[idx] = entranceChamber.Id;
                }
            }
        }

        static void AssignPassageKinds(List<PlannedEdge> edges, int bossId, CaveLayout layout, CaveGirth girth, bool hasStream, Random rng)
        {
            var streamCandidates = new List<int>();
            for (int i = 0; i < edges.Count; i++)
            {
                var e = edges[i];
                bool touchesBoss = e.From == bossId || e.To == bossId;
                e.Kind = RollNonStreamKind(touchesBoss || layout == CaveLayout.Cavern, girth, rng);
                if (!touchesBoss) streamCandidates.Add(i);
            }

            if (!hasStream || edges.Count == 0) return;

            int startEdge = streamCandidates.Count > 0 ? streamCandidates[rng.Next(streamCandidates.Count)] : 0;
            edges[startEdge].Kind = PassageKind.Stream;

            int currentChamber = edges[startEdge].To;
            var visitedEdges = new HashSet<int> { startEdge };

            while (rng.NextDouble() < CaveTuning.StreamContinueChance)
            {
                var nextOptions = new List<int>();
                for (int i = 0; i < edges.Count; i++)
                {
                    if (visitedEdges.Contains(i)) continue;
                    var e = edges[i];
                    if (e.From == currentChamber || e.To == currentChamber)
                        nextOptions.Add(i);
                }
                if (nextOptions.Count == 0) break;
                int picked = nextOptions[rng.Next(nextOptions.Count)];
                edges[picked].Kind = PassageKind.Stream;
                visitedEdges.Add(picked);
                currentChamber = edges[picked].From == currentChamber ? edges[picked].To : edges[picked].From;
            }
        }

        static PassageKind RollNonStreamKind(bool disallowSqueeze, CaveGirth girth, Random rng)
        {
            double tubeW, canyonW, squeezeW;
            switch (girth)
            {
                case CaveGirth.Tight:
                    tubeW = CaveTuning.TightTubeWeight;
                    canyonW = CaveTuning.TightCanyonWeight;
                    squeezeW = disallowSqueeze ? 0.0 : CaveTuning.TightSqueezeWeight;
                    break;
                case CaveGirth.Wide:
                    tubeW = CaveTuning.WideTubeWeight;
                    canyonW = CaveTuning.WideCanyonWeight;
                    squeezeW = disallowSqueeze ? 0.0 : CaveTuning.WideSqueezeWeight;
                    break;
                default:
                    tubeW = CaveTuning.PassageTubeWeight;
                    canyonW = CaveTuning.PassageCanyonWeight;
                    squeezeW = disallowSqueeze ? 0.0 : CaveTuning.PassageSqueezeWeight;
                    break;
            }

            double total = tubeW + canyonW + squeezeW;
            double roll = rng.NextDouble() * total;
            if ((roll -= tubeW) < 0) return PassageKind.Tube;
            if ((roll -= canyonW) < 0) return PassageKind.Canyon;
            return PassageKind.Squeeze;
        }

        static void MarkChamberCentresAndMouthProtected(CaveMap map, List<CaveChamber> chambers, bool[] protectedGrid)
        {
            for (int i = 0; i < chambers.Count; i++)
            {
                var c = chambers[i];
                if (map.InBounds(c.X, c.Z))
                    protectedGrid[c.Z * map.Width + c.X] = true;
            }
            for (int z = 0; z <= chambers[0].Z; z++)
            {
                for (int dx = -CaveTuning.MouthHalfWidth; dx <= CaveTuning.MouthHalfWidth; dx++)
                {
                    int x = chambers[0].X + dx;
                    if (map.InBounds(x, z))
                        protectedGrid[z * map.Width + x] = true;
                }
            }
        }

        static CavePassage CarvePassage(
            CaveMap map,
            PlannedEdge edge,
            List<CaveChamber> chambers,
            int coreId,
            int tubeHalfWidth,
            bool isSprawling,
            bool[] centreProtected,
            bool[] squeezeWallProtected,
            Random rng)
        {
            var from = chambers[edge.From];
            var to = chambers[edge.To];
            bool touchingCore = edge.From == coreId || edge.To == coreId;
            int passageHalfWidth = tubeHalfWidth;
            if (edge.IsSpine && edge.Kind == PassageKind.Tube && !touchingCore &&
                rng.NextDouble() < CaveTuning.WidePassageChance)
            {
                passageHalfWidth = rng.Next(CaveTuning.WidePassageMinHalfWidth, CaveTuning.WidePassageMaxHalfWidth + 1);
            }

            var smoothPoints = BuildSmoothedPolyline(map, from, to, edge.Waypoint, chambers[coreId], touchingCore, isSprawling, rng);
            var fullPath = RasterizePolyline8Connected(map, smoothPoints);

            // Trim path to the outside span from From's edge to To's edge.
            int firstInTo = fullPath.Count - 1;
            for (int i = 0; i < fullPath.Count; i++)
            {
                if (map.ChamberAt(fullPath[i].X, fullPath[i].Z) == to.Id)
                {
                    firstInTo = i;
                    break;
                }
            }
            int lastInFrom = 0;
            for (int i = firstInTo - 1; i >= 0; i--)
            {
                if (map.ChamberAt(fullPath[i].X, fullPath[i].Z) == from.Id)
                {
                    lastInFrom = i;
                    break;
                }
            }

            var anchorA = fullPath[lastInFrom];
            var anchorB = fullPath[firstInTo];
            centreProtected[anchorA.Z * map.Width + anchorA.X] = true;
            centreProtected[anchorB.Z * map.Width + anchorB.X] = true;

            // Protect the 4-connected interior path from chamber centres to anchorA/anchorB so smoothing never severs doorways.
            ProtectChamberEntryPath(map, fullPath, 0, lastInFrom, centreProtected);
            ProtectChamberEntryPath(map, fullPath, firstInTo, fullPath.Count - 1, centreProtected);

            var passage = new CavePassage
            {
                From = edge.From,
                To = edge.To,
                OnSpine = edge.IsSpine,
                Kind = edge.Kind,
                Closes = edge.Closes,
                PairedPassage = edge.PairedEdge,
                HalfWidth = edge.Kind == PassageKind.Tube ? passageHalfWidth
                          : (edge.Kind == PassageKind.Stream ? tubeHalfWidth : 1),
            };

            for (int i = lastInFrom + 1; i < firstInTo; i++)
                passage.CentreLine.Add(fullPath[i]);

            int len = passage.CentreLine.Count;
            if (edge.Kind == PassageKind.Squeeze && len > 0)
            {
                passage.SqueezeLength = Math.Min(len, CaveTuning.SqueezeMaxLength);
                passage.SqueezeStart = (len - passage.SqueezeLength) / 2;
            }

            // Stamp round or 2-wide brush with explicit 4-connected diagonal fillers.
            var squeezeCells = new HashSet<(int X, int Z)>();
            for (int i = 0; i < len; i++)
            {
                var (x, z) = passage.CentreLine[i];
                centreProtected[z * map.Width + x] = true;

                var prevPt = i == 0 ? anchorA : passage.CentreLine[i - 1];
                int stepDx = x - prevPt.X;
                int stepDz = z - prevPt.Z;

                if (edge.Kind == PassageKind.Tube || edge.Kind == PassageKind.Stream)
                {
                    int diskHalfWidth = edge.Kind == PassageKind.Tube ? passageHalfWidth : tubeHalfWidth;
                    CarveRoundDisk(map, x, z, diskHalfWidth);
                    ProtectDiagonalFillers(map, prevPt.X, prevPt.Z, stepDx, stepDz, centreProtected);
                }
                else if (edge.Kind == PassageKind.Squeeze &&
                         i >= passage.SqueezeStart &&
                         i < passage.SqueezeStart + passage.SqueezeLength)
                {
                    CarveCell(map, x, z);
                    squeezeCells.Add((x, z));

                    // Bridge any diagonal step with a 4-connected filler cell so flood fills never break.
                    if (stepDx != 0 && stepDz != 0)
                    {
                        var filler = (prevPt.X + stepDx, prevPt.Z);
                        CarveCell(map, filler.Item1, filler.Item2);
                        centreProtected[filler.Item2 * map.Width + filler.Item1] = true;
                        squeezeCells.Add(filler);
                    }
                }
                else // Canyon (or Canyon ends of a long Squeeze passage)
                {
                    CarveRoundDisk(map, x, z, 1);
                    ProtectDiagonalFillers(map, prevPt.X, prevPt.Z, stepDx, stepDz, centreProtected);
                }
            }

            // Bridge diagonal jump into anchorB if the last cell was inside a Squeeze run.
            if (len > 0)
            {
                var lastPt = passage.CentreLine[len - 1];
                int bdx = anchorB.X - lastPt.X;
                int bdz = anchorB.Z - lastPt.Z;
                if (edge.Kind == PassageKind.Squeeze &&
                    passage.SqueezeStart + passage.SqueezeLength == len)
                {
                    if (bdx != 0 && bdz != 0)
                    {
                        var filler = (lastPt.X + bdx, lastPt.Z);
                        CarveCell(map, filler.Item1, filler.Item2);
                        centreProtected[filler.Item2 * map.Width + filler.Item1] = true;
                        squeezeCells.Add(filler);
                    }
                }
                else
                {
                    ProtectDiagonalFillers(map, lastPt.X, lastPt.Z, bdx, bdz, centreProtected);
                }
            }

            // Protect remaining rock walls adjacent to the 1-cell squeeze run from CA widening.
            foreach (var cell in squeezeCells)
            {
                for (int d = 0; d < CardDirs.Length; d++)
                {
                    int wx = cell.X + CardDirs[d].dx;
                    int wz = cell.Z + CardDirs[d].dz;
                    if (!squeezeCells.Contains((wx, wz)))
                        MarkWallProtected(map, wx, wz, squeezeWallProtected);
                }
            }

            // Ensure non-empty CentreLine fallback if two chambers somehow shared a border.
            if (passage.CentreLine.Count == 0)
            {
                int bdx = anchorB.X - anchorA.X;
                int bdz = anchorB.Z - anchorA.Z;
                if (bdx != 0 && bdz != 0)
                {
                    CarveCell(map, anchorA.X + bdx, anchorA.Z);
                    centreProtected[anchorA.Z * map.Width + (anchorA.X + bdx)] = true;
                }
                passage.CentreLine.Add(anchorB);
            }

            return passage;
        }

        static void ProtectChamberEntryPath(CaveMap map, List<(int X, int Z)> fullPath, int startIdx, int endIdx, bool[] centreProtected)
        {
            if (startIdx < 0 || endIdx >= fullPath.Count || startIdx > endIdx) return;
            for (int i = startIdx; i <= endIdx; i++)
            {
                var pt = fullPath[i];
                if (map.InBounds(pt.X, pt.Z))
                    centreProtected[pt.Z * map.Width + pt.X] = true;
                if (i > startIdx)
                {
                    var prev = fullPath[i - 1];
                    int dx = pt.X - prev.X;
                    int dz = pt.Z - prev.Z;
                    if (dx != 0 && dz != 0)
                    {
                        int fx = prev.X + dx;
                        int fz = prev.Z;
                        if (!map.Walkable(fx, fz))
                        {
                            if (map.Walkable(prev.X, prev.Z + dz))
                            {
                                fx = prev.X;
                                fz = prev.Z + dz;
                            }
                            else
                            {
                                CarveCell(map, fx, fz);
                            }
                        }
                        if (map.InBounds(fx, fz))
                            centreProtected[fz * map.Width + fx] = true;
                    }
                }
            }
        }

        static void ProtectDiagonalFillers(CaveMap map, int px, int pz, int stepDx, int stepDz, bool[] centreProtected)
        {
            if (stepDx == 0 || stepDz == 0) return;
            int fx1 = px + stepDx;
            int fz1 = pz;
            if (fx1 >= CaveTuning.RockMargin && fx1 < map.Width - CaveTuning.RockMargin &&
                fz1 >= CaveTuning.RockMargin && fz1 < map.Height - CaveTuning.RockMargin)
            {
                CarveCell(map, fx1, fz1);
                centreProtected[fz1 * map.Width + fx1] = true;
            }
            int fx2 = px;
            int fz2 = pz + stepDz;
            if (fx2 >= CaveTuning.RockMargin && fx2 < map.Width - CaveTuning.RockMargin &&
                fz2 >= CaveTuning.RockMargin && fz2 < map.Height - CaveTuning.RockMargin)
            {
                CarveCell(map, fx2, fz2);
                centreProtected[fz2 * map.Width + fx2] = true;
            }
        }

        static List<(int PocketId, int ParentA, int ParentB)> PlaceLongRunSidePockets(
            CaveMap map,
            int coreId,
            List<(double P1, double P2, double P3)> chamberNoises,
            bool[] centreProtected,
            bool[] squeezeWallProtected,
            Random rng)
        {
            var pocketParents = new List<(int PocketId, int ParentA, int ParentB)>();
            int initialPassages = map.Passages.Count;
            var core = map.Chambers[coreId];
            float coreAvoidR = EffectiveFootprintRadius(core.Radius, core.Kind) + CaveTuning.CoreExtraClearance;
            float coreAvoidR2 = coreAvoidR * coreAvoidR;

            for (int pIdx = 0; pIdx < initialPassages; pIdx++)
            {
                var p = map.Passages[pIdx];
                int len = p.CentreLine.Count;
                if (len <= CaveTuning.SidePocketMinPassageCells) continue;
                if (p.From == coreId || p.To == coreId) continue;
                if (rng.NextDouble() >= CaveTuning.SidePocketChance) continue;

                int midIdx = len / 2;
                int[] probeOffsets = { 0, -3, 3, -6, 6 };
                bool placed = false;

                for (int pr = 0; pr < probeOffsets.Length && !placed; pr++)
                {
                    int idx = Math.Clamp(midIdx + probeOffsets[pr], 3, len - 4);
                    if (p.Kind == PassageKind.Squeeze &&
                        idx >= p.SqueezeStart && idx < p.SqueezeStart + p.SqueezeLength)
                        continue;

                    var mid = p.CentreLine[idx];
                    var aPt = p.CentreLine[Math.Max(0, idx - 2)];
                    var bPt = p.CentreLine[Math.Min(len - 1, idx + 2)];
                    float tx = bPt.X - aPt.X;
                    float tz = bPt.Z - aPt.Z;
                    float tLen = (float)Math.Sqrt(tx * tx + tz * tz);
                    if (tLen < 0.5f) continue;

                    float px = -tz / tLen;
                    float pz = tx / tLen;
                    int firstSign = rng.Next(2) == 0 ? 1 : -1;
                    float pocketR = rng.Next(CaveTuning.SidePocketMinRadius, CaveTuning.SidePocketMaxRadius + 1);
                    int fpPad = (int)Math.Ceiling(EffectiveFootprintRadius(pocketR, DungeonRoomKind.Safe)) + 2;

                    for (int s = 0; s < 2 && !placed; s++)
                    {
                        int sign = s == 0 ? firstSign : -firstSign;
                        int stem = rng.Next(CaveTuning.SidePocketMinStem, CaveTuning.SidePocketMaxStem + 1);
                        float dist = pocketR + stem;
                        int nx = mid.X + (int)Math.Round(px * sign * dist, MidpointRounding.AwayFromZero);
                        int nz = mid.Z + (int)Math.Round(pz * sign * dist, MidpointRounding.AwayFromZero);

                        if (nx < CaveTuning.RockMargin + fpPad || nx >= map.Width - CaveTuning.RockMargin - fpPad) continue;
                        if (nz < CaveTuning.RockMargin + fpPad || nz >= map.Height - CaveTuning.RockMargin - fpPad) continue;
                        if (IsInMouthCorridor(nx, nz, pocketR, DungeonRoomKind.Safe, map.Chambers[0])) continue;
                        if (!HasClearanceFromCore(nx, nz, pocketR, DungeonRoomKind.Safe, core)) continue;
                        if (!HasClearance(nx, nz, pocketR, DungeonRoomKind.Safe, map.Chambers, CaveTuning.MinChamberClearance, -1)) continue;
                        if (!IsRockAreaClear(map, nx, nz, fpPad)) continue;

                        var stemLine = RasterizePolyline8Connected(map, new List<(float X, float Z)> { (mid.X, mid.Z), (nx, nz) });
                        if (!IsPocketStemClear(map, stemLine, pocketR, core, coreAvoidR2, squeezeWallProtected)) continue;

                        int pocketId = map.Chambers.Count;
                        var pocket = new CaveChamber
                        {
                            Id = pocketId,
                            Kind = DungeonRoomKind.Safe,
                            PlanRoom = -1,
                            X = nx,
                            Z = nz,
                            Radius = pocketR,
                            DeadEnd = true,
                            OnSpine = false,
                        };
                        var pNoise = RollChamberNoise(rng);
                        map.Chambers.Add(pocket);
                        chamberNoises.Add(pNoise);

                        CarveChamber(map, pocket, pNoise);
                        centreProtected[nz * map.Width + nx] = true;

                        var stemPassage = new CavePassage
                        {
                            From = p.From,
                            To = pocketId,
                            Kind = PassageKind.Tube,
                            HalfWidth = 1,
                        };

                        var prevStemPt = mid;
                        for (int k = 1; k < stemLine.Count; k++)
                        {
                            var pt = stemLine[k];
                            if (map.ChamberAt(pt.X, pt.Z) == pocketId) break;
                            CarveRoundDisk(map, pt.X, pt.Z, 1);
                            centreProtected[pt.Z * map.Width + pt.X] = true;
                            ProtectDiagonalFillers(map, prevStemPt.X, prevStemPt.Z, pt.X - prevStemPt.X, pt.Z - prevStemPt.Z, centreProtected);
                            stemPassage.CentreLine.Add(pt);
                            prevStemPt = pt;
                        }
                        if (stemPassage.CentreLine.Count == 0)
                        {
                            CarveRoundDisk(map, mid.X, mid.Z, 1);
                            stemPassage.CentreLine.Add(mid);
                        }

                        map.Passages.Add(stemPassage);
                        pocketParents.Add((pocketId, p.From, p.To));
                        placed = true;
                    }
                }
            }

            return pocketParents;
        }

        static bool IsPocketStemClear(
            CaveMap map,
            List<(int X, int Z)> stemLine,
            float pocketR,
            CaveChamber core,
            float coreAvoidR2,
            bool[] squeezeWallProtected)
        {
            for (int k = 1; k < stemLine.Count; k++)
            {
                var (sx, sz) = stemLine[k];
                if (sx < CaveTuning.RockMargin + 1 || sx >= map.Width - 1 - CaveTuning.RockMargin) return false;
                if (sz < CaveTuning.RockMargin + 1 || sz >= map.Height - 1 - CaveTuning.RockMargin) return false;

                float cdx = sx - core.X;
                float cdz = sz - core.Z;
                if (cdx * cdx + cdz * cdz < coreAvoidR2) return false;

                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = sx + dx;
                        int nz = sz + dz;
                        if (!map.InBounds(nx, nz)) return false;
                        int nIdx = nz * map.Width + nx;
                        if (map.ChamberGrid[nIdx] >= 0 || squeezeWallProtected[nIdx]) return false;
                    }
                }
            }
            return true;
        }

        static bool IsRockAreaClear(CaveMap map, int cx, int cz, int radius)
        {
            int r2 = radius * radius;
            for (int dz = -radius; dz <= radius; dz++)
            {
                int z = cz + dz;
                if (z < 0 || z >= map.Height) return false;
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int x = cx + dx;
                    if (x < 0 || x >= map.Width) return false;
                    if (dx * dx + dz * dz > r2) continue;
                    if (map.Cells[z * map.Width + x] != CaveCell.Rock) return false;
                }
            }
            return true;
        }

        static List<(float X, float Z)> BuildSmoothedPolyline(
            CaveMap map,
            CaveChamber from,
            CaveChamber to,
            (int X, int Z)? waypoint,
            CaveChamber core,
            bool touchingCore,
            bool isSprawling,
            Random rng)
        {
            var ctrl = new List<(float X, float Z)>();
            if (waypoint.HasValue)
            {
                AppendWobbledSegment((from.X, from.Z), (waypoint.Value.X, waypoint.Value.Z), map, from, to, core, touchingCore, isSprawling, ctrl, rng, includeStart: true);
                AppendWobbledSegment((waypoint.Value.X, waypoint.Value.Z), (to.X, to.Z), map, from, to, core, touchingCore, isSprawling, ctrl, rng, includeStart: false);
            }
            else
            {
                AppendWobbledSegment((from.X, from.Z), (to.X, to.Z), map, from, to, core, touchingCore, isSprawling, ctrl, rng, includeStart: true);
            }

            if (!touchingCore)
                DeflectPolylineAroundCore(ctrl, map, from, to, core);

            for (int round = 0; round < CaveTuning.PolylineChaikinRounds; round++)
            {
                if (ctrl.Count < 3) break;
                var next = new List<(float X, float Z)>(ctrl.Count * 2);
                next.Add(ctrl[0]);
                for (int i = 0; i < ctrl.Count - 1; i++)
                {
                    var a = ctrl[i];
                    var b = ctrl[i + 1];
                    next.Add((0.75f * a.X + 0.25f * b.X, 0.75f * a.Z + 0.25f * b.Z));
                    next.Add((0.25f * a.X + 0.75f * b.X, 0.25f * a.Z + 0.75f * b.Z));
                }
                next.Add(ctrl[ctrl.Count - 1]);
                ctrl = next;
            }

            if (!touchingCore)
                DeflectPolylineAroundCore(ctrl, map, from, to, core);

            return ctrl;
        }

        static void DeflectPolylineAroundCore(
            List<(float X, float Z)> points,
            CaveMap map,
            CaveChamber from,
            CaveChamber to,
            CaveChamber core)
        {
            float coreAvoidR = EffectiveFootprintRadius(core.Radius, core.Kind) + CaveTuning.CoreExtraClearance;
            float coreAvoidR2 = coreAvoidR * coreAvoidR;
            float fromR2 = (EffectiveFootprintRadius(from.Radius, from.Kind) + 1f) * (EffectiveFootprintRadius(from.Radius, from.Kind) + 1f);
            float toR2 = (EffectiveFootprintRadius(to.Radius, to.Kind) + 1f) * (EffectiveFootprintRadius(to.Radius, to.Kind) + 1f);
            float minBoundX = CaveTuning.RockMargin + 1;
            float maxBoundX = Math.Max(minBoundX, map.Width - 2 - CaveTuning.RockMargin);
            float minBoundZ = CaveTuning.RockMargin + 1;
            float maxBoundZ = Math.Max(minBoundZ, map.Height - 2 - CaveTuning.RockMargin);

            for (int i = 1; i < points.Count - 1; i++)
            {
                float px = points[i].X;
                float pz = points[i].Z;
                float fdx = px - from.X;
                float fdz = pz - from.Z;
                if (fdx * fdx + fdz * fdz <= fromR2) continue;
                float tdx = px - to.X;
                float tdz = pz - to.Z;
                if (tdx * tdx + tdz * tdz <= toR2) continue;

                float cdx = px - core.X;
                float cdz = pz - core.Z;
                float d2 = cdx * cdx + cdz * cdz;
                if (d2 >= coreAvoidR2) continue;

                float dist = (float)Math.Sqrt(d2);
                float nx = dist > 1e-4f ? cdx / dist : 1f;
                float nz = dist > 1e-4f ? cdz / dist : 0f;
                float pushedX = Math.Clamp(core.X + nx * coreAvoidR, minBoundX, maxBoundX);
                float pushedZ = Math.Clamp(core.Z + nz * coreAvoidR, minBoundZ, maxBoundZ);
                points[i] = (pushedX, pushedZ);
            }
        }

        static void AppendWobbledSegment(
            (float X, float Z) a,
            (float X, float Z) b,
            CaveMap map,
            CaveChamber from,
            CaveChamber to,
            CaveChamber core,
            bool touchingCore,
            bool isSprawling,
            List<(float X, float Z)> dst,
            Random rng,
            bool includeStart)
        {
            float dx = b.X - a.X;
            float dz = b.Z - a.Z;
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            int subdivs = Math.Max(2, (int)Math.Ceiling(dist / CaveTuning.PolylineSegmentSpan));
            float px = dist > 0.01f ? -dz / dist : 0f;
            float pz = dist > 0.01f ? dx / dist : 1f;
            float maxCap = isSprawling ? CaveTuning.SprawlingPolylineMaxWobble : CaveTuning.PolylineMaxWobble;
            float maxWobble = Math.Min(maxCap, dist * 0.16f);
            float coreAvoidR = EffectiveFootprintRadius(core.Radius, core.Kind) + CaveTuning.CoreExtraClearance;
            float fromR2 = (EffectiveFootprintRadius(from.Radius, from.Kind) + 1f) * (EffectiveFootprintRadius(from.Radius, from.Kind) + 1f);
            float toR2 = (EffectiveFootprintRadius(to.Radius, to.Kind) + 1f) * (EffectiveFootprintRadius(to.Radius, to.Kind) + 1f);

            if (includeStart) dst.Add(a);

            for (int i = 1; i < subdivs; i++)
            {
                float t = i / (float)subdivs;
                float envelope = (float)Math.Sin(t * Math.PI);
                float offset = (float)((rng.NextDouble() * 2.0 - 1.0) * maxWobble * envelope);
                float wx = a.X + dx * t + px * offset;
                float wz = a.Z + dz * t + pz * offset;

                if (!touchingCore)
                {
                    float fdx = wx - from.X;
                    float fdz = wz - from.Z;
                    float tdx = wx - to.X;
                    float tdz = wz - to.Z;
                    if (fdx * fdx + fdz * fdz > fromR2 && tdx * tdx + tdz * tdz > toR2)
                    {
                        float cdx = wx - core.X;
                        float cdz = wz - core.Z;
                        float cd2 = cdx * cdx + cdz * cdz;
                        if (cd2 < coreAvoidR * coreAvoidR)
                        {
                            float cDist = (float)Math.Sqrt(cd2);
                            float nx = cDist > 1e-4f ? cdx / cDist : (Math.Abs(px) + Math.Abs(pz) > 1e-4f ? px : 1f);
                            float nz = cDist > 1e-4f ? cdz / cDist : (Math.Abs(px) + Math.Abs(pz) > 1e-4f ? pz : 0f);
                            wx = core.X + nx * coreAvoidR;
                            wz = core.Z + nz * coreAvoidR;
                        }
                    }
                }

                wx = Math.Clamp(wx, CaveTuning.RockMargin + 1, map.Width - 2 - CaveTuning.RockMargin);
                wz = Math.Clamp(wz, CaveTuning.RockMargin + 1, map.Height - 2 - CaveTuning.RockMargin);
                dst.Add((wx, wz));
            }

            dst.Add(b);
        }

        static List<(int X, int Z)> RasterizePolyline8Connected(CaveMap map, List<(float X, float Z)> points)
        {
            var path = new List<(int X, int Z)>();
            if (points.Count == 0) return path;

            int cx = ClampCoordX(map, (int)Math.Round(points[0].X, MidpointRounding.AwayFromZero));
            int cz = ClampCoordZ(map, (int)Math.Round(points[0].Z, MidpointRounding.AwayFromZero));
            path.Add((cx, cz));

            for (int i = 1; i < points.Count; i++)
            {
                int tx = ClampCoordX(map, (int)Math.Round(points[i].X, MidpointRounding.AwayFromZero));
                int tz = ClampCoordZ(map, (int)Math.Round(points[i].Z, MidpointRounding.AwayFromZero));

                // Bresenham step produces an 8-connected line with no gaps.
                int dx = Math.Abs(tx - cx);
                int dz = Math.Abs(tz - cz);
                int sx = cx < tx ? 1 : -1;
                int sz = cz < tz ? 1 : -1;
                int err = dx - dz;

                while (cx != tx || cz != tz)
                {
                    int e2 = err * 2;
                    if (e2 > -dz) { err -= dz; cx += sx; }
                    if (e2 < dx) { err += dx; cz += sz; }
                    if (path[path.Count - 1] != (cx, cz))
                        path.Add((cx, cz));
                }
            }
            return path;
        }

        static int ClampCoordX(CaveMap map, int x) =>
            Math.Clamp(x, CaveTuning.RockMargin, Math.Max(CaveTuning.RockMargin, map.Width - 1 - CaveTuning.RockMargin));

        static int ClampCoordZ(CaveMap map, int z) =>
            Math.Clamp(z, CaveTuning.RockMargin, Math.Max(CaveTuning.RockMargin, map.Height - 1 - CaveTuning.RockMargin));

        static void CarveCell(CaveMap map, int x, int z)
        {
            if (x < CaveTuning.RockMargin || x >= map.Width - CaveTuning.RockMargin) return;
            if (z < CaveTuning.RockMargin || z >= map.Height - CaveTuning.RockMargin) return;
            int idx = z * map.Width + x;
            if (map.Cells[idx] == CaveCell.Rock)
                map.Cells[idx] = CaveCell.Floor;
        }

        static void CarveRoundDisk(CaveMap map, int cx, int cz, int radius)
        {
            // +0.5 radius squared guarantees a round shape AND includes ( +-1, 0 ) / ( 0, +-1 ) for 4-connectivity.
            float r2 = radius * radius + 0.5f;
            for (int dz = -radius; dz <= radius; dz++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dz * dz <= r2)
                        CarveCell(map, cx + dx, cz + dz);
                }
            }
        }

        static void MarkWallProtected(CaveMap map, int x, int z, bool[] wallProtected)
        {
            if (!map.InBounds(x, z)) return;
            int idx = z * map.Width + x;
            if (map.Cells[idx] == CaveCell.Rock)
                wallProtected[idx] = true;
        }

        static void ApplySmoothing(CaveMap map, int coreId, bool[] centreProtected, bool[] squeezeWallProtected)
        {
            int w = map.Width;
            int h = map.Height;
            var scratch = new CaveCell[map.Cells.Length];
            var core = map.Chambers[coreId];
            float coreNoBirthR = EffectiveFootprintRadius(core.Radius, core.Kind) + CaveTuning.CoreExtraClearance - CaveTuning.PocketStemCoreAvoidance;
            float coreNoBirthR2 = coreNoBirthR * coreNoBirthR;

            for (int pass = 0; pass < CaveTuning.CaveSmoothingPasses; pass++)
            {
                Array.Copy(map.Cells, scratch, map.Cells.Length);

                for (int z = CaveTuning.RockMargin; z < h - CaveTuning.RockMargin; z++)
                {
                    for (int x = CaveTuning.RockMargin; x < w - CaveTuning.RockMargin; x++)
                    {
                        int idx = z * w + x;
                        if (centreProtected[idx]) continue;

                        int floorNeighbours = CountFloorNeighbours8(map.Cells, w, x, z);
                        if (map.Cells[idx] == CaveCell.Rock)
                        {
                            if (!squeezeWallProtected[idx] && floorNeighbours >= CaveTuning.SmoothBirthNeighbours)
                            {
                                float cdx = x - core.X;
                                float cdz = z - core.Z;
                                if (cdx * cdx + cdz * cdz >= coreNoBirthR2)
                                    scratch[idx] = CaveCell.Floor;
                            }
                        }
                        else if (floorNeighbours < CaveTuning.SmoothSurviveMinNeighbours)
                        {
                            scratch[idx] = CaveCell.Rock;
                        }
                    }
                }

                Array.Copy(scratch, map.Cells, map.Cells.Length);
            }
        }

        static int CountFloorNeighbours8(CaveCell[] cells, int w, int x, int z)
        {
            int count = 0;
            for (int dz = -1; dz <= 1; dz++)
            {
                int row = (z + dz) * w;
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    if (cells[row + (x + dx)] != CaveCell.Rock) count++;
                }
            }
            return count;
        }

        static void EnsureCombatClearCore(CaveMap map, CaveChamber c)
        {
            int r = CaveTuning.CombatMinClearSquare;
            for (int dz = -r; dz <= r; dz++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = c.X + dx;
                    int z = c.Z + dz;
                    if (x < CaveTuning.RockMargin || x >= map.Width - CaveTuning.RockMargin) continue;
                    if (z < CaveTuning.RockMargin || z >= map.Height - CaveTuning.RockMargin) continue;
                    int idx = z * map.Width + x;
                    map.Cells[idx] = CaveCell.Floor;
                    if (map.ChamberGrid[idx] < 0) map.ChamberGrid[idx] = c.Id;
                }
            }
        }

        static void PlaceBreakdownBoulders(CaveMap map, CaveChamber c, bool[] centreProtected, Random rng)
        {
            int count = rng.Next(CaveTuning.BreakdownMinBoulders, CaveTuning.BreakdownMaxBoulders + 1);
            int placed = 0;

            for (int attempt = 0; attempt < count * 8 && placed < count; attempt++)
            {
                double angle = rng.NextDouble() * Math.PI * 2.0;
                double ratio = CaveTuning.BoulderMinRadiusRatio
                             + rng.NextDouble() * (CaveTuning.BoulderMaxRadiusRatio - CaveTuning.BoulderMinRadiusRatio);
                int bx = c.X + (int)Math.Round(Math.Cos(angle) * c.Radius * ratio, MidpointRounding.AwayFromZero);
                int bz = c.Z + (int)Math.Round(Math.Sin(angle) * c.Radius * ratio, MidpointRounding.AwayFromZero);

                if (!map.InBounds(bx, bz)) continue;
                int idx = bz * map.Width + bx;
                if (map.ChamberGrid[idx] != c.Id || map.Cells[idx] != CaveCell.Floor) continue;
                if (centreProtected[idx]) continue;

                if (Math.Abs(bx - c.X) <= CaveTuning.CombatMinClearSquare &&
                    Math.Abs(bz - c.Z) <= CaveTuning.CombatMinClearSquare)
                    continue;

                if (HasNearbyRockOrPassage(map, bx, bz, centreProtected)) continue;

                map.Cells[idx] = CaveCell.Rock;
                if (!ChamberRemainsConnected(map, c))
                    map.Cells[idx] = CaveCell.Floor;
                else
                    placed++;
            }
        }

        /// <summary>
        /// Places spread-out round rock pillars on a giant chamber's floor while keeping the combat square, passage mouths, and connectivity intact.
        /// </summary>
        static void PlaceGiantPillars(CaveMap map, CaveChamber c, bool[] centreProtected, Random rng)
        {
            var mouths = new List<(int X, int Z)>();
            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                if (p.CentreLine.Count == 0) continue;
                if (p.From == c.Id) mouths.Add(p.CentreLine[0]);
                if (p.To == c.Id) mouths.Add(p.CentreLine[p.CentreLine.Count - 1]);
            }

            int targetPillars = rng.Next(CaveTuning.GiantMinPillars, CaveTuning.GiantMaxPillars + 1);
            var placed = new List<(int X, int Z, int R)>(targetPillars);
            int clearPad = CaveTuning.CombatMinClearSquare + 1;

            for (int attempt = 0; attempt < targetPillars * 30 && placed.Count < targetPillars; attempt++)
            {
                int pr = rng.Next(CaveTuning.GiantPillarMinRadius, CaveTuning.GiantPillarMaxRadius + 1);
                double angle = rng.NextDouble() * Math.PI * 2.0;
                double minDist = clearPad + pr + 2;
                double maxDist = Math.Max(minDist + 1.0, c.Radius * 0.82 - pr);
                double dist = minDist + rng.NextDouble() * (maxDist - minDist);

                int px = c.X + (int)Math.Round(Math.Cos(angle) * dist, MidpointRounding.AwayFromZero);
                int pz = c.Z + (int)Math.Round(Math.Sin(angle) * dist, MidpointRounding.AwayFromZero);

                bool tooCloseToPillar = false;
                for (int i = 0; i < placed.Count; i++)
                {
                    int minGap = pr + placed[i].R + 4;
                    int pdx = px - placed[i].X;
                    int pdz = pz - placed[i].Z;
                    if (pdx * pdx + pdz * pdz < minGap * minGap) { tooCloseToPillar = true; break; }
                }
                if (tooCloseToPillar) continue;

                var blob = new List<int>();
                if (!CanPlaceGiantPillarAt(map, c, px, pz, pr, clearPad, mouths, centreProtected, blob))
                    continue;

                for (int i = 0; i < blob.Count; i++)
                    map.Cells[blob[i]] = CaveCell.Rock;

                if (ChamberRemainsConnected(map, c))
                    placed.Add((px, pz, pr));
                else
                    for (int i = 0; i < blob.Count; i++)
                        map.Cells[blob[i]] = CaveCell.Floor;
            }
        }

        static bool CanPlaceGiantPillarAt(
            CaveMap map,
            CaveChamber c,
            int px,
            int pz,
            int pr,
            int clearPad,
            List<(int X, int Z)> mouths,
            bool[] centreProtected,
            List<int> blobIndices)
        {
            int padR = pr + 1;
            int padR2 = padR * padR;
            int r2 = pr * pr;
            const int mouthClearSq = 16; // 4 cells from any passage mouth

            for (int dz = -padR; dz <= padR; dz++)
            {
                int z = pz + dz;
                if (z < CaveTuning.RockMargin || z >= map.Height - CaveTuning.RockMargin) return false;
                for (int dx = -padR; dx <= padR; dx++)
                {
                    int d2 = dx * dx + dz * dz;
                    if (d2 > padR2) continue;

                    int x = px + dx;
                    if (x < CaveTuning.RockMargin || x >= map.Width - CaveTuning.RockMargin) return false;

                    int idx = z * map.Width + x;
                    if (map.ChamberGrid[idx] != c.Id || map.Cells[idx] != CaveCell.Floor || centreProtected[idx])
                        return false;

                    if (Math.Abs(x - c.X) <= clearPad && Math.Abs(z - c.Z) <= clearPad)
                        return false;

                    for (int m = 0; m < mouths.Count; m++)
                    {
                        int mdx = x - mouths[m].X;
                        int mdz = z - mouths[m].Z;
                        if (mdx * mdx + mdz * mdz <= mouthClearSq) return false;
                    }

                    if (d2 <= r2)
                        blobIndices.Add(idx);
                }
            }
            return blobIndices.Count > 0;
        }

        static HashSet<int> BuildProtectedPassageAndCentreSet(CaveMap map)
        {
            int w = map.Width;
            int h = map.Height;
            var protectedSet = new HashSet<int>();

            if (map.InBounds(map.Entrance.X, map.Entrance.Z))
                protectedSet.Add(map.Entrance.Z * w + map.Entrance.X);

            if (map.Chambers.Count > 0)
            {
                var ent = map.Chambers[0];
                for (int z = 0; z <= ent.Z; z++)
                {
                    if (z < 0 || z >= h) continue;
                    for (int dx = -CaveTuning.MouthHalfWidth; dx <= CaveTuning.MouthHalfWidth; dx++)
                    {
                        int x = ent.X + dx;
                        if (x >= 0 && x < w)
                            protectedSet.Add(z * w + x);
                    }
                }
            }

            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var c = map.Chambers[i];
                if (map.InBounds(c.X, c.Z))
                    protectedSet.Add(c.Z * w + c.X);
            }

            for (int i = 0; i < map.Passages.Count; i++)
            {
                var cl = map.Passages[i].CentreLine;
                for (int j = 0; j < cl.Count; j++)
                {
                    var cur = cl[j];
                    if (map.InBounds(cur.X, cur.Z))
                        protectedSet.Add(cur.Z * w + cur.X);
                    if (j > 0)
                    {
                        var prev = cl[j - 1];
                        int dx = cur.X - prev.X;
                        int dz = cur.Z - prev.Z;
                        if (Math.Abs(dx) == 1 && Math.Abs(dz) == 1)
                        {
                            if (map.Walkable(cur.X, prev.Z))
                                protectedSet.Add(prev.Z * w + cur.X);
                            else if (map.Walkable(prev.X, cur.Z))
                                protectedSet.Add(cur.Z * w + prev.X);
                        }
                    }
                }
            }

            return protectedSet;
        }

        /// <summary>
        /// Places 1-cell-radius rock pillars in non-giant Combat and Boss chambers outside the clear square and passage mouths.
        /// </summary>
        static void PlaceCombatPillars(CaveMap map, CaveChamber c, HashSet<int> protectedCells, Random rng)
        {
            int targetPillars = c.Kind == DungeonRoomKind.Boss
                ? rng.Next(CaveTuning.BossMinPillars, CaveTuning.BossMaxPillars + 1)
                : rng.Next(CaveTuning.CombatMinPillars, CaveTuning.CombatMaxPillars + 1);
            int pr = CaveTuning.CombatPillarRadius;

            var mouths = new List<(int X, int Z, int ClearSq)>();
            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                if (p.CentreLine.Count == 0) continue;
                int clearR = Math.Max(3, (p.HalfWidth > 0 ? p.HalfWidth : 1) + 2);
                int clearSq = clearR * clearR;
                if (p.From == c.Id) mouths.Add((p.CentreLine[0].X, p.CentreLine[0].Z, clearSq));
                if (p.To == c.Id) mouths.Add((p.CentreLine[p.CentreLine.Count - 1].X, p.CentreLine[p.CentreLine.Count - 1].Z, clearSq));
            }

            int pad = (int)Math.Ceiling(EffectiveFootprintRadius(c.Radius, c.Kind));
            float innerSq = (0.8f * c.Radius) * (0.8f * c.Radius);

            var freeInner = new List<(int X, int Z)>();
            var freeOuter = new List<(int X, int Z)>();
            var wallInner = new List<(int X, int Z)>();
            var wallOuter = new List<(int X, int Z)>();
            var scratchBlob = new List<int>(8);

            for (int dz = -pad; dz <= pad; dz++)
            {
                int pz = c.Z + dz;
                for (int dx = -pad; dx <= pad; dx++)
                {
                    int px = c.X + dx;
                    scratchBlob.Clear();
                    if (!TryCollectCombatRockBlob(map, c, px, pz, pr, protectedCells, mouths, scratchBlob))
                        continue;

                    bool inner = false;
                    for (int k = 0; k < scratchBlob.Count; k++)
                    {
                        int bx = scratchBlob[k] % map.Width;
                        int bz = scratchBlob[k] / map.Width;
                        int cdx = bx - c.X;
                        int cdz = bz - c.Z;
                        if (cdx * cdx + cdz * cdz <= innerSq) { inner = true; break; }
                    }
                    bool freestanding = IsPillarFreestanding(map, px, pz, pr);

                    if (freestanding)
                        (inner ? freeInner : freeOuter).Add((px, pz));
                    else
                        (inner ? wallInner : wallOuter).Add((px, pz));
                }
            }

            ShuffleTuples(freeInner, rng);
            ShuffleTuples(freeOuter, rng);
            ShuffleTuples(wallInner, rng);
            ShuffleTuples(wallOuter, rng);

            var placed = new List<(int X, int Z)>(targetPillars);
            bool TryBucket(List<(int X, int Z)> bucket)
            {
                for (int i = 0; i < bucket.Count && placed.Count < targetPillars; i++)
                {
                    var (px, pz) = bucket[i];
                    bool tooClose = false;
                    for (int k = 0; k < placed.Count; k++)
                    {
                        int pdx = px - placed[k].X;
                        int pdz = pz - placed[k].Z;
                        if (pdx * pdx + pdz * pdz < 9) { tooClose = true; break; }
                    }
                    if (tooClose) continue;

                    scratchBlob.Clear();
                    if (!TryCollectCombatRockBlob(map, c, px, pz, pr, protectedCells, mouths, scratchBlob))
                        continue;

                    if (TryCommitChamberRockBlob(map, c, scratchBlob))
                        placed.Add((px, pz));
                }
                return placed.Count >= targetPillars;
            }

            // Place the first pillar within 0.8*Radius if possible (even wall-adjacent in small chambers), then fill remaining freestanding first.
            if (!TryBucket(freeInner) && placed.Count == 0)
                TryBucket(wallInner);
            if (placed.Count < targetPillars)
                TryBucket(freeOuter);
            if (placed.Count < targetPillars)
                TryBucket(wallInner);
            if (placed.Count < targetPillars)
                TryBucket(wallOuter);
        }

        /// <summary>
        /// Places an off-centre rock screen inside Combat and Boss chambers 2-4 cells past a spine passage entrance so straight sightlines are broken.
        /// </summary>
        static void PlaceEntranceScreens(CaveMap map, HashSet<int> protectedCells, Random rng)
        {
            var blob = new List<int>(16);

            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                if (!p.OnSpine || p.CentreLine.Count == 0) continue;

                var to = map.Chambers[p.To];
                if (to.Kind != DungeonRoomKind.Combat && to.Kind != DungeonRoomKind.Boss) continue;
                if (rng.NextDouble() >= CaveTuning.EntranceScreenChance) continue;

                var entry = p.CentreLine[p.CentreLine.Count - 1];
                var obs = p.CentreLine[Math.Max(0, p.CentreLine.Count - 4)];
                double dx = to.X - entry.X;
                double dz = to.Z - entry.Z;
                double len = Math.Sqrt(dx * dx + dz * dz);
                if (len < 1e-3) continue;

                double ux = dx / len;
                double uz = dz / len;
                double perpX = -uz;
                double perpZ = ux;

                int prefD = rng.Next(2, 5);
                int prefR = rng.Next(1, 3);
                int prefSide = rng.Next(2) == 0 ? 1 : -1;

                var obsWorld = map.CellToWorld(obs.X, obs.Z);
                var toWorld = map.CellToWorld(to.X, to.Z);

                int[] dists = { prefD, prefD == 2 ? 3 : 2, prefD == 4 ? 3 : 4 };
                int[] radii = { prefR, prefR == 1 ? 2 : 1 };
                int[] sides = { prefSide, -prefSide };

                bool placed = false;
                for (int ri = 0; ri < radii.Length && !placed; ri++)
                {
                    int r = radii[ri];
                    for (int di = 0; di < dists.Length && !placed; di++)
                    {
                        int d = dists[di];
                        for (int si = 0; si < sides.Length && !placed; si++)
                        {
                            int side = sides[si];
                            int bx = (int)Math.Round(entry.X + ux * d + perpX * side, MidpointRounding.AwayFromZero);
                            int bz = (int)Math.Round(entry.Z + uz * d + perpZ * side, MidpointRounding.AwayFromZero);

                            blob.Clear();
                            if (!TryCollectCombatRockBlob(map, to, bx, bz, r, protectedCells, null, blob))
                                continue;

                            for (int k = 0; k < blob.Count; k++)
                                map.Cells[blob[k]] = CaveCell.Rock;

                            bool valid = ChamberRemainsConnected(map, to)
                                      && ChamberPassagesReachCentre(map, to)
                                      && !CaveNav.ClearLine(map, obsWorld, toWorld);

                            if (valid)
                            {
                                placed = true;
                            }
                            else
                            {
                                for (int k = 0; k < blob.Count; k++)
                                    map.Cells[blob[k]] = CaveCell.Floor;
                            }
                        }
                    }
                }
            }
        }

        static bool TryCollectCombatRockBlob(
            CaveMap map,
            CaveChamber c,
            int bx,
            int bz,
            int radius,
            HashSet<int> protectedCells,
            List<(int X, int Z, int ClearSq)> mouths,
            List<int> blobIndices)
        {
            int r2 = radius * radius;
            for (int dz = -radius; dz <= radius; dz++)
            {
                int z = bz + dz;
                if (z < CaveTuning.RockMargin || z >= map.Height - CaveTuning.RockMargin) return false;
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dz * dz > r2) continue;
                    int x = bx + dx;
                    if (x < CaveTuning.RockMargin || x >= map.Width - CaveTuning.RockMargin) return false;
                    if (x == c.X && z == c.Z) return false;
                    if (Math.Abs(x - c.X) <= CaveTuning.CombatMinClearSquare &&
                        Math.Abs(z - c.Z) <= CaveTuning.CombatMinClearSquare)
                        return false;

                    int idx = z * map.Width + x;
                    if (map.ChamberGrid[idx] != c.Id || map.Cells[idx] != CaveCell.Floor || protectedCells.Contains(idx))
                        return false;

                    if (mouths != null)
                    {
                        for (int m = 0; m < mouths.Count; m++)
                        {
                            int mdx = x - mouths[m].X;
                            int mdz = z - mouths[m].Z;
                            if (mdx * mdx + mdz * mdz <= mouths[m].ClearSq) return false;
                        }
                    }

                    blobIndices.Add(idx);
                }
            }
            return blobIndices.Count > 0;
        }

        static bool IsPillarFreestanding(CaveMap map, int bx, int bz, int radius)
        {
            int padR = radius + 1;
            int padR2 = padR * padR;
            int r2 = radius * radius;
            for (int dz = -padR; dz <= padR; dz++)
            {
                int z = bz + dz;
                if (z < CaveTuning.RockMargin || z >= map.Height - CaveTuning.RockMargin) return false;
                for (int dx = -padR; dx <= padR; dx++)
                {
                    int d2 = dx * dx + dz * dz;
                    if (d2 <= r2 || d2 > padR2) continue;
                    int x = bx + dx;
                    if (x < CaveTuning.RockMargin || x >= map.Width - CaveTuning.RockMargin) return false;
                    if (!map.Walkable(x, z)) return false;
                }
            }
            return true;
        }

        static bool TryCommitChamberRockBlob(CaveMap map, CaveChamber c, List<int> blobIndices)
        {
            for (int i = 0; i < blobIndices.Count; i++)
                map.Cells[blobIndices[i]] = CaveCell.Rock;

            if (ChamberRemainsConnected(map, c) && ChamberPassagesReachCentre(map, c))
                return true;

            for (int i = 0; i < blobIndices.Count; i++)
                map.Cells[blobIndices[i]] = CaveCell.Floor;
            return false;
        }

        static bool ChamberPassagesReachCentre(CaveMap map, CaveChamber c)
        {
            int pad = (int)Math.Ceiling(EffectiveFootprintRadius(c.Radius, c.Kind)) + 4;
            int minX = Math.Max(0, c.X - pad);
            int maxX = Math.Min(map.Width - 1, c.X + pad);
            int minZ = Math.Max(0, c.Z - pad);
            int maxZ = Math.Min(map.Height - 1, c.Z + pad);

            var targets = new List<(int X, int Z)>();
            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                if (p.CentreLine.Count == 0) continue;
                if (map.Chambers[p.From].Secret || map.Chambers[p.To].Secret) continue;
                if (p.From == c.Id) targets.Add(p.CentreLine[0]);
                if (p.To == c.Id) targets.Add(p.CentreLine[p.CentreLine.Count - 1]);
            }
            if (targets.Count == 0) return true;

            for (int i = 0; i < targets.Count; i++)
            {
                minX = Math.Min(minX, targets[i].X);
                maxX = Math.Max(maxX, targets[i].X);
                minZ = Math.Min(minZ, targets[i].Z);
                maxZ = Math.Max(maxZ, targets[i].Z);
            }

            if (!map.Walkable(c.X, c.Z)) return false;
            var visited = new HashSet<int>();
            var queue = new Queue<(int X, int Z)>();
            visited.Add(c.Z * map.Width + c.X);
            queue.Enqueue((c.X, c.Z));

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                for (int d = 0; d < CardDirs.Length; d++)
                {
                    int nx = cx + CardDirs[d].dx;
                    int nz = cz + CardDirs[d].dz;
                    if (nx < minX || nx > maxX || nz < minZ || nz > maxZ) continue;
                    if (!map.Walkable(nx, nz)) continue;
                    int nIdx = nz * map.Width + nx;
                    if (!visited.Add(nIdx)) continue;
                    queue.Enqueue((nx, nz));
                }
            }

            for (int i = 0; i < targets.Count; i++)
            {
                if (!visited.Contains(targets[i].Z * map.Width + targets[i].X))
                    return false;
            }
            return true;
        }

        static void ShuffleTuples(List<(int X, int Z)> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        static bool HasNearbyRockOrPassage(CaveMap map, int x, int z, bool[] centreProtected)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = x + dx;
                    int nz = z + dz;
                    if (!map.InBounds(nx, nz)) return true;
                    int idx = nz * map.Width + nx;
                    if (map.Cells[idx] == CaveCell.Rock || centreProtected[idx]) return true;
                }
            }
            return false;
        }

        static bool ChamberRemainsConnected(CaveMap map, CaveChamber c)
        {
            int pad = (int)Math.Ceiling(EffectiveFootprintRadius(c.Radius, c.Kind)) + 2;
            int minX = Math.Max(0, c.X - pad);
            int maxX = Math.Min(map.Width - 1, c.X + pad);
            int minZ = Math.Max(0, c.Z - pad);
            int maxZ = Math.Min(map.Height - 1, c.Z + pad);

            int totalFloor = 0;
            for (int z = minZ; z <= maxZ; z++)
                for (int x = minX; x <= maxX; x++)
                {
                    int idx = z * map.Width + x;
                    if (map.ChamberGrid[idx] == c.Id && map.Cells[idx] != CaveCell.Rock)
                        totalFloor++;
                }

            if (totalFloor == 0) return false;

            var visited = new HashSet<int>();
            var queue = new Queue<(int X, int Z)>();
            int startIdx = c.Z * map.Width + c.X;
            visited.Add(startIdx);
            queue.Enqueue((c.X, c.Z));

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                for (int d = 0; d < CardDirs.Length; d++)
                {
                    int nx = cx + CardDirs[d].dx;
                    int nz = cz + CardDirs[d].dz;
                    if (nx < minX || nx > maxX || nz < minZ || nz > maxZ) continue;
                    int nIdx = nz * map.Width + nx;
                    if (map.ChamberGrid[nIdx] != c.Id || map.Cells[nIdx] == CaveCell.Rock || !visited.Add(nIdx)) continue;
                    queue.Enqueue((nx, nz));
                }
            }

            return visited.Count == totalFloor;
        }

        static void CarveStream(CaveMap map, List<int> streamPassageIndices, bool[] centreProtected, Random rng)
        {
            var orderedPassages = new List<CavePassage>(streamPassageIndices.Count);
            for (int i = 0; i < streamPassageIndices.Count; i++)
                orderedPassages.Add(map.Passages[streamPassageIndices[i]]);

            var firstPassage = orderedPassages[0];
            var startChamber = map.Chambers[firstPassage.From];

            if (firstPassage.CentreLine.Count > 0)
            {
                var pStart = firstPassage.CentreLine[0];
                int wallX = startChamber.X - Math.Sign(pStart.X - startChamber.X) * Math.Max(2, (int)startChamber.Radius - 1);
                int wallZ = startChamber.Z - Math.Sign(pStart.Z - startChamber.Z) * Math.Max(2, (int)startChamber.Radius - 1);
                if (wallX == startChamber.X && wallZ == startChamber.Z)
                    wallX = startChamber.X + Math.Max(2, (int)startChamber.Radius - 1);
                var wallSpot = FindWallAdjacentFloor(map, wallX, wallZ, startChamber);
                if (wallSpot.HasValue)
                    CarveWaterPathAvoidingCentre(map, wallSpot.Value, pStart, startChamber);
            }

            int currentChamberId = firstPassage.From;
            CavePassage prevPassage = null;
            for (int i = 0; i < orderedPassages.Count; i++)
            {
                var p = orderedPassages[i];
                bool forward = p.From == currentChamberId || (p.To != currentChamberId && i == 0);
                int enterId = forward ? p.From : p.To;
                int exitId = forward ? p.To : p.From;

                if (prevPassage != null && prevPassage.CentreLine.Count > 0 && p.CentreLine.Count > 0)
                {
                    var prevEnd = prevPassage.To == enterId
                        ? prevPassage.CentreLine[prevPassage.CentreLine.Count - 1]
                        : prevPassage.CentreLine[0];
                    var nextStart = forward ? p.CentreLine[0] : p.CentreLine[p.CentreLine.Count - 1];
                    CarveWaterPathAvoidingCentre(map, prevEnd, nextStart, map.Chambers[enterId]);
                }

                for (int c = 0; c < p.CentreLine.Count; c++)
                {
                    var (px, pz) = p.CentreLine[c];
                    map.Cells[pz * map.Width + px] = CaveCell.Water;
                    if (c > 0)
                    {
                        var prev = p.CentreLine[c - 1];
                        if (px != prev.X && pz != prev.Z && map.Walkable(px, prev.Z))
                            map.Cells[prev.Z * map.Width + px] = CaveCell.Water;
                    }
                }

                prevPassage = p;
                currentChamberId = exitId;
            }

            var endChamber = map.Chambers[currentChamberId];
            int poolR = rng.Next(CaveTuning.StreamEndPoolMinRadius, CaveTuning.StreamEndPoolMaxRadius + 1);
            var poolCentre = PickOffCentreSpot(map, endChamber, poolR + 1, centreProtected, rng);
            if (prevPassage != null && prevPassage.CentreLine.Count > 0)
            {
                var lastEnd = prevPassage.To == endChamber.Id
                    ? prevPassage.CentreLine[prevPassage.CentreLine.Count - 1]
                    : prevPassage.CentreLine[0];
                CarveWaterPathAvoidingCentre(map, lastEnd, poolCentre, endChamber);
            }
            StampPool(map, poolCentre.X, poolCentre.Z, poolR, endChamber, centreProtected);
        }

        static (int X, int Z)? FindWallAdjacentFloor(CaveMap map, int targetX, int targetZ, CaveChamber c)
        {
            int maxR = (int)Math.Ceiling(EffectiveFootprintRadius(c.Radius, c.Kind)) + 2;
            (int X, int Z)? best = null;
            int bestScore = int.MaxValue;

            for (int dz = -maxR; dz <= maxR; dz++)
            {
                int z = c.Z + dz;
                if (z <= 1 || z >= map.Height - 1) continue;
                for (int dx = -maxR; dx <= maxR; dx++)
                {
                    int x = c.X + dx;
                    if (x <= 1 || x >= map.Width - 1) continue;
                    if (x == c.X && z == c.Z) continue;
                    int idx = z * map.Width + x;
                    if (map.ChamberGrid[idx] != c.Id || map.Cells[idx] != CaveCell.Floor) continue;

                    bool touchesRock = false;
                    for (int d = 0; d < CardDirs.Length; d++)
                        if (map.Cell(x + CardDirs[d].dx, z + CardDirs[d].dz) == CaveCell.Rock)
                        { touchesRock = true; break; }
                    if (!touchesRock) continue;

                    int dist = (x - targetX) * (x - targetX) + (z - targetZ) * (z - targetZ);
                    if (dist < bestScore)
                    {
                        bestScore = dist;
                        best = (x, z);
                    }
                }
            }
            return best;
        }

        static void CarveWaterPathAvoidingCentre(CaveMap map, (int X, int Z) a, (int X, int Z) b, CaveChamber chamber)
        {
            var queue = new Queue<(int X, int Z)>();
            var parent = new Dictionary<int, int>();
            int w = map.Width;
            int startKey = a.Z * w + a.X;
            int goalKey = b.Z * w + b.X;
            parent[startKey] = -1;
            queue.Enqueue(a);

            int centreKey = chamber.Z * w + chamber.X;
            bool found = false;

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                int cKey = cz * w + cx;
                if (cKey == goalKey) { found = true; break; }

                for (int d = 0; d < CardDirs.Length; d++)
                {
                    int nx = cx + CardDirs[d].dx;
                    int nz = cz + CardDirs[d].dz;
                    if (!map.InBounds(nx, nz) || !map.Walkable(nx, nz)) continue;
                    int nKey = nz * w + nx;
                    if (nKey == centreKey || parent.ContainsKey(nKey)) continue;
                    parent[nKey] = cKey;
                    queue.Enqueue((nx, nz));
                }
            }

            if (!found) return;
            int cur = goalKey;
            while (cur >= 0)
            {
                int x = cur % w;
                int z = cur / w;
                if (x != chamber.X || z != chamber.Z)
                    map.Cells[cur] = CaveCell.Water;
                cur = parent[cur];
            }
        }

        static (int X, int Z) PickOffCentreSpot(CaveMap map, CaveChamber c, int minDistFromCentre, bool[] centreProtected, Random rng)
        {
            int maxR = Math.Max(minDistFromCentre, (int)Math.Floor(c.Radius * 0.75f));
            for (int attempt = 0; attempt < 20; attempt++)
            {
                double angle = rng.NextDouble() * Math.PI * 2.0;
                int px = c.X + (int)Math.Round(Math.Cos(angle) * maxR, MidpointRounding.AwayFromZero);
                int pz = c.Z + (int)Math.Round(Math.Sin(angle) * maxR, MidpointRounding.AwayFromZero);
                if (!map.InBounds(px, pz)) continue;
                int idx = pz * map.Width + px;
                if (map.ChamberGrid[idx] == c.Id && map.Cells[idx] != CaveCell.Rock && !centreProtected[idx])
                    return (px, pz);
            }
            return (c.X + 1 < map.Width && map.Walkable(c.X + 1, c.Z) ? c.X + 1 : c.X, c.Z);
        }

        static void CarveEdgePools(CaveMap map, List<CaveChamber> chambers, bool[] centreProtected, Random rng)
        {
            for (int i = 0; i < chambers.Count; i++)
            {
                var c = chambers[i];
                if (c.Kind == DungeonRoomKind.Boss) continue;
                if (c.Giant)
                {
                    if (rng.NextDouble() < CaveTuning.GiantLakeChance)
                        TryCarveGiantLake(map, c, centreProtected, rng);
                    continue;
                }
                if (rng.NextDouble() >= CaveTuning.PoolChance) continue;

                int poolR = c.Radius >= 4f
                    ? rng.Next(CaveTuning.EdgePoolMinRadius, CaveTuning.EdgePoolMaxRadius + 1)
                    : CaveTuning.EdgePoolMinRadius;
                var spot = PickOffCentreSpot(map, c, Math.Max(2, poolR + 1), centreProtected, rng);
                StampPool(map, spot.X, spot.Z, poolR, c, centreProtected);
            }
        }

        /// <summary>
        /// Places a single off-centre water lake inside a giant chamber without splitting its dry floor into extra components.
        /// </summary>
        static void TryCarveGiantLake(CaveMap map, CaveChamber c, bool[] centreProtected, Random rng)
        {
            int lakeR = rng.Next(CaveTuning.GiantLakeMinRadius, CaveTuning.GiantLakeMaxRadius + 1);
            int dryBefore = CountChamberDryFloorComponents(map, c);
            int minDist = CaveTuning.CombatMinClearSquare + lakeR + 2;
            double maxDist = Math.Max(minDist + 1.0, c.Radius * 0.72 - lakeR * 0.5);

            for (int attempt = 0; attempt < 24; attempt++)
            {
                double angle = rng.NextDouble() * Math.PI * 2.0;
                double dist = minDist + rng.NextDouble() * (maxDist - minDist);
                int px = c.X + (int)Math.Round(Math.Cos(angle) * dist, MidpointRounding.AwayFromZero);
                int pz = c.Z + (int)Math.Round(Math.Sin(angle) * dist, MidpointRounding.AwayFromZero);
                if (!map.InBounds(px, pz)) continue;

                int centreIdx = pz * map.Width + px;
                if (map.ChamberGrid[centreIdx] != c.Id || map.Cells[centreIdx] != CaveCell.Floor) continue;

                int minX = Math.Max(0, px - lakeR);
                int maxX = Math.Min(map.Width - 1, px + lakeR);
                int minZ = Math.Max(0, pz - lakeR);
                int maxZ = Math.Min(map.Height - 1, pz + lakeR);
                int boxW = maxX - minX + 1;
                int boxH = maxZ - minZ + 1;
                var prev = new CaveCell[boxW * boxH];
                for (int z = minZ; z <= maxZ; z++)
                {
                    for (int x = minX; x <= maxX; x++)
                        prev[(z - minZ) * boxW + (x - minX)] = map.Cells[z * map.Width + x];
                }

                StampPool(map, px, pz, lakeR, c, centreProtected);

                int stamped = 0;
                for (int z = minZ; z <= maxZ; z++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        if (prev[(z - minZ) * boxW + (x - minX)] == CaveCell.Floor &&
                            map.Cells[z * map.Width + x] == CaveCell.Water)
                            stamped++;
                    }
                }

                if (stamped >= lakeR * lakeR && CountChamberDryFloorComponents(map, c) <= dryBefore)
                    return;

                for (int z = minZ; z <= maxZ; z++)
                {
                    for (int x = minX; x <= maxX; x++)
                        map.Cells[z * map.Width + x] = prev[(z - minZ) * boxW + (x - minX)];
                }
            }
        }

        static int CountChamberDryFloorComponents(CaveMap map, CaveChamber c)
        {
            int pad = (int)Math.Ceiling(EffectiveFootprintRadius(c.Radius, c.Kind)) + 2;
            int minX = Math.Max(0, c.X - pad);
            int maxX = Math.Min(map.Width - 1, c.X + pad);
            int minZ = Math.Max(0, c.Z - pad);
            int maxZ = Math.Min(map.Height - 1, c.Z + pad);

            var visited = new HashSet<int>();
            var queue = new Queue<(int X, int Z)>();
            int components = 0;

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int startIdx = z * map.Width + x;
                    if (map.ChamberGrid[startIdx] != c.Id || map.Cells[startIdx] != CaveCell.Floor || !visited.Add(startIdx))
                        continue;

                    components++;
                    queue.Enqueue((x, z));
                    while (queue.Count > 0)
                    {
                        var (cx, cz) = queue.Dequeue();
                        for (int d = 0; d < CardDirs.Length; d++)
                        {
                            int nx = cx + CardDirs[d].dx;
                            int nz = cz + CardDirs[d].dz;
                            if (nx < minX || nx > maxX || nz < minZ || nz > maxZ) continue;
                            int nIdx = nz * map.Width + nx;
                            if (map.ChamberGrid[nIdx] != c.Id || map.Cells[nIdx] != CaveCell.Floor || !visited.Add(nIdx))
                                continue;
                            queue.Enqueue((nx, nz));
                        }
                    }
                }
            }
            return components;
        }

        static void StampPool(CaveMap map, int cx, int cz, int radius, CaveChamber c, bool[] centreProtected)
        {
            int r2 = radius * radius;
            for (int dz = -radius; dz <= radius; dz++)
            {
                int z = cz + dz;
                if (z < 0 || z >= map.Height) continue;
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int x = cx + dx;
                    if (x < 0 || x >= map.Width) continue;
                    if (dx * dx + dz * dz > r2) continue;
                    if (x == c.X && z == c.Z) continue;

                    int idx = z * map.Width + x;
                    if (map.ChamberGrid[idx] != c.Id) continue;
                    if (map.Cells[idx] == CaveCell.Rock) continue;
                    if (IsAdjacentToNonStreamPassageCentre(map, x, z, centreProtected)) continue;

                    map.Cells[idx] = CaveCell.Water;
                }
            }
        }

        static bool IsAdjacentToNonStreamPassageCentre(CaveMap map, int x, int z, bool[] centreProtected)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx;
                    int nz = z + dz;
                    if (!map.InBounds(nx, nz)) continue;
                    int idx = nz * map.Width + nx;
                    if (centreProtected[idx] && map.ChamberGrid[idx] < 0)
                        return true;
                }
            }
            return false;
        }

        struct DeferredFeatureSlot
        {
            public CaveFeatureKind PreferredKind;
            public int PassageIndex;
            public int CentreLineIndex;
            public int ChamberId;
            public bool NearWater;
            public bool DeadEnd;
            public double DistFromMouthNorm;
        }

        static List<DeferredFeatureSlot> PlanAndPlaceTerrainFeatures(
            CaveMap map,
            int coreId,
            int tubeHalfWidth,
            bool[] centreProtected,
            HashSet<int> stalagmiteCells,
            Random rng)
        {
            var deferred = new List<DeferredFeatureSlot>();
            var passageCentreCells = BuildRequiredWalkableSet(map);
            var chamberFloorCounts = new int[map.Chambers.Count];
            for (int i = 0; i < map.Cells.Length; i++)
            {
                if (map.Cells[i] != CaveCell.Rock && map.ChamberGrid[i] >= 0)
                    chamberFloorCounts[map.ChamberGrid[i]]++;
            }

            // 1. Features along every passage (~1 every FeatureEveryCells 12 cells, with seeded jitter).
            for (int pIdx = 0; pIdx < map.Passages.Count; pIdx++)
            {
                var p = map.Passages[pIdx];
                int len = p.CentreLine.Count;
                if (len < 4) continue;

                if (len > CaveTuning.MinLongFeaturePassageCells && rng.NextDouble() < CaveTuning.EmptyPassageChance)
                {
                    p.DeliberatelyEmpty = true;
                    continue;
                }

                int maxStart = Math.Max(3, Math.Min(len - 2, CaveTuning.FeatureEveryCells));
                int pos = rng.Next(2, maxStart);
                bool anyScheduled = false;

                while (pos < len - 1)
                {
                    anyScheduled = true;
                    ScheduleOrPlacePassageSlot(map, pIdx, pos, coreId, tubeHalfWidth, passageCentreCells,
                        stalagmiteCells, deferred, rng);
                    pos += rng.Next(CaveTuning.FeatureStepMin, CaveTuning.FeatureStepMax + 1);
                }

                if (!anyScheduled && len > CaveTuning.MinLongFeaturePassageCells)
                {
                    ScheduleOrPlacePassageSlot(map, pIdx, len / 2, coreId, tubeHalfWidth, passageCentreCells,
                        stalagmiteCells, deferred, rng);
                }
            }

            // 2. Features inside chambers larger than 60 cells (1 to 3).
            for (int cId = 0; cId < map.Chambers.Count; cId++)
            {
                if (chamberFloorCounts[cId] <= CaveTuning.ChamberFeatureMinCells) continue;
                var ch = map.Chambers[cId];
                if (ch.Giant)
                {
                    int stalClusters = rng.Next(CaveTuning.GiantMinStalagmites, CaveTuning.GiantMaxStalagmites + 1);
                    for (int s = 0; s < stalClusters; s++)
                        TryPlaceStalagmitesInChamber(map, ch, passageCentreCells, stalagmiteCells, rng);
                }

                int count = rng.Next(CaveTuning.ChamberMinFeatures, CaveTuning.ChamberMaxFeatures + 1);
                bool nearWater = HasWaterNearby(map, ch.X, ch.Z, (int)Math.Ceiling(ch.Radius) + 2);
                double distNorm = Math.Min(1.0, Math.Sqrt((ch.X - map.Entrance.X) * (ch.X - map.Entrance.X)
                                                        + (ch.Z - map.Entrance.Z) * (ch.Z - map.Entrance.Z))
                                             / CaveTuning.FeatureFarMouthDistance);

                for (int k = 0; k < count; k++)
                {
                    var excluded = new HashSet<CaveFeatureKind>
                    {
                        CaveFeatureKind.Alcove,
                        CaveFeatureKind.FallenRocks,
                        CaveFeatureKind.NarrowBridge,
                    };
                    if (ch.Giant) excluded.Add(CaveFeatureKind.Stalagmites);

                    bool resolved = false;
                    while (!resolved)
                    {
                        var kind = RollWeightedFeatureKind(nearWater, ch.DeadEnd, distNorm, allowBridge: false, excluded, rng);
                        if (kind == CaveFeatureKind.Stalagmites)
                        {
                            if (TryPlaceStalagmitesInChamber(map, ch, passageCentreCells, stalagmiteCells, rng))
                                resolved = true;
                            else
                                excluded.Add(CaveFeatureKind.Stalagmites);
                        }
                        else if (kind == CaveFeatureKind.DripPool)
                        {
                            if (TryPlaceDripPoolInChamber(map, ch, centreProtected, stalagmiteCells, rng))
                                resolved = true;
                            else
                                excluded.Add(CaveFeatureKind.DripPool);
                        }
                        else
                        {
                            deferred.Add(new DeferredFeatureSlot
                            {
                                PreferredKind = kind,
                                PassageIndex = -1,
                                CentreLineIndex = -1,
                                ChamberId = cId,
                                NearWater = nearWater,
                                DeadEnd = ch.DeadEnd,
                                DistFromMouthNorm = distNorm,
                            });
                            resolved = true;
                        }
                    }
                }
            }

            return deferred;
        }

        static void ScheduleOrPlacePassageSlot(
            CaveMap map,
            int pIdx,
            int pos,
            int coreId,
            int tubeHalfWidth,
            HashSet<int> passageCentreCells,
            HashSet<int> stalagmiteCells,
            List<DeferredFeatureSlot> deferred,
            Random rng)
        {
            var p = map.Passages[pIdx];
            var pt = p.CentreLine[pos];
            bool deadEnd = map.Chambers[p.From].DeadEnd || map.Chambers[p.To].DeadEnd;
            bool nearWater = p.Kind == PassageKind.Stream || HasWaterNearby(map, pt.X, pt.Z, CaveTuning.DripPoolNearWaterRadius);
            bool allowBridge = p.Kind != PassageKind.Squeeze && (p.Kind == PassageKind.Stream
                            || HasWaterNearby(map, pt.X, pt.Z, 3)
                            || (p.Kind == PassageKind.Tube && rng.NextDouble() < CaveTuning.BridgePoolChance));
            double distNorm = Math.Min(1.0, Math.Sqrt((pt.X - map.Entrance.X) * (pt.X - map.Entrance.X)
                                                    + (pt.Z - map.Entrance.Z) * (pt.Z - map.Entrance.Z))
                                         / CaveTuning.FeatureFarMouthDistance);

            var excluded = new HashSet<CaveFeatureKind>();
            if (!allowBridge) excluded.Add(CaveFeatureKind.NarrowBridge);
            if (p.Kind == PassageKind.Squeeze || p.Kind == PassageKind.Stream)
                excluded.Add(CaveFeatureKind.FallenRocks);

            while (true)
            {
                var kind = RollWeightedFeatureKind(nearWater, deadEnd, distNorm, allowBridge, excluded, rng);
                if (kind == CaveFeatureKind.Alcove)
                {
                    int alcoveTubeHalfWidth = p.HalfWidth > 0 ? p.HalfWidth : tubeHalfWidth;
                    if (TryPlaceAlcove(map, pIdx, pos, coreId, alcoveTubeHalfWidth, rng)) return;
                    excluded.Add(CaveFeatureKind.Alcove);
                }
                else if (kind == CaveFeatureKind.Stalagmites)
                {
                    if (TryPlaceStalagmitesInPassage(map, pIdx, pos, passageCentreCells, stalagmiteCells, rng)) return;
                    excluded.Add(CaveFeatureKind.Stalagmites);
                }
                else if (kind == CaveFeatureKind.FallenRocks)
                {
                    if (TryPlaceFallenRocks(map, pIdx, pos, passageCentreCells, stalagmiteCells, rng)) return;
                    excluded.Add(CaveFeatureKind.FallenRocks);
                }
                else if (kind == CaveFeatureKind.DripPool)
                {
                    if (TryPlaceDripPoolInPassage(map, pIdx, pos, stalagmiteCells, rng)) return;
                    excluded.Add(CaveFeatureKind.DripPool);
                }
                else if (kind == CaveFeatureKind.NarrowBridge)
                {
                    if (TryPlaceNarrowBridge(map, pIdx, pos, stalagmiteCells, rng)) return;
                    excluded.Add(CaveFeatureKind.NarrowBridge);
                }
                else
                {
                    deferred.Add(new DeferredFeatureSlot
                    {
                        PreferredKind = kind,
                        PassageIndex = pIdx,
                        CentreLineIndex = pos,
                        ChamberId = -1,
                        NearWater = nearWater,
                        DeadEnd = deadEnd,
                        DistFromMouthNorm = distNorm,
                    });
                    return;
                }
            }
        }

        static CaveFeatureKind RollWeightedFeatureKind(
            bool nearWater,
            bool deadEnd,
            double distFromMouthNorm,
            bool allowBridge,
            HashSet<CaveFeatureKind> excluded,
            Random rng)
        {
            double total = 0;
            var weights = new double[CaveTuning.FeatureBaseWeights.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                var kind = (CaveFeatureKind)i;
                if (excluded.Contains(kind)) continue;
                if (kind == CaveFeatureKind.NarrowBridge && !allowBridge) continue;

                double w = CaveTuning.FeatureBaseWeights[i];
                if (kind == CaveFeatureKind.Bones || kind == CaveFeatureKind.Webs)
                {
                    w *= 1.0 + CaveTuning.FeatureFarBonesWebsBonus * distFromMouthNorm;
                    if (deadEnd) w *= CaveTuning.FeatureDeadEndBonus;
                }
                else if (kind == CaveFeatureKind.DripPool && nearWater)
                {
                    w *= CaveTuning.FeatureNearWaterDripMultiplier;
                }
                else if (kind == CaveFeatureKind.PuzzleSpot && deadEnd)
                {
                    w *= 1.5;
                }

                weights[i] = w;
                total += w;
            }

            if (total <= 0) return CaveFeatureKind.Bones;
            double roll = rng.NextDouble() * total;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0) continue;
                if ((roll -= weights[i]) < 0) return (CaveFeatureKind)i;
            }
            return CaveFeatureKind.Bones;
        }

        static bool HasWaterNearby(CaveMap map, int cx, int cz, int radius)
        {
            int r2 = radius * radius;
            for (int dz = -radius; dz <= radius; dz++)
            {
                int z = cz + dz;
                if (z < 0 || z >= map.Height) continue;
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int x = cx + dx;
                    if (x < 0 || x >= map.Width || dx * dx + dz * dz > r2) continue;
                    if (map.Cells[z * map.Width + x] == CaveCell.Water) return true;
                }
            }
            return false;
        }

        static bool TryPlaceAlcove(CaveMap map, int pIdx, int pos, int coreId, int tubeHalfWidth, Random rng)
        {
            var p = map.Passages[pIdx];
            int len = p.CentreLine.Count;
            if (len < 6 || pos < 2 || pos > len - 3) return false;
            if (p.Kind == PassageKind.Squeeze && pos >= p.SqueezeStart - 1 && pos <= p.SqueezeStart + p.SqueezeLength)
                return false;

            var pt = p.CentreLine[pos];
            var aPt = p.CentreLine[Math.Max(0, pos - 2)];
            var bPt = p.CentreLine[Math.Min(len - 1, pos + 2)];
            float tx = bPt.X - aPt.X;
            float tz = bPt.Z - aPt.Z;
            float tLen = (float)Math.Sqrt(tx * tx + tz * tz);
            if (tLen < 0.5f) return false;

            float px = -tz / tLen;
            float pz = tx / tLen;
            int radius = rng.Next(CaveTuning.AlcoveMinRadius, CaveTuning.AlcoveMaxRadius + 1);
            int firstSign = rng.Next(2) == 0 ? 1 : -1;

            for (int s = 0; s < 2; s++)
            {
                int sign = s == 0 ? firstSign : -firstSign;
                int dist = tubeHalfWidth + radius;
                int ax = pt.X + (int)Math.Round(px * sign * dist, MidpointRounding.AwayFromZero);
                int az = pt.Z + (int)Math.Round(pz * sign * dist, MidpointRounding.AwayFromZero);

                if (ax < CaveTuning.RockMargin + radius + 1 || ax >= map.Width - CaveTuning.RockMargin - radius - 1) continue;
                if (az < CaveTuning.RockMargin + radius + 1 || az >= map.Height - CaveTuning.RockMargin - radius - 1) continue;
                if (map.Cell(ax, az) != CaveCell.Rock) continue;

                if (!IsAlcoveClearOfOtherAreas(map, ax, az, radius, p, pos, tubeHalfWidth)) continue;

                CarveRoundDisk(map, ax, az, radius);
                map.Features.Add(new CaveFeature
                {
                    Kind = CaveFeatureKind.Alcove,
                    X = ax,
                    Z = az,
                    PassageIndex = pIdx,
                    ChamberId = -1,
                });
                return true;
            }
            return false;
        }

        static bool IsAlcoveClearOfOtherAreas(CaveMap map, int ax, int az, int radius, CavePassage p, int pos, int tubeHalfWidth)
        {
            int checkR = radius + 2;
            int checkR2 = checkR * checkR;
            int rockCount = 0;
            int minSeg = Math.Max(0, pos - 3);
            int maxSeg = Math.Min(p.CentreLine.Count - 1, pos + 3);
            int allowWalkDistSq = (tubeHalfWidth + 2) * (tubeHalfWidth + 2);

            for (int dz = -checkR; dz <= checkR; dz++)
            {
                int z = az + dz;
                if (z < CaveTuning.RockMargin || z >= map.Height - CaveTuning.RockMargin) return false;
                for (int dx = -checkR; dx <= checkR; dx++)
                {
                    int x = ax + dx;
                    if (x < CaveTuning.RockMargin || x >= map.Width - CaveTuning.RockMargin) return false;
                    if (dx * dx + dz * dz > checkR2) continue;
                    int idx = z * map.Width + x;
                    if (map.ChamberGrid[idx] >= 0) return false;

                    if (map.Cells[idx] == CaveCell.Rock)
                    {
                        if (dx * dx + dz * dz <= radius * radius) rockCount++;
                        continue;
                    }

                    bool nearCurrentSegment = false;
                    for (int k = minSeg; k <= maxSeg; k++)
                    {
                        int sdx = x - p.CentreLine[k].X;
                        int sdz = z - p.CentreLine[k].Z;
                        if (sdx * sdx + sdz * sdz <= allowWalkDistSq) { nearCurrentSegment = true; break; }
                    }
                    if (!nearCurrentSegment) return false;
                }
            }
            return rockCount >= 4;
        }

        static bool TryPlaceStalagmitesInChamber(
            CaveMap map,
            CaveChamber ch,
            HashSet<int> passageCentreCells,
            HashSet<int> stalagmiteCells,
            Random rng)
        {
            var candidates = new List<(int X, int Z)>();
            int pad = (int)Math.Ceiling(EffectiveFootprintRadius(ch.Radius, ch.Kind)) + 1;
            int minX = Math.Max(CaveTuning.RockMargin + 1, ch.X - pad);
            int maxX = Math.Min(map.Width - 2 - CaveTuning.RockMargin, ch.X + pad);
            int minZ = Math.Max(CaveTuning.RockMargin + 1, ch.Z - pad);
            int maxZ = Math.Min(map.Height - 2 - CaveTuning.RockMargin, ch.Z + pad);

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int idx = z * map.Width + x;
                    if (map.ChamberGrid[idx] != ch.Id) continue;
                    if (ch.Kind == DungeonRoomKind.Combat &&
                        Math.Abs(x - ch.X) <= CaveTuning.CombatMinClearSquare &&
                        Math.Abs(z - ch.Z) <= CaveTuning.CombatMinClearSquare)
                        continue;
                    if (Math.Abs(x - ch.X) <= 1 && Math.Abs(z - ch.Z) <= 1) continue;
                    if (Math.Abs(x - map.Entrance.X) <= 2 && Math.Abs(z - map.Entrance.Z) <= 2) continue;
                    if (passageCentreCells.Contains(idx) || stalagmiteCells.Contains(idx)) continue;
                    if (!All8NeighboursFloor(map, x, z)) continue;
                    candidates.Add((x, z));
                }
            }

            return CommitStalagmitesFromCandidates(map, candidates, -1, ch.Id, stalagmiteCells, rng);
        }

        static bool TryPlaceStalagmitesInPassage(
            CaveMap map,
            int pIdx,
            int pos,
            HashSet<int> passageCentreCells,
            HashSet<int> stalagmiteCells,
            Random rng)
        {
            var p = map.Passages[pIdx];
            if (p.Kind != PassageKind.Tube && p.Kind != PassageKind.Stream) return false;
            if (p.CentreLine.Count == 0) return false;

            var pt = p.CentreLine[Math.Clamp(pos, 0, p.CentreLine.Count - 1)];
            var candidates = new List<(int X, int Z)>();
            var seen = new HashSet<int>();
            const int localSearchR = 5;

            CollectPassageStalagmiteCandidatesAround(map, pt.X, pt.Z, localSearchR, passageCentreCells, stalagmiteCells, seen, candidates);
            if (CommitStalagmitesFromCandidates(map, candidates, pIdx, -1, stalagmiteCells, rng))
                return true;

            // Widen the search along the whole passage so wide bends or wide sections away from pos are still found.
            const int wideSearchR = 3;
            for (int i = 0; i < p.CentreLine.Count; i++)
            {
                var cPt = p.CentreLine[i];
                CollectPassageStalagmiteCandidatesAround(map, cPt.X, cPt.Z, wideSearchR, passageCentreCells, stalagmiteCells, seen, candidates);
            }
            return CommitStalagmitesFromCandidates(map, candidates, pIdx, -1, stalagmiteCells, rng);
        }

        static void CollectPassageStalagmiteCandidatesAround(
            CaveMap map,
            int cx,
            int cz,
            int radius,
            HashSet<int> passageCentreCells,
            HashSet<int> stalagmiteCells,
            HashSet<int> seen,
            List<(int X, int Z)> candidates)
        {
            for (int dz = -radius; dz <= radius; dz++)
            {
                int z = cz + dz;
                if (z < CaveTuning.RockMargin + 1 || z >= map.Height - 1 - CaveTuning.RockMargin) continue;
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int x = cx + dx;
                    if (x < CaveTuning.RockMargin + 1 || x >= map.Width - 1 - CaveTuning.RockMargin) continue;
                    int idx = z * map.Width + x;
                    if (!seen.Add(idx)) continue;
                    if (map.ChamberGrid[idx] >= 0) continue;
                    if (passageCentreCells.Contains(idx) || stalagmiteCells.Contains(idx)) continue;
                    if (Math.Abs(x - map.Entrance.X) <= 2 && Math.Abs(z - map.Entrance.Z) <= 2) continue;
                    if (!All8NeighboursFloor(map, x, z)) continue;
                    candidates.Add((x, z));
                }
            }
        }

        static bool CommitStalagmitesFromCandidates(
            CaveMap map,
            List<(int X, int Z)> candidates,
            int pIdx,
            int chamberId,
            HashSet<int> stalagmiteCells,
            Random rng)
        {
            if (candidates.Count < CaveTuning.StalagmiteMinCells) return false;
            int targetCount = rng.Next(CaveTuning.StalagmiteMinCells, CaveTuning.StalagmiteMaxCells + 1);
            var picked = new List<(int X, int Z)>(targetCount);

            // Shuffle candidate list and pick cells spaced by Chebyshev >= 2 so each is a single Rock cell surrounded by floor.
            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = tmp;
            }

            for (int i = 0; i < candidates.Count && picked.Count < targetCount; i++)
            {
                var c = candidates[i];
                bool tooClose = false;
                for (int k = 0; k < picked.Count; k++)
                {
                    if (Math.Abs(c.X - picked[k].X) <= 1 && Math.Abs(c.Z - picked[k].Z) <= 1)
                    { tooClose = true; break; }
                }
                if (!tooClose) picked.Add(c);
            }

            if (picked.Count < CaveTuning.StalagmiteMinCells) return false;

            for (int i = 0; i < picked.Count; i++)
                map.Cells[picked[i].Z * map.Width + picked[i].X] = CaveCell.Rock;

            var visited = FloodFill(map, map.Entrance, blockedChamberId: -1);
            bool ok = AllChambersAndPassagesReached(map, visited);
            if (ok)
            {
                // Verify the 8 surrounding cells remain Floor now that picked[i] itself is Rock.
                for (int i = 0; i < picked.Count; i++)
                {
                    if (!HasAll8NeighboursFloor(map, picked[i].X, picked[i].Z))
                    { ok = false; break; }
                }
            }

            if (!ok)
            {
                for (int i = 0; i < picked.Count; i++)
                    map.Cells[picked[i].Z * map.Width + picked[i].X] = CaveCell.Floor;
                return false;
            }

            var feature = new CaveFeature
            {
                Kind = CaveFeatureKind.Stalagmites,
                X = picked[0].X,
                Z = picked[0].Z,
                PassageIndex = pIdx,
                ChamberId = chamberId,
            };
            for (int i = 0; i < picked.Count; i++)
            {
                stalagmiteCells.Add(picked[i].Z * map.Width + picked[i].X);
                feature.Cells.Add(picked[i]);
            }
            map.Features.Add(feature);
            return true;
        }

        static bool HasAll8NeighboursFloor(CaveMap map, int x, int z)
        {
            for (int d = 0; d < Dir8.Length; d++)
            {
                if (map.Cell(x + Dir8[d].dx, z + Dir8[d].dz) != CaveCell.Floor)
                    return false;
            }
            return true;
        }

        static bool All8NeighboursFloor(CaveMap map, int x, int z) =>
            map.Cell(x, z) == CaveCell.Floor && HasAll8NeighboursFloor(map, x, z);

        static bool HasAdjacentStalagmite(CaveMap map, int x, int z, HashSet<int> stalagmiteCells)
        {
            if (stalagmiteCells.Count == 0) return false;
            for (int dz = -1; dz <= 1; dz++)
            {
                int nz = z + dz;
                if (nz < 0 || nz >= map.Height) continue;
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx;
                    if (nx < 0 || nx >= map.Width) continue;
                    if (stalagmiteCells.Contains(nz * map.Width + nx)) return true;
                }
            }
            return false;
        }

        static bool TryPlaceFallenRocks(CaveMap map, int pIdx, int pos, HashSet<int> passageCentreCells, HashSet<int> stalagmiteCells, Random rng)
        {
            var p = map.Passages[pIdx];
            int len = p.CentreLine.Count;
            if (len < 6 || p.Kind == PassageKind.Squeeze || p.Kind == PassageKind.Stream) return false;

            int patchLen = rng.Next(CaveTuning.FallenRocksMinLength, CaveTuning.FallenRocksMaxLength + 1);
            int maxStart = len - 2 - patchLen;
            if (maxStart < 2) return false;
            int startIdx = Math.Clamp(pos, 2, maxStart);
            if (startIdx + patchLen + 1 >= len) return false;

            var strip = new List<(int X, int Z)>();
            var stripSet = new HashSet<int>();
            for (int k = 0; k < patchLen; k++)
            {
                var cur = p.CentreLine[startIdx + k];
                if (map.ChamberAt(cur.X, cur.Z) >= 0 || map.Cell(cur.X, cur.Z) != CaveCell.Floor) return false;
                if (k > 0)
                {
                    var prev = p.CentreLine[startIdx + k - 1];
                    if (cur.X != prev.X && cur.Z != prev.Z)
                    {
                        var filler = (prev.X + (cur.X - prev.X), prev.Z);
                        if (map.ChamberAt(filler.Item1, filler.Item2) >= 0 || !map.Walkable(filler.Item1, filler.Item2))
                            return false;
                        strip.Add(filler);
                        stripSet.Add(filler.Item2 * map.Width + filler.Item1);
                    }
                }
                strip.Add(cur);
                stripSet.Add(cur.Z * map.Width + cur.X);
            }

            // Protect entry and exit bridge cells around the strip so connectivity stays intact.
            var entryPt = p.CentreLine[startIdx - 1];
            var exitPt = p.CentreLine[startIdx + patchLen];
            var protectedSet = new HashSet<int>(stripSet)
            {
                entryPt.Z * map.Width + entryPt.X,
                exitPt.Z * map.Width + exitPt.X,
            };
            if (entryPt.X != strip[0].X && entryPt.Z != strip[0].Z)
            {
                int fx = entryPt.X + (strip[0].X - entryPt.X);
                protectedSet.Add(entryPt.Z * map.Width + fx);
            }
            var lastStrip = strip[strip.Count - 1];
            if (exitPt.X != lastStrip.X && exitPt.Z != lastStrip.Z)
            {
                int fx = lastStrip.X + (exitPt.X - lastStrip.X);
                protectedSet.Add(lastStrip.Z * map.Width + fx);
            }

            var modified = new List<(int Idx, CaveCell Prev)>();
            for (int i = 0; i < strip.Count; i++)
            {
                var (sx, sz) = strip[i];
                for (int dz = -2; dz <= 2; dz++)
                {
                    int nz = sz + dz;
                    if (nz < CaveTuning.RockMargin || nz >= map.Height - CaveTuning.RockMargin) continue;
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int nx = sx + dx;
                        if (nx < CaveTuning.RockMargin || nx >= map.Width - CaveTuning.RockMargin) continue;
                        int nIdx = nz * map.Width + nx;
                        if (protectedSet.Contains(nIdx) || passageCentreCells.Contains(nIdx)) continue;
                        if (map.ChamberGrid[nIdx] >= 0) continue;
                        if (map.Cells[nIdx] != CaveCell.Floor) continue;
                        if (HasAdjacentStalagmite(map, nx, nz, stalagmiteCells)) continue;

                        if (Math.Abs(dx) <= 1 && Math.Abs(dz) <= 1)
                        {
                            modified.Add((nIdx, map.Cells[nIdx]));
                            map.Cells[nIdx] = CaveCell.Rock;
                        }
                    }
                }
            }

            if (modified.Count == 0) return false;

            var visited = FloodFill(map, map.Entrance, blockedChamberId: -1);
            if (!AllChambersAndPassagesReached(map, visited))
            {
                for (int i = 0; i < modified.Count; i++)
                    map.Cells[modified[i].Idx] = modified[i].Prev;
                return false;
            }

            for (int i = 0; i < strip.Count; i++)
                map.Biomes[strip[i].Z * map.Width + strip[i].X] = CaveBiome.Rubble;

            var feature = new CaveFeature
            {
                Kind = CaveFeatureKind.FallenRocks,
                X = strip[0].X,
                Z = strip[0].Z,
                PassageIndex = pIdx,
                ChamberId = -1,
            };
            feature.Cells.AddRange(strip);
            map.Features.Add(feature);
            return true;
        }

        static bool TryPlaceDripPoolInPassage(CaveMap map, int pIdx, int pos, HashSet<int> stalagmiteCells, Random rng)
        {
            var pt = map.Passages[pIdx].CentreLine[pos];
            var seed = FindNearestFloorCell(map, pt.X, pt.Z, 2, -1);
            if (!seed.HasValue || HasAdjacentStalagmite(map, seed.Value.X, seed.Value.Z, stalagmiteCells)) return false;
            return GrowAndCommitDripPool(map, seed.Value.X, seed.Value.Z, pIdx, -1, stalagmiteCells, rng);
        }

        static bool TryPlaceDripPoolInChamber(CaveMap map, CaveChamber ch, bool[] centreProtected, HashSet<int> stalagmiteCells, Random rng)
        {
            int maxR = Math.Max(2, (int)Math.Floor(ch.Radius * 0.7f));
            for (int attempt = 0; attempt < 16; attempt++)
            {
                double a = rng.NextDouble() * Math.PI * 2.0;
                double d = 2.0 + rng.NextDouble() * Math.Max(1.0, maxR - 2.0);
                int x = ch.X + (int)Math.Round(Math.Cos(a) * d, MidpointRounding.AwayFromZero);
                int z = ch.Z + (int)Math.Round(Math.Sin(a) * d, MidpointRounding.AwayFromZero);
                if (!map.InBounds(x, z)) continue;
                int idx = z * map.Width + x;
                if (map.ChamberGrid[idx] != ch.Id || map.Cells[idx] != CaveCell.Floor || centreProtected[idx]) continue;
                if (x == ch.X && z == ch.Z) continue;
                if (HasAdjacentStalagmite(map, x, z, stalagmiteCells)) continue;
                if (GrowAndCommitDripPool(map, x, z, -1, ch.Id, stalagmiteCells, rng)) return true;
            }
            return false;
        }

        static bool GrowAndCommitDripPool(CaveMap map, int sx, int sz, int pIdx, int chamberId, HashSet<int> stalagmiteCells, Random rng)
        {
            int targetCount = rng.Next(CaveTuning.DripPoolMinCells, CaveTuning.DripPoolMaxCells + 1);
            var cells = new List<(int X, int Z)>(targetCount) { (sx, sz) };
            var seen = new HashSet<int> { sz * map.Width + sx };

            while (cells.Count < targetCount)
            {
                var options = new List<(int X, int Z)>();
                for (int i = 0; i < cells.Count; i++)
                {
                    var (cx, cz) = cells[i];
                    for (int d = 0; d < CardDirs.Length; d++)
                    {
                        int nx = cx + CardDirs[d].dx;
                        int nz = cz + CardDirs[d].dz;
                        if (!map.InBounds(nx, nz)) continue;
                        int nIdx = nz * map.Width + nx;
                        if (seen.Contains(nIdx) || map.Cells[nIdx] != CaveCell.Floor) continue;
                        if (IsChamberCentre(map, nx, nz) || (nx == map.Entrance.X && nz == map.Entrance.Z)) continue;
                        if (chamberId >= 0 && map.ChamberGrid[nIdx] != chamberId) continue;
                        if (HasAdjacentStalagmite(map, nx, nz, stalagmiteCells)) continue;
                        options.Add((nx, nz));
                    }
                }
                if (options.Count == 0) break;
                var pick = options[rng.Next(options.Count)];
                seen.Add(pick.Z * map.Width + pick.X);
                cells.Add(pick);
            }

            for (int i = 0; i < cells.Count; i++)
                map.Cells[cells[i].Z * map.Width + cells[i].X] = CaveCell.Water;

            var feature = new CaveFeature
            {
                Kind = CaveFeatureKind.DripPool,
                X = cells[0].X,
                Z = cells[0].Z,
                PassageIndex = pIdx,
                ChamberId = chamberId,
            };
            feature.Cells.AddRange(cells);
            map.Features.Add(feature);
            return true;
        }

        static bool TryPlaceNarrowBridge(CaveMap map, int pIdx, int pos, HashSet<int> stalagmiteCells, Random rng)
        {
            var p = map.Passages[pIdx];
            int len = p.CentreLine.Count;
            if (len < 7 || p.Kind == PassageKind.Squeeze) return false;

            int rolledLen = rng.Next(CaveTuning.NarrowBridgeMinLength, CaveTuning.NarrowBridgeMaxLength + 1);
            int[] offsets = { 0, -1, 1, -2, 2, -3, 3 };

            for (int bridgeLen = rolledLen; bridgeLen >= CaveTuning.NarrowBridgeMinLength; bridgeLen--)
            {
                int maxStart = len - 2 - bridgeLen;
                if (maxStart < 2) continue;
                int baseStart = Math.Clamp(pos, 2, maxStart);

                for (int o = 0; o < offsets.Length; o++)
                {
                    int startIdx = Math.Clamp(baseStart + offsets[o], 2, maxStart);
                    if (o > 0 && startIdx == baseStart) continue;
                    if (startIdx + bridgeLen + 1 >= len) continue;

                    if (TryBuildNarrowBridgeAt(map, p, startIdx, bridgeLen, stalagmiteCells, out var strip, out var waterSideCells))
                    {
                        for (int i = 0; i < strip.Count; i++)
                            map.Cells[strip[i].Z * map.Width + strip[i].X] = CaveCell.Floor;
                        for (int i = 0; i < waterSideCells.Count; i++)
                            map.Cells[waterSideCells[i]] = CaveCell.Water;

                        var feature = new CaveFeature
                        {
                            Kind = CaveFeatureKind.NarrowBridge,
                            X = strip[0].X,
                            Z = strip[0].Z,
                            PassageIndex = pIdx,
                            ChamberId = -1,
                        };
                        feature.Cells.AddRange(strip);
                        map.Features.Add(feature);
                        return true;
                    }
                }
            }

            return false;
        }

        static bool TryBuildNarrowBridgeAt(
            CaveMap map,
            CavePassage p,
            int startIdx,
            int bridgeLen,
            HashSet<int> stalagmiteCells,
            out List<(int X, int Z)> strip,
            out List<int> waterSideCells)
        {
            strip = new List<(int X, int Z)>();
            waterSideCells = new List<int>();
            var stripSet = new HashSet<int>();

            for (int k = 0; k < bridgeLen; k++)
            {
                var cur = p.CentreLine[startIdx + k];
                if (map.ChamberAt(cur.X, cur.Z) >= 0 || !map.Walkable(cur.X, cur.Z)) return false;
                if (k > 0)
                {
                    var prev = p.CentreLine[startIdx + k - 1];
                    if (cur.X != prev.X && cur.Z != prev.Z)
                    {
                        var filler = (cur.X, prev.Z);
                        if (map.ChamberAt(filler.Item1, filler.Item2) >= 0 || !map.Walkable(filler.Item1, filler.Item2))
                        {
                            filler = (prev.X, cur.Z);
                            if (map.ChamberAt(filler.Item1, filler.Item2) >= 0 || !map.Walkable(filler.Item1, filler.Item2))
                                return false;
                        }
                        strip.Add(filler);
                        stripSet.Add(filler.Item2 * map.Width + filler.Item1);
                    }
                }
                strip.Add(cur);
                stripSet.Add(cur.Z * map.Width + cur.X);
            }

            var beforePt = p.CentreLine[startIdx - 1];
            var afterPt = p.CentreLine[startIdx + bridgeLen];
            int tx = afterPt.X - beforePt.X;
            int tz = afterPt.Z - beforePt.Z;
            int px = Math.Abs(tx) >= Math.Abs(tz) ? 0 : 1;
            int pz = Math.Abs(tx) >= Math.Abs(tz) ? 1 : 0;

            var seenWater = new HashSet<int>();
            for (int i = 0; i < strip.Count; i++)
            {
                var (sx, sz) = strip[i];
                bool hasPosSide = false;
                bool hasNegSide = false;

                for (int side = -1; side <= 1; side += 2)
                {
                    for (int step = 1; step <= 3; step++)
                    {
                        int nx = sx + px * side * step;
                        int nz = sz + pz * side * step;
                        if (!map.InBounds(nx, nz) || !map.Walkable(nx, nz)) break;
                        int nIdx = nz * map.Width + nx;
                        if (stripSet.Contains(nIdx)) continue;
                        if (map.ChamberGrid[nIdx] >= 0) break;
                        if (HasAdjacentStalagmite(map, nx, nz, stalagmiteCells)) break;

                        // Side cells only turn to Water (walkable), never Rock, so required-walkable neighbours stay passable.
                        if (seenWater.Add(nIdx))
                            waterSideCells.Add(nIdx);
                        if (side > 0) hasPosSide = true; else hasNegSide = true;
                    }
                }
                if (!hasPosSide || !hasNegSide) return false;
            }

            return true;
        }

        static void PlaceDeferredFeatures(CaveMap map, List<DeferredFeatureSlot> deferred, Random rng)
        {
            var usedSpotKeys = new HashSet<int>();
            for (int i = 0; i < map.Features.Count; i++)
                usedSpotKeys.Add(map.Features[i].Z * map.Width + map.Features[i].X);

            for (int i = 0; i < deferred.Count; i++)
            {
                var slot = deferred[i];
                if (slot.PreferredKind == CaveFeatureKind.Ledge)
                {
                    if (TryPlaceLedge(map, slot, usedSpotKeys)) continue;
                    // Skip Ledge if it would break the slope rule and pick a non-height fallback feature.
                    var excluded = new HashSet<CaveFeatureKind>
                    {
                        CaveFeatureKind.Alcove,
                        CaveFeatureKind.Stalagmites,
                        CaveFeatureKind.FallenRocks,
                        CaveFeatureKind.DripPool,
                        CaveFeatureKind.Ledge,
                        CaveFeatureKind.NarrowBridge,
                    };
                    var fallback = RollWeightedFeatureKind(slot.NearWater, slot.DeadEnd, slot.DistFromMouthNorm, false, excluded, rng);
                    TryPlaceSurfaceFeature(map, fallback, slot, usedSpotKeys, rng);
                }
                else
                {
                    if (!TryPlaceSurfaceFeature(map, slot.PreferredKind, slot, usedSpotKeys, rng))
                    {
                        TryPlaceSurfaceFeature(map, CaveFeatureKind.Bones, slot, usedSpotKeys, rng);
                    }
                }
            }
        }

        static bool TryPlaceLedge(CaveMap map, DeferredFeatureSlot slot, HashSet<int> usedSpotKeys)
        {
            (int X, int Z) spot;
            if (slot.PassageIndex >= 0)
            {
                var p = map.Passages[slot.PassageIndex];
                if (slot.CentreLineIndex < 1 || slot.CentreLineIndex >= p.CentreLine.Count - 1) return false;
                spot = p.CentreLine[slot.CentreLineIndex];
                if (map.ChamberAt(spot.X, spot.Z) >= 0) return false;
            }
            else
            {
                return false; // Chambers are flat-pinned to Chamber.Depth; ledges belong on passage slope transitions.
            }

            if (!map.Walkable(spot.X, spot.Z) || usedSpotKeys.Contains(spot.Z * map.Width + spot.X))
                return false;

            float h0 = map.HeightAt(spot.X, spot.Z);
            float maxDiff = 0f;
            foreach (var (nx, nz) in map.Neighbours(spot.X, spot.Z))
            {
                float d = Math.Abs(h0 - map.HeightAt(nx, nz));
                if (d > maxDiff) maxDiff = d;
            }
            if (maxDiff >= CaveTuning.LedgeMinHeightDelta)
            {
                usedSpotKeys.Add(spot.Z * map.Width + spot.X);
                map.Features.Add(new CaveFeature
                {
                    Kind = CaveFeatureKind.Ledge,
                    X = spot.X,
                    Z = spot.Z,
                    PassageIndex = slot.PassageIndex,
                    ChamberId = slot.ChamberId,
                });
                return true;
            }

            // Try gently steepening the local cross-section across the passage without exceeding MaxSlope anywhere.
            var pass = map.Passages[slot.PassageIndex];
            var prevPt = pass.CentreLine[slot.CentreLineIndex - 1];
            var nextPt = pass.CentreLine[slot.CentreLineIndex + 1];
            float hPrev = map.HeightAt(prevPt.X, prevPt.Z);
            float hNext = map.HeightAt(nextPt.X, nextPt.Z);
            if (Math.Abs(hNext - hPrev) < 0.08f) return false;

            float sign = Math.Sign(hNext - hPrev);
            float boost = 0.14f * sign;

            // Snapshot local heights in a 3-cell radius before nudging, then verify MaxSlope * 0.98f everywhere nearby.
            var saved = new List<(int Idx, float H)>();
            int rad = 3;
            for (int dz = -rad; dz <= rad; dz++)
            {
                int z = spot.Z + dz;
                if (z < 0 || z >= map.Height) continue;
                for (int dx = -rad; dx <= rad; dx++)
                {
                    int x = spot.X + dx;
                    if (x < 0 || x >= map.Width) continue;
                    int idx = z * map.Width + x;
                    if (map.Cells[idx] == CaveCell.Rock) continue;
                    saved.Add((idx, map.Heights[idx]));
                }
            }

            int dirX = nextPt.X - prevPt.X;
            int dirZ = nextPt.Z - prevPt.Z;
            for (int i = 0; i < saved.Count; i++)
            {
                int idx = saved[i].Idx;
                if (map.ChamberGrid[idx] >= 0) continue; // never alter pinned chamber heights
                int x = idx % map.Width;
                int z = idx / map.Width;
                int proj = (x - spot.X) * dirX + (z - spot.Z) * dirZ;
                if (proj >= 0)
                    map.Heights[idx] += boost;
                else
                    map.Heights[idx] -= boost;
            }

            float newMaxDiff = 0f;
            bool breaksSlope = false;
            float limit = CaveTuning.MaxSlope * 0.98f;
            for (int dz = -rad - 1; dz <= rad + 1 && !breaksSlope; dz++)
            {
                int z = spot.Z + dz;
                if (z < 0 || z >= map.Height) continue;
                for (int dx = -rad - 1; dx <= rad + 1 && !breaksSlope; dx++)
                {
                    int x = spot.X + dx;
                    if (x < 0 || x >= map.Width || !map.Walkable(x, z)) continue;
                    float hx = map.HeightAt(x, z);
                    foreach (var (nx, nz) in map.Neighbours(x, z))
                    {
                        float diff = Math.Abs(hx - map.HeightAt(nx, nz));
                        if (diff > limit) { breaksSlope = true; break; }
                        if (x == spot.X && z == spot.Z && diff > newMaxDiff) newMaxDiff = diff;
                    }
                }
            }

            if (breaksSlope || newMaxDiff < CaveTuning.LedgeMinHeightDelta)
            {
                for (int i = 0; i < saved.Count; i++)
                    map.Heights[saved[i].Idx] = saved[i].H;
                return false;
            }

            usedSpotKeys.Add(spot.Z * map.Width + spot.X);
            map.Features.Add(new CaveFeature
            {
                Kind = CaveFeatureKind.Ledge,
                X = spot.X,
                Z = spot.Z,
                PassageIndex = slot.PassageIndex,
                ChamberId = slot.ChamberId,
            });
            return true;
        }

        static bool TryPlaceSurfaceFeature(
            CaveMap map,
            CaveFeatureKind kind,
            DeferredFeatureSlot slot,
            HashSet<int> usedSpotKeys,
            Random rng)
        {
            (int X, int Z)? chosen = null;

            if (slot.PassageIndex >= 0)
            {
                var p = map.Passages[slot.PassageIndex];
                if (p.CentreLine.Count == 0) return false;
                int idx = Math.Clamp(slot.CentreLineIndex, 0, p.CentreLine.Count - 1);
                var pt = p.CentreLine[idx];

                if (kind == CaveFeatureKind.Webs)
                    chosen = FindWallHuggingFloorNear(map, pt.X, pt.Z, 3, usedSpotKeys, -1);

                if (!chosen.HasValue)
                    chosen = FindAvailableWalkableNear(map, pt.X, pt.Z, 2, usedSpotKeys, preferFloor: true);

                if (!chosen.HasValue)
                {
                    for (int k = 0; k < p.CentreLine.Count; k++)
                    {
                        var c = p.CentreLine[k];
                        if (map.Walkable(c.X, c.Z) && !usedSpotKeys.Contains(c.Z * map.Width + c.X))
                        { chosen = c; break; }
                    }
                }
                if (!chosen.HasValue && map.Walkable(pt.X, pt.Z))
                    chosen = pt;
            }
            else if (slot.ChamberId >= 0)
            {
                var ch = map.Chambers[slot.ChamberId];
                var pool = new List<(int X, int Z)>();
                var wallPool = new List<(int X, int Z)>();
                int pad = (int)Math.Ceiling(EffectiveFootprintRadius(ch.Radius, ch.Kind)) + 1;
                int minX = Math.Max(1, ch.X - pad);
                int maxX = Math.Min(map.Width - 2, ch.X + pad);
                int minZ = Math.Max(1, ch.Z - pad);
                int maxZ = Math.Min(map.Height - 2, ch.Z + pad);

                for (int z = minZ; z <= maxZ; z++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        int cIdx = z * map.Width + x;
                        if (map.ChamberGrid[cIdx] != ch.Id || map.Cells[cIdx] != CaveCell.Floor) continue;
                        if (x == map.Entrance.X && z == map.Entrance.Z) continue;
                        if (usedSpotKeys.Contains(cIdx)) continue;
                        pool.Add((x, z));
                        for (int d = 0; d < CardDirs.Length; d++)
                        {
                            if (map.Cell(x + CardDirs[d].dx, z + CardDirs[d].dz) == CaveCell.Rock)
                            { wallPool.Add((x, z)); break; }
                        }
                    }
                }

                if (kind == CaveFeatureKind.Webs && wallPool.Count > 0)
                    chosen = wallPool[rng.Next(wallPool.Count)];
                else if (pool.Count > 0)
                    chosen = pool[rng.Next(pool.Count)];
                else if (map.Walkable(ch.X, ch.Z))
                    chosen = (ch.X, ch.Z);
            }

            if (!chosen.HasValue) return false;
            usedSpotKeys.Add(chosen.Value.Z * map.Width + chosen.Value.X);
            map.Features.Add(new CaveFeature
            {
                Kind = kind,
                X = chosen.Value.X,
                Z = chosen.Value.Z,
                PassageIndex = slot.PassageIndex,
                ChamberId = slot.ChamberId,
            });
            return true;
        }

        static (int X, int Z)? FindNearestFloorCell(CaveMap map, int cx, int cz, int radius, int requiredChamberId)
        {
            for (int r = 0; r <= radius; r++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    int z = cz + dz;
                    if (z < 0 || z >= map.Height) continue;
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int x = cx + dx;
                        if (x < 0 || x >= map.Width) continue;
                        int idx = z * map.Width + x;
                        if (map.Cells[idx] != CaveCell.Floor) continue;
                        if (requiredChamberId >= 0 && map.ChamberGrid[idx] != requiredChamberId) continue;
                        if (IsChamberCentre(map, x, z) || (x == map.Entrance.X && z == map.Entrance.Z)) continue;
                        return (x, z);
                    }
                }
            }
            return null;
        }

        static (int X, int Z)? FindWallHuggingFloorNear(CaveMap map, int cx, int cz, int radius, HashSet<int> usedSpotKeys, int requiredChamberId)
        {
            for (int r = 1; r <= radius; r++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    int z = cz + dz;
                    if (z < 1 || z >= map.Height - 1) continue;
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int x = cx + dx;
                        if (x < 1 || x >= map.Width - 1) continue;
                        int idx = z * map.Width + x;
                        if (map.Cells[idx] != CaveCell.Floor || usedSpotKeys.Contains(idx)) continue;
                        if (requiredChamberId >= 0 && map.ChamberGrid[idx] != requiredChamberId) continue;
                        if (x == map.Entrance.X && z == map.Entrance.Z) continue;
                        for (int d = 0; d < CardDirs.Length; d++)
                        {
                            if (map.Cell(x + CardDirs[d].dx, z + CardDirs[d].dz) == CaveCell.Rock)
                                return (x, z);
                        }
                    }
                }
            }
            return null;
        }

        static (int X, int Z)? FindAvailableWalkableNear(CaveMap map, int cx, int cz, int radius, HashSet<int> usedSpotKeys, bool preferFloor)
        {
            for (int pass = 0; pass < (preferFloor ? 2 : 1); pass++)
            {
                bool requireFloor = preferFloor && pass == 0;
                for (int r = 0; r <= radius; r++)
                {
                    for (int dz = -r; dz <= r; dz++)
                    {
                        int z = cz + dz;
                        if (z < 0 || z >= map.Height) continue;
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int x = cx + dx;
                            if (x < 0 || x >= map.Width) continue;
                            int idx = z * map.Width + x;
                            if (usedSpotKeys.Contains(idx)) continue;
                            if (requireFloor ? map.Cells[idx] != CaveCell.Floor : !map.Walkable(x, z)) continue;
                            if (x == map.Entrance.X && z == map.Entrance.Z) continue;
                            return (x, z);
                        }
                    }
                }
            }
            return null;
        }

        static bool IsChamberCentre(CaveMap map, int x, int z)
        {
            for (int i = 0; i < map.Chambers.Count; i++)
                if (map.Chambers[i].X == x && map.Chambers[i].Z == z) return true;
            return false;
        }

        static void EnforceFinalConnectivityAndBossRule(CaveMap map, int bossId, int coreId)
        {
            int w = map.Width;
            int repairs = 0;
            var touchedCells = new HashSet<int>();
            var secretDoorCells = CollectSecretDoorCells(map);
            var bossCorePassageCells = CollectBossCorePassageCells(map, bossId, coreId);

            // (a) Ensure every non-secret passage CentreLine cell and 4-connected diagonal filler is walkable.
            EnsurePassageCentreLinesWalkable(map, secretDoorCells, touchedCells, ref repairs);

            // (b) Ensure every chamber centre and Combat guaranteed fighting square is walkable.
            EnsureChambersAndCombatSquaresWalkable(map, secretDoorCells, touchedCells, ref repairs);

            // Protect chambers, centres, mouth, Combat squares, and passage centre-lines (+ fillers) from bypass sealing.
            var protectedFromSeal = BuildProtectedFromSealSet(map);

            // (c) & (d) Iteratively repair unreached centres/passages and verify Boss-Core isolation.
            bool allValid = false;
            var core = map.Chambers[coreId];
            for (int round = 0; round < CaveTuning.MaxFinalConnectivityRepairRounds; round++)
            {
                var visited = FloodFillWithDoors(map, map.Entrance, secretDoorCells, blockedChamberId: -1);
                var unreached = FindNextUnreachedTarget(map, visited, bossId, coreId);
                if (unreached.HasValue)
                {
                    var target = unreached.Value;
                    if (target.IsBossCoreRegion)
                    {
                        var dest = FindNearestBossWalkableCell(map, target.X, target.Z, bossId, visited)
                                ?? (map.Chambers[bossId].X, map.Chambers[bossId].Z);
                        CarveStraight4ConnectedLine(map, (target.X, target.Z), dest, secretDoorCells, touchedCells, ref repairs);
                    }
                    else
                    {
                        if (!RepairNonCoreTarget(map, (target.X, target.Z), visited, secretDoorCells, coreId, bossCorePassageCells, touchedCells, ref repairs))
                        {
                            throw new InvalidOperationException(
                                $"Cave seed {map.Seed}: could not repair unreached cell ({target.X},{target.Z}) without crossing Boss-Core region.");
                        }
                    }
                    continue;
                }

                var visitedWithoutBoss = FloodFillWithDoors(map, map.Entrance, secretDoorCells, blockedChamberId: bossId);
                if (!visitedWithoutBoss[core.Z * w + core.X])
                {
                    allValid = true;
                    break;
                }

                int sealedCount = SealCoreBypassCells(map, visitedWithoutBoss, core, bossId, coreId, bossCorePassageCells, protectedFromSeal, touchedCells, ref repairs);
                if (sealedCount == 0)
                {
                    throw new InvalidOperationException(
                        $"Cave seed {map.Seed}: Boss-Core bypass could not be sealed without cutting a chamber or passage centre line.");
                }
            }

            if (!allValid)
            {
                throw new InvalidOperationException(
                    $"Cave seed {map.Seed} exceeded {CaveTuning.MaxFinalConnectivityRepairRounds} final connectivity repair rounds.");
            }

            // (e) Set heights for any cells made walkable and re-enforce MaxSlope across touched cells.
            if (touchedCells.Count > 0)
                UpdateHeightsForTouchedCells(map, touchedCells);

            map.Repairs = repairs;
        }

        static HashSet<int> CollectSecretDoorCells(CaveMap map)
        {
            var set = new HashSet<int>();
            for (int i = 0; i < map.SecretDoors.Count; i++)
            {
                var door = map.SecretDoors[i];
                if (door.IsOpen) continue;
                for (int j = 0; j < door.Cells.Count; j++)
                {
                    var (x, z) = door.Cells[j];
                    if (map.InBounds(x, z))
                        set.Add(z * map.Width + x);
                }
            }
            return set;
        }

        static HashSet<int> CollectBossCorePassageCells(CaveMap map, int bossId, int coreId)
        {
            var set = new HashSet<int>();
            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                bool isBossCore = (p.From == bossId && p.To == coreId) || (p.From == coreId && p.To == bossId);
                if (!isBossCore) continue;
                for (int j = 0; j < p.CentreLine.Count; j++)
                {
                    var (x, z) = p.CentreLine[j];
                    if (map.InBounds(x, z))
                        set.Add(z * map.Width + x);
                }
            }
            return set;
        }

        static void EnsurePassageCentreLinesWalkable(CaveMap map, HashSet<int> secretDoorCells, HashSet<int> touchedCells, ref int repairs)
        {
            int w = map.Width;
            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                if (map.Chambers[p.From].Secret || map.Chambers[p.To].Secret) continue;

                for (int j = 0; j < p.CentreLine.Count; j++)
                {
                    var (x, z) = p.CentreLine[j];
                    if (map.InBounds(x, z))
                    {
                        int idx = z * w + x;
                        if (!secretDoorCells.Contains(idx) && map.Cells[idx] == CaveCell.Rock)
                        {
                            MakeWalkableFloorAndClearObstacles(map, x, z, touchedCells);
                            repairs++;
                        }
                    }

                    if (j > 0)
                    {
                        var (px, pz) = p.CentreLine[j - 1];
                        int dx = x - px;
                        int dz = z - pz;
                        if (Math.Abs(dx) == 1 && Math.Abs(dz) == 1)
                        {
                            int idx1 = pz * w + x;
                            int idx2 = z * w + px;
                            bool w1 = map.InBounds(x, pz) && !secretDoorCells.Contains(idx1) && map.Walkable(x, pz);
                            bool w2 = map.InBounds(px, z) && !secretDoorCells.Contains(idx2) && map.Walkable(px, z);
                            if (!w1 && !w2)
                            {
                                if (map.InBounds(x, pz) && !secretDoorCells.Contains(idx1))
                                {
                                    MakeWalkableFloorAndClearObstacles(map, x, pz, touchedCells);
                                    repairs++;
                                }
                                else if (map.InBounds(px, z) && !secretDoorCells.Contains(idx2))
                                {
                                    MakeWalkableFloorAndClearObstacles(map, px, z, touchedCells);
                                    repairs++;
                                }
                            }
                        }
                        else if (Math.Abs(dx) + Math.Abs(dz) > 1)
                        {
                            CarveStraight4ConnectedLine(map, (px, pz), (x, z), secretDoorCells, touchedCells, ref repairs);
                        }
                    }
                }
            }
        }

        static void EnsureChambersAndCombatSquaresWalkable(CaveMap map, HashSet<int> secretDoorCells, HashSet<int> touchedCells, ref int repairs)
        {
            int w = map.Width;
            if (map.InBounds(map.Entrance.X, map.Entrance.Z))
            {
                int eIdx = map.Entrance.Z * w + map.Entrance.X;
                if (!secretDoorCells.Contains(eIdx) && map.Cells[eIdx] == CaveCell.Rock)
                {
                    MakeWalkableFloorAndClearObstacles(map, map.Entrance.X, map.Entrance.Z, touchedCells);
                    repairs++;
                }
            }

            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var c = map.Chambers[i];
                if (map.InBounds(c.X, c.Z))
                {
                    int cIdx = c.Z * w + c.X;
                    if (!secretDoorCells.Contains(cIdx) && map.Cells[cIdx] == CaveCell.Rock)
                    {
                        MakeWalkableFloorAndClearObstacles(map, c.X, c.Z, touchedCells);
                        repairs++;
                    }
                }

                if (c.Kind == DungeonRoomKind.Combat)
                {
                    int r = CaveTuning.CombatMinClearSquare;
                    for (int dz = -r; dz <= r; dz++)
                    {
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int x = c.X + dx;
                            int z = c.Z + dz;
                            if (!map.InBounds(x, z)) continue;
                            int idx = z * w + x;
                            if (secretDoorCells.Contains(idx)) continue;
                            if (map.Cells[idx] == CaveCell.Rock)
                            {
                                MakeWalkableFloorAndClearObstacles(map, x, z, touchedCells);
                                if (map.ChamberGrid[idx] < 0) map.ChamberGrid[idx] = c.Id;
                                repairs++;
                            }
                        }
                    }
                }
            }
        }

        static bool[] BuildProtectedFromSealSet(CaveMap map)
        {
            int w = map.Width;
            int h = map.Height;
            var protectedSet = new bool[w * h];

            for (int i = 0; i < map.ChamberGrid.Length; i++)
            {
                if (map.ChamberGrid[i] >= 0)
                    protectedSet[i] = true;
            }

            if (map.InBounds(map.Entrance.X, map.Entrance.Z))
                protectedSet[map.Entrance.Z * w + map.Entrance.X] = true;

            if (map.Chambers.Count > 0)
            {
                var ent = map.Chambers[0];
                for (int z = 0; z <= ent.Z; z++)
                {
                    if (z < 0 || z >= h) continue;
                    for (int dx = -CaveTuning.MouthHalfWidth; dx <= CaveTuning.MouthHalfWidth; dx++)
                    {
                        int x = ent.X + dx;
                        if (x >= 0 && x < w)
                            protectedSet[z * w + x] = true;
                    }
                }
            }

            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var c = map.Chambers[i];
                if (map.InBounds(c.X, c.Z))
                    protectedSet[c.Z * w + c.X] = true;
                if (c.Kind == DungeonRoomKind.Combat)
                {
                    int r = CaveTuning.CombatMinClearSquare;
                    for (int dz = -r; dz <= r; dz++)
                    {
                        int z = c.Z + dz;
                        if (z < 0 || z >= h) continue;
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int x = c.X + dx;
                            if (x >= 0 && x < w)
                                protectedSet[z * w + x] = true;
                        }
                    }
                }
            }

            for (int i = 0; i < map.Passages.Count; i++)
            {
                var cl = map.Passages[i].CentreLine;
                for (int j = 0; j < cl.Count; j++)
                {
                    var cur = cl[j];
                    if (map.InBounds(cur.X, cur.Z))
                        protectedSet[cur.Z * w + cur.X] = true;
                    if (j > 0)
                    {
                        var prev = cl[j - 1];
                        int dx = cur.X - prev.X;
                        int dz = cur.Z - prev.Z;
                        if (Math.Abs(dx) == 1 && Math.Abs(dz) == 1)
                        {
                            if (map.Walkable(cur.X, prev.Z))
                                protectedSet[prev.Z * w + cur.X] = true;
                            else if (map.Walkable(prev.X, cur.Z))
                                protectedSet[cur.Z * w + prev.X] = true;
                        }
                    }
                }
            }

            return protectedSet;
        }

        static bool[] FloodFillWithDoors(CaveMap map, (int X, int Z) start, HashSet<int> secretDoorCells, int blockedChamberId)
        {
            int w = map.Width;
            var visited = new bool[w * map.Height];
            if (!map.InBounds(start.X, start.Z)) return visited;
            int startIdx = start.Z * w + start.X;
            if (!map.Walkable(start.X, start.Z) || secretDoorCells.Contains(startIdx)) return visited;
            if (blockedChamberId >= 0 && map.ChamberAt(start.X, start.Z) == blockedChamberId) return visited;

            var queue = new Queue<(int X, int Z)>();
            visited[startIdx] = true;
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                foreach (var (nx, nz) in map.Neighbours(cx, cz))
                {
                    int nIdx = nz * w + nx;
                    if (visited[nIdx] || secretDoorCells.Contains(nIdx)) continue;
                    if (blockedChamberId >= 0 && map.ChamberGrid[nIdx] == blockedChamberId) continue;
                    visited[nIdx] = true;
                    queue.Enqueue((nx, nz));
                }
            }
            return visited;
        }

        struct UnreachedTarget
        {
            public int X;
            public int Z;
            public bool IsBossCoreRegion;
        }

        static UnreachedTarget? FindNextUnreachedTarget(CaveMap map, bool[] visited, int bossId, int coreId)
        {
            int w = map.Width;

            // Prioritize non-Core, non-Boss-Core chambers first (and Boss before Core).
            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var c = map.Chambers[i];
                if (c.Secret || c.Id == coreId) continue;
                if (!visited[c.Z * w + c.X])
                    return new UnreachedTarget { X = c.X, Z = c.Z, IsBossCoreRegion = false };
            }

            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                if (map.Chambers[p.From].Secret || map.Chambers[p.To].Secret) continue;
                bool isBossCore = (p.From == bossId && p.To == coreId) || (p.From == coreId && p.To == bossId);
                if (isBossCore) continue;
                for (int j = 0; j < p.CentreLine.Count; j++)
                {
                    var pt = p.CentreLine[j];
                    if (!visited[pt.Z * w + pt.X])
                        return new UnreachedTarget { X = pt.X, Z = pt.Z, IsBossCoreRegion = false };
                }
            }

            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                bool isBossCore = (p.From == bossId && p.To == coreId) || (p.From == coreId && p.To == bossId);
                if (!isBossCore) continue;
                for (int j = 0; j < p.CentreLine.Count; j++)
                {
                    var pt = p.CentreLine[j];
                    if (!visited[pt.Z * w + pt.X])
                        return new UnreachedTarget { X = pt.X, Z = pt.Z, IsBossCoreRegion = true };
                }
            }

            var core = map.Chambers[coreId];
            if (!core.Secret && !visited[core.Z * w + core.X])
                return new UnreachedTarget { X = core.X, Z = core.Z, IsBossCoreRegion = true };

            return null;
        }

        static (int X, int Z)? FindNearestBossWalkableCell(CaveMap map, int ux, int uz, int bossId, bool[] visited)
        {
            int w = map.Width;
            int h = map.Height;
            (int X, int Z)? bestReached = null;
            int bestReachedDistSq = int.MaxValue;
            (int X, int Z)? bestAny = null;
            int bestAnyDistSq = int.MaxValue;

            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    if (map.ChamberGrid[idx] != bossId || map.Cells[idx] == CaveCell.Rock) continue;
                    int d2 = (x - ux) * (x - ux) + (z - uz) * (z - uz);
                    if (visited[idx] && d2 < bestReachedDistSq)
                    {
                        bestReachedDistSq = d2;
                        bestReached = (x, z);
                    }
                    if (d2 < bestAnyDistSq)
                    {
                        bestAnyDistSq = d2;
                        bestAny = (x, z);
                    }
                }
            }
            return bestReached ?? bestAny;
        }

        static bool RepairNonCoreTarget(
            CaveMap map,
            (int X, int Z) start,
            bool[] visited,
            HashSet<int> secretDoorCells,
            int coreId,
            HashSet<int> bossCorePassageCells,
            HashSet<int> touchedCells,
            ref int repairs)
        {
            int w = map.Width;
            int h = map.Height;
            var core = map.Chambers[coreId];
            int coreAvoidR = (int)Math.Ceiling(EffectiveFootprintRadius(core.Radius, core.Kind)) + CaveTuning.CoreSealExtraPadding;
            int coreAvoidR2 = coreAvoidR * coreAvoidR;

            (int X, int Z)? bestCleanTarget = null;
            int bestCleanDistSq = int.MaxValue;
            (int X, int Z)? bestNonCoreTarget = null;
            int bestNonCoreDistSq = int.MaxValue;

            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    if (!visited[idx] || map.Cells[idx] == CaveCell.Rock || secretDoorCells.Contains(idx)) continue;
                    if (map.ChamberGrid[idx] == coreId || bossCorePassageCells.Contains(idx)) continue;

                    int d2 = (x - start.X) * (x - start.X) + (z - start.Z) * (z - start.Z);
                    if (d2 < bestNonCoreDistSq && StraightLineAvoids(map, start, (x, z), secretDoorCells, coreId, bossCorePassageCells, checkCoreRadius: false, core, coreAvoidR2))
                    {
                        bestNonCoreDistSq = d2;
                        bestNonCoreTarget = (x, z);
                    }
                    if (d2 < bestCleanDistSq && StraightLineAvoids(map, start, (x, z), secretDoorCells, coreId, bossCorePassageCells, checkCoreRadius: true, core, coreAvoidR2))
                    {
                        bestCleanDistSq = d2;
                        bestCleanTarget = (x, z);
                    }
                }
            }

            if (bestCleanTarget.HasValue)
            {
                CarveStraight4ConnectedLine(map, start, bestCleanTarget.Value, secretDoorCells, touchedCells, ref repairs);
                return true;
            }

            // Prefer routing around the Boss-Core region before falling back to a straight line near Core.
            if (CarveShortestBypassAroundCore(map, start, visited, secretDoorCells, coreId, bossCorePassageCells, touchedCells, ref repairs))
                return true;

            if (bestNonCoreTarget.HasValue)
            {
                CarveStraight4ConnectedLine(map, start, bestNonCoreTarget.Value, secretDoorCells, touchedCells, ref repairs);
                return true;
            }

            return false;
        }

        static bool StraightLineAvoids(
            CaveMap map,
            (int X, int Z) a,
            (int X, int Z) b,
            HashSet<int> secretDoorCells,
            int coreId,
            HashSet<int> bossCorePassageCells,
            bool checkCoreRadius,
            CaveChamber core,
            int coreAvoidR2)
        {
            int w = map.Width;
            int x = a.X;
            int z = a.Z;
            int totalDx = Math.Abs(b.X - a.X);
            int totalDz = Math.Abs(b.Z - a.Z);

            while (true)
            {
                int idx = z * w + x;
                if (secretDoorCells.Contains(idx) || map.ChamberGrid[idx] == coreId || bossCorePassageCells.Contains(idx))
                    return false;
                if (checkCoreRadius)
                {
                    int cdx = x - core.X;
                    int cdz = z - core.Z;
                    if (cdx * cdx + cdz * cdz < coreAvoidR2)
                        return false;
                }
                if (x == b.X && z == b.Z) return true;

                int remX = Math.Abs(b.X - x);
                int remZ = Math.Abs(b.Z - z);
                if (remX * totalDz >= remZ * totalDx && remX > 0)
                    x += Math.Sign(b.X - x);
                else
                    z += Math.Sign(b.Z - z);
            }
        }

        static void CarveStraight4ConnectedLine(
            CaveMap map,
            (int X, int Z) a,
            (int X, int Z) b,
            HashSet<int> secretDoorCells,
            HashSet<int> touchedCells,
            ref int repairs)
        {
            int w = map.Width;
            int x = a.X;
            int z = a.Z;
            int totalDx = Math.Abs(b.X - a.X);
            int totalDz = Math.Abs(b.Z - a.Z);
            bool anyCarved = false;

            while (true)
            {
                if (map.InBounds(x, z))
                {
                    int idx = z * w + x;
                    if (!secretDoorCells.Contains(idx) && map.Cells[idx] == CaveCell.Rock)
                    {
                        MakeWalkableFloorAndClearObstacles(map, x, z, touchedCells);
                        anyCarved = true;
                    }
                }
                if (x == b.X && z == b.Z) break;

                int remX = Math.Abs(b.X - x);
                int remZ = Math.Abs(b.Z - z);
                if (remX * totalDz >= remZ * totalDx && remX > 0)
                    x += Math.Sign(b.X - x);
                else
                    z += Math.Sign(b.Z - z);
            }

            if (anyCarved) repairs++;
        }

        static bool CarveShortestBypassAroundCore(
            CaveMap map,
            (int X, int Z) start,
            bool[] visited,
            HashSet<int> secretDoorCells,
            int coreId,
            HashSet<int> bossCorePassageCells,
            HashSet<int> touchedCells,
            ref int repairs)
        {
            int w = map.Width;
            int h = map.Height;
            int total = w * h;
            var dist = new int[total];
            var parent = new int[total];
            for (int i = 0; i < total; i++) { dist[i] = int.MaxValue; parent[i] = -1; }

            int startIdx = start.Z * w + start.X;
            dist[startIdx] = 0;
            var zeroQueue = new Queue<int>();
            var oneQueue = new Queue<int>();
            zeroQueue.Enqueue(startIdx);
            int goalIdx = -1;

            while (zeroQueue.Count > 0 || oneQueue.Count > 0)
            {
                int cur = zeroQueue.Count > 0 ? zeroQueue.Dequeue() : oneQueue.Dequeue();
                int cx = cur % w;
                int cz = cur / w;
                if (visited[cur] && map.Cells[cur] != CaveCell.Rock && map.ChamberGrid[cur] != coreId && !bossCorePassageCells.Contains(cur))
                {
                    goalIdx = cur;
                    break;
                }

                for (int d = 0; d < CardDirs.Length; d++)
                {
                    int nx = cx + CardDirs[d].dx;
                    int nz = cz + CardDirs[d].dz;
                    if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                    int nIdx = nz * w + nx;
                    if (secretDoorCells.Contains(nIdx) || map.ChamberGrid[nIdx] == coreId || bossCorePassageCells.Contains(nIdx))
                        continue;
                    if (TouchesCoreOrBossCorePassage(map, nx, nz, coreId, bossCorePassageCells))
                        continue;

                    int stepCost = map.Cells[nIdx] == CaveCell.Rock ? 1 : 0;
                    int nd = dist[cur] + stepCost;
                    if (nd < dist[nIdx])
                    {
                        dist[nIdx] = nd;
                        parent[nIdx] = cur;
                        if (stepCost == 0) zeroQueue.Enqueue(nIdx);
                        else oneQueue.Enqueue(nIdx);
                    }
                }
            }

            if (goalIdx < 0) return false;
            bool anyCarved = false;
            int trace = goalIdx;
            while (trace >= 0)
            {
                if (map.Cells[trace] == CaveCell.Rock)
                {
                    MakeWalkableFloorAndClearObstacles(map, trace % w, trace / w, touchedCells);
                    anyCarved = true;
                }
                trace = parent[trace];
            }
            if (anyCarved) repairs++;
            return true;
        }

        static int SealCoreBypassCells(
            CaveMap map,
            bool[] visitedWithoutBoss,
            CaveChamber core,
            int bossId,
            int coreId,
            HashSet<int> bossCorePassageCells,
            bool[] protectedFromSeal,
            HashSet<int> touchedCells,
            ref int repairs)
        {
            int w = map.Width;
            int h = map.Height;
            int rCeil = (int)Math.Ceiling(EffectiveFootprintRadius(core.Radius, core.Kind)) + CaveTuning.CoreSealExtraPadding;
            var toSeal = new List<(int X, int Z)>();

            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    if (!visitedWithoutBoss[idx] || protectedFromSeal[idx]) continue;
                    int cid = map.ChamberGrid[idx];
                    if (cid == coreId || cid == bossId) continue;

                    bool nearCore = Math.Abs(x - core.X) <= rCeil && Math.Abs(z - core.Z) <= rCeil;
                    if (!nearCore && !IsNearCellSet(x, z, bossCorePassageCells, w, CaveTuning.BossCorePassageSealRadius))
                        continue;

                    toSeal.Add((x, z));
                }
            }

            if (toSeal.Count == 0)
            {
                for (int z = 0; z < h; z++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int idx = z * w + x;
                        if (!visitedWithoutBoss[idx] || protectedFromSeal[idx]) continue;
                        int cid = map.ChamberGrid[idx];
                        if (cid == coreId || cid == bossId) continue;
                        if (TouchesCoreOrBossCorePassage(map, x, z, coreId, bossCorePassageCells))
                            toSeal.Add((x, z));
                    }
                }
            }

            for (int i = 0; i < toSeal.Count; i++)
            {
                var (sx, sz) = toSeal[i];
                int idx = sz * w + sx;
                map.Cells[idx] = CaveCell.Rock;
                map.Heights[idx] = 0f;
                touchedCells.Remove(idx);
                CleanupObstaclesAroundSealedCell(map, sx, sz);
            }

            if (toSeal.Count > 0) repairs++;
            return toSeal.Count;
        }

        static bool IsNearCellSet(int x, int z, HashSet<int> cellSet, int width, int radius)
        {
            foreach (int key in cellSet)
            {
                int cx = key % width;
                int cz = key / width;
                if (Math.Abs(x - cx) <= radius && Math.Abs(z - cz) <= radius)
                    return true;
            }
            return false;
        }

        static bool TouchesCoreOrBossCorePassage(CaveMap map, int x, int z, int coreId, HashSet<int> bossCorePassageCells)
        {
            for (int d = 0; d < CardDirs.Length; d++)
            {
                int nx = x + CardDirs[d].dx;
                int nz = z + CardDirs[d].dz;
                if (!map.InBounds(nx, nz)) continue;
                int nIdx = nz * map.Width + nx;
                if (map.ChamberGrid[nIdx] == coreId || bossCorePassageCells.Contains(nIdx))
                    return true;
            }
            return false;
        }

        static void MakeWalkableFloorAndClearObstacles(CaveMap map, int x, int z, HashSet<int> touchedCells)
        {
            int w = map.Width;
            int idx = z * w + x;
            map.Cells[idx] = CaveCell.Floor;
            touchedCells.Add(idx);

            // Clear any vein cell on (x, z) and keep CaveVein data consistent.
            for (int vIdx = map.Veins.Count - 1; vIdx >= 0; vIdx--)
            {
                var v = map.Veins[vIdx];
                bool removedAny = false;
                for (int cIdx = v.Cells.Count - 1; cIdx >= 0; cIdx--)
                {
                    if (v.Cells[cIdx].X == x && v.Cells[cIdx].Z == z)
                    {
                        v.Cells.RemoveAt(cIdx);
                        removedAny = true;
                    }
                }
                if (removedAny && v.Cells.Count < CaveTuning.VeinMinLength)
                    map.Veins.RemoveAt(vIdx);
            }

            // Clear any blocking feature (Stalagmites or FallenRocks cell) so data and cells agree.
            for (int fIdx = map.Features.Count - 1; fIdx >= 0; fIdx--)
            {
                var f = map.Features[fIdx];
                if (f.Kind != CaveFeatureKind.Stalagmites) continue;

                for (int cIdx = f.Cells.Count - 1; cIdx >= 0; cIdx--)
                {
                    if (f.Cells[cIdx].X == x && f.Cells[cIdx].Z == z)
                        f.Cells.RemoveAt(cIdx);
                }

                if (f.Cells.Count == 0)
                {
                    if (f.X == x && f.Z == z)
                        map.Features.RemoveAt(fIdx);
                }
                else if (f.X == x && f.Z == z)
                {
                    f.X = f.Cells[0].X;
                    f.Z = f.Cells[0].Z;
                }
            }
        }

        static void CleanupObstaclesAroundSealedCell(CaveMap map, int sx, int sz)
        {
            // Remove non-stalagmite features if their cell was sealed to Rock, and stalagmites whose 8-neighbourhood lost Floor.
            for (int fIdx = map.Features.Count - 1; fIdx >= 0; fIdx--)
            {
                var f = map.Features[fIdx];
                if (f.Kind == CaveFeatureKind.Stalagmites)
                {
                    for (int cIdx = f.Cells.Count - 1; cIdx >= 0; cIdx--)
                    {
                        var pt = f.Cells[cIdx];
                        if (Math.Abs(pt.X - sx) <= 1 && Math.Abs(pt.Z - sz) <= 1)
                            f.Cells.RemoveAt(cIdx);
                    }
                    if (f.Cells.Count == 0)
                    {
                        if (Math.Abs(f.X - sx) <= 1 && Math.Abs(f.Z - sz) <= 1)
                            map.Features.RemoveAt(fIdx);
                    }
                    else if (Math.Abs(f.X - sx) <= 1 && Math.Abs(f.Z - sz) <= 1)
                    {
                        f.X = f.Cells[0].X;
                        f.Z = f.Cells[0].Z;
                    }
                }
                else
                {
                    for (int cIdx = f.Cells.Count - 1; cIdx >= 0; cIdx--)
                    {
                        if (f.Cells[cIdx].X == sx && f.Cells[cIdx].Z == sz)
                            f.Cells.RemoveAt(cIdx);
                    }
                    if ((f.X == sx && f.Z == sz) && f.Cells.Count == 0)
                        map.Features.RemoveAt(fIdx);
                    else if (f.X == sx && f.Z == sz && f.Cells.Count > 0)
                    {
                        f.X = f.Cells[0].X;
                        f.Z = f.Cells[0].Z;
                    }
                }
            }

            // Ensure every remaining vein cell still touches at least one walkable neighbour.
            for (int vIdx = map.Veins.Count - 1; vIdx >= 0; vIdx--)
            {
                var v = map.Veins[vIdx];
                for (int cIdx = v.Cells.Count - 1; cIdx >= 0; cIdx--)
                {
                    var (vx, vz) = v.Cells[cIdx];
                    if (Math.Abs(vx - sx) <= 1 && Math.Abs(vz - sz) <= 1 && !HasAnyWalkableNeighbour4(map, vx, vz))
                        v.Cells.RemoveAt(cIdx);
                }
                if (v.Cells.Count < CaveTuning.VeinMinLength)
                    map.Veins.RemoveAt(vIdx);
            }
        }

        static bool HasAnyWalkableNeighbour4(CaveMap map, int x, int z)
        {
            for (int d = 0; d < CardDirs.Length; d++)
            {
                int nx = x + CardDirs[d].dx;
                int nz = z + CardDirs[d].dz;
                if (map.InBounds(nx, nz) && map.Walkable(nx, nz))
                    return true;
            }
            return false;
        }

        static void UpdateHeightsForTouchedCells(CaveMap map, HashSet<int> touchedCells)
        {
            int w = map.Width;
            int h = map.Height;
            int total = w * h;
            var isChamberCell = new bool[total];
            var settled = new bool[total];
            var queue = new Queue<int>();

            for (int i = 0; i < total; i++)
            {
                if (map.Cells[i] == CaveCell.Rock) continue;
                int cid = map.ChamberGrid[i];
                if (cid >= 0) isChamberCell[i] = true;

                if (touchedCells.Contains(i))
                {
                    if (cid >= 0)
                    {
                        map.Heights[i] = map.Chambers[cid].Depth;
                        settled[i] = true;
                        queue.Enqueue(i);
                    }
                }
                else
                {
                    settled[i] = true;
                    queue.Enqueue(i);
                }
            }

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                int cx = cur % w;
                int cz = cur / w;
                for (int d = 0; d < CardDirs.Length; d++)
                {
                    int nx = cx + CardDirs[d].dx;
                    int nz = cz + CardDirs[d].dz;
                    if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                    int nIdx = nz * w + nx;
                    if (settled[nIdx] || map.Cells[nIdx] == CaveCell.Rock) continue;

                    float sum = 0f;
                    int cnt = 0;
                    for (int d2 = 0; d2 < CardDirs.Length; d2++)
                    {
                        int ax = nx + CardDirs[d2].dx;
                        int az = nz + CardDirs[d2].dz;
                        if (ax < 0 || ax >= w || az < 0 || az >= h) continue;
                        int aIdx = az * w + ax;
                        if (settled[aIdx]) { sum += map.Heights[aIdx]; cnt++; }
                    }
                    map.Heights[nIdx] = cnt > 0 ? sum / cnt : map.Heights[cur];
                    settled[nIdx] = true;
                    queue.Enqueue(nIdx);
                }
            }

            var smoothTargets = new List<int>();
            for (int i = 0; i < total; i++)
            {
                if (touchedCells.Contains(i) && !isChamberCell[i] && map.Cells[i] != CaveCell.Rock)
                    smoothTargets.Add(i);
            }
            if (smoothTargets.Count > 0)
            {
                var nextH = new float[smoothTargets.Count];
                for (int iter = 0; iter < CaveTuning.FinalHeightSmoothIterations; iter++)
                {
                    for (int k = 0; k < smoothTargets.Count; k++)
                    {
                        int idx = smoothTargets[k];
                        int x = idx % w;
                        int z = idx / w;
                        float sum = 0f;
                        int cnt = 0;
                        for (int d = 0; d < CardDirs.Length; d++)
                        {
                            int nx = x + CardDirs[d].dx;
                            int nz = z + CardDirs[d].dz;
                            if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                            int nIdx = nz * w + nx;
                            if (map.Cells[nIdx] != CaveCell.Rock) { sum += map.Heights[nIdx]; cnt++; }
                        }
                        nextH[k] = cnt > 0 ? sum / cnt : map.Heights[idx];
                    }
                    for (int k = 0; k < smoothTargets.Count; k++)
                        map.Heights[smoothTargets[k]] = nextH[k];
                }
            }

            float limit = CaveTuning.MaxSlope * CaveTuning.FinalSlopeSafetyFactor;
            EnforceSlopeLimitQueue(map, isChamberCell, limit);
            if (HasAnySlopeViolation(map, CaveTuning.MaxSlope))
                EnforceSlopeLimitQueue(map, new bool[total], limit);
        }

        static bool HasAnySlopeViolation(CaveMap map, float maxSlope)
        {
            int w = map.Width;
            int h = map.Height;
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int u = z * w + x;
                    if (map.Cells[u] == CaveCell.Rock) continue;
                    if (x + 1 < w && map.Cells[u + 1] != CaveCell.Rock && Math.Abs(map.Heights[u] - map.Heights[u + 1]) > maxSlope)
                        return true;
                    if (z + 1 < h && map.Cells[u + w] != CaveCell.Rock && Math.Abs(map.Heights[u] - map.Heights[u + w]) > maxSlope)
                        return true;
                }
            }
            return false;
        }

        static bool[] FloodFill(CaveMap map, (int X, int Z) start, int blockedChamberId)
        {
            var visited = new bool[map.Width * map.Height];
            if (!map.Walkable(start.X, start.Z)) return visited;
            if (blockedChamberId >= 0 && map.ChamberAt(start.X, start.Z) == blockedChamberId) return visited;

            var queue = new Queue<(int X, int Z)>();
            visited[start.Z * map.Width + start.X] = true;
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                foreach (var (nx, nz) in map.Neighbours(cx, cz))
                {
                    int nIdx = nz * map.Width + nx;
                    if (visited[nIdx]) continue;
                    if (blockedChamberId >= 0 && map.ChamberGrid[nIdx] == blockedChamberId) continue;
                    visited[nIdx] = true;
                    queue.Enqueue((nx, nz));
                }
            }
            return visited;
        }

        static bool AllChambersAndPassagesReached(CaveMap map, bool[] visited, bool includeSecrets = true)
        {
            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var c = map.Chambers[i];
                if (!includeSecrets && c.Secret) continue;
                if (!visited[c.Z * map.Width + c.X]) return false;
            }
            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                for (int j = 0; j < p.CentreLine.Count; j++)
                {
                    var pt = p.CentreLine[j];
                    if (!visited[pt.Z * map.Width + pt.X]) return false;
                }
            }
            return true;
        }

        static void AssignDepthsAndHeights(
            CaveMap map,
            List<int> spineIds,
            int bossId,
            CaveSlope slope,
            List<(int PocketId, int ParentA, int ParentB)> pocketParents,
            Random rng)
        {
            int n = map.Chambers.Count;
            map.Chambers[0].Depth = 0f;

            // Assign target depths along the main route according to Slope.
            float rollingDir = rng.Next(2) == 0 ? -1f : 1f;
            for (int s = 1; s < spineIds.Count; s++)
            {
                var prev = map.Chambers[spineIds[s - 1]];
                var cur = map.Chambers[spineIds[s]];
                float delta;
                switch (slope)
                {
                    case CaveSlope.Descending:
                        delta = -(CaveTuning.DescendingMinStep + (float)rng.NextDouble() * (CaveTuning.DescendingMaxStep - CaveTuning.DescendingMinStep));
                        cur.Depth = prev.Depth + delta;
                        break;
                    case CaveSlope.Ascending:
                        delta = CaveTuning.AscendingMinStep + (float)rng.NextDouble() * (CaveTuning.AscendingMaxStep - CaveTuning.AscendingMinStep);
                        cur.Depth = prev.Depth + delta;
                        break;
                    case CaveSlope.Rolling:
                        rollingDir = rng.NextDouble() < 0.65 ? -rollingDir : rollingDir;
                        delta = rollingDir * (0.6f + (float)rng.NextDouble() * (CaveTuning.RollingMaxStep - 0.6f));
                        cur.Depth = prev.Depth + delta;
                        break;
                    default: // Level
                        cur.Depth = (float)((rng.NextDouble() * 2.0 - 1.0) * CaveTuning.LevelMaxDeviation);
                        break;
                }
            }

            var pocketMidpoint = new Dictionary<int, (int A, int B)>();
            if (pocketParents != null)
            {
                for (int i = 0; i < pocketParents.Count; i++)
                {
                    var (pid, pa, pb) = pocketParents[i];
                    pocketMidpoint[pid] = (pa, pb);
                }
            }

            // Side chambers branch smoothly off their parent chamber (or passage midpoint for long-run pockets).
            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                var from = map.Chambers[p.From];
                var to = map.Chambers[p.To];
                if (!to.OnSpine && from.Id != to.Id)
                {
                    float baseDepth = pocketMidpoint.TryGetValue(to.Id, out var pair)
                        ? 0.5f * (map.Chambers[pair.A].Depth + map.Chambers[pair.B].Depth)
                        : from.Depth;
                    float jitter = slope == CaveSlope.Level
                        ? (float)((rng.NextDouble() * 2.0 - 1.0) * (CaveTuning.LevelMaxDeviation * 0.5f))
                        : (float)((rng.NextDouble() * 2.0 - 1.0) * CaveTuning.SideDepthJitter);
                    float raw = baseDepth + jitter;
                    to.Depth = slope == CaveSlope.Level
                        ? Math.Clamp(raw, -CaveTuning.LevelMaxDeviation, CaveTuning.LevelMaxDeviation)
                        : raw;
                }
            }

            // Measure actual 4-connected walkable step distance between every pair of directly connected chambers.
            var chamberAdjSteps = MeasureDirectChamberStepDistances(map);

            // Enforce |Depth[a] - Depth[b]| <= steps * SafeDesignSlope so a valid ramp under MaxSlope always exists.
            for (int iter = 0; iter < 256; iter++)
            {
                bool changed = false;
                for (int i = 0; i < chamberAdjSteps.Count; i++)
                {
                    var (aId, bId, steps) = chamberAdjSteps[i];
                    float maxDiff = steps * CaveTuning.SafeDesignSlope;
                    float diff = map.Chambers[bId].Depth - map.Chambers[aId].Depth;
                    if (Math.Abs(diff) <= maxDiff) continue;

                    float excess = Math.Abs(diff) - maxDiff;
                    float sign = Math.Sign(diff);
                    if (aId == 0)
                    {
                        map.Chambers[bId].Depth = map.Chambers[aId].Depth + sign * maxDiff;
                    }
                    else if (bId == 0)
                    {
                        map.Chambers[aId].Depth = map.Chambers[bId].Depth - sign * maxDiff;
                    }
                    else
                    {
                        map.Chambers[aId].Depth += sign * (excess * 0.5f);
                        map.Chambers[bId].Depth -= sign * (excess * 0.5f);
                    }
                    changed = true;
                }
                if (!changed) break;
            }

            // Guarantee Descending Boss >= 6m below mouth and Ascending Boss > 0m if tightening reduced them.
            if (slope == CaveSlope.Descending && map.Chambers[bossId].Depth > -6.0f)
                ScaleDepthsToTarget(map, bossId, -6.2f, chamberAdjSteps);
            else if (slope == CaveSlope.Ascending && map.Chambers[bossId].Depth <= 0.5f)
                ScaleDepthsToTarget(map, bossId, 1.0f, chamberAdjSteps);

            // Pin chamber cells to chamber.Depth, initialize passage cells, smooth via Laplace, then clamp slopes.
            int total = map.Width * map.Height;
            var isChamberCell = new bool[total];
            var seeded = new bool[total];
            var seedQueue = new Queue<int>();
            for (int i = 0; i < total; i++)
            {
                if (map.Cells[i] == CaveCell.Rock)
                {
                    map.Heights[i] = 0f;
                    continue;
                }
                int cId = map.ChamberGrid[i];
                if (cId >= 0)
                {
                    map.Heights[i] = map.Chambers[cId].Depth;
                    isChamberCell[i] = true;
                    seeded[i] = true;
                    seedQueue.Enqueue(i);
                }
            }

            // Seed passage cells with linear ramps along each passage's CentreLine.
            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                float dA = map.Chambers[p.From].Depth;
                float dB = map.Chambers[p.To].Depth;
                int len = p.CentreLine.Count;
                for (int c = 0; c < len; c++)
                {
                    float t = (c + 1f) / (len + 1f);
                    var pt = p.CentreLine[c];
                    int idx = pt.Z * map.Width + pt.X;
                    if (!isChamberCell[idx] && map.Cells[idx] != CaveCell.Rock)
                    {
                        map.Heights[idx] = dA + (dB - dA) * t;
                        if (!seeded[idx])
                        {
                            seeded[idx] = true;
                            seedQueue.Enqueue(idx);
                        }
                    }
                }
            }

            int w = map.Width;
            int h = map.Height;
            while (seedQueue.Count > 0)
            {
                int cur = seedQueue.Dequeue();
                int cx = cur % w;
                int cz = cur / w;
                for (int d = 0; d < CardDirs.Length; d++)
                {
                    int nx = cx + CardDirs[d].dx;
                    int nz = cz + CardDirs[d].dz;
                    if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                    int nIdx = nz * w + nx;
                    if (seeded[nIdx] || map.Cells[nIdx] == CaveCell.Rock) continue;
                    seeded[nIdx] = true;
                    map.Heights[nIdx] = map.Heights[cur];
                    seedQueue.Enqueue(nIdx);
                }
            }

            // Laplace relaxation on non-chamber walkable cells for smooth ramps across wide passages.
            var scratch = new float[total];
            for (int iter = 0; iter < CaveTuning.HeightSmoothIterations; iter++)
            {
                Array.Copy(map.Heights, scratch, total);
                for (int z = 1; z < h - 1; z++)
                {
                    for (int x = 1; x < w - 1; x++)
                    {
                        int idx = z * w + x;
                        if (isChamberCell[idx] || map.Cells[idx] == CaveCell.Rock) continue;
                        float sum = 0f;
                        int count = 0;
                        if (map.Cells[idx - 1] != CaveCell.Rock) { sum += map.Heights[idx - 1]; count++; }
                        if (map.Cells[idx + 1] != CaveCell.Rock) { sum += map.Heights[idx + 1]; count++; }
                        if (map.Cells[idx - w] != CaveCell.Rock) { sum += map.Heights[idx - w]; count++; }
                        if (map.Cells[idx + w] != CaveCell.Rock) { sum += map.Heights[idx + w]; count++; }
                        if (count > 0) scratch[idx] = sum / count;
                    }
                }
                Array.Copy(scratch, map.Heights, total);
            }

            // Lipschitz projection guarantees every 4-neighbour walkable pair differs by <= MaxSlope.
            float limit = CaveTuning.MaxSlope * 0.96f;
            for (int iter = 0; iter < CaveTuning.HeightConstraintIterations; iter++)
            {
                bool anyViolated = false;
                bool forward = (iter & 1) == 0;
                for (int zi = 0; zi < h; zi++)
                {
                    int z = forward ? zi : h - 1 - zi;
                    for (int xi = 0; xi < w; xi++)
                    {
                        int x = forward ? xi : w - 1 - xi;
                        int u = z * w + x;
                        if (map.Cells[u] == CaveCell.Rock) continue;

                        if (x + 1 < w && map.Cells[u + 1] != CaveCell.Rock)
                            if (ProjectSlopePair(map.Heights, isChamberCell, u, u + 1, limit)) anyViolated = true;
                        if (z + 1 < h && map.Cells[u + w] != CaveCell.Rock)
                            if (ProjectSlopePair(map.Heights, isChamberCell, u, u + w, limit)) anyViolated = true;
                    }
                }
                if (!anyViolated) break;
            }

            EnforceSlopeLimitQueue(map, isChamberCell, limit);
        }

        static bool ProjectSlopePair(float[] heights, bool[] pinned, int u, int v, float limit)
        {
            float diff = heights[v] - heights[u];
            if (Math.Abs(diff) <= limit + 1e-5f) return false;

            float excess = Math.Abs(diff) - limit;
            float sign = Math.Sign(diff);
            bool pU = pinned[u];
            bool pV = pinned[v];

            if (!pU && !pV)
            {
                heights[u] += sign * (excess * 0.5f);
                heights[v] -= sign * (excess * 0.5f);
            }
            else if (pU && !pV)
            {
                heights[v] = heights[u] + sign * limit;
            }
            else if (!pU && pV)
            {
                heights[u] = heights[v] - sign * limit;
            }
            return true;
        }

        static void EnforceSlopeLimitQueue(CaveMap map, bool[] pinned, float limit)
        {
            int w = map.Width;
            int h = map.Height;
            int total = w * h;
            var inQueue = new bool[total];
            var queue = new Queue<int>();

            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    int u = z * w + x;
                    if (map.Cells[u] == CaveCell.Rock) continue;
                    if (x + 1 < w && map.Cells[u + 1] != CaveCell.Rock && Math.Abs(map.Heights[u + 1] - map.Heights[u]) > limit + 1e-5f)
                    {
                        if (!inQueue[u]) { inQueue[u] = true; queue.Enqueue(u); }
                        if (!inQueue[u + 1]) { inQueue[u + 1] = true; queue.Enqueue(u + 1); }
                    }
                    if (z + 1 < h && map.Cells[u + w] != CaveCell.Rock && Math.Abs(map.Heights[u + w] - map.Heights[u]) > limit + 1e-5f)
                    {
                        if (!inQueue[u]) { inQueue[u] = true; queue.Enqueue(u); }
                        if (!inQueue[u + w]) { inQueue[u + w] = true; queue.Enqueue(u + w); }
                    }
                }
            }

            int maxPops = total * 16;
            int pops = 0;
            while (queue.Count > 0 && pops < maxPops)
            {
                pops++;
                int u = queue.Dequeue();
                inQueue[u] = false;
                int ux = u % w;
                int uz = u / w;

                for (int d = 0; d < CardDirs.Length; d++)
                {
                    int vx = ux + CardDirs[d].dx;
                    int vz = uz + CardDirs[d].dz;
                    if (vx < 0 || vx >= w || vz < 0 || vz >= h) continue;
                    int v = vz * w + vx;
                    if (map.Cells[v] == CaveCell.Rock) continue;
                    if (ProjectSlopePair(map.Heights, pinned, u, v, limit))
                    {
                        if (!pinned[u] && !inQueue[u]) { inQueue[u] = true; queue.Enqueue(u); }
                        if (!pinned[v] && !inQueue[v]) { inQueue[v] = true; queue.Enqueue(v); }
                    }
                }
            }
        }

        static List<(int A, int B, int Steps)> MeasureDirectChamberStepDistances(CaveMap map)
        {
            int w = map.Width;
            int h = map.Height;
            int total = w * h;
            int n = map.Chambers.Count;
            var dist = new int[total];
            var seen = new int[total];
            var minPairs = new Dictionary<(int, int), int>();
            var queue = new Queue<int>();

            for (int aId = 0; aId < n; aId++)
            {
                int stamp = aId + 1;
                queue.Clear();

                for (int i = 0; i < total; i++)
                {
                    if (map.Cells[i] != CaveCell.Rock && map.ChamberGrid[i] == aId)
                    {
                        seen[i] = stamp;
                        dist[i] = 0;
                        queue.Enqueue(i);
                    }
                }

                while (queue.Count > 0)
                {
                    int cur = queue.Dequeue();
                    int cx = cur % w;
                    int cz = cur / w;
                    int cDist = dist[cur];

                    for (int d = 0; d < CardDirs.Length; d++)
                    {
                        int nx = cx + CardDirs[d].dx;
                        int nz = cz + CardDirs[d].dz;
                        if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                        int nIdx = nz * w + nx;
                        if (map.Cells[nIdx] == CaveCell.Rock || seen[nIdx] == stamp) continue;

                        seen[nIdx] = stamp;
                        int owner = map.ChamberGrid[nIdx];
                        if (owner >= 0 && owner != aId)
                        {
                            if (owner > aId)
                            {
                                var key = (aId, owner);
                                int steps = cDist + 1;
                                if (!minPairs.TryGetValue(key, out int prev) || steps < prev)
                                    minPairs[key] = steps;
                            }
                            continue;
                        }

                        dist[nIdx] = cDist + 1;
                        queue.Enqueue(nIdx);
                    }
                }
            }

            var result = new List<(int, int, int)>(minPairs.Count);
            foreach (var kv in minPairs)
                result.Add((kv.Key.Item1, kv.Key.Item2, kv.Value));
            return result;
        }

        static void ScaleDepthsToTarget(CaveMap map, int bossId, float targetBossDepth, List<(int A, int B, int Steps)> edges)
        {
            // Shortest step capacity from Entrance to every chamber under SafeDesignSlope.
            int n = map.Chambers.Count;
            var cap = new float[n];
            for (int i = 1; i < n; i++) cap[i] = float.MaxValue;
            for (int iter = 0; iter < n; iter++)
            {
                for (int i = 0; i < edges.Count; i++)
                {
                    var (a, b, steps) = edges[i];
                    float w = steps * CaveTuning.SafeDesignSlope;
                    if (cap[a] + w < cap[b]) cap[b] = cap[a] + w;
                    if (cap[b] + w < cap[a]) cap[a] = cap[b] + w;
                }
            }
            float absTarget = Math.Abs(targetBossDepth);
            if (cap[bossId] < absTarget) return;
            float sign = Math.Sign(targetBossDepth);
            for (int i = 1; i < n; i++)
                map.Chambers[i].Depth = sign * Math.Min(cap[i], absTarget * (cap[i] / Math.Max(1f, cap[bossId])));
        }

        static void AssignBiomes(CaveMap map, List<CaveChamber> chambers, Random rng)
        {
            int w = map.Width;
            int h = map.Height;

            // Count floor cells per chamber so non-Rubble patches never exceed 60% of chambers > 40 cells.
            var chamberFloorCounts = new int[chambers.Count];
            var chamberBiomeCounts = new int[chambers.Count, 5];
            for (int i = 0; i < map.Cells.Length; i++)
            {
                if (map.Cells[i] != CaveCell.Rock && map.ChamberGrid[i] >= 0)
                    chamberFloorCounts[map.ChamberGrid[i]]++;
            }

            // 1. Moss patches near the mouth.
            var mouthCandidates = new List<(int X, int Z)>();
            int mossMaxR = CaveTuning.MossFromMouth;
            for (int z = 0; z < Math.Min(h, mossMaxR + 1); z++)
            {
                for (int x = Math.Max(0, map.Entrance.X - mossMaxR); x <= Math.Min(w - 1, map.Entrance.X + mossMaxR); x++)
                {
                    int idx = z * w + x;
                    if (map.Cells[idx] != CaveCell.Floor) continue;
                    int dx = x - map.Entrance.X;
                    int dz = z - map.Entrance.Z;
                    if (dx * dx + dz * dz <= mossMaxR * mossMaxR)
                        mouthCandidates.Add((x, z));
                }
            }
            int mossPatches = rng.Next(CaveTuning.MossMinPatches, CaveTuning.MossMaxPatches + 1);
            SpawnPatchesFromCandidates(map, mouthCandidates, CaveBiome.Moss, mossPatches, -1, false, chamberFloorCounts, chamberBiomeCounts, rng);

            // 2. Rubble patches in Breakdown chambers.
            for (int i = 0; i < chambers.Count; i++)
            {
                var c = chambers[i];
                if (!c.Breakdown) continue;
                var candidates = CollectChamberFloorCells(map, c);
                int patches = rng.Next(CaveTuning.RubbleMinPatches, CaveTuning.RubbleMaxPatches + 1);
                SpawnPatchesFromCandidates(map, candidates, CaveBiome.Rubble, patches, c.Id, true, chamberFloorCounts, chamberBiomeCounts, rng);
            }

            // 3. Crystal clusters in 1 or 2 deep chambers far from the mouth.
            var sortedByDist = new List<CaveChamber>();
            for (int i = 1; i < chambers.Count; i++) sortedByDist.Add(chambers[i]);
            sortedByDist.Sort((a, b) =>
            {
                int da = (a.X - map.Entrance.X) * (a.X - map.Entrance.X) + (a.Z - map.Entrance.Z) * (a.Z - map.Entrance.Z);
                int db = (b.X - map.Entrance.X) * (b.X - map.Entrance.X) + (b.Z - map.Entrance.Z) * (b.Z - map.Entrance.Z);
                return db.CompareTo(da);
            });
            int crystalChambers = Math.Min(sortedByDist.Count, rng.Next(1, CaveTuning.CrystalMaxChambers + 1));
            int topPool = Math.Min(sortedByDist.Count, Math.Max(crystalChambers, sortedByDist.Count / 3 + 1));
            for (int k = 0; k < crystalChambers; k++)
            {
                var c = sortedByDist[rng.Next(topPool)];
                var candidates = CollectChamberFloorCells(map, c);
                int patches = rng.Next(1, CaveTuning.CrystalPatchesPerChamber + 1);
                SpawnPatchesFromCandidates(map, candidates, CaveBiome.Crystal, patches, c.Id, true, chamberFloorCounts, chamberBiomeCounts, rng);
            }

            // 4. Fungus patches in dead ends and near water.
            for (int i = 0; i < chambers.Count; i++)
            {
                var c = chambers[i];
                if (!c.DeadEnd || rng.NextDouble() >= CaveTuning.FungusDeadEndChance) continue;
                var candidates = CollectChamberFloorCells(map, c);
                SpawnPatchesFromCandidates(map, candidates, CaveBiome.Fungus, 1, c.Id, true, chamberFloorCounts, chamberBiomeCounts, rng);
            }

            var waterAdjCandidates = new List<(int X, int Z)>();
            int wr = CaveTuning.FungusNearWaterRadius;
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (map.Cells[z * w + x] != CaveCell.Water) continue;
                    for (int dz = -wr; dz <= wr; dz++)
                    {
                        int nz = z + dz;
                        if (nz < 0 || nz >= h) continue;
                        for (int dx = -wr; dx <= wr; dx++)
                        {
                            int nx = x + dx;
                            if (nx < 0 || nx >= w || dx * dx + dz * dz > wr * wr) continue;
                            int nIdx = nz * w + nx;
                            if (map.Cells[nIdx] == CaveCell.Floor && map.Biomes[nIdx] == CaveBiome.Bare)
                                waterAdjCandidates.Add((nx, nz));
                        }
                    }
                }
            }
            if (waterAdjCandidates.Count > 0)
            {
                int fPatches = rng.Next(1, CaveTuning.FungusWaterMaxPatches + 1);
                SpawnPatchesFromCandidates(map, waterAdjCandidates, CaveBiome.Fungus, fPatches, -1, false, chamberFloorCounts, chamberBiomeCounts, rng);
            }
        }

        static List<(int X, int Z)> CollectChamberFloorCells(CaveMap map, CaveChamber c)
        {
            var list = new List<(int X, int Z)>();
            int pad = (int)Math.Ceiling(EffectiveFootprintRadius(c.Radius, c.Kind)) + 2;
            int minX = Math.Max(0, c.X - pad);
            int maxX = Math.Min(map.Width - 1, c.X + pad);
            int minZ = Math.Max(0, c.Z - pad);
            int maxZ = Math.Min(map.Height - 1, c.Z + pad);

            for (int z = minZ; z <= maxZ; z++)
                for (int x = minX; x <= maxX; x++)
                {
                    int idx = z * map.Width + x;
                    if (map.ChamberGrid[idx] == c.Id && map.Cells[idx] == CaveCell.Floor && map.Biomes[idx] == CaveBiome.Bare)
                        list.Add((x, z));
                }
            return list;
        }

        static void SpawnPatchesFromCandidates(
            CaveMap map,
            List<(int X, int Z)> candidates,
            CaveBiome biome,
            int patchCount,
            int restrictChamberId,
            bool restrictToChamber,
            int[] chamberFloorCounts,
            int[,] chamberBiomeCounts,
            Random rng)
        {
            if (candidates.Count == 0) return;
            for (int p = 0; p < patchCount; p++)
            {
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    var seed = candidates[rng.Next(candidates.Count)];
                    int sIdx = seed.Z * map.Width + seed.X;
                    if (map.Cells[sIdx] != CaveCell.Floor || map.Biomes[sIdx] != CaveBiome.Bare) continue;
                    int targetSize = rng.Next(CaveTuning.BiomePatchMinCells, CaveTuning.BiomePatchMaxCells + 1);
                    if (GrowBiomeBlob(map, seed.X, seed.Z, biome, targetSize, restrictChamberId, restrictToChamber,
                            chamberFloorCounts, chamberBiomeCounts, rng))
                    {
                        break;
                    }
                }
            }
        }

        static bool GrowBiomeBlob(
            CaveMap map,
            int startX,
            int startZ,
            CaveBiome biome,
            int targetSize,
            int restrictChamberId,
            bool restrictToChamber,
            int[] chamberFloorCounts,
            int[,] chamberBiomeCounts,
            Random rng)
        {
            int w = map.Width;
            int h = map.Height;
            var frontier = new List<(int X, int Z)> { (startX, startZ) };
            var inFrontier = new HashSet<int> { startZ * w + startX };
            var painted = new List<int>();

            while (frontier.Count > 0 && painted.Count < targetSize)
            {
                int pick = rng.Next(frontier.Count);
                var (cx, cz) = frontier[pick];
                frontier.RemoveAt(pick);

                int idx = cz * w + cx;
                if (map.Cells[idx] != CaveCell.Floor || map.Biomes[idx] != CaveBiome.Bare) continue;

                int cId = map.ChamberGrid[idx];
                if (restrictToChamber && cId != restrictChamberId) continue;
                if (cId >= 0 && chamberFloorCounts[cId] > 40 && !(biome == CaveBiome.Rubble && map.Chambers[cId].Breakdown))
                {
                    int maxAllowed = (int)Math.Floor(chamberFloorCounts[cId] * CaveTuning.BiomeMaxChamberShare);
                    if (chamberBiomeCounts[cId, (int)biome] >= maxAllowed) continue;
                }

                map.Biomes[idx] = biome;
                painted.Add(idx);
                if (cId >= 0) chamberBiomeCounts[cId, (int)biome]++;

                for (int d = 0; d < CardDirs.Length; d++)
                {
                    int nx = cx + CardDirs[d].dx;
                    int nz = cz + CardDirs[d].dz;
                    if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                    int nIdx = nz * w + nx;
                    if (map.Cells[nIdx] != CaveCell.Floor || map.Biomes[nIdx] != CaveBiome.Bare) continue;
                    if (restrictToChamber && map.ChamberGrid[nIdx] != restrictChamberId) continue;
                    if (inFrontier.Add(nIdx)) frontier.Add((nx, nz));
                }
            }

            if (painted.Count < CaveTuning.BiomePatchMinCells)
            {
                for (int i = 0; i < painted.Count; i++)
                {
                    int idx = painted[i];
                    int cId = map.ChamberGrid[idx];
                    if (cId >= 0) chamberBiomeCounts[cId, (int)biome]--;
                    map.Biomes[idx] = CaveBiome.Bare;
                }
                return false;
            }
            return true;
        }

        static void PlaceVeins(
            CaveMap map,
            List<int> spineIds,
            List<int> mineTipIds,
            int coreId,
            HashSet<int> stalagmiteCells,
            Random rng)
        {
            int targetCount = map.Theme == CaveTheme.Mine
                ? rng.Next(CaveTuning.MineMinVeins, CaveTuning.MineMaxVeins + 1)
                : rng.Next(CaveTuning.OrdinaryMinVeins, CaveTuning.OrdinaryMaxVeins + 1);
            if (targetCount == 0) return;

            // Compute normalized route depth [0..1] for each chamber so deeper rooms hold more Iron.
            var routeProgress = new float[map.Chambers.Count];
            for (int s = 0; s < spineIds.Count; s++)
                routeProgress[spineIds[s]] = spineIds.Count > 1 ? s / (float)(spineIds.Count - 1) : 0f;
            for (int i = 0; i < map.Passages.Count; i++)
            {
                var p = map.Passages[i];
                if (!map.Chambers[p.To].OnSpine)
                    routeProgress[p.To] = routeProgress[p.From];
            }

            // Build the ordered list of ores to place.
            var oreQueue = new List<CaveOre>(targetCount);
            if (map.Theme == CaveTheme.Mine)
            {
                CaveOre dominant = RollOre(0.5f, rng);
                int dominantCount = (int)Math.Ceiling(targetCount * CaveTuning.MineDominantOreShare);
                for (int i = 0; i < dominantCount; i++) oreQueue.Add(dominant);
                for (int i = dominantCount; i < targetCount; i++) oreQueue.Add(RollOtherOre(dominant, rng));

                // Shuffle the ore list while keeping enough dominant veins.
                for (int i = oreQueue.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    var tmp = oreQueue[i];
                    oreQueue[i] = oreQueue[j];
                    oreQueue[j] = tmp;
                }
            }

            var usedCells = new HashSet<int>();
            var gapBlocked = new bool[map.Width * map.Height];
            var chamberVeinCount = new int[map.Chambers.Count];
            var passageCentreCells = BuildRequiredWalkableSet(map);
            var candidateChambers = new List<int>();
            for (int i = 0; i < map.Chambers.Count; i++)
                if (i != coreId) candidateChambers.Add(i);

            // Place guaranteed veins at the ends of Mine extra galleries first.
            int placed = 0;
            for (int i = 0; i < mineTipIds.Count && placed < targetCount; i++)
            {
                int tipId = mineTipIds[i];
                if (tipId == coreId || chamberVeinCount[tipId] >= CaveTuning.MaxVeinsPerChamber) continue;
                var ore = map.Theme == CaveTheme.Mine ? oreQueue[placed] : RollOre(routeProgress[tipId], rng);
                if (TryPlaceVeinInChamber(map, tipId, ore, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount, rng))
                    placed++;
            }

            // Collect passage wall spots so Mines and spread-out caves also use passage walls.
            var passageWallSpots = CollectAllValidWallCells(map, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount, passageOnly: true);

            // Spread remaining veins across chambers (capped at MaxVeinsPerChamber) and passage walls.
            int guard = 0;
            while (placed < targetCount && guard < targetCount * 20)
            {
                guard++;
                bool tryPassage = passageWallSpots.Count > 0 && (map.Theme == CaveTheme.Mine ? guard % 2 == 0 : rng.NextDouble() < 0.35);
                if (tryPassage)
                {
                    int pick = rng.Next(passageWallSpots.Count);
                    var seed = passageWallSpots[pick];
                    passageWallSpots.RemoveAt(pick);
                    var ore = map.Theme == CaveTheme.Mine ? oreQueue[placed] : RollOre(0.5f, rng);
                    if (TryGrowVeinFrom(map, seed.X, seed.Z, ore, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount, rng))
                        placed++;
                    continue;
                }

                int cId = candidateChambers[rng.Next(candidateChambers.Count)];
                if (chamberVeinCount[cId] >= CaveTuning.MaxVeinsPerChamber) continue;
                var cOre = map.Theme == CaveTheme.Mine ? oreQueue[placed] : RollOre(routeProgress[cId], rng);
                if (TryPlaceVeinInChamber(map, cId, cOre, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount, rng))
                    placed++;
            }

            // Fallback global scan over all valid wall cells (respecting MaxVeinsPerChamber and VeinMinGap).
            if (placed < targetCount)
            {
                var allWallSpots = CollectAllValidWallCells(map, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount, passageOnly: false);
                while (placed < targetCount && allWallSpots.Count > 0)
                {
                    int pick = rng.Next(allWallSpots.Count);
                    var seed = allWallSpots[pick];
                    allWallSpots.RemoveAt(pick);
                    if (!IsValidVeinWallCell(map, seed.X, seed.Z, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount)) continue;
                    var ore = map.Theme == CaveTheme.Mine ? oreQueue[placed] : RollOre(0.5f, rng);
                    if (TryGrowVeinFrom(map, seed.X, seed.Z, ore, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount, rng))
                        placed++;
                }
            }
        }

        static CaveOre RollOre(float routeProgress, Random rng)
        {
            double copper = CaveTuning.OreCopperWeight;
            double coal = CaveTuning.OreCoalWeight;
            double iron = CaveTuning.OreIronWeight + routeProgress * CaveTuning.IronDepthBonusWeight;
            double total = copper + coal + iron;
            double roll = rng.NextDouble() * total;
            if ((roll -= copper) < 0) return CaveOre.Copper;
            if ((roll -= coal) < 0) return CaveOre.Coal;
            return CaveOre.Iron;
        }

        static CaveOre RollOtherOre(CaveOre exclude, Random rng)
        {
            if (exclude == CaveOre.Copper) return rng.NextDouble() < 0.6 ? CaveOre.Coal : CaveOre.Iron;
            if (exclude == CaveOre.Coal) return rng.NextDouble() < 0.65 ? CaveOre.Copper : CaveOre.Iron;
            return rng.NextDouble() < 0.55 ? CaveOre.Copper : CaveOre.Coal;
        }

        public static string ResourceIdFor(CaveOre ore)
        {
            switch (ore)
            {
                case CaveOre.Copper: return "mineral_cobre";
                case CaveOre.Iron: return "mineral_hierro";
                default: return "carbon";
            }
        }

        static HashSet<int> BuildRequiredWalkableSet(CaveMap map)
        {
            int w = map.Width;
            int h = map.Height;
            var set = new HashSet<int>();

            for (int i = 0; i < map.Passages.Count; i++)
            {
                var cl = map.Passages[i].CentreLine;
                for (int j = 0; j < cl.Count; j++)
                {
                    var cur = cl[j];
                    if (map.InBounds(cur.X, cur.Z))
                        set.Add(cur.Z * w + cur.X);
                    if (j > 0)
                    {
                        var prev = cl[j - 1];
                        int dx = cur.X - prev.X;
                        int dz = cur.Z - prev.Z;
                        if (Math.Abs(dx) == 1 && Math.Abs(dz) == 1)
                        {
                            if (map.InBounds(prev.X + dx, prev.Z))
                                set.Add(prev.Z * w + (prev.X + dx));
                            if (map.InBounds(prev.X, prev.Z + dz))
                                set.Add((prev.Z + dz) * w + prev.X);
                        }
                    }
                }
            }

            if (map.InBounds(map.Entrance.X, map.Entrance.Z))
                set.Add(map.Entrance.Z * w + map.Entrance.X);

            if (map.Chambers.Count > 0)
            {
                var ent = map.Chambers[0];
                for (int z = 0; z <= ent.Z; z++)
                {
                    if (z < 0 || z >= h) continue;
                    for (int dx = -CaveTuning.MouthHalfWidth; dx <= CaveTuning.MouthHalfWidth; dx++)
                    {
                        int x = ent.X + dx;
                        if (x >= 0 && x < w)
                            set.Add(z * w + x);
                    }
                }
            }

            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var c = map.Chambers[i];
                if (map.InBounds(c.X, c.Z))
                    set.Add(c.Z * w + c.X);
                if (c.Kind == DungeonRoomKind.Combat)
                {
                    int r = CaveTuning.CombatMinClearSquare;
                    for (int dz = -r; dz <= r; dz++)
                    {
                        int z = c.Z + dz;
                        if (z < 0 || z >= h) continue;
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int x = c.X + dx;
                            if (x >= 0 && x < w)
                                set.Add(z * w + x);
                        }
                    }
                }
            }

            return set;
        }

        static bool TryPlaceVeinInChamber(
            CaveMap map,
            int chamberId,
            CaveOre ore,
            int coreId,
            HashSet<int> usedCells,
            bool[] gapBlocked,
            HashSet<int> stalagmiteCells,
            HashSet<int> passageCentreCells,
            int[] chamberVeinCount,
            Random rng)
        {
            if (chamberVeinCount[chamberId] >= CaveTuning.MaxVeinsPerChamber) return false;

            var c = map.Chambers[chamberId];
            int pad = (int)Math.Ceiling(EffectiveFootprintRadius(c.Radius, c.Kind)) + 3;
            int minX = Math.Max(1, c.X - pad);
            int maxX = Math.Min(map.Width - 2, c.X + pad);
            int minZ = Math.Max(1, c.Z - pad);
            int maxZ = Math.Min(map.Height - 2, c.Z + pad);

            var wallSpots = new List<(int X, int Z)>();
            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (!IsValidVeinWallCell(map, x, z, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount)) continue;
                    bool touchesThisChamber = false;
                    for (int d = 0; d < CardDirs.Length; d++)
                        if (map.ChamberAt(x + CardDirs[d].dx, z + CardDirs[d].dz) == chamberId)
                        { touchesThisChamber = true; break; }
                    if (touchesThisChamber) wallSpots.Add((x, z));
                }
            }

            if (wallSpots.Count == 0) return false;
            for (int attempt = 0; attempt < Math.Min(8, wallSpots.Count); attempt++)
            {
                var seed = wallSpots[rng.Next(wallSpots.Count)];
                if (TryGrowVeinFrom(map, seed.X, seed.Z, ore, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount, rng))
                    return true;
            }
            return false;
        }

        static List<(int X, int Z)> CollectAllValidWallCells(
            CaveMap map,
            int coreId,
            HashSet<int> usedCells,
            bool[] gapBlocked,
            HashSet<int> stalagmiteCells,
            HashSet<int> passageCentreCells,
            int[] chamberVeinCount,
            bool passageOnly)
        {
            var list = new List<(int X, int Z)>();
            for (int z = 1; z < map.Height - 1; z++)
            {
                for (int x = 1; x < map.Width - 1; x++)
                {
                    if (!IsValidVeinWallCell(map, x, z, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount))
                        continue;
                    if (passageOnly)
                    {
                        bool touchesAnyChamber = false;
                        for (int d = 0; d < Dir8.Length; d++)
                        {
                            if (map.ChamberAt(x + Dir8[d].dx, z + Dir8[d].dz) >= 0)
                            { touchesAnyChamber = true; break; }
                        }
                        if (touchesAnyChamber) continue;
                    }
                    list.Add((x, z));
                }
            }
            return list;
        }

        static bool IsValidVeinWallCell(
            CaveMap map,
            int x,
            int z,
            int coreId,
            HashSet<int> usedCells,
            bool[] gapBlocked,
            HashSet<int> stalagmiteCells,
            HashSet<int> passageCentreCells,
            int[] chamberVeinCount)
        {
            if (x < 1 || x >= map.Width - 1 || z < 1 || z >= map.Height - 1) return false;
            int idx = z * map.Width + x;
            if (map.Cells[idx] != CaveCell.Rock) return false;
            if (map.ChamberGrid[idx] == coreId) return false;
            if (usedCells.Contains(idx) || gapBlocked[idx] || stalagmiteCells.Contains(idx) || passageCentreCells.Contains(idx))
                return false;

            for (int d = 0; d < Dir8.Length; d++)
            {
                int nx = x + Dir8[d].dx;
                int nz = z + Dir8[d].dz;
                if (!map.InBounds(nx, nz)) continue;
                int cid = map.ChamberGrid[nz * map.Width + nx];
                if (cid == coreId) return false;
                if (cid >= 0 && chamberVeinCount[cid] >= CaveTuning.MaxVeinsPerChamber) return false;
            }

            bool touchesFloor = false;
            for (int d = 0; d < CardDirs.Length; d++)
            {
                int nx = x + CardDirs[d].dx;
                int nz = z + CardDirs[d].dz;
                if (map.InBounds(nx, nz) && map.Cells[nz * map.Width + nx] == CaveCell.Floor)
                {
                    touchesFloor = true;
                    break;
                }
            }
            return touchesFloor;
        }

        static bool TryGrowVeinFrom(
            CaveMap map,
            int sx,
            int sz,
            CaveOre ore,
            int coreId,
            HashSet<int> usedCells,
            bool[] gapBlocked,
            HashSet<int> stalagmiteCells,
            HashSet<int> passageCentreCells,
            int[] chamberVeinCount,
            Random rng)
        {
            if (!IsValidVeinWallCell(map, sx, sz, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount))
                return false;

            int targetLen = rng.Next(CaveTuning.VeinMinLength, CaveTuning.VeinMaxLength + 1);
            var run = new List<(int X, int Z)>(targetLen) { (sx, sz) };
            var localUsed = new HashSet<int> { sz * map.Width + sx };

            while (run.Count < targetLen)
            {
                var head = run[run.Count - 1];
                var nextOptions = new List<(int X, int Z)>();

                // Prefer 4-connected wall runs first, then 8-connected diagonal wall steps.
                for (int d = 0; d < CardDirs.Length; d++)
                {
                    int nx = head.X + CardDirs[d].dx;
                    int nz = head.Z + CardDirs[d].dz;
                    int nIdx = nz * map.Width + nx;
                    if (!localUsed.Contains(nIdx) && IsValidVeinWallCell(map, nx, nz, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount))
                        nextOptions.Add((nx, nz));
                }
                if (nextOptions.Count == 0)
                {
                    for (int d = 4; d < Dir8.Length; d++)
                    {
                        int nx = head.X + Dir8[d].dx;
                        int nz = head.Z + Dir8[d].dz;
                        int nIdx = nz * map.Width + nx;
                        if (!localUsed.Contains(nIdx) && IsValidVeinWallCell(map, nx, nz, coreId, usedCells, gapBlocked, stalagmiteCells, passageCentreCells, chamberVeinCount))
                            nextOptions.Add((nx, nz));
                    }
                }
                if (nextOptions.Count == 0) break;

                var chosen = nextOptions[rng.Next(nextOptions.Count)];
                run.Add(chosen);
                localUsed.Add(chosen.Z * map.Width + chosen.X);
            }

            if (run.Count < CaveTuning.VeinMinLength) return false;

            var touchedChambers = new HashSet<int>();
            int gapSq = CaveTuning.VeinMinGap * CaveTuning.VeinMinGap;
            int units = 0;
            for (int i = 0; i < run.Count; i++)
            {
                int vx = run[i].X;
                int vz = run[i].Z;
                usedCells.Add(vz * map.Width + vx);
                units += rng.Next(CaveTuning.VeinMinUnitsPerCell, CaveTuning.VeinMaxUnitsPerCell + 1);

                for (int d = 0; d < Dir8.Length; d++)
                {
                    int nx = vx + Dir8[d].dx;
                    int nz = vz + Dir8[d].dz;
                    if (!map.InBounds(nx, nz)) continue;
                    int cid = map.ChamberGrid[nz * map.Width + nx];
                    if (cid >= 0) touchedChambers.Add(cid);
                }

                for (int dz = -CaveTuning.VeinMinGap; dz <= CaveTuning.VeinMinGap; dz++)
                {
                    int gz = vz + dz;
                    if (gz < 0 || gz >= map.Height) continue;
                    for (int dx = -CaveTuning.VeinMinGap; dx <= CaveTuning.VeinMinGap; dx++)
                    {
                        int gx = vx + dx;
                        if (gx < 0 || gx >= map.Width) continue;
                        if (dx * dx + dz * dz < gapSq)
                            gapBlocked[gz * map.Width + gx] = true;
                    }
                }
            }

            foreach (int cid in touchedChambers)
                chamberVeinCount[cid]++;

            var vein = new CaveVein
            {
                Ore = ore,
                ResourceId = ResourceIdFor(ore),
                Units = units,
            };
            vein.Cells.AddRange(run);
            map.Veins.Add(vein);
            return true;
        }

        static void PlaceSecretChambers(CaveMap map, DungeonPlan plan, Random rng)
        {
            if (plan.Secrets == null || plan.Secrets.Count == 0) return;

            var veinCells = new HashSet<(int X, int Z)>();
            for (int i = 0; i < map.Veins.Count; i++)
            {
                var cells = map.Veins[i].Cells;
                for (int j = 0; j < cells.Count; j++) veinCells.Add(cells[j]);
            }

            var usedFeatureCells = new HashSet<(int X, int Z)>();
            for (int i = 0; i < map.Features.Count; i++)
                usedFeatureCells.Add((map.Features[i].X, map.Features[i].Z));

            var reservedDoorCells = new HashSet<(int X, int Z)>();

            var hosts = new List<CaveChamber>();
            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var c = map.Chambers[i];
                if (c.Secret) continue;
                if (c.Kind == DungeonRoomKind.Combat || (c.DeadEnd && c.PlanRoom < 0))
                    hosts.Add(c);
            }
            if (hosts.Count == 0) return;

            // Shuffle eligible hosts so secrets distribute across combat rooms and dead-end nooks.
            for (int i = hosts.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = hosts[i];
                hosts[i] = hosts[j];
                hosts[j] = tmp;
            }

            for (int secretIdx = 0; secretIdx < plan.Secrets.Count; secretIdx++)
            {
                float radius = rng.Next(CaveTuning.SecretMinRadius, CaveTuning.SecretMaxRadius + 1);
                var noise = RollChamberNoise(rng);
                int doorLen = rng.Next(CaveTuning.SecretDoorMinCells, CaveTuning.SecretDoorMaxCells + 1);
                int gap = rng.Next(CaveTuning.SecretMinGap, CaveTuning.SecretMaxGap + 1);
                var trigger = (SecretTrigger)rng.Next(3);
                var hintKind = (SecretHintKind)rng.Next(3);

                bool placed = false;
                int attempts = 0;
                for (int pass = 0; pass < 2 && !placed && attempts < CaveTuning.SecretMaxPlacementAttempts; pass++)
                {
                    bool allowExpand = pass == 1;
                    for (int h = 0; h < hosts.Count && !placed && attempts < CaveTuning.SecretMaxPlacementAttempts; h++)
                    {
                        var host = hosts[(h + secretIdx) % hosts.Count];
                        if (TryPlaceSecretOffHost(map, host, secretIdx, radius, noise, doorLen, gap, trigger, hintKind,
                                allowExpand, veinCells, usedFeatureCells, reservedDoorCells, rng, ref attempts))
                        {
                            placed = true;
                        }
                    }
                }
            }
        }

        static bool TryPlaceSecretOffHost(
            CaveMap map,
            CaveChamber host,
            int secretIdx,
            float radius,
            (double P1, double P2, double P3) noise,
            int doorLen,
            int gap,
            SecretTrigger trigger,
            SecretHintKind hintKind,
            bool allowExpand,
            HashSet<(int X, int Z)> veinCells,
            HashSet<(int X, int Z)> usedFeatureCells,
            HashSet<(int X, int Z)> reservedDoorCells,
            Random rng,
            ref int attempts)
        {
            var anchors = CollectSecretHostAnchors(map, host, veinCells, reservedDoorCells, rng);
            if (anchors.Count == 0) return false;

            var baselineVisited = FloodFill(map, map.Entrance, blockedChamberId: -1);
            bool baselineConnected = AllChambersAndPassagesReached(map, baselineVisited, includeSecrets: false);

            for (int a = 0; a < anchors.Count && attempts < CaveTuning.SecretMaxPlacementAttempts; a++)
            {
                var (hx, hz, dx, dz) = anchors[a];
                if (!TryBuildSecretPlacement(map, host, hx, hz, dx, dz, radius, noise, doorLen, gap, allowExpand,
                        veinCells, usedFeatureCells, reservedDoorCells,
                        out int sx, out int sz, out var doorCells, out var passageCells, out var chamberCells,
                        out var hintCell, out int addLeft, out int addRight, out int addTop))
                {
                    continue;
                }

                bool expanded = addLeft > 0 || addRight > 0 || addTop > 0;
                int prevW = map.Width;
                int prevH = map.Height;
                var prevCells = (CaveCell[])map.Cells.Clone();
                var prevBiomes = (CaveBiome[])map.Biomes.Clone();
                var prevChamberGrid = (int[])map.ChamberGrid.Clone();
                var prevHeights = (float[])map.Heights.Clone();
                int prevChamberCount = map.Chambers.Count;
                int prevFeatureCount = map.Features.Count;
                int prevDoorCount = map.SecretDoors.Count;
                var prevReservedDoors = new HashSet<(int X, int Z)>(reservedDoorCells);
                var prevUsedFeatures = new HashSet<(int X, int Z)>(usedFeatureCells);

                if (expanded)
                {
                    ExpandMapForSecret(map, addLeft, addRight, addTop, veinCells, usedFeatureCells, reservedDoorCells);
                    sx += addLeft;
                    hintCell = (hintCell.X + addLeft, hintCell.Z);
                    for (int i = 0; i < doorCells.Count; i++) doorCells[i] = (doorCells[i].X + addLeft, doorCells[i].Z);
                    for (int i = 0; i < passageCells.Count; i++) passageCells[i] = (passageCells[i].X + addLeft, passageCells[i].Z);
                    for (int i = 0; i < chamberCells.Count; i++) chamberCells[i] = (chamberCells[i].X + addLeft, chamberCells[i].Z);
                    hx += addLeft;
                }

                int secretChamberId = map.Chambers.Count;
                map.Chambers.Add(new CaveChamber
                {
                    Id = secretChamberId,
                    Kind = DungeonRoomKind.Chest,
                    PlanRoom = -1,
                    Secret = true,
                    SecretIndex = secretIdx,
                    X = sx,
                    Z = sz,
                    Radius = radius,
                    Depth = host.Depth,
                    DeadEnd = true,
                    OnSpine = false,
                });

                for (int i = 0; i < chamberCells.Count; i++)
                {
                    int idx = chamberCells[i].Z * map.Width + chamberCells[i].X;
                    map.Cells[idx] = CaveCell.Floor;
                    map.ChamberGrid[idx] = secretChamberId;
                    map.Heights[idx] = host.Depth;
                }

                for (int i = 0; i < passageCells.Count; i++)
                {
                    int idx = passageCells[i].Z * map.Width + passageCells[i].X;
                    map.Cells[idx] = CaveCell.Floor;
                    map.Heights[idx] = host.Depth;
                }

                for (int i = 0; i < doorCells.Count; i++)
                {
                    int idx = doorCells[i].Z * map.Width + doorCells[i].X;
                    map.Heights[idx] = host.Depth;
                    reservedDoorCells.Add(doorCells[i]);
                }

                if (hintKind == SecretHintKind.FungusTrail)
                    PaintSecretFungusTrail(map, host, hx, hz, dx, dz, hintCell);

                map.Features.Add(new CaveFeature
                {
                    Kind = CaveFeatureKind.SecretHint,
                    HintKind = hintKind,
                    X = hintCell.X,
                    Z = hintCell.Z,
                    PassageIndex = -1,
                    ChamberId = host.Id,
                });
                usedFeatureCells.Add(hintCell);

                var door = new CaveSecretDoor
                {
                    ChamberId = secretChamberId,
                    HostChamberId = host.Id,
                    Trigger = trigger,
                    HintKind = hintKind,
                    HintCell = hintCell,
                };
                door.Cells.AddRange(doorCells);
                map.SecretDoors.Add(door);

                var visited = FloodFill(map, map.Entrance, blockedChamberId: -1);
                if (!visited[sz * map.Width + sx] && (!baselineConnected || AllChambersAndPassagesReached(map, visited, includeSecrets: false)))
                    return true;

                // Undo this secret placement if it broke reachability of any non-secret chamber or passage.
                attempts++;
                map.Chambers.RemoveRange(prevChamberCount, map.Chambers.Count - prevChamberCount);
                map.Features.RemoveRange(prevFeatureCount, map.Features.Count - prevFeatureCount);
                map.SecretDoors.RemoveRange(prevDoorCount, map.SecretDoors.Count - prevDoorCount);
                if (expanded)
                {
                    ShiftMapCoordinates(map, -addLeft, 0);
                    if (addLeft != 0) ShiftPointSet(veinCells, -addLeft, 0);
                }
                map.Width = prevW;
                map.Height = prevH;
                map.Cells = prevCells;
                map.Biomes = prevBiomes;
                map.ChamberGrid = prevChamberGrid;
                map.Heights = prevHeights;
                reservedDoorCells.Clear();
                foreach (var pt in prevReservedDoors) reservedDoorCells.Add(pt);
                usedFeatureCells.Clear();
                foreach (var pt in prevUsedFeatures) usedFeatureCells.Add(pt);
            }
            return false;
        }

        static List<(int X, int Z, int Dx, int Dz)> CollectSecretHostAnchors(
            CaveMap map,
            CaveChamber host,
            HashSet<(int X, int Z)> veinCells,
            HashSet<(int X, int Z)> reservedDoorCells,
            Random rng)
        {
            var outward = new List<(int X, int Z, int Dx, int Dz)>();
            var other = new List<(int X, int Z, int Dx, int Dz)>();
            int pad = (int)Math.Ceiling(EffectiveFootprintRadius(host.Radius, host.Kind)) + 2;
            int minX = Math.Max(1, host.X - pad);
            int maxX = Math.Min(map.Width - 2, host.X + pad);
            int minZ = Math.Max(CaveTuning.RockMargin, host.Z - pad);
            int maxZ = Math.Min(map.Height - 2, host.Z + pad);

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (x == map.Entrance.X && z == map.Entrance.Z) continue;
                    int idx = z * map.Width + x;
                    if (map.ChamberGrid[idx] != host.Id || map.Cells[idx] != CaveCell.Floor) continue;

                    for (int d = 0; d < CardDirs.Length; d++)
                    {
                        int dx = CardDirs[d].dx;
                        int dz = CardDirs[d].dz;
                        int wx = x + dx;
                        int wz = z + dz;
                        if (wz < CaveTuning.RockMargin) continue;
                        if (map.Cell(wx, wz) != CaveCell.Rock) continue;
                        if (veinCells.Contains((wx, wz)) || reservedDoorCells.Contains((wx, wz))) continue;

                        if ((x - host.X) * dx + (z - host.Z) * dz > 0)
                            outward.Add((x, z, dx, dz));
                        else
                            other.Add((x, z, dx, dz));
                    }
                }
            }

            ShuffleList(outward, rng);
            ShuffleList(other, rng);
            outward.AddRange(other);
            return outward;
        }

        static void ShuffleList<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        static bool TryBuildSecretPlacement(
            CaveMap map,
            CaveChamber host,
            int hx,
            int hz,
            int dx,
            int dz,
            float radius,
            (double P1, double P2, double P3) noise,
            int doorLen,
            int gap,
            bool allowExpand,
            HashSet<(int X, int Z)> veinCells,
            HashSet<(int X, int Z)> usedFeatureCells,
            HashSet<(int X, int Z)> reservedDoorCells,
            out int sx,
            out int sz,
            out List<(int X, int Z)> doorCells,
            out List<(int X, int Z)> passageCells,
            out List<(int X, int Z)> chamberCells,
            out (int X, int Z) hintCell,
            out int addLeft,
            out int addRight,
            out int addTop)
        {
            sx = 0;
            sz = 0;
            doorCells = null;
            passageCells = null;
            chamberCells = null;
            hintCell = default;
            addLeft = 0;
            addRight = 0;
            addTop = 0;

            float localBackR = LocalChamberRadius(radius, DungeonRoomKind.Chest, noise, -dx, -dz);
            int centerDist = gap + 1 + (int)Math.Floor(localBackR);
            sx = hx + dx * centerDist;
            sz = hz + dz * centerDist;

            if (IsInMouthCorridor(sx, sz, radius, DungeonRoomKind.Chest, map.Chambers[0])) return false;

            doorCells = new List<(int X, int Z)>(doorLen);
            var doorSet = new HashSet<(int X, int Z)>();
            for (int s = 1; s <= doorLen; s++)
            {
                var pt = (hx + dx * s, hz + dz * s);
                if (pt.Item2 < CaveTuning.RockMargin) return false;
                if (!map.InBounds(pt.Item1, pt.Item2)) return false;
                doorCells.Add(pt);
                doorSet.Add(pt);
            }

            // shortcut: secret passages are carved as straight 1-cell tunnels (not added to map.Passages) so the 1-2 door cells seal the whole width cleanly without disturbing open-graph checks.
            passageCells = new List<(int X, int Z)>(gap - doorLen);
            var passageSet = new HashSet<(int X, int Z)>();
            for (int s = doorLen + 1; s <= gap; s++)
            {
                var pt = (hx + dx * s, hz + dz * s);
                if (pt.Item2 < CaveTuning.RockMargin) return false;
                passageCells.Add(pt);
                passageSet.Add(pt);
            }

            chamberCells = new List<(int X, int Z)>();
            var chamberSet = new HashSet<(int X, int Z)>();
            int maxR = (int)Math.Ceiling(EffectiveFootprintRadius(radius, DungeonRoomKind.Chest)) + 1;
            int minCx = int.MaxValue, maxCx = int.MinValue;
            int minCz = int.MaxValue, maxCz = int.MinValue;
            for (int dz0 = -maxR; dz0 <= maxR; dz0++)
            {
                int gz = sz + dz0;
                for (int dx0 = -maxR; dx0 <= maxR; dx0++)
                {
                    int gx = sx + dx0;
                    double dist = Math.Sqrt(dx0 * dx0 + dz0 * dz0);
                    double localR = LocalChamberRadius(radius, DungeonRoomKind.Chest, noise, dx0, dz0);
                    if (dist <= localR)
                    {
                        chamberCells.Add((gx, gz));
                        chamberSet.Add((gx, gz));
                        if (gx < minCx) minCx = gx;
                        if (gx > maxCx) maxCx = gx;
                        if (gz < minCz) minCz = gz;
                        if (gz > maxCz) maxCz = gz;
                    }
                }
            }
            if (chamberCells.Count == 0) return false;

            // Keep the secret chamber away from the south mouth margin.
            if (minCz - CaveTuning.SecretChamberRockGap < CaveTuning.RockMargin) return false;

            // Verify the last passage cell connects 4-adjacent to the secret chamber.
            var lastPass = passageCells[passageCells.Count - 1];
            bool connectsToChamber = false;
            for (int d = 0; d < CardDirs.Length; d++)
            {
                if (chamberSet.Contains((lastPass.X + CardDirs[d].dx, lastPass.Z + CardDirs[d].dz)))
                { connectsToChamber = true; break; }
            }
            if (!connectsToChamber) return false;

            // Compute bounds and optional expansion while keeping final width and height within MaxMapSide.
            int reqMinX = minCx - CaveTuning.RockMargin;
            int reqMaxX = maxCx + CaveTuning.RockMargin;
            int reqMaxZ = maxCz + CaveTuning.RockMargin;
            if (!allowExpand)
            {
                if (reqMinX < 0 || reqMaxX >= map.Width || reqMaxZ >= map.Height) return false;
            }
            else
            {
                addLeft = reqMinX < 0 ? -reqMinX : 0;
                addRight = reqMaxX >= map.Width ? reqMaxX - (map.Width - 1) : 0;
                addTop = reqMaxZ >= map.Height ? reqMaxZ - (map.Height - 1) : 0;
                if (map.Width + addLeft + addRight > CaveTuning.MaxMapSide || map.Height + addTop > CaveTuning.MaxMapSide)
                    return false;
            }

            // Validate door cells: all Rock, untouched, and only doorCells[0] touches (hx, hz).
            for (int i = 0; i < doorCells.Count; i++)
            {
                var (x, z) = doorCells[i];
                if (!IsUntouchedRock(map, x, z, veinCells, reservedDoorCells)) return false;
                for (int d = 0; d < CardDirs.Length; d++)
                {
                    int nx = x + CardDirs[d].dx;
                    int nz = z + CardDirs[d].dz;
                    if (i == 0 && nx == hx && nz == hz) continue;
                    if (doorSet.Contains((nx, nz)) || passageSet.Contains((nx, nz))) continue;
                    if (map.InBounds(nx, nz) && map.Walkable(nx, nz)) return false;
                }
                for (int d = 0; d < Dir8.Length; d++)
                {
                    int nx = x + Dir8[d].dx;
                    int nz = z + Dir8[d].dz;
                    if (doorSet.Contains((nx, nz)) || passageSet.Contains((nx, nz))) continue;
                    if (map.InBounds(nx, nz) && map.Walkable(nx, nz) && map.ChamberAt(nx, nz) != host.Id) return false;
                }
            }

            // Validate carved passage cells: all untouched rock with an untouched 8-neighbour rock buffer.
            for (int i = 0; i < passageCells.Count; i++)
            {
                var (px, pz) = passageCells[i];
                if (!IsUntouchedRock(map, px, pz, veinCells, reservedDoorCells)) return false;
                for (int d = 0; d < Dir8.Length; d++)
                {
                    int nx = px + Dir8[d].dx;
                    int nz = pz + Dir8[d].dz;
                    if (doorSet.Contains((nx, nz)) || passageSet.Contains((nx, nz)) || chamberSet.Contains((nx, nz))) continue;
                    if (!IsUntouchedRock(map, nx, nz, veinCells, reservedDoorCells)) return false;
                }
            }

            // Validate secret chamber cells and a 2-cell rock gap around them (except at its own passage).
            for (int i = 0; i < chamberCells.Count; i++)
            {
                var (cx, cz) = chamberCells[i];
                if (!IsUntouchedRock(map, cx, cz, veinCells, reservedDoorCells)) return false;
                for (int bz = -CaveTuning.SecretChamberRockGap; bz <= CaveTuning.SecretChamberRockGap; bz++)
                {
                    for (int bx = -CaveTuning.SecretChamberRockGap; bx <= CaveTuning.SecretChamberRockGap; bx++)
                    {
                        int nx = cx + bx;
                        int nz = cz + bz;
                        if (chamberSet.Contains((nx, nz)) || passageSet.Contains((nx, nz))) continue;
                        if (!IsUntouchedRock(map, nx, nz, veinCells, reservedDoorCells)) return false;
                    }
                }
            }

            var foundHint = FindSecretHintCell(map, host, hx, hz, dx, dz, doorCells[0], usedFeatureCells);
            if (!foundHint.HasValue) return false;
            hintCell = foundHint.Value;
            return true;
        }

        static bool IsUntouchedRock(CaveMap map, int x, int z, HashSet<(int X, int Z)> veinCells, HashSet<(int X, int Z)> reservedDoorCells)
        {
            if (!map.InBounds(x, z)) return true; // outside current grid is solid rock
            int idx = z * map.Width + x;
            if (map.Cells[idx] != CaveCell.Rock || map.ChamberGrid[idx] >= 0) return false;
            if (veinCells.Contains((x, z)) || reservedDoorCells.Contains((x, z))) return false;
            return true;
        }

        static (int X, int Z)? FindSecretHintCell(
            CaveMap map,
            CaveChamber host,
            int hx,
            int hz,
            int dx,
            int dz,
            (int X, int Z) door0,
            HashSet<(int X, int Z)> usedFeatureCells)
        {
            // Prefer walkable cells inside host within 2 cells of door0 (Manhattan <= 2 implies Euclidean <= 2).
            var candidates = new List<(int X, int Z)>();
            int stepBackX = hx - dx;
            int stepBackZ = hz - dz;
            if (IsValidHintSpot(map, host.Id, stepBackX, stepBackZ, door0, usedFeatureCells))
                candidates.Add((stepBackX, stepBackZ));
            if (IsValidHintSpot(map, host.Id, hx, hz, door0, usedFeatureCells))
                candidates.Add((hx, hz));

            for (int r = 1; r <= CaveTuning.SecretHintMaxDistance; r++)
            {
                for (int oz = -r; oz <= r; oz++)
                {
                    for (int ox = -r; ox <= r; ox++)
                    {
                        int cx = door0.X + ox;
                        int cz = door0.Z + oz;
                        if (IsValidHintSpot(map, host.Id, cx, cz, door0, usedFeatureCells))
                            candidates.Add((cx, cz));
                    }
                }
            }

            if (candidates.Count > 0) return candidates[0];
            if (map.InBounds(hx, hz) && map.Walkable(hx, hz) && map.ChamberAt(hx, hz) == host.Id && (hx, hz) != map.Entrance)
                return (hx, hz);
            return null;
        }

        static bool IsValidHintSpot(
            CaveMap map,
            int hostId,
            int x,
            int z,
            (int X, int Z) door0,
            HashSet<(int X, int Z)> usedFeatureCells)
        {
            if (!map.InBounds(x, z)) return false;
            if (x == map.Entrance.X && z == map.Entrance.Z) return false;
            int manhattan = Math.Abs(x - door0.X) + Math.Abs(z - door0.Z);
            if (manhattan > CaveTuning.SecretHintMaxDistance) return false;
            int idx = z * map.Width + x;
            if (map.ChamberGrid[idx] != hostId || map.Cells[idx] != CaveCell.Floor) return false;
            return !usedFeatureCells.Contains((x, z));
        }

        static void PaintSecretFungusTrail(CaveMap map, CaveChamber host, int hx, int hz, int dx, int dz, (int X, int Z) hintCell)
        {
            int hostFloor = 0;
            int hostFungus = 0;
            for (int i = 0; i < map.Cells.Length; i++)
            {
                if (map.Cells[i] != CaveCell.Rock && map.ChamberGrid[i] == host.Id)
                {
                    hostFloor++;
                    if (map.Biomes[i] == CaveBiome.Fungus) hostFungus++;
                }
            }
            int maxFungus = hostFloor > 40 ? (int)Math.Floor(hostFloor * 0.58) : hostFloor;

            for (int k = 0; k < CaveTuning.SecretFungusTrailLength && hostFungus < maxFungus; k++)
            {
                int x = hx - k * dx;
                int z = hz - k * dz;
                if (!map.InBounds(x, z)) break;
                int idx = z * map.Width + x;
                if (map.ChamberGrid[idx] != host.Id || map.Cells[idx] != CaveCell.Floor) break;
                if (map.Biomes[idx] != CaveBiome.Fungus)
                {
                    map.Biomes[idx] = CaveBiome.Fungus;
                    hostFungus++;
                }
            }
            if (hostFungus < maxFungus && map.InBounds(hintCell.X, hintCell.Z))
            {
                int hIdx = hintCell.Z * map.Width + hintCell.X;
                if (map.ChamberGrid[hIdx] == host.Id && map.Cells[hIdx] == CaveCell.Floor && map.Biomes[hIdx] != CaveBiome.Fungus)
                    map.Biomes[hIdx] = CaveBiome.Fungus;
            }
        }

        static void ExpandMapForSecret(
            CaveMap map,
            int addLeft,
            int addRight,
            int addTop,
            HashSet<(int X, int Z)> veinCells,
            HashSet<(int X, int Z)> usedFeatureCells,
            HashSet<(int X, int Z)> reservedDoorCells)
        {
            int w = map.Width;
            int h = map.Height;
            int nw = w + addLeft + addRight;
            int nh = h + addTop;

            var newCells = new CaveCell[nw * nh];
            var newBiomes = new CaveBiome[nw * nh];
            var newChamberGrid = new int[nw * nh];
            var newHeights = new float[nw * nh];
            for (int i = 0; i < newChamberGrid.Length; i++) newChamberGrid[i] = -1;

            for (int z = 0; z < h; z++)
            {
                int srcRow = z * w;
                int dstRow = z * nw + addLeft;
                Array.Copy(map.Cells, srcRow, newCells, dstRow, w);
                Array.Copy(map.Biomes, srcRow, newBiomes, dstRow, w);
                Array.Copy(map.ChamberGrid, srcRow, newChamberGrid, dstRow, w);
                Array.Copy(map.Heights, srcRow, newHeights, dstRow, w);
            }

            map.Width = nw;
            map.Height = nh;
            map.Cells = newCells;
            map.Biomes = newBiomes;
            map.ChamberGrid = newChamberGrid;
            map.Heights = newHeights;
            ShiftMapCoordinates(map, addLeft, 0);

            if (addLeft != 0)
            {
                ShiftPointSet(veinCells, addLeft, 0);
                ShiftPointSet(usedFeatureCells, addLeft, 0);
                ShiftPointSet(reservedDoorCells, addLeft, 0);
            }
        }

        static void ShiftPointSet(HashSet<(int X, int Z)> set, int dx, int dz)
        {
            if (set.Count == 0) return;
            var copy = new List<(int X, int Z)>(set);
            set.Clear();
            for (int i = 0; i < copy.Count; i++)
                set.Add((copy[i].X + dx, copy[i].Z + dz));
        }

        static void ShiftMapCoordinates(CaveMap map, int dx, int dz)
        {
            map.Entrance = (map.Entrance.X + dx, map.Entrance.Z + dz);

            for (int i = 0; i < map.Chambers.Count; i++)
            {
                map.Chambers[i].X += dx;
                map.Chambers[i].Z += dz;
            }

            for (int i = 0; i < map.Passages.Count; i++)
            {
                var cl = map.Passages[i].CentreLine;
                for (int j = 0; j < cl.Count; j++)
                    cl[j] = (cl[j].X + dx, cl[j].Z + dz);
            }

            for (int i = 0; i < map.Veins.Count; i++)
            {
                var cells = map.Veins[i].Cells;
                for (int j = 0; j < cells.Count; j++)
                    cells[j] = (cells[j].X + dx, cells[j].Z + dz);
            }

            for (int i = 0; i < map.Features.Count; i++)
            {
                var f = map.Features[i];
                f.X += dx;
                f.Z += dz;
                for (int j = 0; j < f.Cells.Count; j++)
                    f.Cells[j] = (f.Cells[j].X + dx, f.Cells[j].Z + dz);
            }

            for (int i = 0; i < map.SecretDoors.Count; i++)
            {
                var d = map.SecretDoors[i];
                d.HintCell = (d.HintCell.X + dx, d.HintCell.Z + dz);
                for (int j = 0; j < d.Cells.Count; j++)
                    d.Cells[j] = (d.Cells[j].X + dx, d.Cells[j].Z + dz);
            }
        }

        static void CropMap(CaveMap map)
        {
            int w = map.Width;
            int h = map.Height;
            int minX = w - 1, maxX = 0, minZ = h - 1, maxZ = 0;
            bool any = false;

            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (map.Cells[z * w + x] == CaveCell.Rock) continue;
                    any = true;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (z < minZ) minZ = z;
                    if (z > maxZ) maxZ = z;
                }
            }
            if (!any) return;

            int left = Math.Max(0, minX - CaveTuning.RockMargin);
            int right = Math.Min(w - 1, maxX + CaveTuning.RockMargin);
            // Keep the mouth (z = 0) on the south edge of the cropped map.
            int bottom = 0;
            int top = Math.Min(h - 1, maxZ + CaveTuning.RockMargin);

            int nw = right - left + 1;
            int nh = top - bottom + 1;
            if (nw == w && nh == h && left == 0 && bottom == 0) return;

            var newCells = new CaveCell[nw * nh];
            var newBiomes = new CaveBiome[nw * nh];
            var newChamberGrid = new int[nw * nh];
            var newHeights = new float[nw * nh];

            for (int z = 0; z < nh; z++)
            {
                int srcRow = (z + bottom) * w + left;
                int dstRow = z * nw;
                Array.Copy(map.Cells, srcRow, newCells, dstRow, nw);
                Array.Copy(map.Biomes, srcRow, newBiomes, dstRow, nw);
                Array.Copy(map.ChamberGrid, srcRow, newChamberGrid, dstRow, nw);
                Array.Copy(map.Heights, srcRow, newHeights, dstRow, nw);
            }

            map.Width = nw;
            map.Height = nh;
            map.Cells = newCells;
            map.Biomes = newBiomes;
            map.ChamberGrid = newChamberGrid;
            map.Heights = newHeights;
            ShiftMapCoordinates(map, -left, -bottom);
        }
    }
}
