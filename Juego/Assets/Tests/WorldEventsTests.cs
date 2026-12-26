using System;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class WorldEventsTests
    {
        [Test]
        public void RollsAndExpiresWorldEvents()
        {
            var g = new Guild { Day = 1 };
            var rng = new Random(123);
            for (int i = 0; i < 40 && g.ActiveWorldEvent == WorldEventKind.None; i++)
                WorldEventRules.AdvanceDawn(g, rng);
            Assert.AreNotEqual(WorldEventKind.None, g.ActiveWorldEvent);
            Assert.IsNotEmpty(WorldEventRules.Name(g.ActiveWorldEvent));
            g.Day = g.WorldEventUntilDay + 1;
            WorldEventRules.AdvanceDawn(g, null);
            Assert.AreEqual(WorldEventKind.None, g.ActiveWorldEvent);
        }
    }
}
