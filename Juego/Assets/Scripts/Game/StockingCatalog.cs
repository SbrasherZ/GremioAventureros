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
    public const float BandageTop = 0.45f; // bandages wrap up to just under the knee (m)
    public const float RunesSheer = 0.9f; // rune stockings: dense knit so the glyphs read
    // Men's socks and hose (the male bind pose is taller: these heights are measured on the male leg)
    public const float AnkleSockTop = 0.13f; // ankle sock, just over the ankle bone (m)
    public const float CrewSockTop = 0.27f; // crew sock, mid calf (m)
    public const float MaleKneeTop = 0.48f; // wool hose tied just under the male knee (m)
    public const float MaleHoseTop = 0.80f; // separate hose up to the top of the male thigh, pointed to the belt (m)

    static readonly Color Nude = new Color(0.80f, 0.62f, 0.50f, 1f);
    static readonly Color Black = new Color(0.075f, 0.075f, 0.085f, 1f);
    static readonly Color White = new Color(0.92f, 0.92f, 0.94f, 1f);
    static readonly Color SkyBlue = new Color(0.55f, 0.80f, 0.95f, 1f);
    static readonly Color Pink = new Color(0.97f, 0.58f, 0.72f, 1f);
    static readonly Color Navy = new Color(0.12f, 0.14f, 0.25f, 1f);
    static readonly Color Plum = new Color(0.36f, 0.12f, 0.42f, 1f);
    static readonly Color Crimson = new Color(0.55f, 0.08f, 0.12f, 1f);
    static readonly Color Gold = new Color(0.95f, 0.75f, 0.30f, 1f);
    static readonly Color Cream = new Color(0.93f, 0.88f, 0.76f, 1f);
    static readonly Color DarkGrey = new Color(0.22f, 0.21f, 0.25f, 1f);
    static readonly Color Bone = new Color(0.90f, 0.87f, 0.80f, 1f);
    static readonly Color NightPurple = new Color(0.12f, 0.06f, 0.16f, 1f);
    static readonly Color Flax = new Color(0.80f, 0.74f, 0.60f, 1f); // undyed linen
    static readonly Color WoolBrown = new Color(0.36f, 0.25f, 0.17f, 1f);
    static readonly Color Moss = new Color(0.27f, 0.33f, 0.20f, 1f);

    // What an adventurer wears under the school skirt, by her seed (author, 2026-12-27: short, long and tights, white or dark).
    public const float LooseSockTop = 0.34f; // loose socks of the nineties, mid calf (m)
    public const float SchoolAnkleTop = 0.17f; // short sock showing a hand over the loafer (m)
    public const double SchoolAnkleShare = 0.10, SchoolCrewShare = 0.15, SchoolLooseShare = 0.10, SchoolKneeShare = 0.30, SchoolOverKneeShare = 0.15; // the rest: tights
    public const double SchoolWhiteShare = 0.45, SchoolNavyShare = 0.30; // of the socks; the rest are black
    public const double SchoolWhiteTightsShare = 0.2;                    // the rest are black, half of them opaque
    public const float SchoolTightsSheer = 0.92f; // 80 den: at SheerThick they read as bare legs on dark skin
    const int SchoolSeedSalt = 0x50C5;

    public static StockingLook School(int seed)
    {
        var rng = new System.Random(seed ^ SchoolSeedSalt);
        double length = rng.NextDouble(), colour = rng.NextDouble();
        bool opaque = rng.Next(2) == 0;
        if ((length -= SchoolLooseShare) < 0) return Loose; // always white, as they were worn
        float top = length < SchoolAnkleShare ? SchoolAnkleTop
            : length < SchoolAnkleShare + SchoolCrewShare ? CrewSockTop
            : length < SchoolAnkleShare + SchoolCrewShare + SchoolKneeShare ? KneeSockTop
            : length < SchoolAnkleShare + SchoolCrewShare + SchoolKneeShare + SchoolOverKneeShare ? OverKneeLowTop : 0f;
        if (top <= 0f)
        {
            bool white = colour < SchoolWhiteTightsShare;
            return new StockingLook { Color = white ? White : Black, Sheer = white || opaque ? Opaque : SchoolTightsSheer, Tights = true, Welt = TightsPanty };
        }
        var sock = colour < SchoolWhiteShare ? White : colour < SchoolWhiteShare + SchoolNavyShare ? Navy : Black;
        return new StockingLook { Color = sock, Top = top, Sheer = Opaque, Band = StockingBand.Ribbed };
    }

    static readonly StockingLook Loose = new StockingLook { Color = White, Top = LooseSockTop, Sheer = Opaque, Band = StockingBand.Ribbed, Loose = true };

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
        ("Pantimedia de una pierna", new StockingLook { Color = Black, Sheer = SheerMedium, Tights = true, Welt = TightsPanty, Sides = StockingSides.LeftOnly }),
        ("Medias rotas", new StockingLook { Color = Black, Top = ThighHighTop, Sheer = SheerMedium, Pattern = StockingPattern.Ripped }),
        ("Medias de costura", new StockingLook { Color = Black, Top = ThighHighTop, Sheer = SheerFine, Welt = ThighHighWelt, Pattern = StockingPattern.BackSeam }),
        ("Medias en degradé", new StockingLook { Color = Black, Color2 = Plum, Top = ThighHighTop, Sheer = SheerThick, Pattern = StockingPattern.Gradient }),
        ("Calzas bicolor", new StockingLook { Color = Crimson, Color2 = Navy, Sheer = Opaque, Tights = true, Pattern = StockingPattern.Split }),
        ("Medias de damasco", new StockingLook { Color = Black, Color2 = DarkGrey, Top = ThighHighTop, Sheer = SheerThick, Band = StockingBand.Lace, Pattern = StockingPattern.Damask }),
        ("Medias de runas", new StockingLook { Color = Black, Color2 = Gold, Top = ThighHighTop, Sheer = RunesSheer, Band = StockingBand.Ribbed, Pattern = StockingPattern.Runes }),
        ("Medias argyle", new StockingLook { Color = Navy, Color2 = Cream, BandColor = Crimson, Top = OverKneeTop, Sheer = Opaque, Band = StockingBand.Ribbed, Pattern = StockingPattern.Argyle }),
        ("Medias de estribo", new StockingLook { Color = White, Top = ThighHighTop, Sheer = Opaque, Band = StockingBand.Ribbed, Pattern = StockingPattern.Stirrup }),
        ("Vendas", new StockingLook { Color = Bone, Top = BandageTop, Sheer = Opaque, Pattern = StockingPattern.Bandage }),
        ("Medias con cordón cruzado", new StockingLook { Color = Black, Top = ThighHighTop, Sheer = SheerMedium, Lacing = true, TrimColor = Crimson }),
        ("Medias de alas de murciélago", new StockingLook { Color = Black, Top = ThighHighTop, Sheer = SheerThick, Trim = StockingTrim.BatWings, TrimColor = NightPurple }),
        ("Medias con ribete de piel", new StockingLook { Color = White, Top = ThighHighTop, Sheer = Opaque, Band = StockingBand.Ribbed, Trim = StockingTrim.Fur, TrimColor = Cream }),
        ("Medias con volante", new StockingLook { Color = White, Top = ThighHighTop, Sheer = SheerMedium, Trim = StockingTrim.Ruffle, TrimColor = White }),
        ("Medias con cascabel", new StockingLook { Color = Black, Top = ThighHighTop, Sheer = Opaque, Band = StockingBand.Wide, BowColor = Crimson, Bell = true }),
        ("Medias de lana", new StockingLook { Color = DarkGrey, Top = ThighHighTop, Sheer = Opaque, Band = StockingBand.Ribbed }), // was the armoured stocking, now leg armour (HumanBody.SetLegPlates)
        ("Medias con correa de muslo", new StockingLook { Color = Black, Top = ThighHighTop, Sheer = SheerMedium, Strap = StockingStrap.Leather }),
        // Men's socks and medieval hose (2026-11-25): opaque wool or linen, plainer than the women's
        ("Calcetines tobilleros", new StockingLook { Color = White, Top = AnkleSockTop, Sheer = Opaque, Band = StockingBand.Ribbed }),
        ("Calcetines de caña", new StockingLook { Color = DarkGrey, Top = CrewSockTop, Sheer = Opaque, Band = StockingBand.Ribbed }),
        ("Medias de lana con liga", new StockingLook { Color = Moss, Top = MaleKneeTop, Sheer = Opaque, Band = StockingBand.Wide, BandColor = Crimson, BowColor = Crimson }), // the bow reads as the tied garter
        ("Calzas de lino", new StockingLook { Color = Flax, Sheer = Opaque, Tights = true, Welt = TightsPanty }),
        ("Calzas sueltas al cinto", new StockingLook { Color = WoolBrown, Top = MaleHoseTop, Sheer = Opaque, Garters = true }), // garter straps = the points tied to the belt
        ("Polainas de vendas", new StockingLook { Color = WoolBrown, Top = MaleKneeTop, Sheer = Opaque, Pattern = StockingPattern.Bandage }), // winingas, wrapped from the ankle to the knee
        ("Medias caídas", Loose),
    };
}
