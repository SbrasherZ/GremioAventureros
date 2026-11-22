using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Applies PC graphics and camera settings to a runtime clone of the URP asset, renderer features,
/// a runtime post-processing Volume, and active scene actors without mutating shared project assets.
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

    static RenderPipelineAsset savedQualityPipeline;
    static bool savedQualityPipelineCaptured;
    static UniversalRenderPipelineAsset runtimeUrpAsset;
    static readonly Dictionary<ScriptableRendererFeature, bool> originalFeatureActive = new Dictionary<ScriptableRendererFeature, bool>();

    static GameObject runtimeVolumeObject;
    static VolumeProfile runtimeVolumeProfile;
    static Bloom runtimeBloom;
    static Vignette runtimeVignette;
    static ColorAdjustments runtimeColorAdjustments;

    static Camera guildCamera;

#if UNITY_EDITOR
    static bool editorHookRegistered;
#endif

    public static Camera GuildCamera => guildCamera;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        savedQualityPipeline = null;
        savedQualityPipelineCaptured = false;
        runtimeUrpAsset = null;
        originalFeatureActive.Clear();
        runtimeVolumeObject = null;
        runtimeVolumeProfile = null;
        runtimeBloom = null;
        runtimeVignette = null;
        runtimeColorAdjustments = null;
        guildCamera = null;
    }

    public static void SetGuildCamera(Camera cam)
    {
        guildCamera = cam;
        if (Application.isBatchMode || cam == null) return;
        ApplyCameraFov();
        var cameraData = cam.GetUniversalAdditionalCameraData();
        if (cameraData != null)
            cameraData.renderPostProcessing = true;
    }

    public static void ClearGuildCamera(Camera cam)
    {
        if (guildCamera == cam) guildCamera = null;
    }

    public static void ApplyCameraFov()
    {
        if (Application.isBatchMode || guildCamera == null) return;
        guildCamera.fieldOfView = GameSettings.EffectiveFieldOfView;
    }

    public static void ApplyAll()
    {
        if (Application.isBatchMode) return;

        EnsureRuntimeUrpAsset();
        if (runtimeUrpAsset != null)
        {
            ApplyUrpAssetSettings(runtimeUrpAsset);
            ApplySsaoFeature(runtimeUrpAsset);
        }

        ApplyPostProcessingVolume();
        ApplyCameraFov();
        RefreshSceneDetails();
    }

    static void EnsureRuntimeUrpAsset()
    {
        if (runtimeUrpAsset != null) return;

        var current = (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
        if (current == null) return;

        if (!savedQualityPipelineCaptured)
        {
            savedQualityPipeline = QualitySettings.renderPipeline;
            savedQualityPipelineCaptured = true;
        }

        runtimeUrpAsset = Object.Instantiate(current);
        runtimeUrpAsset.name = current.name + " (Runtime)";
        runtimeUrpAsset.hideFlags = HideFlags.DontSave;
        QualitySettings.renderPipeline = runtimeUrpAsset;

        RegisterCleanupHook();
    }

    static void ApplyUrpAssetSettings(UniversalRenderPipelineAsset asset)
    {
        bool anyShadows = GameSettings.SunShadow != SunShadowQuality.Off
            || GameSettings.PointLightShadows != PointLightShadowMode.Off;

        asset.mainLightShadowmapResolution = GameSettings.SunShadowResolution;
        asset.shadowDistance = anyShadows ? GameSettings.ShadowDistance : 0f;
        asset.shadowCascadeCount = GameSettings.SunShadowCascades;
        asset.additionalLightsShadowmapResolution = GameSettings.AdditionalLightShadowAtlasResolution;
        asset.msaaSampleCount = GameSettings.MsaaSamples;
    }

    static void ApplySsaoFeature(UniversalRenderPipelineAsset asset)
    {
        // Note: ScreenSpaceAmbientOcclusion.SetActive toggles SSAO on/off at runtime.
        // Low vs High SSAO internal quality (sample count/downsample/blur) is internal in URP and requires separate renderer assets.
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
            Object.DontDestroyOnLoad(runtimeVolumeObject);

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
    }

    static void RefreshSceneDetails()
    {
        if (!Application.isPlaying) return;

        AdventurerNpc.RefreshAllDistances();
        var figures = Object.FindObjectsByType<AdventurerFigure>();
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
            QualitySettings.renderPipeline = savedQualityPipeline;
            savedQualityPipeline = null;
            savedQualityPipelineCaptured = false;
        }

        if (runtimeUrpAsset != null)
        {
            Object.DestroyImmediate(runtimeUrpAsset);
            runtimeUrpAsset = null;
        }

        if (runtimeVolumeProfile != null)
        {
            Object.DestroyImmediate(runtimeVolumeProfile);
            runtimeVolumeProfile = null;
        }

        if (runtimeVolumeObject != null)
        {
            Object.DestroyImmediate(runtimeVolumeObject);
            runtimeVolumeObject = null;
        }

        runtimeBloom = null;
        runtimeVignette = null;
        runtimeColorAdjustments = null;
        guildCamera = null;
    }
#endif
}
