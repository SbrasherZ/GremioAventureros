using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class RestTests
    {
        [Test]
        public void TuningNumbersMatchDesign()
        {
            Assert.AreEqual(5f, RestTuning.AlertDuration, 1e-6f);
            Assert.AreEqual(0.005f, RestTuning.HealthRegenIdle, 1e-6f);
            Assert.AreEqual(0.0015f, RestTuning.HealthRegenAlert, 1e-6f);
            Assert.AreEqual(2f, RestTuning.RestFactor, 1e-6f);
            Assert.AreEqual(3f, RestTuning.RestKiPerSecond, 1e-6f);
            Assert.AreEqual(30f, RestTuning.RestKiCap, 1e-6f);
        }

        [Test]
        public void AlertnessCoversFiveSecondWindowAndExactEdge()
        {
            var alert = new CombatAlert();
            Assert.IsFalse(alert.IsAlert(0.0), "not in alert before any combat action");
            Assert.IsFalse(alert.IsAlert(100.0));

            alert.RecordCombat(10.0);
            Assert.IsTrue(alert.IsAlert(10.0));
            Assert.IsTrue(alert.IsAlert(10.0 + RestTuning.AlertDuration - 0.001), "still in alert just before 5 s");
            Assert.IsFalse(alert.IsAlert(10.0 + RestTuning.AlertDuration), "out of alert at exact 5 s edge");
            Assert.IsFalse(alert.IsAlert(20.0));

            // Older timestamps never rewind a newer combat action.
            alert.RecordCombat(12.0);
            alert.RecordCombat(8.0);
            Assert.IsTrue(alert.IsAlert(16.999));
            Assert.IsFalse(alert.IsAlert(17.0));

            // Reset clears alertness immediately.
            alert.RecordCombat(20.0);
            Assert.IsTrue(alert.IsAlert(21.0));
            alert.Reset();
            Assert.IsFalse(alert.IsAlert(21.0));
        }

        [Test]
        public void CannotRestCraftOrGatherWhileInAlert()
        {
            Assert.IsFalse(RestRules.CanRest(alert: true));
            Assert.IsTrue(RestRules.CanRest(alert: false));
            Assert.IsFalse(RestRules.CanCraftOrGather(alert: true));
            Assert.IsTrue(RestRules.CanCraftOrGather(alert: false));

            var alert = new CombatAlert();
            alert.RecordCombat(5.0);
            Assert.IsFalse(RestRules.CanRest(alert.IsAlert(9.9)));
            Assert.IsFalse(RestRules.CanCraftOrGather(alert.IsAlert(9.9)));
            Assert.IsTrue(RestRules.CanRest(alert.IsAlert(10.0)));
            Assert.IsTrue(RestRules.CanCraftOrGather(alert.IsAlert(10.0)));
        }

        [Test]
        public void HealthRegenRatesScaleWithAlertAndRestDoubling()
        {
            const float maxHp = 200f;
            Assert.AreEqual(maxHp * 0.005f, RestRules.HealthRegenPerSecond(maxHp, alert: false, resting: false), 1e-5f);
            Assert.AreEqual(maxHp * 0.0015f, RestRules.HealthRegenPerSecond(maxHp, alert: true, resting: false), 1e-5f);
            Assert.AreEqual(maxHp * 0.005f * 2f, RestRules.HealthRegenPerSecond(maxHp, alert: false, resting: true), 1e-5f);
            Assert.AreEqual(maxHp * 0.0015f * 2f, RestRules.HealthRegenPerSecond(maxHp, alert: true, resting: true), 1e-5f);
            Assert.AreEqual(0f, RestRules.HealthRegenPerSecond(0f, alert: false, resting: false), 1e-5f);
        }

        [Test]
        public void HealthRegenObeysPoisonAndCurseHealCutsAndCapsAtMax()
        {
            const float maxHp = 100f;
            float regenPerSec = RestRules.HealthRegenPerSecond(maxHp, alert: false, resting: true); // 1.0 HP/s

            var poisoned = new StatusSet();
            poisoned.Apply(Status.Poison);
            float afterPoison = SkillRules.Heal(50f, maxHp, regenPerSec * 2f, poisoned);
            Assert.AreEqual(50f + 2f * CombatTuning.PoisonHealFactor, afterPoison, 1e-4f);

            var cursed = new StatusSet();
            cursed.Apply(Status.Curse);
            float afterCurse = SkillRules.Heal(50f, maxHp, regenPerSec * 2f, cursed);
            Assert.AreEqual(50f + 2f * CombatTuning.CurseHealFactor, afterCurse, 1e-4f);

            float capped = SkillRules.Heal(99.5f, maxHp, regenPerSec * 2f, new StatusSet());
            Assert.AreEqual(maxHp, capped, 1e-5f);
        }

        [Test]
        public void PoolFactorDoublesVigorRegenerationWhileResting()
        {
            Assert.AreEqual(1f, RestRules.PoolFactor(resting: false), 1e-5f);
            Assert.AreEqual(2f, RestRules.PoolFactor(resting: true), 1e-5f);

            var vigor = new Vigor(100f) { Regen = 10f };
            vigor.Spend(50f, 0.0);
            double afterDelay = CombatTuning.VigorRegenDelay + 1.0;
            vigor.Tick(1f, afterDelay, blocking: false, recovery: RestRules.PoolFactor(resting: true));
            Assert.AreEqual(70f, vigor.Current, 1e-4f);
        }

        [Test]
        public void KiMeditatesUpToCapAndNeverLowersHigherKi()
        {
            var ki = new Ki();
            ki.Meditate(1f);
            Assert.AreEqual(3f, ki.Current, 1e-4f);

            ki.Meditate(9f);
            Assert.AreEqual(30f, ki.Current, 1e-4f);

            ki.Meditate(5f);
            Assert.AreEqual(30f, ki.Current, 1e-4f, "meditation stops at RestKiCap");

            // Higher ki is never lowered by meditation.
            ki.Gain(20f, now: 10.0);
            Assert.AreEqual(50f, ki.Current, 1e-4f);
            ki.Meditate(4f);
            Assert.AreEqual(50f, ki.Current, 1e-4f, "higher ki stays untouched while meditating");

            // Meditation did not mark combat; out of rest after KiDecayDelay, normal decay resumes.
            ki.Reset(0f, now: 0.0);
            ki.Gain(10f, now: 0.0);
            ki.Meditate(2f); // 16 ki, combat clock still at 0
            Assert.AreEqual(16f, ki.Current, 1e-4f);
            ki.Tick(1f, CombatTuning.KiDecayDelay);
            Assert.AreEqual(16f - CombatTuning.KiDecayPerSecond, ki.Current, 1e-4f);

            // Respects ki pools smaller than RestKiCap.
            var small = new Ki(max: 20f);
            small.Meditate(10f);
            Assert.AreEqual(20f, small.Current, 1e-4f);
        }
    }
}
