using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Adds to each armour and clothing model its far mesh (HeavyArmour.SetFar): one level of Unity's Mesh LOD kept as a mesh of
/// its own with only the vertices it uses, because skinning and blend shapes cost by vertex and Mesh LOD alone keeps them all.
/// Apart from ArmourImport so that its version does not reimport textures.
/// </summary>
sealed class ArmourFarImport : AssetPostprocessor
{
    const string ArmadurasRoot = "Assets/Resources/Armaduras/";
    const int MinVertices = 2000; // smaller pieces stay as they are
    const uint ImporterVersion = 8;
    const int Lod = 2; // about 1/4 of the triangles and 1/3 of the vertices; at 3 the toes, trousers and chest showed through
    const int ShirtLod = 1; // a man's bent shoulder came out of his long-sleeved shirt at 2
    const string ShirtPiece = "camisa";
    const string HoodPiece = "cuero_capucha"; // a cape over a loose sleeve
    const float HoodInflateMetres = 0.008f;
    const string LeatherPiece = "cuero_", BrawlerPiece = "luchador_", WarriorPiece = "guerrero_", MailManPiece = "malla_", MagePiece = "maga_comun_", WitchPiece = "bruja_", ArcherPiece = "arquera_", ArcherManPiece = "arquero_"; // close on the skin, and already few triangles near: skin showed through the boots
    // Outwards, so that the coarser surface still covers what is under it: skin, then cloth, then plate (1 px is 11 mm at 12 m).
    const float ClothInflateMetres = 0.002f, PlateInflateMetres = 0.004f;
    const string PlateMaterial = "acero", KnightMaterial = "placas_acero", KnightPiece = "placas_"; // thin plates one over another: at 2 the cloth under came through them
    // The triangles are chosen on the fullest body: chosen at rest, a big bust came out through a chest that was flat there.
    static readonly string[] FullShapes = { "Bust_Max", "Chest_Big", "Weight_Heavy" };
    const int PostprocessOrder = 200; // after ArmourImport, which may change the mesh's normals

    public override uint GetVersion() => ImporterVersion;
    public override int GetPostprocessOrder() => PostprocessOrder;

    void OnPostprocessModel(GameObject model)
    {
        if (!assetPath.Replace('\\', '/').StartsWith(ArmadurasRoot, StringComparison.OrdinalIgnoreCase)) return;
        foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mesh = smr.sharedMesh;
            if (mesh != null && smr.name.StartsWith(KnightPiece, StringComparison.OrdinalIgnoreCase)) OrnamentsLast(smr, mesh);
            if (mesh == null || mesh.vertexCount < MinVertices) continue;
            bool leather = smr.name.StartsWith(LeatherPiece, StringComparison.OrdinalIgnoreCase)
                || smr.name.StartsWith(BrawlerPiece, StringComparison.OrdinalIgnoreCase)
                || smr.name.StartsWith(WarriorPiece, StringComparison.OrdinalIgnoreCase)
                || smr.name.StartsWith(MailManPiece, StringComparison.OrdinalIgnoreCase)
                || smr.name.StartsWith(MagePiece, StringComparison.OrdinalIgnoreCase)
                || smr.name.StartsWith(WitchPiece, StringComparison.OrdinalIgnoreCase)
                || smr.name.StartsWith(ArcherPiece, StringComparison.OrdinalIgnoreCase)
                || smr.name.StartsWith(ArcherManPiece, StringComparison.OrdinalIgnoreCase);
            int level = leather || smr.name.StartsWith(KnightPiece, StringComparison.OrdinalIgnoreCase) || smr.name.StartsWith(ShirtPiece, StringComparison.OrdinalIgnoreCase) ? ShirtLod : Lod;
            var lods = Object.Instantiate(mesh);
            lods.vertices = Shaped(mesh);
            MeshLodUtility.GenerateMeshLods(lods, -1);
            if (lods.lodCount > level)
            {
                var tris = new List<int>[mesh.subMeshCount];
                for (int sub = 0; sub < tris.Length; sub++)
                {
                    bool knight = smr.name.StartsWith(KnightPiece, StringComparison.OrdinalIgnoreCase);
                    tris[sub] = knight && Array.Exists(KnightFine, n => smr.sharedMaterials[sub].name.Contains(n)) ? new List<int>()
                        : new List<int>(lods.GetIndices(sub, knight && smr.sharedMaterials[sub].name.Contains("borde") ? Mathf.Min(KnightEdgeLod, lods.lodCount - 1) : level));
                }
                var far = HeavyArmour.SubMesh(mesh, tris, HeavyArmour.FarSuffix);
                Inflate(far, (smr.name.StartsWith(HoodPiece, StringComparison.OrdinalIgnoreCase) ? HoodInflateMetres : leather || IsPlate(smr) ? PlateInflateMetres : ClothInflateMetres) / smr.transform.lossyScale.x);
                context.AddObjectToAsset(far.name, far);
            }
            Object.DestroyImmediate(lods);
        }
    }

    // Unity's submeshes come in the order of the faces; HeavyArmour.Knight leaves the last ones out by rarity: steel, ornaments, wings.
    static void OrnamentsLast(SkinnedMeshRenderer smr, Mesh mesh)
    {
        var mats = smr.sharedMaterials;
        var order = Enumerable.Range(0, mats.Length).OrderBy(i => mats[i].name.Contains("_ala") ? 2 : mats[i].name.Contains("_adorno") ? 1 : 0).ToArray(); // (a stable sort)
        var tris = Array.ConvertAll(order, i => mesh.GetTriangles(i));
        for (int i = 0; i < order.Length; i++) mesh.SetTriangles(tris[i], i);
        smr.sharedMaterials = Array.ConvertAll(order, i => mats[i]);
    }

    // Not seen from there: engraving, vents and buckles; the rolled edges are many small tubes.
    static readonly string[] KnightFine = { "_adorno", "tinta", "oscuro", "hebilla" };
    const int KnightEdgeLod = 3;

    static bool IsPlate(SkinnedMeshRenderer smr) =>
        Array.Exists(smr.sharedMaterials, m => m != null && (m.name.StartsWith(PlateMaterial, StringComparison.OrdinalIgnoreCase) || m.name.StartsWith(KnightMaterial, StringComparison.OrdinalIgnoreCase)));

    static Vector3[] Shaped(Mesh mesh)
    {
        var verts = mesh.vertices;
        var delta = new Vector3[verts.Length];
        foreach (string shape in FullShapes)
        {
            int index = mesh.GetBlendShapeIndex(shape);
            if (index < 0) continue;
            mesh.GetBlendShapeFrameVertices(index, mesh.GetBlendShapeFrameCount(index) - 1, delta, null, null);
            for (int i = 0; i < verts.Length; i++) verts[i] += delta[i];
        }
        return verts;
    }

    // Along the normal averaged over the vertices in the same place: hard edges and seams stay closed.
    static void Inflate(Mesh mesh, float by)
    {
        var verts = mesh.vertices;
        var normals = mesh.normals;
        var sum = new Dictionary<Vector3, Vector3>(verts.Length);
        for (int i = 0; i < verts.Length; i++)
        {
            sum.TryGetValue(verts[i], out var n);
            sum[verts[i]] = n + normals[i];
        }
        for (int i = 0; i < verts.Length; i++) verts[i] += sum[verts[i]].normalized * by;
        mesh.vertices = verts;
        mesh.RecalculateBounds();
    }
}
