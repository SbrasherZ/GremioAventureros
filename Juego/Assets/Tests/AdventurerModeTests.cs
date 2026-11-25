using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Adventurer mode (the player is an ordinary adventurer; nobody is the Boss) and the group invitation an NPC answers.
    public class AdventurerModeTests
    {
        static Adventurer Member(string name, Rank rank = Rank.F, AdventurerClass cls = AdventurerClass.Warrior) =>
            new Adventurer(name, rank) { Class = cls };

        static Guild GuildWithPlayer()
        {
            var g = new Guild();
            g.Adventurers.Add(new Adventurer("Yo") { ViewerId = Guild.PlayerViewerId });
            return g;
        }

        [Test]
        public void ModeIsOnlyWhenAPlayerAdventurerExists()
        {
            Assert.IsFalse(new Guild().AdventurerMode);
            var g = GuildWithPlayer();
            Assert.IsTrue(g.AdventurerMode);
            Assert.AreEqual("Yo", g.PlayerAdventurer.Name);
        }

        [Test]
        public void AutoReceptionistIsFreeAndOnlyInAdventurerMode()
        {
            var boss = new Guild { Copper = 1000 };
            Assert.IsFalse(boss.EnsureAutoReceptionist(new Random(1)));
            Assert.IsEmpty(boss.Receptionists);

            var g = GuildWithPlayer();
            g.Copper = 0;
            Assert.IsTrue(g.EnsureAutoReceptionist(new Random(1)));
            Assert.AreEqual(1, g.Receptionists.Count);
            Assert.AreEqual(0, g.Copper, "she costs nothing");
            Assert.IsFalse(g.EnsureAutoReceptionist(new Random(1)), "one window is enough");
        }

        [Test]
        public void BossOnlyPolicyStillAnswersWithoutBoss()
        {
            var g = GuildWithPlayer();
            g.Policy = ReceptionPolicy.BossOnly;
            var party = new List<Adventurer> { Member("Yo"), Member("A"), Member("B") };
            var m = new Mission("Mazmorra F", Rank.F, true, 100);

            Assert.IsFalse(g.Review(party, m, 0).Approve, "with a Boss she would hold everything for him");
            var v = g.ReviewWithoutBoss(party, m, 0, requiredParty: 3);
            Assert.IsTrue(v.Approve);
            Assert.AreEqual(ReceptionReason.None, v.Reason);
        }

        [Test]
        public void NoBossRejectionsSayWhy()
        {
            var g = GuildWithPlayer();
            var m = new Mission("Mazmorra E", Rank.E, true, 100);
            var low = Member("Novato", Rank.F);
            var ok1 = Member("Veterano1", Rank.E);
            var ok2 = Member("Veterano2", Rank.E);

            var small = g.ReviewWithoutBoss(new List<Adventurer> { ok1, ok2 }, m, 0, requiredParty: 3);
            Assert.IsFalse(small.Approve);
            Assert.AreEqual(ReceptionReason.PartyTooSmall, small.Reason);

            var below = g.ReviewWithoutBoss(new List<Adventurer> { ok1, ok2, low }, m, 0, requiredParty: 3);
            Assert.IsFalse(below.Approve);
            Assert.AreEqual(ReceptionReason.BelowRank, below.Reason);
            Assert.AreSame(low, below.Below);

            var hard = g.ReviewWithoutBoss(new List<Adventurer> { ok1, ok2, Member("Veterano3", Rank.E) }, m, 2, requiredParty: 3);
            Assert.IsFalse(hard.Approve);
            Assert.AreEqual(ReceptionReason.TooDangerous, hard.Reason);

            g.Policy = ReceptionPolicy.Trusting;
            Assert.IsTrue(g.ReviewWithoutBoss(new List<Adventurer> { ok1, ok2, Member("Veterano3", Rank.E) }, m, 2, requiredParty: 3).Approve,
                "trusting: a high estimate alone does not stop her");
        }

        static InviteContext Ctx(Adventurer candidate, params Adventurer[] party) => new InviteContext
        {
            Candidate = candidate, Inviter = party.Length > 0 ? party[0] : null, Party = party, PartyTarget = 3, CanAccept = true,
        };

        [Test]
        public void FreeFriendlyCandidateAccepts()
        {
            var c = Ctx(Member("Mara", cls: AdventurerClass.Healer), Member("Yo"));
            var a = GroupInviteRules.Decide(c, new Random(1));
            Assert.IsTrue(a.Accept);
            Assert.IsTrue(GroupInviteRules.Completes(c), "a healer in a group of warriors completes it");
        }

        [Test]
        public void RefusalsCarryTheirReason()
        {
            var yo = Member("Yo");
            var rng = new Random(1);

            var busy = Ctx(Member("A"), yo); busy.BusyReason = "dormir";
            var r = GroupInviteRules.Decide(busy, rng);
            Assert.AreEqual((false, InviteRefusal.Busy, "dormir"), (r.Accept, r.Refusal, r.BusyReason));

            var rank = Ctx(Member("A"), yo); rank.CanAccept = false;
            Assert.AreEqual(InviteRefusal.Rank, GroupInviteRules.Decide(rank, rng).Refusal);

            var full = Ctx(Member("A"), yo, Member("B"), Member("C"));
            Assert.AreEqual(InviteRefusal.Full, GroupInviteRules.Decide(full, rng).Refusal);

            var hungry = Ctx(Member("A"), yo); hungry.Candidate.Hunger = GroupInviteRules.HungryBelow - 1;
            Assert.AreEqual(InviteRefusal.Hungry, GroupInviteRules.Decide(hungry, rng).Refusal);

            var disliked = Ctx(Member("A"), yo); disliked.Inviter = null; disliked.BossRelation = GroupInviteRules.BossRelationMin;
            Assert.AreEqual(InviteRefusal.Disliked, GroupInviteRules.Decide(disliked, rng).Refusal);
            disliked.BossRelation = GroupInviteRules.BossRelationMin + 1;
            Assert.IsTrue(GroupInviteRules.Decide(disliked, rng).Accept);

            var same = Ctx(Member("A"), yo, Member("B"), Member("C")); same.PartyTarget = 4; same.WorstAffinity = 0; // no friend in the group
            Assert.AreEqual(InviteRefusal.Redundant, GroupInviteRules.Decide(same, rng).Refusal, "two warriors are already in");
        }

        [Test]
        public void FrictionRefusesUnlessTheRivalChangesItsMind()
        {
            int refused = 0, accepted = 0;
            var rng = new Random(7);
            for (int i = 0; i < 400; i++)
            {
                var c = Ctx(Member("A"), Member("Yo", cls: AdventurerClass.Healer));
                c.WorstAffinity = Guild.FrictionAffinity;
                if (GroupInviteRules.Decide(c, rng).Accept) accepted++; else refused++;
            }
            Assert.Greater(refused, accepted, "most rivals refuse");
            Assert.Greater(accepted, 0, "but a few change their mind (Guild.RivalJoins)");
        }
    }
}
