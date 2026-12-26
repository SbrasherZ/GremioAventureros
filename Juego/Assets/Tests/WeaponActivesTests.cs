using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class WeaponActivesTests
    {
        [Test]
        public void ResolvesAllFourWeaponActiveUltimatesAndCooldown()
        {
            for (int i = 0; i < 4; i++)
            {
                var w = new Weapon { Active = i };
                var spec = WeaponActiveRules.ForWeapon(w);
                Assert.IsTrue(spec.HasValue);
                Assert.Greater(spec.Value.DamageFactor, 1f);
                Assert.Greater(spec.Value.Radius, 0f);
                Assert.IsNotEmpty(WeaponActiveRules.Callout(i));
            }

            var cd = new WeaponActiveState();
            Assert.IsTrue(cd.Ready);
            cd.Trigger();
            Assert.IsFalse(cd.Ready);
            cd.Tick(WeaponActiveTuning.CooldownSeconds + 0.1f);
            Assert.IsTrue(cd.Ready);
        }
    }
}
