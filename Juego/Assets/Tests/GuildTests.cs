using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class GuildTests
    {
        // levelInTier 1..TierSize; by default the reference level (mid-tier).
        static Adventurer Member(Rank rank, int damage = 0, int? levelInTier = null) =>
            new Adventurer("Miembro", rank) { Level = Adventurer.MinLevel(rank) + (levelInTier ?? Guild.ReferenceLevelInTier(rank)) - 1, MainHand = damage > 0 ? new Weapon { Damage = damage } : null };

        [Test]
        public void EveryClassArrivesWithItsBaseWeaponAndCoinsForTheFirstDay()
        {
            var rng = new Random(7);
            foreach (AdventurerClass c in Enum.GetValues(typeof(AdventurerClass)))
            {
                var a = new Adventurer("Nuevo") { Class = c };
                Guild.GiveStarterKit(a, rng);
                Assert.IsNotNull(a.MainHand, $"{c} has no weapon");
                Assert.AreEqual((ClassWeapons.Of(c)[0], Rarity.Common, Guild.StarterCopper), (a.MainHand.Family, a.MainHand.Rarity, a.Copper), c.ToString());
            }
        }

        static Adventurer[] Party(int members, int damage, Rank rank = Rank.F, int? levelInTier = null)
        {
            var party = new Adventurer[members];
            for (int i = 0; i < members; i++)
            {
                party[i] = Member(rank, damage, levelInTier);
                party[i].Name += " " + i;
            }
            return party;
        }

        static Adventurer[] ReadyToAscend(int members, int damage = 0, Rank rank = Rank.F) => Party(members, damage, rank, Adventurer.TierSize(rank));

        static Mission Ascension(Rank rank = Rank.F) => new Mission("Ascenso", rank, true, 400, Guild.AscensionDifficulty) { IsAscension = true };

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
            Assert.Throws<InvalidOperationException>(() => g.Resolve(Party(5, 0), new Mission("Slimes", Rank.F, false, 100), new Random(1)));
            Assert.DoesNotThrow(() => g.Resolve(Party(2, 0), new Mission("Slimes", Rank.F, false, 100), new Random(1)));
        }

        [Test]
        public void MinPartyRequiresTwoOnlyForAscensionsAndJobsAtOrAboveMandatoryRank()
        {
            var g = new Guild();
            Assert.AreEqual(Rank.C, Mission.GroupJobMandatoryRank);

            foreach (Rank r in Enum.GetValues(typeof(Rank)))
            {
                int expectedJobMin = r >= Mission.GroupJobMandatoryRank ? 2 : 1;
                Assert.AreEqual(expectedJobMin, g.Job(r, $"Encargo {r}").MinParty, $"job {r}");
                Assert.AreEqual(1, g.Dungeon(r, 1.0, $"Mazmorra {r}").MinParty, $"dungeon {r}");
                Assert.AreEqual(2, Ascension(r).MinParty, $"ascension {r}");
                Assert.AreEqual(1, g.Gathering(r, Guild.WoodId, $"Recolectar {r}").MinParty, $"gathering {r}");
                Assert.AreEqual(1, new Mission($"Bosque {r}", r, false, 0) { Personal = true, Gathers = Guild.WoodId }.MinParty, $"personal {r}");
            }
            Assert.AreEqual(1, g.ForestTrip(Guild.WoodId, "Bosque").MinParty);
        }

        [Test]
        public void RankCJobRejectsSoloAndResolvesWithPartySplittingPayEvenlyWithoutDeaths()
        {
            var g = new Guild();
            var jobC = g.Job(Rank.C, "Escolta C");
            var solo = Member(Rank.C, 12);

            Assert.Throws<InvalidOperationException>(() => g.ResolveAlone(solo, jobC, new Random(1)));
            Assert.Throws<InvalidOperationException>(() => g.Resolve(solo, jobC, new Random(1)));
            Assert.Throws<InvalidOperationException>(() => g.Resolve(new[] { solo }, jobC, new Random(1)));
            Assert.Throws<InvalidOperationException>(() => g.Resolve(Party(Mission.MaxParty + 1, 12, Rank.C), jobC, new Random(1)));

            // Party of 2 succeeds on a Rank C job and splits pay evenly.
            bool succeeded = false;
            for (int seed = 0; seed < 200 && !succeeded; seed++)
            {
                var trial = new Guild();
                var party = Party(2, 12, Rank.C);
                var o = trial.Resolve(party, jobC, new Random(seed));
                Assert.AreEqual(Guild.SuccessChance(party, jobC), o.Chance, 1e-9);
                Assert.IsEmpty(o.Dead, "jobs never kill");
                if (o.Result != MissionResult.Success) continue;
                succeeded = true;
                Assert.AreEqual(jobC.Reward / 2, party[0].Copper);
                Assert.AreEqual(jobC.Reward / 2, party[1].Copper);
                Assert.AreEqual(trial.GuildShare(jobC), trial.Copper);
            }
            Assert.IsTrue(succeeded);

            // Even failing above rank in a party on a job never kills anyone.
            bool failed = false;
            for (int seed = 0; seed < 200; seed++)
            {
                var trial = new Guild();
                var under = Party(2, 0, Rank.D);
                var o = trial.Resolve(under, jobC, new Random(seed));
                Assert.IsEmpty(o.Dead, "party jobs never kill even on defeat");
                if (o.Result != MissionResult.Success) failed = true;
            }
            Assert.IsTrue(failed);
        }

        [Test]
        public void PartyPersonalTripStaysUnpaidAndNeverInjures()
        {
            var g = new Guild { Copper = 250, Reputation = 5 };
            var trip = g.ForestTrip(Guild.WoodId, "Bosque");
            bool sawSuccess = false, sawFailure = false;

            for (int seed = 0; seed < 500 && !(sawSuccess && sawFailure); seed++)
            {
                var party = Party(2, 0);
                party[0].Blessed = party[1].Blessed = true;
                var o = g.Resolve(party, trip, new Random(seed));
                Assert.AreEqual(1 - Guild.ForestEncounterChance, o.Chance, 1e-9);
                Assert.AreEqual(0, o.Profit);
                Assert.AreEqual(0, o.Reputation);
                Assert.IsEmpty(o.Defeated);
                Assert.IsEmpty(o.Dead);
                Assert.AreEqual((0, 0), (party[0].Copper, party[1].Copper));
                Assert.IsFalse(party[0].Blessed || party[1].Blessed);
                if (o.Result == MissionResult.Success) sawSuccess = true;
                else if (o.Result == MissionResult.Failure) sawFailure = true;
            }
            Assert.IsTrue(sawSuccess && sawFailure);
            Assert.AreEqual((250, 5), (g.Copper, g.Reputation));
            Assert.AreEqual((1 - Guild.ForestEncounterChance, 0.0, 0.0), Guild.Risk(Party(2, 0), trip));
        }

        [Test]
        public void GatheringAndJobHaulsScaleWithPartySize()
        {
            var story = NarrativeData.Parse(
                "{\"Resources\":[{\"Id\":\"madera_roble\",\"Unit\":\"tronco\",\"Units\":\"troncos\",\"Price\":20},"
                + "{\"Id\":\"piel_lobo\",\"Unit\":\"piel\",\"Units\":\"pieles\",\"Price\":30}],"
                + "\"Places\":[{\"Kind\":\"job\",\"Name\":\"el bosque\",\"Drop\":\"madera_roble\"}],"
                + "\"Enemies\":[{\"One\":\"un lobo\",\"The\":\"el lobo\",\"Many\":\"lobos\",\"TheMany\":\"los lobos\",\"Drop\":\"piel_lobo\"}]}");
            var g = new Guild { Story = story };
            var gather = g.Gathering(Rank.F, Guild.WoodId, "Recolectar madera");
            var job = g.Job(Rank.C, "Escolta C");

            const int draws = 200;
            var rng1 = new Random(17);
            var rng2 = new Random(17);
            int gatherOne = 0, gatherTwo = 0;
            for (int i = 0; i < draws; i++)
            {
                int u1 = g.Gather(gather, 1, MissionResult.Success, rng1).Units;
                int u2 = g.Gather(gather, 2, MissionResult.Success, rng2).Units;
                Assert.That(u1, Is.InRange(Guild.GatherHaulMin, Guild.GatherHaulMax));
                Assert.That(u2, Is.InRange(Guild.GatherHaulMin * 2, Guild.GatherHaulMax * 2));
                gatherOne += u1;
                gatherTwo += u2;
            }
            Assert.Greater(gatherTwo, gatherOne * 1.7, $"two members ({gatherTwo}) should average about double one ({gatherOne})");

            var rngJob1 = new Random(23);
            var rngJob2 = new Random(23);
            int jobOne = 0, jobTwo = 0;
            for (int i = 0; i < draws; i++)
            {
                jobOne += g.Gather(job, 1, MissionResult.Success, rngJob1).Units;
                jobTwo += g.Gather(job, 2, MissionResult.Success, rngJob2).Units;
            }
            Assert.Greater(jobTwo, jobOne * 1.6, $"two members on a job ({jobTwo}) should average about double one ({jobOne})");
        }

        [Test]
        public void ExperienceRaisesLevelUpToTheTopOfTheRankButNeverTheRank()
        {
            var a = new Adventurer("Ana");
            Assert.AreEqual(1, a.Level);
            a.GainExperience(Adventurer.ExperienceToLevelUp(1) + Adventurer.ExperienceToLevelUp(2) + 3);
            Assert.AreEqual((Rank.F, 3, 3), (a.Rank, a.Level, a.Experience));
            Assert.Greater(Adventurer.ExperienceToLevelUp(2), Adventurer.ExperienceToLevelUp(1), "the curve grows");
            Assert.IsFalse(a.CanAscend);

            a.GainExperience(1000000);
            Assert.AreEqual((Rank.F, 15, 0), (a.Rank, a.Level, a.Experience)); // capped, nothing banked
            Assert.IsTrue(a.CanAscend);
            Assert.IsFalse(a.IsHero);

            Assert.AreEqual(16, new Adventurer("Veterano", Rank.E).Level);
            Assert.AreEqual((76, 90), (Adventurer.MinLevel(Rank.A), Adventurer.MaxLevel(Rank.A)));
            Assert.AreEqual((91, 100), (Adventurer.MinLevel(Rank.S), Adventurer.MaxLevel(Rank.S)));
            var top = new Adventurer("Leyenda", Rank.S) { Level = 99 };
            Assert.IsFalse(top.IsHero);
            top.GainExperience(1000000);
            Assert.AreEqual((Rank.S, 99), (top.Rank, top.Level), "nobody rises above the beta's level 20");
            top.Level = 100;
            Assert.IsTrue(top.IsHero, "level 100 is the Hero");
            Assert.IsFalse(top.CanAscend, "there is no rank above S");
        }

        [Test]
        public void ExperienceDependsOnTheMissionTierRelativeToTheAdventurer()
        {
            // Expectations changed on purpose: JobShare raised to 0.45 (was 0.25) and MissionExperienceF/E raised to 750/2000 (was 565/1500).
            var e = new Adventurer("Ana", Rank.E);
            Assert.AreEqual(168, Guild.ExperienceFor(e, new Mission("Encargo", Rank.F, false, 100)));   // below: 750 * 0.45 * 0.5 = 168.75 -> 168
            Assert.AreEqual(900, Guild.ExperienceFor(e, new Mission("Encargo", Rank.E, false, 100)));   // same: 2000 * 0.45 * 1.0 = 900
            Assert.AreEqual(2700, Guild.ExperienceFor(e, new Mission("Encargo", Rank.D, false, 100)));  // above: 4000 * 0.45 * 1.5 = 2700
            Assert.AreEqual(1350, Guild.ExperienceFor(new Adventurer("Bram"), new Mission("Encargo", Rank.E, false, 100))); // above: 2000 * 0.45 * 1.5 = 1350

            Assert.AreEqual(375, Guild.ExperienceFor(e, new Mission("Mazmorra", Rank.F, true, 400)));   // below: half of 750
            Assert.AreEqual(2000, Guild.ExperienceFor(e, new Mission("Mazmorra", Rank.E, true, 800)));  // same: full 2000
            Assert.AreEqual(6000, Guild.ExperienceFor(e, new Mission("Mazmorra", Rank.D, true, 1200))); // above: 1.5x of 4000
            Assert.AreEqual(3000, Guild.ExperienceFor(new Adventurer("Bram"), new Mission("Mazmorra", Rank.E, true, 800))); // above: 1.5x of 2000
        }

        [Test]
        public void LevelRaisesPowerWithinTheRankButNotPastTheNextOne()
        {
            double fresh = Guild.Power(Member(Rank.E, levelInTier: 1));
            double reference = Guild.Power(Member(Rank.E));
            double top = Guild.Power(Member(Rank.E, levelInTier: 15));
            double nextFresh = Guild.Power(Member(Rank.D, levelInTier: 1));
            // Power now comes from the class's stats at the level (MissionPower): the old fixed shares (0.64, 1.56, 3.20) are gone.
            Assert.AreEqual(8, Guild.ReferenceLevelInTier(Rank.E), "mid-tier");
            Assert.Greater(reference, fresh);
            Assert.Greater(top, 1.2 * fresh, "top of the rank clearly stronger than a fresh one");
            Assert.Less(top, nextFresh);
            Assert.Greater(nextFresh, PowerTuning.RankStep * fresh, "a rank is worth its step on top of what the levels give");
            for (int level = 1; level < 15; level++)
                Assert.Less(Guild.Power(Member(Rank.E, levelInTier: level)), Guild.Power(Member(Rank.E, levelInTier: level + 1)));
            Assert.Less(Guild.Power(Member(Rank.S, levelInTier: 1)), Guild.Power(Member(Rank.S, levelInTier: 10)));
        }

        [Test]
        public void AscensionScalesToThePartyAndWeaponsTiltIt()
        {
            Assert.Greater(Guild.AscensionDifficulty, Mission.MaxDifficulty, "harder than any normal dungeon of the tier");
            foreach (var rank in new[] { Rank.F, Rank.C })
                for (int n = 2; n <= Mission.MaxParty; n++)
                {
                    // The threat scales with the members who go: the same odds whatever the size (they were 0.56 and 0.87
                    // under the old formula; now they come from the power ratio).
                    double unarmed = Guild.SuccessChance(ReadyToAscend(n, 0, rank), Ascension(rank));
                    double armed = Guild.SuccessChance(ReadyToAscend(n, 12, rank), Ascension(rank));
                    Assert.AreEqual(Guild.SuccessChance(ReadyToAscend(2, 0, rank), Ascension(rank)), unarmed, 1e-9);
                    Assert.AreEqual(Guild.SuccessChance(ReadyToAscend(2, 12, rank), Ascension(rank)), armed, 1e-9);
                    Assert.That(unarmed, Is.InRange(0.15, 0.45), "unarmed, an ascension is unlikely");
                    Assert.Greater(armed, unarmed + 0.05, "weapons tilt it");
                }
            var pair = ReadyToAscend(2);
            pair[0].MainHand = new Weapon { Damage = 12 };
            double one = Guild.SuccessChance(pair, Ascension());
            Assert.Greater(one, Guild.SuccessChance(ReadyToAscend(2), Ascension()));
            Assert.Less(one, Guild.SuccessChance(ReadyToAscend(2, 12), Ascension()));
        }

        [Test]
        public void AscensionNeedsTwoReadyMembersOfItsRank()
        {
            var g = new Guild();
            var m = Ascension();
            Assert.IsTrue(g.CanAccept(ReadyToAscend(1)[0], m));
            Assert.IsFalse(g.CanAccept(Member(Rank.F, levelInTier: 14), m), "below the top level");
            Assert.IsFalse(g.CanAccept(ReadyToAscend(1, 0, Rank.E)[0], m), "another rank");
            Assert.IsFalse(g.CanAccept(new Adventurer("Espera") { Level = 15, AscensionCooldown = 1 }, m), "waiting after a failure");
            Assert.IsTrue(g.CanAccept(ReadyToAscend(1)[0], new Mission("Slimes", Rank.E, false, 100)), "normal missions stay ±1");

            Assert.Throws<InvalidOperationException>(() => g.Resolve(ReadyToAscend(1), m, new Random(1)));
            Assert.Throws<InvalidOperationException>(() => g.Resolve(ReadyToAscend(1)[0], m, new Random(1)));
            Assert.Throws<InvalidOperationException>(() => g.Resolve(ReadyToAscend(5), m, new Random(1)));
            var mixed = ReadyToAscend(2);
            mixed[1].Level = 14;
            Assert.Throws<InvalidOperationException>(() => g.Resolve(mixed, m, new Random(1)));
        }

        [Test]
        public void AscensionSuccessRaisesEveryoneAndFailureMakesThemWait()
        {
            bool succeeded = false, failed = false;
            for (int seed = 0; !(succeeded && failed); seed++)
            {
                var g = new Guild { Copper = 500 };
                var party = ReadyToAscend(3, 12);
                var (result, defeated) = g.Resolve(party, Ascension(), new Random(seed));
                Assert.IsEmpty(defeated, "it is their own tier: no defeat");
                if (result == MissionResult.Success)
                {
                    succeeded = true;
                    Assert.AreEqual(500 + 80, g.Copper); // the Crown pays the contract as for any dungeon: 400 × 1.2
                    foreach (var a in party)
                    {
                        Assert.AreEqual((Rank.E, 16, 0, 0), (a.Rank, a.Level, a.Experience, a.AscensionCooldown));
                        a.GainExperience(Adventurer.ExperienceToLevelUp(16));
                        Assert.AreEqual(17, a.Level, "levels again in the new rank");
                    }
                    continue;
                }
                failed = true;
                Assert.AreEqual(MissionResult.Failure, result);
                Assert.AreEqual(500, g.Copper);
                var first = party[0];
                Assert.AreEqual((Rank.F, 15, Guild.AscensionCooldownMissions), (first.Rank, first.Level, first.AscensionCooldown));
                Assert.IsFalse(first.CanAscend);
                Assert.IsNotNull(first.MainHand);
                // Any finished mission counts down, success or not.
                for (int i = 0; i < Guild.AscensionCooldownMissions; i++)
                {
                    Assert.IsFalse(first.CanAscend);
                    g.Resolve(first, new Mission("Slimes", Rank.F, false, 10), new Random(i));
                }
                Assert.IsTrue(first.CanAscend);
            }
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
                var m = new Mission("Mazmorra", party[0].Rank, true, 100); // experience no longer changes rank, but keep it in step anyway
                if (g.Resolve(party, m, rng).Result == MissionResult.Success)
                {
                    successes++;
                    total += 120; // contract 100 × 1.2; leftovers not bought by the guild go to the travelling merchant
                    foreach (var a in party)
                    {
                        int before = g.WeaponMerchantPaidToday;
                        g.DistributeLoot(a, m, rng);
                        total += g.WeaponMerchantPaidToday - before;
                    }
                }
                Assert.AreEqual(total, Total());
            }
            Assert.Greater(successes, 0);
            Assert.AreEqual(0, g.ResourceValue);

            g.ResourceValue = 200;
            total += g.SellResources();
            Assert.AreEqual(total, Total());
            Assert.IsTrue(g.TakeLoan());
            total += g.Loan;
            Assert.AreEqual(total, Total());

            var s = WeaponGenerator.Generate(WeaponFamily.Sword, 5, null, Rarity.Rare);
            g.Storage.Add(s);
            Assert.IsTrue(g.Appraise(s, rng));
            total -= g.AppraisalCostOf(s);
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
                    Assert.AreEqual(1, daring.Gear, "a defeat never takes what they wield");
                }
            }
            Assert.IsTrue(anyDefeat);
        }

        [Test]
        public void DungeonChanceByMembersWeaponsAndDifficulty()
        {
            var f = new Mission("Mazmorra", Rank.F, true, 400);
            // Same rank and difficulty 1 (power ratio; the old 1 − 0.8^power gave 0.20, 0.60 and 0.90 here): alone one usually
            // fails, four usually succeed, and weapons matter.
            Assert.Less(Guild.SuccessChance(Party(1, 12), f), 0.30);
            Assert.Less(Guild.SuccessChance(Party(1, 0), f), Guild.SuccessChance(Party(1, 12), f));
            Assert.Greater(Guild.SuccessChance(Party(4, 12), f), 0.65);
            Assert.Greater(Guild.SuccessChance(Party(4, 12), f), Guild.SuccessChance(Party(4, 0), f) + 0.10);
            var c = new Mission("Mazmorra", Rank.C, true, 400);
            Assert.AreEqual(Guild.SuccessChance(Party(4, 12, levelInTier: 1), f), Guild.SuccessChance(Party(4, 12, Rank.C, 1), c), 0.12); // the rank difference counts, not the rank (exact for the reference build: MissionPowerTests)

            // Own difficulty: fewer and weaker enemies at 0.8, more at 1.3.
            double easy = Guild.SuccessChance(Party(4, 0), new Mission("Mazmorra", Rank.F, true, 400, 0.8));
            double hard = Guild.SuccessChance(Party(4, 0), new Mission("Mazmorra", Rank.F, true, 400, 1.3));
            Assert.Greater(easy, Guild.SuccessChance(Party(4, 0), f) + 0.05);
            Assert.Less(hard, Guild.SuccessChance(Party(4, 0), f) - 0.05);

            // A higher-rank member is worth more than one of the rank: 3 F + 1 E beats 4 F.
            var mixed = Party(4, 0);
            mixed[3] = Member(Rank.E);
            Assert.Greater(Guild.SuccessChance(mixed, f), Guild.SuccessChance(Party(4, 0), f) + 0.10);

            // Two ranks above, even with 4 armed: nearly impossible.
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
                // Expectation changed on purpose: simulated Rank F dungeon gives 565, and level 8 now needs 866 (565 + 43 * 7),
                // so the party stays at level 8 with 565 exp (was level 9 with 231).
                foreach (var a in party) Assert.AreEqual((8, BossXp.MissionExperienceF), (a.Level, a.Experience));
                return;
            }
        }

        [Test]
        public void PartyFailurePaysNothingAndTheDefeatedKeepTheirWeapon()
        {
            int rookieDefeated = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                var g = new Guild { Copper = 500 };
                var veteran = new Adventurer("Veterano", Rank.E) { MainHand = new Weapon { Damage = 10 } };
                var rookie = new Adventurer("Novato") { MainHand = new Weapon { Damage = 10 } };
                var (result, defeated) = g.Resolve(new[] { veteran, rookie }, new Mission("Mazmorra", Rank.E, true, 400), new Random(seed));
                if (result == MissionResult.Success) continue;
                Assert.AreEqual(500, g.Copper);
                Assert.AreEqual(0, veteran.Copper + rookie.Copper);
                Assert.IsNotNull(veteran.MainHand); // the dungeon is their rank
                Assert.IsNotNull(rookie.MainHand);
                Assert.AreEqual(defeated.Count > 0 ? MissionResult.Defeat : MissionResult.Failure, result);
                if (defeated.Contains(rookie)) rookieDefeated++;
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
            Assert.AreEqual(12, g.Capacity); // start population is 10 now: 10 + 2 per table

            g.Copper = 10000;
            for (int i = 0; i < 10; i++) { g.Build(Building.Tavern); g.Build(Building.AppraisalCrystal); }
            Assert.AreEqual(0.4, g.Commission, 1e-9); // capped
            Assert.AreEqual(1.0, g.Precision, 1e-9);
        }

        [Test]
        public void DemolishRefundsHalfDecrementsCountAndRefusesProtectedOrMissing()
        {
            var g = new Guild { Copper = 500 };
            Assert.AreEqual(-1, g.Demolish(Building.Table));
            Assert.AreEqual(-1, g.Demolish(Building.ShopCounter));
            Assert.AreEqual(-1, g.Demolish(Building.DisplayCase));
            Assert.AreEqual(500, g.Copper);

            Assert.IsTrue(g.Build(Building.Table));
            Assert.AreEqual(1, g.BuiltCount(Building.Table));
            Assert.AreEqual(12, g.Capacity);

            int beforeCopper = g.Copper;
            int expectedRefund = g.CostOf(Building.Table) / Guild.RemoveRefundDivisor;
            Assert.AreEqual(expectedRefund, g.Demolish(Building.Table));
            Assert.AreEqual(0, g.BuiltCount(Building.Table));
            Assert.AreEqual(10, g.Capacity);
            Assert.AreEqual(beforeCopper + expectedRefund, g.Copper);
            Assert.AreEqual(-1, g.Demolish(Building.Table));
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
                double before = Guild.WieldedDamage(a);
                if (g.DistributeLoot(a, m, rng) == null) continue;
                found++;
                Assert.GreaterOrEqual(Guild.WieldedDamage(a), before);
                Assert.IsTrue(Adventurer.CanHold(a.MainHand, a.OffHand));
            }
            Assert.Greater(found, 20);
            int held = (a.MainHand != null ? 1 : 0) + (a.OffHand != null ? 1 : 0);
            Assert.AreEqual(found - held, g.Storage.Count + g.WeaponsToMerchantToday); // leftovers bought by the guild or the merchant
            Assert.Greater(a.Copper, 0);
        }

        [Test]
        public void LootComesFromTheClassFamiliesAndFillsTheHandsItCan()
        {
            foreach (AdventurerClass c in Enum.GetValues(typeof(AdventurerClass)))
            {
                var g = new Guild { Copper = 10000000 };
                var a = new Adventurer("Ana") { Class = c };
                var m = new Mission("Mazmorra", Rank.B, true, 10);
                var rng = new Random(7);
                bool offHandUsed = false;
                for (int i = 0; i < 300; i++)
                {
                    var found = g.DistributeLoot(a, m, rng);
                    if (found == null) continue;
                    Assert.IsTrue(ClassWeapons.CanWield(c, found.Family), $"{c} found a {found.Family}");
                    Assert.IsTrue(Adventurer.CanHold(a.MainHand, a.OffHand));
                    foreach (var w in new[] { a.MainHand, a.OffHand })
                        if (w != null) Assert.IsTrue(a.CanWield(w));
                    offHandUsed |= a.OffHand != null;
                }
                Assert.IsNotNull(a.MainHand, $"{c} never armed its main hand");
                Assert.IsTrue(g.Storage.TrueForAll(w => ClassWeapons.CanWield(c, w.Family)));
                // Dual wielding (or a shield, or a focus) needs a one-handed or off-hand family; bows, staves and fists take both hands.
                bool canPair = c != AdventurerClass.Brawler && c != AdventurerClass.Marksman;
                Assert.AreEqual(canPair, offHandUsed, $"{c} off hand");
            }
        }

        [Test]
        public void OffHandAddsLessThanTheMainHand()
        {
            var one = new Adventurer("Uno", Rank.E) { Level = Adventurer.MinLevel(Rank.E) + 7 };
            one.Equip(new Weapon { Type = WeaponType.Sword, Damage = 16 });
            var two = new Adventurer("Dos", Rank.E) { Level = one.Level };
            two.Equip(new Weapon { Type = WeaponType.Sword, Damage = 16 }, new Weapon { Type = WeaponType.Dagger, Damage = 16 });
            Assert.AreEqual(16 + Guild.OffHandShare * 16, Guild.WieldedDamage(two));
            Assert.Greater(Guild.Power(two), Guild.Power(one), "two weapons are better than one");
            var doubled = new Adventurer("Doble", Rank.E) { Level = one.Level };
            doubled.Equip(new Weapon { Type = WeaponType.Sword, Damage = 32 });
            Assert.Less(Guild.Power(two), Guild.Power(doubled), "but not double the damage");
        }

        [Test]
        public void AWeaponOutsideTheClassGivesWayAndGoesToStorage()
        {
            var g = new Guild { Copper = 1000000 };
            g.SetWeaponBuyMinRarity(Rarity.Common);
            g.SetWeaponBuyShare(Guild.MaxWeaponBuyShare);
            var oldSword = new Weapon { Type = WeaponType.Greatsword, Damage = 999, EstimatedValue = 100 }; // e.g. a sorcerer's sword from an old save
            var a = new Adventurer("Mira") { Class = AdventurerClass.Sorcerer };
            a.Equip(oldSword);
            var rng = new Random(2);
            while (g.DistributeLoot(a, new Mission("Encargo", Rank.F, false, 10), rng) == null) { }
            Assert.AreNotSame(oldSword, a.MainHand);
            Assert.IsTrue(a.CanWield(a.MainHand ?? a.OffHand));
            CollectionAssert.Contains(g.Storage, oldSword);
            Assert.AreEqual((int)Math.Round(oldSword.Value * g.WeaponBuyShare / 100.0), a.Copper, "bought at WeaponBuyShare as any leftover");
        }

        [Test]
        public void AppraisingCostsAndImprovesTheSalePrice()
        {
            var g = new Guild { Copper = 10000 };
            var unappraised = WeaponGenerator.Generate(WeaponFamily.Sword, 5, null, Rarity.Rare);
            var appraised = WeaponGenerator.Generate(WeaponFamily.Sword, 5, null, Rarity.Rare);
            g.Storage.Add(unappraised);
            g.Storage.Add(appraised);

            int cost = g.AppraisalCostOf(appraised);
            Assert.IsTrue(g.Appraise(appraised, new Random(1)));
            Assert.AreEqual(10000 - cost, g.Copper);
            Assert.IsFalse(g.Appraise(appraised, new Random(1))); // already appraised
            int market = g.MarketValue(appraised);
            Assert.AreEqual(market, appraised.AppraisedValue.Value, market * 0.25 + 1);

            Assert.Greater(g.Sell(appraised), g.Sell(unappraised));
            Assert.IsEmpty(g.Storage);
            Assert.AreEqual(0, g.Sell(appraised)); // no longer there
        }

        [Test]
        public void DecorationIsPaidFromTheTillWithoutGoingIntoTheRed()
        {
            var g = new Guild { Copper = 30 };
            Assert.IsTrue(g.Spend(25));
            Assert.AreEqual(5, g.Copper);
            Assert.IsFalse(g.Spend(10), "not enough money");
            Assert.IsFalse(g.Spend(-10), "a negative price would pay the guild");
            Assert.AreEqual(5, g.Copper);
            Assert.AreEqual(10, g.Capacity, "decoration has no rule effect"); // start population is 10 now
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

        [Test]
        public void NpcsArriveOneEveryFewGameHoursUpToThePlacesOfTablesAndRank()
        {
            var g = new Guild { Copper = 100000 };
            Assert.AreEqual(Guild.StartPopulation, g.Capacity);
            Assert.IsTrue(g.NpcArrivalDue, "an empty guild gets its first ones at once");
            for (int i = 0; i < Guild.StartPopulation; i++) g.Adventurers.Add(new Adventurer("A" + i));
            Assert.IsFalse(g.NpcArrivalDue, "no room: time alone brings no one (author, 2026-12-03)");

            g.Build(Building.Table);
            Assert.AreEqual(Guild.StartPopulation + Guild.PlacesPerTable, g.Capacity);
            g.Day = 1;
            g.LastNpcArrivalHours = 0;
            g.DayTime = (Guild.HoursPerSummon - 0.1) * Guild.HourSeconds;
            Assert.IsFalse(g.NpcArrivalDue, "room, but the last one came less than HoursPerSummon ago");
            g.DayTime = Guild.HoursPerSummon * Guild.HourSeconds;
            Assert.IsTrue(g.NpcArrivalDue);

            g.Rank = Rank.C;
            Assert.AreEqual(Guild.StartPopulation + Guild.PlacesPerTable + 3 * Guild.PlacesPerGuildRank, g.Capacity);
            for (int i = 0; i < 60; i++) g.Build(Building.Table);
            g.Rank = Rank.S;
            Assert.AreEqual(Guild.MaxPopulation, g.Capacity);
        }

        [Test]
        public void StreamerGuildTakesViewersUpToFiftyAndNpcsOnlyByHandUpToThePlaces()
        {
            var g = new Guild { StreamerMode = true, Copper = 100000 };
            Assert.AreEqual(Guild.StreamerMaxPopulation, g.Capacity);
            Assert.IsFalse(g.NpcArrivalDue, "no NPC arrives on its own");
            Assert.AreEqual(Guild.StartPopulation, g.NpcPlacesLeft);

            for (int i = 0; i < 8; i++) g.Adventurers.Add(new Adventurer("V" + i) { ViewerId = "v" + i });
            for (int i = 0; i < 7; i++) g.Adventurers.Add(new Adventurer("N" + i));
            Assert.AreEqual(7, g.NpcCount);
            Assert.AreEqual(Guild.StartPopulation - 7, g.NpcPlacesLeft, "viewers do not use up NPC places");

            g.Build(Building.Table);
            Assert.AreEqual(Guild.StartPopulation + Guild.PlacesPerTable - 7, g.NpcPlacesLeft);

            for (int i = 8; i < Guild.StreamerMaxPopulation - 7; i++) g.Adventurers.Add(new Adventurer("V" + i) { ViewerId = "v" + i });
            Assert.AreEqual(Guild.StreamerMaxPopulation, g.Adventurers.Count);
            Assert.AreEqual(0, g.NpcPlacesLeft, "a full guild takes no one more");
        }

        [Test]
        public void MarketValueFallsAsMoreOfTheSameRarityAreHeld()
        {
            var g = new Guild();
            var first = WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Legendary);
            g.Storage.Add(first);
            Assert.AreEqual((int)Math.Round(first.Value * (1 + Guild.ScarcityBonus)), g.MarketValue(first));

            for (int i = 2; i <= 10; i++)
                g.Storage.Add(WeaponGenerator.Generate(WeaponFamily.Sword, i, null, Rarity.Legendary));
            Assert.Less(g.MarketValue(first), (int)Math.Round(first.Value * 1.5));
        }

        [Test]
        public void CrownRefusesCheapWeaponsAndPaysSharesOfValueAtDayZero()
        {
            var g = new Guild { Copper = 10000 };
            var uncommon = WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Uncommon);
            g.Storage.Add(uncommon);
            Assert.IsFalse(Guild.CrownBuys(uncommon));
            Assert.AreEqual(0, g.Sell(uncommon));
            CollectionAssert.Contains(g.Storage, uncommon);
            Assert.IsTrue(Guild.CrownBuys(WeaponGenerator.Generate(WeaponFamily.Sword, 2, null, Rarity.Legendary)));

            var unappraised = WeaponGenerator.Generate(WeaponFamily.Sword, 5, null, Rarity.Rare);
            var appraised = WeaponGenerator.Generate(WeaponFamily.Sword, 6, null, Rarity.Rare);
            g.Storage.Add(unappraised);
            g.Storage.Add(appraised);
            Assert.IsTrue(g.Appraise(appraised, new Random(1)));

            Assert.AreEqual((int)Math.Round(unappraised.Value * Guild.CrownUnappraisedShare), g.Sell(unappraised));
            Assert.AreEqual((int)Math.Round(appraised.Value * Guild.CrownAppraisedShare), g.Sell(appraised));
        }

        [Test]
        public void PriceIndexGrowsWeeklyFromOne()
        {
            var g = new Guild();
            Assert.AreEqual(1.0, g.PriceIndexOn(0), 1e-12);
            Assert.AreEqual(1.0511, g.PriceIndexOn(70), 1e-4);
        }

        static Adventurer SorcererWithAsk(Guild g, int min, int max)
        {
            for (int i = 0; i < 200; i++)
            {
                var a = new Adventurer($"Adv{i}") { Class = AdventurerClass.Sorcerer };
                int ask = g.WeaponAsk(a);
                if (ask >= min && ask <= max) return a;
            }
            Assert.Fail($"No adventurer with WeaponAsk in [{min}, {max}]");
            return null;
        }

        static Weapon DropLeftover(Guild g, Adventurer a, Rarity rarity, Random rng)
        {
            var leftover = WeaponGenerator.Generate(WeaponFamily.Sword, (int)rarity + 1, null, rarity);
            a.Equip(leftover);
            while (g.DistributeLoot(a, new Mission("Encargo", Rank.F, false, 10), rng) == null) { }
            return leftover;
        }

        [Test]
        public void CommonLeftoverGoesToMerchantByDefault()
        {
            var g = new Guild { Copper = 1000000 };
            var a = SorcererWithAsk(g, Guild.WeaponAskMin, Guild.DefaultWeaponBuyShare);
            var common = DropLeftover(g, a, Rarity.Common, new Random(1));
            int expected = (int)Math.Round(common.Value * Guild.MerchantWeaponShare);
            CollectionAssert.DoesNotContain(g.Storage, common);
            Assert.AreEqual(expected, a.Copper);
            Assert.AreEqual(1000000, g.Copper);
            Assert.AreEqual((1, expected), (g.WeaponsToMerchantToday, g.WeaponMerchantPaidToday));
        }

        [Test]
        public void RareLeftoverDependsOnWeaponBuyShareVsAsk()
        {
            var g = new Guild { Copper = 1000000 };
            var a = SorcererWithAsk(g, Guild.MinWeaponBuyShare + 1, Guild.DefaultWeaponBuyShare);
            var rng = new Random(2);

            var bought = DropLeftover(g, a, Rarity.Rare, rng);
            int boughtPay = (int)Math.Round(bought.Value * Guild.DefaultWeaponBuyShare / 100.0);
            CollectionAssert.Contains(g.Storage, bought);
            Assert.AreEqual(boughtPay, a.Copper);
            Assert.AreEqual(1000000 - boughtPay, g.Copper);
            Assert.AreEqual(0, g.WeaponsToMerchantToday);

            g.SetWeaponBuyShare(g.WeaponAsk(a) - 1);
            var rejected = DropLeftover(g, a, Rarity.Rare, rng);
            int merchantPay = (int)Math.Round(rejected.Value * Guild.MerchantWeaponShare);
            CollectionAssert.DoesNotContain(g.Storage, rejected);
            Assert.AreEqual(boughtPay + merchantPay, a.Copper);
            Assert.AreEqual(1000000 - boughtPay, g.Copper);
            Assert.AreEqual((1, merchantPay), (g.WeaponsToMerchantToday, g.WeaponMerchantPaidToday));
        }

        [Test]
        public void LegendaryLeftoverIsNotBoughtUnlessBuyTopWeapons()
        {
            var g = new Guild { Copper = 1000000 };
            var a = SorcererWithAsk(g, Guild.WeaponAskMin, Guild.DefaultWeaponBuyShare);
            var rng = new Random(3);

            var refused = DropLeftover(g, a, Rarity.Legendary, rng);
            int merchantPay = (int)Math.Round(refused.Value * Guild.MerchantWeaponShare);
            CollectionAssert.DoesNotContain(g.Storage, refused);
            Assert.AreEqual(merchantPay, a.Copper);
            Assert.AreEqual(1, g.WeaponsToMerchantToday);

            g.BuyTopWeapons = true;
            var bought = DropLeftover(g, a, Rarity.Legendary, rng);
            int guildPay = (int)Math.Round(bought.Value * Guild.DefaultWeaponBuyShare / 100.0);
            CollectionAssert.Contains(g.Storage, bought);
            Assert.AreEqual(merchantPay + guildPay, a.Copper);
            Assert.AreEqual(1000000 - guildPay, g.Copper);
        }

        [Test]
        public void FullStorageSendsLeftoverToMerchant()
        {
            var g = new Guild { Copper = 1000000 };
            for (int i = 0; i < Guild.BaseWeaponCapacity; i++)
                g.Storage.Add(WeaponGenerator.Generate(WeaponFamily.Sword, i + 10, null, Rarity.Rare));

            var a = SorcererWithAsk(g, Guild.WeaponAskMin, Guild.DefaultWeaponBuyShare);
            var rare = DropLeftover(g, a, Rarity.Rare, new Random(4));
            int merchantPay = (int)Math.Round(rare.Value * Guild.MerchantWeaponShare);
            Assert.AreEqual(Guild.BaseWeaponCapacity, g.Storage.Count);
            CollectionAssert.DoesNotContain(g.Storage, rare);
            Assert.AreEqual(merchantPay, a.Copper);
            Assert.AreEqual(1000000, g.Copper);
            Assert.AreEqual((1, merchantPay), (g.WeaponsToMerchantToday, g.WeaponMerchantPaidToday));
        }

        [Test]
        public void ShopDepositTakesLeftoversBeforeGuildUntilFull()
        {
            var g = new Guild { Copper = 1000000 };
            var a = SorcererWithAsk(g, Guild.WeaponAskMin, Guild.DefaultWeaponBuyShare);
            var shop = new Home { Owner = a, Plot = 0, IsShop = true };
            g.Homes.Add(shop);
            var rng = new Random(5);

            for (int i = 0; i < Guild.ShopDepositWeapons; i++)
                DropLeftover(g, a, Rarity.Rare, rng);

            Assert.AreEqual(Guild.ShopDepositWeapons, shop.Weapons.Count);
            Assert.AreEqual(0, g.Storage.Count);
            Assert.AreEqual(0, a.Copper);
            Assert.AreEqual(1000000, g.Copper);
            Assert.AreEqual(0, g.WeaponsToMerchantToday);

            var overflow = DropLeftover(g, a, Rarity.Rare, rng);
            int guildPay = (int)Math.Round(overflow.Value * Guild.DefaultWeaponBuyShare / 100.0);
            Assert.AreEqual(Guild.ShopDepositWeapons, shop.Weapons.Count);
            CollectionAssert.DoesNotContain(shop.Weapons, overflow);
            CollectionAssert.Contains(g.Storage, overflow);
            Assert.AreEqual(guildPay, a.Copper);
            Assert.AreEqual(1000000 - guildPay, g.Copper);
        }

        [Test]
        public void HomeSparesTakeUnboughtLeftoversUntilFullThenMerchant()
        {
            var g = new Guild { Copper = 1000000 };
            var a = SorcererWithAsk(g, Guild.WeaponAskMin, Guild.DefaultWeaponBuyShare);
            var home = new Home { Owner = a, Plot = 0, Stage = HomeStage.Cottage };
            g.Homes.Add(home);
            var rng = new Random(6);

            for (int i = 0; i < Guild.HomeSpareWeapons; i++)
                DropLeftover(g, a, Rarity.Common, rng);

            Assert.AreEqual(Guild.HomeSpareWeapons, home.Weapons.Count);
            Assert.AreEqual(0, g.Storage.Count);
            Assert.AreEqual(0, a.Copper);
            Assert.AreEqual(0, g.WeaponsToMerchantToday);

            var overflow = DropLeftover(g, a, Rarity.Common, rng);
            int merchantPay = (int)Math.Round(overflow.Value * Guild.MerchantWeaponShare);
            Assert.AreEqual(Guild.HomeSpareWeapons, home.Weapons.Count);
            CollectionAssert.DoesNotContain(home.Weapons, overflow);
            Assert.AreEqual((1, merchantPay), (g.WeaponsToMerchantToday, g.WeaponMerchantPaidToday));
            Assert.AreEqual(merchantPay, a.Copper);
        }


        [Test]
        public void HomeWeaponsSurviveSaveRoundTrip()
        {
            var g = new Guild();
            var a = new Adventurer("Ana") { Class = AdventurerClass.Sorcerer };
            g.Adventurers.Add(a);
            var houseSpare = WeaponGenerator.Generate(WeaponFamily.Staff, 11, 22, Rarity.Uncommon);
            houseSpare.AppraisedValue = 77;
            var shopWeapon = WeaponGenerator.Generate(WeaponFamily.Sword, 33, 44, Rarity.Rare);
            var house = new Home { Owner = a, Plot = 0, Stage = HomeStage.Cottage };
            house.Weapons.Add(houseSpare);
            var shop = new Home { Owner = a, Plot = 1, IsShop = true };
            shop.Weapons.Add(shopWeapon);
            g.Homes.Add(house);
            g.Homes.Add(shop);

            var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            var rAdv = restored.Adventurers[0];
            var rHouse = restored.HomeOf(rAdv);
            var rShop = restored.ShopOf(rAdv);

            Assert.AreEqual(1, rHouse.Weapons.Count);
            Assert.AreEqual((houseSpare.Family, houseSpare.Rarity, houseSpare.BlueprintSeed, houseSpare.ValueSeed, houseSpare.AppraisedValue),
                (rHouse.Weapons[0].Family, rHouse.Weapons[0].Rarity, rHouse.Weapons[0].BlueprintSeed, rHouse.Weapons[0].ValueSeed, rHouse.Weapons[0].AppraisedValue));

            Assert.AreEqual(1, rShop.Weapons.Count);
            Assert.AreEqual((shopWeapon.Family, shopWeapon.Rarity, shopWeapon.BlueprintSeed, shopWeapon.ValueSeed, shopWeapon.AppraisedValue),
                (rShop.Weapons[0].Family, rShop.Weapons[0].Rarity, rShop.Weapons[0].BlueprintSeed, rShop.Weapons[0].ValueSeed, rShop.Weapons[0].AppraisedValue));
        }

        [Test]
        public void MissionHoursStaysWithinRangeForEveryKindAndDJobIsAtLeast24Hours()
        {
            var g = new Guild();
            var cases = new (Mission m, double min, double max)[]
            {
                (g.Gathering(Rank.F, Guild.WoodId, "Recolectar madera"), Guild.GatherMinHours, Guild.GatherMaxHours),
                (g.Job(Rank.F, "Encargo F"), Guild.LowJobMinHours, Guild.LowJobMaxHours),
                (g.Job(Rank.E, "Encargo E"), Guild.LowJobMinHours, Guild.LowJobMaxHours),
                (g.Job(Rank.D, "Encargo D"), Guild.MidJobMinHours, Guild.MidJobMaxHours),
                (g.Job(Rank.C, "Encargo C"), Guild.MidJobMinHours, Guild.MidJobMaxHours),
                (g.Job(Rank.B, "Encargo B"), Guild.HighJobMinHours, Guild.HighJobMaxHours),
                (g.Job(Rank.A, "Encargo A"), Guild.HighJobMinHours, Guild.HighJobMaxHours),
                (g.Job(Rank.S, "Encargo S"), Guild.HighJobMinHours, Guild.HighJobMaxHours),
                (g.Dungeon(Rank.F, 1, "Mazmorra día"), Guild.DungeonMinHours, Guild.DungeonMaxHours),
                (g.Dungeon(Rank.S, 1, "Mazmorra noche", night: true), Guild.DungeonMinHours, Guild.DungeonMaxHours),
                (Ascension(Rank.F), Guild.AscensionMinHours, Guild.AscensionMaxHours),
                (Ascension(Rank.A), Guild.AscensionMinHours, Guild.AscensionMaxHours),
            };
            var dJob = cases[3].m;
            var rng = new Random(12345);
            for (int i = 0; i < 500; i++)
            {
                foreach (var (m, min, max) in cases)
                {
                    double hours = Guild.MissionHours(m, rng);
                    Assert.GreaterOrEqual(hours, min, m.Name);
                    Assert.LessOrEqual(hours, max, m.Name);
                }
                Assert.GreaterOrEqual(Guild.MissionHours(dJob, rng), 24.0, "D job must never be shorter than 24 h");
            }
        }

        [Test]
        public void UnifiedExperienceCurveGrowsContinuouslyFromLevel1To99AndMatchesBossXp()
        {
            int prevPlayable = 0;
            for (int level = 1; level <= 99; level++)
            {
                int cost = BossXp.ToNextLevel(level);
                Assert.Greater(cost, 0, $"level {level}");
                Assert.AreEqual(cost, Adventurer.ExperienceToLevelUp(level), $"level {level}");
                var rank = (Rank)Math.Min((level - 1) / Adventurer.LevelsPerTier, (int)Rank.S);
                if (level > Adventurer.MinLevel(rank))
                    Assert.Greater(cost, BossXp.ToNextLevel(level - 1), $"curve must grow within rank {rank} at level {level}");
                // Tier-cap levels (15, 30, 45, 60, 75, 90) ascend instead of spending XP, so provisional D+ doubling
                // only requires strict growth across playable level-up levels (e.g. 29 -> 2995 < 3000 at 31; unused cap 30 is 3110).
                if (level < Adventurer.MaxLevel(rank))
                {
                    if (prevPlayable > 0)
                        Assert.Greater(cost, prevPlayable, $"playable curve must grow at level {level}");
                    prevPlayable = cost;
                }
            }

            // Expectations changed on purpose: F is 565 + 43*(n-1) (was 250 + 12*(n-1)), E is 1500 + 115*(n-16) (was 1500 + 25*(n-16)),
            // and D..S provisionally double both E's base and step.
            Assert.AreEqual(565, BossXp.ToNextLevel(1));    // was 250
            Assert.AreEqual(1124, BossXp.ToNextLevel(14));  // 565 + 43 * 13
            Assert.AreEqual(1167, BossXp.ToNextLevel(15));  // was 418 (565 + 43 * 14)
            Assert.AreEqual(1500, BossXp.ToNextLevel(16));
            Assert.AreEqual(2995, BossXp.ToNextLevel(29));  // 1500 + 115 * 13
            Assert.AreEqual(3110, BossXp.ToNextLevel(30));  // was 1850 (1500 + 115 * 14)
            Assert.AreEqual(3000, BossXp.ToNextLevel(31));
            Assert.AreEqual(6220, BossXp.ToNextLevel(45));  // was 3700 (3000 + 230 * 14)
            Assert.AreEqual(6000, BossXp.ToNextLevel(46));
            Assert.AreEqual(12000, BossXp.ToNextLevel(61));
            Assert.AreEqual(24000, BossXp.ToNextLevel(76));
            Assert.AreEqual(48000, BossXp.ToNextLevel(91));
            Assert.AreEqual(77440, BossXp.ToNextLevel(99)); // was 54400 (48000 + 115 * 32 * 8)

            Assert.AreEqual(BossXp.MissionExperienceF, BossXp.MissionExperience(Rank.F));
            Assert.AreEqual(BossXp.MissionExperienceE, BossXp.MissionExperience(Rank.E));
            Assert.AreEqual(4000, BossXp.MissionExperience(Rank.D));
            Assert.AreEqual(8000, BossXp.MissionExperience(Rank.C));
            Assert.AreEqual(16000, BossXp.MissionExperience(Rank.B));
            Assert.AreEqual(32000, BossXp.MissionExperience(Rank.A));
            Assert.AreEqual(64000, BossXp.MissionExperience(Rank.S));
        }

        [Test]
        public void SimulatedExperienceCentresOnDungeonsAndScalesJobsGatheringAndPersonalTrips()
        {
            var rookie = new Adventurer("Aldric", Rank.F);
            var rankE = new Adventurer("Mira", Rank.E);
            var dungeonF = new Mission("Mazmorra F", Rank.F, true, 400);
            var jobF = new Mission("Encargo F", Rank.F, false, 100);
            var jobE = new Mission("Encargo E", Rank.E, false, 200);
            var gatherF = new Mission("Recolectar madera", Rank.F, false, 50) { Gathers = Guild.WoodId };
            var gatherE = new Mission("Recolectar madera E", Rank.E, false, 100) { Gathers = Guild.WoodId };
            var personalGather = new Mission("Buscar madera", Rank.F, false, 0) { Gathers = Guild.WoodId, Personal = true };
            var personalPlain = new Mission("Salida personal", Rank.F, false, 0) { Personal = true };
            var personalDungeon = new Mission("Mazmorra personal", Rank.F, true, 0) { Personal = true };

            // One Rank F dungeon (750) from level 1 levels up with 185 XP carried over (750 - 565).
            int dungeonXp = Guild.ExperienceFor(rookie, dungeonF);
            Assert.AreEqual(750, dungeonXp);
            rookie.GainExperience(dungeonXp);
            Assert.AreEqual((2, 185), (rookie.Level, rookie.Experience));

            var g = new Guild();
            Assert.AreEqual(1, g.GainPlayerExperience(BossXp.MissionExperienceF));
            Assert.AreEqual((2, 185), (g.PlayerStats.Level, g.PlayerExperience));

            // A job gives JobShare (0.45): 337 for F (1 job = 337 still level 1, 2nd levels up to 2 with 109 XP), 900 for E.
            var worker = new Adventurer("Bram", Rank.F);
            int jobXpF = Guild.ExperienceFor(worker, jobF);
            Assert.AreEqual((int)(BossXp.MissionExperienceF * Guild.JobShare), jobXpF);
            Assert.AreEqual(337, jobXpF);
            Assert.AreEqual(900, Guild.ExperienceFor(rankE, jobE));
            worker.GainExperience(jobXpF);
            Assert.AreEqual((1, 337), (worker.Level, worker.Experience));
            worker.GainExperience(jobXpF);
            Assert.AreEqual((2, 109), (worker.Level, worker.Experience));

            // A gathering trip gives GatherTripShare (0.20), with relative-rank scaling on top.
            Assert.AreEqual((int)(BossXp.MissionExperienceF * Guild.GatherTripShare), Guild.ExperienceFor(new Adventurer("Ceci", Rank.F), gatherF));
            Assert.AreEqual(150, Guild.ExperienceFor(new Adventurer("Ceci", Rank.F), gatherF));
            Assert.AreEqual(400, Guild.ExperienceFor(rankE, gatherE));
            Assert.AreEqual(75, Guild.ExperienceFor(rankE, gatherF)); // 750 * 0.2 * 0.5 = 75
            Assert.AreEqual(600, Guild.ExperienceFor(new Adventurer("Ceci", Rank.F), gatherE)); // 2000 * 0.2 * 1.5 = 600

            // A personal trip always gives 0, even when it carries a Gathers resource or IsDungeon flag.
            Assert.AreEqual(0, Guild.ExperienceFor(new Adventurer("Dani", Rank.F), personalGather));
            Assert.AreEqual(0, Guild.ExperienceFor(new Adventurer("Dani", Rank.F), personalPlain));
            Assert.AreEqual(0, Guild.ExperienceFor(new Adventurer("Dani", Rank.F), personalDungeon));
        }

        [Test]
        public void GatheredAndCraftedExperienceGrowWithRarity()
        {
            int[] expectedGathered = { 1, 2, 4, 8, 15, 30 };
            int[] expectedCrafted = { 5, 10, 20, 40, 80, 150 };
            var rarities = (Rarity[])Enum.GetValues(typeof(Rarity));
            Assert.AreEqual(expectedGathered.Length, rarities.Length);
            Assert.AreEqual(expectedCrafted.Length, rarities.Length);

            for (int i = 0; i < rarities.Length; i++)
            {
                int gathered = BossXp.Gathered(rarities[i]);
                int crafted = BossXp.Crafted(rarities[i]);
                Assert.AreEqual(expectedGathered[i], gathered, $"Gathered({rarities[i]})");
                Assert.AreEqual(expectedCrafted[i], crafted, $"Crafted({rarities[i]})");
                Assert.Greater(crafted, gathered, $"Crafted should exceed Gathered for {rarities[i]}");
                if (i > 0)
                {
                    Assert.Greater(gathered, BossXp.Gathered(rarities[i - 1]), $"Gathered must grow at {rarities[i]}");
                    Assert.Greater(crafted, BossXp.Crafted(rarities[i - 1]), $"Crafted must grow at {rarities[i]}");
                }
            }
        }

        [Test]
        public void WonOutingGivesStandingCompanionsKillExperiencePlusContractBonus()
        {
            var g = new Guild { Copper = 1000 };
            var a = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior };
            var b = new Adventurer("Mira", Rank.F) { Class = AdventurerClass.Marksman };
            var m = new Mission("Mazmorra F", Rank.F, true, 400);
            var outing = new Outing(m, new[] { a, b }, 1);

            var defaultReturn = new OutingReturn(outing, true, false, null, 10.0);
            CollectionAssert.AreEqual(new[] { 0, 0 }, defaultReturn.CompanionExperience);

            // Kill XP input raised from 200 to 500 so Aldric still tests a real level-up now that level 1 needs 565 (was 250).
            var ret = new OutingReturn(outing, true, false, null, 10.0, companionExperience: new[] { 500, 120 });
            CollectionAssert.AreEqual(new[] { 500, 120 }, ret.CompanionExperience);

            g.SettleOuting(outing, won: true, fallen: Array.Empty<Adventurer>(), new Random(7), ret.CompanionExperience);

            // Expectation changed on purpose: Aldric gets 500 kills + 100 bonus = 600 -> level 2 with 35 left (565 to level 2; was 200 + 100 -> (2, 50)).
            Assert.AreEqual((2, 35), (a.Level, a.Experience));
            // Mira: 120 kills + 100 contract bonus = 220 -> stays level 1 with 220.
            Assert.AreEqual((1, 220), (b.Level, b.Experience));
        }

        [Test]
        public void FallenCompanionOnWonOutingKeepsPreFallExperienceAndMoneyShareWithHalfBonus()
        {
            var g = new Guild { Copper = 1000 };
            var standing = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior };
            var fallen = new Adventurer("Mira", Rank.F) { Class = AdventurerClass.Marksman };
            var m = new Mission("Mazmorra F", Rank.F, true, 400);

            // Kill XP input raised from 180 to 495 so standing still tests a real level-up now that level 1 needs 565 (was 250).
            var outcome = g.SettleOuting(new Outing(m, new[] { standing, fallen }, 1), won: true, fallen: new[] { fallen }, new Random(5), new[] { 495, 95 });

            // Standing: 495 + 100 bonus = 595 -> level 2 with 30 left (565 to level 2; was 180 + 100 = 280 -> (2, 30)).
            Assert.AreEqual((2, 30), (standing.Level, standing.Experience));
            // Fallen: 95 earned before falling plus half the contract bonus (50), full reward share (200) and no loot roll.
            Assert.AreEqual((1, 145), (fallen.Level, fallen.Experience));
            Assert.AreEqual(200, fallen.Copper);
            Assert.IsFalse(outcome.Found.ContainsKey(fallen));
        }

        [Test]
        public void LostOutingGivesKillExperienceAndNoContractBonus()
        {
            var g = new Guild { Copper = 500 };
            var a = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior };
            var b = new Adventurer("Mira", Rank.F) { Class = AdventurerClass.Marksman };
            var m = new Mission("Mazmorra F", Rank.F, true, 400);

            // Kill XP input raised from 260 to 575 so standing companion still tests a real level-up now that level 1 needs 565 (was 250).
            var outcome = g.SettleOuting(new Outing(m, new[] { a, b }, 1), won: false, fallen: new[] { a }, new Random(1), new[] { 60, 575 });

            Assert.AreEqual(MissionResult.Failure, outcome.Result);
            Assert.AreEqual((1, 60, 0), (a.Level, a.Experience, a.Copper));
            // Standing on loss: 575 kills, no bonus -> level 2 with 10 left (565 to level 2; was 260 -> (2, 10)), 0 copper.
            Assert.AreEqual((2, 10, 0), (b.Level, b.Experience, b.Copper));
        }

        [Test]
        public void SaveMigrationToUnifiedCurveKeepsFractionOfLevelAndLeavesBossExperienceAlone()
        {
            // Version 40 stored adventurer experience on 15 * 1.07^(level - 1):
            // Expectations changed on purpose for the rebalanced curve:
            // Level 1 old need = 15 (7/15 -> 7 * 565 / 15 = 263, was 116);
            // Level 22 old need = 62 (31/62 = 1/2 -> 31 * 2190 / 62 = 1095, was 825).
            const string v40 = "{\"Version\":40,\"PlayerLevel\":2,\"PlayerExperience\":123,\"Adventurers\":["
                + "{\"Name\":\"Aldric\",\"Rank\":0,\"Level\":1,\"Experience\":7},"
                + "{\"Name\":\"Mira\",\"Rank\":1,\"Level\":22,\"Experience\":31},"
                + "{\"Name\":\"Tope\",\"Rank\":0,\"Level\":15,\"Experience\":10}]}";

            var data = SaveFormat.Read(v40);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var g = SaveFormat.Restore(data);

            Assert.AreEqual((1, 263), (g.Adventurers[0].Level, g.Adventurers[0].Experience));   // was (1, 116)
            Assert.AreEqual((22, 1095), (g.Adventurers[1].Level, g.Adventurers[1].Experience)); // was (22, 825)
            Assert.AreEqual((15, 0), (g.Adventurers[2].Level, g.Adventurers[2].Experience));
            Assert.AreEqual(123, g.PlayerExperience, "Boss PlayerExperience was already in BossXp units and must not be rescaled");

            // Saving and reloading at the current version must not rescale again.
            var again = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual((1, 263), (again.Adventurers[0].Level, again.Adventurers[0].Experience));
            Assert.AreEqual((22, 1095), (again.Adventurers[1].Level, again.Adventurers[1].Experience));
            Assert.AreEqual(123, again.PlayerExperience);
        }

        // The build menu promises "+5 %" for each bar and "+15 %" for each crystal, and kept promising it past the cap.
        [Test]
        public void ABuildingSaysWhenOneMoreAddsNothing()
        {
            var g = new Guild { Copper = 1000000 };
            foreach (var b in new[] { Building.Tavern, Building.AppraisalCrystal })
                for (int i = 0; i < 6; i++)
                {
                    bool full = g.AtFullEffect(b);
                    double before = g.Commission + g.Precision;
                    Assert.IsTrue(g.Build(b));
                    Assert.AreEqual(full, g.Commission + g.Precision <= before + 1e-9, $"{b} {i + 1}");
                }
            Assert.IsFalse(g.AtFullEffect(Building.Table));
        }
    }
}
