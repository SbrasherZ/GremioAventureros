using AdventurersGuild.Core;
using UnityEngine;

// Fixed style palettes for the Boss's civil garments, indexed by GearSlot and style id.
public static class GarmentStyles
{
    static readonly (string Name, Color Color)[] ChestStyles =
    {
        ("Camisa de lino", new Color(0.88f, 0.84f, 0.74f)),
        ("Jubón azul del gremio", new Color(0.2f, 0.3f, 0.55f)),
        ("Camisa roja", new Color(0.62f, 0.16f, 0.16f)),
        ("Jubón verde", new Color(0.18f, 0.42f, 0.24f)),
    };

    // How much each chest garment lets the nipple show (author, 2026-11-24: shirts with and without a bra, by
    // intensity): fine linen with no bra marks most, a padded doublet not at all. Same order as ChestStyles.
    // A secret stat (author, 2026-11-25): never shown on screen.
    static readonly float[] ChestNipple = { 0.8f, 0f, 0.6f, 0f };

    static readonly (string Name, Color Color)[] LegsStyles =
    {
        ("Pantalón pardo", new Color(0.32f, 0.23f, 0.15f)),
        ("Pantalón negro", new Color(0.14f, 0.14f, 0.16f)),
        ("Pantalón gris", new Color(0.42f, 0.43f, 0.46f)),
    };

    static readonly (string Name, Color Color)[] FeetStyles =
    {
        ("Botas de cuero", new Color(0.30f, 0.18f, 0.10f)),
        ("Botas negras", new Color(0.12f, 0.12f, 0.14f)),
    };

    static readonly (string Name, Color Color)[] HandsStyles =
    {
        ("Guantes de cuero", new Color(0.34f, 0.21f, 0.12f)),
        ("Guantes blancos", new Color(0.88f, 0.87f, 0.84f)),
    };

    // Head garments are not drawn in 3D yet.
    static readonly (string Name, Color Color)[] HeadStyles =
    {
        ("Sombrero de paja", new Color(0.84f, 0.74f, 0.44f)),
        ("Gorro rojo", new Color(0.65f, 0.16f, 0.16f)),
    };

    // The stockings types are the StockingCatalog's, in its order (a pair saves its catalog index).
    static readonly (string Name, Color Color)[] StockingStyles = System.Array.ConvertAll(StockingCatalog.All, e => (e.Name, e.Look.Color));

    static (string Name, Color Color)[] StylesFor(GearSlot slot) => slot switch
    {
        GearSlot.Stockings => StockingStyles,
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

    public static float Nipple(GearSlot slot, int style) =>
        slot == GearSlot.Chest ? ChestNipple[WrapIndex(style, ChestNipple.Length)] : 0f;

    public static Color Color(GearSlot slot, int style)
    {
        var list = StylesFor(slot);
        return list[WrapIndex(style, list.Length)].Color;
    }
}
