using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // A real fact of the guild that people talk about in the hall (docs/DISENO.md, «Rumores»). Ambience only: no numbers move.
    public enum NewsKind { RareLoot, Death, Injured, Expired, NewPiece, CommissionUp, RivalCrown, RivalChallenge, ChallengeWon, ChallengeLost }

    public class GuildFact
    {
        public NewsKind Kind;
        public int Day;
        public Dictionary<string, string> Slots = new Dictionary<string, string>(); // Narrator.Fill slots: {A}, {M}, {X}, {R}, {N}, {P}
        public int Told; // rounds already said about it

        public string Moment(bool teller) => $"rumour_{Kind.ToString().ToLowerInvariant()}_{(teller ? "tell" : "reply")}";
    }

    // The short list of what happened lately. Not saved: hall talk, gone on reload.
    public class GuildNews
    {
        public const int TalkDays = 2;            // a fact is talked about the day it happens and the next, then forgotten
        public const int MaxFacts = 8;            // the oldest goes first
        public const Rarity RareLootFrom = Rarity.Rare;

        public readonly List<GuildFact> Facts = new List<GuildFact>();
        int commissionSeen = -1; // percent; -1: not seen yet (a new session)

        public GuildFact Add(int day, NewsKind kind, params (string slot, string value)[] slots)
        {
            var f = new GuildFact { Kind = kind, Day = day };
            foreach (var (slot, value) in slots)
            {
                if (string.IsNullOrEmpty(value)) return null; // a line could not be filled
                f.Slots[slot] = value;
            }
            Facts.Add(f);
            if (Facts.Count > MaxFacts) Facts.RemoveAt(0);
            return f;
        }

        public IEnumerable<GuildFact> Fresh(int day) => Facts.Where(f => day - f.Day < TalkDays);

        // The fresh fact told the fewest times, newest first among equals; null when there is nothing to talk about.
        public GuildFact Pick(int day)
        {
            var f = Fresh(day).OrderBy(x => x.Told).ThenByDescending(x => Facts.IndexOf(x)).FirstOrDefault();
            if (f != null) f.Told++;
            return f;
        }

        // At dawn: forget what is old, note expired contracts and a rise of the commission.
        public void Dawn(int day, int expired, double commission)
        {
            Facts.RemoveAll(f => day - f.Day >= TalkDays);
            if (expired > 0) Add(day, NewsKind.Expired);
            int percent = (int)Math.Round(commission * 100);
            // shortcut: only rises are told (the commission only falls when a tavern is torn down); add CommissionDown if that matters.
            if (commissionSeen >= 0 && percent > commissionSeen)
                Add(day, NewsKind.CommissionUp, ("N", commissionSeen.ToString()), ("P", percent.ToString()));
            commissionSeen = percent;
        }

        // A mission came back: rare finds, deaths and the badly hurt.
        public void Hear(MissionReport r, int day)
        {
            if (r?.Mission == null || r.Mission.Personal) return;
            string m = r.Mission.Name;
            foreach (var f in r.Found)
                if (f.rarity >= RareLootFrom) Add(day, NewsKind.RareLoot, ("A", f.who.ShownName), ("X", f.weapon), ("M", m));
            foreach (var a in r.Outcome.Dead) Add(day, NewsKind.Death, ("A", a.ShownName), ("M", m));
            foreach (var a in r.Outcome.Injured) Add(day, NewsKind.Injured, ("A", a.ShownName), ("M", m));
        }

        // What the rival did. rivalName as the guild calls them: «Los Halcones de Ceniza».
        public void Hear(RivalNews n, string rivalName, int day)
        {
            if (n == null || string.IsNullOrEmpty(rivalName)) return;
            var r = ("R", LowerArticle(rivalName));
            switch (n.Kind)
            {
                case RivalNewsKind.CrownSpecialTaken: Add(day, NewsKind.RivalCrown, r, ("M", n.Mission)); break;
                case RivalNewsKind.DuelChallenge:
                case RivalNewsKind.RaceChallenge: Add(day, NewsKind.RivalChallenge, r); break;
                case RivalNewsKind.ChallengeWon: Add(day, NewsKind.ChallengeWon, r); break;
                case RivalNewsKind.ChallengeLost: Add(day, NewsKind.ChallengeLost, r); break;
            }
        }

        // «Los Halcones» → «los Halcones», so it reads well mid-sentence; Narrator.Fill capitalizes it again at a sentence start.
        public static string LowerArticle(string name)
        {
            foreach (var article in new[] { "Los ", "Las ", "El ", "La " })
                if (name.StartsWith(article, StringComparison.Ordinal)) return char.ToLowerInvariant(name[0]) + name.Substring(1);
            return name;
        }
    }

    // A rumour round: one tells a fact, the others answer by their traits, said one after another in the hall's bubbles.
    public static class Rumours
    {
        public const double MinGapSeconds = 40, MaxGapSeconds = 90; // between two rounds
        public const int MinSpeakers = 2, MaxSpeakers = 4;           // a lone adventurer near the Boss tells it alone

        public static double NextGap(Random rng) => MinGapSeconds + rng.NextDouble() * (MaxGapSeconds - MinGapSeconds);

        // Who talks, teller first: never the last teller (unless nobody else is near); null last teller: anyone.
        public static List<T> PickSpeakers<T>(IList<T> near, T lastTeller, Random rng) where T : class
        {
            var pool = near.Where(n => n != null).OrderBy(_ => rng.Next()).ToList();
            if (pool.Count == 0) return pool;
            int teller = pool.FindIndex(n => !ReferenceEquals(n, lastTeller));
            if (teller < 0) return new List<T>(); // only the last teller is near: wait for someone else
            var t = pool[teller];
            pool.RemoveAt(teller);
            pool.Insert(0, t);
            int size = Math.Min(pool.Count, MinSpeakers + rng.Next(MaxSpeakers - MinSpeakers + 1));
            return pool.GetRange(0, size);
        }

        // One line per speaker, in order (traits[0] is the teller). Empty when the data has no teller line for this fact.
        public static List<string> Round(Narrator narrator, GuildFact fact, IList<IList<string>> traits, Random rng)
        {
            var lines = new List<string>();
            if (traits.Count == 0) return lines;
            string tell = narrator.Chatter(traits[0], fact.Moment(true), rng, fact.Slots);
            if (tell == null) return lines;
            lines.Add(tell);
            for (int i = 1; i < traits.Count; i++)
            {
                string reply = narrator.Chatter(traits[i], fact.Moment(false), rng, fact.Slots, lines);
                if (reply == null) break; // nothing new to add: the round ends here
                lines.Add(reply);
            }
            return lines;
        }
    }
}
