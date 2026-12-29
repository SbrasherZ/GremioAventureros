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
            Assert.AreEqual(0.05f, b.Value(PassiveId.RightDistance), 1e-5);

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
            Assert.AreEqual(1.05f, c.RangeFactor(PassiveTuning.RightDistanceFrom + 0.1f), 1e-5);
            Assert.AreEqual(1.25f, Marksman((PassiveId.RightDistance, 5)).RangeFactor(30), 1e-5);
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

        static readonly PassiveId[] MarksmanPassives =
        {
            PassiveId.RightDistance, PassiveId.QuickHand, PassiveId.LightQuiver, PassiveId.SureStep,
            PassiveId.AlertFoot, PassiveId.SwiftFlight, PassiveId.ShortVolley, PassiveId.LongLeap,
        };

        [Test]
        public void MarksmanHasExactlyEightClassPassives()
        {
            var marksmanInCatalog = System.Array.FindAll(PassiveCatalog.All, d => d.Class == AdventurerClass.Marksman);
            Assert.AreEqual(8, marksmanInCatalog.Length);
            CollectionAssert.AreEquivalent(MarksmanPassives, System.Array.ConvertAll(marksmanInCatalog, d => d.Id));
            foreach (var d in marksmanInCatalog) Assert.AreEqual(PassiveTuning.Ranks, d.Values.Length, d.Id.ToString());
        }

        [Test]
        public void MarksmanPassivesAreUsableOnlyForMarksmanAndRefundedOnClassChange()
        {
            var other = new PassiveBuild();
            Assert.IsFalse(other.Usable(PassiveId.SwiftFlight));
            Assert.IsFalse(other.Usable(PassiveId.ShortVolley));
            Assert.IsFalse(other.Usable(PassiveId.LongLeap));
            var otherClasses = new[]
            {
                AdventurerClass.Warrior, AdventurerClass.Knight, AdventurerClass.Brawler,
                AdventurerClass.Thief, AdventurerClass.Sorcerer, AdventurerClass.Warlock, AdventurerClass.Healer,
            };
            foreach (var c in otherClasses)
            {
                other.SetClass(c);
                foreach (var p in MarksmanPassives)
                {
                    Assert.IsFalse(other.Usable(p), $"{p} unusable under {c}");
                    Assert.IsFalse(other.CanRaise(p), $"{p} cannot raise under {c}");
                }
            }

            var volley = Recipe(SkillCatalog.Marksman, "volley_burst");
            foreach (var dest in otherClasses)
            {
                var b = new PassiveBuild();
                b.SetClass(AdventurerClass.Marksman);
                foreach (var p in MarksmanPassives) Assert.IsTrue(b.Raise(p), p.ToString());
                b.Raise(PassiveId.SecondStep); // general passive stays
                Assert.AreEqual(MarksmanPassives.Length + 1, b.Spent);

                var combat = new PassiveCombat(b);
                Assert.AreEqual(1.06f, combat.ArrowSpeedFactor, 1e-5f);
                Assert.AreEqual(0.95f, combat.SkillCooldownFactor(volley), 1e-5f);
                Assert.AreEqual(0.3f, combat.DodgeReachBonus, 1e-5f);

                b.SetClass(dest);
                foreach (var p in MarksmanPassives)
                {
                    Assert.AreEqual(0, b.Rank(p), $"{p} refunded under {dest}");
                    Assert.AreEqual(0f, b.Value(p), 1e-5f);
                    Assert.IsFalse(b.CanRaise(p), $"{p} blocked under {dest}");
                }
                Assert.AreEqual(1, b.Rank(PassiveId.SecondStep), "general passive kept");
                Assert.AreEqual(1, b.Spent, "only general passive cost remains");
                Assert.AreEqual(1f, combat.RangeFactor(30), 1e-5f);
                Assert.AreEqual(1f, combat.QuickHandFactor, 1e-5f);
                Assert.AreEqual(1f, combat.QuiverFactor, 1e-5f);
                Assert.AreEqual(1f, combat.SureStepFactor, 1e-5f);
                combat.Repositioned(0);
                Assert.AreEqual(1f, combat.AlertShot(1), 1e-5f);
                Assert.AreEqual(1f, combat.ArrowSpeedFactor, 1e-5f);
                Assert.AreEqual(1f, combat.SkillCooldownFactor(volley), 1e-5f);
                Assert.AreEqual(0f, combat.DodgeReachBonus, 1e-5f);
            }
        }

        [Test]
        public void MarksmanModifiersReturnNeutralAtZeroAndExpectedValuesAtRankFive()
        {
            var volley = Recipe(SkillCatalog.Marksman, "volley_burst");
            var fallBack = Recipe(SkillCatalog.Marksman, "fall_back");

            var none = Marksman();
            Assert.AreEqual(1f, none.RangeFactor(30), 1e-5f);
            Assert.AreEqual(1f, none.QuickHandFactor, 1e-5f);
            Assert.AreEqual(1f, none.QuiverFactor, 1e-5f);
            Assert.AreEqual(1f, none.SureStepFactor, 1e-5f);
            Assert.AreEqual(1f, none.AlertShot(0), 1e-5f);
            Assert.AreEqual(1f, none.ArrowSpeedFactor, 1e-5f);
            Assert.AreEqual(1f, none.SkillCooldownFactor(volley), 1e-5f);
            Assert.AreEqual(1f, none.SkillCooldownFactor(fallBack), 1e-5f);
            Assert.AreEqual(1f, none.SkillCooldownFactor(null), 1e-5f);
            Assert.AreEqual(0f, none.DodgeReachBonus, 1e-5f);

            var max = Marksman(
                (PassiveId.SwiftFlight, 5),
                (PassiveId.ShortVolley, 5),
                (PassiveId.LongLeap, 5));
            Assert.AreEqual(1.30f, max.ArrowSpeedFactor, 1e-5f);
            Assert.AreEqual(0.75f, max.SkillCooldownFactor(volley), 1e-5f);
            Assert.AreEqual(1f, max.SkillCooldownFactor(fallBack), 1e-5f);
            Assert.AreEqual(1.5f, max.DodgeReachBonus, 1e-5f);
        }

        [Test]
        public void SwiftFlightRaisesArrowSpeedFactor()
        {
            Assert.AreEqual(1f, Marksman().ArrowSpeedFactor, 1e-5f);
            float[] expected = { 1.06f, 1.12f, 1.18f, 1.24f, 1.30f };
            for (int r = 1; r <= 5; r++)
                Assert.AreEqual(expected[r - 1], Marksman((PassiveId.SwiftFlight, r)).ArrowSpeedFactor, 1e-5f, $"rank {r}");
        }

        [Test]
        public void ShortVolleyCutsCooldownOfPhysicalMultiArrowSkillsOnly()
        {
            var volley = Recipe(SkillCatalog.Marksman, "volley_burst");
            var fan = Recipe(SkillCatalog.Marksman, "arrow_fan");
            var twin = Recipe(SkillCatalog.Marksman, "twin_bolts");
            var downpour = Recipe(SkillCatalog.Marksman, "feather_downpour");
            var fallBack = Recipe(SkillCatalog.Marksman, "fall_back");
            var darts = Recipe(SkillCatalog.Sorcerer, "magic_darts");

            var none = Marksman();
            foreach (var r in SkillCatalog.Marksman) Assert.AreEqual(1f, none.SkillCooldownFactor(r), 1e-5f, r.Id);
            Assert.AreEqual(1f, none.SkillCooldownFactor(darts), 1e-5f);
            Assert.AreEqual(1f, none.SkillCooldownFactor(null), 1e-5f);

            var rank1 = Marksman((PassiveId.ShortVolley, 1));
            Assert.AreEqual(0.95f, rank1.SkillCooldownFactor(volley), 1e-5f);
            Assert.AreEqual(0.95f, rank1.SkillCooldownFactor(fan), 1e-5f);
            Assert.AreEqual(0.95f, rank1.SkillCooldownFactor(twin), 1e-5f);
            Assert.AreEqual(0.95f, rank1.SkillCooldownFactor(downpour), 1e-5f);
            Assert.AreEqual(1f, rank1.SkillCooldownFactor(fallBack), 1e-5f);
            Assert.AreEqual(1f, rank1.SkillCooldownFactor(darts), 1e-5f);
            Assert.AreEqual(1f, rank1.SkillCooldownFactor(null), 1e-5f);

            var rank5 = Marksman((PassiveId.ShortVolley, 5));
            Assert.AreEqual(0.75f, rank5.SkillCooldownFactor(volley), 1e-5f);
            Assert.AreEqual(0.75f, rank5.SkillCooldownFactor(fan), 1e-5f);
            Assert.AreEqual(0.75f, rank5.SkillCooldownFactor(twin), 1e-5f);
            Assert.AreEqual(0.75f, rank5.SkillCooldownFactor(downpour), 1e-5f);
            Assert.AreEqual(1f, rank5.SkillCooldownFactor(fallBack), 1e-5f);
            Assert.AreEqual(1f, rank5.SkillCooldownFactor(darts), 1e-5f);
            Assert.AreEqual(1f, rank5.SkillCooldownFactor(null), 1e-5f);

            var bar = new SkillBar(SkillCatalog.Marksman);
            var vigor = new Vigor(100);
            Assert.AreEqual(SkillRefusal.None, bar.Use(0, vigor, 10, cooldownFactor: rank5.SkillCooldownFactor(bar.Slots[0])));
            Assert.AreEqual(volley.Cooldown * 0.75f, bar.CooldownLeft(0, 10), 1e-4f);
            Assert.AreEqual(SkillRefusal.None, bar.Use(3, vigor, 10, cooldownFactor: rank5.SkillCooldownFactor(bar.Slots[3])));
            Assert.AreEqual(fallBack.Cooldown, bar.CooldownLeft(3, 10), 1e-4f);
        }

        [Test]
        public void LongLeapAddsDodgeReachBonusWithoutChangingCombatRulesDodgeDistance()
        {
            Assert.AreEqual(0f, Marksman().DodgeReachBonus, 1e-5f);
            float[] expected = { 0.3f, 0.6f, 0.9f, 1.2f, 1.5f };
            for (int r = 1; r <= 5; r++)
                Assert.AreEqual(expected[r - 1], Marksman((PassiveId.LongLeap, r)).DodgeReachBonus, 1e-5f, $"rank {r}");

            var b = new PassiveBuild();
            b.SetClass(AdventurerClass.Marksman);
            for (int i = 0; i < 5; i++) Assert.IsTrue(b.Raise(PassiveId.LongLeap));
            var c = new PassiveCombat(b);
            Assert.AreEqual(1.5f, c.DodgeReachBonus, 1e-5f);
            b.SetClass(AdventurerClass.Warrior);
            Assert.AreEqual(0f, c.DodgeReachBonus, 1e-5f);

            var bow = WeaponGenerator.Generate(WeaponFamily.Bow, 7919, null, Rarity.Common);
            var light = new Loadout(bow, null, Armour.Cloth);
            var heavy = new Loadout(WeaponGenerator.Generate(WeaponFamily.Sword, 7919, null, Rarity.Common),
                WeaponGenerator.Generate(WeaponFamily.Shield, 7919, null, Rarity.Common), Armour.Plate);
            float Step(Loadout l) => CombatTuning.DodgeDistance * (CombatTuning.DodgeDistanceBase + CombatTuning.DodgeDistancePerKg * l.Weight);
            Assert.AreEqual(Step(light), CombatRules.DodgeDistance(light), 1e-5f);
            Assert.AreEqual(Step(heavy), CombatRules.DodgeDistance(heavy), 1e-5f);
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
            Assert.AreEqual(0.8f, c.DamageTakenFactor(true, float.PositiveInfinity), 1e-5);
            Assert.AreEqual(0.97f, c.DamageTakenFactor(false, PassiveTuning.BackToBackRange), 1e-5);
            Assert.AreEqual(1f, c.DamageTakenFactor(false, PassiveTuning.BackToBackRange + 0.1f), 1e-5);
        }

        [Test]
        public void SecondWindHealsAtTheThresholdOnceEveryFiveMinutes()
        {
            var c = With((PassiveId.SecondWind, 1));
            Assert.AreEqual(0, c.SecondWind(13, 100, 0), "above 12 %");
            Assert.AreEqual(15, c.SecondWind(11.9f, 100, 0), 1e-4);
            Assert.AreEqual(0, c.SecondWind(11.9f, 100, PassiveTuning.SecondWindCooldown - 1), "on cooldown");
            Assert.AreEqual(15, c.SecondWind(11.9f, 100, PassiveTuning.SecondWindCooldown), 1e-4);
            Assert.AreEqual(0, c.SecondWind(0, 100, 10000), "too late once dead");
            Assert.AreEqual(25, With((PassiveId.SecondWind, 5)).SecondWind(19.9f, 100, 0), 1e-4);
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
            Assert.AreEqual(1.125f, a.SpeedFactor(50, 100), 1e-5);
            Assert.AreEqual(1.25f, a.SpeedFactor(0, 100), 1e-5);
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
            Assert.AreEqual("Brazo de Muralla", DisplayText.Of(PassiveId.BulwarkArm));
            Assert.AreEqual("Escudo Hondo", DisplayText.Of(PassiveId.DeepShield));
            Assert.AreEqual("Inamovible", DisplayText.Of(PassiveId.Immovable));
            Assert.AreEqual("Hábito de Hierro", DisplayText.Of(PassiveId.IronHabit));
            Assert.AreEqual("Voz de Mando", DisplayText.Of(PassiveId.CommandVoice));
            Assert.AreEqual("Filo tras el Escudo", DisplayText.Of(PassiveId.ShieldEdge));
            Assert.AreEqual("Baluarte Vivo", DisplayText.Of(PassiveId.LivingBulwark));
            Assert.AreEqual("Golpe Seco", DisplayText.Of(PassiveId.DryBlow));
            Assert.AreEqual("Pasos Mudos", DisplayText.Of(PassiveId.SilentSteps));
            Assert.AreEqual("Ventaja", DisplayText.Of(PassiveId.Advantage));
            Assert.AreEqual("Pulso Frío", DisplayText.Of(PassiveId.ColdPulse));
            Assert.AreEqual("Punto Vital", DisplayText.Of(PassiveId.VitalPoint));
            Assert.AreEqual("Reflejos", DisplayText.Of(PassiveId.Reflexes));
            Assert.AreEqual("Mano Suelta", DisplayText.Of(PassiveId.LooseHand));
            Assert.AreEqual("Desvanecer", DisplayText.Of(PassiveId.Vanish));
            Assert.AreEqual("Sin Peso", DisplayText.Of(PassiveId.Weightless));
            Assert.AreEqual("Distancia Justa", DisplayText.Of(PassiveId.RightDistance));
            Assert.AreEqual("Mano Rápida", DisplayText.Of(PassiveId.QuickHand));
            Assert.AreEqual("Carcaj Ligero", DisplayText.Of(PassiveId.LightQuiver));
            Assert.AreEqual("Paso Firme", DisplayText.Of(PassiveId.SureStep));
            Assert.AreEqual("Pie Atento", DisplayText.Of(PassiveId.AlertFoot));
            Assert.AreEqual("Vuelo Veloz", DisplayText.Of(PassiveId.SwiftFlight));
            Assert.AreEqual("Tanda Corta", DisplayText.Of(PassiveId.ShortVolley));
            Assert.AreEqual("Salto Largo", DisplayText.Of(PassiveId.LongLeap));
            Assert.AreEqual("Manos Tibias", DisplayText.Of(PassiveId.WarmHands));
            Assert.AreEqual("Palabra Breve", DisplayText.Of(PassiveId.BriefWord));
            Assert.AreEqual("Triaje", DisplayText.Of(PassiveId.Triage));
            Assert.AreEqual("Amparo Largo", DisplayText.Of(PassiveId.LongBlessing));
            Assert.AreEqual("Mano Limpia", DisplayText.Of(PassiveId.CleanHands));
            Assert.AreEqual("Mano Firme", DisplayText.Of(PassiveId.SteadyHands));
            Assert.AreEqual("Fuente Serena", DisplayText.Of(PassiveId.SereneSpring));
            Assert.AreEqual("Luz Severa", DisplayText.Of(PassiveId.SternLight));
            Assert.AreEqual("Respiración Honda", DisplayText.Of(PassiveId.DeepBreath));
            Assert.AreEqual("Ki Latente", DisplayText.Of(PassiveId.LatentKi));
            Assert.AreEqual("Antebrazos", DisplayText.Of(PassiveId.Forearms));
            Assert.AreEqual("Nudillos de Piedra", DisplayText.Of(PassiveId.StoneKnuckles));
            Assert.AreEqual("Puño Cargado", DisplayText.Of(PassiveId.ChargedFist));
            Assert.AreEqual("Impulso", DisplayText.Of(PassiveId.BrawlerMomentum));
            Assert.AreEqual("Desliz", DisplayText.Of(PassiveId.Slip));
            Assert.AreEqual("Contrapaso", DisplayText.Of(PassiveId.Counterstep));
            Assert.AreEqual("Sombra Persistente", DisplayText.Of(PassiveId.LingeringShadow));
            Assert.AreEqual("Ceniza Fría", DisplayText.Of(PassiveId.ColdAsh));
            Assert.AreEqual("Sed", DisplayText.Of(PassiveId.Thirst));
            Assert.AreEqual("Carne como Moneda", DisplayText.Of(PassiveId.FleshAsCoin));
            Assert.AreEqual("Deuda Carmesí", DisplayText.Of(PassiveId.CrimsonDebt));
            Assert.AreEqual("Maldición Honda", DisplayText.Of(PassiveId.DeepCurse));
            Assert.AreEqual("Ocaso Largo", DisplayText.Of(PassiveId.LongDusk));
            Assert.AreEqual("Contagio", DisplayText.Of(PassiveId.Contagion));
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
                Assert.AreEqual(1.05f, c.ConcentrationFactor(10), 1e-5);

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
            float[] expected = { 1.05f, 1.10f, 1.15f, 1.20f, 1.25f };
            for (int r = 1; r <= 5; r++)
                Assert.AreEqual(expected[r - 1], Sorcerer((PassiveId.Concentration, r)).ConcentrationFactor(0), 1e-5, $"rank {r}");

            var c = Sorcerer((PassiveId.Concentration, 5));
            c.TookHit(10);
            Assert.AreEqual(1f, c.ConcentrationFactor(10), 1e-5);
            Assert.AreEqual(1f, c.ConcentrationFactor(10 + PassiveTuning.ConcentrationDelay - 0.01), 1e-5);
            Assert.AreEqual(1.25f, c.ConcentrationFactor(10 + PassiveTuning.ConcentrationDelay), 1e-5);
            c.TookHit(20);
            Assert.AreEqual(1f, c.ConcentrationFactor(20.5), 1e-5);
            c.Reset();
            Assert.AreEqual(1.25f, c.ConcentrationFactor(20.5), 1e-5, "new wave clears hit timer");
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
            var orbUse = top.BeginSkill(Recipe(SkillCatalog.Sorcerer, "arcane_orb"), new FixedRandom(0.99));
            Assert.AreEqual(10f, orbUse.RecordHits(3), 1e-5, "three hits at once grants once");
            Assert.AreEqual(0f, orbUse.RecordHits(1), 1e-5);
        }

        [Test]
        public void LongWaveExtendsSkillRangeWithoutChangingRadius()
        {
            Assert.AreEqual(1f, Sorcerer().SkillRangeFactor, 1e-5);
            float[] factor = { 1.05f, 1.10f, 1.15f, 1.20f, 1.25f };
            for (int r = 1; r <= 5; r++)
                Assert.AreEqual(factor[r - 1], Sorcerer((PassiveId.LongWave, r)).SkillRangeFactor, 1e-5, $"rank {r}");

            var top = Sorcerer((PassiveId.LongWave, 5));
            var cone = new SkillRecipe { Shape = SkillShape.Cone, Range = 6, Angle = 90 }; // no base class keeps a ranged cone since Onda de Maná left
            Assert.IsFalse(SkillRules.Reaches(cone, 25, 6.2f, 0, 1f));
            Assert.IsTrue(SkillRules.Reaches(cone, 25, 7.4f, 0, top.SkillRangeFactor));
            Assert.IsFalse(SkillRules.Reaches(cone, 25, 7.6f, 0, top.SkillRangeFactor));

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
        public void LongWaveExtendsProvokeRangeWithoutChangingGroundRadius()
        {
            var challenge = Recipe(SkillCatalog.Knight, "challenge"); // Area, Range = ProvokeRadius (8 m)
            var top = Sorcerer((PassiveId.LongWave, 5));            // +25 % -> 10 m
            Assert.IsFalse(SkillRules.Reaches(challenge, 0, SkillTuning.ProvokeRadius + 0.5f, 0, 1f));
            Assert.IsTrue(SkillRules.Reaches(challenge, 0, SkillTuning.ProvokeRadius * top.SkillRangeFactor, 0, top.SkillRangeFactor));
            Assert.IsFalse(SkillRules.Reaches(challenge, 0, SkillTuning.ProvokeRadius * top.SkillRangeFactor + 0.1f, 0, top.SkillRangeFactor));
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
            var wave = Recipe(SkillCatalog.Sorcerer, "arcane_orb");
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

#if UNITY_5_3_OR_NEWER // compares the last bit of a float, which Unity's Mono rounds in its own way
        [Test]
        public void ExtraProjectileAddsOneToProjectileSkillsWithInjectedRandomness()
        {
            var darts = Recipe(SkillCatalog.Sorcerer, "magic_darts");
            var spark = Recipe(SkillCatalog.Sorcerer, "focus_spark");
            var wave = Recipe(SkillCatalog.Sorcerer, "arcane_orb");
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
                Assert.AreEqual(0, c.RollExtraProjectile(wave, new FixedRandom(0.0)), $"rank {r}: non-projectile orb");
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
#endif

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

        static PassiveCombat Knight(params (PassiveId p, int rank)[] ranks)
        {
            var b = new PassiveBuild();
            b.SetClass(AdventurerClass.Knight);
            foreach (var (p, rank) in ranks) for (int i = 0; i < rank; i++) Assert.IsTrue(b.Raise(p), $"{p} rank {i + 1}");
            return new PassiveCombat(b);
        }

        static readonly PassiveId[] KnightPassives =
        {
            PassiveId.BulwarkArm, PassiveId.DeepShield, PassiveId.Immovable, PassiveId.IronHabit,
            PassiveId.CommandVoice, PassiveId.ShieldEdge, PassiveId.LivingBulwark, PassiveId.DryBlow,
        };

        [Test]
        public void KnightHasExactlyEightClassPassives()
        {
            var knightInCatalog = System.Array.FindAll(PassiveCatalog.All, d => d.Class == AdventurerClass.Knight);
            Assert.AreEqual(8, knightInCatalog.Length);
            CollectionAssert.AreEquivalent(KnightPassives, System.Array.ConvertAll(knightInCatalog, d => d.Id));
            foreach (var d in knightInCatalog) Assert.AreEqual(PassiveTuning.Ranks, d.Values.Length, d.Id.ToString());
        }

        [Test]
        public void KnightPassivesAreUsableOnlyForKnightAndRefundedOnClassChange()
        {
            var other = new PassiveBuild();
            Assert.IsFalse(other.Usable(PassiveId.BulwarkArm));
            foreach (var c in new[] { AdventurerClass.Warrior, AdventurerClass.Marksman, AdventurerClass.Sorcerer })
            {
                other.SetClass(c);
                foreach (var p in KnightPassives)
                {
                    Assert.IsFalse(other.Usable(p), $"{p} unusable under {c}");
                    Assert.IsFalse(other.CanRaise(p), $"{p} cannot raise under {c}");
                }
            }

            foreach (var dest in new[] { AdventurerClass.Warrior, AdventurerClass.Marksman, AdventurerClass.Sorcerer })
            {
                var b = new PassiveBuild();
                b.SetClass(AdventurerClass.Knight);
                foreach (var p in KnightPassives) Assert.IsTrue(b.Raise(p), p.ToString());
                b.Raise(PassiveId.SecondStep); // general passive stays
                int spentByKnight = b.Spent;
                Assert.AreEqual(KnightPassives.Length + 1, spentByKnight);

                var combat = new PassiveCombat(b);
                Assert.AreEqual(0.94f, combat.BlockVigorFactor, 1e-5f);

                b.SetClass(dest);
                foreach (var p in KnightPassives)
                {
                    Assert.AreEqual(0, b.Rank(p), $"{p} refunded under {dest}");
                    Assert.AreEqual(0f, b.Value(p), 1e-5f);
                    Assert.IsFalse(b.CanRaise(p), $"{p} blocked under {dest}");
                }
                Assert.AreEqual(1, b.Rank(PassiveId.SecondStep), "general passive kept");
                Assert.AreEqual(1, b.Spent, "only general passive cost remains");
                Assert.AreEqual(1f, combat.BlockVigorFactor, 1e-5f);
                Assert.AreEqual(0f, combat.BlockReductionBonus, 1e-5f);
                Assert.AreEqual(1f, combat.PoiseFactor, 1e-5f);
                Assert.AreEqual(1f, combat.HeavyPenaltyFactor, 1e-5f);
                Assert.AreEqual(0f, combat.CommandSeconds, 1e-5f);
                combat.Blocked(0);
                Assert.AreEqual(1f, combat.ConsumeShieldEdge(1), 1e-5f);
                Assert.AreEqual(1f, combat.MaxHealthFactor(true), 1e-5f);
                Assert.AreEqual(0f, combat.StunBonus, 1e-5f);
            }
        }

        [Test]
        public void KnightModifiersReturnNeutralAtZeroAndExpectedValuesAtRankFive()
        {
            var none = Knight();
            Assert.AreEqual(1f, none.BlockVigorFactor, 1e-5f);
            Assert.AreEqual(0f, none.BlockReductionBonus, 1e-5f);
            Assert.AreEqual(1f, none.PoiseFactor, 1e-5f);
            Assert.AreEqual(1f, none.HeavyPenaltyFactor, 1e-5f);
            Assert.AreEqual(0f, none.CommandSeconds, 1e-5f);
            Assert.AreEqual(1f, none.ConsumeShieldEdge(0), 1e-5f);
            Assert.AreEqual(1f, none.MaxHealthFactor(false), 1e-5f);
            Assert.AreEqual(1f, none.MaxHealthFactor(true), 1e-5f);
            Assert.AreEqual(0f, none.StunBonus, 1e-5f);

            var max = Knight(
                (PassiveId.BulwarkArm, 5),
                (PassiveId.DeepShield, 5),
                (PassiveId.Immovable, 5));
            Assert.AreEqual(0.70f, max.BlockVigorFactor, 1e-5f);
            Assert.AreEqual(0.15f, max.BlockReductionBonus, 1e-5f);
            Assert.AreEqual(1.40f, max.PoiseFactor, 1e-5f);

            var max2 = Knight(
                (PassiveId.IronHabit, 5),
                (PassiveId.CommandVoice, 5),
                (PassiveId.LivingBulwark, 5));
            Assert.AreEqual(0.50f, max2.HeavyPenaltyFactor, 1e-5f);
            Assert.AreEqual(5f, max2.CommandSeconds, 1e-5f);
            Assert.AreEqual(1f, max2.MaxHealthFactor(false), 1e-5f);
            Assert.AreEqual(1.20f, max2.MaxHealthFactor(true), 1e-5f);

            var max3 = Knight((PassiveId.ShieldEdge, 5), (PassiveId.DryBlow, 5));
            max3.Blocked(10);
            Assert.AreEqual(1.50f, max3.ConsumeShieldEdge(10), 1e-5f);
            Assert.AreEqual(0.5f, max3.StunBonus, 1e-5f);
        }

        [Test]
        public void CommandVoiceExtendsProvokeOnCommonAndBossTargets()
        {
            for (int r = 1; r <= 5; r++)
            {
                var c = Knight((PassiveId.CommandVoice, r));
                Assert.AreEqual(SkillTuning.ProvokeSeconds + r,
                    SkillRules.ProvokeSeconds(isBoss: false, now: 10, bossImmuneUntil: double.NegativeInfinity, bonusSeconds: c.CommandSeconds), 1e-5f, $"common rank {r}");
                Assert.AreEqual(SkillTuning.BossProvokeSeconds + r,
                    SkillRules.ProvokeSeconds(isBoss: true, now: 10, bossImmuneUntil: double.NegativeInfinity, bonusSeconds: c.CommandSeconds), 1e-5f, $"boss rank {r}");
                Assert.AreEqual(0f,
                    SkillRules.ProvokeSeconds(isBoss: true, now: 10, bossImmuneUntil: 15, bonusSeconds: c.CommandSeconds), 1e-5f, $"immune boss rank {r}");
            }
        }

        [Test]
        public void BulwarkArmAndDeepShieldHookCombatRulesDefend()
        {
            var guard = (reduction: CombatTuning.WeaponReduction, vigorPerDamage: 1f); // 0.70 base
            var baseVigor = new Vigor(100);
            var bulwarkVigor = new Vigor(100);
            var bulwark = Knight((PassiveId.BulwarkArm, 5));
            Assert.AreEqual(DefenceResult.Blocked, CombatRules.Defend(20, false, false, false, false, true, true, 1, false, guard, baseVigor, 0, out float baseTaken));
            Assert.AreEqual(DefenceResult.Blocked, CombatRules.Defend(20, false, false, false, false, true, true, 1, false, guard, bulwarkVigor, 0, out float bulwarkTaken,
                costFactor: bulwark.BlockVigorFactor));
            Assert.AreEqual(baseTaken, bulwarkTaken, 1e-4f);
            Assert.AreEqual((100 - baseVigor.Current) * 0.70f, 100 - bulwarkVigor.Current, 1e-3f);

            // DeepShield: 0.70 -> 0.85 at rank 5; 0.85 (two-handed) + 0.15 capped at 0.95; shield 1.0 stays 1.0.
            var deep = Knight((PassiveId.DeepShield, 5));
            CombatRules.Defend(100, false, false, false, false, true, true, 1, false, guard, new Vigor(200), 0, out float weaponTaken,
                blockReductionBonus: deep.BlockReductionBonus);
            Assert.AreEqual(15f, weaponTaken, 1e-3f);

            var twoHanded = (reduction: CombatTuning.TwoHandedReduction, vigorPerDamage: 1f); // 0.85 + 0.15 -> capped at 0.95
            CombatRules.Defend(100, false, false, false, false, true, true, 1, false, twoHanded, new Vigor(200), 0, out float twoTaken,
                blockReductionBonus: deep.BlockReductionBonus);
            Assert.AreEqual(100f * (1f - CombatTuning.MaxBlockReduction), twoTaken, 1e-3f);

            var shield = (reduction: CombatTuning.ShieldReduction, vigorPerDamage: 1f);
            CombatRules.Defend(100, false, false, false, false, true, true, 1, false, shield, new Vigor(200), 0, out float shieldTaken,
                blockReductionBonus: deep.BlockReductionBonus);
            Assert.AreEqual(0f, shieldTaken, 1e-3f, "shield 100% absorption is not lowered by the 95% cap");
        }

        [Test]
        public void LivingBulwarkRaisesMaxHealthWithShieldOrHeavyAndRescalesHealthSafely()
        {
            Assert.AreEqual(1f, Knight().MaxHealthFactor(true), 1e-5f, "rank 0 gives 1");
            Assert.AreEqual(1f, Knight().MaxHealthFactor(false), 1e-5f);

            float[] expected = { 1.04f, 1.08f, 1.12f, 1.16f, 1.20f };
            for (int r = 1; r <= 5; r++)
            {
                var c = Knight((PassiveId.LivingBulwark, r));
                Assert.AreEqual(1f, c.MaxHealthFactor(false), 1e-5f, $"rank {r} without shield or heavy");
                Assert.AreEqual(expected[r - 1], c.MaxHealthFactor(true), 1e-5f, $"rank {r} with shield or heavy");
            }

            // Loadout combinations: shield alone, Heavy alone, both, neither.
            var dagger = WeaponGenerator.Generate(WeaponFamily.Dagger, 7919, null, Rarity.Common);
            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 7919, null, Rarity.Common);
            var mace = WeaponGenerator.Generate(WeaponFamily.Mace, 7919, null, Rarity.Common);
            var shield = WeaponGenerator.Generate(WeaponFamily.Shield, 7919, null, Rarity.Common);

            var lightNoShield = new Loadout(dagger, null, Armour.Cloth);
            var mediumNoShield = new Loadout(sword, null, Armour.Mail);
            var shieldNotHeavy = new Loadout(sword, shield, Armour.Cloth);
            var heavyNoShield = new Loadout(mace, null, Armour.Plate);
            var heavyWithShield = new Loadout(sword, shield, Armour.Plate);

            Assert.IsFalse(lightNoShield.HasShield);
            Assert.AreNotEqual(WeightClass.Heavy, lightNoShield.WeightClass);
            Assert.IsFalse(mediumNoShield.HasShield);
            Assert.AreNotEqual(WeightClass.Heavy, mediumNoShield.WeightClass);
            Assert.IsTrue(shieldNotHeavy.HasShield);
            Assert.AreNotEqual(WeightClass.Heavy, shieldNotHeavy.WeightClass);
            Assert.IsFalse(heavyNoShield.HasShield);
            Assert.AreEqual(WeightClass.Heavy, heavyNoShield.WeightClass);
            Assert.IsTrue(heavyWithShield.HasShield);
            Assert.AreEqual(WeightClass.Heavy, heavyWithShield.WeightClass);

            var top = Knight((PassiveId.LivingBulwark, 5));
            bool Active(Loadout l) => l.HasShield || l.WeightClass == WeightClass.Heavy;
            Assert.AreEqual(1f, top.MaxHealthFactor(Active(lightNoShield)), 1e-5f);
            Assert.AreEqual(1f, top.MaxHealthFactor(Active(mediumNoShield)), 1e-5f);
            Assert.AreEqual(1.20f, top.MaxHealthFactor(Active(shieldNotHeavy)), 1e-5f);
            Assert.AreEqual(1.20f, top.MaxHealthFactor(Active(heavyNoShield)), 1e-5f);
            Assert.AreEqual(1.20f, top.MaxHealthFactor(Active(heavyWithShield)), 1e-5f);

            // Health rescaling keeps share, caps at newMax, keeps a living fighter above 0 and leaves a dead one at 0.
            Assert.AreEqual(120f, PassiveCombat.RescaleHealth(100f, 100f, 120f), 1e-5f);
            Assert.AreEqual(100f, PassiveCombat.RescaleHealth(120f, 120f, 100f), 1e-5f);
            Assert.AreEqual(60f, PassiveCombat.RescaleHealth(50f, 100f, 120f), 1e-5f);
            Assert.AreEqual(50f, PassiveCombat.RescaleHealth(60f, 120f, 100f), 1e-5f);
            Assert.AreEqual(100f, PassiveCombat.RescaleHealth(150f, 120f, 100f), 1e-5f, "never exceeds newMax");
            Assert.Greater(PassiveCombat.RescaleHealth(0.1f, 120f, 100f), 0f, "living fighter stays alive");
            Assert.Greater(PassiveCombat.RescaleHealth(float.Epsilon, 120f, 100f), 0f, "subnormal living health stays positive");
            Assert.AreEqual(0f, PassiveCombat.RescaleHealth(0f, 120f, 100f), 1e-5f, "dead stays dead");
        }

        [Test]
        public void ImmovableAndIronHabitScalePoiseAndHeavyDodgeTime()
        {
            var immovable = Knight((PassiveId.Immovable, 5));
            float baseRatio = CombatRules.ShoveRatio(100f, 95f, 10f);
            float raisedRatio = CombatRules.ShoveRatio(100f, 95f, 10f, poiseFactor: immovable.PoiseFactor);
            Assert.AreEqual(baseRatio / 1.40f, raisedRatio, 1e-5f);

            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 7919, null, Rarity.Common);
            var shield = WeaponGenerator.Generate(WeaponFamily.Shield, 7919, null, Rarity.Common);
            var heavyLoadout = new Loadout(sword, shield, Armour.Plate);
            Assert.AreEqual(WeightClass.Heavy, heavyLoadout.WeightClass);

            var iron = Knight((PassiveId.IronHabit, 5));
            float fullDodge = CombatRules.DodgeTime(heavyLoadout);
            float reducedDodge = CombatRules.DodgeTime(heavyLoadout, iron.HeavyPenaltyFactor);
            Assert.Greater(fullDodge, CombatTuning.DodgeTime);
            Assert.AreEqual((fullDodge + CombatTuning.DodgeTime) * 0.5f, reducedDodge, 1e-5f, "half of what the weight adds");

            var lightLoadout = new Loadout(WeaponGenerator.Generate(WeaponFamily.Dagger, 7919, null, Rarity.Common), null, Armour.Cloth);
            Assert.AreEqual(WeightClass.Light, lightLoadout.WeightClass);
            Assert.AreEqual(CombatRules.DodgeTime(lightLoadout), CombatRules.DodgeTime(lightLoadout, iron.HeavyPenaltyFactor), 1e-5f);

            // Hábito de Hierro also speeds walking and dash reach, +20 % at rank 5, only with heavy gear.
            Assert.AreEqual(1.2f, iron.IronHabitMove(true), 1e-5f);
            Assert.AreEqual(1f, iron.IronHabitMove(false), 1e-5f);
            Assert.AreEqual(1f, Knight().IronHabitMove(true), 1e-5f);
        }

        [Test]
        public void ShieldEdgeArmsOnBlockConsumesOnceAndExpiresAfterWindow()
        {
            Assert.AreEqual(5f, PassiveTuning.ShieldEdgeWindow, 1e-5f);
            var c = Knight((PassiveId.ShieldEdge, 2)); // +20 %
            Assert.AreEqual(1f, c.ConsumeShieldEdge(0), 1e-5f, "not armed");

            c.Blocked(10);
            Assert.AreEqual(1.20f, c.ConsumeShieldEdge(10 + PassiveTuning.ShieldEdgeWindow), 1e-5f, "at exact window end");
            Assert.AreEqual(1f, c.ConsumeShieldEdge(10.5), 1e-5f, "consumed once");

            c.Blocked(20);
            Assert.AreEqual(1f, c.ConsumeShieldEdge(20 + PassiveTuning.ShieldEdgeWindow + 0.01), 1e-5f, "expired after 5 s");

            var top = Knight((PassiveId.ShieldEdge, 5));
            top.Blocked(0);
            top.Reset();
            Assert.AreEqual(1f, top.ConsumeShieldEdge(1), 1e-5f, "Reset clears armed state");

            // Non-damaging skill (never calls TakeShieldEdge) leaves it armed; multi-hit skill keeps the factor across hits.
            top.Blocked(30);
            var stanceUse = top.BeginSkill(Recipe(SkillCatalog.Knight, "iron_stance"), new FixedRandom(0.99));
            var slamUse = top.BeginSkill(Recipe(SkillCatalog.Knight, "shield_slam"), new FixedRandom(0.99));
            Assert.AreEqual(1.50f, slamUse.TakeShieldEdge(32), 1e-5f);
            Assert.AreEqual(1.50f, slamUse.TakeShieldEdge(32.5), 1e-5f, "same skill use keeps its bonus across hits");
            Assert.AreEqual(1f, top.ConsumeShieldEdge(33), 1e-5f, "consumed by that skill use");
            Assert.NotNull(stanceUse);
        }

        static PassiveCombat Thief(params (PassiveId p, int rank)[] ranks)
        {
            var b = new PassiveBuild();
            b.SetClass(AdventurerClass.Thief);
            foreach (var (p, rank) in ranks) for (int i = 0; i < rank; i++) Assert.IsTrue(b.Raise(p), $"{p} rank {i + 1}");
            return new PassiveCombat(b);
        }

        static readonly PassiveId[] ThiefPassives =
        {
            PassiveId.SilentSteps, PassiveId.Advantage, PassiveId.ColdPulse, PassiveId.VitalPoint,
            PassiveId.Reflexes, PassiveId.LooseHand, PassiveId.Vanish, PassiveId.Weightless,
        };

        [Test]
        public void ThiefHasExactlyEightClassPassives()
        {
            var thiefInCatalog = System.Array.FindAll(PassiveCatalog.All, d => d.Class == AdventurerClass.Thief);
            Assert.AreEqual(8, thiefInCatalog.Length);
            CollectionAssert.AreEquivalent(ThiefPassives, System.Array.ConvertAll(thiefInCatalog, d => d.Id));
            foreach (var d in thiefInCatalog) Assert.AreEqual(PassiveTuning.Ranks, d.Values.Length, d.Id.ToString());
        }

        [Test]
        public void ThiefPassivesAreUsableOnlyForThiefAndRefundedOnClassChange()
        {
            var other = new PassiveBuild();
            Assert.IsFalse(other.Usable(PassiveId.SilentSteps));
            var otherClasses = new[] { AdventurerClass.Warrior, AdventurerClass.Knight, AdventurerClass.Marksman, AdventurerClass.Sorcerer };
            foreach (var c in otherClasses)
            {
                other.SetClass(c);
                foreach (var p in ThiefPassives)
                {
                    Assert.IsFalse(other.Usable(p), $"{p} unusable under {c}");
                    Assert.IsFalse(other.CanRaise(p), $"{p} cannot raise under {c}");
                }
            }

            var thrown = Recipe(SkillCatalog.Thief, "thrown_dagger");
            foreach (var dest in otherClasses)
            {
                var b = new PassiveBuild();
                b.SetClass(AdventurerClass.Thief);
                foreach (var p in ThiefPassives) Assert.IsTrue(b.Raise(p), p.ToString());
                b.Raise(PassiveId.SecondStep); // general passive stays
                Assert.AreEqual(ThiefPassives.Length + 1, b.Spent);

                var combat = new PassiveCombat(b);
                Assert.AreEqual(0.6f, combat.StealthBonus, 1e-5f);

                b.SetClass(dest);
                foreach (var p in ThiefPassives)
                {
                    Assert.AreEqual(0, b.Rank(p), $"{p} refunded under {dest}");
                    Assert.AreEqual(0f, b.Value(p), 1e-5f);
                    Assert.IsFalse(b.CanRaise(p), $"{p} blocked under {dest}");
                }
                Assert.AreEqual(1, b.Rank(PassiveId.SecondStep), "general passive kept");
                Assert.AreEqual(1, b.Spent, "only general passive cost remains");
                Assert.AreEqual(0f, combat.StealthBonus, 1e-5f);
                Assert.AreEqual(1f, combat.BehindDamageFactor(true), 1e-5f);
                Assert.AreEqual(1f, combat.CritMultiplierFactor, 1e-5f);
                Assert.AreEqual(0f, combat.CritChanceBonus(true), 1e-5f);
                Assert.AreEqual(0f, combat.ReflexesSeconds, 1e-5f);
                Assert.AreEqual(1f, combat.SkillCooldownFactor(thrown), 1e-5f);
                Assert.AreEqual(0f, combat.VanishOnKill(0), 1e-5f);
                Assert.AreEqual(0f, combat.LightDodgeBonus, 1e-5f);
            }
        }

        [Test]
        public void ThiefModifiersReturnNeutralAtZeroAndExpectedValuesAtRankFive()
        {
            var thrown = Recipe(SkillCatalog.Thief, "thrown_dagger");
            var smoke = Recipe(SkillCatalog.Thief, "smoke_veil");
            var stab = Recipe(SkillCatalog.Thief, "double_stab");

            var none = Thief();
            Assert.AreEqual(0f, none.StealthBonus, 1e-5f);
            Assert.AreEqual(1f, none.BehindDamageFactor(false), 1e-5f);
            Assert.AreEqual(1f, none.BehindDamageFactor(true), 1e-5f);
            Assert.AreEqual(1f, none.CritMultiplierFactor, 1e-5f);
            Assert.AreEqual(0f, none.CritChanceBonus(false), 1e-5f);
            Assert.AreEqual(0f, none.CritChanceBonus(true), 1e-5f);
            Assert.AreEqual(0f, none.ReflexesSeconds, 1e-5f);
            Assert.AreEqual(1f, none.SkillCooldownFactor(thrown), 1e-5f);
            Assert.AreEqual(1f, none.SkillCooldownFactor(smoke), 1e-5f);
            Assert.AreEqual(0f, none.VanishOnKill(0), 1e-5f);
            Assert.AreEqual(0f, none.LightDodgeBonus, 1e-5f);

            var max1 = Thief(
                (PassiveId.SilentSteps, 5),
                (PassiveId.Advantage, 5),
                (PassiveId.ColdPulse, 5));
            Assert.AreEqual(3f, max1.StealthBonus, 1e-5f);
            Assert.AreEqual(1f, max1.BehindDamageFactor(false), 1e-5f);
            Assert.AreEqual(1.20f, max1.BehindDamageFactor(true), 1e-5f);
            Assert.AreEqual(1.25f, max1.CritMultiplierFactor, 1e-5f);

            var max2 = Thief(
                (PassiveId.VitalPoint, 5),
                (PassiveId.Reflexes, 5),
                (PassiveId.LooseHand, 5));
            Assert.AreEqual(0f, max2.CritChanceBonus(false), 1e-5f);
            Assert.AreEqual(0.20f, max2.CritChanceBonus(true), 1e-5f);
            Assert.AreEqual(3f, max2.ReflexesSeconds, 1e-5f);
            Assert.AreEqual(0.75f, max2.SkillCooldownFactor(thrown), 1e-5f);
            Assert.AreEqual(0.75f, max2.SkillCooldownFactor(smoke), 1e-5f);
            Assert.AreEqual(1f, max2.SkillCooldownFactor(stab), 1e-5f);

            var max3 = Thief((PassiveId.Vanish, 5), (PassiveId.Weightless, 5));
            Assert.AreEqual(1.5f, max3.VanishOnKill(0), 1e-5f);
            Assert.AreEqual(1f, max3.LightDodgeBonus, 1e-5f);
        }

        [Test]
        public void SilentStepsAndReflexesGiveRankValuesAndApplyHasteOnDodge()
        {
            float[] stealth = { 0.6f, 1.2f, 1.8f, 2.4f, 3f };
            float[] haste = { 1f, 1.5f, 2f, 2.5f, 3f };
            for (int r = 1; r <= 5; r++)
            {
                Assert.AreEqual(stealth[r - 1], Thief((PassiveId.SilentSteps, r)).StealthBonus, 1e-5f, $"stealth rank {r}");
                Assert.AreEqual(haste[r - 1], Thief((PassiveId.Reflexes, r)).ReflexesSeconds, 1e-5f, $"haste rank {r}");
            }

            var noHaste = new BuffSet();
            Thief().Dodged(noHaste);
            Assert.IsFalse(noHaste.Has(Buff.Haste), "rank 0 does not grant Haste");

            var buffs = new BuffSet();
            Thief((PassiveId.Reflexes, 3)).Dodged(buffs);
            Assert.IsTrue(buffs.Has(Buff.Haste));
            Assert.AreEqual(2f, buffs.Remaining(Buff.Haste), 1e-5f);
        }

        [Test]
        public void AdvantageScalesBehindBlowsAndMultipliesAfterRecipeBackBonus()
        {
            float[] expected = { 1.04f, 1.08f, 1.12f, 1.16f, 1.20f };
            for (int r = 1; r <= 5; r++)
                Assert.AreEqual(expected[r - 1], Thief((PassiveId.Advantage, r)).BehindDamageFactor(true), 1e-5f, $"rank {r}");

            var stab = Recipe(SkillCatalog.Thief, "double_stab");
            float backFactor = SkillRules.BackFactor(stab.Sum(SkillEffectKind.Damage), stab.Sum(SkillEffectKind.BackBonus), true);
            float expectedBack = (105f + 75f) / 105f;
            Assert.AreEqual(expectedBack, backFactor, 1e-5f);
            Assert.AreEqual(expectedBack * 1.20f, backFactor * Thief((PassiveId.Advantage, 5)).BehindDamageFactor(true), 1e-5f);
        }

        [Test]
        public void ColdPulseAndVitalPointRespectCritChanceCap()
        {
            var stats = StatBlock.Reference();
            float baseChance = StatRules.CritChance(stats);
            float baseMult = StatRules.CritMultiplier(stats, false);

            var cold = Thief((PassiveId.ColdPulse, 5));
            Assert.AreEqual(baseChance, StatRules.CritChance(stats), 1e-5f, "ColdPulse does not raise crit chance");
            Assert.AreEqual(baseMult * 1.25f, StatRules.CritMultiplier(stats, false, cold.CritMultiplierFactor), 1e-5f);

            var vital = Thief((PassiveId.VitalPoint, 5));
            Assert.AreEqual(baseChance + 0.20f, StatRules.CritChance(stats, vital.CritChanceBonus(true)), 1e-5f);
            Assert.AreEqual(baseChance, StatRules.CritChance(stats, vital.CritChanceBonus(false)), 1e-5f);

            // Luck alone tops out near 20 %; with bonuses on top the chance stays capped at StatTuning.CritCap (40 %).
            var maxLuck = new StatBlock(Adventurer.HeroLevel);
            maxLuck.Set(Stat.Luck, 99);
            Assert.AreEqual(StatTuning.CritCap, StatRules.CritChance(maxLuck, 0.5f), 1e-5f);
            Assert.AreEqual(StatTuning.CritCap, StatRules.CritChance(maxLuck, 0.3f + vital.CritChanceBonus(true)), 1e-5f);
            Assert.IsFalse(vital.RollVitalPoint(StatTuning.CritCap, true, new FixedRandom(0.0)), "at CritCap, RollVitalPoint never crits");

            // Near cap (0.35 + 0.10 -> capped at 0.40): conditional chance is (0.40 - 0.35) / (1 - 0.35) = 0.05 / 0.65.
            float nearCap = 0.35f;
            float cond = (StatTuning.CritCap - nearCap) / (1f - nearCap);
            Assert.IsTrue(vital.RollVitalPoint(nearCap, true, new FixedRandom(cond - 0.001)));
            Assert.IsFalse(vital.RollVitalPoint(nearCap, true, new FixedRandom(cond)));
            Assert.IsFalse(vital.RollVitalPoint(nearCap, false, new FixedRandom(0.0)), "targeting player gives no bonus");
        }

        [Test]
        public void LooseHandCutsCooldownOfDisplacementAndThrownSkillsOnly()
        {
            var thrown = Recipe(SkillCatalog.Thief, "thrown_dagger");
            var smoke = Recipe(SkillCatalog.Thief, "smoke_veil");
            var charge = Recipe(SkillCatalog.Warrior, "shoulder_charge");
            var stab = Recipe(SkillCatalog.Thief, "double_stab");
            var ambush = Recipe(SkillCatalog.Thief, "ambush");

            var c = Thief((PassiveId.LooseHand, 5));
            Assert.AreEqual(0.75f, c.SkillCooldownFactor(thrown), 1e-5f);
            Assert.AreEqual(0.75f, c.SkillCooldownFactor(smoke), 1e-5f);
            Assert.AreEqual(0.75f, c.SkillCooldownFactor(charge), 1e-5f);
            Assert.AreEqual(1f, c.SkillCooldownFactor(stab), 1e-5f);
            Assert.AreEqual(1f, c.SkillCooldownFactor(ambush), 1e-5f);

            var bar = new SkillBar(SkillCatalog.Thief);
            var vigor = new Vigor(100);
            Assert.AreEqual(SkillRefusal.None, bar.Use(1, vigor, 10, cooldownFactor: c.SkillCooldownFactor(bar.Slots[1]))); // thrown_dagger (6 s -> 4.5 s)
            Assert.AreEqual(thrown.Cooldown * 0.75f, bar.CooldownLeft(1, 10), 1e-4f);
            Assert.AreEqual(SkillRefusal.None, bar.Use(2, vigor, 10, cooldownFactor: c.SkillCooldownFactor(bar.Slots[2]))); // smoke_veil (12 s -> 9 s)
            Assert.AreEqual(smoke.Cooldown * 0.75f, bar.CooldownLeft(2, 10), 1e-4f);
            Assert.AreEqual(SkillRefusal.None, bar.Use(0, vigor, 10, cooldownFactor: c.SkillCooldownFactor(bar.Slots[0]))); // double_stab (5 s -> 5 s)
            Assert.AreEqual(stab.Cooldown, bar.CooldownLeft(0, 10), 1e-4f);
        }

        [Test]
        public void VanishTriggersOncePerCooldownAndSkipsWhenAlreadyHiddenLonger()
        {
            Assert.AreEqual(8f, PassiveTuning.VanishCooldown, 1e-5f);
            float[] durations = { 0.5f, 0.75f, 1f, 1.25f, 1.5f };
            for (int r = 1; r <= 5; r++)
                Assert.AreEqual(durations[r - 1], Thief((PassiveId.Vanish, r)).VanishOnKill(0), 1e-5f, $"rank {r}");

            var c = Thief((PassiveId.Vanish, 5));
            Assert.AreEqual(0f, c.VanishOnKill(10, currentStealth: 2.0f), 1e-5f, "already hidden for longer: skipped");
            Assert.AreEqual(1.5f, c.VanishOnKill(10, currentStealth: 1.0f), 1e-5f, "shorter stealth did not put Vanish on cooldown");
            Assert.AreEqual(0f, c.VanishOnKill(10 + PassiveTuning.VanishCooldown - 0.1), 1e-5f, "on cooldown");
            Assert.AreEqual(1.5f, c.VanishOnKill(10 + PassiveTuning.VanishCooldown), 1e-5f, "ready again after 8 s");

            c.Reset();
            Assert.AreEqual(1.5f, c.VanishOnKill(11), 1e-5f, "Reset clears cooldown");
        }

        [Test]
        public void SilentStepsExtendsVanishOnKillDurationAndStealthComparison()
        {
            Assert.AreEqual(0f, Thief((PassiveId.SilentSteps, 5)).VanishOnKill(0), 1e-5f, "SilentSteps alone never triggers Vanish");

            float[] vanish = { 0.5f, 0.75f, 1f, 1.25f, 1.5f };
            float[] bonus = { 0.6f, 1.2f, 1.8f, 2.4f, 3f };
            for (int r = 1; r <= 5; r++)
                Assert.AreEqual(vanish[r - 1] + bonus[r - 1],
                    Thief((PassiveId.Vanish, r), (PassiveId.SilentSteps, r)).VanishOnKill(0), 1e-5f, $"rank {r}");

            var top = Thief((PassiveId.Vanish, 5), (PassiveId.SilentSteps, 5)); // 1.5 + 3.0 = 4.5 s
            Assert.AreEqual(0f, top.VanishOnKill(10, currentStealth: 4.5f), 1e-5f, "already hidden for full extended duration: skipped");
            Assert.AreEqual(4.5f, top.VanishOnKill(10, currentStealth: 2.0f), 1e-5f, "above base 1.5 s but below extended 4.5 s still triggers");
            Assert.AreEqual(0f, top.VanishOnKill(10 + PassiveTuning.VanishCooldown - 0.1), 1e-5f, "on cooldown after triggering");
            Assert.AreEqual(4.5f, top.VanishOnKill(10 + PassiveTuning.VanishCooldown), 1e-5f, "ready again after cooldown");
        }

        [Test]
        public void WeightlessExtendsDodgeDistanceForLightLoadoutOnly()
        {
            var dagger = WeaponGenerator.Generate(WeaponFamily.Dagger, 7919, null, Rarity.Common);
            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 7919, null, Rarity.Common);
            var shield = WeaponGenerator.Generate(WeaponFamily.Shield, 7919, null, Rarity.Common);

            var light = new Loadout(dagger, null, Armour.Cloth);
            Loadout found = null; // the weights of the gear decide the class: look for a combination that is Medium instead of assuming one
            foreach (var armour in new[] { Armour.Cloth, Armour.Leather, Armour.Mail, Armour.Plate })
                foreach (var family in new[] { WeaponFamily.Sword, WeaponFamily.Axe, WeaponFamily.Mace })
                {
                    var candidate = new Loadout(WeaponGenerator.Generate(family, 7919, null, Rarity.Common), null, armour);
                    if (found == null && candidate.WeightClass == WeightClass.Medium) found = candidate;
                }
            Assert.IsNotNull(found, "some sword, axe or mace with some armour is Medium");
            var medium = found;
            var heavy = new Loadout(sword, shield, Armour.Plate);
            Assert.AreEqual(WeightClass.Light, light.WeightClass);
            Assert.AreEqual(WeightClass.Medium, medium.WeightClass);
            Assert.AreEqual(WeightClass.Heavy, heavy.WeightClass);

            var top = Thief((PassiveId.Weightless, 5));
            Assert.AreEqual(CombatRules.DodgeDistance(light) + 1f, CombatRules.DodgeDistance(light, top.LightDodgeBonus), 1e-5f);
            Assert.AreEqual(CombatRules.DodgeDistance(medium), CombatRules.DodgeDistance(medium, top.LightDodgeBonus), 1e-5f);
            Assert.AreEqual(CombatRules.DodgeDistance(heavy), CombatRules.DodgeDistance(heavy, top.LightDodgeBonus), 1e-5f);
        }

        static PassiveCombat Healer(params (PassiveId p, int rank)[] ranks)
        {
            var b = new PassiveBuild();
            b.SetClass(AdventurerClass.Healer);
            foreach (var (p, rank) in ranks) for (int i = 0; i < rank; i++) Assert.IsTrue(b.Raise(p), $"{p} rank {i + 1}");
            return new PassiveCombat(b);
        }

        static readonly PassiveId[] HealerPassives =
        {
            PassiveId.WarmHands, PassiveId.BriefWord, PassiveId.Triage, PassiveId.LongBlessing,
            PassiveId.CleanHands, PassiveId.SteadyHands, PassiveId.SereneSpring, PassiveId.SternLight,
        };

        [Test]
        public void HealerHasExactlyEightClassPassives()
        {
            var healerInCatalog = System.Array.FindAll(PassiveCatalog.All, d => d.Class == AdventurerClass.Healer);
            Assert.AreEqual(8, healerInCatalog.Length);
            CollectionAssert.AreEquivalent(HealerPassives, System.Array.ConvertAll(healerInCatalog, d => d.Id));
            foreach (var d in healerInCatalog) Assert.AreEqual(PassiveTuning.Ranks, d.Values.Length, d.Id.ToString());
        }

        [Test]
        public void HealerPassivesAreUsableOnlyForHealerAndRefundedOnClassChange()
        {
            var other = new PassiveBuild();
            Assert.IsFalse(other.Usable(PassiveId.WarmHands));
            var otherClasses = new[]
            {
                AdventurerClass.Warrior, AdventurerClass.Knight, AdventurerClass.Thief,
                AdventurerClass.Marksman, AdventurerClass.Sorcerer,
            };
            foreach (var c in otherClasses)
            {
                other.SetClass(c);
                foreach (var p in HealerPassives)
                {
                    Assert.IsFalse(other.Usable(p), $"{p} unusable under {c}");
                    Assert.IsFalse(other.CanRaise(p), $"{p} cannot raise under {c}");
                }
            }

            var touch = Recipe(SkillCatalog.Healer, "soothing_touch");
            var support = Recipe(SkillCatalog.Healer, "relief_circle");
            foreach (var dest in otherClasses)
            {
                var b = new PassiveBuild();
                b.SetClass(AdventurerClass.Healer);
                foreach (var p in HealerPassives) Assert.IsTrue(b.Raise(p), p.ToString());
                b.Raise(PassiveId.SecondStep); // general passive stays
                Assert.AreEqual(HealerPassives.Length + 1, b.Spent);

                var combat = new PassiveCombat(b);
                Assert.AreEqual(1.04f, combat.HealFactor, 1e-5f);

                b.SetClass(dest);
                foreach (var p in HealerPassives)
                {
                    Assert.AreEqual(0, b.Rank(p), $"{p} refunded under {dest}");
                    Assert.AreEqual(0f, b.Value(p), 1e-5f);
                    Assert.IsFalse(b.CanRaise(p), $"{p} blocked under {dest}");
                }
                Assert.AreEqual(1, b.Rank(PassiveId.SecondStep), "general passive kept");
                Assert.AreEqual(1, b.Spent, "only general passive cost remains");
                Assert.AreEqual(1f, combat.HealFactor, 1e-5f);
                Assert.AreEqual(1f, combat.SkillPrepFactorFor(touch), 1e-5f);
                Assert.AreEqual(1f, combat.TriageFactor(10f, 100f), 1e-5f);
                Assert.AreEqual(0f, combat.BlessBonus, 1e-5f);
                Assert.AreEqual(0f, combat.SkillCooldownReduction(support), 1e-5f);
                Assert.AreEqual(0.45f, combat.PrepMoveFactor(0.45f), 1e-5f);
                Assert.AreEqual(1f, combat.SkillCostFactor(touch), 1e-5f);
                Assert.AreEqual(1f, combat.ElementDamageFactor(Element.Light), 1e-5f);
            }
        }

        [Test]
        public void HealerModifiersReturnNeutralAtZeroAndExpectedValuesAtRankFive()
        {
            var touch = Recipe(SkillCatalog.Healer, "soothing_touch");
            var spark = Recipe(SkillCatalog.Healer, "dawn_spark");
            var support = Recipe(SkillCatalog.Healer, "relief_circle");
            var succour = Recipe(SkillCatalog.Healer, "swift_succour");

            var none = Healer();
            Assert.AreEqual(1f, none.HealFactor, 1e-5f);
            Assert.AreEqual(1f, none.SkillPrepFactorFor(touch), 1e-5f);
            Assert.AreEqual(1f, none.TriageFactor(10f, 100f), 1e-5f);
            Assert.AreEqual(0f, none.BlessBonus, 1e-5f);
            Assert.AreEqual(0f, none.SkillCooldownReduction(support), 1e-5f);
            Assert.AreEqual(0f, none.PrepMoveFactor(0f), 1e-5f);
            Assert.AreEqual(0.45f, none.PrepMoveFactor(0.45f), 1e-5f);
            Assert.AreEqual(1f, none.SkillCostFactor(touch), 1e-5f);
            Assert.AreEqual(1f, none.ElementDamageFactor(Element.Light), 1e-5f);

            var max1 = Healer(
                (PassiveId.WarmHands, 5),
                (PassiveId.BriefWord, 5),
                (PassiveId.Triage, 5));
            Assert.AreEqual(1.20f, max1.HealFactor, 1e-5f);
            Assert.AreEqual(0.70f, max1.SkillPrepFactorFor(touch), 1e-5f);
            Assert.AreEqual(1f, max1.SkillPrepFactorFor(spark), 1e-5f);
            Assert.AreEqual(1.40f, max1.TriageFactor(20f, 100f), 1e-5f);
            Assert.AreEqual(1f, max1.TriageFactor(50f, 100f), 1e-5f);

            var max2 = Healer(
                (PassiveId.LongBlessing, 5),
                (PassiveId.CleanHands, 5),
                (PassiveId.SteadyHands, 5));
            Assert.AreEqual(10f, max2.BlessBonus, 1e-5f);
            Assert.AreEqual(5f, max2.SkillCooldownReduction(support), 1e-5f);
            Assert.AreEqual(5f, max2.SkillCooldownReduction(succour), 1e-5f);
            Assert.AreEqual(0f, max2.SkillCooldownReduction(touch), 1e-5f);
            Assert.AreEqual(1f, max2.PrepMoveFactor(0f), 1e-5f);
            Assert.AreEqual(1f, max2.PrepMoveFactor(0.45f), 1e-5f);

            var max3 = Healer((PassiveId.SereneSpring, 5), (PassiveId.SternLight, 5));
            Assert.AreEqual(0.75f, max3.SkillCostFactor(touch), 1e-5f);
            Assert.AreEqual(1f, max3.SkillCostFactor(spark), 1e-5f);
            Assert.AreEqual(1.30f, max3.ElementDamageFactor(Element.Light), 1e-5f);
            Assert.AreEqual(1f, max3.ElementDamageFactor(Element.Fire), 1e-5f);
        }

        [Test]
        public void WarmHandsAndTriageScaleHealingOnlyBelowThreshold()
        {
            Assert.AreEqual(0.35f, PassiveTuning.TriageThreshold, 1e-5f);
            float[] warm = { 1.04f, 1.08f, 1.12f, 1.16f, 1.20f };
            float[] triage = { 1.08f, 1.16f, 1.24f, 1.32f, 1.40f };
            for (int r = 1; r <= 5; r++)
            {
                Assert.AreEqual(warm[r - 1], Healer((PassiveId.WarmHands, r)).HealFactor, 1e-5f, $"WarmHands rank {r}");
                var t = Healer((PassiveId.Triage, r));
                Assert.AreEqual(triage[r - 1], t.TriageFactor(34.9f, 100f), 1e-5f, $"Triage rank {r} below 35 %");
                Assert.AreEqual(1f, t.TriageFactor(35f, 100f), 1e-5f, $"Triage rank {r} at 35 %");
                Assert.AreEqual(1f, t.TriageFactor(36f, 100f), 1e-5f, $"Triage rank {r} above 35 %");
                Assert.AreEqual(1f, t.TriageFactor(0f, 0f), 1e-5f, "zero maxHealth safe guard");
            }
        }

        [Test]
        public void BriefWordAndSereneSpringAffectHealingSkillsOnly()
        {
            var touch = Recipe(SkillCatalog.Healer, "soothing_touch");   // Heal, Prep 1.2, Cost 15
            var circle = Recipe(SkillCatalog.Healer, "relief_circle");   // Heal, Prep 2.5, Cost 35
            var succour = Recipe(SkillCatalog.Healer, "swift_succour");  // Heal + Cleanse, Prep 0, Cost 30
            var spark = Recipe(SkillCatalog.Healer, "dawn_spark");       // Damage, Prep 0.5, Cost 10
            var support = Recipe(SkillCatalog.Healer, "protective_barrier"); // Barrier, no heal: Prep 0.6, Cost 20

            var brief = Healer((PassiveId.BriefWord, 5));
            Assert.AreEqual(0.70f, brief.SkillPrepFactorFor(touch), 1e-5f);
            Assert.AreEqual(0.70f, brief.SkillPrepFactorFor(circle), 1e-5f);
            Assert.AreEqual(1f, brief.SkillPrepFactorFor(spark), 1e-5f);
            Assert.AreEqual(1f, brief.SkillPrepFactorFor(support), 1e-5f);
            var cast = new SkillCast(circle, 1f, 0.4f, brief.SkillPrepFactorFor(circle));
            Assert.AreEqual(0.4f + 1.5f * 0.70f, cast.FirstHit, 1e-5f, "Círculo de Alivio 1.5 s -> 1.05 s at rank 5");

            var spring = Healer((PassiveId.SereneSpring, 5));
            Assert.AreEqual(0.75f, spring.SkillCostFactor(touch), 1e-5f);
            Assert.AreEqual(0.75f, spring.SkillCostFactor(circle), 1e-5f);
            Assert.AreEqual(0.75f, spring.SkillCostFactor(succour), 1e-5f);
            Assert.AreEqual(1f, spring.SkillCostFactor(spark), 1e-5f);
            Assert.AreEqual(1f, spring.SkillCostFactor(support), 1e-5f);

            var bar = new SkillBar(SkillCatalog.Healer);
            var vigor = new Vigor(100);
            var mana = new Vigor(100);
            Assert.AreEqual(SkillRefusal.None, bar.Use(3, vigor, 0, mana, costFactor: spring.SkillCostFactor(bar.Slots[3]))); // relief_circle: 32 -> 24
            Assert.AreEqual(100f - 24f, mana.Current, 1e-4f);
            bar.Refund(3, vigor, mana);
            Assert.AreEqual(100f, mana.Current, 1e-4f, "refund gives back exact discounted cost");
            Assert.AreEqual(SkillRefusal.None, bar.Use(1, vigor, 0, mana, costFactor: spring.SkillCostFactor(bar.Slots[1]))); // dawn_spark: 10 unchanged
            Assert.AreEqual(90f, mana.Current, 1e-4f);
        }

        [Test]
        public void LongBlessingAndCleanHandsScaleBlessDurationAndCleanseCooldown()
        {
            var touch = Recipe(SkillCatalog.Healer, "soothing_touch");
            var support = Recipe(SkillCatalog.Healer, "relief_circle");   // Heal + Cleanse, Cooldown 28
            var succour = Recipe(SkillCatalog.Healer, "swift_succour");  // Heal + Cleanse, Cooldown 40

            float[] bless = { 2f, 4f, 6f, 8f, 10f };
            float[] cut = { 1f, 2f, 3f, 4f, 5f };
            for (int r = 1; r <= 5; r++)
            {
                Assert.AreEqual(bless[r - 1], Healer((PassiveId.LongBlessing, r)).BlessBonus, 1e-5f, $"LongBlessing rank {r}");
                Assert.AreEqual(cut[r - 1], Healer((PassiveId.CleanHands, r)).SkillCooldownReduction(support), 1e-5f, $"CleanHands rank {r}");
                Assert.AreEqual(0f, Healer((PassiveId.CleanHands, r)).SkillCooldownReduction(touch), 1e-5f);
            }

            var buffs = new BuffSet();
            buffs.Apply(Buff.Bless, SkillTuning.BuffTime + Healer((PassiveId.LongBlessing, 5)).BlessBonus);
            Assert.AreEqual(SkillTuning.BuffTime + 10f, buffs.Remaining(Buff.Bless), 1e-5f);

            var clean = Healer((PassiveId.CleanHands, 5));
            var bar = new SkillBar(SkillCatalog.Healer);
            var vigor = new Vigor(100);
            var mana = new Vigor(100);
            Assert.AreEqual(SkillRefusal.None, bar.Use(3, vigor, 10, mana, cooldownReduction: clean.SkillCooldownReduction(bar.Slots[3]))); // relief_circle: 28 -> 23 s
            Assert.AreEqual(support.Cooldown - 5f, bar.CooldownLeft(3, 10), 1e-4f);
            Assert.AreEqual(SkillRefusal.None, bar.Use(4, vigor, 10, mana, cooldownReduction: clean.SkillCooldownReduction(bar.Slots[4]))); // swift_succour: 40 -> 35 s
            Assert.AreEqual(succour.Cooldown - 5f, bar.CooldownLeft(4, 10), 1e-4f);
            Assert.AreEqual(SkillRefusal.None, bar.Use(0, vigor, 10, mana, cooldownReduction: clean.SkillCooldownReduction(bar.Slots[0]))); // soothing_touch: 2 unchanged
            Assert.AreEqual(touch.Cooldown, bar.CooldownLeft(0, 10), 1e-4f);

            // Clamped at 0 if cooldown reduction exceeds a recipe's base cooldown.
            var shortCleanse = new SkillRecipe { Id = "short_cleanse", Resource = SkillResource.Mana, Effects = new[] { SkillEffect.Cleanse() }, Cost = 5, Cooldown = 3 };
            var shortBar = new SkillBar(new[] { shortCleanse });
            Assert.AreEqual(SkillRefusal.None, shortBar.Use(0, vigor, 10, mana, cooldownReduction: clean.SkillCooldownReduction(shortCleanse)));
            Assert.AreEqual(0f, shortBar.CooldownLeft(0, 10), 1e-4f);
        }

        [Test]
        public void SteadyHandsReducesPrepSlowAcrossRanksAndGivesFactorOneAtRankFive()
        {
            Assert.AreEqual(0f, Healer().PrepMoveFactor(0f), 1e-5f, "rank 0 keeps magic prep rooted");
            Assert.AreEqual(0.45f, Healer().PrepMoveFactor(0.45f), 1e-5f, "rank 0 leaves non-magic prep slow unchanged");
            float[] magicSpeed = { 0.20f, 0.40f, 0.60f, 0.80f, 1.00f };
            for (int r = 1; r <= 5; r++)
            {
                var c = Healer((PassiveId.SteadyHands, r));
                Assert.AreEqual(magicSpeed[r - 1], c.PrepMoveFactor(0f), 1e-5f, $"magic prep rank {r}");
                Assert.AreEqual(0.45f + 0.55f * magicSpeed[r - 1], c.PrepMoveFactor(0.45f), 1e-5f, $"swing prep rank {r}");
                Assert.AreEqual(0.25f + 0.75f * magicSpeed[r - 1], c.PrepMoveFactor(0.25f), 1e-5f, $"heavy prep rank {r}");
            }
            var top = Healer((PassiveId.SteadyHands, 5));
            Assert.AreEqual(1f, top.PrepMoveFactor(0f), 1e-5f, "rank 5 = normal speed on rooted mana prep");
            Assert.AreEqual(1f, top.PrepMoveFactor(0.45f), 1e-5f, "rank 5 = normal speed on swing prep");
            Assert.AreEqual(1f, top.PrepMoveFactor(0.25f), 1e-5f, "rank 5 = normal speed on heavy prep");
        }

        [Test]
        public void SternLightRaisesElementLightDamageOnly()
        {
            float[] expected = { 1.06f, 1.12f, 1.18f, 1.24f, 1.30f };
            for (int r = 1; r <= 5; r++)
            {
                var c = Healer((PassiveId.SternLight, r));
                Assert.AreEqual(expected[r - 1], c.ElementDamageFactor(Element.Light), 1e-5f, $"rank {r}");
                foreach (var other in new[] { Element.None, Element.Fire, Element.Ice, Element.Lightning, Element.Nature })
                    Assert.AreEqual(1f, c.ElementDamageFactor(other), 1e-5f, $"rank {r} leaves {other} unchanged");
            }

            var staff = WeaponGenerator.Generate(WeaponFamily.Staff, 7919, null, Rarity.Common);
            var loadout = new Loadout(staff, null, Armour.Cloth);
            var sparkBlow = SkillRules.Blow(loadout, Recipe(SkillCatalog.Healer, "dawn_spark"));
            var dartsBlow = SkillRules.Blow(loadout, Recipe(SkillCatalog.Sorcerer, "magic_darts"));
            var top = Healer((PassiveId.SternLight, 5));
            Assert.AreEqual(sparkBlow.Damage * 1.30f, sparkBlow.Times(top.ElementDamageFactor(sparkBlow.Element)).Damage, 1e-4f);
            Assert.AreEqual(dartsBlow.Damage, dartsBlow.Times(top.ElementDamageFactor(dartsBlow.Element)).Damage, 1e-4f);
        }

        // ---- Brawler ----

        static PassiveCombat Brawler(params (PassiveId p, int rank)[] ranks)
        {
            var b = new PassiveBuild();
            b.SetClass(AdventurerClass.Brawler);
            foreach (var (p, rank) in ranks) for (int i = 0; i < rank; i++) Assert.IsTrue(b.Raise(p), $"{p} rank {i + 1}");
            return new PassiveCombat(b);
        }

        static readonly PassiveId[] BrawlerPassives =
        {
            PassiveId.DeepBreath, PassiveId.LatentKi, PassiveId.Forearms, PassiveId.StoneKnuckles,
            PassiveId.ChargedFist, PassiveId.BrawlerMomentum, PassiveId.Slip, PassiveId.Counterstep,
        };

        [Test]
        public void BrawlerHasExactlyEightClassPassives()
        {
            var brawlerInCatalog = System.Array.FindAll(PassiveCatalog.All, d => d.Class == AdventurerClass.Brawler);
            Assert.AreEqual(8, brawlerInCatalog.Length);
            CollectionAssert.AreEquivalent(BrawlerPassives, System.Array.ConvertAll(brawlerInCatalog, d => d.Id));
            foreach (var d in brawlerInCatalog) Assert.AreEqual(PassiveTuning.Ranks, d.Values.Length, d.Id.ToString());
        }

        [Test]
        public void BrawlerPassivesAreUsableOnlyForBrawlerAndRefundedOnClassChange()
        {
            var other = new PassiveBuild();
            Assert.IsFalse(other.Usable(PassiveId.DeepBreath));
            var otherClasses = new[]
            {
                AdventurerClass.Warrior, AdventurerClass.Knight, AdventurerClass.Thief,
                AdventurerClass.Marksman, AdventurerClass.Sorcerer, AdventurerClass.Warlock, AdventurerClass.Healer,
            };
            foreach (var c in otherClasses)
            {
                other.SetClass(c);
                foreach (var p in BrawlerPassives)
                {
                    Assert.IsFalse(other.Usable(p), $"{p} unusable under {c}");
                    Assert.IsFalse(other.CanRaise(p), $"{p} cannot raise under {c}");
                }
            }

            foreach (var dest in otherClasses)
            {
                var b = new PassiveBuild();
                b.SetClass(AdventurerClass.Brawler);
                foreach (var p in BrawlerPassives) Assert.IsTrue(b.Raise(p), p.ToString());
                b.Raise(PassiveId.SecondStep); // general passive stays
                Assert.AreEqual(BrawlerPassives.Length + 1, b.Spent);

                var combat = new PassiveCombat(b);
                Assert.AreEqual(1.10f, combat.KiGainFactor, 1e-5f);

                b.SetClass(dest);
                foreach (var p in BrawlerPassives)
                {
                    Assert.AreEqual(0, b.Rank(p), $"{p} refunded under {dest}");
                    Assert.AreEqual(0f, b.Value(p), 1e-5f);
                    Assert.IsFalse(b.CanRaise(p), $"{p} blocked under {dest}");
                }
                Assert.AreEqual(1, b.Rank(PassiveId.SecondStep), "general passive kept");
                Assert.AreEqual(1, b.Spent, "only general passive cost remains");
                Assert.AreEqual(1f, combat.KiGainFactor, 1e-5f);
                Assert.AreEqual(0f, combat.StartingKi, 1e-5f);
                Assert.AreEqual(0f, combat.ParryKiBonus, 1e-5f);
                Assert.AreEqual(1f, combat.BasicDamageFactor, 1e-5f);
                Assert.AreEqual(1f, combat.SkillKiDamageFactor(PassiveTuning.ChargedFistKiThreshold), 1e-5f);
                Assert.AreEqual(0f, combat.AttackSpeedBuffBonus(Buff.Flurry), 1e-5f);
                Assert.AreEqual(0f, combat.DodgeInvulnerableBonus, 1e-5f);
                Assert.AreEqual(0f, combat.CounterstepKi(0.1f), 1e-5f);
            }
        }

        [Test]
        public void BrawlerModifiersReturnNeutralAtZeroAndExpectedValuesAtRankFive()
        {
            var none = Brawler();
            Assert.AreEqual(1f, none.KiGainFactor, 1e-5f);
            Assert.AreEqual(0f, none.StartingKi, 1e-5f);
            Assert.AreEqual(0f, none.ParryKiBonus, 1e-5f);
            Assert.AreEqual(1f, none.BasicDamageFactor, 1e-5f);
            Assert.AreEqual(1f, none.SkillKiDamageFactor(0f), 1e-5f);
            Assert.AreEqual(1f, none.SkillKiDamageFactor(100f), 1e-5f);
            Assert.AreEqual(0f, none.AttackSpeedBuffBonus(Buff.Flurry), 1e-5f);
            Assert.AreEqual(0f, none.AttackSpeedBuffBonus(Buff.Haste), 1e-5f);
            Assert.AreEqual(0f, none.DodgeInvulnerableBonus, 1e-5f);
            Assert.AreEqual(0f, none.CounterstepKi(0.1f), 1e-5f);

            var max1 = Brawler(
                (PassiveId.DeepBreath, 5),
                (PassiveId.LatentKi, 5),
                (PassiveId.Forearms, 5));
            Assert.AreEqual(1.50f, max1.KiGainFactor, 1e-5f);
            Assert.AreEqual(30f, max1.StartingKi, 1e-5f);
            Assert.AreEqual(25f, max1.ParryKiBonus, 1e-5f);

            var max2 = Brawler(
                (PassiveId.StoneKnuckles, 5),
                (PassiveId.ChargedFist, 5),
                (PassiveId.BrawlerMomentum, 5));
            Assert.AreEqual(1.20f, max2.BasicDamageFactor, 1e-5f);
            Assert.AreEqual(1f, max2.SkillKiDamageFactor(PassiveTuning.ChargedFistKiThreshold - 0.1f), 1e-5f);
            Assert.AreEqual(1.20f, max2.SkillKiDamageFactor(PassiveTuning.ChargedFistKiThreshold), 1e-5f);
            Assert.AreEqual(2.5f, max2.AttackSpeedBuffBonus(Buff.Flurry), 1e-5f);
            Assert.AreEqual(2.5f, max2.AttackSpeedBuffBonus(Buff.Haste), 1e-5f);
            Assert.AreEqual(0f, max2.AttackSpeedBuffBonus(Buff.Might), 1e-5f);

            var max3 = Brawler((PassiveId.Slip, 5), (PassiveId.Counterstep, 5));
            Assert.AreEqual(0.10f, max3.DodgeInvulnerableBonus, 1e-5f);
            Assert.AreEqual(17f, max3.CounterstepKi(PassiveTuning.CounterstepWindow), 1e-5f);
            Assert.AreEqual(0f, max3.CounterstepKi(PassiveTuning.CounterstepWindow + 0.01f), 1e-5f);
        }

        [Test]
        public void DeepBreathLatentKiAndForearmsScaleKiGainsAndFightStart()
        {
            float[] breath = { 1.10f, 1.20f, 1.30f, 1.40f, 1.50f };
            float[] latent = { 6f, 12f, 18f, 24f, 30f };
            float[] forearms = { 5f, 10f, 15f, 20f, 25f };
            for (int r = 1; r <= 5; r++)
            {
                Assert.AreEqual(breath[r - 1], Brawler((PassiveId.DeepBreath, r)).KiGainFactor, 1e-5f, $"DeepBreath rank {r}");
                Assert.AreEqual(latent[r - 1], Brawler((PassiveId.LatentKi, r)).StartingKi, 1e-5f, $"LatentKi rank {r}");
                Assert.AreEqual(forearms[r - 1], Brawler((PassiveId.Forearms, r)).ParryKiBonus, 1e-5f, $"Forearms rank {r}");
            }

            // LatentKi resets ki to starting amount and holds it for KiDecayDelay before decaying when fight start time is given.
            var ki = new Ki();
            var top = Brawler((PassiveId.DeepBreath, 5), (PassiveId.LatentKi, 5), (PassiveId.Forearms, 5));
            ki.Reset(top.StartingKi, now: 10);
            Assert.AreEqual(30f, ki.Current, 1e-5f);
            ki.Tick(1f, 10 + CombatTuning.KiDecayDelay - 0.1);
            Assert.AreEqual(30f, ki.Current, 1e-5f, "no decay within grace window");
            ki.Tick(1f, 10 + CombatTuning.KiDecayDelay + 0.5);
            Assert.AreEqual(30f - CombatTuning.KiDecayPerSecond, ki.Current, 1e-5f, "decays normally after KiDecayDelay");

            // Forearms + DeepBreath combine on a parry: (20 + 25) * 1.5 = 67.5 ki.
            ki.Reset();
            ki.Gain((CombatTuning.KiPerParry + top.ParryKiBonus) * top.KiGainFactor, now: 20);
            Assert.AreEqual(67.5f, ki.Current, 1e-4f);
        }

        [Test]
        public void StoneKnucklesAndChargedFistScaleBasicAndHighKiSkillDamage()
        {
            Assert.AreEqual(50f, PassiveTuning.ChargedFistKiThreshold, 1e-5f);
            float[] expected = { 1.04f, 1.08f, 1.12f, 1.16f, 1.20f };
            for (int r = 1; r <= 5; r++)
            {
                Assert.AreEqual(expected[r - 1], Brawler((PassiveId.StoneKnuckles, r)).BasicDamageFactor, 1e-5f, $"StoneKnuckles rank {r}");
                var c = Brawler((PassiveId.ChargedFist, r));
                Assert.AreEqual(1f, c.SkillKiDamageFactor(49.9f), 1e-5f, $"ChargedFist rank {r} below 50 ki");
                Assert.AreEqual(expected[r - 1], c.SkillKiDamageFactor(50f), 1e-5f, $"ChargedFist rank {r} at 50 ki");
                Assert.AreEqual(expected[r - 1], c.SkillKiDamageFactor(100f), 1e-5f, $"ChargedFist rank {r} above 50 ki");
            }
        }

        [Test]
        public void BrawlerMomentumSlipAndCounterstepScaleBuffsInvulnAndDodgeKi()
        {
            Assert.AreEqual(0.2f, PassiveTuning.CounterstepWindow, 1e-5f);
            float[] momentum = { 0.5f, 1f, 1.5f, 2f, 2.5f };
            float[] slip = { 0.02f, 0.04f, 0.06f, 0.08f, 0.10f };
            float[] counter = { 5f, 8f, 11f, 14f, 17f };
            for (int r = 1; r <= 5; r++)
            {
                var m = Brawler((PassiveId.BrawlerMomentum, r));
                Assert.AreEqual(momentum[r - 1], m.AttackSpeedBuffBonus(Buff.Flurry), 1e-5f, $"Flurry rank {r}");
                Assert.AreEqual(momentum[r - 1], m.AttackSpeedBuffBonus(Buff.Haste), 1e-5f, $"Haste rank {r}");
                Assert.AreEqual(0f, m.AttackSpeedBuffBonus(Buff.Might), 1e-5f);
                Assert.AreEqual(0f, m.AttackSpeedBuffBonus(Buff.Guard), 1e-5f);
                Assert.AreEqual(0f, m.AttackSpeedBuffBonus(Buff.Bless), 1e-5f);

                Assert.AreEqual(slip[r - 1], Brawler((PassiveId.Slip, r)).DodgeInvulnerableBonus, 1e-5f, $"Slip rank {r}");

                var cs = Brawler((PassiveId.Counterstep, r));
                Assert.AreEqual(counter[r - 1], cs.CounterstepKi(0f), 1e-5f, $"Counterstep rank {r} at 0 s");
                Assert.AreEqual(counter[r - 1], cs.CounterstepKi(PassiveTuning.CounterstepWindow), 1e-5f, $"Counterstep rank {r} at boundary");
                Assert.AreEqual(0f, cs.CounterstepKi(-0.01f), 1e-5f, "not winding up");
                Assert.AreEqual(0f, cs.CounterstepKi(PassiveTuning.CounterstepWindow + 0.01f), 1e-5f, "too early");
            }

            // Slip adds on top of StatRules.DodgeInvulnerable even at the Dexterity cap.
            var stats = StatBlock.Reference();
            float baseInvuln = StatRules.DodgeInvulnerable(stats);
            Assert.AreEqual(baseInvuln + 0.10f, StatRules.DodgeInvulnerable(stats, Brawler((PassiveId.Slip, 5)).DodgeInvulnerableBonus), 1e-5f);
            var maxDex = new StatBlock(Adventurer.HeroLevel);
            maxDex.Set(Stat.Dexterity, 99);
            Assert.AreEqual(StatTuning.DodgeInvulnMax + 0.10f, StatRules.DodgeInvulnerable(maxDex, Brawler((PassiveId.Slip, 5)).DodgeInvulnerableBonus), 1e-5f);

            // BrawlerMomentum extends Flurry from 4 s to 6.5 s at rank 5.
            var buffs = new BuffSet();
            buffs.Apply(Buff.Flurry, SkillTuning.FlurryTime + Brawler((PassiveId.BrawlerMomentum, 5)).AttackSpeedBuffBonus(Buff.Flurry));
            Assert.AreEqual(SkillTuning.FlurryTime + 2.5f, buffs.Remaining(Buff.Flurry), 1e-5f);
        }

        // ---- Warlock ----

        static PassiveCombat Warlock(params (PassiveId p, int rank)[] ranks)
        {
            var b = new PassiveBuild();
            b.SetClass(AdventurerClass.Warlock);
            foreach (var (p, rank) in ranks) for (int i = 0; i < rank; i++) Assert.IsTrue(b.Raise(p), $"{p} rank {i + 1}");
            return new PassiveCombat(b);
        }

        static readonly PassiveId[] WarlockPassives =
        {
            PassiveId.LingeringShadow, PassiveId.ColdAsh, PassiveId.Thirst, PassiveId.FleshAsCoin,
            PassiveId.CrimsonDebt, PassiveId.DeepCurse, PassiveId.LongDusk, PassiveId.Contagion,
        };

        [Test]
        public void WarlockHasExactlyEightClassPassives()
        {
            var warlockInCatalog = System.Array.FindAll(PassiveCatalog.All, d => d.Class == AdventurerClass.Warlock);
            Assert.AreEqual(8, warlockInCatalog.Length);
            CollectionAssert.AreEquivalent(WarlockPassives, System.Array.ConvertAll(warlockInCatalog, d => d.Id));
            foreach (var d in warlockInCatalog) Assert.AreEqual(PassiveTuning.Ranks, d.Values.Length, d.Id.ToString());
        }

        [Test]
        public void WarlockPassivesAreUsableOnlyForWarlockAndRefundedOnClassChange()
        {
            var other = new PassiveBuild();
            Assert.IsFalse(other.Usable(PassiveId.LingeringShadow));
            var otherClasses = new[]
            {
                AdventurerClass.Warrior, AdventurerClass.Knight, AdventurerClass.Brawler,
                AdventurerClass.Thief, AdventurerClass.Marksman, AdventurerClass.Sorcerer, AdventurerClass.Healer,
            };
            foreach (var c in otherClasses)
            {
                other.SetClass(c);
                foreach (var p in WarlockPassives)
                {
                    Assert.IsFalse(other.Usable(p), $"{p} unusable under {c}");
                    Assert.IsFalse(other.CanRaise(p), $"{p} cannot raise under {c}");
                }
            }

            var pool = Recipe(SkillCatalog.Warlock, "penumbra_pool");
            var price = Recipe(SkillCatalog.Warlock, "blood_price");
            var cursed = new StatusSet();
            cursed.Apply(Status.Curse);

            foreach (var dest in otherClasses)
            {
                var b = new PassiveBuild();
                b.SetClass(AdventurerClass.Warlock);
                foreach (var p in WarlockPassives) Assert.IsTrue(b.Raise(p), p.ToString());
                b.Raise(PassiveId.SecondStep); // general passive stays
                Assert.AreEqual(WarlockPassives.Length + 1, b.Spent);

                var combat = new PassiveCombat(b);
                Assert.AreEqual(1.15f, combat.ZoneDurationFactor(pool), 1e-5f);

                b.SetClass(dest);
                foreach (var p in WarlockPassives)
                {
                    Assert.AreEqual(0, b.Rank(p), $"{p} refunded under {dest}");
                    Assert.AreEqual(0f, b.Value(p), 1e-5f);
                    Assert.IsFalse(b.CanRaise(p), $"{p} blocked under {dest}");
                }
                Assert.AreEqual(1, b.Rank(PassiveId.SecondStep), "general passive kept");
                Assert.AreEqual(1, b.Spent, "only general passive cost remains");
                Assert.AreEqual(1f, combat.ZoneDurationFactor(pool), 1e-5f);
                Assert.AreEqual(1f, combat.AfflictedTargetFactor(cursed), 1e-5f);
                Assert.AreEqual(1f, combat.DrainHealFactor, 1e-5f);
                Assert.AreEqual(1f, combat.LifeCostSkillDamageFactor(price), 1e-5f);
                Assert.AreEqual(1f, combat.SkillLifeCostFactor(price), 1e-5f);
                Assert.AreEqual(0f, combat.CurseStrengthBonus, 1e-5f);
                Assert.AreEqual(0f, combat.CurseDurationBonus, 1e-5f);
                Assert.AreEqual(0f, combat.ContagionRange, 1e-5f);
                Assert.AreEqual(-1, combat.ContagionTarget(4f, new[] { (true, 2f) }));
            }
        }

        [Test]
        public void WarlockModifiersReturnNeutralAtZeroAndExpectedValuesAtRankFive()
        {
            var pool = Recipe(SkillCatalog.Warlock, "penumbra_pool");
            var bolt = Recipe(SkillCatalog.Warlock, "umbral_bolt");
            var price = Recipe(SkillCatalog.Warlock, "blood_price");
            var cursed = new StatusSet();
            cursed.Apply(Status.Curse);

            var none = Warlock();
            Assert.AreEqual(1f, none.ZoneDurationFactor(pool), 1e-5f);
            Assert.AreEqual(1f, none.AfflictedTargetFactor(cursed), 1e-5f);
            Assert.AreEqual(1f, none.DrainHealFactor, 1e-5f);
            Assert.AreEqual(1f, none.LifeCostSkillDamageFactor(price), 1e-5f);
            Assert.AreEqual(1f, none.SkillLifeCostFactor(price), 1e-5f);
            Assert.AreEqual(0f, none.CurseStrengthBonus, 1e-5f);
            Assert.AreEqual(0f, none.CurseDurationBonus, 1e-5f);
            Assert.AreEqual(0f, none.ContagionRange, 1e-5f);
            Assert.AreEqual(-1, none.ContagionTarget(4f, new[] { (true, 2f) }));

            var max1 = Warlock(
                (PassiveId.LingeringShadow, 5),
                (PassiveId.ColdAsh, 5),
                (PassiveId.Thirst, 5));
            Assert.AreEqual(1.75f, max1.ZoneDurationFactor(pool), 1e-5f);
            Assert.AreEqual(1f, max1.ZoneDurationFactor(bolt), 1e-5f);
            Assert.AreEqual(1.20f, max1.AfflictedTargetFactor(cursed), 1e-5f);
            Assert.AreEqual(1.50f, max1.DrainHealFactor, 1e-5f);

            var max2 = Warlock(
                (PassiveId.FleshAsCoin, 5),
                (PassiveId.CrimsonDebt, 5),
                (PassiveId.DeepCurse, 5));
            Assert.AreEqual(1.30f, max2.LifeCostSkillDamageFactor(price), 1e-5f);
            Assert.AreEqual(1f, max2.LifeCostSkillDamageFactor(bolt), 1e-5f);
            Assert.AreEqual(0.75f, max2.SkillLifeCostFactor(price), 1e-5f);
            Assert.AreEqual(1f, max2.SkillLifeCostFactor(bolt), 1e-5f);
            Assert.AreEqual(0.10f, max2.CurseStrengthBonus, 1e-5f);

            var max3 = Warlock((PassiveId.LongDusk, 5), (PassiveId.Contagion, 5));
            Assert.AreEqual(5f, max3.CurseDurationBonus, 1e-5f);
            Assert.AreEqual(8f, max3.ContagionRange, 1e-5f);
            Assert.AreEqual(0, max3.ContagionTarget(4f, new[] { (true, 8f) }));
        }

        [Test]
        public void LingeringShadowExtendsZoneSkillsOnlyAndAddsPulses()
        {
            var pool = Recipe(SkillCatalog.Warlock, "penumbra_pool");      // Ground + Interval (6 hits, 1 s)
            var rain = Recipe(SkillCatalog.Marksman, "feather_downpour");  // Ground + Interval (3 hits, 1 s)
            var darts = Recipe(SkillCatalog.Sorcerer, "magic_darts");      // Shot + Interval (not a zone)
            var orb = Recipe(SkillCatalog.Sorcerer, "arcane_orb");         // Ground, Interval = 0 (not persistent)
            var bolt = Recipe(SkillCatalog.Warlock, "umbral_bolt");        // Shot

            Assert.IsTrue(SkillRules.IsZone(pool));
            Assert.IsTrue(SkillRules.IsZone(rain));
            Assert.IsFalse(SkillRules.IsZone(darts));
            Assert.IsFalse(SkillRules.IsZone(orb));
            Assert.IsFalse(SkillRules.IsZone(bolt));

            float[] factors = { 1.15f, 1.30f, 1.45f, 1.60f, 1.75f };
            int[] expectedExtra = { 1, 2, 3, 4, 5 }; // 6 * factor rounded: 7, 8, 9, 10, 11 hits
            for (int r = 1; r <= 5; r++)
            {
                var c = Warlock((PassiveId.LingeringShadow, r));
                Assert.AreEqual(factors[r - 1], c.ZoneDurationFactor(pool), 1e-5f, $"pool rank {r}");
                Assert.AreEqual(factors[r - 1], c.ZoneDurationFactor(rain), 1e-5f, $"rain rank {r}");
                Assert.AreEqual(1f, c.ZoneDurationFactor(darts), 1e-5f, $"darts rank {r}");
                Assert.AreEqual(1f, c.ZoneDurationFactor(orb), 1e-5f, $"orb rank {r}");
                Assert.AreEqual(expectedExtra[r - 1], SkillRules.ZoneExtraHits(pool, c.ZoneDurationFactor(pool)), $"extra hits rank {r}");
            }

            var top = Warlock((PassiveId.LingeringShadow, 5));
            float factor = top.ZoneDurationFactor(pool);
            Assert.AreEqual(10.5f, SkillRules.ZoneDuration(pool, factor), 1e-4f);
            var pulse = new SkillPulse(pool, SkillRules.ZoneExtraHits(pool, factor));
            int total = 0;
            for (int i = 0; i < 12; i++) total += pulse.Advance(i == 0 ? 0f : pool.Interval);
            Assert.AreEqual(11, total, "6 base pulses + 5 extra pulses at +75 % duration");
            Assert.IsTrue(pulse.Done);
        }

        [Test]
        public void ColdAshAndThirstScaleAfflictedTargetsAndDrainHealing()
        {
            var cursed = new StatusSet(); cursed.Apply(Status.Curse);
            var poisoned = new StatusSet(); poisoned.Apply(Status.Poison);
            var both = new StatusSet(); both.Apply(Status.Curse); both.Apply(Status.Poison);
            var burning = new StatusSet(); burning.Apply(Status.Burn);
            var clean = new StatusSet();

            float[] ash = { 1.04f, 1.08f, 1.12f, 1.16f, 1.20f };
            float[] thirst = { 1.10f, 1.20f, 1.30f, 1.40f, 1.50f };
            for (int r = 1; r <= 5; r++)
            {
                var c = Warlock((PassiveId.ColdAsh, r));
                Assert.AreEqual(ash[r - 1], c.AfflictedTargetFactor(cursed), 1e-5f, $"Curse rank {r}");
                Assert.AreEqual(ash[r - 1], c.AfflictedTargetFactor(poisoned), 1e-5f, $"Poison rank {r}");
                Assert.AreEqual(ash[r - 1], c.AfflictedTargetFactor(both), 1e-5f, $"both do not double-stack rank {r}");
                Assert.AreEqual(1f, c.AfflictedTargetFactor(burning), 1e-5f, $"Burn unaffected rank {r}");
                Assert.AreEqual(1f, c.AfflictedTargetFactor(clean), 1e-5f, $"clean unaffected rank {r}");

                Assert.AreEqual(thirst[r - 1], Warlock((PassiveId.Thirst, r)).DrainHealFactor, 1e-5f, $"Thirst rank {r}");
            }

            var top = Warlock((PassiveId.Thirst, 5));
            Assert.AreEqual(30f, SkillRules.DrainHeal(40f, 50f, top.DrainHealFactor), 1e-4f, "20 base drain -> 30 at +50 %");
            Assert.AreEqual(80f, SkillRules.ApplyDrain(50f, 100f, 40f, 50f, null, top.DrainHealFactor), 1e-4f);
            Assert.AreEqual(50f + 30f * CombatTuning.CurseHealFactor, SkillRules.ApplyDrain(50f, 100f, 40f, 50f, cursed, top.DrainHealFactor), 1e-4f);
        }

        [Test]
        public void FleshAsCoinAndCrimsonDebtScaleLifeCostSkillsOnly()
        {
            var price = Recipe(SkillCatalog.Warlock, "blood_price"); // LifeShare 0.20
            var bolt = Recipe(SkillCatalog.Warlock, "umbral_bolt");  // LifeShare 0
            Assert.IsTrue(SkillRules.CostsLife(price));
            Assert.IsFalse(SkillRules.CostsLife(bolt));

            float[] flesh = { 1.06f, 1.12f, 1.18f, 1.24f, 1.30f };
            float[] debt = { 0.95f, 0.90f, 0.85f, 0.80f, 0.75f };
            for (int r = 1; r <= 5; r++)
            {
                Assert.AreEqual(flesh[r - 1], Warlock((PassiveId.FleshAsCoin, r)).LifeCostSkillDamageFactor(price), 1e-5f, $"FleshAsCoin rank {r}");
                Assert.AreEqual(1f, Warlock((PassiveId.FleshAsCoin, r)).LifeCostSkillDamageFactor(bolt), 1e-5f);
                Assert.AreEqual(debt[r - 1], Warlock((PassiveId.CrimsonDebt, r)).SkillLifeCostFactor(price), 1e-5f, $"CrimsonDebt rank {r}");
                Assert.AreEqual(1f, Warlock((PassiveId.CrimsonDebt, r)).SkillLifeCostFactor(bolt), 1e-5f);
            }

            // CrimsonDebt rank 5 lowers blood_price's 15 % life cost to 11.25 % and SkillBar refunds the exact discounted cost.
            var top = Warlock((PassiveId.CrimsonDebt, 5));
            float lifeFactor = top.SkillLifeCostFactor(price);
            var bar = new SkillBar(SkillCatalog.Warlock);
            var vigor = new Vigor(100f);
            var mana = new Vigor(100f);
            float exactHp = 11.25f;
            Assert.AreEqual(SkillRefusal.Health, bar.Use(4, vigor, 10, ref exactHp, 100f, mana, level: 15, lifeCostFactor: lifeFactor), "11.25 hp cannot pay 11.25 hp cost");
            float hp = 12.25f;
            Assert.AreEqual(SkillRefusal.None, bar.Use(4, vigor, 10, ref hp, 100f, mana, level: 15, lifeCostFactor: lifeFactor), "12.25 hp can pay discounted 11.25 hp cost");
            Assert.AreEqual(1f, hp, 1e-4f);
            bar.Refund(4, vigor, ref hp, 100f, mana);
            Assert.AreEqual(12.25f, hp, 1e-4f, "refund returns exact discounted life cost");
        }

        [Test]
        public void DeepCurseAndLongDuskStrengthenAndExtendCurse()
        {
            float[] bonusCut = { 0.02f, 0.04f, 0.06f, 0.08f, 0.10f };
            float[] extraSec = { 1f, 2f, 3f, 4f, 5f };
            for (int r = 1; r <= 5; r++)
            {
                Assert.AreEqual(bonusCut[r - 1], Warlock((PassiveId.DeepCurse, r)).CurseStrengthBonus, 1e-5f, $"DeepCurse rank {r}");
                Assert.AreEqual(extraSec[r - 1], Warlock((PassiveId.LongDusk, r)).CurseDurationBonus, 1e-5f, $"LongDusk rank {r}");
            }

            // Rank 0 keeps base 0.85 factors and 8 s duration.
            var baseSet = new StatusSet();
            baseSet.Apply(Status.Curse, seconds: CombatTuning.CurseTime + Warlock().CurseDurationBonus, curseStrengthBonus: Warlock().CurseStrengthBonus);
            Assert.AreEqual(8f, baseSet.Remaining(Status.Curse), 1e-5f);
            Assert.AreEqual(0.85f, baseSet.DamageFactor, 1e-5f);
            Assert.AreEqual(0.85f, baseSet.HealReceivedFactor, 1e-5f);

            // Rank 5 moves Curse factors from 0.85 down to 0.75 and duration from 8 s to 13 s.
            var top = Warlock((PassiveId.DeepCurse, 5), (PassiveId.LongDusk, 5));
            var s = new StatusSet();
            s.Apply(Status.Curse, seconds: CombatTuning.CurseTime + top.CurseDurationBonus, curseStrengthBonus: top.CurseStrengthBonus);
            Assert.AreEqual(13f, s.Remaining(Status.Curse), 1e-5f);
            Assert.AreEqual(0.75f, s.DamageFactor, 1e-5f);
            Assert.AreEqual(0.75f, s.HealReceivedFactor, 1e-5f);
            Assert.AreEqual(0.10f, s.CurseBonus, 1e-5f);

            // With Poison (0.85) also active, stronger DeepCurse cut (0.75) wins without multiplying.
            s.Apply(Status.Poison);
            Assert.AreEqual(0.75f, s.HealReceivedFactor, 1e-5f);

            // Reapplying a weaker Curse does not overwrite the stronger DeepCurse cut.
            s.Apply(Status.Curse);
            Assert.AreEqual(0.75f, s.DamageFactor, 1e-5f);

            // Expiry resets curseBonus so a later plain Curse returns to 0.85.
            s.Tick(14f, active: true);
            Assert.IsFalse(s.Has(Status.Curse));
            Assert.AreEqual(0f, s.CurseBonus, 1e-5f);
            s.Apply(Status.Curse);
            Assert.AreEqual(0.85f, s.DamageFactor, 1e-5f);
            Assert.AreEqual(0.85f, s.HealReceivedFactor, 1e-5f);

            // Cleanse also resets curseBonus.
            s.Apply(Status.Curse, curseStrengthBonus: 0.10f);
            Assert.AreEqual(Status.Curse, s.Cleanse());
            Assert.AreEqual(0f, s.CurseBonus, 1e-5f);
        }

        [Test]
        public void ContagionPicksNearestLivingCandidateWithinRangeAndPreservesRemainingDuration()
        {
            float[] ranges = { 4f, 5f, 6f, 7f, 8f };
            for (int r = 1; r <= 5; r++)
            {
                var c = Warlock((PassiveId.Contagion, r));
                Assert.AreEqual(ranges[r - 1], c.ContagionRange, 1e-5f, $"Contagion rank {r}");
                Assert.AreEqual(0, c.ContagionTarget(3f, new[] { (true, ranges[r - 1]) }), $"exact boundary rank {r}");
                Assert.AreEqual(-1, c.ContagionTarget(3f, new[] { (true, ranges[r - 1] + 0.01f) }), $"past boundary rank {r}");
            }

            var top = Warlock((PassiveId.Contagion, 5));
            var candidates = new[]
            {
                (alive: false, distance: 1f),   // dead: ignored
                (alive: true, distance: 9f),    // beyond 8 m: ignored
                (alive: true, distance: 6.5f),  // living in range
                (alive: true, distance: 3.2f),  // nearest living in range
            };
            Assert.AreEqual(3, top.ContagionTarget(4.5f, candidates));
            Assert.AreEqual(-1, top.ContagionTarget(0f, candidates), "no curse remaining -> no spread");
            Assert.AreEqual(-1, Warlock().ContagionTarget(4.5f, candidates), "rank 0 -> no spread");

            // Spread preserves remaining duration and DeepCurse strength.
            var dying = new StatusSet();
            dying.Apply(Status.Curse, seconds: 10f, curseStrengthBonus: 0.10f);
            dying.Tick(3.5f, active: true);
            float remaining = dying.Remaining(Status.Curse);
            Assert.AreEqual(6.5f, remaining, 1e-4f);

            var next = new StatusSet();
            next.Apply(Status.Curse, seconds: remaining, curseStrengthBonus: dying.CurseBonus);
            Assert.AreEqual(6.5f, next.Remaining(Status.Curse), 1e-4f);
            Assert.AreEqual(0.75f, next.DamageFactor, 1e-5f);
        }

#if UNITY_5_3_OR_NEWER
        // ---- Stats panel (C) sync: CombatStatSummary & ArenaBootstrap.FormatStatsSummary ----

        [Test]
        public void CombatStatSummaryAppliesAlwaysOnPassivesAndKeepsConditionalsOut()
        {
            var stats = StatBlock.Reference();
            var sheet = new StatSheet();
            var bow = new Loadout(WeaponGenerator.Generate(WeaponFamily.Bow, 7919, null, Rarity.Common), null, Armour.Leather);
            var swordAndShield = new Loadout(
                WeaponGenerator.Generate(WeaponFamily.Sword, 7919, null, Rarity.Common),
                WeaponGenerator.Generate(WeaponFamily.Shield, 7919, null, Rarity.Common),
                Armour.Plate);
            var daggerLight = new Loadout(WeaponGenerator.Generate(WeaponFamily.Dagger, 7919, null, Rarity.Common), null, Armour.Cloth);

            // Marksman: Carcaj Ligero applies to bow attack speed (not sword), Salto Largo adds to dodge distance,
            // while Distancia Justa is conditional and never changes basic/heavy damage.
            var marksman = Marksman((PassiveId.LightQuiver, 5), (PassiveId.LongLeap, 5), (PassiveId.RightDistance, 5));
            var bowPlain = CombatStatSummary.Compute(stats, bow, sheet, Marksman(), ArenaPlayer.Speed);
            var bowSummary = CombatStatSummary.Compute(stats, bow, sheet, marksman, ArenaPlayer.Speed);
            Assert.AreEqual(1.15f, bowSummary.QuiverFactor, 1e-5f);
            Assert.AreEqual(CombatRules.AttackSpeed(bow, bowPlain.StatAttackSpeedFactor * 1.15f), bowSummary.AttackSpeed, 1e-5f);
            Assert.AreEqual(bowPlain.BasicDamage, bowSummary.BasicDamage, 1e-5f, "Distancia Justa is conditional");
            Assert.AreEqual((CombatRules.DodgeDistance(bow) + 1.5f) * StatRules.Agility(stats), bowSummary.DodgeDistance, 1e-5f);
            Assert.AreEqual(1f, CombatStatSummary.Compute(stats, swordAndShield, sheet, marksman, ArenaPlayer.Speed).QuiverFactor, 1e-5f, "Carcaj Ligero does not apply to melee");

            // Thief: Pulso Frío multiplies crit multiplier; Sin Peso extends Light dodge distance only; Ventaja stays conditional.
            var thiefBuild = new PassiveBuild();
            thiefBuild.SetClass(AdventurerClass.Thief);
            for (int i = 0; i < 5; i++) { thiefBuild.Raise(PassiveId.ColdPulse); thiefBuild.Raise(PassiveId.Weightless); thiefBuild.Raise(PassiveId.Advantage); }
            var thief = new PassiveCombat(thiefBuild);
            var thiefLight = CombatStatSummary.Compute(stats, daggerLight, sheet, thief, ArenaPlayer.Speed);
            Assert.AreEqual(StatRules.CritMultiplier(stats, false, 1.25f), thiefLight.CritMultiplier, 1e-5f);
            Assert.AreEqual(CombatRules.DodgeDistance(daggerLight, 1f) * StatRules.Agility(stats), thiefLight.DodgeDistance, 1e-5f);
            Assert.AreEqual(0f, CombatStatSummary.Compute(stats, swordAndShield, sheet, thief, ArenaPlayer.Speed).LightDodgeBonus, 1e-5f);

            // Brawler: Nudillos de Piedra raises basic damage; Desliz extends dodge invulnerability.
            var brawler = Brawler((PassiveId.StoneKnuckles, 5), (PassiveId.Slip, 5));
            var brawlerPlain = CombatStatSummary.Compute(stats, daggerLight, sheet, Brawler(), ArenaPlayer.Speed);
            var brawlerSummary = CombatStatSummary.Compute(stats, daggerLight, sheet, brawler, ArenaPlayer.Speed);
            Assert.AreEqual(brawlerPlain.BasicDamage * 1.20f, brawlerSummary.BasicDamage, 1e-4f);
            Assert.AreEqual(StatRules.DodgeInvulnerable(stats, 0.10f), brawlerSummary.DodgeInvulnerable, 1e-5f);

            // Warrior: Brazo de Yunque raises heavy damage; Encadenado Feroz stays out even with active stacks; Adrenalina stays out of move speed.
            var warrior = With((PassiveId.AnvilArm, 5), (PassiveId.FeralChain, 5), (PassiveId.Adrenaline, 5));
            warrior.HeavyResolved(true);
            warrior.HeavyResolved(true);
            var warriorPlain = CombatStatSummary.Compute(stats, swordAndShield, sheet, With(), ArenaPlayer.Speed);
            var warriorSummary = CombatStatSummary.Compute(stats, swordAndShield, sheet, warrior, ArenaPlayer.Speed);
            Assert.AreEqual(warriorPlain.HeavyDamage * 1.25f, warriorSummary.HeavyDamage, 1e-4f, "only always-on Brazo de Yunque enters the heavy number");
            Assert.AreEqual(warriorPlain.WalkSpeed, warriorSummary.WalkSpeed, 1e-5f, "Adrenalina is conditional");
            Assert.AreEqual(warriorPlain.RunSpeed, warriorSummary.RunSpeed, 1e-5f, "Adrenalina is conditional");

            // Knight: Hábito de Hierro raises walk, run and dodge distance on Heavy gear only.
            var knightBuild = new PassiveBuild();
            knightBuild.SetClass(AdventurerClass.Knight);
            for (int i = 0; i < 5; i++) knightBuild.Raise(PassiveId.IronHabit);
            var knight = new PassiveCombat(knightBuild);
            var heavyPlain = CombatStatSummary.Compute(stats, swordAndShield, sheet, With(), ArenaPlayer.Speed);
            var heavyKnight = CombatStatSummary.Compute(stats, swordAndShield, sheet, knight, ArenaPlayer.Speed);
            Assert.AreEqual(1.20f, heavyKnight.IronHabitMoveFactor, 1e-5f);
            Assert.AreEqual(heavyPlain.WalkSpeed * 1.20f, heavyKnight.WalkSpeed, 1e-4f);
            Assert.AreEqual(heavyPlain.RunSpeed * 1.20f, heavyKnight.RunSpeed, 1e-4f);
            Assert.AreEqual(heavyPlain.DodgeDistance * 1.20f, heavyKnight.DodgeDistance, 1e-4f);
            Assert.AreEqual(1f, CombatStatSummary.Compute(stats, daggerLight, sheet, knight, ArenaPlayer.Speed).IronHabitMoveFactor, 1e-5f);
        }

        [Test]
        public void StatsPanelTextShowsActivePassiveSourcesAndConditionalNotes()
        {
            var stats = StatBlock.Reference();
            var sheet = new StatSheet();
            sheet.MirrorBuff(Buff.Haste, 8f);
            var bow = new Loadout(WeaponGenerator.Generate(WeaponFamily.Bow, 7919, null, Rarity.Common), null, Armour.Leather);
            var swordAndShield = new Loadout(
                WeaponGenerator.Generate(WeaponFamily.Sword, 7919, null, Rarity.Common),
                WeaponGenerator.Generate(WeaponFamily.Shield, 7919, null, Rarity.Common),
                Armour.Plate);

            // Marksman with bow: Carcaj Ligero and Celeridad in attack speed; Distancia Justa in conditional note.
            var marksman = Marksman((PassiveId.LightQuiver, 5), (PassiveId.RightDistance, 5));
            string bowText = ArenaBootstrap.FormatStatsSummary(stats, bow, sheet, marksman, ArenaPlayer.Speed);
            StringAssert.Contains("+15 % (Celeridad)", bowText);
            StringAssert.Contains("+15 % (Carcaj Ligero)", bowText);
            StringAssert.Contains("condicional:", bowText);
            StringAssert.Contains("Distancia Justa", bowText);
            StringAssert.DoesNotContain("Salto Largo", bowText, "not bought -> not mentioned in Paso rápido");

            // Brawler: Nudillos de Piedra in damage, Desliz in invulnerability.
            var brawler = Brawler((PassiveId.StoneKnuckles, 5), (PassiveId.Slip, 5));
            string brawlerText = ArenaBootstrap.FormatStatsSummary(stats, swordAndShield, new StatSheet(), brawler, ArenaPlayer.Speed);
            StringAssert.Contains("+20 % (Nudillos de Piedra)", brawlerText);
            StringAssert.Contains($"+{0.10f:0.00} s (Desliz)", brawlerText);

            // Warrior: Brazo de Yunque inline on heavy; Encadenado Feroz and Adrenalina on conditional note.
            var warrior = With((PassiveId.AnvilArm, 5), (PassiveId.FeralChain, 5), (PassiveId.Adrenaline, 5));
            string warriorText = ArenaBootstrap.FormatStatsSummary(stats, swordAndShield, new StatSheet(), warrior, ArenaPlayer.Speed);
            StringAssert.Contains("+25 % (Brazo de Yunque)", warriorText);
            StringAssert.Contains("condicional:", warriorText);
            StringAssert.Contains("Adrenalina", warriorText);
            StringAssert.Contains("Encadenado Feroz", warriorText);

            // Thief: Pulso Frío inline on crit multiplier; Ventaja on conditional note.
            var thiefBuild = new PassiveBuild();
            thiefBuild.SetClass(AdventurerClass.Thief);
            for (int i = 0; i < 5; i++) { thiefBuild.Raise(PassiveId.ColdPulse); thiefBuild.Raise(PassiveId.Advantage); }
            string thiefText = ArenaBootstrap.FormatStatsSummary(stats, swordAndShield, new StatSheet(), new PassiveCombat(thiefBuild), ArenaPlayer.Speed);
            StringAssert.Contains("+25 % (Pulso Frío)", thiefText);
            StringAssert.Contains("condicional:", thiefText);
            StringAssert.Contains("Ventaja", thiefText);

            // Knight with heavy gear: Hábito de Hierro inline on move and dash lines.
            var knightBuild = new PassiveBuild();
            knightBuild.SetClass(AdventurerClass.Knight);
            for (int i = 0; i < 5; i++) knightBuild.Raise(PassiveId.IronHabit);
            string knightText = ArenaBootstrap.FormatStatsSummary(stats, swordAndShield, new StatSheet(), new PassiveCombat(knightBuild), ArenaPlayer.Speed);
            StringAssert.Contains("+20 % (Hábito de Hierro)", knightText);
            StringAssert.DoesNotContain("condicional:", knightText);
        }

#endif
        [Test]
        public void PassiveFigureMatchesEveryNumberAndUnitInsideDescribeAcrossAllRanks()
        {
            var numberPattern = new System.Text.RegularExpressions.Regex(@"[+\u2212]?\d+(?:[.,]\d+)?");
            foreach (PassiveId id in System.Enum.GetValues(typeof(PassiveId)))
            {
                for (int rank = 1; rank <= PassiveTuning.Ranks; rank++)
                {
                    string fig = DisplayText.PassiveFigure(id, rank);
                    string desc = DisplayText.Describe(id, rank);
                    Assert.IsFalse(string.IsNullOrEmpty(fig), $"{id} rank {rank} figure empty");

                    var numbers = numberPattern.Matches(fig);
                    Assert.Greater(numbers.Count, 0, $"{id} rank {rank} figure '{fig}' had no numbers");
                    foreach (System.Text.RegularExpressions.Match m in numbers)
                        StringAssert.Contains(m.Value, desc, $"{id} rank {rank}: number '{m.Value}' missing from '{desc}'");

                    foreach (string part in fig.Split(new[] { " / " }, System.StringSplitOptions.RemoveEmptyEntries))
                        StringAssert.Contains(part, desc, $"{id} rank {rank}: unit figure '{part}' missing from '{desc}'");
                }
            }
        }

        // ---- Effect tests for the general passives and Golpe Seco, through the Core rules the arena calls. ----

        [Test]
        public void ColdBloodShortensTheStatusesPutOnTheHolderAtRankFive()
        {
            var plain = new StatusSet();
            plain.Apply(Status.Burn);
            var cold = new StatusSet();
            cold.Apply(Status.Burn, With((PassiveId.ColdBlood, 5)).StatusFactor);
            Assert.AreEqual(plain.Remaining(Status.Burn) * 0.75f, cold.Remaining(Status.Burn), 1e-4f);
        }

        [Test]
        public void SecondStepMakesTheQuickStepCostLessVigor()
        {
            var fists = new Loadout(Weapon.Fists());
            float baseCost = CombatRules.DodgeVigor(fists, 0f);
            float paid = baseCost * With((PassiveId.SecondStep, 5)).DodgeVigorFactor;
            Assert.AreEqual(baseCost * 0.8f, paid, 1e-4f);
        }

        [Test]
        public void BreatherRegeneratesVigorFasterOnlyAfterThreeQuietSeconds()
        {
            var r = With((PassiveId.Breather, 5));
            r.Fought(0);
            float Regained(double now)
            {
                var v = new Vigor(100);
                v.Spend(50, -10);
                v.Tick(0.1f, now, false, r.RegenFactor(now));
                return v.Current - 50;
            }
            Assert.AreEqual(Regained(1) * 1.5f, Regained(3), 1e-3f, "from the third second on it regenerates 50 % faster");
        }

        [Test]
        public void DryBlowAddsItsSecondsToEverySkillStun()
        {
            var slam = System.Array.Find(SkillCatalog.Knight, r => r.Id == "shield_slam");
            var build = new PassiveBuild(); build.SetClass(AdventurerClass.Knight);
            for (int i = 0; i < 5; i++) Assert.IsTrue(build.Raise(PassiveId.DryBlow));
            var dry = new PassiveCombat(build);
            Assert.AreEqual(slam.Sum(SkillEffectKind.Stun) + 0.5f, slam.Sum(SkillEffectKind.Stun) + dry.StunBonus, 1e-5f);
            Assert.AreEqual(0f, With().StunBonus, 1e-5f);
        }

        // The skill card and the character's numbers said the same for a plain sword and for the same one at +5, which hits 30% harder.
        [Test]
        public void TheCardsCountTheWeaponsOwnStory()
        {
            Weapon Sword(int temper)
            {
                var w = WeaponGenerator.Generate(WeaponFamily.Sword, 3);
                w.Passive = null;
                w.History = new WeaponChronicle { TemperLevel = temper, Kills = 20 };
                return w;
            }
            var plain = Sword(0);
            plain.History = null;
            var five = Sword(5);
            var stats = StatBlock.Reference();
            var skill = System.Array.Find(SkillCatalog.Warrior, r => r.Id == "breaker");
            float factor = 1.3f * 1.02f;

            Assert.AreEqual(SkillRules.ExpectedHit(new Loadout(plain), skill, stats) * factor, SkillRules.ExpectedHit(new Loadout(five), skill, stats), 0.01f, "skill card");
            var before = CombatStatSummary.Compute(stats, new Loadout(plain), new StatSheet(), null, 4f);
            var after = CombatStatSummary.Compute(stats, new Loadout(five), new StatSheet(), null, 4f);
            Assert.AreEqual(before.BasicDamage * factor, after.BasicDamage, 0.01f, "basic");
            Assert.AreEqual(before.HeavyDamage * factor, after.HeavyDamage, 0.01f, "heavy");
        }

        // "Enfriamiento de habilidades de desplazamiento y arrojadas": the leap behind the target is one (DECISIONES 2026-11-22).
        [Test]
        public void LooseHandShortensTheLeapToo()
        {
            var build = new PassiveBuild(30);
            build.SetClass(AdventurerClass.Thief);
            for (int i = 0; i < 5; i++) build.Raise(PassiveId.LooseHand);
            var passives = new PassiveCombat(build);
            Assert.AreEqual(passives.SkillCooldownFactor(System.Array.Find(SkillCatalog.Thief, r => r.Id == "smoke_veil")),
                passives.SkillCooldownFactor(System.Array.Find(SkillCatalog.Thief, r => r.Id == "advantage_leap")), 1e-4f);
        }
    }
}
