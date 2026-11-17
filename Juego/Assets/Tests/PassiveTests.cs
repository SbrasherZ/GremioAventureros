using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Numeric passives (Core/Passives.cs): rank costs, the point budget, the class gate and each modifier's number.
    public class PassiveTests
    {
        static PassiveCombat With(params (PassiveId p, int rank)[] ranks)
        {
            var b = new PassiveBuild();
            foreach (var (p, rank) in ranks) for (int i = 0; i < rank; i++) Assert.IsTrue(b.Raise(p), $"{p} rank {i + 1}");
            return new PassiveCombat(b);
        }

        [Test]
        public void RankCostsAddUpToOneTwoFourSixNine()
        {
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 4, 6, 9 }, System.Array.ConvertAll(new[] { 0, 1, 2, 3, 4, 5 }, PassiveBuild.CostTo));
        }

        [Test]
        public void ThirtyPointsBuyThreeFullPassivesAndNotAFourth()
        {
            var b = new PassiveBuild();
            Assert.AreEqual(PassiveTuning.ArenaPoints, b.Left);
            foreach (var p in new[] { PassiveId.AnvilArm, PassiveId.SecondStep, PassiveId.Breather }) for (int i = 0; i < 5; i++) Assert.IsTrue(b.Raise(p));
            Assert.AreEqual(3, b.Left);
            Assert.IsFalse(b.Raise(PassiveId.AnvilArm), "past rank 5");
            Assert.IsTrue(b.Raise(PassiveId.ColdBlood));
            Assert.IsTrue(b.Raise(PassiveId.ColdBlood));
            Assert.AreEqual(1, b.Left);
            Assert.IsFalse(b.CanRaise(PassiveId.ColdBlood), "rank 3 costs 2");
            Assert.IsTrue(b.CanRaise(PassiveId.Opportunist), "a rank 1 elsewhere still fits");
            Assert.IsTrue(b.Lower(PassiveId.AnvilArm));
            Assert.AreEqual(4, b.Left, "lowering refunds the rank's cost");
        }

        [Test]
        public void AnotherClassRefundsAndBlocksTheWarriorsPassivesOnly()
        {
            var b = new PassiveBuild();
            b.Raise(PassiveId.AnvilArm); b.Raise(PassiveId.SecondStep);
            b.SetClassActive(false);
            Assert.AreEqual(0, b.Rank(PassiveId.AnvilArm));
            Assert.AreEqual(1, b.Rank(PassiveId.SecondStep));
            Assert.IsFalse(b.CanRaise(PassiveId.TannedHide));
            Assert.AreEqual(0, b.Value(PassiveId.AnvilArm));
        }

        [Test]
        public void AnvilArmRaisesChargedHeaviesAndHeavySkills()
        {
            Assert.AreEqual(1.05f, With((PassiveId.AnvilArm, 1)).ChargedHeavyFactor, 1e-5);
            Assert.AreEqual(1.25f, With((PassiveId.AnvilArm, 5)).HeavySkillFactor, 1e-5);
            Assert.AreEqual(1f, With().ChargedHeavyFactor, 1e-5);
        }

        [Test]
        public void FeralChainStacksUpToThreeAndBreaksOnADodgeOrAMiss()
        {
            var c = With((PassiveId.FeralChain, 5));
            Assert.AreEqual(1f, c.ChargedHeavyFactor, 1e-5, "the first heavy has nothing before it");
            for (int i = 0; i < 4; i++) c.HeavyResolved(true);
            Assert.AreEqual(1.6f, c.ChargedHeavyFactor, 1e-5, "3 stacks × 20 %");
            c.Dodged();
            Assert.AreEqual(0, c.Chain);
            c.HeavyResolved(true); c.HeavyResolved(false);
            Assert.AreEqual(0, c.Chain);
            var low = With((PassiveId.FeralChain, 1));
            low.HeavyResolved(true);
            Assert.AreEqual(1.04f, low.ChargedHeavyFactor, 1e-5);
        }

        [Test]
        public void BattleRhythmTakesSecondsOffEveryCooldownPerBasicLanded()
        {
            var bar = new SkillBar(SkillCatalog.Warrior);
            bar.Use(0, new Vigor(100), 0);
            With((PassiveId.BattleRhythm, 1)).BasicLanded(bar);
            Assert.AreEqual(SkillCatalog.Warrior[0].Cooldown - 0.2f, bar.CooldownLeft(0, 0), 1e-4);
            With((PassiveId.BattleRhythm, 5)).BasicLanded(bar);
            Assert.AreEqual(SkillCatalog.Warrior[0].Cooldown - 0.8f, bar.CooldownLeft(0, 0), 1e-4);
        }

        [Test]
        public void TannedHideAndBackToBackLowerDamageTaken()
        {
            var c = With((PassiveId.TannedHide, 5), (PassiveId.BackToBack, 1));
            Assert.AreEqual(1f, c.DamageTakenFactor(false, float.PositiveInfinity), 1e-5);
            Assert.AreEqual(0.9f, c.DamageTakenFactor(true, float.PositiveInfinity), 1e-5);
            Assert.AreEqual(0.98f, c.DamageTakenFactor(false, PassiveTuning.BackToBackRange), 1e-5);
            Assert.AreEqual(1f, c.DamageTakenFactor(false, PassiveTuning.BackToBackRange + 0.1f), 1e-5);
        }

        [Test]
        public void SecondWindHealsAtTheThresholdOnceEveryFiveMinutes()
        {
            var c = With((PassiveId.SecondWind, 1));
            Assert.AreEqual(0, c.SecondWind(6, 100, 0), "above 5 %");
            Assert.AreEqual(10, c.SecondWind(5, 100, 0), 1e-4);
            Assert.AreEqual(0, c.SecondWind(5, 100, PassiveTuning.SecondWindCooldown - 1), "on cooldown");
            Assert.AreEqual(10, c.SecondWind(5, 100, PassiveTuning.SecondWindCooldown), 1e-4);
            Assert.AreEqual(0, c.SecondWind(0, 100, 10000), "too late once dead");
            Assert.AreEqual(15, With((PassiveId.SecondWind, 5)).SecondWind(9, 100, 0), 1e-4);
        }

        [Test]
        public void GeneralPassivesGiveTheirRankOneNumbers()
        {
            Assert.AreEqual(0.96f, With((PassiveId.SecondStep, 1)).DodgeVigorFactor, 1e-5);
            Assert.AreEqual(0.95f, With((PassiveId.ColdBlood, 1)).StatusFactor, 1e-5);
            Assert.AreEqual(0.9f, With((PassiveId.PackMule, 1)).RunLossFactor, 1e-5);

            var r = With((PassiveId.Breather, 1));
            r.Fought(10);
            Assert.AreEqual(1f, r.RegenFactor(12.9), 1e-5);
            Assert.AreEqual(1.1f, r.RegenFactor(13), 1e-5);

            var a = With((PassiveId.Adrenaline, 5));
            Assert.AreEqual(1f, a.SpeedFactor(100, 100), 1e-5);
            Assert.AreEqual(1.075f, a.SpeedFactor(50, 100), 1e-5);
            Assert.AreEqual(1.15f, a.SpeedFactor(0, 100), 1e-5);
        }

        [Test]
        public void PackMuleHalvesTheWeightsRunningPenaltyAtRankFive()
        {
            float kg = CombatTuning.PlayerBodyKg + 20;
            float lost = CombatTuning.RunFactorAtBody - CombatRules.RunFactor(kg);
            float lostMule = CombatTuning.RunFactorAtBody - CombatRules.RunFactor(kg, 1, With((PassiveId.PackMule, 5)).RunLossFactor);
            Assert.AreEqual(lost / 2, lostMule, 1e-5);
        }

        [Test]
        public void MomentumSpeedsARunAtAnEnemysBackWithinTwelveMetres()
        {
            var c = With((PassiveId.Momentum, 1));
            Assert.AreEqual(1.04f, c.MomentumFactor(true, 5, 0, 180), 1e-5, "behind and toward");
            Assert.AreEqual(1.20f, With((PassiveId.Momentum, 5)).MomentumFactor(true, PassiveTuning.MomentumRange, PassiveTuning.MomentumAimAngle, 120), 1e-5);
            Assert.AreEqual(1f, c.MomentumFactor(true, 5, 0, 0), "it faces you");
            Assert.AreEqual(1f, c.MomentumFactor(true, 5, 180, 180), "running away");
            Assert.AreEqual(1f, c.MomentumFactor(true, 5, PassiveTuning.MomentumAimAngle + 1, 180), "off the cone");
            Assert.AreEqual(1f, c.MomentumFactor(true, PassiveTuning.MomentumRange + 0.1f, 0, 180), "past 12 m");
            Assert.AreEqual(1f, c.MomentumFactor(false, 5, 0, 180), "walking");
            Assert.AreEqual(1f, With().MomentumFactor(true, 5, 0, 180), "not bought");
        }

        [Test]
        public void SteadfastHoldsAChargeThroughLightHitsAtAShrinkingCost()
        {
            Assert.IsFalse(With().HoldsCharge(false), "rank 0: interrupted as before");
            Assert.AreEqual(1f, With().SteadfastFactor, 1e-5);
            var c = With((PassiveId.Steadfast, 1));
            Assert.IsTrue(c.HoldsCharge(false));
            Assert.IsFalse(c.HoldsCharge(true), "heavies still interrupt");
            Assert.AreEqual(1.30f, c.SteadfastFactor, 1e-5);
            Assert.AreEqual(1.10f, With((PassiveId.Steadfast, 5)).SteadfastFactor, 1e-5);
        }

        // Rompeguardias: the vigor an enemy pays to block your heavy, × 1.1 .. 1.5, on top of HeavyGuardVigorFactor.
        [Test]
        public void GuardBreakerRaisesWhatBlockingYourHeavyCosts()
        {
            Assert.AreEqual(1f, With().GuardBreakFactor, 1e-5);
            Assert.AreEqual(1.5f, With((PassiveId.GuardBreaker, 5)).GuardBreakFactor, 1e-5);
            var goblin = new EnemySpec { Species = Species.Goblin };
            var heavy = new Blow(10, DamageKind.Slash, Element.None, 0, 1, true, 0);
            var plain = new Vigor(goblin.MaxVigor);
            var broken = new Vigor(goblin.MaxVigor);
            CombatRules.DamageTo(goblin, heavy, false, false, true, plain, 0);
            CombatRules.DamageTo(goblin, heavy, false, false, true, broken, 0, With((PassiveId.GuardBreaker, 1)).GuardBreakFactor);
            Assert.AreEqual((goblin.MaxVigor - plain.Current) * 1.1f, goblin.MaxVigor - broken.Current, 1e-3);
        }

        [Test]
        public void OpportunistAndFirstStrikeReadTheTarget()
        {
            var c = With((PassiveId.Opportunist, 1), (PassiveId.FirstStrike, 1));
            Assert.AreEqual(1.05f, c.TargetFactor(1, false), 1e-5, "first hit on 1");
            Assert.AreEqual(1f, c.TargetFactor(1, false), 1e-5, "second hit on 1");
            Assert.AreEqual(1.05f, c.TargetFactor(1, true), 1e-5, "1 is down");
            Assert.AreEqual(1.05f * 1.05f, c.TargetFactor(2, true), 1e-5, "a new target, down");
            Assert.AreEqual(1.05f, c.TargetFactor(1, false), 1e-5, "back to 1: re-armed");
        }
    }
}
