using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class ViewerTitlesTests
    {
        [Test]
        public void RanksViewersOnlyAndIdentifiesMvp()
        {
            var list = new[]
            {
                new Adventurer("NPC_High", Rank.A) { Level = 80, ViewerId = null },
                new Adventurer("V1", Rank.F) { Level = 5, Copper = 200, ViewerId = "u1" },
                new Adventurer("V2", Rank.E) { Level = 18, Copper = 50, ViewerId = "u2" },
            };
            var top = ViewerTitles.TopByLevel(list);
            Assert.AreEqual(2, top.Count);
            Assert.AreEqual("V2", top[0].Name);
            Assert.AreEqual("MVP", top[0].Badge);
            Assert.AreEqual("V1", ViewerTitles.Richest(list)?.Name);
        }

        [Test]
        public void ThePlayersOwnAdventurerIsNoViewer()
        {
            var list = new[] { new Adventurer("Yo", Rank.A) { Copper = 9000, ViewerId = Guild.PlayerViewerId }, new Adventurer("V1", Rank.F) { ViewerId = "u1" } };
            Assert.AreEqual(("V1", 1), (ViewerTitles.TopByLevel(list)[0].Name, ViewerTitles.TopByLevel(list).Count));
            Assert.AreEqual("V1", ViewerTitles.Richest(list)?.Name);
        }
    }
}
