using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum InviteRefusal { None, Busy, Rank, Friction, Disliked, Hungry, Redundant, Full }

    public readonly struct InviteAnswer
    {
        public readonly bool Accept;
        public readonly InviteRefusal Refusal;
        public readonly string BusyReason; // Busy: the reason code the presentation turns into a line ("dormir", "salida"...)
        public InviteAnswer(bool accept, InviteRefusal refusal, string busyReason = null) { Accept = accept; Refusal = refusal; BusyReason = busyReason; }
    }

    // Who asks and what the answer depends on, gathered by the presentation (it knows who is busy and where).
    public sealed class InviteContext
    {
        public Adventurer Candidate;
        public Adventurer Inviter;                      // the player's adventurer; null when the Boss asks
        public IReadOnlyList<Adventurer> Party;         // who is in the group already (the inviter included)
        public int PartyTarget;                         // how many the group wants in total
        public string BusyReason;                       // null when the candidate is free to go (RecruitBusyReason's codes)
        public bool CanAccept;                          // Guild.CanAccept for the mission the group is forming for
        public int WorstAffinity = Guild.MaxAffinity;   // the lowest affinity between the candidate and the people already in
        public int BossRelation;                        // the candidate's relation with the Boss, read only when the Boss asks
    }

    // What a guild NPC answers when the player invites them to a group by talking to them (E): the same checks a recruiting NPC makes
    // at the counter (busy, rank, friction with the group) plus what they need: a class the group lacks tips it, hunger and
    // the Boss's standing weigh on it. Randomness is injected; only an old rival's change of heart rolls it.
    public static class GroupInviteRules
    {
        public const double HungryBelow = 20;        // hunger or thirst (0-100) under which they would rather eat first
        public const int BossRelationMin = -40;      // the Boss asking: under this relation they refuse to go with him
        public const int SameClassRefusedAt = 2;     // this many of their own class in the group already: not needed

        public static InviteAnswer Decide(InviteContext c, Random rng)
        {
            if (c == null || c.Candidate == null) throw new ArgumentNullException(nameof(c));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (c.BusyReason != null) return new InviteAnswer(false, InviteRefusal.Busy, c.BusyReason);
            if (c.Party != null && c.Party.Count >= c.PartyTarget) return new InviteAnswer(false, InviteRefusal.Full);
            if (!c.CanAccept) return new InviteAnswer(false, InviteRefusal.Rank);
            if (c.Inviter == null && c.BossRelation <= BossRelationMin) return new InviteAnswer(false, InviteRefusal.Disliked);
            if (c.Candidate.Hunger < HungryBelow || c.Candidate.Thirst < HungryBelow) return new InviteAnswer(false, InviteRefusal.Hungry);
            if (c.WorstAffinity <= Guild.FrictionAffinity && !Guild.RivalJoins(rng)) return new InviteAnswer(false, InviteRefusal.Friction);
            if (c.WorstAffinity < Guild.FriendAffinity && // a friend of everyone in the group never turns it down for the class
                SameClassCount(c) >= SameClassRefusedAt) return new InviteAnswer(false, InviteRefusal.Redundant);
            return new InviteAnswer(true, InviteRefusal.None);
        }

        public static int SameClassCount(InviteContext c)
        {
            int n = 0;
            if (c.Party != null)
                foreach (var m in c.Party)
                    if (m != null && m.Class == c.Candidate.Class) n++;
            return n;
        }

        // A class the group lacks, for the presentation to mention in the accepting line ("I was missing a healer").
        public static bool Completes(InviteContext c) => c.Party != null && c.Party.Count > 0 && SameClassCount(c) == 0;
    }
}
