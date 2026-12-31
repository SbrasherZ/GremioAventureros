using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace AdventurersGuild.Core
{
    // Save format: plain data, no Unity types, so a server can keep the same JSON in a database.
    // Adding a field: just add it. Older saves lack it and it loads as the CLR default (0, null; field initializers do NOT run),
    // so read new fields with a fallback. Bump Version only when old saves need converting.
    public class SaveData
    {
        public int Version;
        public int Copper, Debt, ResourceValue;
        public int BossCopper; // version 66: the Boss's own money; 0 when missing
        public bool BossNeedsSaved; // v0.2.6: Boss hunger/thirst saved
        public double BossHunger;
        public double BossThirst;
        public List<int> UnlockedLicenses; // v0.2.8: GuildLicense enum indices
        public int ActivePet; // v0.3.0: GuildPetKind enum index
        public int PetBond;   // v0.3.0: 0..100 mascot bond
        public int CounterLevel; // version 88: 1..3; older saves: by the guild's rank
        public int WallLevel; // v0.3.0: 0..5 progressive town wall level
        public int NextTournamentDay; // version 86; older saves: 0, may hold one now
        public bool TavernWaiter;     // version 86; older saves: not hired
        public int MannequinWeapon;   // version 86: 1 + index in Storage of the weapon on show; 0: none
        public bool BareHall;         // version 86: the hall started empty; older saves: known by the counter they placed
        public int SecretInvasionPool; // v0.3.0: hidden invasion threat from neglected dungeons
        public int[] Built; // per Building, by enum index
        public List<AdventurerData> Adventurers;
        public List<MissionData> Board;
        public List<WeaponData> Storage;
        public List<PlacementData> Placements; // presentation only: mapped by the Game layer, ignored by the rules
        public List<PlacementData> StoredPieces; // version 80: decorative pieces taken down (Piece and Seed), placed again for free; older saves: none
        public int HallSeed; // look of the hall and its furniture (presentation only); missing in older saves: 0
        public int Reputation;            // with the Crown; missing before version 6: 0
        public Rank GuildRank;            // the guild's own rank; missing before version 6: F
        public List<RelationData> Relations; // affinity between two adventurers, by their index in Adventurers
        public List<CoupleData> Couples;     // pairs of adventurers in a couple, by their index in Adventurers; missing before version 28: none
        public List<DeedData> Deeds;      // the wall of deeds
        // Days, the Crown's daily contracts and the receptionist. Missing in older saves: day 0, so the first day dawns on
        // loading and the Crown posts its batch; the receptionist at the counter with the cautious policy.
        public int Day;
        public double DayTime;
        public bool ReceptionistDismissed; // pre-version 36; migrated to Receptionists on load
        public ReceptionPolicy Policy;
        // Version 36: hired receptionist shifts; missing before version 36.
        public List<ReceptionistData> Receptionists;
        // Version 7: named resources in stock, the market's seed, the plot price and the adventurers' homes.
        public List<StockData> Stock;
        public int MarketSeed;
        public int PlotPrice;           // missing before version 7: the default price
        public List<HomeData> Homes;
        // Version 8: the guild buys resources from the adventurers and sells them to the Crown or in its display cases.
        // Missing: the default buying price and markup, everything marked for the Crown, empty cases.
        public int? BuyShare, ShopMarkup;
        public List<StockData> Shop;
        public List<UseData> Uses;
        // Version 10: plan plot ids marked for business; missing or null means none.
        public int[] BusinessPlots;
        // Version 13: dungeon danger multipliers per rank; missing in older saves means 1.0 everywhere.
        public List<DangerData> DungeonDanger;
        // Version 19: weather plan for the current day; missing in older saves means null (rolled on first Advance).
        public WeatherData WeatherToday;
        public DayCountersData Today; // version 77: counters since dawn; null when missing (all 0)
        // Weapon buying policy: missing in older saves means defaults.
        public int? WeaponBuyShare, WeaponBuyMinRarity;
        public bool? BuyTopWeapons;
        // Version 23: Guild.SaleList; missing in older saves means empty.
        public List<SaleOfferData> SaleList;
        // Version 26: active price events (Crown orders, etc.); missing in older saves means none.
        public List<PriceEventData> Events;
        // Version 29: missions in flight (Away); older saves put them back on Board and load none here.
        public List<AwayData> Away;
        // Version 33: per-case display stalls; retired in version 59 (migrated to Listings/Stock/refund on load).
        public List<CaseData> Cases;
        // Version 59: resource listings sold from guild Stock at the Shop Counter.
        public List<ListingData> Listings;
        // Version 89: orders on their way from the Crown, and the ones repeated every dawn.
        public List<SupplyData> SupplyOrders;
        public List<StockData> StandingOrders;
        // Version 34: guild building sites on the esplanade; missing in older saves means none.
        public List<GuildSiteData> GuildSites;
        // Player character look: null in older saves means PlayerLook stays null.
        public string PlayerName;
        public string PlayerSurname, PlayerAlias; // version 68: null in older saves
        public List<AliasData> Aliases; // version 68: every alias given, by name; missing: none (Guild.EnsureNames gives them)
        public bool PlayerFemale;
        public List<LookValueData> PlayerLook;
        // Version 44: Expresividad, the player's idle stance and floor sit (IdleStances names); older saves: Normal and the first sit.
        public string PlayerIdleStance, PlayerSitStyle;
        // Version 39: the Boss's equipment and backpack; missing in older saves means the starter kit.
        public GearData PlayerGear;
        // Personal overflow storage (weapons and resources that did not fit in PlayerGear's backpack); missing in older saves means empty.
        public List<WeaponData> PlayerStorageWeapons;
        public List<StockData> PlayerStorageResources;
        // Version 40: the Boss's level and the seven stat values (Stat order); missing in older saves means level 1, nothing spent.
        public int PlayerLevel = StatTuning.MinLevel;
        public List<int> PlayerStats;
        public int PlayerExperience; // also version 40: experience toward the next level (0 when missing)
        public int PlayerGatheringExperience; // pre-version 56; migrated to PlayerJobExperience[Miner] on load
        public int[] PlayerJobExperience; // version 56: per GatherJob experience for the Boss (by enum index)
        public int[] PlayerMainJobs;      // version 57: per MainJob levels for the Boss (by enum index; 0 = locked)
        public int[] PlayerMainJobExperience; // version 61: per MainJob experience for the Boss (by enum index)
        public List<CraftDesign> Designs; // version 94: the player's book of designs (none when missing)
        public List<string> PlayerSkillPicks; // version 67: skills the player chose, in order (none when missing)
        public Dictionary<string, int> PlayerPassives; // version 67: PassiveId name -> rank (none when missing)
        public bool ClassPending;         // version 50: the player has not verified a class yet (false when missing)
        public AdventurerClass BossClass; // version 50: the class the Boss verified (Warrior when missing)
        public KingdomId Kingdom;         // version 51: chosen kingdom (KingdomId.None when missing)
        public string GuildName;          // version 51: guild name (Guild.DefaultGuildName when missing)
        public bool Hardcore;             // version 55: chosen at the founding (false when missing)
        public bool StreamerMode;         // version 74: chosen at the founding (false when missing)
        public double LastNpcArrivalHours; // version 74: missing: 0, so a guild with room gets its next NPC at once
        public Crest Crest;               // version 65: the guild's arms (from HallSeed when missing)
        public bool HallDoorClosed;       // version 65: false when missing
        public TutorialStep TutorialStep; // version 52: Boss tutorial step (Done for saves < 52)
        public bool TutorialGoldGranted;  // version 52: whether StartingCopper was already granted (true for saves < 52)
        public bool TutorialBuildOpened;  // version 52: whether build mode was opened during TutorialStep.BuildMode
        public bool CrownArmourPack;              // version 64: false when missing
        public List<GearItemData> ArmourStorage;  // version 64: the guild's armour; empty when missing
        public List<ArmourOfferData> ArmourSaleList; // version 64: pieces on sale; empty when missing
        public List<ErrandZoneData> ErrandZones; // version 54: reusable errand zones; missing before version 54: none
        public RivalGuild Rival; // version 71: the rival guild; missing: met at the next dawn, level with our reputation
        public int DungeonsCompleted; // version 70: player-led dungeon outings completed; missing before version 70: 0
        public List<LetterData> Letters; // version 76: inbox, notes and replies; missing before version 76: empty
        public List<PendingLetterReplyData> PendingReplies; // version 76: next-day replies queued; missing before version 76: empty
        public int NextLetterId;         // version 76: next assigned letter id; missing before version 76: 1
        public int CustomErrandCounter;  // version 76: deterministic seed counter for custom errands; missing before version 76: 0
        public int NextMissionId;        // version 76: next assigned custom mission id; missing before version 76: 1
        public List<BestiaryEntryData> Bestiary; // version 82: guild monster bestiary; empty when missing
        public List<TitleId> UnlockedTitles;     // version 84: earned isekai titles
        public TitleId EquippedTitle;            // version 84: active equipped title
        public ClassPath BossPath;               // version 84: awakened Boss class path
        public int OverflowPressure;             // version 85: uncleaned dungeon overflow pressure (0..100)
        public bool OverflowActive;              // version 85: overflow event active
        public WorldEventKind ActiveWorldEvent;  // version 85: multi-day world event
        public int WorldEventUntilDay;           // version 85
        public int FeastBuffUntilDay;            // version 85: tavern feast morale buff expiry day
        [IgnoreDataMember]
        public bool NeedsSaleListMigration;
    }

    public class BestiaryEntryData
    {
        public Species Species;
        public int Kills;
        public int EliteKills;
        public int BossKills;
        public int LastDefeatedDay;
    }

    public class ReceptionistData
    {
        public int Tier;
        public int Seed;
        public double ShiftEnd;
    }

    public class LookValueData
    {
        public string Id;
        public int Value;
    }

    public class GearItemData
    {
        public GearKind Kind;
        public WeaponData Weapon;
        public GearSlot Slot;
        public Armour Weight;
        public Rarity Rarity;
        public int Seed;
        public int Style;
        public string ResourceId; // Kind Resource only; missing otherwise
        public int Count;         // Kind Resource only: units in the stack
        // Version 45, stockings (Slot Stockings; Style is the StockingCatalog type): packed 0xRRGGBBAA colours; 0 when missing.
        public uint Tint, Tint2, BandTint, BowTint;
        // Version 48, gloves (Slot Gloves; Style is the GloveCatalog type): Tint, Tint2 and BandTint above plus these four; 0 when missing.
        public uint CuffTint, TrimTint, MetalTint, LeatherTint;
        public string Maker; // Version 69, armour: who made it; null when found, the Crown's or older
        public float Fuel;   // Version 81, torch: remaining burn seconds (<= 0 defaults to TorchBurnSeconds)
    }

    public class GearData
    {
        public List<GearItemData> Backpack;
        public GearItemData MainHand, OffHand;
        public List<GearItemData> Armour, Civil;
        public List<GearItemData> Wardrobe; // Version 94: garments kept; none when missing
        public int StockingSides; // Version 45: 0 both legs, 1 left only, 2 right only; 0 when missing
        public int GloveSides; // Version 48: the same for the gloves
        public bool ArmourAtHome; // Version 93: the armour shows in the guild too; false (civil clothes) when missing
        public bool TopTuckedIn; // Version 47: the uniform top tucked in; false (worn over) when missing
        public List<string> QuickBar; // Version 62: item ids of the action bar's item slots (null: an empty slot); empty when missing
        public List<string> AmmoChoice; // Version 63: the ammunition chosen per AmmoKind (resource ids; null: whatever is carried)
    }

    public class CaseData
    {
        public int Level;
        public List<StallData> Stalls;
    }

    public class GuildSiteData
    {
        public int SiteId;
        public GuildSiteKind Kind;
        public bool Building;
        public double BuildStartDay;
        public int Level;
        public bool Upgrading;
        public double UpgradeStartDay;
    }

    public class StallData
    {
        public string Resource;
        public int Target;
        public int Units;
        public int Price;
    }

    public class AwayData
    {
        public MissionData Mission;
        public List<int> Members; // indices in Adventurers
        public double RemainingSeconds;
    }

    public class PriceEventData
    {
        public string Kind;
        public string ResourceId;
        public double Multiplier;
        public int EndDay;
        public int Wanted, Delivered;
    }

    public class SaleOfferData
    {
        public WeaponData Weapon;
        public int Price;
    }

    public class ArmourOfferData
    {
        public GearItemData Piece;
        public int Price;
    }

    public class WeatherData
    {
        public double Cover;
        public bool Front;
        public double FrontHour, RainHour, RainEndHour;
        public bool Rains, Storm, Fog;
    }

    public class DangerData { public Rank Rank; public double Multiplier; }

    public class RelationData { public int A, B, Affinity; }

    public class CoupleData { public int A, B; }

    public class StockData { public string Id; public int Units; }

    public class ListingData { public string Id; public int Price, Units; } // Units: version 89, on the counter
    public class SupplyData { public string Id; public int Units; public double DueHours; }

    public class UseData { public string Id; public ResourceUse Use; }

    public class HomeData
    {
        public int Owner;         // index in Adventurers, or -1 for resale
        public int Plot;
        public HomeStage Stage;
        public bool Building;
        public double BuildStartDay;
        public int Seed;
        public bool ForSale;
        public bool IsShop;
        public bool GuildBuilt;
        public Trade Trade;
        public int Owed;
        public List<StockData> ShopStock;
        public List<StockData> Chest;
        public List<StockData> ShopForSale;
        public List<WeaponData> Weapons;
        public List<WeaponData> Scrap;
        public List<GearItemData> Armour; // Version 69, shops: pieces for sale; empty when missing
        public int DoorTurn;      // Version 78: the side the door faces; 0 (the front) when missing
    }

    public class DeedData
    {
        public DeedKind Kind;
        public Rank Rank;
        public string Text;
    }

    public class AdventurerData
    {
        public string Name;
        public Gender Gender; // missing before version 27: from the starting name table or NameGen.GuessGender
        public AdventurerClass Class;
        public Rank Rank;
        public int Level, Experience, AscensionCooldown, Copper, Gear;
        public WeaponData Weapon;  // main hand; the name single-weapon saves used, so their weapon lands there
        public WeaponData OffHand; // null (and missing before version 4): empty
        public string ViewerId; // null (and missing in older saves): one of the guild's own NPCs
        public string ChatName; // missing before version 58: null (not renamed)
        public int LookSeed;    // missing before version 73: 0 (the look from the user id or name)
        public List<string> Traits; // trait ids; missing before version 6: given from the user id or name (Guild.EnsureTraits)
        public int? Tent;           // their pitch in the camp; missing before version 7: given one on loading
        public List<StockData> Pack; // resources they carry; missing before version 8: none
        public double Hunger, Thirst; // missing before version 11: NeedsTuning.Full
        public int Bread, Water;      // missing before version 11: 0
        public int EmptyCanteens;     // missing before version 60: 0
        public int Wheat;             // missing before version 61: 0
        public double Social;         // missing before version 12: NeedsTuning.Full
        public int Grudges;           // missing before version 17: 0
        public int Happiness;         // missing before version 72: StartHappiness - SnubHappiness x Grudges (OldSaveHappiness)
        public int Potions, Antidotes; // missing before version 24: 0
        public bool BigPack;           // missing before version 24: false
        public bool HasTorch;
        public List<MemoryData> Memories; // missing before version 32: empty
        public Drive Drive;               // version 90: goal and mood; none when missing (the next dawn gives a goal)
        public int BossRelation;          // missing before version 42: 0
        public int GatheringExperience;   // pre-version 56; migrated to JobExperience[Miner] on load
        public int[] JobExperience;       // version 56: per GatherJob experience (by enum index)
        public int[] MainJobs;            // version 57: per MainJob levels (by enum index; 0 = locked)
        public int[] MainJobExperience;   // version 61: per MainJob experience (by enum index)
        public bool ClassPending;         // missing before version 50: false
        public int InjuredUntilDay;       // missing before version 55: 0 (healthy)
        public List<GearItemData> Armour; // version 64, by GearSlot: nothing worn when missing
        public List<string> SkillPicks;   // version 67: skills an older save had given (null when missing)
        public string Surname, Alias;     // version 68: given on loading when missing (Guild.EnsureNames)
        public bool Met, RealNameKnown;   // version 68: older saves have met those who already like the Boss enough
        public int TraitsKnown;           // version 92: older saves already showed everything of whom they had met
        public bool GoalKnown;            // version 92
        public List<GearItemData> Civil;  // version 93: by GearSlot; the school uniform when missing
        public List<GearItemData> Wardrobe; // version 94: garments kept; none when missing
        public bool? ArmourAtHome;        // version 93: null, nobody chose, when missing
        public int TalkedDay;             // version 75: the day of the last «Hablar» (-1, never, when missing)
        public int LastNoteDay;           // version 76: the day of the last outgoing note (-1, never, when missing)
        public bool Blessed;              // version 77: the temple's blessing; false when missing
        // Version 77, since dawn (loaded only when SaveData.Today is the save's day): display-case units bought, trainings, a fair stall.
        public int SuppliesToday, TrainingsToday;
        public bool RentsStallToday;
    }

    // Version 77: the guild's counters since dawn (Guild.*Today); loaded only when Day is the save's day.
    public class DayCountersData
    {
        public int Day;
        public int ResourceIncome, TownIncome, ShopIncome, PaidForResources, ResourcesToMerchant, ResourceMerchantPaid;
        public int FairSold, FairPaid, FairRent, WeaponsToMerchant, WeaponMerchantPaid, WeaponsSold, WeaponSales, SaleTax;
    }

    public class AliasData { public string Name, Alias; }

    public class MemoryData
    {
        public MemoryKind Kind;
        public string Other;
        public string Place;
        public int Day;
        public Feeling Feeling;
        public int Weight;
        public int Count;
        public string HeardFrom;
        public bool Exaggerated;
        public List<string> ToldTo;
    }

    // A weapon is rebuilt from its family and seeds. Rarity is passed back as the forced rarity: when it was not forced it equals
    // the rolled one, and the roll is consumed either way, so the result is identical.
    public class WeaponHistoryData
    {
        public string FinderName;
        public string OriginDungeon;
        public int Kills;
        public int BossKills;
        public int ForgedDay;
        public int TemperLevel;
        public Element EnchantmentElement;
    }

    public class WeaponData
    {
        public WeaponFamily Family; // missing before version 4: 0, a sword
        public int BlueprintSeed, ValueSeed;
        public Rarity Rarity;
        public int? AppraisedValue;
        public WeaponHistoryData History; // version 83: kills, temper, enchantment, origin
    }

    public class ErrandZoneData
    {
        public int Id, Seed, Uses;
        public string Root, MapId;
        public ErrandDistance Distance;
    }

    public class ErrandEnemyGroupData
    {
        public ErrandSpecies Species;
        public ErrandSpot Spot;
        public int Count;
    }

    public class ErrandGoalData
    {
        public ErrandGoalKind Kind;
        public ErrandSpot Spot;
        public string ItemId;
        public int Count;
    }

    public class ErrandData
    {
        public string TemplateId, MapId, Biome, SignerId, SignerName, Title, Body;
        public int Seed, Reward, Hours;
        public ErrandType Type;
        public Rank Rank;
        public bool Night;
        public ErrandDistance Distance;
        public int ZoneId; // 0 when no zone is attached
        public List<ErrandEnemyGroupData> Enemies;
        public List<ErrandGoalData> Goals;
        public List<ErrandSuspectData> Suspects; // Investigate suspects; missing in older saves: none (such an errand cannot be solved)
    }

    public class ErrandSuspectData
    {
        public string Id, Name;
        public List<string> Clues;
    }

    public class MissionData
    {
        public string Name;
        public Rank Rank;
        public bool IsDungeon;
        public int Reward;
        public double Difficulty;
        public bool IsAscension;
        public int PostedDay; // missing in older saves: 0, not a daily contract, never expires
        public bool Night;    // a night contract; missing before version 8: false
        public NightFoe NightFoe; // version 91: what the night finds there; missing: Awake, as every night contract was
        public bool BloodMoon; // empowered by a Blood Moon; missing before version 18: false
        public string Gathers; // resource id for a gathering job; missing before version 14: null
        public RivalStake Stake; // version 71: special Crown contract or rival race; missing: None
        public bool Personal;  // personal trip (never on the board, unpaid); missing in older saves: false
        public ErrandData Errand; // generated errand; missing before version 54: null
        public int MissionId;  // version 76: unique id for custom missions linked to letters; 0 when missing
        public bool Custom;    // version 76: custom errand paid from Escrow; false before version 76
        public int MinPartyOverride; // version 76: 0 = none, else overrides MinParty; 0 before version 76
        public bool DeliverToGuild;  // version 76: Bring items delivered to Stock; false before version 76
        public int LetterId;   // version 76: linked request letter id (0 = none)
        public int Escrow;     // version 76: copper held for adventurers' wages
    }

    public class LetterData
    {
        public int Id;
        public LetterKind Kind;
        public LetterState State;
        public string FromName, FromTitle, ToName;
        public string Subject, Body;
        public string ResourceId;
        public int Count;
        public int Offer;
        public int ArrivalDay, DueDay;
        public int MissionLink;
        public int AdventurerIndex;
        public string AdventurerName;
    }

    public class PendingLetterReplyData
    {
        public int DeliverDay;
        public string FromName, FromTitle, ToName;
        public string Subject, Body;
        public int AdventurerIndex;
        public string AdventurerName;
    }

    public class PlacementData
    {
        public Building Type;   // the building, when Piece is null
        public string Piece;    // a decorative piece (no rule effect), named by the Game layer; null for a building
        public int Seed;        // which variant of the piece; missing before version 5, derived from the position on loading
        public float X, Y, Z, Yaw; // world position and rotation around the vertical, in degrees
    }

    // Where the JSON text lives. Read returns null when there is no save.
    public interface ISaveRepository
    {
        string Read();
        void Write(string json);
        void SetAside(); // keeps an unreadable save out of the way without deleting it
    }

    public class MemorySaveRepository : ISaveRepository
    {
        public string Json, SetAsideJson;
        public string Read() => Json;
        public void Write(string json) => Json = json;
        public void SetAside() { SetAsideJson = Json; Json = null; }
    }

    public class FileSaveRepository : ISaveRepository
    {
        public readonly string Path;
        public FileSaveRepository(string path) { Path = path; }

        public string Read() => File.Exists(Path) ? File.ReadAllText(Path) : null;

        // Atomic: a crash mid-write leaves the previous save intact.
        public void Write(string json)
        {
            string temp = Path + ".tmp";
            File.WriteAllText(temp, json);
            if (File.Exists(Path)) File.Replace(temp, Path, Backup);
            else
            {
                File.Delete(Backup); // a new game in this slot: the old one's backup is not its past
                File.Move(temp, Path);
            }
        }

        string Backup => Path + ".bak"; // the save before the last one

        // The save before it, if there is one, takes its place.
        public void SetAside()
        {
            if (!File.Exists(Path)) return;
            string stem = $"{Path}.bad-{DateTime.Now:yyyyMMdd-HHmmss}", aside = stem;
            for (int n = 2; File.Exists(aside); n++) aside = $"{stem}-{n}"; // two bad saves in one second must not crash the start
            File.Move(Path, aside);
            if (File.Exists(Backup)) File.Move(Backup, Path);
        }
    }

    public static class SaveFormat
    {
        // 2: class, level and ascension cooldown; rank no longer comes from experience. 3: 15-level tiers up to level 100.
        // 4: weapon families and two hands; every older weapon is a sword, and an adventurer's one weapon is the main hand.
        // 5: placements carry a seed (older ones get one from their position), stand on the floor, and may be decorations.
        // 6: personality traits, relationships, the guild's rank and reputation, the wall of deeds. Older adventurers get their
        //    traits from their user id or name once the narrative data is loaded (Guild.EnsureTraits); the guild starts at F.
        // Days, daily contracts and the receptionist were added within version 6: their missing fields need no converting.
        // 7: named resources, plots and houses. Older saves get the default plot price; their loose ResourceValue stays and is
        //    sold with the stock; everyone has a tent and no plot; tents are pitched on loading.
        // 8: the 24-minute day (an older DayTime keeps its share of the 10-minute day), night contracts, resources the guild buys
        //    from the adventurers and its display cases. The guild's older stock stays its stock, marked for the Crown.
        // 11: adventurer Hunger, Thirst, Bread and Water; older saves load Full and empty-handed.
        // 12: adventurer Social; older saves load Full.
        // 13: dungeon danger per rank and resale homes (Owner -1, ForSale); older saves have no danger and no resale homes.
        // 14: Mission.Gathers (resource id for a gathering job); older saves load null.
        // 15: NPC shops on business plots (Home.IsShop, Home.ShopStock); older saves have no shops.
        // 16: Home.Owed (unpaid shop mortgage balance); older saves load 0.
        // 17: adventurer Grudges; older saves load 0.
        // 18: Mission.BloodMoon; older saves load false.
        // 19: WeatherToday (the day's weather plan); older saves load null.
        // 20: weapon values moved to WeaponValue; older saves clear AppraisedValue (recorded on the old scale).
        // 21: Home.Chest and Home.ShopForSale; older saves load empty chests and refill shop sale lists from ShopStock.
        // 22: Home.Weapons (spares in a house, private deposit in a shop); older saves load empty lists.
        // 23: Guild.SaleList (weapons on sale with asking price); older saves load an empty list.
        // 24: adventurer Potions, Antidotes, BigPack and Home.Trade; older saves load zeros, false, and trade from owner name hash.
        // 25: Home.Scrap (weapons bought by a smith for melting); older saves load an empty list.
        // 26: Guild.Events (active price events such as Crown orders); older saves load none.
        // 27: adventurer Gender; older saves infer from the 12 starting names or NameGen.GuessGender.
        // 28: couples (Guild.Couples); older saves load none.
        // 29: missions in flight (SaveData.Away); older saves load none (their in-flight missions were put back on Board).
        // 30: HomeData.BuildStartDay; older saves start any in-progress build at load time.
        // 31: starting guild hall grew from 12 x 8 m to 18 x 12 m; placements in the old rooms move with their room.
        // 32: adventurer Memories (MemoryBook); older saves load empty books.
        // 33: per-case display stalls (SaveData.Cases); older saves return old Shop units to Stock, clear Shop uses to Crown,
        //     and start built cases at level 1 with empty stalls.
        // 34: guild building sites on the esplanade (SaveData.GuildSites); older saves load none.
        // 35: guild-built homes and shops on plots (HomeData.GuildBuilt, ownerless in-progress builds and resale shops); older saves load GuildBuilt false.
        // 36: receptionist shifts (SaveData.Receptionists); older saves with ReceptionistDismissed false get one tier 0 shift from load time, true gets none.
        // 37: guild fair levels and upgrades (GuildSiteData.Level, Upgrading, UpgradeStartDay); older saves load sites at level 1, not upgrading.
        // 38: weapon damage now comes from the metal range; saved weapons regenerate from their seeds with the new damage, and older saves clear AppraisedValue.
        // 39: the Boss's equipment and backpack (SaveData.PlayerGear); older saves keep the starter kit.
        // 40: the Boss's stats (SaveData.PlayerLevel, PlayerStats); older saves start at level 1 with the points unspent.
        // 41: adventurers share the BossXp curve; older saves (versions 3 to 40) rescale Adventurer.Experience proportionally.
        // 42: adventurer BossRelation (-100..100); older saves load 0.
        // 43: the "Busto" bar measures the bust evenly up to a bigger maximum (BustBar); a female PlayerLook's "chest"
        //     from an older save is converted so the bust keeps its size.
        // 44: Expresividad (SaveData.PlayerIdleStance, PlayerSitStyle); older saves get Normal and the sex's first sit.
        // 45: civil accessories (Stockings and Gloves slots after the five clothing slots: GearData.Civil has 7 entries,
        //     GearItemData.Tint..BowTint, GearData.StockingSides); older saves load none and both legs.
        // 46: Mail armour between Leather and Plate (Armour enum); an older save's Plate pieces (2) move to Plate's new place.
        // 47: the uniform top's look option (GearData.TopTuckedIn); older saves wear it over the skirt or trousers.
        // 48: glove items (Slot Gloves; GearItemData.CuffTint..LeatherTint, GearData.GloveSides); older saves load none and both arms.
        // 49: gathering experience (SaveData.PlayerGatheringExperience, AdventurerData.GatheringExperience); older saves load 0 (level 1).
        // 50: class verification (SaveData.ClassPending, BossClass, AdventurerData.ClassPending); older saves are verified, the Boss a Warrior.
        // 51: guild kingdom and name (SaveData.Kingdom, GuildName); older saves load KingdomId.None and Guild.DefaultGuildName.
        // 52: Boss tutorial progress (SaveData.TutorialStep, TutorialGoldGranted, TutorialBuildOpened); older saves load as Done with gold granted.
        // 53: the Boss's work clothes are garments; an older save gets them in its empty chest, legs and feet civil slots.
        // 54: board errands (MissionData.Errand) and reusable errand zones (SaveData.ErrandZones); older saves load none.
        // 55: hardcore guilds (SaveData.Hardcore) and badly hurt adventurers (AdventurerData.InjuredUntilDay); older saves load
        //     a normal guild with everyone healthy.
        // 56: per-job secondary skills (SaveData.PlayerJobExperience, AdventurerData.JobExperience); older saves move the old
        //     gathering experience into Miner and start the other jobs at 0.
        // 57: permanent ShopCounter (old counters refunded on load and count set to 1), shopkeeper removed, and principal job
        //     levels (SaveData.PlayerMainJobs, AdventurerData.MainJobs); older saves start all principal jobs at 0.
        // 58: original chat name for renamed viewer adventurers (AdventurerData.ChatName); older saves load null.
        // 59: resource listings replace buildable Display Cases (SaveData.Listings); older saves refund display cases and
        //     upgrades, return stall units to Stock, convert stalls to listings, drop DisplayCase placements, and return
        //     unappraised Rare+ SaleList weapons to Storage.
        // 60: canteens (AdventurerData.EmptyCanteens); older saves keep Water as full canteens up to the carry limit, and the
        //     player's own character moves its into the backpack (on Restore).
        // 61: cooking and main-job experience (AdventurerData.Wheat, MainJobExperience, SaveData.PlayerMainJobExperience);
        //     older saves start Wheat at 0, unlocked main jobs at their level's base experience (0 for level 1), and move
        //     the player character's Bread into PlayerGear (on Restore).
        // 62: the action bar's item slots (GearData.QuickBar); older saves start with an empty bar.
        // 63: ammunition (GearData.AmmoChoice; arrows and bolts are backpack resources); older saves whose player carries a
        //     bow or crossbow get AmmoTuning.StarterAmmo wooden ones in a free backpack cell.
        // 64: the adventurers' worn armour (AdventurerData.Armour) and the guild's (SaveData.CrownArmourPack, ArmourStorage,
        //     ArmourSaleList); older saves start with nothing worn (the Knight's old plate was only drawn) and no pack.
        // 65: the guild's crest and its building's entrance (SaveData.Crest, HallDoorClosed); older saves take the crest from
        //     HallSeed and load with the entrance open.
        // 66: the Boss's own money (SaveData.BossCopper); older saves start it at 0 and keep the till whole.
        // 67: chosen skills (SaveData.PlayerSkillPicks, AdventurerData.SkillPicks) and passives (SaveData.PlayerPassives); older
        //     saves keep the skills their level had given, in the same order, and start with every passive point unspent.
        // 68: surnames, adventurer's names and handshakes (AdventurerData.Surname, Alias, Met, RealNameKnown; SaveData.Aliases,
        //     PlayerSurname, PlayerAlias); the name an older save has stays the real one, its NPCs get a surname and an alias on
        //     loading, and the player's character keeps being called by its name.
        public const int CrestVersion = 65;
        // 69: armour says who made it (GearItemData.Maker) and NPC shops sell their own (HomeData.Armour); older saves: nobody, none.
        // 70: Guild.DungeonsCompleted (player-led dungeon outings won); older saves: 0.
        // 71: the rival guild (SaveData.Rival) and board stakes (MissionData.Stake); older saves meet their rival at the next dawn,
        //     starting from our reputation, and have no stakes.
        // 72: adventurer happiness (AdventurerData.Happiness); older saves: StartHappiness minus 15 per grudge (OldSaveHappiness).
        // 73: a viewer's rolled look (AdventurerData.LookSeed, !estilo); older saves: 0, the look they always had.
        // 74: streamer games (SaveData.StreamerMode) and paced NPC arrivals (SaveData.LastNpcArrivalHours); older saves: a normal
        //     game whose next NPC comes at once if there is room. Guilds above the new place limit keep everyone; no one new comes.
        // 75: the day of the last «Hablar» with the player (AdventurerData.TalkedDay); older saves: -1, so today's talk counts.
        // 76: custom board errands (MissionData.MissionId, Custom, MinPartyOverride, DeliverToGuild, LetterId, Escrow;
        //     SaveData.CustomErrandCounter, NextMissionId) and letters (SaveData.Letters, PendingReplies, NextLetterId,
        //     AdventurerData.LastNoteDay); older saves load empty letters, zero custom fields and -1 for LastNoteDay.
        // 77: the temple blessing and the counters since dawn (AdventurerData.Blessed, SuppliesToday, TrainingsToday,
        //     RentsStallToday; SaveData.Today), so a reload no longer gives the blessing back nor resets the daily limits; older
        //     saves: nobody blessed, every counter 0.
        // 78: the side a house or shop's door faces (HomeData.DoorTurn); older saves: 0, the front, as they were built.
        // 79: the archer's dress (GearItem Style GearTuning.DressStyle on a cloth Chest, which also takes the Legs armour slot). A woman
        //     Marksman wearing a Common cloth Chest of one of the archer's tunic looks (OldArcherTunicLooks) gets it as a dress; her
        //     Legs armour piece goes to the player's backpack (else the armour store) or, for an adventurer, to the merchant.
        // 80: a decorative piece taken down is kept (SaveData.StoredPieces) to be placed again for free, instead of refunding
        //     copper (decision 2026-12-08); older saves: nothing kept.
        // 81: torches carry remaining burn seconds (GearItemData.Fuel); older saves load torches with full TorchBurnSeconds.
        // 82: guild Bestiary tracking (SaveData.Bestiary); older saves load empty.
        // 83: weapon chronicle/temper/enchantment (WeaponData.History); older saves load null.
        // 84: isekai titles & awakened class paths (UnlockedTitles, EquippedTitle, BossPath).
        // 85: dungeon overflows, world events & tavern feasts.
        // 86: tournament cooldown, the tavern's hired waiter and the weapon on the mannequin; older saves: none. BareHall: see SaveData.
        // 87: the new hall (decision 2026-12-27): the class room moved east of Reception, the Boss's quarters are gone; see ToNewHall.
        // 88: one counter, with levels (decision 2026-12-27); the shop counter leaves Placements, its end of the counter takes over.
        // 90: each adventurer's goal and mood (AdventurerData.Drive); older saves: none until the next dawn.
        // 91: what each night contract finds (MissionData.NightFoe); older saves: awake.
        // 92: what the player has found out about each one by talking (AdventurerData.TraitsKnown, GoalKnown); older saves: all of
        //     whom they had shaken hands with, nothing of the rest.
        // 93: the civil clothes each adventurer wears and whether their armour shows in the guild (AdventurerData.Civil,
        //     ArmourAtHome, GearData.ArmourAtHome); older saves: the school uniform, and civil clothes in the guild.
        // 94: wardrobes (AdventurerData.Wardrobe, GearData.Wardrobe), the colour of a sewn garment (GearItemData.Tint) and the book of
        //     designs (SaveData.Designs); older saves: empty, and each garment in its style's colour.
        public const int Version = 94;
        const int OldDisplayCaseMaxLevel = 3;
        // A save from before happiness: each grudge already cost what a snub costs now. Never below 1, so nobody leaves on load.
        public static int OldSaveHappiness(int grudges) => Math.Max(1, Guild.StartHappiness + Guild.SnubHappiness * Math.Max(0, grudges));
        static int OldDisplayCaseUpgradeCost(int level) => Guild.Cost(Building.DisplayCase) * 2 * level;
        static readonly CellRect OldReception = new CellRect(-6, -4, 6, 4);
        static readonly CellRect OldClassRoom = new CellRect(-14, -4, -6, 4);
        static readonly CellRect OldBossOffice = new CellRect(6, -4, 13, 2);
        static readonly CellRect OldBossQuarters = new CellRect(6, 2, 13, 7);
        static readonly CellRect OldStorage = new CellRect(-3, 4, 2, 8);
        const double OldDaySeconds = 600;
        // In netstandard and Mono: no extra package, and it handles nullables and lists. Enums are written as numbers.
        static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(typeof(SaveData));

        public static string Write(SaveData data)
        {
            using var stream = new MemoryStream();
            Serializer.WriteObject(stream, data);
            return Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length); // no second copy of the whole save
        }

        // Throws for corrupt or truncated text and for a version newer than this build understands.
        public static SaveData Read(string json)
        {
            SaveData data;
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                data = (SaveData)Serializer.ReadObject(stream);
            if (data == null || data.Version < 1) throw new SerializationException("Not a guild save");
            if (data.Version > Version) throw new SerializationException($"Save version {data.Version} is newer than {Version}");
            foreach (var a in data.Adventurers ?? new List<AdventurerData>())
            {
                if (a == null) continue; // Restore rejects it
                // Version 1 had no class: give a fixed one from the name. Its missing level loads as 0 and Restore
                // clamps it to the first level of the rank; its experience (progress toward the next rank) is kept as level experience.
                if (data.Version < 2) a.Class = ClassFromName(a.Name);
                if (data.Version == 2) FromTenLevelTiers(a);
                if (data.Version >= 3 && data.Version < 41) RescaleOldExperience(a);
                if (data.Version < 6) a.Traits = null; // already missing; said here so it does not hinge on that
                if (data.Version < 11) { a.Hunger = NeedsTuning.Full; a.Thirst = NeedsTuning.Full; a.Bread = 0; a.Water = 0; }
                if (data.Version < 12) a.Social = NeedsTuning.Full;
                if (data.Version < 17) a.Grudges = 0;
                if (data.Version < 24) { a.Potions = 0; a.Antidotes = 0; a.BigPack = false; }
                if (data.Version < 27) a.Gender = NameGen.StartingGender(a.Name) ?? NameGen.GuessGender(a.Name);
                if (data.Version < 32) a.Memories = null;
                if (data.Version < 42) a.BossRelation = 0;
                if (data.Version < 72) a.Happiness = OldSaveHappiness(a.Grudges);
                if (data.Version < 49) a.GatheringExperience = 0;
                if (data.Version < 50) a.ClassPending = false;
                if (data.Version < 75) a.TalkedDay = -1;
                if (data.Version < 68) a.Met = a.RealNameKnown = a.ViewerId == null && a.BossRelation >= Guild.RealNameBossRelation;
                if (data.Version < 92) { a.GoalKnown = a.Met; a.TraitsKnown = a.Met ? a.Traits?.Count ?? 0 : 0; }
                if (data.Version < 60) { a.Water = Math.Min(a.Water, ShowcaseTuning.CanteenCarry); a.EmptyCanteens = 0; }
                if (data.Version < 79) OldTunicToDress(a.Armour, a.Class, a.Gender == Gender.Female);
                if (!Enum.IsDefined(typeof(AdventurerClass), a.Class)) throw new SerializationException($"Unknown class {(int)a.Class}");
                if (!Enum.IsDefined(typeof(Gender), a.Gender)) throw new SerializationException($"Unknown gender {(int)a.Gender}");
            }
            var weapons = new List<WeaponData>(data.Storage ?? new List<WeaponData>());
            foreach (var a in data.Adventurers ?? new List<AdventurerData>())
                if (a != null) weapons.AddRange(new[] { a.Weapon, a.OffHand });
            foreach (var h in data.Homes ?? new List<HomeData>())
            {
                if (h?.Weapons != null) weapons.AddRange(h.Weapons);
                if (h?.Scrap != null) weapons.AddRange(h.Scrap);
            }
            foreach (var o in data.SaleList ?? new List<SaleOfferData>())
                if (o?.Weapon != null) weapons.Add(o.Weapon);
            if (data.Version >= 39 && data.PlayerGear != null)
            {
                if (data.PlayerGear.MainHand?.Weapon != null) weapons.Add(data.PlayerGear.MainHand.Weapon);
                if (data.PlayerGear.OffHand?.Weapon != null) weapons.Add(data.PlayerGear.OffHand.Weapon);
                foreach (var item in data.PlayerGear.Backpack ?? new List<GearItemData>())
                    if (item?.Weapon != null) weapons.Add(item.Weapon);
            }
            if (data.PlayerStorageWeapons != null)
                weapons.AddRange(data.PlayerStorageWeapons);
            foreach (var w in weapons)
            {
                if (w == null) continue;
                if (data.Version < 4) w.Family = WeaponFamily.Sword; // already 0 when missing; said here so it does not hinge on that
                if (data.Version < 38) w.AppraisedValue = null; // pre-20: old value scale; pre-38: old weapon damage
                if (!Enum.IsDefined(typeof(WeaponFamily), w.Family)) throw new SerializationException($"Unknown weapon family {(int)w.Family}");
            }
            foreach (var p in data.Placements ?? new List<PlacementData>())
            {
                if (p == null || data.Version >= 5) continue;
                p.Seed = SeedFromPosition(p.X, p.Z);
                p.Y = 0; // the old gray boxes were centred on their half height; furniture stands on the floor
            }
            data.Placements?.RemoveAll(p => p == null);
            if (data.Version < 9) data.PlotPrice *= 10; // plots went from silver to gold (1 gold in the outer district)
            if (data.Version < 7) data.PlotPrice = Guild.DefaultPlotPrice;
            if (data.Version < 8) data.DayTime = data.DayTime * Guild.DaySeconds / OldDaySeconds;
            if (data.Version < 13)
            {
                data.DungeonDanger = null;
                foreach (var h in data.Homes ?? new List<HomeData>())
                    if (h != null) h.ForSale = false;
            }
            if (data.Version < 14)
                foreach (var m in data.Board ?? new List<MissionData>())
                    if (m != null) m.Gathers = null;
            if (data.Version < 15)
                foreach (var h in data.Homes ?? new List<HomeData>())
                    if (h != null) { h.IsShop = false; h.ShopStock = null; }
            if (data.Version < 16)
                foreach (var h in data.Homes ?? new List<HomeData>())
                    if (h != null) h.Owed = 0;
            if (data.Version < 18)
                foreach (var m in data.Board ?? new List<MissionData>())
                    if (m != null) m.BloodMoon = false;
            if (data.Version < 19) data.WeatherToday = null;
            if (data.Version < 21)
            {
                foreach (var h in data.Homes ?? new List<HomeData>())
                    if (h != null) { h.Chest = null; h.ShopForSale = null; }
                data.NeedsSaleListMigration = true;
            }
            if (data.Version < 22)
                foreach (var h in data.Homes ?? new List<HomeData>())
                    if (h != null) h.Weapons = null;
            if (data.Version < 23) data.SaleList = null;
            if (data.Version < 24)
                foreach (var h in data.Homes ?? new List<HomeData>())
                    if (h != null)
                    {
                        var ownerName = h.Owner >= 0 && data.Adventurers != null && h.Owner < data.Adventurers.Count ? data.Adventurers[h.Owner]?.Name : null;
                        h.Trade = h.IsShop ? Guild.TradeOf(ownerName) : Trade.Apothecary;
                    }
            if (data.Version < 25)
                foreach (var h in data.Homes ?? new List<HomeData>())
                    if (h != null) h.Scrap = null;
            if (data.Version < 26) data.Events = null;
            if (data.Version < 28) data.Couples = null;
            if (data.Version < 29) data.Away = null;
            if (data.Version < 30)
            {
                double loadDay = (data.Day > 0 ? data.Day : 1) + (double.IsNaN(data.DayTime) ? 0 : Math.Clamp(data.DayTime, 0, Guild.DaySeconds * 0.99)) / Guild.DaySeconds;
                foreach (var h in data.Homes ?? new List<HomeData>())
                    if (h != null) h.BuildStartDay = h.Building && !h.IsShop && h.Stage < HomeStage.Manor ? loadDay : 0;
            }
            if (data.Version < 31)
                foreach (var p in data.Placements ?? new List<PlacementData>())
                {
                    if (InOldRoom(OldReception, p.X, p.Z)) continue;
                    if (InOldRoom(OldClassRoom, p.X, p.Z)) p.X -= 3f;
                    else if (InOldRoom(OldBossOffice, p.X, p.Z) || InOldRoom(OldBossQuarters, p.X, p.Z)) p.X += 3f;
                    else if (InOldRoom(OldStorage, p.X, p.Z)) p.Z += 4f;
                }
            if (data.Version < 33)
            {
                if (data.Shop != null)
                {
                    data.Stock ??= new List<StockData>();
                    foreach (var s in data.Shop)
                        if (s != null && !string.IsNullOrEmpty(s.Id) && s.Units > 0)
                            data.Stock.Add(new StockData { Id = s.Id, Units = s.Units });
                    data.Shop = null;
                }
                if (data.Uses != null)
                    foreach (var u in data.Uses)
                        if (u != null && u.Use == ResourceUse.Shop)
                            u.Use = ResourceUse.Crown;
                data.Cases = null;
            }
            if (data.Version < 34) data.GuildSites = null;
            if (data.Version < 35)
                foreach (var h in data.Homes ?? new List<HomeData>())
                    if (h != null) h.GuildBuilt = false;
            if (data.Version < 36)
            {
                data.Receptionists = new List<ReceptionistData>();
                if (!data.ReceptionistDismissed)
                {
                    double dayTime = double.IsNaN(data.DayTime) ? 0 : Math.Clamp(data.DayTime, 0, Guild.DaySeconds * 0.99);
                    double loadHours = data.Day <= 0 ? 0 : (data.Day - 1) * 24 + dayTime / Guild.HourSeconds;
                    data.Receptionists.Add(new ReceptionistData
                    {
                        Tier = 0,
                        Seed = StableHash($"{data.MarketSeed}/receptionist"),
                        ShiftEnd = loadHours + Guild.ReceptionistShiftHours,
                    });
                }
            }
            if (data.Version < 37)
                foreach (var s in data.GuildSites ?? new List<GuildSiteData>())
                    if (s != null) { s.Level = 1; s.Upgrading = false; s.UpgradeStartDay = 0; }
            if (data.Version < 39) data.PlayerGear = null;
            if (data.Version < 40) { data.PlayerLevel = StatTuning.MinLevel; data.PlayerStats = null; }
            if (data.Version < 43 && data.PlayerFemale && data.PlayerLook != null) // the "Busto" bar's new scale: the same bust
                foreach (var entry in data.PlayerLook)
                    if (entry != null && entry.Id == "chest") entry.Value = BustBar.FromOldBar(entry.Value);
            if (data.Version < 46 && data.PlayerGear != null)
            {
                var g = data.PlayerGear;
                foreach (var list in new[] { g.Backpack, g.Armour, g.Civil, new List<GearItemData> { g.MainHand, g.OffHand } })
                    foreach (var item in list ?? new List<GearItemData>())
                        if (item != null && item.Kind == GearKind.Armour && (int)item.Weight == 2) item.Weight = Armour.Plate;
            }
            if (data.Version < 44)
            {
                data.PlayerIdleStance = IdleStances.Normal;
                data.PlayerSitStyle = IdleStances.SitsFor(data.PlayerFemale)[0];
            }
            if (data.Version < 49) data.PlayerGatheringExperience = 0;
            if (data.Version < 50) { data.ClassPending = false; data.BossClass = AdventurerClass.Warrior; }
            if (data.Version < 51) { data.Kingdom = KingdomId.None; data.GuildName = null; }
            if (data.Version < CrestVersion) { data.Crest = Crest.FromSeed(data.HallSeed); data.HallDoorClosed = false; }
            if (data.Version < 52) { data.TutorialStep = TutorialStep.Done; data.TutorialGoldGranted = true; data.TutorialBuildOpened = false; }
            if (data.Version < 53 && data.PlayerGear != null)
            {
                var civil = data.PlayerGear.Civil ??= new List<GearItemData>();
                while (civil.Count < GearTuning.CivilSlotCount) civil.Add(null);
                foreach (var garment in BossGear.BossClothes()) civil[(int)garment.Slot] ??= Of(garment);
            }
            if (data.Version < 54)
            {
                data.ErrandZones = null;
                foreach (var m in data.Board ?? new List<MissionData>())
                    if (m != null) m.Errand = null;
                foreach (var aw in data.Away ?? new List<AwayData>())
                    if (aw?.Mission != null) aw.Mission.Errand = null;
            }
            if (data.Version < 55)
            {
                data.Hardcore = false;
                foreach (var a in data.Adventurers ?? new List<AdventurerData>())
                    if (a != null) a.InjuredUntilDay = 0;
            }
            if (data.Version < 56)
            {
                data.PlayerJobExperience = new int[GatherTuning.JobCount];
                data.PlayerJobExperience[(int)GatherJob.Miner] = data.PlayerGatheringExperience;
                data.PlayerGatheringExperience = 0;
                foreach (var a in data.Adventurers ?? new List<AdventurerData>())
                {
                    if (a == null) continue;
                    a.JobExperience = new int[GatherTuning.JobCount];
                    a.JobExperience[(int)GatherJob.Miner] = a.GatheringExperience;
                    a.GatheringExperience = 0;
                }
            }
            if (data.Version < 57)
            {
                int counterIdx = (int)Building.ShopCounter;
                int oldCounters = data.Built != null && data.Built.Length > counterIdx ? Math.Max(0, data.Built[counterIdx]) : 0;
                if (oldCounters > 0)
                    data.Copper += oldCounters * Kingdoms.ApplyBuildingCost(data.Kingdom, Guild.Cost(Building.ShopCounter));
                int builtLen = Math.Max(data.Built?.Length ?? 0, counterIdx + 1);
                var rebuilt = new int[builtLen];
                if (data.Built != null) Array.Copy(data.Built, rebuilt, data.Built.Length);
                rebuilt[counterIdx] = 1;
                data.Built = rebuilt;
                data.PlayerMainJobs = null;
                foreach (var a in data.Adventurers ?? new List<AdventurerData>())
                    if (a != null) a.MainJobs = null;
            }
            if (data.Version < 58)
                foreach (var a in data.Adventurers ?? new List<AdventurerData>())
                    if (a != null) a.ChatName = null;
            if (data.Version < 59)
            {
                int caseIdx = (int)Building.DisplayCase;
                int builtCases = data.Built != null && data.Built.Length > caseIdx ? Math.Max(0, data.Built[caseIdx]) : 0;
                for (int i = 0; i < builtCases; i++)
                {
                    int level = data.Cases != null && i < data.Cases.Count && data.Cases[i] != null
                        ? Math.Clamp(data.Cases[i].Level, 1, OldDisplayCaseMaxLevel)
                        : 1;
                    data.Copper += Kingdoms.ApplyBuildingCost(data.Kingdom, Guild.Cost(Building.DisplayCase));
                    for (int lvl = 1; lvl < level; lvl++)
                        data.Copper += Kingdoms.ApplyBuildingCost(data.Kingdom, OldDisplayCaseUpgradeCost(lvl));
                }
                if (data.Built != null && data.Built.Length > caseIdx)
                    data.Built[caseIdx] = 0;

                var listed = new HashSet<string>(StringComparer.Ordinal);
                data.Listings ??= new List<ListingData>();
                foreach (var existing in data.Listings)
                    if (existing != null && !string.IsNullOrEmpty(existing.Id))
                        listed.Add(existing.Id);
                foreach (var cd in data.Cases ?? new List<CaseData>())
                {
                    if (cd?.Stalls == null) continue;
                    foreach (var st in cd.Stalls)
                    {
                        if (st == null || string.IsNullOrEmpty(st.Resource)) continue;
                        if (st.Units > 0)
                        {
                            data.Stock ??= new List<StockData>();
                            data.Stock.Add(new StockData { Id = st.Resource, Units = st.Units });
                        }
                        if (listed.Add(st.Resource))
                            data.Listings.Add(new ListingData { Id = st.Resource, Price = Math.Max(1, st.Price) });
                    }
                }
                data.Cases = null;
                data.Placements?.RemoveAll(p => p != null && p.Piece == null && p.Type == Building.DisplayCase);

                if (data.SaleList != null)
                {
                    var kept = new List<SaleOfferData>(data.SaleList.Count);
                    foreach (var o in data.SaleList)
                    {
                        if (o?.Weapon != null && o.Weapon.Rarity >= Rarity.Rare && o.Weapon.AppraisedValue == null)
                        {
                            data.Storage ??= new List<WeaponData>();
                            data.Storage.Add(o.Weapon);
                        }
                        else
                        {
                            kept.Add(o);
                        }
                    }
                    data.SaleList = kept;
                }
            }
            if (data.Version < 61)
            {
                data.PlayerMainJobExperience = null;
                foreach (var a in data.Adventurers ?? new List<AdventurerData>())
                    if (a != null) { a.Wheat = 0; a.MainJobExperience = null; }
            }
            if (data.Version < 62 && data.PlayerGear != null) data.PlayerGear.QuickBar = null;
            if (data.Version < 63 && data.PlayerGear != null)
            {
                var gear = data.PlayerGear;
                gear.AmmoChoice = null;
                var pack = gear.Backpack ??= new List<GearItemData>();
                var carried = new List<GearItemData>(pack) { gear.MainHand };
                foreach (AmmoKind kind in Enum.GetValues(typeof(AmmoKind)))
                {
                    if (!carried.Exists(i => i?.Weapon != null && Ammo.KindFor(i.Weapon.Family) == kind)) continue;
                    var ammo = new GearItemData { Kind = GearKind.Resource, ResourceId = Ammo.Ids(kind)[0], Count = AmmoTuning.StarterAmmo, Rarity = Rarity.Common };
                    int free = pack.IndexOf(null); // a full pack gets none: nowhere to put them
                    if (free >= 0) pack[free] = ammo;
                    else if (pack.Count < BossGear.BackpackSize) pack.Add(ammo);
                }
            }
            if (data.Version < 64)
            {
                data.CrownArmourPack = false;
                data.ArmourStorage = null;
                data.ArmourSaleList = null;
                foreach (var a in data.Adventurers ?? new List<AdventurerData>())
                    if (a != null) a.Armour = null;
            }
            if (data.Version < 66) data.BossCopper = 0;
            if (data.Version < 67)
            {
                foreach (var a in data.Adventurers ?? new List<AdventurerData>())
                    if (a != null) a.SkillPicks = SkillChoice.Legacy(a.Class, a.Level);
                var me = data.Adventurers?.Find(a => a != null && a.ViewerId == Guild.PlayerViewerId);
                data.PlayerSkillPicks = data.ClassPending ? null : SkillChoice.Legacy(me?.Class ?? data.BossClass, data.PlayerLevel);
                data.PlayerPassives = null;
            }
            if (data.Version < 69)
                foreach (var h in data.Homes ?? new List<HomeData>())
                    if (h != null) h.Armour = null;
            if (data.Version < 70)
                data.DungeonsCompleted = 0;
            if (data.Version < 76)
            {
                data.Letters = null;
                data.PendingReplies = null;
                data.NextLetterId = 1;
                data.CustomErrandCounter = 0;
                data.NextMissionId = 1;
                foreach (var a in data.Adventurers ?? new List<AdventurerData>())
                    if (a != null) a.LastNoteDay = -1;
                foreach (var m in data.Board ?? new List<MissionData>())
                    if (m != null) ClearCustomMissionFields(m);
                foreach (var aw in data.Away ?? new List<AwayData>())
                    if (aw?.Mission != null) ClearCustomMissionFields(aw.Mission);
            }
            if (data.Version < 77)
            {
                data.Today = null;
                foreach (var a in data.Adventurers ?? new List<AdventurerData>())
                    if (a != null) { a.Blessed = false; a.SuppliesToday = 0; a.TrainingsToday = 0; a.RentsStallToday = false; }
            }
            if (data.Version < 79) OldTunicToDress(data.PlayerGear?.Armour, data.BossClass, data.PlayerFemale);
            if (data.Version < 87) ToNewHall(data.Placements);
            if (data.Version < 88)
            {
                data.CounterLevel = CounterRules.LevelForRank(data.GuildRank);
                data.Placements?.RemoveAll(p => p.Piece == null && p.Type == Building.ShopCounter);
            }
            if (data.Version < 89) ToShopSlots(data);
            data.Version = Version;
            return data;
        }

        // 89: what was for sale takes the counter's slots, the essentials first; what has no slot goes back to the storeroom.
        static void ToShopSlots(SaveData data)
        {
            int free = ShopTuning.Slots(data.CounterLevel);
            var listings = new List<ListingData>();
            foreach (var id in ShopTuning.StartingGoods)
                listings.Add(new ListingData { Id = id, Units = ShopTuning.SlotUnits });
            foreach (var l in data.Listings ?? new List<ListingData>())
            {
                if (l == null || string.IsNullOrEmpty(l.Id) || listings.Count >= free || listings.Exists(x => x.Id == l.Id)) continue;
                l.Units = 0;
                foreach (var stored in data.Stock ?? new List<StockData>())
                {
                    if (stored?.Id != l.Id) continue;
                    int move = Math.Clamp(stored.Units, 0, ShopTuning.SlotUnits - l.Units);
                    stored.Units -= move;
                    l.Units += move;
                }
                listings.Add(l);
            }
            data.Listings = listings;
            free -= listings.Count;
            if (data.SaleList?.Count > free)
            {
                (data.Storage ??= new List<WeaponData>()).AddRange(data.SaleList.Skip(free).Where(o => o?.Weapon != null).Select(o => o.Weapon));
                data.SaleList = data.SaleList.Take(free).ToList();
            }
            free -= data.SaleList?.Count ?? 0;
            data.ArmourStorage ??= new List<GearItemData>();
            if (data.ArmourSaleList?.Count > free)
            {
                data.ArmourStorage.AddRange(data.ArmourSaleList.Skip(free).Where(o => o?.Piece != null).Select(o => o.Piece));
                data.ArmourSaleList = data.ArmourSaleList.Take(free).ToList();
            }
            if (data.CrownArmourPack) data.ArmourStorage.AddRange(Guild.CrownPackPieces().Select(Of)); // no longer endless
        }

        // Counters since dawn come back only from a save made that same day; another day's (a hand-edited save) are dropped.
        static void RestoreToday(SaveData d, Guild g)
        {
            var t = d.Today;
            if (t == null || t.Day != g.Day) return;
            g.ResourceIncomeToday = t.ResourceIncome; g.TownIncomeToday = t.TownIncome; g.ShopIncomeToday = t.ShopIncome;
            g.PaidForResourcesToday = t.PaidForResources; g.ResourcesToMerchantToday = t.ResourcesToMerchant;
            g.ResourceMerchantPaidToday = t.ResourceMerchantPaid; g.FairSoldToday = t.FairSold; g.FairPaidToday = t.FairPaid;
            g.FairRentToday = t.FairRent; g.WeaponsToMerchantToday = t.WeaponsToMerchant; g.WeaponMerchantPaidToday = t.WeaponMerchantPaid;
            g.WeaponsSoldToday = t.WeaponsSold; g.WeaponSalesToday = t.WeaponSales; g.SaleTaxToday = t.SaleTax;
            var saved = d.Adventurers ?? new List<AdventurerData>();
            for (int i = 0; i < saved.Count && i < g.Adventurers.Count; i++)
            {
                var a = saved[i];
                if (a == null) continue;
                g.Adventurers[i].SuppliesToday = Math.Max(0, a.SuppliesToday);
                g.RestoreToday(g.Adventurers[i], Math.Max(0, a.TrainingsToday), a.RentsStallToday);
            }
        }

        static void ClearCustomMissionFields(MissionData m)
        {
            m.MissionId = 0;
            m.Custom = false;
            m.MinPartyOverride = 0;
            m.DeliverToGuild = false;
            m.LetterId = 0;
            m.Escrow = 0;
        }

        static readonly CellRect ClassRoomV86 = new CellRect(-17, -4, -9, 4), BossOfficeV86 = new CellRect(9, -4, 21, 6), BossQuartersV86 = new CellRect(9, 6, 21, 12);
        const float ClassRoomShiftX = 28f, ClassRoomShiftZ = 9.5f; // its centre, from (-13, 0) to (15, 9.5)
        const float ClassRoomGrowX = 2f, ClassRoomGrowZ = 0.5f;    // each half of the room, from 8 x 8 to 12 x 9
        const float WallBand = 1f;                                 // pieces this close to a wall follow it
        const float OfficeNorthHalf = 1f, OfficeShrink = 1f;       // north of its middle, things follow the north wall 1 m south
        public const float NowherePlace = -500f;                   // outside every room: the game gives the price back on loading
        const string VocationCrystal = "ClassCrystal";             // comes with the class room now

        // Everything the player had placed keeps its place in the room it was in; what stood in the quarters is refunded.
        static void ToNewHall(List<PlacementData> placements)
        {
            if (placements == null) return;
            placements.RemoveAll(p => p.Piece == VocationCrystal);
            foreach (var p in placements)
            {
                if (InOldRoom(ClassRoomV86, p.X, p.Z))
                {
                    float dx = p.X - (ClassRoomV86.XMin + ClassRoomV86.XMax) * 0.5f, dz = p.Z - (ClassRoomV86.ZMin + ClassRoomV86.ZMax) * 0.5f;
                    if (Math.Abs(dx) > ClassRoomV86.Width * 0.5f - WallBand) p.X += Math.Sign(dx) * ClassRoomGrowX;
                    if (Math.Abs(dz) > ClassRoomV86.Depth * 0.5f - WallBand) p.Z += Math.Sign(dz) * ClassRoomGrowZ;
                    p.X += ClassRoomShiftX;
                    p.Z += ClassRoomShiftZ;
                }
                else if (InOldRoom(BossOfficeV86, p.X, p.Z)) { if (p.Z > OfficeNorthHalf + WallBand) p.Z -= OfficeShrink; }
                else if (InOldRoom(BossQuartersV86, p.X, p.Z)) p.X = p.Z = NowherePlace;
            }
        }

        static bool InOldRoom(CellRect r, float x, float z) =>
            x >= r.XMin && x <= r.XMax && z >= r.ZMin && z <= r.ZMax;

        // Stable across runs and platforms: the same old placement always becomes the same variant. Positions are on a 0.5 m grid.
        public static int SeedFromPosition(float x, float z)
        {
            unchecked
            {
                int h = (int)Math.Round(x * 2) * 73856093 ^ (int)Math.Round(z * 2) * 19349663;
                return h & int.MaxValue;
            }
        }

        // Version 2 had 10-level tiers (F 1-10 ... S 61-70). Keeps each one's place in its tier, proportionally (first stays first,
        // top stays top and can still ascend), and the fraction of the way to the next level, measured on the old curve (25 × 1.1^n).
        static void FromTenLevelTiers(AdventurerData a)
        {
            const int oldSize = 10;
            int oldPlace = Math.Clamp(a.Level - (oldSize * (int)a.Rank + 1), 0, oldSize - 1);
            int oldNeed = (int)(25 * Math.Pow(1.1, oldSize * (int)a.Rank + oldPlace));
            a.Level = Adventurer.MinLevel(a.Rank) + (int)Math.Round(oldPlace * (Adventurer.TierSize(a.Rank) - 1) / (double)(oldSize - 1));
            a.Experience = (int)((long)Math.Clamp(a.Experience, 0, oldNeed - 1) * Adventurer.ExperienceToLevelUp(a.Level) / oldNeed);
        }

        // Versions 3 to 40 stored adventurer experience on the provisional 15 * 1.07^(level - 1) curve.
        // Keeps the same fraction of the way to the next level on the unified BossXp curve.
        static void RescaleOldExperience(AdventurerData a)
        {
            const int oldFirstLevelExperience = 15;
            const double oldExperienceGrowth = 1.07;
            if (a.Experience <= 0) { a.Experience = 0; return; }
            var rank = (Rank)Math.Clamp((int)a.Rank, (int)Rank.F, (int)Rank.S);
            int level = Math.Clamp(a.Level, Adventurer.MinLevel(rank), Adventurer.MaxLevel(rank));
            if (level >= Adventurer.MaxLevel(rank)) { a.Experience = 0; return; }
            int oldNeed = Math.Max(1, (int)(oldFirstLevelExperience * Math.Pow(oldExperienceGrowth, level - 1)));
            a.Experience = (int)((long)Math.Clamp(a.Experience, 0, oldNeed - 1) * Adventurer.ExperienceToLevelUp(level) / oldNeed);
        }

        static AdventurerClass ClassFromName(string name) =>
            (AdventurerClass)(StableHash(name) % Enum.GetValues(typeof(AdventurerClass)).Length);

        // Stable across runs and platforms, unlike string.GetHashCode. Never negative.
        public static int StableHash(string text)
        {
            int hash = 0;
            unchecked { foreach (char c in text ?? "") hash = hash * 31 + c; }
            return hash & int.MaxValue;
        }

        // Missions in flight are saved in Away with their party members and remaining wait, not put back on the board.
        // boardRefunds is only for missions that must return to the board on save (e.g. a Boss-led outing if quit mid-fight).
        public static SaveData Capture(Guild g, IEnumerable<AwayParty> inFlight = null, IEnumerable<Mission> boardRefunds = null)
        {
            var data = new SaveData
            {
                Version = Version, Copper = g.Copper, BossCopper = g.BossCopper, Debt = g.Debt, ResourceValue = g.ResourceValue,
                BossNeedsSaved = true, BossHunger = g.BossHunger, BossThirst = g.BossThirst,
                UnlockedLicenses = g.UnlockedLicenses.Count > 0 ? new List<int>(System.Linq.Enumerable.Select(g.UnlockedLicenses, l => (int)l)) : null,
                ActivePet = (int)g.ActivePet,
                PetBond = g.PetBond,
                WallLevel = g.WallLevel, CounterLevel = g.CounterLevel,
                SecretInvasionPool = g.SecretInvasionPool,
                NextTournamentDay = g.NextTournamentDay,
                TavernWaiter = g.TavernWaiter,
                MannequinWeapon = g.Storage.IndexOf(g.MannequinWeapon) + 1,
                Built = (int[])g.built.Clone(),
                Adventurers = g.Adventurers.ConvertAll(a => new AdventurerData
                {
                    Name = a.Name, Surname = a.Surname, Alias = a.Alias, Met = a.Met, RealNameKnown = a.RealNameKnown, TraitsKnown = a.TraitsKnown, GoalKnown = a.GoalKnown, TalkedDay = a.TalkedDay, LastNoteDay = a.LastNoteDay, Gender = a.Gender, Class = a.Class, Rank = a.Rank, Level = a.Level, Experience = a.Experience,
                    JobExperience = (int[])a.jobExperience.Clone(), MainJobs = (int[])a.mainJobLevels.Clone(), MainJobExperience = (int[])a.mainJobExperience.Clone(), ClassPending = a.ClassPending, InjuredUntilDay = a.InjuredUntilDay,
                    AscensionCooldown = a.AscensionCooldown, Grudges = a.Grudges, Happiness = a.Happiness, BossRelation = a.BossRelation, Copper = a.Copper, Gear = a.Gear,
                    Weapon = Of(a.MainHand), OffHand = Of(a.OffHand), ViewerId = a.ViewerId, ChatName = a.ChatName, LookSeed = a.LookSeed, SkillPicks = a.SkillPicks == null ? null : new List<string>(a.SkillPicks),
                    Armour = a.Armour.Select(Of).ToList(), Civil = a.Civil.Select(Of).ToList(), Wardrobe = a.Wardrobe.ConvertAll(Of), ArmourAtHome = a.ArmourAtHome,
                    Traits = a.Traits == null ? null : new List<string>(a.Traits), Tent = a.Tent, Pack = Of(a.Pack),
                    Hunger = a.Hunger, Thirst = a.Thirst, Bread = a.Bread, Water = a.Water, EmptyCanteens = a.EmptyCanteens, Wheat = a.Wheat, Social = a.Social,
                    Potions = a.Potions, Antidotes = a.Antidotes, BigPack = a.BigPack, HasTorch = a.HasTorch, Blessed = a.Blessed,
                    Drive = a.Drive.Copy(),
                    SuppliesToday = a.SuppliesToday, TrainingsToday = g.TrainingsToday(a), RentsStallToday = g.RentsStallToday(a),
                    Memories = a.Memories?.Entries.ConvertAll(m => new MemoryData
                    {
                        Kind = m.Kind, Other = m.Other, Place = m.Place, Day = m.Day, Feeling = m.Feeling,
                        Weight = m.Weight, Count = m.Count, HeardFrom = m.HeardFrom, Exaggerated = m.Exaggerated,
                        ToldTo = m.ToldTo == null ? new List<string>() : new List<string>(m.ToldTo),
                    }),
                }),
                Board = g.Board.ConvertAll(Of),
                ErrandZones = g.ErrandZones.ConvertAll(Of),
                Away = new List<AwayData>(),
                Storage = g.Storage.ConvertAll(Of),
                SaleList = g.SaleList.ConvertAll(o => new SaleOfferData { Weapon = Of(o.Weapon), Price = o.Price }),
                CrownArmourPack = g.CrownArmourPack,
                ArmourStorage = g.ArmourStorage.ConvertAll(Of),
                ArmourSaleList = g.ArmourSaleList.ConvertAll(o => new ArmourOfferData { Piece = Of(o.Piece), Price = o.Price }),
                Reputation = g.Reputation, GuildRank = g.Rank,
                Relations = new List<RelationData>(),
                Couples = new List<CoupleData>(),
                Deeds = g.Deeds.ConvertAll(d => new DeedData { Kind = d.Kind, Rank = d.Rank, Text = d.Text }),
                Day = g.Day, DayTime = g.DayTime, ReceptionistDismissed = !g.ReceptionistHired, Policy = g.Policy,
                Receptionists = g.Receptionists.Select(r => new ReceptionistData
                {
                    Tier = r.Tier,
                    Seed = r.Seed,
                    ShiftEnd = r.ShiftEnd,
                }).ToList(),
                Stock = Of(g.Stock),
                MarketSeed = g.Seed, PlotPrice = g.PlotPrice,
                PlayerName = g.PlayerLook?.Name, PlayerSurname = g.PlayerLook?.Surname, PlayerAlias = g.PlayerLook?.Alias,
                Aliases = g.Aliases.Count == 0 ? null : g.Aliases.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => new AliasData { Name = p.Key, Alias = p.Value }).ToList(),
                PlayerFemale = g.PlayerLook?.Female ?? false,
                PlayerLook = g.PlayerLook == null ? null : (g.PlayerLook.Values ?? new Dictionary<string, int>())
                    .Select(p => new LookValueData { Id = p.Key, Value = p.Value })
                    .OrderBy(v => v.Id, StringComparer.Ordinal).ToList(),
                PlayerIdleStance = g.PlayerLook?.IdleStance,
                PlayerSitStyle = g.PlayerLook?.SitStyle,
                PlayerGear = Of(g.PlayerGear),
                PlayerStorageWeapons = g.PlayerStorage.Weapons.Count > 0 ? g.PlayerStorage.Weapons.ConvertAll(Of) : null,
                PlayerStorageResources = g.PlayerStorage.Resources.Count > 0 ? Of(g.PlayerStorage.Resources) : null,
                PlayerLevel = g.PlayerStats.Level,
                PlayerExperience = g.PlayerExperience,
                PlayerJobExperience = (int[])g.playerJobExperience.Clone(),
                PlayerMainJobs = (int[])g.playerMainJobs.Clone(),
                PlayerMainJobExperience = (int[])g.playerMainJobExperience.Clone(),
                Designs = new List<CraftDesign>(g.Designs),
                PlayerSkillPicks = new List<string>(g.PlayerSkillPicks), PlayerPassives = g.PlayerPassives.Ranks(),
                ClassPending = g.ClassPending, BossClass = g.BossClass,
                Kingdom = g.Kingdom, GuildName = g.Name, Hardcore = g.Hardcore, StreamerMode = g.StreamerMode, LastNpcArrivalHours = g.LastNpcArrivalHours, Crest = g.Crest?.Clone(), HallDoorClosed = g.HallDoorClosed,
                TutorialStep = g.Tutorial.Step,
                TutorialGoldGranted = g.Tutorial.GoldGranted,
                TutorialBuildOpened = g.Tutorial.BuildModeOpened,
                DungeonsCompleted = g.DungeonsCompleted,
                Bestiary = g.Bestiary.Entries.Count == 0 ? null : g.Bestiary.Entries.Values.OrderBy(e => (int)e.Species).Select(e => new BestiaryEntryData
                {
                    Species = e.Species, Kills = e.Kills, EliteKills = e.EliteKills, BossKills = e.BossKills, LastDefeatedDay = e.LastDefeatedDay,
                }).ToList(),
                UnlockedTitles = g.UnlockedTitles.Count == 0 ? null : new List<TitleId>(g.UnlockedTitles),
                EquippedTitle = g.EquippedTitle,
                BossPath = g.BossPath,
                OverflowPressure = g.OverflowPressure,
                OverflowActive = g.OverflowActive,
                ActiveWorldEvent = g.ActiveWorldEvent,
                WorldEventUntilDay = g.WorldEventUntilDay,
                FeastBuffUntilDay = g.FeastBuffUntilDay,
                Rival = g.Rival,
                Letters = g.Letters.ConvertAll(Of),
                PendingReplies = g.PendingReplies.ConvertAll(Of),
                NextLetterId = g.NextLetterId,
                CustomErrandCounter = g.CustomErrandCounter,
                NextMissionId = g.NextMissionId,
                PlayerStats = Enumerable.Range(0, StatBlock.Count).Select(i => g.PlayerStats[(Stat)i]).ToList(),
                Homes = g.Homes.ConvertAll(h => new HomeData
                {
                    Owner = h.Owner == null ? -1 : g.Adventurers.IndexOf(h.Owner),
                    Plot = h.Plot, Stage = h.Stage, Building = h.Building, BuildStartDay = h.BuildStartDay, Seed = h.Seed, DoorTurn = h.DoorTurn, ForSale = h.ForSale,
                    IsShop = h.IsShop, GuildBuilt = h.GuildBuilt, Trade = h.IsShop ? h.Trade : Trade.Apothecary, Owed = h.IsShop ? h.Owed : 0, ShopStock = h.IsShop ? Of(h.ShopStock) : null,
                    Chest = !h.IsShop ? Of(h.Chest) : null,
                    ShopForSale = h.IsShop ? Of(h.ShopForSale) : null,
                    Weapons = h.Weapons.ConvertAll(Of),
                    Scrap = h.IsShop ? h.Scrap.ConvertAll(Of) : null,
                    Armour = h.IsShop ? h.Armour.ConvertAll(Of) : null,
                }),
                BuyShare = g.BuyShare,
                Listings = g.Listings.OrderBy(p => p.Key, StringComparer.Ordinal)
                    .Select(p => new ListingData { Id = p.Key, Price = p.Value, Units = g.OnShelf(p.Key) }).ToList(),
                SupplyOrders = g.SupplyOrders.ConvertAll(o => new SupplyData { Id = o.Id, Units = o.Units, DueHours = o.DueHours }),
                StandingOrders = g.StandingOrders.Select(p => new StockData { Id = p.Key, Units = p.Value }).ToList(),
                WeaponBuyShare = g.WeaponBuyShare, WeaponBuyMinRarity = (int)g.WeaponBuyMinRarity, BuyTopWeapons = g.BuyTopWeapons,
                Events = g.Events.ConvertAll(e => new PriceEventData
                {
                    Kind = e.Kind, ResourceId = e.ResourceId, Multiplier = e.Multiplier,
                    EndDay = e.EndDay, Wanted = e.Wanted, Delivered = e.Delivered,
                }),
                Uses = g.Uses.Select(p => new UseData { Id = p.Key, Use = p.Value }).OrderBy(u => u.Id, StringComparer.Ordinal).ToList(),
                BusinessPlots = g.BusinessPlots.OrderBy(id => id).ToArray(),
                GuildSites = g.Sites.Values.OrderBy(s => s.SiteId).Select(s => new GuildSiteData
                {
                    SiteId = s.SiteId,
                    Kind = s.Kind,
                    Building = s.Building,
                    BuildStartDay = s.BuildStartDay,
                    Level = s.Level,
                    Upgrading = s.Upgrading,
                    UpgradeStartDay = s.UpgradeStartDay,
                }).ToList(),
                DungeonDanger = g.DungeonDanger.OrderBy(p => p.Key).Select(p => new DangerData { Rank = p.Key, Multiplier = p.Value }).ToList(),
                Today = new DayCountersData
                {
                    Day = g.Day,
                    ResourceIncome = g.ResourceIncomeToday, TownIncome = g.TownIncomeToday, ShopIncome = g.ShopIncomeToday,
                    PaidForResources = g.PaidForResourcesToday, ResourcesToMerchant = g.ResourcesToMerchantToday,
                    ResourceMerchantPaid = g.ResourceMerchantPaidToday, FairSold = g.FairSoldToday, FairPaid = g.FairPaidToday,
                    FairRent = g.FairRentToday, WeaponsToMerchant = g.WeaponsToMerchantToday, WeaponMerchantPaid = g.WeaponMerchantPaidToday,
                    WeaponsSold = g.WeaponsSoldToday, WeaponSales = g.WeaponSalesToday, SaleTax = g.SaleTaxToday,
                },
                WeatherToday = g.WeatherToday == null ? null : new WeatherData
                {
                    Cover = g.WeatherToday.Cover, Front = g.WeatherToday.Front,
                    FrontHour = g.WeatherToday.FrontHour, RainHour = g.WeatherToday.RainHour, RainEndHour = g.WeatherToday.RainEndHour,
                    Rains = g.WeatherToday.Rains, Storm = g.WeatherToday.Storm, Fog = g.WeatherToday.Fog,
                },
            };
            foreach (var (a, b, affinity) in g.Relations())
                if (affinity != 0) data.Relations.Add(new RelationData { A = g.Adventurers.IndexOf(a), B = g.Adventurers.IndexOf(b), Affinity = affinity });
            foreach (var (a, b) in g.Couples())
            {
                int ia = g.Adventurers.IndexOf(a), ib = g.Adventurers.IndexOf(b);
                if (ia >= 0 && ib >= 0 && ia != ib) data.Couples.Add(new CoupleData { A = ia, B = ib });
            }
            if (g.Reserved.Count > 0 || boardRefunds != null)
            {
                var added = new HashSet<Mission>(g.Board);
                foreach (var p in inFlight ?? Array.Empty<AwayParty>())
                    if (p?.Mission != null) added.Add(p.Mission); // its group is saved with it: it is not on offer
                foreach (var m in g.Reserved)
                    if (m != null && added.Add(m)) data.Board.Add(Of(m));
                if (boardRefunds != null)
                    foreach (var m in boardRefunds)
                        if (m != null && added.Add(m)) data.Board.Add(Of(m));
            }
            var source = inFlight ?? g.Away;
            if (source != null)
            {
                var seenMissions = new HashSet<Mission>();
                var seenMembers = new HashSet<int>();
                foreach (var entry in source)
                {
                    if (entry?.Mission == null || entry.Members == null || !seenMissions.Add(entry.Mission)) continue;
                    var indices = new List<int>();
                    foreach (var member in entry.Members)
                    {
                        int idx = member == null ? -1 : g.Adventurers.IndexOf(member);
                        if (idx >= 0 && seenMembers.Add(idx)) indices.Add(idx);
                    }
                    if (indices.Count == 0) continue;
                    data.Away.Add(new AwayData
                    {
                        Mission = Of(entry.Mission),
                        Members = indices,
                        RemainingSeconds = Math.Max(0, entry.RemainingSeconds),
                    });
                }
            }
            return data;
        }

        static void RestoreJobExperience(int[] source, int[] target)
        {
            if (source == null || target == null) return;
            int count = Math.Min(source.Length, target.Length);
            int maxXp = GatheringRules.MaxExperience;
            for (int i = 0; i < count; i++)
                target[i] = Math.Clamp(source[i], 0, maxXp);
        }

        static void RestoreMainJobs(int[] levels, int[] experience, int[] targetLevels, int[] targetExperience)
        {
            if (targetLevels == null || targetExperience == null) return;
            int maxXp = GatheringRules.MaxExperience;
            int count = targetLevels.Length;
            for (int i = 0; i < count; i++)
            {
                int level = levels != null && i < levels.Length
                    ? Math.Clamp(levels[i], 0, ShowcaseTuning.MaxMainJobLevel)
                    : 0;
                if (level <= 0)
                {
                    targetLevels[i] = 0;
                    targetExperience[i] = 0;
                    continue;
                }
                if (experience != null && i < experience.Length && (experience[i] > 0 || level == 1))
                {
                    targetExperience[i] = Math.Clamp(experience[i], 0, maxXp);
                    targetLevels[i] = GatheringRules.LevelFromExperience(targetExperience[i]);
                }
                else
                {
                    targetLevels[i] = level;
                    targetExperience[i] = GatheringRules.ExperienceForLevel(level);
                }
            }
        }

        public static Guild Restore(SaveData d, NarrativeData story = null)
        {
            var g = new Guild { Copper = d.Copper, BossCopper = Math.Max(0, d.BossCopper), Debt = d.Debt, ResourceValue = d.ResourceValue };
            if (d.BossNeedsSaved)
            {
                g.BossHunger = Math.Clamp(d.BossHunger, 0.0, NeedsTuning.Full);
                g.BossThirst = Math.Clamp(d.BossThirst, 0.0, NeedsTuning.Full);
            }
            if (d.UnlockedLicenses != null)
            {
                for (int i = 0; i < d.UnlockedLicenses.Count; i++)
                {
                    int val = d.UnlockedLicenses[i];
                    if (Enum.IsDefined(typeof(GuildLicense), val))
                        g.UnlockedLicenses.Add((GuildLicense)val);
                }
            }
            if (Enum.IsDefined(typeof(GuildPetKind), d.ActivePet))
                g.ActivePet = (GuildPetKind)d.ActivePet;
            g.PetBond = Math.Clamp(d.PetBond, 0, GuildPetRules.MaxBond);
            g.WallLevel = Math.Clamp(d.WallLevel, 0, WallRules.MaxLevel);
            g.CounterLevel = Math.Clamp(d.CounterLevel, 1, CounterRules.MaxLevel);
            g.NextTournamentDay = Math.Max(0, d.NextTournamentDay);
            g.SecretInvasionPool = Math.Clamp(d.SecretInvasionPool, 0, SiegeEscalationRules.MaxPool);
            if (story != null) g.Story = story;
            if (d.Built != null) Array.Copy(d.Built, g.built, Math.Min(d.Built.Length, g.built.Length));
            g.built[(int)Building.ShopCounter] = 1;
            g.built[(int)Building.DisplayCase] = 0;
            foreach (var a in d.Adventurers ?? new List<AdventurerData>())
            {
                var adventurer = new Adventurer(a.Name ?? "?", a.Rank)
                {
                    Gender = a.Gender, Class = a.Class, Level = Math.Clamp(a.Level, Adventurer.MinLevel(a.Rank), Adventurer.MaxLevel(a.Rank)),
                    Experience = a.Experience,
                    ClassPending = a.ClassPending,
                    Surname = a.Surname, Alias = a.Alias, Met = a.Met, RealNameKnown = a.Met && a.RealNameKnown, TraitsKnown = Math.Max(0, a.TraitsKnown), GoalKnown = a.GoalKnown, TalkedDay = a.TalkedDay, LastNoteDay = d.Version < 76 ? -1 : a.LastNoteDay,
                    AscensionCooldown = Math.Max(0, a.AscensionCooldown), Grudges = Math.Max(0, a.Grudges), Happiness = Math.Clamp(a.Happiness, 0, Guild.MaxHappiness),
                    BossRelation = Math.Clamp(a.BossRelation, -Guild.MaxBossRelation, Guild.MaxBossRelation), Copper = a.Copper, Gear = a.Gear,
                    MainHand = Of(a.Weapon), OffHand = Of(a.OffHand), ViewerId = a.ViewerId,
                    ChatName = string.IsNullOrEmpty(a.ChatName) ? null : a.ChatName, LookSeed = a.LookSeed,
                    SkillPicks = a.SkillPicks == null ? null : SkillChoice.Clean(a.Class, a.SkillPicks),
                    Traits = a.Traits?.FindAll(id => !string.IsNullOrEmpty(id)), Tent = a.Tent >= 0 ? a.Tent : null,
                    Hunger = double.IsNaN(a.Hunger) ? NeedsTuning.Full : Math.Clamp(a.Hunger, 0, NeedsTuning.Full),
                    Thirst = double.IsNaN(a.Thirst) ? NeedsTuning.Full : Math.Clamp(a.Thirst, 0, NeedsTuning.Full),
                    Social = double.IsNaN(a.Social) ? NeedsTuning.Full : Math.Clamp(a.Social, 0, NeedsTuning.Full),
                    Bread = Math.Max(0, a.Bread),
                    Water = Math.Max(0, a.Water),
                    EmptyCanteens = Math.Max(0, a.EmptyCanteens),
                    Wheat = Math.Max(0, a.Wheat),
                    Potions = Math.Max(0, a.Potions),
                    Antidotes = Math.Max(0, a.Antidotes),
                    BigPack = a.BigPack,
                    HasTorch = a.HasTorch,
                    Blessed = a.Blessed,
                    InjuredUntilDay = Math.Max(0, a.InjuredUntilDay),
                };
                RestoreWorn(a.Armour, adventurer.Armour, GearKind.Armour);
                RestoreWorn(a.Civil, adventurer.Civil, GearKind.Garment);
                RestoreWardrobe(a.Wardrobe, adventurer.Wardrobe);
                adventurer.ArmourAtHome = a.ArmourAtHome;
                if (TakeLegsOffADress(adventurer.Armour) is GearItem oldLegs)
                    adventurer.Copper += Guild.MerchantArmourPay(oldLegs);
                RestoreJobExperience(a.JobExperience, adventurer.jobExperience);
                RestoreMainJobs(a.MainJobs, a.MainJobExperience, adventurer.mainJobLevels, adventurer.mainJobExperience);
                Units(a.Pack, adventurer.Pack);
                if (a.Drive != null && Enum.IsDefined(typeof(GoalKind), a.Drive.Goal) && Enum.IsDefined(typeof(GoalKind), a.Drive.Dropped)
                    && Enum.IsDefined(typeof(MoodCause), a.Drive.Cause)) adventurer.Drive = a.Drive.Copy();
                foreach (var md in a.Memories ?? new List<MemoryData>())
                {
                    if (md == null || !Enum.IsDefined(typeof(MemoryKind), md.Kind) || !Enum.IsDefined(typeof(Feeling), md.Feeling))
                        continue;
                    var mem = new Memory
                    {
                        Kind = md.Kind, Other = md.Other, Place = md.Place, Day = md.Day, Feeling = md.Feeling,
                        Weight = Math.Clamp(md.Weight, MemoryBook.MinWeight, MemoryBook.MaxWeight),
                        Count = Math.Max(1, md.Count), HeardFrom = md.HeardFrom, Exaggerated = md.Exaggerated,
                    };
                    if (md.ToldTo != null)
                        foreach (var listener in md.ToldTo)
                            if (!string.IsNullOrEmpty(listener) && !mem.ToldTo.Contains(listener))
                                mem.ToldTo.Add(listener);
                    adventurer.Memories.Entries.Add(mem);
                }
                // A pair no hands can hold (only a hand-edited save): the off hand waits in the storage instead.
                if (!Adventurer.CanHold(adventurer.MainHand, adventurer.OffHand)) { g.Storage.Add(adventurer.OffHand); adventurer.OffHand = null; }
                adventurer.GainExperience(0); // levels up any banked experience (version 1) and empties it at the top level
                g.Adventurers.Add(adventurer);
            }
            var zonesById = new Dictionary<int, ErrandZone>();
            foreach (var zd in d.ErrandZones ?? new List<ErrandZoneData>())
            {
                if (zd == null || zd.Id <= 0 || zonesById.ContainsKey(zd.Id)) continue;
                var zone = new ErrandZone
                {
                    Id = zd.Id,
                    Seed = zd.Seed,
                    Uses = Math.Max(0, zd.Uses),
                    Root = zd.Root ?? "",
                    MapId = zd.MapId ?? "",
                    Distance = Enum.IsDefined(typeof(ErrandDistance), zd.Distance) ? zd.Distance : ErrandDistance.Near,
                };
                g.ErrandZones.Add(zone);
                zonesById[zone.Id] = zone;
            }
            bool hasCustomData = d.Version >= 76;
            int maxMissionId = 0;
            foreach (var m in d.Board ?? new List<MissionData>())
            {
                if (m == null) continue;
                var restored = Of(m, zonesById, hasCustomData);
                g.Board.Add(restored);
                if (restored.MissionId > maxMissionId) maxMissionId = restored.MissionId;
            }
            var awayAssigned = new HashSet<Adventurer>();
            foreach (var aw in d.Away ?? new List<AwayData>())
            {
                if (aw?.Mission == null || aw.Members == null) continue;
                var restoredMission = Of(aw.Mission, zonesById, hasCustomData);
                if (restoredMission.MissionId > maxMissionId) maxMissionId = restoredMission.MissionId;
                var party = new AwayParty
                {
                    Mission = restoredMission,
                    RemainingSeconds = double.IsNaN(aw.RemainingSeconds) || double.IsInfinity(aw.RemainingSeconds) ? 0 : Math.Max(0, aw.RemainingSeconds),
                };
                foreach (int idx in aw.Members)
                {
                    if (idx < 0 || idx >= g.Adventurers.Count) continue;
                    var member = g.Adventurers[idx];
                    if (awayAssigned.Add(member)) party.Members.Add(member);
                }
                if (party.Members.Count > 0) g.Away.Add(party);
            }
            // A clock the save cannot back (only a hand-edited one) is pulled into the day; an unknown policy is the cautious one.
            g.Day = Math.Max(0, d.Day);
            RestoreToday(d, g);
            g.DayTime = double.IsNaN(d.DayTime) ? 0 : Math.Clamp(d.DayTime, 0, Guild.DaySeconds * 0.99);
            g.Policy = Enum.IsDefined(typeof(ReceptionPolicy), d.Policy) ? d.Policy : ReceptionPolicy.Cautious;
            foreach (var s in d.Storage ?? new List<WeaponData>()) g.Storage.Add(Of(s));
            g.TavernWaiter = d.TavernWaiter;
            if (d.MannequinWeapon > 0 && d.MannequinWeapon <= g.Storage.Count) g.MannequinWeapon = g.Storage[d.MannequinWeapon - 1];
            foreach (var o in d.SaleList ?? new List<SaleOfferData>())
            {
                var w = Of(o?.Weapon);
                if (w == null) continue;
                if (Weapon.HasHiddenMagic(w)) g.Storage.Add(w);
                else if (o.Price >= 1) g.SaleList.Add(new SaleOffer { Weapon = w, Price = o.Price });
            }
            g.CrownArmourPack = d.CrownArmourPack;
            foreach (var p in d.ArmourStorage ?? new List<GearItemData>())
                if (Of(p) is { Kind: GearKind.Armour } piece) g.ArmourStorage.Add(piece);
            foreach (var o in d.ArmourSaleList ?? new List<ArmourOfferData>())
                if (o != null && o.Price >= 1 && Of(o.Piece) is { Kind: GearKind.Armour } piece)
                    g.ArmourSaleList.Add(new ArmourOffer { Piece = piece, Price = o.Price });
            // Relations pointing at no one (only a hand-edited save) are dropped; a rank the save cannot back is clamped.
            foreach (var r in d.Relations ?? new List<RelationData>())
                if (r != null && r.A >= 0 && r.B >= 0 && r.A < g.Adventurers.Count && r.B < g.Adventurers.Count)
                    g.SetAffinity(g.Adventurers[r.A], g.Adventurers[r.B], r.Affinity);
            foreach (var c in d.Couples ?? new List<CoupleData>())
                if (c != null && c.A >= 0 && c.B >= 0 && c.A < g.Adventurers.Count && c.B < g.Adventurers.Count && c.A != c.B)
                    g.SetCouple(g.Adventurers[c.A], g.Adventurers[c.B]);
            g.Rank = (Rank)Math.Clamp((int)d.GuildRank, (int)Rank.F, (int)Rank.S);
            g.Earn(Math.Max(0, d.Reputation)); // also catches up a rank the reputation already earned
            foreach (var r in d.Receptionists ?? new List<ReceptionistData>())
            {
                if (r == null || double.IsNaN(r.ShiftEnd) || double.IsInfinity(r.ShiftEnd)) continue;
                if (g.Receptionists.Count >= g.MaxWindows) break;
                int tier = Math.Clamp(r.Tier, Guild.MinReceptionistTier, g.MaxReceptionistTier);
                g.RestoreReceptionist(new ReceptionistShift(tier, r.Seed, r.ShiftEnd));
            }
            foreach (var deed in d.Deeds ?? new List<DeedData>())
                if (deed != null && deed.Text != null && Enum.IsDefined(typeof(DeedKind), deed.Kind))
                    g.Deeds.Add(new Deed { Kind = deed.Kind, Rank = (Rank)Math.Clamp((int)deed.Rank, 0, (int)Rank.S), Text = deed.Text });
            // Resources and homes: entries a hand-edited save cannot back (no owner, a plot or owner twice) are dropped.
            Units(d.Stock, g.Stock);
            Units(d.Shop, g.Stock);
            foreach (var u in d.Uses ?? new List<UseData>())
                if (u != null && !string.IsNullOrEmpty(u.Id) && Enum.IsDefined(typeof(ResourceUse), u.Use)
                    && u.Use != ResourceUse.Crown && u.Use != ResourceUse.Shop)
                    g.Uses[u.Id] = u.Use;
            foreach (var l in d.Listings ?? new List<ListingData>())
                if (l != null && !string.IsNullOrEmpty(l.Id))
                {
                    g.Listings[l.Id] = Math.Max(0, l.Price);
                    if (l.Units > 0) g.ShelfUnits[l.Id] = Math.Min(l.Units, ShopTuning.SlotUnits);
                }
            foreach (var o in d.SupplyOrders ?? new List<SupplyData>())
                if (o != null && !string.IsNullOrEmpty(o.Id) && o.Units > 0 && !double.IsNaN(o.DueHours))
                    g.SupplyOrders.Add(new SupplyOrder { Id = o.Id, Units = o.Units, DueHours = o.DueHours });
            foreach (var o in d.StandingOrders ?? new List<StockData>())
                if (o != null) g.SetStandingOrder(o.Id, o.Units);
            g.SetBuyShare(d.BuyShare ?? Guild.DefaultBuyShare);
            g.SetWeaponBuyShare(d.WeaponBuyShare ?? Guild.DefaultWeaponBuyShare);
            g.SetWeaponBuyMinRarity((Rarity)(d.WeaponBuyMinRarity ?? (int)Guild.DefaultWeaponBuyMinRarity));
            g.BuyTopWeapons = d.BuyTopWeapons ?? false;
            g.Seed = d.MarketSeed;
            foreach (var p in d.Aliases ?? new List<AliasData>())
                if (!string.IsNullOrEmpty(p?.Name) && !string.IsNullOrEmpty(p.Alias)) g.aliases[p.Name] = p.Alias;
            g.SetPlotPrice(d.PlotPrice > 0 ? d.PlotPrice : Guild.DefaultPlotPrice); // 0: a save written from code without it
            if (d.PlayerLook != null || !string.IsNullOrEmpty(d.PlayerName))
            {
                var look = new CharacterLook
                {
                    Name = d.PlayerName ?? "", Surname = d.PlayerSurname, Alias = d.PlayerAlias, Female = d.PlayerFemale,
                    IdleStance = IdleStances.ValidStance(d.PlayerIdleStance, d.PlayerFemale),
                    SitStyle = IdleStances.ValidSit(d.PlayerSitStyle, d.PlayerFemale),
                };
                if (d.PlayerLook != null)
                    foreach (var entry in d.PlayerLook)
                        if (entry != null && !string.IsNullOrEmpty(entry.Id))
                            look.Set(entry.Id, entry.Value);
                g.PlayerLook = look;
            }
            if (d.PlayerGear != null && (d.Version == 0 || d.Version >= 39))
            {
                g.PlayerGear.Clear();
                if (d.PlayerGear.Backpack != null)
                {
                    int n = Math.Min(d.PlayerGear.Backpack.Count, BossGear.BackpackSize);
                    for (int i = 0; i < n; i++)
                        g.PlayerGear.Backpack[i] = Of(d.PlayerGear.Backpack[i]);
                }
                var main = Of(d.PlayerGear.MainHand);
                if (main != null && main.Kind == GearKind.Weapon)
                {
                    if (main.Weapon.Hands == Handedness.OffHandOnly) g.PlayerGear.TryAddToBackpack(main);
                    else g.PlayerGear.MainHand = main;
                }
                var off = Of(d.PlayerGear.OffHand);
                if (off != null && off.IsTorch)
                {
                    if (!g.PlayerGear.EquipTorchDirect(off.Fuel)) g.PlayerGear.TryAddToBackpack(off);
                }
                else if (off != null && off.Kind == GearKind.Weapon)
                {
                    if (Adventurer.CanHold(g.PlayerGear.MainHand?.Weapon, off.Weapon)) g.PlayerGear.OffHand = off;
                    else g.PlayerGear.TryAddToBackpack(off);
                }
                RestoreWorn(d.PlayerGear.Armour, g.PlayerGear.Armour, GearKind.Armour);
                if (TakeLegsOffADress(g.PlayerGear.Armour) is GearItem playerLegs && !g.PlayerGear.TryAddToBackpack(playerLegs))
                    g.ArmourStorage.Add(playerLegs);
                if (d.PlayerGear.Civil != null)
                {
                    int n = Math.Min(d.PlayerGear.Civil.Count, GearTuning.CivilSlotCount);
                    for (int i = 0; i < n; i++)
                    {
                        var garment = Of(d.PlayerGear.Civil[i]);
                        if (garment != null && garment.Kind == GearKind.Garment && (int)garment.Slot == i)
                            g.PlayerGear.Civil[i] = garment;
                    }
                }
                RestoreWardrobe(d.PlayerGear.Wardrobe, g.PlayerGear.Wardrobe);
                g.PlayerGear.StockingSides = d.PlayerGear.StockingSides is >= 0 and <= 2 ? d.PlayerGear.StockingSides : 0;
                g.PlayerGear.GloveSides = d.PlayerGear.GloveSides is >= 0 and <= 2 ? d.PlayerGear.GloveSides : 0;
                g.PlayerGear.ArmourAtHome = d.PlayerGear.ArmourAtHome;
                g.PlayerGear.TopTuckedIn = d.PlayerGear.TopTuckedIn; // missing (older than 47): false, worn over
                g.PlayerGear.QuickBar.Load(d.PlayerGear.QuickBar); // missing (older than 62): empty
                g.PlayerGear.LoadAmmoChoices(d.PlayerGear.AmmoChoice); // missing (older than 63): whatever is carried
            }
            foreach (var w in d.PlayerStorageWeapons ?? new List<WeaponData>())
            {
                var restoredWeapon = Of(w);
                if (restoredWeapon != null) g.PlayerStorage.Weapons.Add(restoredWeapon);
            }
            Units(d.PlayerStorageResources, g.PlayerStorage.Resources);
            // The player's own character carries canteens and bread in the backpack: Water (< 60) and Bread (< 61) move there as room allows.
            if (g.PlayerAdventurer is Adventurer me)
            {
                if (me.Water > 0)
                {
                    g.PlayerGear.AddResource(ShowcaseTuning.FullCanteenId, Math.Min(me.Water, ShowcaseTuning.CanteenCarry - g.PlayerCanteens()));
                    me.Water = 0;
                }
                if (me.Bread > 0)
                {
                    g.PlayerGear.AddResource(NeedsTuning.BreadId, me.Bread);
                    me.Bread = 0;
                }
            }
            // A block that breaks the rules (hand-edited file) starts over unspent rather than giving free points.
            var stats = new StatBlock(d.PlayerLevel);
            if (d.PlayerStats != null && d.PlayerStats.Count == StatBlock.Count)
            {
                for (int i = 0; i < StatBlock.Count; i++) stats.Set((Stat)i, d.PlayerStats[i]);
                if (!stats.Legal) stats.Reset();
            }
            g.PlayerStats = stats;
            g.PlayerExperience = stats.Level >= BossXp.MaxLevel ? 0 : Math.Clamp(d.PlayerExperience, 0, BossXp.ToNextLevel(stats.Level) - 1);
            RestoreJobExperience(d.PlayerJobExperience, g.playerJobExperience);
            RestoreMainJobs(d.PlayerMainJobs, d.PlayerMainJobExperience, g.playerMainJobs, g.playerMainJobExperience);
            g.ClassPending = d.ClassPending;
            g.BossClass = Enum.IsDefined(typeof(AdventurerClass), d.BossClass) ? d.BossClass : AdventurerClass.Warrior;
            foreach (var design in d.Designs ?? new List<CraftDesign>())
                if (design != null && Guild.RecipeOf(design.Slot, design.Style) != null && Guild.CleanDesignName(design.Name) != null && g.Designs.Count < TailorTuning.BookSize)
                    g.Designs.Add(design);
            if (!g.ClassPending) g.PlayerSkillPicks.AddRange(SkillChoice.Clean(g.PlayerClass, d.PlayerSkillPicks, SkillChoice.Earned(stats.Level)));
            g.PlayerPassives.Load(d.PlayerPassives);
            g.Kingdom = Enum.IsDefined(typeof(KingdomId), d.Kingdom) ? d.Kingdom : KingdomId.None;
            g.Name = Guild.NormalizeName(d.GuildName);
            g.Hardcore = d.Hardcore;
            g.StreamerMode = d.StreamerMode;
            g.LastNpcArrivalHours = double.IsNaN(d.LastNpcArrivalHours) || double.IsInfinity(d.LastNpcArrivalHours) ? 0 : d.LastNpcArrivalHours;
            g.Crest = d.Crest?.Clone().Normalize();
            g.HallDoorClosed = d.HallDoorClosed;
            g.DungeonsCompleted = Math.Max(0, d.DungeonsCompleted);
            g.Rival = d.Rival?.Normalize();
            g.Bestiary.Load((d.Bestiary ?? new List<BestiaryEntryData>()).Select(b => b == null ? null : new BestiaryEntry
            {
                Species = b.Species, Kills = Math.Max(0, b.Kills), EliteKills = Math.Max(0, b.EliteKills), BossKills = Math.Max(0, b.BossKills), LastDefeatedDay = Math.Max(0, b.LastDefeatedDay),
            }));
            g.UnlockedTitles.Clear();
            if (d.UnlockedTitles != null) g.UnlockedTitles.AddRange(d.UnlockedTitles);
            g.EquippedTitle = d.EquippedTitle;
            g.BossPath = d.BossPath;
            g.OverflowPressure = Math.Clamp(d.OverflowPressure, 0, DungeonOverflowTuning.MaxPressure);
            g.OverflowActive = d.OverflowActive;
            g.ActiveWorldEvent = d.ActiveWorldEvent;
            g.WorldEventUntilDay = Math.Max(0, d.WorldEventUntilDay);
            g.FeastBuffUntilDay = Math.Max(0, d.FeastBuffUntilDay);
            if (d.Version >= 76)
            {
                g.CustomErrandCounter = Math.Max(0, d.CustomErrandCounter);
                int maxLetterId = 0;
                foreach (var ld in d.Letters ?? new List<LetterData>())
                {
                    if (ld == null || ld.Id <= 0) continue;
                    if (!Enum.IsDefined(typeof(LetterKind), ld.Kind) || !Enum.IsDefined(typeof(LetterState), ld.State)) continue;
                    g.Letters.Add(Of(ld));
                    if (ld.Id > maxLetterId) maxLetterId = ld.Id;
                }
                foreach (var pd in d.PendingReplies ?? new List<PendingLetterReplyData>())
                {
                    if (pd == null) continue;
                    g.PendingReplies.Add(Of(pd));
                }
                g.NextLetterId = Math.Max(1, Math.Max(d.NextLetterId, maxLetterId + 1));
                g.NextMissionId = Math.Max(1, Math.Max(d.NextMissionId, maxMissionId + 1));
            }
            else
            {
                g.CustomErrandCounter = 0;
                g.NextLetterId = 1;
                g.NextMissionId = 1;
            }
            g.Tutorial.Restore(d.TutorialStep, d.TutorialGoldGranted, d.TutorialBuildOpened);
            if (d.BusinessPlots != null)
                foreach (int id in d.BusinessPlots)
                    if (id >= 0) g.SetPlotUse(id, true);
            foreach (var s in d.GuildSites ?? new List<GuildSiteData>())
            {
                if (s == null || s.SiteId < 0 || !Enum.IsDefined(typeof(GuildSiteKind), s.Kind) || g.Sites.ContainsKey(s.SiteId))
                    continue;
                double buildStartDay = s.Building
                    ? (double.IsNaN(s.BuildStartDay) || double.IsInfinity(s.BuildStartDay) || s.BuildStartDay <= 0 ? g.GameDays : s.BuildStartDay)
                    : 0;
                int level = s.Kind == GuildSiteKind.Fair ? Math.Clamp(s.Level, 1, Guild.FairMaxLevel) : 1;
                bool upgrading = s.Kind == GuildSiteKind.Fair && !s.Building && s.Upgrading && level < Guild.FairMaxLevel;
                double upgradeStartDay = upgrading
                    ? (double.IsNaN(s.UpgradeStartDay) || double.IsInfinity(s.UpgradeStartDay) || s.UpgradeStartDay <= 0 ? g.GameDays : s.UpgradeStartDay)
                    : 0;
                g.Sites[s.SiteId] = new GuildSiteState
                {
                    SiteId = s.SiteId,
                    Kind = s.Kind,
                    Building = s.Building,
                    BuildStartDay = buildStartDay,
                    Level = level,
                    Upgrading = upgrading,
                    UpgradeStartDay = upgradeStartDay,
                };
                if (s.SiteId + 1 > g.SiteCount)
                    g.SetSiteCount(s.SiteId + 1);
            }
            foreach (var h in d.Homes ?? new List<HomeData>())
            {
                if (h == null || h.Plot < 0 || !Enum.IsDefined(typeof(HomeStage), h.Stage) || g.PlotTaken(h.Plot)) continue;
                if (h.ForSale && h.Owner < 0)
                {
                    var resale = new Home
                    {
                        Owner = null, Plot = h.Plot,
                        Stage = h.IsShop ? HomeStage.Plot : h.Stage,
                        Building = false, Seed = h.Seed, DoorTurn = h.DoorTurn & 3,
                        ForSale = true, IsShop = h.IsShop,
                        GuildBuilt = h.GuildBuilt,
                    };
                    if (!h.IsShop) // what its dead owner kept there goes to whoever buys it
                    {
                        Units(h.Chest, resale.Chest);
                        foreach (var wd in h.Weapons ?? new List<WeaponData>())
                            if (Of(wd) is Weapon w) resale.Weapons.Add(w);
                    }
                    g.Homes.Add(resale);
                }
                else if (!h.ForSale && h.Owner < 0 && h.Building)
                {
                    double buildStartDay = double.IsNaN(h.BuildStartDay) || double.IsInfinity(h.BuildStartDay) || h.BuildStartDay <= 0 ? g.GameDays : h.BuildStartDay;
                    g.Homes.Add(new Home
                    {
                        Owner = null, Plot = h.Plot,
                        Stage = h.IsShop ? HomeStage.Plot : h.Stage,
                        Building = true, BuildStartDay = buildStartDay,
                        Seed = h.Seed, DoorTurn = h.DoorTurn & 3, ForSale = false,
                        IsShop = h.IsShop, GuildBuilt = h.GuildBuilt,
                    });
                }
                else if (!h.ForSale && h.Owner >= 0 && h.Owner < g.Adventurers.Count)
                {
                    var owner = g.Adventurers[h.Owner];
                    if (h.IsShop ? g.ShopOf(owner) != null : g.HomeOf(owner) != null) continue;
                    bool building = !h.IsShop && h.Building && h.Stage < HomeStage.Manor;
                    double buildStartDay = building
                        ? (double.IsNaN(h.BuildStartDay) || double.IsInfinity(h.BuildStartDay) || h.BuildStartDay <= 0 ? g.GameDays : h.BuildStartDay)
                        : 0;
                    var home = new Home
                    {
                        Owner = owner, Plot = h.Plot,
                        Stage = h.IsShop ? HomeStage.Plot : h.Stage,
                        Building = building,
                        BuildStartDay = buildStartDay,
                        Seed = h.Seed, DoorTurn = h.DoorTurn & 3, IsShop = h.IsShop,
                        GuildBuilt = h.GuildBuilt,
                        Trade = h.IsShop ? (Enum.IsDefined(typeof(Trade), h.Trade) ? h.Trade : Guild.TradeOf(owner.Name)) : Trade.Apothecary,
                        Owed = h.IsShop ? Math.Max(0, h.Owed) : 0,
                    };
                    if (h.IsShop)
                    {
                        Units(h.ShopStock, home.ShopStock);
                        Units(h.ShopForSale, home.ShopForSale);
                    }
                    else
                        Units(h.Chest, home.Chest);
                    foreach (var wd in h.Weapons ?? new List<WeaponData>())
                    {
                        var w = Of(wd);
                        if (w != null) home.Weapons.Add(w);
                    }
                    if (h.IsShop)
                        foreach (var pd in h.Armour ?? new List<GearItemData>())
                            if (Of(pd) is { Kind: GearKind.Armour } piece) home.Armour.Add(piece);
                    if (h.IsShop)
                        foreach (var wd in h.Scrap ?? new List<WeaponData>())
                        {
                            var w = Of(wd);
                            if (w != null) home.Scrap.Add(w);
                        }
                    g.Homes.Add(home);
                }
            }
            if (d.Version < 21 || d.NeedsSaleListMigration)
                foreach (var home in g.Homes)
                    if (home.IsShop && home.Owner != null) g.RefillSaleList(home);
            foreach (var dd in d.DungeonDanger ?? new List<DangerData>())
                if (dd != null && Enum.IsDefined(typeof(Rank), dd.Rank) && !double.IsNaN(dd.Multiplier) && dd.Multiplier >= 1.0)
                    g.DungeonDanger[dd.Rank] = Math.Min(Guild.MaxDungeonDanger, dd.Multiplier);
            if (d.WeatherToday != null)
            {
                double cover = double.IsNaN(d.WeatherToday.Cover) ? 0 : Math.Clamp(d.WeatherToday.Cover, 0, 1);
                double frontHour = double.IsNaN(d.WeatherToday.FrontHour) ? 0 : Math.Clamp(d.WeatherToday.FrontHour, 0, 24);
                double rainHour = double.IsNaN(d.WeatherToday.RainHour) ? frontHour : Math.Clamp(d.WeatherToday.RainHour, frontHour, 24);
                double rainEndHour = double.IsNaN(d.WeatherToday.RainEndHour) ? rainHour : Math.Clamp(d.WeatherToday.RainEndHour, rainHour, 24);
                g.WeatherToday = new WeatherDay
                {
                    Cover = cover, Front = d.WeatherToday.Front,
                    FrontHour = frontHour, RainHour = rainHour, RainEndHour = rainEndHour,
                    Rains = d.WeatherToday.Rains, Storm = d.WeatherToday.Storm, Fog = d.WeatherToday.Fog,
                };
            }
            foreach (var e in d.Events ?? new List<PriceEventData>())
                if (e != null && !string.IsNullOrEmpty(e.Kind) && !string.IsNullOrEmpty(e.ResourceId)
                    && !double.IsNaN(e.Multiplier) && e.Multiplier > 0)
                    g.Events.Add(new PriceEvent
                    {
                        Kind = e.Kind, ResourceId = e.ResourceId, Multiplier = e.Multiplier,
                        EndDay = e.EndDay, Wanted = Math.Max(0, e.Wanted), Delivered = Math.Max(0, e.Delivered),
                    });
            return g;
        }

        // The saved guild, or null to start a new one. A save that cannot be read is set aside, never overwritten.
        public static Guild Load(ISaveRepository repository, Action<string> warn, out SaveData data, NarrativeData story = null)
        {
            data = null;
            for (string json = repository.Read(); json != null; json = repository.Read())
                try
                {
                    data = Read(json);
                    return Restore(data, story);
                }
                catch (Exception e)
                {
                    repository.SetAside();
                    warn($"Unreadable save set aside, {(repository.Read() == null ? "starting a new game" : "trying the one before it")}: {e.Message}");
                    data = null;
                }
            return null;
        }

        static List<StockData> Of(Dictionary<string, int> units) =>
            units.Select(p => new StockData { Id = p.Key, Units = p.Value }).OrderBy(s => s.Id, StringComparer.Ordinal).ToList();

        // Entries a hand-edited save cannot back (no id, no units) are dropped; an id twice adds up.
        static void Units(List<StockData> from, Dictionary<string, int> to)
        {
            foreach (var s in from ?? new List<StockData>())
                if (s != null && !string.IsNullOrEmpty(s.Id) && s.Units > 0) to[s.Id] = (to.TryGetValue(s.Id, out int had) ? had : 0) + s.Units;
        }

        static WeaponData Of(Weapon s) => s == null ? null
            : new WeaponData
            {
                Family = s.Family, BlueprintSeed = s.BlueprintSeed, ValueSeed = s.ValueSeed, Rarity = s.Rarity, AppraisedValue = s.AppraisedValue,
                History = s.History == null ? null : new WeaponHistoryData
                {
                    FinderName = s.History.FinderName, OriginDungeon = s.History.OriginDungeon, Kills = s.History.Kills,
                    BossKills = s.History.BossKills, ForgedDay = s.History.ForgedDay, TemperLevel = s.History.TemperLevel,
                    EnchantmentElement = s.History.EnchantmentElement,
                },
            };

        static Weapon Of(WeaponData d)
        {
            if (d == null) return null;
            var s = WeaponGenerator.Generate(d.Family, d.BlueprintSeed, d.ValueSeed, d.Rarity);
            s.AppraisedValue = d.AppraisedValue;
            if (d.History != null)
                s.History = new WeaponChronicle
                {
                    FinderName = d.History.FinderName, OriginDungeon = d.History.OriginDungeon,
                    Kills = Math.Max(0, d.History.Kills), BossKills = Math.Max(0, d.History.BossKills),
                    ForgedDay = Math.Max(0, d.History.ForgedDay),
                    TemperLevel = Math.Clamp(d.History.TemperLevel, 0, WeaponHistoryRules.MaxTemperLevel),
                    EnchantmentElement = d.History.EnchantmentElement,
                };
            return s;
        }

        // The archer's tunic looks (seed % 12, HeavyArmour.ArcherVariantOf) that version 79 turns into dresses: elven 0, 2, 4, 7; human 8, 9.
        static readonly int[] OldArcherTunicLooks = { 0, 2, 4, 7, 8, 9 };
        const int OldArcherLooks = 12;

        // Before 79: a woman Marksman's worn Common cloth tunic becomes a dress (see 79 above); Restore then takes her Legs piece off.
        static void OldTunicToDress(List<GearItemData> worn, AdventurerClass cls, bool female)
        {
            var chest = worn != null && worn.Count > (int)GearSlot.Chest ? worn[(int)GearSlot.Chest] : null;
            if (female && cls == AdventurerClass.Marksman && chest != null && chest.Kind == GearKind.Armour && chest.Slot == GearSlot.Chest
                && chest.Weight == Armour.Cloth && chest.Rarity == Rarity.Common && chest.Style == 0
                && Array.IndexOf(OldArcherTunicLooks, ((chest.Seed % OldArcherLooks) + OldArcherLooks) % OldArcherLooks) >= 0)
                chest.Style = GearTuning.DressStyle;
        }

        // A dress takes the Legs piece off (a migrated save, or a hand-edited one); returned so the caller puts it somewhere, or null.
        static GearItem TakeLegsOffADress(GearItem[] worn)
        {
            if (!(worn[(int)GearSlot.Chest] is { IsDress: true })) return null;
            var legs = worn[(int)GearSlot.Legs];
            worn[(int)GearSlot.Legs] = null;
            return legs;
        }

        // Each piece in its own slot; anything else (only a hand-edited save) is dropped.
        static void RestoreWorn(List<GearItemData> from, GearItem[] to, GearKind kind)
        {
            for (int i = 0; i < to.Length && i < (from?.Count ?? 0); i++)
            {
                var piece = Of(from[i]);
                if (piece != null && piece.Kind == kind && (int)piece.Slot == i) to[i] = piece;
            }
        }

        static void RestoreWardrobe(List<GearItemData> from, List<GearItem> to)
        {
            foreach (var data in from ?? new List<GearItemData>())
                if (Of(data) is { Kind: GearKind.Garment } garment && to.Count < TailorTuning.WardrobeSize) to.Add(garment);
        }

        static GearItemData Of(GearItem item) => item == null ? null : new GearItemData
        {
            Kind = item.Kind,
            Weapon = item.Kind == GearKind.Weapon ? Of(item.Weapon) : null,
            Slot = item.Slot,
            Weight = item.Weight,
            Rarity = item.Rarity,
            Seed = item.Seed,
            Style = item.Style,
            ResourceId = item.ResourceId,
            Count = item.Count,
            Tint = item.Tint, Tint2 = item.Tint2, BandTint = item.BandTint, BowTint = item.BowTint,
            CuffTint = item.CuffTint, TrimTint = item.TrimTint, MetalTint = item.MetalTint, LeatherTint = item.LeatherTint,
            Maker = item.Maker,
            Fuel = item.IsTorch ? item.Fuel : 0f,
        };

        static GearItem Of(GearItemData d)
        {
            if (d == null || !Enum.IsDefined(typeof(GearKind), d.Kind)) return null;
            switch (d.Kind)
            {
                case GearKind.Weapon:
                    var w = Of(d.Weapon);
                    return w == null ? null : GearItem.OfWeapon(w);
                case GearKind.Armour:
                    if (!Enum.IsDefined(typeof(GearSlot), d.Slot) || !Enum.IsDefined(typeof(Armour), d.Weight)) return null;
                    var rarity = (Rarity)Math.Clamp((int)d.Rarity, (int)Rarity.Common, (int)Rarity.Mythic);
                    return GearItem.OfArmour(d.Slot, d.Weight, rarity, d.Seed, d.Maker, Math.Max(0, d.Style));
                case GearKind.Garment:
                    if (!Enum.IsDefined(typeof(GearSlot), d.Slot)) return null;
                    if (d.Slot == GearSlot.Stockings) return GearItem.OfStockings(Math.Max(0, d.Style), d.Tint, d.Tint2, d.BandTint, d.BowTint);
                    if (d.Slot == GearSlot.Gloves) return GearItem.OfGloves(Math.Max(0, d.Style), d.Tint, d.Tint2, d.BandTint, d.CuffTint, d.TrimTint, d.MetalTint, d.LeatherTint);
                    return GearItem.OfGarment(d.Slot, Math.Max(0, d.Style), d.Seed, d.Tint);
                case GearKind.Resource:
                    if (string.IsNullOrEmpty(d.ResourceId)) return null;
                    if (d.ResourceId == ShowcaseTuning.TorchId && d.Count == 1 && d.Fuel > 0f)
                        return GearItem.OfTorch(d.Fuel);
                    return GearItem.OfResource(d.ResourceId, Math.Clamp(d.Count, 1, GearTuning.StackMax), (Rarity)Math.Clamp((int)d.Rarity, (int)Rarity.Common, (int)Rarity.Mythic));
                default:
                    return null;
            }
        }

        static GearData Of(BossGear gear)
        {
            if (gear == null) return null;
            var backpack = new List<GearItemData>(BossGear.BackpackSize);
            for (int i = 0; i < BossGear.BackpackSize; i++) backpack.Add(Of(gear.Backpack[i]));
            var armour = new List<GearItemData>(GearTuning.SlotCount);
            var civil = new List<GearItemData>(GearTuning.CivilSlotCount);
            for (int i = 0; i < GearTuning.SlotCount; i++) armour.Add(Of(gear.Armour[i]));
            for (int i = 0; i < GearTuning.CivilSlotCount; i++) civil.Add(Of(gear.Civil[i]));
            return new GearData
            {
                Backpack = backpack,
                MainHand = Of(gear.MainHand),
                OffHand = Of(gear.OffHand),
                Armour = armour,
                Civil = civil,
                Wardrobe = gear.Wardrobe.ConvertAll(Of),
                StockingSides = gear.StockingSides,
                GloveSides = gear.GloveSides,
                TopTuckedIn = gear.TopTuckedIn,
                ArmourAtHome = gear.ArmourAtHome,
                QuickBar = new List<string>(gear.QuickBar.ToArray()),
                AmmoChoice = new List<string>(gear.AmmoChoices),
            };
        }

        static ErrandZoneData Of(ErrandZone z) => z == null ? null : new ErrandZoneData
        {
            Id = z.Id,
            Seed = z.Seed,
            Uses = z.Uses,
            Root = z.Root,
            MapId = z.MapId,
            Distance = z.Distance,
        };

        static ErrandData Of(Errand e)
        {
            if (e == null) return null;
            var enemies = new List<ErrandEnemyGroupData>(e.Enemies?.Count ?? 0);
            if (e.Enemies != null)
                for (int i = 0; i < e.Enemies.Count; i++)
                {
                    var g = e.Enemies[i];
                    if (g != null) enemies.Add(new ErrandEnemyGroupData { Species = g.Species, Spot = g.Spot, Count = g.Count });
                }
            var goals = new List<ErrandGoalData>(e.Goals?.Count ?? 0);
            if (e.Goals != null)
                for (int i = 0; i < e.Goals.Count; i++)
                {
                    var g = e.Goals[i];
                    if (g != null) goals.Add(new ErrandGoalData { Kind = g.Kind, Spot = g.Spot, ItemId = g.ItemId, Count = g.Count });
                }
            var suspects = e.Suspects?.Where(x => x != null)
                .Select(x => new ErrandSuspectData { Id = x.Id, Name = x.Name, Clues = x.Clues?.ToList() ?? new List<string>() }).ToList();
            return new ErrandData
            {
                TemplateId = e.TemplateId,
                MapId = e.MapId,
                Biome = e.Biome,
                SignerId = e.SignerId,
                SignerName = e.SignerName,
                Title = e.Title,
                Body = e.Body,
                Seed = e.Seed,
                Reward = e.Reward,
                Hours = e.Hours,
                Type = e.Type,
                Rank = e.Rank,
                Night = e.Night,
                Distance = e.Distance,
                ZoneId = e.Zone?.Id ?? 0,
                Enemies = enemies,
                Goals = goals,
                Suspects = suspects,
            };
        }

        static Errand Of(ErrandData ed, Dictionary<int, ErrandZone> zonesById)
        {
            if (ed == null) return null;
            var enemies = new List<ErrandEnemyGroup>(ed.Enemies?.Count ?? 0);
            if (ed.Enemies != null)
                for (int i = 0; i < ed.Enemies.Count; i++)
                {
                    var g = ed.Enemies[i];
                    if (g == null || !Enum.IsDefined(typeof(ErrandSpecies), g.Species) || !Enum.IsDefined(typeof(ErrandSpot), g.Spot))
                        continue;
                    enemies.Add(new ErrandEnemyGroup { Species = g.Species, Spot = g.Spot, Count = Math.Max(0, g.Count) });
                }
            var goals = new List<ErrandGoal>(ed.Goals?.Count ?? 0);
            if (ed.Goals != null)
                for (int i = 0; i < ed.Goals.Count; i++)
                {
                    var g = ed.Goals[i];
                    if (g == null || !Enum.IsDefined(typeof(ErrandGoalKind), g.Kind) || !Enum.IsDefined(typeof(ErrandSpot), g.Spot))
                        continue;
                    goals.Add(new ErrandGoal { Kind = g.Kind, Spot = g.Spot, ItemId = g.ItemId, Count = Math.Max(0, g.Count) });
                }
            ErrandZone zone = null;
            if (ed.ZoneId > 0 && zonesById != null)
                zonesById.TryGetValue(ed.ZoneId, out zone);
            return new Errand
            {
                TemplateId = ed.TemplateId,
                MapId = ed.MapId,
                Biome = ed.Biome,
                SignerId = ed.SignerId,
                SignerName = ed.SignerName,
                Title = ed.Title,
                Body = ed.Body,
                Seed = ed.Seed,
                Reward = Math.Max(0, ed.Reward),
                Hours = Math.Max(0, ed.Hours),
                Type = Enum.IsDefined(typeof(ErrandType), ed.Type) ? ed.Type : ErrandType.Gather,
                Rank = Enum.IsDefined(typeof(Rank), ed.Rank) ? ed.Rank : Rank.F,
                Night = ed.Night,
                Distance = Enum.IsDefined(typeof(ErrandDistance), ed.Distance) ? ed.Distance : ErrandDistance.Near,
                Zone = zone,
                Enemies = enemies,
                Goals = goals,
                Suspects = (ed.Suspects ?? new List<ErrandSuspectData>()).Where(x => x != null)
                    .Select(x => new ErrandSuspect { Id = x.Id, Name = x.Name, Clues = x.Clues?.ToList() ?? new List<string>() }).ToList(),
            };
        }

        static MissionData Of(Mission m) =>
            new MissionData
            {
                Name = m.Name, Rank = m.Rank, IsDungeon = m.IsDungeon, Reward = m.Reward, Difficulty = m.Difficulty,
                IsAscension = m.IsAscension, PostedDay = m.PostedDay, Night = m.Night, NightFoe = m.NightFoe, BloodMoon = m.BloodMoon,
                Gathers = m.Gathers, Personal = m.Personal, Stake = m.Stake, Errand = Of(m.Errand),
                MissionId = m.MissionId, Custom = m.Custom, MinPartyOverride = m.MinPartyOverride,
                DeliverToGuild = m.DeliverToGuild, LetterId = m.LetterId, Escrow = m.Escrow,
            };

        static Mission Of(MissionData m, Dictionary<int, ErrandZone> zonesById = null, bool hasCustomData = true) =>
            new Mission(m.Name ?? "?", m.Rank, m.IsDungeon, m.Reward, m.Difficulty == 0 ? 1 : m.Difficulty)
            {
                IsAscension = m.IsAscension, PostedDay = Math.Max(0, m.PostedDay), Night = m.Night,
                NightFoe = m.Night && Enum.IsDefined(typeof(NightFoe), m.NightFoe) ? m.NightFoe : NightFoe.Awake, BloodMoon = m.BloodMoon,
                Gathers = m.Gathers, Personal = m.Personal, Stake = Enum.IsDefined(typeof(RivalStake), m.Stake) ? m.Stake : RivalStake.None,
                Errand = Of(m.Errand, zonesById),
                MissionId = hasCustomData ? Math.Max(0, m.MissionId) : 0,
                Custom = hasCustomData && m.Custom,
                MinPartyOverride = hasCustomData ? Math.Max(0, m.MinPartyOverride) : 0,
                DeliverToGuild = hasCustomData && m.DeliverToGuild,
                LetterId = hasCustomData ? Math.Max(0, m.LetterId) : 0,
                Escrow = hasCustomData ? Math.Max(0, m.Escrow) : 0,
            };

        static LetterData Of(Letter l) =>
            new LetterData
            {
                Id = l.Id, Kind = l.Kind, State = l.State,
                FromName = l.FromName, FromTitle = l.FromTitle, ToName = l.ToName,
                Subject = l.Subject, Body = l.Body, ResourceId = l.ResourceId,
                Count = l.Count, Offer = l.Offer, ArrivalDay = l.ArrivalDay, DueDay = l.DueDay,
                MissionLink = l.MissionLink, AdventurerIndex = l.AdventurerIndex, AdventurerName = l.AdventurerName,
            };

        static Letter Of(LetterData d) =>
            new Letter
            {
                Id = d.Id, Kind = d.Kind, State = d.State,
                FromName = d.FromName, FromTitle = d.FromTitle, ToName = d.ToName,
                Subject = d.Subject, Body = d.Body, ResourceId = d.ResourceId,
                Count = Math.Max(0, d.Count), Offer = Math.Max(0, d.Offer),
                ArrivalDay = Math.Max(0, d.ArrivalDay), DueDay = Math.Max(0, d.DueDay),
                MissionLink = Math.Max(0, d.MissionLink), AdventurerIndex = d.AdventurerIndex, AdventurerName = d.AdventurerName,
            };

        static PendingLetterReplyData Of(PendingLetterReply p) =>
            new PendingLetterReplyData
            {
                DeliverDay = p.DeliverDay, FromName = p.FromName, FromTitle = p.FromTitle, ToName = p.ToName,
                Subject = p.Subject, Body = p.Body, AdventurerIndex = p.AdventurerIndex, AdventurerName = p.AdventurerName,
            };

        static PendingLetterReply Of(PendingLetterReplyData d) =>
            new PendingLetterReply
            {
                DeliverDay = Math.Max(0, d.DeliverDay), FromName = d.FromName, FromTitle = d.FromTitle, ToName = d.ToName,
                Subject = d.Subject, Body = d.Body, AdventurerIndex = d.AdventurerIndex, AdventurerName = d.AdventurerName,
            };
    }
}
