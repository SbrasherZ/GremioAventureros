using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class GuildTests
    {
        static Adventurer[] Party(int members, int damage, Rank rank = Rank.F)
        {
            var party = new Adventurer[members];
            for (int i = 0; i < members; i++)
                party[i] = new Adventurer("Miembro " + i, rank) { Weapon = damage > 0 ? new Sword { Damage = damage } : null };
            return party;
        }

        [Test]
        public void OnlyAcceptsOwnRankAndNeighbors()
        {
            var g = new Guild();
            var rookie = new Adventurer("Novato");
            Assert.IsTrue(g.CanAccept(rookie, new Mission("Slimes", Rank.F, false, 100)));
            Assert.IsTrue(g.CanAccept(rookie, new Mission("Lobos", Rank.E, false, 100)));
            Assert.IsFalse(g.CanAccept(rookie, new Mission("Ogros", Rank.D, false, 100)));
            Assert.IsFalse(g.CanAccept(rookie, new Mission("Mazmorra", Rank.D, true, 100)));
            Assert.IsTrue(g.CanAccept(new Adventurer("Veterano", Rank.E), new Mission("Mazmorra", Rank.F, true, 100)));
            Assert.Throws<InvalidOperationException>(() =>
                g.Resolve(rookie, new Mission("Dragón", Rank.A, false, 1000), new Random(1)));

            var party = Party(2, 0);
            party[1].Rank = Rank.C;
            Assert.Throws<InvalidOperationException>(() => g.Resolve(party, new Mission("Mazmorra", Rank.E, true, 100), new Random(1)));
            Assert.Throws<InvalidOperationException>(() => g.Resolve(Party(5, 0), new Mission("Mazmorra", Rank.F, true, 100), new Random(1)));
            Assert.Throws<InvalidOperationException>(() => g.Resolve(Party(2, 0), new Mission("Slimes", Rank.F, false, 100), new Random(1)));
        }

        [Test]
        public void RanksUpWithExperience()
        {
            var a = new Adventurer("Ana");
            a.GainExperience(100 + 200 + 10); // F->E costs 100, E->D costs 200
            Assert.AreEqual(Rank.D, a.Rank);
            Assert.AreEqual(10, a.Experience);
        }

        [Test]
        public void SuccessCollectsTheContractAndSplitsExactly()
        {
            for (int seed = 0; ; seed++)
            {
                var g = new Guild();
                var a = new Adventurer("Ana") { Gear = 5 }; // 0.95 success against rank F
                var m = new Mission("Slimes", Rank.F, false, 102);
                Assert.IsTrue(g.Authorize(a, m));
                if (g.Resolve(a, m, new Random(seed)) != MissionResult.Success) continue;
                Assert.AreEqual(20, g.Copper); // contract 102 × 1.2 = 122.4 → 122; 122 − 102
                Assert.AreEqual(102, a.Copper);
                Assert.AreEqual(0, g.ResourceValue); // missions no longer go to the stockpile
                return;
            }
        }

        [Test]
        public void FailureMovesNoMoney()
        {
            for (int seed = 0; ; seed++)
            {
                var g = new Guild { Copper = 500, Debt = 600 };
                var a = new Adventurer("Ana"); // 0.7 success; against rank F there is no defeat
                var m = new Mission("Slimes", Rank.F, false, 100);
                Assert.IsTrue(g.Authorize(a, m));
                if (g.Resolve(a, m, new Random(seed)) != MissionResult.Failure) continue;
                Assert.AreEqual(500, g.Copper);
                Assert.AreEqual(0, a.Copper);
                Assert.AreEqual(600, g.Debt);
                Assert.AreEqual(0, g.ResourceValue);
                return;
            }
        }

        [Test]
        public void SuccessWithDebtWithholdsWithoutLeavingTheAdventurerUnpaid()
        {
            for (int seed = 0; ; seed++)
            {
                var g = new Guild { Debt = 600 }; // till at 0
                var a = new Adventurer("Ana") { Gear = 5 };
                var m = new Mission("Slimes", Rank.F, false, 100);
                Assert.IsTrue(g.Authorize(a, m));
                if (g.Resolve(a, m, new Random(seed)) != MissionResult.Success) continue;
                // Contract 120: 25 % would be 30, but it is capped at half the guild's share (20 / 2 = 10).
                Assert.AreEqual(100, a.Copper);
                Assert.AreEqual(10, g.Copper);
                Assert.AreEqual(590, g.Debt);
                return;
            }
        }

        [Test]
        public void AuthorizeWithEmptyTillOnlyValidatesRank()
        {
            var g = new Guild();
            var a = new Adventurer("Ana");
            var m = new Mission("Slimes", Rank.F, false, 100);
            var dragon = new Mission("Dragón", Rank.A, false, 100);
            g.Board.Add(m);
            g.Board.Add(dragon);
            Assert.IsTrue(g.Authorize(a, m));
            Assert.AreEqual(0, g.Copper);
            Assert.AreEqual(0, a.Copper);
            Assert.IsFalse(g.Authorize(a, dragon));
            CollectionAssert.AreEqual(new[] { dragon }, g.Board);
        }

        [Test]
        public void SaleToTheCrownAndSingleLoan()
        {
            var g = new Guild { ResourceValue = 200 };
            Assert.AreEqual(200, g.SellResources());
            Assert.AreEqual(200, g.Copper);
            Assert.AreEqual(0, g.ResourceValue);
            Assert.AreEqual(0, g.SellResources());

            Assert.IsTrue(g.TakeLoan());
            Assert.AreEqual(700, g.Copper);
            Assert.AreEqual(600, g.Debt);
            Assert.IsFalse(g.TakeLoan());
            Assert.AreEqual(700, g.Copper);
            Assert.AreEqual(600, g.Debt);

            g.ResourceValue = 1000; // withholds 250
            Assert.AreEqual(750, g.SellResources());
            Assert.AreEqual(1450, g.Copper);
            Assert.AreEqual(350, g.Debt);

            g.ResourceValue = 2000; // 25 % would be 500, but only 350 of debt remain
            Assert.AreEqual(1650, g.SellResources());
            Assert.AreEqual(3100, g.Copper);
            Assert.AreEqual(0, g.Debt);
            Assert.IsTrue(g.TakeLoan()); // paid off, another one can be taken
        }

        [Test]
        public void MoneyOnlyEntersThroughCrownAndMerchantAndLeavesThroughAppraisal()
        {
            var g = new Guild();
            var party = Party(3, 0);
            var rng = new Random(5);
            int Total() { int t = g.Copper; foreach (var a in party) t += a.Copper; return t; }
            int total = 0, successes = 0;
            for (int i = 0; i < 50; i++)
            {
                var m = new Mission("Mazmorra", party[0].Rank, true, 100); // they rank up together; so they never fall outside ±1
                if (g.Resolve(party, m, rng).result == MissionResult.Success)
                {
                    successes++;
                    total += 120; // contract 100 × 1.2; the split and the loot only move copper between guild and adventurers
                    foreach (var a in party) g.DistributeLoot(a, m, rng);
                }
                Assert.AreEqual(total, Total());
            }
            Assert.Greater(successes, 0);
            Assert.AreEqual(0, g.ResourceValue);

            g.ResourceValue = 200;
            total += g.SellResources();
            Assert.AreEqual(total, Total());
            Assert.IsTrue(g.TakeLoan());
            total += Guild.Loan;
            Assert.AreEqual(total, Total());

            var s = SwordGenerator.Generate(5, null, Rarity.Rare);
            g.Storage.Add(s);
            Assert.IsTrue(g.Appraise(s, rng));
            total -= Guild.AppraisalCost;
            Assert.AreEqual(total, Total());
            total += g.Sell(s);
            Assert.AreEqual(total, Total());
        }

        [Test]
        public void DefeatOnlyOnHigherMissionAndRemovesGear()
        {
            var g = new Guild { Copper = 1000000 };
            bool anyDefeat = false;
            for (int seed = 0; seed < 200; seed++)
            {
                var peer = new Adventurer("Igual") { Gear = 1 };
                var slimes = new Mission("Mazmorra", Rank.F, true, 10);
                Assert.IsTrue(g.Authorize(peer, slimes));
                Assert.AreNotEqual(MissionResult.Defeat, g.Resolve(peer, slimes, new Random(seed)));

                var daring = new Adventurer("Osado") { Gear = 1 };
                var higher = new Mission("Mazmorra", Rank.E, true, 10);
                Assert.IsTrue(g.Authorize(daring, higher));
                if (g.Resolve(daring, higher, new Random(seed)) == MissionResult.Defeat)
                {
                    anyDefeat = true;
                    Assert.AreEqual(0, daring.Gear);
                }
            }
            Assert.IsTrue(anyDefeat);
        }

        [Test]
        public void DungeonChanceByMembersWeaponsAndDifficulty()
        {
            var f = new Mission("Mazmorra", Rank.F, true, 400);
            // Same rank and difficulty 1: p = 1 − 0.8^power; unarmed is worth 1, with a 12 sword 1 + 12/8 = 2.5.
            Assert.AreEqual(0.20, Guild.SuccessChance(Party(1, 0), f), 0.03);  // 1 − 0.8
            Assert.AreEqual(0.60, Guild.SuccessChance(Party(4, 0), f), 0.03);  // 1 − 0.8^4 ≈ 0.59
            Assert.AreEqual(0.90, Guild.SuccessChance(Party(4, 12), f), 0.03); // 1 − 0.8^10 ≈ 0.89
            var c = new Mission("Mazmorra", Rank.C, true, 400);
            Assert.AreEqual(0.60, Guild.SuccessChance(Party(4, 0, Rank.C), c), 0.03); // the rank difference counts, not the rank

            // Own difficulty: 4 unarmed at 0.8 → 1 − 0.8^5 ≈ 0.67; at 1.3 → 1 − 0.8^3.08 ≈ 0.50.
            double easy = Guild.SuccessChance(Party(4, 0), new Mission("Mazmorra", Rank.F, true, 400, 0.8));
            double hard = Guild.SuccessChance(Party(4, 0), new Mission("Mazmorra", Rank.F, true, 400, 1.3));
            Assert.AreEqual(0.67, easy, 0.01);
            Assert.AreEqual(0.50, hard, 0.01);

            // A higher-rank member is worth five: 3 F + 1 E → 1 − 0.8^8 ≈ 0.83, more than 4 F.
            var mixed = Party(4, 0);
            mixed[3].Rank = Rank.E;
            Assert.AreEqual(0.83, Guild.SuccessChance(mixed, f), 0.01);
            Assert.Greater(Guild.SuccessChance(mixed, f), Guild.SuccessChance(Party(4, 0), f));

            // Two ranks above, even with 4 armed: 10 / 5² = 0.4 → 1 − 0.8^0.4 ≈ 0.085.
            Assert.Less(Guild.SuccessChance(Party(4, 12), new Mission("Mazmorra", Rank.D, true, 400)), 0.10);
            Assert.AreEqual(0.05, Guild.SuccessChance(Party(1, 0), new Mission("Mazmorra", Rank.S, true, 400)), 1e-9);
            Assert.AreEqual(0.95, Guild.SuccessChance(Party(4, 500), f), 1e-9);

            // Monotonic: more members or more damage never lower the chance.
            int[] damages = { 0, 5, 12, 30, 100 };
            foreach (var m in new[] { f, new Mission("Mazmorra", Rank.E, true, 400, 1.3) })
                for (int n = 1; n <= Mission.MaxParty; n++)
                    for (int i = 0; i < damages.Length; i++)
                    {
                        double p = Guild.SuccessChance(Party(n, damages[i]), m);
                        if (n > 1) Assert.GreaterOrEqual(p, Guild.SuccessChance(Party(n - 1, damages[i]), m));
                        if (i > 0) Assert.GreaterOrEqual(p, Guild.SuccessChance(Party(n, damages[i - 1]), m));
                    }
        }

        [Test]
        public void PartyDungeonSplitsTheRewardExactly()
        {
            for (int seed = 0; ; seed++)
            {
                var g = new Guild { Debt = 600 }; // till at 0
                var party = Party(3, 0);
                var (result, defeated) = g.Resolve(party, new Mission("Mazmorra", Rank.F, true, 100), new Random(seed));
                if (result != MissionResult.Success) continue;
                // Contract 120; the Crown withholds 10 (half of the guild's 20); the 100 are split 34 + 33 + 33.
                Assert.AreEqual(34, party[0].Copper);
                Assert.AreEqual(33, party[1].Copper);
                Assert.AreEqual(33, party[2].Copper);
                Assert.AreEqual(10, g.Copper);
                Assert.AreEqual(590, g.Debt);
                Assert.IsEmpty(defeated);
                foreach (var a in party) Assert.AreEqual(50, a.Experience);
                return;
            }
        }

        [Test]
        public void PartyFailurePaysNothingAndEachCanLoseTheirWeapon()
        {
            int rookieDefeated = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                var g = new Guild { Copper = 500 };
                var veteran = new Adventurer("Veterano", Rank.E) { Weapon = new Sword { Damage = 10 } };
                var rookie = new Adventurer("Novato") { Weapon = new Sword { Damage = 10 } };
                var (result, defeated) = g.Resolve(new[] { veteran, rookie }, new Mission("Mazmorra", Rank.E, true, 400), new Random(seed));
                if (result == MissionResult.Success) continue;
                Assert.AreEqual(500, g.Copper);
                Assert.AreEqual(0, veteran.Copper + rookie.Copper);
                Assert.IsNotNull(veteran.Weapon); // the dungeon is their rank
                Assert.AreEqual(defeated.Contains(rookie), rookie.Weapon == null);
                Assert.AreEqual(defeated.Count > 0 ? MissionResult.Defeat : MissionResult.Failure, result);
                if (rookie.Weapon == null) rookieDefeated++;
            }
            Assert.Greater(rookieDefeated, 0);
        }

        [Test]
        public void BuildingSpendsCopperAndImprovesTheGuild()
        {
            var g = new Guild { Copper = 60 };
            Assert.IsFalse(g.Build(Building.Tavern));
            Assert.AreEqual(60, g.Copper);

            Assert.IsTrue(g.Build(Building.Table));
            Assert.AreEqual(10, g.Copper);
            Assert.AreEqual(10, g.Capacity); // 8 + 2 per table

            g.Copper = 10000;
            for (int i = 0; i < 10; i++) { g.Build(Building.Tavern); g.Build(Building.AppraisalCrystal); }
            Assert.AreEqual(0.4, g.Commission, 1e-9); // capped
            Assert.AreEqual(1.0, g.Precision, 1e-9);
        }

        [Test]
        public void LootIsEquippedAndTheLeftoverGoesToStorage()
        {
            var g = new Guild { Copper = 1000000 };
            var a = new Adventurer("Ana");
            var m = new Mission("Mazmorra", Rank.B, true, 10);
            var rng = new Random(3);
            int found = 0;
            for (int i = 0; i < 100; i++)
            {
                int damageBefore = a.Weapon?.Damage ?? 0;
                if (g.DistributeLoot(a, m, rng) == null) continue;
                found++;
                Assert.GreaterOrEqual(a.Weapon.Damage, damageBefore);
            }
            Assert.Greater(found, 20);
            Assert.AreEqual(found - 1, g.Storage.Count); // all but the one they wear
            Assert.Greater(a.Copper, 0);
        }

        [Test]
        public void AppraisingCostsAndImprovesTheSalePrice()
        {
            var g = new Guild { Copper = 100 };
            var unappraised = SwordGenerator.Generate(5, null, Rarity.Rare);
            var appraised = SwordGenerator.Generate(5, null, Rarity.Rare);
            g.Storage.Add(unappraised);
            g.Storage.Add(appraised);

            Assert.IsTrue(g.Appraise(appraised, new Random(1)));
            Assert.AreEqual(100 - Guild.AppraisalCost, g.Copper);
            Assert.IsFalse(g.Appraise(appraised, new Random(1))); // already appraised
            Assert.AreEqual(appraised.EstimatedValue, appraised.AppraisedValue.Value, appraised.EstimatedValue * 0.25 + 1);

            Assert.Greater(g.Sell(appraised), g.Sell(unappraised));
            Assert.IsEmpty(g.Storage);
            Assert.AreEqual(0, g.Sell(appraised)); // no longer there
        }

        [Test]
        public void PerfectReceptionistGetsDifficultyRightAndBadOneNever()
        {
            var g = new Guild();
            var low = new Mission("Mazmorra", Rank.C, true, 10, Mission.MinDifficulty);
            var average = new Mission("Mazmorra", Rank.C, true, 10, 1.0);
            var high = new Mission("Mazmorra", Rank.C, true, 10, Mission.MaxDifficulty);
            var rng = new Random(7);
            for (int i = 0; i < 50; i++)
            {
                Assert.AreEqual(0, g.EstimateDifficulty(low, 1.0, rng));
                Assert.AreEqual(1, g.EstimateDifficulty(average, 1.0, rng));
                Assert.AreEqual(2, g.EstimateDifficulty(high, 1.0, rng));
                Assert.AreNotEqual(1, g.EstimateDifficulty(average, 0.0, rng));
                Assert.AreNotEqual(2, g.EstimateDifficulty(high, 0.0, rng));
            }
        }
    }
}
