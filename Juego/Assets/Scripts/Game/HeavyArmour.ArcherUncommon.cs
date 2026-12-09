using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The woman Marksman's Uncommon elven archer cloth set (herramientas/blender/arquera_poco.py): 8 chest variants
// (arquera_poco_pecho_s0..s7_f), 8 skirt+shorts+sash legs variants (arquera_poco_piernas_s0..s7_f), tooled leaf bracers
// (arquera_poco_brazales_f), and laced leather boots with leaf cuff (arquera_poco_botas_f), as plain skinned meshes
// with bone weights and shape keys (including Sentada on hanging legs skirts and laced/veil chests). What hangs free (libre > 0) moves on a Unity Cloth, as in the Common set (HeavyArmour.Archer.cs).
// Head slot reuses Common heads (arquera_cabeza_s0..s3_f).
public sealed partial class HeavyArmour
{
    public const string ArcherUncommonTopPrefix = "arquera_poco_pecho_s",
        ArcherUncommonLegsPrefix = "arquera_poco_piernas_s",
        ArcherUncommonBracers = "arquera_poco_brazales",
        ArcherUncommonBoots = "arquera_poco_botas";
    const string ArcherUncommonPrefix = "arquera_poco_";
    public const int ArcherUncommonVariantCount = 8;

    const float ArcherUncommonSole = ArcherSole; // m the boot heel reaches under the bare foot (arquera_poco.py BOOT_HEEL = -0.0220)
    const float HexChannelScale = 255f;
    const float OpaqueBaseAlpha = 1f;

    // Uncommon-only material slot names from arquera_poco.py (ordered longest prefix first when matching).
    // Shared rank-kept materials (arquera_ribete, arquera_cordon, arquera_cuero, arquera_cuero2, arquera_hoja) carry
    // pre-coloured maps and are returned untouched.
    public const string ArcherUncommonMatLinen2 = "arquera_poco_lino2",
        ArcherUncommonMatLinen = "arquera_poco_lino",
        ArcherUncommonMatCape2 = "arquera_poco_capa2",
        ArcherUncommonMatCape = "arquera_poco_capa",
        ArcherUncommonMatShorts = "arquera_poco_short",
        ArcherUncommonMatGauze = "arquera_poco_gasa",
        ArcherUncommonMatSash = "arquera_poco_faja";

    public static bool IsArcherUncommon(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherUncommonPrefix, StringComparison.Ordinal);
    public static bool IsArcherUncommonTop(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherUncommonTopPrefix, StringComparison.Ordinal);
    public static bool IsArcherUncommonLegs(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherUncommonLegsPrefix, StringComparison.Ordinal);
    public static bool IsArcherUncommonBracers(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherUncommonBracers, StringComparison.Ordinal);
    public static bool IsArcherUncommonBoots(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherUncommonBoots, StringComparison.Ordinal);

    public static int ArcherUncommonVariantOf(int seed) => ((seed % ArcherUncommonVariantCount) + ArcherUncommonVariantCount) % ArcherUncommonVariantCount;

    static string[] ArcherUncommonPieces(GearItem piece) => piece.Slot switch
    {
        GearSlot.Chest => new[] { ArcherUncommonTopPrefix + ArcherUncommonVariantOf(piece.Seed) },
        GearSlot.Hands => new[] { ArcherUncommonBracers },
        GearSlot.Legs => new[] { ArcherUncommonLegsPrefix + ArcherUncommonVariantOf(piece.Seed) },
        GearSlot.Feet => new[] { ArcherUncommonBoots },
        GearSlot.Head => new[] { ArcherHeadPrefix + ArcherHeadShape(piece) },
        _ => Array.Empty<string>(),
    };

    // ---------- Colours ----------

    readonly struct ArcherUncommonPalette
    {
        public readonly Color Cloth, ClothDark, Cape, CapeDark, Sash, Gauze;

        public ArcherUncommonPalette(Color cloth, Color clothDark, Color cape, Color capeDark, Color sash, Color gauze)
        {
            Cloth = cloth;
            ClothDark = clothDark;
            Cape = cape;
            CapeDark = capeDark;
            Sash = sash;
            Gauze = gauze;
        }
    }

    static Color HexColor(byte r, byte g, byte b) => new Color(r / HexChannelScale, g / HexChannelScale, b / HexChannelScale);

    // Five palettes matching arquera_poco.py PALS (0..4): leaf, teal, moss, rust, pale.
    static readonly ArcherUncommonPalette[] ArcherUncommonPalettes =
    {
        new ArcherUncommonPalette(HexColor(0x4f, 0x70, 0x44), HexColor(0x36, 0x52, 0x2f), HexColor(0x5f, 0x7a, 0x48), HexColor(0x42, 0x5a, 0x32), HexColor(0x8a, 0x6a, 0x3a), HexColor(0xcf, 0xe0, 0xc2)),
        new ArcherUncommonPalette(HexColor(0x2f, 0x5a, 0x52), HexColor(0x20, 0x40, 0x3a), HexColor(0x3e, 0x66, 0x58), HexColor(0x2a, 0x4a, 0x40), HexColor(0x5a, 0x3a, 0x5e), HexColor(0xcd, 0xe3, 0xdc)),
        new ArcherUncommonPalette(HexColor(0x5e, 0x70, 0x46), HexColor(0x43, 0x52, 0x34), HexColor(0x5f, 0x7a, 0x48), HexColor(0x42, 0x5a, 0x32), HexColor(0xb0, 0x60, 0x3a), HexColor(0xcf, 0xe0, 0xc2)),
        new ArcherUncommonPalette(HexColor(0x8a, 0x4a, 0x2a), HexColor(0x6a, 0x36, 0x1e), HexColor(0x9a, 0x6a, 0x36), HexColor(0x6e, 0x4a, 0x24), HexColor(0xc9, 0x8a, 0x2e), HexColor(0xea, 0xd8, 0xb8)),
        new ArcherUncommonPalette(HexColor(0xe6, 0xea, 0xd8), HexColor(0xb8, 0xc4, 0xa0), HexColor(0xcf, 0xe0, 0xc2), HexColor(0x9f, 0xb4, 0x90), HexColor(0x6e, 0x8a, 0x50), HexColor(0xe4, 0xef, 0xd8)),
    };

    // Fixed dark linen shorts colour (arquera_poco.py SHORTS_COL = #2c3624), stored as a grey map in texturas.
    static readonly Color ArcherUncommonShortsColor = HexColor(0x2c, 0x36, 0x24);
    const float ArcherUncommonMapGrey = ArcherMapGrey; // grey 2K maps' colour level (arquera_poco.py GREY = 0.50 -> 0.73 sRGB)

    public static int ArcherUncommonPaletteIndexOf(int seed) =>
        ((seed % ArcherUncommonPalettes.Length) + ArcherUncommonPalettes.Length) % ArcherUncommonPalettes.Length;

    static readonly Dictionary<(Material mat, int palIdx), Material> ArcherUncommonMaterials = new Dictionary<(Material, int), Material>();

    static Material ArcherUncommonMaterial(Material m, int seed)
    {
        if (m == null) return null;
        int palIdx = ArcherUncommonPaletteIndexOf(seed);
        if (ArcherUncommonMaterials.TryGetValue((m, palIdx), out var dyed) && dyed != null) return dyed;
        string n = m.name;
        var pal = ArcherUncommonPalettes[palIdx];

        Color? target =
            n.StartsWith(ArcherUncommonMatLinen2, StringComparison.OrdinalIgnoreCase) ? pal.ClothDark :
            n.StartsWith(ArcherUncommonMatLinen, StringComparison.OrdinalIgnoreCase) ? pal.Cloth :
            n.StartsWith(ArcherUncommonMatCape2, StringComparison.OrdinalIgnoreCase) ? pal.CapeDark :
            n.StartsWith(ArcherUncommonMatCape, StringComparison.OrdinalIgnoreCase) ? pal.Cape :
            n.StartsWith(ArcherUncommonMatShorts, StringComparison.OrdinalIgnoreCase) ? ArcherUncommonShortsColor :
            n.StartsWith(ArcherUncommonMatSash, StringComparison.OrdinalIgnoreCase) ? pal.Sash :
            n.StartsWith(ArcherUncommonMatGauze, StringComparison.OrdinalIgnoreCase) ? pal.Gauze :
            (Color?)null;

        if (!target.HasValue) return m;

        Color d = Over(target.Value, ArcherUncommonMapGrey);
        float alpha = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId).a : OpaqueBaseAlpha;
        dyed = new Material(m) { name = n };
        dyed.SetColor(BaseColorId, new Color(d.r, d.g, d.b, alpha));
        return ArcherUncommonMaterials[(m, palIdx)] = dyed;
    }

    // ---------- The skin under it (CoverSkin) ----------
    // Conservative bands measured from arquera_poco.py cuts so exposed backs, waist windows, arched hips and bare bellies stay uncovered:
    // - s0 (halter): open back teardrop (1.035..1.360) & bare shoulders; only closed lower waist below 1.035 is covered.
    // - s1 (wrap): V neck (1.212..1.402) & flank waist windows (1.024..1.112); covers bust band 1.120..1.205 and waist below 1.024.
    // - s2, s6 (off_crop): bare shoulders above OFF_TOP_Z[1]=1.270 and cropped under bust ~1.158; covers 1.165..1.260.
    // - s3, s7 (laced): chest diamond (1.242..1.374) & side lacing (1.005..1.145); covers closed bust band 1.155..1.238.
    // - s4 (knot_crop): sleeveless scoop (back 1.288) cropped at KNOT_CROP_BOT_H=0.785 (~1.170); covers 1.175..1.280.
    // - s5 (body): arched hip sides below BODY_ARCH_HIP_Z=1.055 and scoop above 1.290; covers 1.062..1.282.
    static readonly Vector4 CoverArcherUncommonWaist = new Vector4(0.950f, 1.020f, 0f, 0.20f),
        CoverArcherUncommonWrap = new Vector4(1.120f, 1.205f, 0f, 0.20f),
        CoverArcherUncommonOffCrop = new Vector4(1.165f, 1.260f, 0f, 0.20f),
        CoverArcherUncommonLaced = new Vector4(1.155f, 1.238f, 0f, 0.20f),
        CoverArcherUncommonKnotCrop = new Vector4(1.175f, 1.280f, 0f, 0.20f),
        CoverArcherUncommonBody = new Vector4(1.062f, 1.282f, 0f, 0.20f),
        CoverArcherUncommonLegs = CoverArcherLegs,
        CoverArcherUncommonBracers = CoverArcherBracers,
        CoverArcherUncommonBoots = CoverArcherBoots;

    const int VariantHalter = 0, VariantWrap = 1, VariantOffCropA = 2, VariantLacedA = 3,
        VariantKnotCrop = 4, VariantBody = 5, VariantOffCropB = 6, VariantLacedB = 7;

    static IEnumerable<Vector4> ArcherUncommonChestCovers(string piece)
    {
        if (!int.TryParse(piece.Substring(ArcherUncommonTopPrefix.Length), out int k))
            return Array.Empty<Vector4>();
        return k switch
        {
            VariantHalter => new[] { CoverArcherUncommonWaist },
            VariantWrap => new[] { CoverArcherUncommonWaist, CoverArcherUncommonWrap },
            VariantOffCropA or VariantOffCropB => new[] { CoverArcherUncommonOffCrop },
            VariantLacedA or VariantLacedB => new[] { CoverArcherUncommonLaced },
            VariantKnotCrop => new[] { CoverArcherUncommonKnotCrop },
            VariantBody => new[] { CoverArcherUncommonBody },
            _ => Array.Empty<Vector4>(),
        };
    }
}
