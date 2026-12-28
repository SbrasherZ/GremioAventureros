using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;

// Presentation component for the VRoid-based male and female human models.
// Maps CharacterLook sliders and colours to blend shapes, bone scales, and Gremio/AnimeToon materials.
public sealed partial class HumanBody : MonoBehaviour
{
    const string MaleModelPath = "Personajes/humano_m";
    const string FemaleModelPath = "Personajes/humano_f";
    const string MaleTexturePath = "Personajes/texturas_m";
    const string FemaleTexturePath = "Personajes/texturas_f";
    const string HairPathFormat = "Personajes/pelo_{0}_{1}"; // style, m|f
    const string HairTexturePathFormat = "Personajes/pelos/{0}";
    const string HairSpringPathFormat = "Personajes/pelos/{0}/resortes_{1}"; // style, m|f
    const string AccessoryPathFormat = "Personajes/adornos/adorno_{0}_{1}"; // id, m|f
    const string AccessoryTexturePathFormat = "Personajes/adornos/{0}";
    const string ShaderResourcePath = "Personajes/AnimeToon";
    const string ShaderName = "Gremio/AnimeToon";

    public const float MaleBaseHeight = 1.80f;
    public const float FemaleBaseHeight = 1.70f;
    public const float MinHeadScale = 0.92f;
    public const float MaxHeadScale = 1.08f;
    public const float MinNeckScale = 0.9f; // uniform: also thins or thickens the neck a little
    public const float MaxNeckScale = 1.1f;
    public const float MinLimbScale = 0.94f;
    public const float MaxLimbScale = 1.06f;
    public const float MinHairLength = 0.7f;
    public const float MaxHairLength = 1.5f;
    public const float MaxBangsLength = 1.3f; // longer bangs cover the eyes of lacio_largo (the male flequillo already reaches them at 1)
    public const float MinBackLength = 0.85f; // shorter backs thin out lacio_largo until the nape shows between the cards
    const int HairRandomMin = 30;
    const int HairRandomMax = 70;
    const float BindposeMatchTolerance = 1e-3f;

    public static readonly Color BaseSkinTone = new Color(0.98f, 0.86f, 0.78f, 1f);

    static readonly Color[] SkinPalette =
    {
        new Color(0.98f, 0.90f, 0.84f),
        new Color(0.95f, 0.83f, 0.74f),
        new Color(0.90f, 0.75f, 0.63f),
        new Color(0.83f, 0.66f, 0.52f),
        new Color(0.73f, 0.55f, 0.41f),
        new Color(0.61f, 0.43f, 0.31f),
        new Color(0.47f, 0.32f, 0.22f),
    };

    static readonly Color[] HairPalette =
    {
        new Color(0.12f, 0.12f, 0.14f), // black
        new Color(0.32f, 0.21f, 0.14f), // dark brown
        new Color(0.54f, 0.37f, 0.23f), // chestnut
        new Color(0.88f, 0.76f, 0.42f), // blonde
        new Color(0.76f, 0.24f, 0.18f), // red
        new Color(0.74f, 0.77f, 0.82f), // silver grey
        new Color(0.26f, 0.48f, 0.86f), // anime blue
        new Color(0.88f, 0.48f, 0.68f), // anime pink
    };

    static readonly Color[] EyePalette =
    {
        new Color(0.34f, 0.22f, 0.14f), // brown
        new Color(0.24f, 0.48f, 0.78f), // blue
        new Color(0.26f, 0.62f, 0.38f), // green
        new Color(0.46f, 0.52f, 0.58f), // grey
        new Color(0.88f, 0.64f, 0.18f), // amber
        new Color(0.58f, 0.28f, 0.82f), // violet
    };

    static readonly string[] CreatorSliderIds =
    {
        "height", "weight", "head_size", "neck_length",
        "shoulders", "chest", "waist", "belly",
        "arm_length", "arm_thickness",
        "leg_length", "hips", "thighs", "glutes",
        "face_round", "jaw_width", "chin_length", "eye_size", "nose_width",
        "hair_bangs", "hair_sides", "hair_back", "hair_locks",
    };

    // Creator bar -> (minus key below 50, plus key above 50); a null key is a one-sided bar. Both sexes.
    static readonly (string Id, string Minus, string Plus)[] SharedKeyPairs =
    {
        ("weight", "Weight_Thin", "Weight_Heavy"),
        ("shoulders", "Shoulders_Narrow", "Shoulders_Wide"),
        ("waist", "Waist_Narrow", "Waist_Wide"),
        ("belly", null, "Belly_Big"),
        ("arm_thickness", "Arms_Thin", "Arms_Thick"),
        ("hips", "Hips_Narrow", "Hips_Wide"),
        ("thighs", "Thighs_Thin", "Thighs_Thick"),
        ("glutes", "Glutes_Flat", "Glutes_Big"),
        ("face_round", null, "Face_Round"),
        ("jaw_width", null, "Jaw_Wide"),
        ("chin_length", null, "Chin_Long"),
        ("eye_size", null, "Eyes_Big"),
        ("nose_width", "Nose_Small", "Nose_Big"),
    };

    // Face bars, same keys on both models (herramientas/blender/salida/madura/controles_f.json and controles_m.json).
    static readonly (string Id, string Minus, string Plus)[] FaceKeyPairs =
    {
        ("eyelid", "Eyelid_Wide", "Eyelid_Heavy"),
        ("eye_length", "Eyes_Short", "Eyes_Long"),
        ("eye_height", "Eyes_Flat", "Eyes_Tall"),
        ("eye_tilt", "Eyes_Tilt_Down", "Eyes_Tilt_Up"),
        ("eye_spacing", "Eyes_Close", "Eyes_Apart"),
        ("eye_position", "Eyes_Low", "Eyes_High"),
        ("brow_height", "Brows_Low", "Brows_High"),
        ("face_long", "Face_Short", "Face_Long"),
        ("cheekbones", "Cheeks_Narrow", "Cheeks_Wide"),
        ("chin_shape", "Chin_Pointed", "Chin_Wide"),
        ("jaw_angle", null, "Jaw_Angle"),
        ("mouth_width", "Mouth_Narrow", "Mouth_Wide"),
        ("mouth_height", "Mouth_Low", "Mouth_High"),
        ("lips_full", "Lips_Thin", "Lips_Full"),
        ("nose_length", "Nose_Short", "Nose_Long"),
        ("nose_height", "Nose_Low", "Nose_High"),
        ("ear_size", "Ears_Small", "Ears_Big"),
    };

    const float EyelidHeavyBlinkBake = 0.3f; // Eyelid_Heavy already bakes Blink x 0.3 into the lid

    static readonly string[] CreatorHairMap =
    {
        "rapado",
        "engominado",
        "despeinado",
        "media_melena",
        "melena",
        "lacio_largo",
        "melena_larga",
        "melena", // it has a high side tail
        "coletas",
        "rodetes",
        "trenzas",
        "flequillo_largo",
        "flequillo",
        "alborotado",
        "lacio_cintura",
        "despeinado_largo",
        "colitas",
        "corona",
    };

    static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    static readonly int EyeDesatId = Shader.PropertyToID("_EyeDesat");
    static readonly int TintId = Shader.PropertyToID("_Tint");
    static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
    static readonly int CullId = Shader.PropertyToID("_Cull");
    static readonly int HairShineId = Shader.PropertyToID("_HairShine");
    static readonly int ShineMaskId = Shader.PropertyToID("_ShineMask");
    static readonly int SkinPartId = Shader.PropertyToID("_SkinPart");
    static readonly int FrecklesId = Shader.PropertyToID("_Freckles");
    static readonly int TintRightId = Shader.PropertyToID("_TintRight");
    static readonly int ShineStrengthId = Shader.PropertyToID("_ShineStrength");
    public const float MinHairShine = 0f; // creator «Brillo del pelo» at 0: no angel ring
    public const float MaxHairShine = 2f;
    const string OutlinePass = "SRPDefaultUnlit";
    const float SkinPartBody = 1f;
    const float SkinPartFace = 2f;
    const float FreckleChance = 0.3f;
    public const string FrecklesLookId = "freckles";
    public const string HairShineLookId = "hair_shine";
    public const string EyeRightLookId = "eye_color_right";
    static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
    static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
    static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
    static readonly int PaintOnId = Shader.PropertyToID("_PaintOn");
    static readonly int ShirtColorId = Shader.PropertyToID("_ShirtColor");
    static readonly int SleeveColorId = Shader.PropertyToID("_SleeveColor");
    static readonly int PantsColorId = Shader.PropertyToID("_PantsColor");
    static readonly int BootColorId = Shader.PropertyToID("_BootColor");
    static readonly int GloveColorId = Shader.PropertyToID("_GloveColor");
    static readonly int CuffColorId = Shader.PropertyToID("_CuffColor");
    static readonly int SleeveToId = Shader.PropertyToID("_SleeveTo");
    static readonly int CuffFromId = Shader.PropertyToID("_CuffFrom");
    static readonly int BootTopId = Shader.PropertyToID("_BootTop");
    static readonly int WaistId = Shader.PropertyToID("_Waist");
    static readonly int NecklineId = Shader.PropertyToID("_Neckline");
    static readonly int StockingEdgeId = Shader.PropertyToID("_StockingEdge");
    static readonly int StockingDentId = Shader.PropertyToID("_StockingDent");
    static readonly int StockingBulgeId = Shader.PropertyToID("_StockingBulge");
    static readonly int StockingBulgeWidthId = Shader.PropertyToID("_StockingBulgeWidth");
    static readonly int StockingDriveLId = Shader.PropertyToID("_StockingDriveL");
    static readonly int StockingDriveRId = Shader.PropertyToID("_StockingDriveR");
    static readonly int StockingLegCentreLId = Shader.PropertyToID("_StockingLegCentreL");
    static readonly int StockingLegCentreRId = Shader.PropertyToID("_StockingLegCentreR");
    static readonly int StockingUpId = Shader.PropertyToID("_StockingUp");
    static readonly int LegPlateColorId = Shader.PropertyToID("_LegPlateColor");
    static readonly Dictionary<bool, Mesh> SharedLegPlateMeshes = new Dictionary<bool, Mesh>();
    static readonly int StockingForwardId = Shader.PropertyToID("_StockingForward");
    static readonly int StockingKnitMapId = Shader.PropertyToID("_StockingKnitMap");
    static readonly int StockingJerseyMapId = Shader.PropertyToID("_StockingJerseyMap");
    static readonly int StockingLaceMapId = Shader.PropertyToID("_StockingLaceMap");
    static readonly int StockingLace2MapId = Shader.PropertyToID("_StockingLace2Map");
    static readonly int StockingKnitNormalId = Shader.PropertyToID("_StockingKnitNormal");
    static readonly int StockingJerseyNormalId = Shader.PropertyToID("_StockingJerseyNormal");
    static readonly int UnderLaceMapId = Shader.PropertyToID("_UnderLaceMap");
    static readonly int StockingWaistId = Shader.PropertyToID("_StockingWaist");
    static readonly StockingSideIds[] StockingSideProps = { new StockingSideIds(""), new StockingSideIds("R") }; // left leg, right leg

    // AnimeToon's per-leg stocking properties: the left leg's carry no suffix, the right leg's end in R.
    sealed class StockingSideIds
    {
        public readonly int Color, Top, Band, Sheer, Stretch, BandStyle, Color2, BandColor, Pattern, Stripe, Net, WeltFrom, BowColor, Garter,
            TrimColor, StrapColor, MetalColor, Lacing;

        public StockingSideIds(string suffix)
        {
            int Id(string name) => Shader.PropertyToID("_Stocking" + name + suffix);
            Color = Id("Color"); Top = Id("Top"); Band = Id("Band"); Sheer = Id("Sheer"); Stretch = Id("Stretch");
            BandStyle = Id("BandStyle"); Color2 = Id("Color2"); BandColor = Id("BandColor"); Pattern = Id("Pattern");
            Stripe = Id("Stripe"); Net = Id("Net"); WeltFrom = Id("WeltFrom"); BowColor = Id("BowColor"); Garter = Id("Garter");
            TrimColor = Id("TrimColor"); StrapColor = Id("StrapColor"); MetalColor = Id("MetalColor"); Lacing = Id("Lacing");
        }
    }

    // A band ring renderer: both legs (side 0) or one leg (1 left, 2 right).
    sealed class StockingRingSlot
    {
        public SkinnedMeshRenderer Renderer;
        public int[] ShapeMap;
        public float[] Sent;    // the weights last copied to Renderer (SyncStockingRingBlendShapes), for SentMap's ring
        public int[] SentMap;
        public int TopMm = int.MinValue;
        public StockingBand Band;
        public int Parts; // RingPartsOf
        public int Side = -1;
    }

    const string StockingKnitMapPath = "Personajes/medias/medias_punto";
    const string StockingJerseyMapPath = "Personajes/medias/medias_acanalado";
    const string StockingLaceMapPath = "Personajes/medias/medias_encaje";
    const string StockingLace2MapPath = "Personajes/medias/medias_encaje_ondas";
    const string StockingKnitNormalPath = "Personajes/medias/medias_punto_normal";
    const string StockingJerseyNormalPath = "Personajes/medias/medias_acanalado_normal";
    const string UnderLaceMapPath = "Personajes/ropa_interior/encaje_floral";

    public const float StockingSheerBase = 0.75f; // default knit opacity at rest (0..1)
    public const float StockingStretch = 0.55f; // share of opacity lost at full joint stretch (0..1)
    public const float StockingEdge = 3f; // fresnel exponent thickening the silhouette edge
    public const float StockingBandHeight = 0.024f; // plain and ribbed top band height in bind-pose metres (matches medias_f)
    public const float StockingLaceBandHeight = 0.06f; // lace top band height in bind-pose metres
    public const float StockingWideBandHeight = 0.05f; // tall plain band of the bow stockings (m)
    const float BowLoopLength = 0.024f; // each bow loop from the knot to its tip (m; bow 6 cm wide)
    const float BowLoopHalfHeight = 0.011f; // widest half height of a bow loop (m)
    const float BowLoopLift = 0.003f; // loop tips rise this much above the knot (m)
    const float BowLoopBulge = 0.006f; // puff of each loop off the band (m)
    const float BowKnotHalfWidth = 0.006f; // knot half width (m)
    const float BowKnotHalfHeight = 0.007f; // knot half height (m)
    const float BowKnotBulge = 0.005f; // knot puff (m)
    const float BowTailLength = 0.035f; // hanging tail length (m)
    const float BowTailWidth = 0.009f; // tail ribbon width (m)
    const float BowTailSpreadDeg = 22f; // tails splay out from straight down (deg)
    const float BowTailNotch = 0.006f; // V cut at the tail ends (m)
    const float BowTailLiftNearKnot = 0.0015f; // tails stand off the band near the knot (m)
    const float BowRibbonThickness = 0.0008f; // tail ribbon thickness (m)
    const float BowBackOffset = 0.0006f; // back sheets sit this far off the band (m)
    const float BowWrapRadius = 0.07f; // the flat bow bends round a thigh of about this radius (m)
    const float BowLoopPinch = 0.55f; // loop outline: widest at this share of its length, pinched at the knot
    const float BowFrontWeight = 0.8f; // anchor direction: front share
    const float BowSideWeight = 0.6f; // anchor direction: outer side share (bow on the outer front)
    const float BowRingFlag = 2f; // UV5.w of bow vertices (1 = band ring); AnimeToon colours them with _StockingBowColor
    const int BowLoopSegments = 10; // loop grid along its length
    const int BowLoopRows = 6; // loop grid across its height
    const int BowKnotSegments = 6; // knot grid per side
    const int BowTailSegments = 6; // tail grid along its length
    public const float StockingBandThickness = 0.002f; // outward band ring offset above leg skin (m)
    public const float StockingDentBase = 0.003f; // base elastic band dent depth into thigh skin (m; 1.5 mm did not read even close up)
    public const float StockingDentThick = 0.7f; // extra dent multiplier at full Thighs_Thick or Weight_Heavy
    public const float StockingBulge = 0.002f; // outward flesh roll height just above the band (m; 1.2 mm did not read)
    const float StockingWeldDistance = 1e-5f; // vertices this close are one point for the strain bake (UV seam duplicates)
    public const float StockingOpaqueFrom = 0.95f; // rest opacity from which a stocking counts as opaque wool
    public const float StockingOpaqueStretch = 0.15f; // opacity lost at full stretch by opaque wool (sheer nylon loses StockingStretch)
    public const float StockingStripePitch = 0.04f; // horizontal stripes: one colour pair every 4 cm of bind height
    public const float StockingTopStripeFirst = 0.015f; // over-knee socks: first stripe starts 15 mm below the band
    public const float StockingTopStripeWidth = 0.008f; // over-knee socks: each of the two stripes is 8 mm
    public const float StockingTopStripeGap = 0.008f; // over-knee socks: 8 mm between the two stripes
    public const float StockingNetWideCell = 0.022f; // wide fishnet diamond pitch (m)
    public const float StockingNetWideThread = 0.0015f; // wide fishnet thread width (m)
    public const float StockingNetFineCell = 0.008f; // fine fishnet diamond pitch (m)
    public const float StockingNetFineThread = 0.0012f; // fine fishnet thread width (m; 0.8 mm read as a faint grey film)
    public const float StockingNetFineFar = 0.75f; // fine fishnet coverage far away (its thread average 0.37 read as pale skin, 0.6 as brown nylon)
    public const float TightsWaist = 0.14f; // tights waist edge in torso position (0 hips, 1 neck; painted trousers sit at 0.1)
    public const float TightsWaistBand = 0.02f; // tights waist band height (m)
    public const float GarterBeltBottom = 0.10f; // garter belt lower edge in torso position (painted trousers' waist)
    public const float GarterBeltTop = 0.20f; // garter belt upper edge in torso position (about 4.5 cm tall)
    public const float GarterStrapWidth = 0.012f; // garter strap width (m)
    public const float LacingStart = 0.02f; // laced slit starts this far below the band (m)
    public const float LacingLength = 0.14f; // laced slit length down the outer thigh (m)
    public const float LacingPitch = 0.028f; // one cord crossing every 2.8 cm (m)
    static readonly Color DefaultStrapColor = new Color(0.36f, 0.22f, 0.12f, 1f); // brown leather
    static readonly Color DefaultGoldColor = new Color(0.95f, 0.76f, 0.30f, 1f);
    const float StockingNoWelt = 10f; // welt start past any leg position: no reinforced knit
    const float TightsLegTop = 10f; // tights paint the whole leg zone
    const float ShaderPatternFishnet = 3f; // AnimeToon _StockingPattern value for both fishnets
    public const float StockingBulgeWidth = 0.012f; // flesh roll span above the band in bind-pose metres
    public const float StockingDriveMax = 1.5f; // upper clamp on per-joint drive weight (caps seiza ~150 deg)
    const float StockingKneeBakeDeg = 90f; // knee flexion baked into UV5.x (deg)
    const float StockingHipBakeDeg = 90f; // forward hip flexion baked into UV5.y (deg)
    const float StockingAnkleBakeDeg = 40f; // plantar ankle flexion baked into UV5.z (deg)
    const float StockingBakeSignTestDeg = 5f; // small probe angle to pick geometric rotation sign (deg)
    const float StockingStrainMin = -0.35f; // lower clamp on smoothed raw edge strain (back of knee compression)
    const float StockingStrainMax = 0.35f; // upper clamp on smoothed raw edge strain
    const float StockingStrainFull = 0.25f; // smoothed raw edge strain normalised to 1.0 on a 90 deg kneecap
    const int StockingStrainSmoothPasses = 2; // neighbour-averaging passes over vertex strain
    const float StockingDriveRefDeg = 90f; // joint angle whose (1 - cos) maps drive weight to 1.0 (deg)
    const float StockingOnAlphaThreshold = 0.5f; // stocking colour alpha above this turns the layer on
    const float StockingBlendShapeFull = 100f; // Unity blend shape weight equal to 1.0 thigh thickness
    const float StockingTopMmScale = 1000f; // metres to whole millimetres for the shared band ring cache key
    const float StockingClipPlaneEpsilon = 1e-5f; // leg-position tolerance for identifying ring edges on a clip plane
    const float StockingEdgeSnapEpsilon = 1e-6f; // edge parameter tolerance to snap clip cuts onto source vertices
    const float StockingBlendDeltaEpsSq = 1e-12f; // squared blend-shape delta threshold for skipping unaffected shapes

    readonly struct LegMetrics
    {
        public readonly float Floor;
        public readonly float Span;
        public readonly Vector3 Up;
        public readonly Vector4 LegCentreL;
        public readonly Vector4 LegCentreR;
        public readonly int LegSubmesh;
        public readonly float TorsoSpan;
        public readonly Vector3 Forward;

        public LegMetrics(float floor, float span, Vector3 up, Vector4 legCentreL, Vector4 legCentreR, int legSubmesh, float torsoSpan, Vector3 forward)
        {
            TorsoSpan = torsoSpan;
            Forward = forward;
            Floor = floor;
            Span = span;
            Up = up;
            LegCentreL = legCentreL;
            LegCentreR = legCentreR;
            LegSubmesh = legSubmesh;
        }
    }

    static readonly Dictionary<bool, Material[]> SharedBaseMaterials = new Dictionary<bool, Material[]>();
    // Loaded once per folder / path: every NPC's hair and accessories asked Resources (and parsed the spring JSON) again.
    static readonly Dictionary<string, Texture2D[]> SharedFolderTextures = new Dictionary<string, Texture2D[]>();
    static readonly Dictionary<string, HairSpringConfig> SharedSpringConfigs = new Dictionary<string, HairSpringConfig>();
    static Shader sharedToonShader;
    static readonly Dictionary<bool, Mesh> SharedPaintedMeshes = new Dictionary<bool, Mesh>();
    static readonly Dictionary<bool, LegMetrics> SharedLegMetrics = new Dictionary<bool, LegMetrics>();
    static readonly Dictionary<(bool female, int topMm, StockingBand band, int parts, int side), Mesh> SharedStockingRingMeshes =
        new Dictionary<(bool, int, StockingBand, int, int), Mesh>();
    static readonly HashSet<string> WarnedMissingBlendShapes = new HashSet<string>(StringComparer.Ordinal);
    static Texture2D sharedStockingKnitMap;
    static Texture2D sharedStockingJerseyMap;
    static Texture2D sharedStockingLaceMap;
    static Texture2D sharedStockingLace2Map;
    static Texture2D sharedStockingKnitNormal;
    static Texture2D sharedStockingJerseyNormal;
    static Texture2D sharedUnderLaceMap;

    enum TintSlot { None, Skin, Hair, Eyes, Brow, Eyeline }

    SkinnedMeshRenderer skinnedRenderer;
    readonly List<Material> ownedMaterials = new List<Material>();
    readonly List<Material> skinMaterials = new List<Material>();
    readonly List<Material> faceSkinMaterials = new List<Material>();
    readonly List<Material> hairMaterials = new List<Material>();
    readonly List<Material> browMaterials = new List<Material>();
    readonly List<Material> eyelineMaterials = new List<Material>();
    readonly List<Material> eyeMaterials = new List<Material>();
    readonly Dictionary<string, int> blendShapeIndices = new Dictionary<string, int>(StringComparer.Ordinal);
    readonly HashSet<string> missingBlendShapes = new HashSet<string>(StringComparer.Ordinal);
    readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>(StringComparer.Ordinal);
    readonly Dictionary<string, Vector3> initialBoneScales = new Dictionary<string, Vector3>(StringComparer.Ordinal);

    float neutralFootHeight;
    float heightScale = 1f;
    SkinnedMeshRenderer hairRenderer;
    readonly List<Transform> hairBoneRoots = new List<Transform>();
    readonly List<SkinnedMeshRenderer> accessoryRenderers = new List<SkinnedMeshRenderer>();
    string accessoriesHair = string.Empty; // hairstyle the accessories were built for (headbands differ per style)
    readonly List<Transform> accessoryBoneRoots = new List<Transform>();
    readonly List<string> accessories = new List<string>();
    readonly List<string> pendingAccessories = new List<string>();
    readonly List<string> requestedAccessories = new List<string>(); // as asked: a hair they do not fit hides them, the next brings them back
    HairToneLook requestedHairTone; // Apply runs before SetHair in game: the new hair takes it when it comes
    // What the hair spring was last fitted to by Apply (zone lengths, lean, bust, height) and its change count then.
    (SkinnedMeshRenderer hair, float bangs, float sides, float back, float locks, float sideLean, float bangsLean, float bust, float height, int changes) lastHairFit;
    System.Collections.ObjectModel.ReadOnlyCollection<string> readonlyAccessories;
    string hairStyle = string.Empty;
    Color hairTint = Color.white;
    float hairBangsScale = 1f;
    float hairSideLean; // -1..1, + = the character's right side longer (creator «Lado más largo»)
    float hairBangsLean;
    float hairShine = 1f;
    float hairSidesScale = 1f;
    float hairBackScale = 1f;
    float hairLocksScale = 1f;
    LegAngles legAngles;
    StockingLook stocking;
    StockingLook stockingLeft;
    StockingLook stockingRight;
    bool stockingOn;
    float stockingTopLegPos;
    float lastStockingDent = -1f;
    bool driveSent;                       // UpdateStockingDrive's last values, so a still pose sets nothing
    Vector4 lastDriveL, lastDriveR;
    int driveSentMaterials;
    int thighsThickIndex = -1;
    int weightHeavyIndex = -1;
    readonly StockingRingSlot[] stockingRings = { new StockingRingSlot(), new StockingRingSlot() }; // [0] both legs or the left, [1] the right
    readonly StockingRingSlot legPlates = new StockingRingSlot(); // leg armour plates (SetLegPlates)

    public static string CreatorHairFor(int option) =>
        option >= 0 && option < CreatorHairMap.Length ? CreatorHairMap[option] : null;

    public static float StockingBandHeightFor(StockingBand band) =>
        band == StockingBand.Lace || band == StockingBand.LaceWave ? StockingLaceBandHeight : band == StockingBand.Wide ? StockingWideBandHeight : StockingBandHeight;

    public bool Female { get; private set; }
    public float Height => (Creature ? GoblinBaseHeight : Female ? FemaleBaseHeight : MaleBaseHeight) * heightScale;
    public int MissingBlendShapeCount => missingBlendShapes.Count;
    public SkinnedMeshRenderer SkinRenderer => skinnedRenderer;
    public SkinnedMeshRenderer StockingRingRenderer => stockingRings[0].Renderer != null ? stockingRings[0].Renderer : stockingRings[1].Renderer;
    public SkinnedMeshRenderer StockingRingRendererRight => stockingRings[1].Renderer; // only when the legs need different rings
    public bool HasStocking => stockingOn;
    public StockingLook Stocking => stocking; // as last passed to SetStocking (the left leg's when two were)
    public StockingLook StockingLeft => stockingLeft;
    public StockingLook StockingRight => stockingRight;
    public float StockingTopLegPos => stockingTopLegPos;
    public float LegFloor => SharedLegMetrics.TryGetValue(Female, out var m) ? m.Floor : 0f;
    // Up and forward in the body mesh's bind pose.
    public bool TryBindAxes(out Vector3 up, out Vector3 forward)
    {
        bool any = SharedLegMetrics.TryGetValue(Female, out var m);
        up = any ? m.Up : Vector3.up;
        forward = any ? m.Forward : Vector3.forward;
        return any;
    }

    public float LegSpan => SharedLegMetrics.TryGetValue(Female, out var m) ? m.Span : 1f;

    public Transform Bone(string boneName) => bones.TryGetValue(boneName, out var bone) ? bone : null;

    // NPC bodies (a guild adventurer or an arena enemy) are skinned only when seen: a cube around the bind-pose box, grown
    // by this much, covers raised arms, loose hair and a fall. The player's own bodies and previews keep skinning off screen.
    const float NpcCullMargin = 0.6f;          // m
    const float NpcCullMinHalfSize = 2f;       // m: in case the imported box is empty or the root bone sits at the feet
    bool cullOffscreen;

    static bool IsNpcBody(Transform t) =>
        t.GetComponentInParent<AdventurerNpc>(true) != null || t.GetComponentInParent<EnemyBody>(true) != null;

    // Also for what is skinned to this body (armour pieces): an NPC's skip skinning off screen with it.
    internal void SetOffscreenSkinning(SkinnedMeshRenderer smr)
    {
        if (!cullOffscreen) { smr.updateWhenOffscreen = true; return; }
        // localBounds lives in the root bone's space (its units included), so the margins are turned into that space.
        var root = smr.rootBone != null ? smr.rootBone : smr.transform;
        float unit = Mathf.Max(1e-4f, Mathf.Abs(root.lossyScale.y));
        var b = smr.localBounds;
        float half = Mathf.Max(Mathf.Max(b.extents.x, b.extents.y), b.extents.z) + NpcCullMargin / unit;
        half = Mathf.Max(half, NpcCullMinHalfSize / unit);
        smr.updateWhenOffscreen = false;
        smr.localBounds = new Bounds(b.center, Vector3.one * (half * 2f));
    }

    public static HumanBody Create(Transform parent, bool female)
    {
        string path = female ? FemaleModelPath : MaleModelPath;
        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null)
            throw new InvalidOperationException($"Human model resource not found at '{path}'.");

        var instance = Instantiate(prefab, parent);
        instance.name = female ? "Humano_F" : "Humano_M";
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        var body = instance.AddComponent<HumanBody>();
        body.Initialize(female);
        return body;
    }

    void Initialize(bool female)
    {
        Female = female;
        skinnedRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
        if (skinnedRenderer == null)
            throw new InvalidOperationException($"No SkinnedMeshRenderer found on '{name}'.");
        skinnedRenderer.sharedMesh = GetOrCreatePaintedMesh(female, skinnedRenderer);
        cullOffscreen = IsNpcBody(transform);
        SetOffscreenSkinning(skinnedRenderer);

        CacheBlendShapes();
        CacheBones();
        legAngles = LegAngles.Create(this);
        AttachJiggle();
        SetupMaterials();
        SetUnderwear(null);
        neutralFootHeight = GetLowestFootWorldY() - transform.position.y;
        ValidateCreatorBlendShapes();
    }

    void CacheBlendShapes()
    {
        blendShapeIndices.Clear();
        thighsThickIndex = -1;
        weightHeavyIndex = -1;
        var mesh = skinnedRenderer.sharedMesh;
        if (mesh == null) return;
        int count = mesh.blendShapeCount;
        for (int i = 0; i < count; i++)
            blendShapeIndices[mesh.GetBlendShapeName(i)] = i;
        if (blendShapeIndices.TryGetValue("Thighs_Thick", out int tt)) thighsThickIndex = tt;
        if (blendShapeIndices.TryGetValue("Weight_Heavy", out int wh)) weightHeavyIndex = wh;
    }

    public BodyJiggle Jiggle { get; private set; }

    // VRoid's bust bones (women only); glutes, thighs, belly and the men's chest need bones added in personajes_vroid.py.
    void AttachJiggle()
    {
        var parts = new List<(Transform, Transform, JiggleZone)>();
        foreach (var side in new[] { "Left", "Right" })
            if (Bone(side + "Bust1") != null && Bone(side + "Bust2") != null)
                parts.Add((Bone(side + "Bust1"), Bone(side + "Bust2"), JiggleZone.Bust));
        if (parts.Count == 0) return;
        Jiggle = gameObject.AddComponent<BodyJiggle>();
        Jiggle.Init(skinnedRenderer, parts);
        var arms = new List<(Transform, Transform, Transform)>();
        foreach (var side in new[] { "Left", "Right" })
            arms.Add((Bone(side + "LowerArm"), Bone(side + "Hand"), Bone(side + "MiddleProximal")));
        Jiggle.SetArms(arms); // the forearms lift the bust (idle Cruzada)
    }

    void CacheBones()
    {
        bones.Clear();
        initialBoneScales.Clear();
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (!bones.ContainsKey(t.name))
            {
                bones[t.name] = t;
                initialBoneScales[t.name] = t.localScale;
            }
        }
    }

    void SetupMaterials()
    {
        var originalMats = skinnedRenderer.sharedMaterials;
        if (!SharedBaseMaterials.TryGetValue(Female, out var baseMats) || baseMats == null || baseMats.Length != originalMats.Length
            || (baseMats.Length > 0 && baseMats[0] == null)) // destroyed with the previous play session (no domain reload between MCP runs)
        {
            var shader = Resources.Load<Shader>(ShaderResourcePath) ?? Shader.Find(ShaderName);
            if (shader == null)
                throw new InvalidOperationException($"Shader '{ShaderName}' not found.");

            var textures = Resources.LoadAll<Texture2D>(Female ? FemaleTexturePath : MaleTexturePath);
            baseMats = new Material[originalMats.Length];
            for (int i = 0; i < originalMats.Length; i++)
            {
                var src = originalMats[i];
                string matName = src != null ? src.name : $"Mat_{i}";
                var mat = new Material(shader) { name = $"{matName}_Toon" };
                Texture tex = FindTexture(matName, textures);
                if (tex != null) mat.SetTexture(BaseMapId, tex);
                mat.SetColor(TintId, Color.white);
                ConfigureMaterialPass(mat, matName);
                mat.SetShaderPassEnabled(OutlinePass, false); // the skin instances turn it back on
                baseMats[i] = mat;
            }
            SharedBaseMaterials[Female] = baseMats;
        }

        var assigned = new Material[baseMats.Length];
        for (int i = 0; i < baseMats.Length; i++)
        {
            var baseMat = baseMats[i];
            TintSlot slot = ClassifyTintSlot(baseMat.name);
            if (slot == TintSlot.None)
            {
                assigned[i] = baseMat;
            }
            else
            {
                var inst = new Material(baseMat) { name = $"{baseMat.name}_Inst" };
                ownedMaterials.Add(inst);
                assigned[i] = inst;
                if (slot == TintSlot.Skin)
                {
                    bool isFace = Contains(baseMat.name, "Face_00");
                    inst.SetFloat(SkinPartId, isFace ? SkinPartFace : SkinPartBody);
                    inst.SetShaderPassEnabled(OutlinePass, true);
                    skinMaterials.Add(inst);
                    if (isFace)
                    {
                        SetFaceLandmarks(inst);
                        faceSkinMaterials.Add(inst);
                    }
                }
                else if (slot == TintSlot.Hair) hairMaterials.Add(inst);
                else if (slot == TintSlot.Brow) browMaterials.Add(inst);
                else if (slot == TintSlot.Eyeline) eyelineMaterials.Add(inst);
                else if (slot == TintSlot.Eyes)
                {
                    if (Contains(baseMat.name, "EyeIris")) inst.SetFloat(EyeDesatId, 1f);
                    eyeMaterials.Add(inst);
                }
            }
        }
        skinnedRenderer.sharedMaterials = assigned;
    }

    // The VRoid textures sit next to the models as PNGs (the FBX's embedded ones don't reach the imported materials);
    // a material takes the texture whose name shares its VRoid part token, the body takes the edited skin.
    static readonly string[] TextureTokens =
        { "EyeHighlight", "EyeExtra", "EyeWhite", "EyeIris", "FaceBrow", "FaceEyelash", "FaceEyeline", "FaceMouth", "Face_00" };

    static Texture FindTexture(string matName, Texture2D[] textures)
    {
        string token = Contains(matName, "Body") ? "_piel" : null;
        for (int i = 0; token == null && i < TextureTokens.Length; i++)
            if (Contains(matName, TextureTokens[i])) token = TextureTokens[i];
        if (token == null) return null;
        foreach (var t in textures)
            if (Contains(t.name, token)) return t;
        Debug.LogWarning($"HumanBody: no texture for material '{matName}'.");
        return null;
    }

    static void ConfigureMaterialPass(Material mat, string matName)
    {
        if (Contains(matName, "EyeHighlight") || Contains(matName, "EyeExtra"))
        {
            mat.SetFloat(SrcBlendId, (float)BlendMode.SrcAlpha);
            mat.SetFloat(DstBlendId, (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat(ZWriteId, 0f);
            mat.SetFloat(CutoffId, 0f);
            mat.renderQueue = 3000;
        }
        else if (Contains(matName, "FaceBrow") || Contains(matName, "FaceEyelash") || Contains(matName, "FaceEyeline") || Contains(matName, "HAIR"))
        {
            // VRoid blends the hair (queue 3000); a cutout keeps it sorted against helmets and hoods.
            mat.SetFloat(SrcBlendId, (float)BlendMode.One);
            mat.SetFloat(DstBlendId, (float)BlendMode.Zero);
            mat.SetFloat(ZWriteId, 1f);
            mat.SetFloat(CutoffId, 0.5f);
            mat.renderQueue = 2450;
        }
        else
        {
            // SKIN, Face_00, EyeWhite, EyeIris, FaceMouth: opaque (queue 2000-2010).
            mat.SetFloat(SrcBlendId, (float)BlendMode.One);
            mat.SetFloat(DstBlendId, (float)BlendMode.Zero);
            mat.SetFloat(ZWriteId, 1f);
            mat.SetFloat(CutoffId, 0f);
            mat.renderQueue = Contains(matName, "EyeIris") || Contains(matName, "FaceMouth") ? 2005 : 2000;
        }
    }

    static TintSlot ClassifyTintSlot(string matName)
    {
        if (Contains(matName, "SKIN") || Contains(matName, "Face_00"))
            return TintSlot.Skin;
        if (Contains(matName, "FaceBrow"))
            return TintSlot.Brow;
        if (Contains(matName, "FaceEyeline"))
            return TintSlot.Eyeline;
        if (Contains(matName, "FaceEyelash") || Contains(matName, "HAIR"))
            return TintSlot.Hair;
        if (Contains(matName, "EyeIris"))
            return TintSlot.Eyes;
        return TintSlot.None;
    }

    static bool Contains(string haystack, string needle) =>
        !string.IsNullOrEmpty(haystack) && haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;

    void ValidateCreatorBlendShapes()
    {
        CheckBlendShape("Weight_Thin");
        CheckBlendShape("Weight_Heavy");
        CheckBlendShape("Shoulders_Narrow");
        CheckBlendShape("Shoulders_Wide");
        if (Female)
        {
            foreach (var (key, _) in BustChain) CheckBlendShape(key);
            CheckBlendShape("Bust_Big");
        }
        else
        {
            CheckBlendShape("Chest_Big");
        }
        foreach (var (_, minus, plus) in SharedKeyPairs)
        {
            CheckBlendShape(minus);
            CheckBlendShape(plus);
        }
        foreach (var (_, minus, plus) in FaceKeyPairs)
        {
            CheckBlendShape(minus);
            CheckBlendShape(plus);
        }
    }

    public void Apply(CharacterLook look, Color skin, Color hair, Color eyes)
    {
        if (Creature) return; // the goblin model has none of it (HumanBody.Creature)
        zoneScales = CreatorPresets.ZoneScales(look, Female);
        Bound = Female && look != null && look.Get(BindingLookId) == 1;
        if (Female)
            ApplyBust(Bound ? Mathf.Min(GetSlider(look, "chest"), BustBar.ClosedPlateMax) : GetSlider(look, "chest"));
        else
            ApplyPair(look, "chest", null, "Chest_Big");
        if (Jiggle != null)
        {
            Jiggle.SetSize((Female ? BustBarValue : GetSlider(look, "chest")) / 100f);
            Jiggle.SetZoneEnabled(JiggleZone.Bust, !Bound);
        }
        foreach (var (id, minus, plus) in SharedKeyPairs) ApplyPair(look, id, minus, plus);
        foreach (var (id, minus, plus) in FaceKeyPairs) ApplyPair(look, id, minus, plus);
        // the game's blink may only close what the heavy lid has not already closed
        BlinkScale = 1f - EyelidHeavyBlinkBake * Mathf.Clamp01((GetSlider(look, "eyelid") - 50f) / 50f) * ZoneScale("Eyelid_Heavy");

        float baseHeight = Female ? FemaleBaseHeight : MaleBaseHeight;
        heightScale = RaceHeights.Metres(Race.Human, baseHeight, GetSlider(look, "height")) / baseHeight; // 1.50 to 1.85 m
        float headScale = EvalScale(GetSlider(look, "head_size"), MinHeadScale, MaxHeadScale);
        float neckScale = EvalScale(GetSlider(look, "neck_length"), MinNeckScale, MaxNeckScale);
        float armScale = EvalScale(GetSlider(look, "arm_length"), MinLimbScale, MaxLimbScale);
        float legScale = EvalScale(GetSlider(look, "leg_length"), MinLimbScale, MaxLimbScale);

        transform.localPosition = Vector3.zero;
        transform.localScale = Vector3.one * heightScale;

        // Child scales compound, so each chain is scaled once at its top and undone at its end:
        // uniform (no skew whatever the bone axes), and hands, feet and head keep their own size.
        SetBoneUniformScale("Neck", neckScale);
        SetBoneUniformScale("Head", headScale / neckScale);
        foreach (var side in new[] { "Left", "Right" })
        {
            SetBoneUniformScale(side + "UpperArm", armScale);
            SetBoneUniformScale(side + "Hand", 1f / armScale);
            SetBoneUniformScale(side + "UpperLeg", legScale);
            SetBoneUniformScale(side + "Foot", 1f / legScale);
        }

        float currentFootHeight = GetLowestFootWorldY() - transform.position.y;
        transform.position += new Vector3(0f, neutralFootHeight * heightScale - currentFootHeight, 0f);

        Color skinTint = new Color(
            Mathf.Clamp(skin.r / BaseSkinTone.r, 0f, 1.2f),
            Mathf.Clamp(skin.g / BaseSkinTone.g, 0f, 1.2f),
            Mathf.Clamp(skin.b / BaseSkinTone.b, 0f, 1.2f),
            1f);
        // Freckles: the creator's «Pecas» bar when the look has one; otherwise (NPC, older saves) some faces get them,
        // fixed by the colours so the same look always gets the same face.
        float freckleRoll = Mathf.Repeat(Mathf.Sin(hair.r * 12.9898f + skin.g * 78.233f + eyes.b * 37.719f) * 43758.5453f, 1f);
        float freckles = look != null && look.Values.ContainsKey(FrecklesLookId)
            ? GetSlider(look, FrecklesLookId) / 100f
            : freckleRoll < FreckleChance ? 1f : 0f;
        for (int i = 0; i < skinMaterials.Count; i++)
        {
            skinMaterials[i].SetColor(TintId, skinTint);
            skinMaterials[i].SetFloat(FrecklesId, freckles);
        }
        hairTint = new Color(hair.r, hair.g, hair.b, 1f);
        hairShine = EvalScale(GetSlider(look, HairShineLookId), MinHairShine, MaxHairShine);
        for (int i = 0; i < hairMaterials.Count; i++)
        {
            hairMaterials[i].SetColor(TintId, hairTint);
            hairMaterials[i].SetFloat(ShineStrengthId, hairShine);
        }
        requestedHairTone = HairToneLook.From(look);
        ApplyHairTone(requestedHairTone);
        // A free colour in «eye_color_right» gives the right eye its own colour (AnimeToon picks it by the side of the eye).
        int rightEye = look != null ? look.Get(EyeRightLookId) : 0;
        Color tintRight = Color.clear;
        if (ColorCode.IsFree(rightEye))
        {
            var (er, eg, eb) = ColorCode.Unpack(ColorCode.RgbOfFree(rightEye));
            tintRight = new Color(er, eg, eb, 1f);
        }
        for (int i = 0; i < eyeMaterials.Count; i++)
        {
            eyeMaterials[i].SetColor(TintId, new Color(eyes.r, eyes.g, eyes.b, 1f));
            eyeMaterials[i].SetColor(TintRightId, tintRight);
        }
        ApplyFacePaint(look, hairTint);
        ApplyBeard(look, hairTint);
        ApplyMarks(look, skin);

        hairBangsScale = EvalScale(GetSlider(look, "hair_bangs"), MinHairLength, MaxBangsLength);
        hairSidesScale = EvalScale(GetSlider(look, "hair_sides"), MinHairLength, MaxHairLength);
        hairBackScale = EvalScale(GetSlider(look, "hair_back"), MinBackLength, MaxHairLength);
        hairLocksScale = EvalScale(GetSlider(look, "hair_locks"), MinHairLength, MaxHairLength);
        // the look's resting face (player); NPC looks have none and keep the face SetFaceMood gave them
        if (look != null && look.Values.ContainsKey(FaceMoods.LookId)) SetFaceMood(look.Get(FaceMoods.LookId));
        ApplyFangs(look);
        faceDirty = true; // BlinkScale may have changed with the eyelid bar
        hairSideLean = (GetSlider(look, "hair_side_lean") - 50f) / 50f;
        hairBangsLean = (GetSlider(look, "hair_bangs_lean") - 50f) / 50f;
        // The creator calls Apply every frame: refit the hair only when something it rests on changed (or another piece re-rested it).
        var spring = hairRenderer != null ? hairRenderer.GetComponent<HairSpring>() : null;
        var fit = (hairRenderer, hairBangsScale, hairSidesScale, hairBackScale, hairLocksScale, hairSideLean, hairBangsLean,
            Jiggle != null ? Jiggle.Size : 0f, heightScale, spring != null ? spring.Changes : 0);
        if (!fit.Equals(lastHairFit))
        {
            ApplyHairZoneScales(hairRenderer);
            SyncHairBust(hairRenderer);
            fit.Item10 = spring != null ? spring.Changes : 0;
            lastHairFit = fit;
        }
        ShowBinding();
        UpdateStockingDent();
        SyncStockingRingBlendShapes();
    }

    // The bust binding ("venda", femenina_venda.py): the player's own choice in the inventory, a look id (0/1) saved with
    // PlayerLook; NPC never wear it. While on, the bust is capped at BustBar.ClosedPlateMax so the closed plate fits, its
    // spring is off, and the cloth shows unless a painted shirt covers it (under a plate it stays inside the plate).
    public const string BindingLookId = "venda";
    const string BindingPath = "Armaduras/venda_f";
    public bool Bound { get; private set; }
    SkinnedMeshRenderer bindingRenderer;
    bool shirtPainted; // the painted shirt lies on the skin: the binding is under it, out of sight
    readonly List<Transform> bindingBoneRoots = new List<Transform>();

    void ShowBinding()
    {
        if (Bound && !shirtPainted && bindingRenderer == null)
        {
            bindingRenderer = InstantiateAndRebind(BindingPath, "binding", bindingBoneRoots);
            if (bindingRenderer != null) bindingRenderer.updateWhenOffscreen = true;
        }
        if (bindingRenderer == null) return;
        bindingRenderer.gameObject.SetActive(Bound && !shirtPainted);
        var src = skinnedRenderer.sharedMesh;
        var mesh = bindingRenderer.sharedMesh;
        for (int i = 0; i < mesh.blendShapeCount; i++)
        {
            int j = src.GetBlendShapeIndex(mesh.GetBlendShapeName(i));
            if (j >= 0) bindingRenderer.SetBlendShapeWeight(i, skinnedRenderer.GetBlendShapeWeight(j));
        }
    }

    public void SetOutfit(PaintedOutfit o)
    {
        if (Creature) return; // the goblin model has none of it (HumanBody.Creature)
        bool anyPiece = o.Shirt.a > 0f || o.Sleeve.a > 0f || o.Pants.a > 0f ||
                        o.Boots.a > 0f || o.Gloves.a > 0f || o.Cuffs.a > 0f;
        float paintOn = anyPiece ? 1f : 0f;
        for (int i = 0; i < skinMaterials.Count; i++)
        {
            var mat = skinMaterials[i];
            mat.SetFloat(PaintOnId, paintOn);
            mat.SetColor(ShirtColorId, underTopHidden ? Color.clear : o.Shirt);
            mat.SetColor(SleeveColorId, o.Sleeve);
            mat.SetColor(PantsColorId, o.Pants);
            mat.SetColor(BootColorId, o.Boots);
            mat.SetColor(GloveColorId, o.Gloves);
            mat.SetColor(CuffColorId, o.Cuffs);
            mat.SetFloat(SleeveToId, o.SleeveTo);
            mat.SetFloat(CuffFromId, o.CuffFrom);
            mat.SetFloat(BootTopId, o.BootTop);
            mat.SetFloat(WaistId, o.Waist);
            mat.SetFloat(NecklineId, o.Neckline);
        }
        outfitShirt = o.Shirt;
        shirtPainted = o.Shirt.a > 0f;
        paintedNipple = Mathf.Clamp01(o.Nipple);
        nippleShow = garmentNipple is float g ? Mathf.Clamp01(g) : shirtPainted ? paintedNipple : UnderNipple;
        ApplyNipple();
        ShowBinding();
    }

    public void SetStocking(StockingLook look) => SetStocking(look, StretchFor(look));

    // One look on both legs, or on one leg with the other bare (look.Sides).
    public void SetStocking(StockingLook look, float stretch)
    {
        ApplyStocking(look.Sides == StockingSides.RightOnly ? StockingLook.None : look,
            look.Sides == StockingSides.LeftOnly ? StockingLook.None : look, stretch, stretch,
            mirrorTights: look.Sides == StockingSides.Both); // one-leg tights keep the other leg bare
        stocking = look;
    }

    // A different stocking on each leg (StockingLook.None leaves that leg bare; Sides is ignored).
    // Tights are one garment: if either leg wears tights, both legs wear them.
    public void SetStocking(StockingLook left, StockingLook right)
    {
        ApplyStocking(left, right, StretchFor(left), StretchFor(right));
        stocking = stockingLeft.Color.a > StockingOnAlphaThreshold ? stockingLeft : stockingRight;
    }

    static float StretchFor(StockingLook look) => look.Sheer >= StockingOpaqueFrom ? StockingOpaqueStretch : StockingStretch;

    static bool StockingIsOn(StockingLook look) => look.Color.a > StockingOnAlphaThreshold;

    void ApplyStocking(StockingLook left, StockingLook right, float stretchL, float stretchR, bool mirrorTights = true)
    {
        if (Creature) return; // the goblin model has none of it (HumanBody.Creature)
        left.Sides = StockingSides.Both;
        right.Sides = StockingSides.Both;
        if (mirrorTights && StockingIsOn(left) && left.Tights) { right = left; stretchR = stretchL; }
        else if (mirrorTights && StockingIsOn(right) && right.Tights) { left = right; stretchL = stretchR; }
        bool onL = StockingIsOn(left), onR = StockingIsOn(right);
        stockingLeft = onL ? left : StockingLook.None;
        stockingRight = onR ? right : StockingLook.None;
        stockingOn = onL || onR;
        lastStockingDent = -1f;
        driveSent = false;
        if (!stockingOn)
        {
            stockingTopLegPos = 0f;
            DestroyStockingRing();
            for (int i = 0; i < skinMaterials.Count; i++)
            {
                var mat = skinMaterials[i];
                if (mat == null) continue;
                foreach (var ids in StockingSideProps)
                {
                    mat.SetColor(ids.Color, Color.clear);
                    mat.SetFloat(ids.BandStyle, 0f);
                    mat.SetColor(ids.BowColor, Color.clear);
                    mat.SetVector(ids.Garter, Vector4.zero);
                }
                mat.SetFloat(StockingDentId, 0f);
                mat.SetFloat(StockingBulgeId, 0f);
                mat.SetVector(StockingWaistId, Vector4.zero);
                mat.SetVector(StockingDriveLId, Vector4.zero);
                mat.SetVector(StockingDriveRId, Vector4.zero);
            }
            return;
        }

        EnsureStockingTextures();
        bool hasMetrics = SharedLegMetrics.TryGetValue(Female, out var metrics);
        float span = Mathf.Max(1e-5f, hasMetrics ? metrics.Span : LegSpan);
        float TopLegPos(StockingLook l) => l.Tights ? TightsLegTop : l.Top / span;
        float topL = TopLegPos(left), topR = TopLegPos(right);
        stockingTopLegPos = Mathf.Max(onL ? topL : 0f, onR ? topR : 0f);
        bool tights = onL ? left.Tights : right.Tights;
        float torsoSpan = Mathf.Max(1e-5f, hasMetrics ? metrics.TorsoSpan : 1f);
        var waist = tights ? new Vector4(TightsWaist, TightsWaistBand / torsoSpan, StockingBulgeWidth / torsoSpan, 0f) : Vector4.zero;
        bool belt = !tights && ((onL && left.Garters) || (onR && right.Garters));
        for (int i = 0; i < skinMaterials.Count; i++)
        {
            var mat = skinMaterials[i];
            if (mat == null) continue;
            SetStockingSide(mat, StockingSideProps[0], left, onL, topL, stretchL, span, belt);
            SetStockingSide(mat, StockingSideProps[1], right, onR, topR, stretchR, span, belt);
            mat.SetFloat(StockingEdgeId, StockingEdge);
            mat.SetFloat(StockingBulgeId, StockingBulge);
            mat.SetFloat(StockingBulgeWidthId, StockingBulgeWidth / span);
            mat.SetVector(StockingWaistId, waist);
            if (hasMetrics)
            {
                mat.SetVector(StockingLegCentreLId, metrics.LegCentreL);
                mat.SetVector(StockingLegCentreRId, metrics.LegCentreR);
                mat.SetVector(StockingUpId, metrics.Up);
                mat.SetVector(StockingForwardId, metrics.Forward);
            }
            if (sharedStockingKnitMap != null) mat.SetTexture(StockingKnitMapId, sharedStockingKnitMap);
            if (sharedStockingJerseyMap != null) mat.SetTexture(StockingJerseyMapId, sharedStockingJerseyMap);
            if (sharedStockingLaceMap != null) mat.SetTexture(StockingLaceMapId, sharedStockingLaceMap);
            if (sharedStockingLace2Map != null) mat.SetTexture(StockingLace2MapId, sharedStockingLace2Map);
            if (sharedStockingKnitNormal != null) mat.SetTexture(StockingKnitNormalId, sharedStockingKnitNormal);
            if (sharedStockingJerseyNormal != null) mat.SetTexture(StockingJerseyNormalId, sharedStockingJerseyNormal);
            if (sharedUnderLaceMap != null) mat.SetTexture(UnderLaceMapId, sharedUnderLaceMap);
        }

        if (tights)
            DestroyStockingRing(); // shortcut: tights have a painted waist band, no ring mesh; add a torso ring if it reads flat close up
        else if (hasMetrics)
        {
            int mmL = Mathf.RoundToInt(left.Top * StockingTopMmScale), mmR = Mathf.RoundToInt(right.Top * StockingTopMmScale);
            int bowL = RingPartsOf(left), bowR = RingPartsOf(right); // bow, bell, trim, strap, armour
            if (onL && onR && mmL == mmR && left.Band == right.Band && bowL == bowR)
            {
                EnsureStockingRing(stockingRings[0], 0, mmL, topL, StockingBandHeightFor(left.Band) / span, left.Band, bowL, metrics);
                ClearStockingRing(stockingRings[1]);
            }
            else
            {
                if (onL) EnsureStockingRing(stockingRings[0], 1, mmL, topL, StockingBandHeightFor(left.Band) / span, left.Band, bowL, metrics);
                else ClearStockingRing(stockingRings[0]);
                if (onR) EnsureStockingRing(stockingRings[1], 2, mmR, topR, StockingBandHeightFor(right.Band) / span, right.Band, bowR, metrics);
                else ClearStockingRing(stockingRings[1]);
            }
            // one mesh for both legs: the shader hides the bare one's
            if ((onL && left.Loose) || (onR && right.Loose)) EnsureLooseSocks(onL && left.Loose ? left.Top : right.Top, metrics);
            else ClearStockingRing(looseSocks);
        }

        UpdateStockingDent();
        UpdateStockingDrive();
        SyncStockingRingBlendShapes();
    }

    // One leg's AnimeToon stocking properties; belt: some leg wears garters (the belt is drawn from either leg's values).
    static void SetStockingSide(Material mat, StockingSideIds ids, StockingLook look, bool on, float topLegPos, float stretch, float span, bool belt)
    {
        if (!on)
        {
            mat.SetColor(ids.Color, Color.clear);
            mat.SetFloat(ids.BandStyle, 0f);
            mat.SetColor(ids.BowColor, Color.clear);
            mat.SetVector(ids.Garter, belt ? new Vector4(GarterBeltBottom, GarterBeltTop, 0f, 0f) : Vector4.zero);
            return;
        }
        float weltFrom = look.Welt > 0f ? (look.Tights ? 1f : topLegPos) - look.Welt / span : StockingNoWelt;
        bool net = look.Pattern == StockingPattern.FishnetWide || look.Pattern == StockingPattern.FishnetFine;
        var netSize = look.Pattern == StockingPattern.FishnetWide
            ? new Vector4(StockingNetWideCell, StockingNetWideThread, 0f, 0f) // z 0: fades to its thread average
            : new Vector4(StockingNetFineCell, StockingNetFineThread, StockingNetFineFar, 0f);
        var stripe = look.Pattern == StockingPattern.Stripes
            ? new Vector4(StockingStripePitch / span, 0f, 0f, 0f)
            : new Vector4(0f, StockingTopStripeFirst / span, StockingTopStripeWidth / span, StockingTopStripeGap / span);
        mat.SetColor(ids.Color, look.Color);
        mat.SetFloat(ids.Top, topLegPos);
        mat.SetFloat(ids.Band, StockingBandHeightFor(look.Band) / span);
        mat.SetFloat(ids.Sheer, Mathf.Clamp01(look.Sheer));
        mat.SetFloat(ids.Stretch, Mathf.Clamp01(stretch));
        mat.SetFloat(ids.BandStyle, (float)look.Band);
        mat.SetColor(ids.Color2, look.Color2);
        mat.SetColor(ids.BandColor, look.BandColor);
        mat.SetFloat(ids.Pattern, net ? ShaderPatternFishnet : (float)look.Pattern);
        mat.SetVector(ids.Stripe, stripe);
        mat.SetVector(ids.Net, netSize);
        mat.SetFloat(ids.WeltFrom, weltFrom);
        mat.SetColor(ids.BowColor, look.BowColor);
        mat.SetColor(ids.TrimColor, look.TrimColor.a > StockingOnAlphaThreshold ? look.TrimColor : look.Color);
        mat.SetColor(ids.StrapColor, look.StrapColor.a > StockingOnAlphaThreshold ? look.StrapColor : DefaultStrapColor);
        mat.SetColor(ids.MetalColor, look.MetalColor.a > StockingOnAlphaThreshold ? look.MetalColor : DefaultGoldColor);
        mat.SetVector(ids.Lacing, look.Lacing
            ? new Vector4(1f, LacingStart / span, LacingLength / span, LacingPitch / span)
            : Vector4.zero);
        mat.SetVector(ids.Garter, belt
            ? new Vector4(GarterBeltBottom, GarterBeltTop, look.Garters ? 0.5f * GarterStrapWidth : 0f, 0f)
            : Vector4.zero);
    }

    static void EnsureStockingTextures()
    {
        if (sharedStockingKnitMap == null) sharedStockingKnitMap = Resources.Load<Texture2D>(StockingKnitMapPath);
        if (sharedStockingJerseyMap == null) sharedStockingJerseyMap = Resources.Load<Texture2D>(StockingJerseyMapPath);
        if (sharedStockingLaceMap == null) sharedStockingLaceMap = Resources.Load<Texture2D>(StockingLaceMapPath);
        if (sharedStockingLace2Map == null) sharedStockingLace2Map = Resources.Load<Texture2D>(StockingLace2MapPath);
        if (sharedStockingKnitNormal == null) sharedStockingKnitNormal = Resources.Load<Texture2D>(StockingKnitNormalPath);
        if (sharedStockingJerseyNormal == null) sharedStockingJerseyNormal = Resources.Load<Texture2D>(StockingJerseyNormalPath);
        if (sharedUnderLaceMap == null) sharedUnderLaceMap = Resources.Load<Texture2D>(UnderLaceMapPath);
    }

    void DestroyStockingRing()
    {
        foreach (var slot in stockingRings) ClearStockingRing(slot);
        ClearStockingRing(looseSocks);
    }

    void ClearStockingRing(StockingRingSlot slot)
    {
        if (slot.Renderer != null)
            DestroyHairInstance(slot.Renderer.gameObject);
        slot.Renderer = null;
        slot.ShapeMap = null;
        slot.TopMm = int.MinValue;
        slot.Side = -1;
    }

    // Leg armour (the armour trousers slot): shin, knee and thigh plates of metal colour, on bare legs or over any stocking.
    public void SetLegPlates(bool on, Color metal)
    {
        foreach (var mat in skinMaterials)
            if (mat != null) mat.SetColor(LegPlateColorId, metal);
        if (!on) { ClearStockingRing(legPlates); return; }
        if (legPlates.Renderer != null || skinnedRenderer == null || skinnedRenderer.sharedMesh == null) return;
        if (!SharedLegMetrics.TryGetValue(Female, out var metrics)) return;
        if (!SharedLegPlateMeshes.TryGetValue(Female, out var mesh) || mesh == null)
        {
            mesh = BuildLegPlatesMesh(skinnedRenderer.sharedMesh, metrics);
            if (mesh == null) return;
            SharedLegPlateMeshes[Female] = mesh;
        }
        AttachRingRenderer(legPlates, mesh, metrics, "LegPlates");
        SyncStockingRingBlendShapes();
    }

    public SkinnedMeshRenderer LegPlatesRenderer => legPlates.Renderer;

    void EnsureStockingRing(StockingRingSlot slot, int side, int topMm, float topLegPos, float bandLegPos, StockingBand band, int parts, LegMetrics metrics)
    {
        if (slot.Renderer != null && slot.Side == side && slot.TopMm == topMm && slot.Band == band && slot.Parts == parts) return;
        ClearStockingRing(slot);
        if (skinnedRenderer == null || skinnedRenderer.sharedMesh == null) return;

        var ringMesh = GetOrCreateStockingRingMesh(Female, topMm, topLegPos, bandLegPos, band, parts, side, skinnedRenderer.sharedMesh, metrics);
        if (ringMesh == null) return;
        AttachRingRenderer(slot, ringMesh, metrics, "StockingBandRing");
        slot.TopMm = topMm;
        slot.Band = band;
        slot.Parts = parts;
        slot.Side = side;
    }

    // A skinned renderer for a ring-built mesh, on the body's bones and leg material, with its shape map.
    void AttachRingRenderer(StockingRingSlot slot, Mesh ringMesh, LegMetrics metrics, string objectName)
    {
        Material legMat = null;
        var bodyMats = skinnedRenderer.sharedMaterials;
        if (metrics.LegSubmesh >= 0 && metrics.LegSubmesh < bodyMats.Length)
            legMat = bodyMats[metrics.LegSubmesh];
        if (legMat == null)
        {
            for (int i = 0; i < skinMaterials.Count; i++)
            {
                var m = skinMaterials[i];
                if (m != null && Mathf.Abs(m.GetFloat(SkinPartId) - SkinPartBody) < 0.1f)
                {
                    legMat = m;
                    break;
                }
            }
        }

        var srcTr = skinnedRenderer.transform;
        var ringGo = new GameObject(objectName) { layer = srcTr.gameObject.layer };
        ringGo.transform.SetParent(srcTr.parent != null ? srcTr.parent : transform, false);
        ringGo.transform.localPosition = srcTr.localPosition;
        ringGo.transform.localRotation = srcTr.localRotation;
        ringGo.transform.localScale = srcTr.localScale;

        var ringSmr = ringGo.AddComponent<SkinnedMeshRenderer>();
        ringSmr.sharedMesh = ringMesh;
        ringSmr.bones = skinnedRenderer.bones;
        ringSmr.rootBone = skinnedRenderer.rootBone;
        if (legMat != null) ringSmr.sharedMaterial = legMat;
        ringSmr.shadowCastingMode = ShadowCastingMode.On;
        ringSmr.receiveShadows = true;
        ringSmr.updateWhenOffscreen = skinnedRenderer.updateWhenOffscreen;
        ringSmr.localBounds = skinnedRenderer.localBounds; // same root bone: the body's box covers the legs' rings

        int ringShapeCount = ringMesh.blendShapeCount;
        var map = new int[ringShapeCount];
        for (int i = 0; i < ringShapeCount; i++)
        {
            string shapeName = ringMesh.GetBlendShapeName(i);
            map[i] = blendShapeIndices.TryGetValue(shapeName, out int bodyIdx) ? bodyIdx : -1;
        }

        slot.Renderer = ringSmr;
        slot.ShapeMap = map;
    }

    // Runs every frame for stocking wearers: arrays walked directly (no iterator) and a weight set only when it changed.
    void SyncStockingRingBlendShapes()
    {
        if (skinnedRenderer == null) return;
        for (int s = 0; s < stockingRings.Length; s++) SyncRingBlendShapes(stockingRings[s]);
        SyncRingBlendShapes(legPlates);
        SyncRingBlendShapes(looseSocks);
        for (int s = 0; s < gloveParts.Length; s++) SyncRingBlendShapes(gloveParts[s]);
    }

    void SyncRingBlendShapes(StockingRingSlot slot)
    {
        if (slot.Renderer == null || slot.ShapeMap == null) return;
        if (slot.SentMap != slot.ShapeMap) // a new ring (each gets its own map): every weight is sent once
        {
            slot.Sent = new float[slot.ShapeMap.Length];
            System.Array.Fill(slot.Sent, float.NaN);
            slot.SentMap = slot.ShapeMap;
        }
        for (int i = 0; i < slot.ShapeMap.Length; i++)
        {
            int bodyIdx = slot.ShapeMap[i];
            if (bodyIdx < 0) continue;
            float weight = skinnedRenderer.GetBlendShapeWeight(bodyIdx);
            if (weight.Equals(slot.Sent[i])) continue;
            slot.Renderer.SetBlendShapeWeight(i, weight);
            slot.Sent[i] = weight;
        }
    }

    readonly struct RingClipVert
    {
        public readonly int SrcA;
        public readonly int SrcB;
        public readonly float T;
        public readonly float LegPos;
        public readonly byte PlaneTag; // 0 original vertex, 1 bottom clip plane, 2 top clip plane

        public RingClipVert(int srcA, int srcB, float t, float legPos, byte planeTag)
        {
            SrcA = srcA;
            SrcB = srcB;
            T = t;
            LegPos = legPos;
            PlaneTag = planeTag;
        }
    }

    readonly struct RingVertexSource
    {
        public readonly int SrcA;
        public readonly int SrcB;
        public readonly float T;
        public readonly bool IsLip;

        public RingVertexSource(int srcA, int srcB, float t, bool isLip)
        {
            SrcA = srcA;
            SrcB = srcB;
            T = t;
            IsLip = isLip;
        }
    }

    static Mesh GetOrCreateStockingRingMesh(
        bool female,
        int topMm,
        float topLegPos,
        float bandLegPos,
        StockingBand band,
        int parts,
        int side,
        Mesh srcMesh,
        LegMetrics metrics)
    {
        var key = (female, topMm, band, parts, side);
        if (SharedStockingRingMeshes.TryGetValue(key, out var cached) && cached != null)
            return cached;

        var built = BuildStockingRingMesh(female, topMm, topLegPos, bandLegPos, band, parts, side, srcMesh, metrics);
        if (built != null)
            SharedStockingRingMeshes[key] = built;
        return built;
    }

    // Extracts leg-zone triangles overlapping [top - band, top], clips them cleanly against both planes,
    // offsets the outer surface by StockingBandThickness along vertex normals, closes top/bottom lips,
    // tags UV5.w = 1, and copies every body blend shape with non-zero delta on the used vertices.
    static Mesh BuildStockingRingMesh(
        bool female,
        int topMm,
        float topLegPos,
        float bandLegPos,
        StockingBand band,
        int parts,
        int side,
        Mesh srcMesh,
        LegMetrics metrics)
    {
        bool bow = PartBow(parts);
        var srcVerts = srcMesh.vertices;
        int srcCount = srcVerts.Length;
        if (srcCount == 0 || bandLegPos <= 1e-6f) return null;

        var srcNormals = WeldNormals(srcVerts, srcMesh.normals);
        var srcTangents = srcMesh.tangents;
        var srcUv0 = srcMesh.uv;
        var srcUv3 = new List<Vector4>(srcCount);
        var srcUv4 = new List<Vector3>(srcCount);
        var srcUv5 = new List<Vector4>(srcCount);
        srcMesh.GetUVs(3, srcUv3);
        srcMesh.GetUVs(4, srcUv4);
        srcMesh.GetUVs(5, srcUv5);
        var srcWeights = srcMesh.boneWeights;
        var srcBindposes = srcMesh.bindposes;

        if (srcNormals.Length != srcCount || srcUv3.Count != srcCount || srcUv4.Count != srcCount
            || srcUv5.Count != srcCount || srcWeights.Length != srcCount)
            return null;

        bool hasTangents = srcTangents != null && srcTangents.Length == srcCount;
        bool hasUv0 = srcUv0 != null && srcUv0.Length == srcCount;
        Vector3 up = metrics.Up.sqrMagnitude > 1e-6f ? metrics.Up.normalized : Vector3.up;

        var outPositions = new List<Vector3>(512);
        var outNormals = new List<Vector3>(512);
        var outTangents = hasTangents ? new List<Vector4>(512) : null;
        var outUv0 = hasUv0 ? new List<Vector2>(512) : null;
        var outUv3 = new List<Vector4>(512);
        var outUv4 = new List<Vector3>(512);
        var outUv5 = new List<Vector4>(512);
        var outWeights = new List<BoneWeight>(512);
        var outSources = new List<RingVertexSource>(512);
        var outTriangles = new List<int>(1536);

        var outerVertMap = new Dictionary<(int a, int b, byte plane), int>(512);
        var lipVertMap = new Dictionary<(int a, int b, byte plane, byte kind), int>(256);
        var usedSourceMask = new bool[srcCount];
        var usedSourceIndices = new List<int>(256);
        float curFlag = 1f, curThickness = StockingBandThickness;

        int AddVertex(RingClipVert cv, float offset, bool overrideNormal, Vector3 lipNormal)
        {
            int a = cv.SrcA, b = cv.SrcB;
            float t = cv.T;
            if (!usedSourceMask[a]) { usedSourceMask[a] = true; usedSourceIndices.Add(a); }
            if (!usedSourceMask[b]) { usedSourceMask[b] = true; usedSourceIndices.Add(b); }

            Vector3 pos = a == b ? srcVerts[a] : Vector3.Lerp(srcVerts[a], srcVerts[b], t);
            Vector3 nrm = a == b ? srcNormals[a] : Vector3.Lerp(srcNormals[a], srcNormals[b], t);
            if (nrm.sqrMagnitude > 1e-12f) nrm.Normalize();
            else nrm = srcNormals[a];

            if (offset != 0f) pos += nrm * offset;

            int idx = outPositions.Count;
            outPositions.Add(pos);
            outNormals.Add(overrideNormal ? lipNormal : nrm);

            if (hasTangents)
            {
                Vector4 tan;
                if (a == b)
                {
                    tan = srcTangents[a];
                }
                else
                {
                    Vector4 ta = srcTangents[a], tb = srcTangents[b];
                    Vector3 txyz = Vector3.Lerp(new Vector3(ta.x, ta.y, ta.z), new Vector3(tb.x, tb.y, tb.z), t);
                    if (txyz.sqrMagnitude > 1e-12f) txyz.Normalize();
                    else txyz = new Vector3(ta.x, ta.y, ta.z);
                    tan = new Vector4(txyz.x, txyz.y, txyz.z, t < 0.5f ? ta.w : tb.w);
                }
                outTangents.Add(tan);
            }

            if (hasUv0)
                outUv0.Add(a == b ? srcUv0[a] : Vector2.Lerp(srcUv0[a], srcUv0[b], t));

            Vector4 uv3 = a == b ? srcUv3[a] : Vector4.Lerp(srcUv3[a], srcUv3[b], t);
            uv3.x = 3f;
            uv3.w = cv.LegPos;
            outUv3.Add(uv3);
            outUv4.Add(a == b ? srcUv4[a] : Vector3.Lerp(srcUv4[a], srcUv4[b], t));

            Vector4 uv5 = a == b ? srcUv5[a] : Vector4.Lerp(srcUv5[a], srcUv5[b], t);
            uv5.w = curFlag;
            outUv5.Add(uv5);

            outWeights.Add(a == b ? NormalizeBoneWeight(srcWeights[a]) : LerpBoneWeight(srcWeights[a], srcWeights[b], t));
            outSources.Add(new RingVertexSource(a, b, t, overrideNormal));
            return idx;
        }

        int GetOrAddOuter(RingClipVert cv)
        {
            var k = (cv.SrcA, cv.SrcB, cv.PlaneTag);
            if (!outerVertMap.TryGetValue(k, out int idx))
            {
                idx = AddVertex(cv, curThickness, false, Vector3.zero);
                outerVertMap[k] = idx;
            }
            return idx;
        }

        int GetOrAddLip(RingClipVert cv, byte kind, float offset, Vector3 lipNormal)
        {
            var k = (cv.SrcA, cv.SrcB, cv.PlaneTag, kind);
            if (!lipVertMap.TryGetValue(k, out int idx))
            {
                idx = AddVertex(cv, offset, true, lipNormal);
                lipVertMap[k] = idx;
            }
            return idx;
        }

        var polyA = new List<RingClipVert>(6);
        var polyB = new List<RingClipVert>(6);
        var polyIndices = new int[6];

        // One clipped band of leg skin between two leg positions, offset by thickness, with closed lips.
        void ClipBand(float bandMin, float bandMax, float flag, float thickness, byte tagBase)
        {
        curFlag = flag;
        curThickness = thickness;
        for (int sub = 0; sub < srcMesh.subMeshCount; sub++)
        {
            var subTris = srcMesh.GetTriangles(sub);
            for (int ti = 0; ti + 2 < subTris.Length; ti += 3)
            {
                int i0 = subTris[ti], i1 = subTris[ti + 1], i2 = subTris[ti + 2];
                if (Mathf.RoundToInt(srcUv3[i0].x) != 3
                    || Mathf.RoundToInt(srcUv3[i1].x) != 3
                    || Mathf.RoundToInt(srcUv3[i2].x) != 3)
                    continue;

                if (side != 0 && (srcVerts[i0].x < 0f) != (side == 1))
                    continue; // one leg's ring (Left bones sit at -x)
                if ((srcVerts[i0].x < 0f) != (srcVerts[i1].x < 0f) || (srcVerts[i0].x < 0f) != (srcVerts[i2].x < 0f))
                    continue; // a crotch triangle joining both legs: it stretched into dark spikes when the legs part (running)
                float l0 = srcUv3[i0].w, l1 = srcUv3[i1].w, l2 = srcUv3[i2].w;
                if (Mathf.Max(l0, Mathf.Max(l1, l2)) <= bandMin || Mathf.Min(l0, Mathf.Min(l1, l2)) >= bandMax)
                    continue;

                polyA.Clear();
                polyA.Add(new RingClipVert(i0, i0, 0f, l0, 0));
                polyA.Add(new RingClipVert(i1, i1, 0f, l1, 0));
                polyA.Add(new RingClipVert(i2, i2, 0f, l2, 0));

                ClipPolygonAgainstPlane(polyA, polyB, srcUv3, bandMin, true, (byte)(tagBase + 1));
                if (polyB.Count < 3) continue;
                ClipPolygonAgainstPlane(polyB, polyA, srcUv3, bandMax, false, (byte)(tagBase + 2));
                int m = polyA.Count;
                if (m < 3) continue;

                float polyMinL = float.PositiveInfinity, polyMaxL = float.NegativeInfinity;
                for (int k = 0; k < m; k++)
                {
                    float lv = polyA[k].LegPos;
                    if (lv < polyMinL) polyMinL = lv;
                    if (lv > polyMaxL) polyMaxL = lv;
                }
                if (polyMaxL - polyMinL <= StockingClipPlaneEpsilon) continue;

                for (int k = 0; k < m; k++)
                    polyIndices[k] = GetOrAddOuter(polyA[k]);
                for (int k = 1; k + 1 < m; k++)
                {
                    outTriangles.Add(polyIndices[0]);
                    outTriangles.Add(polyIndices[k]);
                    outTriangles.Add(polyIndices[k + 1]);
                }

                for (int k = 0; k < m; k++)
                {
                    RingClipVert eA = polyA[k];
                    RingClipVert eB = polyA[(k + 1) % m];
                    bool onTop = Mathf.Abs(eA.LegPos - bandMax) <= StockingClipPlaneEpsilon
                              && Mathf.Abs(eB.LegPos - bandMax) <= StockingClipPlaneEpsilon;
                    bool onBottom = !onTop
                              && Mathf.Abs(eA.LegPos - bandMin) <= StockingClipPlaneEpsilon
                              && Mathf.Abs(eB.LegPos - bandMin) <= StockingClipPlaneEpsilon;
                    if (!onTop && !onBottom) continue;

                    Vector3 lipNormal = onTop ? up : -up;
                    byte outerKind = (byte)(onTop ? 0 : 2);
                    byte innerKind = (byte)(onTop ? 1 : 3);
                    int aOut = GetOrAddLip(eA, outerKind, curThickness, lipNormal);
                    int bOut = GetOrAddLip(eB, outerKind, curThickness, lipNormal);
                    if ((outPositions[bOut] - outPositions[aOut]).sqrMagnitude < 1e-12f) continue;
                    int aIn = GetOrAddLip(eA, innerKind, 0f, lipNormal);
                    int bIn = GetOrAddLip(eB, innerKind, 0f, lipNormal);

                    Vector3 cross = Vector3.Cross(outPositions[aIn] - outPositions[aOut], outPositions[bIn] - outPositions[aOut]);
                    if (Vector3.Dot(cross, lipNormal) >= 0f)
                    {
                        outTriangles.Add(aOut); outTriangles.Add(aIn); outTriangles.Add(bIn);
                        outTriangles.Add(aOut); outTriangles.Add(bIn); outTriangles.Add(bOut);
                    }
                    else
                    {
                        outTriangles.Add(aOut); outTriangles.Add(bIn); outTriangles.Add(aIn);
                        outTriangles.Add(aOut); outTriangles.Add(bOut); outTriangles.Add(bIn);
                    }
                }
            }
        }
        }

        float bandMin = topLegPos - bandLegPos;
        float bandMax = topLegPos;
        ClipBand(bandMin, bandMax, 1f, StockingBandThickness, 0);
        if (outPositions.Count == 0 || outTriangles.Count == 0) return null;

        if (bow)
        {
            // One bow per leg on the outer front of the band, skinned and shaped like the ring vertex it sits on.
            Vector3 fwd = metrics.Forward.sqrMagnitude > 1e-6f ? metrics.Forward.normalized : Vector3.forward;
            // The clipped band has vertices only on its two edges: anchor on the top edge, centre the bow half a band lower.
            float bandHalfMetres = 0.5f * bandLegPos * metrics.Span;
            foreach (float sideSign in new[] { -1f, 1f })
            {
                if (side != 0 && (sideSign < 0f) != (side == 1)) continue;
                Vector3 dir = (fwd * BowFrontWeight + Vector3.right * (sideSign * BowSideWeight)).normalized;
                int anchor = -1;
                float best = float.NegativeInfinity;
                foreach (int vi in outerVertMap.Values)
                {
                    if (Mathf.Sign(outPositions[vi].x) != sideSign) continue;
                    if (outUv3[vi].w < bandMax - StockingClipPlaneEpsilon) continue;
                    float score = Vector3.Dot(outNormals[vi], dir);
                    if (score > best) { best = score; anchor = vi; }
                }
                if (anchor < 0) continue;
                int first = outPositions.Count;
                AppendBowGeometry(outPositions[anchor] - up * bandHalfMetres, outNormals[anchor], up, outPositions, outNormals, outTriangles);
                var src = outSources[anchor];
                var uv5 = outUv5[anchor];
                uv5.w = BowRingFlag;
                for (int k = first; k < outPositions.Count; k++)
                {
                    if (hasTangents) outTangents.Add(outTangents[anchor]);
                    if (hasUv0) outUv0.Add(outUv0[anchor]);
                    outUv3.Add(outUv3[anchor]);
                    outUv4.Add(outUv4[anchor]);
                    outUv5.Add(uv5);
                    outWeights.Add(outWeights[anchor]);
                    outSources.Add(new RingVertexSource(src.SrcA, src.SrcB, src.T, true));
                }
            }
        }

        // Thigh strap: a second clipped band (leather or gold), above the stocking band when they would meet.
        var strap = PartStrap(parts);
        float span = Mathf.Max(1e-5f, metrics.Span);
        float strapH = strap == StockingStrap.Gold ? StrapGoldHeight : StrapLeatherHeight;
        float strapHi = StrapTop / span, strapLo = strapHi - strapH / span;
        if (strap != StockingStrap.None)
        {
            if (strapHi > bandMin && strapLo < bandMax)
            {
                strapHi = bandMax + (StrapClearance + strapH) / span; // over-knee socks: the strap goes above their band
                strapLo = strapHi - strapH / span;
            }
            ClipBand(strapLo, strapHi, strap == StockingStrap.Gold ? MetalRingFlag : StrapRingFlag,
                strap == StockingStrap.Gold ? StrapGoldThickness : StrapLeatherThickness, 2);
        }

        void Commit(PartMesh pm, float flag, bool fromSkin)
        {
            int baseIdx = outPositions.Count;
            for (int k = 0; k < pm.Pos.Count; k++)
            {
                int a = pm.Anchor[k];
                outPositions.Add(pm.Pos[k]);
                outNormals.Add(pm.Nrm[k]);
                if (fromSkin)
                {
                    if (!usedSourceMask[a]) { usedSourceMask[a] = true; usedSourceIndices.Add(a); }
                    if (hasTangents) outTangents.Add(srcTangents[a]);
                    if (hasUv0) outUv0.Add(srcUv0[a]);
                    Vector4 uv3 = srcUv3[a];
                    uv3.x = 3f;
                    outUv3.Add(uv3);
                    outUv4.Add(srcUv4[a]);
                    Vector4 uv5 = srcUv5[a];
                    uv5.w = flag;
                    outUv5.Add(uv5);
                    outWeights.Add(NormalizeBoneWeight(srcWeights[a]));
                    outSources.Add(new RingVertexSource(a, a, 0f, true));
                }
                else
                {
                    if (hasTangents) outTangents.Add(outTangents[a]);
                    if (hasUv0) outUv0.Add(outUv0[a]);
                    outUv3.Add(outUv3[a]);
                    outUv4.Add(outUv4[a]);
                    Vector4 uv5 = outUv5[a];
                    uv5.w = flag;
                    outUv5.Add(uv5);
                    outWeights.Add(outWeights[a]);
                    var src = outSources[a];
                    outSources.Add(new RingVertexSource(src.SrcA, src.SrcB, src.T, true));
                }
            }
            foreach (int t in pm.Tris) outTriangles.Add(baseIdx + t);
        }

        var trim = PartTrim(parts);
        {
            Vector3 fwd = metrics.Forward.sqrMagnitude > 1e-6f ? metrics.Forward.normalized : Vector3.forward;
            var ringVerts = new List<int>(outerVertMap.Values);
            foreach (float sideSign in new[] { -1f, 1f })
            {
                if (side != 0 && (sideSign < 0f) != (side == 1)) continue;
                bool OnLeg(int vi) => Mathf.Sign(outPositions[vi].x) == sideSign;
                var top = ringVerts.FindAll(vi => OnLeg(vi) && Mathf.Approximately(outUv5[vi].w, 1f) && outUv3[vi].w >= bandMax - StockingClipPlaneEpsilon);
                var bottom = ringVerts.FindAll(vi => OnLeg(vi) && Mathf.Approximately(outUv5[vi].w, 1f) && outUv3[vi].w <= bandMin + StockingClipPlaneEpsilon);
                Vector3 frontOuter = (fwd * BowFrontWeight + Vector3.right * (sideSign * BowSideWeight)).normalized;
                Vector3 outer = Vector3.right * sideSign;
                var pm = new PartMesh();
                if (trim == StockingTrim.Ruffle) AppendRuffle(pm, OrderedEdge(top, outPositions, metrics, sideSign, bandMax), outPositions, metrics, sideSign, bandMax);
                else if (trim == StockingTrim.Fur) AppendFur(pm, OrderedEdge(top, outPositions, metrics, sideSign, bandMax), outPositions, metrics, sideSign, bandMax);
                else if (trim == StockingTrim.BatWings && top.Count > 0) AppendBatWings(pm, BestFacing(top, outNormals, outer), outPositions, outNormals, metrics);
                if (pm.Pos.Count > 0) Commit(pm, TrimRingFlag, false);
                var metal = new PartMesh();
                if (PartBell(parts) && bottom.Count > 0) AppendBell(metal, BestFacing(bottom, outNormals, frontOuter), outPositions, outNormals, metrics);
                if (strap == StockingStrap.Leather)
                {
                    var strapTop = ringVerts.FindAll(vi => OnLeg(vi) && Mathf.Approximately(outUv5[vi].w, StrapRingFlag) && outUv3[vi].w >= strapHi - StockingClipPlaneEpsilon);
                    if (strapTop.Count > 0) AppendBuckle(metal, BestFacing(strapTop, outNormals, outer), outPositions, outNormals, metrics, strapH);
                }
                if (metal.Pos.Count > 0) Commit(metal, MetalRingFlag, false);
            }
        }

        var ringMesh = new Mesh
        {
            name = $"StockingBandRing_{(female ? "F" : "M")}_{topMm}_{band}_p{parts}",
            indexFormat = outPositions.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16,
        };
        ringMesh.SetVertices(outPositions);
        ringMesh.SetNormals(outNormals);
        if (hasTangents) ringMesh.SetTangents(outTangents);
        if (hasUv0) ringMesh.SetUVs(0, outUv0);
        ringMesh.SetUVs(3, outUv3);
        ringMesh.SetUVs(4, outUv4);
        ringMesh.SetUVs(5, outUv5);
        ringMesh.boneWeights = outWeights.ToArray();
        ringMesh.bindposes = srcBindposes;
        ringMesh.SetTriangles(outTriangles, 0, true);

        int shapeCount = srcMesh.blendShapeCount;
        if (shapeCount > 0 && usedSourceIndices.Count > 0)
        {
            var dv = new Vector3[srcCount];
            var dn = new Vector3[srcCount];
            var dt = new Vector3[srcCount];
            int ringCount = outPositions.Count;
            var ringDv = new Vector3[ringCount];
            var ringDn = new Vector3[ringCount];
            var ringDt = new Vector3[ringCount];

            for (int s = 0; s < shapeCount; s++)
            {
                int frameCount = srcMesh.GetBlendShapeFrameCount(s);
                if (frameCount <= 0) continue;

                bool anyNonZero = false;
                for (int f = 0; f < frameCount; f++)
                {
                    srcMesh.GetBlendShapeFrameVertices(s, f, dv, dn, dt);
                    for (int u = 0; u < usedSourceIndices.Count; u++)
                    {
                        int vi = usedSourceIndices[u];
                        if (dv[vi].sqrMagnitude > StockingBlendDeltaEpsSq
                            || dn[vi].sqrMagnitude > StockingBlendDeltaEpsSq
                            || dt[vi].sqrMagnitude > StockingBlendDeltaEpsSq)
                        {
                            anyNonZero = true;
                            break;
                        }
                    }
                    if (anyNonZero) break;
                }
                if (!anyNonZero) continue;

                string shapeName = srcMesh.GetBlendShapeName(s);
                for (int f = 0; f < frameCount; f++)
                {
                    if (frameCount > 1)
                        srcMesh.GetBlendShapeFrameVertices(s, f, dv, dn, dt);
                    float frameWeight = srcMesh.GetBlendShapeFrameWeight(s, f);
                    for (int k = 0; k < ringCount; k++)
                    {
                        var src = outSources[k];
                        if (src.SrcA == src.SrcB)
                        {
                            ringDv[k] = dv[src.SrcA];
                            ringDn[k] = src.IsLip ? Vector3.zero : dn[src.SrcA];
                            ringDt[k] = dt[src.SrcA];
                        }
                        else
                        {
                            ringDv[k] = Vector3.Lerp(dv[src.SrcA], dv[src.SrcB], src.T);
                            ringDn[k] = src.IsLip ? Vector3.zero : Vector3.Lerp(dn[src.SrcA], dn[src.SrcB], src.T);
                            ringDt[k] = Vector3.Lerp(dt[src.SrcA], dt[src.SrcB], src.T);
                        }
                    }
                    ringMesh.AddBlendShapeFrame(shapeName, frameWeight, ringDv, ringDn, ringDt);
                }
            }
        }

        ringMesh.RecalculateBounds();
        return ringMesh;
    }

    // Ribbon bow (two puffed loops, a knot, two notched tails) centred on p, lying on a surface with normal n,
    // bent round a thigh-sized cylinder. Closed pillows: front sheets puff out, back sheets sit on the band.
    static void AppendBowGeometry(Vector3 p, Vector3 n, Vector3 up, List<Vector3> pos, List<Vector3> nrm, List<int> tris)
    {
        Vector3 nz = n.normalized;
        Vector3 uy = Vector3.ProjectOnPlane(up, nz).normalized;
        Vector3 tx = Vector3.Cross(uy, nz);
        Vector3 W(float x, float y, float z) => p + tx * x + uy * y + nz * (z - x * x / (2f * BowWrapRadius));

        void Sheet(int cols, int rows, Func<int, int, Vector3> at, bool back)
        {
            int start = pos.Count;
            for (int i = 0; i <= cols; i++)
                for (int j = 0; j <= rows; j++)
                {
                    pos.Add(at(i, j));
                    nrm.Add(Vector3.zero);
                }
            for (int i = 0; i < cols; i++)
                for (int j = 0; j < rows; j++)
                {
                    int a = start + i * (rows + 1) + j, b = a + rows + 1, c = b + 1, d = a + 1;
                    Vector3 fn = Vector3.Cross(pos[b] - pos[a], pos[d] - pos[a]);
                    if ((Vector3.Dot(fn, nz) >= 0f) == back) { (b, d) = (d, b); fn = -fn; }
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(d);
                    nrm[a] += fn; nrm[b] += fn; nrm[c] += fn; nrm[d] += fn;
                }
            for (int k = start; k < pos.Count; k++)
                nrm[k] = nrm[k].sqrMagnitude > 1e-20f ? nrm[k] / Mathf.Sqrt(nrm[k].sqrMagnitude) : (back ? -nz : nz); // not .normalized: zero under 1e-5, and the outline pass turns a zero normal into NaN spikes
        }

        // Loops: pinched at the knot, widest past the middle, blunt tip; puff 0 on the outline so both sheets meet.
        foreach (float k in new[] { -1f, 1f })
        {
            Vector3 Loop(int i, int j, bool front)
            {
                float s = (float)i / BowLoopSegments;
                float v = 2f * j / BowLoopRows - 1f;
                float e = (s - BowLoopPinch) / BowLoopPinch;
                float h = BowLoopHalfHeight * Mathf.Sqrt(Mathf.Max(0f, 1f - e * e));
                float x = k * (BowKnotHalfWidth + s * BowLoopLength);
                float y = v * h + BowLoopLift * s;
                float z = BowBackOffset + (front ? BowLoopBulge * (1f - v * v) * Mathf.Sqrt(Mathf.Sin(Mathf.PI * s)) : 0f);
                return W(x, y, z);
            }
            Sheet(BowLoopSegments, BowLoopRows, (i, j) => Loop(i, j, true), false);
            Sheet(BowLoopSegments, BowLoopRows, (i, j) => Loop(i, j, false), true);
        }

        Vector3 Knot(int i, int j, bool front)
        {
            float a = 2f * i / BowKnotSegments - 1f, b = 2f * j / BowKnotSegments - 1f;
            float z = BowBackOffset + (front ? BowRibbonThickness + BowKnotBulge * (1f - a * a) * (1f - b * b) : 0f);
            return W(a * BowKnotHalfWidth, b * BowKnotHalfHeight, z);
        }
        Sheet(BowKnotSegments, BowKnotSegments, (i, j) => Knot(i, j, true), false);
        Sheet(BowKnotSegments, BowKnotSegments, (i, j) => Knot(i, j, false), true);

        float spread = BowTailSpreadDeg * Mathf.Deg2Rad;
        foreach (float k in new[] { -1f, 1f })
        {
            var d = new Vector2(k * Mathf.Sin(spread), -Mathf.Cos(spread));
            var across = new Vector2(-d.y, d.x);
            Vector3 Tail(int i, int j, bool front)
            {
                float s = (float)i / BowTailSegments;
                float v = j - 1f; // three columns: -1, 0, 1
                float along = s * BowTailLength - (i == BowTailSegments && j == 1 ? BowTailNotch : 0f);
                Vector2 c = d * along + across * (v * 0.5f * BowTailWidth) - new Vector2(0f, 0.5f * BowKnotHalfHeight);
                float z = BowBackOffset + BowTailLiftNearKnot * (1f - s) + (front ? BowRibbonThickness : 0f);
                return W(c.x, c.y, z);
            }
            Sheet(BowTailSegments, 2, (i, j) => Tail(i, j, true), false);
            Sheet(BowTailSegments, 2, (i, j) => Tail(i, j, false), true);
        }
    }

    static void ClipPolygonAgainstPlane(
        List<RingClipVert> input,
        List<RingClipVert> output,
        List<Vector4> srcUv3,
        float planeVal,
        bool keepGreaterOrEqual,
        byte planeTag)
    {
        output.Clear();
        int n = input.Count;
        if (n < 3) return;

        bool prevIn = keepGreaterOrEqual ? input[n - 1].LegPos >= planeVal : input[n - 1].LegPos <= planeVal;
        RingClipVert prev = input[n - 1];
        for (int i = 0; i < n; i++)
        {
            RingClipVert curr = input[i];
            bool currIn = keepGreaterOrEqual ? curr.LegPos >= planeVal : curr.LegPos <= planeVal;
            if (prevIn != currIn)
            {
                RingClipVert cut = IntersectEdgeWithPlane(prev, curr, srcUv3, planeVal, planeTag);
                AppendUniqueClipVert(output, cut);
            }
            if (currIn)
                AppendUniqueClipVert(output, curr);
            prev = curr;
            prevIn = currIn;
        }
        if (output.Count > 1 && SameClipVert(output[0], output[output.Count - 1]))
            output.RemoveAt(output.Count - 1);
    }

    static RingClipVert IntersectEdgeWithPlane(
        RingClipVert prev,
        RingClipVert curr,
        List<Vector4> srcUv3,
        float planeVal,
        byte planeTag)
    {
        int edgeA, edgeB;
        if (prev.SrcA == prev.SrcB && curr.SrcA == curr.SrcB)
        {
            edgeA = prev.SrcA;
            edgeB = curr.SrcA;
        }
        else if (prev.SrcA == prev.SrcB)
        {
            edgeA = prev.SrcA;
            edgeB = curr.SrcA == edgeA ? curr.SrcB : curr.SrcA;
        }
        else if (curr.SrcA == curr.SrcB)
        {
            edgeA = prev.SrcA == curr.SrcA ? prev.SrcB : prev.SrcA;
            edgeB = curr.SrcA;
        }
        else
        {
            edgeA = prev.SrcA;
            edgeB = curr.SrcB;
        }

        if (edgeA > edgeB)
            (edgeA, edgeB) = (edgeB, edgeA);

        float lA = srcUv3[edgeA].w;
        float lB = srcUv3[edgeB].w;
        float denom = lB - lA;
        float t = Mathf.Abs(denom) > 1e-12f ? Mathf.Clamp01((planeVal - lA) / denom) : 0.5f;
        if (t <= StockingEdgeSnapEpsilon)
            return new RingClipVert(edgeA, edgeA, 0f, lA, 0);
        if (t >= 1f - StockingEdgeSnapEpsilon)
            return new RingClipVert(edgeB, edgeB, 0f, lB, 0);
        return new RingClipVert(edgeA, edgeB, t, planeVal, planeTag);
    }

    static bool SameClipVert(RingClipVert a, RingClipVert b) =>
        a.SrcA == b.SrcA && a.SrcB == b.SrcB && a.PlaneTag == b.PlaneTag;

    static void AppendUniqueClipVert(List<RingClipVert> list, RingClipVert v)
    {
        if (list.Count == 0 || !SameClipVert(list[list.Count - 1], v))
            list.Add(v);
    }

    static BoneWeight NormalizeBoneWeight(BoneWeight bw)
    {
        float sum = bw.weight0 + bw.weight1 + bw.weight2 + bw.weight3;
        if (sum <= 1e-6f) return bw;
        float inv = 1f / sum;
        bw.weight0 *= inv;
        bw.weight1 *= inv;
        bw.weight2 *= inv;
        bw.weight3 *= inv;
        return bw;
    }

    static void AccumulateBoneWeight(Span<int> indices, Span<float> weights, ref int count, int boneIndex, float weight)
    {
        if (weight <= 0f) return;
        for (int i = 0; i < count; i++)
        {
            if (indices[i] == boneIndex)
            {
                weights[i] += weight;
                return;
            }
        }
        indices[count] = boneIndex;
        weights[count] = weight;
        count++;
    }

    static BoneWeight LerpBoneWeight(BoneWeight a, BoneWeight b, float t)
    {
        if (t <= 0f) return NormalizeBoneWeight(a);
        if (t >= 1f) return NormalizeBoneWeight(b);

        Span<int> indices = stackalloc int[8];
        Span<float> weights = stackalloc float[8];
        int count = 0;

        float wa = 1f - t;
        AccumulateBoneWeight(indices, weights, ref count, a.boneIndex0, a.weight0 * wa);
        AccumulateBoneWeight(indices, weights, ref count, a.boneIndex1, a.weight1 * wa);
        AccumulateBoneWeight(indices, weights, ref count, a.boneIndex2, a.weight2 * wa);
        AccumulateBoneWeight(indices, weights, ref count, a.boneIndex3, a.weight3 * wa);
        AccumulateBoneWeight(indices, weights, ref count, b.boneIndex0, b.weight0 * t);
        AccumulateBoneWeight(indices, weights, ref count, b.boneIndex1, b.weight1 * t);
        AccumulateBoneWeight(indices, weights, ref count, b.boneIndex2, b.weight2 * t);
        AccumulateBoneWeight(indices, weights, ref count, b.boneIndex3, b.weight3 * t);

        // Sort descending by weight so the 4 largest influences sit first.
        for (int i = 0; i < count - 1; i++)
        {
            int best = i;
            for (int j = i + 1; j < count; j++)
                if (weights[j] > weights[best]) best = j;
            if (best != i)
            {
                (indices[i], indices[best]) = (indices[best], indices[i]);
                (weights[i], weights[best]) = (weights[best], weights[i]);
            }
        }

        int keep = count < 4 ? count : 4;
        float sum = 0f;
        for (int i = 0; i < keep; i++) sum += weights[i];
        if (sum <= 1e-6f) return NormalizeBoneWeight(a);

        float inv = 1f / sum;
        var result = new BoneWeight();
        if (keep > 0) { result.boneIndex0 = indices[0]; result.weight0 = weights[0] * inv; }
        if (keep > 1) { result.boneIndex1 = indices[1]; result.weight1 = weights[1] * inv; }
        if (keep > 2) { result.boneIndex2 = indices[2]; result.weight2 = weights[2] * inv; }
        if (keep > 3) { result.boneIndex3 = indices[3]; result.weight3 = weights[3] * inv; }
        return result;
    }

    public void UpdateStockingDent()
    {
        if (!stockingOn) return;
        float t = thighsThickIndex >= 0 && skinnedRenderer != null
            ? skinnedRenderer.GetBlendShapeWeight(thighsThickIndex) / StockingBlendShapeFull : 0f;
        float w = weightHeavyIndex >= 0 && skinnedRenderer != null
            ? skinnedRenderer.GetBlendShapeWeight(weightHeavyIndex) / StockingBlendShapeFull : 0f;
        float thickness = Mathf.Clamp01(Mathf.Max(t, w));
        float dent = StockingDentBase * (1f + StockingDentThick * thickness);
        if (Mathf.Abs(dent - lastStockingDent) <= 1e-7f) return;
        lastStockingDent = dent;
        for (int i = 0; i < skinMaterials.Count; i++)
        {
            var mat = skinMaterials[i];
            if (mat != null) mat.SetFloat(StockingDentId, dent);
        }
    }

    public void UpdateStockingDrive()
    {
        if (!stockingOn || legAngles == null || !legAngles.Valid) return;
        float refDenom = 1f - Mathf.Cos(StockingDriveRefDeg * Mathf.Deg2Rad);
        Vector4 DriveFor(int side)
        {
            float knee = Mathf.Max(0f, legAngles.KneeFlex(side));
            float hip = Mathf.Max(0f, legAngles.ThighFlex(side)); // backward hip counts 0
            float ankle = Mathf.Max(0f, legAngles.AnkleFlex(side)); // toes-up counts 0
            return new Vector4(
                Mathf.Clamp((1f - Mathf.Cos(knee * Mathf.Deg2Rad)) / refDenom, 0f, StockingDriveMax),
                Mathf.Clamp((1f - Mathf.Cos(hip * Mathf.Deg2Rad)) / refDenom, 0f, StockingDriveMax),
                Mathf.Clamp((1f - Mathf.Cos(ankle * Mathf.Deg2Rad)) / refDenom, 0f, StockingDriveMax),
                0f);
        }
        Vector4 driveL = DriveFor(0);
        Vector4 driveR = DriveFor(1);
        // Sent only when changed (exactly); ApplyStocking and a new skin material send it again.
        if (driveSent && driveL.Equals(lastDriveL) && driveR.Equals(lastDriveR) && skinMaterials.Count == driveSentMaterials) return;
        driveSent = true;
        (lastDriveL, lastDriveR, driveSentMaterials) = (driveL, driveR, skinMaterials.Count);
        for (int i = 0; i < skinMaterials.Count; i++)
        {
            var mat = skinMaterials[i];
            if (mat == null) continue;
            mat.SetVector(StockingDriveLId, driveL);
            mat.SetVector(StockingDriveRId, driveR);
        }
    }

    void LateUpdate()
    {
        if (Creature) return; // the goblin model has none of it (HumanBody.Creature)
        UpdateFace();
        SyncBeardShapes();
        if (!stockingOn) return;
        UpdateStockingDent();
        UpdateStockingDrive();
        SyncStockingRingBlendShapes();
    }

    public SkinnedMeshRenderer HairRenderer => hairRenderer;
    public string HairStyle => hairStyle;
    public IReadOnlyList<string> Accessories => readonlyAccessories ??= accessories.AsReadOnly();

    // VRoid hair (pelo_<style>_<m|f>.fbx, 100% on Head), rebound to this body's bones by name; null or empty: none.
    public void SetHair(string style)
    {
        if (Creature) return; // the goblin model has none of it (HumanBody.Creature)
        if (style == null) style = string.Empty;
        if (style == hairStyle) return;
        hairStyle = style;
        DestroyAttachment(hairRenderer, hairMaterials);
        hairRenderer = null;
        DestroyExtraBoneRoots(hairBoneRoots);
        if (style.Length > 0) hairRenderer = CreateHair(style);
        if (hairRenderer != null) ApplyHairTone(requestedHairTone); // two-tone hair asked for before this hair existed
        SetAccessories(requestedAccessories);
    }

    // VRoid head accessories (adornos/adorno_<id>_<m|f>.fbx), bound to the body and to the worn hair's spring bones of their own style, never tinted with the hair colour.
    public void SetAccessories(IReadOnlyList<string> ids)
    {
        if (Creature) return; // the goblin model has none of it (HumanBody.Creature)
        if (!ReferenceEquals(ids, requestedAccessories))
        {
            requestedAccessories.Clear();
            if (ids != null) requestedAccessories.AddRange(ids);
        }
        pendingAccessories.Clear();
        if (hairRenderer != null) // seated on the hair: over a bare scalp (no hair, or its model missing) they float
        {
            for (int i = 0; i < requestedAccessories.Count; i++)
            {
                string id = requestedAccessories[i];
                if (string.IsNullOrEmpty(id) || HeadAccessories.Find(id) == null) continue;
                if (pendingAccessories.Contains(id) || !HeadAccessories.Fits(id, hairStyle)) continue;
                pendingAccessories.Add(id);
            }
        }
        if (ListsEqual(pendingAccessories, accessories) && accessoriesHair == hairStyle) return;
        accessoriesHair = hairStyle;

        for (int i = 0; i < accessoryRenderers.Count; i++)
            DestroyAttachment(accessoryRenderers[i], null);
        accessoryRenderers.Clear();
        DestroyExtraBoneRoots(accessoryBoneRoots);

        accessories.Clear();
        for (int i = 0; i < pendingAccessories.Count; i++)
        {
            string id = pendingAccessories[i];
            accessories.Add(id);
            var smr = CreateAccessory(id);
            if (smr != null) accessoryRenderers.Add(smr);
        }
    }

    SkinnedMeshRenderer CreateHair(string style)
    {
        string path = string.Format(HairPathFormat, style, Female ? "f" : "m");
        var smr = InstantiateAndRebind(path, "hair", hairBoneRoots);
        if (smr == null) return null;
        AssignCutoutToonMaterials(smr, string.Format(HairTexturePathFormat, style), hairTint, hairMaterials);
        // angel ring on Medium and High, not on accessories; hairs with braids carry vertex colours, red 0 on the braids (no ring)
        float shineMask = smr.sharedMesh != null && smr.sharedMesh.HasVertexAttribute(VertexAttribute.Color) ? 1f : 0f;
        foreach (var mat in smr.sharedMaterials)
        {
            mat.SetFloat(HairShineId, 1f);
            mat.SetFloat(ShineMaskId, shineMask);
            mat.SetFloat(ShineStrengthId, hairShine);
        }
        AttachHairSpring(smr, style);
        ApplyHairZoneScales(smr);
        SyncHairBust(smr);
        return smr;
    }

    SkinnedMeshRenderer CreateAccessory(string id)
    {
        // a headband has a copy seated on each hairstyle (adorno_<id>_<style>_<m|f>); the plain one fits its source style
        string path = string.Format(AccessoryPathFormat, id + "_" + hairStyle, Female ? "f" : "m");
        if (hairStyle.Length == 0 || Resources.Load<GameObject>(path) == null)
            path = string.Format(AccessoryPathFormat, id, Female ? "f" : "m");
        var smr = InstantiateAndRebind(path, "accessory", accessoryBoneRoots, hairRenderer);
        if (smr == null) return null;
        AssignCutoutToonMaterials(smr, string.Format(AccessoryTexturePathFormat, id), Color.white, null);
        return smr;
    }

    SkinnedMeshRenderer InstantiateAndRebind(string path, string kindLabel, List<Transform> extraBoneRoots, SkinnedMeshRenderer followRenderer = null)
    {
        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning($"HumanBody: {kindLabel} model not found at '{path}'.");
            return null;
        }
        var instance = Instantiate(prefab, transform);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        var smr = instance.GetComponentInChildren<SkinnedMeshRenderer>();
        if (smr == null)
        {
            DestroyHairInstance(instance);
            Debug.LogWarning($"HumanBody: no SkinnedMeshRenderer in '{path}'.");
            return null;
        }

        var followMap = followRenderer != null ? BuildHairFollowMap(smr, followRenderer) : null;
        var src = smr.bones;
        var mapped = new Transform[src.Length];
        for (int i = 0; i < src.Length; i++)
        {
            var bone = src[i];
            if (bone == null) continue;
            var targetBone = Bone(bone.name);
            if (targetBone == null && followMap != null)
                followMap.TryGetValue(bone.name, out targetBone);
            if (targetBone != null)
            {
                mapped[i] = targetBone;
            }
            else
            {
                var parentBodyBone = bone.parent != null ? Bone(bone.parent.name) : null;
                if (parentBodyBone != null)
                {
                    bone.SetParent(parentBodyBone, false);
                    if (!extraBoneRoots.Contains(bone))
                        extraBoneRoots.Add(bone);
                }
                mapped[i] = bone;
            }
        }
        smr.bones = mapped;
        smr.rootBone = (smr.rootBone != null ? Bone(smr.rootBone.name) : null) ?? Bone("Head");

        // Same pose relative to this root as in the prefab (both FBX come out of the same export).
        var rt = smr.transform;
        Vector3 relPos = instance.transform.InverseTransformPoint(rt.position);
        Quaternion relRot = Quaternion.Inverse(instance.transform.rotation) * rt.rotation;
        Vector3 relScale = rt.localScale;
        rt.SetParent(transform, false);
        rt.localPosition = relPos;
        rt.localRotation = relRot;
        rt.localScale = relScale;
        DestroyHairInstance(instance);
        return smr;
    }

    Dictionary<string, Transform> BuildHairFollowMap(SkinnedMeshRenderer acc, SkinnedMeshRenderer hair)
    {
        if (acc.sharedMesh == null || hair.sharedMesh == null) return null;
        var hairBones = hair.bones;
        var hairBind = hair.sharedMesh.bindposes;
        var hairByName = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < hairBones.Length && i < hairBind.Length; i++)
        {
            if (hairBones[i] != null && !hairByName.ContainsKey(hairBones[i].name))
                hairByName[hairBones[i].name] = i;
        }

        var accBones = acc.bones;
        var accBind = acc.sharedMesh.bindposes;
        var map = new Dictionary<string, Transform>(StringComparer.Ordinal);
        for (int i = 0; i < accBones.Length; i++)
        {
            var bone = accBones[i];
            if (bone == null || Bone(bone.name) != null) continue;
            if (i >= accBind.Length || !hairByName.TryGetValue(bone.name, out int hi)) return null;
            if (!BindposesMatch(accBind[i], hairBind[hi])) return null;
            map[bone.name] = hairBones[hi];
        }
        return map;
    }

    static bool BindposesMatch(Matrix4x4 a, Matrix4x4 b)
    {
        for (int i = 0; i < 16; i++)
        {
            if (Mathf.Abs(a[i] - b[i]) > BindposeMatchTolerance)
                return false;
        }
        return true;
    }

    void AssignCutoutToonMaterials(SkinnedMeshRenderer smr, string textureFolder, Color tint, List<Material> tintList)
    {
        var shader = ToonShader();
        var textures = FolderTextures(textureFolder);
        var mats = smr.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            string matName = mats[i] != null ? mats[i].name : "HAIR";
            var mat = new Material(shader) { name = $"{matName}_Toon" };
            mat.SetShaderPassEnabled(OutlinePass, false);
            // Blender names each texture after the first material that uses it.
            // shortcut: a material sharing another's texture takes the first one; match by UV image if a style shows the wrong strands.
            Texture tex = textures.Length > 0 ? textures[0] : null;
            foreach (var t in textures)
                if (string.Equals(t.name, matName, StringComparison.OrdinalIgnoreCase)) tex = t;
            if (tex != null) mat.SetTexture(BaseMapId, tex);
            ConfigureMaterialPass(mat, "HAIR");
            mat.SetFloat(CullId, (float)CullMode.Off); // VRoid hair cards are single faces drawn from both sides
            mat.SetColor(TintId, tint);
            ownedMaterials.Add(mat);
            if (tintList != null) tintList.Add(mat);
            mats[i] = mat;
        }
        smr.sharedMaterials = mats;
        SetOffscreenSkinning(smr);
    }

    static Shader ToonShader()
    {
        if (sharedToonShader == null) sharedToonShader = Resources.Load<Shader>(ShaderResourcePath) ?? Shader.Find(ShaderName);
        return sharedToonShader;
    }

    static Texture2D[] FolderTextures(string folder)
    {
        if (!SharedFolderTextures.TryGetValue(folder, out var textures) || Array.Exists(textures, t => t == null)) // destroyed with a previous play session
            SharedFolderTextures[folder] = textures = Resources.LoadAll<Texture2D>(folder);
        return textures;
    }

    void DestroyAttachment(SkinnedMeshRenderer smr, List<Material> tintList)
    {
        if (smr == null) return;
        foreach (var mat in smr.sharedMaterials)
        {
            if (mat == null) continue;
            if (tintList != null) tintList.Remove(mat);
            ownedMaterials.Remove(mat);
            DestroyHairInstance(mat);
        }
        DestroyHairInstance(smr.gameObject);
    }

    static void DestroyExtraBoneRoots(List<Transform> boneRoots)
    {
        for (int i = 0; i < boneRoots.Count; i++)
        {
            if (boneRoots[i] == null) continue;
            boneRoots[i].SetParent(null, false); // Destroy waits for the frame's end: a new hair's FindHairRoot must not bind it
            DestroyHairInstance(boneRoots[i].gameObject);
        }
        boneRoots.Clear();
    }

    static bool ListsEqual(List<string> a, List<string> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
        }
        return true;
    }

    // The hair rests on the bust as it stands now, not inside it (author, 2026-11-28: long locks went through a big bust and
    // the uniform over it). Called when the bust or the hair changes.
    // shortcut: Unsettle also drops the drape HeavyArmour laid on its plates at Equip; equip after the last Apply (Build does).
    void SyncHairBust(SkinnedMeshRenderer smr)
    {
        var spring = smr != null ? smr.GetComponent<HairSpring>() : null;
        if (spring == null || Jiggle == null) return;
        spring.Unsettle();
        spring.SetBustColliders(Jiggle.BustSpheres(HairSpring.BustMargin));
        spring.Settle(HairSpring.BustSettleSteps, HairSpring.BustSettleDt);
    }

    void ApplyHairZoneScales(SkinnedMeshRenderer smr)
    {
        if (smr == null) return;
        var spring = smr.GetComponent<HairSpring>();
        if (spring != null)
            spring.SetZoneScales(hairBangsScale, hairSidesScale, hairBackScale, hairLocksScale, hairSideLean, hairBangsLean);
    }

    void AttachHairSpring(SkinnedMeshRenderer smr, string style)
    {
        if (hairBoneRoots.Count == 0) return;
        string springPath = string.Format(HairSpringPathFormat, style, Female ? "f" : "m");
        if (!SharedSpringConfigs.TryGetValue(springPath, out var config)) // HairSpring copies the groups: one parse serves every body
        {
            var jsonAsset = Resources.Load<TextAsset>(springPath);
            config = jsonAsset == null || string.IsNullOrEmpty(jsonAsset.text) ? null : JsonUtility.FromJson<HairSpringConfig>(jsonAsset.text);
            SharedSpringConfigs[springPath] = config;
        }
        if (config == null || config.groups == null || config.groups.Length == 0) return;

        var head = Bone("Head");
        var foundRoots = new List<Transform>();
        for (int g = 0; g < config.groups.Length; g++)
        {
            var group = config.groups[g];
            if (group == null || group.roots == null) continue;
            for (int r = 0; r < group.roots.Length; r++)
            {
                var root = FindHairRoot(group.roots[r], head);
                if (root != null && !foundRoots.Contains(root))
                    foundRoots.Add(root);
            }
        }
        if (foundRoots.Count == 0) return;

        float fitScale = config.scale > 0f ? config.scale : 1f;
        var spring = smr.gameObject.AddComponent<HairSpring>();
        spring.Init(
            config.groups,
            fitScale,
            foundRoots,
            transform,
            head,
            Bone("Neck"),
            Bone("UpperChest"),
            Bone("Spine"),
            Bone("LeftUpperArm"),
            Bone("RightUpperArm"),
            Bone("LeftLowerArm"),
            Bone("RightLowerArm"));
    }

    Transform FindHairRoot(string rootName, Transform head)
    {
        if (string.IsNullOrEmpty(rootName)) return null;
        for (int i = 0; i < hairBoneRoots.Count; i++)
        {
            var root = hairBoneRoots[i];
            if (root != null && string.Equals(root.name, rootName, StringComparison.Ordinal))
                return root;
        }
        return head != null ? FindChildRecursive(head, rootName) : null;
    }

    static Transform FindChildRecursive(Transform parent, string targetName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (string.Equals(child.name, targetName, StringComparison.Ordinal))
                return child;
            var found = FindChildRecursive(child, targetName);
            if (found != null) return found;
        }
        return null;
    }

    static void DestroyHairInstance(UnityEngine.Object go)
    {
        if (Application.isPlaying) Destroy(go);
        else DestroyImmediate(go);
    }

    static readonly string[] ArmTokens = { "UpperArm", "LowerArm", "Hand", "Thumb", "Index", "Middle", "Ring", "Little" };
    static readonly string[] LegTokens = { "UpperLeg", "LowerLeg", "Foot", "Toes", "Thigh" };
    static readonly string[] TorsoTokens = { "Hips", "Spine", "Chest", "Bust", "Shoulder", "Glute", "Belly" };

    static Mesh GetOrCreatePaintedMesh(bool female, SkinnedMeshRenderer renderer)
    {
        if (SharedPaintedMeshes.TryGetValue(female, out var cached) && cached != null
            && SharedLegMetrics.ContainsKey(female) && SharedMarkZones.ContainsKey(female) && SharedArmMetrics.ContainsKey(female))
            return cached;

        var srcMesh = renderer.sharedMesh;
        if (srcMesh == null) return null;

        Mesh copy = Instantiate(srcMesh);
        copy.name = srcMesh.name;

        var boneTrs = renderer.bones;
        var bindposes = copy.bindposes;
        var boneIndexByName = new Dictionary<string, int>(StringComparer.Ordinal);
        var boneNames = new string[boneTrs.Length];
        for (int i = 0; i < boneTrs.Length; i++)
        {
            string bName = boneTrs[i] != null ? boneTrs[i].name : string.Empty;
            boneNames[i] = bName;
            if (!string.IsNullOrEmpty(bName) && !boneIndexByName.ContainsKey(bName))
                boneIndexByName[bName] = i;
        }

        Vector3? TryBoneMeshPos(string boneName)
        {
            if (boneIndexByName.TryGetValue(boneName, out int idx) && idx >= 0 && idx < bindposes.Length)
                return bindposes[idx].inverse.MultiplyPoint3x4(Vector3.zero);
            return null;
        }

        Vector3 BoneMeshPos(string boneName) => TryBoneMeshPos(boneName) ?? Vector3.zero;

        Vector3 hipsPos = BoneMeshPos("Hips");
        Vector3 headPos = BoneMeshPos("Head");
        Vector3 neckPos = BoneMeshPos("Neck");
        Vector3 leftUpperArm = BoneMeshPos("LeftUpperArm");
        Vector3 leftHand = BoneMeshPos("LeftHand");
        Vector3 rightUpperArm = BoneMeshPos("RightUpperArm");
        Vector3 rightHand = BoneMeshPos("RightHand");
        Vector3 leftUpperLeg = BoneMeshPos("LeftUpperLeg");
        Vector3 rightUpperLeg = BoneMeshPos("RightUpperLeg");
        Vector3 leftLowerLeg = BoneMeshPos("LeftLowerLeg");
        Vector3 rightLowerLeg = BoneMeshPos("RightLowerLeg");

        Vector3 up = (headPos - hipsPos).normalized;
        if (up.sqrMagnitude < 1e-6f) up = Vector3.up;

        var vertices = copy.vertices;
        var weights = copy.boneWeights;
        int vCount = vertices.Length;

        float floor = float.PositiveInfinity;
        for (int i = 0; i < vCount; i++)
        {
            float d = Vector3.Dot(vertices[i], up);
            if (d < floor) floor = d;
        }
        if (float.IsPositiveInfinity(floor)) floor = 0f;

        float hipsUp = Vector3.Dot(hipsPos, up);
        float neckUp = Vector3.Dot(neckPos, up);
        float torsoSpan = Mathf.Max(1e-5f, neckUp - hipsUp);

        Vector3 leftArmVec = leftHand - leftUpperArm;
        float leftArmLen = Mathf.Max(1e-5f, leftArmVec.magnitude);
        Vector3 leftArmDir = leftArmVec / leftArmLen;

        Vector3 rightArmVec = rightHand - rightUpperArm;
        float rightArmLen = Mathf.Max(1e-5f, rightArmVec.magnitude);
        Vector3 rightArmDir = rightArmVec / rightArmLen;

        float leftLegSpan = Mathf.Max(1e-5f, Vector3.Dot(leftUpperLeg, up) - floor);
        float rightLegSpan = Mathf.Max(1e-5f, Vector3.Dot(rightUpperLeg, up) - floor);

        var paintUvs = new List<Vector4>(vCount);
        var isLeg = new bool[vCount];
        var fingerWeights = new float[vCount];
        var middleFinger = new List<int>[] { new List<int>(), new List<int>() }; // left, right
        for (int i = 0; i < vCount; i++)
        {
            Vector3 v = vertices[i];
            string domName = string.Empty;
            if (i < weights.Length)
            {
                BoneWeight bw = weights[i];
                int domIdx = bw.boneIndex0;
                float maxW = bw.weight0;
                if (bw.weight1 > maxW) { maxW = bw.weight1; domIdx = bw.boneIndex1; }
                if (bw.weight2 > maxW) { maxW = bw.weight2; domIdx = bw.boneIndex2; }
                if (bw.weight3 > maxW) { maxW = bw.weight3; domIdx = bw.boneIndex3; }
                if (domIdx >= 0 && domIdx < boneNames.Length)
                    domName = boneNames[domIdx];
                fingerWeights[i] = FingerWeight(bw, boneNames);
            }

            // Every vertex carries all three positions (they are geometric, so continuous across zone seams): the zone is
            // drawn flat, and a triangle on a seam reads the position of whichever zone it got without a mixed value.
            int zone = ClassifyBoneZone(domName);
            isLeg[i] = zone == 3;
            bool isRight = v.x > 0f; // mesh space: the Right bones sit at +x
            float torsoPos = (Vector3.Dot(v, up) - hipsUp) / torsoSpan;
            float armPos = Vector3.Dot(v - (isRight ? rightUpperArm : leftUpperArm), isRight ? rightArmDir : leftArmDir) / (isRight ? rightArmLen : leftArmLen);
            float legPos = (Vector3.Dot(v, up) - floor) / (isRight ? rightLegSpan : leftLegSpan);
            paintUvs.Add(new Vector4(zone, torsoPos, armPos, legPos));
            if (domName.EndsWith("MiddleProximal", StringComparison.Ordinal))
                middleFinger[isRight ? 1 : 0].Add(i);
        }

        int legSubmesh = -1;
        int bestLegTris = 0;
        for (int s = 0; s < copy.subMeshCount; s++)
        {
            var subTris = copy.GetTriangles(s);
            int legTriCount = 0;
            for (int t = 0; t + 2 < subTris.Length; t += 3)
                if (isLeg[subTris[t]] && isLeg[subTris[t + 1]] && isLeg[subTris[t + 2]])
                    legTriCount++;
            if (legTriCount > bestLegTris)
            {
                bestLegTris = legTriCount;
                legSubmesh = s;
            }
        }
        // Leg centres in the horizontal plane of the mesh (the VRoid mesh is -Z up, so x/z were lateral and height).
        Vector3 fwd = Vector3.ProjectOnPlane(BoneMeshPos("LeftToes") - BoneMeshPos("LeftFoot"), up);
        fwd = fwd.sqrMagnitude > 1e-8f ? fwd.normalized : Vector3.ProjectOnPlane(Vector3.forward, up).normalized;
        Vector3 side = Vector3.Cross(up, fwd);
        Vector4 Centres(Vector3 lower, Vector3 upper) =>
            new Vector4(Vector3.Dot(lower, side), Vector3.Dot(lower, fwd), Vector3.Dot(upper, side), Vector3.Dot(upper, fwd));
        var legCentreL = Centres(leftLowerLeg, leftUpperLeg);
        var legCentreR = Centres(rightLowerLeg, rightUpperLeg);
        SharedLegMetrics[female] = new LegMetrics(floor, 0.5f * (leftLegSpan + rightLegSpan), up, legCentreL, legCentreR, legSubmesh, torsoSpan, fwd);
        CacheMarkZones(female, TryBoneMeshPos);
        copy.SetUVs(3, paintUvs);
        copy.SetUVs(4, vertices); // bind pose, for the skin noise and marks in AnimeToon
        var uv5 = BakeStockingStretchMasks(renderer, copy, boneTrs, boneIndexByName, isLeg);
        for (int i = 0; i < vCount; i++)
            if (Mathf.RoundToInt(paintUvs[i].x) == 2)
                uv5[i] = new Vector4(fingerWeights[i], uv5[i].y, uv5[i].z, uv5[i].w); // arm: x = finger weight (gloves)
        copy.SetUVs(5, uv5);
        SharedArmMetrics[female] = new ArmMetrics(BoneMeshPos, up, fwd, middleFinger);
        var bindNormals = copy.normals;
        if (bindNormals != null && bindNormals.Length == vCount)
            copy.SetUVs(6, bindNormals); // bind-pose normals so skin marks stay on the facing surface
        SharedPaintedMeshes[female] = copy;
        return copy;
    }

    // Bakes per-vertex stocking edge strain into UV5 (x knee, y hip, z ankle, w 0) once per sex.
    // Rotation signs are chosen geometrically by probing a small turn so local bone axes are never assumed.
    static List<Vector4> BakeStockingStretchMasks(
        SkinnedMeshRenderer renderer,
        Mesh mesh,
        Transform[] boneTrs,
        Dictionary<string, int> boneIndexByName,
        bool[] isLeg)
    {
        int vCount = mesh.vertexCount;
        var result = new List<Vector4>(vCount);
        Transform BoneTr(string n) => boneIndexByName.TryGetValue(n, out int idx) && idx >= 0 && idx < boneTrs.Length ? boneTrs[idx] : null;

        var lu = BoneTr("LeftUpperLeg");
        var ru = BoneTr("RightUpperLeg");
        var ll = BoneTr("LeftLowerLeg");
        var rl = BoneTr("RightLowerLeg");
        var lf = BoneTr("LeftFoot");
        var rf = BoneTr("RightFoot");
        var lt = BoneTr("LeftToes");
        var rt = BoneTr("RightToes");
        var hips = BoneTr("Hips");
        var head = BoneTr("Head");

        if (lu == null || ru == null || ll == null || rl == null || lf == null || rf == null)
        {
            for (int i = 0; i < vCount; i++) result.Add(Vector4.zero);
            return result;
        }

        var neighbors = BuildVertexNeighbors(mesh.triangles, mesh.vertices);
        Quaternion lu0 = lu.localRotation, ru0 = ru.localRotation;
        Quaternion ll0 = ll.localRotation, rl0 = rl.localRotation;
        Quaternion lf0 = lf.localRotation, rf0 = rf.localRotation;
        var baked = new Mesh();
        try
        {
            Vector3 lrAxis = (lu.position - ru.position).normalized;
            if (lrAxis.sqrMagnitude < 1e-6f) lrAxis = Vector3.right;
            Vector3 worldUp = head != null && hips != null ? (head.position - hips.position).normalized : Vector3.up;
            if (worldUp.sqrMagnitude < 1e-6f) worldUp = Vector3.up;
            Vector3 rawFwd = lt != null ? (lt.position - lf.position) : renderer.transform.forward;
            Vector3 worldForward = Vector3.ProjectOnPlane(rawFwd, worldUp).normalized;
            if (worldForward.sqrMagnitude < 1e-6f) worldForward = renderer.transform.forward;

            renderer.BakeMesh(baked, true);
            Vector3[] restVerts = baked.vertices;

            // Knee 90 deg (shin moves backward)
            float kneeSignL = PickBoneRotationSign(ll, lf, lrAxis, -worldForward);
            float kneeSignR = PickBoneRotationSign(rl, rf, lrAxis, -worldForward);
            ll.rotation = Quaternion.AngleAxis(kneeSignL * StockingKneeBakeDeg, lrAxis) * ll.rotation;
            rl.rotation = Quaternion.AngleAxis(kneeSignR * StockingKneeBakeDeg, lrAxis) * rl.rotation;
            renderer.BakeMesh(baked, true);
            float[] kneeStrain = ComputeVertexStrain(restVerts, baked.vertices, neighbors, isLeg);
            ll.localRotation = ll0;
            rl.localRotation = rl0;

            // Hip 90 deg (thigh moves forward)
            float hipSignL = PickBoneRotationSign(lu, ll, lrAxis, worldForward);
            float hipSignR = PickBoneRotationSign(ru, rl, lrAxis, worldForward);
            lu.rotation = Quaternion.AngleAxis(hipSignL * StockingHipBakeDeg, lrAxis) * lu.rotation;
            ru.rotation = Quaternion.AngleAxis(hipSignR * StockingHipBakeDeg, lrAxis) * ru.rotation;
            renderer.BakeMesh(baked, true);
            float[] hipStrain = ComputeVertexStrain(restVerts, baked.vertices, neighbors, isLeg);
            lu.localRotation = lu0;
            ru.localRotation = ru0;

            // Ankle 40 deg (toes move down)
            float[] ankleStrain;
            if (lt != null && rt != null)
            {
                float ankleSignL = PickBoneRotationSign(lf, lt, lrAxis, -worldUp);
                float ankleSignR = PickBoneRotationSign(rf, rt, lrAxis, -worldUp);
                lf.rotation = Quaternion.AngleAxis(ankleSignL * StockingAnkleBakeDeg, lrAxis) * lf.rotation;
                rf.rotation = Quaternion.AngleAxis(ankleSignR * StockingAnkleBakeDeg, lrAxis) * rf.rotation;
                renderer.BakeMesh(baked, true);
                ankleStrain = ComputeVertexStrain(restVerts, baked.vertices, neighbors, isLeg);
                lf.localRotation = lf0;
                rf.localRotation = rf0;
            }
            else
            {
                ankleStrain = new float[vCount];
            }

            for (int i = 0; i < vCount; i++)
                result.Add(isLeg[i] ? new Vector4(kneeStrain[i], hipStrain[i], ankleStrain[i], 0f) : Vector4.zero);
        }
        finally
        {
            lu.localRotation = lu0;
            ru.localRotation = ru0;
            ll.localRotation = ll0;
            rl.localRotation = rl0;
            lf.localRotation = lf0;
            rf.localRotation = rf0;
            DestroyHairInstance(baked);
        }
        return result;
    }

    static float PickBoneRotationSign(Transform joint, Transform child, Vector3 worldAxis, Vector3 desiredMoveDir)
    {
        Quaternion saved = joint.localRotation;
        Vector3 restChild = child.position;
        joint.rotation = Quaternion.AngleAxis(StockingBakeSignTestDeg, worldAxis) * joint.rotation;
        Vector3 delta = child.position - restChild;
        joint.localRotation = saved;
        return Vector3.Dot(delta, desiredMoveDir) >= 0f ? 1f : -1f;
    }

    // Vertices split at UV seams get one averaged normal: the ring offset along two different seam normals opened
    // the band into flaps at the sides of the leg.
    static Vector3[] WeldNormals(Vector3[] positions, Vector3[] normals)
    {
        if (normals.Length != positions.Length) return normals;
        var sum = new Dictionary<Vector3Int, Vector3>(positions.Length);
        var keys = new Vector3Int[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 p = positions[i] / StockingWeldDistance;
            keys[i] = new Vector3Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            sum[keys[i]] = (sum.TryGetValue(keys[i], out var n) ? n : Vector3.zero) + normals[i];
        }
        var welded = new Vector3[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            Vector3 n = sum[keys[i]];
            welded[i] = n.sqrMagnitude > 1e-12f ? n.normalized : normals[i];
        }
        return welded;
    }

    // Vertices split at UV seams share one neighbour list (welded by position), or the strain jumps across the seam
    // and shows as flat grey patches beside the kneecap.
    static List<int>[] BuildVertexNeighbors(int[] tris, Vector3[] positions)
    {
        int vCount = positions.Length;
        var canon = new int[vCount];
        var byPos = new Dictionary<Vector3Int, int>(vCount);
        for (int i = 0; i < vCount; i++)
        {
            Vector3 p = positions[i] / StockingWeldDistance;
            var key = new Vector3Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            if (!byPos.TryGetValue(key, out canon[i])) byPos[key] = canon[i] = i;
        }
        var neighbors = new List<int>[vCount];
        for (int i = 0; i < vCount; i++) neighbors[i] = canon[i] == i ? new List<int>(6) : null;
        for (int i = 0; i < vCount; i++) neighbors[i] ??= neighbors[canon[i]];
        void Link(int u, int v)
        {
            u = canon[u];
            v = canon[v];
            if (u == v) return;
            var list = neighbors[u];
            if (!list.Contains(v)) list.Add(v);
        }
        for (int t = 0; t + 2 < tris.Length; t += 3)
        {
            int a = tris[t], b = tris[t + 1], c = tris[t + 2];
            Link(a, b); Link(a, c);
            Link(b, a); Link(b, c);
            Link(c, a); Link(c, b);
        }
        return neighbors;
    }

    static float[] ComputeVertexStrain(Vector3[] restVerts, Vector3[] posedVerts, List<int>[] neighbors, bool[] isLeg)
    {
        int n = restVerts.Length;
        var a = new float[n];
        var b = new float[n];
        for (int i = 0; i < n; i++)
        {
            var nb = neighbors[i];
            float sum = 0f;
            int count = 0;
            Vector3 rv = restVerts[i];
            Vector3 pv = posedVerts[i];
            for (int k = 0; k < nb.Count; k++)
            {
                int j = nb[k];
                float restLen = (restVerts[j] - rv).magnitude;
                if (restLen <= 1e-6f) continue;
                float posedLen = (posedVerts[j] - pv).magnitude;
                sum += posedLen / restLen - 1f;
                count++;
            }
            a[i] = count > 0 ? sum / count : 0f;
        }

        float[] src = a, dst = b;
        for (int pass = 0; pass < StockingStrainSmoothPasses; pass++)
        {
            for (int i = 0; i < n; i++)
            {
                var nb = neighbors[i];
                float sum = src[i];
                for (int k = 0; k < nb.Count; k++) sum += src[nb[k]];
                dst[i] = sum / (nb.Count + 1);
            }
            (src, dst) = (dst, src);
        }

        for (int i = 0; i < n; i++)
        {
            if (!isLeg[i]) { src[i] = 0f; continue; }
            src[i] = Mathf.Clamp(src[i], StockingStrainMin, StockingStrainMax) / StockingStrainFull;
        }
        return src;
    }

    static int ClassifyBoneZone(string boneName)
    {
        if (string.IsNullOrEmpty(boneName)) return 0;
        for (int i = 0; i < ArmTokens.Length; i++)
            if (Contains(boneName, ArmTokens[i])) return 2;
        for (int i = 0; i < LegTokens.Length; i++)
            if (Contains(boneName, LegTokens[i])) return 3;
        for (int i = 0; i < TorsoTokens.Length; i++)
            if (Contains(boneName, TorsoTokens[i])) return 1;
        return 0;
    }

    static int GetSlider(CharacterLook look, string id) =>
        Mathf.Clamp(look != null ? look.Get(id, 50) : 50, 0, 100);

    static float EvalScale(int slider, float min, float max) =>
        slider <= 50
            ? Mathf.Lerp(min, 1f, slider / 50f)
            : Mathf.Lerp(1f, max, (slider - 50f) / 50f);

    // The "Busto" bar's keys by the nipple's projection (mm, see BustBar): each bar value blends the two neighbours.
    // null is the body with no bust key. Numbers from personajes_vroid.generate('f') (bust_chain_proj_mm).
    static readonly (string key, float mm)[] BustChain =
    {
        ("Bust_Small", BustBar.SmallMm), (null, BustBar.RestMm), ("Bust_15", 34.9f), ("Bust_35", 53.5f),
        ("Bust_55", 72.9f), ("Bust_75", 91.7f), ("Bust_Max", BustBar.MaxMm),
    };

    // The "Busto" bar last applied (HeavyArmour picks the torso piece by it, BustBar.TorsoPiece). The garments carry the
    // same chain keys and copy the body's weights; Bust_Big (v9) stays at 0.
    public int BustBarValue { get; private set; }

    void ApplyBust(int bar)
    {
        float mm = BustBar.Mm(bar);
        int i = 0;
        while (i < BustChain.Length - 2 && mm > BustChain[i + 1].mm) i++;
        float f = Mathf.Clamp01((mm - BustChain[i].mm) / (BustChain[i + 1].mm - BustChain[i].mm));
        foreach (var (key, _) in BustChain)
            if (key != null) SetBlendShape(key, 0f);
        if (BustChain[i].key != null) SetBlendShape(BustChain[i].key, (1f - f) * 100f * ZoneScale(BustChain[i].key));
        if (BustChain[i + 1].key != null) SetBlendShape(BustChain[i + 1].key, f * 100f * ZoneScale(BustChain[i + 1].key));
        SetBlendShape("Bust_Big", 0f);
        BustBarValue = bar;
        bustPair = i;
        bustPairShare = f;
        ApplyNipple();
    }

    // Nipple relief (personajes_vroid.nipple_keys): one key per chain size, weighed like the chain pair, times how much
    // the garment over it lets it show (PaintedOutfit.Nipple; the underwear when no top is painted). Off under
    // the binding.
    const float NippleUnderBikini = 0.5f;
    // Only the thin triangles (and no top) let it show: lined cups, bands and suits hide it.
    float UnderNipple => Underwear == null || Underwear.TopStyle == UnderTop.None || Underwear.TopStyle == UnderTop.Triangle ? NippleUnderBikini : 0f;
    int bustPair = -1;
    float bustPairShare;
    float nippleShow = NippleUnderBikini;

    // A 3D garment over the bust (the uniform top) carries the same Pezon keys: how much it lets show (GarmentStyles.Nipple),
    // kept over any later SetOutfit; null gives it back to the painted shirt. Set before the garment copies the body's keys.
    float? garmentNipple;
    public void SetNippleShow(float? show)
    {
        garmentNipple = show;
        nippleShow = show is float f ? Mathf.Clamp01(f) : shirtPainted ? paintedNipple : UnderNipple;
        ApplyNipple();
    }
    float paintedNipple;

    static string NippleKey(string chainKey) => chainKey == null ? "Pezon" : "Pezon" + chainKey.Substring("Bust".Length);

    void ApplyNipple()
    {
        if (!Female || bustPair < 0) return;
        float show = Bound ? 0f : nippleShow;
        foreach (var (key, _) in BustChain) SetBlendShape(NippleKey(key), 0f);
        var (a, b) = (BustChain[bustPair].key, BustChain[bustPair + 1].key);
        SetBlendShape(NippleKey(a), (1f - bustPairShare) * show * 100f);
        SetBlendShape(NippleKey(b), bustPairShare * show * 100f);
    }

    void ApplyPair(CharacterLook look, string sliderId, string minusKey, string plusKey)
    {
        int v = GetSlider(look, sliderId);
        float minus = Mathf.Clamp01((50f - v) / 50f) * 100f;
        float plus = Mathf.Clamp01((v - 50f) / 50f) * 100f;
        if (!string.IsNullOrEmpty(minusKey)) SetBlendShape(minusKey, minus * ZoneScale(minusKey));
        if (!string.IsNullOrEmpty(plusKey)) SetBlendShape(plusKey, plus * ZoneScale(plusKey));
    }

    // Pull-back from CreatorPresets.ZoneScales for keys whose sum with others would pass the zone cap.
    Dictionary<string, float> zoneScales;

    float ZoneScale(string key) =>
        zoneScales != null && zoneScales.TryGetValue(key, out float s) ? s : 1f;

    // Multiplier for the game's Blink weight: 1 minus what Eyelid_Heavy already closes, so lid + blink never pass shut.
    public float BlinkScale { get; private set; } = 1f;

    void CheckBlendShape(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        if (!blendShapeIndices.ContainsKey(key))
        {
            missingBlendShapes.Add(key);
            if (WarnedMissingBlendShapes.Add(key))
                Debug.LogWarning($"HumanBody: missing blend shape '{key}' on {name}.");
        }
    }

    void SetBlendShape(string key, float weight)
    {
        if (blendShapeIndices.TryGetValue(key, out int index))
        {
            skinnedRenderer.SetBlendShapeWeight(index, weight);
        }
        else
        {
            missingBlendShapes.Add(key);
            if (WarnedMissingBlendShapes.Add(key))
                Debug.LogWarning($"HumanBody: missing blend shape '{key}' on {name}.");
        }
    }

    void SetBoneUniformScale(string boneName, float scale)
    {
        if (bones.TryGetValue(boneName, out var bone) && initialBoneScales.TryGetValue(boneName, out var baseScale))
            bone.localScale = baseScale * scale;
    }

    float GetLowestFootWorldY()
    {
        string[] footNames = { "LeftToes", "RightToes", "LeftFoot", "RightFoot" };
        float minY = float.PositiveInfinity;
        for (int i = 0; i < footNames.Length; i++)
        {
            if (bones.TryGetValue(footNames[i], out var bone) && bone != null)
            {
                if (bone.position.y < minY)
                    minY = bone.position.y;
            }
        }
        return float.IsPositiveInfinity(minY) ? transform.position.y : minY;
    }

    public static CharacterLook RandomLook(int seed, bool female)
    {
        var rng = new System.Random(seed);
        var look = new CharacterLook { Female = female };
        for (int i = 0; i < CreatorSliderIds.Length; i++)
        {
            string id = CreatorSliderIds[i];
            bool isHair = id.StartsWith("hair_", StringComparison.Ordinal);
            int min = id == "height" ? 5 : isHair ? HairRandomMin : 10;
            int max = id == "height" ? 95 : isHair ? HairRandomMax : 90;
            int halfSpan = (max - min) / 2;
            int value = min + rng.Next(halfSpan + 1) + rng.Next(max - min - halfSpan + 1);
            look.Set(id, value);
        }
        return look;
    }

    public static Color RandomSkin(System.Random rng) =>
        SkinPalette[(rng ?? new System.Random()).Next(SkinPalette.Length)];

    public static Color RandomHair(System.Random rng) =>
        HairPalette[(rng ?? new System.Random()).Next(HairPalette.Length)];

    public static Color RandomEyes(System.Random rng) =>
        EyePalette[(rng ?? new System.Random()).Next(EyePalette.Length)];

    void OnDestroy()
    {
        DestroyStockingRing();
        ClearStockingRing(legPlates);
        if (hairToneMesh) Destroy(hairToneMesh);
        for (int i = 0; i < ownedMaterials.Count; i++)
        {
            if (ownedMaterials[i] != null)
                Destroy(ownedMaterials[i]);
        }
        ownedMaterials.Clear();
    }
}
