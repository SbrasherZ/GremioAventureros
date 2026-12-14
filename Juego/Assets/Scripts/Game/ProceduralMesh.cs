using System.Collections.Generic;
using UnityEngine;

// Mesh and material helpers shared by everything built from code (weapons, furniture, the guild hall).
// Callers bring them in with `using static ProceduralMesh;`.
public static class ProceduralMesh
{
    // Built-in meshes and the pipeline's default lit material, taken once from throwaway primitives.
    internal static Mesh cube, sphere, cylinder;
    static Material lit;
    static readonly Dictionary<(Color, float, Color, bool, Texture, float), Material> Materials = new Dictionary<(Color, float, Color, bool, Texture, float), Material>();

    // URP Lit with no keywords: the base every code-built material copies.
    internal static Material LitBase { get { Init(); return lit; } }

    internal static void Init()
    {
        if (lit && cube && sphere && cylinder) return;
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
        // A player build has no URP default material (only the editor does): primitives then carry the built-in Standard
        // material, whose shader is not in the build, and everything made from it renders magenta. Start from a real URP Lit asset,
        // after every Take (each one overwrites lit with the primitive's material).
        var keep = Resources.Load<Material>("VariantesShader/lit_plano");
        if (keep) lit = keep;
    }

    internal static void PruneDead()
    {
        if (Materials.Count == 0) return;
        var dead = new List<(Color, float, Color, bool, Texture, float)>();
        foreach (var kv in Materials)
            if (!kv.Value || (kv.Key.Item5 != null && !kv.Key.Item5)) dead.Add(kv.Key);
        for (int i = 0; i < dead.Count; i++) Materials.Remove(dead[i]);
    }

    // Shared by colour (and texture), so a model costs no new materials once its colours have been seen.
    // smoothness < 0: the weapons' rule, shiny metal and satin everything else.
    internal static Material MaterialFor(Color color, float metallic, Color glow, bool twoSided, Texture texture = null, float smoothness = -1)
    {
        Init();
        var key = (color, metallic, glow, twoSided, texture, smoothness);
        if (Materials.TryGetValue(key, out var m) && m) return m;
        m = new Material(lit) { color = color };
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness >= 0 ? smoothness : metallic > 0 ? 0.75f : 0.25f);
        // A code-drawn texture with a scanned set to its name gets the set's maps (metal keeps the drawn one: the set's mask has none).
        if (texture && !(metallic == 0 && PbrSets.Apply(m, texture))) m.SetTexture("_BaseMap", texture);
        if (glow != Color.black)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", glow);
        }
        if (twoSided) m.SetFloat("_Cull", 0); // URP Lit: render both faces (open shells such as a rapier's cup)
        Materials[key] = m;
        return m;
    }

    internal sealed class MeshBuilder
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();

        public int VertexCount => vertices.Count;

        public void Clear()
        {
            vertices.Clear();
            normals.Clear();
            uvs.Clear();
            colors.Clear();
            triangles.Clear();
        }

        public int Add(Vector3 p)
        {
            vertices.Add(p);
            if (normals.Count > 0) normals.Add(Vector3.up);
            if (uvs.Count > 0) uvs.Add(Vector2.zero);
            if (colors.Count > 0) colors.Add(Color.white);
            return vertices.Count - 1;
        }

        public int Add(Vector3 p, Vector2 uv)
        {
            while (uvs.Count < vertices.Count) uvs.Add(Vector2.zero);
            vertices.Add(p);
            if (normals.Count > 0) normals.Add(Vector3.up);
            uvs.Add(uv);
            if (colors.Count > 0) colors.Add(Color.white);
            return vertices.Count - 1;
        }

        public int Add(Vector3 p, Vector2 uv, Vector3 normal)
        {
            while (normals.Count < vertices.Count) normals.Add(Vector3.up);
            while (uvs.Count < vertices.Count) uvs.Add(Vector2.zero);
            vertices.Add(p);
            normals.Add(normal);
            uvs.Add(uv);
            if (colors.Count > 0) colors.Add(Color.white);
            return vertices.Count - 1;
        }

        public int Add(Vector3 p, Vector2 uv, Color color)
        {
            while (uvs.Count < vertices.Count) uvs.Add(Vector2.zero);
            while (colors.Count < vertices.Count) colors.Add(Color.white);
            vertices.Add(p);
            if (normals.Count > 0) normals.Add(Vector3.up);
            uvs.Add(uv);
            colors.Add(color);
            return vertices.Count - 1;
        }

        public int Add(Vector3 p, Vector2 uv, Vector3 normal, Color color)
        {
            while (normals.Count < vertices.Count) normals.Add(Vector3.up);
            while (uvs.Count < vertices.Count) uvs.Add(Vector2.zero);
            while (colors.Count < vertices.Count) colors.Add(Color.white);
            vertices.Add(p);
            normals.Add(normal);
            uvs.Add(uv);
            colors.Add(color);
            return vertices.Count - 1;
        }

        public void Tri(int a, int b, int c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        // flat: every triangle gets its own vertices, for crisp edges (blades, crystals, plates).
        public Mesh Build(string name, bool flat, bool tangents = false)
        {
            bool hasNormals = normals.Count == vertices.Count && vertices.Count > 0;
            bool hasUvs = uvs.Count == vertices.Count && vertices.Count > 0;
            bool hasColors = colors.Count == vertices.Count && vertices.Count > 0;
            var mesh = new Mesh { name = name };
            if (flat)
            {
                if (triangles.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                var v = new List<Vector3>(triangles.Count);
                var n = hasNormals ? new List<Vector3>(triangles.Count) : null;
                var uv = hasUvs ? new List<Vector2>(triangles.Count) : null;
                var c = hasColors ? new List<Color>(triangles.Count) : null;
                var t = new List<int>(triangles.Count);
                foreach (int i in triangles)
                {
                    t.Add(v.Count);
                    v.Add(vertices[i]);
                    if (hasNormals) n.Add(normals[i]);
                    if (hasUvs) uv.Add(uvs[i]);
                    if (hasColors) c.Add(colors[i]);
                }
                mesh.SetVertices(v);
                if (hasNormals) mesh.SetNormals(n);
                if (hasUvs) mesh.SetUVs(0, uv);
                if (hasColors) mesh.SetColors(c);
                mesh.SetTriangles(t, 0);
            }
            else
            {
                if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(vertices);
                if (hasNormals) mesh.SetNormals(normals);
                if (hasUvs) mesh.SetUVs(0, uvs);
                if (hasColors) mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
            }
            if (!hasNormals) mesh.RecalculateNormals();
            if (tangents && hasUvs && triangles.Count > 0) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // Surface of revolution around y from a profile of (radius, height) points, bottom to top; ends with radius > 0 are capped.
    // capEnds false: an open sleeve or ring (a loop or ring something passes through), no discs over its ends.
    internal static Mesh Lathe(IList<Vector2> profile, int sides = 12, bool flat = false, bool capEnds = true)
    {
        var m = new MeshBuilder();
        int ringCols = sides + 1;
        float vDist = 0f;
        for (int i = 0; i < profile.Count; i++)
        {
            if (i > 0) vDist += Vector2.Distance(profile[i - 1], profile[i]);
            float circum = 2f * Mathf.PI * Mathf.Max(0.05f, profile[i].x);
            for (int s = 0; s <= sides; s++)
            {
                float frac = s / (float)sides;
                float a = 2f * Mathf.PI * frac;
                m.Add(new Vector3(profile[i].x * Mathf.Cos(a), profile[i].y, profile[i].x * Mathf.Sin(a)), new Vector2(frac * circum, vDist));
            }
        }
        int At(int i, int s) => i * ringCols + s;
        for (int i = 0; i + 1 < profile.Count; i++)
            for (int s = 0; s < sides; s++)
                m.Quad(At(i, s), At(i + 1, s), At(i + 1, s + 1), At(i, s + 1));
        if (capEnds)
        {
            Cap(m, profile[0], sides, false);
            Cap(m, profile[profile.Count - 1], sides, true);
        }
        return m.Build("Torneado", flat);
    }

    static void Cap(MeshBuilder m, Vector2 ring, int sides, bool top)
    {
        if (ring.x <= 0) return;
        int center = m.Add(new Vector3(0, ring.y, 0), new Vector2(0.5f, 0.5f)), start = -1;
        for (int s = 0; s < sides; s++)
        {
            float a = 2 * Mathf.PI * s / sides;
            float x = ring.x * Mathf.Cos(a), z = ring.x * Mathf.Sin(a);
            int v = m.Add(new Vector3(x, ring.y, z), new Vector2(0.5f + x, 0.5f + z));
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
    internal static Mesh Tube(IList<Vector3> path, IList<float> radius, int sides = 8)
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

    internal static Mesh Tube(IList<Vector3> path, float from, float to, int sides = 8)
    {
        var radius = new float[path.Count];
        for (int i = 0; i < path.Count; i++) radius[i] = Mathf.Lerp(from, to, path.Count > 1 ? i / (path.Count - 1f) : 0);
        return Tube(path, radius, sides);
    }

    // A closed ring in the XY plane (seen face-on from z).
    internal static Mesh Ring(float radius, float thickness, int segments = 20)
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
    internal static Mesh Extrude(IList<Vector2> outline, IList<float> half)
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

    internal static Mesh Extrude(IList<Vector2> outline, float half)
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
}
