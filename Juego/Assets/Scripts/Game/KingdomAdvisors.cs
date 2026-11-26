using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Single per-kingdom table of royal advisors for the Boss tutorial.
// For now every kingdom shares Consejera Elisa so the other four advisors can be swapped in here later.
public static class KingdomAdvisors
{
    const int MatureShare = 80;          // creator maturity bar, 0..100
    const int LipstickCherryRed = 4;     // index in HumanBody.LipstickPalette
    const int LipstickStrength = 85;
    const int EyeshadowBurgundy = 8;     // index in HumanBody.EyeshadowPalette
    const int EyelinerJetBlack = 1;      // index in HumanBody.EyelinerPalette
    const int Blush = 24;
    const int MarkByLeftOfMouth = 4;     // creator beauty mark option

    public sealed class AdvisorProfile
    {
        public string Name;
        public string RoleTitle;
        public bool Female;
        public string HairStyle;
        public Color Skin;
        public Color Hair;
        public Color Eyes;
        public string FaceMoodId;
        public bool HasGlasses;
        public Color GlassesFrameColor;
        public Color GlassesLensTint;
        public bool UniformTuckedIn;

        // Builds a tidy, calm, slightly mature VRoid CharacterLook for the advisor.
        public CharacterLook BuildLook()
        {
            var look = new CharacterLook { Name = Name, Female = Female };
            look.Set("height", 54);
            look.Set("weight", 46);
            look.Set("head_size", 48);
            look.Set("neck_length", 52);
            look.Set("shoulders", 48);
            look.Set("chest", 18);
            look.Set("waist", 44);
            look.Set("hips", 48);
            look.Set("face_round", 22);
            look.Set("face_long", 54);
            look.Set("jaw_width", 38);
            look.Set("chin_shape", 42);
            look.Set("eyelid", 56);
            look.Set("eye_size", 40);
            look.Set("eye_tilt", 54);
            look.Set("brow_height", 46);
            look.Set("mouth_width", 46);
            look.Set("hair_bangs", 46);
            look.Set("hair_sides", 50);
            look.Set("hair_back", 56);
            look.Set("hair_locks", 48);
            look.Set(HumanBody.HairShineLookId, 38);
            look.Set(HumanBody.FrecklesLookId, 0);
            look.Set(FaceMoods.LookId, FaceMoods.IndexOf(FaceMoodId));
            // Grown-up office make-up (author: more made up, more mature).
            CreatorPresets.MoveMaturity(look, MatureShare, Female);
            look.Set(HumanBody.LipstickColorLookId, LipstickCherryRed);
            look.Set("mouth_width", 60);
            look.Set("lips_full", 72);
            look.Set(HumanBody.LipstickStrengthLookId, LipstickStrength);
            look.Set(HumanBody.EyeshadowColorLookId, EyeshadowBurgundy);
            look.Set(HumanBody.EyelinerColorLookId, EyelinerJetBlack);
            look.Set(HumanBody.BlushLookId, Blush);
            look.Set(HumanBody.BeautyMarkLookId, MarkByLeftOfMouth);
            return look;
        }

        // Most formal fitted 3D garment currently in the project (white collared shirt, dark navy vest, neck bow and pleated skirt)
        // until dedicated office clothes are modelled.
        public string[] OutfitPieces() => AdventurerFigure.SchoolUniform(Female, UniformTuckedIn);
    }

    // Shared serious secretary-style advisor used for all kingdoms until kingdom-specific advisors are authored.
    public static readonly AdvisorProfile Elisa = new AdvisorProfile
    {
        Name = "Consejera Elisa",
        RoleTitle = "Consejera de la Corona",
        Female = true,
        HairStyle = "lacio_largo",
        Skin = new Color(0.95f, 0.85f, 0.77f, 1f),
        Hair = new Color(0.08f, 0.08f, 0.10f, 1f),
        Eyes = new Color(0.24f, 0.28f, 0.34f, 1f),
        FaceMoodId = "serious",
        HasGlasses = true,
        GlassesFrameColor = GlassesAccessory.DefaultFrameColor,
        GlassesLensTint = GlassesAccessory.DefaultLensTint,
        UniformTuckedIn = true,
    };

    // One entry per KingdomId; replace individual rows when the other four advisors are designed.
    static readonly Dictionary<KingdomId, AdvisorProfile> ByKingdom = new Dictionary<KingdomId, AdvisorProfile>
    {
        [KingdomId.None] = Elisa,
        [KingdomId.Corvenna] = Elisa,
        [KingdomId.Marhold] = Elisa,
        [KingdomId.Ondar] = Elisa,
        [KingdomId.Selvarda] = Elisa,
        [KingdomId.Ascuria] = Elisa,
    };

    public static AdvisorProfile For(KingdomId kingdom) =>
        ByKingdom.TryGetValue(kingdom, out var profile) ? profile : Elisa;
}
