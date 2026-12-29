using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // Points each thing an adventurer looks at gives a contract on the board (approved by the author, 2026-12-27).
    public static class MissionChoiceTuning
    {
        public const double Pay = 25, Success = 25;      // at most: the best paid on the board; a sure success
        public const double PoorPay = 1.5, GreedyPay = 1.6;
        public const double CowardSuccess = 2, RecklessSuccess = 0.4;
        public const double Expiring = 10, LoyalExpiring = 20;
        public const double Dungeon = 5, RecklessDungeon = 18, LonerDungeon = 0, CowardDungeon = -10;
        public const double Night = 3, OwlNight = 12, RecklessNight = 20, CowardNight = -15;
        public const double WonThere = 12, LostThere = -20, NearDeathThere = -30, Revenge = 25;
        public const double HearsayShare = 0.5;          // what others tell counts this much of what was lived
        public const double Temperature = 10;            // the higher, the more often a worse contract is taken
        public const double MinLead = 3;                 // a reason has to stand out this much over the others to be told
        public const int ExpectedDungeonParty = 3;       // the company a dungeon is judged with: most look for a group
    }

    public enum ChoiceReason { None, Trait, Pay, Poor, Safe, Expiring, Dungeon, Night, WonThere, Revenge, Avoids, Hearsay, Doubt, Materials, Wheat, Goal, Mood, Duty }

    /// <summary>Why an adventurer took a contract: what weighed most, with the real names and figures. Not saved.</summary>
    public sealed class MissionReason
    {
        public readonly ChoiceReason Kind;
        public readonly Trait Trait;    // Trait only
        public readonly string Place;   // WonThere, Revenge, Avoids, Hearsay
        public readonly string Teller;  // Hearsay: who told it
        public readonly int Copper;     // Pay: its share; Poor: what it has left
        public readonly GoalKind Goal;  // Goal only
        public readonly Mood Mood;      // Mood only
        readonly string line;           // Goal and Mood: the chatter moment, with its slots
        readonly Dictionary<string, string> lineSlots;

        public MissionReason(ChoiceReason kind, Trait trait = null, string place = null, string teller = null, int copper = 0)
        {
            Kind = kind;
            Trait = trait;
            Place = place;
            Teller = teller;
            Copper = copper;
        }

        public MissionReason(GoalKind goal, string line, Dictionary<string, string> slots) : this(ChoiceReason.Goal)
        {
            Goal = goal;
            this.line = line;
            lineSlots = slots;
        }

        public MissionReason(Mood mood, string line, Dictionary<string, string> slots) : this(ChoiceReason.Mood)
        {
            Mood = mood;
            this.line = line;
            lineSlots = slots;
        }

        /// <summary>The chatter moment of its lines in Narrativa.json; null when there is nothing to say.</summary>
        public string Moment => line ?? (Kind == ChoiceReason.None ? null : Kind == ChoiceReason.Trait ? "board" : "why_" + Kind.ToString().ToLowerInvariant());

        public Dictionary<string, string> Slots()
        {
            if (lineSlots != null) return new Dictionary<string, string>(lineSlots);
            var s = new Dictionary<string, string>();
            if (Place != null) s["M"] = Place;
            if (Teller != null) s["B"] = Teller;
            if (Kind == ChoiceReason.Pay) s["P"] = Currency.Format(Copper);
            if (Kind == ChoiceReason.Poor) s["N"] = Currency.Format(Copper);
            return s;
        }
    }

    public partial class Guild
    {
        /// <summary>Where a contract takes place: the same from the day it is posted until it is told, and after a reload.</summary>
        // The reward is left out of the seed: a Blood Moon raises it when the party leaves.
        public Place PlaceOf(Mission m)
        {
            if (m == null || Story == null) return null;
            var places = Story.PlacesFor(m);
            if (places.Count == 0) return null;
            int seed = SaveFormat.StableHash(FormattableString.Invariant($"place/{m.Name}/{m.Rank}/{m.PostedDay}/{m.Difficulty:F6}"));
            return places[(seed & int.MaxValue) % places.Count];
        }

        /// <summary>What a mission is remembered by: its place, or its own name when that says more (errands, custom work, ascensions).</summary>
        public string MemoryPlaceOf(Mission m) =>
            m == null ? null : m.IsAscension || m.Custom || m.Errand != null || m.Personal ? m.Name : PlaceOf(m)?.Name ?? m.Name;

        // What it remembers of a place: the latest thing lived there, or else the latest one heard.
        static Memory MemoryOf(Adventurer a, string place)
        {
            Memory best = null;
            foreach (var m in a.Memories.Entries)
            {
                if (m.Kind is not (MemoryKind.MissionWon or MemoryKind.MissionLost or MemoryKind.NearDeath)
                    || !string.Equals(m.Place, place, StringComparison.Ordinal)) continue;
                bool lived = m.HeardFrom == null, bestLived = best != null && best.HeardFrom == null;
                if (best == null || (lived != bestLived ? lived : m.Day != best.Day ? m.Day > best.Day : m.Weight > best.Weight)) best = m;
            }
            return best;
        }

        sealed class Appeal
        {
            public Mission Mission;
            public Memory Memory;
            public double Pay, Safe, Expiring, Dungeon, Night, Remembered, Goal, Mood;
            public int Share;
            public double Total => Pay + Safe + Expiring + Dungeon + Night + Remembered + Goal + Mood;
        }

        Appeal AppealOf(Adventurer a, Mission m, int share, int bestShare)
        {
            bool Has(string trait) => a.Traits != null && a.Traits.Contains(trait);
            bool coward = Has("coward"), reckless = Has("reckless");
            var x = new Appeal { Mission = m, Share = share };
            if (bestShare > 0)
                x.Pay = MissionChoiceTuning.Pay * share / bestShare
                    * (a.Copper < GoAnywayCopper ? MissionChoiceTuning.PoorPay : 1) * (Has("greedy") ? MissionChoiceTuning.GreedyPay : 1)
                    * (Wants(a, GoalKind.Home) ? DriveTuning.HomePay : 1);
            var mood = MoodOf(a);
            x.Safe = SuccessChance(Enumerable.Repeat(a, ExpectedParty(m)).ToList(), m) * MissionChoiceTuning.Success
                * (coward ? MissionChoiceTuning.CowardSuccess : reckless ? MissionChoiceTuning.RecklessSuccess : 1)
                * (mood switch { Mood.Happy => DriveTuning.HappySuccess, Mood.Proud => DriveTuning.ProudSuccess, Mood.Scared => DriveTuning.ScaredSuccess, _ => 1 });
            if (m.PostedDay > 0 && m.PostedDay <= Day + 1 - ContractDays)
                x.Expiring = Has("loyal") ? MissionChoiceTuning.LoyalExpiring : MissionChoiceTuning.Expiring;
            if (m.IsDungeon)
                x.Dungeon = coward ? MissionChoiceTuning.CowardDungeon : reckless ? MissionChoiceTuning.RecklessDungeon
                    : Has("loner") ? MissionChoiceTuning.LonerDungeon : MissionChoiceTuning.Dungeon;
            if (m.Night)
                x.Night = coward ? MissionChoiceTuning.CowardNight : reckless ? MissionChoiceTuning.RecklessNight
                    : IsNightOwl(a) ? MissionChoiceTuning.OwlNight : MissionChoiceTuning.Night;
            x.Memory = MemoryOf(a, MemoryPlaceOf(m));
            if (x.Memory != null)
            {
                bool lived = x.Memory.HeardFrom == null;
                x.Remembered = x.Memory.Kind == MemoryKind.MissionWon ? MissionChoiceTuning.WonThere
                    : lived && (Has("proud") || Has("spiteful")) && LossesAt(a, x.Memory.Place) < 2 ? MissionChoiceTuning.Revenge
                    : x.Memory.Kind == MemoryKind.NearDeath ? MissionChoiceTuning.NearDeathThere : MissionChoiceTuning.LostThere;
                if (!lived) x.Remembered *= mood == Mood.Angry ? 0 : MissionChoiceTuning.HearsayShare; // angry: hears nobody out
            }
            if (m.IsDungeon && a.Drive.Goal is GoalKind.Weapon or GoalKind.Ascend) x.Goal = DriveTuning.DungeonForGoal;
            else if (Wants(a, GoalKind.Rookie) && Adventurers.Exists(b => IsRookieOf(a, b) && m.Rank <= b.Rank)) x.Goal = DriveTuning.RookieMission;
            else if (Wants(a, GoalKind.Revenge) && a.Drive.About == MemoryPlaceOf(m))
            {
                x.Remembered = 0; // neither fear nor haste: it goes when it is ready
                if (ReadyForRevenge(a)) x.Goal = DriveTuning.ReadyRevenge;
            }
            if (mood == Mood.Scared) x.Mood = (m.IsDungeon ? DriveTuning.ScaredDungeon : 0) + (m.Night ? DriveTuning.ScaredNight : 0);
            else if (m.IsDungeon && mood is Mood.Angry or Mood.Proud) x.Mood = DriveTuning.BoldDungeon;
            return x;
        }

        static int ExpectedParty(Mission m) => Math.Max(m.MinParty, m.IsDungeon ? MissionChoiceTuning.ExpectedDungeonParty : 1);

        // Weighs every contract and draws one, the better ones far more often. The reason is what really set it apart.
        Mission Weigh(Adventurer a, List<Mission> pool, Random rng, out MissionReason why)
        {
            int best = pool.Max(m => m.Reward / ExpectedParty(m));
            var all = pool.ConvertAll(m => AppealOf(a, m, m.Reward / ExpectedParty(m), best));
            double top = all.Max(x => x.Total);
            double Odds(Appeal x) => Math.Exp((x.Total - top) / MissionChoiceTuning.Temperature);
            double roll = rng.NextDouble() * all.Sum(Odds);
            var chosen = all[all.Count - 1];
            foreach (var x in all)
                if ((roll -= Odds(x)) < 0) { chosen = x; break; }
            why = ReasonFor(a, chosen, all);
            return chosen.Mission;
        }

        MissionReason ReasonFor(Adventurer a, Appeal chosen, List<Appeal> all)
        {
            if (all.Count == 1) return new MissionReason(ChoiceReason.None);
            var words = new TalkContext(this, a);
            // The one it would have liked best, but for what it knows of the place.
            var tempting = all.OrderByDescending(x => x.Total - x.Remembered).First();
            if (tempting != chosen && tempting.Remembered < 0 && tempting.Total < chosen.Total)
                return new MissionReason(tempting.Memory.HeardFrom != null ? ChoiceReason.Hearsay : ChoiceReason.Avoids,
                    place: words.PlaceWords(tempting.Memory.Place), teller: tempting.Memory.HeardFrom);

            var others = all.FindAll(x => x != chosen);
            double Lead(Func<Appeal, double> part) => part(chosen) - others.Average(part);
            bool poor = a.Copper < GoAnywayCopper;
            MissionReason ByGoal() => new MissionReason(a.Drive.Goal, GoalMoment(a), DriveSlots(a));
            // A better weapon or the next rank is looked for in dungeons, and a home is paid with wages: the goal is the reason then.
            bool bold = a.Drive.Goal is GoalKind.Weapon or GoalKind.Ascend;
            var leads = new List<(double lead, Func<MissionReason> reason)>
            {
                (Lead(x => x.Pay), () => !poor && Wants(a, GoalKind.Home) ? ByGoal() : new MissionReason(poor ? ChoiceReason.Poor : ChoiceReason.Pay, copper: poor ? a.Copper : chosen.Share)),
                (Lead(x => x.Safe), () => new MissionReason(ChoiceReason.Safe)),
                (Lead(x => x.Expiring), () => new MissionReason(ChoiceReason.Expiring)),
                // Only where it adds: a coward is never in a dungeon because it is one.
                (chosen.Dungeon > 0 ? Lead(x => x.Dungeon + (bold ? x.Goal : 0)) : 0, () => bold ? ByGoal() : new MissionReason(ChoiceReason.Dungeon)),
                (chosen.Night > 0 ? Lead(x => x.Night) : 0, () => new MissionReason(ChoiceReason.Night)),
                (chosen.Remembered > 0 && chosen.Memory.HeardFrom == null ? Lead(x => x.Remembered) : 0, () => new MissionReason(
                    chosen.Memory.Kind == MemoryKind.MissionWon ? ChoiceReason.WonThere : ChoiceReason.Revenge, place: words.PlaceWords(chosen.Memory.Place))),
                (chosen.Goal > 0 && !bold ? Lead(x => x.Goal) : 0, ByGoal),
                (chosen.Mood >= 0 ? Lead(x => x.Mood) : 0, () => { var (line, slots) = MoodLine(a); return new MissionReason(MoodOf(a), line, slots); }),
            };
            var strongest = leads.OrderByDescending(l => l.lead).First();
            return strongest.lead >= MissionChoiceTuning.MinLead ? strongest.reason() : new MissionReason(ChoiceReason.Doubt);
        }
    }
}
