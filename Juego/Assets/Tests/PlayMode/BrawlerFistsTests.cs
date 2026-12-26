using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;

// The Brawler's weapons are imported models: equipping them must leave the asset alone and show them on both hands.
public class BrawlerFistsTests
{
    [Test]
    public void EveryImportedPairIsWornOnBothHandsWithItsOwnMesh()
    {
        var root = new GameObject("Puños").transform;
        try
        {
            for (int seed = 0; seed < 12; seed++)
            {
                var who = new Adventurer("Ana " + seed) { MainHand = WeaponGenerator.Generate(WeaponFamily.Gauntlets, seed) };
                var figure = AdventurerFigure.Create(root, who); // an attempt to destroy the asset logs an error and fails the test
                var worn = figure.GetComponentsInChildren<MeshFilter>()
                    .Where(f => f.GetComponentsInParent<Transform>().Any(t => t.name is "LuchadorIzq" or "LuchadorDer")).ToArray();
                Assert.Greater(worn.Length, 1, $"seed {seed}: both fists");
                foreach (var f in worn)
                {
                    Assert.IsTrue(f.sharedMesh && f.sharedMesh.vertexCount > 0, $"seed {seed}: empty fist");
                    Assert.AreEqual(f.sharedMesh.subMeshCount, f.GetComponent<MeshRenderer>().sharedMaterials.Length, $"seed {seed}: lost materials");
                }
                Object.DestroyImmediate(figure.gameObject);
            }
        }
        finally { Object.DestroyImmediate(root.gameObject); }
    }
}
