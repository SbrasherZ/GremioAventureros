using System;
using System.Linq;
using UnityEditor;

/// <summary>
/// Quaternius' Universal Animation Library (CC0, Terceros/LEEME.md) under Resources/Animaciones: Humanoid from its own
/// mannequin, only the takes the game plays. Locomotion is looped, its travel left as root motion (the figure moves itself,
/// so the clip walks in place and AnimationClip.averageSpeed says how fast it was captured). The death plays once, its
/// travel baked into the pose: the body falls away from where it stood. Attacks, reactions and gestures (FigureClips.Act)
/// play once in place: the game moves the figure, so their lunges and dashes are dropped like a loop's travel.
/// </summary>
sealed class UalAnimationImport : AssetPostprocessor
{
    // Sitting on a chair: getting on and off play once, their travel baked into the pose like the death's.
    static readonly string[] Takes =
    {
        "Walk_Loop", "Walk_Formal_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Death01",
        "Sitting_Enter", "Sitting_Idle_Loop", "Sitting_Exit", "Sitting_Talking_Loop",
    };
    // In the first file, then in UAL2_Standard_RM.fbx. Keep in step with FigureClips.ActionMarks.
    static readonly string[] ActionTakes =
    {
        "Sword_Attack", "Punch_Cross", "Punch_Jab", "Hit_Chest", "Hit_Head",
        "Sword_Regular_A", "Sword_Regular_B", "Sword_Regular_C", "Sword_Heavy_Combo", "Sword_Dash", "Melee_Hook", "OverhandThrow",
        "Zombie_Scratch", "Shield_OneShot", "Shield_Dash", "Sword_Block", "Idle_Shield_Break", "Consume",
    };
    static string TakeOf(string takeName) => takeName.Substring(takeName.LastIndexOf('|') + 1);

    static bool IsUal(string path) =>
        path.Replace('\\', '/').StartsWith("Assets/Resources/Animaciones/UAL", StringComparison.OrdinalIgnoreCase)
        && path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);

    public override uint GetVersion() => 4;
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
            .Where(c => Takes.Contains(TakeOf(c.takeName)) || ActionTakes.Contains(TakeOf(c.takeName)))
            .Select(c =>
            {
                c.name = "UAL_" + TakeOf(c.takeName);
                bool loop = c.name.EndsWith("_Loop", StringComparison.Ordinal);
                c.loopTime = loop;
                loop |= ActionTakes.Contains(TakeOf(c.takeName)); // in place: travel is root motion, dropped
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
