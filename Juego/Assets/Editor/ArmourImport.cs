using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

/// <summary>
/// Configures FBX models, PBR textures, and URP/Lit materials for the heavy plate armour kit under Resources/Armaduras.
/// </summary>
sealed class ArmourImport : AssetPostprocessor
{
    const string ArmadurasRoot = "Assets/Resources/Armaduras/";
    const string TexturasRoot = "Assets/Resources/Armaduras/texturas/";
    const string SharedMapsPath = "Assets/Editor/ArmourSharedMaps.txt"; // names that use another name's map: the same picture, stored once
    const string LeatherSets = "cuero_", BrawlerSets = "luchador_", KnightSets = "placas_", WarriorSets = "guerrero_", MageSets = "maga_comun_", WitchSets = "bruja_", ArcherSets = "arquera_", BanditSets = "bandido_", PilgrimSets = "peregrino_", CustodySets = "custodia_";
    const string TwoSidedShaderPath = "Assets/Resources/Armaduras/TelaDosCaras.shader";
    const string PrintShaderPath = "Assets/Resources/Armaduras/TelaEstampada.shader"; // two-sided cloth with a thread print
    const string LitShaderName = "Universal Render Pipeline/Lit";

    const uint ImporterVersion = 40; // bump when the settings below change so armour assets reimport
    static readonly System.Text.RegularExpressions.Regex Compressed = new System.Text.RegularExpressions.Regex("bota|guante|brazal|greba|rodillera|codera|hombrera|casco|yelmo|capucha|placas");
    const float BlendShapePosEpsilonSq = 1e-8f; // 0.1 mm: vertices moving less than this are pruned for sparse storage
    const int ArmourBaseNorMaxSize = 2048; // keeps 2K crispness on Alto; Medio/Bajo scale down via globalTextureMipmapLimit
    const int ArmourMaskMaxSize = 1024; // metallic/smoothness masks vary smoothly; 1K cuts build size by 75%
    const int AlbedoCrunchQuality = 65; // Crunch cuts 2K albedo build size ~80% without touching normal maps
    const float FullMetallic = 1f; // multiplier over _MetallicGlossMap RGB (metallic channel)
    const float FullSmoothness = 1f; // multiplier over _MetallicGlossMap A (smoothness channel)
    const float MetallicAlphaChannel = 0f; // URP Lit smoothness source: 0 = Metallic Alpha, 1 = Albedo Alpha
    const float SurfaceTypeTransparent = 1f; // URP _Surface: 0 = Opaque, 1 = Transparent
    const float BlendModeAlpha = 0f; // URP _Blend: 0 = Alpha, 1 = Premultiply, 2 = Additive, 3 = Multiply
    const int PostprocessOrder = 100; // after Unity's built-in material description preprocessors
    const float CullBothSides = 0f; // URP Lit _Cull mode: 0 = Off (two-sided rendering for hanging cloth)

    // Elven archer Rare silk (satin, not latex): softer sheen, and a flatter weave normal (no moire at bust distance).
    const float ArcherSilkSmoothness = 0.35f; // the print scale and strength are set per worn piece in HeavyArmour.DyePrints

    // His Oso Gris and Montaraz bake dark colours (leather 0.21 sRGB, the falcon's 0.61) and read black in Unity: a grey lift over
    // the base map (sRGB-ish multiplier, hue kept) and the leather's smoothness doubled (0.18 -> 0.35, the falcon's 0.37) so it
    // shines apart from the matte cloth.
    const float BakedLeatherLift = 2.0f, BakedLeatherSheen = 2.0f;

    readonly struct MaterialSpec
    {
        public readonly string Key;
        public readonly float Rep;
        public readonly float Nor;
        public readonly bool TwoSided;
        public readonly Color Glow; // emission (black: none)
        public readonly string BaseKey, MsKey, NorKey; // another row's map where it is the same one
        public readonly float AlphaClip; // alpha test cutoff (0: opaque)
        public readonly bool Transparent; // URP Surface Type = Transparent (alpha blending)
        public readonly bool Print; // takes the Rare-and-up thread print (TelaEstampada.shader; UV0 laid out by ArmourPrintUv)
        public readonly float Smooth; // smoothness multiplier
        public readonly float Lift; // grey base colour over the base map (1: as baked)

        public MaterialSpec(string key, float rep, float nor, bool twoSided = false, Color glow = default, string msKey = null, string norKey = null, string mapsKey = null, float alphaClip = 0f, bool transparent = false, bool print = false, float smooth = 1f, float lift = 1f)
        {
            Lift = lift;
            Print = print;
            Smooth = smooth;
            BaseKey = mapsKey ?? key;
            MsKey = msKey ?? mapsKey ?? key;
            NorKey = norKey ?? mapsKey ?? key;
            AlphaClip = alphaClip;
            Transparent = transparent;
            Glow = glow;
            Key = key;
            Rep = rep;
            Nor = nor;
            TwoSided = twoSided;
        }
    }

    // Material parameters from the Blender kit book (.claude/skills/kit-armaduras/SKILL.md sections 13, 16, 17).
    // Ordered longest key first so prefix matching picks *_borde before the base key.
    static readonly MaterialSpec[] MaterialSpecs =
    {
        new MaterialSpec("acero_borde", 2f, 0.2f),
        new MaterialSpec("acero",       2f, 0.5f),
        // light leather kit and the arming bodice (cuero_ligero.py, femenina_jubon_armar.py): before "cuero", which is its prefix
        // repeat 3 as in Blender (cuero_ligero.GRAIN): at 12 the pores were a quarter the size and read painted (author 2026-12-08);
        // relief 1.6, under Blender's 2.6, which read hairy on black leather up close
        // (the maps are per material name: the key is the whole name, colour included). Rep 12, normal 0.8: at the book's 3 and
        // 2.6 the grain came out as centimetre-long strokes on these UVs and the leather read as fur.
        new MaterialSpec("cuero_ligero_metal_hierro", 2f, 2f),
        new MaterialSpec("cuero_ligero_borde_negro", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_dos_negro", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_negro", 3f, 1.6f),
        // the Common set's other tones (cuero_ligero.py TONE_BY[0]; cuero_comun_exportar.py)
        new MaterialSpec("cuero_ligero_borde_marron", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_dos_marron", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_marron", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_borde_oscuro", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_dos_oscuro", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_oscuro", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_borde_miel", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_dos_miel", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_miel", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_borde_gris", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_dos_gris", 3f, 1.6f),
        new MaterialSpec("cuero_ligero_gris", 3f, 1.6f),
        // the woman's two light leather sets (cuero_juegos.py PALETTE): colour baked into each base map; cloth that hangs, the
        // cape and its lining are one layer seen from both sides
        new MaterialSpec("cuero_zarza_cuero2",  3f, 1.6f, twoSided: true),
        new MaterialSpec("cuero_zarza_cuero",   3f, 1.6f, twoSided: true),
        new MaterialSpec("cuero_zarza_ribete",  3f, 0.7f, twoSided: true),
        new MaterialSpec("cuero_zarza_metal",   2f, 1.0f),
        new MaterialSpec("cuero_zarza_tela2",   5f, 2.0f, twoSided: true),
        new MaterialSpec("cuero_zarza_tela",    5f, 2.0f, twoSided: true),
        new MaterialSpec("cuero_zarza_capucha", 5f, 2.0f, twoSided: true),
        new MaterialSpec("cuero_zarza_forro",   5f, 2.0f, twoSided: true),
        new MaterialSpec("cuero_halcon_cuero2", 3f, 1.6f, twoSided: true),
        new MaterialSpec("cuero_halcon_cuero",  3f, 1.6f, twoSided: true),
        new MaterialSpec("cuero_halcon_ribete", 2f, 1.0f, twoSided: true),
        new MaterialSpec("cuero_halcon_metal",  2f, 1.0f, twoSided: true),
        new MaterialSpec("cuero_halcon_tela2",  4f, 1.6f, twoSided: true),
        new MaterialSpec("cuero_halcon_tela",   5f, 2.0f, twoSided: true),
        new MaterialSpec("cuero_halcon_forro",  5f, 2.0f, twoSided: true),
        new MaterialSpec("cuero_halcon_gema",   2f, 0.2f, glow: new Color(0.05f, 0.60f, 0.55f)),
        // his Uncommon ranger "del Montaraz" (arquero_poco_m.py): colour baked in each base map; rep and relief as in Blender
        new MaterialSpec("arquero_poco_cuero2", 3f, 1.9f, twoSided: true, smooth: BakedLeatherSheen, lift: BakedLeatherLift),
        new MaterialSpec("arquero_poco_cuero",  3f, 1.9f, twoSided: true, smooth: BakedLeatherSheen, lift: BakedLeatherLift),
        new MaterialSpec("arquero_poco_ribete", 3f, 1.4f, twoSided: true, smooth: BakedLeatherSheen, lift: BakedLeatherLift),
        new MaterialSpec("arquero_poco_metal",  2f, 1.0f),
        new MaterialSpec("arquero_poco_lino",   5f, 3.0f, twoSided: true, lift: 1.8f),
        new MaterialSpec("arquero_poco_jubon",  3f, 2.0f, twoSided: true, lift: 2.5f),
        new MaterialSpec("arquero_poco_capa",   3f, 2.0f, twoSided: true, lift: 2.2f),
        new MaterialSpec("arquero_poco_calzas", 3f, 2.0f, twoSided: true, lift: 2.0f),
        new MaterialSpec("cuero_ropa",  3f, 1.0f), // the light leather's cloth bits: before "cuero", its prefix
        new MaterialSpec("cuero",       3f, 0.6f),
        // knee mail of rodilleras_f (femenina_piernas.py MAIL_MAT: rep 8, nor 1): numpy-generated rings, no scan
        new MaterialSpec("malla",       8f, 1.0f),
        new MaterialSpec("tela_borde",  4f, 0.6f),
        new MaterialSpec("tela",        4f, 0.6f),
        // skirt wool (femenina_faldas.py FABRICS["lana"]): the albedo mix is baked into decor*_lana_base.png
        new MaterialSpec("decor_borde_lana", 2f, 1.6f, twoSided: true),
        new MaterialSpec("decor_lana",       2f, 1.6f, twoSided: true),
        // long skirt fabrics (FABRICS["raso"], ["terciopelo"]): roughness-only scans, mix baked into the base map
        new MaterialSpec("decor_borde_raso", 3f, 0.8f, twoSided: true),
        new MaterialSpec("decor_raso",       3f, 0.8f, twoSided: true),
        new MaterialSpec("decor_borde_terciopelo", 3f, 1.2f, twoSided: true),
        new MaterialSpec("decor_terciopelo",       3f, 1.2f, twoSided: true),
        // mage tunic (tunica_maga.py): herringbone wool with its colour baked into the base maps, trims and cord
        new MaterialSpec("decor_tunica_lana_ribete", 3f, 0.8f, twoSided: true),
        new MaterialSpec("decor_tunica_lana_cordon", 3f, 0.8f, twoSided: true),
        new MaterialSpec("decor_tunica_lana_estola", 3f, 0.8f, twoSided: true),
        new MaterialSpec("decor_tunica_lana_faja",   3f, 0.8f, twoSided: true),
        new MaterialSpec("decor_tunica_lana_hebilla", 2f, 0.4f),
        new MaterialSpec("decor_tunica_lana",        2f, 2.4f, twoSided: true),
        // sorceress dress (vestido_maga.py, vestido_exportar.py): spider silk with its colour baked, trims, metals, the rune hem
        // and the lace cuffs (single images with their own UVs, copied as <name>_base.png; the sash's ms and normal: the trim's is gold metal and made the lace chrome)
        new MaterialSpec("decor_vestido_seda_arana_ribete",      4f, 1.5f, twoSided: true),
        new MaterialSpec("decor_vestido_seda_arana_cordon",      4f, 1.5f, twoSided: true),
        new MaterialSpec("decor_vestido_seda_arana_lazo",        4f, 1.5f, twoSided: true),
        new MaterialSpec("decor_vestido_seda_arana_faja",        4f, 1.5f, twoSided: true),
        new MaterialSpec("decor_vestido_seda_arana_runas",       1f, 1.5f, twoSided: true, msKey: "decor_vestido_seda_arana_faja", norKey: "decor_vestido_seda_arana_faja"),
        new MaterialSpec("decor_vestido_seda_arana_encaje",      1f, 0.6f, twoSided: true, msKey: "decor_vestido_seda_arana_faja", norKey: "decor_vestido_seda_arana_faja", alphaClip: 0.4f),
        new MaterialSpec("decor_vestido_seda_arana_broches",     2f, 0.4f),
        new MaterialSpec("decor_vestido_seda_arana_cadena",      2f, 0.4f),
        new MaterialSpec("decor_vestido_seda_arana_hebilla",     2f, 0.4f),
        new MaterialSpec("decor_vestido_seda_arana_libro_metal", 2f, 0.4f),
        new MaterialSpec("decor_vestido_seda_arana_gema",        2f, 0.4f),
        new MaterialSpec("decor_vestido_seda_arana_paginas",     1f, 0.6f),
        // silk (author 2026-12-08: «parece lámina pintada», then «pegatina»): a tone-on-tone jacquard, maps from herramientas/seda_jacquard.py
        new MaterialSpec("decor_vestido_seda_arana_body",        3f, 1.0f, twoSided: true),
        new MaterialSpec("decor_vestido_seda_arana",             3f, 1.0f, twoSided: true),
        // male Rare archmage overcoat (sotana_mago.py, sotana_exportar.py): baked colours, gold trims, brocade tabard, chained book
        new MaterialSpec("decor_archimago_seda_arana_libro_metal", 2f, 0.4f),
        new MaterialSpec("decor_archimago_seda_arana_hombreras",   5f, 0.6f, twoSided: true, smooth: ArcherSilkSmoothness),
        new MaterialSpec("decor_archimago_seda_arana_medallon",    2f, 0.4f),
        new MaterialSpec("decor_archimago_seda_arana_tabardo",     5f, 1.8f, twoSided: true),
        new MaterialSpec("decor_archimago_seda_arana_paginas",     1f, 0.6f),
        new MaterialSpec("decor_archimago_seda_arana_hebilla",     2f, 0.4f),
        new MaterialSpec("decor_archimago_seda_arana_ribete",      4f, 1.5f, twoSided: true),
        new MaterialSpec("decor_archimago_seda_arana_broche",      2f, 0.4f),
        new MaterialSpec("decor_archimago_seda_arana_runas",       1f, 1.5f, twoSided: true),
        new MaterialSpec("decor_archimago_seda_arana_faja",        4f, 1.5f, twoSided: true),
        new MaterialSpec("decor_archimago_seda_arana_gema",        2f, 0.4f),
        new MaterialSpec("decor_archimago_seda_arana",             6f, 0.55f, twoSided: true, smooth: ArcherSilkSmoothness),
        // mage hat (sombrero_mago.py): grey maps, tinted by rarity and seed (HeavyArmour.DyeHat); the metal's is silver
        new MaterialSpec("decor_sombrero_fieltro", 5f, 2.2f),
        new MaterialSpec("decor_sombrero_forro",   5f, 1.6f),
        new MaterialSpec("decor_sombrero_cinta",   1f, 1.3f),
        new MaterialSpec("decor_sombrero_costura", 1f, 1.6f, msKey: "decor_sombrero_fieltro"),
        new MaterialSpec("sombrero_metal",         2f, 2.0f, norKey: "acero"),
        // civil hats (sombreros_civiles.py): straw braid and red knit, coloured maps; the ribbon is dyed (GarmentStyles.WorkDye)
        new MaterialSpec("sombrero_paja",          5f, 1.0f),
        new MaterialSpec("sombrero_gorro",         5f, 1.0f),
        new MaterialSpec("sombrero_cinta_paja",    1f, 1.3f, mapsKey: "decor_sombrero_cinta"),
        // the woman brawler's Rare set (luchador_rara_hydrogen.py): baked crimson/ivory/gold/black maps, never tinted by DyeCrane
        new MaterialSpec("luchador_rara_chaqueta",      5f, 1.6f, twoSided: true, print: true),
        new MaterialSpec("luchador_rara_faja",          5f, 1.6f, twoSided: true, print: true),
        new MaterialSpec("luchador_rara_pano",          5f, 1.6f, twoSided: true, print: true),
        new MaterialSpec("luchador_rara_marfil",        5f, 1.6f, twoSided: true),
        new MaterialSpec("luchador_rara_costura",       5f, 1.6f, twoSided: true),
        new MaterialSpec("luchador_rara_calzon",        3f, 1.6f, twoSided: true),
        new MaterialSpec("luchador_rara_venda",         7f, 1.6f, twoSided: true),
        new MaterialSpec("luchador_rara_madera",        9f, 0.8f),
        new MaterialSpec("luchador_rara_paja",          9f, 2.2f),
        new MaterialSpec("luchador_rara_correa",        9f, 1.8f),
        new MaterialSpec("luchador_rara_cordon_oro",    9f, 1.8f, twoSided: true),
        new MaterialSpec("luchador_rara_cuello_plumas", 1f, 1.6f, twoSided: true),
        new MaterialSpec("luchador_rara_faja_plumas",   1f, 1.6f, twoSided: true),
        new MaterialSpec("luchador_rara_grulla_pecho",  1f, 1.6f, twoSided: true),
        new MaterialSpec("luchador_rara_pano_grulla",   1f, 1.6f, twoSided: true),
        // the woman brawler's set (luchador_grulla.py): grey maps dyed by seed and rarity (HeavyArmour.DyeCrane), embroidered ones with
        // a base per palette (_c1.._c3 in the same folder); the linens share theirs, their weave under the sheets' 2.6 (in raking light it
        // came out in patches on a big bust)
        new MaterialSpec("luchador_lino",          5f, 1.7f, twoSided: true),
        new MaterialSpec("luchador_pantalon",      3f, 1.8f, twoSided: true),
        new MaterialSpec("luchador_venda",         7f, 1.6f, twoSided: true),
        new MaterialSpec("luchador_madera",        9f, 0.8f),
        new MaterialSpec("luchador_paja",          9f, 2.6f),
        new MaterialSpec("luchador_cordon",        9f, 2.0f),
        new MaterialSpec("luchador_grulla",        1f, 1.6f, twoSided: true),
        new MaterialSpec("luchador_plumas_cuello", 1f, 1.6f, twoSided: true),
        new MaterialSpec("luchador_plumas_faja",   1f, 1.6f, twoSided: true),
        // the woman's plates (placas_caballero.py): grey maps dyed by rarity and seed (HeavyArmour.DyeKnight), one steel for all metals
        new MaterialSpec("placas_acero",  2f, 0.8f),
        new MaterialSpec("placas_malla", 15f, 1.0f, twoSided: true),
        new MaterialSpec("placas_cuero",  3f, 1.6f, twoSided: true),
        new MaterialSpec("placas_lienzo", 5f, 1.2f, twoSided: true),
        new MaterialSpec("placas_tela",   4f, 1.4f, twoSided: true),
        // the woman warrior's Rare mail set (guerrero_oso.py): grey maps tinted in HeavyArmour.WarriorMaterial; longer prefix first
        new MaterialSpec("guerrero_cuero_ribete",  3.0f, 1.4f, mapsKey: "placas_cuero"),
        new MaterialSpec("guerrero_cuero2",        3.0f, 1.9f, twoSided: true, mapsKey: "placas_cuero"),
        new MaterialSpec("guerrero_cuero",         3.0f, 1.9f, twoSided: true, mapsKey: "placas_cuero"),
        new MaterialSpec("guerrero_hierro_borde", 6.25f, 0.35f, mapsKey: "guerrero_hierro"),
        new MaterialSpec("guerrero_hierro",       6.25f, 0.45f),
        new MaterialSpec("guerrero_malla",        15.0f, 1.0f, twoSided: true, mapsKey: "placas_malla"),
        new MaterialSpec("guerrero_piel_base",     1.0f, 0.8f, twoSided: true),
        new MaterialSpec("guerrero_pelo",          1.0f, 0.8f, twoSided: true, alphaClip: 0.4f),
        new MaterialSpec("guerrero_acero_oscuro",  2.0f, 1.2f, mapsKey: "placas_acero"),
        // her FBX carry these names too (guerrero_pecho_oso_f, guerrero_piernas_oso_f); his own rows are MailManSpecs
        new MaterialSpec("guerrero_acolchado",     5.0f, 2.2f, twoSided: true, mapsKey: "luchador_lino"),
        new MaterialSpec("guerrero_lana_ribete",   3.0f, 2.0f, twoSided: true, mapsKey: "placas_tela"),
        new MaterialSpec("guerrero_lana",          3.0f, 2.0f, twoSided: true, mapsKey: "placas_tela"),
        // the woman's Common mage set (maga_comun.py): grey maps tinted in HeavyArmour.MageMaterial; longer prefix first
        new MaterialSpec("maga_comun_lino",     4.5f, 2.2f, twoSided: true, mapsKey: "luchador_lino"),
        new MaterialSpec("maga_comun_crema",    5.0f, 1.8f, twoSided: true, mapsKey: "luchador_lino"),
        new MaterialSpec("maga_comun_faja",     4.5f, 2.2f, twoSided: true, mapsKey: "luchador_lino"),
        new MaterialSpec("maga_comun_papel",    8.0f, 1.0f, mapsKey: "luchador_lino"),
        new MaterialSpec("maga_comun_lana",     2.5f, 2.2f, twoSided: true, mapsKey: "placas_tela"),
        new MaterialSpec("maga_comun_pespunte", 1.0f, 1.6f, twoSided: true),
        new MaterialSpec("maga_comun_cuero2",   3.0f, 1.9f, twoSided: true, mapsKey: "placas_cuero"),
        new MaterialSpec("maga_comun_cuero",    3.0f, 1.9f, twoSided: true, mapsKey: "placas_cuero"),
        new MaterialSpec("maga_comun_laton",    2.0f, 1.4f, mapsKey: "placas_acero"),
        new MaterialSpec("maga_comun_cristal",  2.0f, 0.8f),
        // the woman's Rare witch set (bruja_maga.py): pre-coloured maps (no Unity tint); longer prefix first
        new MaterialSpec("bruja_cuero_borde",   3.0f, 2.6f),
        new MaterialSpec("bruja_cuero2",        3.0f, 2.6f, twoSided: true),
        new MaterialSpec("bruja_cuero",         3.0f, 2.6f),
        new MaterialSpec("bruja_oro",           2.0f, 1.2f),
        new MaterialSpec("bruja_terciopelo",    4.0f, 1.5f, twoSided: true, print: true),
        new MaterialSpec("bruja_seda2",         5.0f, 2.4f, twoSided: true, print: true),
        new MaterialSpec("bruja_seda",          5.0f, 2.4f, twoSided: true),
        new MaterialSpec("bruja_forro",         5.0f, 2.4f, twoSided: true),
        new MaterialSpec("bruja_cristal",       2.0f, 0.2f),
        new MaterialSpec("bruja_corcho",        9.0f, 1.2f),
        new MaterialSpec("bruja_ribete",        1.0f, 1.6f, twoSided: true),
        new MaterialSpec("bruja_papel",         9.0f, 1.0f),
        new MaterialSpec("bruja_frasco0",       2.0f, 0.2f),
        new MaterialSpec("bruja_frasco1",       2.0f, 0.2f),
        new MaterialSpec("bruja_frasco2",       2.0f, 0.2f),
        new MaterialSpec("bruja_runas_mano",    1.0f, 1.6f),
        new MaterialSpec("bruja_runas",         1.0f, 1.6f),
        new MaterialSpec("bruja_cordon",        9.0f, 2.2f, twoSided: true),
        // the woman Marksman's Common archer set (arquera_comun.py): lino, lino2 and lana use shared grey maps tinted in HeavyArmour.ArcherMaterial;
        // ribete, cordon, cuero, cuero2 and hoja use their own coloured maps; longer prefix first
        new MaterialSpec("arquera_lino2",       4.5f, 2.2f, twoSided: true, mapsKey: "luchador_lino"),
        new MaterialSpec("arquera_lino",        4.5f, 2.2f, twoSided: true, mapsKey: "luchador_lino"),
        new MaterialSpec("arquera_lana",        2.5f, 2.2f, twoSided: true, mapsKey: "placas_tela"),
        new MaterialSpec("arquera_ribete",      1.0f, 1.6f, twoSided: true),
        new MaterialSpec("arquera_cordon",      6.5f, 1.8f, twoSided: true),
        new MaterialSpec("arquera_cuero2",      3.0f, 2.0f),
        new MaterialSpec("arquera_cuero",       3.0f, 2.0f),
        new MaterialSpec("arquera_hoja",        2.0f, 1.6f),
        new MaterialSpec("arquera_madera",      2.0f, 1.6f), // the circlet's beads (arquera_cabeza.py): own coloured 2K map
        // the woman Marksman's Uncommon archer set (arquera_poco.py): grey 2K maps tinted in HeavyArmour.ArcherUncommonMaterial;
        // gasa is semi-transparent (alpha channel baked in arquera_poco_gasa_base.png); longer prefix first
        new MaterialSpec("arquera_poco_lino2",  6.5f, 1.5f, twoSided: true),
        new MaterialSpec("arquera_poco_lino",   6.5f, 1.5f, twoSided: true),
        new MaterialSpec("arquera_poco_short",  6.5f, 1.5f, twoSided: true),
        new MaterialSpec("arquera_poco_capa2",  5.8f, 1.6f, twoSided: true),
        new MaterialSpec("arquera_poco_capa",   5.8f, 1.6f, twoSided: true),
        new MaterialSpec("arquera_poco_faja",   5.5f, 1.4f, twoSided: true),
        new MaterialSpec("arquera_poco_gasa",   2.5f, 1.1f, twoSided: true, transparent: true),
        // the woman Marksman's Rare archer set (arquera_rara.py): grey 2K silk maps tinted in HeavyArmour.ArcherRareMaterial; the silks carry the
        // seed's thread print (not the shorts); plata (silver-leaf embroidery) and escamas (brass pauldron) are pre-coloured; longer prefix first
        new MaterialSpec("arquera_rara_seda2",   4.2f, 0.3f, twoSided: true, print: true, smooth: ArcherSilkSmoothness),
        new MaterialSpec("arquera_rara_seda",    4.2f, 0.3f, twoSided: true, print: true, smooth: ArcherSilkSmoothness),
        new MaterialSpec("arquera_rara_capa2",   3.8f, 0.3f, twoSided: true, print: true, smooth: ArcherSilkSmoothness),
        new MaterialSpec("arquera_rara_capa",    3.8f, 0.3f, twoSided: true, print: true, smooth: ArcherSilkSmoothness),
        new MaterialSpec("arquera_rara_faja",    4.6f, 0.3f, twoSided: true, print: true, smooth: ArcherSilkSmoothness),
        new MaterialSpec("arquera_rara_short",   4.2f, 0.8f, twoSided: true),
        new MaterialSpec("arquera_rara_plata",   1.0f, 1.5f, twoSided: true),
        new MaterialSpec("arquera_rara_escamas", 4.0f, 0.6f),
        // the man Healer's Uncommon cloth set "del Peregrino" (peregrino_sanador*.py): pre-coloured maps, one dye per colour (sky, deep_blue, wine, teal).
        // Rep/nor follow the Blender fabrics (linen 9/1.1, satin 5/1.8, brown leather 3.5/1.1); the embroidered canvases (cenefa, muceta, estola,
        // pechera) are one-off bakes at rep 1. Longer prefix first.
        new MaterialSpec("peregrino_cuero_borde",       3.5f, 1.1f),
        new MaterialSpec("peregrino_cuero2",            3.5f, 1.1f),
        new MaterialSpec("peregrino_cuero",             3.5f, 1.1f),
        new MaterialSpec("peregrino_ribete_plata",      7.5f, 1.5f, twoSided: true),
        new MaterialSpec("peregrino_plata",             2.0f, 1.1f),
        new MaterialSpec("peregrino_muceta_cenefa",     1.0f, 1.5f, twoSided: true),
        new MaterialSpec("peregrino_muceta_emblema",    1.0f, 1.5f, twoSided: true),
        new MaterialSpec("peregrino_estola_emblema",    1.0f, 1.5f, twoSided: true),
        new MaterialSpec("peregrino_pechera",           1.0f, 1.5f, twoSided: true),
        new MaterialSpec("peregrino_cenefa_deep_blue",  1.0f, 1.5f, twoSided: true),
        new MaterialSpec("peregrino_cenefa_sky",        1.0f, 1.5f, twoSided: true),
        new MaterialSpec("peregrino_cenefa_teal",       1.0f, 1.5f, twoSided: true),
        new MaterialSpec("peregrino_cenefa_wine",       1.0f, 1.5f, twoSided: true),
        new MaterialSpec("peregrino_tela_deep_blue",    9.0f, 1.1f, twoSided: true),
        new MaterialSpec("peregrino_tela_sky",          9.0f, 1.1f, twoSided: true),
        new MaterialSpec("peregrino_tela_teal",         9.0f, 1.1f, twoSided: true),
        new MaterialSpec("peregrino_tela_wine",         9.0f, 1.1f, twoSided: true),
        new MaterialSpec("peregrino_vista_deep_blue",   9.0f, 1.1f, twoSided: true),
        new MaterialSpec("peregrino_vista_sky",         9.0f, 1.1f, twoSided: true),
        new MaterialSpec("peregrino_vista_teal",        9.0f, 1.1f, twoSided: true),
        new MaterialSpec("peregrino_vista_wine",        9.0f, 1.1f, twoSided: true),
        new MaterialSpec("peregrino_lino",              9.0f, 1.1f, twoSided: true),
        new MaterialSpec("peregrino_seda",              5.0f, 1.8f, twoSided: true),
        new MaterialSpec("peregrino_papel",             8.0f, 1.0f, twoSided: true),
        new MaterialSpec("peregrino_hoja",              8.0f, 0.8f, twoSided: true),
        new MaterialSpec("peregrino_cristal",           2.0f, 0.2f),
        // the man Healer's Rare cloth set "de la Custodia" (custodia_sanador_m.py): pre-coloured maps; accent and emblem per colour (sage, sky,
        // white_gold, wine); linen 9/1.1, gold cloth 5.5/1.8, white leather 6/0.65, crepe satin 5/1.8
        new MaterialSpec("custodia_cuero_borde",        6.0f, 0.65f),
        new MaterialSpec("custodia_cuero2",             6.0f, 0.65f),
        new MaterialSpec("custodia_cuero",              6.0f, 0.65f),
        new MaterialSpec("custodia_corselete",          6.0f, 0.65f),
        new MaterialSpec("custodia_ribete_oro",         5.5f, 1.8f, twoSided: true),
        new MaterialSpec("custodia_oro",                5.5f, 1.8f, twoSided: true),
        new MaterialSpec("custodia_acento_sage",        5.5f, 1.8f, twoSided: true),
        new MaterialSpec("custodia_acento_sky",         5.5f, 1.8f, twoSided: true),
        new MaterialSpec("custodia_acento_white_gold",  5.5f, 1.8f, twoSided: true),
        new MaterialSpec("custodia_acento_wine",        5.5f, 1.8f, twoSided: true),
        new MaterialSpec("custodia_emblema_sage",       1.0f, 1.5f, twoSided: true),
        new MaterialSpec("custodia_emblema_sky",        1.0f, 1.5f, twoSided: true),
        new MaterialSpec("custodia_emblema_white_gold", 1.0f, 1.5f, twoSided: true),
        new MaterialSpec("custodia_emblema_wine",       1.0f, 1.5f, twoSided: true),
        new MaterialSpec("custodia_lino_vista",         9.0f, 1.1f, twoSided: true),
        new MaterialSpec("custodia_lino",               9.0f, 1.1f, twoSided: true),
        new MaterialSpec("custodia_seda",               5.0f, 1.8f, twoSided: true),
        new MaterialSpec("custodia_papel",              8.0f, 1.0f, twoSided: true),
        new MaterialSpec("custodia_cristal",            2.0f, 0.2f),
        // the woman Healer's Peregrino and Custodia (peregrino_sanador.py, custodia_sanador.py) reuse the man's materials and add a few: the book's leather, the brass,
        // the silk glove and the small emblems (rep/nor guessed from the nearest fabric: leather 3.5/1.8 as the book's nor, brass 2/1.3 as its Blender nor, silk 5/1.8).
        new MaterialSpec("peregrino_libro",              3.5f, 1.8f),
        new MaterialSpec("custodia_libro",               3.5f, 1.8f),
        new MaterialSpec("custodia_laton",               2.0f, 1.3f),
        new MaterialSpec("custodia_guante",              5.0f, 1.8f, twoSided: true),
        new MaterialSpec("custodia_emblema_chico_sage",       1.0f, 1.5f, twoSided: true),
        new MaterialSpec("custodia_emblema_chico_sky",        1.0f, 1.5f, twoSided: true),
        new MaterialSpec("custodia_emblema_chico_white_gold", 1.0f, 1.5f, twoSided: true),
        new MaterialSpec("custodia_emblema_chico_wine",       1.0f, 1.5f, twoSided: true),
        // wool twill (FABRICS["sarga"]): roughness-only denim scan, the tint comes from the skirt's colour
        new MaterialSpec("decor_borde_sarga", 2.5f, 1.4f, twoSided: true),
        new MaterialSpec("decor_sarga",       2.5f, 1.4f, twoSided: true),
        // school uniform (uniforme_arriba.py, uniforme_falda_f.py, uniforme_pantalon_m.py, uniforme_zapatos.py): colour baked into each base map
        new MaterialSpec("uniforme_chaleco_rib",    6f, 1.0f),
        new MaterialSpec("uniforme_chaleco",        6f, 1.0f),
        new MaterialSpec("uniforme_camisa",         5f, 1.0f),
        new MaterialSpec("uniforme_mono",           6f, 1.3f),
        new MaterialSpec("uniforme_falda",          1f, 1.0f, twoSided: true), // pleats' own shading drawn in the map: UVs per pleat
        new MaterialSpec("uniforme_pantalon",     2.5f, 1.0f),
        new MaterialSpec("uniforme_zapatos_suela",  4f, 1.0f),
        new MaterialSpec("uniforme_zapatos",        4f, 1.0f),
        // errand bandits (bandido.py): linen near white, dyed by seed (BanditClothes); the hood and its cape show both sides
        new MaterialSpec("bandido_capucha_ribete", 9f, 1.1f, twoSided: true),
        new MaterialSpec("bandido_capucha_forro",  9f, 1.1f, twoSided: true),
        new MaterialSpec("bandido_capucha",        9f, 1.1f, twoSided: true),
        new MaterialSpec("bandido_panuelo",        9f, 1.1f, twoSided: true),
        new MaterialSpec("bandido_mascara",        9f, 1.1f, twoSided: true),
        // work tunic (ropa_tunica.py): tileable grey linen, dyed
        new MaterialSpec("ropa_tunica_trabajo",     5f, 1.2f, twoSided: true),
        // basic clothes (ropa_basica.py): grey maps dyed by GarmentStyles.WorkDye; the soles and the doublet's trim keep their colour
        new MaterialSpec("ropa_camisa_lino",    5f, 1.3f),
        new MaterialSpec("ropa_jubon_ribete",   6f, 1.0f),
        new MaterialSpec("ropa_jubon",          4f, 1.2f),
        new MaterialSpec("ropa_pantalon_civil", 4f, 1.1f),
        new MaterialSpec("ropa_botas_suela",    4f, 1.0f),
        new MaterialSpec("ropa_botas",          4f, 1.0f),
        new MaterialSpec("ropa_guantes",        7f, 0.8f),
        // swimsuits (banador_f.py): fine knit, colour baked into each base map; one layer of cloth
        new MaterialSpec("banador_azul",   14f, 0.9f, twoSided: true),
        new MaterialSpec("banador_blanco", 14f, 0.9f, twoSided: true),
        new MaterialSpec("banador_parche_borde", 14f, 0.9f, twoSided: true), // before banador_parche (prefix match)
        new MaterialSpec("banador_parche", 14f, 0.9f, twoSided: true),
        new MaterialSpec("banador_marino", 14f, 0.9f, twoSided: true),
        new MaterialSpec("banador_real",   14f, 0.9f, twoSided: true),
        new MaterialSpec("banador_rojo",   14f, 0.9f, twoSided: true),
        new MaterialSpec("banador_ribete_blanco", 14f, 0.9f, twoSided: true),
        new MaterialSpec("banador_ribete_rojo",   14f, 0.9f, twoSided: true),
        // corset and bustier (banador_f.py): the long skirts' satin scan, colour baked into each base map
        new MaterialSpec("corse_ribete_negro", 3f, 0.8f, twoSided: true),
        new MaterialSpec("corse_ribete_vino",  3f, 0.8f, twoSided: true),
        new MaterialSpec("corse_negro",        3f, 0.8f, twoSided: true),
        new MaterialSpec("corse_vino",         3f, 0.8f, twoSided: true),
        // bust binding (femenina_venda.py): white linen with its own baked base, never tinted
        new MaterialSpec("decor_borde_venda", 4f, 0.6f, twoSided: true),
        new MaterialSpec("decor_borde", 4f, 0.6f, twoSided: true),
        new MaterialSpec("decor",       4f, 0.6f, twoSided: true),
    };

    // His mail set (malla_oso_m.py, FBX malla_*_oso_s<k>_m): her material names, his own baked-colour maps (malla_oso_m_*, copied from
    // herramientas/blender/salida/Armaduras/malla_oso_m/texturas), so HeavyArmour.WarriorMaterial leaves his alone. Longer prefix first.
    static readonly MaterialSpec[] MailManSpecs =
    {
        new MaterialSpec("guerrero_cuero_ribete", 3.0f, 1.4f, smooth: BakedLeatherSheen, lift: BakedLeatherLift, mapsKey: "malla_oso_m_cuero_ribete"),
        new MaterialSpec("guerrero_cuero2",       3.0f, 1.9f, twoSided: true, smooth: BakedLeatherSheen, lift: BakedLeatherLift, mapsKey: "malla_oso_m_cuero2"),
        new MaterialSpec("guerrero_cuero",        3.0f, 1.9f, twoSided: true, smooth: BakedLeatherSheen, lift: BakedLeatherLift, mapsKey: "malla_oso_m_cuero"),
        new MaterialSpec("guerrero_hierro",      6.25f, 0.45f, lift: 1.5f, mapsKey: "malla_oso_m_hierro"),
        new MaterialSpec("guerrero_malla",       10.0f, 1.7f, twoSided: true, lift: 1.25f, mapsKey: "malla_oso_m_anillos6"), // RINGS rep, nor; 1.5 read chrome
        new MaterialSpec("guerrero_acolchado",    5.0f, 2.2f, twoSided: true, lift: 1.8f, mapsKey: "malla_oso_m_acolchado"),
        new MaterialSpec("guerrero_lana_ribete",  3.0f, 2.0f, twoSided: true, mapsKey: "malla_oso_m_lana_ribete"),
        new MaterialSpec("guerrero_lana",         3.0f, 2.0f, twoSided: true, lift: 1.6f, mapsKey: "malla_oso_m_lana"),
    };

    static string NormalizePath(string path) =>
        string.IsNullOrEmpty(path) ? string.Empty : path.Replace('\\', '/');

    static bool IsArmourModel(string path)
    {
        string normalized = NormalizePath(path);
        return normalized.StartsWith(ArmadurasRoot, StringComparison.OrdinalIgnoreCase) &&
               normalized.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsArmourTexture(string path)
    {
        string normalized = NormalizePath(path);
        return normalized.StartsWith(TexturasRoot, StringComparison.OrdinalIgnoreCase);
    }

    public override uint GetVersion() => ImporterVersion;
    // Run after URP's FBX material-description preprocessor, which otherwise re-applies the FBX emission on top of ours.
    public override int GetPostprocessOrder() => PostprocessOrder;

    // Cloth that copies the body's bust and nipple keys gets their normals from the real shape, like the body (else the
    // toon light draws a ragged disc round each nipple, HumanModelImport.FixBustNormals).
    void OnPostprocessModel(GameObject model)
    {
        if (!IsArmourModel(assetPath)) return;
        bool swimsuit = System.IO.Path.GetFileName(assetPath).StartsWith("banador_", StringComparison.OrdinalIgnoreCase);
        bool archerRare = System.IO.Path.GetFileName(assetPath).StartsWith("arquera_rara_", StringComparison.OrdinalIgnoreCase); // same ragged bust-key normals on the cloth
        string fileName = Path.GetFileName(assetPath);
        bool keepFaceKeys = IsHeadOrFaceArmour(fileName);
        foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (smr.sharedMesh == null) continue;
            if (swimsuit || archerRare) HumanModelImport.FixBustNormals(smr.sharedMesh);
            PruneBlendShapes(smr.sharedMesh, keepBustNormals: swimsuit || archerRare, keepFaceKeys: keepFaceKeys);
            var mats = smr.sharedMaterials;
            var printed = new bool[mats.Length];
            bool any = false;
            for (int i = 0; i < mats.Length; i++) any |= printed[i] = mats[i] != null && TryMatchSpec(mats[i].name, out var spec) && spec.Print;
            if (any) ArmourPrintUv.Layout(smr.sharedMesh, printed, model.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix);
        }
    }

    // Facial/expression keys that never belong on body armour meshes (exported from VRoid/base bodies).
    static bool IsUnusedFaceBlendShape(string name)
    {
        if (string.IsNullOrEmpty(name)) return true;
        if (name.StartsWith("Fcl_", StringComparison.OrdinalIgnoreCase)) return true;
        if (name.StartsWith("Blink", StringComparison.OrdinalIgnoreCase)) return true;
        switch (name)
        {
            case "Neutral":
            case "Angry":
            case "Fun":
            case "Joy":
            case "Sorrow":
            case "Surprised":
            case "A":
            case "I":
            case "U":
            case "E":
            case "O":
            case "EyeExtra_On":
            case "Jaw_Wide":
            case "Chin_Long":
            case "Eyes_Big":
            case "Nose_Big":
            case "Nose_Small":
            case "Face_Round":
                return true;
            default:
                return false;
        }
    }

    static bool IsBustOrNippleKey(string name) =>
        !string.IsNullOrEmpty(name) &&
        (name.StartsWith("Bust", StringComparison.OrdinalIgnoreCase) ||
         name.StartsWith("Pezon", StringComparison.OrdinalIgnoreCase));

    static bool IsHeadOrFaceArmour(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return false;
        string lower = fileName.ToLowerInvariant();
        return lower.Contains("mascara") || lower.Contains("panuelo") || lower.Contains("casco")
            || lower.Contains("yelmo") || lower.Contains("capucha") || lower.Contains("cabeza")
            || lower.Contains("sombrero");
    }

    // Strips unused facial blend shapes and zeroes sub-0.1mm position deltas (plus unnecessary normal/tangent deltas)
    // so Unity serializes BlendShapeData sparsely instead of storing every vertex of every shape.
    static void PruneBlendShapes(Mesh mesh, bool keepBustNormals, bool keepFaceKeys)
    {
        int count = mesh.blendShapeCount;
        int vertCount = mesh.vertexCount;
        if (count == 0 || vertCount == 0) return;

        var kept = new System.Collections.Generic.List<(string name, float weight, Vector3[] dv, Vector3[] dn, Vector3[] dt)>(count);
        for (int k = 0; k < count; k++)
        {
            string name = mesh.GetBlendShapeName(k);
            if (!keepFaceKeys && IsUnusedFaceBlendShape(name)) continue;

            int frames = mesh.GetBlendShapeFrameCount(k);
            if (frames <= 0) continue;
            for (int f = 0; f < frames; f++)
            {
                float weight = mesh.GetBlendShapeFrameWeight(k, f);
                var dv = new Vector3[vertCount];
                var dn = new Vector3[vertCount];
                var dt = new Vector3[vertCount];
                mesh.GetBlendShapeFrameVertices(k, f, dv, dn, dt);

                bool keepNT = keepBustNormals && IsBustOrNippleKey(name);
                bool anyMoved = false;
                for (int i = 0; i < vertCount; i++)
                {
                    if (dv[i].sqrMagnitude > BlendShapePosEpsilonSq)
                    {
                        anyMoved = true;
                        if (!keepNT)
                        {
                            dn[i] = Vector3.zero;
                            dt[i] = Vector3.zero;
                        }
                    }
                    else
                    {
                        dv[i] = Vector3.zero;
                        dn[i] = Vector3.zero;
                        dt[i] = Vector3.zero;
                    }
                }
                if (anyMoved)
                    kept.Add((name, weight, dv, keepNT ? dn : null, keepNT ? dt : null));
            }
        }

        mesh.ClearBlendShapes();
        for (int i = 0; i < kept.Count; i++)
        {
            var entry = kept[i];
            mesh.AddBlendShapeFrame(entry.name, entry.weight, entry.dv, entry.dn, entry.dt);
        }
    }

    void OnPreprocessModel()
    {
        if (!IsArmourModel(assetPath)) return;

        var importer = (ModelImporter)assetImporter;
        string fileName = Path.GetFileName(assetPath);
        bool keepBustNormals = fileName.StartsWith("banador_", StringComparison.OrdinalIgnoreCase)
            || fileName.StartsWith("arquera_rara_", StringComparison.OrdinalIgnoreCase);
        importer.bakeAxisConversion = true;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importBlendShapes = true;
        importer.importBlendShapeNormals = keepBustNormals ? ModelImporterNormals.Calculate : ModelImporterNormals.None;
        // Any compression rounds bone weights to 1/31: a garment then follows the arm 3 to 6 % where the skin under it does 1 %,
        // and with the arms down the skin comes through (the uniform, 2026-12-27).
        // Boots, gloves and rigid pieces keep it: with none compressed the build's resources.assets passes 4 GB, more than Unity reads.
        importer.meshCompression = Compressed.IsMatch(fileName) ? ModelImporterMeshCompression.Low : ModelImporterMeshCompression.Off;
        importer.isReadable = true; // Cloth vertex-colour lookup and blend-shape sync need mesh access
        importer.importAnimation = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
    }

    void OnPreprocessTexture()
    {
        if (!IsArmourTexture(assetPath)) return;

        var importer = (TextureImporter)assetImporter;
        string stem = Path.GetFileNameWithoutExtension(assetPath);
        if (stem.EndsWith("_nor", StringComparison.OrdinalIgnoreCase))
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.maxTextureSize = ArmourBaseNorMaxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = false; // never Crunch tangent-space normal maps
        }
        else if (stem.EndsWith("_ms", StringComparison.OrdinalIgnoreCase))
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.maxTextureSize = ArmourMaskMaxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = false; // keep metallic/smoothness channels clean
        }
        else if (stem.EndsWith("_mask", StringComparison.OrdinalIgnoreCase)) // print motif (herramientas/estampados.py): data, one channel
        {
            importer.textureType = TextureImporterType.SingleChannel;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.singleChannelComponent = TextureImporterSingleChannelComponent.Red; // the shader reads .r (Alpha8 read 0)
            importer.SetTextureSettings(settings);
            importer.sRGBTexture = false;
            importer.crunchedCompression = false;
        }
        else if (stem.EndsWith("_base", StringComparison.OrdinalIgnoreCase))
        {
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.maxTextureSize = ArmourBaseNorMaxSize;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = true;
            importer.compressionQuality = AlbedoCrunchQuality;
        }

        importer.wrapMode = TextureWrapMode.Repeat;
        importer.mipmapEnabled = true;
    }

    void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] animations)
    {
        if (!IsArmourModel(assetPath)) return;

        string matName = !string.IsNullOrEmpty(description.materialName) ? description.materialName : material.name;
        if (!TryMatchSpec(matName, out var spec, assetPath))
        {
            Debug.LogWarning($"ArmourImport: unrecognised material name '{matName}' on '{assetPath}'.");
            return;
        }

        var shader = Shader.Find(LitShaderName);
        if (shader == null)
        {
            Debug.LogWarning($"ArmourImport: shader '{LitShaderName}' not found.");
            return;
        }
        if ((spec.Key.StartsWith(LeatherSets, StringComparison.Ordinal) || spec.Key.StartsWith(BrawlerSets, StringComparison.Ordinal)
            || spec.Key.StartsWith(KnightSets, StringComparison.Ordinal) || spec.Key.StartsWith(WarriorSets, StringComparison.Ordinal)
            || spec.Key.StartsWith(MageSets, StringComparison.Ordinal) || spec.Key.StartsWith(WitchSets, StringComparison.Ordinal)
            || spec.Key.StartsWith(ArcherSets, StringComparison.Ordinal) || spec.Key.StartsWith(BanditSets, StringComparison.Ordinal)
            || spec.Key.StartsWith(PilgrimSets, StringComparison.Ordinal) || spec.Key.StartsWith(CustodySets, StringComparison.Ordinal)) && spec.TwoSided) // sheets whose backs show: their backs' own normals
        {
            string path = spec.Print ? PrintShaderPath : TwoSidedShaderPath;
            context.DependsOnSourceAsset(path);
            shader = AssetDatabase.LoadAssetAtPath<Shader>(path) ?? shader;
        }
        material.shader = shader;

        string basePath = MapPath(spec.BaseKey + "_base");
        string msPath = MapPath(spec.MsKey + "_ms");
        string norPath = MapPath(spec.NorKey + "_nor");

        context.DependsOnSourceAsset(basePath);
        context.DependsOnSourceAsset(msPath);
        context.DependsOnSourceAsset(norPath);

        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
        var msTex = AssetDatabase.LoadAssetAtPath<Texture2D>(msPath);
        var norTex = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);

        var tileScale = new Vector2(spec.Rep, spec.Rep);
        material.SetTexture("_BaseMap", baseTex);
        material.SetTexture("_MainTex", baseTex);
        var lift = new Color(spec.Lift, spec.Lift, spec.Lift, 1f);
        material.SetColor("_BaseColor", lift);
        material.SetColor("_Color", lift);
        material.SetTextureScale("_BaseMap", tileScale);
        material.SetTextureScale("_MainTex", tileScale);

        material.SetTexture("_MetallicGlossMap", msTex);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.SetFloat("_Metallic", FullMetallic);
        material.SetFloat("_Smoothness", FullSmoothness * spec.Smooth);
        material.SetFloat("_SmoothnessTextureChannel", MetallicAlphaChannel);

        material.SetTexture("_BumpMap", norTex);
        material.EnableKeyword("_NORMALMAP");
        material.SetFloat("_BumpScale", spec.Nor);

        // No emission: the Blender kit used 0.1 on cuero and tela, but URP leaves _EMISSION off on these imported
        // materials anyway, and on the light decor linen it washed out the tint.
        material.SetColor("_EmissionColor", Color.black);
        material.DisableKeyword("_EMISSION");
        if (spec.Glow.maxColorComponent > 0f)
        {
            material.SetColor("_EmissionColor", spec.Glow);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        if (spec.TwoSided)
        {
            material.SetFloat("_Cull", CullBothSides);
            material.doubleSidedGI = true;
        }
        if (spec.AlphaClip > 0f)
        {
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", spec.AlphaClip);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        else if (spec.Transparent)
        {
            material.SetFloat("_Surface", SurfaceTypeTransparent);
            material.SetFloat("_Blend", BlendModeAlpha);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
        }
    }

    System.Collections.Generic.Dictionary<string, string> sharedMaps; // map name -> the file that holds it; one importer per asset, so never stale

    // The material's own file when it has one, else the one it shares.
    string MapPath(string map)
    {
        string own = $"{TexturasRoot}{map}.png";
        context.DependsOnSourceAsset(own); // also when it is missing: adding it later reimports the model
        if (File.Exists(own)) return own;
        sharedMaps ??= ReadSharedMaps();
        return sharedMaps.TryGetValue(map, out string kept) ? $"{TexturasRoot}{kept}.png" : own;
    }

    static System.Collections.Generic.Dictionary<string, string> ReadSharedMaps()
    {
        var shared = new System.Collections.Generic.Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string line in File.ReadAllLines(SharedMapsPath))
        {
            int colon = line.IndexOf(':');
            if (colon < 0 || line[0] == '#') continue;
            foreach (string name in line.Substring(colon + 1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                shared[name] = line.Substring(0, colon);
        }
        return shared;
    }

    static bool TryMatchSpec(string materialName, out MaterialSpec matched, string modelPath = null)
    {
        string file = Path.GetFileName(modelPath ?? string.Empty);
        bool mailMan = file.StartsWith("malla_", StringComparison.OrdinalIgnoreCase) && file.Contains("_oso_s");
        return (mailMan && TryMatchSpec(MailManSpecs, materialName, out matched)) || TryMatchSpec(MaterialSpecs, materialName, out matched);
    }

    static bool TryMatchSpec(MaterialSpec[] specs, string materialName, out MaterialSpec matched)
    {
        if (!string.IsNullOrEmpty(materialName))
        {
            for (int i = 0; i < specs.Length; i++)
            {
                if (materialName.StartsWith(specs[i].Key, StringComparison.OrdinalIgnoreCase))
                {
                    matched = specs[i];
                    return true;
                }
            }
        }
        matched = default;
        return false;
    }
}
