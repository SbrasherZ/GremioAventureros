using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class KnockTests
    {
        [Test]
        public void Regard_SumsBossFeelingsAndSubtractsGrudges()
        {
            Assert.AreEqual(0, DoorKnock.Regard(null));

            var a = new Adventurer("Ana");
            Assert.AreEqual(0, DoorKnock.Regard(a));

            a.Memories.Add(MemoryKind.OutingWithBoss, Memory.BossId, "Cueva", day: 1, Feeling.Pride, weight: 3);
            a.Memories.Add(MemoryKind.GoodSale, Memory.BossId, null, day: 1, Feeling.Affection, weight: 4);
            a.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, day: 1, Feeling.Joy, weight: 2);
            // Non-boss memory is ignored.
            a.Memories.Add(MemoryKind.MissionWon, "Luis", "Cueva", day: 1, Feeling.Pride, weight: 5);
            Assert.AreEqual(9, DoorKnock.Regard(a));

            a.Memories.Add(MemoryKind.RefusedByBoss, Memory.BossId, null, day: 2, Feeling.Grudge, weight: 2);
            a.Memories.Add(MemoryKind.NearDeath, Memory.BossId, "Abismo", day: 2, Feeling.Fear, weight: 3);
            a.Memories.Add(MemoryKind.MissionLost, Memory.BossId, "Abismo", day: 2, Feeling.Shame, weight: 1);
            Assert.AreEqual(3, DoorKnock.Regard(a));

            a.Grudges = 2;
            Assert.AreEqual(3 - 2 * DoorKnock.GrudgeRegard, DoorKnock.Regard(a));
        }

        [Test]
        public void TheLastVisitIsTheOneThatCounts()
        {
            var a = new Adventurer("Ana");
            DoorKnock.RememberVisit(a, KnockAnswer.SleepyRefused, 1, "Casa");
            Assert.AreEqual(-DoorKnock.VisitWeight, DoorKnock.Regard(a));
            DoorKnock.RememberVisit(a, KnockAnswer.Neutral, 2, "Casa");
            Assert.AreEqual(DoorKnock.VisitWeight, DoorKnock.Regard(a));
            DoorKnock.RememberVisit(a, KnockAnswer.Nobody, 3, "Casa");
            Assert.AreEqual(DoorKnock.VisitWeight, DoorKnock.Regard(a), "nobody home: nothing to remember");
            DoorKnock.RememberVisit(a, KnockAnswer.Refused, 4, "Casa");
            Assert.AreEqual(-DoorKnock.VisitWeight, DoorKnock.Regard(a));
        }

        [Test]
        public void Answer_CoversAllBranches()
        {
            var owner = new Adventurer("Ana");
            var owned = new Home { Owner = owner, Stage = HomeStage.Cottage };
            var unowned = new Home { Owner = null, Stage = HomeStage.Cottage };
            var forSale = new Home { Owner = owner, Stage = HomeStage.Cottage, ForSale = true };

            Assert.AreEqual(KnockAnswer.NoKnock, DoorKnock.Answer(unowned, ownerAround: true, asleep: false, regard: 0, knockedToday: false));
            Assert.AreEqual(KnockAnswer.NoKnock, DoorKnock.Answer(forSale, ownerAround: true, asleep: false, regard: 0, knockedToday: false));

            Assert.AreEqual(KnockAnswer.Nobody, DoorKnock.Answer(owned, ownerAround: false, asleep: false, regard: 20, knockedToday: false));

            Assert.AreEqual(KnockAnswer.SleepyOpen, DoorKnock.Answer(owned, ownerAround: true, asleep: true, regard: DoorKnock.FriendRegard, knockedToday: false));
            Assert.AreEqual(KnockAnswer.SleepyRefused, DoorKnock.Answer(owned, ownerAround: true, asleep: true, regard: DoorKnock.FriendRegard - 1, knockedToday: false));

            Assert.AreEqual(KnockAnswer.Welcome, DoorKnock.Answer(owned, ownerAround: true, asleep: false, regard: DoorKnock.FriendRegard, knockedToday: false));
            Assert.AreEqual(KnockAnswer.Welcome, DoorKnock.Answer(owned, ownerAround: true, asleep: false, regard: DoorKnock.FriendRegard + 5, knockedToday: true));

            Assert.AreEqual(KnockAnswer.Refused, DoorKnock.Answer(owned, ownerAround: true, asleep: false, regard: DoorKnock.RivalRegard, knockedToday: false));
            Assert.AreEqual(KnockAnswer.Refused, DoorKnock.Answer(owned, ownerAround: true, asleep: false, regard: DoorKnock.RivalRegard - 5, knockedToday: true));

            Assert.AreEqual(KnockAnswer.Neutral, DoorKnock.Answer(owned, ownerAround: true, asleep: false, regard: 0, knockedToday: false));
            Assert.AreEqual(KnockAnswer.AlreadyTalked, DoorKnock.Answer(owned, ownerAround: true, asleep: false, regard: 0, knockedToday: true));
        }

        [Test]
        public void Opens_TrueOnlyForOpeningAnswers()
        {
            Assert.IsTrue(DoorKnock.Opens(KnockAnswer.NoKnock));
            Assert.IsTrue(DoorKnock.Opens(KnockAnswer.Welcome));
            Assert.IsTrue(DoorKnock.Opens(KnockAnswer.Neutral));
            Assert.IsTrue(DoorKnock.Opens(KnockAnswer.SleepyOpen));

            Assert.IsFalse(DoorKnock.Opens(KnockAnswer.Nobody));
            Assert.IsFalse(DoorKnock.Opens(KnockAnswer.AlreadyTalked));
            Assert.IsFalse(DoorKnock.Opens(KnockAnswer.Refused));
            Assert.IsFalse(DoorKnock.Opens(KnockAnswer.SleepyRefused));
        }

        [Test]
        public void RememberVisit_AddsBossVisitWithExpectedFeelingAndSkipsNoKnockAndNobody()
        {
            var a = new Adventurer("Ana");
            DoorKnock.RememberVisit(a, KnockAnswer.NoKnock, day: 1, place: null);
            DoorKnock.RememberVisit(a, KnockAnswer.Nobody, day: 1, place: null);
            Assert.IsEmpty(a.Memories.Entries);

            foreach (var k in new[] { KnockAnswer.Welcome, KnockAnswer.Neutral, KnockAnswer.SleepyOpen })
            {
                var friend = new Adventurer("Amigo");
                DoorKnock.RememberVisit(friend, k, day: 3, place: "Parcela 1");
                Assert.AreEqual(1, friend.Memories.Entries.Count);
                var m = friend.Memories.Entries[0];
                Assert.AreEqual((MemoryKind.BossVisit, Memory.BossId, "Parcela 1", 3, Feeling.Affection, DoorKnock.VisitWeight),
                    (m.Kind, m.Other, m.Place, m.Day, m.Feeling, m.Weight));
            }

            foreach (var k in new[] { KnockAnswer.Refused, KnockAnswer.SleepyRefused, KnockAnswer.AlreadyTalked })
            {
                var rival = new Adventurer("Rival");
                DoorKnock.RememberVisit(rival, k, day: 4, place: null);
                Assert.AreEqual(1, rival.Memories.Entries.Count);
                var m = rival.Memories.Entries[0];
                Assert.AreEqual((MemoryKind.BossVisit, Memory.BossId, (string)null, 4, Feeling.Grudge, DoorKnock.VisitWeight),
                    (m.Kind, m.Other, m.Place, m.Day, m.Feeling, m.Weight));
            }
        }
    }
}
