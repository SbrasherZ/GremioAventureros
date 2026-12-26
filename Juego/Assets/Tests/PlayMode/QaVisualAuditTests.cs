using NUnit.Framework;
using UnityEngine;

public sealed class QaVisualAuditTests
{
    [Test]
    public void WallPropsFaceFrontIntoRoomAndMissionBoardHasVisibleMesh()
    {
        var style = FurnitureStyle.FromSeed(42);
        var torch = Furniture.Create(FurnitureType.Torch, 101, style, mounted: true);
        try
        {
            var b = LocalMeshBounds(torch.transform);
            Assert.LessOrEqual(b.center.z, 0.01f, $"Mounted Torch should protrude into -Z (front of wall), got center.z={b.center.z}");
            Assert.LessOrEqual(b.max.z, 0.02f, $"Mounted Torch back should sit flush on wall (z<=0), got max.z={b.max.z}");
        }
        finally { Object.DestroyImmediate(torch); }

        var board = Furniture.Create(FurnitureType.MissionBoard, 102, style, mounted: true, notices: 6, width: 2.15f);
        try
        {
            var renderers = board.GetComponentsInChildren<MeshRenderer>(true);
            Assert.GreaterOrEqual(renderers.Length, 1, "MissionBoard must have visible mesh renderers.");
            var b = LocalMeshBounds(board.transform);
            Assert.LessOrEqual(b.center.z, 0.01f, $"MissionBoard should protrude into -Z (front of wall), got center.z={b.center.z}");
            Assert.LessOrEqual(b.max.z, 0.05f, $"MissionBoard back should sit flush on wall (z<=0.05), got max.z={b.max.z}");
            Assert.GreaterOrEqual(b.min.y, 0.70f, $"MissionBoard should hang on the wall (min.y>=0.70), got min.y={b.min.y}");
            Assert.GreaterOrEqual(b.max.y, 2.20f, $"MissionBoard should cover contract sheets height (max.y>=2.20), got max.y={b.max.y}");
        }
        finally { Object.DestroyImmediate(board); }
    }

    [Test]
    public void FireFxFlamesUseLocalSimulationSpace()
    {
        var host = new GameObject("FireTestHost");
        try
        {
            var fx = CombatFx.AttachFireFx(host.transform, Vector3.zero, 0.22f, false);
            var flames = fx.transform.Find("Llamas")?.GetComponent<ParticleSystem>();
            var core = fx.transform.Find("Nucleo")?.GetComponent<ParticleSystem>();
            var embers = fx.transform.Find("Brasas")?.GetComponent<ParticleSystem>();
            Assert.NotNull(flames);
            Assert.NotNull(core);
            Assert.NotNull(embers);
            Assert.AreEqual(ParticleSystemSimulationSpace.Local, flames.main.simulationSpace);
            Assert.AreEqual(ParticleSystemSimulationSpace.Local, core.main.simulationSpace);
            Assert.AreEqual(ParticleSystemSimulationSpace.World, embers.main.simulationSpace);
        }
        finally { Object.DestroyImmediate(host); }
    }

    [Test]
    public void CustomShadersCompileWithoutErrors()
    {
        string[] names = { "Gremio/Agua", "Gremio/Suelo", "Gremio/Follaje", "Gremio/AnimeToon" };
        for (int i = 0; i < names.Length; i++)
        {
            var sh = Shader.Find(names[i]);
            Assert.NotNull(sh, $"Shader missing: {names[i]}");
            Assert.IsTrue(sh.isSupported, $"Shader not supported: {names[i]}");
        }
    }

    static Bounds LocalMeshBounds(Transform root)
    {
        var bounds = new Bounds();
        bool init = false;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!mf.sharedMesh) continue;
            var b = mf.sharedMesh.bounds;
            var c = b.center; var e = b.extents;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        var p = root.InverseTransformPoint(mf.transform.TransformPoint(c + new Vector3(sx * e.x, sy * e.y, sz * e.z)));
                        if (!init) { bounds = new Bounds(p, Vector3.zero); init = true; }
                        else bounds.Encapsulate(p);
                    }
        }
        return bounds;
    }
}