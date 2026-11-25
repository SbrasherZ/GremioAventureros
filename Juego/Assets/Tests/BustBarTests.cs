using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class BustBarTests
    {
        [Test]
        public void OldBarKeepsTheSameBust()
        {
            Assert.AreEqual(0, BustBar.FromOldBar(0));    // Bust_Small
            Assert.AreEqual(7, BustBar.FromOldBar(50));   // the rest body
            Assert.AreEqual(74, BustBar.FromOldBar(100)); // the v9 Bust_Big, now below the new maximum
            Assert.AreEqual(BustBar.RestMm, BustBar.Mm(BustBar.FromOldBar(50)), 0.6f);
            Assert.AreEqual(BustBar.V9Mm, BustBar.Mm(BustBar.FromOldBar(100)), 0.6f);
        }

        [Test]
        public void TorsoPieceFollowsTheBar()
        {
            Assert.AreEqual(BustBar.ClosedPlate, BustBar.TorsoPiece(0, false));
            Assert.AreEqual(BustBar.ClosedPlate, BustBar.TorsoPiece(35, false));
            Assert.AreEqual(BustBar.HalfCup, BustBar.TorsoPiece(36, false));
            Assert.AreEqual(BustBar.HalfCup, BustBar.TorsoPiece(69, false));
            Assert.AreEqual(BustBar.Corset, BustBar.TorsoPiece(70, false));
            Assert.AreEqual(BustBar.Corset, BustBar.TorsoPiece(100, false));
        }

        [Test]
        public void BindingAlwaysTakesTheClosedPlate()
        {
            foreach (int bar in new[] { 0, 35, 36, 69, 70, 100 })
                Assert.AreEqual(BustBar.ClosedPlate, BustBar.TorsoPiece(bar, true), "bar " + bar);
        }

        [Test]
        public void Version42FemaleLookIsConvertedOthersAreNot()
        {
            const string look = "\"PlayerLook\":[{\"Id\":\"chest\",\"Value\":50},{\"Id\":\"waist\",\"Value\":50}]";
            var her = SaveFormat.Restore(SaveFormat.Read("{\"Version\":42,\"PlayerName\":\"Ana\",\"PlayerFemale\":true," + look + "}"));
            Assert.AreEqual(7, her.PlayerLook.Get("chest"));
            Assert.AreEqual(50, her.PlayerLook.Get("waist"));
            var him = SaveFormat.Restore(SaveFormat.Read("{\"Version\":42,\"PlayerName\":\"Leo\",\"PlayerFemale\":false," + look + "}"));
            Assert.AreEqual(50, him.PlayerLook.Get("chest"));
            var now = SaveFormat.Restore(SaveFormat.Read("{\"Version\":43,\"PlayerName\":\"Ana\",\"PlayerFemale\":true," + look + "}"));
            Assert.AreEqual(50, now.PlayerLook.Get("chest"));
        }
    }
}
