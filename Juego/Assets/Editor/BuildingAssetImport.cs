using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Import settings for the packed 2K surface sets under Resources/Terceros/Edificios (Game/PbrSets.cs):
/// *_base colour, *_nor normal map, *_mask data map whose alpha is smoothness.
/// </summary>
sealed class BuildingAssetImport : AssetPostprocessor
{
    const string Root = "Assets/Resources/Terceros/Edificios/";
    const uint ImporterVersion = 2; // bump when the settings below change so the sets reimport
    const int MaxBaseTextureSize = 2048;
    const int MaxDataTextureSize = 1024;
    const int AlbedoCrunchQuality = 65;
    const int AnisoLevel = 8; // floors and roads are seen at grazing angles

    public override uint GetVersion() => ImporterVersion;

    void OnPreprocessTexture()
    {
        if (string.IsNullOrEmpty(assetPath) || !assetPath.Replace('\\', '/').StartsWith(Root, StringComparison.OrdinalIgnoreCase)) return;

        var importer = (TextureImporter)assetImporter;
        string stem = Path.GetFileNameWithoutExtension(assetPath);
        if (stem.EndsWith("_nor", StringComparison.OrdinalIgnoreCase))
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.maxTextureSize = MaxDataTextureSize;
            importer.crunchedCompression = false;
        }
        else if (stem.EndsWith("_base", StringComparison.OrdinalIgnoreCase))
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = MaxBaseTextureSize;
            importer.crunchedCompression = true;
            importer.compressionQuality = AlbedoCrunchQuality;
        }
        else
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false; // the mask's alpha is smoothness, not coverage
            importer.maxTextureSize = MaxDataTextureSize;
            importer.crunchedCompression = false;
        }

        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = AnisoLevel;
        importer.textureCompression = TextureImporterCompression.Compressed;
    }
}
