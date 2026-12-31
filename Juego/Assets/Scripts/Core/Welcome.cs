using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    public enum WelcomeOutcome { Won, Lost, Hurt }

    /// <summary>One of those in the hall when a party comes back: to whom they turn, what about, and with which face.</summary>
    public readonly struct WelcomeLine
    {
        public readonly Adventurer Who, To;
        public readonly string Moment;  // chatter moment of Narrativa.json, with {B} = To
        public readonly string Gesture; // id in FaceMoods.Gestures
        public WelcomeLine(Adventurer who, Adventurer to, string moment, string gesture) { Who = who; To = to; Moment = moment; Gesture = gesture; }
    }

    // How the hall takes a party's return, by who is there: a partner first, then friends, a rival's two words, or anybody's.
    // Ambience only: it reads the relations and moves nothing.
    public static class Welcome
    {
        public const int MaxSpeakers = 2;             // besides the one who answers
        public const double StrangerChance = 0.5;     // somebody with no tie to them speaks up this often
        public const double RivalChance = 0.6;

        public static WelcomeOutcome OutcomeOf(Guild g, MissionReport r) =>
            r.Party.Any(a => g.IsInjured(a)) ? WelcomeOutcome.Hurt
            : r.Outcome.Result is MissionResult.Success or MissionResult.Partial ? WelcomeOutcome.Won : WelcomeOutcome.Lost;

        /// <summary>Lines in the order they are said, the answer last. Empty when nobody near has anything to say.</summary>
        public static List<WelcomeLine> React(Guild g, IReadOnlyList<Adventurer> party, WelcomeOutcome outcome, IEnumerable<Adventurer> near, Random rng)
        {
            var said = new List<WelcomeLine>();
            if (party == null || party.Count == 0) return said;
            var reactions = new List<(int weight, double order, WelcomeLine line)>();
            foreach (var a in near.Where(a => a != null && !party.Contains(a)).Distinct())
            {
                var partner = g.PartnerOf(a);
                var closest = party.OrderByDescending(p => g.Affinity(a, p)).First();
                var worst = party.OrderBy(p => g.Affinity(a, p)).First();
                // With somebody hurt, that is whom they look at, whatever they are to each other.
                var hurt = outcome == WelcomeOutcome.Hurt ? party.FirstOrDefault(g.IsInjured) : null;
                (string tie, Adventurer to, int weight) =
                    partner != null && party.Contains(partner) && (hurt == null || g.IsInjured(partner)) ? ("partner", partner, 4)
                    : g.Affinity(a, hurt ?? closest) >= Guild.FriendAffinity ? ("friend", hurt ?? closest, 3)
                    : g.Affinity(a, hurt ?? worst) <= Guild.RivalAffinity ? ("rival", hurt ?? worst, 2)
                    : ("any", hurt ?? party[0], 1);
                if (tie == "rival" && rng.NextDouble() >= RivalChance || tie == "any" && rng.NextDouble() >= StrangerChance) continue;
                reactions.Add((weight, rng.NextDouble(), new WelcomeLine(a, to, $"welcome_{tie}_{outcome.ToString().ToLowerInvariant()}", Face(tie, outcome))));
            }
            foreach (var r in reactions.OrderByDescending(r => r.weight).ThenBy(r => r.order))
            {
                if (said.Count >= MaxSpeakers) break;
                if (said.Exists(s => s.Moment == r.line.Moment)) continue; // two of the same would sound rehearsed
                said.Add(r.line);
            }
            if (said.Count > 0 && !said[0].Moment.StartsWith("welcome_any", StringComparison.Ordinal) && !said[0].Moment.StartsWith("welcome_rival", StringComparison.Ordinal))
                said.Add(new WelcomeLine(said[0].To, said[0].Who, $"welcome_reply_{outcome.ToString().ToLowerInvariant()}", outcome == WelcomeOutcome.Won ? "laugh" : outcome == WelcomeOutcome.Lost ? "pout" : "sorrow"));
            return said;
        }

        static string Face(string tie, WelcomeOutcome outcome) => outcome switch
        {
            WelcomeOutcome.Won => tie == "rival" ? "pout" : tie == "partner" ? "laugh" : "smile",
            WelcomeOutcome.Hurt => tie == "partner" || tie == "any" ? "surprise" : "sorrow",
            _ => tie == "rival" ? "wink" : "sorrow",
        };
    }
}
