using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The woman Marksman's Rare elven archer cloth set (herramientas/blender/arquera_rara.py): 8 chest variants
// (arquera_rara_pecho_s0..s7_f: corset, cropped corset, halter, wrap; capes, collar and pauldron by variant), 8 skirt legs variants
// (arquera_rara_piernas_s0..s7_f), long silk gloves with leather bracers (arquera_rara_brazales_f) and over-the-knee boots
// (arquera_rara_botas_f), as skinned meshes with bone weights and shape keys (Sentada included). What hangs free (libre > 0) moves on a
// Unity Cloth (HeavyArmour.Archer.cs). The silks carry the seed's thread print (ArmourPrints, ArmourImport print: true).
// Head slot reuses Common heads (arquera_cabeza_s0..s3_f).
public sealed partial class HeavyArmour
{
    public const string ArcherRareTopPrefix = "arquera_rara_pecho_s",
        ArcherRareLegsPrefix = "arquera_rara_piernas_s",
        ArcherRareBracers = "arquera_rara_brazales",
        ArcherRareBoots = "arquera_rara_botas";
    const string ArcherRarePrefix = "arquera_rara_";
    public const int ArcherRareVariantCount = 8;

    const float ArcherRareSole = ArcherSole; // m the boot heel reaches under the bare foot (arquera_rara.py uses ac.BOOT_HEEL = -0.0220)

    // Rare-only material slot names from arquera_rara.py (longest prefix first when matching). plata (silver-leaf embroidery) and
    // escamas (brass pauldron) and the shared arquera_cordon/cuero/cuero2/hoja carry pre-coloured maps and are returned untouched.
    public const string ArcherRareMatSilk2 = "arquera_rara_seda2",
        ArcherRareMatSilk = "arquera_rara_seda",
        ArcherRareMatCape2 = "arquera_rara_capa2",
        ArcherRareMatCape = "arquera_rara_capa",
        ArcherRareMatShorts = "arquera_rara_short",
        ArcherRareMatSash = "arquera_rara_faja";

    public static bool IsArcherRare(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherRarePrefix, StringComparison.Ordinal);
    public static bool IsArcherRareTop(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherRareTopPrefix, StringComparison.Ordinal);
    public static bool IsArcherRareLegs(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherRareLegsPrefix, StringComparison.Ordinal);
    public static bool IsArcherRareBracers(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherRareBracers, StringComparison.Ordinal);
    public static bool IsArcherRareBoots(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherRareBoots, StringComparison.Ordinal);

    public static int ArcherRareVariantOf(int seed) => ((seed % ArcherRareVariantCount) + ArcherRareVariantCount) % ArcherRareVariantCount;

    static string[] ArcherRarePieces(GearItem piece, bool woman = true) => woman
        ? piece.Slot switch
        {
            GearSlot.Chest => new[] { ArcherRareTopPrefix + ArcherRareVariantOf(piece.Seed) },
            GearSlot.Hands => new[] { ArcherRareBracers },
            GearSlot.Legs => new[] { ArcherRareLegsPrefix + ArcherRareVariantOf(piece.Seed) },
            GearSlot.Feet => new[] { ArcherRareBoots },
            GearSlot.Head => new[] { ArcherHeadPrefix + ArcherHeadShape(piece) },
            _ => Array.Empty<string>(),
        }
        : piece.Slot switch
        {
            GearSlot.Chest => new[] { ArcherRareTopPrefix + ArcherRareVariantOf(piece.Seed) },
            GearSlot.Hands => new[] { ArcherRareBracers + "_s" + ArcherRareVariantOf(piece.Seed) },
            GearSlot.Legs => new[] { ArcherRareLegsPrefix + ArcherRareVariantOf(piece.Seed) },
            GearSlot.Feet => new[] { ArcherRareBoots + "_s" + ArcherRareVariantOf(piece.Seed) },
            _ => Array.Empty<string>(),
        };

    // ---------- Colours ----------

    readonly struct ArcherRarePalette
    {
        public readonly Color Cloth, ClothDark, Cape, CapeDark, Sash;

        public ArcherRarePalette(Color cloth, Color clothDark, Color cape, Color capeDark, Color sash)
        {
            Cloth = cloth;
            ClothDark = clothDark;
            Cape = cape;
            CapeDark = capeDark;
            Sash = sash;
        }
    }

    // Five palettes matching arquera_rara.py PALS (0..4): emerald, night blue, wine red, forest, high elf (white).
    static readonly ArcherRarePalette[] ArcherRarePalettes =
    {
        new ArcherRarePalette(HexColor(0x19, 0x60, 0x44), HexColor(0x10, 0x40, 0x2d), HexColor(0x14, 0x4e, 0x37), HexColor(0x0d, 0x35, 0x25), HexColor(0x22, 0x75, 0x54)),
        new ArcherRarePalette(HexColor(0x1d, 0x2e, 0x54), HexColor(0x11, 0x1d, 0x38), HexColor(0x18, 0x26, 0x47), HexColor(0x0f, 0x18, 0x2e), HexColor(0x2c, 0x44, 0x78)),
        new ArcherRarePalette(HexColor(0x61, 0x19, 0x2a), HexColor(0x3f, 0x0e, 0x1a), HexColor(0x4c, 0x13, 0x21), HexColor(0x31, 0x0a, 0x14), HexColor(0x7a, 0x24, 0x39)),
        new ArcherRarePalette(HexColor(0x33, 0x4e, 0x28), HexColor(0x21, 0x34, 0x1a), HexColor(0x3f, 0x58, 0x2e), HexColor(0x29, 0x3c, 0x1d), HexColor(0x6d, 0x4e, 0x29)),
        new ArcherRarePalette(HexColor(0xe8, 0xec, 0xe4), HexColor(0xc6, 0xd0, 0xc1), HexColor(0xdc, 0xe3, 0xd7), HexColor(0xb7, 0xc2, 0xb1), HexColor(0xcd, 0xd8, 0xc6)),
    };

    // Fixed dark silk shorts colour (arquera_rara.py SHORTS_COL = #1c241f), stored as a grey map in texturas.
    static readonly Color ArcherRareShortsColor = HexColor(0x1c, 0x24, 0x1f);

    public static int ArcherRarePaletteIndexOf(int seed) =>
        ((seed % ArcherRarePalettes.Length) + ArcherRarePalettes.Length) % ArcherRarePalettes.Length;

    static readonly Dictionary<(Material mat, int palIdx), Material> ArcherRareMaterials = new Dictionary<(Material, int), Material>();

    static Material ArcherRareMaterial(Material m, int seed)
    {
        if (m == null) return null;
        int palIdx = ArcherRarePaletteIndexOf(seed);
        if (ArcherRareMaterials.TryGetValue((m, palIdx), out var dyed) && dyed != null) return dyed;
        string n = m.name;
        var pal = ArcherRarePalettes[palIdx];

        Color? target =
            n.StartsWith(ArcherRareMatSilk2, StringComparison.OrdinalIgnoreCase) ? pal.ClothDark :
            n.StartsWith(ArcherRareMatSilk, StringComparison.OrdinalIgnoreCase) ? pal.Cloth :
            n.StartsWith(ArcherRareMatCape2, StringComparison.OrdinalIgnoreCase) ? pal.CapeDark :
            n.StartsWith(ArcherRareMatCape, StringComparison.OrdinalIgnoreCase) ? pal.Cape :
            n.StartsWith(ArcherRareMatShorts, StringComparison.OrdinalIgnoreCase) ? ArcherRareShortsColor :
            n.StartsWith(ArcherRareMatSash, StringComparison.OrdinalIgnoreCase) ? pal.Sash :
            (Color?)null;

        if (!target.HasValue) return m;

        Color d = Over(target.Value, ArcherUncommonMapGrey); // same GREY = 0.50 maps as the Uncommon silk
        float alpha = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId).a : OpaqueBaseAlpha;
        dyed = new Material(m) { name = n };
        dyed.SetColor(BaseColorId, new Color(d.r, d.g, d.b, alpha));
        return ArcherRareMaterials[(m, palIdx)] = dyed;
    }

    // ---------- The skin under it (CoverSkin) ----------
    // Conservative bands from arquera_rara.py cuts (variants in SHEET_SEEDS order: s0 corset, s1 corset_crop, s2 halter, s3 wrap, s4 corset,
    // s5 corset_crop, s6 halter, s7 wrap):
    // - corset: BODICE_BOT 0.942 up to the sweetheart dip CORSET_DIP_Z 1.226; corset_crop: under-bust hem to the dip (cropped over the bust only);
    // - halter: open back teardrop 0.992..1.372, so only the closed waist below it is covered; wrap: deep V from WRAP_Z[0] 1.202, covers below it.
    static readonly Vector4 CoverArcherRareCorset = new Vector4(0.950f, 1.215f, 0f, 0.20f),
        CoverArcherRareCorsetCrop = new Vector4(1.170f, 1.215f, 0f, 0.20f),
        CoverArcherRareHalter = new Vector4(0.950f, 0.990f, 0f, 0.20f),
        CoverArcherRareWrap = new Vector4(0.950f, 1.190f, 0f, 0.20f),
        CoverArcherRareLegs = CoverArcherLegs,
        CoverArcherRareBracers = CoverArcherBracers,
        CoverArcherRareBoots = new Vector4(0.120f, 0.600f, 0f, 0.30f); // over-the-knee shaft BOOT_Z1 = 0.615

    const int RareTopKinds = 4; // corset, corset_crop, halter, wrap repeat every four variants

    static IEnumerable<Vector4> ArcherRareChestCovers(string piece)
    {
        if (!int.TryParse(piece.Substring(ArcherRareTopPrefix.Length, 1), out int k))
            return Array.Empty<Vector4>();
        return (k % RareTopKinds) switch
        {
            0 => new[] { CoverArcherRareCorset },
            1 => new[] { CoverArcherRareCorsetCrop },
            2 => new[] { CoverArcherRareHalter },
            _ => new[] { CoverArcherRareWrap },
        };
    }

    // ---------- The cape on the shoulder ----------
    // In Unity the deltoid sits outside the cape's shoulder (the cape is weighted ~75% to UpperChest where the skin is ~75% UpperArm, and the
    // Blender cut clears the skin by less than the body shows here), so skin came through the cloth, ragged (author, 2026-12-09). Cape
    // vertices over the shoulder stand off it by CapeShoulderLift, fading in from the neck and from the chest. Giving them the skin's weights
    // instead tore the cloth in the arm swing (tried).
    const float CapeShoulderLow = 1.22f, CapeShoulderTop = 1.30f, CapeShoulderIn = 0.08f, CapeShoulderOut = 0.16f; // m body space: height ramp, and |x| ramp from the neck
    const float CapeShoulderLift = 0.022f; // m, out and up
    static readonly Vector3 CapeShoulderLiftDir = new Vector3(1f, 0.5f, 0f).normalized; // x flips to the shoulder's side
    static readonly Dictionary<Mesh, Mesh> CapeLifted = new Dictionary<Mesh, Mesh>();

    void LiftCapeShoulder(SkinnedMeshRenderer smr)
    {
        var src = smr.sharedMesh;
        if (src == null) return;
        if (CapeLifted.TryGetValue(src, out var done) && done != null) { smr.sharedMesh = done; return; }
        var mats = smr.sharedMaterials;
        var cape = new HashSet<int>();
        for (int sub = 0; sub < src.subMeshCount && sub < mats.Length; sub++)
            if (mats[sub] != null && mats[sub].name.StartsWith(ArcherRareMatCape, StringComparison.Ordinal))
                foreach (int v in src.GetTriangles(sub)) cape.Add(v);
        var verts = src.vertices;
        bool changed = false;
        foreach (int i in cape)
        {
            var q = body.transform.InverseTransformPoint(smr.transform.TransformPoint(verts[i]));
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CapeShoulderLow, CapeShoulderTop, q.y))
                * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CapeShoulderIn, CapeShoulderOut, Mathf.Abs(q.x)));
            if (t <= 0f) continue;
            var by = CapeShoulderLiftDir * (CapeShoulderLift * t);
            by.x *= Mathf.Sign(q.x);
            verts[i] += smr.transform.InverseTransformVector(body.transform.TransformVector(by));
            changed = true;
        }
        if (!changed) return;
        var mesh = Instantiate(src);
        mesh.name = src.name;
        mesh.vertices = verts;
        tuckedGarments.Add(mesh); // freed with the others
        CapeLifted[src] = mesh;
        smr.sharedMesh = mesh;
    }
}
