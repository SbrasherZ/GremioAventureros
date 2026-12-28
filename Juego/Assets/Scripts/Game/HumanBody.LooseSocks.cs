using System;
using System.Collections.Generic;
using UnityEngine;

// Loose socks (StockingLook.Loose): the baggy knit tube of the nineties, slumped in rolls over the shoe. A grid is
// measured on the leg skin by rays, each point keeping the skinning and shape keys of the skin it was measured on.
public sealed partial class HumanBody
{
    const float LooseLowBack = 0.050f;   // the slumped hem above the floor, behind the heel (m)
    const float LooseLowFront = 0.074f;  // and over the instep (m)
    const float LooseUnderBand = 0.006f; // the tube starts this far under the sock's top edge (m)
    const float LooseGapTop = 0.004f, LooseGapLow = 0.017f; // off the skin at the top and at the hem, before the rolls (m)
    const float LooseRollTop = 0.003f, LooseRollLow = 0.024f; // how far the rolls stand out (m)
    const float LooseRolls = 7f;         // rolls from top to hem, closer together low down
    const float LooseRollBunch = 1.5f;   // exponent bunching them towards the shoe
    const float LooseAnkleHeight = 0.12f; // under it the foot runs forward: measured round the ankle's own centre (m)
    const float LooseFootReach = 0.030f; // the tube reaches this far past the ankle over the instep; the shoe comes out of it (m)
    const float LooseCreaseDark = 0.45f; // UV5.w share over the trim flag that AnimeToon darkens as a crease
    const int LooseCols = 44, LooseRows = 56;

    static readonly Dictionary<(bool female, int topMm), Mesh> SharedLooseSockMeshes = new Dictionary<(bool, int), Mesh>();
    readonly StockingRingSlot looseSocks = new StockingRingSlot();
    public SkinnedMeshRenderer LooseSocksRenderer => looseSocks.Renderer;

    void EnsureLooseSocks(float top, LegMetrics metrics)
    {
        int topMm = Mathf.RoundToInt(top * StockingTopMmScale);
        if (looseSocks.Renderer != null && looseSocks.TopMm == topMm) return;
        ClearStockingRing(looseSocks);
        if (skinnedRenderer == null || skinnedRenderer.sharedMesh == null) return;
        if (!SharedLooseSockMeshes.TryGetValue((Female, topMm), out var mesh) || mesh == null)
        {
            mesh = BuildLooseSocksMesh(skinnedRenderer.sharedMesh, metrics, top);
            if (mesh == null) return;
            SharedLooseSockMeshes[(Female, topMm)] = mesh;
        }
        AttachRingRenderer(looseSocks, mesh, metrics, "LooseSocks");
        looseSocks.TopMm = topMm;
    }

    // A point of the leg skin: a triangle and where in it.
    struct SkinSample { public int A, B, C; public float U, V; }

    static Mesh BuildLooseSocksMesh(Mesh src, LegMetrics m, float top)
    {
        var verts = src.vertices;
        int count = verts.Length;
        var uv3 = new List<Vector4>(count);
        var uv4 = new List<Vector3>(count);
        var uv5 = new List<Vector4>(count);
        src.GetUVs(3, uv3);
        src.GetUVs(4, uv4);
        src.GetUVs(5, uv5);
        var weights = src.boneWeights;
        if (uv3.Count != count || uv4.Count != count || uv5.Count != count || weights.Length != count) return null;
        LegAxes(m, out var up, out var fwd, out var side);
        float Height(int i) => Vector3.Dot(verts[i], up) - m.Floor;

        var pm = new PartMesh();
        var samples = new List<SkinSample>();
        var dark = new List<float>();
        foreach (float sign in new[] { -1f, 1f })
        {
            // this leg's skin triangles between the sole and the top
            var tris = new List<(int a, int b, int c, float lo, float hi)>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var t = src.GetTriangles(s);
                for (int k = 0; k < t.Length; k += 3)
                {
                    int a = t[k], b = t[k + 1], c = t[k + 2];
                    if (Mathf.RoundToInt(uv3[a].x) != 3 || Vector3.Dot(verts[a], side) * sign <= 0f) continue;
                    float ha = Height(a), hb = Height(b), hc = Height(c), lo = Mathf.Min(ha, Mathf.Min(hb, hc));
                    if (lo < top + 0.03f) tris.Add((a, b, c, lo, Mathf.Max(ha, Mathf.Max(hb, hc))));
                }
            }
            if (tris.Count == 0) return null;

            // the section's middle at a height
            Vector2 Centre(float h)
            {
                Vector2 min = Vector2.one * float.MaxValue, max = Vector2.one * float.MinValue;
                foreach (var t in tris)
                    if (t.lo <= h && t.hi >= h)
                        foreach (int i in new[] { t.a, t.b, t.c })
                        {
                            var q = new Vector2(Vector3.Dot(verts[i], side), Vector3.Dot(verts[i], fwd));
                            min = Vector2.Min(min, q);
                            max = Vector2.Max(max, q);
                        }
                return 0.5f * (min + max);
            }

            // The outermost skin along a horizontal ray from the middle.
            bool Ray(Vector3 from, Vector3 dir, float h, out float reach, out SkinSample hit)
            {
                reach = 0f;
                hit = default;
                foreach (var t in tris)
                {
                    if (t.lo > h || t.hi < h) continue;
                    Vector3 e1 = verts[t.b] - verts[t.a], e2 = verts[t.c] - verts[t.a], p = Vector3.Cross(dir, e2);
                    float det = Vector3.Dot(e1, p);
                    if (Mathf.Abs(det) < 1e-14f) continue;
                    Vector3 o = from - verts[t.a], q = Vector3.Cross(o, e1);
                    float u = Vector3.Dot(o, p) / det, v = Vector3.Dot(dir, q) / det, d = Vector3.Dot(e2, q) / det;
                    if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f || d <= reach) continue;
                    reach = d;
                    hit = new SkinSample { A = t.a, B = t.b, C = t.c, U = Mathf.Clamp01(u), V = Mathf.Clamp01(v) };
                }
                return reach > 0f;
            }

            Vector2 ankle = Centre(LooseAnkleHeight);
            float ankleReach = 0f;
            var reaches = new float[LooseCols, LooseRows + 1];
            var hits = new SkinSample[LooseCols, LooseRows + 1];
            var origin = new Vector3[LooseCols, LooseRows + 1];
            var out3 = new Vector3[LooseCols];
            for (int c = 0; c < LooseCols; c++)
            {
                float theta = 2f * Mathf.PI * c / LooseCols;
                out3[c] = fwd * Mathf.Cos(theta) + side * Mathf.Sin(theta);
                if (Ray(up * (m.Floor + LooseAnkleHeight) + side * ankle.x + fwd * ankle.y, out3[c], LooseAnkleHeight, out float r, out _)) ankleReach = Mathf.Max(ankleReach, r);
            }
            for (int c = 0; c < LooseCols; c++)
            {
                float low = Mathf.Lerp(LooseLowBack, LooseLowFront, 0.5f + 0.5f * Vector3.Dot(out3[c], fwd));
                for (int r = 0; r <= LooseRows; r++)
                {
                    float h = Mathf.Lerp(top - LooseUnderBand, low, (float)r / LooseRows);
                    Vector2 at = h > LooseAnkleHeight ? Centre(h) : ankle;
                    origin[c, r] = up * (m.Floor + h) + side * at.x + fwd * at.y;
                    if (!Ray(origin[c, r], out3[c], h, out reaches[c, r], out hits[c, r]))
                    {
                        if (r == 0) return null;
                        reaches[c, r] = reaches[c, r - 1];
                        hits[c, r] = hits[c, r - 1];
                    }
                    if (h < LooseAnkleHeight) reaches[c, r] = Mathf.Min(reaches[c, r], ankleReach + LooseFootReach);
                }
            }

            float Roll(int c, int r)
            {
                float theta = 2f * Mathf.PI * c / LooseCols, d = (float)r / LooseRows, w = sign * 1.7f;
                float turn = LooseRolls * Mathf.Pow(d, LooseRollBunch) + 0.30f * Mathf.Sin(theta + w) + 0.20f * Mathf.Sin(2f * theta + 2.1f + 4f * d) + 0.10f * Mathf.Sin(3f * theta - w + 7f * d);
                return Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * turn)), 0.75f); // round rolls with tight creases between
            }
            int start = samples.Count;
            pm.Grid(LooseCols, LooseRows, true, (c, r) =>
            {
                float theta = 2f * Mathf.PI * c / LooseCols, d = (float)r / LooseRows;
                float slump = Mathf.SmoothStep(0f, 1f, d);
                float tuck = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1f, d)); // the last roll turns in at the hem
                float uneven = 0.75f + 0.25f * Mathf.Sin(3f * theta + 9f * d + sign);
                float off = Mathf.Lerp(LooseGapTop, LooseGapLow, slump) * Mathf.Lerp(0.4f, 1f, tuck)
                    + Mathf.Lerp(LooseRollTop, LooseRollLow, slump) * Mathf.InverseLerp(0f, 0.06f, d) * uneven * Roll(c, r) * tuck;
                return origin[c, r] + out3[c] * (reaches[c, r] + off);
            }, (c, r) => out3[c], false, (c, r) => start + c * (LooseRows + 1) + r);
            for (int c = 0; c < LooseCols; c++)
                for (int r = 0; r <= LooseRows; r++)
                {
                    samples.Add(hits[c, r]);
                    float crease = 1f - Roll(c, r);
                    dark.Add(crease * crease * Mathf.SmoothStep(0f, 1f, (float)r / LooseRows * 1.6f));
                }
        }

        int n = pm.Pos.Count;
        var o3 = new List<Vector4>(n);
        var o4 = new List<Vector3>(n);
        var o5 = new List<Vector4>(n);
        var ow = new BoneWeight[n];
        for (int k = 0; k < n; k++)
        {
            var s = samples[k];
            float wa = 1f - s.U - s.V;
            Vector4 p3 = uv3[s.A] * wa + uv3[s.B] * s.U + uv3[s.C] * s.V;
            p3.x = 3f;
            o3.Add(p3);
            o4.Add(uv4[s.A] * wa + uv4[s.B] * s.U + uv4[s.C] * s.V);
            Vector4 p5 = uv5[s.A] * wa + uv5[s.B] * s.U + uv5[s.C] * s.V;
            p5.w = TrimRingFlag + LooseCreaseDark * dark[k];
            o5.Add(p5);
            float ab = wa + s.U;
            ow[k] = LerpBoneWeight(LerpBoneWeight(weights[s.A], weights[s.B], ab > 1e-5f ? s.U / ab : 0f), weights[s.C], s.V);
        }
        var mesh = new Mesh { name = "LooseSocks" };
        mesh.SetVertices(pm.Pos);
        mesh.SetNormals(pm.Nrm);
        mesh.SetUVs(3, o3);
        mesh.SetUVs(4, o4);
        mesh.SetUVs(5, o5);
        mesh.boneWeights = ow;
        mesh.bindposes = src.bindposes;
        mesh.SetTriangles(pm.Tris, 0, true);
        var dv = new Vector3[count];
        for (int sh = 0; sh < src.blendShapeCount; sh++)
            for (int f = 0; f < src.GetBlendShapeFrameCount(sh); f++)
            {
                src.GetBlendShapeFrameVertices(sh, f, dv, null, null);
                var pd = new Vector3[n];
                bool any = false;
                for (int k = 0; k < n; k++)
                {
                    var s = samples[k];
                    pd[k] = dv[s.A] * (1f - s.U - s.V) + dv[s.B] * s.U + dv[s.C] * s.V;
                    any |= pd[k].sqrMagnitude > StockingBlendDeltaEpsSq;
                }
                if (any) mesh.AddBlendShapeFrame(src.GetBlendShapeName(sh), src.GetBlendShapeFrameWeight(sh, f), pd, null, null);
            }
        mesh.RecalculateBounds();
        return mesh;
    }
}
