using AdventurersGuild.Core;
using UnityEngine;

// Painted anime face options (makeup, pupil SDFs, brow warp and tint) driven in Gremio/AnimeToon without new textures.
// Landmarks in mesh space (+x right, +y forward, z down) are passed per sex so the shader never hard-codes the sex.
public sealed partial class HumanBody
{
    public const string BlushLookId = "blush";
    public const string BeautyMarkLookId = "beauty_mark";
    public const string LipstickColorLookId = "lipstick_color";
    public const string LipstickStrengthLookId = "lipstick_strength";
    public const string EyeshadowColorLookId = "eyeshadow_color";
    public const string EyelinerColorLookId = "eyeliner_color";
    public const string PupilShapeLookId = "pupil_shape";
    public const string PupilSizeLookId = "pupil_size";
    public const string BrowStyleLookId = "brow_style";
    public const string BrowThicknessLookId = "brow_thickness";
    public const string BrowColorLookId = "brow_color";
    public const string BeardStyleLookId = "beard_style";

    // Female (humano_f) mesh-space face landmarks in metres (+x right, +y forward, z down).
    const float FemaleEyeX = 0.045f;
    const float FemaleEyeY = 0.048f;
    const float FemaleEyeZ = -1.540f;
    const float FemaleMouthY = 0.053f;
    const float FemaleMouthZ = -1.479f;
    const float FemaleBrowX = 0.053f;
    const float FemaleBrowZ = -1.580f;
    const float FemaleFaceZMin = -1.691f;
    const float FemaleFaceZMax = -1.441f;

    // Male (humano_m) mesh-space face landmarks in metres (+x right, +y forward, z down).
    const float MaleEyeX = 0.044f;
    const float MaleEyeY = 0.049f;
    const float MaleEyeZ = -1.649f;
    const float MaleMouthY = 0.046f;
    const float MaleMouthZ = -1.578f;
    const float MaleBrowX = 0.044f;
    const float MaleBrowZ = -1.677f;
    const float MaleFaceZMin = -1.790f;
    const float MaleFaceZMax = -1.536f;

    // Beauty mark placement in mesh-space metres relative to the landmarks above.
    const float BeautyMarkRadius = 0.002f;       // 2 mm radius dot
    const float BeautyMarkEyeOffsetX = 0.004f;   // slightly outward under the eye
    const float BeautyMarkEyeOffsetZ = 0.032f;   // below the lower lashes (at 17 mm the eye meshes hid it; +z is down)
    const float BeautyMarkMouthOffsetX = 0.022f; // 22 mm to the side of mouth centre
    const float BeautyMarkMouthOffsetZ = 0.005f; // 5 mm below mouth centre
    const float BeautyMarkChinShare = 0.72f;     // from mouth centre toward the chin bottom (0.48 sat right under the lip)

    // Pupil SDF radius range in aspect-corrected iris UV space (iris radius ~0.20).
    const float PupilMinRadius = 0.045f;
    const float PupilMidRadius = 0.095f;
    const float PupilMaxRadius = 0.145f;
    const int PupilShapeMax = 4; // 0 Normal, 1 Heart, 2 Star, 3 Slit, 4 Rune

    // Brow UV warp constants (FaceBrow texture: brows run along u, thickness along v).
    const float BrowMinThickness = 0.55f;
    const float BrowMaxThickness = 1.65f;
    const float BrowStyleThinScale = 0.58f;
    const float BrowStyleThickScale = 1.55f;
    const float BrowStyleArchAmount = 0.065f;
    const float BrowStyleShortCut = 0.045f;
    const float BrowMinCombinedThickness = 0.25f;
    const int BrowStyleDefault = 0;
    const int BrowStyleArched = 1;
    const int BrowStyleThin = 2;
    const int BrowStyleThick = 3;
    const int BrowStyleShort = 4;
    const int BrowThicknessNeutral = 50;
    const int BeardStyleMax = 7; // 0 none, 1 Sombra (painted), 2..7 meshes in BeardMeshes
    const int BeardShadowStyle = 1;
    // beard_style -> barbas/barba_<name>_m.fbx (herramientas/blender/barbas_makehuman.py); null: no mesh
    static readonly string[] BeardMeshes = { null, null, "patillas", "bigote", "candado", "desarreglada", "vikinga", "mago" };
    const string BeardPathFormat = "Personajes/barbas/barba_{0}_m";
    const string BeardTexturePathFormat = "Personajes/barbas/{0}";

    static readonly int FaceEyeId = Shader.PropertyToID("_FaceEye");
    static readonly int FaceMouthId = Shader.PropertyToID("_FaceMouth");
    static readonly int FaceBrowId = Shader.PropertyToID("_FaceBrow");
    static readonly int FaceBlushId = Shader.PropertyToID("_FaceBlush");
    static readonly int FaceMarkId = Shader.PropertyToID("_FaceMark");
    static readonly int LipColorId = Shader.PropertyToID("_LipColor");
    static readonly int EyeshadowColorId = Shader.PropertyToID("_EyeshadowColor");
    static readonly int EyelineColorId = Shader.PropertyToID("_EyelineColor");
    static readonly int PupilShapeId = Shader.PropertyToID("_PupilShape");
    static readonly int BrowWarpId = Shader.PropertyToID("_BrowWarp");
    static readonly int BeardStyleId = Shader.PropertyToID("_BeardStyle");
    static readonly int BeardColorId = Shader.PropertyToID("_BeardColor");

    // Optional palettes: index 0 is Color.clear (none / default / follow hair).
    public static readonly Color[] LipstickPalette =
    {
        Color.clear,                      // 0: none
        new Color(0.84f, 0.44f, 0.48f),   // 1: natural rose
        new Color(0.92f, 0.56f, 0.66f),   // 2: soft pink
        new Color(0.90f, 0.42f, 0.34f),   // 3: coral
        new Color(0.80f, 0.14f, 0.20f),   // 4: cherry red
        new Color(0.56f, 0.09f, 0.16f),   // 5: deep crimson
        new Color(0.52f, 0.16f, 0.36f),   // 6: berry wine
        new Color(0.82f, 0.58f, 0.50f),   // 7: peach nude
        new Color(0.24f, 0.10f, 0.22f),   // 8: dark plum
    };

    public static readonly Color[] EyeshadowPalette =
    {
        Color.clear,                      // 0: none
        new Color(0.54f, 0.36f, 0.28f),   // 1: warm brown
        new Color(0.86f, 0.58f, 0.48f),   // 2: soft peach
        new Color(0.84f, 0.46f, 0.58f),   // 3: rose pink
        new Color(0.56f, 0.40f, 0.72f),   // 4: lavender violet
        new Color(0.32f, 0.34f, 0.40f),   // 5: smoky grey
        new Color(0.42f, 0.66f, 0.84f),   // 6: ice blue
        new Color(0.76f, 0.56f, 0.28f),   // 7: golden bronze
        new Color(0.58f, 0.18f, 0.26f),   // 8: burgundy
    };

    public static readonly Color[] EyelinerPalette =
    {
        Color.clear,                      // 0: default (follows existing hair tint)
        new Color(0.08f, 0.08f, 0.10f),   // 1: jet black
        new Color(0.32f, 0.20f, 0.14f),   // 2: espresso brown
        new Color(0.30f, 0.32f, 0.36f),   // 3: charcoal grey
        new Color(0.14f, 0.24f, 0.48f),   // 4: navy blue
        new Color(0.38f, 0.14f, 0.42f),   // 5: deep plum
        new Color(0.56f, 0.12f, 0.18f),   // 6: burgundy red
        new Color(0.14f, 0.38f, 0.26f),   // 7: forest green
        new Color(0.92f, 0.92f, 0.96f),   // 8: snow white
    };

    public static readonly Color[] BrowColorPalette =
    {
        Color.clear,                      // 0: follow hair colour
        new Color(0.12f, 0.12f, 0.14f),   // 1: black
        new Color(0.30f, 0.20f, 0.14f),   // 2: dark brown
        new Color(0.50f, 0.34f, 0.22f),   // 3: chestnut
        new Color(0.84f, 0.72f, 0.40f),   // 4: blonde
        new Color(0.72f, 0.22f, 0.18f),   // 5: red
        new Color(0.76f, 0.78f, 0.84f),   // 6: silver
        new Color(0.24f, 0.46f, 0.84f),   // 7: anime blue
        new Color(0.86f, 0.48f, 0.68f),   // 8: anime pink
    };

    void SetFaceLandmarks(Material mat)
    {
        if (Female)
        {
            mat.SetVector(FaceEyeId, new Vector4(FemaleEyeX, FemaleEyeY, FemaleEyeZ, 0f));
            mat.SetVector(FaceMouthId, new Vector4(0f, FemaleMouthY, FemaleMouthZ, 0f));
            mat.SetVector(FaceBrowId, new Vector4(FemaleBrowX, FemaleBrowZ, FemaleFaceZMin, FemaleFaceZMax));
        }
        else
        {
            mat.SetVector(FaceEyeId, new Vector4(MaleEyeX, MaleEyeY, MaleEyeZ, 0f));
            mat.SetVector(FaceMouthId, new Vector4(0f, MaleMouthY, MaleMouthZ, 0f));
            mat.SetVector(FaceBrowId, new Vector4(MaleBrowX, MaleBrowZ, MaleFaceZMin, MaleFaceZMax));
        }
    }

    static bool HasLookValue(CharacterLook look, string id) =>
        look != null && look.Values != null && look.Values.ContainsKey(id);

    static bool TryResolveOptionalColor(Color[] palette, int value, out Color color)
    {
        if (ColorCode.IsFree(value))
        {
            var (r, g, b) = ColorCode.Unpack(ColorCode.RgbOfFree(value));
            color = new Color(r, g, b, 1f);
            return true;
        }
        if (value > 0 && value < palette.Length && palette[value].a > 0.5f)
        {
            color = palette[value];
            color.a = 1f;
            return true;
        }
        color = Color.clear;
        return false;
    }

    Vector4 ComputeBeautyMark(int option)
    {
        float eyeX = Female ? FemaleEyeX : MaleEyeX;
        float eyeZ = Female ? FemaleEyeZ : MaleEyeZ;
        float mouthZ = Female ? FemaleMouthZ : MaleMouthZ;
        float faceZMax = Female ? FemaleFaceZMax : MaleFaceZMax;
        return option switch
        {
            1 => new Vector4(eyeX + BeautyMarkEyeOffsetX, eyeZ + BeautyMarkEyeOffsetZ, BeautyMarkRadius, 1f),
            2 => new Vector4(-(eyeX + BeautyMarkEyeOffsetX), eyeZ + BeautyMarkEyeOffsetZ, BeautyMarkRadius, 1f),
            3 => new Vector4(BeautyMarkMouthOffsetX, mouthZ + BeautyMarkMouthOffsetZ, BeautyMarkRadius, 1f),
            4 => new Vector4(-BeautyMarkMouthOffsetX, mouthZ + BeautyMarkMouthOffsetZ, BeautyMarkRadius, 1f),
            5 => new Vector4(0f, Mathf.Lerp(mouthZ, faceZMax, BeautyMarkChinShare), BeautyMarkRadius, 1f),
            _ => Vector4.zero,
        };
    }

    static Vector4 ComputeBrowWarp(int style, int thicknessSlider)
    {
        if (style == BrowStyleDefault && thicknessSlider == BrowThicknessNeutral)
            return new Vector4(0f, 1f, 0f, 0f);

        float arch = style == BrowStyleArched ? BrowStyleArchAmount : 0f;
        float styleScale = style == BrowStyleThin ? BrowStyleThinScale
                         : style == BrowStyleThick ? BrowStyleThickScale
                         : 1f;
        float sliderScale = EvalScale(thicknessSlider, BrowMinThickness, BrowMaxThickness);
        float totalScale = Mathf.Max(styleScale * sliderScale, BrowMinCombinedThickness);
        float shortCut = style == BrowStyleShort ? BrowStyleShortCut : 0f;
        return new Vector4(arch, 1f / totalScale, shortCut, 1f);
    }

    void ApplyFacePaint(CharacterLook look, Color hairColor)
    {
        // 1. Blush: off when missing (GetSlider would default to 50).
        float blush = HasLookValue(look, BlushLookId) ? GetSlider(look, BlushLookId) / 100f : 0f;

        // 2. Beauty mark.
        int markOption = look != null ? look.Get(BeautyMarkLookId) : 0;
        Vector4 markVec = ComputeBeautyMark(markOption);

        // 3. Lipstick: colour index 0 = none; intensity 0..100.
        int lipVal = look != null ? look.Get(LipstickColorLookId) : 0;
        Color lipColor = Color.clear;
        if (TryResolveOptionalColor(LipstickPalette, lipVal, out Color resolvedLip))
        {
            float lipStrength = GetSlider(look, LipstickStrengthLookId) / 100f;
            lipColor = new Color(resolvedLip.r, resolvedLip.g, resolvedLip.b, lipStrength);
        }

        // 4. Eyeshadow: colour index 0 = none.
        int shadowVal = look != null ? look.Get(EyeshadowColorLookId) : 0;
        Color shadowColor = TryResolveOptionalColor(EyeshadowPalette, shadowVal, out Color resolvedShadow)
            ? resolvedShadow
            : Color.clear;

        for (int i = 0; i < faceSkinMaterials.Count; i++)
        {
            var mat = faceSkinMaterials[i];
            SetFaceLandmarks(mat);
            mat.SetFloat(FaceBlushId, blush);
            mat.SetVector(FaceMarkId, markVec);
            mat.SetColor(LipColorId, lipColor);
            mat.SetColor(EyeshadowColorId, shadowColor);
        }

        // 5. Eyeliner: index 0 keeps today's hair tint with no shader colour override.
        int linerVal = look != null ? look.Get(EyelinerColorLookId) : 0;
        bool customLiner = TryResolveOptionalColor(EyelinerPalette, linerVal, out Color resolvedLiner);
        for (int i = 0; i < eyelineMaterials.Count; i++)
        {
            var mat = eyelineMaterials[i];
            mat.SetColor(TintId, customLiner ? resolvedLiner : hairColor);
            mat.SetColor(EyelineColorId, customLiner ? resolvedLiner : Color.clear);
        }

        // 6. Pupil shape: 0 Normal leaves EyeIris untouched.
        int pupilStyle = look != null ? Mathf.Clamp(look.Get(PupilShapeLookId), 0, PupilShapeMax) : 0;
        Vector4 pupilVec = Vector4.zero;
        if (pupilStyle > 0)
        {
            int sizeSlider = GetSlider(look, PupilSizeLookId);
            float radius = sizeSlider <= 50
                ? Mathf.Lerp(PupilMinRadius, PupilMidRadius, sizeSlider / 50f)
                : Mathf.Lerp(PupilMidRadius, PupilMaxRadius, (sizeSlider - 50f) / 50f);
            pupilVec = new Vector4(pupilStyle, radius, 0f, 0f);
        }
        for (int i = 0; i < eyeMaterials.Count; i++)
            eyeMaterials[i].SetVector(PupilShapeId, pupilVec);

        // 7. Brows: UV warp for style + thickness, optional independent colour (0 = hair colour).
        int browStyle = look != null ? look.Get(BrowStyleLookId) : BrowStyleDefault;
        int browThick = GetSlider(look, BrowThicknessLookId);
        Vector4 browWarp = ComputeBrowWarp(browStyle, browThick);
        int browColorVal = look != null ? look.Get(BrowColorLookId) : 0;
        Color browTint = TryResolveOptionalColor(BrowColorPalette, browColorVal, out Color resolvedBrow)
            ? resolvedBrow
            : hairColor;
        for (int i = 0; i < browMaterials.Count; i++)
        {
            var mat = browMaterials[i];
            mat.SetColor(TintId, browTint);
            mat.SetVector(BrowWarpId, browWarp);
        }
    }

    // Male beards (colour follows hair; never on female bodies): Sombra painted on Face_00 skin, the rest MakeHuman meshes.
    void ApplyBeard(CharacterLook look, Color hairColor)
    {
        int style = !Female && look != null ? Mathf.Clamp(look.Get(BeardStyleLookId), 0, BeardStyleMax) : 0;
        int painted = style == BeardShadowStyle ? style : 0;
        Color beardColor = painted > 0 ? new Color(hairColor.r, hairColor.g, hairColor.b, 1f) : Color.clear;
        for (int i = 0; i < faceSkinMaterials.Count; i++)
        {
            var mat = faceSkinMaterials[i];
            mat.SetFloat(BeardStyleId, painted);
            mat.SetColor(BeardColorId, beardColor);
        }
        SetBeardMesh(BeardMeshes[style] ?? string.Empty);
        for (int i = 0; i < beardMaterials.Count; i++) beardMaterials[i].SetColor(TintId, hairColor);
    }

    SkinnedMeshRenderer beardRenderer;
    string beardMesh = string.Empty;
    int[] beardShapeMap; // beard blend shape -> body blend shape of the same name (Fcl_MTH_*, jaw...), -1 none
    readonly System.Collections.Generic.List<Material> beardMaterials = new System.Collections.Generic.List<Material>();
    readonly System.Collections.Generic.List<Transform> beardBoneRoots = new System.Collections.Generic.List<Transform>();

    void SetBeardMesh(string name)
    {
        if (name == beardMesh) return;
        beardMesh = name;
        DestroyAttachment(beardRenderer, beardMaterials);
        beardRenderer = null;
        beardShapeMap = null;
        DestroyExtraBoneRoots(beardBoneRoots);
        if (name.Length == 0) return;
        beardRenderer = InstantiateAndRebind(string.Format(BeardPathFormat, name), "beard", beardBoneRoots);
        if (beardRenderer == null) return;
        AssignCutoutToonMaterials(beardRenderer, string.Format(BeardTexturePathFormat, name), hairTint, beardMaterials);
        var mesh = beardRenderer.sharedMesh;
        var body = skinnedRenderer.sharedMesh;
        beardShapeMap = new int[mesh.blendShapeCount];
        for (int i = 0; i < beardShapeMap.Length; i++) beardShapeMap[i] = body.GetBlendShapeIndex(mesh.GetBlendShapeName(i));
        SyncBeardShapes();
    }

    // The beard carries the face keys it sits on; every frame it takes the body's weights (gestures, moods, face sliders).
    // A weight is set only when it changed since it was last sent (beardSent, for beardSentMap's beard).
    void SyncBeardShapes()
    {
        if (beardRenderer == null || beardShapeMap == null) return;
        if (beardSentMap != beardShapeMap) // a new beard (each gets its own map): every weight is sent once
        {
            beardSent = new float[beardShapeMap.Length];
            System.Array.Fill(beardSent, float.NaN);
            beardSentMap = beardShapeMap;
        }
        for (int i = 0; i < beardShapeMap.Length; i++)
        {
            if (beardShapeMap[i] < 0) continue;
            float weight = skinnedRenderer.GetBlendShapeWeight(beardShapeMap[i]);
            if (weight.Equals(beardSent[i])) continue;
            beardRenderer.SetBlendShapeWeight(i, weight);
            beardSent[i] = weight;
        }
    }
    float[] beardSent;
    int[] beardSentMap;
}
