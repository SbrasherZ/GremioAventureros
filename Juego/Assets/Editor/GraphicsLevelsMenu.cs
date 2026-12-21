using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Menu "Gremio": creates/updates Bajo, Medio and Alto URP assets, renderer assets and ProjectSettings Quality Levels.
public static class GraphicsLevelsMenu
{
    const string SettingsFolder = "Assets/Settings";
    const string SourceRpPath = SettingsFolder + "/PC_RPAsset.asset";
    const string SourceRendererPath = SettingsFolder + "/PC_Renderer.asset";
    const string StpIncludeRpPath = SettingsFolder + "/StpInclude_RPAsset.asset";
    const string StpIncludeAssetLabel = "GremioStpInclude";
    const string GlobalSettingsAssetPath = SettingsFolder + "/UniversalRenderPipelineGlobalSettings.asset";
    const string QualitySettingsAssetPath = "ProjectSettings/QualitySettings.asset";
    const string StandalonePlatformName = "Standalone";

    // Internal enum values from URP ScreenSpaceAmbientOcclusionSettings (AOSampleOption & BlurQualityOptions).
    // Note: URP orders both enums descending (High = 0, Medium = 1, Low = 2).
    const int SsaoSamplesHigh = 0;
    const int SsaoSamplesLow = 2;
    const int SsaoBlurHigh = 0;
    const int SsaoBlurMedium = 1;

    // Per-level QualitySettings tuning values.
    const float LodBiasLow = 1.0f;
    const float LodBiasMedium = 1.5f;
    const float LodBiasHigh = 2.0f;
    const int DefaultVSyncCount = 0;
    const int BuiltInAntiAliasingOff = 0;
    const int DefaultQualityLevelIndex = 2; // Alto

    readonly struct LevelSpec
    {
        public readonly string Name;
        public readonly string RpPath;
        public readonly string RendererPath;
        public readonly int SunShadowResolution;
        public readonly float ShadowDistance;
        public readonly int ShadowCascades;
        public readonly bool AdditionalLightShadowsSupported;
        public readonly int AdditionalShadowAtlasResolution;
        public readonly bool SoftShadowsSupported;
        public readonly SoftShadowQuality SoftShadowQuality;
        public readonly int MsaaSamples;
        public readonly bool SupportsHdr;
        public readonly bool SsaoActive;
        public readonly bool SsaoDownsample;
        public readonly int SsaoSamples;
        public readonly int SsaoBlurQuality;
        public readonly UnityEngine.ShadowQuality QualityShadows;
        public readonly UnityEngine.ShadowResolution QualityShadowResolution;
        public readonly AnisotropicFiltering Anisotropic;
        public readonly float LodBias;
        public readonly SkinWeights SkinWeights;

        public LevelSpec(
            string name,
            int sunShadowResolution,
            float shadowDistance,
            int shadowCascades,
            bool additionalLightShadowsSupported,
            int additionalShadowAtlasResolution,
            bool softShadowsSupported,
            SoftShadowQuality softShadowQuality,
            int msaaSamples,
            bool supportsHdr,
            bool ssaoActive,
            bool ssaoDownsample,
            int ssaoSamples,
            int ssaoBlurQuality,
            UnityEngine.ShadowQuality qualityShadows,
            UnityEngine.ShadowResolution qualityShadowResolution,
            AnisotropicFiltering anisotropic,
            float lodBias,
            SkinWeights skinWeights)
        {
            Name = name;
            RpPath = $"{SettingsFolder}/{name}_RPAsset.asset";
            RendererPath = $"{SettingsFolder}/{name}_Renderer.asset";
            SunShadowResolution = sunShadowResolution;
            ShadowDistance = shadowDistance;
            ShadowCascades = shadowCascades;
            AdditionalLightShadowsSupported = additionalLightShadowsSupported;
            AdditionalShadowAtlasResolution = additionalShadowAtlasResolution;
            SoftShadowsSupported = softShadowsSupported;
            SoftShadowQuality = softShadowQuality;
            MsaaSamples = msaaSamples;
            SupportsHdr = supportsHdr;
            SsaoActive = ssaoActive;
            SsaoDownsample = ssaoDownsample;
            SsaoSamples = ssaoSamples;
            SsaoBlurQuality = ssaoBlurQuality;
            QualityShadows = qualityShadows;
            QualityShadowResolution = qualityShadowResolution;
            Anisotropic = anisotropic;
            LodBias = lodBias;
            SkinWeights = skinWeights;
        }
    }

    static readonly LevelSpec[] LevelSpecs =
    {
        new LevelSpec(
            name: GameSettings.QualityLevelNameLow,
            sunShadowResolution: GameSettings.SunShadowResolutionLow,
            shadowDistance: GameSettings.ShadowDistanceLow,
            shadowCascades: GameSettings.ShadowCascadesLow,
            additionalLightShadowsSupported: false,
            additionalShadowAtlasResolution: GameSettings.AdditionalShadowAtlasOff,
            softShadowsSupported: false,
            softShadowQuality: SoftShadowQuality.Low,
            msaaSamples: GameSettings.MsaaOff,
            supportsHdr: false,
            ssaoActive: false,
            ssaoDownsample: true,
            ssaoSamples: SsaoSamplesLow,
            ssaoBlurQuality: SsaoBlurMedium,
            qualityShadows: UnityEngine.ShadowQuality.HardOnly,
            qualityShadowResolution: UnityEngine.ShadowResolution.Low,
            anisotropic: AnisotropicFiltering.Enable,
            lodBias: LodBiasLow,
            skinWeights: SkinWeights.TwoBones),
        new LevelSpec(
            name: GameSettings.QualityLevelNameMedium,
            sunShadowResolution: GameSettings.SunShadowResolutionMedium,
            shadowDistance: GameSettings.ShadowDistanceMedium,
            shadowCascades: GameSettings.ShadowCascadesMedium,
            additionalLightShadowsSupported: true,
            additionalShadowAtlasResolution: GameSettings.AdditionalShadowAtlasMedium,
            softShadowsSupported: true,
            softShadowQuality: SoftShadowQuality.Medium,
            msaaSamples: GameSettings.Msaa2x,
            supportsHdr: true,
            ssaoActive: true,
            ssaoDownsample: true,
            ssaoSamples: SsaoSamplesLow,
            ssaoBlurQuality: SsaoBlurMedium,
            qualityShadows: UnityEngine.ShadowQuality.All,
            qualityShadowResolution: UnityEngine.ShadowResolution.Medium,
            anisotropic: AnisotropicFiltering.ForceEnable,
            lodBias: LodBiasMedium,
            skinWeights: SkinWeights.FourBones),
        new LevelSpec(
            name: GameSettings.QualityLevelNameHigh,
            sunShadowResolution: GameSettings.SunShadowResolutionHigh,
            shadowDistance: GameSettings.ShadowDistanceHigh,
            shadowCascades: GameSettings.ShadowCascadesHigh,
            additionalLightShadowsSupported: true,
            additionalShadowAtlasResolution: GameSettings.AdditionalShadowAtlasHigh,
            softShadowsSupported: true,
            softShadowQuality: SoftShadowQuality.High,
            msaaSamples: GameSettings.Msaa4x,
            supportsHdr: true,
            ssaoActive: true,
            ssaoDownsample: false,
            ssaoSamples: SsaoSamplesHigh,
            ssaoBlurQuality: SsaoBlurHigh,
            qualityShadows: UnityEngine.ShadowQuality.All,
            qualityShadowResolution: UnityEngine.ShadowResolution.High,
            anisotropic: AnisotropicFiltering.ForceEnable,
            lodBias: LodBiasHigh,
            skinWeights: SkinWeights.FourBones),
    };

    [MenuItem("Gremio/Priorizar Direct3D 11 en Windows")]
    public static void PrioritizeDirect3D11OnWindows()
    {
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,
            new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12 });
        AssetDatabase.SaveAssets();
        Debug.Log("GraphicsLevelsMenu: StandaloneWindows64 graphics APIs set to Direct3D11, Direct3D12.");
    }

    [MenuItem("Gremio/Crear niveles de gráficos")]
    public static void CreateGraphicsLevels()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Salí del modo Play antes de crear los niveles de gráficos.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(SourceRpPath) == null)
        {
            Debug.LogError($"No se encontró el asset base de URP en '{SourceRpPath}'. No se hicieron cambios.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(SourceRendererPath) == null)
        {
            Debug.LogError($"No se encontró el renderer base de URP en '{SourceRendererPath}'. No se hicieron cambios.");
            return;
        }

        var createdAssets = new List<string>();
        var updatedAssets = new List<string>();
        var rpAssets = new UniversalRenderPipelineAsset[LevelSpecs.Length];

        for (int i = 0; i < LevelSpecs.Length; i++)
        {
            LevelSpec spec = LevelSpecs[i];

            ScriptableRendererData rendererData = EnsureCopiedAsset<ScriptableRendererData>(
                SourceRendererPath, spec.RendererPath, createdAssets, updatedAssets);
            if (rendererData == null)
            {
                Debug.LogError($"No se pudo crear o cargar '{spec.RendererPath}'. Se canceló la actualización de QualitySettings.");
                return;
            }

            UniversalRenderPipelineAsset rpAsset = EnsureCopiedAsset<UniversalRenderPipelineAsset>(
                SourceRpPath, spec.RpPath, createdAssets, updatedAssets);
            if (rpAsset == null)
            {
                Debug.LogError($"No se pudo crear o cargar '{spec.RpPath}'. Se canceló la actualización de QualitySettings.");
                return;
            }

            ConfigureRenderer(rendererData, spec);
            ConfigureRenderPipelineAsset(rpAsset, rendererData, spec);
            rpAssets[i] = rpAsset;
        }

        if (!ConfigureQualitySettings(rpAssets, out List<string> removedLevels))
            return;

        EnsureStpBuildInclusionAsset(createdAssets, updatedAssets);

        AssetDatabase.SaveAssets();
        if (DefaultQualityLevelIndex < QualitySettings.names.Length)
            QualitySettings.SetQualityLevel(DefaultQualityLevelIndex, applyExpensiveChanges: true);

        LogSummary(createdAssets, updatedAssets, removedLevels);
    }

    public static void EnsureGraphicsLevelsForBuild()
    {
        bool allLevelsReady = QualitySettings.names != null
            && QualitySettings.names.Length == LevelSpecs.Length
            && QualitySettings.names[0] == GameSettings.QualityLevelNameLow
            && QualitySettings.names[1] == GameSettings.QualityLevelNameMedium
            && QualitySettings.names[2] == GameSettings.QualityLevelNameHigh
            && AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(StpIncludeRpPath) != null;

        var includer = GraphicsSettings.GetRenderPipelineSettings<IncludeAdditionalRPAssets>();
        bool stpLabelConfigured = includer != null
            && includer.includeAssetsByLabel
            && includer.labelToInclude == StpIncludeAssetLabel;

        if (!allLevelsReady || !stpLabelConfigured)
            CreateGraphicsLevels();
    }

    // Prevents STPResourceStripper from stripping STP.RuntimeResources compute shaders from Standalone builds (CRA-02),
    // while keeping active quality levels on Auto upscaling so 100% render scale preserves MSAA 2x/4x.
    static void EnsureStpBuildInclusionAsset(List<string> createdAssets, List<string> updatedAssets)
    {
        var stpAsset = EnsureCopiedAsset<UniversalRenderPipelineAsset>(SourceRpPath, StpIncludeRpPath, createdAssets, updatedAssets);
        if (stpAsset == null)
        {
            Debug.LogWarning($"No se pudo crear '{StpIncludeRpPath}' para retener shaders de STP en el build.");
            return;
        }

        stpAsset.upscalingFilter = UpscalingFilterSelection.STP;
        var stpSo = new SerializedObject(stpAsset);
        SerializedProperty upscalerNameProp = stpSo.FindProperty("m_SelectedUpscalerName");
        if (upscalerNameProp != null)
            upscalerNameProp.stringValue = "Spatial-Temporal Post-Processing";
        stpSo.ApplyModifiedPropertiesWithoutUndo();

        string[] existingLabels = AssetDatabase.GetLabels(stpAsset);
        if (System.Array.IndexOf(existingLabels, StpIncludeAssetLabel) < 0)
        {
            var nextLabels = new List<string>(existingLabels) { StpIncludeAssetLabel };
            AssetDatabase.SetLabels(stpAsset, nextLabels.ToArray());
        }
        EditorUtility.SetDirty(stpAsset);

        var includer = GraphicsSettings.GetRenderPipelineSettings<IncludeAdditionalRPAssets>();
        if (includer != null)
        {
            includer.includeAssetsByLabel = true;
            includer.labelToInclude = StpIncludeAssetLabel;
            var globalAsset = AssetDatabase.LoadAssetAtPath<Object>(GlobalSettingsAssetPath);
            if (globalAsset != null)
                EditorUtility.SetDirty(globalAsset);
        }
    }

    static T EnsureCopiedAsset<T>(
        string sourcePath,
        string targetPath,
        List<string> createdAssets,
        List<string> updatedAssets) where T : Object
    {
        T existing = AssetDatabase.LoadAssetAtPath<T>(targetPath);
        if (existing != null)
        {
            updatedAssets.Add(targetPath);
            return existing;
        }

        if (!AssetDatabase.CopyAsset(sourcePath, targetPath))
        {
            Debug.LogError($"AssetDatabase.CopyAsset falló al copiar '{sourcePath}' hacia '{targetPath}'.");
            return null;
        }

        T copied = AssetDatabase.LoadAssetAtPath<T>(targetPath);
        if (copied == null)
        {
            Debug.LogError($"El asset copiado en '{targetPath}' no se pudo cargar como {typeof(T).Name}.");
            return null;
        }

        createdAssets.Add(targetPath);
        return copied;
    }

    static void ConfigureRenderer(ScriptableRendererData rendererData, LevelSpec spec)
    {
        bool foundSsao = false;
        var features = rendererData.rendererFeatures;
        if (features != null)
        {
            for (int i = 0; i < features.Count; i++)
            {
                var ssao = features[i] as ScreenSpaceAmbientOcclusion;
                if (ssao == null)
                    continue;

                foundSsao = true;
                ssao.SetActive(spec.SsaoActive);

                var ssaoSo = new SerializedObject(ssao);
                SetBoolProperty(ssaoSo, "m_Active", spec.SsaoActive, spec.RendererPath);

                SerializedProperty settingsProp = ssaoSo.FindProperty("m_Settings");
                if (settingsProp != null)
                {
                    SetRelativeBool(settingsProp, "Downsample", spec.SsaoDownsample, spec.RendererPath);
                    SetRelativeInt(settingsProp, "Samples", spec.SsaoSamples, spec.RendererPath);
                    SetRelativeInt(settingsProp, "BlurQuality", spec.SsaoBlurQuality, spec.RendererPath);
                }
                else
                {
                    Debug.LogWarning($"No se encontró 'm_Settings' en la feature SSAO de '{spec.RendererPath}'.");
                }

                ssaoSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(ssao);
            }
        }

        if (!foundSsao)
            Debug.LogWarning($"No se encontró ninguna feature ScreenSpaceAmbientOcclusion en '{spec.RendererPath}'.");

        EditorUtility.SetDirty(rendererData);
    }

    static void ConfigureRenderPipelineAsset(
        UniversalRenderPipelineAsset rpAsset,
        ScriptableRendererData rendererData,
        LevelSpec spec)
    {
        // Public properties supported directly on UniversalRenderPipelineAsset.
        rpAsset.mainLightShadowmapResolution = spec.SunShadowResolution;
        rpAsset.shadowDistance = spec.ShadowDistance;
        rpAsset.shadowCascadeCount = spec.ShadowCascades;
        rpAsset.additionalLightsShadowmapResolution = spec.AdditionalShadowAtlasResolution;
        rpAsset.msaaSampleCount = spec.MsaaSamples;
        rpAsset.supportsHDR = spec.SupportsHdr;

        // Internal-setter fields configured via SerializedObject.
        var rpSo = new SerializedObject(rpAsset);

        SerializedProperty rendererListProp = rpSo.FindProperty("m_RendererDataList");
        if (rendererListProp != null && rendererListProp.isArray)
        {
            rendererListProp.arraySize = 1;
            rendererListProp.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
        }
        else
        {
            Debug.LogWarning($"No se encontró 'm_RendererDataList' en '{spec.RpPath}'.");
        }

        SetIntProperty(rpSo, "m_DefaultRendererIndex", 0, spec.RpPath);
        SerializedProperty legacyRendererProp = rpSo.FindProperty("m_RendererData");
        if (legacyRendererProp != null)
            legacyRendererProp.objectReferenceValue = null;

        SetBoolProperty(rpSo, "m_MainLightShadowsSupported", true, spec.RpPath);
        SetBoolProperty(rpSo, "m_AdditionalLightShadowsSupported", spec.AdditionalLightShadowsSupported, spec.RpPath);
        SetBoolProperty(rpSo, "m_AnyShadowsSupported", true, spec.RpPath);
        SetBoolProperty(rpSo, "m_SoftShadowsSupported", spec.SoftShadowsSupported, spec.RpPath);
        SetIntProperty(rpSo, "m_SoftShadowQuality", (int)spec.SoftShadowQuality, spec.RpPath);

        rpSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rpAsset);
    }

    static bool ConfigureQualitySettings(
        UniversalRenderPipelineAsset[] rpAssets,
        out List<string> removedLevels)
    {
        removedLevels = new List<string>();

        Object[] qualityAssets = AssetDatabase.LoadAllAssetsAtPath(QualitySettingsAssetPath);
        if (qualityAssets == null || qualityAssets.Length == 0 || qualityAssets[0] == null)
        {
            Debug.LogError($"No se pudo cargar '{QualitySettingsAssetPath}'.");
            return false;
        }

        Object qualityAsset = qualityAssets[0];
        var qualitySo = new SerializedObject(qualityAsset);
        SerializedProperty levelsProp = qualitySo.FindProperty("m_QualitySettings");
        if (levelsProp == null || !levelsProp.isArray)
        {
            Debug.LogError($"No se encontró la lista 'm_QualitySettings' en '{QualitySettingsAssetPath}'.");
            return false;
        }

        // Record any template/extra levels that will be removed (e.g. Mobile, PC).
        for (int i = 0; i < levelsProp.arraySize; i++)
        {
            string existingName = levelsProp.GetArrayElementAtIndex(i).FindPropertyRelative("name")?.stringValue;
            if (!string.IsNullOrEmpty(existingName) && !IsTargetLevelName(existingName))
                removedLevels.Add(existingName);
        }

        // If the list does not already match [Bajo, Medio, Alto], seed all 3 slots from the best PC/Alto template entry.
        if (!HasExactTargetLevelNames(levelsProp))
        {
            int templateIndex = FindTemplateLevelIndex(levelsProp);
            if (levelsProp.arraySize > 0)
            {
                if (templateIndex > 0)
                    levelsProp.MoveArrayElement(templateIndex, 0);
                levelsProp.arraySize = 1;
            }
            levelsProp.arraySize = LevelSpecs.Length;
        }

        for (int i = 0; i < LevelSpecs.Length; i++)
        {
            SerializedProperty entry = levelsProp.GetArrayElementAtIndex(i);
            LevelSpec spec = LevelSpecs[i];

            SetRelativeString(entry, "name", spec.Name, QualitySettingsAssetPath);
            SetRelativeInt(entry, "shadows", (int)spec.QualityShadows, QualitySettingsAssetPath);
            SetRelativeInt(entry, "shadowResolution", (int)spec.QualityShadowResolution, QualitySettingsAssetPath);
            SetRelativeInt(entry, "shadowCascades", spec.ShadowCascades, QualitySettingsAssetPath);
            SetRelativeFloat(entry, "shadowDistance", spec.ShadowDistance, QualitySettingsAssetPath);
            SetRelativeInt(entry, "anisotropicTextures", (int)spec.Anisotropic, QualitySettingsAssetPath);
            SetRelativeInt(entry, "antiAliasing", BuiltInAntiAliasingOff, QualitySettingsAssetPath);
            SetRelativeFloat(entry, "lodBias", spec.LodBias, QualitySettingsAssetPath);
            SetRelativeInt(entry, "skinWeights", (int)spec.SkinWeights, QualitySettingsAssetPath);
            SetRelativeInt(entry, "vSyncCount", DefaultVSyncCount, QualitySettingsAssetPath);

            SerializedProperty rpProp = entry.FindPropertyRelative("customRenderPipeline");
            if (rpProp != null)
                rpProp.objectReferenceValue = rpAssets[i];
            else
                Debug.LogWarning($"No se encontró 'customRenderPipeline' en el nivel '{spec.Name}'.");

            // Ensure none of the three PC levels are excluded on Standalone builds (template Mobile excluded Standalone).
            SerializedProperty excludedProp = entry.FindPropertyRelative("excludedTargetPlatforms");
            if (excludedProp != null && excludedProp.isArray)
                excludedProp.ClearArray();
        }

        SetIntProperty(qualitySo, "m_CurrentQuality", DefaultQualityLevelIndex, QualitySettingsAssetPath);

        SerializedProperty perPlatformProp = qualitySo.FindProperty("m_PerPlatformDefaultQuality");
        if (perPlatformProp != null && perPlatformProp.isArray)
        {
            for (int i = 0; i < perPlatformProp.arraySize; i++)
            {
                SerializedProperty pair = perPlatformProp.GetArrayElementAtIndex(i);
                SerializedProperty platformProp = pair.FindPropertyRelative("first");
                SerializedProperty indexProp = pair.FindPropertyRelative("second");
                if (platformProp == null || indexProp == null)
                    continue;

                if (platformProp.stringValue == StandalonePlatformName)
                    indexProp.intValue = DefaultQualityLevelIndex;
                else
                    indexProp.intValue = Mathf.Clamp(indexProp.intValue, 0, LevelSpecs.Length - 1);
            }
        }

        qualitySo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(qualityAsset);
        return true;
    }

    static bool IsTargetLevelName(string name)
    {
        for (int i = 0; i < LevelSpecs.Length; i++)
        {
            if (LevelSpecs[i].Name == name)
                return true;
        }
        return false;
    }

    static bool HasExactTargetLevelNames(SerializedProperty levelsProp)
    {
        if (levelsProp.arraySize != LevelSpecs.Length)
            return false;
        for (int i = 0; i < LevelSpecs.Length; i++)
        {
            string entryName = levelsProp.GetArrayElementAtIndex(i).FindPropertyRelative("name")?.stringValue;
            if (entryName != LevelSpecs[i].Name)
                return false;
        }
        return true;
    }

    static int FindTemplateLevelIndex(SerializedProperty levelsProp)
    {
        int pcFallback = -1;
        for (int i = 0; i < levelsProp.arraySize; i++)
        {
            string entryName = levelsProp.GetArrayElementAtIndex(i).FindPropertyRelative("name")?.stringValue;
            if (entryName == GameSettings.QualityLevelNameHigh)
                return i;
            if (entryName == "PC")
                pcFallback = i;
        }
        return pcFallback >= 0 ? pcFallback : 0;
    }

    static void SetBoolProperty(SerializedObject so, string name, bool value, string assetLabel)
    {
        SerializedProperty prop = so.FindProperty(name);
        if (prop != null) prop.boolValue = value;
        else Debug.LogWarning($"No se encontró la propiedad '{name}' en '{assetLabel}'.");
    }

    static void SetIntProperty(SerializedObject so, string name, int value, string assetLabel)
    {
        SerializedProperty prop = so.FindProperty(name);
        if (prop != null) prop.intValue = value;
        else Debug.LogWarning($"No se encontró la propiedad '{name}' en '{assetLabel}'.");
    }

    static void SetRelativeString(SerializedProperty parent, string name, string value, string assetLabel)
    {
        SerializedProperty prop = parent.FindPropertyRelative(name);
        if (prop != null) prop.stringValue = value;
        else Debug.LogWarning($"No se encontró la propiedad '{name}' en '{assetLabel}'.");
    }

    static void SetRelativeBool(SerializedProperty parent, string name, bool value, string assetLabel)
    {
        SerializedProperty prop = parent.FindPropertyRelative(name);
        if (prop != null) prop.boolValue = value;
        else Debug.LogWarning($"No se encontró la propiedad '{name}' en '{assetLabel}'.");
    }

    static void SetRelativeInt(SerializedProperty parent, string name, int value, string assetLabel)
    {
        SerializedProperty prop = parent.FindPropertyRelative(name);
        if (prop != null) prop.intValue = value;
        else Debug.LogWarning($"No se encontró la propiedad '{name}' en '{assetLabel}'.");
    }

    static void SetRelativeFloat(SerializedProperty parent, string name, float value, string assetLabel)
    {
        SerializedProperty prop = parent.FindPropertyRelative(name);
        if (prop != null) prop.floatValue = value;
        else Debug.LogWarning($"No se encontró la propiedad '{name}' en '{assetLabel}'.");
    }

    static void LogSummary(
        List<string> createdAssets,
        List<string> updatedAssets,
        List<string> removedLevels)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Niveles de gráficos configurados correctamente (Bajo, Medio, Alto; predeterminado: Alto).");
        if (createdAssets.Count > 0)
            sb.AppendLine("Assets creados: " + string.Join(", ", createdAssets));
        if (updatedAssets.Count > 0)
            sb.AppendLine("Assets actualizados: " + string.Join(", ", updatedAssets));
        if (removedLevels.Count > 0)
            sb.AppendLine("Niveles de plantilla quitados de QualitySettings: " + string.Join(", ", removedLevels));
        Debug.Log(sb.ToString().TrimEnd());
    }
}
