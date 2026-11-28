using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The sound set under Resources/Sonido (GameAudio, Terceros/LEEME.md): music streams from disk, ambience stays
/// compressed in memory, and the short effects are decompressed and forced to mono so they can be placed in the world.
/// </summary>
sealed class SoundImport : AssetPostprocessor
{
    public override uint GetVersion() => 1;

    void OnPreprocessAudio()
    {
        string path = assetPath.Replace('\\', '/');
        if (!path.StartsWith("Assets/Resources/Sonido/", StringComparison.OrdinalIgnoreCase)) return;
        bool music = path.Contains("/musica/"), bed = music || path.Contains("/ambiente/");
        var importer = (AudioImporter)assetImporter;
        importer.forceToMono = !bed;
        importer.loadInBackground = bed;
        var settings = importer.defaultSampleSettings;
        settings.loadType = music ? AudioClipLoadType.Streaming : bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.6f;
        importer.defaultSampleSettings = settings;
    }
}
