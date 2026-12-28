using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// What a garment's own colour and seed change on its 3D piece (author, 2026-12-28): the colour is chosen by who sews it; the seed
// gives the details: how worn it is, how coarse its weave and the tone of its trims. Never the material. Seed 0 is the plain piece.
public static partial class GarmentStyles
{
    public const float SeedTone = 0.14f;                         // the cloth, lighter or darker
    public const float WornFade = 0.18f, WornSmooth = 0.6f;      // the most worn: paler and rougher
    public const float WornBump = 0.8f;                          // and its weave more marked
    static readonly float[] Weaves = { 1f, 0.7f, 1.5f };         // tiling of the cloth's maps: as modelled, coarse, fine
    const string KnightCloth = "placas_tela";
    static readonly Color Undyed = UnityEngine.Color.white;

    static readonly Color[] LeatherTrims = { new Color(0.40f, 0.25f, 0.14f), new Color(0.16f, 0.10f, 0.07f), new Color(0.58f, 0.42f, 0.26f), new Color(0.32f, 0.12f, 0.08f) };
    static readonly Color[] RibbonTrims = { new Color(0.61f, 0.07f, 0.09f), new Color(0.12f, 0.30f, 0.20f), new Color(0.72f, 0.54f, 0.16f), new Color(0.30f, 0.34f, 0.55f) };
    static readonly Color[] StrawTones = { new Color(0.73f, 0.61f, 0.35f), new Color(0.80f, 0.72f, 0.50f), new Color(0.56f, 0.43f, 0.22f) };

    // How one material of the piece looks. Dye multiplies its map; Smooth and Bump multiply its own; Weave is its tiling.
    public readonly struct Part
    {
        public readonly string Material;
        public readonly Color Dye;
        public readonly float Smooth, Bump, Weave;

        public Part(string material, Color dye, float smooth = 1f, float bump = 1f, float weave = 1f) => (Material, Dye, Smooth, Bump, Weave) = (material, dye, smooth, bump, weave);
    }

    // The mean colour of each piece's cloth map (measured on the PNGs) and its trim: its material, its map's mean and its tones.
    static (string Cloth, Color Map, string Trim, Color TrimMap, Color[] Tones) PartsOf(string piece) => piece switch
    {
        LinenShirt => ("ropa_camisa_lino", Grey(0.86f), "cuero_ropa", LeatherTrims[0], LeatherTrims),
        Doublet => ("ropa_jubon", Grey(0.78f), "ropa_jubon_ribete", new Color(0.23f, 0.14f, 0.08f), LeatherTrims),
        "tunica_trabajo" => ("ropa_tunica_trabajo", Grey(0.80f), "cuero_ropa", LeatherTrims[0], LeatherTrims),
        "uniforme_arriba" => ("uniforme_chaleco", new Color(0.11f, 0.12f, 0.23f), "uniforme_mono", RibbonTrims[0], RibbonTrims),
        CivilTrousers => ("ropa_pantalon_civil", Grey(0.74f), null, default, null),
        "uniforme_pantalon" or "pantalon_corto" => ("uniforme_pantalon", new Color(0.18f, 0.19f, 0.22f), null, default, null),
        "uniforme_falda" => ("uniforme_falda", new Color(0.11f, 0.12f, 0.24f), null, default, null),
        HeavyArmour.KnightSkirtPiece => (KnightCloth, Grey(0.72f), null, default, null),
        CivilBoots => ("ropa_botas", Grey(0.69f), "ropa_botas_suela", new Color(0.09f, 0.06f, 0.05f), LeatherTrims),
        "uniforme_zapatos" => ("uniforme_zapatos", new Color(0.17f, 0.09f, 0.05f), null, default, null),
        CivilGloves => ("ropa_guantes", Grey(0.73f), null, default, null),
        HeavyArmour.StrawHatPiece => ("sombrero_cinta_paja", Grey(0.58f), "sombrero_paja", StrawTones[0], StrawTones),
        HeavyArmour.KnitCapPiece => ("sombrero_gorro", new Color(0.55f, 0.10f, 0.10f), null, default, null),
        _ => default,
    };

    static Color Grey(float v) => new Color(v, v, v);
    static Color Over(Color c, Color map) => new Color(c.r / map.r, c.g / map.g, c.b / map.b, 1f);

    // The parts of a worn civil garment to dye, in order (a trim's name may begin with its cloth's). Empty: the piece as modelled.
    public static List<Part> Parts(GearItem item, bool female)
    {
        var parts = new List<Part>();
        var (cloth, map, trim, trimMap, tones) = PartsOf(Piece(item.Slot, item.Style, female));
        var work = WorkDye(item.Slot, item.Style);
        if (cloth == null || (cloth == KnightCloth && item.Tint == 0)) return parts; // the Knight's skirt has its own seeded cloths
        var dye = item.Tint != 0 ? Over(StockingGear.Unpack(item.Tint), map) : work?.Dye ?? Undyed;
        if (item.Seed == 0)
        {
            if (item.Tint != 0 || work != null) parts.Add(new Part(cloth, dye));
            return parts;
        }
        var rng = new System.Random(item.Seed);
        float tone = 1f + ((float)rng.NextDouble() * 2f - 1f) * SeedTone, worn = (float)rng.NextDouble(), weave = Weaves[rng.Next(Weaves.Length)];
        int trimTone = tones == null ? 0 : rng.Next(tones.Length);
        dye = Opaque(UnityEngine.Color.Lerp(dye * tone, Over(Grey(0.75f), map), worn * WornFade));
        parts.Add(new Part(cloth, dye, 1f - worn * (1f - WornSmooth), 1f + worn * WornBump, weave));
        if (trim != null) parts.Add(new Part(trim, Over(tones[trimTone], trimMap)));
        return parts;
    }

    static Color Opaque(Color c) => new Color(c.r, c.g, c.b, 1f);
}
