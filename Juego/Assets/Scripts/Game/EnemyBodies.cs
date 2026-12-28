using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// How an enemy looks and moves, built from code. Its modifiers must read at a glance: the element tints it, makes its eyes glow
// and wraps it in particles; armour adds plates; brutes are bigger, agile ones smaller and leaner; cowards carry a horn.
// The root stays on the floor at the enemy's position; each body turns itself to face where it is told.
public abstract class EnemyBody : MonoBehaviour
{
    public float Radius { get; protected set; }
    public float Height { get; protected set; }
    public Transform WeaponPoint { get; protected set; } // where the glint shows before a blow
    protected EnemySpec Spec;
    Light glow;

    public static EnemyBody Create(Transform parent, EnemySpec spec)
    {
        var go = new GameObject("Cuerpo");
        go.transform.SetParent(parent, false);
        EnemyBody b = spec.Species switch
        {
            Species.Slime => go.AddComponent<SlimeBody>(),
            Species.Wolf => go.AddComponent<WolfBody>(),
            Species.Deer => go.AddComponent<DeerBody>(),
            Species.Boar => go.AddComponent<BoarBody>(),
            Species.Rabbit => go.AddComponent<RabbitBody>(),
            Species.WildSheep => go.AddComponent<WildSheepBody>(),
            Species.Bear => go.AddComponent<BearBody>(),
            Species.Skeleton => go.AddComponent<SkeletonBody>(),
            Species.Zombie => go.AddComponent<ZombieBody>(),
            Species.Specter => go.AddComponent<SpecterBody>(),
            _ => go.AddComponent<GoblinBody>(),
        };
        b.Spec = spec;
        b.Build();
        CombatFx.Aura(go.transform, spec.Element, b.Radius * 1.1f, b.Height);
        return b;
    }

    protected abstract void Build();
    public abstract void Pose(ArenaEnemy e, EnemyState s, float t, float dt, Vector3 face);
    // A dash or dodge the game moves the body through (worldDir its travel, duration in seconds): bodies with clips play one.
    public virtual void Dash(Vector3 worldDir, float duration) { }
    // The attack that starts winding up now (windup seconds; after: its strike and recovery): a caster's gesture, or a body
    // with clips its captured take.
    public virtual void Cast(EnemyAttack attack, float windup, float after) { }
    public virtual void Sit() { }
    public virtual void Stand(bool fast) { }

    // The red glow of an unblockable blow being wound up (null: off).
    public void Glow(Color? c)
    {
        if (c == null) { if (glow) glow.enabled = false; return; }
        if (!glow)
        {
            glow = new GameObject("Brillo").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.up * Height * 0.7f;
            glow.type = LightType.Point;
            glow.range = 4;
            glow.intensity = 6;
            glow.shadows = LightShadows.None;
        }
        glow.color = c.Value;
        glow.enabled = true;
    }

    protected void Face(Vector3 face, float dt, float speed = 720)
    {
        var d = face - transform.position;
        d.y = 0;
        if (d.sqrMagnitude < 1e-4f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), speed * Mathf.Max(dt, 0.0001f));
        if (dt == 0) transform.rotation = Quaternion.LookRotation(d);
    }

    // A blow's recoil, purely visual: the body leans away along the push and springs back, over the knockback the enemy
    // already gets. Kept in world space (a heading change does not swing it round); read in the body's frame.
    const float RecoilOmega = 14;     // rad/s: the spring's stiffness, back upright in about 0.4 s
    const float RecoilDamping = 0.45f; // of critical: one small overshoot
    const float RecoilPeak = 0.57f;   // the peak lean a kick of velocity v gives at these settings, as a fraction of v / RecoilOmega
    const float MaxRecoil = 40;        // degrees
    Vector3 recoil, recoilVelocity;

    // away: the direction it is pushed; degrees: about how far it leans at the peak.
    public void Recoil(Vector3 away, float degrees)
    {
        away.y = 0;
        if (away.sqrMagnitude < 1e-6f) return;
        recoilVelocity += away.normalized * degrees * RecoilOmega / RecoilPeak;
    }

    // The lean now, as (pitch: positive tips forward, roll: positive tips to its left) in degrees, for a body facing face.
    protected Vector2 RecoilLean(float dt, Vector3 face)
    {
        if (dt > 0)
        {
            recoilVelocity += (-RecoilOmega * RecoilOmega * recoil - 2 * RecoilDamping * RecoilOmega * recoilVelocity) * dt;
            recoil = Vector3.ClampMagnitude(recoil + recoilVelocity * dt, MaxRecoil);
        }
        var forward = face - transform.position;
        forward.y = 0;
        forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : transform.forward;
        return new Vector2(Vector3.Dot(recoil, forward), -Vector3.Dot(recoil, Vector3.Cross(Vector3.up, forward)));
    }

    protected static float Ease(float t) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t));

    // Knocked down (EnemyState.Down, t through the get-up time): 0 standing .. 1 lying. It drops at once and rises over the end.
    const float DownDropShare = 0.1f, GetUpShare = 0.35f;
    protected static float Downed(EnemyState s, float t) =>
        s != EnemyState.Down ? 0 : Mathf.Min(Ease(t / DownDropShare), 1 - Ease((t - (1 - GetUpShare)) / GetUpShare));

    // Out of breath, how an enemy shows its vigor without a bar: 0..1 (ArenaEnemy.Tiredness) while it moves about, and a quick
    // heave of breath, -1..1, to scale the panting by.
    protected const float PantRate = 9; // rad/s, about a breath and a half a second
    protected static float Tired(ArenaEnemy e, EnemyState s) => e != null && s == EnemyState.Engage ? e.Tiredness : 0;
    protected float Pant => Mathf.Sin(Time.time * PantRate + Spec.Seed % 7);

    protected static Transform Node(string name, Transform parent, Vector3 at)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        return t;
    }

    private protected static Transform Part(FurnitureKit k, string name, Transform parent)
    {
        var go = k.Build(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    // A tint toward the element's colour (a slime is its element; fur and skin take part of it).
    protected static Color Tinted(Color c, Element e, float amount) => e == Element.None ? c : Color.Lerp(c, CombatFx.ElementColor(e), amount);
}

// A squashy blob of gel with a dark core seen through it and two eyes. Its colour and what grows on it say its element:
// flames, ice shards, sparks or a sprout. Armour: metal plates on its back; brutish: bigger, darker, with spikes.
public sealed class SlimeBody : EnemyBody
{
    Transform blob, core;
    float size, phase;
    Vector3 last, shape = Vector3.one;

    protected override void Build()
    {
        Init();
        size = Spec.Size;
        var e = Spec.Element;
        var gel = e switch
        {
            Element.Fire => new Color(1f, 0.42f, 0.14f), Element.Ice => new Color(0.62f, 0.86f, 1f), Element.Lightning => new Color(1f, 0.88f, 0.25f),
            Element.Nature => new Color(0.36f, 0.62f, 0.16f), _ => new Color(0.3f, 0.82f, 0.62f),
        };
        if (Spec.Has(EnemyTrait.Brutish)) gel *= 0.7f;
        Radius = 0.45f * size;
        Height = 0.56f * size;
        if (Spec.Has(EnemyTrait.Agile)) shape = new Vector3(0.85f, 1.18f, 0.85f);

        blob = Node("Gel", transform, Vector3.zero);
        var k = new FurnitureKit(Spec.Seed, null);
        var clear = new Finish(CombatFx.Transparent(new Color(gel.r, gel.g, gel.b, 0.62f), e == Element.None ? Color.black : gel * 0.35f), 1);
        k.Shape(clear, k.Temp(Lathe(new[] { new Vector2(0, 0), new Vector2(0.4f, 0.015f), new Vector2(0.46f, 0.1f), new Vector2(0.44f, 0.24f),
            new Vector2(0.36f, 0.38f), new Vector2(0.24f, 0.49f), new Vector2(0.1f, 0.55f), new Vector2(0, 0.56f) }, 22)), Vector3.zero);
        // Eyes on the front, with a bright catchlight.
        var black = Furniture.Plain(new Color(0.04f, 0.04f, 0.05f), 0, 0.9f);
        var white = Furniture.Glow(Color.white, 1.2f);
        for (int s = -1; s <= 1; s += 2)
        {
            k.Ball(black, new Vector3(s * 0.11f, 0.33f, 0.355f), new Vector3(0.075f, 0.1f, 0.05f));
            k.Ball(white, new Vector3(s * 0.11f + 0.015f, 0.355f, 0.378f), new Vector3(0.022f, 0.022f, 0.012f));
        }
        Features(k, e);
        if (Spec.Armoured) Plates(k);
        if (Spec.Has(EnemyTrait.Brutish))
            for (int i = 0; i < 4; i++)
                k.Shape(Furniture.Plain(new Color(0.15f, 0.13f, 0.12f), 0, 0.5f), k.Temp(Lathe(new[] { new Vector2(0.045f, 0), new Vector2(0, 0.14f) }, 6)),
                    new Vector3((i - 1.5f) * 0.11f, 0.5f - Mathf.Abs(i - 1.5f) * 0.05f, -0.12f), new Vector3(-30, 0, (i - 1.5f) * -20));
        Part(k, "Slime", blob);

        // The core: a darker heart inside the gel.
        core = Node("Nucleo", blob, new Vector3(0, 0.17f, -0.1f));
        var c = new FurnitureKit(0, null);
        c.Ball(e == Element.None ? Furniture.Plain(gel * 0.35f, 0, 0.6f) : Furniture.Glow(gel, 1.6f), Vector3.zero, Vector3.one * 0.16f);
        Part(c, "Nucleo", core);
        WeaponPoint = Node("Punta", transform, new Vector3(0, 0.5f * size, 0.2f * size));
        last = transform.position;
    }

    void Features(FurnitureKit k, Element e)
    {
        var c = CombatFx.ElementColor(e);
        switch (e)
        {
            case Element.Fire: // three flames on top
                for (int i = 0; i < 3; i++)
                    k.Shape(Furniture.Glow(i == 1 ? new Color(1f, 0.85f, 0.3f) : c, 2.2f), k.Temp(Lathe(new[] { new Vector2(0.07f, 0), new Vector2(0.05f, 0.08f), new Vector2(0, 0.2f) }, 7)),
                        new Vector3((i - 1) * 0.12f, 0.5f - Mathf.Abs(i - 1) * 0.06f, -0.03f), new Vector3(0, 0, (i - 1) * -22), i == 1 ? 1.2f : 0.85f);
                break;
            case Element.Ice: // shards of ice standing out of the back
                for (int i = 0; i < 4; i++)
                    k.Shape(Furniture.Glow(new Color(0.85f, 0.95f, 1f), 0.8f), k.Temp(Lathe(new[] { new Vector2(0.045f, 0), new Vector2(0.045f, 0.12f), new Vector2(0, 0.22f) }, 5, true)),
                        new Vector3((i - 1.5f) * 0.12f, 0.44f, -0.12f + (i % 2) * 0.08f), new Vector3(-20 + (i % 2) * 15, i * 40, (i - 1.5f) * -25));
                break;
            case Element.Lightning: // a zigzag bolt over its head
                var bolt = Furniture.Glow(c, 3f);
                k.Beam(bolt, new Vector3(-0.08f, 0.56f, 0), new Vector3(0.04f, 0.66f, 0), 0.03f, 0.03f);
                k.Beam(bolt, new Vector3(0.04f, 0.66f, 0), new Vector3(-0.03f, 0.72f, 0), 0.03f, 0.03f);
                k.Beam(bolt, new Vector3(-0.03f, 0.72f, 0), new Vector3(0.09f, 0.84f, 0), 0.03f, 0.03f);
                break;
            case Element.Nature: // a sprout with two leaves
                var leaf = Furniture.Plain(new Color(0.3f, 0.65f, 0.15f), 0, 0.4f);
                k.Rod(Furniture.Plain(new Color(0.35f, 0.5f, 0.15f)), new Vector3(0, 0.54f, 0), new Vector3(0.02f, 0.7f, 0), 0.012f);
                k.Ball(leaf, new Vector3(-0.06f, 0.71f, 0), new Vector3(0.12f, 0.025f, 0.06f));
                k.Ball(leaf, new Vector3(0.08f, 0.69f, 0), new Vector3(0.12f, 0.025f, 0.06f));
                break;
        }
    }

    static void Plates(FurnitureKit k)
    {
        var metal = WeaponModel.ArmourMetal(new Color(0.38f, 0.38f, 0.42f));
        var rivet = WeaponModel.ArmourMetal(new Color(0.7f, 0.7f, 0.72f));
        k.Box(metal, new Vector3(0, 0.5f, -0.06f), new Vector3(0.36f, 0.035f, 0.26f), new Vector3(-12, 0, 0));
        k.Box(metal, new Vector3(0, 0.38f, -0.3f), new Vector3(0.5f, 0.035f, 0.2f), new Vector3(-50, 0, 0));
        for (int s = -1; s <= 1; s += 2)
        {
            k.Box(metal, new Vector3(s * 0.32f, 0.3f, -0.05f), new Vector3(0.035f, 0.2f, 0.3f), new Vector3(0, 0, s * 35));
            k.Ball(rivet, new Vector3(s * 0.12f, 0.525f, 0.03f), Vector3.one * 0.03f);
        }
    }

    public override void Pose(ArenaEnemy e, EnemyState s, float t, float dt, Vector3 face)
    {
        Face(face, dt, s == EnemyState.Windup ? 300 : 600);
        var step = transform.position - last;
        last = transform.position;
        step.y = 0;
        phase += step.magnitude / (0.55f * size) * Mathf.PI;
        float time = Time.time * 6 + Spec.Seed % 100;
        float sy = 1 + 0.05f * Mathf.Sin(time), sxz = 1 - 0.025f * Mathf.Sin(time), lift = 0;
        bool hop = e != null && e.Attack != null && e.Attack.Id == "hop";
        switch (s)
        {
            case EnemyState.Engage:
            case EnemyState.Spawning:
            case EnemyState.Flee:
                lift = Mathf.Abs(Mathf.Sin(phase)) * 0.2f * size;
                sy += 0.12f * Mathf.Sin(phase * 2);
                sxz -= 0.06f * Mathf.Sin(phase * 2);
                break;
            case EnemyState.Windup: // squats, trembling
                sy = 1 - 0.38f * Ease(t) + 0.02f * Mathf.Sin(Time.time * 60);
                sxz = 1 + 0.2f * Ease(t);
                break;
            case EnemyState.Strike:
                if (hop) lift = Mathf.Sin(Mathf.PI * t) * 1.1f * size;
                sy = t < 0.85f ? 1.25f : 0.6f;
                sxz = t < 0.85f ? 0.86f : 1.3f;
                break;
            case EnemyState.Recover:
                sy = 1 - 0.3f * (1 - t) * Mathf.Cos(t * 12);
                sxz = 1 + 0.15f * (1 - t) * Mathf.Cos(t * 12);
                break;
            case EnemyState.Flinch:
                sy = 1 - 0.22f * Mathf.Sin(t * Mathf.PI * 3) * (1 - t);
                sxz = 1 + 0.12f * Mathf.Sin(t * Mathf.PI * 3) * (1 - t);
                break;
            case EnemyState.Stagger:
            case EnemyState.Airborne:
                sy = 0.72f + 0.12f * Mathf.Sin(t * 30) * (1 - t);
                sxz = 1.18f;
                break;
            case EnemyState.Down: // splattered flat, then gathers itself
                sy = Mathf.Lerp(1, 0.45f, Downed(s, t));
                sxz = Mathf.Lerp(1, 1.35f, Downed(s, t));
                break;
            case EnemyState.Dodge:
                lift = Mathf.Sin(Mathf.PI * t) * 0.35f * size;
                break;
            case EnemyState.Dead: // melts into a puddle
                sy = Mathf.Max(0.04f, 1 - Ease(t * 3));
                sxz = 1 + 0.7f * Ease(t * 3);
                break;
        }
        // Tired: it sags flat, hops lower and heaves.
        float tired = Tired(e, s);
        sy *= 1 - tired * (0.2f - 0.05f * Pant);
        sxz *= 1 + 0.12f * tired;
        lift *= 1 - 0.6f * tired;
        var lean = RecoilLean(dt, face);
        blob.localPosition = Vector3.up * lift;
        blob.localRotation = Quaternion.Euler(lean.x, 0, lean.y);
        blob.localScale = Vector3.Scale(new Vector3(sxz, sy, sxz), shape) * size;
        core.localPosition = new Vector3(0, 0.17f + 0.02f * Mathf.Sin(time * 0.7f), -0.1f + 0.02f * Mathf.Cos(time * 0.5f));
    }
}

// A wolf from primitives: a body, a head with a jaw that opens, a bushy tail and four legs on hips and shoulders.
// A trot cycle from the distance it covers; it crouches before a lunge and stretches out in the leap.
public sealed class WolfBody : EnemyBody
{
    Transform torso, head, jaw, tail;
    readonly Transform[] legs = new Transform[4]; // front right, front left, hind right, hind left
    readonly Transform[] ears = new Transform[2];
    float size, phase, eatBlend;
    Vector3 last;
    static readonly Color[] Furs = { new Color(0.46f, 0.45f, 0.43f), new Color(0.43f, 0.33f, 0.23f), new Color(0.24f, 0.23f, 0.23f), new Color(0.66f, 0.64f, 0.6f) };

    // An elite wolf is a dire wolf (lobo terrible, author 2026-12-02): bigger and heavier, a broad head, a thick mane, pale
    // fur like the ones brought back, long fangs, old scars and amber eyes that glow, and (swift: the only elite a wolf can
    // be, EnemyGenerator.Elite) torn red cloth tied at the chest.
    const float DireBody = 1.06f;        // on top of EliteTuning.SizeFactor
    const float DireHead = 1.15f;
    const float DireLimb = 1.3f;         // leg thickness
    const float DireFang = 1.6f;
    const float DireEyeGlow = 2.2f;      // emission strength (a common wolf's eyes: 1.5); higher blooms to white
    static readonly Color DireFur = new Color(0.80f, 0.78f, 0.73f);
    static readonly Color DireEye = new Color(1f, 0.45f, 0.05f);
    static readonly Color DireScar = new Color(0.33f, 0.24f, 0.22f);
    static readonly Color DireRag = new Color(0.52f, 0.07f, 0.05f);

    protected override void Build()
    {
        Init();
        size = Spec.Size;
        var r = new System.Random(Spec.Seed);
        var e = Spec.Element;
        var baseFur = Furs[r.Next(Furs.Length)];
        bool dire = Spec.Elite != EliteKind.None;
        var furColor = e switch
        {
            Element.Fire => new Color(0.62f, 0.26f, 0.12f), Element.Ice => new Color(0.86f, 0.9f, 0.95f), Element.Lightning => new Color(0.58f, 0.55f, 0.42f),
            Element.Nature => new Color(0.34f, 0.38f, 0.22f), _ => dire ? DireFur : baseFur,
        };
        if (Spec.Has(EnemyTrait.Brutish)) furColor *= 0.75f;
        var fur = Furniture.Tinted(furColor, Furniture.Weave, 0.25f, 0.05f);
        var pale = Furniture.Tinted(Color.Lerp(furColor, new Color(0.9f, 0.86f, 0.78f), 0.5f), Furniture.Weave, 0.25f, 0.05f);
        var dark = Furniture.Tinted(furColor * 0.45f, Furniture.Weave, 0.25f, 0.05f);
        var eye = e != Element.None ? Furniture.Glow(CombatFx.ElementColor(e), 3f)
            : dire ? Furniture.Glow(DireEye, DireEyeGlow) : Furniture.Glow(new Color(1f, 0.7f, 0.2f), 1.5f);
        var mark = e == Element.None ? (Finish?)null : Furniture.Glow(CombatFx.ElementColor(e), 2f);
        float slim = Spec.Has(EnemyTrait.Agile) ? 0.82f : Spec.Has(EnemyTrait.Brutish) ? 1.12f : 1;
        Radius = 0.5f * size;
        Height = 0.85f * size;

        var root = Node("Lobo", transform, Vector3.zero);
        root.localScale = Vector3.one * size * (dire ? DireBody : 1f);
        torso = Node("Tronco", root, new Vector3(0, 0.62f, 0));
        var k = new FurnitureKit(Spec.Seed, null);
        k.Ball(fur, new Vector3(0, 0, -0.02f), new Vector3(0.38f * slim, 0.4f, 1.0f));
        k.Ball(fur, new Vector3(0, 0.03f, 0.3f), new Vector3(0.43f * slim, 0.5f, 0.52f));
        k.Ball(fur, new Vector3(0, 0.12f, 0.46f), new Vector3(0.24f * slim, 0.3f, 0.3f)); // neck
        k.Ball(fur, new Vector3(0, 0.02f, -0.32f), new Vector3(0.36f * slim, 0.38f, 0.44f));
        k.Ball(pale, new Vector3(0, -0.09f, 0.12f), new Vector3(0.24f * slim, 0.2f, 0.7f));
        if (Spec.Has(EnemyTrait.Brutish)) k.Ball(dark, new Vector3(0, 0.12f, 0.3f), new Vector3(0.46f, 0.36f, 0.42f)); // a heavy mane
        if (dire) DireTorso(k, furColor, slim);
        if (mark is Finish m)
            for (int i = 0; i < 3; i++) k.Box(m, new Vector3(0, 0.165f, 0.12f - i * 0.17f), new Vector3(0.22f * slim, 0.02f, 0.045f), new Vector3(0, 0, 0));
        if (e == Element.Ice)
            for (int i = 0; i < 4; i++)
                k.Shape(Furniture.Glow(new Color(0.85f, 0.95f, 1f), 0.6f), k.Temp(Lathe(new[] { new Vector2(0.03f, 0), new Vector2(0, 0.12f) }, 5, true)),
                    new Vector3(0, 0.15f, 0.3f - i * 0.13f), new Vector3(-25, 0, 0));
        Part(k, "Tronco", torso);

        head = Node("Cabeza", torso, new Vector3(0, 0.2f, 0.56f));
        var h = new FurnitureKit(Spec.Seed + 1, null);
        h.Ball(fur, new Vector3(0, 0.04f, 0.04f), new Vector3(0.24f, 0.22f, 0.27f));
        h.Ball(pale, new Vector3(0, -0.02f, 0.2f), new Vector3(0.13f, 0.1f, 0.25f));
        h.Ball(Furniture.Plain(new Color(0.05f, 0.05f, 0.05f), 0, 0.8f), new Vector3(0, 0.015f, 0.33f), new Vector3(0.05f, 0.04f, 0.04f));
        for (int s = -1; s <= 1; s += 2) h.Ball(eye, new Vector3(s * 0.065f, 0.075f, 0.14f), new Vector3(0.035f, 0.025f, 0.02f));
        if (dire) DireHeadParts(h);
        Part(h, "Cabeza", head);
        if (dire) head.localScale = Vector3.one * DireHead;
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? 1 : -1;
            ears[i] = Node("Oreja", head, new Vector3(s * 0.07f, 0.14f, 0.0f));
            var ek = new FurnitureKit(0, null);
            ek.Shape(fur, ek.Temp(Lathe(new[] { new Vector2(0.04f, 0), new Vector2(0, 0.1f) }, 6)), Vector3.zero, Vector3.zero);
            Part(ek, "Oreja", ears[i]).localScale = new Vector3(1, 1, 0.5f);
        }
        jaw = Node("Mandibula", head, new Vector3(0, -0.04f, 0.1f));
        var j = new FurnitureKit(0, null);
        j.Box(pale, new Vector3(0, -0.02f, 0.11f), new Vector3(0.085f, 0.035f, 0.2f));
        float fang = dire ? DireFang : 1f;
        for (int s = -1; s <= 1; s += 2) j.Box(Furniture.Plain(new Color(0.95f, 0.93f, 0.85f)), new Vector3(s * 0.03f, 0.005f * fang, 0.19f), new Vector3(0.012f, 0.03f, 0.012f) * fang);
        Part(j, "Mandibula", jaw);
        WeaponPoint = Node("Fauces", head, new Vector3(0, 0, 0.32f));

        tail = Node("Cola", torso, new Vector3(0, 0.08f, -0.48f));
        var tk = new FurnitureKit(0, null);
        tk.Shape(fur, tk.Temp(Tube(new List<Vector3> { Vector3.zero, new Vector3(0, -0.04f, -0.14f), new Vector3(0, -0.16f, -0.28f), new Vector3(0, -0.3f, -0.34f) },
            new[] { 0.045f, 0.06f, 0.055f, 0.02f }, 8)), Vector3.zero);
        Part(tk, "Cola", tail);

        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float s = i % 2 == 0 ? 1 : -1;
            legs[i] = Node("Pata", torso, new Vector3(s * 0.12f * slim, -0.05f, front ? 0.32f : -0.34f));
            var lk = new FurnitureKit(0, null);
            var knee = front ? new Vector3(0, -0.3f, 0.02f) : new Vector3(0, -0.28f, -0.07f);
            lk.Ball(fur, new Vector3(0, -0.06f, 0), new Vector3(0.15f, 0.22f, 0.17f)); // haunch or shoulder
            float limb = dire ? DireLimb : 1f;
            lk.Rod(fur, Vector3.zero, knee, 0.07f * limb);
            lk.Rod(fur, knee, new Vector3(0, -0.54f, 0), 0.045f * limb);
            lk.Ball(dark, new Vector3(0, -0.55f, 0.03f), new Vector3(0.09f, 0.06f, 0.12f) * limb);
            Part(lk, "Pata", legs[i]);
        }
        if (Spec.Has(EnemyTrait.Cowardly))
        {
            tail.localRotation = Quaternion.Euler(35, 0, 0);
            for (int i = 0; i < 2; i++) ears[i].localRotation = Quaternion.Euler(-70, 0, 0);
        }
        last = transform.position;
    }

    // The dire wolf's ruff, claw scars on the flank and, when swift, its red rags.
    void DireTorso(FurnitureKit k, Color furColor, float slim)
    {
        var ruff = Furniture.Tinted(furColor * 0.88f, Furniture.Weave, 0.25f, 0.05f);
        k.Ball(ruff, new Vector3(0, 0.12f, 0.4f), new Vector3(0.48f * slim, 0.42f, 0.42f));
        k.Ball(ruff, new Vector3(0, -0.06f, 0.46f), new Vector3(0.3f * slim, 0.3f, 0.26f)); // chest fur
        var scar = Furniture.Plain(DireScar, 0, 0.2f);
        for (int i = 0; i < 3; i++) // three claw marks across the right flank
            k.Box(scar, new Vector3(0.186f * slim, 0.02f + i * 0.045f, -0.08f + i * 0.02f), new Vector3(0.008f, 0.012f, 0.16f), new Vector3(-28, 0, 0));
        if (Spec.Elite == EliteKind.Swift)
        {
            var rag = Furniture.Tinted(DireRag, Furniture.Weave, 0.4f, 0.05f);
            // A cloth tied across the chest (its ends lost in the ruff) with torn ends hanging from the knot.
            // The band follows the ruff's curve (points on its surface at this height) so it neither floats nor sinks.
            float[] bx = { -0.15f, -0.08f, 0f, 0.08f, 0.15f }, bz = { 0.545f, 0.585f, 0.598f, 0.585f, 0.545f };
            for (int i = 0; i + 1 < bx.Length; i++)
                k.Beam(rag, new Vector3(bx[i] * slim, 0.03f, bz[i]), new Vector3(bx[i + 1] * slim, 0.03f, bz[i + 1]), 0.06f, 0.02f);
            k.Ball(rag, new Vector3(0.02f, 0.02f, 0.605f), new Vector3(0.07f, 0.06f, 0.04f));
            float[] lengths = { 0.18f, 0.26f, 0.14f };
            for (int i = 0; i < 3; i++)
            {
                var top = new Vector3(0.02f + (i - 1) * 0.035f, 0f, 0.6f);
                k.Beam(rag, top, top + new Vector3((i - 1) * 0.02f, -lengths[i], 0.03f), 0.04f, 0.008f);
            }
        }
    }

    // Upper fangs over the lip (a scar on the round muzzle stood out like a stick).
    void DireHeadParts(FurnitureKit h)
    {
        var tooth = Furniture.Plain(new Color(0.95f, 0.93f, 0.85f));
        for (int s = -1; s <= 1; s += 2) h.Box(tooth, new Vector3(s * 0.035f, -0.065f, 0.27f), new Vector3(0.014f, 0.05f, 0.014f));
    }

    public override void Pose(ArenaEnemy e, EnemyState s, float t, float dt, Vector3 face)
    {
        Face(face, dt, s == EnemyState.Windup ? 260 : 540);
        var step = transform.position - last;
        last = transform.position;
        step.y = 0;
        float speed = dt > 0 ? step.magnitude / dt : 0;
        phase += step.magnitude / (0.75f * size) * Mathf.PI;
        float swing = Mathf.Sin(phase) * Mathf.Clamp01(speed / 2) * 38;
        float time = Time.time;
        float lift = Mathf.Abs(Mathf.Sin(phase)) * 0.03f * Mathf.Clamp01(speed / 2), pitch = 0, roll = 0, headPitch = 0, open = 0, crouch = 0;
        float front = swing, hind = -swing, tailWag = Mathf.Sin(time * 7) * 20 * (1 - Mathf.Clamp01(speed / 2));
        bool coward = Spec.Has(EnemyTrait.Cowardly);
        string id = e != null && e.Attack != null ? e.Attack.Id : null;
        switch (s)
        {
            case EnemyState.Windup:
                crouch = 0.12f * Ease(t);
                pitch = 8 * Ease(t);
                headPitch = 12 * Ease(t);
                open = 10 * t;
                front = -15 * Ease(t);
                hind = 25 * Ease(t);
                tailWag = 0;
                break;
            case EnemyState.Strike:
                if (id == "lunge")
                {
                    lift = Mathf.Sin(Mathf.PI * t) * 0.38f;
                    pitch = Mathf.Lerp(-18, 10, t);
                    front = -65;
                    hind = 55;
                }
                else headPitch = -8;
                open = 40;
                break;
            case EnemyState.Recover:
                open = 40 * (1 - t);
                break;
            case EnemyState.Flinch:
                headPitch = -20 * Mathf.Sin(Mathf.PI * t);
                break;
            case EnemyState.Stagger:
                roll = 12 * Mathf.Sin(t * 25) * (1 - t);
                headPitch = 15;
                crouch = 0.06f;
                break;
            case EnemyState.Airborne: // legs splayed, rolling over
                roll = 50 * t;
                front = -40;
                hind = 40;
                break;
            case EnemyState.Down: // on its side, as when it dies, then up
                roll = 90 * Downed(s, t);
                crouch = 0.3f * Downed(s, t);
                front = hind = 30 * Downed(s, t);
                break;
            case EnemyState.Dodge:
                lift = Mathf.Sin(Mathf.PI * t) * 0.22f;
                roll = 15 * Mathf.Sin(Mathf.PI * t);
                break;
            case EnemyState.Dead:
                roll = 90 * Ease(t * 3);
                crouch = 0.3f * Ease(t * 3);
                front = hind = 30;
                break;
        }
        // Tired: head and tail down, a low stance, the jaw hanging open and panting.
        float tired = Tired(e, s);
        headPitch += 22 * tired;
        open += tired * (16 + 8 * Pant);
        crouch += 0.05f * tired;
        // Sleeping wolf (passive attitude): lies curled low on the ground with head resting on paws.
        bool sleeping = e != null && e.Dormant && e.CurrentAwareness == Awareness.Calm && e.DormantAttitude == PassiveAttitudeKind.Sleep && s == EnemyState.Engage;
        // Eating a carcass (hunter wolves or passive Eat): head lowered onto the ground, same feel as grazing prey.
        bool eating = !sleeping && e != null && e.IsGrazingHeadDown && s == EnemyState.Engage;
        float blendStep = dt > 0f ? Mathf.Clamp01(dt * 4.5f) : 1f;
        eatBlend = Mathf.MoveTowards(eatBlend, eating ? 1f : 0f, blendStep);
        headPitch += WildlifeGameTuning.HunterEatHeadPitch * eatBlend;
        pitch += WildlifeGameTuning.HunterEatTorsoPitch * eatBlend;
        if (sleeping)
        {
            crouch = Mathf.Max(crouch, 0.34f);
            headPitch = 28f + Mathf.Sin(Time.time * 1.4f) * 2.5f;
            front = 65f;
            hind = -55f;
        }
        torso.localPosition = new Vector3(0, 0.62f + lift / size - crouch, 0);
        var lean = RecoilLean(dt, face);
        torso.localRotation = Quaternion.Euler(pitch + lean.x + Mathf.Sin(phase * 2) * 2, 0, roll + lean.y);
        head.localRotation = Quaternion.Euler(headPitch + Mathf.Sin(phase * 2) * 3, 0, 0);
        jaw.localRotation = Quaternion.Euler(open, 0, 0);
        tail.localRotation = Quaternion.Euler((coward ? 35 : -10 + Mathf.Sin(phase) * 8) + 30 * tired, tailWag, 0);
        // A trot: the diagonal pairs move together.
        legs[0].localRotation = Quaternion.Euler(-front, 0, 0);
        legs[1].localRotation = Quaternion.Euler(s == EnemyState.Engage || s == EnemyState.Flee ? front : -front, 0, 0);
        legs[2].localRotation = Quaternion.Euler(s == EnemyState.Engage || s == EnemyState.Flee ? -hind : hind, 0, 0);
        legs[3].localRotation = Quaternion.Euler(hind, 0, 0);
        // Crouching folds the legs so the paws stay on the floor.
        if (crouch > 0)
            for (int i = 0; i < 4; i++) legs[i].localScale = new Vector3(1, Mathf.Max(0.6f, 1 - crouch / 0.57f), 1);
        else
            for (int i = 0; i < 4; i++) legs[i].localScale = Vector3.one;
    }
}

// A bear (author, 2026-12-07): a heavy brown quadruped, broad and low, with a shoulder hump, a round head with round ears
// and no tail to speak of. The chest hangs from a pivot over the hind hips, so it can rear up on its hind legs: that is
// the wind-up of its heavy slam, the warning to dodge. Asleep (dormant, in its den) it lies down with its head on its paws.
public sealed class BearBody : EnemyBody
{
    Transform root, hips, head, jaw;
    readonly Transform[] front = new Transform[2], hind = new Transform[2]; // right, left
    float size, phase, sleep;
    Vector3 last;
    static readonly Color[] Furs = { new Color(0.36f, 0.24f, 0.14f), new Color(0.25f, 0.17f, 0.11f), new Color(0.47f, 0.31f, 0.17f), new Color(0.13f, 0.11f, 0.10f) };
    static readonly Color MuzzleTan = new Color(0.62f, 0.49f, 0.33f);
    const float HipsY = 0.78f, HindY = 0.7f;  // the chest's pivot and the hind legs' tops, over the floor
    const float RearPitch = -55;              // degrees the chest tips up when it rears
    const float LieDrop = 0.42f;              // how far the body sinks lying down
    const float RearPaws = 70;                // degrees the front legs swing up and forward when it rears
    const float SideLift = 0.36f;             // half the barrel's width: its centre's height when it lies on its side

    protected override void Build()
    {
        Init();
        size = Spec.Size;
        var r = new System.Random(Spec.Seed);
        var furColor = Tinted(Furs[r.Next(Furs.Length)], Spec.Element, 0.35f);
        var fur = Furniture.Tinted(furColor, Furniture.Weave, 0.25f, 0.05f);
        var dark = Furniture.Tinted(furColor * 0.6f, Furniture.Weave, 0.25f, 0.05f);
        var muzzle = Furniture.Tinted(Color.Lerp(furColor, MuzzleTan, 0.6f), Furniture.Weave, 0.25f, 0.05f);
        var black = Furniture.Plain(new Color(0.04f, 0.035f, 0.03f), 0, 0.8f);
        var claw = Furniture.Plain(new Color(0.18f, 0.16f, 0.13f), 0, 0.5f);
        Radius = 0.8f * size;
        Height = 1.3f * size;

        root = Node("Oso", transform, Vector3.zero);
        root.localScale = Vector3.one * size;
        hips = Node("Cadera", root, new Vector3(0, HipsY, -0.5f));
        var k = new FurnitureKit(Spec.Seed, null);
        k.Ball(fur, new Vector3(0, 0, 0.1f), new Vector3(0.62f, 0.66f, 0.8f));      // rump
        k.Ball(fur, new Vector3(0, 0.05f, 0.55f), new Vector3(0.7f, 0.72f, 0.85f)); // barrel
        k.Ball(fur, new Vector3(0, 0.03f, 0.3f), new Vector3(0.68f, 0.7f, 0.6f));   // fills the waist between rump and barrel
        k.Ball(fur, new Vector3(0, 0.1f, 0.78f), new Vector3(0.66f, 0.7f, 0.5f));   // and between barrel and hump
        k.Ball(fur, new Vector3(0, 0.18f, 0.88f), new Vector3(0.62f, 0.66f, 0.6f)); // shoulder hump
        k.Ball(fur, new Vector3(0, -0.1f, 0.98f), new Vector3(0.5f, 0.5f, 0.45f));  // chest
        k.Ball(fur, new Vector3(0, 0.08f, 1.18f), new Vector3(0.36f, 0.38f, 0.36f)); // neck
        k.Ball(dark, new Vector3(0, 0.06f, -0.3f), new Vector3(0.1f, 0.1f, 0.08f));  // the stub of a tail
        Part(k, "Tronco", hips);

        head = Node("Cabeza", hips, new Vector3(0, 0.06f, 1.34f));
        var h = new FurnitureKit(Spec.Seed + 1, null);
        h.Ball(fur, new Vector3(0, 0.02f, 0), new Vector3(0.36f, 0.32f, 0.34f));
        h.Ball(muzzle, new Vector3(0, -0.04f, 0.19f), new Vector3(0.18f, 0.15f, 0.22f));
        h.Ball(black, new Vector3(0, -0.01f, 0.3f), new Vector3(0.075f, 0.055f, 0.045f));
        for (int s = -1; s <= 1; s += 2)
        {
            h.Ball(black, new Vector3(s * 0.085f, 0.07f, 0.13f), new Vector3(0.03f, 0.03f, 0.02f));
            h.Ball(fur, new Vector3(s * 0.13f, 0.15f, -0.02f), new Vector3(0.09f, 0.09f, 0.045f)); // round ears
            h.Ball(dark, new Vector3(s * 0.13f, 0.15f, 0.0f), new Vector3(0.05f, 0.05f, 0.02f));
        }
        Part(h, "Cabeza", head);
        jaw = Node("Mandibula", head, new Vector3(0, -0.08f, 0.1f));
        var j = new FurnitureKit(0, null);
        j.Ball(muzzle, new Vector3(0, -0.01f, 0.09f), new Vector3(0.13f, 0.06f, 0.19f));
        for (int s = -1; s <= 1; s += 2) j.Box(Furniture.Plain(new Color(0.95f, 0.93f, 0.85f)), new Vector3(s * 0.04f, 0.012f, 0.16f), new Vector3(0.014f, 0.035f, 0.014f));
        Part(j, "Mandibula", jaw);
        WeaponPoint = Node("Garras", head, new Vector3(0, -0.2f, 0.25f));

        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? 1 : -1;
            front[i] = Node("Pata delantera", hips, new Vector3(s * 0.21f, -0.12f, 0.95f));
            Leg(front[i], fur, dark, claw, 0.66f, 0.12f, 0.02f, new Vector3(0.24f, 0.32f, 0.28f));
            hind[i] = Node("Pata trasera", root, new Vector3(s * 0.21f, HindY, -0.45f));
            Leg(hind[i], fur, dark, claw, HindY, 0.13f, -0.06f, new Vector3(0.3f, 0.4f, 0.36f));
        }
        last = transform.position;
    }

    // A thick leg from its top down to a broad paw with claws; knee: how far the joint sits forward (+) or back (-).
    static void Leg(Transform at, Finish fur, Finish dark, Finish claw, float length, float thick, float knee, Vector3 top)
    {
        var lk = new FurnitureKit(0, null);
        var mid = new Vector3(0, -length * 0.5f, knee);
        lk.Ball(fur, new Vector3(0, -0.06f, 0), top);
        lk.Rod(fur, Vector3.zero, mid, thick);
        lk.Rod(fur, mid, new Vector3(0, -length + 0.04f, 0), thick * 0.85f);
        lk.Ball(dark, new Vector3(0, -length + 0.04f, 0.05f), new Vector3(0.17f, 0.08f, 0.21f));
        for (int c = -1; c <= 1; c++)
            lk.Box(claw, new Vector3(c * 0.045f, -length + 0.03f, 0.16f), new Vector3(0.014f, 0.018f, 0.06f));
        Part(lk, "Pata", at);
    }

    public override void Pose(ArenaEnemy e, EnemyState s, float t, float dt, Vector3 face)
    {
        bool asleep = e != null && e.Dormant && s != EnemyState.Dead;
        if (!asleep) Face(face, dt, s == EnemyState.Windup ? 160 : 360);
        var step = transform.position - last;
        last = transform.position;
        step.y = 0;
        float speed = dt > 0 ? step.magnitude / dt : 0;
        phase += step.magnitude / (1.1f * size) * Mathf.PI;
        float swing = Mathf.Sin(phase) * Mathf.Clamp01(speed / 2) * 28;
        float pitch = 0, roll = 0, headPitch = 0, open = 0, crouch = 0, fore = swing, back = -swing;
        string id = e != null && e.Attack != null ? e.Attack.Id : null;
        bool slam = id == "rear_slam";
        switch (s)
        {
            case EnemyState.Windup:
                if (slam) // up on its hind legs, paws raised: the warning
                {
                    pitch = RearPitch * Ease(t);
                    headPitch = -RearPitch * 0.6f * Ease(t);
                    fore = RearPaws * Ease(t); // the front paws come up and forward, claws out
                    back = 0;
                }
                else
                {
                    crouch = 0.06f * Ease(t);
                    pitch = 6 * Ease(t);
                    fore = -20 * Ease(t);
                }
                open = 18 * t;
                break;
            case EnemyState.Strike:
                if (slam) // drops its whole weight onto the spot ahead
                {
                    pitch = Mathf.Lerp(RearPitch, 8, Ease(t * 3));
                    fore = Mathf.Lerp(RearPaws, 25, Ease(t * 3));
                    back = 0;
                }
                else
                {
                    fore = id == "swipe" ? -55 : -10; // the paw swings across, or the jaws lunge
                    headPitch = id == "maul" ? -12 : 0;
                }
                open = 38;
                break;
            case EnemyState.Recover:
                if (slam) pitch = 8 * (1 - t);
                open = 38 * (1 - t);
                break;
            case EnemyState.Flinch:
                headPitch = -18 * Mathf.Sin(Mathf.PI * t);
                break;
            case EnemyState.Stagger:
                roll = 8 * Mathf.Sin(t * 22) * (1 - t);
                headPitch = 12;
                crouch = 0.05f;
                break;
            case EnemyState.Airborne:
                roll = 35 * t;
                break;
            case EnemyState.Down:
                roll = 80 * Downed(s, t);
                break;
            case EnemyState.Dead:
                roll = 85 * Ease(t * 3);
                break;
        }
        float tired = Tired(e, s);
        headPitch += 18 * tired;
        open += tired * (14 + 6 * Pant);
        crouch += 0.04f * tired;

        // Lying asleep: the body sinks, the legs fold under it and the head rests low, breathing slowly.
        sleep = Mathf.MoveTowards(sleep, asleep ? 1f : 0f, dt > 0 ? dt * 1.5f : 1f);
        crouch += LieDrop * sleep;
        headPitch += 22 * sleep;
        float breathe = sleep * Mathf.Sin(Time.time * 1.6f) * 0.012f;

        var lean = RecoilLean(dt, face);
        hips.localPosition = new Vector3(0, HipsY - crouch + breathe, -0.5f);
        hips.localRotation = Quaternion.Euler(pitch + lean.x + Mathf.Sin(phase * 2) * 1.5f, 0, lean.y);
        // A fall rolls the whole bear, hind legs too, onto its side, resting on the barrel's flank.
        root.localRotation = Quaternion.Euler(0, 0, roll);
        root.localPosition = new Vector3(0, size * Mathf.Max(0, SideLift - HipsY * Mathf.Cos(roll * Mathf.Deg2Rad)), 0);
        head.localRotation = Quaternion.Euler(headPitch + Mathf.Sin(phase * 2) * 2, 0, 0);
        jaw.localRotation = Quaternion.Euler(open, 0, 0);
        bool gallop = s == EnemyState.Engage || s == EnemyState.Flee;
        front[0].localRotation = Quaternion.Euler(-fore, 0, 0);
        front[1].localRotation = Quaternion.Euler(slam || !gallop ? -fore : fore, 0, 0);
        hind[0].localRotation = Quaternion.Euler(gallop ? -back : back, 0, 0);
        hind[1].localRotation = Quaternion.Euler(back, 0, 0);
        // Sinking folds the legs so the paws stay on the floor; reared up, the front paws leave it.
        float fold = Mathf.Max(0.35f, 1 - crouch / 0.66f);
        for (int i = 0; i < 2; i++)
        {
            front[i].localScale = new Vector3(1, pitch < -1 ? 1 : fold, 1);
            hind[i].localPosition = new Vector3(hind[i].localPosition.x, HindY - crouch * 0.5f, -0.45f);
            hind[i].localScale = new Vector3(1, Mathf.Max(0.35f, 1 - crouch * 0.5f / HindY), 1);
        }
    }
}

// A goblin: the adventurers' figure generator with goblin proportions, skin and ragged gear, holding its real weapon model.
// The chief is the same, bigger, in plates and a horned helm, with a mace and a shield.
public sealed class GoblinBody : EnemyBody
{
    AdventurerFigure figure;
    float scale;

    static readonly Color EliteGoblinEye = new Color(1f, 0.45f, 0.05f); // glowing amber, as a dire wolf's
    static readonly Color[] Skins = { new Color(0.42f, 0.56f, 0.24f), new Color(0.36f, 0.5f, 0.28f), new Color(0.5f, 0.55f, 0.27f), new Color(0.32f, 0.44f, 0.22f) };

    protected override void Build()
    {
        Init();
        var r = new System.Random(Spec.Seed);
        scale = Spec.Size * (Spec.IsBoss ? 1.32f : 1);
        var e = Spec.Element;
        var skin = Skins[r.Next(Skins.Length)];
        skin = e switch
        {
            Element.Fire => Color.Lerp(skin, new Color(0.75f, 0.28f, 0.16f), 0.65f),
            Element.Ice => Color.Lerp(skin, new Color(0.6f, 0.78f, 0.88f), 0.6f),
            Element.Lightning => Color.Lerp(skin, new Color(0.8f, 0.74f, 0.32f), 0.5f),
            Element.Nature => Color.Lerp(skin, new Color(0.18f, 0.36f, 0.12f), 0.5f),
            _ => skin,
        };
        int gear = (Spec.Has(EnemyTrait.Armoured) ? 1 : 0) | (Spec.Has(EnemyTrait.Agile) ? 2 : 0) | (Spec.Has(EnemyTrait.Cowardly) ? 4 : 0)
            | (Spec.Has(EnemyTrait.Brutish) ? 8 : 0) | (Spec.IsBoss ? 16 | 1 : 0) | (Spec.Elite != EliteKind.None ? 32 : 0);
        Color? eye = e != Element.None ? CombatFx.ElementColor(e) : Spec.Elite != EliteKind.None ? EliteGoblinEye : (Color?)null;
        var (main, off) = Weapons(Spec, r.Next());
        oneBlade = off == null;
        var holder = Node("Figura", transform, new Vector3(0, scale, 0));
        holder.localScale = Vector3.one * scale;
        figure = Spec.Duelist != null ? AdventurerFigure.CreateFighter(holder, (Attire)(int)Spec.Duelist.Class, r.Next(), main, off, Spec.Duelist.Who, Spec.Bandit)
            : AdventurerFigure.CreateGoblin(holder, r.Next(), skin, gear, eye, main, off);
        figure.FaceWhileWalking = true;
        Radius = 0.38f * scale;
        Height = figure.Top * 0.85f * scale;
        WeaponPoint = figure.Hand(Spec.IsBoss ? 0 : 0);
    }

    public override void Dash(Vector3 worldDir, float duration) => figure.Dash(worldDir, duration);

    // A skilled spell caster (a focus in hand) fights in the caster's combat stance and casts with its gestures.
    bool Caster => Spec.Duelist != null && Spec.Weapon == GoblinWeapon.Focus
        && Spec.Duelist.Class is AdventurerClass.Sorcerer or AdventurerClass.Warlock or AdventurerClass.Healer;

    bool oneBlade; // nothing in the off hand

    // The class's living stance, which holds trunk and arms standing and walking; null: none, the arms posed by code.
    string Stance => Spec.Duelist == null ? null : (Spec.Duelist.Class, Spec.Weapon) switch
    {
        (AdventurerClass.Warrior, GoblinWeapon.Club) when !Spec.HasShield => FigureClips.WarriorStance,
        (AdventurerClass.Knight, GoblinWeapon.Club) when Spec.HasShield => FigureClips.KnightStance,
        (AdventurerClass.Brawler, GoblinWeapon.None) => FigureClips.BrawlerStance,
        (AdventurerClass.Marksman, GoblinWeapon.Bow) => FigureClips.ArcherStance,
        (AdventurerClass.Sorcerer, _) => FigureClips.MageStance,
        (AdventurerClass.Warlock, _) => FigureClips.WarlockStance,
        (AdventurerClass.Healer, _) => FigureClips.HealerStance,
        (AdventurerClass.Thief, GoblinWeapon.Daggers) => oneBlade ? FigureClips.ThiefOneStance : FigureClips.ThiefStance,
        _ => null,
    };

    public override void Cast(EnemyAttack attack, float windup, float after)
    {
        // Its take starts in the next Pose, which knows the step of the chain.
        pending = attack;
        pendingWindup = windup;
        pendingAfter = after;
        if (!Caster || attack == null || !(attack.Cast || attack.Id is "mana_bolt" or "healer_bolt")) return;
        pending = null;
        var take = attack.Id is "mana_bolt" or "healer_bolt" ? FigureClips.CastTake.Flick
            : attack.Heavy ? FigureClips.CastTake.Heavy
            : attack.Recipe is { Shape: SkillShape.Ground } ? FigureClips.CastTake.Down
            : FigureClips.CastTake.Palm;
        var boltTint = Spec.Duelist?.Class == AdventurerClass.Healer && attack.Recipe == null && Spec.Element == Element.None
            ? CombatFx.HealTint : (Color?)null;
        figure.Cast(take, windup, after, attack.Recipe != null && attack.Recipe.Element != Element.None ? attack.Recipe.Element : Spec.Element, boltTint);
    }

    public override void Sit() => figure.Sit();
    public override void Stand(bool fast) => figure.Stand(fast);
    public AdventurerFigure Figure => figure;

    // ---------- Captured takes on a body with clips (FigureClips.Act); everything else keeps the procedural arms ----------

    EnemyAttack pending;
    float pendingWindup, pendingAfter;
    EnemyState lastState;
    int flinches;

    // The take an attack plays, null when none fits. A side heavy stays procedural: its wind-up tells the player which way to
    // turn the guard, and the takes' sides have not been matched to it. Bows, shouts and a shield's guard have no take.
    // A duelist without a shield has its own take for the right one, cocked high on that side.
    static FigureClips.ActionTake? TakeFor(EnemyAttack a, int step, GoblinWeapon weapon, bool shield, bool duelist, bool oneBlade)
    {
        if (duelist && !shield && weapon == GoblinWeapon.Club && a.Heavy && a.Arc == HeavyArc.Right) return FigureClips.ActionTake.HeavyRight;
        if (a.Heavy && a.Arc is HeavyArc.Left or HeavyArc.Right) return null;
        if (duelist && weapon == GoblinWeapon.Daggers && (a.Recipe != null ? RecipeMotion(a.Id, step) : a.Id) is "cut" or "claw" or "jab" or "heavy_cut" or "heavy_claw")
            return step % 2 == 0 ? FigureClips.ActionTake.DaggerRight : oneBlade ? FigureClips.ActionTake.DaggerBack : FigureClips.ActionTake.DaggerLeft;
        switch (a.Id) // skills with a take of their own
        {
            case "thrown_dagger": return FigureClips.ActionTake.Throw;
            case "ambush": return FigureClips.ActionTake.Pounce;
            case "breaker": case "iron_stomp": return FigureClips.ActionTake.Smash;
        }
        string id = a.Recipe != null ? RecipeMotion(a.Id, step) : a.Id;
        bool fists = weapon == GoblinWeapon.None;
        switch (id)
        {
            case "slash": // a chain of three: each starts where the one before ends
                return step % 3 == 0 ? FigureClips.ActionTake.SlashA : step % 3 == 1 ? FigureClips.ActionTake.SlashB : FigureClips.ActionTake.SlashSpin;
            case "cut": case "claw": case "jab": // daggers and fists: the hands take turns
                return step % 2 == 0 ? FigureClips.ActionTake.Cross : FigureClips.ActionTake.Jab;
            case "heavy_cut": case "heavy_claw": return FigureClips.ActionTake.Hook;
            case "club_slam": case "chief_slam": return FigureClips.ActionTake.Chop;
            case "chief_quake": return FigureClips.ActionTake.Smash;
            case "thrust": case "charged_thrust": return fists ? FigureClips.ActionTake.Cross : FigureClips.ActionTake.Lunge;
            case "sweep": return FigureClips.ActionTake.SlashSpin;
            case "sweep_back": return FigureClips.ActionTake.SlashB;
            case "shield_bash": return FigureClips.ActionTake.ShieldBash;
            case "shield_charge": return FigureClips.ActionTake.ShieldCharge;
            case "guard": return shield ? (FigureClips.ActionTake?)null : FigureClips.ActionTake.Block;
        }
        return null;
    }

    // Starts the attack's take, the flinch, the broken guard and the held block as the states come.
    void PlayTakes(ArenaEnemy e, EnemyState s)
    {
        if (s != lastState)
        {
            if (s == EnemyState.Flinch) figure.Play(flinches++ % 2 == 0 ? FigureClips.ActionTake.HitChest : FigureClips.ActionTake.HitHead);
            else if (s == EnemyState.Stagger) figure.Play(FigureClips.ActionTake.GuardBreak);
            // A bow keeps its own low guard (BowGuard): the sword's block crossed it through the head (2026-12-09).
            else if (s == EnemyState.Block && !Spec.HasShield && !Spec.Shoots) figure.Act(FigureClips.ActionTake.Block, FigureClips.Hold, 0f);
            else if (lastState == EnemyState.Block || s is EnemyState.Dodge or EnemyState.Airborne or EnemyState.Flee) figure.StopAct();
            lastState = s;
        }
        if (pending == null || e == null) return;
        var take = TakeFor(pending, e.Step, Spec.Weapon, Spec.HasShield, Spec.Duelist != null, oneBlade);
        if (take == null || !figure.Act(take.Value, pendingWindup, pendingAfter)) figure.StopAct(); // a procedural blow: nothing left over it
        pending = null;
    }

    // The real weapon models a goblin carries, from its seed: a mace for a club, a spear, two daggers, a short bow;
    // the chief's mace or hammer and a shield.
    public static (Weapon main, Weapon off) Weapons(EnemySpec spec, int seed)
    {
        Weapon Find(WeaponFamily f, Rarity rarity, Func<Weapon, bool> ok, int salt)
        {
            for (int i = 0; i < 4000; i++)
            {
                var w = WeaponGenerator.Generate(f, unchecked(seed * 31 + salt * 7919 + i * 104729), null, rarity);
                if (ok(w)) return w;
            }
            return WeaponGenerator.Generate(f, seed, null, rarity);
        }
        // A thief of the guild fights with the daggers it carries, one or two.
        if (spec.Duelist is { Class: AdventurerClass.Thief, Who: { MainHand: { Family: WeaponFamily.Dagger } } } thief)
            return (thief.Who.MainHand, thief.Who.OffHand is { Family: WeaponFamily.Dagger } second ? second : null);
        if (spec.Duelist != null)
            return spec.Duelist.Class switch
            {
                AdventurerClass.Warrior => (Find(WeaponFamily.Sword, Rarity.Rare, w => w.Hands == Handedness.OneHanded, 1), null),
                AdventurerClass.Knight => (Find(WeaponFamily.Mace, Rarity.Rare, w => w.Hands == Handedness.OneHanded, 1), Find(WeaponFamily.Shield, Rarity.Rare, w => w.Type == WeaponType.Shield, 2)),
                AdventurerClass.Brawler => (Find(WeaponFamily.Gauntlets, Rarity.Rare, w => true, 1), null),
                AdventurerClass.Thief => (Find(WeaponFamily.Dagger, Rarity.Rare, w => true, 1), Find(WeaponFamily.Dagger, Rarity.Rare, w => true, 2)),
                AdventurerClass.Marksman => (Find(WeaponFamily.Bow, Rarity.Rare, w => w.Type != WeaponType.LongBow, 1), null),
                AdventurerClass.Sorcerer => (Find(WeaponFamily.Staff, Rarity.Rare, w => true, 1), null),
                AdventurerClass.Warlock => (Find(WeaponFamily.DarkFocus, Rarity.Rare, w => true, 1), null),
                _ => (Find(WeaponFamily.HolySymbol, Rarity.Rare, w => w.Type == WeaponType.Sceptre, 1), null),
            };
        if (spec.IsBoss)
            return (Find(WeaponFamily.Mace, Rarity.Rare, w => w.Hands == Handedness.OneHanded, 1), Find(WeaponFamily.Shield, Rarity.Uncommon, w => w.Type == WeaponType.Shield, 2));
        return spec.Weapon switch
        {
            GoblinWeapon.Spear => (Find(WeaponFamily.Spear, Rarity.Common, w => w.Type == WeaponType.Spear && w.Length < 2.1f, 1), null),
            GoblinWeapon.Daggers => (Find(WeaponFamily.Dagger, Rarity.Common, w => true, 1), Find(WeaponFamily.Dagger, Rarity.Common, w => true, 2)),
            GoblinWeapon.Bow => (Find(WeaponFamily.Bow, Rarity.Common, w => w.Type != WeaponType.LongBow, 1), null),
            GoblinWeapon.Focus => (Find(WeaponFamily.Staff, Rarity.Common, w => true, 1), null),
            _ => (Find(WeaponFamily.Mace, Rarity.Common, w => w.Type == WeaponType.Mace, 1), null),
        };
    }

    // How much its wounds show in the stance: from HurtShowsFrom of its health, all of it at HurtWorstAt.
    const float HurtShowsFrom = 0.6f, HurtWorstAt = 0.15f;
    public static float DistressOf(float healthShare) => Mathf.InverseLerp(HurtShowsFrom, HurtWorstAt, healthShare);

    public override void Pose(ArenaEnemy e, EnemyState s, float t, float dt, Vector3 face)
    {
        if (e != null) figure.Distress = DistressOf(e.Health / Mathf.Max(e.MaxHealth, 1e-3f));
        bool stanced = Stance is string stance && figure.SetFightingStance(s is not (EnemyState.Spawning or EnemyState.Flee or EnemyState.Dead) && (e == null || e.Fighting), stance);
        PlayTakes(e, s);
        var (right, left, lean) = Arms(e, s, t);
        if (stanced && s is EnemyState.Engage or EnemyState.Flinch) right = left = null;
        if (figure.Acting) right = left = null; // the take moves the arms; free, the figure can walk on its clips under it
        // Tired: the arms sag towards hanging, the back hunches and heaves.
        float tired = Tired(e, s);
        if (right is Vector3 r) right = Vector3.Lerp(r, new Vector3(-5, r.y, r.z), tired);
        if (left is Vector3 l) left = Vector3.Lerp(l, new Vector3(-5, l.y, l.z), tired);
        // A woman in the plate kit guards with her elbows out: arms crossed in lay the bare upper arm through the breastplate's
        // cup. Not in a wind-up or a blow, whose swings cross the body on purpose.
        if (!float.IsNaN(figure.GuardOut) && s != EnemyState.Windup && s != EnemyState.Strike)
        {
            if (right is Vector3 rr) right = AdventurerFigure.ElbowsOut(rr, 0, figure.GuardOut);
            if (left is Vector3 ll) left = AdventurerFigure.ElbowsOut(ll, 1, figure.GuardOut);
        }
        figure.ArmOverride[0] = right;
        figure.ArmOverride[1] = left;
        figure.SteadyGrip = s is not (EnemyState.Windup or EnemyState.Strike or EnemyState.Recover);
        var recoil = RecoilLean(dt, face);
        figure.TorsoPitch = 10 + lean + recoil.x + tired * (14 + 3 * Pant);
        figure.TorsoRoll = recoil.y;
        // The hands reach out straight at the blow and for the bow; elbows bent otherwise (see AdventurerFigure.Limbs).
        // A shot is any attack that moves as the arrow (the archer's skills too: they never drew the string, 2026-12-09).
        bool shot = e != null && e.Attack != null && (e.Attack.Recipe != null ? RecipeMotion(e.Attack.Id, e.Step) : e.Attack.Id) == "arrow";
        bool straight = s == EnemyState.Strike || (s == EnemyState.Windup && shot);
        // Loosed, the drawing arm stays bent (AdventurerFigure.DrawBow takes its hand on back past the jaw).
        for (int i = 0; i < 2; i++)
            figure.ArmExtend[i] = straight && !(shot && s == EnemyState.Strike && i == figure.BowDrawHand) ? 1 : AdventurerFigure.RestArmExtend;
        // A shield is kept squared in front of the chest in the guard, the parry and through its own blows (a sword take swung
        // the free arm, and with it the shield, out to the side: the author, 2026-12-09); only the bash punches it out and a
        // heavy from its left drops it out of the way.
        var blow = e != null && s is EnemyState.Windup or EnemyState.Strike or EnemyState.Recover ? e.Attack : null;
        bool shieldSwung = blow != null && ((blow.Recipe != null ? RecipeMotion(blow.Id, e.Step) : blow.Id) == "shield_bash" || (blow.Heavy && blow.Arc == HeavyArc.Left));
        figure.ShieldFront[1] = Spec.HasShield && ((stanced && s is EnemyState.Engage or EnemyState.Flinch) || s is EnemyState.Block or EnemyState.ParryStance || (blow != null && !shieldSwung));
        figure.ShieldFrontSeconds = stanced && s is EnemyState.Engage ? 0.25f : 0f;
        // An archer's string comes back with the wind-up of its shot and is let go at the strike.
        bool shooting = s is EnemyState.Windup or EnemyState.Strike && shot;
        figure.DrawBow(shooting ? face : (Vector3?)null, s == EnemyState.Windup ? Mathf.Clamp01(t) : 0f, true);
        if (figure.FallSeconds > 0) FallWithTake(e, s, t);
        else figure.Fall = s == EnemyState.Dead ? Ease(t * 3) : Downed(s, t); // a goblin tips over at once
        figure.Pace = s == EnemyState.Flee ? Gait.Run : null; // on a mission a figure runs only fleeing (GaitRules.Npc)
        var d = face - transform.position;
        if (dt == 0) figure.FaceNow(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); // posed with the time frozen (screenshots)
        else figure.Tick(dt, face, false);
        figure.SnapBow();
    }

    // A human knocked down drops in KnockFallSeconds, lies, and gets up over the last RiseSeconds of the state.
    const float KnockFallSeconds = 0.6f, RiseSeconds = 2.4f;

    void FallWithTake(ArenaEnemy e, EnemyState s, float t)
    {
        if (s == EnemyState.Down)
        {
            float length = e != null ? e.StateLength : CombatTuning.HumanDownSeconds;
            float seconds = e != null ? e.StateTime : t * length;
            float rise = Mathf.Max(0.1f, Mathf.Min(RiseSeconds, length - KnockFallSeconds));
            figure.Knockdown = true;
            figure.Fall = Mathf.Clamp01(seconds / KnockFallSeconds);
            figure.Rise = Mathf.Clamp01((seconds - (length - rise)) / rise);
            return;
        }
        // Killed while on the floor: stays lying where it is. Otherwise dies at the pace of the take.
        bool onFloor = s == EnemyState.Dead && figure.Knockdown && figure.Fall > 0.5f && figure.Rise < 0.2f;
        figure.Rise = 0f;
        figure.Knockdown = onFloor;
        figure.Fall = onFloor ? 1f
            : s == EnemyState.Dead ? Mathf.Clamp01((e != null ? e.StateTime : t * ArenaEnemy.CorpseTime) / figure.FallSeconds)
            : 0f;
    }

    // The shield arm's guard: the hand before the chest, a little left of centre, with AdventurerFigure.ShieldFront squaring
    // the shield (y turns the arm in across the body). The chief's charge: the mace held back low, the torso pitched forward.
    static readonly Vector3 ShieldGuard = new Vector3(-57, 21, 0), ChargeMace = new Vector3(-15, 0, 25);
    // A guard's weapon arm: without a shield it is the blade that parries, raised across the body; behind a shield the
    // weapon waits out at the side (across, it went through the shield hand: the author, 2026-12-08).
    static readonly Vector3 BladeGuard = new Vector3(-85, 0, -40), BesideShield = new Vector3(-30, 0, 30);
    // A bow guarded low and out at its side: held as ready (-50 up, 6 out), its upper limb stood before the face (2026-12-09).
    static readonly Vector3 BowGuard = new Vector3(-35, 0, 22);
    // The drawing arm after the shot, once its hand has followed through by the jaw (DrawBow): eased down, not out at the target.
    static readonly Vector3 DrawFollowThrough = new Vector3(-40, 0, -20);
    const float ChargeLean = 24;
    // A heavy's wind-up by its side (right arm): above the head; raised and out to its right; raised across the body to its
    // left (the chief's shield then drops out of the way).
    static readonly Vector3 HeavyOverheadArm = new Vector3(-200, 0, 10), HeavyRightArm = new Vector3(-100, 0, 85), HeavyLeftArm = new Vector3(-100, 40, -70);
    static readonly Vector3 HeavyLeftShield = new Vector3(-30, 0, -35);

    // Arm rotations (degrees; x negative raises the arm forward, z positive takes the right arm out to the side) and how far
    // the torso leans, for each moment of each attack.
    (Vector3? right, Vector3? left, float lean) Arms(ArenaEnemy e, EnemyState s, float t)
    {
        var w = Spec.Weapon;
        bool boss = Spec.IsBoss;
        Vector3? ready = w == GoblinWeapon.Spear ? (Vector3?)null : Spec.Shoots ? new Vector3(-50, 0, 6) : new Vector3(-35, 0, 14);
        Vector3? shield = Spec.HasShield ? new Vector3(-55, 0, -14) : (Vector3?)null; // the chief's, or a duel's knight
        Vector3? offReady = w == GoblinWeapon.Daggers ? new Vector3(-35, 0, -14) : shield;
        string id = e != null && e.Attack != null ? e.Attack.Id : null;
        Vector3 rest = ready ?? new Vector3(-10, 0, 8);
        float k = Ease(t);
        // A body with a fall take lets it move the arms.
        if (figure.FallSeconds > 0 && s is EnemyState.Down or EnemyState.Dead) return (ready, offReady, 0);
        switch (s)
        {
            case EnemyState.Windup:
            case EnemyState.Strike:
            case EnemyState.Recover:
            {
                // phase: 0..1 wind-up, 1..2 strike, 2..3 recover
                float p = s == EnemyState.Windup ? k : s == EnemyState.Strike ? 1 + Mathf.Clamp01(t * 1.5f) : 2 + k;
                // A heavy shows its side in the wind-up (EnemyAttack.Arc), with no marker: the weapon high above the head, cocked
                // out to its right, or across to its left (two daggers: the left hand, out to that side). The quake keeps its own.
                if (e != null && e.Attack is { Heavy: true } heavy && heavy.Arc != HeavyArc.Thrust && id != "chief_quake")
                {
                    float sway = Three1(0, -4, 14, p);
                    switch (heavy.Arc)
                    {
                        case HeavyArc.Overhead:
                            return (Three(rest, HeavyOverheadArm, new Vector3(-30, 0, 8), p), offReady, Three1(0, -10, 20, p));
                        case HeavyArc.Right:
                            return (Three(rest, HeavyRightArm, new Vector3(-50, 0, -40), p), offReady, sway);
                        default: // Left
                            if (w == GoblinWeapon.Daggers)
                            {
                                var cut = Three(new Vector3(-35, 0, 14), HeavyRightArm, new Vector3(-50, 0, -40), p);
                                return (ready, new Vector3(cut.x, 0, -cut.z), sway);
                            }
                            return (Three(rest, HeavyLeftArm, new Vector3(-50, 0, 55), p), Spec.HasShield ? HeavyLeftShield : offReady, sway);
                    }
                }
                if (e != null && e.Attack?.Recipe != null) id = RecipeMotion(id, e.Step);
                switch (id)
                {
                    case "none": // a dash or a vanishing: the body moves, the arms stay ready
                        return (ready, offReady, 0);
                    case "sweep_back": // the second turn of a whirl: the same sweep coming back
                        return (Three(new Vector3(-5, 0, 8), new Vector3(-55, 0, -45), new Vector3(-55, 0, 75), p), null, Three1(0, 5, 12, p));
                    case "jab": // fists and stabs: straight out from the hip, the hands taking turns
                    {
                        var punch = Three(new Vector3(-35, 0, 14), new Vector3(-10, 0, 28), new Vector3(-88, 0, -4), p);
                        var mirror = new Vector3(punch.x, 0, -punch.z);
                        return e != null && e.Step % 2 == 1 ? (ready, mirror, Three1(0, -4, 14, p)) : (punch, offReady, Three1(0, -4, 14, p));
                    }
                    case "raise": // a shout or a buff: the weapon held high
                        return (Three(rest, new Vector3(-170, 0, 20), new Vector3(-170, 0, 20), p), offReady, Three1(0, -8, -8, p));
                    case "guard": // a stance: braced as in a block
                        return Spec.HasShield ? (BesideShield, ShieldGuard, -4) : (BladeGuard, offReady, -4);
                    case "club_slam":
                    case "chief_slam":
                        return (Three(rest, new Vector3(-200, 0, 10), new Vector3(-30, 0, 8), p), offReady, Three1(0, -10, 20, p));
                    case "chief_quake":
                    {
                        var r = Three(rest, new Vector3(-210, 0, 18), new Vector3(-25, 0, 12), p);
                        return (r, new Vector3(-60, 0, -12), Three1(0, -14, 32, p)); // the shield stays in front
                    }
                    case "thrust":
                    case "charged_thrust":
                        return (Three(new Vector3(-5, 0, 8), new Vector3(30, 0, 10), new Vector3(-55, 0, 4), p), null, Three1(0, -5, 18, p));
                    case "sweep":
                        return (Three(new Vector3(-5, 0, 8), new Vector3(-55, 0, 75), new Vector3(-55, 0, -45), p), null, Three1(0, 5, 12, p));
                    case "slash": // a duelist's blade: always the right hand
                        return (Three(new Vector3(-35, 0, 14), new Vector3(-115, 0, 60), new Vector3(-45, 0, -35), p), offReady, Three1(0, -4, 12, p));
                    case "cut":
                    case "claw":
                    case "heavy_cut":
                    case "heavy_claw":
                    {
                        bool leftHand = e != null && e.Step % 2 == 1;
                        var swing = Three(new Vector3(-35, 0, 14), new Vector3(-115, 0, 60), new Vector3(-45, 0, -35), p);
                        var mirror = new Vector3(swing.x, 0, -swing.z);
                        return leftHand ? (ready, mirror, Three1(0, -4, 12, p)) : (swing, offReady, Three1(0, -4, 12, p));
                    }
                    case "arrow":
                    {
                        // Bow arm up at the target, the other hand drawn back to the chin.
                        var bowArm = Three(rest, new Vector3(-82, 0, 2), new Vector3(-82, 0, 2), p);
                        var draw = Three(new Vector3(-10, 0, -8), new Vector3(-75, 0, -35), DrawFollowThrough, p);
                        // Keyed for a bow in the right hand: mirrored when the left holds it.
                        if (figure.BowDrawHand == 0) return (new Vector3(draw.x, draw.y, -draw.z), new Vector3(bowArm.x, bowArm.y, -bowArm.z), 0);
                        return (bowArm, draw, 0);
                    }
                    case "shield_bash":
                        return (rest, Three(shield ?? Vector3.zero, new Vector3(-20, 0, -25), new Vector3(-88, 0, -6), p), Three1(0, -6, 22, p));
                    case "shield_charge":
                        // Shoulder down behind the shield, mace held back; kept through the run, eased out in the recovery.
                        return (Three(rest, ChargeMace, ChargeMace, p), Three(shield ?? Vector3.zero, ShieldGuard, ShieldGuard, p), Three1(0, ChargeLean, ChargeLean, p));
                }
                if (e != null && e.Attack != null && (e.Attack.Cast || e.Attack.Id == "mana_bolt"))
                    return (Three(rest, new Vector3(-110, 0, 10), new Vector3(-82, 0, 2), p), Three(offReady ?? new Vector3(-10, 0, -8), new Vector3(-65, 0, -14), new Vector3(-40, 0, -8), p), Three1(0, -6, 8, p));
                break;
            }
            case EnemyState.Block:
            case EnemyState.ParryStance when Spec.HasShield || w == GoblinWeapon.Spear || Spec.Shoots:
                // A shield bearer turns blows on the shield; a spear keeps its point on the foe in its own stance, and a bow is
                // held ready, low (raised across like a blade, the shaft ran through the chest and thigh and the bow through the
                // head: 2026-12-09).
                if (Spec.HasShield) return (BesideShield, ShieldGuard, -4);
                if (Spec.Shoots) return (BowGuard, offReady, -4);
                return w == GoblinWeapon.Spear ? (ready, offReady, -4) : (BladeGuard, offReady, -4);
            case EnemyState.ParryStance:
                return (new Vector3(-80, 0, -32), w == GoblinWeapon.Daggers ? new Vector3(-80, 0, 32) : new Vector3(-70, 0, -4), -6);
            case EnemyState.Flinch:
                return (ready, offReady, -16 * Mathf.Sin(Mathf.PI * t));
            case EnemyState.Stagger:
            case EnemyState.Airborne: // arms flung out, flailing
                return (new Vector3(-40, 0, 55), new Vector3(-40, 0, -55), -22 + 6 * Mathf.Sin(t * 22) * (1 - t));
            case EnemyState.Down: // flat on its back as in death, the arms coming back as it rises
                return (Vector3.Lerp(rest, new Vector3(-150, 0, 40), Downed(s, t)), Vector3.Lerp(offReady ?? new Vector3(-10, 0, -8), new Vector3(-150, 0, -40), Downed(s, t)), 0);
            case EnemyState.Flee:
            case EnemyState.Spawning:
                return (null, null, 18);
            case EnemyState.Dead:
                return (new Vector3(-150, 0, 40), new Vector3(-150, 0, -40), 0);
        }
        return (ready, offReady, 0);
    }

    // The arm motion a recipe skill borrows from the plain attacks, so each reads as what it is; a caster's spells keep the
    // casting gesture. step: which of its hits (a whirl sweeps back on the second).
    static string RecipeMotion(string id, int step) => id switch
    {
        "wide_slash" or "low_sweep" => "sweep",
        "steel_whirl" => step % 2 == 0 ? "sweep" : "sweep_back",
        "breaker" or "iron_stomp" or "ambush" => "club_slam",
        // The shield slam is a charge behind the board (its 8 m dash ran upright, the shield punched out from the first step).
        "shoulder_charge" or "shield_slam" => "shield_charge",
        "war_cry" or "challenge" => "raise",
        "iron_stance" or "shield_riposte" => "guard",
        "double_stab" or "knuckle_burst" or "rift_palm" => "jab",
        "fist_path" => "thrust",
        "thrown_dagger" or "advantage_leap" => "slash",
        "volley_burst" or "arrow_fan" or "twin_bolts" or "fall_back" or "feather_downpour" => "arrow",
        "smoke_veil" or "fleeting_step" => "none",
        _ => id,
    };

    // Three keyed arm poses across the wind-up (0..1), the blow (1..2) and the recovery (2..3).
    static Vector3 Three(Vector3 rest, Vector3 raised, Vector3 struck, float p) =>
        p <= 1 ? Vector3.Lerp(rest, raised, p) : p <= 2 ? Vector3.Lerp(raised, struck, p - 1) : Vector3.Lerp(struck, rest, p - 2);

    static float Three1(float rest, float raised, float struck, float p) =>
        p <= 1 ? Mathf.Lerp(rest, raised, p) : p <= 2 ? Mathf.Lerp(raised, struck, p - 1) : Mathf.Lerp(struck, rest, p - 2);
}

// Shared quadruped rig and animation hooks for forest and meadow wildlife (walk, run/hop, grazing head-down, attack, and death).
public abstract class QuadrupedPreyBody : EnemyBody
{
    protected Transform root, torso, head, tail;
    protected readonly Transform[] legs = new Transform[4]; // front right, front left, hind right, hind left
    protected float size, phase, torsoBaseY, grazeBlend;
    Vector3 lastPos;

    protected virtual bool Hops => false;
    protected virtual float StrideLength => 0.7f;
    protected virtual float MaxSwingDeg => 36f;
    protected virtual float HopLiftHeight => 0.14f;
    protected virtual float DeathCrouch => 0.25f;
    protected virtual float GrazeHeadPitch => 38f;
    protected virtual float TailBasePitch => -12f;

    protected void InitRig(string rootName, float torsoY)
    {
        Init();
        size = Spec.Size;
        var data = Spec.Data;
        Radius = data.Radius * size;
        Height = data.Height * size;
        torsoBaseY = torsoY;

        root = Node(rootName, transform, Vector3.zero);
        root.localScale = Vector3.one * size;
        torso = Node("Tronco", root, new Vector3(0, torsoBaseY, 0));
        lastPos = transform.position;
    }

    protected static Vector3[] ArcPoints(Vector3 start, Vector3 mid, Vector3 end, int steps = 5)
    {
        var pts = new Vector3[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float u = 1f - t;
            pts[i] = u * u * start + 2f * u * t * mid + t * t * end;
        }
        return pts;
    }

    public override void Pose(ArenaEnemy e, EnemyState s, float t, float dt, Vector3 face)
    {
        Face(face, dt, s == EnemyState.Windup ? 260f : 540f);
        var step = transform.position - lastPos;
        lastPos = transform.position;
        step.y = 0f;
        float speed = dt > 0f ? step.magnitude / dt : 0f;
        float moveWeight = Mathf.Clamp01(speed / 2f);
        phase += step.magnitude / Mathf.Max(0.2f, StrideLength * size) * Mathf.PI;

        float lift = 0f, pitch = 0f, roll = 0f, headPitch = 0f, crouch = 0f;
        float front, hind;
        if (Hops)
        {
            float hop = Mathf.Abs(Mathf.Sin(phase)) * moveWeight;
            lift = hop * HopLiftHeight * size;
            pitch = -Mathf.Cos(phase) * 14f * moveWeight;
            float kick = Mathf.Sin(phase) * 44f * moveWeight;
            front = kick;
            hind = -kick * 1.15f;
        }
        else
        {
            float swing = Mathf.Sin(phase) * moveWeight * MaxSwingDeg;
            lift = Mathf.Abs(Mathf.Sin(phase)) * 0.03f * moveWeight;
            front = swing;
            hind = -swing;
        }

        float time = Time.time;
        float tailWag = Mathf.Sin(time * 6.5f) * 14f * (1f - moveWeight);
        bool grazing = e != null && e.IsGrazingHeadDown && s == EnemyState.Engage;
        float blendStep = dt > 0f ? Mathf.Clamp01(dt * 4.5f) : 1f;
        grazeBlend = Mathf.MoveTowards(grazeBlend, grazing ? 1f : 0f, blendStep);
        headPitch += GrazeHeadPitch * grazeBlend;
        pitch += 7f * grazeBlend;

        switch (s)
        {
            case EnemyState.Windup:
                crouch = 0.08f * Ease(t);
                pitch = 10f * Ease(t);
                headPitch = 20f * Ease(t);
                front = -18f * Ease(t);
                hind = 22f * Ease(t);
                tailWag = 0f;
                break;
            case EnemyState.Strike:
                headPitch = -22f * Mathf.Sin(Mathf.PI * t);
                pitch = -10f * Mathf.Sin(Mathf.PI * t);
                front = -42f;
                hind = 36f;
                break;
            case EnemyState.Flinch:
                headPitch = -18f * Mathf.Sin(Mathf.PI * t);
                break;
            case EnemyState.Stagger:
                roll = 12f * Mathf.Sin(t * 25f) * (1f - t);
                headPitch = 14f;
                crouch = 0.05f;
                break;
            case EnemyState.Airborne:
                roll = 48f * t;
                front = -38f;
                hind = 38f;
                break;
            case EnemyState.Down:
                roll = 90f * Downed(s, t);
                crouch = DeathCrouch * Downed(s, t);
                front = hind = 26f * Downed(s, t);
                break;
            case EnemyState.Dead:
                roll = 90f * Ease(t * 3f);
                crouch = DeathCrouch * Ease(t * 3f);
                front = hind = 26f;
                break;
        }

        float tired = Tired(e, s);
        headPitch += 18f * tired;
        crouch += 0.04f * tired;

        torso.localPosition = new Vector3(0f, torsoBaseY + lift / size - crouch, 0f);
        var lean = RecoilLean(dt, face);
        torso.localRotation = Quaternion.Euler(pitch + lean.x + Mathf.Sin(phase * 2f) * 1.8f, 0f, roll + lean.y);
        if (head) head.localRotation = Quaternion.Euler(headPitch + Mathf.Sin(phase * 2f) * 2.5f, 0f, 0f);
        if (tail) tail.localRotation = Quaternion.Euler(TailBasePitch + Mathf.Sin(phase) * 7f + 22f * tired, tailWag, 0f);

        bool fast = s == EnemyState.Engage || s == EnemyState.Flee;
        if (Hops)
        {
            legs[0].localRotation = Quaternion.Euler(-front, 0f, 0f);
            legs[1].localRotation = Quaternion.Euler(-front, 0f, 0f);
            legs[2].localRotation = Quaternion.Euler(hind, 0f, 0f);
            legs[3].localRotation = Quaternion.Euler(hind, 0f, 0f);
        }
        else
        {
            legs[0].localRotation = Quaternion.Euler(-front, 0f, 0f);
            legs[1].localRotation = Quaternion.Euler(fast ? front : -front, 0f, 0f);
            legs[2].localRotation = Quaternion.Euler(fast ? -hind : hind, 0f, 0f);
            legs[3].localRotation = Quaternion.Euler(hind, 0f, 0f);
        }

        float legScaleY = crouch > 0f ? Mathf.Max(0.55f, 1f - crouch / Mathf.Max(0.2f, torsoBaseY)) : 1f;
        for (int i = 0; i < 4; i++)
            legs[i].localScale = new Vector3(1f, legScaleY, 1f);
    }
}

// Slender wild deer: long legs, warm brown coat with pale belly and rump, small tail, ears, and branched antlers on roughly half.
public sealed class DeerBody : QuadrupedPreyBody
{
    static readonly Color[] Coats =
    {
        new Color(0.58f, 0.37f, 0.20f),
        new Color(0.52f, 0.33f, 0.18f),
        new Color(0.64f, 0.43f, 0.24f),
    };

    protected override float StrideLength => 0.85f;
    protected override float DeathCrouch => 0.48f;
    protected override float GrazeHeadPitch => 48f;

    protected override void Build()
    {
        InitRig("Ciervo", 0.86f);
        var rng = new System.Random(Spec.Seed);
        var coatColor = Coats[rng.Next(Coats.Length)];
        var coat = Furniture.Tinted(coatColor, Furniture.Weave, 0.25f, 0.05f);
        var pale = Furniture.Tinted(new Color(0.90f, 0.85f, 0.74f), Furniture.Weave, 0.25f, 0.05f);
        var hoof = Furniture.Plain(new Color(0.14f, 0.12f, 0.11f), 0f, 0.35f);
        var eye = Furniture.Plain(new Color(0.08f, 0.06f, 0.05f), 0f, 0.85f);
        bool stag = rng.Next(2) == 0;

        var tk = new FurnitureKit(Spec.Seed, null);
        tk.Ball(coat, new Vector3(0f, 0f, -0.02f), new Vector3(0.32f, 0.34f, 0.96f));
        tk.Ball(coat, new Vector3(0f, 0.03f, 0.28f), new Vector3(0.33f, 0.38f, 0.46f));
        tk.Ball(coat, new Vector3(0f, 0.02f, -0.34f), new Vector3(0.30f, 0.34f, 0.38f));
        tk.Ball(pale, new Vector3(0f, -0.09f, 0.06f), new Vector3(0.22f, 0.18f, 0.68f)); // pale belly
        tk.Ball(pale, new Vector3(0f, 0.03f, -0.45f), new Vector3(0.24f, 0.24f, 0.20f)); // pale rump
        tk.Rod(coat, new Vector3(0f, 0.08f, 0.40f), new Vector3(0f, 0.34f, 0.56f), 0.105f); // long slender neck
        tk.Ball(pale, new Vector3(0f, 0.14f, 0.47f), new Vector3(0.13f, 0.18f, 0.13f));
        Part(tk, "Tronco", torso);

        head = Node("Cabeza", torso, new Vector3(0f, 0.36f, 0.57f));
        var hk = new FurnitureKit(Spec.Seed + 1, null);
        hk.Ball(coat, new Vector3(0f, 0.03f, 0.05f), new Vector3(0.16f, 0.16f, 0.23f));
        hk.Ball(coat, new Vector3(0f, -0.01f, 0.18f), new Vector3(0.10f, 0.09f, 0.20f)); // slender muzzle
        hk.Ball(pale, new Vector3(0f, -0.04f, 0.19f), new Vector3(0.08f, 0.05f, 0.14f));
        hk.Ball(hoof, new Vector3(0f, 0.005f, 0.28f), new Vector3(0.042f, 0.035f, 0.035f)); // dark nose
        for (int s = -1; s <= 1; s += 2)
        {
            hk.Ball(eye, new Vector3(s * 0.068f, 0.045f, 0.09f), new Vector3(0.028f, 0.028f, 0.028f));
            // Alert leaf-shaped ears angled out and back
            hk.Box(coat, new Vector3(s * 0.09f, 0.11f, -0.02f), new Vector3(0.045f, 0.12f, 0.03f), new Vector3(-22f, s * 18f, -s * 34f));
            hk.Box(pale, new Vector3(s * 0.088f, 0.11f, -0.01f), new Vector3(0.025f, 0.08f, 0.015f), new Vector3(-22f, s * 18f, -s * 34f));
        }
        if (stag)
        {
            var antler = Furniture.Tinted(new Color(0.76f, 0.68f, 0.54f), Furniture.Grain, 0.3f, 0.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                var basePt = new Vector3(s * 0.04f, 0.10f, 0.01f);
                var fork1 = basePt + new Vector3(s * 0.10f, 0.16f, -0.04f);
                var tip = fork1 + new Vector3(s * 0.08f, 0.18f, 0.06f);
                hk.Rod(antler, basePt, fork1, 0.014f);
                hk.Rod(antler, fork1, tip, 0.011f);
                hk.Rod(antler, fork1 + new Vector3(0f, -0.03f, 0f), fork1 + new Vector3(s * 0.03f, 0.10f, 0.11f), 0.009f);
                hk.Rod(antler, tip - new Vector3(s * 0.02f, 0.05f, 0.02f), tip + new Vector3(s * 0.09f, 0.11f, -0.04f), 0.008f);
            }
        }
        Part(hk, "Cabeza", head);
        WeaponPoint = Node("Hocico", head, new Vector3(0f, 0f, 0.28f));

        tail = Node("Cola", torso, new Vector3(0f, 0.08f, -0.49f));
        var tlk = new FurnitureKit(0, null);
        tlk.Ball(coat, new Vector3(0f, 0.01f, -0.05f), new Vector3(0.055f, 0.07f, 0.12f));
        tlk.Ball(pale, new Vector3(0f, -0.01f, -0.05f), new Vector3(0.045f, 0.055f, 0.10f));
        Part(tlk, "Cola", tail);

        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float s = i % 2 == 0 ? 1f : -1f;
            legs[i] = Node("Pata", torso, new Vector3(s * 0.105f, -0.08f, front ? 0.30f : -0.32f));
            var lk = new FurnitureKit(0, null);
            var knee = front ? new Vector3(0f, -0.36f, 0.02f) : new Vector3(0f, -0.34f, -0.06f);
            lk.Ball(coat, new Vector3(0f, -0.06f, 0f), new Vector3(0.11f, 0.18f, 0.13f));
            lk.Rod(coat, Vector3.zero, knee, 0.036f);
            lk.Rod(coat, knee, new Vector3(0f, -0.74f, 0f), 0.024f);
            lk.Ball(hoof, new Vector3(0f, -0.76f, 0.015f), new Vector3(0.045f, 0.04f, 0.065f));
            Part(lk, "Pata", legs[i]);
        }
    }
}

// Stocky bristled wild boar: dark grey-brown coat, dorsal bristle ridge, big head with flat disc snout, curved tusks, and short legs.
public sealed class BoarBody : QuadrupedPreyBody
{
    static readonly Color[] Coats =
    {
        new Color(0.26f, 0.21f, 0.18f),
        new Color(0.22f, 0.20f, 0.20f),
        new Color(0.31f, 0.24f, 0.19f),
    };

    protected override float StrideLength => 0.56f;
    protected override float DeathCrouch => 0.22f;
    protected override float GrazeHeadPitch => 28f;

    protected override void Build()
    {
        InitRig("Jabali", 0.46f);
        var rng = new System.Random(Spec.Seed);
        var coatColor = Coats[rng.Next(Coats.Length)];
        var coat = Furniture.Tinted(coatColor, Furniture.Weave, 0.35f, 0.04f);
        var bristle = Furniture.Plain(coatColor * 0.55f, 0f, 0.18f);
        var noseMat = Furniture.Plain(new Color(0.46f, 0.33f, 0.31f), 0f, 0.45f);
        var tuskMat = Furniture.Plain(new Color(0.93f, 0.89f, 0.78f), 0f, 0.55f);
        var hoof = Furniture.Plain(new Color(0.12f, 0.11f, 0.10f), 0f, 0.35f);
        var eye = Furniture.Plain(new Color(0.10f, 0.06f, 0.04f), 0f, 0.8f);

        var tk = new FurnitureKit(Spec.Seed, null);
        tk.Ball(coat, new Vector3(0f, 0f, 0f), new Vector3(0.48f, 0.46f, 0.82f)); // stocky barrel
        tk.Ball(coat, new Vector3(0f, 0.04f, 0.22f), new Vector3(0.50f, 0.50f, 0.46f)); // heavy shoulders
        tk.Ball(coat, new Vector3(0f, 0f, -0.26f), new Vector3(0.42f, 0.40f, 0.34f));
        // Ridge of coarse bristles running from neck to rump
        for (int i = 0; i < 6; i++)
        {
            float z = 0.32f - i * 0.12f;
            float h = 0.11f - i * 0.008f;
            tk.Box(bristle, new Vector3(0f, 0.23f - i * 0.008f, z), new Vector3(0.055f, h, 0.09f), new Vector3(-18f, 0f, 0f));
        }
        Part(tk, "Tronco", torso);

        head = Node("Cabeza", torso, new Vector3(0f, 0.03f, 0.42f));
        var hk = new FurnitureKit(Spec.Seed + 1, null);
        hk.Ball(coat, new Vector3(0f, 0.02f, 0.08f), new Vector3(0.32f, 0.30f, 0.34f)); // big wedge head
        hk.Rod(coat, new Vector3(0f, -0.02f, 0.14f), new Vector3(0f, -0.04f, 0.34f), 0.11f); // thick snout
        hk.Ball(noseMat, new Vector3(0f, -0.04f, 0.355f), new Vector3(0.13f, 0.11f, 0.035f)); // flat disc nose
        for (int s = -1; s <= 1; s += 2)
        {
            hk.Ball(eye, new Vector3(s * 0.115f, 0.06f, 0.15f), new Vector3(0.032f, 0.028f, 0.025f));
            hk.Box(bristle, new Vector3(s * 0.11f, 0.15f, 0.01f), new Vector3(0.07f, 0.10f, 0.035f), new Vector3(14f, s * 15f, -s * 24f));
            // Two curved upward tusks flanking the snout
            var tStart = new Vector3(s * 0.065f, -0.07f, 0.25f);
            var tMid = new Vector3(s * 0.13f, -0.04f, 0.32f);
            var tTip = new Vector3(s * 0.125f, 0.07f, 0.29f);
            hk.Shape(tuskMat, hk.Temp(Tube(new List<Vector3>(ArcPoints(tStart, tMid, tTip, 5)),
                new[] { 0.020f, 0.019f, 0.017f, 0.013f, 0.008f, 0.002f }, 6)), Vector3.zero);
        }
        Part(hk, "Cabeza", head);
        WeaponPoint = Node("Colmillos", head, new Vector3(0f, -0.04f, 0.36f));

        tail = Node("Cola", torso, new Vector3(0f, 0.06f, -0.41f));
        var tlk = new FurnitureKit(0, null);
        tlk.Shape(coat, tlk.Temp(Tube(new List<Vector3>
        {
            Vector3.zero,
            new Vector3(0.01f, -0.05f, -0.08f),
            new Vector3(-0.01f, -0.14f, -0.11f),
        }, new[] { 0.02f, 0.016f, 0.01f }, 6)), Vector3.zero);
        tlk.Ball(bristle, new Vector3(-0.01f, -0.15f, -0.11f), new Vector3(0.035f, 0.045f, 0.035f));
        Part(tlk, "Cola", tail);

        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float s = i % 2 == 0 ? 1f : -1f;
            legs[i] = Node("Pata", torso, new Vector3(s * 0.14f, -0.10f, front ? 0.22f : -0.24f));
            var lk = new FurnitureKit(0, null);
            lk.Ball(coat, new Vector3(0f, -0.04f, 0f), new Vector3(0.13f, 0.14f, 0.14f));
            lk.Rod(coat, Vector3.zero, new Vector3(0f, -0.32f, 0f), 0.045f);
            lk.Ball(hoof, new Vector3(0f, -0.34f, 0.015f), new Vector3(0.07f, 0.05f, 0.085f));
            Part(lk, "Pata", legs[i]);
        }
    }
}

// Small round rabbit: grey-brown or sandy fur, long upright ears, white tail puff, strong hind legs, hops when moving.
public sealed class RabbitBody : QuadrupedPreyBody
{
    static readonly Color[] Coats =
    {
        new Color(0.47f, 0.42f, 0.36f),
        new Color(0.73f, 0.61f, 0.45f),
        new Color(0.56f, 0.48f, 0.39f),
    };

    protected override bool Hops => true;
    protected override float StrideLength => 0.42f;
    protected override float HopLiftHeight => 0.16f;
    protected override float DeathCrouch => 0.08f;
    protected override float GrazeHeadPitch => 26f;
    protected override float TailBasePitch => 10f;

    protected override void Build()
    {
        InitRig("Conejo", 0.15f);
        var rng = new System.Random(Spec.Seed);
        var coatColor = Coats[rng.Next(Coats.Length)];
        var coat = Furniture.Tinted(coatColor, Furniture.Weave, 0.25f, 0.05f);
        var belly = Furniture.Tinted(Color.Lerp(coatColor, Color.white, 0.55f), Furniture.Weave, 0.2f, 0.04f);
        var puff = Furniture.Tinted(new Color(0.95f, 0.94f, 0.90f), Furniture.Burlap, 0.3f, 0.04f);
        var nose = Furniture.Plain(new Color(0.82f, 0.54f, 0.54f), 0f, 0.5f);
        var eye = Furniture.Plain(new Color(0.06f, 0.05f, 0.05f), 0f, 0.85f);

        var tk = new FurnitureKit(Spec.Seed, null);
        tk.Ball(coat, new Vector3(0f, 0.01f, -0.02f), new Vector3(0.22f, 0.20f, 0.30f)); // plump rounded body
        tk.Ball(coat, new Vector3(0f, 0.03f, -0.06f), new Vector3(0.24f, 0.22f, 0.22f)); // rounded hindquarters
        tk.Ball(belly, new Vector3(0f, -0.04f, 0.01f), new Vector3(0.15f, 0.10f, 0.20f));
        Part(tk, "Tronco", torso);

        head = Node("Cabeza", torso, new Vector3(0f, 0.08f, 0.13f));
        var hk = new FurnitureKit(Spec.Seed + 1, null);
        hk.Ball(coat, new Vector3(0f, 0.02f, 0.02f), new Vector3(0.14f, 0.13f, 0.16f));
        hk.Ball(nose, new Vector3(0f, 0.01f, 0.10f), new Vector3(0.032f, 0.024f, 0.025f));
        for (int s = -1; s <= 1; s += 2)
        {
            hk.Ball(eye, new Vector3(s * 0.052f, 0.042f, 0.05f), new Vector3(0.026f, 0.026f, 0.022f));
            // Long upright ears with slight backward tilt
            hk.Box(coat, new Vector3(s * 0.036f, 0.145f, -0.02f), new Vector3(0.034f, 0.165f, 0.022f), new Vector3(-12f, s * 10f, -s * 8f));
            hk.Box(nose, new Vector3(s * 0.036f, 0.140f, -0.012f), new Vector3(0.018f, 0.125f, 0.010f), new Vector3(-12f, s * 10f, -s * 8f));
        }
        Part(hk, "Cabeza", head);
        WeaponPoint = Node("Hocico", head, new Vector3(0f, 0.01f, 0.11f));

        tail = Node("Cola", torso, new Vector3(0f, 0.03f, -0.17f));
        var tlk = new FurnitureKit(0, null);
        tlk.Ball(puff, new Vector3(0f, 0.01f, -0.025f), new Vector3(0.085f, 0.085f, 0.085f));
        Part(tlk, "Cola", tail);

        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float s = i % 2 == 0 ? 1f : -1f;
            legs[i] = Node("Pata", torso, new Vector3(s * (front ? 0.065f : 0.085f), -0.02f, front ? 0.09f : -0.08f));
            var lk = new FurnitureKit(0, null);
            if (front)
            {
                lk.Rod(coat, Vector3.zero, new Vector3(0f, -0.11f, 0.01f), 0.022f);
                lk.Ball(coat, new Vector3(0f, -0.115f, 0.02f), new Vector3(0.038f, 0.025f, 0.048f));
            }
            else
            {
                // Stronger muscular hind haunch + longer foot
                lk.Ball(coat, new Vector3(0f, -0.02f, -0.01f), new Vector3(0.085f, 0.11f, 0.12f));
                lk.Rod(coat, new Vector3(0f, -0.05f, -0.02f), new Vector3(0f, -0.115f, 0.04f), 0.028f);
                lk.Ball(coat, new Vector3(0f, -0.118f, 0.045f), new Vector3(0.048f, 0.03f, 0.105f));
            }
            Part(lk, "Pata", legs[i]);
        }
    }
}

// Wild sheep: HerdSheep wool look and scale in darker wilder cream or brown, dark face and legs, curled horns on about half.
public sealed class WildSheepBody : QuadrupedPreyBody
{
    static readonly Vector2[] WoolProfile =
    {
        new Vector2(0.00f, -0.50f),
        new Vector2(0.32f, -0.44f),
        new Vector2(0.47f, -0.24f),
        new Vector2(0.50f,  0.00f),
        new Vector2(0.47f,  0.24f),
        new Vector2(0.32f,  0.44f),
        new Vector2(0.00f,  0.50f),
    };

    static readonly Color[] WoolTones =
    {
        new Color(0.63f, 0.56f, 0.47f), // dark cream
        new Color(0.48f, 0.40f, 0.32f), // warm brown
        new Color(0.37f, 0.32f, 0.28f), // deep mountain brown
    };

    protected override float StrideLength => 0.56f;
    protected override float MaxSwingDeg => 28f;
    protected override float DeathCrouch => 0.24f;
    protected override float GrazeHeadPitch => 42f;

    protected override void Build()
    {
        InitRig("OvejaMontes", HerdTuning.WoolCenterY);
        var rng = new System.Random(Spec.Seed);
        var woolColor = WoolTones[rng.Next(WoolTones.Length)];
        var wool = Furniture.Tinted(woolColor, Furniture.Burlap, 0.45f, 0.04f);
        var darkFace = Furniture.Tinted(new Color(0.19f, 0.17f, 0.16f), Furniture.Weave, 0.35f, 0.08f);
        var earMat = Furniture.Tinted(new Color(0.14f, 0.13f, 0.13f), Furniture.Weave, 0.35f, 0.08f);
        var hornMat = Furniture.Tinted(new Color(0.58f, 0.50f, 0.38f), Furniture.Grain, 0.3f, 0.2f);
        bool horned = rng.Next(2) == 0;

        var tk = new FurnitureKit(Spec.Seed, FurnitureStyle.FromSeed(Spec.Seed));
        var woolMesh = tk.Temp(Lathe(WoolProfile, 12));
        tk.Add(wool, woolMesh, Vector3.zero, Quaternion.Euler(90f, 0f, 0f),
            new Vector3(HerdTuning.WoolScaleXZ * 1.45f, HerdTuning.WoolLengthZ, HerdTuning.WoolHeightY * 1.25f));
        tk.Add(wool, woolMesh, new Vector3(0f, 0.05f, 0.10f), Quaternion.Euler(78f, 0f, 0f),
            new Vector3(HerdTuning.WoolScaleXZ * 1.25f, HerdTuning.WoolLengthZ * 0.65f, HerdTuning.WoolHeightY * 1.15f));
        Part(tk, "Tronco", torso);

        head = Node("Cabeza", torso, new Vector3(0f, 0.08f, 0.36f));
        var hk = new FurnitureKit(Spec.Seed + 1, FurnitureStyle.FromSeed(Spec.Seed));
        var headMesh = hk.Temp(Lathe(WoolProfile, 12));
        hk.Ball(wool, new Vector3(0f, 0.11f, -0.02f), new Vector3(0.16f, 0.12f, 0.16f)); // wool crown
        hk.Add(darkFace, headMesh, new Vector3(0f, 0f, 0.03f), Quaternion.Euler(65f, 0f, 0f),
            new Vector3(0.20f, 0.28f, 0.20f));
        hk.Add(darkFace, headMesh, new Vector3(0f, -0.06f, 0.13f), Quaternion.Euler(75f, 0f, 0f),
            new Vector3(0.13f, 0.16f, 0.13f));
        hk.Box(earMat, new Vector3(-0.12f, 0.03f, -0.02f), new Vector3(0.11f, 0.045f, 0.07f), new Vector3(0f, 15f, -24f));
        hk.Box(earMat, new Vector3(0.12f, 0.03f, -0.02f), new Vector3(0.11f, 0.045f, 0.07f), new Vector3(0f, -15f, 24f));
        if (horned)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var hornPts = new List<Vector3>
                {
                    new Vector3(s * 0.07f, 0.12f, 0.00f),
                    new Vector3(s * 0.13f, 0.15f, -0.07f),
                    new Vector3(s * 0.165f, 0.06f, -0.10f),
                    new Vector3(s * 0.175f, -0.03f, -0.04f),
                    new Vector3(s * 0.17f, 0.00f, 0.02f), // a tight thick curl beside the face, never through it
                };
                hk.Shape(hornMat, hk.Temp(Tube(hornPts, new[] { 0.048f, 0.044f, 0.037f, 0.028f, 0.016f }, 7)), Vector3.zero);
            }
        }
        Part(hk, "Cabeza", head);
        WeaponPoint = Node("Hocico", head, new Vector3(0f, -0.05f, 0.20f));

        tail = Node("Cola", torso, new Vector3(0f, 0.02f, -0.30f));
        var tlk = new FurnitureKit(0, null);
        tlk.Ball(wool, new Vector3(0f, 0f, -0.02f), new Vector3(0.14f, 0.14f, 0.14f));
        Part(tlk, "Cola", tail);

        float legAttachOffset = HerdTuning.LegLength - HerdTuning.WoolCenterY;
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2;
            float s = i % 2 == 0 ? 1f : -1f;
            legs[i] = Node("Pata", torso, new Vector3(s * 0.11f, legAttachOffset, front ? 0.18f : -0.18f));
            var lk = new FurnitureKit(Spec.Seed + i + 17, FurnitureStyle.FromSeed(Spec.Seed));
            lk.Rod(earMat, Vector3.zero, new Vector3(0f, -HerdTuning.LegLength, 0f), HerdTuning.LegRadius);
            Part(lk, "Pata", legs[i]);
        }
    }
}
