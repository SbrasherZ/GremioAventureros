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
        public int Wage;                 // paid to the receptionist for the day that ended (0: none)
        public bool ReceptionistQuit;    // the till could not pay her and she left
        public int ShopkeeperWage;       // paid to the shopkeeper for the day that ended (0: none)
        public bool ShopkeeperQuit;      // the till could not pay him and he left
        public readonly List<Home> Built = new List<Home>(); // houses whose paid stage or upgrade finished
        public int MerchantUnits, MerchantPaid; // what the travelling merchant bought from the adventurers' own packs
        public int Crafted;  // units crafted by NPC shops at dawn
        public int Recycled; // weapons melted by smiths at dawn
        public int Rent;     // shop rent collected at dawn
        public string OrderStarted, OrderFilled, OrderExpired; // resource ids for Crown order updates at dawn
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
            m.Reward = (int)Math.Round(m.Reward * CalendarRules.BloodMoonReward);
        }

        // Moves the clock on; returns what happened if a day dawned (the first call on a guild without a day starts day 1 at
        // once). name gives a contract its display name: (tier, is a dungeon, is a night contract). keep: a contract a party is
        // forming for, which does not expire under it. gatherName gives gathering jobs their display name from resource id.
        public Dawn Advance(double seconds, Random rng, Func<Rank, bool, bool, string> name, Mission keep = null, Func<string, string> gatherName = null)
        {
            if (Day == 0) return StartDay(rng, name, keep, gatherName);
            WeatherToday ??= WeatherRules.Roll(Season, WeatherRng());
            double dt = Math.Max(0, seconds);
            AdvanceNeeds(dt);
            DayTime += dt;
            if (DayTime < DaySeconds)
            {
                FinishBuilding(null);
                return null;
            }
            DayTime = Math.Min(DayTime - DaySeconds, DaySeconds * 0.99); // a huge step still dawns only once
            return StartDay(rng, name, keep, gatherName);
        }

        Dawn StartDay(Random rng, Func<Rank, bool, bool, string> name, Mission keep, Func<string, string> gatherName)
        {
            var dawn = new Dawn { Day = ++Day, NewSeason = CalendarRules.DayOfMonth(Day) == 1 };
            ResourceIncomeToday = TownIncomeToday = ShopIncomeToday = PaidForResourcesToday = WeaponsToMerchantToday = WeaponMerchantPaidToday = ResourcesToMerchantToday = ResourceMerchantPaidToday = WeaponsSoldToday = WeaponSalesToday = SaleTaxToday = 0;
            if (Day > 1)
            {
                PayReceptionist(dawn);
                PayShopkeeper(dawn);
            }
            FinishBuilding(dawn);
            MerchantBuysPacks(dawn);
            foreach (var a in Adventurers)
            {
                a.SuppliesToday = 0;
                a.Memories.Forget(Day);
            }
            RestockShop();
            MeltAtSmiths(dawn);
            CraftAtShops(dawn, rng);
            foreach (var h in Homes) if (h.IsShop) RefillSaleList(h);
            CollectShopRent(dawn);
            ExpireContracts(dawn, keep);
            PostContracts(dawn, rng, name, gatherName);
            UpdateCrownOrder(dawn, new Random(SaveFormat.StableHash($"{Seed}/order/{Day}"))); // own stream, like the weather: never shifts the shared rolls
            WeatherToday = WeatherRules.Roll(Season, WeatherRng());
            return dawn;
        }

        // ---- The Crown's daily contracts ----------------------------------------------------------------------------------
        // shortcut: placeholder quantities. Each morning the Crown posts DailyJobs jobs and DailyDungeons dungeons at rank F,
        // one more of each per rank of the guild, and one more dungeon per Mission Board (whose +20 % reward is unchanged).
        // Scaled with the 24-minute day (it was 4 and 3 for a 10-minute day) so contracts come at about the same pace per minute.
        public const int DailyJobs = 10, DailyDungeons = 7, DailyGatherJobs = 3;
        // Plus the night contracts: taken only at night, NightDifficulty harder (a dungeon) or NightJobPenalty less likely (a job),
        // and NightReward better paid.
        public const int NightJobs = 1, NightDungeons = 2;
        public const double NightDifficulty = 1.25, NightJobPenalty = 0.1, NightReward = 1.5;
        public const int ContractDays = 2;               // a contract stays the day it is posted and the next one
        public const int ExpiredContractReputation = -1; // per contract that expires unfinished
        // Tier of each contract: the guild's rank, one below or two below (never under F), with these chances.
        public const double TierAtRank = 0.5, TierOneBelow = 0.35;

        public int DailyJobCount => DailyJobs + (int)Rank;
        public int DailyDungeonCount => DailyDungeons + (int)Rank + BuiltCount(Building.MissionBoard);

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

        // Whether it can be taken right now: a night contract only at night.
        public bool Available(Mission m) => !m.Night || IsNight;

        void PostContracts(Dawn dawn, Random rng, Func<Rank, bool, bool, string> name, Func<string, string> gatherName)
        {
            int day = DailyJobCount + DailyDungeonCount;
            for (int i = 0; i < day + NightJobs + NightDungeons; i++)
            {
                bool night = i >= day, dungeon = night ? i >= day + NightJobs : i >= DailyJobCount;
                double roll = rng.NextDouble();
                var tier = (Rank)Math.Max(0, (int)Rank - (roll < TierAtRank ? 0 : roll < TierAtRank + TierOneBelow ? 1 : 2));
                var m = dungeon ? Dungeon(tier, Mission.MinDifficulty + (Mission.MaxDifficulty - Mission.MinDifficulty) * rng.NextDouble(), name(tier, true, night), night)
                    : Job(tier, name(tier, false, night), night);
                m.PostedDay = Day;
                Board.Add(m);
                dawn.Posted.Add(m);
            }
            for (int i = 0; i < DailyGatherJobs; i++)
            {
                string resourceId = i % 2 == 0 ? WoodId : StoneId;
                var m = Gathering(Rank.F, resourceId, gatherName?.Invoke(resourceId) ?? resourceId);
                m.PostedDay = Day;
                Board.Add(m);
                dawn.Posted.Add(m);
            }
        }

        void ExpireContracts(Dawn dawn, Mission keep)
        {
            dawn.Expired = Board.RemoveAll(m => m != keep && m.PostedDay > 0 && m.PostedDay <= Day - ContractDays);
            dawn.Reputation = dawn.Expired * ExpiredContractReputation;
            if (dawn.Reputation != 0) Earn(dawn.Reputation);
        }

        // Prices, as they always were: a job pays 100 per tier step; the Crown's scout sets a dungeon's difficulty and its
        // price follows it. Built Mission Boards raise both (RewardMultiplier).
        // Design: F contract of 5p with 4p to the party and 1p to the guild (25 % margin). With the base Commission (20 %), the
        // average reward of 400 gives a 480 contract: the party earns the same and the guild 80c; with one Tavern (25 %) it matches.
        // A night contract pays NightReward more. Its Difficulty stays the scout's reading within the tier (what the receptionist
        // estimates); the night's own danger is known to all and applied on top (SuccessChance).
        public Mission Job(Rank tier, string name, bool night = false) =>
            new Mission(name, tier, false, (int)(100 * ((int)tier + 1) * RewardMultiplier * (night ? NightReward : 1))) { Night = night };

        public Mission Gathering(Rank tier, string resourceId, string name)
        {
            var m = Job(tier, name);
            m.Gathers = resourceId;
            return m;
        }

        // Who arrives through the circle respawns with the class's base weapon (common) and coins for the first day's food and
        // water; the guild pays nothing for either (author, 2026-11-21). The base clothes are the painted outfit every body has.
        public const int StarterCopper = 100; // 1 silver: two breads and a few waters at NeedsTuning prices
        public static void GiveStarterKit(Adventurer a, Random rng)
        {
            a.Equip(WeaponGenerator.Generate(ClassWeapons.Of(a.Class)[0], rng.Next(), forcedRarity: Rarity.Common));
            a.Copper += StarterCopper;
        }

        public Mission ForestTrip(string resourceId, string name) =>
            new Mission(name, Rank.F, false, 0) { Gathers = resourceId, Personal = true };

        public Mission Dungeon(Rank tier, double difficulty, string name, bool night = false)
        {
            double scaled = difficulty * DangerOf(tier);
            return new Mission(name, tier, true, (int)(400 * ((int)tier + 1) * scaled * RewardMultiplier * (night ? NightReward : 1)), scaled) { Night = night };
        }

        // ---- Sleep --------------------------------------------------------------------------------------------------------
        // The guild never closes: each of its own adventurers sleeps SleepHours at their own hour (from their name: some sleep at
        // night, some by day), longer if their traits make them rest more, shorter in a better home. The presentation keeps at
        // least MinAwake adventurers up (anyone whose bedtime comes while fewer would stay up waits and sleeps less).
        // A viewer's adventurer never goes home on its own: it waits in the hall for its viewer, and its rest is not shown.
        public const double SleepHours = 7;
        public const int MinAwake = 3;

        public static int BedHour(Adventurer a) => SaveFormat.StableHash(a.ViewerId ?? a.Name) % 24;
        public double SleepLength(Adventurer a) => SleepHours * Math.Clamp(RestFactor(a), 0.75, 1.5) * HomeRestFactor(a);
        public bool SleepTime(Adventurer a) => a.ViewerId == null && (Hour - BedHour(a) + 24) % 24 < SleepLength(a);

        // ---- The receptionist ---------------------------------------------------------------------------------------------
        // shortcut: placeholder daily wage (the draft's 80c), paid at each dawn. Kept per in-game day when the day grew to 24 minutes.
        public const int ReceptionistWage = 80;
        public bool ReceptionistDismissed;      // saved this way round so older saves load with her at the counter
        public ReceptionPolicy Policy;

        public bool ReceptionistHired => !ReceptionistDismissed;

        // Paid at dawn for the day that ended. The till never goes into the red: if it cannot pay, she leaves.
        void PayReceptionist(Dawn dawn)
        {
            if (ReceptionistDismissed) return;
            if (Copper >= ReceptionistWage)
            {
                Copper -= ReceptionistWage;
                dawn.Wage = ReceptionistWage;
            }
            else
            {
                ReceptionistDismissed = true;
                dawn.ReceptionistQuit = true;
            }
        }

        // ---- The shopkeeper -----------------------------------------------------------------------------------------------
        // shortcut: placeholder daily wage, paid at each dawn.
        public const int ShopkeeperWage = 50;
        public bool ShopkeeperHired;

        public bool HireShopkeeper()
        {
            if (BuiltCount(Building.ShopCounter) <= 0) return false;
            ShopkeeperHired = true;
            return true;
        }

        public void DismissShopkeeper() => ShopkeeperHired = false;

        // Paid at dawn for the day that ended. The till never goes into the red: if it cannot pay, he leaves.
        void PayShopkeeper(Dawn dawn)
        {
            if (!ShopkeeperHired) return;
            if (Copper >= ShopkeeperWage)
            {
                Copper -= ShopkeeperWage;
                dawn.ShopkeeperWage = ShopkeeperWage;
            }
            else
            {
                ShopkeeperHired = false;
                dawn.ShopkeeperQuit = true;
            }
        }

        // estimate: what she estimated for the dungeon (0 low, 1 average, 2 high), with the guild's precision (EstimateDifficulty).
        public Verdict Review(IReadOnlyList<Adventurer> party, Mission m, int estimate)
        {
            bool high = estimate >= 2;
            Adventurer below = null;
            foreach (var a in party)
                if (a.Rank < m.Rank) { below = a; break; }
            bool approve = Policy switch
            {
                ReceptionPolicy.Cautious => !high && below == null,
                ReceptionPolicy.Trusting => !high || below == null,
                _ => false,
            };
            return new Verdict(approve, high, below);
        }
    }
}
