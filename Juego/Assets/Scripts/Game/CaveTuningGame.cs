using UnityEngine;

/// <summary>
/// Balance, navigation, and visual constants for cave-mode outings in the arena.
/// </summary>
public static class CaveTuningGame
{
    public const float WakeRange = 13f;               // legacy constant (cave senses now live in Core/Senses.cs)
    public const float WaterSpeedFactor = 0.7f;       // speed multiplier while standing on a water cell
    public const float CompanionRescueDistance = 45f; // metres past which a companion with no flow path teleports to the player
    public const int CaveMeshChunkSize = 32;          // max cells per side for each chunked cave mesh
    public const int CaveSubGridStep = 2;             // sub-grid subdivisions per 1m cell (0.5m spacing for floor/roof arches)
    public const float CaveBuildBudgetSeconds = 2.5f; // target real-time budget (seconds) for building a typical cave
    public const float WaterBedDepth = 0.25f;         // metres water bed sits below y = 0 at pool interior
    public const float WaterSurfaceDrop = 0.08f;      // metres smooth water sheet sits below dry floor
    public const float WaterShoreSlopeWidth = 0.55f;  // metres inward from shore over which the bed slopes to WaterBedDepth
    public const float MaxWallClearanceShare = 0.45f; // fraction of CellSize max wall clearance so wide bodies traverse 1-cell squeezes
    public const float MinEnemySpawnSpread = 2f;      // minimum metres between hostiles spawned in the same chamber
    public const float SneakCameraDrop = 0.35f;       // metres camera lowers while sneaking
    public const float HomeArrivalRadius = 0.35f;     // metres from HomePosition at which a returning hostile resumes scanning
    public const float InvestigateStopRadius = 0.6f;  // metres from a stimulus source where a suspicious hostile stops
    public const float DormantInvestigateTurnSpeed = 220f; // degrees per second a suspicious or returning hostile turns

    // Darkness, fog, and torches
    public const float CaveFogDensity = 0.06f;        // exponential-squared fog density so distant passages fade to black
    public const float TorchRange = 11f;              // metres of the player's torch light
    // URP point lights fall off with the inverse square, so a light a hand's width from skin burns it flat yellow while one
    // a metre and more away keeps its tone; every carried light therefore rides over and behind its bearer (FALLOS pasada 3 #5).
    public const float TorchIntensity = 3.0f;         // base point-light intensity of the player's torch
    public const float CompanionTorchRange = 7f;      // metres of each companion's dimmer torch light
    public const float CompanionTorchIntensity = 0.55f;// base point-light intensity of a companion's torch
    public const float CompanionTorchHeight = 2.6f;   // metres above floor of a companion's torch light: a metre over its crown
    public const float CompanionTorchOffsetZ = -0.9f; // local forward offset: behind its back
    // The player's own torch light rides over the head, well back: at the hand it sat 10-20 cm from the first-person fists and burnt them yellow (FALLOS 2026-12-07 #10).
    public const float PlayerTorchHeight = 2.35f;     // metres above floor
    public const float PlayerTorchOffsetX = -0.15f;   // local lateral offset (off-hand side)
    public const float PlayerTorchOffsetZ = -0.7f;    // local forward offset: behind the eyes, ~1.6 m from the first-person arms
    public const float TorchFlickerAmplitude = 0.10f; // relative intensity swing for the seeded torch flicker
    public const float TorchFlickerSpeed = 7.5f;      // radians per second base flicker frequency

    // Secret doors
    public const float SecretOpenSeconds = 1.5f;      // seconds holding E to open a secret door

    // Cave audio
    public const float DripMinInterval = 1.8f;        // minimum seconds between drips at a DripPool
    public const float DripMaxInterval = 4.6f;        // maximum seconds between drips at a DripPool
    public const float DripAudibleRange = 12f;        // metres over which a DripPool drip is audible
    public const float DripVolume = 0.55f;            // 3D drip playback volume
    public const float CaveAmbienceVolume = 0.16f;    // looping low cave ambience volume

    // Materials, textures, and colours
    public const float RockTextureMetres = 3f;        // metres per texture repeat on cave walls, ceiling, and rock features
    public const float FloorTextureMetres = 2.5f;     // metres per texture repeat on cave floors
    public const float RockSmoothness = 0.12f;        // constant low smoothness for dry rock materials
    public const float WetRockSmoothness = 0.24f;     // constant low smoothness for wet/mossy rock materials
    public const float WaterSmoothness = 0.94f;       // high glossiness for cave water surface
    public const float ParallaxStrength = 0.03f;      // URP Lit _Parallax scale when height map loads
    public const float RockNormalStrength = 1.4f;     // URP Lit _BumpScale normal strength for cave rock and props

    public static readonly Color RockColor = new Color(0.24f, 0.21f, 0.19f);
    public static readonly Color FloorColor = new Color(0.36f, 0.32f, 0.28f);
    public static readonly Color CeilingColor = new Color(0.20f, 0.18f, 0.17f);
    public static readonly Color WaterColor = new Color(0.05f, 0.13f, 0.19f, 0.78f);
    public static readonly Color TemporaryAmbientColor = new Color(0.62f, 0.60f, 0.58f);
    public static readonly Color CaveDarkAmbient = new Color(0.03f, 0.035f, 0.05f);
    public static readonly Color CaveTorchOffAmbient = new Color(0.09f, 0.10f, 0.14f); // torch out: a faint cold bounce so walls and bodies still read as silhouettes
    public static readonly Color CaveFogColor = new Color(0.01f, 0.012f, 0.02f);
    public static readonly Color TorchColor = new Color(1f, 0.8f, 0.6f); // ~2700 K: warm, but pale enough that skin and hair keep their own hue

    public static readonly Color WallRockTint = new Color(0.46f, 0.43f, 0.40f);
    public static readonly Color CeilingRockTint = new Color(0.38f, 0.36f, 0.34f);
    public static readonly Color FloorRockTint = new Color(0.56f, 0.52f, 0.48f);
    public static readonly Color FloorPatchTint = new Color(0.42f, 0.39f, 0.36f);
    public static readonly Color RubbleFloorTint = new Color(0.52f, 0.49f, 0.45f);
    public static readonly Color WetRockTint = new Color(0.48f, 0.54f, 0.44f);
    public static readonly Color FungusFloorTint = new Color(0.50f, 0.43f, 0.56f);
    public static readonly Color CrystalFloorTint = new Color(0.46f, 0.56f, 0.64f);
    public static readonly Color RockPropTint = new Color(0.50f, 0.47f, 0.44f);

    public static readonly Color MossFloorColor = new Color(0.24f, 0.34f, 0.20f);
    public static readonly Color FungusFloorColor = new Color(0.30f, 0.25f, 0.34f);
    public static readonly Color CrystalFloorColor = new Color(0.28f, 0.36f, 0.42f);
    public static readonly Color RubbleFloorColor = new Color(0.33f, 0.29f, 0.25f);

    public static readonly Color CopperOreColor = new Color(0.76f, 0.42f, 0.22f);
    public static readonly Color IronOreColor = new Color(0.54f, 0.60f, 0.68f);
    public static readonly Color CoalOreColor = new Color(0.14f, 0.14f, 0.16f);

    // Ore veins and mining
    public static readonly Color VeinOutcropRockColor = new Color(0.36f, 0.35f, 0.34f); // medium rock grey for vein outcrops
    public static readonly Color VeinRubbleRockColor = new Color(0.30f, 0.29f, 0.28f);  // slightly darker rock grey for mined rubble
    public static readonly Color CoalGlintColor = new Color(0.24f, 0.25f, 0.30f);       // subtle cold glint for coal speckles
    public static readonly Color MineDropFloaterColor = new Color(0.95f, 0.88f, 0.52f); // floating drop readout colour
    public const float VeinOutcropHeightMin = 0.55f;       // min metres above floor for a wall outcrop centre
    public const float VeinOutcropHeightMax = 1.25f;       // max metres above floor for a wall outcrop centre
    public const float VeinOutcropWidth = 0.52f;           // metres lateral width of the main rock outcrop lump
    public const float VeinOutcropHeight = 0.42f;          // metres vertical height of the main rock outcrop lump
    public const float VeinOutcropDepth = 0.30f;           // metres protrusion of the squashed outcrop from the wall
    public const float VeinSecondaryLumpScale = 0.58f;     // relative size of merged secondary rock lumps
    public const int VeinSpeckleCount = 6;                 // emissive ore crystal speckles per outcrop
    public const float VeinSpeckleSizeMin = 0.045f;        // min metres size of an ore crystal speckle
    public const float VeinSpeckleSizeMax = 0.085f;        // max metres size of an ore crystal speckle
    public const float VeinOreSpeckleEmission = 0.95f;     // emission multiplier for copper and iron ore speckles
    public const float VeinCoalSpeckleEmission = 0.40f;    // emission multiplier for coal speckles
    public const int VeinRubblePieces = 5;                 // small rock chunks left on the floor after mining a vein cell
    public const float VeinRubbleSizeMin = 0.07f;          // min metres diameter of a rubble chunk
    public const float VeinRubbleSizeMax = 0.14f;          // max metres diameter of a rubble chunk
    public const float PickSwingIntervalSeconds = 0.65f;   // seconds between pickaxe strike sounds and sparks while mining
    public const float MiningCancelMoveDistance = 0.35f;   // metres of player movement that cancels an active mining swing

    // Cave rock shape, walls, roof arches/domes, and floor/rubble skirt
    public const float HeadClearHeight = 2.0f;        // metres below which walls may only enter walkable cells by WallIntrusionLow
    public const float WallIntrusionLow = 0.25f;      // max metres walls below HeadClearHeight may intrude into walkable cells
    public const float WallOverhangMax = 0.9f;        // max metres walls at/above HeadClearHeight may overhang into walkable cells
    public const float WallRecessMax = 1.8f;          // max metres walls may recede into rock
    public const float ThinRockRecessShare = 0.40f;   // max share of rock thickness when rock between two walkable areas < 2*WallRecessMax
    public const float WallStepMetres = 0.35f;        // arc-length spacing between consecutive smoothed wall outline points
    public const float OutlineSmoothSpanMetres = 2.5f;// moving-average arc-length window for smoothing wall & water boundaries
    public const int WallRings = 9;                   // vertical vertex rings per wall from floor to roof
    public const float WallLeanStartFraction = 2f / 3f; // fraction of wall height (upper third) where wall rings begin leaning inward
    public const float WallTopShare = 0.6f;           // fraction of local apex height where the top wall ring sits
    public const float WallTopMinHeight = 1.6f;       // minimum metres above floor for the top wall ring
    public const float WallLowRecessBias = -0.60f;    // inward-negative bias low down so walls carve into rock instead of flat-clamping
    public const float WallHighOverhangBias = 0.22f;  // positive bias high up so walls curve inward into the roof arch
    public const float WallCeilingTuck = 0.02f;       // metres top wall ring tucks behind roof surface to prevent seams
    public const float WallFloorTuck = 0.10f;         // metres base wall ring tucks below floor/water bed

    public const float NoiseLargeMetres = 6f;         // large-scale 3D rock displacement wavelength
    public const float NoiseLargeAmplitude = 0.9f;    // large-scale 3D rock displacement amplitude (metres)
    public const float NoiseMediumMetres = 2f;        // medium-scale 3D rock displacement wavelength
    public const float NoiseMediumAmplitude = 0.4f;   // medium-scale 3D rock displacement amplitude (metres)
    public const float NoiseSmallMetres = 0.6f;       // small-scale 3D rock displacement wavelength
    public const float NoiseSmallAmplitude = 0.12f;   // small-scale 3D rock displacement amplitude (metres)
    public const float NoiseRidgeMetres = 2.4f;       // ridged 3D noise wavelength for rock ribs and ledges
    public const float NoiseRidgeAmplitude = 0.30f;   // ridged 3D noise amplitude for rock ribs

    public const float PassageCeilingMin = 2.6f;      // minimum passage apex height (metres)
    public const float PassageCeilingMax = 3.4f;      // maximum passage apex height (metres)
    public const float PassageArchSpan = 1.05f;       // horizontal metres over which passage roof rises from top wall ring to apex
    public const float ChamberArchSpan = 2.40f;       // horizontal metres over which chamber roof rises from top wall ring to dome
    public const float ChamberCeilingMin = 4.5f;      // peak metres roof height for small chambers
    public const float ChamberCeilingMax = 7.0f;      // peak metres roof height for largest chambers
    public const float GiantCeilingMin = 18f;         // peak metres roof height for giant caverns (min)
    public const float GiantCeilingMax = 30f;         // peak metres roof height for giant caverns (max)
    public const float ChamberCeilingRefMinRadius = 3f;  // chamber radius (cells) mapping to ChamberCeilingMin
    public const float ChamberCeilingRefMaxRadius = 10f; // chamber radius (cells) mapping to ChamberCeilingMax
    public const float ChamberTransitionMetres = 3.0f;// distance over which passage roof height blends into chamber domes
    public const float StalactiteRidgeMetres = 1.6f;  // wavelength of ridged downward bumps on chamber domes
    public const float StalactiteDropMax = 0.75f;     // max downward stalactite-like bump in chamber domes
    public const float MinCeilingHeight = 2.4f;       // strict minimum ceiling height where a body can stand (>= MinCeilingWallClearance from wall)
    public const float MinCeilingWallClearance = 0.3f;// metres from wall beyond which MinCeilingHeight applies

    public const float FloorUndulation = 0.06f;       // max metres of gentle low-frequency visual floor undulation
    public const float SkirtHeight = 0.35f;           // max metres the rubble skirt rises at the foot of the wall
    public const float SkirtWidth = 0.5f;             // metres inward from the wall foot over which the rubble skirt slopes
    public const float FloorPatchNoiseFreq = 0.24f;   // cycles per metre for second material patch variation
    public const float FloorPatchThreshold = 0.56f;   // noise cutoff above which dry bare floor swaps material

    // Scanned rock props
    public const int RockPropsPerCaveMax = 60;        // hard cap on scanned rock model instances per cave
    public const int BouldersPerCaveMax = 2;          // max boulder_01 instances per cave
    public const float RockPropCullDistance = 40f;    // metres from player beyond which rock prop renderers disable
    public const float RockPropMinCentreClearance = 0.25f; // min metres a prop stays away from any walkable cell centre
    public const float FallenRockMinScale = 0.36f;    // target metres min diameter for FallenRocks props
    public const float FallenRockMaxScale = 0.66f;    // target metres max diameter for FallenRocks props
    public const float WallRubbleMinScale = 0.26f;    // target metres min diameter for Breakdown stone_01 rubble
    public const float WallRubbleMaxScale = 0.44f;    // target metres max diameter for Breakdown stone_01 rubble
    public const float BoulderMinScale = 1.05f;       // target metres min diameter for boulder_01 props
    public const float BoulderMaxScale = 1.45f;       // target metres max diameter for boulder_01 props
}
