using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Switches Unity Quality Levels by name, applies PC graphics and camera settings to a runtime clone
/// of the active level's URP asset, toggles renderer features, drives a runtime post-processing Volume,
/// and refreshes active scene actors without mutating shared project assets.
/// </summary>
public static class GraphicsApplier
{
    const float PostProcessVolumePriority = 100f;
    const float BloomIntensity = 0.25f;
    const float BloomThreshold = 1f;
    const float BloomScatter = 0.5f;
    const float VignetteIntensity = 0.2f;
    const float VignetteSmoothness = 0.25f;
    const float ColorGradingContrast = 6f;
    const float ColorGradingSaturation = 8f;
    const float MotionBlurIntensity = 0.35f;
    // House look («realista estilizado», 2026-12-05): one grade on every scene and graphics level, so scanned ground, toon
    // figures and code-built props sit under the same warm light. Shadows lean cool, highlights warm.
    const float HouseTemperature = 6f;
    static readonly Color HouseShadowTone = new Color(0.46f, 0.50f, 0.58f);
    static readonly Color HouseHighlightTone = new Color(0.60f, 0.54f, 0.44f);
    const float HouseSplitBalance = 10f;
    const float FilmGrainIntensity = 0.3f;
    const float ChromaticAberrationIntensity = 0.2f;
    // Counter conversations: sharp up to a little past the adventurer across the counter, blurred hall behind.
    const float DofSharpBeyondMetres = 1.5f;
    const float DofBlurRampMetres = 6f;
    const float DofMaxRadius = 1f;
    const float DofFocusEpsilon = 0.05f; // metres of focus change worth touching the volume for

    public static readonly int HairShineOffId = Shader.PropertyToID("_GremioHairShineOff");
    public static readonly int SkinQualityId = Shader.PropertyToID("_GremioSkinQuality");
    static int savedInitialQualityLevel = -1;
    static int runtimeAssetQualityLevel = -1;
    static bool missingQualityLevelLogged;

    static RenderPipelineAsset savedQualityPipeline;
    static bool savedQualityPipelineCaptured;
    static UniversalRenderPipelineAsset runtimeUrpAsset;
    static readonly Dictionary<ScriptableRendererFeature, bool> originalFeatureActive = new Dictionary<ScriptableRendererFeature, bool>();

    static GameObject runtimeVolumeObject;
    static VolumeProfile runtimeVolumeProfile;
    static Bloom runtimeBloom;
    static Vignette runtimeVignette;
    static ColorAdjustments runtimeColorAdjustments;
    static MotionBlur runtimeMotionBlur;
    static Tonemapping runtimeTonemapping;
    static WhiteBalance runtimeWhiteBalance;
    static SplitToning runtimeSplitToning;
    static DepthOfField runtimeDepthOfField;
    static FilmGrain runtimeFilmGrain;
    static ChromaticAberration runtimeChromaticAberration;
    static float conversationFocus; // metres to the one being talked to; 0 = no conversation

    static Camera guildCamera;
    static Camera outingCamera;

#if UNITY_EDITOR
    static bool editorHookRegistered;
#endif

    public static Camera GuildCamera => guildCamera;

    // The camera the player sees through. No camera is tagged MainCamera in the guild or on outings, so Camera.main is null
    // there; the outing camera counts only while it is alive and enabled, so a stale one left by an outing is skipped.
    // Under test the tests' own camera (Camera.main), as before.
    public static Camera ActiveCamera
    {
        get
        {
            if (GameSettings.UnderTest) return Camera.main;
            if (outingCamera && outingCamera.isActiveAndEnabled) return outingCamera;
            if (guildCamera) return guildCamera;
            return Camera.main;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        savedInitialQualityLevel = -1;
        runtimeAssetQualityLevel = -1;
        missingQualityLevelLogged = false;
        savedQualityPipeline = null;
        savedQualityPipelineCaptured = false;
        runtimeUrpAsset = null;
        originalFeatureActive.Clear();
        runtimeVolumeObject = null;
        runtimeVolumeProfile = null;
        runtimeBloom = null;
        runtimeVignette = null;
        runtimeColorAdjustments = null;
        runtimeMotionBlur = null;
        runtimeTonemapping = null;
        runtimeWhiteBalance = null;
        runtimeSplitToning = null;
        runtimeDepthOfField = null;
        runtimeFilmGrain = null;
        runtimeChromaticAberration = null;
        guildCamera = null;
        outingCamera = null;
        conversationFocus = 0f;
    }

    /// <summary>
    /// Searches a quality-level name table for <paramref name="targetName"/> and returns its index, or -1 if absent.
    /// </summary>
    public static int FindQualityLevelIndex(string[] levelNames, string targetName)
    {
        if (levelNames == null || string.IsNullOrEmpty(targetName)) return -1;
        for (int i = 0; i < levelNames.Length; i++)
        {
            if (string.Equals(levelNames[i], targetName, StringComparison.Ordinal))
                return i;
        }
        return -1;
    }

    public static int FindQualityLevelIndex(string targetName) =>
        FindQualityLevelIndex(QualitySettings.names, targetName);

    /// <summary>
    /// Pins batch-mode runs (automated tests) to the Alto quality level when present so measurements stay comparable.
    /// </summary>
    public static void EnsureBatchModeQualityLevel()
    {
        int highIndex = FindQualityLevelIndex(GameSettings.QualityLevelNameHigh);
        if (highIndex < 0)
        {
            LogMissingQualityLevelOnce(GameSettings.QualityLevelNameHigh);
            return;
        }

        if (QualitySettings.GetQualityLevel() != highIndex)
        {
            CaptureInitialQualityLevel();
            QualitySettings.SetQualityLevel(highIndex, applyExpensiveChanges: true);
        }
    }

    public static void SetGuildCamera(Camera cam)
    {
        guildCamera = cam;
        if (GameSettings.UnderTest || cam == null) return;
        ApplyCameraFov();
        ApplyPlayerCamera(cam);
    }

    /// <summary>
    /// The first-person camera of an outing (arena, forest, cave): same post-processing, brightness and anti-aliasing as the guild's.
    /// </summary>
    public static void SetOutingCamera(Camera cam)
    {
        outingCamera = cam;
        if (GameSettings.UnderTest || cam == null) return;
        ApplyPlayerCamera(cam);
    }

    static void ApplyPlayerCamera(Camera cam)
    {
        if (cam == null) return;
        var cameraData = cam.GetUniversalAdditionalCameraData();
        if (cameraData == null) return;
        cameraData.renderPostProcessing = true;
        cameraData.antialiasing = GameSettings.ScreenAa switch
        {
            ScreenAntialiasing.Fxaa => AntialiasingMode.FastApproximateAntialiasing,
            ScreenAntialiasing.Smaa => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
            ScreenAntialiasing.Taa => AntialiasingMode.TemporalAntiAliasing,
            _ => AntialiasingMode.None,
        };
        cameraData.antialiasingQuality = AntialiasingQuality.High;
    }

    public static void ClearGuildCamera(Camera cam)
    {
        if (guildCamera == cam) guildCamera = null;
    }

    public static void ApplyCameraFov()
    {
        if (GameSettings.UnderTest || guildCamera == null) return;
        guildCamera.fieldOfView = GameSettings.EffectiveFieldOfView;
    }

    public static void ApplyBodyPhysics()
    {
        BodyJiggle.Setting = GameSettings.BodyPhysics;
    }

    public static void ApplyAll()
    {
        if (GameSettings.UnderTest)
        {
            EnsureBatchModeQualityLevel();
            return;
        }

        ApplyQualityLevel(GameSettings.TargetQualityLevelName);
        EnsureRuntimeUrpAsset();
        if (runtimeUrpAsset != null)
        {
            ApplyUrpAssetSettings(runtimeUrpAsset);
            ApplySsaoFeature(runtimeUrpAsset);
        }

        ApplyTextureSettings();
        ApplyPostProcessingVolume();
        ApplyCameraFov();
        ApplyPlayerCamera(guildCamera);
        ApplyPlayerCamera(outingCamera);
        // the shader reads 0 as on, so batch runs and scenes that never apply settings keep the High look
        Shader.SetGlobalFloat(HairShineOffId, GameSettings.HairShine ? 0f : 1f);
        // the shader reads the raw level minus one so an unset global (0) also falls back to the Detailed look
        Shader.SetGlobalFloat(SkinQualityId, (int)GameSettings.Skin - 2);
        ApplyBodyPhysics();
        RefreshSceneDetails();
    }

    static void ApplyQualityLevel(string targetLevelName)
    {
        int targetIndex = FindQualityLevelIndex(targetLevelName);
        if (targetIndex < 0)
        {
            LogMissingQualityLevelOnce(targetLevelName);
            return;
        }

        if (QualitySettings.GetQualityLevel() == targetIndex)
            return;

        ReleaseRuntimeUrpAsset();
        CaptureInitialQualityLevel();
        QualitySettings.SetQualityLevel(targetIndex, applyExpensiveChanges: true);
        // SetQualityLevel resets vSyncCount to the quality level's default (0); restore the player's VSync preference.
        QualitySettings.vSyncCount = GameSettings.VSync ? 1 : 0;
    }

    static void CaptureInitialQualityLevel()
    {
        if (savedInitialQualityLevel >= 0) return;
        savedInitialQualityLevel = QualitySettings.GetQualityLevel();
        RegisterCleanupHook();
    }

    static void LogMissingQualityLevelOnce(string targetLevelName)
    {
        if (missingQualityLevelLogged) return;
        missingQualityLevelLogged = true;
        Debug.LogWarning(
            $"GraphicsApplier: Unity Quality Level '{targetLevelName}' does not exist yet. "
            + "Falling back to the active render pipeline asset (run Gremio/Crear niveles de gráficos in the editor).");
    }

    static void EnsureRuntimeUrpAsset()
    {
        int activeLevel = QualitySettings.GetQualityLevel();
        if (runtimeUrpAsset != null)
        {
            if (runtimeAssetQualityLevel == activeLevel)
                return;
            ReleaseRuntimeUrpAsset();
        }

        var current = (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
        if (current == null) return;

        if (!savedQualityPipelineCaptured)
        {
            savedQualityPipeline = QualitySettings.renderPipeline;
            savedQualityPipelineCaptured = true;
        }

        runtimeAssetQualityLevel = activeLevel;
        runtimeUrpAsset = UnityEngine.Object.Instantiate(current);
        runtimeUrpAsset.name = current.name + " (Runtime)";
        runtimeUrpAsset.hideFlags = HideFlags.DontSave;
        QualitySettings.renderPipeline = runtimeUrpAsset;

        RegisterCleanupHook();
    }

    static void ReleaseRuntimeUrpAsset()
    {
        if (savedQualityPipelineCaptured)
        {
            QualitySettings.renderPipeline = savedQualityPipeline;
            savedQualityPipeline = null;
            savedQualityPipelineCaptured = false;
        }

        if (runtimeUrpAsset != null)
        {
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(runtimeUrpAsset);
            else
                UnityEngine.Object.DestroyImmediate(runtimeUrpAsset);
            runtimeUrpAsset = null;
        }

        runtimeAssetQualityLevel = -1;
    }

    static void ApplyUrpAssetSettings(UniversalRenderPipelineAsset asset)
    {
        bool anyShadows = GameSettings.SunShadow != SunShadowQuality.Off
            || GameSettings.PointLightShadows != PointLightShadowMode.Off;

        asset.mainLightShadowmapResolution = GameSettings.SunShadowResolution;
        asset.shadowDistance = anyShadows ? GameSettings.ShadowDistance : 0f;
        asset.shadowCascadeCount = GameSettings.SunShadowCascades;
        asset.additionalLightsShadowmapResolution = GameSettings.AdditionalLightShadowAtlasResolution;
        // STP upscaling below full scale; it is temporal, and URP runs neither TAA nor STP with MSAA on.
        float scale = GameSettings.RenderScale;
        bool stp = scale < 1f && SystemInfo.supportsComputeShaders;
        asset.renderScale = scale;
        asset.upscalingFilter = stp ? UpscalingFilterSelection.STP : UpscalingFilterSelection.Auto;
        bool temporal = stp || GameSettings.ScreenAa == ScreenAntialiasing.Taa;
        asset.msaaSampleCount = temporal ? GameSettings.MsaaOff : GameSettings.MsaaSamples;
    }

    static void ApplyTextureSettings()
    {
        int aniso = GameSettings.Anisotropic;
        QualitySettings.anisotropicFiltering = aniso > 0 ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Disable;
        if (aniso > 0)
            Texture.SetGlobalAnisotropicFilteringLimits(aniso, aniso);
        QualitySettings.globalTextureMipmapLimit = (int)GameSettings.Textures;
    }

    static void ApplySsaoFeature(UniversalRenderPipelineAsset asset)
    {
        // SSAO Low vs High internal quality (sample count, downsample, blur) comes from each quality level's renderer asset;
        // SetActive keeps the runtime on/off override working across all levels.
        bool wantSsao = GameSettings.Ssao != SsaoQuality.Off;
        var rendererList = asset.rendererDataList;
        for (int i = 0; i < rendererList.Length; i++)
        {
            var data = rendererList[i];
            if (data == null || data.rendererFeatures == null) continue;
            var features = data.rendererFeatures;
            for (int f = 0; f < features.Count; f++)
            {
                if (features[f] is ScreenSpaceAmbientOcclusion ssao)
                {
                    if (!originalFeatureActive.ContainsKey(ssao))
                        originalFeatureActive[ssao] = ssao.isActive;
                    if (ssao.isActive != wantSsao)
                        ssao.SetActive(wantSsao);
                }
            }
        }
    }

    static void ApplyPostProcessingVolume()
    {
        if (!Application.isPlaying) return;

        if (runtimeVolumeObject == null)
        {
            runtimeVolumeObject = new GameObject("GraphicsPostProcessVolume");
            runtimeVolumeObject.hideFlags = HideFlags.DontSave;
            UnityEngine.Object.DontDestroyOnLoad(runtimeVolumeObject);

            var volume = runtimeVolumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = PostProcessVolumePriority;
            volume.weight = 1f;

            runtimeVolumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            runtimeVolumeProfile.name = "GraphicsRuntimeVolumeProfile";
            runtimeVolumeProfile.hideFlags = HideFlags.DontSave;
            volume.sharedProfile = runtimeVolumeProfile;

            runtimeBloom = runtimeVolumeProfile.Add<Bloom>(overrides: true);
            runtimeVignette = runtimeVolumeProfile.Add<Vignette>(overrides: true);
            runtimeColorAdjustments = runtimeVolumeProfile.Add<ColorAdjustments>(overrides: true);
            runtimeMotionBlur = runtimeVolumeProfile.Add<MotionBlur>(overrides: true);
            runtimeTonemapping = runtimeVolumeProfile.Add<Tonemapping>(overrides: true);
            runtimeWhiteBalance = runtimeVolumeProfile.Add<WhiteBalance>(overrides: true);
            runtimeSplitToning = runtimeVolumeProfile.Add<SplitToning>(overrides: true);
            runtimeDepthOfField = runtimeVolumeProfile.Add<DepthOfField>(overrides: true);
            runtimeFilmGrain = runtimeVolumeProfile.Add<FilmGrain>(overrides: true);
            runtimeChromaticAberration = runtimeVolumeProfile.Add<ChromaticAberration>(overrides: true);
            RegisterCleanupHook();
        }

        bool bloomOn = GameSettings.Bloom;
        runtimeBloom.active = true;
        runtimeBloom.intensity.overrideState = true;
        runtimeBloom.intensity.value = bloomOn ? BloomIntensity : 0f;
        runtimeBloom.threshold.overrideState = true;
        runtimeBloom.threshold.value = BloomThreshold;
        runtimeBloom.scatter.overrideState = true;
        runtimeBloom.scatter.value = BloomScatter;
        runtimeBloom.highQualityFiltering.overrideState = true;
        runtimeBloom.highQualityFiltering.value = true;

        bool extrasOn = GameSettings.VignetteAndColorGrading;
        runtimeVignette.active = true;
        runtimeVignette.intensity.overrideState = true;
        runtimeVignette.intensity.value = extrasOn ? VignetteIntensity : 0f;
        runtimeVignette.smoothness.overrideState = true;
        runtimeVignette.smoothness.value = VignetteSmoothness;

        runtimeColorAdjustments.active = true;
        runtimeColorAdjustments.contrast.overrideState = true;
        runtimeColorAdjustments.contrast.value = extrasOn ? ColorGradingContrast : 0f;
        runtimeColorAdjustments.saturation.overrideState = true;
        runtimeColorAdjustments.saturation.value = extrasOn ? ColorGradingSaturation : 0f;
        runtimeColorAdjustments.postExposure.overrideState = true;
        runtimeColorAdjustments.postExposure.value = GameSettings.Brightness;

        runtimeTonemapping.active = true;
        runtimeTonemapping.mode.overrideState = true;
        runtimeTonemapping.mode.value = TonemappingMode.Neutral;
        runtimeWhiteBalance.active = true;
        runtimeWhiteBalance.temperature.overrideState = true;
        runtimeWhiteBalance.temperature.value = HouseTemperature;
        runtimeSplitToning.active = true;
        runtimeSplitToning.shadows.overrideState = true;
        runtimeSplitToning.shadows.value = HouseShadowTone;
        runtimeSplitToning.highlights.overrideState = true;
        runtimeSplitToning.highlights.value = HouseHighlightTone;
        runtimeSplitToning.balance.overrideState = true;
        runtimeSplitToning.balance.value = HouseSplitBalance;

        runtimeMotionBlur.active = true;
        runtimeMotionBlur.mode.overrideState = true;
        runtimeMotionBlur.mode.value = MotionBlurMode.CameraOnly;
        runtimeMotionBlur.quality.overrideState = true;
        runtimeMotionBlur.quality.value = MotionBlurQuality.Medium;
        runtimeMotionBlur.intensity.overrideState = true;
        runtimeMotionBlur.intensity.value = GameSettings.MotionBlur ? MotionBlurIntensity : 0f;

        runtimeFilmGrain.active = true;
        runtimeFilmGrain.type.overrideState = true;
        runtimeFilmGrain.type.value = FilmGrainLookup.Medium1;
        runtimeFilmGrain.intensity.overrideState = true;
        runtimeFilmGrain.intensity.value = GameSettings.FilmGrain ? FilmGrainIntensity : 0f;

        runtimeChromaticAberration.active = true;
        runtimeChromaticAberration.intensity.overrideState = true;
        runtimeChromaticAberration.intensity.value = GameSettings.ChromaticAberration ? ChromaticAberrationIntensity : 0f;

        runtimeDepthOfField.active = true;
        ApplyDepthOfField();
    }

    /// <summary>
    /// Distance from the camera to whoever the player is talking to at the counter; 0 when nobody. Blurs the background
    /// if «Profundidad de campo» is on.
    /// </summary>
    public static void SetConversationFocus(float metres)
    {
        if (Mathf.Abs(metres - conversationFocus) < DofFocusEpsilon) return;
        conversationFocus = metres;
        ApplyDepthOfField();
    }

    static void ApplyDepthOfField()
    {
        if (runtimeDepthOfField == null) return;
        bool on = conversationFocus > 0f && GameSettings.DepthOfField;
        runtimeDepthOfField.mode.overrideState = true;
        runtimeDepthOfField.mode.value = on ? DepthOfFieldMode.Gaussian : DepthOfFieldMode.Off;
        if (!on) return;
        float start = conversationFocus + DofSharpBeyondMetres;
        runtimeDepthOfField.gaussianStart.overrideState = true;
        runtimeDepthOfField.gaussianStart.value = start;
        runtimeDepthOfField.gaussianEnd.overrideState = true;
        runtimeDepthOfField.gaussianEnd.value = start + DofBlurRampMetres;
        runtimeDepthOfField.gaussianMaxRadius.overrideState = true;
        runtimeDepthOfField.gaussianMaxRadius.value = DofMaxRadius;
        runtimeDepthOfField.highQualitySampling.overrideState = true;
        runtimeDepthOfField.highQualitySampling.value = true;
    }

    static void RefreshSceneDetails()
    {
        if (!Application.isPlaying) return;

        AdventurerNpc.RefreshAllDistances();
        var figures = UnityEngine.Object.FindObjectsByType<AdventurerFigure>();
        for (int i = 0; i < figures.Length; i++)
            figures[i].RefreshClothSetting();
    }

    static void RegisterCleanupHook()
    {
#if UNITY_EDITOR
        if (editorHookRegistered) return;
        editorHookRegistered = true;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
#endif
    }

#if UNITY_EDITOR
    static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingPlayMode) return;
        RestoreEditorAssets();
    }

    static void RestoreEditorAssets()
    {
        foreach (var pair in originalFeatureActive)
        {
            if (pair.Key != null)
                pair.Key.SetActive(pair.Value);
        }
        originalFeatureActive.Clear();

        if (savedQualityPipelineCaptured)
        {
            if (runtimeAssetQualityLevel >= 0
                && runtimeAssetQualityLevel < QualitySettings.names.Length
                && QualitySettings.GetQualityLevel() != runtimeAssetQualityLevel)
            {
                QualitySettings.SetQualityLevel(runtimeAssetQualityLevel, applyExpensiveChanges: false);
            }
            QualitySettings.renderPipeline = savedQualityPipeline;
            savedQualityPipeline = null;
            savedQualityPipelineCaptured = false;
        }

        if (runtimeUrpAsset != null)
        {
            UnityEngine.Object.DestroyImmediate(runtimeUrpAsset);
            runtimeUrpAsset = null;
        }
        runtimeAssetQualityLevel = -1;

        if (savedInitialQualityLevel >= 0 && savedInitialQualityLevel < QualitySettings.names.Length)
        {
            QualitySettings.SetQualityLevel(savedInitialQualityLevel, applyExpensiveChanges: true);
            savedInitialQualityLevel = -1;
        }

        if (runtimeVolumeProfile != null)
        {
            UnityEngine.Object.DestroyImmediate(runtimeVolumeProfile);
            runtimeVolumeProfile = null;
        }

        if (runtimeVolumeObject != null)
        {
            UnityEngine.Object.DestroyImmediate(runtimeVolumeObject);
            runtimeVolumeObject = null;
        }

        runtimeBloom = null;
        runtimeVignette = null;
        runtimeColorAdjustments = null;
        runtimeMotionBlur = null;
        runtimeTonemapping = null;
        runtimeWhiteBalance = null;
        runtimeSplitToning = null;
        runtimeDepthOfField = null;
        runtimeFilmGrain = null;
        runtimeChromaticAberration = null;
        guildCamera = null;
        outingCamera = null;
        missingQualityLevelLogged = false;
    }
#endif
}
