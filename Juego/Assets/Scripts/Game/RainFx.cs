using System;
using UnityEngine;
using UnityEngine.Rendering;

// Weather precipitation and storm audio-visual controller: follows the main camera with a box of falling rain streaks,
// synthesizes looping rain and thunder clips from code, muffles under a roof, and pulses lightning flashes during storms.
public sealed class RainFx : MonoBehaviour
{
    public const int MaxDrops = 3500;
    public const float LightningSunBoost = 4f;
    public static readonly Color LightningColor = new Color(0.85f, 0.92f, 1f);

    const float BoxWidth = 30f, BoxDepth = 30f, BoxHeight = 0.5f;
    const float HeightAboveCamera = 15f;
    const float FallSpeed = 14f;
    const float SlantX = 1.5f, SlantZ = 0.7f;
    const float DropLifetime = 1.4f;
    const float DropSize = 0.03f;
    const float StreakVelocityScale = 0.045f;
    const int MaxParticles = 6000;
    static readonly Color DropColor = new Color(0.72f, 0.78f, 0.86f, 0.45f);

    const int SampleRate = 44100;
    const float RainLoopSeconds = 2f;
    const float RainLoopCrossfadeSeconds = 0.15f;
    const float RainClipLowPassAlpha = 0.25f;
    const float RainVolumeScale = 0.5f;
    const float ShelteredVolumeScale = 0.35f;
    const float RainOutdoorCutoffHz = 2400f;
    const float RainShelteredCutoffHz = 550f;

    const float MinFlashInterval = 8f, MaxFlashInterval = 25f;
    const float PrimaryFlashDuration = 0.15f, FlashGapDuration = 0.06f, SecondaryFlashDuration = 0.12f;
    const float SecondaryFlashScale = 0.55f;
    const float TotalFlashDuration = PrimaryFlashDuration + FlashGapDuration + SecondaryFlashDuration;
    const float MinThunderDelay = 0.5f, MaxThunderDelay = 3f;
    const float MinThunderDuration = 1.5f, MaxThunderDuration = 3f;
    const int ThunderClipVariants = 3;
    const float ThunderBrownLeak = 0.995f, ThunderBrownStep = 0.08f, ThunderLowPassAlpha = 0.024f;
    const float ThunderAttackSeconds = 0.06f, ThunderDecayRatio = 0.38f, ThunderTailFadeSeconds = 0.15f;
    const float ThunderVolumeOutdoors = 0.85f, ThunderVolumeSheltered = 0.55f;

    static AudioClip sRainClip;
    static AudioClip[] sThunderClips;
    static Material sStreakMaterial;
    static Texture2D sStreakTexture;

    readonly System.Random rng = new System.Random();

    ParticleSystem rainParticles;
    Transform emitterTransform;
    AudioSource rainSource, thunderSource;
    AudioLowPassFilter rainLowPass;

    bool initialized;
    bool stormActive;
    bool isSheltered;
    float currentStrength;
    float nextFlashIn = -1f;
    float flashElapsed = -1f;
    float thunderIn = -1f;

    public float FlashIntensity { get; private set; }
    public event Action LightningFlashed;

    public static RainFx Create(Transform parent = null)
    {
        var go = new GameObject("Lluvia");
        if (parent) go.transform.SetParent(parent, false);
        return go.AddComponent<RainFx>();
    }

    void Awake() => EnsureInitialized();

    void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        // Rain only needs the master volume (its sources play unscaled); the full Apply would redo resolution and quality.
        if (!GameSettings.UnderTest && !BatchMute.Active) AudioListener.volume = GameSettings.Volume;
        BuildParticles();
        BuildAudio();
    }

    void BuildParticles()
    {
        var psGo = new GameObject("Gotas");
        psGo.SetActive(false);
        emitterTransform = psGo.transform;
        emitterTransform.SetParent(transform, false);

        rainParticles = psGo.AddComponent<ParticleSystem>();
        var main = rainParticles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startLifetime = DropLifetime;
        main.startSpeed = 0f;
        main.startSize = DropSize;
        main.startColor = DropColor;
        main.maxParticles = MaxParticles;

        var shape = rainParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(BoxWidth, BoxHeight, BoxDepth);

        var velocity = rainParticles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(SlantX);
        velocity.y = new ParticleSystem.MinMaxCurve(-FallSpeed);
        velocity.z = new ParticleSystem.MinMaxCurve(SlantZ);

        var emission = rainParticles.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        var psRenderer = psGo.GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        psRenderer.lengthScale = 1f;
        psRenderer.velocityScale = StreakVelocityScale;
        psRenderer.sharedMaterial = GetStreakMaterial();
        psRenderer.shadowCastingMode = ShadowCastingMode.Off;
        psRenderer.receiveShadows = false;

        psGo.SetActive(true);
    }

    void BuildAudio()
    {
        EnsureClips();

        var rainGo = new GameObject("LluviaAudio");
        rainGo.transform.SetParent(transform, false);
        rainSource = rainGo.AddComponent<AudioSource>();
        rainSource.playOnAwake = false;
        rainSource.spatialBlend = 0f;
        rainSource.loop = true;
        rainSource.clip = sRainClip;
        rainSource.volume = 0f;

        rainLowPass = rainGo.AddComponent<AudioLowPassFilter>();
        rainLowPass.cutoffFrequency = RainOutdoorCutoffHz;

        var thunderGo = new GameObject("TruenoAudio");
        thunderGo.transform.SetParent(transform, false);
        thunderSource = thunderGo.AddComponent<AudioSource>();
        thunderSource.playOnAwake = false;
        thunderSource.spatialBlend = 0f;
        thunderSource.loop = false;
    }

    public void Set(float strength, bool storm, bool sheltered) => Set(strength, storm, sheltered, false);

    public void Set(float strength, bool storm, bool sheltered, bool snow)
    {
        EnsureInitialized();

        currentStrength = Mathf.Clamp01(strength);
        isSheltered = sheltered;

        var main = rainParticles.main;
        var vel = rainParticles.velocityOverLifetime;
        var psRenderer = rainParticles.GetComponent<ParticleSystemRenderer>();
        if (snow)
        {
            main.startColor = new Color(0.94f, 0.97f, 1f, 0.82f);
            main.startSize = 0.075f;
            main.startLifetime = 4.2f;
            vel.x = new ParticleSystem.MinMaxCurve(0.45f);
            vel.y = new ParticleSystem.MinMaxCurve(-2.2f);
            vel.z = new ParticleSystem.MinMaxCurve(0.30f);
            if (psRenderer) psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        }
        else
        {
            main.startColor = DropColor;
            main.startSize = DropSize;
            main.startLifetime = DropLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(SlantX);
            vel.y = new ParticleSystem.MinMaxCurve(-FallSpeed);
            vel.z = new ParticleSystem.MinMaxCurve(SlantZ);
            if (psRenderer) psRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        }

        bool emit = !sheltered && currentStrength > 0.001f;
        var emission = rainParticles.emission;
        emission.rateOverTime = emit ? MaxDrops * currentStrength * (snow ? 0.55f : 1f) : 0f;

        if (!emit)
        {
            if (rainParticles.isPlaying || rainParticles.particleCount > 0)
                rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        else if (!rainParticles.isPlaying)
        {
            FollowCamera();
            rainParticles.Play();
        }

        // AudioListener.volume is driven by GameSettings.Apply(), so AudioSource.volume stays unscaled by GameSettings.Volume.
        float targetVol = currentStrength * RainVolumeScale * (sheltered ? ShelteredVolumeScale : 1f) * (snow ? 0.22f : 1f) * GameAudio.AmbienceScale;
        rainLowPass.cutoffFrequency = sheltered ? RainShelteredCutoffHz : RainOutdoorCutoffHz;
        rainSource.volume = targetVol;
        if (targetVol > 0.001f)
        {
            if (!rainSource.isPlaying) rainSource.Play();
        }
        else if (rainSource.isPlaying)
        {
            rainSource.Stop();
        }

        if (storm && !snow && !stormActive)
        {
            stormActive = true;
            nextFlashIn = NextRange(MinFlashInterval, MaxFlashInterval);
        }
        else if (!storm || snow)
        {
            stormActive = false;
            nextFlashIn = -1f;
        }
    }

    void Update()
    {
        if (!initialized) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (stormActive)
        {
            nextFlashIn -= dt;
            if (nextFlashIn <= 0f)
            {
                TriggerLightning();
                nextFlashIn = NextRange(MinFlashInterval, MaxFlashInterval);
            }
        }

        if (flashElapsed >= 0f)
        {
            flashElapsed += dt;
            FlashIntensity = EvaluateFlash(flashElapsed);
            if (flashElapsed >= TotalFlashDuration)
            {
                flashElapsed = -1f;
                FlashIntensity = 0f;
            }
        }

        if (thunderIn >= 0f)
        {
            thunderIn -= dt;
            if (thunderIn <= 0f)
            {
                thunderIn = -1f;
                PlayThunder();
            }
        }
    }

    void LateUpdate() => FollowCamera();

    void FollowCamera()
    {
        var cam = GraphicsApplier.ActiveCamera;
        if (cam && emitterTransform)
            emitterTransform.position = cam.transform.position + Vector3.up * HeightAboveCamera;
    }

    void TriggerLightning()
    {
        flashElapsed = 0f;
        FlashIntensity = 1f;
        thunderIn = NextRange(MinThunderDelay, MaxThunderDelay);
        LightningFlashed?.Invoke();
    }

    void PlayThunder()
    {
        if (!thunderSource || sThunderClips == null || sThunderClips.Length == 0) return;
        var clip = sThunderClips[rng.Next(sThunderClips.Length)];
        if (!clip) return;
        float vol = isSheltered ? ThunderVolumeSheltered : ThunderVolumeOutdoors;
        thunderSource.PlayOneShot(clip, vol * GameAudio.AmbienceScale);
    }

    static float EvaluateFlash(float elapsed)
    {
        if (elapsed < 0f || elapsed >= TotalFlashDuration) return 0f;
        if (elapsed < PrimaryFlashDuration)
        {
            float p = elapsed / PrimaryFlashDuration;
            return 1f - p * p;
        }
        float afterGap = elapsed - PrimaryFlashDuration - FlashGapDuration;
        if (afterGap < 0f) return 0f;
        float sp = afterGap / SecondaryFlashDuration;
        return SecondaryFlashScale * (1f - sp * sp);
    }

    float NextRange(float min, float max) => min + (float)rng.NextDouble() * (max - min);

    static Material GetStreakMaterial()
    {
        if (sStreakMaterial) return sStreakMaterial;

        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader != null)
        {
            sStreakMaterial = new Material(shader);
            sStreakMaterial.SetFloat("_Surface", 1f);
            sStreakMaterial.SetFloat("_Blend", 0f);
            sStreakMaterial.SetOverrideTag("RenderType", "Transparent");
            sStreakMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            sStreakMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            sStreakMaterial.SetInt("_ZWrite", 0);
            sStreakMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            sStreakMaterial.renderQueue = (int)RenderQueue.Transparent;
            sStreakMaterial.SetColor("_BaseColor", Color.white);
            sStreakMaterial.SetTexture("_BaseMap", GetStreakTexture());
            return sStreakMaterial;
        }

        sStreakMaterial = CombatFx.Transparent(DropColor, Color.black);
        return sStreakMaterial;
    }

    static Texture2D GetStreakTexture()
    {
        if (sStreakTexture) return sStreakTexture;

        const int w = 4, h = 16;
        sStreakTexture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            float alphaY = Mathf.Sin(v * Mathf.PI);
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float alphaX = Mathf.Sin(u * Mathf.PI);
                pixels[y * w + x] = new Color(1f, 1f, 1f, alphaX * alphaY);
            }
        }
        sStreakTexture.SetPixels(pixels);
        sStreakTexture.Apply();
        return sStreakTexture;
    }

    static void EnsureClips()
    {
        if (!sRainClip) sRainClip = SynthesizeRainClip();
        if (sThunderClips == null || sThunderClips.Length != ThunderClipVariants || !sThunderClips[0])
        {
            sThunderClips = new AudioClip[ThunderClipVariants];
            for (int i = 0; i < ThunderClipVariants; i++)
            {
                float t = i / (float)Mathf.Max(1, ThunderClipVariants - 1);
                float duration = Mathf.Lerp(MinThunderDuration, MaxThunderDuration, t);
                sThunderClips[i] = SynthesizeThunderClip(duration, 101 + i * 37);
            }
        }
    }

    static AudioClip SynthesizeRainClip()
    {
        var clipRng = new System.Random(43);
        int samples = (int)(SampleRate * RainLoopSeconds);
        var data = new float[samples];
        float lp = 0f;
        float maxAmp = 0.001f;
        for (int i = 0; i < samples; i++)
        {
            float white = (float)(clipRng.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * RainClipLowPassAlpha;
            data[i] = lp;
            float abs = Mathf.Abs(lp);
            if (abs > maxAmp) maxAmp = abs;
        }
        float norm = 0.8f / maxAmp;
        for (int i = 0; i < samples; i++) data[i] *= norm;

        // Crossfade the tail into the start so the 2 s clip loops seamlessly.
        int fadeSamples = (int)(SampleRate * RainLoopCrossfadeSeconds);
        for (int i = 0; i < fadeSamples; i++)
        {
            float w = i / (float)fadeSamples;
            int tailIdx = samples - fadeSamples + i;
            data[tailIdx] = Mathf.Lerp(data[tailIdx], data[i], w);
        }

        var clip = AudioClip.Create("rain_loop", samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip SynthesizeThunderClip(float duration, int seed)
    {
        var clipRng = new System.Random(seed);
        int samples = (int)(SampleRate * duration);
        var data = new float[samples];
        float brown = 0f;
        float lp1 = 0f, lp2 = 0f;
        float maxAmp = 0.001f;
        float decayTime = duration * ThunderDecayRatio;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)SampleRate;
            float white = (float)(clipRng.NextDouble() * 2.0 - 1.0);
            brown = Mathf.Clamp(brown * ThunderBrownLeak + white * ThunderBrownStep, -1f, 1f);
            lp1 += (brown - lp1) * ThunderLowPassAlpha;
            lp2 += (lp1 - lp2) * ThunderLowPassAlpha;

            float attack = Mathf.Min(1f, t / ThunderAttackSeconds);
            float decay = Mathf.Exp(-t / decayTime);
            float tail = Mathf.Clamp01((duration - t) / ThunderTailFadeSeconds);
            float env = attack * decay * tail;

            float sample = lp2 * env;
            data[i] = sample;
            float abs = Mathf.Abs(sample);
            if (abs > maxAmp) maxAmp = abs;
        }

        float norm = 0.9f / maxAmp;
        for (int i = 0; i < samples; i++) data[i] = Mathf.Clamp(data[i] * norm, -1f, 1f);

        var clip = AudioClip.Create($"thunder_{seed}", samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
