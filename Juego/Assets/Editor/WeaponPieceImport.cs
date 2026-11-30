using System;
using System.IO;
using UnityEditor;

/// <summary>
/// Import settings of the weapon parts under Resources/Armas (herramientas/armas_unity.py writes them; WeaponModel.Pieces.cs
/// assembles them): readable meshes without materials; 2K maps, BC7 for the plain metals and the masks with an alpha, BC1 for
/// the busy colour maps, BC5 normal maps, mipmaps.
/// </summary>
sealed class WeaponPieceImport : AssetPostprocessor
{
    const string Root = "Assets/Resources/Armas/";
    const int MaxSize = 2048;
    const int Aniso = 8; // a blade is mostly seen at a slant

    static bool Is(string path) => path.Replace('\\', '/').StartsWith(Root, StringComparison.OrdinalIgnoreCase);

    void OnPreprocessTexture()
    {
        if (!Is(assetPath)) return;
        var t = (TextureImporter)assetImporter;
        string n = Path.GetFileNameWithoutExtension(assetPath);
        bool normal = n.EndsWith("_nor", StringComparison.Ordinal), mask = n.EndsWith("_ms", StringComparison.Ordinal);
        bool metal = n.StartsWith("metal", StringComparison.Ordinal) || n.StartsWith("adorno", StringComparison.Ordinal);
        t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.sRGBTexture = !normal && !mask;
        t.alphaSource = mask ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; // a mask's alpha is smoothness
        t.alphaIsTransparency = false;
        t.mipmapEnabled = true;
        t.anisoLevel = Aniso;
        var platform = t.GetPlatformTextureSettings("Standalone");
        platform.overridden = true;
        platform.maxTextureSize = MaxSize;
        platform.format = normal ? TextureImporterFormat.BC5 : mask || metal ? TextureImporterFormat.BC7 : TextureImporterFormat.DXT1;
        t.SetPlatformTextureSettings(platform);
    }

    void OnPreprocessModel()
    {
        if (!Is(assetPath)) return;
        var m = (ModelImporter)assetImporter;
        m.materialImportMode = ModelImporterMaterialImportMode.None;
        m.importNormals = ModelImporterNormals.Import;
        m.importTangents = ModelImporterTangents.CalculateMikk;
        m.meshCompression = ModelImporterMeshCompression.Off;
        m.importAnimation = m.importBlendShapes = m.importCameras = m.importLights = false;
        m.animationType = ModelImporterAnimationType.None;
        m.isReadable = true; // WeaponModel bends the vertices to each weapon's numbers
    }
}
