using System;
using System.Linq;
using UnityEditor;

/// <summary>
/// Quaternius' Universal Animation Library (CC0, Terceros/LEEME.md) under Resources/Animaciones: Humanoid from its own
/// mannequin, only the takes the game plays. Locomotion is looped, its travel left as root motion (the figure moves itself,
/// so the clip walks in place and AnimationClip.averageSpeed says how fast it was captured). The death plays once, its
/// travel baked into the pose: the body falls away from where it stood.
/// </summary>
sealed class UalAnimationImport : AssetPostprocessor
{
    static readonly string[] Takes = { "Walk_Loop", "Walk_Formal_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Death01" };

    static bool IsUal(string path) =>
        path.Replace('\\', '/').StartsWith("Assets/Resources/Animaciones/UAL", StringComparison.OrdinalIgnoreCase)
        && path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);

    public override uint GetVersion() => 2;
    public override int GetPostprocessOrder() => 1; // after AnimationImport, which also takes every FBX under Resources/Animaciones

    void OnPreprocessModel()
    {
        if (!IsUal(assetPath)) return;
        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.autoGenerateAvatarMappingIfUnspecified = true;
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importBlendShapes = false;
    }

    void OnPreprocessAnimation()
    {
        if (!IsUal(assetPath)) return;
        var importer = (ModelImporter)assetImporter;
        importer.clipAnimations = importer.defaultClipAnimations
            .Where(c => Takes.Any(t => c.takeName.EndsWith(t, StringComparison.Ordinal)))
            .Select(c =>
            {
                c.name = "UAL_" + c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
                bool loop = c.name.EndsWith("_Loop", StringComparison.Ordinal);
                c.loopTime = loop;
                c.lockRootRotation = true;      // facing is the game's
                c.keepOriginalOrientation = true;
                c.lockRootHeightY = true;       // the hips' bob stays in the pose
                c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = !loop;   // a loop's travel is root motion: dropped, the game moves the figure
                c.keepOriginalPositionXZ = !loop;
                return c;
            })
            .ToArray();
    }
}
