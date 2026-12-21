using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum CryptGround : byte
    {
        Wall,
        Floor,
        Niche,
        Rubble,
        WaterDrain,
        Stairs,
        Door,
    }

    public enum CryptRoomKind
    {
        Entrance,
        Niches,
        Ossuary,
        TrapHall,
        Treasure,
        Antechamber,
        SealedChamber,
        Secret,
        Tomb,
    }

    public enum CryptFoe
    {
        Zombie,
        Skeleton,
        SkeletonArcher,
        Specter,
        Guardian,
        GreaterGuardian,
        Boss,
    }

    public enum CryptTrapKind
    {
        DartPlate,
        Spikes,
        CollapsingFloor,
        Blade,
    }

    public enum CryptPropKind
    {
        Column,
        Sarcophagus,
        Bones,
        Rubble,
    }

    public enum CryptSpotKind
    {
        Stairs,
        Foe,
        Trap,
        Chest,
        Note,
    }

    public enum CryptRoomStyle
    {
        Plain,
        Niches,
        Alcove,
        CollapsedCorner,
        Pillared,
        Drain,
    }

    /// <summary>
    /// A dressed-stone room inside a crypt, with its interior bounding rectangle, role, and architectural style.
    /// </summary>
    public sealed class CryptRoom
    {
        public int Id;
        public CryptRoomKind Kind;
        public CryptRoomStyle Style;
        public int MinX;
        public int MaxX;
        public int MinZ;
        public int MaxZ;
        public int CenterX;
        public int CenterZ;
        public bool OnSpine;
        public bool DeadEnd;
        public bool Secret;
        public bool Guarded;
        public int SecretDoorIndex = -1;
        public int EntryDoorX = -1;
        public int EntryDoorZ = -1;
        public int EntryDirX;
        public int EntryDirZ;
        public double Tension;

        public int Width => MaxX - MinX + 1;
        public int Depth => MaxZ - MinZ + 1;
    }

    /// <summary>
    /// A stone corridor (2 or 3 cells wide) connecting two crypt rooms.
    /// </summary>
    public sealed class CryptCorridor
    {
        public int Id;
        public int FromRoomId;
        public int ToRoomId;
        public int Width;
        public bool OnSpine;
        public bool IsLoop;
        public readonly List<(int X, int Z)> Cells = new List<(int X, int Z)>();
        public readonly List<(int X, int Z)> CentreLine = new List<(int X, int Z)>();
    }

    /// <summary>
    /// A prop inside a crypt: columns and sarcophagi block movement, while bones and rubble are walkable.
    /// </summary>
    public sealed class CryptProp
    {
        public CryptPropKind Kind;
        public int X;
        public int Z;
        public int Width = 1;
        public int Depth = 1;
        public bool Blocking;
        public int RoomId = -1;
    }

    /// <summary>
    /// A static placement marker inside a crypt (stairs, foe, trap, chest, or lore note) with no runtime behaviour.
    /// </summary>
    public sealed class CryptSpot
    {
        public CryptSpotKind Kind;
        public int X;
        public int Z;
        public int RoomId = -1;
        public int CorridorId = -1;
        public CryptFoe Foe;
        public int GuardsRoomId = -1;
        public int GuardedX = -1;
        public int GuardedZ = -1;
        public CryptTrapKind Trap;
        public float TrapDamageShare;
        public ChestLoot Loot;
        public bool IsSarcophagus;
        public int ExtraRarityRolls;
    }

    /// <summary>
    /// Generated underground crypt holding a CaveMap for navigation alongside ground, room, corridor, prop, and spot layers.
    /// </summary>
    public sealed class CryptMap
    {
        public int Seed;
        public Rarity Rarity;
        public Rarity EffectiveRarity;
        public CaveMap Nav;
        public CryptGround[] Ground;
        public int[] RoomGrid;
        public readonly List<CryptRoom> Rooms = new List<CryptRoom>();
        public readonly List<CryptCorridor> Corridors = new List<CryptCorridor>();
        public readonly List<CryptProp> Props = new List<CryptProp>();
        public readonly List<CryptSpot> Spots = new List<CryptSpot>();
        public (int X, int Z) Stairs;
        public int EntranceRoomId;
        public int TombRoomId;
        public bool HasLoop;

        public int MainRoomCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Rooms.Count; i++)
                    if (!Rooms[i].Secret) count++;
                return count;
            }
        }

        public CryptGround At(int x, int z) =>
            Nav != null && Ground != null && Nav.InBounds(x, z) ? Ground[z * Nav.Width + x] : CryptGround.Wall;

        public int RoomAt(int x, int z) =>
            Nav != null && RoomGrid != null && Nav.InBounds(x, z) ? RoomGrid[z * Nav.Width + x] : -1;

        public CryptRoom RoomById(int id) =>
            id >= 0 && id < Rooms.Count ? Rooms[id] : null;

        public List<CryptRoom> RoomsOf(CryptRoomKind kind)
        {
            var list = new List<CryptRoom>();
            for (int i = 0; i < Rooms.Count; i++)
                if (Rooms[i].Kind == kind) list.Add(Rooms[i]);
            return list;
        }

        public List<CryptSpot> SpotsOf(CryptSpotKind kind)
        {
            var list = new List<CryptSpot>();
            for (int i = 0; i < Spots.Count; i++)
                if (Spots[i].Kind == kind) list.Add(Spots[i]);
            return list;
        }

        /// <summary>
        /// Opens a sealed secret doorway through CaveMap.OpenSecret and updates its ground cells to Door.
        /// </summary>
        public bool OpenSecret(int doorIndex)
        {
            if (Nav == null || !Nav.OpenSecret(doorIndex)) return false;
            var door = Nav.SecretDoors[doorIndex];
            for (int i = 0; i < door.Cells.Count; i++)
            {
                var (x, z) = door.Cells[i];
                if (Nav.InBounds(x, z))
                    Ground[z * Nav.Width + x] = CryptGround.Door;
            }
            return true;
        }
    }

    /// <summary>
    /// Named tuning constants for procedural crypt generation.
    /// </summary>
    public static class CryptTuning
    {
        // Scale, margins, and retries
        public const float CellSize = 1f;
        public const int Border = 3;
        public const int ExtraCropMargin = 1;
        public const int MaxAttempts = 24;
        public const int RetrySeedStep = 7919;
        public const int MinRoomGap = 3;
        public const int CorridorRoomPad = 1;
        public const int CorridorMutualPad = 1;
        public const int RoomCorridorPad = 2;
        public const int MaxLayoutExtent = 140;
        public const int PlacementCandidatesPerRoom = 28;
        public const int TombCandidateSamples = 8;

        // Room counts by rarity (excluding corridors and secret rooms)
        public const int CommonMinRooms = 4, CommonMaxRooms = 5;
        public const int UncommonMinRooms = 6, UncommonMaxRooms = 7;
        public const int RareMinRooms = 8, RareMaxRooms = 10;
        public const int EpicMinRooms = 10, EpicMaxRooms = 12;
        public const int LegendaryMinRooms = 12, LegendaryMaxRooms = 15;

        // Spine room counts by total non-secret rooms
        public const int SpineLengthAt4 = 3;
        public const int SpineLengthAt5 = 4;
        public const int SpineLengthAt6 = 4;
        public const int SpineLengthAt7 = 5;
        public const int SpineLengthAt8 = 5;
        public const int SpineLengthAt9 = 6;
        public const int SpineLengthAt10 = 6;
        public const int SpineLengthAt11 = 7;
        public const int SpineLengthAt12 = 7;
        public const int SpineLengthAt13 = 8;
        public const int SpineLengthAt14 = 8;
        public const int SpineLengthAt15 = 9;

        // Corridors, doglegs, loops, and secret doors
        public const int CorridorNarrowWidth = 2;
        public const int CorridorWideWidth = 3;
        public const int MinSpanForWideCorridor = 5;
        public const double WideCorridorChance = 0.45;
        public const int MinCorridorLength = 4;
        public const int MaxCorridorLength = 9;
        public const int BranchMinCorridorLength = 4;
        public const int BranchMaxCorridorLength = 7;
        public const int Common4BranchMinLength = 4;
        public const int Common4BranchMaxLength = 5;
        public const int TombCorridorMinLength = 7;
        public const int TombCorridorMaxLength = 10;
        public const int DoglegMinLength = 6;
        public const int DoglegOffsetMin = 2;
        public const int DoglegOffsetMax = 5;
        public const double DoglegChance = 0.45;
        public const int LoopMinGraphHops = 2;
        public const int LoopMaxGraphHops = 4;
        public const double LoopPairJitter = 4.0;
        public const double SecondLoopChanceLegendary = 0.50;
        public static readonly int[] LoopBypassSteps = { 3, 5, 8, 12 };
        public const int SecretWallThickness = 2;
        public const int SecretDoorWidth = 2;

        // Room interior dimensions (cells)
        public const int EntranceMinSpan = 5, EntranceMaxSpan = 7;
        public const int NichesMinWidth = 7, NichesMaxWidth = 11;
        public const int NichesMinDepth = 6, NichesMaxDepth = 9;
        public const int OssuaryMinSpan = 7, OssuaryMaxSpan = 10;
        public const int TrapHallMinLength = 9, TrapHallMaxLength = 12;
        public const int TrapHallMinWidth = 4, TrapHallMaxWidth = 6;
        public const int TreasureMinSpan = 5, TreasureMaxSpan = 7;
        public const int AntechamberMinSpan = 6, AntechamberMaxSpan = 8;
        public const int SealedChamberMinSpan = 7, SealedChamberMaxSpan = 9;
        public const int SecretMinSpan = 5, SecretMaxSpan = 7;
        public const int TombCommonMinSpan = 8, TombCommonMaxSpan = 10;
        public const int TombRareMinSpan = 9, TombRareMaxSpan = 12;
        public const int TombLegendaryMinSpan = 11, TombLegendaryMaxSpan = 14;

        // Architectural shape features
        public const int NicheSpacing = 2;
        public const int AlcoveMinWidth = 2, AlcoveMaxWidth = 3, AlcoveDepth = 2;
        public const int CollapsedCornerMinSpan = 7;
        public const int CollapsedCornerBlockSpan = 2;
        public const int PillarMinRoomSpan = 7;
        public const int PillarWallInset = 2;
        public const int PillarMidStep = 3;
        public const int SarcophagusLength = 2;
        public const int SarcophagusMarginFromWall = 1;
        public const int OssuaryMinBones = 3, OssuaryMaxBones = 6;
        public const int RoomMinBones = 1, RoomMaxBones = 2;
        public const int ScatteredRubbleMin = 1, ScatteredRubbleMax = 3;
        public const double RoomDrainChance = 0.28;
        public const double RoomAlcoveChance = 0.30;
        public const double RoomCollapsedCornerChance = 0.30;
        public const double RoomPillaredChance = 0.35;

        // Guardians and secret room targets by rarity
        public const int RareGuardianCount = 1;
        public const int EpicGuardianCount = 2;
        public const int LegendaryMinGuardians = 2;
        public const int LegendaryMaxGuardians = 3;
        public const int LegendaryThreeGuardianRoomThreshold = 14;
        public const double EpicTwoSealedChambersChance = 0.45;
        public const double RareOptionalSecretChance = 0.25;
        public const int EpicMinSecrets = 1, EpicMaxSecrets = 2;
        public const int LegendaryMinSecrets = 1, LegendaryMaxSecrets = 2;
        public const double ExtraSecretChance = 0.40;
        public const int GuardianDoorStep = 1;

        // Foe counts per combat room by rarity
        public const int CommonFoesMin = 1, CommonFoesMax = 2;
        public const int UncommonFoesMin = 2, UncommonFoesMax = 3;
        public const int RareFoesMin = 2, RareFoesMax = 4;
        public const int EpicFoesMin = 3, EpicFoesMax = 4;
        public const int LegendaryFoesMin = 3, LegendaryFoesMax = 5;
        public const int TombFoesCommonMin = 1, TombFoesCommonMax = 2;
        public const int TombFoesUncommon = 2;
        public const int TombFoesRareMin = 2, TombFoesRareMax = 3;
        public const int TombBossEscortMin = 1, TombBossEscortMax = 2;
        public const double RareTrapHallFoeChance = 0.50;
        public const double RareTreasureFoeChance = 0.45;
        public const int PreferredFoeSpacing = 2;

        // Foe species probabilities by rarity
        public const double CommonZombieChance = 0.48;
        public const double UncommonZombieChance = 0.28;
        public const double UncommonSkeletonChance = 0.46;
        public const double RareZombieChance = 0.18;
        public const double RareSkeletonChance = 0.34;
        public const double RareArcherChance = 0.24;
        public const double EpicZombieChance = 0.14;
        public const double EpicSkeletonChance = 0.30;
        public const double EpicArcherChance = 0.26;
        public const double LegendaryZombieChance = 0.10;
        public const double LegendarySkeletonChance = 0.26;
        public const double LegendaryArcherChance = 0.28;
        public const double BossEscortSpecterChance = 0.55;

        // Traps: damage share of maximum health by rarity band and target counts
        public const float TrapDamageLow = 0.08f;   // Common, Uncommon
        public const float TrapDamageMid = 0.12f;   // Rare, Epic
        public const float TrapDamageHigh = 0.16f;  // Legendary, Mythic
        public const double CommonCorridorTrapChance = 0.45;
        public const int UncommonMinTraps = 1, UncommonMaxTraps = 2;
        public const int RareMinTraps = 2, RareMaxTraps = 3;
        public const int EpicMinTraps = 2, EpicMaxTraps = 4;
        public const int LegendaryMinTraps = 3, LegendaryMaxTraps = 5;
        public const int TrapMinSpacing = 3;
        public const int SecondTrapHallMinLength = 10;
        public const int CorridorTrapMinCells = 8;
        public const int TrapKindCount = 4;

        // Chest loot extra rarity rolls (rolled via DungeonLoot for Rank.F)
        public const int CommonExtraRarityRolls = 0;
        public const int UncommonExtraRarityRolls = 1;
        public const int RareExtraRarityRolls = 2;
        public const int EpicExtraRarityRolls = 3;
        public const int LegendaryExtraRarityRolls = 4;
        public const int SpecialChestBonusRolls = 1;

        // Lore note counts by rarity
        public const int CommonMinNotes = 1, CommonMaxNotes = 1;
        public const int UncommonMinNotes = 1, UncommonMaxNotes = 2;
        public const int RareMinNotes = 2, RareMaxNotes = 3;
        public const int EpicMinNotes = 3, EpicMaxNotes = 4;
        public const int LegendaryMinNotes = 4, LegendaryMaxNotes = 5;

        // Validation thresholds and tension curve values
        public const float TombMinFarthestRatio = 0.85f;
        public const double BaseTensionLow = 0.35;
        public const double BaseTensionHigh = 0.90;
        public const double TombTension = 1.0;
        public const double SealedChamberTension = 0.85;
        public const double RareBranchTensionFactor = 0.75;
        public const double EpicBranchTensionFactor = 0.80;
        public const double LegendaryBranchTensionFactor = 0.85;
        public const double CommonTreasureBranchChance = 0.34;
        public const double LegendaryExtraTrapHallChance = 0.33;

        // Direction preference weights during spine expansion
        public const double TurnStraightWeight = 0.40;
        public const double TurnSideWeight = 0.30;
        public const double PreferOutwardBonus = 2.0;
        public const double DirectionJitterBase = 0.50;

        // Zone-seeded crypt rarity weights (sum = 100) and seed salts
        public const int RarityWeightCommon = 50;
        public const int RarityWeightUncommon = 28;
        public const int RarityWeightRare = 14;
        public const int RarityWeightEpic = 6;
        public const int RarityWeightLegendary = 2;
        public const int ZoneRaritySeedSalt = 6131;
        public const int ZoneCryptSeedSalt = 104729;

        public static Rarity RollRarityFromSeed(int seed)
        {
            int total = RarityWeightCommon + RarityWeightUncommon + RarityWeightRare + RarityWeightEpic + RarityWeightLegendary;
            var rng = new Random(unchecked(seed * RetrySeedStep + ZoneRaritySeedSalt));
            int roll = rng.Next(total);
            if (roll < RarityWeightCommon) return Rarity.Common;
            roll -= RarityWeightCommon;
            if (roll < RarityWeightUncommon) return Rarity.Uncommon;
            roll -= RarityWeightUncommon;
            if (roll < RarityWeightRare) return Rarity.Rare;
            roll -= RarityWeightRare;
            if (roll < RarityWeightEpic) return ArmouryTuning.ClampAlphaRarity(Rarity.Epic);
            return ArmouryTuning.ClampAlphaRarity(Rarity.Legendary);
        }

        public static int DeriveCryptSeed(int zoneSeed) =>
            unchecked(zoneSeed * RetrySeedStep ^ ZoneCryptSeedSalt);

        public static Rarity EffectiveRarity(Rarity rarity) =>
            rarity == Rarity.Mythic ? Rarity.Legendary : rarity;

        public static float TrapDamageFor(Rarity rarity)
        {
            switch (EffectiveRarity(rarity))
            {
                case Rarity.Common:
                case Rarity.Uncommon:
                    return TrapDamageLow;
                case Rarity.Rare:
                case Rarity.Epic:
                    return TrapDamageMid;
                default:
                    return TrapDamageHigh;
            }
        }

        public static int BaseExtraRarityRollsFor(Rarity rarity)
        {
            switch (EffectiveRarity(rarity))
            {
                case Rarity.Common: return CommonExtraRarityRolls;
                case Rarity.Uncommon: return UncommonExtraRarityRolls;
                case Rarity.Rare: return RareExtraRarityRolls;
                case Rarity.Epic: return EpicExtraRarityRolls;
                default: return LegendaryExtraRarityRolls;
            }
        }

        public static (int Min, int Max) RoomCountBounds(Rarity rarity)
        {
            switch (EffectiveRarity(rarity))
            {
                case Rarity.Common: return (CommonMinRooms, CommonMaxRooms);
                case Rarity.Uncommon: return (UncommonMinRooms, UncommonMaxRooms);
                case Rarity.Rare: return (RareMinRooms, RareMaxRooms);
                case Rarity.Epic: return (EpicMinRooms, EpicMaxRooms);
                default: return (LegendaryMinRooms, LegendaryMaxRooms);
            }
        }

        public static (int Min, int Max) NoteCountBounds(Rarity rarity)
        {
            switch (EffectiveRarity(rarity))
            {
                case Rarity.Common: return (CommonMinNotes, CommonMaxNotes);
                case Rarity.Uncommon: return (UncommonMinNotes, UncommonMaxNotes);
                case Rarity.Rare: return (RareMinNotes, RareMaxNotes);
                case Rarity.Epic: return (EpicMinNotes, EpicMaxNotes);
                default: return (LegendaryMinNotes, LegendaryMaxNotes);
            }
        }
    }

    /// <summary>
    /// Pure procedural generator for Skyrim-style underground dressed-stone crypts.
    /// Produces a CaveMap for navigation alongside ground, room, corridor, prop, and spot layers.
    /// </summary>
    public static class CryptGenerator
    {
        static readonly (int dx, int dz)[] Dir4 = { (0, 1), (1, 0), (0, -1), (-1, 0) };
        static readonly (int dx, int dz)[] Dir8 =
        {
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1),
        };
        static readonly SecretTrigger[] AllSecretTriggers = (SecretTrigger[])Enum.GetValues(typeof(SecretTrigger));
        static readonly SecretHintKind[] AllSecretHints = (SecretHintKind[])Enum.GetValues(typeof(SecretHintKind));

        struct Rect
        {
            public int MinX, MaxX, MinZ, MaxZ;
            public Rect(int minX, int maxX, int minZ, int maxZ)
            {
                MinX = minX; MaxX = maxX; MinZ = minZ; MaxZ = maxZ;
            }
            public int Width => MaxX - MinX + 1;
            public int Depth => MaxZ - MinZ + 1;
            public int CenterX => (MinX + MaxX) / 2;
            public int CenterZ => (MinZ + MaxZ) / 2;
        }

        sealed class RoomSpec
        {
            public CryptRoomKind Kind;
            public bool Guarded;
            public bool OnSpine;
            public int ParentIndex; // index in blueprint list
            public double Tension;
        }

        sealed class Blueprint
        {
            public readonly List<RoomSpec> Spine = new List<RoomSpec>();
            public readonly List<RoomSpec> Branches = new List<RoomSpec>();
            public int WantLoops;
            public int WantSecrets;
            public int TotalMainRooms;
        }

        sealed class PlacedRoom
        {
            public int Id;
            public CryptRoomKind Kind;
            public CryptRoomStyle Style;
            public Rect Bounds;
            public bool OnSpine;
            public bool DeadEnd;
            public bool Secret;
            public bool Guarded;
            public int SecretDoorIndex = -1;
            public int EntryDoorX = -1;
            public int EntryDoorZ = -1;
            public int EntryDirX;
            public int EntryDirZ;
            public double Tension;
        }

        sealed class PlacedCorridor
        {
            public int Id;
            public int FromRoomId;
            public int ToRoomId;
            public int Width;
            public bool OnSpine;
            public bool IsLoop;
            public readonly List<Rect> Segs = new List<Rect>();
            public readonly List<(int X, int Z)> DoorA = new List<(int X, int Z)>();
            public readonly List<(int X, int Z)> DoorB = new List<(int X, int Z)>();
            public int IntoBDirX;
            public int IntoBDirZ;
        }

        sealed class PlacedSecretDoor
        {
            public int SecretRoomId;
            public int HostRoomId;
            public SecretTrigger Trigger;
            public SecretHintKind HintKind;
            public (int X, int Z) HintCell;
            public readonly List<(int X, int Z)> Cells = new List<(int X, int Z)>();
        }

        public static CryptMap Generate(Rarity rarity, int seed, NarrativeData story = null) =>
            Generate(rarity, seed, out _, out _, story);

        /// <summary>
        /// Generates a validated crypt map and reports whether validation succeeded and how many attempts were used.
        /// </summary>
        public static CryptMap Generate(Rarity rarity, int seed, out bool valid, out int attempts, NarrativeData story = null)
        {
            var effRarity = CryptTuning.EffectiveRarity(rarity);
            CryptMap last = null;
            valid = false;
            attempts = 0;

            for (int attempt = 0; attempt < CryptTuning.MaxAttempts; attempt++)
            {
                attempts = attempt + 1;
                int rngSeed = unchecked(seed + attempt * CryptTuning.RetrySeedStep);
                var built = BuildOnce(rarity, effRarity, seed, rngSeed, story, out valid);
                if (built != null) last = built;
                if (valid) return built;
            }
            if (last == null)
                throw new InvalidOperationException($"Crypt generation failed on every attempt (seed {seed}, rarity {rarity}).");
            return last;
        }

        static CryptMap BuildOnce(Rarity publicRarity, Rarity effRarity, int publicSeed, int rngSeed,
            NarrativeData story, out bool valid)
        {
            var rng = new Random(rngSeed);
            var bp = PlanBlueprint(effRarity, rng);

            var placedRooms = new List<PlacedRoom>();
            var placedCorridors = new List<PlacedCorridor>();
            var placedSecrets = new List<PlacedSecretDoor>();

            if (!PlaceLayout(bp, effRarity, rng, placedRooms, placedCorridors, placedSecrets, out bool hasLoop))
            {
                valid = false;
                return null;
            }

            // Compute tight cropped grid bounds with outer solid wall border.
            int minX = int.MaxValue, maxX = int.MinValue, minZ = int.MaxValue, maxZ = int.MinValue;
            for (int i = 0; i < placedRooms.Count; i++)
            {
                var r = placedRooms[i].Bounds;
                if (r.MinX < minX) minX = r.MinX;
                if (r.MaxX > maxX) maxX = r.MaxX;
                if (r.MinZ < minZ) minZ = r.MinZ;
                if (r.MaxZ > maxZ) maxZ = r.MaxZ;
            }
            for (int i = 0; i < placedCorridors.Count; i++)
            {
                var segs = placedCorridors[i].Segs;
                for (int j = 0; j < segs.Count; j++)
                {
                    var s = segs[j];
                    if (s.MinX < minX) minX = s.MinX;
                    if (s.MaxX > maxX) maxX = s.MaxX;
                    if (s.MinZ < minZ) minZ = s.MinZ;
                    if (s.MaxZ > maxZ) maxZ = s.MaxZ;
                }
            }

            int pad = CryptTuning.Border + CryptTuning.ExtraCropMargin;
            int shiftX = pad - minX;
            int shiftZ = pad - minZ;
            int w = (maxX - minX + 1) + pad * 2;
            int h = (maxZ - minZ + 1) + pad * 2;
            int total = w * h;

            ShiftPlacement(placedRooms, placedCorridors, placedSecrets, shiftX, shiftZ);

            var ground = new CryptGround[total];
            var cells = new CaveCell[total];
            var biomes = new CaveBiome[total];
            var roomGrid = new int[total];
            var heights = new float[total];
            var seeOver = new bool[total];
            var protectedCell = new bool[total];
            var occupied = new bool[total];

            for (int i = 0; i < total; i++)
            {
                ground[i] = CryptGround.Wall;
                cells[i] = CaveCell.Rock;
                biomes[i] = CaveBiome.Bare;
                roomGrid[i] = -1;
            }

            var nav = new CaveMap
            {
                Seed = publicSeed,
                Width = w,
                Height = h,
                CellSize = CryptTuning.CellSize,
                Cells = cells,
                Biomes = biomes,
                ChamberGrid = roomGrid,
                Heights = heights,
                SeeOver = seeOver,
                HasStream = false,
                Relief = false,
            };

            var map = new CryptMap
            {
                Seed = publicSeed,
                Rarity = publicRarity,
                EffectiveRarity = effRarity,
                Nav = nav,
                Ground = ground,
                RoomGrid = roomGrid,
                HasLoop = hasLoop,
            };

            // 1. Convert placed rooms and stamp interior floors.
            for (int i = 0; i < placedRooms.Count; i++)
            {
                var pr = placedRooms[i];
                var room = new CryptRoom
                {
                    Id = pr.Id,
                    Kind = pr.Kind,
                    Style = pr.Style,
                    MinX = pr.Bounds.MinX,
                    MaxX = pr.Bounds.MaxX,
                    MinZ = pr.Bounds.MinZ,
                    MaxZ = pr.Bounds.MaxZ,
                    CenterX = pr.Bounds.CenterX,
                    CenterZ = pr.Bounds.CenterZ,
                    OnSpine = pr.OnSpine,
                    DeadEnd = pr.DeadEnd,
                    Secret = pr.Secret,
                    Guarded = pr.Guarded,
                    SecretDoorIndex = pr.SecretDoorIndex,
                    EntryDoorX = pr.EntryDoorX,
                    EntryDoorZ = pr.EntryDoorZ,
                    EntryDirX = pr.EntryDirX,
                    EntryDirZ = pr.EntryDirZ,
                    Tension = pr.Tension,
                };
                map.Rooms.Add(room);

                if (room.Kind == CryptRoomKind.Entrance) map.EntranceRoomId = room.Id;
                else if (room.Kind == CryptRoomKind.Tomb) map.TombRoomId = room.Id;

                for (int z = room.MinZ; z <= room.MaxZ; z++)
                {
                    int row = z * w;
                    for (int x = room.MinX; x <= room.MaxX; x++)
                    {
                        ground[row + x] = CryptGround.Floor;
                        cells[row + x] = CaveCell.Floor;
                        roomGrid[row + x] = room.Id;
                    }
                }

                protectedCell[room.CenterZ * w + room.CenterX] = true;
            }

            // 2. Stamp corridors and doorways, protecting doorway approaches.
            for (int i = 0; i < placedCorridors.Count; i++)
            {
                var pc = placedCorridors[i];
                var cor = new CryptCorridor
                {
                    Id = pc.Id,
                    FromRoomId = pc.FromRoomId,
                    ToRoomId = pc.ToRoomId,
                    Width = pc.Width,
                    OnSpine = pc.OnSpine,
                    IsLoop = pc.IsLoop,
                };

                var seen = new HashSet<(int X, int Z)>();
                for (int s = 0; s < pc.Segs.Count; s++)
                {
                    var seg = pc.Segs[s];
                    for (int z = seg.MinZ; z <= seg.MaxZ; z++)
                    {
                        int row = z * w;
                        for (int x = seg.MinX; x <= seg.MaxX; x++)
                        {
                            ground[row + x] = CryptGround.Floor;
                            cells[row + x] = CaveCell.Floor;
                            if (seen.Add((x, z)))
                                cor.Cells.Add((x, z));
                        }
                    }
                }

                BuildCorridorCentreLine(pc, cor.CentreLine);

                StampDoorSlice(pc.DoorA, ground, protectedCell, w, h);
                StampDoorSlice(pc.DoorB, ground, protectedCell, w, h);
                map.Corridors.Add(cor);
            }

            // 3. Protect secret door hint cells and immediate approaches on both sides.
            for (int i = 0; i < placedSecrets.Count; i++)
            {
                var sd = placedSecrets[i];
                MarkProtectedDisk(protectedCell, w, h, sd.HintCell.X, sd.HintCell.Z, 1);
                for (int j = 0; j < sd.Cells.Count; j++)
                    MarkProtectedDisk(protectedCell, w, h, sd.Cells[j].X, sd.Cells[j].Z, 1);
            }

            // 4. Place Entrance stairs (opposite the entrance exit corridor).
            PlaceStairs(map, placedCorridors, ground, protectedCell, occupied, w, h);

            // 5. Apply room shape variations (niches, side alcoves, collapsed corners, water drains).
            ApplyRoomShapes(map, rng, ground, cells, roomGrid, protectedCell, occupied, w, h);

            // 6. Place blocking props (sarcophagus in Tomb, columns in larger rooms) and Tomb sarcophagus chest.
            PlaceTombSarcophagusAndChest(map, effRarity, rng, story, cells, seeOver, occupied, w, h);
            PlaceRoomColumns(map, cells, seeOver, protectedCell, occupied, w, h);

            // 7. Place guardians and chests first so they claim canonical doorway and vault cells.
            PlaceGuardiansAndGuardedChests(map, effRarity, rng, story, occupied, w, h);
            PlaceRemainingChests(map, effRarity, rng, story, occupied, w, h);

            // 8. Place walkable props (bones and rubble) around rooms.
            PlaceWalkableProps(map, rng, ground, protectedCell, occupied, w, h);

            // 9. Place traps in TrapHalls and corridors (each verified avoidable via BFS).
            PlaceTraps(map, effRarity, rng, occupied, w, h);

            // 10. Place regular foes and Legendary Boss (never in Entrance, Antechamber, or Secret).
            PlaceFoes(map, effRarity, rng, occupied, w, h);

            // 11. Place lore note spots.
            PlaceNotes(map, effRarity, rng, occupied, w, h);

            // 12. Populate CaveMap chambers, passages, and secret doors.
            PopulateNavGraph(map, placedSecrets);

            // 13. Validate every crypt guarantee.
            valid = ValidateCrypt(map, effRarity);
            return map;
        }

        // ---------- 1. Blueprint Planning ----------

        static Blueprint PlanBlueprint(Rarity eff, Random rng)
        {
            var (minRooms, maxRooms) = CryptTuning.RoomCountBounds(eff);
            int total = rng.Next(minRooms, maxRooms + 1);
            int spineLen = SpineLengthForTotal(total);
            int branchCount = total - spineLen;

            var bp = new Blueprint
            {
                TotalMainRooms = total,
                WantLoops = eff >= Rarity.Rare
                    ? (eff == Rarity.Legendary && rng.NextDouble() < CryptTuning.SecondLoopChanceLegendary ? 2 : 1)
                    : 0,
                WantSecrets = RollSecretCount(eff, rng),
            };

            // Build main spine: Entrance -> middle rooms -> Tomb.
            int middleCount = spineLen - 2;
            var middleKinds = new CryptRoomKind[middleCount];
            for (int i = 0; i < middleCount; i++)
                middleKinds[i] = PickCombatRoomKind(rng);

            if (eff >= Rarity.Uncommon && middleCount >= 1)
            {
                // Place TrapHall early-mid on spine so Treasure / Tomb follow it.
                int trapPos = middleCount == 1 ? 0 : (middleCount == 2 ? 1 : rng.Next(1, Math.Min(3, middleCount)));
                middleKinds[trapPos] = CryptRoomKind.TrapHall;
            }

            if (eff >= Rarity.Rare && middleCount >= 2)
            {
                // Calm Antechamber right before Tomb, mirroring DungeonDirector tension pacing.
                middleKinds[middleCount - 1] = CryptRoomKind.Antechamber;
                if (middleKinds[middleCount - 2] == CryptRoomKind.Antechamber)
                    middleKinds[middleCount - 2] = PickCombatRoomKind(rng);
                // Ensure TrapHall still exists on spine.
                bool hasTrap = false;
                for (int i = 0; i < middleCount; i++)
                    if (middleKinds[i] == CryptRoomKind.TrapHall) hasTrap = true;
                if (!hasTrap)
                    middleKinds[Math.Max(0, middleCount - 2)] = CryptRoomKind.TrapHall;
            }
            else if (eff == Rarity.Uncommon && middleCount >= 3)
            {
                // Optional calm Antechamber before Tomb in larger Uncommon crypts.
                middleKinds[middleCount - 1] = CryptRoomKind.Antechamber;
            }

            if (eff == Rarity.Legendary && middleCount >= 6)
            {
                // Mid-crypt respite antechamber in large royal crypts.
                int midSafe = middleCount / 2;
                if (middleKinds[midSafe] != CryptRoomKind.TrapHall)
                    middleKinds[midSafe] = CryptRoomKind.Antechamber;
            }

            bp.Spine.Add(new RoomSpec
            {
                Kind = CryptRoomKind.Entrance,
                OnSpine = true,
                ParentIndex = -1,
                Tension = 0.0,
            });

            for (int i = 0; i < middleCount; i++)
            {
                double t = middleCount <= 1
                    ? CryptTuning.BaseTensionLow
                    : CryptTuning.BaseTensionLow + (CryptTuning.BaseTensionHigh - CryptTuning.BaseTensionLow) * i / (middleCount - 1);
                if (middleKinds[i] == CryptRoomKind.Antechamber) t = 0.0;
                bp.Spine.Add(new RoomSpec
                {
                    Kind = middleKinds[i],
                    OnSpine = true,
                    ParentIndex = i,
                    Tension = t,
                });
            }

            bp.Spine.Add(new RoomSpec
            {
                Kind = CryptRoomKind.Tomb,
                OnSpine = true,
                ParentIndex = spineLen - 2,
                Tension = CryptTuning.TombTension,
            });

            int trapSpineIdx = -1;
            for (int i = 1; i < spineLen - 1; i++)
                if (bp.Spine[i].Kind == CryptRoomKind.TrapHall) { trapSpineIdx = i; break; }

            // Eligible host spine indices for branches: avoid Entrance (0) and Tomb (spineLen - 1),
            // and avoid the final Antechamber when earlier spine rooms exist so Tomb stays farthest.
            int maxBranchHost = spineLen - 2;
            if (maxBranchHost >= 2 && bp.Spine[maxBranchHost].Kind == CryptRoomKind.Antechamber)
                maxBranchHost--;
            int minBranchHost = 1;

            int NextHost() => minBranchHost >= maxBranchHost
                ? minBranchHost
                : rng.Next(minBranchHost, maxBranchHost + 1);

            int HostAfterOrAtTrap()
            {
                if (trapSpineIdx < 0) return NextHost();
                int lo = trapSpineIdx;
                int hi = Math.Max(lo, maxBranchHost);
                return rng.Next(lo, hi + 1);
            }

            // Build required and filler branches by rarity.
            var branchSpecs = new List<RoomSpec>();

            if (eff == Rarity.Common)
            {
                for (int b = 0; b < branchCount; b++)
                {
                    var kind = rng.NextDouble() < CryptTuning.CommonTreasureBranchChance ? CryptRoomKind.Treasure : PickCombatRoomKind(rng);
                    branchSpecs.Add(new RoomSpec { Kind = kind, ParentIndex = NextHost(), Tension = CryptTuning.BaseTensionLow });
                }
            }
            else if (eff == Rarity.Uncommon)
            {
                // Treasure attached at or after TrapHall guarantees a trap followed later by a chest.
                branchSpecs.Add(new RoomSpec
                {
                    Kind = CryptRoomKind.Treasure,
                    ParentIndex = HostAfterOrAtTrap(),
                    Tension = CryptTuning.BaseTensionLow,
                });
                for (int b = 1; b < branchCount; b++)
                {
                    var kind = b == 1 ? PickCombatRoomKind(rng) : CryptRoomKind.Antechamber;
                    branchSpecs.Add(new RoomSpec { Kind = kind, ParentIndex = NextHost(), Tension = CryptTuning.BaseTensionLow });
                }
            }
            else if (eff == Rarity.Rare)
            {
                // One SealedChamber with 1 Guardian, one Treasure, rest unguarded combat rooms (great loop anchors).
                branchSpecs.Add(new RoomSpec
                {
                    Kind = CryptRoomKind.SealedChamber,
                    Guarded = true,
                    ParentIndex = NextHost(),
                    Tension = CryptTuning.SealedChamberTension,
                });
                branchSpecs.Add(new RoomSpec
                {
                    Kind = CryptRoomKind.Treasure,
                    ParentIndex = HostAfterOrAtTrap(),
                    Tension = CryptTuning.BaseTensionLow,
                });
                for (int b = branchSpecs.Count; b < branchCount; b++)
                {
                    branchSpecs.Add(new RoomSpec
                    {
                        Kind = PickCombatRoomKind(rng),
                        ParentIndex = minBranchHost,
                        Tension = CryptTuning.BaseTensionHigh * CryptTuning.RareBranchTensionFactor,
                    });
                }
            }
            else if (eff == Rarity.Epic)
            {
                // Two Guardians: one guards SealedChamber, second guards either a 2nd SealedChamber or a guarded Treasure.
                bool twoSealed = branchCount >= 4 && rng.NextDouble() < CryptTuning.EpicTwoSealedChambersChance;
                branchSpecs.Add(new RoomSpec
                {
                    Kind = CryptRoomKind.SealedChamber,
                    Guarded = true,
                    ParentIndex = NextHost(),
                    Tension = CryptTuning.SealedChamberTension,
                });
                if (twoSealed)
                {
                    branchSpecs.Add(new RoomSpec
                    {
                        Kind = CryptRoomKind.SealedChamber,
                        Guarded = true,
                        ParentIndex = NextHost(),
                        Tension = CryptTuning.SealedChamberTension,
                    });
                    branchSpecs.Add(new RoomSpec
                    {
                        Kind = CryptRoomKind.Treasure,
                        ParentIndex = HostAfterOrAtTrap(),
                        Tension = CryptTuning.BaseTensionLow,
                    });
                }
                else
                {
                    branchSpecs.Add(new RoomSpec
                    {
                        Kind = CryptRoomKind.Treasure,
                        Guarded = true,
                        ParentIndex = HostAfterOrAtTrap(),
                        Tension = CryptTuning.SealedChamberTension,
                    });
                }
                for (int b = branchSpecs.Count; b < branchCount; b++)
                {
                    branchSpecs.Add(new RoomSpec
                    {
                        Kind = PickCombatRoomKind(rng),
                        ParentIndex = NextHost(),
                        Tension = CryptTuning.BaseTensionHigh * CryptTuning.EpicBranchTensionFactor,
                    });
                }
            }
            else // Legendary (and Mythic)
            {
                int wantGuardians = total >= CryptTuning.LegendaryThreeGuardianRoomThreshold
                    ? rng.Next(CryptTuning.LegendaryMinGuardians, CryptTuning.LegendaryMaxGuardians + 1)
                    : CryptTuning.LegendaryMinGuardians;

                branchSpecs.Add(new RoomSpec
                {
                    Kind = CryptRoomKind.SealedChamber,
                    Guarded = true,
                    ParentIndex = NextHost(),
                    Tension = CryptTuning.SealedChamberTension,
                });
                branchSpecs.Add(new RoomSpec
                {
                    Kind = CryptRoomKind.Treasure,
                    Guarded = true,
                    ParentIndex = HostAfterOrAtTrap(),
                    Tension = CryptTuning.SealedChamberTension,
                });
                if (wantGuardians >= 3 && branchSpecs.Count < branchCount - 1)
                {
                    branchSpecs.Add(new RoomSpec
                    {
                        Kind = CryptRoomKind.SealedChamber,
                        Guarded = true,
                        ParentIndex = NextHost(),
                        Tension = CryptTuning.SealedChamberTension,
                    });
                }
                // Extra unguarded Treasure or TrapHall + combat branches for loops.
                if (branchSpecs.Count < branchCount)
                {
                    branchSpecs.Add(new RoomSpec
                    {
                        Kind = CryptRoomKind.Treasure,
                        ParentIndex = HostAfterOrAtTrap(),
                        Tension = CryptTuning.BaseTensionLow,
                    });
                }
                for (int b = branchSpecs.Count; b < branchCount; b++)
                {
                    var kind = (b == branchCount - 1 && rng.NextDouble() < CryptTuning.LegendaryExtraTrapHallChance)
                        ? CryptRoomKind.TrapHall
                        : PickCombatRoomKind(rng);
                    branchSpecs.Add(new RoomSpec
                    {
                        Kind = kind,
                        ParentIndex = NextHost(),
                        Tension = CryptTuning.BaseTensionHigh * CryptTuning.LegendaryBranchTensionFactor,
                    });
                }
            }

            // Place unguarded branches first so loop anchors get prime adjacent space, then guarded vaults.
            for (int i = 0; i < branchSpecs.Count; i++)
                if (!branchSpecs[i].Guarded) bp.Branches.Add(branchSpecs[i]);
            for (int i = 0; i < branchSpecs.Count; i++)
                if (branchSpecs[i].Guarded) bp.Branches.Add(branchSpecs[i]);

            return bp;
        }

        static int SpineLengthForTotal(int total)
        {
            switch (total)
            {
                case 4: return CryptTuning.SpineLengthAt4;
                case 5: return CryptTuning.SpineLengthAt5;
                case 6: return CryptTuning.SpineLengthAt6;
                case 7: return CryptTuning.SpineLengthAt7;
                case 8: return CryptTuning.SpineLengthAt8;
                case 9: return CryptTuning.SpineLengthAt9;
                case 10: return CryptTuning.SpineLengthAt10;
                case 11: return CryptTuning.SpineLengthAt11;
                case 12: return CryptTuning.SpineLengthAt12;
                case 13: return CryptTuning.SpineLengthAt13;
                case 14: return CryptTuning.SpineLengthAt14;
                default: return CryptTuning.SpineLengthAt15;
            }
        }

        static int RollSecretCount(Rarity eff, Random rng)
        {
            switch (eff)
            {
                case Rarity.Common:
                case Rarity.Uncommon:
                    return 0;
                case Rarity.Rare:
                    return rng.NextDouble() < CryptTuning.RareOptionalSecretChance ? 1 : 0;
                case Rarity.Epic:
                    return rng.NextDouble() < CryptTuning.ExtraSecretChance ? CryptTuning.EpicMaxSecrets : CryptTuning.EpicMinSecrets;
                default:
                    return rng.NextDouble() < CryptTuning.ExtraSecretChance ? CryptTuning.LegendaryMaxSecrets : CryptTuning.LegendaryMinSecrets;
            }
        }

        static CryptRoomKind PickCombatRoomKind(Random rng) =>
            rng.Next(2) == 0 ? CryptRoomKind.Niches : CryptRoomKind.Ossuary;

        // ---------- 2. 2D Architectural Layout Placement ----------

        static bool PlaceLayout(Blueprint bp, Rarity effRarity, Random rng,
            List<PlacedRoom> rooms, List<PlacedCorridor> corridors, List<PlacedSecretDoor> secretDoors, out bool hasLoop)
        {
            hasLoop = false;

            // Place Entrance at origin.
            var (entW, entD) = RollRoomSize(CryptRoomKind.Entrance, effRarity, 0, rng);
            var entrance = new PlacedRoom
            {
                Id = 0,
                Kind = CryptRoomKind.Entrance,
                Style = CryptRoomStyle.Plain,
                Bounds = new Rect(0, entW - 1, 0, entD - 1),
                OnSpine = true,
                DeadEnd = false,
                Tension = 0.0,
            };
            rooms.Add(entrance);

            // Pick a seeded initial heading among all 4 cardinal directions so crypts vary freely in orientation.
            int currentDir = rng.Next(4);

            // Place main spine rooms.
            for (int i = 1; i < bp.Spine.Count; i++)
            {
                var spec = bp.Spine[i];
                var parent = rooms[i - 1];
                bool isTomb = spec.Kind == CryptRoomKind.Tomb;

                if (!TryPlaceAttachedRoom(parent, spec, effRarity, rng, rooms, corridors,
                    ref currentDir, isSpine: true, isTomb: isTomb, bp.TotalMainRooms == 4, out var placed, out var cor))
                {
                    return false;
                }

                rooms.Add(placed);
                corridors.Add(cor);
            }

            // Place side branches off spine host rooms.
            for (int b = 0; b < bp.Branches.Count; b++)
            {
                var spec = bp.Branches[b];
                var host = rooms[spec.ParentIndex];
                int dummyDir = rng.Next(4);

                if (!TryPlaceAttachedRoom(host, spec, effRarity, rng, rooms, corridors,
                    ref dummyDir, isSpine: false, isTomb: false, bp.TotalMainRooms == 4, out var placed, out var cor))
                {
                    // Fallback: try other eligible spine rooms if the chosen host is crowded.
                    bool ok = false;
                    int maxHost = Math.Max(1, bp.Spine.Count - 2);
                    if (maxHost >= 2 && rooms[maxHost].Kind == CryptRoomKind.Antechamber) maxHost--;
                    for (int alt = 1; alt <= maxHost && !ok; alt++)
                    {
                        if (alt == spec.ParentIndex) continue;
                        if (TryPlaceAttachedRoom(rooms[alt], spec, effRarity, rng, rooms, corridors,
                            ref dummyDir, isSpine: false, isTomb: false, bp.TotalMainRooms == 4, out placed, out cor))
                        {
                            ok = true;
                        }
                    }
                    if (!ok) return false;
                }

                placed.DeadEnd = true;
                rooms.Add(placed);
                corridors.Add(cor);
            }

            // Add loop corridor(s) when required (Rare, Epic, Legendary).
            int loopsAdded = 0;
            for (int l = 0; l < bp.WantLoops; l++)
            {
                if (TryAddLoopCorridor(rooms, corridors, rng))
                {
                    loopsAdded++;
                    hasLoop = true;
                }
            }
            if (effRarity >= Rarity.Rare && loopsAdded == 0)
                return false;

            // Update DeadEnd flags from actual corridor degrees.
            var degree = new int[rooms.Count];
            for (int i = 0; i < corridors.Count; i++)
            {
                degree[corridors[i].FromRoomId]++;
                degree[corridors[i].ToRoomId]++;
            }
            for (int i = 0; i < rooms.Count; i++)
                rooms[i].DeadEnd = degree[i] <= 1;

            // Place secret room(s) behind CaveSecretDoors.
            var hostedSecret = new HashSet<int>();
            int secretsPlaced = 0;
            for (int s = 0; s < bp.WantSecrets; s++)
            {
                if (TryPlaceSecretRoom(rooms, corridors, secretDoors, hostedSecret, rng))
                    secretsPlaced++;
            }
            if (effRarity >= Rarity.Epic && secretsPlaced == 0)
                return false;

            return true;
        }

        static bool TryPlaceAttachedRoom(PlacedRoom parent, RoomSpec spec, Rarity effRarity, Random rng,
            List<PlacedRoom> rooms, List<PlacedCorridor> corridors, ref int currentDir,
            bool isSpine, bool isTomb, bool isSmallCommon,
            out PlacedRoom bestRoom, out PlacedCorridor bestCorridor)
        {
            bestRoom = null;
            bestCorridor = null;
            int bestDir = currentDir;
            int bestScore = int.MinValue;
            int neededSamples = isTomb ? CryptTuning.TombCandidateSamples : 1;
            int validFound = 0;

            var ent = rooms[0].Bounds;
            var dirOrder = BuildDirectionOrder(currentDir, parent.Bounds, ent, isSpine, rng);

            for (int attempt = 0; attempt < CryptTuning.PlacementCandidatesPerRoom && validFound < neededSamples; attempt++)
            {
                int dir = dirOrder[attempt % dirOrder.Length];
                var (dx, dz) = Dir4[dir];
                var (rw, rd) = RollRoomSize(spec.Kind, effRarity, dir, rng);

                int parentFaceSpan = (dx != 0) ? parent.Bounds.Depth : parent.Bounds.Width;
                int childFaceSpan = (dx != 0) ? rd : rw;
                int cw = (parentFaceSpan >= CryptTuning.MinSpanForWideCorridor
                    && childFaceSpan >= CryptTuning.MinSpanForWideCorridor
                    && rng.NextDouble() < CryptTuning.WideCorridorChance)
                    ? CryptTuning.CorridorWideWidth
                    : CryptTuning.CorridorNarrowWidth;

                int minLen, maxLen;
                if (isTomb)
                {
                    minLen = CryptTuning.TombCorridorMinLength;
                    maxLen = CryptTuning.TombCorridorMaxLength;
                }
                else if (!isSpine)
                {
                    minLen = isSmallCommon ? CryptTuning.Common4BranchMinLength : CryptTuning.BranchMinCorridorLength;
                    maxLen = isSmallCommon ? CryptTuning.Common4BranchMaxLength : CryptTuning.BranchMaxCorridorLength;
                }
                else
                {
                    minLen = CryptTuning.MinCorridorLength;
                    maxLen = CryptTuning.MaxCorridorLength;
                }

                int len = rng.Next(minLen, maxLen + 1);
                bool dogleg = len >= CryptTuning.DoglegMinLength && rng.NextDouble() < CryptTuning.DoglegChance;
                int offset = 0;
                if (dogleg)
                {
                    int mag = rng.Next(CryptTuning.DoglegOffsetMin, CryptTuning.DoglegOffsetMax + 1);
                    offset = rng.Next(2) == 0 ? mag : -mag;
                }

                if (!BuildAttachedGeometry(parent.Bounds, dx, dz, rw, rd, cw, len, offset, rng,
                    out var childRect, out var segs, out var doorA, out var doorB))
                {
                    continue;
                }

                if (Math.Abs(childRect.CenterX) > CryptTuning.MaxLayoutExtent || Math.Abs(childRect.CenterZ) > CryptTuning.MaxLayoutExtent)
                    continue;

                if (!CanPlaceRoom(childRect, rooms, corridors))
                    continue;

                if (!CanAddCorridor(segs, parent.Id, -1, childRect, rooms, corridors))
                    continue;

                int distFromEnt = Math.Abs(childRect.CenterX - ent.CenterX) + Math.Abs(childRect.CenterZ - ent.CenterZ);
                int score = isTomb ? distFromEnt : (isSpine ? distFromEnt : -distFromEnt);

                if (validFound == 0 || score > bestScore)
                {
                    bestScore = score;
                    bestDir = dir;
                    var doorAnchor = doorB[doorB.Count / 2];
                    bestRoom = new PlacedRoom
                    {
                        Id = rooms.Count,
                        Kind = spec.Kind,
                        Style = RollRoomStyle(spec.Kind, rw, rd, rng),
                        Bounds = childRect,
                        OnSpine = isSpine,
                        DeadEnd = !isSpine,
                        Guarded = spec.Guarded,
                        EntryDoorX = doorAnchor.X,
                        EntryDoorZ = doorAnchor.Z,
                        EntryDirX = dx,
                        EntryDirZ = dz,
                        Tension = spec.Tension,
                    };
                    bestCorridor = new PlacedCorridor
                    {
                        Id = corridors.Count,
                        FromRoomId = parent.Id,
                        ToRoomId = rooms.Count,
                        Width = cw,
                        OnSpine = isSpine,
                        IsLoop = false,
                        IntoBDirX = dx,
                        IntoBDirZ = dz,
                    };
                    bestCorridor.Segs.AddRange(segs);
                    bestCorridor.DoorA.AddRange(doorA);
                    bestCorridor.DoorB.AddRange(doorB);
                }
                validFound++;
            }

            if (bestRoom != null)
            {
                currentDir = bestDir;
                return true;
            }
            return false;
        }

        static int[] BuildDirectionOrder(int currentDir, Rect parent, Rect entrance, bool isSpine, Random rng)
        {
            if (!isSpine)
            {
                var all = new[] { 0, 1, 2, 3 };
                Shuffle(all, rng);
                return all;
            }

            int opposite = (currentDir + 2) % 4;
            int left = (currentDir + 3) % 4;
            int right = (currentDir + 1) % 4;

            var candidates = new List<(int dir, double weight)>(3);
            int[] dirs = { currentDir, left, right };
            double[] baseW = { CryptTuning.TurnStraightWeight, CryptTuning.TurnSideWeight, CryptTuning.TurnSideWeight };

            int vx = parent.CenterX - entrance.CenterX;
            int vz = parent.CenterZ - entrance.CenterZ;

            for (int i = 0; i < dirs.Length; i++)
            {
                int d = dirs[i];
                var (dx, dz) = Dir4[d];
                double w = baseW[i];
                if (vx * dx + vz * dz >= 0) w *= CryptTuning.PreferOutwardBonus;
                candidates.Add((d, w * (CryptTuning.DirectionJitterBase + rng.NextDouble())));
            }
            candidates.Sort((a, b) => b.weight != a.weight ? b.weight.CompareTo(a.weight) : a.dir.CompareTo(b.dir)); // fixed tie-break

            return new[] { candidates[0].dir, candidates[1].dir, candidates[2].dir, opposite };
        }

        static bool BuildAttachedGeometry(Rect parent, int dx, int dz, int rw, int rd, int cw, int len, int offset, Random rng,
            out Rect child, out List<Rect> segs, out List<(int X, int Z)> doorA, out List<(int X, int Z)> doorB)
        {
            segs = new List<Rect>();
            doorA = new List<(int X, int Z)>();
            doorB = new List<(int X, int Z)>();
            child = default;

            if (dz != 0) // North (+1) or South (-1)
            {
                int axLo = parent.MinX + 1;
                int axHi = parent.MaxX - cw;
                if (axLo > axHi) return false;
                int cx0 = rng.Next(axLo, axHi + 1);
                int cx1 = cx0 + offset;

                int zStart = dz > 0 ? parent.MaxZ + 1 : parent.MinZ - 1;
                int zEnd = dz > 0 ? parent.MaxZ + len : parent.MinZ - len;

                if (offset == 0)
                {
                    segs.Add(new Rect(cx0, cx0 + cw - 1, Math.Min(zStart, zEnd), Math.Max(zStart, zEnd)));
                }
                else
                {
                    int l1 = Math.Max(cw + 1, len / 2);
                    if (len - l1 < 2) return false;
                    int zMid = dz > 0 ? parent.MaxZ + l1 : parent.MinZ - l1;
                    int zTurnLo = dz > 0 ? zMid - cw + 1 : zMid;
                    int zTurnHi = dz > 0 ? zMid : zMid + cw - 1;

                    segs.Add(new Rect(cx0, cx0 + cw - 1, Math.Min(zStart, zMid), Math.Max(zStart, zMid)));
                    segs.Add(new Rect(Math.Min(cx0, cx1), Math.Max(cx0, cx1) + cw - 1, zTurnLo, zTurnHi));
                    int zNext = dz > 0 ? zMid + 1 : zMid - 1;
                    segs.Add(new Rect(cx1, cx1 + cw - 1, Math.Min(zNext, zEnd), Math.Max(zNext, zEnd)));
                }

                int childMinXLo = cx1 + cw - rw + 1;
                int childMinXHi = cx1 - 1;
                if (childMinXLo > childMinXHi) return false;
                int cMinX = rng.Next(childMinXLo, childMinXHi + 1);
                int cMinZ = dz > 0 ? zEnd + 1 : zEnd - rd;
                child = new Rect(cMinX, cMinX + rw - 1, cMinZ, cMinZ + rd - 1);

                for (int k = 0; k < cw; k++)
                {
                    doorA.Add((cx0 + k, zStart));
                    doorB.Add((cx1 + k, zEnd));
                }
                return true;
            }
            else // East (+1) or West (-1)
            {
                int azLo = parent.MinZ + 1;
                int azHi = parent.MaxZ - cw;
                if (azLo > azHi) return false;
                int cz0 = rng.Next(azLo, azHi + 1);
                int cz1 = cz0 + offset;

                int xStart = dx > 0 ? parent.MaxX + 1 : parent.MinX - 1;
                int xEnd = dx > 0 ? parent.MaxX + len : parent.MinX - len;

                if (offset == 0)
                {
                    segs.Add(new Rect(Math.Min(xStart, xEnd), Math.Max(xStart, xEnd), cz0, cz0 + cw - 1));
                }
                else
                {
                    int l1 = Math.Max(cw + 1, len / 2);
                    if (len - l1 < 2) return false;
                    int xMid = dx > 0 ? parent.MaxX + l1 : parent.MinX - l1;
                    int xTurnLo = dx > 0 ? xMid - cw + 1 : xMid;
                    int xTurnHi = dx > 0 ? xMid : xMid + cw - 1;

                    segs.Add(new Rect(Math.Min(xStart, xMid), Math.Max(xStart, xMid), cz0, cz0 + cw - 1));
                    segs.Add(new Rect(xTurnLo, xTurnHi, Math.Min(cz0, cz1), Math.Max(cz0, cz1) + cw - 1));
                    int xNext = dx > 0 ? xMid + 1 : xMid - 1;
                    segs.Add(new Rect(Math.Min(xNext, xEnd), Math.Max(xNext, xEnd), cz1, cz1 + cw - 1));
                }

                int childMinZLo = cz1 + cw - rd + 1;
                int childMinZHi = cz1 - 1;
                if (childMinZLo > childMinZHi) return false;
                int cMinZ = rng.Next(childMinZLo, childMinZHi + 1);
                int cMinX = dx > 0 ? xEnd + 1 : xEnd - rw;
                child = new Rect(cMinX, cMinX + rw - 1, cMinZ, cMinZ + rd - 1);

                for (int k = 0; k < cw; k++)
                {
                    doorA.Add((xStart, cz0 + k));
                    doorB.Add((xEnd, cz1 + k));
                }
                return true;
            }
        }

        static bool TryAddLoopCorridor(List<PlacedRoom> rooms, List<PlacedCorridor> corridors, Random rng)
        {
            int n = rooms.Count;
            var adj = new List<int>[n];
            for (int i = 0; i < n; i++) adj[i] = new List<int>();
            for (int i = 0; i < corridors.Count; i++)
            {
                adj[corridors[i].FromRoomId].Add(corridors[i].ToRoomId);
                adj[corridors[i].ToRoomId].Add(corridors[i].FromRoomId);
            }

            // Collect eligible room pairs (never Entrance, Tomb, Guarded, or Secret) within a local loop hop window.
            var pairs = new List<(int a, int b, double score)>();
            for (int i = 0; i < n; i++)
            {
                if (!IsLoopEligible(rooms[i])) continue;
                var hops = RoomHopsFrom(i, adj);
                for (int j = i + 1; j < n; j++)
                {
                    if (!IsLoopEligible(rooms[j])) continue;
                    if (hops[j] < CryptTuning.LoopMinGraphHops || hops[j] > CryptTuning.LoopMaxGraphHops) continue;
                    int dx = rooms[i].Bounds.CenterX - rooms[j].Bounds.CenterX;
                    int dz = rooms[i].Bounds.CenterZ - rooms[j].Bounds.CenterZ;
                    double dist = Math.Sqrt(dx * dx + dz * dz);
                    pairs.Add((i, j, dist + rng.NextDouble() * CryptTuning.LoopPairJitter));
                }
            }

            pairs.Sort((p1, p2) => p1.score != p2.score ? p1.score.CompareTo(p2.score) : p1.a != p2.a ? p1.a.CompareTo(p2.a) : p1.b.CompareTo(p2.b)); // fixed tie-break

            for (int p = 0; p < pairs.Count; p++)
            {
                var roomA = rooms[pairs[p].a];
                var roomB = rooms[pairs[p].b];
                if (TryBuildLoopBetween(roomA, roomB, rooms, corridors, rng, out var loopCor))
                {
                    corridors.Add(loopCor);
                    return true;
                }
            }
            return false;
        }

        static bool IsLoopEligible(PlacedRoom r) =>
            !r.Secret && !r.Guarded && r.Kind != CryptRoomKind.Entrance && r.Kind != CryptRoomKind.Tomb;

        static int[] RoomHopsFrom(int start, List<int>[] adj)
        {
            var dist = new int[adj.Length];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            var q = new Queue<int>();
            dist[start] = 0;
            q.Enqueue(start);
            while (q.Count > 0)
            {
                int u = q.Dequeue();
                var list = adj[u];
                for (int i = 0; i < list.Count; i++)
                {
                    int v = list[i];
                    if (dist[v] >= 0) continue;
                    dist[v] = dist[u] + 1;
                    q.Enqueue(v);
                }
            }
            return dist;
        }

        static bool TryBuildLoopBetween(PlacedRoom roomA, PlacedRoom roomB,
            List<PlacedRoom> rooms, List<PlacedCorridor> corridors, Random rng, out PlacedCorridor loop)
        {
            loop = null;
            int cw = CryptTuning.CorridorNarrowWidth;
            var a = roomA.Bounds;
            var b = roomB.Bounds;

            // 1. Straight vertical or horizontal corridor if faces overlap.
            int ovXLo = Math.Max(a.MinX + 1, b.MinX + 1);
            int ovXHi = Math.Min(a.MaxX - cw, b.MaxX - cw);
            if (ovXLo <= ovXHi && (a.MaxZ + 2 <= b.MinZ || b.MaxZ + 2 <= a.MinZ))
            {
                int cx = (ovXLo + ovXHi) / 2;
                bool aBelow = a.MaxZ < b.MinZ;
                int z0 = aBelow ? a.MaxZ + 1 : b.MaxZ + 1;
                int z1 = aBelow ? b.MinZ - 1 : a.MinZ - 1;
                var segs = new List<Rect> { new Rect(cx, cx + cw - 1, z0, z1) };
                if (CanAddCorridor(segs, roomA.Id, roomB.Id, null, rooms, corridors))
                {
                    loop = MakeLoopCorridor(corridors.Count, roomA.Id, roomB.Id, cw, segs,
                        SliceH(cx, cw, aBelow ? z0 : z1), SliceH(cx, cw, aBelow ? z1 : z0), 0, aBelow ? 1 : -1);
                    return true;
                }
            }

            int ovZLo = Math.Max(a.MinZ + 1, b.MinZ + 1);
            int ovZHi = Math.Min(a.MaxZ - cw, b.MaxZ - cw);
            if (ovZLo <= ovZHi && (a.MaxX + 2 <= b.MinX || b.MaxX + 2 <= a.MinX))
            {
                int cz = (ovZLo + ovZHi) / 2;
                bool aLeft = a.MaxX < b.MinX;
                int x0 = aLeft ? a.MaxX + 1 : b.MaxX + 1;
                int x1 = aLeft ? b.MinX - 1 : a.MinX - 1;
                var segs = new List<Rect> { new Rect(x0, x1, cz, cz + cw - 1) };
                if (CanAddCorridor(segs, roomA.Id, roomB.Id, null, rooms, corridors))
                {
                    loop = MakeLoopCorridor(corridors.Count, roomA.Id, roomB.Id, cw, segs,
                        SliceV(aLeft ? x0 : x1, cz, cw), SliceV(aLeft ? x1 : x0, cz, cw), aLeft ? 1 : -1, 0);
                    return true;
                }
            }

            // 2. Two-segment L-corridors (both H-then-V and V-then-H).
            int[] azAnchors = SampleAnchors(a.MinZ + 1, a.MaxZ - cw);
            int[] bxAnchors = SampleAnchors(b.MinX + 1, b.MaxX - cw);
            for (int ia = 0; ia < azAnchors.Length; ia++)
            {
                int az = azAnchors[ia];
                for (int ib = 0; ib < bxAnchors.Length; ib++)
                {
                    int bx = bxAnchors[ib];
                    // Leave A horizontally (East or West), turn vertically into B (North or South).
                    for (int hDir = -1; hDir <= 1; hDir += 2)
                    {
                        bool hOk = hDir > 0 ? bx >= a.MaxX + 2 : bx + cw - 1 <= a.MinX - 2;
                        if (!hOk) continue;
                        for (int vDir = -1; vDir <= 1; vDir += 2)
                        {
                            bool vOk = vDir > 0 ? az + cw - 1 <= b.MinZ - 2 : az >= b.MaxZ + 2;
                            if (!vOk) continue;

                            var seg1 = hDir > 0
                                ? new Rect(a.MaxX + 1, bx + cw - 1, az, az + cw - 1)
                                : new Rect(bx, a.MinX - 1, az, az + cw - 1);
                            var seg2 = vDir > 0
                                ? new Rect(bx, bx + cw - 1, az, b.MinZ - 1)
                                : new Rect(bx, bx + cw - 1, b.MaxZ + 1, az + cw - 1);
                            var segs = new List<Rect> { seg1, seg2 };

                            if (CanAddCorridor(segs, roomA.Id, roomB.Id, null, rooms, corridors))
                            {
                                var doorA = SliceV(hDir > 0 ? a.MaxX + 1 : a.MinX - 1, az, cw);
                                var doorB = SliceH(bx, cw, vDir > 0 ? b.MinZ - 1 : b.MaxZ + 1);
                                loop = MakeLoopCorridor(corridors.Count, roomA.Id, roomB.Id, cw, segs, doorA, doorB, 0, vDir);
                                return true;
                            }
                        }
                    }
                }
            }

            int[] axAnchors = SampleAnchors(a.MinX + 1, a.MaxX - cw);
            int[] bzAnchors = SampleAnchors(b.MinZ + 1, b.MaxZ - cw);
            for (int ia = 0; ia < axAnchors.Length; ia++)
            {
                int ax = axAnchors[ia];
                for (int ib = 0; ib < bzAnchors.Length; ib++)
                {
                    int bz = bzAnchors[ib];
                    // Leave A vertically (North or South), turn horizontally into B (East or West).
                    for (int vDir = -1; vDir <= 1; vDir += 2)
                    {
                        bool vOk = vDir > 0 ? bz >= a.MaxZ + 2 : bz + cw - 1 <= a.MinZ - 2;
                        if (!vOk) continue;
                        for (int hDir = -1; hDir <= 1; hDir += 2)
                        {
                            bool hOk = hDir > 0 ? ax + cw - 1 <= b.MinX - 2 : ax >= b.MaxX + 2;
                            if (!hOk) continue;

                            var seg1 = vDir > 0
                                ? new Rect(ax, ax + cw - 1, a.MaxZ + 1, bz + cw - 1)
                                : new Rect(ax, ax + cw - 1, bz, a.MinZ - 1);
                            var seg2 = hDir > 0
                                ? new Rect(ax, b.MinX - 1, bz, bz + cw - 1)
                                : new Rect(b.MaxX + 1, ax + cw - 1, bz, bz + cw - 1);
                            var segs = new List<Rect> { seg1, seg2 };

                            if (CanAddCorridor(segs, roomA.Id, roomB.Id, null, rooms, corridors))
                            {
                                var doorA = SliceH(ax, cw, vDir > 0 ? a.MaxZ + 1 : a.MinZ - 1);
                                var doorB = SliceV(hDir > 0 ? b.MinX - 1 : b.MaxX + 1, bz, cw);
                                loop = MakeLoopCorridor(corridors.Count, roomA.Id, roomB.Id, cw, segs, doorA, doorB, hDir, 0);
                                return true;
                            }
                        }
                    }
                }
            }

            // 3. Three-segment U-shaped bypass corridors around either side.
            int azMid = (a.MinZ + 1 + a.MaxZ - cw) / 2;
            int bzMid = (b.MinZ + 1 + b.MaxZ - cw) / 2;
            if (Math.Abs(azMid - bzMid) >= cw + 2)
            {
                for (int stepIdx = 0; stepIdx < CryptTuning.LoopBypassSteps.Length; stepIdx++)
                {
                    int step = CryptTuning.LoopBypassSteps[stepIdx];
                    // East bypass
                    int turnXEast = Math.Max(a.MaxX, b.MaxX) + step;
                    var eastSegs = new List<Rect>
                    {
                        new Rect(a.MaxX + 1, turnXEast + cw - 1, azMid, azMid + cw - 1),
                        new Rect(turnXEast, turnXEast + cw - 1, Math.Min(azMid, bzMid), Math.Max(azMid, bzMid) + cw - 1),
                        new Rect(b.MaxX + 1, turnXEast + cw - 1, bzMid, bzMid + cw - 1),
                    };
                    if (CanAddCorridor(eastSegs, roomA.Id, roomB.Id, null, rooms, corridors))
                    {
                        loop = MakeLoopCorridor(corridors.Count, roomA.Id, roomB.Id, cw, eastSegs,
                            SliceV(a.MaxX + 1, azMid, cw), SliceV(b.MaxX + 1, bzMid, cw), -1, 0);
                        return true;
                    }
                    // West bypass
                    int turnXWest = Math.Min(a.MinX, b.MinX) - step - cw + 1;
                    var westSegs = new List<Rect>
                    {
                        new Rect(turnXWest, a.MinX - 1, azMid, azMid + cw - 1),
                        new Rect(turnXWest, turnXWest + cw - 1, Math.Min(azMid, bzMid), Math.Max(azMid, bzMid) + cw - 1),
                        new Rect(turnXWest, b.MinX - 1, bzMid, bzMid + cw - 1),
                    };
                    if (CanAddCorridor(westSegs, roomA.Id, roomB.Id, null, rooms, corridors))
                    {
                        loop = MakeLoopCorridor(corridors.Count, roomA.Id, roomB.Id, cw, westSegs,
                            SliceV(a.MinX - 1, azMid, cw), SliceV(b.MinX - 1, bzMid, cw), 1, 0);
                        return true;
                    }
                }
            }

            int axMid = (a.MinX + 1 + a.MaxX - cw) / 2;
            int bxMid = (b.MinX + 1 + b.MaxX - cw) / 2;
            if (Math.Abs(axMid - bxMid) >= cw + 2)
            {
                for (int stepIdx = 0; stepIdx < CryptTuning.LoopBypassSteps.Length; stepIdx++)
                {
                    int step = CryptTuning.LoopBypassSteps[stepIdx];
                    // North bypass
                    int turnZNorth = Math.Max(a.MaxZ, b.MaxZ) + step;
                    var northSegs = new List<Rect>
                    {
                        new Rect(axMid, axMid + cw - 1, a.MaxZ + 1, turnZNorth + cw - 1),
                        new Rect(Math.Min(axMid, bxMid), Math.Max(axMid, bxMid) + cw - 1, turnZNorth, turnZNorth + cw - 1),
                        new Rect(bxMid, bxMid + cw - 1, b.MaxZ + 1, turnZNorth + cw - 1),
                    };
                    if (CanAddCorridor(northSegs, roomA.Id, roomB.Id, null, rooms, corridors))
                    {
                        loop = MakeLoopCorridor(corridors.Count, roomA.Id, roomB.Id, cw, northSegs,
                            SliceH(axMid, cw, a.MaxZ + 1), SliceH(bxMid, cw, b.MaxZ + 1), 0, -1);
                        return true;
                    }
                    // South bypass
                    int turnZSouth = Math.Min(a.MinZ, b.MinZ) - step - cw + 1;
                    var southSegs = new List<Rect>
                    {
                        new Rect(axMid, axMid + cw - 1, turnZSouth, a.MinZ - 1),
                        new Rect(Math.Min(axMid, bxMid), Math.Max(axMid, bxMid) + cw - 1, turnZSouth, turnZSouth + cw - 1),
                        new Rect(bxMid, bxMid + cw - 1, turnZSouth, b.MinZ - 1),
                    };
                    if (CanAddCorridor(southSegs, roomA.Id, roomB.Id, null, rooms, corridors))
                    {
                        loop = MakeLoopCorridor(corridors.Count, roomA.Id, roomB.Id, cw, southSegs,
                            SliceH(axMid, cw, a.MinZ - 1), SliceH(bxMid, cw, b.MinZ - 1), 0, 1);
                        return true;
                    }
                }
            }

            return false;
        }

        static bool TryPlaceSecretRoom(List<PlacedRoom> rooms, List<PlacedCorridor> corridors,
            List<PlacedSecretDoor> secretDoors, HashSet<int> hostedSecret, Random rng)
        {
            var hostIndices = new List<int>();
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i];
                if (r.Secret || r.Guarded || r.Kind == CryptRoomKind.Entrance || r.Kind == CryptRoomKind.Tomb) continue;
                if (hostedSecret.Contains(r.Id)) continue;
                hostIndices.Add(i);
            }
            Shuffle(hostIndices, rng);

            int sw = rng.Next(CryptTuning.SecretMinSpan, CryptTuning.SecretMaxSpan + 1);
            int sd = rng.Next(CryptTuning.SecretMinSpan, CryptTuning.SecretMaxSpan + 1);
            int wallT = CryptTuning.SecretWallThickness;
            int doorW = CryptTuning.SecretDoorWidth;

            for (int hIdx = 0; hIdx < hostIndices.Count; hIdx++)
            {
                var host = rooms[hostIndices[hIdx]];
                var dirs = new[] { 0, 1, 2, 3 };
                Shuffle(dirs, rng);

                for (int d = 0; d < dirs.Length; d++)
                {
                    var (dx, dz) = Dir4[dirs[d]];
                    Rect sRect;
                    Rect doorRect;
                    (int X, int Z) hintCell;

                    if (dz != 0)
                    {
                        int xLo = host.Bounds.MinX + 1;
                        int xHi = host.Bounds.MaxX - doorW;
                        if (xLo > xHi) continue;
                        int doorX = rng.Next(xLo, xHi + 1);
                        int sMinXLo = doorX + doorW - sw + 1;
                        int sMinXHi = doorX - 1;
                        if (sMinXLo > sMinXHi) continue;
                        int sMinX = rng.Next(sMinXLo, sMinXHi + 1);

                        if (dz > 0)
                        {
                            int dZ0 = host.Bounds.MaxZ + 1;
                            int dZ1 = host.Bounds.MaxZ + wallT;
                            doorRect = new Rect(doorX, doorX + doorW - 1, dZ0, dZ1);
                            sRect = new Rect(sMinX, sMinX + sw - 1, dZ1 + 1, dZ1 + sd);
                            hintCell = (doorX, host.Bounds.MaxZ);
                        }
                        else
                        {
                            int dZ1 = host.Bounds.MinZ - 1;
                            int dZ0 = host.Bounds.MinZ - wallT;
                            doorRect = new Rect(doorX, doorX + doorW - 1, dZ0, dZ1);
                            sRect = new Rect(sMinX, sMinX + sw - 1, dZ0 - sd, dZ0 - 1);
                            hintCell = (doorX, host.Bounds.MinZ);
                        }
                    }
                    else
                    {
                        int zLo = host.Bounds.MinZ + 1;
                        int zHi = host.Bounds.MaxZ - doorW;
                        if (zLo > zHi) continue;
                        int doorZ = rng.Next(zLo, zHi + 1);
                        int sMinZLo = doorZ + doorW - sd + 1;
                        int sMinZHi = doorZ - 1;
                        if (sMinZLo > sMinZHi) continue;
                        int sMinZ = rng.Next(sMinZLo, sMinZHi + 1);

                        if (dx > 0)
                        {
                            int dX0 = host.Bounds.MaxX + 1;
                            int dX1 = host.Bounds.MaxX + wallT;
                            doorRect = new Rect(dX0, dX1, doorZ, doorZ + doorW - 1);
                            sRect = new Rect(dX1 + 1, dX1 + sw, sMinZ, sMinZ + sd - 1);
                            hintCell = (host.Bounds.MaxX, doorZ);
                        }
                        else
                        {
                            int dX1 = host.Bounds.MinX - 1;
                            int dX0 = host.Bounds.MinX - wallT;
                            doorRect = new Rect(dX0, dX1, doorZ, doorZ + doorW - 1);
                            sRect = new Rect(dX0 - sw, dX0 - 1, sMinZ, sMinZ + sd - 1);
                            hintCell = (host.Bounds.MinX, doorZ);
                        }
                    }

                    // Ensure secret room doesn't collide with any other room (excluding host on its shared wall) or corridor.
                    bool ok = true;
                    for (int i = 0; i < rooms.Count && ok; i++)
                    {
                        if (rooms[i].Id == host.Id)
                        {
                            if (RectsOverlap(sRect, host.Bounds, pad: 1)) ok = false;
                        }
                        else
                        {
                            if (RectsOverlap(sRect, rooms[i].Bounds, pad: CryptTuning.MinRoomGap)) ok = false;
                            if (RectsOverlap(doorRect, rooms[i].Bounds, pad: CryptTuning.CorridorRoomPad)) ok = false;
                        }
                    }
                    for (int i = 0; i < corridors.Count && ok; i++)
                    {
                        var segs = corridors[i].Segs;
                        for (int j = 0; j < segs.Count && ok; j++)
                        {
                            if (RectsOverlap(sRect, segs[j], pad: CryptTuning.RoomCorridorPad)) ok = false;
                            if (RectsOverlap(doorRect, segs[j], pad: 1)) ok = false;
                        }
                    }
                    if (!ok) continue;

                    int secretDoorIdx = secretDoors.Count;
                    int secretRoomId = rooms.Count;
                    var secretRoom = new PlacedRoom
                    {
                        Id = secretRoomId,
                        Kind = CryptRoomKind.Secret,
                        Style = CryptRoomStyle.Plain,
                        Bounds = sRect,
                        OnSpine = false,
                        DeadEnd = true,
                        Secret = true,
                        SecretDoorIndex = secretDoorIdx,
                        Tension = 0.0,
                    };
                    rooms.Add(secretRoom);

                    var secretDoor = new PlacedSecretDoor
                    {
                        SecretRoomId = secretRoomId,
                        HostRoomId = host.Id,
                        Trigger = AllSecretTriggers[rng.Next(AllSecretTriggers.Length)],
                        HintKind = AllSecretHints[rng.Next(AllSecretHints.Length)],
                        HintCell = hintCell,
                    };
                    for (int z = doorRect.MinZ; z <= doorRect.MaxZ; z++)
                        for (int x = doorRect.MinX; x <= doorRect.MaxX; x++)
                            secretDoor.Cells.Add((x, z));

                    secretDoors.Add(secretDoor);
                    hostedSecret.Add(host.Id);
                    return true;
                }
            }
            return false;
        }

        static bool CanPlaceRoom(Rect candidate, List<PlacedRoom> rooms, List<PlacedCorridor> corridors)
        {
            for (int i = 0; i < rooms.Count; i++)
                if (RectsOverlap(candidate, rooms[i].Bounds, pad: CryptTuning.MinRoomGap)) return false;

            for (int i = 0; i < corridors.Count; i++)
            {
                var segs = corridors[i].Segs;
                for (int j = 0; j < segs.Count; j++)
                    if (RectsOverlap(candidate, segs[j], pad: CryptTuning.RoomCorridorPad)) return false;
            }
            return true;
        }

        static bool CanAddCorridor(List<Rect> segs, int roomAId, int roomBId, Rect? newChildRect,
            List<PlacedRoom> rooms, List<PlacedCorridor> corridors)
        {
            int last = segs.Count - 1;
            for (int s = 0; s < segs.Count; s++)
            {
                var seg = segs[s];
                if (seg.MinX > seg.MaxX || seg.MinZ > seg.MaxZ) return false;

                for (int i = 0; i < rooms.Count; i++)
                {
                    var r = rooms[i];
                    if (r.Id == roomAId)
                    {
                        int pad = (s == 0) ? 0 : CryptTuning.CorridorRoomPad;
                        if (RectsOverlap(seg, r.Bounds, pad)) return false;
                    }
                    else if (r.Id == roomBId)
                    {
                        int pad = (s == last) ? 0 : CryptTuning.CorridorRoomPad;
                        if (RectsOverlap(seg, r.Bounds, pad)) return false;
                    }
                    else
                    {
                        if (RectsOverlap(seg, r.Bounds, CryptTuning.CorridorRoomPad)) return false;
                    }
                }

                if (newChildRect.HasValue)
                {
                    int pad = (s == last) ? 0 : CryptTuning.CorridorRoomPad;
                    if (RectsOverlap(seg, newChildRect.Value, pad)) return false;
                }

                for (int i = 0; i < corridors.Count; i++)
                {
                    var otherSegs = corridors[i].Segs;
                    for (int j = 0; j < otherSegs.Count; j++)
                        if (RectsOverlap(seg, otherSegs[j], CryptTuning.CorridorMutualPad)) return false;
                }
            }
            return true;
        }

        static bool RectsOverlap(Rect a, Rect b, int pad) =>
            a.MinX - pad <= b.MaxX && a.MaxX + pad >= b.MinX
            && a.MinZ - pad <= b.MaxZ && a.MaxZ + pad >= b.MinZ;

        static (int Width, int Depth) RollRoomSize(CryptRoomKind kind, Rarity eff, int dir, Random rng)
        {
            switch (kind)
            {
                case CryptRoomKind.Entrance:
                    return (rng.Next(CryptTuning.EntranceMinSpan, CryptTuning.EntranceMaxSpan + 1),
                            rng.Next(CryptTuning.EntranceMinSpan, CryptTuning.EntranceMaxSpan + 1));
                case CryptRoomKind.Niches:
                {
                    int w = rng.Next(CryptTuning.NichesMinWidth, CryptTuning.NichesMaxWidth + 1);
                    int d = rng.Next(CryptTuning.NichesMinDepth, CryptTuning.NichesMaxDepth + 1);
                    return rng.Next(2) == 0 ? (w, d) : (d, w);
                }
                case CryptRoomKind.Ossuary:
                    return (rng.Next(CryptTuning.OssuaryMinSpan, CryptTuning.OssuaryMaxSpan + 1),
                            rng.Next(CryptTuning.OssuaryMinSpan, CryptTuning.OssuaryMaxSpan + 1));
                case CryptRoomKind.TrapHall:
                {
                    int length = rng.Next(CryptTuning.TrapHallMinLength, CryptTuning.TrapHallMaxLength + 1);
                    int width = rng.Next(CryptTuning.TrapHallMinWidth, CryptTuning.TrapHallMaxWidth + 1);
                    bool horizontal = Dir4[dir].dx != 0;
                    return horizontal ? (length, width) : (width, length);
                }
                case CryptRoomKind.Treasure:
                    return (rng.Next(CryptTuning.TreasureMinSpan, CryptTuning.TreasureMaxSpan + 1),
                            rng.Next(CryptTuning.TreasureMinSpan, CryptTuning.TreasureMaxSpan + 1));
                case CryptRoomKind.Antechamber:
                    return (rng.Next(CryptTuning.AntechamberMinSpan, CryptTuning.AntechamberMaxSpan + 1),
                            rng.Next(CryptTuning.AntechamberMinSpan, CryptTuning.AntechamberMaxSpan + 1));
                case CryptRoomKind.SealedChamber:
                    return (rng.Next(CryptTuning.SealedChamberMinSpan, CryptTuning.SealedChamberMaxSpan + 1),
                            rng.Next(CryptTuning.SealedChamberMinSpan, CryptTuning.SealedChamberMaxSpan + 1));
                case CryptRoomKind.Tomb:
                {
                    int lo, hi;
                    if (eff == Rarity.Legendary) { lo = CryptTuning.TombLegendaryMinSpan; hi = CryptTuning.TombLegendaryMaxSpan; }
                    else if (eff >= Rarity.Rare) { lo = CryptTuning.TombRareMinSpan; hi = CryptTuning.TombRareMaxSpan; }
                    else { lo = CryptTuning.TombCommonMinSpan; hi = CryptTuning.TombCommonMaxSpan; }
                    return (rng.Next(lo, hi + 1), rng.Next(lo, hi + 1));
                }
                default:
                    return (rng.Next(CryptTuning.SecretMinSpan, CryptTuning.SecretMaxSpan + 1),
                            rng.Next(CryptTuning.SecretMinSpan, CryptTuning.SecretMaxSpan + 1));
            }
        }

        static CryptRoomStyle RollRoomStyle(CryptRoomKind kind, int width, int depth, Random rng)
        {
            if (kind == CryptRoomKind.Niches) return CryptRoomStyle.Niches;
            if (kind == CryptRoomKind.Tomb) return CryptRoomStyle.Pillared;
            if (kind == CryptRoomKind.Entrance || kind == CryptRoomKind.Secret || kind == CryptRoomKind.TrapHall)
                return CryptRoomStyle.Plain;

            double r = rng.NextDouble();
            bool big = width >= CryptTuning.CollapsedCornerMinSpan && depth >= CryptTuning.CollapsedCornerMinSpan;
            if (big && r < CryptTuning.RoomPillaredChance) return CryptRoomStyle.Pillared;
            if (big && r < CryptTuning.RoomPillaredChance + CryptTuning.RoomCollapsedCornerChance) return CryptRoomStyle.CollapsedCorner;
            if (r < CryptTuning.RoomPillaredChance + CryptTuning.RoomCollapsedCornerChance + CryptTuning.RoomAlcoveChance)
                return CryptRoomStyle.Alcove;
            return rng.NextDouble() < CryptTuning.RoomDrainChance ? CryptRoomStyle.Drain : CryptRoomStyle.Plain;
        }

        static PlacedCorridor MakeLoopCorridor(int id, int fromId, int toId, int cw, List<Rect> segs,
            List<(int X, int Z)> doorA, List<(int X, int Z)> doorB, int intoBDirX, int intoBDirZ)
        {
            var cor = new PlacedCorridor
            {
                Id = id,
                FromRoomId = fromId,
                ToRoomId = toId,
                Width = cw,
                OnSpine = false,
                IsLoop = true,
                IntoBDirX = intoBDirX,
                IntoBDirZ = intoBDirZ,
            };
            cor.Segs.AddRange(segs);
            cor.DoorA.AddRange(doorA);
            cor.DoorB.AddRange(doorB);
            return cor;
        }

        static List<(int X, int Z)> SliceH(int x0, int cw, int z)
        {
            var list = new List<(int X, int Z)>(cw);
            for (int k = 0; k < cw; k++) list.Add((x0 + k, z));
            return list;
        }

        static List<(int X, int Z)> SliceV(int x, int z0, int cw)
        {
            var list = new List<(int X, int Z)>(cw);
            for (int k = 0; k < cw; k++) list.Add((x, z0 + k));
            return list;
        }

        static int[] SampleAnchors(int lo, int hi)
        {
            if (lo > hi) return Array.Empty<int>();
            if (lo == hi) return new[] { lo };
            int mid = (lo + hi) / 2;
            if (hi - lo == 1) return new[] { lo, hi };
            return new[] { mid, lo, hi };
        }

        static void ShiftPlacement(List<PlacedRoom> rooms, List<PlacedCorridor> corridors,
            List<PlacedSecretDoor> secrets, int sx, int sz)
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                var r = rooms[i];
                r.Bounds = new Rect(r.Bounds.MinX + sx, r.Bounds.MaxX + sx, r.Bounds.MinZ + sz, r.Bounds.MaxZ + sz);
                if (r.EntryDoorX >= 0) { r.EntryDoorX += sx; r.EntryDoorZ += sz; }
            }
            for (int i = 0; i < corridors.Count; i++)
            {
                var c = corridors[i];
                for (int j = 0; j < c.Segs.Count; j++)
                {
                    var s = c.Segs[j];
                    c.Segs[j] = new Rect(s.MinX + sx, s.MaxX + sx, s.MinZ + sz, s.MaxZ + sz);
                }
                for (int j = 0; j < c.DoorA.Count; j++) c.DoorA[j] = (c.DoorA[j].X + sx, c.DoorA[j].Z + sz);
                for (int j = 0; j < c.DoorB.Count; j++) c.DoorB[j] = (c.DoorB[j].X + sx, c.DoorB[j].Z + sz);
            }
            for (int i = 0; i < secrets.Count; i++)
            {
                var sd = secrets[i];
                sd.HintCell = (sd.HintCell.X + sx, sd.HintCell.Z + sz);
                for (int j = 0; j < sd.Cells.Count; j++) sd.Cells[j] = (sd.Cells[j].X + sx, sd.Cells[j].Z + sz);
            }
        }

        // ---------- 3. Stamping, Shapes, Props, and Spots ----------

        static void BuildCorridorCentreLine(PlacedCorridor pc, List<(int X, int Z)> line)
        {
            var seen = new HashSet<(int X, int Z)>();
            for (int s = 0; s < pc.Segs.Count; s++)
            {
                var seg = pc.Segs[s];
                if (seg.Width >= seg.Depth)
                {
                    int cz = (seg.MinZ + seg.MaxZ) / 2;
                    for (int x = seg.MinX; x <= seg.MaxX; x++)
                        if (seen.Add((x, cz))) line.Add((x, cz));
                }
                else
                {
                    int cx = (seg.MinX + seg.MaxX) / 2;
                    for (int z = seg.MinZ; z <= seg.MaxZ; z++)
                        if (seen.Add((cx, z))) line.Add((cx, z));
                }
            }
        }

        static void StampDoorSlice(List<(int X, int Z)> slice, CryptGround[] ground, bool[] protectedCell, int w, int h)
        {
            for (int i = 0; i < slice.Count; i++)
            {
                var (x, z) = slice[i];
                ground[z * w + x] = CryptGround.Door;
                MarkProtectedDisk(protectedCell, w, h, x, z, 1);
            }
        }

        static void PlaceStairs(CryptMap map, List<PlacedCorridor> corridors,
            CryptGround[] ground, bool[] protectedCell, bool[] occupied, int w, int h)
        {
            var ent = map.Rooms[map.EntranceRoomId];
            int exitDx = 0, exitDz = 1;
            for (int i = 0; i < corridors.Count; i++)
            {
                if (corridors[i].FromRoomId == ent.Id && corridors[i].DoorA.Count > 0)
                {
                    var d = corridors[i].DoorA[0];
                    if (d.Z > ent.MaxZ) { exitDx = 0; exitDz = 1; }
                    else if (d.Z < ent.MinZ) { exitDx = 0; exitDz = -1; }
                    else if (d.X > ent.MaxX) { exitDx = 1; exitDz = 0; }
                    else { exitDx = -1; exitDz = 0; }
                    break;
                }
            }

            // Place the stairs landing against the wall opposite the exit corridor.
            int sx = ent.CenterX;
            int sz = ent.CenterZ;
            if (exitDz > 0) sz = ent.MinZ;
            else if (exitDz < 0) sz = ent.MaxZ;
            else if (exitDx > 0) sx = ent.MinX;
            else sx = ent.MaxX;

            ground[sz * w + sx] = CryptGround.Stairs;
            // Widen the visual stair footprint by one cell along the back wall when free.
            int s2x = exitDz != 0 ? sx + 1 : sx;
            int s2z = exitDx != 0 ? sz + 1 : sz;
            if (s2x <= ent.MaxX && s2z <= ent.MaxZ && ground[s2z * w + s2x] == CryptGround.Floor)
            {
                ground[s2z * w + s2x] = CryptGround.Stairs;
                protectedCell[s2z * w + s2x] = true;
            }

            map.Stairs = (sx, sz);
            map.Nav.Entrance = (sx, sz);
            map.Nav.EntranceFacing = (exitDx, exitDz);
            protectedCell[sz * w + sx] = true;
            occupied[sz * w + sx] = true;

            map.Spots.Add(new CryptSpot
            {
                Kind = CryptSpotKind.Stairs,
                X = sx,
                Z = sz,
                RoomId = ent.Id,
            });
        }

        static void ApplyRoomShapes(CryptMap map, Random rng, CryptGround[] ground, CaveCell[] cells,
            int[] roomGrid, bool[] protectedCell, bool[] occupied, int w, int h)
        {
            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                if (r.Secret) continue;

                // Burial niches along outer walls of Niches rooms (and optionally Ossuary / Tomb).
                if (r.Kind == CryptRoomKind.Niches || r.Style == CryptRoomStyle.Niches)
                    CarveWallNiches(r, ground, cells, roomGrid, protectedCell, w, h);

                if (r.Style == CryptRoomStyle.Alcove)
                    CarveSideAlcove(r, rng, ground, cells, roomGrid, protectedCell, w, h);
                else if (r.Style == CryptRoomStyle.CollapsedCorner && !r.Guarded && r.Kind != CryptRoomKind.Tomb)
                    ApplyCollapsedCorner(map, r, rng, ground, cells, roomGrid, protectedCell, occupied, w, h);
                else if (r.Style == CryptRoomStyle.Drain)
                    CarveWaterDrain(r, rng, ground, cells, protectedCell, w, h);
            }
        }

        static void CarveWallNiches(CryptRoom r, CryptGround[] ground, CaveCell[] cells,
            int[] roomGrid, bool[] protectedCell, int w, int h)
        {
            int border = CryptTuning.Border;
            // North and South walls
            for (int x = r.MinX + 1; x <= r.MaxX - 1; x += CryptTuning.NicheSpacing)
            {
                TryCarveNicheCell(r.Id, x, r.MaxZ + 1, 0, 1, border, ground, cells, roomGrid, protectedCell, w, h);
                TryCarveNicheCell(r.Id, x, r.MinZ - 1, 0, -1, border, ground, cells, roomGrid, protectedCell, w, h);
            }
            // East and West walls
            for (int z = r.MinZ + 1; z <= r.MaxZ - 1; z += CryptTuning.NicheSpacing)
            {
                TryCarveNicheCell(r.Id, r.MaxX + 1, z, 1, 0, border, ground, cells, roomGrid, protectedCell, w, h);
                TryCarveNicheCell(r.Id, r.MinX - 1, z, -1, 0, border, ground, cells, roomGrid, protectedCell, w, h);
            }
        }

        static void TryCarveNicheCell(int roomId, int nx, int nz, int outDx, int outDz, int border,
            CryptGround[] ground, CaveCell[] cells, int[] roomGrid, bool[] protectedCell, int w, int h)
        {
            if (nx < border || nx >= w - border || nz < border || nz >= h - border) return;
            int idx = nz * w + nx;
            if (ground[idx] != CryptGround.Wall || protectedCell[idx]) return;

            // Every cell surrounding the niche EXCEPT the room floor behind it must remain solid Wall.
            int backX = nx - outDx;
            int backZ = nz - outDz;
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = nx + dx;
                    int cz = nz + dz;
                    if (cx == nx && cz == nz) continue;
                    // Cells on the inner face of the room wall may be Floor, unless protected (doorway/secret).
                    if ((outDz != 0 && cz == backZ) || (outDx != 0 && cx == backX))
                    {
                        if (cx == backX && cz == backZ && protectedCell[cz * w + cx]) return;
                        continue;
                    }
                    if (cx < 0 || cx >= w || cz < 0 || cz >= h) return;
                    if (ground[cz * w + cx] != CryptGround.Wall) return;
                }
            }

            ground[idx] = CryptGround.Niche;
            cells[idx] = CaveCell.Floor;
            roomGrid[idx] = roomId;
        }

        static void CarveSideAlcove(CryptRoom r, Random rng, CryptGround[] ground, CaveCell[] cells,
            int[] roomGrid, bool[] protectedCell, int w, int h)
        {
            int border = CryptTuning.Border;
            int aw = rng.Next(CryptTuning.AlcoveMinWidth, CryptTuning.AlcoveMaxWidth + 1);
            int ad = CryptTuning.AlcoveDepth;
            var dirs = new[] { 0, 1, 2, 3 };
            Shuffle(dirs, rng);

            for (int d = 0; d < dirs.Length; d++)
            {
                var (dx, dz) = Dir4[dirs[d]];
                Rect bay;
                if (dz != 0)
                {
                    int xLo = r.MinX + 1;
                    int xHi = r.MaxX - aw;
                    if (xLo > xHi) continue;
                    int bx = rng.Next(xLo, xHi + 1);
                    bay = dz > 0
                        ? new Rect(bx, bx + aw - 1, r.MaxZ + 1, r.MaxZ + ad)
                        : new Rect(bx, bx + aw - 1, r.MinZ - ad, r.MinZ - 1);
                }
                else
                {
                    int zLo = r.MinZ + 1;
                    int zHi = r.MaxZ - aw;
                    if (zLo > zHi) continue;
                    int bz = rng.Next(zLo, zHi + 1);
                    bay = dx > 0
                        ? new Rect(r.MaxX + 1, r.MaxX + ad, bz, bz + aw - 1)
                        : new Rect(r.MinX - ad, r.MinX - 1, bz, bz + aw - 1);
                }

                if (bay.MinX < border || bay.MaxX >= w - border || bay.MinZ < border || bay.MaxZ >= h - border)
                    continue;

                // Ensure the bay and a 1-cell outer wall halo (outside the room face) are completely solid Wall.
                bool clear = true;
                for (int z = bay.MinZ - 1; z <= bay.MaxZ + 1 && clear; z++)
                {
                    for (int x = bay.MinX - 1; x <= bay.MaxX + 1 && clear; x++)
                    {
                        bool inRoomFace = (dz > 0 && z == r.MaxZ) || (dz < 0 && z == r.MinZ)
                            || (dx > 0 && x == r.MaxX) || (dx < 0 && x == r.MinX);
                        if (inRoomFace)
                        {
                            if (protectedCell[z * w + x]) clear = false;
                            continue;
                        }
                        if (ground[z * w + x] != CryptGround.Wall || protectedCell[z * w + x]) clear = false;
                    }
                }
                if (!clear) continue;

                for (int z = bay.MinZ; z <= bay.MaxZ; z++)
                {
                    for (int x = bay.MinX; x <= bay.MaxX; x++)
                    {
                        int idx = z * w + x;
                        ground[idx] = CryptGround.Floor;
                        cells[idx] = CaveCell.Floor;
                        roomGrid[idx] = r.Id;
                    }
                }
                return;
            }
        }

        static void ApplyCollapsedCorner(CryptMap map, CryptRoom r, Random rng, CryptGround[] ground, CaveCell[] cells,
            int[] roomGrid, bool[] protectedCell, bool[] occupied, int w, int h)
        {
            if (r.Width < CryptTuning.CollapsedCornerMinSpan || r.Depth < CryptTuning.CollapsedCornerMinSpan) return;

            var corners = new[]
            {
                (cx: r.MinX, cz: r.MinZ, sx: 1, sz: 1),
                (cx: r.MaxX, cz: r.MinZ, sx: -1, sz: 1),
                (cx: r.MinX, cz: r.MaxZ, sx: 1, sz: -1),
                (cx: r.MaxX, cz: r.MaxZ, sx: -1, sz: -1),
            };
            Shuffle(corners, rng);

            int span = CryptTuning.CollapsedCornerBlockSpan;
            for (int c = 0; c < corners.Length; c++)
            {
                var (cx, cz, sx, sz) = corners[c];
                // Check a (span+1)x(span+1) zone for any protected cells.
                bool safe = true;
                for (int dz = 0; dz <= span && safe; dz++)
                {
                    for (int dx = 0; dx <= span && safe; dx++)
                    {
                        int x = cx + dx * sx;
                        int z = cz + dz * sz;
                        if (protectedCell[z * w + x]) safe = false;
                    }
                }
                if (!safe) continue;

                // Collapse the corner wedge back to solid Wall, bordered by walkable Rubble.
                for (int dz = 0; dz < span; dz++)
                {
                    for (int dx = 0; dx < span; dx++)
                    {
                        if (dx == span - 1 && dz == span - 1) continue; // chamfered L-wedge
                        int x = cx + dx * sx;
                        int z = cz + dz * sz;
                        int idx = z * w + x;
                        ground[idx] = CryptGround.Wall;
                        cells[idx] = CaveCell.Rock;
                        roomGrid[idx] = -1;
                    }
                }

                // Walkable rubble fringe right next to the collapsed stone.
                (int X, int Z)[] fringe =
                {
                    (cx + (span - 1) * sx, cz + (span - 1) * sz),
                    (cx + span * sx, cz),
                    (cx, cz + span * sz),
                };
                for (int f = 0; f < fringe.Length; f++)
                {
                    int fx = fringe[f].X, fz = fringe[f].Z;
                    int fIdx = fz * w + fx;
                    if (ground[fIdx] == CryptGround.Floor && !occupied[fIdx])
                    {
                        ground[fIdx] = CryptGround.Rubble;
                        if (f < 2)
                        {
                            occupied[fIdx] = true;
                            map.Props.Add(new CryptProp
                            {
                                Kind = CryptPropKind.Rubble,
                                X = fx,
                                Z = fz,
                                Blocking = false,
                                RoomId = r.Id,
                            });
                        }
                    }
                }
                return;
            }
        }

        static void CarveWaterDrain(CryptRoom r, Random rng, CryptGround[] ground, CaveCell[] cells,
            bool[] protectedCell, int w, int h)
        {
            bool horizontal = rng.Next(2) == 0;
            if (horizontal)
            {
                int z = rng.Next(2) == 0 ? r.MinZ + 1 : r.MaxZ - 1;
                if (z < r.MinZ || z > r.MaxZ) return;
                for (int x = r.MinX + 1; x <= r.MaxX - 1; x++)
                {
                    int idx = z * w + x;
                    if (ground[idx] == CryptGround.Floor && !protectedCell[idx])
                    {
                        ground[idx] = CryptGround.WaterDrain;
                        cells[idx] = CaveCell.Water;
                    }
                }
            }
            else
            {
                int x = rng.Next(2) == 0 ? r.MinX + 1 : r.MaxX - 1;
                if (x < r.MinX || x > r.MaxX) return;
                for (int z = r.MinZ + 1; z <= r.MaxZ - 1; z++)
                {
                    int idx = z * w + x;
                    if (ground[idx] == CryptGround.Floor && !protectedCell[idx])
                    {
                        ground[idx] = CryptGround.WaterDrain;
                        cells[idx] = CaveCell.Water;
                    }
                }
            }
        }

        static void PlaceTombSarcophagusAndChest(CryptMap map, Rarity effRarity, Random rng, NarrativeData story,
            CaveCell[] cells, bool[] seeOver, bool[] occupied, int w, int h)
        {
            var tomb = map.Rooms[map.TombRoomId];
            int dx = tomb.EntryDirX;
            int dz = tomb.EntryDirZ;
            if (dx == 0 && dz == 0) dz = 1;

            int sx, sz, sw, sd, chestX, chestZ;
            int margin = CryptTuning.SarcophagusMarginFromWall;

            if (dz > 0) // entered from South, back is North
            {
                sw = CryptTuning.SarcophagusLength; sd = 1;
                sx = Clamp(tomb.CenterX, tomb.MinX + 1, tomb.MaxX - sw);
                sz = tomb.MaxZ - margin - 1;
                chestX = sx; chestZ = sz - 1;
            }
            else if (dz < 0) // entered from North, back is South
            {
                sw = CryptTuning.SarcophagusLength; sd = 1;
                sx = Clamp(tomb.CenterX, tomb.MinX + 1, tomb.MaxX - sw);
                sz = tomb.MinZ + margin;
                chestX = sx; chestZ = sz + 1;
            }
            else if (dx > 0) // entered from West, back is East
            {
                sw = 1; sd = CryptTuning.SarcophagusLength;
                sx = tomb.MaxX - margin - 1;
                sz = Clamp(tomb.CenterZ, tomb.MinZ + 1, tomb.MaxZ - sd);
                chestX = sx - 1; chestZ = sz;
            }
            else // entered from East, back is West
            {
                sw = 1; sd = CryptTuning.SarcophagusLength;
                sx = tomb.MinX + margin;
                sz = Clamp(tomb.CenterZ, tomb.MinZ + 1, tomb.MaxZ - sd);
                chestX = sx + 1; chestZ = sz;
            }

            // Stamp blocking Sarcophagus (waist-high: blocks movement, sight passes over).
            map.Props.Add(new CryptProp
            {
                Kind = CryptPropKind.Sarcophagus,
                X = sx,
                Z = sz,
                Width = sw,
                Depth = sd,
                Blocking = true,
                RoomId = tomb.Id,
            });
            for (int z = sz; z < sz + sd; z++)
            {
                for (int x = sx; x < sx + sw; x++)
                {
                    int idx = z * w + x;
                    cells[idx] = CaveCell.Rock;
                    seeOver[idx] = true;
                    occupied[idx] = true;
                }
            }

            // Place the sarcophagus chest on the walkable cell directly in front of the sarcophagus.
            int extraRolls = CryptTuning.BaseExtraRarityRollsFor(effRarity) + CryptTuning.SpecialChestBonusRolls;
            occupied[chestZ * w + chestX] = true;
            map.Spots.Add(new CryptSpot
            {
                Kind = CryptSpotKind.Chest,
                X = chestX,
                Z = chestZ,
                RoomId = tomb.Id,
                IsSarcophagus = true,
                ExtraRarityRolls = extraRolls,
                Loot = DungeonLoot.RollChest(Rank.F, DirectorMood.Fair, rng, story, extraRolls),
            });
        }

        static void PlaceRoomColumns(CryptMap map, CaveCell[] cells, bool[] seeOver,
            bool[] protectedCell, bool[] occupied, int w, int h)
        {
            int inset = CryptTuning.PillarWallInset;
            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                if (r.Secret) continue;
                bool wantPillars = r.Style == CryptRoomStyle.Pillared || r.Kind == CryptRoomKind.Tomb;
                if (!wantPillars) continue;
                if (r.Width < CryptTuning.PillarMinRoomSpan || r.Depth < CryptTuning.PillarMinRoomSpan) continue;

                int xLo = r.MinX + inset;
                int xHi = r.MaxX - inset;
                int zLo = r.MinZ + inset;
                int zHi = r.MaxZ - inset;
                if (xLo >= xHi || zLo >= zHi) continue;

                var candidates = new List<(int X, int Z)>
                {
                    (xLo, zLo), (xHi, zLo), (xLo, zHi), (xHi, zHi),
                };

                // Add intermediate colonnade pillars for large tombs and halls.
                if (xHi - xLo >= CryptTuning.PillarMidStep * 2)
                {
                    int xm = (xLo + xHi) / 2;
                    candidates.Add((xm, zLo));
                    candidates.Add((xm, zHi));
                }
                if (zHi - zLo >= CryptTuning.PillarMidStep * 2)
                {
                    int zm = (zLo + zHi) / 2;
                    candidates.Add((xLo, zm));
                    candidates.Add((xHi, zm));
                }

                for (int c = 0; c < candidates.Count; c++)
                {
                    var (px, pz) = candidates[c];
                    if (!CanPlaceColumn(px, pz, r, cells, protectedCell, occupied, w, h)) continue;

                    int idx = pz * w + px;
                    cells[idx] = CaveCell.Rock;
                    seeOver[idx] = false;
                    occupied[idx] = true;
                    map.Props.Add(new CryptProp
                    {
                        Kind = CryptPropKind.Column,
                        X = px,
                        Z = pz,
                        Width = 1,
                        Depth = 1,
                        Blocking = true,
                        RoomId = r.Id,
                    });
                }
            }
        }

        static bool CanPlaceColumn(int px, int pz, CryptRoom r, CaveCell[] cells,
            bool[] protectedCell, bool[] occupied, int w, int h)
        {
            int idx = pz * w + px;
            if (protectedCell[idx] || occupied[idx] || cells[idx] != CaveCell.Floor) return false;
            if (px == r.CenterX && pz == r.CenterZ) return false;

            // Keep a full 8-cell walkable clearance ring around every column so movement and sarcophagi stay unobstructed.
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = px + dx, nz = pz + dz;
                    if (nx < r.MinX || nx > r.MaxX || nz < r.MinZ || nz > r.MaxZ) return false;
                    int nIdx = nz * w + nx;
                    if (cells[nIdx] == CaveCell.Rock || occupied[nIdx]) return false;
                }
            }
            return true;
        }

        static void PlaceWalkableProps(CryptMap map, Random rng, CryptGround[] ground,
            bool[] protectedCell, bool[] occupied, int w, int h)
        {
            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                if (r.Kind == CryptRoomKind.Entrance || r.Kind == CryptRoomKind.Antechamber) continue;

                int wantBones = r.Kind == CryptRoomKind.Ossuary
                    ? rng.Next(CryptTuning.OssuaryMinBones, CryptTuning.OssuaryMaxBones + 1)
                    : (r.Kind == CryptRoomKind.Niches || r.Kind == CryptRoomKind.Tomb)
                        ? rng.Next(CryptTuning.RoomMinBones, CryptTuning.RoomMaxBones + 1)
                        : 0;

                if (wantBones > 0)
                {
                    var free = CollectRoomFloorCells(r, map, occupied, protectedCell, allowNiche: true);
                    Shuffle(free, rng);
                    int placed = 0;
                    for (int k = 0; k < free.Count && placed < wantBones; k++)
                    {
                        var (bx, bz) = free[k];
                        int idx = bz * w + bx;
                        if (occupied[idx]) continue;
                        occupied[idx] = true;
                        map.Props.Add(new CryptProp
                        {
                            Kind = CryptPropKind.Bones,
                            X = bx,
                            Z = bz,
                            Blocking = false,
                            RoomId = r.Id,
                        });
                        placed++;
                    }
                }
            }

            // Scatter a few walkable rubble patches along older rooms for Skyrim ruin texture.
            int wantRubble = rng.Next(CryptTuning.ScatteredRubbleMin, CryptTuning.ScatteredRubbleMax + 1);
            int rubblePlaced = 0;
            for (int i = 0; i < map.Rooms.Count && rubblePlaced < wantRubble; i++)
            {
                var r = map.Rooms[i];
                if (r.Kind == CryptRoomKind.Entrance || r.Kind == CryptRoomKind.Secret) continue;
                var free = CollectRoomFloorCells(r, map, occupied, protectedCell, allowNiche: false);
                if (free.Count == 0) continue;
                var (rx, rz) = free[rng.Next(free.Count)];
                int idx = rz * w + rx;
                if (ground[idx] != CryptGround.Floor || occupied[idx]) continue;
                ground[idx] = CryptGround.Rubble;
                occupied[idx] = true;
                map.Props.Add(new CryptProp
                {
                    Kind = CryptPropKind.Rubble,
                    X = rx,
                    Z = rz,
                    Blocking = false,
                    RoomId = r.Id,
                });
                rubblePlaced++;
            }
        }

        static void PlaceGuardiansAndGuardedChests(CryptMap map, Rarity effRarity, Random rng, NarrativeData story,
            bool[] occupied, int w, int h)
        {
            var guardianKind = effRarity == Rarity.Legendary ? CryptFoe.GreaterGuardian : CryptFoe.Guardian;

            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                if (!r.Guarded) continue;

                // Guardian stands directly inside the doorway facing the route.
                int gx = r.EntryDoorX + r.EntryDirX * CryptTuning.GuardianDoorStep;
                int gz = r.EntryDoorZ + r.EntryDirZ * CryptTuning.GuardianDoorStep;
                if (!map.Nav.Walkable(gx, gz) || occupied[gz * w + gx])
                {
                    var near = FindNearestFreeInRoom(r, gx, gz, map, occupied);
                    if (!near.HasValue) continue;
                    gx = near.Value.X; gz = near.Value.Z;
                }

                // Guarded chest sits against the far wall opposite the doorway.
                int wantCx = r.CenterX;
                int wantCz = r.CenterZ;
                if (r.EntryDirZ > 0) wantCz = r.MaxZ;
                else if (r.EntryDirZ < 0) wantCz = r.MinZ;
                else if (r.EntryDirX > 0) wantCx = r.MaxX;
                else if (r.EntryDirX < 0) wantCx = r.MinX;

                int cx = wantCx, cz = wantCz;
                if (!map.Nav.Walkable(cx, cz) || occupied[cz * w + cx] || (cx == gx && cz == gz))
                {
                    var far = FindFarthestFreeInRoom(r, gx, gz, map, occupied);
                    if (!far.HasValue) continue;
                    cx = far.Value.X; cz = far.Value.Z;
                }

                int bonus = r.Kind == CryptRoomKind.SealedChamber ? CryptTuning.SpecialChestBonusRolls : 0;
                int extraRolls = CryptTuning.BaseExtraRarityRollsFor(effRarity) + bonus;

                occupied[cz * w + cx] = true;
                map.Spots.Add(new CryptSpot
                {
                    Kind = CryptSpotKind.Chest,
                    X = cx,
                    Z = cz,
                    RoomId = r.Id,
                    IsSarcophagus = false,
                    ExtraRarityRolls = extraRolls,
                    Loot = DungeonLoot.RollChest(Rank.F, DirectorMood.Fair, rng, story, extraRolls),
                });

                occupied[gz * w + gx] = true;
                map.Spots.Add(new CryptSpot
                {
                    Kind = CryptSpotKind.Foe,
                    X = gx,
                    Z = gz,
                    RoomId = r.Id,
                    Foe = guardianKind,
                    GuardsRoomId = r.Id,
                    GuardedX = cx,
                    GuardedZ = cz,
                });
            }
        }

        static void PlaceRemainingChests(CryptMap map, Rarity effRarity, Random rng, NarrativeData story,
            bool[] occupied, int w, int h)
        {
            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                if (r.Guarded) continue;
                if (r.Kind != CryptRoomKind.Treasure && r.Kind != CryptRoomKind.Secret) continue;

                int cx = r.CenterX, cz = r.CenterZ;
                if (!map.Nav.Walkable(cx, cz) || occupied[cz * w + cx])
                {
                    var free = FindNearestFreeInRoom(r, cx, cz, map, occupied);
                    if (!free.HasValue) continue;
                    cx = free.Value.X; cz = free.Value.Z;
                }

                int bonus = r.Kind == CryptRoomKind.Secret ? CryptTuning.SpecialChestBonusRolls : 0;
                int extraRolls = CryptTuning.BaseExtraRarityRollsFor(effRarity) + bonus;

                occupied[cz * w + cx] = true;
                map.Spots.Add(new CryptSpot
                {
                    Kind = CryptSpotKind.Chest,
                    X = cx,
                    Z = cz,
                    RoomId = r.Id,
                    IsSarcophagus = false,
                    ExtraRarityRolls = extraRolls,
                    Loot = DungeonLoot.RollChest(Rank.F, DirectorMood.Fair, rng, story, extraRolls),
                });
            }
        }

        static void PlaceTraps(CryptMap map, Rarity effRarity, Random rng, bool[] occupied, int w, int h)
        {
            int targetTraps = RollTrapTarget(effRarity, rng);
            if (targetTraps <= 0) return;

            float dmgShare = CryptTuning.TrapDamageFor(effRarity);
            var trapMask = new bool[w * h];
            var trapCoords = new List<(int X, int Z)>();
            int placed = 0;

            // Priority 1: Place at least one trap in every TrapHall room.
            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                if (r.Kind != CryptRoomKind.TrapHall) continue;

                int wantInHall = (Math.Max(r.Width, r.Depth) >= CryptTuning.SecondTrapHallMinLength && targetTraps - placed >= 2) ? 2 : 1;
                var candidates = new List<(int X, int Z)>();
                for (int z = r.MinZ + 1; z <= r.MaxZ - 1; z++)
                {
                    for (int x = r.MinX + 1; x <= r.MaxX - 1; x++)
                    {
                        int idx = z * w + x;
                        if (map.Ground[idx] == CryptGround.Floor && map.Nav.Walkable(x, z) && !occupied[idx])
                            candidates.Add((x, z));
                    }
                }
                Shuffle(candidates, rng);

                int hallPlaced = 0;
                for (int c = 0; c < candidates.Count && hallPlaced < wantInHall; c++)
                {
                    var (tx, tz) = candidates[c];
                    if (TooCloseToAny(tx, tz, trapCoords, CryptTuning.TrapMinSpacing)) continue;
                    if (!TryPlaceAvoidableTrap(map, tx, tz, r.Id, -1, dmgShare, rng, occupied, trapMask, trapCoords, w))
                        continue;
                    hallPlaced++;
                    placed++;
                }
            }

            // Priority 2: Place remaining traps along corridors (avoiding doors and staying bypassable).
            var corOrder = new List<int>(map.Corridors.Count);
            for (int i = 0; i < map.Corridors.Count; i++) corOrder.Add(i);
            Shuffle(corOrder, rng);

            for (int ci = 0; ci < corOrder.Count && placed < targetTraps; ci++)
            {
                var cor = map.Corridors[corOrder[ci]];
                if (cor.Cells.Count < CryptTuning.CorridorTrapMinCells) continue;

                var cands = new List<(int X, int Z)>();
                for (int j = 0; j < cor.Cells.Count; j++)
                {
                    var (cx, cz) = cor.Cells[j];
                    int idx = cz * w + cx;
                    if (map.Ground[idx] != CryptGround.Floor || occupied[idx]) continue;
                    if (AdjacentToDoor(map, cx, cz)) continue;
                    cands.Add((cx, cz));
                }
                Shuffle(cands, rng);

                for (int k = 0; k < cands.Count; k++)
                {
                    var (tx, tz) = cands[k];
                    if (TooCloseToAny(tx, tz, trapCoords, CryptTuning.TrapMinSpacing)) continue;
                    if (!TryPlaceAvoidableTrap(map, tx, tz, -1, cor.Id, dmgShare, rng, occupied, trapMask, trapCoords, w))
                        continue;
                    placed++;
                    break;
                }
            }
        }

        static int RollTrapTarget(Rarity eff, Random rng)
        {
            switch (eff)
            {
                case Rarity.Common:
                    return rng.NextDouble() < CryptTuning.CommonCorridorTrapChance ? 1 : 0;
                case Rarity.Uncommon:
                    return rng.Next(CryptTuning.UncommonMinTraps, CryptTuning.UncommonMaxTraps + 1);
                case Rarity.Rare:
                    return rng.Next(CryptTuning.RareMinTraps, CryptTuning.RareMaxTraps + 1);
                case Rarity.Epic:
                    return rng.Next(CryptTuning.EpicMinTraps, CryptTuning.EpicMaxTraps + 1);
                default:
                    return rng.Next(CryptTuning.LegendaryMinTraps, CryptTuning.LegendaryMaxTraps + 1);
            }
        }

        static bool TryPlaceAvoidableTrap(CryptMap map, int tx, int tz, int roomId, int corridorId,
            float dmgShare, Random rng, bool[] occupied, bool[] trapMask, List<(int X, int Z)> trapCoords, int w)
        {
            int idx = tz * w + tx;
            trapMask[idx] = true;
            if (!AllMainRoomsReachableAvoiding(map, trapMask, blockedRoomId: -1))
            {
                trapMask[idx] = false;
                return false;
            }

            occupied[idx] = true;
            trapCoords.Add((tx, tz));
            map.Spots.Add(new CryptSpot
            {
                Kind = CryptSpotKind.Trap,
                X = tx,
                Z = tz,
                RoomId = roomId,
                CorridorId = corridorId,
                Trap = (CryptTrapKind)rng.Next(CryptTuning.TrapKindCount),
                TrapDamageShare = dmgShare,
            });
            return true;
        }

        static bool AdjacentToDoor(CryptMap map, int x, int z)
        {
            for (int i = 0; i < Dir4.Length; i++)
                if (map.At(x + Dir4[i].dx, z + Dir4[i].dz) == CryptGround.Door) return true;
            return false;
        }

        static void PlaceFoes(CryptMap map, Rarity effRarity, Random rng, bool[] occupied, int w, int h)
        {
            var regularFoeSpots = new List<CryptSpot>();
            bool hasSpecter = false;

            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                // Safe rooms and secret rooms never hold foes.
                if (r.Kind == CryptRoomKind.Entrance || r.Kind == CryptRoomKind.Antechamber || r.Kind == CryptRoomKind.Secret)
                    continue;
                // Guarded chambers already hold their construct guardian.
                if (r.Guarded) continue;

                if (r.Kind == CryptRoomKind.Tomb)
                {
                    if (effRarity == Rarity.Legendary)
                    {
                        // Royal Boss stands in front of the sarcophagus, with an undead escort.
                        var bossCell = FindNearestFreeInRoom(r, r.CenterX, r.CenterZ, map, occupied);
                        if (bossCell.HasValue)
                        {
                            occupied[bossCell.Value.Z * w + bossCell.Value.X] = true;
                            map.Spots.Add(new CryptSpot
                            {
                                Kind = CryptSpotKind.Foe,
                                X = bossCell.Value.X,
                                Z = bossCell.Value.Z,
                                RoomId = r.Id,
                                Foe = CryptFoe.Boss,
                            });
                        }

                        int escorts = rng.Next(CryptTuning.TombBossEscortMin, CryptTuning.TombBossEscortMax + 1);
                        for (int e = 0; e < escorts; e++)
                        {
                            var foe = rng.NextDouble() < CryptTuning.BossEscortSpecterChance
                                ? CryptFoe.Specter
                                : CryptFoe.SkeletonArcher;
                            if (PlaceSingleFoeInRoom(r, foe, map, rng, occupied, w, out var spot))
                            {
                                regularFoeSpots.Add(spot);
                                if (foe == CryptFoe.Specter) hasSpecter = true;
                            }
                        }
                    }
                    else
                    {
                        int tombFoes = RollTombFoeCount(effRarity, rng);
                        for (int k = 0; k < tombFoes; k++)
                        {
                            var foe = RollFoeKind(effRarity, rng);
                            if (PlaceSingleFoeInRoom(r, foe, map, rng, occupied, w, out var spot))
                            {
                                regularFoeSpots.Add(spot);
                                if (foe == CryptFoe.Specter) hasSpecter = true;
                            }
                        }
                    }
                    continue;
                }

                int count = 0;
                if (r.Kind == CryptRoomKind.Niches || r.Kind == CryptRoomKind.Ossuary)
                    count = RollCombatFoeCount(effRarity, rng);
                else if (r.Kind == CryptRoomKind.TrapHall && effRarity >= Rarity.Rare)
                    count = rng.NextDouble() < CryptTuning.RareTrapHallFoeChance ? 1 : 0;
                else if (r.Kind == CryptRoomKind.Treasure && effRarity >= Rarity.Rare)
                    count = rng.NextDouble() < CryptTuning.RareTreasureFoeChance ? 1 : 0;

                for (int k = 0; k < count; k++)
                {
                    var foe = RollFoeKind(effRarity, rng);
                    if (PlaceSingleFoeInRoom(r, foe, map, rng, occupied, w, out var spot))
                    {
                        regularFoeSpots.Add(spot);
                        if (foe == CryptFoe.Specter) hasSpecter = true;
                    }
                }
            }

            // Guarantee at least one Specter from Rare upward.
            if (effRarity >= Rarity.Rare && !hasSpecter && regularFoeSpots.Count > 0)
            {
                regularFoeSpots[rng.Next(regularFoeSpots.Count)].Foe = CryptFoe.Specter;
            }
        }

        static bool PlaceSingleFoeInRoom(CryptRoom r, CryptFoe foe, CryptMap map, Random rng,
            bool[] occupied, int w, out CryptSpot created)
        {
            created = null;
            var free = new List<(int X, int Z)>();
            for (int z = r.MinZ; z <= r.MaxZ; z++)
            {
                for (int x = r.MinX; x <= r.MaxX; x++)
                {
                    int idx = z * w + x;
                    if (!map.Nav.Walkable(x, z) || occupied[idx]) continue;
                    if (map.Ground[idx] == CryptGround.Door || map.Ground[idx] == CryptGround.Stairs) continue;
                    free.Add((x, z));
                }
            }
            if (free.Count == 0) return false;
            Shuffle(free, rng);

            // Prefer cells with comfortable spacing from other foes in the same room.
            (int X, int Z) pick = free[0];
            int minSpSq = CryptTuning.PreferredFoeSpacing * CryptTuning.PreferredFoeSpacing;
            for (int i = 0; i < free.Count; i++)
            {
                var cand = free[i];
                bool spaced = true;
                for (int s = 0; s < map.Spots.Count; s++)
                {
                    var sp = map.Spots[s];
                    if (sp.RoomId != r.Id || sp.Kind != CryptSpotKind.Foe) continue;
                    int dx = cand.X - sp.X, dz = cand.Z - sp.Z;
                    if (dx * dx + dz * dz < minSpSq) { spaced = false; break; }
                }
                if (spaced) { pick = cand; break; }
            }

            occupied[pick.Z * w + pick.X] = true;
            created = new CryptSpot
            {
                Kind = CryptSpotKind.Foe,
                X = pick.X,
                Z = pick.Z,
                RoomId = r.Id,
                Foe = foe,
            };
            map.Spots.Add(created);
            return true;
        }

        static int RollCombatFoeCount(Rarity eff, Random rng)
        {
            switch (eff)
            {
                case Rarity.Common: return rng.Next(CryptTuning.CommonFoesMin, CryptTuning.CommonFoesMax + 1);
                case Rarity.Uncommon: return rng.Next(CryptTuning.UncommonFoesMin, CryptTuning.UncommonFoesMax + 1);
                case Rarity.Rare: return rng.Next(CryptTuning.RareFoesMin, CryptTuning.RareFoesMax + 1);
                case Rarity.Epic: return rng.Next(CryptTuning.EpicFoesMin, CryptTuning.EpicFoesMax + 1);
                default: return rng.Next(CryptTuning.LegendaryFoesMin, CryptTuning.LegendaryFoesMax + 1);
            }
        }

        static int RollTombFoeCount(Rarity eff, Random rng)
        {
            switch (eff)
            {
                case Rarity.Common: return rng.Next(CryptTuning.TombFoesCommonMin, CryptTuning.TombFoesCommonMax + 1);
                case Rarity.Uncommon: return CryptTuning.TombFoesUncommon;
                default: return rng.Next(CryptTuning.TombFoesRareMin, CryptTuning.TombFoesRareMax + 1);
            }
        }

        static CryptFoe RollFoeKind(Rarity eff, Random rng)
        {
            double r = rng.NextDouble();
            switch (eff)
            {
                case Rarity.Common:
                    return r < CryptTuning.CommonZombieChance ? CryptFoe.Zombie : CryptFoe.Skeleton;
                case Rarity.Uncommon:
                    if (r < CryptTuning.UncommonZombieChance) return CryptFoe.Zombie;
                    if (r < CryptTuning.UncommonZombieChance + CryptTuning.UncommonSkeletonChance) return CryptFoe.Skeleton;
                    return CryptFoe.SkeletonArcher;
                case Rarity.Rare:
                    if (r < CryptTuning.RareZombieChance) return CryptFoe.Zombie;
                    if (r < CryptTuning.RareZombieChance + CryptTuning.RareSkeletonChance) return CryptFoe.Skeleton;
                    if (r < CryptTuning.RareZombieChance + CryptTuning.RareSkeletonChance + CryptTuning.RareArcherChance)
                        return CryptFoe.SkeletonArcher;
                    return CryptFoe.Specter;
                case Rarity.Epic:
                    if (r < CryptTuning.EpicZombieChance) return CryptFoe.Zombie;
                    if (r < CryptTuning.EpicZombieChance + CryptTuning.EpicSkeletonChance) return CryptFoe.Skeleton;
                    if (r < CryptTuning.EpicZombieChance + CryptTuning.EpicSkeletonChance + CryptTuning.EpicArcherChance)
                        return CryptFoe.SkeletonArcher;
                    return CryptFoe.Specter;
                default:
                    if (r < CryptTuning.LegendaryZombieChance) return CryptFoe.Zombie;
                    if (r < CryptTuning.LegendaryZombieChance + CryptTuning.LegendarySkeletonChance) return CryptFoe.Skeleton;
                    if (r < CryptTuning.LegendaryZombieChance + CryptTuning.LegendarySkeletonChance + CryptTuning.LegendaryArcherChance)
                        return CryptFoe.SkeletonArcher;
                    return CryptFoe.Specter;
            }
        }

        static void PlaceNotes(CryptMap map, Rarity effRarity, Random rng, bool[] occupied, int w, int h)
        {
            var (minNotes, maxNotes) = CryptTuning.NoteCountBounds(effRarity);
            int target = rng.Next(minNotes, maxNotes + 1);

            // Prefer non-secret rooms first so every note is immediately reachable, and spread across distinct rooms.
            var preferredRooms = new List<CryptRoom>();
            var fallbackRooms = new List<CryptRoom>();
            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                if (r.Secret) { fallbackRooms.Add(r); continue; }
                if (r.Kind == CryptRoomKind.Antechamber || r.Kind == CryptRoomKind.Niches
                    || r.Kind == CryptRoomKind.Ossuary || r.Kind == CryptRoomKind.Treasure
                    || r.Kind == CryptRoomKind.SealedChamber)
                {
                    preferredRooms.Add(r);
                }
                else
                {
                    fallbackRooms.Add(r);
                }
            }
            Shuffle(preferredRooms, rng);
            Shuffle(fallbackRooms, rng);
            preferredRooms.AddRange(fallbackRooms);

            int placed = 0;
            for (int i = 0; i < preferredRooms.Count && placed < target; i++)
            {
                if (PlaceNoteInRoom(preferredRooms[i], map, rng, occupied, w))
                    placed++;
            }
            // Second pass if target exceeds room count.
            for (int i = 0; i < preferredRooms.Count && placed < target; i++)
            {
                if (PlaceNoteInRoom(preferredRooms[i], map, rng, occupied, w))
                    placed++;
            }
        }

        static bool PlaceNoteInRoom(CryptRoom r, CryptMap map, Random rng, bool[] occupied, int w)
        {
            var edgeCells = new List<(int X, int Z)>();
            var innerCells = new List<(int X, int Z)>();

            for (int z = r.MinZ; z <= r.MaxZ; z++)
            {
                for (int x = r.MinX; x <= r.MaxX; x++)
                {
                    int idx = z * w + x;
                    if (!map.Nav.Walkable(x, z) || occupied[idx]) continue;
                    if (map.Ground[idx] == CryptGround.Door || map.Ground[idx] == CryptGround.Stairs) continue;
                    bool onEdge = x == r.MinX || x == r.MaxX || z == r.MinZ || z == r.MaxZ;
                    if (onEdge && !AdjacentToDoor(map, x, z)) edgeCells.Add((x, z));
                    else innerCells.Add((x, z));
                }
            }

            var pool = edgeCells.Count > 0 ? edgeCells : innerCells;
            if (pool.Count == 0) return false;
            var (nx, nz) = pool[rng.Next(pool.Count)];
            occupied[nz * w + nx] = true;
            map.Spots.Add(new CryptSpot
            {
                Kind = CryptSpotKind.Note,
                X = nx,
                Z = nz,
                RoomId = r.Id,
            });
            return true;
        }

        static void PopulateNavGraph(CryptMap map, List<PlacedSecretDoor> placedSecrets)
        {
            var nav = map.Nav;
            nav.CoreChamberId = map.TombRoomId;

            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                nav.Chambers.Add(new CaveChamber
                {
                    Id = r.Id,
                    Kind = MapToDungeonRoomKind(r.Kind),
                    PlanRoom = -1,
                    X = r.CenterX,
                    Z = r.CenterZ,
                    Radius = Math.Min(r.Width, r.Depth) * 0.5f,
                    Depth = 0f,
                    DeadEnd = r.DeadEnd,
                    OnSpine = r.OnSpine,
                    Secret = r.Secret,
                    SecretIndex = r.SecretDoorIndex,
                });
            }

            for (int i = 0; i < map.Corridors.Count; i++)
            {
                var c = map.Corridors[i];
                var passage = new CavePassage
                {
                    From = c.FromRoomId,
                    To = c.ToRoomId,
                    OnSpine = c.OnSpine,
                    Kind = PassageKind.Tube,
                    HalfWidth = c.Width / 2,
                };
                passage.CentreLine.AddRange(c.CentreLine);
                nav.Passages.Add(passage);
            }

            for (int i = 0; i < placedSecrets.Count; i++)
            {
                var ps = placedSecrets[i];
                var door = new CaveSecretDoor
                {
                    ChamberId = ps.SecretRoomId,
                    HostChamberId = ps.HostRoomId,
                    Trigger = ps.Trigger,
                    HintKind = ps.HintKind,
                    HintCell = ps.HintCell,
                    IsOpen = false,
                };
                door.Cells.AddRange(ps.Cells);
                nav.SecretDoors.Add(door);
            }
        }

        static DungeonRoomKind MapToDungeonRoomKind(CryptRoomKind kind)
        {
            switch (kind)
            {
                case CryptRoomKind.Entrance: return DungeonRoomKind.Entrance;
                case CryptRoomKind.Antechamber: return DungeonRoomKind.Safe;
                case CryptRoomKind.Treasure:
                case CryptRoomKind.Secret: return DungeonRoomKind.Chest;
                case CryptRoomKind.Tomb: return DungeonRoomKind.Boss;
                default: return DungeonRoomKind.Combat;
            }
        }

        // ---------- 4. Validation ----------

        static bool ValidateCrypt(CryptMap map, Rarity eff)
        {
            if (map == null || map.Nav == null || map.Nav.Relief) return false;
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height;
            int border = CryptTuning.Border;

            // 1. Walls close the map around the entire outer border.
            for (int z = 0; z < h; z++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x >= border && x < w - border && z >= border && z < h - border) continue;
                    int idx = z * w + x;
                    if (map.Ground[idx] != CryptGround.Wall || nav.Cells[idx] != CaveCell.Rock)
                        return false;
                }
            }

            // 2. Room count and required room kinds.
            var (minRooms, maxRooms) = CryptTuning.RoomCountBounds(eff);
            int mainCount = map.MainRoomCount;
            if (mainCount < minRooms || mainCount > maxRooms) return false;

            int entrances = 0, tombs = 0, trapHalls = 0, antechambers = 0, sealedChambers = 0, treasures = 0, secrets = 0;
            for (int i = 0; i < map.Rooms.Count; i++)
            {
                switch (map.Rooms[i].Kind)
                {
                    case CryptRoomKind.Entrance: entrances++; break;
                    case CryptRoomKind.Tomb: tombs++; break;
                    case CryptRoomKind.TrapHall: trapHalls++; break;
                    case CryptRoomKind.Antechamber: antechambers++; break;
                    case CryptRoomKind.SealedChamber: sealedChambers++; break;
                    case CryptRoomKind.Treasure: treasures++; break;
                    case CryptRoomKind.Secret: secrets++; break;
                }
            }
            if (entrances != 1 || tombs != 1) return false;
            if (eff >= Rarity.Uncommon && trapHalls < 1) return false;
            if (eff >= Rarity.Rare && (antechambers < 1 || sealedChambers < 1 || treasures < 1 || !map.HasLoop)) return false;
            if (eff >= Rarity.Rare && map.Corridors.Count < mainCount) return false;
            if (eff >= Rarity.Epic && (secrets < 1 || nav.SecretDoors.Count < 1)) return false;

            // 3. No overlapping spots, every spot walkable, foes/guardians/notes/traps match rules.
            var spotCells = new HashSet<(int X, int Z)>();
            int specters = 0, guardians = 0, greaterGuardians = 0, bosses = 0, notes = 0, traps = 0;
            float wantTrapDmg = CryptTuning.TrapDamageFor(eff);
            var trapMask = new bool[w * h];

            for (int i = 0; i < map.Spots.Count; i++)
            {
                var s = map.Spots[i];
                if (!nav.InBounds(s.X, s.Z) || !nav.Walkable(s.X, s.Z)) return false;
                if (!spotCells.Add((s.X, s.Z))) return false;

                var room = s.RoomId >= 0 ? map.RoomById(s.RoomId) : null;
                if (s.Kind == CryptSpotKind.Foe)
                {
                    if (room != null && (room.Kind == CryptRoomKind.Entrance || room.Kind == CryptRoomKind.Antechamber || room.Kind == CryptRoomKind.Secret))
                        return false;
                    if (eff == Rarity.Common && s.Foe != CryptFoe.Zombie && s.Foe != CryptFoe.Skeleton)
                        return false;
                    if (s.Foe == CryptFoe.Specter) specters++;
                    else if (s.Foe == CryptFoe.Guardian) guardians++;
                    else if (s.Foe == CryptFoe.GreaterGuardian) greaterGuardians++;
                    else if (s.Foe == CryptFoe.Boss)
                    {
                        if (s.RoomId != map.TombRoomId) return false;
                        bosses++;
                    }
                }
                else if (s.Kind == CryptSpotKind.Trap)
                {
                    if (room != null && room.Kind != CryptRoomKind.TrapHall) return false;
                    if (Math.Abs(s.TrapDamageShare - wantTrapDmg) > 1e-4f) return false;
                    trapMask[s.Z * w + s.X] = true;
                    traps++;
                }
                else if (s.Kind == CryptSpotKind.Note)
                {
                    notes++;
                }
            }

            if (eff == Rarity.Rare && (specters < 1 || guardians != CryptTuning.RareGuardianCount || greaterGuardians != 0 || bosses != 0))
                return false;
            if (eff == Rarity.Epic && (specters < 1 || guardians != CryptTuning.EpicGuardianCount || greaterGuardians != 0 || bosses != 0))
                return false;
            if (eff == Rarity.Legendary && (specters < 1 || guardians != 0 || greaterGuardians < CryptTuning.LegendaryMinGuardians || bosses != 1))
                return false;
            if (eff <= Rarity.Uncommon && (guardians != 0 || greaterGuardians != 0 || bosses != 0))
                return false;

            var (minNotes, _) = CryptTuning.NoteCountBounds(eff);
            if (notes < minNotes) return false;
            if (eff >= Rarity.Uncommon && traps < 1) return false;

            // 4. Blocking props never overlap each other or any spot.
            var propBlocked = new HashSet<(int X, int Z)>();
            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                for (int dz = 0; dz < p.Depth; dz++)
                {
                    for (int dx = 0; dx < p.Width; dx++)
                    {
                        int px = p.X + dx, pz = p.Z + dz;
                        if (!nav.InBounds(px, pz)) return false;
                        if (!propBlocked.Add((px, pz))) return false;
                        if (spotCells.Contains((px, pz))) return false;
                        if (p.Blocking && nav.Walkable(px, pz)) return false;
                        if (!p.Blocking && !nav.Walkable(px, pz)) return false;
                    }
                }
            }

            // 5. Reachability before opening secret doors via CaveFlow.
            var flow = new CaveFlow(nav, map.Stairs.X, map.Stairs.Z, w * h);
            var tomb = map.Rooms[map.TombRoomId];
            int tombDist = flow.DistanceAt(tomb.CenterX, tomb.CenterZ);
            if (tombDist <= 0) return false;

            int maxMainDist = 0;
            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                int d = flow.DistanceAt(r.CenterX, r.CenterZ);
                if (r.Secret)
                {
                    if (d >= 0) return false; // Secret room must stay sealed before OpenSecret.
                }
                else
                {
                    if (d < 0) return false;
                    if (d > maxMainDist) maxMainDist = d;
                    if (r.OnSpine && r.Id != tomb.Id && d >= tombDist) return false;
                }
            }

            // Tomb is the farthest or near-farthest room along the main route.
            if (tombDist < (int)(maxMainDist * CryptTuning.TombMinFarthestRatio)) return false;

            for (int i = 0; i < map.Spots.Count; i++)
            {
                var s = map.Spots[i];
                bool inSecret = s.RoomId >= 0 && map.Rooms[s.RoomId].Secret;
                int d = flow.DistanceAt(s.X, s.Z);
                if (inSecret)
                {
                    if (d >= 0) return false;
                }
                else
                {
                    if (d < 0) return false;
                }
            }

            // 6. Uncommon+: at least one trap followed later by a chest.
            if (eff >= Rarity.Uncommon)
            {
                int minTrapDist = int.MaxValue;
                int maxChestDist = -1;
                for (int i = 0; i < map.Spots.Count; i++)
                {
                    var s = map.Spots[i];
                    if (s.RoomId >= 0 && map.Rooms[s.RoomId].Secret) continue;
                    int d = flow.DistanceAt(s.X, s.Z);
                    if (s.Kind == CryptSpotKind.Trap && d < minTrapDist) minTrapDist = d;
                    if (s.Kind == CryptSpotKind.Chest && d > maxChestDist) maxChestDist = d;
                }
                if (minTrapDist >= maxChestDist) return false;
            }

            // 7. Every trap is avoidable (all non-secret rooms remain reachable when trap cells are avoided).
            if (traps > 0 && !AllMainRoomsReachableAvoiding(map, trapMask, blockedRoomId: -1))
                return false;

            // 8. Every guardian stands between the route and what it guards; SealedChamber is optional to reach Tomb.
            for (int i = 0; i < map.Spots.Count; i++)
            {
                var s = map.Spots[i];
                if (s.Kind != CryptSpotKind.Foe || (s.Foe != CryptFoe.Guardian && s.Foe != CryptFoe.GreaterGuardian))
                    continue;
                if (s.GuardsRoomId < 0 || s.GuardedX < 0 || s.GuardedZ < 0) return false;
                int gDist = flow.DistanceAt(s.X, s.Z);
                int chestDist = flow.DistanceAt(s.GuardedX, s.GuardedZ);
                if (gDist < 0 || chestDist < 0 || gDist >= chestDist) return false;
            }

            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                if (r.Kind != CryptRoomKind.SealedChamber) continue;
                if (!TombReachableWithoutRoom(map, r.Id)) return false;
            }

            // 9. Secret rooms and their spots become reachable once secret doors open (checked without mutating Nav).
            if (nav.SecretDoors.Count > 0 && !AllSecretsReachableWhenOpened(map))
                return false;

            return true;
        }

        static bool AllMainRoomsReachableAvoiding(CryptMap map, bool[] avoidMask, int blockedRoomId)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height;
            int sx = map.Stairs.X, sz = map.Stairs.Z;
            if (!nav.Walkable(sx, sz) || (avoidMask != null && avoidMask[sz * w + sx])) return false;

            var visited = new bool[w * h];
            var q = new Queue<(int X, int Z)>();
            visited[sz * w + sx] = true;
            q.Enqueue((sx, sz));

            while (q.Count > 0)
            {
                var (cx, cz) = q.Dequeue();
                for (int i = 0; i < Dir4.Length; i++)
                {
                    int nx = cx + Dir4[i].dx;
                    int nz = cz + Dir4[i].dz;
                    if (!nav.Walkable(nx, nz)) continue;
                    int idx = nz * w + nx;
                    if (visited[idx]) continue;
                    if (avoidMask != null && avoidMask[idx]) continue;
                    if (blockedRoomId >= 0 && map.RoomGrid[idx] == blockedRoomId) continue;
                    visited[idx] = true;
                    q.Enqueue((nx, nz));
                }
            }

            for (int i = 0; i < map.Rooms.Count; i++)
            {
                var r = map.Rooms[i];
                if (r.Secret || r.Id == blockedRoomId) continue;
                if (!visited[r.CenterZ * w + r.CenterX]) return false;
            }
            return true;
        }

        static bool TombReachableWithoutRoom(CryptMap map, int blockedRoomId)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height;
            var tomb = map.Rooms[map.TombRoomId];
            int sx = map.Stairs.X, sz = map.Stairs.Z;

            var visited = new bool[w * h];
            var q = new Queue<(int X, int Z)>();
            visited[sz * w + sx] = true;
            q.Enqueue((sx, sz));

            while (q.Count > 0)
            {
                var (cx, cz) = q.Dequeue();
                if (cx == tomb.CenterX && cz == tomb.CenterZ) return true;
                for (int i = 0; i < Dir4.Length; i++)
                {
                    int nx = cx + Dir4[i].dx;
                    int nz = cz + Dir4[i].dz;
                    if (!nav.Walkable(nx, nz)) continue;
                    int idx = nz * w + nx;
                    if (visited[idx] || map.RoomGrid[idx] == blockedRoomId) continue;
                    visited[idx] = true;
                    q.Enqueue((nx, nz));
                }
            }
            return false;
        }

        static bool AllSecretsReachableWhenOpened(CryptMap map)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height;
            var secretPass = new bool[w * h];
            for (int i = 0; i < nav.SecretDoors.Count; i++)
            {
                var d = nav.SecretDoors[i];
                for (int j = 0; j < d.Cells.Count; j++)
                {
                    var (x, z) = d.Cells[j];
                    if (nav.InBounds(x, z)) secretPass[z * w + x] = true;
                }
            }

            bool Passable(int x, int z) => nav.InBounds(x, z) && (nav.Walkable(x, z) || secretPass[z * w + x]);

            var visited = new bool[w * h];
            var q = new Queue<(int X, int Z)>();
            visited[map.Stairs.Z * w + map.Stairs.X] = true;
            q.Enqueue(map.Stairs);

            while (q.Count > 0)
            {
                var (cx, cz) = q.Dequeue();
                for (int i = 0; i < Dir8.Length; i++)
                {
                    int dx = Dir8[i].dx, dz = Dir8[i].dz;
                    int nx = cx + dx, nz = cz + dz;
                    if (!Passable(nx, nz)) continue;
                    if (dx != 0 && dz != 0 && (!Passable(cx + dx, cz) || !Passable(cx, cz + dz))) continue;
                    int idx = nz * w + nx;
                    if (visited[idx]) continue;
                    visited[idx] = true;
                    q.Enqueue((nx, nz));
                }
            }

            for (int i = 0; i < map.Rooms.Count; i++)
                if (map.Rooms[i].Secret && !visited[map.Rooms[i].CenterZ * w + map.Rooms[i].CenterX]) return false;

            for (int i = 0; i < map.Spots.Count; i++)
                if (!visited[map.Spots[i].Z * w + map.Spots[i].X]) return false;

            return true;
        }

        // ---------- Helpers ----------

        static List<(int X, int Z)> CollectRoomFloorCells(CryptRoom r, CryptMap map,
            bool[] occupied, bool[] protectedCell, bool allowNiche)
        {
            var list = new List<(int X, int Z)>();
            int w = map.Nav.Width;
            int minX = allowNiche ? Math.Max(0, r.MinX - 1) : r.MinX;
            int maxX = allowNiche ? Math.Min(w - 1, r.MaxX + 1) : r.MaxX;
            int minZ = allowNiche ? Math.Max(0, r.MinZ - 1) : r.MinZ;
            int maxZ = allowNiche ? Math.Min(map.Nav.Height - 1, r.MaxZ + 1) : r.MaxZ;

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int idx = z * w + x;
                    if (map.RoomGrid[idx] != r.Id) continue;
                    if (!map.Nav.Walkable(x, z) || occupied[idx] || protectedCell[idx]) continue;
                    var g = map.Ground[idx];
                    if (g == CryptGround.Floor || (allowNiche && g == CryptGround.Niche))
                        list.Add((x, z));
                }
            }
            return list;
        }

        static (int X, int Z)? FindNearestFreeInRoom(CryptRoom r, int tx, int tz, CryptMap map, bool[] occupied)
        {
            int w = map.Nav.Width;
            int bestDist = int.MaxValue;
            (int X, int Z)? best = null;
            for (int z = r.MinZ; z <= r.MaxZ; z++)
            {
                for (int x = r.MinX; x <= r.MaxX; x++)
                {
                    int idx = z * w + x;
                    if (!map.Nav.Walkable(x, z) || occupied[idx]) continue;
                    if (map.Ground[idx] == CryptGround.Door || map.Ground[idx] == CryptGround.Stairs) continue;
                    int d = Math.Abs(x - tx) + Math.Abs(z - tz);
                    if (d < bestDist) { bestDist = d; best = (x, z); }
                }
            }
            return best;
        }

        static (int X, int Z)? FindFarthestFreeInRoom(CryptRoom r, int fx, int fz, CryptMap map, bool[] occupied)
        {
            int w = map.Nav.Width;
            int bestDist = -1;
            (int X, int Z)? best = null;
            for (int z = r.MinZ; z <= r.MaxZ; z++)
            {
                for (int x = r.MinX; x <= r.MaxX; x++)
                {
                    int idx = z * w + x;
                    if (!map.Nav.Walkable(x, z) || occupied[idx]) continue;
                    if (map.Ground[idx] == CryptGround.Door || map.Ground[idx] == CryptGround.Stairs) continue;
                    int d = Math.Abs(x - fx) + Math.Abs(z - fz);
                    if (d > bestDist) { bestDist = d; best = (x, z); }
                }
            }
            return best;
        }

        static bool TooCloseToAny(int x, int z, List<(int X, int Z)> pts, int minDist)
        {
            int minSq = minDist * minDist;
            for (int i = 0; i < pts.Count; i++)
            {
                int dx = x - pts[i].X, dz = z - pts[i].Z;
                if (dx * dx + dz * dz < minSq) return true;
            }
            return false;
        }

        static void MarkProtectedDisk(bool[] mask, int w, int h, int cx, int cz, int radius)
        {
            int x0 = Math.Max(0, cx - radius), x1 = Math.Min(w - 1, cx + radius);
            int z0 = Math.Max(0, cz - radius), z1 = Math.Min(h - 1, cz + radius);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    mask[z * w + x] = true;
        }

        static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

        static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
