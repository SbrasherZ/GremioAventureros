using System;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class EnchantingTests
    {
        [Test]
        public void FirstTemperAlwaysSucceedsAndElementInfuses()
        {
            var w = WeaponGenerator.Generate(WeaponFamily.Katana, 77);
            int copper = 2000;
            Assert.AreEqual(EnchantResult.Success, EnchantRules.TryTemper(w, ref copper, new Random(1)));
            Assert.AreEqual(1, w.History.TemperLevel);
            Assert.Greater(WeaponHistoryRules.TemperDamageFactor(w), 1f);

            Assert.AreEqual(EnchantResult.Success, EnchantRules.InfuseElement(w, Element.Fire, ref copper));
            Assert.AreEqual(Element.Fire, w.History.EnchantmentElement);
            Assert.Less(copper, 2000);
        }

        [Test]
        public void RejectsWhenNotEnoughCopper()
        {
            var w = WeaponGenerator.Generate(WeaponFamily.Dagger, 5);
            int copper = 10;
            Assert.AreEqual(EnchantResult.NotEnoughCopper, EnchantRules.TryTemper(w, ref copper, new Random(1)));
            Assert.AreEqual(10, copper);
        }
    }
}
