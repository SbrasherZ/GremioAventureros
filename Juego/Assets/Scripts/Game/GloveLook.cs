using UnityEngine;

// How far a glove or sleeve reaches over the hand. Saved by number once gloves are items: only append.
public enum GloveHand
{
    None,       // ends on the forearm at GloveLook.To (detached sleeves)
    Fingerless, // the hand up to the knuckles, thumb free from its first joint
    Full,       // the whole hand, fingers included
    BackPoint,  // the back of the hand in a point to the middle knuckle, palm free (bridal gauntlets)
}

// Knit pattern of painted gloves. Saved by number: only append.
public enum GlovePattern
{
    Plain,
    Stripes, // Color / Color2 rings down the arm
    Fishnet, // diamond net, skin shows through the holes
    Lace,    // the stockings' lace, skin shows through the holes
}

// Parameters for painted gloves, arm warmers and detached sleeves on the arm skin (Gremio/AnimeToon), with
// small skinned mesh parts (top band, finger loop, metal hoops, straps, ruffle, wings, studs). A civil
// accessory: no rarity, the colours are the crafter's.
public struct GloveLook
{
    public static readonly GloveLook None = default;

    public Color Color;        // fabric colour; alpha > 0.5 turns the glove on
    public float From;         // top edge in arm position (0 shoulder, 1 wrist)
    public float To;           // lower edge in arm position, only with GloveHand.None
    public GloveHand Hand;
    public GlovePattern Pattern;
    public Color Color2;       // stripes and the edge trim
    public float Sheer;        // opacity of the plain fabric (0 = opaque, the default)
    public float Cuff;         // ribbed cuff at the top edge, and over the hand when fingerless (m); 0 none
    public Color CuffColor;    // alpha 0 = Color
    public float Trim;         // Color2 trim stripe along the top edge, and the lower edge of a sleeve (m); 0 none
    public Color BandColor;    // the band ring on the top edge; alpha 0 = Color
    public bool FingerLoop;    // a loop round the middle finger, tied to the glove point
    public int Rings;          // metal hoops round the arm from RingsAt down
    public float RingsAt;      // first hoop, arm position
    public int Straps;         // leather straps with buckles, from the wrist up
    public bool Ruffle;        // flared ruffle above the top edge
    public bool Wings;         // a small wing on the outside of each wrist
    public bool Studs;         // a row of metal studs round the wrist
    public Color MetalColor;   // hoops, buckles, studs; alpha 0 = gold
    public Color LeatherColor; // straps; alpha 0 = brown
    public Color TrimColor;    // ruffle and wings; alpha 0 = Color
    public StockingSides Sides; // both arms (default) or one
}
