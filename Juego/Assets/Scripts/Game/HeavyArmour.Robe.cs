using System;
using AdventurersGuild.Core;
using UnityEngine;

// The Common mage tunic's seed variants (herramientas/blender/tunica_exportar.py): tunica_maga_s0..s7 of each sex, grey
// maps, dyed here by the item's own seed. Worn by whoever has a cloth chest piece no class set covers (every man for now).
public sealed partial class HeavyArmour
{
    public const int RobeVariantCount = 8;
    const string RobeVariantInfix = "_s";
    const float RobeMapGrey = 0.73f; // tunica_exportar.py GREY

    // Male Rare+ archmage overcoat (sotana_mago.py, sotana_exportar.py): sotana_mago_s0..s5_m, baked colours, Cloth on skirt & tabard.
    public const string ArchmagePrefix = "sotana_mago_s";
    public const int ArchmageVariantCount = 6;
    const float ArchmageClothReach = 0.08f; // keeps hanging sleeve points from bunching up at the elbows while skirt/tabard sway
    static readonly Vector4[] ArchmageCovers = { new Vector4(0.96f, 1.42f, 0f, 0.22f), new Vector4(1.25f, 1.48f, 0.20f, 0.58f) };
    public static int ArchmageVariantOf(int seed) => ((seed % ArchmageVariantCount) + ArchmageVariantCount) % ArchmageVariantCount;
    public static bool IsArchmage(string piece) => piece != null && piece.StartsWith(ArchmagePrefix, StringComparison.Ordinal);
    public static string ArchmagePiece(GearItem piece) => ArchmagePrefix + ArchmageVariantOf(piece.Seed);

    public static int RobeVariantOf(int seed) => ((seed % RobeVariantCount) + RobeVariantCount) % RobeVariantCount;
    // The variant's file when it is imported, else the old single tunic (tunica_maga_f/m).
    public static string RobePieceOf(int seed, bool woman) => Imported(RobePiece + RobeVariantInfix + RobeVariantOf(seed), woman) ?? RobePiece;
    public static bool IsRobe(string piece) => piece == RobePiece || (piece != null && piece.StartsWith(RobePiece + RobeVariantInfix, StringComparison.Ordinal)) || IsArchmage(piece);

    static readonly System.Collections.Generic.Dictionary<string, bool> ImportedPieces = new System.Collections.Generic.Dictionary<string, bool>();

    // The piece's name when its model is under Resources for that sex, else null: a seed variant not exported yet falls back
    // to what was worn before instead of a bare slot.
    static string Imported(string piece, bool woman)
    {
        string file = piece + (woman ? FemaleSuffix : MaleSuffix);
        if (!ImportedPieces.TryGetValue(file, out bool has))
            ImportedPieces[file] = has = Resources.Load<GameObject>(ResourcePrefix + file) != null;
        return has ? piece : null;
    }

    // tunica_maga.py ROBES / MALE_ROBES / TRIMS (sRGB): muted robes, a trim that reads on them.
    static readonly Color[] RobeColoursF =
    {
        new Color(0.30f, 0.34f, 0.42f), new Color(0.24f, 0.32f, 0.26f), new Color(0.36f, 0.27f, 0.22f),
        new Color(0.38f, 0.20f, 0.22f), new Color(0.33f, 0.33f, 0.34f), new Color(0.27f, 0.23f, 0.33f),
    };
    static readonly Color[] RobeColoursM =
    {
        new Color(0.28f, 0.24f, 0.20f), new Color(0.16f, 0.17f, 0.20f), new Color(0.24f, 0.27f, 0.30f),
        new Color(0.20f, 0.25f, 0.20f), new Color(0.30f, 0.18f, 0.17f), new Color(0.34f, 0.33f, 0.31f),
    };
    static readonly Color[] RobeTrims =
    {
        new Color(0.85f, 0.80f, 0.68f), new Color(0.72f, 0.55f, 0.30f), new Color(0.62f, 0.64f, 0.66f), new Color(0.30f, 0.22f, 0.17f),
    };
    const float RobeTrimContrast = 0.2f; // tunica_maga.py: a trim this much lighter or darker than the robe

    static float Luma(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

    // The robe's colour and its trim's, from the item's seed (the cut is seed % RobeVariantCount, the colour its own roll).
    public static (Color robe, Color trim) RobeColoursOf(int seed, bool woman)
    {
        var robes = woman ? RobeColoursF : RobeColoursM;
        uint h = (uint)seed;
        Color robe = robes[(h / RobeVariantCount) % (uint)robes.Length];
        var trims = Array.FindAll(RobeTrims, t => Mathf.Abs(Luma(t) - Luma(robe)) > RobeTrimContrast);
        if (trims.Length == 0) trims = RobeTrims;
        return (robe, trims[(h / (uint)(RobeVariantCount * robes.Length)) % (uint)trims.Length]);
    }

    static readonly string[] RobeTrimParts = { "_ribete", "_cordon", "_estola", "_faja", "_gema" }; // adornos.py groups in the trim's colour
    static readonly System.Collections.Generic.Dictionary<(Material, Color), Material> RobeMaterials = new System.Collections.Generic.Dictionary<(Material, Color), Material>();

    // Dyes the worn tunic by its item's seed (after Equip): the wool with the robe colour, trims, cord, stole, sash and gem with
    // the trim's; metals and leather keep their maps.
    public void DyeRobe(GearItem chest, bool woman)
    {
        if (chest == null) return;
        var (robe, trim) = RobeColoursOf(chest.Seed, woman);
        foreach (var smr in renderers)
        {
            if (smr == null || !smr.name.StartsWith(RobePiece, StringComparison.Ordinal)) continue;
            var mats = smr.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null || !m.name.StartsWith(RobeWoolMaterial, StringComparison.Ordinal)) continue;
                string part = m.name.Substring(RobeWoolMaterial.Length);
                Color? c = part.Length == 0 ? robe : Array.Exists(RobeTrimParts, t => part.StartsWith(t, StringComparison.Ordinal)) ? trim : (Color?)null;
                if (!(c is Color col)) continue;
                if (!RobeMaterials.TryGetValue((m, col), out var dyed) || dyed == null)
                {
                    dyed = new Material(m) { name = m.name };
                    Color d = Over(col, RobeMapGrey);
                    dyed.SetColor(BaseColorId, new Color(d.r, d.g, d.b, 1f));
                    RobeMaterials[(m, col)] = dyed;
                }
                mats[i] = dyed;
            }
            smr.sharedMaterials = mats;
        }
    }

    const string RobeWoolMaterial = "decor_tunica_lana";
}
