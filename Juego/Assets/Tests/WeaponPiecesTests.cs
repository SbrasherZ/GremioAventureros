using System.Collections.Generic;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace AdventurersGuild.Core.Tests
{
    // Blades and shields assembled from the Blender parts (WeaponModel.Pieces.cs), over many seeds and every rarity.
    public class WeaponPiecesTests
    {
        const int Seeds = 8;
        const int MaxTriangles = 8500;
        const int MaxMaterials = 8;
        const float MaxGap = 0.001f;        // m between a part and what it is fixed to
        const float LengthTolerance = 0.02f;
        const float OutOfPlace = 0.0005f;   // m a part's imported bounds may differ from Blender's

        static readonly WeaponFamily[] Families = { WeaponFamily.Sword, WeaponFamily.Katana, WeaponFamily.Rapier, WeaponFamily.Dagger, WeaponFamily.Shield };

        [Test]
        public void EveryPartCameInWholeAndTheRightWayRound()
        {
            foreach (var p in WeaponModel.AllParts())
            {
                Assert.IsTrue(p.Mesh, p.name);
                Assert.AreEqual(p.slots.Length, p.Mesh.subMeshCount, p.name);
                Assert.AreEqual(p.triangles, p.Mesh.triangles.Length / 3, 0.05f * p.triangles, p.name); // Unity drops the degenerate ones
                Vector3 min = new Vector3(p.min[0], p.min[1], p.min[2]), max = new Vector3(p.max[0], p.max[1], p.max[2]);
                Assert.Less((p.Mesh.bounds.min - min).magnitude, OutOfPlace, $"{p.name} min {p.Mesh.bounds.min}");
                Assert.Less((p.Mesh.bounds.max - max).magnitude, OutOfPlace, $"{p.name} max {p.Mesh.bounds.max}");
            }
        }

        [Test]
        public void AssembledWeaponsHoldTogether([ValueSource(nameof(Families))] WeaponFamily family)
        {
            for (int r = 0; r < 6; r++)
                for (int seed = 0; seed < Seeds; seed++)
                {
                    var w = WeaponGenerator.Generate(family, 4000 + 131 * seed + r, null, (Rarity)r);
                    string what = $"{family} {(Rarity)r} {w.BlueprintSeed}";
                    var model = WeaponModel.Create(w);
                    var made = model.GetComponent<WeaponMeshLease>().Assembled;
                    var mesh = made.Mesh;
                    var v = mesh.vertices;
                    var n = mesh.normals;
                    for (int i = 0; i < v.Length; i++)
                    {
                        Assert.IsTrue(Finite(v[i]), what);
                        Assert.AreEqual(1f, n[i].magnitude, 0.01f, what);
                    }
                    int triangles = 0;
                    foreach (var f in model.GetComponentsInChildren<MeshFilter>())
                        if (f.name != WeaponModel.ShadowName) triangles += f.sharedMesh.triangles.Length / 3;
                    Assert.LessOrEqual(triangles, MaxTriangles, what);
                    Assert.LessOrEqual(model.GetComponentsInChildren<MeshRenderer>().Length, 3, what);
                    Assert.LessOrEqual(mesh.subMeshCount, MaxMaterials, what);
                    foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
                        foreach (var m in renderer.sharedMaterials)
                            Assert.IsTrue(m && m.GetTexture("_BaseMap"), what);
                    AssertJoined(mesh, made.Ranges, what);
                    if (family == WeaponFamily.Shield)
                    {
                        float bottom = float.MaxValue, top = float.MinValue;
                        for (int i = made.Ranges[2].first; i < made.Ranges[2].first + made.Ranges[2].count; i++)
                        {
                            bottom = Mathf.Min(bottom, v[i].y);
                            top = Mathf.Max(top, v[i].y);
                        }
                        Assert.AreEqual(w.Length, top - bottom, 0.03f, what); // the rim stands a little out of the board
                    }
                    else
                    {
                        Assert.AreEqual(w.Length, Tip(v, made.Ranges[0]), w.Length * LengthTolerance, what);
                        float at = WeaponModel.GripOf(w).Centre.y;
                        Assert.Less(at, made.GripTop, what);
                        Assert.Greater(at, made.GripBottom, what);
                        Assert.IsNotNull(WeaponModel.SheathFor(w, SheathFit.SampleMeshes(model.transform)), what);
                    }

                    // The same weapon again, from its seeds: the same mesh, shared; and the same one when it is made afresh.
                    var again = WeaponModel.Create(WeaponGenerator.Generate(family, 4000 + 131 * seed + r, null, (Rarity)r));
                    Assert.AreSame(made, again.GetComponent<WeaponMeshLease>().Assembled, what);
                    Object.DestroyImmediate(again);
                    Object.DestroyImmediate(model);
                }
            foreach (var fitting in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (fitting && fitting.name == "Funda") Object.DestroyImmediate(fitting.gameObject);
        }

        [Test]
        public void EveryEffectShowsItsColour()
        {
            for (int seed = 0; seed < 60; seed++)
                foreach (var family in Families)
                {
                    var w = WeaponGenerator.Generate(family, 900 + seed, null, (Rarity)(1 + seed % 5));
                    var model = WeaponModel.Create(w);
                    var made = model.GetComponent<WeaponMeshLease>().Assembled;
                    int gems = System.Array.IndexOf(made.Slots, WeaponModel.Slot.Gem);
                    Assert.GreaterOrEqual(gems, 0, $"{family} {w.BlueprintSeed}");
                    var cells = new HashSet<int>();
                    foreach (int i in made.Mesh.GetTriangles(gems)) cells.Add(Mathf.FloorToInt(made.Mesh.uv[i].x * 12));
                    foreach (var (type, _) in w.Effects) Assert.IsTrue(cells.Contains(type), $"{family} {w.BlueprintSeed} {w.Rarity}: effect {type}");
                    Object.DestroyImmediate(model);
                }
        }

        [Test]
        public void AssembledWeaponsCastSingleSubmeshShadow()
        {
            for (int seed = 0; seed < 3; seed++)
                foreach (var family in Families)
                {
                    var w = WeaponGenerator.Generate(family, 500 + seed, null, (Rarity)(seed * 2));
                    string what = $"{family} {w.BlueprintSeed}";
                    var model = WeaponModel.Create(w);

                    var shadowsOnly = new List<MeshRenderer>();
                    MeshRenderer visible = null;
                    int visibleRenderers = 0;
                    foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) shadowsOnly.Add(r);
                        else visibleRenderers++;
                        if (r.name == "Pieza") visible = r;
                    }

                    Assert.AreEqual(1, shadowsOnly.Count, what);
                    var shadow = shadowsOnly[0];
                    Assert.AreEqual(WeaponModel.ShadowName, shadow.name, what);
                    Assert.IsFalse(shadow.receiveShadows, what);
                    Assert.AreEqual(LightProbeUsage.Off, shadow.lightProbeUsage, what);
                    Assert.AreEqual(ReflectionProbeUsage.Off, shadow.reflectionProbeUsage, what);

                    var shadowMesh = shadow.GetComponent<MeshFilter>().sharedMesh;
                    Assert.IsNotNull(shadowMesh, what);
                    Assert.AreEqual(1, shadowMesh.subMeshCount, what);

                    Assert.IsNotNull(visible, what);
                    Assert.AreEqual(ShadowCastingMode.Off, visible.shadowCastingMode, what);
                    var visibleMesh = visible.GetComponent<MeshFilter>().sharedMesh;
                    Assert.AreEqual(visibleMesh.triangles.Length / 3, shadowMesh.triangles.Length / 3, what);

                    WeaponModel.CastNoShadow(model);

                    Assert.AreEqual(visibleRenderers, model.GetComponentsInChildren<Renderer>().Length, what);
                    foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                    {
                        Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, what);
                        if (r.gameObject.activeInHierarchy) Assert.AreNotEqual(WeaponModel.ShadowName, r.name, what);
                    }

                    Object.DestroyImmediate(model);
                }
        }

        static bool Finite(Vector3 p) => !float.IsNaN(p.x + p.y + p.z) && !float.IsInfinity(p.x + p.y + p.z);

        static float Tip(Vector3[] v, (int first, int count) blade)
        {
            float top = 0;
            for (int i = blade.first; i < blade.first + blade.count; i++) top = Mathf.Max(top, v[i].y);
            return top;
        }

        static void AssertJoined(Mesh mesh, List<(int first, int count)> ranges, string what)
        {
            var v = mesh.vertices;
            var t = mesh.triangles;
            for (int r = 0; r < ranges.Count; r++)
            {
                var (first, count) = ranges[r];
                var box = new Bounds(v[first], Vector3.zero);
                for (int i = first; i < first + count; i++) box.Encapsulate(v[i]);
                box.Expand(2 * MaxGap);
                var others = new List<int>();
                var mine = new List<int>();
                for (int i = 0; i < t.Length; i += 3)
                {
                    bool own = t[i] >= first && t[i] < first + count;
                    if (own) { mine.Add(i); continue; }
                    var b = new Bounds(v[t[i]], Vector3.zero);
                    b.Encapsulate(v[t[i + 1]]);
                    b.Encapsulate(v[t[i + 2]]);
                    if (b.Intersects(box)) others.Add(i);
                }
                Assert.IsTrue(Touches(v, t, mine, others), $"{what}: part {r} stands apart");
            }
        }

        static bool Touches(Vector3[] v, int[] t, List<int> mine, List<int> others)
        {
            foreach (int i in others)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                var box = new Bounds(a, Vector3.zero);
                box.Encapsulate(b);
                box.Encapsulate(c);
                box.Expand(2 * MaxGap);
                foreach (int m in mine)
                    for (int e = 0; e < 3; e++)
                    {
                        Vector3 p = v[t[m + e]], q = v[t[m + (e + 1) % 3]];
                        if (box.Contains(p) && (ClosestOn(p, a, b, c) - p).sqrMagnitude <= MaxGap * MaxGap) return true;
                        if (Crosses(p, q, a, b, c)) return true;
                    }
            }
            return false;
        }

        static bool Crosses(Vector3 p, Vector3 q, Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a);
            float dp = Vector3.Dot(p - a, n), dq = Vector3.Dot(q - a, n);
            if (dp * dq > 0 || dp == dq) return false;
            var x = Vector3.Lerp(p, q, dp / (dp - dq));
            return Vector3.Dot(Vector3.Cross(b - a, x - a), n) >= 0 && Vector3.Dot(Vector3.Cross(c - b, x - b), n) >= 0 && Vector3.Dot(Vector3.Cross(a - c, x - c), n) >= 0;
        }

        static Vector3 ClosestOn(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-20f) return a;
            var x = p - n * (Vector3.Dot(p - a, n) / n.sqrMagnitude);
            if (Vector3.Dot(Vector3.Cross(b - a, x - a), n) >= 0 && Vector3.Dot(Vector3.Cross(c - b, x - b), n) >= 0 && Vector3.Dot(Vector3.Cross(a - c, x - c), n) >= 0) return x;
            Vector3 best = OnEdge(p, a, b), second = OnEdge(p, b, c), third = OnEdge(p, c, a);
            if ((second - p).sqrMagnitude < (best - p).sqrMagnitude) best = second;
            return (third - p).sqrMagnitude < (best - p).sqrMagnitude ? third : best;
        }

        static Vector3 OnEdge(Vector3 p, Vector3 a, Vector3 b) => a + (b - a) * Mathf.Clamp01(Vector3.Dot(p - a, b - a) / Mathf.Max(1e-12f, (b - a).sqrMagnitude));
    }
}
