using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class ElementalReactionsTests
    {
        [Test]
        public void FireOnChillTriggersMeltAndConsumesChill()
        {
            var statuses = new StatusSet();
            statuses.Apply(Status.Chill);
            var r = ElementalReactionRules.Resolve(Element.Fire, null, statuses, 40f);
            Assert.AreEqual(ElementalReactionKind.Melt, r.Kind);
            Assert.AreEqual(20f, r.BonusDamage, 0.01f);
            Assert.AreEqual(Status.Chill, r.ConsumedStatus);
            Assert.IsNotEmpty(ElementalReactionRules.Callout(r.Kind));
        }

        [Test]
        public void FireOnShockTriggersOverloadWithAoEAndPoiseBreak()
        {
            var statuses = new StatusSet();
            statuses.Apply(Status.Shock);
            var r = ElementalReactionRules.Resolve(Element.Fire, null, statuses, 20f);
            Assert.AreEqual(ElementalReactionKind.Overload, r.Kind);
            Assert.Greater(r.AoERadius, 0f);
            Assert.AreEqual(ElementalReactionTuning.OverloadPoiseBreak, r.PoiseBreak);
            Assert.AreEqual(Status.Shock, r.ConsumedStatus);
        }

        [Test]
        public void IceOnShockTriggersSuperconductWithDefenceShred()
        {
            var statuses = new StatusSet();
            statuses.Apply(Status.Shock);
            var r = ElementalReactionRules.Resolve(Element.Ice, null, statuses, 30f);
            Assert.AreEqual(ElementalReactionKind.Superconduct, r.Kind);
            Assert.Greater(r.DefenceShredSeconds, 0f);
            Assert.Greater(r.DefenceShredShare, 0f);
            Assert.AreEqual(Status.Shock, r.ConsumedStatus);
        }

        [Test]
        public void FireOnStackedPoisonDetonatesAllStacks()
        {
            var statuses = new StatusSet();
            statuses.Apply(Status.Poison);
            statuses.Apply(Status.Poison);
            statuses.Apply(Status.Poison);
            var r = ElementalReactionRules.Resolve(Element.Fire, null, statuses, 10f);
            Assert.AreEqual(ElementalReactionKind.ToxicIgnition, r.Kind);
            Assert.AreEqual(ElementalReactionTuning.ToxicIgnitionPerStackDamage * 3f, r.BonusDamage, 0.01f);
            Assert.AreEqual(Status.Poison, r.ConsumedStatus);
        }

        [Test]
        public void DarkOnBleedTriggersCursedHemorrhageWithLifesteal()
        {
            var statuses = new StatusSet();
            statuses.Apply(Status.Bleed);
            var r = ElementalReactionRules.Resolve(Element.Dark, null, statuses, 20f);
            Assert.AreEqual(ElementalReactionKind.CursedHemorrhage, r.Kind);
            Assert.AreEqual(10f, r.BonusDamage, 0.01f);
            Assert.AreEqual(ElementalReactionTuning.CursedHemorrhageLifestealShare, r.LifestealShare, 0.001f);
        }

        [Test]
        public void LightOnCurseTriggersSacredPurge()
        {
            var statuses = new StatusSet();
            statuses.Apply(Status.Curse);
            var r = ElementalReactionRules.Resolve(Element.Light, null, statuses, 20f);
            Assert.AreEqual(ElementalReactionKind.SacredPurge, r.Kind);
            Assert.AreEqual(Status.Curse, r.ConsumedStatus);
            Assert.Greater(r.BonusDamage, 0f);
        }

        [Test]
        public void NatureOnChillTriggersPermafrostBind()
        {
            var statuses = new StatusSet();
            statuses.Apply(Status.Chill);
            var r = ElementalReactionRules.Resolve(Element.Nature, null, statuses, 20f);
            Assert.AreEqual(ElementalReactionKind.PermafrostBind, r.Kind);
            Assert.Greater(r.SlowSeconds, 0f);
            Assert.Greater(r.NextHeavyBonusShare, 0f);
        }

        [Test]
        public void EmptyStatusesReturnsNone()
        {
            var statuses = new StatusSet();
            var r = ElementalReactionRules.Resolve(Element.Fire, null, statuses, 20f);
            Assert.AreEqual(ElementalReactionKind.None, r.Kind);
            Assert.IsFalse(r.IsReaction);
        }
    }
}
