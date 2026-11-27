using UnityEngine;

// Fabric type for painted underwear drawn on HumanBody by Gremio/AnimeToon.
// Saved by number once underwear becomes items: only append, never reorder or remove.
public enum UnderFabric
{
    Knit,
    Satin,
    Lace,
    Nylon,
    Tulle,
    Linen,
}

// Surface pattern for painted underwear. Saved by number: only append.
public enum UnderPattern
{
    Plain,
    Stripes, // horizontal stripes (e.g. shimapan)
    Dots,    // staggered polka dots
}

// Edge trim along underwear openings and waistbands. Saved by number: only append.
public enum UnderTrim
{
    None,
    Elastic,  // ribbed elastic band with twin-needle stitch
    LaceTrim, // geometric lace trim with scalloped outer edge
    Picot,    // small loops just outside the edge
    Cord,     // rolled drawstring / tie cord
}

// Top garment style (women only; forced to None on men). Saved by number: only append.
public enum UnderTop
{
    None,
    Cups,     // bra cups with under band and optional straps
    Triangle, // bikini triangles with string band and optional halter straps
    Bandeau,  // straight band all around the chest
    Sarashi,  // wide wrapped cloth band with diagonal wrap lines
    Corset,   // boned torso band with sweetheart cups and back criss-cross lacing
    Suit,     // one-piece swimsuit from leg openings to neckline and armholes
}

// Parameters for painted underwear drawn on the body skin mesh by Gremio/AnimeToon.
public class UnderwearLook
{
    public Color Color;       // main fabric colour
    public Color Color2;      // pattern colour (stripes, dots)
    public Color TrimColor;   // trim colour; alpha 0 = Color slightly lighter
    public UnderFabric Fabric;
    public UnderPattern Pattern;
    public UnderTrim Trim;
    public float BandWidth;   // trim width along edges (m)

    // Bottom shape (metres in bind pose relative to crotch, lateral u = |s| / HipHalfWidth)
    public bool HasBottom = true;
    public float WaistFront;  // front waist height above crotch (m)
    public float WaistBack;   // back waist height above crotch (m)
    public float SideHeight;  // leg opening peak height at u = 1 (m)
    public float GussetFront; // front gusset half-width in u units at crotch
    public float GussetBack;  // back gusset half-width in u units at crotch
    public float TaperFront;  // front gusset growth per metre of height (u / m)
    public float TaperBack;   // back gusset growth per metre of height (u / m)
    public float CurveFront;  // front leg opening exponent (lower = higher cut)
    public float CurveBack;   // back leg opening exponent (low = cheeky / thong)
    public float LegDrop;     // thigh coverage depth below crotch (m; > 0 for boxers, culotte, braies)

    // Top shape (women only)
    public UnderTop TopStyle;
    public float CupRadius;    // horizontal cup radius / triangle half-width at base (m)
    public float CupLower;     // lower cup reach as a multiple of CupRadius
    public float CupUpper;     // upper cup reach as a multiple of CupRadius
    public float CupDepth;     // forward depth behind nipple plane where cups end (m)
    public float TopBandWidth; // under-bust band width (m); 0 = none
    public float StrapWidth;   // shoulder strap width (m); 0 = strapless
    public float StrapOffset;  // lateral shift of strap from nipple |s| (m)
    public bool Halter;        // straps angle to neck (Cups/Triangle) or racerback (Suit)
    public float NeckFront;    // Suit front neckline relative to nipple height (m)
    public float NeckBack;     // Suit back neckline relative to nipple height (m)
    public float ArmholeU;     // Suit armhole lateral cutoff in u units
    public bool NameTag;       // white chest name patch (school swimsuits)
    public bool FrontFlap;     // lower-belly flap seam with subtle shadow (old school swimsuit)
    public float FlapHeight;   // height of the front flap seam above crotch (m)
    public float CorsetLow;    // lower edge height of a corset above crotch (m)

    // Sheer overlay (babydoll, negligee)
    public UnderFabric OverlayFabric;
    public Color OverlayColor; // alpha 0 = none
    public float OverlayHem;   // bottom edge height relative to crotch (m)
    public float OverlaySplit; // front split half-width at the hem in u units

    // Bust physics support (0..1: strings 0.2, bikini 0.4, bra 0.7, corset or tight top 1; decision of 2026-11-23).
    public float BustSupport;

    // 3D garment worn over the painted look (Resources/Armaduras/<Piece>_f, banador_f.py): thin cloth that bridges where
    // paint followed every curve. null = painted only. The paint stays under it as the fallback. Women only for now.
    public string Piece;

    public UnderwearLook Clone() => (UnderwearLook)MemberwiseClone();
}
