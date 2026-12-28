using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // What an adventurer is after for days (its goal) and how the last hours left it (its mood). Approved by the author,
    // 2026-12-27. Happiness (Guild.Happiness.cs) stays apart: it is about the guild and decides who leaves.
    public static class DriveTuning
    {
        public const int StaleDays = 10;                 // days without any progress before a goal is dropped
        public const int GoalMetHappiness = 5, GoalDroppedHappiness = -2;
        public const int MaxExamFailures = 2;            // failed ascensions that end that goal
        public const int RookieLevel = 6, RookieGap = 3; // a rookie is under that level and this far below whoever looks after them
        public const double HomePay = 1.3, OtherSpending = 2.0, WeaponLooks = 2.0; // times: pay appeal, coins kept before other gear, weapon shopping
        public const double TrainingFactor = 2.0;
        public const double DungeonForGoal = 3, ReadyRevenge = 35, RookieMission = 15;   // points on a contract (MissionChoice)
        public const double HappySuccess = 0.9, ProudSuccess = 0.8, ScaredSuccess = 1.5; // times how much a sure success matters
        public const double BoldDungeon = 3, ScaredDungeon = -15, ScaredNight = -10;
        public const double SadStayChance = 0.3;         // of staying in the hall instead of going to the board
        public const int HappyChatMargin = 20;           // social points earlier that a happy one looks for a chat
        public const double GoodHours = 6, ProudHours = 12, AngryHours = 8, FailedHours = 12, ScaredHours = 24, GriefHours = 48;
        public const double OptimistBad = 0.5, DoomsayerGood = 0.5, SpitefulAnger = 2;

        // Draw points: a base for everyone, moved by each trait.
        public static readonly IReadOnlyDictionary<GoalKind, (int points, (string trait, int points)[] traits)> Draw =
            new Dictionary<GoalKind, (int, (string, int)[])>
            {
                [GoalKind.Home] = (30, new[] { ("greedy", 15), ("nostalgic", 15), ("coward", 10) }),
                [GoalKind.Weapon] = (20, new[] { ("reckless", 25), ("braggart", 20), ("proud", 10), ("coward", -10), ("lazy", -10) }),
                [GoalKind.Ascend] = (15, new[] { ("proud", 25), ("braggart", 20), ("knowitall", 15), ("coward", -10), ("lazy", -10) }),
                [GoalKind.Revenge] = (20, new[] { ("spiteful", 40), ("proud", 30), ("reckless", 15), ("coward", -20), ("lazy", -10) }),
                [GoalKind.Rookie] = (10, new[] { ("protector", 40), ("loyal", 20), ("optimist", 10), ("loner", -10) }),
            };
    }

    public enum GoalKind { None, Home, Weapon, Ascend, Revenge, Rookie }
    public enum Mood { None, Happy, Sad, Angry, Scared, Proud }
    // What put someone in a mood. Saved by number: add at the end.
    public enum MoodCause { None, Won, GoodSale, Failed, DroppedGoal, FriendDied, Refused, Snubbed, NearDeath, WonAboveRank, Ascended, MetGoal }

    /// <summary>An adventurer's goal and mood. Plain data: the save writes it as it is.</summary>
    public sealed class Drive
    {
        public GoalKind Goal;
        public string About;        // Revenge: the place; Rookie: their name
        public int ProgressDay;     // the last day it got anywhere
        public int Best;            // the furthest it got (Guild.GoalProgress)
        public int Failures;        // Ascend: failed exams
        public GoalKind Dropped;    // the goal it last gave up: not picked again right after
        public MoodCause Cause;
        public string MoodAbout;    // the place or person behind the mood; may be null
        public double MoodUntil;    // Guild.GameDays

        public Drive Copy() => (Drive)MemberwiseClone();
    }

    public sealed class DriveEvent
    {
        public Adventurer Who;
        public GoalKind Goal;
        public string About;
        public bool Met; // false: given up
    }

    public partial class Guild
    {
        // Goals met or dropped since the presentation last told them (it empties the list); not saved.
        public readonly List<DriveEvent> DriveEvents = new List<DriveEvent>();

        // ---- Mood -----------------------------------------------------------------------------------------------------------
        static (Mood mood, int strength, double hours) MoodFrom(MoodCause cause) => cause switch
        {
            MoodCause.FriendDied => (Mood.Sad, 5, DriveTuning.GriefHours),
            MoodCause.NearDeath => (Mood.Scared, 4, DriveTuning.ScaredHours),
            MoodCause.Refused or MoodCause.Snubbed => (Mood.Angry, 3, DriveTuning.AngryHours),
            MoodCause.WonAboveRank or MoodCause.Ascended or MoodCause.MetGoal => (Mood.Proud, 3, DriveTuning.ProudHours),
            MoodCause.Failed or MoodCause.DroppedGoal => (Mood.Sad, 2, DriveTuning.FailedHours),
            MoodCause.Won or MoodCause.GoodSale => (Mood.Happy, 1, DriveTuning.GoodHours),
            _ => (Mood.None, 0, 0),
        };

        public Mood MoodOf(Adventurer a) => a == null || a.Drive.MoodUntil <= GameDays ? Mood.None : MoodFrom(a.Drive.Cause).mood;

        /// <summary>Something happened to them: the strongest feeling stays, and of two alike the newest.</summary>
        void Feel(Adventurer a, MoodCause cause, string about = null)
        {
            if (a == null || a == PlayerAdventurer) return;
            var (mood, strength, hours) = MoodFrom(cause);
            if (MoodOf(a) != Mood.None && MoodFrom(a.Drive.Cause).strength > strength) return;
            bool good = mood is Mood.Happy or Mood.Proud;
            if (!good && HasTrait(a, OptimistTrait)) hours *= DriveTuning.OptimistBad;
            if (good && HasTrait(a, DoomsayerTrait)) hours *= DriveTuning.DoomsayerGood;
            if (mood == Mood.Angry && HasTrait(a, SpitefulTrait)) hours *= DriveTuning.SpitefulAnger;
            a.Drive.Cause = cause;
            a.Drive.MoodAbout = about;
            a.Drive.MoodUntil = GameDays + hours / 24;
        }

        // ---- Goals ----------------------------------------------------------------------------------------------------------
        public static bool Wants(Adventurer a, GoalKind goal) => a != null && a.Drive.Goal == goal;
        public bool IsRookieOf(Adventurer mentor, Adventurer other) =>
            other != null && Wants(mentor, GoalKind.Rookie) && mentor.Drive.About == other.Name;

        // Ready to go back where it lost: something to drink if it goes wrong again, or somebody to go with.
        public bool ReadyForRevenge(Adventurer a) => a.Potions > 0 || Adventurers.Exists(b => b != null && b != a && Affinity(a, b) >= FriendAffinity);

        // Coins kept back: whoever saves for a home buys no other gear unless they hold twice as much. Never a viewer's.
        public bool WouldSpendOnGear(Adventurer a, int price) =>
            CanComfortablyPay(a, a.ViewerId == null && Wants(a, GoalKind.Home) ? (int)Math.Ceiling(price * DriveTuning.OtherSpending) : price);

        Adventurer RookieFor(Adventurer a)
        {
            Adventurer best = null;
            foreach (var b in Adventurers)
                if (b != null && b != a && b != PlayerAdventurer && b.ViewerId == null && !b.ClassPending
                    && b.Level < DriveTuning.RookieLevel && b.Level + DriveTuning.RookieGap <= a.Level
                    && Affinity(a, b) > FrictionAffinity && (best == null || Affinity(a, b) > Affinity(a, best))) best = b;
            return best;
        }

        // The last place that beat them and where they have not won since.
        string PlaceToAvenge(Adventurer a)
        {
            if (Story == null) return null;
            Memory last = null;
            foreach (var m in a.Memories.Entries)
                if (m.HeardFrom == null && m.Kind is MemoryKind.MissionLost or MemoryKind.NearDeath && Story.Places.Exists(p => p.Name == m.Place)
                    && MemoryOf(a, m.Place)?.Kind != MemoryKind.MissionWon && LossesAt(a, m.Place) < 2 && (last == null || m.Day > last.Day)) last = m;
            return last?.Place;
        }

        static int LossesAt(Adventurer a, string place) =>
            a.Memories.Entries.Where(m => m.HeardFrom == null && m.Kind == MemoryKind.MissionLost && m.Place == place).Sum(m => m.Count);

        bool HasHomeLeft(Adventurer a) => HomeOf(a) is not Home h || h.Building || NextStage(h) != null;

        bool GoalOpen(Adventurer a, GoalKind goal) => goal switch
        {
            GoalKind.Home => HasHomeLeft(a),
            GoalKind.Weapon => a.MainHand == null || a.MainHand.Rarity < Rarity.Epic,
            GoalKind.Ascend => a.Rank < Rank.S && Adventurer.MaxLevel(a.Rank) <= BossXp.MaxLevel,
            GoalKind.Revenge => PlaceToAvenge(a) != null,
            GoalKind.Rookie => RookieFor(a) != null,
            _ => false,
        };

        public static int GoalPoints(Adventurer a, GoalKind goal)
        {
            var (points, traits) = DriveTuning.Draw[goal];
            foreach (var (trait, extra) in traits)
                if (HasTrait(a, trait)) points += extra;
            return Math.Max(0, points);
        }

        void PickGoal(Adventurer a, Random rng)
        {
            var d = a.Drive;
            var open = DriveTuning.Draw.Keys.Where(g => g != d.Dropped && GoalOpen(a, g) && GoalPoints(a, g) > 0).ToList();
            d.Dropped = GoalKind.None; // a day without it is enough: with nothing else to want, it comes back to it tomorrow
            if (open.Count == 0) return;
            double roll = rng.NextDouble() * open.Sum(g => GoalPoints(a, g));
            var goal = open[open.Count - 1];
            foreach (var g in open)
                if ((roll -= GoalPoints(a, g)) < 0) { goal = g; break; }
            d.Goal = goal;
            d.About = goal == GoalKind.Revenge ? PlaceToAvenge(a) : goal == GoalKind.Rookie ? RookieFor(a).Name : null;
            d.Failures = 0;
            d.Best = GoalProgress(a);
            d.ProgressDay = Day;
        }

        // How far along it is, in whatever the goal is measured by; only compared with itself. The rest are won in one go.
        int GoalProgress(Adventurer a) => a.Drive.Goal switch
        {
            GoalKind.Home => a.Copper + Owned(a, WoodId) + Owned(a, StoneId),
            GoalKind.Ascend => a.Level,
            GoalKind.Rookie => Adventurers.Find(b => b != null && b.Name == a.Drive.About)?.Level ?? 0,
            _ => 0,
        };

        void EndGoal(Adventurer a, bool met)
        {
            var d = a.Drive;
            DriveEvents.Add(new DriveEvent { Who = a, Goal = d.Goal, About = d.About, Met = met });
            string about = d.About;
            d.Dropped = met ? GoalKind.None : d.Goal;
            d.Goal = GoalKind.None;
            d.About = null;
            AddHappiness(a, met ? DriveTuning.GoalMetHappiness : DriveTuning.GoalDroppedHappiness);
            Feel(a, met ? MoodCause.MetGoal : MoodCause.DroppedGoal, about);
        }

        void MetGoal(Adventurer a, GoalKind goal)
        {
            if (Wants(a, goal)) EndGoal(a, true);
        }

        void FailedAscension(Adventurer a)
        {
            if (Wants(a, GoalKind.Ascend) && ++a.Drive.Failures >= DriveTuning.MaxExamFailures) EndGoal(a, false);
        }

        void SettleRevenge(Adventurer a, Mission m, bool won)
        {
            if (Wants(a, GoalKind.Revenge) && a.Drive.About == MemoryPlaceOf(m)) EndGoal(a, won);
        }

        // At dawn: goals that ended by themselves, those that went nowhere, and a new one for whoever has none. Its own random
        // stream, like the weather's, so it never shifts the day's shared rolls.
        void UpdateGoals()
        {
            foreach (var a in Adventurers.ToList())
            {
                if (a == null || a == PlayerAdventurer || a.ClassPending) continue;
                var d = a.Drive;
                if (d.Goal == GoalKind.Rookie)
                {
                    var rookie = Adventurers.Find(b => b != null && b.Name == d.About);
                    if (rookie == null || Affinity(a, rookie) <= FrictionAffinity) EndGoal(a, false);
                    else if (rookie.Level >= DriveTuning.RookieLevel) EndGoal(a, true);
                }
                if (d.Goal != GoalKind.None)
                {
                    int progress = GoalProgress(a);
                    if (progress > d.Best) { d.Best = progress; d.ProgressDay = Day; }
                    else if (Day - d.ProgressDay >= DriveTuning.StaleDays) EndGoal(a, false);
                }
                if (d.Goal == GoalKind.None) PickGoal(a, new Random(SaveFormat.StableHash($"{Seed}/goal/{Day}/{a.Name}")));
            }
        }

        /// <summary>The real names and figures of its goal and mood, for the lines that tell them.</summary>
        public Dictionary<string, string> DriveSlots(Adventurer a) => GoalSlots(a, a.Drive.Goal, a.Drive.About);

        public Dictionary<string, string> GoalSlots(Adventurer a, GoalKind goal, string about)
        {
            var s = new Dictionary<string, string> { ["K"] = a.Rank.ToString() };
            if (goal == GoalKind.Home && new TalkContext(this, a).Goal() is (string _, int missing) && missing > 0) s["N"] = Currency.Format(missing);
            if (goal == GoalKind.Revenge && about != null) s["M"] = about;
            if (goal == GoalKind.Rookie && about != null) s["B"] = ShownNameOf(about) ?? about;
            return s;
        }

        /// <summary>The chatter moment about its goal: goal_home, goal_revenge... (goal_revenge_prepare while not ready).</summary>
        public string GoalMoment(Adventurer a) =>
            a.Drive.Goal == GoalKind.None ? null
            : Wants(a, GoalKind.Revenge) && !ReadyForRevenge(a) ? "goal_revenge_prepare"
            : "goal_" + a.Drive.Goal.ToString().ToLowerInvariant();

        /// <summary>The chatter moment and slots of its mood; grief has its own lines, with the name. Null without one.</summary>
        public (string moment, Dictionary<string, string> slots) MoodLine(Adventurer a)
        {
            var mood = MoodOf(a);
            var slots = new Dictionary<string, string>();
            if (mood == Mood.None) return (null, slots);
            if (a.Drive.Cause != MoodCause.FriendDied || a.Drive.MoodAbout == null) return ("mood_" + mood.ToString().ToLowerInvariant(), slots);
            slots["B"] = ShownNameOf(a.Drive.MoodAbout) ?? a.Drive.MoodAbout;
            return ("mood_grief", slots);
        }
    }
}
