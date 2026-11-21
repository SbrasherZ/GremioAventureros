using System;
using UnityEditor;

/// <summary>
/// Enforces Humanoid rig and embedded material import settings for character base FBX models under Resources/Personajes.
/// </summary>
sealed class HumanModelImport : AssetPostprocessor
{
    const string PersonajesRoot = "Assets/Resources/Personajes/";

    static bool IsHumanModel(string path) =>
        !string.IsNullOrEmpty(path) &&
        path.Replace('\\', '/').StartsWith(PersonajesRoot, StringComparison.OrdinalIgnoreCase) &&
        path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);

    public override uint GetVersion() => 2; // bump when the settings below change, so the models reimport

    void OnPreprocessModel()
    {
        if (!IsHumanModel(assetPath)) return;

        var importer = (ModelImporter)assetImporter;
        importer.bakeAxisConversion = true; // Blender's Z-up skeleton arrived lying on its back without it
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importBlendShapes = true;
        importer.isReadable = true; // HumanBody copies the mesh at runtime to add the painted-clothes zones (UV3)
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
    }
}
