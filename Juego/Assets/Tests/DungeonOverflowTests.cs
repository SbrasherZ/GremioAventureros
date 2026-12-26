using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class DungeonOverflowTests
    {
        [Test]
        public void PressureTriggersOverflowAndCanBeInterceptedOrSavedInV85()
        {
            var g = new Guild { Day = 1, Copper = 1000, OverflowPressure = 95 };
            g.Board.Add(new Mission("Cueva Profunda", Rank.D, true, 500) { PostedDay = 1 });
            DungeonOverflowRules.AdvanceDawn(g);
            Assert.IsTrue(g.OverflowActive);

            var data = SaveFormat.Capture(g);
            Assert.AreEqual(85, data.Version);
            var g2 = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data)));
            Assert.IsTrue(g2.OverflowActive);

            int repBefore = g2.Reputation;
            Assert.IsTrue(DungeonOverflowRules.Intercept(g2));
            Assert.IsFalse(g2.OverflowActive);
            Assert.AreEqual(0, g2.OverflowPressure);
            Assert.Greater(g2.Reputation, repBefore);
        }
    }
}
