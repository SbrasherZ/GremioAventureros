using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Lays out UV0 of the printed cloth (ArmourImport MaterialSpec print: true) so a thread print reads upright, at its true size and
/// running on across seams, from the FBX's own islands: no Blender re-export (DECISIONES 2026-12-08, estampados). Each island is
/// scaled to 1 UV = 1 m and turned so "down the body" is -v; then, from the biggest island, each neighbour that shares a seam is
/// fitted onto it (turned at most MaxStitchTurn off upright, else only slid). Measured on the Bruja Rara: seams within ~0.6 cm.
/// </summary>
static class ArmourPrintUv
{
    const float MaxStitchTurn = 25f;       // degrees; past this the turn drifted island to island (vines on the front at 45°)
    const float SeamKey = 10000f;          // seam vertices are the same bind position to 0.1 mm
    const float MinArea = 1e-12f;

    // Lays out UV0 of the vertices used by the submeshes marked in `printed`. `toModel` takes mesh space to the model's,
    // whose +Y is up (bakeAxisConversion). Returns how many islands were stitched onto a neighbour.
    public static int Layout(Mesh mesh, bool[] printed, Matrix4x4 toModel)
    {
        var tris = new List<int>();
        for (int s = 0; s < mesh.subMeshCount && s < printed.Length; s++)
            if (printed[s]) tris.AddRange(mesh.GetTriangles(s));
        if (tris.Count == 0) return 0;
        var uv = new List<Vector2>();
        mesh.GetUVs(0, uv);
        var pos = mesh.vertices;

        // Islands: triangles joined through shared vertex indices (the importer splits vertices at UV seams).
        var parent = new Dictionary<int, int>();
        int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
        foreach (int i in tris) parent[i] = i;
        for (int t = 0; t < tris.Count; t += 3) { int a = Find(tris[t]); parent[Find(tris[t + 1])] = a; parent[Find(tris[t + 2])] = a; }

        // Per island: where height grows in UV (area weighted), 3D area and UV area.
        var grad = new Dictionary<int, Vector2>();
        var area3 = new Dictionary<int, float>();
        var areaUv = new Dictionary<int, float>();
        for (int t = 0; t < tris.Count; t += 3)
        {
            int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
            Vector3 p0 = toModel.MultiplyPoint3x4(pos[i0]), p1 = toModel.MultiplyPoint3x4(pos[i1]), p2 = toModel.MultiplyPoint3x4(pos[i2]);
            Vector2 e1 = uv[i1] - uv[i0], e2 = uv[i2] - uv[i0];
            float det = e1.x * e2.y - e1.y * e2.x;
            if (Mathf.Abs(det) < MinArea) continue;
            float h1 = p1.y - p0.y, h2 = p2.y - p0.y;
            var g = new Vector2((h1 * e2.y - h2 * e1.y) / det, (h2 * e1.x - h1 * e2.x) / det); // d(height)/d(uv)
            float a3 = Vector3.Cross(p1 - p0, p2 - p0).magnitude * 0.5f;
            int k = Find(i0);
            grad[k] = grad.GetValueOrDefault(k) + g * a3;
            area3[k] = area3.GetValueOrDefault(k) + a3;
            areaUv[k] = areaUv.GetValueOrDefault(k) + Mathf.Abs(det) * 0.5f;
        }
        var verts = tris.Distinct().ToList();
        var members = verts.GroupBy(Find).ToDictionary(g => g.Key, g => g.ToList());

        // 1) Each island upright (height grows along +v) and in metres.
        foreach (var kv in members)
        {
            if (!grad.TryGetValue(kv.Key, out var g)) continue;
            float phi = Mathf.Atan2(g.x, g.y), scale = Mathf.Sqrt(area3[kv.Key] / Mathf.Max(areaUv[kv.Key], MinArea));
            float c = Mathf.Cos(phi), s = Mathf.Sin(phi);
            foreach (int i in kv.Value) { var q = uv[i]; uv[i] = new Vector2(q.x * c - q.y * s, q.x * s + q.y * c) * scale; }
        }

        // 2) Seams: vertex pairs of two islands at one bind position.
        var byPos = new Dictionary<Vector3Int, List<int>>();
        foreach (int i in verts)
        {
            var key = Vector3Int.RoundToInt(pos[i] * SeamKey);
            if (!byPos.TryGetValue(key, out var l)) byPos[key] = l = new List<int>();
            l.Add(i);
        }
        var seams = new Dictionary<(int, int), List<(int, int)>>();
        foreach (var l in byPos.Values)
            for (int a = 0; a < l.Count; a++)
                for (int b = 0; b < l.Count; b++)
                {
                    int ia = Find(l[a]), ib = Find(l[b]);
                    if (ia == ib) continue;
                    if (!seams.TryGetValue((ia, ib), out var pl)) seams[(ia, ib)] = pl = new List<(int, int)>();
                    pl.Add((l[a], l[b]));
                }

        // 3) Grow from the biggest island, longest seam first; each new island fitted rigidly onto its placed neighbour.
        var placed = new HashSet<int>();
        var islands = members.Keys.OrderByDescending(k => area3.GetValueOrDefault(k)).ToList();
        int moved = 0;
        foreach (int root in islands)
        {
            if (!placed.Add(root)) continue;
            for (int step = 0; step < islands.Count; step++)
            {
                (int a, int b, List<(int, int)> pl) best = (0, 0, null);
                foreach (var kv in seams)
                    if (placed.Contains(kv.Key.Item1) && !placed.Contains(kv.Key.Item2) && (best.pl == null || kv.Value.Count > best.pl.Count))
                        best = (kv.Key.Item1, kv.Key.Item2, kv.Value);
                if (best.pl == null) break;
                Vector2 ca = Vector2.zero, cb = Vector2.zero;
                foreach (var (va, vb) in best.pl) { ca += uv[va]; cb += uv[vb]; }
                ca /= best.pl.Count; cb /= best.pl.Count;
                float sx = 0f, sy = 0f; // 2D Procrustes: the turn that best lays b's seam onto a's
                foreach (var (va, vb) in best.pl) { Vector2 A = uv[va] - ca, B = uv[vb] - cb; sx += B.x * A.x + B.y * A.y; sy += B.x * A.y - B.y * A.x; }
                float th = Mathf.Abs(sx) + Mathf.Abs(sy) > MinArea ? Mathf.Atan2(sy, sx) : 0f;
                if (Mathf.Abs(th) * Mathf.Rad2Deg > MaxStitchTurn) th = 0f;
                float c = Mathf.Cos(th), s = Mathf.Sin(th);
                foreach (int i in members[best.b]) { var p = uv[i] - cb; uv[i] = new Vector2(p.x * c - p.y * s, p.x * s + p.y * c) + ca; }
                placed.Add(best.b);
                moved++;
            }
        }
        mesh.SetUVs(0, uv);
        return moved;
    }
}
