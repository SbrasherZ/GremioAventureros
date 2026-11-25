using UnityEngine;

// The civil "Guantes" types: everything worn on the arm (accessories, no rarity). A type fixes the shape, pattern
// and parts; the colours are the crafter's (these are only defaults), and GloveLook.Sides is the player's option.
public static class GloveCatalog
{
    public const float WarmerFrom = 0.35f; // arm warmers start a hand under the shoulder (arm position)
    public const float NetFrom = 0.45f; // fishnet gloves start just above the elbow
    public const float LongFrom = 0.30f; // opera gloves reach high up the upper arm
    public const float ShortFrom = 0.85f; // short gloves: a hand above the wrist
    public const float SleeveFrom = 0.55f; // detached sleeve: just under the elbow...
    public const float SleeveTo = 1.0f; // ...to the wrist
    public const float RuffleFrom = 0.70f; // ruffled glove: mid forearm
    public const float WarmerCuff = 0.025f; // ribbed cuffs (m)
    public const float NetCell = 0.006f; // fishnet diamond pitch (m)
    public const float NetThread = 0.0007f; // fishnet thread (m)
    public const float StripePitch = 0.03f; // one stripe pair every 3 cm: 1.5 cm stripes (m)
    public const float GoldTrim = 0.012f; // trim stripe (m)
    public const float SleeveTrim = 0.015f;
    public const float LaceSheer = 0.85f; // lace gloves: the lace opacity where it is thread

    static readonly Color Black = new Color(0.075f, 0.075f, 0.085f, 1f);
    static readonly Color White = new Color(0.92f, 0.92f, 0.94f, 1f);
    static readonly Color Grey = new Color(0.78f, 0.78f, 0.80f, 1f);
    static readonly Color Navy = new Color(0.14f, 0.20f, 0.45f, 1f);
    static readonly Color Gold = new Color(0.95f, 0.75f, 0.30f, 1f);
    static readonly Color Silver = new Color(0.80f, 0.82f, 0.86f, 1f);
    static readonly Color Crimson = new Color(0.55f, 0.08f, 0.12f, 1f);
    static readonly Color Leather = new Color(0.28f, 0.16f, 0.10f, 1f);
    static readonly Color DarkLeather = new Color(0.16f, 0.10f, 0.07f, 1f);
    static readonly Color Green = new Color(0.45f, 0.75f, 0.35f, 1f);
    static readonly Color Pink = new Color(0.97f, 0.70f, 0.82f, 1f);

    // Saves store a type by its index here: only append, never reorder or remove.
    public static readonly (string Name, GloveLook Look)[] All =
    {
        ("Calentadores de rayas", new GloveLook { Color = White, Color2 = Black, CuffColor = Black, From = WarmerFrom, Hand = GloveHand.Fingerless, Pattern = GlovePattern.Stripes, Cuff = WarmerCuff }),
        ("Guantes de red con aro", new GloveLook { Color = Black, From = NetFrom, Hand = GloveHand.BackPoint, Pattern = GlovePattern.Fishnet, FingerLoop = true }),
        ("Guantes largos con aros", new GloveLook { Color = Black, MetalColor = Silver, From = LongFrom, Hand = GloveHand.BackPoint, FingerLoop = true, Rings = 2, RingsAt = 0.36f }),
        ("Guantes de cuero sin dedos", new GloveLook { Color = Leather, LeatherColor = DarkLeather, From = ShortFrom, Hand = GloveHand.Fingerless, Straps = 2 }),
        ("Guantes largos de ribete dorado", new GloveLook { Color = Navy, Color2 = Gold, From = LongFrom, Hand = GloveHand.Full, Trim = GoldTrim }),
        ("Guantes de volado", new GloveLook { Color = Crimson, From = RuffleFrom, Hand = GloveHand.Full, Ruffle = true, Studs = true, MetalColor = Silver }),
        ("Mangas con bandas doradas", new GloveLook { Color = Green, Color2 = Gold, From = SleeveFrom, To = SleeveTo, Hand = GloveHand.None, Trim = SleeveTrim }),
        ("Guantes largos de ribete rojo", new GloveLook { Color = White, Color2 = Crimson, From = LongFrom, Hand = GloveHand.Full, Trim = GoldTrim, BandColor = Gold }),
        ("Guantes con alitas", new GloveLook { Color = Pink, TrimColor = White, From = LongFrom, Hand = GloveHand.Full, Wings = true, Rings = 1, RingsAt = 0.95f }),
        ("Guantes cortos de encaje", new GloveLook { Color = White, From = ShortFrom, Hand = GloveHand.Full, Pattern = GlovePattern.Lace, Sheer = LaceSheer }),
    };
}
