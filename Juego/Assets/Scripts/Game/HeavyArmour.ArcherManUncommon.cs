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

    public static bool IsArcherManUncommon(string piece) => !string.IsNullOrEmpty(piece) && piece.StartsWith(ArcherManUncommonPrefix, StringComparison.Ordinal);
    static bool IsArcherManUncommonPart(string piece, string part) => IsArcherManUncommon(piece) && piece.StartsWith(ArcherManUncommonPrefix + part, StringComparison.Ordinal);

    public static int ArcherManUncommonVariantOf(int seed) => ((seed % ArcherManUncommonVariantCount) + ArcherManUncommonVariantCount) % ArcherManUncommonVariantCount;

    // No head piece yet (the hood is lowered on the mantle): his Head slot falls back to what he wore before.
    static string[] ArcherManUncommonPieces(GearItem piece)
    {
        string part = piece.Slot switch
        {
            GearSlot.Chest => "pecho_s",
            GearSlot.Hands => "brazales_s",
            GearSlot.Legs => "piernas_s",
            GearSlot.Feet => "botas_s",
            _ => null,
        };
        return part == null ? Array.Empty<string>() : new[] { ArcherManUncommonPrefix + part + ArcherManUncommonVariantOf(piece.Seed) };
    }
}
