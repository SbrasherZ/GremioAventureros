using System;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public sealed class RelicCoresAndMinigamesTests
    {
        [Test]
        public void CoreTierMappingAndPricesScaleWithRank()
        {
            Assert.AreEqual(CoreTier.Common, CoreRules.TierForRank(Rank.F));
            Assert.AreEqual(CoreTier.Common, CoreRules.TierForRank(Rank.E));
            Assert.AreEqual(CoreTier.Uncommon, CoreRules.TierForRank(Rank.D));
            Assert.AreEqual(CoreTier.Rare, CoreRules.TierForRank(Rank.C));
            Assert.AreEqual(CoreTier.Epic, CoreRules.TierForRank(Rank.B));
            Assert.AreEqual(CoreTier.Legendary, CoreRules.TierForRank(Rank.A));
            Assert.AreEqual(CoreTier.Mythic, CoreRules.TierForRank(Rank.S));

            Assert.AreEqual(CoreTier.Mythic, CoreRules.TierForRank(Rank.S));
            Assert.IsFalse(CoreRules.CanFuseShards(2));
            Assert.IsTrue(CoreRules.CanFuseShards(CoreRules.ShardsPerCore));
            Assert.AreEqual(CoreRules.ShardMythicId, CoreRules.ShardIdForTier(CoreTier.Mythic));

            Assert.Less(CoreRules.CrownSellPrice(CoreTier.Common), CoreRules.CrownSellPrice(CoreTier.Uncommon));
            Assert.Less(CoreRules.CrownSellPrice(CoreTier.Uncommon), CoreRules.CrownSellPrice(CoreTier.Rare));
            Assert.Less(CoreRules.CrownSellPrice(CoreTier.Rare), CoreRules.CrownSellPrice(CoreTier.Epic));
            Assert.Less(CoreRules.CrownSellPrice(CoreTier.Epic), CoreRules.CrownSellPrice(CoreTier.Legendary));
            Assert.Less(CoreRules.CrownSellPrice(CoreTier.Legendary), CoreRules.CrownSellPrice(CoreTier.Mythic));

            Assert.Less(CoreRules.GuildServiceFee(CoreTier.Common), CoreRules.GuildServiceFee(CoreTier.Mythic));
            Assert.GreaterOrEqual(CoreRules.GuildServiceFee(CoreTier.Common), 100);
            Assert.GreaterOrEqual(CoreRules.GuildServiceFee(CoreTier.Mythic), 5000);
        }

        [Test]
        public void RollTierForRankProducesCrossTierRandomness()
        {
            var r = new Random(12345);
            var seenD = new System.Collections.Generic.HashSet<CoreTier>();
            for (int i = 0; i < 300; i++)
                seenD.Add(CoreRules.RollTierForRank(Rank.D, r));
            Assert.IsTrue(seenD.Contains(CoreTier.Common));
            Assert.IsTrue(seenD.Contains(CoreTier.Uncommon));
            Assert.IsTrue(seenD.Contains(CoreTier.Rare));

            var (winner, shards) = CoreRules.ResolvePartyDiceRoll(4, new Random(7));
            Assert.That(winner, Is.InRange(0, 3));
            Assert.AreEqual(1, shards);
            Assert.AreEqual(100, CoreRules.ResolvePartyAuctionSplit(300, 4));
        }

        [Test]
        public void PurifyCoreProducesUnappraisedWeaponAndRewards()
        {
            var res = CoreRules.Purify(CoreTier.Mythic, new Random(7), 7);
            Assert.IsNotNull(res.Weapon);
            Assert.IsNull(res.Weapon.AppraisedValue, "Purified weapons must start unappraised so the Appraiser job stays valuable.");
            Assert.Greater(res.BonusCopper, 0);
            Assert.GreaterOrEqual(res.Rarity, Rarity.Rare);
        }

        [Test]
        public void AppraisalDepthAndCertifiedValueScaleWithAppraiserJobAndCrystal()
        {
            Assert.AreEqual(AppraisalDepth.RoughEstimate, AppraisalRules.DepthFor(0, 0));
            Assert.AreEqual(AppraisalDepth.RoughEstimate, AppraisalRules.DepthFor(0, 2));
            Assert.AreEqual(AppraisalDepth.ExactStats, AppraisalRules.DepthFor(1, 0));
            Assert.AreEqual(AppraisalDepth.RevealsPassives, AppraisalRules.DepthFor(1, 1));
            Assert.AreEqual(AppraisalDepth.RevealsCurses, AppraisalRules.DepthFor(7, 0));

            var w = WeaponGenerator.Generate(WeaponFamily.Sword, 12, 34, Rarity.Rare);
            w.AppraisedValue = null;
            double before = AppraisalRules.CertifiedValueMultiplier(w);
            AppraisalRules.AppraiseWeapon(w, 6, 1, new Random(12));
            double after = AppraisalRules.CertifiedValueMultiplier(w);
            Assert.IsNotNull(w.AppraisedValue);
            Assert.Greater(after, before);
        }

        [Test]
        public void BlacksmithRingStrikesScaleByRarityAndScoreQuality()
        {
            Assert.AreEqual(5, MinigameQualityRules.BlacksmithStrikesFor(Rarity.Common));
            Assert.AreEqual(7, MinigameQualityRules.BlacksmithStrikesFor(Rarity.Uncommon));
            Assert.AreEqual(9, MinigameQualityRules.BlacksmithStrikesFor(Rarity.Rare));
            Assert.AreEqual(12, MinigameQualityRules.BlacksmithStrikesFor(Rarity.Epic));

            var s = new BlacksmithRingSession(Rarity.Common, 5);
            Assert.AreEqual(HitGrade.Perfect, s.EvaluateRadius(BlacksmithRingSession.TargetRadius));
            Assert.AreEqual(HitGrade.Miss, s.EvaluateRadius(0.95f));
            while (!s.Completed)
                s.Tick(0f, false, true, 0f);
            Assert.IsTrue(s.Completed);
            Assert.AreEqual(5, s.CurrentStrike);
        }

        [Test]
        public void AllOtherJobMinigamesProgressAndComplete()
        {
            var cook = new CookFlameSession(3, true);
            for (int i = 0; i < 120; i++) cook.Tick(0.1f, true, false, 0f);
            Assert.IsTrue(cook.Completed);
            Assert.GreaterOrEqual(cook.BuffDurationMultiplier, 1f);

            var alch = new AlchemistCauldronSession(3, 1);
            for (int i = 0; i < 6; i++)
            {
                alch.Tick(0.4f, true, false, 0f);  // vent pressure down
                alch.Tick(0.05f, false, true, 0f); // add reagent cleanly
            }
            Assert.IsTrue(alch.Completed);

            var tailor = new TailorSeamSession(2, Rarity.Common);
            for (int i = 0; i < 100; i++) tailor.Tick(0.1f, false, false, 0f);
            Assert.IsTrue(tailor.Completed);

            var tanner = new TannerCutSession(2, Rarity.Common);
            for (int i = 0; i < 100; i++) tanner.Tick(0.1f, true, false, 0f);
            Assert.IsTrue(tanner.Completed);

            var app = new AppraiserLensSession(5, 42);
            for (int i = 0; i < 120; i++) app.Tick(0.1f, false, false, 0.2f);
            Assert.IsTrue(app.Completed);
        }
    }
}
