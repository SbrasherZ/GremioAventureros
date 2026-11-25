using UnityEngine;

// Top band style for painted stockings drawn on HumanBody.
public enum StockingBand
{
    Plain,
    Ribbed,
    Lace,
    Wide, // tall plain band (the bow stockings)
    LaceWave, // lace band with a wave (scallop) pattern; saved by number: only append
}

// Parameters for painted stockings drawn on the skin mesh by Gremio/AnimeToon.
public struct StockingLook
{
    public static readonly StockingLook None = default;

    public Color Color;       // knit colour; alpha > 0.5 turns the stocking on
    public float Top;         // top edge height above the floor in the bind pose (m)
    public float Sheer;       // opacity of the knit at rest (0..1)
    public StockingBand Band; // top band style (Plain default, Ribbed, or taller Lace)
    public StockingPattern Pattern; // knit pattern (Plain default)
    public Color Color2;      // stripe colour for Stripes and TopStripes
    public Color BandColor;   // top band ring colour; alpha 0 uses Color
    public float Welt;        // reinforced denser knit below the band (m); on tights, the panty reach below the hip
    public bool Tights;       // painted up to the waist with a waist band instead of a top band (Top is ignored)
    public Color BowColor;    // ribbon bow on the outer front of the band; alpha 0 = no bow
    public bool Garters;      // garter belt at the waist and two straps down to the band (lingerie set)
    public StockingSides Sides; // both legs (default) or one leg bare (single thigh-high look)
}

// Which legs wear the stocking. Saved by number once stockings are items: only append.
public enum StockingSides
{
    Both,
    LeftOnly,
    RightOnly,
}

// Knit pattern of painted stockings. Saved by number once stockings are items: only append.
public enum StockingPattern
{
    Plain,
    Stripes,     // horizontal stripes all down the leg
    TopStripes,  // two stripes just below the band (over-knee socks)
    FishnetWide, // diamond net, skin shows through the holes
    FishnetFine,
}
