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
    }
}
