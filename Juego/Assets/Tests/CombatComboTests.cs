using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class CombatComboTests
    {
        [Test]
        public void ComboEventsClimbStyleRanksAndTrackBest()
        {
            var c = new CombatComboState();
            Assert.AreEqual(StyleRank.None, c.Rank);
            for (int i = 0; i < 4; i++) c.Register(StyleEvent.LightHit);
            Assert.AreEqual(4, c.Count);
            Assert.AreEqual(StyleRank.D, c.Rank);
            Assert.Greater(c.CritBonus, 0f);
            Assert.Greater(c.XpMultiplier, 1f);

            for (int i = 0; i < 15; i++) c.Register(StyleEvent.Reaction);
            Assert.AreEqual(StyleRank.SSS, c.Rank);
            Assert.AreEqual(StyleRank.SSS, c.BestRank);
            Assert.AreEqual(15, c.ReactionsTriggered);
            Assert.AreEqual("SSS", CombatComboState.RankLabel(c.Rank));
        }

        [Test]
        public void DecayEventuallyResetsComboAndScore()
        {
            var c = new CombatComboState();
            c.Register(StyleEvent.Parry);
            Assert.Greater(c.Score, 0f);
            c.Tick(CombatComboTuning.DecaySeconds + 0.1f);
            c.Tick(5f);
            Assert.AreEqual(0f, c.Score);
            Assert.AreEqual(0, c.Count);
            Assert.AreEqual(StyleRank.None, c.Rank);
        }

        [Test]
        public void HeavyHitResetsCountAndHalvesScore()
        {
            var c = new CombatComboState();
            c.Register(StyleEvent.Kill);
            float before = c.Score;
            c.ResetOnHeavyHit();
            Assert.AreEqual(0, c.Count);
            Assert.AreEqual(before * (1f - CombatComboTuning.HeavyHitPenaltyShare), c.Score, 0.01f);
        }

        [Test]
        public void WeaponPassivesEvaluateAllFourIndices()
        {
            var blood = new Weapon { Rarity = Rarity.Rare, Passive = WeaponPassiveTuning.Bloodlust };
            var edge = new Weapon { Rarity = Rarity.Rare, Passive = WeaponPassiveTuning.EternalEdge };
            var b = WeaponPassiveRules.Evaluate(blood, edge);
            Assert.Greater(b.LifestealShare, 0f);
            Assert.Greater(b.DamageFactor, 1f);
            Assert.Greater(b.CritBonus, 0f);

            var hero = new Weapon { Rarity = Rarity.Epic, Passive = WeaponPassiveTuning.HeroesBlessing };
            var wind = new Weapon { Rarity = Rarity.Common, Passive = WeaponPassiveTuning.SecondWind };
            var b2 = WeaponPassiveRules.Evaluate(hero, wind);
            Assert.Greater(b2.VsEliteBossFactor, 1f);
            Assert.Less(b2.DamageTakenFactor, 1f);
            Assert.Greater(b2.VigorOnKill, 0f);
        }
    }
}
