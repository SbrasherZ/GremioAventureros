using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Import settings for the modelled guild building (Resources/GremioNuevo, Game/GuildBuilding.cs): readable meshes, which are
/// merged at run time, and its textures. The 512 px bases of the low graphics level (baja_*) are never halved again by the level's own texture limit.
/// </summary>
sealed class GremioNuevoImport : AssetPostprocessor
{
    const string Root = "Assets/Resources/GremioNuevo/";
    const int BaseSize = 2048, ReliefSize = 1024, LowSize = 512, CrunchQuality = 65, Aniso = 8;

    public override uint GetVersion() => 1;

    bool Mine => !string.IsNullOrEmpty(assetPath) && assetPath.Replace('\\', '/').StartsWith(Root, StringComparison.OrdinalIgnoreCase);

    void OnPreprocessModel()
    {
        if (!Mine) return;
        var importer = (ModelImporter)assetImporter;
        importer.isReadable = true;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; // the names say which look each part takes
        importer.importAnimation = false;
        importer.importCameras = importer.importLights = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.addCollider = false;
        importer.meshCompression = ModelImporterMeshCompression.Off;
    }

    void OnPreprocessTexture()
    {
        if (!Mine) return;
        var importer = (TextureImporter)assetImporter;
        string stem = Path.GetFileNameWithoutExtension(assetPath);
        bool relief = stem.EndsWith("_nor", StringComparison.Ordinal) || stem.Contains("_nor_"), low = stem.StartsWith("baja_", StringComparison.Ordinal);
        importer.textureType = relief ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = !relief;
        importer.maxTextureSize = low ? LowSize : relief ? ReliefSize : BaseSize;
        importer.ignoreMipmapLimit = low;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = Aniso;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.crunchedCompression = !relief && !low;
        importer.compressionQuality = CrunchQuality;
    }
}
