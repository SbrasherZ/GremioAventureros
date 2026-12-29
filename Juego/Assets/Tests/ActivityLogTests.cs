using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class ActivityLogTests
    {
        [Test]
        public void CapPerTabDropsTheOldest()
        {
            var log = new ActivityLog();
            int total = ActivityLog.MaxEntriesPerTab + 5;
            for (int i = 0; i < total; i++)
                log.Add(LogTab.Adventures, 1, 6.0, "Aldric", $"entry {i}");

            Assert.AreEqual(ActivityLog.MaxEntriesPerTab, log.Count(LogTab.Adventures));
            var entries = log.Entries(LogTab.Adventures);
            Assert.AreEqual(ActivityLog.MaxEntriesPerTab, entries.Count);
            Assert.AreEqual($"entry {total - 1}", entries[0].Text, "newest entry should be first");
            Assert.AreEqual("entry 5", entries[entries.Count - 1].Text, "oldest five entries should be dropped");
        }

        [Test]
        public void QueryIsNewestFirstAndPreservesFields()
        {
            var log = new ActivityLog();
            log.Add(LogTab.Sales, 1, 8.5, null, "first");
            log.Add(LogTab.Sales, 1, 12.0, "Mira", "second");
            log.Add(LogTab.Sales, 2, 6.25, "Aldric", "third");

            var entries = log.Entries(LogTab.Sales);
            Assert.AreEqual(3, entries.Count);
            Assert.AreEqual((LogTab.Sales, 2, 6.25, "Aldric", "third"), (entries[0].Tab, entries[0].Day, entries[0].Hour, entries[0].Actor, entries[0].Text));
            Assert.AreEqual((LogTab.Sales, 1, 12.0, "Mira", "second"), (entries[1].Tab, entries[1].Day, entries[1].Hour, entries[1].Actor, entries[1].Text));
            Assert.AreEqual((LogTab.Sales, 1, 8.5, (string)null, "first"), (entries[2].Tab, entries[2].Day, entries[2].Hour, entries[2].Actor, entries[2].Text));
        }

        [Test]
        public void ActorFilterReturnsOnlyMatchingActorNewestFirst()
        {
            var log = new ActivityLog();
            log.Add(LogTab.Town, 1, 7.0, "Aldric", "bought plot");
            log.Add(LogTab.Town, 1, 8.0, null, "plot price changed");
            log.Add(LogTab.Town, 1, 9.0, "Mira", "started foundation");
            log.Add(LogTab.Town, 2, 6.0, "Aldric", "finished house");

            var aldric = log.Entries(LogTab.Town, "Aldric");
            Assert.AreEqual(2, aldric.Count);
            Assert.AreEqual("finished house", aldric[0].Text);
            Assert.AreEqual("bought plot", aldric[1].Text);

            var mira = log.Entries(LogTab.Town, "Mira");
            Assert.AreEqual(1, mira.Count);
            Assert.AreEqual("started foundation", mira[0].Text);

            Assert.AreEqual(0, log.Entries(LogTab.Town, "Tobias").Count);
            Assert.AreEqual(4, log.Entries(LogTab.Town).Count);
        }

        [Test]
        public void TabsAreIndependent()
        {
            var log = new ActivityLog();
            for (int i = 0; i < ActivityLog.MaxEntriesPerTab + 10; i++)
                log.Add(LogTab.Adventures, 1, 6.0, "Aldric", $"adv {i}");

            log.Add(LogTab.Town, 1, 10.0, "Mira", "town entry");
            log.Add(LogTab.Sales, 1, 11.0, null, "sales entry");

            Assert.AreEqual(ActivityLog.MaxEntriesPerTab, log.Count(LogTab.Adventures));
            Assert.AreEqual(1, log.Count(LogTab.Town));
            Assert.AreEqual(1, log.Count(LogTab.Sales));
            Assert.AreEqual(0, log.Count(LogTab.Needs));
            Assert.AreEqual(0, log.Count(LogTab.Social));
            Assert.AreEqual(0, log.Count(LogTab.Deaths));

            Assert.AreEqual("town entry", log.Entries(LogTab.Town)[0].Text);
            Assert.AreEqual("sales entry", log.Entries(LogTab.Sales)[0].Text);

            log.Clear();
            Assert.AreEqual(0, log.Count(LogTab.Adventures));
            Assert.AreEqual(0, log.Count(LogTab.Town));
            Assert.AreEqual(0, log.Count(LogTab.Sales));
        }

        [Test]
        public void ReplaceNameUpdatesActorAndWholeWordsOnly()
        {
            var log = new ActivityLog();
            log.Add(LogTab.Adventures, 1, 8.0, "Ana", "Ana salió a la mazmorra");
            log.Add(LogTab.Social, 1, 9.0, "Anabel", "Anabel charla con Ana y Mariana");
            log.Add(LogTab.Deaths, 1, 10.0, "Ana", "Ana: «hola», dice Ana_2");

            log.ReplaceName("Ana", "Lucía");

            var adv = log.Entries(LogTab.Adventures);
            Assert.AreEqual("Lucía", adv[0].Actor);
            Assert.AreEqual("Lucía salió a la mazmorra", adv[0].Text);

            var social = log.Entries(LogTab.Social);
            Assert.AreEqual("Anabel", social[0].Actor, "actor whose name only starts with oldName must not change");
            Assert.AreEqual("Anabel charla con Lucía y Mariana", social[0].Text, "substrings inside other words must stay untouched");

            var deaths = log.Entries(LogTab.Deaths);
            Assert.AreEqual("Lucía", deaths[0].Actor);
            Assert.AreEqual("Lucía: «hola», dice Ana_2", deaths[0].Text, "underscore-connected identifiers must not be partially replaced");

            Assert.AreEqual("Lucía", ActivityLog.ReplaceWholeWord("Ana", "Ana", "Lucía"));
            Assert.AreEqual("Banana", ActivityLog.ReplaceWholeWord("Banana", "Ana", "Lucía"));
            Assert.IsTrue(ActivityLog.ContainsWholeWord("Hola, Lucía!", "Lucía"));
            Assert.IsFalse(ActivityLog.ContainsWholeWord("Anabel llegó", "Ana"));
        }
    
        [Test]
        public void ScrubbingANameCleansMemoriesAndDeeds()
        {
            var g = new Guild();
            var ana = new Adventurer("Ana");
            g.Adventurers.Add(ana);
            ana.Memories.Add(MemoryKind.FriendDied, "Malo", null, 1, Feeling.Affection, 5).ToldTo.Add("Malo");
            g.Deeds.Add(new Deed { Text = "Malo venció al jefe; Malote miraba" });
            g.ScrubName("Malo", "Bueno");
            Assert.AreEqual(("Bueno", "Bueno"), (ana.Memories.Entries[0].Other, ana.Memories.Entries[0].ToldTo[0]));
            Assert.AreEqual("Bueno venció al jefe; Malote miraba", g.Deeds[0].Text);
            g.ScrubName("Bueno", null, "un aventurero");
            Assert.IsEmpty(ana.Memories.Entries);
            Assert.AreEqual("un aventurero venció al jefe; Malote miraba", g.Deeds[0].Text);
        }

        // An offensive name taken down was still told in the hall for two days, and read in the mailbox.
        [TestCase(null, "un aventurero")]
        [TestCase("Bueno", "Bueno")]
        public void ScrubbingANameCleansTheRumoursAndTheMailbox(string newName, string shown)
        {
            var g = new Guild { Copper = 1000, Day = 5 };
            var rude = new Adventurer("Malo") { ViewerId = "tw:1", Met = true };
            g.Adventurers.Add(rude);
            g.News.Add(g.Day, NewsKind.Injured, ("A", "Malo"), ("M", "La Cripta"));
            g.Letters.Add(new Letter { Id = 1, FromName = "Malo", ToName = "Malo", Subject = "Para Malo", Body = "Hola, Malo." });
            g.PendingReplies.Add(new PendingLetterReply { DeliverDay = 6, FromName = "Malo", Subject = "Re: Malo", Body = "Gracias. Malo", AdventurerName = "Malo" });
            g.ScrubName("Malo", newName, "un aventurero");
            Assert.AreEqual(shown, g.News.Facts[0].Slots["A"]);
            Assert.AreEqual((shown, $"Hola, {shown}."), (g.Letters[0].ToName, g.Letters[0].Body));
            Assert.AreEqual((shown, $"Gracias. {shown}", shown), (g.PendingReplies[0].FromName, g.PendingReplies[0].Body, g.PendingReplies[0].AdventurerName));
        }
    }
}
