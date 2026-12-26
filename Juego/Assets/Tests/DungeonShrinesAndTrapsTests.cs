using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class DungeonShrinesAndTrapsTests
    {
        [Test]
        public void ShrinesGrantDistinctEffects()
        {
            var blood = ShrineRules.Activate(ShrineKind.BloodPact, Rank.E);
            Assert.Greater(blood.HealthCostShare, 0f);
            Assert.Greater(blood.BonusCopper, 0);
            Assert.AreEqual(Buff.Flurry, blood.BuffGranted);

            var clean = ShrineRules.Activate(ShrineKind.PurificationAltar, Rank.F);
            Assert.IsTrue(clean.CleanseAll);
            Assert.Greater(clean.HealShare, 0f);
            Assert.IsNotEmpty(ShrineRules.Name(ShrineKind.WarAltar));
        }

        [Test]
        public void TrapsDetectDisarmAndTriggerOnce()
        {
            float thiefRadius = TrapRules.DetectRadius(AdventurerClass.Thief, 15);
            float warriorRadius = TrapRules.DetectRadius(AdventurerClass.Warrior, 10);
            Assert.Greater(thiefRadius, warriorRadius);

            var t1 = new TrapState(TrapKind.PoisonDart);
            var trig = TrapRules.Trigger(t1, Rank.F);
            Assert.Greater(trig.Damage, 0f);
            Assert.AreEqual(Status.Poison, trig.StatusInflicted);
            Assert.IsFalse(t1.Armed);
            Assert.AreEqual(0f, TrapRules.Trigger(t1, Rank.F).Damage);

            var t2 = new TrapState(TrapKind.FireVent);
            var (xp, copper) = TrapRules.Disarm(t2, Rank.E);
            Assert.Greater(xp, 0);
            Assert.Greater(copper, 0);
            Assert.IsTrue(t2.Disarmed);
        }
    }
}
