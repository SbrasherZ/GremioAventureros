using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports Resources/Iconos PNGs as uncompressed, mip-less, alpha-preserving UI textures (no compression artefacts on the icons).
/// </summary>
sealed class IconImport : AssetPostprocessor
{
    const string IconosRoot = "Assets/Resources/Iconos/";

    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').StartsWith(IconosRoot, System.StringComparison.Ordinal)) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 256;
    }
}
