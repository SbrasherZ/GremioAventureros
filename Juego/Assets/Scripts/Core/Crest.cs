using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum CrestShape { Heater, French, Spanish, Swiss, Kite, Round, English, Angular }

    // How the field is divided; the second colour's side is CrestRules.IsSecond.
    public enum CrestField
    {
        Plain, PerPale, PerFess, PerBend, PerBendSinister, Quarterly, Pale, Fess, Bend, Chevron, Chief, Bordure,
        Cross, Saltire, Gyronny, Chequy, Lozengy, Paly, Barry,
    }

    // Same order as the atlas of silhouettes (Resources/Escudo/figuras, made by herramientas/escudo/figuras.py). Saved by
    // number: new ones go at the end.
    public enum CrestFigure
    {
        Lion, Griffin, Wyvern, DragonHead, Wolf, Bear, Eagle, Stag, Raven, Owl, Unicorn, Pegasus, Rooster, Serpent,
        Castle, Tower, Crown, Sword, CrossedSwords, WingedSword, CrossedAxes, Hammer, Bow, Helmet, Fist, Chalice, Key,
        Oak, FleurDeLis, Rose, Sun, Moon, Star, PolarStar, Flame, Skull, Anvil, Anchor, Wheat, Harp, Book, Wings,
        Bull, Boar, Cat, Tiger, Cobra, Turtle, Koi, Spider, Scorpion, Bat,
        Phoenix, Hydra, Cerberus, Kraken, Minotaur, Medusa, Chimera, Basilisk, EasternDragon, CoiledDragon, NineTails, Oni, Mermaid, Golem,
        SummonCircle, Portal, Slime, CoreCrystal, GuildTag, Scroll, Potion, WizardHat, Grimoire, SwordInStone, Mimic, DemonCrown, Fairy, Gem,
        RuneFire, RuneTide, RuneGale, RuneStone, RuneStar, RuneGate, AllSeeingEye, EndlessKnot, Ouroboros, TwinSpirits, Elements, RuneTree,
        Trident, Scythe, RoundShield, Lantern, Lotus, Mountain, Mushroom, Laurel,
    }

    // How the editor sorts the figures; which are in each: CrestRules.Figures.
    public enum CrestGroup { Beasts, Mythical, Arms, Isekai, Runes, Symbols, Nature, Buildings }

    public enum CrestBanner { Straight, Swallowtail, Pointed, Rounded, TwoPoints, ThreePoints, Fringed }

    public enum CrestImage { None, Round, WholeField }

    /// <summary>
    /// A guild's arms: shield, field, figure and colours, and the cut of its banners. Saved as is (public fields only).
    /// </summary>
    public sealed class Crest
    {
        public CrestShape Shape;
        public CrestField Field;
        public CrestFigure Figure;
        public int Size = CrestTuning.MediumSize; // 0 small .. 2 large
        public int Count = 1;                     // 1 to 3 figures
        public int FieldColor, SecondColor, FigureColor, BorderColor; // CrestTuning.Palette indices
        public CrestBanner Banner;
        // A picture in place of the figure: a file name in the guild's picture folder. The drawn figure stays chosen and
        // stands in when the file is missing.
        public CrestImage Image;
        public string ImageFile;

        public bool HasImage => Image != CrestImage.None && !string.IsNullOrEmpty(ImageFile);

        public Crest Clone() => (Crest)MemberwiseClone();

        /// <summary>Everything that changes how it looks, for caches and comparisons.</summary>
        public string Key() => string.Join(".", (int)Shape, (int)Field, (int)Figure, Size, Count, FieldColor, SecondColor, FigureColor,
            BorderColor, (int)Banner, (int)Image, HasImage ? ImageFile : "");

        public static Crest FromSeed(int seed) => Random(new Random(seed));

        /// <summary>A legible crest: light on dark or dark on light, one figure on most of them.</summary>
        public static Crest Random(Random rng)
        {
            var c = new Crest
            {
                Shape = (CrestShape)rng.Next(Enum.GetValues(typeof(CrestShape)).Length),
                Field = (CrestField)rng.Next(Enum.GetValues(typeof(CrestField)).Length),
                Figure = (CrestFigure)rng.Next(Enum.GetValues(typeof(CrestFigure)).Length),
                Banner = (CrestBanner)rng.Next(Enum.GetValues(typeof(CrestBanner)).Length),
                Size = rng.Next(CrestTuning.MediumSize, CrestTuning.Sizes),
                Count = rng.NextDouble() < CrestTuning.RandomRepeatChance ? rng.Next(2, CrestTuning.MaxCount + 1) : 1,
            };
            c.FieldColor = rng.Next(CrestTuning.Palette.Length);
            c.SecondColor = Pick(rng, i => CrestRules.Contrast(i, c.FieldColor) >= CrestTuning.RandomFieldContrast);
            c.FigureColor = Pick(rng, i => CrestRules.FigureContrast(c, i) >= CrestTuning.RandomFigureContrast);
            if (c.FigureColor < 0) c.FigureColor = CrestRules.BestAgainst(CrestRules.ColorsUnderFigure(c));
            c.BorderColor = Pick(rng, i => CrestRules.Contrast(i, c.FieldColor) >= CrestTuning.RandomFieldContrast);
            return c.Normalize();
        }

        static int Pick(Random rng, Func<int, bool> allowed)
        {
            var options = new List<int>();
            for (int i = 0; i < CrestTuning.Palette.Length; i++) if (allowed(i)) options.Add(i);
            return options.Count > 0 ? options[rng.Next(options.Count)] : -1;
        }

        /// <summary>Brings a hand-edited or half-chosen crest back to one that can be drawn and read.</summary>
        public Crest Normalize()
        {
            if (!Enum.IsDefined(typeof(CrestShape), Shape)) Shape = CrestShape.Heater;
            if (!Enum.IsDefined(typeof(CrestField), Field)) Field = CrestField.Plain;
            if (!Enum.IsDefined(typeof(CrestFigure), Figure)) Figure = CrestFigure.Lion;
            if (!Enum.IsDefined(typeof(CrestBanner), Banner)) Banner = CrestBanner.Straight;
            if (!Enum.IsDefined(typeof(CrestImage), Image)) Image = CrestImage.None;
            Size = Clamp(Size, 0, CrestTuning.Sizes - 1);
            Count = Clamp(Count, 1, CrestTuning.MaxCount);
            int last = CrestTuning.Palette.Length - 1;
            FieldColor = Clamp(FieldColor, 0, last);
            SecondColor = Clamp(SecondColor, 0, last);
            FigureColor = Clamp(FigureColor, 0, last);
            BorderColor = Clamp(BorderColor, 0, last);
            if (!CrestRules.IsImageName(ImageFile)) ImageFile = null;
            if (ImageFile == null) Image = CrestImage.None;
            if (SecondColor == FieldColor) SecondColor = CrestRules.BestAgainst(FieldColor);
            if (!CrestRules.FigureColorAllowed(this, FigureColor))
                FigureColor = CrestRules.BestAgainst(CrestRules.ColorsUnderFigure(this));
            return this;
        }

        static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
    }

    public static class CrestTuning
    {
        public const int Sizes = 3, MediumSize = 1, MaxCount = 3;
        public const double RandomRepeatChance = 0.2;
        public const double RandomFieldContrast = 2.0;   // between the two field colours and against the border
        public const double RandomFigureContrast = 3.0;  // a random crest's figure against what it lies on
        public const double OutlineBelowContrast = 1.8;  // less than this and the figure gets a fine line round it
        public const double UnderShare = 0.06;           // of the figure's box on a colour for it to count as lying on it

        // Heraldic tinctures and a few dyes more: gold, silver, gules, azure, sable, vert, purpure, then the rest.
        public static readonly (byte R, byte G, byte B)[] Palette =
        {
            (224, 172, 48), (232, 232, 226), (172, 26, 30), (28, 62, 150), (26, 25, 28), (30, 108, 52), (98, 38, 118),
            (214, 104, 28), (92, 156, 206), (98, 16, 32), (116, 72, 40), (18, 124, 122), (206, 96, 132), (112, 118, 126),
            (240, 222, 180), (16, 28, 66),
        };

        // Shield space: x -0.5 to 0.5, y -0.6 (tip) to 0.55 (top). Banner space: same x, the figure's centre at y 0.
        public const float ShieldTop = 0.55f, ShieldBottom = -0.6f;
        public const float BannerLength = 2.1f, BannerTop = 0.86f, BannerBottom = BannerTop - BannerLength;
        public const float ChiefDepth = 0.28f, BordureWidth = 0.1f;
        public const float ClothFigureScale = 1.3f; // the banner has more room round the figures
        internal static readonly float[][] BoxSides = // by count - 1, then size
            { new[] { 0.48f, 0.62f, 0.76f }, new[] { 0.28f, 0.34f, 0.40f }, new[] { 0.26f, 0.32f, 0.37f } };
    }

    /// <summary>One figure's square on the shield or banner.</summary>
    public readonly struct CrestBox
    {
        public readonly float X, Y, Side;
        public CrestBox(float x, float y, float side) { X = x; Y = y; Side = side; }
    }

    public static class CrestRules
    {
        static readonly CrestFigure[][] ByGroup = // CrestGroup order
        {
            new[]
            {
                CrestFigure.Lion, CrestFigure.Wolf, CrestFigure.Bear, CrestFigure.Eagle, CrestFigure.Stag, CrestFigure.Raven, CrestFigure.Owl,
                CrestFigure.Rooster, CrestFigure.Bull, CrestFigure.Boar, CrestFigure.Cat, CrestFigure.Tiger, CrestFigure.Cobra,
                CrestFigure.Turtle, CrestFigure.Koi, CrestFigure.Spider, CrestFigure.Scorpion, CrestFigure.Bat,
            },
            new[]
            {
                CrestFigure.Griffin, CrestFigure.Wyvern, CrestFigure.DragonHead, CrestFigure.Unicorn, CrestFigure.Pegasus, CrestFigure.Serpent,
                CrestFigure.Phoenix, CrestFigure.Hydra, CrestFigure.Cerberus, CrestFigure.Kraken, CrestFigure.Minotaur, CrestFigure.Medusa,
                CrestFigure.Chimera, CrestFigure.Basilisk, CrestFigure.EasternDragon, CrestFigure.CoiledDragon, CrestFigure.NineTails,
                CrestFigure.Oni, CrestFigure.Mermaid, CrestFigure.Golem,
            },
            new[]
            {
                CrestFigure.Sword, CrestFigure.CrossedSwords, CrestFigure.WingedSword, CrestFigure.CrossedAxes, CrestFigure.Hammer,
                CrestFigure.Bow, CrestFigure.Helmet, CrestFigure.Fist, CrestFigure.Anvil, CrestFigure.Anchor, CrestFigure.Harp,
                CrestFigure.Trident, CrestFigure.Scythe, CrestFigure.RoundShield, CrestFigure.Lantern,
            },
            new[]
            {
                CrestFigure.SummonCircle, CrestFigure.Portal, CrestFigure.Slime, CrestFigure.CoreCrystal, CrestFigure.GuildTag,
                CrestFigure.Scroll, CrestFigure.Potion, CrestFigure.WizardHat, CrestFigure.Grimoire, CrestFigure.SwordInStone,
                CrestFigure.Mimic, CrestFigure.DemonCrown, CrestFigure.Fairy, CrestFigure.Gem,
            },
            new[]
            {
                CrestFigure.RuneFire, CrestFigure.RuneTide, CrestFigure.RuneGale, CrestFigure.RuneStone, CrestFigure.RuneStar,
                CrestFigure.RuneGate, CrestFigure.AllSeeingEye, CrestFigure.EndlessKnot, CrestFigure.Ouroboros, CrestFigure.TwinSpirits,
                CrestFigure.Elements, CrestFigure.RuneTree,
            },
            new[]
            {
                CrestFigure.Crown, CrestFigure.Chalice, CrestFigure.Key, CrestFigure.FleurDeLis, CrestFigure.Sun, CrestFigure.Moon,
                CrestFigure.Star, CrestFigure.PolarStar, CrestFigure.Skull, CrestFigure.Book, CrestFigure.Wings,
            },
            new[]
            {
                CrestFigure.Oak, CrestFigure.Rose, CrestFigure.Flame, CrestFigure.Wheat, CrestFigure.Lotus, CrestFigure.Mountain,
                CrestFigure.Mushroom, CrestFigure.Laurel,
            },
            new[] { CrestFigure.Castle, CrestFigure.Tower },
        };

        public static IReadOnlyList<CrestFigure> Figures(CrestGroup group) => ByGroup[(int)group];

        public static CrestGroup GroupOf(CrestFigure figure) => (CrestGroup)Array.FindIndex(ByGroup, g => Array.IndexOf(g, figure) >= 0);

        /// <summary>Whether a point of the field takes the second colour. edge: distance inwards from the rim.</summary>
        public static bool IsSecond(CrestField field, float x, float y, float edge, float top, float bottom)
        {
            float mid = (top + bottom) / 2, height = top - bottom;
            switch (field)
            {
                case CrestField.PerPale: return x > 0;
                case CrestField.PerFess: return y < 0;
                case CrestField.PerBend: return y - mid < -x * height;
                case CrestField.PerBendSinister: return y - mid < x * height;
                case CrestField.Quarterly: return (x > 0) == (y > 0);
                case CrestField.Pale: return Math.Abs(x) < 0.17f;
                case CrestField.Fess: return Math.Abs(y) < 0.18f;
                case CrestField.Bend: return Math.Abs(x + y) < 0.2f;
                case CrestField.Chevron: return Math.Abs(y + 0.95f * Math.Abs(x) - 0.1f) < 0.17f;
                case CrestField.Chief: return y > top - CrestTuning.ChiefDepth;
                case CrestField.Bordure: return edge < CrestTuning.BordureWidth;
                case CrestField.Cross: return Math.Abs(x) < 0.11f || Math.Abs(y) < 0.11f;
                case CrestField.Saltire: return Math.Abs(Math.Abs(x) - Math.Abs(y)) < 0.145f;
                case CrestField.Gyronny: return ((int)Math.Floor(Math.Atan2(y, x) / (Math.PI / 4)) & 1) == 0;
                case CrestField.Chequy: return ((Cell(x, 1f / 6, 0) + Cell(y, 1f / 6, 0)) & 1) == 0;
                case CrestField.Lozengy: return ((Cell(x + y * 0.62f, 0.25f, 0.125f) + Cell(x - y * 0.62f, 0.25f, 0.125f)) & 1) == 0;
                case CrestField.Paly: return (Cell(x, 1f / 6, 0) & 1) == 0;
                case CrestField.Barry: return (Cell(y - top, 1.15f / 7, 0) & 1) == 0;
                default: return false;
            }
        }

        static int Cell(float v, float size, float shift) => (int)Math.Floor((v + shift) / size);

        /// <summary>Where the figures go, around the point (0, 0) of the shield or banner.</summary>
        public static CrestBox[] Boxes(Crest c, bool cloth = false)
        {
            float side = CrestTuning.BoxSides[c.Count - 1][c.Size], y = 0.02f;
            if (c.Field == CrestField.Chief) { y = -0.12f; side *= 0.86f; }
            else if (c.Field == CrestField.Bordure) side *= 0.86f;
            if (cloth) side = Math.Min(side * CrestTuning.ClothFigureScale, c.Count == 1 ? 0.84f : 0.42f);
            else if (c.Shape == CrestShape.Round) side *= 0.9f; // no corners to fill
            switch (c.Count)
            {
                case 2: return new[] { new CrestBox(-side * 0.56f, y, side), new CrestBox(side * 0.56f, y, side) };
                case 3:
                    return new[] { new CrestBox(-side * 0.56f, y + side * 0.5f, side), new CrestBox(side * 0.56f, y + side * 0.5f, side),
                        new CrestBox(0, y - side * 0.56f, side) };
                default: return new[] { new CrestBox(0, y, side) };
            }
        }

        /// <summary>The field colours the figures lie on.</summary>
        public static int[] ColorsUnderFigure(Crest c)
        {
            if (c.Field == CrestField.Plain) return new[] { c.FieldColor };
            const int Steps = 12;
            int second = 0, all = 0;
            foreach (var box in Boxes(c))
                for (int i = 0; i < Steps; i++)
                    for (int j = 0; j < Steps; j++)
                    {
                        float x = box.X + box.Side * 0.43f * (2f * i / (Steps - 1) - 1), y = box.Y + box.Side * 0.43f * (2f * j / (Steps - 1) - 1);
                        all++;
                        if (IsSecond(c.Field, x, y, 1f, CrestTuning.ShieldTop, CrestTuning.ShieldBottom)) second++;
                    }
            double share = (double)second / all;
            if (share < CrestTuning.UnderShare) return new[] { c.FieldColor };
            return share > 1 - CrestTuning.UnderShare ? new[] { c.SecondColor } : new[] { c.FieldColor, c.SecondColor };
        }

        public static bool FigureColorAllowed(Crest c, int color) => Array.IndexOf(ColorsUnderFigure(c), color) < 0;

        /// <summary>The figure's contrast, in that colour, against the worst of the colours it lies on.</summary>
        public static double FigureContrast(Crest c, int color)
        {
            double worst = double.MaxValue;
            foreach (int under in ColorsUnderFigure(c)) worst = Math.Min(worst, Contrast(color, under));
            return worst;
        }

        /// <summary>The palette index of the line drawn round the figure, or -1 when it reads without one.</summary>
        public static int OutlineColor(Crest c) =>
            FigureContrast(c, c.FigureColor) >= CrestTuning.OutlineBelowContrast ? -1 : BestAgainst(c.FigureColor);

        /// <summary>The colour that reads best on all the given ones.</summary>
        public static int BestAgainst(params int[] colors)
        {
            int best = 0;
            double bestContrast = -1;
            for (int i = 0; i < CrestTuning.Palette.Length; i++)
            {
                double worst = double.MaxValue;
                foreach (int c in colors) worst = Math.Min(worst, Contrast(i, c));
                if (worst > bestContrast) { bestContrast = worst; best = i; }
            }
            return best;
        }

        /// <summary>WCAG contrast ratio of two palette colours, 1 (the same) to 21.</summary>
        public static double Contrast(int a, int b)
        {
            double la = Luminance(a), lb = Luminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }

        static double Luminance(int i)
        {
            var (r, g, b) = CrestTuning.Palette[i];
            return 0.2126 * Linear(r) + 0.7152 * Linear(g) + 0.0722 * Linear(b);
        }

        static double Linear(byte v)
        {
            double s = v / 255.0;
            return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        /// <summary>A bare file name of ours: a save file must never point anywhere else on the disk.</summary>
        public static bool IsImageName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 64 || name.Length < 5 || !name.EndsWith(".png", StringComparison.Ordinal)) return false;
            for (int i = 0; i < name.Length - 4; i++)
            {
                char ch = name[i];
                if (!(ch >= 'a' && ch <= 'z' || ch >= '0' && ch <= '9' || ch == '_' || ch == '-')) return false;
            }
            return true;
        }
    }
}
