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
    const uint ImporterVersion = 1; // bump when the settings below change so the sets reimport
    const int MaxTextureSize = 2048;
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
        }
        else
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = stem.EndsWith("_base", StringComparison.OrdinalIgnoreCase);
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false; // the mask's alpha is smoothness, not coverage
        }

        importer.maxTextureSize = MaxTextureSize;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = AnisoLevel;
        importer.textureCompression = TextureImporterCompression.Compressed;
    }
}
