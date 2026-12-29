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
            foreach (CoreTier tier in Enum.GetValues(typeof(CoreTier)))
            {
                Assert.IsTrue(CoreRules.IsShard(CoreRules.ShardIdForTier(tier)));
                Assert.IsFalse(CoreRules.IsShard(CoreRules.IdForTier(tier)), "a core is no shard");
            }
            Assert.IsFalse(CoreRules.IsShard(CoreRules.PurifierSealId) || CoreRules.IsShard(null));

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
            Assert.AreEqual(7, MinigameQualityRules.BlacksmithStrikesFor(Rarity.Common));
            Assert.AreEqual(9, MinigameQualityRules.BlacksmithStrikesFor(Rarity.Uncommon));
            Assert.AreEqual(11, MinigameQualityRules.BlacksmithStrikesFor(Rarity.Rare));
            Assert.AreEqual(14, MinigameQualityRules.BlacksmithStrikesFor(Rarity.Epic));

            var s = new BlacksmithRingSession(Rarity.Common, 5);
            Assert.AreEqual(HitGrade.Perfect, s.EvaluateRadius(BlacksmithRingSession.TargetRadius));
            Assert.AreEqual(HitGrade.Miss, s.EvaluateRadius(0.95f));
            while (!s.Completed)
                s.Tick(0f, false, true, 0f);
            Assert.IsTrue(s.Completed);
            Assert.AreEqual(7, s.CurrentStrike);
        }

        [Test]
        public void AllOtherJobMinigamesProgressAndComplete()
        {
            var cook = new CookFlameSession(3, true);
            for (int i = 0; i < 160; i++) cook.Tick(0.1f, true, false, 0f);
            Assert.IsTrue(cook.Completed);
            Assert.AreEqual(4, cook.Marks, "every stir is answered or missed");

            var alch = new AlchemistCauldronSession(3, 1);
            for (int i = 0; i < 6; i++)
            {
                alch.Tick(0.4f, true, false, 0f);  // vent pressure down
                alch.Tick(0.05f, false, true, 0f); // add reagent cleanly
            }
            Assert.IsTrue(alch.Completed);

            var tailor = new TailorSeamSession(2, Rarity.Common);
            for (int i = 0; i < 120; i++) tailor.Tick(0.1f, false, false, 0f);
            Assert.IsTrue(tailor.Completed);

            var tanner = new TannerCutSession(2, Rarity.Common);
            for (int i = 0; i < 150; i++) tanner.Tick(0.1f, true, false, 0f);
            Assert.IsTrue(tanner.Completed);

            var app = new AppraiserLensSession(5, 42);
            for (int i = 0; i < 170; i++) app.Tick(0.1f, false, false, 0.2f);
            Assert.IsTrue(app.Completed);
        }

        // A player who does it right gets a masterwork, one who does nothing does not.
        [TestCase(1), TestCase(7), TestCase(42), TestCase(99)]
        public void SkilledHandsEarnAMasterworkAndIdleOnesDoNot(int seed)
        {
            const float dt = 1f / 60f;
            void Play(ICraftingMinigame game, Func<(bool held, float axis)> hands)
            {
                for (int i = 0; i < 60 * 40 && !game.Completed; i++) { var (held, axis) = hands(); game.Tick(dt, held, false, axis); }
                Assert.IsTrue(game.Completed, game.Job.ToString());
            }
            float Towards(float from, float to) => Math.Clamp((to - from) * 20f, -1f, 1f);

            var cook = new CookFlameSession(1, true, seed);
            Play(cook, () => (cook.Heat < cook.TargetCenter, cook.StirLeft < 1.1f ? cook.StirSide : 0));
            Assert.AreEqual(CraftQuality.Masterwork, cook.Quality);
            Assert.AreEqual(cook.Stirs, cook.GoodStirs);

            var cauldron = new AlchemistCauldronSession(1, 1, seed);
            Play(cauldron, () => (cauldron.Heat < cauldron.Target, 0f));
            Assert.AreEqual(CraftQuality.Masterwork, cauldron.Quality);
            Assert.AreEqual(1, cauldron.BonusUnits);

            var seam = new TailorSeamSession(1, Rarity.Common, seed);
            Play(seam, () => (false, Towards(seam.NeedleX, seam.SeamX)));
            Assert.AreEqual(CraftQuality.Masterwork, seam.Quality);

            var hide = new TannerCutSession(1, Rarity.Common, seed);
            Play(hide, () => (hide.Aligned, Towards(hide.BladeX, hide.GrainX)));
            Assert.AreEqual(CraftQuality.Masterwork, hide.Quality);

            var lens = new AppraiserLensSession(1, seed);
            Play(lens, () => (false, Towards(lens.LensPos, lens.FocusPoint)));
            Assert.AreEqual(CraftQuality.Masterwork, lens.Quality);
            Assert.AreEqual(AppraiserLensSession.Runes, lens.Found);

            var idle = new CookFlameSession(1, true, seed);
            Play(idle, () => (false, 0f));
            Assert.AreEqual(CraftQuality.Standard, idle.Quality);
            var burnt = new AlchemistCauldronSession(1, 1, seed);
            for (int i = 0; i < 600; i++) burnt.Tick(dt, true, false, 0f);
            Assert.AreEqual(1, burnt.Overboils, "it waits for the hand to let go");
        }

        // The same hand, a little late or a little off, does better the more it knows the trade.
        [Test]
        public void EveryMarginIsNarrowForANoviceAndOpensWithTheLevel()
        {
            float[] At(int level)
            {
                var ring = new BlacksmithRingSession(Rarity.Common, level);
                var swing = new SwingRhythm(level);
                return new[]
                {
                    ring.PerfectBand, ring.GreatBand, ring.GoodBand, new CookFlameSession(level, true).TargetHalfWidth, new CookFlameSession(level, false).TargetHalfWidth,
                    new AlchemistCauldronSession(level).PerfectBand, new TailorSeamSession(level, Rarity.Common).Tolerance, new TannerCutSession(level, Rarity.Common).Tolerance,
                    new AppraiserLensSession(level, 1).FocusBand, swing.PerfectHalf, swing.GoodHalf,
                };
            }
            int[] levels = { 1, 2, 5, 10, 25, 50, 100 };
            for (int i = 1; i < levels.Length; i++)
            {
                float[] less = At(levels[i - 1]), more = At(levels[i]);
                for (int m = 0; m < more.Length; m++) Assert.Greater(more[m], less[m], $"margin {m} at level {levels[i]}");
            }

            // A hand that trails the seam by a sixth of a second: poor work for a novice, a masterwork for a master.
            CraftQuality Late(int level)
            {
                var seam = new TailorSeamSession(level, Rarity.Common, 7);
                while (!seam.Completed) seam.Tick(1f / 60f, false, false, Math.Clamp((seam.SeamAt(seam.Elapsed - 0.16f) - seam.NeedleX) * 40f, -1f, 1f));
                return seam.Quality;
            }
            Assert.Less(Late(1), CraftQuality.Masterwork);
            Assert.AreEqual(CraftQuality.Masterwork, Late(100));
        }

        [Test]
        public void AWellTimedSwingShortensTheWorkAndABadOneCostsNothing()
        {
            var r = new SwingRhythm();
            Assert.AreEqual(0f, r.Tick(0.1f, 1f, true), "too early");
            Assert.AreEqual(0f, r.Tick(SwingRhythm.Gold - 0.1f, 1f, true), "one try per run");
            r.Restart();
            Assert.AreEqual(SwingRhythm.PerfectShare, r.Tick(SwingRhythm.Gold, 1f, true));
            r.Tick(0.4f, 1f, false);
            Assert.IsFalse(r.Tried, "a new run, a new try");
            Assert.AreEqual(SwingRhythm.GoodShare, r.Tick(SwingRhythm.Gold - r.Phase + 0.05f, 1f, true));
        }
    }
}
