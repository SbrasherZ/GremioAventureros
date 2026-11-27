using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum FarmSiteKind
    {
        Smallholding,
        ManorFarm,
        Mill,
        Hamlet,
        BurntFarm,
    }

    public enum RuinsSiteKind
    {
        BrokenWalls,
        Watchtower,
        StoneCircle,
    }

    public enum LairSiteKind
    {
        StoneFort,
        BanditCamp,
        GoblinCamp,
        BeastDen,
        OldCrypt,
    }

    public enum ClearingSiteKind
    {
        HunterCabin,
        WoodcutterYard,
        CharcoalBurner,
        WaysideShrine,
        WreckedWagon,
        Watchtower,
    }

    public enum SiteFacing : byte
    {
        North,
        East,
        South,
        West,
    }

    /// <summary>
    /// Named constants for building site footprints, dimensions, jitter, and deterministic selection.
    /// </summary>
    public static class SiteTuning
    {
        public const int FarmSiteCount = 5;
        public const int RuinsSiteCount = 3;
        public const int LairSiteCount = 5;
        public const int ClearingSiteCount = 6;
        public const uint FarmPickSalt = 0x4f1bbcdcu;
        public const uint RuinsPickSalt = 0x9e3779b9u;
        public const uint LairPickSalt = 0x6b43a9b5u;
        public const uint ClearingPickSalt = 0x3c6ef372u;
        public const uint HashMulA = 0x7feb352du;
        public const uint HashMulB = 0x846ca68bu;
        public const int HashShiftA = 16;
        public const int HashShiftB = 15;

        public const float FacingNorthTurn = 0f;
        public const float FacingEastTurn = 90f;
        public const float FacingSouthTurn = 180f;
        public const float FacingWestTurn = 270f;

        public const int PerimeterMargin = 1;
        public const int FenceBorderCells = 2;
        public const int FencePostStep = 2;
        public const int SmallPositionJitter = 1;
        public const int QuarterTurnCount = 4;
        public const int StandardGateWidth = 3;
        public const int NarrowGateWidth = 2;
        public const int BurntFenceGapShort = 2;
        public const int BurntFenceGapMedium = 3;
        public const int BurntFenceGapWide = 4;
        public const double NeglectedFieldWeedChance = 0.28;

        // Smallholding (classic small farmhouse + one fenced field)
        public const int SmallholdingFieldWidth = 14;
        public const int SmallholdingFieldHeight = 10;
        public const int SmallholdingFieldJitter = 1;
        public const int SmallholdingHouseWidth = 6;
        public const int SmallholdingHouseHeight = 5;
        public const int SmallholdingHouseGap = 1;
        public const int SmallholdingHouseZOffset = 2;
        public const int SmallholdingHouseZJitter = 1;

        // Manor farm (large meadow form ~42x29, compact forest form 33x21)
        public const int ManorMeadowWidth = 42;
        public const int ManorMeadowHeight = 29;
        public const int ManorMeadowFieldW = 15;
        public const int ManorMeadowFieldH = 12;
        public const int ManorMeadowLaneZ0 = 13;
        public const int ManorMeadowLaneZ1 = 15;
        public const int ManorMeadowLaneEndX = 34;
        public const int ManorMeadowNorthFieldZ = 16;
        public const int ManorMeadowCorralX = 17;
        public const int ManorMeadowCorralZ = 19;
        public const int ManorMeadowCorralW = 9;
        public const int ManorMeadowCorralH = 9;
        public const int ManorMeadowStableX = 17;
        public const int ManorMeadowStableZ = 2;
        public const int ManorMeadowStableW = 9;
        public const int ManorMeadowStableH = 5;
        public const int ManorMeadowHouseX = 27;
        public const int ManorMeadowHouseZ = 2;
        public const int ManorMeadowHouseW = 14;
        public const int ManorMeadowHouseH = 8;
        public const int ManorMeadowBarnX = 28;
        public const int ManorMeadowBarnZ = 18;
        public const int ManorMeadowBarnW = 12;
        public const int ManorMeadowBarnH = 9;

        public const int ManorForestWidth = 33;
        public const int ManorForestHeight = 21;
        public const int ManorForestFieldW = 10;
        public const int ManorForestFieldH = 8;
        public const int ManorForestLaneZ0 = 9;
        public const int ManorForestLaneZ1 = 11;
        public const int ManorForestLaneEndX = 26;
        public const int ManorForestNorthFieldZ = 12;
        public const int ManorForestCorralX = 12;
        public const int ManorForestCorralZ = 13;
        public const int ManorForestCorralW = 7;
        public const int ManorForestCorralH = 7;
        public const int ManorForestStableX = 12;
        public const int ManorForestStableZ = 2;
        public const int ManorForestStableW = 7;
        public const int ManorForestStableH = 4;
        public const int ManorForestHouseX = 20;
        public const int ManorForestHouseZ = 2;
        public const int ManorForestHouseW = 12;
        public const int ManorForestHouseH = 7;
        public const int ManorForestBarnX = 20;
        public const int ManorForestBarnZ = 12;
        public const int ManorForestBarnW = 11;
        public const int ManorForestBarnH = 7;

        // Mill (round-looking ~7x7 mill tower, miller house, shed, two wheat fields)
        public const int MillTowerSize = 7;
        public const int MillMeadowWidth = 36;
        public const int MillMeadowHeight = 24;
        public const int MillMeadowFieldW = 14;
        public const int MillMeadowFieldH = 10;
        public const int MillMeadowLaneZ0 = 11;
        public const int MillMeadowLaneZ1 = 12;
        public const int MillMeadowNorthFieldZ = 13;
        public const int MillMeadowTowerX = 17;
        public const int MillMeadowTowerZ = 8;
        public const int MillMeadowHouseX = 27;
        public const int MillMeadowHouseZ = 15;
        public const int MillMeadowHouseW = 7;
        public const int MillMeadowHouseH = 6;
        public const int MillMeadowShedX = 27;
        public const int MillMeadowShedZ = 3;
        public const int MillMeadowShedW = 6;
        public const int MillMeadowShedH = 5;

        public const int MillForestWidth = 31;
        public const int MillForestHeight = 20;
        public const int MillForestFieldW = 11;
        public const int MillForestFieldH = 8;
        public const int MillForestLaneZ0 = 9;
        public const int MillForestLaneZ1 = 10;
        public const int MillForestNorthFieldZ = 11;
        public const int MillForestTowerX = 14;
        public const int MillForestTowerZ = 6;
        public const int MillForestHouseX = 23;
        public const int MillForestHouseZ = 12;
        public const int MillForestHouseW = 6;
        public const int MillForestHouseH = 5;
        public const int MillForestShedX = 23;
        public const int MillForestShedZ = 3;
        public const int MillForestShedW = 5;
        public const int MillForestShedH = 4;

        // Hamlet (4 to 6 cottages of varied sizes around a central well, with two vegetable plots)
        public const int HamletMinCottages = 4;
        public const int HamletMaxCottages = 6;
        public const int WellSize = 2;

        public const int HamletMeadowWidth = 38;
        public const int HamletMeadowHeight = 26;
        public const int HamletMeadowPlotW = 8;
        public const int HamletMeadowPlotH = 10;
        public const int HamletMeadowNorthPlotZ = 15;
        public const int HamletMeadowLaneZ0 = 11;
        public const int HamletMeadowLaneZ1 = 14;
        public const int HamletMeadowWellX = 19;
        public const int HamletMeadowWellZ = 12;
        public const int HamletMeadowGreenTrailEndX = 27;

        public const int HamletForestWidth = 32;
        public const int HamletForestHeight = 21;
        public const int HamletForestPlotW = 6;
        public const int HamletForestPlotH = 8;
        public const int HamletForestNorthPlotZ = 12;
        public const int HamletForestLaneZ0 = 9;
        public const int HamletForestLaneZ1 = 11;
        public const int HamletForestWellX = 15;
        public const int HamletForestWellZ = 9;
        public const int HamletForestGreenTrailEndX = 23;

        // Burnt farm (broken charred walls of a house and barn with walkable gaps, partial fences, neglected field)
        public const int BurntMeadowWidth = 36;
        public const int BurntMeadowHeight = 24;
        public const int BurntMeadowFieldX = 1;
        public const int BurntMeadowFieldZ = 2;
        public const int BurntMeadowFieldW = 15;
        public const int BurntMeadowFieldH = 20;
        public const int BurntMeadowApproachZ0 = 10;
        public const int BurntMeadowApproachZ1 = 12;
        public const int BurntMeadowHouseX = 19;
        public const int BurntMeadowHouseZ = 2;
        public const int BurntMeadowBarnX = 20;
        public const int BurntMeadowBarnZ = 13;

        public const int BurntForestWidth = 30;
        public const int BurntForestHeight = 19;
        public const int BurntForestFieldX = 1;
        public const int BurntForestFieldZ = 2;
        public const int BurntForestFieldW = 13;
        public const int BurntForestFieldH = 15;
        public const int BurntForestApproachZ0 = 8;
        public const int BurntForestApproachZ1 = 10;
        public const int BurntForestHouseX = 16;
        public const int BurntForestHouseZ = 2;
        public const int BurntForestBarnX = 17;
        public const int BurntForestBarnZ = 11;

        // Ruins (11x11 local box centered at (5,5), all cells inside RuinsPadRadius = 6)
        public const int RuinsBoxSize = 11;
        public const int RuinsBoxHalf = 5;
        public const int RuinsQuarterTurns = 4;

        // Lair gameplay and validation thresholds
        public const int MinLairOpenInteriorCells = 40;
        public const int MinLairOpeningWidth = 2;
        public const int MinLairWaysIn = 2;

        // Stone fort (showpiece: meadow 34x28, forest 28x22 or 28x21 when river+stream are both present)
        public const int FortMeadowWidth = 34;
        public const int FortMeadowHeight = 28;
        public const int FortMeadowTowerSize = 4;
        public const int FortMeadowGateWidth = 4;
        public const int FortMeadowKeepW = 8;
        public const int FortMeadowKeepD = 6;
        public const int FortMeadowKeepZFromNorth = 11;
        public const int FortMeadowCampRadius = 17;
        public const int FortMeadowCoverWallAX = 7;
        public const int FortMeadowCoverWallAZ = 8;
        public const int FortMeadowCoverWallAW = 4;
        public const int FortMeadowCoverWallBX = 24;
        public const int FortMeadowCoverWallBZ = 9;
        public const int FortMeadowCoverWallBD = 4;

        public const int FortForestWidth = 28;
        public const int FortForestHeight = 22;
        public const int FortForestTightHeight = 21;
        public const int FortForestTowerSize = 3;
        public const int FortForestGateWidth = 3;
        public const int FortForestKeepW = 6;
        public const int FortForestKeepD = 5;
        public const int FortForestKeepZFromNorth = 9;
        public const int FortForestCampRadius = 14;
        public const int FortForestCoverWallAX = 6;
        public const int FortForestCoverWallAZ = 6;
        public const int FortForestCoverWallAW = 3;
        public const int FortForestCoverWallBX = 20;
        public const int FortForestCoverWallBZ = 7;
        public const int FortForestCoverWallBD = 3;

        public const int FortMinTowers = 2;
        public const int FortMaxTowers = 4;
        public const int FortCornerCount = 4;
        public const int FortGatePierSize = 2;
        public const int FortBreachWidth = 3;
        public const int FortKeepCampOffset = 4;

        // Bandit camp (wooden palisade with two 3-cell openings, tents, campfire, plank lookout, crates)
        public const int BanditMeadowWidth = 22;
        public const int BanditMeadowHeight = 18;
        public const int BanditMeadowCampRadius = 11;
        public const int BanditForestWidth = 20;
        public const int BanditForestHeight = 16;
        public const int BanditForestCampRadius = 10;
        public const int BanditOpeningWidth = 3;
        public const int BanditLookoutSize = 3;
        public const int BanditLookoutInset = 5;
        public const int BanditCampSpotSouthOffset = 2;
        public const int BanditTrailHalfSpan = 3;

        // Goblin camp (crooked huts of branches and hides, spiked stakes, bone totems, bonfire)
        public const int GoblinMeadowWidth = 22;
        public const int GoblinMeadowHeight = 18;
        public const int GoblinMeadowCampRadius = 11;
        public const int GoblinForestWidth = 18;
        public const int GoblinForestHeight = 16;
        public const int GoblinForestCampRadius = 9;
        public const int GoblinCampSpotSouthOffset = 2;
        public const int GoblinTrailHalfSpan = 3;

        // Beast den (rock outcrop with dark cave mouth, boulders and bones)
        public const int BeastMeadowWidth = 20;
        public const int BeastMeadowHeight = 18;
        public const int BeastMeadowCampRadius = 10;
        public const int BeastMeadowOutcropX = 7;
        public const int BeastMeadowOutcropZ = 11;
        public const int BeastMeadowOutcropW = 6;
        public const int BeastMeadowOutcropD = 5;
        public const int BeastForestWidth = 18;
        public const int BeastForestHeight = 16;
        public const int BeastForestCampRadius = 9;
        public const int BeastForestOutcropX = 6;
        public const int BeastForestOutcropZ = 10;
        public const int BeastForestOutcropW = 6;
        public const int BeastForestOutcropD = 4;
        public const int BeastCampSpotZ = 7;

        // Old crypt (small stone mausoleum, broken columns, graves and altar)
        public const int CryptMeadowWidth = 20;
        public const int CryptMeadowHeight = 18;
        public const int CryptMeadowCampRadius = 10;
        public const int CryptMeadowMausoleumX = 7;
        public const int CryptMeadowMausoleumZ = 11;
        public const int CryptMeadowMausoleumW = 6;
        public const int CryptMeadowMausoleumD = 5;
        public const int CryptForestWidth = 18;
        public const int CryptForestHeight = 16;
        public const int CryptForestCampRadius = 9;
        public const int CryptForestMausoleumX = 6;
        public const int CryptForestMausoleumZ = 10;
        public const int CryptForestMausoleumW = 6;
        public const int CryptForestMausoleumD = 4;
        public const int CryptAltarW = 2;
        public const int CryptAltarD = 1;
        public const int CryptAltarZ = 6;
        public const int CryptCampSpotZ = 8;
        public const int CryptColumnWestX = 4;
        public const int CryptColumnEastInset = 5;
        public const int CryptColumnSouthZ = 4;
        public const int CryptColumnMidZ = 8;
        public const int CryptColumnNorthZ = 12;
        public const int CryptAisleWidth = 4;

        // Clearing points of interest (11x11 square plan with walkable outer ring at 0 and 10)
        public const int ClearingBoxSize = 11;
        public const int ClearingBoxHalf = 5;
        public const int ClearingMinRadius = 7;
        public const int ClearingQuarterTurns = 4;

        // Hunter cabin POI
        public const int HunterCabinX = 2;
        public const int HunterCabinZ = 6;
        public const int HunterCabinW = 4;
        public const int HunterCabinD = 3;
        public const int HunterRackX = 7;
        public const int HunterRackZ = 6;
        public const int HunterRackW = 2;
        public const int HunterRackD = 1;
        public const int HunterWoodpileX = 2;
        public const int HunterWoodpileZ = 2;
        public const int HunterWoodpileW = 2;
        public const int HunterWoodpileD = 1;
        public const int HunterYardX = 3;
        public const int HunterYardZ = 3;
        public const int HunterYardW = 5;
        public const int HunterYardD = 3;
        public const int HunterSpotX = 4;
        public const int HunterSpotZ = 4;
        public const int HunterFireX = 6;
        public const int HunterFireZ = 4;
        public const int HunterStumpX = 5;
        public const int HunterStumpZ = 3;

        // Woodcutter yard POI
        public const int WoodcutterShedX = 1;
        public const int WoodcutterShedZ = 6;
        public const int WoodcutterShedW = 4;
        public const int WoodcutterShedD = 3;
        public const int WoodcutterNorthPileX = 6;
        public const int WoodcutterNorthPileZ = 8;
        public const int WoodcutterNorthPileW = 4;
        public const int WoodcutterNorthPileD = 1;
        public const int WoodcutterEastPileX = 9;
        public const int WoodcutterEastPileZ = 2;
        public const int WoodcutterEastPileW = 1;
        public const int WoodcutterEastPileD = 4;
        public const int WoodcutterYardX = 2;
        public const int WoodcutterYardZ = 2;
        public const int WoodcutterYardW = 6;
        public const int WoodcutterYardD = 4;
        public const int WoodcutterSpotX = 4;
        public const int WoodcutterSpotZ = 4;
        public const int WoodcutterBlockX = 5;
        public const int WoodcutterBlockZ = 5;

        // Charcoal burner POI
        public const int CharcoalLeanToX = 2;
        public const int CharcoalLeanToZ = 7;
        public const int CharcoalLeanToW = 3;
        public const int CharcoalLeanToD = 2;
        public const int CharcoalMoundSize = 2;
        public const int CharcoalMoundAX = 6;
        public const int CharcoalMoundAZ = 6;
        public const int CharcoalMoundBX = 6;
        public const int CharcoalMoundBZ = 2;
        public const int CharcoalMoundCX = 2;
        public const int CharcoalMoundCZ = 2;
        public const int CharcoalMinMounds = 2;
        public const int CharcoalMaxMounds = 3;
        public const int CharcoalYardX = 2;
        public const int CharcoalYardZ = 2;
        public const int CharcoalYardW = 7;
        public const int CharcoalYardD = 6;
        public const int CharcoalSpotX = 4;
        public const int CharcoalSpotZ = 4;

        // Wayside shrine POI
        public const int ShrineX = 4;
        public const int ShrineZ = 5;
        public const int ShrineSize = 3;
        public const int ShrinePathX = 4;
        public const int ShrinePathZ = 1;
        public const int ShrinePathW = 3;
        public const int ShrinePathD = 4;
        public const int ShrineSpotX = 5;
        public const int ShrineSpotZ = 3;

        // Wrecked wagon POI
        public const int WagonX = 4;
        public const int WagonZ = 5;
        public const int WagonW = 3;
        public const int WagonD = 2;
        public const int WagonYardX = 2;
        public const int WagonYardZ = 3;
        public const int WagonYardW = 7;
        public const int WagonYardD = 5;
        public const int WagonSpotX = 5;
        public const int WagonSpotZ = 4;
        public const int WagonWheelX = 3;
        public const int WagonWheelZ = 4;

        // Watchtower POI
        public const int WatchtowerX = 4;
        public const int WatchtowerZ = 5;
        public const int WatchtowerSize = 3;
        public const int WatchtowerYardX = 3;
        public const int WatchtowerYardZ = 3;
        public const int WatchtowerYardW = 5;
        public const int WatchtowerYardD = 5;
        public const int WatchtowerSpotX = 5;
        public const int WatchtowerSpotZ = 3;
        public const int WatchtowerFireX = 3;
        public const int WatchtowerFireZ = 3;
        public const int WatchtowerBarrelX = 7;
        public const int WatchtowerBarrelZ = 4;
    }

    public struct SiteBuilding
    {
        public ForestPropKind Kind;
        public int X, Z, Width, Depth;
        public SiteFacing Facing;
        public bool Charred;
    }

    public struct SiteField
    {
        public int X, Z, Width, Depth;
        public bool Neglected;
    }

    public struct SiteFence
    {
        public int X, Z, Width, Depth;
        public SiteFacing GateSide;
        public int GateOffset;
        public int GateWidth;
        public bool Partial;
    }

    public struct SiteRect
    {
        public int X, Z, Width, Depth;
        public ForestGround Ground;
    }

    public struct SiteDecor
    {
        public ForestPropKind Kind;
        public int X, Z;
        public SiteFacing Facing;
        public float Scale;
    }

    public sealed class SitePlan
    {
        public FarmSiteKind? FarmKind;
        public RuinsSiteKind? RuinsKind;
        public LairSiteKind? LairKind;
        public ClearingSiteKind? ClearingKind;
        public int Width, Height;
        public bool MirroredX;
        public bool StampYard = true;
        public List<SiteBuilding> Buildings = new List<SiteBuilding>();
        public List<SiteField> Fields = new List<SiteField>();
        public List<SiteFence> Fences = new List<SiteFence>();
        public List<SiteRect> YardPatches = new List<SiteRect>();
        public List<SiteDecor> Decors = new List<SiteDecor>();
        public List<(int X, int Z)> Entries = new List<(int X, int Z)>();
        public int FarmSpotX, FarmSpotZ;
        public int ApproachZ0, ApproachZ1;
        public bool HasApproach;
        public int CampRadius;
        public int InteriorX, InteriorZ, InteriorW, InteriorH;
    }

    /// <summary>
    /// Catalogue of outdoor building sites (farm variants and meadow ruins variants) plus the single shared
    /// stamping routine used by both ForestGenerator and MeadowGenerator.
    /// </summary>
    public static class SiteCatalog
    {
        struct CottageSlot
        {
            public int X, Z, MaxW, MaxD;
            public SiteFacing Facing;
            public bool AnchorNorthEdge, AnchorSouthEdge, AnchorWestEdge;
        }

        static readonly (int W, int D)[] ForestCottageSizes =
        {
            (6, 5), (5, 4), (4, 4), (6, 4), (5, 5), (4, 5),
        };

        static readonly (int W, int D)[] MeadowCottageSizes =
        {
            (7, 5), (6, 5), (5, 5), (6, 4), (5, 4), (4, 5),
        };

        static readonly CottageSlot[] ForestHamletSlots =
        {
            new CottageSlot { X = 8, Z = 14, MaxW = 6, MaxD = 5, Facing = SiteFacing.South, AnchorSouthEdge = true },
            new CottageSlot { X = 23, Z = 14, MaxW = 6, MaxD = 5, Facing = SiteFacing.South, AnchorSouthEdge = true },
            new CottageSlot { X = 8, Z = 2, MaxW = 6, MaxD = 5, Facing = SiteFacing.North, AnchorNorthEdge = true },
            new CottageSlot { X = 19, Z = 2, MaxW = 6, MaxD = 5, Facing = SiteFacing.North, AnchorNorthEdge = true },
            new CottageSlot { X = 26, Z = 8, MaxW = 5, MaxD = 5, Facing = SiteFacing.West, AnchorWestEdge = true },
            new CottageSlot { X = 15, Z = 14, MaxW = 6, MaxD = 5, Facing = SiteFacing.South, AnchorSouthEdge = true },
        };

        static readonly CottageSlot[] MeadowHamletSlots =
        {
            new CottageSlot { X = 10, Z = 18, MaxW = 7, MaxD = 6, Facing = SiteFacing.South, AnchorSouthEdge = true },
            new CottageSlot { X = 26, Z = 18, MaxW = 7, MaxD = 6, Facing = SiteFacing.South, AnchorSouthEdge = true },
            new CottageSlot { X = 10, Z = 2, MaxW = 7, MaxD = 6, Facing = SiteFacing.North, AnchorNorthEdge = true },
            new CottageSlot { X = 20, Z = 2, MaxW = 7, MaxD = 6, Facing = SiteFacing.North, AnchorNorthEdge = true },
            new CottageSlot { X = 30, Z = 10, MaxW = 6, MaxD = 6, Facing = SiteFacing.West, AnchorWestEdge = true },
            new CottageSlot { X = 18, Z = 18, MaxW = 7, MaxD = 6, Facing = SiteFacing.South, AnchorSouthEdge = true },
        };

        // 10-stone circle offsets around (0,0) with all stones non-adjacent and inside radius 5.
        static readonly (int Dx, int Dz)[] StoneCircleOffsets =
        {
            (4, 0), (3, 2), (1, 4), (-1, 4), (-3, 2),
            (-4, 0), (-3, -2), (-1, -4), (1, -4), (3, -2),
        };

        // Charred wall segments (relative to shell origin) for burnt farm house and barn shells.
        static readonly (int Dx, int Dz, int W, int D, SiteFacing Facing)[] BurntMeadowHouseWalls =
        {
            (0, 0, 1, 3, SiteFacing.East),
            (0, 6, 4, 1, SiteFacing.South),
            (7, 3, 1, 4, SiteFacing.West),
            (3, 0, 4, 1, SiteFacing.North),
        };

        static readonly (int Dx, int Dz, int W, int D, SiteFacing Facing)[] BurntMeadowBarnWalls =
        {
            (0, 0, 4, 1, SiteFacing.North),
            (7, 0, 4, 1, SiteFacing.North),
            (0, 3, 1, 5, SiteFacing.East),
            (3, 7, 5, 1, SiteFacing.South),
            (10, 3, 1, 4, SiteFacing.West),
        };

        static readonly (int Dx, int Dz, int W, int D, SiteFacing Facing)[] BurntForestHouseWalls =
        {
            (0, 0, 1, 3, SiteFacing.East),
            (0, 5, 4, 1, SiteFacing.South),
            (6, 3, 1, 3, SiteFacing.West),
            (3, 0, 4, 1, SiteFacing.North),
        };

        static readonly (int Dx, int Dz, int W, int D, SiteFacing Facing)[] BurntForestBarnWalls =
        {
            (0, 0, 4, 1, SiteFacing.North),
            (7, 0, 3, 1, SiteFacing.North),
            (0, 3, 1, 4, SiteFacing.East),
            (3, 6, 5, 1, SiteFacing.South),
            (9, 3, 1, 3, SiteFacing.West),
        };

        // Lair layout tables (local coordinates, south z=0 faces entrance).
        static readonly (int X, int Z, int W, int D, SiteFacing Facing)[] BanditForestTents =
        {
            (3, 11, 3, 2, SiteFacing.South),
            (8, 12, 3, 2, SiteFacing.South),
            (15, 4, 2, 3, SiteFacing.West),
        };

        static readonly (int X, int Z, int W, int D, SiteFacing Facing)[] BanditMeadowTents =
        {
            (3, 13, 3, 2, SiteFacing.South),
            (9, 14, 3, 2, SiteFacing.South),
            (17, 5, 2, 3, SiteFacing.West),
            (4, 3, 3, 2, SiteFacing.North),
        };

        static readonly (int X, int Z, int W, int D, SiteFacing Facing)[] BanditForestCrates =
        {
            (12, 3, 2, 1, SiteFacing.North),
            (16, 8, 1, 2, SiteFacing.West),
        };

        static readonly (int X, int Z, int W, int D, SiteFacing Facing)[] BanditMeadowCrates =
        {
            (14, 3, 2, 1, SiteFacing.North),
            (18, 9, 1, 2, SiteFacing.West),
            (7, 11, 1, 1, SiteFacing.South),
        };

        static readonly (int X, int Z, int MaxW, int MaxD, SiteFacing Facing)[] GoblinForestHutSlots =
        {
            (2, 10, 3, 3, SiteFacing.South),
            (8, 12, 3, 2, SiteFacing.South),
            (13, 9, 3, 3, SiteFacing.West),
            (13, 3, 3, 2, SiteFacing.West),
            (2, 3, 3, 2, SiteFacing.East),
        };

        static readonly (int X, int Z, int MaxW, int MaxD, SiteFacing Facing)[] GoblinMeadowHutSlots =
        {
            (3, 12, 3, 3, SiteFacing.South),
            (10, 14, 3, 3, SiteFacing.South),
            (16, 11, 3, 3, SiteFacing.West),
            (16, 4, 3, 3, SiteFacing.West),
            (3, 4, 3, 3, SiteFacing.East),
        };

        static readonly (int X, int Z, SiteFacing Facing)[] GoblinForestStakes =
        {
            (6, 1, SiteFacing.South), (11, 1, SiteFacing.South),
            (1, 7, SiteFacing.West), (1, 8, SiteFacing.West),
            (16, 7, SiteFacing.East), (6, 14, SiteFacing.North),
            (12, 13, SiteFacing.North), (5, 2, SiteFacing.South),
        };

        static readonly (int X, int Z, SiteFacing Facing)[] GoblinMeadowStakes =
        {
            (7, 1, SiteFacing.South), (14, 1, SiteFacing.South),
            (1, 8, SiteFacing.West), (1, 10, SiteFacing.West),
            (20, 8, SiteFacing.East), (20, 10, SiteFacing.East),
            (7, 16, SiteFacing.North), (14, 15, SiteFacing.North),
        };

        static readonly (int X, int Z, SiteFacing Facing)[] GoblinForestTotems =
        {
            (7, 3, SiteFacing.South), (11, 3, SiteFacing.South),
            (6, 9, SiteFacing.East), (11, 10, SiteFacing.West),
        };

        static readonly (int X, int Z, SiteFacing Facing)[] GoblinMeadowTotems =
        {
            (8, 3, SiteFacing.South), (13, 3, SiteFacing.South),
            (7, 10, SiteFacing.East), (14, 11, SiteFacing.West),
        };

        static readonly (int X, int Z, int W, int D)[] BeastForestBoulders =
        {
            (3, 11, 2, 2), (13, 11, 2, 2),
            (2, 6, 2, 2), (14, 6, 2, 2),
            (4, 2, 2, 1), (12, 2, 2, 1),
        };

        static readonly (int X, int Z, int W, int D)[] BeastMeadowBoulders =
        {
            (3, 12, 3, 2), (14, 12, 3, 2),
            (2, 7, 2, 2), (16, 7, 2, 2),
            (4, 3, 2, 2), (14, 3, 2, 2),
        };

        static readonly (int X, int Z)[] BeastForestExtraBoulders = { (6, 5), (12, 8) };
        static readonly (int X, int Z)[] BeastMeadowExtraBoulders = { (6, 6), (13, 9) };

        static readonly (int X, int Z)[] BeastForestBones =
        {
            (7, 8), (10, 8), (8, 5), (10, 4), (5, 8), (11, 6), (9, 2),
        };

        static readonly (int X, int Z)[] BeastMeadowBones =
        {
            (8, 9), (11, 9), (9, 5), (11, 4), (6, 9), (13, 7), (10, 2),
        };

        static readonly (int X, int Z)[] CryptForestGraves =
        {
            (2, 3), (2, 6), (2, 10), (6, 3), (11, 3), (15, 3), (15, 6), (15, 10),
        };

        static readonly (int X, int Z)[] CryptMeadowGraves =
        {
            (2, 3), (2, 7), (2, 11), (6, 3), (13, 3), (17, 3), (17, 7), (17, 11),
        };

        // Clearing POI scatter tables (local coordinates inside 11x11 box).
        static readonly (int X, int Z, SiteFacing Facing)[] WoodcutterTrunks =
        {
            (2, 2, SiteFacing.East),
            (6, 2, SiteFacing.North),
            (7, 6, SiteFacing.East),
        };

        static readonly (int X, int Z, SiteFacing Facing)[] WoodcutterStumps =
        {
            (3, 3, SiteFacing.North),
            (7, 4, SiteFacing.West),
            (6, 6, SiteFacing.South),
        };

        static readonly (int X, int Z, SiteFacing Facing)[] CharcoalSackSpots =
        {
            (2, 6, SiteFacing.South),
            (4, 6, SiteFacing.East),
            (5, 4, SiteFacing.North),
            (8, 5, SiteFacing.West),
        };

        static readonly (int X, int Z, SiteFacing Facing)[] ShrineFlowers =
        {
            (3, 5, SiteFacing.South),
            (7, 5, SiteFacing.South),
            (3, 7, SiteFacing.West),
            (7, 7, SiteFacing.East),
            (4, 3, SiteFacing.North),
            (6, 3, SiteFacing.North),
        };

        static readonly (int X, int Z, SiteFacing Facing)[] WagonCrates =
        {
            (7, 6, SiteFacing.East),
            (6, 3, SiteFacing.North),
            (2, 6, SiteFacing.West),
        };

        static readonly (int X, int Z, SiteFacing Facing)[] WagonBarrels =
        {
            (7, 4, SiteFacing.South),
            (4, 8, SiteFacing.East),
            (5, 3, SiteFacing.West),
        };

        public static FarmSiteKind PickFarmSite(int seed, FarmSiteKind? overrideKind = null) =>
            overrideKind ?? (FarmSiteKind)(MixHash(seed, SiteTuning.FarmPickSalt) % SiteTuning.FarmSiteCount);

        public static RuinsSiteKind PickRuinsSite(int seed, RuinsSiteKind? overrideKind = null) =>
            overrideKind ?? (RuinsSiteKind)(MixHash(seed, SiteTuning.RuinsPickSalt) % SiteTuning.RuinsSiteCount);

        public static LairSiteKind PickLairSite(int seed, bool forceFort = false, LairSiteKind? overrideKind = null) =>
            overrideKind ?? (forceFort
                ? LairSiteKind.StoneFort
                : (LairSiteKind)(MixHash(seed, SiteTuning.LairPickSalt) % SiteTuning.LairSiteCount));

        public static ClearingSiteKind PickClearingSite(int seed, ClearingSiteKind? overrideKind = null) =>
            overrideKind ?? (ClearingSiteKind)(MixHash(seed, SiteTuning.ClearingPickSalt) % SiteTuning.ClearingSiteCount);

        public static string SiteSlug(FarmSiteKind kind)
        {
            switch (kind)
            {
                case FarmSiteKind.Smallholding: return "smallholding";
                case FarmSiteKind.ManorFarm: return "manor_farm";
                case FarmSiteKind.Mill: return "mill";
                case FarmSiteKind.Hamlet: return "hamlet";
                case FarmSiteKind.BurntFarm: return "burnt_farm";
                default: return kind.ToString().ToLowerInvariant();
            }
        }

        public static string RuinsSlug(RuinsSiteKind kind)
        {
            switch (kind)
            {
                case RuinsSiteKind.BrokenWalls: return "broken_walls";
                case RuinsSiteKind.Watchtower: return "watchtower";
                case RuinsSiteKind.StoneCircle: return "stone_circle";
                default: return kind.ToString().ToLowerInvariant();
            }
        }

        public static string LairSlug(LairSiteKind kind)
        {
            switch (kind)
            {
                case LairSiteKind.StoneFort: return "stone_fort";
                case LairSiteKind.BanditCamp: return "bandit_camp";
                case LairSiteKind.GoblinCamp: return "goblin_camp";
                case LairSiteKind.BeastDen: return "beast_den";
                case LairSiteKind.OldCrypt: return "old_crypt";
                default: return kind.ToString().ToLowerInvariant();
            }
        }

        public static string ClearingSlug(ClearingSiteKind kind)
        {
            switch (kind)
            {
                case ClearingSiteKind.HunterCabin: return "hunter_cabin";
                case ClearingSiteKind.WoodcutterYard: return "woodcutter_yard";
                case ClearingSiteKind.CharcoalBurner: return "charcoal_burner";
                case ClearingSiteKind.WaysideShrine: return "wayside_shrine";
                case ClearingSiteKind.WreckedWagon: return "wrecked_wagon";
                case ClearingSiteKind.Watchtower: return "watchtower";
                default: return kind.ToString().ToLowerInvariant();
            }
        }

        public static bool IsBuildingProp(ForestPropKind kind) =>
            kind == ForestPropKind.House
            || kind == ForestPropKind.Barn
            || kind == ForestPropKind.Stable
            || kind == ForestPropKind.Mill
            || kind == ForestPropKind.Cottage
            || kind == ForestPropKind.Well
            || kind == ForestPropKind.Shed
            || kind == ForestPropKind.WallPiece
            || kind == ForestPropKind.StandingStone
            || IsLairBuildingProp(kind)
            || IsClearingBuildingProp(kind);

        public static bool IsLairBuildingProp(ForestPropKind kind) =>
            kind == ForestPropKind.FortWall
            || kind == ForestPropKind.FortTower
            || kind == ForestPropKind.CollapsedTower
            || kind == ForestPropKind.RuinedKeep
            || kind == ForestPropKind.Palisade
            || kind == ForestPropKind.Tent
            || kind == ForestPropKind.Lookout
            || kind == ForestPropKind.CrateStack
            || kind == ForestPropKind.GoblinHut
            || kind == ForestPropKind.CaveOutcrop
            || kind == ForestPropKind.Boulder
            || kind == ForestPropKind.Mausoleum
            || kind == ForestPropKind.BrokenColumn
            || kind == ForestPropKind.Altar;

        public static bool IsClearingBuildingProp(ForestPropKind kind) =>
            kind == ForestPropKind.LogCabin
            || kind == ForestPropKind.DryingRack
            || kind == ForestPropKind.Woodpile
            || kind == ForestPropKind.WoodShed
            || kind == ForestPropKind.CharcoalMound
            || kind == ForestPropKind.LeanTo
            || kind == ForestPropKind.WaysideShrine
            || kind == ForestPropKind.WreckedWagon
            || kind == ForestPropKind.Watchtower;

        public static bool IsFarmBuildingProp(ForestPropKind kind, bool charred = false) =>
            kind == ForestPropKind.House
            || kind == ForestPropKind.Barn
            || kind == ForestPropKind.Stable
            || kind == ForestPropKind.Mill
            || kind == ForestPropKind.Cottage
            || kind == ForestPropKind.Well
            || kind == ForestPropKind.Shed
            || (kind == ForestPropKind.WallPiece && charred);

        public static bool HasDoor(ForestPropKind kind) =>
            kind == ForestPropKind.House
            || kind == ForestPropKind.Barn
            || kind == ForestPropKind.Stable
            || kind == ForestPropKind.Mill
            || kind == ForestPropKind.Cottage
            || kind == ForestPropKind.Shed
            || kind == ForestPropKind.RuinedKeep
            || kind == ForestPropKind.Tent
            || kind == ForestPropKind.GoblinHut
            || kind == ForestPropKind.CaveOutcrop
            || kind == ForestPropKind.Mausoleum
            || kind == ForestPropKind.LogCabin
            || kind == ForestPropKind.WoodShed
            || kind == ForestPropKind.LeanTo
            || kind == ForestPropKind.WaysideShrine
            || kind == ForestPropKind.Watchtower;

        public static bool IsWalkableLairProp(ForestPropKind kind) =>
            kind == ForestPropKind.Rubble
            || kind == ForestPropKind.Campfire
            || kind == ForestPropKind.Bonfire
            || kind == ForestPropKind.SpikedStakes
            || kind == ForestPropKind.BoneTotem
            || kind == ForestPropKind.Bones
            || kind == ForestPropKind.Grave;

        public static bool IsWalkableClearingProp(ForestPropKind kind) =>
            kind == ForestPropKind.ColdCampfire
            || kind == ForestPropKind.FelledTrunk
            || kind == ForestPropKind.TreeStump
            || kind == ForestPropKind.ChoppingBlock
            || kind == ForestPropKind.CharcoalSacks
            || kind == ForestPropKind.FlowerBed
            || kind == ForestPropKind.BrokenWheel
            || kind == ForestPropKind.CargoCrate
            || kind == ForestPropKind.CargoBarrel;

        public static bool IsFireProp(ForestPropKind kind) =>
            kind == ForestPropKind.Campfire || kind == ForestPropKind.Bonfire;

        public static void PropBounds(ForestProp prop, out int minX, out int maxX, out int minZ, out int maxZ)
        {
            int w = prop.Width > 0 ? prop.Width : 1;
            int d = prop.Depth > 0 ? prop.Depth : 1;
            minX = prop.X - (w - 1) / 2;
            maxX = minX + w - 1;
            minZ = prop.Z - (d - 1) / 2;
            maxZ = minZ + d - 1;
        }

        public static (int X, int Z) DoorCell(ForestProp prop)
        {
            PropBounds(prop, out int minX, out int maxX, out int minZ, out int maxZ);
            var facing = TurnToFacing(prop.Turn);
            switch (facing)
            {
                case SiteFacing.North: return ((minX + maxX) / 2, maxZ + 1);
                case SiteFacing.South: return ((minX + maxX) / 2, minZ - 1);
                case SiteFacing.East: return (maxX + 1, (minZ + maxZ) / 2);
                default: return (minX - 1, (minZ + maxZ) / 2);
            }
        }

        public static float FacingToTurn(SiteFacing facing)
        {
            switch (facing)
            {
                case SiteFacing.North: return SiteTuning.FacingNorthTurn;
                case SiteFacing.East: return SiteTuning.FacingEastTurn;
                case SiteFacing.South: return SiteTuning.FacingSouthTurn;
                default: return SiteTuning.FacingWestTurn;
            }
        }

        public static SiteFacing TurnToFacing(float turnDeg)
        {
            int q = ((int)Math.Round(turnDeg / SiteTuning.FacingEastTurn) % SiteTuning.QuarterTurnCount + SiteTuning.QuarterTurnCount) % SiteTuning.QuarterTurnCount;
            switch (q)
            {
                case 0: return SiteFacing.North;
                case 1: return SiteFacing.East;
                case 2: return SiteFacing.South;
                default: return SiteFacing.West;
            }
        }

        public static SitePlan BuildFarmSite(FarmSiteKind kind, bool large, bool mirrorX, Random rng)
        {
            SitePlan plan;
            switch (kind)
            {
                case FarmSiteKind.Smallholding:
                    plan = BuildSmallholding(rng);
                    break;
                case FarmSiteKind.ManorFarm:
                    plan = BuildManorFarm(large, rng);
                    break;
                case FarmSiteKind.Mill:
                    plan = BuildMill(large, rng);
                    break;
                case FarmSiteKind.Hamlet:
                    plan = BuildHamlet(large, rng);
                    break;
                case FarmSiteKind.BurntFarm:
                    plan = BuildBurntFarm(large, rng);
                    break;
                default:
                    plan = BuildSmallholding(rng);
                    break;
            }
            if (mirrorX) MirrorPlanX(plan);
            return plan;
        }

        public static SitePlan BuildRuinsSite(RuinsSiteKind kind, Random rng)
        {
            int rot = rng.Next(SiteTuning.RuinsQuarterTurns);
            var plan = new SitePlan
            {
                RuinsKind = kind,
                Width = SiteTuning.RuinsBoxSize,
                Height = SiteTuning.RuinsBoxSize,
                StampYard = false,
                HasApproach = false,
            };

            int c = SiteTuning.RuinsBoxHalf;
            switch (kind)
            {
                case RuinsSiteKind.BrokenWalls:
                    // Same 14 cells as original RuinsWallOffsets, split into 6 non-overlapping wall rectangles.
                    plan.Buildings.Add(Wall(c - 4, c + 3, 3, 1, SiteFacing.South, false));
                    plan.Buildings.Add(Wall(c - 4, c + 1, 1, 2, SiteFacing.East, false));
                    plan.Buildings.Add(Wall(c + 1, c + 3, 3, 1, SiteFacing.South, false));
                    plan.Buildings.Add(Wall(c + 3, c - 2, 1, 2, SiteFacing.West, false));
                    plan.Buildings.Add(Wall(c + 2, c - 3, 2, 1, SiteFacing.North, false));
                    plan.Buildings.Add(Wall(c - 3, c - 3, 2, 1, SiteFacing.North, false));
                    break;

                case RuinsSiteKind.Watchtower:
                    // Thick round 9x9 stone ring (2-cell walls) with one 3-cell wide south opening + 3 fallen blocks.
                    plan.Buildings.Add(Wall(c - 2, c + 3, 5, 2, SiteFacing.South, false));
                    plan.Buildings.Add(Wall(c - 4, c - 2, 2, 5, SiteFacing.East, false));
                    plan.Buildings.Add(Wall(c + 3, c - 2, 2, 5, SiteFacing.West, false));
                    plan.Buildings.Add(Wall(c - 3, c + 3, 1, 1, SiteFacing.South, false));
                    plan.Buildings.Add(Wall(c + 3, c + 3, 1, 1, SiteFacing.South, false));
                    plan.Buildings.Add(Wall(c - 3, c - 4, 2, 2, SiteFacing.North, false));
                    plan.Buildings.Add(Wall(c + 2, c - 4, 2, 2, SiteFacing.North, false));
                    // Fallen blocks outside the ring (all strictly inside RuinsPadRadius = 6 and non-adjacent to ring).
                    plan.Buildings.Add(Wall(c - 4, c + 4, 1, 1, SiteFacing.South, false));
                    plan.Buildings.Add(Wall(c + 5, c - 3, 1, 1, SiteFacing.West, false));
                    plan.Buildings.Add(Wall(c - 5, c - 3, 1, 1, SiteFacing.East, false));
                    break;

                case RuinsSiteKind.StoneCircle:
                    for (int i = 0; i < StoneCircleOffsets.Length; i++)
                    {
                        var (dx, dz) = StoneCircleOffsets[i];
                        SiteFacing face = Math.Abs(dx) >= Math.Abs(dz)
                            ? (dx > 0 ? SiteFacing.West : SiteFacing.East)
                            : (dz > 0 ? SiteFacing.South : SiteFacing.North);
                        plan.Buildings.Add(new SiteBuilding
                        {
                            Kind = ForestPropKind.StandingStone,
                            X = c + dx,
                            Z = c + dz,
                            Width = 1,
                            Depth = 1,
                            Facing = face,
                            Charred = false,
                        });
                    }
                    if (rng.Next(2) == 0)
                    {
                        plan.Buildings.Add(new SiteBuilding
                        {
                            Kind = ForestPropKind.StandingStone,
                            X = c,
                            Z = c,
                            Width = 1,
                            Depth = 1,
                            Facing = SiteFacing.South,
                            Charred = false,
                        });
                    }
                    break;
            }

            RotateSquarePlan(plan, rot);
            return plan;
        }

        public static SitePlan BuildLairSite(LairSiteKind kind, bool large, bool tightHeight, bool mirrorX, Random rng)
        {
            SitePlan plan;
            switch (kind)
            {
                case LairSiteKind.StoneFort:
                    plan = BuildStoneFort(large, tightHeight, rng);
                    break;
                case LairSiteKind.BanditCamp:
                    plan = BuildBanditCamp(large, rng);
                    break;
                case LairSiteKind.GoblinCamp:
                    plan = BuildGoblinCamp(large, rng);
                    break;
                case LairSiteKind.BeastDen:
                    plan = BuildBeastDen(large, rng);
                    break;
                case LairSiteKind.OldCrypt:
                    plan = BuildOldCrypt(large, rng);
                    break;
                default:
                    plan = BuildBanditCamp(large, rng);
                    break;
            }
            if (mirrorX) MirrorPlanX(plan);
            return plan;
        }

        public static SitePlan BuildClearingSite(ClearingSiteKind kind, Random rng)
        {
            SitePlan plan;
            switch (kind)
            {
                case ClearingSiteKind.HunterCabin:
                    plan = BuildHunterCabin();
                    break;
                case ClearingSiteKind.WoodcutterYard:
                    plan = BuildWoodcutterYard();
                    break;
                case ClearingSiteKind.CharcoalBurner:
                    plan = BuildCharcoalBurner(rng);
                    break;
                case ClearingSiteKind.WaysideShrine:
                    plan = BuildWaysideShrine();
                    break;
                case ClearingSiteKind.WreckedWagon:
                    plan = BuildWreckedWagon();
                    break;
                case ClearingSiteKind.Watchtower:
                    plan = BuildWatchtower();
                    break;
                default:
                    plan = BuildHunterCabin();
                    break;
            }
            RotateSquarePlan(plan, rng.Next(SiteTuning.ClearingQuarterTurns));
            return plan;
        }

        /// <summary>
        /// Stamps a SitePlan onto ground, emits building and fencepost props, marks propOccupied,
        /// optionally records footprint and building cells, and returns the world farm spot cell.
        /// </summary>
        public static (int X, int Z) StampSite(SitePlan plan, ForestGround[] ground, int mapW, int mapH, int border,
            List<ForestProp> props, bool[] propOccupied, Random rng, int originX, int originZ,
            int approachTargetX, bool clearThicketOnly,
            List<(int X, int Z)> stampedFootprint = null, List<(int X, int Z)> buildingCells = null)
        {
            int xLo = border, xHi = mapW - border - 1;
            int zLo = border, zHi = mapH - border - 1;

            // 1. Yard ground and footprint cells.
            if (plan.StampYard)
            {
                for (int lz = 0; lz < plan.Height; lz++)
                {
                    int gz = originZ + lz;
                    if (gz < zLo || gz > zHi) continue;
                    int row = gz * mapW;
                    for (int lx = 0; lx < plan.Width; lx++)
                    {
                        int gx = originX + lx;
                        if (gx < xLo || gx > xHi) continue;
                        int idx = row + gx;
                        if (!clearThicketOnly || ground[idx] == ForestGround.Thicket)
                            ground[idx] = ForestGround.Grass;
                        if (stampedFootprint != null) stampedFootprint.Add((gx, gz));
                    }
                }
            }

            // 2. Yard patches (lanes / courtyards).
            for (int i = 0; i < plan.YardPatches.Count; i++)
            {
                var p = plan.YardPatches[i];
                for (int dz = 0; dz < p.Depth; dz++)
                {
                    int gz = originZ + p.Z + dz;
                    if (gz < zLo || gz > zHi) continue;
                    int row = gz * mapW;
                    for (int dx = 0; dx < p.Width; dx++)
                    {
                        int gx = originX + p.X + dx;
                        if (gx < xLo || gx > xHi) continue;
                        int idx = row + gx;
                        if (ground[idx] == ForestGround.Grass || ground[idx] == ForestGround.Thicket)
                            ground[idx] = p.Ground;
                    }
                }
            }

            // 3. Fields (ploughed or neglected).
            int spotWorldX = ForestGenerator.Clamp(originX + plan.FarmSpotX, xLo, xHi);
            int spotWorldZ = ForestGenerator.Clamp(originZ + plan.FarmSpotZ, zLo, zHi);
            for (int i = 0; i < plan.Fields.Count; i++)
            {
                var f = plan.Fields[i];
                for (int dz = 0; dz < f.Depth; dz++)
                {
                    int gz = originZ + f.Z + dz;
                    if (gz < zLo || gz > zHi) continue;
                    int row = gz * mapW;
                    for (int dx = 0; dx < f.Width; dx++)
                    {
                        int gx = originX + f.X + dx;
                        if (gx < xLo || gx > xHi) continue;
                        bool keepField = !f.Neglected || (gx == spotWorldX && gz == spotWorldZ)
                            || rng.NextDouble() >= SiteTuning.NeglectedFieldWeedChance;
                        if (keepField) ground[row + gx] = ForestGround.Field;
                    }
                }
            }

            // 4. Fences with gates (and optional broken gaps for burnt farms).
            for (int i = 0; i < plan.Fences.Count; i++)
                StampFence(plan.Fences[i], ground, mapW, xLo, xHi, zLo, zHi, props, propOccupied, rng, originX, originZ);

            // 5. Gate approach corridor (clears thicket between site edge and entrance in forest maps).
            if (plan.HasApproach && approachTargetX >= 0)
            {
                int edgeX = plan.MirroredX ? originX + plan.Width - 1 : originX;
                int ax0 = Math.Max(xLo, Math.Min(edgeX, approachTargetX));
                int ax1 = Math.Min(xHi, Math.Max(edgeX, approachTargetX));
                int az0 = Math.Max(zLo, originZ + plan.ApproachZ0);
                int az1 = Math.Min(zHi, originZ + plan.ApproachZ1);
                for (int gz = az0; gz <= az1; gz++)
                {
                    int row = gz * mapW;
                    for (int gx = ax0; gx <= ax1; gx++)
                        if (ground[row + gx] == ForestGround.Thicket)
                            ground[row + gx] = ForestGround.Grass;
                }
            }

            // 6. Buildings (rectangular Building cells + one ForestProp per building).
            for (int i = 0; i < plan.Buildings.Count; i++)
            {
                var b = plan.Buildings[i];
                int bx0 = Math.Max(xLo, originX + b.X);
                int bx1 = Math.Min(xHi, originX + b.X + b.Width - 1);
                int bz0 = Math.Max(zLo, originZ + b.Z);
                int bz1 = Math.Min(zHi, originZ + b.Z + b.Depth - 1);
                if (bx0 > bx1 || bz0 > bz1) continue;

                for (int gz = bz0; gz <= bz1; gz++)
                {
                    int row = gz * mapW;
                    for (int gx = bx0; gx <= bx1; gx++)
                    {
                        int idx = row + gx;
                        ground[idx] = ForestGround.Building;
                        if (propOccupied != null) propOccupied[idx] = true;
                        if (buildingCells != null) buildingCells.Add((gx, gz));
                    }
                }

                int bw = bx1 - bx0 + 1;
                int bd = bz1 - bz0 + 1;
                props.Add(new ForestProp
                {
                    Kind = b.Kind,
                    X = bx0 + (bw - 1) / 2,
                    Z = bz0 + (bd - 1) / 2,
                    Width = bw,
                    Depth = bd,
                    Scale = 1f,
                    Turn = FacingToTurn(b.Facing),
                    Charred = b.Charred,
                });
            }

            // 7. Walkable decorative props (campfires, bonfires, stakes, totems, bones, graves, rubble).
            for (int i = 0; i < plan.Decors.Count; i++)
            {
                var d = plan.Decors[i];
                int gx = originX + d.X;
                int gz = originZ + d.Z;
                if (gx < xLo || gx > xHi || gz < zLo || gz > zHi) continue;
                int idx = gz * mapW + gx;
                if (ForestGenerator.GroundToCell(ground[idx]) == CaveCell.Rock) continue;
                if (propOccupied != null && propOccupied[idx]) continue;
                if (propOccupied != null) propOccupied[idx] = true;
                props.Add(new ForestProp
                {
                    Kind = d.Kind,
                    X = gx,
                    Z = gz,
                    Width = 1,
                    Depth = 1,
                    Scale = d.Scale > 0f ? d.Scale : 1f,
                    Turn = FacingToTurn(d.Facing),
                });
            }

            return (spotWorldX, spotWorldZ);
        }

        /// <summary>
        /// Verifies that every building prop matches blocked Building cells with no overlap, every Building cell
        /// belongs to a building prop, and every walkable lair or clearing prop remains walkable and see-through.
        /// </summary>
        public static bool BuildingPropsMatchGrid(ForestMap map)
        {
            if (map?.Nav == null || map.Ground == null) return false;
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height;
            var covered = new HashSet<int>();

            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                if (IsBuildingProp(p.Kind))
                {
                    if (p.Width < 1 || p.Depth < 1) return false;
                    PropBounds(p, out int minX, out int maxX, out int minZ, out int maxZ);
                    if (minX < 0 || maxX >= w || minZ < 0 || maxZ >= h) return false;
                    for (int z = minZ; z <= maxZ; z++)
                    {
                        int row = z * w;
                        for (int x = minX; x <= maxX; x++)
                        {
                            int idx = row + x;
                            if (map.Ground[idx] != ForestGround.Building) return false;
                            if (nav.Walkable(x, z) || !nav.BlocksSight(x, z)) return false;
                            if (!covered.Add(idx)) return false;
                        }
                    }
                }
                else if (IsWalkableLairProp(p.Kind) || IsWalkableClearingProp(p.Kind))
                {
                    if (!nav.InBounds(p.X, p.Z) || !nav.Walkable(p.X, p.Z) || nav.BlocksSight(p.X, p.Z))
                        return false;
                }
            }

            int totalBuildingCells = 0;
            for (int i = 0; i < map.Ground.Length; i++)
                if (map.Ground[i] == ForestGround.Building) totalBuildingCells++;
            return covered.Count == totalBuildingCells;
        }

        /// <summary>
        /// Marks all walkable cells strictly inside a lair's interior rectangle with the camp chamber id.
        /// </summary>
        public static void StampLairChamberInterior(SitePlan plan, CaveMap nav, int originX, int originZ, int chamberId)
        {
            if (plan == null || nav == null || nav.ChamberGrid == null || plan.InteriorW <= 0 || plan.InteriorH <= 0)
                return;
            int w = nav.Width;
            int x0 = Math.Max(0, originX + plan.InteriorX);
            int x1 = Math.Min(w - 1, originX + plan.InteriorX + plan.InteriorW - 1);
            int z0 = Math.Max(0, originZ + plan.InteriorZ);
            int z1 = Math.Min(nav.Height - 1, originZ + plan.InteriorZ + plan.InteriorH - 1);
            for (int z = z0; z <= z1; z++)
            {
                int row = z * w;
                for (int x = x0; x <= x1; x++)
                    if (nav.Walkable(x, z))
                        nav.ChamberGrid[row + x] = chamberId;
            }
        }

        /// <summary>
        /// Counts walkable cells in the camp chamber whose four cardinal neighbours are also walkable
        /// (excluding fire props), giving safe open spawn cells inside the stronghold.
        /// </summary>
        public static int CountOpenCampCells(ForestMap map)
        {
            if (map?.Nav == null || map.Nav.ChamberGrid == null) return 0;
            var nav = map.Nav;
            int cid = nav.CoreChamberId;
            if (cid < 0) return 0;

            int w = nav.Width, h = nav.Height;
            var fireCells = new HashSet<int>();
            for (int i = 0; i < map.Props.Count; i++)
                if (IsFireProp(map.Props[i].Kind) && nav.InBounds(map.Props[i].X, map.Props[i].Z))
                    fireCells.Add(map.Props[i].Z * w + map.Props[i].X);

            int open = 0;
            for (int z = 1; z < h - 1; z++)
            {
                int row = z * w;
                for (int x = 1; x < w - 1; x++)
                {
                    int idx = row + x;
                    if (nav.ChamberGrid[idx] != cid || !nav.Walkable(x, z) || fireCells.Contains(idx)) continue;
                    if (nav.Walkable(x - 1, z) && nav.Walkable(x + 1, z) && nav.Walkable(x, z - 1) && nav.Walkable(x, z + 1))
                        open++;
                }
            }
            return open;
        }

        /// <summary>
        /// Verifies that an enclosed lair (StoneFort or BanditCamp) has at least two distinct perimeter openings
        /// such that blocking any single opening still leaves the camp spot reachable from the map entrance.
        /// </summary>
        public static bool HasAtLeastTwoWaysIntoLair(ForestMap map, int campX, int campZ)
        {
            if (map?.Nav == null || !map.LairSite.HasValue) return false;
            var kind = map.LairSite.Value;
            if (kind != LairSiteKind.StoneFort && kind != LairSiteKind.BanditCamp) return true;

            var nav = map.Nav;
            int minX = int.MaxValue, maxX = int.MinValue, minZ = int.MaxValue, maxZ = int.MinValue;
            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                bool isPerimeter = kind == LairSiteKind.StoneFort
                    ? (p.Kind == ForestPropKind.FortWall || p.Kind == ForestPropKind.FortTower || p.Kind == ForestPropKind.CollapsedTower)
                    : p.Kind == ForestPropKind.Palisade;
                if (!isPerimeter) continue;
                PropBounds(p, out int px0, out int px1, out int pz0, out int pz1);
                if (px0 < minX) minX = px0;
                if (px1 > maxX) maxX = px1;
                if (pz0 < minZ) minZ = pz0;
                if (pz1 > maxZ) maxZ = pz1;
            }
            if (minX >= maxX || minZ >= maxZ) return false;

            // Walk perimeter cells in clockwise order to group contiguous walkable gaps into distinct openings.
            var ring = new List<(int X, int Z)>();
            for (int x = minX; x <= maxX; x++) ring.Add((x, minZ));
            for (int z = minZ + 1; z <= maxZ; z++) ring.Add((maxX, z));
            for (int x = maxX - 1; x >= minX; x--) ring.Add((x, maxZ));
            for (int z = maxZ - 1; z > minZ; z--) ring.Add((minX, z));

            var openings = new List<List<(int X, int Z)>>();
            List<(int X, int Z)> cur = null;
            for (int i = 0; i < ring.Count; i++)
            {
                var cell = ring[i];
                if (nav.Walkable(cell.X, cell.Z))
                {
                    if (cur == null) { cur = new List<(int X, int Z)>(); openings.Add(cur); }
                    cur.Add(cell);
                }
                else cur = null;
            }
            if (openings.Count > 1 && nav.Walkable(ring[0].X, ring[0].Z) && nav.Walkable(ring[ring.Count - 1].X, ring[ring.Count - 1].Z))
            {
                openings[0].AddRange(openings[openings.Count - 1]);
                openings.RemoveAt(openings.Count - 1);
            }

            var wideOpenings = new List<List<(int X, int Z)>>();
            for (int i = 0; i < openings.Count; i++)
                if (openings[i].Count >= SiteTuning.MinLairOpeningWidth)
                    wideOpenings.Add(openings[i]);

            if (wideOpenings.Count < SiteTuning.MinLairWaysIn) return false;

            int w = nav.Width, h = nav.Height;
            var blocked = new bool[w * h];
            var visited = new int[w * h];
            var queue = new Queue<(int X, int Z)>();
            int stamp = 0;

            for (int i = 0; i < wideOpenings.Count; i++)
            {
                var gap = wideOpenings[i];
                for (int k = 0; k < gap.Count; k++) blocked[gap[k].Z * w + gap[k].X] = true;
                bool reachable = CanReachWithBlocked(nav, nav.Entrance.X, nav.Entrance.Z, campX, campZ, blocked, visited, ++stamp, queue);
                for (int k = 0; k < gap.Count; k++) blocked[gap[k].Z * w + gap[k].X] = false;
                if (!reachable) return false;
            }
            return true;
        }

        static bool CanReachWithBlocked(CaveMap nav, int sx, int sz, int tx, int tz,
            bool[] blocked, int[] visited, int stamp, Queue<(int X, int Z)> queue)
        {
            int w = nav.Width;
            if (!nav.Walkable(sx, sz) || blocked[sz * w + sx]) return false;
            if (!nav.Walkable(tx, tz) || blocked[tz * w + tx]) return false;
            if (sx == tx && sz == tz) return true;

            queue.Clear();
            visited[sz * w + sx] = stamp;
            queue.Enqueue((sx, sz));

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                for (int i = 0; i < ForestGenerator.Dir8.Length; i++)
                {
                    int dx = ForestGenerator.Dir8[i].dx, dz = ForestGenerator.Dir8[i].dz;
                    int nx = cx + dx, nz = cz + dz;
                    if (!nav.Walkable(nx, nz)) continue;
                    int nIdx = nz * w + nx;
                    if (blocked[nIdx] || visited[nIdx] == stamp) continue;
                    if (dx != 0 && dz != 0)
                    {
                        if (!nav.Walkable(cx + dx, cz) || blocked[cz * w + (cx + dx)]) continue;
                        if (!nav.Walkable(cx, cz + dz) || blocked[(cz + dz) * w + cx]) continue;
                    }
                    if (nx == tx && nz == tz) return true;
                    visited[nIdx] = stamp;
                    queue.Enqueue((nx, nz));
                }
            }
            return false;
        }

        // ---------- Farm site builders (canonical orientation: x=0 faces entrance/road) ----------

        static SitePlan BuildSmallholding(Random rng)
        {
            int fieldW = SiteTuning.SmallholdingFieldWidth + rng.Next(-SiteTuning.SmallholdingFieldJitter, SiteTuning.SmallholdingFieldJitter + 1);
            int fieldH = SiteTuning.SmallholdingFieldHeight + rng.Next(-SiteTuning.SmallholdingFieldJitter, SiteTuning.SmallholdingFieldJitter + 1);
            int fenceW = fieldW + SiteTuning.FenceBorderCells;
            int fenceH = fieldH + SiteTuning.FenceBorderCells;
            int houseW = SiteTuning.SmallholdingHouseWidth;
            int houseH = SiteTuning.SmallholdingHouseHeight;
            int siteW = SiteTuning.PerimeterMargin + fenceW + SiteTuning.SmallholdingHouseGap + houseW + SiteTuning.PerimeterMargin;
            int siteH = SiteTuning.PerimeterMargin + fenceH + SiteTuning.PerimeterMargin;

            int fx = SiteTuning.PerimeterMargin;
            int fz = SiteTuning.PerimeterMargin;
            int gateOff = (fenceH - SiteTuning.StandardGateWidth) / 2;

            int maxHouseZOff = Math.Max(0, fenceH - houseH - SiteTuning.SmallholdingHouseZOffset);
            int houseZ = fz + SiteTuning.SmallholdingHouseZOffset + rng.Next(0, Math.Min(SiteTuning.SmallholdingHouseZJitter, maxHouseZOff) + 1);
            int houseX = fx + fenceW + SiteTuning.SmallholdingHouseGap;

            var plan = new SitePlan
            {
                FarmKind = FarmSiteKind.Smallholding,
                Width = siteW,
                Height = siteH,
                FarmSpotX = fx + fenceW / 2,
                FarmSpotZ = fz + fenceH / 2,
                ApproachZ0 = fz + gateOff,
                ApproachZ1 = fz + gateOff + SiteTuning.StandardGateWidth - 1,
                HasApproach = true,
            };

            plan.Fields.Add(new SiteField { X = fx + 1, Z = fz + 1, Width = fieldW, Depth = fieldH });
            plan.Fences.Add(new SiteFence
            {
                X = fx, Z = fz, Width = fenceW, Depth = fenceH,
                GateSide = SiteFacing.West, GateOffset = gateOff, GateWidth = SiteTuning.StandardGateWidth,
            });
            plan.Buildings.Add(new SiteBuilding
            {
                Kind = ForestPropKind.House, X = houseX, Z = houseZ, Width = houseW, Depth = houseH, Facing = SiteFacing.West,
            });
            return plan;
        }

        static SitePlan BuildManorFarm(bool large, Random rng)
        {
            if (large)
            {
                int w = SiteTuning.ManorMeadowWidth;
                int h = SiteTuning.ManorMeadowHeight;
                int fw = SiteTuning.ManorMeadowFieldW;
                int fh = SiteTuning.ManorMeadowFieldH;
                int nfZ = SiteTuning.ManorMeadowNorthFieldZ;
                int gateOff = (fw - SiteTuning.StandardGateWidth) / 2;
                int barnShiftX = rng.Next(-SiteTuning.SmallPositionJitter, SiteTuning.SmallPositionJitter + 1);
                int houseShiftZ = rng.Next(0, SiteTuning.SmallPositionJitter + 1);

                var plan = new SitePlan
                {
                    FarmKind = FarmSiteKind.ManorFarm,
                    Width = w,
                    Height = h,
                    FarmSpotX = SiteTuning.PerimeterMargin + fw / 2,
                    FarmSpotZ = SiteTuning.PerimeterMargin + fh / 2,
                    ApproachZ0 = SiteTuning.ManorMeadowLaneZ0,
                    ApproachZ1 = SiteTuning.ManorMeadowLaneZ1,
                    HasApproach = true,
                };

                plan.YardPatches.Add(new SiteRect
                {
                    X = 0, Z = SiteTuning.ManorMeadowLaneZ0,
                    Width = SiteTuning.ManorMeadowLaneEndX,
                    Depth = SiteTuning.ManorMeadowLaneZ1 - SiteTuning.ManorMeadowLaneZ0 + 1,
                    Ground = ForestGround.Trail,
                });

                // Two fenced fields flanking the central entrance lane.
                plan.Fields.Add(new SiteField { X = SiteTuning.PerimeterMargin + 1, Z = SiteTuning.PerimeterMargin + 1, Width = fw - 2, Depth = fh - 2 });
                plan.Fences.Add(new SiteFence
                {
                    X = SiteTuning.PerimeterMargin, Z = SiteTuning.PerimeterMargin, Width = fw, Depth = fh,
                    GateSide = SiteFacing.North, GateOffset = gateOff, GateWidth = SiteTuning.StandardGateWidth,
                });

                plan.Fields.Add(new SiteField { X = SiteTuning.PerimeterMargin + 1, Z = nfZ + 1, Width = fw - 2, Depth = fh - 2 });
                plan.Fences.Add(new SiteFence
                {
                    X = SiteTuning.PerimeterMargin, Z = nfZ, Width = fw, Depth = fh,
                    GateSide = SiteFacing.South, GateOffset = gateOff, GateWidth = SiteTuning.StandardGateWidth,
                });

                // Fenced corral in north-center.
                int corralGate = (SiteTuning.ManorMeadowCorralW - SiteTuning.StandardGateWidth) / 2;
                plan.Fences.Add(new SiteFence
                {
                    X = SiteTuning.ManorMeadowCorralX, Z = SiteTuning.ManorMeadowCorralZ,
                    Width = SiteTuning.ManorMeadowCorralW, Depth = SiteTuning.ManorMeadowCorralH,
                    GateSide = SiteFacing.South, GateOffset = corralGate, GateWidth = SiteTuning.StandardGateWidth,
                });

                // Stable, grand main house (14x8), and large barn (12x9).
                plan.Buildings.Add(new SiteBuilding
                {
                    Kind = ForestPropKind.Stable,
                    X = SiteTuning.ManorMeadowStableX, Z = SiteTuning.ManorMeadowStableZ + rng.Next(0, SiteTuning.SmallPositionJitter + 1),
                    Width = SiteTuning.ManorMeadowStableW, Depth = SiteTuning.ManorMeadowStableH,
                    Facing = SiteFacing.North,
                });
                plan.Buildings.Add(new SiteBuilding
                {
                    Kind = ForestPropKind.House,
                    X = SiteTuning.ManorMeadowHouseX, Z = SiteTuning.ManorMeadowHouseZ + houseShiftZ,
                    Width = SiteTuning.ManorMeadowHouseW, Depth = SiteTuning.ManorMeadowHouseH,
                    Facing = SiteFacing.North,
                });
                plan.Buildings.Add(new SiteBuilding
                {
                    Kind = ForestPropKind.Barn,
                    X = SiteTuning.ManorMeadowBarnX + barnShiftX, Z = SiteTuning.ManorMeadowBarnZ,
                    Width = SiteTuning.ManorMeadowBarnW, Depth = SiteTuning.ManorMeadowBarnH,
                    Facing = SiteFacing.South,
                });
                return plan;
            }
            else
            {
                int w = SiteTuning.ManorForestWidth;
                int h = SiteTuning.ManorForestHeight;
                int fw = SiteTuning.ManorForestFieldW;
                int fh = SiteTuning.ManorForestFieldH;
                int nfZ = SiteTuning.ManorForestNorthFieldZ;
                int gateOff = (fw - SiteTuning.StandardGateWidth) / 2;
                int barnShiftX = rng.Next(0, SiteTuning.SmallPositionJitter + 1);

                var plan = new SitePlan
                {
                    FarmKind = FarmSiteKind.ManorFarm,
                    Width = w,
                    Height = h,
                    FarmSpotX = SiteTuning.PerimeterMargin + fw / 2,
                    FarmSpotZ = SiteTuning.PerimeterMargin + fh / 2,
                    ApproachZ0 = SiteTuning.ManorForestLaneZ0,
                    ApproachZ1 = SiteTuning.ManorForestLaneZ1,
                    HasApproach = true,
                };

                plan.YardPatches.Add(new SiteRect
                {
                    X = 0, Z = SiteTuning.ManorForestLaneZ0,
                    Width = SiteTuning.ManorForestLaneEndX,
                    Depth = SiteTuning.ManorForestLaneZ1 - SiteTuning.ManorForestLaneZ0 + 1,
                    Ground = ForestGround.Trail,
                });

                plan.Fields.Add(new SiteField { X = SiteTuning.PerimeterMargin + 1, Z = SiteTuning.PerimeterMargin + 1, Width = fw - 2, Depth = fh - 2 });
                plan.Fences.Add(new SiteFence
                {
                    X = SiteTuning.PerimeterMargin, Z = SiteTuning.PerimeterMargin, Width = fw, Depth = fh,
                    GateSide = SiteFacing.North, GateOffset = gateOff, GateWidth = SiteTuning.StandardGateWidth,
                });

                plan.Fields.Add(new SiteField { X = SiteTuning.PerimeterMargin + 1, Z = nfZ + 1, Width = fw - 2, Depth = fh - 2 });
                plan.Fences.Add(new SiteFence
                {
                    X = SiteTuning.PerimeterMargin, Z = nfZ, Width = fw, Depth = fh,
                    GateSide = SiteFacing.South, GateOffset = gateOff, GateWidth = SiteTuning.StandardGateWidth,
                });

                int corralGate = (SiteTuning.ManorForestCorralW - SiteTuning.StandardGateWidth) / 2;
                plan.Fences.Add(new SiteFence
                {
                    X = SiteTuning.ManorForestCorralX, Z = SiteTuning.ManorForestCorralZ,
                    Width = SiteTuning.ManorForestCorralW, Depth = SiteTuning.ManorForestCorralH,
                    GateSide = SiteFacing.South, GateOffset = corralGate, GateWidth = SiteTuning.StandardGateWidth,
                });

                plan.Buildings.Add(new SiteBuilding
                {
                    Kind = ForestPropKind.Stable,
                    X = SiteTuning.ManorForestStableX, Z = SiteTuning.ManorForestStableZ + rng.Next(0, SiteTuning.SmallPositionJitter + 1),
                    Width = SiteTuning.ManorForestStableW, Depth = SiteTuning.ManorForestStableH,
                    Facing = SiteFacing.North,
                });
                plan.Buildings.Add(new SiteBuilding
                {
                    Kind = ForestPropKind.House,
                    X = SiteTuning.ManorForestHouseX, Z = SiteTuning.ManorForestHouseZ,
                    Width = SiteTuning.ManorForestHouseW, Depth = SiteTuning.ManorForestHouseH,
                    Facing = SiteFacing.North,
                });
                plan.Buildings.Add(new SiteBuilding
                {
                    Kind = ForestPropKind.Barn,
                    X = SiteTuning.ManorForestBarnX + barnShiftX, Z = SiteTuning.ManorForestBarnZ,
                    Width = SiteTuning.ManorForestBarnW, Depth = SiteTuning.ManorForestBarnH,
                    Facing = SiteFacing.South,
                });
                return plan;
            }
        }

        static SitePlan BuildMill(bool large, Random rng)
        {
            int w = large ? SiteTuning.MillMeadowWidth : SiteTuning.MillForestWidth;
            int h = large ? SiteTuning.MillMeadowHeight : SiteTuning.MillForestHeight;
            int fw = large ? SiteTuning.MillMeadowFieldW : SiteTuning.MillForestFieldW;
            int fh = large ? SiteTuning.MillMeadowFieldH : SiteTuning.MillForestFieldH;
            int laneZ0 = large ? SiteTuning.MillMeadowLaneZ0 : SiteTuning.MillForestLaneZ0;
            int laneZ1 = large ? SiteTuning.MillMeadowLaneZ1 : SiteTuning.MillForestLaneZ1;
            int nfZ = large ? SiteTuning.MillMeadowNorthFieldZ : SiteTuning.MillForestNorthFieldZ;
            int towerX = large ? SiteTuning.MillMeadowTowerX : SiteTuning.MillForestTowerX;
            int towerZ = (large ? SiteTuning.MillMeadowTowerZ : SiteTuning.MillForestTowerZ) + rng.Next(-SiteTuning.SmallPositionJitter, SiteTuning.SmallPositionJitter + 1);
            int houseX = large ? SiteTuning.MillMeadowHouseX : SiteTuning.MillForestHouseX;
            int houseZ = large ? SiteTuning.MillMeadowHouseZ : SiteTuning.MillForestHouseZ;
            int houseW = large ? SiteTuning.MillMeadowHouseW : SiteTuning.MillForestHouseW;
            int houseH = large ? SiteTuning.MillMeadowHouseH : SiteTuning.MillForestHouseH;
            int shedX = large ? SiteTuning.MillMeadowShedX : SiteTuning.MillForestShedX;
            int shedZ = large ? SiteTuning.MillMeadowShedZ : SiteTuning.MillForestShedZ;
            int shedW = large ? SiteTuning.MillMeadowShedW : SiteTuning.MillForestShedW;
            int shedH = large ? SiteTuning.MillMeadowShedH : SiteTuning.MillForestShedH;

            bool swapNorthSouth = rng.Next(2) == 0;
            int gateOff = (fw - SiteTuning.StandardGateWidth) / 2;

            var plan = new SitePlan
            {
                FarmKind = FarmSiteKind.Mill,
                Width = w,
                Height = h,
                FarmSpotX = SiteTuning.PerimeterMargin + fw / 2,
                FarmSpotZ = SiteTuning.PerimeterMargin + fh / 2,
                ApproachZ0 = laneZ0,
                ApproachZ1 = laneZ1,
                HasApproach = true,
            };

            plan.YardPatches.Add(new SiteRect
            {
                X = 0, Z = laneZ0, Width = towerX, Depth = laneZ1 - laneZ0 + 1, Ground = ForestGround.Trail,
            });

            // Two wheat fields.
            plan.Fields.Add(new SiteField { X = SiteTuning.PerimeterMargin + 1, Z = SiteTuning.PerimeterMargin + 1, Width = fw - 2, Depth = fh - 2 });
            plan.Fences.Add(new SiteFence
            {
                X = SiteTuning.PerimeterMargin, Z = SiteTuning.PerimeterMargin, Width = fw, Depth = fh,
                GateSide = SiteFacing.North, GateOffset = gateOff, GateWidth = SiteTuning.StandardGateWidth,
            });

            plan.Fields.Add(new SiteField { X = SiteTuning.PerimeterMargin + 1, Z = nfZ + 1, Width = fw - 2, Depth = fh - 2 });
            plan.Fences.Add(new SiteFence
            {
                X = SiteTuning.PerimeterMargin, Z = nfZ, Width = fw, Depth = fh,
                GateSide = SiteFacing.South, GateOffset = gateOff, GateWidth = SiteTuning.StandardGateWidth,
            });

            // Round-looking 7x7 mill tower, miller house, and shed.
            plan.Buildings.Add(new SiteBuilding
            {
                Kind = ForestPropKind.Mill,
                X = towerX, Z = towerZ,
                Width = SiteTuning.MillTowerSize, Depth = SiteTuning.MillTowerSize,
                Facing = SiteFacing.West,
            });

            if (swapNorthSouth)
            {
                plan.Buildings.Add(new SiteBuilding
                {
                    Kind = ForestPropKind.House, X = houseX, Z = shedZ, Width = houseW, Depth = houseH, Facing = SiteFacing.West,
                });
                plan.Buildings.Add(new SiteBuilding
                {
                    Kind = ForestPropKind.Shed, X = shedX, Z = houseZ, Width = shedW, Depth = shedH, Facing = SiteFacing.South,
                });
            }
            else
            {
                plan.Buildings.Add(new SiteBuilding
                {
                    Kind = ForestPropKind.House, X = houseX, Z = houseZ, Width = houseW, Depth = houseH, Facing = SiteFacing.West,
                });
                plan.Buildings.Add(new SiteBuilding
                {
                    Kind = ForestPropKind.Shed, X = shedX, Z = shedZ, Width = shedW, Depth = shedH, Facing = SiteFacing.North,
                });
            }
            return plan;
        }

        static SitePlan BuildHamlet(bool large, Random rng)
        {
            int w = large ? SiteTuning.HamletMeadowWidth : SiteTuning.HamletForestWidth;
            int h = large ? SiteTuning.HamletMeadowHeight : SiteTuning.HamletForestHeight;
            int pw = large ? SiteTuning.HamletMeadowPlotW : SiteTuning.HamletForestPlotW;
            int ph = large ? SiteTuning.HamletMeadowPlotH : SiteTuning.HamletForestPlotH;
            int npZ = large ? SiteTuning.HamletMeadowNorthPlotZ : SiteTuning.HamletForestNorthPlotZ;
            int laneZ0 = large ? SiteTuning.HamletMeadowLaneZ0 : SiteTuning.HamletForestLaneZ0;
            int laneZ1 = large ? SiteTuning.HamletMeadowLaneZ1 : SiteTuning.HamletForestLaneZ1;
            int wellX = large ? SiteTuning.HamletMeadowWellX : SiteTuning.HamletForestWellX;
            int wellZ = large ? SiteTuning.HamletMeadowWellZ : SiteTuning.HamletForestWellZ;
            int trailEndX = large ? SiteTuning.HamletMeadowGreenTrailEndX : SiteTuning.HamletForestGreenTrailEndX;

            int gateW = large ? SiteTuning.StandardGateWidth : SiteTuning.NarrowGateWidth;
            int gateOff = (pw - gateW) / 2;

            var plan = new SitePlan
            {
                FarmKind = FarmSiteKind.Hamlet,
                Width = w,
                Height = h,
                FarmSpotX = SiteTuning.PerimeterMargin + pw / 2,
                FarmSpotZ = SiteTuning.PerimeterMargin + ph / 2,
                ApproachZ0 = laneZ0,
                ApproachZ1 = laneZ1,
                HasApproach = true,
            };

            // Entrance lane leading into the central village green around the well.
            plan.YardPatches.Add(new SiteRect
            {
                X = 0, Z = laneZ0, Width = trailEndX + 1, Depth = laneZ1 - laneZ0 + 1, Ground = ForestGround.Trail,
            });

            // Two small fenced vegetable plots.
            plan.Fields.Add(new SiteField { X = SiteTuning.PerimeterMargin + 1, Z = SiteTuning.PerimeterMargin + 1, Width = pw - 2, Depth = ph - 2 });
            plan.Fences.Add(new SiteFence
            {
                X = SiteTuning.PerimeterMargin, Z = SiteTuning.PerimeterMargin, Width = pw, Depth = ph,
                GateSide = SiteFacing.North, GateOffset = gateOff, GateWidth = gateW,
            });

            plan.Fields.Add(new SiteField { X = SiteTuning.PerimeterMargin + 1, Z = npZ + 1, Width = pw - 2, Depth = ph - 2 });
            plan.Fences.Add(new SiteFence
            {
                X = SiteTuning.PerimeterMargin, Z = npZ, Width = pw, Depth = ph,
                GateSide = SiteFacing.South, GateOffset = gateOff, GateWidth = gateW,
            });

            // Central well.
            plan.Buildings.Add(new SiteBuilding
            {
                Kind = ForestPropKind.Well,
                X = wellX, Z = wellZ,
                Width = SiteTuning.WellSize, Depth = SiteTuning.WellSize,
                Facing = SiteFacing.South,
            });

            // 4 to 6 cottages of different sizes around the central green.
            int cottageCount = rng.Next(SiteTuning.HamletMinCottages, SiteTuning.HamletMaxCottages + 1);
            var slots = large ? MeadowHamletSlots : ForestHamletSlots;
            var sizePool = new List<(int W, int D)>(large ? MeadowCottageSizes : ForestCottageSizes);
            ForestGenerator.Shuffle(sizePool, rng);

            // First 4 slots form the core ring around the well; slots 4 and 5 are added randomly when count is 5 or 6.
            var activeSlots = new List<int> { 0, 1, 2, 3 };
            if (cottageCount == 5)
            {
                activeSlots.Add(rng.Next(2) == 0 ? 4 : 5);
            }
            else if (cottageCount >= 6)
            {
                activeSlots.Add(4);
                activeSlots.Add(5);
            }

            for (int i = 0; i < activeSlots.Count; i++)
            {
                var slot = slots[activeSlots[i]];
                var (cw, cd) = sizePool[i % sizePool.Count];
                if (cw > slot.MaxW && cd <= slot.MaxW) { int tmp = cw; cw = cd; cd = tmp; }
                cw = Math.Min(cw, slot.MaxW);
                cd = Math.Min(cd, slot.MaxD);

                int slackX = Math.Max(0, slot.MaxW - cw);
                int slackZ = Math.Max(0, slot.MaxD - cd);
                int bx = slot.AnchorWestEdge ? slot.X : slot.X + rng.Next(0, slackX + 1);
                int bz;
                if (slot.AnchorSouthEdge) bz = slot.Z;
                else if (slot.AnchorNorthEdge) bz = slot.Z + slot.MaxD - cd;
                else bz = slot.Z + rng.Next(0, slackZ + 1);

                plan.Buildings.Add(new SiteBuilding
                {
                    Kind = ForestPropKind.Cottage,
                    X = bx, Z = bz, Width = cw, Depth = cd,
                    Facing = slot.Facing,
                });
            }

            return plan;
        }

        static SitePlan BuildBurntFarm(bool large, Random rng)
        {
            int w = large ? SiteTuning.BurntMeadowWidth : SiteTuning.BurntForestWidth;
            int h = large ? SiteTuning.BurntMeadowHeight : SiteTuning.BurntForestHeight;
            int fx = large ? SiteTuning.BurntMeadowFieldX : SiteTuning.BurntForestFieldX;
            int fz = large ? SiteTuning.BurntMeadowFieldZ : SiteTuning.BurntForestFieldZ;
            int fw = large ? SiteTuning.BurntMeadowFieldW : SiteTuning.BurntForestFieldW;
            int fh = large ? SiteTuning.BurntMeadowFieldH : SiteTuning.BurntForestFieldH;
            int appZ0 = large ? SiteTuning.BurntMeadowApproachZ0 : SiteTuning.BurntForestApproachZ0;
            int appZ1 = large ? SiteTuning.BurntMeadowApproachZ1 : SiteTuning.BurntForestApproachZ1;
            int hx = large ? SiteTuning.BurntMeadowHouseX : SiteTuning.BurntForestHouseX;
            int hz = (large ? SiteTuning.BurntMeadowHouseZ : SiteTuning.BurntForestHouseZ) + rng.Next(0, SiteTuning.SmallPositionJitter + 1);
            int bx = (large ? SiteTuning.BurntMeadowBarnX : SiteTuning.BurntForestBarnX) + rng.Next(0, SiteTuning.SmallPositionJitter + 1);
            int bz = large ? SiteTuning.BurntMeadowBarnZ : SiteTuning.BurntForestBarnZ;

            int gateOff = Math.Max(1, Math.Min(fh - SiteTuning.StandardGateWidth - 1, appZ0 - fz));

            var plan = new SitePlan
            {
                FarmKind = FarmSiteKind.BurntFarm,
                Width = w,
                Height = h,
                FarmSpotX = fx + fw / 2,
                FarmSpotZ = fz + fh / 2,
                ApproachZ0 = appZ0,
                ApproachZ1 = appZ1,
                HasApproach = true,
            };

            // Neglected field with broken partial fences.
            plan.Fields.Add(new SiteField { X = fx + 1, Z = fz + 1, Width = fw - 2, Depth = fh - 2, Neglected = true });
            plan.Fences.Add(new SiteFence
            {
                X = fx, Z = fz, Width = fw, Depth = fh,
                GateSide = SiteFacing.West, GateOffset = gateOff, GateWidth = SiteTuning.StandardGateWidth,
                Partial = true,
            });

            // Charred broken walls of a house and barn with wide walkable gaps on all sides.
            var houseWalls = large ? BurntMeadowHouseWalls : BurntForestHouseWalls;
            for (int i = 0; i < houseWalls.Length; i++)
                plan.Buildings.Add(Wall(hx + houseWalls[i].Dx, hz + houseWalls[i].Dz, houseWalls[i].W, houseWalls[i].D, houseWalls[i].Facing, true));

            var barnWalls = large ? BurntMeadowBarnWalls : BurntForestBarnWalls;
            for (int i = 0; i < barnWalls.Length; i++)
                plan.Buildings.Add(Wall(bx + barnWalls[i].Dx, bz + barnWalls[i].Dz, barnWalls[i].W, barnWalls[i].D, barnWalls[i].Facing, true));

            return plan;
        }

        static SiteBuilding Wall(int x, int z, int w, int d, SiteFacing facing, bool charred) =>
            new SiteBuilding { Kind = ForestPropKind.WallPiece, X = x, Z = z, Width = w, Depth = d, Facing = facing, Charred = charred };

        static SiteBuilding Building(ForestPropKind kind, int x, int z, int w, int d, SiteFacing facing) =>
            new SiteBuilding { Kind = kind, X = x, Z = z, Width = w, Depth = d, Facing = facing };

        static SiteDecor Decor(ForestPropKind kind, int x, int z, SiteFacing facing, float scale = 1f) =>
            new SiteDecor { Kind = kind, X = x, Z = z, Facing = facing, Scale = scale };

        // ---------- Lair site builders (canonical orientation: south z=0 faces entrance, side breach on west x=0) ----------

        static SitePlan BuildStoneFort(bool large, bool tightHeight, Random rng)
        {
            int w = large ? SiteTuning.FortMeadowWidth : SiteTuning.FortForestWidth;
            int h = large ? SiteTuning.FortMeadowHeight : (tightHeight ? SiteTuning.FortForestTightHeight : SiteTuning.FortForestHeight);
            int ts = large ? SiteTuning.FortMeadowTowerSize : SiteTuning.FortForestTowerSize;
            int gateW = large ? SiteTuning.FortMeadowGateWidth : SiteTuning.FortForestGateWidth;
            int pier = SiteTuning.FortGatePierSize;
            int breachW = SiteTuning.FortBreachWidth;
            int keepW = large ? SiteTuning.FortMeadowKeepW : SiteTuning.FortForestKeepW;
            int keepD = large ? SiteTuning.FortMeadowKeepD : SiteTuning.FortForestKeepD;
            int keepZ = h - (large ? SiteTuning.FortMeadowKeepZFromNorth : SiteTuning.FortForestKeepZFromNorth);
            int keepX = w / 2 - keepW / 2 + rng.Next(-SiteTuning.SmallPositionJitter, SiteTuning.SmallPositionJitter + 1);
            int gateCenter = w / 2;
            int gateX0 = gateCenter - gateW / 2;
            int gateX1 = gateX0 + gateW - 1;
            int breachZ0 = h / 2 - 1 + rng.Next(-SiteTuning.SmallPositionJitter, SiteTuning.SmallPositionJitter + 1);

            var plan = new SitePlan
            {
                LairKind = LairSiteKind.StoneFort,
                Width = w,
                Height = h,
                FarmSpotX = gateCenter,
                FarmSpotZ = keepZ - SiteTuning.FortKeepCampOffset,
                HasApproach = false,
                CampRadius = large ? SiteTuning.FortMeadowCampRadius : SiteTuning.FortForestCampRadius,
                InteriorX = 1,
                InteriorZ = 1,
                InteriorW = w - 2,
                InteriorH = h - 2,
            };

            // Courtyard dirt approaches from main gate and west breach.
            plan.YardPatches.Add(new SiteRect { X = gateX0, Z = 0, Width = gateW, Depth = keepZ, Ground = ForestGround.Trail });
            plan.YardPatches.Add(new SiteRect { X = 0, Z = breachZ0, Width = gateCenter, Depth = breachW, Ground = ForestGround.Trail });

            // Two to four corner towers, with at least one standing and one collapsed.
            int towerCount = rng.Next(SiteTuning.FortMinTowers, SiteTuning.FortMaxTowers + 1);
            var cornerOrder = new List<int> { 0, 1, 2, 3 };
            ForestGenerator.Shuffle(cornerOrder, rng);
            var hasTower = new bool[SiteTuning.FortCornerCount];
            var towerKind = new ForestPropKind[SiteTuning.FortCornerCount];
            for (int i = 0; i < towerCount; i++)
            {
                int c = cornerOrder[i];
                hasTower[c] = true;
                if (i == 0) towerKind[c] = ForestPropKind.FortTower;
                else if (i == 1) towerKind[c] = ForestPropKind.CollapsedTower;
                else towerKind[c] = rng.Next(2) == 0 ? ForestPropKind.FortTower : ForestPropKind.CollapsedTower;
            }

            if (hasTower[0]) plan.Buildings.Add(Building(towerKind[0], 0, 0, ts, ts, SiteFacing.South));
            if (hasTower[1]) plan.Buildings.Add(Building(towerKind[1], w - ts, 0, ts, ts, SiteFacing.South));
            if (hasTower[2]) plan.Buildings.Add(Building(towerKind[2], 0, h - ts, ts, ts, SiteFacing.North));
            if (hasTower[3]) plan.Buildings.Add(Building(towerKind[3], w - ts, h - ts, ts, ts, SiteFacing.North));

            // South curtain wall with protruding gate piers flanking the main gate.
            int swStart = hasTower[0] ? ts : 0;
            int swEnd = gateX0 - pier - 1;
            if (swEnd >= swStart)
                plan.Buildings.Add(Building(ForestPropKind.FortWall, swStart, 0, swEnd - swStart + 1, 1, SiteFacing.South));
            plan.Buildings.Add(Building(ForestPropKind.FortWall, gateX0 - pier, 0, pier, pier, SiteFacing.South));
            plan.Buildings.Add(Building(ForestPropKind.FortWall, gateX1 + 1, 0, pier, pier, SiteFacing.South));
            int seStart = gateX1 + pier + 1;
            int seEnd = hasTower[1] ? w - ts - 1 : w - 1;
            if (seEnd >= seStart)
                plan.Buildings.Add(Building(ForestPropKind.FortWall, seStart, 0, seEnd - seStart + 1, 1, SiteFacing.South));
            plan.Entries.Add((gateCenter, 0));

            // North curtain wall.
            int nwStart = hasTower[2] ? ts : 0;
            int neEnd = hasTower[3] ? w - ts - 1 : w - 1;
            if (neEnd >= nwStart)
                plan.Buildings.Add(Building(ForestPropKind.FortWall, nwStart, h - 1, neEnd - nwStart + 1, 1, SiteFacing.North));

            // West curtain wall with guaranteed wide breach.
            int wStart = hasTower[0] ? ts : 1;
            int wEnd = hasTower[2] ? h - ts - 1 : h - 2;
            if (breachZ0 - 1 >= wStart)
                plan.Buildings.Add(Building(ForestPropKind.FortWall, 0, wStart, 1, breachZ0 - wStart, SiteFacing.West));
            if (wEnd >= breachZ0 + breachW)
                plan.Buildings.Add(Building(ForestPropKind.FortWall, 0, breachZ0 + breachW, 1, wEnd - (breachZ0 + breachW) + 1, SiteFacing.West));
            plan.Entries.Add((0, breachZ0 + breachW / 2));

            // East curtain wall (solid in forest; 50% chance of a second side breach in spacious meadow).
            int eStart = hasTower[1] ? ts : 1;
            int eEnd = hasTower[3] ? h - ts - 1 : h - 2;
            if (large && rng.Next(2) == 0)
            {
                int eBreachZ0 = h / 2 - 1 + rng.Next(-SiteTuning.SmallPositionJitter, SiteTuning.SmallPositionJitter + 1);
                if (eBreachZ0 - 1 >= eStart)
                    plan.Buildings.Add(Building(ForestPropKind.FortWall, w - 1, eStart, 1, eBreachZ0 - eStart, SiteFacing.East));
                if (eEnd >= eBreachZ0 + breachW)
                    plan.Buildings.Add(Building(ForestPropKind.FortWall, w - 1, eBreachZ0 + breachW, 1, eEnd - (eBreachZ0 + breachW) + 1, SiteFacing.East));
                plan.Entries.Add((w - 1, eBreachZ0 + breachW / 2));
                plan.YardPatches.Add(new SiteRect { X = gateCenter, Z = eBreachZ0, Width = w - gateCenter, Depth = breachW, Ground = ForestGround.Trail });
            }
            else if (eEnd >= eStart)
            {
                plan.Buildings.Add(Building(ForestPropKind.FortWall, w - 1, eStart, 1, eEnd - eStart + 1, SiteFacing.East));
            }

            // Central-rear ruined keep facing south into the courtyard.
            plan.Buildings.Add(Building(ForestPropKind.RuinedKeep, keepX, keepZ, keepW, keepD, SiteFacing.South));

            // Interior broken stone partition walls for courtyard cover.
            if (large)
            {
                plan.Buildings.Add(Wall(SiteTuning.FortMeadowCoverWallAX, SiteTuning.FortMeadowCoverWallAZ, SiteTuning.FortMeadowCoverWallAW, 1, SiteFacing.North, false));
                plan.Buildings.Add(Wall(SiteTuning.FortMeadowCoverWallBX, SiteTuning.FortMeadowCoverWallBZ, 1, SiteTuning.FortMeadowCoverWallBD, SiteFacing.West, false));
            }
            else
            {
                plan.Buildings.Add(Wall(SiteTuning.FortForestCoverWallAX, SiteTuning.FortForestCoverWallAZ, SiteTuning.FortForestCoverWallAW, 1, SiteFacing.North, false));
                plan.Buildings.Add(Wall(SiteTuning.FortForestCoverWallBX, SiteTuning.FortForestCoverWallBZ, 1, SiteTuning.FortForestCoverWallBD, SiteFacing.West, false));
            }

            // Walkable rubble piles scattered inside the courtyard, near towers, keep, and breach.
            plan.Decors.Add(Decor(ForestPropKind.Rubble, ts + 1, ts + 1, SiteFacing.North));
            plan.Decors.Add(Decor(ForestPropKind.Rubble, w - ts - 2, ts + 1, SiteFacing.East));
            plan.Decors.Add(Decor(ForestPropKind.Rubble, ts + 1, h - ts - 2, SiteFacing.South));
            plan.Decors.Add(Decor(ForestPropKind.Rubble, w - ts - 2, h - ts - 2, SiteFacing.West));
            plan.Decors.Add(Decor(ForestPropKind.Rubble, 2, breachZ0 - 1, SiteFacing.East));
            plan.Decors.Add(Decor(ForestPropKind.Rubble, 2, breachZ0 + breachW, SiteFacing.North));
            plan.Decors.Add(Decor(ForestPropKind.Rubble, keepX - 2, keepZ + 1, SiteFacing.West));
            plan.Decors.Add(Decor(ForestPropKind.Rubble, keepX + keepW + 1, keepZ + 1, SiteFacing.East));

            return plan;
        }

        static SitePlan BuildBanditCamp(bool large, Random rng)
        {
            int w = large ? SiteTuning.BanditMeadowWidth : SiteTuning.BanditForestWidth;
            int h = large ? SiteTuning.BanditMeadowHeight : SiteTuning.BanditForestHeight;
            int openW = SiteTuning.BanditOpeningWidth;
            int cx = w / 2;
            int cz = h / 2;
            int gateX0 = cx - openW / 2;
            int breachZ0 = cz - openW / 2;

            var plan = new SitePlan
            {
                LairKind = LairSiteKind.BanditCamp,
                Width = w,
                Height = h,
                FarmSpotX = cx,
                FarmSpotZ = cz - SiteTuning.BanditCampSpotSouthOffset,
                HasApproach = false,
                CampRadius = large ? SiteTuning.BanditMeadowCampRadius : SiteTuning.BanditForestCampRadius,
                InteriorX = 1,
                InteriorZ = 1,
                InteriorW = w - 2,
                InteriorH = h - 2,
            };

            // Trampled dirt camp center and lanes through both palisade openings.
            int tr = SiteTuning.BanditTrailHalfSpan;
            plan.YardPatches.Add(new SiteRect { X = cx - tr, Z = cz - tr, Width = tr * 2 + 1, Depth = tr * 2 + 1, Ground = ForestGround.Trail });
            plan.YardPatches.Add(new SiteRect { X = gateX0, Z = 0, Width = openW, Depth = cz, Ground = ForestGround.Trail });
            plan.YardPatches.Add(new SiteRect { X = 0, Z = breachZ0, Width = cx, Depth = openW, Ground = ForestGround.Trail });

            // Wooden palisade perimeter with two wide openings (south and west).
            plan.Buildings.Add(Building(ForestPropKind.Palisade, 0, 0, gateX0, 1, SiteFacing.South));
            plan.Buildings.Add(Building(ForestPropKind.Palisade, gateX0 + openW, 0, w - (gateX0 + openW), 1, SiteFacing.South));
            plan.Buildings.Add(Building(ForestPropKind.Palisade, 0, 1, 1, breachZ0 - 1, SiteFacing.West));
            plan.Buildings.Add(Building(ForestPropKind.Palisade, 0, breachZ0 + openW, 1, h - 1 - (breachZ0 + openW), SiteFacing.West));
            plan.Buildings.Add(Building(ForestPropKind.Palisade, w - 1, 1, 1, h - 2, SiteFacing.East));
            plan.Buildings.Add(Building(ForestPropKind.Palisade, 0, h - 1, w, 1, SiteFacing.North));
            plan.Entries.Add((cx, 0));
            plan.Entries.Add((0, cz));

            // Plank lookout near NE corner overlooking camp and gate.
            int look = SiteTuning.BanditLookoutSize;
            int lookInset = SiteTuning.BanditLookoutInset;
            plan.Buildings.Add(Building(ForestPropKind.Lookout, w - lookInset, h - lookInset, look, look, SiteFacing.South));

            // Tents and stacked crates.
            var tents = large ? BanditMeadowTents : BanditForestTents;
            for (int i = 0; i < tents.Length; i++)
                plan.Buildings.Add(Building(ForestPropKind.Tent, tents[i].X, tents[i].Z, tents[i].W, tents[i].D, tents[i].Facing));

            var crates = large ? BanditMeadowCrates : BanditForestCrates;
            for (int i = 0; i < crates.Length; i++)
                plan.Buildings.Add(Building(ForestPropKind.CrateStack, crates[i].X, crates[i].Z, crates[i].W, crates[i].D, crates[i].Facing));

            // Lit walkable campfire in the center.
            plan.Decors.Add(Decor(ForestPropKind.Campfire, cx, cz, SiteFacing.South));
            return plan;
        }

        static SitePlan BuildGoblinCamp(bool large, Random rng)
        {
            int w = large ? SiteTuning.GoblinMeadowWidth : SiteTuning.GoblinForestWidth;
            int h = large ? SiteTuning.GoblinMeadowHeight : SiteTuning.GoblinForestHeight;
            int cx = w / 2;
            int cz = h / 2;

            var plan = new SitePlan
            {
                LairKind = LairSiteKind.GoblinCamp,
                Width = w,
                Height = h,
                FarmSpotX = cx,
                FarmSpotZ = cz - SiteTuning.GoblinCampSpotSouthOffset,
                HasApproach = false,
                CampRadius = large ? SiteTuning.GoblinMeadowCampRadius : SiteTuning.GoblinForestCampRadius,
                InteriorX = 1,
                InteriorZ = 1,
                InteriorW = w - 2,
                InteriorH = h - 2,
            };

            int tr = SiteTuning.GoblinTrailHalfSpan;
            plan.YardPatches.Add(new SiteRect { X = cx - tr, Z = cz - tr, Width = tr * 2 + 1, Depth = tr * 2 + 1, Ground = ForestGround.Trail });
            plan.YardPatches.Add(new SiteRect { X = cx - 1, Z = 0, Width = 3, Depth = cz, Ground = ForestGround.Trail });

            var hutSlots = large ? GoblinMeadowHutSlots : GoblinForestHutSlots;
            for (int i = 0; i < hutSlots.Length; i++)
            {
                var s = hutSlots[i];
                int hw = s.MaxW > 2 && rng.Next(3) == 0 ? s.MaxW - 1 : s.MaxW;
                int hd = s.MaxD > 2 && rng.Next(3) == 0 ? s.MaxD - 1 : s.MaxD;
                int hx = s.X + rng.Next(0, s.MaxW - hw + 1);
                int hz = s.Z + rng.Next(0, s.MaxD - hd + 1);
                plan.Buildings.Add(Building(ForestPropKind.GoblinHut, hx, hz, hw, hd, s.Facing));
            }

            // Walkable bonfire, perimeter spiked stakes, and bone totems.
            plan.Decors.Add(Decor(ForestPropKind.Bonfire, cx, cz, SiteFacing.South));

            var stakes = large ? GoblinMeadowStakes : GoblinForestStakes;
            for (int i = 0; i < stakes.Length; i++)
                plan.Decors.Add(Decor(ForestPropKind.SpikedStakes, stakes[i].X, stakes[i].Z, stakes[i].Facing));

            var totems = large ? GoblinMeadowTotems : GoblinForestTotems;
            for (int i = 0; i < totems.Length; i++)
                plan.Decors.Add(Decor(ForestPropKind.BoneTotem, totems[i].X, totems[i].Z, totems[i].Facing));

            plan.Entries.Add((cx, 0));
            plan.Entries.Add((0, cz));
            return plan;
        }

        static SitePlan BuildBeastDen(bool large, Random rng)
        {
            int w = large ? SiteTuning.BeastMeadowWidth : SiteTuning.BeastForestWidth;
            int h = large ? SiteTuning.BeastMeadowHeight : SiteTuning.BeastForestHeight;
            int cx = w / 2;
            int outX = large ? SiteTuning.BeastMeadowOutcropX : SiteTuning.BeastForestOutcropX;
            int outZ = large ? SiteTuning.BeastMeadowOutcropZ : SiteTuning.BeastForestOutcropZ;
            int outW = large ? SiteTuning.BeastMeadowOutcropW : SiteTuning.BeastForestOutcropW;
            int outD = large ? SiteTuning.BeastMeadowOutcropD : SiteTuning.BeastForestOutcropD;

            var plan = new SitePlan
            {
                LairKind = LairSiteKind.BeastDen,
                Width = w,
                Height = h,
                FarmSpotX = cx,
                FarmSpotZ = SiteTuning.BeastCampSpotZ,
                HasApproach = false,
                CampRadius = large ? SiteTuning.BeastMeadowCampRadius : SiteTuning.BeastForestCampRadius,
                InteriorX = 1,
                InteriorZ = 1,
                InteriorW = w - 2,
                InteriorH = h - 2,
            };

            // Dirt apron before the dark cave mouth.
            plan.YardPatches.Add(new SiteRect { X = outX, Z = SiteTuning.BeastCampSpotZ - 1, Width = outW, Depth = outZ - (SiteTuning.BeastCampSpotZ - 1), Ground = ForestGround.Trail });

            // Rock outcrop with dark cave mouth facing south.
            plan.Buildings.Add(Building(ForestPropKind.CaveOutcrop, outX, outZ, outW, outD, SiteFacing.South));

            // Surrounding craggy boulders.
            var boulders = large ? BeastMeadowBoulders : BeastForestBoulders;
            for (int i = 0; i < boulders.Length; i++)
                plan.Buildings.Add(Building(ForestPropKind.Boulder, boulders[i].X, boulders[i].Z, boulders[i].W, boulders[i].D, (SiteFacing)(i % SiteTuning.QuarterTurnCount)));

            var extras = large ? BeastMeadowExtraBoulders : BeastForestExtraBoulders;
            for (int i = 0; i < extras.Length; i++)
                if (rng.Next(2) == 0)
                    plan.Buildings.Add(Building(ForestPropKind.Boulder, extras[i].X, extras[i].Z, 1, 1, (SiteFacing)rng.Next(SiteTuning.QuarterTurnCount)));

            // Walkable bones scattered in front of the den.
            var bones = large ? BeastMeadowBones : BeastForestBones;
            for (int i = 0; i < bones.Length; i++)
                plan.Decors.Add(Decor(ForestPropKind.Bones, bones[i].X, bones[i].Z, (SiteFacing)rng.Next(SiteTuning.QuarterTurnCount)));

            plan.Entries.Add((cx, 0));
            plan.Entries.Add((0, SiteTuning.BeastCampSpotZ - 2));
            return plan;
        }

        static SitePlan BuildOldCrypt(bool large, Random rng)
        {
            int w = large ? SiteTuning.CryptMeadowWidth : SiteTuning.CryptForestWidth;
            int h = large ? SiteTuning.CryptMeadowHeight : SiteTuning.CryptForestHeight;
            int cx = w / 2;
            int mX = large ? SiteTuning.CryptMeadowMausoleumX : SiteTuning.CryptForestMausoleumX;
            int mZ = large ? SiteTuning.CryptMeadowMausoleumZ : SiteTuning.CryptForestMausoleumZ;
            int mW = large ? SiteTuning.CryptMeadowMausoleumW : SiteTuning.CryptForestMausoleumW;
            int mD = large ? SiteTuning.CryptMeadowMausoleumD : SiteTuning.CryptForestMausoleumD;

            var plan = new SitePlan
            {
                LairKind = LairSiteKind.OldCrypt,
                Width = w,
                Height = h,
                FarmSpotX = cx,
                FarmSpotZ = SiteTuning.CryptCampSpotZ,
                HasApproach = false,
                CampRadius = large ? SiteTuning.CryptMeadowCampRadius : SiteTuning.CryptForestCampRadius,
                InteriorX = 1,
                InteriorZ = 1,
                InteriorW = w - 2,
                InteriorH = h - 2,
            };

            // Processional dirt aisle leading to the altar and mausoleum.
            plan.YardPatches.Add(new SiteRect { X = cx - SiteTuning.CryptAisleWidth / 2, Z = 0, Width = SiteTuning.CryptAisleWidth, Depth = mZ, Ground = ForestGround.Trail });

            // Small stone mausoleum facing south and stone altar ahead of it.
            plan.Buildings.Add(Building(ForestPropKind.Mausoleum, mX, mZ, mW, mD, SiteFacing.South));
            plan.Buildings.Add(Building(ForestPropKind.Altar, cx - SiteTuning.CryptAltarW / 2, SiteTuning.CryptAltarZ, SiteTuning.CryptAltarW, SiteTuning.CryptAltarD, SiteFacing.South));

            // Flanking broken stone columns (5 or 6 standing stumps).
            int westColX = SiteTuning.CryptColumnWestX;
            int eastColX = w - SiteTuning.CryptColumnEastInset;
            var colPositions = new (int X, int Z)[]
            {
                (westColX, SiteTuning.CryptColumnSouthZ),
                (westColX, SiteTuning.CryptColumnMidZ),
                (westColX, SiteTuning.CryptColumnNorthZ),
                (eastColX, SiteTuning.CryptColumnSouthZ),
                (eastColX, SiteTuning.CryptColumnMidZ),
                (eastColX, SiteTuning.CryptColumnNorthZ),
            };
            int skipCol = rng.Next(2) == 0 ? rng.Next(colPositions.Length) : -1;
            for (int i = 0; i < colPositions.Length; i++)
            {
                if (i == skipCol) continue;
                plan.Buildings.Add(Building(ForestPropKind.BrokenColumn, colPositions[i].X, colPositions[i].Z, 1, 1, SiteFacing.South));
            }

            // Walkable weathered graves on both flanks.
            var graves = large ? CryptMeadowGraves : CryptForestGraves;
            for (int i = 0; i < graves.Length; i++)
                plan.Decors.Add(Decor(ForestPropKind.Grave, graves[i].X, graves[i].Z, SiteFacing.South));

            plan.Entries.Add((cx, 0));
            plan.Entries.Add((0, SiteTuning.CryptCampSpotZ - 2));
            return plan;
        }

        // ---------- Clearing point of interest builders (11x11 square with empty walkable outer ring) ----------

        static SitePlan NewClearingPlan(ClearingSiteKind kind, int spotX, int spotZ) =>
            new SitePlan
            {
                ClearingKind = kind,
                Width = SiteTuning.ClearingBoxSize,
                Height = SiteTuning.ClearingBoxSize,
                StampYard = true,
                HasApproach = false,
                FarmSpotX = spotX,
                FarmSpotZ = spotZ,
            };

        static SitePlan BuildHunterCabin()
        {
            var plan = NewClearingPlan(ClearingSiteKind.HunterCabin, SiteTuning.HunterSpotX, SiteTuning.HunterSpotZ);
            plan.YardPatches.Add(new SiteRect
            {
                X = SiteTuning.HunterYardX, Z = SiteTuning.HunterYardZ,
                Width = SiteTuning.HunterYardW, Depth = SiteTuning.HunterYardD,
                Ground = ForestGround.Trail,
            });
            plan.Buildings.Add(Building(ForestPropKind.LogCabin,
                SiteTuning.HunterCabinX, SiteTuning.HunterCabinZ, SiteTuning.HunterCabinW, SiteTuning.HunterCabinD, SiteFacing.South));
            plan.Buildings.Add(Building(ForestPropKind.DryingRack,
                SiteTuning.HunterRackX, SiteTuning.HunterRackZ, SiteTuning.HunterRackW, SiteTuning.HunterRackD, SiteFacing.South));
            plan.Buildings.Add(Building(ForestPropKind.Woodpile,
                SiteTuning.HunterWoodpileX, SiteTuning.HunterWoodpileZ, SiteTuning.HunterWoodpileW, SiteTuning.HunterWoodpileD, SiteFacing.North));
            plan.Decors.Add(Decor(ForestPropKind.ColdCampfire, SiteTuning.HunterFireX, SiteTuning.HunterFireZ, SiteFacing.South));
            plan.Decors.Add(Decor(ForestPropKind.TreeStump, SiteTuning.HunterStumpX, SiteTuning.HunterStumpZ, SiteFacing.North));
            return plan;
        }

        static SitePlan BuildWoodcutterYard()
        {
            var plan = NewClearingPlan(ClearingSiteKind.WoodcutterYard, SiteTuning.WoodcutterSpotX, SiteTuning.WoodcutterSpotZ);
            plan.YardPatches.Add(new SiteRect
            {
                X = SiteTuning.WoodcutterYardX, Z = SiteTuning.WoodcutterYardZ,
                Width = SiteTuning.WoodcutterYardW, Depth = SiteTuning.WoodcutterYardD,
                Ground = ForestGround.Trail,
            });
            plan.Buildings.Add(Building(ForestPropKind.WoodShed,
                SiteTuning.WoodcutterShedX, SiteTuning.WoodcutterShedZ, SiteTuning.WoodcutterShedW, SiteTuning.WoodcutterShedD, SiteFacing.South));
            plan.Buildings.Add(Building(ForestPropKind.Woodpile,
                SiteTuning.WoodcutterNorthPileX, SiteTuning.WoodcutterNorthPileZ, SiteTuning.WoodcutterNorthPileW, SiteTuning.WoodcutterNorthPileD, SiteFacing.South));
            plan.Buildings.Add(Building(ForestPropKind.Woodpile,
                SiteTuning.WoodcutterEastPileX, SiteTuning.WoodcutterEastPileZ, SiteTuning.WoodcutterEastPileW, SiteTuning.WoodcutterEastPileD, SiteFacing.West));
            plan.Decors.Add(Decor(ForestPropKind.ChoppingBlock, SiteTuning.WoodcutterBlockX, SiteTuning.WoodcutterBlockZ, SiteFacing.South));
            for (int i = 0; i < WoodcutterTrunks.Length; i++)
                plan.Decors.Add(Decor(ForestPropKind.FelledTrunk, WoodcutterTrunks[i].X, WoodcutterTrunks[i].Z, WoodcutterTrunks[i].Facing));
            for (int i = 0; i < WoodcutterStumps.Length; i++)
                plan.Decors.Add(Decor(ForestPropKind.TreeStump, WoodcutterStumps[i].X, WoodcutterStumps[i].Z, WoodcutterStumps[i].Facing));
            return plan;
        }

        static SitePlan BuildCharcoalBurner(Random rng)
        {
            var plan = NewClearingPlan(ClearingSiteKind.CharcoalBurner, SiteTuning.CharcoalSpotX, SiteTuning.CharcoalSpotZ);
            plan.YardPatches.Add(new SiteRect
            {
                X = SiteTuning.CharcoalYardX, Z = SiteTuning.CharcoalYardZ,
                Width = SiteTuning.CharcoalYardW, Depth = SiteTuning.CharcoalYardD,
                Ground = ForestGround.Trail,
            });
            plan.Buildings.Add(Building(ForestPropKind.LeanTo,
                SiteTuning.CharcoalLeanToX, SiteTuning.CharcoalLeanToZ, SiteTuning.CharcoalLeanToW, SiteTuning.CharcoalLeanToD, SiteFacing.South));
            int ms = SiteTuning.CharcoalMoundSize;
            plan.Buildings.Add(Building(ForestPropKind.CharcoalMound, SiteTuning.CharcoalMoundAX, SiteTuning.CharcoalMoundAZ, ms, ms, SiteFacing.South));
            plan.Buildings.Add(Building(ForestPropKind.CharcoalMound, SiteTuning.CharcoalMoundBX, SiteTuning.CharcoalMoundBZ, ms, ms, SiteFacing.South));
            if (rng.Next(2) == 0)
                plan.Buildings.Add(Building(ForestPropKind.CharcoalMound, SiteTuning.CharcoalMoundCX, SiteTuning.CharcoalMoundCZ, ms, ms, SiteFacing.South));
            for (int i = 0; i < CharcoalSackSpots.Length; i++)
                plan.Decors.Add(Decor(ForestPropKind.CharcoalSacks, CharcoalSackSpots[i].X, CharcoalSackSpots[i].Z, CharcoalSackSpots[i].Facing));
            return plan;
        }

        static SitePlan BuildWaysideShrine()
        {
            var plan = NewClearingPlan(ClearingSiteKind.WaysideShrine, SiteTuning.ShrineSpotX, SiteTuning.ShrineSpotZ);
            plan.YardPatches.Add(new SiteRect
            {
                X = SiteTuning.ShrinePathX, Z = SiteTuning.ShrinePathZ,
                Width = SiteTuning.ShrinePathW, Depth = SiteTuning.ShrinePathD,
                Ground = ForestGround.Trail,
            });
            plan.Buildings.Add(Building(ForestPropKind.WaysideShrine,
                SiteTuning.ShrineX, SiteTuning.ShrineZ, SiteTuning.ShrineSize, SiteTuning.ShrineSize, SiteFacing.South));
            for (int i = 0; i < ShrineFlowers.Length; i++)
                plan.Decors.Add(Decor(ForestPropKind.FlowerBed, ShrineFlowers[i].X, ShrineFlowers[i].Z, ShrineFlowers[i].Facing));
            return plan;
        }

        static SitePlan BuildWreckedWagon()
        {
            var plan = NewClearingPlan(ClearingSiteKind.WreckedWagon, SiteTuning.WagonSpotX, SiteTuning.WagonSpotZ);
            plan.YardPatches.Add(new SiteRect
            {
                X = SiteTuning.WagonYardX, Z = SiteTuning.WagonYardZ,
                Width = SiteTuning.WagonYardW, Depth = SiteTuning.WagonYardD,
                Ground = ForestGround.Trail,
            });
            plan.Buildings.Add(Building(ForestPropKind.WreckedWagon,
                SiteTuning.WagonX, SiteTuning.WagonZ, SiteTuning.WagonW, SiteTuning.WagonD, SiteFacing.South));
            plan.Decors.Add(Decor(ForestPropKind.BrokenWheel, SiteTuning.WagonWheelX, SiteTuning.WagonWheelZ, SiteFacing.South));
            for (int i = 0; i < WagonCrates.Length; i++)
                plan.Decors.Add(Decor(ForestPropKind.CargoCrate, WagonCrates[i].X, WagonCrates[i].Z, WagonCrates[i].Facing));
            for (int i = 0; i < WagonBarrels.Length; i++)
                plan.Decors.Add(Decor(ForestPropKind.CargoBarrel, WagonBarrels[i].X, WagonBarrels[i].Z, WagonBarrels[i].Facing));
            return plan;
        }

        static SitePlan BuildWatchtower()
        {
            var plan = NewClearingPlan(ClearingSiteKind.Watchtower, SiteTuning.WatchtowerSpotX, SiteTuning.WatchtowerSpotZ);
            plan.YardPatches.Add(new SiteRect
            {
                X = SiteTuning.WatchtowerYardX, Z = SiteTuning.WatchtowerYardZ,
                Width = SiteTuning.WatchtowerYardW, Depth = SiteTuning.WatchtowerYardD,
                Ground = ForestGround.Trail,
            });
            plan.Buildings.Add(Building(ForestPropKind.Watchtower,
                SiteTuning.WatchtowerX, SiteTuning.WatchtowerZ, SiteTuning.WatchtowerSize, SiteTuning.WatchtowerSize, SiteFacing.South));
            plan.Decors.Add(Decor(ForestPropKind.ColdCampfire, SiteTuning.WatchtowerFireX, SiteTuning.WatchtowerFireZ, SiteFacing.North));
            plan.Decors.Add(Decor(ForestPropKind.CargoBarrel, SiteTuning.WatchtowerBarrelX, SiteTuning.WatchtowerBarrelZ, SiteFacing.West));
            return plan;
        }

        // ---------- Fence stamping and plan transforms ----------

        static void StampFence(SiteFence fn, ForestGround[] ground, int mapW, int xLo, int xHi, int zLo, int zHi,
            List<ForestProp> props, bool[] propOccupied, Random rng, int originX, int originZ)
        {
            int fx0 = originX + fn.X;
            int fx1 = fx0 + fn.Width - 1;
            int fz0 = originZ + fn.Z;
            int fz1 = fz0 + fn.Depth - 1;

            int northGap = fn.Partial ? fn.Width / 2 - SiteTuning.BurntFenceGapMedium / 2 : -1;
            int southGap = fn.Partial ? fn.Width / 2 - SiteTuning.BurntFenceGapMedium / 2 : -1;
            int eastGap = fn.Partial ? fn.Depth / 2 - SiteTuning.BurntFenceGapWide / 2 : -1;
            int westExtraGap = fn.Partial ? 1 : -1;

            for (int gz = fz0; gz <= fz1; gz++)
            {
                if (gz < zLo || gz > zHi) continue;
                int lz = gz - fz0;
                int row = gz * mapW;

                for (int gx = fx0; gx <= fx1; gx++)
                {
                    if (gx < xLo || gx > xHi) continue;
                    bool onWest = gx == fx0, onEast = gx == fx1, onSouth = gz == fz0, onNorth = gz == fz1;
                    if (!onWest && !onEast && !onSouth && !onNorth) continue;

                    int lx = gx - fx0;
                    if (IsGateCell(fn, onWest, onEast, onSouth, onNorth, lx, lz))
                    {
                        ground[row + gx] = ForestGround.Grass;
                        continue;
                    }

                    if (fn.Partial && IsPartialFenceGap(fn, onWest, onEast, onSouth, onNorth, lx, lz, northGap, southGap, eastGap, westExtraGap))
                    {
                        ground[row + gx] = ForestGround.Grass;
                        continue;
                    }

                    ground[row + gx] = ForestGround.Fence;
                    bool corner = (onWest || onEast) && (onSouth || onNorth);
                    bool gatePost = IsGatePostCell(fn, onWest, onEast, onSouth, onNorth, lx, lz);
                    if (corner || gatePost || (gx + gz) % SiteTuning.FencePostStep == 0)
                    {
                        int idx = row + gx;
                        if (propOccupied == null || !propOccupied[idx])
                        {
                            if (propOccupied != null) propOccupied[idx] = true;
                            props.Add(new ForestProp
                            {
                                Kind = ForestPropKind.FencePost,
                                X = gx,
                                Z = gz,
                                Width = 1,
                                Depth = 1,
                                Scale = ForestGenerator.Lerp(rng, ForestTuning.FencePostMinScale, ForestTuning.FencePostMaxScale),
                                Turn = (float)(rng.NextDouble() * ForestTuning.FullTurnDegrees),
                            });
                        }
                    }
                }
            }
        }

        static bool IsGateCell(SiteFence fn, bool onWest, bool onEast, bool onSouth, bool onNorth, int lx, int lz)
        {
            switch (fn.GateSide)
            {
                case SiteFacing.West: return onWest && lz >= fn.GateOffset && lz < fn.GateOffset + fn.GateWidth;
                case SiteFacing.East: return onEast && lz >= fn.GateOffset && lz < fn.GateOffset + fn.GateWidth;
                case SiteFacing.South: return onSouth && lx >= fn.GateOffset && lx < fn.GateOffset + fn.GateWidth;
                case SiteFacing.North: return onNorth && lx >= fn.GateOffset && lx < fn.GateOffset + fn.GateWidth;
                default: return false;
            }
        }

        static bool IsGatePostCell(SiteFence fn, bool onWest, bool onEast, bool onSouth, bool onNorth, int lx, int lz)
        {
            switch (fn.GateSide)
            {
                case SiteFacing.West: return onWest && (lz == fn.GateOffset - 1 || lz == fn.GateOffset + fn.GateWidth);
                case SiteFacing.East: return onEast && (lz == fn.GateOffset - 1 || lz == fn.GateOffset + fn.GateWidth);
                case SiteFacing.South: return onSouth && (lx == fn.GateOffset - 1 || lx == fn.GateOffset + fn.GateWidth);
                case SiteFacing.North: return onNorth && (lx == fn.GateOffset - 1 || lx == fn.GateOffset + fn.GateWidth);
                default: return false;
            }
        }

        static bool IsPartialFenceGap(SiteFence fn, bool onWest, bool onEast, bool onSouth, bool onNorth, int lx, int lz,
            int northGap, int southGap, int eastGap, int westExtraGap)
        {
            if (onNorth && lx >= northGap && lx < northGap + SiteTuning.BurntFenceGapMedium) return true;
            if (onSouth && lx >= southGap && lx < southGap + SiteTuning.BurntFenceGapMedium) return true;
            if (fn.GateSide == SiteFacing.West)
            {
                if (onEast && lz >= eastGap && lz < eastGap + SiteTuning.BurntFenceGapWide) return true;
                if (onWest && lz >= westExtraGap && lz < westExtraGap + SiteTuning.BurntFenceGapShort) return true;
            }
            else
            {
                if (onWest && lz >= eastGap && lz < eastGap + SiteTuning.BurntFenceGapWide) return true;
                if (onEast && lz >= westExtraGap && lz < westExtraGap + SiteTuning.BurntFenceGapShort) return true;
            }
            return false;
        }

        static void MirrorPlanX(SitePlan plan)
        {
            plan.MirroredX = !plan.MirroredX;
            int w = plan.Width;
            for (int i = 0; i < plan.Buildings.Count; i++)
            {
                var b = plan.Buildings[i];
                b.X = w - b.X - b.Width;
                b.Facing = FlipFacingX(b.Facing);
                plan.Buildings[i] = b;
            }
            for (int i = 0; i < plan.Fields.Count; i++)
            {
                var f = plan.Fields[i];
                f.X = w - f.X - f.Width;
                plan.Fields[i] = f;
            }
            for (int i = 0; i < plan.Fences.Count; i++)
            {
                var fn = plan.Fences[i];
                fn.X = w - fn.X - fn.Width;
                fn.GateSide = FlipFacingX(fn.GateSide);
                if (fn.GateSide == SiteFacing.North || fn.GateSide == SiteFacing.South)
                    fn.GateOffset = fn.Width - fn.GateOffset - fn.GateWidth;
                plan.Fences[i] = fn;
            }
            for (int i = 0; i < plan.YardPatches.Count; i++)
            {
                var r = plan.YardPatches[i];
                r.X = w - r.X - r.Width;
                plan.YardPatches[i] = r;
            }
            for (int i = 0; i < plan.Decors.Count; i++)
            {
                var d = plan.Decors[i];
                d.X = w - 1 - d.X;
                d.Facing = FlipFacingX(d.Facing);
                plan.Decors[i] = d;
            }
            for (int i = 0; i < plan.Entries.Count; i++)
            {
                var e = plan.Entries[i];
                plan.Entries[i] = (w - 1 - e.X, e.Z);
            }
            if (plan.InteriorW > 0)
                plan.InteriorX = w - plan.InteriorX - plan.InteriorW;
            plan.FarmSpotX = w - 1 - plan.FarmSpotX;
        }

        static void RotateSquarePlan(SitePlan plan, int quarterTurns)
        {
            int turns = ((quarterTurns % SiteTuning.QuarterTurnCount) + SiteTuning.QuarterTurnCount) % SiteTuning.QuarterTurnCount;
            int n = plan.Width;
            for (int t = 0; t < turns; t++)
            {
                for (int i = 0; i < plan.Buildings.Count; i++)
                {
                    var b = plan.Buildings[i];
                    int nx = n - b.Z - b.Depth;
                    int nz = b.X;
                    int nw = b.Depth;
                    int nd = b.Width;
                    b.X = nx;
                    b.Z = nz;
                    b.Width = nw;
                    b.Depth = nd;
                    b.Facing = RotateFacingCcw(b.Facing);
                    plan.Buildings[i] = b;
                }
                for (int i = 0; i < plan.YardPatches.Count; i++)
                {
                    var r = plan.YardPatches[i];
                    int nx = n - r.Z - r.Depth;
                    int nz = r.X;
                    int nw = r.Depth;
                    int nd = r.Width;
                    r.X = nx;
                    r.Z = nz;
                    r.Width = nw;
                    r.Depth = nd;
                    plan.YardPatches[i] = r;
                }
                for (int i = 0; i < plan.Decors.Count; i++)
                {
                    var d = plan.Decors[i];
                    int nx = n - 1 - d.Z;
                    int nz = d.X;
                    d.X = nx;
                    d.Z = nz;
                    d.Facing = RotateFacingCcw(d.Facing);
                    plan.Decors[i] = d;
                }
                int spotNx = n - 1 - plan.FarmSpotZ;
                int spotNz = plan.FarmSpotX;
                plan.FarmSpotX = spotNx;
                plan.FarmSpotZ = spotNz;
            }
        }

        static SiteFacing FlipFacingX(SiteFacing f) =>
            f == SiteFacing.East ? SiteFacing.West : f == SiteFacing.West ? SiteFacing.East : f;

        static SiteFacing RotateFacingCcw(SiteFacing f) =>
            (SiteFacing)(((int)f + SiteTuning.QuarterTurnCount - 1) % SiteTuning.QuarterTurnCount);

        static uint MixHash(int seed, uint salt)
        {
            unchecked
            {
                uint h = (uint)seed ^ salt;
                h ^= h >> SiteTuning.HashShiftA;
                h *= SiteTuning.HashMulA;
                h ^= h >> SiteTuning.HashShiftB;
                h *= SiteTuning.HashMulB;
                h ^= h >> SiteTuning.HashShiftA;
                return h;
            }
        }
    }
}
