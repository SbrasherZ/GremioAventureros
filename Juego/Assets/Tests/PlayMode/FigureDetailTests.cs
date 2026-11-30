using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Far from the view a figure wears its pieces' far meshes and runs no Cloth (the plaza with 25 Knights cost 74 ms a frame, 2026-11-29).
public class FigureDetailTests : GuildSceneFixture
{
    const float FarVertexShare = 0.45f; // of the full pieces: Mesh LOD 2 keeps about a third

    [TearDown]
    public void BackToTestDetail() => GameSettings.FigureDetailForTest = false;

    static SkinnedMeshRenderer[] Rigid(AdventurerFigure f) => f.Armour.Renderers.Where(r => r && !r.GetComponent<Cloth>()).ToArray();
    static int Vertices(AdventurerFigure f) => Rigid(f).Sum(r => r.sharedMesh.vertexCount);

    [UnityTest]
    public IEnumerator ADistantKnightCostsAFraction([Values(false, true)] bool female)
    {
        var look = new CharacterLook { Name = "Prueba", Female = female };
        look.Set("chest", 100);
        var root = new GameObject("QA knight");
        var figure = AdventurerFigure.CreatePlayer(root.transform, Attire.Knight, look, Color.white, Color.black, Color.blue);
        yield return null;
        var near = Rigid(figure).Select(r => r.sharedMesh).ToArray();
        var weights = Rigid(figure).Select(Weights).ToArray();
        int full = Vertices(figure);

        figure.SetDistant(true);
        yield return new WaitForSeconds(1f); // the cloth fades out
        Assert.Less(Vertices(figure), full * FarVertexShare, "skinned vertices of the distant pieces");
        Assert.IsFalse(figure.Armour.GetComponentsInChildren<Cloth>().Any(c => c.enabled), "no cloth simulates far away");
        Assert.AreEqual(weights, Rigid(figure).Select(Weights).ToArray(), "the body's shape stays on the far meshes");

        figure.SetDistant(false);
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(near, Rigid(figure).Select(r => r.sharedMesh).ToArray(), "the full meshes back");
        Assert.IsTrue(figure.Armour.GetComponentsInChildren<Cloth>().All(c => c.enabled), "the cloth back");
        Object.Destroy(root);
    }

    static float[] Weights(SkinnedMeshRenderer r) => Enumerable.Range(0, r.sharedMesh.blendShapeCount).Select(r.GetBlendShapeWeight).ToArray();

    [UnityTest]
    public IEnumerator ANpcLosesDetailByDistanceOnly()
    {
        GameSettings.FigureDetailForTest = true;
        var npc = Npcs().First();
        var figure = npc.GetComponent<AdventurerFigure>();
        var cam = (GraphicsApplier.GuildCamera ? GraphicsApplier.GuildCamera : Camera.main).transform.position;
        void At(float metres)
        {
            npc.transform.position = cam + Vector3.forward * metres;
            AdventurerNpc.RefreshAllDistances();
        }
        At(AdventurerNpc.DetailMetres + 1f);
        Assert.IsTrue(figure.Distant);
        At(6f);
        Assert.IsFalse(figure.Distant, "full detail at talking distance and well beyond");
        GameSettings.FigureDetailForTest = false;
        At(AdventurerNpc.DetailMetres + 1f);
        Assert.IsFalse(figure.Distant, "galleries photograph full figures");
        yield return null;
    }
}
