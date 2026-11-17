using System;
using System.Collections.Generic;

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
        public readonly List<Mission> Posted = new List<Mission>(); // the Crown's batch for the day, already on the board
        public int Expired, Reputation;  // contracts left unfinished past their last day, and the reputation they cost
        public int Wage;                 // paid to the receptionist for the day that ended (0: none)
        public bool ReceptionistQuit;    // the till could not pay her and she left
        public readonly List<Home> Built = new List<Home>(); // houses whose paid stage was finished overnight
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
        // shortcut: placeholder length (real-time seconds of play per guild day) until the pacing is designed.
        public const double DaySeconds = 600;
        // Share of the day where each phase starts: morning (the Crown's contracts arrive), day, evening (tavern time),
        // night (the guild's own adventurers rest and do not leave).
        public static readonly double[] PhaseStarts = { 0, 0.15, 0.6, 0.8 };

        public int Day;         // 0: the first day has not dawned yet (a new guild, or a save from before days existed)
        public double DayTime;  // seconds into the current day

        public double DayFraction => DayTime / DaySeconds;

        public DayPhase Phase
        {
            get
            {
                double f = DayFraction;
                for (int i = PhaseStarts.Length - 1; i > 0; i--)
                    if (f >= PhaseStarts[i]) return (DayPhase)i;
                return DayPhase.Morning;
            }
        }

        // Seconds until the next phase begins (the next dawn, at night).
        public double PhaseSecondsLeft
        {
            get
            {
                int next = (int)Phase + 1;
                return (next < PhaseStarts.Length ? PhaseStarts[next] : 1) * DaySeconds - DayTime;
            }
        }

        // Moves the clock on; returns what happened if a day dawned (the first call on a guild without a day starts day 1 at
        // once). name gives a contract its display name: (tier, is a dungeon). keep: a contract a party is forming for, which
        // does not expire under it.
        public Dawn Advance(double seconds, Random rng, Func<Rank, bool, string> name, Mission keep = null)
        {
            if (Day == 0) return StartDay(rng, name, keep);
            DayTime += Math.Max(0, seconds);
            if (DayTime < DaySeconds) return null;
            DayTime = Math.Min(DayTime - DaySeconds, DaySeconds * 0.99); // a huge step still dawns only once
            return StartDay(rng, name, keep);
        }

        Dawn StartDay(Random rng, Func<Rank, bool, string> name, Mission keep)
        {
            var dawn = new Dawn { Day = ++Day };
            ResourceIncomeToday = TownIncomeToday = 0;
            if (Day > 1) PayReceptionist(dawn);
            FinishBuilding(dawn);
            ExpireContracts(dawn, keep);
            PostContracts(dawn, rng, name);
            return dawn;
        }

        // ---- The Crown's daily contracts ----------------------------------------------------------------------------------
        // shortcut: placeholder quantities. Each morning the Crown posts DailyJobs jobs and DailyDungeons dungeons at rank F,
        // one more of each per rank of the guild, and one more dungeon per Mission Board (whose +20 % reward is unchanged).
        public const int DailyJobs = 4, DailyDungeons = 3;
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

        void PostContracts(Dawn dawn, Random rng, Func<Rank, bool, string> name)
        {
            for (int i = 0; i < DailyJobCount + DailyDungeonCount; i++)
            {
                bool dungeon = i >= DailyJobCount;
                double roll = rng.NextDouble();
                var tier = (Rank)Math.Max(0, (int)Rank - (roll < TierAtRank ? 0 : roll < TierAtRank + TierOneBelow ? 1 : 2));
                var m = dungeon ? Dungeon(tier, Mission.MinDifficulty + (Mission.MaxDifficulty - Mission.MinDifficulty) * rng.NextDouble(), name(tier, true))
                    : Job(tier, name(tier, false));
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
        public Mission Job(Rank tier, string name) => new Mission(name, tier, false, (int)(100 * ((int)tier + 1) * RewardMultiplier));

        public Mission Dungeon(Rank tier, double difficulty, string name) =>
            new Mission(name, tier, true, (int)(400 * ((int)tier + 1) * difficulty * RewardMultiplier), difficulty);

        // ---- The receptionist ---------------------------------------------------------------------------------------------
        public const int ReceptionistWage = 80; // shortcut: placeholder daily wage (the draft's 80c), paid at each dawn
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
