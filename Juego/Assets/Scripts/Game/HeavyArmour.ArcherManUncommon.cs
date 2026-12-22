using System;
using AdventurersGuild.Core;

// The man Marksman's Uncommon ranger cloth set "del Montaraz" (herramientas/blender/arquero_poco_m.py): quilted wool jack, wool
// mantle with the hood lowered, quiver strap, pauldron on the bow arm, bracer and shooting glove, belted trousers with the jack's
// slit skirt, soft boots. Every piece in eight cuts by the item's seed: arquero_poco_{pecho,brazales,piernas,botas}_s<k>_m. The
// colours are baked in the maps (the seeds keep the material): no dye. What hangs (the skirt halves) stays skinned, with its
// Sentada key, as his mail surcoat.
public sealed partial class HeavyArmour
{
    public const string ArcherManUncommonPrefix = "arquero_poco_";
    public const int ArcherManUncommonVariantCount = 8;
    const string ArcherManUncommonBoots = ArcherManUncommonPrefix + "botas_s";

    // The woman Marksman's Uncommon human ranger cloth set "del Montaraz" (herramientas/blender/arquera_montaraz.py), sharing
    // the man's materials and 2K maps alongside the elven Uncommon set (arquera_poco.py): seeds 0..7 elven, 8..15 ranger, etc.
    public const string ArcherWomanMontarazPrefix = "arquera_montaraz_";
    const string ArcherWomanMontarazBoots = ArcherWomanMontarazPrefix + "botas_s";

    public static bool IsArcherManUncommon(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherManUncommonPrefix, StringComparison.Ordinal);
    static bool IsArcherManUncommonPart(string piece, string part) => IsArcherManUncommon(piece) && piece.StartsWith(ArcherManUncommonPrefix + part, StringComparison.Ordinal);

    public static bool IsArcherWomanMontaraz(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherWomanMontarazPrefix, StringComparison.Ordinal);
    static bool IsArcherWomanMontarazPart(string piece, string part) => IsArcherWomanMontaraz(piece) && piece.StartsWith(ArcherWomanMontarazPrefix + part, StringComparison.Ordinal);
    public static bool IsArcherWomanMontarazSeed(int seed) => ((((seed >= 0 ? seed / ArcherManUncommonVariantCount : (seed - ArcherManUncommonVariantCount + 1) / ArcherManUncommonVariantCount) % 2) + 2) % 2) == 1;

    public static int ArcherManUncommonVariantOf(int seed) => ((seed % ArcherManUncommonVariantCount) + ArcherManUncommonVariantCount) % ArcherManUncommonVariantCount;

    static string[] RangerPieces(string prefix, GearItem piece)
    {
        string part = piece.Slot switch
        {
            GearSlot.Chest => "pecho_s",
            GearSlot.Hands => "brazales_s",
            GearSlot.Legs => "piernas_s",
            GearSlot.Feet => "botas_s",
            _ => null,
        };
        return part == null ? Array.Empty<string>() : new[] { prefix + part + ArcherManUncommonVariantOf(piece.Seed) };
    }

    // Men have no ranger head piece yet; women reuse the archer hat meshes so Uncommon cloth hats always render.
    static string[] ArcherManUncommonPieces(GearItem piece) => RangerPieces(ArcherManUncommonPrefix, piece);
    static string[] ArcherWomanMontarazPieces(GearItem piece) => piece.Slot == GearSlot.Head
        ? new[] { ArcherHeadPrefix + ArcherHeadShape(piece) }
        : RangerPieces(ArcherWomanMontarazPrefix, piece);
}
