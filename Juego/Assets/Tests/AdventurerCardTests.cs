using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class AdventurerCardTests
    {
        [Test]
        public void BuildsCardWithGuildStatsAndWeaponEpithet()
        {
            var g = new Guild { Name = "Alba Dorada", DungeonsCompleted = 4 };
            var w = WeaponGenerator.Generate(WeaponFamily.Katana, 99);
            WeaponHistoryRules.RecordKill(w, isBoss: true);
            var item = GearItem.OfWeapon(w);
            g.PlayerGear.TryAddToBackpack(item);
            g.PlayerGear.Equip(System.Array.IndexOf(g.PlayerGear.Backpack, item));
            g.Bestiary.RecordKill(Species.Slime, false, false, 1);

            var card = AdventurerCardBuilder.Build(g, "Katana Lunar", "Cazador de Slimes");
            Assert.AreEqual("Alba Dorada", card.GuildName);
            Assert.AreEqual(4, card.DungeonsCompleted);
            Assert.AreEqual(1, card.BestiaryKills);
            Assert.IsNotEmpty(card.WeaponEpithet);
        }
    }
}
