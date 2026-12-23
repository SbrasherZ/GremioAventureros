using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static ProceduralMesh;

// What each skill and each shot looks like, done by code with the same cheap pieces as the rest of CombatFx: translucent
// pieces that grow and fade (crescents, rings, puffs, streaks), small bursts of tinted cubes, trails, a beam and looping auras.
// The player and every third-person caster call the same methods (SkillStrike, SpeedLines, BlinkPuff, DressShot).
public sealed partial class CombatFx
{
    // ---------- Palette ----------

    // Tints the Element enum has no entry for, plus the neutral ones skills use.
    public static readonly Color LightTint = new Color(1f, 0.96f, 0.72f), PureTint = new Color(0.62f, 0.82f, 1f),
        PoisonTint = new Color(0.55f, 0.85f, 0.2f), EarthTint = new Color(0.5f, 0.4f, 0.28f), WindTint = new Color(0.86f, 0.95f, 0.92f),
        WaterTint = new Color(0.25f, 0.55f, 0.95f), SteelTint = new Color(0.82f, 0.86f, 0.92f), HealTint = new Color(0.55f, 1f, 0.5f),
        RageTint = new Color(1f, 0.22f, 0.12f), SmokeTint = new Color(0.42f, 0.42f, 0.45f);
    static readonly Color EmberTint = new Color(1f, 0.8f, 0.3f), FrostTint = new Color(0.86f, 0.95f, 1f), SootTint = new Color(0.1f, 0.05f, 0.14f),
        UmbralSpark = new Color(0.7f, 0.3f, 1f), CrackTint = new Color(0.08f, 0.07f, 0.06f);

    // A spell with no element is pure mana.
    public static Color SpellColor(Element e) => e == Element.None ? PureTint : ElementColor(e);

    // ---------- Numbers (looks only: no rule reads them) ----------

    const float ChestHeight = 1.15f;          // metres above the floor where a swing's effect is drawn
    const float ArcThickness = 0.28f;         // a crescent's widest part, as a share of its radius
    const float SlashSeconds = 0.22f, WhirlSeconds = 0.4f, WhirlSpin = 720f; // a crescent's life; a whirl's life and degrees per second
    const float SlashAlpha = 0.85f, SlashGlow = 3f; // a skill's crescent
    // A basic swing's crescent (SwingArc, player only): it wraps round the first-person eye, so at the skills' 0.85 / 3 it
    // bloomed into an opaque white blade over half the screen (playtest 2026-12-09); fainter, it still reads as steel.
    const float SwingAlpha = 0.45f, SwingGlow = 0.8f;
    const float ImpactFlashSeconds = 0.16f, LaunchFlashSeconds = 0.12f;
    const float BeamSeconds = 0.6f, BeamRise = 0.15f; // a beam's life and the share of it spent widening
    const float ShoutRadius = 5f, ShoutSeconds = 0.5f; // war_cry's ring
    // A barrier's shell (Core/Barrier): width in metres, alpha and glow at rest, seconds and gain of the flash when it takes damage.
    const float ShellWidth = 1.5f, ShellAlpha = 0.16f, ShellGlow = 0.8f, ShellFlashSeconds = 0.25f, ShellFlashGain = 3f;
    const float PlayerShellHeight = 2.1f, EnemyShellHeightFactor = 1.25f, EnemyShellWidthFactor = 2.6f;
    const int SpeedLineCount = 8;
    const float SpeedLineSeconds = 0.3f;
    const float ArrowTrailSeconds = 0.16f, ArrowTrailWidth = 0.032f, DaggerTrailWidth = 0.065f;
    const float CrackleJitter = 0.09f, CrackleLength = 0.9f; // a lightning bolt's zigzag: metres off its line, metres long
    const int CracklePoints = 6;
    const float AuraRadius = 0.5f, AuraPruneSeconds = 5f;
    const float PlayerAuraY = -0.85f, EnemyAuraY = 0.05f; // the player's origin is 0.9 m above the feet, an enemy's at them
    const float DownpourHeight = 6f, DownpourSpeed = 26f;
    const int DownpourStreaks = 14;

    // How many skill effects were spawned (strikes, shots, blinks; not a dash's lines nor a hit's sparks): the gallery test reads it.
    public int SkillEffects { get; private set; }

    // ---------- Pieces that grow, drift and fade ----------

    struct WispState
    {
        public Transform T, Follow;
        public Renderer R;
        public bool Following;
        public Vector3 Offset, From, To, Velocity;
        public float Age, Life, Spin, Delay;
        public Color Tint, Glow;
    }

    struct BeamState
    {
        public GameObject Root;
        public LineRenderer Core, Halo;
        public float Age, Width;
    }

    readonly List<WispState> wisps = new List<WispState>();
    readonly List<BeamState> beams = new List<BeamState>();
    readonly Dictionary<(Color, bool), ParticleSystem> tinted = new Dictionary<(Color, bool), ParticleSystem>();
    readonly Dictionary<Transform, ParticleSystem[]> auras = new Dictionary<Transform, ParticleSystem[]>();
    struct ShellState { public Renderer R; public float Points, Flash; }
    readonly Dictionary<Transform, ShellState> shells = new Dictionary<Transform, ShellState>();
    static readonly Dictionary<int, Mesh> arcs = new Dictionary<int, Mesh>();
    static readonly int BuffCount = System.Enum.GetValues(typeof(Buff)).Length;
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), EmissionId = Shader.PropertyToID("_EmissionColor");
    static MaterialPropertyBlock block;
    ParticleSystem debris;
    ArenaBootstrap host;
    float auraPruneAt;

    static readonly Dictionary<Material, Material> bothFaces = new Dictionary<Material, Material>();

    // The same material drawn from behind too: a dome or a cloud of smoke is seen from inside by the first-person eye.
    static Material BothFaces(Material m)
    {
        if (bothFaces.TryGetValue(m, out var d) && d) return d;
        d = new Material(m);
        d.SetFloat("_Cull", 0);
        return bothFaces[m] = d;
    }

    static Mesh RingMesh => ringMesh ? ringMesh : (ringMesh = Ring(1, 0.035f, 40));

    // A flat crescent lying in the XZ plane, opening towards +z: outer radius 1, widest in the middle and thinning to nothing
    // at both ends; both faces drawn. halfAngle: degrees to each side of +z.
    static Mesh Arc(int halfAngle)
    {
        if (arcs.TryGetValue(halfAngle, out var m) && m) return m;
        const int Segments = 24;
        var v = new Vector3[(Segments + 1) * 4];
        var n = new Vector3[v.Length];
        var uv = new Vector2[v.Length];
        var t = new int[Segments * 12];
        for (int i = 0; i <= Segments; i++)
        {
            float u = i / (float)Segments, a = Mathf.Lerp(-halfAngle, halfAngle, u) * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            int k = i * 4;
            v[k] = v[k + 2] = dir;
            v[k + 1] = v[k + 3] = dir * (1 - ArcThickness * Mathf.Sin(u * Mathf.PI));
            n[k] = n[k + 1] = Vector3.up;
            n[k + 2] = n[k + 3] = Vector3.down;
            uv[k] = uv[k + 2] = new Vector2(u, 1f);
            uv[k + 1] = uv[k + 3] = new Vector2(u, 0f);
        }
        for (int i = 0; i < Segments; i++)
        {
            int k = i * 4, q = i * 12;
            t[q] = k; t[q + 1] = k + 4; t[q + 2] = k + 1;
            t[q + 3] = k + 1; t[q + 4] = k + 4; t[q + 5] = k + 5;
            t[q + 6] = k + 2; t[q + 7] = k + 3; t[q + 8] = k + 6;
            t[q + 9] = k + 3; t[q + 10] = k + 7; t[q + 11] = k + 6;
        }
        m = new Mesh { name = "Arco " + halfAngle, vertices = v, normals = n, uv = uv, triangles = t };
        m.RecalculateBounds();
        return arcs[halfAngle] = m;
    }

    // A translucent piece that grows from one size to another, drifts, spins round its own y and fades out; gone after life
    // seconds. follow: it keeps its place relative to that transform. delay: seconds hidden before it starts.
    Transform Wisp(Mesh mesh, Color tint, float alpha, float glow, Vector3 at, Quaternion rotation, Vector3 from, Vector3 to, float life,
        Vector3 velocity = default, float spin = 0, Transform follow = null, float delay = 0, bool useSlashTex = false)
    {
        Init();
        var c = new Color(tint.r, tint.g, tint.b, alpha);
        var g = glow > 0 ? new Color(tint.r * glow, tint.g * glow, tint.b * glow, 1) : Color.black;
        var mat = useSlashTex ? FxMaterial(c, glow, true, FxTexSlash) : BothFaces(Transparent(c, g));
        var go = Piece(transform, "Efecto", mesh, mat);
        go.transform.SetPositionAndRotation(at, rotation);
        go.transform.localScale = from;
        if (delay > 0) go.SetActive(false);
        wisps.Add(new WispState
        {
            T = go.transform, R = go.GetComponent<MeshRenderer>(), Follow = follow, Following = follow,
            Offset = follow ? at - follow.position : at, From = from, To = to, Velocity = velocity,
            Life = Mathf.Max(0.01f, life), Spin = spin, Delay = delay, Tint = c, Glow = g,
        });
        return go.transform;
    }

    void TickWisps(float dt)
    {
        block ??= new MaterialPropertyBlock();
        for (int i = wisps.Count - 1; i >= 0; i--)
        {
            var w = wisps[i];
            if (!w.T) { wisps.RemoveAt(i); continue; }
            if (w.Delay > 0)
            {
                w.Delay -= dt;
                if (w.Delay <= 0) w.T.gameObject.SetActive(true);
                wisps[i] = w;
                continue;
            }
            w.Age += dt;
            if (w.Age >= w.Life || (w.Following && !w.Follow))
            {
                Destroy(w.T.gameObject);
                wisps.RemoveAt(i);
                continue;
            }
            float u = w.Age / w.Life, grow = 1 - (1 - u) * (1 - u), fade = 1 - u * u;
            w.Offset += w.Velocity * dt;
            w.T.position = w.Following ? w.Follow.position + w.Offset : w.Offset;
            w.T.localScale = Vector3.Lerp(w.From, w.To, grow);
            if (w.Spin != 0) w.T.Rotate(0, w.Spin * dt, 0, Space.Self);
            block.SetColor(BaseColorId, new Color(w.Tint.r, w.Tint.g, w.Tint.b, w.Tint.a * fade));
            block.SetColor(EmissionId, w.Glow * fade);
            w.R.SetPropertyBlock(block);
            wisps[i] = w;
        }
    }

    void TickSkillFx(float dt)
    {
        TickWisps(dt);
        TickBeams(dt);
        TickAuras();
    }

    void ClearSkillFx()
    {
        wisps.Clear();
        beams.Clear();
        tinted.Clear();
        auras.Clear();
        shells.Clear();
        debris = null;
        host = null;
    }

    // A burst emitter of glowing cubes of one colour, made the first time that colour is asked for. rising: motes that float
    // up (heals) instead of sparks that fall.
    ParticleSystem Tinted(Color c, bool rising = false)
    {
        if (tinted.TryGetValue((c, rising), out var ps) && ps) return ps;
        return tinted[(c, rising)] = Burst(rising ? "Motas" : "Chispas de color", transform, c, 3f, rising ? -0.12f : 0.3f, !rising);
    }

    ParticleSystem Debris => debris ? debris : (debris = Burst("Escombros", transform, EarthTint, 0f, 1.2f));

    static Vector3 Floor(Vector3 p, float y = 0) => new Vector3(p.x, y, p.z);

    static Vector3 Flat(Vector3 d)
    {
        d.y = 0;
        return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward;
    }

    // ---------- Shapes ----------

    // A crescent in front of centre, opening along forward. roll: 0 lies flat, 90 stands upright (an overhead cut).
    void Slash(Vector3 centre, Vector3 forward, float radius, int halfAngle, float roll, Color tint, float life = SlashSeconds, float spin = 0, float delay = 0,
        float alpha = SlashAlpha, float glow = SlashGlow)
    {
        float sweep = spin != 0f ? spin : (roll >= 0f ? -90f : 90f);
        Wisp(Arc(halfAngle), tint, alpha, glow, centre, Quaternion.LookRotation(forward) * Quaternion.Euler(0, 0, roll),
            Vector3.one * radius * 0.65f, Vector3.one * radius * 1.05f, life, spin: sweep, delay: delay, useSlashTex: true);
        if (glow >= SlashGlow && delay <= 0f)
            Emit(Tinted(tint), centre + forward * (radius * 0.75f), forward, 8, 4.2f, 0.055f, life * 1.1f, 0.75f);
    }

    // A ring lying on the floor, from one radius to another.
    void GroundRing(Vector3 at, float from, float to, Color tint, float life, float delay = 0) =>
        Wisp(RingMesh, tint, 0.9f, 2.5f, Floor(at, 0.06f), Quaternion.Euler(90, 0, 0), Vector3.one * from, Vector3.one * to, life, delay: delay);

    // A ring standing upright, facing along forward: the shock of a blow that pushes.
    void Shock(Vector3 at, Vector3 forward, float from, float to, Color tint, float life, Vector3 velocity = default, float delay = 0) =>
        Wisp(RingMesh, tint, 0.8f, 2.5f, at, Quaternion.LookRotation(forward), Vector3.one * from, Vector3.one * to, life, velocity, delay: delay);

    void Puff(Vector3 at, float from, float to, Color tint, float alpha, float glow, float life, Vector3 velocity = default, float delay = 0) =>
        Wisp(sphere, tint, alpha, glow, at, Quaternion.identity, Vector3.one * from, Vector3.one * to, life, velocity, delay: delay);

    // A thin line along dir that thins out as it goes.
    void Streak(Vector3 at, Vector3 dir, float length, float width, Color tint, float life, float speed = 0, float delay = 0) =>
        Wisp(cube, tint, 0.8f, 2.5f, at + dir * length * 0.5f, Quaternion.LookRotation(dir), new Vector3(width, width, length),
            new Vector3(width * 0.15f, width * 0.15f, length * 1.3f), life, dir * speed, delay: delay);

    // Tinted sparks and a quick flash where something lands.
    void ElementBurst(Vector3 at, Vector3 dir, Color tint, bool heavy)
    {
        Emit(Tinted(tint), at, dir, heavy ? 14 : 8, heavy ? 5f : 3.5f, 0.04f, 0.4f, 0.9f);
        Puff(at, 0.1f, heavy ? 0.9f : 0.55f, tint, 0.6f, 3f, ImpactFlashSeconds);
    }

    // The floor breaking under a blow: dark cracks, a ring, dust and stones thrown up.
    void Crack(Vector3 at, float size)
    {
        at = Floor(at);
        for (int i = 0; i < 5; i++)
        {
            var dir = Quaternion.Euler(0, i * 72 + Random.Range(-20f, 20f), 0) * Vector3.forward;
            float length = size * Random.Range(0.6f, 1.1f);
            Wisp(cube, CrackTint, 0.85f, 0, at + Vector3.up * 0.03f + dir * length * 0.5f, Quaternion.LookRotation(dir),
                new Vector3(0.05f, 0.01f, length * 0.3f), new Vector3(0.07f, 0.01f, length), 1.2f);
        }
        GroundRing(at, 0.2f, size, EarthTint, 0.35f);
        Emit(Debris, at + Vector3.up * 0.1f, Vector3.up, 12, 4.5f, 0.09f, 0.8f, 0.6f);
        Emit(dust, at + Vector3.up * 0.1f, Vector3.up, 10, 1.6f, 0.11f, 0.7f, 1f);
    }

    // A beam from one point along dir: a white core inside a wide tinted halo, a flash at each end; it widens at once and thins out.
    void Beam(Vector3 from, Vector3 dir, float length, Color tint, float halfWidth)
    {
        var root = new GameObject("Rayo");
        root.transform.SetParent(transform, false);
        var to = from + dir * length;
        var halo = Line(root.transform, "Halo", tint, 0.4f, 2.5f, 2);
        var core = Line(root.transform, "Nucleo", Color.white, 0.95f, 4f, 2);
        halo.SetPosition(0, from); halo.SetPosition(1, to);
        core.SetPosition(0, from); core.SetPosition(1, to);
        halo.widthMultiplier = core.widthMultiplier = 0.01f;
        beams.Add(new BeamState { Root = root, Core = core, Halo = halo, Width = Mathf.Max(0.2f, halfWidth * 2) });
        Puff(from, 0.2f, 0.9f, tint, 0.6f, 4f, BeamSeconds * 0.5f);
        Shock(from, dir, 0.1f, Mathf.Max(0.45f, halfWidth * 1.4f), tint, BeamSeconds * 0.45f);
        Puff(to, 0.3f, 1.6f, tint, 0.6f, 4f, BeamSeconds);
        Shock(to, -dir, 0.15f, Mathf.Max(0.75f, halfWidth * 2.2f), tint, BeamSeconds * 0.65f);
        Emit(Tinted(tint), to, -dir, 22, 5.5f, 0.06f, 0.5f, 1.2f);
    }

    void TickBeams(float dt)
    {
        for (int i = beams.Count - 1; i >= 0; i--)
        {
            var b = beams[i];
            b.Age += dt;
            if (!b.Root || b.Age >= BeamSeconds)
            {
                if (b.Root) Destroy(b.Root);
                beams.RemoveAt(i);
                continue;
            }
            float u = b.Age / BeamSeconds;
            float w = b.Width * (u < BeamRise ? u / BeamRise : 1 - (u - BeamRise) / (1 - BeamRise));
            b.Halo.widthMultiplier = Mathf.Max(0.01f, w * (1 + 0.12f * Mathf.Sin(b.Age * 60)));
            b.Core.widthMultiplier = Mathf.Max(0.005f, w * 0.3f);
            beams[i] = b;
        }
    }

    static LineRenderer Line(Transform parent, string name, Color tint, float alpha, float glow, int points, bool world = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var l = go.AddComponent<LineRenderer>();
        l.useWorldSpace = world;
        l.positionCount = points;
        l.numCapVertices = 3;
        l.sharedMaterial = FxMaterial(new Color(tint.r, tint.g, tint.b, alpha), glow, glow > 0.5f, FxTexSoftGlow);
        l.shadowCastingMode = ShadowCastingMode.Off;
        l.receiveShadows = false;
        return l;
    }

    // ---------- Skills ----------

    // One hit of a recipe as it resolves. origin: the caster (at any height: the effects take the floor's); forward: its
    // facing; hit: which of the recipe's hits this is, from 0; reach: metres the hit covers (the weapon's reach, or the
    // recipe's range); target: where a Ground skill lands or the ally an Ally skill touches.
    public void SkillStrike(SkillRecipe r, int hit, Vector3 origin, Vector3 forward, float reach, Vector3 target)
    {
        if (!this || r == null) return;
        forward = Flat(forward);
        var feet = Floor(origin);
        var chest = feet + Vector3.up * ChestHeight;
        var right = Vector3.Cross(Vector3.up, forward);
        var spot = Floor(target);
        int side = hit % 2 == 0 ? 1 : -1;
        reach = Mathf.Max(reach, 1f);
        var tint = r.Element != Element.None ? ElementColor(r.Element) : r.Pure || r.Resource == SkillResource.Mana ? PureTint
            : r.Resource == SkillResource.Ki ? KiTint : SteelTint;
        switch (r.Id)
        {
            case "wide_slash":
                Slash(chest, forward, reach, 60, -14, SteelTint);
                Slash(chest, forward, reach * 0.8f, 60, -14, Color.white, SlashSeconds * 0.7f);
                break;
            case "steel_whirl":
                Slash(chest, forward, reach, 170, 8 * side, SteelTint, WhirlSeconds, WhirlSpin * side);
                Slash(chest + Vector3.down * 0.35f, -forward, reach * 0.75f, 170, -8 * side, Color.white, WhirlSeconds, WhirlSpin * side);
                break;
            case "breaker":
                Slash(chest + Vector3.up * 0.3f, forward, reach + 0.4f, 60, 90, SteelTint);
                Crack(feet + forward * reach, 1.6f);
                break;
            case "shoulder_charge":
                Shock(chest + forward * reach * 0.8f, forward, 0.3f, 1.3f, WindTint, 0.25f);
                Emit(sparks, chest + forward * reach * 0.8f, forward, 10, 5f, 0.035f, 0.3f, 0.8f);
                break;
            case "shield_slam":
                Shock(chest + forward * reach * 0.8f, forward, 0.3f, 1.6f, SteelTint, 0.28f);
                Shock(chest + forward * reach * 0.8f, forward, 0.2f, 1f, Color.white, 0.2f, delay: 0.05f);
                Emit(sparks, chest + forward * reach * 0.8f, forward, 16, 6f, 0.035f, 0.3f, 0.9f);
                break;
            case "iron_stomp":
                GroundRing(feet, 0.4f, reach, EarthTint, 0.4f);
                GroundRing(feet, 0.3f, reach * 0.7f, SteelTint, 0.35f, 0.08f);
                for (int i = 0; i < 8; i++)
                    Emit(Debris, feet + Quaternion.Euler(0, i * 45, 0) * forward * reach * 0.5f + Vector3.up * 0.1f, Vector3.up, 3, 4.5f, 0.09f, 0.8f, 0.5f);
                Emit(dust, feet + Vector3.up * 0.1f, Vector3.up, 12, 1.8f, 0.11f, 0.7f, 1f);
                break;
            case "double_stab":
            {
                var from = chest + right * 0.18f * side + forward * 0.4f;
                Streak(from, forward, reach, 0.05f, SteelTint, 0.16f);
                Puff(from + forward * reach, 0.05f, 0.35f, Color.white, 0.7f, 4f, 0.12f);
                break;
            }
            case "ambush":
                Puff(chest + forward * reach * 0.8f, 0.2f, 1.4f, DarkTint, 0.7f, 2f, 0.3f);
                Slash(chest + Vector3.up * 0.3f, forward, reach + 0.3f, 60, 90, UmbralSpark);
                Slash(chest, forward, reach, 60, -60, Color.white, SlashSeconds * 0.7f, delay: 0.04f);
                break;
            case "advantage_leap":
                Slash(chest, forward, Mathf.Min(reach, 2.2f), 60, 35, SteelTint); // a caster may pass the leap's range as reach
                break;
            case "smoke_veil":
                for (int i = 0; i < 9; i++)
                {
                    var off = Random.insideUnitCircle * 0.8f;
                    var at = feet + new Vector3(off.x, Random.Range(0.4f, 1.6f), off.y);
                    Puff(at, 0.3f, Random.Range(1.4f, 2.2f), SmokeTint, 0.55f, 0, Random.Range(1.4f, 2f), new Vector3(off.x * 0.5f, 0.3f, off.y * 0.5f));
                }
                break;
            case "knuckle_burst":
            {
                var at = chest + forward * Mathf.Min(reach, 1.4f) + right * ((hit % 3 - 1) * 0.22f) + Vector3.up * (hit % 2 * 0.15f);
                Puff(at, 0.08f, 0.5f, KiTint, 0.7f, 4f, 0.14f);
                Shock(at, forward, 0.08f, 0.45f, KiTint, 0.15f);
                Emit(Tinted(KiTint), at, forward, 9, 4.8f, 0.045f, 0.22f, 0.9f);
                break;
            }
            case "rift_palm":
                for (int i = 0; i < 3; i++)
                    Shock(chest + forward * 0.5f, forward, 0.15f * (i + 1), 0.6f * (i + 1), WindTint, 0.3f, forward * (6 + 2 * i), 0.04f * i);
                break;
            case "low_sweep":
                Slash(feet + Vector3.up * 0.25f, forward, reach, 170, 0, KiTint, WhirlSeconds, WhirlSpin);
                Emit(Tinted(KiTint), feet + Vector3.up * 0.25f, Vector3.up * 0.2f, 14, 4.5f, 0.05f, 0.35f, 1.4f);
                break;
            case "fist_path": // CombatFx.FistRay draws it
                break;
            case "fleeting_step":
                Wisp(sphere, KiTint, 0.45f, 2f, feet + Vector3.up * 0.9f, Quaternion.identity, new Vector3(0.5f, 1.6f, 0.5f), new Vector3(0.2f, 1.8f, 0.2f), 0.35f);
                break;
            case "war_cry":
                Wisp(RingMesh, RageTint, 0.9f, 3f, chest, Quaternion.Euler(90, 0, 0), Vector3.one * 0.3f, Vector3.one * ShoutRadius, ShoutSeconds);
                Wisp(RingMesh, RageTint, 0.9f, 3f, chest, Quaternion.Euler(90, 0, 0), Vector3.one * 0.3f, Vector3.one * ShoutRadius * 0.7f, ShoutSeconds, delay: 0.12f);
                Emit(Tinted(RageTint), chest, Vector3.up * 0.15f, 18, 6.5f, 0.055f, 0.38f, 1.5f);
                break;
            case "challenge":
                Wisp(RingMesh, HeavyWarn, 0.9f, 3f, chest, Quaternion.Euler(90, 0, 0), Vector3.one * 0.3f, Vector3.one * reach, ShoutSeconds);
                Emit(Tinted(HeavyWarn), chest, Vector3.up * 0.2f, 14, 5.5f, 0.05f, 0.35f, 1.4f);
                break;
            case "iron_stance":
                GroundRing(feet, 1.6f, 0.5f, SteelTint, 0.45f);
                Puff(feet + Vector3.up * 0.9f, 2.2f, 1.6f, SteelTint, 0.25f, 1f, 0.4f);
                Emit(Tinted(SteelTint, true), feet + Vector3.up * 0.4f, Vector3.up, 12, 1.8f, 0.05f, 0.7f, 0.9f);
                Emit(dust, feet + Vector3.up * 0.05f, Vector3.up, 6, 1.5f, 0.1f, 0.6f, 1f);
                break;
            case "shield_riposte":
            {
                var at = chest + forward * 0.7f + Vector3.up * 0.2f;
                Shock(at, forward, 0.5f, 0.12f, SteelTint, 0.25f);
                Emit(flash, at, Vector3.up, 14, 4f, 0.035f, 0.3f, 1f);
                break;
            }
            case "mage_barrier": // the shell itself is drawn while the barrier stands (SyncShell)
                GroundRing(feet, 0.3f, ShellWidth, PureTint, 0.45f);
                Emit(Tinted(PureTint, true), feet + Vector3.up * 0.5f, Vector3.up, 14, 1.6f, 0.05f, 0.8f, 0.8f);
                break;
            case "mana_beam":
                Beam(chest + forward * 0.4f, forward, reach, PureTint, r.Radius);
                break;
            case "arcane_orb":
                Puff(spot + Vector3.up * 0.4f, 0.3f, r.Radius * 2.1f, PureTint, 0.55f, 3.5f, 0.45f);
                Puff(spot + Vector3.up * 0.4f, 0.15f, r.Radius * 1.1f, Color.white, 0.75f, 4.5f, 0.22f);
                GroundRing(spot, 0.3f, r.Radius, PureTint, 0.4f);
                GroundRing(spot, 0.2f, r.Radius * 1.25f, Color.white, 0.35f, 0.08f);
                Emit(Tinted(PureTint), spot + Vector3.up * 0.35f, Vector3.up * 0.3f, 24, r.Radius * 3f, 0.065f, 0.45f, 1.5f);
                break;
            case "relief_circle":
                GroundRing(spot, r.Radius * 0.2f, r.Radius, HealTint, 0.6f);
                GroundRing(spot, r.Radius * 0.2f, r.Radius, LightTint, 0.6f, 0.15f);
                for (int i = 0; i < 24; i++)
                {
                    var off = Random.insideUnitCircle * r.Radius;
                    Emit(Tinted(i % 3 == 0 ? LightTint : HealTint, true), spot + new Vector3(off.x, Random.Range(0.1f, 0.6f), off.y), Vector3.up, 1, 1.2f, 0.05f, 1.1f, 0.2f);
                }
                break;
            case "protective_barrier":
                GroundRing(spot, 0.3f, ShellWidth, LightTint, 0.45f);
                Emit(Tinted(LightTint, true), spot + Vector3.up * 0.5f, Vector3.up, 14, 1.6f, 0.05f, 0.8f, 0.8f);
                break;
            case "feather_downpour":
                for (int i = 0; i < DownpourStreaks; i++)
                {
                    var off = Random.insideUnitCircle * r.Radius;
                    Wisp(cube, WindTint, 0.9f, 3f, spot + new Vector3(off.x, DownpourHeight, off.y), Quaternion.Euler(90, 0, 0),
                        new Vector3(0.032f, 0.032f, 1.35f), new Vector3(0.01f, 0.01f, 1.35f), DownpourHeight / DownpourSpeed, Vector3.down * DownpourSpeed, delay: i * 0.012f);
                }
                GroundRing(spot, r.Radius * 0.4f, r.Radius, WindTint, 0.35f, DownpourHeight / DownpourSpeed);
                Emit(sparks, spot + Vector3.up * 0.15f, Vector3.up, 16, 4.5f, 0.05f, 0.35f, 1.2f);
                break;
            case "penumbra_pool":
                for (int i = 0; i < 6; i++)
                {
                    var off = Random.insideUnitCircle * r.Radius;
                    Puff(spot + new Vector3(off.x, 0.15f, off.y), 0.15f, 0.7f, DarkTint, 0.6f, 1.5f, 0.7f, Vector3.up * 0.6f, i * 0.05f);
                }
                Emit(Tinted(PoisonTint, true), spot + Vector3.up * 0.2f, Vector3.up, 8, 1f, 0.04f, 0.9f, 1.5f);
                break;
            default:
                switch (r.Shape)
                {
                    case SkillShape.Shot: return; // the projectile is the effect (DressShot)
                    case SkillShape.Melee: Slash(chest, forward, Mathf.Max(reach, 1.2f), 60, 25 * side, tint); break;
                    case SkillShape.Cone:
                        Wisp(Arc(Mathf.Clamp(Mathf.RoundToInt(r.Angle * 0.5f), 10, 175)), tint, 0.8f, 3f, feet + Vector3.up * 0.9f,
                            Quaternion.LookRotation(forward), Vector3.one * 0.5f, Vector3.one * reach, 0.35f, useSlashTex: true);
                        Emit(Tinted(tint), chest + forward * 0.6f, forward, 16, 6f, 0.055f, 0.35f, 0.65f);
                        break;
                    case SkillShape.Area:
                        GroundRing(feet, 0.3f, reach, tint, 0.42f);
                        Emit(Tinted(tint), feet + Vector3.up * 0.3f, Vector3.up * 0.25f, 20, reach * 2.4f, 0.06f, 0.4f, 1.5f);
                        break;
                    case SkillShape.Ground:
                        GroundRing(spot, 0.3f, Mathf.Max(0.5f, r.Radius), tint, 0.42f);
                        Emit(Tinted(tint), spot + Vector3.up * 0.25f, Vector3.up * 0.3f, 18, Mathf.Max(2f, r.Radius * 2.4f), 0.06f, 0.42f, 1.4f);
                        break;
                    case SkillShape.Line: Beam(chest + forward * 0.4f, forward, reach, tint, r.Radius); break;
                    case SkillShape.Ally:
                        GroundRing(spot, 0.9f, 0.3f, tint, 0.45f);
                        Emit(Tinted(tint, true), spot + Vector3.up * 0.4f, Vector3.up, 12, 1.5f, 0.05f, 0.8f, 0.8f);
                        break;
                    default:
                        GroundRing(feet, 1.2f, 0.4f, tint, 0.4f);
                        Emit(Tinted(tint, true), feet + Vector3.up * 0.4f, Vector3.up, 12, 1.6f, 0.05f, 0.75f, 0.8f);
                        break;
                }
                break;
        }
        SkillEffects++;
        PlaySkillSound(r, hit, r.Shape is SkillShape.Ground or SkillShape.Ally ? spot : chest);
    }

    static void PlayFxSound(string key, Vector3 at, float volume = 0.85f, float pitch = 1f) =>
        GameAudio.PlayAt(key, at, volume, pitch);

    static void PlaySkillSound(SkillRecipe r, int hit, Vector3 at)
    {
        if (r == null) return;
        switch (r.Id)
        {
            case "wide_slash":
                PlayFxSound(Snd.SwingHeavy, at, 0.9f, 0.92f);
                PlayFxSound(Snd.SwingBlade, at, 0.7f, 1.1f);
                return;
            case "steel_whirl":
                PlayFxSound(Snd.SwingBlade, at, 0.85f, 1.02f + hit * 0.08f);
                PlayFxSound(Snd.SwingHeavy, at, 0.65f, 0.9f);
                return;
            case "breaker":
                PlayFxSound(Snd.SwingHeavy, at, 0.95f, 0.8f);
                PlayFxSound(Snd.HitArmour, at, 0.9f, 0.72f);
                PlayFxSound(Snd.Mining, at, 0.7f, 0.75f);
                return;
            case "shoulder_charge":
                PlayFxSound(Snd.SwingHeavy, at, 0.8f, 0.78f);
                PlayFxSound(Snd.HitFlesh, at, 0.85f, 0.82f);
                return;
            case "shield_slam":
                PlayFxSound(Snd.Block, at, 0.95f, 0.82f);
                PlayFxSound(Snd.Parry, at, 0.65f, 0.78f);
                return;
            case "iron_stomp":
                PlayFxSound(Snd.HitArmour, at, 0.95f, 0.68f);
                PlayFxSound(Snd.Mining, at, 0.85f, 0.7f);
                return;
            case "double_stab":
                PlayFxSound(Snd.SwingDagger, at, 0.9f, 1.05f + hit * 0.14f);
                return;
            case "ambush":
                PlayFxSound(Snd.CastDark, at, 0.75f, 1.15f);
                PlayFxSound(Snd.SwingBlade, at, 0.9f, 1.2f);
                return;
            case "advantage_leap":
                PlayFxSound(Snd.SwingSword, at, 0.85f, 1.1f);
                return;
            case "smoke_veil":
                PlayFxSound(Snd.CastDark, at, 0.85f, 0.85f);
                PlayFxSound(Snd.Swing, at, 0.6f, 0.7f);
                return;
            case "knuckle_burst":
                PlayFxSound(Snd.SwingDagger, at, 0.75f, 1.1f + hit * 0.1f);
                PlayFxSound(Snd.HitFlesh, at, 0.75f, 1.05f + hit * 0.08f);
                return;
            case "rift_palm":
                PlayFxSound(Snd.ImpactMana, at, 0.85f, 1.1f);
                PlayFxSound(Snd.SwingHeavy, at, 0.8f, 0.85f);
                return;
            case "low_sweep":
                PlayFxSound(Snd.SwingHeavy, at, 0.9f, 1.05f);
                PlayFxSound(Snd.Buff, at, 0.55f, 1.15f);
                return;
            case "fleeting_step":
                PlayFxSound(Snd.CastLight, at, 0.55f, 1.35f);
                PlayFxSound(Snd.Swing, at, 0.8f, 1.3f);
                return;
            case "war_cry":
                PlayFxSound(Snd.Shout, at, 1f, 0.92f);
                PlayFxSound(Snd.Buff, at, 0.6f, 0.88f);
                return;
            case "challenge":
                PlayFxSound(Snd.Shout, at, 0.95f, 1.02f);
                PlayFxSound(Snd.Block, at, 0.55f, 1.05f);
                return;
            case "iron_stance":
                PlayFxSound(Snd.HitArmour, at, 0.9f, 0.85f);
                PlayFxSound(Snd.Buff, at, 0.75f, 0.82f);
                return;
            case "shield_riposte":
                PlayFxSound(Snd.Parry, at, 0.95f, 1.1f);
                PlayFxSound(Snd.SwingSword, at, 0.75f, 1.15f);
                return;
            case "mage_barrier":
                PlayFxSound(Snd.Buff, at, 0.85f, 1.12f);
                PlayFxSound(Snd.CastMana, at, 0.75f, 1.2f);
                return;
            case "protective_barrier":
                PlayFxSound(Snd.Buff, at, 0.85f, 1.05f);
                PlayFxSound(Snd.CastLight, at, 0.8f, 1.12f);
                return;
            case "mana_beam":
                PlayFxSound(Snd.CastMana, at, 0.95f, 0.88f);
                PlayFxSound(Snd.ImpactLightning, at, 0.75f, 0.95f);
                return;
            case "arcane_orb":
                PlayFxSound(Snd.ImpactMana, at, 0.95f, 0.82f);
                PlayFxSound(Snd.CastMana, at, 0.7f, 1.15f);
                return;
            case "relief_circle":
                PlayFxSound(Snd.Heal, at, 0.95f, 1f);
                PlayFxSound(Snd.CastLight, at, 0.6f, 1.1f);
                return;
            case "feather_downpour":
                PlayFxSound(Snd.BowRelease, at, 0.85f, 1.1f);
                PlayFxSound(Snd.ArrowHit, at, 0.75f, 0.95f);
                return;
            case "penumbra_pool":
                PlayFxSound(Snd.CastDark, at, 0.85f, 0.78f);
                PlayFxSound(Snd.ImpactDark, at, 0.7f, 0.85f);
                return;
            default:
                if (SkillRules.Heals(r)) { PlayFxSound(Snd.Heal, at, 0.9f, 1f); return; }
                if (r.Element != Element.None)
                {
                    PlayFxSound(Snd.CastOf(r.Element), at, 0.8f, 1f);
                    if (r.Shape is SkillShape.Cone or SkillShape.Area or SkillShape.Ground or SkillShape.Line)
                        PlayFxSound(Snd.ImpactOf(r.Element), at, 0.75f, 0.95f);
                    return;
                }
                if (r.Shape == SkillShape.Melee) PlayFxSound(Snd.SwingHeavy, at, 0.85f, 1f);
                else if (r.Shape == SkillShape.Line) { PlayFxSound(Snd.CastMana, at, 0.85f, 0.92f); PlayFxSound(Snd.ImpactMana, at, 0.75f, 0.95f); }
                else if (r.Shape is SkillShape.Self or SkillShape.Ally) PlayFxSound(Snd.Buff, at, 0.85f, 1f);
                else PlayFxSound(Snd.ImpactMana, at, 0.85f, 1f);
                return;
        }
    }

    // A basic swing's trace by weapon family, shown as the blow lands (delay seconds from now): thrusting weapons leave a
    // line, fists a short burst, daggers a small quick cut, the rest a crescent whose tilt follows the combo.
    public void SwingArc(Vector3 origin, Vector3 forward, float reach, WeaponFamily family, int step, bool heavy, bool twoHanded, float delay)
    {
        if (!this) return;
        forward = Flat(forward);
        var chest = Floor(origin) + Vector3.up * ChestHeight;
        reach = Mathf.Max(reach, 0.8f);
        float life = heavy ? SlashSeconds * 1.3f : SlashSeconds * 0.8f;
        switch (family)
        {
            case WeaponFamily.Spear:
            case WeaponFamily.Rapier:
                Streak(chest + forward * 0.4f, forward, reach, heavy ? 0.06f : 0.035f, SteelTint, life * 0.8f, delay: delay);
                break;
            case WeaponFamily.Gauntlets:
                Puff(chest + forward * Mathf.Min(reach, 1.3f) + Vector3.Cross(Vector3.up, forward) * (step % 2 == 0 ? -0.15f : 0.15f),
                    0.06f, heavy ? 0.6f : 0.35f, KiTint, 0.6f, 3f, life * 0.6f, delay: delay);
                break;
            case WeaponFamily.Dagger:
                Slash(chest, forward, reach, 35, step % 2 == 0 ? -40 : 40, SteelTint, life * 0.7f, delay: delay, alpha: SwingAlpha, glow: SwingGlow);
                break;
            default:
            {
                bool chop = family is WeaponFamily.Mace or WeaponFamily.Axe;
                float roll = heavy || chop ? (step % 3 == 1 ? 60 : 90) : step % 3 == 0 ? -25 : step % 3 == 1 ? 155 : 90;
                Slash(chest + Vector3.up * (roll == 90 ? 0.3f : 0), forward, reach, twoHanded ? 75 : 55, roll, SteelTint, life, delay: delay, alpha: SwingAlpha, glow: SwingGlow);
                break;
            }
        }
    }

    // Lines of rushing air along a dash, from origin along dir: the player runs through them, a watcher sees them trail.
    public void SpeedLines(Vector3 origin, Vector3 dir, float length)
    {
        if (!this || length < 0.5f) return;
        dir = Flat(dir);
        var centre = Floor(origin) + Vector3.up * 1.2f;
        var side = Vector3.Cross(Vector3.up, dir);
        for (int i = 0; i < SpeedLineCount; i++)
        {
            var off = Quaternion.AngleAxis(i * (360f / SpeedLineCount) + Random.Range(-15f, 15f), dir) * side * Random.Range(0.45f, 0.8f);
            float len = Random.Range(0.8f, 1.6f);
            Wisp(cube, WindTint, 0.6f, 1.5f, centre + off + dir * Random.Range(0.3f, length), Quaternion.LookRotation(dir),
                new Vector3(0.025f, 0.025f, len), new Vector3(0.004f, 0.004f, len * 1.4f), SpeedLineSeconds, -dir * 4f);
        }
    }

    // Where a body vanishes from, or appears at, in a blink.
    public void BlinkPuff(Vector3 at)
    {
        if (!this) return;
        var feet = Floor(at);
        for (int i = 0; i < 5; i++)
        {
            var off = Random.insideUnitCircle * 0.35f;
            Puff(feet + new Vector3(off.x, 0.3f + i * 0.3f, off.y), 0.25f, 0.9f, SootTint, 0.6f, 0, 0.45f, new Vector3(off.x, 0.5f, off.y));
        }
        Emit(Tinted(UmbralSpark), feet + Vector3.up * 0.9f, Vector3.up, 10, 2.5f, 0.03f, 0.4f, 1.5f);
        PlayFxSound(Snd.CastDark, feet + Vector3.up, 0.72f, 1.25f);
        SkillEffects++;
    }

    // Green and gold motes rising round whoever was just healed. at: the feet (or any point above them).
    public void HealMotes(Vector3 at)
    {
        if (!this) return;
        var feet = Floor(at);
        for (int i = 0; i < 14; i++)
        {
            var off = Random.insideUnitCircle.normalized * Random.Range(0.3f, 0.55f);
            Emit(Tinted(i % 3 == 0 ? LightTint : HealTint, true), feet + new Vector3(off.x, Random.Range(0.1f, 1.1f), off.y), Vector3.up, 1, 1.3f, 0.045f, 0.9f, 0.15f);
        }
    }

    // ---------- Projectiles ----------

    // The size of a spell's core in flight: a shard of ice and a dart of pure mana are long, fire and shadow are big.
    public static Vector3 ShotCore(Element e) => e switch
    {
        Element.Fire => Vector3.one * 0.2f,
        Element.Ice => new Vector3(0.07f, 0.07f, 0.36f),
        Element.Lightning => Vector3.one * 0.1f,
        Element.Dark => Vector3.one * 0.18f,
        Element.Light => Vector3.one * 0.1f,
        Element.None => new Vector3(0.06f, 0.06f, 0.3f),
        _ => Vector3.one * 0.14f,
    };

    // What a projectile carries in flight, and the flash where it leaves from: an arrow a thin streak, a thrown dagger a wider
    // one, a spell its element's trail, particles and light. Returns the zigzag of a lightning bolt (Crackle moves it), else null.
    public LineRenderer DressShot(Transform shot, bool arrow, bool dagger, Element e, Vector3 from, Vector3 dir, Color? tint = null)
    {
        if (!this) return null;
        SkillEffects++;
        if (arrow || dagger)
        {
            Trail(shot, dagger ? SteelTint : Color.white, dagger ? DaggerTrailWidth : ArrowTrailWidth, ArrowTrailSeconds, 1.5f);
            return null;
        }
        var c = e == Element.None && tint.HasValue ? tint.Value : SpellColor(e);
        Puff(from, 0.08f, 0.48f, c, 0.75f, 4f, LaunchFlashSeconds);
        Shock(from, dir, 0.04f, 0.34f, c, LaunchFlashSeconds * 1.15f);
        Emit(Tinted(c), from, dir, 9, 4.6f, 0.045f, 0.25f, 0.6f);
        // Soft glowing additive halo on every caster bolt so basic attacks read as concentrated magic, not solid marbles.
        ShotHalo(shot, c, e == Element.Fire || e == Element.Dark ? 0.36f : 0.26f);
        switch (e)
        {
            case Element.Fire:
            {
                Trail(shot, c, 0.28f, 0.24f, 3.2f);
                var flames = ShotParticles(shot, "Llamas", c, 3.2f, cube, 6f, 0.35f, 0.22f, 0.07f, -0.25f, 0.35f);
                flames.GetComponent<ParticleSystemRenderer>().sharedMaterial = FxMaterial(new Color(c.r, c.g, c.b, 0.92f), 2.5f, true, FxTexFlame);
                ShotParticles(shot, "Brasas", EmberTint, 4f, cube, 2.5f, 0.7f, 0.055f, 0.1f, 0.4f, 1.2f);
                ShotLight(shot, c, 5.5f, 2.4f);
                return null;
            }
            case Element.Ice:
                Trail(shot, FrostTint, 0.14f, 0.28f, 3f);
                ShotParticles(shot, "Escarcha", FrostTint, 2.8f, cube, 4.5f, 0.55f, 0.085f, 0.08f, 0.05f, 0.35f);
                ShotLight(shot, c, 4f, 1.6f);
                return null;
            case Element.Lightning:
            {
                Trail(shot, c, 0.07f, 0.12f, 4.2f);
                ShotParticles(shot, "Chispas", c, 4f, cube, 5f, 0.14f, 0.045f, 0.12f, 0, 3.2f);
                ShotLight(shot, c, 4.5f, 2.0f);
                var bolt = Line(shot, "Rayo", c, 0.95f, 4f, CracklePoints, false);
                bolt.widthMultiplier = 0.045f;
                Crackle(bolt);
                return bolt;
            }
            case Element.Dark:
                Trail(shot, UmbralSpark, 0.22f, 0.35f, 2.2f);
                ShotParticles(shot, "Humo", SootTint, 0, sphere, 4.5f, 0.7f, 0.24f, 0.06f, -0.05f, 0.2f);
                ShotParticles(shot, "Ascuas", UmbralSpark, 3.5f, cube, 2.5f, 0.45f, 0.055f, 0.12f, 0, 0.6f);
                ShotLight(shot, UmbralSpark, 4f, 1.5f);
                return null;
            case Element.Light:
                Trail(shot, c, 0.12f, 0.3f, 4.2f);
                ShotParticles(shot, "Destellos", c, 5f, cube, 4f, 0.42f, 0.055f, 0.1f, 0, 0.7f);
                ShotLight(shot, c, 6f, 2.5f);
                return null;
            case Element.Nature:
                Trail(shot, c, 0.12f, 0.28f, 2.6f);
                ShotParticles(shot, "Esporas", c, 2.2f, cube, 4f, 0.6f, 0.065f, 0.1f, -0.03f, 0.35f);
                ShotLight(shot, c, 4f, 1.6f);
                return null;
            default:
                Trail(shot, c, 0.11f, 0.3f, 3.8f);
                ShotParticles(shot, "Motas", c, 4.2f, cube, 4f, 0.34f, 0.055f, 0.07f, 0, 0.55f);
                ShotLight(shot, c, 4.2f, 1.7f);
                return null;
        }
    }

    // A new zigzag behind a lightning bolt, in its own space (it flies along +z).
    public static void Crackle(LineRenderer bolt)
    {
        int n = bolt.positionCount;
        for (int i = 0; i < n; i++)
        {
            var j = i == 0 ? Vector2.zero : Random.insideUnitCircle * CrackleJitter;
            bolt.SetPosition(i, new Vector3(j.x, j.y, -CrackleLength * i / (n - 1f)));
        }
    }

    // Where a shot ends on something: an arrow a crisp impact flash and sparks, a spell its element's burst and shockwave.
    public void ShotImpact(Vector3 at, Vector3 dir, bool arrow, Element e, Color? tint = null)
    {
        if (!this) return;
        dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector3.forward;
        if (arrow)
        {
            Emit(sparks, at, -dir, 9, 4.5f, 0.045f, 0.22f, 0.9f);
            Puff(at, 0.06f, 0.28f, LightTint, 0.55f, 2f, 0.1f);
            PlayFxSound(Snd.ArrowHit, at, 0.8f, 1f);
            return;
        }
        var c = e == Element.None && tint.HasValue ? tint.Value : SpellColor(e);
        ElementBurst(at, -dir, c, false);
        Shock(at, -dir, 0.1f, 0.85f, c, 0.2f);
        PlayFxSound(Snd.ImpactOf(e), at, 0.85f, 1f);
        switch (e)
        {
            case Element.Fire:
                Emit(Tinted(EmberTint), at, Vector3.up, 16, 4f, 0.06f, 0.65f, 1.2f);
                Puff(at, 0.2f, 1.2f, c, 0.6f, 3.5f, 0.26f);
                break;
            case Element.Ice:
                Emit(Tinted(FrostTint), at, -dir, 16, 5f, 0.07f, 0.45f, 1.6f);
                Puff(at, 0.2f, 0.95f, FrostTint, 0.4f, 1.5f, 0.45f);
                break;
            case Element.Lightning:
                Puff(at, 0.1f, 1f, Color.white, 0.8f, 5f, 0.09f);
                Emit(Tinted(c), at, Vector3.up, 14, 8f, 0.05f, 0.18f, 2f);
                break;
            case Element.Dark:
                Puff(at, 0.2f, 1.1f, SootTint, 0.65f, 0, 0.5f, Vector3.up * 0.4f);
                Emit(Tinted(UmbralSpark), at, -dir, 12, 3.8f, 0.055f, 0.42f, 1.5f);
                break;
            case Element.Light:
                Puff(at, 0.1f, 1.1f, Color.white, 0.7f, 5f, 0.2f);
                Emit(Tinted(c, true), at, Vector3.up, 12, 1.8f, 0.06f, 0.7f, 1.5f);
                break;
        }
    }

    static void Trail(Transform shot, Color tint, float width, float seconds, float glow)
    {
        var go = new GameObject("Estela");
        go.transform.SetParent(shot, false);
        var t = go.AddComponent<TrailRenderer>();
        t.time = seconds;
        t.startWidth = width;
        t.endWidth = 0;
        t.minVertexDistance = 0.04f;
        t.numCapVertices = 3;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.Lerp(tint, Color.white, 0.45f), 0f), new GradientColorKey(tint, 0.35f), new GradientColorKey(tint, 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) });
        t.colorGradient = grad;
        t.sharedMaterial = FxMaterial(new Color(tint.r, tint.g, tint.b, 0.85f), glow, glow > 0.5f, FxTexSoftGlow);
        t.shadowCastingMode = ShadowCastingMode.Off;
        t.receiveShadows = false;
    }

    // Particles left behind along the flight (per metre, so a fast shot leaves as many as a slow one).
    static ParticleSystem ShotParticles(Transform shot, string name, Color c, float glow, Mesh mesh, float perMetre, float life, float size, float radius, float gravity, float speed)
    {
        var ps = Particles(name, shot, c, glow, mesh, true);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startSpeed = speed;
        main.gravityModifier = gravity;
        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.rateOverDistance = perMetre;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;
        return ps;
    }

    // Soft additive halo riding on a spell projectile so basic caster bolts glow cleanly in flight.
    static void ShotHalo(Transform shot, Color c, float size)
    {
        var ps = Particles("Halo", shot, c, 3.2f, cube, false);
        var main = ps.main;
        main.startLifetime = 0.16f;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.85f, size * 1.15f);
        main.startSpeed = 0f;
        main.maxParticles = 6;
        var emission = ps.emission;
        emission.rateOverTime = 24f;
    }

    static void ShotLight(Transform shot, Color c, float range, float intensity)
    {
        var go = new GameObject("Luz");
        go.transform.SetParent(shot, false);
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.range = range;
        l.intensity = intensity;
        l.shadows = LightShadows.None;
    }

    // ---------- Buff auras ----------

    // Every fighter with a buff carries its aura while the buff lasts: read from each one's BuffSet, so it does not matter who granted it.
    void TickAuras()
    {
        if (!host) host = GetComponentInParent<ArenaBootstrap>();
        if (!host) return;
        var p = host.Player;
        if (p)
        {
            SyncAuras(p.transform, p.Buffs, p.Alive, PlayerAuraY);
            SyncShell(p.transform, p.Barrier, p.Alive, 0, PlayerShellHeight, ShellWidth); // the player's origin is mid-body
        }
        var enemies = host.Enemies;
        for (int i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (!e) continue;
            SyncAuras(e.transform, e.Buffs, e.Alive, EnemyAuraY);
            SyncShell(e.transform, e.Barrier, e.Alive, e.Height * 0.5f, e.Height * EnemyShellHeightFactor, Mathf.Max(ShellWidth, e.Radius * EnemyShellWidthFactor));
        }
        if (Time.time < auraPruneAt) return;
        auraPruneAt = Time.time + AuraPruneSeconds;
        List<Transform> gone = null;
        foreach (var kv in auras)
            if (!kv.Key) (gone ??= new List<Transform>()).Add(kv.Key);
        if (gone != null) foreach (var t in gone) auras.Remove(t);
        gone = null;
        foreach (var kv in shells)
            if (!kv.Key) (gone ??= new List<Transform>()).Add(kv.Key);
        if (gone != null) foreach (var t in gone) shells.Remove(t);
    }

    // Every fighter under a barrier wears a shell while it stands: read from its Barrier, so it does not matter who raised it.
    // The shell flashes when the barrier takes damage and bursts when it breaks; one whose time runs out just goes.
    void SyncShell(Transform who, Barrier barrier, bool alive, float centreY, float height, float width)
    {
        bool has = shells.TryGetValue(who, out var s) && s.R;
        if (!alive || !barrier.Active)
        {
            if (!has) return;
            if (barrier.Broken)
            {
                var at = s.R.transform.position;
                Puff(at, height * 0.8f, height * 1.5f, PureTint, 0.35f, 2f, 0.3f);
                Emit(Tinted(PureTint), at, Vector3.up, 28, 4f, 0.05f, 0.5f, 1.6f);
            }
            Destroy(s.R.gameObject);
            shells.Remove(who);
            return;
        }
        if (!has)
        {
            Init();
            var go = Piece(who, "Barrera", sphere, BothFaces(Transparent(new Color(PureTint.r, PureTint.g, PureTint.b, ShellAlpha), PureTint * ShellGlow)));
            go.transform.localPosition = new Vector3(0, centreY, 0);
            go.transform.localScale = new Vector3(width, height, width);
            s = new ShellState { R = go.GetComponent<MeshRenderer>(), Points = barrier.Points };
        }
        if (barrier.Points < s.Points) s.Flash = ShellFlashSeconds;
        s.Points = barrier.Points;
        s.Flash = Mathf.Max(0, s.Flash - Time.deltaTime);
        float k = 1 + ShellFlashGain * s.Flash / ShellFlashSeconds;
        block ??= new MaterialPropertyBlock();
        block.SetColor(BaseColorId, new Color(PureTint.r, PureTint.g, PureTint.b, Mathf.Min(1f, ShellAlpha * k)));
        block.SetColor(EmissionId, PureTint * (ShellGlow * k));
        s.R.SetPropertyBlock(block);
        shells[who] = s;
    }

    void SyncAuras(Transform who, BuffSet buffs, bool alive, float y)
    {
        auras.TryGetValue(who, out var set);
        for (int i = 0; i < BuffCount; i++)
        {
            bool on = alive && buffs.Has((Buff)i);
            if (on && (set == null || !set[i]))
            {
                if (set == null) auras[who] = set = new ParticleSystem[BuffCount];
                set[i] = BuffAura(who, (Buff)i, y);
            }
            else if (!on && set != null && set[i])
            {
                Destroy(set[i].gameObject);
                set[i] = null;
            }
        }
    }

    // Motes rising from a ring round the feet: red embers for Fortaleza, quick pale streaks for Celeridad, slow steel flakes
    // for Guardia, slow gold for Bendición, quick gold for Frenesí.
    static ParticleSystem BuffAura(Transform who, Buff b, float y)
    {
        var (c, glow, rate, life, size, rise) = b switch
        {
            Buff.Might => (RageTint, 3f, 16f, 0.9f, 0.035f, 1.6f),
            Buff.Haste => (WindTint, 2.5f, 20f, 0.45f, 0.022f, 3.2f),
            Buff.Guard => (SteelTint, 1f, 9f, 1.4f, 0.05f, 0.6f),
            Buff.Bless => (LightTint, 3f, 9f, 1.5f, 0.03f, 0.7f),
            _ => (KiTint, 3f, 18f, 0.5f, 0.028f, 2.4f),
        };
        var ps = Particles("Aura " + b, who, c, glow, cube, true);
        ps.transform.localPosition = new Vector3(0, y, 0);
        var main = ps.main;
        main.startLifetime = life;
        main.startSize = size;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = AuraRadius;
        shape.radiusThickness = 0;
        shape.rotation = new Vector3(90, 0, 0);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.y = new ParticleSystem.MinMaxCurve(rise);
        return ps;
    }
}
