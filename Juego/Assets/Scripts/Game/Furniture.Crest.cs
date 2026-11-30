using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The guild's crest on its furniture: shields in a metal frame and cloth that hangs in folds. Everything the crest paints is
// one material (CrestArt.MaterialOf), so a banner or shield is one draw call more than its wood and metal.
public static partial class Furniture
{
    const float RimWidth = 0.055f, RimDepth = 0.06f, DomeDepth = 0.045f; // of the shield's width

    static Finish CrestFinish(Crest c) => new Finish(CrestArt.MaterialOf(c), 1);

    // A shield facing -z: slightly domed painted face inside a bevelled metal frame, back at z = at.z + 0.02.
    static void CrestEmblem(FurnitureKit k, Vector3 at, float size)
    {
        var outline = CrestArt.Outline(k.S.Crest.Shape);
        float back = 0.02f, depth = Mathf.Max(0.022f, RimDepth * size);
        k.Shape(k.S.Metal, k.Temp(ShieldFrame(outline, size, depth)), at + new Vector3(0, 0, back));
        k.Mapped(CrestFinish(k.S.Crest), k.Temp(ShieldFace(outline, size)), at + new Vector3(0, 0, back - depth * 0.55f));
    }

    // Rings from the middle to the edge, bulging towards -z, its edge at z = 0.
    static Mesh ShieldFace(Vector2[] outline, float size)
    {
        const int Rings = 6;
        int n = outline.Length;
        var v = new List<Vector3> { new Vector3(0, 0, -DomeDepth * size) };
        var uv = new List<Vector2> { CrestArt.ShieldUv(Vector2.zero) };
        var normals = new List<Vector3> { Vector3.back };
        var t = new List<int>();
        for (int r = 1; r <= Rings; r++)
        {
            float s = r / (float)Rings;
            for (int i = 0; i < n; i++)
            {
                var p = outline[i] * s;
                v.Add(new Vector3(p.x, p.y, -DomeDepth * (1 - s * s)) * size);
                uv.Add(CrestArt.ShieldUv(p));
                var outward = outline[i].normalized;
                normals.Add(new Vector3(outward.x * 2 * DomeDepth * s / 0.5f, outward.y * 2 * DomeDepth * s / 0.5f, -1).normalized);
            }
        }
        int At(int ring, int i) => ring == 0 ? 0 : 1 + (ring - 1) * n + i % n;
        for (int r = 1; r <= Rings; r++)
            for (int i = 0; i < n; i++)
            {
                // The outline runs counter-clockwise seen from +z; the face looks to -z.
                if (r > 1) t.AddRange(new[] { At(r - 1, i), At(r - 1, i + 1), At(r, i + 1) });
                t.AddRange(new[] { At(r - 1, i), At(r, i + 1), At(r, i) });
            }
        return Solid("Cara del escudo", v, normals, uv, t);
    }

    // A ring round the shield: back at z = 0, rounded towards -z, its inner lip over the face's edge.
    static Mesh ShieldFrame(Vector2[] outline, float size, float depth)
    {
        int n = outline.Length;
        // Across the ring: how far out of the edge (in shield widths) and how deep (0 back, 1 front).
        var profile = new[] { (0.9f, 0f), (1f, 0f), (1f, 0.55f), (0.62f, 0.95f), (0.2f, 0.95f), (-0.35f, 0.6f), (-0.35f, 0.3f) };
        var miters = new Vector2[n];
        var stretch = new float[n];
        for (int i = 0; i < n; i++)
        {
            Vector2 before = Out(outline[(i + n - 1) % n], outline[i]), after = Out(outline[i], outline[(i + 1) % n]);
            miters[i] = (before + after).normalized;
            stretch[i] = 1 / Mathf.Max(0.55f, Vector2.Dot(miters[i], before));
        }
        Vector3 At(int i, int j)
        {
            var (o, d) = profile[j];
            var p = (outline[i] + miters[i] * (o * RimWidth * stretch[i])) * size;
            return new Vector3(p.x, p.y, -d * depth);
        }
        var v = new List<Vector3>();
        var normals = new List<Vector3>();
        var t = new List<int>();
        for (int i = 0; i < n; i++)
        {
            int i2 = (i + 1) % n;
            var side = Out(outline[i], outline[i2]);
            // Round along the curves, sharp at the corners.
            Vector2 o1 = Vector2.Dot(miters[i], side) > 0.95f ? miters[i] : side, o2 = Vector2.Dot(miters[i2], side) > 0.95f ? miters[i2] : side;
            for (int j = 0; j + 1 < profile.Length; j++)
            {
                float across = (profile[j + 1].Item1 - profile[j].Item1) * RimWidth * size, forward = (profile[j + 1].Item2 - profile[j].Item2) * depth;
                int s = v.Count;
                v.AddRange(new[] { At(i, j), At(i, j + 1), At(i2, j + 1), At(i2, j) });
                Vector3 n1 = new Vector3(o1.x * forward, o1.y * forward, across).normalized, n2 = new Vector3(o2.x * forward, o2.y * forward, across).normalized;
                normals.AddRange(new[] { n1, n1, n2, n2 });
                t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
            }
        }
        return Solid("Marco del escudo", v, normals, null, t);
    }

    // To the right of a counter-clockwise edge is outside.
    static Vector2 Out(Vector2 a, Vector2 b) => new Vector2(b.y - a.y, a.x - b.x).normalized;

    const int ClothColumns = 48, ClothRows = 20; // columns: a multiple of 4 and 6, so every point of every cut falls on one

    // The banner's cloth, both faces, hanging from z = 0 at y = 0: w wide, in folds that open towards the hem.
    static Mesh BannerCloth(CrestBanner cut, float w, float fold, float phase)
    {
        var v = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var t = new List<int>();
        Vector3 Point(float x, float down)
        {
            float f = Mathf.Clamp01(down / CrestTuning.BannerLength);
            float wave = Mathf.Sin(x * 11f + phase) * 0.7f + Mathf.Sin(x * 5f - phase * 1.7f + f * 1.2f) * 0.5f;
            float narrow = 1 - 0.035f * f;
            float sag = 0.012f * (1 - f) * (1 - Mathf.Cos(x * 4 * 2 * Mathf.PI)) * 0.5f; // the top edge dips between the loops
            return new Vector3(x * narrow * w, -(down + sag) * w, wave * fold * Mathf.Pow(f, 0.6f) * w);
        }
        for (int side = 0; side < 2; side++)
        {
            int start = v.Count;
            for (int i = 0; i <= ClothColumns; i++)
            {
                float x = -0.5f + i / (float)ClothColumns, length = CrestArt.ClothLength(cut, x);
                for (int j = 0; j <= ClothRows; j++)
                {
                    float down = length * j / ClothRows;
                    v.Add(Point(x, down));
                    uv.Add(CrestArt.BannerUv(new Vector2(x, CrestTuning.BannerTop - down)));
                    const float E = 0.01f;
                    var normal = Vector3.Cross(Point(x, down + E) - Point(x, down - E), Point(x + E, down) - Point(x - E, down)).normalized;
                    normals.Add(side == 0 ? -normal : normal);
                }
            }
            for (int i = 0; i < ClothColumns; i++)
                for (int j = 0; j < ClothRows; j++)
                {
                    int a = start + i * (ClothRows + 1) + j, b = a + ClothRows + 1;
                    if (side == 0) t.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
                    else t.AddRange(new[] { a, b + 1, b, a, a + 1, b + 1 });
                }
        }
        if (cut == CrestBanner.Fringed)
        {
            const int Threads = 34;
            for (int i = 0; i < Threads; i++)
            {
                float x = -0.5f + (i + 0.5f) / Threads, half = 0.36f / Threads;
                float top = CrestArt.ClothLength(cut, x) - 0.005f, low = top + CrestArt.FringeLength * (i % 2 == 0 ? 1f : 0.94f);
                for (int side = 0; side < 2; side++)
                {
                    int s = v.Count;
                    foreach (var (dx, down, along) in new[] { (-half, top, 1f), (half, top, 1f), (half * 0.6f, low, 0f), (-half * 0.6f, low, 0f) })
                    {
                        v.Add(Point(x + dx, down));
                        uv.Add(CrestArt.ThreadUv(along));
                        normals.Add(new Vector3(dx / half * 0.6f, 0, side == 0 ? -1 : 1).normalized);
                    }
                    t.AddRange(side == 0 ? new[] { s, s + 1, s + 2, s, s + 2, s + 3 } : new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
                }
            }
        }
        return Solid("Paño", v, normals, uv, t);
    }

    // Loops of the cloth's own border over the rod.
    static Mesh BannerLoops(float w, float rodRadius, int loops)
    {
        const int Steps = 10;
        var v = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var t = new List<int>();
        float r = rodRadius + 0.005f, half = w * 0.035f;
        for (int l = 0; l < loops; l++)
        {
            float x = Mathf.Lerp(-w * 0.45f, w * 0.45f, l / (loops - 1f));
            int s = v.Count;
            for (int i = 0; i <= Steps; i++)
            {
                // Up the front, over the rod and down the back.
                float f = i / (float)Steps, y, z;
                Vector3 normal;
                if (i == 0) { y = -0.035f; z = -0.004f; normal = Vector3.back; }
                else if (i == Steps) { y = -0.035f; z = 0.004f; normal = Vector3.forward; }
                else
                {
                    float a = Mathf.PI * ((i - 1f) / (Steps - 2f));
                    y = 0.02f + r * Mathf.Sin(a);
                    z = -r * Mathf.Cos(a);
                    normal = new Vector3(0, Mathf.Sin(a), -Mathf.Cos(a));
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    v.Add(new Vector3(x + e * half, y, z));
                    normals.Add(normal);
                    uv.Add(CrestArt.ThreadUv(f));
                }
            }
            for (int i = 0; i < Steps; i++)
            {
                int a = s + i * 2;
                t.AddRange(new[] { a, a + 2, a + 3, a, a + 3, a + 1 });
            }
        }
        return Solid("Presillas", v, normals, uv, t);
    }

    static Mesh Solid(string name, List<Vector3> v, List<Vector3> normals, List<Vector2> uv, List<int> t)
    {
        var m = new Mesh { name = name };
        m.SetVertices(v);
        m.SetNormals(normals);
        if (uv != null) m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        m.RecalculateBounds();
        return m;
    }

    static void CrestBannerPiece(FurnitureKit k)
    {
        var s = k.S;
        float w = k.Mounted ? k.Range(0.78f, 0.95f) : k.Range(0.72f, 0.86f), len = w * CrestTuning.BannerLength;
        float top = k.Mounted ? k.Range(3.4f, 3.7f) : len + k.Range(0.5f, 0.7f), z = k.Mounted ? -0.09f : -0.024f;
        const float Rod = 0.016f;
        var crest = CrestFinish(s.Crest);
        var at = new Vector3(0, top, z);
        // A wall banner's folds stay off the wall; a standing one has its pole behind.
        k.Mapped(crest, k.Temp(BannerCloth(s.Crest.Banner, w, k.Mounted ? 0.04f : 0.026f, k.Range(0f, 6f))), at);
        k.Mapped(crest, k.Temp(BannerLoops(w, Rod, 5)), at);
        var rod = k.Chance(0.5f) ? s.Metal : s.DarkWood;
        k.Rod(rod, new Vector3(-w / 2 - 0.1f, top + 0.02f, z), new Vector3(w / 2 + 0.1f, top + 0.02f, z), Rod);
        foreach (float x in new[] { -w / 2 - 0.12f, w / 2 + 0.12f }) k.Ball(s.Metal, new Vector3(x, top + 0.02f, z), Vector3.one * 0.05f);
        if (k.Mounted)
        {
            foreach (float x in new[] { -w / 2 - 0.05f, w / 2 + 0.05f }) k.Box(s.Metal, new Vector3(x, top + 0.02f, z / 2), new Vector3(0.02f, 0.03f, -z));
            return;
        }
        k.Rod(s.DarkWood, new Vector3(0, 0, 0.035f), new Vector3(0, top + 0.12f, 0.035f), 0.025f);
        k.Box(s.Metal, new Vector3(0, top + 0.02f, 0.008f), new Vector3(0.05f, 0.05f, 0.04f)); // holds the rod to the pole
        k.Shape(s.Metal, k.Temp(ProceduralMesh.Lathe(new[] { V(0.03f, 0), V(0.04f, 0.04f), V(0, 0.16f) }, 8, true)), new Vector3(0, top + 0.12f, 0.035f));
        k.Box(s.DarkWood, new Vector3(0, 0.03f, 0.035f), new Vector3(0.6f, 0.06f, 0.08f));
        k.Box(s.DarkWood, new Vector3(0, 0.03f, 0.035f), new Vector3(0.08f, 0.06f, 0.6f));
    }

    // The guild's shield on its own, for a wall; the galleries show every shape with it.
    public static GameObject CrestPiece(FurnitureStyle style, float size)
    {
        var k = new FurnitureKit(1, style);
        CrestEmblem(k, Vector3.zero, size);
        return k.Build("Escudo");
    }
}
