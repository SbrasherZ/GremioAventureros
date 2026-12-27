using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    // A chair's back is behind whoever sits on it: the Blender chairs were modelled the other way round, so at every table and at the
    // Boss's desk the back stood between the sitter and the table.
    public class SeatDirectionTests
    {
        const float BackFrom = 0.95f, ChairBackFrom = 0.70f; // m: only the back stands above them; the Boss's armrests reach higher

        [Test]
        public void EveryChairBackIsBehindItsSitter(
            [Values(FurnitureType.Chair, FurnitureType.VisitorChair, FurnitureType.BossChair, FurnitureType.TableSet)] FurnitureType type,
            [NUnit.Framework.Range(0, 7)] int seed)
        {
            var piece = Furniture.Create(type, seed, FurnitureStyle.FromSeed(7));
            try
            {
                var seats = piece.GetComponentsInChildren<Seat>();
                Assert.IsNotEmpty(seats);
                foreach (var seat in seats)
                {
                    if (seat.Chair && seat.Chair.name == Seat.BenchPiece) continue; // no back
                    var chair = seat.Chair ? seat.Chair : piece.transform;
                    var back = Points(chair).Where(p => p.y > (type == FurnitureType.BossChair ? BackFrom : ChairBackFrom)).ToList();
                    Assert.IsNotEmpty(back, $"{type} {seed}: no back");
                    var middle = back.Aggregate(Vector3.zero, (a, b) => a + b) / back.Count;
                    float front = back.Max(p => Vector3.Dot(p - seat.transform.position, seat.transform.forward));
                    float at = Vector3.Dot(middle - seat.transform.position, seat.transform.forward);
                    TestContext.WriteLine($"{type} {seed}: back at {at:F3} m, its front at {front:F3} m");
                    float gap = GapBehind(chair, seat.transform);
                    TestContext.WriteLine($"{type} {seed}: gap {gap:F3} m");
                    Assert.AreEqual(0f, gap, 0.03f, $"{type} {seed}: metres between the sitter's back and the chair's");
                    Assert.Less(at, 0.02f, $"{type} {seed}: the back stands in front of the sitter");
                    if (type != FurnitureType.TableSet) continue;
                    var inward = piece.transform.position - chair.position;
                    inward.y = 0f;
                    Assert.Greater(Vector3.Dot(seat.transform.forward, inward), 0f, $"{type} {seed}: the sitter faces away from the table");
                }
            }
            finally { Object.DestroyImmediate(piece); }
        }

        // From in front of the seat, at the height of the back, to the chair's back: past the seat's point (+) or short of it (-).
        static float GapBehind(Transform chair, Transform seat)
        {
            const float Ahead = 0.25f;
            foreach (var f in chair.GetComponentsInChildren<MeshFilter>()) f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            Physics.SyncTransforms();
            float nearest = float.MaxValue;
            for (int i = -4; i <= 4; i++) // a back of slats has gaps
                for (float up = 0.25f; up < 0.45f; up += 0.05f)
                    foreach (var hit in Physics.RaycastAll(seat.position + seat.forward * Ahead + seat.right * (i * 0.03f) + Vector3.up * up, -seat.forward, 1f))
                        if (hit.transform.IsChildOf(chair)) nearest = Mathf.Min(nearest, hit.distance);
            return nearest - Ahead;
        }

        static IEnumerable<Vector3> Points(Transform root) =>
            root.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh).SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint));
    }
}
