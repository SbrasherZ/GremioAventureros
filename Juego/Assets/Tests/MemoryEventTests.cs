using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class MemoryEventTests
    {
        [Test]
        public void WonMissionRecordsMissionWonForEveryPartyMember()
        {
            var g = new Guild { Day = 4, Copper = 10000 };
            var a = new Adventurer("Ana", Rank.F) { MainHand = new Weapon { Damage = 100 } };
            var b = new Adventurer("Bram", Rank.F) { MainHand = new Weapon { Damage = 100 } };
            var m = new Mission("Cueva Oscura", Rank.E, true, 400);

            Outcome outcome = null;
            for (int seed = 0; seed < 100; seed++)
            {
                var probe = new Guild { Day = 4, Copper = 10000 };
                var pa = new Adventurer("Ana", Rank.F) { MainHand = new Weapon { Damage = 100 } };
                var pb = new Adventurer("Bram", Rank.F) { MainHand = new Weapon { Damage = 100 } };
                var o = probe.Resolve(new[] { pa, pb }, m, new Random(seed));
                if (o.Result == MissionResult.Success)
                {
                    outcome = g.Resolve(new[] { a, b }, m, new Random(seed));
                    break;
                }
            }

            Assert.IsNotNull(outcome);
            Assert.AreEqual(MissionResult.Success, outcome.Result);

            var memA = a.Memories.Entries.Single(x => x.Kind == MemoryKind.MissionWon);
            var memB = b.Memories.Entries.Single(x => x.Kind == MemoryKind.MissionWon);

            Assert.AreEqual(("Bram", "Cueva Oscura", 4, Feeling.Pride, MemoryWeights.MissionWonAboveRank),
                (memA.Other, memA.Place, memA.Day, memA.Feeling, memA.Weight));
            Assert.AreEqual(("Ana", "Cueva Oscura", 4, Feeling.Pride, MemoryWeights.MissionWonAboveRank),
                (memB.Other, memB.Place, memB.Day, memB.Feeling, memB.Weight));
        }

        [Test]
        public void DeathRecordsFriendDiedForFriendsAndPartner()
        {
            var g = new Guild { Day = 9 };
            var dead = new Adventurer("Aldric");
            var friend = new Adventurer("Mira");
            var partner = new Adventurer("Elena") { Gender = Gender.Female };
            var stranger = new Adventurer("Bram");
            g.Adventurers.AddRange(new[] { dead, friend, partner, stranger });

            g.SetAffinity(dead, friend, Guild.FriendAffinity);
            g.SetCouple(dead, partner);
            g.SetAffinity(dead, stranger, Guild.FriendAffinity - 1);

            g.Bury(dead);

            var friendMem = friend.Memories.Entries.Single();
            Assert.AreEqual((MemoryKind.FriendDied, "Aldric", (string)null, 9, Feeling.Affection, MemoryWeights.FriendDied),
                (friendMem.Kind, friendMem.Other, friendMem.Place, friendMem.Day, friendMem.Feeling, friendMem.Weight));

            var partnerMem = partner.Memories.Entries.Single();
            Assert.AreEqual((MemoryKind.FriendDied, "Aldric", (string)null, 9, Feeling.Affection, MemoryWeights.FriendDied),
                (partnerMem.Kind, partnerMem.Other, partnerMem.Place, partnerMem.Day, partnerMem.Feeling, partnerMem.Weight));

            Assert.IsEmpty(stranger.Memories.Entries);
        }

        [Test]
        public void ForgetRunsOnNewDay()
        {
            var g = new Guild();
            var a = new Adventurer("Ana");
            g.Adventurers.Add(a);

            var rng = new Random(1);
            g.Advance(0, rng, (r, d, n) => "Contrato"); // Day 1
            a.Memories.Add(MemoryKind.Chat, "Bram", null, g.Day, Feeling.Joy, MemoryWeights.Chat);
            a.Memories.Add(MemoryKind.NearDeath, "Bram", "Abismo", g.Day, Feeling.Fear, MemoryWeights.NearDeath);

            // Advance through days 2 and 3 (age < ForgetDaysWeight1 = 3).
            g.Advance(Guild.DaySeconds, rng, (r, d, n) => "Contrato"); // Day 2
            g.Advance(Guild.DaySeconds, rng, (r, d, n) => "Contrato"); // Day 3
            Assert.AreEqual(2, a.Memories.Entries.Count);

            // Day 4: age is 3 -> weight 1 memory is forgotten, weight 5 remains.
            g.Advance(Guild.DaySeconds, rng, (r, d, n) => "Contrato"); // Day 4
            Assert.AreEqual(1, a.Memories.Entries.Count);
            Assert.AreEqual(MemoryKind.NearDeath, a.Memories.Entries[0].Kind);
        }

        [Test]
        public void GossipCopiesMemoryToListener()
        {
            var g = new Guild { Day = 5 };
            var a = new Adventurer("Ana");
            var b = new Adventurer("Bram");
            g.Adventurers.AddRange(new[] { a, b });

            var lived = a.Memories.Add(MemoryKind.NearDeath, "Ciro", "Cueva", day: 4, Feeling.Fear, MemoryWeights.NearDeath);

            bool gossiped = false;
            for (int seed = 0; seed < 200; seed++)
            {
                var trial = new Guild { Day = 5 };
                var ta = new Adventurer("Ana");
                var tb = new Adventurer("Bram");
                trial.Adventurers.AddRange(new[] { ta, tb });
                trial.SetAffinity(ta, tb, 80); // high affinity favors positive/neutral tone
                var mem = ta.Memories.Add(MemoryKind.NearDeath, "Ciro", "Cueva", day: 4, Feeling.Fear, MemoryWeights.NearDeath);

                var (tone, _) = trial.ApplyChat(ta, tb, new Random(seed));
                if (trial.LastToldMemory != null)
                {
                    Assert.AreNotEqual(ChatTone.Negative, tone);
                    Assert.AreSame(mem, trial.LastToldMemory);
                    CollectionAssert.Contains(mem.ToldTo, "Bram");
                    var heard = tb.Memories.Entries.Single(m => m.HeardFrom == "Ana");
                    Assert.AreEqual((MemoryKind.NearDeath, "Ciro", "Cueva", 4, Feeling.Fear, 4),
                        (heard.Kind, heard.Other, heard.Place, heard.Day, heard.Feeling, heard.Weight));
                    gossiped = true;
                    break;
                }
            }
            Assert.IsTrue(gossiped, "expected at least one positive/neutral chat to trigger gossip");

            // Negative chat never gossips and resets LastToldMemory to null.
            g.SetAffinity(a, b, -100);
            bool sawNullOnNegative = false;
            for (int seed = 0; seed < 100; seed++)
            {
                var (tone, _) = g.ApplyChat(a, b, new Random(seed));
                if (tone == ChatTone.Negative)
                {
                    Assert.IsNull(g.LastToldMemory);
                    sawNullOnNegative = true;
                    break;
                }
            }
            Assert.IsTrue(sawNullOnNegative);
            Assert.IsFalse(b.Memories.Entries.Exists(m => m.HeardFrom == "Ana"));
            Assert.IsFalse(lived.ToldTo.Contains("Bram"));
        }
    }
}
