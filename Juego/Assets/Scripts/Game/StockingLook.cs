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
    public StockingTrim Trim; // mesh trim on the band top: bat wings, fur roll or ruffle
    public Color TrimColor;   // trim and lacing cord colour; alpha 0 uses Color
    public bool Bell;         // a bell hanging from the band front
    public StockingStrap Strap; // thigh strap: leather with a buckle, or a gold armlet
    public Color StrapColor;  // leather strap colour; alpha 0 = brown
    public Color MetalColor;  // buckle, bell, gold armlet and armour; alpha 0 = gold (steel for armour)
    public bool Armour;       // shin, knee and thigh plates over the stocking
    public bool Lacing;       // laced slit down the outer thigh, skin between crossed cords
}

// Mesh trims on a stocking band top. Saved by number once stockings are items: only append.
public enum StockingTrim
{
    None,
    BatWings,
    Fur,
    Ruffle,
}

// Thigh strap around the stocking. Saved by number: only append.
public enum StockingStrap
{
    None,
    Leather,
    Gold,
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
    Ripped,      // holes and ladders, battle-worn
    BackSeam,    // dark seam up the back
    Gradient,    // Color at the ankle fading to Color2 at the top
    Split,       // front Color, back Color2 (medieval mi-parti hose)
    Damask,      // Color2 damask medallions on Color
    Runes,       // a column of Color2 glyphs down the front
    Argyle,      // Color / Color2 diamonds, BandColor overstripes
    Stirrup,     // toes and heel bare
    Bandage,     // diagonal wraps from the ankle up, no band ring (wear it on one leg)
}
