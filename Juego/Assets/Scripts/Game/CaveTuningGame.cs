using UnityEngine;

/// <summary>
/// Balance, navigation, and visual constants for cave-mode outings in the arena.
/// </summary>
public static class CaveTuningGame
{
    public const float WakeRange = 13f;               // legacy constant (cave senses now live in Core/Senses.cs)
    public const float WaterSpeedFactor = 0.7f;       // speed multiplier while standing on a water cell
    public const float CompanionRescueDistance = 45f; // metres past which a companion with no flow path teleports to the player
    public const float CaveWallHeight = 4f;           // metres high for cave rock walls and ceiling
    public const float WallVertexJitter = 0.25f;      // max metres of seeded noise jitter on top wall and ceiling vertices
    public const int CaveMeshChunkSize = 32;          // max cells per side for each chunked cave mesh
    public const float WaterFloorDrop = 0.18f;        // metres water floor sits below dry floor
    public const float MaxWallClearanceShare = 0.45f; // fraction of CellSize max wall clearance so wide bodies traverse 1-cell squeezes
    public const float MinEnemySpawnSpread = 2f;      // minimum metres between hostiles spawned in the same chamber
    public const float DormantTurnSpeed = 18f;        // legacy constant (calm scanning now uses SenseProfile.ScanArc/ScanPeriod)
    public const float SneakCameraDrop = 0.35f;       // metres camera lowers while sneaking
    public const float HomeArrivalRadius = 0.35f;     // metres from HomePosition at which a returning hostile resumes scanning
    public const float InvestigateStopRadius = 0.6f;  // metres from a stimulus source where a suspicious hostile stops
    public const float DormantInvestigateTurnSpeed = 220f; // degrees per second a suspicious or returning hostile turns

    // Darkness, fog, and torches
    public const float CaveFogDensity = 0.06f;        // exponential-squared fog density so distant passages fade to black
    public const float TorchRange = 11f;              // metres of the player's torch light
    public const float TorchIntensity = 4.0f;         // base point-light intensity of the player's torch
    public const float CompanionTorchRange = 7f;      // metres of each companion's dimmer torch light
    public const float CompanionTorchIntensity = 2.2f;// base point-light intensity of a companion's torch
    public const float TorchHandHeight = 1.22f;       // metres above floor where a carried torch light sits
    public const float TorchHandOffsetX = -0.28f;     // local lateral offset from body centre to off-hand
    public const float TorchHandOffsetZ = 0.36f;      // local forward offset from body centre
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

    // Materials and colours
    public static readonly Color RockColor = new Color(0.24f, 0.21f, 0.19f);
    public static readonly Color FloorColor = new Color(0.36f, 0.32f, 0.28f);
    public static readonly Color CeilingColor = new Color(0.20f, 0.18f, 0.17f);
    public static readonly Color WaterColor = new Color(0.18f, 0.34f, 0.48f);
    public static readonly Color TemporaryAmbientColor = new Color(0.62f, 0.60f, 0.58f);
    public static readonly Color CaveDarkAmbient = new Color(0.03f, 0.035f, 0.05f);
    public static readonly Color CaveFogColor = new Color(0.01f, 0.012f, 0.02f);
    public static readonly Color TorchColor = new Color(1f, 0.68f, 0.34f);

    public static readonly Color MossFloorColor = new Color(0.24f, 0.34f, 0.20f);
    public static readonly Color FungusFloorColor = new Color(0.30f, 0.25f, 0.34f);
    public static readonly Color CrystalFloorColor = new Color(0.28f, 0.36f, 0.42f);
    public static readonly Color RubbleFloorColor = new Color(0.33f, 0.29f, 0.25f);

    public static readonly Color CopperOreColor = new Color(0.76f, 0.42f, 0.22f);
    public static readonly Color IronOreColor = new Color(0.54f, 0.60f, 0.68f);
    public static readonly Color CoalOreColor = new Color(0.14f, 0.14f, 0.16f);
    public const float OreGlintStrength = 0.22f;
    public const float CoalGlintStrength = 0.08f;
}
