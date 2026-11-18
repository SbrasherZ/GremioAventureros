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
            b.SetClass(AdventurerClass.Sorcerer);
            Assert.AreEqual(0, b.Rank(PassiveId.AnvilArm));
            Assert.AreEqual(1, b.Rank(PassiveId.SecondStep));
            Assert.IsFalse(b.CanRaise(PassiveId.TannedHide));
            Assert.AreEqual(0, b.Value(PassiveId.AnvilArm));
        }

        [Test]
        public void EachClassGetsOnlyItsOwnPassivesAndSwitchingRefundsTheOthers()
        {
            var b = new PassiveBuild();
            Assert.AreEqual(AdventurerClass.Warrior, b.Class, "no class known: the Warrior's, as today");
            Assert.IsFalse(b.CanRaise(PassiveId.RightDistance), "a Marksman passive under the Warrior");
            Assert.IsFalse(b.Usable(PassiveId.QuickHand));
            b.Raise(PassiveId.AnvilArm); b.Raise(PassiveId.SecondStep);
            int left = b.Left;

            b.SetClass(AdventurerClass.Marksman);
            Assert.AreEqual(0, b.Rank(PassiveId.AnvilArm), "the Warrior's refunded");
            Assert.AreEqual(1, b.Rank(PassiveId.SecondStep), "a general one kept");
            Assert.AreEqual(left + 1, b.Left);
            Assert.IsFalse(b.CanRaise(PassiveId.AnvilArm));
            Assert.IsTrue(b.Raise(PassiveId.RightDistance));
            Assert.AreEqual(0.03f, b.Value(PassiveId.RightDistance), 1e-5);

            b.SetClass(AdventurerClass.Warrior);
            Assert.AreEqual(0, b.Rank(PassiveId.RightDistance), "the Marksman's refunded");
            Assert.AreEqual(0, b.Value(PassiveId.RightDistance));
            Assert.AreEqual(1, b.Rank(PassiveId.SecondStep));
        }

        static PassiveCombat Marksman(params (PassiveId p, int rank)[] ranks)
        {
            var b = new PassiveBuild();
            b.SetClass(AdventurerClass.Marksman);
            foreach (var (p, rank) in ranks) for (int i = 0; i < rank; i++) Assert.IsTrue(b.Raise(p), $"{p} rank {i + 1}");
            return new PassiveCombat(b);
        }

        [Test]
        public void RightDistanceRaisesArrowsThatHitPastFifteenMetres()
        {
            Assert.AreEqual(1f, Marksman().RangeFactor(30), 1e-5, "not bought");
            var c = Marksman((PassiveId.RightDistance, 1));
            Assert.AreEqual(1f, c.RangeFactor(PassiveTuning.RightDistanceFrom), 1e-5, "at 15 m: not more than");
            Assert.AreEqual(1.03f, c.RangeFactor(PassiveTuning.RightDistanceFrom + 0.1f), 1e-5);
            Assert.AreEqual(1.15f, Marksman((PassiveId.RightDistance, 5)).RangeFactor(30), 1e-5);
        }

        [Test]
        public void QuickHandSpeedsTheOverDrawAndTautShotsPreparation()
        {
            Assert.AreEqual(1f, Marksman().QuickHandFactor, 1e-5);
            Assert.AreEqual(1.08f, Marksman((PassiveId.QuickHand, 1)).QuickHandFactor, 1e-5);
            var c = Marksman((PassiveId.QuickHand, 5));
            Assert.AreEqual(1.40f, c.QuickHandFactor, 1e-5);
            var taut = System.Array.Find(SkillCatalog.Marksman, r => r.Id == PassiveTuning.QuickHandSkill);
            var plain = new SkillCast(taut, 0.5f, 0.4f);
            var quick = new SkillCast(taut, 0.5f, 0.4f, c.QuickHandFactor);
            Assert.AreEqual(0.2f + taut.Prep, plain.FirstHit, 1e-5);
            Assert.AreEqual(0.2f + taut.Prep / 1.4f, quick.FirstHit, 1e-5);
        }

        [Test]
        public void LightQuiverAndSureStepGiveTheirNumbers()
        {
            Assert.AreEqual(1f, Marksman().QuiverFactor, 1e-5);
            Assert.AreEqual(1.03f, Marksman((PassiveId.LightQuiver, 1)).QuiverFactor, 1e-5);
            Assert.AreEqual(1.15f, Marksman((PassiveId.LightQuiver, 5)).QuiverFactor, 1e-5);
            Assert.AreEqual(1f, Marksman().SureStepFactor, 1e-5);
            Assert.AreEqual(0.55f, 0.5f * Marksman((PassiveId.SureStep, 1)).SureStepFactor, 1e-5, "the drawing move factor 0.5 → 0.55");
            Assert.AreEqual(0.75f, 0.5f * Marksman((PassiveId.SureStep, 5)).SureStepFactor, 1e-5);
        }

        [Test]
        public void AlertFootRaisesTheNextArrowWithinItsWindowOnce()
        {
            var c = Marksman((PassiveId.AlertFoot, 1));
            Assert.AreEqual(1f, c.AlertShot(0), 1e-5, "not armed");
            c.Repositioned(10);
            Assert.AreEqual(1.10f, c.AlertShot(10 + PassiveTuning.AlertFootWindow), 1e-5);
            Assert.AreEqual(1f, c.AlertShot(10.5), 1e-5, "taken by that shot");
            c.Repositioned(20);
            Assert.AreEqual(1f, c.AlertShot(20 + PassiveTuning.AlertFootWindow + 0.1), 1e-5, "too late");
            var top = Marksman((PassiveId.AlertFoot, 5));
            top.Repositioned(0);
            top.Reset();
            Assert.AreEqual(1f, top.AlertShot(0), 1e-5, "a new wave clears it");
            top.Repositioned(0);
            Assert.AreEqual(1.50f, top.AlertShot(1), 1e-5);
        }

        [Test]
        public void MarksmanPassivesGiveNothingUnderTheWarrior()
        {
            var b = new PassiveBuild();
            b.SetClass(AdventurerClass.Marksman);
            b.Raise(PassiveId.LightQuiver); b.Raise(PassiveId.AlertFoot);
            var c = new PassiveCombat(b);
            Assert.AreEqual(1.03f, c.QuiverFactor, 1e-5);
            b.SetClass(AdventurerClass.Warrior);
            Assert.AreEqual(1f, c.QuiverFactor, 1e-5);
            c.Repositioned(0);
            Assert.AreEqual(1f, c.AlertShot(1), 1e-5);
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
