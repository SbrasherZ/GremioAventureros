using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class EliteAffixesTests
    {
        [Test]
        public void NonEliteGetsNoAffixes()
        {
            var a = EliteAffixRules.Roll(123, Rank.D, EliteKind.None);
            Assert.AreEqual(0, a.Length);
            Assert.AreEqual(1f, EliteAffixRules.XpMultiplier(a));
        }

        [Test]
        public void EliteRollsDeterministicAffixesScaledByRank()
        {
            var f = EliteAffixRules.Roll(42, Rank.F, EliteKind.Swift);
            var f2 = EliteAffixRules.Roll(42, Rank.F, EliteKind.Swift);
            Assert.AreEqual(1, f.Length);
            Assert.AreEqual(f[0], f2[0]);

            var d = EliteAffixRules.Roll(42, Rank.D, EliteKind.Armoured);
            Assert.AreEqual(2, d.Length);
            Assert.AreNotEqual(d[0], d[1]);
            Assert.Greater(EliteAffixRules.XpMultiplier(d), EliteAffixRules.XpMultiplier(f));
            Assert.Greater(EliteAffixRules.CopperMultiplier(d), 1f);
            Assert.IsNotEmpty(EliteAffixRules.Label(d[0]));
        }
    }
}
