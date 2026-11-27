using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class BossRelationTests
    {
        static string Name(Rank tier, bool dungeon, bool night) =>
            (night ? "Nocturna " : "") + (dungeon ? $"Mazmorra {tier}" : $"Encargo {tier}");

        static Adventurer Ready(string name, params string[] traits) =>
            new Adventurer(name)
            {
                Hunger = NeedsTuning.Full,
                Copper = Guild.GoAnywayCopper + 100,
                Traits = new List<string>(traits),
            };

        [Test]
        public void AddBossRelationClampsAndNoteApprovedAddsOneAndAngryThresholdHolds()
        {
            var a = new Adventurer("Aldric");
            Assert.AreEqual(0, a.BossRelation);
            Assert.IsFalse(Guild.IsAngryAtBoss(a));
            Assert.AreEqual(120, Guild.AngryRestSeconds, 1e-9);

            Assert.AreEqual(35, Guild.AddBossRelation(a, 35));
            Assert.AreEqual(35, a.BossRelation);

            Assert.AreEqual(Guild.MaxBossRelation, Guild.AddBossRelation(a, 500));
            Assert.AreEqual(Guild.MaxBossRelation, a.BossRelation);
            Assert.AreEqual(Guild.MaxBossRelation, Guild.NoteApproved(a), "approving clamps at +100");

            Assert.AreEqual(-Guild.MaxBossRelation, Guild.AddBossRelation(a, -500));
            Assert.AreEqual(-Guild.MaxBossRelation, a.BossRelation);
            Assert.IsTrue(Guild.IsAngryAtBoss(a));

            a.BossRelation = Guild.AngryRelation + 1;
            Assert.IsFalse(Guild.IsAngryAtBoss(a));
            a.BossRelation = Guild.AngryRelation;
            Assert.IsTrue(Guild.IsAngryAtBoss(a));

            a.BossRelation = 0;
            Assert.AreEqual(Guild.ApproveRelationGain, Guild.NoteApproved(a));
            Assert.AreEqual(1, a.BossRelation);
        }

        [Test]
        public void ResistCompanyIsHigherForBoldAndNeedyThanForCowardAndFalseForJobs()
        {
            var dungeon = new Mission("Cueva", Rank.F, true, 400);
            var job = new Mission("Encargo", Rank.F, false, 100);

            var plain = Ready("Llano");
            var reckless = Ready("Temerario", "reckless");
            var braggart = Ready("Fanfarron", "braggart");
            var proud = Ready("Orgulloso", "proud");
            var coward = Ready("Cobarde", "coward");
            var hungry = Ready("Hambriento");
            hungry.Hunger = Guild.GoAnywayHunger;
            var broke = Ready("Pobre");
            broke.Copper = Guild.GoAnywayCopper - 1;

            Assert.AreEqual(0.20, Guild.ResistCompanyChance(plain, dungeon), 1e-9);
            Assert.AreEqual(0.60, Guild.ResistCompanyChance(reckless, dungeon), 1e-9);
            Assert.AreEqual(0.60, Guild.ResistCompanyChance(braggart, dungeon), 1e-9);
            Assert.AreEqual(0.60, Guild.ResistCompanyChance(proud, dungeon), 1e-9);
            Assert.AreEqual(0.45, Guild.ResistCompanyChance(hungry, dungeon), 1e-9);
            Assert.AreEqual(0.45, Guild.ResistCompanyChance(broke, dungeon), 1e-9);
            Assert.AreEqual(0.00, Guild.ResistCompanyChance(coward, dungeon), 1e-9);
            Assert.AreEqual(0.00, Guild.ResistCompanyChance(reckless, job), 1e-9);

            // Clamps at ResistMax (0.90) when bold + needy + low relation.
            var maxed = Ready("Maximo", "reckless");
            maxed.Hunger = Guild.GoAnywayHunger;
            maxed.BossRelation = -100;
            Assert.AreEqual(Guild.ResistMax, Guild.ResistCompanyChance(maxed, dungeon), 1e-9);

            const int rolls = 2000;
            int CountResists(Adventurer a, Mission m)
            {
                var rng = new Random(1234);
                int hits = 0;
                for (int i = 0; i < rolls; i++)
                    if (Guild.RollResistsCompany(a, m, rng)) hits++;
                return hits;
            }

            int cowardHits = CountResists(coward, dungeon);
            int plainHits = CountResists(plain, dungeon);
            int recklessHits = CountResists(reckless, dungeon);
            int braggartHits = CountResists(braggart, dungeon);
            int proudHits = CountResists(proud, dungeon);
            int hungryHits = CountResists(hungry, dungeon);
            int brokeHits = CountResists(broke, dungeon);

            Assert.AreEqual(0, cowardHits);
            Assert.AreEqual(0, CountResists(reckless, job), "non-dungeon jobs never resist");
            Assert.Greater(plainHits, cowardHits);
            Assert.Greater(recklessHits, plainHits);
            Assert.Greater(braggartHits, plainHits);
            Assert.Greater(proudHits, plainHits);
            Assert.Greater(hungryHits, plainHits);
            Assert.Greater(brokeHits, plainHits);
            Assert.AreEqual(recklessHits, braggartHits);
            Assert.AreEqual(recklessHits, proudHits);

            // BossRelation lowers resist chance when positive and raises it when negative.
            var friendly = Ready("Amigo");
            friendly.BossRelation = 60;
            var hostile = Ready("Hostil");
            hostile.BossRelation = -60;
            Assert.Less(CountResists(friendly, dungeon), plainHits);
            Assert.Greater(CountResists(hostile, dungeon), plainHits);
        }

        [Test]
        public void ObeyDemandFallsWithLowRelationRisesWithHighRelationAndDropsForBold()
        {
            var low = Ready("Bajo");
            low.BossRelation = -80;
            var neutral = Ready("Neutro");
            var high = Ready("Alto");
            high.BossRelation = 80;
            var boldLow = Ready("OrgullosoBajo", "proud");
            boldLow.BossRelation = -100;

            Assert.AreEqual(0.35, Guild.ObeyDemandChance(low), 1e-9);
            Assert.AreEqual(0.75, Guild.ObeyDemandChance(neutral), 1e-9);
            Assert.AreEqual(Guild.ObeyMax, Guild.ObeyDemandChance(high), 1e-9);
            Assert.AreEqual(Guild.ObeyMin, Guild.ObeyDemandChance(boldLow), 1e-9);

            const int rolls = 2000;
            int CountObeys(Adventurer a)
            {
                var rng = new Random(5678);
                int hits = 0;
                for (int i = 0; i < rolls; i++)
                    if (Guild.RollObeysDemand(a, rng)) hits++;
                return hits;
            }

            int lowHits = CountObeys(low);
            int neutralHits = CountObeys(neutral);
            int highHits = CountObeys(high);
            int boldHits = CountObeys(Ready("Temerario", "reckless"));

            Assert.Less(lowHits, neutralHits);
            Assert.Greater(highHits, neutralHits);
            Assert.Less(boldHits, neutralHits);
        }

        [Test]
        public void ApplyDemandDropsEightOrSixteenPlusSixOnAngerAndClampsAtMinusHundred()
        {
            var plainObeyed = Ready("Ana");
            Assert.AreEqual(-8, Guild.ApplyDemand(plainObeyed, obeyed: true));
            Assert.AreEqual(-8, plainObeyed.BossRelation);

            var plainAngry = Ready("Bram");
            Assert.AreEqual(-14, Guild.ApplyDemand(plainAngry, obeyed: false));
            Assert.AreEqual(-14, plainAngry.BossRelation);

            foreach (string trait in new[] { "reckless", "braggart", "proud" })
            {
                var boldObeyed = Ready("BoldObey_" + trait, trait);
                Assert.AreEqual(-16, Guild.ApplyDemand(boldObeyed, obeyed: true), trait);
                Assert.AreEqual(-16, boldObeyed.BossRelation, trait);

                var boldAngry = Ready("BoldAngry_" + trait, trait);
                Assert.AreEqual(-22, Guild.ApplyDemand(boldAngry, obeyed: false), trait);
                Assert.AreEqual(-22, boldAngry.BossRelation, trait);
            }

            var bottom = Ready("Furia", "proud");
            bottom.BossRelation = -95;
            Assert.AreEqual(-100, Guild.ApplyDemand(bottom, obeyed: false));
            Assert.AreEqual(-100, bottom.BossRelation);
        }

        [Test]
        public void DailyRecoveryDriftsTowardZeroFromBothSidesWithoutOvershooting()
        {
            var g = new Guild { Day = 1 };
            var pos = new Adventurer("Positivo") { BossRelation = 5 };
            var posOne = new Adventurer("UnoPos") { BossRelation = 1 };
            var zero = new Adventurer("Cero") { BossRelation = 0 };
            var negOne = new Adventurer("UnoNeg") { BossRelation = -1 };
            var neg = new Adventurer("Negativo") { BossRelation = -5 };
            g.Adventurers.AddRange(new[] { pos, posOne, zero, negOne, neg });

            var rng = new Random(11);
            var dawn2 = g.Advance(Guild.DaySeconds, rng, Name);
            Assert.IsNotNull(dawn2);
            Assert.IsEmpty(dawn2.Left);
            Assert.AreEqual((3, 0, 0, 0, -3), (pos.BossRelation, posOne.BossRelation, zero.BossRelation, negOne.BossRelation, neg.BossRelation));

            g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreEqual((1, 0, 0, 0, -1), (pos.BossRelation, posOne.BossRelation, zero.BossRelation, negOne.BossRelation, neg.BossRelation));

            g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreEqual((0, 0, 0, 0, 0), (pos.BossRelation, posOne.BossRelation, zero.BossRelation, negOne.BossRelation, neg.BossRelation));
        }

        [Test]
        public void LowRelationAdventurerCanLeaveAtDawnFreeingAssetsAndReportingInDawnAndLog()
        {
            // Just above LeaveRelation never leaves on dawn.
            for (int seed = 0; seed < 50; seed++)
            {
                var g = new Guild { Day = 1 };
                var safe = new Adventurer("Casi") { BossRelation = Guild.LeaveRelation + 1 };
                g.Adventurers.Add(safe);
                var dawn = g.Advance(Guild.DaySeconds, new Random(seed), Name);
                Assert.IsEmpty(dawn.Left);
                CollectionAssert.Contains(g.Adventurers, safe);
                Assert.AreEqual(Guild.LeaveRelation + 1 + Guild.RelationDailyRecovery, safe.BossRelation);
            }

            // At or below LeaveRelation leaves roughly LeaveChancePerDay, frees home/shop/relations, reports in Dawn.Left and logs.
            int leftCount = 0;
            bool checkedCleanup = false;
            const int trials = 300;
            for (int seed = 0; seed < trials; seed++)
            {
                var g = new Guild { Day = 1, Copper = 1000, Log = new ActivityLog() };
                var leaver = new Adventurer("Harto") { Copper = 100000, BossRelation = Guild.LeaveRelation };
                var friend = new Adventurer("Amigo");
                g.Adventurers.AddRange(new[] { leaver, friend });
                g.SetAffinity(leaver, friend, Guild.CoupleAffinity);
                g.SetCouple(leaver, friend);
                Assert.IsTrue(g.BuyPlot(leaver, 0, 1));
                Assert.IsTrue(g.SetPlotUse(1, true));
                Assert.IsTrue(g.BuyShopPlot(leaver, 1, 2));

                var dawn = g.Advance(Guild.DaySeconds, new Random(seed), Name);
                if (dawn.Left.Count == 0)
                {
                    CollectionAssert.Contains(g.Adventurers, leaver);
                    Assert.AreEqual(Guild.LeaveRelation + Guild.RelationDailyRecovery, leaver.BossRelation);
                    continue;
                }

                leftCount++;
                CollectionAssert.AreEqual(new[] { leaver }, dawn.Left);
                Assert.IsFalse(g.Adventurers.Contains(leaver));
                Assert.AreEqual(0, g.Affinity(leaver, friend), "relationships are forgotten");
                Assert.IsNull(g.PartnerOf(friend), "couple is cleared");
                Assert.IsNull(g.HomeOf(leaver), "home plot is released");
                Assert.IsNull(g.ShopOf(leaver), "shop plot is released");
                Assert.IsFalse(g.PlotTaken(0));
                Assert.IsFalse(g.PlotTaken(1));

                var socialLog = g.Log.Entries(LogTab.Social, leaver.Name);
                Assert.AreEqual(1, socialLog.Count);
                StringAssert.Contains(leaver.Name, socialLog[0].Text);
                checkedCleanup = true;
            }

            Assert.IsTrue(checkedCleanup);
            double rate = (double)leftCount / trials;
            Assert.That(rate, Is.InRange(Guild.LeaveChancePerDay - 0.08, Guild.LeaveChancePerDay + 0.08),
                $"leave rate was {rate:P1}");
        }

        [Test]
        public void SaveRoundTripKeepsBossRelationAndVersion41LoadsZero()
        {
            Assert.AreEqual(57, SaveFormat.Version); // 57: permanent ShopCounter, showcase goods and principal jobs

            var g = new Guild();
            g.Adventurers.Add(new Adventurer("Ana") { BossRelation = -65 });
            g.Adventurers.Add(new Adventurer("Bram") { BossRelation = 0 });
            g.Adventurers.Add(new Adventurer("Ceci") { BossRelation = 42 });

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var data = SaveFormat.Read(json);
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var restored = SaveFormat.Restore(data);
            CollectionAssert.AreEqual(new[] { -65, 0, 42 }, restored.Adventurers.Select(a => a.BossRelation).ToArray());

            const string v41 = "{\"Version\":41,\"Adventurers\":[{\"Name\":\"Viejo\",\"Rank\":0,\"Level\":1}]}";
            var oldData = SaveFormat.Read(v41);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var old = SaveFormat.Restore(oldData);
            Assert.AreEqual(0, old.Adventurers[0].BossRelation);

            const string clamped = "{\"Version\":42,\"Adventurers\":[{\"Name\":\"Alto\",\"BossRelation\":500},{\"Name\":\"Bajo\",\"BossRelation\":-500}]}";
            var clampedGuild = SaveFormat.Restore(SaveFormat.Read(clamped));
            Assert.AreEqual((Guild.MaxBossRelation, -Guild.MaxBossRelation),
                (clampedGuild.Adventurers[0].BossRelation, clampedGuild.Adventurers[1].BossRelation));
        }
    }
}
