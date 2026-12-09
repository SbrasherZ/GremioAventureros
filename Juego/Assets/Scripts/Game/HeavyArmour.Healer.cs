using System;
using AdventurersGuild.Core;

// The Healer's cloth sets (man _m, woman _f), as plain skinned meshes with bone weights and shape keys (no Unity Cloth; maps pre-coloured, no Unity tint):
// - Uncommon "del Peregrino" (herramientas/blender/peregrino_sanador_m.py): 8 chest variants (peregrino_pecho_s0..s7_m), 8 long-habit legs
//   variants (peregrino_piernas_s0..s7_m), silver wrist bands (peregrino_guantes_m) and knee boots (peregrino_botas_m).
// - Rare "de la Custodia" (custodia_sanador_m.py): custodia_pecho_s0..s7_m, custodia_piernas_s0..s7_m, custodia_guantes_m, custodia_botas_m.
//   Epic and up wear the Rare model, like the Witch set.
// The woman's: peregrino_sanador.py (peregrino_*_f) and custodia_sanador.py (custodia_*_f), same names without the suffix.
// Common keeps tunica_maga. They ride the Witch dispatch (WitchPieces, IsWitchTop...: the same slots, boots and no-tint rules).
public sealed partial class HeavyArmour
{
    public const string PilgrimTopPrefix = "peregrino_pecho_s", PilgrimLegsPrefix = "peregrino_piernas_s",
        PilgrimGloves = "peregrino_guantes", PilgrimBoots = "peregrino_botas",
        CustodyTopPrefix = "custodia_pecho_s", CustodyLegsPrefix = "custodia_piernas_s",
        CustodyGloves = "custodia_guantes", CustodyBoots = "custodia_botas";
    const string PilgrimPrefix = "peregrino_", CustodyPrefix = "custodia_";
    public const int HealerVariantCount = 8;

    const float PilgrimWomanSole = 0.022f; // m, peregrino_sanador.py BOOT["heel"] = -0.0220
    const float HealerSole = WitchSole; // m the boot heel reaches under the bare foot (both sets reuse the Custodia boots: custodia_sanador.py BOOT["heel"] = -0.0230)

    static bool Starts(string piece, string prefix) => !string.IsNullOrEmpty(piece) && piece.StartsWith(prefix, StringComparison.Ordinal);
    public static bool IsHealer(string piece) => Starts(piece, PilgrimPrefix) || Starts(piece, CustodyPrefix);
    public static bool IsHealerTop(string piece) => Starts(piece, PilgrimTopPrefix) || Starts(piece, CustodyTopPrefix);
    public static bool IsHealerLegs(string piece) => Starts(piece, PilgrimLegsPrefix) || Starts(piece, CustodyLegsPrefix);
    public static bool IsHealerGloves(string piece) => Starts(piece, PilgrimGloves) || Starts(piece, CustodyGloves);
    public static bool IsHealerBoots(string piece) => Starts(piece, PilgrimBoots) || Starts(piece, CustodyBoots);

    public static int HealerVariantOf(int seed) => ((seed % HealerVariantCount) + HealerVariantCount) % HealerVariantCount;

    // The meshes of a cloth piece on a Healer wearing the Uncommon Peregrino or Rare+ Custodia set (names under Resources/Armaduras without
    // _m / _f), or empty when none applies (Common, another class, the Head slot: the woman's tocado_custodia is not wired).
    public static string[] HealerPieces(GearItem piece, bool woman, AdventurerClass? cls)
    {
        if (cls != AdventurerClass.Healer || piece == null || piece.Kind != GearKind.Armour || piece.Weight != Armour.Cloth || piece.Rarity < Rarity.Uncommon)
            return Array.Empty<string>();
        bool custody = piece.Rarity >= Rarity.Rare;
        return piece.Slot switch
        {
            GearSlot.Chest => new[] { (custody ? CustodyTopPrefix : PilgrimTopPrefix) + HealerVariantOf(piece.Seed) },
            GearSlot.Hands => new[] { custody ? CustodyGloves : PilgrimGloves },
            GearSlot.Legs => new[] { (custody ? CustodyLegsPrefix : PilgrimLegsPrefix) + HealerVariantOf(piece.Seed) },
            GearSlot.Feet => new[] { custody ? CustodyBoots : PilgrimBoots },
            _ => Array.Empty<string>(),
        };
    }
    // shortcut: no CoverSkin rows for these sets (the habit heights are not measured in game); the pieces are fitted with ease over the
    // bare body, so nothing pokes through; add covers if skin shows through a seam.
}
