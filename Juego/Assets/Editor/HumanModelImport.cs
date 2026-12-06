using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Enforces Humanoid rig and embedded material import settings for character base FBX models under Resources/Personajes
/// (hair models: Generic, see below).
/// </summary>
sealed class HumanModelImport : AssetPostprocessor
{
    const string PersonajesRoot = "Assets/Resources/Personajes/";

    static bool IsHumanModel(string path) =>
        !string.IsNullOrEmpty(path) &&
        path.Replace('\\', '/').StartsWith(PersonajesRoot, StringComparison.OrdinalIgnoreCase) &&
        path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);

    public override uint GetVersion() => 7; // bump when the settings below change, so the models reimport

    /// <summary>
    /// Drops the saved bone mapping and T-pose so the importer rebuilds them from the FBX as it is now. The meta keeps
    /// them across re-exports from Blender: a stale T-pose (its Root turned 180° against the FBX's) made the Animator write mirrored
    /// bone positions and turned frames, and every baked clip spun the skinned torso round while the joints stayed put.
    /// </summary>
    public static void ClearAvatarMapping(ModelImporter importer)
    {
        var description = importer.humanDescription;
        description.human = Array.Empty<UnityEngine.HumanBone>();
        description.skeleton = Array.Empty<UnityEngine.SkeletonBone>();
        importer.humanDescription = description;
        importer.autoGenerateAvatarMappingIfUnspecified = true;
    }

    void OnPreprocessModel()
    {
        if (!IsHumanModel(assetPath)) return;

        var importer = (ModelImporter)assetImporter;
        importer.bakeAxisConversion = true; // Blender's Z-up skeleton arrived lying on its back without it
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        string file = System.IO.Path.GetFileName(assetPath);
        if (file.StartsWith("humano_", StringComparison.OrdinalIgnoreCase) || file.Equals("goblin.fbx", StringComparison.OrdinalIgnoreCase))
            ClearAvatarMapping(importer); // the bodies only: the accessories have no human bones to map
        importer.importBlendShapes = true;
        importer.isReadable = true; // HumanBody copies the mesh at runtime to add the painted-clothes zones (UV3)
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

        // Hair (pelo_*.fbx): same axes and skeleton as the bodies, but HumanBody rebinds it to the body's bones, so no avatar.
        if (System.IO.Path.GetFileName(assetPath).StartsWith("pelo_", StringComparison.OrdinalIgnoreCase))
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importBlendShapes = false;
            importer.isReadable = true; // HeavyArmour squashes the hair under the helmet (a mesh copy)
        }
        // Head accessories (adornos/*.fbx): rebound by bone name too; some carry no legs, so a Humanoid avatar fails on them.
        if (assetPath.Replace('\\', '/').StartsWith(PersonajesRoot + "adornos/", StringComparison.OrdinalIgnoreCase))
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        }
        // Beards (barbas/barba_*.fbx): rebound like the hair, but they keep the face keys (HumanBody.SyncBeardShapes).
        if (System.IO.Path.GetFileName(assetPath).StartsWith("barba_", StringComparison.OrdinalIgnoreCase))
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        }
    }

    // The goblin model's maps (Personajes/goblin/, goblin_texturas.py): *_nor are normal maps, the rest colour.
    void OnPreprocessTexture()
    {
        string path = assetPath.Replace('\\', '/');
        if (!path.StartsWith(PersonajesRoot + "goblin/", StringComparison.OrdinalIgnoreCase)) return;
        var importer = (TextureImporter)assetImporter;
        if (System.IO.Path.GetFileNameWithoutExtension(path).EndsWith("_nor", StringComparison.OrdinalIgnoreCase))
            importer.textureType = TextureImporterType.NormalMap;
    }

    void OnPostprocessModel(GameObject model)
    {
        if (!IsHumanModel(assetPath) || !System.IO.Path.GetFileName(assetPath).StartsWith("humano_", StringComparison.OrdinalIgnoreCase)) return;
        foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (smr.sharedMesh != null) FixBustNormals(smr.sharedMesh);
    }

    // Unity's calculated blend shape normals came out 10 to 20 degrees off in a disc round each nipple (nothing wrong far
    // from it): the toon light drew a ragged circle on the bust. The bust and nipple keys get theirs from the real shape;
    // a nipple key is measured on top of the bust key of its size. The face keys keep the calculated ones.
    internal static void FixBustNormals(Mesh mesh)
    {
        int keys = mesh.blendShapeCount, verts = mesh.vertexCount;
        var names = new string[keys];
        var weights = new float[keys];
        var positions = new Vector3[keys][];
        var normals = new Vector3[keys][];
        var tangents = new Vector3[keys][];
        var byName = new Dictionary<string, int>();
        for (int k = 0; k < keys; k++)
        {
            if (mesh.GetBlendShapeFrameCount(k) != 1) return; // the bodies have one frame per key
            names[k] = mesh.GetBlendShapeName(k);
            weights[k] = mesh.GetBlendShapeFrameWeight(k, 0);
            positions[k] = new Vector3[verts];
            normals[k] = new Vector3[verts];
            tangents[k] = new Vector3[verts];
            mesh.GetBlendShapeFrameVertices(k, 0, positions[k], normals[k], tangents[k]);
            byName[names[k]] = k;
        }

        var basePositions = mesh.vertices;
        var group = new int[verts]; // vertices split by UV seams share one normal
        var groups = new Dictionary<Vector3, int>();
        for (int i = 0; i < verts; i++)
        {
            if (!groups.TryGetValue(basePositions[i], out int g)) groups.Add(basePositions[i], g = groups.Count);
            group[i] = g;
        }
        var triangles = mesh.triangles;

        Vector3[] Normals(Vector3[] shape)
        {
            var sum = new Vector3[groups.Count];
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                var face = Vector3.Cross(shape[b] - shape[a], shape[c] - shape[a]) * 1000000f; // mm triangles: .normalized zeroes tiny sums
                sum[group[a]] += face;
                sum[group[b]] += face;
                sum[group[c]] += face;
            }
            var result = new Vector3[verts];
            for (int i = 0; i < verts; i++) result[i] = sum[group[i]].normalized;
            return result;
        }

        Vector3[] Moved(Vector3[] from, Vector3[] delta)
        {
            var result = new Vector3[verts];
            for (int i = 0; i < verts; i++) result[i] = from[i] + delta[i];
            return result;
        }

        bool changed = false;
        for (int k = 0; k < keys; k++)
        {
            bool nipple = names[k].StartsWith("Pezon", StringComparison.Ordinal);
            if (!nipple && !names[k].StartsWith("Bust", StringComparison.Ordinal)) continue;
            var reference = nipple && byName.TryGetValue("Bust" + names[k].Substring("Pezon".Length), out int bust)
                ? Moved(basePositions, positions[bust])
                : basePositions;
            Vector3[] before = Normals(reference), after = Normals(Moved(reference, positions[k]));
            for (int i = 0; i < verts; i++) normals[k][i] = after[i] - before[i];
            changed = true;
        }
        if (!changed) return;

        mesh.ClearBlendShapes();
        for (int k = 0; k < keys; k++) mesh.AddBlendShapeFrame(names[k], weights[k], positions[k], normals[k], tangents[k]);
    }
}
