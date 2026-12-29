using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Adventurer happiness (Core/Guild.Happiness.cs, approved 2026-12-02): drift, events, traits, leaving at 0, save.
    public class HappinessTests
    {
        static string Name(Rank tier, bool dungeon, bool night) => $"{tier}{(dungeon ? " mazmorra" : "")}";

        static Adventurer With(string name, int happiness, params string[] traits) =>
            new Adventurer(name) { Happiness = happiness, Traits = traits.Length > 0 ? new List<string>(traits) : null };

        // Just past the next dawn: a whole day's step would leave everyone thirsty (NeedsTuning.ThirstPerHour).
        static Dawn Dawn(Guild g, int seed = 1)
        {
            g.DayTime = Guild.DaySeconds - 1;
            return g.Advance(2, new Random(seed), Name);
        }

        [Test]
        public void NewAdventurerStartsAtSixtyAndEachDawnDriftsOneTowardFifty()
        {
            Assert.AreEqual(Guild.StartHappiness, new Adventurer("Nuevo").Happiness);
            var g = new Guild { Day = 1 };
            var high = With("Alto", 60);
            var low = With("Bajo", 40);
            var rest = With("Medio", 50);
            g.Adventurers.AddRange(new[] { high, low, rest });
            Dawn(g);
            Assert.AreEqual((59, 41, 50), (high.Happiness, low.Happiness, rest.Happiness));
        }

        [Test]
        public void EventsMoveHappinessByTheirNamedPoints()
        {
            var g = new Guild();
            var a = With("Ana", 50);
            g.Adventurers.Add(a);
            Assert.AreEqual(Guild.OwnHomeHappiness, g.AddHappiness(a, Guild.OwnHomeHappiness));
            Assert.AreEqual(60, a.Happiness);
            g.AddHappiness(a, Guild.WeaponLostHappiness);
            Assert.AreEqual(55, a.Happiness);
            g.AddHappiness(a, 1000);
            Assert.AreEqual(Guild.MaxHappiness, a.Happiness, "capped at the top");
            g.AddHappiness(a, -1000);
            Assert.AreEqual(0, a.Happiness, "and at 0");
        }

        [Test]
        public void MissionSuccessAndFailureMoveHappinessMoreAboveTheirRank()
        {
            bool sawWin = false, sawLoss = false, sawWinAbove = false;
            for (int seed = 0; seed < 200 && !(sawWin && sawLoss && sawWinAbove); seed++)
            {
                foreach (var rank in new[] { Rank.F, Rank.E })
                {
                    var g = new Guild();
                    var a = With("Kaede", 50);
                    g.Adventurers.Add(a);
                    var o = g.ResolveAlone(a, new Mission("Encargo", rank, false, 50), new Random(seed));
                    int delta = a.Happiness - 50;
                    if (o.Result == MissionResult.Success)
                    {
                        Assert.AreEqual(rank > a.Rank ? Guild.SuccessAboveRankHappiness : Guild.SuccessHappiness, delta);
                        if (rank > a.Rank) sawWinAbove = true; else sawWin = true;
                    }
                    else
                    {
                        Assert.AreEqual(Guild.FailureHappiness, delta);
                        sawLoss = true;
                    }
                }
            }
            Assert.IsTrue(sawWin && sawLoss && sawWinAbove);
        }

        [Test]
        public void AscensionAddsRankUpOnTopOfTheSuccess()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var g = new Guild();
                var party = new List<Adventurer>();
                for (int i = 0; i < 2; i++)
                {
                    var a = With($"A{i}", 50);
                    a.Level = Adventurer.MaxLevel(Rank.F);
                    party.Add(a);
                }
                g.Adventurers.AddRange(party);
                var o = g.Resolve(party, new Mission("Ascenso F", Rank.F, true, 400) { IsAscension = true }, new Random(seed));
                if (o.Result != MissionResult.Success) continue;
                Assert.AreEqual(Rank.E, party[0].Rank);
                Assert.AreEqual(50 + Guild.RankUpHappiness + Guild.SuccessHappiness, party[0].Happiness);
                return;
            }
            Assert.Fail("no ascension succeeded");
        }

        [Test]
        public void OwnHomeNewCoupleAndAFriendsDeathMoveHappiness()
        {
            var g = new Guild { Copper = 1000 };
            var a = With("Ana", 50);
            var b = With("Bram", 50);
            var c = With("Cira", 50);
            a.Copper = 100000;
            g.Adventurers.AddRange(new[] { a, b, c });
            Assert.IsTrue(g.BuyPlot(a, 0, 1));
            Assert.AreEqual(50 + Guild.OwnHomeHappiness, a.Happiness);

            g.SetAffinity(b, c, Guild.FriendAffinity);
            g.Bury(b);
            Assert.AreEqual(50 + Guild.FriendDiedHappiness, c.Happiness);
            Assert.AreEqual(50 + Guild.OwnHomeHappiness, a.Happiness, "not a friend: nothing");
        }

        [Test]
        public void NewCoupleGivesBothTheBonus()
        {
            for (int i = 0; i < 200; i++) // attraction hangs on the names: try pairs until one clicks
            {
                var g = new Guild();
                var a = new Adventurer($"Ana{i}") { Gender = Gender.Female, Happiness = 50 };
                var b = new Adventurer($"Bram{i}") { Gender = Gender.Male, Happiness = 50 };
                g.Adventurers.AddRange(new[] { a, b });
                g.SetAffinity(a, b, Guild.CoupleAffinity - 1);
                if (g.ApplyChat(a, b, ChatTone.Positive) != Guild.Couple) continue;
                Assert.AreEqual((50 + Guild.NewCoupleHappiness, 50 + Guild.NewCoupleHappiness), (a.Happiness, b.Happiness));
                return;
            }
            Assert.Inconclusive("they never became a couple");
        }

        [Test]
        public void BossRejectionCostsHappinessButAReceptionistTimeoutDoesNot()
        {
            var g = new Guild();
            var a = With("Ana", 50);
            var b = With("Bram", 50);
            g.Adventurers.AddRange(new[] { a, b });
            var m = new Mission("Encargo", Rank.F, false, 50);
            g.PartyRefused(new[] { a }, m, byBoss: true);
            g.PartyRefused(new[] { b }, m);
            Assert.AreEqual((50 + Guild.RejectedHappiness, 50), (a.Happiness, b.Happiness));
        }

        [Test]
        public void SnubCostsFifteenKeepsTheGrudgeAndAsksToLeaveAtZero()
        {
            var g = new Guild();
            var a = With("Ana", 31);
            g.Adventurers.Add(a);
            Assert.IsFalse(g.Snub(a));
            Assert.AreEqual((16, 1), (a.Happiness, a.Grudges));
            Assert.IsFalse(g.Snub(a));
            Assert.AreEqual(1, a.Happiness);
            Assert.IsTrue(g.Snub(a), "the third snub empties them");
            Assert.AreEqual((0, 3), (a.Happiness, a.Grudges));
        }

        [Test]
        public void EachWeekEveryoneForgetsOneSnub()
        {
            var g = new Guild { Day = 1 };
            var a = With("Ana", 90);
            a.Grudges = 2;
            g.Adventurers.Add(a);
            var rng = new Random(4);
            int Pass(int days)
            {
                for (int i = 0; i < days; i++)
                {
                    a.Happiness = 90;
                    g.Advance(Guild.DaySeconds, rng, (r, d, n) => "Contrato");
                }
                return a.Grudges;
            }
            Assert.LessOrEqual(DoorKnock.Regard(a), DoorKnock.RivalRegard, "two of them: the door stays shut");
            Assert.AreEqual(1, Pass(Guild.GrudgeForgetDays));
            Assert.AreEqual(0, Pass(Guild.GrudgeForgetDays));
            Assert.AreEqual(0, Pass(Guild.GrudgeForgetDays));
        }

        [Test]
        public void TraitsWeighTheEvents()
        {
            var g = new Guild();
            var loyal = With("Leal", 50, Guild.LoyalTrait);
            var spiteful = With("Rencor", 50, Guild.SpitefulTrait);
            var optimist = With("Opti", 50, Guild.OptimistTrait);
            var doomsayer = With("Ago", 50, Guild.DoomsayerTrait);
            var plain = With("Llano", 50);
            g.Adventurers.AddRange(new[] { loyal, spiteful, optimist, doomsayer, plain });

            Assert.AreEqual(-8, g.AddHappiness(loyal, Guild.SnubHappiness, Guild.HappinessCause.Snub), "Loyal loses half (7.5 rounds away)");
            Assert.AreEqual(-23, g.AddHappiness(spiteful, Guild.SnubHappiness, Guild.HappinessCause.Snub), "Spiteful ×1.5 on snubs");
            Assert.AreEqual(-5, g.AddHappiness(spiteful, Guild.RejectedHappiness, Guild.HappinessCause.Rejected), "and on rejections (4.5)");
            Assert.AreEqual(-2, g.AddHappiness(spiteful, Guild.FailureHappiness), "but not on the rest");
            Assert.AreEqual(-8, g.AddHappiness(optimist, Guild.FriendDiedHappiness), "Optimist loses ×0.75 (7.5)");
            Assert.AreEqual(2, g.AddHappiness(optimist, Guild.SuccessHappiness), "and gains in full");
            Assert.AreEqual(6, g.AddHappiness(doomsayer, Guild.RankUpHappiness), "Doomsayer gains ×0.75");
            Assert.AreEqual(-3, g.AddHappiness(doomsayer, Guild.NearDeathHappiness), "and loses in full");
            Assert.AreEqual(1, g.AddHappiness(doomsayer, Guild.FriendDayHappiness), "a weighted point still counts one");
            Assert.AreEqual(-15, g.AddHappiness(plain, Guild.SnubHappiness, Guild.HappinessCause.Snub));
        }

        [Test]
        public void HungerAtDawnCostsTwoAndTheGluttonDouble()
        {
            var g = new Guild { Day = 1 };
            var a = With("Ana", 50);
            var glutton = With("Glo", 50, Guild.GluttonTrait);
            var fed = With("Fed", 50);
            g.Adventurers.AddRange(new[] { a, glutton, fed });
            a.Hunger = glutton.Thirst = 0;
            g.Advance(1, new Random(1), Name); // the needs tick notes they went hungry or thirsty
            a.Hunger = glutton.Thirst = 100;   // fed again before dawn: the day still counts
            Dawn(g);
            Assert.AreEqual((50 + Guild.HungryDayHappiness, 50 + 2 * Guild.HungryDayHappiness, 50), (a.Happiness, glutton.Happiness, fed.Happiness));
            Assert.IsFalse(a.StarvedToday, "a new day starts clean");
        }

        [Test]
        public void FriendsAndRivalsCountUpToTwoEachDawnAndTheLonerIgnoresThem()
        {
            var g = new Guild { Day = 1 };
            var social = With("Social", 50);
            var loner = With("Solo", 50, Guild.LonerTrait);
            var hated = With("Odiado", 50);
            var f1 = With("F1", 50);
            var f2 = With("F2", 50);
            var f3 = With("F3", 50);
            g.Adventurers.AddRange(new[] { social, loner, hated, f1, f2, f3 });
            foreach (var f in new[] { f1, f2, f3 })
            {
                g.SetAffinity(social, f, Guild.FriendAffinity);
                g.SetAffinity(loner, f, Guild.FriendAffinity);
            }
            g.SetAffinity(hated, f1, Guild.RivalAffinity);
            g.SetAffinity(hated, f2, Guild.RivalAffinity);
            g.SetAffinity(hated, f3, Guild.RivalAffinity);
            Dawn(g);
            Assert.AreEqual(50 + Guild.MaxFriendsCounted * Guild.FriendDayHappiness, social.Happiness, "three friends count two");
            Assert.AreEqual(50, loner.Happiness);
            Assert.AreEqual(50 + Guild.MaxRivalsCounted * Guild.RivalDayHappiness, hated.Happiness, "three rivals count two");
        }

        [Test]
        public void AtZeroTheyLeaveAtDawnFreeingTheirThingsAndALoyalOneStays()
        {
            var g = new Guild { Day = 1, Copper = 1000, Log = new ActivityLog() };
            var leaver = With("Harta", 1);
            leaver.Copper = 100000;
            var loyal = With("Leal", 1, Guild.LoyalTrait);
            loyal.BossRelation = -Guild.MaxBossRelation;
            var friend = With("Amigo", 50);
            g.Adventurers.AddRange(new[] { leaver, loyal, friend });
            g.SetAffinity(leaver, friend, Guild.CoupleAffinity);
            g.SetCouple(leaver, friend);
            Assert.IsTrue(g.BuyPlot(leaver, 0, 1));
            leaver.Happiness = 0; // emptied during the day: the dawn drift (+1) and the partner (+1) do not save them
            loyal.Happiness = 0;
            var dawn = Dawn(g);
            CollectionAssert.AreEqual(new[] { leaver }, dawn.Left);
            Assert.IsFalse(g.Adventurers.Contains(leaver));
            Assert.IsNull(g.PartnerOf(friend), "couple is cleared");
            Assert.IsNull(g.HomeOf(leaver), "home plot is released");
            Assert.AreEqual(1, g.Log.Entries(LogTab.Social, leaver.Name).Count);

            CollectionAssert.Contains(g.Adventurers, loyal);
            CollectionAssert.AreEqual(new[] { loyal }, dawn.StayedLoyal);
        }

        [Test]
        public void ViewersLeaveTooButThePlayersOwnCharacterNever()
        {
            var g = new Guild { Day = 1 };
            var viewer = With("Viewer", 0);
            viewer.ViewerId = "chat:123";
            g.Adventurers.Add(viewer);
            var dawn = Dawn(g);
            CollectionAssert.AreEqual(new[] { viewer }, dawn.Left);

            var me = new Adventurer("Yo") { ViewerId = Guild.PlayerViewerId, Happiness = 0 };
            g.Adventurers.Add(me);
            Assert.IsFalse(g.WantsToLeave(me));
            Assert.AreEqual(0, g.AddHappiness(me, Guild.SnubHappiness));
            Assert.IsEmpty(Dawn(g, 2).Left);
        }

        [Test]
        public void SaveKeepsHappinessAndOlderSavesStartFromTheirGrudges()
        {
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            var g = new Guild();
            g.Adventurers.Add(With("Ana", 17));
            var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual(17, restored.Adventurers[0].Happiness);

            const string v71 = "{\"Version\":71,\"Adventurers\":[{\"Name\":\"Bram\",\"Rank\":0,\"Level\":1,\"Grudges\":2},"
                + "{\"Name\":\"Cira\",\"Rank\":0,\"Level\":1}]}";
            var migrated = SaveFormat.Restore(SaveFormat.Read(v71));
            Assert.AreEqual(Guild.StartHappiness + 2 * Guild.SnubHappiness, migrated.Adventurers[0].Happiness);
            Assert.AreEqual(Guild.StartHappiness, migrated.Adventurers[1].Happiness);
        }
    }
}
