using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static ProceduralMesh;
using Object = UnityEngine.Object;

/// <summary>
/// Named gameplay, lighting, HUD, and visual constants for playable forest errand outings.
/// </summary>
public static class ForestGameTuning
{
    // Test entry and outing flow
    public const int TestCompanionLevel = 1;
    public const int MaxRollAttempts = 64;
    public const int RollSeedStep = 7919;
    public const float ReturnUnlockSeconds = 10f;
    public const float PickupInteractRange = 2.5f;
    public const float PickupCancelMoveDistance = 0.35f;
    public const float FellInteractRange = 2.5f;
    public const float FellCancelMoveDistance = 0.35f;
    public const float FellAimMinDot = 0.93f; // the camera must point within about 21 degrees (flat) of the trunk
    public const float FellFacingMinDot = 0.5f; // a tree is offered only within 60 degrees of where the player looks
    public const float FellMaxLookDownY = -0.5f; // camera forward.y below this (about 30 degrees down) offers no tree
    public const float AxeSwingIntervalSeconds = 0.75f;
    public const float WolfSearchArriveRadius = 2.5f;
    public const float StartBannerSeconds = 4f;
    public const float EnemySpawnSpreadFallbackMid = 1.1f;
    public const float EnemySpawnSpreadFallbackMin = 0.2f;
    public const float EnemyFallbackSearchRadius = 8f;
    public const float WolfGrassRestRadius = 18f; // metres from its errand spot a sleeping wolf looks for tall grass to lie in
    public const float WolfDenRestRadius = 7f;
    public const float WolfDenMaxCampDistance = 45f;

    // Outdoor day and night lighting
    public const float DaySunIntensity = 1.65f;
    public const float DaySunShadowStrength = 0.7f;
    public const int EntranceLookMetres = 25;
    public const float DaySunPitch = 46f;
    public const float DaySunYaw = -34f;
    public const float DayFogStart = 55f;
    public const float DayFogEnd = 155f;
    public const float MeadowDayFogStart = 75f;
    public const float MeadowDayFogEnd = 215f;
    public const float ForestFogRefSpan = 100f;
    public const float MeadowFogRefSpan = 140f;
    public const float MinOutingFarClipPlane = 500f;
    public static readonly Color DaySunColor = new Color(1.00f, 0.95f, 0.85f);
    public static readonly Color DaySkyColor = new Color(0.58f, 0.74f, 0.92f);
    public static readonly Color DayFogColor = new Color(0.64f, 0.77f, 0.88f);
    // Haze by biome: green under the forest canopy, pale and wide over the open meadow.
    public static readonly Color ForestDayFogColor = new Color(0.58f, 0.72f, 0.66f);
    public static readonly Color MeadowDayFogColor = new Color(0.70f, 0.80f, 0.88f);
    public static readonly Color DayAmbientSky = new Color(0.72f, 0.82f, 0.95f);
    public static readonly Color DayAmbientEquator = new Color(0.68f, 0.72f, 0.62f);
    public static readonly Color DayAmbientGround = new Color(0.42f, 0.45f, 0.32f);

    public const float NightMoonIntensity = 0.26f;
    public const float NightMoonPitch = 38f;
    public const float NightMoonYaw = 142f;
    public const float NightFogDensity = 0.032f;
    public static readonly Color NightMoonColor = new Color(0.45f, 0.58f, 0.88f);
    public static readonly Color NightSkyColor = new Color(0.03f, 0.05f, 0.11f);
    public static readonly Color NightFogColor = new Color(0.03f, 0.05f, 0.10f);
    public static readonly Color NightAmbientColor = new Color(0.06f, 0.09f, 0.16f);

    // HUD and result panel
    public static readonly Color PickupBarColor = new Color(0.32f, 0.72f, 0.38f);
    public static readonly Color PickupFloaterColor = new Color(1f, 0.9f, 0.45f); // warm gold: the bar's green vanished on grass and pale ground
    public static readonly Color FellBarColor = new Color(0.74f, 0.52f, 0.26f);
    public static readonly Color ResultCompletedColor = new Color(0.28f, 0.84f, 0.46f);
    public static readonly Color ResultPartialColor = new Color(0.94f, 0.76f, 0.22f);
    public static readonly Color ResultFailedColor = new Color(0.88f, 0.28f, 0.26f);
    public const float ResultPanelWidth = 440f;
    public const float ResultPanelPadding = 22f;
    public const float ResultLineGap = 6f;

    // Ground chunks, margin, banks and water
    public const int ChunkSize = 20;
    public const int GroundTexelsPerCell = 4;
    public const float GroundMarginMetres = 64f;
    public const float GroundSmoothness = 0.08f;
    // River bed, water level and current: RiverWater.
    public const float WaterShoreOverlap = 0.5f;
    public const float WaterSmoothness = 0.90f;
    public const float NoiseFreqCoarse = 0.09f;
    public const float NoiseFreqFine = 0.28f;
    public const float FurrowFreq = 6.2f;
    public const float FurrowContrast = 0.11f;
    public const float GroundBlendRadius = 0.38f;

    public static readonly Color GrassColorA = new Color(0.30f, 0.50f, 0.20f);
    public static readonly Color GrassColorB = new Color(0.41f, 0.57f, 0.24f);
    public static readonly Color TallGrassGroundColorA = new Color(0.24f, 0.45f, 0.16f);
    public static readonly Color TallGrassGroundColorB = new Color(0.36f, 0.54f, 0.19f);
    public static readonly Color CliffGroundColorA = new Color(0.38f, 0.35f, 0.31f);
    public static readonly Color CliffGroundColorB = new Color(0.27f, 0.25f, 0.22f);
    public static readonly Color TallGrassBladeColorA = new Color(0.28f, 0.50f, 0.18f);
    public static readonly Color TallGrassBladeColorB = new Color(0.42f, 0.58f, 0.21f);
    public const int TallGrassTuftsPerCell = 6;
    public const float TallGrassMinHeight = 0.68f;
    public const float TallGrassMaxHeight = 0.98f;
    public const float TallGrassBladeHalfWidth = 0.11f;
    public const float TallGrassTipLean = 0.16f;
    public const float TallGrassBaseSink = 0.06f;
    public const float CliffFaceSink = 0.90f;
    public const float CliffRimMinHeight = 0.32f;
    public const float CliffRimMaxHeight = 0.62f;
    public const float CliffMinBankHeight = 1.25f;
    public const float CliffRockRadius = 0.58f;
    public const float CliffSlabWidth = 0.86f;
    public const float CliffSlabDepth = 0.68f;
    public const float ReliefTrunkExtraSink = 0.24f;
    public const float ReliefPropSink = 0.12f;
    public static readonly Color ThicketColorA = new Color(0.15f, 0.25f, 0.12f);
    public static readonly Color ThicketColorB = new Color(0.22f, 0.33f, 0.16f);
    public static readonly Color WoodsColorA = new Color(0.23f, 0.33f, 0.15f);
    public static readonly Color WoodsColorB = new Color(0.33f, 0.38f, 0.19f);
    public static readonly Color PathColorA = new Color(0.55f, 0.45f, 0.32f);
    public static readonly Color PathColorB = new Color(0.47f, 0.38f, 0.26f);
    public static readonly Color TrailColorA = new Color(0.56f, 0.50f, 0.34f);
    public static readonly Color TrailColorB = new Color(0.46f, 0.44f, 0.28f);
    public static readonly Color FieldColorA = new Color(0.39f, 0.28f, 0.17f);
    public static readonly Color FieldColorB = new Color(0.30f, 0.21f, 0.13f);
    public static readonly Color ShallowBedColor = new Color(0.44f, 0.41f, 0.31f);
    public static readonly Color DeepBedColor = new Color(0.18f, 0.21f, 0.18f);
    public static readonly Color BuildingGroundColor = new Color(0.44f, 0.38f, 0.30f);
    // Water over a shallow bed (clear: the stones show) and over the deep channel (dark green, almost solid).
    public static readonly Color ShallowWaterColor = new Color(0.32f, 0.47f, 0.40f, 0.32f);
    public static readonly Color DeepWaterColor = new Color(0.05f, 0.15f, 0.17f, 0.94f);

    // Bridge, fence and farm house
    public const float BridgeDeckY = 0.06f;
    public const float BridgePlankThickness = 0.08f;
    public const int BridgePlanksPerCell = 4;
    public const float BridgeRailPostHeight = 0.95f;
    public const float BridgeRailLowY = 0.46f;
    public const float BridgeRailHighY = 0.86f;
    public const float BridgeRailWidth = 0.09f;
    public const float BridgeStringerY = -0.06f;

    public const float FencePostWidth = 0.16f;
    public const float FencePostHeight = 1.05f;
    public const float FenceRailLowY = 0.42f;
    public const float FenceRailHighY = 0.82f;
    public const float FenceRailHeight = 0.09f;
    public const float FenceRailThick = 0.07f;

    public const float MinBuildingFootprint = 0.40f;
    public const float HousePlinthHeight = 0.30f;
    public const float HouseWallHeight = 2.55f;
    public const float CottageWallHeight = 2.25f;
    public const float ManorWallHeight = 4.60f;
    public const int ManorHouseMinSpan = 10;
    public const float HouseRoofPitchDeg = 36f;
    public const float HouseRoofOverhang = 0.35f;
    public const float HouseRoofThickness = 0.14f;
    public const float HouseInset = 0.30f;
    public const float HousePlinthPad = 0.14f;
    public const float HouseDoorWidth = 1.02f;
    public const float HouseDoorHeight = 2.00f;
    public const float ManorDoorWidth = 1.50f;
    public const float ManorDoorHeight = 2.25f;
    public const float HouseWindowWidth = 0.72f;
    public const float HouseWindowHeight = 0.82f;
    public const float HouseWindowRowY = 1.35f;
    public const float ManorUpperWindowOffsetY = 1.15f;
    public const float HouseWindowSpacing = 2.60f;
    public const float HouseStudSpacing = 2.50f;
    public const float HouseDoorClearance = 1.15f;
    public const float ManorUpperFloorRatio = 0.50f;

    public const float BarnInset = 0.24f;
    public const float BarnWallHeight = 3.55f;
    public const float BarnRoofPitchDeg = 40f;
    public const float BarnRoofOverhang = 0.45f;
    public const float BarnDoorMaxWidth = 3.00f;
    public const float BarnDoorWidthRatio = 0.42f;
    public const float BarnDoorHeight = 2.80f;

    public const float StableInset = 0.20f;
    public const float StableBaseHeight = 0.14f;
    public const float StableBackWallHeight = 2.00f;
    public const float StableFrontHeight = 2.65f;
    public const float StableWallThick = 0.22f;
    public const float StablePostSpacing = 2.20f;
    public const float StablePostSize = 0.18f;
    public const float StableStallRailY = 0.95f;
    public const float StableRoofOverhang = 0.30f;

    public const int MillSides = 10;
    public const float MillInset = 0.16f;
    public const float MillPlinthHeight = 0.42f;
    public const float MillStoneTierHeight = 2.85f;
    public const float MillPlasterTierHeight = 4.10f;
    public const float MillBaseRadiusRatio = 0.94f;
    public const float MillMidRadiusRatio = 0.78f;
    public const float MillTopRadiusRatio = 0.62f;
    public const float MillRoofHeight = 2.75f;
    public const float MillRoofOverhang = 0.45f;
    public const float MillAxleY = 6.10f;
    public const float MillAxleStickOut = 0.60f;
    public const float MillSailLength = 3.70f;
    public const float MillSailWidth = 0.78f;
    public const float MillSailStartAngleDeg = 45f;
    public const float MillSailStepAngleDeg = 90f;
    public const int MillSailSlats = 5;
    public const int MillSailCount = 4;

    public const int WellRingSegments = 8;
    public const float WellInset = 0.10f;
    public const float WellApronHeight = 0.12f;
    public const float WellOuterRadiusRatio = 0.42f;
    public const float WellInnerRadiusRatio = 0.27f;
    public const float WellRimHeight = 0.95f;
    public const float WellWaterY = 0.42f;
    public const float WellPostHeight = 2.15f;
    public const float WellPostSize = 0.14f;
    public const float WellWindlassY = 1.48f;
    public const float WellRoofPitchDeg = 34f;
    public const float WellRoofOverhang = 0.22f;

    public const float ShedInset = 0.22f;
    public const float ShedPlinthHeight = 0.18f;
    public const float ShedBackHeight = 2.00f;
    public const float ShedFrontHeight = 2.48f;
    public const float ShedDoorWidth = 0.92f;
    public const float ShedDoorHeight = 1.82f;
    public const float ShedRoofOverhang = 0.26f;

    public const float WallInset = 0.08f;
    public const float WallMinHeight = 1.05f;
    public const float WallMaxHeight = 2.35f;
    public const float CharredWallMinHeight = 0.90f;
    public const float CharredWallMaxHeight = 2.15f;
    public const float WallCourseHeight = 0.68f;
    public const float WallMinCourseHeight = 0.14f;
    public const float WallCourseShrink = 0.04f;
    public const float WallMinBlockSpan = 0.45f;
    public const float WallJitterXZ = 0.05f;
    public const float CharredTimberChance = 0.62f;
    public const float StandingStoneMinHeight = 2.35f;
    public const float StandingStoneMaxHeight = 3.75f;
    public const float StandingStoneBaseFill = 0.86f;
    public const float StandingStoneTopTaper = 0.62f;
    public const float StandingStoneCollarHeight = 0.20f;
    public const float StandingStoneCollarBottomRatio = 1.12f;
    public const float StandingStoneCollarTopRatio = 1.02f;
    public const int StandingStoneSides = 6;

    public static readonly Color CharredStoneColor = new Color(0.36f, 0.34f, 0.32f);
    public static readonly Color CharredWoodColor = new Color(0.24f, 0.20f, 0.17f);
    public static readonly Color WellWaterColor = new Color(0.10f, 0.26f, 0.38f);

    // Burnt farm ruins: thin continuous sooty plaster walls, low stone base, timber framing, rafters, rubble and ash
    public static readonly Color CharredPlasterColor = new Color(0.34f, 0.30f, 0.27f);
    public static readonly Color CharredStoneBaseColor = new Color(0.55f, 0.52f, 0.48f);
    public static readonly Color CharredAshColorA = new Color(0.23f, 0.22f, 0.20f);
    public static readonly Color CharredAshColorB = new Color(0.35f, 0.32f, 0.29f);
    public const float CharredPlasterSmoothness = 0.06f;
    public const float CharredStoneBaseSmoothness = 0.08f;

    public const float CharredAshNoiseFreqCoarse = 0.32f;
    public const float CharredAshNoiseFreqFine = 0.85f;
    public const float CharredAshCoarseWeight = 0.60f;
    public const float CharredAshInnerMin = 0.68f;
    public const float CharredAshInnerMax = 0.90f;
    public const float CharredAshOuterBleedCells = 0.65f;
    public const float CharredAshEdgeMin = 0.32f;
    public const float CharredAshEdgeMax = 0.62f;

    public const int CharredClusterMaxAxisGap = 4;
    public const int CharredClusterMaxManhattanGap = 5;
    public const int CharredMinFootprintSpan = 3;
    public const int CharredMinRoofSpan = 5;

    public const float CharredWallThickness = 0.34f;
    public const float CharredStoneBaseThickness = 0.42f;
    public const float CharredStoneBaseHeight = 0.44f;
    public const float CharredStoneBaseJitter = 0.06f;
    public const float CharredMinStoneBaseHeight = 0.18f;
    public const float CharredMinPlasterLip = 0.08f;
    public const float CharredWallBottomSink = 0.06f;
    public const float CharredWallGapMargin = 0.10f;
    public const float CharredCornerReturnMargin = 0.06f;
    public const float CharredMinStripLength = 0.05f;
    public const int CharredWallSubSegsPerCell = 3;
    public const float CharredWallKneeHeight = 0.58f;
    public const float CharredHouseFullHeight = 2.45f;
    public const float CharredBarnFullHeight = 2.80f;
    public const float CharredCornerHeightDecay = 0.42f;
    public const float CharredWallWaveFreq = 0.35f;
    public const float CharredWallCornerWeight = 0.78f;
    public const float CharredWallWaveWeight = 0.34f;
    public const float CharredWallWaveBias = 0.10f;
    public const float CharredCornerMinRatio = 0.88f;
    public const float CharredGableCornerMinRatio = 0.95f;
    public const float CharredCornerProximityRadius = 0.65f;
    public const float CharredEndCrumbleSpan = 1.15f;
    public const float CharredEndMinHeightRatio = 0.24f;
    public const float CharredWallJaggedAmp = 0.14f;
    public const float CharredCornerJaggedScale = 0.30f;
    public const float CharredCornerReturnEndRatio = 0.66f;
    public const float CharredWallUvTile = 0.55f;
    public const float CharredStoneUvTile = 0.65f;
    public const float CharredWoodUvTile = 0.80f;
    public const float CharredNoiseOffsetSpan = 500f;

    public const float CharredCornerPostSize = 0.38f;
    public const float CharredCornerPostMinOvershoot = 0.16f;
    public const float CharredCornerPostMaxOvershoot = 0.36f;
    public const float CharredGablePostOvershoot = 0.14f;
    public const float CharredCornerLeanChance = 0.28f;
    public const float CharredCornerLeanMaxDeg = 5.5f;
    public const float CharredEndPostWidth = 0.22f;
    public const float CharredEndPostDepth = 0.36f;
    public const float CharredLeaningPostSize = 0.22f;
    public const float CharredEndPostInset = 0.22f;
    public const float CharredEndPostMinOvershoot = 0.22f;
    public const float CharredEndPostMaxOvershoot = 0.62f;
    public const float CharredEndPostLeanChance = 0.55f;
    public const float CharredPostLeanMinDeg = 7f;
    public const float CharredPostLeanMaxDeg = 15f;
    public const int CharredStudMinRunCells = 4;
    public const float CharredStudWidth = 0.18f;
    public const float CharredStudDepth = 0.38f;
    public const float CharredStudOvershoot = 0.22f;
    public const float CharredTopBeamWidth = 0.16f;
    public const float CharredTopBeamHeight = 0.18f;
    public const float CharredWallPlateMinHeight = 1.75f;
    public const float CharredWallPlateSpanCells = 2.15f;
    public const float CharredWallPlateChance = 0.72f;
    public const float CharredWallPlateDrop = 0.10f;
    public const float CharredOverheadBeamMinY = 2.15f;
    public const float CharredOverheadBeamMinSpan = 2.20f;
    public const float CharredOverheadBeamMaxSpan = 7.40f;
    public const int CharredMaxOverheadBeams = 2;
    public const float CharredOverheadBeamSag = 0.12f;

    public const float CharredRoofPitchDeg = 36f;
    public const int CharredRafterMinCount = 2;
    public const int CharredRafterMaxCount = 3;
    public const float CharredRafterBaySpacing = 1.25f;
    public const float CharredRafterWidth = 0.14f;
    public const float CharredRafterDepth = 0.16f;
    public const float CharredRafterOverhang = 0.28f;
    public const float CharredRafterBrokenMinRatio = 0.70f;
    public const float CharredRafterBrokenMaxRatio = 0.90f;
    public const float CharredCollarTieRatio = 0.46f;
    public const float CharredRidgeBeamSize = 0.16f;
    public const float CharredRidgeOverhang = 0.22f;
    public const float CharredRidgeMinStub = 0.45f;
    public const float CharredRidgeMaxStub = 0.85f;
    public const float CharredPurlinSize = 0.09f;
    public const float CharredPurlinSlopeRatio = 0.52f;
    public const float CharredPurlinMinStub = 0.25f;
    public const float CharredPurlinMaxStub = 0.70f;

    public const float CharredInteriorMarginCells = 0.82f;
    public const float CharredFallenBeamCenterMarginCells = 1.25f;
    public const int CharredFallenBeamMinCount = 4;
    public const int CharredFallenBeamMaxCount = 7;
    public const float CharredFallenBeamMinLen = 1.35f;
    public const float CharredFallenBeamMaxLen = 2.55f;
    public const float CharredFallenBeamThickness = 0.12f;
    public const float CharredFallenBeamHeight = 0.11f;
    public const float CharredFallenBeamMaxTiltDeg = 3.5f;
    public const int CharredRubbleMinCount = 12;
    public const int CharredRubbleMaxCount = 20;
    public const float CharredRubbleMinSize = 0.24f;
    public const float CharredRubbleMaxSize = 0.56f;
    public const float CharredRubbleMinHeight = 0.07f;
    public const float CharredRubbleMaxHeight = 0.15f;
    public const float CharredRubbleMaxTiltDeg = 7f;
    public const float CharredRubbleSink = 0.02f;
    public const float CharredRubbleWoodChance = 0.22f;
    public const float CharredRubbleStoneChance = 0.52f;
    public const float CharredRubbleWallBandOffsetMin = 0.45f;
    public const float CharredRubbleWallBandOffsetMax = 1.05f;
    public const float CharredRubbleWallBandChance = 0.55f;

    public const float CharredAshFineOffsetScaleX = 1.3f;
    public const float CharredAshFineOffsetScaleZ = 1.9f;
    public const int CharredNoiseSaltX = 197;
    public const int CharredNoiseSaltZ = 313;
    public const int CharredGableCornerScoreWeight = 100;
    public const int CharredGableEdgeScoreWeight = 10;
    public const int CharredGableAdjacentCheckCells = 3;
    public const float CharredNoEndDistance = 100f;
    public const float CharredLeanInwardWeight = 0.75f;
    public const float CharredLeanBackWeight = 0.65f;
    public const float CharredWallPlateTiltDrop = 0.08f;
    public const int CharredWallPlateMinRunCells = 3;
    public const float CharredOverheadAxisTolerance = 0.35f;
    public const float CharredCollarCrossMinHeight = 0.10f;
    public const float CharredRibbonMinSliceHeight = 0.01f;
    public const float CharredBeamMinLength = 0.02f;
    public const float CharredBeamUpDotLimit = 0.95f;
    public const float CharredRafterEndTrim = 0.16f;
    public const float CharredRubbleWoodDepthScale = 0.38f;
    public const float CharredRubbleWoodLenScale = 1.65f;
    public const float CharredFullCircleDeg = 360f;
    public const float CharredHalfCircleDeg = 180f;
    public const int CharredLargeFootprintArea = 65;

    // Trees, pines, bushes, rocks and undergrowth (crowns kept <= 100 triangles each)
    public const int TrunkSides = 6;
    public const float TreeBaseRadius = 0.36f;
    public const float TreeMidRadius = 0.24f;
    public const float TreeTopRadius = 0.17f;
    public const float TreeTrunkHeight = 3.2f;
    public const float PineBaseRadius = 0.33f;
    public const float PineMidRadius = 0.22f;
    public const float PineTopRadius = 0.14f;
    public const float PineTrunkHeight = 3.2f;
    public const float OuterTreeBandMetres = 21f;
    public const int OuterTreeSpacingCells = 3;
    public const float PineConeBaseY = 2.4f; // above eye height, so skirts do not wall off the view
    public const float PineTierStepY = 1.15f;
    public const float PineTierHeight = 1.85f;
    public const float PineBaseConeRadius = 1.35f;
    public const float BushRadius = 0.56f;
    public const float BushHeight = 0.95f;
    public const float RockRadius = 0.52f;
    public const float RockHeight = 0.72f;
    public const float UndergrowthRadius = 0.54f;
    public const float UndergrowthHeight = 0.78f;

    public static readonly Color TrunkColor = new Color(0.52f, 0.36f, 0.22f);
    public static readonly Color PineTrunkColor = new Color(0.47f, 0.31f, 0.20f);
    public static readonly Color TreeLeafColorA = new Color(0.24f, 0.49f, 0.18f);
    public static readonly Color TreeLeafColorB = new Color(0.18f, 0.41f, 0.16f);
    public static readonly Color TreeLeafColorC = new Color(0.31f, 0.52f, 0.20f);
    public static readonly Color PineLeafColorA = new Color(0.12f, 0.31f, 0.15f);
    public static readonly Color PineLeafColorB = new Color(0.16f, 0.36f, 0.18f);
    public static readonly Color BushColorA = new Color(0.17f, 0.38f, 0.15f);
    public static readonly Color BushColorB = new Color(0.23f, 0.43f, 0.17f);
    public static readonly Color UndergrowthColor = new Color(0.14f, 0.29f, 0.12f);
    public static readonly Color RockColorA = new Color(0.46f, 0.44f, 0.41f);
    public static readonly Color RockColorB = new Color(0.38f, 0.37f, 0.35f);

    // Pickup markers
    public static readonly Color HerbStemColor = new Color(0.22f, 0.62f, 0.24f);
    public static readonly Color ReedColor = new Color(0.32f, 0.45f, 0.2f);
    public static readonly Color CattailColor = new Color(0.32f, 0.2f, 0.11f);
    public static readonly Color HerbFlowerColor = new Color(0.94f, 0.84f, 0.30f);
    public static readonly Color CutWoodEndColor = new Color(0.76f, 0.60f, 0.38f);
    public static readonly Color GoldenCarpColor = new Color(0.98f, 0.78f, 0.18f);
    public static readonly Color SackClothColor = new Color(0.74f, 0.62f, 0.42f);
    public static readonly Color BundleClothColor = new Color(0.56f, 0.36f, 0.24f);
    public static readonly Color ParcelPaperColor = new Color(0.92f, 0.86f, 0.70f);
    public static readonly Color WaxSealColor = new Color(0.74f, 0.14f, 0.12f);

    // Enemy stronghold lair palette and lighting constants
    public static readonly Color TentClothColorA = new Color(0.68f, 0.58f, 0.40f);
    public static readonly Color TentClothColorB = new Color(0.52f, 0.48f, 0.34f);
    public static readonly Color HideClothColor = new Color(0.46f, 0.34f, 0.22f);
    public static readonly Color BoneColor = new Color(0.84f, 0.80f, 0.70f);
    public static readonly Color DenBeddingColor = new Color(0.82f, 0.72f, 0.36f); // trodden dry grass: light, or it reads as a stain in the dark
    public static readonly Color CaveDarkColor = new Color(0.012f, 0.012f, 0.015f);
    public static readonly Color EmberColor = new Color(0.88f, 0.30f, 0.06f);
    public static readonly Color EmberEmissionColor = new Color(0.95f, 0.32f, 0.05f);
    public static readonly Color FlameColor = new Color(1.00f, 0.68f, 0.14f);
    public static readonly Color FlameEmissionColor = new Color(1.00f, 0.58f, 0.10f);
    public static readonly Color CampfireLightColor = new Color(1.00f, 0.66f, 0.28f);
    public static readonly Color GraveEarthColor = new Color(0.32f, 0.25f, 0.17f);

    public const float CampfireLightHeight = 0.85f;
    public const float CampfireLightRange = 8.5f;
    public const float CampfireLightIntensity = 1.75f;
    public const float BonfireLightHeight = 1.25f;
    public const float BonfireLightRange = 11.5f;
    public const float BonfireLightIntensity = 2.45f;

    // Stone fort (curtain walls, gate piers + broken arch, corner towers, collapsed towers, ruined keep, rubble)
    public const float FortWallInset = 0.04f;
    public const float FortWallPlinthHeight = 0.45f;
    public const float FortWallMinHeight = 2.40f;
    public const float FortWallMaxHeight = 3.10f;
    public const float FortWallEndDropRatio = 0.55f;
    public const float FortWallMerlonWidth = 0.52f;
    public const float FortWallMerlonHeight = 0.55f;
    public const float FortWallMerlonDepth = 0.42f;
    public const float FortWallMerlonChance = 0.62f;
    public const float FortWallUvTile = 0.55f;

    public const int FortGatePierMinSpan = 2;
    public const int FortGateMaxArchGapCells = 6;
    public const float FortGatePierInset = 0.06f;
    public const float FortGatePierPlinthHeight = 0.70f;
    public const float FortGatePierPlinthPad = 0.24f;
    public const float FortGatePierMinHeight = 4.55f;
    public const float FortGatePierMaxHeight = 5.15f;
    public const float FortGatePierBeltRatio = 0.58f;
    public const float FortGatePierBeltHeight = 0.20f;
    public const float FortGatePierBeltPad = 0.14f;
    public const float FortGatePierMerlonSize = 0.48f;
    public const float FortGatePierMerlonHeight = 0.56f;
    public const float FortGateImpostY = 3.02f;
    public const float FortGateImpostHeight = 0.26f;
    public const float FortGateImpostOverhang = 0.28f;
    public const float FortGateArchSpringY = 3.15f;
    public const float FortGateArchRise = 1.42f;
    public const float FortGateArchThick = 0.52f;
    public const float FortGateArchDepth = 0.96f;
    public const int FortGateArchSegments = 9;
    public const int FortGateArchBrokenIndex = 5;
    public const float FortGateSpandrelDepth = 0.74f;
    public const float FortGateSpandrelWidthRatio = 0.34f;
    public const float FortGateSpandrelMaxWidth = 0.68f;
    public const float FortGateSpandrelHeightRatio = 0.44f;
    public const float FortGateSpandrelCenterYRatio = 1.04f;
    public const float FortGateSpandrelRightHeightScale = 0.88f;

    public const float FortTowerInset = 0.08f;
    public const float FortTowerPlinthHeight = 0.85f;
    public const float FortTowerPlinthLowerRatio = 0.58f;
    public const float FortTowerPlinthPadLower = 0.36f;
    public const float FortTowerPlinthPadUpper = 0.18f;
    public const float FortTowerMinHeight = 5.80f;
    public const float FortTowerMaxHeight = 6.70f;
    public const float FortTowerWallThick = 0.58f;
    public const float FortTowerBeltYRatio = 0.52f;
    public const float FortTowerBeltHeight = 0.22f;
    public const float FortTowerBeltPad = 0.16f;
    public const float FortTowerCorbelHeight = 0.24f;
    public const float FortTowerCorbelPad = 0.18f;
    public const float FortTowerBrokenSideDrop = 1.55f;
    public const float FortTowerMinParapetH = 0.30f;
    public const float FortTowerMerlonSize = 0.60f;
    public const float FortTowerMerlonHeight = 0.72f;
    public const float FortTowerMerlonSkipChance = 0.28f;
    public const float FortTowerSlitWidth = 0.22f;
    public const float FortTowerSlitHeight = 1.15f;
    public const float FortTowerSlitFramePad = 0.10f;
    public const float FortTowerLowerSlitYRatio = 0.30f;
    public const float FortTowerUpperSlitYRatio = 0.74f;

    public const float CollapsedTowerPlinthHeight = 0.60f;
    public const float CollapsedTowerMinWallH = 0.55f;
    public const float CollapsedTowerMaxWallH = 1.55f;
    public const int CollapsedTowerRubblePieces = 14;
    public const float CollapsedTowerHeapCenterH = 1.22f;
    public const float CollapsedTowerRubbleInset = 0.22f;

    public const float RuinedKeepInset = 0.12f;
    public const float RuinedKeepPlinthHeight = 0.75f;
    public const float RuinedKeepMinHeight = 8.40f;
    public const float RuinedKeepMaxHeight = 9.40f;
    public const float RuinedKeepSolidRatio = 0.74f;
    public const float RuinedKeepBeltRatio = 0.48f;
    public const float RuinedKeepBeltHeight = 0.24f;
    public const float RuinedKeepWallThick = 0.66f;
    public const float RuinedKeepDoorWidth = 1.60f;
    public const float RuinedKeepDoorHeight = 2.45f;
    public const float RuinedKeepButtressSize = 0.68f;
    public const float RuinedKeepBeamWidth = 0.24f;

    public const int RubbleMinPieces = 4;
    public const int RubbleMaxPieces = 6;
    public const float RubbleSpreadRadius = 0.36f;
    public const float RubbleMinSize = 0.18f;
    public const float RubbleMaxSize = 0.38f;
    public const float RubbleMinHeight = 0.08f;
    public const float RubbleMaxHeight = 0.24f;
    public const float RubbleMaxTiltDeg = 18f;

    // Bandit camp (palisade, tents, lookout, crate stacks, campfire)
    public const int PalisadeLogsPerCell = 3;
    public const float PalisadeLogRadius = 0.155f;
    public const float PalisadeMinHeight = 2.25f;
    public const float PalisadeMaxHeight = 2.75f;
    public const float PalisadeTipHeight = 0.36f;
    public const int PalisadeLogSides = 6;
    public const float PalisadeRailLowY = 0.85f;
    public const float PalisadeRailHighY = 1.80f;
    public const float PalisadeRailThick = 0.13f;

    public const float TentInset = 0.18f;
    public const float TentRidgeHeight = 1.95f;
    public const float TentEaveHeight = 0.22f;
    public const float TentClothThick = 0.09f;
    public const float TentPoleSize = 0.12f;
    public const float TentDoorWidthRatio = 0.38f;
    public const float TentDoorHeightRatio = 0.72f;
    public const float TentDoorEdgeMargin = 0.08f, TentDoorDepth = 0.03f; // metres under the gable slope; thin plate hugging the gable

    public const float LookoutInset = 0.20f;
    public const float LookoutDeckY = 2.55f;
    public const float LookoutDeckThick = 0.16f;
    public const float LookoutPostHeight = 3.85f;
    public const float LookoutPostSize = 0.22f;
    public const float LookoutRailHeight = 0.92f;
    public const float LookoutRailThick = 0.10f;
    public const int LookoutLadderRungs = 6;
    public const float LookoutLadderWidth = 0.58f;

    public const float CrateInset = 0.18f;
    public const float CrateBaseSize = 0.78f;
    public const float CrateSmallSize = 0.56f;
    public const float CrateTrimThick = 0.06f;
    public const float BarrelRadius = 0.28f;
    public const float BarrelHeight = 0.76f;
    public const int BarrelSides = 8;

    public const int CampfireStones = 8;
    public const float CampfireRingRadius = 0.38f;
    public const float CampfireStoneRadius = 0.10f;
    public const float CampfireLogLength = 0.62f;
    public const float CampfireLogWidth = 0.10f;
    public const float CampfireFlameRadius = 0.18f;
    public const float CampfireFlameHeight = 0.56f;
    public const float BonfireScaleMultiplier = 1.38f;
    public const float BonfireFlameHeight = 0.92f;

    // Goblin camp (crooked huts, spiked stakes, bone totems)
    public const float GoblinHutInset = 0.18f;
    public const float GoblinHutHeight = 2.25f;
    public const float GoblinHutPoleRadius = 0.08f;
    public const int GoblinHutSides = 7;
    public const float GoblinHutConeHeightRatio = 0.92f;
    public const float GoblinHutSkirtHeightRatio = 0.48f;
    public const float GoblinHutSkirtBaseRatio = 1.03f;
    public const float GoblinHutSkirtTopRatio = 0.62f;
    public const float GoblinHutDoorHeightRatio = 0.45f;
    public const float GoblinHutDoorHeight = 1.08f;
    public const float GoblinHutDoorWidth = 0.80f;
    public const float GoblinHutDoorDepth = 0.18f;
    public const float GoblinHutDoorFlushOut = 0.025f;

    public const int SpikedStakesCount = 4;
    public const float SpikedStakeRadius = 0.065f;
    public const float SpikedStakeMinLen = 0.75f;
    public const float SpikedStakeMaxLen = 1.05f;
    public const float SpikedStakeLeanDeg = 34f;
    public const float SpikedStakeTipHeight = 0.22f;

    public const float BoneTotemHeight = 2.25f;
    public const float BoneTotemPoleThick = 0.11f;
    public const float BoneTotemCrossY = 1.65f;
    public const float BoneTotemCrossSpan = 0.82f;
    public const float BoneTotemSkullRadius = 0.16f;

    // Beast den (cave outcrop, boulders, bones)
    public const float CaveOutcropInset = 0.08f;
    public const float CaveOutcropHeight = 3.80f;
    // Wolf den mound and burrow (metres; the burrow's floor is the hollow's 3 x 3 cells).
    public const float WolfDenBurrowHeight = 2.3f;     // crown of the burrow over the highest floor cell
    public const float WolfDenBurrowSideRoom = 0.1f;   // the burrow wall stands this far past the hollow's side cells
    public const float WolfDenBurrowSquareness = 3.5f; // superellipse power: rounded, yet 2 m of headroom where the player can stand
    public const float WolfDenBurrowLumps = 0.1f;      // walls bulge up to 10 % outwards, never in
    public const float WolfDenMoundHeight = 4.6f;       // the knoll round the mouth, over the hollow's floor
    public const float WolfDenKnollHalfWidth = 5.7f;    // the knoll stands out of the ridge this far either side of the mouth
    public const float WolfDenMoundRoundness = 3.2f;    // steep flanks, broad top
    public const float WolfDenRidgeCap = 1.2f;          // the ridge's rock stands this far over the hill behind it (meadows)
    public const float WolfDenRidgeDive = 2f;           // over this many metres round each end the ridge sinks into the ground
    public const float WolfDenMoundLumps = 0.16f;
    public const float WolfDenMoundCrestZ = -0.8f;      // where the crags sit on top, from the footprint's centre towards the mouth
    public const float WolfDenMoundTail = 2.5f;         // past the back wall the rock slopes into the ground (or the meadow hill) over this
    public const float WolfDenMouthReach = 0.3f;        // the face stands this far out over the apron
    public const float WolfDenFaceLean = 1.6f;          // the face's top edge sits this far back from its foot: a slope, not a wall
    public const float WolfDenFootSink = 0.4f;
    public const int WolfDenRootCount = 7;
    public const float WolfDenRootMaxDrop = 0.45f;     // longest root over the mouth
    public const float WolfDenRootLowestTip = 1.85f;   // root tips stay above head height
    public const int WolfDenInnerRoots = 3;            // roots through the hollow's ceiling
    public const int WolfDenStrawStrands = 60;         // dry grass stalks over and round the sleeping nest
    public const int WolfDenGnawedBones = 5;           // bones by the hollow's walls
    public const int WolfDenWallPebbles = 9;           // stones along the foot of the walls
    public const float CaveMouthWidthRatio = 0.44f;
    public const float CaveMouthHeight = 2.25f;
    public const float CaveMouthDepthRatio = 0.42f;
    public const float BoulderInset = 0.08f;
    public const float BoulderMinHeight = 1.25f;
    public const float BoulderMaxHeight = 2.15f;
    public const int BonesScatterCount = 5;
    public const float BoneMinLen = 0.26f;
    public const float BoneMaxLen = 0.46f;
    public const float BoneThick = 0.045f;

    // Old crypt (mausoleum, broken columns, graves, altar)
    public const float MausoleumInset = 0.14f;
    public const float MausoleumPlinthHeight = 0.36f;
    public const float MausoleumWallHeight = 2.85f;
    public const float MausoleumRoofPitchDeg = 28f;
    public const float MausoleumDoorWidth = 1.28f;
    public const float MausoleumDoorHeight = 2.10f;
    public const float MausoleumPilasterWidth = 0.28f;

    public const float BrokenColumnMinHeight = 1.15f;
    public const float BrokenColumnMaxHeight = 2.75f;
    public const float BrokenColumnPlinthHeight = 0.26f;
    public const float BrokenColumnRadius = 0.30f;
    public const int BrokenColumnSides = 8;

    public const float GraveMoundWidth = 0.56f;
    public const float GraveMoundLength = 0.86f;
    public const float GraveMoundHeight = 0.14f;
    public const float GraveStoneWidth = 0.44f;
    public const float GraveStoneMinHeight = 0.64f;
    public const float GraveStoneMaxHeight = 0.92f;
    public const float GraveStoneThick = 0.11f;

    public const float AltarInset = 0.12f;
    public const float AltarDaisHeight = 0.22f;
    public const float AltarLegHeight = 0.72f;
    public const float AltarSlabHeight = 0.18f;

    // Clearing points of interest (log cabin, woodcutter yard, charcoal burner, wayside shrine, wrecked wagon, watchtower)
    public const int PoiLogSides = 6;
    public const float PoiUvWood = 0.70f;
    public const float PoiUvStone = 0.55f;

    public const float LogCabinInset = 0.24f;
    public const float LogCabinPlinthHeight = 0.26f;
    public const float LogCabinLogRadius = 0.155f;
    public const int LogCabinLogCourses = 7;
    public const float LogCabinCornerOverhang = 0.22f;
    public const float LogCabinRoofPitchDeg = 35f;
    public const float LogCabinRoofOverhang = 0.36f;
    public const float LogCabinDoorWidth = 0.94f;
    public const float LogCabinDoorHeight = 1.82f;
    public const float LogCabinWindowSize = 0.64f;
    public const float LogCabinChimneySize = 0.54f;

    public const float DryingRackInset = 0.14f;
    public const float DryingRackHeight = 1.92f;
    public const float DryingRackPostRadius = 0.065f;
    public const float DryingRackLowRailY = 0.38f;
    public const float DryingRackHideThick = 0.05f;
    public const float DryingRackBraceSpan = 0.36f;

    public const float WoodpileInset = 0.12f;
    public const float WoodpileHeight = 1.22f;
    public const float WoodpileStakeHeight = 1.38f;
    public const float WoodpileStakeRadius = 0.055f;
    public const float WoodpileLogRadius = 0.115f;
    public const float WoodpileCoverThick = 0.08f;

    public const float WoodShedInset = 0.20f;
    public const float WoodShedPlinthHeight = 0.16f;
    public const float WoodShedBackHeight = 2.05f;
    public const float WoodShedFrontHeight = 2.68f;
    public const float WoodShedPostSize = 0.17f;
    public const float WoodShedDoorWidth = 1.08f;
    public const float WoodShedDoorHeight = 1.92f;
    public const float WoodShedRoofOverhang = 0.32f;

    public const float CharcoalMoundInset = 0.08f;
    public const float CharcoalMoundMinHeight = 1.68f;
    public const float CharcoalMoundMaxHeight = 2.08f;
    public const int CharcoalMoundSides = 8;
    public const int CharcoalMoundStakes = 10;
    public const float CharcoalMoundStakeHeight = 0.54f;
    public const float CharcoalMoundVentRadius = 0.22f;

    public const float LeanToInset = 0.18f;
    public const float LeanToBackHeight = 1.08f;
    public const float LeanToFrontHeight = 2.18f;
    public const float LeanToPostRadius = 0.08f;
    public const float LeanToRoofOverhang = 0.28f;
    public const float LeanToBenchHeight = 0.56f;

    public const float ShrineInset = 0.14f;
    public const float ShrineStepsDepthRatio = 0.34f;
    public const int ShrineStepCount = 3;
    public const float ShrineDaisHeight = 0.54f;
    public const float ShrineWallHeight = 2.10f;
    public const float ShrineWallThick = 0.28f;
    public const float ShrinePillarSize = 0.26f;
    public const float ShrineRoofPitchDeg = 32f;
    public const float ShrineRoofOverhang = 0.24f;
    public const float ShrineStatuePedestalH = 0.42f;
    public const float ShrineStatueBodyH = 0.92f;
    public const float ShrineStatueHeadR = 0.15f;

    public const float WagonInset = 0.14f;
    public const float WagonTiltDeg = 27f;
    public const float WagonBedHeight = 0.62f;
    public const float WagonSideHeight = 0.58f;
    public const float WagonHoopHeight = 1.12f;
    public const float WagonWheelRadius = 0.46f;
    public const int WagonWheelSpokes = 6;
    public const float WagonShaftLength = 1.05f;

    public const float WatchtowerInset = 0.18f;
    public const float WatchtowerFootingH = 0.44f;
    public const float WatchtowerFootingSize = 0.46f;
    public const float WatchtowerDeckY = 4.15f;
    public const float WatchtowerDeckThick = 0.18f;
    public const float WatchtowerPostHeight = 5.65f;
    public const float WatchtowerPostSize = 0.24f;
    public const float WatchtowerBraceThick = 0.11f;
    public const float WatchtowerRailHeight = 0.98f;
    public const float WatchtowerRailThick = 0.10f;
    public const float WatchtowerRoofPitchDeg = 32f;
    public const float WatchtowerRoofOverhang = 0.38f;
    public const float WatchtowerLadderWidth = 0.62f;
    public const float WatchtowerLadderFootOut = 0.58f;
    public const int WatchtowerLadderRungs = 10;

    public const float FelledTrunkMinLen = 1.02f;
    public const float FelledTrunkMaxLen = 1.32f;
    public const float FelledTrunkRadius = 0.155f;
    public const float StumpMinHeight = 0.38f;
    public const float StumpMaxHeight = 0.54f;
    public const float StumpBaseRadius = 0.31f;
    public const float StumpTopRadius = 0.24f;
    public const float ChoppingBlockHeight = 0.66f;
    public const float ChoppingBlockRadius = 0.30f;
    public const float AxeHandleLen = 0.64f;
    public const float AxeHandleThick = 0.048f;
    public const float AxeBladeLen = 0.22f;
    public const float AxeBladeHeight = 0.13f;
    public const float AxeBladeThick = 0.036f;

    public const int CharcoalSackCount = 3;
    public const float CharcoalSackRadius = 0.20f;
    public const float CharcoalSackHeight = 0.44f;

    public const int FlowerClusterCount = 6;
    public const float FlowerSpreadRadius = 0.34f;
    public const float FlowerStemHeight = 0.28f;
    public const float FlowerBudRadius = 0.075f;

    public const float BrokenWheelRadius = 0.44f;
    public const float BrokenWheelRimThick = 0.065f;
    public const int BrokenWheelSegments = 8;
    public const float CargoCrateSize = 0.56f;
    public const float CargoCrateTrim = 0.045f;
    public const float CargoBarrelRadius = 0.24f;
    public const float CargoBarrelHeight = 0.64f;
    public const float CargoBarrelHoopThick = 0.045f;

    // Scanned props (ScannedProps) in the forest and meadow. Sizes in metres; footprints stay inside the one-metre prop cells.
    public const float CoplanarOffset = 0.004f;           // lifts a trim or window face off the face it overlaps (z-fighting)
    public const float CargoCrateScannedLength = 0.88f;   // longest side of crates 01 and 02 (chests about twice as wide as tall)
    public const float CargoBarrelScannedHeight = 0.90f;  // wine barrel, upright or lying
    public const float CrateStackBaseLength = 0.88f;
    public const float CrateStackTopLength = 0.60f;
    public const float CrateStackTopYawDeg = 18f;
    public const float CrateStackBarrelHeight = 0.72f;
    public const float CrateStackBarrelOffsetX = -0.22f;
    public const float CrateStackSmallLength = 0.44f;
    public const float CrateStackSmallOffsetX = 0.22f;
    public const float CrateStackSmallOffsetZ = 0.10f;
    public const float CrateStackYawJitterDeg = 26f;
    public const float FirePitRingScale = 1.0f;           // multiplies the ring's outer diameter (2 * (ring + stone radius))
    public const float WellBucketHeight = 0.32f;
    public const float WellBucketGap = 0.20f;             // metres between the stone ring and the bucket
    public const float WellBucketEdgeMargin = 0.14f;      // keeps the bucket on the apron
    public const float AxeScannedLength = 0.66f;
    public const float AxeLeanDeg = 12f;
    public const float AxeLeanClearance = 0.04f;

    // Errand pickups made of scanned props.
    public const float PickupCrateLength = 0.70f;
    public const float PickupBarrelHeight = 0.75f;
    public const float PickupRelicLength = 0.60f;
    public const float PickupRelicGlowRange = 2.6f;
    public const float PickupRelicGlowIntensity = 0.45f;
    public const float PickupRelicGlowHeight = 0.85f; // well above the lid: closer it burns the chest white
    public const float PickupRelicRingRadius = 0.46f;
    public const float PickupRelicRingThick = 0.014f;
    public static readonly Color PickupRelicGlowColor = new Color(1.00f, 0.80f, 0.34f);
    public const float PickupBundleCrateOffsetX = -0.22f;
    public const float PickupBundleOffsetX = 0.40f;
    public const float PickupBundleSackScale = 0.68f;
    // A filled sack, radius and height: flat base, belly, tied neck and the loose mouth above the rope.
    public static readonly Vector2[] SackProfile =
    {
        new Vector2(0f, 0f), new Vector2(0.21f, 0.005f), new Vector2(0.27f, 0.09f), new Vector2(0.265f, 0.24f), new Vector2(0.22f, 0.37f),
        new Vector2(0.13f, 0.46f), new Vector2(0.07f, 0.51f), new Vector2(0.08f, 0.545f), new Vector2(0.14f, 0.63f), new Vector2(0.10f, 0.635f), new Vector2(0f, 0.57f),
    };
    public const float SackNeckRadius = 0.078f, SackNeckHeight = 0.52f;
    public const int SackSides = 14;
    public const float PickupRockSize = 0.52f;            // longest side of the two scanned rocks
    public const float PickupRockSmallSize = 0.32f;
    public const float PickupBasketHeight = 0.30f;
    public const int PickupHerbLeaves = 3;
    public const int PickupHerbFlowers = 4;
    public const float PickupHerbScale = 1.25f;
    public const float PickupHerbRingRadius = 0.30f;
    public const float PickupHerbBasketRise = 0.6f;       // share of the basket's height where the tuft inside it starts
    public const float PickupHerbBasketScale = 0.7f;
    public static readonly Color WoolColor = new Color(0.93f, 0.89f, 0.80f);
    public static readonly Color RopeColor = new Color(0.55f, 0.44f, 0.28f);
    public static readonly Color FlaxColor = new Color(0.82f, 0.72f, 0.46f);
    public const int FlaxStalks = 11;
    public const float FlaxStalkHeight = 0.74f;
    public const float FlaxStalkRadius = 0.016f;
    public const float FlaxLeanDeg = 9f;

    // Weathered scanned wood and iron of the forest palette (muted browns instead of the guild's saturated orange).
    public static readonly Color WeatheredPlankTint = new Color(0.64f, 0.55f, 0.45f);
    public static readonly Color WeatheredTimberTint = new Color(0.43f, 0.35f, 0.28f);
    public static readonly Color IronTint = new Color(0.36f, 0.36f, 0.38f);
    public const float IronMetallic = 0.5f;
    public const float IronSmoothness = 0.35f;
    public const float CliffRockBaseSink = 0.30f;         // scanned cliff bank: base below the lowest neighbouring ground
}

// Frees per-forest dynamically allocated meshes, textures and materials when the forest root is destroyed.
internal sealed class OwnedForestResources : MonoBehaviour
{
    public readonly List<Object> Assets = new List<Object>();

    void OnDestroy()
    {
        for (int i = 0; i < Assets.Count; i++)
            if (Assets[i]) Destroy(Assets[i]);
        Assets.Clear();
    }
}

// Manages per-chunk combined meshes for fellable standing trees (Tree and Pine props) so any single tree can be
// replaced by a stump by rebuilding only its 20x20 chunk without rebuilding the rest of the forest.
public sealed class ForestTreeVisuals
{
    sealed class Entry
    {
        public int PropIndex;
        public ForestProp Prop;
        public bool IsPine;
        public bool Felled;
        public bool ScannedStump; // its stump is an instance in the greenery field, not part of the chunk mesh
    }

    readonly ForestMap map;
    readonly ForestVisuals.Palette pal;
    readonly OwnedForestResources owned;
    readonly Transform treesRoot;
    readonly int chunksX, chunksZ, chunkSize;
    readonly List<Entry>[] chunkTrees;
    readonly GameObject[] chunkObjects;
    readonly List<Mesh>[] chunkMeshes;
    readonly Dictionary<int, (int chunkIdx, int entryIdx)> byPropIndex = new Dictionary<int, (int, int)>();
    // Scanned trees drawn by instancing (Greenery); null when the scans are missing and the trees are chunk meshes.
    readonly GreeneryField greenery;
    const int StumpIdOffset = 1 << 20; // field id of the stump left by the tree of a prop

    internal ForestTreeVisuals(ForestMap map, ForestVisuals.Palette pal, OwnedForestResources owned, Transform root, int chunksX, int chunksZ, int chunkSize,
        GreeneryField greenery = null)
    {
        this.greenery = greenery;
        this.map = map;
        this.pal = pal;
        this.owned = owned;
        this.chunksX = chunksX;
        this.chunksZ = chunksZ;
        this.chunkSize = chunkSize;
        int total = chunksX * chunksZ;
        chunkTrees = new List<Entry>[total];
        chunkObjects = new GameObject[total];
        chunkMeshes = new List<Mesh>[total];

        var go = new GameObject("Arboles");
        go.transform.SetParent(root, false);
        treesRoot = go.transform;
    }

    internal void Register(int propIndex, ForestProp prop)
    {
        int cx = Mathf.Clamp(prop.X / chunkSize, 0, chunksX - 1);
        int cz = Mathf.Clamp(prop.Z / chunkSize, 0, chunksZ - 1);
        int cIdx = cz * chunksX + cx;
        var list = chunkTrees[cIdx] ?? (chunkTrees[cIdx] = new List<Entry>());
        int entryIdx = list.Count;
        list.Add(new Entry
        {
            PropIndex = propIndex,
            Prop = prop,
            IsPine = prop.Kind == ForestPropKind.Pine,
            Felled = false,
        });
        byPropIndex[propIndex] = (cIdx, entryIdx);
        if (greenery) Greenery.AddTree(greenery, map.Nav, prop, map.Seed, propIndex);
    }

    internal void BuildAllChunks()
    {
        for (int cIdx = 0; cIdx < chunkTrees.Length; cIdx++)
            if (chunkTrees[cIdx] != null && chunkTrees[cIdx].Count > 0)
                RebuildChunk(cIdx);
    }

    public bool IsFelled(int propIndex)
    {
        if (!byPropIndex.TryGetValue(propIndex, out var loc)) return false;
        return chunkTrees[loc.chunkIdx][loc.entryIdx].Felled;
    }

    public GameObject ChunkObjectForProp(int propIndex)
    {
        if (!byPropIndex.TryGetValue(propIndex, out var loc)) return null;
        return chunkObjects[loc.chunkIdx];
    }

    // Marks the tree felled, swaps its prop kind to TreeStump, and rebuilds only its chunk's combined tree/stump meshes.
    public bool FellTree(int propIndex)
    {
        if (!byPropIndex.TryGetValue(propIndex, out var loc)) return false;
        var entry = chunkTrees[loc.chunkIdx][loc.entryIdx];
        if (entry.Felled || !FellingRules.IsFellable(entry.Prop)) return false;

        entry.Felled = true;
        entry.Prop.Kind = ForestPropKind.TreeStump;
        if (greenery)
        {
            greenery.Remove(propIndex);
            entry.ScannedStump = Greenery.AddStump(greenery, map.Nav, entry.Prop, map.Seed, StumpIdOffset + propIndex);
        }
        RebuildChunk(loc.chunkIdx);
        return true;
    }

    // Triangles the chunk of this tree draws at full detail: its combined meshes plus its instanced trees and stumps.
    public int ChunkTriangles(int propIndex)
    {
        if (!byPropIndex.TryGetValue(propIndex, out var loc)) return 0;
        int total = 0;
        var chunk = chunkObjects[loc.chunkIdx];
        if (chunk)
            foreach (var mf in chunk.GetComponentsInChildren<MeshFilter>())
                if (mf && mf.sharedMesh) total += mf.sharedMesh.triangles.Length / 3;
        if (greenery)
        {
            var list = chunkTrees[loc.chunkIdx];
            for (int i = 0; i < list.Count; i++)
                total += greenery.TrianglesOf(list[i].Felled ? StumpIdOffset + list[i].PropIndex : list[i].PropIndex);
        }
        return total;
    }

    void RebuildChunk(int cIdx)
    {
        if (chunkObjects[cIdx])
        {
            Object.Destroy(chunkObjects[cIdx]);
            chunkObjects[cIdx] = null;
        }
        var oldMeshes = chunkMeshes[cIdx];
        if (oldMeshes != null)
        {
            for (int i = 0; i < oldMeshes.Count; i++)
            {
                if (!oldMeshes[i]) continue;
                owned?.Assets.Remove(oldMeshes[i]);
                Object.Destroy(oldMeshes[i]);
            }
            oldMeshes.Clear();
        }
        else
        {
            oldMeshes = chunkMeshes[cIdx] = new List<Mesh>();
        }

        var list = chunkTrees[cIdx];
        if (list == null || list.Count == 0 || !treesRoot) return;

        var dict = new Dictionary<Material, MeshBuilder>();
        MeshBuilder Get(Material mat)
        {
            if (!dict.TryGetValue(mat, out var mb)) dict[mat] = mb = new MeshBuilder();
            return mb;
        }

        var nav = map.Nav;
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            if (e.Felled)
            {
                if (!e.ScannedStump) ForestVisuals.AddTreeStump(nav, e.Prop, map.Seed, pal, Get, e.IsPine ? pal.PineTrunk : pal.Trunk);
            }
            else if (greenery)
                continue; // drawn by the greenery field
            else if (e.IsPine)
                ForestVisuals.AddPine(nav, e.Prop, map.Seed, pal, Get);
            else
                ForestVisuals.AddTree(nav, e.Prop, map.Seed, pal, Get);
        }

        int cx = cIdx % chunksX;
        int cz = cIdx / chunksX;
        var chunkGo = new GameObject($"Arboles_{cx}_{cz}");
        chunkGo.transform.SetParent(treesRoot, false);

        int partIdx = 0;
        foreach (var pair in dict)
        {
            if (pair.Value.VertexCount == 0) continue;
            var mesh = pair.Value.Build($"ArbolesMalla_{cx}_{cz}_{partIdx}", flat: false);
            oldMeshes.Add(mesh);
            owned?.Assets.Add(mesh);
            ForestVisuals.AttachMesh($"ArbolesMalla_{cx}_{cz}_{partIdx++}", mesh, pair.Key, ShadowCastingMode.On, chunkGo.transform);
        }
        chunkObjects[cIdx] = chunkGo;
    }
}

/// <summary>
/// Procedural builder for a walkable errand forest: chunked textured ground with banks and outer skirt,
/// shallow and deep water, plank bridges with side rails, farm fences and house, low-poly trees/pines/bushes/rocks,
/// edge undergrowth so blocked cells read visually, and distinct pickup markers.
/// </summary>
public static class ForestVisuals
{
    static readonly (int dx, int dz)[] Dir4 = { (1, 0), (-1, 0), (0, 1), (0, -1) };
    static readonly (int dx, int dz)[] Dir8 = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

    // Parent of the scanned props of the forest being built (set by BuildChunkedGeometry; the props live and die with its root).
    static Transform scannedRoot;

    internal struct Palette
    {
        public FurnitureStyle Style;
        public Material Trunk, PineTrunk, RockA, RockB, Undergrowth, TallGrassA, TallGrassB;
        public Material[] TreeLeaves, PineLeaves, Bushes;
        public Material Planks, DarkWood, Plaster, Stone, Roof, Window;
        public Material CharredStone, CharredWood, CharredPlaster, CharredStoneBase, WellWater;
        public Material TentClothA, TentClothB, Hide, Bone, DenBedding, CaveDark, Ember, Flame, GraveEarth;
        public Material CutWood, SackCloth, Iron, FlowerYellow, FlowerRed, Ash;
        public Material Water;
    }

    public static GameObject Build(ForestMap map, Errand errand, ErrandRun run, out GameObject[] pickupVisuals) =>
        Build(map, errand, run, out pickupVisuals, out _);

    public static GameObject Build(ForestMap map, Errand errand, ErrandRun run, out GameObject[] pickupVisuals, out ForestTreeVisuals treeVisuals)
    {
        Init();
        var root = new GameObject("Bosque");
        var owned = root.AddComponent<OwnedForestResources>();
        bool night = errand != null && errand.Night;
        var palette = CreatePalette(map.Seed, night, owned, map.RuinsSite != null);
        var charredFootprints = FindCharredFootprints(map);

        BuildGroundAndSkirt(map, charredFootprints, root.transform, owned);
        treeVisuals = BuildChunkedGeometry(map, charredFootprints, palette, root.transform, owned, night);
        pickupVisuals = BuildPickups(map, run, palette.Style, root.transform);
        ErrandSiteVisuals.Build(map, run, root.transform, owned);
        OutdoorSurfaces.Forget();
        return root;
    }

    static Palette CreatePalette(int seed, bool night, OwnedForestResources owned, bool ruins)
    {
        var style = FurnitureStyle.FromSeed(seed);
        Material Mat(Color c, float smooth = 0.12f) => MaterialFor(c, 0f, Color.black, false, null, smooth);
        // A surface with a scanned 2K set under the drawn texture's name (PbrSets), tinted: no flat colour is left outdoors.
        Material Scan(Color c, Texture2D texture, float smooth = 0.12f) => MaterialFor(c, 0f, Color.black, false, texture, smooth);
        Material WaterMat()
        {
            // Flowing, reflecting water when its shader is in Resources; the flat see-through one otherwise.
            var m = OutdoorSurfaces.Water(ForestGameTuning.ShallowWaterColor, ForestGameTuning.DeepWaterColor, night);
            if (!m)
            {
                m = new Material(CombatFx.Transparent(ForestGameTuning.DeepWaterColor, Color.black)) { name = "AguaBosque" };
                m.SetFloat("_Smoothness", ForestGameTuning.WaterSmoothness);
            }
            owned.Assets.Add(m);
            return m;
        }
        // Old walls of a ruins site are mossy; everywhere else the stone is the style's own.
        var stone = ruins && PbrSets.Has(Furniture.MossyMasonry)
            ? Furniture.Tinted(style.Stone.Material.color, Furniture.MossyMasonry, 2f, 0.1f).Material
            : style.Stone.Material;

        return new Palette
        {
            Style = style,
            Trunk = MaterialFor(ForestGameTuning.TrunkColor, 0f, Color.black, false, Furniture.Bark, 0.15f),
            PineTrunk = MaterialFor(ForestGameTuning.PineTrunkColor, 0f, Color.black, false, Furniture.PineBark, 0.15f),
            RockA = MaterialFor(ForestGameTuning.RockColorA, 0f, Color.black, false, Furniture.Rock, 0.10f),
            RockB = MaterialFor(ForestGameTuning.RockColorB, 0f, Color.black, false, Furniture.Rock, 0.10f),
            Undergrowth = Scan(ForestGameTuning.UndergrowthColor, Furniture.Grass, 0.08f),
            TallGrassA = Scan(ForestGameTuning.TallGrassBladeColorA, Furniture.Grass, 0.08f),
            TallGrassB = Scan(ForestGameTuning.TallGrassBladeColorB, Furniture.Grass, 0.08f),
            TreeLeaves = new[]
            {
                Scan(ForestGameTuning.TreeLeafColorA, Furniture.Grass, 0.10f),
                Scan(ForestGameTuning.TreeLeafColorB, Furniture.Grass, 0.10f),
                Scan(ForestGameTuning.TreeLeafColorC, Furniture.Grass, 0.10f),
            },
            PineLeaves = new[]
            {
                Scan(ForestGameTuning.PineLeafColorA, Furniture.Grass, 0.10f),
                Scan(ForestGameTuning.PineLeafColorB, Furniture.Grass, 0.10f),
            },
            Bushes = new[]
            {
                Scan(ForestGameTuning.BushColorA, Furniture.Grass, 0.10f),
                Scan(ForestGameTuning.BushColorB, Furniture.Grass, 0.10f),
            },
            // Weathered scanned wood with muted brown tints, not the guild's saturated orange.
            Planks = Furniture.Tinted(ForestGameTuning.WeatheredPlankTint, Furniture.Siding, 2f, 0.2f).Material,
            DarkWood = Furniture.Tinted(ForestGameTuning.WeatheredTimberTint, Furniture.Timber, 1f, 0.25f).Material,
            Plaster = style.Plaster.Material,
            Stone = stone,
            Roof = style.Roof.Material,
            Window = (night ? Furniture.WindowLit : Furniture.WindowDark).Material,
            CharredStone = Furniture.Tinted(ForestGameTuning.CharredStoneColor, Furniture.Masonry, 2f, 0.08f).Material,
            CharredWood = Furniture.Tinted(ForestGameTuning.CharredWoodColor, Furniture.Timber, 1f, 0.18f).Material,
            CharredPlaster = Furniture.Tinted(ForestGameTuning.CharredPlasterColor, Furniture.Plaster, 2f, ForestGameTuning.CharredPlasterSmoothness).Material,
            CharredStoneBase = Furniture.Tinted(ForestGameTuning.CharredStoneBaseColor, Furniture.Masonry, 2f, ForestGameTuning.CharredStoneBaseSmoothness).Material,
            WellWater = Mat(ForestGameTuning.WellWaterColor, 0.85f),
            TentClothA = MaterialFor(ForestGameTuning.TentClothColorA, 0f, Color.black, false, Furniture.Burlap, 0.08f),
            TentClothB = MaterialFor(ForestGameTuning.TentClothColorB, 0f, Color.black, false, Furniture.Burlap, 0.08f),
            Hide = MaterialFor(ForestGameTuning.HideClothColor, 0f, Color.black, false, Furniture.Burlap, 0.12f),
            Bone = Scan(ForestGameTuning.BoneColor, Furniture.Plaster, 0.28f),
            DenBedding = Scan(ForestGameTuning.DenBeddingColor, Furniture.Grass, 0.06f),
            CaveDark = MaterialFor(ForestGameTuning.CaveDarkColor, 0f, Color.black, false, null, 0f), // a void: no rock grain, or it reads as a wall
            Ember = MaterialFor(ForestGameTuning.EmberColor, 0f, ForestGameTuning.EmberEmissionColor, false, null, 0.10f),
            Flame = MaterialFor(ForestGameTuning.FlameColor, 0f, ForestGameTuning.FlameEmissionColor, false, null, 0.10f),
            GraveEarth = Scan(ForestGameTuning.GraveEarthColor, Furniture.Dirt, 0.06f),
            CutWood = MaterialFor(ForestGameTuning.CutWoodEndColor, 0f, Color.black, false, Furniture.Grain, 0.16f),
            SackCloth = MaterialFor(ForestGameTuning.SackClothColor, 0f, Color.black, false, Furniture.Burlap, 0.08f),
            Iron = ScannedProps.Metal(ForestGameTuning.IronTint, ForestGameTuning.IronMetallic, ForestGameTuning.IronSmoothness),
            FlowerYellow = Scan(ForestGameTuning.HerbFlowerColor, Furniture.Burlap, 0.25f),
            FlowerRed = Scan(ForestGameTuning.WaxSealColor, Furniture.Burlap, 0.25f),
            Ash = Scan(ForestGameTuning.CharredAshColorA, Furniture.Dirt, 0.05f),
            Water = WaterMat(),
        };
    }

    // ---------- Ground chunks + outer margin skirt ----------

    static void BuildGroundAndSkirt(ForestMap map, List<CharredFootprint> charredFootprints, Transform root, OwnedForestResources owned)
    {
        var groundRoot = new GameObject("Suelo");
        groundRoot.transform.SetParent(root, false);

        var nav = map.Nav;
        int w = nav.Width, h = nav.Height;
        int cs = ForestGameTuning.ChunkSize;
        float noiseOx = Hash01(map.Seed, 17) * 500f;
        float noiseOz = Hash01(map.Seed, 53) * 500f;

        for (int cz0 = 0; cz0 < h; cz0 += cs)
        {
            int cz1 = Math.Min(h, cz0 + cs);
            for (int cx0 = 0; cx0 < w; cx0 += cs)
            {
                int cx1 = Math.Min(w, cx0 + cs);
                BuildGroundChunk(map, charredFootprints, cx0, cz0, cx1, cz1, noiseOx, noiseOz, groundRoot.transform, owned);
            }
        }

        BuildOuterSkirt(map, noiseOx, noiseOz, groundRoot.transform, owned);
    }

    static void BuildGroundChunk(ForestMap map, List<CharredFootprint> charredFootprints, int cx0, int cz0, int cx1, int cz1, float ox, float oz, Transform parent, OwnedForestResources owned)
    {
        var nav = map.Nav;
        int cw = cx1 - cx0, ch = cz1 - cz0;
        int cols = cw + 1, rows = ch + 1;
        int tpc = ForestGameTuning.GroundTexelsPerCell;
        int tw = cw * tpc + 1, th = ch * tpc + 1;

        var mb = new MeshBuilder();
        for (int lz = 0; lz < rows; lz++)
        {
            int gz = cz0 + lz;
            float wz = CornerWorldZ(nav, gz);
            float v = (lz * tpc + 0.5f) / th;
            for (int lx = 0; lx < cols; lx++)
            {
                int gx = cx0 + lx;
                float wx = CornerWorldX(nav, gx);
                float u = (lx * tpc + 0.5f) / tw;
                float y = GroundCornerHeight(map, gx, gz);
                var bank = RiverWater.CornerOffset(map, gx, gz); // bank corners wobble off the grid
                mb.Add(new Vector3(wx + bank.x, y, wz + bank.y), new Vector2(u, v));
            }
        }
        for (int lz = 0; lz < ch; lz++)
            for (int lx = 0; lx < cw; lx++)
            {
                int a = lz * cols + lx;
                int b = a + 1;
                int c = a + cols;
                int d = c + 1;
                mb.Quad(a, c, d, b);
            }

        // With the scanned ground in Resources this colour map is only the tint of the surfaces it mixes.
        bool scanned = OutdoorSurfaces.GroundReady(nav.Relief);
        var pixels = new Color32[tw * th];
        if (scanned) OutdoorSurfaces.Prepare(map); // its shade table built here: the rows below only read it
        // Rows on worker threads (pure maths and reads, as in TownGround): 60-200 ms on the main thread at every forest entry.
        Parallel.For(0, th, pz =>
        {
            float fz = cz0 + pz / (float)tpc;
            for (int px = 0; px < tw; px++)
            {
                float fx = cx0 + px / (float)tpc;
                var colour = SampleGroundColor(map, charredFootprints, fx, fz, ox, oz);
                pixels[pz * tw + px] = scanned ? OutdoorSurfaces.Shaded(map, colour, fx, fz) : colour;
            }
        });
        var tex = new Texture2D(tw, th, TextureFormat.RGBA32, true)
        {
            name = $"SueloTex_{cx0}_{cz0}",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            anisoLevel = 4,
        };
        tex.SetPixels32(pixels);
        tex.Apply();
        owned.Assets.Add(tex);

        Material mat = null;
        if (scanned)
        {
            var control = OutdoorSurfaces.ControlMap(map, cx0, cz0, cw, ch, tpc);
            owned.Assets.Add(control);
            mat = OutdoorSurfaces.Ground(tex, control, nav.Relief);
        }
        if (mat) mat.name = $"SueloMat_{cx0}_{cz0}";
        else
            mat = new Material(MaterialFor(Color.white, 0f, Color.black, false, null, ForestGameTuning.GroundSmoothness))
            {
                name = $"SueloMat_{cx0}_{cz0}",
                mainTexture = tex,
            };
        owned.Assets.Add(mat);

        var mesh = mb.Build($"Suelo_{cx0}_{cz0}", flat: false);
        owned.Assets.Add(mesh);
        AttachMesh($"Suelo_{cx0}_{cz0}", mesh, mat, ShadowCastingMode.Off, parent);
    }

    static void BuildOuterSkirt(ForestMap map, float ox, float oz, Transform parent, OwnedForestResources owned)
    {
        var nav = map.Nav;
        float xMin = CornerWorldX(nav, 0), xMax = CornerWorldX(nav, nav.Width);
        float zMin = CornerWorldZ(nav, 0), zMax = CornerWorldZ(nav, nav.Height);
        float m = ForestGameTuning.GroundMarginMetres;
        float x0 = xMin - m, x3 = xMax + m, z0 = zMin - m, z3 = zMax + m;

        var mb = new MeshBuilder();
        if (!nav.Relief)
        {
            void AddStrip(float ax, float az, float bx, float bz)
            {
                int i0 = mb.Add(new Vector3(ax, 0f, az), new Vector2(0f, 0f), Vector3.up);
                int i1 = mb.Add(new Vector3(ax, 0f, bz), new Vector2(0f, 1f), Vector3.up);
                int i2 = mb.Add(new Vector3(bx, 0f, bz), new Vector2(1f, 1f), Vector3.up);
                int i3 = mb.Add(new Vector3(bx, 0f, az), new Vector2(1f, 0f), Vector3.up);
                mb.Quad(i0, i1, i2, i3);
            }
            AddStrip(x0, z0, x3, zMin);
            AddStrip(x0, zMax, x3, z3);
            AddStrip(x0, zMin, xMin, zMax);
            AddStrip(xMax, zMin, x3, zMax);
        }
        else
        {
            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i0 = mb.Add(a, Vector2.zero, Vector3.up);
                int i1 = mb.Add(b, Vector2.up, Vector3.up);
                int i2 = mb.Add(c, Vector2.one, Vector3.up);
                int i3 = mb.Add(d, Vector2.right, Vector3.up);
                mb.Quad(i0, i1, i2, i3);
            }

            int w = nav.Width, h = nav.Height;
            // South and north edges subdivided along map corners so the skirt meets border heights with no seams.
            for (int gx = 0; gx < w; gx++)
            {
                float ax = CornerWorldX(nav, gx), bx = CornerWorldX(nav, gx + 1);
                float yaS = GroundCornerHeight(map, gx, 0), ybS = GroundCornerHeight(map, gx + 1, 0);
                AddQuad(new Vector3(ax, yaS, z0), new Vector3(ax, yaS, zMin), new Vector3(bx, ybS, zMin), new Vector3(bx, ybS, z0));

                float yaN = GroundCornerHeight(map, gx, h), ybN = GroundCornerHeight(map, gx + 1, h);
                AddQuad(new Vector3(ax, yaN, zMax), new Vector3(ax, yaN, z3), new Vector3(bx, ybN, z3), new Vector3(bx, ybN, zMax));
            }
            // West and east edges subdivided along map corners.
            for (int gz = 0; gz < h; gz++)
            {
                float az = CornerWorldZ(nav, gz), bz = CornerWorldZ(nav, gz + 1);
                float yaW = GroundCornerHeight(map, 0, gz), ybW = GroundCornerHeight(map, 0, gz + 1);
                AddQuad(new Vector3(x0, yaW, az), new Vector3(x0, ybW, bz), new Vector3(xMin, ybW, bz), new Vector3(xMin, yaW, az));

                float yaE = GroundCornerHeight(map, w, gz), ybE = GroundCornerHeight(map, w, gz + 1);
                AddQuad(new Vector3(xMax, yaE, az), new Vector3(xMax, ybE, bz), new Vector3(x3, ybE, bz), new Vector3(x3, yaE, az));
            }
            // Four outer corner squares matching each corner's height.
            float ySW = GroundCornerHeight(map, 0, 0), ySE = GroundCornerHeight(map, w, 0);
            float yNW = GroundCornerHeight(map, 0, h), yNE = GroundCornerHeight(map, w, h);
            AddQuad(new Vector3(x0, ySW, z0), new Vector3(x0, ySW, zMin), new Vector3(xMin, ySW, zMin), new Vector3(xMin, ySW, z0));
            AddQuad(new Vector3(xMax, ySE, z0), new Vector3(xMax, ySE, zMin), new Vector3(x3, ySE, zMin), new Vector3(x3, ySE, z0));
            AddQuad(new Vector3(x0, yNW, zMax), new Vector3(x0, yNW, z3), new Vector3(xMin, yNW, z3), new Vector3(xMin, yNW, zMax));
            AddQuad(new Vector3(xMax, yNE, zMax), new Vector3(xMax, yNE, z3), new Vector3(x3, yNE, z3), new Vector3(x3, yNE, zMax));
        }

        float tCol = 0.5f * Mathf.PerlinNoise(ox * 0.1f, oz * 0.1f) + 0.25f;
        Color skirtCol = nav.Relief
            ? Color.Lerp(ForestGameTuning.GrassColorA, ForestGameTuning.GrassColorB, tCol)
            : Color.Lerp(ForestGameTuning.ThicketColorA, ForestGameTuning.ThicketColorB, tCol);
        var mat = OutdoorSurfaces.Skirt(skirtCol, nav.Relief, owned.Assets);
        if (!mat) mat = MaterialFor(skirtCol, 0f, Color.black, false, null, ForestGameTuning.GroundSmoothness);
        var mesh = mb.Build("BordeExterior", flat: false);
        owned.Assets.Add(mesh);
        AttachMesh("BordeExterior", mesh, mat, ShadowCastingMode.Off, parent);
    }

    static float GroundCornerHeight(ForestMap map, int gx, int gz)
    {
        float baseY = map.Nav.Relief ? Relief.GroundHeight(map.Nav, CornerWorldX(map.Nav, gx), CornerWorldZ(map.Nav, gz)) : 0f;
        return baseY - RiverWater.CornerDrop(map, gx, gz); // the carved river bed (0 on land)
    }

    static Color SampleGroundColor(ForestMap map, List<CharredFootprint> charredFootprints, float fx, float fz, float ox, float oz)
    {
        int cx = Mathf.Clamp(Mathf.FloorToInt(fx), 0, map.Nav.Width - 1);
        int cz = Mathf.Clamp(Mathf.FloorToInt(fz), 0, map.Nav.Height - 1);
        var centreG = map.At(cx, cz);

        float nCoarse = Mathf.PerlinNoise(fx * ForestGameTuning.NoiseFreqCoarse + ox, fz * ForestGameTuning.NoiseFreqCoarse + oz);
        float nFine = Mathf.PerlinNoise(fx * ForestGameTuning.NoiseFreqFine + ox * 1.7f, fz * ForestGameTuning.NoiseFreqFine + oz * 1.3f);
        float noise = nCoarse * 0.65f + nFine * 0.35f;

        Color BaseColor(ForestGround g)
        {
            switch (g)
            {
                case ForestGround.Grass:
                case ForestGround.Fence:
                    return Color.Lerp(ForestGameTuning.GrassColorA, ForestGameTuning.GrassColorB, noise);
                case ForestGround.TallGrass:
                    return Color.Lerp(ForestGameTuning.TallGrassGroundColorA, ForestGameTuning.TallGrassGroundColorB, noise);
                case ForestGround.Cliff:
                    return Color.Lerp(ForestGameTuning.CliffGroundColorA, ForestGameTuning.CliffGroundColorB, noise);
                case ForestGround.Thicket:
                    return Color.Lerp(ForestGameTuning.ThicketColorA, ForestGameTuning.ThicketColorB, noise);
                case ForestGround.Woods:
                    return Color.Lerp(ForestGameTuning.WoodsColorA, ForestGameTuning.WoodsColorB, noise);
                case ForestGround.Path:
                    return Color.Lerp(ForestGameTuning.PathColorA, ForestGameTuning.PathColorB, noise);
                case ForestGround.Trail:
                    return Color.Lerp(ForestGameTuning.TrailColorA, ForestGameTuning.TrailColorB, noise);
                case ForestGround.Field:
                {
                    float furrow = 0.5f + 0.5f * Mathf.Sin(fx * ForestGameTuning.FurrowFreq);
                    Color baseSoil = Color.Lerp(ForestGameTuning.FieldColorA, ForestGameTuning.FieldColorB, noise);
                    float shift = (furrow - 0.5f) * 2f * ForestGameTuning.FurrowContrast;
                    return new Color(
                        Mathf.Clamp01(baseSoil.r + shift),
                        Mathf.Clamp01(baseSoil.g + shift * 0.85f),
                        Mathf.Clamp01(baseSoil.b + shift * 0.7f));
                }
                case ForestGround.Shallow:
                    return Color.Lerp(ForestGameTuning.ShallowBedColor, ForestGameTuning.PathColorB, noise * 0.35f);
                case ForestGround.Deep:
                case ForestGround.Bridge:
                    return Color.Lerp(ForestGameTuning.DeepBedColor, ForestGameTuning.ShallowBedColor, noise * 0.25f);
                case ForestGround.Building:
                    return ForestGameTuning.BuildingGroundColor;
                default:
                    return ForestGameTuning.ThicketColorA;
            }
        }

        Color col = BaseColor(centreG);
        if (centreG == ForestGround.Field || centreG == ForestGround.Building || centreG == ForestGround.Deep)
            return ApplyCharredAshTint(col, BaseColor(ForestGround.Grass), centreG, charredFootprints, fx, fz, ox, oz);

        // Soft organic edge blend across neighbouring ground cells.
        float fracX = fx - cx, fracZ = fz - cz;
        float blendR = ForestGameTuning.GroundBlendRadius;
        if (fracX < blendR)
        {
            var nb = map.At(cx - 1, cz);
            if (nb != centreG && nb != ForestGround.Field && nb != ForestGround.Building)
                col = Color.Lerp(col, BaseColor(nb), (blendR - fracX) / (2f * blendR));
        }
        else if (fracX > 1f - blendR)
        {
            var nb = map.At(cx + 1, cz);
            if (nb != centreG && nb != ForestGround.Field && nb != ForestGround.Building)
                col = Color.Lerp(col, BaseColor(nb), (fracX - (1f - blendR)) / (2f * blendR));
        }
        if (fracZ < blendR)
        {
            var nb = map.At(cx, cz - 1);
            if (nb != centreG && nb != ForestGround.Field && nb != ForestGround.Building)
                col = Color.Lerp(col, BaseColor(nb), (blendR - fracZ) / (2f * blendR));
        }
        else if (fracZ > 1f - blendR)
        {
            var nb = map.At(cx, cz + 1);
            if (nb != centreG && nb != ForestGround.Field && nb != ForestGround.Building)
                col = Color.Lerp(col, BaseColor(nb), (fracZ - (1f - blendR)) / (2f * blendR));
        }
        return ApplyCharredAshTint(col, BaseColor(ForestGround.Grass), centreG, charredFootprints, fx, fz, ox, oz);
    }

    static Color ApplyCharredAshTint(Color col, Color grassCol, ForestGround centreG, List<CharredFootprint> footprints, float fx, float fz, float ox, float oz)
    {
        if (footprints == null || footprints.Count == 0) return col;
        float bleed = ForestGameTuning.CharredAshOuterBleedCells;
        float bestSd = float.MaxValue;
        bool insideCharredCell = false;

        for (int i = 0; i < footprints.Count; i++)
        {
            var fp = footprints[i];
            if (fp.SpanX < ForestGameTuning.CharredMinFootprintSpan || fp.SpanZ < ForestGameTuning.CharredMinFootprintSpan)
                continue;
            float minX = fp.MinX + 0.5f, maxX = fp.MaxX + 0.5f;
            float minZ = fp.MinZ + 0.5f, maxZ = fp.MaxZ + 0.5f;
            if (fx < minX - bleed || fx > maxX + bleed || fz < minZ - bleed || fz > maxZ + bleed)
                continue;

            float dx = Mathf.Max(minX - fx, fx - maxX);
            float dz = Mathf.Max(minZ - fz, fz - maxZ);
            float sd = (dx > 0f || dz > 0f)
                ? Mathf.Sqrt(Mathf.Max(0f, dx) * Mathf.Max(0f, dx) + Mathf.Max(0f, dz) * Mathf.Max(0f, dz))
                : Mathf.Max(dx, dz);
            if (sd < bestSd)
            {
                bestSd = sd;
                if (centreG == ForestGround.Building && fp.Cells.Contains((Mathf.FloorToInt(fx), Mathf.FloorToInt(fz))))
                    insideCharredCell = true;
            }
        }

        if (bestSd >= bleed) return col;

        float nCoarse = Mathf.PerlinNoise(fx * ForestGameTuning.CharredAshNoiseFreqCoarse + ox, fz * ForestGameTuning.CharredAshNoiseFreqCoarse + oz);
        float nFine = Mathf.PerlinNoise(
            fx * ForestGameTuning.CharredAshNoiseFreqFine + ox * ForestGameTuning.CharredAshFineOffsetScaleX,
            fz * ForestGameTuning.CharredAshNoiseFreqFine + oz * ForestGameTuning.CharredAshFineOffsetScaleZ);
        float ashNoise = nCoarse * ForestGameTuning.CharredAshCoarseWeight + nFine * (1f - ForestGameTuning.CharredAshCoarseWeight);
        Color ashCol = Color.Lerp(ForestGameTuning.CharredAshColorA, ForestGameTuning.CharredAshColorB, ashNoise);

        if (insideCharredCell && bestSd > 0f)
            col = grassCol;

        float ashBlend;
        if (bestSd <= 0f)
        {
            ashBlend = Mathf.Lerp(ForestGameTuning.CharredAshInnerMin, ForestGameTuning.CharredAshInnerMax, ashNoise);
        }
        else
        {
            float t = 1f - bestSd / bleed;
            t = t * t * (3f - 2f * t);
            ashBlend = t * Mathf.Lerp(ForestGameTuning.CharredAshEdgeMin, ForestGameTuning.CharredAshEdgeMax, ashNoise);
        }
        return Color.Lerp(col, ashCol, ashBlend);
    }

    // ---------- Chunked static geometry: water, bridges, fences, house, props, undergrowth ----------

    static ForestTreeVisuals BuildChunkedGeometry(ForestMap map, List<CharredFootprint> charredFootprints, Palette pal, Transform root, OwnedForestResources owned,
        bool night = false)
    {
        var nav = map.Nav;
        int w = nav.Width, h = nav.Height, cs = ForestGameTuning.ChunkSize;
        int chunksX = (w + cs - 1) / cs, chunksZ = (h + cs - 1) / cs;
        // Scanned plants (trees, bushes, rocks, tall grass, ground cover) when they are in Resources; the code-built ones otherwise.
        var greenery = Greenery.Ready ? Greenery.Dress(map, root, night) : null;

        var chunkBuckets = new Dictionary<Material, MeshBuilder>[chunksX * chunksZ];
        var chunkWater = new MeshBuilder[chunksX * chunksZ];
        var chunkTallGrass = new (MeshBuilder a, MeshBuilder b)[chunksX * chunksZ];
        var treeVisuals = new ForestTreeVisuals(map, pal, owned, root, chunksX, chunksZ, cs, greenery);
        // Scanned props (crates, barrels, fire pits, buckets, axes) are spawned under this node, not merged into chunk meshes.
        var propsGo = new GameObject("PropsEscaneados");
        propsGo.transform.SetParent(root, false);
        scannedRoot = propsGo.transform;

        MeshBuilder Bucket(int gx, int gz, Material mat)
        {
            int cx = Mathf.Clamp(gx / cs, 0, chunksX - 1);
            int cz = Mathf.Clamp(gz / cs, 0, chunksZ - 1);
            int idx = cz * chunksX + cx;
            var dict = chunkBuckets[idx] ?? (chunkBuckets[idx] = new Dictionary<Material, MeshBuilder>());
            if (!dict.TryGetValue(mat, out var mb)) dict[mat] = mb = new MeshBuilder();
            return mb;
        }

        // The wolf den is one rock shell drawn from its back-wall outcrop; its side-wall boulders draw nothing of their own.
        bool hasWolfDen = WolfDens.TryGetDen(map, out var denOutcrop, out _, out var denHollow);
        int shellMinX = 0, shellMaxX = -1, shellMinZ = 0, shellMaxZ = -1;
        if (hasWolfDen)
        {
            SiteCatalog.PropBounds(denOutcrop, out shellMinX, out shellMaxX, out shellMinZ, out shellMaxZ);
            shellMinX = Mathf.Min(shellMinX, denHollow.X0); shellMaxX = Mathf.Max(shellMaxX, denHollow.X1);
            shellMinZ = Mathf.Min(shellMinZ, denHollow.Z0); shellMaxZ = Mathf.Max(shellMaxZ, denHollow.Z1);
        }

        // Track which cells already have a prop so unmarked edge thickets get low undergrowth.
        var hasProp = new bool[w * h];
        for (int i = 0; i < map.Props.Count; i++)
        {
            var p = map.Props[i];
            if (nav.InBounds(p.X, p.Z)) hasProp[p.Z * w + p.X] = true;
        }

        // 1. Water surfaces, bridges, fences, and low undergrowth per cell.
        for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
            {
                var g = map.At(x, z);
                int cIdx = (z / cs) * chunksX + (x / cs);

                if (RiverWater.IsWater(g))
                    AddWaterQuad(map, x, z, chunkWater[cIdx] ??= new MeshBuilder());

                if (g == ForestGround.Bridge)
                    AddBridgeCell(map, x, z, pal, m => Bucket(x, z, m));
                else if (g == ForestGround.Fence)
                    AddFenceRailsAndFallbackPost(map, x, z, hasProp[z * w + x], pal, m => Bucket(x, z, m));
                else if (greenery && (g == ForestGround.Thicket || g == ForestGround.TallGrass))
                {
                    // drawn by the greenery field
                }
                else if (g == ForestGround.Thicket && !hasProp[z * w + x] && TouchesWalkable8(nav, x, z))
                    AddUndergrowth(nav, x, z, map.Seed, pal, m => Bucket(x, z, m));
                else if (g == ForestGround.TallGrass)
                {
                    chunkTallGrass[cIdx].a ??= new MeshBuilder();
                    chunkTallGrass[cIdx].b ??= new MeshBuilder();
                    AddTallGrassCell(nav, x, z, map.Seed, chunkTallGrass[cIdx].a, chunkTallGrass[cIdx].b);
                }
                else if (g == ForestGround.Cliff && !hasProp[z * w + x])
                    AddCliffCell(map, x, z, map.Seed, pal, m => Bucket(x, z, m), greenery);
            }

        // 2. Props (trees, pines, bushes, rocks, fence posts, buildings, enemy lair structures, and clearing POIs).
        Transform firesRoot = null;
        var gatePiers = new List<ForestProp>();
        for (int i = 0; i < map.Props.Count; i++)
        {
            var prop = map.Props[i];
            if (!nav.InBounds(prop.X, prop.Z)) continue;
            Func<Material, MeshBuilder> get = m => Bucket(prop.X, prop.Z, m);
            switch (prop.Kind)
            {
                case ForestPropKind.Tree:
                case ForestPropKind.Pine:
                    treeVisuals.Register(i, prop);
                    break;
                case ForestPropKind.Bush:
                    if (!greenery || Greenery.Of(GreeneryRole.Bush).Length + Greenery.Of(GreeneryRole.Shrub).Length == 0) AddBush(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Rock:
                    if (!greenery || Greenery.Of(GreeneryRole.Rock).Length == 0) AddRock(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.FencePost:
                    AddFencePost(nav, prop, pal, get);
                    break;
                case ForestPropKind.House:
                case ForestPropKind.Cottage:
                    AddHouse(nav, prop, pal, get);
                    break;
                case ForestPropKind.Barn:
                    AddBarn(nav, prop, pal, get);
                    break;
                case ForestPropKind.Stable:
                    AddStable(nav, prop, pal, get);
                    break;
                case ForestPropKind.Mill:
                    AddMill(nav, prop, pal, get);
                    break;
                case ForestPropKind.Well:
                    AddWell(nav, prop, pal, get);
                    break;
                case ForestPropKind.Shed:
                    AddShed(nav, prop, pal, get);
                    break;
                case ForestPropKind.WallPiece:
                    if (!prop.Charred)
                        AddWallPiece(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.StandingStone:
                    AddStandingStone(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.FortWall:
                    if (prop.Width >= ForestGameTuning.FortGatePierMinSpan && prop.Depth >= ForestGameTuning.FortGatePierMinSpan)
                    {
                        AddFortGatePier(nav, prop, map.Seed, pal, get);
                        gatePiers.Add(prop);
                    }
                    else
                    {
                        AddFortWall(nav, prop, map.Seed, pal, get);
                    }
                    break;
                case ForestPropKind.FortTower:
                    AddFortTower(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.CollapsedTower:
                    AddCollapsedTower(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.RuinedKeep:
                    AddRuinedKeep(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Rubble:
                    AddRubble(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Palisade:
                    AddPalisade(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Tent:
                    AddTent(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Lookout:
                    AddLookout(nav, prop, pal, get);
                    break;
                case ForestPropKind.CrateStack:
                    AddCrateStack(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Campfire:
                case ForestPropKind.Bonfire:
                    if (firesRoot == null)
                    {
                        var fireGo = new GameObject("Fogatas");
                        fireGo.transform.SetParent(root, false);
                        firesRoot = fireGo.transform;
                    }
                    AddFirePit(nav, prop, map.Seed, pal, get, firesRoot);
                    break;
                case ForestPropKind.GoblinHut:
                    AddGoblinHut(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.SpikedStakes:
                    AddSpikedStakes(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.BoneTotem:
                    AddBoneTotem(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.CaveOutcrop:
                    if (hasWolfDen && prop == denOutcrop)
                        AddWolfDen(nav, shellMinX, shellMaxX, shellMinZ, shellMaxZ, denHollow, prop.Turn, map.Seed, pal, get);
                    else
                        AddCaveOutcrop(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Boulder:
                {
                    SiteCatalog.PropBounds(prop, out int bx0, out int bx1, out int bz0, out int bz1);
                    bool denWall = hasWolfDen && bx0 >= shellMinX && bx1 <= shellMaxX && bz0 >= shellMinZ && bz1 <= shellMaxZ;
                    if (!denWall) AddBoulder(nav, prop, map.Seed, pal, get);
                    break;
                }
                case ForestPropKind.Bones:
                    AddBones(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Mausoleum:
                    AddMausoleum(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.BrokenColumn:
                    AddBrokenColumn(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Grave:
                    AddGrave(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.Altar:
                    AddAltar(nav, prop, pal, get);
                    break;
                case ForestPropKind.LogCabin:
                    AddLogCabin(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.DryingRack:
                    AddDryingRack(nav, prop, pal, get);
                    break;
                case ForestPropKind.Woodpile:
                    AddWoodpile(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.WoodShed:
                    AddWoodShed(nav, prop, pal, get);
                    break;
                case ForestPropKind.CharcoalMound:
                    AddCharcoalMound(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.LeanTo:
                    AddLeanTo(nav, prop, pal, get);
                    break;
                case ForestPropKind.WaysideShrine:
                    AddWaysideShrine(nav, prop, pal, get);
                    break;
                case ForestPropKind.WreckedWagon:
                    AddWreckedWagon(nav, prop, pal, get);
                    break;
                case ForestPropKind.Watchtower:
                    AddWatchtower(nav, prop, pal, get);
                    break;
                case ForestPropKind.ColdCampfire:
                    AddColdCampfire(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.FelledTrunk:
                    AddFelledTrunk(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.TreeStump:
                    AddTreeStump(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.ChoppingBlock:
                    AddChoppingBlock(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.CharcoalSacks:
                    AddCharcoalSacks(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.FlowerBed:
                    AddFlowerBed(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.BrokenWheel:
                    AddBrokenWheel(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.CargoCrate:
                    AddCargoCrate(nav, prop, map.Seed, pal, get);
                    break;
                case ForestPropKind.CargoBarrel:
                    AddCargoBarrel(nav, prop, map.Seed, pal, get);
                    break;
            }
        }

        if (gatePiers.Count >= 2)
            BuildFortGateArches(nav, gatePiers, map.Seed, pal, Bucket);

        if (charredFootprints.Count > 0)
            BuildCharredRuins(nav, charredFootprints, map.Seed, pal, Bucket);

        // A band of trees outside the map hides the bare skirt on the horizon (broadleaf on relief meadows, pines in forests).
        int band = Mathf.RoundToInt(ForestGameTuning.OuterTreeBandMetres / nav.CellSize);
        int step = nav.Relief ? ForestGameTuning.OuterTreeSpacingCells * 2 : ForestGameTuning.OuterTreeSpacingCells;
        for (int z = -band; z < h + band && !greenery; z += step)
            for (int x = -band; x < w + band; x += step)
            {
                int px = x + (int)(Hash01(x * 53 + z, map.Seed) * step), pz = z + (int)(Hash01(z * 71 + x, map.Seed) * step);
                if (nav.InBounds(px, pz)) continue;
                var prop = new ForestProp { Kind = nav.Relief ? ForestPropKind.Tree : ForestPropKind.Pine, X = px, Z = pz, Scale = 0.9f + 0.4f * Hash01(px * 13 + pz, map.Seed), Turn = px * 37 + pz * 11 };
                if (nav.Relief) AddTree(nav, prop, map.Seed, pal, m => Bucket(prop.X, prop.Z, m));
                else AddPine(nav, prop, map.Seed, pal, m => Bucket(prop.X, prop.Z, m));
            }

        // 3. Emit combined GameObjects per chunk and material.
        var chunksRoot = new GameObject("Bloques");
        chunksRoot.transform.SetParent(root, false);

        for (int cz = 0; cz < chunksZ; cz++)
            for (int cx = 0; cx < chunksX; cx++)
            {
                int idx = cz * chunksX + cx;
                var dict = chunkBuckets[idx];
                var waterMb = chunkWater[idx];
                var (grassMbA, grassMbB) = chunkTallGrass[idx];
                if (dict == null && waterMb == null && grassMbA == null && grassMbB == null) continue;

                var chunkGo = new GameObject($"Bloque_{cx}_{cz}");
                chunkGo.transform.SetParent(chunksRoot.transform, false);

                if (waterMb != null && waterMb.VertexCount > 0)
                {
                    var mesh = waterMb.Build($"Agua_{cx}_{cz}", flat: false);
                    owned.Assets.Add(mesh);
                    AttachMesh($"Agua_{cx}_{cz}", mesh, pal.Water, ShadowCastingMode.Off, chunkGo.transform);
                }
                if (grassMbA != null && grassMbA.VertexCount > 0)
                {
                    var mesh = grassMbA.Build($"HierbaAltaA_{cx}_{cz}", flat: false);
                    owned.Assets.Add(mesh);
                    AttachMesh($"HierbaAltaA_{cx}_{cz}", mesh, pal.TallGrassA, ShadowCastingMode.Off, chunkGo.transform);
                }
                if (grassMbB != null && grassMbB.VertexCount > 0)
                {
                    var mesh = grassMbB.Build($"HierbaAltaB_{cx}_{cz}", flat: false);
                    owned.Assets.Add(mesh);
                    AttachMesh($"HierbaAltaB_{cx}_{cz}", mesh, pal.TallGrassB, ShadowCastingMode.Off, chunkGo.transform);
                }
                if (dict != null)
                {
                    int partIdx = 0;
                    foreach (var pair in dict)
                    {
                        if (pair.Value.VertexCount == 0) continue;
                        var mesh = pair.Value.Build($"Malla_{cx}_{cz}_{partIdx}", flat: false, tangents: true);
                        owned.Assets.Add(mesh);
                        AttachMesh($"Malla_{cx}_{cz}_{partIdx++}", mesh, pair.Key, ShadowCastingMode.On, chunkGo.transform);
                    }
                }
            }

        treeVisuals.BuildAllChunks();
        return treeVisuals;
    }

    // One cell of the water sheet, split in four so the current, depth and foam (RiverWater) vary inside it; it runs a
    // little onto the bank, where the ground hides it, so the waterline is where the sheet meets the carved bank.
    static void AddWaterQuad(ForestMap map, int x, int z, MeshBuilder mb)
    {
        var nav = map.Nav;
        float half = nav.CellSize * 0.5f;
        var (wx, wz) = nav.CellToWorld(x, z);
        float pad = ForestGameTuning.WaterShoreOverlap;
        float x0 = wx - half - (RiverWater.IsWater(map.At(x - 1, z)) ? 0f : pad);
        float x1 = wx + half + (RiverWater.IsWater(map.At(x + 1, z)) ? 0f : pad);
        float z0 = wz - half - (RiverWater.IsWater(map.At(x, z - 1)) ? 0f : pad);
        float z1 = wz + half + (RiverWater.IsWater(map.At(x, z + 1)) ? 0f : pad);
        const int N = 2;
        var idx = new int[(N + 1) * (N + 1)];
        for (int j = 0; j <= N; j++)
            for (int i = 0; i <= N; i++)
            {
                float px = Mathf.Lerp(x0, x1, i / (float)N), pz = Mathf.Lerp(z0, z1, j / (float)N);
                RiverWater.AddVertexData(map, px, pz, out var flow, out var data);
                idx[j * (N + 1) + i] = mb.Add(new Vector3(px, RiverWater.SurfaceY(map, px, pz), pz), flow, Vector3.up, data);
            }
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
                mb.Quad(idx[j * (N + 1) + i], idx[(j + 1) * (N + 1) + i], idx[(j + 1) * (N + 1) + i + 1], idx[j * (N + 1) + i + 1]);
    }

    static void AddBridgeCell(ForestMap map, int x, int z, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var nav = map.Nav;
        var (wx, wz) = nav.CellToWorld(x, z);
        float baseY = nav.Relief ? Relief.GroundHeight(nav, wx, wz) : 0f;
        float cell = nav.CellSize;
        var plankMb = bucket(pal.Planks);
        var beamMb = bucket(pal.DarkWood);

        int count = ForestGameTuning.BridgePlanksPerCell;
        float plankDepth = cell / count - 0.02f;
        for (int p = 0; p < count; p++)
        {
            float pz = wz - cell * 0.5f + (p + 0.5f) * (cell / count);
            AddBox(plankMb, new Vector3(wx, baseY + ForestGameTuning.BridgeDeckY, pz), Vector3.right, Vector3.forward, Vector3.up,
                cell * 0.98f, ForestGameTuning.BridgePlankThickness, plankDepth, 0.5f);
        }

        // Longitudinal support beams below deck.
        foreach (float side in new[] { -0.36f, 0.36f })
            AddBox(beamMb, new Vector3(wx + side * cell, baseY + ForestGameTuning.BridgeStringerY, wz), Vector3.right, Vector3.forward, Vector3.up,
                0.12f, 0.16f, cell, 0.5f);

        // Side rails along exposed west/east edges (bridges run north-south across east-west waterways).
        if (map.At(x - 1, z) != ForestGround.Bridge)
            AddBridgeSideRail(beamMb, wx - cell * 0.45f, baseY, wz, cell, (x + z) % 2 == 0);
        if (map.At(x + 1, z) != ForestGround.Bridge)
            AddBridgeSideRail(beamMb, wx + cell * 0.45f, baseY, wz, cell, (x + z) % 2 == 0);
    }

    static void AddBridgeSideRail(MeshBuilder mb, float railX, float baseY, float wz, float cell, bool withPost)
    {
        float rw = ForestGameTuning.BridgeRailWidth;
        if (withPost)
            AddBox(mb, new Vector3(railX, baseY + ForestGameTuning.BridgeRailPostHeight * 0.5f, wz), Vector3.right, Vector3.forward, Vector3.up,
                rw * 1.25f, ForestGameTuning.BridgeRailPostHeight, rw * 1.25f, 0.8f);
        AddBox(mb, new Vector3(railX, baseY + ForestGameTuning.BridgeRailLowY, wz), Vector3.right, Vector3.forward, Vector3.up, rw, rw, cell, 0.8f);
        AddBox(mb, new Vector3(railX, baseY + ForestGameTuning.BridgeRailHighY, wz), Vector3.right, Vector3.forward, Vector3.up, rw, rw, cell, 0.8f);
    }

    static void AddFenceRailsAndFallbackPost(ForestMap map, int x, int z, bool hasPostProp, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var nav = map.Nav;
        var (wx, wz) = nav.CellToWorld(x, z);
        float baseY = nav.Relief ? Relief.GroundHeight(nav, wx, wz) : 0f;
        var mb = bucket(pal.DarkWood);
        float cell = nav.CellSize;

        if (!hasPostProp && map.At(x - 1, z) != ForestGround.Fence && map.At(x + 1, z) != ForestGround.Fence
            && map.At(x, z - 1) != ForestGround.Fence && map.At(x, z + 1) != ForestGround.Fence)
        {
            AddBox(mb, new Vector3(wx, baseY + ForestGameTuning.FencePostHeight * 0.5f, wz), Vector3.right, Vector3.forward, Vector3.up,
                ForestGameTuning.FencePostWidth, ForestGameTuning.FencePostHeight, ForestGameTuning.FencePostWidth, 0.8f);
        }

        if (map.At(x + 1, z) == ForestGround.Fence)
        {
            float railY = nav.Relief ? Relief.GroundHeight(nav, wx + cell * 0.5f, wz) : 0f;
            AddBox(mb, new Vector3(wx + cell * 0.5f, railY + ForestGameTuning.FenceRailLowY, wz), Vector3.right, Vector3.forward, Vector3.up,
                cell, ForestGameTuning.FenceRailHeight, ForestGameTuning.FenceRailThick, 0.8f);
            AddBox(mb, new Vector3(wx + cell * 0.5f, railY + ForestGameTuning.FenceRailHighY, wz), Vector3.right, Vector3.forward, Vector3.up,
                cell, ForestGameTuning.FenceRailHeight, ForestGameTuning.FenceRailThick, 0.8f);
        }
        if (map.At(x, z + 1) == ForestGround.Fence)
        {
            float railY = nav.Relief ? Relief.GroundHeight(nav, wx, wz + cell * 0.5f) : 0f;
            AddBox(mb, new Vector3(wx, railY + ForestGameTuning.FenceRailLowY, wz + cell * 0.5f), Vector3.right, Vector3.forward, Vector3.up,
                ForestGameTuning.FenceRailThick, ForestGameTuning.FenceRailHeight, cell, 0.8f);
            AddBox(mb, new Vector3(wx, railY + ForestGameTuning.FenceRailHighY, wz + cell * 0.5f), Vector3.right, Vector3.forward, Vector3.up,
                ForestGameTuning.FenceRailThick, ForestGameTuning.FenceRailHeight, cell, 0.8f);
        }
    }

    static void AddFencePost(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = nav.Relief ? Relief.GroundHeight(nav, wx, wz) : 0f;
        float h = ForestGameTuning.FencePostHeight * prop.Scale;
        float w = ForestGameTuning.FencePostWidth;
        var mb = bucket(pal.DarkWood);
        AddBox(mb, new Vector3(wx, baseY + h * 0.5f, wz), Vector3.right, Vector3.forward, Vector3.up, w, h, w, 0.8f);
    }

    // ---------- Procedural site buildings (reading size and facing directly from ForestProp) ----------

    static void GetPropFrame(CaveMap nav, ForestProp prop, float inset,
        out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float localW, out float localD)
    {
        SiteCatalog.PropBounds(prop, out int minX, out int maxX, out int minZ, out int maxZ);
        var (wMinX, wMinZ) = nav.CellToWorld(minX, minZ);
        var (wMaxX, wMaxZ) = nav.CellToWorld(maxX, maxZ);
        float cx = (wMinX + wMaxX) * 0.5f;
        float cz = (wMinZ + wMaxZ) * 0.5f;
        float baseY = Relief.GroundHeight(nav, cx, cz);
        origin = new Vector3(cx, baseY, cz);

        float spanX = Mathf.Max(ForestGameTuning.MinBuildingFootprint, (maxX - minX + 1) * nav.CellSize - inset);
        float spanZ = Mathf.Max(ForestGameTuning.MinBuildingFootprint, (maxZ - minZ + 1) * nav.CellSize - inset);

        rot = Quaternion.Euler(0f, prop.Turn, 0f);
        right = rot * Vector3.right;
        forward = rot * Vector3.forward;
        bool rotatedQuarter = Mathf.Abs(forward.x) > 0.5f;
        localW = rotatedQuarter ? spanZ : spanX;
        localD = rotatedQuarter ? spanX : spanZ;
    }

    // Timber-and-plaster farmhouse generalised to cottages, regular houses, and two-story manor houses.
    static void AddHouse(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.HouseInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float houseW, out float houseD);
        float halfW = houseW * 0.5f, halfD = houseD * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        bool isManor = prop.Kind == ForestPropKind.House && Math.Max(prop.Width, prop.Depth) >= ForestGameTuning.ManorHouseMinSpan;
        bool isCottage = prop.Kind == ForestPropKind.Cottage;

        float plinthH = ForestGameTuning.HousePlinthHeight;
        float wallH = isManor ? ForestGameTuning.ManorWallHeight
            : (isCottage ? ForestGameTuning.CottageWallHeight : ForestGameTuning.HouseWallHeight);
        float wallTop = plinthH + wallH;

        var stoneMb = bucket(pal.Stone);
        var plasterMb = bucket(pal.Plaster);
        var frameMb = bucket(pal.DarkWood);
        var roofMb = bucket(pal.Roof);
        var plankMb = bucket(pal.Planks);
        var winMb = bucket(pal.Window);

        float doorW = isManor ? ForestGameTuning.ManorDoorWidth : ForestGameTuning.HouseDoorWidth;
        float doorH = isManor ? ForestGameTuning.ManorDoorHeight : ForestGameTuning.HouseDoorHeight;

        // Stone plinth and doorway step.
        AddBox(stoneMb, ToWorld(0f, plinthH * 0.5f, 0f), right, forward, Vector3.up,
            houseW + ForestGameTuning.HousePlinthPad, plinthH, houseD + ForestGameTuning.HousePlinthPad, 0.5f);
        AddBox(stoneMb, ToWorld(0f, plinthH * 0.45f, halfD + 0.24f), right, forward, Vector3.up,
            doorW + 0.34f, plinthH * 0.9f, 0.42f, 0.5f);

        // Plaster main walls.
        AddBox(plasterMb, ToWorld(0f, plinthH + wallH * 0.5f, 0f), right, forward, Vector3.up, houseW, wallH, houseD, 0.5f);

        // Timber corner posts, sill/eave plates, optional mid-story belt, and spaced wall studs.
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                AddBox(frameMb, ToWorld(sx * (halfW - 0.06f), plinthH + wallH * 0.5f, sz * (halfD - 0.06f)), right, forward, Vector3.up,
                    0.20f, wallH, 0.20f, 0.8f);
        AddBox(frameMb, ToWorld(0f, plinthH + 0.08f, 0f), right, forward, Vector3.up, houseW + 0.06f, 0.16f, houseD + 0.06f, 0.8f);
        AddBox(frameMb, ToWorld(0f, wallTop - 0.08f, 0f), right, forward, Vector3.up, houseW + 0.06f, 0.18f, houseD + 0.06f, 0.8f);
        if (isManor)
            AddBox(frameMb, ToWorld(0f, plinthH + wallH * ForestGameTuning.ManorUpperFloorRatio, 0f), right, forward, Vector3.up,
                houseW + 0.08f, 0.18f, houseD + 0.08f, 0.8f);

        int frontBays = Math.Max(1, Mathf.FloorToInt(houseW / ForestGameTuning.HouseStudSpacing));
        for (int b = 1; b < frontBays; b++)
        {
            float lx = -halfW + houseW * b / frontBays;
            if (Mathf.Abs(lx) > doorW * 0.65f)
                AddBox(frameMb, ToWorld(lx, plinthH + wallH * 0.5f, halfD + 0.01f), right, forward, Vector3.up, 0.14f, wallH, 0.08f, 0.8f);
            AddBox(frameMb, ToWorld(lx, plinthH + wallH * 0.5f, -halfD - 0.01f), right, forward, Vector3.up, 0.14f, wallH, 0.08f, 0.8f);
        }
        int sideBays = Math.Max(2, Mathf.FloorToInt(houseD / ForestGameTuning.HouseStudSpacing));
        for (int b = 1; b < sideBays; b++)
        {
            float lz = -halfD + houseD * b / sideBays;
            foreach (float sx in new[] { -1f, 1f })
                AddBox(frameMb, ToWorld(sx * (halfW + 0.01f), plinthH + wallH * 0.5f, lz), right, forward, Vector3.up, 0.08f, wallH, 0.16f, 0.8f);
        }

        // Framed wooden door on the front (+Z) face.
        AddBox(plankMb, ToWorld(0f, plinthH + doorH * 0.5f, halfD + 0.02f), right, forward, Vector3.up, doorW, doorH, 0.08f, 0.6f);
        foreach (float sx in new[] { -(doorW * 0.5f + 0.05f), doorW * 0.5f + 0.05f })
            AddBox(frameMb, ToWorld(sx, plinthH + doorH * 0.5f + 0.02f, halfD + 0.04f), right, forward, Vector3.up, 0.12f, doorH + 0.04f, 0.12f, 0.8f);
        AddBox(frameMb, ToWorld(0f, plinthH + doorH + 0.08f, halfD + 0.04f), right, forward, Vector3.up, doorW + 0.30f, 0.14f, 0.14f, 0.8f);
        if (isManor)
            AddBox(frameMb, ToWorld(0f, plinthH + doorH * 0.5f, halfD + 0.04f), right, forward, Vector3.up, 0.10f, doorH, 0.08f, 0.8f);

        // Windows along front, rear, and side walls (two rows for manor houses, one row for regular/cottages).
        float[] winRows = isManor
            ? new[] { plinthH + ForestGameTuning.HouseWindowRowY, plinthH + wallH * ForestGameTuning.ManorUpperFloorRatio + ForestGameTuning.ManorUpperWindowOffsetY }
            : new[] { plinthH + Mathf.Min(ForestGameTuning.HouseWindowRowY, wallH * 0.54f) };

        int frontWinCount = Math.Max(2, Mathf.FloorToInt(houseW / ForestGameTuning.HouseWindowSpacing));
        int sideWinCount = Math.Max(1, Mathf.FloorToInt(houseD / ForestGameTuning.HouseWindowSpacing));
        float winW = ForestGameTuning.HouseWindowWidth;
        float winH = ForestGameTuning.HouseWindowHeight;

        for (int r = 0; r < winRows.Length; r++)
        {
            float wy = winRows[r];
            for (int wIdx = 0; wIdx < frontWinCount; wIdx++)
            {
                float lx = -halfW + (wIdx + 0.5f) * (houseW / frontWinCount);
                if (r == 0 && Mathf.Abs(lx) < doorW * 0.5f + ForestGameTuning.HouseDoorClearance * 0.55f) continue;
                if (Mathf.Abs(lx) + winW * 0.6f > halfW - 0.12f) continue;
                AddBox(winMb, ToWorld(lx, wy, halfD + 0.02f), right, forward, Vector3.up, winW, winH, 0.06f, 1f);
                AddBox(frameMb, ToWorld(lx, wy - winH * 0.5f - 0.04f, halfD + 0.05f), right, forward, Vector3.up, winW + 0.16f, 0.10f, 0.12f, 0.8f);
            }
            for (int wIdx = 0; wIdx < frontWinCount; wIdx++)
            {
                float lx = -halfW + (wIdx + 0.5f) * (houseW / frontWinCount);
                if (Mathf.Abs(lx) + winW * 0.6f > halfW - 0.12f) continue;
                AddBox(winMb, ToWorld(lx, wy, -halfD - 0.02f), right, forward, Vector3.up, winW, winH, 0.06f, 1f);
                AddBox(frameMb, ToWorld(lx, wy - winH * 0.5f - 0.04f, -halfD - 0.05f), right, forward, Vector3.up, winW + 0.16f, 0.10f, 0.12f, 0.8f);
            }
            foreach (float side in new[] { -1f, 1f })
                for (int wIdx = 0; wIdx < sideWinCount; wIdx++)
                {
                    float lz = -halfD + (wIdx + 0.5f) * (houseD / sideWinCount);
                    if (Mathf.Abs(lz) + winW * 0.6f > halfD - 0.12f) continue;
                    AddBox(winMb, ToWorld(side * (halfW + 0.02f), wy, lz), right, forward, Vector3.up, 0.06f, winH, winW, 1f);
                    AddBox(frameMb, ToWorld(side * (halfW + 0.05f), wy - winH * 0.5f - 0.04f, lz), right, forward, Vector3.up, 0.12f, 0.10f, winW + 0.16f, 0.8f);
                }
        }

        // Pitched shingle roof along local X (gables on left/right, slopes toward front/back).
        float pitch = ForestGameTuning.HouseRoofPitchDeg;
        float rad = pitch * Mathf.Deg2Rad;
        float over = ForestGameTuning.HouseRoofOverhang;
        float thick = ForestGameTuning.HouseRoofThickness;
        float rise = halfD * Mathf.Tan(rad);
        float slopeLen = (halfD + over) / Mathf.Cos(rad);
        float ridgeLen = houseW + over * 2f;

        foreach (float side in new[] { -1f, 1f })
        {
            Quaternion slopeRot = rot * Quaternion.Euler(side * pitch, 0f, 0f);
            Vector3 sx = slopeRot * Vector3.right;
            Vector3 sy = slopeRot * Vector3.up;
            Vector3 sz = slopeRot * Vector3.forward;
            Vector3 mid = ToWorld(0f, wallTop + (rise - over * Mathf.Tan(rad)) * 0.5f, side * (halfD + over) * 0.5f) + sy * (thick * 0.5f);
            AddBox(roofMb, mid, sx, sz, sy, ridgeLen, thick, slopeLen, 0.5f);
        }
        AddBox(roofMb, ToWorld(0f, wallTop + rise + thick * 0.7f, 0f), right, forward, Vector3.up, ridgeLen + 0.06f, 0.14f, 0.30f, 0.5f);

        // Triangular plaster gables on the two end walls.
        foreach (float side in new[] { -1f, 1f })
            AddGableTriangle(plasterMb, ToWorld(side * halfW, wallTop, -halfD), ToWorld(side * halfW, wallTop, halfD),
                ToWorld(side * halfW, wallTop + rise, 0f), right * side, side > 0f, houseD, rise);

        // Stone chimney(s) rising through the rear slope.
        if (isManor)
        {
            foreach (float sx in new[] { -halfW * 0.56f, halfW * 0.56f })
                AddBox(stoneMb, ToWorld(sx, wallTop + rise * 0.68f, -halfD * 0.32f), right, forward, Vector3.up,
                    0.70f, rise * 1.15f + 0.65f, 0.70f, 0.5f);
        }
        else
        {
            AddBox(stoneMb, ToWorld(halfW * 0.52f, wallTop + rise * 0.65f, -halfD * 0.35f), right, forward, Vector3.up,
                0.55f, rise * 1.15f + 0.5f, 0.55f, 0.5f);
        }
    }

    // Timber barn with plank walls, tall double doors, and a big steep pitched roof.
    static void AddBarn(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.BarnInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float barnW, out float barnD);
        float halfW = barnW * 0.5f, halfD = barnD * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float plinthH = ForestGameTuning.HousePlinthHeight;
        float wallH = ForestGameTuning.BarnWallHeight;
        float wallTop = plinthH + wallH;

        var stoneMb = bucket(pal.Stone);
        var plankMb = bucket(pal.Planks);
        var frameMb = bucket(pal.DarkWood);
        var roofMb = bucket(pal.Roof);

        // Stone foundation and plank main body.
        AddBox(stoneMb, ToWorld(0f, plinthH * 0.5f, 0f), right, forward, Vector3.up, barnW + 0.14f, plinthH, barnD + 0.14f, 0.5f);
        AddBox(plankMb, ToWorld(0f, plinthH + wallH * 0.5f, 0f), right, forward, Vector3.up, barnW, wallH, barnD, 0.5f);

        // Heavy dark-wood corner posts, horizontal timber rails, and side buttress posts.
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                AddBox(frameMb, ToWorld(sx * (halfW - 0.06f), plinthH + wallH * 0.5f, sz * (halfD - 0.06f)), right, forward, Vector3.up,
                    0.24f, wallH, 0.24f, 0.8f);
        AddBox(frameMb, ToWorld(0f, plinthH + 0.10f, 0f), right, forward, Vector3.up, barnW + 0.08f, 0.18f, barnD + 0.08f, 0.8f);
        AddBox(frameMb, ToWorld(0f, wallTop - 0.10f, 0f), right, forward, Vector3.up, barnW + 0.08f, 0.20f, barnD + 0.08f, 0.8f);
        int bays = Math.Max(2, Mathf.FloorToInt(barnW / ForestGameTuning.HouseStudSpacing));
        for (int b = 1; b < bays; b++)
        {
            float lx = -halfW + barnW * b / bays;
            AddBox(frameMb, ToWorld(lx, plinthH + wallH * 0.5f, -halfD - 0.02f), right, forward, Vector3.up, 0.18f, wallH, 0.10f, 0.8f);
        }
        int sideBays = Math.Max(2, Mathf.FloorToInt(barnD / ForestGameTuning.HouseStudSpacing));
        for (int b = 1; b < sideBays; b++)
        {
            float lz = -halfD + barnD * b / sideBays;
            foreach (float sx in new[] { -1f, 1f })
                AddBox(frameMb, ToWorld(sx * (halfW + 0.02f), plinthH + wallH * 0.5f, lz), right, forward, Vector3.up, 0.10f, wallH, 0.18f, 0.8f);
        }

        // Tall double barn doors on the front (+Z) face with frame and cross-bracing.
        float doorW = Mathf.Min(ForestGameTuning.BarnDoorMaxWidth, barnW * ForestGameTuning.BarnDoorWidthRatio);
        float doorH = ForestGameTuning.BarnDoorHeight;
        float leafW = doorW * 0.5f - 0.04f;
        foreach (float side in new[] { -1f, 1f })
        {
            float lx = side * (leafW * 0.5f + 0.03f);
            AddBox(plankMb, ToWorld(lx, plinthH + doorH * 0.5f, halfD + 0.04f), right, forward, Vector3.up, leafW, doorH, 0.10f, 0.6f);
            AddBox(frameMb, ToWorld(lx, plinthH + doorH * 0.5f, halfD + 0.09f), right, forward, Vector3.up, leafW - 0.08f, 0.12f, 0.06f, 0.8f);
            AddBox(frameMb, ToWorld(lx, plinthH + 0.22f, halfD + 0.09f), right, forward, Vector3.up, leafW - 0.08f, 0.12f, 0.06f, 0.8f);
            AddBox(frameMb, ToWorld(lx, plinthH + doorH - 0.22f, halfD + 0.09f), right, forward, Vector3.up, leafW - 0.08f, 0.12f, 0.06f, 0.8f);
        }
        foreach (float sx in new[] { -(doorW * 0.5f + 0.08f), doorW * 0.5f + 0.08f })
            AddBox(frameMb, ToWorld(sx, plinthH + doorH * 0.5f + 0.04f, halfD + 0.06f), right, forward, Vector3.up, 0.16f, doorH + 0.08f, 0.16f, 0.8f);
        AddBox(frameMb, ToWorld(0f, plinthH + doorH + 0.10f, halfD + 0.06f), right, forward, Vector3.up, doorW + 0.36f, 0.18f, 0.18f, 0.8f);
        AddBox(frameMb, ToWorld(0f, plinthH + doorH * 0.5f, halfD + 0.08f), right, forward, Vector3.up, 0.10f, doorH, 0.10f, 0.8f);

        // Big steep pitched roof with generous overhang and plank gables.
        float pitch = ForestGameTuning.BarnRoofPitchDeg;
        float rad = pitch * Mathf.Deg2Rad;
        float over = ForestGameTuning.BarnRoofOverhang;
        float thick = ForestGameTuning.HouseRoofThickness;
        float rise = halfD * Mathf.Tan(rad);
        float slopeLen = (halfD + over) / Mathf.Cos(rad);
        float ridgeLen = barnW + over * 2f;

        foreach (float side in new[] { -1f, 1f })
        {
            Quaternion slopeRot = rot * Quaternion.Euler(side * pitch, 0f, 0f);
            Vector3 sx = slopeRot * Vector3.right;
            Vector3 sy = slopeRot * Vector3.up;
            Vector3 sz = slopeRot * Vector3.forward;
            Vector3 mid = ToWorld(0f, wallTop + (rise - over * Mathf.Tan(rad)) * 0.5f, side * (halfD + over) * 0.5f) + sy * (thick * 0.5f);
            AddBox(roofMb, mid, sx, sz, sy, ridgeLen, thick, slopeLen, 0.5f);
        }
        AddBox(roofMb, ToWorld(0f, wallTop + rise + thick * 0.7f, 0f), right, forward, Vector3.up, ridgeLen + 0.08f, 0.16f, 0.34f, 0.5f);

        foreach (float side in new[] { -1f, 1f })
            AddGableTriangle(plankMb, ToWorld(side * halfW, wallTop, -halfD), ToWorld(side * halfW, wallTop, halfD),
                ToWorld(side * halfW, wallTop + rise, 0f), right * side, side > 0f, barnD, rise);
    }

    // Low open-front wooden stable with posts, stall dividers, and a sloped lean-to roof.
    static void AddStable(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.StableInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float stableW, out float stableD);
        float halfW = stableW * 0.5f, halfD = stableD * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float baseH = ForestGameTuning.StableBaseHeight;
        float backH = ForestGameTuning.StableBackWallHeight;
        float frontH = ForestGameTuning.StableFrontHeight;
        float wt = ForestGameTuning.StableWallThick;
        float postSz = ForestGameTuning.StablePostSize;

        var stoneMb = bucket(pal.Stone);
        var plankMb = bucket(pal.Planks);
        var frameMb = bucket(pal.DarkWood);
        var roofMb = bucket(pal.Roof);

        // Cobble pad, solid back wall (-Z), and side walls (+/-X).
        AddBox(stoneMb, ToWorld(0f, baseH * 0.5f, 0f), right, forward, Vector3.up, stableW, baseH, stableD, 0.5f);
        AddBox(plankMb, ToWorld(0f, baseH + backH * 0.5f, -halfD + wt * 0.5f), right, forward, Vector3.up, stableW, backH, wt, 0.6f);
        float midWallH = (backH + frontH) * 0.5f;
        foreach (float side in new[] { -1f, 1f })
            AddBox(plankMb, ToWorld(side * (halfW - wt * 0.5f), baseH + midWallH * 0.5f, 0f), right, forward, Vector3.up, wt, midWallH, stableD, 0.6f);

        // Open front (+Z) row of timber posts, eave beam, and interior half-height stall dividers.
        int bays = Math.Max(2, Mathf.RoundToInt(stableW / ForestGameTuning.StablePostSpacing));
        for (int i = 0; i <= bays; i++)
        {
            float lx = -halfW + postSz * 0.5f + (stableW - postSz) * i / bays;
            AddBox(frameMb, ToWorld(lx, baseH + frontH * 0.5f, halfD - postSz * 0.5f), right, forward, Vector3.up, postSz, frontH, postSz, 0.8f);
            if (i > 0 && i < bays)
            {
                AddBox(frameMb, ToWorld(lx, baseH + ForestGameTuning.StableStallRailY * 0.5f, -0.15f), right, forward, Vector3.up,
                    0.10f, ForestGameTuning.StableStallRailY, stableD - wt - postSz, 0.8f);
            }
        }
        AddBox(frameMb, ToWorld(0f, baseH + frontH - 0.10f, halfD - postSz * 0.5f), right, forward, Vector3.up, stableW, 0.18f, postSz + 0.04f, 0.8f);
        AddBox(frameMb, ToWorld(0f, baseH + backH - 0.10f, -halfD + wt * 0.5f), right, forward, Vector3.up, stableW, 0.16f, wt + 0.04f, 0.8f);

        // Single-slope lean-to roof higher at the open front (+Z) sloping down to the back (-Z).
        float over = ForestGameTuning.StableRoofOverhang;
        float pitchRad = Mathf.Atan2(frontH - backH, stableD);
        float pitchDeg = pitchRad * Mathf.Rad2Deg;
        float slopeLen = (stableD + over * 2f) / Mathf.Cos(pitchRad);
        Quaternion slopeRot = rot * Quaternion.Euler(-pitchDeg, 0f, 0f);
        Vector3 sx = slopeRot * Vector3.right;
        Vector3 sy = slopeRot * Vector3.up;
        Vector3 sz = slopeRot * Vector3.forward;
        Vector3 roofMid = ToWorld(0f, baseH + midWallH + ForestGameTuning.HouseRoofThickness * 0.5f, 0f);
        AddBox(roofMb, roofMid, sx, sz, sy, stableW + over * 2f, ForestGameTuning.HouseRoofThickness, slopeLen, 0.5f);
    }

    // Tapered stone-and-plaster windmill tower with conical roof and four wooden sails.
    static void AddMill(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.MillInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float millW, out float millD);
        float radius = Mathf.Min(millW, millD) * 0.5f;
        float yawRad = prop.Turn * Mathf.Deg2Rad;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float plinthH = ForestGameTuning.MillPlinthHeight;
        float stoneH = ForestGameTuning.MillStoneTierHeight;
        float plasterH = ForestGameTuning.MillPlasterTierHeight;
        float rPlinth = radius;
        float rBase = radius * ForestGameTuning.MillBaseRadiusRatio;
        float rMid = radius * ForestGameTuning.MillMidRadiusRatio;
        float rTop = radius * ForestGameTuning.MillTopRadiusRatio;
        int sides = ForestGameTuning.MillSides;

        var stoneMb = bucket(pal.Stone);
        var plasterMb = bucket(pal.Plaster);
        var frameMb = bucket(pal.DarkWood);
        var plankMb = bucket(pal.Planks);
        var roofMb = bucket(pal.Roof);
        var winMb = bucket(pal.Window);

        // Stone base plinth, lower tapered stone tier, upper tapered plaster tier, and timber rings.
        AddTaperedPrism(stoneMb, origin, rPlinth, rPlinth * 0.96f, plinthH, sides, yawRad);
        AddTaperedPrism(stoneMb, origin + Vector3.up * plinthH, rBase, rMid, stoneH, sides, yawRad);
        float midY = plinthH + stoneH;
        AddTaperedPrism(plasterMb, origin + Vector3.up * midY, rMid, rTop, plasterH, sides, yawRad);
        AddTaperedPrism(frameMb, origin + Vector3.up * (midY - 0.10f), rMid + 0.08f, rMid + 0.08f, 0.20f, sides, yawRad);
        float eaveY = midY + plasterH;
        AddTaperedPrism(frameMb, origin + Vector3.up * (eaveY - 0.14f), rTop + 0.10f, rTop + 0.10f, 0.22f, sides, yawRad);

        // Conical shingled roof and wooden finial.
        AddCone(roofMb, origin + Vector3.up * (eaveY - 0.05f), rTop + ForestGameTuning.MillRoofOverhang,
            ForestGameTuning.MillRoofHeight, sides, yawRad);
        AddBox(frameMb, ToWorld(0f, eaveY + ForestGameTuning.MillRoofHeight + 0.22f, 0f), right, forward, Vector3.up, 0.16f, 0.55f, 0.16f, 0.8f);

        // Ground doorway on front (+Z) face and upper tower windows.
        AddBox(stoneMb, ToWorld(0f, plinthH * 0.5f, rBase + 0.16f), right, forward, Vector3.up, 1.35f, plinthH, 0.45f, 0.5f);
        AddBox(plankMb, ToWorld(0f, plinthH + 0.98f, rBase - 0.06f), right, forward, Vector3.up, 0.96f, 1.96f, 0.24f, 0.6f);
        AddBox(frameMb, ToWorld(0f, plinthH + 2.02f, rBase - 0.04f), right, forward, Vector3.up, 1.20f, 0.14f, 0.28f, 0.8f);
        foreach (float side in new[] { -1f, 1f })
            AddBox(winMb, ToWorld(side * (rMid * 0.92f), midY + plasterH * 0.42f, 0f), right, forward, Vector3.up, 0.14f, 0.72f, 0.56f, 1f);

        // Wooden hub axle and four angled wooden lattice sails on the front (+Z) face.
        float axleY = ForestGameTuning.MillAxleY;
        float axleZ = rTop + ForestGameTuning.MillAxleStickOut;
        AddBox(frameMb, ToWorld(0f, axleY, axleZ * 0.55f), right, forward, Vector3.up, 0.34f, 0.34f, axleZ + 0.35f, 0.8f);
        AddBox(frameMb, ToWorld(0f, axleY, axleZ), right, forward, Vector3.up, 0.46f, 0.46f, 0.34f, 0.8f);

        float sailLen = ForestGameTuning.MillSailLength;
        float sailW = ForestGameTuning.MillSailWidth;
        int slats = ForestGameTuning.MillSailSlats;
        for (int s = 0; s < ForestGameTuning.MillSailCount; s++)
        {
            float ang = (ForestGameTuning.MillSailStartAngleDeg + s * ForestGameTuning.MillSailStepAngleDeg) * Mathf.Deg2Rad;
            Vector3 armDir = (right * Mathf.Cos(ang) + Vector3.up * Mathf.Sin(ang)).normalized;
            Vector3 latDir = (-right * Mathf.Sin(ang) + Vector3.up * Mathf.Cos(ang)).normalized;
            Vector3 hubPos = ToWorld(0f, axleY, axleZ + 0.08f);

            // Main spar.
            AddBox(frameMb, hubPos + armDir * (sailLen * 0.5f), armDir, forward, latDir, sailLen, 0.12f, 0.12f, 0.8f);
            // Outer lattice rail.
            float latticeStart = sailLen * 0.24f;
            float latticeSpan = sailLen - latticeStart;
            AddBox(plankMb, hubPos + armDir * (latticeStart + latticeSpan * 0.5f) + latDir * (sailW * 0.85f),
                armDir, forward, latDir, latticeSpan, 0.07f, 0.06f, 0.8f);
            // Cross slats.
            for (int k = 0; k < slats; k++)
            {
                float d = latticeStart + latticeSpan * (k + 0.5f) / slats;
                AddBox(plankMb, hubPos + armDir * d + latDir * (sailW * 0.45f),
                    armDir, forward, latDir, 0.14f, sailW * 0.85f, 0.05f, 0.8f);
            }
        }
    }

    // Stone-ring village well with water recess, two timber posts, windlass, and small pitched roof.
    static void AddWell(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.WellInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float wellW, out float wellD);
        float span = Mathf.Min(wellW, wellD);
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        var stoneMb = bucket(pal.Stone);
        var frameMb = bucket(pal.DarkWood);
        var plankMb = bucket(pal.Planks);
        var roofMb = bucket(pal.Roof);
        var waterMb = bucket(pal.WellWater);

        float apronH = ForestGameTuning.WellApronHeight;
        AddBox(stoneMb, ToWorld(0f, apronH * 0.5f, 0f), right, forward, Vector3.up, wellW, apronH, wellD, 0.5f);

        // Octagonal stone ring built from thick wall blocks around a water core.
        float outerR = span * ForestGameTuning.WellOuterRadiusRatio;
        float innerR = span * ForestGameTuning.WellInnerRadiusRatio;
        float midR = (outerR + innerR) * 0.5f;
        float rimThick = outerR - innerR;
        float rimH = ForestGameTuning.WellRimHeight;
        int segs = ForestGameTuning.WellRingSegments;
        float segLen = 2f * outerR * Mathf.Sin(Mathf.PI / segs) + 0.05f;
        for (int s = 0; s < segs; s++)
        {
            float ang = 2f * Mathf.PI * s / segs;
            Vector3 radial = right * Mathf.Cos(ang) + forward * Mathf.Sin(ang);
            Vector3 tangent = -right * Mathf.Sin(ang) + forward * Mathf.Cos(ang);
            AddBox(stoneMb, origin + radial * midR + Vector3.up * (apronH + rimH * 0.5f),
                radial, tangent, Vector3.up, rimThick, rimH, segLen, 0.6f);
        }
        AddTaperedPrism(waterMb, origin + Vector3.up * apronH, innerR + 0.04f, innerR + 0.04f,
            ForestGameTuning.WellWaterY, segs, 0f);

        // Two posts, windlass roller, and small pitched roof.
        float postX = outerR - ForestGameTuning.WellPostSize * 0.4f;
        float postH = ForestGameTuning.WellPostHeight;
        foreach (float side in new[] { -1f, 1f })
            AddBox(frameMb, ToWorld(side * postX, apronH + postH * 0.5f, 0f), right, forward, Vector3.up,
                ForestGameTuning.WellPostSize, postH, ForestGameTuning.WellPostSize, 0.8f);
        AddBox(plankMb, ToWorld(0f, apronH + ForestGameTuning.WellWindlassY, 0f), right, forward, Vector3.up,
            postX * 2f, 0.14f, 0.14f, 0.8f);

        float roofBaseY = apronH + postH;
        float halfSpan = outerR + ForestGameTuning.WellRoofOverhang;
        float pitch = ForestGameTuning.WellRoofPitchDeg;
        float rad = pitch * Mathf.Deg2Rad;
        float rise = halfSpan * Mathf.Tan(rad);
        float slopeLen = halfSpan / Mathf.Cos(rad);
        float ridgeLen = (postX + ForestGameTuning.WellRoofOverhang) * 2f;
        foreach (float side in new[] { -1f, 1f })
        {
            Quaternion slopeRot = rot * Quaternion.Euler(side * pitch, 0f, 0f);
            Vector3 sx = slopeRot * Vector3.right;
            Vector3 sy = slopeRot * Vector3.up;
            Vector3 sz = slopeRot * Vector3.forward;
            Vector3 mid = ToWorld(0f, roofBaseY + rise * 0.5f, side * halfSpan * 0.5f) + sy * 0.05f;
            AddBox(roofMb, mid, sx, sz, sy, ridgeLen, 0.10f, slopeLen, 0.5f);
        }
        AddBox(frameMb, ToWorld(0f, roofBaseY + rise + 0.06f, 0f), right, forward, Vector3.up, ridgeLen + 0.04f, 0.12f, 0.18f, 0.8f);

        // A scanned bucket on a corner of the apron, outside the stone ring.
        float diagonal = (outerR + ForestGameTuning.WellBucketGap) * Mathf.Sqrt(0.5f);
        float margin = ForestGameTuning.WellBucketEdgeMargin;
        if (scannedRoot)
            ScannedProps.Spawn(scannedRoot, "wooden_bucket_01",
                ToWorld(Mathf.Min(diagonal, wellW * 0.5f - margin), apronH, Mathf.Min(diagonal, wellD * 0.5f - margin)),
                Hash01(prop.X * 31, prop.Z * 57) * 360f, ForestGameTuning.WellBucketHeight, ScannedProps.Fit.Height);
    }

    // Small plank hut with sloped shed roof and front wooden door.
    static void AddShed(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.ShedInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float shedW, out float shedD);
        float halfW = shedW * 0.5f, halfD = shedD * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float plinthH = ForestGameTuning.ShedPlinthHeight;
        float backH = ForestGameTuning.ShedBackHeight;
        float frontH = ForestGameTuning.ShedFrontHeight;
        float avgH = (backH + frontH) * 0.5f;

        var stoneMb = bucket(pal.Stone);
        var plankMb = bucket(pal.Planks);
        var frameMb = bucket(pal.DarkWood);
        var roofMb = bucket(pal.Roof);

        AddBox(stoneMb, ToWorld(0f, plinthH * 0.5f, 0f), right, forward, Vector3.up, shedW + 0.08f, plinthH, shedD + 0.08f, 0.5f);
        AddBox(plankMb, ToWorld(0f, plinthH + backH * 0.5f, 0f), right, forward, Vector3.up, shedW, backH, shedD, 0.6f);
        // Front fascia strip and side roof-slope wedges up to higher front eave.
        float diffH = frontH - backH;
        AddBox(plankMb, ToWorld(0f, plinthH + backH + diffH * 0.5f, halfD - 0.10f), right, forward, Vector3.up, shedW, diffH, 0.20f, 0.6f);
        foreach (float side in new[] { -1f, 1f })
            AddGableTriangle(plankMb, ToWorld(side * halfW, plinthH + backH, -halfD), ToWorld(side * halfW, plinthH + backH, halfD),
                ToWorld(side * halfW, plinthH + frontH, halfD), right * side, side > 0f, shedD, diffH);

        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                float h = sz > 0f ? frontH : backH;
                AddBox(frameMb, ToWorld(sx * (halfW - 0.05f), plinthH + h * 0.5f, sz * (halfD - 0.05f)), right, forward, Vector3.up, 0.16f, h, 0.16f, 0.8f);
            }

        // Front door.
        float doorW = ForestGameTuning.ShedDoorWidth;
        float doorH = ForestGameTuning.ShedDoorHeight;
        AddBox(frameMb, ToWorld(0f, plinthH + doorH * 0.5f, halfD + 0.03f), right, forward, Vector3.up, doorW, doorH, 0.08f, 0.6f);
        AddBox(plankMb, ToWorld(0f, plinthH + doorH * 0.5f, halfD + 0.05f), right, forward, Vector3.up, doorW - 0.14f, doorH - 0.12f, 0.05f, 0.6f);

        // Sloped shed roof.
        float over = ForestGameTuning.ShedRoofOverhang;
        float pitchRad = Mathf.Atan2(diffH, shedD);
        float slopeLen = (shedD + over * 2f) / Mathf.Cos(pitchRad);
        Quaternion slopeRot = rot * Quaternion.Euler(-pitchRad * Mathf.Rad2Deg, 0f, 0f);
        Vector3 sx2 = slopeRot * Vector3.right;
        Vector3 sy2 = slopeRot * Vector3.up;
        Vector3 sz2 = slopeRot * Vector3.forward;
        AddBox(roofMb, ToWorld(0f, plinthH + avgH + ForestGameTuning.HouseRoofThickness * 0.5f, 0f),
            sx2, sz2, sy2, shedW + over * 2f, ForestGameTuning.HouseRoofThickness, slopeLen, 0.5f);
    }

    // Irregular stone wall piece (ruins or charred broken farm walls of varied height matching blocked cells).
    static void AddWallPiece(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        SiteCatalog.PropBounds(prop, out int minX, out int maxX, out int minZ, out int maxZ);
        float cell = nav.CellSize;
        float minH = prop.Charred ? ForestGameTuning.CharredWallMinHeight : ForestGameTuning.WallMinHeight;
        float maxH = prop.Charred ? ForestGameTuning.CharredWallMaxHeight : ForestGameTuning.WallMaxHeight;

        for (int gz = minZ; gz <= maxZ; gz++)
            for (int gx = minX; gx <= maxX; gx++)
            {
                var (wx, wz) = nav.CellToWorld(gx, gz);
                float baseY = Relief.GroundHeight(nav, wx, wz);
                float hRand = Hash01(gx * 73 + gz * 37, mapSeed);
                bool isEnd = (minX != maxX && (gx == minX || gx == maxX)) || (minZ != maxZ && (gz == minZ || gz == maxZ));
                float colH = Mathf.Lerp(minH, maxH, isEnd ? hRand * 0.65f : hRand);

                float y = baseY;
                int course = 0;
                while (y < baseY + colH)
                {
                    float ch = Mathf.Min(ForestGameTuning.WallCourseHeight, baseY + colH - y);
                    if (ch < ForestGameTuning.WallMinCourseHeight) break;
                    float jx = (Hash01(gx * 19 + course * 53, mapSeed + gz) - 0.5f) * 2f * ForestGameTuning.WallJitterXZ;
                    float jz = (Hash01(gz * 29 + course * 41, mapSeed + gx) - 0.5f) * 2f * ForestGameTuning.WallJitterXZ;
                    float shrink = course * ForestGameTuning.WallCourseShrink;
                    float bw = Mathf.Max(ForestGameTuning.WallMinBlockSpan, cell - ForestGameTuning.WallInset - shrink);
                    float bd = Mathf.Max(ForestGameTuning.WallMinBlockSpan, cell - ForestGameTuning.WallInset - shrink);

                    Material mat;
                    if (prop.Charred)
                        mat = course > 0 || hRand > 0.45f ? pal.CharredStone : pal.Stone;
                    else
                        mat = ((gx + gz + course + mapSeed) % 3) == 0 ? pal.Stone : (((gx + course) & 1) == 0 ? pal.RockA : pal.RockB);

                    AddBox(bucket(mat), new Vector3(wx + jx, y + ch * 0.5f, wz + jz), Vector3.right, Vector3.forward, Vector3.up, bw, ch, bd, 0.6f);
                    y += ch;
                    course++;
                }

                // Occasional charred timber stub atop broken burnt farm walls.
                if (prop.Charred && Hash01(gx * 101 + gz * 17, mapSeed) > ForestGameTuning.CharredTimberChance)
                    AddBox(bucket(pal.CharredWood), new Vector3(wx, y + 0.16f, wz), Vector3.right, Vector3.forward, Vector3.up,
                        0.22f, 0.36f, 0.22f, 0.8f);
            }
    }

    // ---------- Burnt farm charred ruins (thin continuous walls, posts, beams, house rafters, interior debris) ----------

    struct CharredSegment
    {
        public int MinX, MaxX, MinZ, MaxZ;
        public SiteFacing Facing;
    }

    sealed class CharredFootprint
    {
        public int MinX, MaxX, MinZ, MaxZ;
        public int SpanX, SpanZ;
        public bool IsHouse;
        public bool RidgeAlongX;
        public int GableSide; // -1 for min end, +1 for max end, 0 if no gable roof
        public readonly HashSet<(int x, int z)> Cells = new HashSet<(int x, int z)>();
        public readonly Dictionary<(int x, int z), SiteFacing> CellFacing = new Dictionary<(int x, int z), SiteFacing>();
    }

    struct CharredTallPoint
    {
        public int Gx, Gz;
        public Vector3 Top;
        public bool IsGableCorner;
    }

    struct CharredBeamCandidate
    {
        public Vector3 A, B;
        public float Length;
        public int MidGx, MidGz;
    }

    static List<CharredFootprint> FindCharredFootprints(ForestMap map)
    {
        var result = new List<CharredFootprint>();
        var segments = new List<CharredSegment>();
        var nav = map.Nav;

        for (int i = 0; i < map.Props.Count; i++)
        {
            var prop = map.Props[i];
            if (prop.Kind != ForestPropKind.WallPiece || !prop.Charred) continue;
            if (!nav.InBounds(prop.X, prop.Z)) continue;
            SiteCatalog.PropBounds(prop, out int minX, out int maxX, out int minZ, out int maxZ);
            segments.Add(new CharredSegment
            {
                MinX = minX,
                MaxX = maxX,
                MinZ = minZ,
                MaxZ = maxZ,
                Facing = SiteCatalog.TurnToFacing(prop.Turn),
            });
        }

        if (segments.Count == 0) return result;

        var visited = new bool[segments.Count];
        var queue = new Queue<int>();
        for (int i = 0; i < segments.Count; i++)
        {
            if (visited[i]) continue;
            visited[i] = true;
            queue.Enqueue(i);

            var fp = new CharredFootprint
            {
                MinX = int.MaxValue,
                MaxX = int.MinValue,
                MinZ = int.MaxValue,
                MaxZ = int.MinValue,
            };

            while (queue.Count > 0)
            {
                int curIdx = queue.Dequeue();
                var seg = segments[curIdx];
                if (seg.MinX < fp.MinX) fp.MinX = seg.MinX;
                if (seg.MaxX > fp.MaxX) fp.MaxX = seg.MaxX;
                if (seg.MinZ < fp.MinZ) fp.MinZ = seg.MinZ;
                if (seg.MaxZ > fp.MaxZ) fp.MaxZ = seg.MaxZ;

                for (int gz = seg.MinZ; gz <= seg.MaxZ; gz++)
                    for (int gx = seg.MinX; gx <= seg.MaxX; gx++)
                    {
                        fp.Cells.Add((gx, gz));
                        fp.CellFacing[(gx, gz)] = seg.Facing;
                    }

                for (int j = 0; j < segments.Count; j++)
                {
                    if (visited[j]) continue;
                    if (!AreCharredSegmentsLinked(seg, segments[j])) continue;
                    visited[j] = true;
                    queue.Enqueue(j);
                }
            }

            fp.SpanX = fp.MaxX - fp.MinX + 1;
            fp.SpanZ = fp.MaxZ - fp.MinZ + 1;
            result.Add(fp);
        }

        // Identify the house footprint (smaller qualifying building footprint gets the burnt gable rafters).
        int houseIdx = -1;
        int smallestArea = int.MaxValue;
        for (int i = 0; i < result.Count; i++)
        {
            var fp = result[i];
            if (fp.SpanX < ForestGameTuning.CharredMinRoofSpan || fp.SpanZ < ForestGameTuning.CharredMinRoofSpan)
                continue;
            int area = fp.SpanX * fp.SpanZ;
            if (area < smallestArea)
            {
                smallestArea = area;
                houseIdx = i;
            }
        }

        if (houseIdx >= 0)
        {
            var house = result[houseIdx];
            house.IsHouse = true;
            house.RidgeAlongX = house.SpanX >= house.SpanZ;
            house.GableSide = ChooseTallerGableSide(house, map.Seed);
        }

        return result;
    }

    static bool AreCharredSegmentsLinked(CharredSegment a, CharredSegment b)
    {
        int dxGap = Math.Max(0, Math.Max(a.MinX - b.MaxX, b.MinX - a.MaxX));
        int dzGap = Math.Max(0, Math.Max(a.MinZ - b.MaxZ, b.MinZ - a.MaxZ));
        if (dxGap + dzGap <= 1) return true;
        if (dxGap > ForestGameTuning.CharredClusterMaxAxisGap || dzGap > ForestGameTuning.CharredClusterMaxAxisGap)
            return false;
        if (dxGap + dzGap > ForestGameTuning.CharredClusterMaxManhattanGap)
            return false;
        return IsOnInwardSide(a, b) && IsOnInwardSide(b, a);
    }

    static bool IsOnInwardSide(CharredSegment wall, CharredSegment other)
    {
        switch (wall.Facing)
        {
            case SiteFacing.North: return other.MinZ >= wall.MinZ;
            case SiteFacing.South: return other.MaxZ <= wall.MaxZ;
            case SiteFacing.East: return other.MinX >= wall.MinX;
            default: return other.MaxX <= wall.MaxX;
        }
    }

    static int ChooseTallerGableSide(CharredFootprint fp, int mapSeed)
    {
        int scoreMin = ScoreGableEnd(fp, -1);
        int scoreMax = ScoreGableEnd(fp, 1);
        if (scoreMin != scoreMax) return scoreMin > scoreMax ? -1 : 1;
        return Hash01(fp.MinX * 43 + fp.MinZ * 29, mapSeed) < 0.5f ? -1 : 1;
    }

    static int ScoreGableEnd(CharredFootprint fp, int side)
    {
        int corners = 0, edgeCells = 0, adjacentCells = 0;
        int checkSteps = ForestGameTuning.CharredGableAdjacentCheckCells;
        if (fp.RidgeAlongX)
        {
            int gx = side < 0 ? fp.MinX : fp.MaxX;
            int step = side < 0 ? 1 : -1;
            if (fp.Cells.Contains((gx, fp.MinZ))) corners++;
            if (fp.Cells.Contains((gx, fp.MaxZ))) corners++;
            for (int gz = fp.MinZ; gz <= fp.MaxZ; gz++)
                if (fp.Cells.Contains((gx, gz))) edgeCells++;
            for (int k = 1; k <= checkSteps; k++)
            {
                if (fp.Cells.Contains((gx + step * k, fp.MinZ))) adjacentCells++;
                if (fp.Cells.Contains((gx + step * k, fp.MaxZ))) adjacentCells++;
            }
        }
        else
        {
            int gz = side < 0 ? fp.MinZ : fp.MaxZ;
            int step = side < 0 ? 1 : -1;
            if (fp.Cells.Contains((fp.MinX, gz))) corners++;
            if (fp.Cells.Contains((fp.MaxX, gz))) corners++;
            for (int gx = fp.MinX; gx <= fp.MaxX; gx++)
                if (fp.Cells.Contains((gx, gz))) edgeCells++;
            for (int k = 1; k <= checkSteps; k++)
            {
                if (fp.Cells.Contains((fp.MinX, gz + step * k))) adjacentCells++;
                if (fp.Cells.Contains((fp.MaxX, gz + step * k))) adjacentCells++;
            }
        }
        return corners * ForestGameTuning.CharredGableCornerScoreWeight
            + edgeCells * ForestGameTuning.CharredGableEdgeScoreWeight
            + adjacentCells;
    }

    static void BuildCharredRuins(CaveMap nav, List<CharredFootprint> footprints, int mapSeed, Palette pal, Func<int, int, Material, MeshBuilder> bucket)
    {
        float noiseOx = Hash01(mapSeed, ForestGameTuning.CharredNoiseSaltX) * ForestGameTuning.CharredNoiseOffsetSpan;
        float noiseOz = Hash01(mapSeed, ForestGameTuning.CharredNoiseSaltZ) * ForestGameTuning.CharredNoiseOffsetSpan;

        for (int i = 0; i < footprints.Count; i++)
        {
            var fp = footprints[i];
            var tallPoints = new List<CharredTallPoint>();
            AddCharredFootprintWalls(nav, fp, mapSeed, noiseOx, noiseOz, pal, bucket, tallPoints);
            if (fp.IsHouse && fp.GableSide != 0)
                AddCharredHouseRoof(nav, fp, mapSeed, noiseOx, noiseOz, pal, bucket);
            AddCharredOverheadBeams(nav, fp, mapSeed, pal, bucket, tallPoints);
            if (fp.SpanX >= ForestGameTuning.CharredMinFootprintSpan && fp.SpanZ >= ForestGameTuning.CharredMinFootprintSpan)
                AddCharredInteriorDebris(nav, fp, mapSeed, pal, bucket);
        }
    }

    static void AddCharredFootprintWalls(CaveMap nav, CharredFootprint fp, int mapSeed, float noiseOx, float noiseOz,
        Palette pal, Func<int, int, Material, MeshBuilder> bucket, List<CharredTallPoint> tallPoints)
    {
        float cell = nav.CellSize;
        float halfCell = cell * 0.5f;
        float halfPlaster = ForestGameTuning.CharredWallThickness * 0.5f;
        float halfStone = ForestGameTuning.CharredStoneBaseThickness * 0.5f;
        float stoneButtInset = halfStone - halfPlaster;
        float gapMargin = ForestGameTuning.CharredWallGapMargin;

        var (minWx, minWz) = nav.CellToWorld(fp.MinX, fp.MinZ);
        var (maxWx, maxWz) = nav.CellToWorld(fp.MaxX, fp.MaxZ);
        Vector3 fpCenter = new Vector3((minWx + maxWx) * 0.5f, 0f, (minWz + maxWz) * 0.5f);

        // 1. Continuous horizontal runs along X.
        for (int gz = fp.MinZ; gz <= fp.MaxZ; gz++)
        {
            int gx = fp.MinX;
            while (gx <= fp.MaxX)
            {
                if (!fp.Cells.Contains((gx, gz))) { gx++; continue; }
                int x0 = gx;
                while (gx + 1 <= fp.MaxX && fp.Cells.Contains((gx + 1, gz))) gx++;
                int x1 = gx;
                gx++;

                if (x1 == x0) continue;

                bool startIsCorner = HasVerticalNeighbor(fp, x0, gz) || IsFootprintCorner(fp, x0, gz);
                bool endIsCorner = HasVerticalNeighbor(fp, x1, gz) || IsFootprintCorner(fp, x1, gz);
                var (wx0, wz) = nav.CellToWorld(x0, gz);
                var (wx1, _) = nav.CellToWorld(x1, gz);
                float startW = startIsCorner ? wx0 - halfPlaster : wx0 - halfCell + gapMargin;
                float endW = endIsCorner ? wx1 + halfPlaster : wx1 + halfCell - gapMargin;

                AddCharredRun(nav, fp, true, x0, x1, gz, startW, endW, wz, startIsCorner, endIsCorner,
                    startIsCorner ? -stoneButtInset : 0f, endIsCorner ? -stoneButtInset : 0f,
                    fpCenter, mapSeed, noiseOx, noiseOz, pal, bucket, tallPoints);
            }
        }

        // 2. Continuous vertical runs along Z (split at cells shared with horizontal runs to avoid corner overlap).
        for (int gx = fp.MinX; gx <= fp.MaxX; gx++)
        {
            int gz = fp.MinZ;
            while (gz <= fp.MaxZ)
            {
                if (!fp.Cells.Contains((gx, gz))) { gz++; continue; }
                int z0 = gz;
                while (gz + 1 <= fp.MaxZ && fp.Cells.Contains((gx, gz + 1))) gz++;
                int z1 = gz;
                gz++;

                if (z1 == z0) continue;

                int segStart = z0;
                for (int z = z0 + 1; z <= z1; z++)
                {
                    bool splitHere = z == z1 || HasHorizontalNeighbor(fp, gx, z);
                    if (!splitHere) continue;

                    bool startTouchesH = HasHorizontalNeighbor(fp, gx, segStart);
                    bool endTouchesH = HasHorizontalNeighbor(fp, gx, z);
                    bool startIsFpCorner = IsFootprintCorner(fp, gx, segStart);
                    bool endIsFpCorner = IsFootprintCorner(fp, gx, z);
                    bool startIsCorner = startTouchesH || startIsFpCorner;
                    bool endIsCorner = endTouchesH || endIsFpCorner;

                    var (wx, wzA) = nav.CellToWorld(gx, segStart);
                    var (_, wzB) = nav.CellToWorld(gx, z);
                    float startW = startTouchesH ? wzA + halfPlaster : (startIsFpCorner ? wzA - halfPlaster : wzA - halfCell + gapMargin);
                    float endW = endTouchesH ? wzB - halfPlaster : (endIsFpCorner ? wzB + halfPlaster : wzB + halfCell - gapMargin);

                    if (endW - startW > ForestGameTuning.CharredMinStripLength)
                    {
                        float sStart = startTouchesH ? stoneButtInset : (startIsFpCorner ? -stoneButtInset : 0f);
                        float sEnd = endTouchesH ? stoneButtInset : (endIsFpCorner ? -stoneButtInset : 0f);
                        AddCharredRun(nav, fp, false, segStart, z, gx, startW, endW, wx, startIsCorner, endIsCorner,
                            sStart, sEnd, fpCenter, mapSeed, noiseOx, noiseOz, pal, bucket, tallPoints);
                    }
                    segStart = z;
                }
            }
        }

        // 3. Isolated single-cell charred walls (if any lack orthogonal wall neighbors).
        for (int gz = fp.MinZ; gz <= fp.MaxZ; gz++)
            for (int gx = fp.MinX; gx <= fp.MaxX; gx++)
            {
                if (!fp.Cells.Contains((gx, gz))) continue;
                if (HasHorizontalNeighbor(fp, gx, gz) || HasVerticalNeighbor(fp, gx, gz)) continue;

                SiteFacing face = fp.CellFacing.TryGetValue((gx, gz), out var f) ? f : SiteFacing.North;
                bool runAlongX = face == SiteFacing.North || face == SiteFacing.South;
                var (wx, wz) = nav.CellToWorld(gx, gz);
                float startW = (runAlongX ? wx : wz) - halfCell + gapMargin;
                float endW = (runAlongX ? wx : wz) + halfCell - gapMargin;
                AddCharredRun(nav, fp, runAlongX, runAlongX ? gx : gz, runAlongX ? gx : gz, runAlongX ? gz : gx,
                    startW, endW, runAlongX ? wz : wx, false, false, 0f, 0f, fpCenter, mapSeed, noiseOx, noiseOz, pal, bucket, tallPoints);
            }

        // 4. Corner timber posts and short broken corner-return masonry turns staying inside corner cells.
        for (int gz = fp.MinZ; gz <= fp.MaxZ; gz++)
            for (int gx = fp.MinX; gx <= fp.MaxX; gx++)
            {
                if (!fp.Cells.Contains((gx, gz))) continue;
                bool isStructCorner = HasHorizontalNeighbor(fp, gx, gz) && HasVerticalNeighbor(fp, gx, gz);
                bool isFpCorner = IsFootprintCorner(fp, gx, gz);
                if (!isStructCorner && !isFpCorner) continue;

                var (wx, wz) = nav.CellToWorld(gx, gz);
                float baseY = Relief.GroundHeight(nav, wx, wz);
                float cornerH = SampleCharredWallHeight(fp, gx, gz, ForestGameTuning.CharredNoEndDistance, mapSeed, noiseOx, noiseOz);
                bool isGableCorner = IsHouseGableCorner(fp, gx, gz);

                float hPost = Hash01(gx * 89 + gz * 53, mapSeed);
                float overshoot = isGableCorner
                    ? ForestGameTuning.CharredGablePostOvershoot
                    : Mathf.Lerp(ForestGameTuning.CharredCornerPostMinOvershoot, ForestGameTuning.CharredCornerPostMaxOvershoot, hPost);
                float postH = cornerH + overshoot;
                Vector3 postBase = new Vector3(wx, baseY - ForestGameTuning.CharredWallBottomSink, wz);
                Vector3 postTop = new Vector3(wx, baseY + postH, wz);

                if (!isGableCorner && !isStructCorner && Hash01(gx * 67 + gz * 103, mapSeed) < ForestGameTuning.CharredCornerLeanChance)
                {
                    Vector3 inward = new Vector3(fpCenter.x - wx, 0f, fpCenter.z - wz);
                    if (inward.sqrMagnitude > ForestGameTuning.CharredMinStripLength)
                    {
                        inward.Normalize();
                        float leanDeg = Mathf.Lerp(ForestGameTuning.CharredCornerLeanMaxDeg * 0.5f,
                            ForestGameTuning.CharredCornerLeanMaxDeg, Hash01(gx * 131 + gz * 23, mapSeed));
                        float leanRad = leanDeg * Mathf.Deg2Rad;
                        postTop = postBase + (Vector3.up * Mathf.Cos(leanRad) + inward * Mathf.Sin(leanRad)) * (postH + ForestGameTuning.CharredWallBottomSink);
                    }
                }

                float postSz = ForestGameTuning.CharredCornerPostSize;
                AddBeam(bucket(gx, gz, pal.CharredWood), postBase, postTop, postSz, postSz, ForestGameTuning.CharredWoodUvTile);

                if (cornerH >= ForestGameTuning.CharredOverheadBeamMinY)
                {
                    tallPoints.Add(new CharredTallPoint
                    {
                        Gx = gx,
                        Gz = gz,
                        Top = new Vector3(wx, baseY + cornerH, wz),
                        IsGableCorner = isGableCorner,
                    });
                }

                // Broken corner return turning along the missing perpendicular perimeter edge, staying strictly inside this corner cell.
                if (isFpCorner && !isStructCorner)
                {
                    float returnLen = halfCell - halfPlaster - ForestGameTuning.CharredCornerReturnMargin;
                    if (returnLen > ForestGameTuning.CharredMinStripLength)
                    {
                        int dirX = gx == fp.MinX ? 1 : -1;
                        int dirZ = gz == fp.MinZ ? 1 : -1;
                        if (!fp.Cells.Contains((gx + dirX, gz)))
                            AddCharredCornerReturn(nav, fp, gx, gz, new Vector3(dirX, 0f, 0f), cornerH, returnLen,
                                stoneButtInset, mapSeed, pal, bucket);
                        if (!fp.Cells.Contains((gx, gz + dirZ)))
                            AddCharredCornerReturn(nav, fp, gx, gz, new Vector3(0f, 0f, dirZ), cornerH, returnLen,
                                stoneButtInset, mapSeed, pal, bucket);
                    }
                }
            }
    }

    static void AddCharredRun(CaveMap nav, CharredFootprint fp, bool alongX, int c0, int c1, int fixedCoord,
        float startW, float endW, float fixedW, bool startIsCorner, bool endIsCorner,
        float stoneStartInset, float stoneEndInset, Vector3 fpCenter, int mapSeed, float noiseOx, float noiseOz,
        Palette pal, Func<int, int, Material, MeshBuilder> bucket, List<CharredTallPoint> tallPoints)
    {
        float length = endW - startW;
        if (length <= ForestGameTuning.CharredMinStripLength) return;

        float cell = nav.CellSize;
        int subSegs = Math.Max(2, Mathf.RoundToInt((length / cell) * ForestGameTuning.CharredWallSubSegsPerCell));
        int stations = subSegs + 1;
        var wallH = new float[stations];
        var stoneH = new float[stations];
        var groundY = new float[stations];

        var (refW0, refWFixed) = alongX ? nav.CellToWorld(c0, fixedCoord) : nav.CellToWorld(fixedCoord, c0);
        float cellOriginW = alongX ? refW0 : refWFixed;

        for (int i = 0; i < stations; i++)
        {
            float t = i / (float)subSegs;
            float wPos = Mathf.Lerp(startW, endW, t);
            float wx = alongX ? wPos : fixedW;
            float wz = alongX ? fixedW : wPos;
            float gridAlong = c0 + (wPos - cellOriginW) / cell;
            float gxF = alongX ? gridAlong : fixedCoord;
            float gzF = alongX ? fixedCoord : gridAlong;

            float dStart = startIsCorner ? ForestGameTuning.CharredNoEndDistance : (wPos - startW) / cell;
            float dEnd = endIsCorner ? ForestGameTuning.CharredNoEndDistance : (endW - wPos) / cell;
            float distToFreeEnd = Mathf.Min(dStart, dEnd);

            groundY[i] = Relief.GroundHeight(nav, wx, wz);
            wallH[i] = SampleCharredWallHeight(fp, gxF, gzF, distToFreeEnd, mapSeed, noiseOx, noiseOz);
            stoneH[i] = SampleCharredStoneHeight(gxF, gzF, wallH[i], mapSeed);
        }

        int midCell = (c0 + c1) / 2;
        int midGx = alongX ? midCell : fixedCoord;
        int midGz = alongX ? fixedCoord : midCell;
        Vector3 startPos = alongX ? new Vector3(startW, 0f, fixedW) : new Vector3(fixedW, 0f, startW);
        Vector3 runDir = alongX ? Vector3.right : Vector3.forward;

        AddBrokenWallStrip(
            bucket(midGx, midGz, pal.CharredStoneBase),
            bucket(midGx, midGz, pal.CharredPlaster),
            startPos, runDir, length, groundY, wallH, stoneH,
            stoneStartInset, stoneEndInset, !startIsCorner || stoneStartInset <= 0f, !endIsCorner || stoneEndInset <= 0f);

        var woodMb = bucket(midGx, midGz, pal.CharredWood);

        // End timber posts at free broken ends (some leaning inward and away from the walkable gap).
        if (!startIsCorner)
        {
            float postW = Mathf.Min(endW, startW + ForestGameTuning.CharredEndPostInset);
            float pWx = alongX ? postW : fixedW;
            float pWz = alongX ? fixedW : postW;
            int pGx = alongX ? c0 : fixedCoord;
            int pGz = alongX ? fixedCoord : c0;
            AddCharredEndPost(woodMb, nav, pGx, pGz, pWx, pWz, -runDir, fpCenter, wallH[0], mapSeed);
        }
        if (!endIsCorner && c1 > c0)
        {
            float postW = Mathf.Max(startW, endW - ForestGameTuning.CharredEndPostInset);
            float pWx = alongX ? postW : fixedW;
            float pWz = alongX ? fixedW : postW;
            int pGx = alongX ? c1 : fixedCoord;
            int pGz = alongX ? fixedCoord : c1;
            AddCharredEndPost(woodMb, nav, pGx, pGz, pWx, pWz, runDir, fpCenter, wallH[stations - 1], mapSeed);
        }

        // Intermediate charred framing stud on longer runs (also provides a tall anchor point).
        int runCells = c1 - c0 + 1;
        if (runCells >= ForestGameTuning.CharredStudMinRunCells)
        {
            int studCell = startIsCorner ? c0 + 2 : (endIsCorner ? c1 - 2 : (c0 + c1) / 2);
            int sGx = alongX ? studCell : fixedCoord;
            int sGz = alongX ? fixedCoord : studCell;
            var (sWx, sWz) = nav.CellToWorld(sGx, sGz);
            float sBaseY = Relief.GroundHeight(nav, sWx, sWz);
            float sWallH = SampleCharredWallHeight(fp, sGx, sGz, ForestGameTuning.CharredNoEndDistance, mapSeed, noiseOx, noiseOz);
            float studH = sWallH + ForestGameTuning.CharredStudOvershoot;
            Vector3 studCenter = new Vector3(sWx, sBaseY + studH * 0.5f, sWz);
            Vector3 acrossDir = Vector3.Cross(runDir, Vector3.up).normalized;
            AddBox(woodMb, studCenter, runDir, acrossDir, Vector3.up,
                ForestGameTuning.CharredStudWidth, studH, ForestGameTuning.CharredStudDepth, ForestGameTuning.CharredWoodUvTile);

            if (sWallH >= ForestGameTuning.CharredOverheadBeamMinY)
            {
                tallPoints.Add(new CharredTallPoint
                {
                    Gx = sGx,
                    Gz = sGz,
                    Top = new Vector3(sWx, sBaseY + sWallH, sWz),
                    IsGableCorner = false,
                });
            }
        }

        // Surviving wall-plate top beam along the taller portion of a standing wall run.
        if (runCells >= ForestGameTuning.CharredWallPlateMinRunCells)
        {
            float h0 = wallH[0];
            float h1 = wallH[stations - 1];
            float tallH = Mathf.Max(h0, h1);
            if (tallH >= ForestGameTuning.CharredWallPlateMinHeight
                && Hash01(midGx * 59 + midGz * 97, mapSeed) < ForestGameTuning.CharredWallPlateChance)
            {
                bool fromStart = h0 >= h1;
                float span = Mathf.Min(length - ForestGameTuning.CharredEndPostInset, ForestGameTuning.CharredWallPlateSpanCells * cell);
                if (span > cell)
                {
                    float wA = fromStart ? startW : endW;
                    float wB = fromStart ? startW + span : endW - span;
                    float idxBF = Mathf.Clamp01((wB - startW) / length) * subSegs;
                    int idxB = Mathf.Clamp(Mathf.RoundToInt(idxBF), 0, stations - 1);
                    int idxA = fromStart ? 0 : stations - 1;
                    float yA = groundY[idxA] + wallH[idxA] - ForestGameTuning.CharredWallPlateDrop;
                    float yB = groundY[idxB] + Mathf.Max(wallH[idxB], wallH[idxA] - ForestGameTuning.CharredWallPlateTiltDrop) - ForestGameTuning.CharredWallPlateDrop;
                    Vector3 pA = alongX ? new Vector3(wA, yA, fixedW) : new Vector3(fixedW, yA, wA);
                    Vector3 pB = alongX ? new Vector3(wB, yB, fixedW) : new Vector3(fixedW, yB, wB);
                    AddBeam(woodMb, pA, pB, ForestGameTuning.CharredTopBeamWidth, ForestGameTuning.CharredTopBeamHeight, ForestGameTuning.CharredWoodUvTile);
                }
            }
        }
    }

    static void AddCharredEndPost(MeshBuilder woodMb, CaveMap nav, int gx, int gz, float wx, float wz,
        Vector3 gapDir, Vector3 fpCenter, float wallTopH, int mapSeed)
    {
        float baseY = Relief.GroundHeight(nav, wx, wz);
        float hOvershoot = Hash01(gx * 71 + gz * 109, mapSeed);
        float postH = wallTopH + Mathf.Lerp(ForestGameTuning.CharredEndPostMinOvershoot, ForestGameTuning.CharredEndPostMaxOvershoot, hOvershoot);
        Vector3 postBase = new Vector3(wx, baseY - ForestGameTuning.CharredWallBottomSink, wz);

        bool leans = Hash01(gx * 137 + gz * 43, mapSeed) < ForestGameTuning.CharredEndPostLeanChance;
        if (leans)
        {
            Vector3 toInterior = new Vector3(fpCenter.x - wx, 0f, fpCenter.z - wz);
            Vector3 perpInward = toInterior - gapDir * Vector3.Dot(toInterior, gapDir);
            if (perpInward.sqrMagnitude > ForestGameTuning.CharredMinStripLength) perpInward.Normalize();
            else perpInward = Vector3.Cross(Vector3.up, gapDir).normalized;

            // Lean inward toward the ruined interior and back along the wall so it never enters the walkable gap.
            Vector3 leanDir = (perpInward * ForestGameTuning.CharredLeanInwardWeight - gapDir * ForestGameTuning.CharredLeanBackWeight).normalized;
            float leanDeg = Mathf.Lerp(ForestGameTuning.CharredPostLeanMinDeg, ForestGameTuning.CharredPostLeanMaxDeg,
                Hash01(gx * 47 + gz * 163, mapSeed));
            float leanRad = leanDeg * Mathf.Deg2Rad;
            float totalLen = postH + ForestGameTuning.CharredWallBottomSink;
            Vector3 postTop = postBase + (Vector3.up * Mathf.Cos(leanRad) + leanDir * Mathf.Sin(leanRad)) * totalLen;
            AddBeam(woodMb, postBase, postTop, ForestGameTuning.CharredLeaningPostSize, ForestGameTuning.CharredLeaningPostSize, ForestGameTuning.CharredWoodUvTile);
        }
        else
        {
            Vector3 acrossDir = Vector3.Cross(gapDir, Vector3.up).normalized;
            Vector3 center = new Vector3(wx, baseY + postH * 0.5f, wz);
            AddBox(woodMb, center, gapDir, acrossDir, Vector3.up,
                ForestGameTuning.CharredEndPostWidth, postH, ForestGameTuning.CharredEndPostDepth, ForestGameTuning.CharredWoodUvTile);
        }
    }

    static void AddCharredCornerReturn(CaveMap nav, CharredFootprint fp, int gx, int gz, Vector3 dir, float cornerH,
        float returnLen, float stoneButtInset, int mapSeed, Palette pal, Func<int, int, Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(gx, gz);
        float halfPlaster = ForestGameTuning.CharredWallThickness * 0.5f;
        Vector3 startPos = new Vector3(wx, 0f, wz) + dir * halfPlaster;

        const int subSegs = 2;
        var groundY = new float[subSegs + 1];
        var wallH = new float[subSegs + 1];
        var stoneH = new float[subSegs + 1];
        float endH = Mathf.Max(ForestGameTuning.CharredWallKneeHeight, cornerH * ForestGameTuning.CharredCornerReturnEndRatio);
        float midJag = (Hash01(gx * 151 + gz * 61 + (int)(dir.x * 7 + dir.z * 13), mapSeed) - 0.5f) * 2f * ForestGameTuning.CharredWallJaggedAmp;

        for (int i = 0; i <= subSegs; i++)
        {
            float t = i / (float)subSegs;
            Vector3 p = startPos + dir * (returnLen * t);
            groundY[i] = Relief.GroundHeight(nav, p.x, p.z);
            float h = Mathf.Lerp(cornerH, endH, t) + (i == 1 ? midJag : 0f);
            wallH[i] = Mathf.Max(ForestGameTuning.CharredWallKneeHeight, h);
            stoneH[i] = SampleCharredStoneHeight(gx + dir.x * t, gz + dir.z * t, wallH[i], mapSeed);
        }

        AddBrokenWallStrip(
            bucket(gx, gz, pal.CharredStoneBase),
            bucket(gx, gz, pal.CharredPlaster),
            startPos, dir, returnLen, groundY, wallH, stoneH, stoneButtInset, 0f, false, true);
    }

    static void AddBrokenWallStrip(MeshBuilder stoneMb, MeshBuilder plasterMb, Vector3 startPos, Vector3 runDir,
        float length, float[] groundY, float[] wallH, float[] stoneH,
        float stoneStartInset, float stoneEndInset, bool capStart, bool capEnd)
    {
        int subSegs = wallH.Length - 1;
        if (subSegs < 1 || length <= ForestGameTuning.CharredMinStripLength) return;

        // Low stone base layer (slightly thicker plinth with clean butt insets at junctions).
        float stoneLen = length - stoneStartInset - stoneEndInset;
        if (stoneLen > ForestGameTuning.CharredMinStripLength)
        {
            var stoneBot = new float[wallH.Length];
            var stoneTop = new float[wallH.Length];
            for (int i = 0; i < wallH.Length; i++)
            {
                stoneBot[i] = groundY[i] - ForestGameTuning.CharredWallBottomSink;
                stoneTop[i] = groundY[i] + stoneH[i];
            }
            AddWallRibbonLayer(stoneMb, startPos + runDir * stoneStartInset, runDir, stoneLen,
                stoneBot, stoneTop, ForestGameTuning.CharredStoneBaseThickness * 0.5f,
                ForestGameTuning.CharredStoneUvTile, capStart, capEnd);
        }

        // Upper sooty plaster layer with continuous sloped jagged top edge.
        var plasterBot = new float[wallH.Length];
        var plasterTop = new float[wallH.Length];
        for (int i = 0; i < wallH.Length; i++)
        {
            plasterBot[i] = groundY[i] + stoneH[i];
            plasterTop[i] = groundY[i] + wallH[i];
        }
        AddWallRibbonLayer(plasterMb, startPos, runDir, length,
            plasterBot, plasterTop, ForestGameTuning.CharredWallThickness * 0.5f,
            ForestGameTuning.CharredWallUvTile, capStart, capEnd);
    }

    static void AddWallRibbonLayer(MeshBuilder mb, Vector3 startPos, Vector3 runDir, float length,
        float[] yBot, float[] yTop, float halfThick, float uvTile, bool capStart, bool capEnd)
    {
        int subSegs = yTop.Length - 1;
        float step = length / subSegs;
        Vector3 sideDir = Vector3.Cross(Vector3.up, runDir).normalized;
        Vector3 sideOff = sideDir * halfThick;

        for (int i = 0; i < subSegs; i++)
        {
            float yb0 = yBot[i];
            float yt0 = Mathf.Max(yb0, yTop[i]);
            float yb1 = yBot[i + 1];
            float yt1 = Mathf.Max(yb1, yTop[i + 1]);
            if (yt0 - yb0 < ForestGameTuning.CharredRibbonMinSliceHeight && yt1 - yb1 < ForestGameTuning.CharredRibbonMinSliceHeight)
                continue;

            float u0 = i * step;
            float u1 = (i + 1) * step;
            Vector3 p0 = startPos + runDir * u0;
            Vector3 p1 = startPos + runDir * u1;

            Vector3 a0 = new Vector3(p0.x + sideOff.x, yb0, p0.z + sideOff.z);
            Vector3 a1 = new Vector3(p0.x + sideOff.x, yt0, p0.z + sideOff.z);
            Vector3 b1 = new Vector3(p1.x + sideOff.x, yt1, p1.z + sideOff.z);
            Vector3 b0 = new Vector3(p1.x + sideOff.x, yb1, p1.z + sideOff.z);

            Vector3 d0 = new Vector3(p0.x - sideOff.x, yb0, p0.z - sideOff.z);
            Vector3 d1 = new Vector3(p0.x - sideOff.x, yt0, p0.z - sideOff.z);
            Vector3 c1 = new Vector3(p1.x - sideOff.x, yt1, p1.z - sideOff.z);
            Vector3 c0 = new Vector3(p1.x - sideOff.x, yb1, p1.z - sideOff.z);

            // +side face
            mb.Quad(
                mb.Add(a0, new Vector2(u0 * uvTile, yb0 * uvTile), sideDir),
                mb.Add(a1, new Vector2(u0 * uvTile, yt0 * uvTile), sideDir),
                mb.Add(b1, new Vector2(u1 * uvTile, yt1 * uvTile), sideDir),
                mb.Add(b0, new Vector2(u1 * uvTile, yb1 * uvTile), sideDir));

            // -side face
            mb.Quad(
                mb.Add(c0, new Vector2(u1 * uvTile, yb1 * uvTile), -sideDir),
                mb.Add(c1, new Vector2(u1 * uvTile, yt1 * uvTile), -sideDir),
                mb.Add(d1, new Vector2(u0 * uvTile, yt0 * uvTile), -sideDir),
                mb.Add(d0, new Vector2(u0 * uvTile, yb0 * uvTile), -sideDir));

            // Sloped broken top cap
            Vector3 topNormal = Vector3.Cross(d1 - a1, c1 - a1).normalized;
            if (topNormal.sqrMagnitude < ForestGameTuning.CharredRibbonMinSliceHeight) topNormal = Vector3.up;
            mb.Quad(
                mb.Add(a1, new Vector2(u0 * uvTile, 0f), topNormal),
                mb.Add(d1, new Vector2(u0 * uvTile, halfThick * 2f * uvTile), topNormal),
                mb.Add(c1, new Vector2(u1 * uvTile, halfThick * 2f * uvTile), topNormal),
                mb.Add(b1, new Vector2(u1 * uvTile, 0f), topNormal));

            // Start and end caps
            if (i == 0 && capStart && yt0 - yb0 >= ForestGameTuning.CharredRibbonMinSliceHeight)
            {
                mb.Quad(
                    mb.Add(d0, new Vector2(0f, yb0 * uvTile), -runDir),
                    mb.Add(d1, new Vector2(0f, yt0 * uvTile), -runDir),
                    mb.Add(a1, new Vector2(halfThick * 2f * uvTile, yt0 * uvTile), -runDir),
                    mb.Add(a0, new Vector2(halfThick * 2f * uvTile, yb0 * uvTile), -runDir));
            }
            if (i == subSegs - 1 && capEnd && yt1 - yb1 >= ForestGameTuning.CharredRibbonMinSliceHeight)
            {
                mb.Quad(
                    mb.Add(b0, new Vector2(0f, yb1 * uvTile), runDir),
                    mb.Add(b1, new Vector2(0f, yt1 * uvTile), runDir),
                    mb.Add(c1, new Vector2(halfThick * 2f * uvTile, yt1 * uvTile), runDir),
                    mb.Add(c0, new Vector2(halfThick * 2f * uvTile, yb1 * uvTile), runDir));
            }
        }
    }

    static float SampleCharredWallHeight(CharredFootprint fp, float gxF, float gzF, float distToFreeEnd,
        int mapSeed, float noiseOx, float noiseOz)
    {
        float dMinMin = Dist2D(gxF, gzF, fp.MinX, fp.MinZ);
        float dMinMax = Dist2D(gxF, gzF, fp.MinX, fp.MaxZ);
        float dMaxMin = Dist2D(gxF, gzF, fp.MaxX, fp.MinZ);
        float dMaxMax = Dist2D(gxF, gzF, fp.MaxX, fp.MaxZ);
        float dCorner = Mathf.Min(Mathf.Min(dMinMin, dMinMax), Mathf.Min(dMaxMin, dMaxMax));

        float cornerWeight = Mathf.Exp(-dCorner * ForestGameTuning.CharredCornerHeightDecay);
        float wave = Mathf.PerlinNoise(
            gxF * ForestGameTuning.CharredWallWaveFreq + noiseOx,
            gzF * ForestGameTuning.CharredWallWaveFreq + noiseOz);

        float blend = Mathf.Clamp01(cornerWeight * ForestGameTuning.CharredWallCornerWeight
            + wave * ForestGameTuning.CharredWallWaveWeight
            - ForestGameTuning.CharredWallWaveBias);

        // Keep corners tallest (and gable corners on the house high enough for the rafter triangle).
        if (dCorner < ForestGameTuning.CharredCornerProximityRadius)
        {
            float cornerFloor = IsNearHouseGableCorner(fp, gxF, gzF)
                ? ForestGameTuning.CharredGableCornerMinRatio
                : ForestGameTuning.CharredCornerMinRatio;
            float prox = 1f - dCorner / ForestGameTuning.CharredCornerProximityRadius;
            blend = Mathf.Max(blend, Mathf.Lerp(blend, cornerFloor, prox));
        }

        // Crumble free broken wall ends down smoothly toward knee height.
        if (distToFreeEnd < ForestGameTuning.CharredEndCrumbleSpan && dCorner > ForestGameTuning.CharredCornerProximityRadius)
        {
            float endT = Mathf.Clamp01(distToFreeEnd / ForestGameTuning.CharredEndCrumbleSpan);
            blend *= Mathf.Lerp(ForestGameTuning.CharredEndMinHeightRatio, 1f, endT);
        }

        float maxH = fp.IsHouse ? ForestGameTuning.CharredHouseFullHeight : ForestGameTuning.CharredBarnFullHeight;
        float minH = ForestGameTuning.CharredWallKneeHeight;
        float h = Mathf.Lerp(minH, maxH, blend);

        // High-frequency jagged masonry break along the top edge.
        int qx = Mathf.RoundToInt(gxF * ForestGameTuning.CharredWallSubSegsPerCell);
        int qz = Mathf.RoundToInt(gzF * ForestGameTuning.CharredWallSubSegsPerCell);
        float jagScale = Mathf.Lerp(ForestGameTuning.CharredCornerJaggedScale, 1f, Mathf.Clamp01(dCorner));
        float jag = (Hash01(qx * 73 + qz * 127, mapSeed) - 0.5f) * 2f * ForestGameTuning.CharredWallJaggedAmp * jagScale;

        return Mathf.Clamp(h + jag, minH, maxH);
    }

    static float SampleCharredStoneHeight(float gxF, float gzF, float wallH, int mapSeed)
    {
        int qx = Mathf.RoundToInt(gxF * ForestGameTuning.CharredWallSubSegsPerCell);
        int qz = Mathf.RoundToInt(gzF * ForestGameTuning.CharredWallSubSegsPerCell);
        float jitter = (Hash01(qx * 41 + qz * 83, mapSeed) - 0.5f) * 2f * ForestGameTuning.CharredStoneBaseJitter;
        float raw = ForestGameTuning.CharredStoneBaseHeight + jitter;
        float cap = Mathf.Max(ForestGameTuning.CharredMinStoneBaseHeight, wallH - ForestGameTuning.CharredMinPlasterLip);
        return Mathf.Clamp(raw, ForestGameTuning.CharredMinStoneBaseHeight, cap);
    }

    static void AddCharredHouseRoof(CaveMap nav, CharredFootprint fp, int mapSeed, float noiseOx, float noiseOz,
        Palette pal, Func<int, int, Material, MeshBuilder> bucket)
    {
        int gableCoord = fp.RidgeAlongX
            ? (fp.GableSide < 0 ? fp.MinX : fp.MaxX)
            : (fp.GableSide < 0 ? fp.MinZ : fp.MaxZ);
        int eaveCellA = fp.RidgeAlongX ? fp.MinZ : fp.MinX;
        int eaveCellB = fp.RidgeAlongX ? fp.MaxZ : fp.MaxX;

        int cornerAGx = fp.RidgeAlongX ? gableCoord : eaveCellA;
        int cornerAGz = fp.RidgeAlongX ? eaveCellA : gableCoord;
        int cornerBGx = fp.RidgeAlongX ? gableCoord : eaveCellB;
        int cornerBGz = fp.RidgeAlongX ? eaveCellB : gableCoord;

        var (ax, az) = nav.CellToWorld(cornerAGx, cornerAGz);
        var (bx, bz) = nav.CellToWorld(cornerBGx, cornerBGz);
        float baseYA = Relief.GroundHeight(nav, ax, az);
        float baseYB = Relief.GroundHeight(nav, bx, bz);
        float hA = SampleCharredWallHeight(fp, cornerAGx, cornerAGz, ForestGameTuning.CharredNoEndDistance, mapSeed, noiseOx, noiseOz);
        float hB = SampleCharredWallHeight(fp, cornerBGx, cornerBGz, ForestGameTuning.CharredNoEndDistance, mapSeed, noiseOx, noiseOz);
        float eaveY = (baseYA + hA + baseYB + hB) * 0.5f;

        Vector3 gableMid = new Vector3((ax + bx) * 0.5f, 0f, (az + bz) * 0.5f);
        Vector3 spanVec = new Vector3(bx - ax, 0f, bz - az);
        float halfSpan = spanVec.magnitude * 0.5f;
        if (halfSpan <= ForestGameTuning.CharredMinStripLength) return;
        Vector3 spanDir = spanVec / (halfSpan * 2f);
        Vector3 ridgeDir = fp.RidgeAlongX
            ? new Vector3(fp.GableSide < 0 ? 1f : -1f, 0f, 0f)
            : new Vector3(0f, 0f, fp.GableSide < 0 ? 1f : -1f);

        float rise = halfSpan * Mathf.Tan(ForestGameTuning.CharredRoofPitchDeg * Mathf.Deg2Rad);
        float ridgeY = eaveY + rise;
        int rafterCount = Hash01(fp.MinX * 97 + fp.MinZ * 53, mapSeed) < 0.5f
            ? ForestGameTuning.CharredRafterMinCount
            : ForestGameTuning.CharredRafterMaxCount;

        int bucketGx = (cornerAGx + cornerBGx) / 2;
        int bucketGz = (cornerAGz + cornerBGz) / 2;
        var woodMb = bucket(bucketGx, bucketGz, pal.CharredWood);

        float rw = ForestGameTuning.CharredRafterWidth;
        float rd = ForestGameTuning.CharredRafterDepth;
        float uv = ForestGameTuning.CharredWoodUvTile;

        for (int r = 0; r < rafterCount; r++)
        {
            float d = r * ForestGameTuning.CharredRafterBaySpacing;
            Vector3 bayOrigin = gableMid + ridgeDir * d;
            Vector3 eaveA = bayOrigin - spanDir * halfSpan + Vector3.up * eaveY;
            Vector3 eaveB = bayOrigin + spanDir * halfSpan + Vector3.up * eaveY;
            Vector3 peak = bayOrigin + Vector3.up * ridgeY;

            Vector3 slopeA = (eaveA - peak).normalized;
            Vector3 slopeB = (eaveB - peak).normalized;
            float slopeLen = Vector3.Distance(peak, eaveA);

            bool hasWallA = HasWallNearEave(nav, fp, eaveA);
            bool hasWallB = HasWallNearEave(nav, fp, eaveB);

            Vector3 footA = eaveA + slopeA * ForestGameTuning.CharredRafterOverhang;
            Vector3 footB = eaveB + slopeB * ForestGameTuning.CharredRafterOverhang;

            if (r == rafterCount - 1 && r >= ForestGameTuning.CharredRafterMinCount)
            {
                // Third rafter pair can have one fire-shortened leg on the unsupported side while keeping a clear triangle.
                float breakFrac = Mathf.Lerp(ForestGameTuning.CharredRafterBrokenMinRatio, ForestGameTuning.CharredRafterBrokenMaxRatio,
                    Hash01(fp.MinX * 23 + r * 41, mapSeed));
                if (!hasWallA && hasWallB) footA = peak + slopeA * (slopeLen * breakFrac);
                else if (!hasWallB && hasWallA) footB = peak + slopeB * (slopeLen * breakFrac);
            }
            else if (r > 0)
            {
                if (!hasWallA) footA = eaveA - slopeA * ForestGameTuning.CharredRafterEndTrim;
                if (!hasWallB) footB = eaveB - slopeB * ForestGameTuning.CharredRafterEndTrim;
            }

            AddBeam(woodMb, peak, footA, rw, rd, uv);
            AddBeam(woodMb, peak, footB, rw, rd, uv);

            // Collar tie across the A-frame triangle.
            Vector3 colA = Vector3.Lerp(eaveA, peak, ForestGameTuning.CharredCollarTieRatio);
            Vector3 colB = Vector3.Lerp(eaveB, peak, ForestGameTuning.CharredCollarTieRatio);
            AddBeam(woodMb, colA, colB, rw, rw, uv);

            // Gable end gets the main horizontal tie beam between the two tall corners plus a king post.
            if (r == 0)
            {
                AddBeam(woodMb, eaveA, eaveB, ForestGameTuning.CharredTopBeamWidth, ForestGameTuning.CharredTopBeamHeight, uv);
                Vector3 colMid = (colA + colB) * 0.5f;
                if (peak.y - colMid.y > ForestGameTuning.CharredCollarCrossMinHeight)
                    AddBeam(woodMb, colMid, peak, rw, rw, uv);
            }
        }

        // Charred ridge pole tying the rafter peaks together and snapping off into the burnt interior.
        float lastBay = (rafterCount - 1) * ForestGameTuning.CharredRafterBaySpacing;
        float ridgeStub = Mathf.Lerp(ForestGameTuning.CharredRidgeMinStub, ForestGameTuning.CharredRidgeMaxStub,
            Hash01(fp.MinX * 61 + fp.MinZ * 79, mapSeed));
        Vector3 ridgeStart = gableMid - ridgeDir * ForestGameTuning.CharredRidgeOverhang + Vector3.up * ridgeY;
        Vector3 ridgeEnd = gableMid + ridgeDir * (lastBay + ridgeStub) + Vector3.up * ridgeY;
        AddBeam(woodMb, ridgeStart, ridgeEnd, ForestGameTuning.CharredRidgeBeamSize, ForestGameTuning.CharredRidgeBeamSize, uv);

        // Two surviving longitudinal roof purlins tying the bare rafters together.
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 gableEave = gableMid + spanDir * (side * halfSpan) + Vector3.up * eaveY;
            Vector3 gablePeak = gableMid + Vector3.up * ridgeY;
            Vector3 purlinOrigin = Vector3.Lerp(gableEave, gablePeak, ForestGameTuning.CharredPurlinSlopeRatio);
            float stub = Mathf.Lerp(ForestGameTuning.CharredPurlinMinStub, ForestGameTuning.CharredPurlinMaxStub,
                Hash01(fp.MinX * 19 + side * 37 + fp.MinZ * 83, mapSeed));
            Vector3 pStart = purlinOrigin - ridgeDir * (ForestGameTuning.CharredRidgeOverhang * 0.5f);
            Vector3 pEnd = purlinOrigin + ridgeDir * (lastBay + stub);
            AddBeam(woodMb, pStart, pEnd, ForestGameTuning.CharredPurlinSize, ForestGameTuning.CharredPurlinSize, uv);
        }

        // Surviving charred eave plate along any standing side wall supporting the rafter bays.
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 bayEndEave = gableMid + ridgeDir * lastBay + spanDir * (side * halfSpan) + Vector3.up * eaveY;
            if (!HasWallNearEave(nav, fp, bayEndEave)) continue;
            Vector3 eStart = gableMid + spanDir * (side * halfSpan) + Vector3.up * eaveY;
            AddBeam(woodMb, eStart, bayEndEave, ForestGameTuning.CharredTopBeamWidth, ForestGameTuning.CharredTopBeamHeight, uv);
        }
    }

    static bool HasWallNearEave(CaveMap nav, CharredFootprint fp, Vector3 worldPos)
    {
        float cell = nav.CellSize;
        var (minWx, minWz) = nav.CellToWorld(fp.MinX, fp.MinZ);
        int gx = fp.MinX + Mathf.RoundToInt((worldPos.x - minWx) / cell);
        int gz = fp.MinZ + Mathf.RoundToInt((worldPos.z - minWz) / cell);
        return fp.Cells.Contains((gx, gz));
    }

    static void AddCharredOverheadBeams(CaveMap nav, CharredFootprint fp, int mapSeed, Palette pal,
        Func<int, int, Material, MeshBuilder> bucket, List<CharredTallPoint> tallPoints)
    {
        if (tallPoints.Count < 2) return;

        var candidates = new List<CharredBeamCandidate>();
        for (int i = 0; i < tallPoints.Count; i++)
        {
            var a = tallPoints[i];
            for (int j = i + 1; j < tallPoints.Count; j++)
            {
                var b = tallPoints[j];
                // Do not duplicate the house's gable tie beam.
                if (a.IsGableCorner && b.IsGableCorner) continue;

                float dx = Mathf.Abs(a.Top.x - b.Top.x);
                float dz = Mathf.Abs(a.Top.z - b.Top.z);
                if (dx > ForestGameTuning.CharredOverheadAxisTolerance && dz > ForestGameTuning.CharredOverheadAxisTolerance)
                    continue;

                float dist = Vector3.Distance(a.Top, b.Top);
                if (dist < ForestGameTuning.CharredOverheadBeamMinSpan || dist > ForestGameTuning.CharredOverheadBeamMaxSpan)
                    continue;

                int midGx = (a.Gx + b.Gx) / 2;
                int midGz = (a.Gz + b.Gz) / 2;
                // Prefer spanning between separated tall points (across a broken gap or across the room).
                if (fp.Cells.Contains((midGx, midGz))) continue;

                candidates.Add(new CharredBeamCandidate
                {
                    A = a.Top,
                    B = b.Top,
                    Length = dist,
                    MidGx = midGx,
                    MidGz = midGz,
                });
            }
        }

        if (candidates.Count == 0) return;
        candidates.Sort((u, v) => u.Length.CompareTo(v.Length));

        int maxBeams = fp.IsHouse ? 1 : ForestGameTuning.CharredMaxOverheadBeams;
        int placed = 0;
        for (int i = 0; i < candidates.Count && placed < maxBeams; i++)
        {
            var c = candidates[i];
            float sagA = Hash01(c.MidGx * 47 + c.MidGz * 23 + i, mapSeed) * ForestGameTuning.CharredOverheadBeamSag;
            float sagB = Hash01(c.MidGx * 89 + c.MidGz * 61 + i, mapSeed) * ForestGameTuning.CharredOverheadBeamSag;
            Vector3 pA = c.A - Vector3.up * (ForestGameTuning.CharredWallPlateDrop + sagA);
            Vector3 pB = c.B - Vector3.up * (ForestGameTuning.CharredWallPlateDrop + sagB);
            AddBeam(bucket(c.MidGx, c.MidGz, pal.CharredWood), pA, pB,
                ForestGameTuning.CharredTopBeamWidth, ForestGameTuning.CharredTopBeamHeight, ForestGameTuning.CharredWoodUvTile);
            placed++;
        }
    }

    static void AddCharredInteriorDebris(CaveMap nav, CharredFootprint fp, int mapSeed, Palette pal,
        Func<int, int, Material, MeshBuilder> bucket)
    {
        float cell = nav.CellSize;
        var (minWx, minWz) = nav.CellToWorld(fp.MinX, fp.MinZ);
        var (maxWx, maxWz) = nav.CellToWorld(fp.MaxX, fp.MaxZ);

        float margin = ForestGameTuning.CharredInteriorMarginCells * cell;
        float xLo = minWx + margin;
        float xHi = maxWx - margin;
        float zLo = minWz + margin;
        float zHi = maxWz - margin;
        if (xHi <= xLo || zHi <= zLo) return;

        float centerMargin = ForestGameTuning.CharredFallenBeamCenterMarginCells * cell;
        float bxLo = Mathf.Min(xHi, minWx + centerMargin);
        float bxHi = Mathf.Max(xLo, maxWx - centerMargin);
        float bzLo = Mathf.Min(zHi, minWz + centerMargin);
        float bzHi = Mathf.Max(zLo, maxWz - centerMargin);

        int midGx = (fp.MinX + fp.MaxX) / 2;
        int midGz = (fp.MinZ + fp.MaxZ) / 2;
        var woodMb = bucket(midGx, midGz, pal.CharredWood);
        var stoneMb = bucket(midGx, midGz, pal.CharredStoneBase);
        var plasterMb = bucket(midGx, midGz, pal.CharredPlaster);

        int area = fp.SpanX * fp.SpanZ;
        int extra = area >= ForestGameTuning.CharredLargeFootprintArea ? 1 : 0;

        // 1. Fallen charred beams lying flat/barely tilted on the ash floor, low enough to walk over visually.
        int beamRange = ForestGameTuning.CharredFallenBeamMaxCount - ForestGameTuning.CharredFallenBeamMinCount;
        int beamCount = ForestGameTuning.CharredFallenBeamMinCount + extra
            + Mathf.RoundToInt(Hash01(fp.MinX * 37 + fp.MinZ * 71, mapSeed) * Math.Max(0, beamRange - extra));

        for (int i = 0; i < beamCount; i++)
        {
            int key = fp.MinX * 131 + fp.MinZ * 257 + i * 53;
            float cx = Mathf.Lerp(bxLo, bxHi, Hash01(key + 11, mapSeed));
            float cz = Mathf.Lerp(bzLo, bzHi, Hash01(key + 29, mapSeed));
            float len = Mathf.Lerp(ForestGameTuning.CharredFallenBeamMinLen, ForestGameTuning.CharredFallenBeamMaxLen, Hash01(key + 47, mapSeed));
            float yaw = Hash01(key + 73, mapSeed) * ForestGameTuning.CharredHalfCircleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));

            float x0 = Mathf.Clamp(cx - dir.x * (len * 0.5f), xLo, xHi);
            float z0 = Mathf.Clamp(cz - dir.z * (len * 0.5f), zLo, zHi);
            float x1 = Mathf.Clamp(cx + dir.x * (len * 0.5f), xLo, xHi);
            float z1 = Mathf.Clamp(cz + dir.z * (len * 0.5f), zLo, zHi);

            float g0 = Relief.GroundHeight(nav, x0, z0);
            float g1 = Relief.GroundHeight(nav, x1, z1);
            float halfH = ForestGameTuning.CharredFallenBeamHeight * 0.5f;
            float horizLen = Dist2D(x0, z0, x1, z1);
            if (horizLen < ForestGameTuning.CharredWallThickness) continue;
            float lift = Mathf.Tan(Hash01(key + 97, mapSeed) * ForestGameTuning.CharredFallenBeamMaxTiltDeg * Mathf.Deg2Rad) * horizLen;
            bool liftEnd = Hash01(key + 113, mapSeed) < 0.5f;

            Vector3 p0 = new Vector3(x0, g0 + halfH - ForestGameTuning.CharredRubbleSink + (liftEnd ? 0f : lift), z0);
            Vector3 p1 = new Vector3(x1, g1 + halfH - ForestGameTuning.CharredRubbleSink + (liftEnd ? lift : 0f), z1);
            AddBeam(woodMb, p0, p1, ForestGameTuning.CharredFallenBeamThickness, ForestGameTuning.CharredFallenBeamHeight, ForestGameTuning.CharredWoodUvTile);
        }

        // Collect wall cells deterministically so half the rubble clusters near crumbled wall bases.
        var wallCells = new List<(int x, int z)>();
        for (int gz = fp.MinZ; gz <= fp.MaxZ; gz++)
            for (int gx = fp.MinX; gx <= fp.MaxX; gx++)
                if (fp.Cells.Contains((gx, gz))) wallCells.Add((gx, gz));

        Vector3 fpCenter = new Vector3((minWx + maxWx) * 0.5f, 0f, (minWz + maxWz) * 0.5f);
        int rubbleRange = ForestGameTuning.CharredRubbleMaxCount - ForestGameTuning.CharredRubbleMinCount;
        int rubbleCount = ForestGameTuning.CharredRubbleMinCount + extra * 2
            + Mathf.RoundToInt(Hash01(fp.MinX * 83 + fp.MinZ * 41, mapSeed) * Math.Max(0, rubbleRange - extra * 2));

        // 2. Low stone, sooty plaster, and charred wood rubble scattered inside the footprint.
        for (int i = 0; i < rubbleCount; i++)
        {
            int key = fp.MinX * 193 + fp.MinZ * 311 + i * 67;
            float rx, rz;
            if (wallCells.Count > 0 && Hash01(key + 5, mapSeed) < ForestGameTuning.CharredRubbleWallBandChance)
            {
                var wc = wallCells[Math.Abs(key) % wallCells.Count];
                var (wx, wz) = nav.CellToWorld(wc.x, wc.z);
                Vector3 toCenter = new Vector3(fpCenter.x - wx, 0f, fpCenter.z - wz);
                if (toCenter.sqrMagnitude > ForestGameTuning.CharredMinStripLength) toCenter.Normalize();
                float off = Mathf.Lerp(ForestGameTuning.CharredRubbleWallBandOffsetMin, ForestGameTuning.CharredRubbleWallBandOffsetMax,
                    Hash01(key + 17, mapSeed));
                rx = Mathf.Clamp(wx + toCenter.x * off, xLo, xHi);
                rz = Mathf.Clamp(wz + toCenter.z * off, zLo, zHi);
            }
            else
            {
                rx = Mathf.Lerp(xLo, xHi, Hash01(key + 23, mapSeed));
                rz = Mathf.Lerp(zLo, zHi, Hash01(key + 31, mapSeed));
            }

            float matRoll = Hash01(key + 43, mapSeed);
            bool isWoodSplinter = matRoll < ForestGameTuning.CharredRubbleWoodChance;
            MeshBuilder mb = isWoodSplinter
                ? woodMb
                : (matRoll < ForestGameTuning.CharredRubbleWoodChance + ForestGameTuning.CharredRubbleStoneChance ? stoneMb : plasterMb);

            float sx = Mathf.Lerp(ForestGameTuning.CharredRubbleMinSize, ForestGameTuning.CharredRubbleMaxSize, Hash01(key + 59, mapSeed));
            float sz = Mathf.Lerp(ForestGameTuning.CharredRubbleMinSize, ForestGameTuning.CharredRubbleMaxSize, Hash01(key + 71, mapSeed));
            float sy = Mathf.Lerp(ForestGameTuning.CharredRubbleMinHeight, ForestGameTuning.CharredRubbleMaxHeight, Hash01(key + 89, mapSeed));
            if (isWoodSplinter)
            {
                sx *= ForestGameTuning.CharredRubbleWoodLenScale;
                sz *= ForestGameTuning.CharredRubbleWoodDepthScale;
            }

            float yaw = Hash01(key + 101, mapSeed) * ForestGameTuning.CharredFullCircleDeg;
            float pitch = (Hash01(key + 107, mapSeed) - 0.5f) * 2f * ForestGameTuning.CharredRubbleMaxTiltDeg;
            float roll = (Hash01(key + 113, mapSeed) - 0.5f) * 2f * ForestGameTuning.CharredRubbleMaxTiltDeg;
            Quaternion q = Quaternion.Euler(pitch, yaw, roll);
            float gy = Relief.GroundHeight(nav, rx, rz);
            Vector3 center = new Vector3(rx, gy + sy * 0.5f - ForestGameTuning.CharredRubbleSink, rz);
            AddBox(mb, center, q * Vector3.right, q * Vector3.forward, q * Vector3.up, sx, sy, sz, ForestGameTuning.CharredStoneUvTile);
        }
    }

    internal static void AddBeam(MeshBuilder mb, Vector3 p0, Vector3 p1, float width, float height, float uvTile)
    {
        Vector3 delta = p1 - p0;
        float len = delta.magnitude;
        if (len < ForestGameTuning.CharredBeamMinLength) return;
        Vector3 fwd = delta / len;
        Vector3 refUp = Mathf.Abs(Vector3.Dot(fwd, Vector3.up)) > ForestGameTuning.CharredBeamUpDotLimit ? Vector3.right : Vector3.up;
        Vector3 right = Vector3.Cross(refUp, fwd).normalized;
        Vector3 up = Vector3.Cross(fwd, right).normalized;
        AddBox(mb, (p0 + p1) * 0.5f, right, fwd, up, width, height, len, uvTile);
    }

    static bool HasHorizontalNeighbor(CharredFootprint fp, int gx, int gz) =>
        fp.Cells.Contains((gx - 1, gz)) || fp.Cells.Contains((gx + 1, gz));

    static bool HasVerticalNeighbor(CharredFootprint fp, int gx, int gz) =>
        fp.Cells.Contains((gx, gz - 1)) || fp.Cells.Contains((gx, gz + 1));

    static bool IsFootprintCorner(CharredFootprint fp, int gx, int gz) =>
        fp.SpanX >= ForestGameTuning.CharredMinFootprintSpan
        && fp.SpanZ >= ForestGameTuning.CharredMinFootprintSpan
        && (gx == fp.MinX || gx == fp.MaxX)
        && (gz == fp.MinZ || gz == fp.MaxZ);

    static bool IsHouseGableCorner(CharredFootprint fp, int gx, int gz)
    {
        if (!fp.IsHouse || fp.GableSide == 0) return false;
        if (fp.RidgeAlongX)
        {
            int gableX = fp.GableSide < 0 ? fp.MinX : fp.MaxX;
            return gx == gableX && (gz == fp.MinZ || gz == fp.MaxZ);
        }
        int gableZ = fp.GableSide < 0 ? fp.MinZ : fp.MaxZ;
        return gz == gableZ && (gx == fp.MinX || gx == fp.MaxX);
    }

    static bool IsNearHouseGableCorner(CharredFootprint fp, float gxF, float gzF)
    {
        if (!fp.IsHouse || fp.GableSide == 0) return false;
        float rad = ForestGameTuning.CharredCornerProximityRadius;
        if (fp.RidgeAlongX)
        {
            int gableX = fp.GableSide < 0 ? fp.MinX : fp.MaxX;
            return Dist2D(gxF, gzF, gableX, fp.MinZ) < rad || Dist2D(gxF, gzF, gableX, fp.MaxZ) < rad;
        }
        int gableZ = fp.GableSide < 0 ? fp.MinZ : fp.MaxZ;
        return Dist2D(gxF, gzF, fp.MinX, gableZ) < rad || Dist2D(gxF, gzF, fp.MaxX, gableZ) < rad;
    }

    static float Dist2D(float ax, float az, float bx, float bz)
    {
        float dx = ax - bx, dz = az - bz;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // Irregular standing stone monolith matching its blocked cell footprint.
    static void AddStandingStone(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.WallInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out float d);
        float hRand = Hash01(prop.X * 61 + prop.Z * 83, mapSeed);
        float stoneH = Mathf.Lerp(ForestGameTuning.StandingStoneMinHeight, ForestGameTuning.StandingStoneMaxHeight, hRand);
        float rBase = Mathf.Min(w, d) * 0.5f * ForestGameTuning.StandingStoneBaseFill;
        float rTop = rBase * ForestGameTuning.StandingStoneTopTaper;
        float yawRad = Hash01(prop.X * 13 + prop.Z * 47, mapSeed) * Mathf.PI * 2f;

        var mat = ((prop.X + prop.Z + mapSeed) & 1) == 0 ? pal.RockA : pal.RockB;
        AddTaperedPrism(bucket(pal.Stone), origin, rBase * ForestGameTuning.StandingStoneCollarBottomRatio,
            rBase * ForestGameTuning.StandingStoneCollarTopRatio, ForestGameTuning.StandingStoneCollarHeight,
            ForestGameTuning.StandingStoneSides, yawRad + 0.4f);
        AddTaperedPrism(bucket(mat), origin + Vector3.up * (ForestGameTuning.StandingStoneCollarHeight * 0.7f),
            rBase, rTop, stoneH, ForestGameTuning.StandingStoneSides, yawRad);
    }

    // ---------- Procedural enemy stronghold lair structures and props ----------

    // Ruined stone curtain wall matching blocked cells, crumbling lower at free ends with broken merlons.
    static void AddFortWall(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        SiteCatalog.PropBounds(prop, out int minX, out int maxX, out int minZ, out int maxZ);
        float cell = nav.CellSize;
        float uv = ForestGameTuning.FortWallUvTile;
        float span = cell - ForestGameTuning.FortWallInset;
        var stoneMb = bucket(pal.Stone);
        var rockAMb = bucket(pal.RockA);
        var rockBMb = bucket(pal.RockB);

        bool alongX = (maxX - minX) >= (maxZ - minZ);
        for (int gz = minZ; gz <= maxZ; gz++)
            for (int gx = minX; gx <= maxX; gx++)
            {
                var (wx, wz) = nav.CellToWorld(gx, gz);
                float baseY = Relief.GroundHeight(nav, wx, wz);
                float hRand = Hash01(gx * 59 + gz * 83, mapSeed);
                bool isEnd = (minX != maxX && (gx == minX || gx == maxX)) || (minZ != maxZ && (gz == minZ || gz == maxZ));
                float rawH = Mathf.Lerp(ForestGameTuning.FortWallMinHeight, ForestGameTuning.FortWallMaxHeight, hRand);
                float wallH = isEnd ? rawH * Mathf.Lerp(ForestGameTuning.FortWallEndDropRatio, 1f, hRand) : rawH;
                float plinthH = ForestGameTuning.FortWallPlinthHeight;

                AddBox(rockBMb, new Vector3(wx, baseY + plinthH * 0.5f, wz), Vector3.right, Vector3.forward, Vector3.up,
                    cell, plinthH, cell, uv);
                var bodyMb = ((gx + gz + mapSeed) % 3) == 0 ? rockAMb : stoneMb;
                AddBox(bodyMb, new Vector3(wx, baseY + plinthH + (wallH - plinthH) * 0.5f, wz), Vector3.right, Vector3.forward, Vector3.up,
                    span, wallH - plinthH, span, uv);

                // Intermittent surviving battlement merlons along taller runs for a broken castle silhouette.
                if (!isEnd && Hash01(gx * 97 + gz * 41, mapSeed) < ForestGameTuning.FortWallMerlonChance)
                {
                    float mw = alongX ? ForestGameTuning.FortWallMerlonWidth : ForestGameTuning.FortWallMerlonDepth;
                    float md = alongX ? ForestGameTuning.FortWallMerlonDepth : ForestGameTuning.FortWallMerlonWidth;
                    float mh = ForestGameTuning.FortWallMerlonHeight * Mathf.Lerp(0.65f, 1.05f, Hash01(gx * 23 + gz * 67, mapSeed));
                    AddBox(stoneMb, new Vector3(wx, baseY + wallH + mh * 0.5f, wz), Vector3.right, Vector3.forward, Vector3.up,
                        mw, mh, md, uv);
                }
            }
    }

    // Tall gatehouse pier flanking the main stone fort gate (2x2 footprint, taller than curtain wall with footing and crown).
    static void AddFortGatePier(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.FortGatePierInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float hRand = Hash01(prop.X * 67 + prop.Z * 53, mapSeed);
        float plinthH = ForestGameTuning.FortGatePierPlinthHeight;
        float pierH = Mathf.Lerp(ForestGameTuning.FortGatePierMinHeight, ForestGameTuning.FortGatePierMaxHeight, hRand);
        float uv = ForestGameTuning.FortWallUvTile;

        var stoneMb = bucket(pal.Stone);
        var rockAMb = bucket(pal.RockA);
        var rockBMb = bucket(pal.RockB);
        var darkMb = bucket(pal.CaveDark);

        // Stepped stone footing, main gate tower shaft, horizontal belt course, and upper parapet cap.
        AddBox(rockBMb, ToWorld(0f, plinthH * 0.5f, 0f), right, forward, Vector3.up,
            w + ForestGameTuning.FortGatePierPlinthPad, plinthH, d + ForestGameTuning.FortGatePierPlinthPad, uv);
        AddBox(stoneMb, ToWorld(0f, plinthH + pierH * 0.5f, 0f), right, forward, Vector3.up, w, pierH, d, uv);

        float beltY = plinthH + pierH * ForestGameTuning.FortGatePierBeltRatio;
        AddBox(rockAMb, ToWorld(0f, beltY, 0f), right, forward, Vector3.up,
            w + ForestGameTuning.FortGatePierBeltPad, ForestGameTuning.FortGatePierBeltHeight, d + ForestGameTuning.FortGatePierBeltPad, uv);
        float topY = plinthH + pierH;
        AddBox(rockBMb, ToWorld(0f, topY - ForestGameTuning.FortGatePierBeltHeight * 0.5f, 0f), right, forward, Vector3.up,
            w + ForestGameTuning.FortGatePierBeltPad, ForestGameTuning.FortGatePierBeltHeight, d + ForestGameTuning.FortGatePierBeltPad, uv);

        // Corner merlons around the top of the gate pier.
        float ms = ForestGameTuning.FortGatePierMerlonSize;
        float mh = ForestGameTuning.FortGatePierMerlonHeight;
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                AddBox(stoneMb, ToWorld(sx * (halfW - ms * 0.45f), topY + mh * 0.5f, sz * (halfD - ms * 0.45f)),
                    right, forward, Vector3.up, ms, mh, ms, uv);

        // Narrow front (+Z, outer approach) arrow slit framed with dark stone.
        float slitY = plinthH + pierH * 0.72f;
        AddBox(darkMb, ToWorld(0f, slitY, halfD + 0.02f), right, forward, Vector3.up,
            ForestGameTuning.FortTowerSlitWidth, ForestGameTuning.FortTowerSlitHeight * 0.82f, 0.08f, uv);
    }

    // Matches paired 2x2 fort gate piers and spans a broken overhead stone arch high enough to walk under with no new blocked cells.
    static void BuildFortGateArches(CaveMap nav, List<ForestProp> piers, int mapSeed, Palette pal,
        Func<int, int, Material, MeshBuilder> bucket)
    {
        var used = new bool[piers.Count];
        for (int i = 0; i < piers.Count; i++)
        {
            if (used[i]) continue;
            SiteCatalog.PropBounds(piers[i], out int aMinX, out int aMaxX, out int aMinZ, out int aMaxZ);
            for (int j = i + 1; j < piers.Count; j++)
            {
                if (used[j]) continue;
                SiteCatalog.PropBounds(piers[j], out int bMinX, out int bMaxX, out int bMinZ, out int bMaxZ);
                if (aMinZ != bMinZ || aMaxZ != bMaxZ) continue;
                int leftMaxX = aMaxX < bMinX ? aMaxX : bMaxX;
                int rightMinX = aMaxX < bMinX ? bMinX : aMinX;
                int gapCells = rightMinX - leftMaxX - 1;
                if (gapCells <= 0 || gapCells > ForestGameTuning.FortGateMaxArchGapCells) continue;

                used[i] = true;
                used[j] = true;
                int midGx = (leftMaxX + rightMinX) / 2;
                int midGz = (aMinZ + aMaxZ) / 2;
                AddFortGateArch(nav, leftMaxX, rightMinX, aMinZ, aMaxZ, mapSeed, pal, m => bucket(midGx, midGz, m));
                break;
            }
        }
    }

    static void AddFortGateArch(CaveMap nav, int leftPierMaxX, int rightPierMinX, int pierMinZ, int pierMaxZ,
        int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        float halfCell = nav.CellSize * 0.5f;
        float insetHalf = ForestGameTuning.FortGatePierInset * 0.5f;
        var (lWx, z0W) = nav.CellToWorld(leftPierMaxX, pierMinZ);
        var (rWx, z1W) = nav.CellToWorld(rightPierMinX, pierMaxZ);
        float leftFaceX = lWx + halfCell - insetHalf;
        float rightFaceX = rWx - halfCell + insetHalf;
        float span = rightFaceX - leftFaceX;
        if (span <= 0.5f) return;

        float midX = (leftFaceX + rightFaceX) * 0.5f;
        float midZ = (z0W + z1W) * 0.5f;
        float baseY = Relief.GroundHeight(nav, midX, midZ);
        float halfSpan = span * 0.5f;
        float uv = ForestGameTuning.FortWallUvTile;

        var stoneMb = bucket(pal.Stone);
        var rockAMb = bucket(pal.RockA);
        var rockBMb = bucket(pal.RockB);

        // Heavy projecting stone imposts on both inner pier faces where the arch springs.
        float impOver = ForestGameTuning.FortGateImpostOverhang;
        float impH = ForestGameTuning.FortGateImpostHeight;
        float impY = baseY + ForestGameTuning.FortGateImpostY;
        float archD = ForestGameTuning.FortGateArchDepth;
        AddBox(rockBMb, new Vector3(leftFaceX + impOver * 0.5f, impY, midZ), Vector3.right, Vector3.forward, Vector3.up,
            impOver + 0.14f, impH, archD + 0.18f, uv);
        AddBox(rockBMb, new Vector3(rightFaceX - impOver * 0.5f, impY, midZ), Vector3.right, Vector3.forward, Vector3.up,
            impOver + 0.14f, impH, archD + 0.18f, uv);

        // Curved stone voussoirs rising from springline with a dramatic broken gap near the crown.
        int segs = ForestGameTuning.FortGateArchSegments;
        int breakIdx = ((leftPierMaxX + pierMinZ + mapSeed) & 1) == 0
            ? ForestGameTuning.FortGateArchBrokenIndex
            : segs - 1 - ForestGameTuning.FortGateArchBrokenIndex;
        float springY = baseY + ForestGameTuning.FortGateArchSpringY;
        float rise = ForestGameTuning.FortGateArchRise;
        float thick = ForestGameTuning.FortGateArchThick;

        Vector3 ArchPoint(float ang) =>
            new Vector3(midX + halfSpan * Mathf.Cos(ang), springY + rise * Mathf.Sin(ang), midZ);

        for (int s = 0; s < segs; s++)
        {
            if (s == breakIdx) continue;
            float a0 = Mathf.PI * (1f - s / (float)segs);
            float a1 = Mathf.PI * (1f - (s + 1) / (float)segs);
            Vector3 p0 = ArchPoint(a0);
            Vector3 p1 = ArchPoint(a1);
            Vector3 chord = p1 - p0;
            float segLen = chord.magnitude;
            if (segLen < 0.05f) continue;
            Vector3 tangent = chord / segLen;
            Vector3 radialOut = new Vector3(-tangent.y, tangent.x, 0f).normalized;
            if (radialOut.y < 0f && Mathf.Abs(tangent.x) > 0.2f) radialOut = -radialOut;

            bool nearBreak = s == breakIdx - 1 || s == breakIdx + 1;
            float segThick = nearBreak ? thick * 0.84f : thick;
            Vector3 center = (p0 + p1) * 0.5f + radialOut * (segThick * 0.5f);
            var mb = (s & 1) == 0 ? stoneMb : rockAMb;
            AddBox(mb, center, tangent, Vector3.forward, radialOut, segLen + 0.08f, segThick, archD, uv);
        }

        // Broken masonry spandrel shoulders sitting above both arch haunches and tying them into the gate piers.
        float spandrelD = ForestGameTuning.FortGateSpandrelDepth;
        float spandrelW = Mathf.Min(halfSpan * ForestGameTuning.FortGateSpandrelWidthRatio, ForestGameTuning.FortGateSpandrelMaxWidth);
        float spandrelH = rise * ForestGameTuning.FortGateSpandrelHeightRatio;
        float spandrelY = springY + rise * ForestGameTuning.FortGateSpandrelCenterYRatio;
        float rightSpandrelH = spandrelH * ForestGameTuning.FortGateSpandrelRightHeightScale;
        AddBox(rockAMb, new Vector3(leftFaceX + spandrelW * 0.45f, spandrelY, midZ), Vector3.right, Vector3.forward, Vector3.up,
            spandrelW, spandrelH, spandrelD, uv);
        AddBox(stoneMb, new Vector3(rightFaceX - spandrelW * 0.45f, spandrelY - (spandrelH - rightSpandrelH) * 0.5f, midZ), Vector3.right, Vector3.forward, Vector3.up,
            spandrelW, rightSpandrelH, spandrelD, uv);
    }

    // Tall weathered stone corner tower (~2x curtain wall height) with stepped footing, belt course, arrow slits, and broken crown.
    static void AddFortTower(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.FortTowerInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float hRand = Hash01(prop.X * 73 + prop.Z * 43, mapSeed);
        float plinthH = ForestGameTuning.FortTowerPlinthHeight;
        float lowerPlinthH = plinthH * ForestGameTuning.FortTowerPlinthLowerRatio;
        float upperPlinthH = plinthH - lowerPlinthH;
        float towerH = Mathf.Lerp(ForestGameTuning.FortTowerMinHeight, ForestGameTuning.FortTowerMaxHeight, hRand);
        float wt = ForestGameTuning.FortTowerWallThick;
        float uv = ForestGameTuning.FortWallUvTile;

        var stoneMb = bucket(pal.Stone);
        var rockAMb = bucket(pal.RockA);
        var rockBMb = bucket(pal.RockB);
        var darkMb = bucket(pal.CaveDark);
        var woodMb = bucket(pal.DarkWood);

        // Two-tier stepped footing wider than the shaft so the tower clearly reads as its own structure.
        AddBox(rockBMb, ToWorld(0f, lowerPlinthH * 0.5f, 0f), right, forward, Vector3.up,
            w + ForestGameTuning.FortTowerPlinthPadLower, lowerPlinthH, d + ForestGameTuning.FortTowerPlinthPadLower, uv);
        AddBox(rockAMb, ToWorld(0f, lowerPlinthH + upperPlinthH * 0.5f, 0f), right, forward, Vector3.up,
            w + ForestGameTuning.FortTowerPlinthPadUpper, upperPlinthH, d + ForestGameTuning.FortTowerPlinthPadUpper, uv);

        // Tall solid tower shaft, mid-height stone stringcourse, and corbelled crown ledge.
        float coreH = towerH - ForestGameTuning.FortTowerBrokenSideDrop;
        AddBox(stoneMb, ToWorld(0f, plinthH + coreH * 0.5f, 0f), right, forward, Vector3.up, w, coreH, d, uv);
        float beltY = plinthH + coreH * ForestGameTuning.FortTowerBeltYRatio;
        AddBox(rockBMb, ToWorld(0f, beltY, 0f), right, forward, Vector3.up,
            w + ForestGameTuning.FortTowerBeltPad, ForestGameTuning.FortTowerBeltHeight, d + ForestGameTuning.FortTowerBeltPad, uv);
        float upperBase = plinthH + coreH;
        AddBox(rockBMb, ToWorld(0f, upperBase - ForestGameTuning.FortTowerCorbelHeight * 0.5f, 0f), right, forward, Vector3.up,
            w + ForestGameTuning.FortTowerCorbelPad, ForestGameTuning.FortTowerCorbelHeight, d + ForestGameTuning.FortTowerCorbelPad, uv);

        // Dark recessed crown deck visible from above so the broken top reads as a hollow tower crown.
        AddBox(rockBMb, ToWorld(0f, upperBase + 0.04f, 0f), right, forward, Vector3.up,
            Mathf.Max(0.4f, w - wt * 1.9f), 0.08f, Mathf.Max(0.4f, d - wt * 1.9f), uv);

        // Four upper parapet wall sides of uneven ruined heights forming a broken crown.
        float[] sideDrops =
        {
            0f,
            ForestGameTuning.FortTowerBrokenSideDrop * 0.42f,
            ForestGameTuning.FortTowerBrokenSideDrop * 0.82f,
            ForestGameTuning.FortTowerBrokenSideDrop * 0.24f,
        };
        int shift = Math.Abs(prop.X * 7 + prop.Z * 13 + mapSeed) % 4;
        float minPar = ForestGameTuning.FortTowerMinParapetH;
        float hFront = Mathf.Max(minPar, ForestGameTuning.FortTowerBrokenSideDrop - sideDrops[shift]);
        float hBack = Mathf.Max(minPar, ForestGameTuning.FortTowerBrokenSideDrop - sideDrops[(shift + 2) % 4]);
        float hLeft = Mathf.Max(minPar, ForestGameTuning.FortTowerBrokenSideDrop - sideDrops[(shift + 1) % 4]);
        float hRight = Mathf.Max(minPar, ForestGameTuning.FortTowerBrokenSideDrop - sideDrops[(shift + 3) % 4]);

        AddBox(rockAMb, ToWorld(0f, upperBase + hFront * 0.5f, halfD - wt * 0.5f), right, forward, Vector3.up, w, hFront, wt, uv);
        AddBox(rockAMb, ToWorld(0f, upperBase + hBack * 0.5f, -halfD + wt * 0.5f), right, forward, Vector3.up, w, hBack, wt, uv);
        AddBox(stoneMb, ToWorld(-halfW + wt * 0.5f, upperBase + hLeft * 0.5f, 0f), right, forward, Vector3.up, wt, hLeft, d - wt * 2f, uv);
        AddBox(stoneMb, ToWorld(halfW - wt * 0.5f, upperBase + hRight * 0.5f, 0f), right, forward, Vector3.up, wt, hRight, d - wt * 2f, uv);

        // Heavy surviving corner merlons on the broken crown.
        float ms = ForestGameTuning.FortTowerMerlonSize;
        float mh = ForestGameTuning.FortTowerMerlonHeight;
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                if (Hash01(prop.X * 19 + (int)(sx * 31) + (int)(sz * 53), mapSeed) < ForestGameTuning.FortTowerMerlonSkipChance) continue;
                float cornerY = upperBase + Mathf.Max(sz > 0f ? hFront : hBack, sx > 0f ? hRight : hLeft);
                AddBox(stoneMb, ToWorld(sx * (halfW - ms * 0.45f), cornerY + mh * 0.5f, sz * (halfD - ms * 0.45f)),
                    right, forward, Vector3.up, ms, mh, ms, uv);
            }

        // Framed arrow slits on all four faces (upper and lower tiers) plus snapped timber beam in the broken crown.
        float slitUpperY = plinthH + coreH * ForestGameTuning.FortTowerUpperSlitYRatio;
        float slitLowerY = plinthH + coreH * ForestGameTuning.FortTowerLowerSlitYRatio;
        float sw = ForestGameTuning.FortTowerSlitWidth;
        float sh = ForestGameTuning.FortTowerSlitHeight;
        float sp = ForestGameTuning.FortTowerSlitFramePad;
        foreach (float sz in new[] { -1f, 1f })
        {
            float sy = sz > 0f ? slitUpperY : slitLowerY;
            AddBox(rockBMb, ToWorld(0f, sy, sz * (halfD + 0.01f)), right, forward, Vector3.up, sw + sp * 2f, sh + sp * 2f, 0.06f, uv);
            AddBox(darkMb, ToWorld(0f, sy, sz * (halfD + 0.03f)), right, forward, Vector3.up, sw, sh, 0.08f, uv);
        }
        foreach (float sx in new[] { -1f, 1f })
        {
            float sy = sx > 0f ? slitUpperY : slitLowerY;
            AddBox(rockBMb, ToWorld(sx * (halfW + 0.01f), sy, 0f), right, forward, Vector3.up, 0.06f, sh + sp * 2f, sw + sp * 2f, uv);
            AddBox(darkMb, ToWorld(sx * (halfW + 0.03f), sy, 0f), right, forward, Vector3.up, 0.08f, sh, sw, uv);
        }
        AddBeam(woodMb, ToWorld(-halfW * 0.45f, upperBase + 0.22f, -halfD * 0.22f),
            ToWorld(halfW * 0.62f, upperBase + 0.42f, halfD * 0.26f), 0.18f, 0.18f, 0.8f);
    }

    // Collapsed corner tower ruin: clearly low jagged wall stumps with a prominent rubble heap inside its blocked cells.
    static void AddCollapsedTower(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.FortTowerInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float plinthH = ForestGameTuning.CollapsedTowerPlinthHeight;
        float wt = ForestGameTuning.FortTowerWallThick;
        float uv = ForestGameTuning.FortWallUvTile;

        var stoneMb = bucket(pal.Stone);
        var rockAMb = bucket(pal.RockA);
        var rockBMb = bucket(pal.RockB);
        var woodMb = bucket(pal.DarkWood);

        // Low heavy tower footing outlining the collapsed square footprint.
        AddBox(rockBMb, ToWorld(0f, plinthH * 0.5f, 0f), right, forward, Vector3.up, w + 0.14f, plinthH, d + 0.14f, uv);

        // Four low uneven crumbled wall stubs (visibly shorter than the curtain wall).
        float WallH(int salt) => Mathf.Lerp(ForestGameTuning.CollapsedTowerMinWallH, ForestGameTuning.CollapsedTowerMaxWallH,
            Hash01(prop.X * 47 + prop.Z * 89 + salt * 29, mapSeed));
        float hN = WallH(1), hS = WallH(2) * 0.52f, hW = WallH(3) * 0.88f, hE = WallH(4) * 0.65f;

        AddBox(stoneMb, ToWorld(-halfW * 0.12f, plinthH + hN * 0.5f, halfD - wt * 0.5f), right, forward, Vector3.up, w * 0.74f, hN, wt, uv);
        AddBox(rockAMb, ToWorld(-halfW * 0.26f, plinthH + hS * 0.5f, -halfD + wt * 0.5f), right, forward, Vector3.up, w * 0.48f, hS, wt, uv);
        AddBox(rockAMb, ToWorld(-halfW + wt * 0.5f, plinthH + hW * 0.5f, halfD * 0.08f), right, forward, Vector3.up, wt, hW, d * 0.78f, uv);
        AddBox(stoneMb, ToWorld(halfW - wt * 0.5f, plinthH + hE * 0.5f, halfD * 0.20f), right, forward, Vector3.up, wt, hE, d * 0.52f, uv);

        // Stepped central mound of fallen masonry blocks staying strictly inside the blocked footprint.
        float innerHalfW = Mathf.Max(0.35f, halfW - ForestGameTuning.CollapsedTowerRubbleInset);
        float innerHalfD = Mathf.Max(0.35f, halfD - ForestGameTuning.CollapsedTowerRubbleInset);
        AddFacetedBlob(rockBMb, ToWorld(0f, plinthH + ForestGameTuning.CollapsedTowerHeapCenterH * 0.42f, 0f),
            Mathf.Min(innerHalfW, innerHalfD) * 0.84f, ForestGameTuning.CollapsedTowerHeapCenterH, 7, 2, prop.X * 0.5f);

        for (int i = 0; i < ForestGameTuning.CollapsedTowerRubblePieces; i++)
        {
            int key = prop.X * 71 + prop.Z * 103 + i * 37;
            float fracX = (Hash01(key + 3, mapSeed) - 0.5f) * 2f;
            float fracZ = (Hash01(key + 11, mapSeed) - 0.5f) * 2f;
            float rx = fracX * (innerHalfW - 0.26f);
            float rz = fracZ * (innerHalfD - 0.26f);
            float radial = Mathf.Clamp01(Mathf.Sqrt(fracX * fracX + fracZ * fracZ));
            float sz = Mathf.Lerp(0.34f, 0.68f, Hash01(key + 19, mapSeed));
            float sh = Mathf.Lerp(0.24f, 0.52f, Hash01(key + 29, mapSeed));
            float moundLift = (1f - radial) * ForestGameTuning.CollapsedTowerHeapCenterH * 0.65f;
            float yaw = Hash01(key + 41, mapSeed) * ForestGameTuning.CharredFullCircleDeg;
            float tilt = (Hash01(key + 53, mapSeed) - 0.5f) * 24f;
            Quaternion q = Quaternion.Euler(tilt, yaw, -tilt * 0.5f);
            var mb = (i % 3 == 0) ? stoneMb : ((i & 1) == 0 ? rockAMb : rockBMb);
            AddBox(mb, ToWorld(rx, plinthH + moundLift + sh * 0.42f, rz),
                q * right, q * forward, q * Vector3.up, sz, sh, sz * 0.84f, uv);
        }
        AddBeam(woodMb, ToWorld(-innerHalfW * 0.55f, plinthH + 0.16f, -innerHalfD * 0.40f),
            ToWorld(innerHalfW * 0.48f, plinthH + ForestGameTuning.CollapsedTowerHeapCenterH + 0.24f, innerHalfD * 0.35f), 0.18f, 0.16f, 0.8f);
    }

    // Ruined stone fort keep — the tallest piece in the fort — with stepped plinth, belt course, tall buttresses, and broken crown.
    static void AddRuinedKeep(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.RuinedKeepInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float plinthH = ForestGameTuning.RuinedKeepPlinthHeight;
        float wallH = Mathf.Lerp(ForestGameTuning.RuinedKeepMinHeight, ForestGameTuning.RuinedKeepMaxHeight,
            Hash01(prop.X * 53 + prop.Z * 97, mapSeed));
        float wt = ForestGameTuning.RuinedKeepWallThick;
        float uv = ForestGameTuning.FortWallUvTile;

        var stoneMb = bucket(pal.Stone);
        var rockAMb = bucket(pal.RockA);
        var rockBMb = bucket(pal.RockB);
        var darkMb = bucket(pal.CaveDark);
        var woodMb = bucket(pal.DarkWood);

        // Two-tier stepped stone plinth and tall main keep massif.
        AddBox(rockBMb, ToWorld(0f, plinthH * 0.32f, 0f), right, forward, Vector3.up, w + 0.42f, plinthH * 0.64f, d + 0.42f, uv);
        AddBox(rockAMb, ToWorld(0f, plinthH * 0.82f, 0f), right, forward, Vector3.up, w + 0.20f, plinthH * 0.36f, d + 0.20f, uv);
        float solidH = wallH * ForestGameTuning.RuinedKeepSolidRatio;
        AddBox(stoneMb, ToWorld(0f, plinthH + solidH * 0.5f, 0f), right, forward, Vector3.up, w, solidH, d, uv);

        // Mid-height stone stringcourse separating lower and upper stories.
        float beltY = plinthH + solidH * ForestGameTuning.RuinedKeepBeltRatio;
        AddBox(rockBMb, ToWorld(0f, beltY, 0f), right, forward, Vector3.up, w + 0.20f, ForestGameTuning.RuinedKeepBeltHeight, d + 0.20f, uv);

        // Heavy corner buttress turrets rising into broken pinnacles.
        float bs = ForestGameTuning.RuinedKeepButtressSize;
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                float bh = wallH * Mathf.Lerp(0.84f, 1.06f, Hash01(prop.X * 17 + (int)(sx * 43) + (int)(sz * 71), mapSeed));
                AddBox(rockAMb, ToWorld(sx * (halfW - bs * 0.32f), plinthH + bh * 0.5f, sz * (halfD - bs * 0.32f)),
                    right, forward, Vector3.up, bs, bh, bs, uv);
            }

        // Broken upper parapet wall segments creating a dramatic jagged keep crown.
        float topBase = plinthH + solidH;
        float remH = wallH - solidH;
        AddBox(rockBMb, ToWorld(0f, topBase + 0.04f, 0f), right, forward, Vector3.up,
            Mathf.Max(0.5f, w - wt * 2f), 0.08f, Mathf.Max(0.5f, d - wt * 2f), uv);
        AddBox(rockAMb, ToWorld(-halfW * 0.22f, topBase + remH * 0.50f, halfD - wt * 0.5f), right, forward, Vector3.up, w * 0.56f, remH, wt, uv);
        AddBox(stoneMb, ToWorld(halfW * 0.25f, topBase + remH * 0.32f, -halfD + wt * 0.5f), right, forward, Vector3.up, w * 0.50f, remH * 0.64f, wt, uv);
        AddBox(stoneMb, ToWorld(-halfW + wt * 0.5f, topBase + remH * 0.46f, 0f), right, forward, Vector3.up, wt, remH * 0.92f, d, uv);
        AddBox(rockAMb, ToWorld(halfW - wt * 0.5f, topBase + remH * 0.28f, -halfD * 0.16f), right, forward, Vector3.up, wt, remH * 0.56f, d * 0.68f, uv);

        // Recessed dark ruined doorway on the front (+Z) face with stone threshold, jambs, and lintel.
        float doorW = ForestGameTuning.RuinedKeepDoorWidth;
        float doorH = ForestGameTuning.RuinedKeepDoorHeight;
        AddBox(rockBMb, ToWorld(0f, plinthH * 0.5f, halfD + 0.24f), right, forward, Vector3.up, doorW + 0.56f, plinthH, 0.48f, uv);
        AddBox(darkMb, ToWorld(0f, plinthH + doorH * 0.5f, halfD + 0.02f), right, forward, Vector3.up, doorW, doorH, 0.12f, uv);
        foreach (float sx in new[] { -(doorW * 0.5f + 0.12f), doorW * 0.5f + 0.12f })
            AddBox(rockBMb, ToWorld(sx, plinthH + doorH * 0.5f, halfD + 0.06f), right, forward, Vector3.up, 0.24f, doorH + 0.10f, 0.20f, uv);
        AddBox(rockAMb, ToWorld(0f, plinthH + doorH + 0.18f, halfD + 0.08f), right, forward, Vector3.up, doorW + 0.56f, 0.34f, 0.28f, uv);

        // Two tiers of narrow dark arrow slits and snapped dark-wood roof/floor beams across the broken top.
        float slitY1 = plinthH + solidH * 0.36f;
        float slitY2 = plinthH + solidH * 0.74f;
        foreach (float sx in new[] { -halfW * 0.58f, halfW * 0.58f })
        {
            AddBox(darkMb, ToWorld(sx, slitY1, halfD + 0.02f), right, forward, Vector3.up,
                ForestGameTuning.FortTowerSlitWidth, ForestGameTuning.FortTowerSlitHeight, 0.08f, uv);
            AddBox(darkMb, ToWorld(sx, slitY2, halfD + 0.02f), right, forward, Vector3.up,
                ForestGameTuning.FortTowerSlitWidth, ForestGameTuning.FortTowerSlitHeight, 0.08f, uv);
        }
        AddBox(darkMb, ToWorld(0f, slitY2, halfD + 0.02f), right, forward, Vector3.up,
            ForestGameTuning.FortTowerSlitWidth * 1.2f, ForestGameTuning.FortTowerSlitHeight * 1.1f, 0.08f, uv);
        AddBeam(woodMb, ToWorld(-halfW + 0.2f, topBase + 0.18f, -halfD * 0.25f),
            ToWorld(halfW * 0.42f, topBase + 0.32f, -halfD * 0.15f), ForestGameTuning.RuinedKeepBeamWidth, ForestGameTuning.RuinedKeepBeamWidth, 0.8f);
        AddBeam(woodMb, ToWorld(-halfW * 0.35f, topBase + 0.22f, halfD * 0.20f),
            ToWorld(halfW - 0.2f, topBase + 0.08f, halfD * 0.28f), ForestGameTuning.RuinedKeepBeamWidth, ForestGameTuning.RuinedKeepBeamWidth, 0.8f);
    }

    // Low walkable stone rubble scatter inside ruins and beside breaches.
    static void AddRubble(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = Relief.GroundHeight(nav, wx, wz);
        int range = ForestGameTuning.RubbleMaxPieces - ForestGameTuning.RubbleMinPieces;
        int count = ForestGameTuning.RubbleMinPieces + Math.Abs(prop.X * 17 + prop.Z * 31 + mapSeed) % (range + 1);
        var stoneMb = bucket(pal.Stone);
        var rockAMb = bucket(pal.RockA);
        var rockBMb = bucket(pal.RockB);

        for (int i = 0; i < count; i++)
        {
            int key = prop.X * 131 + prop.Z * 211 + i * 53;
            float ang = Hash01(key + 5, mapSeed) * Mathf.PI * 2f;
            float dist = Hash01(key + 13, mapSeed) * ForestGameTuning.RubbleSpreadRadius;
            float sx = Mathf.Lerp(ForestGameTuning.RubbleMinSize, ForestGameTuning.RubbleMaxSize, Hash01(key + 23, mapSeed));
            float sz = Mathf.Lerp(ForestGameTuning.RubbleMinSize, ForestGameTuning.RubbleMaxSize, Hash01(key + 37, mapSeed));
            float sy = Mathf.Lerp(ForestGameTuning.RubbleMinHeight, ForestGameTuning.RubbleMaxHeight, Hash01(key + 47, mapSeed));
            float yaw = Hash01(key + 59, mapSeed) * ForestGameTuning.CharredFullCircleDeg;
            float tilt = (Hash01(key + 71, mapSeed) - 0.5f) * 2f * ForestGameTuning.RubbleMaxTiltDeg;
            Quaternion q = Quaternion.Euler(tilt, yaw, -tilt * 0.5f);
            var mb = (i % 3 == 0) ? stoneMb : ((i & 1) == 0 ? rockAMb : rockBMb);
            AddBox(mb, new Vector3(wx + Mathf.Cos(ang) * dist, baseY + sy * 0.45f, wz + Mathf.Sin(ang) * dist),
                q * Vector3.right, q * Vector3.forward, q * Vector3.up, sx, sy, sz, ForestGameTuning.FortWallUvTile);
        }
    }

    // Defensive wooden palisade wall of sharpened vertical timber logs with horizontal cross-rails.
    static void AddPalisade(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        SiteCatalog.PropBounds(prop, out int minX, out int maxX, out int minZ, out int maxZ);
        float cell = nav.CellSize;
        bool alongX = (maxX - minX) >= (maxZ - minZ);
        var logMb = bucket(pal.Trunk);
        var railMb = bucket(pal.DarkWood);
        int perCell = ForestGameTuning.PalisadeLogsPerCell;
        float step = cell / perCell;

        for (int gz = minZ; gz <= maxZ; gz++)
            for (int gx = minX; gx <= maxX; gx++)
            {
                var (wx, wz) = nav.CellToWorld(gx, gz);
                float baseY = Relief.GroundHeight(nav, wx, wz);
                for (int k = 0; k < perCell; k++)
                {
                    float offset = -cell * 0.5f + (k + 0.5f) * step;
                    int key = gx * 97 + gz * 61 + k * 19;
                    float jitter = (Hash01(key + 7, mapSeed) - 0.5f) * 0.08f;
                    float lx = alongX ? wx + offset : wx + jitter;
                    float lz = alongX ? wz + jitter : wz + offset;
                    float h = Mathf.Lerp(ForestGameTuning.PalisadeMinHeight, ForestGameTuning.PalisadeMaxHeight, Hash01(key + 23, mapSeed));
                    float r = ForestGameTuning.PalisadeLogRadius;
                    float yaw = Hash01(key + 41, mapSeed) * Mathf.PI * 2f;
                    AddTaperedPrism(logMb, new Vector3(lx, baseY, lz), r, r * 0.92f, h, ForestGameTuning.PalisadeLogSides, yaw);
                    AddCone(logMb, new Vector3(lx, baseY + h, lz), r * 0.94f, ForestGameTuning.PalisadeTipHeight, ForestGameTuning.PalisadeLogSides, yaw);
                }

                float rw = alongX ? cell : ForestGameTuning.PalisadeRailThick;
                float rd = alongX ? ForestGameTuning.PalisadeRailThick : cell;
                AddBox(railMb, new Vector3(wx, baseY + ForestGameTuning.PalisadeRailLowY, wz), Vector3.right, Vector3.forward, Vector3.up,
                    rw, ForestGameTuning.PalisadeRailThick, rd, 0.8f);
                AddBox(railMb, new Vector3(wx, baseY + ForestGameTuning.PalisadeRailHighY, wz), Vector3.right, Vector3.forward, Vector3.up,
                    rw, ForestGameTuning.PalisadeRailThick, rd, 0.8f);
            }
    }

    // Pitched canvas ridge tent with wooden poles and dark parted front flap facing prop.Turn.
    static void AddTent(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.TentInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float ridgeH = ForestGameTuning.TentRidgeHeight;
        float eaveH = ForestGameTuning.TentEaveHeight;
        float rise = ridgeH - eaveH;
        float pitchRad = Mathf.Atan2(rise, halfW);
        float pitchDeg = pitchRad * Mathf.Rad2Deg;
        float slopeLen = Mathf.Sqrt(halfW * halfW + rise * rise);

        var clothMat = ((prop.X + prop.Z + mapSeed) & 1) == 0 ? pal.TentClothA : pal.TentClothB;
        var clothMb = bucket(clothMat);
        var woodMb = bucket(pal.DarkWood);
        var darkMb = bucket(pal.CaveDark);

        // Two canvas tent slopes pitching down to +/-X (ridge runs front-to-back along Z).
        foreach (float side in new[] { -1f, 1f })
        {
            Quaternion slopeRot = rot * Quaternion.Euler(0f, 0f, -side * pitchDeg);
            Vector3 sx = slopeRot * Vector3.right;
            Vector3 sy = slopeRot * Vector3.up;
            Vector3 sz = slopeRot * Vector3.forward;
            Vector3 mid = ToWorld(side * halfW * 0.5f, eaveH + rise * 0.5f, 0f);
            AddBox(clothMb, mid, sx, sz, sy, slopeLen, ForestGameTuning.TentClothThick, d, 0.6f);
        }

        // Rear closed canvas triangle, front tent flap triangles, and dark open entrance recess.
        AddGableTriangle(clothMb, ToWorld(-halfW, eaveH, -halfD), ToWorld(halfW, eaveH, -halfD),
            ToWorld(0f, ridgeH, -halfD), -forward, false, w, rise);
        AddGableTriangle(clothMb, ToWorld(-halfW, eaveH, halfD), ToWorld(halfW, eaveH, halfD),
            ToWorld(0f, ridgeH, halfD), forward, true, w, rise);
        float doorW = w * ForestGameTuning.TentDoorWidthRatio;
        // The opening must stay under the gable's slope at its edges, or its corners stick out of the canvas as a black plate.
        float edgeRoof = eaveH + rise * (1f - doorW / w) - ForestGameTuning.TentDoorEdgeMargin;
        float doorH = Mathf.Min(ridgeH * ForestGameTuning.TentDoorHeightRatio, edgeRoof);
        AddBox(darkMb, ToWorld(0f, doorH * 0.5f, halfD + ForestGameTuning.TentDoorDepth * 0.5f), right, forward, Vector3.up, doorW, doorH, ForestGameTuning.TentDoorDepth, 0.5f);

        // Ridge pole and front/rear upright timber poles.
        float ps = ForestGameTuning.TentPoleSize;
        AddBox(woodMb, ToWorld(0f, ridgeH + ps * 0.35f, 0f), right, forward, Vector3.up, ps, ps, d + 0.28f, 0.8f);
        AddBox(woodMb, ToWorld(0f, ridgeH * 0.5f, halfD + 0.04f), right, forward, Vector3.up, ps, ridgeH + 0.12f, ps, 0.8f);
        AddBox(woodMb, ToWorld(0f, ridgeH * 0.5f, -halfD - 0.04f), right, forward, Vector3.up, ps, ridgeH + 0.12f, ps, 0.8f);
    }

    // Elevated plank lookout tower with four corner posts, cross-bracing, deck parapet, and ladder.
    static void AddLookout(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.LookoutInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float deckY = ForestGameTuning.LookoutDeckY;
        float postH = ForestGameTuning.LookoutPostHeight;
        float ps = ForestGameTuning.LookoutPostSize;
        float railH = ForestGameTuning.LookoutRailHeight;
        float rt = ForestGameTuning.LookoutRailThick;

        var woodMb = bucket(pal.DarkWood);
        var plankMb = bucket(pal.Planks);

        // Four corner timber posts and cross-braces.
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                AddBox(woodMb, ToWorld(sx * (halfW - ps * 0.5f), postH * 0.5f, sz * (halfD - ps * 0.5f)),
                    right, forward, Vector3.up, ps, postH, ps, 0.8f);

        AddBeam(woodMb, ToWorld(-halfW + ps, 0.2f, -halfD + ps), ToWorld(halfW - ps, deckY - 0.2f, -halfD + ps), rt, rt, 0.8f);
        AddBeam(woodMb, ToWorld(halfW - ps, 0.2f, -halfD + ps), ToWorld(-halfW + ps, deckY - 0.2f, -halfD + ps), rt, rt, 0.8f);
        AddBeam(woodMb, ToWorld(-halfW + ps, 0.2f, -halfD + ps), ToWorld(-halfW + ps, deckY - 0.2f, halfD - ps), rt, rt, 0.8f);
        AddBeam(woodMb, ToWorld(halfW - ps, 0.2f, halfD - ps), ToWorld(halfW - ps, deckY - 0.2f, -halfD + ps), rt, rt, 0.8f);

        // Plank deck platform and chest-high parapet rails.
        AddBox(plankMb, ToWorld(0f, deckY, 0f), right, forward, Vector3.up, w + 0.16f, ForestGameTuning.LookoutDeckThick, d + 0.16f, 0.6f);
        float railMidY = deckY + railH * 0.5f;
        AddBox(plankMb, ToWorld(0f, railMidY, halfD), right, forward, Vector3.up, w, railH * 0.65f, rt, 0.6f);
        AddBox(plankMb, ToWorld(0f, railMidY, -halfD), right, forward, Vector3.up, w, railH * 0.65f, rt, 0.6f);
        AddBox(plankMb, ToWorld(-halfW, railMidY, 0f), right, forward, Vector3.up, rt, railH * 0.65f, d, 0.6f);
        AddBox(plankMb, ToWorld(halfW, railMidY, 0f), right, forward, Vector3.up, rt, railH * 0.65f, d, 0.6f);

        // Top plank canopy on the four posts.
        AddBox(plankMb, ToWorld(0f, postH + 0.08f, 0f), right, forward, Vector3.up, w + 0.30f, 0.14f, d + 0.30f, 0.6f);

        // Front ladder climbing up to the platform.
        float ladHalf = ForestGameTuning.LookoutLadderWidth * 0.5f;
        Vector3 footL = ToWorld(-ladHalf, 0f, halfD + 0.42f);
        Vector3 topL = ToWorld(-ladHalf, deckY + 0.10f, halfD + 0.04f);
        Vector3 footR = ToWorld(ladHalf, 0f, halfD + 0.42f);
        Vector3 topR = ToWorld(ladHalf, deckY + 0.10f, halfD + 0.04f);
        AddBeam(woodMb, footL, topL, 0.09f, 0.09f, 0.8f);
        AddBeam(woodMb, footR, topR, 0.09f, 0.09f, 0.8f);
        for (int r = 1; r <= ForestGameTuning.LookoutLadderRungs; r++)
        {
            float t = r / (float)(ForestGameTuning.LookoutLadderRungs + 1);
            AddBeam(plankMb, Vector3.Lerp(footL, topL, t), Vector3.Lerp(footR, topR, t), 0.07f, 0.07f, 0.8f);
        }
    }

    // Stacked supply crates and wooden barrel filling the prop footprint.
    static void AddCrateStack(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        SiteCatalog.PropBounds(prop, out int minX, out int maxX, out int minZ, out int maxZ);
        var plankMb = bucket(pal.Planks);
        var trimMb = bucket(pal.DarkWood);
        float cs = ForestGameTuning.CrateBaseSize;
        float small = ForestGameTuning.CrateSmallSize;
        float tr = ForestGameTuning.CrateTrimThick;

        for (int gz = minZ; gz <= maxZ; gz++)
            for (int gx = minX; gx <= maxX; gx++)
            {
                var (wx, wz) = nav.CellToWorld(gx, gz);
                float baseY = Relief.GroundHeight(nav, wx, wz);
                int key = gx * 79 + gz * 43;
                bool barrel = ((gx + gz + mapSeed) & 1) == 1 && (minX != maxX || minZ != maxZ);
                // Scanned chests and wine barrel when the models are there; the code-built stack below is the fallback.
                if (AddScannedStackCell(wx, wz, baseY, key, mapSeed, barrel)) continue;
                if (barrel)
                {
                    AddTaperedPrism(plankMb, new Vector3(wx - 0.14f, baseY, wz), ForestGameTuning.BarrelRadius,
                        ForestGameTuning.BarrelRadius * 0.92f, ForestGameTuning.BarrelHeight, ForestGameTuning.BarrelSides, 0.2f);
                    AddTaperedPrism(trimMb, new Vector3(wx - 0.14f, baseY + 0.18f, wz), ForestGameTuning.BarrelRadius + 0.02f,
                        ForestGameTuning.BarrelRadius + 0.02f, 0.07f, ForestGameTuning.BarrelSides, 0.2f);
                    AddTaperedPrism(trimMb, new Vector3(wx - 0.14f, baseY + 0.56f, wz), ForestGameTuning.BarrelRadius + 0.01f,
                        ForestGameTuning.BarrelRadius + 0.01f, 0.07f, ForestGameTuning.BarrelSides, 0.2f);
                    AddBox(plankMb, new Vector3(wx + 0.24f, baseY + small * 0.5f, wz + 0.12f), Vector3.right, Vector3.forward, Vector3.up, small, small, small, 0.7f);
                }
                else
                {
                    float yaw = (Hash01(key + 11, mapSeed) - 0.5f) * 26f;
                    Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                    Vector3 rx = q * Vector3.right, rz = q * Vector3.forward;
                    AddBox(plankMb, new Vector3(wx, baseY + cs * 0.5f, wz), rx, rz, Vector3.up, cs, cs, cs, 0.6f);
                    // The frames stick out by CoplanarOffset: their top and bottom faces used to be coplanar with the box's (z-fighting).
                    float lift = ForestGameTuning.CoplanarOffset;
                    AddBox(trimMb, new Vector3(wx, baseY + cs - tr * 0.5f + lift * 0.5f, wz), rx, rz, Vector3.up, cs + 0.03f, tr + lift, cs + 0.03f, 0.8f);
                    AddBox(trimMb, new Vector3(wx, baseY + tr * 0.5f - lift * 0.5f, wz), rx, rz, Vector3.up, cs + 0.03f, tr + lift, cs + 0.03f, 0.8f);
                    if (Hash01(key + 29, mapSeed) > 0.35f)
                    {
                        Quaternion q2 = Quaternion.Euler(0f, yaw + 18f, 0f);
                        AddBox(plankMb, new Vector3(wx + 0.04f, baseY + cs + small * 0.5f, wz - 0.04f),
                            q2 * Vector3.right, q2 * Vector3.forward, Vector3.up, small, small, small, 0.7f);
                    }
                }
            }
    }

    // One cell of a crate stack made of scanned props; false (nothing spawned) when a model it needs is missing.
    static bool AddScannedStackCell(float wx, float wz, float baseY, int key, int mapSeed, bool barrel)
    {
        if (!scannedRoot || !ScannedProps.Has("wooden_crate_01") || !ScannedProps.Has("wooden_crate_02")
            || (barrel && !ScannedProps.Has("wine_barrel_01"))) return false;
        string CrateId(int salt) => Hash01(key + salt, mapSeed) < 0.5f ? "wooden_crate_01" : "wooden_crate_02";
        float yaw = (Hash01(key + 11, mapSeed) - 0.5f) * ForestGameTuning.CrateStackYawJitterDeg;
        if (barrel)
        {
            ScannedProps.Spawn(scannedRoot, "wine_barrel_01", new Vector3(wx + ForestGameTuning.CrateStackBarrelOffsetX, baseY, wz), yaw,
                ForestGameTuning.CrateStackBarrelHeight, ScannedProps.Fit.Height);
            ScannedProps.Spawn(scannedRoot, CrateId(41), new Vector3(wx + ForestGameTuning.CrateStackSmallOffsetX, baseY,
                wz + ForestGameTuning.CrateStackSmallOffsetZ), yaw, ForestGameTuning.CrateStackSmallLength);
            return true;
        }
        ScannedProps.Spawn(scannedRoot, CrateId(41), new Vector3(wx, baseY, wz), yaw, ForestGameTuning.CrateStackBaseLength, out Bounds lower);
        if (Hash01(key + 29, mapSeed) > 0.35f) // the upper crate rests on the measured top of the lower one
            ScannedProps.Spawn(scannedRoot, CrateId(43), new Vector3(wx, lower.max.y, wz), yaw + ForestGameTuning.CrateStackTopYawDeg,
                ForestGameTuning.CrateStackTopLength);
        return true;
    }

    // The scanned ring of stones around a fire; false when the model is missing, so the caller sets its own stones.
    static bool AddScannedFireRing(Vector3 center, float yawDegrees, float ringR, float stoneR) =>
        scannedRoot && ScannedProps.Spawn(scannedRoot, "stone_fire_pit", center, yawDegrees,
            2f * (ringR + stoneR) * ForestGameTuning.FirePitRingScale);

    // Lit walkable campfire or larger goblin bonfire with stone ring, crossed logs, glowing flames, and warm point light.
    static void AddFirePit(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket, Transform firesRoot)
    {
        bool isBonfire = prop.Kind == ForestPropKind.Bonfire;
        float scale = (isBonfire ? ForestGameTuning.BonfireScaleMultiplier : 1f) * (prop.Scale > 0f ? prop.Scale : 1f);
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = Relief.GroundHeight(nav, wx, wz);
        Vector3 center = new Vector3(wx, baseY, wz);

        var logMb = bucket(pal.CharredWood);
        var emberMb = bucket(pal.Ember);
        var flameMb = bucket(pal.Flame);

        // Ring of stones around the fire pit.
        float ringR = ForestGameTuning.CampfireRingRadius * scale;
        float stoneR = ForestGameTuning.CampfireStoneRadius * scale;
        if (!AddScannedFireRing(center, Hash01(prop.X * 23, prop.Z + mapSeed) * 360f, ringR, stoneR))
            for (int s = 0; s < ForestGameTuning.CampfireStones; s++)
            {
                float a = 2f * Mathf.PI * s / ForestGameTuning.CampfireStones;
                Vector3 sp = center + new Vector3(Mathf.Cos(a) * ringR, stoneR * 0.65f, Mathf.Sin(a) * ringR);
                AddFacetedBlob(bucket(pal.RockA), sp, stoneR, stoneR * 1.15f, 5, 2, a);
            }

        // Crossed firewood logs (stacked into a pyre for bonfires).
        float logLen = ForestGameTuning.CampfireLogLength * scale;
        float logW = ForestGameTuning.CampfireLogWidth * scale;
        int logCount = isBonfire ? 6 : 4;
        for (int i = 0; i < logCount; i++)
        {
            float a = i * (Mathf.PI / logCount) + Hash01(prop.X * 19 + i * 37, mapSeed) * 0.25f;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            float lift = isBonfire ? 0.34f * scale : 0.14f * scale;
            Vector3 p0 = center - dir * (logLen * 0.5f) + Vector3.up * (logW * 0.5f);
            Vector3 p1 = center + dir * (logLen * 0.22f) + Vector3.up * lift;
            AddBeam(logMb, p0, p1, logW, logW, 0.8f);
        }

        // Glowing ember mound and layered bright flame cones.
        AddFacetedBlob(emberMb, center + Vector3.up * (0.10f * scale), ringR * 0.68f, 0.20f * scale, 6, 2, 0f);
        float flameR = ForestGameTuning.CampfireFlameRadius * scale;
        float flameH = isBonfire ? ForestGameTuning.BonfireFlameHeight : ForestGameTuning.CampfireFlameHeight;
        AddCone(flameMb, center + Vector3.up * (0.12f * scale), flameR, flameH, 5, 0.2f);
        AddCone(flameMb, center + new Vector3(0.08f * scale, 0.10f * scale, 0.06f * scale), flameR * 0.68f, flameH * 0.78f, 5, 1.1f);
        AddCone(emberMb, center + new Vector3(-0.07f * scale, 0.10f * scale, -0.05f * scale), flameR * 0.64f, flameH * 0.72f, 5, 2.3f);

        // Small warm point light illuminating the camp.
        var lightGo = new GameObject(isBonfire ? "LuzHoguera" : "LuzFogata");
        lightGo.transform.SetParent(firesRoot, false);
        lightGo.transform.position = new Vector3(wx, baseY + (isBonfire ? ForestGameTuning.BonfireLightHeight : ForestGameTuning.CampfireLightHeight), wz);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = ForestGameTuning.CampfireLightColor;
        light.range = isBonfire ? ForestGameTuning.BonfireLightRange : ForestGameTuning.CampfireLightRange;
        light.intensity = isBonfire ? ForestGameTuning.BonfireLightIntensity : ForestGameTuning.CampfireLightIntensity;
        light.shadows = LightShadows.None;
    }

    // Crooked goblin hut of protruding dark branches and patched hides with flush sloped front entrance.
    static void AddGoblinHut(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.GoblinHutInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out float d);
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        int sides = ForestGameTuning.GoblinHutSides;
        float radius = Mathf.Min(w, d) * 0.48f;
        float h = ForestGameTuning.GoblinHutHeight * Mathf.Lerp(0.88f, 1.14f, Hash01(prop.X * 67 + prop.Z * 29, mapSeed));
        float leanX = (Hash01(prop.X * 41 + prop.Z * 13, mapSeed) - 0.5f) * 0.34f;
        float leanZ = (Hash01(prop.X * 17 + prop.Z * 83, mapSeed) - 0.5f) * 0.30f;
        Vector3 apex = ToWorld(leanX, h, leanZ);

        var hideMb = bucket(pal.Hide);
        var clothMb = bucket(pal.TentClothB);
        var branchMb = bucket(pal.DarkWood);
        var darkMb = bucket(pal.CaveDark);
        var boneMb = bucket(pal.Bone);

        // Align a flat face of both the hide cone and lower skirt directly with +forward so the entrance sits flush.
        float faceYaw = Mathf.Atan2(forward.z, forward.x) - Mathf.PI / sides;
        float coneH = h * ForestGameTuning.GoblinHutConeHeightRatio;
        float skirtH = h * ForestGameTuning.GoblinHutSkirtHeightRatio;
        float skirtBotR = radius * ForestGameTuning.GoblinHutSkirtBaseRatio;
        float skirtTopR = radius * ForestGameTuning.GoblinHutSkirtTopRatio;
        AddCone(hideMb, origin, radius, coneH, sides, faceYaw);
        AddTaperedPrism(clothMb, origin, skirtBotR, skirtTopR, skirtH, sides, faceYaw);

        // Crooked branch poles radiating up and sticking past the apex.
        for (int s = 0; s < sides; s++)
        {
            float a = faceYaw + 2f * Mathf.PI * s / sides;
            Vector3 foot = origin + new Vector3(Mathf.Cos(a) * (radius + 0.05f), 0f, Mathf.Sin(a) * (radius + 0.05f));
            Vector3 tip = apex + (apex - foot).normalized * (0.42f + Hash01(prop.X * 23 + s * 31, mapSeed) * 0.35f);
            AddBeam(branchMb, foot, tip, ForestGameTuning.GoblinHutPoleRadius, ForestGameTuning.GoblinHutPoleRadius, 0.8f);
        }

        // Flush tilted dark entrance panel hugging the exact flat front skirt slope, framed by branch jambs and bone lintel.
        float apothemScale = Mathf.Cos(Mathf.PI / sides);
        float doorH = Mathf.Min(ForestGameTuning.GoblinHutDoorHeight, h * ForestGameTuning.GoblinHutDoorHeightRatio);
        float doorW = Mathf.Min(ForestGameTuning.GoblinHutDoorWidth, 2f * skirtTopR * Mathf.Sin(Mathf.PI / sides) * 0.96f);
        float zBot = skirtBotR * apothemScale;
        float topFrac = Mathf.Clamp01(doorH / skirtH);
        float zTop = Mathf.Lerp(skirtBotR, skirtTopR, topFrac) * apothemScale;

        Vector3 botCenter = ToWorld(0f, 0f, zBot);
        Vector3 topCenter = ToWorld(0f, doorH, zTop);
        Vector3 upSlope = (topCenter - botCenter).normalized;
        Vector3 outNormal = Vector3.Cross(right, upSlope).normalized;
        float slopeLen = Vector3.Distance(botCenter, topCenter);
        float doorDepth = ForestGameTuning.GoblinHutDoorDepth;

        Vector3 panelCenter = (botCenter + topCenter) * 0.5f - outNormal * (doorDepth * 0.5f - ForestGameTuning.GoblinHutDoorFlushOut);
        AddBox(darkMb, panelCenter, right, outNormal, upSlope, doorW, slopeLen, doorDepth, 0.5f);

        float jambOff = ForestGameTuning.GoblinHutDoorFlushOut + 0.02f;
        Vector3 leftBot = botCenter - right * (doorW * 0.52f) + outNormal * jambOff;
        Vector3 leftTop = topCenter - right * (doorW * 0.42f) + upSlope * 0.08f + outNormal * jambOff;
        Vector3 rightBot = botCenter + right * (doorW * 0.52f) + outNormal * jambOff;
        Vector3 rightTop = topCenter + right * (doorW * 0.42f) + upSlope * 0.08f + outNormal * jambOff;
        AddBeam(branchMb, leftBot, leftTop, 0.09f, 0.09f, 0.8f);
        AddBeam(branchMb, rightBot, rightTop, 0.09f, 0.09f, 0.8f);
        AddBeam(boneMb, topCenter - right * (doorW * 0.46f) + upSlope * 0.06f + outNormal * (jambOff + 0.02f),
            topCenter + right * (doorW * 0.46f) + upSlope * 0.10f + outNormal * (jambOff + 0.02f), 0.06f, 0.06f, 0.8f);
    }

    // Walkable cluster of angled sharpened wooden stakes facing outward.
    static void AddSpikedStakes(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, 0f, out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out _, out _);
        var woodMb = bucket(pal.DarkWood);
        var tipMb = bucket(pal.Planks);
        float leanRad = ForestGameTuning.SpikedStakeLeanDeg * Mathf.Deg2Rad;
        int count = ForestGameTuning.SpikedStakesCount;

        for (int i = 0; i < count; i++)
        {
            int key = prop.X * 67 + prop.Z * 109 + i * 29;
            float lx = -0.32f + 0.64f * i / Mathf.Max(1, count - 1);
            float lz = (Hash01(key + 7, mapSeed) - 0.5f) * 0.26f;
            float len = Mathf.Lerp(ForestGameTuning.SpikedStakeMinLen, ForestGameTuning.SpikedStakeMaxLen, Hash01(key + 19, mapSeed));
            Vector3 dir = (Vector3.up * Mathf.Cos(leanRad) + forward * Mathf.Sin(leanRad)).normalized;
            Vector3 foot = origin + right * lx + forward * lz;
            Vector3 shaftTop = foot + dir * (len - ForestGameTuning.SpikedStakeTipHeight);
            Vector3 tipEnd = foot + dir * len;
            AddBeam(woodMb, foot, shaftTop, ForestGameTuning.SpikedStakeRadius * 2f, ForestGameTuning.SpikedStakeRadius * 2f, 0.8f);
            AddBeam(tipMb, shaftTop, tipEnd, ForestGameTuning.SpikedStakeRadius * 1.1f, ForestGameTuning.SpikedStakeRadius * 1.1f, 0.8f);
        }
        // Horizontal lashing crossbar near base.
        AddBeam(woodMb, origin - right * 0.36f + Vector3.up * 0.26f, origin + right * 0.36f + Vector3.up * 0.28f, 0.07f, 0.07f, 0.8f);
    }

    // Walkable goblin bone totem: crooked pole, crossbar, hanging bones, and bleached skull.
    static void AddBoneTotem(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, 0f, out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out _, out _);
        var woodMb = bucket(pal.DarkWood);
        var boneMb = bucket(pal.Bone);

        float h = ForestGameTuning.BoneTotemHeight * Mathf.Lerp(0.88f, 1.12f, Hash01(prop.X * 53 + prop.Z * 37, mapSeed));
        float lean = (Hash01(prop.X * 29 + prop.Z * 71, mapSeed) - 0.5f) * 0.18f;
        Vector3 top = origin + Vector3.up * h + right * lean;
        AddBeam(woodMb, origin, top, ForestGameTuning.BoneTotemPoleThick, ForestGameTuning.BoneTotemPoleThick, 0.8f);

        float cy = ForestGameTuning.BoneTotemCrossY;
        float halfSpan = ForestGameTuning.BoneTotemCrossSpan * 0.5f;
        Vector3 crossL = origin + Vector3.up * (cy - 0.06f) - right * halfSpan;
        Vector3 crossR = origin + Vector3.up * (cy + 0.06f) + right * halfSpan;
        AddBeam(woodMb, crossL, crossR, 0.08f, 0.08f, 0.8f);

        // Bleached skull mounted near top and dangling bone charms from the crossbar.
        AddFacetedBlob(boneMb, origin + Vector3.up * (cy + 0.24f) + forward * 0.10f,
            ForestGameTuning.BoneTotemSkullRadius, ForestGameTuning.BoneTotemSkullRadius * 1.25f, 6, 2, 0f);
        AddBeam(boneMb, crossL + right * 0.12f, crossL + right * 0.12f + Vector3.down * 0.34f, 0.045f, 0.045f, 0.8f);
        AddBeam(boneMb, crossR - right * 0.12f, crossR - right * 0.12f + Vector3.down * 0.38f, 0.045f, 0.045f, 0.8f);
    }

    // Large rocky beast-den outcrop with a dark recessed cave mouth on the front (+Z) face.
    static void AddCaveOutcrop(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.CaveOutcropInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float h = ForestGameTuning.CaveOutcropHeight;
        float mouthW = w * ForestGameTuning.CaveMouthWidthRatio;
        float mouthH = ForestGameTuning.CaveMouthHeight;
        float mouthD = d * ForestGameTuning.CaveMouthDepthRatio;
        float sideW = (w - mouthW) * 0.5f;

        var rockAMb = bucket(pal.RockA);
        var rockBMb = bucket(pal.RockB);
        var darkMb = bucket(pal.CaveDark);

        // Solid craggy rear rock cliff massif.
        float rearD = d - mouthD;
        AddBox(rockBMb, ToWorld(0f, h * 0.42f, -halfD + rearD * 0.5f), right, forward, Vector3.up, w * 0.94f, h * 0.84f, rearD, 0.45f);
        AddFacetedBlob(rockAMb, ToWorld(0f, h * 0.72f, -halfD * 0.25f), halfW * 0.88f, h * 0.62f, 7, 3, 0.3f);
        AddFacetedBlob(rockBMb, ToWorld(-halfW * 0.48f, h * 0.54f, -halfD * 0.18f), halfW * 0.58f, h * 0.78f, 6, 2, 1.1f);
        AddFacetedBlob(rockAMb, ToWorld(halfW * 0.50f, h * 0.52f, -halfD * 0.12f), halfW * 0.56f, h * 0.74f, 6, 2, 2.0f);

        // Flanking front rock buttresses and overhanging brow crags framing the dark cave mouth.
        foreach (float side in new[] { -1f, 1f })
        {
            float bx = side * (mouthW * 0.5f + sideW * 0.5f);
            AddBox(side < 0f ? rockAMb : rockBMb, ToWorld(bx, mouthH * 0.56f, halfD - mouthD * 0.5f),
                right, forward, Vector3.up, sideW, mouthH * 1.12f, mouthD, 0.45f);
            AddFacetedBlob(side < 0f ? rockBMb : rockAMb, ToWorld(bx, mouthH * 0.45f, halfD - mouthD * 0.35f),
                sideW * 0.68f, mouthH * 0.95f, 6, 2, side + Hash01(prop.X * 19, mapSeed));
        }

        // Overhanging rock arch/lintel above the cave mouth and pitch-dark interior void.
        float browH = h - mouthH;
        AddBox(rockAMb, ToWorld(0f, mouthH + browH * 0.38f, halfD - mouthD * 0.45f), right, forward, Vector3.up,
            mouthW + sideW * 0.9f, browH * 0.76f, mouthD * 1.05f, 0.45f);
        AddFacetedBlob(rockBMb, ToWorld(0f, mouthH + browH * 0.52f, halfD - mouthD * 0.40f),
            mouthW * 0.72f, browH * 0.85f, 6, 2, 0.7f);
        AddBox(darkMb, ToWorld(0f, mouthH * 0.5f, halfD - mouthD * 0.72f), right, forward, Vector3.up,
            mouthW + 0.08f, mouthH + 0.04f, mouthD * 0.65f, 0.5f);
    }

    // Wolf den, after real ones (rock crevices and banks under roots, hidden, bones at the mouth): a rocky knoll with
    // crags and a ragged arch low in its face for a mouth, an earthen burrow inside where the pack sleeps, half-buried boulders and roots
    // hanging over the entrance. Cells in [min, max] are the hill (back block and wings) plus the walk-in hollow, which
    // the burrow never narrows: its walls bulge only outwards from the hollow's edge.
    static void AddWolfDen(CaveMap nav, int minX, int maxX, int minZ, int maxZ, (int X0, int X1, int Z0, int Z1) hollow,
        float turn, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wMinX, wMinZ) = nav.CellToWorld(minX, minZ);
        var (wMaxX, wMaxZ) = nav.CellToWorld(maxX, maxZ);
        float cx = (wMinX + wMaxX) * 0.5f, cz = (wMinZ + wMaxZ) * 0.5f;
        // Meadows slope, and rise behind the ridge: the burrow keeps its headroom over the highest floor cell of the
        // hollow, and the rock reaches under the lowest ground of the whole footprint.
        float low = float.MaxValue, high = float.MinValue;
        for (int z = minZ; z <= maxZ; z++)
            for (int x = minX; x <= maxX; x++)
            {
                var (wx, wz) = nav.CellToWorld(x, z);
                float g = Relief.GroundHeight(nav, wx, wz);
                low = Mathf.Min(low, g);
                if (x >= hollow.X0 && x <= hollow.X1 && z >= hollow.Z0 && z <= hollow.Z1) high = Mathf.Max(high, g);
            }
        var origin = new Vector3(cx, high, cz);
        var rot = Quaternion.Euler(0f, turn, 0f);
        Vector3 right = rot * Vector3.right, forward = rot * Vector3.forward; // forward = out of the mouth
        float halfW = WolfDenTuning.Width * nav.CellSize * 0.5f, halfD = WolfDenTuning.Depth * nav.CellSize * 0.5f, cell = nav.CellSize;
        Vector3 At(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;
        Vector3 Dir(Vector3 local) => right * local.x + Vector3.up * local.y + forward * local.z;

        float foot = high - low + ForestGameTuning.WolfDenFootSink; // buried below the lowest ground so no gap shows
        float seed = Hash01(minX * 31 + minZ * 17, mapSeed) * 100f;
        // Smooth lumps over the surface: a few long sine waves with seeded phases, in [-1, 1].
        float Lumps(float a, float z) =>
            0.5f * Mathf.Sin(3f * a + seed + 1.3f * z) + 0.3f * Mathf.Sin(7f * a + seed * 1.7f - 2.1f * z)
            + 0.2f * Mathf.Sin(11f * a + seed * 2.3f + 3.7f * z);
        // Superellipse arc from right ground (a = 0) over the top to left ground (a = pi); higher n, straighter walls.
        Vector2 Arc(float a, float halfWidth, float height, float n)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / n) * halfWidth;
            float y = Mathf.Pow(Mathf.Abs(s), 2f / n);
            return new Vector2(x, (height + foot) * y - foot);
        }

        const int across = 48, along = 14;
        float mouthZ = halfD + ForestGameTuning.WolfDenMouthReach, backZ = -halfD - ForestGameTuning.WolfDenMoundTail;
        float holeBackZ = halfD - WolfDenTuning.HollowDepth * cell - 0.05f, moundMidZ = ForestGameTuning.WolfDenMoundCrestZ;
        float moundW = halfW + ForestGameTuning.WolfDenRidgeDive, moundH = ForestGameTuning.WolfDenMoundHeight;
        float knollW = ForestGameTuning.WolfDenKnollHalfWidth, knollN = ForestGameTuning.WolfDenMoundRoundness;
        // Rock height across the ridge (x from its middle): the knoll round the mouth, or the ridge, which stands
        // RidgeCap over the meadow hill behind it and sinks into the ground at its ends.
        // Highest ground across the footprint at x, over the hollow's floor: the meadow slopes along 31 m and rises
        // behind the ridge, and the rock must stand over all of it.
        float ColTop(float x)
        {
            float m = float.MinValue;
            for (float z = -halfD + cell * 0.5f; z < halfD; z += cell)
            {
                var p = At(x, 0f, z);
                m = Mathf.Max(m, Relief.GroundHeight(nav, p.x, p.z));
            }
            return m - origin.y;
        }
        float Profile(float x)
        {
            float kx = Mathf.Abs(x) / knollW;
            float knoll = kx < 1f ? (moundH + foot) * Mathf.Pow(1f - Mathf.Pow(kx, knollN), 1f / knollN) - foot : -foot;
            // Never under the ground inside the footprint: the rock only dives past its ends.
            float dive = Mathf.Clamp01((Mathf.Abs(x) - halfW) / ForestGameTuning.WolfDenRidgeDive);
            float top = Mathf.Max(ColTop(x), WolfDenTuning.RidgeRise * WolfDens.RidgeProfile(x / cell)) + ForestGameTuning.WolfDenRidgeCap;
            float ridge = top - (top + foot) * Relief.Smoothstep(dive);
            return Mathf.Max(knoll, ridge);
        }
        // Along the den: full height over the whole footprint, easing a little towards the face, and sloping into the
        // ground over the tail behind it.
        float shoulderZ = -halfD;
        float Swell(float z)
        {
            if (z >= shoulderZ) return Mathf.Lerp(1f, 0.93f, (z - shoulderZ) / (mouthZ - shoulderZ));
            float t = Mathf.Clamp01((shoulderZ - z) / (shoulderZ - backZ));
            return Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
        }
        float TopY(float x, float z) => (Profile(x) + foot) * Swell(z) - foot;
        float holeW = WolfDenTuning.HollowWidth * cell * 0.5f + ForestGameTuning.WolfDenBurrowSideRoom, holeH = ForestGameTuning.WolfDenBurrowHeight;

        // A grid of points (slices along the den, points across from right to left), drawn with smooth normals that
        // face `outward`. The grid runs the same way everywhere, so which side faces out is decided once, at the top of
        // its middle slice, and holds for every quad (deciding per quad flipped some on the low, lumpy ends).
        void Skin(MeshBuilder mb, Vector3[,] pts, bool outward, float uvTile)
        {
            int ni = pts.GetLength(0), nj = pts.GetLength(1);
            int mi = ni / 2, mj = nj / 2;
            var midN = Vector3.Cross(pts[mi + 1, mj] - pts[mi, mj], pts[mi, mj + 1] - pts[mi, mj]);
            bool flip = (midN.y > 0f) != outward; // at the top of the arch, out of the rock is up
            var idx = new int[ni, nj];
            for (int i = 0; i < ni; i++)
                for (int j = 0; j < nj; j++)
                {
                    var dz = pts[Mathf.Min(i + 1, ni - 1), j] - pts[Mathf.Max(i - 1, 0), j];
                    var da = pts[i, Mathf.Min(j + 1, nj - 1)] - pts[i, Mathf.Max(j - 1, 0)];
                    var n = Vector3.Cross(dz, da);
                    if (n.sqrMagnitude < 1e-8f) n = Vector3.Cross(Vector3.forward, Vector3.left);
                    if (flip) n = -n;
                    var p = pts[i, j];
                    idx[i, j] = mb.Add(At(p.x, p.y, p.z), new Vector2(j * 0.45f, p.z) * uvTile, Dir(n.normalized));
                }
            for (int i = 0; i + 1 < ni; i++)
                for (int j = 0; j + 1 < nj; j++)
                {
                    int a = idx[i, j], b = idx[i + 1, j], c = idx[i + 1, j + 1], d = idx[i, j + 1];
                    if (!flip) { mb.Tri(a, b, c); mb.Tri(a, c, d); }
                    else { mb.Tri(a, c, b); mb.Tri(a, d, c); }
                }
        }

        // Outer rock: the ridge with the knoll in its middle, from the buried tail at the back to a leaning face.
        var outer = new Vector3[along, across];
        for (int i = 0; i < along; i++)
        {
            float z = Mathf.Lerp(backZ, mouthZ, i / (along - 1f));
            for (int j = 0; j < across; j++)
            {
                float a = Mathf.PI * j / (across - 1f);
                float qx = moundW * (1f - 2f * j / (across - 1f)); // evenly spaced along the ridge: no thin fins at the ends
                var q = new Vector2(qx, TopY(qx, z));
                float bump = 1f + ForestGameTuning.WolfDenMoundLumps * Mathf.Max(-0.35f, Lumps(a * 3f, z));
                float y = (q.y + foot) * bump - foot;
                // The face leans back as it rises, more on some ribs than others; front slices only, so slices stay in order.
                float front = Mathf.Clamp01((z - shoulderZ) / (mouthZ - shoulderZ));
                float lean = ForestGameTuning.WolfDenFaceLean * front * front * Mathf.Max(0f, y) / moundH * (0.8f + 0.25f * Lumps(a + 2f, 0f));
                outer[i, j] = new Vector3(q.x, y, z - lean);
            }
        }
        Skin(bucket(pal.RockB), outer, true, 0.5f);

        // Burrow: an arch from just behind the hollow's back to the mouth, walls bulging only outwards.
        const int burrowSlices = 8;
        var inner = new Vector3[burrowSlices, across];
        for (int i = 0; i < burrowSlices; i++)
        {
            float z = Mathf.Lerp(holeBackZ, mouthZ, i / (burrowSlices - 1f));
            for (int j = 0; j < across; j++)
            {
                float a = Mathf.PI * j / (across - 1f);
                var q = Arc(a, holeW, holeH, ForestGameTuning.WolfDenBurrowSquareness);
                float bulge = 1f + ForestGameTuning.WolfDenBurrowLumps * (Lumps(a + 1.1f, z) + 1f) * 0.5f;
                inner[i, j] = new Vector3(q.x * bulge, (q.y + foot) * bulge - foot, z);
            }
        }
        var earth = bucket(pal.GraveEarth);
        Skin(earth, inner, false, 0.6f);

        // Back of the burrow: a shallow dished wall closing the arch, facing into the hollow.
        int centre = earth.Add(At(0f, holeH * 0.35f, holeBackZ - 0.35f), new Vector2(0.5f, 0.5f), forward);
        var backRing = new int[across];
        for (int j = 0; j < across; j++)
            backRing[j] = earth.Add(At(inner[0, j].x, inner[0, j].y, inner[0, j].z), new Vector2(j * 0.3f, 0f), forward);
        for (int j = 0; j + 1 < across; j++) earth.Tri(centre, backRing[j], backRing[j + 1]);
        earth.Tri(centre, backRing[across - 1], backRing[0]); // the strip along the floor

        // Face round the mouth: joins the mound's front slice to the burrow's mouth arch.
        var faceMb = bucket(pal.RockA);
        var oRing = new int[across];
        var iRing = new int[across];
        for (int j = 0; j < across; j++)
        {
            var o = outer[along - 1, j]; var n = inner[burrowSlices - 1, j];
            oRing[j] = faceMb.Add(At(o.x, o.y, o.z), new Vector2(o.x, o.y) * 0.5f, (forward + Vector3.up * 0.4f).normalized);
            iRing[j] = faceMb.Add(At(n.x, n.y, n.z), new Vector2(n.x, n.y) * 0.5f, forward);
        }
        for (int j = 0; j + 1 < across; j++)
        {
            faceMb.Tri(oRing[j], iRing[j + 1], iRing[j]);
            faceMb.Tri(oRing[j], oRing[j + 1], iRing[j + 1]);
        }

        // Crags breaking the hill's skin: on the top, jutting from the face beside the mouth, and scree round the foot
        // (never inside: the nearest ones start past the hollow, and none reaches more than ~0.4 m past the footprint).
        var rockA = bucket(pal.RockA);
        float yaw0 = seed;
        AddFacetedBlob(rockA, At(-1.4f, TopY(-1.4f, moundMidZ) - 0.1f, moundMidZ), 1.2f, 1.7f, 7, 3, yaw0);
        AddFacetedBlob(rockA, At(2.3f, TopY(2.3f, moundMidZ - 1.2f) - 0.2f, moundMidZ - 1.2f), 1.0f, 1.5f, 7, 3, yaw0 + 1.1f);
        AddFacetedBlob(rockA, At(0.4f, TopY(0.4f, mouthZ - 1.1f) - 0.5f, mouthZ - 1.1f), 1.2f, 0.9f, 7, 3, yaw0 + 2.3f); // brow over the mouth
        foreach (float s in new[] { -1f, 1f })
        {
            AddFacetedBlob(rockA, At(s * (holeW + 0.85f), 0.1f, mouthZ - 0.25f), 0.75f, 1.1f, 7, 3, yaw0 + s); // half buried
            AddFacetedBlob(rockA, At(s * (holeW + 2.5f), 0.9f, mouthZ - 0.8f), 1.1f, 2.4f, 7, 3, yaw0 + 3f * s); // slab in the face
            for (int k = 0; k < 3; k++) // crags along the ridge's top
            {
                float x = s * (6.5f + 2.6f * k + Hash01(k * 17 + (int)s * 5, mapSeed) * 0.8f);
                float z = moundMidZ + (Hash01(k * 23 + (int)s * 7, mapSeed) - 0.5f) * 2f;
                AddFacetedBlob(rockA, At(x, TopY(x, z) - 0.2f, z), 0.9f - 0.1f * k, 1.6f, 6, 3, yaw0 + 2f * s + k); // taller than wide: crags, not plates
            }
            AddFacetedBlob(rockA, At(s * 1.6f, 0.2f, backZ + 0.6f), 0.9f, 0.9f, 6, 2, yaw0 + 5f * s); // scree on the tail
        }

        // Thin dark roots hanging over the mouth from the mound above, each a few kinked segments; tips stay over head height.
        var rootMb = bucket(pal.DarkWood);
        void HangRoot(int r, float x, float z, float drop)
        {
            // Hang from the arch as drawn, bulge included, so no gap shows between root and rock.
            float ra = Mathf.Acos(Mathf.Clamp(x / holeW, -1f, 1f));
            float rootBulge = 1f + ForestGameTuning.WolfDenBurrowLumps * (Lumps(ra + 1.1f, z) + 1f) * 0.5f;
            float archY = (Arc(ra, holeW, holeH, ForestGameTuning.WolfDenBurrowSquareness).y + foot) * rootBulge - foot;
            drop = Mathf.Min(drop, archY - ForestGameTuning.WolfDenRootLowestTip);
            if (drop < 0.05f) return;
            const float rootRise = 0.4f; // the root comes out of the rock this far over the arch's edge
            var p = At(x, archY + rootRise, z - 0.1f);
            const int segs = 4;
            for (int k = 0; k < segs; k++)
            {
                float jx = (Hash01(r * 7 + k * 3, mapSeed) - 0.5f) * 0.12f, jz = Hash01(r * 5 + k * 11, mapSeed) * 0.05f;
                var q = p + right * jx + forward * jz + Vector3.down * ((drop + rootRise) / segs);
                float t = Mathf.Lerp(0.035f, 0.012f, k / (segs - 1f));
                AddBeam(rootMb, p, q, t, t, 0.8f);
                p = q;
            }
        }
        for (int r = 0; r < ForestGameTuning.WolfDenRootCount; r++)
        {
            float f = (r + 0.5f) / ForestGameTuning.WolfDenRootCount;
            float x = Mathf.Lerp(-holeW * 0.8f, holeW * 0.8f, f) + (Hash01(r * 13, mapSeed) - 0.5f) * 0.35f;
            HangRoot(r, x, mouthZ, Mathf.Lerp(0.15f, ForestGameTuning.WolfDenRootMaxDrop, Hash01(r * 29, mapSeed)));
        }

        // Inside the hollow, where the pack sleeps: a nest of trodden dry grass, gnawed bones and a skull by the
        // walls, stones along the wall feet and roots through the ceiling. Flat or against the walls, so nothing trips
        // the player, and the bones keep off the back row where the leftovers lie.
        float floorBackZ = halfD - WolfDenTuning.HollowDepth * cell, nestZ = floorBackZ + cell * 1.75f;
        Vector3 Floor(float lx, float lz, float lift)
        {
            var w = At(lx, 0f, lz);
            return new Vector3(w.x, Relief.GroundHeight(nav, w.x, w.z) + lift, w.z);
        }
        for (int r = 0; r < ForestGameTuning.WolfDenInnerRoots; r++)
        {
            float x = (Hash01(r * 41 + 3, mapSeed) - 0.5f) * holeW;
            float z = floorBackZ + cell * (0.7f + 1.6f * (r + Hash01(r * 43, mapSeed)) / ForestGameTuning.WolfDenInnerRoots);
            HangRoot(ForestGameTuning.WolfDenRootCount + r, x, z, ForestGameTuning.WolfDenRootMaxDrop);
        }

        var bedMb = bucket(pal.DenBedding);
        AddFacetedBlob(bedMb, Floor(0f, nestZ, 0f), 0.7f, 0.08f, 9, 2, seed); // the trodden middle
        for (int k = 0; k < 22; k++) // a raised rim of pushed-up grass round it, overlapping into one ring: a nest, not a stain
        {
            float a = k * Mathf.PI / 11f + (Hash01(k * 31 + 11, mapSeed) - 0.5f) * 0.2f;
            AddFacetedBlob(bedMb, Floor(Mathf.Cos(a) * 0.74f, nestZ + Mathf.Sin(a) * 0.54f, 0f),
                0.15f + Hash01(k * 33 + 12, mapSeed) * 0.05f, 0.18f + Hash01(k * 35 + 13, mapSeed) * 0.06f, 9, 2, a);
        }
        for (int k = 0; k < ForestGameTuning.WolfDenStrawStrands; k++)
        {
            float a = Hash01(k * 37 + 1, mapSeed) * Mathf.PI * 2f, rr = Hash01(k * 53 + 2, mapSeed) * 1.05f;
            float sx = Mathf.Clamp(Mathf.Cos(a) * rr, -holeW + 0.2f, holeW - 0.2f), sz = nestZ + Mathf.Sin(a) * rr * 0.8f;
            float ta = a + (Hash01(k * 61 + 3, mapSeed) - 0.5f) * 2f;
            float dx = Mathf.Cos(ta) * 0.2f, dz = Mathf.Sin(ta) * 0.2f;
            float lift = rr < 0.6f ? 0.05f : rr < 0.9f ? 0.13f : 0.015f; // on the mat, over the rim, or loose on the floor
            AddBeam(bedMb, Floor(sx - dx, sz - dz, lift), Floor(sx + dx, sz + dz, lift), 0.022f, 0.01f, 0.8f);
        }
        var boneMb = bucket(pal.Bone);
        for (int k = 0; k < ForestGameTuning.WolfDenGnawedBones; k++)
        {
            float s = (k & 1) == 0 ? -1f : 1f;
            float x = s * (holeW - 0.35f - Hash01(k * 83 + 5, mapSeed) * 0.25f);
            float z = floorBackZ + cell * (1.05f + Hash01(k * 89 + 6, mapSeed) * 1.7f);
            float ang = (Hash01(k * 97 + 7, mapSeed) - 0.5f) * 1.4f; // roughly along the wall
            float len = Mathf.Lerp(ForestGameTuning.BoneMinLen, ForestGameTuning.BoneMaxLen, Hash01(k * 101 + 8, mapSeed));
            float dx = Mathf.Sin(ang) * len * 0.5f, dz = Mathf.Cos(ang) * len * 0.5f;
            var p0 = Floor(x - dx, z - dz, 0.04f); var p1 = Floor(x + dx, z + dz, 0.04f);
            AddBeam(boneMb, p0, p1, ForestGameTuning.BoneThick, ForestGameTuning.BoneThick, 0.8f);
            AddFacetedBlob(boneMb, p0, ForestGameTuning.BoneThick * 1.2f, ForestGameTuning.BoneThick * 1.2f, 5, 2, ang);
            AddFacetedBlob(boneMb, p1, ForestGameTuning.BoneThick * 1.2f, ForestGameTuning.BoneThick * 1.2f, 5, 2, ang);
        }
        float skullSide = Hash01(7, mapSeed) < 0.5f ? -1f : 1f;
        AddFacetedBlob(boneMb, Floor(skullSide * (holeW - 0.45f), floorBackZ + cell * 1.5f, 0.08f), 0.12f, 0.14f, 6, 2, seed);
        AddFacetedBlob(boneMb, Floor(skullSide * (holeW - 0.38f), floorBackZ + cell * 1.5f + 0.13f, 0.05f), 0.07f, 0.07f, 5, 2, seed); // snout

        for (int k = 0; k < ForestGameTuning.WolfDenWallPebbles; k++)
        {
            float s = (k & 1) == 0 ? -1f : 1f;
            float z = floorBackZ + cell * (0.15f + 2.7f * Hash01(k * 107 + 9, mapSeed));
            float r = 0.07f + Hash01(k * 109 + 10, mapSeed) * 0.11f;
            AddFacetedBlob(rockA, Floor(s * (holeW + 0.02f), z, r * 0.3f), r, r * 1.3f, 6, 2, seed + k); // half into the wall
        }
    }

    // Craggy multi-cell or single-cell blocking boulder mass for beast dens.
    static void AddBoulder(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.BoulderInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out float d);
        float h = Mathf.Lerp(ForestGameTuning.BoulderMinHeight, ForestGameTuning.BoulderMaxHeight,
            Hash01(prop.X * 43 + prop.Z * 67, mapSeed));
        var mbA = bucket(((prop.X + prop.Z + mapSeed) & 1) == 0 ? pal.RockA : pal.RockB);
        var mbB = bucket(((prop.X + prop.Z + mapSeed) & 1) == 0 ? pal.RockB : pal.RockA);
        float yaw = prop.Turn * Mathf.Deg2Rad;

        float mainR = Mathf.Max(w, d) * 0.46f;
        AddFacetedBlob(mbA, origin + Vector3.up * (h * 0.42f), mainR, h * 0.88f, 6, 3, yaw);
        AddFacetedBlob(mbB, origin + right * (w * 0.22f) + Vector3.up * (h * 0.30f), mainR * 0.68f, h * 0.64f, 6, 2, yaw + 0.9f);
        if (prop.Width > 1 || prop.Depth > 1)
            AddFacetedBlob(mbA, origin - forward * (d * 0.20f) + Vector3.up * (h * 0.34f), mainR * 0.62f, h * 0.70f, 5, 2, yaw + 1.8f);
    }

    // Walkable scatter of bleached bones and weathered skull.
    static void AddBones(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = Relief.GroundHeight(nav, wx, wz);
        var boneMb = bucket(pal.Bone);

        for (int i = 0; i < ForestGameTuning.BonesScatterCount; i++)
        {
            int key = prop.X * 89 + prop.Z * 137 + i * 41;
            float ang = Hash01(key + 5, mapSeed) * Mathf.PI * 2f;
            float len = Mathf.Lerp(ForestGameTuning.BoneMinLen, ForestGameTuning.BoneMaxLen, Hash01(key + 13, mapSeed));
            float ox = (Hash01(key + 23, mapSeed) - 0.5f) * 0.46f;
            float oz = (Hash01(key + 31, mapSeed) - 0.5f) * 0.46f;
            Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            Vector3 p0 = new Vector3(wx + ox, baseY + 0.04f, wz + oz) - dir * (len * 0.5f);
            Vector3 p1 = new Vector3(wx + ox, baseY + 0.04f, wz + oz) + dir * (len * 0.5f);
            AddBeam(boneMb, p0, p1, ForestGameTuning.BoneThick, ForestGameTuning.BoneThick, 0.8f);
            AddFacetedBlob(boneMb, p0, ForestGameTuning.BoneThick * 1.1f, ForestGameTuning.BoneThick * 1.1f, 5, 2, ang);
            AddFacetedBlob(boneMb, p1, ForestGameTuning.BoneThick * 1.1f, ForestGameTuning.BoneThick * 1.1f, 5, 2, ang);
        }
        AddFacetedBlob(boneMb, new Vector3(wx + 0.08f, baseY + 0.09f, wz - 0.06f), 0.13f, 0.14f, 6, 2, prop.Turn * Mathf.Deg2Rad);
    }

    // Small weathered stone mausoleum with stepped plinth, pilasters, recessed tomb doorway, and pitched stone roof.
    static void AddMausoleum(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.MausoleumInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float plinthH = ForestGameTuning.MausoleumPlinthHeight;
        float wallH = ForestGameTuning.MausoleumWallHeight;
        float wallTop = plinthH + wallH;
        float uv = ForestGameTuning.FortWallUvTile;

        var stoneMb = bucket(pal.Stone);
        var rockAMb = bucket(pal.RockA);
        var rockBMb = bucket(pal.RockB);
        var darkMb = bucket(pal.CaveDark);

        // Two-step stone base plinth and main ashlar crypt chamber.
        AddBox(rockBMb, ToWorld(0f, plinthH * 0.30f, 0f), right, forward, Vector3.up, w + 0.34f, plinthH * 0.60f, d + 0.34f, uv);
        AddBox(rockAMb, ToWorld(0f, plinthH * 0.80f, 0f), right, forward, Vector3.up, w + 0.14f, plinthH * 0.40f, d + 0.14f, uv);
        AddBox(stoneMb, ToWorld(0f, plinthH + wallH * 0.5f, 0f), right, forward, Vector3.up, w, wallH, d, uv);

        // Corner pilasters and heavy stone cornice.
        float pw = ForestGameTuning.MausoleumPilasterWidth;
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                AddBox(rockAMb, ToWorld(sx * (halfW - pw * 0.35f), plinthH + wallH * 0.5f, sz * (halfD - pw * 0.35f)),
                    right, forward, Vector3.up, pw, wallH, pw, uv);
        AddBox(rockBMb, ToWorld(0f, wallTop + 0.08f, 0f), right, forward, Vector3.up, w + 0.24f, 0.20f, d + 0.24f, uv);

        // Recessed dark tomb door on the front (+Z) face with carved stone lintel and side jambs.
        float doorW = ForestGameTuning.MausoleumDoorWidth;
        float doorH = ForestGameTuning.MausoleumDoorHeight;
        AddBox(darkMb, ToWorld(0f, plinthH + doorH * 0.5f, halfD + 0.02f), right, forward, Vector3.up, doorW, doorH, 0.10f, uv);
        foreach (float sx in new[] { -(doorW * 0.5f + 0.10f), doorW * 0.5f + 0.10f })
            AddBox(rockBMb, ToWorld(sx, plinthH + doorH * 0.5f, halfD + 0.06f), right, forward, Vector3.up, 0.20f, doorH + 0.08f, 0.18f, uv);
        AddBox(rockBMb, ToWorld(0f, plinthH + doorH + 0.14f, halfD + 0.08f), right, forward, Vector3.up, doorW + 0.62f, 0.24f, 0.24f, uv);

        // Pitched heavy stone-slab roof with front/back stone pediments.
        float pitch = ForestGameTuning.MausoleumRoofPitchDeg;
        float rad = pitch * Mathf.Deg2Rad;
        float rise = halfW * Mathf.Tan(rad);
        float slopeLen = (halfW + 0.22f) / Mathf.Cos(rad);
        float ridgeLen = d + 0.32f;
        foreach (float side in new[] { -1f, 1f })
        {
            Quaternion slopeRot = rot * Quaternion.Euler(0f, 0f, -side * pitch);
            Vector3 sx = slopeRot * Vector3.right;
            Vector3 sy = slopeRot * Vector3.up;
            Vector3 sz = slopeRot * Vector3.forward;
            Vector3 mid = ToWorld(side * (halfW + 0.10f) * 0.5f, wallTop + 0.16f + rise * 0.5f, 0f);
            AddBox(rockBMb, mid, sx, sz, sy, slopeLen, 0.20f, ridgeLen, uv);
        }
        AddGableTriangle(stoneMb, ToWorld(-halfW, wallTop + 0.16f, halfD), ToWorld(halfW, wallTop + 0.16f, halfD),
            ToWorld(0f, wallTop + 0.16f + rise, halfD), forward, true, w, rise);
        AddGableTriangle(stoneMb, ToWorld(-halfW, wallTop + 0.16f, -halfD), ToWorld(halfW, wallTop + 0.16f, -halfD),
            ToWorld(0f, wallTop + 0.16f + rise, -halfD), -forward, false, w, rise);
    }

    // Weathered broken octagonal stone column stump with base plinth and optional fallen drum.
    static void AddBrokenColumn(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.WallInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out _, out _);
        float plinthH = ForestGameTuning.BrokenColumnPlinthHeight;
        float colH = Mathf.Lerp(ForestGameTuning.BrokenColumnMinHeight, ForestGameTuning.BrokenColumnMaxHeight,
            Hash01(prop.X * 61 + prop.Z * 97, mapSeed));
        float r = ForestGameTuning.BrokenColumnRadius;
        float uv = ForestGameTuning.FortWallUvTile;

        var stoneMb = bucket(pal.Stone);
        var rockAMb = bucket(pal.RockA);

        AddBox(rockAMb, origin + Vector3.up * (plinthH * 0.5f), right, forward, Vector3.up, r * 2.5f, plinthH, r * 2.5f, uv);
        AddTaperedPrism(stoneMb, origin + Vector3.up * plinthH, r, r * 0.88f, colH, ForestGameTuning.BrokenColumnSides, 0.2f);
        // Jagged broken top stone chip.
        Quaternion tilt = Quaternion.Euler(14f, Hash01(prop.X * 17 + prop.Z * 43, mapSeed) * 360f, -10f);
        AddBox(rockAMb, origin + Vector3.up * (plinthH + colH + 0.04f),
            tilt * Vector3.right, tilt * Vector3.forward, tilt * Vector3.up, r * 1.15f, 0.22f, r * 0.95f, uv);
    }

    // Walkable weathered grave mound with tilted stone headstone.
    static void AddGrave(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, 0f, out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out _, out _);
        var earthMb = bucket(pal.GraveEarth);
        var stoneMb = bucket(((prop.X + prop.Z + mapSeed) & 1) == 0 ? pal.Stone : pal.RockA);

        // Low earthen burial mound.
        AddBox(earthMb, origin + Vector3.up * (ForestGameTuning.GraveMoundHeight * 0.5f), right, forward, Vector3.up,
            ForestGameTuning.GraveMoundWidth, ForestGameTuning.GraveMoundHeight, ForestGameTuning.GraveMoundLength, 0.8f);

        // Slightly leaning weathered stone headstone at the head (-Z) end of the grave.
        float h = Mathf.Lerp(ForestGameTuning.GraveStoneMinHeight, ForestGameTuning.GraveStoneMaxHeight,
            Hash01(prop.X * 73 + prop.Z * 29, mapSeed));
        float leanDeg = (Hash01(prop.X * 37 + prop.Z * 59, mapSeed) - 0.5f) * 14f;
        Quaternion q = rot * Quaternion.Euler(leanDeg * 0.6f, 0f, leanDeg);
        Vector3 headBase = origin - forward * (ForestGameTuning.GraveMoundLength * 0.44f);
        AddBox(stoneMb, headBase + Vector3.up * (h * 0.5f), q * Vector3.right, q * Vector3.forward, q * Vector3.up,
            ForestGameTuning.GraveStoneWidth, h, ForestGameTuning.GraveStoneThick, ForestGameTuning.FortWallUvTile);
    }

    // Carved stone crypt altar with stepped dais, twin pedestals, thick slab, and ritual offering bowl.
    static void AddAltar(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.AltarInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out float d);
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float daisH = ForestGameTuning.AltarDaisHeight;
        float legH = ForestGameTuning.AltarLegHeight;
        float slabH = ForestGameTuning.AltarSlabHeight;
        float uv = ForestGameTuning.FortWallUvTile;

        var stoneMb = bucket(pal.Stone);
        var rockAMb = bucket(pal.RockA);
        var rockBMb = bucket(pal.RockB);
        var boneMb = bucket(pal.Bone);

        AddBox(rockBMb, ToWorld(0f, daisH * 0.5f, 0f), right, forward, Vector3.up, w + 0.14f, daisH, d + 0.14f, uv);
        foreach (float sx in new[] { -w * 0.28f, w * 0.28f })
            AddBox(rockAMb, ToWorld(sx, daisH + legH * 0.5f, 0f), right, forward, Vector3.up, w * 0.24f, legH, d * 0.68f, uv);
        float topY = daisH + legH + slabH * 0.5f;
        AddBox(stoneMb, ToWorld(0f, topY, 0f), right, forward, Vector3.up, w, slabH, d * 0.92f, uv);
        AddFacetedBlob(boneMb, ToWorld(0f, daisH + legH + slabH + 0.08f, 0f), 0.14f, 0.14f, 6, 2, 0f);
    }

    // ---------- Procedural clearing point of interest structures and walkable scatter ----------

    // Hunter's notched log cabin with interlocking corner log ends, pitched shingle roof, chimney, and front door.
    static void AddLogCabin(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.LogCabinInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float plinthH = ForestGameTuning.LogCabinPlinthHeight;
        float logR = ForestGameTuning.LogCabinLogRadius;
        float logStep = logR * 1.82f;
        int courses = ForestGameTuning.LogCabinLogCourses;
        float wallH = courses * logStep;
        float wallTop = plinthH + wallH;
        float over = ForestGameTuning.LogCabinCornerOverhang;
        int sides = ForestGameTuning.PoiLogSides;

        var stoneMb = bucket(pal.Stone);
        var rockMb = bucket(pal.RockA);
        var logMb = bucket(pal.Trunk);
        var cutMb = bucket(pal.CutWood);
        var darkMb = bucket(pal.DarkWood);
        var plankMb = bucket(pal.Planks);
        var roofMb = bucket(pal.Roof);
        var winMb = bucket(pal.Window);

        // Low stone foundation and solid dark-wood interior wall core behind the notched log courses.
        AddBox(stoneMb, ToWorld(0f, plinthH * 0.5f, 0f), right, forward, Vector3.up,
            w + 0.16f, plinthH, d + 0.16f, ForestGameTuning.PoiUvStone);
        AddBox(darkMb, ToWorld(0f, plinthH + wallH * 0.5f, 0f), right, forward, Vector3.up,
            w - logR * 0.7f, wallH - 0.06f, d - logR * 0.7f, ForestGameTuning.PoiUvWood);

        // Interlocking horizontal logs along front/back and left/right walls with pale cut end faces.
        for (int c = 0; c < courses; c++)
        {
            float y = plinthH + logR + c * logStep;
            foreach (float sz in new[] { -1f, 1f })
            {
                Vector3 a = ToWorld(-halfW - over, y, sz * (halfD - logR));
                Vector3 b = ToWorld(halfW + over, y, sz * (halfD - logR));
                AddCylinder(logMb, a, b, logR, logR, sides, false);
                AddCylinder(cutMb, a - right * 0.02f, a + right * 0.02f, logR * 0.90f, logR * 0.90f, sides, true);
                AddCylinder(cutMb, b - right * 0.02f, b + right * 0.02f, logR * 0.90f, logR * 0.90f, sides, true);
            }
            float ySide = y + logStep * 0.45f;
            if (ySide < wallTop)
            {
                foreach (float sx in new[] { -1f, 1f })
                {
                    Vector3 a = ToWorld(sx * (halfW - logR), ySide, -halfD - over);
                    Vector3 b = ToWorld(sx * (halfW - logR), ySide, halfD + over);
                    AddCylinder(logMb, a, b, logR, logR, sides, false);
                    AddCylinder(cutMb, a - forward * 0.02f, a + forward * 0.02f, logR * 0.90f, logR * 0.90f, sides, true);
                    AddCylinder(cutMb, b - forward * 0.02f, b + forward * 0.02f, logR * 0.90f, logR * 0.90f, sides, true);
                }
            }
        }

        // Front framed wooden door (+Z) and small side window.
        float doorW = ForestGameTuning.LogCabinDoorWidth;
        float doorH = ForestGameTuning.LogCabinDoorHeight;
        AddBox(stoneMb, ToWorld(0f, plinthH * 0.45f, halfD + 0.18f), right, forward, Vector3.up, doorW + 0.30f, plinthH * 0.9f, 0.36f, ForestGameTuning.PoiUvStone);
        AddBox(plankMb, ToWorld(0f, plinthH + doorH * 0.5f, halfD + 0.02f), right, forward, Vector3.up, doorW, doorH, 0.10f, ForestGameTuning.PoiUvWood);
        foreach (float sx in new[] { -(doorW * 0.5f + 0.06f), doorW * 0.5f + 0.06f })
            AddBox(darkMb, ToWorld(sx, plinthH + doorH * 0.5f, halfD + 0.05f), right, forward, Vector3.up, 0.12f, doorH + 0.06f, 0.12f, ForestGameTuning.PoiUvWood);
        AddBox(darkMb, ToWorld(0f, plinthH + doorH + 0.08f, halfD + 0.05f), right, forward, Vector3.up, doorW + 0.28f, 0.14f, 0.14f, ForestGameTuning.PoiUvWood);

        float winSz = ForestGameTuning.LogCabinWindowSize;
        float winY = plinthH + wallH * 0.55f;
        AddBox(winMb, ToWorld(halfW + 0.03f, winY, 0f), right, forward, Vector3.up, 0.08f, winSz, winSz, 1f);
        AddBox(darkMb, ToWorld(halfW + 0.05f, winY - winSz * 0.5f - 0.04f, 0f), right, forward, Vector3.up, 0.12f, 0.09f, winSz + 0.16f, ForestGameTuning.PoiUvWood);

        // Pitched shingle roof with log gables and rustic stone chimney on the rear slope.
        float pitch = ForestGameTuning.LogCabinRoofPitchDeg;
        float rad = pitch * Mathf.Deg2Rad;
        float rOver = ForestGameTuning.LogCabinRoofOverhang;
        float thick = ForestGameTuning.HouseRoofThickness;
        float rise = halfD * Mathf.Tan(rad);
        float slopeLen = (halfD + rOver) / Mathf.Cos(rad);
        float ridgeLen = w + rOver * 2f;

        foreach (float side in new[] { -1f, 1f })
        {
            Quaternion slopeRot = rot * Quaternion.Euler(side * pitch, 0f, 0f);
            Vector3 sx = slopeRot * Vector3.right;
            Vector3 sy = slopeRot * Vector3.up;
            Vector3 sz = slopeRot * Vector3.forward;
            Vector3 mid = ToWorld(0f, wallTop + (rise - rOver * Mathf.Tan(rad)) * 0.5f, side * (halfD + rOver) * 0.5f) + sy * (thick * 0.5f);
            AddBox(roofMb, mid, sx, sz, sy, ridgeLen, thick, slopeLen, 0.5f);
        }
        AddCylinder(darkMb, ToWorld(-ridgeLen * 0.52f, wallTop + rise + thick * 0.55f, 0f),
            ToWorld(ridgeLen * 0.52f, wallTop + rise + thick * 0.55f, 0f), 0.11f, 0.11f, sides, true);

        foreach (float side in new[] { -1f, 1f })
            AddGableTriangle(logMb, ToWorld(side * (halfW - logR * 0.5f), wallTop, -halfD),
                ToWorld(side * (halfW - logR * 0.5f), wallTop, halfD),
                ToWorld(side * (halfW - logR * 0.5f), wallTop + rise, 0f), right * side, side > 0f, d, rise);

        float ch = ForestGameTuning.LogCabinChimneySize;
        float chSide = ((prop.X + mapSeed) & 1) == 0 ? 1f : -1f;
        AddBox(rockMb, ToWorld(chSide * halfW * 0.48f, wallTop + rise * 0.65f, -halfD * 0.36f), right, forward, Vector3.up,
            ch, rise * 1.15f + 0.58f, ch, ForestGameTuning.PoiUvStone);
    }

    // Wooden hunter's hide drying rack with braced timber posts and stretched pelts.
    static void AddDryingRack(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.DryingRackInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out _);
        float halfW = w * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float h = ForestGameTuning.DryingRackHeight;
        float pr = ForestGameTuning.DryingRackPostRadius;
        float lowY = ForestGameTuning.DryingRackLowRailY;
        float brace = ForestGameTuning.DryingRackBraceSpan;
        int sides = ForestGameTuning.PoiLogSides;

        var poleMb = bucket(pal.Trunk);
        var darkMb = bucket(pal.DarkWood);
        var hideAMb = bucket(pal.Hide);
        var hideBMb = bucket(pal.TentClothA);

        // Two braced upright timber posts and upper/lower horizontal crossbars.
        float postX = halfW - pr * 1.8f;
        foreach (float sx in new[] { -1f, 1f })
        {
            float px = sx * postX;
            AddCylinder(poleMb, ToWorld(px, 0f, 0f), ToWorld(px, h + 0.10f, 0f), pr * 1.15f, pr, sides, true);
            AddCylinder(darkMb, ToWorld(px, 0f, -brace), ToWorld(px, h * 0.45f, 0f), pr * 0.78f, pr * 0.72f, sides, true);
            AddCylinder(darkMb, ToWorld(px, 0f, brace), ToWorld(px, h * 0.45f, 0f), pr * 0.78f, pr * 0.72f, sides, true);
        }
        AddCylinder(poleMb, ToWorld(-halfW, h, 0f), ToWorld(halfW, h, 0f), pr, pr, sides, true);
        AddCylinder(darkMb, ToWorld(-postX, lowY, 0f), ToWorld(postX, lowY, 0f), pr * 0.85f, pr * 0.85f, sides, true);

        // Two stretched tanned hides suspended between upper and lower rails.
        float hideSpan = postX * 1.76f;
        float hideW = hideSpan * 0.45f;
        float hideH = (h - lowY) * 0.82f;
        float hideY = (h + lowY) * 0.5f;
        float ht = ForestGameTuning.DryingRackHideThick;
        AddBox(hideAMb, ToWorld(-hideSpan * 0.25f, hideY, 0.02f), right, forward, Vector3.up, hideW, hideH, ht, 0.6f);
        AddBox(hideBMb, ToWorld(hideSpan * 0.25f, hideY - 0.04f, -0.02f), right, forward, Vector3.up, hideW * 0.92f, hideH * 0.90f, ht, 0.6f);
        // Lashing cords connecting hides to rails.
        foreach (float hx in new[] { -hideSpan * 0.42f, -hideSpan * 0.08f, hideSpan * 0.08f, hideSpan * 0.42f })
        {
            AddBeam(darkMb, ToWorld(hx, hideY + hideH * 0.48f, 0f), ToWorld(hx, h, 0f), 0.03f, 0.03f, 0.8f);
            AddBeam(darkMb, ToWorld(hx, lowY, 0f), ToWorld(hx, hideY - hideH * 0.48f, 0f), 0.03f, 0.03f, 0.8f);
        }
    }

    // Stacked row of cut firewood logs between end retaining stakes, scaling cleanly to short (2x1) or long (3x1/4x1) piles.
    static void AddWoodpile(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.WoodpileInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out float w, out float d);
        // Always orient the long log stack along the longer local axis so firewood runs crosswise.
        Vector3 along = w >= d ? right : forward;
        Vector3 across = w >= d ? forward : -right;
        float len = Mathf.Max(w, d);
        float thick = Mathf.Min(w, d);
        float halfLen = len * 0.5f;
        float halfThick = thick * 0.5f;
        Vector3 ToLocal(float a, float y, float c) => origin + along * a + Vector3.up * y + across * c;

        float pileH = ForestGameTuning.WoodpileHeight;
        float stakeH = ForestGameTuning.WoodpileStakeHeight;
        float stakeR = ForestGameTuning.WoodpileStakeRadius;
        float logR = ForestGameTuning.WoodpileLogRadius;
        int sides = ForestGameTuning.PoiLogSides;

        var barkMb = bucket(pal.Trunk);
        var cutMb = bucket(pal.CutWood);
        var darkMb = bucket(pal.DarkWood);
        var plankMb = bucket(pal.Planks);

        // Retaining pairs of upright stakes at both ends of the woodpile.
        foreach (float end in new[] { -1f, 1f })
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 foot = ToLocal(end * (halfLen - stakeR * 1.4f), 0f, side * (halfThick * 0.62f));
                AddCylinder(darkMb, foot, foot + Vector3.up * stakeH, stakeR, stakeR * 0.85f, sides, true);
            }

        // Stacked courses of horizontal cut firewood billets with pale cut ends showing on both long faces.
        float innerLen = Mathf.Max(0.4f, len - stakeR * 5f);
        int cols = Math.Max(3, Mathf.FloorToInt(innerLen / (logR * 1.85f)));
        int rows = Math.Max(3, Mathf.FloorToInt(pileH / (logR * 1.65f)));
        float logSpan = thick * 0.86f;
        for (int r = 0; r < rows; r++)
        {
            float y = logR + r * (logR * 1.62f);
            int rowCols = (r == rows - 1) ? Math.Max(2, cols - 1) : cols;
            for (int c = 0; c < rowCols; c++)
            {
                float t = rowCols > 1 ? (c / (float)(rowCols - 1)) - 0.5f : 0f;
                float aPos = t * (innerLen - logR * 2f) + ((r & 1) == 1 ? logR * 0.25f : 0f);
                float jEnd = (Hash01(prop.X * 53 + r * 31 + c * 17, mapSeed) - 0.5f) * 0.08f;
                Vector3 p0 = ToLocal(aPos, y, -logSpan * 0.5f + jEnd);
                Vector3 p1 = ToLocal(aPos, y, logSpan * 0.5f + jEnd);
                AddCylinder(barkMb, p0, p1, logR * 0.94f, logR * 0.94f, sides, false);
                AddCylinder(cutMb, p0 - across * 0.015f, p0 + across * 0.015f, logR * 0.84f, logR * 0.84f, sides, true);
                AddCylinder(cutMb, p1 - across * 0.015f, p1 + across * 0.015f, logR * 0.84f, logR * 0.84f, sides, true);
            }
        }

        // Sloped plank rain cap resting atop the stack.
        float capY = logR + rows * (logR * 1.62f) + ForestGameTuning.WoodpileCoverThick * 0.35f;
        AddBox(plankMb, ToLocal(0f, capY, 0f), along, across, Vector3.up, len + 0.08f, ForestGameTuning.WoodpileCoverThick, thick + 0.14f, ForestGameTuning.PoiUvWood);
    }

    // Woodcutter's rustic plank shed with timber framing, wide plank doorway, and sloped overhang roof.
    static void AddWoodShed(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.WoodShedInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float plinthH = ForestGameTuning.WoodShedPlinthHeight;
        float backH = ForestGameTuning.WoodShedBackHeight;
        float frontH = ForestGameTuning.WoodShedFrontHeight;
        float diffH = frontH - backH;
        float avgH = (backH + frontH) * 0.5f;
        float postSz = ForestGameTuning.WoodShedPostSize;

        var stoneMb = bucket(pal.RockB);
        var plankMb = bucket(pal.Planks);
        var frameMb = bucket(pal.DarkWood);
        var roofMb = bucket(pal.Roof);

        AddBox(stoneMb, ToWorld(0f, plinthH * 0.5f, 0f), right, forward, Vector3.up, w + 0.10f, plinthH, d + 0.10f, ForestGameTuning.PoiUvStone);
        AddBox(plankMb, ToWorld(0f, plinthH + backH * 0.5f, 0f), right, forward, Vector3.up, w, backH, d, ForestGameTuning.PoiUvWood);
        AddBox(plankMb, ToWorld(0f, plinthH + backH + diffH * 0.5f, halfD - 0.10f), right, forward, Vector3.up, w, diffH, 0.20f, ForestGameTuning.PoiUvWood);
        foreach (float side in new[] { -1f, 1f })
            AddGableTriangle(plankMb, ToWorld(side * halfW, plinthH + backH, -halfD), ToWorld(side * halfW, plinthH + backH, halfD),
                ToWorld(side * halfW, plinthH + frontH, halfD), right * side, side > 0f, d, diffH);

        // Exposed heavy dark-wood sill, corner posts, and wall braces.
        AddBox(frameMb, ToWorld(0f, plinthH + 0.08f, 0f), right, forward, Vector3.up, w + 0.06f, 0.16f, d + 0.06f, ForestGameTuning.PoiUvWood);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                float h = sz > 0f ? frontH : backH;
                AddBox(frameMb, ToWorld(sx * (halfW - postSz * 0.35f), plinthH + h * 0.5f, sz * (halfD - postSz * 0.35f)),
                    right, forward, Vector3.up, postSz, h, postSz, ForestGameTuning.PoiUvWood);
            }

        // Wide plank workshop doorway with cross-brace on front (+Z) face.
        float doorW = ForestGameTuning.WoodShedDoorWidth;
        float doorH = ForestGameTuning.WoodShedDoorHeight;
        AddBox(frameMb, ToWorld(0f, plinthH + doorH * 0.5f, halfD + 0.03f), right, forward, Vector3.up, doorW, doorH, 0.08f, ForestGameTuning.PoiUvWood);
        AddBox(plankMb, ToWorld(0f, plinthH + doorH * 0.5f, halfD + 0.06f), right, forward, Vector3.up, doorW - 0.16f, doorH - 0.14f, 0.05f, ForestGameTuning.PoiUvWood);
        AddBeam(frameMb, ToWorld(-doorW * 0.40f, plinthH + 0.14f, halfD + 0.09f),
            ToWorld(doorW * 0.40f, plinthH + doorH - 0.14f, halfD + 0.09f), 0.08f, 0.06f, ForestGameTuning.PoiUvWood);

        // Sloped single-pitch roof with generous timber overhang.
        float over = ForestGameTuning.WoodShedRoofOverhang;
        float pitchRad = Mathf.Atan2(diffH, d);
        float slopeLen = (d + over * 2f) / Mathf.Cos(pitchRad);
        Quaternion slopeRot = rot * Quaternion.Euler(-pitchRad * Mathf.Rad2Deg, 0f, 0f);
        AddBox(roofMb, ToWorld(0f, plinthH + avgH + ForestGameTuning.HouseRoofThickness * 0.5f, 0f),
            slopeRot * Vector3.right, slopeRot * Vector3.forward, slopeRot * Vector3.up,
            w + over * 2f, ForestGameTuning.HouseRoofThickness, slopeLen, 0.5f);
    }

    // Charcoal burner's earthen dome kiln mound with ring of charred base stakes and top smoke vent.
    static void AddCharcoalMound(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.CharcoalMoundInset,
            out Vector3 origin, out _, out _, out _, out float w, out float d);
        float radius = Mathf.Min(w, d) * 0.49f;
        float h = Mathf.Lerp(ForestGameTuning.CharcoalMoundMinHeight, ForestGameTuning.CharcoalMoundMaxHeight,
            Hash01(prop.X * 67 + prop.Z * 41, mapSeed));
        int sides = ForestGameTuning.CharcoalMoundSides;
        float yaw = Hash01(prop.X * 19 + prop.Z * 53, mapSeed) * Mathf.PI * 2f;

        var earthMb = bucket(pal.GraveEarth);
        var ashMb = bucket(pal.Ash);
        var charMb = bucket(pal.CharredWood);
        var ventMb = bucket(pal.CaveDark);

        // Low dark ash skirt, layered domed earth kiln body, and recessed top smoke chimney.
        AddTaperedPrism(ashMb, origin, radius * 1.04f, radius * 0.96f, 0.16f, sides, yaw);
        AddTaperedPrism(earthMb, origin + Vector3.up * 0.10f, radius * 0.96f, radius * 0.62f, h * 0.58f, sides, yaw);
        AddTaperedPrism(earthMb, origin + Vector3.up * (0.10f + h * 0.54f), radius * 0.64f, radius * 0.30f, h * 0.38f, sides, yaw + 0.2f);
        AddTaperedPrism(charMb, origin + Vector3.up * (h - 0.10f), ForestGameTuning.CharcoalMoundVentRadius + 0.08f,
            ForestGameTuning.CharcoalMoundVentRadius + 0.05f, 0.18f, ForestGameTuning.PoiLogSides, yaw);
        AddTaperedPrism(ventMb, origin + Vector3.up * (h - 0.06f), ForestGameTuning.CharcoalMoundVentRadius,
            ForestGameTuning.CharcoalMoundVentRadius, 0.16f, ForestGameTuning.PoiLogSides, yaw);

        // Ring of short charred retaining stakes leaning against the base of the earth mound.
        int stakes = ForestGameTuning.CharcoalMoundStakes;
        for (int s = 0; s < stakes; s++)
        {
            float a = yaw + 2f * Mathf.PI * s / stakes;
            Vector3 foot = origin + new Vector3(Mathf.Cos(a) * radius * 0.98f, 0f, Mathf.Sin(a) * radius * 0.98f);
            Vector3 top = origin + new Vector3(Mathf.Cos(a) * radius * 0.80f, ForestGameTuning.CharcoalMoundStakeHeight, Mathf.Sin(a) * radius * 0.80f);
            AddCylinder(charMb, foot, top, 0.05f, 0.042f, ForestGameTuning.PoiLogSides, true);
        }
    }

    // Open-front pole-and-plank lean-to shelter for the charcoal burner.
    static void AddLeanTo(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.LeanToInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float backH = ForestGameTuning.LeanToBackHeight;
        float frontH = ForestGameTuning.LeanToFrontHeight;
        float pr = ForestGameTuning.LeanToPostRadius;
        int sides = ForestGameTuning.PoiLogSides;

        var poleMb = bucket(pal.Trunk);
        var plankMb = bucket(pal.Planks);
        var darkMb = bucket(pal.DarkWood);
        var roofMb = bucket(pal.Roof);

        // Four corner timber posts (tall in front +Z, low in back -Z) and horizontal eaves beams.
        foreach (float sx in new[] { -1f, 1f })
        {
            float px = sx * (halfW - pr * 1.4f);
            AddCylinder(poleMb, ToWorld(px, 0f, halfD - pr * 1.4f), ToWorld(px, frontH, halfD - pr * 1.4f), pr, pr * 0.92f, sides, true);
            AddCylinder(poleMb, ToWorld(px, 0f, -halfD + pr * 1.4f), ToWorld(px, backH, -halfD + pr * 1.4f), pr, pr * 0.92f, sides, true);
        }
        AddCylinder(darkMb, ToWorld(-halfW, frontH, halfD - pr * 1.4f), ToWorld(halfW, frontH, halfD - pr * 1.4f), pr * 0.92f, pr * 0.92f, sides, true);
        AddCylinder(darkMb, ToWorld(-halfW, backH, -halfD + pr * 1.4f), ToWorld(halfW, backH, -halfD + pr * 1.4f), pr * 0.92f, pr * 0.92f, sides, true);

        // Low plank windbreak back wall and rustic timber bench inside.
        AddBox(darkMb, ToWorld(0f, backH * 0.5f, -halfD + 0.08f), right, forward, Vector3.up, w, backH, 0.12f, ForestGameTuning.PoiUvWood);
        AddBox(plankMb, ToWorld(0f, ForestGameTuning.LeanToBenchHeight, -halfD * 0.25f), right, forward, Vector3.up, w * 0.72f, 0.10f, 0.56f, ForestGameTuning.PoiUvWood);
        foreach (float sx in new[] { -w * 0.28f, w * 0.28f })
            AddBox(darkMb, ToWorld(sx, ForestGameTuning.LeanToBenchHeight * 0.5f, -halfD * 0.25f), right, forward, Vector3.up, 0.10f, ForestGameTuning.LeanToBenchHeight, 0.46f, ForestGameTuning.PoiUvWood);

        // Steeply sloped plank/shingle lean-to roof pitching from front (+Z) down to rear (-Z).
        float over = ForestGameTuning.LeanToRoofOverhang;
        float pitchRad = Mathf.Atan2(frontH - backH, d);
        float slopeLen = (d + over * 2f) / Mathf.Cos(pitchRad);
        Quaternion slopeRot = rot * Quaternion.Euler(-pitchRad * Mathf.Rad2Deg, 0f, 0f);
        AddBox(roofMb, ToWorld(0f, (frontH + backH) * 0.5f + 0.08f, 0f),
            slopeRot * Vector3.right, slopeRot * Vector3.forward, slopeRot * Vector3.up,
            w + over * 2f, 0.12f, slopeLen, 0.5f);
    }

    // Small carved stone wayside shrine with front stone steps, pillared niche, pitched stone roof, and inner statue.
    static void AddWaysideShrine(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.ShrineInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float stepsD = d * ForestGameTuning.ShrineStepsDepthRatio;
        float sanctD = d - stepsD;
        float daisH = ForestGameTuning.ShrineDaisHeight;
        float wallH = ForestGameTuning.ShrineWallHeight;
        float wt = ForestGameTuning.ShrineWallThick;
        float ps = ForestGameTuning.ShrinePillarSize;
        float uv = ForestGameTuning.PoiUvStone;

        var stoneMb = bucket(pal.Stone);
        var rockAMb = bucket(pal.RockA);
        var rockBMb = bucket(pal.RockB);

        // Front 3-tier stone steps (+Z) ascending to the raised sanctuary dais, flanked by low stone curbs.
        int stepCount = ForestGameTuning.ShrineStepCount;
        float stepDepth = stepsD / stepCount;
        float stepW = w * 0.78f;
        for (int s = 0; s < stepCount; s++)
        {
            float sh = daisH * (s + 1) / (float)stepCount;
            float sz = halfD - (s + 0.5f) * stepDepth;
            AddBox((s & 1) == 0 ? rockAMb : stoneMb, ToWorld(0f, sh * 0.5f, sz), right, forward, Vector3.up, stepW, sh, stepDepth + 0.04f, uv);
        }
        foreach (float sx in new[] { -1f, 1f })
            AddBox(rockBMb, ToWorld(sx * (halfW - 0.14f), daisH * 0.62f, halfD - stepsD * 0.5f), right, forward, Vector3.up, 0.28f, daisH * 1.24f, stepsD, uv);

        // Rear sanctuary platform, back wall, side alcove walls, and twin front pillars.
        float sanctCenterZ = -halfD + sanctD * 0.5f;
        float sanctFrontZ = -halfD + sanctD;
        AddBox(rockBMb, ToWorld(0f, daisH * 0.5f, sanctCenterZ), right, forward, Vector3.up, w, daisH, sanctD, uv);
        AddBox(stoneMb, ToWorld(0f, daisH + wallH * 0.5f, -halfD + wt * 0.5f), right, forward, Vector3.up, w * 0.88f, wallH, wt, uv);
        foreach (float sx in new[] { -1f, 1f })
        {
            AddBox(rockAMb, ToWorld(sx * (halfW * 0.86f - wt * 0.5f), daisH + wallH * 0.46f, sanctCenterZ), right, forward, Vector3.up,
                wt, wallH * 0.92f, sanctD * 0.84f, uv);
            AddBox(stoneMb, ToWorld(sx * (halfW * 0.78f), daisH + wallH * 0.5f, sanctFrontZ - ps * 0.55f), right, forward, Vector3.up,
                ps, wallH, ps, uv);
        }
        // Heavy lintel cornice over pillars.
        float roofBaseY = daisH + wallH;
        AddBox(rockBMb, ToWorld(0f, roofBaseY + 0.10f, sanctCenterZ), right, forward, Vector3.up, w * 0.96f, 0.22f, sanctD + 0.16f, uv);

        // Carved stone statue standing on a pedestal inside the sanctuary niche.
        float pedH = ForestGameTuning.ShrineStatuePedestalH;
        float statH = ForestGameTuning.ShrineStatueBodyH;
        float headR = ForestGameTuning.ShrineStatueHeadR;
        float statZ = sanctCenterZ - 0.08f;
        AddBox(rockBMb, ToWorld(0f, daisH + pedH * 0.5f, statZ), right, forward, Vector3.up, 0.56f, pedH, 0.50f, uv);
        AddTaperedPrism(stoneMb, ToWorld(0f, daisH + pedH, statZ), 0.22f, 0.14f, statH, 6, 0f);
        AddBox(stoneMb, ToWorld(0f, daisH + pedH + statH * 0.68f, statZ + 0.02f), right, forward, Vector3.up, 0.44f, 0.22f, 0.22f, uv);
        AddFacetedBlob(stoneMb, ToWorld(0f, daisH + pedH + statH + headR * 0.85f, statZ), headR, headR * 2.1f, 6, 2, 0f);

        // Pitched carved stone roof with stone gables and small spire finial.
        float pitch = ForestGameTuning.ShrineRoofPitchDeg;
        float rad = pitch * Mathf.Deg2Rad;
        float over = ForestGameTuning.ShrineRoofOverhang;
        float halfSpan = halfW * 0.94f;
        float rise = halfSpan * Mathf.Tan(rad);
        float slopeLen = (halfSpan + over) / Mathf.Cos(rad);
        float ridgeLen = sanctD + over * 2f;
        foreach (float side in new[] { -1f, 1f })
        {
            Quaternion slopeRot = rot * Quaternion.Euler(0f, 0f, -side * pitch);
            Vector3 mid = ToWorld(side * (halfSpan + over) * 0.5f, roofBaseY + 0.20f + (rise - over * Mathf.Tan(rad)) * 0.5f, sanctCenterZ);
            AddBox(rockBMb, mid, slopeRot * Vector3.right, slopeRot * Vector3.forward, slopeRot * Vector3.up, slopeLen, 0.16f, ridgeLen, uv);
        }
        AddGableTriangle(stoneMb, ToWorld(-halfSpan, roofBaseY + 0.20f, sanctFrontZ), ToWorld(halfSpan, roofBaseY + 0.20f, sanctFrontZ),
            ToWorld(0f, roofBaseY + 0.20f + rise, sanctFrontZ), forward, true, halfSpan * 2f, rise);
        AddGableTriangle(stoneMb, ToWorld(-halfSpan, roofBaseY + 0.20f, -halfD), ToWorld(halfSpan, roofBaseY + 0.20f, -halfD),
            ToWorld(0f, roofBaseY + 0.20f + rise, -halfD), -forward, false, halfSpan * 2f, rise);
        AddBox(stoneMb, ToWorld(0f, roofBaseY + 0.20f + rise + 0.22f, sanctFrontZ - 0.08f), right, forward, Vector3.up, 0.12f, 0.42f, 0.12f, uv);
    }

    // Overturned merchant wagon tilted onto one broken axle, with slatted sides, hoops, torn canvas, shafts, and raised wheel.
    static void AddWreckedWagon(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.WagonInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float w, out float d);
        // Align wagon body length along the longer footprint axis.
        bool longAlongX = w >= d;
        float bedLen = Mathf.Max(w, d) * 0.78f;
        float bedW = Mathf.Min(w, d) * 0.74f;
        Quaternion baseRot = longAlongX ? rot : rot * Quaternion.Euler(0f, 90f, 0f);
        Quaternion tiltRot = baseRot * Quaternion.Euler(ForestGameTuning.WagonTiltDeg, 0f, -6f);
        Vector3 wx = tiltRot * Vector3.right;   // along wagon length
        Vector3 wz = tiltRot * Vector3.forward; // across wagon width
        Vector3 wy = tiltRot * Vector3.up;      // wagon bed up

        Vector3 bedCenter = origin + Vector3.up * ForestGameTuning.WagonBedHeight;
        Vector3 ToBed(float lx, float ly, float lz) => bedCenter + wx * lx + wy * ly + wz * lz;

        float sideH = ForestGameTuning.WagonSideHeight;
        float halfL = bedLen * 0.5f;
        float halfW = bedW * 0.5f;

        var plankMb = bucket(pal.Planks);
        var darkMb = bucket(pal.DarkWood);
        var clothMb = bucket(pal.TentClothA);
        var ironMb = bucket(pal.Iron);

        // Tilted plank floor bed, side plank walls, headboard, and driver bench.
        AddBox(plankMb, ToBed(0f, 0f, 0f), wx, wz, wy, bedLen, 0.12f, bedW, ForestGameTuning.PoiUvWood);
        foreach (float sz in new[] { -1f, 1f })
        {
            AddBox(plankMb, ToBed(0f, sideH * 0.5f, sz * (halfW - 0.05f)), wx, wz, wy, bedLen, sideH, 0.09f, ForestGameTuning.PoiUvWood);
            AddBox(darkMb, ToBed(0f, sideH + 0.04f, sz * (halfW - 0.05f)), wx, wz, wy, bedLen + 0.06f, 0.08f, 0.11f, ForestGameTuning.PoiUvWood);
        }
        AddBox(plankMb, ToBed(-halfL + 0.05f, sideH * 0.5f, 0f), wx, wz, wy, 0.09f, sideH, bedW, ForestGameTuning.PoiUvWood);
        AddBox(darkMb, ToBed(halfL - 0.24f, sideH * 0.72f, 0f), wx, wz, wy, 0.34f, 0.09f, bedW, ForestGameTuning.PoiUvWood);

        // Three curved canopy hoop ribs over the bed with torn canvas slung over the rear half.
        float hoopH = ForestGameTuning.WagonHoopHeight;
        foreach (float hx in new[] { -halfL * 0.82f, -halfL * 0.15f, halfL * 0.45f })
        {
            Vector3 pL = ToBed(hx, sideH, -halfW + 0.04f);
            Vector3 pML = ToBed(hx, sideH + hoopH * 0.80f, -halfW * 0.58f);
            Vector3 pTop = ToBed(hx, sideH + hoopH, 0f);
            Vector3 pMR = ToBed(hx, sideH + hoopH * 0.80f, halfW * 0.58f);
            Vector3 pR = ToBed(hx, sideH, halfW - 0.04f);
            AddBeam(darkMb, pL, pML, 0.06f, 0.06f, 0.8f);
            AddBeam(darkMb, pML, pTop, 0.06f, 0.06f, 0.8f);
            AddBeam(darkMb, pTop, pMR, 0.06f, 0.06f, 0.8f);
            AddBeam(darkMb, pMR, pR, 0.06f, 0.06f, 0.8f);
        }
        AddBox(clothMb, ToBed(-halfL * 0.44f, sideH + hoopH * 0.88f, 0f), wx, wz, wy, bedLen * 0.52f, 0.07f, bedW * 0.86f, 0.6f);
        AddBox(clothMb, ToBed(-halfL * 0.44f, sideH + hoopH * 0.42f, -halfW * 0.84f), wx, wz, wy, bedLen * 0.52f, hoopH * 0.72f, 0.07f, 0.6f);

        // Two crooked harness pull shafts sticking out the front end onto the ground.
        float shaftLen = ForestGameTuning.WagonShaftLength;
        foreach (float sz in new[] { -halfW * 0.52f, halfW * 0.52f })
            AddBeam(darkMb, ToBed(halfL - 0.10f, -0.02f, sz),
                ToBed(halfL + shaftLen, -0.22f, sz * 0.82f), 0.08f, 0.08f, 0.8f);

        // Axle underneath, bare broken stub on the low side (+wz), and intact spoked wheel raised in the air on the high side (-wz).
        Vector3 axleCenter = ToBed(-0.08f, -0.22f, 0f);
        AddCylinder(darkMb, axleCenter - wz * (halfW + 0.16f), axleCenter + wz * (halfW + 0.18f), 0.065f, 0.065f, ForestGameTuning.PoiLogSides, true);

        Vector3 wheelCenter = axleCenter - wz * (halfW + 0.12f);
        float wr = ForestGameTuning.WagonWheelRadius;
        AddCylinder(darkMb, wheelCenter - wz * 0.07f, wheelCenter + wz * 0.07f, 0.11f, 0.11f, ForestGameTuning.PoiLogSides, true);
        int spokes = ForestGameTuning.WagonWheelSpokes;
        for (int s = 0; s < spokes; s++)
        {
            float a0 = 2f * Mathf.PI * s / spokes;
            float a1 = 2f * Mathf.PI * (s + 1) / spokes;
            Vector3 dir0 = wx * Mathf.Cos(a0) + wy * Mathf.Sin(a0);
            Vector3 dir1 = wx * Mathf.Cos(a1) + wy * Mathf.Sin(a1);
            AddBeam(plankMb, wheelCenter, wheelCenter + dir0 * wr, 0.045f, 0.045f, 0.8f);
            AddBeam(darkMb, wheelCenter + dir0 * wr, wheelCenter + dir1 * wr, 0.065f, 0.075f, 0.8f);
            AddBeam(ironMb, wheelCenter + dir0 * (wr + 0.02f), wheelCenter + dir1 * (wr + 0.02f), 0.03f, 0.06f, 0.8f);
        }
    }

    // Tall timber watchtower (~6.8m high) with stone footings, two tiers of X-bracing, elevated deck, pitched roof, and front ladder.
    static void AddWatchtower(CaveMap nav, ForestProp prop, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, ForestGameTuning.WatchtowerInset,
            out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out float w, out float d);
        float halfW = w * 0.5f, halfD = d * 0.5f;
        Vector3 ToWorld(float lx, float ly, float lz) => origin + right * lx + Vector3.up * ly + forward * lz;

        float footH = ForestGameTuning.WatchtowerFootingH;
        float footSz = ForestGameTuning.WatchtowerFootingSize;
        float deckY = ForestGameTuning.WatchtowerDeckY;
        float postH = ForestGameTuning.WatchtowerPostHeight;
        float ps = ForestGameTuning.WatchtowerPostSize;
        float bt = ForestGameTuning.WatchtowerBraceThick;
        float railH = ForestGameTuning.WatchtowerRailHeight;
        float rt = ForestGameTuning.WatchtowerRailThick;

        var stoneMb = bucket(pal.RockB);
        var woodMb = bucket(pal.DarkWood);
        var plankMb = bucket(pal.Planks);
        var roofMb = bucket(pal.Roof);

        float postX = halfW - ps * 0.65f;
        float postZ = halfD - ps * 0.65f;

        // Stone corner footings and four tall timber corner posts.
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                AddBox(stoneMb, ToWorld(sx * postX, footH * 0.5f, sz * postZ), right, forward, Vector3.up,
                    footSz, footH, footSz, ForestGameTuning.PoiUvStone);
                AddBox(woodMb, ToWorld(sx * postX, footH * 0.5f + postH * 0.5f, sz * postZ), right, forward, Vector3.up,
                    ps, postH, ps, ForestGameTuning.PoiUvWood);
            }

        // Two vertical tiers of diagonal X-bracing and mid-height horizontal tie beams.
        float midY = (footH + deckY) * 0.5f;
        float[] tierBot = { footH + 0.08f, midY };
        float[] tierTop = { midY, deckY - 0.10f };
        for (int t = 0; t < 2; t++)
        {
            float y0 = tierBot[t], y1 = tierTop[t];
            // Horizontal tie beams on all 4 sides at mid-tier.
            if (t == 0)
            {
                AddBeam(woodMb, ToWorld(-postX, midY, -postZ), ToWorld(postX, midY, -postZ), bt * 1.2f, bt * 1.2f, 0.8f);
                AddBeam(woodMb, ToWorld(-postX, midY, postZ), ToWorld(postX, midY, postZ), bt * 1.2f, bt * 1.2f, 0.8f);
                AddBeam(woodMb, ToWorld(-postX, midY, -postZ), ToWorld(-postX, midY, postZ), bt * 1.2f, bt * 1.2f, 0.8f);
                AddBeam(woodMb, ToWorld(postX, midY, -postZ), ToWorld(postX, midY, postZ), bt * 1.2f, bt * 1.2f, 0.8f);
            }
            // X-braces on rear, left, and right faces (front face stays open for the ladder!).
            AddBeam(woodMb, ToWorld(-postX, y0, -postZ), ToWorld(postX, y1, -postZ), bt, bt, 0.8f);
            AddBeam(woodMb, ToWorld(postX, y0, -postZ), ToWorld(-postX, y1, -postZ), bt, bt, 0.8f);
            AddBeam(woodMb, ToWorld(-postX, y0, -postZ), ToWorld(-postX, y1, postZ), bt, bt, 0.8f);
            AddBeam(woodMb, ToWorld(-postX, y0, postZ), ToWorld(-postX, y1, -postZ), bt, bt, 0.8f);
            AddBeam(woodMb, ToWorld(postX, y0, -postZ), ToWorld(postX, y1, postZ), bt, bt, 0.8f);
            AddBeam(woodMb, ToWorld(postX, y0, postZ), ToWorld(postX, y1, -postZ), bt, bt, 0.8f);
        }

        // Elevated plank deck platform and timber parapet walls (with front ladder entry gap).
        AddBox(plankMb, ToWorld(0f, deckY, 0f), right, forward, Vector3.up, w + 0.24f, ForestGameTuning.WatchtowerDeckThick, d + 0.24f, ForestGameTuning.PoiUvWood);
        float railMidY = deckY + railH * 0.5f;
        AddBox(plankMb, ToWorld(0f, railMidY, -halfD - 0.04f), right, forward, Vector3.up, w + 0.16f, railH * 0.72f, rt, ForestGameTuning.PoiUvWood);
        AddBox(plankMb, ToWorld(-halfW - 0.04f, railMidY, 0f), right, forward, Vector3.up, rt, railH * 0.72f, d + 0.16f, ForestGameTuning.PoiUvWood);
        AddBox(plankMb, ToWorld(halfW + 0.04f, railMidY, 0f), right, forward, Vector3.up, rt, railH * 0.72f, d + 0.16f, ForestGameTuning.PoiUvWood);
        // Split front railing leaving room for the ladder landing.
        float ladHalf = ForestGameTuning.WatchtowerLadderWidth * 0.5f;
        float wingW = Mathf.Max(0.25f, halfW - ladHalf - 0.06f);
        foreach (float sx in new[] { -1f, 1f })
            AddBox(plankMb, ToWorld(sx * (halfW - wingW * 0.5f), railMidY, halfD + 0.04f), right, forward, Vector3.up, wingW, railH * 0.72f, rt, ForestGameTuning.PoiUvWood);

        // Pitched shingle roof crowning the four tall corner posts.
        float roofY = footH * 0.5f + postH;
        float pitch = ForestGameTuning.WatchtowerRoofPitchDeg;
        float rad = pitch * Mathf.Deg2Rad;
        float over = ForestGameTuning.WatchtowerRoofOverhang;
        float rise = halfD * Mathf.Tan(rad);
        float slopeLen = (halfD + over) / Mathf.Cos(rad);
        float ridgeLen = w + over * 2f;
        foreach (float side in new[] { -1f, 1f })
        {
            Quaternion slopeRot = rot * Quaternion.Euler(side * pitch, 0f, 0f);
            Vector3 sy = slopeRot * Vector3.up;
            Vector3 mid = ToWorld(0f, roofY + (rise - over * Mathf.Tan(rad)) * 0.5f, side * (halfD + over) * 0.5f) + sy * 0.07f;
            AddBox(roofMb, mid, slopeRot * Vector3.right, slopeRot * Vector3.forward, sy, ridgeLen, 0.14f, slopeLen, 0.5f);
        }
        AddBox(woodMb, ToWorld(0f, roofY + rise + 0.10f, 0f), right, forward, Vector3.up, ridgeLen + 0.06f, 0.14f, 0.24f, ForestGameTuning.PoiUvWood);

        // Long sturdy wooden ladder climbing from the front (+Z) approach up to the deck.
        float footOut = ForestGameTuning.WatchtowerLadderFootOut;
        Vector3 footL = ToWorld(-ladHalf, 0f, halfD + footOut);
        Vector3 topL = ToWorld(-ladHalf, deckY + 0.16f, halfD + 0.06f);
        Vector3 footR = ToWorld(ladHalf, 0f, halfD + footOut);
        Vector3 topR = ToWorld(ladHalf, deckY + 0.16f, halfD + 0.06f);
        AddBeam(woodMb, footL, topL, 0.09f, 0.09f, 0.8f);
        AddBeam(woodMb, footR, topR, 0.09f, 0.09f, 0.8f);
        for (int r = 1; r <= ForestGameTuning.WatchtowerLadderRungs; r++)
        {
            float t = r / (float)(ForestGameTuning.WatchtowerLadderRungs + 1);
            AddBeam(plankMb, Vector3.Lerp(footL, topL, t), Vector3.Lerp(footR, topR, t), 0.07f, 0.07f, 0.8f);
        }
    }

    // Walkable cold unlit campfire: stone ring, flat grey ash mound, and charred logs with no flames or light.
    static void AddColdCampfire(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = Relief.GroundHeight(nav, wx, wz);
        Vector3 center = new Vector3(wx, baseY, wz);

        var ashMb = bucket(pal.Ash);
        var logMb = bucket(pal.CharredWood);

        float ringR = ForestGameTuning.CampfireRingRadius;
        float stoneR = ForestGameTuning.CampfireStoneRadius;
        if (!AddScannedFireRing(center, Hash01(prop.X * 23, prop.Z + mapSeed) * 360f, ringR, stoneR))
            for (int s = 0; s < ForestGameTuning.CampfireStones; s++)
            {
                float a = 2f * Mathf.PI * s / ForestGameTuning.CampfireStones;
                Vector3 sp = center + new Vector3(Mathf.Cos(a) * ringR, stoneR * 0.60f, Mathf.Sin(a) * ringR);
                AddFacetedBlob(bucket(pal.RockA), sp, stoneR, stoneR * 1.10f, 5, 2, a);
            }
        AddFacetedBlob(ashMb, center + Vector3.up * 0.06f, ringR * 0.74f, 0.14f, 6, 2, 0f);
        float logLen = ForestGameTuning.CampfireLogLength;
        float logW = ForestGameTuning.CampfireLogWidth;
        for (int i = 0; i < 4; i++)
        {
            float a = i * (Mathf.PI * 0.25f) + Hash01(prop.X * 17 + i * 29, mapSeed) * 0.30f;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            AddBeam(logMb, center - dir * (logLen * 0.48f) + Vector3.up * (logW * 0.5f),
                center + dir * (logLen * 0.26f) + Vector3.up * 0.11f, logW, logW, 0.8f);
        }
    }

    // Walkable felled tree trunk lying horizontally with bark and pale cut wood ends.
    static void AddFelledTrunk(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, 0f, out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out _, out _);
        float jitterRad = (Hash01(prop.X * 43 + prop.Z * 71, mapSeed) - 0.5f) * 0.65f;
        Vector3 dir = (forward * Mathf.Cos(jitterRad) + right * Mathf.Sin(jitterRad)).normalized;
        float len = Mathf.Lerp(ForestGameTuning.FelledTrunkMinLen, ForestGameTuning.FelledTrunkMaxLen,
            Hash01(prop.X * 29 + prop.Z * 89, mapSeed));
        float r = ForestGameTuning.FelledTrunkRadius;
        Vector3 p0 = origin - dir * (len * 0.5f) + Vector3.up * r;
        Vector3 p1 = origin + dir * (len * 0.5f) + Vector3.up * (r * 0.90f);

        var barkMb = bucket(pal.Trunk);
        var cutMb = bucket(pal.CutWood);
        AddCylinder(barkMb, p0, p1, r, r * 0.86f, ForestGameTuning.PoiLogSides, false);
        AddCylinder(cutMb, p0 - dir * 0.015f, p0 + dir * 0.015f, r * 0.88f, r * 0.88f, ForestGameTuning.PoiLogSides, true);
        AddCylinder(cutMb, p1 - dir * 0.015f, p1 + dir * 0.015f, r * 0.78f, r * 0.78f, ForestGameTuning.PoiLogSides, true);
    }

    // Walkable cut tree stump with flared roots and pale flat sawn top.
    internal static void AddTreeStump(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket, Material barkMat = null)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = Relief.GroundHeight(nav, wx, wz);
        Vector3 origin = new Vector3(wx, baseY, wz);
        float h = Mathf.Lerp(ForestGameTuning.StumpMinHeight, ForestGameTuning.StumpMaxHeight,
            Hash01(prop.X * 59 + prop.Z * 37, mapSeed));
        float yaw = Hash01(prop.X * 19 + prop.Z * 67, mapSeed) * Mathf.PI * 2f;

        var barkMb = bucket(barkMat ? barkMat : pal.Trunk);
        var cutMb = bucket(pal.CutWood);
        AddTaperedPrism(barkMb, origin, ForestGameTuning.StumpBaseRadius, ForestGameTuning.StumpTopRadius, h, ForestGameTuning.PoiLogSides, yaw);
        AddTaperedPrism(cutMb, origin + Vector3.up * (h - 0.02f), ForestGameTuning.StumpTopRadius * 0.92f, ForestGameTuning.StumpTopRadius * 0.92f, 0.03f, ForestGameTuning.PoiLogSides, yaw);
    }

    // Walkable woodcutter's chopping block with scattered wood billets and an iron axe wedged into the top.
    static void AddChoppingBlock(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, 0f, out Vector3 origin, out Vector3 right, out Vector3 forward, out Quaternion rot, out _, out _);
        float h = ForestGameTuning.ChoppingBlockHeight;
        float r = ForestGameTuning.ChoppingBlockRadius;

        var barkMb = bucket(pal.Trunk);
        var cutMb = bucket(pal.CutWood);

        // Upright round chopping block with pale top face.
        AddTaperedPrism(barkMb, origin, r * 1.06f, r, h, ForestGameTuning.PoiLogSides, 0.2f);
        AddTaperedPrism(cutMb, origin + Vector3.up * (h - 0.02f), r * 0.92f, r * 0.92f, 0.03f, ForestGameTuning.PoiLogSides, 0.2f);

        // Scanned axe leaning on the front of the block: head on the ground, haft against the bark.
        float axeDist = r + ForestGameTuning.AxeLeanClearance
            + ForestGameTuning.AxeScannedLength * Mathf.Sin(ForestGameTuning.AxeLeanDeg * Mathf.Deg2Rad) * 0.5f;
        if (!scannedRoot || !ScannedProps.Spawn(scannedRoot, "wooden_axe_03", origin + forward * axeDist, prop.Turn + 180f,
                ForestGameTuning.AxeScannedLength, ScannedProps.Fit.Height, new Vector3(ForestGameTuning.AxeLeanDeg, 0f, 0f), standLongest: true))
        {
            // Axe wedged diagonally into the top of the block (iron blade + wooden handle).
            Quaternion axeRot = rot * Quaternion.Euler(0f, 24f, -28f);
            Vector3 ax = axeRot * Vector3.right;
            Vector3 ay = axeRot * Vector3.up;
            Vector3 az = axeRot * Vector3.forward;
            Vector3 bite = origin + Vector3.up * (h + 0.02f) + right * 0.04f;
            AddBox(bucket(pal.Iron), bite + ay * (ForestGameTuning.AxeBladeHeight * 0.45f), ax, az, ay,
                ForestGameTuning.AxeBladeLen, ForestGameTuning.AxeBladeHeight, ForestGameTuning.AxeBladeThick, 0.8f);
            Vector3 handleBase = bite - ax * (ForestGameTuning.AxeBladeLen * 0.28f) + ay * (ForestGameTuning.AxeBladeHeight * 0.55f);
            Vector3 handleEnd = handleBase + ay * ForestGameTuning.AxeHandleLen - ax * 0.14f;
            AddBeam(bucket(pal.Planks), handleBase, handleEnd, ForestGameTuning.AxeHandleThick, ForestGameTuning.AxeHandleThick, 0.8f);
        }

        // Two split firewood billets resting beside the block.
        Vector3 bPos = origin - right * (r + 0.14f) + forward * 0.10f;
        AddCylinder(cutMb, bPos - forward * 0.20f + Vector3.up * 0.06f, bPos + forward * 0.20f + Vector3.up * 0.06f, 0.065f, 0.06f, 5, true);
        Vector3 bPos2 = origin + right * (r + 0.12f) - forward * 0.12f;
        AddCylinder(barkMb, bPos2 - right * 0.14f + Vector3.up * 0.06f, bPos2 + right * 0.18f + Vector3.up * 0.06f, 0.065f, 0.06f, 5, true);
    }

    // Walkable cluster of bulging burlap charcoal sacks with dark charcoal spill.
    static void AddCharcoalSacks(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = Relief.GroundHeight(nav, wx, wz);
        Vector3 origin = new Vector3(wx, baseY, wz);

        var sackAMb = bucket(pal.SackCloth);
        var sackBMb = bucket(pal.TentClothB);
        var tieMb = bucket(pal.DarkWood);
        var coalMb = bucket(pal.CharredWood);

        float sr = ForestGameTuning.CharcoalSackRadius;
        float sh = ForestGameTuning.CharcoalSackHeight;
        for (int i = 0; i < ForestGameTuning.CharcoalSackCount; i++)
        {
            int key = prop.X * 67 + prop.Z * 97 + i * 31;
            float a = (2f * Mathf.PI * i / ForestGameTuning.CharcoalSackCount) + Hash01(key + 5, mapSeed) * 0.6f;
            float dist = i == 0 ? 0.08f : 0.24f;
            float scale = Mathf.Lerp(0.88f, 1.12f, Hash01(key + 17, mapSeed));
            Vector3 c = origin + new Vector3(Mathf.Cos(a) * dist, sh * 0.45f * scale, Mathf.Sin(a) * dist);
            var mb = (i & 1) == 0 ? sackAMb : sackBMb;
            AddFacetedBlob(mb, c, sr * scale, sh * scale, 6, 2, a);
            AddTaperedPrism(tieMb, c + Vector3.up * (sh * 0.36f * scale), sr * 0.42f * scale, sr * 0.50f * scale, 0.08f, 6, a);
        }
        AddFacetedBlob(coalMb, origin + new Vector3(0.22f, 0.06f, -0.18f), 0.16f, 0.11f, 5, 2, 0.4f);
    }

    // Walkable cluster of wildflowers and leafy stems around the wayside shrine.
    static void AddFlowerBed(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = Relief.GroundHeight(nav, wx, wz);
        Vector3 origin = new Vector3(wx, baseY, wz);

        var leafMb = bucket(pal.Bushes[0]);
        var yellowMb = bucket(pal.FlowerYellow);
        var redMb = bucket(pal.FlowerRed);

        AddFacetedBlob(leafMb, origin + Vector3.up * 0.09f, ForestGameTuning.FlowerSpreadRadius * 0.95f, 0.18f, 6, 2, prop.Turn * Mathf.Deg2Rad);
        for (int i = 0; i < ForestGameTuning.FlowerClusterCount; i++)
        {
            int key = prop.X * 83 + prop.Z * 59 + i * 37;
            float a = (2f * Mathf.PI * i / ForestGameTuning.FlowerClusterCount) + Hash01(key + 7, mapSeed) * 0.45f;
            float dist = Mathf.Lerp(0.08f, ForestGameTuning.FlowerSpreadRadius, Hash01(key + 19, mapSeed));
            float h = ForestGameTuning.FlowerStemHeight * Mathf.Lerp(0.75f, 1.25f, Hash01(key + 29, mapSeed));
            Vector3 foot = origin + new Vector3(Mathf.Cos(a) * dist, 0f, Mathf.Sin(a) * dist);
            Vector3 top = foot + new Vector3(Mathf.Cos(a) * 0.06f, h, Mathf.Sin(a) * 0.06f);
            AddBeam(leafMb, foot, top, 0.032f, 0.032f, 0.8f);
            AddFacetedBlob(((i + prop.X) & 1) == 0 ? yellowMb : redMb, top,
                ForestGameTuning.FlowerBudRadius, ForestGameTuning.FlowerBudRadius * 1.4f, 5, 2, a);
        }
    }

    // Walkable broken spoked wooden wagon wheel lying flat/tilted on the ground.
    static void AddBrokenWheel(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, 0f, out Vector3 origin, out _, out _, out _, out _, out _);
        float tilt = 10f + Hash01(prop.X * 31 + prop.Z * 47, mapSeed) * 10f;
        Quaternion q = Quaternion.Euler(tilt, prop.Turn, -tilt * 0.4f);
        Vector3 wx = q * Vector3.right;
        Vector3 wz = q * Vector3.forward;
        Vector3 wy = q * Vector3.up;
        Vector3 center = origin + Vector3.up * 0.12f;

        var darkMb = bucket(pal.DarkWood);
        var plankMb = bucket(pal.Planks);
        var ironMb = bucket(pal.Iron);

        float r = ForestGameTuning.BrokenWheelRadius;
        float rimT = ForestGameTuning.BrokenWheelRimThick;
        int segs = ForestGameTuning.BrokenWheelSegments;
        AddCylinder(darkMb, center - wy * 0.06f, center + wy * 0.06f, 0.10f, 0.10f, ForestGameTuning.PoiLogSides, true);

        for (int s = 0; s < segs; s++)
        {
            float a0 = 2f * Mathf.PI * s / segs;
            float a1 = 2f * Mathf.PI * (s + 1) / segs;
            Vector3 d0 = wx * Mathf.Cos(a0) + wz * Mathf.Sin(a0);
            Vector3 d1 = wx * Mathf.Cos(a1) + wz * Mathf.Sin(a1);
            // Leave two rim arcs broken off and one spoke snapped short.
            if (s < segs - 2)
            {
                AddBeam(darkMb, center + d0 * r, center + d1 * r, rimT, rimT, 0.8f);
                AddBeam(ironMb, center + d0 * (r + 0.015f), center + d1 * (r + 0.015f), rimT * 0.45f, rimT * 0.75f, 0.8f);
            }
            if ((s & 1) == 0 || s < segs - 2)
            {
                float spokeLen = s == segs - 1 ? r * 0.55f : r * 0.96f;
                AddBeam(plankMb, center, center + d0 * spokeLen, 0.042f, 0.042f, 0.8f);
            }
        }
    }

    // Walkable small scattered merchant crate with wooden corner trim.
    static void AddCargoCrate(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = Relief.GroundHeight(nav, wx, wz);
        float yaw = prop.Turn + (Hash01(prop.X * 53 + prop.Z * 29, mapSeed) - 0.5f) * 35f;
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 rx = q * Vector3.right, rz = q * Vector3.forward;

        float cs = ForestGameTuning.CargoCrateSize;
        float tr = ForestGameTuning.CargoCrateTrim;

        // Scanned chest (crate 01 or 02 by seed); the code-built crate below is the fallback when the model is missing.
        string crateId = Hash01(prop.X * 17 + prop.Z * 61, mapSeed) < 0.5f ? "wooden_crate_01" : "wooden_crate_02";
        if (scannedRoot && ScannedProps.Spawn(scannedRoot, crateId, new Vector3(wx, baseY, wz), yaw, ForestGameTuning.CargoCrateScannedLength)) return;

        var plankMb = bucket(pal.Planks);
        var darkMb = bucket(pal.DarkWood);

        // The lid and base frames are a little wider than the box and their outer face used to sit exactly in the plane of the
        // box's top (and bottom): that coplanar face flickered as a dark triangle. They now stick out by CoplanarOffset.
        float lift = ForestGameTuning.CoplanarOffset;
        AddBox(plankMb, new Vector3(wx, baseY + cs * 0.5f, wz), rx, rz, Vector3.up, cs, cs, cs, ForestGameTuning.PoiUvWood);
        AddBox(darkMb, new Vector3(wx, baseY + tr * 0.5f - lift * 0.5f, wz), rx, rz, Vector3.up, cs + 0.03f, tr + lift, cs + 0.03f, 0.8f);
        AddBox(darkMb, new Vector3(wx, baseY + cs - tr * 0.5f + lift * 0.5f, wz), rx, rz, Vector3.up, cs + 0.03f, tr + lift, cs + 0.03f, 0.8f);
    }

    // Walkable wooden merchant barrel (upright or rolled on its side) with iron hoops.
    static void AddCargoBarrel(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        GetPropFrame(nav, prop, 0f, out Vector3 origin, out Vector3 right, out Vector3 forward, out _, out _, out _);
        float br = ForestGameTuning.CargoBarrelRadius;
        float bh = ForestGameTuning.CargoBarrelHeight;
        float ht = ForestGameTuning.CargoBarrelHoopThick;

        bool tipped = ((prop.X + prop.Z + mapSeed) & 1) == 0;
        // Scanned wine barrel, upright or rolled on its side along the prop's forward axis (it still touches the ground);
        // the code-built barrel below is the fallback when the model is missing.
        if (scannedRoot && ScannedProps.Spawn(scannedRoot, "wine_barrel_01", origin, prop.Turn, ForestGameTuning.CargoBarrelScannedHeight,
                ScannedProps.Fit.Height, tipped ? new Vector3(90f, 0f, 0f) : Vector3.zero)) return;
        var plankMb = bucket(pal.Planks);
        var ironMb = bucket(pal.Iron);
        if (tipped)
        {
            Vector3 p0 = origin - forward * (bh * 0.5f) + Vector3.up * br;
            Vector3 p1 = origin + forward * (bh * 0.5f) + Vector3.up * br;
            AddCylinder(plankMb, p0, p1, br * 0.92f, br * 0.92f, ForestGameTuning.BarrelSides, true);
            AddCylinder(ironMb, Vector3.Lerp(p0, p1, 0.22f), Vector3.Lerp(p0, p1, 0.22f) + forward * ht, br + 0.015f, br + 0.015f, ForestGameTuning.BarrelSides, false);
            AddCylinder(ironMb, Vector3.Lerp(p0, p1, 0.72f), Vector3.Lerp(p0, p1, 0.72f) + forward * ht, br + 0.015f, br + 0.015f, ForestGameTuning.BarrelSides, false);
        }
        else
        {
            AddTaperedPrism(plankMb, origin, br, br * 0.92f, bh, ForestGameTuning.BarrelSides, 0.2f);
            AddTaperedPrism(ironMb, origin + Vector3.up * (bh * 0.22f), br + 0.015f, br + 0.015f, ht, ForestGameTuning.BarrelSides, 0.2f);
            AddTaperedPrism(ironMb, origin + Vector3.up * (bh * 0.74f), br + 0.012f, br + 0.012f, ht, ForestGameTuning.BarrelSides, 0.2f);
        }
    }

    // Arbitrary-axis tapered cylinder helper for horizontal logs, cabin walls, woodpiles, and tipped barrels.
    internal static void AddCylinder(MeshBuilder mb, Vector3 p0, Vector3 p1, float r0, float r1, int sides, bool capEnds)
    {
        Vector3 delta = p1 - p0;
        float len = delta.magnitude;
        if (len < ForestGameTuning.CharredBeamMinLength) return;
        Vector3 axis = delta / len;
        Vector3 refUp = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > ForestGameTuning.CharredBeamUpDotLimit ? Vector3.right : Vector3.up;
        Vector3 uDir = Vector3.Cross(refUp, axis).normalized;
        Vector3 vDir = Vector3.Cross(axis, uDir).normalized;

        for (int s = 0; s < sides; s++)
        {
            float a0 = 2f * Mathf.PI * s / sides;
            float a1 = 2f * Mathf.PI * (s + 1) / sides;
            Vector3 d0 = uDir * Mathf.Cos(a0) + vDir * Mathf.Sin(a0);
            Vector3 d1 = uDir * Mathf.Cos(a1) + vDir * Mathf.Sin(a1);
            Vector3 q00 = p0 + d0 * r0;
            Vector3 q10 = p1 + d0 * r1;
            Vector3 q11 = p1 + d1 * r1;
            Vector3 q01 = p0 + d1 * r0;
            Vector3 n = (d0 + d1).normalized;
            int i0 = mb.Add(q00, new Vector2(s / (float)sides, 0f), n);
            int i1 = mb.Add(q10, new Vector2(s / (float)sides, len * 0.5f), n);
            int i2 = mb.Add(q11, new Vector2((s + 1) / (float)sides, len * 0.5f), n);
            int i3 = mb.Add(q01, new Vector2((s + 1) / (float)sides, 0f), n);
            mb.Quad(i0, i3, i2, i1);

            if (capEnds)
            {
                int c0 = mb.Add(p0, new Vector2(0.5f, 0.5f), -axis);
                int c1 = mb.Add(q00, new Vector2(1f, 0.5f), -axis);
                int c2 = mb.Add(q01, new Vector2(0.5f, 1f), -axis);
                mb.Tri(c0, c2, c1);

                int t0 = mb.Add(p1, new Vector2(0.5f, 0.5f), axis);
                int t1 = mb.Add(q11, new Vector2(1f, 0.5f), axis);
                int t2 = mb.Add(q10, new Vector2(0.5f, 1f), axis);
                mb.Tri(t0, t2, t1);
            }
        }
    }

    static void AddGableTriangle(MeshBuilder mb, Vector3 pA, Vector3 pB, Vector3 pC, Vector3 normal, bool cw, float span, float rise)
    {
        int ia = mb.Add(pA, new Vector2(0f, 0f), normal);
        int ib = mb.Add(pB, new Vector2(span * 0.5f, 0f), normal);
        int ic = mb.Add(pC, new Vector2(span * 0.25f, rise * 0.5f), normal);
        if (cw) mb.Tri(ia, ic, ib);
        else mb.Tri(ia, ib, ic);
    }

    internal static void AddTaperedPrism(MeshBuilder mb, Vector3 baseCentre, float rBottom, float rTop, float height, int sides, float yawRad)
    {
        Vector3 topCentre = baseCentre + Vector3.up * height;
        for (int s = 0; s < sides; s++)
        {
            float a0 = yawRad + 2f * Mathf.PI * s / sides;
            float a1 = yawRad + 2f * Mathf.PI * (s + 1) / sides;
            Vector3 p00 = baseCentre + new Vector3(Mathf.Cos(a0) * rBottom, 0f, Mathf.Sin(a0) * rBottom);
            Vector3 p10 = baseCentre + new Vector3(Mathf.Cos(a0) * rTop, height, Mathf.Sin(a0) * rTop);
            Vector3 p11 = baseCentre + new Vector3(Mathf.Cos(a1) * rTop, height, Mathf.Sin(a1) * rTop);
            Vector3 p01 = baseCentre + new Vector3(Mathf.Cos(a1) * rBottom, 0f, Mathf.Sin(a1) * rBottom);
            Vector3 n = Vector3.Cross(p10 - p00, p11 - p00).normalized;
            int i0 = mb.Add(p00, new Vector2(s / (float)sides, 0f), n);
            int i1 = mb.Add(p10, new Vector2(s / (float)sides, height * 0.5f), n);
            int i2 = mb.Add(p11, new Vector2((s + 1) / (float)sides, height * 0.5f), n);
            int i3 = mb.Add(p01, new Vector2((s + 1) / (float)sides, 0f), n);
            mb.Quad(i0, i1, i2, i3);

            int c0 = mb.Add(topCentre, new Vector2(0.5f, 0.5f), Vector3.up);
            int c1 = mb.Add(p11, new Vector2(1f, 0.5f), Vector3.up);
            int c2 = mb.Add(p10, new Vector2(0.5f, 1f), Vector3.up);
            mb.Tri(c0, c1, c2);
        }
    }

    // ---------- Trees, pines, bushes, rocks, undergrowth, tall grass and cliffs ----------

    internal static void AddTree(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = nav.Relief ? Relief.GroundHeight(nav, wx, wz) : 0f;
        float sink = nav.Relief ? ForestGameTuning.ReliefTrunkExtraSink : 0f;
        float s = prop.Scale;
        float h = Hash01(prop.X * 97 + prop.Z * 31, mapSeed);
        float trunkH = ForestGameTuning.TreeTrunkHeight * Mathf.Lerp(0.85f, 1.20f, h) * s;

        // Flared trunk sized to visibly fill its 1m blocked cell.
        float rBase = Mathf.Clamp(ForestGameTuning.TreeBaseRadius * Mathf.Lerp(0.94f, 1.08f, s), 0.31f, 0.41f);
        float rMid = ForestGameTuning.TreeMidRadius * Mathf.Lerp(0.92f, 1.08f, s);
        float rTop = ForestGameTuning.TreeTopRadius * Mathf.Lerp(0.90f, 1.06f, s);
        AddTaperedTrunk(bucket(pal.Trunk), new Vector3(wx, baseY - sink, wz), rBase, rMid, rTop, trunkH + sink, prop.Turn);

        // Layered low-poly crown: 3 faceted dome blobs (36 + 36 + 24 = 96 tris <= 100).
        int leafIdx = Math.Abs(prop.X * 19 + prop.Z * 41 + mapSeed) % pal.TreeLeaves.Length;
        var crownMb = bucket(pal.TreeLeaves[leafIdx]);
        float yawRad = prop.Turn * Mathf.Deg2Rad;
        float cos = Mathf.Cos(yawRad), sin = Mathf.Sin(yawRad);

        float crownR = 1.48f * s;
        float crownH = 1.42f * s;
        AddFacetedBlob(crownMb, new Vector3(wx, baseY + trunkH + crownH * 0.18f, wz), crownR, crownH, 6, 3, yawRad);
        AddFacetedBlob(crownMb, new Vector3(wx + cos * 0.38f * s, baseY + trunkH + crownH * 0.68f, wz + sin * 0.38f * s), crownR * 0.78f, crownH * 0.80f, 6, 3, yawRad + 0.52f);
        AddFacetedBlob(crownMb, new Vector3(wx - cos * 0.48f * s, baseY + trunkH + crownH * 0.08f, wz - sin * 0.48f * s), crownR * 0.68f, crownH * 0.62f, 6, 2, yawRad + 1.05f);
    }

    internal static void AddPine(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = nav.Relief ? Relief.GroundHeight(nav, wx, wz) : 0f;
        float sink = nav.Relief ? ForestGameTuning.ReliefTrunkExtraSink : 0f;
        float s = prop.Scale;
        float rBase = Mathf.Clamp(ForestGameTuning.PineBaseRadius * Mathf.Lerp(0.94f, 1.06f, s), 0.29f, 0.38f);
        float rMid = ForestGameTuning.PineMidRadius * Mathf.Lerp(0.92f, 1.06f, s);
        float rTop = ForestGameTuning.PineTopRadius * Mathf.Lerp(0.90f, 1.06f, s);
        float trunkH = ForestGameTuning.PineTrunkHeight * s;
        AddTaperedTrunk(bucket(pal.PineTrunk), new Vector3(wx, baseY - sink, wz), rBase, rMid, rTop, trunkH + sink, prop.Turn);

        // Three stacked 6-sided cones (3 * 12 = 36 tris <= 100).
        int leafIdx = Math.Abs(prop.X * 29 + prop.Z * 13 + mapSeed) % pal.PineLeaves.Length;
        var coneMb = bucket(pal.PineLeaves[leafIdx]);
        float yawRad = prop.Turn * Mathf.Deg2Rad;
        float coneBaseY = baseY + ForestGameTuning.PineConeBaseY * s;
        for (int tier = 0; tier < 3; tier++)
        {
            float rad = ForestGameTuning.PineBaseConeRadius * s * (1f - tier * 0.24f);
            float height = ForestGameTuning.PineTierHeight * s * (1f - tier * 0.10f);
            float y = coneBaseY + tier * ForestGameTuning.PineTierStepY * s;
            AddCone(coneMb, new Vector3(wx, y, wz), rad, height, 6, yawRad + tier * 0.35f);
        }
    }

    static void AddBush(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = nav.Relief ? Relief.GroundHeight(nav, wx, wz) - ForestGameTuning.ReliefPropSink : 0f;
        float s = prop.Scale;
        int idx = Math.Abs(prop.X * 17 + prop.Z * 37 + mapSeed) % pal.Bushes.Length;
        var mb = bucket(pal.Bushes[idx]);
        float yaw = prop.Turn * Mathf.Deg2Rad;
        float r = ForestGameTuning.BushRadius * s;
        float h = ForestGameTuning.BushHeight * s;
        AddFacetedBlob(mb, new Vector3(wx, baseY + h * 0.42f, wz), r, h * 0.84f, 6, 2, yaw);
        AddFacetedBlob(mb, new Vector3(wx + Mathf.Cos(yaw) * 0.24f * s, baseY + h * 0.34f, wz + Mathf.Sin(yaw) * 0.24f * s), r * 0.72f, h * 0.68f, 6, 2, yaw + 0.9f);
    }

    static void AddRock(CaveMap nav, ForestProp prop, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float baseY = nav.Relief ? Relief.GroundHeight(nav, wx, wz) - ForestGameTuning.ReliefPropSink : 0f;
        float s = prop.Scale;
        var mb = bucket(((prop.X + prop.Z + mapSeed) & 1) == 0 ? pal.RockA : pal.RockB);
        float yaw = prop.Turn * Mathf.Deg2Rad;
        float r = ForestGameTuning.RockRadius * s;
        float h = ForestGameTuning.RockHeight * s;
        AddFacetedBlob(mb, new Vector3(wx, baseY + h * 0.38f, wz), r, h * 0.85f, 6, 2, yaw);
        AddFacetedBlob(mb, new Vector3(wx - Mathf.Cos(yaw) * 0.22f * s, baseY + h * 0.26f, wz - Mathf.Sin(yaw) * 0.22f * s), r * 0.62f, h * 0.56f, 5, 2, yaw + 1.1f);
    }

    static void AddUndergrowth(CaveMap nav, int x, int z, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket)
    {
        var (wx, wz) = nav.CellToWorld(x, z);
        float baseY = nav.Relief ? Relief.GroundHeight(nav, wx, wz) - ForestGameTuning.ReliefPropSink : 0f;
        float h0 = Hash01(x * 73 + z * 19, mapSeed);
        float h1 = Hash01(x * 41 + z * 89, mapSeed);
        float yaw = h0 * Mathf.PI * 2f;
        float scale = Mathf.Lerp(0.88f, 1.15f, h1);
        float r = ForestGameTuning.UndergrowthRadius * scale;
        float h = ForestGameTuning.UndergrowthHeight * scale;
        var mb = bucket(pal.Undergrowth);
        AddFacetedBlob(mb, new Vector3(wx, baseY + h * 0.36f, wz), r, h * 0.74f, 6, 2, yaw);
        AddFacetedBlob(mb, new Vector3(wx + Mathf.Cos(yaw) * 0.20f, baseY + h * 0.28f, wz + Mathf.Sin(yaw) * 0.20f), r * 0.68f, h * 0.56f, 5, 2, yaw + 1.3f);
    }

    // Dense knee-to-waist crossed grass blades batched per chunk (ShadowCastingMode.Off, non-blocking).
    static void AddTallGrassCell(CaveMap nav, int x, int z, int mapSeed, MeshBuilder mbA, MeshBuilder mbB)
    {
        var (wx, wz) = nav.CellToWorld(x, z);
        float cell = nav.CellSize;
        int count = ForestGameTuning.TallGrassTuftsPerCell;
        int cols = 3, rows = 2;

        for (int t = 0; t < count; t++)
        {
            int gx = t % cols;
            int gz = t / cols;
            int salt = x * 193 + z * 389 + t * 53;
            float jx = (gx + 0.15f + 0.70f * Hash01(salt + 7, mapSeed)) / cols - 0.5f;
            float jz = (gz + 0.15f + 0.70f * Hash01(salt + 19, mapSeed)) / rows - 0.5f;
            float tx = wx + jx * cell * 0.92f;
            float tz = wz + jz * cell * 0.92f;
            float baseY = (nav.Relief ? Relief.GroundHeight(nav, tx, tz) : 0f) - ForestGameTuning.TallGrassBaseSink;

            float height = Mathf.Lerp(ForestGameTuning.TallGrassMinHeight, ForestGameTuning.TallGrassMaxHeight, Hash01(salt + 31, mapSeed));
            float halfW = ForestGameTuning.TallGrassBladeHalfWidth * Mathf.Lerp(0.85f, 1.20f, Hash01(salt + 47, mapSeed));
            float yaw = Hash01(salt + 61, mapSeed) * Mathf.PI;
            float lean = (Hash01(salt + 79, mapSeed) - 0.5f) * 2f * ForestGameTuning.TallGrassTipLean;
            var mb = ((x + z + t) & 1) == 0 ? mbA : mbB;

            for (int b = 0; b < 2; b++)
            {
                float a = yaw + b * (Mathf.PI * 0.5f);
                float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                float nx = -cz, nz = cx;
                Vector3 pL = new Vector3(tx - cx * halfW, baseY, tz - cz * halfW);
                Vector3 pR = new Vector3(tx + cx * halfW, baseY, tz + cz * halfW);
                Vector3 tip = new Vector3(tx + nx * lean, baseY + height, tz + nz * lean);
                Vector3 nFront = new Vector3(nx * 0.35f, 0.94f, nz * 0.35f).normalized;
                Vector3 nBack = new Vector3(-nx * 0.35f, 0.94f, -nz * 0.35f).normalized;

                mb.Tri(mb.Add(pL, Vector2.zero, nFront), mb.Add(tip, Vector2.up, nFront), mb.Add(pR, Vector2.right, nFront));
                mb.Tri(mb.Add(pR, Vector2.right, nBack), mb.Add(tip, Vector2.up, nBack), mb.Add(pL, Vector2.zero, nBack));
            }
        }
    }

    // Steep rocky crag bank filling unwalkable Cliff cells so drops clearly read as impassable.
    static void AddCliffCell(ForestMap map, int x, int z, int mapSeed, Palette pal, Func<Material, MeshBuilder> bucket, GreeneryField scannedRocks = null)
    {
        var nav = map.Nav;
        var (wx, wz) = nav.CellToWorld(x, z);
        float centerY = nav.Relief ? Relief.GroundHeight(nav, wx, wz) : 0f;
        float minNbY = centerY, maxNbY = centerY;
        float slopeX = 0f, slopeZ = 0f;

        for (int d = 0; d < Dir4.Length; d++)
        {
            int nx = x + Dir4[d].dx, nz = z + Dir4[d].dz;
            if (!nav.InBounds(nx, nz)) continue;
            var (nwx, nwz) = nav.CellToWorld(nx, nz);
            float ny = nav.Relief ? Relief.GroundHeight(nav, nwx, nwz) : 0f;
            if (ny < minNbY) minNbY = ny;
            if (ny > maxNbY) maxNbY = ny;
            float diff = centerY - ny;
            slopeX += Dir4[d].dx * diff;
            slopeZ += Dir4[d].dz * diff;
        }

        float h0 = Hash01(x * 83 + z * 29, mapSeed);
        float h1 = Hash01(x * 47 + z * 97, mapSeed);
        float wallBot = minNbY - ForestGameTuning.CliffFaceSink;
        float wallTop = Math.Max(maxNbY, centerY) + Mathf.Lerp(ForestGameTuning.CliffRimMinHeight, ForestGameTuning.CliffRimMaxHeight, h0);
        float wallH = Math.Max(ForestGameTuning.CliffMinBankHeight, wallTop - wallBot);
        float yaw = Mathf.Abs(slopeX) + Mathf.Abs(slopeZ) > 0.05f
            ? Mathf.Atan2(slopeX, slopeZ)
            : h1 * Mathf.PI * 2f;

        // Scanned rock meshes (Greenery role Rock) overlap into the bank, drawn by the field's instancing; the pyramid blobs and the
        // slab below stay only as the fallback when Greenery is not ready.
        if (scannedRocks && Greenery.AddCliffBank(scannedRocks, nav, x, z, mapSeed, minNbY - ForestGameTuning.CliffRockBaseSink, wallTop,
                new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw))))
            return;

        var mbMain = bucket(((x + z + mapSeed) & 1) == 0 ? pal.RockA : pal.RockB);
        var mbAccent = bucket(((x + z + mapSeed) & 1) == 0 ? pal.RockB : pal.Stone);
        AddFacetedBlob(mbMain, new Vector3(wx, wallBot + wallH * 0.5f, wz), ForestGameTuning.CliffRockRadius * Mathf.Lerp(0.95f, 1.12f, h1), wallH, 7, 4, yaw);

        Vector3 dirZ = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
        Vector3 dirX = new Vector3(dirZ.z, 0f, -dirZ.x);
        float slabH = wallH * Mathf.Lerp(0.76f, 0.92f, h0);
        Vector3 slabCenter = new Vector3(wx, wallBot + slabH * 0.5f, wz) + dirZ * (0.12f * nav.CellSize);
        AddBox(mbAccent, slabCenter, dirX, dirZ, Vector3.up,
            ForestGameTuning.CliffSlabWidth, slabH, ForestGameTuning.CliffSlabDepth, 0.45f);
    }

    // ---------- Procedural pickup markers ----------

    static GameObject[] BuildPickups(ForestMap map, ErrandRun run, FurnitureStyle style, Transform root)
    {
        if (run == null || run.Pickups.Count == 0) return Array.Empty<GameObject>();
        var pickupsRoot = new GameObject("ObjetosEncargo");
        pickupsRoot.transform.SetParent(root, false);

        var visuals = new GameObject[run.Pickups.Count];
        for (int i = 0; i < run.Pickups.Count; i++)
        {
            var p = run.Pickups[i];
            var (wx, wz) = map.Nav.CellToWorld(p.Position.X, p.Position.Z);
            var pos = new Vector3(wx, map.Nav.Relief ? Relief.GroundHeight(map.Nav, wx, wz) : 0f, wz);
            var go = BuildPickupMarker(map, p, i, style, pos);
            go.transform.SetParent(pickupsRoot.transform, true);
            visuals[i] = go;
        }
        return visuals;
    }

    static GameObject BuildPickupMarker(ForestMap map, ErrandPickup pickup, int index, FurnitureStyle style, Vector3 cellWorld)
    {
        int seed = unchecked(map.Seed * 131 + index * 397 + pickup.Position.X * 17 + pickup.Position.Z * 31);
        var k = new FurnitureKit(seed, style);
        string id = (pickup.ItemId ?? "").ToLowerInvariant();
        Vector3 worldPos = cellWorld;
        Action<Transform> scans = null; // scanned models, added as children of the pickup's single root once it is built

        void Scan(string model, Vector3 at, float size, ScannedProps.Fit fit = ScannedProps.Fit.Longest)
        {
            float yaw = k.Range(0f, 360f);
            scans += root => ScannedProps.Spawn(root, model, at, yaw, size, fit);
        }
        Finish Sacking(Color c) => Furniture.Tinted(c, Furniture.Burlap, 0.6f, 0.08f);
        Finish Rope() => Furniture.Tinted(ForestGameTuning.RopeColor, Furniture.Straw, 0.3f, 0.1f);
        Finish Iron() => new Finish(ScannedProps.Metal(ForestGameTuning.IronTint, ForestGameTuning.IronMetallic, ForestGameTuning.IronSmoothness), 1f);

        void Sack(Vector3 at, float scale, Finish cloth)
        {
            float yaw = k.Range(0f, 360f);
            k.Shape(cloth, k.Temp(Lathe(ForestGameTuning.SackProfile, ForestGameTuning.SackSides)), at, new Vector3(0f, yaw, 0f), scale);
            k.Shape(Rope(), k.Temp(Ring(ForestGameTuning.SackNeckRadius, 0.022f, 12)), at + Vector3.up * ForestGameTuning.SackNeckHeight * scale,
                new Vector3(90f, 0f, 0f), scale);
        }

        // Crate 02, or a code-built box with iron bands when the model is missing.
        void Crate(Vector3 at)
        {
            if (ScannedProps.Has("wooden_crate_02"))
            {
                Scan("wooden_crate_02", at, ForestGameTuning.PickupCrateLength);
                return;
            }
            k.Box(style.Wood, at + new Vector3(0f, 0.24f, 0f), new Vector3(0.62f, 0.46f, 0.48f), new Vector3(0f, 10f, 0f));
            k.Box(Iron(), at + new Vector3(-0.20f, 0.24f, 0f), new Vector3(0.05f, 0.48f, 0.50f), new Vector3(0f, 10f, 0f));
            k.Box(Iron(), at + new Vector3(0.20f, 0.24f, 0f), new Vector3(0.05f, 0.48f, 0.50f), new Vector3(0f, 10f, 0f));
        }

        switch (id)
        {
            case "hierbas":
            {
                var weeds = Greenery.Of(GreeneryRole.Weed);
                var flowers = Greenery.Of(GreeneryRole.Flower);
                if (ScannedProps.Has("wicker_basket_02"))
                    Scan("wicker_basket_02", Vector3.zero, ForestGameTuning.PickupBasketHeight, ScannedProps.Fit.Height);
                if (weeds.Length > 0 && flowers.Length > 0)
                {
                    // Scanned weeds and flowers alternate in a ring, with one more tuft coming out of the basket.
                    int plants = ForestGameTuning.PickupHerbLeaves + ForestGameTuning.PickupHerbFlowers;
                    for (int i = 0; i <= plants; i++)
                    {
                        bool inBasket = i == plants;
                        var list = inBasket || (i & 1) == 1 ? weeds : flowers;
                        int kind = list[k.Int(0, list.Length - 1)];
                        float a = i * Mathf.PI * 2f / plants;
                        var at = inBasket
                            ? new Vector3(0f, ForestGameTuning.PickupBasketHeight * ForestGameTuning.PickupHerbBasketRise, 0f)
                            : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ForestGameTuning.PickupHerbRingRadius;
                        float yaw = k.Range(0f, 360f);
                        float scale = ForestGameTuning.PickupHerbScale * (inBasket ? ForestGameTuning.PickupHerbBasketScale : 1f);
                        scans += root => Greenery.SpawnPlant(root, kind, at, yaw, scale);
                    }
                    break;
                }
                var stem = Furniture.Tinted(ForestGameTuning.HerbStemColor, Furniture.Straw, 0.3f, 0.2f);
                var bud = Furniture.Tinted(ForestGameTuning.HerbFlowerColor, Furniture.Burlap, 0.3f, 0.2f);
                for (int b = 0; b < 6; b++)
                {
                    float a = b * Mathf.PI * 2f / 6f + k.Range(-0.2f, 0.2f);
                    float dist = k.Range(0.06f, 0.24f);
                    float h = k.Range(0.32f, 0.52f);
                    var basePt = new Vector3(Mathf.Cos(a) * dist, 0f, Mathf.Sin(a) * dist);
                    var topPt = new Vector3(Mathf.Cos(a) * (dist + 0.14f), h, Mathf.Sin(a) * (dist + 0.14f));
                    k.Rod(stem, basePt, topPt, 0.03f);
                    k.Ball(b % 2 == 0 ? bud : stem, topPt, new Vector3(0.14f, 0.12f, 0.14f));
                }
                break;
            }
            case "madera":
            {
                var bark = Furniture.Tinted(ForestGameTuning.TrunkColor, Furniture.Bark, 1f, 0.15f);
                var cut = Furniture.Tinted(ForestGameTuning.CutWoodEndColor, Furniture.Grain, 1f, 0.16f);
                Vector3[] offsets = { new Vector3(0f, 0.11f, -0.14f), new Vector3(0f, 0.11f, 0.14f), new Vector3(0f, 0.29f, 0f) };
                for (int l = 0; l < offsets.Length; l++)
                {
                    var c = offsets[l];
                    k.Rod(bark, c + new Vector3(-0.42f, 0f, 0f), c + new Vector3(0.42f, 0f, 0f), 0.11f);
                    k.Ball(cut, c + new Vector3(-0.42f, 0f, 0f), new Vector3(0.03f, 0.19f, 0.19f));
                    k.Ball(cut, c + new Vector3(0.42f, 0f, 0f), new Vector3(0.03f, 0.19f, 0.19f));
                }
                break;
            }
            case "piedra":
            {
                var big = ArenaBootstrap.LoadRockModelPrefab("rock_07");
                var small = ArenaBootstrap.LoadRockModelPrefab("rock_09");
                if (big && small)
                {
                    float yawBig = k.Range(0f, 360f), yawSmall = k.Range(0f, 360f);
                    scans += root =>
                    {
                        ScannedProps.Spawn(root, big, ArenaBootstrap.MaterialForRockModel("rock_07"), new Vector3(-0.12f, 0f, 0.08f),
                            yawBig, ForestGameTuning.PickupRockSize, out _, ScannedProps.Fit.Longest);
                        ScannedProps.Spawn(root, small, ArenaBootstrap.MaterialForRockModel("rock_09"), new Vector3(0.22f, 0f, -0.16f),
                            yawSmall, ForestGameTuning.PickupRockSmallSize, out _, ScannedProps.Fit.Longest);
                    };
                    break;
                }
                var stoneA = Furniture.Tinted(ForestGameTuning.RockColorA, Furniture.Rock, 1f, 0.1f);
                var stoneB = Furniture.Tinted(ForestGameTuning.RockColorB, Furniture.Rock, 1f, 0.1f);
                k.Ball(stoneA, new Vector3(-0.14f, 0.16f, 0.08f), new Vector3(0.36f, 0.28f, 0.32f));
                k.Ball(stoneB, new Vector3(0.18f, 0.13f, -0.06f), new Vector3(0.32f, 0.24f, 0.28f));
                k.Ball(stoneA, new Vector3(0.02f, 0.10f, -0.22f), new Vector3(0.24f, 0.18f, 0.22f));
                k.Ball(stoneB, new Vector3(0.02f, 0.28f, 0.02f), new Vector3(0.22f, 0.18f, 0.20f));
                break;
            }
            case "pez_rio":
            case "carpa_dorada":
            {
                // The fish itself swims under the water (ArenaBootstrap.Fishing); the bank keeps a clump of reeds, a hint
                // of where to cast.
                var reed = Furniture.Tinted(ForestGameTuning.ReedColor, Furniture.Straw, 0.3f, 0.2f);
                var cattail = Furniture.Tinted(ForestGameTuning.CattailColor, Furniture.Burlap, 0.2f, 0.1f);
                Vector3 waterDir = Vector3.forward;
                for (int d = 0; d < Dir4.Length; d++)
                    if (map.At(pickup.Position.X + Dir4[d].dx, pickup.Position.Z + Dir4[d].dz) == ForestGround.Deep)
                    {
                        waterDir = new Vector3(Dir4[d].dx, 0f, Dir4[d].dz);
                        break;
                    }
                var side = new Vector3(waterDir.z, 0f, -waterDir.x);
                for (int r = 0; r < 9; r++)
                {
                    var foot = waterDir * (0.3f + k.Range(0f, 0.25f)) + side * k.Range(-0.45f, 0.45f);
                    var lean = waterDir * k.Range(0.05f, 0.22f) + side * k.Range(-0.12f, 0.12f);
                    var top = foot + lean + Vector3.up * k.Range(0.7f, 1.15f);
                    k.Rod(reed, foot, top, 0.007f);
                    if (r % 3 == 0) k.Rod(cattail, Vector3.Lerp(foot, top, 0.72f), Vector3.Lerp(foot, top, 0.88f), 0.022f); // bulrush head
                }
                break;
            }
            case "saco_grano":
                Sack(Vector3.zero, 1f, Sacking(ForestGameTuning.SackClothColor));
                break;
            case "fardo_lana":
            {
                var wool = Furniture.Tinted(ForestGameTuning.WoolColor, Furniture.Burlap, 0.3f, 0.02f);
                for (int i = -1; i <= 1; i++)
                    k.Ball(wool, new Vector3(i * 0.18f, 0.20f, 0f), new Vector3(0.34f, 0.40f, 0.46f));
                var loop = k.Temp(Ring(0.18f, 0.016f, 16)); // squeezed to the bale's oval cross-section
                foreach (float x in new[] { -0.09f, 0.09f })
                    k.Add(Rope(), loop, new Vector3(x, 0.20f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.1f, 0.98f, 1f));
                break;
            }
            case "atado_lino":
            {
                var flax = Furniture.Tinted(ForestGameTuning.FlaxColor, Furniture.Straw, 0.3f, 0.08f);
                float h = ForestGameTuning.FlaxStalkHeight, waist = h * 0.45f;
                float spread = Mathf.Tan(ForestGameTuning.FlaxLeanDeg * Mathf.Deg2Rad);
                for (int i = 0; i < ForestGameTuning.FlaxStalks; i++)
                {
                    float a = i * Mathf.PI * 2f / ForestGameTuning.FlaxStalks;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float r = i % 3 == 0 ? 0.015f : 0.045f;
                    var tie = dir * r + Vector3.up * waist;
                    var tip = dir * (r + (h - waist) * spread) + Vector3.up * (h * k.Range(0.9f, 1.05f));
                    k.Rod(flax, dir * (r + waist * spread), tie, ForestGameTuning.FlaxStalkRadius);
                    k.Rod(flax, tie, tip, ForestGameTuning.FlaxStalkRadius);
                    k.Ball(flax, tip, new Vector3(0.05f, 0.09f, 0.05f));
                }
                k.Shape(Rope(), k.Temp(Ring(0.065f, 0.02f, 14)), new Vector3(0f, waist, 0f), new Vector3(90f, 0f, 0f));
                break;
            }
            case "barril_cerveza":
            {
                if (ScannedProps.Has("wine_barrel_01"))
                {
                    Scan("wine_barrel_01", Vector3.zero, ForestGameTuning.PickupBarrelHeight, ScannedProps.Fit.Height);
                    break;
                }
                var hoop = Iron();
                k.Shape(style.Wood, k.Temp(Lathe(new[] { new Vector2(0.24f, 0f), new Vector2(0.30f, 0.34f), new Vector2(0.24f, 0.68f) }, 10)), Vector3.zero);
                k.Shape(hoop, k.Temp(Ring(0.27f, 0.02f, 12)), new Vector3(0f, 0.14f, 0f), new Vector3(90f, 0f, 0f));
                k.Shape(hoop, k.Temp(Ring(0.27f, 0.02f, 12)), new Vector3(0f, 0.54f, 0f), new Vector3(90f, 0f, 0f));
                break;
            }
            case "carga_robada":
            {
                Crate(new Vector3(ForestGameTuning.PickupBundleCrateOffsetX, 0f, 0f));
                var bundle = new Vector3(ForestGameTuning.PickupBundleOffsetX, 0f, 0f);
                Sack(bundle, ForestGameTuning.PickupBundleSackScale, Sacking(ForestGameTuning.BundleClothColor));
                break;
            }
            case "reliquia_familiar":
            {
                var gold = Furniture.Glow(ForestGameTuning.GoldenCarpColor, 0.6f);
                if (ScannedProps.Has("treasure_chest"))
                    Scan("treasure_chest", Vector3.zero, ForestGameTuning.PickupRelicLength);
                else
                {
                    k.Box(style.DarkWood, new Vector3(0f, 0.18f, 0f), new Vector3(0.56f, 0.34f, 0.38f));
                    k.Box(gold, new Vector3(0f, 0.35f, 0f), new Vector3(0.58f, 0.05f, 0.40f));
                    k.Box(gold, new Vector3(0f, 0.22f, -0.20f), new Vector3(0.10f, 0.10f, 0.03f));
                }
                // Soft golden cue so the relic is still easy to find.
                k.Shape(gold, k.Temp(Ring(ForestGameTuning.PickupRelicRingRadius, ForestGameTuning.PickupRelicRingThick, 24)),
                    new Vector3(0f, 0.03f, 0f), new Vector3(90f, 0f, 0f));
                k.Light(new Vector3(0f, ForestGameTuning.PickupRelicGlowHeight, 0f), ForestGameTuning.PickupRelicGlowColor,
                    ForestGameTuning.PickupRelicGlowRange, ForestGameTuning.PickupRelicGlowIntensity);
                break;
            }
            case "paquete_cartas":
            {
                var paper = Furniture.Tinted(ForestGameTuning.ParcelPaperColor, Furniture.Plaster, 0.5f, 0.1f);
                var twine = style.DarkWood;
                var seal = Furniture.Tinted(ForestGameTuning.WaxSealColor, Furniture.Plaster, 0.5f, 0.35f);
                k.Box(paper, new Vector3(0f, 0.10f, 0f), new Vector3(0.44f, 0.18f, 0.32f), new Vector3(0f, 22f, 0f));
                k.Box(twine, new Vector3(0f, 0.11f, 0f), new Vector3(0.46f, 0.04f, 0.04f), new Vector3(0f, 22f, 0f));
                k.Box(twine, new Vector3(0f, 0.11f, 0f), new Vector3(0.04f, 0.04f, 0.34f), new Vector3(0f, 22f, 0f));
                k.Ball(seal, new Vector3(0f, 0.20f, 0f), new Vector3(0.08f, 0.03f, 0.08f));
                break;
            }
            default: // caja_herramientas and fallback crate
            {
                Crate(Vector3.zero);
                break;
            }
        }

        var go = k.Build($"Objeto_{index}_{pickup.ItemId}");
        scans?.Invoke(go.transform);
        go.transform.position = worldPos;
        return go;
    }

    // ---------- Low-poly mesh primitives ----------

    static void AddTaperedTrunk(MeshBuilder mb, Vector3 foot, float rBase, float rMid, float rTop, float height, float turnDeg)
    {
        int sides = ForestGameTuning.TrunkSides;
        float yaw = turnDeg * Mathf.Deg2Rad;
        float[] radii = { rBase, rMid, rTop };
        float[] ys = { -0.06f, Mathf.Min(0.75f, height * 0.28f), height };

        for (int ring = 0; ring < 2; ring++)
        {
            float y0 = ys[ring], y1 = ys[ring + 1];
            float r0 = radii[ring], r1 = radii[ring + 1];
            for (int s = 0; s < sides; s++)
            {
                float a0 = yaw + 2f * Mathf.PI * s / sides;
                float a1 = yaw + 2f * Mathf.PI * (s + 1) / sides;
                Vector3 p00 = foot + new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
                Vector3 p10 = foot + new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                Vector3 p11 = foot + new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                Vector3 p01 = foot + new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                Vector3 n = Vector3.Cross(p10 - p00, p11 - p00).normalized;
                int i0 = mb.Add(p00, new Vector2(s / (float)sides, y0 * 0.5f), n);
                int i1 = mb.Add(p10, new Vector2(s / (float)sides, y1 * 0.5f), n);
                int i2 = mb.Add(p11, new Vector2((s + 1) / (float)sides, y1 * 0.5f), n);
                int i3 = mb.Add(p01, new Vector2((s + 1) / (float)sides, y0 * 0.5f), n);
                mb.Quad(i0, i1, i2, i3);
            }
        }
    }

    internal static void AddCone(MeshBuilder mb, Vector3 baseCentre, float radius, float height, int sides, float yawRad)
    {
        Vector3 tip = baseCentre + Vector3.up * height;
        for (int s = 0; s < sides; s++)
        {
            float a0 = yawRad + 2f * Mathf.PI * s / sides;
            float a1 = yawRad + 2f * Mathf.PI * (s + 1) / sides;
            Vector3 p0 = baseCentre + new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
            Vector3 p1 = baseCentre + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
            Vector3 n = Vector3.Cross(tip - p0, p1 - p0).normalized;
            int i0 = mb.Add(p0, Vector2.zero, n);
            int i1 = mb.Add(tip, new Vector2(0.5f, 1f), n);
            int i2 = mb.Add(p1, Vector2.right, n);
            mb.Tri(i0, i1, i2);

            // Underside cap triangle so looking up under pines looks solid.
            int c0 = mb.Add(baseCentre, Vector2.zero, Vector3.down);
            int c1 = mb.Add(p0, Vector2.right, Vector3.down);
            int c2 = mb.Add(p1, Vector2.one, Vector3.down);
            mb.Tri(c0, c1, c2);
        }
    }

    // Faceted organic dome/boulder: rings=2 -> 4*sides tris; rings=3 -> 6*sides tris.
    internal static void AddFacetedBlob(MeshBuilder mb, Vector3 centre, float radiusXZ, float heightY, int sides, int rings, float yawRad)
    {
        float halfH = heightY * 0.5f;
        Vector3 bot = centre + Vector3.down * halfH;
        Vector3 top = centre + Vector3.up * halfH;

        var ringPts = new Vector3[rings][];
        for (int r = 0; r < rings; r++)
        {
            float v = (r + 1f) / (rings + 1f);
            float theta = (v - 0.5f) * Mathf.PI;
            float rr = radiusXZ * Mathf.Cos(theta);
            float yy = halfH * Mathf.Sin(theta);
            ringPts[r] = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = yawRad + 2f * Mathf.PI * s / sides + (r % 2) * (Mathf.PI / sides);
                ringPts[r][s] = centre + new Vector3(Mathf.Cos(a) * rr, yy, Mathf.Sin(a) * rr);
            }
        }

        // Bottom cap.
        for (int s = 0; s < sides; s++)
        {
            Vector3 a = bot, b = ringPts[0][s], c = ringPts[0][(s + 1) % sides];
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            mb.Tri(mb.Add(a, Vector2.zero, n), mb.Add(b, Vector2.right, n), mb.Add(c, Vector2.up, n));
        }

        // Middle bands.
        for (int r = 0; r + 1 < rings; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                Vector3 p00 = ringPts[r][s], p01 = ringPts[r][next];
                Vector3 p10 = ringPts[r + 1][s], p11 = ringPts[r + 1][next];
                Vector3 n1 = Vector3.Cross(p10 - p00, p11 - p00).normalized;
                mb.Tri(mb.Add(p00, Vector2.zero, n1), mb.Add(p10, Vector2.up, n1), mb.Add(p11, Vector2.one, n1));
                Vector3 n2 = Vector3.Cross(p11 - p00, p01 - p00).normalized;
                mb.Tri(mb.Add(p00, Vector2.zero, n2), mb.Add(p11, Vector2.one, n2), mb.Add(p01, Vector2.right, n2));
            }
        }

        // Top cap.
        int last = rings - 1;
        for (int s = 0; s < sides; s++)
        {
            Vector3 a = ringPts[last][s], b = top, c = ringPts[last][(s + 1) % sides];
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            mb.Tri(mb.Add(a, Vector2.zero, n), mb.Add(b, Vector2.up, n), mb.Add(c, Vector2.right, n));
        }
    }

    internal static void AddBox(MeshBuilder mb, Vector3 center, Vector3 dirX, Vector3 dirZ, Vector3 dirY, float sx, float sy, float sz, float uvTile)
    {
        Vector3 hx = dirX * (sx * 0.5f), hy = dirY * (sy * 0.5f), hz = dirZ * (sz * 0.5f);
        void Face(Vector3 normal, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float uSpan, float vSpan)
        {
            int i0 = mb.Add(a, Vector2.zero, normal);
            int i1 = mb.Add(b, new Vector2(0f, vSpan * uvTile), normal);
            int i2 = mb.Add(c, new Vector2(uSpan * uvTile, vSpan * uvTile), normal);
            int i3 = mb.Add(d, new Vector2(uSpan * uvTile, 0f), normal);
            mb.Quad(i0, i1, i2, i3);
        }
        Vector3 p000 = center - hx - hy - hz, p100 = center + hx - hy - hz;
        Vector3 p101 = center + hx - hy + hz, p001 = center - hx - hy + hz;
        Vector3 p010 = center - hx + hy - hz, p110 = center + hx + hy - hz;
        Vector3 p111 = center + hx + hy + hz, p011 = center - hx + hy + hz;
        Face(dirY, p010, p011, p111, p110, sx, sz);
        Face(-dirY, p001, p000, p100, p101, sx, sz);
        Face(-dirZ, p000, p010, p110, p100, sx, sy);
        Face(dirZ, p101, p111, p011, p001, sx, sy);
        Face(-dirX, p001, p011, p010, p000, sz, sy);
        Face(dirX, p100, p110, p111, p101, sz, sy);
    }

    internal static void AttachMesh(string name, Mesh mesh, Material mat, ShadowCastingMode shadows, Transform parent)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = shadows;
    }

    static float CornerWorldX(CaveMap nav, int gx) => (gx - nav.Entrance.X - 0.5f) * nav.CellSize;
    static float CornerWorldZ(CaveMap nav, int gz) => (gz - nav.Entrance.Z - 0.5f) * nav.CellSize;

    static bool TouchesGround(ForestMap map, int x, int z, ForestGround target)
    {
        for (int i = 0; i < Dir4.Length; i++)
            if (map.At(x + Dir4[i].dx, z + Dir4[i].dz) == target) return true;
        return false;
    }

    static bool TouchesWalkable8(CaveMap nav, int x, int z)
    {
        for (int i = 0; i < Dir8.Length; i++)
            if (nav.Walkable(x + Dir8[i].dx, z + Dir8[i].dz)) return true;
        return false;
    }

    internal static float Hash01(int a, int b)
    {
        unchecked
        {
            uint h = (uint)(a * 374761393 + b * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }
}
