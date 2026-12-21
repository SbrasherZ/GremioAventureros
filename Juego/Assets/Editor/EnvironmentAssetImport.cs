using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Import settings for the plants of the outdoor errand zones under Resources/Terceros/Entorno/vegetacion
/// (Game/Greenery.cs; made by herramientas/blender/entorno_vegetacion.py): *_hojas and *_cartel are colour atlases cut by
/// their alpha, *_corteza_base colour, *_corteza_nor normal map; the FBX files bring meshes only.
/// </summary>
sealed class EnvironmentAssetImport : AssetPostprocessor
{
    const string Root = "Assets/Resources/Terceros/Entorno/vegetacion/";
    const uint ImporterVersion = 2; // bump when the settings below change so the plants reimport
    const int MaxTextureSize = 1024;
    const int AlbedoCrunchQuality = 65;
    const int AnisoLevel = 4;
    const float AlphaCut = 0.38f;   // GreeneryTuning.LeafCutoff: mip levels keep the share of pixels that pass it

    public override uint GetVersion() => ImporterVersion;

    static bool IsPlant(string path) =>
        !string.IsNullOrEmpty(path) && path.Replace('\\', '/').StartsWith(Root, StringComparison.OrdinalIgnoreCase);

    void OnPreprocessTexture()
    {
        if (!IsPlant(assetPath)) return;

        var importer = (TextureImporter)assetImporter;
        string stem = Path.GetFileNameWithoutExtension(assetPath);
        if (stem.EndsWith("_nor", StringComparison.OrdinalIgnoreCase))
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.crunchedCompression = false;
        }
        else if (stem.EndsWith("_hojas", StringComparison.OrdinalIgnoreCase) || stem.EndsWith("_cartel", StringComparison.OrdinalIgnoreCase))
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false; // the colour is already bled into the transparent part
            importer.mipMapsPreserveCoverage = true; // thin leaves do not vanish in the distance
            importer.alphaTestReferenceValue = AlphaCut;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.crunchedCompression = true;
            importer.compressionQuality = AlbedoCrunchQuality;
        }
        else
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.crunchedCompression = true;
            importer.compressionQuality = AlbedoCrunchQuality;
        }

        importer.maxTextureSize = MaxTextureSize;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = AnisoLevel;
        importer.textureCompression = TextureImporterCompression.Compressed;
    }

    void OnPreprocessModel()
    {
        if (!IsPlant(assetPath)) return;

        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.None; // the plant shader builds its tangent frame per pixel
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.importAnimation = false;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.isReadable = false;
        importer.globalScale = 1f;
        importer.useFileScale = true;
    }
}
