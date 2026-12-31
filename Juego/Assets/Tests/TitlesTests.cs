using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class TitlesTests
    {
        [Test]
        public void UnlocksAndRoundTripsTitlesInSave84()
        {
            var g = new Guild { Day = 2, Copper = 12000, DungeonsCompleted = 2, Reputation = 30 };
            g.Bestiary.RecordKill(Species.HobgoblinChief, false, true, 2);
            var unlocked = TitleCatalog.EvaluateUnlocks(g);
            Assert.Contains(TitleId.BossSlayer, unlocked);
            Assert.Contains(TitleId.WealthyMerchant, unlocked);
            g.EquippedTitle = TitleId.BossSlayer;
            g.BossPath = ClassPath.WarriorTechnique;

            var data = SaveFormat.Capture(g);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var g2 = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data)));
            Assert.AreEqual(TitleId.BossSlayer, g2.EquippedTitle);
            Assert.AreEqual(ClassPath.WarriorTechnique, g2.BossPath);
            Assert.Contains(TitleId.WealthyMerchant, g2.UnlockedTitles);
        }

        // «Que haya 10 casas o locales»: ten plots sold with nothing on them were enough.
        [Test]
        public void TenBarePlotsAreNotTenHouses()
        {
            var g = new Guild();
            for (int i = 0; i < 10; i++) g.Homes.Add(new Home { Plot = i });
            Assert.IsFalse(TitleCatalog.EvaluateUnlocks(g).Contains(TitleId.Landlord));
            for (int i = 0; i < 10; i++) if (i % 2 == 0) g.Homes[i].Stage = HomeStage.Cottage; else g.Homes[i].IsShop = true;
            Assert.IsTrue(TitleCatalog.EvaluateUnlocks(g).Contains(TitleId.Landlord));
        }
    }
}
