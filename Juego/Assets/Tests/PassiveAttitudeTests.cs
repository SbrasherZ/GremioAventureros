using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class PassiveAttitudeTests
    {
        [Test]
        public void BossesStayIdleAndNeverSleep()
        {
            var rng = new Random(42);
            for (int i = 0; i < 50; i++)
                Assert.AreEqual(PassiveAttitudeKind.Idle, PassiveAttitudeRules.Pick(Species.Goblin, isBandit: false, isBoss: true, hasNearbyMate: true, rng));
        }

        [Test]
        public void SlimesNeverChatterOrSleep()
        {
            var rng = new Random(7);
            for (int i = 0; i < 50; i++)
            {
                var k = PassiveAttitudeRules.Pick(Species.Slime, isBandit: false, isBoss: false, hasNearbyMate: true, rng);
                Assert.IsTrue(k == PassiveAttitudeKind.Eat || k == PassiveAttitudeKind.Idle, $"Unexpected slime attitude: {k}");
            }
        }

        [Test]
        public void SleepAndDistractedAttitudesReduceDetectionFactors()
        {
            Assert.Less(PassiveAttitudeRules.SightFactor(PassiveAttitudeKind.Sleep), PassiveAttitudeRules.SightFactor(PassiveAttitudeKind.Eat));
            Assert.Less(PassiveAttitudeRules.SightFactor(PassiveAttitudeKind.Eat), 1f);
            Assert.Less(PassiveAttitudeRules.SightFactor(PassiveAttitudeKind.Chatter), 1f);
            Assert.AreEqual(1f, PassiveAttitudeRules.SightFactor(PassiveAttitudeKind.Patrol));
            Assert.Less(PassiveAttitudeRules.HearingFactor(PassiveAttitudeKind.Sleep), 1f);
            Assert.AreEqual(1f, PassiveAttitudeRules.HearingFactor(PassiveAttitudeKind.Idle));
        }

        [Test]
        public void PickIsDeterministicForSameSeed()
        {
            var a = PassiveAttitudeRules.Pick(Species.Goblin, false, false, true, new Random(1234));
            var b = PassiveAttitudeRules.Pick(Species.Goblin, false, false, true, new Random(1234));
            Assert.AreEqual(a, b);
        }
    }
}
