using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Builds a weapon's 3D model from code, from its numbers. No prefab models.
// Every family follows the same frame: y up, the main hand's grip at the origin, the broad or telling side facing ±z,
// and nothing more than about 0.6 m below the origin (the display stand puts the origin 0.6 m over its top).
// One builder per family lives in WeaponModel.Families.cs; this file holds what they share: colours, materials and meshes.
public static partial class WeaponModel
{
    static readonly Color[] MaterialColor =
    {
        new Color(0.45f, 0.45f, 0.47f), new Color(0.7f, 0.72f, 0.75f), new Color(0.92f, 0.92f, 0.95f),
        new Color(0.55f, 0.85f, 1f), new Color(1f, 0.65f, 0.25f), new Color(0.4f, 0.2f, 0.6f),
    };
    static readonly Color[] EffectColor =
    {
        new Color(1f, 0.35f, 0.1f), new Color(0.4f, 0.8f, 1f), new Color(1f, 0.95f, 0.3f), new Color(0.8f, 0.05f, 0.15f),
        new Color(1f, 0.2f, 0.6f), new Color(0.5f, 1f, 0.6f), new Color(0.8f, 0.8f, 0.8f), new Color(1f, 1f, 0.8f),
    };
    public static readonly Color[] RarityColor =
    {
        Color.white, new Color(0.3f, 1f, 0.3f), new Color(0.3f, 0.6f, 1f),
        new Color(0.75f, 0.35f, 1f), new Color(1f, 0.6f, 0.1f), new Color(1f, 0.25f, 0.25f),
    };
    static readonly Color WoodColor = new Color(0.45f, 0.29f, 0.16f), LeatherColor = new Color(0.3f, 0.18f, 0.1f),
        BoneColor = new Color(0.86f, 0.82f, 0.7f), StringColor = new Color(0.92f, 0.9f, 0.8f), DarkColor = new Color(0.09f, 0.08f, 0.09f);

    public static GameObject Create(Weapon w)
    {
        Init();
        var root = new GameObject(DisplayText.WeaponName(w));
        var k = new Kit(root.transform, w);
        switch (w.Family)
        {
            case WeaponFamily.Sword: Sword(k); break;
            case WeaponFamily.Katana: Katana(k); break;
            case WeaponFamily.Rapier: Rapier(k); break;
            case WeaponFamily.Dagger: Dagger(k); break;
            case WeaponFamily.Axe: Axe(k); break;
            case WeaponFamily.Mace: Mace(k); break;
            case WeaponFamily.Spear: Spear(k); break;
            case WeaponFamily.Bow: Bow(k); break;
            case WeaponFamily.Crossbow: Crossbow(k); break;
            case WeaponFamily.Staff: Staff(k); break;
            case WeaponFamily.Wand: Wand(k); break;
            case WeaponFamily.DarkFocus: DarkFocus(k); break;
            case WeaponFamily.HolySymbol: HolySymbol(k); break;
            case WeaponFamily.Shield: Shield(k); break;
            case WeaponFamily.Gauntlets: Gauntlets(k); break;
        }
        return root;
    }

    static Color Dim(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, 1);

    const float RuneGlow = 1.8f; // brighter washes the effect colour out to white without bloom

    // What a builder places parts with: the weapon, its tier colours and the root.
    // shortcut: generated meshes are not destroyed with the model (a few KB per model shown); pool or destroy them if models churn a lot.
    sealed class Kit
    {
        public readonly Transform Root;
        public readonly Weapon W;
        public readonly Color Metal, Trim, Wood;

        public Kit(Transform root, Weapon w)
        {
            Root = root;
            W = w;
            Metal = MaterialColor[w.Material];
            Trim = Dim(Metal, 0.7f);
            Wood = Color.Lerp(WoodColor, Metal, 0.07f * w.Material); // higher tiers stain the wood toward their metal
        }

        public Transform Piece(string name, Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, Color color, float metallic,
            Color? glow = null, bool twoSided = false)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            var t = go.transform;
            t.SetParent(Root, false);
            t.localPosition = position;
            t.localRotation = rotation;
            t.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor(color, metallic, glow ?? Color.black, twoSided);
            return t;
        }

        public Transform Mesh(string name, Mesh mesh, Vector3 position, Color color, float metallic, Vector3 euler = default, Color? glow = null, bool twoSided = false) =>
            Piece(name, mesh, position, Quaternion.Euler(euler), Vector3.one, color, metallic, glow, twoSided);

        public Transform Box(string name, Vector3 position, Vector3 size, Color color, float metallic, Vector3 euler = default) =>
            Piece(name, cube, position, Quaternion.Euler(euler), size, color, metallic);

        public Transform Ball(string name, Vector3 position, Vector3 size, Color color, float metallic, Color? glow = null) =>
            Piece(name, sphere, position, Quaternion.identity, size, color, metallic, glow);

        // A cylinder from one point to another.
        public Transform Rod(string name, Vector3 from, Vector3 to, float radius, Color color, float metallic)
        {
            var d = to - from;
            return Piece(name, cylinder, (from + to) / 2, Quaternion.FromToRotation(Vector3.up, d), new Vector3(2 * radius, d.magnitude / 2, 2 * radius), color, metallic);
        }

        // A flat disc of the given radius whose face looks along the axis.
        public Transform Disc(string name, Vector3 position, Vector3 axis, float radius, float thickness, Color color, float metallic) =>
            Piece(name, cylinder, position, Quaternion.FromToRotation(Vector3.up, axis), new Vector3(2 * radius, thickness / 2, 2 * radius), color, metallic);

        // The glowing mark of effect i: a flattened bead through a surface that faces ±z (or as rotated), thick enough to show on both faces.
        public void Rune(int i, Vector3 position, float size, Vector3 euler = default)
        {
            var c = EffectColor[W.Effects[i].type];
            Piece("Runa", sphere, position, Quaternion.Euler(euler), new Vector3(size, size, Mathf.Max(size * 0.45f, 0.032f)), c, 0, c * RuneGlow);
        }

        public int Runes => W.Effects.Count;

        // Foci and gems take the colour of the first effect and glow; with no effect they are a dull pale stone.
        public Color GemColor => W.Effects.Count > 0 ? EffectColor[W.Effects[0].type] : new Color(0.72f, 0.78f, 0.85f);
        public Color? GemGlow => W.Effects.Count > 0 ? GemColor * 1.3f : (Color?)null;
        public Color EffectColorOf(int i) => EffectColor[W.Effects[i].type];
    }

    // Built-in meshes and the pipeline's default lit material, taken once from throwaway primitives.
    static Mesh cube, sphere, cylinder;
    static Material lit;
    static readonly Dictionary<(Color, float, Color, bool), Material> Materials = new Dictionary<(Color, float, Color, bool), Material>();

    static void Init()
    {
        if (lit) return;
        Mesh Take(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            lit = go.GetComponent<MeshRenderer>().sharedMaterial;
            Object.DestroyImmediate(go); // not even one frame in the scene
            return mesh;
        }
        cube = Take(PrimitiveType.Cube);
        sphere = Take(PrimitiveType.Sphere);
        cylinder = Take(PrimitiveType.Cylinder);
    }

    // Shared by colour, so a model costs no new materials once its colours have been seen.
    static Material MaterialFor(Color color, float metallic, Color glow, bool twoSided)
    {
        var key = (color, metallic, glow, twoSided);
        if (Materials.TryGetValue(key, out var m) && m) return m;
        m = new Material(lit) { color = color };
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", metallic > 0 ? 0.75f : 0.25f);
        if (glow != Color.black)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", glow);
        }
        if (twoSided) m.SetFloat("_Cull", 0); // URP Lit: render both faces (open shells such as a rapier's cup)
        Materials[key] = m;
        return m;
    }

    sealed class MeshBuilder
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> triangles = new List<int>();

        public int Add(Vector3 p) { vertices.Add(p); return vertices.Count - 1; }
        public void Tri(int a, int b, int c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        // flat: every triangle gets its own vertices, for crisp edges (blades, crystals, plates).
        public Mesh Build(string name, bool flat)
        {
            var mesh = new Mesh { name = name };
            if (flat)
            {
                var v = new List<Vector3>(triangles.Count);
                var t = new List<int>(triangles.Count);
                foreach (int i in triangles) { t.Add(v.Count); v.Add(vertices[i]); }
                mesh.SetVertices(v);
                mesh.SetTriangles(t, 0);
            }
            else
            {
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // Surface of revolution around y from a profile of (radius, height) points, bottom to top; ends with radius > 0 are capped.
    static Mesh Lathe(IList<Vector2> profile, int sides = 12, bool flat = false)
    {
        var m = new MeshBuilder();
        int first = 0;
        for (int i = 0; i < profile.Count; i++)
            for (int s = 0; s < sides; s++)
            {
                float a = 2 * Mathf.PI * s / sides;
                m.Add(new Vector3(profile[i].x * Mathf.Cos(a), profile[i].y, profile[i].x * Mathf.Sin(a)));
            }
        int At(int i, int s) => first + i * sides + s % sides;
        for (int i = 0; i + 1 < profile.Count; i++)
            for (int s = 0; s < sides; s++)
                m.Quad(At(i, s), At(i + 1, s), At(i + 1, s + 1), At(i, s + 1));
        Cap(m, profile[0], sides, false);
        Cap(m, profile[profile.Count - 1], sides, true);
        return m.Build("Torneado", flat);
    }

    static void Cap(MeshBuilder m, Vector2 ring, int sides, bool top)
    {
        if (ring.x <= 0) return;
        int center = m.Add(new Vector3(0, ring.y, 0)), start = -1;
        for (int s = 0; s < sides; s++)
        {
            float a = 2 * Mathf.PI * s / sides;
            int v = m.Add(new Vector3(ring.x * Mathf.Cos(a), ring.y, ring.x * Mathf.Sin(a)));
            if (start < 0) start = v;
        }
        for (int s = 0; s < sides; s++)
        {
            int a = start + s, b = start + (s + 1) % sides;
            if (top) m.Tri(center, b, a);
            else m.Tri(center, a, b);
        }
    }

    // A round tube along a path, radius per point; frames carried along the path so it does not twist.
    static Mesh Tube(IList<Vector3> path, IList<float> radius, int sides = 8)
    {
        var m = new MeshBuilder();
        int n = path.Count;
        Vector3 Tangent(int i) => (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
        var previous = Tangent(0);
        var normal = Vector3.Cross(previous, Mathf.Abs(previous.z) < 0.9f ? Vector3.forward : Vector3.right).normalized;
        for (int i = 0; i < n; i++)
        {
            var t = Tangent(i);
            normal = Quaternion.FromToRotation(previous, t) * normal;
            previous = t;
            var binormal = Vector3.Cross(normal, t);
            for (int s = 0; s < sides; s++)
            {
                float a = 2 * Mathf.PI * s / sides;
                m.Add(path[i] + (normal * Mathf.Cos(a) + binormal * Mathf.Sin(a)) * radius[i]);
            }
        }
        for (int i = 0; i + 1 < n; i++)
            for (int s = 0; s < sides; s++)
                m.Quad(i * sides + s, (i + 1) * sides + s, (i + 1) * sides + (s + 1) % sides, i * sides + (s + 1) % sides);
        return m.Build("Tubo", false);
    }

    static Mesh Tube(IList<Vector3> path, float from, float to, int sides = 8)
    {
        var radius = new float[path.Count];
        for (int i = 0; i < path.Count; i++) radius[i] = Mathf.Lerp(from, to, path.Count > 1 ? i / (path.Count - 1f) : 0);
        return Tube(path, radius, sides);
    }

    // A closed ring in the XY plane (seen face-on from z).
    static Mesh Ring(float radius, float thickness, int segments = 20)
    {
        var path = new List<Vector3>();
        for (int i = 0; i <= segments; i++)
        {
            float a = 2 * Mathf.PI * i / segments;
            path.Add(new Vector3(radius * Mathf.Cos(a), radius * Mathf.Sin(a), 0));
        }
        return Tube(path, thickness, thickness, 6);
    }

    // A flat piece cut from an outline in the XY plane, centred on z; half thickness per point lets a blade thin to its edge.
    static Mesh Extrude(IList<Vector2> outline, IList<float> half)
    {
        var points = new List<Vector2>(outline);
        var halves = new List<float>(half);
        float area = 0;
        for (int i = 0; i < points.Count; i++) area += Cross(points[i], points[(i + 1) % points.Count]);
        if (area < 0) { points.Reverse(); halves.Reverse(); } // counter-clockwise from here on

        var m = new MeshBuilder();
        int n = points.Count;
        for (int i = 0; i < n; i++) m.Add(new Vector3(points[i].x, points[i].y, -halves[i])); // front, facing -z
        for (int i = 0; i < n; i++) m.Add(new Vector3(points[i].x, points[i].y, halves[i]));  // back
        var tris = EarClip(points);
        for (int i = 0; i < tris.Count; i += 3)
        {
            m.Tri(tris[i], tris[i + 2], tris[i + 1]);
            m.Tri(n + tris[i], n + tris[i + 1], n + tris[i + 2]);
        }
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            m.Quad(i, j, n + j, n + i);
        }
        return m.Build("Plancha", true);
    }

    static Mesh Extrude(IList<Vector2> outline, float half)
    {
        var halves = new float[outline.Count];
        for (int i = 0; i < halves.Length; i++) halves[i] = half;
        return Extrude(outline, halves);
    }

    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    // Triangulates a simple counter-clockwise polygon, concave allowed (axe blades, wings).
    static List<int> EarClip(IList<Vector2> p)
    {
        var left = new List<int>();
        for (int i = 0; i < p.Count; i++) left.Add(i);
        var tris = new List<int>();
        while (left.Count > 3)
        {
            bool clipped = false;
            for (int i = 0; i < left.Count && !clipped; i++)
            {
                int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                float turn = Cross(p[b] - p[a], p[c] - p[b]);
                if (Mathf.Abs(turn) < 1e-9f) { left.RemoveAt(i); clipped = true; continue; } // collinear: drop the point
                if (turn < 0) continue; // reflex corner
                bool inside = false;
                foreach (int o in left)
                    if (o != a && o != b && o != c && Cross(p[b] - p[a], p[o] - p[a]) > 0 && Cross(p[c] - p[b], p[o] - p[b]) > 0 && Cross(p[a] - p[c], p[o] - p[c]) > 0)
                    { inside = true; break; }
                if (inside) continue;
                tris.AddRange(new[] { a, b, c });
                left.RemoveAt(i);
                clipped = true;
            }
            if (!clipped) break; // not a simple polygon: leave the rest open rather than loop forever
        }
        if (left.Count == 3) tris.AddRange(left);
        return tris;
    }

    // Diamond-section blade along y: four flat faces per segment, width and sideways offset by height t (0 base, 1 tip).
    static Mesh Blade(float length, System.Func<float, float> width, System.Func<float, float> offset, float thickness, int segments = 12)
    {
        float widest = 0;
        for (int i = 0; i <= segments; i++) widest = Mathf.Max(widest, width(i / (float)segments));
        var m = new MeshBuilder();

        Vector3[] Ring(float t)
        {
            float x = offset(t), y = t * length, half = width(t) / 2, depth = thickness * width(t) / widest;
            return new[] { new Vector3(x - half, y, 0), new Vector3(x, y, depth), new Vector3(x + half, y, 0), new Vector3(x, y, -depth) };
        }

        for (int i = 0; i < segments; i++)
        {
            var below = Ring(i / (float)segments);
            var above = Ring((i + 1) / (float)segments);
            for (int c = 0; c < 4; c++)
            {
                int d = (c + 1) % 4;
                int n = m.Add(below[c]);
                m.Add(above[c]);
                m.Add(above[d]);
                m.Add(below[d]);
                m.Tri(n, n + 2, n + 1);
                m.Tri(n, n + 3, n + 2);
            }
        }
        return m.Build("Filo", true);
    }
}
