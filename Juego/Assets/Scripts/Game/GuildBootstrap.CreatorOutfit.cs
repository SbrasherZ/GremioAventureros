using System;
using AdventurersGuild.Core;
using UnityEngine;

// Character creator preview outfits (underwear, school uniform, heavy armour) and idle poses (arms down plus every
// standing Expresividad stance). Uses AdventurerFigure so clothes, heeled boots, grounding and idle clips share the
// game's own pipeline while Time.timeScale is 0.
public partial class GuildBootstrap
{
    const float CreatorStillArmSpread = 90f - CreatorArmDropDegrees; // degrees from vertical, matching the T-pose arm drop
    const float CreatorMaxAnimDt = 0.1f;                             // cap unscaled dt on frame hitches
    const float CreatorMinHeightScale = 0.01f;
    const string CreatorStillPoseLabel = "Brazos abajo";

    enum CreatorOutfit { Underwear, Uniform, Armour }

    static readonly string[] CreatorOutfitLabels = { "Ropa interior", "Uniforme", "Armadura" };

    AdventurerFigure creatorFigure;
    CreatorOutfit creatorOutfit = CreatorOutfit.Underwear;
    string creatorPoseStance; // null = Brazos abajo (still pose); otherwise an IdleStances.StancesFor id
    CreatorOutfit creatorBuiltOutfit = CreatorOutfit.Underwear;
    string creatorBuiltTorsoPiece; // tracks BustBar.TorsoPiece for female armour so dragging Busto swaps the plate live
    float creatorHumanBaseUnscaledY;
    float creatorBuiltLegScale = 1f;
    float creatorLegBoneDrop;

    void ResetCreatorOutfitAndPose()
    {
        creatorOutfit = CreatorOutfit.Underwear;
        creatorPoseStance = null;
        creatorBuiltOutfit = CreatorOutfit.Underwear;
        creatorBuiltTorsoPiece = null;
    }

    static readonly string[] CreatorOutfitLabelsEn = { "Underwear", "Uniform", "Armour" };

    string CreatorOutfitLabel() => Loc.IsEnglish ? CreatorOutfitLabelsEn[(int)creatorOutfit] : CreatorOutfitLabels[(int)creatorOutfit];

    string CreatorPoseLabel() =>
        creatorPoseStance == null ? Loc.T("Brazos abajo", "Arms down") : DisplayText.Stance(creatorPoseStance);

    void ValidateCreatorPoseForSex(bool female)
    {
        if (creatorPoseStance == null) return;
        if (Array.IndexOf(IdleStances.StancesFor(female), creatorPoseStance) < 0)
            creatorPoseStance = null;
    }

    void CycleCreatorOutfit()
    {
        creatorOutfit = (CreatorOutfit)(((int)creatorOutfit + 1) % CreatorOutfitLabels.Length);
        if (creatorStage && draftLook != null) SpawnCreatorBody();
    }

    void CycleCreatorPose()
    {
        if (draftLook == null) return;
        var stances = IdleStances.StancesFor(draftLook.Female);
        if (creatorPoseStance == null)
        {
            creatorPoseStance = stances.Length > 0 ? stances[0] : null;
        }
        else
        {
            int idx = Array.IndexOf(stances, creatorPoseStance);
            creatorPoseStance = idx >= 0 && idx + 1 < stances.Length ? stances[idx + 1] : null;
        }

        if (!creatorFigure) return;
        creatorFigure.SetYawNow(creatorYaw);
        if (creatorPoseStance == null)
        {
            creatorFigure.SetStance(IdleStances.Normal);
            creatorFigure.PoseStill(CreatorStillArmSpread);
        }
        else
        {
            creatorFigure.SetStance(creatorPoseStance);
        }
    }

    static bool CreatorArmourPieceFilter(string piece) => !HeavyArmour.IsHelmetPiece(piece); // head, hair and face stay editable

    static float CreatorLegScale(CharacterLook look)
    {
        int slider = Mathf.Clamp(look != null ? look.Get("leg_length", CreatorSliderDefault) : CreatorSliderDefault, CreatorSliderMin, CreatorSliderMax);
        return slider <= CreatorSliderDefault
            ? Mathf.Lerp(HumanBody.MinLimbScale, 1f, slider / (float)CreatorSliderDefault)
            : Mathf.Lerp(1f, HumanBody.MaxLimbScale, (slider - CreatorSliderDefault) / (float)CreatorSliderDefault);
    }

    string DesiredCreatorArmourTorso()
    {
        if (creatorOutfit != CreatorOutfit.Armour || draftLook == null || !draftLook.Female) return null;
        return BustBar.TorsoPiece(draftLook.Get("chest", ChestDefault(true)), draftLook.Get(HumanBody.BindingLookId) == 1);
    }

    bool CreatorNeedsRebuild() =>
        !creatorBody || !creatorFigure
        || creatorBody.Female != draftLook.Female
        || creatorBuiltOutfit != creatorOutfit
        || creatorBuiltTorsoPiece != DesiredCreatorArmourTorso();

    void BuildCreatorFigure()
    {
        if (creatorFigure)
        {
            creatorFigure.gameObject.SetActive(false);
            Destroy(creatorFigure.gameObject);
        }
        creatorFigure = null;
        creatorBody = null;
        if (!creatorStage || draftLook == null) return;

        ValidateCreatorPoseForSex(draftLook.Female);

        var root = new GameObject("CreadorFigura").transform;
        root.SetParent(creatorStage.transform, false);
        root.localPosition = new Vector3(0f, AdventurerFigure.FeetBelowRoot, 0f);

        Color skin = PaletteAt(SkinPalette, draftLook.Get("skin_color"));
        Color hair = PaletteAt(HairPalette, draftLook.Get("hair_color"));
        Color eyes = PaletteAt(EyePalette, draftLook.Get("eye_color"));

        switch (creatorOutfit)
        {
            case CreatorOutfit.Uniform:
                creatorFigure = AdventurerFigure.CreatePlayer(root, Attire.Worker, draftLook, skin, hair, eyes,
                    civil: AdventurerFigure.SchoolUniform(draftLook.Female, tuckedIn: false), bossClothes: false);
                break;

            case CreatorOutfit.Armour:
                HeavyArmour.PieceFilter = CreatorArmourPieceFilter;
                try
                {
                    creatorFigure = AdventurerFigure.CreatePlayer(root, Attire.Knight, draftLook, skin, hair, eyes,
                        civil: null, bossClothes: true);
                }
                finally
                {
                    HeavyArmour.PieceFilter = null;
                }
                break;

            default:
                creatorFigure = AdventurerFigure.CreatePlayer(root, Attire.Worker, draftLook, skin, hair, eyes,
                    civil: null, bossClothes: true);
                creatorFigure.ShowBossCivil(null);
                break;
        }

        creatorBody = creatorFigure.Human;
        // Unity Cloth does not step while Time.timeScale is 0; skinning keeps skirts and sashes aligned while turning or posing.
        creatorFigure.Armour?.SetClothActive(false);
        creatorFigure.SetUnscaledTime(true);
        creatorFigure.Clips?.SetStillDelay(0f);

        creatorBody.SetHair(HumanBody.CreatorHairFor(draftLook.Get("hair_style", CreatorHairStyleDefault)));
        HeadAccessories.FromCreator(draftLook, creatorAccessories);
        creatorBody.SetAccessories(creatorAccessories);

        // Capture the clean standing local Y offset and unscaled leg bone drop before clips or heels tilt the feet.
        float curH = Mathf.Max(CreatorMinHeightScale, creatorBody.transform.localScale.y);
        creatorBuiltLegScale = CreatorLegScale(draftLook);
        creatorHumanBaseUnscaledY = creatorBody.transform.localPosition.y / curH;
        var upperLeg = creatorBody.Bone("RightUpperLeg");
        var foot = creatorBody.Bone("RightFoot");
        creatorLegBoneDrop = upperLeg && foot
            ? Mathf.Max(0f, upperLeg.position.y - foot.position.y) / (curH * creatorBuiltLegScale)
            : 0f;

        creatorBuiltOutfit = creatorOutfit;
        creatorBuiltTorsoPiece = DesiredCreatorArmourTorso();

        creatorFigure.SetYawNow(creatorYaw);
        creatorFigure.PoseStill(CreatorStillArmSpread);
        creatorFigure.SetStance(creatorPoseStance ?? IdleStances.Normal);
    }

    // Runs every frame after creatorBody.Apply(...) so clothes follow live sliders, grounding ignores clip-tilted feet,
    // and the chosen pose steps with unscaled time.
    void StepCreatorFigure()
    {
        if (!creatorFigure || !creatorBody) return;

        // HumanBody.Apply shifts localPosition from current foot world Y, which would include heel tilt or clip knee bend.
        float curH = Mathf.Max(CreatorMinHeightScale, creatorBody.transform.localScale.y);
        float curLegScale = CreatorLegScale(draftLook);
        float unscaledY = creatorHumanBaseUnscaledY + (curLegScale - creatorBuiltLegScale) * creatorLegBoneDrop;
        creatorBody.transform.localPosition = new Vector3(0f, unscaledY * curH, 0f);

        creatorFigure.Armour?.SyncShapes();
        creatorFigure.SetYawNow(creatorYaw);

        if (creatorPoseStance == null)
        {
            creatorFigure.PoseStill(CreatorStillArmSpread);
        }
        else
        {
            creatorFigure.SetStance(creatorPoseStance);
            float dt = Mathf.Min(Time.unscaledDeltaTime, CreatorMaxAnimDt);
            creatorFigure.Tick(dt, null, false);
        }
    }

    void DrawCreatorOutfitPoseRow(float btnH, float gap)
    {
        Color prevColor = GUI.contentColor;
        GUILayout.BeginHorizontal();
        GUI.contentColor = creatorOutfit != CreatorOutfit.Underwear ? UiTheme.AccentColor : prevColor;
        if (UiTheme.FitButton(Loc.IsEnglish ? $"Outfit: {CreatorOutfitLabel()}" : $"Ropa: {CreatorOutfitLabel()}", UiTheme.Button, btnH))
            CycleCreatorOutfit();
        GUILayout.Space(gap);
        GUI.contentColor = creatorPoseStance != null ? UiTheme.AccentColor : prevColor;
        if (UiTheme.FitButton(Loc.IsEnglish ? $"Pose: {CreatorPoseLabel()}" : $"Pose: {CreatorPoseLabel()}", UiTheme.Button, btnH))
            CycleCreatorPose();
        GUI.contentColor = prevColor;
        GUILayout.EndHorizontal();
    }
}
