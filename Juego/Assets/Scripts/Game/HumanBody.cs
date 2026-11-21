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
    };

    static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    static readonly int TintId = Shader.PropertyToID("_Tint");
    static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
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

    static readonly Dictionary<bool, Material[]> SharedBaseMaterials = new Dictionary<bool, Material[]>();
    static readonly Dictionary<bool, Mesh> SharedPaintedMeshes = new Dictionary<bool, Mesh>();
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

    public bool Female { get; private set; }
    public float Height => (Female ? FemaleBaseHeight : MaleBaseHeight) * heightScale;
    public int MissingBlendShapeCount => missingBlendShapes.Count;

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
        SetupMaterials();
        neutralFootHeight = GetLowestFootWorldY() - transform.position.y;
        ValidateCreatorBlendShapes();
    }

    void CacheBlendShapes()
    {
        blendShapeIndices.Clear();
        var mesh = skinnedRenderer.sharedMesh;
        if (mesh == null) return;
        int count = mesh.blendShapeCount;
        for (int i = 0; i < count; i++)
            blendShapeIndices[mesh.GetBlendShapeName(i)] = i;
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
                if (slot == TintSlot.Skin) skinMaterials.Add(inst);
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
        else if (Contains(matName, "FaceBrow") || Contains(matName, "FaceEyelash") || Contains(matName, "FaceEyeline"))
        {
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
        if (Contains(matName, "FaceBrow") || Contains(matName, "FaceEyelash") || Contains(matName, "FaceEyeline"))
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
            CheckBlendShape("Bust_Small");
            CheckBlendShape("Bust_Big");
        }
        else
        {
            CheckBlendShape("Chest_Big");
        }
        CheckBlendShape("Waist_Narrow");
        CheckBlendShape("Waist_Wide");
        CheckBlendShape("Belly_Big");
        CheckBlendShape("Arms_Thin");
        CheckBlendShape("Arms_Thick");
        CheckBlendShape("Hips_Narrow");
        CheckBlendShape("Hips_Wide");
        CheckBlendShape("Thighs_Thin");
        CheckBlendShape("Thighs_Thick");
        CheckBlendShape("Glutes_Flat");
        CheckBlendShape("Glutes_Big");
        CheckBlendShape("Face_Round");
        CheckBlendShape("Jaw_Wide");
        CheckBlendShape("Chin_Long");
        CheckBlendShape("Eyes_Big");
        CheckBlendShape("Nose_Small");
        CheckBlendShape("Nose_Big");
    }

    public void Apply(CharacterLook look, Color skin, Color hair, Color eyes)
    {
        // Creator ids ignored for now: face_long, cheekbones, eye_spacing, eye_tilt, brow_style, brow_height,
        // nose_length, nose_height, lips_full, mouth_width, mouth_height, ear_size, hair_style, hair_color,
        // hair_accessory, beard_style.
        ApplyPair(look, "weight", "Weight_Thin", "Weight_Heavy");
        ApplyPair(look, "shoulders", "Shoulders_Narrow", "Shoulders_Wide");
        if (Female)
            ApplyPair(look, "chest", "Bust_Small", "Bust_Big");
        else
            ApplyPair(look, "chest", null, "Chest_Big");
        ApplyPair(look, "waist", "Waist_Narrow", "Waist_Wide");
        ApplyPair(look, "belly", null, "Belly_Big");
        ApplyPair(look, "arm_thickness", "Arms_Thin", "Arms_Thick");
        ApplyPair(look, "hips", "Hips_Narrow", "Hips_Wide");
        ApplyPair(look, "thighs", "Thighs_Thin", "Thighs_Thick");
        ApplyPair(look, "glutes", "Glutes_Flat", "Glutes_Big");
        ApplyPair(look, "face_round", null, "Face_Round");
        ApplyPair(look, "jaw_width", null, "Jaw_Wide");
        ApplyPair(look, "chin_length", null, "Chin_Long");
        ApplyPair(look, "eye_size", null, "Eyes_Big");
        ApplyPair(look, "nose_width", "Nose_Small", "Nose_Big");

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
        for (int i = 0; i < skinMaterials.Count; i++)
            skinMaterials[i].SetColor(TintId, skinTint);
        for (int i = 0; i < hairMaterials.Count; i++)
            hairMaterials[i].SetColor(TintId, new Color(hair.r, hair.g, hair.b, 1f));
        for (int i = 0; i < eyeMaterials.Count; i++)
            eyeMaterials[i].SetColor(TintId, new Color(eyes.r, eyes.g, eyes.b, 1f));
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
    }

    static readonly string[] ArmTokens = { "UpperArm", "LowerArm", "Hand", "Thumb", "Index", "Middle", "Ring", "Little" };
    static readonly string[] LegTokens = { "UpperLeg", "LowerLeg", "Foot", "Toes" };
    static readonly string[] TorsoTokens = { "Hips", "Spine", "Chest", "Bust", "Shoulder" };

    static Mesh GetOrCreatePaintedMesh(bool female, SkinnedMeshRenderer renderer)
    {
        if (SharedPaintedMeshes.TryGetValue(female, out var cached) && cached != null)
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
            bool isRight = v.x > 0f; // mesh space: the Right bones sit at +x
            float torsoPos = (Vector3.Dot(v, up) - hipsUp) / torsoSpan;
            float armPos = Vector3.Dot(v - (isRight ? rightUpperArm : leftUpperArm), isRight ? rightArmDir : leftArmDir) / (isRight ? rightArmLen : leftArmLen);
            float legPos = (Vector3.Dot(v, up) - floor) / (isRight ? rightLegSpan : leftLegSpan);
            paintUvs.Add(new Vector4(zone, torsoPos, armPos, legPos));
        }

        copy.SetUVs(3, paintUvs);
        SharedPaintedMeshes[female] = copy;
        return copy;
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

    void ApplyPair(CharacterLook look, string sliderId, string minusKey, string plusKey)
    {
        int v = GetSlider(look, sliderId);
        float minus = Mathf.Clamp01((50f - v) / 50f) * 100f;
        float plus = Mathf.Clamp01((v - 50f) / 50f) * 100f;
        if (!string.IsNullOrEmpty(minusKey)) SetBlendShape(minusKey, minus);
        if (!string.IsNullOrEmpty(plusKey)) SetBlendShape(plusKey, plus);
    }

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
            int min = id == "height" ? 5 : 10;
            int max = id == "height" ? 95 : 90;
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
