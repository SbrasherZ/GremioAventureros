using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class BossPhasesTests
    {
        [Test]
        public void TransitionsThroughAllThreePhasesMonotonically()
        {
            var s = new BossPhaseState();
            Assert.AreEqual(BossPhase.Phase1, s.Current);
            Assert.IsNull(s.Update(0.9f, Element.Fire));

            var p2 = s.Update(0.60f, Element.Fire);
            Assert.AreEqual(BossPhase.Phase2Enraged, p2);
            Assert.Greater(s.DamageFactor, BossPhaseTuning.Phase1DamageFactor);
            Assert.Greater(s.SpeedFactor, BossPhaseTuning.Phase1SpeedFactor);
            Assert.IsNull(s.Update(0.80f, Element.Fire)); // never regresses

            var p3 = s.Update(0.25f, Element.Fire);
            Assert.AreEqual(BossPhase.Phase3Desperation, p3);
            Assert.AreEqual(Element.Fire, s.Phase3Infusion);
            Assert.IsNotEmpty(BossPhaseState.Subtitle(s.Current));
        }

        [Test]
        public void NeutralBossGetsDarkInfusionInPhase3()
        {
            var s = new BossPhaseState();
            s.Update(0.20f, Element.None);
            Assert.AreEqual(Element.Dark, s.Phase3Infusion);
        }
    }
}
