using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static ProceduralMesh;

// What makes a hit feel like one, done cheaply by code: hit-stop, sparks, element auras, ground markers for telegraphs,
// and a handful of tiny sounds synthesized at start (no imported audio). One per arena.
public sealed partial class CombatFx : MonoBehaviour
{
    public bool HitStopEnabled = true;
    float stopUntil, savedScale = 1;
    bool stopping;
    const float FistRayTravel = 0.24f, FistRayDuration = 0.38f;
    static readonly Color KiTint = new Color(1f, 0.88f, 0.45f);
    public static readonly Color DarkTint = new Color(0.28f, 0.08f, 0.42f);

    struct FistRayState
    {
        public GameObject Root;
        public Transform Fist, Beam;
        public float Range, BeamWidth, Age;
    }

    struct GroundPoolState
    {
        public Transform Marker;
        public float Left;
    }

    readonly System.Collections.Generic.List<FistRayState> fistRays = new System.Collections.Generic.List<FistRayState>();
    readonly System.Collections.Generic.List<GroundPoolState> groundPools = new System.Collections.Generic.List<GroundPoolState>();
    ParticleSystem sparks, dust, flash, gel;
    AudioSource source, ambienceSource;
    float ambienceMix; // the bed's volume before the Ambience slider
    static AudioClip sWhoosh, sThud, sClank, sRing, sHurt, sSlosh, sHorn, sDrip, sCaveAmbience, sPick, sParryCue, sDodgeCue, sParryHit;

    public AudioClip DripClip => sDrip ? sDrip : (sDrip = SynthesizeDrip());
    public bool CaveAmbiencePlaying => this && ambienceSource && ambienceSource.isPlaying;

    public static void PruneDead()
    {
        if (Clear.Count > 0)
        {
            var dead = new System.Collections.Generic.List<(Color, Color)>();
            foreach (var kv in Clear)
                if (!kv.Value) dead.Add(kv.Key);
            for (int i = 0; i < dead.Count; i++) Clear.Remove(dead[i]);
        }
        if (ParticleMats.Count > 0)
        {
            var dead = new System.Collections.Generic.List<(Color, float, bool, int)>();
            foreach (var kv in ParticleMats)
                if (!kv.Value) dead.Add(kv.Key);
            for (int i = 0; i < dead.Count; i++) ParticleMats.Remove(dead[i]);
        }
    }

    public static CombatFx Create(Transform parent)
    {
        var fx = new GameObject("Efectos").AddComponent<CombatFx>();
        fx.transform.SetParent(parent, false);
        fx.sparks = Burst("Chispas", fx.transform, new Color(1f, 0.78f, 0.45f), 3f, 0.6f);
        fx.flash = Burst("Destello", fx.transform, new Color(0.7f, 0.9f, 1f), 4f, 0f);
        fx.dust = Burst("Polvo", fx.transform, new Color(0.55f, 0.48f, 0.4f), 0f, 0.15f);
        fx.gel = Burst("Gel", fx.transform, new Color(0.45f, 0.9f, 0.5f), 0.6f, 1f);
        fx.source = fx.gameObject.AddComponent<AudioSource>();
        fx.source.playOnAwake = false;
        fx.source.spatialBlend = 0;
        fx.Synthesize();
        return fx;
    }

    // ---------- Hit-stop ----------

    // The world nearly freezes for an instant (real time), then goes on at the speed it had.
    public void HitStop(float seconds)
    {
        if (!this || !HitStopEnabled || seconds <= 0) return;
        if (!stopping) { savedScale = Time.timeScale; stopping = true; }
        Time.timeScale = savedScale * 0.05f;
        stopUntil = Mathf.Max(stopUntil, Time.unscaledTime + seconds);
    }

    // Whoever stops the clock (the pause) ends it first, or it would keep the frozen speed as the normal one.
    public void EndHitStop()
    {
        if (!stopping) return;
        Time.timeScale = savedScale;
        stopping = false;
    }

    void Update()
    {
        if (Time.unscaledTime >= stopUntil) EndHitStop();
        TickFistRays(Time.deltaTime);
        TickGroundPools(Time.deltaTime);
        TickSkillFx(Time.deltaTime);
        if (ambienceSource) ambienceSource.volume = ambienceMix * GameAudio.AmbienceScale; // the slider moves while it plays
    }

    ParticleSystem ambientMotes;

    // Lightweight drifting dust/spores (caves) or fireflies/pollen (forest) attached to the player.
    public void StartAmbientMotes(Transform follow, bool cave)
    {
        StopAmbientMotes();
        if (!this || !follow) return;
        var go = new GameObject(cave ? "CaveDustMotes" : "ForestFireflies");
        go.transform.SetParent(follow, false);
        go.transform.localPosition = new Vector3(0f, 1.4f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
        main.startSize = cave ? new ParticleSystem.MinMaxCurve(0.03f, 0.08f) : new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        main.maxParticles = cave ? 45 : 35;
        main.startColor = cave
            ? new ParticleSystem.MinMaxGradient(new Color(0.65f, 0.78f, 0.92f, 0.32f), new Color(0.95f, 0.85f, 0.65f, 0.28f))
            : new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.45f, 0.55f), new Color(0.75f, 1f, 0.55f, 0.45f));
        var em = ps.emission;
        em.rateOverTime = cave ? 8f : 6f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(14f, 4.5f, 14f);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = vel.z = new ParticleSystem.MinMaxCurve(0f, 0f); // Unity wants the three axes in the same mode
        vel.y = new ParticleSystem.MinMaxCurve(-0.04f, 0.10f);
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.material = FxMaterial(Color.white, 1.2f, true, FxTexSoftGlow);
        ambientMotes = ps;
    }

    public void StopAmbientMotes()
    {
        if (ambientMotes) Destroy(ambientMotes.gameObject);
        ambientMotes = null;
    }

    void OnDestroy()
    {
        StopAmbientMotes();
        EndHitStop();
        for (int i = 0; i < fistRays.Count; i++)
            if (fistRays[i].Root) Destroy(fistRays[i].Root);
        fistRays.Clear();
        for (int i = 0; i < groundPools.Count; i++)
            if (groundPools[i].Marker) Destroy(groundPools[i].Marker.gameObject);
        groundPools.Clear();
        ClearSkillFx();
        sparks = dust = flash = gel = null;
        source = ambienceSource = null;
    }

    // Persistent tinted ground area (e.g. Charco de Penumbra): reuses Marker with no art assets.
    public void GroundPool(Vector3 at, float radius, float duration, Color color)
    {
        if (!this || radius <= 0f || duration <= 0f) return;
        var m = Marker(transform);
        Tint(m, color);
        m.position = new Vector3(at.x, at.y + 0.03f, at.z);
        m.localScale = Vector3.one * radius;
        m.gameObject.SetActive(true);
        groundPools.Add(new GroundPoolState { Marker = m, Left = duration });
    }

    void TickGroundPools(float dt)
    {
        for (int i = groundPools.Count - 1; i >= 0; i--)
        {
            var p = groundPools[i];
            p.Left -= dt;
            if (!p.Marker || p.Left <= 0f)
            {
                if (p.Marker) Destroy(p.Marker.gameObject);
                groundPools.RemoveAt(i);
                continue;
            }
            groundPools[i] = p;
        }
    }

    // Procedural energy fist ray for Senda del Puño: a fast ki-tinted fist with a translucent beam trail (no art assets).
    public void FistRay(Vector3 origin, Vector3 forward, float range, float halfWidth)
    {
        if (!this || range <= 0f) return;
        Init();
        var flat = new Vector3(forward.x, 0f, forward.z);
        if (flat.sqrMagnitude < 1e-6f) flat = Vector3.forward;
        flat.Normalize();

        var root = new GameObject("SendaDelPuno");
        root.transform.SetParent(transform, false);
        root.transform.SetPositionAndRotation(origin + Vector3.up * 1.05f, Quaternion.LookRotation(flat));

        var coreMat = MaterialFor(KiTint, 0f, KiTint * 2.4f, false);
        var auraMat = Transparent(new Color(KiTint.r, KiTint.g, KiTint.b, 0.32f), KiTint * 1.4f);

        var beam = Piece(root.transform, "Haz", cylinder, auraMat).transform;
        beam.localRotation = Quaternion.Euler(90f, 0f, 0f);
        float beamWidth = Mathf.Max(0.35f, halfWidth * 0.9f);
        beam.localPosition = Vector3.zero;
        beam.localScale = new Vector3(beamWidth, 0.01f, beamWidth);

        var fist = new GameObject("Puno").transform;
        fist.SetParent(root.transform, false);
        fist.localPosition = Vector3.zero;

        // Palm block, four curled knuckle ridges across the front, and a tucked thumb.
        var palm = Piece(fist, "Palma", cube, coreMat).transform;
        palm.localPosition = new Vector3(0f, 0f, -0.05f);
        palm.localScale = new Vector3(0.54f, 0.42f, 0.42f);
        for (int i = 0; i < 4; i++)
        {
            var finger = Piece(fist, "Dedo", cube, coreMat).transform;
            finger.localPosition = new Vector3(-0.195f + i * 0.13f, 0.03f, 0.21f);
            finger.localScale = new Vector3(0.11f, 0.34f, 0.14f);
        }
        var thumb = Piece(fist, "Pulgar", cube, coreMat).transform;
        thumb.localPosition = new Vector3(-0.26f, -0.14f, 0.11f);
        thumb.localScale = new Vector3(0.14f, 0.16f, 0.28f);
        var aura = Piece(fist, "Aura", sphere, auraMat).transform;
        aura.localPosition = new Vector3(0f, 0f, 0.04f);
        aura.localScale = new Vector3(0.95f, 0.82f, 0.98f);

        fistRays.Add(new FistRayState { Root = root, Fist = fist, Beam = beam, Range = range, BeamWidth = beamWidth, Age = 0f });
        Emit(sparks, origin + Vector3.up * 1.05f, flat, 20, 9f, 0.045f, 0.32f, 0.45f);
        GameAudio.PlayAt(Snd.ImpactMana, origin + Vector3.up, 0.85f, 0.85f);
        GameAudio.PlayAt(Snd.SwingHeavy, origin + Vector3.up, 0.8f, 0.8f);
        Play(sWhoosh, 0.75f, 0.65f);
    }

    void TickFistRays(float dt)
    {
        for (int i = fistRays.Count - 1; i >= 0; i--)
        {
            var r = fistRays[i];
            r.Age += dt;
            if (!r.Root || r.Age >= FistRayDuration)
            {
                if (r.Root) Destroy(r.Root);
                fistRays.RemoveAt(i);
                continue;
            }
            float travel = Mathf.Clamp01(r.Age / FistRayTravel);
            float dist = r.Range * travel;
            float fade = r.Age > FistRayTravel
                ? Mathf.Clamp01(1f - (r.Age - FistRayTravel) / (FistRayDuration - FistRayTravel))
                : 1f;
            if (r.Fist)
            {
                r.Fist.localPosition = new Vector3(0f, 0f, dist);
                r.Fist.localScale = Vector3.one * ((1f + 0.18f * travel) * Mathf.Max(0.05f, fade));
            }
            if (r.Beam)
            {
                float w = r.BeamWidth * Mathf.Max(0.05f, fade);
                r.Beam.localPosition = new Vector3(0f, 0f, dist * 0.5f);
                r.Beam.localScale = new Vector3(w, Mathf.Max(0.01f, dist * 0.5f), w);
            }
            fistRays[i] = r;
        }
    }

    // ---------- Procedural VFX textures & unlit particle materials ----------

    const int FxTexSoftGlow = 0, FxTexSlash = 1, FxTexFlame = 2, FxTexStar = 3, FxTexZone = 4;
    static Texture2D softGlowTex, slashTex, flameTex;
    static readonly System.Collections.Generic.Dictionary<(Color, float, bool, int), Material> ParticleMats =
        new System.Collections.Generic.Dictionary<(Color, float, bool, int), Material>();

    static Texture2D SoftGlowTexture()
    {
        if (softGlowTex) return softGlowTex;
        const int Size = 64;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "FxSoftGlow", wrapMode = TextureWrapMode.Clamp };
        var px = new Color[Size * Size];
        float half = (Size - 1) * 0.5f;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = (x - half) / half, dy = (y - half) / half;
                float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = Mathf.Pow(1f - r, 2.2f);
                float core = Mathf.Pow(1f - r, 5f);
                float rgb = Mathf.Lerp(0.85f, 1f, core);
                px[y * Size + x] = new Color(rgb, rgb, rgb, a);
            }
        tex.SetPixels(px);
        tex.Apply(false, true);
        return softGlowTex = tex;
    }

    static Texture2D SlashTexture()
    {
        if (slashTex) return slashTex;
        const int Size = 64;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "FxSlash", wrapMode = TextureWrapMode.Clamp };
        var px = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        {
            float v = y / (float)(Size - 1); // 0 inner trailing edge .. 1 outer cutting edge
            float edge = v < 0.88f ? Mathf.Pow(v / 0.88f, 2.1f) : Mathf.Clamp01((1f - v) / 0.12f);
            float hot = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v - 0.86f) / 0.18f), 2f);
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)(Size - 1);
                float tip = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.65f);
                float a = Mathf.Clamp01(edge * tip);
                float rgb = Mathf.Lerp(0.8f, 1.35f, hot);
                px[y * Size + x] = new Color(rgb, rgb, rgb, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply(false, true);
        return slashTex = tex;
    }

    // Stylized tongue of fire: rounded incandescent core at the base, wispy tapered tip at the top with organic side licks.
    static Texture2D FlameTexture()
    {
        if (flameTex) return flameTex;
        const int Size = 64;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "FxFlame", wrapMode = TextureWrapMode.Clamp };
        var px = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        {
            float v = y / (float)(Size - 1); // 0 bottom .. 1 tip
            // Teardrop half-width: wide near v=0.22, smoothly tapering to 0 at v=1.0
            float baseShape = Mathf.Sin(Mathf.Pow(v, 0.58f) * Mathf.PI);
            float sway = Mathf.Sin(v * 7.5f) * 0.08f * v + Mathf.Sin(v * 14.0f + 1.2f) * 0.04f * v;
            float halfW = Mathf.Max(0.01f, baseShape * 0.42f * (1f - 0.15f * v));
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)(Size - 1) - 0.5f - sway;
                float d = Mathf.Abs(u) / halfW;
                // Subtle vertical wispiness near the upper tongue
                float wisp = 1f - 0.18f * v * (0.5f + 0.5f * Mathf.Sin(u * 26f + v * 10f));
                float body = Mathf.Clamp01(1f - d * d) * wisp;
                float botFade = Mathf.SmoothStep(0f, 0.12f, v);
                float topFade = Mathf.SmoothStep(1f, 0.72f, v);
                float a = Mathf.Pow(Mathf.Clamp01(body * botFade * topFade), 1.35f);
                // Hotter near the lower-center core
                float coreD = Mathf.Sqrt(u * u * 5.5f + (v - 0.28f) * (v - 0.28f) * 3.2f);
                float hot = Mathf.Pow(Mathf.Clamp01(1f - coreD), 2.2f);
                float rgb = Mathf.Lerp(0.85f, 1.35f, hot);
                px[y * Size + x] = new Color(rgb, rgb, rgb, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply(false, true);
        return flameTex = tex;
    }

    static Material FxMaterial(Color color, float glow, bool additive, int texKind = FxTexSoftGlow)
    {
        var key = (color, glow, additive, texKind);
        if (ParticleMats.TryGetValue(key, out var cached) && cached) return cached;
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (!shader) return Transparent(color, glow > 0 ? color * glow : Color.black);
        var m = new Material(shader);
        float mult = glow > 0f ? 1f + glow * 0.55f : 1f;
        var hdr = new Color(color.r * mult, color.g * mult, color.b * mult, color.a);
        m.SetColor("_BaseColor", hdr);
        m.SetTexture("_BaseMap", texKind == FxTexZone ? ZoneTexture() : texKind == FxTexStar ? StarTexture() : texKind == FxTexSlash ? SlashTexture() : texKind == FxTexFlame ? FlameTexture() : SoftGlowTexture());
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (additive) m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        return ParticleMats[key] = m;
    }

    // Animated procedural fire (textured flames + hot inner core + rising embers + optional smoke) for torches, braziers, hearths and campfires.
    public static GameObject AttachFireFx(Transform parent, Vector3 localPos, float scale, bool smoke = true)
    {
        var root = new GameObject("EfectoFuego");
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPos;
        scale = Mathf.Max(0.1f, scale);

        // 1. Main dancing flames (textured tongue billboards, additive)
        MakeFireLayer(root.transform, "Llamas", FxTexFlame, true,
            new Color(1f, 0.58f, 0.14f, 0.92f), 2.1f,
            rate: Mathf.Lerp(16f, 28f, Mathf.Clamp01(scale)),
            minLife: 0.32f, maxLife: 0.58f,
            minSpeed: 0.35f * scale, maxSpeed: 0.72f * scale,
            minSize: 0.28f * scale, maxSize: 0.52f * scale,
            gravity: -0.25f * scale, radius: 0.11f * scale, noiseStrength: 0.16f * scale, maxParticles: 40,
            grad: FireGradient(new Color(1f, 0.95f, 0.55f), new Color(1f, 0.45f, 0.08f), new Color(0.75f, 0.12f, 0.02f)), localSpace: true);

        // 2. Incandescent inner core
        MakeFireLayer(root.transform, "Nucleo", FxTexFlame, true,
            new Color(1f, 0.94f, 0.62f, 0.95f), 2.8f,
            rate: Mathf.Lerp(10f, 16f, Mathf.Clamp01(scale)),
            minLife: 0.22f, maxLife: 0.38f,
            minSpeed: 0.20f * scale, maxSpeed: 0.42f * scale,
            minSize: 0.16f * scale, maxSize: 0.30f * scale,
            gravity: -0.15f * scale, radius: 0.06f * scale, noiseStrength: 0.08f * scale, maxParticles: 24,
            grad: FireGradient(Color.white, new Color(1f, 0.85f, 0.35f), new Color(1f, 0.45f, 0.08f)), localSpace: true);

        // 3. Rising glowing embers
        MakeFireLayer(root.transform, "Brasas", FxTexSoftGlow, true,
            new Color(1f, 0.78f, 0.25f, 0.95f), 3.0f,
            rate: Mathf.Lerp(5f, 12f, Mathf.Clamp01(scale)),
            minLife: 0.55f, maxLife: 1.15f,
            minSpeed: 0.45f * scale, maxSpeed: 0.95f * scale,
            minSize: 0.022f * scale, maxSize: 0.045f * scale,
            gravity: -0.30f * scale, radius: 0.14f * scale, noiseStrength: 0.32f * scale, maxParticles: 24,
            grad: FireGradient(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.5f, 0.1f), new Color(0.6f, 0.1f, 0.02f)));

        // 4. Optional soft dark smoke rising above larger fires (campfires, hearths, braziers)
        if (smoke)
        {
            var smokePs = MakeFireLayer(root.transform, "Humo", FxTexSoftGlow, false,
                new Color(0.18f, 0.16f, 0.16f, 0.36f), 0f,
                rate: Mathf.Lerp(4f, 7f, Mathf.Clamp01(scale)),
                minLife: 1.1f, maxLife: 1.8f,
                minSpeed: 0.45f * scale, maxSpeed: 0.85f * scale,
                minSize: 0.22f * scale, maxSize: 0.45f * scale,
                gravity: -0.12f * scale, radius: 0.12f * scale, noiseStrength: 0.22f * scale, maxParticles: 18,
                grad: SmokeGradient());
            smokePs.transform.localPosition = Vector3.up * (0.28f * scale);
            var size = smokePs.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.55f, 1f, 1.85f));
        }

        return root;
    }

    static Gradient FireGradient(Color c0, Color c1, Color c2)
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 0.42f), new GradientColorKey(c2, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.14f), new GradientAlphaKey(0.85f, 0.58f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    static Gradient SmokeGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(0.22f, 0.20f, 0.19f), 0f), new GradientColorKey(new Color(0.14f, 0.13f, 0.14f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.25f), new GradientAlphaKey(0.25f, 0.65f), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    static ParticleSystem MakeFireLayer(Transform parent, string name, int texKind, bool additive, Color color, float glow,
        float rate, float minLife, float maxLife, float minSpeed, float maxSpeed, float minSize, float maxSize,
        float gravity, float radius, float noiseStrength, int maxParticles, Gradient grad, bool localSpace = false)
    {
        var go = new GameObject(name);
        go.SetActive(false);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.gravityModifier = gravity;
        main.maxParticles = maxParticles;
        main.simulationSpace = localSpace ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 14f;
        shape.radius = radius;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.55f), new Keyframe(0.22f, 1f), new Keyframe(1f, 0.15f)));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = grad;
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = noiseStrength;
        noise.frequency = 2.6f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sharedMaterial = FxMaterial(color, glow, additive, texKind);
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        go.SetActive(true);
        return ps;
    }

    // ---------- Particles ----------

    // A burst emitter of glowing velocity-stretched sparks (or soft alpha-blended dust/gel) that fade as they die.
    static ParticleSystem Burst(string name, Transform parent, Color color, float glow, float gravity, bool stretch = true)
    {
        var ps = Particles(name, parent, color, glow, cube, true, stretch && glow > 0f);
        var main = ps.main;
        main.gravityModifier = gravity;
        var emission = ps.emission;
        emission.enabled = false;
        ps.Play();
        return ps;
    }

    public static ParticleSystem Particles(string name, Transform parent, Color color, float glow, Mesh mesh, bool world, bool stretched = false)
    {
        Init();
        var go = new GameObject(name);
        go.SetActive(false);
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = 0.5f;
        main.startSpeed = 0;
        main.startSize = 0.08f;
        main.maxParticles = 300;
        main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var shape = ps.shape;
        shape.enabled = false;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(glow > 0f ? Color.Lerp(color, Color.white, 0.45f) : Color.white, 0f), new GradientColorKey(Color.white, 0.35f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>();
        if (stretched)
        {
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.055f;
            r.lengthScale = 1.6f;
        }
        else
        {
            r.renderMode = ParticleSystemRenderMode.Billboard;
        }
        r.sharedMaterial = FxMaterial(new Color(color.r, color.g, color.b, glow > 0f ? 0.95f : 0.78f), glow, glow > 0f);
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        go.SetActive(true);
        return ps;
    }

    static void Emit(ParticleSystem ps, Vector3 at, Vector3 dir, int count, float speed, float size, float life, float spread)
    {
        if (!ps) return;
        var p = new ParticleSystem.EmitParams();
        for (int i = 0; i < count; i++)
        {
            var v = (dir + Random.insideUnitSphere * spread).normalized * speed * Random.Range(0.5f, 1.2f);
            p.position = at;
            p.velocity = v;
            p.startSize = size * Random.Range(0.6f, 1.3f);
            p.startLifetime = life * Random.Range(0.6f, 1.2f);
            p.rotation3D = Random.insideUnitSphere * 180;
            ps.Emit(p, 1);
        }
    }

    // A blow landing on flesh (or gel), with more of everything for a heavy.
    public void Impact(Vector3 at, Vector3 dir, bool heavy, bool slime, Element element)
    {
        if (!this) return;
        var d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector3.forward;
        if (slime) Emit(gel, at, d + Vector3.up * 0.5f, heavy ? 18 : 10, 3.8f, 0.11f, 0.6f, 0.6f);
        else
        {
            Emit(sparks, at, d, heavy ? 22 : 12, heavy ? 7.5f : 5.2f, heavy ? 0.065f : 0.05f, 0.28f, 0.55f);
            Puff(at, 0.08f, heavy ? 0.55f : 0.32f, new Color(1f, 0.9f, 0.65f), heavy ? 0.7f : 0.45f, 2.5f, 0.11f);
            if (heavy) Shock(at, d, 0.12f, 0.75f, new Color(1f, 0.85f, 0.55f), 0.18f);
        }
        Emit(dust, at - Vector3.up * 0.3f, Vector3.up, heavy ? 8 : 4, 1.4f, 0.14f, 0.5f, 0.8f);
        if (element != Element.None) ElementBurst(at, d, ElementColor(element), heavy);
        Play(slime ? sSlosh : sThud, heavy ? 1f : 0.75f, heavy ? 0.8f : Random.Range(0.95f, 1.1f));
    }

    // Metal on metal: armour, a raised guard, a blocked blow.
    public void Block(Vector3 at)
    {
        if (!this) return;
        Emit(sparks, at, Vector3.up, 16, 6f, 0.055f, 0.24f, 1f);
        Shock(at, Vector3.up, 0.08f, 0.48f, SteelTint, 0.15f);
        Play(sClank, 0.8f, Random.Range(0.95f, 1.05f));
    }

    public void Deflect(Vector3 at, Vector3 dir)
    {
        if (!this) return;
        Emit(sparks, at, dir, 10, 5f, 0.05f, 0.2f, 0.9f);
        Play(sClank, 0.6f, 1.25f);
    }

    public void Parry(Vector3 at)
    {
        if (!this) return;
        Emit(flash, at, Vector3.up, 8, 5f, 0.022f, 0.22f, 1f); // few and fine: it is by the player's eye
        CombatStar.Burst(at, CombatStar.Pale, 0.7f);
        Play(sRing, 1f, 1f);
    }

    public void ParryShockwave(Vector3 at)
    {
        if (!this) return;
        CombatStar.Burst(at, CombatStar.ParryGold, 1.1f);
        Emit(sparks, at, Vector3.up, 14, 7f, 0.022f, 0.3f, 0.9f);
        Play(sParryHit, 0.8f, 1f);
    }

    // What the player hears as the star opens: a bright rising chime for a blow to parry, a low double knock for one to dodge.
    public void WarnBlow(bool parry) => Play(parry ? sParryCue : sDodgeCue, parry ? 0.5f : 0.6f, 1f);
    // Each level of a charged blow, higher than the last.
    public void ChargeChime(int level) => Play(sParryCue, 0.22f, 0.7f + 0.12f * level);

    public void ElementalReactionBurst(Vector3 at, ElementalReactionKind kind, float aoERadius = 0f)
    {
        if (!this || kind == ElementalReactionKind.None) return;
        Color tint = ReactionColor(kind);
        float radius = aoERadius > 0f ? aoERadius : 1.9f;
        Emit(flash, at, Vector3.up * 0.4f, 36, radius * 2.4f, 0.095f, 0.42f, 1.4f);
        Puff(at, 0.18f, radius * 0.65f, tint, 0.75f, 3.6f, 0.28f);
        Shock(at, Vector3.up, 0.18f, radius * 0.9f, tint, 0.32f);
        if (aoERadius > 0f) GroundRing(at, 0.25f, aoERadius, tint, 0.38f);
        float pitch = kind switch
        {
            ElementalReactionKind.ToxicIgnition or ElementalReactionKind.Overload => 0.72f,
            ElementalReactionKind.Superconduct => 1.32f,
            ElementalReactionKind.SacredPurge => 1.18f,
            _ => 0.95f,
        };
        Play(sRing, 0.85f, pitch);
    }

    public static Color ReactionColor(ElementalReactionKind kind) => kind switch
    {
        ElementalReactionKind.Melt => new Color(1f, 0.52f, 0.16f),
        ElementalReactionKind.Overload => new Color(1f, 0.28f, 0.55f),
        ElementalReactionKind.Superconduct => new Color(0.55f, 0.92f, 1f),
        ElementalReactionKind.ToxicIgnition => new Color(0.58f, 1f, 0.25f),
        ElementalReactionKind.CursedHemorrhage => new Color(0.75f, 0.12f, 0.35f),
        ElementalReactionKind.SacredPurge => new Color(1f, 0.95f, 0.52f),
        ElementalReactionKind.PermafrostBind => new Color(0.38f, 0.85f, 0.72f),
        _ => Color.white,
    };

    // A spell bursting over an area: a ring of light thrown out to about its radius.
    public void AreaBurst(Vector3 at, float radius)
    {
        if (!this) return;
        Emit(flash, at, Vector3.up * 0.2f, 40, radius * 3.4f, 0.085f, 0.38f, 1.6f);
        GroundRing(at, 0.25f, radius, PureTint, 0.35f);
        Puff(at + Vector3.up * 0.2f, 0.2f, radius * 0.85f, PureTint, 0.45f, 3f, 0.26f);
        Play(sRing, 0.6f, 0.7f);
    }

    public void Dust(Vector3 at, int count) { if (this) Emit(dust, at + Vector3.up * 0.05f, Vector3.up, count, 1.5f, 0.1f, 0.6f, 1f); }
    public void Pick(Vector3 at)
    {
        if (!this) return;
        if (!sPick) sPick = SynthesizePick();
        Emit(sparks, at, Vector3.up, 10, 3.2f, 0.025f, 0.22f, 0.8f);
        Emit(dust, at, Vector3.up, 6, 1.2f, 0.06f, 0.42f, 0.6f);
        Play(sPick, 0.42f, Random.Range(0.92f, 1.06f));
    }
    public void Hurt() { if (this) Play(sHurt, 0.9f, Random.Range(0.9f, 1.05f)); }
    public void Whoosh(float pitch) { if (this) Play(sWhoosh, 0.45f, pitch * Random.Range(0.95f, 1.05f)); }
    public void Horn() { if (this) Play(sHorn, 0.9f, 1f); }

    static Material heartMaterial; // one for every burst

    public static void PetHeartBurst(Vector3 pos)
    {
        var go = new GameObject("PetHeartBurst");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.45f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.68f), new Color(1f, 0.85f, 0.30f));
        main.gravityModifier = -0.35f;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.25f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        if (!heartMaterial) heartMaterial = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default"));
        r.sharedMaterial = heartMaterial;
        ps.Play();
        Destroy(go, 1.6f);
    }

    public void OverflowHorn()
    {
        if (!this) return;
        Play(sHorn, 1.0f, 0.68f);
    }

    public void LevelUpPillar(Vector3 at)
    {
        if (!this) return;
        Color gold = new Color(1f, 0.86f, 0.25f);
        GroundRing(at, 0.35f, 3.0f, gold, 0.55f);
        Puff(at + Vector3.up * 0.8f, 0.2f, 2.2f, gold, 0.85f, 3.8f, 0.45f);
        Emit(flash, at + Vector3.up * 0.4f, Vector3.up, 42, 8.5f, 0.08f, 0.65f, 1.6f);
        Play(sRing, 0.95f, 1.25f);
    }

    public void StartCaveAmbience(float volume)
    {
        if (!this) return;
        if (!sCaveAmbience) sCaveAmbience = SynthesizeCaveAmbience();
        if (!sCaveAmbience) return;
        if (!ambienceSource)
        {
            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.playOnAwake = false;
            ambienceSource.spatialBlend = 0f;
            ambienceSource.loop = true;
        }
        ambienceSource.clip = sCaveAmbience;
        ambienceMix = volume;
        ambienceSource.volume = volume * GameAudio.AmbienceScale;
        if (!ambienceSource.isPlaying) ambienceSource.Play();
    }

    public void StopCaveAmbience()
    {
        if (this && ambienceSource && ambienceSource.isPlaying) ambienceSource.Stop();
    }

    void Play(AudioClip clip, float volume, float pitch)
    {
        if (!this || !clip || !source) return;
        if (GameAudio.TrySynth(clip, volume, pitch)) return; // a recorded sound when there is one; the synthesized clip otherwise
        source.pitch = pitch;
        source.PlayOneShot(clip, volume * GameAudio.SfxVolume);
    }

    // ---------- Element auras ----------

    public static Color ElementColor(Element e) => e switch
    {
        Element.Fire => new Color(1f, 0.42f, 0.1f),
        Element.Ice => new Color(0.55f, 0.85f, 1f),
        Element.Lightning => new Color(1f, 0.92f, 0.3f),
        Element.Nature => new Color(0.45f, 0.95f, 0.25f),
        Element.Dark => DarkTint,
        Element.Light => LightTint,
        _ => Color.white,
    };

    // Embers rise from fire, flakes drift down from ice, sparks jitter round lightning, spores float up from nature.
    public static ParticleSystem Aura(Transform parent, Element e, float radius, float height)
    {
        if (e == Element.None) return null;
        var c = ElementColor(e);
        var ps = Particles("Aura", parent, c, e == Element.Nature ? 1.2f : e == Element.Dark ? 1.4f : 2.5f, cube, true);
        ps.transform.localPosition = Vector3.up * height * 0.5f;
        var main = ps.main;
        main.startLifetime = e == Element.Lightning ? 0.25f : 1.2f;
        main.startSize = e == Element.Lightning ? 0.022f : 0.03f;
        main.startSpeed = e == Element.Lightning ? 2.5f : 0.4f;
        main.gravityModifier = e == Element.Ice ? 0.08f : e == Element.Fire ? -0.12f : e == Element.Nature ? -0.03f : 0;
        main.startRotation3D = true;
        var emission = ps.emission;
        emission.rateOverTime = e == Element.Lightning ? 22 : 14;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;
        if (e == Element.Fire || e == Element.Nature)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = new ParticleSystem.MinMaxCurve(e == Element.Fire ? 0.8f : 0.3f);
        }
        return ps;
    }

    // ---------- Telegraph pieces and see-through materials ----------

    public static readonly Color Warn = new Color(1f, 0.85f, 0.35f), HeavyWarn = new Color(1f, 0.45f, 0.05f), RedWarn = new Color(1f, 0.08f, 0.05f);
    static Mesh ringMesh, zoneMesh;

    // Lying on the floor: where a blow will land. Scaled to the area's radius.
    public static Transform Marker(Transform parent)
    {
        Init();
        if (!zoneMesh)
        {
            zoneMesh = new Mesh { name = "Zona" };
            zoneMesh.vertices = new[] { new Vector3(-1f, 0f, -1f), new Vector3(1f, 0f, -1f), new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f) };
            zoneMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            zoneMesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            zoneMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            zoneMesh.RecalculateBounds();
        }
        var root = new GameObject("Marca").transform;
        root.SetParent(parent, false);
        Piece(root, "Zona", zoneMesh, FxMaterial(HeavyWarn, 0.6f, false, FxTexZone)).transform.localPosition = Vector3.up * 0.01f;
        root.gameObject.SetActive(false);
        return root;
    }

    public static void Tint(Transform marker, Color c)
    {
        marker.GetComponentInChildren<MeshRenderer>(true).sharedMaterial = FxMaterial(c, 0.6f, false, FxTexZone);
    }

    static GameObject Piece(Transform parent, string name, Mesh mesh, Material m)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    public static Material StarMaterial(Color c) => FxMaterial(c, 2.2f, true, FxTexStar);

    static Texture2D zoneTex;
    // Where a blow lands: a fine line, short marks pointing in at it and a wash of colour that fades to the middle.
    static Texture2D ZoneTexture()
    {
        if (zoneTex) return zoneTex;
        const int Size = 512, Marks = 24;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = "FxZone", wrapMode = TextureWrapMode.Clamp };
        var px = new Color[Size * Size];
        float half = (Size - 1) * 0.5f;
        float Band(float v, float at, float width) => Mathf.Clamp01(1.5f - Mathf.Abs(v - at) / width);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = (x - half) / half, dy = (y - half) / half, r = Mathf.Sqrt(dx * dx + dy * dy);
                float turn = Mathf.Repeat(Mathf.Atan2(dy, dx) / (2f * Mathf.PI) * Marks, 1f) - 0.5f;
                float a = Band(r, 0.975f, 0.009f) * 0.9f;
                if (r > 0.86f && r < 0.94f) a = Mathf.Max(a, Mathf.Clamp01((1f - Mathf.Abs(turn) / (0.22f * (r - 0.86f) / 0.08f + 0.01f)) * 4f) * 0.75f);
                if (r < 0.975f) a = Mathf.Max(a, 0.04f + 0.26f * Mathf.Pow(r, 4f));
                px[y * Size + x] = new Color(1f, 1f, 1f, r > 1f ? 0f : a);
            }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return zoneTex = tex;
    }

    static Texture2D starTex;
    // A crisp four-pointed star (an astroid) in a faint glow.
    static Texture2D StarTexture()
    {
        if (starTex) return starTex;
        const int Size = 128;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = "FxStar", wrapMode = TextureWrapMode.Clamp };
        var px = new Color[Size * Size];
        float half = (Size - 1) * 0.5f;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = Mathf.Abs(x - half) / half, dy = Mathf.Abs(y - half) / half;
                float points = Mathf.Clamp01((1f - Mathf.Sqrt(dx) - Mathf.Sqrt(dy)) * 5f);
                float glow = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)), 3f) * 0.35f;
                px[y * Size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(points + glow));
            }
        tex.SetPixels(px);
        tex.Apply(true, true);
        return starTex = tex;
    }

    static readonly System.Collections.Generic.Dictionary<(Color, Color), Material> Clear = new System.Collections.Generic.Dictionary<(Color, Color), Material>();

    // URP Lit set to alpha-blended transparency (slimes' gel, the markers' fill). Shared by colour.
    // A player build keeps this variant thanks to the materials in Resources/VariantesShader: a new run-time keyword set needs one there.
    public static Material Transparent(Color c, Color glow)
    {
        if (Clear.TryGetValue((c, glow), out var m) && m) return m;
        m = new Material(MaterialFor(Color.white, 0, Color.black, false)) { color = c };
        m.SetFloat("_Surface", 1);
        m.SetFloat("_Blend", 0);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0);
        m.SetFloat("_Smoothness", 0.85f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        if (glow != Color.black)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", glow);
        }
        return Clear[(c, glow)] = m;
    }

    // ---------- Sounds ----------

    const int Rate = 44100;

    // Tiny clips from noise and decaying sines: a swing's whoosh, a body thud, a metal clank, the parry's ring, the player's grunt,
    // a slime's slosh and a goblin horn.
    void Synthesize()
    {
        if (!sParryCue) sParryCue = Make("aviso_parry", 0.34f, (t, i, s) =>
        {
            float bend = 1f + 0.12f * Mathf.Clamp01(t / 0.06f);
            return (Mathf.Sin(2 * Mathf.PI * 1760 * bend * t) + 0.45f * Mathf.Sin(2 * Mathf.PI * 2637 * bend * t) + 0.2f * Mathf.Sin(2 * Mathf.PI * 4190 * t))
                * 0.36f * Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 13f);
        });
        if (!sDodgeCue) sDodgeCue = Make("aviso_esquiva", 0.32f, (t, i, s) =>
        {
            float u = t < 0.11f ? t : t - 0.11f; // two knocks
            return (Mathf.Sin(2 * Mathf.PI * 233 * u) + 0.6f * Mathf.Sin(2 * Mathf.PI * 330 * u)) * 0.5f * Mathf.Min(1f, u * 400f) * Mathf.Exp(-u * 24f);
        });
        if (!sParryHit) sParryHit = Make("parry_logrado", 0.8f, (t, i, s) =>
            (Mathf.Sin(2 * Mathf.PI * 1046 * t) + 0.7f * Mathf.Sin(2 * Mathf.PI * 1571 * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * 2489 * t) + 0.25f * Mathf.Sin(2 * Mathf.PI * 3951 * t))
                * 0.3f * Mathf.Min(1f, t * 500f) * Mathf.Exp(-t * 5.5f) + Mathf.Sin(2 * Mathf.PI * (95 - 90 * t) * t) * 0.55f * Mathf.Exp(-t * 20f));
        if (sWhoosh && sThud && sClank && sRing && sHurt && sSlosh && sHorn) return;
        var rng = new System.Random(7);
        float Noise() => (float)rng.NextDouble() * 2 - 1;
        if (!sWhoosh) sWhoosh = Make("whoosh", 0.22f, (t, i, s) =>
        {
            float env = Mathf.Sin(Mathf.PI * t / 0.22f);
            s[0] += (Noise() - s[0]) * (0.05f + 0.25f * env); // a low-pass whose cutoff rises and falls
            return s[0] * env * 1.6f;
        });
        if (!sThud) sThud = Make("thud", 0.18f, (t, i, s) =>
            Mathf.Sin(2 * Mathf.PI * (90 - 120 * t) * t) * Mathf.Exp(-t * 22) + Noise() * 0.5f * Mathf.Exp(-t * 90));
        if (!sClank) sClank = Make("clank", 0.3f, (t, i, s) =>
            (Mathf.Sin(2 * Mathf.PI * 820 * t) + 0.7f * Mathf.Sin(2 * Mathf.PI * 1310 * t) + 0.5f * Mathf.Sin(2 * Mathf.PI * 2150 * t)) * 0.35f * Mathf.Exp(-t * 16)
            + Noise() * 0.6f * Mathf.Exp(-t * 120));
        if (!sRing) sRing = Make("ring", 0.55f, (t, i, s) =>
            (Mathf.Sin(2 * Mathf.PI * 1480 * t) + 0.6f * Mathf.Sin(2 * Mathf.PI * 2220 * t) + 0.3f * Mathf.Sin(2 * Mathf.PI * 2960 * t)) * 0.4f * Mathf.Exp(-t * 7)
            + Noise() * 0.5f * Mathf.Exp(-t * 150));
        if (!sHurt) sHurt = Make("hurt", 0.2f, (t, i, s) =>
        {
            s[0] += (Noise() - s[0]) * 0.08f;
            return Mathf.Sin(2 * Mathf.PI * 70 * t) * Mathf.Exp(-t * 14) * 0.9f + s[0] * 2 * Mathf.Exp(-t * 25);
        });
        if (!sSlosh) sSlosh = Make("slosh", 0.25f, (t, i, s) =>
        {
            s[0] += (Noise() - s[0]) * (0.03f + 0.03f * Mathf.Sin(t * 120));
            return s[0] * 3 * Mathf.Exp(-t * 12) + Mathf.Sin(2 * Mathf.PI * (160 + 200 * t) * t) * 0.3f * Mathf.Exp(-t * 18);
        });
        if (!sHorn) sHorn = Make("horn", 0.9f, (t, i, s) =>
        {
            float env = Mathf.Min(1, t * 12) * Mathf.Min(1, (0.9f - t) * 6);
            float f = 196 + 6 * Mathf.Sin(t * 30);
            return (Mathf.Sin(2 * Mathf.PI * f * t) + 0.5f * Mathf.Sin(4 * Mathf.PI * f * t) + 0.25f * Mathf.Sin(6 * Mathf.PI * f * t)) * 0.35f * env;
        });
    }

    static AudioClip SynthesizeDrip()
    {
        return Make("drip", 0.09f, (t, i, s) =>
        {
            float env = Mathf.Min(1f, t * 400f) * Mathf.Exp(-t * 48f);
            float f = 900f + 1400f * (t / 0.09f);
            return Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.7f;
        });
    }

    static AudioClip SynthesizePick()
    {
        var rng = new System.Random(31);
        float Noise() => (float)rng.NextDouble() * 2f - 1f;
        return Make("pick", 0.19f, (t, i, s) =>
        {
            float attack = Mathf.Clamp01(t / 0.01f);
            float ring = (Mathf.Sin(2f * Mathf.PI * 1680f * t)
                + 0.55f * Mathf.Sin(2f * Mathf.PI * 2520f * t)
                + 0.25f * Mathf.Sin(2f * Mathf.PI * 3490f * t)) * 0.26f * Mathf.Exp(-t * 28f);
            float crack = Noise() * 0.36f * Mathf.Exp(-t * 85f);
            float rockThump = Mathf.Sin(2f * Mathf.PI * (140f - 180f * t) * t) * 0.32f * Mathf.Exp(-t * 32f);
            return Mathf.Clamp((ring + crack + rockThump) * attack, -0.88f, 0.88f);
        });
    }

    static AudioClip SynthesizeCaveAmbience()
    {
        var rng = new System.Random(19);
        float Noise() => (float)rng.NextDouble() * 2 - 1;
        const float AmbienceDuration = 4f;
        int ambSamples = (int)(Rate * AmbienceDuration);
        var rawAmb = new float[ambSamples];
        float lp = 0f;
        for (int i = 0; i < ambSamples; i++)
        {
            float t = i / (float)Rate;
            lp += (Noise() - lp) * 0.008f; // very low subterranean air rumble
            float hum = 0.14f * Mathf.Sin(2f * Mathf.PI * 48f * t) + 0.08f * Mathf.Sin(2f * Mathf.PI * 72f * t);
            rawAmb[i] = Mathf.Clamp(lp * 2.2f + hum, -1f, 1f);
        }
        // Crossfade the final 0.2s with the start so the 4s clip loops seamlessly.
        int fadeSamples = (int)(Rate * 0.2f);
        for (int i = 0; i < fadeSamples; i++)
        {
            float w = i / (float)fadeSamples;
            int tailIdx = ambSamples - fadeSamples + i;
            rawAmb[tailIdx] = Mathf.Lerp(rawAmb[tailIdx], rawAmb[i], w);
        }
        var clip = AudioClip.Create("cave_ambience", ambSamples, 1, Rate, false);
        clip.SetData(rawAmb, 0);
        return clip;
    }

    delegate float Wave(float t, int i, float[] state);

    static AudioClip Make(string name, float seconds, Wave wave)
    {
        int n = (int)(Rate * seconds);
        var data = new float[n];
        var state = new float[2];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate, i, state), -1, 1);
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
