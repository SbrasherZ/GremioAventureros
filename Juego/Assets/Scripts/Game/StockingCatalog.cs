using UnityEngine;

// The civil "Medias" types: tights, thigh-highs, over-knee socks and knee socks (accessories, no rarity).
// A type fixes the pattern, band and density; the colours are the crafter's (these are only defaults), and
// StockingLook.Sides is the player's one-leg option.
public static class StockingCatalog
{
    public const float ThighHighTop = 0.725f; // thigh-high top above the floor (m; the short skirt's height)
    public const float OverKneeTop = 0.62f; // over-knee sock with stripes (bucanera) top (m)
    public const float OverKneeLowTop = 0.56f; // plain over-knee sock, a hand above the knee (m)
    public const float KneeSockTop = 0.38f; // school knee sock top, just under the knee (m)
    public const float SheerFine = 0.45f; // 15 den
    public const float SheerMedium = 0.6f; // 20 den
    public const float SheerThick = 0.8f; // 40 den
    public const float Opaque = 1f; // wool
    public const float TightsPanty = 0.10f; // reinforced panty reach below the hip (m)
    public const float ThighHighWelt = 0.07f; // reinforced top below the band of sheer thigh-highs (m)

    static readonly Color Nude = new Color(0.80f, 0.62f, 0.50f, 1f);
    static readonly Color Black = new Color(0.075f, 0.075f, 0.085f, 1f);
    static readonly Color White = new Color(0.92f, 0.92f, 0.94f, 1f);
    static readonly Color SkyBlue = new Color(0.55f, 0.80f, 0.95f, 1f);
    static readonly Color Pink = new Color(0.97f, 0.58f, 0.72f, 1f);
    static readonly Color Navy = new Color(0.12f, 0.14f, 0.25f, 1f);

    // Saves store a type by its index here: only append, never reorder or remove.
    public static readonly (string Name, StockingLook Look)[] All =
    {
        ("Pantimedias finas", new StockingLook { Color = Nude, Sheer = SheerFine, Tights = true, Welt = TightsPanty }),
        ("Pantimedias gruesas", new StockingLook { Color = Black, Sheer = SheerThick, Tights = true, Welt = TightsPanty }),
        ("Pantimedias de red", new StockingLook { Color = Black, Tights = true, Pattern = StockingPattern.FishnetFine }),
        ("Pantimedias de red ancha", new StockingLook { Color = Black, Tights = true, Pattern = StockingPattern.FishnetWide }),
        ("Medias finas", new StockingLook { Color = Black, Top = ThighHighTop, Sheer = SheerFine, Welt = ThighHighWelt }),
        ("Medias de muslo", new StockingLook { Color = Black, Top = ThighHighTop, Sheer = SheerMedium, Band = StockingBand.Ribbed }),
        ("Medias de encaje", new StockingLook { Color = White, Top = ThighHighTop, Sheer = SheerMedium, Band = StockingBand.Lace }),
        ("Medias con ligas", new StockingLook { Color = Black, Top = ThighHighTop, Sheer = SheerFine, Welt = ThighHighWelt, Band = StockingBand.Lace, Garters = true }),
        ("Medias con moño", new StockingLook { Color = Black, Top = ThighHighTop, Sheer = Opaque, Band = StockingBand.Wide, BowColor = Pink }),
        ("Medias de red", new StockingLook { Color = Black, Top = ThighHighTop, Pattern = StockingPattern.FishnetFine }),
        ("Medias de red ancha", new StockingLook { Color = White, Top = ThighHighTop, Pattern = StockingPattern.FishnetWide, BandColor = Black }),
        ("Medias de rayas", new StockingLook { Color = White, Color2 = SkyBlue, BandColor = SkyBlue, Top = ThighHighTop, Sheer = Opaque, Band = StockingBand.Ribbed, Pattern = StockingPattern.Stripes }),
        ("Bucaneras de dos rayas", new StockingLook { Color = White, Color2 = Black, Top = OverKneeTop, Sheer = Opaque, Band = StockingBand.Ribbed, Pattern = StockingPattern.TopStripes }),
        ("Bucaneras", new StockingLook { Color = Black, Top = OverKneeLowTop, Sheer = Opaque, Band = StockingBand.Ribbed }),
        ("Medias de colegiala", new StockingLook { Color = Navy, Top = KneeSockTop, Sheer = Opaque, Band = StockingBand.Ribbed }),
        ("Medias de encaje de ondas", new StockingLook { Color = Black, Top = ThighHighTop, Sheer = SheerMedium, Band = StockingBand.LaceWave }),
    };
}
