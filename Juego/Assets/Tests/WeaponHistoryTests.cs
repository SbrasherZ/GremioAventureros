using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class WeaponHistoryTests
    {
        [Test]
        public void RecordsKillsComputesEpithetsAndRoundTripsInSave83()
        {
            var w = WeaponGenerator.Generate(WeaponFamily.Sword, 1234);
            for (int i = 0; i < 12; i++) WeaponHistoryRules.RecordKill(w, isBoss: i == 0, finderName: "Aldo", origin: "Cueva Gris");
            Assert.AreEqual(12, w.History.Kills);
            Assert.AreEqual(1, w.History.BossKills);
            Assert.Greater(WeaponHistoryRules.SoulboundDamageFactor(w), 1f);
            Assert.Greater(WeaponHistoryRules.AppraisalValueMultiplier(w), 1f);
            Assert.IsNotEmpty(WeaponHistoryRules.Epithet(w));

            var g = new Guild();
            g.Storage.Add(w);
            var data = SaveFormat.Capture(g);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var g2 = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data)));
            Assert.AreEqual(12, g2.Storage[0].History.Kills);
            Assert.AreEqual("Aldo", g2.Storage[0].History.FinderName);
        }
    }
}
