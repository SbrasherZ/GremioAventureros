using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AdventurersGuild.Core.Tests
{
    // Furniture generation (Game layer) and the placement rule, without entering Play mode.
    public class FurnitureTests
    {
        // Every vertex of every part and its material, so any change in the generated piece shows.
        static string Fingerprint(GameObject piece) => string.Join("|", piece.GetComponentsInChildren<MeshFilter>().Select(f =>
            $"{f.sharedMesh.vertexCount}:{f.sharedMesh.vertices.Sum(v => (double)v.x * 1.3 + v.y * 2.1 + v.z * 3.7):F5}:{f.GetComponent<MeshRenderer>().sharedMaterial.color}"));

        static Bounds BoundsOf(GameObject piece)
        {
            var renderers = piece.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        [Test]
        public void EveryTypeIsTheSameFromTheSameSeedVariesWithTheSeedAndStandsOnTheFloor()
        {
            var style = FurnitureStyle.FromSeed(3);
            foreach (FurnitureType type in Enum.GetValues(typeof(FurnitureType)))
            {
                var a = Furniture.Create(type, 11, style);
                var b = Furniture.Create(type, 11, style);
                var c = Furniture.Create(type, 12, style);
                var other = Furniture.Create(type, 11, FurnitureStyle.FromSeed(4));
                try
                {
                    Assert.AreEqual(Fingerprint(a), Fingerprint(b), $"{type}: same seed, same piece");
                    Assert.AreNotEqual(Fingerprint(a), Fingerprint(c), $"{type}: another seed, another variant");
                    Assert.AreNotEqual(Fingerprint(a), Fingerprint(other), $"{type}: another guild style, other materials");
                    var bounds = BoundsOf(a);
                    if (type == FurnitureType.Chandelier) Assert.Greater(bounds.min.y, 2f, "a chandelier hangs above heads");
                    else Assert.AreEqual(0, bounds.min.y, 0.011f, $"{type} must stand on the floor, neither floating nor buried");
                    Assert.Less(Mathf.Max(bounds.size.x, bounds.size.z), 6.2f, $"{type} too big for the hall");
                    Assert.Less(a.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3), 20000, $"{type} too heavy");
                }
                finally
                {
                    foreach (var piece in new[] { a, b, c, other }) Object.DestroyImmediate(piece);
                }
            }
        }

        [Test]
        public void TheDisplayStandTopIsAtOneMetreForEverySeed()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var stand = Furniture.Create(FurnitureType.Pedestal, seed, FurnitureStyle.FromSeed(seed));
                Assert.AreEqual(1f, BoundsOf(stand).max.y, 0.006f, $"seed {seed}: the weapon floats 0.6 m over a 1 m top");
                Object.DestroyImmediate(stand);
            }
        }

        [Test]
        public void PlacementRefusesWallsPathsAndOtherPiecesButPiecesMayTouch()
        {
            var free = Rect.MinMaxRect(-6, -4, -4, -2);
            Assert.IsTrue(GuildHall.Fits(free, new Rect[0]));
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(8.5f, 0, 10.2f, 1), new Rect[0]), "through the east wall");
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(-0.5f, -9.5f, 0.5f, -8.5f), new Rect[0]), "in the doorway");
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(1.5f, -4.5f, 2.5f, -3.5f), new Rect[0]), "on the summoning circle");
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(2f, 5f, 3f, 6f), new Rect[0]), "where the queue forms at the counter");
            Assert.IsFalse(GuildHall.Fits(Rect.MinMaxRect(-6.5f, 4.5f, -5.5f, 5.5f), new Rect[0]), "in front of the display stand");
            Assert.IsFalse(GuildHall.Fits(free, new[] { Rect.MinMaxRect(-4.5f, -3, -3, -1) }), "overlapping another piece");
            Assert.IsTrue(GuildHall.Fits(free, new[] { Rect.MinMaxRect(-4, -4, -3, -2) }), "side by side is fine");
        }

        [Test]
        public void FootprintTurnsWithThePiece()
        {
            var bench = Furniture.Create(FurnitureType.Bench, 5, FurnitureStyle.FromSeed(1));
            bench.transform.position = new Vector3(3, 0, -2);
            var along = Furniture.Footprint(bench);
            bench.transform.rotation = Quaternion.Euler(0, 90, 0);
            var across = Furniture.Footprint(bench);
            Object.DestroyImmediate(bench);
            Assert.Greater(along.width, along.height, "a bench is long along x");
            Assert.AreEqual(along.width, across.height, 0.01f);
            Assert.AreEqual(along.height, across.width, 0.01f);
            Assert.AreEqual(3, along.center.x, 0.3f);
            Assert.AreEqual(-2, along.center.y, 0.3f);
        }
    }
}
