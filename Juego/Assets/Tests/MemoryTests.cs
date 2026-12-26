using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class MemoryTests
    {
        [Test]
        public void Add_MergesFirstHandByKindOtherPlaceAndTracksCountDayAndMaxWeight()
        {
            var book = new MemoryBook();
            var first = book.Add(MemoryKind.MissionWon, "Luis", "Cueva Humeda", day: 2, Feeling.Pride, weight: 2);
            var second = book.Add(MemoryKind.MissionWon, "Luis", "Cueva Humeda", day: 7, Feeling.Pride, weight: 4);
            // Adding an older day later keeps the latest day and highest weight.
            var third = book.Add(MemoryKind.MissionWon, "Luis", "Cueva Humeda", day: 4, Feeling.Pride, weight: 3);

            Assert.AreSame(first, second);
            Assert.AreSame(first, third);
            Assert.AreEqual(1, book.Entries.Count);
            Assert.AreEqual(3, first.Count);
            Assert.AreEqual(7, first.Day);
            Assert.AreEqual(4, first.Weight);
            Assert.IsNull(first.HeardFrom);

            // Different place, other, or kind creates separate memories.
            book.Add(MemoryKind.MissionWon, "Luis", "Bosque", day: 8, Feeling.Pride, weight: 2);
            book.Add(MemoryKind.MissionWon, "Ana", "Cueva Humeda", day: 8, Feeling.Pride, weight: 2);
            book.Add(MemoryKind.NearDeath, "Luis", "Cueva Humeda", day: 8, Feeling.Fear, weight: 5);
            Assert.AreEqual(4, book.Entries.Count);
        }

        [Test]
        public void Forget_ExpiresByWeightAndNeverForgetsWeight5()
        {
            var book = new MemoryBook();
            var w1 = book.Add(MemoryKind.Chat, "A", null, day: 1, Feeling.Joy, weight: 1);
            var w2 = book.Add(MemoryKind.Chat, "B", null, day: 1, Feeling.Joy, weight: 2);
            var w3 = book.Add(MemoryKind.Chat, "C", null, day: 1, Feeling.Joy, weight: 3);
            var w4 = book.Add(MemoryKind.Chat, "D", null, day: 1, Feeling.Joy, weight: 4);
            var w5 = book.Add(MemoryKind.NearDeath, "E", "Cripta", day: 1, Feeling.Fear, weight: 5);

            book.Forget(today: 3);
            Assert.AreEqual(5, book.Entries.Count);

            book.Forget(today: 4); // age 3 -> weight 1 forgotten
            CollectionAssert.AreEquivalent(new[] { w2, w3, w4, w5 }, book.Entries);

            book.Forget(today: 8); // age 7 -> weight 2 forgotten
            CollectionAssert.AreEquivalent(new[] { w3, w4, w5 }, book.Entries);

            book.Forget(today: 22); // age 21 -> weight 3 forgotten
            CollectionAssert.AreEquivalent(new[] { w4, w5 }, book.Entries);

            book.Forget(today: 61); // age 60 -> weight 4 forgotten
            CollectionAssert.AreEqual(new[] { w5 }, book.Entries);

            book.Forget(today: 10000);
            CollectionAssert.AreEqual(new[] { w5 }, book.Entries);
        }

        [Test]
        public void CapOf500_DropsLowestScore()
        {
            var book = new MemoryBook();
            var weakest = book.Add(MemoryKind.Chat, "Olvidable", null, day: 1, Feeling.Joy, weight: 1);
            var oldStrong = book.Add(MemoryKind.NearDeath, "ViejoFuerte", "Cueva", day: 1, Feeling.Fear, weight: 5);

            for (int i = 0; i < MemoryBook.MaxMemories - 1; i++)
                book.Add(MemoryKind.MissionWon, $"Heroe{i}", null, day: 100, Feeling.Pride, weight: 5);

            Assert.AreEqual(MemoryBook.MaxMemories, book.Entries.Count);
            Assert.IsFalse(book.Entries.Contains(weakest));
            // On day 100, oldStrong has score 5 * (1 / 100) = 0.05 < 5.0 of recent ones, so adding one more drops oldStrong next.
            book.Add(MemoryKind.MissionWon, "Ultimo", null, day: 100, Feeling.Pride, weight: 5);
            Assert.AreEqual(MemoryBook.MaxMemories, book.Entries.Count);
            Assert.IsFalse(book.Entries.Contains(oldStrong));
        }

        [Test]
        public void Pick_SkipsToldToAndFavoursWeightAndRecency()
        {
            var book = new MemoryBook();
            var m1 = book.Add(MemoryKind.MissionWon, "Luis", "Cueva", day: 10, Feeling.Pride, weight: 4);
            var m2 = book.Add(MemoryKind.GoodSale, "Marta", null, day: 10, Feeling.Joy, weight: 2);
            var rng = new Random(42);

            book.MarkTold(m1, "Ana");
            for (int i = 0; i < 10; i++)
                Assert.AreSame(m2, book.Pick("Ana", today: 10, rng));

            book.MarkTold(m2, "Ana");
            Assert.IsNull(book.Pick("Ana", today: 10, rng));

            // Another listener has not heard either memory yet.
            int m1Picks = 0;
            for (int i = 0; i < 200; i++)
                if (book.Pick("Pedro", today: 10, rng) == m1) m1Picks++;
            Assert.Greater(m1Picks, 100, "higher weight memory should be picked more often");
        }

        [Test]
        public void HearFrom_StoresSecondHandCopyAndNeverDuplicatesSameGossip()
        {
            var book = new MemoryBook();
            var lived = new Memory
            {
                Kind = MemoryKind.NearDeath,
                Other = "Ana",
                Place = "Cueva",
                Day = 5,
                Feeling = Feeling.Fear,
                Weight = 5,
            };

            var gossip = book.HearFrom(lived, "Luis", new Random(7));
            Assert.IsNotNull(gossip);
            Assert.AreEqual(1, book.Entries.Count);
            Assert.AreEqual("Luis", gossip.HeardFrom);
            Assert.AreEqual(4, gossip.Weight);
            Assert.AreEqual(MemoryKind.NearDeath, gossip.Kind);
            Assert.AreEqual("Ana", gossip.Other);
            Assert.AreEqual("Cueva", gossip.Place);

            // Second teller telling the same gossip does not store another copy.
            var duplicate = book.HearFrom(lived, "Marta", new Random(8));
            Assert.IsNull(duplicate);
            Assert.AreEqual(1, book.Entries.Count);

            // Weight 1 stays at least 1, and exaggeration triggers around GossipExaggerationChance.
            var weak = new Memory { Kind = MemoryKind.Chat, Other = "B", Day = 1, Feeling = Feeling.Joy, Weight = 1 };
            int exaggeratedCount = 0;
            var rng = new Random(123);
            for (int i = 0; i < 200; i++)
            {
                var b = new MemoryBook();
                var copy = b.HearFrom(weak, "Luis", rng);
                Assert.AreEqual(1, copy.Weight);
                if (copy.Exaggerated) exaggeratedCount++;
            }
            Assert.Greater(exaggeratedCount, 30);
            Assert.Less(exaggeratedCount, 90);
        }

        [Test]
        public void WithBoss_FiltersOnlyBossMemories()
        {
            var book = new MemoryBook();
            var outing = book.Add(MemoryKind.OutingWithBoss, MemoryBook.BossId, "Ruinas", day: 3, Feeling.Affection, weight: 4);
            book.Add(MemoryKind.MissionWon, "Ana", "Ruinas", day: 4, Feeling.Pride, weight: 3);
            var refused = book.Add(MemoryKind.RefusedByBoss, MemoryBook.BossId, null, day: 5, Feeling.Grudge, weight: 2);

            var bossMemories = book.WithBoss();
            CollectionAssert.AreEquivalent(new[] { outing, refused }, bossMemories);
        }

        [Test]
        public void SaveRoundTrip_KeepsMemoriesAndOldVersionLoadsEmptyBooks()
        {
            var g = new Guild();
            var ana = new Adventurer("Ana");
            var firstHand = ana.Memories.Add(MemoryKind.MissionWon, "Luis", "Cueva", day: 4, Feeling.Pride, weight: 3);
            ana.Memories.Add(MemoryKind.MissionWon, "Luis", "Cueva", day: 6, Feeling.Pride, weight: 4);
            ana.Memories.MarkTold(firstHand, "Marta");

            var source = new Memory
            {
                Kind = MemoryKind.NearDeath,
                Other = MemoryBook.BossId,
                Place = "Abismo",
                Day = 7,
                Feeling = Feeling.Fear,
                Weight = 5,
                Count = 1,
            };
            var secondHand = ana.Memories.HearFrom(source, "Luis", new Random(1));
            secondHand.Exaggerated = true;
            g.Adventurers.Add(ana);

            var data = SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)));
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var loaded = SaveFormat.Restore(data);

            var loadedMemories = loaded.Adventurers[0].Memories.Entries;
            Assert.AreEqual(2, loadedMemories.Count);

            var m0 = loadedMemories[0];
            Assert.AreEqual((MemoryKind.MissionWon, "Luis", "Cueva", 6, Feeling.Pride, 4, 2, (string)null, false),
                (m0.Kind, m0.Other, m0.Place, m0.Day, m0.Feeling, m0.Weight, m0.Count, m0.HeardFrom, m0.Exaggerated));
            CollectionAssert.AreEqual(new[] { "Marta" }, m0.ToldTo);

            var m1 = loadedMemories[1];
            Assert.AreEqual((MemoryKind.NearDeath, MemoryBook.BossId, "Abismo", 7, Feeling.Fear, 4, 1, "Luis", true),
                (m1.Kind, m1.Other, m1.Place, m1.Day, m1.Feeling, m1.Weight, m1.Count, m1.HeardFrom, m1.Exaggerated));
            CollectionAssert.IsEmpty(m1.ToldTo);

            // Older save version loads empty memory books.
            const string v31 = "{\"Version\":31,\"Adventurers\":[{\"Name\":\"Ana\"}]}";
            var old = SaveFormat.Restore(SaveFormat.Read(v31));
            Assert.IsNotNull(old.Adventurers[0].Memories);
            Assert.IsEmpty(old.Adventurers[0].Memories.Entries);
        }
    }
}
