using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The woman's Rare mage cloth set "de la Bruja" (herramientas/blender/bruja_maga.py): 8 chest variants
// (bruja_pecho_s0..s7_f), 8 skirt+shorts+hip-gear legs variants (bruja_piernas_s0..s7_f), runed leather gloves
// (bruja_guantes_f), and high boots (bruja_botas_f), as plain skinned meshes with bone weights and shape keys
// (including Sentada on legs; no Unity Cloth). Maps are pre-coloured (no Unity tint). The woman brawler's Crane
// cloth set keeps priority; Common and Uncommon wear the Common mage set; men keep tunica_maga, except the man Healer's own sets (HeavyArmour.Healer.cs).
public sealed partial class HeavyArmour
{
    public const string WitchTopPrefix = "bruja_pecho_s",
        WitchLegsPrefix = "bruja_piernas_s",
        WitchGloves = "bruja_guantes",
        WitchBoots = "bruja_botas";
    const string WitchPrefix = "bruja_";
    public const int WitchVariantCount = 8;

    const float WitchSole = 0.023f; // m the boot heel reaches under the bare foot (bruja_maga.py gu.SOLE["heel"] = -0.0230)

    public static bool IsWitch(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(WitchPrefix, StringComparison.Ordinal);
    public static bool IsWitchTop(string piece) => (!string.IsNullOrEmpty(piece) && piece.StartsWith(WitchTopPrefix, StringComparison.Ordinal)) || IsHealerTop(piece);
    public static bool IsWitchLegs(string piece) => (!string.IsNullOrEmpty(piece) && piece.StartsWith(WitchLegsPrefix, StringComparison.Ordinal)) || IsHealerLegs(piece);
    public static bool IsWitchGloves(string piece) => (!string.IsNullOrEmpty(piece) && piece.StartsWith(WitchGloves, StringComparison.Ordinal)) || IsHealerGloves(piece);
    public static bool IsWitchBoots(string piece) => (!string.IsNullOrEmpty(piece) && piece.StartsWith(WitchBoots, StringComparison.Ordinal)) || IsHealerBoots(piece);

    public static int WitchVariantOf(int seed) => ((seed % WitchVariantCount) + WitchVariantCount) % WitchVariantCount;

    // The meshes of a cloth piece on a woman wearing the Rare witch set (names under Resources/Armaduras without _f),
    // or empty when none applies. The woman brawler's Crane cloth set keeps priority where it applies.
    // shortcut: Epic and up wear the Rare model until theirs exist.
    public static string[] WitchPieces(GearItem piece, bool woman, AdventurerClass? cls)
    {
        var healer = HealerPieces(piece, woman, cls); // the Healer's Peregrino and Custodia sets (man and woman) ride this dispatch
        if (healer.Length > 0) return healer;
        if (piece == null || piece.Kind != GearKind.Armour || piece.Weight != Armour.Cloth || piece.Rarity < Rarity.Rare)
            return Array.Empty<string>();
        if (CranePiece(piece, woman, cls) != null || ArcherPieces(piece, woman, cls).Length > 0) return Array.Empty<string>(); // Brawler and Marksman keep their own sets
        if (!woman) return piece.Slot == GearSlot.Chest ? new[] { ArchmagePiece(piece) } : Array.Empty<string>();
        return piece.Slot switch
        {
            GearSlot.Chest => new[] { WitchTopPrefix + WitchVariantOf(piece.Seed) },
            GearSlot.Hands => new[] { WitchGloves },
            GearSlot.Legs => new[] { WitchLegsPrefix + WitchVariantOf(piece.Seed) },
            GearSlot.Feet => new[] { WitchBoots },
            _ => Array.Empty<string>(),
        };
    }

    // ---------- The skin under it (CoverSkin) ----------
    // A cover hides skin all round at its height, so the chest band skips every variant with a bare back (s1, s2, s4, s7:
    // SHEET_SEEDS 26, 9, 44, 3), stays above the crop tops' bare belly (from 1.132) and under the cleavage.
    static readonly Vector4 CoverWitchChest = new Vector4(1.145f, 1.165f, 0f, 0.20f),
        CoverWitchLegs = new Vector4(0.865f, 0.965f, 0f, 0.30f), // the shorts, every rise (low top 0.970) down to the crotch
        CoverWitchGloves = new Vector4(1.200f, 1.500f, 0.370f, 0.575f), // T-pose forearm, below the elbow to the wrist
        CoverWitchBoots = new Vector4(0.120f, 0.425f, 0f, 0.30f); // up to BOOT["cuff"] = 0.428
    static readonly int[] WitchBareBack = { 1, 2, 4, 7 };

    static IEnumerable<Vector4> WitchChestCovers(string piece) =>
        int.TryParse(piece.Substring(WitchTopPrefix.Length), out int k) && Array.IndexOf(WitchBareBack, k) < 0
            ? new[] { CoverWitchChest } : Array.Empty<Vector4>();
}
