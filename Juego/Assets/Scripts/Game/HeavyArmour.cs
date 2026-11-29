using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Equips the modular heavy plate armour FBX kit onto a VRoid HumanBody (the _m kit on men, the _f kit on women), binding all
// pieces to its skeleton, syncing body creator blend shapes, tinting the hanging cloth from the 7-colour palette, and running
// Unity Cloth on the hanging cloth (men: sash and tassets; women: the cloth skirts).
public sealed class HeavyArmour : MonoBehaviour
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
    const float FaldarTopRadius = 0.16f; // top sphere radius of the tapered faldar cone on Hips (m)
    const float FaldarTopOffsetY = 0.04f; // vertical offset above Hips for FaldarTop sphere collider (m)
    const float FaldarBottomRadius = 0.19f; // bottom sphere radius of the tapered faldar cone on Hips (m)
    const float FaldarBottomOffsetY = -0.10f; // vertical offset below Hips for FaldarBottom sphere collider (m)

    // Women's cloth skirts (book 18, measured in Blender on humano_f with its walk simulation).
    static readonly string[] RobeBeltMaterials = { "cordon", "cuero", "faja" }; // tunica_maga.py belts: woman's cord, man's leather, the sash
    const float RobeBeltFreeGap = 0.005f; // m under the belt where the robe's skirt moves (author: «a 5 mm del cinturón que la tela se mueva»)
    const float RobeBeltLibre = 0.18f; // libre there at least: 0.4 x 0.18^1.5 = 3 cm of swing just under the belt, the Blender ramp below
    const float RobeLegMargin = 0.025f; // the mage robe's (loose): hem particles riding a stepping leg sank 12-37 mm into the limb with 0.01 at 960 Hz (10-22 with this; 0.035 left 1-2 and pushed 37-42 pinned particles off their place)
    public const float SkirtLegMargin = 0.01f; // extra capsule radius: with none, 1-2 long-skirt vertices slipped >1 cm into a leg in 2 frames at a run or dash
    const float SkirtMaxDistance = 0.15f; // free (libre = 1) hem vertices swing at most this far from their skinned place (m)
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
    static readonly string[] RigidBustPieces = { BustBar.ClosedPlate };
    // The half cup holds the bust from below: no up-and-down bounce, only a small quick wobble (BodyJiggle held zone).
    static readonly string[] HeldBustPieces = { BustBar.HalfCup };
    static readonly string[] MaleClothPieces = { "faja", "faldon", RobePiece };
    static readonly string[] FemaleClothPieces = { "falda_tela", "falda_larga", UniformSkirtPiece, RobePiece };

    // The Common mage tunic (tunica_maga.py, seed 0 of each sex for now): Cloth light armour over the civil clothes, its skirt
    // and bell sleeves on the skirts' recipe (book 19) for both sexes; colour baked into its maps (no palette tint yet).
    public const string RobePiece = "tunica_maga";
    const float RobeNipple = 0.3f; // tunica_maga.py BASE["nipple"]: a secret stat, as the uniform top's

    // Civil 3D garments (the school uniform, GarmentStyles.Piece) worn with or instead of the kit; never tinted from the
    // palette. The skirt is the uniform's own navy twill with a light trim (uniforme_falda_f.py: at.PALETTE "azul marino").
    const string UniformSkirtPiece = "uniforme_falda";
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
    static readonly string[] HairSettlePieces = { BustBar.ClosedPlate, BustBar.HalfCup, BustBar.Corset };
    static readonly string[] HairPlatePieces = Concat(HairSettlePieces, new[] { "hombreras" });
    const float HairPlateRadius = 0.05f; // sphere radius (m); centred this far inside the surface
    const float HairPlateGap = 0.015f; // hair joints rest this far off the plate (m); the per-lock hitRadius (up to 3 cm) is not added
    const float HairPlateTop = 0.03f; // first row this far above the Neck joint (m): the gorget's top
    const float HairPlateStep = 0.06f; // rows every 6 cm down the back...
    const int HairPlateRows = 9; // ...to the middle of the back
    const int HairPlateBearings = 12; // around the body, every 30 deg
    const float HairPlateReach = 0.4f; // rays start this far out from the neck axis (m)
    const int HairSettleSteps = 90; // 3 s at 30 Hz: the hair comes to rest on the plates at Equip
    const float HairSettleDt = 1f / 30f;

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

    // The real limb a measured cloth capsule stands for (skin, or the plate over it), without the capsule's margin.
    public float LimbRadius(CapsuleCollider capsule) => limbRadii.TryGetValue(capsule, out float r) ? r : capsule.radius - SkirtLegMargin;
    readonly HashSet<SkinnedMeshRenderer> fittedParts = new HashSet<SkinnedMeshRenderer>(); // the robe's part off the Cloth: not a plate either
    readonly List<Cloth> cloths = new List<Cloth>();
    readonly List<Material> ownedMaterials = new List<Material>(); // tinted copies, freed with the armour
    Mesh tuckedHair; // the body's hair mesh squashed under the helmet, freed with the armour
    // kind: 0 Sit_, 1 Knee_, 2 Elbow_ (JointKeyPrefixes)
    readonly List<(SkinnedMeshRenderer smr, int key, int side, int kind)> sitKeys = new List<(SkinnedMeshRenderer, int, int, int)>();
    static readonly string[] JointKeyPrefixes = { "Sit_", "Knee_", "Elbow_" };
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
    };

    // The heel pose of the boots this kit put on, or null when they are flat (or no boots were built).
    public (float footDeg, float hipLift)? Heel { get; private set; }

    // Inventory preview: while set, Equip builds only the kit pieces (names as in PieceNames) it accepts. Always cleared after use.
    public static System.Func<string, bool> PieceFilter;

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

    void Build(HumanBody targetBody, int seed, string[] civil, bool kit)
    {
        body = targetBody;
        renderers.Clear();
        softRenderers.Clear();
        fittedParts.Clear();
        limbRadii.Clear();
        cloths.Clear();
        Heel = null;

        int paletteIndex = new System.Random(seed).Next(Palette.Length);
        var (mainTint, trimTint) = Palette[paletteIndex];

        bool female = body.Female;
        string suffix = female ? FemaleSuffix : MaleSuffix;
        Lower lower = LowerFor(seed, female);
        var pieces = !kit ? Array.Empty<string>() : female ? Concat(FemalePieceNames, LowerPieces(lower)) : PieceNames;
        if (female) pieces = Array.ConvertAll(pieces, p => p == BustBar.ClosedPlate ? BustBar.TorsoPiece(body.BustBarValue, body.Bound) : p);
        // Big-bust plates (half cup, corset) leave the bust to what is worn under them: with no civilian top that was the bra and a
        // bare belly (author, 2026-11-28: not that open). The arming bodice covers bust and torso; the bare one stays a very rare roll.
        if (female && kit && civil.Length == 0 && Array.IndexOf(pieces, BustBar.ClosedPlate) < 0
            && new System.Random(seed ^ BareCorsetSalt).Next(BareCorsetOneIn) != 0)
            pieces = Concat(pieces, new[] { ArmingBodice });
        int kitCount = pieces.Length;
        pieces = Concat(pieces, civil);
        string under = female ? body.Underwear?.Piece : null; // 3D underwear over its painted fallback (banador_f.py)
        // Not under the arming bodice: a swimsuit's neck and straps showed at its neck and armholes; the painted bottom is enough there.
        if (!string.IsNullOrEmpty(under) && Array.IndexOf(pieces, under) < 0 && Array.IndexOf(pieces, ArmingBodice) < 0) pieces = Concat(pieces, new[] { under });
        var clothPieces = female ? FemaleClothPieces : MaleClothPieces;
        // Women: the skirt's leg and arm capsules are measured on the worn pieces once they are all on (below).
        var capsules = female || !kit ? Array.Empty<CapsuleCollider>() : BuildThighColliders();
        // No hip cone on the skirts: round spheres of the hip's half width stick out of the waist front and back and pushed the
        // pinned top band off its place (gaps under the breastplate); the backstop (SkirtBackstop) keeps the cloth off the hips.
        var spheres = female || !kit
            ? Array.Empty<ClothSphereColliderPair>()
            : BuildHipColliderPair(FaldarTopOffsetY, FaldarTopRadius, FaldarBottomOffsetY, FaldarBottomRadius);
        SkinnedMeshRenderer helmet = null;
        string civilTopName = GarmentStyles.Piece(GearSlot.Chest, GarmentStyles.UniformTop, female);
        float topHem = float.PositiveInfinity; // the uniform top's lowest point, body space at bind (pieces come top first)
        bool robeWorn = false;
        var plates = new List<(SkinnedMeshRenderer smr, bool settle)>();
        bool rigidBust = false, heldBust = false;

        for (int i = 0; i < pieces.Length; i++)
        {
            string piece = pieces[i];
            bool civilPiece = i >= kitCount;
            if (!civilPiece && PieceFilter != null && !PieceFilter(piece)) continue;
            string path = ResourcePrefix + piece + suffix;
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError($"HeavyArmour: prefab not found at Resources/'{path}'.");
                continue;
            }

            if (Array.IndexOf(RigidBustPieces, piece) >= 0) rigidBust = true;
            if (Array.IndexOf(HeldBustPieces, piece) >= 0) heldBust = true;
            var instance = Instantiate(prefab, body.transform);
            instance.name = piece + suffix;
            if (HeelBoots.TryGetValue(instance.name, out var heel)) Heel = heel;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            bool isClothPiece = Array.IndexOf(clothPieces, piece) >= 0;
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

                smr.updateWhenOffscreen = true;
                if (piece == UniformSkirtPiece) ApplyClothTint(smr, UniformNavy, UniformTrim);
                else if (!civilPiece) ApplyClothTint(smr, mainTint, trimTint, female && isClothPiece && paletteIndex == BoneWhite);
                renderers.Add(smr);
                if (civilPiece) softRenderers.Add(smr);
                if (piece == HelmetPiece) helmet = smr;
                if (piece.StartsWith(civilTopName, StringComparison.Ordinal)) topHem = Mathf.Min(topHem, LowestBind(smr));
                // The uniform's top as well (author, 2026-11-28: the hair went through the uniform): the hair rests on its cloth.
                bool clothTop = piece.StartsWith(civilTopName, StringComparison.Ordinal);
                if (clothTop || Array.IndexOf(HairPlatePieces, piece) >= 0) plates.Add((smr, clothTop || Array.IndexOf(HairSettlePieces, piece) >= 0));

                if (isClothPiece)
                {
                    bool uniformSkirt = piece == UniformSkirtPiece;
                    if (piece == RobePiece)
                    {
                        var fitted = SplitFitted(smr);
                        renderers.Add(fitted);
                        fittedParts.Add(fitted);
                    }
                    bool robe = piece == RobePiece;
                    var cloth = SetupCloth(smr, capsules, spheres, female || robe, uniformSkirt ? topHem + UniformSkirtPinOverHem : float.PositiveInfinity,
                        robe ? RobeMaxDistance : SkirtMaxDistance, robe ? RobeReachPower : 1f, robe ? RobeSolverFrequency : SkirtSolverFrequency);
                    if (piece == RobePiece) robeWorn = true;
                    if (cloth != null) cloths.Add(cloth);
                }
            }

            DestroyNow(instance);
        }

        if (body.Jiggle != null)
        {
            body.Jiggle.SetZoneEnabled(JiggleZone.Bust, !rigidBust && !body.Bound);
            body.Jiggle.SetZoneHeld(JiggleZone.Bust, heldBust);
        }

        if ((female || robeWorn) && cloths.Count > 0)
        {
            var baked = BakeWorn();
            float margin = robeWorn ? RobeLegMargin : SkirtLegMargin;
            var all = Concat(BuildSkirtLegColliders(baked, margin), BuildSkirtArmColliders(baked, margin));
            foreach (var cloth in cloths) cloth.capsuleColliders = all;
        }
        if (helmet != null) TuckHair(helmet);
        LayHairOnPlates(plates);
        bool wearStockings = kit && female && lower == Lower.ShortSkirt && (PieceFilter == null || PieceFilter("medias"));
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
        body.SetUnderStrapsHidden(workTunic); // its wide neck would show the painted shoulder straps
        body.SetUnderTopHidden(Array.IndexOf(pieces, ArmingBodice) >= 0); // the bodice's neck and armholes would show the painted top
        SyncShapes();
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
            float w = kind == 0 ? (side == 0 ? l : r) : kind == 1 ? (side == 0 ? kl : kr) : (side == 0 ? el : er);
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
        var go = new GameObject("HelmetShell") { layer = IgnoreRaycastLayer };
        var col = go.AddComponent<MeshCollider>();
        col.sharedMesh = shell;
        Physics.SyncTransforms();

        // Below the rim's height hair may not spread wider (around the neck axis) than the rim's inner side plus HairTuckSlope
        // per metre it hangs: what bulged out under a sallet's tail falls from inside it and spreads back further down.
        Vector3 up = centre.normalized;
        Vector3 ax = Vector3.Cross(up, Mathf.Abs(up.z) < 0.9f ? Vector3.forward : Vector3.right).normalized;
        Vector3 ay = Vector3.Cross(up, ax);
        SampleRim(col, centre, up, ax, ay, out var rimRho, out var rimH);

        var mesh = Instantiate(hair.sharedMesh);
        mesh.name = hair.sharedMesh.name + " (tucked)";
        var v = mesh.vertices;
        var headToHair = hairToHead.inverse;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = hairToHead.MultiplyPoint3x4(v[i]);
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
            v[i] = headToHair.MultiplyPoint3x4(p);
        }
        mesh.vertices = v;
        mesh.RecalculateBounds();
        // A swinging joint inside the helmet would push the squashed hair back out: hold those at rest, the ones below the rim swing.
        // shortcut: the creator's length bars still scale the chains (a back at 1.5 can poke out); bake the scales in if it shows.
        var spring = hair.GetComponent<HairSpring>();
        var headBone = body.Bone("Head");
        if (spring != null && headBone != null)
            spring.PinJoints(p =>
            {
                Vector3 d = headBone.InverseTransformPoint(p) - centre;
                float len = d.magnitude;
                return len > 1e-6f && col.Raycast(new Ray(centre, d / len), out var h, HelmetReach) && h.distance > len;
            });
        DestroyNow(go);
        DestroyNow(shell);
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
            var go = new GameObject("PlateShell") { layer = IgnoreRaycastLayer };
            go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = baked;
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
        foreach (var shell in shells)
        {
            DestroyNow(shell.col.sharedMesh);
            DestroyNow(shell.col.gameObject);
        }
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

    static bool TryBind(SkinnedMeshRenderer smr, string bone, out Matrix4x4 bind)
    {
        var bones = smr.bones;
        var binds = smr.sharedMesh.bindposes;
        for (int i = 0; i < bones.Length && i < binds.Length; i++)
            if (bones[i] != null && bones[i].name == bone)
            {
                bind = binds[i];
                return true;
            }
        bind = Matrix4x4.identity;
        return false;
    }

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
                var copy = new Material(mats[i]) { name = mats[i].name };
                copy.SetColor(BaseColorId, colour);
                ownedMaterials.Add(copy);
                mats[i] = copy;
                changed = true;
            }
            if (changed) smr.sharedMaterials = mats;
        }
    }

    void OnDestroy()
    {
        for (int i = 0; i < ownedMaterials.Count; i++)
            if (ownedMaterials[i] != null) Destroy(ownedMaterials[i]);
        ownedMaterials.Clear();
        if (tuckedHair != null) Destroy(tuckedHair);
        if (body != null)
        {
            body.SetStocking(StockingLook.None);
            if (civilTop) body.SetNippleShow(null);
            body.SetUnderStrapsHidden(false);
            if (body.Jiggle != null)
            {
                body.Jiggle.SetZoneEnabled(JiggleZone.Bust, !body.Bound);
                body.Jiggle.SetZoneHeld(JiggleZone.Bust, false);
            }
        }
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
    Cloth SetupCloth(SkinnedMeshRenderer smr, CapsuleCollider[] capsules, ClothSphereColliderPair[] spheres, bool skirt,
        float pinAbove = float.PositiveInfinity, float reach = SkirtMaxDistance, float reachPower = 1f, float solverFrequency = SkirtSolverFrequency)
    {
        var mesh = smr.sharedMesh;
        if (mesh == null) return null;

        var cloth = smr.gameObject.AddComponent<Cloth>();
        var meshVerts = mesh.vertices;
        var meshColors = mesh.colors;

        var libreByPos = new Dictionary<Vector3Int, float>(meshVerts.Length);
        for (int i = 0; i < meshVerts.Length; i++)
        {
            float libre = i < meshColors.Length ? Mathf.Clamp01(meshColors[i].r) : 0f;
            if (pinAbove < float.PositiveInfinity && body.transform.InverseTransformPoint(smr.transform.TransformPoint(meshVerts[i])).y > pinAbove) libre = 0f;
            var key = QuantizePosition(meshVerts[i]);
            if (!libreByPos.TryGetValue(key, out float prev) || libre > prev)
                libreByPos[key] = libre;
        }

        var clothVerts = cloth.vertices;
        var coeffs = cloth.coefficients;
        for (int i = 0; i < coeffs.Length; i++)
        {
            Vector3 pos = i < clothVerts.Length ? clothVerts[i] : Vector3.zero;
            if (!libreByPos.TryGetValue(QuantizePosition(pos), out float libre))
                libre = FindNearestLibre(pos, meshVerts, meshColors);

            coeffs[i].maxDistance = skirt ? Mathf.Pow(libre, reachPower) * reach : libre * ClothMaxDistance;
            if (skirt) coeffs[i].collisionSphereDistance = SkirtBackstop;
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
            cloth.useContinuousCollision = 1f; // a float in Unity's API: 1 turns it on
            cloth.clothSolverFrequency = solverFrequency;
        }
        cloth.externalAcceleration = WindAcceleration;
        cloth.randomAcceleration = WindGust;
        cloth.capsuleColliders = capsules;
        cloth.sphereColliders = spheres;
        return cloth;
    }

    // The robe's fitted part (libre 0: bodice, collar, upper sleeves, the cord's knot; ~3/4 of its vertices) goes on a plain
    // skinned mesh and only what hangs on the Cloth (with the pinned row it hangs from): the leg and hand capsules pushed
    // pinned bodice particles off their place (holes at the belly, the man's robe opened at the waist) and the solver
    // stepped 21,000 particles. One split per source mesh, shared by every robe worn.
    static readonly Dictionary<Mesh, (Mesh hanging, Mesh fitted)> SplitMeshes = new Dictionary<Mesh, (Mesh, Mesh)>();

    SkinnedMeshRenderer SplitFitted(SkinnedMeshRenderer smr)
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
                if (mats[sub] == null || !Array.Exists(RobeBeltMaterials, m => mats[sub].name.Contains(m))) continue;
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
        part.updateWhenOffscreen = true;
        return part;
    }

    // The triangles given (per submesh) of src as a mesh of their own: every vertex channel, weights and blend shape kept.
    static Mesh SubMesh(Mesh src, List<int>[] tris, string suffix, Color[] colors = null)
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
            AddLegCapsule(list, side + "UpperLeg", side + "LowerLeg", side + "ThighCollider", ThighColliderRadius);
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
        foreach (var r in renderers) if (r != null && r.GetComponent<Cloth>() == null && !fittedParts.Contains(r)) skins.Add(r);
        foreach (var smr in skins)
        {
            if (smr == null || smr.sharedMesh == null) continue;
            smr.BakeMesh(mesh, true);
            var v = mesh.vertices;
            var tr = smr.transform;
            for (int i = 0; i < v.Length; i++) v[i] = tr.position + tr.rotation * v[i];
            // The skin and civil cloth (trousers) by their median: a trouser leg flares at its hem and with the plates'
            // quantile the mage robe's shin capsule came out 100 mm, wider than the robe over it (it bunched at the hips).
            // Tried the plates' quantile for the skin again (2026-11-26): kit skirts no better, the man's hands worse.
            float q = smr == body.SkinRenderer || softRenderers.Contains(smr) ? 0.5f : PlateRadiusQuantile;
            baked.Add((v, smr.sharedMesh.boneWeights, smr.bones, q));
        }
        DestroyNow(mesh);
        return baked;
    }

    void AddMeasuredCapsule(List<CapsuleCollider> list, List<(Vector3[] world, BoneWeight[] weights, Transform[] bones, float quantile)> baked,
        string fromBone, string toBone, string colliderName, float margin, Func<string, bool> onPart)
    {
        var from = body.Bone(fromBone);
        var to = body.Bone(toBone);
        if (from == null || to == null) return;
        Vector3 a = from.position, d = to.position - a;
        float radius = 0f;
        for (int m = 0; m < baked.Count; m++)
        {
            var (world, weights, bones, quantile) = baked[m];
            var dist = new List<float>();
            for (int i = 0; i < world.Length && i < weights.Length; i++)
            {
                var bone = bones[weights[i].boneIndex0]; // the bone that weighs most
                if (bone == null || !onPart(bone.name)) continue;
                float u = Mathf.Clamp01(Vector3.Dot(world[i] - a, d) / Mathf.Max(1e-8f, d.sqrMagnitude));
                dist.Add(Vector3.Distance(world[i], a + d * u));
            }
            if (dist.Count == 0 || (m > 0 && dist.Count < ArmPlateMinVertices)) continue; // m 0 is the skin
            dist.Sort();
            radius = Mathf.Max(radius, dist[(int)(dist.Count * quantile)]);
        }
        if (radius <= 0f) return;
        var capsule = AddLegCapsule(list, fromBone, toBone, colliderName, radius + margin);
        if (capsule != null) limbRadii[capsule] = radius;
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
        list.Add(capsule);
        return capsule;
    }

    ClothSphereColliderPair[] BuildHipColliderPair(float topOffsetY, float topRadius, float bottomOffsetY, float bottomRadius)
    {
        var hips = body.Bone("Hips");
        if (hips == null) return Array.Empty<ClothSphereColliderPair>();

        var top = CreateHipsSphere(hips, "FaldarTop", topOffsetY, topRadius);
        var bottom = CreateHipsSphere(hips, "FaldarBottom", bottomOffsetY, bottomRadius);
        return new[] { new ClothSphereColliderPair(top, bottom) };
    }

    SphereCollider CreateHipsSphere(Transform hips, string sphereName, float verticalOffset, float radius)
    {
        var go = new GameObject(sphereName);
        go.layer = IgnoreRaycastLayer;
        var t = go.transform;
        t.SetParent(hips, false);
        t.localPosition = hips.InverseTransformPoint(hips.position + body.transform.TransformVector(new Vector3(0f, verticalOffset, 0f)));
        t.localRotation = Quaternion.identity;
        t.localScale = Vector3.one;

        var sphere = go.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.center = Vector3.zero;
        sphere.radius = radius;
        return sphere;
    }

    public void SyncShapes()
    {
        if (body == null) return;
        var src = body.SkinRenderer;
        if (src == null || src.sharedMesh == null) return;

        var srcMesh = src.sharedMesh;
        int srcCount = srcMesh.blendShapeCount;
        var weights = new Dictionary<string, float>(srcCount, StringComparer.Ordinal);
        for (int i = 0; i < srcCount; i++)
            weights[srcMesh.GetBlendShapeName(i)] = src.GetBlendShapeWeight(i);

        for (int rIdx = 0; rIdx < renderers.Count; rIdx++)
        {
            var smr = renderers[rIdx];
            if (smr == null || smr.sharedMesh == null) continue;
            var mesh = smr.sharedMesh;
            int count = mesh.blendShapeCount;
            for (int i = 0; i < count; i++)
            {
                string shapeName = mesh.GetBlendShapeName(i);
                if (weights.TryGetValue(shapeName, out float w))
                    smr.SetBlendShapeWeight(i, w);
            }
        }
        body.UpdateStockingDent();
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
