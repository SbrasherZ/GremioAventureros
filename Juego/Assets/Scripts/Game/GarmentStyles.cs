using AdventurersGuild.Core;
using UnityEngine;

// Fixed style palettes for the Boss's civil garments, indexed by GearSlot and style id.
public static partial class GarmentStyles
{
    static readonly (string Name, Color Color)[] ChestStyles =
    {
        ("Camisa de lino", new Color(0.88f, 0.84f, 0.74f)),
        ("Jubón azul del gremio", new Color(0.2f, 0.3f, 0.55f)),
        ("Camisa roja", new Color(0.62f, 0.16f, 0.16f)),
        ("Jubón verde", new Color(0.18f, 0.42f, 0.24f)),
        ("Parte de arriba del uniforme", new Color(0.09f, 0.11f, 0.24f)), // UniformTop: a 3D piece, not paint
        ("Túnica de trabajador", new Color(0.2f, 0.3f, 0.55f)), // GearTuning.BossShirtStyle: the guild's blue
    };

    // How much each chest garment lets the nipple show (author, 2026-11-24: shirts with and without a bra, by
    // intensity): fine linen with no bra marks most, a padded doublet not at all. Same order as ChestStyles.
    // A secret stat (author, 2026-11-25): never shown on screen.
    static readonly float[] ChestNipple = { 0.8f, 0f, 0.6f, 0f, 0.3f, 0f }; // the uniform top: uniforme_f.py PEZON

    static readonly (string Name, Color Color)[] LegsStyles =
    {
        ("Pantalón pardo", new Color(0.32f, 0.23f, 0.15f)),
        ("Pantalón negro", new Color(0.14f, 0.14f, 0.16f)),
        ("Pantalón gris", new Color(0.42f, 0.43f, 0.46f)),
        ("Falda tableada del uniforme", new Color(0.09f, 0.11f, 0.24f)), // UniformSkirt
        ("Pantalón del uniforme", new Color(0.16f, 0.16f, 0.18f)), // UniformTrousers
        ("Pantalón de trabajador", new Color(0.30f, 0.21f, 0.14f)), // GearTuning.BossTrousersStyle
        ("Falda del Caballero", new Color(0.065f, 0.135f, 0.33f)), // KnightSkirt
    };

    static readonly (string Name, Color Color)[] FeetStyles =
    {
        ("Botas de cuero", new Color(0.30f, 0.18f, 0.10f)),
        ("Botas negras", new Color(0.12f, 0.12f, 0.14f)),
        ("Mocasines del uniforme", new Color(0.12f, 0.08f, 0.06f)), // UniformShoes
        ("Botas de trabajador", new Color(0.24f, 0.14f, 0.08f)), // GearTuning.BossBootsStyle
    };

    // The school uniform (author, 2026-11-25): the reincarnated's starting clothes, 3D pieces (HeavyArmour civil pieces)
    // instead of paint. Style numbers in the lists above; saved by number, so the lists only grow at the end.
    public const int UniformTop = 4, UniformSkirt = 3, UniformTrousers = 4, UniformShoes = 2;
    public const int KnightSkirt = 6; // placas_caballero.py; a man gets his trousers, as with the uniform's skirt

    // The basic clothes (ropa_basica.py, 2026-12-28), grey maps dyed to each style's colour.
    public const string LinenShirt = "camisa_lino", Doublet = "jubon_civil", CivilTrousers = "pantalon_civil", CivilBoots = "botas_civil", CivilGloves = "guantes_civil";
    public static bool IsBasicTop(string piece) => piece == LinenShirt || piece == Doublet;

    // The 3D piece (Resources/Armaduras/<piece>_f|_m) a civil garment wears, or null when it is painted on the skin.
    // shortcut: each sex has one uniform lower piece, so the skirt on a man shows his trousers (and back); a male skirt
    // or female trousers would add their own rows here.
    public static string Piece(GearSlot slot, int style, bool female) => slot switch
    {
        GearSlot.Chest when style == UniformTop => "uniforme_arriba",
        GearSlot.Legs when style == UniformSkirt || style == UniformTrousers => female ? "uniforme_falda" : "uniforme_pantalon",
        GearSlot.Legs when style == KnightSkirt => female ? HeavyArmour.KnightSkirtPiece : "uniforme_pantalon",
        GearSlot.Feet when style == UniformShoes => "uniforme_zapatos",
        // The guild master's work clothes (author, 2026-11-27: painted looked bad; the woman wears the same with short
        // trousers). The shoes are the uniform's.
        GearSlot.Chest when style == GearTuning.BossShirtStyle => "tunica_trabajo",
        GearSlot.Legs when style == GearTuning.BossTrousersStyle => female ? "pantalon_corto" : "uniforme_pantalon",
        GearSlot.Feet when style == GearTuning.BossBootsStyle => "uniforme_zapatos",
        GearSlot.Chest => style == 0 || style == 2 ? LinenShirt : Doublet,
        GearSlot.Legs => CivilTrousers,
        GearSlot.Feet => CivilBoots,
        GearSlot.Hands => CivilGloves,
        GearSlot.Head => style == 0 ? HeavyArmour.StrawHatPiece : HeavyArmour.KnitCapPiece, // sombreros_civiles.py
        _ => null,
    };

    // The base colour that dyes a 3D work garment: its material's name, and what turns that map into the garment colour
    // (the tunic's map is grey; the uniform trousers' and shoes' carry their charcoal and dark brown, so a ratio).
    static readonly Color TrousersDye = new Color(1.9f, 1.3f, 0.8f), BootsDye = new Color(1.9f, 1.7f, 1.4f), StrawRibbon = new Color(0.75f, 0.16f, 0.12f);

    public static (string Material, Color Dye)? WorkDye(GearSlot slot, int style) => slot switch
    {
        GearSlot.Chest when style == GearTuning.BossShirtStyle => ("ropa_tunica_trabajo", Color(slot, style)),
        GearSlot.Legs when style == GearTuning.BossTrousersStyle => ("uniforme_pantalon", TrousersDye),
        GearSlot.Feet when style == GearTuning.BossBootsStyle => ("uniforme_zapatos", BootsDye),
        GearSlot.Head when style == 0 => ("sombrero_cinta_paja", StrawRibbon),
        GearSlot.Chest when style < UniformTop => (style == 0 || style == 2 ? "ropa_camisa_lino" : "ropa_jubon", BasicDye(slot, style)),
        GearSlot.Legs when style < UniformSkirt => ("ropa_pantalon_civil", BasicDye(slot, style)),
        GearSlot.Feet when style < UniformShoes => ("ropa_botas", BasicDye(slot, style)),
        GearSlot.Hands => ("ropa_guantes", BasicDye(slot, style)),
        _ => null,
    };

    // Their maps average this grey: the dye makes up for it.
    const float BasicGrey = 0.76f;
    static Color BasicDye(GearSlot slot, int style)
    {
        var c = Color(slot, style) / BasicGrey;
        c.a = 1f;
        return c;
    }

    // The uniform top tucked into the skirt or trousers (a look option of the same item, author 2026-11-25).
    public const string TuckedSuffix = "_dentro";

    static readonly (string Name, Color Color)[] HandsStyles =
    {
        ("Guantes de cuero", new Color(0.34f, 0.21f, 0.12f)),
        ("Guantes blancos", new Color(0.88f, 0.87f, 0.84f)),
    };

    static readonly (string Name, Color Color)[] HeadStyles =
    {
        ("Sombrero de paja", new Color(0.84f, 0.74f, 0.44f)),
        ("Gorro rojo", new Color(0.65f, 0.16f, 0.16f)),
    };

    // The stockings types are the StockingCatalog's, in its order (a pair saves its catalog index).
    static readonly (string Name, Color Color)[] StockingStyles = System.Array.ConvertAll(StockingCatalog.All, e => (e.Name, e.Look.Color));

    static readonly (string Name, Color Color)[] GloveStyles = System.Array.ConvertAll(GloveCatalog.All, e => (e.Name, e.Look.Color));

    static (string Name, Color Color)[] StylesFor(GearSlot slot) => slot switch
    {
        GearSlot.Stockings => StockingStyles,
        GearSlot.Gloves => GloveStyles,
        GearSlot.Head => HeadStyles,
        GearSlot.Chest => ChestStyles,
        GearSlot.Hands => HandsStyles,
        GearSlot.Legs => LegsStyles,
        GearSlot.Feet => FeetStyles,
        _ => ChestStyles,
    };

    static int WrapIndex(int style, int count) => ((style % count) + count) % count;

    public static int Count(GearSlot slot) => StylesFor(slot).Length;

    public static string Name(GearSlot slot, int style)
    {
        var list = StylesFor(slot);
        return list[WrapIndex(style, list.Length)].Name;
    }

    // The name of a piece sewn in a colour of its own: the pattern's, without the colour it was first drawn in.
    static readonly string[] ColourWords = { " azul del gremio", " roja", " rojo", " pardo" };
    public static string PatternName(GearSlot slot, int style)
    {
        string name = Name(slot, style);
        foreach (string word in ColourWords)
            if (name.EndsWith(word, System.StringComparison.Ordinal)) return name.Substring(0, name.Length - word.Length);
        return name;
    }

    public static float Nipple(GearSlot slot, int style) =>
        slot == GearSlot.Chest ? ChestNipple[WrapIndex(style, ChestNipple.Length)] : 0f;

    public static Color Color(GearSlot slot, int style)
    {
        var list = StylesFor(slot);
        return list[WrapIndex(style, list.Length)].Color;
    }
}
