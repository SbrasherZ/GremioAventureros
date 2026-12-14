using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// One recipe per furniture type. Origin on the floor, y up, the front (where people stand or sit) towards -z.
// Every random choice comes from the kit, in a fixed order, so a seed always gives the same piece.
public static partial class Furniture
{
    static readonly Color FlameOuter = new Color(1f, 0.48f, 0.12f), FlameInner = new Color(1f, 0.85f, 0.45f);
    public static readonly Color WarmLight = new Color(1f, 0.72f, 0.45f);
    static readonly Color[] BookColors =
    {
        new Color(0.45f, 0.10f, 0.08f), new Color(0.12f, 0.22f, 0.40f), new Color(0.15f, 0.32f, 0.16f),
        new Color(0.55f, 0.38f, 0.16f), new Color(0.30f, 0.18f, 0.10f), new Color(0.58f, 0.52f, 0.40f),
    };
    static readonly Color[] PaperColors = { new Color(0.98f, 0.94f, 0.82f), new Color(0.96f, 0.88f, 0.64f), new Color(1f, 0.98f, 0.93f), new Color(0.88f, 0.76f, 0.58f) };
    static readonly Color[] GlassColors = { new Color(0.14f, 0.34f, 0.14f), new Color(0.38f, 0.20f, 0.07f), new Color(0.45f, 0.55f, 0.52f), new Color(0.26f, 0.12f, 0.32f) };
    static readonly Color[] CrystalColors = { new Color(0.35f, 0.85f, 1f), new Color(0.72f, 0.45f, 1f), new Color(1f, 0.72f, 0.30f), new Color(0.40f, 1f, 0.60f) };
    static readonly Color Linen = new Color(0.80f, 0.70f, 0.52f), Cork = new Color(0.66f, 0.47f, 0.30f), Wax = new Color(0.65f, 0.08f, 0.06f), Leather = new Color(0.30f, 0.18f, 0.10f);

    static Vector2 V(float r, float y) => new Vector2(r, y);
    static readonly Vector3 Up = Vector3.up;

    public static Finish Tinted(Color c, Texture2D texture, float tile, float smooth) => new Finish(MaterialFor(c, 0, Color.black, false, texture, smooth), PbrSets.Tile(texture, tile));
    static Finish Book(int i) => Tinted(BookColors[i], Hide, 0.4f, 0.35f); // leather-bound
    static Finish PaperOf(int i) => Tinted(PaperColors[i], Plaster, 0.5f, 0.05f);
    static Finish Dim(Finish f, Color c) => Tinted(c * 0.6f, Weave, f.Tile, 0.05f);

    static readonly Color PropHealthGlass = new Color(0.76f, 0.14f, 0.16f), PropManaGlass = new Color(0.2f, 0.4f, 0.9f),
        PropVigorGlass = new Color(0.9f, 0.68f, 0.15f), PropAntidoteGlass = new Color(0.16f, 0.62f, 0.28f),
        PropCork = new Color(0.55f, 0.4f, 0.24f), PropCanteenLeather = new Color(0.36f, 0.24f, 0.14f),
        PropCanteenCap = new Color(0.6f, 0.6f, 0.62f), PropBreadCrust = new Color(0.72f, 0.5f, 0.25f);

    // Handheld loaf, canteen or corked potion bottle shared by first-person consumption and NPC hand-to-hand trades.
    public static GameObject BuildConsumableProp(ConsumableKind kind, string name = "Consumible")
    {
        var k = new FurnitureKit(0, null);
        switch (kind)
        {
            case ConsumableKind.Food:
                k.Ball(Plain(PropBreadCrust, 0f, 0.15f), new Vector3(0f, 0.05f, 0f), new Vector3(0.09f, 0.14f, 0.07f));
                break;
            case ConsumableKind.Water:
                k.Ball(Plain(PropCanteenLeather, 0f, 0.3f), new Vector3(0f, 0.03f, 0f), new Vector3(0.1f, 0.13f, 0.055f));
                k.Rod(Plain(PropCanteenCap, 0.6f, 0.5f), new Vector3(0f, 0.09f, 0f), new Vector3(0f, 0.12f, 0f), 0.012f);
                break;
            default:
                Color glass = kind == ConsumableKind.ManaPotion ? PropManaGlass : kind == ConsumableKind.VigorPotion ? PropVigorGlass
                    : kind == ConsumableKind.Antidote ? PropAntidoteGlass : PropHealthGlass;
                k.Rod(Plain(glass, 0f, 0.8f), new Vector3(0f, -0.02f, 0f), new Vector3(0f, 0.055f, 0f), 0.024f);
                k.Rod(Plain(glass, 0f, 0.8f), new Vector3(0f, 0.055f, 0f), new Vector3(0f, 0.1f, 0f), 0.009f);
                k.Ball(Plain(PropCork), new Vector3(0f, 0.105f, 0f), new Vector3(0.02f, 0.02f, 0.02f));
                break;
        }
        return k.Build(name);
    }

    // ---------- Shared parts ----------

    // One leg mesh per piece so its legs match: square legs taper, turned legs chain two to four mouldings.
    static Mesh LegMesh(FurnitureKit k, float height, float thick)
    {
        if (k.S.Legs != 1)
        {
            float taper = k.S.Legs == 0 ? 0.72f : 1f, r = thick * 0.7071f; // a 4-sided lathe: the radius is half the diagonal
            return k.Temp(Lathe(new[] { V(r * taper, 0), V(r, height) }, 4, true));
        }
        float h = thick / 2;
        var p = new List<Vector2> { V(h * 0.8f, 0), V(h, height * 0.04f) };
        float y = height * 0.04f, top = height * 0.8f;
        int mouldings = k.Int(2, 4);
        float step = (top - y) / mouldings;
        for (int i = 0; i < mouldings; i++)
        {
            switch (k.Int(0, 3))
            {
                case 0: p.Add(V(h * 1.25f, y + step * 0.5f)); p.Add(V(h * 0.75f, y + step * 0.92f)); break; // bulb
                case 1: p.Add(V(h * 0.7f, y + step * 0.3f)); p.Add(V(h * 1.15f, y + step * 0.42f)); p.Add(V(h * 1.15f, y + step * 0.58f)); p.Add(V(h * 0.7f, y + step * 0.7f)); break; // ring
                case 2: p.Add(V(h * 0.55f, y + step * 0.5f)); break; // neck
                default: p.Add(V(h * 0.7f, y + step * 0.9f)); break; // taper
            }
            y += step;
            p.Add(V(h * 0.85f, y));
        }
        p.Add(V(h, top + 0.01f));
        p.Add(V(h, height));
        return k.Temp(Lathe(p, 10));
    }

    // A row of small raised motifs on a surface that faces -z: diamonds, beads or flutes.
    static void Carving(FurnitureKit k, Vector3 center, float length, float height)
    {
        int motif = k.Int(0, 2), n = Mathf.Max(1, Mathf.FloorToInt(length / (height * 1.6f)));
        for (int i = 0; i < n; i++)
        {
            var at = center + new Vector3(-length / 2 + (i + 0.5f) * length / n, 0, 0);
            if (motif == 0) k.Box(k.S.DarkWood, at, new Vector3(height * 0.7f, height * 0.7f, 0.01f), new Vector3(0, 0, 45));
            else if (motif == 1) k.Ball(k.S.DarkWood, at, new Vector3(height * 0.6f, height * 0.6f, 0.02f));
            else k.Box(k.S.DarkWood, at, new Vector3(height * 0.22f, height, 0.012f));
        }
    }

    static void Flame(FurnitureKit k, Vector3 at, float size)
    {
        k.Ball(Glow(FlameOuter, 1.6f), at, new Vector3(size, size * 2.2f, size));
        k.Ball(Glow(FlameInner, 1.8f), at - Up * size * 0.25f, new Vector3(size * 0.55f, size * 1.2f, size * 0.55f));
    }

    static void Fire(FurnitureKit k, Vector3 at, float size, int flames)
    {
        for (int i = 0; i < flames; i++)
        {
            float s = size * k.Range(0.6f, 1.1f);
            Flame(k, at + new Vector3(k.Range(-size, size) * 0.7f, s * 0.9f, k.Range(-size, size) * 0.7f), s);
        }
    }

    static Mesh torchFlameMesh, torchSparkMesh;

    static Mesh TorchFlameMesh()
    {
        if (torchFlameMesh) return torchFlameMesh;
        var m = new Mesh { name = "TorchFlameParticle" };
        m.vertices = new[]
        {
            new Vector3(0f, -0.35f, 0f),
            new Vector3(0.32f, 0f, 0f),
            new Vector3(0f, 0f, 0.32f),
            new Vector3(-0.32f, 0f, 0f),
            new Vector3(0f, 0f, -0.32f),
            new Vector3(0f, 0.85f, 0f),
        };
        m.triangles = new[]
        {
            0, 2, 1,  0, 3, 2,  0, 4, 3,  0, 1, 4,
            5, 1, 2,  5, 2, 3,  5, 3, 4,  5, 4, 1,
        };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return torchFlameMesh = m;
    }

    static Mesh TorchSparkMesh()
    {
        if (torchSparkMesh) return torchSparkMesh;
        var m = new Mesh { name = "TorchSparkParticle" };
        const float H = 0.5f;
        m.vertices = new[]
        {
            new Vector3(-H, -H, -H), new Vector3(H, -H, -H), new Vector3(H, H, -H), new Vector3(-H, H, -H),
            new Vector3(-H, -H, H),  new Vector3(H, -H, H),  new Vector3(H, H, H),  new Vector3(-H, H, H),
        };
        m.triangles = new[]
        {
            0, 2, 1, 0, 3, 2,  1, 6, 5, 1, 2, 6,
            5, 7, 4, 5, 6, 7,  4, 3, 0, 4, 7, 3,
            3, 6, 2, 3, 7, 6,  4, 1, 5, 4, 0, 1,
        };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return torchSparkMesh = m;
    }

    static ParticleSystem AddTorchParticleLayer(Transform parent, string name, Mesh mesh, Color color, float glow,
        float rate, float minLife, float maxLife, float minSpeed, float maxSpeed, float minSize, float maxSize,
        float gravity, float radius, float noiseStrength)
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
        main.maxParticles = 48;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.65f), new Keyframe(0.22f, 1f), new Keyframe(1f, 0f)));
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = noiseStrength;
        noise.frequency = 2.4f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = mesh;
        r.sharedMaterial = MaterialFor(color, 0f, color * glow, false);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        go.SetActive(true);
        return ps;
    }

    public static GameObject BuildHandheldTorch(string name = "AntorchaMano", float scale = 1f, bool lit = true)
    {
        var k = new FurnitureKit(0, null);
        var gripWood = Plain(new Color(0.28f, 0.17f, 0.09f), 0f, 0.25f);
        var ironBand = Plain(new Color(0.24f, 0.24f, 0.27f), 0.75f, 0.45f);
        var charHead = Plain(new Color(0.11f, 0.09f, 0.08f), 0f, 0.10f);
        k.Rod(gripWood, new Vector3(0, -0.09f * scale, 0), new Vector3(0, 0.24f * scale, 0), 0.015f * scale);
        k.Ball(ironBand, new Vector3(0, -0.095f * scale, 0), new Vector3(0.038f, 0.022f, 0.038f) * scale);
        k.Rod(ironBand, new Vector3(0, 0.185f * scale, 0), new Vector3(0, 0.245f * scale, 0), 0.021f * scale);
        k.Shape(ironBand, k.Temp(Lathe(new[] { V(0.02f * scale, 0.23f * scale), V(0.036f * scale, 0.275f * scale) }, 8)), Vector3.zero);
        k.Ball(charHead, new Vector3(0, 0.265f * scale, 0), new Vector3(0.048f, 0.062f, 0.048f) * scale);
        if (lit)
        {
            k.Ball(Glow(new Color(0.85f, 0.22f, 0.05f), 1.6f), new Vector3(0, 0.285f * scale, 0), new Vector3(0.044f, 0.044f, 0.044f) * scale);
            Flame(k, new Vector3(0, 0.308f * scale, 0), 0.028f * scale);
        }
        var root = k.Build(name);
        if (lit)
        {
            var fireFx = new GameObject("EfectoFuego");
            fireFx.transform.SetParent(root.transform, false);
            fireFx.transform.localPosition = new Vector3(0f, 0.295f * scale, 0f);
            AddTorchParticleLayer(fireFx.transform, "Llamas", TorchFlameMesh(), FlameOuter, 2.0f,
                24f, 0.24f, 0.44f, 0.14f * scale, 0.30f * scale, 0.045f * scale, 0.075f * scale, -0.35f, 0.020f * scale, 0.14f * scale);
            AddTorchParticleLayer(fireFx.transform, "Chispas", TorchSparkMesh(), FlameInner, 2.5f,
                10f, 0.42f, 0.80f, 0.22f * scale, 0.48f * scale, 0.009f * scale, 0.017f * scale, -0.45f, 0.024f * scale, 0.24f * scale);
        }
        return root;
    }

    static void Candle(FurnitureKit k, Vector3 at, float height)
    {
        k.Rod(k.S.Candle, at, at + Up * height, 0.02f);
        Flame(k, at + Up * (height + 0.03f), 0.022f);
    }

    static void Mug(FurnitureKit k, Vector3 at)
    {
        var f = k.Chance(0.6f) ? k.S.Wood : k.S.Metal;
        k.Shape(f, k.Temp(Lathe(new[] { V(0.034f, 0), V(0.04f, 0.006f), V(0.04f, 0.1f), V(0.036f, 0.11f) }, 10)), at);
        k.Shape(k.S.Soot, k.Temp(Lathe(new[] { V(0.033f, 0.1f), V(0.033f, 0.112f) }, 10)), at); // the drink, seen from above
        k.Box(f, at + new Vector3(0.05f, 0.055f, 0), new Vector3(0.016f, 0.065f, 0.025f));
    }

    static void Bottle(FurnitureKit k, Vector3 at, float scale)
    {
        var glass = Plain(GlassColors[k.Int(0, GlassColors.Length - 1)], 0, 0.85f);
        k.Shape(glass, k.Temp(Lathe(new[] { V(0.03f, 0), V(0.036f, 0.01f), V(0.036f, 0.16f), V(0.014f, 0.21f), V(0.012f, 0.27f), V(0.015f, 0.28f) }, 10)), at, default, scale);
        k.Rod(Plain(Cork), at + Up * 0.27f * scale, at + Up * 0.3f * scale, 0.011f * scale);
    }

    // The guild's shield: dyed field, metal rim and a charge, facing -z.
    static readonly Vector2[] ShieldOutline =
        { V(-0.5f, 0.55f), V(0.5f, 0.55f), V(0.5f, 0.1f), V(0.42f, -0.2f), V(0.25f, -0.45f), V(0, -0.6f), V(-0.25f, -0.45f), V(-0.42f, -0.2f), V(-0.5f, 0.1f) };

    static void Emblem(FurnitureKit k, Vector3 at, float size)
    {
        if (k.S.Crest != null)
        {
            k.Chance(0.5f); k.Int(0, 3); // the rolls Charge takes, so the rest of the piece stays the same
            CrestEmblem(k, at, size);
            return;
        }
        var outline = new Vector2[ShieldOutline.Length];
        var rim = new Vector2[ShieldOutline.Length];
        for (int i = 0; i < outline.Length; i++) { outline[i] = ShieldOutline[i] * size; rim[i] = ShieldOutline[i] * size * 1.1f; }
        k.Shape(k.S.Metal, k.Temp(Extrude(rim, 0.012f)), at + new Vector3(0, 0, 0.008f));
        k.Shape(k.S.Painted, k.Temp(Extrude(outline, 0.012f)), at + new Vector3(0, 0, -0.004f));
        Charge(k, at + new Vector3(0, size * 0.02f, -0.02f), size * 0.55f);
    }

    internal static void HallEmblem(FurnitureKit k, float size) => Emblem(k, Vector3.zero, size);

    // A heraldic charge on a surface facing -z: diamond, crossed swords, star or ring.
    static void Charge(FurnitureKit k, Vector3 at, float size)
    {
        var f = k.Chance(0.5f) ? k.S.Trim : k.S.Metal;
        switch (k.Int(0, 3))
        {
            case 0:
                k.Box(f, at, new Vector3(size * 0.6f, size * 0.6f, 0.006f), new Vector3(0, 0, 45));
                break;
            case 1:
                foreach (float a in new[] { -38f, 38f })
                {
                    var q = Quaternion.Euler(0, 0, a);
                    k.Box(f, at + q * new Vector3(0, size * 0.1f, 0), new Vector3(size * 0.1f, size * 1.3f, 0.006f), new Vector3(0, 0, a));
                    k.Box(f, at + q * new Vector3(0, -size * 0.35f, -0.002f), new Vector3(size * 0.38f, size * 0.07f, 0.008f), new Vector3(0, 0, a));
                }
                break;
            case 2:
                k.Box(f, at, new Vector3(size * 0.55f, size * 0.55f, 0.006f));
                k.Box(f, at, new Vector3(size * 0.55f, size * 0.55f, 0.006f), new Vector3(0, 0, 45));
                break;
            default:
                k.Shape(f, k.Temp(Ring(size * 0.4f, size * 0.06f, 20)), at);
                k.Ball(f, at, new Vector3(size * 0.3f, size * 0.3f, 0.01f));
                break;
        }
    }

    // ---------- Tables, chairs and benches ----------

    // Seated too: the Boss's desk is one, and the player may set chairs by any table.
    static void Table(FurnitureKit k) => TableAt(k, k.Range(1.2f, 1.8f), k.Range(0.78f, 1.0f), true, seated: true);

    // Free height under a seated table's apron: the highest seat (0.47 m), its cushion and a seated thigh (~0.14 m, to be
    // measured on the bodies) pass under it. A thinner apron than MinApron is left out.
    const float SeatedKneeRoom = 0.66f, MinApron = 0.04f;

    // Returns the height of the top so callers can set things on it. seated: chairs or benches go round it (knee room).
    static float TableAt(FurnitureKit k, float length, float width, bool mayBeRound, bool seated = false)
    {
        var s = k.S;
        float height = k.Range(0.74f, 0.79f), top = k.Range(0.045f, 0.06f) * s.Heft, legH = height - top;
        if (mayBeRound && k.Chance(0.2f))
        {
            float radius = Mathf.Min(length, width + 0.2f) / 2;
            k.Shape(s.Wood, k.Temp(Lathe(new[] { V(radius, legH), V(radius, height) }, 24)), Vector3.zero);
            k.Shape(s.Wood, k.Temp(Lathe(new[] { V(0.1f, 0.06f), V(0.07f, 0.25f), V(0.09f, 0.4f), V(0.055f, legH - 0.1f), V(0.12f, legH) }, 12)), Vector3.zero);
            for (int i = 0; i < 4; i++)
                k.Box(s.DarkWood, Quaternion.Euler(0, 45 + 90 * i, 0) * new Vector3(0.24f, 0.05f, 0), new Vector3(0.5f, 0.1f, 0.08f), new Vector3(0, 45 + 90 * i, 0));
            return height;
        }
        int boards = k.Int(2, 5);
        for (int i = 0; i < boards; i++)
            k.Box(s.Wood, new Vector3(0, height - top / 2, -width / 2 + (i + 0.5f) * width / boards), new Vector3(length, top, width / boards - 0.004f));
        float inset = k.Range(0.06f, 0.12f), thick = k.Range(0.065f, 0.085f) * s.Heft * (s.Legs == 2 ? 1.3f : 1);
        float lx = length / 2 - inset - thick / 2, lz = width / 2 - inset - thick / 2;
        if (s.Legs == 2 && k.Chance(0.6f))
        {
            // Trestles: a foot, a post and a cleat at each end, tied by a long stretcher.
            foreach (float x in new[] { -lx, lx })
            {
                k.Box(s.DarkWood, new Vector3(x, 0.04f, 0), new Vector3(thick * 1.2f, 0.08f, width * 0.8f));
                k.Box(s.Wood, new Vector3(x, legH / 2, 0), new Vector3(thick, legH - 0.1f, thick * 1.6f));
                k.Box(s.DarkWood, new Vector3(x, legH - 0.03f, 0), new Vector3(thick * 1.1f, 0.06f, width * 0.85f));
            }
            k.Box(s.DarkWood, new Vector3(0, legH * 0.4f, 0), new Vector3(2 * lx, 0.07f, 0.05f));
        }
        else
        {
            var leg = LegMesh(k, legH, thick);
            var xs = length > 1.6f ? new[] { -lx, 0, lx } : new[] { -lx, lx };
            foreach (float x in xs)
                foreach (float z in new[] { -lz, lz })
                    k.Shape(s.Wood, leg, new Vector3(x, 0, z), new Vector3(0, 45, 0));
            float apron = k.Chance(0.75f) ? k.Range(0.07f, 0.12f) : 0f;
            if (seated) apron = Mathf.Min(apron, legH - SeatedKneeRoom);
            if (apron >= MinApron)
            {
                float y = legH - apron / 2;
                k.Box(s.Wood, new Vector3(0, y, -lz), new Vector3(2 * lx, apron, 0.025f));
                k.Box(s.Wood, new Vector3(0, y, lz), new Vector3(2 * lx, apron, 0.025f));
                k.Box(s.Wood, new Vector3(-lx, y, 0), new Vector3(0.025f, apron, 2 * lz));
                k.Box(s.Wood, new Vector3(lx, y, 0), new Vector3(0.025f, apron, 2 * lz));
                if (k.Chance(0.5f)) Carving(k, new Vector3(0, y, -lz - 0.014f), 2 * lx - 0.15f, apron * 0.5f);
            }
            if (k.Chance(0.5f))
            {
                float y = k.Range(0.12f, 0.2f);
                k.Box(s.Wood, new Vector3(-lx, y, 0), new Vector3(0.035f, 0.035f, 2 * lz));
                k.Box(s.Wood, new Vector3(lx, y, 0), new Vector3(0.035f, 0.035f, 2 * lz));
                k.Box(s.Wood, new Vector3(0, y, 0), new Vector3(2 * lx, 0.035f, 0.035f));
            }
        }
        if (s.Studded)
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                {
                    k.Box(s.Metal, new Vector3(x * (length / 2 - 0.06f), height - top / 2, z * (width / 2 + 0.003f)), new Vector3(0.12f, top + 0.008f, 0.006f));
                    k.Box(s.Metal, new Vector3(x * (length / 2 + 0.003f), height - top / 2, z * (width / 2 - 0.06f)), new Vector3(0.006f, top + 0.008f, 0.12f));
                }
        return height;
    }

    // The Table building: a table with matching chairs or benches around it and a few things on top.
    static void TableSet(FurnitureKit k)
    {
        float length = k.Range(1.2f, 1.75f), width = k.Range(0.8f, 0.95f);
        float height = TableAt(k, length, width, false, seated: true);
        bool benches = k.Chance(0.4f);
        var chair = Design(k, false);
        var bench = Bench(k, length, false);
        foreach (int side in new[] { -1, 1 })
        {
            float yaw = side < 0 ? 180 : 0; // seats on -z face +z, and the other way round
            if (benches)
            {
                k.Push(new Vector3(k.Range(-0.05f, 0.05f), 0, side * (width / 2 + bench.Depth / 2 + 0.1f)), yaw);
                k.BeginPiece(Seat.BenchPiece);
                BenchAt(k, bench, table: true); // slides out from the table like a chair, while nobody sits on it
                k.EndPiece();
                k.Pop();
                continue;
            }
            int seats = length > 1.45f ? 2 : 1;
            for (int i = 0; i < seats; i++)
            {
                float x = seats == 1 ? 0 : (i - 0.5f) * length / 2;
                k.Push(new Vector3(x + k.Range(-0.06f, 0.06f), 0, side * (width / 2 + k.Range(0.18f, 0.3f))), yaw + k.Range(-10f, 10f));
                k.BeginPiece("Silla");
                ChairAt(k, chair, table: true);
                k.EndPiece();
                k.Pop();
            }
        }
        if (!benches)
            foreach (int end in new[] { -1, 1 })
                if (k.Chance(0.35f))
                {
                    k.Push(new Vector3(end * (length / 2 + 0.26f), 0, k.Range(-0.05f, 0.05f)), end * 90 + k.Range(-10f, 10f));
                    k.BeginPiece("Silla");
                    ChairAt(k, chair, table: true);
                    k.EndPiece();
                    k.Pop();
                }
        Clutter(k, length / 2 - 0.15f, width / 2 - 0.12f, height);
    }

    static void Clutter(FurnitureKit k, float halfX, float halfZ, float y)
    {
        int mugs = k.Int(0, 3);
        for (int i = 0; i < mugs; i++) Mug(k, new Vector3(k.Range(-halfX, halfX), y, k.Range(-halfZ, halfZ)));
        if (k.Chance(0.5f))
        {
            var at = new Vector3(k.Range(-halfX, halfX) * 0.5f, y, k.Range(-halfZ, halfZ) * 0.5f);
            k.Shape(k.S.Metal, k.Temp(Lathe(new[] { V(0.06f, 0), V(0.07f, 0.01f), V(0.02f, 0.02f), V(0.02f, 0.03f) }, 10)), at);
            Candle(k, at + Up * 0.03f, k.Range(0.06f, 0.14f));
        }
        if (k.Chance(0.4f)) k.Shape(k.S.Wood, k.Temp(Lathe(new[] { V(0.1f, 0), V(0.13f, 0.02f) }, 14)), new Vector3(k.Range(-halfX, halfX), y, k.Range(-halfZ, halfZ)));
    }

    sealed class ChairShape
    {
        public float Seat, Height, Back, Thick, Rake;
        public int BackType, Rails, Legs;
        public bool Stool, Round, Cushion, Stretchers;
        public Mesh Leg;
    }

    // backed: never a stool (the Boss office's visitor chairs).
    static void Chair(FurnitureKit k, bool backed = false)
    {
        var d = Design(k, false);
        if (backed) d.Stool = false;
        ChairAt(k, d);
    }

    static ChairShape Design(FurnitureKit k, bool barStool)
    {
        var d = new ChairShape
        {
            Stool = barStool || k.Chance(0.3f),
            Seat = k.Range(0.4f, 0.47f),
            Height = barStool ? k.Range(0.68f, 0.76f) : k.Range(0.43f, 0.47f),
            Back = k.Range(0.38f, 0.55f),
            Thick = k.Range(0.035f, 0.045f) * k.S.Heft,
            Rake = k.Range(0.03f, 0.08f),
            BackType = k.Int(0, 2),
            Rails = k.Int(2, 4),
            Legs = k.Chance(0.5f) ? 3 : 4,
            Round = k.Chance(0.6f),
            Cushion = k.Chance(0.3f),
            Stretchers = k.Chance(0.6f),
        };
        d.Leg = LegMesh(k, d.Height - 0.035f, d.Thick);
        return d;
    }

    // table: the chair slides out from its table to sit (its own piece, FurnitureKit.BeginPiece).
    static void ChairAt(FurnitureKit k, ChairShape d, bool table = false)
    {
        var s = k.S;
        float h = d.Height, t = d.Thick, half = d.Seat / 2;
        if (d.Stool)
        {
            float r = half * 0.9f;
            if (d.Round) k.Shape(s.Wood, k.Temp(Lathe(new[] { V(r, h - 0.04f), V(r, h) }, 16)), Vector3.zero);
            else k.Box(s.Wood, new Vector3(0, h - 0.02f, 0), new Vector3(2 * r, 0.04f, 2 * r));
            var feet = new List<Vector3>();
            for (int i = 0; i < d.Legs; i++)
            {
                float a = 2 * Mathf.PI * (i + 0.5f) / d.Legs;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                feet.Add(dir * r * 1.1f);
                k.Rod(s.Wood, dir * r * 1.1f, dir * r * 0.65f + Up * (h - 0.04f), t / 2);
            }
            float ring = h * 0.35f, at = Mathf.Lerp(1.1f, 0.65f, ring / (h - 0.04f));
            for (int i = 0; i < d.Legs; i++)
                k.Rod(s.Wood, feet[i] / 1.1f * at + Up * ring, feet[(i + 1) % d.Legs] / 1.1f * at + Up * ring, t * 0.3f);
            if (d.Cushion) k.Shape(s.Cloth, k.Temp(Lathe(new[] { V(r * 0.9f, h), V(r * 0.85f, h + 0.04f) }, 16)), Vector3.zero);
            k.Seat(new Vector3(0, h + (d.Cushion ? 0.04f : 0f), r), table); // no back: the rear edge
            return;
        }
        k.Box(s.Wood, new Vector3(0, h - 0.0175f, 0), new Vector3(d.Seat, 0.035f, d.Seat));
        float lx = half - t / 2 - 0.01f, back = half - t / 2;
        foreach (float x in new[] { -lx, lx })
        {
            k.Shape(s.Wood, d.Leg, new Vector3(x, 0, -back), new Vector3(0, 45, 0));
            k.Beam(s.Wood, new Vector3(x, 0, back), new Vector3(x, h + d.Back, back + d.Rake), t, t);
        }
        float Z(float y) => back + d.Rake * y / (h + d.Back);
        float topY = h + d.Back - 0.05f, lowY = h + 0.08f;
        k.Box(s.Wood, new Vector3(0, topY, Z(topY)), new Vector3(2 * lx, 0.08f, 0.025f));
        if (d.BackType == 0)
            for (int i = 0; i < d.Rails; i++)
            {
                float x = -lx + (i + 1) * 2 * lx / (d.Rails + 1);
                k.Beam(s.Wood, new Vector3(x, lowY, Z(lowY)), new Vector3(x, topY, Z(topY)), 0.045f, 0.016f);
            }
        else if (d.BackType == 1)
            for (int i = 0; i < d.Rails; i++)
            {
                float y = lowY + i * (topY - lowY) / d.Rails;
                k.Box(s.Wood, new Vector3(0, y, Z(y)), new Vector3(2 * lx, 0.04f, 0.02f));
            }
        else
        {
            float y = (lowY + topY) / 2;
            k.Box(s.Wood, new Vector3(0, y, Z(y)), new Vector3(2 * lx - 0.04f, topY - lowY - 0.06f, 0.02f));
            k.Box(s.DarkWood, new Vector3(0, y + 0.03f, Z(y) - 0.012f), new Vector3(0.06f, 0.06f, 0.006f), new Vector3(0, 0, 45));
        }
        if (d.Stretchers)
        {
            k.Box(s.Wood, new Vector3(-lx, 0.15f, 0), new Vector3(0.025f, 0.025f, 2 * back));
            k.Box(s.Wood, new Vector3(lx, 0.15f, 0), new Vector3(0.025f, 0.025f, 2 * back));
            k.Box(s.Wood, new Vector3(0, 0.22f, -back), new Vector3(2 * lx, 0.025f, 0.025f));
        }
        if (d.Cushion) k.Box(s.Cloth, new Vector3(0, h + 0.022f, -0.01f), new Vector3(d.Seat - 0.05f, 0.045f, d.Seat - 0.06f));
        k.Seat(new Vector3(0, h + (d.Cushion ? 0.045f : 0f), Z(h) - t / 2), table);
    }

    // Small throne for the Boss's office: wider and taller than a Chair, with armrests, guild-cloth cushion and high carved back carrying the emblem.
    static void BossChair(FurnitureKit k)
    {
        var s = k.S;
        float seatW = k.Range(0.56f, 0.64f), seatD = k.Range(0.50f, 0.56f), seatH = k.Range(0.46f, 0.50f);
        float backH = k.Range(0.76f, 0.92f), t = k.Range(0.045f, 0.055f) * s.Heft, rake = k.Range(0.03f, 0.06f);
        float armH = seatH + k.Range(0.22f, 0.26f);
        var leg = LegMesh(k, seatH - 0.04f, t);

        // Seat frame
        k.Box(s.DarkWood, new Vector3(0, seatH - 0.025f, 0), new Vector3(seatW, 0.05f, seatD));
        float lx = seatW / 2 - t / 2 - 0.01f, frontZ = -seatD / 2 + t / 2 + 0.01f, backZ = seatD / 2 - t / 2;
        float totalBackY = seatH + backH;
        float Z(float y) => backZ + rake * y / totalBackY;

        foreach (float x in new[] { -lx, lx })
        {
            k.Shape(s.DarkWood, leg, new Vector3(x, 0, frontZ), new Vector3(0, 45, 0));
            k.Beam(s.DarkWood, new Vector3(x, 0, backZ), new Vector3(x, totalBackY, Z(totalBackY)), t, t);
            // Turned/carved finial atop each back upright
            k.Ball(s.Studded ? s.Metal : s.DarkWood, new Vector3(x, totalBackY + 0.035f, Z(totalBackY)), Vector3.one * (t * 1.15f));
            // Armrest post and shaped rail
            float armPostZ = frontZ + 0.03f;
            k.Box(s.DarkWood, new Vector3(x, (seatH + armH - 0.02f) / 2, armPostZ), new Vector3(t * 0.85f, armH - seatH - 0.02f, t * 0.85f));
            float backArmZ = Z(armH);
            k.Box(s.Wood, new Vector3(x, armH, (armPostZ + backArmZ) / 2), new Vector3(t * 1.25f, 0.038f, backArmZ - armPostZ + 0.08f));
        }

        // Stretchers
        k.Box(s.DarkWood, new Vector3(-lx, 0.14f, (frontZ + backZ) / 2), new Vector3(0.03f, 0.03f, backZ - frontZ));
        k.Box(s.DarkWood, new Vector3(lx, 0.14f, (frontZ + backZ) / 2), new Vector3(0.03f, 0.03f, backZ - frontZ));
        k.Box(s.DarkWood, new Vector3(0, 0.22f, frontZ), new Vector3(2 * lx, 0.03f, 0.03f));
        k.Box(s.DarkWood, new Vector3(0, 0.14f, backZ), new Vector3(2 * lx, 0.03f, 0.03f));

        // Guild-cloth cushion and trim on the seat
        k.Box(s.Cloth, new Vector3(0, seatH + 0.03f, -0.01f), new Vector3(seatW - 0.08f, 0.06f, seatD - 0.08f));
        k.Box(s.Trim, new Vector3(0, seatH + 0.005f, -seatD / 2 + 0.042f), new Vector3(seatW - 0.08f, 0.014f, 0.012f));

        // High carved back with upholstered lower pad, crest rail and guild emblem
        float topY = totalBackY - 0.06f, lowY = seatH + 0.08f, midY = (lowY + topY) / 2;
        k.Box(s.DarkWood, new Vector3(0, topY, Z(topY)), new Vector3(2 * lx + 0.02f, 0.12f, 0.045f));
        k.Box(s.DarkWood, new Vector3(0, topY + 0.075f, Z(topY + 0.07f)), new Vector3(seatW * 0.55f, 0.05f, 0.04f));
        Carving(k, new Vector3(0, topY, Z(topY) - 0.025f), 2 * lx - 0.12f, 0.055f);
        k.Box(s.Wood, new Vector3(0, midY, Z(midY)), new Vector3(2 * lx - 0.04f, topY - lowY - 0.08f, 0.026f));
        k.Box(s.Cloth, new Vector3(0, seatH + backH * 0.32f, Z(seatH + backH * 0.32f) - 0.02f), new Vector3(2 * lx - 0.12f, backH * 0.36f, 0.028f));
        float emblemY = seatH + backH * 0.68f;
        Emblem(k, new Vector3(0, emblemY, Z(emblemY) - 0.024f), 0.22f);
        k.Seat(new Vector3(0, seatH + 0.06f, Z(seatH) - 0.035f)); // on the cushion, against the back's pad
    }

    sealed class BenchShape
    {
        public float Length, Depth, Height, Top;
        public bool Slabs, Back;
        public int Boards;
    }

    static void Bench(FurnitureKit k) => BenchAt(k, Bench(k, k.Range(1.2f, 2.2f), k.Chance(0.4f)));

    static BenchShape Bench(FurnitureKit k, float length, bool back) => new BenchShape
    {
        Length = length,
        Depth = k.Range(0.3f, 0.38f),
        Height = k.Range(0.43f, 0.47f),
        Top = 0.05f * k.S.Heft,
        Slabs = k.Chance(0.5f),
        Back = back,
        Boards = k.Int(1, 2),
    };

    const float BenchSeatWidth = 0.6f; // m of bench each sitter takes

    // table: at a table, its own piece that slides out to sit (FurnitureKit.BeginPiece).
    static void BenchAt(FurnitureKit k, BenchShape d, bool table = false)
    {
        var s = k.S;
        float h = d.Height, l = d.Length, w = d.Depth;
        for (int i = 0; i < d.Boards; i++)
            k.Box(s.Wood, new Vector3(0, h - d.Top / 2, -w / 2 + (i + 0.5f) * w / d.Boards), new Vector3(l, d.Top, w / d.Boards - 0.004f));
        float ex = l / 2 - 0.14f;
        if (d.Slabs)
        {
            foreach (float x in new[] { -ex, ex })
            {
                k.Box(s.Wood, new Vector3(x, (h - d.Top) / 2, 0), new Vector3(0.05f * s.Heft, h - d.Top, w * 0.9f));
                k.Box(s.DarkWood, new Vector3(x, 0.03f, 0), new Vector3(0.07f * s.Heft, 0.06f, w * 0.95f));
            }
            k.Box(s.DarkWood, new Vector3(0, 0.16f, 0), new Vector3(2 * ex, 0.07f, 0.03f));
        }
        else
        {
            var xs = l > 1.6f ? new[] { -ex, 0, ex } : new[] { -ex, ex };
            foreach (float x in xs)
                foreach (float z in new[] { -1f, 1f })
                    k.Rod(s.Wood, new Vector3(x * 1.03f, 0, z * w * 0.55f), new Vector3(x, h - d.Top, z * (w / 2 - 0.06f)), 0.025f * s.Heft);
        }
        int n = Mathf.Max(1, Mathf.FloorToInt(l / BenchSeatWidth));
        for (int i = 0; i < n; i++) k.Seat(new Vector3(-l / 2 + (i + 0.5f) * l / n, h, w / 2 - 0.01f), table);
        if (!d.Back) return;
        foreach (float x in new[] { -ex, ex })
            k.Beam(s.Wood, new Vector3(x, h - d.Top, w / 2 - 0.03f), new Vector3(x, h + 0.42f, w / 2 + 0.05f), 0.05f, 0.04f);
        foreach (float y in new[] { h + 0.2f, h + 0.36f })
            k.Box(s.Wood, new Vector3(0, y, w / 2 - 0.03f + 0.08f * (y - h + d.Top) / (0.42f + d.Top)), new Vector3(l - 0.12f, 0.08f, 0.025f));
    }

    // ---------- Reception and tavern ----------

    static void Counter(FurnitureKit k, float width = 0)
    {
        var s = k.S;
        float length = width > 0 ? width * k.Range(0.8f, 1f) : k.Range(4.8f, 6f), depth = k.Range(0.78f, 0.88f), height = k.Range(1.02f, 1.1f), top = 0.06f * s.Heft;
        var topFinish = k.Chance(0.35f) ? s.Stone : s.DarkWood;
        float front = -depth / 2 + 0.09f, frameZ = front - 0.015f;
        k.Box(s.DarkWood, new Vector3(0, 0.06f, 0.01f), new Vector3(length - 0.02f, 0.12f, depth - 0.1f));
        k.Box(s.Wood, new Vector3(0, height / 2, 0.03f), new Vector3(length - 0.06f, height - 0.02f, depth - 0.12f));
        int panels = k.Int(3, 6), motif = k.Int(0, 3);
        panels = Mathf.Min(panels, Mathf.FloorToInt(length / 0.6f)); // the short shop counter keeps panels at least 0.6 m wide
        float pw = (length - 0.06f) / panels, mid = height / 2 + 0.035f;
        k.Box(s.DarkWood, new Vector3(0, 0.17f, frameZ), new Vector3(length - 0.06f, 0.1f, 0.03f));
        k.Box(s.DarkWood, new Vector3(0, height - 0.1f, frameZ), new Vector3(length - 0.06f, 0.1f, 0.03f));
        for (int i = 0; i <= panels; i++)
            k.Box(s.DarkWood, new Vector3(-length / 2 + 0.03f + i * pw, mid, frameZ), new Vector3(0.08f, height - 0.37f, 0.03f));
        for (int i = 0; i < panels; i++)
        {
            float cx = -length / 2 + 0.03f + (i + 0.5f) * pw;
            k.Box(s.Wood, new Vector3(cx, mid, front - 0.008f), new Vector3(pw - 0.14f, height - 0.5f, 0.016f));
            var at = new Vector3(cx, mid, front - 0.02f);
            if (motif == 0) k.Box(s.DarkWood, at, new Vector3(0.14f, 0.14f, 0.012f), new Vector3(0, 0, 45));
            else if (motif == 1) k.Ball(s.DarkWood, at, new Vector3(0.16f, 0.16f, 0.024f));
            else if (motif == 2)
            {
                k.Box(s.DarkWood, at, new Vector3(pw - 0.3f, 0.03f, 0.012f));
                k.Box(s.DarkWood, at, new Vector3(0.03f, height - 0.65f, 0.012f));
            }
        }
        k.Box(topFinish, new Vector3(0, height + top / 2, -0.025f), new Vector3(length + 0.06f, top, depth + 0.05f));
        if (s.Studded)
            foreach (float x in new[] { -1f, 1f })
                k.Box(s.Metal, new Vector3(x * (length / 2 + 0.032f), height + top / 2, -0.025f), new Vector3(0.008f, top + 0.01f, depth + 0.06f));
        for (int i = 0; i < panels; i++) // drawers on the receptionist's side
        {
            float cx = -length / 2 + 0.03f + (i + 0.5f) * pw;
            k.Box(s.DarkWood, new Vector3(cx, height - 0.25f, depth / 2 - 0.02f), new Vector3(pw - 0.08f, 0.16f, 0.02f));
            k.Ball(s.Metal, new Vector3(cx, height - 0.25f, depth / 2 - 0.002f), new Vector3(0.03f, 0.03f, 0.03f));
        }
        Emblem(k, new Vector3(0, height * 0.55f, frameZ - 0.03f), 0.36f);

        // On top: the ledger, ink and quill, the bell and papers, in shuffled slots along the length.
        float y = height + top;
        var slots = new List<float>();
        for (float x = -length / 2 + 0.4f; x < length / 2 - 0.3f; x += 0.6f) if (Mathf.Abs(x) > 0.3f) slots.Add(x);
        for (int i = slots.Count - 1; i > 0; i--) { int j = k.Int(0, i); (slots[i], slots[j]) = (slots[j], slots[i]); }
        int props = Mathf.Min(slots.Count, k.Int(3, 5));
        for (int i = 0; i < props; i++)
        {
            var at = new Vector3(slots[i], y, k.Range(-0.15f, 0.05f));
            switch (i % 5)
            {
                case 0: // open ledger
                    k.Box(s.Cloth, at + Up * 0.006f, new Vector3(0.48f, 0.012f, 0.32f), new Vector3(0, k.Range(-8f, 8f), 0));
                    k.Box(PaperOf(0), at + new Vector3(-0.11f, 0.018f, 0), new Vector3(0.21f, 0.014f, 0.29f), new Vector3(0, 0, 3));
                    k.Box(PaperOf(0), at + new Vector3(0.11f, 0.018f, 0), new Vector3(0.21f, 0.014f, 0.29f), new Vector3(0, 0, -3));
                    break;
                case 1: // bell
                    k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.06f, 0), V(0.05f, 0.02f), V(0.035f, 0.06f), V(0.012f, 0.085f), V(0.012f, 0.1f) }, 14)), at);
                    k.Ball(s.Metal, at + Up * 0.105f, Vector3.one * 0.025f);
                    break;
                case 2: // ink and quill
                    k.Shape(s.Soot, k.Temp(Lathe(new[] { V(0.035f, 0), V(0.035f, 0.05f), V(0.015f, 0.065f), V(0.015f, 0.07f) }, 10)), at);
                    k.Rod(PaperOf(2), at + Up * 0.05f, at + new Vector3(0.08f, 0.28f, 0.05f), 0.006f);
                    k.Box(PaperOf(2), at + new Vector3(0.06f, 0.22f, 0.04f), new Vector3(0.02f, 0.12f, 0.004f), new Vector3(0, -30, -16));
                    break;
                case 3: // stack of papers
                    int sheets = k.Int(2, 6);
                    for (int j = 0; j < sheets; j++)
                        k.Box(PaperOf(k.Int(0, 3)), at + Up * (0.003f + 0.004f * j), new Vector3(0.21f, 0.004f, 0.29f), new Vector3(0, k.Range(-12f, 12f), 0));
                    break;
                default: // candle in its holder
                    k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.06f, 0), V(0.07f, 0.01f), V(0.02f, 0.02f), V(0.02f, 0.04f) }, 10)), at);
                    Candle(k, at + Up * 0.04f, k.Range(0.1f, 0.18f));
                    break;
            }
        }
    }

    static void Bar(FurnitureKit k)
    {
        var s = k.S;
        float length = k.Range(2.6f, 3.6f), depth = 0.7f, height = k.Range(1.05f, 1.12f), z0 = -0.25f;
        k.Push(new Vector3(0, 0, z0), 0);
        k.Box(s.DarkWood, new Vector3(0, 0.06f, 0.01f), new Vector3(length - 0.02f, 0.12f, depth - 0.1f));
        k.Box(s.Wood, new Vector3(0, height / 2, 0.05f), new Vector3(length - 0.04f, height - 0.08f, depth - 0.2f));
        int boards = Mathf.RoundToInt(length / 0.16f);
        for (int i = 0; i < boards; i++)
            k.Box(s.Wood, new Vector3(-length / 2 + (i + 0.5f) * length / boards, height / 2, -depth / 2 + 0.07f), new Vector3(length / boards - 0.006f, height - 0.08f, 0.04f));
        k.Box(s.DarkWood, new Vector3(0, height - 0.03f, -depth / 2 + 0.035f), new Vector3(length, 0.06f, 0.05f));
        k.Box(s.DarkWood, new Vector3(0, height + 0.03f, -0.03f), new Vector3(length + 0.1f, 0.06f, depth + 0.08f));
        k.Rod(s.Metal, new Vector3(-length / 2 + 0.1f, 0.16f, -depth / 2 - 0.1f), new Vector3(length / 2 - 0.1f, 0.16f, -depth / 2 - 0.1f), 0.018f);
        for (int i = 0; i < 3; i++)
        {
            float x = -length / 2 + 0.2f + i * (length - 0.4f) / 2;
            k.Rod(s.Metal, new Vector3(x, 0.16f, -depth / 2 - 0.1f), new Vector3(x, 0.16f, -depth / 2 + 0.05f), 0.01f);
        }
        int mugs = k.Int(2, 5);
        for (int i = 0; i < mugs; i++) Mug(k, new Vector3(k.Range(-length / 2 + 0.2f, length / 2 - 0.2f), height + 0.06f, k.Range(-0.2f, 0.1f)));
        if (k.Chance(0.6f)) Bottle(k, new Vector3(k.Range(-length / 2 + 0.2f, length / 2 - 0.2f), height + 0.06f, 0.1f), 1f);
        k.Pop();

        // Behind: a rack with kegs lying on a cradle, tapped towards the bar, and shelves of bottles and mugs.
        float rz = z0 + depth / 2 + 0.75f, post = 0.07f * s.Heft, rackH = k.Range(1.8f, 2.1f);
        foreach (float x in new[] { -length / 2 + 0.05f, length / 2 - 0.05f })
            foreach (float z in new[] { rz - 0.2f, rz + 0.2f })
                k.Box(s.DarkWood, new Vector3(x, rackH / 2, z), new Vector3(post, rackH, post));
        foreach (float z in new[] { rz - 0.14f, rz + 0.14f })
            k.Box(s.DarkWood, new Vector3(0, 0.35f, z), new Vector3(length - 0.1f, 0.06f, 0.06f));
        int kegs = length > 3.1f ? 3 : 2;
        float kr = k.Range(0.2f, 0.24f), kh = 0.5f;
        for (int i = 0; i < kegs; i++)
            BarrelAt(k, new Vector3(-length / 2 + (i + 0.5f) * length / kegs, 0.38f + kr, rz + kh / 2), Quaternion.Euler(-90, 0, 0), kh, kr, false, true);
        foreach (float y in new[] { 1.05f, 1.5f })
        {
            k.Box(s.Wood, new Vector3(0, y, rz), new Vector3(length - 0.1f, 0.04f, 0.42f));
            float x = -length / 2 + 0.15f;
            while (x < length / 2 - 0.15f)
            {
                if (k.Chance(0.6f)) Bottle(k, new Vector3(x, y + 0.02f, rz + k.Range(-0.08f, 0.08f)), k.Range(0.8f, 1.1f));
                else Mug(k, new Vector3(x, y + 0.02f, rz + k.Range(-0.08f, 0.08f)));
                x += k.Range(0.1f, 0.22f);
            }
        }
        k.Box(s.DarkWood, new Vector3(0, rackH, rz), new Vector3(length + 0.04f, 0.05f, 0.5f));

        var stool = Design(k, true);
        int stools = Mathf.Min(k.Int(2, 4), Mathf.FloorToInt(length / 0.7f));
        for (int i = 0; i < stools; i++)
        {
            // facing the bar: the sitter looks at it; the stool slides back from it to get on (FurnitureKit.BeginPiece)
            k.Push(new Vector3(-length / 2 + (i + 0.5f) * length / stools + k.Range(-0.08f, 0.08f), 0, z0 - depth / 2 - 0.34f), 180f);
            k.BeginPiece(Seat.StoolPiece);
            ChairAt(k, stool, table: true);
            k.EndPiece();
            k.Pop();
        }
    }

    // Notice board: freestanding on two posts by default, or wide wall-mounted (back at z = 0) when width > 0.
    static void MissionBoard(FurnitureKit k, int notices = -1, float width = 0)
    {
        var s = k.S;
        bool wall = width > 0f;
        float w = wall ? width : k.Range(1.5f, 2.1f);
        float h = wall ? 1.45f : k.Range(1.0f, 1.25f);
        float bottom = wall ? 0.85f : k.Range(0.8f, 0.95f);
        float top = bottom + h, post = (wall ? 0.08f : 0.09f) * s.Heft;
        float zBack = wall ? -0.05f : 0f;
        foreach (float side in new[] { -1f, 1f })
        {
            float x = side * (w / 2 + 0.07f + post / 2);
            k.Box(s.DarkWood, new Vector3(x, (top + 0.2f) / 2, zBack), new Vector3(post, top + 0.2f, post));
            if (wall) continue;
            k.Box(s.DarkWood, new Vector3(x, 0.05f, 0), new Vector3(post * 1.2f, 0.1f, 0.6f));
            foreach (float z in new[] { -1f, 1f })
                k.Beam(s.DarkWood, new Vector3(x, 0.1f, z * 0.24f), new Vector3(x, 0.45f, z * post / 2), 0.05f, 0.05f);
        }
        if (k.Chance(0.4f)) k.Box(Tinted(Cork, Plaster, 0.3f, 0.05f), new Vector3(0, bottom + h / 2, zBack), new Vector3(w, h, 0.03f));
        else
        {
            int n = Mathf.RoundToInt(w / 0.17f);
            for (int i = 0; i < n; i++) k.Box(s.Wood, new Vector3(-w / 2 + (i + 0.5f) * w / n, bottom + h / 2, zBack), new Vector3(w / n - 0.005f, h, 0.03f));
        }
        k.Box(s.DarkWood, new Vector3(0, top + 0.035f, zBack - 0.01f), new Vector3(w + 0.14f, 0.07f, 0.06f));
        k.Box(s.DarkWood, new Vector3(0, bottom - 0.035f, zBack - 0.01f), new Vector3(w + 0.14f, 0.07f, 0.06f));
        foreach (float side in new[] { -1f, 1f }) k.Box(s.DarkWood, new Vector3(side * (w / 2 + 0.035f), bottom + h / 2, zBack - 0.01f), new Vector3(0.07f, h, 0.06f));
        if (!wall && k.Chance(0.5f))
            foreach (float side in new[] { -1f, 1f })
                k.Box(s.Wood, new Vector3(side * (w / 2 + 0.2f) * 0.5f, top + 0.27f, 0), new Vector3((w + 0.4f) * 0.55f, 0.03f, 0.36f), new Vector3(0, 0, -side * 18));
        else
        {
            k.Box(s.DarkWood, new Vector3(0, top + 0.16f, zBack), new Vector3(w * (wall ? 0.45f : 0.6f), 0.18f, 0.05f));
            Carving(k, new Vector3(0, top + 0.16f, zBack - 0.03f), w * (wall ? 0.38f : 0.5f), 0.08f);
            if (s.Crest != null) CrestEmblem(k, new Vector3(0, top + 0.17f, zBack - 0.047f), wall ? 0.34f : 0.24f);
        }

        // The notices: a shuffled grid of cells, each paper a little crooked, pinned, with lines of writing and now and then a wax seal.
        int cols = Mathf.Max(2, Mathf.RoundToInt(w / 0.3f)), rows = Mathf.Max(2, Mathf.RoundToInt(h / 0.36f));
        var cells = new List<int>();
        for (int i = 0; i < cols * rows; i++) cells.Add(i);
        for (int i = cells.Count - 1; i > 0; i--) { int j = k.Int(0, i); (cells[i], cells[j]) = (cells[j], cells[i]); }
        int papers = Mathf.Min(cells.Count, wall ? k.Int(10, 18) : k.Int(6, 12)); // rolled either way, so the rest of the piece stays the same
        if (notices >= 0) papers = Mathf.Min(cells.Count, notices);
        for (int i = 0; i < papers; i++)
        {
            int c = cells[i] % cols, r = cells[i] / cols;
            float pw = k.Range(0.17f, 0.24f), ph = k.Range(0.2f, 0.29f);
            var at = new Vector3(-w / 2 + (c + 0.5f) * w / cols + k.Range(-0.03f, 0.03f), bottom + (r + 0.5f) * h / rows + k.Range(-0.03f, 0.03f), zBack - 0.017f - 0.002f * i);
            k.Push(at, Quaternion.Euler(0, 0, k.Range(-7f, 7f)));
            k.NoticeSlot(pw, ph);
            k.Box(PaperOf(k.Int(0, 3)), Vector3.zero, new Vector3(pw, ph, 0.002f));
            k.Box(s.Ink, new Vector3(0, ph * 0.36f, -0.0015f), new Vector3(pw * 0.6f, 0.018f, 0.001f));
            for (float y = ph * 0.22f; y > -ph / 2 + 0.035f; y -= 0.032f)
                k.Box(s.Ink, new Vector3(k.Range(-0.01f, 0.01f), y, -0.0015f), new Vector3(pw * k.Range(0.5f, 0.8f), 0.007f, 0.001f));
            if (k.Chance(0.25f)) k.Ball(Plain(Wax, 0, 0.6f), new Vector3(pw * 0.25f, -ph * 0.36f, -0.003f), new Vector3(0.035f, 0.035f, 0.006f));
            k.Ball(s.Metal, new Vector3(0, ph / 2 - 0.02f, -0.003f), new Vector3(0.016f, 0.016f, 0.008f));
            k.Pop();
        }
    }

    // ---------- Storage ----------

    static void Bookcase(FurnitureKit k)
    {
        var s = k.S;
        float w = k.Range(0.9f, 1.4f), h = k.Range(1.7f, 2.2f), d = k.Range(0.3f, 0.4f), t = 0.04f * s.Heft, cz = -d / 2;
        foreach (float x in new[] { -(w / 2 - t / 2), w / 2 - t / 2 })
            k.Box(s.Wood, new Vector3(x, h / 2, cz), new Vector3(t, h, d));
        k.Box(s.Wood, new Vector3(0, h - t / 2, cz), new Vector3(w, t, d));
        if (k.Chance(0.6f)) k.Box(s.DarkWood, new Vector3(0, h + 0.03f, cz - 0.01f), new Vector3(w + 0.06f, 0.06f, d + 0.02f));
        k.Box(s.DarkWood, new Vector3(0, 0.05f, cz - 0.005f), new Vector3(w - 2 * t, 0.1f, d - 0.01f));
        k.Box(s.DarkWood, new Vector3(0, h / 2, -0.01f), new Vector3(w - 2 * t, h, 0.02f));
        int shelves = k.Int(3, 5);
        float gap = (h - t - 0.1f) / shelves;
        for (int i = 0; i < shelves; i++)
        {
            float y = 0.1f + i * gap;
            if (i > 0) k.Box(s.Wood, new Vector3(0, y - 0.0125f, cz), new Vector3(w - 2 * t, 0.025f, d - 0.02f));
            Shelf(k, -w / 2 + t, w / 2 - t, y, gap - 0.04f, d);
        }
    }

    // Fills one shelf from left to right: books (a few leaning), gaps, jars, now and then a pile of scrolls.
    static void Shelf(FurnitureKit k, float x0, float x1, float y, float room, float d)
    {
        var s = k.S;
        if (k.Chance(0.15f))
        {
            int rows = Mathf.Min(3, Mathf.FloorToInt(room / 0.06f));
            for (int r = 0; r < rows; r++)
                for (float x = x0 + 0.05f + r * 0.03f; x < x1 - 0.05f - r * 0.03f; x += 0.06f)
                    k.Rod(PaperOf(k.Int(0, 3)), new Vector3(x, y + 0.03f + r * 0.052f, -d + 0.03f), new Vector3(x, y + 0.03f + r * 0.052f, -0.04f), 0.027f);
            return;
        }
        float at = x0 + 0.01f;
        while (at < x1 - 0.03f)
        {
            float roll = (float)k.R.NextDouble();
            if (roll < 0.1f) { at += k.Range(0.05f, 0.15f); continue; }
            if (roll < 0.17f && x1 - at > 0.12f)
            {
                float jar = k.Range(0.035f, 0.05f);
                if (k.Chance(0.5f)) Bottle(k, new Vector3(at + jar, y, -d / 2), Mathf.Min(1f, room / 0.3f));
                else k.Shape(Plain(GlassColors[k.Int(0, 3)], 0, 0.8f), k.Temp(Lathe(new[] { V(jar, 0), V(jar, room * 0.5f), V(jar * 0.7f, room * 0.55f), V(jar * 0.75f, room * 0.6f) }, 10)), new Vector3(at + jar, y, -d / 2));
                at += 2 * jar + 0.02f;
                continue;
            }
            float bw = k.Range(0.025f, 0.06f), bh = Mathf.Min(room, k.Range(0.16f, 0.3f)), bd = Mathf.Min(d - 0.05f, k.Range(0.15f, 0.26f));
            if (at + bw > x1) break;
            var center = new Vector3(at + bw / 2, y + bh / 2, -d + 0.03f + bd / 2);
            k.Box(Book(k.Int(0, BookColors.Length - 1)), center, new Vector3(bw, bh, bd), new Vector3(0, 0, roll > 0.96f ? -8 : 0));
            if (k.Chance(0.3f)) k.Box(s.Trim, new Vector3(center.x, y + bh * 0.85f, -d + 0.029f), new Vector3(bw + 0.002f, 0.012f, 0.003f));
            at += bw + 0.003f;
        }
    }

    static void Barrels(FurnitureKit k)
    {
        float h = k.Range(0.75f, 1.0f), r = k.Range(0.26f, 0.34f);
        if (!k.Chance(0.45f))
        {
            BarrelAt(k, Vector3.zero, Quaternion.identity, h, r, k.Chance(0.3f));
            return;
        }
        float h2 = h * k.Range(0.75f, 1f), r2 = r * k.Range(0.8f, 1f), shift = (r2 - r) / 2;
        BarrelAt(k, new Vector3(-r - 0.01f - shift, 0, 0), Quaternion.Euler(0, k.Range(0, 360f), 0), h, r, k.Chance(0.3f));
        BarrelAt(k, new Vector3(r2 + 0.01f - shift, 0, k.Range(-0.1f, 0.1f)), Quaternion.Euler(0, k.Range(0, 360f), 0), h2, r2, false);
        if (k.Chance(0.4f)) BarrelAt(k, new Vector3(-r - 0.01f - shift, h, 0), Quaternion.Euler(0, k.Range(0, 360f), 0), h * 0.45f, r * 0.6f, false);
    }

    // Staves as the flat faces of a 16-sided bulging lathe, two to four iron hoops, an optional spigot (or a tap in the lid for kegs).
    static void BarrelAt(FurnitureKit k, Vector3 at, Quaternion rotation, float h, float r, bool spigot, bool lidTap = false)
    {
        var s = k.S;
        float bulge = k.Range(0.06f, 0.14f);
        float Radius(float y) => r * (1 + bulge * Mathf.Sin(Mathf.PI * y / h));
        var profile = new List<Vector2> { V(r * 0.93f, 0), V(r, 0.03f) };
        for (int i = 1; i < 8; i++) profile.Add(V(Radius(h * i / 8), h * i / 8));
        profile.Add(V(r, h - 0.03f));
        profile.Add(V(r * 0.93f, h));
        k.Add(s.Wood, k.Temp(Lathe(profile, 16, true)), at, rotation, Vector3.one);
        k.Add(s.DarkWood, k.Temp(Lathe(new[] { V(r * 0.8f, h - 0.004f), V(r * 0.8f, h + 0.004f) }, 16)), at, rotation, Vector3.one);
        var hoops = k.Chance(0.5f) ? new[] { 0.1f, 0.9f } : new[] { 0.08f, 0.3f, 0.7f, 0.92f };
        foreach (float t in hoops)
        {
            float y = t * h, band = Radius(y) + 0.006f;
            k.Add(s.Metal, k.Temp(Lathe(new[] { V(band, y - 0.022f), V(band, y + 0.022f) }, 16, true)), at, rotation, Vector3.one);
        }
        if (spigot)
        {
            float y = h * 0.18f, front = Radius(y);
            k.Rod(s.Metal, at + rotation * new Vector3(0, y, -front + 0.01f), at + rotation * new Vector3(0, y, -front - 0.08f), 0.014f);
            k.Rod(s.Metal, at + rotation * new Vector3(0, y, -front - 0.06f), at + rotation * new Vector3(0, y + 0.05f, -front - 0.06f), 0.008f);
        }
        if (lidTap)
        {
            k.Rod(s.Metal, at + rotation * new Vector3(0, h - 0.01f, 0), at + rotation * new Vector3(0, h + 0.09f, 0), 0.016f);
            k.Rod(s.Wood, at + rotation * new Vector3(0, h + 0.07f, 0), at + rotation * new Vector3(0.0f, h + 0.07f, 0) + Up * 0.08f, 0.012f);
        }
    }

    static void Crates(FurnitureKit k)
    {
        float w = k.Range(0.55f, 0.85f), h = k.Range(0.45f, 0.75f), d = k.Range(0.5f, 0.8f);
        CrateAt(k, Vector3.zero, k.Range(-5f, 5f), w, h, d);
        if (k.Chance(0.6f))
        {
            float w2 = k.Range(0.4f, 0.65f);
            CrateAt(k, new Vector3(w / 2 + w2 / 2 + 0.06f, 0, k.Range(-0.15f, 0.15f)), k.Range(-15f, 15f), w2, k.Range(0.35f, 0.6f), k.Range(0.4f, 0.65f));
        }
        if (k.Chance(0.5f))
            CrateAt(k, new Vector3(k.Range(-0.06f, 0.06f), h, k.Range(-0.05f, 0.05f)), k.Range(-20f, 20f), Mathf.Min(w, k.Range(0.35f, 0.55f)), k.Range(0.3f, 0.45f), Mathf.Min(d, k.Range(0.35f, 0.55f)));
        if (k.Chance(0.4f))
        {
            var at = new Vector3(-w / 2 - 0.24f, 0, k.Range(-0.15f, 0.15f));
            var sack = Tinted(Linen, Weave, 0.3f, 0.05f);
            k.Ball(sack, at + Up * 0.22f, new Vector3(0.44f, 0.46f, 0.4f));
            k.Ball(sack, at + Up * 0.47f, new Vector3(0.12f, 0.1f, 0.12f));
        }
    }

    // Boarded box with darker battens on every edge, a diagonal brace on the long faces, iron corners on studded styles.
    static void CrateAt(FurnitureKit k, Vector3 at, float yaw, float w, float h, float d)
    {
        var s = k.S;
        const float B = 0.05f, T = 0.02f;
        k.Push(at, yaw);
        k.Box(s.Wood, new Vector3(0, h / 2, 0), new Vector3(w - 0.024f, h - 0.024f, d - 0.024f));
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
                k.Box(s.DarkWood, new Vector3(x * (w / 2 - B / 2), h / 2, z * (d / 2 - B / 2)), new Vector3(B, h, B));
        foreach (float y in new[] { B / 2, h - B / 2 })
            foreach (float side in new[] { -1f, 1f })
            {
                k.Box(s.DarkWood, new Vector3(0, y, side * (d / 2 - T / 2)), new Vector3(w - 2 * B, B, T));
                k.Box(s.DarkWood, new Vector3(side * (w / 2 - T / 2), y, 0), new Vector3(T, B, d - 2 * B));
            }
        if (k.Chance(0.6f))
        {
            float a = Mathf.Atan2(h - 2 * B, w - 2 * B) * Mathf.Rad2Deg, len = Mathf.Sqrt((h - 2 * B) * (h - 2 * B) + (w - 2 * B) * (w - 2 * B)) - 0.04f;
            foreach (float side in new[] { -1f, 1f })
                k.Box(s.DarkWood, new Vector3(0, h / 2, side * (d / 2 - T / 2)), new Vector3(len, B * 0.8f, T), new Vector3(0, 0, side * a));
        }
        else if (k.Chance(0.5f)) k.Box(s.Ink, new Vector3(0, h / 2, -d / 2 + 0.011f), new Vector3(0.12f, 0.12f, 0.004f), new Vector3(0, 0, 45));
        if (s.Studded)
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    k.Box(s.Metal, new Vector3(x * (w / 2 - 0.02f), h - 0.03f, z * (d / 2 - 0.02f)), new Vector3(0.07f, 0.07f, 0.07f));
        k.Pop();
    }

    static void WeaponRack(FurnitureKit k)
    {
        var s = k.S;
        float w = k.Range(1.2f, 1.8f), h = k.Range(1.5f, 1.8f), post = 0.07f * s.Heft;
        foreach (float x in new[] { -w / 2, w / 2 })
        {
            k.Box(s.DarkWood, new Vector3(x, h / 2, 0.1f), new Vector3(post, h, post));
            k.Box(s.DarkWood, new Vector3(x, 0.04f, 0), new Vector3(post * 1.2f, 0.08f, 0.5f));
        }
        k.Box(s.Wood, new Vector3(0, 0.07f, 0), new Vector3(w, 0.05f, 0.36f));
        k.Box(s.Wood, new Vector3(0, 0.38f, -0.04f), new Vector3(w, 0.05f, 0.1f));
        k.Box(s.Wood, new Vector3(0, h - 0.28f, 0.06f), new Vector3(w, 0.07f, 0.07f));
        k.Box(s.DarkWood, new Vector3(0, h, 0.1f), new Vector3(w + 0.14f, 0.06f, 0.12f));
        int n = k.Int(3, 6);
        bool shield = k.Chance(0.6f);
        for (int i = 0; i < (shield ? n - 1 : n); i++)
        {
            var foot = new Vector3(-w / 2 + (i + 0.5f) * w / n, 0.095f, -0.04f);
            var dir = (new Vector3(foot.x, h - 0.28f, 0.02f) - foot).normalized;
            RackWeapon(k, k.Int(0, 3), foot, dir);
        }
        if (shield)
        {
            float r = k.Range(0.26f, 0.34f);
            var at = new Vector3(-w / 2 + (n - 0.5f) * w / n, 0.095f + r, -0.1f);
            Shield(k, at, r, Quaternion.Euler(-80, 0, 0));
        }
    }

    // Spear, sword (point down), axe or mace standing in the rack along dir.
    static void RackWeapon(FurnitureKit k, int kind, Vector3 foot, Vector3 dir)
    {
        var s = k.S;
        var along = Quaternion.FromToRotation(Up, dir);
        switch (kind)
        {
            case 0:
                float len = k.Range(1.7f, 2.0f);
                k.Rod(s.Wood, foot, foot + dir * len, 0.015f);
                k.Add(s.Metal, k.Temp(Lathe(new[] { V(0.012f, 0), V(0.035f, 0.07f), V(0, 0.24f) }, 4, true)), foot + dir * len, along, Vector3.one);
                break;
            case 1:
                float blade = k.Range(0.75f, 0.95f);
                k.Add(s.Metal, k.Temp(Lathe(new[] { V(0, 0), V(0.03f, 0.08f), V(0.032f, blade) }, 4, true)), foot, along, new Vector3(1, 1, 0.25f));
                k.Add(s.Metal, cube, foot + dir * blade, along, new Vector3(k.Range(0.16f, 0.24f), 0.025f, 0.03f));
                k.Rod(Plain(Leather), foot + dir * blade, foot + dir * (blade + 0.18f), 0.016f);
                k.Ball(s.Metal, foot + dir * (blade + 0.2f), Vector3.one * 0.04f);
                break;
            case 2:
                float handle = k.Range(0.8f, 1.1f);
                k.Rod(s.Wood, foot, foot + dir * handle, 0.018f);
                var head = new[] { V(0, 0.06f), V(0.06f, 0.06f), V(0.17f, 0.13f), V(0.2f, 0), V(0.17f, -0.12f), V(0.06f, -0.05f), V(0, -0.05f) };
                k.Add(s.Metal, k.Temp(Extrude(head, 0.01f)), foot + dir * (handle - 0.08f), along * Quaternion.Euler(0, 90, 0), Vector3.one);
                break;
            default:
                float shaft = k.Range(0.65f, 0.85f);
                k.Rod(s.Wood, foot, foot + dir * shaft, 0.017f);
                k.Ball(s.Metal, foot + dir * (shaft + 0.04f), Vector3.one * 0.11f);
                for (int i = 0; i < 6; i++)
                    k.Add(s.Metal, cube, foot + dir * (shaft + 0.04f), along * Quaternion.Euler(0, i * 30, 0), new Vector3(0.15f, 0.08f, 0.012f));
                break;
        }
    }

    // A round shield, its face along the rotated +y: painted field, metal rim and boss, sometimes a cross.
    static void Shield(FurnitureKit k, Vector3 at, float r, Quaternion rotation)
    {
        var s = k.S;
        k.Add(k.Chance(0.5f) ? s.Painted : s.Wood, k.Temp(Lathe(new[] { V(r, 0), V(r, 0.012f), V(r * 0.6f, 0.035f), V(0.0001f, 0.045f) }, 20)), at, rotation, Vector3.one);
        k.Add(s.Metal, k.Temp(Lathe(new[] { V(r + 0.01f, -0.005f), V(r + 0.01f, 0.02f), V(r - 0.02f, 0.02f) }, 20)), at, rotation, Vector3.one);
        k.Ball(s.Metal, at + rotation * (Up * 0.04f), new Vector3(0.12f, 0.12f, 0.12f));
        if (k.Chance(0.5f))
            foreach (float a in new[] { 0f, 90f })
                k.Add(s.Trim, cube, at + rotation * (Up * 0.03f), rotation * Quaternion.Euler(0, a, 0), new Vector3(2 * r * 0.85f, 0.02f, 0.06f));
    }

    // ---------- Magic and display ----------

    static void Crystal(FurnitureKit k)
    {
        var s = k.S;
        var color = CrystalColors[k.Int(0, CrystalColors.Length - 1)];
        Finish glow = Glow(color, 1.6f), runes = Glow(color, 1.1f);
        k.Box(s.Stone, new Vector3(0, 0.06f, 0), new Vector3(0.72f, 0.12f, 0.72f));
        k.Box(s.Stone, new Vector3(0, 0.16f, 0), new Vector3(0.56f, 0.08f, 0.56f));
        float r = k.Range(0.12f, 0.17f), colH = k.Range(0.62f, 0.8f), topY = 0.2f + colH;
        int sides = k.Chance(0.5f) ? 8 : 12, bands = k.Int(1, 3);
        var column = new List<Vector2> { V(r * 1.5f, 0.2f), V(r * 1.2f, 0.26f), V(r, 0.32f) };
        for (int b = 0; b < bands; b++)
        {
            float y = 0.32f + (b + 1) * (colH - 0.22f) / (bands + 1);
            column.Add(V(r, y - 0.03f)); column.Add(V(r * 1.18f, y - 0.012f)); column.Add(V(r * 1.18f, y + 0.012f)); column.Add(V(r, y + 0.03f));
        }
        column.Add(V(r, topY - 0.1f)); column.Add(V(r * 1.6f, topY - 0.03f)); column.Add(V(r * 1.9f, topY));
        k.Shape(s.Stone, k.Temp(Lathe(column, sides, sides == 8)), Vector3.zero);
        int marks = k.Int(5, 8);
        for (int i = 0; i < marks; i++)
        {
            float a = 2 * Mathf.PI * i / marks;
            var at = new Vector3(Mathf.Cos(a) * (r + 0.003f), 0.2f + colH * k.Range(0.35f, 0.5f), Mathf.Sin(a) * (r + 0.003f));
            k.Box(runes, at, new Vector3(0.012f, k.Range(0.04f, 0.07f), 0.02f), new Vector3(0, -a * Mathf.Rad2Deg, k.Range(-20f, 20f)));
        }
        float ch = k.Range(0.32f, 0.48f), cr = k.Range(0.1f, 0.15f), gemY = topY + 0.06f;
        int claws = k.Int(3, 4);
        for (int i = 0; i < claws; i++)
        {
            float a = 2 * Mathf.PI * i / claws;
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var path = new[] { dir * r * 1.7f + Up * topY, dir * cr * 1.4f + Up * (gemY + ch * 0.12f), dir * cr * 1.05f + Up * (gemY + ch * 0.3f), dir * cr * 0.7f + Up * (gemY + ch * 0.42f) };
            k.Shape(s.Metal, k.Temp(Tube(path, 0.014f, 0.006f, 6)), Vector3.zero);
        }
        k.Shape(glow, k.Temp(Lathe(new[] { V(0, 0), V(cr, ch * 0.3f), V(cr * 0.9f, ch * 0.62f), V(0, ch) }, k.Chance(0.5f) ? 6 : 8, true)), Up * gemY, new Vector3(k.Range(-6f, 6f), k.Range(0, 60f), k.Range(-6f, 6f)));
        k.Shape(runes, k.Temp(Ring(cr * 2.3f, 0.007f, 28)), Up * (gemY + ch * 0.45f), new Vector3(90 + k.Range(-15f, 15f), k.Range(0, 180f), 0));
        k.Light(Up * (gemY + ch * 0.5f), color, 4f, 1.5f);
    }

    // The display stand: its top is always at 1 m, where the weapon model's grip floats 0.6 m above.
    static void Pedestal(FurnitureKit k)
    {
        var s = k.S;
        bool stone = k.Chance(0.5f);
        var body = stone ? s.Stone : s.Wood;
        k.Box(s.Stone, new Vector3(0, 0.05f, 0), new Vector3(0.74f, 0.1f, 0.74f));
        k.Box(body, new Vector3(0, 0.14f, 0), new Vector3(0.6f, 0.08f, 0.6f));
        float r = k.Range(0.13f, 0.18f);
        int sides = k.Pick(4, 8, 12);
        var profile = new List<Vector2> { V(r * 1.3f, 0.18f), V(r, 0.26f) };
        if (k.Chance(0.6f)) { profile.Add(V(r, 0.5f)); profile.Add(V(r * 1.2f, 0.52f)); profile.Add(V(r * 1.2f, 0.56f)); profile.Add(V(r, 0.58f)); }
        profile.Add(V(r, 0.84f));
        profile.Add(V(r * 1.4f, 0.9f));
        k.Shape(body, k.Temp(Lathe(profile, sides, sides < 12)), Vector3.zero, new Vector3(0, sides == 4 ? 45 : 0, 0));
        k.Box(body, new Vector3(0, 0.92f, 0), new Vector3(0.5f, 0.04f, 0.5f));
        k.Box(stone ? s.Stone : s.DarkWood, new Vector3(0, 0.97f, 0), new Vector3(0.64f, 0.06f, 0.64f));
        if (s.Studded)
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                    k.Box(s.Metal, new Vector3(x * 0.31f, 0.97f, z * 0.31f), new Vector3(0.05f, 0.064f, 0.05f));
        if (k.Chance(0.6f))
        {
            var cloth = k.Chance(0.5f) ? s.Cloth : s.Cloth2;
            k.Box(cloth, new Vector3(0, 1.002f, 0), new Vector3(0.22f, 0.004f, 0.648f));
            k.Box(cloth, new Vector3(0, 0.93f, -0.324f), new Vector3(0.22f, 0.14f, 0.004f));
            k.Box(s.Trim, new Vector3(0, 0.855f, -0.325f), new Vector3(0.22f, 0.02f, 0.005f));
        }
    }

    // The guild's shop: a wooden display case with a dark-wood plinth, four corner posts, a solid plank back, two shelves and
    // glass panes on the front, sides and top. Shows one item (jar, small crate, sack or bundled pelts) per unit on sale,
    // up to CaseSlots; goods -1: as many as its seed says.
    public const int CaseSlots = 20;
    static Finish caseGlass;
    static Finish CaseGlass => caseGlass.Material ? caseGlass : caseGlass = new Finish(CombatFx.Transparent(new Color(0.82f, 0.92f, 0.96f, 0.1f), Color.black), 1);

    static void DisplayCase(FurnitureKit k, int goods, IReadOnlyList<string> caseSigns = null)
    {
        var s = k.S;
        float w = k.Range(1.3f, 1.5f), d = k.Range(0.55f, 0.65f), h = 1.0f;
        float post = 0.06f * s.Heft, railH = 0.05f, railT = post - 0.016f, backT = post - 0.024f, glassT = 0.008f;

        // Plinth (0 to 0.10 m) overhangs the posts by 0.01 m on every side; posts and walls sink into it at distinct depths.
        k.Box(s.DarkWood, new Vector3(0, 0.05f, 0), new Vector3(w + 0.02f, 0.10f, d + 0.02f));
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                float px = sx * (w / 2 - post / 2), pz = sz * (d / 2 - post / 2);
                k.Box(s.DarkWood, new Vector3(px, (0.084f + h) / 2, pz), new Vector3(post, h - 0.084f, post));
                if (s.Studded)
                    k.Box(s.Metal, new Vector3(px, h + 0.002f, pz), new Vector3(post + 0.012f, 0.024f, post + 0.012f));
            }

        // Top rim frame between the posts (sinks 0.005 m into posts, 0.005 m below post top, 0.008 m inset from post faces).
        float railY = h - 0.005f - railH / 2;
        foreach (float sz in new[] { -1f, 1f })
            k.Box(s.DarkWood, new Vector3(0, railY, sz * (d / 2 - post / 2)), new Vector3(w - 2 * post + 0.010f, railH, railT));
        foreach (float sx in new[] { -1f, 1f })
            k.Box(s.DarkWood, new Vector3(sx * (w / 2 - post / 2), railY, 0), new Vector3(railT, railH, d - 2 * post + 0.010f));

        // Solid wooden back panel between the back posts, thinner in z than the back rail so no faces coincide.
        float backBottom = 0.089f, backTop = h - 0.045f;
        k.Box(s.Planks, new Vector3(0, (backBottom + backTop) / 2, d / 2 - post / 2), new Vector3(w - 2 * post + 0.020f, backTop - backBottom, backT));

        // Bottom shelf just above the plinth and middle shelf at mid height, stopping short of the front/side glass and posts.
        float shelfW = w - 2 * post - 0.010f;
        float shelfZMin = -(d / 2 - post / 2 - 0.010f), shelfZMax = d / 2 - post + 0.017f;
        float shelfD = shelfZMax - shelfZMin, shelfCenterZ = (shelfZMin + shelfZMax) / 2;
        float bottomShelfTop = 0.130f, midShelfTop = 0.540f;
        k.Box(s.Wood, new Vector3(0, (0.095f + bottomShelfTop) / 2, shelfCenterZ), new Vector3(shelfW, bottomShelfTop - 0.095f, shelfD));
        k.Box(s.Wood, new Vector3(0, midShelfTop - 0.015f, shelfCenterZ), new Vector3(shelfW, 0.030f, shelfD));

        // Front, side and top glass panes recessed inside the posts and rails, with no pane meeting another.
        var glassPane = CaseGlass;
        float glassBottom = 0.094f, glassTop = h - 0.050f, glassMidY = (glassBottom + glassTop) / 2, glassH = glassTop - glassBottom;
        k.Box(glassPane, new Vector3(0, glassMidY, -(d / 2 - post / 2)), new Vector3(w - 2 * post + 0.012f, glassH, glassT));
        foreach (float sx in new[] { -1f, 1f })
            k.Box(glassPane, new Vector3(sx * (w / 2 - post / 2), glassMidY, 0), new Vector3(glassT, glassH, d - 2 * post + 0.020f));
        k.Box(glassPane, new Vector3(0, h - 0.020f, 0), new Vector3(w - 2 * post + 0.028f, glassT, d - 2 * post + 0.028f));

        // The goods: every slot's look is rolled whatever the count, so the rest of the piece stays the same as it sells out.
        int count = k.Int(4, 14);
        if (goods >= 0) count = Mathf.Min(goods, CaseSlots);
        float span = shelfW - 0.10f;
        for (int i = 0; i < CaseSlots; i++)
        {
            int kind = k.Int(0, 3);
            float size = k.Range(0.1f, 0.15f);
            var glass = Plain(GlassColors[k.Int(0, GlassColors.Length - 1)], 0, 0.8f);
            if (i >= count) continue;
            // Ten per shelf: a front line of five, then a back line of five, the two lines shifted a quarter step apart.
            int slot = i % 10, line = slot / 5;
            float shelfTop = i < 10 ? bottomShelfTop : midShelfTop, step = span / 5;
            float side = line == 0 ? -1 : 1;
            var at = new Vector3(-span / 2 + (slot % 5 + 0.5f) * step + side * step / 8, shelfTop, shelfCenterZ + side * shelfD / 4);
            switch (kind)
            {
                case 0:
                    k.Shape(glass, k.Temp(Lathe(new[] { V(size * 0.4f, 0), V(size * 0.45f, size * 0.7f), V(size * 0.25f, size * 0.8f), V(size * 0.28f, size) }, 8, true)), at);
                    break;
                case 1:
                    k.Box(s.Wood, at + Up * size * 0.4f, Vector3.one * size * 0.8f, new Vector3(0, k.Range(-15f, 15f), 0));
                    break;
                case 2:
                    k.Ball(Tinted(Linen, Weave, 0.3f, 0.05f), at + Up * size * 0.5f, new Vector3(size, size * 1.1f, size));
                    break;
                default:
                    k.Box(Plain(Leather), at + Up * size * 0.25f, new Vector3(size * 1.2f, size * 0.5f, size * 0.9f));
                    k.Box(Plain(Linen), at + Up * size * 0.25f, new Vector3(0.012f, size * 0.52f, size * 0.92f));
                    break;
            }
        }

        // Back sign board and hanging stall plaques: drawn after goods without consuming k's RNG.
        CaseBoardAndSigns(k, shelfW, d / 2 - post + 0.012f, caseSigns);
    }

    static readonly Color SignBrownWood = new Color(0.46f, 0.28f, 0.14f);
    static readonly Color SignStoneGrey = new Color(0.54f, 0.55f, 0.58f);
    static readonly Color SignDarkGrey = new Color(0.32f, 0.33f, 0.36f);
    static readonly Color SignCopper = new Color(0.82f, 0.44f, 0.16f);
    static readonly Color SignIronOre = new Color(0.36f, 0.25f, 0.26f);
    static readonly Color SignMetal = new Color(0.62f, 0.65f, 0.70f);
    static readonly Color SignCursedSteel = new Color(0.34f, 0.16f, 0.44f);
    static readonly Color SignLeafGreen = new Color(0.22f, 0.58f, 0.22f);
    static readonly Color SignDarkGreen = new Color(0.14f, 0.38f, 0.14f);
    static readonly Color SignMoonFlower = new Color(0.38f, 0.32f, 0.76f);
    static readonly Color SignSporeBrown = new Color(0.45f, 0.28f, 0.16f);
    static readonly Color SignSlimeGreen = new Color(0.30f, 0.88f, 0.32f);
    static readonly Color SignSparkYellow = new Color(1.00f, 0.85f, 0.20f);
    static readonly Color SignShadowPurple = new Color(0.48f, 0.16f, 0.68f);
    static readonly Color SignSpectralBlue = new Color(0.58f, 0.85f, 1.00f);
    static readonly Color SignIvory = new Color(0.92f, 0.88f, 0.76f);
    static readonly Color SignHornRed = new Color(0.52f, 0.14f, 0.14f);
    static readonly Color SignSwampGreen = new Color(0.20f, 0.52f, 0.26f);
    static readonly Color SignWyvernBlue = new Color(0.20f, 0.44f, 0.76f);
    static readonly Color SignWhiteSilk = new Color(0.95f, 0.95f, 0.94f);
    static readonly Color SignGoblinGreen = new Color(0.34f, 0.62f, 0.24f);
    static readonly Color SignGold = new Color(0.84f, 0.68f, 0.24f);
    static readonly Color SignPotionRed = new Color(0.76f, 0.14f, 0.16f);
    static readonly Color SignAntidoteGreen = new Color(0.16f, 0.62f, 0.28f);

    static void CaseBoardAndSigns(FurnitureKit k, float shelfW, float backFrontZ, IReadOnlyList<string> caseSigns)
    {
        var s = k.S;
        const float boardH = 0.04f, boardD = 0.02f, boardY = 0.90f;
        float boardZ = backFrontZ - 0.006f; // sinks 0.004 m into back panel (backFrontZ), front at backFrontZ - 0.016 m
        k.Box(s.Wood, new Vector3(0, boardY, boardZ), new Vector3(shelfW, boardH, boardD));

        if (caseSigns == null || caseSigns.Count == 0) return;
        int n = caseSigns.Count;
        float signSpan = shelfW - 0.02f;
        float spacing = signSpan / n;
        // Big enough to read through the glass from the Boss's eye height; the symbols are drawn at SignSymbolScale.
        const float SignSymbolScale = 1.6f;
        float plaqueW = Mathf.Min(0.15f, spacing - 0.015f);
        const float plaqueH = 0.12f, plaqueD = 0.014f, plaqueY = 0.80f; // 0.74..0.86 m: clears middle-shelf goods (~0.71 m) and board (0.88 m)
        float faceZ = backFrontZ - 0.024f, plaqueZ = faceZ + plaqueD / 2; // back 0.010 m clear of the back panel; scaled symbols sink at most 0.008 m

        for (int i = 0; i < n; i++)
        {
            string id = caseSigns[i];
            if (string.IsNullOrEmpty(id)) continue;
            float x = -signSpan / 2 + (i + 0.5f) * spacing;
            float hangerX = plaqueW * 0.28f;
            foreach (float side in new[] { -1f, 1f })
                k.Rod(s.Ink, new Vector3(x + side * hangerX, plaqueY + plaqueH / 2 - 0.005f, plaqueZ),
                    new Vector3(x + side * hangerX, boardY - boardH / 2 + 0.005f, plaqueZ), 0.002f);
            k.Box(PaperOf(3), new Vector3(x, plaqueY, plaqueZ), new Vector3(plaqueW, plaqueH, plaqueD));
            k.Push(new Vector3(x, plaqueY, faceZ), Quaternion.identity, SignSymbolScale);
            CaseSignSymbol(k, id, Vector3.zero);
            k.Pop();
        }
    }

    static void CaseSignSymbol(FurnitureKit k, string id, Vector3 c)
    {
        var s = k.S;
        switch (id)
        {
            case string _ when id.Contains("madera"):
                k.Rod(Plain(SignBrownWood), c + new Vector3(-0.022f, 0, -0.005f), c + new Vector3(0.022f, 0, -0.005f), 0.010f);
                break;
            case string _ when id.Contains("gargola"):
                k.Shape(Plain(SignDarkGrey), k.Temp(Lathe(new[] { V(0.014f, -0.024f), V(0.011f, 0), V(0, 0.026f) }, 5, true)), c + new Vector3(0, 0, -0.009f), new Vector3(0, 0, -18));
                break;
            case string _ when id.Contains("piedra"):
                k.Box(Plain(SignStoneGrey), c + new Vector3(0, 0, -0.003f), new Vector3(0.036f, 0.032f, 0.012f), new Vector3(0, 0, 12));
                break;
            case string _ when id.Contains("mineral_cobre"):
                k.Ball(Plain(SignCopper, 0.3f, 0.4f), c + new Vector3(-0.005f, -0.002f, -0.004f), new Vector3(0.034f, 0.028f, 0.016f));
                k.Ball(Plain(SignCopper, 0.3f, 0.4f), c + new Vector3(0.009f, 0.006f, -0.005f), new Vector3(0.024f, 0.022f, 0.014f));
                break;
            case string _ when id.Contains("mineral_hierro"):
                k.Ball(Plain(SignIronOre, 0.25f, 0.35f), c + new Vector3(-0.004f, -0.002f, -0.004f), new Vector3(0.036f, 0.028f, 0.016f));
                k.Ball(Plain(SignIronOre, 0.25f, 0.35f), c + new Vector3(0.008f, 0.006f, -0.005f), new Vector3(0.024f, 0.022f, 0.014f));
                break;
            case string _ when id.Contains("carbon"):
                k.Ball(s.Soot, c + new Vector3(-0.004f, -0.002f, -0.004f), new Vector3(0.036f, 0.030f, 0.016f));
                k.Ball(s.Soot, c + new Vector3(0.008f, 0.005f, -0.005f), new Vector3(0.024f, 0.022f, 0.014f));
                break;
            case string _ when id.Contains("lingote") || id.Contains("acero"):
                bool cursed = id.Contains("acero_maldito");
                k.Box(Plain(cursed ? SignCursedSteel : SignMetal, cursed ? 0.65f : 0.75f, 0.55f), c + new Vector3(0, 0, -0.003f), new Vector3(0.044f, 0.024f, 0.012f), new Vector3(0, 0, -15));
                break;
            case string _ when id.Contains("esporas"):
                k.Ball(Plain(SignSporeBrown), c + new Vector3(-0.013f, -0.008f, -0.003f), new Vector3(0.016f, 0.016f, 0.012f));
                k.Ball(Plain(SignSporeBrown), c + new Vector3(0.012f, -0.006f, -0.003f), new Vector3(0.014f, 0.014f, 0.012f));
                k.Ball(Plain(SignSporeBrown), c + new Vector3(0.000f, 0.012f, -0.003f), new Vector3(0.015f, 0.015f, 0.012f));
                break;
            case string _ when id.Contains("flor"):
                Color flower = id.Contains("flor_lunar") ? SignMoonFlower : SignLeafGreen;
                k.Ball(Plain(flower), c + new Vector3(0, 0, -0.003f), new Vector3(0.040f, 0.024f, 0.012f));
                k.Ball(Plain(flower), c + new Vector3(0, 0, -0.0035f), new Vector3(0.022f, 0.042f, 0.012f));
                break;
            case string _ when id.Contains("hierba"):
                k.Ball(Plain(SignLeafGreen), c + new Vector3(0, 0.003f, -0.003f), new Vector3(0.030f, 0.044f, 0.012f));
                k.Rod(Plain(SignDarkGreen), c + new Vector3(0, -0.026f, -0.002f), c + new Vector3(0, -0.010f, -0.002f), 0.0025f);
                break;
            case string _ when id.Contains("piel"):
                k.Box(Plain(Leather), c + new Vector3(0, 0, -0.003f), new Vector3(0.044f, 0.036f, 0.012f));
                k.Box(Plain(Linen), c + new Vector3(0, 0, -0.009f), new Vector3(0.012f, 0.038f, 0.008f));
                break;
            case string _ when id.Contains("gel") || id.Contains("chispa") || id.Contains("esencia") || id.Contains("velo"):
                Color orb = id.Contains("chispa") ? SignSparkYellow
                    : id.Contains("esencia") ? SignShadowPurple
                    : id.Contains("velo") ? SignSpectralBlue
                    : SignSlimeGreen;
                k.Ball(Glow(orb, 1.4f), c + new Vector3(0, 0, -0.006f), new Vector3(0.038f, 0.038f, 0.020f));
                break;
            case string _ when id.Contains("colmillo") || id.Contains("cuerno") || id.Contains("garra"):
                Color horn = id.Contains("cuerno") ? SignHornRed : SignIvory;
                k.Shape(Plain(horn), k.Temp(Lathe(new[] { V(0.013f, -0.022f), V(0.009f, 0), V(0, 0.024f) }, 8)), c + new Vector3(0, 0, -0.008f), new Vector3(0, 0, -18));
                break;
            case string _ when id.Contains("hueso"):
                var bone = Plain(SignIvory);
                k.Rod(bone, c + new Vector3(-0.018f, -0.012f, -0.003f), c + new Vector3(0.018f, 0.012f, -0.003f), 0.0055f);
                k.Ball(bone, c + new Vector3(-0.018f, -0.012f, -0.003f), new Vector3(0.015f, 0.015f, 0.014f));
                k.Ball(bone, c + new Vector3(0.018f, 0.012f, -0.003f), new Vector3(0.015f, 0.015f, 0.014f));
                break;
            case string _ when id.Contains("escama"):
                Color scale = id.Contains("guiverno") ? SignWyvernBlue : SignSwampGreen;
                k.Shape(Plain(scale, 0.15f, 0.5f), k.Temp(Lathe(new[] { V(0.022f, -0.006f), V(0.022f, 0.006f) }, 12)), c + new Vector3(0, 0, -0.003f), new Vector3(90, 0, 0));
                break;
            case string _ when id.Contains("seda"):
                k.Rod(Plain(SignWhiteSilk), c + new Vector3(0, -0.018f, -0.006f), c + new Vector3(0, 0.018f, -0.006f), 0.0085f);
                k.Box(s.DarkWood, c + new Vector3(0, -0.018f, -0.007f), new Vector3(0.028f, 0.006f, 0.022f));
                k.Box(s.DarkWood, c + new Vector3(0, 0.018f, -0.007f), new Vector3(0.028f, 0.006f, 0.022f));
                break;
            case string _ when id.StartsWith("ala") || id.Contains("_ala"):
                k.Shape(s.Soot, k.Temp(Extrude(new[] { V(-0.024f, 0.020f), V(0.024f, 0.006f), V(-0.016f, -0.022f) }, 0.006f)), c + new Vector3(0, 0, -0.003f));
                break;
            case string _ when id.Contains("oreja"):
                k.Ball(Plain(SignGoblinGreen), c + new Vector3(0, 0, -0.003f), new Vector3(0.028f, 0.036f, 0.012f));
                break;
            case string _ when id.Contains("insignia"):
                var medal = Plain(SignGold, 0.8f, 0.6f);
                k.Shape(medal, k.Temp(Lathe(new[] { V(0.021f, -0.006f), V(0.021f, 0.006f) }, 14)), c + new Vector3(0, 0, -0.003f), new Vector3(90, 0, 0));
                k.Ball(medal, c + new Vector3(0, 0, -0.009f), new Vector3(0.016f, 0.016f, 0.008f));
                break;
            case string _ when id.Contains("mercancia"):
                var sack = Tinted(Linen, Weave, 0.3f, 0.05f);
                k.Ball(sack, c + new Vector3(0, -0.004f, -0.005f), new Vector3(0.036f, 0.038f, 0.018f));
                k.Box(Plain(Leather), c + new Vector3(0, 0.013f, -0.006f), new Vector3(0.020f, 0.005f, 0.014f));
                k.Ball(sack, c + new Vector3(0, 0.018f, -0.005f), new Vector3(0.020f, 0.012f, 0.014f));
                break;
            case string _ when id.Contains("pocion") || id.Contains("antidoto"):
                Color bottle = id.Contains("antidoto") ? SignAntidoteGreen : SignPotionRed;
                k.Shape(Plain(bottle, 0, 0.8f), k.Temp(Lathe(new[] { V(0.013f, -0.022f), V(0.015f, -0.004f), V(0.006f, 0.008f), V(0.006f, 0.018f), V(0.0075f, 0.021f) }, 10)), c + new Vector3(0, -0.002f, -0.011f));
                k.Rod(Plain(Cork), c + new Vector3(0, 0.015f, -0.011f), c + new Vector3(0, 0.024f, -0.011f), 0.0045f);
                break;
            case string _ when id.Contains("mochila"):
                k.Box(Plain(Leather), c + new Vector3(0, -0.002f, -0.004f), new Vector3(0.036f, 0.042f, 0.014f));
                k.Box(s.DarkWood, c + new Vector3(0, 0.010f, -0.008f), new Vector3(0.038f, 0.018f, 0.012f));
                break;
            default:
                k.Box(s.Wood, c + new Vector3(0, 0, -0.003f), new Vector3(0.040f, 0.040f, 0.012f));
                k.Box(s.DarkWood, c + new Vector3(0, 0, -0.008f), new Vector3(0.044f, 0.006f, 0.008f), new Vector3(0, 0, 45));
                break;
        }
    }

    // ---------- Light and fire ----------

    // Hangs from the roof's tie beams (underside at 3.85 m); the one real light of the piece, warm and without shadows.
    static void Chandelier(FurnitureKit k)
    {
        var s = k.S;
        float y = k.Range(2.7f, 3.05f), radius = k.Range(0.5f, 0.85f), hook = y + k.Range(0.45f, 0.65f);
        bool wheel = k.Chance(0.55f);
        k.Shape(wheel ? s.DarkWood : s.Metal, k.Temp(Ring(radius, wheel ? 0.045f : 0.02f, 24)), Up * y, new Vector3(90, 0, 0));
        if (wheel)
        {
            for (int i = 0; i < 2; i++) k.Box(s.DarkWood, Up * y, new Vector3(2 * radius, 0.04f, 0.05f), new Vector3(0, 45 + 90 * i, 0));
            k.Ball(s.DarkWood, Up * y, Vector3.one * 0.12f);
        }
        else
        {
            k.Shape(s.Metal, k.Temp(Ring(radius * 0.45f, 0.015f, 16)), Up * (y + 0.25f), new Vector3(90, 0, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI / 2 * i;
                k.Rod(s.Metal, new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius), new Vector3(Mathf.Cos(a) * radius * 0.45f, y + 0.25f, Mathf.Sin(a) * radius * 0.45f), 0.008f);
            }
        }
        var cup = k.Temp(Lathe(new[] { V(0.012f, -0.012f), V(0.04f, 0), V(0.045f, 0.018f) }, 10));
        int candles = k.Int(5, 9);
        for (int i = 0; i < candles; i++)
        {
            float a = 2 * Mathf.PI * (i + 0.5f) / candles;
            var at = new Vector3(Mathf.Cos(a) * radius, y + 0.03f, Mathf.Sin(a) * radius);
            k.Shape(s.Metal, cup, at);
            Candle(k, at + Up * 0.01f, k.Range(0.08f, 0.16f));
        }
        int chains = wheel ? 4 : 3;
        for (int i = 0; i < chains; i++)
        {
            float a = 2 * Mathf.PI * i / chains + 0.3f;
            k.Rod(s.Metal, new Vector3(Mathf.Cos(a) * radius * 0.95f, y, Mathf.Sin(a) * radius * 0.95f), Up * hook, 0.006f);
        }
        k.Rod(s.Metal, Up * hook, Up * 3.86f, 0.01f);
        k.Ball(s.Metal, Up * hook, Vector3.one * 0.05f);
        k.Light(Up * (y - 0.05f), WarmLight, 13f, 3.2f);
    }

    // Mounted: an iron bracket holding a torch out from the wall. Standing: an iron brazier on a tripod. Glow only, no light.
    static void Torch(FurnitureKit k)
    {
        var s = k.S;
        if (k.Mounted)
        {
            float y = k.Range(1.9f, 2.2f);
            k.Box(s.Metal, new Vector3(0, y, -0.012f), new Vector3(0.09f, 0.22f, 0.024f));
            k.Rod(s.Metal, new Vector3(0, y - 0.06f, -0.02f), new Vector3(0, y + 0.02f, -0.2f), 0.012f);
            k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.02f, -0.03f), V(0.045f, 0.03f) }, 8)), new Vector3(0, y + 0.02f, -0.2f));
            var tip = new Vector3(0, y + 0.32f, -0.27f);
            k.Rod(s.DarkWood, new Vector3(0, y - 0.12f, -0.17f), tip, 0.022f);
            k.Ball(s.Soot, tip, new Vector3(0.06f, 0.08f, 0.06f));
            Fire(k, tip + Up * 0.02f, 0.05f, 3);
            return;
        }
        float h = k.Range(1.3f, 1.6f);
        for (int i = 0; i < 3; i++)
        {
            float a = 2 * Mathf.PI * i / 3 + 0.5f;
            k.Rod(s.Metal, new Vector3(Mathf.Cos(a) * 0.3f, 0, Mathf.Sin(a) * 0.3f), Up * 0.8f, 0.014f);
        }
        k.Rod(s.Metal, Up * 0.6f, Up * h, 0.022f);
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.03f, h - 0.1f), V(0.2f, h), V(0.24f, h + 0.07f) }, 12)), Vector3.zero);
        k.Ball(Glow(new Color(0.7f, 0.15f, 0.04f), 1.5f), Up * (h + 0.07f), new Vector3(0.38f, 0.06f, 0.38f));
        Fire(k, Up * (h + 0.07f), 0.09f, k.Int(4, 6));
    }

    // Stone fireplace against a wall (back at z = 0) with its chimney breast up to the beams, a log fire and a warm light.
    static void Hearth(FurnitureKit k)
    {
        var s = k.S;
        float w = k.Range(1.8f, 2.4f), d = k.Range(0.7f, 0.9f), mantel = k.Range(1.2f, 1.45f), open = w * k.Range(0.5f, 0.6f), openH = mantel - k.Range(0.22f, 0.32f);
        float pillar = (w - open) / 2;
        foreach (float side in new[] { -1f, 1f })
            k.Box(s.Stone, new Vector3(side * (w / 2 - pillar / 2), mantel / 2, -d / 2), new Vector3(pillar, mantel, d));
        k.Box(s.Stone, new Vector3(0, (openH + mantel) / 2, -d / 2), new Vector3(open, mantel - openH, d));
        k.Box(s.Soot, new Vector3(0, openH / 2, -0.08f), new Vector3(open, openH, 0.16f));
        k.Box(s.Stone, new Vector3(0, 0.04f, -d / 2 - 0.15f), new Vector3(w + 0.3f, 0.08f, d + 0.3f));
        k.Box(s.Soot, new Vector3(0, 0.085f, -d / 2), new Vector3(open, 0.01f, d - 0.1f));
        k.Box(k.Chance(0.6f) ? s.DarkWood : s.Stone, new Vector3(0, mantel + 0.06f, -d / 2 - 0.05f), new Vector3(w + 0.2f, 0.12f, d + 0.12f));
        float breast = 3.86f - mantel - 0.12f;
        k.Box(s.Stone, new Vector3(0, mantel + 0.12f + breast / 2, -d / 2 + 0.12f), new Vector3(w * 0.72f, breast, d - 0.24f));
        // Logs on iron dogs, the fire and its embers.
        foreach (float side in new[] { -1f, 1f })
            k.Box(s.Metal, new Vector3(side * open * 0.3f, 0.14f, -d / 2), new Vector3(0.03f, 0.1f, d * 0.6f));
        for (int i = 0; i < 3; i++)
        {
            float x = k.Range(-open * 0.3f, open * 0.3f);
            k.Rod(s.DarkWood, new Vector3(x - open * 0.25f, 0.18f + 0.06f * i, -d / 2 + k.Range(-0.1f, 0.1f)), new Vector3(x + open * 0.25f, 0.18f + 0.06f * i, -d / 2 + k.Range(-0.1f, 0.1f)), 0.05f);
        }
        k.Ball(Glow(new Color(0.8f, 0.2f, 0.04f), 1.6f), new Vector3(0, 0.1f, -d / 2), new Vector3(open * 0.7f, 0.06f, d * 0.6f));
        Fire(k, new Vector3(0, 0.22f, -d / 2), 0.12f, k.Int(5, 7));
        k.Light(new Vector3(0, 0.6f, -d - 0.3f), new Color(1f, 0.55f, 0.25f), 8f, 3f);
        // On the mantel and above it.
        float shelf = mantel + 0.12f;
        Candle(k, new Vector3(-w / 2 + 0.15f, shelf, -d / 2 - 0.05f), k.Range(0.12f, 0.2f));
        Candle(k, new Vector3(w / 2 - 0.15f, shelf, -d / 2 - 0.05f), k.Range(0.12f, 0.2f));
        if (k.Chance(0.6f)) Mug(k, new Vector3(k.Range(-0.4f, 0.4f), shelf, -d / 2 - 0.05f));
        float face = -d + 0.23f; // just in front of the chimney breast
        if (k.Chance(0.5f) || s.Crest != null) Emblem(k, new Vector3(0, mantel + 0.85f, face), 0.42f);
        else Shield(k, new Vector3(0, mantel + 0.85f, face + 0.005f), 0.32f, Quaternion.Euler(-90, 0, 0));
    }

    // ---------- Cloth ----------

    static void Banner(FurnitureKit k)
    {
        if (k.S.Crest != null) { CrestBannerPiece(k); return; }
        var s = k.S;
        float w = k.Range(0.7f, 1.05f), len = k.Mounted ? k.Range(1.6f, 2.3f) : k.Range(1.3f, 1.8f);
        float top = k.Mounted ? k.Range(3.4f, 3.7f) : len + k.Range(0.5f, 0.7f), z = k.Mounted ? -0.07f : 0;
        var main = k.Chance(0.7f) ? s.Cloth : s.Cloth2;
        int tail = k.Int(0, 2);
        Vector2[] outline = tail == 0
            ? new[] { V(-w / 2, 0), V(w / 2, 0), V(w / 2, -len), V(-w / 2, -len) }
            : tail == 1
                ? new[] { V(-w / 2, 0), V(w / 2, 0), V(w / 2, -len), V(0, -len + w * 0.35f), V(-w / 2, -len) }
                : new[] { V(-w / 2, 0), V(w / 2, 0), V(w / 2, -len + w * 0.3f), V(0, -len), V(-w / 2, -len + w * 0.3f) };
        var inset = new Vector2[outline.Length];
        for (int i = 0; i < inset.Length; i++) inset[i] = new Vector2(outline[i].x * 0.86f, -len / 2 + (outline[i].y + len / 2) * 0.94f);
        k.Shape(s.Trim, k.Temp(Extrude(outline, 0.004f)), new Vector3(0, top, z + 0.004f));
        k.Shape(main, k.Temp(Extrude(inset, 0.004f)), new Vector3(0, top, z - 0.003f));
        Charge(k, new Vector3(0, top - len * 0.38f, z - 0.009f), w * 0.55f);
        var rod = k.Chance(0.5f) ? s.Metal : s.DarkWood;
        k.Rod(rod, new Vector3(-w / 2 - 0.1f, top + 0.02f, z), new Vector3(w / 2 + 0.1f, top + 0.02f, z), 0.016f);
        foreach (float x in new[] { -w / 2 - 0.12f, w / 2 + 0.12f }) k.Ball(s.Metal, new Vector3(x, top + 0.02f, z), Vector3.one * 0.05f);
        if (k.Mounted)
        {
            foreach (float x in new[] { -w / 2 - 0.05f, w / 2 + 0.05f }) k.Box(s.Metal, new Vector3(x, top + 0.02f, z / 2), new Vector3(0.02f, 0.03f, -z));
            return;
        }
        k.Rod(s.DarkWood, new Vector3(0, 0, 0.03f), new Vector3(0, top + 0.12f, 0.03f), 0.025f);
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.03f, 0), V(0.04f, 0.04f), V(0, 0.16f) }, 8, true)), new Vector3(0, top + 0.12f, 0.03f));
        k.Box(s.DarkWood, new Vector3(0, 0.03f, 0.03f), new Vector3(0.6f, 0.06f, 0.08f));
        k.Box(s.DarkWood, new Vector3(0, 0.03f, 0.03f), new Vector3(0.08f, 0.06f, 0.6f));
    }

    static void Rug(FurnitureKit k)
    {
        var s = k.S;
        float l = k.Range(1.8f, 3.2f), w = k.Range(1.2f, 2.0f);
        bool first = k.Chance(0.6f);
        var main = first ? s.Cloth : s.Cloth2;
        var dark = Dim(main, first ? s.ClothColor : s.Cloth2Color);
        k.Box(main, new Vector3(0, 0.006f, 0), new Vector3(l, 0.012f, w));
        float b = k.Range(0.07f, 0.14f), inset = k.Range(0.06f, 0.12f);
        Frame(k, s.Trim, l - 2 * inset, w - 2 * inset, b);
        if (k.Chance(0.5f)) Frame(k, dark, l - 2 * inset - 2 * b - 0.08f, w - 2 * inset - 2 * b - 0.08f, b * 0.5f);
        float inner = w - 2 * inset - 2 * b;
        switch (k.Int(0, 2))
        {
            case 0:
                int n = Mathf.Max(1, Mathf.FloorToInt((l - 0.7f) / 0.3f));
                for (int i = 0; i < n; i++) k.Box(s.Trim, new Vector3(-(n - 1) * 0.15f + i * 0.3f, 0.0125f, 0), new Vector3(0.16f, 0.002f, 0.16f), new Vector3(0, 45, 0));
                break;
            case 1:
                k.Box(s.Trim, new Vector3(0, 0.0125f, 0), new Vector3(inner * 0.55f, 0.002f, inner * 0.55f), new Vector3(0, 45, 0));
                k.Box(dark, new Vector3(0, 0.0135f, 0), new Vector3(inner * 0.35f, 0.002f, inner * 0.35f), new Vector3(0, 45, 0));
                break;
            default:
                int bands = k.Int(3, 6);
                for (int i = 0; i < bands; i++) k.Box(s.Trim, new Vector3(-l * 0.3f + i * l * 0.6f / (bands - 1), 0.0125f, 0), new Vector3(0.06f, 0.002f, inner));
                break;
        }
        var fringe = Tinted(PaperColors[1], Weave, 0.3f, 0.05f);
        int threads = Mathf.FloorToInt(w / 0.06f);
        foreach (float end in new[] { -1f, 1f })
            for (int i = 0; i < threads; i++)
                k.Box(fringe, new Vector3(end * (l / 2 + 0.035f), 0.003f, -w / 2 + (i + 0.5f) * w / threads), new Vector3(0.07f, 0.004f, 0.014f));
    }

    static void Frame(FurnitureKit k, Finish f, float l, float w, float b)
    {
        k.Box(f, new Vector3(0, 0.0125f, -w / 2 + b / 2), new Vector3(l, 0.002f, b));
        k.Box(f, new Vector3(0, 0.0125f, w / 2 - b / 2), new Vector3(l, 0.002f, b));
        k.Box(f, new Vector3(-l / 2 + b / 2, 0.0125f, 0), new Vector3(b, 0.002f, w - 2 * b));
        k.Box(f, new Vector3(l / 2 - b / 2, 0.0125f, 0), new Vector3(b, 0.002f, w - 2 * b));
    }

    // Wooden bed (headboard at +z, foot at -z): timber frame, mattress, pillow, blanket in guild dye and trim.
    static void Bed(FurnitureKit k)
    {
        var s = k.S;
        float w = k.Range(0.95f, 1.1f), l = k.Range(1.9f, 2.08f), frameY = k.Range(0.32f, 0.38f), post = 0.07f * s.Heft;
        float headH = k.Range(0.92f, 1.08f), footH = k.Range(0.52f, 0.62f);
        float px = w / 2 - post / 2, pz = l / 2 - post / 2;
        foreach (float x in new[] { -px, px })
        {
            k.Box(s.DarkWood, new Vector3(x, headH / 2, pz), new Vector3(post, headH, post));
            k.Box(s.DarkWood, new Vector3(x, footH / 2, -pz), new Vector3(post, footH, post));
            k.Box(s.Wood, new Vector3(x, frameY - 0.06f, 0), new Vector3(0.04f, 0.12f, l - 2 * post));
        }
        k.Box(s.Wood, new Vector3(0, (frameY + headH - 0.06f) / 2, pz), new Vector3(w - 2 * post, headH - frameY, 0.035f));
        k.Box(s.DarkWood, new Vector3(0, headH - 0.02f, pz), new Vector3(w + 0.04f, 0.06f, post * 1.1f));
        k.Box(s.Wood, new Vector3(0, (frameY + footH - 0.06f) / 2, -pz), new Vector3(w - 2 * post, footH - frameY, 0.035f));
        k.Box(s.DarkWood, new Vector3(0, footH - 0.02f, -pz), new Vector3(w + 0.03f, 0.05f, post * 1.05f));
        if (s.Studded)
            foreach (float x in new[] { -px, px })
                foreach (float z in new[] { -pz, pz })
                    k.Ball(s.Metal, new Vector3(x, (z > 0 ? headH : footH) + 0.025f, z), Vector3.one * 0.06f);

        float mattH = 0.16f;
        var linen = Tinted(PaperColors[0], Weave, 0.3f, 0.05f);
        k.Box(linen, new Vector3(0, frameY + mattH / 2, 0), new Vector3(w - 0.08f, mattH, l - 0.12f));
        k.Box(PaperOf(2), new Vector3(0, frameY + mattH + 0.045f, pz - 0.24f), new Vector3(w * 0.62f, 0.09f, 0.34f));
        var blanket = k.Chance(0.6f) ? s.Cloth : s.Cloth2;
        float blankL = l * 0.62f, blankZ = -l * 0.16f;
        k.Box(blanket, new Vector3(0, frameY + mattH + 0.015f, blankZ), new Vector3(w - 0.05f, 0.03f, blankL));
        k.Box(s.Trim, new Vector3(0, frameY + mattH + 0.032f, blankZ + blankL / 2 - 0.05f), new Vector3(w - 0.05f, 0.008f, 0.1f));
    }

    const float ManaLampHeightMin = 3.05f, ManaLampHeightMax = 3.45f;
    const float ManaLampPlinthWidth = 0.40f, ManaLampPlinthHeight = 0.14f, ManaLampPlinthCapHeight = 0.08f;
    const float ManaLampArmReachMin = 0.24f, ManaLampArmReachMax = 0.29f;
    const float ManaLampCrystalEmission = 1.9f, ManaLampRuneEmission = 1.3f;
    public const float ManaLampLightRange = 11f, ManaLampLightIntensity = 3.2f;
    static readonly Color[] ManaLampColors =
    {
        new Color(0.76f, 0.97f, 1.00f), // cyan-white
        new Color(0.36f, 0.74f, 1.00f), // azure
        new Color(0.72f, 0.58f, 1.00f), // pale violet
    };
    static Finish manaLampGlass;
    static Finish ManaLampGlass => manaLampGlass.Material
        ? manaLampGlass
        : manaLampGlass = new Finish(CombatFx.Transparent(new Color(0.76f, 0.92f, 0.98f, 0.18f), Color.black), 1);

    // Medieval wrought-iron street lamp powered by a floating mana crystal: stone plinth, lathe-turned base and collars,
    // curled scroll bracket arm, forged lantern cage with glass panels, floating faceted crystal, rune ring and cool point light.
    static void ManaLamp(FurnitureKit k)
    {
        var s = k.S;
        float totalH = k.Range(ManaLampHeightMin, ManaLampHeightMax);
        float armReach = k.Range(ManaLampArmReachMin, ManaLampArmReachMax);
        var crystalColor = ManaLampColors[k.Int(0, ManaLampColors.Length - 1)];
        int cageSides = k.Chance(0.5f) ? 4 : 6;
        float cageH = k.Range(0.32f, 0.38f);
        float cageR = k.Range(0.095f, 0.115f);
        float botR = cageR * 0.72f;

        // Stepped stone plinth sitting squarely on y = 0.
        float plinthTop = ManaLampPlinthHeight + ManaLampPlinthCapHeight;
        k.Box(s.Stone, new Vector3(0, ManaLampPlinthHeight * 0.5f, 0), new Vector3(ManaLampPlinthWidth, ManaLampPlinthHeight, ManaLampPlinthWidth));
        k.Box(s.Stone, new Vector3(0, ManaLampPlinthHeight + ManaLampPlinthCapHeight * 0.5f, 0),
            new Vector3(ManaLampPlinthWidth * 0.80f, ManaLampPlinthCapHeight, ManaLampPlinthWidth * 0.80f));

        // Lathe-turned wrought-iron base, tapered post, decorative mid/upper collars and top finial spear.
        float baseTop = plinthTop + 0.36f;
        float shaftTop = totalH - 0.16f;
        float midCollarY = Mathf.Lerp(baseTop, shaftTop, k.Range(0.42f, 0.52f));
        float armBaseY = shaftTop - 0.24f;
        var postProfile = new List<Vector2>
        {
            V(0.13f, plinthTop), V(0.125f, plinthTop + 0.04f), V(0.095f, plinthTop + 0.09f),
            V(0.115f, plinthTop + 0.15f), V(0.085f, plinthTop + 0.22f), V(0.056f, plinthTop + 0.30f),
            V(0.046f, baseTop),
            V(0.042f, midCollarY - 0.04f), V(0.062f, midCollarY - 0.015f), V(0.062f, midCollarY + 0.015f), V(0.039f, midCollarY + 0.04f),
            V(0.034f, armBaseY - 0.05f), V(0.058f, armBaseY - 0.02f), V(0.058f, armBaseY + 0.02f), V(0.032f, armBaseY + 0.05f),
            V(0.030f, shaftTop),
        };
        k.Shape(s.Metal, k.Temp(Lathe(postProfile, 10)), Vector3.zero);
        k.Shape(s.Metal, k.Temp(Lathe(new[]
        {
            V(0.042f, shaftTop), V(0.048f, shaftTop + 0.028f), V(0.022f, shaftTop + 0.06f), V(0f, totalH),
        }, 8, true)), Vector3.zero);

        // Curled wrought-iron bracket arm (gooseneck arch) extending forward (-z), lower S-scroll brace, and small back curl.
        float armPeakY = Mathf.Min(totalH - 0.04f, shaftTop + 0.02f);
        float hangY = armPeakY - 0.09f;
        var armPath = new[]
        {
            new Vector3(0, armBaseY, -0.02f),
            new Vector3(0, armBaseY + 0.16f, -armReach * 0.25f),
            new Vector3(0, armPeakY, -armReach * 0.56f),
            new Vector3(0, armPeakY - 0.02f, -armReach * 0.86f),
            new Vector3(0, hangY, -armReach),
        };
        k.Shape(s.Metal, k.Temp(Tube(armPath, 0.015f, 0.011f, 6)), Vector3.zero);

        // Lower volute scroll curling gracefully under the bracket arm.
        var scrollPath = new[]
        {
            new Vector3(0, armBaseY - 0.34f, -0.025f),
            new Vector3(0, armBaseY - 0.20f, -armReach * 0.45f),
            new Vector3(0, armBaseY - 0.04f, -armReach * 0.72f),
            new Vector3(0, armBaseY + 0.08f, -armReach * 0.62f),
            new Vector3(0, armBaseY + 0.06f, -armReach * 0.44f),
            new Vector3(0, armBaseY - 0.02f, -armReach * 0.48f),
        };
        k.Shape(s.Metal, k.Temp(Tube(scrollPath, 0.011f, 0.008f, 6)), Vector3.zero);

        // Short forged counter-scroll behind the collar (+z, stays inside plinth footprint).
        var backScroll = new[]
        {
            new Vector3(0, armBaseY - 0.14f, 0.025f),
            new Vector3(0, armBaseY - 0.06f, 0.10f),
            new Vector3(0, armBaseY + 0.04f, 0.12f),
            new Vector3(0, armBaseY + 0.06f, 0.07f),
        };
        k.Shape(s.Metal, k.Temp(Tube(backScroll, 0.010f, 0.007f, 6)), Vector3.zero);

        // Hanging ring and forged iron lantern cage at -armReach.
        float lanternZ = -armReach;
        k.Shape(s.Metal, k.Temp(Ring(0.022f, 0.006f, 10)), new Vector3(0, hangY - 0.018f, lanternZ), new Vector3(0, 90f, 0));
        float capTopY = hangY - 0.032f;
        float eavesY = capTopY - 0.10f;
        float cageBotY = eavesY - cageH;
        float lanternMidY = (eavesY + cageBotY) * 0.5f;
        float cageYaw = cageSides == 4 ? 45f : 0f;

        k.Push(new Vector3(0, 0, lanternZ), cageYaw);
        // Peaked lantern roof cap and bottom tray with drop finial.
        k.Shape(s.Metal, k.Temp(Lathe(new[]
        {
            V(cageR * 1.04f, eavesY - 0.018f), V(cageR * 1.18f, eavesY), V(cageR * 0.55f, eavesY + 0.055f), V(0f, capTopY),
        }, cageSides, true)), Vector3.zero);
        k.Shape(s.Metal, k.Temp(Lathe(new[]
        {
            V(0f, cageBotY - 0.085f), V(botR * 0.52f, cageBotY - 0.035f), V(botR * 1.10f, cageBotY), V(botR * 1.02f, cageBotY + 0.018f),
        }, cageSides, true)), Vector3.zero);

        // Corner iron struts and top/bottom horizontal cage bars.
        for (int i = 0; i < cageSides; i++)
        {
            float a0 = 2f * Mathf.PI * i / cageSides;
            float a1 = 2f * Mathf.PI * ((i + 1) % cageSides) / cageSides;
            var b0 = new Vector3(Mathf.Cos(a0) * botR, cageBotY + 0.01f, Mathf.Sin(a0) * botR);
            var t0 = new Vector3(Mathf.Cos(a0) * cageR, eavesY - 0.01f, Mathf.Sin(a0) * cageR);
            var b1 = new Vector3(Mathf.Cos(a1) * botR, cageBotY + 0.01f, Mathf.Sin(a1) * botR);
            var t1 = new Vector3(Mathf.Cos(a1) * cageR, eavesY - 0.01f, Mathf.Sin(a1) * cageR);
            k.Rod(s.Metal, b0, t0, 0.008f);
            k.Rod(s.Metal, b0, b1, 0.007f);
            k.Rod(s.Metal, t0, t1, 0.007f);
        }

        // Translucent glass panels recessed slightly inside the iron struts.
        k.Shape(ManaLampGlass, k.Temp(Lathe(new[]
        {
            V(botR * 0.88f, cageBotY + 0.018f), V(cageR * 0.88f, eavesY - 0.018f),
        }, cageSides, true)), Vector3.zero);

        // Floating faceted mana crystal (no fire, cold magical light) and thin glowing rune ring below it.
        var crystalGlow = ManaLampGlow(crystalColor, ManaLampCrystalEmission);
        var runeGlow = ManaLampGlow(crystalColor, ManaLampRuneEmission);
        float ch = cageH * k.Range(0.54f, 0.62f);
        float cr = cageR * k.Range(0.36f, 0.44f);
        float crystalBotY = lanternMidY - ch * 0.44f;
        k.Shape(crystalGlow, k.Temp(Lathe(new[]
        {
            V(0f, 0f), V(cr * 0.86f, ch * 0.30f), V(cr, ch * 0.64f), V(0f, ch),
        }, 6, true)), Up * crystalBotY, new Vector3(0f, k.Range(0f, 60f), 0f));
        k.Shape(runeGlow, k.Temp(Ring(cr * 1.55f, 0.005f, 18)), Up * (crystalBotY - 0.025f), new Vector3(90f, 0f, 0f));
        k.LightsCastShadows = true; // author's call (2026-11-22): the lamps need shadows to look right; the Low graphics level switches them off
        k.Light(Up * (crystalBotY + ch * 0.5f), Color.Lerp(crystalColor, Color.white, 0.25f), ManaLampLightRange, ManaLampLightIntensity);
        k.Pop();
    }

    // ---------- Outdoor plaza and avenue pieces ----------

    const float PlazaBenchLengthMin = 1.50f, PlazaBenchLengthMax = 2.00f;
    const float PlazaBenchDepthMin = 0.42f, PlazaBenchDepthMax = 0.50f;
    const float PlazaBenchHeightMin = 0.44f, PlazaBenchHeightMax = 0.48f;
    const float PlazaBenchBackHeight = 0.44f;

    // stone: the seat's material, now its own piece (author, 2026-12-07); the old roll still runs so the rest of the seed stays.
    static void PlazaBench(FurnitureKit k, bool stone)
    {
        var s = k.S;
        float length = k.Range(PlazaBenchLengthMin, PlazaBenchLengthMax);
        float depth = k.Range(PlazaBenchDepthMin, PlazaBenchDepthMax);
        float height = k.Range(PlazaBenchHeightMin, PlazaBenchHeightMax);
        bool stoneSeat = k.Chance(0.45f);
        stoneSeat = stone;
        bool hasBack = k.Chance(0.60f);
        bool ironLegs = stoneSeat ? k.Chance(0.35f) : k.Chance(0.75f);
        if (stone) ironLegs = false; // a slab on iron legs read as wood in the captures: the stone bench is stone all through
        float endX = length * 0.5f - 0.18f;
        float seatThick = stoneSeat ? 0.075f : 0.046f;
        float legTop = height - seatThick;

        if (stoneSeat)
        {
            k.Box(s.Stone, new Vector3(0f, height - seatThick * 0.5f, 0f), new Vector3(length, seatThick, depth));
            k.Box(s.Stone, new Vector3(0f, legTop - 0.025f, 0f), new Vector3(length - 0.10f, 0.05f, depth * 0.78f));
        }
        else
        {
            const int Planks = 3;
            float plankDepth = (depth - 0.03f) / Planks;
            for (int i = 0; i < Planks; i++)
            {
                float pz = -depth * 0.5f + plankDepth * (i + 0.5f) + i * 0.015f;
                k.Box(s.Planks, new Vector3(0f, height - seatThick * 0.5f, pz), new Vector3(length, seatThick, plankDepth - 0.008f));
            }
            var rail = ironLegs ? s.Metal : s.DarkWood;
            foreach (float rz in new[] { -depth * 0.34f, depth * 0.34f })
                k.Box(rail, new Vector3(0f, legTop - 0.018f, rz), new Vector3(length - 0.16f, 0.036f, 0.04f));
        }

        foreach (float x in new[] { -endX, endX })
        {
            if (ironLegs)
            {
                foreach (float zSign in new[] { -1f, 1f })
                {
                    float fz = zSign * (depth * 0.44f);
                    float tz = zSign * (depth * 0.36f);
                    k.Box(s.Metal, new Vector3(x, 0.014f, fz), new Vector3(0.08f, 0.028f, 0.09f));
                    k.Rod(s.Metal, new Vector3(x, 0.025f, fz), new Vector3(x, legTop, tz), 0.022f);
                }
                k.Rod(s.Metal, new Vector3(x, legTop * 0.38f, -depth * 0.38f), new Vector3(x, legTop * 0.38f, depth * 0.38f), 0.014f);
                if (hasBack)
                {
                    var arm = new[]
                    {
                        new Vector3(x, height, -depth * 0.38f),
                        new Vector3(x, height + 0.16f, -depth * 0.28f),
                        new Vector3(x, height + 0.18f, depth * 0.08f),
                        new Vector3(x, height + 0.14f, depth * 0.42f),
                    };
                    k.Shape(s.Metal, k.Temp(Tube(arm, 0.016f, 0.014f, 6)), Vector3.zero);
                }
            }
            else
            {
                k.Box(s.Stone, new Vector3(x, 0.035f, 0f), new Vector3(0.22f, 0.07f, depth * 0.94f));
                k.Box(s.Stone, new Vector3(x, (legTop + 0.07f) * 0.5f, 0f), new Vector3(0.15f, Mathf.Max(0.05f, legTop - 0.07f), depth * 0.80f));
            }
        }
        if (ironLegs) k.Rod(s.Metal, new Vector3(-endX, legTop * 0.36f, 0f), new Vector3(endX, legTop * 0.36f, 0f), 0.015f);

        int plazaSeats = Mathf.Max(1, Mathf.FloorToInt((length - 0.2f) / BenchSeatWidth));
        for (int i = 0; i < plazaSeats; i++)
            k.Seat(new Vector3((i + 0.5f - plazaSeats / 2f) * (length - 0.2f) / plazaSeats, height, hasBack ? depth * 0.44f - 0.04f : depth / 2 - 0.01f));
        if (!hasBack) return;
        float backTopY = height + PlazaBenchBackHeight;
        float backTopZ = depth * 0.44f + 0.07f;
        float backBotZ = depth * 0.44f - 0.02f;
        var postFinish = ironLegs ? s.Metal : (stoneSeat ? s.Stone : s.DarkWood);
        foreach (float x in new[] { -endX, 0f, endX })
        {
            if (x == 0f && length < 1.75f) continue;
            k.Beam(postFinish, new Vector3(x, legTop, backBotZ), new Vector3(x, backTopY, backTopZ), 0.042f, 0.042f);
        }
        if (stoneSeat)
        {
            k.Beam(s.Stone, new Vector3(0f, height + 0.22f, Mathf.Lerp(backBotZ, backTopZ, 0.55f)),
                new Vector3(0f, backTopY - 0.04f, backTopZ - 0.01f), length - 0.08f, 0.06f);
        }
        else
        {
            for (int r = 0; r < 2; r++)
            {
                float t = r == 0 ? 0.48f : 0.86f;
                float ry = Mathf.Lerp(height, backTopY, t);
                float rz = Mathf.Lerp(backBotZ, backTopZ, t);
                k.Box(s.Planks, new Vector3(0f, ry, rz), new Vector3(length - 0.06f, 0.10f, 0.028f), new Vector3(-9f, 0f, 0f));
            }
        }
    }

    static readonly Color[] TerracottaColors =
    {
        new Color(0.74f, 0.36f, 0.22f),
        new Color(0.68f, 0.31f, 0.19f),
        new Color(0.79f, 0.44f, 0.27f),
    };
    static readonly Color GardenSoilColor = new Color(0.24f, 0.17f, 0.12f);
    static readonly Color[] FallbackPetalColors =
    {
        new Color(0.92f, 0.78f, 0.18f),
        new Color(0.92f, 0.88f, 0.78f),
        new Color(0.56f, 0.34f, 0.78f),
        new Color(0.84f, 0.30f, 0.26f),
    };
    static readonly Color FallbackLeafColor = new Color(0.22f, 0.46f, 0.19f);

    static Finish GardenSoilFinish() => Tinted(GardenSoilColor, Plaster, 0.8f, 0.05f);

    static void PickPlantIndices(FurnitureKit k, int[] flowerKinds, int[] grassKinds, int[] shrubKinds,
        out int flowerKind, out int grassKind, out int shrubKind)
    {
        flowerKind = flowerKinds.Length > 0 ? flowerKinds[k.Int(0, flowerKinds.Length - 1)] : -1;
        grassKind = grassKinds.Length > 0 ? grassKinds[k.Int(0, grassKinds.Length - 1)] : -1;
        shrubKind = shrubKinds.Length > 0 ? shrubKinds[k.Int(0, shrubKinds.Length - 1)] : -1;
    }

    // maxWidth > 0: the clump is narrowed (not shortened) to fit it. The meadow flowers are 4-5 times wider than tall: scaled by
    // height alone a pot's flowers spread 1.7-2.2 m, leaves hanging in the air beside the pot (FALLOS 2026-12-07 #13).
    static void SpawnNonCollidingPlant(Transform parent, int kindIndex, Vector3 at, float yaw, float wantedHeight, float maxWidth = 0f)
    {
        if (kindIndex < 0 || kindIndex >= Greenery.Kinds.Count) return;
        float kindH = Mathf.Max(0.05f, Greenery.Kinds[kindIndex].Height);
        float scale = wantedHeight / kindH;
        var holder = new GameObject("Planta", typeof(NonCollidingPlant)).transform;
        holder.SetParent(parent, false);
        holder.localPosition = at;
        Greenery.SpawnPlant(holder, kindIndex, Vector3.zero, yaw, scale);
        var b = new Bounds();
        bool any = false;
        foreach (var r in holder.GetComponentsInChildren<Renderer>())
        {
            r.gameObject.AddComponent<NonCollidingPlant>();
            if (any) b.Encapsulate(r.bounds); else { b = r.bounds; any = true; }
        }
        float width = any ? Mathf.Max(b.size.x, b.size.z) / Mathf.Max(1e-4f, holder.lossyScale.x) : 0f;
        if (maxWidth > 0f && width > maxWidth) holder.localScale = new Vector3(maxWidth / width, 1f, maxWidth / width);
    }

    static void ProceduralBloomFallback(FurnitureKit k, Vector3 at, float height, Color petalColor)
    {
        var stem = Tinted(FallbackLeafColor, Plaster, 0.4f, 0.2f);
        var petal = Plain(petalColor, 0f, 0.25f);
        k.Rod(stem, at, at + Up * height, 0.010f);
        k.Ball(petal, at + Up * height, new Vector3(height * 0.35f, height * 0.20f, height * 0.35f));
        for (int b = 0; b < 3; b++)
        {
            float a = b * 2.094f;
            k.Box(stem, at + new Vector3(Mathf.Cos(a) * 0.03f, height * 0.35f, Mathf.Sin(a) * 0.03f),
                new Vector3(0.05f, 0.012f, 0.025f), new Vector3(0f, -a * Mathf.Rad2Deg, 25f));
        }
    }

    static void AddPottedPlant(FurnitureKit k, Vector3 at, float height, float baseRadius, int potSides,
        int flowerKind, int grassKind, Color petalColor, float yaw)
    {
        var s = k.S;
        bool terracotta = k.Chance(0.62f);
        var potFinish = terracotta
            ? Tinted(TerracottaColors[k.Int(0, TerracottaColors.Length - 1)], Plaster, 1.2f, 0.16f)
            : s.Stone;
        float topR = baseRadius * (1.28f + 0.08f * (s.Heft - 1f));
        float bellyR = topR * 0.96f;
        float rimTop = height;
        float rimBot = height - 0.055f;
        float innerR = topR * 0.84f;
        float soilY = height - 0.045f;

        // Carved stone foot pad keeps every pot grounded at y = 0 and carrying the guild stone finish.
        k.Shape(s.Stone, k.Temp(Lathe(new[] { V(baseRadius * 1.06f, 0f), V(baseRadius * 1.02f, 0.03f), V(0f, 0.03f) }, potSides)), at);
        k.Shape(potFinish, k.Temp(Lathe(new[]
        {
            V(baseRadius * 0.94f, 0.025f),
            V(bellyR, height * 0.65f),
            V(topR, rimBot),
            V(topR * 1.09f, rimBot + 0.015f),
            V(topR * 1.09f, rimTop),
            V(innerR, rimTop),
            V(innerR * 0.94f, soilY - 0.02f),
        }, potSides)), at);
        k.Shape(GardenSoilFinish(), k.Temp(Lathe(new[] { V(0f, soilY - 0.01f), V(innerR * 0.96f, soilY - 0.01f), V(0f, soilY + 0.02f) }, potSides)), at);

        var worldSoil = at + new Vector3(0f, soilY, 0f);
        var flowers = Greenery.Of(GreeneryRole.Flower);
        if (flowers.Length > 0 && flowerKind >= 0)
        {
            float flowerH = height * k.Range(0.75f, 1.05f);
            float grassH = height * k.Range(0.45f, 0.65f);
            float gx = Mathf.Cos(yaw * Mathf.Deg2Rad) * innerR * 0.35f;
            float gz = Mathf.Sin(yaw * Mathf.Deg2Rad) * innerR * 0.35f;
            k.OnBuilt(root =>
            {
                SpawnNonCollidingPlant(root.transform, flowerKind, worldSoil, yaw, flowerH, topR * PotPlantSpread);
                if (grassKind >= 0)
                    SpawnNonCollidingPlant(root.transform, grassKind, worldSoil + new Vector3(gx, -0.005f, gz), yaw + 75f, grassH, topR * PotGrassSpread);
            });
        }
        else
        {
            ProceduralBloomFallback(k, worldSoil, height * 0.65f, petalColor);
        }
    }

    const float PotPlantSpread = 3.2f;  // widest flower clump over a pot, in rim radii (the rim spans 2.2): it may lean out a little
    const float PotGrassSpread = 2.4f;  // the grass tuft beside it
    const float SinglePotHeightMin = 0.40f, SinglePotHeightMax = 0.52f;
    const float SinglePotBaseRadiusMin = 0.16f, SinglePotBaseRadiusMax = 0.21f;

    static void FlowerPot(FurnitureKit k)
    {
        float h = k.Range(SinglePotHeightMin, SinglePotHeightMax);
        float r = k.Range(SinglePotBaseRadiusMin, SinglePotBaseRadiusMax);
        PickPlantIndices(k, Greenery.Of(GreeneryRole.Flower), Greenery.Of(GreeneryRole.Grass), System.Array.Empty<int>(),
            out int flowerKind, out int grassKind, out _);
        AddPottedPlant(k, Vector3.zero, h, r, 14, flowerKind, grassKind, k.Pick(FallbackPetalColors), k.Range(0f, 360f));
    }

    static void FlowerPots(FurnitureKit k)
    {
        int count = k.Int(2, 3);
        float clusterYaw = k.Range(0f, 360f);
        var flowers = Greenery.Of(GreeneryRole.Flower);
        var grass = Greenery.Of(GreeneryRole.Grass);
        float[] heights = count == 2
            ? new[] { k.Range(0.42f, 0.50f), k.Range(0.30f, 0.36f) }
            : new[] { k.Range(0.44f, 0.52f), k.Range(0.34f, 0.40f), k.Range(0.26f, 0.31f) };
        float[] radii = count == 2
            ? new[] { k.Range(0.16f, 0.19f), k.Range(0.13f, 0.15f) }
            : new[] { k.Range(0.16f, 0.19f), k.Range(0.13f, 0.15f), k.Range(0.11f, 0.13f) };
        Vector3[] offsets = count == 2
            ? new[] { new Vector3(-0.15f, 0f, -0.05f), new Vector3(0.19f, 0f, 0.08f) }
            : new[] { new Vector3(-0.08f, 0f, 0.15f), new Vector3(0.20f, 0f, -0.04f), new Vector3(-0.18f, 0f, -0.16f) };

        for (int i = 0; i < count; i++)
        {
            PickPlantIndices(k, flowers, grass, System.Array.Empty<int>(), out int fk, out int gk, out _);
            var localOff = Quaternion.Euler(0f, clusterYaw, 0f) * offsets[i];
            AddPottedPlant(k, localOff, heights[i], radii[i], 12, fk, gk, k.Pick(FallbackPetalColors), k.Range(0f, 360f));
        }
    }

    const float PlanterLengthMin = 1.52f, PlanterLengthMax = 1.68f;
    const float PlanterWidthMin = 0.46f, PlanterWidthMax = 0.54f;
    const float PlanterHeightMin = 0.40f, PlanterHeightMax = 0.48f;
    const int PlanterShrubCountMin = 2, PlanterShrubCountMax = 3;
    const int PlanterFlowerCount = 5;

    static void Planter(FurnitureKit k, bool stone)
    {
        var s = k.S;
        float l = k.Range(PlanterLengthMin, PlanterLengthMax);
        float w = k.Range(PlanterWidthMin, PlanterWidthMax);
        float h = k.Range(PlanterHeightMin, PlanterHeightMax);
        bool stoneBox = k.Chance(0.45f);
        stoneBox = stone;
        float wall = stoneBox ? 0.065f : 0.045f;
        float soilY = h - 0.065f;

        if (stoneBox)
        {
            k.Box(s.Stone, new Vector3(0f, 0.04f, 0f), new Vector3(l + 0.06f, 0.08f, w + 0.06f));
            k.Box(s.Stone, new Vector3(0f, soilY * 0.5f, 0f), new Vector3(l - 0.02f, soilY, w - 0.02f));
            foreach (float sx in new[] { -(l - wall) * 0.5f, (l - wall) * 0.5f })
                k.Box(s.Stone, new Vector3(sx, h - 0.04f, 0f), new Vector3(wall, 0.08f, w));
            foreach (float sz in new[] { -(w - wall) * 0.5f, (w - wall) * 0.5f })
                k.Box(s.Stone, new Vector3(0f, h - 0.04f, sz), new Vector3(l, 0.08f, wall));
            k.Box(s.Stone, new Vector3(0f, h - 0.015f, -w * 0.5f + wall * 0.3f), new Vector3(l + 0.05f, 0.03f, wall * 1.3f));
            k.Box(s.Stone, new Vector3(0f, h - 0.015f, w * 0.5f - wall * 0.3f), new Vector3(l + 0.05f, 0.03f, wall * 1.3f));
            foreach (float sx in new[] { -l * 0.5f + 0.03f, l * 0.5f - 0.03f })
                k.Box(s.Stone, new Vector3(sx, h - 0.015f, 0f), new Vector3(wall * 1.3f, 0.03f, w + 0.05f));
        }
        else
        {
            foreach (float px in new[] { -l * 0.5f + 0.04f, l * 0.5f - 0.04f })
                foreach (float pz in new[] { -w * 0.5f + 0.04f, w * 0.5f - 0.04f })
                    k.Box(s.DarkWood, new Vector3(px, h * 0.5f, pz), new Vector3(0.08f, h, 0.08f));
            foreach (float sx in new[] { -(l - wall) * 0.5f, (l - wall) * 0.5f })
                k.Box(s.Planks, new Vector3(sx, h * 0.5f, 0f), new Vector3(wall, h - 0.04f, w - 0.04f));
            foreach (float sz in new[] { -(w - wall) * 0.5f, (w - wall) * 0.5f })
                k.Box(s.Planks, new Vector3(0f, h * 0.5f, sz), new Vector3(l - 0.04f, h - 0.04f, wall));
            foreach (float sz in new[] { -(w - wall) * 0.5f, (w - wall) * 0.5f })
                k.Box(s.DarkWood, new Vector3(0f, h - 0.02f, sz), new Vector3(l + 0.03f, 0.04f, wall * 1.4f));
            foreach (float sx in new[] { -(l - wall) * 0.5f, (l - wall) * 0.5f })
                k.Box(s.DarkWood, new Vector3(sx, h - 0.02f, 0f), new Vector3(wall * 1.4f, 0.04f, w + 0.03f));
            k.Box(s.Metal, new Vector3(0f, 0.14f, -w * 0.5f - 0.004f), new Vector3(l - 0.06f, 0.022f, 0.008f));
            k.Box(s.Metal, new Vector3(0f, 0.14f, w * 0.5f + 0.004f), new Vector3(l - 0.06f, 0.022f, 0.008f));
        }

        k.Box(GardenSoilFinish(), new Vector3(0f, soilY - 0.03f, 0f), new Vector3(l - wall * 2.1f, 0.06f, w - wall * 2.1f));

        var flowers = Greenery.Of(GreeneryRole.Flower);
        var shrubs = Greenery.Of(GreeneryRole.Shrub);
        var grass = Greenery.Of(GreeneryRole.Grass);
        int shrubCount = k.Int(PlanterShrubCountMin, PlanterShrubCountMax);
        var spawns = new List<(int kind, Vector3 at, float yaw, float wantedHeight)>();
        for (int i = 0; i < shrubCount; i++)
        {
            if (shrubs.Length == 0) break;
            float t = shrubCount == 1 ? 0.5f : i / (float)(shrubCount - 1);
            float sx = Mathf.Lerp(-l * 0.30f, l * 0.30f, t) + k.Range(-0.08f, 0.08f);
            float sz = k.Range(-w * 0.14f, w * 0.14f);
            spawns.Add((shrubs[k.Int(0, shrubs.Length - 1)], new Vector3(sx, soilY, sz), k.Range(0f, 360f), k.Range(0.32f, 0.48f)));
        }
        for (int i = 0; i < PlanterFlowerCount; i++)
        {
            float fx = Mathf.Lerp(-l * 0.38f, l * 0.38f, i / (float)(PlanterFlowerCount - 1)) + k.Range(-0.06f, 0.06f);
            float fz = k.Range(-w * 0.24f, w * 0.24f);
            if (flowers.Length > 0)
            {
                spawns.Add((flowers[k.Int(0, flowers.Length - 1)], new Vector3(fx, soilY, fz), k.Range(0f, 360f), k.Range(0.24f, 0.38f)));
                if (grass.Length > 0 && i % 2 == 0)
                    spawns.Add((grass[k.Int(0, grass.Length - 1)], new Vector3(fx + k.Range(-0.06f, 0.06f), soilY, fz * 0.6f), k.Range(0f, 360f), k.Range(0.16f, 0.24f)));
            }
            else
            {
                ProceduralBloomFallback(k, new Vector3(fx, soilY, fz), k.Range(0.22f, 0.32f), k.Pick(FallbackPetalColors));
            }
        }
        if (spawns.Count > 0)
        {
            k.OnBuilt(root =>
            {
                foreach (var sp in spawns) SpawnNonCollidingPlant(root.transform, sp.kind, sp.at, sp.yaw, sp.wantedHeight);
            });
        }
    }

    const float StreetLampHeightMin = 2.50f, StreetLampHeightMax = 2.82f;
    const float StreetLampPlinthWidth = 0.32f, StreetLampPlinthHeight = 0.12f;
    const float StreetLampArmReachMin = 0.22f, StreetLampArmReachMax = 0.27f;
    public const float StreetLampLightRange = 8f, StreetLampLightIntensity = 2.0f;

    // Shared wrought-iron post and warm candle lantern used by both StreetLamp and BannerLamp.
    static void BuildStreetLampCore(FurnitureKit k, out float postTopY, out float armBaseY, out float armReach)
    {
        var s = k.S;
        float totalH = k.Range(StreetLampHeightMin, StreetLampHeightMax);
        armReach = k.Range(StreetLampArmReachMin, StreetLampArmReachMax);
        int cageSides = k.Chance(0.5f) ? 4 : 6;
        float cageH = k.Range(0.26f, 0.32f);
        float cageR = k.Range(0.085f, 0.10f);
        float botR = cageR * 0.72f;

        k.Box(s.Stone, new Vector3(0f, StreetLampPlinthHeight * 0.5f, 0f), new Vector3(StreetLampPlinthWidth, StreetLampPlinthHeight, StreetLampPlinthWidth));
        float baseTop = StreetLampPlinthHeight + 0.26f;
        postTopY = totalH - 0.14f;
        float midCollarY = Mathf.Lerp(baseTop, postTopY, k.Range(0.42f, 0.54f));
        armBaseY = postTopY - 0.20f;
        k.Shape(s.Metal, k.Temp(Lathe(new[]
        {
            V(0.105f, StreetLampPlinthHeight), V(0.095f, StreetLampPlinthHeight + 0.06f),
            V(0.068f, StreetLampPlinthHeight + 0.16f), V(0.040f, baseTop),
            V(0.036f, midCollarY - 0.03f), V(0.052f, midCollarY), V(0.034f, midCollarY + 0.03f),
            V(0.030f, armBaseY - 0.03f), V(0.050f, armBaseY), V(0.028f, armBaseY + 0.03f),
            V(0.026f, postTopY),
        }, 10)), Vector3.zero);
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.034f, postTopY), V(0.040f, postTopY + 0.025f), V(0f, totalH) }, 8, true)), Vector3.zero);

        float armPeakY = Mathf.Min(totalH - 0.04f, postTopY + 0.02f);
        float hangY = armPeakY - 0.08f;
        k.Shape(s.Metal, k.Temp(Tube(new[]
        {
            new Vector3(0f, armBaseY, -0.02f),
            new Vector3(0f, armBaseY + 0.14f, -armReach * 0.30f),
            new Vector3(0f, armPeakY, -armReach * 0.62f),
            new Vector3(0f, hangY, -armReach),
        }, 0.013f, 0.010f, 6)), Vector3.zero);

        float lanternZ = -armReach;
        k.Shape(s.Metal, k.Temp(Ring(0.018f, 0.005f, 10)), new Vector3(0f, hangY - 0.015f, lanternZ), new Vector3(0f, 90f, 0f));
        float capTopY = hangY - 0.026f;
        float eavesY = capTopY - 0.085f;
        float cageBotY = eavesY - cageH;
        float cageYaw = cageSides == 4 ? 45f : 0f;

        k.Push(new Vector3(0f, 0f, lanternZ), cageYaw);
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(cageR * 1.05f, eavesY - 0.015f), V(cageR * 1.15f, eavesY), V(0f, capTopY) }, cageSides, true)), Vector3.zero);
        k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0f, cageBotY - 0.06f), V(botR * 1.05f, cageBotY), V(botR * 0.98f, cageBotY + 0.015f) }, cageSides, true)), Vector3.zero);
        for (int i = 0; i < cageSides; i++)
        {
            float a0 = 2f * Mathf.PI * i / cageSides;
            float a1 = 2f * Mathf.PI * ((i + 1) % cageSides) / cageSides;
            var b0 = new Vector3(Mathf.Cos(a0) * botR, cageBotY + 0.008f, Mathf.Sin(a0) * botR);
            var t0 = new Vector3(Mathf.Cos(a0) * cageR, eavesY - 0.008f, Mathf.Sin(a0) * cageR);
            var b1 = new Vector3(Mathf.Cos(a1) * botR, cageBotY + 0.008f, Mathf.Sin(a1) * botR);
            var t1 = new Vector3(Mathf.Cos(a1) * cageR, eavesY - 0.008f, Mathf.Sin(a1) * cageR);
            k.Rod(s.Metal, b0, t0, 0.007f);
            k.Rod(s.Metal, b0, b1, 0.006f);
            k.Rod(s.Metal, t0, t1, 0.006f);
        }
        k.Shape(ManaLampGlass, k.Temp(Lathe(new[] { V(botR * 0.86f, cageBotY + 0.015f), V(cageR * 0.86f, eavesY - 0.015f) }, cageSides, true)), Vector3.zero);

        float candleBase = cageBotY + 0.02f;
        float candleH = cageH * 0.40f;
        k.Rod(s.Candle, Up * candleBase, Up * (candleBase + candleH), 0.022f);
        float flameY = candleBase + candleH + 0.028f;
        k.Ball(ManaLampGlow(FlameOuter, 1.4f), Up * flameY, new Vector3(0.024f, 0.052f, 0.024f));
        k.Ball(ManaLampGlow(FlameInner, 1.8f), Up * (flameY - 0.006f), new Vector3(0.013f, 0.030f, 0.013f));
        k.LightsCastShadows = true;
        k.Light(Up * (flameY + 0.02f), WarmLight, StreetLampLightRange, StreetLampLightIntensity);
        k.Pop();
    }

    static void StreetLamp(FurnitureKit k)
    {
        BuildStreetLampCore(k, out _, out _, out _);
    }

    const float BannerLampArmLength = 0.62f, BannerLampClothWidth = 0.44f;

    static void BannerLamp(FurnitureKit k)
    {
        BuildStreetLampCore(k, out _, out float armBaseY, out _);
        var s = k.S;
        float barY = armBaseY - 0.14f;
        float startX = 0.03f;
        float endX = startX + BannerLampArmLength;
        float midX = (startX + endX) * 0.5f;
        k.Rod(s.Metal, new Vector3(startX, barY, 0f), new Vector3(endX, barY, 0f), 0.014f);
        k.Rod(s.Metal, new Vector3(startX, barY - 0.24f, 0f), new Vector3(endX * 0.68f, barY, 0f), 0.010f);
        k.Ball(s.Metal, new Vector3(endX + 0.02f, barY, 0f), Vector3.one * 0.044f);

        float w = k.Range(BannerLampClothWidth * 0.90f, BannerLampClothWidth * 1.08f);
        var clothAt = new Vector3(midX, barY - 0.02f, 0f);
        if (s.Crest != null)
        {
            var crest = CrestFinish(s.Crest);
            k.Mapped(crest, k.Temp(BannerCloth(s.Crest.Banner, w, 0.024f, k.Range(0f, 6f))), clothAt);
            k.Mapped(crest, k.Temp(BannerLoops(w, 0.014f, 4)), clothAt);
        }
        else
        {
            float len = w * 1.95f;
            var main = k.Chance(0.7f) ? s.Cloth : s.Cloth2;
            Vector2[] outline = { V(-w * 0.5f, 0f), V(w * 0.5f, 0f), V(w * 0.5f, -len), V(0f, -len + w * 0.28f), V(-w * 0.5f, -len) };
            var inset = new Vector2[outline.Length];
            for (int i = 0; i < inset.Length; i++) inset[i] = new Vector2(outline[i].x * 0.84f, -len * 0.5f + (outline[i].y + len * 0.5f) * 0.92f);
            k.Shape(s.Trim, k.Temp(Extrude(outline, 0.004f)), clothAt + new Vector3(0f, 0f, 0.004f));
            k.Shape(main, k.Temp(Extrude(inset, 0.004f)), clothAt + new Vector3(0f, 0f, -0.003f));
            Charge(k, clothAt + new Vector3(0f, -len * 0.36f, -0.009f), w * 0.54f);
        }
    }

    const float FountainWidthMin = 2.24f, FountainWidthMax = 2.52f;
    const float FountainRimHeightMin = 0.50f, FountainRimHeightMax = 0.58f;
    const float FountainColumnHeightMin = 1.42f, FountainColumnHeightMax = 1.68f;
    static readonly Color FountainWaterColor = new Color(0.18f, 0.54f, 0.56f, 0.62f);
    static Finish fountainWater;
    static Finish FountainWater => fountainWater.Material
        ? fountainWater
        : fountainWater = new Finish(CombatFx.Transparent(FountainWaterColor, Color.black), 1);

    static void Fountain(FurnitureKit k)
    {
        var s = k.S;
        float radius = k.Range(FountainWidthMin, FountainWidthMax) * 0.5f;
        int sides = k.Chance(0.55f) ? 8 : 24;
        bool flat = sides == 8;
        float rimH = k.Range(FountainRimHeightMin, FountainRimHeightMax);
        float wallThick = 0.16f * (0.92f + 0.08f * s.Heft);
        float innerR = radius - wallThick;
        float colBaseR = 0.23f;
        float floorY = 0.14f;
        float waterY = rimH - 0.10f;
        float colH = k.Range(FountainColumnHeightMin, FountainColumnHeightMax);
        float bowlY = colH * 0.68f;
        float bowlR = k.Range(0.42f, 0.50f);

        // Stepped stone plinth sitting cleanly on y = 0 and hollow moulded outer basin.
        k.Shape(s.Stone, k.Temp(Lathe(new[] { V(radius * 1.07f, 0f), V(radius * 1.04f, 0.07f), V(0f, 0.07f) }, sides, flat)), Vector3.zero);
        k.Shape(s.Stone, k.Temp(Lathe(new[]
        {
            V(radius * 0.96f, 0.06f),
            V(radius * 0.98f, rimH - 0.09f),
            V(radius * 1.05f, rimH - 0.05f),
            V(radius * 1.05f, rimH),
            V(innerR, rimH),
            V(innerR * 0.98f, floorY),
            V(colBaseR, floorY),
            V(colBaseR, 0.06f),
        }, sides, flat)), Vector3.zero);

        // Central turned column and upper catch bowl with top finial.
        k.Shape(s.Stone, k.Temp(Lathe(new[]
        {
            V(colBaseR * 1.12f, floorY - 0.01f), V(colBaseR * 0.85f, floorY + 0.14f),
            V(0.14f, floorY + 0.24f), V(0.12f, bowlY - 0.14f),
            V(bowlR * 0.42f, bowlY - 0.08f), V(bowlR, bowlY), V(bowlR * 1.06f, bowlY + 0.06f),
            V(bowlR * 0.88f, bowlY + 0.06f), V(0.11f, bowlY - 0.01f),
            V(0.10f, bowlY + 0.24f), V(0.14f, colH - 0.16f), V(0.06f, colH - 0.06f), V(0f, colH),
        }, 16)), Vector3.zero);

        // Small metal water spouts around the central column.
        for (int i = 0; i < 4; i++)
        {
            float a = (i * 90f + 45f) * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            k.Rod(s.Metal, dir * 0.10f + Up * (bowlY - 0.12f), dir * 0.20f + Up * (bowlY - 0.14f), 0.014f);
        }

        // Still translucent blue-green water discs in lower basin and upper bowl.
        k.Shape(FountainWater, k.Temp(Lathe(new[]
        {
            V(0.08f, waterY - 0.01f), V(innerR * 0.98f, waterY - 0.01f),
            V(innerR * 0.98f, waterY), V(0.08f, waterY),
        }, sides, flat)), Vector3.zero);
        k.Shape(FountainWater, k.Temp(Lathe(new[]
        {
            V(0.08f, bowlY + 0.02f), V(bowlR * 0.86f, bowlY + 0.02f),
            V(bowlR * 0.86f, bowlY + 0.03f), V(0.08f, bowlY + 0.03f),
        }, 14)), Vector3.zero);
    }

    const float StatueFigureScale = 1.15f;    // a little larger than life, as statues are
    const float StatueStoneLighten = 0.6f;    // the figure's stone mostly pale carving stone, a touch of the plinth's colour
    static readonly Color StatueMarble = new Color(0.80f, 0.79f, 0.76f);
    const float StatueStoneSmoothness = 0.15f;

    // Who the statue shows, by the piece's seed (the next seed, the next class: F in build mode steps through them): a woman of a
    // class in that class's Blender armour set (the ones the author approved; painted clothes vanish in stone, and the old robe
    // is out), what she holds, and the heroic moment she is caught in: a captured take held at `hold` of its wind-up, or the bow.
    static readonly (AdventurerClass cls, Armour weight, Rarity minRarity, WeaponFamily main, WeaponFamily? off, FigureClips.ActionTake? take, float hold)[] StatueHeroes =
    {
        (AdventurerClass.Knight, Armour.Plate, Rarity.Common, WeaponFamily.Sword, WeaponFamily.Shield, FigureClips.ActionTake.Block, 0.9f), // braced behind the shield
        (AdventurerClass.Warrior, Armour.Mail, Rarity.Common, WeaponFamily.Axe, null, FigureClips.ActionTake.Chop, 0.85f),                // the axe raised over the head
        (AdventurerClass.Marksman, Armour.Leather, Rarity.Uncommon, WeaponFamily.Bow, null, null, 0f),                                     // the bow drawn to the jaw
        (AdventurerClass.Thief, Armour.Leather, Rarity.Uncommon, WeaponFamily.Dagger, WeaponFamily.Dagger, FigureClips.ActionTake.SlashA, 1.05f), // the rising cut landing
        (AdventurerClass.Brawler, Armour.Cloth, Rarity.Common, WeaponFamily.Gauntlets, null, FigureClips.ActionTake.Cross, 1.05f),         // the straight right landing
    };
    const float StatuePoseWindup = 0.8f;      // s of wind-up the take is played with before it is frozen
    const float StatuePoseStep = 1f / 30f;    // s per tick while it plays
    const float StatueBowAimDistance = 6f, StatueBowAimRise = 0.3f; // m: where the archer aims, ahead of her and a little up
    const int StatueBowTicks = 10;            // ticks for the arms to reach the drawn bow

    static int StatueHeroOf(int seed) => (seed & int.MaxValue) % StatueHeroes.Length;
    public static AdventurerClass StatueClassOf(int seed) => StatueHeroes[StatueHeroOf(seed)].cls;

    // Every slot but the head: the face shows, as on a statue.
    static readonly GearSlot[] StatueSlots = { GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };

    // UVs from the dominant axis of each normal, in metres over PbrSets.UvMetres, so a scanned stone lies evenly on any shape.
    // metres: a tile's span (WeaponModel's forged heads lay theirs a metre wide, the metal's own tiling then repeats it).
    internal static void BoxProjectUvs(Mesh mesh, float metres = PbrSets.UvMetres)
    {
        var v = mesh.vertices;
        var n = mesh.normals;
        var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
            var p = v[i] / metres;
            uv[i] = a.x >= a.y && a.x >= a.z ? new Vector2(p.z, p.y) : a.y >= a.z ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
        }
        mesh.uv = uv;
        mesh.RecalculateTangents();
    }

    // Dresses and arms a real figure, bakes every part in its pose into one mesh, gives it the stone and drops the figure.
    static void StoneFigure(Transform statue, int heroIndex, int seed, float plinthTop, Material stone)
    {
        var hero = StatueHeroes[heroIndex];
        var holder = new GameObject("Figura de la estatua");
        holder.transform.position = Vector3.up; // a figure's origin is a metre above its soles
        var baked = new List<Mesh>();
        try
        {
            var rng = new System.Random(seed);
            var who = new Adventurer("Estatua " + seed, Rank.C) { Class = hero.cls, Gender = Gender.Female };
            var rarity = (Rarity)rng.Next((int)hero.minRarity, (int)Rarity.Rare + 1);
            foreach (var slot in StatueSlots) who.Armour[(int)slot] = GearItem.OfArmour(slot, hero.weight, rarity, rng.Next());
            var figure = AdventurerFigure.CreateFighter(holder.transform, (Attire)(int)hero.cls, seed,
                WeaponGenerator.Generate(hero.main, seed), hero.off is WeaponFamily off ? WeaponGenerator.Generate(off, seed + 1) : null, who);
            figure.FaceNow(180f); // towards -z, the plaque's side
            var aim = holder.transform.position + new Vector3(0f, StatueBowAimRise, -StatueBowAimDistance);
            if (hero.take is FigureClips.ActionTake take && figure.Act(take, StatuePoseWindup, 1f))
                for (float t = 0f; t < StatuePoseWindup * hero.hold; t += StatuePoseStep) figure.Tick(StatuePoseStep, null, false);
            else if (hero.main == WeaponFamily.Bow)
                for (int i = 0; i < StatueBowTicks; i++)
                {
                    figure.DrawBow(aim, 1f, true);
                    figure.Tick(StatuePoseStep, aim, false);
                    figure.SnapBow();
                }
            if (hero.take != null) figure.PoseNow(); // the bow's arms are already set by SnapBow each tick
            var parts = new List<CombineInstance>();
            foreach (var r in holder.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                Mesh mesh;
                Matrix4x4 m;
                if (r is SkinnedMeshRenderer skin && skin.sharedMesh)
                {
                    mesh = new Mesh();
                    skin.BakeMesh(mesh, true);
                    baked.Add(mesh);
                    m = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
                }
                else if (r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh)
                {
                    mesh = mf.sharedMesh;
                    m = r.transform.localToWorldMatrix;
                }
                else continue;
                for (int i = 0; i < mesh.subMeshCount; i++) parts.Add(new CombineInstance { mesh = mesh, subMeshIndex = i, transform = m });
            }
            var combined = new Mesh { name = "Figura de piedra", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            combined.CombineMeshes(parts.ToArray(), true, true);
            combined.RecalculateBounds();
            BoxProjectUvs(combined);
            var go = new GameObject("Figura");
            go.transform.SetParent(statue, false);
            go.transform.localScale = Vector3.one * StatueFigureScale;
            go.transform.localPosition = new Vector3(0f, plinthTop - combined.bounds.min.y * StatueFigureScale, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = combined;
            go.AddComponent<MeshRenderer>().sharedMaterial = stone;
            go.AddComponent<NonCollidingPlant>(); // like potted plants, out of the footprint: a held bow or spear may reach past the plinth
        }
        finally
        {
            Object.DestroyImmediate(holder);
            foreach (var mesh in baked) Object.DestroyImmediate(mesh);
        }
    }
    const float StatuePlinthHeightMin = 1.02f, StatuePlinthHeightMax = 1.14f;

    static void GuildStatue(FurnitureKit k)
    {
        var s = k.S;
        float plinthH = k.Range(StatuePlinthHeightMin, StatuePlinthHeightMax);

        // Stepped stone plinth with bevelled base and cornice standing squarely on y = 0.
        k.Box(s.Stone, new Vector3(0f, 0.07f, 0f), new Vector3(1.12f, 0.14f, 1.12f));
        k.Box(s.Stone, new Vector3(0f, 0.19f, 0f), new Vector3(0.94f, 0.10f, 0.94f));
        float pierH = plinthH - 0.36f;
        float pierW = 0.76f * (0.94f + 0.06f * s.Heft);
        k.Box(s.Stone, new Vector3(0f, 0.24f + pierH * 0.5f, 0f), new Vector3(pierW, pierH, pierW));
        k.Box(s.Stone, new Vector3(0f, plinthH - 0.08f, 0f), new Vector3(0.90f, 0.08f, 0.90f));
        k.Box(s.Stone, new Vector3(0f, plinthH - 0.02f, 0f), new Vector3(0.68f, 0.04f, 0.68f));

        // Carved stone crest plaque mounted on the front (-z) of the plinth.
        float plaqueY = 0.24f + pierH * 0.52f;
        float plaqueZ = -pierW * 0.5f - 0.01f;
        k.Box(s.Stone, new Vector3(0f, plaqueY, plaqueZ), new Vector3(0.54f, 0.60f, 0.045f));
        if (s.Crest != null)
        {
            var outline = CrestArt.Outline(s.Crest.Shape);
            const float PlaqueSize = 0.42f;
            float depth = Mathf.Max(0.022f, RimDepth * PlaqueSize);
            var stoneCrest = new Finish(CrestArt.StoneMaterialOf(s.Crest, s.StoneColor), 1);
            k.Shape(s.Stone, k.Temp(ShieldFrame(outline, PlaqueSize, depth)), new Vector3(0f, plaqueY, plaqueZ - 0.015f));
            k.Mapped(stoneCrest, k.Temp(ShieldFace(outline, PlaqueSize)), new Vector3(0f, plaqueY, plaqueZ - 0.015f - depth * 0.55f));
        }
        else
        {
            k.Shape(s.Stone, k.Temp(Extrude(ShieldOutline, 0.018f)), new Vector3(0f, plaqueY, plaqueZ - 0.024f), default, 0.40f);
            Charge(k, new Vector3(0f, plaqueY, plaqueZ - 0.036f), 0.22f);
        }

        // The figure is a real adventurer (a class's body, gear and weapon by seed) baked into one stone mesh.
        int figureSeed = k.R.Next();
        // Fine-grained scanned limestone (the plaster scan) in the guild's stone colour, laid on box-projected UVs.
        var figureStone = MaterialFor(Color.Lerp(s.StoneColor, StatueMarble, StatueStoneLighten), 0f, Color.black, false, Plaster, StatueStoneSmoothness);
        int heroIndex = StatueHeroOf(k.Seed);
        k.OnBuilt(root => StoneFigure(root.transform, heroIndex, figureSeed, plinthH, figureStone));
    }

    const float PlantedTreeRingRadiusMin = 0.56f, PlantedTreeRingRadiusMax = 0.66f;
    const float PlantedTreeRingHeightMin = 0.22f, PlantedTreeRingHeightMax = 0.28f;
    const float PlantedTreeScaleMin = 0.50f, PlantedTreeScaleMax = 0.65f;
    const float PlantedTreeTrunkY = 0.10f;
    const float PlantedTreeTrunkColliderRadius = 0.22f, PlantedTreeTrunkColliderHeight = 2.20f;

    static void PlantedTree(FurnitureKit k)
    {
        var s = k.S;
        float outerR = k.Range(PlantedTreeRingRadiusMin, PlantedTreeRingRadiusMax);
        float ringH = k.Range(PlantedTreeRingHeightMin, PlantedTreeRingHeightMax);
        float innerR = outerR - 0.12f * (0.92f + 0.08f * s.Heft);
        float soilEdgeY = ringH - 0.05f;
        float soilPeakY = ringH + 0.03f;
        float treeScale = k.Range(PlantedTreeScaleMin, PlantedTreeScaleMax);
        float treeYaw = k.Range(0f, 360f);

        // Round stone ring sitting cleanly on y = 0 with a heaped bed of earth inside.
        k.Shape(s.Stone, k.Temp(Lathe(new[]
        {
            V(outerR * 1.04f, 0f), V(outerR * 1.04f, 0.06f),
            V(outerR, 0.07f), V(outerR, ringH - 0.04f),
            V(outerR * 1.03f, ringH - 0.02f), V(outerR * 1.01f, ringH),
            V(innerR, ringH), V(innerR * 0.98f, soilEdgeY - 0.03f),
        }, 18)), Vector3.zero);
        k.Shape(GardenSoilFinish(), k.Temp(Lathe(new[]
        {
            V(0f, soilEdgeY - 0.02f), V(innerR * 0.99f, soilEdgeY - 0.01f),
            V(innerR * 0.45f, soilPeakY), V(0f, soilPeakY + 0.01f),
        }, 16)), Vector3.zero);

        var broadleaf = Greenery.Of(GreeneryRole.Broadleaf);
        int treeKind = broadleaf.Length > 0 ? broadleaf[k.Int(0, broadleaf.Length - 1)] : -1;
        if (treeKind >= 0)
        {
            k.OnBuilt(root =>
            {
                int before = root.transform.childCount;
                Greenery.SpawnPlant(root.transform, treeKind, new Vector3(0f, PlantedTreeTrunkY, 0f), treeYaw, treeScale);
                for (int i = before; i < root.transform.childCount; i++)
                    root.transform.GetChild(i).gameObject.AddComponent<NonCollidingPlant>();
            });
        }
        else
        {
            // Lightweight fallback sapling if tree scans are unavailable during isolated tests.
            float trunkTop = PlantedTreeTrunkY + 1.85f * treeScale;
            var crown = Tinted(FallbackLeafColor, Plaster, 0.8f, 0.1f);
            k.Shape(s.DarkWood, k.Temp(Lathe(new[]
            {
                V(0.11f * treeScale, PlantedTreeTrunkY), V(0.08f * treeScale, trunkTop), V(0.05f * treeScale, trunkTop + 0.5f * treeScale),
            }, 8)), Vector3.zero);
            k.Ball(crown, new Vector3(0f, trunkTop + 0.65f * treeScale, 0f), new Vector3(1.45f, 1.20f, 1.45f) * treeScale);
            k.Ball(crown, new Vector3(0.32f * treeScale, trunkTop + 0.45f * treeScale, -0.22f * treeScale), Vector3.one * 0.85f * treeScale);
        }

        // Only the tree trunk collides (so pedestrians can step over the stone ring without hitting overhead leaves).
        k.AddColliderCapsule(new Vector3(0f, PlantedTreeTrunkColliderHeight * 0.5f, 0f), PlantedTreeTrunkColliderRadius, PlantedTreeTrunkColliderHeight);
    }

    public const float DefaultEntranceArchSpan = 16f;
    public const float EntranceArchPillarWidth = 1.06f, EntranceArchPillarDepth = 1.06f;
    const float EntranceArchSpringYMin = 4.05f, EntranceArchSpringYMax = 4.35f;
    const float EntranceArchRiseMin = 1.95f, EntranceArchRiseMax = 2.35f;
    const float EntranceArchRimThickness = 0.62f;

    static void EntranceArch(FurnitureKit k, float spanWidth)
    {
        var s = k.S;
        float span = spanWidth > 1f ? spanWidth : DefaultEntranceArchSpan;
        float pillarX = span * 0.5f;
        float springY = k.Range(EntranceArchSpringYMin, EntranceArchSpringYMax);
        float archRise = k.Range(EntranceArchRiseMin, EntranceArchRiseMax);
        float crownInnerY = springY + archRise;
        float corniceY = crownInnerY + EntranceArchRimThickness + 0.24f;
        float pw = k.Range(0.90f, 1.02f) * (0.94f + 0.06f * s.Heft);
        float pd = pw;
        float plinthW = EntranceArchPillarWidth;
        float plinthD = EntranceArchPillarDepth;

        // Twin stone piers astride the avenue; only the two pillars receive BoxColliders so the carriageway remains free.
        foreach (float side in new[] { -1f, 1f })
        {
            float px = side * pillarX;
            k.Box(s.Stone, new Vector3(px, 0.18f, 0f), new Vector3(plinthW, 0.36f, plinthD));
            k.Box(s.Stone, new Vector3(px, 0.44f, 0f), new Vector3(pw * 1.08f, 0.16f, pd * 1.08f));
            k.Box(s.Stone, new Vector3(px, (0.52f + springY) * 0.5f, 0f), new Vector3(pw, springY - 0.52f, pd));
            k.Box(s.Stone, new Vector3(px, springY + 0.14f, 0f), new Vector3(pw * 1.18f, 0.28f, pd * 1.18f));
            float turretH = corniceY + 0.34f - (springY + 0.28f);
            k.Box(s.Stone, new Vector3(px, springY + 0.28f + turretH * 0.5f, 0f), new Vector3(pw * 0.94f, turretH, pd * 0.94f));
            k.Box(s.Stone, new Vector3(px, corniceY + 0.42f, 0f), new Vector3(pw * 1.12f, 0.16f, pd * 1.12f));
            k.Shape(s.Metal, k.Temp(Lathe(new[] { V(0.11f, corniceY + 0.50f), V(0.13f, corniceY + 0.56f), V(0f, corniceY + 0.84f) }, 8, true)),
                new Vector3(px, 0f, 0f));

            k.AddColliderBox(new Vector3(px, corniceY * 0.5f, 0f), new Vector3(plinthW, corniceY, plinthD));
        }

        // Segmental stone arch voussoirs and spandrel infill bridging cleanly between both piers.
        const int ArchSteps = 20;
        float halfClear = pillarX - pw * 0.20f;
        float archDepth = pd * 0.86f;
        float spandrelDepth = pd * 0.72f;
        for (int i = 0; i < ArchSteps; i++)
        {
            float u0 = Mathf.Lerp(-1f, 1f, i / (float)ArchSteps);
            float u1 = Mathf.Lerp(-1f, 1f, (i + 1) / (float)ArchSteps);
            float um = (u0 + u1) * 0.5f;
            float x0 = u0 * halfClear, x1 = u1 * halfClear, xm = um * halfClear;
            float y0 = springY + archRise * (1f - u0 * u0);
            float y1 = springY + archRise * (1f - u1 * u1);
            float ym = springY + archRise * (1f - um * um);
            float segLen = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) + 0.08f;
            float tiltZ = Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg;
            var normal = new Vector3(-Mathf.Sin(tiltZ * Mathf.Deg2Rad), Mathf.Cos(tiltZ * Mathf.Deg2Rad), 0f);
            var ringCenter = new Vector3(xm, ym, 0f) + normal * (EntranceArchRimThickness * 0.5f);
            k.Box(s.Stone, ringCenter, new Vector3(segLen, EntranceArchRimThickness, archDepth), new Vector3(0f, 0f, tiltZ));

            float spandrelBot = ringCenter.y + normal.y * (EntranceArchRimThickness * 0.42f);
            float spandrelH = corniceY - spandrelBot;
            if (spandrelH > 0.04f)
                k.Box(s.Stone, new Vector3(xm, spandrelBot + spandrelH * 0.5f, 0f), new Vector3(Mathf.Abs(x1 - x0) + 0.06f, spandrelH, spandrelDepth));
        }

        // Moulded upper entablature and central crest gable facing both directions (-z and +z) along the avenue.
        k.Box(s.Stone, new Vector3(0f, corniceY + 0.14f, 0f), new Vector3(span + pw * 0.45f, 0.28f, pd * 1.02f));
        k.Box(s.Stone, new Vector3(0f, corniceY + 0.56f, 0f), new Vector3(1.65f, 0.56f, pd * 0.90f));
        k.Box(s.Stone, new Vector3(0f, corniceY + 0.92f, 0f), new Vector3(1.22f, 0.18f, pd * 0.98f));

        float crestY = corniceY + 0.50f;
        float faceOffsetZ = pd * 0.47f;
        const float ArchCrestSize = 0.86f;
        foreach (float dir in new[] { 0f, 180f })
        {
            k.Push(new Vector3(0f, crestY, 0f), dir);
            if (s.Crest != null) CrestEmblem(k, new Vector3(0f, 0f, -faceOffsetZ), ArchCrestSize);
            else Emblem(k, new Vector3(0f, 0f, -faceOffsetZ), ArchCrestSize);
            k.Pop();
        }
    }

    // Small faceted glowing class crystal on a stone pedestal (Cristal de vocación): scenery in ClassRoom.
    public static GameObject CreateClassCrystal(int seed, FurnitureStyle style)
    {
        var k = new FurnitureKit(seed, style);
        var s = style;
        var color = new Color(0.42f, 0.88f, 1f);
        var glow = Glow(color, 1.8f);
        k.Box(s.Stone, new Vector3(0, 0.05f, 0), new Vector3(0.56f, 0.1f, 0.56f));
        k.Box(s.Stone, new Vector3(0, 0.13f, 0), new Vector3(0.44f, 0.06f, 0.44f));
        k.Shape(s.Stone, k.Temp(Lathe(new[] { V(0.17f, 0.16f), V(0.11f, 0.24f), V(0.10f, 0.80f), V(0.18f, 0.88f), V(0.21f, 0.92f) }, 8, true)), Vector3.zero);
        k.Box(s.Stone, new Vector3(0, 0.95f, 0), new Vector3(0.42f, 0.06f, 0.42f));
        k.Shape(s.Metal, k.Temp(Ring(0.14f, 0.012f, 12)), new Vector3(0, 0.99f, 0), new Vector3(90, 0, 0));
        k.Shape(glow, k.Temp(Lathe(new[] { V(0, 1.02f), V(0.11f, 1.16f), V(0.10f, 1.34f), V(0, 1.50f) }, 6, true)), Vector3.zero, new Vector3(0, 15, 0));
        k.Light(new Vector3(0, 1.32f, 0), color, 3.5f, 1.0f);
        return k.Build("Cristal de vocación");
    }

    const string MailboxFlagName = "Bandera";
    static readonly Color MailboxFlagColor = new Color(0.84f, 0.16f, 0.14f);
    static readonly Vector3 MailboxFlagPivot = new Vector3(0.178f, 0.91f, -0.05f);
    static readonly Quaternion MailboxFlagUpRot = Quaternion.identity;
    static readonly Quaternion MailboxFlagDownRot = Quaternion.Euler(90f, 0f, 0f);

    // Post-mounted wooden mailbox with a barrel lid and a red notification flag (UP when unread letters await).
    static void Mailbox(FurnitureKit k, bool flagUp)
    {
        var s = k.S;
        k.Box(s.DarkWood, new Vector3(0f, 0.04f, 0f), new Vector3(0.30f, 0.08f, 0.30f));
        k.Box(s.Metal, new Vector3(0f, 0.095f, 0f), new Vector3(0.17f, 0.03f, 0.17f));
        float knobX = ((float)k.R.NextDouble() - 0.5f) * 0.08f; // the knob sits off-centre by seed
        k.Box(s.DarkWood, new Vector3(0f, 0.44f, 0f), new Vector3(0.11f, 0.72f, 0.11f));
        k.Box(s.DarkWood, new Vector3(0f, 0.77f, 0f), new Vector3(0.34f, 0.06f, 0.42f));

        k.Box(s.Wood, new Vector3(0f, 0.89f, 0f), new Vector3(0.32f, 0.20f, 0.44f));
        k.Rod(s.Wood, new Vector3(0f, 0.99f, -0.225f), new Vector3(0f, 0.99f, 0.225f), 0.162f);
        k.Rod(s.Metal, new Vector3(0f, 0.99f, -0.21f), new Vector3(0f, 0.99f, -0.185f), 0.167f);
        k.Rod(s.Metal, new Vector3(0f, 0.99f, 0.185f), new Vector3(0f, 0.99f, 0.21f), 0.167f);

        // Front door trim, brass mail slot and knob (front faces -z).
        k.Box(s.DarkWood, new Vector3(0f, 0.89f, -0.224f), new Vector3(0.28f, 0.18f, 0.014f));
        k.Box(s.Metal, new Vector3(0f, 0.95f, -0.233f), new Vector3(0.18f, 0.045f, 0.012f));
        k.Box(s.Ink, new Vector3(0f, 0.95f, -0.238f), new Vector3(0.14f, 0.016f, 0.008f));
        k.Ball(s.Metal, new Vector3(knobX, 0.84f, -0.238f), new Vector3(0.03f, 0.03f, 0.024f));
        k.Rod(s.Metal, new Vector3(0.158f, MailboxFlagPivot.y, MailboxFlagPivot.z), new Vector3(0.19f, MailboxFlagPivot.y, MailboxFlagPivot.z), 0.015f);

        k.AddColliderBox(new Vector3(0f, 0.58f, 0f), new Vector3(0.36f, 1.16f, 0.48f));

        var redFlag = Furniture.Plain(MailboxFlagColor, metallic: 0.05f, smooth: 0.45f).Material;
        k.OnBuilt(root =>
        {
            var flag = new GameObject(MailboxFlagName);
            flag.transform.SetParent(root.transform, false);
            flag.transform.localPosition = MailboxFlagPivot;
            flag.transform.localRotation = flagUp ? MailboxFlagUpRot : MailboxFlagDownRot;

            var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arm.name = "Asta";
            Object.DestroyImmediate(arm.GetComponent<Collider>());
            arm.transform.SetParent(flag.transform, false);
            arm.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            arm.transform.localScale = new Vector3(0.018f, 0.34f, 0.022f);
            arm.GetComponent<MeshRenderer>().sharedMaterial = redFlag;

            var pennant = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pennant.name = "Banderin";
            Object.DestroyImmediate(pennant.GetComponent<Collider>());
            pennant.transform.SetParent(flag.transform, false);
            pennant.transform.localPosition = new Vector3(0f, 0.29f, -0.045f);
            pennant.transform.localScale = new Vector3(0.016f, 0.085f, 0.11f);
            pennant.GetComponent<MeshRenderer>().sharedMaterial = redFlag;
        });
    }

    public static void SetMailboxFlag(GameObject mailbox, bool flagUp)
    {
        if (!mailbox) return;
        var flag = mailbox.transform.Find(MailboxFlagName);
        if (flag) flag.localRotation = flagUp ? MailboxFlagUpRot : MailboxFlagDownRot;
    }

    public static bool IsMailboxFlagUp(GameObject mailbox)
    {
        if (!mailbox) return false;
        var flag = mailbox.transform.Find(MailboxFlagName);
        return flag != null && Quaternion.Angle(flag.localRotation, MailboxFlagUpRot) < 20f;
    }
}
