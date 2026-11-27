using System;
using UnityEditor;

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

    public override uint GetVersion() => 4; // bump when the settings below change, so the models reimport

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
        if (System.IO.Path.GetFileName(assetPath).StartsWith("humano_", StringComparison.OrdinalIgnoreCase))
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
}
