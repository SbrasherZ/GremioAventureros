using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class PartySynergyTests
    {
        [Test]
        public void RecognizesClassicTrinityAndArcaneConclave()
        {
            var tri = PartySynergyRules.Evaluate(new[] { AdventurerClass.Knight, AdventurerClass.Healer, AdventurerClass.Marksman });
            Assert.AreEqual(PartySynergyKind.ClassicTrinity, tri.Kind);
            Assert.Greater(tri.DamageFactor, 1f);
            Assert.Greater(tri.XpFactor, 1f);

            var arc = PartySynergyRules.Evaluate(new[] { AdventurerClass.Sorcerer, AdventurerClass.Warlock });
            Assert.AreEqual(PartySynergyKind.ArcaneConclave, arc.Kind);
            Assert.Greater(arc.CritBonus, 0f);
        }
    }
}
