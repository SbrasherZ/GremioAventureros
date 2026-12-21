using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Enforces import settings for third-party cave textures and rock models under Terceros/Cueva.
/// </summary>
sealed class CaveAssetImport : AssetPostprocessor
{
    const string CuevaRoot = "Assets/Resources/Terceros/Cueva/";
    const string CuevaFolder = "Assets/Resources/Terceros/Cueva";
    const uint ImporterVersion = 2;
    const int MaxCaveTextureSize = 1024;
    const int AlbedoCrunchQuality = 65;

    public override uint GetVersion() => ImporterVersion;

    static bool IsCaveAsset(string path) =>
        !string.IsNullOrEmpty(path) &&
        path.Replace('\\', '/').StartsWith(CuevaRoot, StringComparison.OrdinalIgnoreCase);

    void OnPreprocessTexture()
    {
        if (!IsCaveAsset(assetPath)) return;

        var importer = (TextureImporter)assetImporter;
        importer.maxTextureSize = MaxCaveTextureSize;
        importer.textureCompression = TextureImporterCompression.Compressed;

        string name = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
        if (name.Contains("_nor_gl_") || name.EndsWith("_nor_gl", StringComparison.Ordinal))
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.crunchedCompression = false;
        }
        else if (name.Contains("_ao_") ||
                 name.Contains("_rough_") ||
                 name.Contains("_disp_") ||
                 name.Contains("_height_") ||
                 name.Contains("_mask_"))
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.crunchedCompression = false;
        }
        else
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.crunchedCompression = true;
            importer.compressionQuality = AlbedoCrunchQuality;
        }
    }

    void OnPreprocessModel()
    {
        if (!IsCaveAsset(assetPath)) return;

        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.meshCompression = ModelImporterMeshCompression.Medium;
    }

    [MenuItem("Gremio/Reimportar assets de cueva")]
    static void ReimportCaveAssets()
    {
        if (!AssetDatabase.IsValidFolder(CuevaFolder))
        {
            Debug.LogWarning($"No se encontró la carpeta de assets de cueva: {CuevaFolder}");
            return;
        }

        string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { CuevaFolder });
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) continue;
            paths.Add(path);
        }

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in paths)
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        AssetDatabase.Refresh();
        Debug.Log($"Reimportados {paths.Count} assets de cueva en {CuevaFolder}.");
    }
}
