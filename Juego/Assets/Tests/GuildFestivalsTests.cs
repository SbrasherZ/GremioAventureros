using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class GuildFestivalsTests
    {
        [Test]
        public void HostFeastRestoresNeedsRaisesHappinessAndGrantsBuff()
        {
            var g = new Guild { Day = 3, Copper = 500 };
            var a = new Adventurer("Lina") { Happiness = 50, Hunger = 10, Thirst = 10, StarvedToday = true };
            g.Adventurers.Add(a);
            Assert.IsTrue(GuildFestivals.HostFeast(g));
            Assert.AreEqual(250, g.Copper);
            Assert.AreEqual(68, a.Happiness);
            Assert.AreEqual(NeedsTuning.Full, a.Hunger);
            Assert.IsFalse(a.StarvedToday);
            Assert.IsTrue(GuildFestivals.FeastActive(g));
        }
    }
}
