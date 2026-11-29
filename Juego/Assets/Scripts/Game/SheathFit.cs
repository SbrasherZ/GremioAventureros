using System.Collections.Generic;
using UnityEngine;

// How far a sheathed weapon stands off the body, measured on real surfaces: the weapon's and the body's triangles are sampled
// to points, both are dropped on a grid across the weapon's own frame, and each cell compares the weapon's nearest point with
// the body's farthest one along the frame's z. Used to rest the weapon on the body (AdventurerFigure.Settle) and by the tests.
public static class SheathFit
{
    public const float Cell = 0.012f;      // m: the grid and the spacing of the samples
    public const float Rest = 0.005f;      // m the nearest point is left off the surface
    public const float MaxGap = 0.015f;    // m: more than this at the nearest point floats (author, 2026-11-28)
    public const float MaxSink = 0.004f;   // m into the surface before it counts as going through

    // Points over the triangles of a mesh, `toFrame` applied, no farther apart than Cell. `keep`: per vertex, or null for all.
    public static void Sample(Vector3[] verts, int[] tris, Matrix4x4 toFrame, List<Vector3> into, bool[] keep = null, Bounds? within = null)
    {
        for (int i = 0; i < tris.Length; i += 3)
        {
            if (keep != null && !(keep[tris[i]] && keep[tris[i + 1]] && keep[tris[i + 2]])) continue;
            Vector3 a = toFrame.MultiplyPoint3x4(verts[tris[i]]), b = toFrame.MultiplyPoint3x4(verts[tris[i + 1]]), c = toFrame.MultiplyPoint3x4(verts[tris[i + 2]]);
            if (within.HasValue && !(within.Value.Contains(a) || within.Value.Contains(b) || within.Value.Contains(c))) continue;
            // From the corner where the longest edge meets the shortest: a long thin triangle (a shaft's side) takes a row of
            // points, not a square of them.
            float ab = (b - a).sqrMagnitude, bc = (c - b).sqrMagnitude, ca = (a - c).sqrMagnitude;
            if (bc >= ab && bc >= ca) (a, b, c) = ab <= ca ? (b, c, a) : (c, b, a);
            else if (ca >= ab) (a, b, c) = bc <= ab ? (c, a, b) : (a, c, b);
            else if (bc < ca) (a, b) = (b, a);
            int nu = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / Cell), 1, 400), nv = Mathf.Clamp(Mathf.CeilToInt((c - a).magnitude / Cell), 1, 400);
            for (int u = 0; u <= nu; u++)
                for (int v = 0; u * nv + v * nu <= nu * nv; v++)
                    into.Add(a + (b - a) * ((float)u / nu) + (c - a) * ((float)v / nv));
        }
    }

    // Every mesh under the root (a weapon and its fitting), in the frame's own space.
    public static List<Vector3> SampleMeshes(Transform frame, System.Func<MeshFilter, bool> skip = null)
    {
        var points = new List<Vector3>();
        foreach (var f in frame.GetComponentsInChildren<MeshFilter>())
            if (f.sharedMesh && (skip == null || !skip(f)))
                Sample(f.sharedMesh.vertices, f.sharedMesh.triangles, ToFrame(f.transform, frame), points);
        return points;
    }

    // From a child's space to the frame's by their own local places, not through the world: through the world the same weapon
    // came out a hair different wherever the frame stood, Sample then started its triangles from other corners (points up to a
    // cell apart) and a weapon being rested changed under the measure. One time in ten that left a wand 2 cm inside the Boss's
    // tunic, by where the idle sway had her (SheathGalleryTests, red in some runs only).
    static Matrix4x4 ToFrame(Transform child, Transform frame)
    {
        var m = Matrix4x4.identity;
        for (var t = child; t && t != frame; t = t.parent) m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * m;
        return m;
    }

    static long Key(Vector3 p) => ((long)Mathf.FloorToInt(p.x / Cell) << 32) ^ (uint)Mathf.FloorToInt(p.y / Cell);

    // Both clouds in the weapon's frame; the body lies toward z * side (+1 or -1). Out: the smallest gap (negative: sunk in) over
    // the whole weapon, and over its upper and lower halves along y with the heights they fall at. False: they never overlap.
    public static bool Gaps(List<Vector3> body, List<Vector3> weapon, float side, out float min, out float top, out float topY, out float bottom, out float bottomY)
    {
        min = top = bottom = float.MaxValue;
        topY = bottomY = 0f;
        var near = new Dictionary<long, float>(); // per cell: how far the weapon comes toward the body
        foreach (var p in weapon)
        {
            long k = Key(p);
            float d = p.z * side;
            if (!near.TryGetValue(k, out float had) || d > had) near[k] = d;
        }
        var reach = new Dictionary<long, float>(); // per cell: how far the body comes toward the weapon
        float lowY = float.MaxValue, highY = float.MinValue;
        foreach (var p in body)
        {
            long k = Key(p);
            if (!near.ContainsKey(k)) continue;
            float d = p.z * side;
            if (!reach.TryGetValue(k, out float had) || d < had) reach[k] = d;
            lowY = Mathf.Min(lowY, p.y);
            highY = Mathf.Max(highY, p.y);
        }
        if (reach.Count == 0) return false;
        float midY = (lowY + highY) * 0.5f;
        foreach (var pair in reach)
        {
            float gap = pair.Value - near[pair.Key];
            float y = ((int)(uint)(pair.Key & 0xffffffff) + 0.5f) * Cell;
            if (gap < min) min = gap;
            if (y >= midY) { if (gap < top) { top = gap; topY = y; } }
            else if (gap < bottom) { bottom = gap; bottomY = y; }
        }
        return true;
    }

    // Vertices that do not follow an arm: a hanging hand beside the hip is not what a weapon rests on.
    static bool[] NotArms(SkinnedMeshRenderer smr)
    {
        var bones = smr.bones;
        var arm = new bool[bones.Length];
        for (int i = 0; i < bones.Length; i++)
            for (var t = bones[i]; t && t != smr.rootBone; t = t.parent)
                if (t.name.Contains("Shoulder") || t.name.Contains("UpperArm")) { arm[i] = true; break; }
        var weights = smr.sharedMesh.boneWeights;
        if (weights.Length != smr.sharedMesh.vertexCount) return null;
        var keep = new bool[weights.Length];
        for (int k = 0; k < weights.Length; k++) keep[k] = !arm[weights[k].boneIndex0];
        return keep;
    }

    // The surface a weapon rests on: every skinned mesh of the person but the hair and the arms, as it stands now (world space).
    public static List<Vector3> Surface(Component person, Bounds around)
    {
        var points = new List<Vector3>();
        var baked = new Mesh();
        foreach (var smr in person.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!smr.enabled || !smr.gameObject.activeInHierarchy || !smr.sharedMesh) continue;
            string n = (smr.name + " " + smr.sharedMesh.name).ToLowerInvariant();
            if (n.Contains("hair") || n.Contains("pelo") || n.Contains("sombra")) continue; // hair hangs over the back and gives way
            if (!smr.bounds.Intersects(around)) continue;
            smr.BakeMesh(baked, true);
            Sample(baked.vertices, baked.triangles, Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one), points, NotArms(smr), around);
        }
        if (Application.isPlaying) Object.Destroy(baked); else Object.DestroyImmediate(baked);
        return points;
    }
}
