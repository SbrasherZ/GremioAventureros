using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// Equips the modular heavy plate armour FBX kit onto a VRoid HumanBody (the _m kit on men, the _f kit on women), binding all
// pieces to its skeleton, syncing body creator blend shapes, tinting the hanging cloth from the 7-colour palette, and running
// Unity Cloth on the hanging cloth (men: sash and tassets; women: the cloth skirts).
public sealed partial class HeavyArmour : MonoBehaviour
{
    const string ResourcePrefix = "Armaduras/";
    const string MaleSuffix = "_m";
    const string FemaleSuffix = "_f";
    const string ArmingBodice = "jubon_armar"; // femenina_jubon_armar.py: black leather under the big-bust plates
    const int BareCorsetOneIn = 50;            // one seed in this many keeps the big-bust plate over the underwear alone
    const int BareCorsetSalt = 0x5bd1;
    const int LowerSeedSalt = 0x51A7; // its own random stream: the palette pick takes the seed's first draw
    const int StockingBandSeedSalt = 0x5B4D; // its own random stream for the short-skirt stocking band style
    const string DecorBordePrefix = "decor_borde";
    const string DecorPrefix = "decor";

    const int IgnoreRaycastLayer = 2; // Unity's built-in Ignore Raycast layer so CharacterController and raycasts skip cloth colliders
    const float ClothMaxDistance = 0.15f; // maximum swing distance in metres for completely free (R = 1) cloth vertices
    const float PositionWeldGrid = 10000f; // 0.1 mm spatial hash grid (1 / 0.0001 m) to map welded Cloth vertices back to mesh vertices
    const float StretchingStiffness = 0.9f; // high in-plane resistance so linen sash and skirt panels hold their length
    const float BendingStiffness = 0.5f; // moderate fold resistance for heavy woven linen panels
    const float ClothDamping = 0.25f; // settles swinging tails and skirt panels quickly after a step
    const float ClothFriction = 0.5f; // collider surface friction against the thighs and faulds
    const float RobeMaxDistance = 0.4f; // the mage robe's free hem swing (m): its slit panels hang from the hips and the legs push them (front leg the front panel, back leg the back one); with the skirts' 0.15 the panels followed each thigh's half and read as sewn. The author chose 0.4 over 0.25 (2026-11-26) knowing a sprinting knee lifts the skirt to mid-thigh; 0.25 hangs to the knee but lets 2-12 particles into the legs
    const float RobeSolverFrequency = 960f; // Hz: hem particles riding a stepping leg sank 12-37 mm in at 480; the robe's Cloth is ~5,000 particles (fitted part off it), so this costs about half the 480 Hz of the whole robe
    const float RobeReachPower = 1.5f; // the robe swing is RobeMaxDistance x libre^this: the top keeps the skirts' ~1.5 cm (with libre x 0.4 it sagged 4 cm and opened a gap under the bodice at a run), the knee gets 11-22 cm
    const float WorldVelocityScale = 0.25f; // fraction of character translation velocity imparted to the hanging cloth
    const float WorldAccelerationScale = 0.4f; // fraction of character acceleration imparted to the hanging cloth
    const float WindAccelX = 0.15f; // steady world-space breeze X component (m/s^2)
    const float WindAccelY = 0f; // steady world-space breeze Y component (m/s^2)
    const float WindAccelZ = -0.10f; // steady world-space breeze Z component (m/s^2)
    const float WindGustX = 0.35f; // random turbulent gust X amplitude (m/s^2)
    const float WindGustY = 0.05f; // random turbulent gust Y amplitude (m/s^2)
    const float WindGustZ = 0.35f; // random turbulent gust Z amplitude (m/s^2)

    const float ThighColliderRadius = 0.11f; // thigh capsule radius (m), UpperLeg to LowerLeg: covers the cuisse plates, not just the leg (0.075 let the skirt through them when seated)

    // Women's cloth skirts (book 18, measured in Blender on humano_f with its walk simulation).
    static readonly string[] RobeBeltMaterials = { "cordon", "cuero", "faja" }; // tunica_maga.py belts: woman's cord, man's leather, the sash
    const float RobeBeltFreeGap = 0.005f; // m under the belt where the robe's skirt moves (author: «a 5 mm del cinturón que la tela se mueva»)
    const float RobeBeltLibre = 0.18f; // libre there at least: 0.4 x 0.18^1.5 = 3 cm of swing just under the belt, the Blender ramp below
    const float RobeLegMargin = 0.025f; // the mage robe's (loose): hem particles riding a stepping leg sank 12-37 mm into the limb with 0.01 at 960 Hz (10-22 with this; 0.035 left 1-2 and pushed 37-42 pinned particles off their place)
    public const float SkirtLegMargin = 0.022f; // extra capsule radius: keeps legs and forearms clear of short and long skirts during walk/run/dash
    const float SkirtMaxDistance = 0.15f; // free (libre = 1) hem vertices swing at most this far from their skinned place (m)
    const float FaldonReach = 0.2f; // the man's split skirt: with 0.15 a striding knee and its plates came out through it
    const float SkirtSolverFrequency = 480f; // Hz: a running or dashing shin sweeps 275-420 mm per 60 fps frame; at 240 Hz that is about its 72 mm radius per solver step and a hem particle on its leading side ended inside it
    const float SkirtWorldVelocityScale = 0.1f; // share of the body's translation velocity the skirt feels (0.25 crumpled it at a run)
    const float SkirtWorldAccelerationScale = 0.1f; // share of the body's acceleration the skirt feels (0.4: a dash bunched it between the legs)
    const float SkirtStretchingStiffness = 1f; // wool keeps its length: with 0.9 the pleats and rolled hem pulled apart into gaps
    const float SkirtBendingStiffness = 1f; // pleats hold their folds instead of crumpling at a run
    const float SkirtBackstop = 0f; // collisionSphereDistance: a vertex may not sink behind its skinned place (the hips showed through)
    const float PlateRadiusQuantile = 0.75f; // a plate's capsule radius: this share of its vertices lie closer (the knee cop and greave flare stand out of the median)
    const int ArmPlateMinVertices = 50; // a piece with at least this many vertices on a forearm or hand is a plate there (the bracer)

    // Seated lower bodies (faldar_f, falda_tela_f, falda_larga_f): Sit_L / Sit_R hold the 90 deg sitting shape of the pieces
    // weighted to that thigh, driven by the thigh's forward flexion as herramientas/blender/femenina_piernas.py drive_sit_keys does.
    public const float SitFlexStart = 35f; // deg: walking and the guard (up to ~32) keep the keys at 0 (book 18)
    public const float SitFlexFull = 90f; // deg: seated, the key at 1
    // Knee_L / Knee_R (rodilleras_f): the knee cop turning rigidly at this knee flexion instead of sinking into the joint
    // (linear skinning at 0.5/0.5), and past it the lames sliding further under it (kneeling); driven by KneeKeyWeight
    // as femenina_piernas.py joint_key_value. Must match KNEE_KEY of the rodilleras_f.fbx in Resources (120 since 2026-11-26).
    public const float KneeKeyFlex = 120f;
    public const float KneeKeyMaxFlex = 165f; // deg: the weight stops growing here (sec blows up at 180); femenina_piernas JOINT_KEY_MAX_FLEX
    // Elbow_L / Elbow_R (coderas_f): the same for the elbow cop, made at this elbow flexion (femenina_piernas.py ELBOW_KEY).
    public const float ElbowKeyFlex = 110f;
    const float BlendShapeFull = 100f; // Unity blend shape weight of a whole key

    // The far version of each piece (Editor/ArmourFarImport): a mesh in the same file, named as the piece's plus FarSuffix, with
    // the triangles of one Mesh LOD level, only the vertices they use and every blend shape.
    public const string FarSuffix = "_lejos";
    const float ClothFadeSeconds = 0.5f; // the cloth's swing comes and goes over this long when the figure nears or leaves

    static readonly Vector3 WindAcceleration = new Vector3(WindAccelX, WindAccelY, WindAccelZ); // steady world-space wind acceleration
    static readonly Vector3 WindGust = new Vector3(WindGustX, WindGustY, WindGustZ); // random world-space wind gust acceleration

    static readonly string[] PieceNames =
    {
        "peto_placas", "camisa", "hombreras", "coderas", "brazales",
        "pantalon", "faldar", "rodilleras", "grebas", "faja", "faldon", HelmetPiece,
    };
    // The women's kit: bare arms (no camisa); the black brief always under whichever lower body the seed picks.
    static readonly string[] FemalePieceNames =
    {
        "peto_placas", "hombreras", "coderas", "brazales", "pantalon", "rodilleras", "grebas", HelmetPiece,
    };
    // Pieces with a rigid plate over the bust: the bust spring stays off under them. A piece with cloth or leather there
    // (even a heavy one) is not listed and leaves it on.
    static readonly string[] RigidBustPieces = { BustBar.ClosedPlate, KnightTop };
    // The half cup holds the bust from below: no up-and-down bounce, only a small quick wobble (BodyJiggle held zone).
    static readonly string[] HeldBustPieces = { BustBar.HalfCup };
    static readonly string[] MaleClothPieces = { "faja", "faldon", RobePiece };
    static readonly string[] FemaleClothPieces = { "falda_tela", "falda_larga", UniformSkirtPiece, RobePiece, KnightSkirtPiece };

    // The Common mage tunic (tunica_maga.py, seed 0 of each sex for now): Cloth light armour over the civil clothes, its skirt
    // and bell sleeves on the skirts' recipe (book 19) for both sexes; colour baked into its maps (no palette tint yet).
    public const string RobePiece = "tunica_maga";
    const float RobeNipple = 0.3f; // tunica_maga.py BASE["nipple"]: a secret stat, as the uniform top's

    // Civil 3D garments (the school uniform, GarmentStyles.Piece) worn with or instead of the kit; never tinted from the
    // palette. The skirt is the uniform's own navy twill with a light trim (uniforme_falda_f.py: at.PALETTE "azul marino").
    const string UniformSkirtPiece = "uniforme_falda";
    const string UniformTrousersPiece = "uniforme_pantalon";
    const int TuckBearings = 72;      // TuckUnder: the covering piece's inner surface by bearing (5 deg) and height
    const float TuckRow = 0.01f;      // ...in rows this high (m)
    const int TuckBelowRows = 2;      // ...carried on this many rows below its edge, so the garment comes out from inside it
    const float TuckGap = 0.006f;     // the garment stays this far inside (m)
    const float TuckSkinGap = 0.003f; // and this far off the skin under it (m)
    static readonly string[] TuckBones = { "Hips", "Spine", "Chest", "UpperLeg" };
    const float SlimGap = 0.004f;     // SlimUnder: this far inside the leg's capsule (m)
    const float SlimFade = 0.06f;     // ...back to its cut over this much under the robe's hem (m)
    const float TuckReach = 0.3f;     // only this far around the hips joint's height (m): the waistband, never a hem
    // The uniform skirt is held to the body (no Cloth swing) where the top covers it, from this far above the top's hem
    // (m): hidden under the vest it has nothing to show, and the forearms of a hands-on-hips stance pushed it out through
    // the vest; the tucked-in top stays inside it.
    const float UniformSkirtPinOverHem = 0.01f;
    static readonly Color UniformNavy = new Color(0.09f, 0.11f, 0.24f);
    static readonly Color UniformTrim = new Color(0.85f, 0.85f, 0.85f);

    // A woman's lower body: the belly plate, a short pleated cloth skirt with stockings, or a long open cloth skirt.
    public enum Lower { Plate, ShortSkirt, LongSkirt }

    // About a third each for women; men always wear the plate kit.
    public static Lower LowerFor(int seed, bool female) =>
        female ? (Lower)new System.Random(seed ^ LowerSeedSalt).Next(3) : Lower.Plate;

    static string[] LowerPieces(Lower lower) =>
        lower == Lower.ShortSkirt ? new[] { "falda_tela" }
        : lower == Lower.LongSkirt ? new[] { "falda_larga" }
        : new[] { "faldar" };
    public const float ShortSkirtStockingTop = 0.725f; // bind-pose height above floor of the short skirt's stockings (m, medias_f top)
    public const float StockingBandRibbedShare = 0.50f; // half of short-skirt stockings roll a ribbed band
    public const float StockingBandLaceShare = 0.25f; // a quarter roll lace; lace bands are meant for higher rarity once stockings become items
    public const float StockingBandPlainShare = 0.25f; // remaining quarter roll a plain band
    const float StockingColorR = 0.075f; // charcoal sRGB red of the old medias_f stockings (armadura_brazos.py CLOTH['tela'])
    const float StockingColorG = 0.075f; // charcoal sRGB green of the old medias_f stockings (armadura_brazos.py CLOTH['tela'])
    const float StockingColorB = 0.085f; // charcoal sRGB blue of the old medias_f stockings (armadura_brazos.py CLOTH['tela'])
    static readonly Color ShortSkirtStockingColor = new Color(StockingColorR, StockingColorG, StockingColorB, 1f); // charcoal tint for short-skirt painted stockings

    // Deterministic band style for short-skirt stockings: Ribbed half, Lace a quarter, Plain a quarter.
    public static StockingBand StockingBandFor(int seed)
    {
        double total = StockingBandRibbedShare + StockingBandLaceShare + StockingBandPlainShare;
        double roll = new System.Random(seed ^ StockingBandSeedSalt).NextDouble() * total;
        if (roll < StockingBandRibbedShare) return StockingBand.Ribbed;
        if (roll < StockingBandRibbedShare + StockingBandLaceShare) return StockingBand.Lace;
        return StockingBand.Plain;
    }
    const string HelmetPiece = "casco";
    const float SkullCentreAlongNeck = 1f; // the skull centre sits one neck length above the Head joint (within 7 mm of the helmet's design centre)
    const float FemaleSkullCentreRaise = 0.021f; // book 13: measured centre z 1.575 against the rule's 1.554 (taller head above the eyes)
    const float HairTuckMargin = 0.004f; // squashed hair stays this far inside the helmet shell (m)
    const float HelmetReach = 0.5f; // longest ray from the skull centre to the helmet shell (m), well past any helmet
    // Hair below the rim: same numbers as herramientas/blender/armadura_casco.py (squash_hair, rim_fn), so the sheets show the game.
    const float HairTuckSlope = 0.35f; // below the rim hair may spread out this much (m) per m it hangs below it
    const float HairTuckSoft = 0.012f; // soft clamp width (m): no crease where the hair meets that cone
    const float HairTuckBand = 0.015f; // the clamp starts this far above the rim (m): covers rim steps between samples (a lame's end)
    const int RimBins = 120; // rim sampled every 3 deg of azimuth around the neck axis
    const int RimTopDeg = 80, RimBottomDeg = -85; // scanned from the crown down in 1 deg steps: the first miss is the rim, not a bevor under it
    const int RimBisect = 8; // halvings of the last 1 deg step
    // Hair resting on the plates: spheres laid just inside the outer surface of these pieces, for HairSpring to collide with.
    // The hair settles on the torso piece alone (see LayHairOnPlates): any of the women's three, by bust size.
    static readonly string[] HairSettlePieces = { BustBar.ClosedPlate, BustBar.HalfCup, BustBar.Corset, KnightTop };
    static readonly string[] HairPlatePieces = Concat(HairSettlePieces, new[] { "hombreras" });
    const float HairPlateRadius = 0.05f; // sphere radius (m); centred this far inside the surface
    const float HairPlateGap = 0.015f; // hair joints rest this far off the plate (m); the per-lock hitRadius (up to 3 cm) is not added
    const float HairPlateTop = 0.03f; // first row this far above the Neck joint (m): the gorget's top
    const float HairPlateStep = 0.06f; // rows every 6 cm down the back...
    const int HairPlateRows = 9; // ...to the middle of the back
    const int HairPlateBearings = 12; // around the body, every 30 deg
    const float HairPlateReach = 0.4f; // rays start this far out from the neck axis (m)
    const int HairSettleSteps = 36; // 1.2 s at 30 Hz: enough for hair to damp onto plates without a main-thread hitch
    const float HairSettleDt = 1f / 30f;

    static readonly Dictionary<string, GameObject> PrefabCache = new Dictionary<string, GameObject>(StringComparer.Ordinal);
    static readonly Dictionary<string, Mesh[]> SubMeshesCache = new Dictionary<string, Mesh[]>(StringComparer.Ordinal);

    static GameObject LoadPiecePrefab(string path)
    {
        if (PrefabCache.TryGetValue(path, out var cached) && cached != null) return cached;
        var loaded = Resources.Load<GameObject>(path);
        if (loaded != null) PrefabCache[path] = loaded;
        return loaded;
    }

    static Mesh[] LoadPieceSubMeshes(string path)
    {
        if (SubMeshesCache.TryGetValue(path, out var cached) && cached != null) return cached;
        var loaded = Resources.LoadAll<Mesh>(path) ?? Array.Empty<Mesh>();
        SubMeshesCache[path] = loaded;
        return loaded;
    }

    // 7 (main, trim) sRGB colour pairs copied from herramientas/blender/armadura_tela.py PALETTE.
    static readonly (Color Main, Color Trim)[] Palette =
    {
        (new Color(0.55f, 0.08f, 0.08f), new Color(0.85f, 0.70f, 0.35f)), // carmesi
        (new Color(0.10f, 0.18f, 0.50f), new Color(0.85f, 0.82f, 0.75f)), // azul real
        (new Color(0.10f, 0.32f, 0.16f), new Color(0.80f, 0.70f, 0.40f)), // verde bosque
        (new Color(0.06f, 0.06f, 0.07f), new Color(0.75f, 0.10f, 0.10f)), // negro
        (new Color(0.85f, 0.82f, 0.74f), new Color(0.55f, 0.10f, 0.10f)), // blanco hueso
        (new Color(0.32f, 0.10f, 0.40f), new Color(0.80f, 0.78f, 0.80f)), // morado
        (new Color(0.70f, 0.50f, 0.12f), new Color(0.20f, 0.12f, 0.06f)), // ocre
    };

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    const int BoneWhite = 4; // Palette index of blanco hueso
    static readonly Color SkirtWhite = new Color(0.96f, 1f, 1f); // femenina_faldas.py SKIRT_COLOURS['blanco hueso'] on the trim cloth

    HumanBody body;
    readonly List<SkinnedMeshRenderer> renderers = new List<SkinnedMeshRenderer>();
    readonly HashSet<SkinnedMeshRenderer> softRenderers = new HashSet<SkinnedMeshRenderer>(); // civil cloth pieces (not plates)
    readonly Dictionary<CapsuleCollider, float> limbRadii = new Dictionary<CapsuleCollider, float>(); // measured capsule -> the limb under it (no margin)
    readonly List<CapsuleCollider> ownedCapsules = new List<CapsuleCollider>();

    // The real limb a measured cloth capsule stands for (skin, or the plate over it), without the capsule's margin.
    public float LimbRadius(CapsuleCollider capsule) => limbRadii.TryGetValue(capsule, out float r) ? r : capsule.radius - SkirtLegMargin;
    readonly HashSet<SkinnedMeshRenderer> fittedParts = new HashSet<SkinnedMeshRenderer>(); // the robe's part off the Cloth: not a plate either
    readonly List<Cloth> cloths = new List<Cloth>();
    readonly List<(SkinnedMeshRenderer smr, Mesh near, Mesh far)> farMeshes = new List<(SkinnedMeshRenderer, Mesh, Mesh)>();
    readonly Dictionary<Material, (float smooth, float bump, Vector2 tiling)> plainCloth = new Dictionary<Material, (float, float, Vector2)>();
    readonly List<Material> ownedMaterials = new List<Material>(); // tinted copies, freed with the armour
    readonly List<Mesh> tuckedGarments = new List<Mesh>(); // copies made by TuckUnder, freed with the armour
    Mesh tuckedHair; // the body's hair mesh squashed under the helmet, freed with the armour
    // kind: 0 Sit_, 1 Knee_, 2 Elbow_ (JointKeyPrefixes), 3 Sentada (single key driven when both thighs flex seated)
    readonly List<(SkinnedMeshRenderer smr, int key, int side, int kind)> sitKeys = new List<(SkinnedMeshRenderer, int, int, int)>();
    static readonly string[] JointKeyPrefixes = { "Sit_", "Knee_", "Elbow_" };
    const string SitBothKey = "Sentada";
    const int SitBothKind = 3;
    readonly Transform[,] armBones = new Transform[2, 3]; // per side: UpperArm, LowerArm, Hand
    LegAngles legAngles;
    bool civilTop; // the uniform top is on: it set the body's nipple show (given back when the pieces go)

    public IReadOnlyList<SkinnedMeshRenderer> Renderers => renderers;
    public bool HasCloth => cloths.Count > 0; // a skirt, sash or tassets hanging on Cloth

    // Footwear that stands the foot on a heel, by the piece's file name: how far the foot tips toes-down inside it (degrees) and
    // how much the body rises (m, unscaled body), measured in Blender (grebas_f: herramientas/blender/salida/Armaduras/tacon_f.json).
    // Every other boot or shoe is flat. A new heeled boot adds its row here and the figure walks, runs and stands on it.
    public static readonly Dictionary<string, (float footDeg, float hipLift)> HeelBoots = new Dictionary<string, (float, float)>(StringComparer.Ordinal)
    {
        ["grebas_f"] = (28f, 0.0501f),
        ["cuero_botas_zarza_f"] = (0f, LeatherSole),
        ["cuero_botas_halcon_f"] = (0f, LeatherSole),
        [CraneSandals + CraneSet + FemaleSuffix] = (0f, CraneSole),
        [CraneSandals + CraneRareSet + FemaleSuffix] = (0f, CraneSole),
        [CraneSandals + CraneSet + MaleSuffix] = (0f, CraneSole), // luchador_comun_m.py builds his with her sandals' soles
        [CraneSandals + CraneRareSet + MaleSuffix] = (0f, CraneSole),
        [KnightBoots + FemaleSuffix] = (0f, KnightSole),
        [WarriorBoots + FemaleSuffix] = (0f, WarriorSole),
        [MageBoots + FemaleSuffix] = (0f, MageSole),
        [WitchBoots + FemaleSuffix] = (0f, WitchSole),
        [PilgrimBoots + MaleSuffix] = (0f, HealerSole),
        [CustodyBoots + MaleSuffix] = (0f, HealerSole),
        [PilgrimBoots + FemaleSuffix] = (0f, PilgrimWomanSole),
        [CustodyBoots + FemaleSuffix] = (0f, HealerSole),
        [ArcherBoots + FemaleSuffix] = (0f, ArcherSole),
        [ArcherBoots + ArcherHumanTag + FemaleSuffix] = (0f, ArcherSole),
        [ArcherBoots + MaleSuffix] = (0f, ArcherSole),
        [ArcherBoots + ArcherHumanTag + MaleSuffix] = (0f, ArcherSole),
        [ArcherUncommonBoots + FemaleSuffix] = (0f, ArcherUncommonSole),
        [ArcherRareBoots + FemaleSuffix] = (0f, ArcherRareSole),
    };

    // The heel pose of the boots this kit put on, or null when they are flat (or no boots were built).
    public (float footDeg, float hipLift)? Heel { get; private set; }

    // Inventory preview: while set, Equip builds only the kit pieces (names as in PieceNames) it accepts. Always cleared after use.
    public static System.Func<string, bool> PieceFilter;

    // While set, the robe's sleeves swing at most this far (m): an adventurer's arms come down from the bind pose and turn at once,
    // and with the robe's own reach the bells rode up to the elbows. Always cleared after use, like PieceFilter.
    public static float? SleeveReach;

    // Inventory preview: civil garments (GarmentStyles.Piece names) Equip adds to the kit where no armour covers them.
    // Always cleared after use, like PieceFilter.
    public static string[] CivilPieces;

    // civil: 3D civil garments put on with the kit (null: CivilPieces); kit false: those alone, no armour piece.
    public static HeavyArmour Equip(HumanBody body, int seed, string[] civil = null, bool kit = true)
    {
        if (body == null) throw new ArgumentNullException(nameof(body));

        var armour = body.GetComponent<HeavyArmour>();
        if (armour == null) armour = body.gameObject.AddComponent<HeavyArmour>();
        armour.Build(body, seed, civil ?? CivilPieces ?? Array.Empty<string>(), kit);
        return armour;
    }

    static bool HasTop(string[] civil) => Array.Exists(civil, p => IsRobe(p) || IsDress(p) || IsLeatherTop(p) || IsCraneTop(p) || IsWarriorTop(p) || IsMageTop(p) || IsWitchTop(p) || IsArcherTop(p)
        || p.StartsWith(GarmentStyles.Piece(GearSlot.Chest, GarmentStyles.UniformTop, true), StringComparison.Ordinal)
        || p == GarmentStyles.Piece(GearSlot.Chest, GearTuning.BossShirtStyle, true) || GarmentStyles.IsBasicTop(p));

    void Build(HumanBody targetBody, int seed, string[] civil, bool kit)
    {
        ClearWorn();
        body = targetBody;

        int paletteIndex = new System.Random(seed).Next(Palette.Length);
        var (mainTint, trimTint) = Palette[paletteIndex];

        bool female = body.Female;
        string suffix = female ? FemaleSuffix : MaleSuffix;
        Lower lower = LowerFor(seed, female);
        bool knightKit = female && kit && !OldWomanPlates;
        bool InKit(string p) => PieceFilter == null || PieceFilter(p);
        var pieces = !kit ? Array.Empty<string>() : knightKit ? KnightPieceNames : female ? Concat(FemalePieceNames, LowerPieces(lower)) : PieceNames;
        var knightWorn = knightKit ? Array.FindAll(KnightPieceNames, InKit) : Array.Empty<string>();
        if (female) pieces = Array.ConvertAll(pieces, p => p == BustBar.ClosedPlate ? BustBar.TorsoPiece(body.BustBarValue, body.Bound) : p);
        // Big-bust plates (half cup, corset) leave the bust to what is worn under them: with no civilian top that was the bra and a
        // bare belly (author, 2026-11-28: not that open). The arming bodice covers bust and torso; the bare one stays a very rare roll.
        if (female && kit && !knightKit && !HasTop(civil) && Array.IndexOf(pieces, BustBar.ClosedPlate) < 0 && (PieceFilter == null || PieceFilter(ArmingBodice))
            && new System.Random(seed ^ BareCorsetSalt).Next(BareCorsetOneIn) != 0)
            pieces = Concat(pieces, new[] { ArmingBodice });
        int kitCount = pieces.Length;
        if (Array.IndexOf(knightWorn, KnightLegs) >= 0) // the fauld covers the waist: an untucked hem came out over it in rags
            civil = Array.ConvertAll(civil, p => p == GarmentStyles.Piece(GearSlot.Chest, GarmentStyles.UniformTop, female) ? p + GarmentStyles.TuckedSuffix : p);
        pieces = Concat(pieces, civil);
        string under = female ? body.Underwear?.Piece : null; // 3D underwear over its painted fallback (banador_f.py)
        // Not under the arming bodice: a swimsuit's neck and straps showed at its neck and armholes; the painted bottom is enough there.
        if (!string.IsNullOrEmpty(under) && Array.IndexOf(pieces, under) < 0 && Array.IndexOf(pieces, ArmingBodice) < 0
            && !Array.Exists(civil, p => IsLeatherTop(p) || IsLeatherLegs(p) || IsCraneTop(p) || IsCraneLegs(p) || IsWarriorTop(p) || IsWarriorLegs(p) || IsMageTop(p) || IsDress(p) || IsWitchTop(p) || IsWitchLegs(p) || IsArcherTop(p) || IsArcherLegs(p))
            && !Array.Exists(knightWorn, p => p == KnightTop || p == KnightLegs)) pieces = Concat(pieces, new[] { under });
        var clothPieces = female ? FemaleClothPieces : MaleClothPieces;
        // Women: the skirt's leg and arm capsules are measured on the worn pieces once they are all on (below).
        var capsules = female || !kit ? Array.Empty<CapsuleCollider>() : BuildThighColliders();
        // No hip cone under any hanging cloth: round spheres of the hip's half width stick out of the waist front and back and
        // pushed the pinned top band off its place (gaps under the breastplate; both layers of the men's sash flat on each other,
        // grey stripes under the belt); the backstop (SkirtBackstop) keeps the cloth off the hips.
        SkinnedMeshRenderer helmet = null, hood = null, hat = null, cap = null, band = null; // cap: the archer's felt cap; band: her headband or circlet
        var overUniform = new List<SkinnedMeshRenderer>(); // leather worn over the uniform's top: it goes in under them
        var tops = new List<SkinnedMeshRenderer>();        // the uniform's top, or the leather one
        string civilTopName = GarmentStyles.Piece(GearSlot.Chest, GarmentStyles.UniformTop, female);
        string workTop = GarmentStyles.Piece(GearSlot.Chest, GearTuning.BossShirtStyle, female);
        float topHem = float.PositiveInfinity; // the uniform top's lowest point, body space at bind (pieces come top first)
        bool robeWorn = false;
        float robeHem = 0f; // body space at bind
        SkinnedMeshRenderer torso = null, trousers = null, craneLegs = null, archmageFitted = null, archmageSkirt = null; // the breastplate (any of the women's three); the uniform's trousers; the brawler's
        var plates = new List<(SkinnedMeshRenderer smr, bool settle)>();
        bool rigidBust = false, heldBust = false;
        float clothSupport = 0f;

        for (int i = 0; i < pieces.Length; i++)
        {
            string piece = pieces[i];
            bool civilPiece = i >= kitCount;
            if (!civilPiece && PieceFilter != null && !PieceFilter(piece)) continue;
            if (piece == HatPiece && Array.Exists(pieces, IsHood)) continue; // a hood put on hides it (author, 2026-11-25)
            string path = ResourcePrefix + piece + suffix;
            var prefab = LoadPiecePrefab(path);
            if (prefab == null)
            {
                Debug.LogError($"HeavyArmour: prefab not found at Resources/'{path}'.");
                continue;
            }

            // A leather corset is boned: the bust neither bounces nor rises on the forearms in it (the skin under it came through).
            if (Array.IndexOf(RigidBustPieces, piece) >= 0) rigidBust = true;
            // The tunic and the dress take the skin's weights under the cloth: their bridge between the breasts has the
            // sternum's, so a free bounce went through the cloth (FALLOS #16). Held, as under the half cup.
            // shortcut: holds the bust instead of weighting the bridge to the bust bones in tela_base; fix there if he wants bounce.
            if (Array.IndexOf(HeldBustPieces, piece) >= 0) heldBust = true;
            else if (IsLeatherTop(piece) || IsWarriorTop(piece)) clothSupport = Mathf.Max(clothSupport, 0.70f);
            else if (IsRobe(piece) || IsDress(piece) || IsMageTop(piece) || IsWitchTop(piece) || IsArcherTop(piece)) clothSupport = Mathf.Max(clothSupport, 0.45f);
            var instance = Instantiate(prefab, body.transform);
            instance.name = piece + suffix;
            if (HeelBoots.TryGetValue(instance.name, out var heel)) Heel = heel;
            else if (IsLeatherCommonBoots(instance.name)) Heel = (0f, LeatherCommonSole);
            else if (IsLeatherMan(instance.name) && instance.name.StartsWith(LeatherBoots, StringComparison.Ordinal)) Heel = (0f, LeatherSole); // his falcon boots: cuero_ligero's boots, as hers
            else if (instance.name.StartsWith(ArcherManUncommonBoots, StringComparison.Ordinal) || instance.name.StartsWith(ArcherWomanMontarazBoots, StringComparison.Ordinal)) Heel = (0f, LeatherSole); // ranger boots: cuero_ligero's boots too
            else if (instance.name.StartsWith(MailManBoots, StringComparison.Ordinal)) Heel = (0f, MailManSole); // his mail boots: cuero_ligero's boots too
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            // the Common legs (shorts, breeches) hang nothing: Cloth on them crashed Unity ("Unable to extract collision mesh", 2026-12-07)
            // his falcon legs hang only the feather tail (libre > 0 on seeds with it); the thigh pad and the hip flaps stay skinned
            bool leatherLegs = IsLeatherLegs(piece) && !IsLeatherCommon(piece) && (female || HasFreeCloth(prefab));
            bool archerCloth = female && IsArcherClothPiece(piece) && HasFreeCloth(prefab); // the woman archer's capes, skirts and tails (libre > 0) hang on a Cloth
            bool isClothPiece = Array.IndexOf(clothPieces, piece) >= 0 || IsRobe(piece) || IsDress(piece) || leatherLegs || archerCloth;
            var farOfPiece = isClothPiece ? Array.Empty<Mesh>() : LoadPieceSubMeshes(path); // Cloth is bound to its mesh: no swap
            var pieceRenderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int rIdx = 0; rIdx < pieceRenderers.Length; rIdx++)
            {
                var smr = pieceRenderers[rIdx];
                RebindBones(smr, piece);

                // Keep the renderer transform's pose relative to the instance root when reparenting under body.transform.
                var rt = smr.transform;
                Vector3 relPos = instance.transform.InverseTransformPoint(rt.position);
                Quaternion relRot = Quaternion.Inverse(instance.transform.rotation) * rt.rotation;
                Vector3 relScale = rt.localScale;
                rt.SetParent(body.transform, false);
                rt.localPosition = relPos;
                rt.localRotation = relRot;
                rt.localScale = relScale;

                body.SetOffscreenSkinning(smr);
                if (piece == UniformSkirtPiece) ApplyClothTint(smr, UniformNavy, UniformTrim);
                else if (!civilPiece) ApplyClothTint(smr, mainTint, trimTint, female && isClothPiece && paletteIndex == BoneWhite);
                renderers.Add(smr);
                bool hanging = IsCraneCloth(smr.name);
                var far = smr.sharedMesh != null && !hanging ? Array.Find(farOfPiece, m => m.name == smr.sharedMesh.name + FarSuffix) : null;
                if (far != null) farMeshes.Add((smr, smr.sharedMesh, far));
                if (civilPiece && !IsCraneLegs(piece) && !IsWarriorTop(piece) && !IsWarriorShoulder(piece) && !IsWarriorBracers(piece) && !IsWarriorBoots(piece) && !IsMageBoots(piece) && !IsWitchBoots(piece) && !IsWitchGloves(piece) && !IsArcherBoots(piece) && !IsArcherBracers(piece)) softRenderers.Add(smr); // (the brawler's trousers stand out all round; warrior/witch/archer leather and metal pieces measure at PlateRadiusQuantile)
                if (IsHelmetPiece(piece)) helmet = smr;
                if (IsKnight(piece))
                {
                    knight.Add((smr, smr.sharedMaterials));
                    DyeKnight(piece, Rarity.Common, seed);
                }
                if (IsWarrior(piece) && !IsMailMan(piece)) // his maps carry their colour
                {
                    var mats = smr.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++) mats[m] = WarriorMaterial(mats[m]);
                    smr.sharedMaterials = mats;
                }
                if (IsMage(piece))
                {
                    var mats = smr.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++) mats[m] = MageMaterial(mats[m], seed);
                    smr.sharedMaterials = mats;
                }
                if (IsArcher(piece))
                {
                    bool uncommon = IsArcherUncommon(piece), rare = IsArcherRare(piece);
                    var mats = smr.sharedMaterials;
                    int pal = ArcherPaletteIndexOf(piece, seed);
                    for (int m = 0; m < mats.Length; m++) mats[m] = rare ? ArcherRareMaterial(mats[m], seed) : uncommon ? ArcherUncommonMaterial(mats[m], seed) : ArcherMaterial(mats[m], seed, pal);
                    smr.sharedMaterials = mats;
                }
                if (!civilPiece && Array.IndexOf(HairSettlePieces, piece) >= 0) torso = smr;
                bool wornOut = piece.StartsWith(civilTopName, StringComparison.Ordinal) || GarmentStyles.IsBasicTop(piece) || piece == workTop; // hangs over the skirt or trousers
                if (wornOut) topHem = Mathf.Min(topHem, LowestBind(smr));
                // The uniform's top as well (author, 2026-11-28: the hair went through the uniform): the hair rests on its cloth.
                bool clothTop = wornOut || IsLeatherTop(piece);
                if (clothTop) tops.Add(smr);
                if (IsLeatherTop(piece) || IsWarriorTop(piece) || IsMageTop(piece) || IsWitchTop(piece) || IsArcherTop(piece)) torso = smr; // the uniform's skirt goes in under its hem, as under a breastplate's
                if (IsHood(piece) || ArcherHeadShapeOf(piece) == ArcherHeadHood) hood = smr; // the archer's hood: the leather hood's hair and face shade
                if (ArcherHeadShapeOf(piece) == ArcherHeadCap) cap = smr;
                if (ArcherHeadShapeOf(piece) is ArcherHeadBand or ArcherHeadCirclet) band = smr;
                if (smr.name.StartsWith(HatPiece, StringComparison.Ordinal) || piece == StrawHatPiece || piece == KnitCapPiece) hat = smr;
                if (IsHood(piece) || piece.StartsWith(LeatherGloves, StringComparison.Ordinal) || piece.StartsWith(CraneWraps, StringComparison.Ordinal) || IsWarriorBracers(piece) || IsWitchGloves(piece) || IsArcherBracers(piece)) overUniform.Add(smr);
                if (((IsCraneLegs(piece) || IsWarriorLegs(piece) || IsWitchLegs(piece) || IsArcherLegs(piece)) && !hanging) || piece == KnightLegs) craneLegs = smr;
                if ((IsCraneTop(piece) || IsWarriorTop(piece) || IsMageTop(piece) || IsWitchTop(piece) || IsArcherTop(piece)) && !hanging) plates.Add((smr, true));
                if (IsWarriorShoulder(piece)) plates.Add((smr, false));
                if (hanging)
                {
                    bool sash = IsCraneLegs(piece);
                    var hung = SetupCloth(smr, capsules, true,
                        reach: sash ? CraneSashReach : CraneSkirtReach,
                        reachPower: sash ? CraneSashReachPower : 1f);
                    if (hung != null) cloths.Add(hung);
                }
                if (clothTop || Array.IndexOf(HairPlatePieces, piece) >= 0) plates.Add((smr, clothTop || Array.IndexOf(HairSettlePieces, piece) >= 0));

                // With no civil top over it, the garment's waist goes in under the breastplate (and the skirt is held there).
                if (civilPiece && torso != null && (piece == UniformSkirtPiece || piece == UniformTrousersPiece || piece == GarmentStyles.CivilTrousers))
                {
                    SyncShapes(smr, updateDent: false);
                    SyncShapes(torso, updateDent: false);
                    TuckUnder(smr, torso);
                    if (IsLeatherTop(torso.name) || IsWarriorTop(torso.name) || IsMageTop(torso.name) || IsWitchTop(torso.name) || IsArcherTop(torso.name)) PressUnder(smr, torso, toAxis: true); // leather lies closer than a plate: TuckUnder has no room there
                    topHem = Mathf.Min(topHem, LowestBind(torso));
                }
                if (piece == UniformTrousersPiece || piece == GarmentStyles.CivilTrousers) trousers = smr;

                if (isClothPiece)
                {
                    bool uniformSkirt = piece == UniformSkirtPiece;
                    if (archerCloth && IsArcherRareTop(piece) && piece.EndsWith(FemaleSuffix, StringComparison.Ordinal)) LiftCapeShoulder(smr);
                    if (leatherLegs) // the leggings, belts and pads are plain skinned meshes: the thigh capsules measure them too
                    {
                        var fitted = SplitFitted(smr, Array.Empty<string>());
                        renderers.Add(fitted);
                        softRenderers.Add(fitted);
                        HangBackFromHips(smr);
                        if (torso != null && IsLeatherTop(torso.name)) // the leggings' waist under the corset's hem
                        {
                            SyncShapes(fitted, updateDent: false);
                            SyncShapes(torso, updateDent: false);
                            PressUnder(fitted, torso, toAxis: true);
                        }
                    }
                    if (archerCloth) // the fitted part (libre 0) is a plain skinned mesh and takes the hanging part's place as chest / hair shell
                    {
                        var fitted = SplitFitted(smr, Array.Empty<string>());
                        renderers.Add(fitted);
                        softRenderers.Add(fitted);
                        int shell = plates.FindIndex(p => p.smr == smr);
                        if (shell >= 0) plates[shell] = (fitted, plates[shell].settle);
                        if (torso == smr) torso = fitted;
                        if (craneLegs == smr) craneLegs = fitted;
                    }
                    if (IsRobe(piece) || IsDress(piece))
                    {
                        var fitted = SplitFitted(smr, RobeBeltMaterials);
                        renderers.Add(fitted);
                        fittedParts.Add(fitted);
                        if (IsArchmage(piece)) { archmageFitted = fitted; archmageSkirt = smr; }
                        if (trousers != null)
                        {
                            SyncShapes(trousers, updateDent: false);
                            SyncShapes(fitted, updateDent: false);
                            SyncShapes(smr, updateDent: false);
                            TuckUnder(trousers, fitted);
                            TuckUnder(trousers, smr); // the seat, under the skirt that hangs from the belt
                        }
                    }
                    bool robe = IsRobe(piece) || IsDress(piece); // the dress hangs as the tunic does
                    bool slit = robe || leatherLegs; // open panels hang from the hips and the legs push them
                    bool faldon = !female && piece == "faldon";
                    var cloth = SetupCloth(smr, capsules, female || robe || faldon || leatherLegs, uniformSkirt ? topHem + UniformSkirtPinOverHem : float.PositiveInfinity,
                        IsArchmage(piece) ? ArchmageClothReach : archerCloth ? ArcherClothReach : faldon ? FaldonReach : piece == KnightSkirtPiece ? KnightSkirtReach : leatherLegs && piece.Contains("halcon") ? LeatherSkirtReach : slit ? RobeMaxDistance : SkirtMaxDistance, archerCloth ? ArcherClothReachPower : slit ? RobeReachPower : piece != KnightSkirtPiece ? 1f : Array.IndexOf(knightWorn, KnightLegs) >= 0 ? KnightSkirtPlatesPower : KnightSkirtReachPower, slit ? RobeSolverFrequency : SkirtSolverFrequency);
                    if (robe)
                    {
                        robeWorn = true;
                        robeHem = LowestBind(smr);
                    }
                    if (cloth != null) cloths.Add(cloth);
                }
            }

            DestroyNow(instance);
        }

        if (trousers != null && archmageFitted != null)
        {
            SyncShapes(trousers, updateDent: false);
            SyncShapes(archmageFitted, updateDent: false);
            PressUnder(trousers, archmageFitted, toAxis: true, gap: 0.006f, baseSubmeshOnly: true);
            if (archmageSkirt != null)
            {
                SyncShapes(archmageSkirt, updateDent: false);
                PressUnder(trousers, archmageSkirt, toAxis: true, gap: 0.006f, baseSubmeshOnly: true);
            }
        }

        if (body.Jiggle != null)
        {
            body.Jiggle.SetZoneEnabled(JiggleZone.Bust, !rigidBust && !body.Bound);
            body.Jiggle.SetZoneHeld(JiggleZone.Bust, heldBust);
            body.Jiggle.SetZoneSupport(JiggleZone.Bust, Mathf.Max(clothSupport, body.UnderwearBustSupport));
        }

        if ((female || robeWorn) && cloths.Count > 0)
        {
            var baked = BakeWorn();
            float margin = robeWorn ? RobeLegMargin : SkirtLegMargin;
            var legs = BuildSkirtLegColliders(baked, margin);
            if (robeWorn && trousers != null) SlimUnder(trousers, legs, robeHem);
            var all = Concat(legs, BuildSkirtArmColliders(baked, margin));
            // Not the arms on the uniform's short skirt: hands on the hips or behind the back held it up and bared the brief (the
            // forearm alone gathered it round the wrist, and a bracer lifted it).
            foreach (var cloth in cloths)
                cloth.capsuleColliders = cloth.name.StartsWith(UniformSkirtPiece, StringComparison.Ordinal) || cloth.name.StartsWith(KnightSkirtPiece, StringComparison.Ordinal) ? legs : all;
        }
        if (capsules.Length > 0 && cloths.Count > 0) // the man's thigh capsules as wide as the tassets and cuisses he wears
        {
            var baked = BakeWorn();
            foreach (var capsule in capsules)
            {
                var upper = capsule.transform.parent;
                var knee = body.Bone(upper.name.Replace("UpperLeg", "LowerLeg"));
                float r = Mathf.Max(ThighColliderRadius, MeasuredRadius(baked, upper, knee, bone => bone == upper.name) + SkirtLegMargin);
                capsule.height += r - capsule.radius;
                capsule.center = new Vector3(0f, 0.5f * r, 0f);
                capsule.radius = r;
            }
        }
        if (overUniform.Count > 0 && tops.Count > 0)
        {
            foreach (var over in overUniform) SyncShapes(over, updateDent: false);
            foreach (var uniformTop in tops)
                if (!IsLeatherTop(uniformTop.name))
                {
                    SyncShapes(uniformTop, updateDent: false);
                    foreach (var over in overUniform) PressUnder(uniformTop, over);
                }
        }
        if (craneLegs != null) // the uniform's top goes in under the sash (or the knight's fauld)
        {
            SyncShapes(craneLegs, updateDent: false);
            foreach (var uniformTop in tops)
                if (!IsLeatherTop(uniformTop.name))
                {
                    SyncShapes(uniformTop, updateDent: false);
                    PressUnder(uniformTop, craneLegs, toAxis: true);
                }
        }
        if (trousers != null) // the breastplate's arming shirt goes in under them (it came out round the waist in dark specks)
        {
            SyncShapes(trousers, updateDent: false);
            foreach (var shirt in renderers.FindAll(r => r != null && r.name.StartsWith("camisa", StringComparison.Ordinal) && !r.name.StartsWith(GarmentStyles.LinenShirt, StringComparison.Ordinal)))
            {
                SyncShapes(shirt, updateDent: false);
                PressUnder(shirt, trousers);
            }
        }
        if (trousers != null) // the uniform's top over them, or in under them tucked: two creator bars at once brought the belly through
            foreach (var uniformTop in tops)
            {
                if (IsLeatherTop(uniformTop.name)) continue;
                SyncShapes(uniformTop, updateDent: false);
                SyncShapes(trousers, updateDent: false);
                if (uniformTop.name.Contains(GarmentStyles.TuckedSuffix)) PressUnder(uniformTop, trousers, toAxis: true);
                else // the tunic's hem follows the thighs less than the basic trousers, which came out through it at a step (her skin there is not drawn)
                    PressUnder(trousers, uniformTop, toAxis: true, gap: female && uniformTop.name.StartsWith(workTop, StringComparison.Ordinal) && trousers.name.StartsWith(GarmentStyles.CivilTrousers, StringComparison.Ordinal) ? TunicOverTrousers : PressGap);
            }
        if (helmet != null) TuckHair(helmet);
        if (hat != null) TuckHairUnderHat(hat);
        if (cap != null) TuckHairUnderHat(cap, ArcherCapBand, ArcherCapTilt);
        if (band != null) TuckHairUnderBand(band);
        if (hood == null) LayHairOnPlates(plates);
        bool wearStockings = kit && female && !knightKit && lower == Lower.ShortSkirt && (PieceFilter == null || PieceFilter("medias"));
        body.SetStocking(wearStockings
            ? new StockingLook
            {
                Color = ShortSkirtStockingColor,
                Top = ShortSkirtStockingTop,
                Sheer = HumanBody.StockingSheerBase,
                Band = StockingBandFor(seed),
            }
            : StockingLook.None);
        // The uniform top marks the nipple with its own share (a secret stat): set on the body before the pieces copy its keys.
        string top = GarmentStyles.Piece(GearSlot.Chest, GarmentStyles.UniformTop, female);
        civilTop = Array.Exists(civil, p => p.StartsWith(top, StringComparison.Ordinal)) || robeWorn;
        if (civilTop) body.SetNippleShow(robeWorn ? RobeNipple : GarmentStyles.Nipple(GearSlot.Chest, GarmentStyles.UniformTop));
        bool workTunic = Array.IndexOf(civil, GarmentStyles.Piece(GearSlot.Chest, GearTuning.BossShirtStyle, female)) >= 0;
        if (workTunic)
        {
            civilTop = true; // the thick work tunic shows nothing
            body.SetNippleShow(0f);
        }
        bool basicTop = Array.Exists(civil, GarmentStyles.IsBasicTop);
        if (basicTop)
        {
            civilTop = true; // the red shirt shows as the plain one
            body.SetNippleShow(Array.IndexOf(civil, GarmentStyles.LinenShirt) >= 0 ? GarmentStyles.Nipple(GearSlot.Chest, 0) : 0f);
        }
        body.SetUnderStrapsHidden(workTunic || basicTop); // its wide neck would show the painted shoulder straps
        bool leatherTop = Array.Exists(civil, p => IsLeatherTop(p) || IsDress(p) || IsCraneTop(p) || IsWarriorTop(p) || IsMageTop(p) || IsWitchTop(p) || IsArcherTop(p));
        if (leatherTop)
        {
            civilTop = true; // leather over a shirt, or the brawler's quilted jacket, shows nothing
            body.SetNippleShow(0f);
        }
        body.SetUnderTopHidden(leatherTop || Array.IndexOf(pieces, ArmingBodice) >= 0); // the bodice's neck and armholes would show the painted top
        SyncShapes();
        CoverSkin(Concat(civil, knightWorn), workTop);
        if (hood != null) WearHood(hood, tops.Count > 0 ? tops[0] : null);
        SetupSitKeys();
        ResetCloth();
    }

    // Sit_, Knee_ and Elbow_ keys on the pieces, the arm bones, and the rest thighs and axes in Hips space (bind poses: no
    // assumption about axes).
    void SetupSitKeys()
    {
        sitKeys.Clear();
        foreach (var smr in renderers)
        {
            if (smr == null || smr.sharedMesh == null) continue;
            for (int side = 0; side < 2; side++)
                for (int kind = 0; kind < JointKeyPrefixes.Length; kind++)
                {
                    int key = smr.sharedMesh.GetBlendShapeIndex(JointKeyPrefixes[kind] + (side == 0 ? "L" : "R"));
                    if (key >= 0) sitKeys.Add((smr, key, side, kind));
                }
            int sentada = smr.sharedMesh.GetBlendShapeIndex(SitBothKey);
            if (sentada >= 0) sitKeys.Add((smr, sentada, 0, SitBothKind));
        }
        if (sitKeys.Count == 0) return;
        for (int side = 0; side < 2; side++)
            for (int b = 0; b < 3; b++)
                armBones[side, b] = body != null ? body.Bone((side == 0 ? "Left" : "Right") + ArmBoneNames[b]) : null;
        legAngles = LegAngles.Create(body);
        if (!legAngles.Valid)
            sitKeys.RemoveAll(k => k.kind != 2);
    }

    // Forward flexion (deg) of a thigh (0 Left, 1 Right) in Hips space about its left-right axis: 0 at rest, 90 seated.
    public float ThighFlex(int side) => legAngles != null ? legAngles.ThighFlex(side) : 0f;

    // Sit_L / Sit_R from the pose now: clamp01((flex - SitFlexStart) / (SitFlexFull - SitFlexStart)); backwards counts 0.
    // Knee_ and Elbow_ from the knee and elbow flexion (KneeKeyWeight, ElbowKeyWeight).
    public void DriveSitKeys()
    {
        if (sitKeys.Count == 0) return;
        float l = Mathf.Clamp01((ThighFlex(0) - SitFlexStart) / (SitFlexFull - SitFlexStart));
        float r = Mathf.Clamp01((ThighFlex(1) - SitFlexStart) / (SitFlexFull - SitFlexStart));
        float kl = KneeKeyWeight(KneeFlex(0));
        float kr = KneeKeyWeight(KneeFlex(1));
        float el = ElbowKeyWeight(ElbowFlex(0));
        float er = ElbowKeyWeight(ElbowFlex(1));
        foreach (var (smr, key, side, kind) in sitKeys)
        {
            if (smr == null) continue;
            float w = kind == 0 ? (side == 0 ? l : r) : kind == 1 ? (side == 0 ? kl : kr) : kind == 2 ? (side == 0 ? el : er) : Mathf.Min(l, r);
            smr.SetBlendShapeWeight(key, w * BlendShapeFull);
        }
    }

    static readonly string[] ArmBoneNames = { "UpperArm", "LowerArm", "Hand" };

    // Elbow flexion (deg) of an arm (0 Left, 1 Right): the angle between upper arm and forearm, 0 straight (T pose).
    public float ElbowFlex(int side)
    {
        Transform u = armBones[side, 0], e = armBones[side, 1], h = armBones[side, 2];
        if (u == null || e == null || h == null) return 0f;
        return Vector3.Angle(e.position - u.position, h.position - e.position);
    }

    public static float ElbowKeyWeight(float flex) => JointKeyWeight(flex, ElbowKeyFlex);

    // Knee_ key value (1 = the whole key, over 1 past KneeKeyFlex) at this knee flexion (deg): a 50/50 vertex under linear
    // skinning lands at cos(flex / 2) of its distance off the knee axis; the key scales that distance by sec(KneeKeyFlex / 2) - 1,
    // so (sec(flex / 2) - 1) / (sec(KneeKeyFlex / 2) - 1) keeps the cop rigid at any flexion. Seiza (157): about 4.
    public static float KneeKeyWeight(float flex) => JointKeyWeight(flex, KneeKeyFlex);

    static float JointKeyWeight(float flex, float keyFlex)
    {
        float half = Mathf.Clamp(flex, 0f, KneeKeyMaxFlex) * 0.5f * Mathf.Deg2Rad;
        return (1f / Mathf.Cos(half) - 1f) / (1f / Mathf.Cos(keyFlex * 0.5f * Mathf.Deg2Rad) - 1f);
    }

    // Knee flexion (deg) of a leg (0 Left, 1 Right): the angle between thigh and shin, 0 straight.
    public float KneeFlex(int side) => legAngles != null ? legAngles.KneeFlex(side) : 0f;

    void LateUpdate() => DriveSitKeys(); // after the figure (or anything else) posed the bones this frame

    static T[] Concat<T>(T[] a, T[] b)
    {
        var all = new T[a.Length + b.Length];
        a.CopyTo(all, 0);
        b.CopyTo(all, a.Length);
        return all;
    }

    // Hair under the helmet, squashed as a real one does: every hair vertex whose ray from the skull centre crosses the
    // helmet is pulled just inside it; locks below its edge or out of the face opening stay. Bind pose, Head bone space.
    // shortcut: done once at Equip; a later HumanBody.SetHair shows the new hair unsquashed (equip again to tuck it).
    void TuckHair(SkinnedMeshRenderer helmet)
    {
        var hair = body.HairRenderer;
        var skin = body.SkinRenderer;
        if (hair == null || hair.sharedMesh == null || skin == null || skin.sharedMesh == null || helmet.sharedMesh == null) return;
        if (!TryBind(hair, "Head", out var hairToHead) || !TryBind(helmet, "Head", out var helmetToHead)
            || !TryBind(skin, "Head", out var skinToHead) || !TryBind(skin, "Neck", out var skinToNeck))
        {
            Debug.LogWarning("HeavyArmour: no Head/Neck bind pose to tuck the hair under the helmet.");
            return;
        }
        Vector3 neck = skinToHead.MultiplyPoint3x4(skinToNeck.inverse.MultiplyPoint3x4(Vector3.zero));
        Vector3 centre = -neck * SkullCentreAlongNeck; // the Head joint is the origin of this space
        if (body.Female) centre += centre.normalized * FemaleSkullCentreRaise;

        var shell = Instantiate(helmet.sharedMesh);
        var sv = shell.vertices;
        for (int i = 0; i < sv.Length; i++) sv[i] = helmetToHead.MultiplyPoint3x4(sv[i]);
        shell.vertices = sv;
        shell.RecalculateBounds();
        var col = Shell(0, shell, Vector3.zero, Quaternion.identity);
        Physics.SyncTransforms();

        // Below the rim's height hair may not spread wider (around the neck axis) than the rim's inner side plus HairTuckSlope
        // per metre it hangs: what bulged out under a sallet's tail falls from inside it and spreads back further down.
        Vector3 up = centre.normalized;
        Vector3 ax = Vector3.Cross(up, Mathf.Abs(up.z) < 0.9f ? Vector3.forward : Vector3.right).normalized;
        Vector3 ay = Vector3.Cross(up, ax);
        SampleRim(col, centre, up, ax, ay, out var rimRho, out var rimH);

        // A swinging joint inside the helmet would push the squashed hair back out: hold those at rest, the ones below the rim swing.
        // shortcut: the creator's length bars still scale the chains (a back at 1.5 can poke out); bake the scales in if it shows.
        var headBone = body.Bone("Head");
        ReshapeHair(world =>
        {
            Vector3 p = headBone.InverseTransformPoint(world);
            Vector3 rel = p - centre;
            float h = Vector3.Dot(rel, up);
            Vector3 hv = rel - up * h;
            float rho = hv.magnitude;
            if (rho > 1e-6f)
            {
                float x = Mathf.Repeat(Mathf.Atan2(Vector3.Dot(hv, ay), Vector3.Dot(hv, ax)) / (2f * Mathf.PI), 1f) * RimBins;
                int k = (int)x % RimBins, k1 = (k + 1) % RimBins;
                float f = x - (int)x;
                float rr = Mathf.Lerp(rimRho[k], rimRho[k1], f), drop = Mathf.Lerp(rimH[k], rimH[k1], f) - h;
                if (drop > -HairTuckBand)
                {
                    float cap = rr - HairTuckMargin + HairTuckSlope * Mathf.Max(0f, drop);
                    float over = rho - (cap - HairTuckSoft);
                    if (over > 0f)
                        p = centre + up * h + hv * ((cap - HairTuckSoft * Mathf.Exp(-over / HairTuckSoft)) / rho);
                }
            }
            Vector3 d = p - centre;
            float len = d.magnitude;
            if (len > 1e-6f && col.Raycast(new Ray(centre, d / len), out var hit, len))
                p = centre + d / len * Mathf.Max(0f, hit.distance - HairTuckMargin);
            return headBone.TransformPoint(p);
        }, world =>
        {
            Vector3 d = headBone.InverseTransformPoint(world) - centre;
            float len = d.magnitude;
            return len > 1e-6f && col.Raycast(new Ray(centre, d / len), out var h, HelmetReach) && h.distance > len;
        });
        FreeShell(col);
    }

    // The colliders that measure a worn mesh, kept and reused: destroying one while the editor's preload thread reads a scene
    // (a test's LoadSceneAsync in the frame an NPC was dressed) deadlocks the editor, each waiting for the other's lock.
    static readonly List<MeshCollider> Shells = new List<MeshCollider>();

    static MeshCollider Shell(int i, Mesh mesh, Vector3 position, Quaternion rotation)
    {
        while (Shells.Count <= i) Shells.Add(null);
        if (Shells[i] == null)
        {
            var go = new GameObject("MeasuringShell") { layer = IgnoreRaycastLayer };
            if (Application.isPlaying) DontDestroyOnLoad(go);
            else go.hideFlags = HideFlags.HideAndDontSave;
            var mc = go.AddComponent<MeshCollider>();
            mc.cookingOptions = MeshColliderCookingOptions.UseFastMidphase;
            Shells[i] = mc;
        }
        var col = Shells[i];
        col.transform.SetPositionAndRotation(position, rotation);
        col.sharedMesh = mesh;
        col.enabled = true;
        return col;
    }

    static void FreeShell(MeshCollider col)
    {
        var mesh = col.sharedMesh;
        col.enabled = false;
        col.sharedMesh = null;
        DestroyNow(mesh);
    }

    // The hair (as bound to the head) with every vertex put where `place` says, its swinging joints that `pinned` picks held
    // at rest; both take world points of the pose now.
    public void ReshapeHair(Func<Vector3, Vector3> place, Predicate<Vector3> pinned)
    {
        var hair = body.HairRenderer;
        var headBone = body.Bone("Head");
        if (hair == null || hair.sharedMesh == null || headBone == null || !TryBind(hair, "Head", out var hairToHead)) return;
        if (untuckedHair == null)
        {
            hoodedHair = hair;
            untuckedHair = hair.sharedMesh;
        }
        var baseHairMesh = untuckedHair != null ? untuckedHair : hair.sharedMesh;
        var toWorld = headBone.localToWorldMatrix * hairToHead;
        var toHair = toWorld.inverse;
        var mesh = Instantiate(baseHairMesh);
        mesh.name = baseHairMesh.name + " (tucked)";
        var v = mesh.vertices;
        for (int i = 0; i < v.Length; i++) v[i] = toHair.MultiplyPoint3x4(place(toWorld.MultiplyPoint3x4(v[i])));
        mesh.vertices = v;
        mesh.RecalculateBounds();
        var spring = hair.GetComponent<HairSpring>();
        if (spring != null) spring.PinJoints(pinned);
        if (tuckedHair != null) DestroyNow(tuckedHair);
        hair.sharedMesh = tuckedHair = mesh;
    }

    // The hair collides with the plates, not only the bare body: rays from outside toward the neck axis find the outer surface
    // of the gorget, backplate and pauldrons; a sphere just inside each hit follows the bone that plate vertex follows. Then
    // the hair settles onto them and keeps that as its rest pose (HairSpring.Settle).
    // shortcut: done at Equip, like TuckHair; a later SetHair gets a spring without these spheres (equip again).
    void LayHairOnPlates(List<(SkinnedMeshRenderer smr, bool settle)> plates)
    {
        var spring = body.HairRenderer != null ? body.HairRenderer.GetComponent<HairSpring>() : null;
        var neck = body.Bone("Neck");
        plates.RemoveAll(p => p.smr.sharedMesh == null); // shells[i] is plates[i]
        if (spring == null || neck == null || plates.Count == 0) return;

        var shells = new List<(MeshCollider col, int[] tris, BoneWeight[] weights, Transform[] bones)>();
        foreach (var (smr, _) in plates)
        {
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var col = Shell(shells.Count, baked, smr.transform.position, smr.transform.rotation);
            shells.Add((col, baked.triangles, smr.sharedMesh.boneWeights, smr.bones));
        }
        Physics.SyncTransforms();

        Vector3 up = body.transform.up, front = body.transform.forward;
        var spheres = new List<(Transform bone, Vector3 centre, float radius)>();
        var torso = new List<(Transform bone, Vector3 centre, float radius)>();
        for (int r = 0; r < HairPlateRows; r++)
            for (int b = 0; b < HairPlateBearings; b++)
            {
                Vector3 outward = Quaternion.AngleAxis(360f * b / HairPlateBearings, up) * front;
                var ray = new Ray(neck.position + up * (HairPlateTop - r * HairPlateStep) + outward * HairPlateReach, -outward);
                RaycastHit best = default;
                int bestShell = -1;
                for (int s = 0; s < shells.Count; s++)
                    if (shells[s].col.Raycast(ray, out var hit, HairPlateReach) && (bestShell < 0 || hit.distance < best.distance))
                    {
                        best = hit;
                        bestShell = s;
                    }
                if (bestShell < 0) continue;
                var shell = shells[bestShell];
                int vertex = shell.tris[best.triangleIndex * 3];
                var bone = vertex < shell.weights.Length ? shell.bones[shell.weights[vertex].boneIndex0] : neck; // boneIndex0 weighs most
                spheres.Add((bone, best.point - outward * HairPlateRadius, HairPlateRadius + HairPlateGap));
                if (plates[bestShell].settle) torso.Add(spheres[spheres.Count - 1]);
            }
        foreach (var shell in shells) FreeShell(shell.col);
        // Settled on the torso only: Equip runs in the T pose, and hair draped over raised pauldrons kept that flare as its rest
        // once the arms came down. The pauldron spheres join for the live simulation.
        spring.SetExtraColliders(torso);
        spring.Settle(HairSettleSteps, HairSettleDt);
        spring.SetExtraColliders(spheres);
    }

    // The helmet's lower rim by azimuth around the neck axis (inner side): horizontal radius and height from the skull centre.
    static void SampleRim(Collider col, Vector3 centre, Vector3 up, Vector3 ax, Vector3 ay, out float[] rho, out float[] height)
    {
        rho = new float[RimBins];
        height = new float[RimBins];
        for (int k = 0; k < RimBins; k++)
        {
            float a = 2f * Mathf.PI * k / RimBins;
            Vector3 flat = ax * Mathf.Cos(a) + ay * Mathf.Sin(a);
            Vector3 Dir(float e) => flat * Mathf.Cos(e) + up * Mathf.Sin(e);
            bool Hits(float e) => col.Raycast(new Ray(centre, Dir(e)), out _, HelmetReach);
            float lo = float.NaN;
            for (int e = RimTopDeg; e >= RimBottomDeg; e--)
            {
                if (Hits(e * Mathf.Deg2Rad)) lo = e * Mathf.Deg2Rad;
                else if (!float.IsNaN(lo)) break;
            }
            if (float.IsNaN(lo)) { rho[k] = HelmetReach; height[k] = -HelmetReach; continue; } // no helmet this way: no clamp
            float e0 = lo, e1 = lo - Mathf.Deg2Rad; // hit / miss: bisect the edge
            for (int s = 0; s < RimBisect; s++)
            {
                float m = (e0 + e1) * 0.5f;
                if (Hits(m)) e0 = m; else e1 = m;
            }
            col.Raycast(new Ray(centre, Dir(e0)), out var hit, HelmetReach);
            rho[k] = hit.distance * Mathf.Cos(e0);
            height[k] = hit.distance * Mathf.Sin(e0);
        }
    }

    static bool TryBind(SkinnedMeshRenderer smr, string bone, out Matrix4x4 bind) => LegAngles.TryBind(smr, bone, out bind); // one copy of the lookup

    void RebindBones(SkinnedMeshRenderer smr, string piece)
    {
        var srcBones = smr.bones;
        var mapped = new Transform[srcBones.Length];
        for (int i = 0; i < srcBones.Length; i++)
        {
            var src = srcBones[i];
            if (src == null) continue;
            var target = body.Bone(src.name);
            if (target == null)
                Debug.LogError($"HeavyArmour: missing bone '{src.name}' on HumanBody '{body.name}' for piece '{piece}'.");
            mapped[i] = target;
        }
        smr.bones = mapped;

        if (smr.rootBone != null)
        {
            string rootName = smr.rootBone.name;
            var targetRoot = body.Bone(rootName);
            if (targetRoot == null)
                Debug.LogError($"HeavyArmour: missing rootBone '{rootName}' on HumanBody '{body.name}' for piece '{piece}'.");
            else
                smr.rootBone = targetRoot;
        }
        else
        {
            var hips = body.Bone("Hips");
            if (hips != null) smr.rootBone = hips;
        }
    }

    // Material copies, like HumanBody does for skin; freed in OnDestroy.
    // boneWhiteSkirt: a white skirt is the light trim cloth whitened (femenina_faldas.py SKIRT_COLOURS), not the palette's
    // bone white, which read beige on the skirts (D26).
    void ApplyClothTint(SkinnedMeshRenderer smr, Color main, Color trim, bool boneWhiteSkirt = false)
    {
        var mats = smr.sharedMaterials;
        bool changed = false;
        if (boneWhiteSkirt)
            foreach (var m in mats)
                if (m != null && m.name.StartsWith(DecorBordePrefix, StringComparison.OrdinalIgnoreCase)) main = m.GetColor(BaseColorId) * SkirtWhite;
        for (int i = 0; i < mats.Length; i++)
        {
            var mat = mats[i];
            if (mat == null) continue;
            Color tint;
            if (mat.name.StartsWith(DecorBordePrefix, StringComparison.OrdinalIgnoreCase)) tint = trim;
            else if (mat.name.StartsWith(DecorPrefix, StringComparison.OrdinalIgnoreCase)) tint = main;
            else continue;
            var copy = new Material(mat) { name = mat.name + " (tinted)" };
            copy.SetColor(BaseColorId, tint);
            ownedMaterials.Add(copy);
            mats[i] = copy;
            changed = true;
        }
        if (changed) smr.sharedMaterials = mats;
    }

    // Sets the base colour of the worn materials named `material`..., on copies (the imported ones stay).
    public void Dye(GarmentStyles.Part part)
    {
        Dye(part.Material, part.Dye);
        foreach (var smr in renderers)
            foreach (var m in smr != null ? smr.sharedMaterials : Array.Empty<Material>())
            {
                if (m == null || !m.name.StartsWith(part.Material, StringComparison.OrdinalIgnoreCase) || !ownedMaterials.Contains(m)) continue;
                // From the imported values, not the current ones: a garment is dyed again without being rebuilt.
                if (!plainCloth.TryGetValue(m, out var plain)) plainCloth[m] = plain = (m.GetFloat(SmoothnessId), m.GetFloat(BumpScaleId), m.GetTextureScale(BaseMapTexId));
                m.SetFloat(SmoothnessId, plain.smooth * part.Smooth);
                m.SetFloat(BumpScaleId, plain.bump * part.Bump);
                m.SetTextureScale(BaseMapTexId, plain.tiling * part.Weave);
            }
    }

    public void Dye(string material, Color colour)
    {
        foreach (var smr in renderers)
        {
            if (smr == null) continue;
            var mats = smr.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].name.StartsWith(material, StringComparison.OrdinalIgnoreCase)) continue;
                if (ownedMaterials.Contains(mats[i])) { mats[i].SetColor(BaseColorId, colour); continue; } // dyed again: our copy, no new one
                var copy = new Material(mats[i]) { name = mats[i].name };
                copy.SetColor(BaseColorId, colour);
                ownedMaterials.Add(copy);
                mats[i] = copy;
                changed = true;
            }
            if (changed) smr.sharedMaterials = mats;
        }
    }

    public void ClearWorn()
    {
        for (int i = 0; i < ownedMaterials.Count; i++)
            if (ownedMaterials[i] != null) DestroyNow(ownedMaterials[i]);
        ownedMaterials.Clear();
        plainCloth.Clear();
        DropHood();
        if (tuckedHair != null) { DestroyNow(tuckedHair); tuckedHair = null; }
        for (int i = 0; i < renderers.Count; i++)
        {
            var smr = renderers[i];
            if (smr != null && smr.gameObject != null)
            {
                smr.gameObject.SetActive(false);
                DestroyNow(smr.gameObject);
            }
        }
        renderers.Clear();
        for (int i = 0; i < ownedCapsules.Count; i++)
        {
            var capsule = ownedCapsules[i];
            if (capsule != null && capsule.gameObject != null)
            {
                capsule.gameObject.SetActive(false);
                DestroyNow(capsule.gameObject);
            }
        }
        ownedCapsules.Clear();
        limbRadii.Clear();
        for (int i = 0; i < tuckedGarments.Count; i++)
            if (tuckedGarments[i] != null) DestroyNow(tuckedGarments[i]);
        tuckedGarments.Clear();
        softRenderers.Clear();
        fittedParts.Clear();
        cloths.Clear();
        farMeshes.Clear();
        sitKeys.Clear();
        knight.Clear();
        Heel = null;
        if (body != null)
        {
            body.SetStocking(StockingLook.None);
            if (civilTop) body.SetNippleShow(null);
            body.SetUnderStrapsHidden(false);
            body.SetUnderTopHidden(false);
            if (body.Jiggle != null)
            {
                body.Jiggle.SetZoneEnabled(JiggleZone.Bust, !body.Bound);
                body.Jiggle.SetZoneHeld(JiggleZone.Bust, false);
                body.Jiggle.SetZoneSupport(JiggleZone.Bust, body.UnderwearBustSupport);
            }
        }
        civilTop = false;
    }

    void OnDestroy() => ClearWorn();

    // A garment whose waist would come out through the piece worn over it: its vertices as high as that piece go inside it.
    // Measured on both as shaped for this body, in the pose they are put on (the bind pose).
    void TuckUnder(SkinnedMeshRenderer garment, SkinnedMeshRenderer over)
    {
        var hips = body.Bone("Hips");
        if (hips == null || garment.sharedMesh == null || over.sharedMesh == null) return;
        Vector3 Local(SkinnedMeshRenderer smr, Vector3 v) => body.transform.InverseTransformDirection(smr.transform.position + smr.transform.rotation * v - hips.position);
        int rows = Mathf.RoundToInt(2 * TuckReach / TuckRow);
        var inner = new float[TuckBearings, rows];
        for (int b = 0; b < TuckBearings; b++) for (int r = 0; r < rows; r++) inner[b, r] = float.PositiveInfinity;
        int Bearing(Vector3 p) => Mathf.FloorToInt((Mathf.Atan2(p.x, p.z) / (2 * Mathf.PI) + 1f) * TuckBearings) % TuckBearings;
        int Row(Vector3 p) => Mathf.FloorToInt((p.y + TuckReach) / TuckRow);
        var baked = new Mesh();
        over.BakeMesh(baked, true);
        var ov = baked.vertices;
        var tris = IsKnight(over.name) ? Enumerable.Range(0, over.sharedMaterials.Length).Where(i => over.sharedMaterials[i].name.Contains("acero")).SelectMany(i => baked.GetTriangles(i)).ToArray() // not its padded hem, which lies on the skin
            : baked.triangles;
        for (int i = 0; i < ov.Length; i++) ov[i] = Local(over, ov[i]);
        for (int t = 0; t < tris.Length; t += 3)
            for (int u = 0; u <= 4; u += 2) // 6 samples per triangle (vertices + edge midpoints)
                for (int w = 0; w <= 4 - u; w += 2)
                {
                    var p = (ov[tris[t]] * (4 - u - w) + ov[tris[t + 1]] * u + ov[tris[t + 2]] * w) / 4f;
                    int row = Row(p);
                    if (row < 0 || row >= rows) continue;
                    int b = Bearing(p);
                    inner[b, row] = Mathf.Min(inner[b, row], new Vector2(p.x, p.z).magnitude);
                }
        for (int b = 0; b < TuckBearings; b++)
        {
            int low = 0;
            while (low < rows && float.IsInfinity(inner[b, low])) low++;
            for (int k = 1; k <= TuckBelowRows && low < rows && low - k >= 0; k++) inner[b, low - k] = inner[b, low];
        }
        // ...but never into the body (nor a man's arming shirt, which the breastplate brings): the hips', spine's and thighs' skin.
        var outer = new float[TuckBearings, rows];
        foreach (var under in renderers.FindAll(r => r != null && r.name.StartsWith("camisa", StringComparison.Ordinal)).Append(body.SkinRenderer))
        {
            if (under == null || under.sharedMesh == null) continue;
            under.BakeMesh(baked, true);
            var uv = baked.vertices;
            var weights = under.sharedMesh.boneWeights;
            var bones = under.bones;
            var boneOk = new bool[bones.Length];
            for (int b = 0; b < bones.Length; b++)
            {
                string bn = bones[b] != null ? bones[b].name : "";
                boneOk[b] = TuckBones.Any(tb => bn.Contains(tb));
            }
            for (int i = 0; i < uv.Length; i++)
            {
                if (!boneOk[weights[i].boneIndex0]) continue;
                var p = Local(under, uv[i]);
                int row = Row(p), b0 = Bearing(p);
                if (row < 0 || row >= rows) continue;
                for (int db = -1; db <= 1; db++) // the skin is coarser than the grid
                    for (int dr = -1; dr <= 1; dr++)
                        if (row + dr >= 0 && row + dr < rows)
                            outer[(b0 + db + TuckBearings) % TuckBearings, row + dr] = Mathf.Max(outer[(b0 + db + TuckBearings) % TuckBearings, row + dr], new Vector2(p.x, p.z).magnitude);
            }
        }
        garment.BakeMesh(baked, true);
        var gv = baked.vertices;
        var verts = garment.sharedMesh.vertices;
        bool any = false;
        for (int i = 0; i < gv.Length; i++)
        {
            var p = Local(garment, gv[i]);
            int row = Row(p), b = Bearing(p);
            if (row < 0 || row >= rows) continue;
            float limit = Mathf.Min(inner[b, row], Mathf.Min(inner[(b + 1) % TuckBearings, row], inner[(b + TuckBearings - 1) % TuckBearings, row])) - TuckGap;
            limit = Mathf.Max(limit, outer[b, row] + TuckSkinGap);
            float r = new Vector2(p.x, p.z).magnitude;
            if (float.IsInfinity(limit) || r <= limit || r < 0.001f) continue;
            var pushed = new Vector3(p.x * (limit / r - 1f), 0f, p.z * (limit / r - 1f));
            verts[i] += garment.transform.InverseTransformDirection(body.transform.TransformDirection(pushed));
            any = true;
        }
        DestroyNow(baked);
        if (any) ReplaceVertices(garment, verts);
    }

    // The trouser legs under a robe stay inside the capsules its skirt rests on (a straight leg is wider than the calf's and
    // came out through the back of the robe); from the hem down they widen back to their cut.
    void SlimUnder(SkinnedMeshRenderer garment, CapsuleCollider[] legs, float hem)
    {
        var baked = new Mesh();
        garment.BakeMesh(baked, true);
        var gv = baked.vertices;
        DestroyNow(baked);
        var weights = garment.sharedMesh.boneWeights;
        var verts = garment.sharedMesh.vertices;
        for (int i = 0; i < gv.Length; i++)
        {
            var bone = garment.bones[weights[i].boneIndex0]; // the bone that weighs most
            var capsule = Array.Find(legs, c => c.transform.parent == bone);
            if (capsule == null) continue;
            var p = garment.transform.position + garment.transform.rotation * gv[i];
            var a = bone.position;
            var d = 2f * (capsule.transform.position - a); // joint to joint: the capsule sits half way
            var axis = a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude);
            float r = Vector3.Distance(p, axis), limit = capsule.radius - SlimGap;
            if (r <= limit) continue;
            float share = Mathf.InverseLerp(hem - SlimFade, hem, body.transform.InverseTransformPoint(p).y);
            verts[i] += Quaternion.Inverse(garment.transform.rotation) * ((axis - p) * ((1f - limit / r) * share));
        }
        ReplaceVertices(garment, verts);
    }

    void ReplaceVertices(SkinnedMeshRenderer garment, Vector3[] verts)
    {
        var tucked = Instantiate(garment.sharedMesh);
        tucked.name = garment.sharedMesh.name;
        tucked.vertices = verts;
        tuckedGarments.Add(tucked);
        for (int i = 0; i < farMeshes.Count; i++)
            if (farMeshes[i].smr == garment) farMeshes[i] = (garment, tucked, farMeshes[i].far);
        garment.sharedMesh = tucked;
    }

    // The lowest mesh vertex in body space (unscaled bind: the mesh is not skinned here).
    float LowestBind(SkinnedMeshRenderer smr)
    {
        float lo = float.PositiveInfinity;
        if (smr.sharedMesh == null) return lo;
        foreach (var v in smr.sharedMesh.vertices) lo = Mathf.Min(lo, body.transform.InverseTransformPoint(smr.transform.TransformPoint(v)).y);
        return lo;
    }

    // pinAbove: mesh vertices higher than this (body space, bind) stay on the body (libre 0).
    Cloth SetupCloth(SkinnedMeshRenderer smr, CapsuleCollider[] capsules, bool skirt,
        float pinAbove = float.PositiveInfinity, float reach = SkirtMaxDistance, float reachPower = 1f, float solverFrequency = SkirtSolverFrequency)
    {
        var mesh = smr.sharedMesh;
        if (mesh == null) return null;

        // Unity's Cloth.vertices are skinned & blendshaped in smr local space, whereas mesh.vertices are unposed bind positions.
        // Baking once before AddComponent<Cloth> gives exact O(1) hash hits instead of falling back to O(N^2) linear scans.
        SyncShapes(smr, updateDent: false);
        var meshVerts = mesh.vertices;
        var meshColors = mesh.colors;
        var bakedMesh = new Mesh();
        smr.BakeMesh(bakedMesh, false);
        var posedVerts = bakedMesh.vertexCount == meshVerts.Length ? bakedMesh.vertices : meshVerts;
        DestroyNow(bakedMesh);

        var cloth = smr.gameObject.AddComponent<Cloth>();

        var libreArr = new float[meshVerts.Length];
        var libreByPos = new Dictionary<Vector3Int, float>(meshVerts.Length * 2);
        for (int i = 0; i < meshVerts.Length; i++)
        {
            float libre = i < meshColors.Length ? Mathf.Clamp01(meshColors[i].r) : 0f;
            if (pinAbove < float.PositiveInfinity && body.transform.InverseTransformPoint(smr.transform.TransformPoint(meshVerts[i])).y > pinAbove) libre = 0f;
            libreArr[i] = libre;
            var posedKey = QuantizePosition(posedVerts[i]);
            if (!libreByPos.TryGetValue(posedKey, out float prevPosed) || libre > prevPosed)
                libreByPos[posedKey] = libre;
            var bindKey = QuantizePosition(meshVerts[i]);
            if (!libreByPos.TryGetValue(bindKey, out float prevBind) || libre > prevBind)
                libreByPos[bindKey] = libre;
        }

        HashSet<Vector3Int> sleeve = null;
        if (SleeveReach.HasValue)
        {
            sleeve = new HashSet<Vector3Int>();
            var weights = mesh.boneWeights;
            for (int i = 0; i < meshVerts.Length; i++)
            {
                string bone = smr.bones[weights[i].boneIndex0].name;
                if (bone.Contains("Arm") || bone.Contains("Hand"))
                {
                    sleeve.Add(QuantizePosition(posedVerts[i]));
                    sleeve.Add(QuantizePosition(meshVerts[i]));
                }
            }
        }

        const float ClothGridCell = 0.025f;
        Dictionary<Vector3Int, List<int>> spatialGrid = null;
        float LookupNearestLibre(Vector3 pos)
        {
            if (spatialGrid == null)
            {
                spatialGrid = new Dictionary<Vector3Int, List<int>>(posedVerts.Length / 4 + 16);
                for (int k = 0; k < posedVerts.Length; k++)
                {
                    var cell = Vector3Int.FloorToInt(posedVerts[k] / ClothGridCell);
                    if (!spatialGrid.TryGetValue(cell, out var bucket)) spatialGrid[cell] = bucket = new List<int>(8);
                    bucket.Add(k);
                }
            }
            var c = Vector3Int.FloorToInt(pos / ClothGridCell);
            int bestIdx = -1;
            float bestSq = float.PositiveInfinity;
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                        if (spatialGrid.TryGetValue(new Vector3Int(c.x + x, c.y + y, c.z + z), out var bucket))
                            for (int b = 0; b < bucket.Count; b++)
                            {
                                int idx = bucket[b];
                                float sq = (posedVerts[idx] - pos).sqrMagnitude;
                                if (sq < bestSq) { bestSq = sq; bestIdx = idx; }
                            }
            if (bestIdx >= 0) return libreArr[bestIdx];
            return FindNearestLibre(pos, posedVerts, meshColors);
        }

        var clothVerts = cloth.vertices;
        var coeffs = cloth.coefficients;
        for (int i = 0; i < coeffs.Length; i++)
        {
            Vector3 pos = i < clothVerts.Length ? clothVerts[i] : Vector3.zero;
            var qPos = QuantizePosition(pos);
            if (!libreByPos.TryGetValue(qPos, out float libre))
                libre = LookupNearestLibre(pos);

            coeffs[i].maxDistance = skirt ? Mathf.Pow(libre, reachPower) * reach : libre * ClothMaxDistance;
            if (sleeve != null && sleeve.Contains(qPos)) coeffs[i].maxDistance = Mathf.Min(coeffs[i].maxDistance, SleeveReach.Value);
            coeffs[i].collisionSphereDistance = SkirtBackstop;
        }
        cloth.coefficients = coeffs;

        cloth.stretchingStiffness = skirt ? SkirtStretchingStiffness : StretchingStiffness;
        cloth.bendingStiffness = skirt ? SkirtBendingStiffness : BendingStiffness;
        cloth.damping = ClothDamping;
        cloth.friction = ClothFriction;
        cloth.worldVelocityScale = skirt ? SkirtWorldVelocityScale : WorldVelocityScale;
        cloth.worldAccelerationScale = skirt ? SkirtWorldAccelerationScale : WorldAccelerationScale;
        if (skirt)
        {
            cloth.enableContinuousCollision = true;
            cloth.clothSolverFrequency = solverFrequency;
        }
        cloth.externalAcceleration = WindAcceleration;
        cloth.randomAcceleration = WindGust;
        cloth.capsuleColliders = capsules;
        return cloth;
    }

    // The robe's fitted part (libre 0: bodice, collar, upper sleeves, the cord's knot; ~3/4 of its vertices) goes on a plain
    // skinned mesh and only what hangs on the Cloth (with the pinned row it hangs from): the leg and hand capsules pushed
    // pinned bodice particles off their place (holes at the belly, the man's robe opened at the waist) and the solver
    // stepped 21,000 particles. One split per source mesh, shared by every robe worn.
    static readonly Dictionary<Mesh, (Mesh hanging, Mesh fitted)> SplitMeshes = new Dictionary<Mesh, (Mesh, Mesh)>();

    // belts: materials of the belt over the hanging cloth (none: the painted libre alone says what hangs).
    SkinnedMeshRenderer SplitFitted(SkinnedMeshRenderer smr, string[] belts)
    {
        var src = smr.sharedMesh;
        // statics outlive play sessions (no domain reload) but the meshes made at run time do not
        if (!SplitMeshes.TryGetValue(src, out var parts) || parts.hanging == null || parts.fitted == null)
        {
            var verts = src.vertices;
            var colors = src.colors;
            var libre = new float[verts.Length];
            var y = new float[verts.Length]; // body space at bind
            for (int i = 0; i < verts.Length; i++)
            {
                libre[i] = i < colors.Length ? colors[i].r : 0f;
                y[i] = body.transform.InverseTransformPoint(smr.transform.TransformPoint(verts[i])).y;
            }
            // The belt parts what stays from what hangs (author, 2026-11-26): fixed from the belt's middle up, moving from
            // RobeBeltFreeGap under it, a smooth step between hidden by the belt. Pinned cloth in the Cloth was shoved off the
            // body by the hand and thigh capsules (holes at the belly and lower back), and the man's free waist rose over his belt.
            var belt = new bool[verts.Length];
            float beltLo = float.PositiveInfinity, beltHi = float.NegativeInfinity;
            var mats = smr.sharedMaterials;
            for (int sub = 0; sub < src.subMeshCount && sub < mats.Length; sub++)
            {
                if (mats[sub] == null || !Array.Exists(belts, m => mats[sub].name.Contains(m))) continue;
                foreach (int v in src.GetTriangles(sub))
                {
                    belt[v] = true;
                    if (libre[v] > 0f) continue; // a cord's hanging tassels
                    beltLo = Mathf.Min(beltLo, y[v]);
                    beltHi = Mathf.Max(beltHi, y[v]);
                }
            }
            if (beltLo < beltHi)
            {
                float pinAbove = 0.5f * (beltLo + beltHi), freeBelow = beltLo - RobeBeltFreeGap;
                var weights = src.boneWeights;
                for (int i = 0; i < verts.Length; i++)
                {
                    if (belt[i] || IsArmBone(smr.bones[weights[i].boneIndex0])) continue; // the sleeves keep swinging
                    libre[i] = y[i] > pinAbove ? 0f
                        : Mathf.Max(libre[i], RobeBeltLibre * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pinAbove, freeBelow, y[i])));
                }
            }
            var libreByPos = new Dictionary<Vector3Int, float>(verts.Length); // welded as Cloth welds (SetupCloth)
            for (int i = 0; i < verts.Length; i++)
            {
                var key = QuantizePosition(verts[i]);
                if (!libreByPos.TryGetValue(key, out float prev) || libre[i] > prev) libreByPos[key] = libre[i];
            }
            bool Free(int v) => libreByPos[QuantizePosition(verts[v])] > 0f;
            var hanging = new List<int>[src.subMeshCount];
            var fitted = new List<int>[src.subMeshCount];
            for (int sub = 0; sub < src.subMeshCount; sub++)
            {
                hanging[sub] = new List<int>();
                fitted[sub] = new List<int>();
                var tris = src.GetTriangles(sub);
                for (int k = 0; k < tris.Length; k += 3)
                {
                    var to = Free(tris[k]) || Free(tris[k + 1]) || Free(tris[k + 2]) ? hanging[sub] : fitted[sub];
                    to.Add(tris[k]); to.Add(tris[k + 1]); to.Add(tris[k + 2]);
                }
            }
            var hangingColors = (Color[])colors.Clone(); // the Cloth reads libre from the vertex colour (SetupCloth)
            for (int i = 0; i < hangingColors.Length; i++) hangingColors[i].r = libre[i];
            parts = (SubMesh(src, hanging, "_tela", hangingColors), SubMesh(src, fitted, "_fijo"));
            SplitMeshes[src] = parts;
        }
        smr.sharedMesh = parts.hanging;

        var go = new GameObject(smr.name + "_fijo") { layer = smr.gameObject.layer };
        var t = go.transform;
        t.SetParent(smr.transform.parent, false);
        t.localPosition = smr.transform.localPosition;
        t.localRotation = smr.transform.localRotation;
        t.localScale = smr.transform.localScale;
        var part = go.AddComponent<SkinnedMeshRenderer>();
        part.bones = smr.bones;
        part.rootBone = smr.rootBone;
        part.sharedMesh = parts.fitted;
        part.sharedMaterials = smr.sharedMaterials;
        part.shadowCastingMode = smr.shadowCastingMode;
        part.receiveShadows = smr.receiveShadows;
        body.SetOffscreenSkinning(part);
        return part;
    }

    // The triangles given (per submesh) of src as a mesh of their own: every vertex channel, weights and blend shape kept.
    public static Mesh SubMesh(Mesh src, List<int>[] tris, string suffix, Color[] colors = null)
    {
        var index = new Dictionary<int, int>();
        var order = new List<int>();
        foreach (var list in tris)
            foreach (int v in list)
                if (!index.ContainsKey(v)) { index[v] = order.Count; order.Add(v); }
        T[] Pick<T>(T[] all)
        {
            var picked = new T[order.Count];
            for (int i = 0; i < picked.Length; i++) picked[i] = all[order[i]];
            return picked;
        }

        var mesh = new Mesh
        {
            name = src.name + suffix,
            indexFormat = order.Count > ushort.MaxValue ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16,
        };
        mesh.vertices = Pick(src.vertices);
        if (src.normals.Length > 0) mesh.normals = Pick(src.normals);
        if (src.tangents.Length > 0) mesh.tangents = Pick(src.tangents);
        colors ??= src.colors;
        if (colors.Length > 0) mesh.colors = Pick(colors);
        var uvs = new List<Vector4>();
        for (int ch = 0; ch < 8; ch++)
        {
            src.GetUVs(ch, uvs);
            if (uvs.Count > 0) mesh.SetUVs(ch, Pick(uvs.ToArray()));
        }
        mesh.boneWeights = Pick(src.boneWeights);
        mesh.bindposes = src.bindposes;
        mesh.subMeshCount = tris.Length;
        for (int sub = 0; sub < tris.Length; sub++)
            mesh.SetTriangles(tris[sub].ConvertAll(v => index[v]), sub);
        var dv = new Vector3[src.vertexCount];
        var dn = new Vector3[src.vertexCount];
        var dt = new Vector3[src.vertexCount];
        for (int shape = 0; shape < src.blendShapeCount; shape++)
            for (int frame = 0; frame < src.GetBlendShapeFrameCount(shape); frame++)
            {
                src.GetBlendShapeFrameVertices(shape, frame, dv, dn, dt);
                mesh.AddBlendShapeFrame(src.GetBlendShapeName(shape), src.GetBlendShapeFrameWeight(shape, frame), Pick(dv), Pick(dn), Pick(dt));
            }
        mesh.RecalculateBounds();
        return mesh;
    }

    static bool IsArmBone(Transform bone) =>
        bone != null && (bone.name.Contains("Shoulder") || bone.name.Contains("Arm") || bone.name.Contains("Hand")
            || bone.name.Contains("Thumb") || bone.name.Contains("Index") || bone.name.Contains("Middle") || bone.name.Contains("Ring") || bone.name.Contains("Little"));

    static Vector3Int QuantizePosition(Vector3 p) =>
        new Vector3Int(
            Mathf.RoundToInt(p.x * PositionWeldGrid),
            Mathf.RoundToInt(p.y * PositionWeldGrid),
            Mathf.RoundToInt(p.z * PositionWeldGrid));

    static float FindNearestLibre(Vector3 pos, Vector3[] meshVerts, Color[] meshColors)
    {
        if (meshVerts == null || meshVerts.Length == 0 || meshColors == null || meshColors.Length == 0)
            return 0f;
        int bestIndex = 0;
        float bestDistSq = float.PositiveInfinity;
        for (int i = 0; i < meshVerts.Length; i++)
        {
            float d = (meshVerts[i] - pos).sqrMagnitude;
            if (d < bestDistSq)
            {
                bestDistSq = d;
                bestIndex = i;
            }
        }
        return bestIndex < meshColors.Length ? Mathf.Clamp01(meshColors[bestIndex].r) : 0f;
    }

    CapsuleCollider[] BuildThighColliders()
    {
        var list = new List<CapsuleCollider>(2);
        foreach (var side in Sides)
        {
            var capsule = AddLegCapsule(list, side + "UpperLeg", side + "LowerLeg", side + "ThighCollider", ThighColliderRadius);
            if (capsule == null) continue;
            // From the hip joint down: its round top over the joint pushed the sash's pinned band out at the sides (striped).
            capsule.height -= ThighColliderRadius;
            capsule.center = new Vector3(0f, 0.5f * ThighColliderRadius, 0f);
        }
        return list.ToArray();
    }

    // Thigh and shin per leg (a long skirt reaches the shins), measured as the arms' on the skin and the plates worn over it:
    // the cuisse and knee cop on the thigh, the greave and lower knee lames on the shin (the author, 2026-11-23: the cloth
    // collides with the skin, the armour and the civilian clothes).
    CapsuleCollider[] BuildSkirtLegColliders(List<(Vector3[] world, BoneWeight[] weights, Transform[] bones, float quantile)> baked, float margin)
    {
        var list = new List<CapsuleCollider>(4);
        foreach (var side in Sides)
        {
            AddMeasuredCapsule(list, baked, side + "UpperLeg", side + "LowerLeg", side + "ThighCollider", margin, b => b == side + "UpperLeg");
            AddMeasuredCapsule(list, baked, side + "LowerLeg", side + "Foot", side + "ShinCollider", margin, b => b == side + "LowerLeg");
        }
        return list.ToArray();
    }

    // Forearm (LowerArm to Hand) and hand (Hand to the middle finger's second joint) per side, so the hands at the sides and
    // swinging never go through the skirts (book 19). Radius as the legs': what the cloth touches, measured on this body in its
    // pose now: the median distance of the skin (or of a plate over it, the bracer) from the bone segment, + SkirtLegMargin.
    CapsuleCollider[] BuildSkirtArmColliders(List<(Vector3[] world, BoneWeight[] weights, Transform[] bones, float quantile)> baked, float margin)
    {
        var list = new List<CapsuleCollider>(4);
        foreach (var side in Sides)
        {
            AddMeasuredCapsule(list, baked, side + "LowerArm", side + "Hand", side + "ForearmCollider", margin, b => b == side + "LowerArm");
            AddMeasuredCapsule(list, baked, side + "Hand", side + "MiddleIntermediate", side + "HandCollider", margin,
                b => b == side + "Hand" || (b.StartsWith(side) && (b.Contains("Thumb") || b.Contains("Index") || b.Contains("Middle") || b.Contains("Ring") || b.Contains("Little"))));
        }
        return list.ToArray();
    }

    // The skin (first) and every piece that is not cloth, baked in the pose now, in world space, with their weights and bones.
    List<(Vector3[] world, BoneWeight[] weights, Transform[] bones, float quantile)> BakeWorn()
    {
        var baked = new List<(Vector3[] world, BoneWeight[] weights, Transform[] bones, float quantile)>();
        var mesh = new Mesh();
        var skins = new List<SkinnedMeshRenderer> { body.SkinRenderer };
        foreach (var r in renderers)
            if (r != null && r.GetComponent<Cloth>() == null && !fittedParts.Contains(r)
                && !r.name.StartsWith(KnightLegs, StringComparison.Ordinal)
                && !r.name.StartsWith(WarriorLegs, StringComparison.Ordinal)) skins.Add(r); // (their tassets hang over the skirt/strips: measured, they held it out)
        foreach (var smr in skins)
        {
            var v = BakeWorldPositions(smr, mesh);
            if (v == null) continue;
            // The skin and civil cloth (trousers) by their median: a trouser leg flares at its hem and with the plates'
            // quantile the mage robe's shin capsule came out 100 mm, wider than the robe over it (it bunched at the hips).
            // Tried the plates' quantile for the skin again (2026-11-26): kit skirts no better, the man's hands worse.
            float q = smr == body.SkinRenderer || softRenderers.Contains(smr) ? 0.5f : PlateRadiusQuantile;
            baked.Add((v, smr.sharedMesh.boneWeights, smr.bones, q));
        }
        DestroyNow(mesh);
        return baked;
    }

    static Vector3[] BakeWorldPositions(SkinnedMeshRenderer smr, Mesh scratch)
    {
        if (smr == null || smr.sharedMesh == null) return null;
        smr.BakeMesh(scratch, true);
        var v = scratch.vertices;
        var tr = smr.transform;
        var at = tr.position; // asked once: per vertex it was most of the time a change of clothes took
        var turn = tr.rotation;
        for (int i = 0; i < v.Length; i++) v[i] = at + turn * v[i];
        return v;
    }

    void AddMeasuredCapsule(List<CapsuleCollider> list, List<(Vector3[] world, BoneWeight[] weights, Transform[] bones, float quantile)> baked,
        string fromBone, string toBone, string colliderName, float margin, Func<string, bool> onPart)
    {
        var from = body.Bone(fromBone);
        var to = body.Bone(toBone);
        if (from == null || to == null) return;
        float radius = MeasuredRadius(baked, from, to, onPart);
        if (radius <= 0f) return;
        var capsule = AddLegCapsule(list, fromBone, toBone, colliderName, radius + margin);
        if (capsule != null) limbRadii[capsule] = radius;
    }

    float MeasuredRadius(List<(Vector3[] world, BoneWeight[] weights, Transform[] bones, float quantile)> baked, Transform from, Transform to, Func<string, bool> onPart)
    {
        Vector3 a = from.position, d = to.position - a;
        float radius = 0f;
        for (int m = 0; m < baked.Count; m++)
        {
            var (world, weights, bones, quantile) = baked[m];
            var dist = new List<float>();
            var counts = Array.ConvertAll(bones, bone => bone != null && onPart(bone.name)); // once per bone: a name is a new string each time
            for (int i = 0; i < world.Length && i < weights.Length; i++)
            {
                if (!counts[weights[i].boneIndex0]) continue; // the bone that weighs most
                float u = Mathf.Clamp01(Vector3.Dot(world[i] - a, d) / Mathf.Max(1e-8f, d.sqrMagnitude));
                dist.Add(Vector3.Distance(world[i], a + d * u));
            }
            if (dist.Count == 0 || (m > 0 && dist.Count < ArmPlateMinVertices)) continue; // m 0 is the skin
            dist.Sort();
            radius = Mathf.Max(radius, dist[(int)(dist.Count * quantile)]);
        }
        return radius;
    }

    static readonly string[] Sides = { "Left", "Right" };

    // A capsule from one joint to the next, child of the first.
    CapsuleCollider AddLegCapsule(List<CapsuleCollider> list, string fromBone, string toBone, string colliderName, float radius)
    {
        var from = body.Bone(fromBone);
        var to = body.Bone(toBone);
        if (from == null || to == null) return null;

        var go = new GameObject(colliderName);
        go.layer = IgnoreRaycastLayer;
        var t = go.transform;
        t.SetParent(from, false);

        Vector3 localEnd = from.InverseTransformPoint(to.position);
        float segmentLength = localEnd.magnitude;
        t.localPosition = localEnd * 0.5f;
        t.localRotation = segmentLength > 1e-5f ? Quaternion.FromToRotation(Vector3.up, localEnd) : Quaternion.identity;
        t.localScale = Vector3.one;

        var capsule = go.AddComponent<CapsuleCollider>();
        capsule.isTrigger = true;
        capsule.direction = 1; // Y-axis aligned from joint to joint
        capsule.center = Vector3.zero;
        capsule.radius = radius;
        capsule.height = segmentLength + 2f * radius;
        ownedCapsules.Add(capsule);
        list.Add(capsule);
        return capsule;
    }

    // A man's piece from the Blender workshop carries only Weight_Heavy and Muscle_High (and Sentada): each body key it lacks
    // pushes the proxy key that covers it. Factors = the proxy's push per unit of the key's, p10 over the key's moving vertices
    // (measured on humano_m 2026-12-08: belly 1.28, arms 0.70, thighs 0.87, hips 1.09, glutes 1.38, waist 1.17, shoulders ~0.5).
    static readonly (string key, string proxy, float factor)[] MaleKeyProxies =
    {
        ("Belly_Big", "Weight_Heavy", 0.78f), ("Thighs_Thick", "Weight_Heavy", 1.15f), ("Hips_Wide", "Weight_Heavy", 0.92f),
        ("Glutes_Big", "Weight_Heavy", 0.72f), ("Waist_Wide", "Weight_Heavy", 0.85f),
    };

    // Arms and shoulders are copied from the skin instead: his Muscle_High is a doubled deltoid, so pushing it for Arms_Thick
    // ballooned the sleeves' and capelet's shoulder tips (author 2026-12-08). Torso and leg keys keep the proxies: a skirt
    // between the legs would tear at the centre if it followed the nearest thigh.
    static readonly string[] MaleCopiedKeys = { "Arms_Thick", "Shoulders_Wide" };
    const int CopyNearest = 6;            // skin vertices whose deltas a piece vertex averages (inverse distance)
    const float CopyCell = 0.03f;         // m: grid cell of the skin search
    static readonly Dictionary<(Mesh, string, int), Mesh> copiedKeyMeshes = new();

    sealed class SkinKeyCache
    {
        public Vector3[] Vertices;
        public Dictionary<Vector3Int, List<int>> Grid;
        public readonly Dictionary<string, Vector3[]> Deltas = new Dictionary<string, Vector3[]>(StringComparer.Ordinal);
    }

    static readonly Dictionary<Mesh, SkinKeyCache> skinKeyCaches = new Dictionary<Mesh, SkinKeyCache>();

    static SkinKeyCache GetSkinKeyCache(Mesh skinMesh, string[] keys)
    {
        if (!skinKeyCaches.TryGetValue(skinMesh, out var cache) || cache == null)
        {
            var sv = skinMesh.vertices;
            var grid = new Dictionary<Vector3Int, List<int>>(sv.Length / 4 + 32);
            for (int i = 0; i < sv.Length; i++)
            {
                var c = Vector3Int.FloorToInt(sv[i] / CopyCell);
                if (!grid.TryGetValue(c, out var l)) grid[c] = l = new List<int>(8);
                l.Add(i);
            }
            cache = new SkinKeyCache { Vertices = sv, Grid = grid };
            skinKeyCaches[skinMesh] = cache;
        }
        Vector3[] dummy = null;
        for (int k = 0; k < keys.Length; k++)
        {
            string key = keys[k];
            if (cache.Deltas.ContainsKey(key)) continue;
            int s = skinMesh.GetBlendShapeIndex(key);
            if (s < 0) continue;
            var sd = new Vector3[cache.Vertices.Length];
            dummy ??= new Vector3[cache.Vertices.Length];
            skinMesh.GetBlendShapeFrameVertices(s, skinMesh.GetBlendShapeFrameCount(s) - 1, sd, dummy, dummy);
            cache.Deltas[key] = sd;
        }
        return cache;
    }

    // The piece's mesh plus a key for each of `keys` it lacks: each vertex moves as the skin vertices nearest it in the bind pose.
    // Only workshop pieces (they carry Muscle_High) without Cloth; one copy per piece and body model, shared by every adventurer.
    static Mesh WithCopiedKeys(Mesh mesh, SkinnedMeshRenderer smr, SkinnedMeshRenderer skin, string[] keys)
    {
        var skinMesh = skin.sharedMesh;
        if (mesh == null || skinMesh == null || mesh.GetBlendShapeIndex("Muscle_High") < 0 || smr.GetComponent<Cloth>() != null) return mesh;
        int missingCount = 0;
        for (int k = 0; k < keys.Length; k++)
            if (mesh.GetBlendShapeIndex(keys[k]) < 0 && skinMesh.GetBlendShapeIndex(keys[k]) >= 0) missingCount++;
        if (missingCount == 0) return mesh;
        var cacheKey = (mesh, skinMesh.name, skinMesh.vertexCount);
        if (copiedKeyMeshes.TryGetValue(cacheKey, out var done) && done != null) return done;

        var skinCache = GetSkinKeyCache(skinMesh, keys);
        var sv = skinCache.Vertices;
        var grid = skinCache.Grid;

        // piece mesh space -> skin mesh space through a bone both share (the identity when both came from the same rig)
        Matrix4x4 toSkin = Matrix4x4.identity;
        int b = Array.FindIndex(smr.bones, t => t != null && Array.IndexOf(skin.bones, t) >= 0);
        if (b >= 0) toSkin = skinMesh.bindposes[Array.IndexOf(skin.bones, smr.bones[b])].inverse * mesh.bindposes[b];
        var fromSkin = toSkin.inverse;

        var pv = mesh.vertices;
        var nearIdx = new int[pv.Length * CopyNearest];
        var nearW = new float[pv.Length * CopyNearest];
        var nearLen = new int[pv.Length];
        var topD = new float[CopyNearest];
        var topI = new int[CopyNearest];

        for (int v = 0; v < pv.Length; v++)
        {
            var p = toSkin.MultiplyPoint3x4(pv[v]);
            var c = Vector3Int.FloorToInt(p / CopyCell);
            int count = 0;
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                        if (grid.TryGetValue(new Vector3Int(c.x + x, c.y + y, c.z + z), out var l))
                            for (int li = 0; li < l.Count; li++)
                            {
                                int i = l[li];
                                float d = (sv[i] - p).sqrMagnitude;
                                if (count < CopyNearest)
                                {
                                    int ins = count++;
                                    while (ins > 0 && d < topD[ins - 1])
                                    {
                                        topD[ins] = topD[ins - 1];
                                        topI[ins] = topI[ins - 1];
                                        ins--;
                                    }
                                    topD[ins] = d;
                                    topI[ins] = i;
                                }
                                else if (d < topD[CopyNearest - 1])
                                {
                                    int ins = CopyNearest - 1;
                                    while (ins > 0 && d < topD[ins - 1])
                                    {
                                        topD[ins] = topD[ins - 1];
                                        topI[ins] = topI[ins - 1];
                                        ins--;
                                    }
                                    topD[ins] = d;
                                    topI[ins] = i;
                                }
                            }
            nearLen[v] = count;
            int baseOff = v * CopyNearest;
            for (int k = 0; k < count; k++)
            {
                nearIdx[baseOff + k] = topI[k];
                nearW[baseOff + k] = 1f / (Mathf.Sqrt(topD[k]) + 1e-4f);
            }
        }

        var copy = UnityEngine.Object.Instantiate(mesh);
        copy.name = mesh.name;
        for (int ki = 0; ki < keys.Length; ki++)
        {
            string key = keys[ki];
            if (mesh.GetBlendShapeIndex(key) >= 0 || !skinCache.Deltas.TryGetValue(key, out var sd)) continue;
            var delta = new Vector3[pv.Length];
            for (int v = 0; v < pv.Length; v++)
            {
                int count = nearLen[v];
                if (count == 0) continue;
                int baseOff = v * CopyNearest;
                Vector3 sum = Vector3.zero;
                float wsum = 0f;
                for (int k = 0; k < count; k++)
                {
                    float w = nearW[baseOff + k];
                    sum += w * sd[nearIdx[baseOff + k]];
                    wsum += w;
                }
                if (wsum > 0f) delta[v] = fromSkin.MultiplyVector(sum / wsum);
            }
            copy.AddBlendShapeFrame(key, 100f, delta, null, null);
        }
        foreach (var gone in copiedKeyMeshes.Where(e => e.Key.Item1 == null).ToList()) // a per-figure source (a tucked copy) died with its figure
        {
            UnityEngine.Object.Destroy(gone.Value);
            copiedKeyMeshes.Remove(gone.Key);
        }
        copiedKeyMeshes[cacheKey] = copy;
        return copy;
    }

    // A woman's workshop piece carries Weight_Heavy, Weight_Thin, Hips_Wide and the Bust chain, no Muscle_High: arms and
    // shoulders push Weight_Heavy too. Measured the same way on humano_f 2026-12-08 (Weight_Heavy per unit, p10: belly 1.56,
    // thighs 1.52, glutes 1.38, waist 1.59, arms 0.68; shoulders' p10 is 0.12, so the median 0.54 as for the man).
    // Waist_Narrow pulls the skin in and needs none.
    static readonly (string key, string proxy, float factor)[] FemaleKeyProxies =
    {
        ("Belly_Big", "Weight_Heavy", 0.64f), ("Thighs_Thick", "Weight_Heavy", 0.66f), ("Glutes_Big", "Weight_Heavy", 0.73f),
        ("Waist_Wide", "Weight_Heavy", 0.63f), ("Arms_Thick", "Weight_Heavy", 1.47f), ("Shoulders_Wide", "Weight_Heavy", 1.85f),
    };

    public void SyncShapes() => SyncShapes(null, updateDent: true);

    void SyncShapes(SkinnedMeshRenderer only, bool updateDent)
    {
        if (body == null) return;
        var src = body.SkinRenderer;
        if (src == null || src.sharedMesh == null) return;

        var srcMesh = src.sharedMesh;
        int srcCount = srcMesh.blendShapeCount;
        var weights = new Dictionary<string, float>(srcCount, StringComparer.Ordinal);
        for (int i = 0; i < srcCount; i++)
            weights[srcMesh.GetBlendShapeName(i)] = src.GetBlendShapeWeight(i);

        void SyncOne(SkinnedMeshRenderer smr)
        {
            if (smr == null || smr.sharedMesh == null) return;
            if (!body.Female) KeyFromSkin(smr, src);
            var mesh = smr.sharedMesh;
            int count = mesh.blendShapeCount;
            for (int i = 0; i < count; i++)
            {
                string shapeName = mesh.GetBlendShapeName(i);
                if (weights.TryGetValue(shapeName, out float w))
                    smr.SetBlendShapeWeight(i, w);
            }
            // A piece with the body's own waist key was made with all of them: one it lacks does not reach it (thick arms
            // swelled the school skirt out through the vest). His pieces get that key copied above, so they always go on.
            if (body.Female && mesh.GetBlendShapeIndex("Waist_Wide") >= 0) return;
            ProxyMissingKeys(smr, mesh, weights, body.Female ? FemaleKeyProxies : MaleKeyProxies);
        }

        if (only != null) SyncOne(only);
        else
            for (int rIdx = 0; rIdx < renderers.Count; rIdx++)
                SyncOne(renderers[rIdx]);
        if (updateDent) body.UpdateStockingDent();
    }

    // His piece takes the copied keys; farMesh receives its copied keys lazily in SetFar(true) so counter equip stays fast.
    void KeyFromSkin(SkinnedMeshRenderer smr, SkinnedMeshRenderer skin)
    {
        var keyed = WithCopiedKeys(smr.sharedMesh, smr, skin, MaleCopiedKeys);
        if (keyed == smr.sharedMesh) return;
        int i = farMeshes.FindIndex(e => e.smr == smr);
        if (i >= 0) farMeshes[i] = (smr, WithCopiedKeys(farMeshes[i].near, smr, skin, MaleCopiedKeys), farMeshes[i].far);
        smr.sharedMesh = keyed;
    }

    // The proxy key grows by the largest lacking key it covers (they swell different places: a sum would balloon the cloth).
    static void ProxyMissingKeys(SkinnedMeshRenderer smr, Mesh mesh, Dictionary<string, float> weights,
        (string key, string proxy, float factor)[] proxies)
    {
        foreach (string proxy in new[] { "Weight_Heavy", "Muscle_High" })
        {
            int p = mesh.GetBlendShapeIndex(proxy);
            if (p < 0) continue;
            float extra = 0f;
            foreach (var (key, to, factor) in proxies)
                if (to == proxy && mesh.GetBlendShapeIndex(key) < 0 && weights.TryGetValue(key, out float w) && w > 0f)
                    extra = Mathf.Max(extra, w * factor);
            if (extra > 0f) smr.SetBlendShapeWeight(p, Mathf.Min(100f, (weights.TryGetValue(proxy, out float own) ? own : 0f) + extra));
        }
    }

    public void SetVisible(bool on)
    {
        for (int i = 0; i < renderers.Count; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = on;
        }
    }

    public void SetClothActive(bool on)
    {
        for (int i = 0; i < cloths.Count; i++)
        {
            var c = cloths[i];
            if (c == null) continue;
            c.enabled = on;
            if (on) c.ClearTransformMotion();
        }
    }

    // The figure is far enough for the pieces' far meshes (skinning and blend shapes cost by vertex), or near again.
    public void SetFar(bool far)
    {
        for (int idx = 0; idx < farMeshes.Count; idx++)
        {
            var (smr, near, farMesh) = farMeshes[idx];
            if (smr == null) continue;
            if (far && body != null && !body.Female && body.SkinRenderer != null && farMesh != null)
            {
                var keyedFar = WithCopiedKeys(farMesh, smr, body.SkinRenderer, MaleCopiedKeys);
                if (keyedFar != farMesh)
                {
                    farMesh = keyedFar;
                    farMeshes[idx] = (smr, near, farMesh);
                }
            }
            var mesh = far ? farMesh : near;
            if (smr.sharedMesh == mesh) continue;
            var weights = new float[Mathf.Min(mesh.blendShapeCount, smr.sharedMesh != null ? smr.sharedMesh.blendShapeCount : 0)]; // both have the same shapes in the same order
            for (int i = 0; i < weights.Length; i++) weights[i] = smr.GetBlendShapeWeight(i);
            smr.sharedMesh = mesh;
            for (int i = 0; i < weights.Length; i++) smr.SetBlendShapeWeight(i, weights[i]);
        }
    }

    // As SetClothActive, without the jump between the swinging cloth and the skinned one.
    public void FadeCloth(bool on)
    {
        foreach (var c in cloths)
            if (c != null) c.SetEnabledFading(on, ClothFadeSeconds);
    }

    public void ResetCloth()
    {
        for (int i = 0; i < cloths.Count; i++)
        {
            if (cloths[i] != null)
                cloths[i].ClearTransformMotion();
        }
    }

    static void DestroyNow(UnityEngine.Object obj)
    {
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }
}
