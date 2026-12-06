using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    /// <summary>
    /// Named tuning constants for the rolling-hills meadow map generator.
    /// </summary>
    public static class MeadowTuning
    {
        public const int MeadowMinSize = 160, MeadowMaxSize = 240;
        public const int DefaultWidth = 140, DefaultHeight = 140;
        public const int Border = 3, MaxAttempts = 16, RetrySeedStep = 7919;
        public const int SizeSeedPrime = 1103515245, SizeSeedSalt = 54321;
        public const float CellSize = 1f;
        public const float CliffMaxScale = 2.0f, GrassAttemptMaxScale = 3.0f;

        // Openness and elevation guarantees
        public const float MinWalkableShare = 0.75f;
        public const float MinHeightRange = 6.0f, MaxHeightRange = 10.0f;
        public const float TargetMinHeightRange = 7.5f, TargetMaxHeightRange = 8.7f;
        public const float HeightRangeSafeLow = 6.15f, HeightRangeSafeHigh = 9.9f;
        public const float HeightClampLowTarget = 7.6f, HeightClampHighTarget = 9.2f;
        public const float WaterLevelEpsilon = 1e-4f;

        // Entrance, camp hollow, and patrols
        public const int BaseEntranceMinX = 58, BaseEntranceMaxX = 82, EntranceMinZ = 9, EntranceMaxZ = 12, EntranceRadius = 6;
        public const int BaseCampMinX = 28, BaseCampMaxX = 112, BaseCampMinZ = 120, BaseCampMaxZ = 125, CampRadius = 9, BaseMinCampDistance = 100;
        public const int BaseCampCandidates = 24, CampHollowRadius = 15, CampStreamClearance = 20;
        public const float CampHollowDepth = 2.2f, CampHollowMaxDepth = 4.0f, CampHollowTargetRimRise = 2.1f;
        public const float CampStreamPenalty = 4.0f;
        public const int CampHollowRingInner = 11, CampHollowRingOuter = 18;
        public const float CampHollowMinRimRise = 0.25f;
        public const int LairBorderMargin = 2, PathLairClearance = 4, PatrolLairPad = 7, RuinsLairPad = 10;
        public const int ClearingLairPad = 12, CliffLairPad = 8, PropLairPad = 3, LairBlendRadius = 5;
        public const int CampHollowLairRadiusPad = 4, CampHollowLairRimInset = 3;
        public const float LairFlattenCenterBias = 0.25f, CampApproachOuterDist = 18.5f;

        public const int BasePatrolLeftMinX = 20, BasePatrolLeftMaxX = 58, BasePatrolRightMinX = 82, BasePatrolRightMaxX = 120;
        public const int BasePatrolSouthMinZ = 22, BasePatrolSouthMaxZ = 66, BasePatrolNorthMinZ = 74, BasePatrolNorthMaxZ = 108;
        public const int PatrolEntranceClearance = 16, PatrolCampClearance = 18, PatrolStreamClearance = 10, PatrolFarmPad = 7;
        public const int PatrolRadius = 7, BasePatrolCandidates = 28, PatrolFallbackStep = 4;
        public const float PatrolVantageMinElevation = 1.5f;
        public const int PatrolVantageMinDist = 8, PatrolVantageMaxDist = 34, PatrolVantageStep = 3;
        public const int PatrolVantageProbeDist = 18, PatrolVantageProbeDirs = 8;
        public const float PatrolVantageWeight = 1.5f;

        // Smooth variable stream valley and ford
        public const float BaseStreamBaseMinZ = 52f, BaseStreamBaseMaxZ = 82f, BaseStreamMinZ = 38f, BaseStreamMaxZ = 94f;
        public const float BaseStreamMaxTilt = 36f;
        public const float StreamWaveAmpMin = 5.5f, StreamWaveAmpMax = 9.0f;
        public const float StreamWaveFreq = 0.044f, StreamWaveMainRatio = 0.72f, StreamWaveSecondRatio = 0.28f, StreamWaveSecondFreqMul = 1.85f;
        public const float StreamWaterHalfWidth = 1.45f;
        public const int StreamSouthHalf = 1, StreamNorthHalf = 1;
        public const float StreamValleyHalfWidthMin = 11f, StreamValleyHalfWidthMax = 19f;
        public const float StreamValleyDepthMin = 1.9f, StreamValleyDepthMax = 3.3f;
        public const float StreamValleyWidthFreq = 0.028f, StreamValleyDepthFreq = 0.034f;
        public const int StreamDistCacheRadius = 22, StreamBlendRadius = 6;
        public const int FordHalfWidth = 2, BaseFordMinX = 24, BaseFordMaxX = 116, FordNoPathEdgeInset = 12;
        public const int FordApproachDepth = 4, FordFlatHalf = 3, FordBlendSpan = 8;

        // Dirt road
        public const float PathRadius = 1.5f;
        public const int BasePathStartStraight = 8, BasePathSideMargin = 16, PathSideOffset = 26;
        public const int BasePathBandNear = 48, BasePathBandFar = 92;
        public const int BasePathAmpMin = 7, BasePathAmpMax = 16;
        public const float PathWaveCycles = 1.5f, PathDoubleCrossDamp = 0.72f;
        public const int PathMaxBuildRetries = 6, PathDistCacheRadius = 12;
        public const int PathCampClearance = 22, MinCampPathDistance = 16, PathFarmClearance = 5;
        public const int PathCrossingFlatPad = 3, PathCrossingBlendMargin = 7, BasePathCrossingMinX = 16, PathBorderPad = 4;
        public const int PathBlendRadius = 4, PathSmoothWindow = 7;

        // Farm on flat ground (same building/field dimensions as Forest for future mill/farm reuse)
        public const int FarmFieldWidth = 14, FarmFieldHeight = 10, FarmHouseWidth = 6, FarmHouseHeight = 5, FarmGapWidth = 3, FarmHouseGap = 2;
        public const int BaseFarmMinZ = 12, BaseFarmMaxZ = 52, FarmDepthStep = 2, FarmXStep = 2;
        public const int FarmEntranceSideOffset = 4, FarmEntranceClearance = 8;
        public const int FarmStreamClearance = 11, FarmStreamPad = 4;
        public const float FarmRoadClearance = 7.0f, FarmMaxWaterStepSlope = 0.34f, FarmMinWaterStepHeadroom = 1.0f;
        public const int FarmHouseZOffset = 2, FarmBlendRadius = 5, FarmBorderMargin = 5, FencePostStep = 2;

        // Hilltop ruins
        public const int BaseRuinsBorderMargin = 16, BaseRuinsMinZ = 24, BaseRuinsMaxZ = 110, RuinsSampleStep = 2;
        public const int RuinsEntranceClearance = 20, RuinsCampClearance = 22, RuinsPatrolClearance = 14, RuinsClearingClearance = 14;
        public const int RuinsFarmPad = 10, RuinsStreamClearance = 15, RuinsPathClearance = 9, RuinsRelaxClearanceDelta = 4;
        public const int RuinsHillRadius = 12, RuinsPadRadius = 6, RuinsBlendRadius = 4, RuinsMinBuildingCells = 8;
        public const float RuinsHillBoost = 1.8f, RuinsMinRelativeHeight = 0.5f, RuinsTargetRelativeHeight = 0.62f, RuinsMaxExtraBoost = 3.5f;

        // Side clearing
        public const int ClearingRadius = 7, BaseClearingBorderMargin = 16, BaseClearingMinZ = 24, BaseClearingMaxZ = 110, BaseClearingAttempts = 64, ClearingFallbackStep = 4;
        public const int ClearingLandmarkClearance = 18, ClearingStreamClearance = 12, ClearingFarmPad = 12, ClearingRuinsClearance = 18, ClearingPathClearance = 11;
        public const int ClearingBlendRadius = 4, ClearingRelaxDelta = 3, PropClearingPad = 2, ClearingPoiBorderPad = 2, TallGrassClearingRectPad = 1;

        // Cliff bands (bluffs)
        public const int BaseMinCliffBands = 2, BaseMaxCliffBands = 4, MinCliffBandCells = 10;
        public const int CliffBorderMargin = 11, CliffMinHalfLen = 7, CliffMaxHalfLen = 11, CliffFallbackHalfLen = 6, CliffMinFallbackHalfLen = 5;
        public const float CliffThicknessHalf = 1.05f, CliffArcStep = 0.5f, CliffMaxCurvature = 2.4f;
        public const int CliffSeparation = 7, CliffGradientSpan = 4, CliffSampleStep = 4, CliffTopShuffleMin = 24;
        public const float CliffMinGradient = 0.005f, CliffReachPad = 3f;
        public const float CliffScarpHalfDrop = 1.3f, CliffScarpTransition = 1.5f, CliffScarpFadeSpan = 11f;
        public const float CliffEndTaperInset = 3f, CliffEndTaperSpan = 9f;
        public const int CliffEntranceClearance = 16, CliffCampClearance = 18, CliffPatrolClearance = 12, CliffClearingClearance = 11;
        public const int CliffFarmPad = 8, CliffRuinsPad = 9, CliffStreamClearance = 8, CliffPathClearance = 6;

        // Tall grass patches and camp hidden approach
        public const float MinTallGrassShare = 0.12f, MaxTallGrassShare = 0.20f;
        public const float TargetMinTallGrassShare = 0.145f, TargetMaxTallGrassShare = 0.175f, HardMaxTallGrassShare = 0.195f;
        public const int CampApproachMaxDist = 20, CampApproachMinDist = 7, CampApproachBlobRadius = 5, CampApproachMinCells = 12, CampApproachTargetCells = 24;
        public const float CampApproachStartDist = 17.5f, CampApproachMidDist = 13.5f, CampApproachEndDist = 10.0f;
        public const float CampApproachAltAngle1 = 0.6f, CampApproachAltAngle2 = 1.2f, CampApproachAltAngle3 = 1.8f, CampApproachAltAngle4 = 2.4f, CampApproachAltAngleBack = 3.14159265f;
        public const int TallGrassMinRadius = 6, TallGrassMaxRadius = 10;
        public const int TallGrassPatchSpacing = 12, TallGrassFallbackSpacing = 7, TallGrassThirdSpacing = 4;
        public const int TallGrassEntranceClearance = 6, TallGrassCampCoreClearance = 6, TallGrassClearingClearance = 8, TallGrassFarmPad = 2, TallGrassRuinsPad = 6;
        public const float TallGrassNoiseA1 = 0.16f, TallGrassNoiseA2 = 0.10f;
        public const int BaseTallGrassMaxPatchAttempts = 260;

        // Sparse lone trees, rock clusters, and border props (no pines in meadow)
        public const int BaseLoneTreeTargetMin = 24, BaseLoneTreeTargetMax = 32, LoneTreeSpacing = 10, LoneTreeFallbackSpacing = 7;
        public const int BaseRockClusterTargetMin = 9, BaseRockClusterTargetMax = 14, RockClusterMinCells = 2, RockClusterMaxCells = 4;
        public const int RockClusterSpacing = 14, RockClusterFallbackSpacing = 9;
        public const int PropLandmarkClearance = 6, PropStreamClearance = 3, PropPathClearance = 3, PropCliffClearance = 3, PropFarmPad = 3, PropRuinsPad = 7, PropMutualClearance = 3;
        public const float PropExtremeHeightMargin = 0.25f;
        public const double BorderTreeChance = 0.30, BorderBushChance = 0.14, BorderRockChance = 0.08;
        public const int BorderGridStep = 3;

        // Resource spot preferences
        public const float HerbTallGrassShare = 0.60f;
        public const int SpotKindCount = 12;

        [ThreadStatic] static int activeWidth;
        [ThreadStatic] static int activeHeight;

        public static int Width => activeWidth > 0 ? activeWidth : DefaultWidth;
        public static int Height => activeHeight > 0 ? activeHeight : DefaultHeight;

        internal static (int W, int H) EnterSize(int width, int height)
        {
            var prev = (activeWidth, activeHeight);
            activeWidth = width;
            activeHeight = height;
            return prev;
        }

        internal static void ExitSize((int W, int H) prev)
        {
            activeWidth = prev.W;
            activeHeight = prev.H;
        }

        static int ScaleX(int baseline, int width) => (int)Math.Round(baseline * (width / (double)DefaultWidth));
        static int ScaleZ(int baseline, int height) => (int)Math.Round(baseline * (height / (double)DefaultHeight));
        static float ScaleZF(float baseline, int height) => baseline * (height / (float)DefaultHeight);

        public static int EntranceMinX => ScaleX(BaseEntranceMinX, Width);
        public static int EntranceMaxX => ScaleX(BaseEntranceMaxX, Width);
        public static int CampMinX => ScaleX(BaseCampMinX, Width);
        public static int CampMaxX => ScaleX(BaseCampMaxX, Width);
        public static int CampMinZ => ScaleZ(BaseCampMinZ, Height);
        public static int CampMaxZ => ScaleZ(BaseCampMaxZ, Height);
        public static int MinCampDistance => MinCampDistanceFor(Height);
        public static int CampCandidates => ForestTuning.ScaleAreaCount(BaseCampCandidates, Width, Height, DefaultWidth, DefaultHeight, CliffMaxScale);
        public static int PatrolLeftMinX => ScaleX(BasePatrolLeftMinX, Width);
        public static int PatrolLeftMaxX => ScaleX(BasePatrolLeftMaxX, Width);
        public static int PatrolRightMinX => ScaleX(BasePatrolRightMinX, Width);
        public static int PatrolRightMaxX => ScaleX(BasePatrolRightMaxX, Width);
        public static int PatrolSouthMinZ => ScaleZ(BasePatrolSouthMinZ, Height);
        public static int PatrolSouthMaxZ => ScaleZ(BasePatrolSouthMaxZ, Height);
        public static int PatrolNorthMinZ => ScaleZ(BasePatrolNorthMinZ, Height);
        public static int PatrolNorthMaxZ => ScaleZ(BasePatrolNorthMaxZ, Height);
        public static int PatrolCandidates => ForestTuning.ScaleAreaCount(BasePatrolCandidates, Width, Height, DefaultWidth, DefaultHeight, CliffMaxScale);

        public static float StreamBaseMinZ => ScaleZF(BaseStreamBaseMinZ, Height);
        public static float StreamBaseMaxZ => ScaleZF(BaseStreamBaseMaxZ, Height);
        public static float StreamMinZ => ScaleZF(BaseStreamMinZ, Height);
        public static float StreamMaxZ => ScaleZF(BaseStreamMaxZ, Height);
        public static float StreamMaxTilt => ScaleZF(BaseStreamMaxTilt, Height);
        public static int FordMinX => ScaleX(BaseFordMinX, Width);
        public static int FordMaxX => ScaleX(BaseFordMaxX, Width);

        public static int PathStartStraight => ScaleZ(BasePathStartStraight, Height);
        public static int PathMidSplit => Width / 2;
        public static int PathSideMargin => ScaleX(BasePathSideMargin, Width);
        public static int PathBandNear => ScaleX(BasePathBandNear, Width);
        public static int PathBandFar => ScaleX(BasePathBandFar, Width);
        public static int PathAmpMin => ScaleX(BasePathAmpMin, Width);
        public static int PathAmpMax => ScaleX(BasePathAmpMax, Width);
        public static int PathCrossingMinX => ScaleX(BasePathCrossingMinX, Width);
        public static int PathCrossingMaxX => Width - 1 - ScaleX(BasePathCrossingMinX, Width);

        public static int FarmMinZ => ScaleZ(BaseFarmMinZ, Height);
        public static int FarmMaxZ => ScaleZ(BaseFarmMaxZ, Height);
        public static int RuinsBorderMargin => ScaleX(BaseRuinsBorderMargin, Width);
        public static int RuinsMinZ => ScaleZ(BaseRuinsMinZ, Height);
        public static int RuinsMaxZ => ScaleZ(BaseRuinsMaxZ, Height);
        public static int ClearingBorderMargin => ScaleX(BaseClearingBorderMargin, Width);
        public static int ClearingMinZ => ScaleZ(BaseClearingMinZ, Height);
        public static int ClearingMaxZ => ScaleZ(BaseClearingMaxZ, Height);
        public static int ClearingAttempts => ForestTuning.ScaleAreaCount(BaseClearingAttempts, Width, Height, DefaultWidth, DefaultHeight, CliffMaxScale);

        public static int MinCliffBands => MinCliffBandsFor(Width, Height);
        public static int MaxCliffBands => MaxCliffBandsFor(Width, Height);
        public static int TallGrassMaxPatchAttempts => ForestTuning.ScaleFullAreaBudget(BaseTallGrassMaxPatchAttempts, Width, Height, DefaultWidth, DefaultHeight, GrassAttemptMaxScale);
        public static int LoneTreeTargetMin => ForestTuning.ScaleAreaCount(BaseLoneTreeTargetMin, Width, Height, DefaultWidth, DefaultHeight, ForestTuning.SpotMaxScale);
        public static int LoneTreeTargetMax => ForestTuning.ScaleAreaCount(BaseLoneTreeTargetMax, Width, Height, DefaultWidth, DefaultHeight, ForestTuning.SpotMaxScale);
        public static int RockClusterTargetMin => ForestTuning.ScaleAreaCount(BaseRockClusterTargetMin, Width, Height, DefaultWidth, DefaultHeight, ForestTuning.SpotMaxScale);
        public static int RockClusterTargetMax => ForestTuning.ScaleAreaCount(BaseRockClusterTargetMax, Width, Height, DefaultWidth, DefaultHeight, ForestTuning.SpotMaxScale);

        public static int MinCampDistanceFor(int height) => ScaleZ(BaseMinCampDistance, height);
        public static int MinCliffBandsFor(int width, int height) => ForestTuning.ScaleAreaCount(BaseMinCliffBands, width, height, DefaultWidth, DefaultHeight, CliffMaxScale);
        public static int MaxCliffBandsFor(int width, int height) => ForestTuning.ScaleAreaCount(BaseMaxCliffBands, width, height, DefaultWidth, DefaultHeight, CliffMaxScale);
    }

    /// <summary>
    /// Pure procedural generator for rolling-hills meadow maps with real terrain relief, cliff bluffs,
    /// tall grass stealth patches, smooth valley streams, hilltop ruins, and flat-graded farms.
    /// </summary>
    public static class MeadowGenerator
    {
        struct Tags { public bool Path, Stream, Farm, Ruins, Clearing, Herbs, Rocks, Fort, Mill, Wagon; }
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
        /// [MeadowMinSize, MeadowMaxSize] from the public seed alone.
        /// </summary>
        public static (int Width, int Height) SizeFor(int publicSeed)
        {
            int minHalf = MeadowTuning.MeadowMinSize / 2;
            int maxHalf = MeadowTuning.MeadowMaxSize / 2;
            int mixed = unchecked(publicSeed * MeadowTuning.SizeSeedPrime ^ MeadowTuning.SizeSeedSalt);
            if (mixed == int.MinValue) mixed = 0;
            var rng = new Random(mixed);
            int w = rng.Next(minHalf, maxHalf + 1) * 2;
            int h = rng.Next(minHalf, maxHalf + 1) * 2;
            return (w, h);
        }

        static readonly float[] CampApproachAngles =
        {
            0f,
            MeadowTuning.CampApproachAltAngle1, -MeadowTuning.CampApproachAltAngle1,
            MeadowTuning.CampApproachAltAngle2, -MeadowTuning.CampApproachAltAngle2,
            MeadowTuning.CampApproachAltAngle3, -MeadowTuning.CampApproachAltAngle3,
            MeadowTuning.CampApproachAltAngle4, -MeadowTuning.CampApproachAltAngle4,
            MeadowTuning.CampApproachAltAngleBack,
        };

        static readonly float[] CampApproachDists =
        {
            MeadowTuning.CampApproachOuterDist,
            MeadowTuning.CampApproachStartDist,
            MeadowTuning.CampApproachMidDist,
            MeadowTuning.CampApproachEndDist,
        };

        public static ForestMap Generate(IReadOnlyList<string> provides, int seed) =>
            Generate(provides, seed, out _, out _, null, null, null, null);

        /// <summary>
        /// Generates a meadow map and reports whether validation passed and how many attempts were used.
        /// </summary>
        public static ForestMap Generate(IReadOnlyList<string> provides, int seed, out bool valid, out int attempts) =>
            Generate(provides, seed, out valid, out attempts, null, null, null, null);

        public static ForestMap Generate(IReadOnlyList<string> provides, int seed, out bool valid, out int attempts,
            FarmSiteKind? farmSiteOverride, RuinsSiteKind? ruinsSiteOverride = null, LairSiteKind? lairSiteOverride = null,
            ClearingSiteKind? clearingSiteOverride = null)
        {
            var tags = ParseTags(provides);
            var (w, h) = SizeOverride ?? SizeFor(seed);
            var prevMeadow = MeadowTuning.EnterSize(w, h);
            var prevForest = ForestTuning.EnterSize(w, h, MeadowTuning.DefaultWidth, MeadowTuning.DefaultHeight);
            try
            {
                ForestMap last = null;
                valid = false;
                attempts = 0;
                for (int attempt = 0; attempt < MeadowTuning.MaxAttempts; attempt++)
                {
                    attempts = attempt + 1;
                    last = BuildOnce(tags, seed, unchecked(seed + attempt * MeadowTuning.RetrySeedStep),
                        farmSiteOverride, ruinsSiteOverride, lairSiteOverride, clearingSiteOverride, out valid);
                    if (valid) return last;
                }
                return last;
            }
            finally
            {
                ForestTuning.ExitSize(prevForest);
                MeadowTuning.ExitSize(prevMeadow);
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
                if (ForestGenerator.Eq(tag, "path")) t.Path = true;
                else if (ForestGenerator.Eq(tag, "stream")) t.Stream = true;
                else if (ForestGenerator.Eq(tag, "farm")) t.Farm = true;
                else if (ForestGenerator.Eq(tag, "ruins")) t.Ruins = true;
                else if (ForestGenerator.Eq(tag, "clearing")) t.Clearing = true;
                else if (ForestGenerator.Eq(tag, "herbs")) t.Herbs = true;
                else if (ForestGenerator.Eq(tag, "rocks")) t.Rocks = true;
                else if (ForestGenerator.Eq(tag, "fort")) t.Fort = true;
                // A recipe that names one building forces that site, so the notice matches the map.
                else if (ForestGenerator.Eq(tag, "mill")) t.Mill = t.Farm = true;
                else if (ForestGenerator.Eq(tag, "wagon")) t.Wagon = t.Clearing = true;
            }
            return t;
        }

        static ForestMap BuildOnce(Tags tags, int publicSeed, int rngSeed,
            FarmSiteKind? farmSiteOverride, RuinsSiteKind? ruinsSiteOverride, LairSiteKind? lairSiteOverride,
            ClearingSiteKind? clearingSiteOverride, out bool valid)
        {
            int w = MeadowTuning.Width, h = MeadowTuning.Height, total = w * h;
            var rng = new Random(rngSeed);
            var ground = new ForestGround[total];
            var chamberGrid = new int[total];
            for (int i = 0; i < total; i++) { ground[i] = ForestGround.Grass; chamberGrid[i] = -1; }

            var nav = new CaveMap
            {
                Seed = publicSeed,
                Width = w,
                Height = h,
                CellSize = MeadowTuning.CellSize,
                Cells = new CaveCell[total],
                Biomes = new CaveBiome[total],
                ChamberGrid = chamberGrid,
                Heights = new float[total],
                SeeOver = new bool[total],
                EntranceFacing = (0, 1),
                HasStream = tags.Stream,
                Relief = true,
            };
            var map = new ForestMap { Seed = publicSeed, Nav = nav, Ground = ground };

            // 1. Seeded smooth value-noise height field.
            Relief.FillHeightField(nav, ReliefTuning.MeadowProfile, rngSeed);

            // 2. Entrance, smooth tilted/meandering stream curve, camp, road, ford, and farm.
            int entX = rng.Next(MeadowTuning.EntranceMinX, MeadowTuning.EntranceMaxX + 1);
            int entZ = rng.Next(MeadowTuning.EntranceMinZ, MeadowTuning.EntranceMaxZ + 1);
            nav.Entrance = (entX, entZ);

            float[] streamCenterZ = tags.Stream ? BuildStreamCurve(rng) : null;
            float valleyWidthPhase = (float)(rng.NextDouble() * Math.PI * 2);
            float valleyDepthPhase = (float)(rng.NextDouble() * Math.PI * 2);

            var (campX, campZ) = PickCampInNaturalHollow(nav, rng, streamCenterZ);

            var lairKind = SiteCatalog.PickLairSite(publicSeed, tags.Fort, lairSiteOverride);
            map.LairSite = lairKind;
            var lairPlan = SiteCatalog.BuildLairSite(lairKind, large: true, tightHeight: false,
                mirrorX: campX < MeadowTuning.PathMidSplit, rng);
            int lairMargin = MeadowTuning.Border + MeadowTuning.LairBorderMargin;
            int lMinX = ForestGenerator.Clamp(campX - lairPlan.FarmSpotX, lairMargin, w - lairMargin - lairPlan.Width);
            int lMinZ = ForestGenerator.Clamp(campZ - lairPlan.FarmSpotZ, lairMargin, h - lairMargin - lairPlan.Height);
            int lMaxX = lMinX + lairPlan.Width - 1;
            int lMaxZ = lMinZ + lairPlan.Height - 1;
            campX = lMinX + lairPlan.FarmSpotX;
            campZ = lMinZ + lairPlan.FarmSpotZ;

            int minEastPathX = Math.Max(Math.Max(campX + MeadowTuning.PathSideOffset, MeadowTuning.PathBandFar), lMaxX + MeadowTuning.PathLairClearance + 2);
            int maxWestPathX = Math.Min(Math.Min(campX - MeadowTuning.PathSideOffset, MeadowTuning.PathBandNear), lMinX - MeadowTuning.PathLairClearance - 2);
            int pathTopX = campX < MeadowTuning.PathMidSplit
                ? rng.Next(Math.Min(minEastPathX, w - MeadowTuning.PathSideMargin - 1), w - MeadowTuning.PathSideMargin)
                : rng.Next(MeadowTuning.PathSideMargin, Math.Max(MeadowTuning.PathSideMargin, maxWestPathX) + 1);

            var pathPts = tags.Path
                ? BuildPathCurve(rng, entX, entZ, campX, campZ, pathTopX, streamCenterZ, lMinX, lMaxX, lMinZ, lMaxZ)
                : null;

            int fordX = -1;
            if (tags.Stream)
            {
                if (tags.Path)
                {
                    fordX = FindStreamCrossingX(pathPts, streamCenterZ);
                    FlattenStreamCurveAtFord(streamCenterZ, fordX);
                    StraightenPathAtFord(pathPts, fordX, streamCenterZ[fordX], campX, campZ, lMinX, lMaxX, lMinZ, lMaxZ);
                }
                else
                {
                    fordX = rng.Next(MeadowTuning.FordMinX + MeadowTuning.FordNoPathEdgeInset,
                        MeadowTuning.FordMaxX - MeadowTuning.FordNoPathEdgeInset + 1);
                    FlattenStreamCurveAtFord(streamCenterZ, fordX);
                }
            }

            float[] pathDist = tags.Path ? BuildPolylineDistanceCache(pathPts, w, h, MeadowTuning.PathDistCacheRadius) : null;

            int fMinX = -100, fMaxX = -100, fMinZ = -100, fMaxZ = -100;
            (int X, int Z) farmSpot = (0, 0);
            SitePlan farmPlan = null;
            if (tags.Farm)
            {
                var farmKind = SiteCatalog.PickFarmSite(publicSeed, farmSiteOverride ?? (tags.Mill ? FarmSiteKind.Mill : (FarmSiteKind?)null));
                map.FarmSite = farmKind;
                farmPlan = PickFarmSiteAndBounds(rng, farmKind, entX, entZ, streamCenterZ, pathPts, out fMinX, out fMaxX, out fMinZ, out fMaxZ);
            }

            // 3. Macro terrain shaping: variable smooth stream valley and camp hollow.
            float[] streamDist = null;
            if (tags.Stream)
            {
                streamDist = new float[total];
                CarveStreamValley(nav, streamCenterZ, streamDist, valleyWidthPhase, valleyDepthPhase);
            }

            int lairHalfMajor = Math.Max(lairPlan.Width, lairPlan.Height) / 2;
            int hollowRimInner = Math.Max(MeadowTuning.CampHollowRingInner, lairHalfMajor + MeadowTuning.CampHollowLairRimInset);
            int hollowRimOuter = hollowRimInner + (MeadowTuning.CampHollowRingOuter - MeadowTuning.CampHollowRingInner);
            int hollowRadius = Math.Max(MeadowTuning.CampHollowRadius, hollowRimInner + MeadowTuning.CampHollowLairRadiusPad);
            CarveCampHollow(nav, campX, campZ, hollowRadius, hollowRimInner, hollowRimOuter);

            // 4. Patrols, hilltop ruins, and side clearing (all adapting to stream, road, farm, and lair positions).
            bool leftFirst = rng.Next(2) == 0;
            var (p1X, p1Z) = PickPatrolPoint(nav, rng, true, leftFirst, entX, entZ, campX, campZ,
                tags.Farm, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ, streamCenterZ, streamDist);
            var (p2X, p2Z) = PickPatrolPoint(nav, rng, false, !leftFirst, entX, entZ, campX, campZ,
                tags.Farm, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ, streamCenterZ, streamDist);

            (int X, int Z) ruinsCenter = (-100, -100);
            if (tags.Ruins)
            {
                ruinsCenter = PickRuinsHilltop(nav, entX, entZ, campX, campZ, p1X, p1Z, p2X, p2Z,
                    tags.Farm, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ, streamDist, pathDist);
                CarveSmoothDepression(nav, ruinsCenter.X, ruinsCenter.Z, MeadowTuning.RuinsHillRadius, -MeadowTuning.RuinsHillBoost, null);
            }

            (int X, int Z) clearingCenter = (-100, -100);
            SitePlan clearingPlan = null;
            int cMinX = -100, cMaxX = -100, cMinZ = -100, cMaxZ = -100;
            int clearingRadius = Math.Max(MeadowTuning.ClearingRadius, SiteTuning.ClearingMinRadius);
            if (tags.Clearing)
            {
                var clearingKind = SiteCatalog.PickClearingSite(publicSeed, clearingSiteOverride ?? (tags.Wagon ? ClearingSiteKind.WreckedWagon : (ClearingSiteKind?)null));
                map.ClearingSite = clearingKind;
                clearingPlan = SiteCatalog.BuildClearingSite(clearingKind, rng);
                clearingCenter = PickClearingCenter(rng, entX, entZ, campX, campZ, p1X, p1Z, p2X, p2Z,
                    tags.Farm, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ, ruinsCenter, streamDist, pathDist);
                int cMargin = MeadowTuning.Border + MeadowTuning.ClearingPoiBorderPad;
                cMinX = ForestGenerator.Clamp(clearingCenter.X - clearingPlan.Width / 2, cMargin, w - cMargin - clearingPlan.Width);
                cMinZ = ForestGenerator.Clamp(clearingCenter.Z - clearingPlan.Height / 2, cMargin, h - cMargin - clearingPlan.Height);
                cMaxX = cMinX + clearingPlan.Width - 1;
                cMaxZ = cMinZ + clearingPlan.Height - 1;
                clearingCenter = (cMinX + clearingPlan.Width / 2, cMinZ + clearingPlan.Height / 2);
            }

            // Register chambers for Entrance, Patrols, Camp stronghold, and optional Clearing.
            AddChamber(nav, entX, entZ, MeadowTuning.EntranceRadius, DungeonRoomKind.Entrance, true, false);
            AddChamber(nav, p1X, p1Z, MeadowTuning.PatrolRadius, DungeonRoomKind.Combat, true, false);
            AddChamber(nav, p2X, p2Z, MeadowTuning.PatrolRadius, DungeonRoomKind.Combat, true, false);
            var campChamber = new CaveChamber
            {
                Id = nav.Chambers.Count,
                Kind = DungeonRoomKind.Combat,
                PlanRoom = -1,
                X = campX,
                Z = campZ,
                Radius = lairPlan.CampRadius > 0 ? lairPlan.CampRadius : MeadowTuning.CampRadius,
                OnSpine = true,
                DeadEnd = false,
            };
            nav.Chambers.Add(campChamber);
            nav.CoreChamberId = campChamber.Id;
            if (tags.Clearing)
                AddChamber(nav, clearingCenter.X, clearingCenter.Z, clearingRadius, DungeonRoomKind.Safe, false, true);

            // 5. Stamp 2 to 4 cliff bands (bluffs) and apply their uphill/downhill height scarps.
            PlaceCliffBands(nav, ground, rng, entX, entZ, campX, campZ, p1X, p1Z, p2X, p2Z, clearingCenter,
                tags.Farm, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ, ruinsCenter, streamDist, pathDist);

            // 6. Stamp ground features: path, stream + ford, farm, lair stronghold, ruins.
            if (tags.Path)
                ForestGenerator.StampPolyline(ground, w, h, MeadowTuning.Border, pathPts, MeadowTuning.PathRadius, ForestGround.Path, false);

            var streamCells = new List<(int X, int Z)>();
            if (tags.Stream)
            {
                StampStream(ground, streamDist, streamCells);
                StampFordApproaches(ground, fordX, streamCenterZ, tags.Path);
            }

            var propOccupied = new bool[total];
            var farmCells = new List<(int X, int Z)>();
            if (tags.Farm && farmPlan != null)
                farmSpot = SiteCatalog.StampSite(farmPlan, ground, w, h, MeadowTuning.Border, map.Props, propOccupied, rng,
                    fMinX, fMinZ, approachTargetX: -1, clearThicketOnly: false, stampedFootprint: farmCells);

            var lairCells = new List<(int X, int Z)>();
            SiteCatalog.StampSite(lairPlan, ground, w, h, MeadowTuning.Border, map.Props, propOccupied, rng,
                lMinX, lMinZ, approachTargetX: -1, clearThicketOnly: false, stampedFootprint: lairCells);

            var ruinsPadCells = new List<(int X, int Z)>();
            var ruinsBuildingCells = new List<(int X, int Z)>();
            if (tags.Ruins)
            {
                var ruinsKind = SiteCatalog.PickRuinsSite(publicSeed, ruinsSiteOverride);
                map.RuinsSite = ruinsKind;
                StampRuinsSite(ground, map.Props, propOccupied, rng, ruinsKind, ruinsCenter.X, ruinsCenter.Z, ruinsPadCells, ruinsBuildingCells);
            }

            var clearingCells = new List<(int X, int Z)>();
            (int X, int Z) clearingSpot = clearingCenter;
            if (tags.Clearing && clearingPlan != null)
                clearingSpot = SiteCatalog.StampSite(clearingPlan, ground, w, h, MeadowTuning.Border, map.Props, propOccupied, rng,
                    cMinX, cMinZ, approachTargetX: -1, clearThicketOnly: false, stampedFootprint: clearingCells);

            // 7. Closed border, Nav sync, camp chamber interior, and sparse lone trees + rock clusters.
            ForestGenerator.EnforceBorderAndSync(ground, nav, MeadowTuning.Border);
            SiteCatalog.StampLairChamberInterior(lairPlan, nav, lMinX, lMinZ, nav.CoreChamberId);
            ScatterLoneTreesAndRockClusters(map, rng, propOccupied, entX, entZ, campX, campZ, p1X, p1Z, p2X, p2Z,
                clearingCenter, tags.Clearing, cMinX, cMaxX, cMinZ, cMaxZ, tags.Farm, fMinX, fMaxX, fMinZ, fMaxZ,
                lMinX, lMaxX, lMinZ, lMaxZ, ruinsCenter, streamDist, pathDist);

            // 8. Rescale relief, flatten water/farm/lair/ruins/clearing/path, guarantee ruins hilltop & exact walkable step limits.
            if (Relief.WalkableHeightBounds(nav, out float rawMin, out float rawMax) && rawMax - rawMin > ReliefTuning.MinRescaleSpan)
            {
                float targetSpan = ForestGenerator.Lerp(rng, MeadowTuning.TargetMinHeightRange, MeadowTuning.TargetMaxHeightRange);
                Relief.RescaleHeights(nav, rawMin, rawMax - rawMin, 0f, targetSpan);
            }

            var locked = new bool[total];
            float waterH = 0f;
            if (tags.Stream && streamCells.Count > 0)
                waterH = Relief.FlattenWater(nav, streamCells, MeadowTuning.StreamBlendRadius, locked);

            float farmH = 0f;
            if (tags.Farm && farmCells.Count > 0)
            {
                farmH = AverageCellHeight(nav, farmCells);
                if (tags.Stream && streamCells.Count > 0)
                {
                    float minStreamDist = MinFarmToStreamDistance(fMinX, fMaxX, fMaxZ, streamCenterZ);
                    float safeSteps = Math.Max(MeadowTuning.FarmMinWaterStepHeadroom, minStreamDist - MeadowTuning.StreamWaterHalfWidth - 1f);
                    float maxDiff = safeSteps * MeadowTuning.FarmMaxWaterStepSlope;
                    farmH = ForestGenerator.ClampF(farmH, waterH - maxDiff, waterH + maxDiff);
                }
                Relief.FlattenCells(nav, farmCells, farmH, MeadowTuning.FarmBlendRadius, locked);
            }

            float lairH = 0f;
            if (lairCells.Count > 0)
            {
                float centerH = nav.HeightAt(campX, campZ);
                float avgH = AverageCellHeight(nav, lairCells);
                lairH = centerH + (avgH - centerH) * MeadowTuning.LairFlattenCenterBias;
                if (tags.Stream && streamCells.Count > 0)
                {
                    float minStreamDist = MinLairToStreamDistance(lMinX, lMaxX, lMinZ, streamCenterZ);
                    float safeSteps = Math.Max(MeadowTuning.FarmMinWaterStepHeadroom, minStreamDist - MeadowTuning.StreamWaterHalfWidth - 1f);
                    float maxDiff = safeSteps * MeadowTuning.FarmMaxWaterStepSlope;
                    lairH = ForestGenerator.ClampF(lairH, waterH - maxDiff, waterH + maxDiff);
                }
                Relief.FlattenCells(nav, lairCells, lairH, MeadowTuning.LairBlendRadius, locked);
            }

            if (tags.Ruins && ruinsPadCells.Count > 0)
            {
                float targetRuinsH = float.MinValue;
                if (Relief.WalkableHeightBounds(nav, out float curMin, out float curMax))
                {
                    targetRuinsH = curMin + (curMax - curMin) * MeadowTuning.RuinsTargetRelativeHeight;
                    float ruinsAvg = AverageCellHeight(nav, ruinsPadCells);
                    if (ruinsAvg < targetRuinsH)
                    {
                        float extraBoost = Math.Min(MeadowTuning.RuinsMaxExtraBoost, targetRuinsH - ruinsAvg);
                        CarveSmoothDepression(nav, ruinsCenter.X, ruinsCenter.Z, MeadowTuning.RuinsHillRadius, -extraBoost, locked);
                    }
                }
                float padH = Math.Max(AverageCellHeight(nav, ruinsPadCells), targetRuinsH);
                Relief.FlattenCells(nav, ruinsPadCells, padH, MeadowTuning.RuinsBlendRadius, null);
            }

            if (tags.Clearing && clearingCells.Count > 0)
            {
                float clearH = AverageCellHeight(nav, clearingCells);
                if (tags.Farm && farmCells.Count > 0)
                {
                    float dFarm = RectToRectDist(cMinX, cMaxX, cMinZ, cMaxZ, fMinX, fMaxX, fMinZ, fMaxZ);
                    float maxDiff = Math.Max(MeadowTuning.FarmMinWaterStepHeadroom, dFarm - 1f) * MeadowTuning.FarmMaxWaterStepSlope;
                    clearH = ForestGenerator.ClampF(clearH, farmH - maxDiff, farmH + maxDiff);
                }
                if (lairCells.Count > 0)
                {
                    float dLair = RectToRectDist(cMinX, cMaxX, cMinZ, cMaxZ, lMinX, lMaxX, lMinZ, lMaxZ);
                    float maxDiff = Math.Max(MeadowTuning.FarmMinWaterStepHeadroom, dLair - 1f) * MeadowTuning.FarmMaxWaterStepSlope;
                    clearH = ForestGenerator.ClampF(clearH, lairH - maxDiff, lairH + maxDiff);
                }
                if (tags.Stream && streamCells.Count > 0)
                {
                    float minStreamDist = MinRectToStreamDistance(cMinX, cMaxX, cMinZ, cMaxZ, streamCenterZ);
                    float safeSteps = Math.Max(MeadowTuning.FarmMinWaterStepHeadroom, minStreamDist - MeadowTuning.StreamWaterHalfWidth - 1f);
                    float maxDiff = safeSteps * MeadowTuning.FarmMaxWaterStepSlope;
                    clearH = ForestGenerator.ClampF(clearH, waterH - maxDiff, waterH + maxDiff);
                }
                Relief.FlattenCells(nav, clearingCells, clearH, MeadowTuning.ClearingBlendRadius, locked);
            }

            if (tags.Path)
                Relief.FlattenPath(nav, pathPts, MeadowTuning.PathRadius, MeadowTuning.PathBlendRadius, MeadowTuning.PathSmoothWindow, locked);

            Relief.EnforceWalkStepLimits(nav, locked);

            if (Relief.WalkableHeightBounds(nav, out float wMin, out float wMax))
            {
                float span = wMax - wMin;
                if (span > MeadowTuning.HeightRangeSafeHigh)
                {
                    Relief.RescaleHeights(nav, wMin, span, 0f, MeadowTuning.HeightClampHighTarget);
                }
                else if (span < MeadowTuning.HeightRangeSafeLow && span > ReliefTuning.MinRescaleSpan)
                {
                    Relief.RescaleHeights(nav, wMin, span, 0f, MeadowTuning.HeightClampLowTarget);
                    Relief.EnforceWalkStepLimits(nav, locked);
                    if (Relief.WalkableHeightBounds(nav, out wMin, out wMax))
                        Relief.RescaleHeights(nav, wMin, wMax - wMin, 0f, wMax - wMin);
                }
                else if (Math.Abs(wMin) > ReliefTuning.MinRescaleSpan)
                {
                    Relief.RescaleHeights(nav, wMin, span, 0f, span);
                }
            }

            // 9. Tall grass patches (12-20% of walkable cells) + guaranteed hidden approach within 20 cells of Camp.
            PlaceTallGrassPatches(map, rng, entX, entZ, campX, campZ, p2X, p2Z, clearingCenter,
                tags.Clearing, cMinX, cMaxX, cMinZ, cMaxZ, tags.Farm, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ, ruinsCenter);

            // 10. Border props (no pines) and reachability flow.
            ScatterBorderProps(map, rng, propOccupied);
            var flow = new CaveFlow(nav, entX, entZ, total);

            // 11. Landmark and resource spots (single candidate-collection scan across the interior).
            map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Entrance, X = entX, Z = entZ });
            map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Camp, X = campX, Z = campZ });
            map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Patrol, X = p1X, Z = p1Z });
            map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Patrol, X = p2X, Z = p2Z });
            if (tags.Farm) map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Farm, X = farmSpot.X, Z = farmSpot.Z });
            if (tags.Clearing) map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Clearing, X = clearingSpot.X, Z = clearingSpot.Z });

            PlaceAllResourceSpots(map, tags, flow, rng, propOccupied, campX, campZ);

            if (Validate(map, tags, flow, campX, campZ, p1X, p1Z, p2X, p2Z, streamCells, ruinsBuildingCells, lairCells, clearingCells, hollowRimInner, hollowRimOuter))
            {
                var denRng = new Random(unchecked(publicSeed * WolfDenTuning.SeedPrime + WolfDenTuning.DenSalt));
                if (WolfDens.TryPlace(map, propOccupied, denRng, MeadowTuning.Border, () =>
                {
                    var denFlow = new CaveFlow(nav, entX, entZ, total);
                    return Validate(map, tags, denFlow, campX, campZ, p1X, p1Z, p2X, p2Z, streamCells, ruinsBuildingCells, lairCells, clearingCells, hollowRimInner, hollowRimOuter);
                }))
                {
                    flow = new CaveFlow(nav, entX, entZ, total);
                }
            }

            valid = Validate(map, tags, flow, campX, campZ, p1X, p1Z, p2X, p2Z, streamCells, ruinsBuildingCells, lairCells, clearingCells, hollowRimInner, hollowRimOuter);
            return map;
        }

        // ---------- Landmark picking and macro terrain shaping ----------

        static (int X, int Z) PickCampInNaturalHollow(CaveMap nav, Random rng, float[] streamCenterZ)
        {
            int bestX = (MeadowTuning.CampMinX + MeadowTuning.CampMaxX) / 2;
            int bestZ = (MeadowTuning.CampMinZ + MeadowTuning.CampMaxZ) / 2;
            float bestScore = float.MaxValue;
            for (int i = 0; i < MeadowTuning.CampCandidates; i++)
            {
                int cx = rng.Next(MeadowTuning.CampMinX, MeadowTuning.CampMaxX + 1);
                int cz = rng.Next(MeadowTuning.CampMinZ, MeadowTuning.CampMaxZ + 1);
                float ringAvg = AverageRingHeight(nav, cx, cz, MeadowTuning.CampHollowRingInner, MeadowTuning.CampHollowRingOuter, false);
                float score = nav.HeightAt(cx, cz) - ringAvg;
                if (streamCenterZ != null && cz - streamCenterZ[cx] < MeadowTuning.CampStreamClearance)
                    score += MeadowTuning.CampStreamPenalty;
                if (score < bestScore) { bestScore = score; bestX = cx; bestZ = cz; }
            }
            return (bestX, bestZ);
        }

        static void CarveCampHollow(CaveMap nav, int campX, int campZ, int hollowRadius, int rimInner, int rimOuter)
        {
            float rimAvg = AverageRingHeight(nav, campX, campZ, rimInner, rimOuter, false);
            float curRise = rimAvg - nav.HeightAt(campX, campZ);
            float needed = MeadowTuning.CampHollowTargetRimRise - curRise;
            float depth = ForestGenerator.ClampF(needed, MeadowTuning.CampHollowDepth, MeadowTuning.CampHollowMaxDepth);
            CarveSmoothDepression(nav, campX, campZ, hollowRadius, depth, null);
        }

        static (int X, int Z) PickPatrolPoint(CaveMap nav, Random rng, bool southOfStream, bool leftSide,
            int entX, int entZ, int campX, int campZ, bool hasFarm, int fMinX, int fMaxX, int fMinZ, int fMaxZ,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ, float[] streamCenterZ, float[] streamDist)
        {
            int w = nav.Width, h = nav.Height, b = MeadowTuning.Border;
            int bestX = -1, bestZ = -1;
            float bestScore = float.MinValue;

            bool[] tryLeftOrder = { leftSide, !leftSide };
            for (int sidePass = 0; sidePass < tryLeftOrder.Length && bestX < 0; sidePass++)
            {
                int minX = tryLeftOrder[sidePass] ? MeadowTuning.PatrolLeftMinX : MeadowTuning.PatrolRightMinX;
                int maxX = tryLeftOrder[sidePass] ? MeadowTuning.PatrolLeftMaxX : MeadowTuning.PatrolRightMaxX;

                for (int i = 0; i < MeadowTuning.PatrolCandidates; i++)
                {
                    int px = rng.Next(minX, maxX + 1);
                    GetPatrolZRange(southOfStream, streamCenterZ, px, out int zLo, out int zHi);
                    if (zLo > zHi) continue;
                    int pz = rng.Next(zLo, zHi + 1);
                    if (!IsValidPatrolCandidate(px, pz, entX, entZ, campX, campZ, hasFarm, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ, streamDist, w))
                        continue;

                    float score = ScorePatrolCandidate(nav, px, pz, w, h, b);
                    if (score > bestScore) { bestScore = score; bestX = px; bestZ = pz; }
                }

                // Deterministic coarse scan fallback within the side band if random sampling missed a tight pocket.
                if (bestX < 0)
                {
                    for (int px = minX; px <= maxX; px += MeadowTuning.PatrolFallbackStep)
                    {
                        GetPatrolZRange(southOfStream, streamCenterZ, px, out int zLo, out int zHi);
                        for (int pz = zLo; pz <= zHi; pz += MeadowTuning.PatrolFallbackStep)
                        {
                            if (!IsValidPatrolCandidate(px, pz, entX, entZ, campX, campZ, hasFarm, fMinX, fMaxX, fMinZ, fMaxZ, lMinX, lMaxX, lMinZ, lMaxZ, streamDist, w))
                                continue;
                            float score = ScorePatrolCandidate(nav, px, pz, w, h, b);
                            if (score > bestScore) { bestScore = score; bestX = px; bestZ = pz; }
                        }
                    }
                }
            }

            if (bestX < 0)
            {
                bestX = leftSide ? (MeadowTuning.PatrolLeftMinX + MeadowTuning.PatrolLeftMaxX) / 2
                    : (MeadowTuning.PatrolRightMinX + MeadowTuning.PatrolRightMaxX) / 2;
                bestZ = southOfStream ? (MeadowTuning.PatrolSouthMinZ + MeadowTuning.PatrolSouthMaxZ) / 2
                    : (MeadowTuning.PatrolNorthMinZ + MeadowTuning.PatrolNorthMaxZ) / 2;
            }
            return (bestX, bestZ);
        }

        static void GetPatrolZRange(bool southOfStream, float[] streamCenterZ, int px, out int zLo, out int zHi)
        {
            if (southOfStream)
            {
                zLo = MeadowTuning.PatrolSouthMinZ;
                zHi = streamCenterZ != null
                    ? Math.Min(MeadowTuning.PatrolSouthMaxZ, (int)Math.Floor(streamCenterZ[px]) - MeadowTuning.PatrolStreamClearance)
                    : MeadowTuning.PatrolSouthMaxZ;
            }
            else
            {
                zLo = streamCenterZ != null
                    ? Math.Max(MeadowTuning.PatrolNorthMinZ, (int)Math.Ceiling(streamCenterZ[px]) + MeadowTuning.PatrolStreamClearance)
                    : MeadowTuning.PatrolNorthMinZ;
                zHi = MeadowTuning.PatrolNorthMaxZ;
            }
        }

        static bool IsValidPatrolCandidate(int px, int pz, int entX, int entZ, int campX, int campZ,
            bool hasFarm, int fMinX, int fMaxX, int fMinZ, int fMaxZ, int lMinX, int lMaxX, int lMinZ, int lMaxZ,
            float[] streamDist, int w)
        {
            if (ForestGenerator.Dist(px, pz, entX, entZ) < MeadowTuning.PatrolEntranceClearance) return false;
            if (ForestGenerator.Dist(px, pz, campX, campZ) < MeadowTuning.PatrolCampClearance) return false;
            if (hasFarm && px >= fMinX - MeadowTuning.PatrolFarmPad && px <= fMaxX + MeadowTuning.PatrolFarmPad
                && pz >= fMinZ - MeadowTuning.PatrolFarmPad && pz <= fMaxZ + MeadowTuning.PatrolFarmPad)
                return false;
            if (px >= lMinX - MeadowTuning.PatrolLairPad && px <= lMaxX + MeadowTuning.PatrolLairPad
                && pz >= lMinZ - MeadowTuning.PatrolLairPad && pz <= lMaxZ + MeadowTuning.PatrolLairPad)
                return false;
            if (streamDist != null && streamDist[pz * w + px] < MeadowTuning.PatrolStreamClearance) return false;
            return true;
        }

        static float ScorePatrolCandidate(CaveMap nav, int px, int pz, int w, int h, int b)
        {
            float baseH = nav.HeightAt(px, pz);
            float maxRise = 0f;
            int dirs = MeadowTuning.PatrolVantageProbeDirs;
            float dist = MeadowTuning.PatrolVantageProbeDist;
            for (int k = 0; k < dirs; k++)
            {
                double ang = (2.0 * Math.PI * k) / dirs;
                int vx = ForestGenerator.Clamp((int)Math.Round(px + Math.Cos(ang) * dist), b + 2, w - b - 3);
                int vz = ForestGenerator.Clamp((int)Math.Round(pz + Math.Sin(ang) * dist), b + 2, h - b - 3);
                float rise = nav.HeightAt(vx, vz) - baseH;
                if (rise > maxRise) maxRise = rise;
            }
            return maxRise * MeadowTuning.PatrolVantageWeight - baseH;
        }

        static CaveChamber AddChamber(CaveMap nav, int cx, int cz, int radius, DungeonRoomKind kind, bool onSpine, bool deadEnd)
        {
            var c = new CaveChamber
            {
                Id = nav.Chambers.Count,
                Kind = kind,
                PlanRoom = -1,
                X = cx,
                Z = cz,
                Radius = radius,
                OnSpine = onSpine,
                DeadEnd = deadEnd,
            };
            nav.Chambers.Add(c);
            int w = nav.Width, h = nav.Height, r2 = radius * radius;
            int x0 = Math.Max(MeadowTuning.Border, cx - radius), x1 = Math.Min(w - MeadowTuning.Border - 1, cx + radius);
            int z0 = Math.Max(MeadowTuning.Border, cz - radius), z1 = Math.Min(h - MeadowTuning.Border - 1, cz + radius);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    if ((x - cx) * (x - cx) + (z - cz) * (z - cz) <= r2)
                        nav.ChamberGrid[z * w + x] = c.Id;
            return c;
        }

        static void CarveSmoothDepression(CaveMap nav, int cx, int cz, int radius, float depth, bool[] locked)
        {
            int w = nav.Width, h = nav.Height, r2 = radius * radius;
            int x0 = Math.Max(0, cx - radius), x1 = Math.Min(w - 1, cx + radius);
            int z0 = Math.Max(0, cz - radius), z1 = Math.Min(h - 1, cz + radius);
            for (int z = z0; z <= z1; z++)
            {
                int dz = z - cz;
                int dz2 = dz * dz;
                int row = z * w;
                for (int x = x0; x <= x1; x++)
                {
                    int dx = x - cx;
                    int d2 = dx * dx + dz2;
                    if (d2 >= r2) continue;
                    int idx = row + x;
                    if (locked != null && locked[idx]) continue;
                    float t = (float)Math.Sqrt(d2) / radius;
                    float wgt = 1f - Relief.Smoothstep(t);
                    nav.Heights[idx] -= depth * wgt;
                }
            }
        }

        /// <summary>
        /// Carves the stream valley using true Euclidean distance to the smooth float centerline polyline,
        /// with slowly varying width and depth along the stream, and populates streamDist for downstream clearance checks.
        /// </summary>
        static void CarveStreamValley(CaveMap nav, float[] streamCenterZ, float[] streamDist, float widthPhase, float depthPhase)
        {
            int w = nav.Width, h = nav.Height, total = w * h;
            for (int i = 0; i < total; i++) streamDist[i] = float.MaxValue;

            int segCount = w - 1;
            var segDz = new float[segCount];
            var segInvLenSq = new float[segCount];
            var halfW = new float[w];
            var depth = new float[w];

            float halfWSpan = MeadowTuning.StreamValleyHalfWidthMax - MeadowTuning.StreamValleyHalfWidthMin;
            float depthSpan = MeadowTuning.StreamValleyDepthMax - MeadowTuning.StreamValleyDepthMin;
            for (int x = 0; x < w; x++)
            {
                float wWave = 0.5f + 0.5f * (float)Math.Sin(x * MeadowTuning.StreamValleyWidthFreq + widthPhase);
                float dWave = 0.5f + 0.5f * (float)Math.Sin(x * MeadowTuning.StreamValleyDepthFreq + depthPhase);
                halfW[x] = MeadowTuning.StreamValleyHalfWidthMin + halfWSpan * wWave;
                depth[x] = MeadowTuning.StreamValleyDepthMin + depthSpan * dWave;
                if (x < segCount)
                {
                    float dz = streamCenterZ[x + 1] - streamCenterZ[x];
                    segDz[x] = dz;
                    segInvLenSq[x] = 1f / (1f + dz * dz);
                }
            }

            int maxReach = MeadowTuning.StreamDistCacheRadius;
            float maxReachSq = maxReach * maxReach;
            var heights = nav.Heights;

            for (int gx = 0; gx < w; gx++)
            {
                int iMin = Math.Max(0, gx - maxReach - 1);
                int iMax = Math.Min(w - 1, gx + maxReach + 1);
                float minCz = streamCenterZ[iMin];
                float maxCz = minCz;
                for (int i = iMin + 1; i <= iMax; i++)
                {
                    float cz = streamCenterZ[i];
                    if (cz < minCz) minCz = cz;
                    if (cz > maxCz) maxCz = cz;
                }

                int zLo = Math.Max(0, (int)Math.Floor(minCz) - maxReach);
                int zHi = Math.Min(h - 1, (int)Math.Ceiling(maxCz) + maxReach);
                int segStart = Math.Max(0, gx - maxReach - 1);
                int segEnd = Math.Min(segCount - 1, gx + maxReach);

                for (int gz = zLo; gz <= zHi; gz++)
                {
                    float bestDistSq = float.MaxValue;
                    int bestSeg = segStart;
                    float bestU = 0f;

                    for (int i = segStart; i <= segEnd; i++)
                    {
                        float px = gx - i;
                        float pz = gz - streamCenterZ[i];
                        float dz = segDz[i];
                        float u = (px + pz * dz) * segInvLenSq[i];
                        if (u < 0f) u = 0f;
                        else if (u > 1f) u = 1f;
                        float dx = px - u;
                        float rdz = pz - u * dz;
                        float dSq = dx * dx + rdz * rdz;
                        if (dSq < bestDistSq)
                        {
                            bestDistSq = dSq;
                            bestSeg = i;
                            bestU = u;
                        }
                    }

                    if (bestDistSq > maxReachSq) continue;
                    float d = (float)Math.Sqrt(bestDistSq);
                    int idx = gz * w + gx;
                    streamDist[idx] = d;

                    float localHalfW = halfW[bestSeg] + (halfW[bestSeg + 1] - halfW[bestSeg]) * bestU;
                    if (d < localHalfW)
                    {
                        float localDepth = depth[bestSeg] + (depth[bestSeg + 1] - depth[bestSeg]) * bestU;
                        float wgt = 1f - Relief.Smoothstep(d / localHalfW);
                        heights[idx] -= localDepth * wgt;
                    }
                }
            }
        }

        // ---------- Stream, path, farm, ruins, clearing ----------

        static float[] BuildStreamCurve(Random rng)
        {
            int w = MeadowTuning.Width;
            var curve = new float[w];
            float tilt = ForestGenerator.Lerp(rng, -MeadowTuning.StreamMaxTilt, MeadowTuning.StreamMaxTilt);
            float waveAmp = ForestGenerator.Lerp(rng, MeadowTuning.StreamWaveAmpMin, MeadowTuning.StreamWaveAmpMax);

            float margin = Math.Abs(tilt) * 0.5f + waveAmp;
            float loBase = Math.Max(MeadowTuning.StreamBaseMinZ, MeadowTuning.StreamMinZ + margin);
            float hiBase = Math.Min(MeadowTuning.StreamBaseMaxZ, MeadowTuning.StreamMaxZ - margin);
            float baseZ = loBase >= hiBase ? (loBase + hiBase) * 0.5f : ForestGenerator.Lerp(rng, loBase, hiBase);

            float ph1 = (float)(rng.NextDouble() * Math.PI * 2);
            float ph2 = (float)(rng.NextDouble() * Math.PI * 2);
            float invSpan = 1f / (w - 1);

            for (int x = 0; x < w; x++)
            {
                float u = x * invSpan;
                float z = baseZ + (u - 0.5f) * tilt + waveAmp * (
                    MeadowTuning.StreamWaveMainRatio * (float)Math.Sin(x * MeadowTuning.StreamWaveFreq + ph1)
                    + MeadowTuning.StreamWaveSecondRatio * (float)Math.Sin(x * MeadowTuning.StreamWaveFreq * MeadowTuning.StreamWaveSecondFreqMul + ph2));
                curve[x] = ForestGenerator.ClampF(z, MeadowTuning.StreamMinZ, MeadowTuning.StreamMaxZ);
            }
            return curve;
        }

        static void FlattenStreamCurveAtFord(float[] curve, int fordX)
        {
            float target = (float)Math.Round(curve[fordX]);
            int flat = MeadowTuning.FordFlatHalf;
            int blend = MeadowTuning.FordBlendSpan;
            for (int x = 0; x < curve.Length; x++)
            {
                int d = Math.Abs(x - fordX);
                if (d <= flat) curve[x] = target;
                else if (d < flat + blend)
                {
                    float t = (d - flat) / (float)blend;
                    float s = Relief.Smoothstep(t);
                    curve[x] = target + (curve[x] - target) * s;
                }
            }
        }

        static List<(float X, float Z)> BuildPathCurve(Random rng, int entX, int entZ, int campX, int campZ, int topX, float[] streamCenterZ,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ)
        {
            int w = MeadowTuning.Width, h = MeadowTuning.Height, b = MeadowTuning.Border;
            int topZ = h - b - 1, bendZ = entZ + MeadowTuning.PathStartStraight;
            float amp = rng.Next(MeadowTuning.PathAmpMin, MeadowTuning.PathAmpMax + 1) * (rng.Next(2) == 0 ? 1f : -1f);
            float ph = (float)(rng.NextDouble() * Math.PI * 2);

            int span = topZ - bendZ;
            int steps = Math.Max(2, (int)Math.Ceiling(span / ForestTuning.CurveStep));
            float campClearSq = MeadowTuning.PathCampClearance * MeadowTuning.PathCampClearance;
            float minX = b + MeadowTuning.PathBorderPad;
            float maxX = w - b - MeadowTuning.PathBorderPad - 1;

            List<(float X, float Z)> pts = null;
            for (int attempt = 0; attempt <= MeadowTuning.PathMaxBuildRetries; attempt++)
            {
                pts = new List<(float X, float Z)>(steps + MeadowTuning.PathStartStraight + 2);
                for (int z = entZ; z <= bendZ; z++) pts.Add((entX, z));

                for (int i = 1; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float s = t * t * (3f - 2f * t);
                    float pz = bendZ + span * t;
                    float px = entX + (topX - entX) * s
                        + (float)Math.Sin(Math.PI * t) * amp * (float)Math.Sin(MeadowTuning.PathWaveCycles * Math.PI * t + ph);

                    px = PushPathFromCamp(px, pz, campX, campZ, campClearSq, lMinX, lMaxX, lMinZ, lMaxZ);
                    pts.Add((ForestGenerator.ClampF(px, minX, maxX), pz));
                }

                if (streamCenterZ == null || CountStreamCrossings(pts, streamCenterZ) <= 1)
                    break;
                amp *= MeadowTuning.PathDoubleCrossDamp;
            }
            return pts;
        }

        static float PushPathFromCamp(float px, float pz, int campX, int campZ, float campClearSq,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ)
        {
            float cdx = px - campX, cdz = pz - campZ;
            if (cdx * cdx + cdz * cdz < campClearSq)
            {
                float needX = (float)Math.Sqrt(Math.Max(0f, campClearSq - cdz * cdz));
                px = campX < MeadowTuning.PathMidSplit ? Math.Max(px, campX + needX) : Math.Min(px, campX - needX);
            }
            if (pz >= lMinZ - MeadowTuning.PathLairClearance && pz <= lMaxZ + MeadowTuning.PathLairClearance)
            {
                px = campX < MeadowTuning.PathMidSplit
                    ? Math.Max(px, lMaxX + MeadowTuning.PathLairClearance)
                    : Math.Min(px, lMinX - MeadowTuning.PathLairClearance);
            }
            return px;
        }

        static int CountStreamCrossings(List<(float X, float Z)> pts, float[] streamCenterZ)
        {
            int w = MeadowTuning.Width;
            int crossings = 0;
            bool prevAbove = false;
            for (int i = 0; i < pts.Count; i++)
            {
                int xi = ForestGenerator.Clamp((int)Math.Round(pts[i].X), 0, w - 1);
                bool above = pts[i].Z >= streamCenterZ[xi];
                if (i > 0 && above != prevAbove) crossings++;
                prevAbove = above;
            }
            return crossings;
        }

        static int FindStreamCrossingX(List<(float X, float Z)> pts, float[] streamCenterZ)
        {
            int w = MeadowTuning.Width;
            float best = float.MaxValue;
            int bestX = w / 2;
            for (int i = 0; i < pts.Count; i++)
            {
                int xi = ForestGenerator.Clamp((int)Math.Round(pts[i].X), 0, w - 1);
                float d = Math.Abs(pts[i].Z - streamCenterZ[xi]);
                if (d < best) { best = d; bestX = xi; }
            }
            return ForestGenerator.Clamp(bestX, MeadowTuning.PathCrossingMinX, MeadowTuning.PathCrossingMaxX);
        }

        static void StraightenPathAtFord(List<(float X, float Z)> pts, int fordX, float fordZ, int campX, int campZ,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ)
        {
            int w = MeadowTuning.Width, b = MeadowTuning.Border;
            float loFlat = fordZ - MeadowTuning.StreamSouthHalf - MeadowTuning.PathCrossingFlatPad;
            float hiFlat = fordZ + MeadowTuning.StreamNorthHalf + MeadowTuning.PathCrossingFlatPad;
            float margin = MeadowTuning.PathCrossingBlendMargin;
            float campClearSq = MeadowTuning.PathCampClearance * MeadowTuning.PathCampClearance;
            float minX = b + MeadowTuning.PathBorderPad;
            float maxX = w - b - MeadowTuning.PathBorderPad - 1;

            for (int i = 0; i < pts.Count; i++)
            {
                float pz = pts[i].Z;
                float px = pts[i].X;
                if (pz >= loFlat - margin && pz <= hiFlat + margin)
                {
                    float weight;
                    if (pz >= loFlat && pz <= hiFlat) weight = 1f;
                    else
                    {
                        float d = pz < loFlat ? (loFlat - pz) / margin : (pz - hiFlat) / margin;
                        weight = 1f - d * d * (3f - 2f * d);
                    }
                    px = px + (fordX - px) * weight;
                }
                if (pz > hiFlat)
                    px = PushPathFromCamp(px, pz, campX, campZ, campClearSq, lMinX, lMaxX, lMinZ, lMaxZ);
                pts[i] = (ForestGenerator.ClampF(px, minX, maxX), pz);
            }
        }

        static float[] BuildPolylineDistanceCache(List<(float X, float Z)> pts, int w, int h, int radius)
        {
            int total = w * h;
            var dist = new float[total];
            for (int i = 0; i < total; i++) dist[i] = float.MaxValue;
            if (pts == null || pts.Count == 0) return dist;

            float rSq = radius * radius;
            for (int i = 0; i < pts.Count; i++)
            {
                float px = pts[i].X, pz = pts[i].Z;
                int x0 = Math.Max(0, (int)Math.Floor(px) - radius);
                int x1 = Math.Min(w - 1, (int)Math.Ceiling(px) + radius);
                int z0 = Math.Max(0, (int)Math.Floor(pz) - radius);
                int z1 = Math.Min(h - 1, (int)Math.Ceiling(pz) + radius);
                for (int z = z0; z <= z1; z++)
                {
                    float dz = z - pz;
                    float dzSq = dz * dz;
                    int row = z * w;
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x - px;
                        float dSq = dx * dx + dzSq;
                        if (dSq > rSq) continue;
                        int idx = row + x;
                        if (dSq < dist[idx]) dist[idx] = dSq;
                    }
                }
            }
            for (int i = 0; i < total; i++)
                if (dist[i] < float.MaxValue) dist[i] = (float)Math.Sqrt(dist[i]);
            return dist;
        }

        static void StampStream(ForestGround[] ground, float[] streamDist, List<(int X, int Z)> streamCells)
        {
            int w = MeadowTuning.Width, h = MeadowTuning.Height, b = MeadowTuning.Border;
            for (int z = b; z < h - b; z++)
            {
                int row = z * w;
                for (int x = b; x < w - b; x++)
                {
                    int idx = row + x;
                    if (streamDist[idx] <= MeadowTuning.StreamWaterHalfWidth)
                    {
                        ground[idx] = ForestGround.Shallow;
                        streamCells.Add((x, z));
                    }
                }
            }
        }

        static void StampFordApproaches(ForestGround[] ground, int fordX, float[] streamCenterZ, bool hasPath)
        {
            int w = MeadowTuning.Width, h = MeadowTuning.Height, b = MeadowTuning.Border;
            ForestGround bankGround = hasPath ? ForestGround.Path : ForestGround.Trail;
            for (int x = fordX - MeadowTuning.FordHalfWidth; x <= fordX + MeadowTuning.FordHalfWidth; x++)
            {
                if (x < b || x >= w - b) continue;
                int cz = (int)Math.Round(streamCenterZ[x]);
                for (int k = 1; k <= MeadowTuning.FordApproachDepth; k++)
                {
                    int zs = cz - MeadowTuning.StreamSouthHalf - k;
                    int zn = cz + MeadowTuning.StreamNorthHalf + k;
                    if (zs >= b && ground[zs * w + x] == ForestGround.Grass) ground[zs * w + x] = bankGround;
                    if (zn < h - b && ground[zn * w + x] == ForestGround.Grass) ground[zn * w + x] = bankGround;
                }
            }
        }

        static SitePlan PickFarmSiteAndBounds(Random rng, FarmSiteKind farmKind, int entX, int entZ, float[] streamCenterZ,
            List<(float X, float Z)> pathPts, out int minX, out int maxX, out int minZ, out int maxZ)
        {
            int siteSeed = rng.Next();
            var largePlan = SiteCatalog.BuildFarmSite(farmKind, large: true, mirrorX: false, new Random(siteSeed));
            if (TryPickFarmBounds(rng, entX, entZ, streamCenterZ, pathPts, largePlan.Width, largePlan.Height,
                out int farmSide, out minX, out maxX, out minZ, out maxZ))
            {
                return SiteCatalog.BuildFarmSite(farmKind, large: true, mirrorX: farmSide < 0, new Random(siteSeed));
            }

            var compactPlan = SiteCatalog.BuildFarmSite(farmKind, large: false, mirrorX: false, new Random(siteSeed));
            if (TryPickFarmBounds(rng, entX, entZ, streamCenterZ, pathPts, compactPlan.Width, compactPlan.Height,
                out farmSide, out minX, out maxX, out minZ, out maxZ))
            {
                return SiteCatalog.BuildFarmSite(farmKind, large: false, mirrorX: farmSide < 0, new Random(siteSeed));
            }

            // Defensive fallback if an extreme layout left no spacious pocket.
            int w = MeadowTuning.Width;
            int minAllowedX = MeadowTuning.Border + MeadowTuning.FarmBorderMargin;
            int maxAllowedX = w - MeadowTuning.Border - MeadowTuning.FarmBorderMargin - compactPlan.Width;
            farmSide = rng.Next(2) == 0 ? -1 : 1;
            minZ = MeadowTuning.FarmMinZ;
            maxZ = minZ + compactPlan.Height - 1;
            int rawX = farmSide < 0 ? entX - MeadowTuning.FarmEntranceClearance - compactPlan.Width : entX + MeadowTuning.FarmEntranceClearance;
            minX = ForestGenerator.Clamp(rawX, minAllowedX, maxAllowedX);
            maxX = minX + compactPlan.Width - 1;
            farmSide = DetermineFarmGateSide(farmSide, (minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f, pathPts);
            return SiteCatalog.BuildFarmSite(farmKind, large: false, mirrorX: farmSide < 0, new Random(siteSeed));
        }

        static bool TryPickFarmBounds(Random rng, int entX, int entZ, float[] streamCenterZ, List<(float X, float Z)> pathPts,
            int totalW, int totalH, out int farmSide, out int minX, out int maxX, out int minZ, out int maxZ)
        {
            int w = MeadowTuning.Width;
            int minAllowedX = MeadowTuning.Border + MeadowTuning.FarmBorderMargin;
            int maxAllowedX = w - MeadowTuning.Border - MeadowTuning.FarmBorderMargin - totalW;
            int prefSide = rng.Next(2) == 0 ? -1 : 1;
            int[] sideOrder = { prefSide, -prefSide };

            float entClearSq = MeadowTuning.FarmEntranceClearance * MeadowTuning.FarmEntranceClearance;
            float roadClearSq = MeadowTuning.FarmRoadClearance * MeadowTuning.FarmRoadClearance;

            for (int sIdx = 0; sIdx < sideOrder.Length; sIdx++)
            {
                int side = sideOrder[sIdx];
                var validDepths = new List<(int Z, List<int> Xs)>();

                for (int z0 = MeadowTuning.FarmMinZ; z0 <= MeadowTuning.FarmMaxZ; z0 += MeadowTuning.FarmDepthStep)
                {
                    int z1 = z0 + totalH - 1;
                    if (z1 >= MeadowTuning.Height - MeadowTuning.Border - MeadowTuning.FarmBorderMargin) break;
                    List<int> xs = null;
                    for (int x0 = minAllowedX; x0 <= maxAllowedX; x0 += MeadowTuning.FarmXStep)
                    {
                        int x1 = x0 + totalW - 1;
                        int cx = x0 + totalW / 2;
                        if (side < 0 ? cx >= entX - MeadowTuning.FarmEntranceSideOffset : cx <= entX + MeadowTuning.FarmEntranceSideOffset)
                            continue;
                        if (PointToRectDistSq(entX, entZ, x0, x1, z0, z1) < entClearSq)
                            continue;
                        if (streamCenterZ != null && !FarmClearsStream(x0, x1, z1, streamCenterZ))
                            continue;
                        if (pathPts != null && !FarmClearsPath(x0, x1, z0, z1, pathPts, roadClearSq))
                            continue;
                        if (xs == null) xs = new List<int>();
                        xs.Add(x0);
                    }
                    if (xs != null) validDepths.Add((z0, xs));
                }

                if (validDepths.Count > 0)
                {
                    // Pick depth uniformly first so shallow and deeper southern-half placements occur equally often.
                    var chosen = validDepths[rng.Next(validDepths.Count)];
                    int chosenX = chosen.Xs[rng.Next(chosen.Xs.Count)];
                    minX = chosenX;
                    maxX = chosenX + totalW - 1;
                    minZ = chosen.Z;
                    maxZ = chosen.Z + totalH - 1;
                    farmSide = DetermineFarmGateSide(side, (minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f, pathPts);
                    return true;
                }
            }

            farmSide = prefSide;
            minX = maxX = minZ = maxZ = 0;
            return false;
        }

        static bool FarmClearsStream(int x0, int x1, int z1, float[] streamCenterZ)
        {
            int w = MeadowTuning.Width;
            int sx0 = Math.Max(0, x0 - MeadowTuning.FarmStreamPad);
            int sx1 = Math.Min(w - 1, x1 + MeadowTuning.FarmStreamPad);
            float needZ = z1 + MeadowTuning.FarmStreamClearance;
            for (int x = sx0; x <= sx1; x++)
                if (streamCenterZ[x] < needZ) return false;
            return true;
        }

        static bool FarmClearsPath(int x0, int x1, int z0, int z1, List<(float X, float Z)> pathPts, float clearSq)
        {
            float pad = MeadowTuning.FarmRoadClearance;
            for (int i = 0; i < pathPts.Count; i++)
            {
                float pz = pathPts[i].Z;
                if (pz < z0 - pad || pz > z1 + pad) continue;
                if (PointToRectDistSq(pathPts[i].X, pz, x0, x1, z0, z1) < clearSq) return false;
            }
            return true;
        }

        static int DetermineFarmGateSide(int defaultSide, float farmCenterX, float farmCenterZ, List<(float X, float Z)> pathPts)
        {
            if (pathPts == null || pathPts.Count == 0) return defaultSide;
            float bestDz = float.MaxValue;
            float roadX = farmCenterX;
            for (int i = 0; i < pathPts.Count; i++)
            {
                float dz = Math.Abs(pathPts[i].Z - farmCenterZ);
                if (dz < bestDz) { bestDz = dz; roadX = pathPts[i].X; }
            }
            return farmCenterX < roadX ? -1 : 1;
        }

        static float MinFarmToStreamDistance(int fMinX, int fMaxX, int fMaxZ, float[] streamCenterZ)
        {
            int w = MeadowTuning.Width;
            int sx0 = Math.Max(0, fMinX - MeadowTuning.FarmStreamPad);
            int sx1 = Math.Min(w - 1, fMaxX + MeadowTuning.FarmStreamPad);
            float minD = float.MaxValue;
            for (int x = sx0; x <= sx1; x++)
            {
                float d = streamCenterZ[x] - fMaxZ;
                if (d < minD) minD = d;
            }
            return minD;
        }

        static float MinLairToStreamDistance(int lMinX, int lMaxX, int lMinZ, float[] streamCenterZ)
        {
            int w = MeadowTuning.Width;
            int sx0 = Math.Max(0, lMinX - MeadowTuning.FarmStreamPad);
            int sx1 = Math.Min(w - 1, lMaxX + MeadowTuning.FarmStreamPad);
            float minD = float.MaxValue;
            for (int x = sx0; x <= sx1; x++)
            {
                float d = lMinZ - streamCenterZ[x];
                if (d < minD) minD = d;
            }
            return minD;
        }

        static float MinRectToStreamDistance(int minX, int maxX, int minZ, int maxZ, float[] streamCenterZ)
        {
            int w = MeadowTuning.Width;
            int sx0 = Math.Max(0, minX - MeadowTuning.FarmStreamPad);
            int sx1 = Math.Min(w - 1, maxX + MeadowTuning.FarmStreamPad);
            float minD = float.MaxValue;
            for (int x = sx0; x <= sx1; x++)
            {
                float cz = streamCenterZ[x];
                float d = cz > maxZ ? cz - maxZ : (cz < minZ ? minZ - cz : 0f);
                if (d < minD) minD = d;
            }
            return minD;
        }

        static float RectToRectDist(int aMinX, int aMaxX, int aMinZ, int aMaxZ, int bMinX, int bMaxX, int bMinZ, int bMaxZ)
        {
            int dx = aMaxX < bMinX ? bMinX - aMaxX : (bMaxX < aMinX ? aMinX - bMaxX : 0);
            int dz = aMaxZ < bMinZ ? bMinZ - aMaxZ : (bMaxZ < aMinZ ? aMinZ - bMaxZ : 0);
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        static float PointToRectDistSq(float px, float pz, int x0, int x1, int z0, int z1)
        {
            float dx = px < x0 ? x0 - px : (px > x1 ? px - x1 : 0f);
            float dz = pz < z0 ? z0 - pz : (pz > z1 ? pz - z1 : 0f);
            return dx * dx + dz * dz;
        }

        static (int X, int Z) PickRuinsHilltop(CaveMap nav, int entX, int entZ, int campX, int campZ,
            int p1X, int p1Z, int p2X, int p2Z, bool hasFarm, int fMinX, int fMaxX, int fMinZ, int fMaxZ,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ, float[] streamDist, float[] pathDist)
        {
            int w = nav.Width, m = MeadowTuning.RuinsBorderMargin;
            int bestX = w / 2, bestZ = (MeadowTuning.RuinsMinZ + MeadowTuning.RuinsMaxZ) / 2;
            float bestH = float.MinValue;

            for (int pass = 0; pass < 2 && bestH == float.MinValue; pass++)
            {
                int relax = pass * MeadowTuning.RuinsRelaxClearanceDelta;
                int entClear = MeadowTuning.RuinsEntranceClearance - relax;
                int campClear = MeadowTuning.RuinsCampClearance - relax;
                int patClear = MeadowTuning.RuinsPatrolClearance - relax;
                int farmPad = MeadowTuning.RuinsFarmPad - relax;
                int lairPad = MeadowTuning.RuinsLairPad - relax;
                int streamClear = MeadowTuning.RuinsStreamClearance - relax;
                int pathClear = MeadowTuning.RuinsPathClearance - relax;

                for (int z = MeadowTuning.RuinsMinZ; z <= MeadowTuning.RuinsMaxZ; z += MeadowTuning.RuinsSampleStep)
                {
                    int row = z * w;
                    for (int x = m; x < w - m; x += MeadowTuning.RuinsSampleStep)
                    {
                        if (ForestGenerator.Dist(x, z, entX, entZ) < entClear) continue;
                        if (ForestGenerator.Dist(x, z, campX, campZ) < campClear) continue;
                        if (ForestGenerator.Dist(x, z, p1X, p1Z) < patClear) continue;
                        if (ForestGenerator.Dist(x, z, p2X, p2Z) < patClear) continue;
                        if (hasFarm && x >= fMinX - farmPad && x <= fMaxX + farmPad && z >= fMinZ - farmPad && z <= fMaxZ + farmPad) continue;
                        if (x >= lMinX - lairPad && x <= lMaxX + lairPad && z >= lMinZ - lairPad && z <= lMaxZ + lairPad) continue;
                        int idx = row + x;
                        if (streamDist != null && streamDist[idx] < streamClear) continue;
                        if (pathDist != null && pathDist[idx] < pathClear) continue;

                        float hVal = nav.Heights[idx];
                        if (hVal > bestH) { bestH = hVal; bestX = x; bestZ = z; }
                    }
                }
            }
            return (bestX, bestZ);
        }

        static void StampRuinsSite(ForestGround[] ground, List<ForestProp> props, bool[] propOccupied, Random rng,
            RuinsSiteKind ruinsKind, int rx, int rz,
            List<(int X, int Z)> padCells, List<(int X, int Z)> buildingCells)
        {
            int w = MeadowTuning.Width, h = MeadowTuning.Height, b = MeadowTuning.Border;
            int padR = MeadowTuning.RuinsPadRadius, padR2 = padR * padR;
            for (int dz = -padR; dz <= padR; dz++)
                for (int dx = -padR; dx <= padR; dx++)
                    if (dx * dx + dz * dz <= padR2)
                    {
                        int x = rx + dx, z = rz + dz;
                        if (x >= b && x < w - b && z >= b && z < h - b) padCells.Add((x, z));
                    }

            var plan = SiteCatalog.BuildRuinsSite(ruinsKind, rng);
            SiteCatalog.StampSite(plan, ground, w, h, b, props, propOccupied, rng,
                rx - SiteTuning.RuinsBoxHalf, rz - SiteTuning.RuinsBoxHalf,
                approachTargetX: -1, clearThicketOnly: false, stampedFootprint: null, buildingCells: buildingCells);
        }

        static (int X, int Z) PickClearingCenter(Random rng, int entX, int entZ, int campX, int campZ,
            int p1X, int p1Z, int p2X, int p2Z, bool hasFarm, int fMinX, int fMaxX, int fMinZ, int fMaxZ,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ, (int X, int Z) ruins, float[] streamDist, float[] pathDist)
        {
            int w = MeadowTuning.Width, m = MeadowTuning.ClearingBorderMargin;
            int bestX = -1, bestZ = -1;
            float bestScore = -1f;

            for (int pass = 0; pass < 2 && bestX < 0; pass++)
            {
                int relax = pass * MeadowTuning.ClearingRelaxDelta;
                int farmPad = MeadowTuning.ClearingFarmPad - relax;
                int lairPad = MeadowTuning.ClearingLairPad - relax;
                int streamClear = MeadowTuning.ClearingStreamClearance - relax;
                int ruinsClear = MeadowTuning.ClearingRuinsClearance - relax;
                int pathClear = MeadowTuning.ClearingPathClearance - relax;

                void Eval(int cx, int cz)
                {
                    if (hasFarm && cx >= fMinX - farmPad && cx <= fMaxX + farmPad
                        && cz >= fMinZ - farmPad && cz <= fMaxZ + farmPad) return;
                    if (cx >= lMinX - lairPad && cx <= lMaxX + lairPad
                        && cz >= lMinZ - lairPad && cz <= lMaxZ + lairPad) return;
                    int idx = cz * w + cx;
                    if (streamDist != null && streamDist[idx] < streamClear) return;
                    if (ruins.X >= 0 && ForestGenerator.Dist(cx, cz, ruins.X, ruins.Z) < ruinsClear) return;
                    if (pathDist != null && pathDist[idx] < pathClear) return;

                    float d = Math.Min(Math.Min(ForestGenerator.Dist(cx, cz, entX, entZ), ForestGenerator.Dist(cx, cz, campX, campZ)),
                        Math.Min(ForestGenerator.Dist(cx, cz, p1X, p1Z), ForestGenerator.Dist(cx, cz, p2X, p2Z)));
                    if (d < MeadowTuning.ClearingLandmarkClearance && bestScore >= MeadowTuning.ClearingLandmarkClearance) return;
                    if (d > bestScore) { bestScore = d; bestX = cx; bestZ = cz; }
                }

                for (int i = 0; i < MeadowTuning.ClearingAttempts; i++)
                    Eval(rng.Next(m, w - m), rng.Next(MeadowTuning.ClearingMinZ, MeadowTuning.ClearingMaxZ + 1));

                if (bestX < 0)
                {
                    for (int cz = MeadowTuning.ClearingMinZ; cz <= MeadowTuning.ClearingMaxZ; cz += MeadowTuning.ClearingFallbackStep)
                        for (int cx = m; cx < w - m; cx += MeadowTuning.ClearingFallbackStep)
                            Eval(cx, cz);
                }
            }

            return bestX >= 0 ? (bestX, bestZ) : (w / 2, (MeadowTuning.ClearingMinZ + MeadowTuning.ClearingMaxZ) / 2);
        }

        // ---------- Cliff bands (bluffs) ----------

        static void PlaceCliffBands(CaveMap nav, ForestGround[] ground, Random rng,
            int entX, int entZ, int campX, int campZ, int p1X, int p1Z, int p2X, int p2Z,
            (int X, int Z) clearing, bool hasFarm, int fMinX, int fMaxX, int fMinZ, int fMaxZ,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ, (int X, int Z) ruins, float[] streamDist, float[] pathDist)
        {
            int w = nav.Width, h = nav.Height, total = w * h;
            var blocked = new bool[total];

            int bm = MeadowTuning.CliffBorderMargin;
            for (int z = 0; z < h; z++)
            {
                int row = z * w;
                bool zEdge = z < bm || z >= h - bm;
                for (int x = 0; x < w; x++)
                {
                    int idx = row + x;
                    if (zEdge || x < bm || x >= w - bm
                        || (streamDist != null && streamDist[idx] < MeadowTuning.CliffStreamClearance)
                        || (pathDist != null && pathDist[idx] < MeadowTuning.CliffPathClearance))
                        blocked[idx] = true;
                }
            }

            MarkDisk(blocked, w, h, entX, entZ, MeadowTuning.CliffEntranceClearance);
            MarkDisk(blocked, w, h, campX, campZ, MeadowTuning.CliffCampClearance);
            MarkDisk(blocked, w, h, p1X, p1Z, MeadowTuning.CliffPatrolClearance);
            MarkDisk(blocked, w, h, p2X, p2Z, MeadowTuning.CliffPatrolClearance);
            if (clearing.X >= 0) MarkDisk(blocked, w, h, clearing.X, clearing.Z, MeadowTuning.CliffClearingClearance);
            if (ruins.X >= 0) MarkDisk(blocked, w, h, ruins.X, ruins.Z, MeadowTuning.CliffRuinsPad);
            if (hasFarm)
                MarkRect(blocked, w, h, fMinX - MeadowTuning.CliffFarmPad, fMaxX + MeadowTuning.CliffFarmPad,
                    fMinZ - MeadowTuning.CliffFarmPad, fMaxZ + MeadowTuning.CliffFarmPad);
            MarkRect(blocked, w, h, lMinX - MeadowTuning.CliffLairPad, lMaxX + MeadowTuning.CliffLairPad,
                lMinZ - MeadowTuning.CliffLairPad, lMaxZ + MeadowTuning.CliffLairPad);

            var cands = new List<(int X, int Z, float Grad, float Nx, float Nz)>();
            int span = MeadowTuning.CliffGradientSpan;
            float invTwoSpan = 1f / (2f * span);
            for (int z = bm + 2; z < h - bm - 2; z += MeadowTuning.CliffSampleStep)
                for (int x = bm + 2; x < w - bm - 2; x += MeadowTuning.CliffSampleStep)
                {
                    if (blocked[z * w + x]) continue;
                    float gx = (nav.Heights[z * w + (x + span)] - nav.Heights[z * w + (x - span)]) * invTwoSpan;
                    float gz = (nav.Heights[(z + span) * w + x] - nav.Heights[(z - span) * w + x]) * invTwoSpan;
                    float mag = (float)Math.Sqrt(gx * gx + gz * gz);
                    float nx, nz;
                    if (mag >= MeadowTuning.CliffMinGradient) { nx = gx / mag; nz = gz / mag; }
                    else
                    {
                        double a = rng.NextDouble() * Math.PI * 2;
                        nx = (float)Math.Cos(a); nz = (float)Math.Sin(a);
                    }
                    cands.Add((x, z, mag, nx, nz));
                }

            cands.Sort((a, b) => b.Grad.CompareTo(a.Grad));
            int topSlice = Math.Min(cands.Count, Math.Max(MeadowTuning.CliffTopShuffleMin, cands.Count / 2));
            for (int i = topSlice - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var tmp = cands[i]; cands[i] = cands[j]; cands[j] = tmp;
            }

            int target = rng.Next(MeadowTuning.MinCliffBands, MeadowTuning.MaxCliffBands + 1);
            int[] minHalves = { MeadowTuning.CliffMinHalfLen, MeadowTuning.CliffFallbackHalfLen, MeadowTuning.CliffMinFallbackHalfLen };
            int[] maxHalves = { MeadowTuning.CliffMaxHalfLen, MeadowTuning.CliffMinHalfLen, MeadowTuning.CliffFallbackHalfLen };
            int placed = 0;
            for (int pass = 0; pass < minHalves.Length && placed < target; pass++)
            {
                for (int i = 0; i < cands.Count && placed < target; i++)
                {
                    var c = cands[i];
                    if (blocked[c.Z * w + c.X]) continue;
                    int halfLen = rng.Next(minHalves[pass], maxHalves[pass] + 1);
                    float curvature = ForestGenerator.Lerp(rng, -MeadowTuning.CliffMaxCurvature, MeadowTuning.CliffMaxCurvature);
                    if (TryStampCliffBand(nav, ground, blocked, c.X, c.Z, c.Nx, c.Nz, halfLen, curvature))
                        placed++;
                }
            }
        }

        static bool TryStampCliffBand(CaveMap nav, ForestGround[] ground, bool[] blocked,
            int cx, int cz, float nx, float nz, int halfLen, float curvature)
        {
            int w = nav.Width, h = nav.Height;
            float tx = -nz, tz = nx;
            float r = MeadowTuning.CliffThicknessHalf, r2 = r * r;

            var bandCells = new List<(int X, int Z)>();
            var seen = new HashSet<int>();
            int steps = Math.Max(2, (int)Math.Ceiling((2f * halfLen) / MeadowTuning.CliffArcStep));

            for (int i = 0; i <= steps; i++)
            {
                float s = -halfLen + (2f * halfLen) * (i / (float)steps);
                float u = s / halfLen;
                float off = curvature * u * u;
                float px = cx + tx * s + nx * off;
                float pz = cz + tz * s + nz * off;

                int x0 = (int)Math.Floor(px - r), x1 = (int)Math.Ceiling(px + r);
                int z0 = (int)Math.Floor(pz - r), z1 = (int)Math.Ceiling(pz + r);
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        if (!nav.InBounds(x, z)) return false;
                        if ((x - px) * (x - px) + (z - pz) * (z - pz) > r2) continue;
                        int idx = z * w + x;
                        if (blocked[idx]) return false;
                        if (seen.Add(idx)) bandCells.Add((x, z));
                    }
            }

            if (bandCells.Count < MeadowTuning.MinCliffBandCells) return false;

            for (int i = 0; i < bandCells.Count; i++)
            {
                var (x, z) = bandCells[i];
                ground[z * w + x] = ForestGround.Cliff;
                MarkDisk(blocked, w, h, x, z, MeadowTuning.CliffSeparation);
            }

            // Apply smooth uphill/downhill scarp around the bluff, tapering gently past its ends to leave a way up.
            int reach = (int)Math.Ceiling(halfLen + MeadowTuning.CliffEndTaperSpan + MeadowTuning.CliffScarpFadeSpan + MeadowTuning.CliffReachPad);
            int bx0 = Math.Max(0, cx - reach), bx1 = Math.Min(w - 1, cx + reach);
            int bz0 = Math.Max(0, cz - reach), bz1 = Math.Min(h - 1, cz + reach);
            float flatHalf = Math.Max(1f, halfLen - MeadowTuning.CliffEndTaperInset);

            for (int z = bz0; z <= bz1; z++)
                for (int x = bx0; x <= bx1; x++)
                {
                    float rx = x - cx, rz = z - cz;
                    float along = rx * tx + rz * tz;
                    float absAlong = Math.Abs(along);
                    if (absAlong >= flatHalf + MeadowTuning.CliffEndTaperSpan) continue;

                    float endTaper = absAlong <= flatHalf
                        ? 1f
                        : 1f - Relief.Smoothstep((absAlong - flatHalf) / MeadowTuning.CliffEndTaperSpan);

                    float u = ForestGenerator.ClampF(along / halfLen, -1f, 1f);
                    float arcOff = curvature * u * u;
                    float across = (rx * nx + rz * nz) - arcOff;
                    float absAcross = Math.Abs(across);
                    if (absAcross >= MeadowTuning.CliffScarpTransition + MeadowTuning.CliffScarpFadeSpan) continue;

                    float rise = Relief.Smoothstep(ForestGenerator.ClampF(absAcross / MeadowTuning.CliffScarpTransition, 0f, 1f));
                    float fade = absAcross <= MeadowTuning.CliffScarpTransition
                        ? 1f
                        : 1f - Relief.Smoothstep((absAcross - MeadowTuning.CliffScarpTransition) / MeadowTuning.CliffScarpFadeSpan);
                    float sign = across >= 0f ? 1f : -1f;
                    nav.Heights[z * w + x] += sign * MeadowTuning.CliffScarpHalfDrop * rise * fade * endTaper;
                }

            return true;
        }

        // ---------- Sparse lone trees, rock clusters, tall grass, border props ----------

        static void ScatterLoneTreesAndRockClusters(ForestMap map, Random rng, bool[] propOccupied,
            int entX, int entZ, int campX, int campZ, int p1X, int p1Z, int p2X, int p2Z,
            (int X, int Z) clearing, bool hasClearing, int cMinX, int cMaxX, int cMinZ, int cMaxZ,
            bool hasFarm, int fMinX, int fMaxX, int fMinZ, int fMaxZ,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ, (int X, int Z) ruins, float[] streamDist, float[] pathDist)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height, total = w * h, b = MeadowTuning.Border;
            var blocked = new bool[total];

            Relief.WalkableHeightBounds(nav, out float minH, out float maxH);

            for (int z = 0; z < h; z++)
            {
                int row = z * w;
                bool zEdge = z <= b + 1 || z >= h - b - 2;
                for (int x = 0; x < w; x++)
                {
                    int idx = row + x;
                    var g = map.Ground[idx];
                    if (g == ForestGround.Cliff)
                    {
                        MarkDisk(blocked, w, h, x, z, MeadowTuning.PropCliffClearance);
                        continue;
                    }
                    if (zEdge || x <= b + 1 || x >= w - b - 2 || g != ForestGround.Grass
                        || (streamDist != null && streamDist[idx] < MeadowTuning.PropStreamClearance)
                        || (pathDist != null && pathDist[idx] < MeadowTuning.PropPathClearance))
                    {
                        blocked[idx] = true;
                        continue;
                    }
                    float hv = nav.Heights[idx];
                    if (hv <= minH + MeadowTuning.PropExtremeHeightMargin || hv >= maxH - MeadowTuning.PropExtremeHeightMargin)
                        blocked[idx] = true;
                }
            }

            MarkDisk(blocked, w, h, entX, entZ, MeadowTuning.PropLandmarkClearance);
            MarkDisk(blocked, w, h, campX, campZ, MeadowTuning.CampRadius + 1);
            MarkDisk(blocked, w, h, p1X, p1Z, MeadowTuning.PropLandmarkClearance);
            MarkDisk(blocked, w, h, p2X, p2Z, MeadowTuning.PropLandmarkClearance);
            if (clearing.X >= 0) MarkDisk(blocked, w, h, clearing.X, clearing.Z, MeadowTuning.ClearingRadius + 1);
            if (hasClearing)
                MarkRect(blocked, w, h, cMinX - MeadowTuning.PropClearingPad, cMaxX + MeadowTuning.PropClearingPad,
                    cMinZ - MeadowTuning.PropClearingPad, cMaxZ + MeadowTuning.PropClearingPad);
            if (ruins.X >= 0) MarkDisk(blocked, w, h, ruins.X, ruins.Z, MeadowTuning.PropRuinsPad);
            if (hasFarm)
                MarkRect(blocked, w, h, fMinX - MeadowTuning.PropFarmPad, fMaxX + MeadowTuning.PropFarmPad,
                    fMinZ - MeadowTuning.PropFarmPad, fMaxZ + MeadowTuning.PropFarmPad);
            MarkRect(blocked, w, h, lMinX - MeadowTuning.PropLairPad, lMaxX + MeadowTuning.PropLairPad,
                lMinZ - MeadowTuning.PropLairPad, lMaxZ + MeadowTuning.PropLairPad);

            var cands = new List<(int X, int Z)>();
            for (int z = b + 2; z < h - b - 2; z++)
            {
                int row = z * w;
                for (int x = b + 2; x < w - b - 2; x++)
                    if (!blocked[row + x]) cands.Add((x, z));
            }

            // 1. Sparse lone deciduous trees (no pines), using partial Fisher-Yates to avoid shuffling all cells.
            int targetTrees = rng.Next(MeadowTuning.LoneTreeTargetMin, MeadowTuning.LoneTreeTargetMax + 1);
            var placedTrees = new List<(int X, int Z)>();
            int[] treeSpacings = { MeadowTuning.LoneTreeSpacing, MeadowTuning.LoneTreeFallbackSpacing };
            for (int pass = 0; pass < treeSpacings.Length && placedTrees.Count < targetTrees; pass++)
            {
                int spSq = treeSpacings[pass] * treeSpacings[pass];
                int rem = cands.Count;
                while (rem > 0 && placedTrees.Count < targetTrees)
                {
                    int pick = rng.Next(rem);
                    var (x, z) = cands[pick];
                    rem--;
                    cands[pick] = cands[rem];
                    cands[rem] = (x, z);

                    int idx = z * w + x;
                    if (blocked[idx] || propOccupied[idx] || map.Ground[idx] != ForestGround.Grass) continue;
                    if (!ForestGenerator.Spaced(placedTrees, x, z, spSq)) continue;
                    if (!ForestGenerator.IsClumpRingSafe(nav, x, z, 1, true)) continue;

                    map.Ground[idx] = ForestGround.Thicket;
                    nav.Cells[idx] = CaveCell.Rock;
                    nav.SeeOver[idx] = false;
                    nav.ChamberGrid[idx] = -1;
                    ForestGenerator.AddProp(map.Props, propOccupied, w, rng, x, z, ForestPropKind.Tree,
                        ForestTuning.TreeMinScale, ForestTuning.TreeMaxScale);
                    placedTrees.Add((x, z));
                    MarkDisk(blocked, w, h, x, z, MeadowTuning.PropMutualClearance);
                }
            }

            // 2. Sparse small rock clusters (2 to 4 cells each).
            int targetClusters = rng.Next(MeadowTuning.RockClusterTargetMin, MeadowTuning.RockClusterTargetMax + 1);
            var placedClusters = new List<(int X, int Z)>();
            int[] clusterSpacings = { MeadowTuning.RockClusterSpacing, MeadowTuning.RockClusterFallbackSpacing };
            for (int pass = 0; pass < clusterSpacings.Length && placedClusters.Count < targetClusters; pass++)
            {
                int spSq = clusterSpacings[pass] * clusterSpacings[pass];
                int rem = cands.Count;
                while (rem > 0 && placedClusters.Count < targetClusters)
                {
                    int pick = rng.Next(rem);
                    var (x, z) = cands[pick];
                    rem--;
                    cands[pick] = cands[rem];
                    cands[rem] = (x, z);

                    if (blocked[z * w + x] || !ForestGenerator.Spaced(placedClusters, x, z, spSq)) continue;
                    int want = rng.Next(MeadowTuning.RockClusterMinCells, MeadowTuning.RockClusterMaxCells + 1);
                    if (TryPlaceRockCluster(map, rng, blocked, propOccupied, x, z, want))
                        placedClusters.Add((x, z));
                }
            }
        }

        static bool TryPlaceRockCluster(ForestMap map, Random rng, bool[] blocked, bool[] propOccupied, int sx, int sz, int targetCells)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height;
            int sIdx = sz * w + sx;
            if (blocked[sIdx] || propOccupied[sIdx] || map.Ground[sIdx] != ForestGround.Grass) return false;
            if (!ForestGenerator.IsClumpRingSafe(nav, sx, sz, 1, true)) return false;

            var cells = new List<(int X, int Z)> { (sx, sz) };
            PlaceRockCell(map, rng, propOccupied, sx, sz);

            for (int step = 1; step < targetCells; step++)
            {
                var anchor = cells[rng.Next(cells.Count)];
                int d0 = rng.Next(ForestGenerator.Dir4.Length);
                for (int k = 0; k < ForestGenerator.Dir4.Length; k++)
                {
                    var d = ForestGenerator.Dir4[(d0 + k) % ForestGenerator.Dir4.Length];
                    int nx = anchor.X + d.dx, nz = anchor.Z + d.dz;
                    if (!nav.InBounds(nx, nz)) continue;
                    int nIdx = nz * w + nx;
                    if (blocked[nIdx] || propOccupied[nIdx] || map.Ground[nIdx] != ForestGround.Grass) continue;
                    if (!ForestGenerator.IsClumpRingSafe(nav, nx, nz, 1, false)) continue;
                    PlaceRockCell(map, rng, propOccupied, nx, nz);
                    cells.Add((nx, nz));
                    break;
                }
            }

            for (int i = 0; i < cells.Count; i++)
                MarkDisk(blocked, w, h, cells[i].X, cells[i].Z, MeadowTuning.PropMutualClearance);
            return true;
        }

        static void PlaceRockCell(ForestMap map, Random rng, bool[] propOccupied, int x, int z)
        {
            int w = map.Nav.Width, idx = z * w + x;
            map.Ground[idx] = ForestGround.Thicket;
            map.Nav.Cells[idx] = CaveCell.Rock;
            map.Nav.SeeOver[idx] = false;
            map.Nav.ChamberGrid[idx] = -1;
            ForestGenerator.AddProp(map.Props, propOccupied, w, rng, x, z, ForestPropKind.Rock,
                ForestTuning.RockMinScale, ForestTuning.RockMaxScale);
        }

        static void PlaceTallGrassPatches(ForestMap map, Random rng, int entX, int entZ, int campX, int campZ,
            int p2X, int p2Z, (int X, int Z) clearing, bool hasClearing, int cMinX, int cMaxX, int cMinZ, int cMaxZ,
            bool hasFarm, int fMinX, int fMaxX, int fMinZ, int fMaxZ,
            int lMinX, int lMaxX, int lMinZ, int lMaxZ, (int X, int Z) ruins)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height, total = w * h, b = MeadowTuning.Border;
            var forbidden = new bool[total];

            MarkDisk(forbidden, w, h, entX, entZ, MeadowTuning.TallGrassEntranceClearance);
            MarkDisk(forbidden, w, h, campX, campZ, MeadowTuning.TallGrassCampCoreClearance);
            if (clearing.X >= 0) MarkDisk(forbidden, w, h, clearing.X, clearing.Z, MeadowTuning.TallGrassClearingClearance);
            if (hasClearing)
                MarkRect(forbidden, w, h, cMinX - MeadowTuning.TallGrassClearingRectPad, cMaxX + MeadowTuning.TallGrassClearingRectPad,
                    cMinZ - MeadowTuning.TallGrassClearingRectPad, cMaxZ + MeadowTuning.TallGrassClearingRectPad);
            if (ruins.X >= 0) MarkDisk(forbidden, w, h, ruins.X, ruins.Z, MeadowTuning.TallGrassRuinsPad);
            if (hasFarm)
                MarkRect(forbidden, w, h, fMinX - MeadowTuning.TallGrassFarmPad, fMaxX + MeadowTuning.TallGrassFarmPad,
                    fMinZ - MeadowTuning.TallGrassFarmPad, fMaxZ + MeadowTuning.TallGrassFarmPad);
            MarkRect(forbidden, w, h, lMinX, lMaxX, lMinZ, lMaxZ);

            int walkable = ForestGenerator.CountWalkable(nav);
            int targetCells = (int)Math.Round(walkable * ForestGenerator.Lerp(rng, MeadowTuning.TargetMinTallGrassShare, MeadowTuning.TargetMaxTallGrassShare));
            int hardMaxCells = (int)Math.Floor(walkable * MeadowTuning.HardMaxTallGrassShare);
            int tallGrassCount = 0;

            // 1. Stealth approach patch within 20 cells of the enemy camp, trying wider angles if obstructed.
            float adx = p2X - campX, adz = p2Z - campZ;
            float alen = (float)Math.Sqrt(adx * adx + adz * adz);
            if (alen < 1f) { adx = 0f; adz = -1f; } else { adx /= alen; adz /= alen; }

            int minAppSq = MeadowTuning.CampApproachMinDist * MeadowTuning.CampApproachMinDist;
            int maxAppSq = MeadowTuning.CampApproachMaxDist * MeadowTuning.CampApproachMaxDist;
            int approachInRange = 0;
            for (int a = 0; a < CampApproachAngles.Length && approachInRange < MeadowTuning.CampApproachTargetCells; a++)
            {
                float cos = (float)Math.Cos(CampApproachAngles[a]), sin = (float)Math.Sin(CampApproachAngles[a]);
                float vx = adx * cos - adz * sin, vz = adx * sin + adz * cos;
                for (int k = 0; k < CampApproachDists.Length && approachInRange < MeadowTuning.CampApproachTargetCells; k++)
                {
                    int bx = ForestGenerator.Clamp((int)Math.Round(campX + vx * CampApproachDists[k]), b + 2, w - b - 3);
                    int bz = ForestGenerator.Clamp((int)Math.Round(campZ + vz * CampApproachDists[k]), b + 2, h - b - 3);
                    int added = StampTallGrassBlob(map.Ground, forbidden, rng, bx, bz, MeadowTuning.CampApproachBlobRadius,
                        hardMaxCells - tallGrassCount, campX, campZ, minAppSq, maxAppSq, out int inRange);
                    tallGrassCount += added;
                    approachInRange += inRange;
                }
            }

            // 2. Organic meadow patches across open grass until target share is reached.
            var centers = new List<(int X, int Z)>();
            int[] spacings = { MeadowTuning.TallGrassPatchSpacing, MeadowTuning.TallGrassFallbackSpacing, MeadowTuning.TallGrassThirdSpacing };
            for (int pass = 0; pass < spacings.Length && tallGrassCount < targetCells; pass++)
            {
                int spSq = spacings[pass] * spacings[pass];
                for (int attempt = 0; attempt < MeadowTuning.TallGrassMaxPatchAttempts && tallGrassCount < targetCells; attempt++)
                {
                    int cx = rng.Next(b + 3, w - b - 3);
                    int cz = rng.Next(b + 3, h - b - 3);
                    if (forbidden[cz * w + cx] || map.Ground[cz * w + cx] != ForestGround.Grass) continue;
                    if (!ForestGenerator.Spaced(centers, cx, cz, spSq)) continue;
                    int r = rng.Next(MeadowTuning.TallGrassMinRadius, MeadowTuning.TallGrassMaxRadius + 1);
                    int added = StampTallGrassBlob(map.Ground, forbidden, rng, cx, cz, r, hardMaxCells - tallGrassCount, 0, 0, 0, -1, out _);
                    if (added > 0) { tallGrassCount += added; centers.Add((cx, cz)); }
                }
            }
        }

        static int StampTallGrassBlob(ForestGround[] ground, bool[] forbidden, Random rng, int cx, int cz, int radius, int budget,
            int refX, int refZ, int minRefSq, int maxRefSq, out int inRefRange)
        {
            inRefRange = 0;
            if (budget <= 0) return 0;
            int w = MeadowTuning.Width, h = MeadowTuning.Height, b = MeadowTuning.Border, maxR = radius + 2;
            float p1 = (float)(rng.NextDouble() * Math.PI * 2);
            float p2 = (float)(rng.NextDouble() * Math.PI * 2);
            int added = 0;

            for (int dz = -maxR; dz <= maxR && added < budget; dz++)
            {
                int z = cz + dz; if (z < b || z >= h - b) continue;
                int row = z * w;
                for (int dx = -maxR; dx <= maxR && added < budget; dx++)
                {
                    int x = cx + dx; if (x < b || x >= w - b) continue;
                    int idx = row + x;
                    if (forbidden[idx] || ground[idx] != ForestGround.Grass) continue;
                    double ang = Math.Atan2(dz, dx);
                    float eff = radius * (1f + MeadowTuning.TallGrassNoiseA1 * (float)Math.Sin(2 * ang + p1)
                        + MeadowTuning.TallGrassNoiseA2 * (float)Math.Sin(3 * ang + p2));
                    if (dx * dx + dz * dz <= eff * eff)
                    {
                        ground[idx] = ForestGround.TallGrass;
                        added++;
                        if (maxRefSq >= 0)
                        {
                            int rdx = x - refX, rdz = z - refZ;
                            int rd2 = rdx * rdx + rdz * rdz;
                            if (rd2 >= minRefSq && rd2 <= maxRefSq) inRefRange++;
                        }
                    }
                }
            }
            return added;
        }

        static void ScatterBorderProps(ForestMap map, Random rng, bool[] occupied)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height, b = MeadowTuning.Border;
            for (int gz = 0; gz < h; gz += MeadowTuning.BorderGridStep)
                for (int gx = 0; gx < w; gx += MeadowTuning.BorderGridStep)
                {
                    int x = gx + rng.Next(MeadowTuning.BorderGridStep);
                    int z = gz + rng.Next(MeadowTuning.BorderGridStep);
                    if (x >= w || z >= h) continue;
                    bool isBorder = x < b || x >= w - b || z < b || z >= h - b;
                    int idx = z * w + x;
                    if (!isBorder || map.Ground[idx] != ForestGround.Thicket || occupied[idx]) continue;

                    double r = rng.NextDouble();
                    if (r < MeadowTuning.BorderTreeChance)
                        ForestGenerator.AddProp(map.Props, occupied, w, rng, x, z, ForestPropKind.Tree, ForestTuning.TreeMinScale, ForestTuning.TreeMaxScale);
                    else if (r < MeadowTuning.BorderTreeChance + MeadowTuning.BorderBushChance)
                        ForestGenerator.AddProp(map.Props, occupied, w, rng, x, z, ForestPropKind.Bush, ForestTuning.BushMinScale, ForestTuning.BushMaxScale);
                    else if (r < MeadowTuning.BorderTreeChance + MeadowTuning.BorderBushChance + MeadowTuning.BorderRockChance)
                        ForestGenerator.AddProp(map.Props, occupied, w, rng, x, z, ForestPropKind.Rock, ForestTuning.RockMinScale, ForestTuning.RockMaxScale);
                }
        }

        // ---------- Resource spots (single combined candidate pass + partial shuffle) ----------

        static void PlaceAllResourceSpots(ForestMap map, Tags tags, CaveFlow flow, Random rng, bool[] propOccupied, int campX, int campZ)
        {
            int w = map.Nav.Width, h = map.Nav.Height, total = w * h, b = MeadowTuning.Border;
            var isLandmark = new bool[total];
            for (int i = 0; i < map.Spots.Count; i++)
                isLandmark[map.Spots[i].Z * w + map.Spots[i].X] = true;

            var hasRockProp = tags.Rocks ? new bool[total] : null;
            var hasTreeProp = new bool[total];
            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                if (!map.Nav.InBounds(p.X, p.Z)) continue;
                int idx = p.Z * w + p.X;
                if (tags.Rocks && p.Kind == ForestPropKind.Rock) hasRockProp[idx] = true;
                else if (p.Kind == ForestPropKind.Tree) hasTreeProp[idx] = true;
            }

            var fishCands = tags.Stream ? new List<(int X, int Z)>() : null;
            var rockCands = tags.Rocks ? new List<(int X, int Z)>() : null;
            var cliffCands = tags.Rocks ? new List<(int X, int Z)>() : null;
            var rockBorderCands = tags.Rocks ? new List<(int X, int Z)>() : null;
            var tallHerbCands = tags.Herbs ? new List<(int X, int Z)>() : null;
            var grassHerbCands = tags.Herbs ? new List<(int X, int Z)>() : null;
            var treeWoodCands = new List<(int X, int Z)>();
            var borderWoodCands = new List<(int X, int Z)>();
            var campItemCands = new List<(int X, int Z)>();
            var farItemCands = new List<(int X, int Z)>();

            int campChamberId = map.Nav.CoreChamberId;
            var ground = map.Ground;

            for (int z = b; z < h - b; z++)
            {
                int row = z * w;
                for (int x = b; x < w - b; x++)
                {
                    int idx = row + x;
                    if (isLandmark[idx]) continue;
                    int dist = flow.DistanceAt(x, z);
                    if (dist < 0) continue;

                    var g = ground[idx];
                    if (tags.Herbs)
                    {
                        if (g == ForestGround.TallGrass) tallHerbCands.Add((x, z));
                        else if (g == ForestGround.Grass) grassHerbCands.Add((x, z));
                    }

                    if (g == ForestGround.Shallow || g == ForestGround.Field) continue;

                    if (tags.Stream && ForestGenerator.TouchesGround(ground, w, h, x, z, ForestGround.Shallow))
                        fishCands.Add((x, z));

                    if (tags.Rocks)
                    {
                        if (TouchesFlag4(hasRockProp, w, h, x, z)) rockCands.Add((x, z));
                        else if (ForestGenerator.TouchesGround(ground, w, h, x, z, ForestGround.Cliff)) cliffCands.Add((x, z));
                        else if (ForestGenerator.FindFreeAdjacentThicket(ground, w, h, propOccupied, x, z, out _, out _)) rockBorderCands.Add((x, z));
                    }

                    if (TouchesFlag4(hasTreeProp, w, h, x, z)) treeWoodCands.Add((x, z));
                    else if (ForestGenerator.TouchesGround(ground, w, h, x, z, ForestGround.Thicket)) borderWoodCands.Add((x, z));

                    if (dist >= ForestTuning.MinItemDistance)
                    {
                        if (campChamberId >= 0 && map.Nav.ChamberAt(x, z) == campChamberId)
                        {
                            if (!propOccupied[idx]) campItemCands.Add((x, z));
                        }
                        else
                        {
                            farItemCands.Add((x, z));
                        }
                    }
                }
            }

            var used = new List<(int X, int Z)>();

            if (tags.Stream)
                PickSpacedSpotsFast(map, fishCands, rng, used, ForestSpotKind.Fish, ForestTuning.TargetFish, null);

            if (tags.Rocks)
            {
                int placed = PickSpacedSpotsFast(map, rockCands, rng, used, ForestSpotKind.Stone, ForestTuning.TargetStone, null);
                if (placed < ForestTuning.TargetStone)
                    placed += PickSpacedSpotsFast(map, cliffCands, rng, used, ForestSpotKind.Stone, ForestTuning.TargetStone - placed, null);
                if (placed < ForestTuning.TargetStone)
                    PickSpacedSpotsFast(map, rockBorderCands, rng, used, ForestSpotKind.Stone, ForestTuning.TargetStone - placed, propOccupied);
            }

            if (tags.Herbs)
            {
                int tallTarget = (int)Math.Round(ForestTuning.TargetHerbs * MeadowTuning.HerbTallGrassShare);
                int placed = PickSpacedSpotsFast(map, tallHerbCands, rng, used, ForestSpotKind.Herb, tallTarget, null);
                if (placed < ForestTuning.TargetHerbs)
                    placed += PickSpacedSpotsFast(map, grassHerbCands, rng, used, ForestSpotKind.Herb, ForestTuning.TargetHerbs - placed, null);
                if (placed < ForestTuning.TargetHerbs)
                    PickSpacedSpotsFast(map, tallHerbCands, rng, used, ForestSpotKind.Herb, ForestTuning.TargetHerbs - placed, null);
            }

            int woodPlaced = PickSpacedSpotsFast(map, treeWoodCands, rng, used, ForestSpotKind.Wood, ForestTuning.TargetWood, null);
            if (woodPlaced < ForestTuning.TargetWood)
            {
                int[] spacings = { ForestTuning.PreferredResourceSpacing, ForestTuning.MinResourceSpacing };
                for (int p = 0; p < spacings.Length && woodPlaced < ForestTuning.TargetWood; p++)
                {
                    int spSq = spacings[p] * spacings[p];
                    int rem = borderWoodCands.Count;
                    while (rem > 0 && woodPlaced < ForestTuning.TargetWood)
                    {
                        int pick = rng.Next(rem);
                        var (cx, cz) = borderWoodCands[pick];
                        rem--;
                        borderWoodCands[pick] = borderWoodCands[rem];
                        borderWoodCands[rem] = (cx, cz);

                        if (!ForestGenerator.Spaced(used, cx, cz, spSq)) continue;
                        if (ForestGenerator.FindFreeAdjacentThicket(ground, w, h, propOccupied, cx, cz, out int tx, out int tz))
                            ForestGenerator.AddProp(map.Props, propOccupied, w, rng, tx, tz, ForestPropKind.Tree,
                                ForestTuning.TreeMinScale, ForestTuning.TreeMaxScale);
                        map.Spots.Add(new ForestSpot { Kind = ForestSpotKind.Wood, X = cx, Z = cz });
                        used.Add((cx, cz));
                        woodPlaced++;
                    }
                }
            }

            int placedCamp = PickSpacedSpotsFast(map, campItemCands, rng, used, ForestSpotKind.Item, ForestTuning.CampItemCount, null);
            PickSpacedSpotsFast(map, farItemCands, rng, used, ForestSpotKind.Item, Math.Max(0, ForestTuning.TargetItems - placedCamp), null);
        }

        static int PickSpacedSpotsFast(ForestMap map, List<(int X, int Z)> cands, Random rng, List<(int X, int Z)> used,
            ForestSpotKind kind, int target, bool[] rockOccupied)
        {
            if (cands == null || cands.Count == 0 || target <= 0) return 0;
            int w = map.Nav.Width, h = map.Nav.Height;
            int placed = 0;
            int[] spacings = { ForestTuning.PreferredResourceSpacing, ForestTuning.MinResourceSpacing };
            for (int p = 0; p < spacings.Length && placed < target; p++)
            {
                int spSq = spacings[p] * spacings[p];
                int rem = cands.Count;
                while (rem > 0 && placed < target)
                {
                    int pick = rng.Next(rem);
                    var (cx, cz) = cands[pick];
                    rem--;
                    cands[pick] = cands[rem];
                    cands[rem] = (cx, cz);

                    if (!ForestGenerator.Spaced(used, cx, cz, spSq)) continue;
                    if (rockOccupied != null)
                    {
                        if (!ForestGenerator.FindFreeAdjacentThicket(map.Ground, w, h, rockOccupied, cx, cz, out int rx, out int rz)) continue;
                        ForestGenerator.AddProp(map.Props, rockOccupied, w, rng, rx, rz, ForestPropKind.Rock,
                            ForestTuning.RockMinScale, ForestTuning.RockMaxScale);
                    }
                    map.Spots.Add(new ForestSpot { Kind = kind, X = cx, Z = cz });
                    used.Add((cx, cz));
                    placed++;
                }
            }
            return placed;
        }

        // ---------- Validation ----------

        static bool Validate(ForestMap map, Tags tags, CaveFlow flow, int campX, int campZ,
            int p1X, int p1Z, int p2X, int p2Z, List<(int X, int Z)> streamCells, List<(int X, int Z)> ruinsBuildingCells,
            List<(int X, int Z)> lairCells, List<(int X, int Z)> clearingCells, int hollowRimInner, int hollowRimOuter)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height, total = w * h;
            if (!nav.Relief) return false;

            var cells = nav.Cells;
            var heights = nav.Heights;
            var ground = map.Ground;
            var seeOver = nav.SeeOver;
            int minCampPathSq = MeadowTuning.MinCampPathDistance * MeadowTuning.MinCampPathDistance;

            int walkable = 0, reachableWalkable = 0, tallGrass = 0;
            float minH = float.MaxValue, maxH = float.MinValue;
            var cliffCells = new List<(int X, int Z)>();

            // Single combined grid pass: openness, reachability, tall grass, height bounds, step limits, cliff SeeOver, road camp clearance.
            for (int z = 0; z < h; z++)
            {
                int row = z * w;
                bool hasNextZ = z + 1 < h;
                int nextRow = row + w;
                int cdz = z - campZ;
                int cdzSq = cdz * cdz;

                for (int x = 0; x < w; x++)
                {
                    int idx = row + x;
                    var g = ground[idx];
                    if (cells[idx] != CaveCell.Rock)
                    {
                        walkable++;
                        if (flow.DistanceAt(x, z) >= 0) reachableWalkable++;
                        if (g == ForestGround.TallGrass) tallGrass++;

                        float ha = heights[idx];
                        if (ha < minH) minH = ha;
                        if (ha > maxH) maxH = ha;

                        if (x + 1 < w && cells[idx + 1] != CaveCell.Rock
                            && Math.Abs(ha - heights[idx + 1]) > ReliefTuning.MaxWalkStep)
                            return false;
                        if (hasNextZ)
                        {
                            if (cells[nextRow + x] != CaveCell.Rock
                                && Math.Abs(ha - heights[nextRow + x]) > ReliefTuning.MaxWalkStep)
                                return false;
                            if (x + 1 < w && cells[nextRow + x + 1] != CaveCell.Rock
                                && Math.Abs(ha - heights[nextRow + x + 1]) > ReliefTuning.MaxDiagStep)
                                return false;
                            if (x > 0 && cells[nextRow + x - 1] != CaveCell.Rock
                                && Math.Abs(ha - heights[nextRow + x - 1]) > ReliefTuning.MaxDiagStep)
                                return false;
                        }

                        if (tags.Path && g == ForestGround.Path)
                        {
                            int cdx = x - campX;
                            if (cdx * cdx + cdzSq < minCampPathSq) return false;
                        }
                    }
                    else if (g == ForestGround.Cliff)
                    {
                        if (seeOver == null || !seeOver[idx]) return false;
                        cliffCells.Add((x, z));
                    }
                }
            }

            if (walkable == 0) return false;
            float walkShare = walkable / (float)total;
            if (walkShare < MeadowTuning.MinWalkableShare) return false;
            if (reachableWalkable != walkable) return false;

            float range = maxH - minH;
            if (range < MeadowTuning.MinHeightRange || range > MeadowTuning.MaxHeightRange) return false;

            int cliffBands = CountCliffBandsFromCells(ground, w, h, cliffCells);
            if (cliffBands < MeadowTuning.MinCliffBands || cliffBands > MeadowTuning.MaxCliffBands) return false;

            float tgShare = tallGrass / (float)walkable;
            if (tgShare < MeadowTuning.MinTallGrassShare || tgShare > MeadowTuning.MaxTallGrassShare) return false;
            if (!HasHiddenCampApproach(map, flow, campX, campZ)) return false;

            if (flow.DistanceAt(campX, campZ) < MeadowTuning.MinCampDistance) return false;
            float campH = nav.HeightAt(campX, campZ);
            float rimAvg = AverageRingHeight(nav, campX, campZ, hollowRimInner, hollowRimOuter, true);
            if (rimAvg < campH + MeadowTuning.CampHollowMinRimRise) return false;

            if (lairCells != null)
                for (int i = 0; i < lairCells.Count; i++)
                    if (Math.Abs(heights[lairCells[i].Z * w + lairCells[i].X] - campH) > MeadowTuning.WaterLevelEpsilon)
                        return false;

            if (tags.Clearing && clearingCells != null && clearingCells.Count > 0)
            {
                float clearH = heights[clearingCells[0].Z * w + clearingCells[0].X];
                for (int i = 1; i < clearingCells.Count; i++)
                    if (Math.Abs(heights[clearingCells[i].Z * w + clearingCells[i].X] - clearH) > MeadowTuning.WaterLevelEpsilon)
                        return false;
            }

            if (nav.ChamberAt(campX, campZ) != nav.CoreChamberId) return false;
            if (SiteCatalog.CountOpenCampCells(map) < SiteTuning.MinLairOpenInteriorCells) return false;
            int campItemCount = 0;
            for (int i = 0; i < map.Spots.Count; i++)
                if (map.Spots[i].Kind == ForestSpotKind.Item && nav.ChamberAt(map.Spots[i].X, map.Spots[i].Z) == nav.CoreChamberId)
                    campItemCount++;
            if (campItemCount < ForestTuning.CampItemCount) return false;
            if (!SiteCatalog.HasAtLeastTwoWaysIntoLair(map, campX, campZ)) return false;

            if (!HasHigherGroundSightToPatrol(nav, flow, p1X, p1Z) && !HasHigherGroundSightToPatrol(nav, flow, p2X, p2Z))
                return false;

            if (tags.Stream)
            {
                if (streamCells.Count == 0) return false;
                float waterH = heights[streamCells[0].Z * w + streamCells[0].X];
                for (int i = 1; i < streamCells.Count; i++)
                    if (Math.Abs(heights[streamCells[i].Z * w + streamCells[i].X] - waterH) > MeadowTuning.WaterLevelEpsilon)
                        return false;
            }

            if (tags.Path && !RoadConnectsToNorthBorder(map)) return false;

            if (tags.Farm)
            {
                var farmSpots = map.SpotsOf(ForestSpotKind.Farm);
                if (farmSpots.Count < 1 || map.At(farmSpots[0].X, farmSpots[0].Z) != ForestGround.Field) return false;
            }
            if (!SiteCatalog.BuildingPropsMatchGrid(map)) return false;
            for (int i = 0; i < map.Props.Count; i++)
                if (SiteCatalog.HasDoor(map.Props[i].Kind))
                {
                    var door = SiteCatalog.DoorCell(map.Props[i]);
                    if (!nav.Walkable(door.X, door.Z) || flow.DistanceAt(door.X, door.Z) < 0) return false;
                }

            if (tags.Ruins)
            {
                if (ruinsBuildingCells.Count < MeadowTuning.RuinsMinBuildingCells) return false;
                float midH = minH + range * MeadowTuning.RuinsMinRelativeHeight;
                for (int i = 0; i < ruinsBuildingCells.Count; i++)
                    if (heights[ruinsBuildingCells[i].Z * w + ruinsBuildingCells[i].X] < midH) return false;
            }

            for (int i = 0; i < map.Props.Count; i++)
                if (map.Props[i].Kind == ForestPropKind.Pine) return false;

            var spotCounts = new int[MeadowTuning.SpotKindCount];
            for (int i = 0; i < map.Spots.Count; i++)
            {
                var s = map.Spots[i];
                if (!nav.Walkable(s.X, s.Z) || flow.DistanceAt(s.X, s.Z) < 0)
                    return false;
                int k = (int)s.Kind;
                if (k >= 0 && k < spotCounts.Length) spotCounts[k]++;
            }

            if (spotCounts[(int)ForestSpotKind.Entrance] != 1
                || spotCounts[(int)ForestSpotKind.Camp] != 1
                || spotCounts[(int)ForestSpotKind.Patrol] != 2
                || spotCounts[(int)ForestSpotKind.Wood] < ForestTuning.MinWood
                || spotCounts[(int)ForestSpotKind.Item] < ForestTuning.MinItems
                || (tags.Farm && spotCounts[(int)ForestSpotKind.Farm] < 1)
                || (tags.Clearing && spotCounts[(int)ForestSpotKind.Clearing] < 1)
                || (tags.Herbs && spotCounts[(int)ForestSpotKind.Herb] < ForestTuning.MinHerbs)
                || (tags.Rocks && spotCounts[(int)ForestSpotKind.Stone] < ForestTuning.MinStone)
                || (tags.Stream && spotCounts[(int)ForestSpotKind.Fish] < ForestTuning.MinFish))
                return false;

            return true;
        }

        public static int CountCliffBands(ForestMap map)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            var cliffCells = new List<(int X, int Z)>();
            for (int z = 0; z < h; z++)
            {
                int row = z * w;
                for (int x = 0; x < w; x++)
                    if (map.Ground[row + x] == ForestGround.Cliff)
                        cliffCells.Add((x, z));
            }
            return CountCliffBandsFromCells(map.Ground, w, h, cliffCells);
        }

        static int CountCliffBandsFromCells(ForestGround[] ground, int w, int h, List<(int X, int Z)> cliffCells)
        {
            if (cliffCells.Count == 0) return 0;
            var visited = new bool[w * h];
            var queue = new Queue<(int X, int Z)>();
            int bands = 0;

            for (int i = 0; i < cliffCells.Count; i++)
            {
                var (sx, sz) = cliffCells[i];
                int startIdx = sz * w + sx;
                if (visited[startIdx]) continue;
                int size = 0;
                visited[startIdx] = true;
                queue.Enqueue((sx, sz));
                while (queue.Count > 0)
                {
                    var (cx, cz) = queue.Dequeue();
                    size++;
                    for (int d = 0; d < ForestGenerator.Dir8.Length; d++)
                    {
                        int nx = cx + ForestGenerator.Dir8[d].dx, nz = cz + ForestGenerator.Dir8[d].dz;
                        if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                        int nIdx = nz * w + nx;
                        if (visited[nIdx] || ground[nIdx] != ForestGround.Cliff) continue;
                        visited[nIdx] = true;
                        queue.Enqueue((nx, nz));
                    }
                }
                if (size >= MeadowTuning.MinCliffBandCells) bands++;
            }
            return bands;
        }

        static bool HasHiddenCampApproach(ForestMap map, CaveFlow flow, int campX, int campZ)
        {
            var nav = map.Nav;
            var campW = nav.CellToWorld(campX, campZ);
            int r = MeadowTuning.CampApproachMaxDist, r2 = r * r;
            int minR2 = MeadowTuning.CampApproachMinDist * MeadowTuning.CampApproachMinDist;
            int hiddenCount = 0;

            int x0 = Math.Max(0, campX - r), x1 = Math.Min(nav.Width - 1, campX + r);
            int z0 = Math.Max(0, campZ - r), z1 = Math.Min(nav.Height - 1, campZ + r);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    int d2 = (x - campX) * (x - campX) + (z - campZ) * (z - campZ);
                    if (d2 > r2 || d2 < minR2) continue;
                    if (map.Ground[z * nav.Width + x] != ForestGround.TallGrass || flow.DistanceAt(x, z) < 0) continue;
                    if (!CaveNav.CanSpot(map, campW, nav.CellToWorld(x, z)))
                    {
                        hiddenCount++;
                        if (hiddenCount >= MeadowTuning.CampApproachMinCells) return true;
                    }
                }
            return false;
        }

        static bool HasHigherGroundSightToPatrol(CaveMap nav, CaveFlow flow, int px, int pz)
        {
            float patrolH = nav.HeightAt(px, pz);
            float needH = patrolH + MeadowTuning.PatrolVantageMinElevation;
            var patrolW = nav.CellToWorld(px, pz);
            int r = MeadowTuning.PatrolVantageMaxDist, r2 = r * r;
            int minR2 = MeadowTuning.PatrolVantageMinDist * MeadowTuning.PatrolVantageMinDist;
            int step = MeadowTuning.PatrolVantageStep;
            int w = nav.Width;

            int x0 = Math.Max(MeadowTuning.Border, px - r), x1 = Math.Min(w - MeadowTuning.Border - 1, px + r);
            int z0 = Math.Max(MeadowTuning.Border, pz - r), z1 = Math.Min(nav.Height - MeadowTuning.Border - 1, pz + r);
            var vantages = new List<(int X, int Z, float H)>();
            for (int z = z0; z <= z1; z += step)
                for (int x = x0; x <= x1; x += step)
                {
                    int d2 = (x - px) * (x - px) + (z - pz) * (z - pz);
                    if (d2 < minR2 || d2 > r2) continue;
                    int idx = z * w + x;
                    if (nav.Cells[idx] == CaveCell.Rock || flow.DistanceAt(x, z) < 0) continue;
                    float hv = nav.Heights[idx];
                    if (hv >= needH) vantages.Add((x, z, hv));
                }

            // Test highest vantage points first so unobstructed hilltop sightlines succeed on the earliest ClearSight call.
            vantages.Sort((a, b) => b.H.CompareTo(a.H));
            for (int i = 0; i < vantages.Count; i++)
                if (CaveNav.ClearSight(nav, nav.CellToWorld(vantages[i].X, vantages[i].Z), patrolW))
                    return true;
            return false;
        }

        static bool RoadConnectsToNorthBorder(ForestMap map)
        {
            int w = map.Nav.Width, h = map.Nav.Height;
            int sx = map.Nav.Entrance.X, sz = map.Nav.Entrance.Z, northZ = h - MeadowTuning.Border - 1;

            bool IsRoad(ForestGround g) => g == ForestGround.Path || g == ForestGround.Shallow;
            if (!IsRoad(map.At(sx, sz))) return false;

            var visited = new bool[w * h];
            var queue = new Queue<(int X, int Z)>();
            visited[sz * w + sx] = true;
            queue.Enqueue((sx, sz));
            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                if (cz == northZ && map.At(cx, cz) == ForestGround.Path) return true;
                for (int i = 0; i < ForestGenerator.Dir4.Length; i++)
                {
                    int nx = cx + ForestGenerator.Dir4[i].dx, nz = cz + ForestGenerator.Dir4[i].dz;
                    if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                    int idx = nz * w + nx;
                    if (visited[idx] || !IsRoad(map.Ground[idx])) continue;
                    visited[idx] = true;
                    queue.Enqueue((nx, nz));
                }
            }
            return false;
        }

        // ---------- Geometry helpers ----------

        static float AverageCellHeight(CaveMap nav, List<(int X, int Z)> cells)
        {
            double sum = 0;
            int w = nav.Width;
            for (int i = 0; i < cells.Count; i++)
                sum += nav.Heights[cells[i].Z * w + cells[i].X];
            return cells.Count > 0 ? (float)(sum / cells.Count) : 0f;
        }

        static float AverageRingHeight(CaveMap nav, int cx, int cz, int innerR, int outerR, bool walkableOnly)
        {
            int w = nav.Width, h = nav.Height;
            int in2 = innerR * innerR, out2 = outerR * outerR;
            int x0 = Math.Max(0, cx - outerR), x1 = Math.Min(w - 1, cx + outerR);
            int z0 = Math.Max(0, cz - outerR), z1 = Math.Min(h - 1, cz + outerR);
            double sum = 0;
            int count = 0;
            for (int z = z0; z <= z1; z++)
            {
                int dz = z - cz;
                int dz2 = dz * dz;
                int row = z * w;
                for (int x = x0; x <= x1; x++)
                {
                    int dx = x - cx;
                    int d2 = dx * dx + dz2;
                    if (d2 < in2 || d2 > out2) continue;
                    int idx = row + x;
                    if (walkableOnly && nav.Cells[idx] == CaveCell.Rock) continue;
                    sum += nav.Heights[idx];
                    count++;
                }
            }
            return count > 0 ? (float)(sum / count) : nav.HeightAt(cx, cz);
        }

        static bool TouchesFlag4(bool[] flags, int w, int h, int x, int z)
        {
            for (int i = 0; i < ForestGenerator.Dir4.Length; i++)
            {
                int nx = x + ForestGenerator.Dir4[i].dx, nz = z + ForestGenerator.Dir4[i].dz;
                if (nx >= 0 && nx < w && nz >= 0 && nz < h && flags[nz * w + nx]) return true;
            }
            return false;
        }

        static void MarkDisk(bool[] mask, int w, int h, int cx, int cz, int radius)
        {
            int r2 = radius * radius;
            int x0 = Math.Max(0, cx - radius), x1 = Math.Min(w - 1, cx + radius);
            int z0 = Math.Max(0, cz - radius), z1 = Math.Min(h - 1, cz + radius);
            for (int z = z0; z <= z1; z++)
            {
                int dz = z - cz;
                int dz2 = dz * dz;
                int row = z * w;
                for (int x = x0; x <= x1; x++)
                    if ((x - cx) * (x - cx) + dz2 <= r2)
                        mask[row + x] = true;
            }
        }

        static void MarkRect(bool[] mask, int w, int h, int minX, int maxX, int minZ, int maxZ)
        {
            int x0 = Math.Max(0, minX), x1 = Math.Min(w - 1, maxX);
            int z0 = Math.Max(0, minZ), z1 = Math.Min(h - 1, maxZ);
            for (int z = z0; z <= z1; z++)
            {
                int row = z * w;
                for (int x = x0; x <= x1; x++)
                    mask[row + x] = true;
            }
        }
    }
}
