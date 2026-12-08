using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum ForestGround : byte { Grass, Thicket, Path, Shallow, Deep, Bridge, Field, Building, Fence, Trail, Woods, TallGrass, Cliff }
    public enum ForestPropKind
    {
        Tree, Pine, Bush, Rock, House, FencePost, Barn, Stable, Mill, Cottage, Well, Shed, WallPiece, StandingStone,
        FortWall, FortTower, CollapsedTower, RuinedKeep, Rubble,
        Palisade, Tent, Lookout, CrateStack, Campfire,
        Bonfire, GoblinHut, SpikedStakes, BoneTotem,
        CaveOutcrop, Boulder, Bones,
        Mausoleum, BrokenColumn, Grave, Altar,
        LogCabin, DryingRack, Woodpile, WoodShed, CharcoalMound, LeanTo, WaysideShrine, WreckedWagon, Watchtower,
        ColdCampfire, FelledTrunk, TreeStump, ChoppingBlock, CharcoalSacks, FlowerBed, BrokenWheel, CargoCrate, CargoBarrel,
    }
    public enum ForestSpotKind { Entrance, Camp, Patrol, Farm, Bridge, Clearing, Herb, Wood, Stone, Fish, Item, Den }

    public class ForestProp { public ForestPropKind Kind; public int X, Z; public float Scale, Turn; public int Width = 1, Depth = 1; public bool Charred; }
    public class ForestSpot { public ForestSpotKind Kind; public int X, Z; }

    public sealed class ForestMap
    {
        public int Seed;
        public CaveMap Nav;
        public ForestGround[] Ground;
        public List<ForestProp> Props = new List<ForestProp>();
        public List<ForestSpot> Spots = new List<ForestSpot>();
        public FarmSiteKind? FarmSite;
        public RuinsSiteKind? RuinsSite;
        public LairSiteKind? LairSite;
        public ClearingSiteKind? ClearingSite;

        public ForestGround At(int x, int z) =>
            Nav != null && Ground != null && Nav.InBounds(x, z) ? Ground[z * Nav.Width + x] : ForestGround.Thicket;

        public List<ForestSpot> SpotsOf(ForestSpotKind kind)
        {
            var list = new List<ForestSpot>();
            for (int i = 0; i < Spots.Count; i++) if (Spots[i].Kind == kind) list.Add(Spots[i]);
            return list;
        }
    }

    public static class ForestTuning
    {
        public const int ForestMinSize = 120, ForestMaxSize = 180;
        public const int DefaultWidth = 100, DefaultHeight = 100;
        public const int Border = 3, MaxAttempts = 16, RetrySeedStep = 7919;
        public const int SizeSeedPrime = 1103515245, SizeSeedSalt = 12345;
        public const float CellSize = 1f;

        public const float SpotMaxScale = 2.25f, FishMaxScale = 2.0f, WoodsPatchMaxScale = 1.5f, BudgetMaxScale = 3.5f;

        public const int EntranceRadius = 6, BaseEntranceMinX = 45, BaseEntranceMaxX = 55, EntranceMinZ = 11, EntranceMaxZ = 12;
        public const int CampRadius = 9, BaseCampMinX = 20, BaseCampMaxX = 80, BaseCampMinZ = 83, BaseCampMaxZ = 85, BaseCampRequiredMinZ = 75, BaseMinCampDistance = 70;
        public const int BaseLairMinZ = 74, BaseLairStreamMinZ = 76, PathLairClearance = 3, LairFlankLaneWidth = 2;
        public const int GladeLairPad = 4, WoodsLairPad = 2, CoverLairPad = 2, LoneTreeLairPad = 2, SideClearingLairPad = 3;
        public const int PatrolMinRadius = 5, PatrolMaxRadius = 7, PatrolTightMaxRadius = 6;
        public const int BasePatrolLeftMinX = 20, BasePatrolLeftMaxX = 40, BasePatrolRightMinX = 60, BasePatrolRightMaxX = 80;
        public const int BasePatrol1MinZ = 28, BasePatrol1MaxZ = 33, BasePatrol1RiverMaxZ = 29, BasePatrol2MinZ = 60, BasePatrol2MaxZ = 65, BasePatrol2RiverMaxZ = 62;
        public const int SideClearingRadius = 5, SideClearingPoiRadius = 7, SideClearingPoiPad = 2, SideClearingTrialCount = 6, SideClearingFallbackStep = 2;
        public const int SideClearingCoverPad = 1, SideClearingPathPad = 2, SideClearingSpotPad = 2;
        public const int SideOffsetMin = 18, SideOffsetMax = 24;
        public const float ClearingNoiseA1 = 0.09f, ClearingNoiseA2 = 0.05f, ClearingNoiseA3 = 0.02f;
        public const float TrailRadius = 1.15f, PathRadius = 1.45f, CurveStep = 0.5f;
        public const float TrailWobbleMin = 3f, TrailWobbleMax = 10f, TrailWobbleRatio = 0.16f, TrailRippleRatio = 0.06f;
        public const int MinCampPathDistance = 14, PathCampClearance = 17, BasePathStartStraight = 9;
        public const int BasePathSideMargin = 14, PathSideOffset = 22, BasePathBandNear = 34, BasePathBandFar = 66;
        public const int BasePathCrossingMinX = 10, PathCrossingFlatPad = 2, PathCrossingBlendMargin = 5, PathCrossingCampPad = 2, PathCrossingCampCheckPad = 4;
        public const int BaseRiverBaseMinZ = 45, BaseRiverBaseMaxZ = 47, RiverSouthHalf = 2, RiverMinNorthHalf = 1, RiverMaxNorthHalf = 2;
        public const float RiverWaveAmp = 2.4f, RiverWaveFreq = 0.09f;
        public const int BaseStreamAloneMinZ = 46, BaseStreamAloneMaxZ = 54, BaseStreamWithRiverMinZ = 71, BaseStreamWithRiverMaxZ = 72, StreamSouthHalf = 0, StreamNorthHalf = 1;
        public const float StreamWaveAmp = 2.2f, StreamTightWaveAmp = 0.6f, StreamWaveFreq = 0.10f;
        public const int BridgeHalfWidth = 1, BridgeFlatHalf = 3, BridgeBlendSpan = 6, BaseBridgeMinX = 18, BaseBridgeMaxX = 82, FordHalfWidth = 1, FordMinSeparation = 16;
        // Each bridge end: this many cells straight on, as wide as the deck, hold no site wall, fence or cliff; and no tree
        // that can be felled stands within BridgeTreeClearance cells (Chebyshev) of the deck, further than the felling reach.
        public const int BridgeApproachDepth = 3, BridgeTreeClearance = 3, SideClearingTrailPad = 1;
        public const float BankGrassRadius = 2.0f;
        public const int BankGrassStep = 3, BaseBankMinX = 10, BaseBankMaxX = 90, BankAnchorSpan = 24;
        public const double BankOuterChance = 0.72;
        public const int FarmFieldWidth = 14, FarmFieldHeight = 10, FarmHouseWidth = 6, FarmHouseHeight = 5, FarmGapWidth = 3, FarmClearingOffset = 9, BaseFarmBaseZ = 5, BaseFarmMaxZ = 25, FarmEntranceGap = 8, BaseFarmZJitterMax = 2, FarmHouseGap = 2, FencePostStep = 2;
        public const float MinWalkableShare = 0.20f, MaxWalkableShare = 0.65f, TargetMinWalkableShare = 0.22f, TargetMaxWalkableShare = 0.28f;
        public const int GladeMinRadius = 3, GladeMaxRadius = 5, GladeWaterMargin = 2, GladeSideMargin = 11, GladeFarmPad = 4;
        public const int GladeOffset = 2, GladeSpacingPass0 = 9, GladeSpacingPass1 = 6, GladeSpacingPass2 = 4, GladeMaxPasses = 3;
        public const int BaseWoodsMinPatches = 3, BaseWoodsMaxPatches = 5, WoodsPatchMinCells = 150, BaseWoodsPatchMaxCells = 380, WoodsRoutePatchMinCells = 220;
        public const int BaseWoodsBorderMargin = 5, WoodsFarmPad = 2, WoodsCampPad = 3, WoodsCenterShift = 6;
        public const int WoodsRouteMinZOffset = 6, WoodsRouteMaxZPad = 4, BaseWoodsRouteCorridorPad = 18;
        public const int WoodsPatchSpacing = 18, WoodsPatchFallbackSpacing = 11, WoodsPatchGap = 2, WoodsPatchFallbackGap = 1;
        public const float WoodsNoiseA1 = 0.20f, WoodsNoiseA2 = 0.12f, WoodsScoreJitter = 0.45f, WoodsMouthBonus = 1.5f, WoodsMaxWalkableMargin = 0.04f;
        public const int WoodsMouthRadius = 2, WoodsLatticeMod = 5, WoodsLatticeSlope = 2;
        public const int WoodsTrunkMinWalkable8 = 6, WoodsTrunkMinWoods8 = 4, WoodsTrunkWideSpacingSq = 5, WoodsTrunkMinSpacingSq = 4;
        public const float WoodsTrunkTargetMin = 0.17f, WoodsTrunkTargetMax = 0.22f, MinWoodsTrunkShare = 0.12f, MaxWoodsTrunkShare = 0.28f;
        public const double WoodsTrunkJitterChance = 0.60;
        public const int BaseMinWoodsCells = 150;
        public const int BaseCoverWalkableBudget = 120, BaseCoverMinWalkableMargin = 25;
        public const float CoverCellsPerClumpMin = 50f, CoverCellsPerClumpMax = 70f;
        public const int CoverSpotClearance = 2, CoverCrossingClearance = 2, CoverCampClearance = 5, CoverClearingClearance = 3;
        public const int CoverClumpGap = 2, CoverFallbackGap = 1, MinCombatClearingThicket = 8, TargetCombatClearingThicket = 12, MinCombatClearingClumps = 4, CombatClearingClumpDivisor = 7;
        public const float LoneTreeCellsPerTrunkMin = 25f, LoneTreeCellsPerTrunkMax = 35f;
        public const int LoneTreeSpotClearance = 2, LoneTreeCrossingClearance = 2, LoneTreePreferredSpacingSq = 9, LoneTreeMinSpacingSq = 4, TrailTreeSpacingSq = 12;
        public const int BaseMinStandingTrunks = 20, StandingTrunkMinWalkable8 = 6;
        public const double CoverSingleChance = 0.45, CoverMediumChance = 0.35;
        public const double CoverSingleTreeChance = 0.65, CoverSingleBushChance = 0.20;
        public const double CoverRockClumpChance = 0.20, CoverWoodClumpTreeChance = 0.70, CoverWoodClumpBushChance = 0.25, CoverRockClumpRockChance = 0.30, CoverRockClumpBushChance = 0.45;
        public const int MinResourceSpacing = 2, PreferredResourceSpacing = 3;
        public const int BaseMinHerbs = 20, BaseTargetHerbs = 24, BaseMinWood = 20, BaseTargetWood = 24, BaseMinStone = 20, BaseTargetStone = 24;
        public const float HerbWoodsShare = 0.70f;
        public const int BaseMinFish = 12, BaseTargetFish = 16, BaseMinItems = 8, BaseTargetItems = 10, CampItemCount = 4, BaseMinItemDistance = 30, CampItemRadiusPad = 5;
        public const int TreeGridStep = 2;
        public const double EdgeTreeChance = 0.62, EdgeBushChance = 0.14, EdgeRockChance = 0.05, PineChance = 0.42;
        public const float TreeMinScale = 0.85f, TreeMaxScale = 1.35f, BushMinScale = 0.70f, BushMaxScale = 1.15f, RockMinScale = 0.75f, RockMaxScale = 1.30f, FencePostMinScale = 0.90f, FencePostMaxScale = 1.10f, FullTurnDegrees = 360f;

        [ThreadStatic] static int activeWidth;
        [ThreadStatic] static int activeHeight;
        [ThreadStatic] static int activeRefWidth;
        [ThreadStatic] static int activeRefHeight;

        public static int Width => activeWidth > 0 ? activeWidth : DefaultWidth;
        public static int Height => activeHeight > 0 ? activeHeight : DefaultHeight;
        static int RefWidth => activeRefWidth > 0 ? activeRefWidth : DefaultWidth;
        static int RefHeight => activeRefHeight > 0 ? activeRefHeight : DefaultHeight;

        internal static (int W, int H, int RW, int RH) EnterSize(int width, int height, int refWidth = DefaultWidth, int refHeight = DefaultHeight)
        {
            var prev = (activeWidth, activeHeight, activeRefWidth, activeRefHeight);
            activeWidth = width;
            activeHeight = height;
            activeRefWidth = refWidth;
            activeRefHeight = refHeight;
            return prev;
        }

        internal static void ExitSize((int W, int H, int RW, int RH) prev)
        {
            activeWidth = prev.W;
            activeHeight = prev.H;
            activeRefWidth = prev.RW;
            activeRefHeight = prev.RH;
        }

        static int ScaleX(int baseline, int width) => (int)Math.Round(baseline * (width / (double)DefaultWidth));
        static int ScaleZ(int baseline, int height) => (int)Math.Round(baseline * (height / (double)DefaultHeight));
        static int ScaleMinDim(int baseline, int width, int height, int refW, int refH) =>
            (int)Math.Round(baseline * (Math.Min(width, height) / (double)Math.Min(refW, refH)));

        internal static int ScaleAreaCount(int baseline, int width, int height, int refW, int refH, float maxScale)
        {
            double ratio = (width * (double)height) / (refW * (double)refH);
            double scale = ratio <= 1.0 ? 1.0 : Math.Min(maxScale, Math.Sqrt(ratio));
            return Math.Max(1, (int)Math.Round(baseline * scale));
        }

        internal static int ScaleFullAreaBudget(int baseline, int width, int height, int refW, int refH, float maxScale)
        {
            double ratio = (width * (double)height) / (refW * (double)refH);
            double scale = ratio <= 1.0 ? 1.0 : Math.Min(maxScale, ratio);
            return Math.Max(1, (int)Math.Round(baseline * scale));
        }

        internal static int ScaleLinearCount(int baseline, int dim, int refDim, float maxScale)
        {
            double ratio = dim / (double)refDim;
            double scale = ratio <= 1.0 ? 1.0 : Math.Min(maxScale, ratio);
            return Math.Max(1, (int)Math.Round(baseline * scale));
        }

        public static int EntranceMinX => ScaleX(BaseEntranceMinX, Width);
        public static int EntranceMaxX => ScaleX(BaseEntranceMaxX, Width);
        public static int CampMinX => CampMinXFor(Width);
        public static int CampMaxX => CampMaxXFor(Width);
        public static int CampMinZ => ScaleZ(BaseCampMinZ, Height);
        public static int CampMaxZ => ScaleZ(BaseCampMaxZ, Height);
        public static int CampRequiredMinZ => CampRequiredMinZFor(Height);
        public static int MinCampDistance => MinCampDistanceFor(Height);
        public static int LairMinZ => ScaleZ(BaseLairMinZ, Height);
        public static int LairStreamMinZ => ScaleZ(BaseLairStreamMinZ, Height);
        public static int PatrolLeftMinX => ScaleX(BasePatrolLeftMinX, Width);
        public static int PatrolLeftMaxX => ScaleX(BasePatrolLeftMaxX, Width);
        public static int PatrolRightMinX => ScaleX(BasePatrolRightMinX, Width);
        public static int PatrolRightMaxX => ScaleX(BasePatrolRightMaxX, Width);
        public static int Patrol1MinZ => ScaleZ(BasePatrol1MinZ, Height);
        public static int Patrol1MaxZ => ScaleZ(BasePatrol1MaxZ, Height);
        public static int Patrol1RiverMaxZ => ScaleZ(BasePatrol1RiverMaxZ, Height);
        public static int Patrol2MinZ => ScaleZ(BasePatrol2MinZ, Height);
        public static int Patrol2MaxZ => ScaleZ(BasePatrol2MaxZ, Height);
        public static int Patrol2RiverMaxZ => ScaleZ(BasePatrol2RiverMaxZ, Height);
        public static int PathStartStraight => ScaleZ(BasePathStartStraight, Height);
        public static int PathSideMargin => ScaleX(BasePathSideMargin, Width);
        public static int PathMidSplit => Width / 2;
        public static int PathBandNear => ScaleX(BasePathBandNear, Width);
        public static int PathBandFar => ScaleX(BasePathBandFar, Width);
        public static int PathCrossingMinX => ScaleX(BasePathCrossingMinX, Width);
        public static int PathCrossingMaxX => Width - 1 - ScaleX(BasePathCrossingMinX, Width);
        public static int RiverBaseMinZ => ScaleZ(BaseRiverBaseMinZ, Height);
        public static int RiverBaseMaxZ => ScaleZ(BaseRiverBaseMaxZ, Height);
        public static int StreamAloneMinZ => ScaleZ(BaseStreamAloneMinZ, Height);
        public static int StreamAloneMaxZ => ScaleZ(BaseStreamAloneMaxZ, Height);
        public static int StreamWithRiverMinZ => ScaleZ(BaseStreamWithRiverMinZ, Height);
        public static int StreamWithRiverMaxZ => ScaleZ(BaseStreamWithRiverMaxZ, Height);
        public static int BridgeMinX => ScaleX(BaseBridgeMinX, Width);
        public static int BridgeMaxX => ScaleX(BaseBridgeMaxX, Width);
        public static int BankMinX => ScaleX(BaseBankMinX, Width);
        public static int BankMaxX => ScaleX(BaseBankMaxX, Width);
        public static int FarmBaseZ => ScaleZ(BaseFarmBaseZ, Height);
        public static int FarmMaxZ => ScaleZ(BaseFarmMaxZ, Height);
        public static int FarmZJitterMax => ScaleZ(BaseFarmZJitterMax, Height);
        public static int WoodsMinPatches => ScaleAreaCount(BaseWoodsMinPatches, Width, Height, RefWidth, RefHeight, SpotMaxScale);
        public static int WoodsMaxPatches => ScaleAreaCount(BaseWoodsMaxPatches, Width, Height, RefWidth, RefHeight, SpotMaxScale);
        public static int WoodsPatchMaxCells => ScaleAreaCount(BaseWoodsPatchMaxCells, Width, Height, RefWidth, RefHeight, WoodsPatchMaxScale);
        public static int WoodsBorderMargin => ScaleMinDim(BaseWoodsBorderMargin, Width, Height, RefWidth, RefHeight);
        public static int WoodsRouteCorridorPad => ScaleX(BaseWoodsRouteCorridorPad, Width);
        public static int MinWoodsCells => MinWoodsCellsFor(Width, Height);
        public static int CoverWalkableBudget => ScaleFullAreaBudget(BaseCoverWalkableBudget, Width, Height, RefWidth, RefHeight, BudgetMaxScale);
        public static int CoverMinWalkableMargin => ScaleFullAreaBudget(BaseCoverMinWalkableMargin, Width, Height, RefWidth, RefHeight, BudgetMaxScale);
        public static int MinStandingTrunks => MinStandingTrunksFor(Width, Height);

        public static int MinHerbs => MinHerbsFor(Width, Height, RefWidth, RefHeight);
        public static int TargetHerbs => TargetHerbsFor(Width, Height, RefWidth, RefHeight);
        public static int MinWood => MinWoodFor(Width, Height, RefWidth, RefHeight);
        public static int TargetWood => TargetWoodFor(Width, Height, RefWidth, RefHeight);
        public static int MinStone => MinStoneFor(Width, Height, RefWidth, RefHeight);
        public static int TargetStone => TargetStoneFor(Width, Height, RefWidth, RefHeight);
        public static int MinFish => MinFishFor(Width, RefWidth);
        public static int TargetFish => TargetFishFor(Width, RefWidth);
        public static int MinItems => MinItemsFor(Width, Height, RefWidth, RefHeight);
        public static int TargetItems => TargetItemsFor(Width, Height, RefWidth, RefHeight);
        public static int MinItemDistance => MinItemDistanceFor(Width, Height, RefWidth, RefHeight);

        public static int CampMinXFor(int width) => ScaleX(BaseCampMinX, width);
        public static int CampMaxXFor(int width) => ScaleX(BaseCampMaxX, width);
        public static int CampRequiredMinZFor(int height) => ScaleZ(BaseCampRequiredMinZ, height);
        public static int MinCampDistanceFor(int height) => ScaleZ(BaseMinCampDistance, height);
        public static int MinWoodsCellsFor(int width, int height) => ScaleAreaCount(BaseMinWoodsCells, width, height, DefaultWidth, DefaultHeight, SpotMaxScale);
        public static int MinStandingTrunksFor(int width, int height) => ScaleAreaCount(BaseMinStandingTrunks, width, height, DefaultWidth, DefaultHeight, SpotMaxScale);
        public static int MinHerbsFor(int width, int height, int refW = DefaultWidth, int refH = DefaultHeight) => ScaleAreaCount(BaseMinHerbs, width, height, refW, refH, SpotMaxScale);
        public static int TargetHerbsFor(int width, int height, int refW = DefaultWidth, int refH = DefaultHeight) => ScaleAreaCount(BaseTargetHerbs, width, height, refW, refH, SpotMaxScale);
        public static int MinWoodFor(int width, int height, int refW = DefaultWidth, int refH = DefaultHeight) => ScaleAreaCount(BaseMinWood, width, height, refW, refH, SpotMaxScale);
        public static int TargetWoodFor(int width, int height, int refW = DefaultWidth, int refH = DefaultHeight) => ScaleAreaCount(BaseTargetWood, width, height, refW, refH, SpotMaxScale);
        public static int MinStoneFor(int width, int height, int refW = DefaultWidth, int refH = DefaultHeight) => ScaleAreaCount(BaseMinStone, width, height, refW, refH, SpotMaxScale);
        public static int TargetStoneFor(int width, int height, int refW = DefaultWidth, int refH = DefaultHeight) => ScaleAreaCount(BaseTargetStone, width, height, refW, refH, SpotMaxScale);
        public static int MinFishFor(int width, int refW = DefaultWidth) => ScaleLinearCount(BaseMinFish, width, refW, FishMaxScale);
        public static int TargetFishFor(int width, int refW = DefaultWidth) => ScaleLinearCount(BaseTargetFish, width, refW, FishMaxScale);
        public static int MinItemsFor(int width, int height, int refW = DefaultWidth, int refH = DefaultHeight) => ScaleAreaCount(BaseMinItems, width, height, refW, refH, SpotMaxScale);
        public static int TargetItemsFor(int width, int height, int refW = DefaultWidth, int refH = DefaultHeight) => ScaleAreaCount(BaseTargetItems, width, height, refW, refH, SpotMaxScale);
        public static int MinItemDistanceFor(int width, int height, int refW = DefaultWidth, int refH = DefaultHeight) => ScaleMinDim(BaseMinItemDistance, width, height, refW, refH);
    }

    // Pure procedural forest generator producing a CaveMap for navigation alongside ground, prop and spot layers.
    public static class ForestGenerator
    {
        internal static readonly (int dx, int dz)[] Dir4 = { (1, 0), (-1, 0), (0, 1), (0, -1) };
        internal static readonly (int dx, int dz)[] Dir8 = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };
        struct Tags { public bool Path, River, Stream, Bridge, Farm, Clearing, Trees, Herbs, Rocks, Fort; }
        [ThreadStatic] static (int Width, int Height)? sizeOverride;

        /// <summary>
        /// Optional size override used by tests to force specific map dimensions. Reset in a finally block.
        /// </summary>
        public static (int Width, int Height)? SizeOverride
        {
            get => sizeOverride;
            set => sizeOverride = value;
        }

        /// <summary>
        /// Deterministically rolls independent even width and height inside
        /// [ForestMinSize, ForestMaxSize] from the public seed alone.
        /// </summary>
        public static (int Width, int Height) SizeFor(int publicSeed)
        {
            int minHalf = ForestTuning.ForestMinSize / 2;
            int maxHalf = ForestTuning.ForestMaxSize / 2;
            int mixed = unchecked(publicSeed * ForestTuning.SizeSeedPrime ^ ForestTuning.SizeSeedSalt);
            if (mixed == int.MinValue) mixed = 0;
            var rng = new Random(mixed);
            int w = rng.Next(minHalf, maxHalf + 1) * 2;
            int h = rng.Next(minHalf, maxHalf + 1) * 2;
            return (w, h);
        }

        public static ForestMap Generate(IReadOnlyList<string> provides, int seed) =>
            Generate(provides, seed, null, null, null);

        public static ForestMap Generate(IReadOnlyList<string> provides, int seed, FarmSiteKind? farmSiteOverride,
            LairSiteKind? lairSiteOverride = null, ClearingSiteKind? clearingSiteOverride = null) =>
            Generate(provides, seed, out _, out _, farmSiteOverride, lairSiteOverride, clearingSiteOverride);

        /// <summary>
        /// Generates a forest map and reports whether validation passed and how many attempts were used;
        /// when no attempt validates, the last attempt is returned with valid = false.
        /// </summary>
        public static ForestMap Generate(IReadOnlyList<string> provides, int seed, out bool valid, out int attempts,
            FarmSiteKind? farmSiteOverride = null, LairSiteKind? lairSiteOverride = null,
            ClearingSiteKind? clearingSiteOverride = null)
        {
            var tags = ParseTags(provides);
            var (w, h) = SizeOverride ?? SizeFor(seed);
            var prev = ForestTuning.EnterSize(w, h);
            try
            {
                ForestMap last = null;
                valid = false;
                attempts = 0;
                for (int attempt = 0; attempt < ForestTuning.MaxAttempts; attempt++)
                {
                    attempts = attempt + 1;
                    last = BuildOnce(tags, seed, unchecked(seed + attempt * ForestTuning.RetrySeedStep),
                        farmSiteOverride, lairSiteOverride, clearingSiteOverride, out valid);
                    if (valid) return last;
                }
                return last;
            }
            finally
            {
                ForestTuning.ExitSize(prev);
            }
        }

        static Tags ParseTags(IReadOnlyList<string> provides)
        {
            var t = new Tags();
            if (provides == null) return t;
            for (int i = 0; i < provides.Count; i++)
            {
                string tag = provides[i];
                if (string.IsNullOrWhiteSpace(tag)) continue;
                if (Eq(tag, "path")) t.Path = true;
                else if (Eq(tag, "river")) t.River = true;
                else if (Eq(tag, "stream")) t.Stream = true;
                else if (Eq(tag, "bridge")) t.Bridge = true;
                else if (Eq(tag, "farm")) t.Farm = true;
                else if (Eq(tag, "clearing")) t.Clearing = true;
                else if (Eq(tag, "trees")) t.Trees = true;
                else if (Eq(tag, "herbs")) t.Herbs = true;
                else if (Eq(tag, "rocks")) t.Rocks = true;
                else if (Eq(tag, "fort")) t.Fort = true;
            }
            if (t.Bridge && !t.River && !t.Stream) t.Stream = true;
            return t;
        }

        static ForestMap BuildOnce(Tags tags, int publicSeed, int rngSeed, FarmSiteKind? farmSiteOverride,
            LairSiteKind? lairSiteOverride, ClearingSiteKind? clearingSiteOverride, out bool valid)
        {
            int w = ForestTuning.Width, h = ForestTuning.Height, total = w * h;
            var rng = new Random(rngSeed);
            var ground = new ForestGround[total];
            var chamberGrid = new int[total];
            for (int i = 0; i < total; i++) { ground[i] = ForestGround.Thicket; chamberGrid[i] = -1; }

            var nav = new CaveMap
            {
                Seed = publicSeed, Width = w, Height = h, CellSize = ForestTuning.CellSize,
                Cells = new CaveCell[total], Biomes = new CaveBiome[total], ChamberGrid = chamberGrid,
                Heights = new float[total], SeeOver = new bool[total], EntranceFacing = (0, 1), HasStream = tags.Stream || tags.River
            };
            var map = new ForestMap { Seed = publicSeed, Nav = nav, Ground = ground };

            // 1. Landmark centres, water curves and crossings.
            int entX = rng.Next(ForestTuning.EntranceMinX, ForestTuning.EntranceMaxX + 1), entZ = rng.Next(ForestTuning.EntranceMinZ, ForestTuning.EntranceMaxZ + 1);
            int campX = rng.Next(ForestTuning.CampMinX, ForestTuning.CampMaxX + 1);
            int campZ = tags.River && tags.Stream ? ForestTuning.CampMaxZ : rng.Next(ForestTuning.CampMinZ, ForestTuning.CampMaxZ + 1);
            bool leftFirst = rng.Next(2) == 0;
            int p1X = leftFirst ? rng.Next(ForestTuning.PatrolLeftMinX, ForestTuning.PatrolLeftMaxX + 1) : rng.Next(ForestTuning.PatrolRightMinX, ForestTuning.PatrolRightMaxX + 1);
            int p2X = leftFirst ? rng.Next(ForestTuning.PatrolRightMinX, ForestTuning.PatrolRightMaxX + 1) : rng.Next(ForestTuning.PatrolLeftMinX, ForestTuning.PatrolLeftMaxX + 1);
            int p1Z = rng.Next(ForestTuning.Patrol1MinZ, (tags.River ? ForestTuning.Patrol1RiverMaxZ : ForestTuning.Patrol1MaxZ) + 1);
            int p2Z = rng.Next(ForestTuning.Patrol2MinZ, (tags.River ? ForestTuning.Patrol2RiverMaxZ : ForestTuning.Patrol2MaxZ) + 1);
            int p1R = rng.Next(ForestTuning.PatrolMinRadius, ForestTuning.PatrolMaxRadius + 1);
            int p2R = rng.Next(ForestTuning.PatrolMinRadius, (tags.River && tags.Stream ? ForestTuning.PatrolTightMaxRadius : ForestTuning.PatrolMaxRadius) + 1);
            nav.Entrance = (entX, entZ);

            int rNorth = rng.Next(ForestTuning.RiverMinNorthHalf, ForestTuning.RiverMaxNorthHalf + 1);
            var lairKind = SiteCatalog.PickLairSite(publicSeed, tags.Fort, lairSiteOverride);
            map.LairSite = lairKind;
            bool tightLairHeight = tags.River && tags.Stream;
            var lairPlan = SiteCatalog.BuildLairSite(lairKind, large: false, tightHeight: tightLairHeight,
                mirrorX: campX < ForestTuning.PathMidSplit, rng);
            int lairMinAllowedX = ForestTuning.Border + 1;
            int lairMaxAllowedX = w - ForestTuning.Border - 1 - lairPlan.Width;
            int lairOriginX = Clamp(campX - lairPlan.FarmSpotX, lairMinAllowedX, lairMaxAllowedX);
            int lairMinAllowedZ = tightLairHeight ? ForestTuning.LairStreamMinZ : ForestTuning.LairMinZ;
            int lairMaxAllowedZ = tightLairHeight
                ? (h - ForestTuning.Border - lairPlan.Height)
                : (h - ForestTuning.Border - 1 - lairPlan.Height);
            int lairOriginZ = Clamp(campZ - lairPlan.FarmSpotZ, lairMinAllowedZ, lairMaxAllowedZ);
            int lMinX = lairOriginX, lMaxX = lairOriginX + lairPlan.Width - 1;
            int lMinZ = lairOriginZ, lMaxZ = lairOriginZ + lairPlan.Height - 1;
            campX = lairOriginX + lairPlan.FarmSpotX;
            campZ = lairOriginZ + lairPlan.FarmSpotZ;
            int gateTargetX = lairOriginX + (lairPlan.Entries.Count > 0 ? lairPlan.Entries[0].X : lairPlan.FarmSpotX);

            var pathPts = tags.Path ? BuildPathCurve(rng, entX, entZ, campX, campZ, lMinX, lMaxX, lMinZ, lMaxZ) : null;
            int[] riverZ = tags.River ? BuildWaterCurve(rng, ForestTuning.RiverBaseMinZ, ForestTuning.RiverBaseMaxZ, ForestTuning.RiverWaveAmp, ForestTuning.RiverWaveFreq) : null;
            int[] streamZ = tags.Stream ? BuildWaterCurve(rng, tags.River ? ForestTuning.StreamWithRiverMinZ : ForestTuning.StreamAloneMinZ,
                tags.River ? ForestTuning.StreamWithRiverMaxZ : ForestTuning.StreamAloneMaxZ, tags.River ? ForestTuning.StreamTightWaveAmp : ForestTuning.StreamWaveAmp, ForestTuning.StreamWaveFreq) : null;

            int rBridgeX = 0, sBridgeX = 0, fordX = 0, sRoadX = -1;
            if (tags.River)
            {
                if (tags.Path)
                {
                    int rRoadX = FindWaterCrossingX(pathPts, riverZ, campX, campZ, lMinX, lMaxX, lMinZ);
                    FlattenWaterCurve(riverZ, rRoadX);
                    StraightenCurveAtCrossing(pathPts, rRoadX, riverZ[rRoadX], ForestTuning.RiverSouthHalf, rNorth);
                    if (tags.Bridge) { rBridgeX = rRoadX; fordX = PickSeparatedFordX(rng, rBridgeX); }
                    else fordX = rRoadX;
                }
                else
                {
                    rBridgeX = Clamp((p1X + p2X) / 2 + rng.Next(-6, 7), ForestTuning.BridgeMinX, ForestTuning.BridgeMaxX);
                    fordX = PickSeparatedFordX(rng, rBridgeX);
                    if (tags.Bridge) FlattenWaterCurve(riverZ, rBridgeX);
                }
            }
            if (tags.Stream)
            {
                if (tags.Path)
                {
                    sRoadX = FindWaterCrossingX(pathPts, streamZ, campX, campZ, lMinX, lMaxX, lMinZ);
                    FlattenWaterCurve(streamZ, sRoadX);
                    StraightenCurveAtCrossing(pathPts, sRoadX, streamZ[sRoadX], ForestTuning.StreamSouthHalf, ForestTuning.StreamNorthHalf);
                    if (tags.Bridge) sBridgeX = sRoadX;
                }
                else
                {
                    sBridgeX = tags.River
                        ? Clamp((p2X + campX) / 2 + rng.Next(-6, 7), ForestTuning.BridgeMinX, ForestTuning.BridgeMaxX)
                        : Clamp((p1X + p2X) / 2 + rng.Next(-6, 7), ForestTuning.BridgeMinX, ForestTuning.BridgeMaxX);
                    // With a river the stream runs right under the lair's south wall: a bridge anywhere else along it ended
                    // two cells from the wall (author, 2026-11-28). It lands in front of the main gate.
                    if (tags.River && tags.Bridge) sBridgeX = Clamp(gateTargetX, ForestTuning.BridgeMinX, ForestTuning.BridgeMaxX);
                    if (tags.Bridge) FlattenWaterCurve(streamZ, sBridgeX);
                }
            }

            // 2. Main clearings, camp stronghold chamber, and organic trails routed through crossings and lair openings.
            AddClearing(nav, ground, rng, entX, entZ, ForestTuning.EntranceRadius, DungeonRoomKind.Entrance, true, false);
            AddClearing(nav, ground, rng, p1X, p1Z, p1R, DungeonRoomKind.Combat, true, false);
            AddClearing(nav, ground, rng, p2X, p2Z, p2R, DungeonRoomKind.Combat, true, false);
            var campChamber = new CaveChamber
            {
                Id = nav.Chambers.Count,
                Kind = DungeonRoomKind.Combat,
                PlanRoom = -1,
                X = campX,
                Z = campZ,
                Radius = lairPlan.CampRadius > 0 ? lairPlan.CampRadius : ForestTuning.CampRadius,
                OnSpine = true,
                DeadEnd = false,
            };
            nav.Chambers.Add(campChamber);
            nav.CoreChamberId = campChamber.Id;

            int rSouthOff = ForestTuning.RiverSouthHalf + 2, rNorthOff = rNorth + 2;
            CarveTrail(ground, rng, entX, entZ, p1X, p1Z, riverZ, -rSouthOff, false);
            if (tags.River)
            {
                int crossX = tags.Bridge ? rBridgeX : fordX;
                CarveTrail(ground, rng, p1X, p1Z, crossX, riverZ[crossX] - rSouthOff, riverZ, -rSouthOff, false);
                CarveTrail(ground, rng, crossX, riverZ[crossX] + rNorthOff, p2X, p2Z, riverZ, rNorthOff, true);
                if (tags.Bridge) { CarveTrail(ground, rng, p1X, p1Z, fordX, riverZ[fordX] - rSouthOff, riverZ, -rSouthOff, false); CarveTrail(ground, rng, fordX, riverZ[fordX] + rNorthOff, p2X, p2Z, riverZ, rNorthOff, true); }
            }
            else if (tags.Stream && tags.Bridge)
            {
                // Each leg held on its own side of the stream: a wobble into the water left the bridge's far end cut off but for wading.
                CarveTrail(ground, rng, p1X, p1Z, sBridgeX, streamZ[sBridgeX] - ForestTuning.StreamSouthHalf - 2, streamZ, -(ForestTuning.StreamSouthHalf + 2), false);
                CarveTrail(ground, rng, sBridgeX, streamZ[sBridgeX] + ForestTuning.StreamNorthHalf + 2, p2X, p2Z, streamZ, ForestTuning.StreamNorthHalf + 2, true);
            }
            else CarveTrail(ground, rng, p1X, p1Z, p2X, p2Z, null, 0, false);

            int gateTargetZ = Math.Max(ForestTuning.Border + 1, lMinZ - 1);
            if (tags.River && tags.Stream && tags.Bridge)
            {
                // Held south of the stream: its wobble ran into the water short of the bridge, which then stood in a dead end.
                CarveTrail(ground, rng, p2X, p2Z, sBridgeX, streamZ[sBridgeX] - ForestTuning.StreamSouthHalf - 2, streamZ, -(ForestTuning.StreamSouthHalf + 2), false);
                CarveTrail(ground, rng, sBridgeX, streamZ[sBridgeX] + ForestTuning.StreamNorthHalf + 2, gateTargetX, gateTargetZ, riverZ, rNorthOff, true);
            }
            else CarveTrail(ground, rng, p2X, p2Z, gateTargetX, gateTargetZ, riverZ, rNorthOff, true);

            CarveLairApproaches(ground, lairPlan, lairOriginX, lairOriginZ, lMinX, lMaxX, lMinZ, tightLairHeight ? streamZ : null);

            // 3. Farm site, lair stronghold, side clearing, dirt road, riverbanks, glades, water and crossings.
            var propOccupied = new bool[total];
            int fMinX = -100, fMaxX = -100, fMinZ = -100, fMaxZ = -100;
            (int X, int Z) farmSpot = tags.Farm
                ? PlaceFarmSite(map, ground, propOccupied, rng, entX, p1X, publicSeed, farmSiteOverride, out fMinX, out fMaxX, out fMinZ, out fMaxZ)
                : (0, 0);
            SiteCatalog.StampSite(lairPlan, ground, w, h, ForestTuning.Border, map.Props, propOccupied, rng,
                lairOriginX, lairOriginZ, approachTargetX: -1, clearThicketOnly: false);

            int cMinX = -100, cMaxX = -100, cMinZ = -100, cMaxZ = -100;
            (int X, int Z) side = tags.Clearing
                ? PlaceSideClearing(map, nav, ground, propOccupied, rng, publicSeed, clearingSiteOverride,
                    p1X, p1Z, p2X, p2Z, entX, entZ, campX, campZ, riverZ, rNorth, streamZ, pathPts,
                    fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ,
                    out cMinX, out cMaxX, out cMinZ, out cMaxZ)
                : (-100, -100);
            if (tags.Path) StampPolyline(ground, pathPts, ForestTuning.PathRadius, ForestGround.Path, false);

            if (tags.River) CarveRiverbankGrass(ground, rng, riverZ, rNorth, tags.Bridge ? rBridgeX : fordX, fordX);
            int targetWalk = Math.Min((int)(total * ForestTuning.TargetMaxWalkableShare),
                (int)(total * Lerp(rng, ForestTuning.TargetMinWalkableShare, ForestTuning.TargetMaxWalkableShare)) + ForestTuning.CoverWalkableBudget);
            ExpandGlades(ground, nav, null, rng, targetWalk, riverZ, rNorth, streamZ, side, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ);

            if (tags.River) CarveWaterBand(ground, riverZ, ForestTuning.RiverSouthHalf, rNorth, ForestGround.Deep);
            if (tags.Stream) CarveWaterBand(ground, streamZ, ForestTuning.StreamSouthHalf, ForestTuning.StreamNorthHalf, ForestGround.Shallow);

            var bridgeSpots = new List<(int X, int Z)>();
            var crossingCells = new List<(int X, int Z)>();
            if (tags.River)
            {
                PlaceFord(ground, fordX, riverZ, ForestTuning.RiverSouthHalf, rNorth, crossingCells);
                if (tags.Bridge) { PlaceBridge(ground, rBridgeX, riverZ[rBridgeX], ForestTuning.RiverSouthHalf, rNorth, crossingCells); bridgeSpots.Add((rBridgeX, riverZ[rBridgeX])); }
            }
            if (tags.Stream)
            {
                if (tags.Bridge) { PlaceBridge(ground, sBridgeX, streamZ[sBridgeX], ForestTuning.StreamSouthHalf, ForestTuning.StreamNorthHalf, crossingCells); bridgeSpots.Add((sBridgeX, streamZ[sBridgeX])); }
                else if (tags.Path && sRoadX >= 0)
                    for (int x = sRoadX - ForestTuning.BridgeHalfWidth; x <= sRoadX + ForestTuning.BridgeHalfWidth; x++)
                        for (int z = streamZ[x] - ForestTuning.StreamSouthHalf; z <= streamZ[x] + ForestTuning.StreamNorthHalf; z++) crossingCells.Add((x, z));
            }

            // 4. Border, Nav sync, reachability flow, post-water glade top-up and deep woods patches.
            EnforceBorderAndSync(ground, nav);
            SiteCatalog.StampLairChamberInterior(lairPlan, nav, lairOriginX, lairOriginZ, nav.CoreChamberId);
            var flow = new CaveFlow(nav, entX, entZ, total);
            int minTarget = (int)(total * ForestTuning.TargetMinWalkableShare) + ForestTuning.CoverWalkableBudget;
            if (CountWalkable(nav) < minTarget)
            {
                ExpandGlades(ground, nav, flow, rng, minTarget, riverZ, rNorth, streamZ, side, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ);
                EnforceBorderAndSync(ground, nav);
                SiteCatalog.StampLairChamberInterior(lairPlan, nav, lairOriginX, lairOriginZ, nav.CoreChamberId);
                flow = new CaveFlow(nav, entX, entZ, total);
            }

            GrowDeepWoods(map, flow, rng, propOccupied, campX, campZ, entX, entZ, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ);
            EnforceBorderAndSync(ground, nav);
            SiteCatalog.StampLairChamberInterior(lairPlan, nav, lairOriginX, lairOriginZ, nav.CoreChamberId);
            flow = new CaveFlow(nav, entX, entZ, total);
            PruneUnreachableWoods(map, flow);

            // 5. Landmark spots, resource spots, cover clumps, lone trees, forest props, and validation.
            map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Entrance, X = entX, Z = entZ });
            map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Camp, X = campX, Z = campZ });
            map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Patrol, X = p1X, Z = p1Z });
            map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Patrol, X = p2X, Z = p2Z });
            if (tags.Farm) map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Farm, X = farmSpot.X, Z = farmSpot.Z });
            for (int i = 0; i < bridgeSpots.Count; i++) map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Bridge, X = bridgeSpots[i].X, Z = bridgeSpots[i].Z });
            if (tags.Clearing) map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Clearing, X = side.X, Z = side.Z });

            var usedRes = new List<(int X, int Z)>();
            var landmarks = new HashSet<int>();
            for (int i = 0; i < map.Spots.Count; i++) landmarks.Add(map.Spots[i].Z * w + map.Spots[i].X);

            if (tags.River) PlaceTouchingSpots(map, flow, rng, landmarks, usedRes, ForestSpotKind.Fish, ForestTuning.TargetFish, ForestGround.Deep, true, null);
            if (tags.Rocks) PlaceTouchingSpots(map, flow, rng, landmarks, usedRes, ForestSpotKind.Stone, ForestTuning.TargetStone, ForestGround.Thicket, false, propOccupied);
            if (tags.Herbs) PlaceHerbSpots(map, flow, rng, landmarks, usedRes);
            if (tags.Trees) PlaceTouchingSpots(map, flow, rng, landmarks, usedRes, ForestSpotKind.Wood, ForestTuning.TargetWood, ForestGround.Thicket, false, null);
            PlaceItemSpots(map, flow, rng, landmarks, usedRes, propOccupied, campX, campZ);

            ScatterCover(map, rng, propOccupied, crossingCells, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ, cMinX, cMaxX, cMinZ, cMaxZ);
            ScatterLoneTrees(map, rng, propOccupied, crossingCells, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ, cMinX, cMaxX, cMinZ, cMaxZ);
            EnforceBorderAndSync(ground, nav);
            SiteCatalog.StampLairChamberInterior(lairPlan, nav, lairOriginX, lairOriginZ, nav.CoreChamberId);
            flow = new CaveFlow(nav, entX, entZ, total);
            PruneUnreachableWoods(map, flow);
            PopulateForestProps(map, rng, propOccupied);
            KeepTreesOffBridges(map);

            if (Validate(map, tags, flow, campX, campZ, fMinX, fMaxX, fMinZ, fMaxZ))
            {
                var denRng = new Random(unchecked(publicSeed * WolfDenTuning.SeedPrime + WolfDenTuning.DenSalt));
                if (WolfDens.TryPlace(map, propOccupied, denRng, ForestTuning.Border, () =>
                {
                    var denFlow = new CaveFlow(nav, entX, entZ, total);
                    return Validate(map, tags, denFlow, campX, campZ, fMinX, fMaxX, fMinZ, fMaxZ);
                }))
                {
                    flow = new CaveFlow(nav, entX, entZ, total);
                }
            }

            valid = Validate(map, tags, flow, campX, campZ, fMinX, fMaxX, fMinZ, fMaxZ);
            return map;
        }

        static CaveChamber AddClearing(CaveMap nav, ForestGround[] ground, Random rng, int cx, int cz, int radius, DungeonRoomKind kind, bool onSpine, bool deadEnd)
        {
            var c = new CaveChamber { Id = nav.Chambers.Count, Kind = kind, PlanRoom = -1, X = cx, Z = cz, Radius = radius, OnSpine = onSpine, DeadEnd = deadEnd };
            nav.Chambers.Add(c);
            CarveOrganicBlob(ground, nav.ChamberGrid, c.Id, rng, cx, cz, radius, false, null, 0, null, (-100, -100));
            return c;
        }

        static int CarveOrganicBlob(ForestGround[] ground, int[] chamberGrid, int chamberId, Random rng, int cx, int cz, int radius,
            bool thicketOnly, int[] riverZ, int rNorth, int[] streamZ, (int X, int Z) side)
        {
            int added = 0, w = ForestTuning.Width, h = ForestTuning.Height, maxR = radius + 2;
            float p1 = (float)(rng.NextDouble() * Math.PI * 2), p2 = (float)(rng.NextDouble() * Math.PI * 2), p3 = (float)(rng.NextDouble() * Math.PI * 2);
            for (int dz = -maxR; dz <= maxR; dz++)
            {
                int z = cz + dz; if (z < ForestTuning.Border || z >= h - ForestTuning.Border) continue;
                for (int dx = -maxR; dx <= maxR; dx++)
                {
                    int x = cx + dx; if (x < ForestTuning.Border || x >= w - ForestTuning.Border) continue;
                    if (thicketOnly)
                    {
                        if (side.X >= 0 && Dist(x, z, side.X, side.Z) < ForestTuning.SideClearingRadius + 3) continue;
                        if (riverZ != null && z >= riverZ[x] - ForestTuning.RiverSouthHalf - ForestTuning.GladeWaterMargin && z <= riverZ[x] + rNorth + ForestTuning.GladeWaterMargin) continue;
                        if (streamZ != null && z >= streamZ[x] - ForestTuning.GladeWaterMargin && z <= streamZ[x] + ForestTuning.StreamNorthHalf + ForestTuning.GladeWaterMargin) continue;
                    }
                    double a = Math.Atan2(dz, dx);
                    float eff = radius * (1f + ForestTuning.ClearingNoiseA1 * (float)Math.Sin(2 * a + p1) + ForestTuning.ClearingNoiseA2 * (float)Math.Sin(3 * a + p2) + ForestTuning.ClearingNoiseA3 * (float)Math.Sin(5 * a + p3));
                    int idx = z * w + x;
                    if (dx * dx + dz * dz <= eff * eff && (!thicketOnly || ground[idx] == ForestGround.Thicket))
                    {
                        if (ground[idx] == ForestGround.Thicket || ground[idx] == ForestGround.Grass)
                        {
                            if (ground[idx] == ForestGround.Thicket) added++;
                            ground[idx] = ForestGround.Grass;
                        }
                        if (chamberGrid != null) chamberGrid[idx] = chamberId;
                    }
                }
            }
            return added;
        }

        static void CarveTrail(ForestGround[] ground, Random rng, int ax, int az, int bx, int bz, int[] clampCurve, int clampOff, bool clampAbove)
        {
            float dx = bx - ax, dz = bz - az, len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len < 0.5f) { StampTrailDisk(ground, ax, az, ForestTuning.TrailRadius); return; }
            float nx = -dz / len, nz = dx / len;
            float amp1 = ClampF(len * ForestTuning.TrailWobbleRatio, ForestTuning.TrailWobbleMin, ForestTuning.TrailWobbleMax) * (rng.Next(2) == 0 ? 1f : -1f);
            float amp2 = ClampF(len * ForestTuning.TrailRippleRatio, 1f, 4f) * (rng.Next(2) == 0 ? 1f : -1f);
            float ph1 = (float)(rng.NextDouble() * Math.PI), ph2 = (float)(rng.NextDouble() * Math.PI * 2);
            int steps = Math.Max(2, (int)Math.Ceiling(len / ForestTuning.CurveStep));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, off = (float)Math.Sin(Math.PI * t) * (amp1 * (float)Math.Sin(Math.PI * t + ph1) + amp2 * (float)Math.Sin(2 * Math.PI * t + ph2));
                float px = ClampF(ax + dx * t + nx * off, ForestTuning.Border + 2, ForestTuning.Width - ForestTuning.Border - 3);
                float pz = ClampF(az + dz * t + nz * off, ForestTuning.Border + 2, ForestTuning.Height - ForestTuning.Border - 3);
                if (clampCurve != null) { int lim = clampCurve[Clamp((int)Math.Round(px), 0, ForestTuning.Width - 1)] + clampOff; pz = clampAbove ? Math.Max(pz, lim) : Math.Min(pz, lim); }
                StampTrailDisk(ground, px, pz, ForestTuning.TrailRadius);
            }
        }

        static void CarveLairApproaches(ForestGround[] ground, SitePlan plan, int originX, int originZ,
            int lMinX, int lMaxX, int lMinZ, int[] streamZ)
        {
            int w = ForestTuning.Width, h = ForestTuning.Height, b = ForestTuning.Border;
            void ClearThicket(int x, int z)
            {
                if (x < b || x >= w - b || z < b || z >= h - b) return;
                if (streamZ != null && z <= streamZ[x] + ForestTuning.StreamNorthHalf) return;
                int idx = z * w + x;
                if (ground[idx] == ForestGround.Thicket) ground[idx] = ForestGround.Grass;
            }

            // Clear walkable threshold just south of the primary south opening.
            var mainEntry = plan.Entries.Count > 0 ? plan.Entries[0] : (X: plan.FarmSpotX, Z: 0);
            int gateX = originX + mainEntry.X;
            int southZ = lMinZ - 1;
            for (int dx = -2; dx <= 2; dx++)
            {
                ClearThicket(gateX + dx, southZ);
                ClearThicket(gateX + dx, southZ - 1);
            }

            // For enclosed/multi-entry lairs, carve a flanking grass lane outside the south edge and up to the side breach.
            for (int i = 1; i < plan.Entries.Count; i++)
            {
                var e = plan.Entries[i];
                bool onWest = e.X == 0;
                bool onEast = e.X == plan.Width - 1;
                if (!onWest && !onEast) continue;

                int sideSign = onWest ? -1 : 1;
                int breachWorldX = originX + e.X;
                int breachWorldZ = originZ + e.Z;
                int laneX0 = Clamp(breachWorldX + sideSign, b, w - b - 1);
                int laneX1 = Clamp(breachWorldX + sideSign * ForestTuning.LairFlankLaneWidth, b, w - b - 1);
                int minLaneX = Math.Min(laneX0, laneX1);
                int maxLaneX = Math.Max(laneX0, laneX1);

                // Horizontal connector just south of the lair from main gate threshold to the side corner.
                int xStart = Math.Min(gateX, minLaneX);
                int xEnd = Math.Max(gateX, maxLaneX);
                for (int x = xStart; x <= xEnd; x++)
                {
                    ClearThicket(x, southZ);
                    ClearThicket(x, southZ - 1);
                }

                // Vertical lane along the outside of the breach wall up past the breach opening.
                for (int z = southZ; z <= Math.Min(h - b - 1, breachWorldZ + 2); z++)
                    for (int x = minLaneX; x <= maxLaneX; x++)
                        ClearThicket(x, z);
            }
        }

        static List<(float X, float Z)> BuildPathCurve(Random rng, int entX, int entZ, int campX, int campZ,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ)
        {
            int topZ = ForestTuning.Height - ForestTuning.Border - 1, bendZ = entZ + ForestTuning.PathStartStraight;
            int minEastX = Math.Max(Math.Max(campX + ForestTuning.PathSideOffset, ForestTuning.PathBandFar), lMaxX + ForestTuning.PathLairClearance + 1);
            int maxWestX = Math.Min(Math.Min(campX - ForestTuning.PathSideOffset, ForestTuning.PathBandNear), lMinX - ForestTuning.PathLairClearance - 1);
            int topX = campX < ForestTuning.PathMidSplit
                ? rng.Next(Math.Min(minEastX, ForestTuning.Width - ForestTuning.PathSideMargin - 1), ForestTuning.Width - ForestTuning.PathSideMargin)
                : rng.Next(ForestTuning.PathSideMargin, Math.Max(ForestTuning.PathSideMargin, maxWestX) + 1);
            float amp = rng.Next(3, 8) * (rng.Next(2) == 0 ? 1f : -1f), ph = (float)(rng.NextDouble() * Math.PI * 2);
            var pts = new List<(float X, float Z)>();
            for (int z = entZ; z <= bendZ; z++) pts.Add((entX, z));
            int span = topZ - bendZ, steps = Math.Max(2, (int)Math.Ceiling(span / ForestTuning.CurveStep));
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps, s = t * t * (3f - 2f * t), pz = bendZ + span * t;
                float px = entX + (topX - entX) * s + (float)Math.Sin(Math.PI * t) * amp * (float)Math.Sin(2 * Math.PI * t + ph);
                float cdx = px - campX, cdz = pz - campZ;
                if (cdx * cdx + cdz * cdz < ForestTuning.PathCampClearance * ForestTuning.PathCampClearance)
                {
                    float needX = (float)Math.Sqrt(Math.Max(0f, ForestTuning.PathCampClearance * ForestTuning.PathCampClearance - cdz * cdz));
                    px = campX < ForestTuning.PathMidSplit ? Math.Max(px, campX + needX) : Math.Min(px, campX - needX);
                }
                if (pz >= lMinZ - ForestTuning.PathLairClearance && pz <= lMaxZ + ForestTuning.PathLairClearance)
                {
                    px = campX < ForestTuning.PathMidSplit
                        ? Math.Max(px, lMaxX + ForestTuning.PathLairClearance)
                        : Math.Min(px, lMinX - ForestTuning.PathLairClearance);
                }
                pts.Add((ClampF(px, ForestTuning.Border + 2, ForestTuning.Width - ForestTuning.Border - 3), pz));
            }
            return pts;
        }

        static int FindWaterCrossingX(List<(float X, float Z)> pts, int[] curveZ, int campX, int campZ, int lMinX, int lMaxX, int lMinZ)
        {
            float best = float.MaxValue; int bestX = ForestTuning.Width / 2;
            for (int i = 0; i < pts.Count; i++)
            {
                int xi = Clamp((int)Math.Round(pts[i].X), 0, ForestTuning.Width - 1);
                float d = Math.Abs(pts[i].Z - curveZ[xi]);
                if (d < best) { best = d; bestX = xi; }
            }
            if (Math.Abs(curveZ[bestX] - campZ) <= ForestTuning.MinCampPathDistance + ForestTuning.PathCrossingCampCheckPad
                || curveZ[bestX] >= lMinZ - ForestTuning.PathCrossingCampCheckPad)
            {
                int need = ForestTuning.MinCampPathDistance + ForestTuning.PathCrossingCampPad;
                bestX = campX < ForestTuning.PathMidSplit
                    ? Math.Max(bestX, Math.Max(campX + need, lMaxX + ForestTuning.PathLairClearance + 1))
                    : Math.Min(bestX, Math.Min(campX - need, lMinX - ForestTuning.PathLairClearance - 1));
            }
            return Clamp(bestX, ForestTuning.PathCrossingMinX, ForestTuning.PathCrossingMaxX);
        }

        static void StraightenCurveAtCrossing(List<(float X, float Z)> pts, int crossX, int crossZ, int southHalf, int northHalf)
        {
            float loFlat = crossZ - southHalf - ForestTuning.PathCrossingFlatPad, hiFlat = crossZ + northHalf + ForestTuning.PathCrossingFlatPad;
            float margin = ForestTuning.PathCrossingBlendMargin;
            for (int i = 0; i < pts.Count; i++)
            {
                float pz = pts[i].Z;
                if (pz < loFlat - margin || pz > hiFlat + margin) continue;
                float weight;
                if (pz >= loFlat && pz <= hiFlat) weight = 1f;
                else { float d = pz < loFlat ? (loFlat - pz) / margin : (pz - hiFlat) / margin; weight = 1f - d * d * (3f - 2f * d); }
                float px = pts[i].X + (crossX - pts[i].X) * weight;
                pts[i] = (ClampF(px, ForestTuning.Border + 2, ForestTuning.Width - ForestTuning.Border - 3), pz);
            }
        }

        static int PickSeparatedFordX(Random rng, int avoidX) =>
            avoidX < ForestTuning.PathMidSplit
                ? rng.Next(Math.Max(avoidX + ForestTuning.FordMinSeparation, ForestTuning.PatrolRightMinX), ForestTuning.BridgeMaxX + 1)
                : rng.Next(ForestTuning.BridgeMinX, Math.Min(avoidX - ForestTuning.FordMinSeparation, ForestTuning.PatrolLeftMaxX) + 1);

        static int[] BuildWaterCurve(Random rng, int baseMinZ, int baseMaxZ, float amp, float freq)
        {
            var curve = new int[ForestTuning.Width];
            float baseZ = rng.Next(baseMinZ, baseMaxZ + 1), ph1 = (float)(rng.NextDouble() * Math.PI * 2), ph2 = (float)(rng.NextDouble() * Math.PI * 2);
            for (int x = 0; x < ForestTuning.Width; x++)
                curve[x] = (int)Math.Round(baseZ + amp * (0.72f * (float)Math.Sin(x * freq + ph1) + 0.28f * (float)Math.Sin(x * freq * 1.9f + ph2)));
            return curve;
        }

        static void FlattenWaterCurve(int[] curve, int flatX)
        {
            int target = curve[flatX];
            for (int x = 0; x < ForestTuning.Width; x++)
            {
                int d = Math.Abs(x - flatX);
                if (d <= ForestTuning.BridgeFlatHalf) curve[x] = target;
                else if (d < ForestTuning.BridgeFlatHalf + ForestTuning.BridgeBlendSpan)
                    curve[x] = (int)Math.Round(target + (curve[x] - target) * ((d - ForestTuning.BridgeFlatHalf) / (float)ForestTuning.BridgeBlendSpan));
            }
        }

        static void CarveWaterBand(ForestGround[] ground, int[] curveZ, int southHalf, int northHalf, ForestGround water)
        {
            for (int x = ForestTuning.Border; x < ForestTuning.Width - ForestTuning.Border; x++)
                for (int z = curveZ[x] - southHalf; z <= curveZ[x] + northHalf; z++)
                    if (z >= ForestTuning.Border && z < ForestTuning.Height - ForestTuning.Border) ground[z * ForestTuning.Width + x] = water;
        }

        static void PlaceBridge(ForestGround[] ground, int bx, int cz, int southHalf, int northHalf, List<(int X, int Z)> crossings)
        {
            int w = ForestTuning.Width, z0 = cz - southHalf - 1, z1 = cz + northHalf + 1;
            for (int z = z0; z <= z1; z++) for (int x = bx - ForestTuning.BridgeHalfWidth; x <= bx + ForestTuning.BridgeHalfWidth; x++) { ground[z * w + x] = ForestGround.Bridge; crossings.Add((x, z)); }
            for (int x = bx - ForestTuning.BridgeHalfWidth; x <= bx + ForestTuning.BridgeHalfWidth; x++)
            {
                if (ground[(z0 - 1) * w + x] == ForestGround.Thicket) ground[(z0 - 1) * w + x] = ForestGround.Grass;
                if (ground[(z1 + 1) * w + x] == ForestGround.Thicket) ground[(z1 + 1) * w + x] = ForestGround.Grass;
            }
        }

        static void PlaceFord(ForestGround[] ground, int fx, int[] riverZ, int southHalf, int northHalf, List<(int X, int Z)> crossings)
        {
            int w = ForestTuning.Width;
            for (int x = fx - ForestTuning.FordHalfWidth; x <= fx + ForestTuning.FordHalfWidth; x++)
            {
                int cz = riverZ[x];
                for (int z = cz - southHalf; z <= cz + northHalf; z++) { ground[z * w + x] = ForestGround.Shallow; crossings.Add((x, z)); }
                for (int k = 1; k <= 2; k++)
                {
                    if (ground[(cz - southHalf - k) * w + x] == ForestGround.Thicket) ground[(cz - southHalf - k) * w + x] = ForestGround.Grass;
                    if (ground[(cz + northHalf + k) * w + x] == ForestGround.Thicket) ground[(cz + northHalf + k) * w + x] = ForestGround.Grass;
                }
            }
        }

        static (int X, int Z) PlaceFarmSite(ForestMap map, ForestGround[] ground, bool[] propOccupied, Random rng,
            int entX, int p1X, int publicSeed, FarmSiteKind? farmSiteOverride,
            out int minX, out int maxX, out int minZ, out int maxZ)
        {
            int w = ForestTuning.Width, h = ForestTuning.Height, b = ForestTuning.Border;
            var farmKind = SiteCatalog.PickFarmSite(publicSeed, farmSiteOverride);
            map.FarmSite = farmKind;

            int side = p1X < entX ? 1 : -1;
            var plan = SiteCatalog.BuildFarmSite(farmKind, large: false, mirrorX: side < 0, rng);

            int minOriginX = b + 1;
            int maxOriginX = w - b - 1 - plan.Width;
            int rawOriginX = side < 0
                ? entX - ForestTuning.FarmEntranceGap - plan.Width + 1
                : entX + ForestTuning.FarmEntranceGap;
            int originX = Clamp(rawOriginX, minOriginX, maxOriginX);

            int maxSlackZ = Math.Max(0, ForestTuning.FarmMaxZ - ForestTuning.FarmBaseZ - plan.Height + 1);
            int originZ = ForestTuning.FarmBaseZ + rng.Next(0, Math.Min(ForestTuning.FarmZJitterMax, maxSlackZ) + 1);

            minX = originX;
            maxX = originX + plan.Width - 1;
            minZ = originZ;
            maxZ = originZ + plan.Height - 1;

            return SiteCatalog.StampSite(plan, ground, w, h, b, map.Props, propOccupied, rng, originX, originZ, entX, clearThicketOnly: true);
        }

        static (int X, int Z) PlaceSideClearing(ForestMap map, CaveMap nav, ForestGround[] ground, bool[] propOccupied,
            Random rng, int publicSeed, ClearingSiteKind? clearingSiteOverride,
            int p1X, int p1Z, int p2X, int p2Z, int entX, int entZ, int campX, int campZ, int[] riverZ, int rNorth, int[] streamZ, List<(float X, float Z)> pathPts,
            int fMinX, int fMaxX, int fMinZ, int fMaxZ, int lMinX, int lMaxX, int lMinZ, int lMaxZ,
            out int cMinX, out int cMaxX, out int cMinZ, out int cMaxZ)
        {
            var clearingKind = SiteCatalog.PickClearingSite(publicSeed, clearingSiteOverride);
            map.ClearingSite = clearingKind;
            var plan = SiteCatalog.BuildClearingSite(clearingKind, rng);
            int halfW = plan.Width / 2;
            int halfH = plan.Height / 2;
            int clearingRadius = Math.Max(ForestTuning.SideClearingRadius, ForestTuning.SideClearingPoiRadius);

            int bestX = -1, bestZ = -1, bestHost = 0;
            float bestScore = -1e9f;
            var hosts = new[] { (X: p1X, Z: p1Z), (X: p2X, Z: p2Z) };

            void TryCandidate(int cx, int cz, int h)
            {
                if (!CanPlaceSideClearingPoi(cx, cz, halfW, halfH, h == 0, entX, entZ, campX, campZ, p1X, p1Z, p2X, p2Z,
                    riverZ, rNorth, streamZ, pathPts, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ))
                    return;
                // Never across a trail already laid (the routes between clearings and to the crossings): its buildings cut it.
                for (int z = cz - halfH - ForestTuning.SideClearingTrailPad; z <= cz + halfH + ForestTuning.SideClearingTrailPad; z++)
                    for (int x = cx - halfW - ForestTuning.SideClearingTrailPad; x <= cx + halfW + ForestTuning.SideClearingTrailPad; x++)
                        if (ground[z * ForestTuning.Width + x] == ForestGround.Trail) return;
                float score = Math.Min(Math.Min(Dist(cx, cz, entX, entZ), Dist(cx, cz, campX, campZ)), Dist(cx, cz, hosts[1 - h].X, hosts[1 - h].Z));
                if (pathPts != null)
                    for (int i = 0; i < pathPts.Count; i += 4)
                        score = Math.Min(score, Dist(cx, cz, pathPts[i].X, pathPts[i].Z));
                if (score > bestScore) { bestScore = score; bestX = cx; bestZ = cz; bestHost = h; }
            }

            for (int h = 0; h < 2; h++)
                for (int dir = -1; dir <= 1; dir += 2)
                    for (int k = 0; k < ForestTuning.SideClearingTrialCount; k++)
                    {
                        int cx = hosts[h].X + dir * rng.Next(ForestTuning.SideOffsetMin, ForestTuning.SideOffsetMax + 1);
                        int cz = hosts[h].Z + rng.Next(-3, 4);
                        TryCandidate(cx, cz, h);
                    }

            if (bestX < 0)
            {
                int minX = ForestTuning.Border + halfW + ForestTuning.SideClearingPoiPad;
                int maxX = ForestTuning.Width - ForestTuning.Border - 1 - halfW - ForestTuning.SideClearingPoiPad;
                int minZ = ForestTuning.Border + halfH + ForestTuning.SideClearingPoiPad;
                int maxZ = ForestTuning.Height - ForestTuning.Border - 1 - halfH - ForestTuning.SideClearingPoiPad;
                for (int cz = minZ; cz <= maxZ; cz += ForestTuning.SideClearingFallbackStep)
                    for (int cx = minX; cx <= maxX; cx += ForestTuning.SideClearingFallbackStep)
                    {
                        int h = riverZ != null ? (cz < riverZ[cx] ? 0 : 1)
                            : (Dist(cx, cz, p1X, p1Z) <= Dist(cx, cz, p2X, p2Z) ? 0 : 1);
                        TryCandidate(cx, cz, h);
                    }
            }

            if (bestX < 0)
            {
                bestX = Clamp(p1X < ForestTuning.PathMidSplit ? p1X + ForestTuning.SideOffsetMin : p1X - ForestTuning.SideOffsetMin,
                    ForestTuning.Border + halfW + 1, ForestTuning.Width - ForestTuning.Border - 2 - halfW);
                bestZ = Clamp(p1Z, ForestTuning.Border + halfH + 1, ForestTuning.Height - ForestTuning.Border - 2 - halfH);
                bestHost = 0;
            }

            AddClearing(nav, ground, rng, bestX, bestZ, clearingRadius, DungeonRoomKind.Safe, false, true);
            CarveTrail(ground, rng, hosts[bestHost].X, hosts[bestHost].Z, bestX, bestZ, riverZ, bestHost == 0 ? -(ForestTuning.RiverSouthHalf + 2) : (rNorth + 2), bestHost == 1);

            int originX = Clamp(bestX - halfW, ForestTuning.Border + 1, ForestTuning.Width - ForestTuning.Border - 1 - plan.Width);
            int originZ = Clamp(bestZ - halfH, ForestTuning.Border + 1, ForestTuning.Height - ForestTuning.Border - 1 - plan.Height);
            cMinX = originX;
            cMaxX = originX + plan.Width - 1;
            cMinZ = originZ;
            cMaxZ = originZ + plan.Height - 1;

            return SiteCatalog.StampSite(plan, ground, ForestTuning.Width, ForestTuning.Height, ForestTuning.Border,
                map.Props, propOccupied, rng, originX, originZ, approachTargetX: -1, clearThicketOnly: true);
        }

        static bool CanPlaceSideClearingPoi(int cx, int cz, int halfW, int halfH, bool southHost,
            int entX, int entZ, int campX, int campZ, int p1X, int p1Z, int p2X, int p2Z,
            int[] riverZ, int rNorth, int[] streamZ, List<(float X, float Z)> pathPts,
            int fMinX, int fMaxX, int fMinZ, int fMaxZ, int lMinX, int lMaxX, int lMinZ, int lMaxZ)
        {
            int w = ForestTuning.Width, h = ForestTuning.Height, b = ForestTuning.Border;
            int pad = ForestTuning.SideClearingPoiPad;
            int x0 = cx - halfW, x1 = cx + halfW;
            int z0 = cz - halfH, z1 = cz + halfH;
            if (x0 < b + pad || x1 > w - b - 1 - pad || z0 < b + pad || z1 > h - b - 1 - pad) return false;

            if (fMaxX >= 0 && x1 >= fMinX - pad && x0 <= fMaxX + pad && z1 >= fMinZ - pad && z0 <= fMaxZ + pad) return false;
            int lPad = ForestTuning.SideClearingLairPad;
            if (x1 >= lMinX - lPad && x0 <= lMaxX + lPad && z1 >= lMinZ - lPad && z0 <= lMaxZ + lPad) return false;

            int sp = ForestTuning.SideClearingSpotPad;
            if (entX >= x0 - sp && entX <= x1 + sp && entZ >= z0 - sp && entZ <= z1 + sp) return false;
            if (campX >= x0 - sp && campX <= x1 + sp && campZ >= z0 - sp && campZ <= z1 + sp) return false;
            if (p1X >= x0 - sp && p1X <= x1 + sp && p1Z >= z0 - sp && p1Z <= z1 + sp) return false;
            if (p2X >= x0 - sp && p2X <= x1 + sp && p2Z >= z0 - sp && p2Z <= z1 + sp) return false;

            int wx0 = Math.Max(0, x0 - 1), wx1 = Math.Min(w - 1, x1 + 1);
            if (riverZ != null)
            {
                for (int x = wx0; x <= wx1; x++)
                {
                    if (southHost)
                    {
                        if (z1 > riverZ[x] - ForestTuning.RiverSouthHalf - pad) return false;
                    }
                    else
                    {
                        if (z0 < riverZ[x] + rNorth + pad) return false;
                    }
                }
            }
            if (streamZ != null)
            {
                bool southOfStream = cz < streamZ[cx];
                for (int x = wx0; x <= wx1; x++)
                {
                    if (southOfStream)
                    {
                        if (z1 > streamZ[x] - ForestTuning.StreamSouthHalf - pad) return false;
                    }
                    else
                    {
                        if (z0 < streamZ[x] + ForestTuning.StreamNorthHalf + pad) return false;
                    }
                }
            }
            if (pathPts != null)
            {
                float minDist = ForestTuning.PathRadius + ForestTuning.SideClearingPathPad;
                float minDistSq = minDist * minDist;
                for (int i = 0; i < pathPts.Count; i++)
                {
                    float px = pathPts[i].X, pz = pathPts[i].Z;
                    float dx = px < x0 ? x0 - px : (px > x1 ? px - x1 : 0f);
                    float dz = pz < z0 ? z0 - pz : (pz > z1 ? pz - z1 : 0f);
                    if (dx * dx + dz * dz < minDistSq) return false;
                }
            }
            return true;
        }

        static void CarveRiverbankGrass(ForestGround[] ground, Random rng, int[] riverZ, int rNorth, int anchorA, int anchorB)
        {
            for (int x = ForestTuning.BankMinX; x <= ForestTuning.BankMaxX; x += ForestTuning.BankGrassStep)
            {
                bool near = Math.Abs(x - anchorA) <= ForestTuning.BankAnchorSpan || Math.Abs(x - anchorB) <= ForestTuning.BankAnchorSpan;
                int cz = riverZ[x];
                if (near || rng.NextDouble() < ForestTuning.BankOuterChance) StampDisk(ground, x, cz - ForestTuning.RiverSouthHalf - 2, ForestTuning.BankGrassRadius, ForestGround.Grass, true);
                if (near || rng.NextDouble() < ForestTuning.BankOuterChance) StampDisk(ground, x, cz + rNorth + 2, ForestTuning.BankGrassRadius, ForestGround.Grass, true);
            }
        }

        static void ExpandGlades(ForestGround[] ground, CaveMap nav, CaveFlow flow, Random rng, int targetWalkable,
            int[] riverZ, int rNorth, int[] streamZ, (int X, int Z) side, int fMinX, int fMaxX, int fMinZ, int fMaxZ,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ)
        {
            int w = ForestTuning.Width, h = ForestTuning.Height, walkable = CountGroundWalkable(ground);
            var centers = new List<(int X, int Z)>();
            int[] spacings = { ForestTuning.GladeSpacingPass0, ForestTuning.GladeSpacingPass1, ForestTuning.GladeSpacingPass2 };
            for (int pass = 0; pass < ForestTuning.GladeMaxPasses && walkable < targetWalkable; pass++)
            {
                int spacingSq = spacings[pass] * spacings[pass];
                var anchors = new List<(int X, int Z, int Dx, int Dz)>();
                for (int z = ForestTuning.Border + 4; z < h - ForestTuning.Border - 4; z++)
                    for (int x = ForestTuning.Border + 4; x < w - ForestTuning.Border - 4; x++)
                    {
                        var g = ground[z * w + x];
                        if ((g != ForestGround.Grass && g != ForestGround.Trail && g != ForestGround.Path) || (flow != null && flow.DistanceAt(x, z) < 0)) continue;
                        int d0 = rng.Next(Dir4.Length);
                        for (int k = 0; k < Dir4.Length; k++)
                        {
                            var dir = Dir4[(d0 + k) % Dir4.Length];
                            if (ground[(z + dir.dz) * w + (x + dir.dx)] == ForestGround.Thicket) { anchors.Add((x, z, dir.dx, dir.dz)); break; }
                        }
                    }
                Shuffle(anchors, rng);
                for (int i = 0; i < anchors.Count && walkable < targetWalkable; i++)
                {
                    var (ax, az, dx, dz) = anchors[i];
                    int r = rng.Next(ForestTuning.GladeMinRadius, ForestTuning.GladeMaxRadius + 1);
                    int gx = pass < 2 ? ax + dx * ForestTuning.GladeOffset : ax, gz = pass < 2 ? az + dz * ForestTuning.GladeOffset : az;
                    if (gx < ForestTuning.Border + 4 || gx >= w - ForestTuning.Border - 4 || gz < ForestTuning.Border + 4 || gz >= h - ForestTuning.Border - 4) continue;
                    if (!Spaced(centers, gx, gz, spacingSq) || GladeBlocked(gx, gz, riverZ, rNorth, streamZ, side, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ)) continue;
                    if (pass < 2 && (GladeBlocked(ax + dx, az + dz, riverZ, rNorth, streamZ, side, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ) || TooCloseToClearing(nav, gx, gz, r + (pass == 0 ? 1 : 0)))) continue;
                    int added = CarveOrganicBlob(ground, null, -1, rng, gx, gz, r, true, riverZ, rNorth, streamZ, side);
                    if (added > 0) { walkable += added; centers.Add((gx, gz)); }
                }
            }
        }

        static bool GladeBlocked(int x, int z, int[] riverZ, int rNorth, int[] streamZ, (int X, int Z) side,
            int fMinX, int fMaxX, int fMinZ, int fMaxZ, int lMinX, int lMaxX, int lMinZ, int lMaxZ)
        {
            if (fMaxX >= 0 && x >= fMinX - ForestTuning.GladeFarmPad && x <= fMaxX + ForestTuning.GladeFarmPad && z >= fMinZ - ForestTuning.GladeFarmPad && z <= fMaxZ + ForestTuning.GladeFarmPad) return true;
            if (x >= lMinX - ForestTuning.GladeLairPad && x <= lMaxX + ForestTuning.GladeLairPad && z >= lMinZ - ForestTuning.GladeLairPad && z <= lMaxZ + ForestTuning.GladeLairPad) return true;
            if (side.X >= 0 && Dist(x, z, side.X, side.Z) < ForestTuning.GladeSideMargin) return true;
            if (riverZ != null && z >= riverZ[x] - ForestTuning.RiverSouthHalf - 4 && z <= riverZ[x] + rNorth + 4) return true;
            if (streamZ != null && Math.Abs(z - streamZ[x]) <= 4) return true;
            return false;
        }

        static bool TooCloseToClearing(CaveMap nav, int x, int z, int pad)
        {
            for (int i = 0; i < nav.Chambers.Count; i++)
            {
                var c = nav.Chambers[i];
                float lim = c.Radius + pad;
                if ((x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z) < lim * lim) return true;
            }
            return false;
        }

        static void GrowDeepWoods(ForestMap map, CaveFlow flow, Random rng, bool[] propOccupied,
            int campX, int campZ, int entX, int entZ, int fMinX, int fMaxX, int fMinZ, int fMaxZ,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ)
        {
            int w = ForestTuning.Width, h = ForestTuning.Height, total = w * h, margin = ForestTuning.WoodsBorderMargin;
            var ground = map.Ground;
            var canWoods = new bool[total];
            int campLimSq = (ForestTuning.CampRadius + ForestTuning.WoodsCampPad) * (ForestTuning.CampRadius + ForestTuning.WoodsCampPad);
            for (int z = margin; z < h - margin; z++)
                for (int x = margin; x < w - margin; x++)
                {
                    int idx = z * w + x;
                    if (ground[idx] != ForestGround.Thicket) continue;
                    if (fMaxX >= 0 && x >= fMinX - ForestTuning.WoodsFarmPad && x <= fMaxX + ForestTuning.WoodsFarmPad
                        && z >= fMinZ - ForestTuning.WoodsFarmPad && z <= fMaxZ + ForestTuning.WoodsFarmPad) continue;
                    if (x >= lMinX - ForestTuning.WoodsLairPad && x <= lMaxX + ForestTuning.WoodsLairPad
                        && z >= lMinZ - ForestTuning.WoodsLairPad && z <= lMaxZ + ForestTuning.WoodsLairPad) continue;
                    if ((x - campX) * (x - campX) + (z - campZ) * (z - campZ) <= campLimSq) continue;
                    if (TouchesGround(ground, x, z, ForestGround.Deep)) continue;
                    canWoods[idx] = true;
                }

            var allAnchors = new List<(int X, int Z, int InDx, int InDz, bool FromTrail)>();
            for (int z = margin; z < h - margin; z++)
                for (int x = margin; x < w - margin; x++)
                {
                    if (!canWoods[z * w + x]) continue;
                    int d0 = rng.Next(Dir4.Length), inDx = 0, inDz = 0;
                    bool found = false, fromTrail = false;
                    for (int k = 0; k < Dir4.Length; k++)
                    {
                        var d = Dir4[(d0 + k) % Dir4.Length];
                        int nx = x + d.dx, nz = z + d.dz;
                        if (flow.DistanceAt(nx, nz) < 0) continue;
                        var ng = ground[nz * w + nx];
                        if (ng != ForestGround.Grass && ng != ForestGround.Trail) continue;
                        if (!found || (ng == ForestGround.Trail && !fromTrail))
                        {
                            found = true; fromTrail = ng == ForestGround.Trail; inDx = -d.dx; inDz = -d.dz;
                            if (fromTrail) break;
                        }
                    }
                    if (found) allAnchors.Add((x, z, inDx, inDz, fromTrail));
                }

            int targetPatches = rng.Next(ForestTuning.WoodsMinPatches, ForestTuning.WoodsMaxPatches + 1);
            int maxWalkable = (int)(total * (ForestTuning.MaxWalkableShare - ForestTuning.WoodsMaxWalkableMargin));
            int currentWalkable = CountWalkable(map.Nav);
            var claimed = new bool[total];
            var patchCenters = new List<(int X, int Z)>();
            var visitStamp = new int[total];
            var patchStamp = new int[total];
            int stampId = 0;

            int routeMinZ = entZ + ForestTuning.WoodsRouteMinZOffset;
            int routeMaxZ = campZ - ForestTuning.CampRadius - ForestTuning.WoodsRouteMaxZPad;
            int corrMinX = Math.Min(entX, campX) - ForestTuning.WoodsRouteCorridorPad;
            int corrMaxX = Math.Max(entX, campX) + ForestTuning.WoodsRouteCorridorPad;
            var routeTrail = new List<(int X, int Z, int InDx, int InDz, bool FromTrail)>();
            var routeAny = new List<(int X, int Z, int InDx, int InDz, bool FromTrail)>();
            for (int i = 0; i < allAnchors.Count; i++)
            {
                var a = allAnchors[i];
                if (a.Z < routeMinZ || a.Z > routeMaxZ) continue;
                if (a.FromTrail && a.X >= corrMinX && a.X <= corrMaxX) routeTrail.Add(a); else routeAny.Add(a);
            }
            Shuffle(routeTrail, rng);
            Shuffle(routeAny, rng);
            routeTrail.AddRange(routeAny);

            for (int i = 0; i < routeTrail.Count && patchCenters.Count == 0; i++)
            {
                var a = routeTrail[i];
                int maxAllowed = Math.Min(ForestTuning.WoodsPatchMaxCells, maxWalkable - currentWalkable);
                if (maxAllowed < ForestTuning.WoodsPatchMinCells) break;
                int want = rng.Next(Math.Min(ForestTuning.WoodsRoutePatchMinCells, maxAllowed), maxAllowed + 1);
                if (TryGrowWoodsPatch(map, rng, propOccupied, canWoods, claimed, visitStamp, patchStamp, ref stampId,
                    a.X, a.Z, a.InDx, a.InDz, want, ForestTuning.WoodsPatchGap, out int cx, out int cz, out int addedWalkable))
                {
                    patchCenters.Add((cx, cz));
                    currentWalkable += addedWalkable;
                }
            }

            Shuffle(allAnchors, rng);
            for (int pass = 0; pass < 2 && patchCenters.Count < targetPatches; pass++)
            {
                if (pass == 1 && patchCenters.Count >= ForestTuning.WoodsMinPatches) break;
                int spacing = pass == 0 ? ForestTuning.WoodsPatchSpacing : ForestTuning.WoodsPatchFallbackSpacing;
                int spacingSq = spacing * spacing;
                int gap = pass == 0 ? ForestTuning.WoodsPatchGap : ForestTuning.WoodsPatchFallbackGap;
                for (int i = 0; i < allAnchors.Count && patchCenters.Count < targetPatches; i++)
                {
                    var a = allAnchors[i];
                    if (claimed[a.Z * w + a.X]) continue;
                    int approxCx = Clamp(a.X + a.InDx * ForestTuning.WoodsCenterShift, margin + 2, w - margin - 3);
                    int approxCz = Clamp(a.Z + a.InDz * ForestTuning.WoodsCenterShift, margin + 2, h - margin - 3);
                    if (!Spaced(patchCenters, approxCx, approxCz, spacingSq)) continue;
                    int maxAllowed = Math.Min(ForestTuning.WoodsPatchMaxCells, maxWalkable - currentWalkable);
                    if (maxAllowed < ForestTuning.WoodsPatchMinCells) break;
                    int want = rng.Next(ForestTuning.WoodsPatchMinCells, maxAllowed + 1);
                    if (TryGrowWoodsPatch(map, rng, propOccupied, canWoods, claimed, visitStamp, patchStamp, ref stampId,
                        a.X, a.Z, a.InDx, a.InDz, want, gap, out int cx, out int cz, out int addedWalkable))
                    {
                        patchCenters.Add((cx, cz));
                        currentWalkable += addedWalkable;
                    }
                }
            }
        }

        static bool TryGrowWoodsPatch(ForestMap map, Random rng, bool[] propOccupied, bool[] canWoods, bool[] claimed,
            int[] visitStamp, int[] patchStamp, ref int stampId, int ax, int az, int inDx, int inDz, int targetSize, int gap,
            out int centerX, out int centerZ, out int addedWalkable)
        {
            int w = ForestTuning.Width, h = ForestTuning.Height, margin = ForestTuning.WoodsBorderMargin;
            centerX = ax; centerZ = az; addedWalkable = 0;
            if (!canWoods[az * w + ax] || claimed[az * w + ax]) return false;

            int cx = Clamp(ax + inDx * ForestTuning.WoodsCenterShift, margin + 2, w - margin - 3);
            int cz = Clamp(az + inDz * ForestTuning.WoodsCenterShift, margin + 2, h - margin - 3);
            float p1 = (float)(rng.NextDouble() * Math.PI * 2), p2 = (float)(rng.NextDouble() * Math.PI * 2);
            int mouthSq = ForestTuning.WoodsMouthRadius * ForestTuning.WoodsMouthRadius;

            int stamp = ++stampId;
            var frontier = new List<(int X, int Z, float Score)>();
            var cells = new List<(int X, int Z)>();
            visitStamp[az * w + ax] = stamp;
            frontier.Add((ax, az, 0f));

            while (frontier.Count > 0 && cells.Count < targetSize)
            {
                int bestIdx = 0;
                float bestScore = frontier[0].Score;
                for (int i = 1; i < frontier.Count; i++)
                    if (frontier[i].Score < bestScore) { bestScore = frontier[i].Score; bestIdx = i; }

                var cur = frontier[bestIdx];
                frontier[bestIdx] = frontier[frontier.Count - 1];
                frontier.RemoveAt(frontier.Count - 1);

                cells.Add((cur.X, cur.Z));
                for (int d = 0; d < Dir4.Length; d++)
                {
                    int nx = cur.X + Dir4[d].dx, nz = cur.Z + Dir4[d].dz;
                    if (nx < margin || nx >= w - margin || nz < margin || nz >= h - margin) continue;
                    int nIdx = nz * w + nx;
                    if (visitStamp[nIdx] == stamp || !canWoods[nIdx] || claimed[nIdx]) continue;
                    visitStamp[nIdx] = stamp;
                    float dx = nx - cx, dz = nz - cz;
                    double ang = Math.Atan2(dz, dx);
                    float wobble = 1f + ForestTuning.WoodsNoiseA1 * (float)Math.Sin(2 * ang + p1) + ForestTuning.WoodsNoiseA2 * (float)Math.Sin(3 * ang + p2);
                    float score = (float)Math.Sqrt(dx * dx + dz * dz) / wobble + (float)rng.NextDouble() * ForestTuning.WoodsScoreJitter;
                    if ((nx - ax) * (nx - ax) + (nz - az) * (nz - az) <= mouthSq) score -= ForestTuning.WoodsMouthBonus;
                    frontier.Add((nx, nz, score));
                }
            }

            if (cells.Count < ForestTuning.WoodsPatchMinCells) return false;

            int pStamp = ++stampId;
            long sumX = 0, sumZ = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                int x = cells[i].X, z = cells[i].Z, idx = z * w + x;
                map.Ground[idx] = ForestGround.Woods;
                map.Nav.Cells[idx] = CaveCell.Floor;
                patchStamp[idx] = pStamp;
                sumX += x; sumZ += z;
                for (int dz = -gap; dz <= gap; dz++)
                {
                    int cz2 = z + dz; if (cz2 < 0 || cz2 >= h) continue;
                    for (int dx = -gap; dx <= gap; dx++)
                    {
                        int cx2 = x + dx; if (cx2 < 0 || cx2 >= w) continue;
                        claimed[cz2 * w + cx2] = true;
                    }
                }
            }

            centerX = (int)(sumX / cells.Count);
            centerZ = (int)(sumZ / cells.Count);
            int trunks = PopulateWoodsTrunks(map, rng, propOccupied, cells, patchStamp, pStamp);
            addedWalkable = cells.Count - trunks;
            return true;
        }

        static int PopulateWoodsTrunks(ForestMap map, Random rng, bool[] propOccupied, List<(int X, int Z)> cells, int[] patchStamp, int pStamp)
        {
            int w = ForestTuning.Width;
            int targetTrunks = Math.Max(1, (int)Math.Round(cells.Count * Lerp(rng, ForestTuning.WoodsTrunkTargetMin, ForestTuning.WoodsTrunkTargetMax)));
            var placed = new List<(int X, int Z)>();

            bool CanPlace(int x, int z, int minDistSq)
            {
                int idx = z * w + x;
                if (patchStamp[idx] != pStamp || map.Ground[idx] != ForestGround.Woods || propOccupied[idx]) return false;
                if (!Spaced(placed, x, z, minDistSq)) return false;
                CountNeighbors8(map, x, z, out int walkable8, out int woods8);
                if (walkable8 < ForestTuning.WoodsTrunkMinWalkable8 || woods8 < ForestTuning.WoodsTrunkMinWoods8) return false;
                return IsClumpRingSafe(map.Nav, x, z, 1, false);
            }

            void Place(int x, int z)
            {
                int idx = z * w + x;
                map.Ground[idx] = ForestGround.Thicket;
                map.Nav.Cells[idx] = CaveCell.Rock;
                map.Nav.ChamberGrid[idx] = -1;
                AddProp(map.Props, propOccupied, rng, x, z, rng.NextDouble() < ForestTuning.PineChance ? ForestPropKind.Pine : ForestPropKind.Tree, ForestTuning.TreeMinScale, ForestTuning.TreeMaxScale);
                placed.Add((x, z));
            }

            int offset = rng.Next(ForestTuning.WoodsLatticeMod);
            int slope = rng.Next(2) == 0 ? ForestTuning.WoodsLatticeSlope : -ForestTuning.WoodsLatticeSlope;
            var lattice = new List<(int X, int Z)>();
            for (int i = 0; i < cells.Count; i++)
            {
                int x = cells[i].X, z = cells[i].Z;
                int m = (x + slope * z) % ForestTuning.WoodsLatticeMod;
                if (m < 0) m += ForestTuning.WoodsLatticeMod;
                if (m == offset) lattice.Add((x, z));
            }
            Shuffle(lattice, rng);

            for (int i = 0; i < lattice.Count && placed.Count < targetTrunks; i++)
            {
                var (lx, lz) = lattice[i];
                bool jitterFirst = rng.NextDouble() < ForestTuning.WoodsTrunkJitterChance;
                int d0 = rng.Next(Dir4.Length);
                bool done = false;
                for (int sp = 0; sp < 2 && !done; sp++)
                {
                    int distSq = sp == 0 ? ForestTuning.WoodsTrunkWideSpacingSq : ForestTuning.WoodsTrunkMinSpacingSq;
                    if (!jitterFirst && CanPlace(lx, lz, distSq)) { Place(lx, lz); done = true; break; }
                    for (int k = 0; k < Dir4.Length; k++)
                    {
                        var d = Dir4[(d0 + k) % Dir4.Length];
                        if (CanPlace(lx + d.dx, lz + d.dz, distSq)) { Place(lx + d.dx, lz + d.dz); done = true; break; }
                    }
                    if (!done && jitterFirst && CanPlace(lx, lz, distSq)) { Place(lx, lz); done = true; }
                }
            }

            if (placed.Count < targetTrunks)
            {
                Shuffle(cells, rng);
                for (int sp = 0; sp < 2 && placed.Count < targetTrunks; sp++)
                {
                    int distSq = sp == 0 ? ForestTuning.WoodsTrunkWideSpacingSq : ForestTuning.WoodsTrunkMinSpacingSq;
                    for (int i = 0; i < cells.Count && placed.Count < targetTrunks; i++)
                        if (CanPlace(cells[i].X, cells[i].Z, distSq)) Place(cells[i].X, cells[i].Z);
                }
            }

            return placed.Count;
        }

        static void PruneUnreachableWoods(ForestMap map, CaveFlow flow)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    // Any walkable pocket the entrance cannot reach is sealed, not only woods: big maps leave glade pockets behind.
                    if (map.Ground[idx] != ForestGround.Thicket && map.Nav.Walkable(x, z) && flow.DistanceAt(x, z) < 0)
                    {
                        map.Ground[idx] = ForestGround.Thicket;
                        map.Nav.Cells[idx] = CaveCell.Rock;
                        map.Nav.ChamberGrid[idx] = -1;
                    }
                }
        }

        static void PlaceHerbSpots(ForestMap map, CaveFlow flow, Random rng, HashSet<int> landmarks, List<(int X, int Z)> used)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            var woodsCands = new List<(int X, int Z)>();
            var edgeCands = new List<(int X, int Z)>();
            for (int z = ForestTuning.Border; z < h - ForestTuning.Border; z++)
                for (int x = ForestTuning.Border; x < w - ForestTuning.Border; x++)
                {
                    int idx = z * w + x; var g = map.Ground[idx];
                    if (flow.DistanceAt(x, z) < 0 || landmarks.Contains(idx) || g == ForestGround.Bridge || g == ForestGround.Field || g == ForestGround.Shallow) continue;
                    if (g == ForestGround.Woods) woodsCands.Add((x, z));
                    else if (TouchesGround(map.Ground, x, z, ForestGround.Thicket)) edgeCands.Add((x, z));
                }
            int placed = 0;
            if (woodsCands.Count > 0)
            {
                int woodsTarget = (int)Math.Round(ForestTuning.TargetHerbs * ForestTuning.HerbWoodsShare);
                placed += PickSpacedSpots(map, woodsCands, rng, used, ForestSpotKind.Herb, woodsTarget, null);
            }
            if (placed < ForestTuning.TargetHerbs)
                placed += PickSpacedSpots(map, edgeCands, rng, used, ForestSpotKind.Herb, ForestTuning.TargetHerbs - placed, null);
            if (placed < ForestTuning.TargetHerbs && woodsCands.Count > 0)
                PickSpacedSpots(map, woodsCands, rng, used, ForestSpotKind.Herb, ForestTuning.TargetHerbs - placed, null);
        }

        static void PlaceTouchingSpots(ForestMap map, CaveFlow flow, Random rng, HashSet<int> landmarks, List<(int X, int Z)> used,
            ForestSpotKind kind, int target, ForestGround touches, bool allowShallow, bool[] rockOccupied)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            var cands = new List<(int X, int Z)>();
            for (int z = ForestTuning.Border; z < h - ForestTuning.Border; z++)
                for (int x = ForestTuning.Border; x < w - ForestTuning.Border; x++)
                {
                    int idx = z * w + x; var g = map.Ground[idx];
                    if (flow.DistanceAt(x, z) < 0 || landmarks.Contains(idx) || g == ForestGround.Bridge || g == ForestGround.Field || (!allowShallow && g == ForestGround.Shallow)) continue;
                    if (rockOccupied != null ? FindFreeAdjacentThicket(map.Ground, rockOccupied, x, z, out _, out _) : TouchesGround(map.Ground, x, z, touches)) cands.Add((x, z));
                }
            PickSpacedSpots(map, cands, rng, used, kind, target, rockOccupied);
        }

        static void PlaceItemSpots(ForestMap map, CaveFlow flow, Random rng, HashSet<int> landmarks, List<(int X, int Z)> used,
            bool[] propOccupied, int campX, int campZ)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            int campChamberId = map.Nav.CoreChamberId;
            var campCands = new List<(int X, int Z)>();
            var farCands = new List<(int X, int Z)>();
            for (int z = ForestTuning.Border; z < h - ForestTuning.Border; z++)
                for (int x = ForestTuning.Border; x < w - ForestTuning.Border; x++)
                {
                    int idx = z * w + x; var g = map.Ground[idx];
                    if (flow.DistanceAt(x, z) < ForestTuning.MinItemDistance || landmarks.Contains(idx) || g == ForestGround.Bridge || g == ForestGround.Field || g == ForestGround.Shallow) continue;
                    if (campChamberId >= 0 && map.Nav.ChamberAt(x, z) == campChamberId)
                    {
                        if (!propOccupied[idx]) campCands.Add((x, z));
                    }
                    else
                    {
                        farCands.Add((x, z));
                    }
                }
            int placedCamp = PickSpacedSpots(map, campCands, rng, used, ForestSpotKind.Item, ForestTuning.CampItemCount, null);
            PickSpacedSpots(map, farCands, rng, used, ForestSpotKind.Item, Math.Max(0, ForestTuning.TargetItems - placedCamp), null);
        }

        internal static int PickSpacedSpots(ForestMap map, List<(int X, int Z)> cands, Random rng, List<(int X, int Z)> used, ForestSpotKind kind, int target, bool[] rockOccupied)
        {
            Shuffle(cands, rng);
            int w = map.Nav.Width, h = map.Nav.Height;
            int placed = 0;
            int[] spacings = { ForestTuning.PreferredResourceSpacing, ForestTuning.MinResourceSpacing };
            for (int p = 0; p < spacings.Length && placed < target; p++)
                for (int i = 0; i < cands.Count && placed < target; i++)
                {
                    var (cx, cz) = cands[i];
                    if (!Spaced(used, cx, cz, spacings[p] * spacings[p])) continue;
                    if (rockOccupied != null)
                    {
                        if (!FindFreeAdjacentThicket(map.Ground, w, h, rockOccupied, cx, cz, out int rx, out int rz)) continue;
                        AddProp(map.Props, rockOccupied, w, rng, rx, rz, ForestPropKind.Rock, ForestTuning.RockMinScale, ForestTuning.RockMaxScale);
                    }
                    map.Spots.Add(new ForestSpot { Kind = kind, X = cx, Z = cz });
                    used.Add((cx, cz)); placed++;
                }
            return placed;
        }

        static void ScatterCover(ForestMap map, Random rng, bool[] propOccupied, List<(int X, int Z)> crossings,
            int fMinX, int fMaxX, int fMinZ, int fMaxZ, int lMinX, int lMaxX, int lMinZ, int lMaxZ,
            int cMinX, int cMaxX, int cMinZ, int cMaxZ)
        {
            int w = map.Nav.Width, h = map.Nav.Height, total = w * h;
            var blocked = new bool[total];
            int lPad = ForestTuning.CoverLairPad;
            int cPad = ForestTuning.SideClearingCoverPad;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    if (map.Ground[idx] != ForestGround.Grass
                        || (fMaxX >= 0 && x >= fMinX && x <= fMaxX && z >= fMinZ && z <= fMaxZ)
                        || (x >= lMinX - lPad && x <= lMaxX + lPad && z >= lMinZ - lPad && z <= lMaxZ + 1)
                        || (cMaxX >= 0 && x >= cMinX - cPad && x <= cMaxX + cPad && z >= cMinZ - cPad && z <= cMaxZ + cPad))
                        blocked[idx] = true;
                }
            for (int i = 0; i < map.Spots.Count; i++) MarkDiskBlocked(blocked, map.Spots[i].X, map.Spots[i].Z, ForestTuning.CoverSpotClearance);
            for (int i = 0; i < crossings.Count; i++) MarkDiskBlocked(blocked, crossings[i].X, crossings[i].Z, ForestTuning.CoverCrossingClearance);
            for (int i = 0; i < map.Nav.Chambers.Count; i++)
            {
                var c = map.Nav.Chambers[i];
                MarkDiskBlocked(blocked, c.X, c.Z, i == map.Nav.CoreChamberId ? ForestTuning.CoverCampClearance : ForestTuning.CoverClearingClearance);
            }

            int currentWalkable = CountWalkable(map.Nav);
            int openWalkable = CountOpenWalkable(map);
            int minWalkableFloor = (int)Math.Ceiling(total * ForestTuning.MinWalkableShare) + ForestTuning.CoverMinWalkableMargin;
            int targetClumps = Math.Max(1, (int)Math.Round(openWalkable / Lerp(rng, ForestTuning.CoverCellsPerClumpMin, ForestTuning.CoverCellsPerClumpMax)));
            int combatTargetClumps = Math.Max(ForestTuning.MinCombatClearingClumps, targetClumps / ForestTuning.CombatClearingClumpDivisor);

            var combatCands = new List<(int X, int Z)>();
            var allCands = new List<(int X, int Z)>();
            for (int z = ForestTuning.Border + 1; z < h - ForestTuning.Border - 1; z++)
                for (int x = ForestTuning.Border + 1; x < w - ForestTuning.Border - 1; x++)
                {
                    if (blocked[z * w + x]) continue;
                    allCands.Add((x, z));
                    if (InCombatClearingRadius(map.Nav, x, z)) combatCands.Add((x, z));
                }

            int placedClumps = 0, combatClumps = 0, combatCoverCells = 0;
            PlaceCoverPass(map, rng, blocked, propOccupied, combatCands, true, ForestTuning.CoverClumpGap, ref currentWalkable, minWalkableFloor,
                ref placedClumps, ref combatClumps, ref combatCoverCells, combatTargetClumps, ForestTuning.TargetCombatClearingThicket, true);
            if (combatCoverCells < ForestTuning.MinCombatClearingThicket)
                PlaceCoverPass(map, rng, blocked, propOccupied, combatCands, false, ForestTuning.CoverFallbackGap, ref currentWalkable, minWalkableFloor,
                    ref placedClumps, ref combatClumps, ref combatCoverCells, 0, ForestTuning.MinCombatClearingThicket, true);

            PlaceCoverPass(map, rng, blocked, propOccupied, allCands, true, ForestTuning.CoverClumpGap, ref currentWalkable, minWalkableFloor,
                ref placedClumps, ref combatClumps, ref combatCoverCells, targetClumps, int.MaxValue, false);
            if (placedClumps < targetClumps)
                PlaceCoverPass(map, rng, blocked, propOccupied, allCands, false, ForestTuning.CoverFallbackGap, ref currentWalkable, minWalkableFloor,
                    ref placedClumps, ref combatClumps, ref combatCoverCells, targetClumps, int.MaxValue, false);
        }

        static void ScatterLoneTrees(ForestMap map, Random rng, bool[] propOccupied, List<(int X, int Z)> crossings,
            int fMinX, int fMaxX, int fMinZ, int fMaxZ, int lMinX, int lMaxX, int lMinZ, int lMaxZ,
            int cMinX, int cMaxX, int cMinZ, int cMaxZ)
        {
            int w = map.Nav.Width, h = map.Nav.Height, total = w * h;
            var blocked = new bool[total];
            int lPad = ForestTuning.LoneTreeLairPad;
            int cPad = ForestTuning.SideClearingCoverPad;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    if (map.Ground[idx] != ForestGround.Grass
                        || (fMaxX >= 0 && x >= fMinX && x <= fMaxX && z >= fMinZ && z <= fMaxZ)
                        || (x >= lMinX - lPad && x <= lMaxX + lPad && z >= lMinZ - lPad && z <= lMaxZ + 1)
                        || (cMaxX >= 0 && x >= cMinX - cPad && x <= cMaxX + cPad && z >= cMinZ - cPad && z <= cMaxZ + cPad))
                        blocked[idx] = true;
                }
            for (int i = 0; i < map.Spots.Count; i++) MarkDiskBlocked(blocked, map.Spots[i].X, map.Spots[i].Z, ForestTuning.LoneTreeSpotClearance);
            for (int i = 0; i < crossings.Count; i++) MarkDiskBlocked(blocked, crossings[i].X, crossings[i].Z, ForestTuning.LoneTreeCrossingClearance);

            int currentWalkable = CountWalkable(map.Nav);
            int openWalkable = CountOpenWalkable(map);
            int minWalkableFloor = (int)Math.Ceiling(total * ForestTuning.MinWalkableShare) + ForestTuning.CoverMinWalkableMargin;
            int targetLone = Math.Max(1, (int)Math.Round(openWalkable / Lerp(rng, ForestTuning.LoneTreeCellsPerTrunkMin, ForestTuning.LoneTreeCellsPerTrunkMax)));

            var trailCands = new List<(int X, int Z)>();
            var grassCands = new List<(int X, int Z)>();
            for (int z = ForestTuning.Border + 1; z < h - ForestTuning.Border - 1; z++)
                for (int x = ForestTuning.Border + 1; x < w - ForestTuning.Border - 1; x++)
                {
                    int idx = z * w + x;
                    if (blocked[idx] || propOccupied[idx]) continue;
                    if (TouchesGround(map.Ground, x, z, ForestGround.Trail)) trailCands.Add((x, z));
                    else grassCands.Add((x, z));
                }

            var placed = new List<(int X, int Z)>();
            bool TryPlaceTrunk(int x, int z, int spacingSq)
            {
                if (currentWalkable - 1 < minWalkableFloor) return false;
                int idx = z * w + x;
                if (blocked[idx] || propOccupied[idx] || map.Ground[idx] != ForestGround.Grass) return false;
                if (!Spaced(placed, x, z, spacingSq)) return false;
                if (!IsClumpRingSafe(map.Nav, x, z, 1, true)) return false;
                map.Ground[idx] = ForestGround.Thicket;
                map.Nav.Cells[idx] = CaveCell.Rock;
                map.Nav.ChamberGrid[idx] = -1;
                AddProp(map.Props, propOccupied, rng, x, z, rng.NextDouble() < ForestTuning.PineChance ? ForestPropKind.Pine : ForestPropKind.Tree, ForestTuning.TreeMinScale, ForestTuning.TreeMaxScale);
                placed.Add((x, z));
                currentWalkable--;
                return true;
            }

            Shuffle(trailCands, rng);
            for (int i = 0; i < trailCands.Count; i++)
                TryPlaceTrunk(trailCands[i].X, trailCands[i].Z, ForestTuning.TrailTreeSpacingSq);

            int lonePlaced = 0;
            Shuffle(grassCands, rng);
            for (int i = 0; i < grassCands.Count && lonePlaced < targetLone; i++)
                if (TryPlaceTrunk(grassCands[i].X, grassCands[i].Z, ForestTuning.LoneTreePreferredSpacingSq)) lonePlaced++;
            if (lonePlaced < targetLone)
                for (int i = 0; i < grassCands.Count && lonePlaced < targetLone; i++)
                    if (TryPlaceTrunk(grassCands[i].X, grassCands[i].Z, ForestTuning.LoneTreeMinSpacingSq)) lonePlaced++;
        }

        static void PlaceCoverPass(ForestMap map, Random rng, bool[] blocked, bool[] propOccupied, List<(int X, int Z)> cands, bool requireAllWalkable, int gap,
            ref int currentWalkable, int minWalkableFloor, ref int placedClumps, ref int combatClumps, ref int combatCoverCells, int clumpLimit, int combatCellTarget, bool combatPhase)
        {
            Shuffle(cands, rng);
            for (int i = 0; i < cands.Count; i++)
            {
                if (combatPhase ? (combatClumps >= clumpLimit && combatCoverCells >= combatCellTarget) : placedClumps >= clumpLimit) break;
                var (x0, z0) = cands[i];
                if (blocked[z0 * map.Nav.Width + x0]) continue;
                double r = rng.NextDouble();
                int wantSize = r < ForestTuning.CoverSingleChance ? 1 : (r < ForestTuning.CoverSingleChance + ForestTuning.CoverMediumChance ? 2 : 3);
                for (int size = wantSize; size >= 1; size--)
                {
                    if (currentWalkable - size * size < minWalkableFloor) continue;
                    if (!TryPlaceCoverClump(map, rng, blocked, propOccupied, x0, z0, size, requireAllWalkable, gap, out int addedCombat)) continue;
                    currentWalkable -= size * size;
                    placedClumps++;
                    if (addedCombat > 0) { combatClumps++; combatCoverCells += addedCombat; }
                    break;
                }
            }
        }

        static bool TryPlaceCoverClump(ForestMap map, Random rng, bool[] blocked, bool[] propOccupied, int x0, int z0, int size, bool requireAllWalkable, int gap, out int addedCombat)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            addedCombat = 0;
            if (x0 <= ForestTuning.Border || z0 <= ForestTuning.Border || x0 + size >= w - ForestTuning.Border || z0 + size >= h - ForestTuning.Border) return false;
            for (int dz = 0; dz < size; dz++)
                for (int dx = 0; dx < size; dx++)
                    if (blocked[(z0 + dz) * w + (x0 + dx)]) return false;
            if (!IsClumpRingSafe(map.Nav, x0, z0, size, requireAllWalkable)) return false;

            bool rocky = size > 1 && rng.NextDouble() < ForestTuning.CoverRockClumpChance;
            for (int dz = 0; dz < size; dz++)
                for (int dx = 0; dx < size; dx++)
                {
                    int x = x0 + dx, z = z0 + dz, idx = z * w + x;
                    map.Ground[idx] = ForestGround.Thicket;
                    map.Nav.Cells[idx] = CaveCell.Rock;
                    map.Nav.ChamberGrid[idx] = -1;
                    AddCoverClumpProp(map.Props, propOccupied, rng, x, z, size, rocky);
                    if (InCombatClearingRadius(map.Nav, x, z)) addedCombat++;
                }
            int bx0 = Math.Max(0, x0 - gap), bx1 = Math.Min(w - 1, x0 + size - 1 + gap);
            int bz0 = Math.Max(0, z0 - gap), bz1 = Math.Min(h - 1, z0 + size - 1 + gap);
            for (int z = bz0; z <= bz1; z++) for (int x = bx0; x <= bx1; x++) blocked[z * w + x] = true;
            return true;
        }

        internal static bool IsClumpRingSafe(CaveMap nav, int x0, int z0, int size, bool requireAllWalkable)
        {
            int loX = x0 - 1, hiX = x0 + size, loZ = z0 - 1, hiZ = z0 + size;
            int walkable = 0, transitions = 0;
            bool first = false, prev = false, hasFirst = false;
            void Step(int x, int z)
            {
                bool ok = nav.Walkable(x, z);
                if (ok) walkable++;
                if (!hasFirst) { first = ok; hasFirst = true; }
                else if (ok && !prev) transitions++;
                prev = ok;
            }
            for (int x = loX; x < hiX; x++) Step(x, loZ);
            for (int z = loZ; z < hiZ; z++) Step(hiX, z);
            for (int x = hiX; x > loX; x--) Step(x, hiZ);
            for (int z = hiZ; z > loZ; z--) Step(loX, z);
            if (first && !prev) transitions++;
            return requireAllWalkable ? walkable == 4 * (size + 1) : (walkable > 0 && transitions <= 1);
        }

        static void MarkDiskBlocked(bool[] blocked, int cx, int cz, int radius)
        {
            int w = ForestTuning.Width, h = ForestTuning.Height, r2 = radius * radius;
            int x0 = Math.Max(0, cx - radius), x1 = Math.Min(w - 1, cx + radius);
            int z0 = Math.Max(0, cz - radius), z1 = Math.Min(h - 1, cz + radius);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if ((x - cx) * (x - cx) + (z - cz) * (z - cz) <= r2) blocked[z * w + x] = true;
        }

        static void AddCoverClumpProp(List<ForestProp> props, bool[] occupied, Random rng, int x, int z, int size, bool rocky)
        {
            if (occupied[z * ForestTuning.Width + x]) return;
            double r = rng.NextDouble();
            ForestPropKind kind;
            if (size == 1)
                kind = r < ForestTuning.CoverSingleTreeChance ? (rng.NextDouble() < ForestTuning.PineChance ? ForestPropKind.Pine : ForestPropKind.Tree)
                    : (r < ForestTuning.CoverSingleTreeChance + ForestTuning.CoverSingleBushChance ? ForestPropKind.Bush : ForestPropKind.Rock);
            else if (rocky)
                kind = r < ForestTuning.CoverRockClumpRockChance ? ForestPropKind.Rock
                    : (r < ForestTuning.CoverRockClumpRockChance + ForestTuning.CoverRockClumpBushChance ? ForestPropKind.Bush : (rng.NextDouble() < ForestTuning.PineChance ? ForestPropKind.Pine : ForestPropKind.Tree));
            else
                kind = r < ForestTuning.CoverWoodClumpTreeChance ? (rng.NextDouble() < ForestTuning.PineChance ? ForestPropKind.Pine : ForestPropKind.Tree)
                    : (r < ForestTuning.CoverWoodClumpTreeChance + ForestTuning.CoverWoodClumpBushChance ? ForestPropKind.Bush : ForestPropKind.Rock);

            float minS = kind == ForestPropKind.Bush ? ForestTuning.BushMinScale : (kind == ForestPropKind.Rock ? ForestTuning.RockMinScale : ForestTuning.TreeMinScale);
            float maxS = kind == ForestPropKind.Bush ? ForestTuning.BushMaxScale : (kind == ForestPropKind.Rock ? ForestTuning.RockMaxScale : ForestTuning.TreeMaxScale);
            AddProp(props, occupied, rng, x, z, kind, minS, maxS);
        }

        static bool InCombatClearingRadius(CaveMap nav, int x, int z)
        {
            for (int i = 1; i <= 3; i++)
            {
                var c = nav.Chambers[i];
                if ((x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z) <= c.Radius * c.Radius) return true;
            }
            return false;
        }

        static int CountCombatClearingThicket(ForestMap map)
        {
            int w = map.Nav.Width, h = map.Nav.Height, count = 0;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                    if (map.Ground[z * w + x] == ForestGround.Thicket && InCombatClearingRadius(map.Nav, x, z)) count++;
            return count;
        }

        static void PopulateForestProps(ForestMap map, Random rng, bool[] occupied)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            var nearOpen = new bool[w * h];
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    if (map.Ground[idx] != ForestGround.Thicket) continue;
                    for (int d = 0; d < Dir4.Length; d++) if (map.Nav.Walkable(x + Dir4[d].dx, z + Dir4[d].dz)) { nearOpen[idx] = true; break; }
                    if (!nearOpen[idx] || occupied[idx]) continue;
                    double r = rng.NextDouble();
                    if (r < ForestTuning.EdgeTreeChance) AddProp(map.Props, occupied, rng, x, z, rng.NextDouble() < ForestTuning.PineChance ? ForestPropKind.Pine : ForestPropKind.Tree, ForestTuning.TreeMinScale, ForestTuning.TreeMaxScale);
                    else if (r < ForestTuning.EdgeTreeChance + ForestTuning.EdgeBushChance) AddProp(map.Props, occupied, rng, x, z, ForestPropKind.Bush, ForestTuning.BushMinScale, ForestTuning.BushMaxScale);
                    else if (r < ForestTuning.EdgeTreeChance + ForestTuning.EdgeBushChance + ForestTuning.EdgeRockChance) AddProp(map.Props, occupied, rng, x, z, ForestPropKind.Rock, ForestTuning.RockMinScale, ForestTuning.RockMaxScale);
                }
            for (int gz = 0; gz < h; gz += ForestTuning.TreeGridStep)
                for (int gx = 0; gx < w; gx += ForestTuning.TreeGridStep)
                {
                    int x = gx + rng.Next(ForestTuning.TreeGridStep), z = gz + rng.Next(ForestTuning.TreeGridStep);
                    if (x < w && z < h && map.Ground[z * w + x] == ForestGround.Thicket && !nearOpen[z * w + x] && !occupied[z * w + x])
                        AddProp(map.Props, occupied, rng, x, z, rng.NextDouble() < ForestTuning.PineChance ? ForestPropKind.Pine : ForestPropKind.Tree, ForestTuning.TreeMinScale, ForestTuning.TreeMaxScale);
                }
        }

        // A tree by a bridge could be felled from the deck («Mantén E para talar» standing on the bridge): those become bushes.
        static void KeepTreesOffBridges(ForestMap map)
        {
            int c = ForestTuning.BridgeTreeClearance;
            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                if (!FellingRules.IsFellable(p.Kind)) continue;
                bool near = false;
                for (int dz = -c; dz <= c && !near; dz++)
                    for (int dx = -c; dx <= c && !near; dx++)
                        near = map.At(p.X + dx, p.Z + dz) == ForestGround.Bridge;
                if (!near) continue;
                p.Kind = ForestPropKind.Bush;
                p.Scale = ClampF(p.Scale, ForestTuning.BushMinScale, ForestTuning.BushMaxScale);
            }
        }

        // The existing pathfinding from the entrance with the water closed: what is reached without wading.
        public static CaveFlow DryFlow(ForestMap map)
        {
            var nav = map.Nav;
            var dry = new CaveMap { Width = nav.Width, Height = nav.Height, Cells = (CaveCell[])nav.Cells.Clone() };
            for (int i = 0; i < dry.Cells.Length; i++) if (dry.Cells[i] == CaveCell.Water) dry.Cells[i] = CaveCell.Rock;
            return new CaveFlow(dry, nav.Entrance.X, nav.Entrance.Z, nav.Width * nav.Height);
        }

        // Straight on from each end of every bridge, as wide as its deck, no site wall, fence or cliff.
        public static bool BridgeEndsClear(ForestMap map)
        {
            var bridges = map.SpotsOf(ForestSpotKind.Bridge);
            for (int i = 0; i < bridges.Count; i++)
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    int z = bridges[i].Z;
                    while (map.At(bridges[i].X, z) == ForestGround.Bridge) z += dir;
                    for (int k = 0; k < ForestTuning.BridgeApproachDepth; k++)
                        for (int x = bridges[i].X - ForestTuning.BridgeHalfWidth; x <= bridges[i].X + ForestTuning.BridgeHalfWidth; x++)
                        {
                            var g = map.At(x, z + dir * k);
                            if (g == ForestGround.Building || g == ForestGround.Fence || g == ForestGround.Cliff) return false;
                        }
                }
            return true;
        }

        static void AddProp(List<ForestProp> props, bool[] occupied, Random rng, int x, int z, ForestPropKind kind, float minScale, float maxScale) =>
            AddProp(props, occupied, ForestTuning.Width, rng, x, z, kind, minScale, maxScale);

        internal static void AddProp(List<ForestProp> props, bool[] occupied, int width, Random rng, int x, int z, ForestPropKind kind, float minScale, float maxScale)
        {
            occupied[z * width + x] = true;
            props.Add(new ForestProp { Kind = kind, X = x, Z = z, Scale = Lerp(rng, minScale, maxScale), Turn = (float)(rng.NextDouble() * ForestTuning.FullTurnDegrees) });
        }

        static bool Validate(ForestMap map, Tags tags, CaveFlow flow, int campX, int campZ, int fMinX, int fMaxX, int fMinZ, int fMaxZ)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            float share = CountWalkable(map.Nav) / (float)(w * h);
            if (share < ForestTuning.MinWalkableShare || share > ForestTuning.MaxWalkableShare) return false;
            if (campZ < ForestTuning.CampRequiredMinZ || flow.DistanceAt(campX, campZ) < ForestTuning.MinCampDistance) return false;
            if (tags.Path)
            {
                if (!RoadReachesNorthBorder(map, tags.Bridge)) return false;
                int minSq = ForestTuning.MinCampPathDistance * ForestTuning.MinCampPathDistance;
                for (int z = 0; z < h; z++) for (int x = 0; x < w; x++) if (map.Ground[z * w + x] == ForestGround.Path && (x - campX) * (x - campX) + (z - campZ) * (z - campZ) < minSq) return false;
            }
            for (int i = 0; i < map.Spots.Count; i++) if (flow.DistanceAt(map.Spots[i].X, map.Spots[i].Z) < 0) return false;
            if ((tags.Herbs && map.SpotsOf(ForestSpotKind.Herb).Count < ForestTuning.MinHerbs) || (tags.Trees && map.SpotsOf(ForestSpotKind.Wood).Count < ForestTuning.MinWood)
                || (tags.Rocks && map.SpotsOf(ForestSpotKind.Stone).Count < ForestTuning.MinStone) || (tags.River && map.SpotsOf(ForestSpotKind.Fish).Count < ForestTuning.MinFish)
                || map.SpotsOf(ForestSpotKind.Item).Count < ForestTuning.MinItems || (tags.Farm && map.SpotsOf(ForestSpotKind.Farm).Count < 1) || (tags.Clearing && map.SpotsOf(ForestSpotKind.Clearing).Count < 1)) return false;
            if (tags.Farm)
            {
                var farmSpots = map.SpotsOf(ForestSpotKind.Farm);
                if (farmSpots.Count < 1 || map.At(farmSpots[0].X, farmSpots[0].Z) != ForestGround.Field) return false;
                if (fMaxX >= 0)
                    for (int z = fMinZ; z <= fMaxZ; z++)
                        for (int x = fMinX; x <= fMaxX; x++)
                            if (map.Nav.Walkable(x, z) && flow.DistanceAt(x, z) < 0) return false;
            }
            if (!SiteCatalog.BuildingPropsMatchGrid(map)) return false;
            for (int i = 0; i < map.Props.Count; i++)
                if (SiteCatalog.HasDoor(map.Props[i].Kind))
                {
                    var door = SiteCatalog.DoorCell(map.Props[i]);
                    if (!map.Nav.Walkable(door.X, door.Z) || flow.DistanceAt(door.X, door.Z) < 0) return false;
                }
            if (map.Nav.ChamberAt(campX, campZ) != map.Nav.CoreChamberId) return false;
            if (SiteCatalog.CountOpenCampCells(map) < SiteTuning.MinLairOpenInteriorCells) return false;
            int campItems = 0;
            var itemSpots = map.SpotsOf(ForestSpotKind.Item);
            for (int i = 0; i < itemSpots.Count; i++)
                if (map.Nav.ChamberAt(itemSpots[i].X, itemSpots[i].Z) == map.Nav.CoreChamberId) campItems++;
            if (campItems < ForestTuning.CampItemCount) return false;
            if (!SiteCatalog.HasAtLeastTwoWaysIntoLair(map, campX, campZ)) return false;
            if (tags.Bridge)
            {
                var bridges = map.SpotsOf(ForestSpotKind.Bridge);
                if (bridges.Count < 1) return false;
                for (int i = 0; i < bridges.Count; i++) if (!BridgeSpansWater(map, bridges[i].X, bridges[i].Z)) return false;
                if (!BridgeEndsClear(map)) return false;
                var dry = DryFlow(map); // the bridges are the way: the lair is reached over them, never only by wading
                if (dry.DistanceAt(campX, campZ) < 0) return false;
                for (int i = 0; i < bridges.Count; i++) if (dry.DistanceAt(bridges[i].X, bridges[i].Z) < 0) return false;
            }
            if (CountCombatClearingThicket(map) < ForestTuning.MinCombatClearingThicket) return false;
            CountWoodsAndStandingTrunks(map, out int woodsCells, out int woodsTrunks, out int standingTrunks);
            if (woodsCells < ForestTuning.MinWoodsCells || standingTrunks < ForestTuning.MinStandingTrunks) return false;
            float trunkShare = woodsTrunks / (float)(woodsCells + woodsTrunks);
            if (trunkShare < ForestTuning.MinWoodsTrunkShare || trunkShare > ForestTuning.MaxWoodsTrunkShare) return false;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                    if (map.Nav.Walkable(x, z) && flow.DistanceAt(x, z) < 0) return false;
            return true;
        }

        static void CountNeighbors8(ForestMap map, int x, int z, out int walkable8, out int woods8)
        {
            walkable8 = 0; woods8 = 0;
            for (int i = 0; i < Dir8.Length; i++)
            {
                int nx = x + Dir8[i].dx, nz = z + Dir8[i].dz;
                if (!map.Nav.InBounds(nx, nz)) continue;
                if (map.Nav.Walkable(nx, nz)) walkable8++;
                if (map.Ground[nz * map.Nav.Width + nx] == ForestGround.Woods) woods8++;
            }
        }

        static void CountWoodsAndStandingTrunks(ForestMap map, out int woodsCells, out int woodsTrunks, out int standingTrunks)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            woodsCells = 0; woodsTrunks = 0; standingTrunks = 0;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    var g = map.Ground[z * w + x];
                    if (g == ForestGround.Woods) { woodsCells++; continue; }
                    if (g != ForestGround.Thicket) continue;
                    CountNeighbors8(map, x, z, out int walkable8, out int woods8);
                    if (walkable8 >= ForestTuning.StandingTrunkMinWalkable8)
                    {
                        standingTrunks++;
                        if (woods8 >= ForestTuning.WoodsTrunkMinWoods8) woodsTrunks++;
                    }
                }
        }

        static bool RoadReachesNorthBorder(ForestMap map, bool hasBridge)
        {
            int w = map.Nav.Width, h = map.Nav.Height, sx = map.Nav.Entrance.X, sz = map.Nav.Entrance.Z, northZ = h - ForestTuning.Border - 1;
            bool IsRoad(ForestGround g) => g == ForestGround.Path || g == ForestGround.Bridge || (!hasBridge && g == ForestGround.Shallow);
            if (!IsRoad(map.At(sx, sz))) return false;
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
                    if (visited[idx] || !IsRoad(map.Ground[idx])) continue;
                    visited[idx] = true;
                    queue.Enqueue((nx, nz));
                }
            }
            if (!reachedNorth) return false;
            if (hasBridge)
            {
                var bridges = map.SpotsOf(ForestSpotKind.Bridge);
                for (int i = 0; i < bridges.Count; i++) if (!visited[bridges[i].Z * w + bridges[i].X]) return false;
            }
            return true;
        }

        static bool BridgeSpansWater(ForestMap map, int bx, int bz)
        {
            if (map.At(bx, bz) != ForestGround.Bridge) return false;
            int lx = bx; while (map.At(lx, bz) == ForestGround.Bridge) lx--;
            int rx = bx; while (map.At(rx, bz) == ForestGround.Bridge) rx++;
            var lg = map.At(lx, bz); var rg = map.At(rx, bz);
            return (lg == ForestGround.Deep || lg == ForestGround.Shallow) && (rg == ForestGround.Deep || rg == ForestGround.Shallow);
        }

        static void EnforceBorderAndSync(ForestGround[] ground, CaveMap nav) =>
            EnforceBorderAndSync(ground, nav, ForestTuning.Border);

        internal static void EnforceBorderAndSync(ForestGround[] ground, CaveMap nav, int border)
        {
            int w = nav.Width, h = nav.Height;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    if (x < border || x >= w - border || z < border || z >= h - border) { ground[idx] = ForestGround.Thicket; nav.ChamberGrid[idx] = -1; }
                    var g = ground[idx];
                    var cell = GroundToCell(g); nav.Cells[idx] = cell;
                    if (nav.SeeOver != null) nav.SeeOver[idx] = IsSeeOverGround(g);
                    if (cell == CaveCell.Rock) nav.ChamberGrid[idx] = -1;
                }
        }

        internal static bool IsSeeOverGround(ForestGround g) => g == ForestGround.Deep || g == ForestGround.Fence || g == ForestGround.Cliff;

        internal static CaveCell GroundToCell(ForestGround g) => g == ForestGround.Shallow ? CaveCell.Water :
            (g == ForestGround.Grass || g == ForestGround.Path || g == ForestGround.Bridge || g == ForestGround.Field || g == ForestGround.Trail || g == ForestGround.Woods || g == ForestGround.TallGrass) ? CaveCell.Floor : CaveCell.Rock;

        static void StampTrailDisk(ForestGround[] ground, float cx, float cz, float r)
        {
            int w = ForestTuning.Width, h = ForestTuning.Height;
            int x0 = Math.Max(ForestTuning.Border, (int)Math.Floor(cx - r)), x1 = Math.Min(w - ForestTuning.Border - 1, (int)Math.Ceiling(cx + r));
            int z0 = Math.Max(ForestTuning.Border, (int)Math.Floor(cz - r)), z1 = Math.Min(h - ForestTuning.Border - 1, (int)Math.Ceiling(cz + r));
            float r2 = r * r;
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                if ((x - cx) * (x - cx) + (z - cz) * (z - cz) <= r2)
                {
                    var g = ground[z * w + x];
                    if (g == ForestGround.Thicket || g == ForestGround.Grass) ground[z * w + x] = ForestGround.Trail;
                }
        }

        static void StampPolyline(ForestGround[] ground, List<(float X, float Z)> pts, float radius, ForestGround fill, bool thicketOnly) =>
            StampPolyline(ground, ForestTuning.Width, ForestTuning.Height, ForestTuning.Border, pts, radius, fill, thicketOnly);

        internal static void StampPolyline(ForestGround[] ground, int w, int h, int border, List<(float X, float Z)> pts, float radius, ForestGround fill, bool thicketOnly)
        {
            if (pts == null || pts.Count == 0) return;
            StampDisk(ground, w, h, border, pts[0].X, pts[0].Z, radius, fill, thicketOnly);
            for (int i = 1; i < pts.Count; i++)
            {
                float ax = pts[i - 1].X, az = pts[i - 1].Z, bx = pts[i].X, bz = pts[i].Z;
                int steps = Math.Max(1, (int)Math.Ceiling(Dist(ax, az, bx, bz) / ForestTuning.CurveStep));
                for (int s = 1; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    StampDisk(ground, w, h, border, ax + (bx - ax) * t, az + (bz - az) * t, radius, fill, thicketOnly);
                }
            }
        }

        static void StampDisk(ForestGround[] ground, float cx, float cz, float r, ForestGround fill, bool thicketOnly) =>
            StampDisk(ground, ForestTuning.Width, ForestTuning.Height, ForestTuning.Border, cx, cz, r, fill, thicketOnly);

        internal static void StampDisk(ForestGround[] ground, int w, int h, int border, float cx, float cz, float r, ForestGround fill, bool thicketOnly)
        {
            int x0 = Math.Max(border, (int)Math.Floor(cx - r)), x1 = Math.Min(w - border - 1, (int)Math.Ceiling(cx + r));
            int z0 = Math.Max(border, (int)Math.Floor(cz - r)), z1 = Math.Min(h - border - 1, (int)Math.Ceiling(cz + r));
            float r2 = r * r;
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                if ((x - cx) * (x - cx) + (z - cz) * (z - cz) <= r2 && (!thicketOnly || ground[z * w + x] == ForestGround.Thicket)) ground[z * w + x] = fill;
        }

        static bool TouchesGround(ForestGround[] ground, int x, int z, ForestGround target) =>
            TouchesGround(ground, ForestTuning.Width, ForestTuning.Height, x, z, target);

        internal static bool TouchesGround(ForestGround[] ground, int w, int h, int x, int z, ForestGround target)
        {
            for (int i = 0; i < Dir4.Length; i++) { int nx = x + Dir4[i].dx, nz = z + Dir4[i].dz; if (nx >= 0 && nx < w && nz >= 0 && nz < h && ground[nz * w + nx] == target) return true; }
            return false;
        }

        static bool FindFreeAdjacentThicket(ForestGround[] ground, bool[] occupied, int x, int z, out int rx, out int rz) =>
            FindFreeAdjacentThicket(ground, ForestTuning.Width, ForestTuning.Height, occupied, x, z, out rx, out rz);

        internal static bool FindFreeAdjacentThicket(ForestGround[] ground, int w, int h, bool[] occupied, int x, int z, out int rx, out int rz)
        {
            for (int i = 0; i < Dir4.Length; i++) { int nx = x + Dir4[i].dx, nz = z + Dir4[i].dz; if (nx >= 0 && nx < w && nz >= 0 && nz < h && ground[nz * w + nx] == ForestGround.Thicket && !occupied[nz * w + nx]) { rx = nx; rz = nz; return true; } }
            rx = rz = -1; return false;
        }

        internal static bool Spaced(List<(int X, int Z)> used, int x, int z, int minSq) { for (int i = 0; i < used.Count; i++) { int dx = used[i].X - x, dz = used[i].Z - z; if (dx * dx + dz * dz < minSq) return false; } return true; }
        internal static int CountWalkable(CaveMap nav) { int n = 0; for (int i = 0; i < nav.Cells.Length; i++) if (nav.Cells[i] != CaveCell.Rock) n++; return n; }
        static int CountOpenWalkable(ForestMap map) { int n = 0; for (int i = 0; i < map.Nav.Cells.Length; i++) if (map.Nav.Cells[i] != CaveCell.Rock && map.Ground[i] != ForestGround.Woods) n++; return n; }
        static int CountGroundWalkable(ForestGround[] ground) { int n = 0; for (int i = 0; i < ground.Length; i++) if (GroundToCell(ground[i]) != CaveCell.Rock) n++; return n; }
        internal static void Shuffle<T>(List<T> list, Random rng) { for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = list[i]; list[i] = list[j]; list[j] = t; } }
        internal static bool Eq(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        internal static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        internal static float ClampF(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        internal static float Dist(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
        internal static float Lerp(Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }
}
