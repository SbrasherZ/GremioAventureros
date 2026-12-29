using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // How the rival Boss talks; the Game layer picks the messenger's and the challenge's words from it.
    public enum RivalTemper { Proud, Honourable, Sly, Boisterous }

    // What a board contract means in the race with the rival guild.
    public enum RivalStake { None, CrownSpecial, Race }

    public enum RivalDeedKind { Dungeon, CrownContract, ChallengeWon, Setback }

    public enum RivalNewsKind { CrownSpecialOffered, CrownSpecialTaken, DuelChallenge, RaceChallenge, ChallengeWon, ChallengeLost, RivalRose }

    public class RivalDeed { public int Day; public RivalDeedKind Kind; public Rank Rank; public string Name; }

    // Something the rival did or the king's messenger brings; the Game layer tells it in Spanish.
    public class RivalNews
    {
        public RivalNewsKind Kind;
        public string Mission; // the contract or dungeon it is about; null for a duel or a rank
        public Rank Rank;
        public bool Duel;      // ChallengeWon / ChallengeLost: it was the duel
        public string Champion, TheirChampion; // the duel's fighters
    }

    // The other guild of the kingdom, never seen whole: known by what it does. Saved as is (public fields only).
    public sealed class RivalGuild
    {
        public string Name, BossName;
        public Gender BossGender;
        public RivalTemper Temper;
        public Crest Crest;
        public int Reputation;
        public Rank Rank;
        public List<RivalDeed> Deeds = new List<RivalDeed>();
        public int NextChallengeDay; // no challenge before this day
        public int DuelDay;          // a duel pending on that day's dawn; 0: none
        public string TheirChampion; // the rival's fighter in the pending duel

        // Same rule as our charter: a threshold reached raises the rank, which is never taken away.
        public bool Earn(int reputation)
        {
            Reputation = Math.Max(0, Reputation + reputation);
            bool promoted = false;
            while (Rank < Rank.S && Reputation >= Guild.RankThresholds[(int)Rank + 1]) { Rank++; promoted = true; }
            return promoted;
        }

        public void Record(int day, RivalDeedKind kind, Rank rank, string name)
        {
            Deeds.Add(new RivalDeed { Day = day, Kind = kind, Rank = rank, Name = name });
            if (Deeds.Count > Guild.RivalMaxDeeds) Deeds.RemoveAt(0);
        }

        public RivalGuild Normalize()
        {
            Deeds ??= new List<RivalDeed>();
            Deeds.RemoveAll(d => d == null);
            Crest = Crest?.Normalize();
            if (!Enum.IsDefined(typeof(Rank), Rank)) Rank = Rank.F;
            Reputation = Math.Max(0, Reputation);
            Earn(0);
            return this;
        }

        // "Los Halcones de Ceniza": a plural animal and what it is of. The noun's gender picks the article.
        const int CrestRerolls = 20;

        static readonly string[] Animals =
        {
            "m:Halcones", "m:Lobos", "m:Cuervos", "f:Víboras", "m:Osos", "f:Águilas", "m:Zorros", "f:Panteras", "m:Grifos", "f:Hienas",
            "m:Jabalíes", "f:Arpías",
        };
        static readonly string[] Ofs =
        {
            "de Ceniza", "del Alba", "de Hierro", "de la Niebla", "del Ocaso", "de Plata", "de la Brasa", "del Norte", "de Obsidiana",
            "de la Tormenta", "de Escarcha", "del Páramo",
        };

        public static RivalGuild Create(int seed, int reputation, Crest ours)
        {
            var rng = new Random(SaveFormat.StableHash($"{seed}/rival"));
            string animal = Animals[rng.Next(Animals.Length)];
            var gender = rng.Next(2) == 0 ? Gender.Male : Gender.Female;
            var r = new RivalGuild
            {
                Name = (animal[0] == 'f' ? "Las " : "Los ") + animal.Substring(2) + " " + Ofs[rng.Next(Ofs.Length)],
                BossGender = gender,
                BossName = NameGen.Make(rng, gender) + " " + NameGen.Surname(rng),
                Temper = (RivalTemper)rng.Next(Enum.GetValues(typeof(RivalTemper)).Length),
                Crest = Crest.Random(rng),
            };
            for (int i = 0; i < CrestRerolls && ours != null && (r.Crest.Figure == ours.Figure || r.Crest.FieldColor == ours.FieldColor); i++)
                r.Crest = Crest.Random(rng); // never mistaken for our arms
            r.Earn(Math.Max(Guild.RivalStartReputation, reputation));
            return r;
        }
    }

    // The rival guild's day, the Crown's special contracts and the rival Boss's challenges (single player).
    public partial class Guild
    {
        public const int RivalStartReputation = 20;     // a new rival is a little ahead of a new guild; an older save's starts level with ours
        public const int RivalDailyMin = 1, RivalDailyMax = 4; // routine reputation a day, times (rank + 1): F reaches E in about two weeks
        public const double RivalDeedChance = 0.25;     // a day with a dungeon of its rank cleared (DungeonReputation × (rank + 1), as ours)
        public const double RivalSetbackChance = 0.05;  // a day with a defeat (DefeatReputation × (rank + 1))
        public const int RivalMaxDeeds = 10;
        public const int RivalQuietDays = 7;             // a new guild's first week: no special contracts nor challenges yet
        public const double SpecialContractChance = 0.10;  // a day with a special Crown contract for whoever takes it first
        public const int SpecialContractDays = 1;          // still on the board this many dawns after it was posted: the rival takes it
        public const double SpecialContractReward = 2.0;   // pay over a dungeon of the same tier
        public const int SpecialContractReputation = 10;   // extra on success, for us or for the rival
        public const double RivalChallengeChance = 0.12;   // a day with a challenge, once the gap since the last one is over
        public const int RivalChallengeGapDays = 5;
        public const double RivalDuelShare = 0.5;          // of the challenges, duels (only with a training ground finished)
        public const int RivalDuelDays = 1;                // the duel is fought this many dawns after it is sent
        public const int RivalChallengeWinReputation = 15; // the winner's gain and the loser rival's loss
        public const int RivalChallengeLossReputation = -5; // ours when we lose a challenge
        public const double RivalDuelOdds = 0.5, RivalDuelLevelStep = 0.05, RivalDuelMinOdds = 0.15, RivalDuelMaxOdds = 0.85;

        public RivalGuild Rival; // null until the first dawn (a new guild, or a save from before the rival)
        public readonly List<RivalNews> RivalInbox = new List<RivalNews>(); // not saved: the Game layer drains it

        public Func<Adventurer, Mission> OutOn; // the contract an adventurer is out on, or null: set by the hall, which holds the groups on the road (Away is only filled to be saved)

        // Still a race while a party forms for it or runs it.
        public Mission ActiveRace => Board.Find(m => m.Stake == RivalStake.Race) ?? Reserved.Find(m => m?.Stake == RivalStake.Race)
            ?? Away.Find(p => p.Mission?.Stake == RivalStake.Race)?.Mission
            ?? (OutOn == null ? null : Adventurers.Select(a => OutOn(a)).FirstOrDefault(m => m?.Stake == RivalStake.Race));

        // At dawn, before the old contracts expire. Its own random stream, like the weather: it never shifts the shared rolls.
        void UpdateRival(Func<Rank, bool, bool, string> name, Mission keep)
        {
            Rival ??= RivalGuild.Create(Seed, Reputation, Crest);
            if (AdventurerMode) return;
            var rng = new Random(SaveFormat.StableHash($"{Seed}/rival/{Day}"));
            var rival = Rival;

            foreach (var m in Board.Where(m => m != keep && m.Stake != RivalStake.None && m.PostedDay > 0).ToList())
            {
                if (m.Stake == RivalStake.CrownSpecial && m.PostedDay <= Day - SpecialContractDays)
                {
                    Board.Remove(m);
                    RivalGains(SpecialContractReputation + DungeonReward(m.Rank), RivalDeedKind.CrownContract, m.Rank, m.Name);
                    RivalInbox.Add(new RivalNews { Kind = RivalNewsKind.CrownSpecialTaken, Mission = m.Name, Rank = m.Rank });
                }
                else if (m.Stake == RivalStake.Race && m.PostedDay <= Day - ContractDays)
                {
                    Board.Remove(m);
                    SettleChallenge(false, m.Name, m.Rank, null);
                }
            }

            if (rival.DuelDay > 0 && Day >= rival.DuelDay)
            {
                var champion = FinishedSiteCount(GuildSiteKind.TrainingGround) > 0 ? Champion() : null; // with the field demolished since, nobody goes out to it
                double odds = champion == null ? 0 : DuelOdds(champion.Level, ChampionLevel(rival.Rank));
                SettleChallenge(rng.NextDouble() < odds, null, rival.Rank, champion, rival.TheirChampion);
                rival.DuelDay = 0;
                rival.TheirChampion = null;
            }

            int routine = rng.Next(RivalDailyMin, RivalDailyMax + 1) * ((int)rival.Rank + 1);
            double roll = rng.NextDouble();
            if (roll < RivalSetbackChance)
                RivalGains(routine + DefeatReputation * ((int)rival.Rank + 1), RivalDeedKind.Setback, rival.Rank, PlaceName(rival.Rank, rng, name));
            else if (roll < RivalSetbackChance + RivalDeedChance)
                RivalGains(routine + DungeonReward(rival.Rank), RivalDeedKind.Dungeon, rival.Rank, PlaceName(rival.Rank, rng, name));
            else RivalGains(routine, null, rival.Rank, null);

            if (Day <= RivalQuietDays) return;
            if (!Board.Exists(m => m.Stake == RivalStake.CrownSpecial) && rng.NextDouble() < SpecialContractChance)
            {
                var m = PostStake(RivalStake.CrownSpecial, rng, name);
                m.Reward = (int)Math.Round(m.Reward * SpecialContractReward, MidpointRounding.AwayFromZero);
                RivalInbox.Add(new RivalNews { Kind = RivalNewsKind.CrownSpecialOffered, Mission = m.Name, Rank = m.Rank });
            }

            if (Day >= rival.NextChallengeDay && rival.DuelDay == 0 && ActiveRace == null && rng.NextDouble() < RivalChallengeChance)
            {
                rival.NextChallengeDay = Day + RivalChallengeGapDays;
                if (FinishedSiteCount(GuildSiteKind.TrainingGround) > 0 && Champion() != null && rng.NextDouble() < RivalDuelShare)
                {
                    rival.DuelDay = Day + RivalDuelDays;
                    rival.TheirChampion = NameGen.Make(rng);
                    RivalInbox.Add(new RivalNews { Kind = RivalNewsKind.DuelChallenge, Rank = rival.Rank, Duel = true, TheirChampion = rival.TheirChampion });
                }
                else
                {
                    var m = PostStake(RivalStake.Race, rng, name);
                    RivalInbox.Add(new RivalNews { Kind = RivalNewsKind.RaceChallenge, Mission = m.Name, Rank = m.Rank });
                }
            }
        }

        // A dungeon the writers named for that tier ("La Cripta de los Faroles"), else the board's plain name.
        string PlaceName(Rank tier, Random rng, Func<Rank, bool, bool, string> name)
        {
            var places = Story?.PlacesFor(new Mission("", tier, true, 0));
            if (places == null || places.Count == 0) return name(tier, true, false);
            string place = places[rng.Next(places.Count)].Name;
            if (string.IsNullOrEmpty(place)) return name(tier, true, false);
            return char.ToUpperInvariant(place[0]) + place.Substring(1);
        }

        static int DungeonReward(Rank rank) => ReputationPerTier * ((int)rank + 1) * DungeonReputation;

        // deed null: routine work, not written down.
        void RivalGains(int reputation, RivalDeedKind? deed, Rank rank, string mission)
        {
            if (deed is RivalDeedKind kind) Rival.Record(Day, kind, rank, mission);
            if (Rival.Earn(reputation)) RivalInbox.Add(new RivalNews { Kind = RivalNewsKind.RivalRose, Rank = Rival.Rank });
        }

        Mission PostStake(RivalStake stake, Random rng, Func<Rank, bool, bool, string> name)
        {
            var tier = MaxDungeonRank;
            var m = Dungeon(tier, Mission.MinDifficulty + (Mission.MaxDifficulty - Mission.MinDifficulty) * rng.NextDouble(), PlaceName(tier, rng, name));
            m.Stake = stake;
            m.PostedDay = Day;
            Board.Add(m);
            return m;
        }

        // Our strongest adventurer at home and on their feet, who fights the duel; null if there is nobody.
        Adventurer Champion() => Adventurers.Where(a => a != null && !IsInjured(a) && OutOn?.Invoke(a) == null && !Away.Exists(p => p.Members.Contains(a)))
            .OrderByDescending(a => a.Level).ThenBy(a => a.Name, StringComparer.Ordinal).FirstOrDefault();

        public static int ChampionLevel(Rank rank) => Adventurer.MinLevel(rank) + Adventurer.TierSize(rank) / 2;

        public static double DuelOdds(int ourLevel, int theirLevel) =>
            Math.Clamp(RivalDuelOdds + RivalDuelLevelStep * (ourLevel - theirLevel), RivalDuelMinOdds, RivalDuelMaxOdds);

        void SettleChallenge(bool won, string mission, Rank rank, Adventurer champion, string theirChampion = null)
        {
            bool duel = mission == null;
            if (won)
            {
                Earn(RivalChallengeWinReputation);
                Rival.Earn(-RivalChallengeWinReputation);
            }
            else
            {
                Earn(RivalChallengeLossReputation);
                RivalGains(RivalChallengeWinReputation, RivalDeedKind.ChallengeWon, rank, mission);
            }
            RivalInbox.Add(new RivalNews
            {
                Kind = won ? RivalNewsKind.ChallengeWon : RivalNewsKind.ChallengeLost, Mission = mission, Rank = rank, Duel = duel,
                Champion = champion?.Name, TheirChampion = theirChampion,
            });
        }

        // A race dungeon ends: cleared first by us only on a success.
        void SettleRivalStake(Mission m, MissionResult result)
        {
            if (m?.Stake != RivalStake.Race || Rival == null) return;
            m.Stake = RivalStake.None; // settled once
            SettleChallenge(result == MissionResult.Success, m.Name, m.Rank, null);
        }
    }
}
