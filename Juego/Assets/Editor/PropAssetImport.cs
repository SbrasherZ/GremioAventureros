using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Enforces import settings for the scanned props under Resources/Terceros/Props (see ScannedProps): 2K textures, the
/// normal map as a normal map, the metal/smoothness mask linear, the diffuse sRGB; models without imported materials,
/// with imported normals and Mikktspace tangents.
/// </summary>
sealed class PropAssetImport : AssetPostprocessor
{
    const string PropsRoot = "Assets/Resources/Terceros/Props/";
    const string PropsFolder = "Assets/Resources/Terceros/Props";
    const uint ImporterVersion = 2;
    const int MaxPropTextureSize = 1024;
    const int AlbedoCrunchQuality = 65;

    public override uint GetVersion() => ImporterVersion;

    static bool IsPropAsset(string path) =>
        !string.IsNullOrEmpty(path) &&
        path.Replace('\\', '/').StartsWith(PropsRoot, StringComparison.OrdinalIgnoreCase);

    void OnPreprocessTexture()
    {
        if (!IsPropAsset(assetPath)) return;

        var importer = (TextureImporter)assetImporter;
        importer.maxTextureSize = MaxPropTextureSize;
        importer.textureCompression = TextureImporterCompression.Compressed;

        string name = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
        if (name.Contains("_nor_gl_") || name.EndsWith("_nor_gl", StringComparison.Ordinal))
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.crunchedCompression = false;
        }
        else if (name.EndsWith("_mask", StringComparison.Ordinal) || name.Contains("_mask_"))
        {
            // RGB: R = metal; alpha = smoothness (URP Lit "Metallic Alpha"): data, never colour.
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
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
        if (!IsPropAsset(assetPath)) return;

        var importer = (ModelImporter)assetImporter;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.isReadable = true; // ScannedProps measures the real vertices to rest a prop on the ground exactly
    }

    [MenuItem("Gremio/Reimportar assets de props")]
    static void ReimportPropAssets()
    {
        if (!AssetDatabase.IsValidFolder(PropsFolder))
        {
            Debug.LogWarning($"No se encontró la carpeta de props escaneados: {PropsFolder}");
            return;
        }

        string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { PropsFolder });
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
        Debug.Log($"Reimportados {paths.Count} assets de props en {PropsFolder}.");
    }
}
