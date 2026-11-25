using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;

// Presentation component for the VRoid-based male and female human models.
// Maps CharacterLook sliders and colours to blend shapes, bone scales, and Gremio/AnimeToon materials.
public sealed class HumanBody : MonoBehaviour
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
    public const float MinHeightScale = 0.92f;
    public const float MaxHeightScale = 1.06f;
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
    static readonly int TintId = Shader.PropertyToID("_Tint");
    static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
    static readonly int CullId = Shader.PropertyToID("_Cull");
    static readonly int HairShineId = Shader.PropertyToID("_HairShine");
    static readonly int ShineMaskId = Shader.PropertyToID("_ShineMask");
    static readonly int SkinPartId = Shader.PropertyToID("_SkinPart");
    static readonly int FrecklesId = Shader.PropertyToID("_Freckles");
    const string OutlinePass = "SRPDefaultUnlit";
    const float SkinPartBody = 1f;
    const float SkinPartFace = 2f;
    const float FreckleChance = 0.3f;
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
    static readonly int StockingColorId = Shader.PropertyToID("_StockingColor");
    static readonly int StockingTopId = Shader.PropertyToID("_StockingTop");
    static readonly int StockingBandId = Shader.PropertyToID("_StockingBand");
    static readonly int StockingSheerId = Shader.PropertyToID("_StockingSheer");
    static readonly int StockingStretchId = Shader.PropertyToID("_StockingStretch");
    static readonly int StockingEdgeId = Shader.PropertyToID("_StockingEdge");
    static readonly int StockingDentId = Shader.PropertyToID("_StockingDent");
    static readonly int StockingBulgeId = Shader.PropertyToID("_StockingBulge");
    static readonly int StockingBulgeWidthId = Shader.PropertyToID("_StockingBulgeWidth");
    static readonly int StockingDriveLId = Shader.PropertyToID("_StockingDriveL");
    static readonly int StockingDriveRId = Shader.PropertyToID("_StockingDriveR");

    public const float StockingSheerBase = 0.75f; // default knit opacity at rest (0..1)
    public const float StockingStretch = 0.55f; // share of opacity lost at full joint stretch (0..1)
    public const float StockingEdge = 3f; // fresnel exponent thickening the silhouette edge
    public const float StockingBand = 0.024f; // top band height in bind-pose metres (matches medias_f)
    public const float StockingDentBase = 0.003f; // base elastic band dent depth into thigh skin (m; 1.5 mm did not read even close up)
    public const float StockingDentThick = 0.7f; // extra dent multiplier at full Thighs_Thick or Weight_Heavy
    public const float StockingBulge = 0.002f; // outward flesh roll height just above the band (m; 1.2 mm did not read)
    const float StockingWeldDistance = 1e-5f; // vertices this close are one point for the strain bake (UV seam duplicates)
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

    readonly struct LegMetrics
    {
        public readonly float Floor;
        public readonly float Span;

        public LegMetrics(float floor, float span)
        {
            Floor = floor;
            Span = span;
        }
    }

    static readonly Dictionary<bool, Material[]> SharedBaseMaterials = new Dictionary<bool, Material[]>();
    static readonly Dictionary<bool, Mesh> SharedPaintedMeshes = new Dictionary<bool, Mesh>();
    static readonly Dictionary<bool, LegMetrics> SharedLegMetrics = new Dictionary<bool, LegMetrics>();
    static readonly HashSet<string> WarnedMissingBlendShapes = new HashSet<string>(StringComparer.Ordinal);

    enum TintSlot { None, Skin, Hair, Eyes }

    SkinnedMeshRenderer skinnedRenderer;
    readonly List<Material> ownedMaterials = new List<Material>();
    readonly List<Material> skinMaterials = new List<Material>();
    readonly List<Material> hairMaterials = new List<Material>();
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
    System.Collections.ObjectModel.ReadOnlyCollection<string> readonlyAccessories;
    string hairStyle = string.Empty;
    Color hairTint = Color.white;
    float hairBangsScale = 1f;
    float hairSidesScale = 1f;
    float hairBackScale = 1f;
    float hairLocksScale = 1f;
    LegAngles legAngles;
    StockingLook stocking;
    bool stockingOn;
    float stockingTopLegPos;
    float lastStockingDent = -1f;
    int thighsThickIndex = -1;
    int weightHeavyIndex = -1;

    public static string CreatorHairFor(int option) =>
        option >= 0 && option < CreatorHairMap.Length ? CreatorHairMap[option] : null;

    public bool Female { get; private set; }
    public float Height => (Female ? FemaleBaseHeight : MaleBaseHeight) * heightScale;
    public int MissingBlendShapeCount => missingBlendShapes.Count;
    public SkinnedMeshRenderer SkinRenderer => skinnedRenderer;
    public bool HasStocking => stockingOn;
    public StockingLook Stocking => stocking;
    public float StockingTopLegPos => stockingTopLegPos;
    public float LegFloor => SharedLegMetrics.TryGetValue(Female, out var m) ? m.Floor : 0f;
    public float LegSpan => SharedLegMetrics.TryGetValue(Female, out var m) ? m.Span : 1f;

    public Transform Bone(string boneName) => bones.TryGetValue(boneName, out var bone) ? bone : null;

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
        skinnedRenderer.updateWhenOffscreen = true;
        skinnedRenderer.sharedMesh = GetOrCreatePaintedMesh(female, skinnedRenderer);

        CacheBlendShapes();
        CacheBones();
        legAngles = LegAngles.Create(this);
        AttachJiggle();
        SetupMaterials();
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
        if (!SharedBaseMaterials.TryGetValue(Female, out var baseMats) || baseMats == null || baseMats.Length != originalMats.Length)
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
                    inst.SetFloat(SkinPartId, Contains(baseMat.name, "Face_00") ? SkinPartFace : SkinPartBody);
                    inst.SetShaderPassEnabled(OutlinePass, true);
                    skinMaterials.Add(inst);
                }
                else if (slot == TintSlot.Hair) hairMaterials.Add(inst);
                else if (slot == TintSlot.Eyes) eyeMaterials.Add(inst);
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
        if (Contains(matName, "FaceBrow") || Contains(matName, "FaceEyelash") || Contains(matName, "FaceEyeline") || Contains(matName, "HAIR"))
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
        // Creator ids with no effect yet: brow_style, hair_accessory, beard_style.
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

        heightScale = EvalScale(GetSlider(look, "height"), MinHeightScale, MaxHeightScale);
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
        // freckles for some faces, fixed by the colours so the same look always gets the same face
        float freckleRoll = Mathf.Repeat(Mathf.Sin(hair.r * 12.9898f + skin.g * 78.233f + eyes.b * 37.719f) * 43758.5453f, 1f);
        for (int i = 0; i < skinMaterials.Count; i++)
        {
            skinMaterials[i].SetColor(TintId, skinTint);
            skinMaterials[i].SetFloat(FrecklesId, freckleRoll < FreckleChance ? 1f : 0f);
        }
        hairTint = new Color(hair.r, hair.g, hair.b, 1f);
        for (int i = 0; i < hairMaterials.Count; i++)
            hairMaterials[i].SetColor(TintId, hairTint);
        for (int i = 0; i < eyeMaterials.Count; i++)
            eyeMaterials[i].SetColor(TintId, new Color(eyes.r, eyes.g, eyes.b, 1f));

        hairBangsScale = EvalScale(GetSlider(look, "hair_bangs"), MinHairLength, MaxBangsLength);
        hairSidesScale = EvalScale(GetSlider(look, "hair_sides"), MinHairLength, MaxHairLength);
        hairBackScale = EvalScale(GetSlider(look, "hair_back"), MinBackLength, MaxHairLength);
        hairLocksScale = EvalScale(GetSlider(look, "hair_locks"), MinHairLength, MaxHairLength);
        ApplyHairZoneScales(hairRenderer);
        ShowBinding();
        UpdateStockingDent();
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
        bool anyPiece = o.Shirt.a > 0f || o.Sleeve.a > 0f || o.Pants.a > 0f ||
                        o.Boots.a > 0f || o.Gloves.a > 0f || o.Cuffs.a > 0f;
        float paintOn = anyPiece ? 1f : 0f;
        for (int i = 0; i < skinMaterials.Count; i++)
        {
            var mat = skinMaterials[i];
            mat.SetFloat(PaintOnId, paintOn);
            mat.SetColor(ShirtColorId, o.Shirt);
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
        shirtPainted = o.Shirt.a > 0f;
        nippleShow = shirtPainted ? Mathf.Clamp01(o.Nipple) : NippleUnderBikini;
        ApplyNipple();
        ShowBinding();
    }

    public void SetStocking(StockingLook look) => SetStocking(look, StockingStretch);

    public void SetStocking(StockingLook look, float stretch)
    {
        stocking = look;
        bool on = look.Color.a > StockingOnAlphaThreshold;
        stockingOn = on;
        lastStockingDent = -1f;
        if (!on)
        {
            stockingTopLegPos = 0f;
            for (int i = 0; i < skinMaterials.Count; i++)
            {
                var mat = skinMaterials[i];
                if (mat == null) continue;
                mat.SetColor(StockingColorId, Color.clear);
                mat.SetFloat(StockingDentId, 0f);
                mat.SetFloat(StockingBulgeId, 0f);
                mat.SetVector(StockingDriveLId, Vector4.zero);
                mat.SetVector(StockingDriveRId, Vector4.zero);
            }
            return;
        }

        float span = Mathf.Max(1e-5f, LegSpan);
        stockingTopLegPos = look.Top / span;
        float bandLeg = StockingBand / span;
        float bulgeWidthLeg = StockingBulgeWidth / span;
        for (int i = 0; i < skinMaterials.Count; i++)
        {
            var mat = skinMaterials[i];
            if (mat == null) continue;
            mat.SetColor(StockingColorId, look.Color);
            mat.SetFloat(StockingTopId, stockingTopLegPos);
            mat.SetFloat(StockingBandId, bandLeg);
            mat.SetFloat(StockingSheerId, Mathf.Clamp01(look.Sheer));
            mat.SetFloat(StockingStretchId, Mathf.Clamp01(stretch));
            mat.SetFloat(StockingEdgeId, StockingEdge);
            mat.SetFloat(StockingBulgeId, StockingBulge);
            mat.SetFloat(StockingBulgeWidthId, bulgeWidthLeg);
        }
        UpdateStockingDent();
        UpdateStockingDrive();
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
        if (!stockingOn) return;
        UpdateStockingDent();
        UpdateStockingDrive();
    }

    public SkinnedMeshRenderer HairRenderer => hairRenderer;
    public string HairStyle => hairStyle;
    public IReadOnlyList<string> Accessories => readonlyAccessories ??= accessories.AsReadOnly();

    // VRoid hair (pelo_<style>_<m|f>.fbx, 100% on Head), rebound to this body's bones by name; null or empty: none.
    public void SetHair(string style)
    {
        if (style == null) style = string.Empty;
        if (style == hairStyle) return;
        hairStyle = style;
        DestroyAttachment(hairRenderer, hairMaterials);
        hairRenderer = null;
        DestroyExtraBoneRoots(hairBoneRoots);
        if (style.Length > 0) hairRenderer = CreateHair(style);
        SetAccessories(accessories);
    }

    // VRoid head accessories (adornos/adorno_<id>_<m|f>.fbx), bound to the body and to the worn hair's spring bones of their own style, never tinted with the hair colour.
    public void SetAccessories(IReadOnlyList<string> ids)
    {
        pendingAccessories.Clear();
        if (ids != null)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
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
        }
        AttachHairSpring(smr, style);
        ApplyHairZoneScales(smr);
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
        var shader = Resources.Load<Shader>(ShaderResourcePath) ?? Shader.Find(ShaderName);
        var textures = Resources.LoadAll<Texture2D>(textureFolder);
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
        smr.updateWhenOffscreen = true;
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
            if (boneRoots[i] != null) DestroyHairInstance(boneRoots[i].gameObject);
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

    void ApplyHairZoneScales(SkinnedMeshRenderer smr)
    {
        if (smr == null) return;
        var spring = smr.GetComponent<HairSpring>();
        if (spring != null)
            spring.SetZoneScales(hairBangsScale, hairSidesScale, hairBackScale, hairLocksScale);
    }

    void AttachHairSpring(SkinnedMeshRenderer smr, string style)
    {
        if (hairBoneRoots.Count == 0) return;
        string springPath = string.Format(HairSpringPathFormat, style, Female ? "f" : "m");
        var jsonAsset = Resources.Load<TextAsset>(springPath);
        if (jsonAsset == null || string.IsNullOrEmpty(jsonAsset.text)) return;

        var config = JsonUtility.FromJson<HairSpringConfig>(jsonAsset.text);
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
    static readonly string[] LegTokens = { "UpperLeg", "LowerLeg", "Foot", "Toes" };
    static readonly string[] TorsoTokens = { "Hips", "Spine", "Chest", "Bust", "Shoulder" };

    static Mesh GetOrCreatePaintedMesh(bool female, SkinnedMeshRenderer renderer)
    {
        if (SharedPaintedMeshes.TryGetValue(female, out var cached) && cached != null && SharedLegMetrics.ContainsKey(female))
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

        Vector3 BoneMeshPos(string boneName)
        {
            if (boneIndexByName.TryGetValue(boneName, out int idx) && idx >= 0 && idx < bindposes.Length)
                return bindposes[idx].inverse.MultiplyPoint3x4(Vector3.zero);
            return Vector3.zero;
        }

        Vector3 hipsPos = BoneMeshPos("Hips");
        Vector3 headPos = BoneMeshPos("Head");
        Vector3 neckPos = BoneMeshPos("Neck");
        Vector3 leftUpperArm = BoneMeshPos("LeftUpperArm");
        Vector3 leftHand = BoneMeshPos("LeftHand");
        Vector3 rightUpperArm = BoneMeshPos("RightUpperArm");
        Vector3 rightHand = BoneMeshPos("RightHand");
        Vector3 leftUpperLeg = BoneMeshPos("LeftUpperLeg");
        Vector3 rightUpperLeg = BoneMeshPos("RightUpperLeg");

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
        }

        SharedLegMetrics[female] = new LegMetrics(floor, 0.5f * (leftLegSpan + rightLegSpan));
        copy.SetUVs(3, paintUvs);
        copy.SetUVs(4, vertices); // bind pose, for the skin noise in AnimeToon
        copy.SetUVs(5, BakeStockingStretchMasks(renderer, copy, boneTrs, boneIndexByName, isLeg));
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
    // the garment over it lets it show (PaintedOutfit.Nipple; the painted bikini when no top is painted). Off under
    // the binding.
    const float NippleUnderBikini = 0.5f;
    int bustPair = -1;
    float bustPairShare;
    float nippleShow = NippleUnderBikini;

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
        for (int i = 0; i < ownedMaterials.Count; i++)
        {
            if (ownedMaterials[i] != null)
                Destroy(ownedMaterials[i]);
        }
        ownedMaterials.Clear();
    }
}
