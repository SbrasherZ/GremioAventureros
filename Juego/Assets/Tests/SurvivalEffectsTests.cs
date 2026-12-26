using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public sealed class SurvivalEffectsTests
    {
        [Test]
        public void WellFedAndHydratedHasNoDebuffs()
        {
            var s = SurvivalRules.Evaluate(100, 100);
            Assert.AreEqual(1f, s.StrengthMult, 0.001f);
            Assert.AreEqual(1f, s.MaxManaMult, 0.001f);
            Assert.AreEqual(1f, s.ManaRegenMult, 0.001f);
            Assert.AreEqual(1f, s.MaxStaminaMult, 0.001f);
            Assert.AreEqual(1f, s.StaminaRegenMult, 0.001f);
            Assert.IsFalse(s.IsHungry);
            Assert.IsFalse(s.IsThirsty);
        }

        [Test]
        public void ZeroHungerReducesStrengthMaxManaAndManaRegen()
        {
            var s = SurvivalRules.Evaluate(0, 100);
            Assert.AreEqual(SurvivalTuning.MinStrengthMult, s.StrengthMult, 0.001f);
            Assert.AreEqual(SurvivalTuning.MinMaxManaMult, s.MaxManaMult, 0.001f);
            Assert.AreEqual(SurvivalTuning.MinManaRegenMult, s.ManaRegenMult, 0.001f);
            Assert.AreEqual(1f, s.MaxStaminaMult, 0.001f);
            Assert.IsTrue(s.IsHungry);
            Assert.IsTrue(s.IsStarving);
        }

        [Test]
        public void ZeroThirstReducesMaxStaminaAndStaminaRegen()
        {
            var s = SurvivalRules.Evaluate(100, 0);
            Assert.AreEqual(SurvivalTuning.MinMaxStaminaMult, s.MaxStaminaMult, 0.001f);
            Assert.AreEqual(SurvivalTuning.MinStaminaRegenMult, s.StaminaRegenMult, 0.001f);
            Assert.AreEqual(1f, s.StrengthMult, 0.001f);
            Assert.IsTrue(s.IsThirsty);
            Assert.IsTrue(s.IsDehydrated);
        }

        [Test]
        public void BreadGrantsNoBuffWhileElaboratedFoodsDo()
        {
            Assert.AreEqual(FoodBuffKind.None, SurvivalRules.BuffForFood(NeedsTuning.BreadId));
            Assert.AreEqual(FoodBuffKind.HeartyStew, SurvivalRules.BuffForFood(SurvivalTuning.StewId));
            Assert.AreEqual(FoodBuffKind.HunterRoast, SurvivalRules.BuffForFood(SurvivalTuning.RoastId));
            Assert.AreEqual(FoodBuffKind.ArcaneSoup, SurvivalRules.BuffForFood(SurvivalTuning.ArcaneSoupId));
            Assert.AreEqual(FoodBuffKind.GuildFeast, SurvivalRules.BuffForFood(SurvivalTuning.FeastId));

            var g = new Guild();
            g.BossHunger = 20;
            ConsumableRules.ApplyBossNeeds(Consumables.Find(NeedsTuning.BreadId), g);
            Assert.AreEqual(FoodBuffKind.None, g.BossFoodBuff.Kind);
            Assert.Greater(g.BossHunger, 20);

            ConsumableRules.ApplyBossNeeds(Consumables.Find(SurvivalTuning.ArcaneSoupId), g);
            Assert.AreEqual(FoodBuffKind.ArcaneSoup, g.BossFoodBuff.Kind);
            var s = SurvivalRules.Evaluate(g.BossHunger, g.BossThirst, g.BossFoodBuff);
            Assert.Greater(s.MaxManaMult, 1.15f);
            Assert.Greater(s.ManaRegenMult, 1.20f);

            g.BossFoodBuff.Tick(300f);
            Assert.IsFalse(g.BossFoodBuff.Active);
            Assert.AreEqual(FoodBuffKind.None, g.BossFoodBuff.Kind);
        }

        [Test]
        public void GuildAdvanceDrainsBossHungerAndThirst()
        {
            var g = new Guild();
            var rng = new System.Random(42);
            g.Advance(0, rng, (_, _, _) => "Mision");
            double startH = g.BossHunger;
            double startT = g.BossThirst;
            g.Advance(Guild.HourSeconds * 2, rng, (_, _, _) => "Mision");
            Assert.Less(g.BossHunger, startH);
            Assert.Less(g.BossThirst, startT);
        }
    }
}
