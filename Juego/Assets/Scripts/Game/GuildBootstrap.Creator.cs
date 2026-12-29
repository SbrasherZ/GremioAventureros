using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Full-screen character creator opened whenever a new game starts from the main menu or the pause menu.
public partial class GuildBootstrap
{
    const float CreatorMargin = 18f;
    const float CreatorLeftWidth = 240f;
    const float CreatorLeftHeight = 520f;
    const float CreatorRightWidth = 420f;
    const float CreatorBottomHeight = 64f;
    const float CreatorBranchTabHeight = 40f;
    const float CreatorSubButtonHeight = 34f;
    const float CreatorControlButtonHeight = 28f;
    const float CreatorArrowButtonWidth = 34f;
    const float CreatorBottomButtonHeight = 38f;
    const float CreatorNameFieldWidth = 150f, CreatorNameBarHeight = 58f, CreatorRollButtonWidth = 84f;
    const float CreatorSexButtonWidth = 84f;
    const float CreatorActionButtonWidth = 116f;
    const float CreatorCreateButtonWidth = 152f;
    const float CreatorSwatchSize = 26f;
    const float CreatorSwatchBorder = 2f;
    const float CreatorSwatchGap = 4f;
    const float CreatorRowGap = 8f;
    const float CreatorPreviewNoticeWidth = 340f;
    const float CreatorPreviewNoticeHeight = 28f;
    const float CreatorPreviewBottomOffset = 10f;
    const int CreatorMaxNameLength = 20; // name and surname; the alias has AliasGen.MaxLength
    const int CreatorSliderMin = 0;
    const int CreatorSliderMax = 100;
    const int CreatorSliderDefault = 50;
    const int CreatorHairStyleDefault = 1;
    const int CreatorSwatchRowLimit = 6;
    const int CreatorMarkRandomChance = 4; // 1 in 4 chance per mark slot when randomising

    readonly CreatorPresets.MaturityMemory creatorMaturityMemory = new CreatorPresets.MaturityMemory();

    enum CreatorBranch { Body, Face }
    enum CreatorControlKind { Slider, Choice, Color }
    enum CreatorSexFilter { Any, FemaleOnly, MaleOnly }

    struct CreatorControlDef
    {
        public CreatorBranch Branch;
        public string SubBranch;
        public string Id;
        public string Label;
        public string Hint;
        public CreatorControlKind Kind;
        public int DefaultValue;
        public string[] Options;
        public Color[] Colors;
        public bool Free; // Color: the swatches are quick picks and a ColorPicker below takes any colour (ColorCode.FreeValue)
        public CreatorSexFilter Filter;
    }

    static readonly string[] CreatorBranchNames = { "Cuerpo", "Cara" };
    static readonly string[] CreatorBranchNamesEn = { "Body", "Face" };

    static string CreatorBranchLabel(CreatorBranch branch) =>
        Loc.IsEnglish ? CreatorBranchNamesEn[(int)branch] : CreatorBranchNames[(int)branch];

    static string CreatorSubBranchLabel(string sub) => Loc.IsEnglish
        ? sub switch
        {
            "General" => "General",
            "Torso" => "Torso",
            "Brazos" => "Arms",
            "Piernas" => "Legs",
            "Piel" => "Skin",
            "Marcas" => "Scars & Marks",
            "Forma" => "Shape",
            "Ojos" => "Eyes",
            "Cejas" => "Eyebrows",
            "Nariz" => "Nose",
            "Boca" => "Mouth",
            "Orejas" => "Ears",
            "Maquillaje" => "Makeup",
            "Expresión" => "Expression",
            "Peinado" => "Hair",
            "Barba" => "Beard",
            _ => sub,
        }
        : sub;

    static string CreatorControlLabel(CreatorControlDef def) => Loc.IsEnglish
        ? (def.Id == "chest"
            ? (def.Filter == CreatorSexFilter.FemaleOnly ? "Bust" : "Chest")
            : def.Id switch
            {
                "height" => "Height",
                "weight" => "Build",
                "head_size" => "Head size",
                "neck_length" => "Neck length",
                "shoulders" => "Shoulders",
                "waist" => "Waist",
                "belly" => "Belly",
                "arm_length" => "Arm length",
                "arm_thickness" => "Arm thickness",
                "leg_length" => "Leg length",
                "hips" => "Hips",
                "thighs" => "Thighs",
                "glutes" => "Glutes",
                "skin_color" => "Skin tone",
                HumanBody.Mark1ShapeLookId => "Mark 1 · Shape",
                HumanBody.Mark1PlaceLookId => "Mark 1 · Location",
                HumanBody.Mark1SizeLookId => "Mark 1 · Size",
                HumanBody.Mark1RotLookId => "Mark 1 · Angle",
                HumanBody.Mark1ColorLookId => "Mark 1 · Colour",
                HumanBody.Mark1MirrorLookId => "Mark 1 · Mirror",
                HumanBody.Mark2ShapeLookId => "Mark 2 · Shape",
                HumanBody.Mark2PlaceLookId => "Mark 2 · Location",
                HumanBody.Mark2SizeLookId => "Mark 2 · Size",
                HumanBody.Mark2RotLookId => "Mark 2 · Angle",
                HumanBody.Mark2ColorLookId => "Mark 2 · Colour",
                HumanBody.Mark2MirrorLookId => "Mark 2 · Mirror",
                HumanBody.Mark3ShapeLookId => "Mark 3 · Shape",
                HumanBody.Mark3PlaceLookId => "Mark 3 · Location",
                HumanBody.Mark3SizeLookId => "Mark 3 · Size",
                HumanBody.Mark3RotLookId => "Mark 3 · Angle",
                HumanBody.Mark3ColorLookId => "Mark 3 · Colour",
                HumanBody.Mark3MirrorLookId => "Mark 3 · Mirror",
                "face_round" => "Face fullness",
                "face_long" => "Face length",
                "jaw_width" => "Jaw width",
                "jaw_angle" => "Jaw angle",
                "chin_length" => "Chin length",
                "chin_shape" => "Chin shape",
                "cheekbones" => "Cheekbones",
                HumanBody.FrecklesLookId => "Freckles",
                "eye_size" => "Eye size",
                "eyelid" => "Eyelid",
                "eye_length" => "Eye width",
                "eye_height" => "Eye height",
                "eye_tilt" => "Eye tilt",
                "eye_spacing" => "Eye spacing",
                "eye_position" => "Eye position",
                "eye_color" => "Eye colour",
                HumanBody.PupilShapeLookId => "Pupil shape",
                HumanBody.PupilSizeLookId => "Pupil size",
                HumanBody.BrowStyleLookId => "Brow style",
                "brow_height" => "Brow height",
                HumanBody.BrowThicknessLookId => "Brow thickness",
                HumanBody.BrowColorLookId => "Brow colour",
                "nose_length" => "Nose length",
                "nose_width" => "Nose width",
                "nose_height" => "Nose height",
                "lips_full" => "Lip fullness",
                "mouth_width" => "Mouth width",
                "mouth_height" => "Mouth height",
                HumanBody.FangsLookId => "Fangs",
                "ear_size" => "Ear size",
                HumanBody.BlushLookId => "Blush",
                HumanBody.BeautyMarkLookId => "Beauty mark",
                HumanBody.LipstickColorLookId => "Lipstick",
                HumanBody.LipstickStrengthLookId => "Lipstick intensity",
                HumanBody.EyeshadowColorLookId => "Eyeshadow",
                HumanBody.EyelinerColorLookId => "Eyeliner",
                FaceMoods.LookId => "Resting expression",
                "hair_style" => "Hairstyle",
                "hair_color" => "Hair colour",
                "hair_bangs" => "Bangs length",
                "hair_sides" => "Side length",
                "hair_back" => "Back length",
                "hair_locks" => "Lock length",
                "hair_side_lean" => "Longer side",
                "hair_bangs_lean" => "Bangs part",
                HumanBody.HairShineLookId => "Hair shine",
                "hair_accessory" => "Accessory 1",
                "hair_accessory_2" => "Accessory 2",
                "beard_style" => "Beard",
                _ => def.Label,
            })
        : def.Label;

    static string CreatorControlHint(string hint) => Loc.IsEnglish && hint != null
        ? hint switch
        {
            "Delgado — Robusto" => "Slim — Broad",
            "Pequeña — Grande" => "Small — Large",
            "Tono cicatriz" => "Scar tint",
            "Punta — Ancho" => "Pointed — Wide",
            "Sin — Muchas" => "None — Heavy",
            "Abierto — Pesado" => "Wide — Hooded",
            "Redondo — Rasgado" => "Round — Narrow",
            "Caída — Hacia arriba" => "Downturned — Upturned",
            "Baja — Alta" => "Low — High",
            "Finas — Gruesas" => "Thin — Thick",
            "Igual al pelo" => "Matches hair",
            "Sin — Intenso" => "None — Rich",
            "Ninguno" => "None",
            "Suave — Fuerte" => "Subtle — Bold",
            "Por defecto" => "Default",
            "Izquierdo — Derecho" => "Left — Right",
            "Mate — Brillante" => "Matte — Glossy",
            _ => hint,
        }
        : hint;

    static readonly string[] BrowOptionsEn = { "Straight", "Arched", "Thin", "Thick", "Short" };
    static readonly string[] PupilShapeOptionsEn = { "Normal", "Heart", "Star", "Slit", "Rune" };
    static readonly string[] BeautyMarkOptionsEn = { "None", "Under right eye", "Under left eye", "Right of mouth", "Left of mouth", "Chin" };
    static readonly string[] MarkShapeOptionsEn = { "None", "Scar", "Claw", "Stitched scar", "Star", "Heart", "Moon", "Rune", "Tribal band", "Bruise" };
    static readonly string[] MarkPlaceOptionsEn =
    {
        "Right cheek", "Left cheek", "Forehead", "Right eye", "Neck",
        "Right chest", "Left chest", "Back",
        "Right shoulder", "Left shoulder", "Right arm", "Left arm",
        "Right thigh", "Left thigh",
    };
    static readonly string[] MarkMirrorOptionsEn = { "No", "Yes" };
    static readonly string[] HairStyleOptionsEn =
    {
        "Buzzed", "Short", "Messy short", "Medium bob", "Shoulder-length", "Long straight",
        "Long wavy", "Ponytail", "Twin tails", "Bun", "Braid", "Long bangs",
        "Bangs", " Tousled", "Waist-length", "Loose flow", "Half-up tails", "Braided crown"
    };
    static readonly string[] FangOptionsEn = { "None", "Upper", "Lower", "Upper & lower", "Large upper", "Large upper & lower" };
    static readonly string[] BeardStyleOptionsEn = { "Clean-shaven", "Stubble", "Chin & sideburns", "Moustache", "Goatee", "Scruffy", "Viking", "Wizard" };

    static string CreatorOptionLabel(CreatorControlDef def, int index)
    {
        if (!Loc.IsEnglish) return def.Options[index];
        return def.Id switch
        {
            HumanBody.BrowStyleLookId => BrowOptionsEn[index],
            HumanBody.PupilShapeLookId => PupilShapeOptionsEn[index],
            HumanBody.BeautyMarkLookId => BeautyMarkOptionsEn[index],
            HumanBody.Mark1ShapeLookId or HumanBody.Mark2ShapeLookId or HumanBody.Mark3ShapeLookId => MarkShapeOptionsEn[index],
            HumanBody.Mark1PlaceLookId or HumanBody.Mark2PlaceLookId or HumanBody.Mark3PlaceLookId => MarkPlaceOptionsEn[index],
            HumanBody.Mark1MirrorLookId or HumanBody.Mark2MirrorLookId or HumanBody.Mark3MirrorLookId => MarkMirrorOptionsEn[index],
            "hair_style" => HairStyleOptionsEn[index],
            HumanBody.FangsLookId => FangOptionsEn[index],
            "beard_style" => BeardStyleOptionsEn[index],
            "hair_accessory" or "hair_accessory_2" when index == 0 => "None",
            _ => def.Options[index],
        };
    }

    static readonly string[] EyeTypeNamesEn = { "Round", "Soft", "Sharp", "Cat", "Half-lidded" };

    static readonly Color[] SkinPalette =
    {
        new Color(0.98f, 0.90f, 0.84f),
        new Color(0.95f, 0.83f, 0.74f),
        new Color(0.91f, 0.76f, 0.64f),
        new Color(0.85f, 0.68f, 0.54f),
        new Color(0.76f, 0.58f, 0.44f),
        new Color(0.65f, 0.47f, 0.34f),
        new Color(0.52f, 0.36f, 0.25f),
        new Color(0.38f, 0.25f, 0.17f),
    };

    static readonly Color[] EyePalette =
    {
        new Color(0.32f, 0.22f, 0.14f), // dark brown
        new Color(0.52f, 0.38f, 0.22f), // hazel
        new Color(0.24f, 0.48f, 0.78f), // blue
        new Color(0.26f, 0.62f, 0.38f), // green
        new Color(0.46f, 0.52f, 0.58f), // grey
        new Color(0.82f, 0.18f, 0.22f), // red
        new Color(0.58f, 0.28f, 0.82f), // violet
        new Color(0.92f, 0.74f, 0.20f), // gold
        new Color(0.62f, 0.88f, 0.98f), // ice blue
        new Color(0.14f, 0.14f, 0.18f), // obsidian
    };

    static readonly Color[] HairPalette =
    {
        new Color(0.12f, 0.12f, 0.14f), // black
        new Color(0.30f, 0.20f, 0.14f), // dark brown
        new Color(0.50f, 0.34f, 0.22f), // chestnut brown
        new Color(0.88f, 0.76f, 0.42f), // blond
        new Color(0.76f, 0.22f, 0.18f), // red
        new Color(0.94f, 0.94f, 0.96f), // white
        new Color(0.72f, 0.75f, 0.80f), // silver
        new Color(0.24f, 0.46f, 0.86f), // blue
        new Color(0.92f, 0.52f, 0.72f), // pink
        new Color(0.26f, 0.68f, 0.44f), // green
        new Color(0.56f, 0.32f, 0.78f), // purple
        new Color(0.86f, 0.48f, 0.22f), // ginger
    };

    static readonly string[] BrowOptions = { "Rectas", "Arqueadas", "Finas", "Gruesas", "Cortas" };
    static readonly string[] PupilShapeOptions = { "Normal", "Corazón", "Estrella", "Rendija", "Runa" };
    static readonly string[] BeautyMarkOptions =
    {
        "Ninguno", "Bajo el ojo derecho", "Bajo el ojo izquierdo",
        "Junto a la boca derecha", "Junto a la boca izquierda", "Mentón",
    };
    static readonly string[] MarkShapeOptions =
    {
        "Ninguna", "Cicatriz", "Garra", "Cicatriz cosida",
        "Estrella", "Corazón", "Luna", "Runa", "Banda tribal", "Moretón",
    };
    static readonly string[] MarkPlaceOptions =
    {
        "Mejilla derecha", "Mejilla izquierda", "Frente", "Ojo derecho", "Cuello",
        "Pecho derecho", "Pecho izquierdo", "Espalda",
        "Hombro derecho", "Hombro izquierdo", "Brazo derecho", "Brazo izquierdo",
        "Muslo derecho", "Muslo izquierdo",
    };
    static readonly string[] MarkMirrorOptions = { "No", "Sí" };
    static readonly Color CreatorNoneSwatchColor = new Color(0.18f, 0.18f, 0.22f, 1f);
    static readonly string[] HairStyleOptions =
    {
        "Rapado", "Corto", "Corto despeinado", "Media melena", "Melena", "Larga lisa",
        "Larga ondulada", "Coleta", "Dos coletas", "Moño", "Trenza", "Flequillo largo",
        "Flequillo", "Alborotado", "Lisa a la cintura", "Melena suelta", "Suelto con colitas", "Corona trenzada"
    };
    // The old fixed HairAccessoryOptions list never showed anything on the VRoid body, so options now come from HeadAccessories.All.
    static readonly string[] FangOptions = { "Sin colmillos", "Arriba", "Abajo", "Arriba y abajo", "Grandes arriba", "Grandes, arriba y abajo" }; // HumanBody.FangKeys order
    static readonly string[] BeardStyleOptions = { "Sin barba", "Sombra", "Patillas y mentón", "Bigote", "Candado", "Desarreglada", "Vikinga", "Larga de mago" };

    static string[] FaceMoodIds() => Array.ConvertAll(FaceMoods.Moods, m => m.Id);

    static string[] BuildHairAccessoryOptions()
    {
        var all = HeadAccessories.All;
        var options = new string[all.Count + 1];
        options[0] = "Ninguno";
        for (int i = 0; i < all.Count; i++)
            options[i + 1] = all[i].Name;
        return options;
    }

    static CreatorControlDef[] creatorControls;
    // Built lazily so Resources.Load inside HeadAccessories.All is never triggered during static initialization.
    static CreatorControlDef[] CreatorControls => creatorControls ??= BuildCreatorControls();

    // Single definition table for all character creator controls; beard_color has no entry because it follows hair_color.
    static CreatorControlDef[] BuildCreatorControls()
    {
        string[] accessoryOptions = BuildHairAccessoryOptions();
        return new CreatorControlDef[]
        {
        // Cuerpo > General
        SliderDef(CreatorBranch.Body, "General", "height", "Altura"),
        SliderDef(CreatorBranch.Body, "General", "weight", "Peso", hint: "Delgado — Robusto"),
        SliderDef(CreatorBranch.Body, "General", "head_size", "Tamaño de cabeza"),
        SliderDef(CreatorBranch.Body, "General", "neck_length", "Largo del cuello"),

        // Cuerpo > Torso
        SliderDef(CreatorBranch.Body, "Torso", "shoulders", "Hombros"),
        SliderDef(CreatorBranch.Body, "Torso", "chest", "Busto", CreatorSexFilter.FemaleOnly),
        SliderDef(CreatorBranch.Body, "Torso", "chest", "Pecho", CreatorSexFilter.MaleOnly),
        SliderDef(CreatorBranch.Body, "Torso", "waist", "Cintura"),
        SliderDef(CreatorBranch.Body, "Torso", "belly", "Vientre"),

        // Cuerpo > Brazos
        SliderDef(CreatorBranch.Body, "Brazos", "arm_length", "Largo de brazos"),
        SliderDef(CreatorBranch.Body, "Brazos", "arm_thickness", "Grosor de brazos"),

        // Cuerpo > Piernas
        SliderDef(CreatorBranch.Body, "Piernas", "leg_length", "Largo de piernas"),
        SliderDef(CreatorBranch.Body, "Piernas", "hips", "Cadera"),
        SliderDef(CreatorBranch.Body, "Piernas", "thighs", "Muslos"),
        SliderDef(CreatorBranch.Body, "Piernas", "glutes", "Glúteos"),

        // Cuerpo > Piel
        ColorDef(CreatorBranch.Body, "Piel", "skin_color", "Color de piel", SkinPalette, free: true),

        // Cuerpo > Marcas (three independent scar/tattoo slots)
        ChoiceDef(CreatorBranch.Body, "Marcas", HumanBody.Mark1ShapeLookId, "Marca 1 · Forma", MarkShapeOptions),
        ChoiceDef(CreatorBranch.Body, "Marcas", HumanBody.Mark1PlaceLookId, "Marca 1 · Lugar", MarkPlaceOptions),
        SliderDef(CreatorBranch.Body, "Marcas", HumanBody.Mark1SizeLookId, "Marca 1 · Tamaño", hint: "Pequeña — Grande"),
        SliderDef(CreatorBranch.Body, "Marcas", HumanBody.Mark1RotLookId, "Marca 1 · Giro", hint: "-90° — 90°"),
        ColorDef(CreatorBranch.Body, "Marcas", HumanBody.Mark1ColorLookId, "Marca 1 · Color", HumanBody.MarkColorPalette, hint: "Tono cicatriz"),
        ChoiceDef(CreatorBranch.Body, "Marcas", HumanBody.Mark1MirrorLookId, "Marca 1 · Espejo", MarkMirrorOptions),

        ChoiceDef(CreatorBranch.Body, "Marcas", HumanBody.Mark2ShapeLookId, "Marca 2 · Forma", MarkShapeOptions),
        ChoiceDef(CreatorBranch.Body, "Marcas", HumanBody.Mark2PlaceLookId, "Marca 2 · Lugar", MarkPlaceOptions),
        SliderDef(CreatorBranch.Body, "Marcas", HumanBody.Mark2SizeLookId, "Marca 2 · Tamaño", hint: "Pequeña — Grande"),
        SliderDef(CreatorBranch.Body, "Marcas", HumanBody.Mark2RotLookId, "Marca 2 · Giro", hint: "-90° — 90°"),
        ColorDef(CreatorBranch.Body, "Marcas", HumanBody.Mark2ColorLookId, "Marca 2 · Color", HumanBody.MarkColorPalette, hint: "Tono cicatriz"),
        ChoiceDef(CreatorBranch.Body, "Marcas", HumanBody.Mark2MirrorLookId, "Marca 2 · Espejo", MarkMirrorOptions),

        ChoiceDef(CreatorBranch.Body, "Marcas", HumanBody.Mark3ShapeLookId, "Marca 3 · Forma", MarkShapeOptions),
        ChoiceDef(CreatorBranch.Body, "Marcas", HumanBody.Mark3PlaceLookId, "Marca 3 · Lugar", MarkPlaceOptions),
        SliderDef(CreatorBranch.Body, "Marcas", HumanBody.Mark3SizeLookId, "Marca 3 · Tamaño", hint: "Pequeña — Grande"),
        SliderDef(CreatorBranch.Body, "Marcas", HumanBody.Mark3RotLookId, "Marca 3 · Giro", hint: "-90° — 90°"),
        ColorDef(CreatorBranch.Body, "Marcas", HumanBody.Mark3ColorLookId, "Marca 3 · Color", HumanBody.MarkColorPalette, hint: "Tono cicatriz"),
        ChoiceDef(CreatorBranch.Body, "Marcas", HumanBody.Mark3MirrorLookId, "Marca 3 · Espejo", MarkMirrorOptions),

        // Cara > Forma
        SliderDef(CreatorBranch.Face, "Forma", "face_round", "Cara redonda"),
        SliderDef(CreatorBranch.Face, "Forma", "face_long", "Cara larga"),
        SliderDef(CreatorBranch.Face, "Forma", "jaw_width", "Ancho de mandíbula"),
        SliderDef(CreatorBranch.Face, "Forma", "jaw_angle", "Ángulo de mandíbula"),
        SliderDef(CreatorBranch.Face, "Forma", "chin_length", "Largo del mentón"),
        SliderDef(CreatorBranch.Face, "Forma", "chin_shape", "Forma del mentón", hint: "Punta — Ancho"),
        SliderDef(CreatorBranch.Face, "Forma", "cheekbones", "Pómulos"),
        SliderDef(CreatorBranch.Face, "Forma", HumanBody.FrecklesLookId, "Pecas", hint: "Sin — Muchas", defaultValue: 0),

        // Cara > Ojos
        SliderDef(CreatorBranch.Face, "Ojos", "eye_size", "Tamaño de ojos"),
        SliderDef(CreatorBranch.Face, "Ojos", "eyelid", "Párpado", hint: "Abierto — Pesado"),
        SliderDef(CreatorBranch.Face, "Ojos", "eye_length", "Largo del ojo", hint: "Redondo — Rasgado"),
        SliderDef(CreatorBranch.Face, "Ojos", "eye_height", "Alto del ojo"),
        SliderDef(CreatorBranch.Face, "Ojos", "eye_tilt", "Inclinación", hint: "Caída — Hacia arriba"),
        SliderDef(CreatorBranch.Face, "Ojos", "eye_spacing", "Separación"),
        SliderDef(CreatorBranch.Face, "Ojos", "eye_position", "Posición del ojo", hint: "Baja — Alta"),
        ColorDef(CreatorBranch.Face, "Ojos", "eye_color", "Color de ojos", EyePalette),
        ChoiceDef(CreatorBranch.Face, "Ojos", HumanBody.PupilShapeLookId, "Pupila", PupilShapeOptions),
        SliderDef(CreatorBranch.Face, "Ojos", HumanBody.PupilSizeLookId, "Tamaño de pupila", hint: "Pequeña — Grande"),

        // Cara > Cejas
        ChoiceDef(CreatorBranch.Face, "Cejas", HumanBody.BrowStyleLookId, "Estilo de cejas", BrowOptions),
        SliderDef(CreatorBranch.Face, "Cejas", "brow_height", "Altura de cejas"),
        SliderDef(CreatorBranch.Face, "Cejas", HumanBody.BrowThicknessLookId, "Grosor de cejas", hint: "Finas — Gruesas"),
        ColorDef(CreatorBranch.Face, "Cejas", HumanBody.BrowColorLookId, "Color de cejas", HumanBody.BrowColorPalette, hint: "Igual al pelo"),

        // Cara > Nariz
        SliderDef(CreatorBranch.Face, "Nariz", "nose_length", "Largo de nariz"),
        SliderDef(CreatorBranch.Face, "Nariz", "nose_width", "Ancho de nariz"),
        SliderDef(CreatorBranch.Face, "Nariz", "nose_height", "Altura de nariz"),

        // Cara > Boca
        SliderDef(CreatorBranch.Face, "Boca", "lips_full", "Grosor de labios"),
        SliderDef(CreatorBranch.Face, "Boca", "mouth_width", "Ancho de boca"),
        SliderDef(CreatorBranch.Face, "Boca", "mouth_height", "Altura de boca"),
        ChoiceDef(CreatorBranch.Face, "Boca", HumanBody.FangsLookId, "Colmillos", FangOptions),

        // Cara > Orejas
        SliderDef(CreatorBranch.Face, "Orejas", "ear_size", "Tamaño de orejas"),

        // Cara > Maquillaje
        SliderDef(CreatorBranch.Face, "Maquillaje", HumanBody.BlushLookId, "Rubor", hint: "Sin — Intenso", defaultValue: 0),
        ChoiceDef(CreatorBranch.Face, "Maquillaje", HumanBody.BeautyMarkLookId, "Lunar", BeautyMarkOptions),
        ColorDef(CreatorBranch.Face, "Maquillaje", HumanBody.LipstickColorLookId, "Labial", HumanBody.LipstickPalette, hint: "Ninguno"),
        SliderDef(CreatorBranch.Face, "Maquillaje", HumanBody.LipstickStrengthLookId, "Intensidad del labial", hint: "Suave — Fuerte"),
        ColorDef(CreatorBranch.Face, "Maquillaje", HumanBody.EyeshadowColorLookId, "Sombra de ojos", HumanBody.EyeshadowPalette, hint: "Ninguno"),
        ColorDef(CreatorBranch.Face, "Maquillaje", HumanBody.EyelinerColorLookId, "Delineado", HumanBody.EyelinerPalette, hint: "Por defecto"),

        // Cara > Expresión: the resting face (FaceMoods); option labels follow the sex (DisplayText.FaceMood)
        ChoiceDef(CreatorBranch.Face, "Expresión", FaceMoods.LookId, "Cara de reposo", FaceMoodIds()),

        // Cara > Peinado
        ChoiceDef(CreatorBranch.Face, "Peinado", "hair_style", "Peinado", HairStyleOptions, CreatorHairStyleDefault),
        ColorDef(CreatorBranch.Face, "Peinado", "hair_color", "Color de pelo", HairPalette, free: true),
        SliderDef(CreatorBranch.Face, "Peinado", "hair_bangs", "Largo del flequillo"),
        SliderDef(CreatorBranch.Face, "Peinado", "hair_sides", "Largo de los lados"),
        SliderDef(CreatorBranch.Face, "Peinado", "hair_back", "Largo de atrás"),
        SliderDef(CreatorBranch.Face, "Peinado", "hair_locks", "Largo de los mechones"),
        SliderDef(CreatorBranch.Face, "Peinado", "hair_side_lean", "Lado más largo", hint: "Izquierdo — Derecho"),
        SliderDef(CreatorBranch.Face, "Peinado", "hair_bangs_lean", "Flequillo de lado", hint: "Izquierdo — Derecho"),
        SliderDef(CreatorBranch.Face, "Peinado", HumanBody.HairShineLookId, "Brillo del pelo", hint: "Mate — Brillante"),
        ChoiceDef(CreatorBranch.Face, "Peinado", "hair_accessory", "Adorno 1", accessoryOptions),
        ChoiceDef(CreatorBranch.Face, "Peinado", "hair_accessory_2", "Adorno 2", accessoryOptions),

        // Cara > Barba (MaleOnly sub-branch, hidden for women)
        ChoiceDef(CreatorBranch.Face, "Barba", "beard_style", "Barba", BeardStyleOptions, 0, CreatorSexFilter.MaleOnly),
        };
    }

    static CreatorControlDef SliderDef(CreatorBranch branch, string sub, string id, string label,
        CreatorSexFilter filter = CreatorSexFilter.Any, string hint = null, int defaultValue = CreatorSliderDefault) =>
        new CreatorControlDef
        {
            Branch = branch,
            SubBranch = sub,
            Id = id,
            Label = label,
            Hint = hint,
            Kind = CreatorControlKind.Slider,
            DefaultValue = defaultValue,
            Filter = filter,
        };

    static CreatorControlDef ChoiceDef(CreatorBranch branch, string sub, string id, string label, string[] options,
        int defaultValue = 0, CreatorSexFilter filter = CreatorSexFilter.Any) =>
        new CreatorControlDef
        {
            Branch = branch,
            SubBranch = sub,
            Id = id,
            Label = label,
            Kind = CreatorControlKind.Choice,
            DefaultValue = defaultValue,
            Options = options,
            Filter = filter,
        };

    static CreatorControlDef ColorDef(CreatorBranch branch, string sub, string id, string label, Color[] colors,
        int defaultValue = 0, CreatorSexFilter filter = CreatorSexFilter.Any, bool free = false, string hint = null) =>
        new CreatorControlDef
        {
            Branch = branch,
            SubBranch = sub,
            Id = id,
            Label = label,
            Hint = hint,
            Kind = CreatorControlKind.Color,
            DefaultValue = defaultValue,
            Colors = colors,
            Free = free,
            Filter = filter,
        };

    // 3D preview: a stage high above the world (nothing up there to shade it), seen by its own full-screen camera.
    const float CreatorStageHeight = 1000f;
    const float CreatorPreviewFov = 30f;
    const float CreatorBodyDistance = 4.4f;
    const float CreatorFramedHeight = 1.70f; // body height CreatorBodyDistance frames with room to spare
    const float CreatorFaceDistance = 0.95f;
    const float CreatorBodyAimHeight = 0.5f;  // fraction of the body's height
    const float CreatorFaceAimHeight = 0.93f;
    const float CreatorCameraEase = 6f;
    const float CreatorDragDegreesPerPixel = 0.4f;
    const float CreatorArmDropDegrees = 70f;  // from the model's T pose down to the sides
    static readonly Color CreatorBackdrop = new Color(0.05f, 0.09f, 0.16f, 1f);

    GameObject creatorStage;
    Camera creatorCam;
    HumanBody creatorBody;
    float creatorYaw;
    float creatorZoom; // 0 = whole body, 1 = face
    bool creatorDraggingBody;

    bool showCreator;
    bool creatorFromPause;
    CreatorBranch creatorBranch;
    string creatorSubBranch = "General";
    Vector2 creatorScroll;
    CharacterLook draftLook;
    readonly List<string> creatorAccessories = new List<string>(HeadAccessories.CreatorMaxAccessories);
    readonly System.Random creatorRng = new System.Random();
    static Texture2D creatorWhiteTex;
    readonly Dictionary<string, ColorPicker> creatorFreePickers = new Dictionary<string, ColorPicker>(StringComparer.Ordinal); // one per free colour control
    GUIStyle creatorChoiceLabelStyle;
    int creatorStylesVersion = -1;

    public bool CreatorOpen => showCreator;

    GUIStyle CreatorChoiceLabelStyle()
    {
        if (creatorChoiceLabelStyle != null && creatorStylesVersion == UiTheme.Version)
            return creatorChoiceLabelStyle;
        creatorStylesVersion = UiTheme.Version;
        creatorChoiceLabelStyle = new GUIStyle(UiTheme.WindowText)
        {
            alignment = TextAnchor.MiddleCenter,
        };
        return creatorChoiceLabelStyle;
    }

    static Texture2D CreatorWhiteTex()
    {
        if (creatorWhiteTex) return creatorWhiteTex;
        creatorWhiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point
        };
        creatorWhiteTex.SetPixel(0, 0, Color.white);
        creatorWhiteTex.Apply();
        return creatorWhiteTex;
    }

    static bool MatchesSex(CreatorSexFilter filter, bool female) => filter switch
    {
        CreatorSexFilter.FemaleOnly => female,
        CreatorSexFilter.MaleOnly => !female,
        _ => true,
    };

    static List<string> SubBranchesFor(CreatorBranch branch, bool female)
    {
        var list = new List<string>();
        foreach (var def in CreatorControls)
        {
            if (def.Branch != branch || !MatchesSex(def.Filter, female)) continue;
            if (!list.Contains(def.SubBranch)) list.Add(def.SubBranch);
        }
        return list;
    }

    public void OpenCreator(bool fromPause)
    {
        if (fromPause) NewGameAsAdventurer = NewGameAsStreamer = false;
        showKingdomMenu = false;
        pendingBossLook = null;
        draftHardcore = false; // an abandoned creation must not leave the next guild in hardcore, nor with its name and crest
        draftGuildName = Guild.DefaultGuildName;
        draftCrest = null;
        showCreator = true;
        creatorFromPause = fromPause;
        if (fromPause)
            showPause = false;
        else
            showMainMenu = false;

        draftLook = new CharacterLook { Name = "", Female = false };
        ResetCreatorValuesToDefault();
        creatorBranch = CreatorBranch.Body;
        creatorSubBranch = "General";
        creatorScroll = Vector2.zero;
        Paused = true;
        if (Time.timeScale > 0f) savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ResetCreatorOutfitAndPose();
        BuildCreatorStage();
        ResetCreatorTools();
    }

    void BuildCreatorStage()
    {
        DestroyCreatorStage();
        creatorStage = new GameObject("CreadorEscenario");
        creatorStage.transform.position = new Vector3(0f, CreatorStageHeight, 0f);
        creatorCam = new GameObject("CreadorCamara").AddComponent<Camera>();
        creatorCam.transform.SetParent(creatorStage.transform, false);
        creatorCam.depth = 50f; // over the guild camera, which keeps rendering behind
        creatorCam.clearFlags = CameraClearFlags.SolidColor;
        creatorCam.backgroundColor = CreatorBackdrop;
        creatorCam.fieldOfView = CreatorPreviewFov;
        creatorCam.nearClipPlane = 0.05f;
        creatorCam.farClipPlane = 30f;
        creatorYaw = 0f;
        creatorZoom = 0f;
        SetupCreatorLights();
        SpawnCreatorBody();
    }

    void SpawnCreatorBody() => BuildCreatorFigure();

    void DestroyCreatorStage()
    {
        RestoreCreatorLighting();
        if (creatorStage) Destroy(creatorStage);
        creatorStage = null;
        creatorCam = null;
        creatorBody = null;
        creatorFigure = null;
        creatorStagePointLight = null;
        creatorStageDirLight = null;
    }

    // A creator colour value: a palette index, or a free colour from the picker.
    static Color PaletteAt(Color[] palette, int index)
    {
        if (!ColorCode.IsFree(index)) return palette[Mathf.Clamp(index, 0, palette.Length - 1)];
        var (r, g, b) = ColorCode.Unpack(ColorCode.RgbOfFree(index));
        return new Color(r, g, b);
    }

    void UpdateCreatorPreview()
    {
        if (!creatorStage || draftLook == null) return;
        TrackCreatorUndo();
        if (CreatorNeedsRebuild()) SpawnCreatorBody();

        creatorBody.SetHair(HumanBody.CreatorHairFor(draftLook.Get("hair_style", CreatorHairStyleDefault)));
        HeadAccessories.FromCreator(draftLook, creatorAccessories);
        creatorBody.SetAccessories(creatorAccessories);
        creatorBody.Apply(draftLook,
            PaletteAt(SkinPalette, draftLook.Get("skin_color")),
            PaletteAt(HairPalette, draftLook.Get("hair_color")),
            PaletteAt(EyePalette, draftLook.Get("eye_color")));

        // Drag with the left button over the clear middle of the screen to turn the body.
        var mouse = Mouse.current;
        float s = UiTheme.Scale;
        float leftEdge = creatorHideUi ? 0f : Mathf.Round(CreatorMargin * s) + Mathf.Min(Mathf.Round(CreatorLeftWidth * s), Screen.width * 0.3f);
        float rightEdge = creatorHideUi ? Screen.width : Screen.width - Mathf.Round(CreatorMargin * s) - Mathf.Min(Mathf.Round(CreatorRightWidth * s), Screen.width * 0.45f);
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            float x = mouse.position.ReadValue().x;
            creatorDraggingBody = GUIUtility.hotControl == 0 && x > leftEdge && x < rightEdge;
        }
        else if (mouse == null || !mouse.leftButton.isPressed)
        {
            creatorDraggingBody = false;
        }
        if (creatorDraggingBody && mouse != null)
            creatorYaw -= mouse.delta.ReadValue().x * CreatorDragDegreesPerPixel;
        CreatorWheelZoom(mouse, leftEdge, rightEdge);
        StepCreatorFigure();

        // Time is stopped while the creator is open, so ease with unscaled time.
        creatorZoom = Mathf.MoveTowards(creatorZoom, creatorZoomTarget, CreatorCameraEase * Time.unscaledDeltaTime);
        float h = creatorBody.Height;
        float k = Mathf.SmoothStep(0f, 1f, creatorZoom);
        float aimY = h * Mathf.Lerp(CreatorBodyAimHeight, CreatorFaceAimHeight, k);
        float distance = Mathf.Lerp(CreatorBodyDistance * h / CreatorFramedHeight, CreatorFaceDistance, k); // tall bodies step the camera back
        creatorCam.transform.localPosition = new Vector3(0f, aimY, distance);
        creatorCam.transform.localRotation = Quaternion.LookRotation(Vector3.back);
    }

    void ResetCreatorValuesToDefault()
    {
        draftLook.Values.Clear();
        foreach (var def in CreatorControls)
        {
            if (!draftLook.Values.ContainsKey(def.Id))
                draftLook.Set(def.Id, def.DefaultValue);
        }
        draftLook.Set(CreatorPresets.MaturityId, 0);
        draftLook.Set("chest", ChestDefault(draftLook.Female));
    }

    // "chest" is one id for both bars: a woman starts with the smallest bust and grows it as she likes (author,
    // 2026-11-24; 7 is the plain body, BustBar); a man's "Pecho" only grows above 50.
    static int ChestDefault(bool female) => female ? 0 : CreatorSliderDefault;

    // Switching sex moves the chest bar to the other default only if the player has not touched it.
    void SwitchCreatorSex(bool female)
    {
        if (draftLook.Female == female) return;
        if (draftLook.Get("chest", ChestDefault(draftLook.Female)) == ChestDefault(draftLook.Female))
            draftLook.Set("chest", ChestDefault(female));
        draftLook.Female = female;
    }

    // filter null: every control (the bottom bar's «Aleatorio»); otherwise only those it accepts (one section).
    void RandomizeCreatorValues(Func<CreatorControlDef, bool> filter = null)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var def in CreatorControls)
        {
            if (filter != null && !filter(def)) continue;
            if (!MatchesSex(def.Filter, draftLook.Female) || !seen.Add(def.Id)) continue;
            int val;
            if (HumanBody.IsMarkShapeLookId(def.Id))
            {
                val = creatorRng.Next(CreatorMarkRandomChance) == 0
                    ? creatorRng.Next(1, def.Options.Length)
                    : 0;
            }
            else
            {
                val = def.Kind switch
                {
                    CreatorControlKind.Slider => creatorRng.Next(CreatorSliderMin, CreatorSliderMax + 1),
                    CreatorControlKind.Choice => creatorRng.Next(def.Options.Length),
                    CreatorControlKind.Color => creatorRng.Next(def.Colors.Length),
                    _ => def.DefaultValue,
                };
            }
            draftLook.Set(def.Id, val);
        }
        if (draftLook.Female)
            draftLook.Set("beard_style", 0);
        draftLook.Set(CreatorPresets.MaturityId, 0); // random bars are not a point on the age shortcut
    }

    void ReturnFromCreator()
    {
        NewGameAsAdventurer = NewGameAsStreamer = false;
        pendingNewGameSlot = -1; // the new game was called off: no slot is waiting for it
        showCreator = false;
        DestroyCreatorStage();
        if (creatorFromPause)
        {
            RestoreWorldFromMainMenu();
            showPause = true;
            pausePage = PausePage.Main;
            Paused = true;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            OpenMainMenu();
        }
    }

    // Test hook: confirms character creation with the given name as if clicking "Crear personaje" and (for Boss) "Reencarnar".
    public void ConfirmCreateCharacterForTest(string name)
    {
        if (!showCreator || draftLook == null) return;
        FillDraftNamesForTest(name);
        ConfirmCreateCharacter();
        if (showKingdomMenu) ConfirmKingdomChoice();
    }

    // Test hook: confirms only the character creator step so tests can inspect the Boss kingdom menu before reincarnating.
    public void ConfirmCreatorOnlyForTest(string name)
    {
        if (!showCreator || draftLook == null) return;
        FillDraftNamesForTest(name);
        ConfirmCreateCharacter();
    }

    // The test hooks give the name; the surname and the alias, when the test did not set them, at random.
    void FillDraftNamesForTest(string name)
    {
        draftLook.Name = name;
        if (string.IsNullOrWhiteSpace(draftLook.Surname)) RollDraftSurname();
        if (string.IsNullOrWhiteSpace(draftLook.Alias)) RollDraftAlias();
    }

    void RollDraftName() => draftLook.Name = NameGen.Make(rng, draftLook.Female ? Gender.Female : Gender.Male);
    void RollDraftSurname() => draftLook.Surname = NameGen.Surname(rng);
    void RollDraftAlias() => draftLook.Alias = AliasGen.Make(rng, draftLook.Female ? Gender.Female : Gender.Male, null, null, KingdomId.None, null, draftLook.Name);

    // What stops the character from being created, or null.
    string DraftNameProblem() =>
        string.IsNullOrWhiteSpace(draftLook?.Name) ? Loc.T("Falta el nombre", "Missing first name")
        : string.IsNullOrWhiteSpace(draftLook.Surname) ? Loc.T("Falta el apellido", "Missing surname")
        : string.IsNullOrWhiteSpace(draftLook.Alias) ? Loc.T("Falta el apodo", "Missing alias")
        : draftLook.Name.Length > CreatorMaxNameLength || draftLook.Surname.Length > CreatorMaxNameLength || draftLook.Alias.Length > AliasGen.MaxLength ? Loc.T("Nombre demasiado largo", "Name is too long")
        : null;

    void ConfirmCreateCharacter()
    {
        if (DraftNameProblem() != null) return;

        var finalLook = new CharacterLook
        {
            Name = draftLook.Name.Trim(),
            Surname = draftLook.Surname.Trim(),
            Alias = draftLook.Alias.Trim(),
            Female = draftLook.Female,
            Values = new Dictionary<string, int>(draftLook.Values, StringComparer.Ordinal),
        };
        if (ColorCode.IsFree(finalLook.Get("hair_color")))
            ColorPicker.Remember(PaletteAt(HairPalette, finalLook.Get("hair_color")));
        if (finalLook.Female)
            finalLook.Set("beard_style", 0);

        // Adventurer mode skips the kingdom menu and joins the test-mode guild's kingdom directly.
        if (NewGameAsAdventurer)
        {
            StartNewWorld(finalLook, adventurer: true, kingdom: Guild.AdventurerTestKingdom, guildName: Guild.DefaultGuildName);
            return;
        }

        // Boss mode opens the name and kingdom menu while keeping the world hidden and simulation frozen.
        showCreator = false;
        DestroyCreatorStage();
        OpenKingdomMenu(finalLook);
    }

    void HandleCreatorInput(Keyboard keyboard)
    {
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (GUIUtility.keyboardControl != 0) GUIUtility.keyboardControl = 0; // the first Esc only leaves the name field, so the draft is not thrown away
            else if (creatorHideUi) creatorHideUi = false;
            else if (showCreatorDesigns) showCreatorDesigns = false;
            else ReturnFromCreator();
        }
        else
        {
            CreatorToolKeys(keyboard);
            UpdateCreatorPreview();
        }
    }

    void DrawCreator()
    {
        if (!showCreator || draftLook == null) return;

        float s = UiTheme.Scale;
        float margin = Mathf.Round(CreatorMargin * s);
        float bottomH = Mathf.Round(CreatorBottomHeight * s);
        float belowH = bottomH + Mathf.Round(CreatorNameBarHeight * s); // the buttons' bar and the names' over it
        float contentMaxH = Mathf.Max(200f, Screen.height - belowH - margin * 3f);

        DrawCreatorViewBar(s, margin);
        if (creatorHideUi) return;
        DrawCreatorLeftPanel(s, margin, contentMaxH);
        DrawCreatorRightPanel(s, margin, contentMaxH);
        DrawCreatorPreviewNotice(s, margin, belowH);
        DrawCreatorDesigns(s, margin, belowH);
        DrawCreatorNameBar(s, margin, bottomH);
        DrawCreatorBottomBar(s, margin, bottomH);
    }

    void DrawCreatorLeftPanel(float s, float margin, float maxH)
    {
        float leftW = Mathf.Min(Mathf.Round(CreatorLeftWidth * s), Screen.width * 0.3f);
        float leftH = Mathf.Min(Mathf.Round(CreatorLeftHeight * s), maxH);
        var area = new Rect(margin, margin, leftW, leftH);

        float tabH = Mathf.Round(CreatorBranchTabHeight * s);
        float subH = Mathf.Round(CreatorSubButtonHeight * s);
        float gap = Mathf.Round(CreatorRowGap * s);
        Color prevColor = GUI.contentColor;

        GUILayout.BeginArea(area);
        GUILayout.BeginVertical(UiTheme.Window, GUILayout.Width(leftW));

        GUILayout.Label(Loc.T("Creador de personaje", "Character Creator"), UiTheme.WindowTitle);
        GUILayout.Space(gap * 0.5f);

        GUILayout.BeginHorizontal();
        for (int i = 0; i < CreatorBranchNames.Length; i++)
        {
            var branch = (CreatorBranch)i;
            GUI.contentColor = creatorBranch == branch ? UiTheme.AccentColor : prevColor;
            if (UiTheme.FitButton(CreatorBranchLabel(branch), UiTheme.Button, tabH))
            {
                if (creatorBranch != branch)
                {
                    creatorBranch = branch;
                    creatorZoomTarget = branch == CreatorBranch.Face ? 1f : 0f;
                    var subs = SubBranchesFor(creatorBranch, draftLook.Female);
                    if (subs.Count > 0) creatorSubBranch = subs[0];
                    creatorScroll = Vector2.zero;
                }
            }
        }
        GUI.contentColor = prevColor;
        GUILayout.EndHorizontal();

        GUILayout.Space(gap);

        var subBranches = SubBranchesFor(creatorBranch, draftLook.Female);
        if (!subBranches.Contains(creatorSubBranch) && subBranches.Count > 0)
            creatorSubBranch = subBranches[0];

        foreach (string sub in subBranches)
        {
            GUI.contentColor = sub == creatorSubBranch ? UiTheme.AccentColor : prevColor;
            if (UiTheme.FitButton(CreatorSubBranchLabel(sub), UiTheme.Button, subH))
            {
                creatorSubBranch = sub;
                creatorScroll = Vector2.zero;
            }
            GUILayout.Space(gap * 0.5f);
        }
        GUI.contentColor = prevColor;

        GUILayout.EndVertical();
        GUILayout.EndArea();
    }

    void DrawCreatorRightPanel(float s, float margin, float maxH)
    {
        float rightW = Mathf.Min(Mathf.Round(CreatorRightWidth * s), Screen.width * 0.45f);
        var area = new Rect(Screen.width - rightW - margin, margin, rightW, maxH);
        float gap = Mathf.Round(CreatorRowGap * s);

        GUILayout.BeginArea(area);
        GUILayout.BeginVertical(UiTheme.Window, GUILayout.Width(rightW), GUILayout.Height(maxH));

        GUILayout.Label($"{CreatorBranchLabel(creatorBranch)} · {CreatorSubBranchLabel(creatorSubBranch)}", UiTheme.WindowTitle);
        GUILayout.Space(gap * 0.5f);
        DrawCreatorSectionTools(s);

        DrawCreatorQuickControls(s, gap);

        creatorScroll = GUILayout.BeginScrollView(creatorScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        foreach (var def in CreatorControls)
        {
            if (def.Branch != creatorBranch || def.SubBranch != creatorSubBranch || !MatchesSex(def.Filter, draftLook.Female))
                continue;
            string markShapeId = HumanBody.MarkSlotShapeIdFor(def.Id);
            if (markShapeId != null && draftLook.Get(markShapeId) <= 0)
                continue;
            DrawCreatorControl(def, s);
            GUILayout.Space(gap);
        }
        GUILayout.EndScrollView();

        GUILayout.EndVertical();
        GUILayout.EndArea();
    }

    // Shortcuts above every page: the age bar (moves the other bars, which stay editable) and the eye type buttons.
    void DrawCreatorQuickControls(float s, float gap)
    {
        UiTheme.Block(Loc.T("Atajos", "Shortcuts"), UiTheme.WindowText, UiTheme.AccentColor);
        int maturity = Mathf.Clamp(draftLook.Get(CreatorPresets.MaturityId, 0), 0, CreatorPresets.MaturityMax);
        GUILayout.BeginHorizontal();
        GUILayout.Label(Loc.T("Madurez", "Maturity"), UiTheme.WindowText);
        GUILayout.FlexibleSpace();
        GUILayout.Label(Loc.T("Joven — Madura", "Young — Mature"), UiTheme.WindowSmall);
        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.Label(maturity.ToString(), UiTheme.WindowSmall);
        GUILayout.EndHorizontal();
        int next = Mathf.Clamp(Mathf.RoundToInt(GUILayout.HorizontalSlider(maturity, 0, CreatorPresets.MaturityMax)), 0, CreatorPresets.MaturityMax);
        if (next != maturity) CreatorPresets.MoveMaturity(draftLook, next, draftLook.Female, creatorMaturityMemory);

        GUILayout.Space(gap * 0.5f);
        GUILayout.Label(Loc.T("Tipo de ojos", "Eye preset"), UiTheme.WindowText);
        float eyeBtnH = Mathf.Round(CreatorControlButtonHeight * s);
        GUILayout.BeginHorizontal();
        for (int i = 0; i < CreatorPresets.EyeTypeNames.Length; i++)
        {
            string eyeName = Loc.IsEnglish ? EyeTypeNamesEn[i] : CreatorPresets.EyeTypeNames[i];
            if (UiTheme.FitButton(eyeName, UiTheme.Button, eyeBtnH))
                CreatorPresets.ApplyEyeType(draftLook, i);
        }
        GUILayout.EndHorizontal();
        UiTheme.Block(CreatorSubBranchLabel(creatorSubBranch), UiTheme.WindowText, UiTheme.AccentColor);
    }

    void DrawCreatorControl(CreatorControlDef def, float s)
    {
        int current = draftLook.Get(def.Id, def.DefaultValue);
        string controlLabel = CreatorControlLabel(def);
        string controlHint = CreatorControlHint(def.Hint);
        switch (def.Kind)
        {
            case CreatorControlKind.Slider:
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(controlLabel, UiTheme.WindowText);
                GUILayout.FlexibleSpace();
                if (!string.IsNullOrEmpty(controlHint))
                {
                    GUILayout.Label(controlHint, UiTheme.WindowSmall);
                    GUILayout.Space(Mathf.Round(6f * s));
                }
                GUILayout.Label(current.ToString(), UiTheme.WindowSmall);
                GUILayout.EndHorizontal();

                float raw = GUILayout.HorizontalSlider(current, CreatorSliderMin, CreatorSliderMax);
                int next = Mathf.Clamp(Mathf.RoundToInt(raw), CreatorSliderMin, CreatorSliderMax);
                if (next != current)
                    draftLook.Set(def.Id, next);
                break;
            }
            case CreatorControlKind.Choice:
            {
                int count = def.Options.Length;
                int index = ((current % count) + count) % count;
                float btnH = Mathf.Round(CreatorControlButtonHeight * s);
                float arrowW = Mathf.Round(CreatorArrowButtonWidth * s);

                GUILayout.Label(controlLabel, UiTheme.WindowText);
                GUILayout.BeginHorizontal();
                if (UiTheme.FitButton("<", UiTheme.Button, arrowW, btnH))
                    draftLook.Set(def.Id, (index + count - 1) % count);
                string shown = def.Id == FaceMoods.LookId ? DisplayText.FaceMood(def.Options[index], draftLook.Female) : CreatorOptionLabel(def, index);
                UiTheme.FitLabel(shown, CreatorChoiceLabelStyle(), btnH);
                if (UiTheme.FitButton(">", UiTheme.Button, arrowW, btnH))
                    draftLook.Set(def.Id, (index + 1) % count);
                GUILayout.EndHorizontal();
                if (def.Id == FaceMoods.LookId) DrawCreatorFaceGestures(s);
                break;
            }
            case CreatorControlKind.Color:
            {
                int count = def.Colors.Length;
                int index = ColorCode.IsFree(current) ? -1 : Mathf.Clamp(current, 0, count - 1);
                float swatch = Mathf.Round(CreatorSwatchSize * s);
                float gap = Mathf.Round(CreatorSwatchGap * s);

                GUILayout.BeginHorizontal();
                GUILayout.Label(controlLabel, UiTheme.WindowText);
                if (index == 0 && count > 0 && !string.IsNullOrEmpty(controlHint))
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.Label(controlHint, UiTheme.WindowSmall);
                }
                GUILayout.EndHorizontal();
                for (int rowStart = 0; rowStart < count; rowStart += CreatorSwatchRowLimit)
                {
                    if (rowStart > 0) GUILayout.Space(gap);
                    GUILayout.BeginHorizontal();
                    int rowEnd = Mathf.Min(count, rowStart + CreatorSwatchRowLimit);
                    for (int i = rowStart; i < rowEnd; i++)
                    {
                        if (i > rowStart) GUILayout.Space(gap);
                        Rect r = GUILayoutUtility.GetRect(swatch, swatch, GUILayout.Width(swatch), GUILayout.Height(swatch));
                        if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                            draftLook.Set(def.Id, i);
                        DrawColorSwatch(r, def.Colors[i], i == index);
                    }
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                }
                if (def.Free)
                {
                    GUILayout.Space(gap * 2f);
                    Color picked = PaletteAt(def.Colors, current);
                    if (!creatorFreePickers.TryGetValue(def.Id, out var picker))
                        creatorFreePickers[def.Id] = picker = new ColorPicker();
                    if (picker.Draw(ref picked, s))
                        draftLook.Set(def.Id, ColorCode.FreeValue(ColorCode.Pack(picked.r, picked.g, picked.b)));
                }
                if (def.Id == "hair_color") DrawCreatorHairTone(s);
                if (def.Id == "eye_color") DrawCreatorOddEye(def, s);
                break;
            }
        }
    }

    void DrawColorSwatch(Rect r, Color color, bool selected)
    {
        Texture2D tex = CreatorWhiteTex();
        Color prev = GUI.color;
        GUI.color = selected ? UiTheme.AccentColor : UiTheme.BorderColor;
        GUI.DrawTexture(r, tex);
        float border = selected ? CreatorSwatchBorder + 1f : 1f;
        var inner = new Rect(r.x + border, r.y + border, Mathf.Max(2f, r.width - border * 2f), Mathf.Max(2f, r.height - border * 2f));
        if (color.a < 0.5f)
        {
            GUI.color = CreatorNoneSwatchColor;
            GUI.DrawTexture(inner, tex);
            GUI.color = prev;
            GUI.Label(inner, "×", CreatorChoiceLabelStyle());
            return;
        }
        GUI.color = color;
        GUI.DrawTexture(inner, tex);
        GUI.color = prev;
    }

    const int FaceGesturesPerRow = 4;

    // Under the resting face: try the facial gestures on the preview (they ease back to the chosen face).
    void DrawCreatorFaceGestures(float s)
    {
        float btnH = Mathf.Round(CreatorControlButtonHeight * s);
        GUILayout.Space(Mathf.Round(CreatorRowGap * s));
        GUILayout.Label(Loc.T("Probar gestos", "Test expressions"), UiTheme.WindowText);
        for (int row = 0; row < FaceMoods.Gestures.Length; row += FaceGesturesPerRow)
        {
            GUILayout.BeginHorizontal();
            for (int i = row; i < Mathf.Min(row + FaceGesturesPerRow, FaceMoods.Gestures.Length); i++)
                if (UiTheme.FitButton(DisplayText.FaceGesture(FaceMoods.Gestures[i].Id), UiTheme.Button, btnH) && creatorBody)
                    creatorBody.PlayFaceGesture(i);
            GUILayout.EndHorizontal();
        }
    }

    // «Un ojo de cada color» under the eye colour: the right eye's colour is kept as a free colour (HumanBody.EyeRightLookId),
    // so the body reads it without the creator's palette; off = the id is 0 and both eyes share «Color de ojos».
    void DrawCreatorOddEye(CreatorControlDef def, float s)
    {
        float btnH = Mathf.Round(CreatorControlButtonHeight * s);
        float gap = Mathf.Round(CreatorSwatchGap * s);
        float swatch = Mathf.Round(CreatorSwatchSize * s);
        int right = draftLook.Get(HumanBody.EyeRightLookId);
        bool on = ColorCode.IsFree(right);
        Color prev = GUI.contentColor;

        GUILayout.Space(Mathf.Round(CreatorRowGap * s));
        GUILayout.BeginHorizontal();
        GUILayout.Label(Loc.T("Un ojo de cada color", "Heterochromia"), UiTheme.WindowText);
        GUILayout.FlexibleSpace();
        GUI.contentColor = on ? UiTheme.AccentColor : prev;
        if (UiTheme.FitButton(on ? Loc.T("Sí", "Yes") : Loc.T("No", "No"), UiTheme.Button, Mathf.Round(CreatorArrowButtonWidth * s * 2f), btnH))
        {
            Color left = PaletteAt(def.Colors, draftLook.Get(def.Id));
            draftLook.Set(HumanBody.EyeRightLookId, on ? 0 : ColorCode.FreeValue(ColorCode.Pack(left.r, left.g, left.b)));
        }
        GUI.contentColor = prev;
        GUILayout.EndHorizontal();
        if (!on) return;

        GUILayout.Label(Loc.T("Ojo derecho", "Right eye"), UiTheme.WindowText);
        uint rgb = ColorCode.RgbOfFree(right);
        for (int rowStart = 0; rowStart < def.Colors.Length; rowStart += CreatorSwatchRowLimit)
        {
            if (rowStart > 0) GUILayout.Space(gap);
            GUILayout.BeginHorizontal();
            for (int i = rowStart; i < Mathf.Min(def.Colors.Length, rowStart + CreatorSwatchRowLimit); i++)
            {
                if (i > rowStart) GUILayout.Space(gap);
                Color c = def.Colors[i];
                uint packed = ColorCode.Pack(c.r, c.g, c.b);
                Rect r = GUILayoutUtility.GetRect(swatch, swatch, GUILayout.Width(swatch), GUILayout.Height(swatch));
                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                    draftLook.Set(HumanBody.EyeRightLookId, ColorCode.FreeValue(packed));
                DrawColorSwatch(r, c, packed == rgb);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
    }

    void DrawCreatorPreviewNotice(float s, float margin, float bottomH)
    {
        var content = new GUIContent(Loc.T("Arrastra para girar · rueda para acercar · Ctrl+Z deshace", "Drag to rotate · scroll to zoom · Ctrl+Z to undo"));
        Vector2 size = UiTheme.WindowSmall.CalcSize(content);
        float w = Mathf.Max(Mathf.Ceil(size.x) + UiTheme.Window.padding.horizontal + 8f, Mathf.Round(CreatorPreviewNoticeWidth * s));
        float h = Mathf.Max(Mathf.Ceil(size.y) + UiTheme.Window.padding.vertical + 2f, Mathf.Round(CreatorPreviewNoticeHeight * s));
        float y = Screen.height - bottomH - margin - h - Mathf.Round(CreatorPreviewBottomOffset * s);
        var rect = new Rect((Screen.width - w) * 0.5f, y, w, h);

        GUILayout.BeginArea(rect);
        GUILayout.BeginHorizontal(UiTheme.Window, GUILayout.Width(w), GUILayout.Height(h));
        GUILayout.FlexibleSpace();
        GUILayout.Label(content, UiTheme.WindowSmall);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    // Name, surname and alias, each with its own "Al azar": the alias is what everyone else reads.
    void DrawCreatorNameBar(float s, float margin, float bottomH)
    {
        float barW = Screen.width - margin * 2f;
        float nameBarH = Mathf.Round(CreatorNameBarHeight * s);
        float btnH = Mathf.Round(CreatorBottomButtonHeight * s);
        float gap = Mathf.Round(CreatorRowGap * s);
        float rollW = Mathf.Round(CreatorRollButtonWidth * s);
        GUILayout.BeginArea(new Rect(margin, Screen.height - bottomH - margin - nameBarH, barW, nameBarH));
        GUILayout.BeginHorizontal(UiTheme.Window, GUILayout.Width(barW), GUILayout.Height(nameBarH));
        string Field(string label, string value, int max, System.Func<string> roll)
        {
            GUILayout.Label(label, UiTheme.WindowText, GUILayout.Height(btnH), GUILayout.ExpandWidth(false));
            GUILayout.Space(gap * 0.5f);
            string next = GUILayout.TextField(value ?? "", max, UiTheme.Window, GUILayout.MinWidth(Mathf.Round(CreatorNameFieldWidth * s)), GUILayout.Height(btnH));
            GUILayout.Space(gap * 0.5f);
            if (UiTheme.FitButton(Loc.T("Al azar", "Random"), UiTheme.Button, rollW, btnH)) next = roll();
            return next.Length > max ? next.Substring(0, max) : next;
        }
        draftLook.Name = Field(Loc.T("Nombre", "First name"), draftLook.Name, CreatorMaxNameLength, () => { RollDraftName(); return draftLook.Name; });
        GUILayout.Space(gap * 1.5f);
        draftLook.Surname = Field(Loc.T("Apellido", "Surname"), draftLook.Surname, CreatorMaxNameLength, () => { RollDraftSurname(); return draftLook.Surname; });
        GUILayout.Space(gap * 1.5f);
        draftLook.Alias = Field(Loc.T("Apodo", "Alias"), draftLook.Alias, AliasGen.MaxLength, () => { RollDraftAlias(); return draftLook.Alias; });
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    void DrawCreatorBottomBar(float s, float margin, float bottomH)
    {
        float barW = Screen.width - margin * 2f;
        var area = new Rect(margin, Screen.height - bottomH - margin, barW, bottomH);
        float btnH = Mathf.Round(CreatorBottomButtonHeight * s);
        float sexW = Mathf.Round(CreatorSexButtonWidth * s);
        float actW = Mathf.Round(CreatorActionButtonWidth * s);
        float createW = Mathf.Round(CreatorCreateButtonWidth * s);
        float gap = Mathf.Round(CreatorRowGap * s);
        Color prevColor = GUI.contentColor;

        GUILayout.BeginArea(area);
        GUILayout.BeginHorizontal(UiTheme.Window, GUILayout.Width(barW), GUILayout.Height(bottomH));

        GUILayout.Label(Loc.T("Sexo", "Sex"), UiTheme.WindowText, GUILayout.Height(btnH));
        GUILayout.Space(gap * 0.5f);

        GUI.contentColor = !draftLook.Female ? UiTheme.AccentColor : prevColor;
        if (UiTheme.FitButton(Loc.T("Hombre", "Male"), UiTheme.Button, sexW, btnH))
            SwitchCreatorSex(false);

        GUI.contentColor = draftLook.Female ? UiTheme.AccentColor : prevColor;
        if (UiTheme.FitButton(Loc.T("Mujer", "Female"), UiTheme.Button, sexW, btnH))
        {
            SwitchCreatorSex(true);
            var subs = SubBranchesFor(creatorBranch, true);
            if (!subs.Contains(creatorSubBranch) && subs.Count > 0)
                creatorSubBranch = subs[0];
        }
        GUI.contentColor = prevColor;

        GUILayout.FlexibleSpace();

        GUI.contentColor = showCreatorDesigns ? UiTheme.AccentColor : prevColor;
        if (UiTheme.FitButton(Loc.T("Diseños", "Designs"), UiTheme.Button, actW, btnH)) showCreatorDesigns = !showCreatorDesigns;
        GUI.contentColor = prevColor;
        GUILayout.Space(gap * 0.5f);
        if (UiTheme.FitButton(Loc.T("Aleatorio", "Randomize"), UiTheme.Button, actW, btnH))
            RandomizeCreatorValues();

        GUILayout.Space(gap * 0.5f);
        if (UiTheme.FitButton(Loc.T("Restablecer", "Reset"), UiTheme.Button, actW, btnH))
            ResetCreatorValuesToDefault();

        GUILayout.Space(gap * 0.5f);
        if (UiTheme.FitButton(Loc.T("Volver", "Back"), UiTheme.Button, actW, btnH))
            ReturnFromCreator();

        GUILayout.Space(gap * 0.5f);
        string problem = DraftNameProblem();
        if (problem == null)
        {
            if (UiTheme.FitButton(Loc.T("Crear personaje", "Create character"), UiTheme.Button, createW, btnH))
                ConfirmCreateCharacter();
        }
        else
        {
            UiTheme.FitButton(problem, UiTheme.ButtonOff, createW, btnH);
        }

        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }
}
