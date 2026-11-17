using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary, Mythic }

    // Saved by number: only append. Sword must stay 0, which is what saves from before families load as.
    public enum WeaponFamily { Sword, Katana, Rapier, Dagger, Axe, Mace, Spear, Bow, Crossbow, Staff, Wand, DarkFocus, HolySymbol, Shield, Gauntlets }

    // The noun of the name, chosen by the shape. The first four are the old BladeType, in the same order.
    public enum WeaponType
    {
        ShortSword, Greatsword, Saber, Sword, Katana, Rapier, Dagger, Axe, GreatAxe, Mace, GreatMace, Hammer, GreatHammer,
        Spear, Halberd, ShortBow, LongBow, RecurveBow, Crossbow, HeavyCrossbow, Staff, Crook, Wand, Totem, Skull, Sceptre, Reliquary,
        Buckler, Shield, TowerShield, Knuckles, Gauntlets, Claws,
    }

    // Two-handed takes both hands (gauntlets are worn on both); off-hand-only goes only in the off hand.
    public enum Handedness { OneHanded, TwoHanded, OffHandOnly }
    public enum DamageKind { Slash, Pierce, Blunt, Magic }
    public enum Stat { Strength, Dexterity, Intelligence, Wisdom, Constitution, Charisma, Luck }

    // Base traits for the future combat; no rule reads them yet except Hands. Provisional numbers.
    // Reach: metres of melee reach, or useful range for bows, crossbows and foci. Speed: attacks relative to a one-handed sword (1).
    public readonly struct WeaponTraits
    {
        public readonly WeaponFamily Family;
        public readonly Handedness Hands;
        public readonly float Reach, Speed;
        public readonly DamageKind Damage;
        public readonly Stat Stat; // what its power scales with

        WeaponTraits(WeaponFamily family, Handedness hands, float reach, float speed, DamageKind damage, Stat stat)
        {
            Family = family; Hands = hands; Reach = reach; Speed = speed; Damage = damage; Stat = stat;
        }

        const Handedness One = Handedness.OneHanded, Two = Handedness.TwoHanded, Off = Handedness.OffHandOnly;
        const DamageKind Slash = DamageKind.Slash, Pierce = DamageKind.Pierce, Blunt = DamageKind.Blunt, Magic = DamageKind.Magic;
        const Stat Str = Stat.Strength, Dex = Stat.Dexterity, Int = Stat.Intelligence, Wis = Stat.Wisdom, Con = Stat.Constitution;

        static readonly WeaponTraits[] ByType = // same order as WeaponType
        {
            new WeaponTraits(WeaponFamily.Sword, One, 1.0f, 1.15f, Slash, Dex),       // ShortSword
            new WeaponTraits(WeaponFamily.Sword, Two, 1.8f, 0.7f, Slash, Str),        // Greatsword
            new WeaponTraits(WeaponFamily.Sword, One, 1.3f, 1.05f, Slash, Dex),       // Saber
            new WeaponTraits(WeaponFamily.Sword, One, 1.4f, 1f, Slash, Str),          // Sword
            new WeaponTraits(WeaponFamily.Katana, Two, 1.6f, 0.95f, Slash, Dex),      // Katana
            new WeaponTraits(WeaponFamily.Rapier, One, 1.6f, 1.2f, Pierce, Dex),      // Rapier
            new WeaponTraits(WeaponFamily.Dagger, One, 0.6f, 1.5f, Pierce, Dex),      // Dagger
            new WeaponTraits(WeaponFamily.Axe, One, 1.1f, 0.9f, Slash, Str),          // Axe
            new WeaponTraits(WeaponFamily.Axe, Two, 1.8f, 0.65f, Slash, Str),         // GreatAxe
            new WeaponTraits(WeaponFamily.Mace, One, 1f, 0.9f, Blunt, Str),           // Mace
            new WeaponTraits(WeaponFamily.Mace, Two, 1.6f, 0.65f, Blunt, Str),        // GreatMace
            new WeaponTraits(WeaponFamily.Mace, One, 1f, 0.85f, Blunt, Str),          // Hammer
            new WeaponTraits(WeaponFamily.Mace, Two, 1.7f, 0.6f, Blunt, Str),         // GreatHammer
            new WeaponTraits(WeaponFamily.Spear, Two, 2.4f, 0.95f, Pierce, Str),      // Spear
            new WeaponTraits(WeaponFamily.Spear, Two, 2.4f, 0.75f, Slash, Str),       // Halberd
            new WeaponTraits(WeaponFamily.Bow, Two, 25f, 1.1f, Pierce, Dex),          // ShortBow
            new WeaponTraits(WeaponFamily.Bow, Two, 40f, 0.8f, Pierce, Dex),          // LongBow
            new WeaponTraits(WeaponFamily.Bow, Two, 32f, 1f, Pierce, Dex),            // RecurveBow
            new WeaponTraits(WeaponFamily.Crossbow, Two, 35f, 0.6f, Pierce, Dex),     // Crossbow
            new WeaponTraits(WeaponFamily.Crossbow, Two, 45f, 0.45f, Pierce, Str),    // HeavyCrossbow
            new WeaponTraits(WeaponFamily.Staff, Two, 25f, 0.9f, Magic, Int),         // Staff
            new WeaponTraits(WeaponFamily.Staff, Two, 25f, 0.9f, Magic, Wis),         // Crook
            new WeaponTraits(WeaponFamily.Wand, One, 20f, 1.2f, Magic, Int),          // Wand
            new WeaponTraits(WeaponFamily.DarkFocus, One, 22f, 1f, Magic, Int),       // Totem
            new WeaponTraits(WeaponFamily.DarkFocus, Off, 22f, 1f, Magic, Int),       // Skull
            new WeaponTraits(WeaponFamily.HolySymbol, One, 20f, 1f, Magic, Wis),      // Sceptre
            new WeaponTraits(WeaponFamily.HolySymbol, Off, 20f, 1f, Magic, Wis),      // Reliquary
            new WeaponTraits(WeaponFamily.Shield, Off, 0.7f, 1.2f, Blunt, Dex),       // Buckler
            new WeaponTraits(WeaponFamily.Shield, Off, 0.8f, 1f, Blunt, Str),         // Shield
            new WeaponTraits(WeaponFamily.Shield, Off, 0.8f, 0.7f, Blunt, Con),       // TowerShield
            new WeaponTraits(WeaponFamily.Gauntlets, Two, 0.7f, 1.4f, Blunt, Dex),    // Knuckles
            new WeaponTraits(WeaponFamily.Gauntlets, Two, 0.7f, 1.2f, Blunt, Str),    // Gauntlets
            new WeaponTraits(WeaponFamily.Gauntlets, Two, 0.8f, 1.4f, Slash, Dex),    // Claws
        };

        public static WeaponTraits Of(WeaponType type) => ByType[(int)type];
        public static int TypeCount => ByType.Length;
    }

    // Which families each base class can wield, covering both of its paths (DISENO.md, "Clases").
    public static class ClassWeapons
    {
        static readonly WeaponFamily[][] ByClass = // same order as AdventurerClass
        {
            // Warrior. Strength (Berserker, Gladiator): axes, hammers, greatswords, spear. Technique (Swordsman, Samurai): swords, katana.
            new[] { WeaponFamily.Sword, WeaponFamily.Katana, WeaponFamily.Axe, WeaponFamily.Mace, WeaponFamily.Spear },
            // Knight. Shield (Templar, Royal Guard) and Oath (Paladin, Dark Knight): sword, mace or spear, with a shield.
            new[] { WeaponFamily.Sword, WeaponFamily.Mace, WeaponFamily.Spear, WeaponFamily.Shield },
            // Brawler. Discipline (Monk, Spirit Fist) and Instinct (Pugilist, Beast Fighter, who favours claws): fists.
            new[] { WeaponFamily.Gauntlets },
            // Thief. Edge (Assassin, Duelist) and Deceit (Poisoner, Infiltrator): daggers, and the duelist's rapier.
            new[] { WeaponFamily.Dagger, WeaponFamily.Rapier },
            // Marksman. Precision (Sniper, Trapper) and Nature (Tamer, Nature Shooter): bows and crossbows.
            new[] { WeaponFamily.Bow, WeaponFamily.Crossbow },
            // Sorcerer. Lore (Elementalist, Arcanist) and Art (Illusionist, Bard): staff or wand.
            new[] { WeaponFamily.Staff, WeaponFamily.Wand },
            // Warlock. Death (Necromancer, Curser) and Pact (Summoner, Possessed): dark focus or staff, and a ritual dagger.
            new[] { WeaponFamily.DarkFocus, WeaponFamily.Staff, WeaponFamily.Dagger },
            // Healer. Grace (Cleric, Herald) and Judgement (Inquisitor, Martyr): mace with a holy symbol, or a staff.
            new[] { WeaponFamily.Mace, WeaponFamily.HolySymbol, WeaponFamily.Staff },
        };

        public static IReadOnlyList<WeaponFamily> Of(AdventurerClass c) => ByClass[(int)c];
        public static bool CanWield(AdventurerClass c, WeaponFamily f) => Array.IndexOf(ByClass[(int)c], f) >= 0;
    }

    public class Weapon
    {
        public WeaponFamily Family;
        public int BlueprintSeed, ValueSeed;
        public Rarity Rarity;
        public int Material; // index 0..WeaponGenerator.MaterialCount-1; display text lives in the presentation layer

        // Name parts as data; the presentation layer assembles the display name.
        public WeaponType Type;
        public string ProperName; // only Legendary and above; null otherwise
        public int? NameEffect => Effects.Count > 0 ? Effects[0].type : (int?)null; // its suffix goes in the name

        public WeaponTraits Traits => WeaponTraits.Of(Type);
        public Handedness Hands => Traits.Hands;

        // Shape, in metres (shape ints pick a variant), read by the 3D model builder of the family. What each field means:
        //   blades (Sword, Katana, Rapier, Dagger): Length/Width/Curve/Tip of the blade; HeadSize guard width, HeadShape guard style; Detail extra (rapier rings, katana wrap)
        //   Axe, Mace, Spear: Length haft; Width haft radius; HeadSize size of the head, HeadShape its kind; Curve and Tip shape the head; Detail haft or head ornament
        //   Bow: Length span; Width limb thickness; Curve brace depth; Tip curl of the tips; HeadShape limb profile; Detail riser ornament
        //   Crossbow: Length stock; Width stock; HeadSize prod span; Curve prod bend; HeadShape prod kind; Detail stirrup or windlass
        //   Staff, Wand, DarkFocus, HolySymbol: Length shaft; Width shaft radius; HeadSize head size, HeadShape its kind; Curve how gnarled; Detail ornament
        //   Shield: Length height; Width width; Curve dome; Tip paint colour (0..1); HeadSize boss; HeadShape outline; PommelShape rim; Detail emblem
        //   Gauntlets: Length cuff; Width fist; Tip spike or claw length; HeadShape kind; PommelShape knuckle ornament; Detail cuff plates
        public float Length, Width, Curve, Tip, HeadSize, GripLength, PommelSize;
        public int HeadShape, PommelShape, Detail;

        public int Damage;
        public readonly List<(int type, int value)> Effects = new List<(int, int)>(); // type: index 0..EffectCount-1
        public int? Passive, Active;  // index 0..PassiveCount-1 / 0..ActiveCount-1; null if none
        public int EstimatedValue;    // real value; the player does not see it
        public int? AppraisedValue;   // what the appraiser said; null if nobody appraised it
    }

    // A weapon comes from its family and two seeds: the blueprint seed fixes rarity, material, shape and which effects it has;
    // the value seed fixes how much each number is worth. Found loot: both equal.
    // Forging from a blueprint: same family and blueprint seed, a different value seed.
    // Every family shares the rarity roll, material, effects, skills, name and value; only the shape rolls are its own.
    public static class WeaponGenerator
    {
        public const int MaterialCount = 6, EffectCount = 8, PassiveCount = 4, ActiveCount = 4;
        static readonly string[] SyllablesA = { "Val", "Kar", "Eld", "Mor", "Syl", "Dra", "Ast", "Fen" };
        static readonly string[] SyllablesB = { "dris", "gath", "ion", "wen", "thar", "mir", "ael", "zor" };

        // Per rarity: cumulative cap out of 1000, chance of passive and of active. Number of effects = rarity.
        static readonly int[] RarityCap = { 600, 850, 950, 990, 999, 1000 };
        static readonly double[] PassiveChance = { 0, 0, 0.3, 0.6, 1, 1 };
        static readonly double[] ActiveChance = { 0, 0, 0, 0.3, 0.7, 1 };

        // Rolls the family's shape and type; returns the damage multiplier from its size.
        delegate double Shaper(Weapon w, Random shape);
        static readonly Shaper[] Shapers =
        {
            SwordShape, KatanaShape, RapierShape, DaggerShape, AxeShape, MaceShape, SpearShape, BowShape, CrossbowShape,
            StaffShape, WandShape, DarkFocusShape, HolySymbolShape, ShieldShape, GauntletsShape,
        };

        public static Weapon Generate(WeaponFamily family, int blueprintSeed, int? valueSeed = null, Rarity? forcedRarity = null)
        {
            var shape = new Random(blueprintSeed);
            var values = new Random(valueSeed ?? blueprintSeed);
            var w = new Weapon { Family = family, BlueprintSeed = blueprintSeed, ValueSeed = valueSeed ?? blueprintSeed };

            int roll = shape.Next(1000);
            w.Rarity = forcedRarity ?? (Rarity)Array.FindIndex(RarityCap, cap => roll < cap);
            int r = (int)w.Rarity;
            w.Material = Math.Clamp(r + shape.Next(-1, 2), 0, MaterialCount - 1);

            double size = Shapers[(int)family](w, shape);

            var available = new List<int>();
            for (int i = 0; i < EffectCount; i++) available.Add(i);
            for (int i = 0; i < r; i++)
            {
                int chosen = shape.Next(available.Count);
                w.Effects.Add((available[chosen], values.Next(3, 11) * (r + 1)));
                available.RemoveAt(chosen);
            }
            if (shape.NextDouble() < PassiveChance[r]) w.Passive = shape.Next(PassiveCount);
            if (shape.NextDouble() < ActiveChance[r]) w.Active = shape.Next(ActiveCount);
            string proper = SyllablesA[shape.Next(SyllablesA.Length)] + SyllablesB[shape.Next(SyllablesB.Length)]; // always rolled, to keep the sequence
            if (w.Rarity >= Rarity.Legendary) w.ProperName = proper;

            double quality = 0.9 + 0.2 * values.NextDouble();
            w.Damage = (int)Math.Round(10 * (1 + 0.5 * w.Material) * (1 + 0.4 * r) * size * quality);

            int effectPower = 0;
            foreach (var effect in w.Effects) effectPower += effect.value;
            w.EstimatedValue = (w.Damage * 5 + effectPower * 10) * (r + 1)
                + (w.Passive != null ? 500 * r : 0) + (w.Active != null ? 1000 * r : 0);
            return w;
        }

        static float Between(Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        // Same range as a sword's (0.6 + 0.5 × blade 0.5-1.4), so every family's damage and value are distributed as the swords'.
        static double SizeFactor(float size) => 0.85 + 0.45 * size;

        // The original sword: these rolls, in this order, keep old swords identical (pinned in WeaponGeneratorTests).
        static double SwordShape(Weapon s, Random shape)
        {
            s.Length = Between(shape, 0.5f, 1.4f);
            s.Width = Between(shape, 0.05f, 0.12f);
            s.Curve = shape.NextDouble() < 0.3 ? Between(shape, 0.05f, 0.18f) : 0;
            s.Tip = Between(shape, 0.15f, 0.4f);
            s.HeadSize = Between(shape, 0.15f, 0.35f);
            s.GripLength = Between(shape, 0.15f, 0.22f) + (s.Length > 1.1f ? 0.12f : 0);
            s.PommelSize = Between(shape, 0.03f, 0.06f);
            s.HeadShape = shape.Next(3);
            s.PommelShape = shape.Next(3);
            s.Type = s.Length < 0.75f ? WeaponType.ShortSword : s.Length >= 1.1f ? WeaponType.Greatsword : s.Curve > 0 ? WeaponType.Saber : WeaponType.Sword;
            return 0.6 + 0.5 * s.Length;
        }

        static double KatanaShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 0.85f + 0.3f * size;
            w.Width = Between(shape, 0.03f, 0.042f);
            w.Curve = Between(shape, 0.035f, 0.075f);
            w.Tip = Between(shape, 0.05f, 0.1f);
            w.HeadSize = Between(shape, 0.07f, 0.095f); // tsuba radius
            w.GripLength = Between(shape, 0.24f, 0.32f);
            w.PommelSize = Between(shape, 0.018f, 0.026f);
            w.HeadShape = shape.Next(3); // tsuba: round, square, lobed
            w.PommelShape = shape.Next(2);
            w.Detail = shape.Next(4); // wrap colour
            w.Type = WeaponType.Katana;
            return SizeFactor(size);
        }

        static double RapierShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 0.85f + 0.3f * size;
            w.Width = Between(shape, 0.018f, 0.028f);
            w.Tip = Between(shape, 0.1f, 0.25f);
            w.HeadSize = Between(shape, 0.16f, 0.28f); // quillons
            w.GripLength = Between(shape, 0.12f, 0.16f);
            w.PommelSize = Between(shape, 0.028f, 0.042f);
            w.HeadShape = shape.Next(3); // cup, swept rings, shells
            w.PommelShape = shape.Next(3);
            w.Detail = 1 + shape.Next(3); // side rings
            w.Type = WeaponType.Rapier;
            return SizeFactor(size);
        }

        static double DaggerShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 0.18f + 0.17f * size;
            w.Width = Between(shape, 0.03f, 0.055f);
            w.Curve = shape.NextDouble() < 0.3 ? Between(shape, 0.02f, 0.05f) : 0;
            w.Tip = Between(shape, 0.25f, 0.55f);
            w.HeadSize = Between(shape, 0.06f, 0.14f);
            w.GripLength = Between(shape, 0.09f, 0.12f);
            w.PommelSize = Between(shape, 0.018f, 0.03f);
            w.HeadShape = shape.Next(3); // bar, discs, S quillons
            w.PommelShape = shape.Next(3); // ball, ring, disc
            w.Type = WeaponType.Dagger;
            return SizeFactor(size);
        }

        static double AxeShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 0.5f + size;
            bool great = w.Length > 1.1f;
            w.Width = Between(shape, 0.016f, 0.024f) * (great ? 1.25f : 1);
            w.HeadSize = Between(shape, 0.13f, 0.22f) * (great ? 1.45f : 1); // blade height
            w.Curve = Between(shape, 0.1f, 0.5f);  // bulge of the edge
            w.Tip = Between(shape, 0f, 1f);        // beard drop
            w.GripLength = Between(shape, 0.12f, 0.2f);
            w.HeadShape = shape.Next(3);   // bearded, crescent, double-bit
            w.PommelShape = shape.Next(3); // back: plain, spike, hammer poll
            w.Detail = shape.Next(4);      // metal rings on the haft
            w.Type = great ? WeaponType.GreatAxe : WeaponType.Axe;
            return SizeFactor(size);
        }

        static double MaceShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 0.45f + 0.95f * size;
            bool great = w.Length > 1f;
            w.Width = Between(shape, 0.014f, 0.022f) * (great ? 1.3f : 1);
            w.HeadSize = Between(shape, 0.06f, 0.09f) * (great ? 1.5f : 1);
            w.Tip = Between(shape, 0f, 1f); // top spike when over 0.5
            w.GripLength = Between(shape, 0.12f, 0.18f);
            w.HeadShape = shape.Next(3);    // flanged, spiked ball, hammer
            w.PommelShape = shape.Next(3);  // butt: ball, spike, ring
            w.Detail = shape.Next(4);       // flange or spike count
            w.Type = w.HeadShape == 2 ? (great ? WeaponType.GreatHammer : WeaponType.Hammer) : great ? WeaponType.GreatMace : WeaponType.Mace;
            return SizeFactor(size);
        }

        static double SpearShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 1.7f + 0.7f * size;
            w.Width = Between(shape, 0.016f, 0.022f);
            w.HeadSize = Between(shape, 0.22f, 0.4f); // head length
            w.Curve = Between(shape, 0.05f, 0.1f);     // head width
            w.Tip = Between(shape, 0f, 1f);
            w.GripLength = Between(shape, 0.15f, 0.3f);
            w.HeadShape = shape.Next(3);   // leaf, winged, halberd
            w.PommelShape = shape.Next(2); // butt: ferrule, spike
            w.Detail = shape.Next(3);      // none, tassel, langets
            w.Type = w.HeadShape == 2 ? WeaponType.Halberd : WeaponType.Spear;
            return SizeFactor(size);
        }

        static double BowShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 1.0f + 0.8f * size;
            w.Width = Between(shape, 0.016f, 0.026f);
            w.Curve = Between(shape, 0.12f, 0.2f);
            w.Tip = Between(shape, 0.04f, 0.12f);
            w.GripLength = Between(shape, 0.1f, 0.16f);
            w.PommelSize = Between(shape, 0.008f, 0.014f);
            w.HeadShape = shape.Next(3); // simple, recurve, reflex
            w.Detail = shape.Next(3);    // riser ornament
            w.Type = w.Length >= 1.5f ? WeaponType.LongBow : w.HeadShape != 0 ? WeaponType.RecurveBow : WeaponType.ShortBow;
            return SizeFactor(size);
        }

        static double CrossbowShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 0.6f + 0.35f * size;
            bool heavy = size > 0.7f;
            w.Width = Between(shape, 0.035f, 0.05f) * (heavy ? 1.2f : 1);
            w.HeadSize = Between(shape, 0.5f, 0.75f) * (heavy ? 1.2f : 1); // prod span
            w.Curve = Between(shape, 0.06f, 0.14f);
            w.HeadShape = shape.Next(2);   // straight or recurved prod
            w.PommelShape = shape.Next(2); // butt: square, hooked
            w.Detail = heavy ? 2 : shape.Next(2); // stirrup, none; heavy ones carry a windlass
            w.Type = heavy ? WeaponType.HeavyCrossbow : WeaponType.Crossbow;
            return SizeFactor(size);
        }

        static double StaffShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 1.4f + 0.5f * size;
            w.Width = Between(shape, 0.018f, 0.028f);
            w.HeadSize = Between(shape, 0.045f, 0.075f);
            w.Curve = Between(shape, 0f, 0.03f);
            w.HeadShape = shape.Next(3);   // orb in prongs, crook, crystals
            w.PommelShape = shape.Next(2);
            w.Detail = shape.Next(4);      // metal bands
            w.Type = w.HeadShape == 1 ? WeaponType.Crook : WeaponType.Staff;
            return SizeFactor(size);
        }

        static double WandShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 0.28f + 0.17f * size;
            w.Width = Between(shape, 0.007f, 0.012f);
            w.HeadSize = Between(shape, 0.02f, 0.035f);
            w.GripLength = Between(shape, 0.08f, 0.12f);
            w.HeadShape = shape.Next(3);   // crystal, star, orb in a ring
            w.PommelShape = shape.Next(2);
            w.Detail = shape.Next(4);      // rings on the handle
            w.Type = WeaponType.Wand;
            return SizeFactor(size);
        }

        static double DarkFocusShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 0.12f + 0.6f * size;
            w.Width = Between(shape, 0.014f, 0.022f);
            w.HeadSize = Between(shape, 0.075f, 0.11f); // skull
            w.Curve = Between(shape, 0f, 0.025f);
            w.HeadShape = shape.Next(3);   // horns: none, ram, straight
            w.PommelShape = shape.Next(2); // claw foot, spike
            w.Detail = shape.Next(3);      // candle, feathers, beads
            w.Type = w.Length < 0.36f ? WeaponType.Skull : WeaponType.Totem;
            return SizeFactor(size);
        }

        static double HolySymbolShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 0.12f + 0.55f * size;
            w.Width = Between(shape, 0.012f, 0.018f);
            w.HeadSize = Between(shape, 0.07f, 0.11f);
            w.HeadShape = shape.Next(3);   // sun, cross in a ring, winged star
            w.PommelShape = shape.Next(2);
            w.Detail = 6 + shape.Next(7);  // sun rays
            w.Type = w.Length < 0.34f ? WeaponType.Reliquary : WeaponType.Sceptre;
            return SizeFactor(size);
        }

        static double ShieldShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.HeadShape = shape.Next(3); // round, heater, tower
            w.Length = w.HeadShape switch { 0 => 0.4f + 0.25f * size, 1 => 0.6f + 0.25f * size, _ => 0.95f + 0.3f * size };
            w.Width = w.HeadShape == 0 ? w.Length : w.Length * Between(shape, 0.55f, 0.75f);
            w.Curve = Between(shape, 0.02f, 0.08f);
            w.Tip = (float)shape.NextDouble();
            w.HeadSize = Between(shape, 0.045f, 0.075f);
            w.PommelShape = shape.Next(3); // wood edge, metal rim, studded rim
            w.Detail = shape.Next(4);      // none, cross, stripe, chevron
            w.Type = w.HeadShape == 0 ? WeaponType.Buckler : w.HeadShape == 1 ? WeaponType.Shield : WeaponType.TowerShield;
            return SizeFactor(size);
        }

        static double GauntletsShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.HeadShape = shape.Next(3); // knuckles, gauntlets, claws
            w.Length = w.HeadShape == 1 ? 0.14f + 0.1f * size : 0.05f + 0.06f * size; // cuff
            w.Width = Between(shape, 0.085f, 0.1f);
            w.Tip = w.HeadShape == 2 ? 0.1f + 0.1f * size : Between(shape, 0.01f, 0.04f);
            w.PommelShape = shape.Next(3); // knuckle plate, spikes, studs
            w.Detail = shape.Next(3);      // cuff plates
            w.Type = w.HeadShape == 0 ? WeaponType.Knuckles : w.HeadShape == 1 ? WeaponType.Gauntlets : WeaponType.Claws;
            return SizeFactor(size);
        }
    }
}
