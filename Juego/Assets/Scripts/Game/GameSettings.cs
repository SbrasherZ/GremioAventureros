using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

public enum GameLanguage
{
    Spanish = 0,
    English = 1,
}

public enum GraphicsLevel
{
    Low = 0,
    Medium = 1,
    High = 2,
    Custom = 3,
}

public enum SunShadowQuality
{
    Off = 0,
    Low = 1,
    Medium = 2,
    High = 3,
}

public enum PointLightShadowMode
{
    Off = 0,
    Nearest4 = 1,
    AllNear = 2,
}

public enum SkinQuality
{
    Simple = 0,   // Low: grey two-tone shade, sun and sky only
    Smooth = 1,   // Medium: warm shade, brightness cap, torches and lamps, blotchy redness
    Detailed = 2, // High: soft edge, warm terminator, rim light, outline, pores, sheen and freckles up close
}

// Grass, ferns, bushes and trees: how many are scattered (on the next build of a zone) and how far they are drawn (live).
public enum VegetationQuality
{
    Low = 0,
    Medium = 1,
    High = 2,
}

// The value is the mip levels dropped from every texture (QualitySettings.globalTextureMipmapLimit).
public enum TextureQuality
{
    High = 0,   // 2K maps as made
    Medium = 1, // half size
    Low = 2,    // quarter size
}

// Post-process anti-aliasing on the player's camera; TAA turns MSAA off (URP cannot run both).
public enum ScreenAntialiasing
{
    None = 0,
    Fxaa = 1,
    Smaa = 2,
    Taa = 3,
}

public enum SsaoQuality
{
    Off = 0,
    Low = 1,
    High = 2,
}

public readonly struct GraphicsPreset : IEquatable<GraphicsPreset>
{
    public readonly SunShadowQuality SunShadow;
    public readonly float ShadowDistance;
    public readonly bool SoftShadows;
    public readonly PointLightShadowMode PointLightShadows;
    public readonly SsaoQuality Ssao;
    public readonly bool Bloom;
    public readonly bool VignetteAndColorGrading;
    public readonly int MsaaSamples;
    public readonly float FigureDistance;
    public readonly float HairPhysicsDistance;
    public readonly bool ArmourCloth;
    public readonly bool HairShine;
    public readonly SkinQuality Skin;
    public readonly int Anisotropic;
    public readonly TextureQuality Textures;
    public readonly ScreenAntialiasing ScreenAa;
    public readonly VegetationQuality Vegetation;

    public GraphicsPreset(
        SunShadowQuality sunShadow,
        float shadowDistance,
        bool softShadows,
        PointLightShadowMode pointLightShadows,
        SsaoQuality ssao,
        bool bloom,
        bool vignetteAndColorGrading,
        int msaaSamples,
        float figureDistance,
        float hairPhysicsDistance,
        bool armourCloth,
        bool hairShine,
        SkinQuality skin,
        int anisotropic,
        TextureQuality textures,
        ScreenAntialiasing screenAa,
        VegetationQuality vegetation)
    {
        SunShadow = sunShadow;
        ShadowDistance = shadowDistance;
        SoftShadows = softShadows;
        PointLightShadows = pointLightShadows;
        Ssao = ssao;
        Bloom = bloom;
        VignetteAndColorGrading = vignetteAndColorGrading;
        MsaaSamples = msaaSamples;
        FigureDistance = figureDistance;
        HairPhysicsDistance = hairPhysicsDistance;
        ArmourCloth = armourCloth;
        HairShine = hairShine;
        Skin = skin;
        Anisotropic = anisotropic;
        Textures = textures;
        ScreenAa = screenAa;
        Vegetation = vegetation;
    }

    public bool Equals(GraphicsPreset other) =>
        SunShadow == other.SunShadow
        && Mathf.Approximately(ShadowDistance, other.ShadowDistance)
        && SoftShadows == other.SoftShadows
        && PointLightShadows == other.PointLightShadows
        && Ssao == other.Ssao
        && Bloom == other.Bloom
        && VignetteAndColorGrading == other.VignetteAndColorGrading
        && MsaaSamples == other.MsaaSamples
        && Mathf.Approximately(FigureDistance, other.FigureDistance)
        && Mathf.Approximately(HairPhysicsDistance, other.HairPhysicsDistance)
        && ArmourCloth == other.ArmourCloth
        && HairShine == other.HairShine
        && Skin == other.Skin
        && Anisotropic == other.Anisotropic
        && Textures == other.Textures
        && ScreenAa == other.ScreenAa
        && Vegetation == other.Vegetation;

    public override bool Equals(object obj) => obj is GraphicsPreset other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SunShadow);
        hash.Add(Mathf.RoundToInt(ShadowDistance));
        hash.Add(SoftShadows);
        hash.Add(PointLightShadows);
        hash.Add(Ssao);
        hash.Add(Bloom);
        hash.Add(VignetteAndColorGrading);
        hash.Add(MsaaSamples);
        hash.Add(Mathf.RoundToInt(FigureDistance));
        hash.Add(Mathf.RoundToInt(HairPhysicsDistance));
        hash.Add(ArmourCloth);
        hash.Add(HairShine);
        hash.Add(Skin);
        hash.Add(Anisotropic);
        hash.Add(Textures);
        hash.Add(ScreenAa);
        hash.Add(Vegetation);
        return hash.ToHashCode();
    }

    public static bool operator ==(GraphicsPreset a, GraphicsPreset b) => a.Equals(b);
    public static bool operator !=(GraphicsPreset a, GraphicsPreset b) => !a.Equals(b);
}

public readonly struct ScreenResolutionOption : IEquatable<ScreenResolutionOption>
{
    public readonly int Width;
    public readonly int Height;

    public ScreenResolutionOption(int width, int height)
    {
        Width = width;
        Height = height;
    }

    public bool Equals(ScreenResolutionOption other) => Width == other.Width && Height == other.Height;
    public override bool Equals(object obj) => obj is ScreenResolutionOption other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Width, Height);
    public override string ToString() => $"{Width} × {Height}";
}

/// <summary>
/// Player-configurable audio, input, Twitch chat, screen and PC graphics settings persisted in PlayerPrefs.
/// </summary>
public static class GameSettings
{
    public const string VolumeKey = "gremio.volume";
    public const string SensitivityKey = "gremio.sensibilidad";
    public const string StyleKey = "gremio.estilo";
    public const string UiScaleKey = "gremio.interfaz.escala";
    public const string LanguageKey = "gremio.interfaz.idioma";
    public const string TwitchChannelKey = "gremio.twitch";
    public const string KickChannelKey = "gremio.kick";
    public const string ViewerBalloonsKey = "gremio.twitch.globos";
    public const string SummonSubscribersOnlyKey = "gremio.twitch.solo_suscriptores";

    public const string GraphicsLevelKey = "gremio.graficos.nivel";
    public const string SunShadowKey = "gremio.graficos.sombras_sol";
    public const string ShadowDistanceKey = "gremio.graficos.distancia_sombras";
    public const string SoftShadowsKey = "gremio.graficos.sombras_suaves";
    public const string PointLightShadowsKey = "gremio.graficos.sombras_faroles";
    public const string SsaoKey = "gremio.graficos.ssao";
    public const string BloomKey = "gremio.graficos.bloom";
    public const string VignetteColorKey = "gremio.graficos.vineta_color";
    public const string MsaaKey = "gremio.graficos.msaa";
    public const string FigureDistanceKey = "gremio.graficos.distancia_figuras";
    public const string HairDistanceKey = "gremio.graficos.distancia_pelo";
    public const string ArmourClothKey = "gremio.graficos.tela_armadura";
    public const string HairShineKey = "gremio.graficos.brillo_pelo";
    public const string SkinKey = "gremio.graficos.piel";
    public const string BodyPhysicsKey = "gremio.graficos.fisica_cuerpo";
    public const string AnisotropicKey = "gremio.graficos.anisotropico";
    public const string TextureQualityKey = "gremio.graficos.texturas";
    public const string ScreenAaKey = "gremio.graficos.suavizado_pantalla";
    public const string BrightnessKey = "gremio.pantalla.brillo";
    public const string RenderScaleKey = "gremio.pantalla.escala_render";
    public const string VegetationKey = "gremio.graficos.vegetacion";
    public const string FpsLimitKey = "gremio.pantalla.fps_max";
    public const string MotionBlurKey = "gremio.graficos.desenfoque_movimiento";
    public const string PlanarReflectionsKey = "gremio.graficos.reflejo_planar";
    public const string VolumetricLightShaftsKey = "gremio.graficos.haces_volumetricos";
    public const string DepthOfFieldKey = "gremio.graficos.profundidad_campo";
    public const string FilmGrainKey = "gremio.graficos.grano";
    public const string ChromaticAberrationKey = "gremio.graficos.aberracion";

    public const string ScreenModeKey = "gremio.pantalla.modo";
    public const string ScreenWidthKey = "gremio.pantalla.ancho";
    public const string ScreenHeightKey = "gremio.pantalla.alto";
    public const string VSyncKey = "gremio.pantalla.vsync";
    public const string FovKey = "gremio.pantalla.fov";

    public const float DefaultVolume = 1f;
    public const float MinVolume = 0f;
    public const float MaxVolume = 1f;

    public const float DefaultSensitivity = 1f;
    public const float MinSensitivity = 0.25f;
    public const float MaxSensitivity = 3f;

    public const UiStyle DefaultStyle = UiStyle.Isekai;
    public const GameLanguage DefaultLanguage = GameLanguage.Spanish;

    public const float UiScaleNormal = 1.0f;
    public const float UiScaleLarge = 1.25f;
    public const float UiScaleExtraLarge = 1.5f;
    public const float DefaultUiScale = UiScaleNormal;

    public const bool DefaultViewerBalloons = true;

    // First-run VRAM thresholds (MB) for suggesting Low / Medium / High on PC GPUs.
    // Accounts for drivers reporting slightly below nominal 4 GB (~3900 MB) and 6 GB (~5900 MB).
    public const int MediumVramMinMb = 3500;
    public const int HighVramMinMb = 5800;

    // Shadow map resolutions and cascades.
    public const int SunShadowResolutionLow = 1024;
    public const int SunShadowResolutionMedium = 2048;
    public const int SunShadowResolutionHigh = 4096;

    public const int ShadowCascadesOff = 1;
    public const int ShadowCascadesLow = 2;
    public const int ShadowCascadesMedium = 2;
    public const int ShadowCascadesHigh = 4;

    public const int AdditionalShadowAtlasOff = 1024;
    public const int AdditionalShadowAtlasMedium = 2048;
    public const int AdditionalShadowAtlasHigh = 4096;
    public const int NearestPointLightShadowCount = 4;

    // Shadow distance tuning (metres).
    public const float MinShadowDistance = 15f;
    public const float MaxShadowDistance = 100f;
    public const float ShadowDistanceStep = 5f;
    public const float ShadowDistanceLow = 25f;
    public const float ShadowDistanceMedium = 40f;
    public const float ShadowDistanceHigh = 80f;

    // MSAA sample counts supported by URP.
    public const int MsaaOff = 1;
    public const int Msaa2x = 2;
    public const int Msaa4x = 4;

    // Anisotropic filtering levels (0 = off): ground textures stay sharp at grazing angles.
    public const int AnisoOff = 0;
    public const int Aniso4x = 4;
    public const int Aniso8x = 8;
    public const int Aniso16x = 16;

    // Brightness as post-exposure in EV stops (independent of graphics presets).
    public const float DefaultBrightness = 0f;
    public const float MinBrightness = -1f;
    public const float MaxBrightness = 1f;
    public const float BrightnessStep = 0.1f;

    // Render scale (independent of graphics presets); below 1 the image is upscaled with STP.
    public const float DefaultRenderScale = 1f;
    public const float MinRenderScale = 0.5f;
    public const float MaxRenderScale = 1f;
    public const float RenderScaleStep = 0.05f;

    // Frame-rate caps offered in Pantalla (0 = no cap); only used with VSync off, VSync already paces to the display.
    public static readonly int[] FpsLimits = { 0, 30, 60, 120, 144 };
    public const int DefaultFpsLimit = 0;
    public const int MenuFpsCap = 60;
    public const int UncappedFpsCeiling = 240;

    // Camera effects some players dislike: outside the presets and off until chosen.
    public const bool DefaultMotionBlur = false;
    public const bool DefaultDepthOfField = false;
    public const bool DefaultFilmGrain = false;
    public const bool DefaultChromaticAberration = false;

    // NPC full-figure draw distances (metres).
    public const float FigureDistanceLow = 40f;
    public const float FigureDistanceMedium = 80f;
    public const float FigureDistanceHigh = 120f;

    // Hair spring simulation distances (metres).
    public const float MinHairDistance = 0f;
    public const float MaxHairDistance = 40f;
    public const float HairDistanceLow = 8f;
    public const float HairDistanceMedium = 20f;
    public const float HairDistanceHigh = 35f;

    // Body secondary-motion intensity (independent of graphics presets).
    public const BodyJiggle.Level DefaultBodyPhysics = BodyJiggle.Level.Anime;

    // Guild first-person camera FOV (degrees). Matches Unity Camera's default 60 deg.
    public const float DefaultFov = 60f;
    public const float MinFov = 60f;
    public const float MaxFov = 110f;

    public const FullScreenMode DefaultDisplayMode = FullScreenMode.FullScreenWindow;
    public const bool DefaultVSync = true;

    // Unity ProjectSettings Quality Level names created by Gremio/Crear niveles de gráficos.
    public const string QualityLevelNameLow = "Bajo";
    public const string QualityLevelNameMedium = "Medio";
    public const string QualityLevelNameHigh = "Alto";

    public static readonly GraphicsPreset LowPreset = new GraphicsPreset(
        sunShadow: SunShadowQuality.Low,
        shadowDistance: ShadowDistanceLow,
        softShadows: false,
        pointLightShadows: PointLightShadowMode.Off,
        ssao: SsaoQuality.Off,
        bloom: false,
        vignetteAndColorGrading: false,
        msaaSamples: MsaaOff,
        figureDistance: FigureDistanceLow,
        hairPhysicsDistance: HairDistanceLow,
        armourCloth: false,
        hairShine: false,
        skin: SkinQuality.Simple,
        anisotropic: Aniso4x,
        textures: TextureQuality.Medium,
        screenAa: ScreenAntialiasing.Fxaa,
        vegetation: VegetationQuality.Low);

    public static readonly GraphicsPreset MediumPreset = new GraphicsPreset(
        sunShadow: SunShadowQuality.Medium,
        shadowDistance: ShadowDistanceMedium,
        softShadows: true,
        pointLightShadows: PointLightShadowMode.Nearest4,
        ssao: SsaoQuality.Low,
        bloom: true,
        vignetteAndColorGrading: false,
        msaaSamples: Msaa2x,
        figureDistance: FigureDistanceMedium,
        hairPhysicsDistance: HairDistanceMedium,
        armourCloth: true,
        hairShine: true,
        skin: SkinQuality.Smooth,
        anisotropic: Aniso8x,
        textures: TextureQuality.High,
        screenAa: ScreenAntialiasing.None,
        vegetation: VegetationQuality.Medium);

    public static readonly GraphicsPreset HighPreset = new GraphicsPreset(
        sunShadow: SunShadowQuality.High,
        shadowDistance: ShadowDistanceHigh,
        softShadows: true,
        pointLightShadows: PointLightShadowMode.AllNear,
        ssao: SsaoQuality.High,
        bloom: true,
        vignetteAndColorGrading: true,
        msaaSamples: Msaa4x,
        figureDistance: FigureDistanceHigh,
        hairPhysicsDistance: HairDistanceHigh,
        armourCloth: true,
        hairShine: true,
        skin: SkinQuality.Detailed,
        anisotropic: Aniso16x,
        textures: TextureQuality.High,
        screenAa: ScreenAntialiasing.None,
        vegetation: VegetationQuality.High);

    /// <summary>
    /// Raised after graphics or screen settings are applied outside batch mode.
    /// </summary>
    public static event Action Changed;

    /// <summary>
    /// Suggests a first-run PC graphics preset from GPU dedicated memory in megabytes.
    /// </summary>
    public static GraphicsLevel SuggestGraphicsLevel(int graphicsMemoryMb)
    {
        if (graphicsMemoryMb >= HighVramMinMb) return GraphicsLevel.High;
        if (graphicsMemoryMb >= MediumVramMinMb) return GraphicsLevel.Medium;
        return GraphicsLevel.Low;
    }

    public static GraphicsPreset GetPreset(GraphicsLevel level) => level switch
    {
        GraphicsLevel.Low => LowPreset,
        GraphicsLevel.High => HighPreset,
        _ => MediumPreset,
    };

    /// <summary>
    /// Returns the Unity Quality Level name matching a built-in preset, or null for <see cref="GraphicsLevel.Custom"/>.
    /// </summary>
    public static string QualityLevelNameFor(GraphicsLevel level) => level switch
    {
        GraphicsLevel.Low => QualityLevelNameLow,
        GraphicsLevel.Medium => QualityLevelNameMedium,
        GraphicsLevel.High => QualityLevelNameHigh,
        _ => null,
    };

    /// <summary>
    /// Resolves the Unity Quality Level name ("Bajo", "Medio" or "Alto") backing the given level and options.
    /// </summary>
    public static string ResolveQualityLevelName(GraphicsLevel level, GraphicsPreset values)
    {
        string direct = QualityLevelNameFor(level);
        if (direct != null) return direct;

        // Custom: pick the base level whose renderer and RP asset support the requested SSAO tier, soft shadows and point-light shadows.
        if (values.Ssao == SsaoQuality.High) return QualityLevelNameHigh;
        if (values.Ssao == SsaoQuality.Low) return QualityLevelNameMedium;
        if (values.SoftShadows && values.PointLightShadows == PointLightShadowMode.AllNear) return QualityLevelNameHigh;
        if (values.SoftShadows || values.PointLightShadows != PointLightShadowMode.Off) return QualityLevelNameMedium;
        return QualityLevelNameLow;
    }

    public static string TargetQualityLevelName => ResolveQualityLevelName(GraphicsLevel, CurrentGraphicsSnapshot());

    /// <summary>
    /// Returns the preset matching the supplied values, or <see cref="GraphicsLevel.Custom"/> if none matches.
    /// </summary>
    public static GraphicsLevel MatchPreset(GraphicsPreset values)
    {
        if (values == LowPreset) return GraphicsLevel.Low;
        if (values == MediumPreset) return GraphicsLevel.Medium;
        if (values == HighPreset) return GraphicsLevel.High;
        return GraphicsLevel.Custom;
    }

    public static int SunShadowResolutionFor(SunShadowQuality quality) => quality switch
    {
        SunShadowQuality.High => SunShadowResolutionHigh,
        SunShadowQuality.Medium => SunShadowResolutionMedium,
        _ => SunShadowResolutionLow,
    };

    public static int SunShadowCascadesFor(SunShadowQuality quality) => quality switch
    {
        SunShadowQuality.Off => ShadowCascadesOff,
        SunShadowQuality.Low => ShadowCascadesLow,
        SunShadowQuality.Medium => ShadowCascadesMedium,
        _ => ShadowCascadesHigh,
    };

    public static int AdditionalShadowAtlasFor(PointLightShadowMode mode) => mode switch
    {
        PointLightShadowMode.AllNear => AdditionalShadowAtlasHigh,
        PointLightShadowMode.Nearest4 => AdditionalShadowAtlasMedium,
        _ => AdditionalShadowAtlasOff,
    };

    /// <summary>
    /// Deduplicates screen resolutions by width and height and sorts them highest pixel count first.
    /// </summary>
    public static List<ScreenResolutionOption> UniqueResolutions(IEnumerable<Resolution> rawResolutions)
    {
        var seen = new HashSet<ScreenResolutionOption>();
        var list = new List<ScreenResolutionOption>();
        if (rawResolutions != null)
        {
            foreach (var r in rawResolutions)
            {
                if (r.width <= 0 || r.height <= 0) continue;
                var opt = new ScreenResolutionOption(r.width, r.height);
                if (seen.Add(opt)) list.Add(opt);
            }
        }
        list.Sort((a, b) =>
        {
            long areaCmp = ((long)b.Width * b.Height).CompareTo((long)a.Width * a.Height);
            if (areaCmp != 0) return areaCmp < 0 ? -1 : 1;
            int wCmp = b.Width.CompareTo(a.Width);
            return wCmp != 0 ? wCmp : b.Height.CompareTo(a.Height);
        });
        return list;
    }

    public static List<ScreenResolutionOption> GetAvailableResolutions()
    {
        var list = UniqueResolutions(Screen.resolutions);
        int curW = Screen.width;
        int curH = Screen.height;
        if (curW > 0 && curH > 0)
        {
            var cur = new ScreenResolutionOption(curW, curH);
            if (!list.Contains(cur))
            {
                list.Add(cur);
                list.Sort((a, b) =>
                {
                    long areaCmp = ((long)b.Width * b.Height).CompareTo((long)a.Width * a.Height);
                    if (areaCmp != 0) return areaCmp < 0 ? -1 : 1;
                    return b.Width.CompareTo(a.Width);
                });
            }
        }
        return list;
    }

    static GraphicsLevel DefaultGraphicsLevel => SuggestGraphicsLevel(SystemInfo.graphicsMemorySize);

    static GraphicsPreset ActiveFallbackPreset
    {
        get
        {
            GraphicsLevel level = GraphicsLevel;
            return level == GraphicsLevel.Custom ? GetPreset(DefaultGraphicsLevel) : GetPreset(level);
        }
    }

    public static float Volume
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume), MinVolume, MaxVolume);
        set
        {
            float clamped = Mathf.Clamp(value, MinVolume, MaxVolume);
            if (PlayerPrefs.HasKey(VolumeKey) && Mathf.Approximately(Volume, clamped)) return;
            PlayerPrefs.SetFloat(VolumeKey, clamped);
            PlayerPrefs.Save();
            // Only the listener: the full Apply() resets the window and rescans the lights on every slider tick.
            if (!UnderTest && !BatchMute.Active) AudioListener.volume = clamped;
        }
    }

    public static float MouseSensitivity
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity), MinSensitivity, MaxSensitivity);
        set
        {
            float clamped = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            if (PlayerPrefs.HasKey(SensitivityKey) && Mathf.Approximately(MouseSensitivity, clamped)) return;
            PlayerPrefs.SetFloat(SensitivityKey, clamped);
            PlayerPrefs.Save();
        }
    }

    public static UiStyle Style
    {
        get => (UiStyle)Mathf.Clamp(PlayerPrefs.GetInt(StyleKey, (int)DefaultStyle), (int)UiStyle.Isekai, (int)UiStyle.Ledger);
        set
        {
            UiStyle clamped = (UiStyle)Mathf.Clamp((int)value, (int)UiStyle.Isekai, (int)UiStyle.Ledger);
            if (!PlayerPrefs.HasKey(StyleKey) || Style != clamped)
            {
                PlayerPrefs.SetInt(StyleKey, (int)clamped);
                PlayerPrefs.Save();
            }
            UiTheme.Rebuild();
        }
    }

    public static string TwitchChannel
    {
        get => TwitchIrc.NormalizeChannel(PlayerPrefs.GetString(TwitchChannelKey, "")) ?? "";
        set
        {
            string normalized = TwitchIrc.NormalizeChannel(value) ?? "";
            if (PlayerPrefs.HasKey(TwitchChannelKey) && PlayerPrefs.GetString(TwitchChannelKey, "") == normalized) return;
            PlayerPrefs.SetString(TwitchChannelKey, normalized);
            PlayerPrefs.Save();
        }
    }

    // Kick slug, or the numeric chatroom id typed by hand. Only one of TwitchChannel / KickChannel is set at a time.
    public static string KickChannel
    {
        get => KickProtocol.NormalizeChannel(PlayerPrefs.GetString(KickChannelKey, "")) ?? "";
        set
        {
            string normalized = KickProtocol.NormalizeChannel(value) ?? "";
            if (PlayerPrefs.HasKey(KickChannelKey) && PlayerPrefs.GetString(KickChannelKey, "") == normalized) return;
            PlayerPrefs.SetString(KickChannelKey, normalized);
            PlayerPrefs.Save();
        }
    }

    // A key of its own under test: the streamer's setting must not turn away the tests' viewers.
    static string SummonPrefsKey => UnderTest ? SummonSubscribersOnlyKey + ".prueba" : SummonSubscribersOnlyKey;
    public static bool SummonSubscribersOnly
    {
        get => PlayerPrefs.GetInt(SummonPrefsKey, 0) != 0;
        set
        {
            if (SummonSubscribersOnly == value) return;
            PlayerPrefs.SetInt(SummonPrefsKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static bool ViewerBalloons
    {
        get => PlayerPrefs.GetInt(ViewerBalloonsKey, DefaultViewerBalloons ? 1 : 0) != 0;
        set
        {
            if (PlayerPrefs.HasKey(ViewerBalloonsKey) && ViewerBalloons == value) return;
            PlayerPrefs.SetInt(ViewerBalloonsKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static float UiScale
    {
        get => SanitizeUiScale(PlayerPrefs.GetFloat(UiScaleKey, DefaultUiScale));
        set
        {
            float sanitized = SanitizeUiScale(value);
            if (!PlayerPrefs.HasKey(UiScaleKey) || !Mathf.Approximately(UiScale, sanitized))
            {
                PlayerPrefs.SetFloat(UiScaleKey, sanitized);
                PlayerPrefs.Save();
            }
            UiTheme.Rebuild();
        }
    }

    public static GameLanguage? LanguageOverrideForTest;

    public static GameLanguage Language
    {
        get => (GameLanguage)Mathf.Clamp(PlayerPrefs.GetInt(LanguageKey, (int)DefaultLanguage), (int)GameLanguage.Spanish, (int)GameLanguage.English);
        set
        {
            var clamped = (GameLanguage)Mathf.Clamp((int)value, (int)GameLanguage.Spanish, (int)GameLanguage.English);
            if (PlayerPrefs.HasKey(LanguageKey) && Language == clamped) return;
            PlayerPrefs.SetInt(LanguageKey, (int)clamped);
            PlayerPrefs.Save();
            if (!UnderTest) Changed?.Invoke();
        }
    }

    public static GameLanguage EffectiveLanguage =>
        LanguageOverrideForTest ?? (SafeUnderTestForLanguage() ? DefaultLanguage : Language);

    static bool SafeUnderTestForLanguage()
    {
        try { return UnderTest; }
        catch (System.Security.SecurityException) { return true; }
    }

    public static bool IsEnglish => EffectiveLanguage == GameLanguage.English;

    public static GraphicsLevel GraphicsLevel
    {
        get
        {
            if (!PlayerPrefs.HasKey(GraphicsLevelKey))
                return DefaultGraphicsLevel;
            return (GraphicsLevel)Mathf.Clamp(
                PlayerPrefs.GetInt(GraphicsLevelKey, (int)GraphicsLevel.Medium),
                (int)GraphicsLevel.Low,
                (int)GraphicsLevel.Custom);
        }
    }

    public static SunShadowQuality SunShadow
    {
        get
        {
            int fallback = (int)ActiveFallbackPreset.SunShadow;
            return (SunShadowQuality)Mathf.Clamp(
                PlayerPrefs.GetInt(SunShadowKey, fallback),
                (int)SunShadowQuality.Off,
                (int)SunShadowQuality.High);
        }
        set
        {
            SunShadowQuality clamped = (SunShadowQuality)Mathf.Clamp((int)value, (int)SunShadowQuality.Off, (int)SunShadowQuality.High);
            if (PlayerPrefs.HasKey(SunShadowKey) && SunShadow == clamped) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(SunShadowKey, (int)clamped);
            CommitIndividualChange();
        }
    }

    public static float ShadowDistance
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(ShadowDistanceKey, ActiveFallbackPreset.ShadowDistance), MinShadowDistance, MaxShadowDistance);
        set
        {
            float clamped = Mathf.Clamp(Mathf.Round(value / ShadowDistanceStep) * ShadowDistanceStep, MinShadowDistance, MaxShadowDistance);
            if (PlayerPrefs.HasKey(ShadowDistanceKey) && Mathf.Approximately(ShadowDistance, clamped)) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetFloat(ShadowDistanceKey, clamped);
            CommitIndividualChange();
        }
    }

    public static bool SoftShadows
    {
        get => PlayerPrefs.GetInt(SoftShadowsKey, ActiveFallbackPreset.SoftShadows ? 1 : 0) != 0;
        set
        {
            if (PlayerPrefs.HasKey(SoftShadowsKey) && SoftShadows == value) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(SoftShadowsKey, value ? 1 : 0);
            CommitIndividualChange();
        }
    }

    public static PointLightShadowMode PointLightShadows
    {
        get
        {
            int fallback = (int)ActiveFallbackPreset.PointLightShadows;
            return (PointLightShadowMode)Mathf.Clamp(
                PlayerPrefs.GetInt(PointLightShadowsKey, fallback),
                (int)PointLightShadowMode.Off,
                (int)PointLightShadowMode.AllNear);
        }
        set
        {
            PointLightShadowMode clamped = (PointLightShadowMode)Mathf.Clamp((int)value, (int)PointLightShadowMode.Off, (int)PointLightShadowMode.AllNear);
            if (PlayerPrefs.HasKey(PointLightShadowsKey) && PointLightShadows == clamped) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(PointLightShadowsKey, (int)clamped);
            CommitIndividualChange();
        }
    }

    public static SsaoQuality Ssao
    {
        get
        {
            int fallback = (int)ActiveFallbackPreset.Ssao;
            return (SsaoQuality)Mathf.Clamp(
                PlayerPrefs.GetInt(SsaoKey, fallback),
                (int)SsaoQuality.Off,
                (int)SsaoQuality.High);
        }
        set
        {
            SsaoQuality clamped = (SsaoQuality)Mathf.Clamp((int)value, (int)SsaoQuality.Off, (int)SsaoQuality.High);
            if (PlayerPrefs.HasKey(SsaoKey) && Ssao == clamped) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(SsaoKey, (int)clamped);
            CommitIndividualChange();
        }
    }

    public static bool Bloom
    {
        get => PlayerPrefs.GetInt(BloomKey, ActiveFallbackPreset.Bloom ? 1 : 0) != 0;
        set
        {
            if (PlayerPrefs.HasKey(BloomKey) && Bloom == value) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(BloomKey, value ? 1 : 0);
            CommitIndividualChange();
        }
    }

    public static bool VignetteAndColorGrading
    {
        get => PlayerPrefs.GetInt(VignetteColorKey, ActiveFallbackPreset.VignetteAndColorGrading ? 1 : 0) != 0;
        set
        {
            if (PlayerPrefs.HasKey(VignetteColorKey) && VignetteAndColorGrading == value) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(VignetteColorKey, value ? 1 : 0);
            CommitIndividualChange();
        }
    }

    public static int MsaaSamples
    {
        get => SanitizeMsaa(PlayerPrefs.GetInt(MsaaKey, ActiveFallbackPreset.MsaaSamples));
        set
        {
            int sanitized = SanitizeMsaa(value);
            if (PlayerPrefs.HasKey(MsaaKey) && MsaaSamples == sanitized) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(MsaaKey, sanitized);
            CommitIndividualChange();
        }
    }

    public static float FigureDistance
    {
        get => SanitizeFigureDistance(PlayerPrefs.GetFloat(FigureDistanceKey, ActiveFallbackPreset.FigureDistance));
        set
        {
            float sanitized = SanitizeFigureDistance(value);
            if (PlayerPrefs.HasKey(FigureDistanceKey) && Mathf.Approximately(FigureDistance, sanitized)) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetFloat(FigureDistanceKey, sanitized);
            CommitIndividualChange();
        }
    }

    public static float HairPhysicsDistance
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(HairDistanceKey, ActiveFallbackPreset.HairPhysicsDistance), MinHairDistance, MaxHairDistance);
        set
        {
            float clamped = Mathf.Clamp(Mathf.Round(value), MinHairDistance, MaxHairDistance);
            if (PlayerPrefs.HasKey(HairDistanceKey) && Mathf.Approximately(HairPhysicsDistance, clamped)) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetFloat(HairDistanceKey, clamped);
            CommitIndividualChange();
        }
    }

    public static bool ArmourCloth
    {
        get => PlayerPrefs.GetInt(ArmourClothKey, ActiveFallbackPreset.ArmourCloth ? 1 : 0) != 0;
        set
        {
            if (PlayerPrefs.HasKey(ArmourClothKey) && ArmourCloth == value) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(ArmourClothKey, value ? 1 : 0);
            CommitIndividualChange();
        }
    }

    public static bool HairShine
    {
        get => PlayerPrefs.GetInt(HairShineKey, ActiveFallbackPreset.HairShine ? 1 : 0) != 0;
        set
        {
            if (PlayerPrefs.HasKey(HairShineKey) && HairShine == value) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(HairShineKey, value ? 1 : 0);
            CommitIndividualChange();
        }
    }

    public static SkinQuality Skin
    {
        get => (SkinQuality)Mathf.Clamp(
            PlayerPrefs.GetInt(SkinKey, (int)ActiveFallbackPreset.Skin),
            (int)SkinQuality.Simple,
            (int)SkinQuality.Detailed);
        set
        {
            SkinQuality clamped = (SkinQuality)Mathf.Clamp((int)value, (int)SkinQuality.Simple, (int)SkinQuality.Detailed);
            if (PlayerPrefs.HasKey(SkinKey) && Skin == clamped) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(SkinKey, (int)clamped);
            CommitIndividualChange();
        }
    }

    public static int Anisotropic
    {
        get => SanitizeAniso(PlayerPrefs.GetInt(AnisotropicKey, ActiveFallbackPreset.Anisotropic));
        set
        {
            int clamped = SanitizeAniso(value);
            if (PlayerPrefs.HasKey(AnisotropicKey) && Anisotropic == clamped) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(AnisotropicKey, clamped);
            CommitIndividualChange();
        }
    }

    public static TextureQuality Textures
    {
        get => (TextureQuality)Mathf.Clamp(
            PlayerPrefs.GetInt(TextureQualityKey, (int)ActiveFallbackPreset.Textures),
            (int)TextureQuality.High,
            (int)TextureQuality.Low);
        set
        {
            TextureQuality clamped = (TextureQuality)Mathf.Clamp((int)value, (int)TextureQuality.High, (int)TextureQuality.Low);
            if (PlayerPrefs.HasKey(TextureQualityKey) && Textures == clamped) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(TextureQualityKey, (int)clamped);
            CommitIndividualChange();
        }
    }

    public static ScreenAntialiasing ScreenAa
    {
        get => (ScreenAntialiasing)Mathf.Clamp(
            PlayerPrefs.GetInt(ScreenAaKey, (int)ActiveFallbackPreset.ScreenAa),
            (int)ScreenAntialiasing.None,
            (int)ScreenAntialiasing.Taa);
        set
        {
            ScreenAntialiasing clamped = (ScreenAntialiasing)Mathf.Clamp((int)value, (int)ScreenAntialiasing.None, (int)ScreenAntialiasing.Taa);
            if (PlayerPrefs.HasKey(ScreenAaKey) && ScreenAa == clamped) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(ScreenAaKey, (int)clamped);
            CommitIndividualChange();
        }
    }

    public static VegetationQuality Vegetation
    {
        get => (VegetationQuality)Mathf.Clamp(
            PlayerPrefs.GetInt(VegetationKey, (int)ActiveFallbackPreset.Vegetation),
            (int)VegetationQuality.Low,
            (int)VegetationQuality.High);
        set
        {
            VegetationQuality clamped = (VegetationQuality)Mathf.Clamp((int)value, (int)VegetationQuality.Low, (int)VegetationQuality.High);
            if (PlayerPrefs.HasKey(VegetationKey) && Vegetation == clamped) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(VegetationKey, (int)clamped);
            CommitIndividualChange();
        }
    }

    public static int FpsLimit
    {
        get
        {
            int stored = PlayerPrefs.GetInt(FpsLimitKey, DefaultFpsLimit);
            return Array.IndexOf(FpsLimits, stored) >= 0 ? stored : DefaultFpsLimit;
        }
        set
        {
            int clean = Array.IndexOf(FpsLimits, value) >= 0 ? value : DefaultFpsLimit;
            if (PlayerPrefs.HasKey(FpsLimitKey) && FpsLimit == clean) return;
            PlayerPrefs.SetInt(FpsLimitKey, clean);
            PlayerPrefs.Save();
            ApplyScreen(userInitiated: true);
        }
    }

    public static bool MotionBlur
    {
        get => PlayerPrefs.GetInt(MotionBlurKey, DefaultMotionBlur ? 1 : 0) != 0;
        set => SetCameraEffect(MotionBlurKey, MotionBlur, value);
    }

    public static bool PlanarReflections
    {
        get => PlayerPrefs.GetInt(PlanarReflectionsKey, GraphicsLevel == GraphicsLevel.High ? 1 : 0) != 0;
        set
        {
            if (PlayerPrefs.HasKey(PlanarReflectionsKey) && PlanarReflections == value) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(PlanarReflectionsKey, value ? 1 : 0);
            PlanarWaterReflection.SyncGlobalState(value);
            CommitExtraGraphicsChange();
        }
    }

    public static bool VolumetricLightShafts
    {
        get => PlayerPrefs.GetInt(VolumetricLightShaftsKey, GraphicsLevel != GraphicsLevel.Low ? 1 : 0) != 0;
        set
        {
            if (PlayerPrefs.HasKey(VolumetricLightShaftsKey) && VolumetricLightShafts == value) return;
            EnsureDetailKeysSeeded();
            PlayerPrefs.SetInt(VolumetricLightShaftsKey, value ? 1 : 0);
            CommitExtraGraphicsChange();
        }
    }

    static void CommitExtraGraphicsChange()
    {
        GraphicsLevel matched = MatchPreset(CurrentGraphicsSnapshot());
        bool matchesExtras = matched != GraphicsLevel.Custom
            && PlanarReflections == (matched == GraphicsLevel.High)
            && VolumetricLightShafts == (matched != GraphicsLevel.Low);
        PlayerPrefs.SetInt(GraphicsLevelKey, (int)(matchesExtras ? matched : GraphicsLevel.Custom));
        PlayerPrefs.Save();
        ApplyGraphics();
    }

    public static bool DepthOfField
    {
        get => PlayerPrefs.GetInt(DepthOfFieldKey, DefaultDepthOfField ? 1 : 0) != 0;
        set => SetCameraEffect(DepthOfFieldKey, DepthOfField, value);
    }

    public static bool FilmGrain
    {
        get => PlayerPrefs.GetInt(FilmGrainKey, DefaultFilmGrain ? 1 : 0) != 0;
        set => SetCameraEffect(FilmGrainKey, FilmGrain, value);
    }

    public static bool ChromaticAberration
    {
        get => PlayerPrefs.GetInt(ChromaticAberrationKey, DefaultChromaticAberration ? 1 : 0) != 0;
        set => SetCameraEffect(ChromaticAberrationKey, ChromaticAberration, value);
    }

    static void SetCameraEffect(string key, bool current, bool value)
    {
        if (PlayerPrefs.HasKey(key) && current == value) return;
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
        ApplyGraphics();
    }

    public static float Brightness
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(BrightnessKey, DefaultBrightness), MinBrightness, MaxBrightness);
        set
        {
            float clamped = Mathf.Clamp(Mathf.Round(value / BrightnessStep) * BrightnessStep, MinBrightness, MaxBrightness);
            if (PlayerPrefs.HasKey(BrightnessKey) && Mathf.Approximately(Brightness, clamped)) return;
            PlayerPrefs.SetFloat(BrightnessKey, clamped);
            PlayerPrefs.Save();
            ApplyGraphics();
        }
    }

    public static float RenderScale
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(RenderScaleKey, DefaultRenderScale), MinRenderScale, MaxRenderScale);
        set
        {
            float clamped = Mathf.Clamp(Mathf.Round(value / RenderScaleStep) * RenderScaleStep, MinRenderScale, MaxRenderScale);
            if (PlayerPrefs.HasKey(RenderScaleKey) && Mathf.Approximately(RenderScale, clamped)) return;
            PlayerPrefs.SetFloat(RenderScaleKey, clamped);
            PlayerPrefs.Save();
            ApplyGraphics();
        }
    }

    public static BodyJiggle.Level BodyPhysics
    {
        get => (BodyJiggle.Level)Mathf.Clamp(
            PlayerPrefs.GetInt(BodyPhysicsKey, (int)DefaultBodyPhysics),
            (int)BodyJiggle.Level.Off,
            (int)BodyJiggle.Level.Anime);
        set
        {
            BodyJiggle.Level clamped = (BodyJiggle.Level)Mathf.Clamp(
                (int)value,
                (int)BodyJiggle.Level.Off,
                (int)BodyJiggle.Level.Anime);
            if (PlayerPrefs.HasKey(BodyPhysicsKey) && BodyPhysics == clamped) return;
            PlayerPrefs.SetInt(BodyPhysicsKey, (int)clamped);
            PlayerPrefs.Save();
            if (!GameSettings.UnderTest)
            {
                GraphicsApplier.ApplyBodyPhysics();
                Changed?.Invoke();
            }
        }
    }

    public static FullScreenMode DisplayMode
    {
        get
        {
            int raw = PlayerPrefs.GetInt(ScreenModeKey, (int)DefaultDisplayMode);
            return SanitizeDisplayMode((FullScreenMode)raw);
        }
        set
        {
            FullScreenMode sanitized = SanitizeDisplayMode(value);
            if (PlayerPrefs.HasKey(ScreenModeKey) && DisplayMode == sanitized) return;
            PlayerPrefs.SetInt(ScreenModeKey, (int)sanitized);
            PlayerPrefs.Save();
            ApplyScreen(userInitiated: true);
        }
    }

    public static int ResolutionWidth => PlayerPrefs.GetInt(ScreenWidthKey, 0);
    public static int ResolutionHeight => PlayerPrefs.GetInt(ScreenHeightKey, 0);

    public static ScreenResolutionOption CurrentResolution
    {
        get
        {
            int w = ResolutionWidth;
            int h = ResolutionHeight;
            if (w > 0 && h > 0) return new ScreenResolutionOption(w, h);
            return new ScreenResolutionOption(Screen.width, Screen.height);
        }
    }

    public static void SetResolution(int width, int height)
    {
        if (width <= 0 || height <= 0) return;
        if (PlayerPrefs.HasKey(ScreenWidthKey) && PlayerPrefs.HasKey(ScreenHeightKey)
            && ResolutionWidth == width && ResolutionHeight == height)
            return;
        PlayerPrefs.SetInt(ScreenWidthKey, width);
        PlayerPrefs.SetInt(ScreenHeightKey, height);
        PlayerPrefs.Save();
        ApplyScreen(userInitiated: true);
    }

    public static bool VSync
    {
        get => PlayerPrefs.GetInt(VSyncKey, DefaultVSync ? 1 : 0) != 0;
        set
        {
            if (PlayerPrefs.HasKey(VSyncKey) && VSync == value) return;
            PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0);
            PlayerPrefs.Save();
            ApplyScreen(userInitiated: true);
        }
    }

    public static float FieldOfView
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(FovKey, DefaultFov), MinFov, MaxFov);
        set
        {
            float clamped = Mathf.Clamp(Mathf.Round(value), MinFov, MaxFov);
            if (PlayerPrefs.HasKey(FovKey) && Mathf.Approximately(FieldOfView, clamped)) return;
            PlayerPrefs.SetFloat(FovKey, clamped);
            PlayerPrefs.Save();
            if (!GameSettings.UnderTest)
            {
                GraphicsApplier.ApplyCameraFov();
                Changed?.Invoke();
            }
        }
    }

    // PlayMode tests, in batch mode or in the open editor, must not depend on the player's preferences or see the menu.
    public static bool UnderTest => !PlayerGraphicsForTest && (Application.isBatchMode || testRunner);
    public static bool PlayerGraphicsForTest; // a gallery shot that must go through the player's graphics path, batch mode included
    static bool testRunner;
    static bool menuFrameCapActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetScreenStatics() => menuFrameCapActive = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void DetectTestRun() => testRunner = GameObject.Find("Code-based tests runner");

    // Test-safe effective getters so PlayMode tests keep their baseline look and frame times.
    public static float EffectiveFigureDistance =>
        GameSettings.UnderTest ? AdventurerNpc.DefaultMidLodMetres : FigureDistance;

    // Full detail at any distance under test (galleries photograph figures from cameras the game knows nothing of)
    // and when FigureDistance is set high (High preset or manual max) so distant characters never degrade into low-detail silhouettes.
    public static bool FigureDetailForTest; // true: the game's own distance in a test too
    public static float EffectiveFigureDetailDistance =>
        (GameSettings.UnderTest && !FigureDetailForTest) || (!GameSettings.UnderTest && FigureDistance >= 100f)
            ? float.PositiveInfinity
            : AdventurerNpc.DetailMetres;

    public static float EffectiveHairPhysicsDistance =>
        GameSettings.UnderTest ? HairSpring.SimulateDistance : HairPhysicsDistance;

    public static bool EffectiveArmourCloth =>
        GameSettings.UnderTest ? true : ArmourCloth;

    public static float EffectiveFieldOfView =>
        GameSettings.UnderTest ? DefaultFov : FieldOfView;

    public static float EffectiveUiScale =>
        UnderTest ? DefaultUiScale : UiScale;

    public static int SunShadowResolution => SunShadowResolutionFor(SunShadow);
    public static int SunShadowCascades => SunShadowCascadesFor(SunShadow);
    public static int AdditionalLightShadowAtlasResolution => AdditionalShadowAtlasFor(PointLightShadows);

    public static GraphicsPreset CurrentGraphicsSnapshot() => new GraphicsPreset(
        SunShadow,
        ShadowDistance,
        SoftShadows,
        PointLightShadows,
        Ssao,
        Bloom,
        VignetteAndColorGrading,
        MsaaSamples,
        FigureDistance,
        HairPhysicsDistance,
        ArmourCloth,
        HairShine,
        Skin,
        Anisotropic,
        Textures,
        ScreenAa,
        Vegetation);

    /// <summary>
    /// Selects a built-in preset (Low, Medium or High), persists all its individual values and applies them live.
    /// </summary>
    public static void ApplyPreset(GraphicsLevel level)
    {
        if (level == GraphicsLevel.Custom) return;
        GraphicsPreset preset = GetPreset(level);
        PlayerPrefs.SetInt(GraphicsLevelKey, (int)level);
        WritePresetValues(preset);
        PlayerPrefs.SetInt(PlanarReflectionsKey, level == GraphicsLevel.High ? 1 : 0);
        PlayerPrefs.SetInt(VolumetricLightShaftsKey, level != GraphicsLevel.Low ? 1 : 0);
        PlanarWaterReflection.SyncGlobalState(PlanarReflections);
        PlayerPrefs.Save();
        ApplyGraphics();
    }

    /// <summary>
    /// Applies all persisted audio, screen and graphics settings to Unity, keeping batch test runs pinned to Alto.
    /// </summary>
    public static void Apply()
    {
        if (GameSettings.UnderTest)
        {
            GraphicsApplier.EnsureBatchModeQualityLevel();
            return;
        }
        if (!BatchMute.Active) AudioListener.volume = Volume;
        ApplyScreen(userInitiated: false);
        ApplyGraphics();
    }

    static void ApplyGraphics()
    {
        if (GameSettings.UnderTest)
        {
            GraphicsApplier.EnsureBatchModeQualityLevel();
            return;
        }
        GraphicsApplier.ApplyAll();
        Changed?.Invoke();
    }

    const float FallbackPhysicsHz = 60f; // physics rate when the display does not report its refresh rate
    const float MinPhysicsHz = 50f; // Unity's default step: never coarser than that
    const float MaxPhysicsHz = 240f; // cap the physics cost on very fast displays

    /// <summary>
    /// Returns true only when target screen dimensions or display mode differ from the current display state.
    /// </summary>
    public static bool NeedsScreenResolutionChange(
        int targetWidth,
        int targetHeight,
        FullScreenMode targetMode,
        int currentWidth,
        int currentHeight,
        FullScreenMode currentMode) =>
        targetWidth > 0 && targetHeight > 0
        && (targetWidth != currentWidth || targetHeight != currentHeight || targetMode != currentMode);

    /// <summary>
    /// Resolves Application.targetFrameRate, keeping menus capped and avoiding completely uncapped spins with VSync off.
    /// </summary>
    public static int ResolveTargetFrameRate(bool vsync, int fpsLimit, bool inMenu, float monitorHz)
    {
        if (vsync) return fpsLimit > 0 ? fpsLimit : -1;
        int ceiling = fpsLimit > 0
            ? fpsLimit
            : Mathf.Max(UncappedFpsCeiling, monitorHz > 0f ? Mathf.CeilToInt(monitorHz) : 0);
        return inMenu ? Mathf.Min(ceiling, MenuFpsCap) : ceiling;
    }

    /// <summary>
    /// Caps frame rate while menus pause the world with VSync off so empty scenes do not spin integrated GPUs.
    /// </summary>
    public static void SetMenuFrameCap(bool active)
    {
        if (menuFrameCapActive == active) return;
        menuFrameCapActive = active;
        if (UnderTest) return;
        ApplyFramePacing();
    }

    static void ApplyFramePacing()
    {
        bool vsync = VSync;
        QualitySettings.vSyncCount = vsync ? 1 : 0;
        // Cloth (armour skirts) only moves on physics steps: one step per displayed frame, or a leg crosses a stale skirt.
        // shortcut: matches the refresh rate, so with VSync off or a frame drop some frames still get 0 or 2 steps.
        float hz = (float)Screen.currentResolution.refreshRateRatio.value;
        Application.targetFrameRate = ResolveTargetFrameRate(vsync, FpsLimit, menuFrameCapActive, hz);
        Time.fixedDeltaTime = 1f / Mathf.Clamp(hz > 0f ? hz : FallbackPhysicsHz, MinPhysicsHz, MaxPhysicsHz);
    }

    static void ApplyScreen(bool userInitiated)
    {
        if (GameSettings.UnderTest) return;
        ApplyFramePacing();

        // Avoid hijacking the Unity Editor Game View resolution at Play startup or forcing swapchain resets when size and mode match.
        if (!Application.isEditor || userInitiated)
        {
            var res = CurrentResolution;
            FullScreenMode mode = DisplayMode;
            if (NeedsScreenResolutionChange(res.Width, res.Height, mode, Screen.width, Screen.height, Screen.fullScreenMode))
                Screen.SetResolution(res.Width, res.Height, mode);
        }
        Changed?.Invoke();
    }

    static void EnsureDetailKeysSeeded()
    {
        if (PlayerPrefs.HasKey(SunShadowKey)) return;
        WritePresetValues(ActiveFallbackPreset);
    }

    static void WritePresetValues(GraphicsPreset preset)
    {
        PlayerPrefs.SetInt(SunShadowKey, (int)preset.SunShadow);
        PlayerPrefs.SetFloat(ShadowDistanceKey, preset.ShadowDistance);
        PlayerPrefs.SetInt(SoftShadowsKey, preset.SoftShadows ? 1 : 0);
        PlayerPrefs.SetInt(PointLightShadowsKey, (int)preset.PointLightShadows);
        PlayerPrefs.SetInt(SsaoKey, (int)preset.Ssao);
        PlayerPrefs.SetInt(BloomKey, preset.Bloom ? 1 : 0);
        PlayerPrefs.SetInt(VignetteColorKey, preset.VignetteAndColorGrading ? 1 : 0);
        PlayerPrefs.SetInt(MsaaKey, preset.MsaaSamples);
        PlayerPrefs.SetFloat(FigureDistanceKey, preset.FigureDistance);
        PlayerPrefs.SetFloat(HairDistanceKey, preset.HairPhysicsDistance);
        PlayerPrefs.SetInt(ArmourClothKey, preset.ArmourCloth ? 1 : 0);
        PlayerPrefs.SetInt(HairShineKey, preset.HairShine ? 1 : 0);
        PlayerPrefs.SetInt(SkinKey, (int)preset.Skin);
        PlayerPrefs.SetInt(AnisotropicKey, preset.Anisotropic);
        PlayerPrefs.SetInt(TextureQualityKey, (int)preset.Textures);
        PlayerPrefs.SetInt(ScreenAaKey, (int)preset.ScreenAa);
        PlayerPrefs.SetInt(VegetationKey, (int)preset.Vegetation);
    }

    static void CommitIndividualChange()
    {
        GraphicsLevel matched = MatchPreset(CurrentGraphicsSnapshot());
        PlayerPrefs.SetInt(GraphicsLevelKey, (int)matched);
        PlayerPrefs.Save();
        ApplyGraphics();
    }

    static int SanitizeMsaa(int samples)
    {
        if (samples >= Msaa4x) return Msaa4x;
        if (samples >= Msaa2x) return Msaa2x;
        return MsaaOff;
    }

    static int SanitizeAniso(int level)
    {
        if (level >= Aniso16x) return Aniso16x;
        if (level >= Aniso8x) return Aniso8x;
        if (level >= Aniso4x) return Aniso4x;
        return AnisoOff;
    }

    static float SanitizeFigureDistance(float distance)
    {
        float dLow = Mathf.Abs(distance - FigureDistanceLow);
        float dMed = Mathf.Abs(distance - FigureDistanceMedium);
        float dHigh = Mathf.Abs(distance - FigureDistanceHigh);
        if (dLow <= dMed && dLow <= dHigh) return FigureDistanceLow;
        if (dMed <= dHigh) return FigureDistanceMedium;
        return FigureDistanceHigh;
    }

    static float SanitizeUiScale(float scale)
    {
        float dNormal = Mathf.Abs(scale - UiScaleNormal);
        float dLarge = Mathf.Abs(scale - UiScaleLarge);
        float dExtra = Mathf.Abs(scale - UiScaleExtraLarge);
        if (dNormal <= dLarge && dNormal <= dExtra) return UiScaleNormal;
        if (dLarge <= dExtra) return UiScaleLarge;
        return UiScaleExtraLarge;
    }

    static FullScreenMode SanitizeDisplayMode(FullScreenMode mode) => mode switch
    {
        FullScreenMode.ExclusiveFullScreen => FullScreenMode.ExclusiveFullScreen,
        FullScreenMode.Windowed => FullScreenMode.Windowed,
        _ => FullScreenMode.FullScreenWindow,
    };
}
