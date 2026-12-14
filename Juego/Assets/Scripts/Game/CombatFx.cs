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
    static AudioClip sWhoosh, sThud, sClank, sRing, sHurt, sSlosh, sHorn, sDrip, sCaveAmbience, sPick;

    public AudioClip DripClip => sDrip ? sDrip : (sDrip = SynthesizeDrip());
    public bool CaveAmbiencePlaying => this && ambienceSource && ambienceSource.isPlaying;

    public static void PruneDead()
    {
        if (Clear.Count == 0) return;
        var dead = new System.Collections.Generic.List<(Color, Color)>();
        foreach (var kv in Clear)
            if (!kv.Value) dead.Add(kv.Key);
        for (int i = 0; i < dead.Count; i++) Clear.Remove(dead[i]);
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

    void Update()
    {
        if (stopping && Time.unscaledTime >= stopUntil) { Time.timeScale = savedScale; stopping = false; }
        TickFistRays(Time.deltaTime);
        TickGroundPools(Time.deltaTime);
        TickSkillFx(Time.deltaTime);
    }

    void OnDestroy()
    {
        if (stopping) Time.timeScale = savedScale;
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

    // ---------- Particles ----------

    // A burst emitter of small glowing (or dull) cubes that shrink as they die. Lit material: no extra shader needed.
    static ParticleSystem Burst(string name, Transform parent, Color color, float glow, float gravity)
    {
        var ps = Particles(name, parent, color, glow, cube, true);
        var main = ps.main;
        main.gravityModifier = gravity;
        var emission = ps.emission;
        emission.enabled = false;
        ps.Play();
        return ps;
    }

    public static ParticleSystem Particles(string name, Transform parent, Color color, float glow, Mesh mesh, bool world)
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
        main.startSize = 0.05f;
        main.maxParticles = 300;
        main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var shape = ps.shape;
        shape.enabled = false;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = mesh;
        r.sharedMaterial = MaterialFor(color, 0, glow > 0 ? color * glow : Color.black, false);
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
        if (slime) Emit(gel, at, dir + Vector3.up * 0.5f, heavy ? 16 : 9, 3.5f, 0.07f, 0.6f, 0.6f);
        else Emit(sparks, at, dir, heavy ? 18 : 10, heavy ? 6 : 4.5f, 0.035f, 0.3f, 0.5f);
        Emit(dust, at - Vector3.up * 0.3f, Vector3.up, heavy ? 6 : 3, 1.2f, 0.08f, 0.5f, 0.8f);
        if (element != Element.None) ElementBurst(at, dir, ElementColor(element), heavy);
        Play(slime ? sSlosh : sThud, heavy ? 1f : 0.75f, heavy ? 0.8f : Random.Range(0.95f, 1.1f));
    }

    // Metal on metal: armour, a raised guard, a blocked blow.
    public void Block(Vector3 at)
    {
        if (!this) return;
        Emit(sparks, at, Vector3.up, 12, 5, 0.03f, 0.25f, 1f);
        Play(sClank, 0.8f, Random.Range(0.95f, 1.05f));
    }

    public void Deflect(Vector3 at, Vector3 dir)
    {
        if (!this) return;
        Emit(sparks, at, dir, 8, 4, 0.03f, 0.2f, 0.9f);
        Play(sClank, 0.6f, 1.25f);
    }

    public void Parry(Vector3 at)
    {
        if (!this) return;
        Emit(flash, at, Vector3.up, 24, 6, 0.04f, 0.35f, 1f);
        Play(sRing, 1f, 1f);
    }

    // A spell bursting over an area: a ring of light thrown out to about its radius.
    public void AreaBurst(Vector3 at, float radius)
    {
        if (!this) return;
        Emit(flash, at, Vector3.up * 0.2f, 36, radius * 3.2f, 0.05f, 0.35f, 1.6f);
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
        ambienceSource.volume = volume;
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
        source.PlayOneShot(clip, volume);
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
    static Mesh ringMesh;

    // A flat glowing ring with a faint filled disc, lying on the floor: where a blow will land. Scaled to the area's radius.
    public static Transform Marker(Transform parent)
    {
        Init();
        if (!ringMesh) ringMesh = Ring(1, 0.035f, 40);
        var root = new GameObject("Marca").transform;
        root.SetParent(parent, false);
        var ring = Piece(root, "Anillo", ringMesh, MaterialFor(HeavyWarn, 0, HeavyWarn * 2, false));
        ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var disc = Piece(root, "Area", cylinder, Transparent(new Color(1f, 0.5f, 0.1f, 0.22f), Color.black));
        disc.transform.localScale = new Vector3(2, 0.001f, 2); // Unity's cylinder: 1 wide, 2 tall
        root.gameObject.SetActive(false);
        return root;
    }

    public static void Tint(Transform marker, Color c)
    {
        var rs = marker.GetComponentsInChildren<MeshRenderer>(true);
        rs[0].sharedMaterial = MaterialFor(c, 0, c * 2, false);
        rs[1].sharedMaterial = Transparent(new Color(c.r, c.g, c.b, 0.22f), Color.black);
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

    // A small glowing ball (the glint on a weapon just before it strikes).
    public static Transform Glint(Transform parent, Color c)
    {
        Init();
        var go = Piece(parent, "Destello", sphere, MaterialFor(c, 0, c * 4, false));
        go.SetActive(false);
        return go.transform;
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
