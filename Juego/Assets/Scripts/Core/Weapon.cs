using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary, Mythic }

    // Saved by number: only append. Sword must stay 0, which is what saves from before families load as.
    // New kinds are families of their own (not new types in an old family) so every old family keeps its rolls for the same seeds.
    public enum WeaponFamily { Sword, Katana, Rapier, Dagger, Axe, Mace, Spear, Bow, Crossbow, Staff, Wand, DarkFocus, HolySymbol, Shield, Gauntlets, RepeatingCrossbow, Grimoire, Orb }

    // The noun of the name, chosen by the shape. The first four are the old BladeType, in the same order.
    public enum WeaponType
    {
        ShortSword, Greatsword, Saber, Sword, Katana, Rapier, Dagger, Axe, GreatAxe, Mace, GreatMace, Hammer, GreatHammer,
        Spear, Halberd, ShortBow, LongBow, RecurveBow, Crossbow, HeavyCrossbow, Staff, Crook, Wand, Totem,
        Skull, // retired: never generated since 2026-11-22; slot kept for ByType and saves
        Sceptre, Reliquary,
        Buckler, Shield, TowerShield, Knuckles, Gauntlets, Claws, RepeatingCrossbow, Grimoire, Orb,
    }

    // Two-handed takes both hands (gauntlets are worn on both); off-hand-only goes only in the off hand.
    public enum Handedness { OneHanded, TwoHanded, OffHandOnly }
    public enum DamageKind { Slash, Pierce, Blunt, Magic }
    public enum Stat { Strength, Dexterity, Intelligence, Wisdom, Constitution, Charisma, Luck }

    // Target damage per second by weapon role; per-hit DamageFactor = target / Speed (docs/borradores/estadisticas_y_danio.md section 3.8).
    public static class WeaponTuning
    {
        public const float ShortReach = 1f;
        public const float DpsShortReach = 0.95f;
        public const float DpsOneHand = 1f;
        public const float DpsTwoHand = 1.15f;
        public const float DpsRanged = 1f;
    }

    // Base traits of each type, read by the combat rules (Combat.cs) and the hands rule. Provisional numbers.
    // Reach: metres of melee reach, or useful range for bows, crossbows and foci. Speed: attacks relative to a one-handed sword (1).
    // The rest only some types have; the weapon's Damage number stays on the shared scale (economy, party power), and these say
    // how combat spends it:
    //   DamageFactor: per-hit multiplier so damage per second stays close across melee and bow/crossbow types (section 3.8); 1 for foci, shields and repeating crossbows.
    //   Power: each blow or shot hits for this share of the weapon's damage (a repeating crossbow's bolt is light, a grimoire's spell heavy; 0: it never attacks).
    //   Magazine, Reload: shots before it must reload, and the seconds the reload takes.
    //   Area: radius in metres over which a spell bursts where it lands (0: only what it hits).
    //   FocusBoost, Recovery: an off-hand focus adds FocusBoost of its own power to every spell of the main hand, and mana comes
    //   back Recovery faster (0.35: 35 %).
    public readonly struct WeaponTraits
    {
        public readonly WeaponFamily Family;
        public readonly Handedness Hands;
        public readonly float Reach, Speed, DamageFactor;
        public readonly DamageKind Damage;
        public readonly Stat Stat; // what its power scales with
        public readonly float Power, Reload, Area, FocusBoost, Recovery;
        public readonly int Magazine;

        WeaponTraits(WeaponFamily family, Handedness hands, float reach, float speed, DamageKind damage, Stat stat,
            float power = 1, int magazine = 0, float reload = 0, float area = 0, float focusBoost = 0, float recovery = 0)
        {
            Family = family; Hands = hands; Reach = reach; Speed = speed; Damage = damage; Stat = stat;
            Power = power; Magazine = magazine; Reload = reload; Area = area; FocusBoost = focusBoost; Recovery = recovery;
            DamageFactor = ComputeDamageFactor(family, hands, reach, speed);
        }

        // Per-hit factor from docs/borradores/estadisticas_y_danio.md section 3.8.
        static float ComputeDamageFactor(WeaponFamily family, Handedness hands, float reach, float speed) => family switch
        {
            WeaponFamily.Bow or WeaponFamily.Crossbow => WeaponTuning.DpsRanged / speed,
            WeaponFamily.Sword or WeaponFamily.Katana or WeaponFamily.Rapier or WeaponFamily.Dagger
                or WeaponFamily.Axe or WeaponFamily.Mace or WeaponFamily.Spear or WeaponFamily.Gauntlets =>
                (reach < WeaponTuning.ShortReach ? WeaponTuning.DpsShortReach
                    : hands == Handedness.TwoHanded ? WeaponTuning.DpsTwoHand
                    : WeaponTuning.DpsOneHand) / speed,
            _ => 1f,
        };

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
            new WeaponTraits(WeaponFamily.DarkFocus, Off, 22f, 1f, Magic, Int),       // Skull (retired)
            new WeaponTraits(WeaponFamily.HolySymbol, One, 20f, 1f, Magic, Wis),      // Sceptre
            new WeaponTraits(WeaponFamily.HolySymbol, Off, 20f, 1f, Magic, Wis),      // Reliquary
            new WeaponTraits(WeaponFamily.Shield, Off, 0.7f, 1.2f, Blunt, Dex),       // Buckler
            new WeaponTraits(WeaponFamily.Shield, Off, 0.8f, 1f, Blunt, Str),         // Shield
            new WeaponTraits(WeaponFamily.Shield, Off, 0.8f, 0.7f, Blunt, Con),       // TowerShield
            new WeaponTraits(WeaponFamily.Gauntlets, Two, 0.7f, 1.4f, Blunt, Dex),    // Knuckles
            new WeaponTraits(WeaponFamily.Gauntlets, Two, 0.7f, 1.2f, Blunt, Str),    // Gauntlets
            new WeaponTraits(WeaponFamily.Gauntlets, Two, 0.8f, 1.4f, Slash, Dex),    // Claws
            // Light bolts in a fast stream, shorter range than a crossbow; the lever reloads a magazine.
            new WeaponTraits(WeaponFamily.RepeatingCrossbow, Two, 22f, 1.35f, Pierce, Dex, power: 0.5f, magazine: 8, reload: 2.2f), // RepeatingCrossbow
            // A slow, heavy spell that bursts over a small area.
            new WeaponTraits(WeaponFamily.Grimoire, One, 24f, 0.7f, Magic, Int, power: 1.6f, area: 1.6f),                           // Grimoire
            // Does not attack: it strengthens the main hand's spells and quickens recovery.
            new WeaponTraits(WeaponFamily.Orb, Off, 0f, 1f, Magic, Wis, power: 0f, focusBoost: 0.3f, recovery: 0.35f),               // Orb
        };

        public static WeaponTraits Of(WeaponType type) => ByType[(int)type];
        public static int TypeCount => ByType.Length;
        // Retired types keep their enum slot and ByType entry for saves, but the generator never produces them.
        public static bool IsRetired(WeaponType t) => t == WeaponType.Skull;
    }

    // Which families each base class can wield, covering both of its paths (DISENO.md, "Clases").
    public static class ClassWeapons
    {
        static readonly WeaponFamily[][] ByClass = // same order as AdventurerClass
        {
            // Warrior: melee families and the shield; no magic, bows, crossbows or gauntlets (author, 2026-11-25). The first one is the starter.
            new[] { WeaponFamily.Sword, WeaponFamily.Katana, WeaponFamily.Axe, WeaponFamily.Mace, WeaponFamily.Spear, WeaponFamily.Rapier,
                WeaponFamily.Dagger, WeaponFamily.Shield },
            // Knight. Shield (Templar, Royal Guard) and Oath (Paladin, Dark Knight): sword, mace or spear, with a shield.
            new[] { WeaponFamily.Sword, WeaponFamily.Mace, WeaponFamily.Spear, WeaponFamily.Shield },
            // Brawler. Discipline (Monk, Spirit Fist) and Instinct (Pugilist, Beast Fighter, who favours claws): fists.
            new[] { WeaponFamily.Gauntlets },
            // Thief. Edge (Assassin, Duelist) and Deceit (Poisoner, Infiltrator): daggers, and the duelist's rapier.
            new[] { WeaponFamily.Dagger, WeaponFamily.Rapier },
            // Marksman. Precision (Sniper, Trapper) and Nature (Tamer, Nature Shooter): bows, crossbows and the repeating crossbow.
            new[] { WeaponFamily.Bow, WeaponFamily.Crossbow, WeaponFamily.RepeatingCrossbow },
            // Sorcerer. Lore (Elementalist, Arcanist) and Art (Illusionist, Bard): staff, wand or grimoire, and an orb in the off hand.
            new[] { WeaponFamily.Staff, WeaponFamily.Wand, WeaponFamily.Grimoire, WeaponFamily.Orb },
            // Warlock. Death (Necromancer, Curser) and Pact (Summoner, Possessed): dark focus, staff or grimoire, a ritual dagger, an orb.
            new[] { WeaponFamily.DarkFocus, WeaponFamily.Staff, WeaponFamily.Dagger, WeaponFamily.Grimoire, WeaponFamily.Orb },
            // Healer. Grace (Cleric, Herald) and Judgement (Inquisitor, Martyr): holy symbol (sceptre), mace, staff, orb.
            new[] { WeaponFamily.HolySymbol, WeaponFamily.Mace, WeaponFamily.Staff, WeaponFamily.Orb },
        };

        public static IReadOnlyList<WeaponFamily> Of(AdventurerClass c) => ByClass[(int)c];
        public static bool CanWield(AdventurerClass c, WeaponFamily f) => Array.IndexOf(ByClass[(int)c], f) >= 0;
    }

    public class Weapon
    {
        public WeaponFamily Family;
        public int BlueprintSeed, ValueSeed;
        public Rarity Rarity;
        public int Material; // equals (int)Rarity (0..5: iron, steel, mithril, orichalcum, lunar, adamantite; docs/borradores/estadisticas_y_danio.md section 3.7)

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
        //   RepeatingCrossbow: Length stock; Width stock; HeadSize prod span; Curve prod bend; Tip magazine height; GripLength magazine length;
        //     HeadShape prod kind; PommelShape lever; Detail magazine fittings
        //   Grimoire: Length height; Width width; HeadSize thickness; Tip cover colour (0..1); HeadShape cover emblem; PommelShape corner fittings; Detail ribbons
        //   Orb: HeadSize sphere radius; Length holder height; Width holder thickness; Curve, Tip swirl turns and start; HeadShape holder;
        //     PommelShape core; Detail claws, legs or rings
        public float Length, Width, Curve, Tip, HeadSize, GripLength, PommelSize;
        public int HeadShape, PommelShape, Detail;

        public int Damage;
        public bool Bare; // no weapon at all: the fists of someone with nothing in the hand (Fists); never owned nor saved

        // Punches are the gauntlets' ones, with nothing on the hands.
        public static Weapon Fists() => new Weapon
        {
            Family = WeaponFamily.Gauntlets, Type = WeaponType.Knuckles, Bare = true, Damage = (int)PowerTuning.UnarmedDamage, Length = 0.05f, Width = 0.09f, Tip = 0.01f,
        };

        public readonly List<(int type, int value)> Effects = new List<(int, int)>(); // type: index 0..EffectCount-1
        public int? Passive, Active;  // index 0..PassiveCount-1 / 0..ActiveCount-1; null if none
        public WeaponChronicle History; // kills, temper level, enchantment element, origin (v0.2.1)
        public int EstimatedValue;    // raw power score; the player does not see it
        public int? AppraisedValue;   // what the appraiser said; null if nobody appraised it
        public int Value => WeaponValue.Base(this);

        // True while a Rare or better weapon has not been appraised: its magic still works in combat, but screens hide it.
        public static bool HasHiddenMagic(Weapon w) => w != null && w.Rarity >= Rarity.Rare && w.AppraisedValue == null;
    }

    // Economic value of a weapon in copper: rarity power x drop rarity x clamped quality against the rarity's raw median.
    public static class WeaponValue
    {
        public const int BaseCopper = 80;
        public const double QualityMin = 0.5, QualityMax = 2;
        public static readonly double[] Power = { 1, 5, 15, 40, 100, 200 };
        public static readonly double[] DropRarity = { 1, 1.5, 2.6, 7.5, 125, 225 }; // Legendary 125 (author): about 100 gold, not 20
        // Expected EstimatedValue at the middle of each metal's damage range.
        public static readonly double[] RawMedian = { 50, 440, 1860, 5600, 12400, 20800 };

        public static double RarityMedian(Rarity rarity)
        {
            int r = Math.Clamp((int)rarity, 0, Power.Length - 1);
            return BaseCopper * Power[r] * DropRarity[r];
        }

        public static int Base(Weapon w)
        {
            if (w == null) return 0;
            int r = Math.Clamp((int)w.Rarity, 0, Power.Length - 1);
            double quality = Math.Clamp(w.EstimatedValue / RawMedian[r], QualityMin, QualityMax);
            double historyMult = WeaponHistoryRules.AppraisalValueMultiplier(w);
            return Math.Max(1, (int)Math.Round(RarityMedian(w.Rarity) * quality * historyMult, MidpointRounding.AwayFromZero));
        }
    }

    // A weapon comes from its family and two seeds: the blueprint seed fixes rarity (which is also its metal: iron, steel,
    // mithril, orichalcum, lunar, adamantite), shape and which effects it has; the value seed fixes how much each number is
    // worth (docs/borradores/estadisticas_y_danio.md section 3.7). Found loot: both equal.
    // Forging from a blueprint: same family and blueprint seed, a different value seed.
    // Every family shares the rarity roll, metal, effects, skills, name, damage range and value; only the shape rolls are its own.
    public static class WeaponGenerator
    {
        public const int EffectCount = 8, PassiveCount = 4, ActiveCount = 4;
        // Fixed combat damage range per metal/rarity (iron, steel, mithril, orichalcum, lunar, adamantite; section 3.7).
        public static readonly int[] DamageMin = { 6, 12, 19, 28, 38, 49 };
        public static readonly int[] DamageMax = { 14, 23, 32, 42, 51, 60 };
        static readonly string[] SyllablesA = { "Val", "Kar", "Eld", "Mor", "Syl", "Dra", "Ast", "Fen" };
        static readonly string[] SyllablesB = { "dris", "gath", "ion", "wen", "thar", "mir", "ael", "zor" };

        public const int RarityRollScale = 1000;

        // Per rarity: cumulative cap out of 1000, chance of passive and of active. Number of effects = rarity.
        static readonly int[] RarityCap = { 600, 850, 950, 990, 999, 1000 };
        static readonly double[] PassiveChance = { 0, 0, 0.3, 0.6, 1, 1 };
        static readonly double[] ActiveChance = { 0, 0, 0, 0.3, 0.7, 1 };

        // Per-rank rarity chances out of RarityRollScale (Common, Uncommon, Rare, Epic, Legendary, Mythic).
        public static readonly int[] RankFRarityChances = { 750, 220, 30, 0, 0, 0 };
        public static readonly int[] RankERarityChances = { 680, 250, 60, 10, 0, 0 };
        public static readonly int[] RankDRarityChances = { 550, 300, 119, 30, 1, 0 };
        public static readonly int[] RankCRarityChances = { 500, 300, 150, 45, 5, 0 };
        public static readonly int[] HighRankRarityChances = { 450, 300, 170, 60, 18, 2 };

        public static IReadOnlyList<int> RarityChancesFor(Rank missionRank) => missionRank switch
        {
            Rank.F => RankFRarityChances,
            Rank.E => RankERarityChances,
            Rank.D => RankDRarityChances,
            Rank.C => RankCRarityChances,
            _ => HighRankRarityChances,
        };

        // Rolls a weapon rarity from the mission rank's cumulative table out of RarityRollScale (capped to AlphaMaxRarity).
        public static Rarity RollRarity(Rank missionRank, Random rng)
        {
            var chances = RarityChancesFor(missionRank);
            int roll = rng.Next(RarityRollScale);
            int cumulative = 0;
            for (int i = 0; i < chances.Count; i++)
            {
                cumulative += chances[i];
                if (roll < cumulative) return ArmouryTuning.ClampAlphaRarity((Rarity)i);
            }
            return Rarity.Common;
        }

        // Rolls the family's shape and type; its returned size no longer affects Damage (kept so shape RNG stays identical).
        delegate double Shaper(Weapon w, Random shape);
        static readonly Shaper[] Shapers =
        {
            SwordShape, KatanaShape, RapierShape, DaggerShape, AxeShape, MaceShape, SpearShape, BowShape, CrossbowShape,
            StaffShape, WandShape, DarkFocusShape, HolySymbolShape, ShieldShape, GauntletsShape, RepeatingCrossbowShape, GrimoireShape, OrbShape,
        };

        public static Weapon Generate(WeaponFamily family, int blueprintSeed, int? valueSeed = null, Rarity? forcedRarity = null)
        {
            var shape = new Random(blueprintSeed);
            var values = new Random(valueSeed ?? blueprintSeed);
            var w = new Weapon { Family = family, BlueprintSeed = blueprintSeed, ValueSeed = valueSeed ?? blueprintSeed };

            int roll = shape.Next(1000);
            w.Rarity = forcedRarity ?? (Rarity)Array.FindIndex(RarityCap, cap => roll < cap);
            int r = (int)w.Rarity;
            shape.Next(-1, 2); // still consumed so shape, effects, passive, active and name of existing weapons do not shift
            w.Material = r;    // material equals rarity (iron..adamantite; docs/borradores/estadisticas_y_danio.md section 3.7)

            Shapers[(int)family](w, shape); // returned size no longer affects Damage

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

            double u = (values.NextDouble() + values.NextDouble()) / 2;
            w.Damage = (int)Math.Round(DamageMin[r] + u * (DamageMax[r] - DamageMin[r]));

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
            w.Type = WeaponType.Totem;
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

        static double RepeatingCrossbowShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 0.55f + 0.25f * size;
            w.Width = Between(shape, 0.034f, 0.044f);
            w.HeadSize = Between(shape, 0.38f, 0.56f);   // prod span
            w.Curve = Between(shape, 0.05f, 0.11f);
            w.Tip = Between(shape, 0.09f, 0.15f);        // magazine height over the rail
            w.GripLength = Between(shape, 0.24f, 0.34f); // magazine length
            w.HeadShape = shape.Next(2);   // straight or recurved prod
            w.PommelShape = shape.Next(2); // lever: straight, or bent with a hand grip
            w.Detail = shape.Next(3);      // magazine: plain, iron bands, iron-shod with rivets
            w.Type = WeaponType.RepeatingCrossbow;
            return SizeFactor(size);
        }

        static double GrimoireShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.Length = 0.22f + 0.12f * size;                  // height of the book
            w.Width = w.Length * Between(shape, 0.68f, 0.8f);
            w.HeadSize = Between(shape, 0.045f, 0.075f) * (0.85f + 0.4f * size); // thickness
            w.Tip = (float)shape.NextDouble();                // cover leather colour
            w.HeadShape = shape.Next(3);   // cover emblem: a gem in a ring, an eye, a star
            w.PommelShape = shape.Next(3); // corner fittings: plates, round bosses, angle bars
            w.Detail = 1 + shape.Next(3);  // bookmark ribbons
            w.Type = WeaponType.Grimoire;
            return SizeFactor(size);
        }

        static double OrbShape(Weapon w, Random shape)
        {
            float size = (float)shape.NextDouble();
            w.HeadSize = 0.045f + 0.03f * size;       // sphere radius
            w.Length = Between(shape, 0.05f, 0.09f);  // holder under it
            w.Width = Between(shape, 0.006f, 0.01f);
            w.Curve = Between(shape, 0.6f, 1.5f);     // turns of the swirl in its core
            w.Tip = (float)shape.NextDouble();
            w.HeadShape = shape.Next(3);   // holder: a claw, a little stand, rings round it
            w.PommelShape = shape.Next(2); // core: a glowing heart, or a swirl
            w.Detail = 3 + shape.Next(3);  // claws, stand legs or rings
            w.Type = WeaponType.Orb;
            return SizeFactor(size);
        }
    }
}
