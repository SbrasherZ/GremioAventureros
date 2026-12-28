using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Configures Humanoid rig, its own Avatar, and root-locked clip settings for FBX animations under Resources/Animaciones.
/// </summary>
sealed class AnimationImport : AssetPostprocessor
{
    const string AnimacionesRoot = "Assets/Resources/Animaciones/";
    const uint ImporterVersion = 10;
    const float GetUpTurn = -172f; // degrees about the vertical
    static readonly string[] LocomotionLoopSuffixes = { "_Walk", "_WalkFem", "_Run", "_RunArms_Bow", "_RunArms_Heavy" };

    static string NormalizePath(string path) =>
        string.IsNullOrEmpty(path) ? string.Empty : path.Replace('\\', '/');

    static bool IsAnimationModel(string path)
    {
        string normalized = NormalizePath(path);
        return normalized.StartsWith(AnimacionesRoot, StringComparison.OrdinalIgnoreCase) &&
               normalized.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsLoopTake(string takeName, string clipName)
    {
        string raw = !string.IsNullOrEmpty(takeName) ? takeName : clipName;
        if (string.IsNullOrEmpty(raw)) return false;

        int bar = raw.LastIndexOf('|');
        string take = bar >= 0 ? raw.Substring(bar + 1) : raw;
        if (take.EndsWith("SitIdle", StringComparison.OrdinalIgnoreCase)) return true; // the take arrives as AN_humano_<m|f>_SitIdle
        foreach (string suffix in LocomotionLoopSuffixes)
            if (take.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return true;
        if (take.IndexOf("_Run_", StringComparison.OrdinalIgnoreCase) >= 0) return true; // class styles: _Run_<Style>, not _RunArms_

        return take.IndexOf("Idle_", StringComparison.OrdinalIgnoreCase) >= 0 &&
               !take.EndsWith("_In", StringComparison.OrdinalIgnoreCase) &&
               !take.EndsWith("_Out", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsDashTake(string takeName, string clipName)
    {
        string raw = !string.IsNullOrEmpty(takeName) ? takeName : clipName;
        return !string.IsNullOrEmpty(raw) && raw.IndexOf("_Dash", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // Mixamo walks that travel (back, strafes): looped, their travel goes to root motion like a dash's.
    static bool IsMixamoStep(string file) =>
        file.StartsWith("MX_Walk", StringComparison.Ordinal) || file.StartsWith("MX_Strafe", StringComparison.Ordinal);

    public override uint GetVersion() => ImporterVersion;

    void OnPreprocessModel()
    {
        if (!IsAnimationModel(assetPath)) return;

        var importer = (ModelImporter)assetImporter;
        importer.bakeAxisConversion = true;
        importer.animationType = ModelImporterAnimationType.Human;
        // Own avatar from the clip's skeleton (the same VRoid rig and rest pose as the bodies): copying the body's avatar
        // failed whenever the body reimported in the same pass, and Humanoid retargets through muscle space anyway.
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        HumanModelImport.ClearAvatarMapping(importer); // the re-exported take's skeleton, not the meta's old one
        importer.importAnimation = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
    }

    void OnPreprocessAnimation()
    {
        if (!IsAnimationModel(assetPath)) return;

        var importer = (ModelImporter)assetImporter;
        var clips = importer.defaultClipAnimations;
        if (clips == null || clips.Length == 0) return;

        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool step = IsMixamoStep(file);
        for (int i = 0; i < clips.Length; i++)
        {
            var clip = clips[i];
            bool dash = step || IsDashTake(clip.takeName, clip.name);
            clip.loopTime = step || (!dash && IsLoopTake(clip.takeName, clip.name));
            // Hand-keyed fighting stances open on the T-pose their avatar is built on and a lead-in frame: not part of the take.
            if (file.Contains("_Combate_") && !file.EndsWith("_Caster", StringComparison.Ordinal)) clip.firstFrame += 2;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            // Dashes: the hips' XZ travel goes to root motion (centre of mass, the file's root stays still), so with
            // applyRootMotion off the body stays on the root, which the game moves.
            clip.lockRootPositionXZ = !dash;
            clip.keepOriginalOrientation = !step; // Mixamo takes face off the axis: the root follows the body's average heading
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = !dash;
            // Mixamo names every take "mixamo.com": the file's name tells them apart.
            if (file.StartsWith("MX_", StringComparison.Ordinal)) clip.name = file;
            // Turned so it starts lying the way the death take ends (head away from where the figure faced).
            if (file == "MX_GetUpBack") clip.rotationOffset = GetUpTurn;
        }
        importer.clipAnimations = clips;
    }
}
