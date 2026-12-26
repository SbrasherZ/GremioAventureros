using System;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;

// Procedural sky controller: owns the Gremio/Sky skybox material and drives its colours,
// sun/moon positions, daily sunrise/sunset palettes, stars, clouds, and Blood Moon tint.
public class SkyPainter
{
    const string ShaderResourcePath = "Cielo/GremioSky";
    const string ShaderName = "Gremio/Sky";

    const float SkyProbeSize = 10000f; // side length in metres of the world-spanning sky reflection probe box
    const int SkyProbeResolution = 128; // cubemap face resolution in pixels for sky-only reflections
    const float SkyProbeInterval = 2f; // minimum unscaled seconds between realtime sky reflection probe refreshes

    const float SunDiscSize = 0.032f;
    const float MoonDiscSize = 0.038f;
    const float NormalMoonHalo = 1.0f;
    const float BloodMoonHalo = 2.4f;
    const float CloudDomeScale = 1.8f;
    const float BaseCloudSpeed = 0.015f;
    const float StormRainThreshold = 0.75f;
    const float RainWindMultiplier = 2.2f;
    const float StormWindMultiplier = 4.0f;
    const float MinGlowStrength = 0.6f, MaxGlowStrength = 1.4f;
    const float MinStarDensity = 0.6f, MaxStarDensity = 1.0f;

    // Day zenith and horizon colours indexed by Season (Spring, Summer, Autumn, Winter).
    static readonly (Color zenith, Color horizon)[] SeasonDaySky =
    {
        (new Color(0.22f, 0.52f, 0.88f), new Color(0.74f, 0.90f, 0.84f)), // Spring: fresh blue, green-white horizon
        (new Color(0.09f, 0.34f, 0.82f), new Color(0.52f, 0.76f, 0.96f)), // Summer: deep saturated blue
        (new Color(0.24f, 0.45f, 0.78f), new Color(0.90f, 0.78f, 0.58f)), // Autumn: warm blue, golden horizon
        (new Color(0.38f, 0.48f, 0.62f), new Color(0.72f, 0.77f, 0.84f)), // Winter: pale cold blue-grey
    };

    // Six daily twilight palettes (horizon, sun glow): naranja, rosa, violeta, dorado, rojo fuego, pastel.
    static readonly (Color horizon, Color glow)[] TwilightPalettes =
    {
        (new Color(0.96f, 0.56f, 0.28f), new Color(1.00f, 0.48f, 0.16f)), // Naranja (orange)
        (new Color(0.95f, 0.58f, 0.68f), new Color(1.00f, 0.45f, 0.60f)), // Rosa (pink)
        (new Color(0.68f, 0.44f, 0.78f), new Color(0.86f, 0.42f, 0.72f)), // Violeta (violet)
        (new Color(0.98f, 0.76f, 0.36f), new Color(1.00f, 0.82f, 0.28f)), // Dorado (gold)
        (new Color(0.92f, 0.34f, 0.22f), new Color(1.00f, 0.28f, 0.12f)), // Rojo fuego (fiery red)
        (new Color(0.94f, 0.74f, 0.72f), new Color(0.98f, 0.78f, 0.58f)), // Pastel
    };

    // Night sky colours: deep blue, never black.
    static readonly Color NightZenith = new Color(0.02f, 0.035f, 0.10f);
    static readonly Color NightHorizon = new Color(0.07f, 0.09f, 0.18f);
    static readonly Color BloodMoonNightHorizon = new Color(0.24f, 0.04f, 0.05f);
    static readonly Color NightGround = new Color(0.03f, 0.035f, 0.06f);
    static readonly Color DayGroundBase = new Color(0.20f, 0.22f, 0.20f);

    static readonly Color SunNoonColor = new Color(1.00f, 0.98f, 0.92f);
    static readonly Color SunLowColor = new Color(1.00f, 0.62f, 0.32f);
    static readonly Color NormalMoonColor = new Color(0.84f, 0.90f, 1.00f);
    static readonly Color BloodMoonColor = new Color(0.88f, 0.14f, 0.10f);
    static readonly Color OvercastSkyTint = new Color(0.50f, 0.53f, 0.58f);
    static readonly Color HeavyCloudGrey = new Color(0.54f, 0.57f, 0.61f);

    static readonly int ZenithColorId = Shader.PropertyToID("_ZenithColor");
    static readonly int HorizonColorId = Shader.PropertyToID("_HorizonColor");
    static readonly int GroundColorId = Shader.PropertyToID("_GroundColor");
    static readonly int SunDirId = Shader.PropertyToID("_SunDir");
    static readonly int SunColorId = Shader.PropertyToID("_SunColor");
    static readonly int SunSizeId = Shader.PropertyToID("_SunSize");
    static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
    static readonly int GlowStrengthId = Shader.PropertyToID("_GlowStrength");
    static readonly int MoonDirId = Shader.PropertyToID("_MoonDir");
    static readonly int MoonColorId = Shader.PropertyToID("_MoonColor");
    static readonly int MoonPhaseId = Shader.PropertyToID("_MoonPhase");
    static readonly int MoonSizeId = Shader.PropertyToID("_MoonSize");
    static readonly int MoonHaloId = Shader.PropertyToID("_MoonHalo");
    static readonly int StarDensityId = Shader.PropertyToID("_StarDensity");
    static readonly int StarBrightnessId = Shader.PropertyToID("_StarBrightness");
    static readonly int StarSeedId = Shader.PropertyToID("_StarSeed");
    static readonly int CloudCoverId = Shader.PropertyToID("_CloudCover");
    static readonly int CloudDarkId = Shader.PropertyToID("_CloudDark");
    static readonly int CloudColorId = Shader.PropertyToID("_CloudColor");
    static readonly int CloudOffsetId = Shader.PropertyToID("_CloudOffset");
    static readonly int CloudScaleId = Shader.PropertyToID("_CloudScale");

    readonly Material material;
    ReflectionProbe probe;
    bool probeRendered;
    float lastProbeRenderTime;
    Camera configuredCamera;
    bool hasDaySeed;
    int lastDaySeed;
    int sunriseIndex;
    int sunsetIndex;
    float dailyGlowStrength;
    float dailyStarDensity;
    float dailyStarSeed;
    Vector2 windDir;
    Vector2 cloudOffset;

    public SkyPainter()
    {
        var shader = Resources.Load<Shader>(ShaderResourcePath) ?? Shader.Find(ShaderName);
        if (shader == null) return;

        material = new Material(shader);
        RenderSettings.skybox = material;
        ConfigureMainCamera();
        EnsureProbe();
    }

    void EnsureProbe()
    {
        if (probe != null) return;

        var go = new GameObject("Sky Reflection Probe");
        probe = go.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.cullingMask = 0;
        probe.clearFlags = ReflectionProbeClearFlags.Skybox;
        probe.size = Vector3.one * SkyProbeSize;
        probe.resolution = SkyProbeResolution;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        probeRendered = false;
    }

    void ConfigureMainCamera()
    {
        var cam = GraphicsApplier.ActiveCamera;
        if (cam != null && cam != configuredCamera)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            configuredCamera = cam;
        }
    }

    void RollDayParameters(int daySeed)
    {
        if (hasDaySeed && daySeed == lastDaySeed) return;
        hasDaySeed = true;
        lastDaySeed = daySeed;

        var rng = new System.Random(daySeed);
        sunriseIndex = rng.Next(TwilightPalettes.Length);
        sunsetIndex = (sunriseIndex + 1 + rng.Next(TwilightPalettes.Length - 1)) % TwilightPalettes.Length;
        dailyGlowStrength = MinGlowStrength + (float)rng.NextDouble() * (MaxGlowStrength - MinGlowStrength);
        dailyStarDensity = MinStarDensity + (float)rng.NextDouble() * (MaxStarDensity - MinStarDensity);
        dailyStarSeed = (float)(rng.NextDouble() * 1000.0);

        float windAngle = (float)(rng.NextDouble() * Math.PI * 2.0);
        windDir = new Vector2(Mathf.Cos(windAngle), Mathf.Sin(windAngle));
    }

    // sunDir must be the unit vector pointing toward the sun in the sky (not the light's forward vector).
    public void Paint(
        Vector3 sunDir,
        float dayFraction,
        Season season,
        int daySeed,
        float cloudCover,
        float rainStrength,
        bool darkClouds,
        bool bloodMoon,
        float moonPhase)
    {
        if (material == null) return;
        if (RenderSettings.skybox != material) RenderSettings.skybox = material;
        ConfigureMainCamera();
        RollDayParameters(daySeed);

        sunDir = sunDir.sqrMagnitude > 0.0001f ? sunDir.normalized : Vector3.up;
        Vector3 moonDir = -sunDir;
        float cover = Mathf.Clamp01(cloudCover);
        float rain = Mathf.Clamp01(rainStrength);

        // Blend between night sky and seasonal day sky by sun height, then overlay sunrise or sunset palette.
        float dayFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.08f, 0.32f, sunDir.y));
        float twilightWeight = Mathf.Exp(-Mathf.Pow((sunDir.y - 0.04f) / 0.16f, 2f));
        bool isMorning = dayFraction < 0.32f || dayFraction > 0.85f;
        var twilight = TwilightPalettes[isMorning ? sunriseIndex : sunsetIndex];

        var daySky = SeasonDaySky[Mathf.Clamp((int)season, 0, SeasonDaySky.Length - 1)];
        Color nightHorizon = bloodMoon ? Color.Lerp(NightHorizon, BloodMoonNightHorizon, 0.78f) : NightHorizon;
        Color zenith = Color.Lerp(NightZenith, daySky.zenith, dayFactor);
        Color horizon = Color.Lerp(nightHorizon, daySky.horizon, dayFactor);
        if (GuildBootstrap.ActiveWorldEventForSky == WorldEventKind.ManaEclipse)
        {
            zenith = Color.Lerp(zenith, new Color(0.14f, 0.08f, 0.34f), 0.42f);
            horizon = Color.Lerp(horizon, new Color(0.28f, 0.16f, 0.56f), 0.35f);
        }
        else if (GuildBootstrap.ActiveWorldEventForSky == WorldEventKind.GreaterBloodMoon)
        {
            zenith = Color.Lerp(zenith, new Color(0.24f, 0.04f, 0.06f), 0.40f);
            horizon = Color.Lerp(horizon, new Color(0.55f, 0.09f, 0.08f), 0.45f);
        }
        else if (GuildBootstrap.ActiveWorldEventForSky == WorldEventKind.HarvestFestival)
        {
            horizon = Color.Lerp(horizon, new Color(1.00f, 0.76f, 0.42f), 0.25f);
        }

        // Mute twilight slightly under heavy rain/overcast, then tint horizon toward the day's twilight colour.
        float clearTwilight = twilightWeight * (1f - rain * 0.65f);
        horizon = Color.Lerp(horizon, twilight.horizon, clearTwilight * 0.85f);
        zenith = Color.Lerp(zenith, twilight.horizon * 0.55f, clearTwilight * 0.25f);

        // Overcast and rain push the sky toward cool grey, scaled down at night.
        float overcast = Mathf.Clamp01(Mathf.Max(rain, Mathf.Max(0f, cover - 0.5f) * 1.4f));
        Color weatherGrey = OvercastSkyTint * Mathf.Lerp(0.18f, 1f, dayFactor);
        zenith = Color.Lerp(zenith, weatherGrey * 0.85f, overcast * 0.65f);
        horizon = Color.Lerp(horizon, weatherGrey, overcast * 0.70f);

        Color ground = Color.Lerp(NightGround, Color.Lerp(horizon, DayGroundBase, 0.65f), dayFactor);

        float lowSun = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.0f, sunDir.y));
        Color sunCol = Color.Lerp(SunNoonColor, SunLowColor, lowSun) * (1f - overcast * 0.5f);

        // Moon: deep red with a larger halo under a Blood Moon, full phase (0.5) forced during Blood Moon.
        Color moonCol = bloodMoon ? BloodMoonColor : NormalMoonColor;
        float effectivePhase = bloodMoon ? 0.5f : Mathf.Clamp01(moonPhase);
        float moonHalo = bloodMoon ? BloodMoonHalo : NormalMoonHalo;

        // Stars fade in after sunset and disappear at dawn.
        float starBrightness = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, -0.15f, sunDir.y));

        // Clouds: grey when thick, near-black during dark clouds, rain, or storm; wind faster in a storm.
        float highCover = Mathf.InverseLerp(0.45f, 1f, cover);
        Color cloudBase = Color.Lerp(Color.white, HeavyCloudGrey, highCover);
        cloudBase = Color.Lerp(cloudBase, twilight.glow, clearTwilight * 0.55f);
        Color cloudCol = Color.Lerp(nightHorizon * 1.35f, cloudBase, dayFactor);

        float cloudDark = darkClouds ? 0.85f : 0f;
        if (rain > 0f) cloudDark = Mathf.Max(cloudDark, Mathf.Lerp(0.75f, 0.96f, rain));
        else if (cover > 0.7f) cloudDark = Mathf.Max(cloudDark, (cover - 0.7f) * 0.6f);

        float windMult = rain >= StormRainThreshold ? StormWindMultiplier
            : rain > 0.05f ? RainWindMultiplier
            : 1f;
        cloudOffset += windDir * (BaseCloudSpeed * windMult * Time.deltaTime);

        material.SetColor(ZenithColorId, zenith);
        material.SetColor(HorizonColorId, horizon);
        material.SetColor(GroundColorId, ground);
        material.SetVector(SunDirId, sunDir);
        material.SetColor(SunColorId, sunCol);
        material.SetFloat(SunSizeId, SunDiscSize);
        material.SetColor(GlowColorId, twilight.glow);
        material.SetFloat(GlowStrengthId, dailyGlowStrength * (1f - overcast * 0.6f));
        material.SetVector(MoonDirId, moonDir);
        material.SetColor(MoonColorId, moonCol);
        material.SetFloat(MoonPhaseId, effectivePhase);
        material.SetFloat(MoonSizeId, MoonDiscSize);
        material.SetFloat(MoonHaloId, moonHalo);
        material.SetFloat(StarDensityId, dailyStarDensity);
        material.SetFloat(StarBrightnessId, starBrightness);
        material.SetFloat(StarSeedId, dailyStarSeed);
        material.SetFloat(CloudCoverId, cover);
        material.SetFloat(CloudDarkId, Mathf.Clamp01(cloudDark));
        material.SetColor(CloudColorId, cloudCol);
        material.SetVector(CloudOffsetId, new Vector4(cloudOffset.x, cloudOffset.y, 0f, 0f));
        material.SetFloat(CloudScaleId, CloudDomeScale);

        EnsureProbe();
        var cam = GraphicsApplier.ActiveCamera;
        probe.transform.position = cam != null ? cam.transform.position : Vector3.zero;
        float now = Time.unscaledTime;
        if (!probeRendered || now - lastProbeRenderTime >= SkyProbeInterval)
        {
            probeRendered = true;
            lastProbeRenderTime = now;
            probe.RenderProbe();
        }
    }
}
