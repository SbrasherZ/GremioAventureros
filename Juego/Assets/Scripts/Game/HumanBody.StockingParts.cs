using System;
using System.Collections.Generic;
using UnityEngine;

// Mesh parts added to a stocking's band ring: edge trims (bat wings, fur, ruffle), a bell, a thigh strap with
// its buckle, and armour plates. Each part vertex copies the skinning and shape keys of the ring or skin vertex
// it sits on (its anchor), so it moves with the leg like the bow does.
public sealed partial class HumanBody
{
    const float StrapRingFlag = 3f; // UV5.w: leather thigh strap (_StockingStrapColor)
    const float MetalRingFlag = 4f; // UV5.w: metal (buckle, bell, gold armlet, plates; _StockingMetalColor)
    const float TrimRingFlag = 5f; // UV5.w: edge trim (_StockingTrimColor)
    public const float StrapTop = 0.63f; // thigh strap top edge above the floor (m)
    public const float StrapLeatherHeight = 0.025f; // leather strap width (m)
    public const float StrapGoldHeight = 0.02f; // gold armlet width (m)
    const float StrapLeatherThickness = 0.0025f; // strap stands this far off the skin (m)
    const float StrapGoldThickness = 0.003f;
    const float StrapClearance = 0.02f; // gap above a stocking band the strap would otherwise overlap (m)
    const float BuckleWidth = 0.022f; // buckle frame outer size (m)
    const float BuckleHeight = 0.03f;
    const float BuckleBar = 0.004f; // frame bar width (m)
    const float BuckleThickness = 0.0015f;
    const float BuckleLift = 0.0015f; // off the strap (m)
    const float RuffleHeight = 0.03f; // ruffle rises 3 cm above the band (m)
    const float RuffleOverlap = 0.003f; // starts this far below the band top so no gap shows (m)
    const float RuffleFlare = 0.012f; // opens this far outward at its top (m; 8 mm read as a flat collar)
    const float RuffleWave = 0.007f; // pleat depth (m; 4 mm barely showed)
    const float RuffleWaves = 10f; // pleats around the leg
    const float RuffleSheet = 0.0006f; // front and back sheets apart (m)
    const int RuffleRows = 4;
    const float FurRadius = 0.010f; // fur roll tube radius (m)
    const float FurPuff = 0.55f; // round puffs along the roll (share of its radius; smooth lumps read as a pipe)
    const float FurPuffs = 36f; // puffs round the leg
    const float FurTuft = 0.35f; // pointed tufts sticking out of the roll (share of its radius)
    const float FurTufts = 90f; // tufts round the leg
    const float FurTuftSharpness = 6f; // higher = thinner tuft points
    const int FurSubdivide = 4; // fur columns per band edge vertex
    const int FurSegments = 10;
    const float WingSpan = 0.04f; // each bat wing reaches this far sideways from its root (m)
    const float WingRise = 0.045f; // wing tips rise this high above the root (m)
    const float WingDrop = 0.004f; // root sits this far below the band top (m)
    const float WingThickness = 0.0008f;
    const float WingLift = 0.0004f; // back sheet off the band (m)
    const float WingWrapRadius = 0.075f; // the flat emblem bends round the thigh (m)
    const float BellRadius = 0.0065f; // bell ball (m)
    const float BellDrop = 0.008f; // hangs this far below the band bottom (m)
    const int BellRings = 8;
    const int BellSegments = 10;
    const float BellFlatten = 0.85f; // a slightly squat ball
    const float PlateGap = 0.009f; // plates stand this far off the skin (m; 6 mm let the skin poke through between sparse samples)
    const float PlateThickness = 0.003f;
    const float PlateOutlierShare = 1.35f; // a sample may stand at most this share of its row median...
    const float PlateOutlierSlack = 0.004f; // ...plus this (m)
    const int PlateSmoothPasses = 2;
    const float KneeDome = 0.008f; // knee cop bulge (m)
    const float ShinLow = 0.14f, ShinHigh = 0.40f, ShinHalfDeg = 65f; // shin plate heights above the floor (m), half angle
    const float KneeLow = 0.40f, KneeHigh = 0.50f, KneeHalfDeg = 55f;
    const float ThighPlateLow = 0.50f, ThighPlateHigh = 0.61f, ThighPlateHalfDeg = 55f;
    const int PlateRows = 10, PlateCols = 9;
    const float PlateKneeAt = 0.52f; // leg position where the leg centre line starts moving to the hip (as AnimeToon)
    const float PartDedupe = 0.001f; // edge vertices closer than this are one (UV seam duplicates)

    const float LegPlateRingFlag = 6f; // UV5.w: leg armour plates, own renderer, drawn with or without stockings (_LegPlateColor)

    // Ring parts as one number for the ring cache key: bow 1, bell 2, trim << 3, strap << 5 (4 was the plates).
    static int RingPartsOf(StockingLook l) =>
        (l.BowColor.a > StockingOnAlphaThreshold ? 1 : 0) | (l.Bell ? 2 : 0)
        | ((int)l.Trim << 3) | ((int)l.Strap << 5);

    static bool PartBow(int parts) => (parts & 1) != 0;
    static bool PartBell(int parts) => (parts & 2) != 0;
    static StockingTrim PartTrim(int parts) => (StockingTrim)((parts >> 3) & 3);
    static StockingStrap PartStrap(int parts) => (StockingStrap)((parts >> 5) & 3);

    // New part geometry before it joins the ring: anchors are ring vertex indices (or skin vertices for plates).
    sealed class PartMesh
    {
        public readonly List<Vector3> Pos = new List<Vector3>();
        public readonly List<Vector3> Nrm = new List<Vector3>();
        public readonly List<int> Tris = new List<int>();
        public readonly List<int> Anchor = new List<int>();

        // A grid of cols x (rows + 1) points; quads between neighbouring columns (cyclic when wrap). Faces point
        // along hint (or against it for a back sheet); normals are the averaged face normals.
        public void Grid(int cols, int rows, bool wrap, Func<int, int, Vector3> at, Func<int, int, Vector3> hint, bool back, Func<int, int, int> anchor)
        {
            int start = Pos.Count;
            for (int c = 0; c < cols; c++)
                for (int r = 0; r <= rows; r++)
                {
                    Pos.Add(at(c, r));
                    Nrm.Add(Vector3.zero);
                    Anchor.Add(anchor(c, r));
                }
            int spans = wrap ? cols : cols - 1;
            for (int c = 0; c < spans; c++)
            {
                int c2 = (c + 1) % cols;
                for (int r = 0; r < rows; r++)
                {
                    int a = start + c * (rows + 1) + r, b = start + c2 * (rows + 1) + r, d = a + 1, e = b + 1;
                    Vector3 fn = Vector3.Cross(Pos[b] - Pos[a], Pos[d] - Pos[a]);
                    Vector3 h = hint(c, r);
                    if ((Vector3.Dot(fn, h) >= 0f) == back) { (b, d) = (d, b); fn = -fn; }
                    Tris.Add(a); Tris.Add(b); Tris.Add(e);
                    Tris.Add(a); Tris.Add(e); Tris.Add(d);
                    Nrm[a] += fn; Nrm[b] += fn; Nrm[d] += fn; Nrm[e] += fn;
                }
            }
            // divide by hand: Vector3.normalized returns zero under 1e-5, and the small parts' face normals are that short
            for (int k = start; k < Pos.Count; k++)
                Nrm[k] = Nrm[k].sqrMagnitude > 1e-20f ? Nrm[k] / Mathf.Sqrt(Nrm[k].sqrMagnitude) : Vector3.up;
        }

        // A flat fan (outline around the origin of a local frame) as front and back sheets.
        public void FlatFan(List<Vector2> outline, Func<Vector2, float, Vector3> place, Vector3 facing, float front, float backZ, int anchor, bool mirrorWinding)
        {
            for (int sheet = 0; sheet < 2; sheet++)
            {
                bool isFront = sheet == 0;
                float z = isFront ? front : backZ;
                int centre = Pos.Count;
                Pos.Add(place(Vector2.zero, z)); Nrm.Add(isFront ? facing : -facing); Anchor.Add(anchor);
                for (int i = 0; i < outline.Count; i++)
                {
                    Pos.Add(place(outline[i], z)); Nrm.Add(isFront ? facing : -facing); Anchor.Add(anchor);
                }
                for (int i = 0; i + 1 < outline.Count; i++)
                {
                    int a = centre, b = centre + 1 + i, c = centre + 2 + i;
                    Vector3 fn = Vector3.Cross(Pos[b] - Pos[a], Pos[c] - Pos[a]);
                    bool towards = Vector3.Dot(fn, facing) >= 0f;
                    if (towards != isFront) (b, c) = (c, b);
                    Tris.Add(a); Tris.Add(b); Tris.Add(c);
                }
            }
        }
    }

    static Vector2 LegCentreAt(LegMetrics m, float sideSign, float legPos)
    {
        Vector4 c = sideSign > 0f ? m.LegCentreR : m.LegCentreL;
        float t = Mathf.Clamp01((legPos - PlateKneeAt) / (1f - PlateKneeAt));
        return Vector2.Lerp(new Vector2(c.x, c.y), new Vector2(c.z, c.w), t);
    }

    static void LegAxes(LegMetrics m, out Vector3 up, out Vector3 fwd, out Vector3 side)
    {
        up = m.Up.sqrMagnitude > 1e-6f ? m.Up.normalized : Vector3.up;
        fwd = m.Forward.sqrMagnitude > 1e-6f ? m.Forward.normalized : Vector3.forward;
        side = Vector3.Cross(up, fwd);
    }

    static Vector3 Radial(Vector3 p, LegMetrics m, float sideSign, float legPos)
    {
        LegAxes(m, out _, out var fwd, out var side);
        Vector2 c = LegCentreAt(m, sideSign, legPos);
        Vector3 r = side * (Vector3.Dot(p, side) - c.x) + fwd * (Vector3.Dot(p, fwd) - c.y);
        return r.sqrMagnitude > 1e-10f ? r.normalized : fwd;
    }

    static float AngleAround(Vector3 p, LegMetrics m, float sideSign, float legPos)
    {
        LegAxes(m, out _, out var fwd, out var side);
        Vector2 c = LegCentreAt(m, sideSign, legPos);
        return Mathf.Atan2(Vector3.Dot(p, side) - c.x, Vector3.Dot(p, fwd) - c.y);
    }

    // Edge vertices of one leg's band, ordered around the leg, seam duplicates dropped.
    static List<int> OrderedEdge(IEnumerable<int> candidates, List<Vector3> pos, LegMetrics m, float sideSign, float legPos)
    {
        var list = new List<(float a, int i)>();
        foreach (int i in candidates) list.Add((AngleAround(pos[i], m, sideSign, legPos), i));
        list.Sort((p, q) => p.a.CompareTo(q.a));
        var ordered = new List<int>(list.Count);
        foreach (var (_, i) in list)
            if (ordered.Count == 0 || (pos[i] - pos[ordered[ordered.Count - 1]]).sqrMagnitude > PartDedupe * PartDedupe)
                ordered.Add(i);
        if (ordered.Count > 2 && (pos[ordered[0]] - pos[ordered[ordered.Count - 1]]).sqrMagnitude <= PartDedupe * PartDedupe)
            ordered.RemoveAt(ordered.Count - 1);
        return ordered;
    }

    // The ring vertex among candidates whose normal best faces dir.
    static int BestFacing(IEnumerable<int> candidates, List<Vector3> nrm, Vector3 dir)
    {
        int best = -1;
        float bestDot = float.NegativeInfinity;
        foreach (int i in candidates)
        {
            float d = Vector3.Dot(nrm[i], dir);
            if (d > bestDot) { bestDot = d; best = i; }
        }
        return best;
    }

    static void AppendRuffle(PartMesh pm, List<int> edge, List<Vector3> rp, LegMetrics m, float sideSign, float legPos)
    {
        if (edge.Count < 3) return;
        LegAxes(m, out var up, out _, out _);
        Vector3 At(int c, int r, float inset)
        {
            Vector3 p = rp[edge[c]];
            Vector3 radial = Radial(p, m, sideSign, legPos);
            float h = (float)r / RuffleRows;
            float theta = AngleAround(p, m, sideSign, legPos);
            float outward = RuffleFlare * Mathf.Pow(h, 1.5f) + RuffleWave * h * Mathf.Sin(RuffleWaves * theta) - inset;
            return p + up * (h * (RuffleHeight + RuffleOverlap) - RuffleOverlap) + radial * outward;
        }
        Vector3 Hint(int c, int r) => Radial(rp[edge[c]], m, sideSign, legPos);
        pm.Grid(edge.Count, RuffleRows, true, (c, r) => At(c, r, 0f), Hint, false, (c, r) => edge[c]);
        pm.Grid(edge.Count, RuffleRows, true, (c, r) => At(c, r, RuffleSheet), Hint, true, (c, r) => edge[c]);
    }

    static void AppendFur(PartMesh pm, List<int> edge, List<Vector3> rp, LegMetrics m, float sideSign, float legPos)
    {
        int n = edge.Count;
        if (n < 3) return;
        LegAxes(m, out var up, out _, out _);
        // Sub-columns between the band's edge vertices: with one column per vertex the puffs aliased into a pipe.
        int cols = n * FurSubdivide;
        Vector3 Base(int k)
        {
            int c = k / FurSubdivide;
            return Vector3.Lerp(rp[edge[c]], rp[edge[(c + 1) % n]], (float)(k % FurSubdivide) / FurSubdivide);
        }
        Vector3 Centre(int k)
        {
            Vector3 p = Base(k);
            return p + up * (FurRadius * 0.3f) + Radial(p, m, sideSign, legPos) * (FurRadius * 0.5f);
        }
        Vector3 At(int k, int r)
        {
            Vector3 p = Base(k);
            Vector3 radial = Radial(p, m, sideSign, legPos);
            float phi = 2f * Mathf.PI * r / FurSegments;
            float theta = AngleAround(p, m, sideSign, legPos);
            float puff = FurPuff * (Mathf.Abs(Mathf.Sin(theta * FurPuffs * 0.5f)) - 0.5f);
            float tuft = FurTuft * Mathf.Pow(Mathf.Abs(Mathf.Sin(theta * FurTufts * 0.5f + 2f * phi)), FurTuftSharpness);
            return Centre(k) + (radial * Mathf.Cos(phi) + up * Mathf.Sin(phi)) * (FurRadius * (1f + puff + tuft));
        }
        int Anchor(int k, int r) => edge[((k + FurSubdivide / 2) / FurSubdivide) % n];
        pm.Grid(cols, FurSegments, true, At, (k, r) => At(k, r) - Centre(k), false, Anchor);
    }

    // Local frame on a band vertex: x round the leg, y up, z out of the band; the emblem bends round the thigh.
    static Func<Vector2, float, Vector3> BandFrame(Vector3 p, Vector3 n, Vector3 up, float wrapRadius)
    {
        Vector3 nz = n.normalized;
        Vector3 uy = Vector3.ProjectOnPlane(up, nz).normalized;
        Vector3 tx = Vector3.Cross(uy, nz);
        return (q, z) => p + tx * q.x + uy * q.y + nz * (z - q.x * q.x / (2f * wrapRadius));
    }

    // A bat wing from its root: arched top edge out to the tip, scalloped bottom edge back (thin outlines read as spikes).
    static readonly Vector2[] WingOutline =
    {
        new Vector2(0.04f, 0.28f), new Vector2(0.22f, 0.78f), new Vector2(0.52f, 0.98f), new Vector2(1.00f, 0.86f),
        new Vector2(0.86f, 0.44f), new Vector2(0.73f, 0.56f), new Vector2(0.60f, 0.24f), new Vector2(0.45f, 0.38f),
        new Vector2(0.31f, 0.08f), new Vector2(0.17f, 0.20f), new Vector2(0.05f, 0.00f),
    };

    static void AppendBatWings(PartMesh pm, int anchor, List<Vector3> rp, List<Vector3> rn, LegMetrics m)
    {
        LegAxes(m, out var up, out _, out _);
        var place = BandFrame(rp[anchor] - up * WingDrop, rn[anchor], up, WingWrapRadius);
        Vector3 facing = rn[anchor].normalized;
        foreach (float mirror in new[] { 1f, -1f })
        {
            var outline = new List<Vector2>(WingOutline.Length);
            foreach (var q in WingOutline) outline.Add(new Vector2(mirror * q.x * WingSpan, q.y * WingRise));
            pm.FlatFan(outline, place, facing, WingLift + WingThickness, WingLift, anchor, mirror < 0f);
        }
    }

    static void AppendBell(PartMesh pm, int anchor, List<Vector3> rp, List<Vector3> rn, LegMetrics m)
    {
        LegAxes(m, out var up, out _, out _);
        Vector3 nz = rn[anchor].normalized;
        Vector3 tx = Vector3.Cross(Vector3.ProjectOnPlane(up, nz).normalized, nz);
        Vector3 centre = rp[anchor] - up * (BellDrop + BellRadius) + nz * BellRadius;
        Vector3 At(int c, int r)
        {
            float lam = 2f * Mathf.PI * c / BellSegments, phi = Mathf.PI * r / BellRings;
            return centre + (up * (Mathf.Cos(phi) * BellFlatten) + (tx * Mathf.Cos(lam) + nz * Mathf.Sin(lam)) * Mathf.Sin(phi)) * BellRadius;
        }
        pm.Grid(BellSegments, BellRings, true, At, (c, r) => At(c, r) - centre, false, (c, r) => anchor);
    }

    static void AppendBuckle(PartMesh pm, int anchor, List<Vector3> rp, List<Vector3> rn, LegMetrics m, float strapMetres)
    {
        LegAxes(m, out var up, out _, out _);
        var place = BandFrame(rp[anchor] - up * (0.5f * strapMetres), rn[anchor], up, WingWrapRadius);
        Vector2 o = new Vector2(0.5f * BuckleWidth, 0.5f * BuckleHeight), i = o - new Vector2(BuckleBar, BuckleBar);
        Vector2[] outer = { new Vector2(-o.x, -o.y), new Vector2(o.x, -o.y), new Vector2(o.x, o.y), new Vector2(-o.x, o.y) };
        Vector2[] inner = { new Vector2(-i.x, -i.y), new Vector2(i.x, -i.y), new Vector2(i.x, i.y), new Vector2(-i.x, i.y) };
        // The frame as a closed ring of 4 corners x (outer, inner), front and back.
        Vector3 At(int c, int r, float z) => place(r == 0 ? outer[c] : inner[c], z);
        Vector3 facing = rn[anchor].normalized;
        pm.Grid(4, 1, true, (c, r) => At(c, r, BuckleLift + BuckleThickness), (c, r) => facing, false, (c, r) => anchor);
        pm.Grid(4, 1, true, (c, r) => At(c, r, BuckleLift), (c, r) => facing, true, (c, r) => anchor);
    }

    // Both legs' armour plates as one skinned mesh: each vertex takes the skinning, leg position and shape keys of
    // the skin vertex it was sampled from, tagged UV5.w = LegPlateRingFlag.
    static Mesh BuildLegPlatesMesh(Mesh src, LegMetrics m)
    {
        var verts = src.vertices;
        var uv3 = new List<Vector4>(verts.Length);
        src.GetUVs(3, uv3);
        if (uv3.Count != verts.Length) return null;
        var pm = new PartMesh();
        AppendPlates(pm, verts, uv3, m, -1f);
        AppendPlates(pm, verts, uv3, m, 1f);
        return SkinPartsMesh(src, "LegPlates", 3f, (pm, LegPlateRingFlag));
    }

    // Parts anchored on skin vertices as one skinned mesh: each vertex takes the skinning, paint positions and shape
    // keys of its anchor, its zone set to zone and UV5.w to its part's flag.
    static Mesh SkinPartsMesh(Mesh src, string name, float zone, params (PartMesh pm, float flag)[] parts)
    {
        var verts = src.vertices;
        int count = verts.Length;
        var uv0 = src.uv;
        var tangents = src.tangents;
        var uv3 = new List<Vector4>(count);
        var uv4 = new List<Vector3>(count);
        var uv5 = new List<Vector4>(count);
        src.GetUVs(3, uv3);
        src.GetUVs(4, uv4);
        src.GetUVs(5, uv5);
        var weights = src.boneWeights;
        if (uv3.Count != count || uv4.Count != count || uv5.Count != count || weights.Length != count) return null;
        var pos = new List<Vector3>();
        var nrm = new List<Vector3>();
        var tris = new List<int>();
        var anchors = new List<int>();
        var flags = new List<float>();
        foreach (var (pm, flag) in parts)
        {
            int baseIdx = pos.Count;
            pos.AddRange(pm.Pos);
            nrm.AddRange(pm.Nrm);
            anchors.AddRange(pm.Anchor);
            foreach (int t in pm.Tris) tris.Add(baseIdx + t);
            for (int k = 0; k < pm.Pos.Count; k++) flags.Add(flag);
        }
        int n = pos.Count;
        if (n == 0) return null;
        var o3 = new List<Vector4>(n);
        var o4 = new List<Vector3>(n);
        var o5 = new List<Vector4>(n);
        var ow = new BoneWeight[n];
        var o0 = uv0 != null && uv0.Length == count ? new List<Vector2>(n) : null;
        var ot = tangents != null && tangents.Length == count ? new List<Vector4>(n) : null;
        for (int k = 0; k < n; k++)
        {
            int a = anchors[k];
            Vector4 p3 = uv3[a];
            p3.x = zone;
            o3.Add(p3);
            o4.Add(uv4[a]);
            Vector4 p5 = uv5[a];
            p5.w = flags[k];
            o5.Add(p5);
            ow[k] = NormalizeBoneWeight(weights[a]);
            o0?.Add(uv0[a]);
            ot?.Add(tangents[a]);
        }
        var mesh = new Mesh { name = name, indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        mesh.SetVertices(pos);
        mesh.SetNormals(nrm);
        if (ot != null) mesh.SetTangents(ot);
        if (o0 != null) mesh.SetUVs(0, o0);
        mesh.SetUVs(3, o3);
        mesh.SetUVs(4, o4);
        mesh.SetUVs(5, o5);
        mesh.boneWeights = ow;
        mesh.bindposes = src.bindposes;
        mesh.SetTriangles(tris, 0, true);
        // Shape keys follow the anchor skin vertex (positions only; parts keep their own normals).
        var dv = new Vector3[count];
        var pd = new Vector3[n];
        var zero = new Vector3[n];
        for (int sh = 0; sh < src.blendShapeCount; sh++)
        {
            int frames = src.GetBlendShapeFrameCount(sh);
            bool any = false;
            for (int f = 0; f < frames && !any; f++)
            {
                src.GetBlendShapeFrameVertices(sh, f, dv, null, null);
                for (int k = 0; k < n && !any; k++) any = dv[anchors[k]].sqrMagnitude > StockingBlendDeltaEpsSq;
            }
            if (!any) continue;
            for (int f = 0; f < frames; f++)
            {
                src.GetBlendShapeFrameVertices(sh, f, dv, null, null);
                for (int k = 0; k < n; k++) pd[k] = dv[anchors[k]];
                mesh.AddBlendShapeFrame(src.GetBlendShapeName(sh), src.GetBlendShapeFrameWeight(sh, f), pd, zero, zero);
            }
        }
        mesh.RecalculateBounds();
        return mesh;
    }

    // Fills unknown entries of a line by linear interpolation between known ones (ends copy the nearest).
    static bool FillLine<T>(T[] values, bool[] known) where T : struct
    {
        int n = values.Length, first = -1;
        for (int i = 0; i < n; i++) if (known[i]) { first = i; break; }
        if (first < 0) return false;
        int prev = -1;
        for (int i = 0; i < n; i++)
        {
            if (!known[i]) continue;
            if (prev < 0) for (int k = 0; k < i; k++) values[k] = values[i];
            else for (int k = prev + 1; k < i; k++) values[k] = LerpValue(values[prev], values[i], (float)(k - prev) / (i - prev));
            prev = i;
        }
        for (int k = prev + 1; k < n; k++) values[k] = values[prev];
        return true;
    }

    static T LerpValue<T>(T a, T b, float t)
    {
        if (a is float fa && b is float fb) return (T)(object)Mathf.Lerp(fa, fb, t);
        if (a is Vector2 va && b is Vector2 vb) return (T)(object)Vector2.Lerp(va, vb, t);
        return a;
    }

    // Armour plates on one leg: shin, knee cop and thigh, shells that follow the leg's own profile, anchored on
    // the nearest skin vertex of each sample so they bend with the knee and follow the thigh keys.
    static void AppendPlates(PartMesh pm, Vector3[] srcVerts, List<Vector4> srcUv3, LegMetrics m, float sideSign)
    {
        LegAxes(m, out var up, out var fwd, out var side);
        float span = Mathf.Max(1e-5f, m.Span);
        void Plate(float hLo, float hHi, float halfDeg, float dome)
        {
            float lLo = hLo / span, lHi = hHi / span, half = halfDeg * Mathf.Deg2Rad;
            // Row centres: the real middle of the leg section at each height (the bone line hugs the shin's front).
            var sum = new Vector2[PlateRows + 1];
            var count = new int[PlateRows + 1];
            var legVerts = new List<int>();
            for (int v = 0; v < srcVerts.Length; v++)
            {
                if (Mathf.RoundToInt(srcUv3[v].x) != 3 || Mathf.Sign(srcVerts[v].x) != sideSign) continue;
                float l = srcUv3[v].w;
                if (l < lLo || l > lHi) continue;
                int bi = Mathf.RoundToInt((l - lLo) / (lHi - lLo) * PlateRows);
                sum[bi] += new Vector2(Vector3.Dot(srcVerts[v], side), Vector3.Dot(srcVerts[v], fwd));
                count[bi]++;
                legVerts.Add(v);
            }
            // A straight axis fitted through the row middles (weighted by vertex count): sparse rows jitter on their own.
            float sw = 0f, si = 0f, sii = 0f;
            Vector2 sc = Vector2.zero, sic = Vector2.zero;
            for (int i = 0; i <= PlateRows; i++)
            {
                if (count[i] == 0) continue;
                Vector2 mid = sum[i] / count[i];
                float w = count[i];
                sw += w; si += w * i; sii += w * i * i; sc += w * mid; sic += w * i * mid;
            }
            if (sw <= 0f) return;
            float det = sw * sii - si * si;
            Vector2 slope = Mathf.Abs(det) > 1e-6f ? (sw * sic - si * sc) / det : Vector2.zero;
            Vector2 icept = (sc - slope * si) / sw;
            var centre = new Vector2[PlateRows + 1];
            for (int i = 0; i <= PlateRows; i++) centre[i] = icept + slope * i;
            var rad = new float[PlateRows + 1, PlateCols + 1];
            var idx = new int[PlateRows + 1, PlateCols + 1];
            for (int i = 0; i <= PlateRows; i++) for (int j = 0; j <= PlateCols; j++) { rad[i, j] = -1f; idx[i, j] = -1; }
            foreach (int v in legVerts)
            {
                float l = srcUv3[v].w;
                int bi = Mathf.RoundToInt((l - lLo) / (lHi - lLo) * PlateRows);
                Vector2 rel = new Vector2(Vector3.Dot(srcVerts[v], side), Vector3.Dot(srcVerts[v], fwd)) - centre[bi];
                float a = Mathf.Atan2(rel.x, rel.y);
                if (Mathf.Abs(a) > half) continue;
                int bj = Mathf.RoundToInt((a + half) / (2f * half) * PlateCols);
                if (rel.magnitude > rad[bi, bj]) { rad[bi, bj] = rel.magnitude; idx[bi, bj] = v; }
            }
            // Empty samples: interpolate along the row, then copy from the nearest row.
            for (int i = 0; i <= PlateRows; i++)
            {
                var row = new float[PlateCols + 1];
                var has = new bool[PlateCols + 1];
                for (int j = 0; j <= PlateCols; j++) { row[j] = rad[i, j]; has[j] = idx[i, j] >= 0; }
                if (!FillLine(row, has)) continue;
                for (int j = 0; j <= PlateCols; j++)
                {
                    if (idx[i, j] >= 0) continue;
                    rad[i, j] = row[j];
                    for (int d = 1; d <= PlateCols && idx[i, j] < 0; d++)
                    {
                        if (j - d >= 0 && has[j - d]) idx[i, j] = idx[i, j - d];
                        else if (j + d <= PlateCols && has[j + d]) idx[i, j] = idx[i, j + d];
                    }
                }
            }
            for (int pass = 0; pass < PlateRows; pass++)
                for (int i = 0; i <= PlateRows; i++)
                    for (int j = 0; j <= PlateCols; j++)
                    {
                        if (idx[i, j] >= 0) continue;
                        int ni = i > 0 && idx[i - 1, j] >= 0 ? i - 1 : i < PlateRows && idx[i + 1, j] >= 0 ? i + 1 : -1;
                        if (ni >= 0) { rad[i, j] = rad[ni, j]; idx[i, j] = idx[ni, j]; }
                    }
            for (int i = 0; i <= PlateRows; i++) for (int j = 0; j <= PlateCols; j++) if (idx[i, j] < 0) return; // not enough leg here
            // Stray samples (the knee crease, the inner thigh) would make spikes: cap each row near its median.
            for (int i = 0; i <= PlateRows; i++)
            {
                var row = new List<float>();
                for (int j = 0; j <= PlateCols; j++) row.Add(rad[i, j]);
                row.Sort();
                float cap = row[row.Count / 2] * PlateOutlierShare + PlateOutlierSlack;
                for (int j = 0; j <= PlateCols; j++) rad[i, j] = Mathf.Min(rad[i, j], cap);
            }
            // Each sample takes the largest radius around it: the skin bulges between the sparse vertices.
            var grown = new float[PlateRows + 1, PlateCols + 1];
            for (int i = 0; i <= PlateRows; i++)
                for (int j = 0; j <= PlateCols; j++)
                {
                    float r = rad[i, j];
                    for (int di = -1; di <= 1; di++)
                        for (int dj = -1; dj <= 1; dj++)
                        {
                            int ni = i + di, nj = j + dj;
                            if (ni >= 0 && nj >= 0 && ni <= PlateRows && nj <= PlateCols) r = Mathf.Max(r, rad[ni, nj]);
                        }
                    grown[i, j] = r;
                }
            // Then a smooth shell: average neighbours, never sinking below the grown radius by more than the gap.
            for (int pass = 0; pass < PlateSmoothPasses; pass++)
            {
                var smooth = new float[PlateRows + 1, PlateCols + 1];
                for (int i = 0; i <= PlateRows; i++)
                    for (int j = 0; j <= PlateCols; j++)
                    {
                        float total = 0f; int n = 0;
                        for (int di = -1; di <= 1; di++)
                            for (int dj = -1; dj <= 1; dj++)
                            {
                                int ni = i + di, nj = j + dj;
                                if (ni >= 0 && nj >= 0 && ni <= PlateRows && nj <= PlateCols) { total += grown[ni, nj]; n++; }
                            }
                        smooth[i, j] = Mathf.Max(total / n, rad[i, j]);
                    }
                grown = smooth;
            }
            rad = grown;
            Vector3 Out(int j, int i)
            {
                float a = Mathf.Lerp(-half, half, (float)j / PlateCols);
                return side * Mathf.Sin(a) + fwd * Mathf.Cos(a);
            }
            Vector3 At(int j, int i, float extra)
            {
                float l = Mathf.Lerp(lLo, lHi, (float)i / PlateRows);
                float r = rad[i, j] + PlateGap + extra + dome * Mathf.Sin(Mathf.PI * i / PlateRows) * Mathf.Sin(Mathf.PI * j / PlateCols);
                return side * centre[i].x + fwd * centre[i].y + Out(j, i) * r + up * (m.Floor + l * span);
            }
            pm.Grid(PlateCols + 1, PlateRows, false, (j, i) => At(j, i, PlateThickness), Out, false, (j, i) => idx[i, j]);
            pm.Grid(PlateCols + 1, PlateRows, false, (j, i) => At(j, i, 0f), Out, true, (j, i) => idx[i, j]);
            // Rims: bottom, top and both sides, between the inner and outer sheets.
            pm.Grid(PlateCols + 1, 1, false, (j, r) => At(j, 0, r * PlateThickness), (j, r) => -up, false, (j, r) => idx[0, j]);
            pm.Grid(PlateCols + 1, 1, false, (j, r) => At(j, PlateRows, r * PlateThickness), (j, r) => up, false, (j, r) => idx[PlateRows, j]);
            pm.Grid(PlateRows + 1, 1, false, (i, r) => At(0, i, r * PlateThickness), (i, r) => -Vector3.Cross(up, Out(0, i)), false, (i, r) => idx[i, 0]);
            pm.Grid(PlateRows + 1, 1, false, (i, r) => At(PlateCols, i, r * PlateThickness), (i, r) => Vector3.Cross(up, Out(PlateCols, i)), false, (i, r) => idx[i, PlateCols]);
        }
        Plate(ShinLow, ShinHigh, ShinHalfDeg, 0f);
        Plate(KneeLow, KneeHigh, KneeHalfDeg, KneeDome);
        Plate(ThighPlateLow, ThighPlateHigh, ThighPlateHalfDeg, 0f);
    }
}
