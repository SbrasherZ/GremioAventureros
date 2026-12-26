using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class DungeonModifiersTests
    {
        [Test]
        public void BloodMoonAlwaysIncludesBloodFrenzy()
        {
            var mods = DungeonModifierRules.Roll(42, Rank.F, bloodMoon: true);
            Assert.Contains(DungeonModifier.BloodFrenzy, mods);
            Assert.Greater(DungeonModifierRules.XpMultiplier(mods), 1f);
            Assert.Greater(DungeonModifierRules.EnemyDamageMultiplier(mods), 1f);
        }

        [Test]
        public void PlanPopulatesModifiersDeterministically()
        {
            var m = new Mission("Cueva de prueba", Rank.D, true, 500, 1.0);
            var p = PartyProfile.Of(null);
            var p1 = DungeonDirector.Plan(m, p, 999);
            var p2 = DungeonDirector.Plan(m, p, 999);
            Assert.AreEqual(2, p1.Modifiers.Count);
            Assert.AreEqual(p1.Modifiers[0], p2.Modifiers[0]);
            Assert.AreEqual(p1.Modifiers[1], p2.Modifiers[1]);
        }

        [Test]
        public void CommonChestIsNeverAMimic()
        {
            for (int i = 0; i < 100; i++)
                Assert.IsFalse(DungeonModifierRules.RollMimic(i, Rarity.Common));
        }
    }
}
