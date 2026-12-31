using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum Rank { F, E, D, C, B, A, S }

    public enum MissionResult { Success, Failure, Defeat, Partial }

    public enum Building { Table, MissionBoard, AppraisalCrystal, Tavern, DisplayCase, ShopCounter }

    // The 8 base classes. The only rule that reads it: which weapon families they wield (ClassWeapons).
    public enum AdventurerClass { Warrior, Knight, Brawler, Thief, Marksman, Sorcerer, Warlock, Healer }

    public enum Gender { Male, Female }

    // All money in the game is stored in copper (fields named Copper too).
    // 100 copper = 1 silver; 100 silver = 1 gold.
    public static class Currency
    {
        public static string Format(long copper)
        {
            if (copper < 0) return "-" + Format(-copper);
            long gold = copper / 10000, silver = copper / 100 % 100, rest = copper % 100;
            string text = (gold > 0 ? $"{gold}o " : "") + (silver > 0 ? $"{silver}p " : "") + (rest > 0 ? $"{rest}c" : "");
            return text == "" ? "0c" : text.TrimEnd();
        }
    }

    public class Adventurer
    {
        public string Name; // the first name, and everyone's identity: memories, seeds and saves use it, screens ShownName or WorldName
        public string Surname, Alias; // null: a viewer, or one from before aliases (Guild.EnsureNames)
        public bool Met;           // the player shook hands with them (Guild.ShakeHands)
        public bool RealNameKnown; // and they told their real name (Guild.LearnRealName)
        public int TraitsKnown;    // how many of Traits the player has found out by talking (Guild.LearnAbout)
        public bool GoalKnown;     // and whether they told what they are after
        public int TalkedDay = -1; // the day of the last «Hablar» with the player (PlayerTalk.CountTalk)
        public int LastNoteDay = -1; // the day of the last outgoing note sent to them (Guild.SendNote)
        public Gender Gender;
        public AdventurerClass Class;
        public ClassPath Path; // awakened class path (v0.2.3, Level 15+)
        public bool ClassPending; // reincarnated and not yet verified at the vocation crystal (Guild.VerifyClass)
        public Rank Rank;      // rises only through the ascension mission
        public int Level;      // rises with experience, within the levels of the current rank
        public int Experience; // toward the next level
        internal readonly int[] jobExperience = new int[GatherTuning.JobCount]; // per GatherJob, by enum index; internal: SaveFormat reads and restores it
        internal readonly int[] mainJobLevels = new int[ShowcaseTuning.MainJobCount]; // per MainJob, by enum index (0 = locked); internal: SaveFormat reads and restores it
        internal readonly int[] mainJobExperience = new int[ShowcaseTuning.MainJobCount]; // per MainJob, by enum index (0 while locked); internal: SaveFormat reads and restores it
        public int AscensionCooldown; // missions left to finish before trying the ascension again
        public int InjuredUntilDay;   // badly hurt: no missions before this guild day (Guild.IsInjured)
        public int Grudges;    // times ignored at the counter (DoorKnock reads them); each one also cost Guild.SnubHappiness
        public int Happiness = Guild.StartHappiness; // 0..100 (Guild.Happiness.cs): at 0 they leave the guild, unless Loyal
        public bool StarvedToday; // went hungry or thirsty since dawn (costs happiness at the next one); not saved
        public int BossRelation; // relationship with the Boss (-100..100; positive = likes the Boss)
        public int Copper;
        public int Gear; // gear level; lost on defeat
        public Weapon MainHand, OffHand; // a two-handed weapon goes in the main hand and leaves the off hand empty
        // The worn pieces, by GearSlot (null: the school uniform shows). The player's own character wears PlayerGear.Armour instead.
        public readonly GearItem[] Armour = new GearItem[GearTuning.SlotCount];
        // The civil clothes worn, by GearSlot (null: that piece of the school uniform shows). In the guild and the town only these
        // show, unless ArmourAtHome (null: nobody chose, their nature decides).
        public readonly GearItem[] Civil = new GearItem[GearTuning.CivilSlotCount];
        // The civil garments kept besides the ones worn (TailorTuning.WardrobeSize at most).
        public readonly List<GearItem> Wardrobe = new List<GearItem>();
        public bool? ArmourAtHome;
        public bool ShowsArmourAtHome => ArmourAtHome ?? (ViewerId == null && Traits != null && Traits.Contains(BraggartTrait));
        const string BraggartTrait = "braggart";
        public string ViewerId; // the stream viewer who summoned and commands it (chat user id); null for the guild's own NPCs
        public List<string> SkillPicks; // skills an old save had already given (SkillChoice.AutoPicks); null: none
        public string ChatName; // original chat name when renamed by moderation; null unless renamed
        public int LookSeed; // the look its viewer rolled with !estilo; 0: from ViewerId or Name
        public List<string> Traits; // personality trait ids from the narrative data (Guild.TraitsOf); null until given one
        public int? Tent; // presentation only: their pitch in the camp (the Game layer gives it); here so it saves with them
        // Resources they brought back and the guild did not buy (resource id -> units); the merchant takes them at dawn.
        public readonly Dictionary<string, int> Pack = new Dictionary<string, int>();
        // Units bought at the guild's display cases since dawn (the daily limit).
        public int SuppliesToday;
        // Survival needs: 100 = sated, 0 = starving; food pack kept separate from Pack so the dawn merchant never takes it.
        public double Hunger = NeedsTuning.Full, Thirst = NeedsTuning.Full, Social = NeedsTuning.Full;
        public readonly FoodBuffState FoodBuff = new FoodBuffState();
        // Water: full canteens, EmptyCanteens: the drunk ones. The player's own character keeps bread and canteens in PlayerGear.
        public int Bread, Water, EmptyCanteens, Wheat;
        public int Potions, Antidotes; // crafted consumables carried apart from the pack
        public bool BigPack;
        public bool HasTorch; // bought at the guild showcase; carried in caves when off-hand is free
        // The temple's blessing, kept until their next mission.
        public bool Blessed;
        public MemoryBook Memories = new MemoryBook();
        public Drive Drive = new Drive(); // its goal and mood (Drives.cs)

        public string ShownName => string.IsNullOrEmpty(Alias) ? Name : Alias; // what people call them and the guild's papers say
        public string RealName => string.IsNullOrEmpty(Surname) ? Name : $"{Name} {Surname}";
        // What the player can read over their head: a viewer always, anyone else nothing before shaking hands (null).
        public string WorldName => ViewerId == null && !Met ? null : ShownName;

        public bool IsStarving => Hunger <= 0 || Thirst <= 0;

        public bool CanWield(Weapon w) => ClassWeapons.CanWield(Class, w.Family);

        // Any one-handed weapon fits either hand; two-handed only alone in the main hand; off-hand-only items only in the off hand.
        public static bool CanHold(Weapon main, Weapon off) =>
            main?.Hands != Handedness.OffHandOnly && off?.Hands != Handedness.TwoHanded && !(main?.Hands == Handedness.TwoHanded && off != null);

        // Gear level follows the main hand (the off hand only when the main one is empty), as it did with a single weapon.
        public void Equip(Weapon main, Weapon off = null)
        {
            if (!CanHold(main, off)) throw new ArgumentException("Those two cannot be held together");
            MainHand = main;
            OffHand = off;
            var lead = main ?? off;
            if (lead != null) Gear = 1 + (int)lead.Rarity;
        }

        public Adventurer(string name, Rank rank = Rank.F) { Name = name; Rank = rank; Level = MinLevel(rank); }

        // Ranks F to A span LevelsPerTier levels each (F 1-15, E 16-30 ... A 76-90) and S the rest up to HeroLevel (91-100).
        public const int LevelsPerTier = 15, HeroLevel = 100;
        public static int TierSize(Rank rank) => rank == Rank.S ? HeroLevel - LevelsPerTier * (int)Rank.S : LevelsPerTier;
        public static int MinLevel(Rank rank) => LevelsPerTier * (int)rank + 1;
        public static int MaxLevel(Rank rank) => MinLevel(rank) + TierSize(rank) - 1;
        public int LevelInTier => Level - MinLevel(Rank) + 1; // 1 = fresh in the rank
        public bool IsHero => Level >= HeroLevel; // title only: no rule reads it

        public static int ExperienceToLevelUp(int level) => BossXp.ToNextLevel(level);

        public bool CanAscend => Rank < Rank.S && Level == MaxLevel(Rank) && AscensionCooldown == 0;

        // The level where they stop: the top of the rank (until they ascend) or the beta's.
        public int LevelCap => Math.Min(MaxLevel(Rank), BossXp.MaxLevel);

        // At the top level of the rank, experience is not banked: they must ascend to grow again.
        public void GainExperience(int amount)
        {
            if (Level > LevelCap) return; // from before the beta's cap: kept as they were
            Experience += amount;
            while (Level < LevelCap && Experience >= ExperienceToLevelUp(Level))
            {
                Experience -= ExperienceToLevelUp(Level);
                Level++;
            }
            if (Level >= LevelCap) Experience = 0;
        }

        public int JobExperience(GatherJob job)
        {
            int index = (int)job;
            return index >= 0 && index < jobExperience.Length ? jobExperience[index] : 0;
        }

        public int JobLevel(GatherJob job) => GatheringRules.LevelFromExperience(JobExperience(job));

        // Adds experience to one secondary job up to GatheringRules.MaxExperience. Returns levels gained.
        public int GainJobExperience(GatherJob job, int amount)
        {
            int index = (int)job;
            if (amount <= 0 || index < 0 || index >= jobExperience.Length) return 0;
            int before = GatheringRules.LevelFromExperience(jobExperience[index]);
            long next = (long)jobExperience[index] + amount;
            int maxXp = GatheringRules.MaxExperience;
            jobExperience[index] = next >= maxXp ? maxXp : (int)next;
            return GatheringRules.LevelFromExperience(jobExperience[index]) - before;
        }

        public int MainJobLevel(MainJob job)
        {
            int index = (int)job;
            return index >= 0 && index < mainJobLevels.Length ? mainJobLevels[index] : 0;
        }

        public int MainJobExperience(MainJob job)
        {
            int index = (int)job;
            return index >= 0 && index < mainJobExperience.Length && mainJobLevels[index] > 0 ? mainJobExperience[index] : 0;
        }

        // Adds experience to an unlocked principal job on the GatheringRules curve (1..100). Locked (level 0) ignores it. Returns levels gained.
        public int GainMainJobExperience(MainJob job, int amount)
        {
            int index = (int)job;
            if (amount <= 0 || index < 0 || index >= mainJobLevels.Length || mainJobLevels[index] <= 0) return 0;
            int before = mainJobLevels[index];
            long next = (long)mainJobExperience[index] + amount;
            int maxXp = GatheringRules.MaxExperience;
            mainJobExperience[index] = next >= maxXp ? maxXp : (int)next;
            mainJobLevels[index] = GatheringRules.LevelFromExperience(mainJobExperience[index]);
            return mainJobLevels[index] - before;
        }

        public bool HasMainJob
        {
            get
            {
                for (int i = 0; i < mainJobLevels.Length; i++)
                    if (mainJobLevels[i] > 0) return true;
                return false;
            }
        }

        public MainJob? PrimaryMainJob
        {
            get
            {
                for (int i = 0; i < mainJobLevels.Length; i++)
                    if (mainJobLevels[i] > 0) return (MainJob)i;
                return null;
            }
        }

        public void SetMainJobLevel(MainJob job, int level)
        {
            int index = (int)job;
            if (index < 0 || index >= mainJobLevels.Length) return;
            int clamped = Math.Clamp(level, 0, ShowcaseTuning.MaxMainJobLevel);
            mainJobLevels[index] = clamped;
            if (clamped == 0) mainJobExperience[index] = 0;
            else if (GatheringRules.LevelFromExperience(mainJobExperience[index]) != clamped)
                mainJobExperience[index] = GatheringRules.ExperienceForLevel(clamped);
        }

        internal void Ascend()
        {
            Rank++;
            Level = MinLevel(Rank);
            Experience = 0;
        }
    }

    public class Mission
    {
        public const int MaxParty = 4;
        public const Rank GroupJobMandatoryRank = Rank.C;
        public const double MinDifficulty = 0.8, MaxDifficulty = 1.3;
        public string Name;
        public Rank Rank;          // tier assigned by the Crown; public
        public bool IsDungeon;     // true: dungeon (with death risk). false: job, gathering or personal trip (all allow parties up to MaxParty)
        public int Reward;         // split evenly among the party
        public double Difficulty;  // multiplier within the tier (1 = average); the Boss only sees an estimate
        public bool IsAscension;   // dungeon that raises the party one rank; its Difficulty is for a full party (see Guild.SuccessChance)
        public int PostedDay;      // the day the Crown posted it as a daily contract; 0: not a contract (a job on demand, an ascension), never expires
        public bool Night;         // a night contract: only taken at night, harder and better paid (Guild.Day.cs)
        public NightFoe NightFoe;  // what the night finds there (Night.cs); Awake for a day contract
        public bool BloodMoon;     // empowered by a Blood Moon: harder and better paid
        public string Gathers;     // resource id for a gathering job; null otherwise
        public bool Personal;      // true for a personal trip (e.g. forest gathering): never on the board, unpaid
        public RivalStake Stake;   // a special Crown contract or a race with the rival guild (Guild.Rival.cs); None otherwise
        public Errand Errand;      // generated errand for rank F non-dungeon board jobs when Guild.Errands is set; null otherwise
        public int MissionId;      // unique id when created as a custom errand so letters can link across saves (0 = none)
        public bool Custom;        // true for boss/receptionist custom errands paid out of Escrow instead of Crown pay
        public int MinPartyOverride; // 0 = none; when > 0 overrides MinParty (clamped to ErrandBoardTuning.MaxPartySize)
        public bool DeliverToGuild;  // true when Bring goal deliveries go into Guild.Stock instead of disappearing
        public int LetterId;       // 0 = none; id of the request Letter this mission serves
        public int Escrow;         // copper already deducted from guild Copper for adventurers' wages

        // The dungeon behind this contract: the same one for the board that announces it and for whoever goes in. The pay stays out
        // of it, because a blood moon raises it between one and the other.
        public int DungeonSeed => SaveFormat.StableHash(FormattableString.Invariant($"{Name}/{Rank}/{PostedDay}/{Difficulty:F6}"));

        public int MinParty => MinPartyOverride > 0
            ? Math.Clamp(MinPartyOverride, 1, ErrandBoardTuning.MaxPartySize)
            : IsAscension ? 2
            : (!IsDungeon && Gathers == null && !Personal && Rank >= GroupJobMandatoryRank) ? 2 : 1;

        public Mission(string name, Rank rank, bool isDungeon, int reward, double difficulty = 1)
        {
            Name = name; Rank = rank; IsDungeon = isDungeon; Reward = reward; Difficulty = difficulty;
        }
    }

    public class AwayParty
    {
        public Mission Mission;
        public readonly List<Adventurer> Members = new List<Adventurer>();
        public double RemainingSeconds;
    }
}
