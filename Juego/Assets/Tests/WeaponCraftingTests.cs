using System;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class WeaponCraftingTests
    {
        [Test]
        public void ForgesBrawlerGauntletsWithChronicleAndMaterials()
        {
            var g = new Guild { Day = 3, Copper = 500 };
            g.Stock["mineral_hierro"] = 5;
            g.Stock["carbon"] = 5;
            var w = WeaponCrafting.Forge(g, WeaponFamily.Gauntlets, Rarity.Common, new Random(42), useGuildStock: true);
            Assert.IsNotNull(w);
            Assert.AreEqual(WeaponFamily.Gauntlets, w.Family);
            Assert.AreEqual(Rarity.Common, w.Rarity);
            Assert.IsNotNull(w.History);
            Assert.AreEqual(3, w.History.ForgedDay);
            Assert.AreEqual(3, g.Stock["mineral_hierro"]);
        }

        [Test]
        public void SupportsAllEighteenWeaponFamilies()
        {
            Assert.AreEqual(18, WeaponCrafting.CraftableFamilies.Length);
            var g = new Guild { Day = 1, BossCopper = 5000 };
            var w = WeaponCrafting.Forge(g, WeaponFamily.Katana, Rarity.Uncommon, new Random(7), forceFromCopperOnly: true);
            Assert.IsNotNull(w);
            Assert.AreEqual(WeaponFamily.Katana, w.Family);
            Assert.AreEqual(Rarity.Uncommon, w.Rarity);
        }

        [Test]
        public void RejectsWhenInsufficientResources()
        {
            var g = new Guild { Day = 1, Copper = 10 };
            Assert.IsNull(WeaponCrafting.Forge(g, WeaponFamily.Gauntlets, Rarity.Common, new Random(1)));
        }
    }
}
