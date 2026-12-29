using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// The person (height, build, skin, hair) and the clothes of each class, built into one kit per body part.
// Every kit works in absolute body coordinates of the base 1.8 m figure (metres above the floor, facing +z, right hand +x):
// it was pushed by minus its joint, so the part lands on its pivot. Colours come from small palettes, so materials are shared.
public partial class AdventurerFigure
{
    const float Depth = 0.66f; // front-to-back over side-to-side, for the torso
    const float VroidQuiverRise = 0.14f; // figure units a quiver sits higher on the VRoid back than on the old puppet's
    const float BadgeX = -0.075f, BadgeY = 1.37f; // the rank plate: on the left of the chest (x times the build)

    sealed class Look
    {
        const float FemaleHeightDrop = 0.07f;
        const float FemaleShoulderScale = 0.92f; // 8 % narrower
        const float FemaleHipScale = 1.06f;      // 6 % wider
        const double FemaleLongHairChance = 0.70, MaleLongHairChance = 0.20;
        const double MaleBeardChance = 0.30, DefaultBeardChance = 0.22;
        static readonly int[] LongHairStyles = { 1, 2, 7 }; // long, ponytail, braids
        static readonly int[] ShortHairStyles = { 0, 3, 4, 5, 6, 8 }; // short, bun, spiky, bald, mohawk, fringe

        public float Height, Width, ShoulderScale = 1, HipScale = 1;
        public Color Skin, Hair, Dye, Dye2;
        public int HairStyle;
        public int HairVariant; // which VRoid hair of the style (VroidHairFor); own generator so R keeps its order
        public bool Beard;
        public int Gear;    // goblins: what they wear on top (AdventurerFigure.CreateGoblin)
        public Color? Eye;  // goblins: a glowing eye colour (their element)
        public System.Random R; // later choices (variants) keep drawing from it, in a fixed order

        static readonly Color[] Skins =
        {
            new Color(0.99f, 0.86f, 0.76f), new Color(0.96f, 0.79f, 0.66f), new Color(0.9f, 0.7f, 0.54f), new Color(0.8f, 0.58f, 0.41f),
            new Color(0.66f, 0.46f, 0.31f), new Color(0.5f, 0.33f, 0.22f), new Color(0.38f, 0.25f, 0.17f),
        };
        // Of a hundred women, how many have each skin: mostly fair, as in anime, with every tone still there (author, 2026-12-28).
        static readonly int[] WomensSkins = { 34, 28, 18, 10, 5, 3, 2 };
        static int WomensSkin(int roll)
        {
            int i = 0;
            while (roll >= WomensSkins[i]) roll -= WomensSkins[i++];
            return i;
        }
        static readonly Color[] NaturalHair =
        {
            new Color(0.08f, 0.07f, 0.07f), new Color(0.2f, 0.13f, 0.08f), new Color(0.38f, 0.24f, 0.13f), new Color(0.56f, 0.24f, 0.1f),
            new Color(0.86f, 0.7f, 0.4f), new Color(0.92f, 0.9f, 0.82f), new Color(0.55f, 0.55f, 0.57f),
        };
        // Isekai: summoned heroes with storybook hair.
        static readonly Color[] BrightHair =
        {
            new Color(0.22f, 0.36f, 0.78f), new Color(0.92f, 0.52f, 0.68f), new Color(0.26f, 0.58f, 0.38f), new Color(0.72f, 0.66f, 0.9f),
            new Color(0.78f, 0.14f, 0.12f), new Color(0.3f, 0.75f, 0.8f),
        };
        // The main dye of each attire: the palette that makes a class read at a glance (Attire order).
        static readonly Color[][] Dyes =
        {
            new[] { new Color(0.62f, 0.13f, 0.1f), new Color(0.48f, 0.2f, 0.1f), new Color(0.72f, 0.38f, 0.12f), new Color(0.22f, 0.36f, 0.2f), new Color(0.38f, 0.2f, 0.42f) },
            new[] { new Color(0.14f, 0.24f, 0.62f), new Color(0.62f, 0.1f, 0.12f), new Color(0.9f, 0.88f, 0.82f), new Color(0.1f, 0.36f, 0.26f), new Color(0.12f, 0.12f, 0.14f) },
            new[] { new Color(0.88f, 0.46f, 0.12f), new Color(0.8f, 0.15f, 0.12f), new Color(0.93f, 0.91f, 0.86f), new Color(0.2f, 0.2f, 0.26f), new Color(0.26f, 0.42f, 0.78f) },
            new[] { new Color(0.16f, 0.16f, 0.18f), new Color(0.26f, 0.15f, 0.3f), new Color(0.12f, 0.26f, 0.18f), new Color(0.3f, 0.21f, 0.15f), new Color(0.36f, 0.1f, 0.12f) },
            new[] { new Color(0.2f, 0.42f, 0.18f), new Color(0.42f, 0.44f, 0.2f), new Color(0.38f, 0.27f, 0.16f), new Color(0.55f, 0.46f, 0.28f), new Color(0.14f, 0.32f, 0.3f) },
            new[] { new Color(0.18f, 0.26f, 0.68f), new Color(0.46f, 0.2f, 0.68f), new Color(0.1f, 0.46f, 0.52f), new Color(0.62f, 0.12f, 0.22f), new Color(0.13f, 0.13f, 0.38f) },
            new[] { new Color(0.09f, 0.08f, 0.11f), new Color(0.24f, 0.08f, 0.3f), new Color(0.36f, 0.05f, 0.08f), new Color(0.05f, 0.2f, 0.2f), new Color(0.16f, 0.16f, 0.17f) },
            new[] { new Color(0.96f, 0.94f, 0.89f), new Color(0.93f, 0.92f, 0.97f), new Color(0.98f, 0.95f, 0.84f) },
            new[] { new Color(0.14f, 0.24f, 0.5f), new Color(0.42f, 0.12f, 0.16f), new Color(0.15f, 0.34f, 0.27f) },
            new[] { new Color(0.42f, 0.33f, 0.22f) },
            new[] { new Color(0.84f, 0.78f, 0.65f), new Color(0.78f, 0.72f, 0.60f), new Color(0.72f, 0.65f, 0.54f) },
        };
        static readonly Color[] Accents =
        {
            new Color(0.86f, 0.66f, 0.22f), new Color(0.75f, 0.14f, 0.14f), new Color(0.2f, 0.36f, 0.75f), new Color(0.24f, 0.55f, 0.3f),
            new Color(0.55f, 0.25f, 0.65f), new Color(0.92f, 0.9f, 0.84f), new Color(0.1f, 0.5f, 0.55f), new Color(0.9f, 0.5f, 0.15f),
        };

        const int HairVariantSalt = 0x5A17, HairVariantRange = 1 << 16;
        public const int HairStyles = 9; // short, long, ponytail, bun, spiky, bald, mohawk, braids, fringe

        public static Look Of(Attire attire, int seed, Gender? gender = null)
        {
            var r = new System.Random(seed);
            var l = new Look { R = r };
            l.Height = 1.7f + 0.2f * (float)r.NextDouble();
            l.Width = new[] { 0.92f, 1f, 1.1f }[r.Next(3)];
            l.Skin = gender == Gender.Female && attire != Attire.Goblin ? Skins[WomensSkin(r.Next(100))] : Skins[r.Next(Skins.Length)];
            l.Hair = r.NextDouble() < 0.3 ? BrightHair[r.Next(BrightHair.Length)] : NaturalHair[r.Next(NaturalHair.Length)];
            bool gendered = gender.HasValue && attire != Attire.Goblin && attire != Attire.Receptionist && attire != Attire.Worker;
            l.HairStyle = gendered
                ? PickHairStyle(r.NextDouble(), gender.Value == Gender.Female ? FemaleLongHairChance : MaleLongHairChance)
                : r.Next(HairStyles);
            l.HairVariant = new System.Random(seed ^ HairVariantSalt).Next(HairVariantRange);
            double beardRoll = r.NextDouble();
            l.Beard = gendered ? (gender.Value == Gender.Male && beardRoll < MaleBeardChance) : beardRoll < DefaultBeardChance;
            if (gendered && gender.Value == Gender.Female)
            {
                l.Height -= FemaleHeightDrop;
                l.ShoulderScale = FemaleShoulderScale;
                l.HipScale = FemaleHipScale;
            }
            if (attire == Attire.Goblin)
            {
                // Short and broad; the skin is given by the caller. Bald, a crest or spikes of dark hair.
                l.Height = 1.38f + 0.12f * (float)r.NextDouble();
                l.Width = new[] { 1.05f, 1.12f }[r.Next(2)];
                l.Hair = NaturalHair[r.Next(3)];
                l.HairStyle = new[] { 5, 5, 6, 4 }[r.Next(4)];
                l.Beard = false;
                l.Dye = Dyes[(int)Attire.Warrior][r.Next(5)];
                l.Dye2 = Accents[r.Next(Accents.Length)];
                return l;
            }
            var dyes = Dyes[(int)attire];
            l.Dye = dyes[r.Next(dyes.Length)];
            l.Dye2 = Accents[r.Next(Accents.Length)];
            if (attire == Attire.Receptionist)
            {
                l.HairStyle = r.NextDouble() < 0.6 ? 3 : 1;
                l.Beard = false;
                l.Width = 0.92f;
                l.Height = Mathf.Min(l.Height, 1.76f);
            }
            else if (attire == Attire.Worker)
            {
                l.Hair = NaturalHair[r.Next(NaturalHair.Length)];
            }
            return l;
        }

        static int PickHairStyle(double roll, double longChance)
        {
            if (roll < longChance)
                return LongHairStyles[Mathf.Min((int)(roll / longChance * LongHairStyles.Length), LongHairStyles.Length - 1)];
            double rest = (roll - longChance) / (1.0 - longChance);
            return ShortHairStyles[Mathf.Min((int)(rest * ShortHairStyles.Length), ShortHairStyles.Length - 1)];
        }
    }

    // Look.HairStyles order -> VRoid hairstyles (Resources/Personajes/pelo_<name>_<m|f>): the long styles (1, 2, 7) get the
    // long hairs, the short ones the short hairs; 5 is bald. Several per style: the look's HairVariant picks one
    // (the grown copies of pelos_vroid.py LONG are added next to their base, never replacing it).
    static readonly string[][] VroidHairs =
    {
        new[] { "engominado" },
        new[] { "lacio_largo", "lacio_cintura", "melena_larga", "flequillo_largo", "despeinado_largo" },
        new[] { "coletas" },
        new[] { "rodetes" },
        new[] { "despeinado", "alborotado" },
        null,
        new[] { "rapado" },
        new[] { "media_melena", "media_melena_larga", "trenzas" },
        new[] { "flequillo" },
    };

    public static int VroidHairVariants(int hairStyle) =>
        hairStyle >= 0 && hairStyle < VroidHairs.Length && VroidHairs[hairStyle] != null ? VroidHairs[hairStyle].Length : 0;

    public static string VroidHairFor(int hairStyle, int variant = 0)
    {
        int n = VroidHairVariants(hairStyle);
        return n == 0 ? null : VroidHairs[hairStyle][(variant % n + n) % n];
    }

    // Who a seeded NPC's hairstyle suits (author, 2026-11-28: «hay hombres con peinados de mujer»). Nothing leaves the catalogue
    // and the creator still offers every style to both sexes: only the random pick is filtered. A style not listed is unisex.
    public enum HairSex { Unisex, Male, Female }

    static readonly System.Collections.Generic.Dictionary<string, HairSex> HairSexes = new System.Collections.Generic.Dictionary<string, HairSex>(System.StringComparer.Ordinal)
    {
        { "rapado", HairSex.Male }, { "engominado", HairSex.Male }, { "alborotado", HairSex.Male },
        { "despeinado", HairSex.Unisex }, { "despeinado_largo", HairSex.Unisex }, { "lacio_largo", HairSex.Unisex },
        { "coletas", HairSex.Female }, { "colitas", HairSex.Female }, { "rodetes", HairSex.Female }, { "trenzas", HairSex.Female },
        { "corona", HairSex.Female }, { "media_melena", HairSex.Female }, { "media_melena_larga", HairSex.Female },
        { "melena", HairSex.Female }, { "melena_larga", HairSex.Female }, { "lacio_cintura", HairSex.Female },
        { "flequillo", HairSex.Female }, { "flequillo_largo", HairSex.Female },
    };
    // What a sex gets when the look's style has nothing for it (the bald style and any index outside the table too).
    static readonly string[] MaleShortHairs = { "engominado", "despeinado", "alborotado", "rapado" }, MaleLongHairs = { "lacio_largo", "despeinado_largo" };
    static readonly string[] FemaleShortHairs = { "flequillo", "rodetes", "despeinado" }, FemaleLongHairs = { "lacio_largo", "media_melena", "melena" };

    public static bool HairTagged(string hair) => hair != null && HairSexes.ContainsKey(hair);
    public static HairSex HairSexOf(string hair) => hair != null && HairSexes.TryGetValue(hair, out var sex) ? sex : HairSex.Unisex;
    public static bool HairSuits(string hair, bool female) => HairSexOf(hair) != (female ? HairSex.Male : HairSex.Female);

    // The hair of a seeded NPC of that sex: the style's own that suit it, else one of the sex's of that length. Never null:
    // no seeded human is left with a bare scalp (author, 2026-11-28: «NPC calvos») nor with the other sex's cut.
    public static string VroidHairFor(int hairStyle, int variant, bool female)
    {
        var pool = new System.Collections.Generic.List<string>();
        if (VroidHairVariants(hairStyle) > 0)
            foreach (var hair in VroidHairs[hairStyle])
                if (HairSuits(hair, female)) pool.Add(hair);
        bool isLong = hairStyle == 1 || hairStyle == 2 || hairStyle == 7; // Look.LongHairStyles
        if (pool.Count == 0) pool.AddRange(female ? (isLong ? FemaleLongHairs : FemaleShortHairs) : (isLong ? MaleLongHairs : MaleShortHairs));
        return pool[(variant % pool.Count + pool.Count) % pool.Count];
    }

    static Finish Cloth(Color c) => Furniture.Tinted(c, Furniture.Weave, 0.12f, 0.08f);
    const float GoblinSkinTile = 0.35f, GoblinSkinGloss = 0.12f; // metres per plaster repeat, smoothness
    static Finish Leather(Color c) => WeaponModel.ArmourLeather(c);
    static Finish Metal(Color c) => WeaponModel.ArmourMetal(c);

    static readonly Color[] Leathers = { new Color(0.36f, 0.22f, 0.12f), new Color(0.24f, 0.15f, 0.09f), new Color(0.46f, 0.3f, 0.17f), new Color(0.16f, 0.12f, 0.1f) };
    static readonly Color[] Steels = { new Color(0.66f, 0.68f, 0.72f), new Color(0.38f, 0.39f, 0.42f), new Color(0.2f, 0.2f, 0.22f) };
    static readonly Color EliteRed = new Color(0.55f, 0.07f, 0.05f); // an elite goblin's pennant and crest
    const double GoblinCapChance = 0.4, GoblinTeethChance = 0.25;
    static readonly Color[] GoblinCapColours = { new Color(0.62f, 0.1f, 0.07f), new Color(0.5f, 0.08f, 0.06f), new Color(0.36f, 0.25f, 0.15f), new Color(0.3f, 0.34f, 0.18f) };
    const float GoblinHeadMin = 0.94f, GoblinHeadMax = 1.1f, GoblinBruteChest = 1.12f, GoblinAgileChest = 0.93f; // the goblin model's bone scales
    static readonly Color GoblinAgileRed = new Color(0.62f, 0.1f, 0.07f), GoblinChiefRed = new Color(0.4f, 0.08f, 0.07f), GoblinFur = new Color(0.3f, 0.24f, 0.18f);
    static readonly Color Gold = new Color(0.86f, 0.68f, 0.3f), Bone = new Color(0.88f, 0.84f, 0.72f), Linen = new Color(0.88f, 0.83f, 0.7f),
        Wrap = new Color(0.92f, 0.89f, 0.82f), Mail = new Color(0.5f, 0.51f, 0.54f);

    // The kits of one figure and how it is being dressed.
    sealed class Tailor
    {
        const float LowShoeTop = 0.07f;
        const float CuffFrom = 0.63f;

        public readonly FurnitureKit Hips, Torso, Head, HatKit; // HatKit: the pointed hat, seated on the VRoid head by SeatHat
        public FurnitureKit Front, Back, QuiverKit;
        public readonly FurnitureKit[] Arm = new FurnitureKit[2], Leg = new FurnitureKit[2], Hand = new FurnitureKit[2];
        public bool FrontUsed, BackUsed;
        public Vector3 FrontPivot, BackPivot;
        public float LegSwing = 1, ChestFront, BackZ, BadgeZ, Top = 1.84f, ArmSpread = 6;
        public bool Vroid, Armoured;
        public HumanBody.GoblinGear GoblinGear; // on the goblin model: what Goblin() chose for it to wear
        public bool Female; // the VRoid body's sex: which hairs suit it (VroidHairFor)
        public bool Bare; // 3D civil garments instead of the class outfit: no paint, no pieces (hair and beard stay)
        public bool PaintOnly; // the Boss: the worker's painted zones alone (his garments colour them), no belt and no apron
        public PaintedOutfit Paint;
        readonly Look L;
        readonly System.Random R;
        readonly float W;
        float bulk = 1;
        bool hairCovered, browsCovered;
        public string VroidHair => hairCovered ? null : VroidHairFor(L.HairStyle, L.HairVariant, Female);
        readonly Finish skin, hair, eye, lip;

        static Color ColorOf(Finish f)
        {
            var c = f.Material.color;
            c.a = 1f;
            return c;
        }

        public Tailor(Look look)
        {
            L = look;
            R = look.R;
            W = look.Width;
            Paint = PaintedOutfit.None;
            Paint.Waist = PaintedOutfit.DefaultWaist;
            Paint.Neckline = PaintedOutfit.DefaultNeckline;
            Hips = Kit(new Vector3(0, HipY, 0));
            Torso = Kit(new Vector3(0, SpineY, 0));
            Head = Kit(new Vector3(0, NeckY, 0));
            HatKit = Kit(new Vector3(0, NeckY, 0));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1;
                Leg[i] = Kit(new Vector3(side * LegX(W, L.HipScale), HipY, 0));
                Arm[i] = Kit(new Vector3(side * ShoulderX(W, L.ShoulderScale), ShoulderY, 0));
                Hand[i] = Kit(new Vector3(side * ShoulderX(W, L.ShoulderScale), ShoulderY - ArmReach, 0));
            }
            skin = Furniture.Tinted(look.Skin, Furniture.Plaster, GoblinSkinTile, GoblinSkinGloss); // mottled, matte: not a plastic toy
            hair = Furniture.Tinted(look.Hair, Furniture.Grain, GoblinSkinTile, GoblinSkinGloss); // fibrous, matte
            eye = Furniture.Plain(new Color(0.07f, 0.05f, 0.05f), 0, 0.7f);
            lip = Furniture.Plain(look.Skin * new Color(0.75f, 0.5f, 0.48f), 0, 0.4f);
            ChestFront = BackZ = 0.178f * W * Depth;
        }

        static FurnitureKit Kit(Vector3 joint)
        {
            var k = new FurnitureKit(0, null);
            k.Push(-joint, 0);
            return k;
        }

        bool Chance(double p) => R.NextDouble() < p;
        T Pick<T>(params T[] options) => options[R.Next(options.Length)];

        public void Dress(Attire a)
        {
            if (a == Attire.Goblin) { if (!Vroid) GoblinFace(); } // the model has its own face
            else if (!Vroid) Face();
            if (!Bare)
            switch (a)
            {
                case Attire.Goblin: Goblin(); break;
                case Attire.Warrior: Warrior(); break;
                case Attire.Knight: Knight(); break;
                case Attire.Brawler: Brawler(); break;
                case Attire.Thief: Thief(); break;
                case Attire.Marksman: Marksman(); break;
                case Attire.Sorcerer: Sorcerer(); break;
                case Attire.Warlock: Warlock(); break;
                case Attire.Healer: Healer(); break;
                case Attire.Worker: Worker(); break;
                default: Receptionist(); break;
            }
            if (hairCovered) Top = Mathf.Max(Top, 1.82f);
            else if (!Vroid) HairDo(); // the VRoid body wears its own hair (see VroidHair)
            if (!browsCovered && !Vroid) Brows();
            if (L.Beard) Beard(); // under a hood or a helmet too
        }

        // ---------- Classes ----------

        // Tunic with short sleeves, leather bracers, a broad belt with a baldric, a big pauldron on the left, a loincloth;
        // sometimes a fur collar and a headband.
        void Warrior()
        {
            var tunic = Cloth(L.Dye);
            var leather = Leather(Pick(Leathers));
            var pants = Cloth(Pick(new Color(0.3f, 0.22f, 0.15f), new Color(0.22f, 0.22f, 0.24f), new Color(0.35f, 0.3f, 0.24f)));
            Body(tunic);
            Pelvis(pants);
            Legs(pants, leather, 0.34f);
            Arms(tunic, 0.32f, null, 1.08f, 0, leather);
            Belt(leather, 1.0f, 0.075f, Metal(Steels[0]));
            Strap(leather, 1);
            bool fur = Chance(0.5);
            var furColor = Pick(new Color(0.48f, 0.38f, 0.28f), new Color(0.85f, 0.8f, 0.72f), new Color(0.28f, 0.24f, 0.2f));
            if (fur && !Vroid) Turn(Torso, Furniture.Tinted(furColor, Furniture.Weave, 0.15f, 0.02f), 0, -0.01f,
                new[] { V(0.13f * W, 1.42f), V(0.2f * W, 1.465f), V(0.16f * W, 1.52f), V(0.07f, 1.545f) }, 0.8f);
            bool metal = Chance(0.4);
            Pauldron(1, metal ? Metal(Pick(Steels)) : leather, 1.25f, metal ? 2 : 1);
            if (Chance(0.35)) Pauldron(0, leather, 0.9f, 1);
            var flap = FrontFlap(WaistFront() + 0.014f);
            flap.Beam(Cloth(L.Dye * 0.55f + new Color(0, 0, 0, 0.45f)), new Vector3(0, 0.99f, FrontPivot.z), new Vector3(0, 0.7f, FrontPivot.z + 0.035f), 0.12f * W, 0.01f);
            if (Chance(0.35)) Band(Cloth(L.Dye2), 1.745f, 0.026f);
        }

        // Plate: breastplate, layered pauldrons, gauntlets, greaves over mail, and a tabard with the order's cross;
        // an open helm (sometimes plumed) or bare-headed, and now and then a short cape.
        void Knight()
        {
            var steel = Metal(Pick(Steels[0], Steels[0], Steels[1]));
            var dark = Metal(Steels[1]);
            var mail = WeaponModel.ArmourMetal(Mail);
            if (!Armoured)
            {
                var tabard = Cloth(L.Dye);
                var mark = L.Dye == new Color(0.9f, 0.88f, 0.82f) ? Cloth(new Color(0.62f, 0.1f, 0.12f)) : Metal(Gold);
                bulk = 1.06f;
                Body(steel, bulk);
                Pelvis(mail);
                Legs(mail, steel, 0.5f);
                for (int i = 0; i < 2; i++)
                    Leg[i].Ball(steel, new Vector3((i == 0 ? 1 : -1) * LegX(W, L.HipScale), 0.49f, 0.035f), new Vector3(0.1f * W, 0.09f, 0.08f)); // knee cops
                Arms(steel, 1f, steel, 1.12f, 0, null);
                for (int i = 0; i < 2; i++)
                {
                    float side = i == 0 ? 1 : -1, x = side * ShoulderX(W, L.ShoulderScale);
                    Turn(Arm[i], steel, x, 0.004f, new[] { V(0.05f * W, ShoulderY - 0.565f), V(0.062f * W, ShoulderY - 0.5f) }); // gauntlet cuffs
                    Arm[i].Ball(dark, new Vector3(x, ShoulderY - 0.3f, -0.03f), new Vector3(0.07f, 0.07f, 0.05f)); // couters
                }
                Pauldron(0, steel, 1.3f, 2);
                Pauldron(1, steel, 1.3f, 2);
                Belt(Leather(Leathers[1]), 1.0f, 0.06f, Metal(Gold));
                // The tabard over the plate, front and back, and its lower half on the flaps.
                float cf = ChestFront + 0.01f, wf = WaistFront() + 0.016f;
                Torso.Beam(tabard, new Vector3(0, 1.42f, cf), new Vector3(0, 0.99f, wf), 0.25f * W, 0.012f);
                Torso.Beam(tabard, new Vector3(0, 1.42f, -cf), new Vector3(0, 0.99f, -wf), 0.25f * W, 0.012f);
                int sign = R.Next(3);
                if (sign == 0) { Torso.Box(mark, new Vector3(0, 1.22f, cf + 0.012f), new Vector3(0.035f, 0.22f, 0.006f)); Torso.Box(mark, new Vector3(0, 1.27f, cf + 0.012f), new Vector3(0.15f, 0.035f, 0.006f)); }
                else if (sign == 1) { Torso.Box(mark, new Vector3(0, 1.24f, cf + 0.012f), new Vector3(0.1f, 0.1f, 0.006f), new Vector3(0, 0, 45)); }
                else for (int s = -1; s <= 1; s += 2) Torso.Box(mark, new Vector3(s * 0.035f, 1.2f, cf + 0.012f), new Vector3(0.025f, 0.2f, 0.006f), new Vector3(0, 0, s * 20));
                var front = FrontFlap(wf);
                front.Beam(tabard, new Vector3(0, 0.99f, wf), new Vector3(0, 0.52f, wf + 0.06f), 0.23f * W, 0.012f);
                front.Box(mark, new Vector3(0, 0.66f, wf + 0.05f), new Vector3(0.18f * W, 0.03f, 0.006f), new Vector3(-7, 0, 0));
                var back = BackFlap(-wf);
                back.Beam(tabard, new Vector3(0, 0.99f, -wf), new Vector3(0, 0.52f, -wf - 0.06f), 0.23f * W, 0.012f);
                BadgeZ = cf + 0.007f; // on the tabard
                if (Chance(0.4))
                {
                    Torso.Shape(Cloth(L.Dye2), Torso.Temp(Extrude(new[] { V(-0.17f * W, 0), V(0.17f * W, 0), V(0.21f * W, -0.52f), V(-0.21f * W, -0.52f) }, 0.006f)),
                        new Vector3(0, 1.47f, -ChestFront - 0.03f), new Vector3(8, 0, 0));
                    BackZ += 0.03f;
                }
            }
            int helm = Armoured ? 0 : R.Next(3); // the plate kit brings its own helmet (casco_m), with the hair tucked under it
            if (helm > 0)
            {
                // A dome down to the brows (the eyes stay clear) over a mail coif, a rim, a nasal over the bridge and cheek guards.
                hairCovered = browsCovered = true;
                Head.Ball(mail, new Vector3(0, 1.675f, -0.035f), new Vector3(0.21f, 0.2f, 0.2f));
                Turn(Head, steel, 0, -0.008f, new[] { V(0.113f, 1.725f), V(0.116f, 1.75f), V(0.1f, 1.8f), V(0.06f, 1.836f), V(0, 1.849f) }, 1.08f);
                Turn(Head, dark, 0, -0.008f, new[] { V(0.117f, 1.722f), V(0.117f, 1.742f) }, 1.08f);
                Head.Box(steel, new Vector3(0, 1.71f, 0.124f), new Vector3(0.016f, 0.05f, 0.01f));
                for (int s = -1; s <= 1; s += 2) Head.Box(steel, new Vector3(s * 0.1f, 1.67f, 0.01f), new Vector3(0.012f, 0.1f, 0.1f));
                Top = 1.85f;
                if (helm == 2)
                {
                    Head.Ball(Cloth(L.Dye2), new Vector3(0, 1.87f, -0.05f), new Vector3(0.035f, 0.13f, 0.2f));
                    Top = 1.95f;
                }
            }
        }

        // A wrap-front gi without sleeves, bare strong arms with wrapped forearms and hands, a thick sash with hanging ends,
        // wide trousers gathered at the ankle, wrapped feet; often a headband.
        void Brawler()
        {
            var gi = Cloth(L.Dye);
            var sash = Cloth(L.Dye2);
            var wrap = Cloth(Wrap);
            var pants = Cloth(Chance(0.5) ? L.Dye * 0.7f + new Color(0, 0, 0, 0.3f) : new Color(0.18f, 0.18f, 0.2f));
            Body(gi, 1.04f);
            bulk = 1.04f;
            if (!Vroid)
                Torso.Shape(skin, Torso.Temp(Extrude(new[] { V(-0.05f, 0), V(0.05f, 0), V(0, -0.15f) }, 0.002f)), new Vector3(0, 1.455f, 0.115f * W * bulk + 0.004f));
            Pelvis(pants);
            Legs(pants, wrap, 0.12f, 1.35f);
            Arms(gi, 0, wrap, 1.18f, 0, wrap);
            ArmSpread = 9;
            Belt(sash, 1.0f, 0.095f, null);
            var flap = FrontFlap(WaistFront() + 0.02f);
            flap.Ball(sash, new Vector3(-0.08f * W, 1.0f, FrontPivot.z), new Vector3(0.06f, 0.06f, 0.04f));
            for (int s = 0; s < 2; s++)
                flap.Beam(sash, new Vector3(-0.08f * W + s * 0.03f, 0.99f, FrontPivot.z), new Vector3(-0.1f * W + s * 0.05f, 0.7f, FrontPivot.z + 0.02f), 0.045f, 0.008f);
            if (Chance(0.55))
            {
                Band(sash, 1.75f, 0.03f);
                for (int s = -1; s <= 1 && !Vroid; s += 2) // the tails go with the band
                    Head.Beam(sash,new Vector3(s * 0.012f, 1.75f, -0.134f), new Vector3(s * 0.05f, 1.6f, -0.19f), 0.03f, 0.006f);
            }
        }

        // Dark leathers: a jerkin, gloves, tall soft boots, a belt of pouches, and a hooded capelet, hood up most of the time;
        // sometimes a mask over the mouth.
        void Thief()
        {
            var cloak = Cloth(L.Dye);
            var leather = Leather(Pick(Leathers[1], Leathers[3], Leathers[0]));
            var dark = Cloth(new Color(0.13f, 0.12f, 0.13f));
            Body(leather);
            Torso.Beam(dark, new Vector3(0, 1.42f, ChestFront + 0.003f), new Vector3(0, 1.02f, WaistFront() + 0.003f), 0.012f, 0.01f); // lacing
            Pelvis(dark);
            Legs(dark, leather, 0.44f);
            for (int i = 0; i < 2; i++) Turn(Leg[i], leather, (i == 0 ? 1 : -1) * LegX(W, L.HipScale), 0.004f, new[] { V(0.07f * W, 0.41f), V(0.072f * W, 0.47f) }); // folded tops
            Arms(dark, 1f, leather, 1f, 0, leather);
            Belt(leather, 1.0f, 0.05f, Metal(Steels[1]));
            for (int s = -1; s <= 1; s += 2)
                Torso.Box(leather, new Vector3(s * 0.125f * W, 0.95f, 0.04f), new Vector3(0.06f, 0.075f, 0.045f), new Vector3(0, s * 35, 0));
            Torso.Box(leather, new Vector3(0, 0.95f, -0.1f * W), new Vector3(0.09f, 0.07f, 0.04f));
            Capelet(cloak, 1.27f);
            if (Chance(0.75)) Hood(cloak, true);
            else HoodDown(cloak);
            if (Chance(0.4)) Head.Ball(dark, new Vector3(0, 1.64f, 0.045f), new Vector3(0.178f, 0.11f, 0.14f));
        }

        // Woodland greens: a jerkin over a linen shirt, leather gloves and a bracer on the bow arm, boots, a quiver on the back;
        // a feathered cap, a hood thrown back or bare-headed, sometimes a short cape.
        void Marksman()
        {
            var jerkin = Cloth(L.Dye);
            var shirt = Cloth(Pick(Linen, new Color(0.62f, 0.55f, 0.4f), L.Dye2));
            var leather = Leather(Pick(Leathers));
            var pants = Cloth(Pick(new Color(0.36f, 0.27f, 0.17f), new Color(0.28f, 0.3f, 0.2f)));
            Body(jerkin);
            Pelvis(pants);
            Legs(pants, leather, 0.4f);
            Arms(shirt, 1f, leather, 1f, 0, null);
            float lx = -ShoulderX(W, L.ShoulderScale);
            // The bracer. Not on the VRoid arm: fitted to it and split at the elbow it came out a 22 cm tub round the forearm.
            if (!Vroid) Turn(Arm[1], leather, lx, 0.003f, new[] { V(0.045f * W, ShoulderY - 0.55f), V(0.053f * W, ShoulderY - 0.36f) });
            Belt(leather, 1.0f, 0.05f, Metal(Gold));
            if (!Vroid) Strap(leather, 1); // a straight bar: on the VRoid chest it stood off the bust
            int top = R.Next(3);
            if (Chance(0.5)) Capelet(Cloth(L.Dye2), 1.3f);
            Quiver(leather, Cloth(Pick(L.Dye2, new Color(0.92f, 0.9f, 0.85f), new Color(0.7f, 0.15f, 0.12f))));
            if (top == 0)
            {
                var cap = Cloth(Pick(L.Dye, L.Dye2, new Color(0.35f, 0.26f, 0.16f)));
                Head.Ball(cap, new Vector3(0, 1.79f, -0.02f), new Vector3(0.235f, 0.115f, 0.275f));
                Head.Box(cap, new Vector3(0, 1.765f, 0.12f), new Vector3(0.16f, 0.012f, 0.07f), new Vector3(-12, 0, 0));
                Head.Box(Cloth(Pick(new Color(0.75f, 0.12f, 0.1f), new Color(0.95f, 0.93f, 0.88f), new Color(0.2f, 0.45f, 0.75f))),
                    new Vector3(0.075f, 1.88f, -0.07f), new Vector3(0.012f, 0.22f, 0.045f), new Vector3(-38, 0, -16));
                Top = 1.97f;
            }
            else if (top == 1) HoodDown(Cloth(L.Dye));
        }

        public static readonly Vector3 HatBase = new Vector3(0, 1.775f, -0.01f); // the middle of its brim
        public const float HatHeight = 0.325f, HatRadius = 0.13f, HatTaper = 0.28f; // HatTaper: radius lost per metre up its first stretch

        void PointedHat(Finish hat, Finish trim)
        {
            Turn(HatKit, hat, 0, HatBase.z, new[] { V(0.26f, 1.772f), V(0.255f, 1.784f) });
            var cone = new List<Vector3> { HatBase, new Vector3(0, 1.9f, -0.02f), new Vector3(0, 2.0f, -0.04f), new Vector3(0, 2.07f, -0.085f), new Vector3(0, HatBase.y + HatHeight, -0.15f) };
            HatKit.Shape(hat, HatKit.Temp(Tube(cone, new[] { HatRadius, 0.095f, 0.06f, 0.03f, 0.006f }, 12)), Vector3.zero);
            Turn(HatKit, trim, 0, HatBase.z, new[] { V(0.132f, 1.786f), V(0.128f, 1.818f) });
            Top = 2.12f;
        }

        // A long robe to the ankles with wide bell sleeves, a sash, and the pointed hat with a broad brim (most of the time);
        // sometimes a glowing pendant.
        void Sorcerer()
        {
            var robe = Cloth(L.Dye);
            var trim = Cloth(Pick(Gold, L.Dye2));
            Body(robe);
            Pelvis(robe);
            Legs(Cloth(new Color(0.2f, 0.18f, 0.2f)), Leather(Leathers[3]), 0);
            Robe(robe, 0.3f, trim);
            Arms(robe, 1f, null, 1f, 0.045f, null);
            Belt(trim, 1.02f, 0.05f, null);
            Torso.Beam(trim, new Vector3(0, 1.47f, ChestFront * 0.85f), new Vector3(0, 1.04f, WaistFront() + 0.006f), 0.04f, 0.008f);
            if (Chance(0.5))
            {
                var glow = Furniture.Glow(Pick(new Color(0.4f, 0.8f, 1f), new Color(1f, 0.5f, 0.2f), new Color(0.6f, 1f, 0.5f)), 1.6f);
                Torso.Ball(glow, new Vector3(0, 1.3f, ChestFront + 0.012f), new Vector3(0.035f, 0.045f, 0.025f));
            }
            if (Chance(0.75))
            {
                PointedHat(Cloth(Pick(L.Dye, L.Dye, L.Dye2)), trim);
                if (Chance(0.4)) HatKit.Box(Metal(Gold), new Vector3(0, 1.8f, 0.12f), new Vector3(0.035f, 0.035f, 0.01f), new Vector3(0, 0, 45));
            }
            else if (Chance(0.5)) Band(Metal(Gold), 1.76f, 0.014f);
        }

        // A black or blood-dark robe, a spiked mantle with a high collar, a glowing rune on the chest; a deep hood (often
        // horned) or the collar alone.
        void Warlock()
        {
            var robe = Cloth(L.Dye);
            var trim = Cloth(Pick(new Color(0.42f, 0.06f, 0.1f), new Color(0.3f, 0.1f, 0.38f), new Color(0.08f, 0.3f, 0.26f)));
            var spike = Chance(0.5) ? Furniture.Plain(Bone, 0, 0.3f) : Metal(Steels[2]);
            Body(robe);
            Pelvis(robe);
            Legs(Cloth(new Color(0.1f, 0.09f, 0.1f)), Leather(Leathers[3]), 0);
            Robe(robe, 0.28f, trim);
            Arms(robe, 1f, Chance(0.5) ? Leather(Leathers[3]) : (Finish?)null, 1f, 0.03f, null);
            Capelet(trim, 1.28f);
            for (int s = -1; s <= 1; s += 2)
            {
                Turn(Torso, spike, 0, 0, new[] { V(0.022f, 0), V(0, 0.11f) }, 1, s * 0.17f * W, 1.47f, new Vector3(0, 0, -s * 40));
                Turn(Torso, spike, 0, 0, new[] { V(0.016f, 0), V(0, 0.07f) }, 1, s * 0.21f * W, 1.42f, new Vector3(0, 0, -s * 65));
            }
            // The high collar fans out behind the head; a trim runs down the front of the robe.
            Torso.Shape(trim, Torso.Temp(Extrude(new[] { V(-0.09f * W, 0), V(0.09f * W, 0), V(0.17f * W, 0.24f), V(0, 0.2f), V(-0.17f * W, 0.24f) }, 0.007f)),
                new Vector3(0, 1.48f, -0.1f), new Vector3(-16, 0, 0));
            Torso.Beam(trim, new Vector3(0, 1.27f, ChestFront + 0.002f), new Vector3(0, 1.04f, WaistFront() + 0.006f), 0.035f, 0.008f);
            Hips.Beam(trim, new Vector3(0, 1.0f, RobeFront(1.0f) + 0.006f), new Vector3(0, 0.14f, RobeFront(0.14f) + 0.006f), 0.035f, 0.008f);
            var rune = Furniture.Glow(Pick(new Color(0.7f, 0.2f, 1f), new Color(0.3f, 1f, 0.5f), new Color(1f, 0.15f, 0.2f)), 1.8f);
            Torso.Box(rune, new Vector3(0, 1.36f, ChestFront + 0.004f), new Vector3(0.05f, 0.05f, 0.008f), new Vector3(0, 0, 45));
            Belt(Leather(Leathers[3]), 1.02f, 0.05f, Furniture.Plain(Bone, 0, 0.3f));
            if (Chance(0.6))
            {
                Hood(robe, false);
                if (Chance(0.5))
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var horn = new List<Vector3> { new Vector3(s * 0.11f, 1.78f, -0.02f), new Vector3(s * 0.15f, 1.85f, -0.04f), new Vector3(s * 0.16f, 1.93f, -0.09f), new Vector3(s * 0.14f, 1.98f, -0.14f) };
                        Head.Shape(spike, Head.Temp(Tube(horn, new[] { 0.028f, 0.02f, 0.012f, 0.003f }, 7)), Vector3.zero);
                        Top = 2.0f;
                    }
            }
        }

        // A white robe to the ankles with a coloured stole and cuffs, a cord belt, a holy pendant; a mitre, a veil, or a circlet.
        void Healer()
        {
            var robe = Cloth(L.Dye);
            var stole = Cloth(Pick(Gold, new Color(0.35f, 0.55f, 0.85f), new Color(0.3f, 0.6f, 0.35f), new Color(0.7f, 0.15f, 0.15f)));
            var gold = Metal(Gold);
            Body(robe);
            Pelvis(robe);
            Legs(Cloth(Linen), Leather(Leathers[2]), 0);
            Robe(robe, 0.29f, stole);
            Arms(robe, 1f, null, 1f, 0.03f, null);
            for (int i = 0; i < 2; i++)
                Turn(Arm[i], stole, (i == 0 ? 1 : -1) * ShoulderX(W, L.ShoulderScale), 0, new[] { V(0.083f, ShoulderY - 0.575f), V(0.08f, ShoulderY - 0.535f) });
            for (int s = -1; s <= 1; s += 2)
            {
                Torso.Beam(stole, new Vector3(s * 0.065f * W, 1.47f, ChestFront * 0.8f), new Vector3(s * 0.055f * W, 1.02f, WaistFront() + 0.007f), 0.05f, 0.008f);
                Hips.Beam(stole, new Vector3(s * 0.055f * W, 1.0f, RobeFront(1.0f) + 0.008f), new Vector3(s * 0.06f * W, 0.42f, RobeFront(0.42f) + 0.008f), 0.05f, 0.008f);
            }
            Belt(gold, 1.02f, 0.018f, null);
            Hips.Beam(gold, new Vector3(-0.09f * W, 1.0f, RobeFront(1.0f) + 0.01f), new Vector3(-0.1f * W, 0.72f, RobeFront(0.72f) + 0.01f), 0.012f, 0.012f);
            Torso.Add(gold, BadgeMesh, new Vector3(0, 1.3f, ChestFront + 0.008f), Quaternion.Euler(90, 0, 0), Vector3.one * 1.1f);
            Torso.Box(Cloth(new Color(0.95f, 0.93f, 0.88f)), new Vector3(0, 1.3f, ChestFront + 0.022f), new Vector3(0.012f, 0.045f, 0.004f));
            Torso.Box(Cloth(new Color(0.95f, 0.93f, 0.88f)), new Vector3(0, 1.307f, ChestFront + 0.022f), new Vector3(0.032f, 0.012f, 0.004f));
            int head = R.Next(3);
            if (head == 0)
            {
                Turn(Head, robe, 0, -0.005f, new[] { V(0.106f, 1.735f), V(0.112f, 1.84f), V(0.085f, 1.95f), V(0.012f, 1.99f) }, 1.08f);
                Head.Box(stole, new Vector3(0, 1.82f, 0.118f), new Vector3(0.03f, 0.17f, 0.01f), new Vector3(-8, 0, 0));
                Turn(Head, gold, 0, -0.005f, new[] { V(0.112f, 1.733f), V(0.113f, 1.758f) }, 1.09f);
                hairCovered = browsCovered = true;
                Top = 2.0f;
            }
            else if (head == 1)
            {
                Hood(robe, false);
                Band(stole, 1.79f, 0.02f, 0.03f);
            }
            else Band(gold, 1.76f, 0.014f);
        }

        // The guild's receptionist: a blouse under a waistcoat in the guild's colour, a long skirt, a ribbon in the hair.
        void Receptionist()
        {
            var blouse = Cloth(new Color(0.96f, 0.95f, 0.92f));
            var vest = Cloth(L.Dye);
            var skirt = Cloth(L.Dye * 0.8f + new Color(0.02f, 0.02f, 0.03f, 0.2f));
            Body(blouse);
            Turn(Torso, vest, 0, 0, new[] { V(0.143f * W + 0.006f, 0.98f), V(0.152f * W + 0.006f, 1.16f), V(0.174f * W + 0.006f, 1.3f), V(0.176f * W + 0.004f, 1.37f), V(0.15f * W, 1.42f) }, Depth);
            for (int i = 0; i < 4; i++) Torso.Ball(Metal(Gold), new Vector3(0, 1.08f + 0.075f * i, (i < 3 ? 0.098f + 0.012f * i : 0.122f) * W + 0.006f), Vector3.one * 0.016f);
            Pelvis(skirt);
            Legs(skirt, Leather(Leathers[1]), 0);
            Robe(skirt, 0.25f, null);
            Arms(blouse, 1f, null, 0.95f, 0.012f, null);
            Belt(Cloth(L.Dye2), 1.02f, 0.035f, null);
            Torso.Box(Cloth(L.Dye2), new Vector3(0, 1.48f, 0.075f), new Vector3(0.07f, 0.03f, 0.02f)); // neck ribbon
            Head.Ball(Cloth(L.Dye2), new Vector3(0, 1.74f, -0.115f), new Vector3(0.09f, 0.04f, 0.03f)); // hair ribbon
        }

        // The guild's builders: undyed linen shirt with rolled sleeves, brown trousers, short work boots and a leather apron.
        void Worker()
        {
            var shirt = Cloth(Linen);
            var pants = Cloth(Pick(new Color(0.32f, 0.23f, 0.15f), new Color(0.26f, 0.19f, 0.13f), new Color(0.38f, 0.28f, 0.18f)));
            var boots = Leather(Pick(Leathers[0], Leathers[1], Leathers[3]));
            var apron = Leather(Pick(Leathers[0], Leathers[2], Leathers[1]));
            Body(shirt);
            Pelvis(pants);
            Legs(pants, boots, 0.28f);
            Arms(shirt, 0.55f, null, 1f, 0, null);
            if (PaintOnly) return;
            Belt(apron, 1.0f, 0.045f, null);
            Torso.Beam(apron, new Vector3(0, 1.37f, ChestFront + 0.005f), new Vector3(0, 1.01f, WaistFront() + 0.01f), 0.21f * W, 0.012f);
            for (int s = -1; s <= 1; s += 2)
                Torso.Beam(apron, new Vector3(s * 0.075f * W, 1.49f, ChestFront * 0.68f), new Vector3(s * 0.075f * W, 1.36f, ChestFront + 0.005f), 0.025f, 0.008f);
            var flap = FrontFlap(WaistFront() + 0.014f);
            flap.Beam(apron, new Vector3(0, 0.99f, FrontPivot.z), new Vector3(0, 0.58f, FrontPivot.z + 0.03f), 0.25f * W, 0.012f);
        }

        // A goblin of the arena: bare green skin, bare feet, a ragged loincloth front and back, a strip of hide across the chest and
        // wrapped forearms. Its gear reads its modifiers at a glance: 1 armoured (dented helm, pauldrons, a breastplate),
        // 2 agile (a red headband with long tails), 4 cowardly (a horn at the belt), 8 brutish (a fur mantle and a bone necklace),
        // 16 chief (horned helm, cape, plates and gold), 32 elite: a pack leader's red pennant on a pole at its back and, over
        // an armoured elite's helm, a red crest (author, 2026-12-02: elites read at a glance by their gear and eyes).
        void Goblin()
        {
            int g = L.Gear;
            bool armoured = (g & 1) != 0, agile = (g & 2) != 0, coward = (g & 4) != 0, brute = (g & 8) != 0, chief = (g & 16) != 0, elite = (g & 32) != 0;
            if (Vroid) GoblinModelGear(armoured, agile, brute, chief);
            else GoblinShell(armoured, agile, brute, chief, elite);
            if (elite)
            {
                // The leader's pennant: a pole strapped to the back, a swallow-tailed red flag at the top.
                float z = -BackZ - 0.03f, x = 0.08f * W;
                Torso.Rod(Furniture.Tinted(new Color(0.36f, 0.25f, 0.16f), Furniture.Grain, 0.5f, 0.2f), new Vector3(x, 1.0f, z), new Vector3(x, 2.2f, z - 0.03f), 0.014f);
                Torso.Ball(Leather(Leathers[3]), new Vector3(x, 1.3f, z + 0.01f), new Vector3(0.05f, 0.04f, 0.04f));
                Torso.Shape(Cloth(EliteRed), Torso.Temp(Extrude(new[] { V(0, 0), V(0.32f, -0.02f), V(0.22f, -0.11f), V(0.3f, -0.2f), V(0, -0.22f) }, 0.004f)),
                    new Vector3(x + 0.014f, 2.17f, z - 0.03f), Vector3.zero);
            }
            if (coward)
            {
                // The horn it blows to call for help, hanging at the hip.
                var bone = Furniture.Plain(Bone, 0, 0.45f);
                Torso.Shape(bone, Torso.Temp(Lathe(new[] { V(0.035f, 0), V(0.028f, 0.06f), V(0.016f, 0.13f), V(0.008f, 0.19f) }, 8)),
                    new Vector3(0.15f * W, 0.93f, 0.05f), new Vector3(0, 0, 110));
                Torso.Ball(Leather(Leathers[1]), new Vector3(0.15f * W, 0.93f, 0.05f), new Vector3(0.075f, 0.075f, 0.075f));
            }
        }

        // The code-built goblin's body, rags and gear (a figure with no model: AdventurerFigure.CreateGoblin before 2026-12-06).
        void GoblinShell(bool armoured, bool agile, bool brute, bool chief, bool elite)
        {
            var rag = Cloth(Pick(new Color(0.42f, 0.33f, 0.22f), new Color(0.33f, 0.3f, 0.24f), new Color(0.5f, 0.38f, 0.26f), new Color(0.36f, 0.26f, 0.2f)));
            var hide = Leather(Pick(Leathers));
            Body(skin, brute || chief ? 1.12f : 1);
            Pelvis(rag);
            Legs(skin, skin, 0);
            Arms(skin, 0, null, brute || chief ? 1.18f : 1.02f, 0, hide);
            ArmSpread = brute || chief ? 10 : 8;
            Belt(Leather(Leathers[3]), 1.0f, 0.045f, null);
            Strap(hide, 1);
            float wf = WaistFront() + 0.014f;
            var front = FrontFlap(wf);
            front.Beam(rag, new Vector3(0, 0.99f, wf), new Vector3(0.01f, 0.7f, wf + 0.03f), 0.15f * W, 0.01f);
            front.Box(rag, new Vector3(0.035f * W, 0.69f, wf + 0.03f), new Vector3(0.05f * W, 0.05f, 0.01f), new Vector3(0, 0, 25)); // torn corner
            var back = BackFlap(-wf);
            back.Beam(rag, new Vector3(0, 0.99f, -wf), new Vector3(-0.01f, 0.68f, -wf - 0.04f), 0.17f * W, 0.01f);
            if (armoured || chief)
            {
                var plate = Metal(chief ? Steels[0] : Pick(Steels[1], Steels[2]));
                var rivet = Metal(chief ? Gold : Steels[0]);
                Pauldron(0, plate, 1.35f, 2);
                Pauldron(1, plate, 1.35f, 2);
                // A breastplate over the chest, and a dented helm with a brow guard down to the eyes.
                var p = new Vector2[5];
                for (int i = 0; i < 5; i++) { float y = 1.06f + 0.09f * i; p[i] = V(TorsoRadius(y) + 0.012f, y); }
                Turn(Torso, plate, 0, 0, p, Depth * 1.06f);
                for (int s = -1; s <= 1; s += 2) Torso.Ball(rivet, new Vector3(s * 0.07f * W, 1.36f, ChestFront + 0.012f), Vector3.one * 0.018f);
                ChestFront += 0.014f;
                BadgeZ += 0.014f;
                Turn(Head, plate, 0, -0.01f, new[] { V(0.118f, 1.72f), V(0.12f, 1.75f), V(0.104f, 1.8f), V(0.06f, 1.835f), V(0, 1.845f) }, 1.08f);
                Head.Box(plate, new Vector3(0, 1.727f, 0.112f), new Vector3(0.2f, 0.022f, 0.02f));
                hairCovered = true;
                Top = 1.85f;
                if (elite && !chief) // a ridge of red horsehair from brow to nape
                    Head.Beam(Cloth(EliteRed), new Vector3(0, 1.865f, 0.08f), new Vector3(0, 1.85f, -0.12f), 0.03f, 0.06f);
                if (chief)
                {
                    var horn = Furniture.Tinted(Bone, Furniture.Plaster, 0.28f, 0.3f);
                    for (int s = -1; s <= 1; s += 2)
                        Head.Shape(horn, Head.Temp(Lathe(new[] { V(0.028f, 0), V(0.022f, 0.07f), V(0.012f, 0.13f), V(0, 0.18f) }, 8)),
                            new Vector3(s * 0.1f, 1.79f, -0.01f), new Vector3(-15, 0, -s * 50));
                    Torso.Shape(Cloth(new Color(0.45f, 0.08f, 0.08f)), Torso.Temp(Extrude(new[] { V(-0.18f * W, 0), V(0.18f * W, 0), V(0.24f * W, -0.62f), V(-0.24f * W, -0.62f) }, 0.006f)),
                        new Vector3(0, 1.47f, -ChestFront - 0.04f), new Vector3(8, 0, 0));
                    Belt(Metal(Gold), 1.0f, 0.06f, Metal(Gold));
                    BackZ += 0.04f;
                    Top = 1.98f;
                }
            }
            if (agile)
            {
                var red = Cloth(new Color(0.78f, 0.1f, 0.08f));
                // On a bald or mohawked skull the band hugs the head; at hair width it floated round the crown like a halo.
                bool skull = L.HairStyle == 5 || L.HairStyle == 6;
                Band(red, skull ? 1.735f : 1.745f, 0.03f, skull ? -0.006f : 0.012f);
                for (int s = -1; s <= 1 && !Vroid; s += 2) // the tails go with the band
                    Head.Beam(red,new Vector3(s * 0.015f, 1.745f, -0.13f), new Vector3(s * 0.07f, 1.56f, -0.22f), 0.035f, 0.006f);
            }
            if (brute)
            {
                var fur = Furniture.Tinted(new Color(0.3f, 0.24f, 0.18f), Furniture.Weave, 0.15f, 0.02f);
                Turn(Torso, fur, 0, -0.01f, new[] { V(0.15f * W, 1.38f), V(0.24f * W, 1.44f), V(0.2f * W, 1.5f), V(0.08f, 1.55f) }, 0.85f);
                var bone = Furniture.Plain(Bone, 0, 0.45f);
                for (int i = -2; i <= 2; i++)
                    Torso.Shape(bone, Torso.Temp(Lathe(new[] { V(0.012f, 0), V(0, 0.05f) }, 6)),
                        new Vector3(i * 0.035f, 1.4f - 0.006f * i * i, ChestFront + 0.02f), new Vector3(180, 0, 0));
            }
        }

        // On the goblin model (HumanBody.Creature) its own belt, bracers and pauldrons show the modifiers in the game's leather
        // and metal: plain, leather bracers; armoured, steel bracers and pauldrons; agile, red leather; brutish, fur-brown
        // pauldrons; the chief, bright steel and a dark red belt. The elite's pennant and the coward's horn stay as pieces.
        void GoblinModelGear(bool armoured, bool agile, bool brute, bool chief)
        {
            bool metal = armoured || chief;
            var leather = agile ? GoblinAgileRed : Pick(Leathers);
            var steel = chief ? Steels[0] : Pick(Steels[1], Steels[2]);
            GoblinGear = new HumanBody.GoblinGear
            {
                Belt = chief ? GoblinChiefRed : agile ? GoblinAgileRed : Pick(Leathers[0], Leathers[2]),
                Bracers = true, MetalBracers = metal, Bracer = metal ? steel : leather,
                Shoulders = metal || brute, MetalShoulders = metal, Shoulder = metal ? steel : brute ? GoblinFur : leather,
            };
            // Its own face and build, so no two look like the downloaded model as it came (the author, 2026-12-06): ears long,
            // drooping or cut, a long or flat nose, by seed; the brute heavy-jawed, broad and paunchy, the agile lean with long
            // ears, the chief and the armoured with a hard brow.
            ref var gg = ref GoblinGear;
            float Roll(float lo, float hi) => lo + (hi - lo) * (float)R.NextDouble();
            switch (R.Next(4))
            {
                case 0: gg.EarsLong = Roll(0.5f, 1f); break;
                case 1: gg.EarsDroop = Roll(0.6f, 1f); break;
                case 2: gg.EarsShort = Roll(0.5f, 1f); break;
            }
            switch (R.Next(3))
            {
                case 0: gg.NoseLong = Roll(0.5f, 1f); break;
                case 1: gg.NoseFlat = Roll(0.5f, 1f); break;
            }
            gg.Jaw = brute ? Roll(0.8f, 1f) : chief ? Roll(0.5f, 0.8f) : Roll(0f, 0.5f);
            gg.Brow = chief || armoured ? Roll(0.7f, 1f) : Roll(0f, 0.6f);
            gg.Belly = brute ? Roll(0.6f, 1f) : agile ? 0f : Roll(0f, 0.5f);
            gg.Head = Roll(GoblinHeadMin, GoblinHeadMax);
            gg.Chest = brute || chief ? GoblinBruteChest : agile ? GoblinAgileChest : 1f;
            if (agile && gg.EarsShort > 0) { gg.EarsShort = 0; gg.EarsLong = Roll(0.6f, 1f); }
            // Clothes: the chief's horned pot, the armoured one's pot, the agile one's red cap; the rest a cap now and then, in
            // red, brown or moss. Brutes and chiefs wear their trophies: a necklace of teeth.
            gg.Hat = chief ? HumanBody.GoblinHat.HornedPot : armoured ? HumanBody.GoblinHat.Pot
                : agile || R.NextDouble() < GoblinCapChance ? HumanBody.GoblinHat.Cap : HumanBody.GoblinHat.None;
            gg.Cap = agile ? GoblinAgileRed : Pick(GoblinCapColours);
            gg.Teeth = brute || chief || R.NextDouble() < GoblinTeethChance;
        }

        // Big skull and wide jaw, a long hooked nose, slanted yellow eyes (or glowing in its element), heavy brows, long ears
        // sticking out to the sides, and two fangs over the upper lip.
        void GoblinFace()
        {
            var k = Head;
            k.Ball(skin, new Vector3(0, 1.69f, 0.0f), new Vector3(0.2f, 0.215f, 0.215f));
            k.Ball(skin, new Vector3(0, 1.625f, 0.03f), new Vector3(0.175f, 0.105f, 0.17f));
            k.Shape(skin, k.Temp(Lathe(new[] { V(0.026f, 0), V(0.018f, 0.05f), V(0, 0.09f) }, 8)), new Vector3(0, 1.682f, 0.098f), new Vector3(108, 0, 0));
            var white = L.Eye is Color glow ? Furniture.Glow(glow, 2.2f) : Furniture.Plain(new Color(0.95f, 0.82f, 0.2f), 0, 0.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(white, new Vector3(s * 0.046f, 1.708f, 0.09f), new Vector3(0.04f, 0.024f, 0.022f));
                k.Ball(eye, new Vector3(s * 0.046f, 1.708f, 0.1f), new Vector3(0.009f, 0.022f, 0.008f));
                k.Box(skin, new Vector3(s * 0.047f, 1.728f, 0.096f), new Vector3(0.056f, 0.016f, 0.03f), new Vector3(0, 0, -s * 16));
                k.Shape(skin, k.Temp(Lathe(new[] { V(0.04f, 0), V(0.034f, 0.07f), V(0.016f, 0.15f), V(0, 0.2f) }, 8)),
                    new Vector3(s * 0.09f, 1.7f, -0.015f), new Vector3(-12, 0, -s * 78), 1);
                k.Shape(Furniture.Plain(Bone, 0, 0.6f), k.Temp(Lathe(new[] { V(0.008f, 0), V(0, 0.024f) }, 5)), new Vector3(s * 0.028f, 1.612f, 0.105f));
            }
            k.Box(lip, new Vector3(0, 1.618f, 0.104f), new Vector3(0.07f, 0.01f, 0.012f));
            browsCovered = true;
        }

        // ---------- Body ----------

        static Vector2 V(float r, float y) => new Vector2(r, y);

        // A surface turned round a vertical axis through (x, z), squashed front to back by depth; or round a tilted axis at (ax, ay).
        static void Turn(FurnitureKit k, Finish f, float x, float z, Vector2[] profile, float depth = 1) =>
            k.Add(f, k.Temp(Lathe(profile, 12)), new Vector3(x, 0, z), Quaternion.identity, new Vector3(1, 1, depth));

        static void Turn(FurnitureKit k, Finish f, float x, float z, Vector2[] profile, float depth, float ax, float ay, Vector3 euler) =>
            k.Add(f, k.Temp(Lathe(profile, 8)), new Vector3(ax + x, ay, z), Quaternion.Euler(euler), new Vector3(1, 1, depth));

        static readonly float[] TorsoY = { 0.93f, 1.04f, 1.16f, 1.30f, 1.39f, 1.45f, 1.50f, 1.535f };
        static readonly float[] TorsoR = { 0.145f, 0.137f, 0.15f, 0.172f, 0.178f, 0.165f, 0.12f, 0.05f };

        // The bare shell's radius at height y for a build of width 1 (no bulk, shoulder or hip scale): what a VRoid torso is fitted against.
        public static float BareTorsoRadius(float y)
        {
            if (y <= TorsoY[0]) return TorsoR[0];
            for (int i = 1; i < TorsoY.Length; i++)
                if (y <= TorsoY[i]) return Mathf.Lerp(TorsoR[i - 1], TorsoR[i], Mathf.InverseLerp(TorsoY[i - 1], TorsoY[i], y));
            return TorsoR[TorsoR.Length - 2]; // above the neck ring: the collar, not the 5 cm neck
        }

        float TorsoScale(float y)
        {
            if (y <= 1.04f) return Mathf.Lerp(L.HipScale, 1f, Mathf.InverseLerp(0.93f, 1.04f, y));
            if (y >= 1.30f) return Mathf.Lerp(1f, L.ShoulderScale, Mathf.InverseLerp(1.30f, 1.45f, y));
            return 1f;
        }

        float TorsoRadius(float y)
        {
            for (int i = 1; i < TorsoY.Length; i++)
                if (y <= TorsoY[i]) return Mathf.Lerp(TorsoR[i - 1], TorsoR[i], Mathf.InverseLerp(TorsoY[i - 1], TorsoY[i], y)) * W * bulk * TorsoScale(y);
            return TorsoR[TorsoR.Length - 1];
        }

        float WaistFront() => TorsoRadius(1.02f) * Depth;

        void Body(Finish shirt, float thick = 1)
        {
            bulk = thick;
            ChestFront = BackZ = TorsoR[4] * W * thick * TorsoScale(TorsoY[4]) * Depth;
            float r = TorsoRadius(BadgeY), x = BadgeX * W;
            BadgeZ = Depth * Mathf.Sqrt(Mathf.Max(0f, r * r - x * x)); // the chest's surface where the rank plate goes
            if (Vroid)
            {
                Paint.Shirt = ColorOf(shirt);
                return;
            }
            var p = new Vector2[TorsoY.Length];
            for (int i = 0; i < p.Length; i++) p[i] = V(TorsoR[i] * (i < p.Length - 1 ? W * thick * TorsoScale(TorsoY[i]) : 1), TorsoY[i]);
            Turn(Torso, shirt, 0, 0, p, Depth);
            Torso.Rod(skin, new Vector3(0, 1.47f, 0), new Vector3(0, 1.6f, 0.005f), 0.043f);
        }

        void Pelvis(Finish f)
        {
            if (Vroid)
            {
                Paint.Pants = ColorOf(f);
                return;
            }
            float w = W * L.HipScale;
            Turn(Hips, f, 0, 0, new[] { V(0.09f * w, 0.79f), V(0.14f * w, 0.86f), V(0.146f * w, 0.97f) }, 0.72f);
        }

        // Thighs, knees and shins in pants, then boots up to bootTop (0: low shoes). wide: baggy trousers.
        void Legs(Finish pants, Finish boots, float bootTop, float wide = 1)
        {
            if (Vroid)
            {
                Paint.Pants = ColorOf(pants);
                Paint.Boots = ColorOf(boots);
                Paint.BootTop = bootTop > 0.1f ? bootTop / HipY : LowShoeTop;
                return;
            }
            for (int i = 0; i < 2; i++)
            {
                var k = Leg[i];
                float x = (i == 0 ? 1 : -1) * LegX(W, L.HipScale);
                Turn(k, pants, x, 0, new[] { V(0.05f * W * wide, 0.47f), V(0.064f * W * wide, 0.62f), V(0.075f * W * wide, 0.82f), V(0.079f * W * Mathf.Min(wide, 1.15f), 0.96f) });
                k.Ball(pants, new Vector3(x, 0.48f, 0.006f), Vector3.one * 0.1f * W * Mathf.Sqrt(wide));
                Turn(k, pants, x, 0.003f, wide > 1
                    ? new[] { V(0.045f * W, 0.09f), V(0.052f * W * wide, 0.2f), V(0.055f * W * wide, 0.4f), V(0.054f * W * wide, 0.48f) }
                    : new[] { V(0.042f * W, 0.09f), V(0.05f * W, 0.3f), V(0.054f * W, 0.48f) });
                if (bootTop > 0.1f) Turn(k, boots, x, 0.004f, new[] { V(0.056f * W, 0.05f), V(0.058f * W, bootTop - 0.03f), V(0.062f * W, bootTop) });
                k.Ball(boots, new Vector3(x, 0.07f, 0.002f), new Vector3(0.09f * W, 0.08f, 0.1f));
                k.Box(boots, new Vector3(x, 0.035f, 0.035f), new Vector3(0.092f * W, 0.07f, 0.2f));
                k.Ball(boots, new Vector3(x, 0.04f, 0.13f), new Vector3(0.092f * W, 0.08f, 0.1f));
            }
        }

        // Shoulders, upper arms, elbows and forearms; the sleeve covers from the shoulder down to sleeveTo of the arm (0: bare).
        // bell: how much a wide sleeve flares at its end; cuff: a bracer over the forearm; glove: the hands (null: bare).
        void Arms(Finish sleeve, float sleeveTo, Finish? glove, float thick, float bell, Finish? cuff)
        {
            if (Vroid)
            {
                if (sleeveTo > 0) Paint.Sleeve = ColorOf(sleeve);
                Paint.SleeveTo = sleeveTo;
                Paint.Gloves = glove is Finish g ? ColorOf(g) : Color.clear;
                if (cuff is Finish cf)
                {
                    Paint.Cuffs = ColorOf(cf);
                    Paint.CuffFrom = CuffFrom;
                }
            }
            for (int i = 0; i < 2; i++)
            {
                var k = Arm[i];
                float side = i == 0 ? 1 : -1, x = side * ShoulderX(W, L.ShoulderScale), th = thick * W, y = ShoulderY;
                float split = y - 0.565f * sleeveTo;
                if (!Vroid)
                {
                    k.Ball(sleeveTo > 0 ? sleeve : skin, new Vector3(x, y, 0), Vector3.one * 0.105f * th);
                    Limb(k, x, new[] { V(0.04f * th, y - 0.3f), V(0.046f * th, y - 0.17f), V(0.05f * th, y - 0.02f) }, split, sleeve);
                    k.Ball(split <= y - 0.3f ? sleeve : skin, new Vector3(x, y - 0.3f, -0.004f), Vector3.one * 0.082f * th * (split <= y - 0.3f ? 1.08f : 1));
                    Limb(k, x, new[] { V(0.031f * th, y - 0.565f), V(0.039f * th, y - 0.42f), V(0.041f * th, y - 0.3f) }, split, sleeve);
                }
                if (bell > 0 && sleeveTo > 0)
                    Turn(k, sleeve, x, 0.01f, new[] { V(0.04f * th + bell, split - 0.005f), V(0.04f * th + bell * 0.75f, split + 0.04f), V(0.046f * th, split + 0.16f) });
                if (!Vroid)
                {
                    if (cuff is Finish c) Turn(k, c, x, 0.002f, new[] { V(0.036f * th, y - 0.555f), V(0.045f * th, y - 0.38f) });
                    var h = Hand[i];
                    var g = glove ?? skin;
                    float hy = y - ArmReach;
                    h.Ball(g, new Vector3(x, hy - 0.02f, 0.008f), new Vector3(0.068f, 0.095f, 0.052f) * Mathf.Max(1, thick * 0.95f));
                    h.Ball(g, new Vector3(x - side * 0.024f, hy - 0.005f, 0.03f), new Vector3(0.028f, 0.05f, 0.028f));
                }
            }
        }

        // A turned limb split at y: above it in the sleeve (a little fuller), below it bare skin.
        void Limb(FurnitureKit k, float x, Vector2[] profile, float split, Finish sleeve)
        {
            var below = new List<Vector2>();
            var above = new List<Vector2>();
            for (int i = 0; i < profile.Length; i++)
            {
                if (profile[i].y < split) below.Add(profile[i]);
                else above.Add(profile[i] * new Vector2(1.1f, 1));
                if (i + 1 < profile.Length && profile[i].y < split && profile[i + 1].y > split)
                {
                    float r = Mathf.Lerp(profile[i].x, profile[i + 1].x, Mathf.InverseLerp(profile[i].y, profile[i + 1].y, split));
                    below.Add(V(r, split + 0.005f));
                    above.Add(V(r * 1.1f, split));
                }
            }
            if (!Vroid && below.Count >= 2) Turn(k, skin, x, 0, below.ToArray());
            if (above.Count >= 2) Turn(k, sleeve, x, 0, above.ToArray());
        }

        // From the waist to just above the floor, flaring; the legs swing less inside it.
        void Robe(Finish f, float hem, Finish? trim)
        {
            Turn(Hips, f, 0, 0, RobeProfile(hem, 0), 0.82f);
            if (trim is Finish t) Turn(Hips, t, 0, 0, new[] { V(hem * W + 0.008f, 0.1f), V(hem * W * 0.985f + 0.008f, 0.15f) }, 0.82f);
            robeHem = hem;
            LegSwing = 0.45f;
        }

        float robeHem;
        Vector2[] RobeProfile(float hem, float grow) => new[] { V(hem * W + grow, 0.1f), V(hem * 0.88f * W + grow, 0.3f), V(0.2f * W * L.HipScale + grow, 0.62f), V(0.158f * W * L.HipScale + grow, 0.9f), V(0.15f * W + grow, 1.04f) };

        float RobeFront(float y)
        {
            var p = RobeProfile(robeHem, 0);
            for (int i = 1; i < p.Length; i++)
                if (y <= p[i].y) return Mathf.Lerp(p[i - 1].x, p[i].x, Mathf.InverseLerp(p[i - 1].y, p[i].y, y)) * 0.82f;
            return p[p.Length - 1].x * 0.82f;
        }

        void Belt(Finish f, float y, float h, Finish? buckle)
        {
            float r = TorsoRadius(y) + 0.008f;
            Turn(Torso, f, 0, 0, new[] { V(r, y - h / 2), V(r, y + h / 2) }, Depth * 1.04f);
            if (buckle is Finish b) Torso.Box(b, new Vector3(0, y, r * Depth * 1.04f + 0.004f), new Vector3(0.05f, Mathf.Min(0.05f, h * 0.8f), 0.012f));
        }

        // A strap across the chest from one shoulder to the other hip (side: the shoulder it starts on).
        void Strap(Finish f, int side) =>
            Torso.Beam(f, new Vector3(side * 0.13f * W, 1.44f, ChestFront * 0.9f + 0.006f), new Vector3(-side * 0.12f * W, 1.03f, WaistFront() + 0.01f), 0.012f, 0.045f);

        // A dome over the shoulder (moves with the arm), with extra lames below for plate.
        void Pauldron(int arm, Finish f, float size, int layers)
        {
            float side = arm == 0 ? 1 : -1, x = side * ShoulderX(W, L.ShoulderScale);
            for (int i = 0; i < layers; i++)
            {
                float s = size * W * (1 - 0.12f * i);
                var dome = Lathe(new[] { V(0.075f * s, -0.06f), V(0.08f * s, -0.01f), V(0.066f * s, 0.04f), V(0.036f * s, 0.072f), V(0, 0.08f) }, 12);
                Arm[arm].Add(f, Arm[arm].Temp(dome), new Vector3(x + side * 0.012f, ShoulderY + 0.012f - 0.055f * i, 0), Quaternion.Euler(0, 0, -side * (22 + 10 * i)), new Vector3(1, 1, 1.05f));
            }
        }

        // A short cape over the shoulders, wide enough for the arms to swing under it.
        void Capelet(Finish f, float bottom)
        {
            // shortcut: left off the VRoid body (cut for the old puppet's torso, it stands out as a stiff disc round the
            // shoulders), until a cape that hangs is made as a garment of the kit.
            if (Vroid) return;
            float sw = W * L.ShoulderScale;
            Turn(Torso, f, 0, -0.005f, new[] { V(0.275f * sw, bottom), V(0.255f * sw, bottom + 0.06f), V(0.2f * sw, 1.45f), V(0.13f * sw, 1.505f), V(0.072f, 1.545f) }, 0.74f);
            BackZ = Mathf.Max(BackZ, 0.275f * sw * 0.74f);
            ChestFront = 0.24f * sw * 0.74f; // its front at chest height: what lies on the chest from here on lies on it
            BadgeZ = Mathf.Max(BadgeZ, 0.74f * Mathf.Sqrt(Mathf.Pow(0.24f * sw, 2) - Mathf.Pow(BadgeX * W, 2)));
        }

        // A hood up: a shell over the top, back and sides of the head whose front stops behind the face, so it frames it,
        // and a cowl from under the chin down to the shoulders; point: a pointed tip at the back.
        void Hood(Finish f, bool point)
        {
            Head.Ball(f, new Vector3(0, 1.72f, -0.045f), new Vector3(0.255f, 0.275f, 0.265f));
            Turn(Head, f, 0, -0.03f, new[] { V(0.19f * W, 1.43f), V(0.15f, 1.5f), V(0.125f, 1.56f), V(0.1f, 1.62f), V(0, 1.68f) }, 0.92f);
            if (point) Head.Shape(f, Head.Temp(Lathe(new[] { V(0.06f, 0), V(0, 0.17f) }, 8)), new Vector3(0, 1.8f, -0.12f), new Vector3(-58, 0, 0));
            hairCovered = true;
            Top = Mathf.Max(Top, 1.87f);
        }

        // A hood thrown back: folds of cloth behind the neck.
        void HoodDown(Finish f) => Torso.Ball(f, new Vector3(0, 1.53f, -0.1f), new Vector3(0.22f * W, 0.12f, 0.14f));

        // A band round the head at y: headband, circlet, veil band.
        // shortcut: hidden on the VRoid head (sized for the old hair ball, it floats as a halo), until head gear is fitted to it.
        void Band(Finish f, float y, float h, float grow = 0)
        {
            if (Vroid) return;
            Turn(Head, f, 0, -0.008f, new[] { V(0.106f + grow, y - h / 2), V(0.106f + grow, y + h / 2) }, 1.12f);
        }

        // Quiver across the back, its mouth over the right shoulder, with fletched arrows.
        void Quiver(Finish leather, Finish fletching)
        {
            // On the VRoid body it is a piece of its own, which the figure rests on the real back (as a sheathed weapon).
            var k = Vroid ? QuiverKit = Kit(new Vector3(0, SpineY, 0)) : Torso;
            // Higher on the VRoid back, clear of the hips: it hangs from the chest, and what reached the buttocks swung off them
            // with every lean of the spine.
            k.Push(new Vector3(0.07f * W, 1.17f + (Vroid ? VroidQuiverRise : 0f), -BackZ - 0.06f), Quaternion.Euler(0, 0, -22));
            Turn(k, leather, 0, 0, new[] { V(0.046f, -0.26f), V(0.052f, 0.19f), V(0.056f, 0.23f) });
            Turn(k, Metal(Gold), 0, 0, new[] { V(0.059f, 0.2f), V(0.059f, 0.235f) });
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.26f, r = i == 0 ? 0 : 0.027f;
                var at = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                k.Rod(Furniture.Plain(new Color(0.55f, 0.4f, 0.24f)), at + Vector3.up * 0.18f, at + Vector3.up * (0.33f + 0.02f * (i % 2)), 0.005f);
                k.Box(fletching, at + Vector3.up * (0.3f + 0.02f * (i % 2)), new Vector3(0.004f, 0.06f, 0.03f), new Vector3(0, i * 72, 0));
            }
            k.Pop();
            BackZ += 0.02f;
        }

        FurnitureKit FrontFlap(float z)
        {
            if (!FrontUsed) { FrontUsed = true; FrontPivot = new Vector3(0, WaistY, z); Front = Kit(FrontPivot); }
            return Front;
        }

        FurnitureKit BackFlap(float z)
        {
            if (!BackUsed) { BackUsed = true; BackPivot = new Vector3(0, WaistY, z); Back = Kit(BackPivot); }
            return Back;
        }

        // ---------- Head ----------

        void Face()
        {
            var k = Head;
            k.Ball(skin, new Vector3(0, 1.69f, 0.005f), new Vector3(0.19f, 0.235f, 0.215f));
            k.Ball(skin, new Vector3(0, 1.635f, 0.02f), new Vector3(0.15f, 0.11f, 0.17f));
            k.Ball(skin, new Vector3(0, 1.672f, 0.112f), new Vector3(0.032f, 0.045f, 0.04f));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(eye, new Vector3(s * 0.04f, 1.705f, 0.098f), new Vector3(0.026f, 0.034f, 0.016f));
                k.Ball(skin, new Vector3(s * 0.094f, 1.69f, -0.005f), new Vector3(0.03f, 0.055f, 0.04f));
            }
            k.Box(lip, new Vector3(0, 1.627f, 0.103f), new Vector3(0.036f, 0.008f, 0.012f));
        }

        void Brows()
        {
            for (int s = -1; s <= 1; s += 2)
                Head.Box(hair, new Vector3(s * 0.043f, 1.738f, 0.098f), new Vector3(0.048f, 0.011f, 0.012f), new Vector3(0, 0, -s * 8));
        }

        void Beard()
        {
            if (Vroid) return;
            var k = Head;
            k.Ball(hair, new Vector3(0, 1.6f, 0.05f), new Vector3(0.14f, 0.1f, 0.1f));
            for (int s = -1; s <= 1; s += 2) k.Ball(hair, new Vector3(s * 0.068f, 1.645f, 0.02f), new Vector3(0.045f, 0.11f, 0.08f));
            k.Box(hair, new Vector3(0, 1.648f, 0.106f), new Vector3(0.06f, 0.013f, 0.014f));
        }

        void HairDo()
        {
            var k = Head;
            int style = L.HairStyle;
            if (style != 5) k.Ball(hair, new Vector3(0, 1.725f, -0.02f), new Vector3(0.205f, 0.215f, 0.215f));
            switch (style)
            {
                case 1: // long
                    k.Ball(hair, new Vector3(0, 1.6f, -0.075f), new Vector3(0.2f, 0.32f, 0.09f));
                    for (int s = -1; s <= 1; s += 2) k.Ball(hair, new Vector3(s * 0.09f, 1.64f, -0.005f), new Vector3(0.04f, 0.17f, 0.08f));
                    break;
                case 2: // ponytail
                    k.Ball(hair, new Vector3(0, 1.73f, -0.125f), Vector3.one * 0.05f);
                    k.Shape(hair, k.Temp(Tube(new List<Vector3> { new Vector3(0, 1.73f, -0.13f), new Vector3(0, 1.67f, -0.17f), new Vector3(0, 1.56f, -0.172f), new Vector3(0, 1.47f, -0.15f) },
                        new[] { 0.034f, 0.032f, 0.024f, 0.01f }, 8)), Vector3.zero);
                    break;
                case 3: // bun
                    k.Ball(hair, new Vector3(0, 1.8f, -0.075f), new Vector3(0.09f, 0.08f, 0.09f));
                    Top = Mathf.Max(Top, 1.85f);
                    break;
                case 4: // spiky
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (i - 3) * 26;
                        k.Shape(hair, k.Temp(Lathe(new[] { V(0.035f, 0), V(0, 0.1f) }, 6)), new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.06f, 1.79f, -0.03f - Mathf.Cos(a * Mathf.Deg2Rad) * 0.03f),
                            new Vector3(-25 - (i % 2) * 20, 0, -a * 0.9f));
                    }
                    Top = Mathf.Max(Top, 1.9f);
                    break;
                case 5: // bald
                    Top = 1.815f;
                    break;
                case 6: // mohawk
                    k.Box(hair, new Vector3(0, 1.81f, -0.02f), new Vector3(0.035f, 0.075f, 0.21f));
                    Top = Mathf.Max(Top, 1.86f);
                    break;
                case 7: // braids
                    for (int s = -1; s <= 1; s += 2)
                        k.Shape(hair, k.Temp(Tube(new List<Vector3> { new Vector3(s * 0.085f, 1.68f, -0.01f), new Vector3(s * 0.1f, 1.58f, 0.02f), new Vector3(s * 0.1f, 1.46f, 0.05f) },
                            new[] { 0.028f, 0.024f, 0.014f }, 7)), Vector3.zero);
                    break;
                case 8: // fringe
                    k.Ball(hair, new Vector3(0, 1.765f, 0.07f), new Vector3(0.17f, 0.055f, 0.065f));
                    break;
            }
        }
    }
}
