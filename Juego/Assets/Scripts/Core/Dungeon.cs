using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AdventurersGuild.Core
{
    public enum DungeonRoomKind { Entrance, Combat, Safe, Chest, Boss, Core }

    public enum DirectorMood { Kind, Fair, Harsh, Ruthless }

    public enum TensionShape { Rising, Ambush, Waves, Relentless, FalseCalm }

    // Summary of the party entering a dungeon, read by DungeonDirector before laying out rooms.
    public sealed class PartyProfile
    {
        public int Count;          // fighters including the Boss player
        public double AverageLevel;
        public int Melee;
        public int Ranged;
        public int Casters;
        public double Preparedness; // 0..1 from companions' level in tier and gear

        public int RangeFighters => Ranged + Casters; // casters also count as attacking from range

        public static PartyProfile Of(IReadOnlyList<Adventurer> companions)
        {
            int melee = 0, ranged = 0, casters = 0, count = 0;
            double levelSum = 0, preparednessSum = 0;
            if (companions != null)
            {
                for (int i = 0; i < companions.Count; i++)
                {
                    var a = companions[i];
                    if (a == null) continue;
                    count++;
                    levelSum += a.Level;

                    int tierSpan = Math.Max(1, Adventurer.TierSize(a.Rank) - 1);
                    double levelShare = Math.Clamp((a.LevelInTier - 1.0) / tierSpan, 0.0, 1.0);
                    double gearShare = Math.Min(1.0, Math.Max(0, a.Gear) / (double)DungeonTuning.PreparedGear);
                    preparednessSum += DungeonTuning.PreparednessLevelWeight * levelShare
                        + DungeonTuning.PreparednessGearWeight * gearShare;

                    switch (a.Class)
                    {
                        case AdventurerClass.Marksman:
                            ranged++;
                            break;
                        case AdventurerClass.Sorcerer:
                        case AdventurerClass.Warlock:
                        case AdventurerClass.Healer:
                            casters++;
                            break;
                        default:
                            // Warrior (and other front-line classes: Knight, Brawler, Thief)
                            melee++;
                            break;
                    }
                }
            }
            return new PartyProfile
            {
                // The Boss player is counted in Count (companions + 1) but not in Melee, Ranged, or Casters,
                // because the Boss has no class yet.
                Count = count + 1,
                AverageLevel = count > 0 ? levelSum / count : 1,
                Melee = melee,
                Ranged = ranged,
                Casters = casters,
                // shortcut: preparedness reads only the companions' level and gear; add the Boss's pack when it exists (the Boss player has no inventory yet).
                Preparedness = count > 0 ? preparednessSum / count : DungeonTuning.EmptyPartyPreparedness,
            };
        }
    }

    public sealed class DungeonRoom
    {
        public DungeonRoomKind Kind;
        public int Index;
        public double Tension; // typically 0..1; FalseCalm spikes to 1.1
        public int Budget;     // threat points
        public readonly List<EnemySpec> Enemies = new List<EnemySpec>();
        public float HalfSize; // metres, half the side of the square room
        public ChestLoot Loot; // only for Chest
        public bool Rest;      // Safe rooms restore the party
        public bool Secret;    // hidden off-route room stored in DungeonPlan.Secrets
    }

    public sealed class DungeonPlan
    {
        // Shown on screen and in logs (Core has no DisplayText).
        static readonly string[] MoodLabels = { "benévolo", "justo", "duro", "despiadado" };
        static readonly string[] ShapeLabels = { "creciente", "emboscada", "oleadas", "sin respiro", "calma engañosa" };
        static readonly string[] RoomLabels = { "entrada", "combate", "lugar seguro", "cofre", "jefe", "núcleo" };
        static readonly string[] RarityLabels = { "común", "poco común", "raro", "épico", "legendario", "mítico" };

        public int Seed;
        public Rank Rank;
        public double Difficulty;
        public DirectorMood Mood;
        public TensionShape Shape;
        public double Preparedness;
        public double RewardFactor;
        public readonly List<DungeonModifier> Modifiers = new List<DungeonModifier>();
        public readonly List<DungeonRoom> Rooms = new List<DungeonRoom>();
        public readonly List<DungeonRoom> Secrets = new List<DungeonRoom>();

        public int CombatRooms
        {
            get
            {
                int count = 0;
                foreach (var r in Rooms)
                    if (r.Kind == DungeonRoomKind.Combat) count++;
                return count;
            }
        }

        public int TotalEnemies
        {
            get
            {
                int count = 0;
                foreach (var r in Rooms) count += r.Enemies.Count;
                return count;
            }
        }

        // Readable Spanish summary for logs and inspection by the author.
        public string Describe()
        {
            var sb = new StringBuilder();
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "Rango {0} | dificultad {1:0.00} | humor: {2} | forma: {3} | salas: {4} ({5} combate) | semilla {6}",
                Rank, Difficulty, MoodLabels[(int)Mood], ShapeLabels[(int)Shape], Rooms.Count, CombatRooms, Seed);

            for (int i = 0; i < Rooms.Count; i++)
            {
                var r = Rooms[i];
                sb.Append('\n');
                sb.AppendFormat(CultureInfo.InvariantCulture,
                    "  {0}. {1} (tensión {2:0.00})",
                    r.Index, RoomLabels[(int)r.Kind], r.Tension);

                if ((r.Kind == DungeonRoomKind.Combat || r.Kind == DungeonRoomKind.Boss) && r.Enemies.Count > 0)
                    sb.Append(": ").Append(FormatEnemies(r.Enemies));
                else if (r.Kind == DungeonRoomKind.Chest && r.Loot != null)
                    sb.Append(": ").Append(RarityLabels[(int)r.Loot.Rarity]).Append(" — ").Append(FormatLoot(r.Loot));
            }
            if (Secrets.Count > 0)
            {
                sb.Append("\nSecretos:");
                for (int i = 0; i < Secrets.Count; i++)
                {
                    var s = Secrets[i];
                    sb.Append('\n');
                    sb.AppendFormat(CultureInfo.InvariantCulture, "  {0}. cofre secreto", i + 1);
                    if (s.Loot != null)
                        sb.Append(": ").Append(RarityLabels[(int)s.Loot.Rarity]).Append(" — ").Append(FormatLoot(s.Loot));
                    if (s.Enemies.Count > 0)
                        sb.Append(" | guardián: ").Append(FormatEnemies(s.Enemies));
                }
            }
            return sb.ToString();
        }

        static string FormatEnemies(List<EnemySpec> enemies)
        {
            var groups = new List<(string singular, string plural, int count)>();
            var indexBySingular = new Dictionary<string, int>();
            for (int i = 0; i < enemies.Count; i++)
            {
                var (singular, plural) = EnemyLabels(enemies[i]);
                if (indexBySingular.TryGetValue(singular, out int idx))
                {
                    var g = groups[idx];
                    groups[idx] = (g.singular, g.plural, g.count + 1);
                }
                else
                {
                    indexBySingular[singular] = groups.Count;
                    groups.Add((singular, plural, 1));
                }
            }
            var parts = new string[groups.Count];
            for (int i = 0; i < groups.Count; i++)
            {
                var g = groups[i];
                parts[i] = $"{g.count} {(g.count == 1 ? g.singular : g.plural)}";
            }
            return string.Join(", ", parts);
        }

        static (string singular, string plural) EnemyLabels(EnemySpec e)
        {
            var (singular, plural) = e.Species switch
            {
                Species.Slime => ("slime", "slimes"),
                Species.Wolf => ("lobo", "lobos"),
                Species.HobgoblinChief => ("jefe hobgoblin", "jefes hobgoblin"),
                Species.Goblin => e.Weapon switch
                {
                    GoblinWeapon.Bow => ("arquero goblin", "arqueros goblin"),
                    GoblinWeapon.Focus => ("chamán", "chamanes"),
                    _ => ("goblin", "goblins"),
                },
                Species.Deer => ("ciervo", "ciervos"),
                Species.Boar => ("jabalí", "jabalíes"),
                Species.Rabbit => ("conejo", "conejos"),
                Species.WildSheep => ("oveja montés", "ovejas monteses"),
                Species.Bear => ("oso", "osos"),
                Species.Skeleton => ("esqueleto", "esqueletos"),
                Species.Zombie => ("zombi", "zombis"),
                Species.Specter => ("espectro", "espectros"),
                _ => ("enemigo", "enemigos"),
            };
            if (e.Species == Species.Wolf && e.Elite != EliteKind.None) // a dire wolf
                return e.Elite == EliteKind.Armoured ? ("lobo terrible acorazado", "lobos terribles acorazados") : ("lobo terrible veloz", "lobos terribles veloces");
            if (e.Elite == EliteKind.Armoured) return (singular + " acorazado de élite", plural + " acorazados de élite");
            if (e.Elite == EliteKind.Swift) return (singular + " veloz de élite", plural + " veloces de élite");
            return (singular, plural);
        }

        static string FormatLoot(ChestLoot loot)
        {
            var parts = new List<string>();
            if (loot.Weapon != null)
                parts.Add($"arma {RarityLabels[(int)loot.Weapon.Rarity]} ({loot.Weapon.Type})");
            if (loot.Armour != null)
                parts.Add($"armadura {RarityLabels[(int)loot.Armour.Rarity]} ({loot.Armour.Weight}, {loot.Armour.Slot})");
            for (int i = 0; i < loot.Resources.Count; i++)
            {
                var (id, units) = loot.Resources[i];
                parts.Add($"{units} {id}");
            }
            if (loot.Copper > 0)
                parts.Add(Currency.Format(loot.Copper));
            return string.Join(", ", parts);
        }
    }

    // Balance constants for the rule-based dungeon director (docs/borradores/mazmorras_y_misiones.md §10).
    public static class DungeonTuning
    {
        // Party preparedness
        public const int PreparedGear = 4;
        public const double EmptyPartyPreparedness = 0.5;
        public const double PreparednessLevelWeight = 0.5;
        public const double PreparednessGearWeight = 0.5;

        // Director mood weights by rank (Kind, Fair, Harsh, Ruthless) and preparedness scaling
        public const double PreparedMoodBonus = 1.0;
        public const double PreparedKindPenalty = 0.5;
        public static readonly double[,] MoodWeightsByRank =
        {
            { 30, 50, 17,  3 }, // F
            { 25, 45, 23,  7 }, // E
            { 20, 40, 28, 12 }, // D
            { 15, 37, 31, 17 }, // C
            { 12, 33, 33, 22 }, // B
            { 10, 30, 33, 27 }, // A
            {  8, 27, 33, 32 }, // S
        };

        // Tension shape weights by mood (Rising, Ambush, Waves, Relentless, FalseCalm)
        public const int ShapeCount = 5;
        public static readonly double[,] ShapeWeightsByMood =
        {
            { 60,  5, 30,  0,  5 }, // Kind
            { 40, 15, 30,  5, 10 }, // Fair
            { 20, 25, 25, 15, 15 }, // Harsh
            { 10, 25, 15, 35, 15 }, // Ruthless
        };

        // Depth, spine layout, and mood adjustments
        public const int CombatRoomsBase = 4;             // base combat rooms before difficulty and rank scaling
        public const int MinCombatRooms = 3;              // minimum combat rooms per dungeon
        public const int MaxCombatRooms = 8;              // maximum combat rooms per dungeon
        public const int SecondSafeFromCombatRooms = 5;   // Fair mood threshold to add a mid-dungeon Safe room
        public const double RuthlessNoSafeChance = 0.5;   // chance Ruthless removes the Safe room before Boss
        public static readonly double[] BudgetMultiplierByMood = { 0.85, 1.0, 1.15, 1.35 };   // Kind..Ruthless
        public static readonly double[] ReinforcementChanceByMood = { 0.0, 0.0, 0.3, 0.6 }; // Kind..Ruthless
        public static readonly double[] RewardFactorByMood = { 0.7, 1.0, 1.5, 2.2 };        // Kind..Ruthless
        public const double ChestChance = 0.15;           // base chance a combat room after the first is followed by a Chest
        public static readonly int[] MaxChestsByMood = { 1, 2, 3, 4 };                      // Kind..Ruthless

        // Tension curves
        public const double WarmupTension = 0.5;          // start of Rising curve
        public const double PeakTension = 1.0;            // end of Rising curve and Boss room tension
        public const double AmbushFirstTension = 1.0;
        public const double AmbushSecondTension = 0.5;
        public const double AmbushEndTension = 0.85;
        public const double WavesHighTension = 0.9;
        public const double WavesLowTension = 0.55;
        public const double WavesLastTension = 1.0;
        public const double RelentlessTension = 0.9;
        public const double RelentlessLastTension = 1.0;
        public const double FalseCalmBaseTension = 0.45;
        public const double FalseCalmSpikeTension = 1.1;
        public const double FalseCalmLastTension = 0.6;
        public const double LowTensionThreshold = 0.6;    // slimes only below this tension; shamans never below it

        // Threat budget and enemy buying (costs reuse EnemySpec.Xp / EnemyCatalog.XpBonus)
        public const int ReferenceParty = 3;              // party size (companions + Boss) at which BaseBudget applies unscaled
        public static readonly int[] BaseBudget = { 60, 150, 350, 800, 1800, 4000, 9000 }; // Rank order (F..S)
        public const int MinEnemies = 2;                  // minimum enemies bought in each combat room
        public const int MaxEnemies = 8;                  // maximum enemies bought in each combat room
        public const int MaxBuyAttempts = 12;             // weighted candidate draws before falling back to cheapest fit

        // Goblin camp weights and party adaptation
        public const double SlimeWeight = 1.0;            // rooms below LowTensionThreshold only
        public const double GoblinWeight = 2.5;           // base pack weight for goblins
        public const double WolfWeight = 1.0;             // base pack weight for wolves
        public const double ShamanWeight = 0.6;           // apprentice shaman weight when eligible
        public const double ArcherShareNoRanged = 0.15;   // max bow goblin share per room when party has no Ranged/Casters
        public const double RusherWeightVsRanged = 2.0;   // multiplier on wolves and dagger goblins when party has 2+ Ranged/Casters
        public const double ShamanFromDifficulty = 1.1;   // minimum difficulty for shamans at rank F
        public const int MaxShamansPerRoom = 1;           // at most one apprentice shaman per room
        public const int ManyRangedThreshold = 2;         // Ranged + Casters count that increases rushers
        public const int GoblinWeaponChoices = 4;         // Club, Spear, Daggers, Bow in EnemyGenerator

        // Modifier probabilities passed to EnemyGenerator.Generate, interpolated by difficulty
        public const double ModifierChanceAt08 = 0.2;
        public const double ModifierChanceAt10 = 0.3;
        public const double ModifierChanceAt13 = 0.5;

        // Boss room and Pericia scaling
        public const double BossEscortShare = 0.5;        // share of a peak combat room budget spent on boss escort
        public const int BossPericiaBase = 60;            // boss Pericia at rank F, difficulty 1.0
        public const int BossPericiaPerRank = 5;          // Pericia added per rank above F
        public const int BossPericiaPerDifficulty = 20;   // Pericia added per +1.0 difficulty over 1.0
        public const int MinPericia = 1, MaxPericia = 100;

        // Room half-sizes (metres)
        public const float RoomHalfBase = 7f;
        public const float RoomHalfPerEnemy = 0.6f;
        public const float RoomHalfMin = 7f, RoomHalfMax = 12f;
        public const float BossRoomHalfSize = 12f;
        public const float UtilityRoomHalfSize = 6f;      // Entrance, Safe, Chest, and Core

        // Chest rarity chances by rank in percent (Common..Mythic) and mood rerolls
        public const int ChestRarityCount = 6;
        public static readonly double[,] ChestRarityPercent =
        {
            { 90,  9,  0.9,  0.09, 0.009, 0.001 }, // F
            { 82, 15,  2.5,  0.45, 0.045, 0.005 }, // E
            { 72, 21,  5.5,  1.30, 0.180, 0.020 }, // D
            { 60, 27,  9.5,  3.00, 0.450, 0.050 }, // C
            { 48, 30, 15.0,  5.60, 1.200, 0.200 }, // B
            { 36, 31, 20.0,  9.00, 3.000, 1.000 }, // A
            { 25, 30, 24.0, 13.00, 6.000, 2.000 }, // S
        };
        public static readonly int[] ChestRarityRollsByMood = { 1, 1, 2, 3 }; // Kind, Fair, Harsh, Ruthless

        // Chest contents table weights and copper scaling
        public const double ChestCopperWeight = 60.0;
        public const double ChestResourceWeight = 37.0;
        public const double ChestWeaponWeight = 3.0;
        public const double ChestRarityWeightDivisor = 3.0; // weight divided by 3 per rarity step below the chest's rarity
        public static readonly double[] ChestCopperWeightByRarity = { 60, 45, 30, 20, 10, 0 };   // Common..Mythic
        public static readonly double[] ChestWeaponWeightByRarity = { 3, 10, 25, 45, 70, 100 }; // Common..Mythic
        // Armour is a rare find (author 2026-12-07: «muy poca chance»): about 1 chest in 100 at Common, a few in 100 higher up;
        // a Mythic chest stays a Mythic weapon.
        public static readonly double[] ChestArmourWeightByRarity = { 1, 2, 3, 4, 5, 0 };         // Common..Mythic
        public static readonly int[] ChestCopperBase = { 15, 38, 95, 240, 600, 1500, 3750 };    // Rank order (F..S)
        public static readonly int[] ChestCopperByRarity = { 1, 2, 4, 8, 16, 32 };              // Common..Mythic
        public const double ChestCopperMinFactor = 0.5, ChestCopperSpread = 1.0;                // multiplier 0.5..1.5
        public const int ChestResourceCopperDivisor = 3;  // resource and weapon chests carry a third of the rolled copper
        public const int ChestResourceMinUnits = 1, ChestResourceMaxUnits = 3;

        // Elites (placed sparingly in combat rooms above LowTensionThreshold, paid from the room's budget)
        public static readonly double[] EliteChanceByMood = { 0.0, 0.04, 0.10, 0.18 }; // Kind..Ruthless
        public const double EliteChancePerRank = 0.02;
        public const int MaxElitesPerDungeon = 2;
        public const int EliteDropUnits = 2;

        // Secret rooms (stored in DungeonPlan.Secrets, never in Rooms)
        public const double SecretChance = 0.20;           // multiplied by plan RewardFactor, capped at SecretChanceCap
        public const double SecretChanceCap = 0.6;
        public const int SecondSecretMinCombatRooms = 7;
        public const double SecondSecretChance = 0.10;
        public const double SecretChestShare = 0.55;       // unguarded rich chest vs chest + elite guardian
        public const int SecretRarityRolls = 3;
        public const int GuardedSecretExtraRarityRolls = 1;

        // Per-species enemy drops (chances multiplied by plan RewardFactor, capped at 1)
        public const int ChiefDropMinUnits = 2, ChiefDropMaxUnits = 4;
        public static readonly DropRule SlimeDrop = new DropRule("gel_slime", 0.30);
        public static readonly DropRule GoblinDrop = new DropRule("oreja_goblin", 0.25);
        public static readonly DropRule WolfDrop = new DropRule("piel_lobo", 0.40);
        public static readonly DropRule ShamanDrop = new DropRule("chispa_fatua", 0.60);
        public static readonly DropRule ChiefDrop = new DropRule("insignia_clan", 1.0, ChiefDropMinUnits, ChiefDropMaxUnits);
    }

    // Rule-based dungeon director: lays out rooms, mood, tension curve, enemies, boss Pericia, and chest loot from a seed.
    public static class DungeonDirector
    {
        enum CandidateKind { Slime, Goblin, GoblinDaggers, Wolf, Shaman }

        static readonly GoblinWeapon[] MeleeGoblinWeapons = { GoblinWeapon.Club, GoblinWeapon.Spear, GoblinWeapon.Daggers };
        static readonly int PlainSlimeCost = new EnemySpec { Species = Species.Slime }.Xp;
        static readonly int PlainGoblinCost = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club }.Xp;

        public static DungeonPlan Plan(Mission m, PartyProfile party, int seed, NarrativeData story = null)
        {
            if (m == null) throw new ArgumentNullException(nameof(m));
            if (party == null) throw new ArgumentNullException(nameof(party));

            var rng = new Random(seed);
            var mood = RollMood(m.Rank, party.Preparedness, rng);
            var shape = RollShape(mood, rng);
            bool wavesStartHigh = shape == TensionShape.Waves && rng.Next(2) == 0;

            int baseCombatCount = Math.Clamp(
                (int)Math.Round(DungeonTuning.CombatRoomsBase * m.Difficulty, MidpointRounding.AwayFromZero) + (int)m.Rank / 2,
                DungeonTuning.MinCombatRooms, DungeonTuning.MaxCombatRooms);

            var tensions = new List<double>(baseCombatCount + 1);
            for (int i = 0; i < baseCombatCount; i++)
                tensions.Add(RoomTension(shape, i, baseCombatCount, wavesStartHigh));

            double reinforceChance = DungeonTuning.ReinforcementChanceByMood[(int)mood];
            if (reinforceChance > 0 && rng.NextDouble() < reinforceChance && tensions.Count < DungeonTuning.MaxCombatRooms)
            {
                int insertAt = rng.Next(1, tensions.Count + 1);
                tensions.Insert(insertAt, tensions[insertAt - 1]);
            }

            int midSafeAfter = mood switch
            {
                DirectorMood.Kind => (tensions.Count - 1) / 2,
                DirectorMood.Fair => tensions.Count >= DungeonTuning.SecondSafeFromCombatRooms ? (tensions.Count - 1) / 2 : -1,
                _ => -1,
            };
            bool safeBeforeBoss = mood != DirectorMood.Ruthless || rng.NextDouble() >= DungeonTuning.RuthlessNoSafeChance;

            double budgetMultiplier = DungeonTuning.BudgetMultiplierByMood[(int)mood];
            double rewardFactor = DungeonTuning.RewardFactorByMood[(int)mood];
            double chestChance = DungeonTuning.ChestChance * rewardFactor;
            int maxChests = DungeonTuning.MaxChestsByMood[(int)mood];

            var plan = new DungeonPlan
            {
                Seed = seed,
                Rank = m.Rank,
                Difficulty = m.Difficulty,
                Mood = mood,
                Shape = shape,
                Preparedness = party.Preparedness,
                RewardFactor = rewardFactor,
            };
            plan.Modifiers.AddRange(DungeonModifierRules.Roll(seed, m.Rank, m.BloodMoon));
            int fortune = DungeonModifierRules.ChestRarityRolls(plan.Modifiers);

            plan.Rooms.Add(UtilityRoom(DungeonRoomKind.Entrance));

            double eliteChance = EliteChance(mood, m.Rank, m.BloodMoon);
            int elitesPlaced = 0;
            int chests = 0;
            for (int c = 0; c < tensions.Count; c++)
            {
                double tension = tensions[c];
                int budget = CombatBudget(m.Rank, m.Difficulty, tension, budgetMultiplier, party.Count);

                var combat = new DungeonRoom { Kind = DungeonRoomKind.Combat, Tension = tension, Budget = budget };
                bool tryElite = eliteChance > 0 && tension >= DungeonTuning.LowTensionThreshold
                    && elitesPlaced < DungeonTuning.MaxElitesPerDungeon && rng.NextDouble() < eliteChance;
                if (tryElite)
                {
                    var elite = RollRoomElite(party, rng);
                    if (elite.Xp <= budget)
                    {
                        combat.Enemies.Add(elite);
                        elitesPlaced++;
                        FillGoblinCampRoom(combat, budget - elite.Xp, Math.Max(0, DungeonTuning.MinEnemies - 1),
                            DungeonTuning.MaxEnemies - 1, m.Rank, m.Difficulty, party, rng);
                    }
                    else
                    {
                        FillGoblinCampRoom(combat, budget, DungeonTuning.MinEnemies, DungeonTuning.MaxEnemies, m.Rank, m.Difficulty, party, rng);
                    }
                }
                else
                {
                    FillGoblinCampRoom(combat, budget, DungeonTuning.MinEnemies, DungeonTuning.MaxEnemies, m.Rank, m.Difficulty, party, rng);
                }
                combat.HalfSize = Math.Clamp(DungeonTuning.RoomHalfBase + DungeonTuning.RoomHalfPerEnemy * combat.Enemies.Count,
                    DungeonTuning.RoomHalfMin, DungeonTuning.RoomHalfMax);
                plan.Rooms.Add(combat);

                if (c > 0 && chests < maxChests && rng.NextDouble() < chestChance)
                {
                    chests++;
                    var chest = UtilityRoom(DungeonRoomKind.Chest);
                    chest.Loot = DungeonLoot.RollChest(m.Rank, mood, rng, story, fortune);
                    plan.Rooms.Add(chest);
                }

                if (c == midSafeAfter)
                    plan.Rooms.Add(UtilityRoom(DungeonRoomKind.Safe, rest: true));
            }

            if (safeBeforeBoss)
                plan.Rooms.Add(UtilityRoom(DungeonRoomKind.Safe, rest: true));

            int peakBudget = CombatBudget(m.Rank, m.Difficulty, DungeonTuning.PeakTension, budgetMultiplier, party.Count);
            int escortBudget = (int)Math.Round(peakBudget * DungeonTuning.BossEscortShare, MidpointRounding.AwayFromZero);
            var bossRoom = new DungeonRoom
            {
                Kind = DungeonRoomKind.Boss,
                Tension = DungeonTuning.PeakTension,
                Budget = escortBudget,
                HalfSize = DungeonTuning.BossRoomHalfSize,
            };
            var chief = EnemyGenerator.Chief(rng.Next());
            chief.Pericia = BossPericia(m.Rank, m.Difficulty);
            bossRoom.Enemies.Add(chief);
            FillGoblinCampRoom(bossRoom, escortBudget, 0, DungeonTuning.MaxEnemies - 1, m.Rank, m.Difficulty, party, rng);
            plan.Rooms.Add(bossRoom);

            plan.Rooms.Add(UtilityRoom(DungeonRoomKind.Core));

            for (int i = 0; i < plan.Rooms.Count; i++)
                plan.Rooms[i].Index = i;

            double secretChance = Math.Min(DungeonTuning.SecretChanceCap, DungeonTuning.SecretChance * rewardFactor);
            if (rng.NextDouble() < secretChance)
            {
                plan.Secrets.Add(BuildSecretRoom(0, m.Rank, mood, rng, story, fortune));
                if (plan.CombatRooms >= DungeonTuning.SecondSecretMinCombatRooms && rng.NextDouble() < DungeonTuning.SecondSecretChance)
                    plan.Secrets.Add(BuildSecretRoom(1, m.Rank, mood, rng, story, fortune));
            }

            return plan;
        }

        public static double EliteChance(DirectorMood mood, Rank rank, bool bloodMoon) =>
            (DungeonTuning.EliteChanceByMood[(int)mood] + DungeonTuning.EliteChancePerRank * (int)rank) * (bloodMoon ? CalendarRules.BloodMoonEliteFactor : 1);

        // So many enemies as a room of this tension would hold them, for a fight outside the dungeon (a siege's wave).
        public static List<EnemySpec> RollGroup(Rank rank, double difficulty, double tension, int count, double eliteChance, Random rng)
        {
            var party = new PartyProfile { Count = 1, Ranged = 1 }; // neither all melee nor many archers: the plain odds
            var room = new DungeonRoom { Kind = DungeonRoomKind.Combat, Tension = tension };
            if (count > 0 && tension >= DungeonTuning.LowTensionThreshold && rng.NextDouble() < eliteChance)
                room.Enemies.Add(RollRoomElite(party, rng));
            int plain = count - room.Enemies.Count;
            FillGoblinCampRoom(room, int.MaxValue, plain, plain, rank, difficulty, party, rng);
            return room.Enemies;
        }

        public static DirectorMood RollMood(Rank rank, double preparedness, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            double p = Math.Clamp(preparedness, 0.0, 1.0);
            int r = (int)rank;
            double[] weights =
            {
                DungeonTuning.MoodWeightsByRank[r, 0] * (1.0 - DungeonTuning.PreparedKindPenalty * p),
                DungeonTuning.MoodWeightsByRank[r, 1],
                DungeonTuning.MoodWeightsByRank[r, 2] * (1.0 + DungeonTuning.PreparedMoodBonus * p),
                DungeonTuning.MoodWeightsByRank[r, 3] * (1.0 + DungeonTuning.PreparedMoodBonus * p),
            };
            return (DirectorMood)PickWeightedIndex(weights, rng);
        }

        public static TensionShape RollShape(DirectorMood mood, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            int m = (int)mood;
            var weights = new double[DungeonTuning.ShapeCount];
            for (int i = 0; i < DungeonTuning.ShapeCount; i++)
                weights[i] = DungeonTuning.ShapeWeightsByMood[m, i];
            return (TensionShape)PickWeightedIndex(weights, rng);
        }

        public static double RoomTension(TensionShape shape, int index, int count, bool wavesStartHigh = true)
        {
            switch (shape)
            {
                case TensionShape.Rising:
                    if (count <= 1) return DungeonTuning.PeakTension;
                    return DungeonTuning.WarmupTension
                        + (DungeonTuning.PeakTension - DungeonTuning.WarmupTension) * index / (count - 1);
                case TensionShape.Ambush:
                    if (index == 0) return DungeonTuning.AmbushFirstTension;
                    if (index == 1 || count <= 2) return DungeonTuning.AmbushSecondTension;
                    return DungeonTuning.AmbushSecondTension
                        + (DungeonTuning.AmbushEndTension - DungeonTuning.AmbushSecondTension) * (index - 1) / (count - 2);
                case TensionShape.Waves:
                    if (index == count - 1) return DungeonTuning.WavesLastTension;
                    return ((index % 2 == 0) == wavesStartHigh)
                        ? DungeonTuning.WavesHighTension
                        : DungeonTuning.WavesLowTension;
                case TensionShape.Relentless:
                    return index == count - 1 ? DungeonTuning.RelentlessLastTension : DungeonTuning.RelentlessTension;
                case TensionShape.FalseCalm:
                    if (index == count - 1) return DungeonTuning.FalseCalmLastTension;
                    if (index == count - 2) return DungeonTuning.FalseCalmSpikeTension;
                    return DungeonTuning.FalseCalmBaseTension;
                default:
                    return DungeonTuning.WarmupTension;
            }
        }

        public static ChestLoot RollChestLoot(Rank rank, Random rng, NarrativeData story = null, DirectorMood mood = DirectorMood.Fair) =>
            DungeonLoot.RollChest(rank, mood, rng, story);

        public static int BossPericia(Rank rank, double difficulty) => Math.Clamp(
            (int)Math.Round(DungeonTuning.BossPericiaBase + DungeonTuning.BossPericiaPerRank * (int)rank
                + DungeonTuning.BossPericiaPerDifficulty * (difficulty - 1.0), MidpointRounding.AwayFromZero),
            DungeonTuning.MinPericia, DungeonTuning.MaxPericia);

        public static double ModifierChance(double difficulty)
        {
            double d = Math.Clamp(difficulty, Mission.MinDifficulty, Mission.MaxDifficulty);
            if (d <= 1.0)
                return DungeonTuning.ModifierChanceAt08 + (DungeonTuning.ModifierChanceAt10 - DungeonTuning.ModifierChanceAt08) * (d - 0.8) / 0.2;
            return DungeonTuning.ModifierChanceAt10 + (DungeonTuning.ModifierChanceAt13 - DungeonTuning.ModifierChanceAt10) * (d - 1.0) / 0.3;
        }

        static int PickWeightedIndex(double[] weights, Random rng)
        {
            double total = 0;
            int lastPositive = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] > 0)
                {
                    total += weights[i];
                    lastPositive = i;
                }
            }
            if (total <= 0) return 0;
            double roll = rng.NextDouble() * total;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0) continue;
                if ((roll -= weights[i]) < 0) return i;
            }
            return lastPositive;
        }

        static DungeonRoom UtilityRoom(DungeonRoomKind kind, bool rest = false) => new DungeonRoom
        {
            Kind = kind,
            HalfSize = DungeonTuning.UtilityRoomHalfSize,
            Rest = rest,
        };

        static int CombatBudget(Rank rank, double difficulty, double tension, double moodMultiplier, int partyCount) =>
            (int)Math.Round(DungeonTuning.BaseBudget[(int)rank] * difficulty * tension * moodMultiplier * partyCount / DungeonTuning.ReferenceParty,
                MidpointRounding.AwayFromZero);

        static void FillGoblinCampRoom(DungeonRoom room, int budget, int minEnemies, int maxAdd,
            Rank rank, double difficulty, PartyProfile party, Random rng)
        {
            bool allowSlime = room.Tension < DungeonTuning.LowTensionThreshold;
            bool noRanged = party.RangeFighters == 0;
            bool manyRanged = party.RangeFighters >= DungeonTuning.ManyRangedThreshold;
            bool shamanEligible = room.Tension >= DungeonTuning.LowTensionThreshold
                && (difficulty >= DungeonTuning.ShamanFromDifficulty || rank > Rank.F);
            double modChance = ModifierChance(difficulty);
            int minCost = allowSlime ? PlainSlimeCost : PlainGoblinCost;

            int remaining = budget;
            int added = 0;
            int bows = 0;
            int shamans = 0;

            while (added < maxAdd)
            {
                bool needMore = added < minEnemies;
                if (!needMore && remaining < minCost) break;

                EnemySpec chosen = null;
                if (remaining < minCost)
                {
                    chosen = CheapestFallback(allowSlime, rng);
                }
                else
                {
                    for (int attempt = 0; attempt < DungeonTuning.MaxBuyAttempts; attempt++)
                    {
                        var candidate = RollCandidate(allowSlime, shamanEligible && shamans < DungeonTuning.MaxShamansPerRoom,
                            noRanged, manyRanged, bows, room.Enemies.Count, modChance, rng);
                        if (candidate.Xp <= remaining) { chosen = candidate; break; }
                    }
                    chosen ??= CheapestFallback(allowSlime, rng);
                }

                room.Enemies.Add(chosen);
                added++;
                remaining -= chosen.Xp;
                if (chosen.Weapon == GoblinWeapon.Bow) bows++;
                if (chosen.Weapon == GoblinWeapon.Focus) shamans++;
            }
        }

        static EnemySpec RollRoomElite(PartyProfile party, Random rng)
        {
            var kind = rng.Next(2) == 0 ? EliteKind.Armoured : EliteKind.Swift;
            var species = Species.Goblin;
            if (kind == EliteKind.Swift)
            {
                double wolfW = DungeonTuning.WolfWeight * (party.RangeFighters >= DungeonTuning.ManyRangedThreshold ? DungeonTuning.RusherWeightVsRanged : 1);
                if (rng.NextDouble() * (DungeonTuning.GoblinWeight + wolfW) < wolfW)
                    species = Species.Wolf;
            }
            var elite = EnemyGenerator.Elite(species, kind, rng.Next());
            if (party.RangeFighters == 0 && elite.Weapon == GoblinWeapon.Bow)
                elite.Weapon = MeleeGoblinWeapons[rng.Next(MeleeGoblinWeapons.Length)];
            return elite;
        }

        static DungeonRoom BuildSecretRoom(int index, Rank rank, DirectorMood mood, Random rng, NarrativeData story, int fortune)
        {
            var room = UtilityRoom(DungeonRoomKind.Chest);
            room.Index = index;
            room.Secret = true;
            if (rng.NextDouble() < DungeonTuning.SecretChestShare)
            {
                room.Loot = DungeonLoot.RollChest(rank, mood, rng, story, DungeonTuning.SecretRarityRolls + fortune);
            }
            else
            {
                room.Loot = DungeonLoot.RollChest(rank, mood, rng, story, DungeonTuning.GuardedSecretExtraRarityRolls + fortune);
                var kind = rng.Next(2) == 0 ? EliteKind.Armoured : EliteKind.Swift;
                var species = kind == EliteKind.Swift && rng.NextDouble() * (DungeonTuning.GoblinWeight + DungeonTuning.WolfWeight) < DungeonTuning.WolfWeight
                    ? Species.Wolf
                    : Species.Goblin;
                room.Enemies.Add(EnemyGenerator.Elite(species, kind, rng.Next()));
            }
            return room;
        }

        static EnemySpec CheapestFallback(bool allowSlime, Random rng) => new EnemySpec
        {
            Species = allowSlime ? Species.Slime : Species.Goblin,
            Weapon = allowSlime ? GoblinWeapon.None : GoblinWeapon.Club,
            Seed = rng.Next(),
        };

        static EnemySpec RollCandidate(bool allowSlime, bool allowShaman, bool noRanged, bool manyRanged,
            int currentBows, int currentRoomCount, double modChance, Random rng)
        {
            double slimeW = allowSlime ? DungeonTuning.SlimeWeight : 0;
            double goblinW = DungeonTuning.GoblinWeight;
            double daggersW = manyRanged
                ? DungeonTuning.GoblinWeight / DungeonTuning.GoblinWeaponChoices * (DungeonTuning.RusherWeightVsRanged - 1)
                : 0;
            double wolfW = DungeonTuning.WolfWeight * (manyRanged ? DungeonTuning.RusherWeightVsRanged : 1);
            double shamanW = allowShaman ? DungeonTuning.ShamanWeight : 0;

            double total = slimeW + goblinW + daggersW + wolfW + shamanW;
            double roll = rng.NextDouble() * total;

            CandidateKind pick;
            if ((roll -= slimeW) < 0) pick = CandidateKind.Slime;
            else if ((roll -= goblinW) < 0) pick = CandidateKind.Goblin;
            else if ((roll -= daggersW) < 0) pick = CandidateKind.GoblinDaggers;
            else if ((roll -= wolfW) < 0) pick = CandidateKind.Wolf;
            else pick = shamanW > 0 ? CandidateKind.Shaman : CandidateKind.Goblin; // float residue must not spawn a forbidden shaman

            switch (pick)
            {
                case CandidateKind.Slime:
                    return EnemyGenerator.Generate(Species.Slime, rng.Next(), modChance, modChance);
                case CandidateKind.Wolf:
                    return EnemyGenerator.Generate(Species.Wolf, rng.Next(), modChance, modChance);
                case CandidateKind.Shaman:
                    return EnemyGenerator.Shaman(rng.Next());
                case CandidateKind.GoblinDaggers:
                {
                    EnemySpec e = null;
                    for (int i = 0; i < 16; i++)
                    {
                        e = EnemyGenerator.Generate(Species.Goblin, rng.Next(), modChance, modChance);
                        if (e.Weapon == GoblinWeapon.Daggers) return e;
                    }
                    e.Weapon = GoblinWeapon.Daggers;
                    return e;
                }
                default:
                {
                    var e = EnemyGenerator.Generate(Species.Goblin, rng.Next(), modChance, modChance);
                    if (noRanged && e.Weapon == GoblinWeapon.Bow
                        && currentBows + 1 > DungeonTuning.ArcherShareNoRanged * (currentRoomCount + 1))
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            var retry = EnemyGenerator.Generate(Species.Goblin, rng.Next(), modChance, modChance);
                            if (retry.Weapon != GoblinWeapon.Bow) return retry;
                        }
                        e.Weapon = MeleeGoblinWeapons[rng.Next(MeleeGoblinWeapons.Length)];
                    }
                    return e;
                }
            }
        }
    }
}
