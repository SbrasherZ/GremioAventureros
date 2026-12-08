using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Decision 2026-12-08: NPCs walk around furniture by its real shape (MeshCollider), but never around other meshes
// such as the terrain or armour shells.
public class CrowdFurnitureShapeTests
{
    [UnityTest]
    public IEnumerator ARegisteredFurnitureMeshBlocksAStepAndAnUnregisteredMeshDoesNot()
    {
        var walls = CrowdMember.Walls;
        CrowdMember.Walls = null;
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(cube.GetComponent<BoxCollider>());
        var other = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(other.GetComponent<BoxCollider>());
        try
        {
            cube.transform.position = new Vector3(500f, 0.75f, 500f);
            cube.transform.localScale = new Vector3(1f, 1.5f, 1f);
            var furniture = cube.AddComponent<MeshCollider>();
            furniture.sharedMesh = cube.GetComponent<MeshFilter>().sharedMesh;
            CrowdMember.AddFurnitureShape(furniture);

            other.transform.position = new Vector3(520f, 0.75f, 500f);
            other.transform.localScale = new Vector3(1f, 1.5f, 1f);
            other.AddComponent<MeshCollider>().sharedMesh = other.GetComponent<MeshFilter>().sharedMesh;
            yield return null;
            Physics.SyncTransforms();

            var from = new Vector3(498f, 0f, 500f);
            var into = new Vector3(499.6f, 0f, 500f); // onto the face: a capsule wholly inside a mesh touches no triangle
            Assert.AreNotEqual(into, CrowdMember.Slide(from, into, 0.28f), "the furniture mesh stops the step");

            var from2 = new Vector3(518f, 0f, 500f);
            var into2 = new Vector3(519.6f, 0f, 500f);
            Assert.AreEqual(into2, CrowdMember.Slide(from2, into2, 0.28f), "a mesh that is not furniture is no obstacle");
        }
        finally
        {
            CrowdMember.Walls = walls;
            Object.Destroy(cube);
            Object.Destroy(other);
        }
    }
}
