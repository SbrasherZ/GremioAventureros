using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class BestiaryTests
    {
        [Test]
        public void TracksKillsAndUnlocksTiersAndBonuses()
        {
            var book = new BestiaryBook();
            Assert.AreEqual(0f, book.DamageBonusFor(Species.Goblin));
            Assert.IsFalse(book.WeaknessRevealed(Species.Goblin));

            for (int i = 0; i < BestiaryTuning.StudiedKills; i++)
                book.RecordKill(Species.Goblin, elite: i == 0, boss: false, day: 2);

            Assert.AreEqual(BestiaryTier.Studied, book.Get(Species.Goblin).Tier);
            Assert.IsTrue(book.WeaknessRevealed(Species.Goblin));
            Assert.AreEqual(BestiaryTuning.StudiedDamageBonus, book.DamageBonusFor(Species.Goblin));
            Assert.AreEqual(1, book.Get(Species.Goblin).EliteKills);

            for (int i = 0; i < BestiaryTuning.MasterKills; i++)
                book.RecordKill(Species.Goblin, elite: false, boss: false, day: 5);

            Assert.AreEqual(BestiaryTier.Master, book.Get(Species.Goblin).Tier);
            Assert.AreEqual(BestiaryTuning.MasterDamageBonus, book.DamageBonusFor(Species.Goblin));
        }

        [Test]
        public void SavesAndRestoresInSaveFormat82()
        {
            var g = new Guild();
            g.Bestiary.RecordKill(Species.Wolf, elite: true, boss: false, day: 3);
            g.Bestiary.RecordKill(Species.HobgoblinChief, elite: false, boss: true, day: 4);
            var data = SaveFormat.Capture(g);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var json = SaveFormat.Write(data);
            var loaded = SaveFormat.Read(json);
            var g2 = SaveFormat.Restore(loaded);
            Assert.AreEqual(1, g2.Bestiary.Get(Species.Wolf).Kills);
            Assert.AreEqual(1, g2.Bestiary.Get(Species.HobgoblinChief).BossKills);
        }
    }
}
