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
        public void QuickHandSpeedsTheOverDraw()
        {
            Assert.AreEqual(1f, Marksman().QuickHandFactor, 1e-5);
            Assert.AreEqual(1.08f, Marksman((PassiveId.QuickHand, 1)).QuickHandFactor, 1e-5);
            var c = Marksman((PassiveId.QuickHand, 5));
            Assert.AreEqual(1.40f, c.QuickHandFactor, 1e-5);
            float held = CombatTuning.HoldThreshold + 0.1f; // the over-draw's speed is × QuickHandFactor (ArenaPlayer)
            Assert.AreEqual(1.4f * CombatRules.ChargeProgress(held, 1), CombatRules.ChargeProgress(held, c.QuickHandFactor), 1e-5);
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

        static PassiveCombat Sorcerer(params (PassiveId p, int rank)[] ranks)
        {
            var b = new PassiveBuild();
            b.SetClass(AdventurerClass.Sorcerer);
            foreach (var (p, rank) in ranks) for (int i = 0; i < rank; i++) Assert.IsTrue(b.Raise(p), $"{p} rank {i + 1}");
            return new PassiveCombat(b);
        }

        sealed class FixedRandom : System.Random
        {
            readonly double value;
            public FixedRandom(double value) { this.value = value; }
            protected override double Sample() => value;
            public override double NextDouble() => value;
        }

        static SkillRecipe Recipe(SkillRecipe[] set, string id) => System.Array.Find(set, r => r.Id == id);

        [Test]
        public void CatalogAndDisplayNamesMatchPassiveIdOrder()
        {
            var all = (PassiveId[])System.Enum.GetValues(typeof(PassiveId));
            Assert.AreEqual(all.Length, PassiveCatalog.All.Length);
            foreach (var id in all)
            {
                Assert.AreEqual(id, PassiveCatalog.Of(id).Id);
                Assert.IsFalse(string.IsNullOrEmpty(DisplayText.Of(id)), id.ToString());
                Assert.IsFalse(string.IsNullOrEmpty(DisplayText.Describe(id, 1)), id.ToString());
            }
            Assert.AreEqual("Concentración", DisplayText.Of(PassiveId.Concentration));
            Assert.AreEqual("Lengua Ágil", DisplayText.Of(PassiveId.AgileTongue));
            Assert.AreEqual("Economía Arcana", DisplayText.Of(PassiveId.ArcaneEconomy));
            Assert.AreEqual("Onda Larga", DisplayText.Of(PassiveId.LongWave));
            Assert.AreEqual("Mente Fría", DisplayText.Of(PassiveId.ColdMind));
            Assert.AreEqual("Sobrecarga", DisplayText.Of(PassiveId.Overcharge));
            Assert.AreEqual("Proyectil Extra", DisplayText.Of(PassiveId.ExtraProjectile));
            Assert.AreEqual("Canal Abierto", DisplayText.Of(PassiveId.OpenChannel));
        }

        [Test]
        public void SkillKindsClassifyExistingRecipes()
        {
            var charge = Recipe(SkillCatalog.Warrior, "shoulder_charge");
            Assert.IsTrue(SkillRules.IsDisplacement(charge));
            Assert.IsFalse(SkillRules.IsHeavy(charge));
            Assert.IsFalse(SkillRules.IsProjectile(charge));
            Assert.IsFalse(SkillRules.IsMagic(charge));

            Assert.IsTrue(SkillRules.IsHeavy(Recipe(SkillCatalog.Warrior, "breaker")));

            var beam = Recipe(SkillCatalog.Sorcerer, "mana_beam");
            Assert.IsTrue(SkillRules.IsHeavy(beam));
            Assert.IsTrue(SkillRules.IsMagic(beam));
            Assert.IsFalse(SkillRules.IsDisplacement(beam));
            Assert.IsFalse(SkillRules.IsProjectile(beam));

            var rafaga = Recipe(SkillCatalog.Marksman, "volley_burst");
            Assert.IsTrue(SkillRules.IsProjectile(rafaga));
            Assert.IsFalse(SkillRules.IsMagic(rafaga));
            Assert.IsFalse(SkillRules.IsHeavy(rafaga));
            Assert.IsFalse(SkillRules.IsDisplacement(rafaga));

            var darts = Recipe(SkillCatalog.Sorcerer, "magic_darts");
            Assert.IsTrue(SkillRules.IsProjectile(darts));
            Assert.IsTrue(SkillRules.IsMagic(darts));

            var cry = Recipe(SkillCatalog.Warrior, "war_cry");
            Assert.IsFalse(SkillRules.IsHeavy(cry));
            Assert.IsFalse(SkillRules.IsDisplacement(cry));
            Assert.IsFalse(SkillRules.IsProjectile(cry));
            Assert.IsFalse(SkillRules.IsMagic(cry));
        }

        [Test]
        public void AlertFootRecognizesForwardAndBackwardDisplacementSkills()
        {
            Assert.IsTrue(SkillRules.IsDisplacement(Recipe(SkillCatalog.Warrior, "shoulder_charge")), "forward dash");
            Assert.IsTrue(SkillRules.IsDisplacement(Recipe(SkillCatalog.Marksman, "fall_back")), "backward dash");
            var c = Marksman((PassiveId.AlertFoot, 2));
            // Any displacement skill calls Repositioned after its own shot/action; the next arrow takes +20 % within window.
            if (SkillRules.IsDisplacement(Recipe(SkillCatalog.Warrior, "shoulder_charge"))) c.Repositioned(5);
            Assert.AreEqual(1.20f, c.AlertShot(5 + PassiveTuning.AlertFootWindow), 1e-5);
            Assert.AreEqual(1f, c.AlertShot(5.1), 1e-5);
        }

        [Test]
        public void SorcererPassivesGiveNothingUnderWarriorOrMarksman()
        {
            var sorcPassives = new[]
            {
                PassiveId.Concentration, PassiveId.AgileTongue, PassiveId.ArcaneEconomy, PassiveId.LongWave,
                PassiveId.ColdMind, PassiveId.Overcharge, PassiveId.ExtraProjectile, PassiveId.OpenChannel,
            };
            var darts = Recipe(SkillCatalog.Sorcerer, "magic_darts");
            foreach (var other in new[] { AdventurerClass.Warrior, AdventurerClass.Marksman })
            {
                var b = new PassiveBuild();
                b.SetClass(AdventurerClass.Sorcerer);
                foreach (var p in sorcPassives) Assert.IsTrue(b.Raise(p), p.ToString());
                var c = new PassiveCombat(b);
                Assert.AreEqual(1.03f, c.ConcentrationFactor(10), 1e-5);

                b.SetClass(other);
                foreach (var p in sorcPassives)
                {
                    Assert.AreEqual(0, b.Rank(p), $"{p} refunded under {other}");
                    Assert.IsFalse(b.Usable(p), $"{p} blocked under {other}");
                    Assert.IsFalse(b.CanRaise(p), $"{p} cannot raise under {other}");
                }
                Assert.AreEqual(1f, c.ConcentrationFactor(10), 1e-5);
                Assert.AreEqual(1f, c.SkillPrepFactor, 1e-5);
                Assert.AreEqual(1f, c.SpellChargeFactor, 1e-5);
                Assert.AreEqual(0f, c.ArcaneEconomyMana, 1e-5);
                Assert.AreEqual(1f, c.SkillRangeFactor, 1e-5);
                Assert.IsFalse(c.HoldsCast(new FixedRandom(0)));
                Assert.IsFalse(c.RollOvercharge(new FixedRandom(0)));
                Assert.AreEqual(0, c.RollExtraProjectile(darts, new FixedRandom(0)));
                Assert.AreEqual(0f, c.OpenChannelFactor, 1e-5);
            }
        }

        [Test]
        public void ConcentrationRaisesEveryBlowDamageAfterDelaySinceLastHit()
        {
            Assert.AreEqual(1f, Sorcerer().ConcentrationFactor(0), 1e-5);
            float[] expected = { 1.03f, 1.06f, 1.09f, 1.12f, 1.15f };
            for (int r = 1; r <= 5; r++)
                Assert.AreEqual(expected[r - 1], Sorcerer((PassiveId.Concentration, r)).ConcentrationFactor(0), 1e-5, $"rank {r}");

            var c = Sorcerer((PassiveId.Concentration, 5));
            c.TookHit(10);
            Assert.AreEqual(1f, c.ConcentrationFactor(10), 1e-5);
            Assert.AreEqual(1f, c.ConcentrationFactor(10 + PassiveTuning.ConcentrationDelay - 0.01), 1e-5);
            Assert.AreEqual(1.15f, c.ConcentrationFactor(10 + PassiveTuning.ConcentrationDelay), 1e-5);
            c.TookHit(20);
            Assert.AreEqual(1f, c.ConcentrationFactor(20.5), 1e-5);
            c.Reset();
            Assert.AreEqual(1.15f, c.ConcentrationFactor(20.5), 1e-5, "new wave clears hit timer");
        }

        [Test]
        public void AgileTongueShortensSkillPrepAndSpeedsFocusCharge()
        {
            Assert.AreEqual(1f, Sorcerer().SkillPrepFactor, 1e-5);
            Assert.AreEqual(1f, Sorcerer().SpellChargeFactor, 1e-5);
            float[] prep = { 0.96f, 0.92f, 0.88f, 0.84f, 0.80f };
            float[] charge = { 1.04f, 1.08f, 1.12f, 1.16f, 1.20f };
            for (int r = 1; r <= 5; r++)
            {
                var c = Sorcerer((PassiveId.AgileTongue, r));
                Assert.AreEqual(prep[r - 1], c.SkillPrepFactor, 1e-5, $"prep rank {r}");
                Assert.AreEqual(charge[r - 1], c.SpellChargeFactor, 1e-5, $"charge rank {r}");
            }
            var beam = Recipe(SkillCatalog.Sorcerer, "mana_beam");
            var top = Sorcerer((PassiveId.AgileTongue, 5));
            var cast = new SkillCast(beam, 1f, 0.4f, top.SkillPrepFactor);
            Assert.AreEqual(0.4f + beam.Prep * 0.80f, cast.FirstHit, 1e-5);
            float held = CombatTuning.HoldThreshold + 0.1f;
            Assert.AreEqual(1.20f * CombatRules.ChargeProgress(held, 1), CombatRules.ChargeProgress(held, top.SpellChargeFactor), 1e-5);
        }

        [Test]
        public void ArcaneEconomyGrantsManaOncePerUseAtTwoOrMoreHits()
        {
            var darts = Recipe(SkillCatalog.Sorcerer, "magic_darts");
            var none = Sorcerer();
            Assert.AreEqual(0f, none.BeginSkill(darts, new FixedRandom(0.99)).RecordHits(3), 1e-5);

            float[] mana = { 2f, 4f, 6f, 8f, 10f };
            for (int r = 1; r <= 5; r++)
            {
                var c = Sorcerer((PassiveId.ArcaneEconomy, r));
                Assert.AreEqual(mana[r - 1], c.ArcaneEconomyMana, 1e-5, $"rank {r}");
                var use = c.BeginSkill(darts, new FixedRandom(0.99));
                Assert.AreEqual(0f, use.RecordHits(1), 1e-5, "one hit is not enough");
                Assert.AreEqual(mana[r - 1], use.RecordHits(1), 1e-5, "second hit across pulses/projectiles grants mana");
                Assert.AreEqual(0f, use.RecordHits(2), 1e-5, "once per use");
            }

            var top = Sorcerer((PassiveId.ArcaneEconomy, 5));
            var waveUse = top.BeginSkill(Recipe(SkillCatalog.Sorcerer, "mana_wave"), new FixedRandom(0.99));
            Assert.AreEqual(10f, waveUse.RecordHits(3), 1e-5, "three hits at once grants once");
            Assert.AreEqual(0f, waveUse.RecordHits(1), 1e-5);
        }

        [Test]
        public void LongWaveExtendsSkillRangeWithoutChangingRadius()
        {
            Assert.AreEqual(1f, Sorcerer().SkillRangeFactor, 1e-5);
            float[] factor = { 1.05f, 1.10f, 1.15f, 1.20f, 1.25f };
            for (int r = 1; r <= 5; r++)
                Assert.AreEqual(factor[r - 1], Sorcerer((PassiveId.LongWave, r)).SkillRangeFactor, 1e-5, $"rank {r}");

            var top = Sorcerer((PassiveId.LongWave, 5));
            var wave = Recipe(SkillCatalog.Sorcerer, "mana_wave"); // Range 6
            Assert.IsFalse(SkillRules.Reaches(wave, 25, 6.2f, 0, 1f));
            Assert.IsTrue(SkillRules.Reaches(wave, 25, 7.4f, 0, top.SkillRangeFactor));
            Assert.IsFalse(SkillRules.Reaches(wave, 25, 7.6f, 0, top.SkillRangeFactor));

            var orb = Recipe(SkillCatalog.Sorcerer, "arcane_orb"); // Ground: Range 25, Radius 4 stays
            Assert.IsTrue(SkillRules.Reaches(orb, 25, 3.9f, 0, top.SkillRangeFactor));
            Assert.IsFalse(SkillRules.Reaches(orb, 25, 4.1f, 0, top.SkillRangeFactor));

            var beam = Recipe(SkillCatalog.Sorcerer, "mana_beam"); // Line: Range 30 -> 37.5, half-width 0.6 stays
            Assert.IsFalse(SkillRules.ReachesLine(beam, 0, 31f, 0, 1, 0, 1f));
            Assert.IsTrue(SkillRules.ReachesLine(beam, 0, 37.4f, 0, 1, 0, top.SkillRangeFactor));
            Assert.IsFalse(SkillRules.ReachesLine(beam, 0, 37.6f, 0, 1, 0, top.SkillRangeFactor));
            Assert.IsFalse(SkillRules.ReachesLine(beam, 0.7f, 15f, 0, 1, 0, top.SkillRangeFactor));

            var darts = Recipe(SkillCatalog.Sorcerer, "magic_darts"); // Range 25 -> 31.25
            Assert.AreEqual(-1, SkillRules.Mark(darts, new[] { (30f, 0f) }, 1f));
            Assert.AreEqual(0, SkillRules.Mark(darts, new[] { (30f, 0f) }, top.SkillRangeFactor));
        }

        [Test]
        public void ColdMindResistsInterruptingHitsWithInjectedRandomness()
        {
            Assert.IsFalse(Sorcerer().HoldsCast(new FixedRandom(0.0)), "rank 0 never");
            float[] chances = { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f };
            for (int r = 1; r <= 5; r++)
            {
                var c = Sorcerer((PassiveId.ColdMind, r));
                Assert.IsTrue(c.HoldsCast(new FixedRandom(0.0)), $"rank {r}: chance 1-equivalent always");
                Assert.IsTrue(c.HoldsCast(new FixedRandom(chances[r - 1] - 0.01)), $"rank {r} inside");
                Assert.IsFalse(c.HoldsCast(new FixedRandom(chances[r - 1])), $"rank {r} at boundary");
                Assert.IsFalse(c.HoldsCast(new FixedRandom(0.99)), $"rank {r} miss");
            }
        }

        [Test]
        public void OverchargeMultipliesSkillDamageWithInjectedRandomness()
        {
            var wave = Recipe(SkillCatalog.Sorcerer, "mana_wave");
            var none = Sorcerer();
            Assert.IsFalse(none.RollOvercharge(new FixedRandom(0.0)), "chance 0 never");
            Assert.AreEqual(1f, none.BeginSkill(wave, new FixedRandom(0.0)).OverchargeFactor, 1e-5);

            float[] chances = { 0.06f, 0.12f, 0.18f, 0.24f, 0.30f };
            for (int r = 1; r <= 5; r++)
            {
                var c = Sorcerer((PassiveId.Overcharge, r));
                Assert.IsTrue(c.RollOvercharge(new FixedRandom(0.0)), $"rank {r}: chance 1-equivalent always");
                Assert.IsTrue(c.RollOvercharge(new FixedRandom(chances[r - 1] - 0.005)), $"rank {r} inside");
                Assert.IsFalse(c.RollOvercharge(new FixedRandom(chances[r - 1])), $"rank {r} at boundary");
                Assert.AreEqual(PassiveTuning.OverchargeDamage, c.BeginSkill(wave, new FixedRandom(0.0)).OverchargeFactor, 1e-5);
                Assert.AreEqual(1f, c.BeginSkill(wave, new FixedRandom(0.99)).OverchargeFactor, 1e-5);
            }
        }

        [Test]
        public void ExtraProjectileAddsOneToProjectileSkillsWithInjectedRandomness()
        {
            var darts = Recipe(SkillCatalog.Sorcerer, "magic_darts");
            var spark = Recipe(SkillCatalog.Sorcerer, "focus_spark");
            var wave = Recipe(SkillCatalog.Sorcerer, "mana_wave");
            var beam = Recipe(SkillCatalog.Sorcerer, "mana_beam");
            var fan = Recipe(SkillCatalog.Marksman, "arrow_fan");

            Assert.AreEqual(0, Sorcerer().RollExtraProjectile(darts, new FixedRandom(0.0)), "chance 0 never");

            float[] chances = { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f };
            for (int r = 1; r <= 5; r++)
            {
                var c = Sorcerer((PassiveId.ExtraProjectile, r));
                Assert.AreEqual(1, c.RollExtraProjectile(darts, new FixedRandom(0.0)), $"rank {r}: chance 1-equivalent always");
                Assert.AreEqual(1, c.RollExtraProjectile(spark, new FixedRandom(chances[r - 1] - 0.01)), $"rank {r} inside");
                Assert.AreEqual(0, c.RollExtraProjectile(spark, new FixedRandom(chances[r - 1])), $"rank {r} at boundary");
                Assert.AreEqual(0, c.RollExtraProjectile(wave, new FixedRandom(0.0)), $"rank {r}: non-projectile wave");
                Assert.AreEqual(0, c.RollExtraProjectile(beam, new FixedRandom(0.0)), $"rank {r}: non-projectile beam");
            }

            var use = Sorcerer((PassiveId.ExtraProjectile, 5)).BeginSkill(darts, new FixedRandom(0.0));
            Assert.AreEqual(1, use.TakeExtraProjectile());
            Assert.AreEqual(0, use.TakeExtraProjectile(), "one extra projectile in total per use");

            var pulse = new SkillPulse(darts, 1);
            Assert.AreEqual(1, pulse.Advance(0));
            Assert.AreEqual(1, pulse.Advance(SkillTuning.MagicDartsGap));
            Assert.AreEqual(1, pulse.Advance(SkillTuning.MagicDartsGap));
            Assert.AreEqual(1, pulse.Advance(SkillTuning.MagicDartsGap), "extra dart loosed after the last at the recipe's gap");
            Assert.IsTrue(pulse.Done);

            CollectionAssert.AreEqual(new[] { -20f, -20f / 3f, 20f / 3f, 20f }, SkillRules.FanAngles(fan, 1), "extra arrow added to the fan");
        }

        [Test]
        public void OpenChannelRootsManaPrepAtZeroAndScalesWalkSpeedWithRanks()
        {
            Assert.AreEqual(0f, Sorcerer().OpenChannelFactor, 1e-5, "rank 0: cannot move during mana skill prep");
            float[] speed = { 0.50f, 0.55f, 0.60f, 0.65f, 0.70f };
            for (int r = 1; r <= 5; r++)
                Assert.AreEqual(speed[r - 1], Sorcerer((PassiveId.OpenChannel, r)).OpenChannelFactor, 1e-5, $"rank {r}");

            var beam = Recipe(SkillCatalog.Sorcerer, "mana_beam");
            var cast = new SkillCast(beam, 1f, 0.4f);
            Assert.IsTrue(cast.Preparing);
            cast.Advance(0.4f + beam.Prep);
            Assert.IsFalse(cast.Preparing, "prep ended once the first hit landed");

            var slash = Recipe(SkillCatalog.Warrior, "wide_slash");
            Assert.IsFalse(new SkillCast(slash, 1f, 0.4f).Preparing, "Prep == 0 is never rooted");
        }
    }
}
