using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    public enum DayPhase { Morning, Day, Evening, Night }

    // What the receptionist does with a party request when the Boss is not at the counter.
    // Cautious: approves when her estimate is not high and nobody is below the dungeon's tier. Trusting: approves unless the
    // estimate is high and someone is below the tier. BossOnly: approves nothing. Whatever she does not approve she holds
    // for the Boss until the request times out, and then rejects it.
    public enum ReceptionPolicy { Cautious, Trusting, BossOnly }

    // Everything that happened when a new day dawned, for the presentation layer to tell.
    public class Dawn
    {
        public int Day;
        public bool NewSeason;
        public readonly List<Mission> Posted = new List<Mission>(); // the Crown's batch for the day, already on the board
        public int Expired, Reputation;  // contracts left unfinished past their last day, and the reputation they cost
        public readonly List<Home> Built = new List<Home>(); // houses whose paid stage or upgrade finished
        public readonly List<GuildSiteState> SitesBuilt = new List<GuildSiteState>(); // guild esplanade sites whose build finished
        public int MerchantUnits, MerchantPaid; // what the travelling merchant bought from the adventurers' own packs
        public int Crafted;  // units crafted by NPC shops at dawn
        public bool InvasionStarted, InvasionBreached; // a horde came to the gate; yesterday's went unanswered
        public int Recycled; // weapons melted by smiths at dawn
        public int Rent;     // shop rent collected at dawn
        public int BossSalary; // what the Crown paid the Boss
        public string OrderStarted, OrderFilled, OrderExpired; // resource ids for Crown order updates at dawn
        public readonly List<Adventurer> Left = new List<Adventurer>(); // adventurers who left the guild at dawn (happiness at 0)
        public readonly List<Adventurer> StayedLoyal = new List<Adventurer>(); // at 0 but Loyal: they stay and say so
    }

    // Why the receptionist turned a request down when there is no Boss to hold it for.
    public enum ReceptionReason { None, PartyTooSmall, BelowRank, TooDangerous }

    public readonly struct NoBossVerdict
    {
        public readonly bool Approve;
        public readonly ReceptionReason Reason;
        public readonly Adventurer Below; // BelowRank: the member under the dungeon's tier
        public NoBossVerdict(bool approve, ReceptionReason reason, Adventurer below) { Approve = approve; Reason = reason; Below = below; }
    }

    // The receptionist's reading of a closed party request: whether she approves it and why.
    public readonly struct Verdict
    {
        public readonly bool Approve, High;     // High: she estimates the difficulty as high
        public readonly Adventurer Below;       // a member below the dungeon's tier, if any
        public Verdict(bool approve, bool high, Adventurer below) { Approve = approve; High = high; Below = below; }
    }

    // The guild's day, the Crown's daily contracts and the receptionist.
    public partial class Guild
    {
        // ---- Days -------------------------------------------------------------------------------------------------------
        // One real minute is one in-game hour: a day lasts 24 real minutes. It starts at dawn, 06:00, with the Crown's batch.
        public const double DaySeconds = 24 * 60, HourSeconds = DaySeconds / 24;
        public const int DawnHour = 6;
        // Hour each phase starts: morning (the Crown's contracts arrive), day, evening (tavern time), night (the cores breathe
        // harder: the night contracts open). The guild works through all of them.
        public static readonly int[] PhaseHours = { 6, 9, 18, 21 };

        public int Day;         // 0: the first day has not dawned yet (a new guild, or a save from before days existed)
        public double DayTime;  // seconds into the current day

        public double DayFraction => DayTime / DaySeconds;
        public double GameDays => (Day > 0 ? Day : 1) + DayTime / DaySeconds;
        public double Hour => (DawnHour + DayTime / HourSeconds) % 24; // 0..24, on the clock
        public static double TimeAt(double hour) => ((hour - DawnHour) % 24 + 24) % 24 * HourSeconds; // DayTime of that hour

        public DayPhase Phase
        {
            get
            {
                double sinceDawn = DayTime / HourSeconds;
                for (int i = PhaseHours.Length - 1; i > 0; i--)
                    if (sinceDawn >= PhaseHours[i] - DawnHour) return (DayPhase)i;
                return DayPhase.Morning;
            }
        }

        public bool IsNight => Phase == DayPhase.Night;
        public Season Season => CalendarRules.SeasonOf(Day);
        public int DayOfMonth => CalendarRules.DayOfMonth(Day);
        public int Year => CalendarRules.Year(Day);
        public int Weekday => CalendarRules.Weekday(Day);
        public bool BloodMoonToday => CalendarRules.IsBloodMoon(Day, Seed);
        public bool IsBloodMoon => IsNight && BloodMoonToday;
        // Own stream per guild and day, so the weather never shifts the contracts or the NPCs rolls.
        Random WeatherRng() => new Random(SaveFormat.StableHash($"{Seed}/weather/{Day}"));
        public WeatherDay WeatherToday;
        public Weather Weather => WeatherRules.At(WeatherToday, DayTime / HourSeconds);
        public double CloudCover => WeatherRules.CoverAt(WeatherToday, DayTime / HourSeconds);
        public double RainStrength => WeatherRules.RainAt(WeatherToday, DayTime / HourSeconds);

        // Marks a dungeon as empowered by the Blood Moon once, raising its reward.
        public void EmpowerForBloodMoon(Mission m)
        {
            if (m == null || !m.IsDungeon || m.BloodMoon) return;
            m.BloodMoon = true;
            m.Reward = (int)Math.Round(m.Reward * CalendarRules.BloodMoonReward, MidpointRounding.AwayFromZero);
        }

        public readonly List<Mission> LastPosted = new List<Mission>(); // contracts posted by the latest Advance call (dawn and/or phase waves)

        // Moves the clock on; returns what happened if a day dawned (the first call on a guild without a day starts day 1 at
        // once). name gives a contract its display name: (tier, is a dungeon, is a night contract). keep: a contract a party is
        // forming for, which does not expire under it. gatherName gives gathering jobs their display name from resource id.
        // posted, if provided, receives every contract posted during this call (dawn and/or mid-day waves); LastPosted holds the same.
        public Dawn Advance(double seconds, Random rng, Func<Rank, bool, bool, string> name, Mission keep = null, Func<string, string> gatherName = null, List<Mission> posted = null)
        {
            LastPosted.Clear();
            SuppliesArrived.Clear();
            if (Day == 0) return StartDay(rng, name, keep, gatherName, posted);
            WeatherToday ??= WeatherRules.Roll(Season, WeatherRng());
            double dt = Math.Max(0, seconds);
            DayPhase prevPhase = Phase;
            AdvanceNeeds(dt);
            RestockByReceptionist(HoursOnDuty(dt / HourSeconds)); // before her shift can end: she worked those hours, also across a dawn
            DayTime += dt;
            if (DayTime < DaySeconds)
            {
                ExpireReceptionists();
                FinishBuilding(null);
                ReceiveSupplies();
                int nextPhase = (int)Phase;
                for (int w = (int)prevPhase + 1; w <= nextPhase; w++)
                    PostWave(w, rng, name, null, posted);
                return null;
            }
            DayTime = Math.Min(DayTime - DaySeconds, DaySeconds * 0.99); // a huge step still dawns only once
            return StartDay(rng, name, keep, gatherName, posted);
        }

        Dawn StartDay(Random rng, Func<Rank, bool, bool, string> name, Mission keep, Func<string, string> gatherName, List<Mission> posted)
        {
            var dawn = new Dawn { Day = ++Day, NewSeason = CalendarRules.DayOfMonth(Day) == 1 };
            ResourceIncomeToday = TownIncomeToday = ShopIncomeToday = PaidForResourcesToday = WeaponsToMerchantToday = WeaponMerchantPaidToday = ResourcesToMerchantToday = ResourceMerchantPaidToday = WeaponsSoldToday = WeaponSalesToday = SaleTaxToday = FairSoldToday = FairPaidToday = FairRentToday = 0;
            fairRentersToday.Clear();
            if (Day > 1)
            {
                UpdateHappiness(dawn); // reads the anger before it eases
                UpdateBossRelations();
            }
            ExpireReceptionists();
            FinishBuilding(dawn);
            ReceiveSupplies();
            PlaceStandingOrders();
            if (IsMerchantHereToday) MerchantBuysPacks(dawn);
            foreach (var a in Adventurers)
            {
                a.SuppliesToday = 0;
                a.Memories.Forget(Day);
            }
            UpdateGoals();
            MeltAtSmiths(dawn);
            CraftArmourAtShops(dawn, rng); // first: one piece a day, before the rest takes the materials
            CraftAtShops(dawn, rng);
            foreach (var h in Homes)
                if (h.IsShop && h.Owner != null)
                {
                    RefillSaleList(h);
                    AppraiseShopWeapons(h, rng);
                }
            CollectShopRent(dawn);
            if (Day > 1 && !AdventurerMode) BossCopper += dawn.BossSalary = BossSalary;
            if (rng != null) UpdateRival(name, keep);
            ExpireContracts(dawn, keep);
            ExpireLetters();
            DeliverPendingReplies();
            News.Dawn(Day, dawn.Expired, Commission);
            PostContracts(dawn, rng, name, gatherName, posted);
            RollDailyLetters(new Random(SaveFormat.StableHash($"{Seed}/letters/{Day}"))); // own stream: never shifts the shared daily rolls
            UpdateCrownOrder(dawn, new Random(SaveFormat.StableHash($"{Seed}/order/{Day}"))); // own stream, like the weather: never shifts the shared rolls
            dawn.InvasionBreached = OverflowActive; // nobody met the horde
            DungeonOverflowRules.AdvanceDawn(this);
            dawn.InvasionStarted = OverflowActive;
            SiegeEscalationRules.TickDaily(this, new Random(SaveFormat.StableHash($"{Seed}/siege/{Day}")));
            WorldEventRules.AdvanceDawn(this, new Random(SaveFormat.StableHash($"{Seed}/worldevent/{Day}")));
            WeatherToday = WeatherRules.Roll(Season, WeatherRng());
            return dawn;
        }

        // ---- The Crown's daily contracts ----------------------------------------------------------------------------------
        // shortcut: placeholder quantities. Each day the Crown posts DailyJobs jobs and DailyDungeons dungeons at rank F,
        // one more of each per rank of the guild, and one more dungeon per Mission Board (whose +20 % reward is unchanged),
        // split across ContractWaves waves (one per DayPhase: Morning at dawn, Day, Evening, Night; remainder in earlier waves).
        public const int DailyJobs = 15, DailyDungeons = 10, DailyGatherJobs = 3;
        public const int ContractWaves = 4;
        // Plus the night contracts: posted at dawn, taken only at night, better paid (how hard, Night.cs). Few dungeons, since
        // each has to be closed: NightDungeons, and one more from NightDungeonRank on.
        public const int NightJobs = 4, NightDungeons = 1;
        public const Rank NightDungeonRank = Rank.D;
        public const int ContractDays = 2;               // a contract stays the day it is posted and the next one
        public readonly GuildNews News = new GuildNews(); // hall talk (Rumours.cs); not saved
        public const int ExpiredContractReputation = -1; // per contract that expires unfinished
        // A dawn costs at most this much reputation for expiries, however many the Crown left (with ~40 a day a guild of a few
        // adventurers lost 26-39 a dawn; pasada 3, n.º 8). Provisional: question in borradores/pendientes_del_autor.md.
        public const int MaxExpiredReputationPerDawn = 2;
        // The Crown posts no new contract while this many are open on the board (it reached 65 in two idle days).
        public const int MaxBoardContracts = 44;
        public const int TornContractReputation = ExpiredContractReputation; // per contract torn off the board
        // The top rank of any contract of the Crown's or the rival's while the game is in alpha, whatever the guild's rank: what can
        // be played today (author, 2026-12-29). Raise it, and set the weights below, when the next rank opens.
        public const Rank MaxContractRank = Rank.E;
        // Absolute rank weights on the public board (F..S); rank S never appears on the public board (it goes to the Boss's office board, not built yet).
        // Up to MaxContractRank they are the odds: from rank E on, one contract in five is E (author, 2026-12-29).
        public const int ContractWeightF = 80;
        public const int ContractWeightE = 20;
        public const int ContractWeightD = 18;
        public const int ContractWeightC = 9;
        public const int ContractWeightB = 5;
        public const int ContractWeightA = 2;
        public const int ContractWeightS = 0;
        public static readonly int[] ContractRankWeights =
        {
            ContractWeightF, ContractWeightE, ContractWeightD, ContractWeightC, ContractWeightB, ContractWeightA, ContractWeightS,
        };

        // Pre-kingdom saves (KingdomId.None) keep the legacy daily merchant; playable kingdoms follow Kingdoms.IsMerchantDay
        // (Monday only, or Monday and Friday in Liga de Ondar).
        public bool IsMerchantHereToday => Kingdom == KingdomId.None || Kingdoms.IsMerchantDay(Kingdom, Weekday);

        public double RosterContractScale =>
            Adventurers.Count <= 0 || Adventurers.Count >= StartPopulation
                ? 1.0
                : 0.25 + 0.75 * (Adventurers.Count - 1) / (double)(StartPopulation - 1);

        int ScaleForRoster(int full, int min) =>
            Adventurers.Count <= 0 || Adventurers.Count >= StartPopulation
                ? full
                : Math.Max(min, (int)Math.Round(full * RosterContractScale, MidpointRounding.AwayFromZero));

        public int BoardCap =>
            Adventurers.Count <= 0 || Adventurers.Count >= StartPopulation
                ? MaxBoardContracts
                : Math.Min(MaxBoardContracts, Math.Max(8, Adventurers.Count * 3));

        public int DailyJobCount => Kingdoms.ApplyContractsPerWave(Kingdom, ScaleForRoster(DailyJobs + (int)Rank, 3));
        public int DailyDungeonCount => Kingdoms.ApplyContractsPerWave(Kingdom, ScaleForRoster(DailyDungeons + (int)Rank + BuiltCount(Building.MissionBoard), 2));
        public int DailyGatherCount => ScaleForRoster(DailyGatherJobs, 1);
        public int NightJobCount => ScaleForRoster(NightJobs, 0);
        public int NightDungeonCount => ScaleForRoster(NightDungeons + (Rank >= NightDungeonRank ? 1 : 0), 1);

        public static int WaveShare(int total, int wave) =>
            total <= 0 || wave < 0 || wave >= ContractWaves ? 0 : total / ContractWaves + (wave < total % ContractWaves ? 1 : 0);

        // Contracts from the Crown still open on the board (jobs posted on demand and ascensions are not contracts).
        public int OpenContracts
        {
            get
            {
                int open = 0;
                foreach (var m in Board) if (m.PostedDay > 0) open++;
                return open;
            }
        }

        // Night contracts still open on the board.
        public int OpenNightContracts => Board.Count(m => m.PostedDay > 0 && m.Night);

        // Whether it can be taken right now: not reserved, and a night contract only at night.
        public bool Available(Mission m) => m != null && !Reserved.Contains(m) && (!m.Night || IsNight);

        Rank RollContractRank(bool dungeon, Random rng)
        {
            int maxRank = Math.Min((int)(dungeon ? MaxDungeonRank : Rank), (int)MaxContractRank);
            int total = 0;
            int last = 0;
            for (int i = 0; i <= maxRank; i++)
            {
                if (ContractRankWeights[i] <= 0) continue;
                total += ContractRankWeights[i];
                last = i;
            }
            double roll = rng.NextDouble() * total; // always consume one roll so random streams stay deterministic
            if (total <= 0) return Rank.F;
            double acc = 0;
            for (int i = 0; i <= maxRank; i++)
            {
                int w = ContractRankWeights[i];
                if (w <= 0) continue;
                acc += w;
                if (roll < acc) return (Rank)i;
            }
            return (Rank)last;
        }

        void PostContract(bool dungeon, bool night, Random rng, Func<Rank, bool, bool, string> name, Dawn dawn, List<Mission> posted)
        {
            if (OpenContracts >= BoardCap) return;
            var tier = RollContractRank(dungeon, rng);
            var m = dungeon
                ? Dungeon(tier, Mission.MinDifficulty + (Mission.MaxDifficulty - Mission.MinDifficulty) * rng.NextDouble(), name(tier, true, night), night)
                : Job(tier, name(tier, false, night), night, rng);
            m.PostedDay = Day;
            Board.Add(m);
            LastPosted.Add(m);
            posted?.Add(m);
            dawn?.Posted.Add(m);
        }

        void PostWave(int wave, Random rng, Func<Rank, bool, bool, string> name, Dawn dawn, List<Mission> posted)
        {
            int jobs = WaveShare(DailyJobCount, wave);
            int dungeons = WaveShare(DailyDungeonCount, wave);
            for (int i = 0; i < jobs; i++) PostContract(false, false, rng, name, dawn, posted);
            for (int i = 0; i < dungeons; i++) PostContract(true, false, rng, name, dawn, posted);
        }

        void PostContracts(Dawn dawn, Random rng, Func<Rank, bool, bool, string> name, Func<string, string> gatherName, List<Mission> posted)
        {
            PostWave((int)DayPhase.Morning, rng, name, dawn, posted);
            for (int i = 0; i < NightJobCount; i++) PostContract(false, true, rng, name, dawn, posted);
            for (int i = 0; i < NightDungeonCount; i++) PostContract(true, true, rng, name, dawn, posted);
            for (int i = 0; i < DailyGatherCount && OpenContracts < BoardCap; i++)
            {
                string resourceId = i % 2 == 0 ? WoodId : StoneId;
                var m = Gathering(Rank.F, resourceId, gatherName?.Invoke(resourceId) ?? resourceId, rng);
                m.PostedDay = Day;
                Board.Add(m);
                LastPosted.Add(m);
                posted?.Add(m);
                dawn.Posted.Add(m);
            }
            int phase = (int)Phase;
            for (int w = (int)DayPhase.Morning + 1; w <= phase; w++)
                PostWave(w, rng, name, dawn, posted);
        }

        void ExpireContracts(Dawn dawn, Mission keep)
        {
            dawn.Expired = Board.RemoveAll(m => m != keep && m.PostedDay > 0 && m.PostedDay <= Day - ContractDays);
            dawn.Reputation = Math.Max(dawn.Expired * ExpiredContractReputation, -MaxExpiredReputationPerDawn);
            if (dawn.Reputation != 0) Earn(dawn.Reputation);
        }

        // Tears a Crown contract off the board (never ascensions, on-demand jobs, or reserved papers) at TornContractReputation cost.
        public bool TearContract(Mission m)
        {
            if (m == null || m.PostedDay <= 0 || m.IsAscension || Reserved.Contains(m) || !Board.Remove(m)) return false;
            if (TornContractReputation != 0) Earn(TornContractReputation);
            if (m.Stake == RivalStake.Race && Rival != null) SettleChallenge(false, m.Name, m.Rank, null); // tearing a challenge forfeits it
            return true;
        }

        // Prices, as they always were: a job pays 100 per tier step; the Crown's scout sets a dungeon's difficulty and its
        // price follows it. Built Mission Boards raise both (RewardMultiplier).
        // Design: F contract of 5p with 4p to the party and 1p to the guild (25 % margin). With the base Commission (20 %), the
        // average reward of 400 gives a 480 contract: the party earns the same and the guild 80c; with one Tavern (25 %) it matches.
        // A night contract pays NightPay more. Its Difficulty stays the scout's reading within the tier (what the receptionist
        // estimates); the night's own danger is known to all and applied on top (SuccessChance).
        public Mission Job(Rank tier, string name, bool night = false, Random rng = null)
        {
            var errand = RollBoardErrand(tier, night, rng);
            var foe = !night ? NightFoe.Awake : errand != null ? NightFoeOf(errand) : RollNightFoe(tier, name, 1);
            if (errand != null)
                return new Mission(errand.Title, tier, false, ErrandReward(errand, night, foe)) { Night = night, NightFoe = foe, Errand = errand };
            return new Mission(name, tier, false, Kingdoms.ApplyContractPay(Kingdom, (int)(100 * ((int)tier + 1) * RewardMultiplier * (night ? NightPay(foe) : 1)))) { Night = night, NightFoe = foe };
        }

        public Mission Gathering(Rank tier, string resourceId, string name, Random rng = null)
        {
            var errand = GenerateDailyGatherErrand(tier, resourceId, rng);
            if (errand != null)
                return new Mission(errand.Title, tier, false, ErrandReward(errand, false)) { Gathers = resourceId, Errand = errand };
            var m = Job(tier, name);
            m.Gathers = resourceId;
            return m;
        }

        // Who arrives through the circle respawns with the class's base weapon (common) and coins for the first day's food and
        // water; the guild pays nothing for either (author, 2026-11-21). The base clothes are the painted outfit every body has.
        public const int StarterCopper = 100; // 1 silver: two breads and a few waters at NeedsTuning prices
        public static void GiveStarterKit(Adventurer a, Random rng)
        {
            a.Equip(ClassGuide.StarterWeapons(a.Class, rng.Next()).Main);
            a.Copper += StarterCopper;
        }

        public Mission ForestTrip(string resourceId, string name) =>
            new Mission(name, Rank.F, false, 0) { Gathers = resourceId, Personal = true };

        public Mission Dungeon(Rank tier, double difficulty, string name, bool night = false)
        {
            double scaled = difficulty * DangerOf(tier);
            var foe = night ? RollNightFoe(tier, name, scaled) : NightFoe.Awake;
            int baseReward = (int)(400 * ((int)tier + 1) * scaled * RewardMultiplier * (night ? NightPay(foe) : 1));
            return new Mission(name, tier, true, Kingdoms.ApplyContractPay(Kingdom, baseReward), scaled) { Night = night, NightFoe = foe };
        }

        public Mission Ascension(Rank tier, string name)
        {
            int baseReward = (int)(400 * ((int)tier + 1) * AscensionDifficulty * RewardMultiplier);
            return new Mission(name, tier, true, Kingdoms.ApplyContractPay(Kingdom, baseReward), AscensionDifficulty) { IsAscension = true };
        }

        // ---- Sleep --------------------------------------------------------------------------------------------------------
        // The guild never closes: each of its own adventurers sleeps SleepHours at their own hour. From their name, one in
        // NightOwlShare is a night owl and sleeps by day; the rest go to bed over the evening and the night. Longer if their traits make them rest more, shorter in a better home. The presentation keeps at
        // least MinAwake adventurers up (anyone whose bedtime comes while fewer would stay up waits and sleeps less).
        // A viewer's adventurer never goes home on its own: it waits in the hall for its viewer, and its rest is not shown.
        public const double SleepHours = 7;
        public const int MinAwake = 3;

        public const int NightOwlShare = 3;
        public const int OwlBedFrom = 7, OwlBedHours = 7;  // bedtimes from 7:00 to 13:00
        public const int BedFrom = 19, BedHours = 8;       // and from 19:00 to 2:00

        public static bool IsNightOwl(Adventurer a) => BedRoll(a) % NightOwlShare == 0;
        static int BedRoll(Adventurer a) => SaveFormat.StableHash(a.ViewerId ?? a.Name) & int.MaxValue;
        public static int BedHour(Adventurer a)
        {
            int spread = BedRoll(a) / NightOwlShare;
            return IsNightOwl(a) ? OwlBedFrom + spread % OwlBedHours : (BedFrom + spread % BedHours) % 24;
        }
        public double SleepLength(Adventurer a) => SleepHours * Math.Clamp(RestFactor(a), 0.75, 1.5) * HomeRestFactor(a);
        public bool SleepTime(Adventurer a) => a.ViewerId == null && (Hour - BedHour(a) + 24) % 24 < SleepLength(a);

        // ---- The receptionist ---------------------------------------------------------------------------------------------
        public ReceptionPolicy Policy;

        // estimate: what she estimated for the dungeon (0 low, 1 average, 2 high), with the guild's precision (EstimateDifficulty).
        public Verdict Review(IReadOnlyList<Adventurer> party, Mission m, int estimate) => Decide(Policy, party, m, estimate);

        // ---- Adventurer mode: no Boss in the guild ---------------------------------------------------------------------
        // The player is an ordinary adventurer (a viewer-like one, tagged with PlayerViewerId); nobody is at the counter, so the
        // receptionist does all the Boss would do: approve, or turn the request down and say why ("go with someone else").
        public const string PlayerViewerId = "jugador";
        public static bool IsPlayerViewerId(string userId) => string.Equals(userId, PlayerViewerId, StringComparison.OrdinalIgnoreCase);
        public static bool IsChatViewer(Adventurer a) => a != null && a.ViewerId != null && !IsPlayerViewerId(a.ViewerId);
        public Adventurer PlayerAdventurer
        {
            get
            {
                foreach (var a in Adventurers)
                    if (a.ViewerId == PlayerViewerId) return a;
                return null;
            }
        }
        public bool AdventurerMode => PlayerAdventurer != null;

        // Her answer when nobody can hold the request for a Boss. "Only the Boss" has no Boss to defer to, so it reads as Cautious.
        // requiredParty: the smallest group she accepts for this request (a dungeon with the player needs a full outing party).
        public NoBossVerdict ReviewWithoutBoss(IReadOnlyList<Adventurer> party, Mission m, int estimate, int requiredParty = 1)
        {
            if (party.Count < Math.Max(m.MinParty, requiredParty)) return new NoBossVerdict(false, ReceptionReason.PartyTooSmall, null);
            var policy = Policy == ReceptionPolicy.BossOnly ? ReceptionPolicy.Cautious : Policy;
            var v = Decide(policy, party, m, estimate);
            if (v.Approve) return new NoBossVerdict(true, ReceptionReason.None, null);
            return new NoBossVerdict(false, v.Below != null ? ReceptionReason.BelowRank : ReceptionReason.TooDangerous, v.Below);
        }

        // No group with this adventurer in it would be let out on that contract, whatever the rest of the group is like.
        public bool ReceptionAlwaysRefuses(Adventurer a, Mission m) => a.Rank < m.Rank && Policy != ReceptionPolicy.Trusting;

        // The automatic receptionist: with no Boss to hire anyone, a free one of the lowest tier stands at a window whenever none does.
        public bool EnsureAutoReceptionist(Random rng)
        {
            if (!AdventurerMode || receptionists.Count > 0) return false;
            receptionists.Add(new ReceptionistShift(MinReceptionistTier, rng.Next(), ElapsedHours + ReceptionistShiftHours));
            return true;
        }

        static Verdict Decide(ReceptionPolicy policy, IReadOnlyList<Adventurer> party, Mission m, int estimate)
        {
            bool high = estimate >= 2;
            Adventurer below = null;
            foreach (var a in party)
                if (a.Rank < m.Rank) { below = a; break; }
            bool approve = policy switch
            {
                ReceptionPolicy.Cautious => !high && below == null,
                ReceptionPolicy.Trusting => !high || below == null,
                _ => false,
            };
            return new Verdict(approve, high, below);
        }
    }
}
