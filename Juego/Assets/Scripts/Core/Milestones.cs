using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    public static class MilestoneTuning
    {
        public const float Seconds = 5.5f, GapSeconds = 0.8f; // on screen, and the breath between two
        public const int MaxWaiting = 4;                      // more than this and only the biggest news are kept
        public const Rarity FindFrom = Rarity.Rare;           // the finds worth stopping for
    }

    // From smaller to bigger news: the bigger one is told first.
    public enum MilestoneKind { Skill, House, FirstVictory, Couple, Find, ExamReady, RankUp }

    /// <summary>Something good that happened to somebody of the guild, worth a card on the screen. It changes no rule; not saved.</summary>
    public sealed class Milestone
    {
        public readonly MilestoneKind Kind;
        public readonly IReadOnlyList<Adventurer> Who;
        public readonly int Level;     // Skill
        public readonly Rank Rank;     // ExamReady: the one they have; RankUp: the new one
        public readonly string Thing;  // Find: what
        public readonly Rarity Rarity; // Find

        public Milestone(MilestoneKind kind, IReadOnlyList<Adventurer> who, int level = 0, Rank rank = Rank.F, string thing = null, Rarity rarity = Rarity.Common)
        {
            if (who == null || who.Count == 0) throw new ArgumentException("A milestone is somebody's.", nameof(who));
            Kind = kind;
            Who = who;
            Level = level;
            Rank = rank;
            Thing = thing;
            Rarity = rarity;
        }

        /// <summary>What a mission left worth telling. before: the level and rank of each one of the party, in order.</summary>
        public static List<Milestone> Of(MissionReport r, IList<int> levelBefore, IList<Rank> rankBefore)
        {
            var found = new List<Milestone>();
            if (r?.Party == null || r.Outcome == null) return found;
            bool Lives(Adventurer a) => !r.Outcome.Dead.Contains(a);
            var up = new List<Adventurer>();
            for (int i = 0; i < r.Party.Count; i++)
            {
                var a = r.Party[i];
                if (!Lives(a)) continue;
                if (a.Rank > rankBefore[i]) { up.Add(a); continue; }
                if (a.Level <= levelBefore[i]) continue;
                int skill = SkillTuning.UnlockLevels.LastOrDefault(l => l > levelBefore[i] && l <= a.Level);
                if (a.CanAscend) found.Add(new Milestone(MilestoneKind.ExamReady, new[] { a }, a.Level, a.Rank));
                else if (skill > 0) found.Add(new Milestone(MilestoneKind.Skill, new[] { a }, skill));
            }
            if (up.Count > 0) found.Add(new Milestone(MilestoneKind.RankUp, up, rank: up[0].Rank)); // a group's exam is one card
            foreach (var f in r.Found)
                if (f.rarity >= MilestoneTuning.FindFrom && Lives(f.who)) found.Add(new Milestone(MilestoneKind.Find, new[] { f.who }, thing: f.weapon, rarity: f.rarity));
            foreach (var a in r.FirstVictory)
                if (Lives(a) && !up.Contains(a)) found.Add(new Milestone(MilestoneKind.FirstVictory, new[] { a }));
            return found;
        }

        public string Title(bool english) => Kind switch
        {
            MilestoneKind.RankUp => english ? $"Rank {Rank}!" : $"¡Rango {Rank}!",
            MilestoneKind.ExamReady => english ? "Ready for the exam" : "A un examen del ascenso",
            MilestoneKind.Find => english ? "What a find!" : "¡Menudo hallazgo!",
            MilestoneKind.Couple => english ? "A new couple" : "Hay pareja nueva",
            MilestoneKind.FirstVictory => english ? "First victory!" : "¡Primera victoria!",
            MilestoneKind.House => english ? "Home sweet home" : "Hogar, dulce hogar",
            _ => english ? $"Level {Level}!" : $"¡Nivel {Level}!",
        };

        public string Detail(bool english)
        {
            string who = Names(english);
            bool many = Who.Count > 1;
            return Kind switch
            {
                MilestoneKind.RankUp => english ? $"{who} passed the Registry's exam" : $"{who} {(many ? "aprobaron" : "aprobó")} el examen del Registro",
                MilestoneKind.ExamReady => english ? $"{who} is at the top of rank {Rank}. The exam is taken in a group" : $"{who} llegó al tope del rango {Rank}. El examen se da en grupo",
                MilestoneKind.Find => english ? $"{who} came back with {Thing}" : $"{who} volvió con {Thing}",
                MilestoneKind.Couple => english ? $"{who} are together" : $"{who} son pareja desde hoy",
                MilestoneKind.FirstVictory => english ? $"{who} is an adventurer now, for real" : $"{who} ya puede contarlo en la taberna",
                MilestoneKind.House => english ? $"{who} has a house of their own in town" : $"{who} tiene casa propia en el pueblo",
                _ => english ? $"{who} has learned something new" : $"{who} aprendió algo nuevo",
            };
        }

        string Names(bool english) => Who.Count == 1 ? Who[0].ShownName
            : string.Join(", ", Who.Take(Who.Count - 1).Select(a => a.ShownName)) + (english ? " and " : " y ") + Who[Who.Count - 1].ShownName;
    }

    /// <summary>One card at a time. When a busy day brings too many, the small ones give way.</summary>
    public sealed class MilestoneQueue
    {
        readonly List<Milestone> waiting = new List<Milestone>();
        float left, gap;

        public Milestone Shown { get; private set; }
        public float Age => Shown == null ? 0f : MilestoneTuning.Seconds - left;
        public int Waiting => waiting.Count;

        public void Add(Milestone m)
        {
            if (m == null) return;
            int at = waiting.FindIndex(w => w.Kind < m.Kind); // after its equals: those came first
            waiting.Insert(at < 0 ? waiting.Count : at, m);
            if (waiting.Count > MilestoneTuning.MaxWaiting) waiting.RemoveAt(waiting.Count - 1);
        }

        /// <summary>Call it only while the card can be seen: a menu over it holds its time. True when a new one comes up.</summary>
        public bool Tick(float dt)
        {
            if (Shown != null)
            {
                left -= dt;
                if (left > 0f) return false;
                Shown = null;
                gap = MilestoneTuning.GapSeconds;
                return false;
            }
            gap -= dt;
            if (gap > 0f || waiting.Count == 0) return false;
            Shown = waiting[0];
            waiting.RemoveAt(0);
            left = MilestoneTuning.Seconds;
            return true;
        }

        /// <summary>Somebody taken out of the guild by a moderator: no card shows them.</summary>
        public void Forget(Adventurer a)
        {
            waiting.RemoveAll(m => m.Who.Contains(a));
            if (Shown != null && Shown.Who.Contains(a)) Shown = null;
        }

        public void Clear()
        {
            waiting.Clear();
            Shown = null;
            left = gap = 0f;
        }
    }
}
