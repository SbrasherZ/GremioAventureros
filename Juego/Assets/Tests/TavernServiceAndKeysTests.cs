using System;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public sealed class TavernServiceAndKeysTests
    {
        [Test]
        public void TavernMessSpawnCleanAndCap()
        {
            var g = new Guild();
            int startCopper = g.Copper;
            int startRep = g.Reputation;
            var svc = new TavernServiceState();

            TavernMess first = null;
            for (int i = 0; i < TavernServiceState.MaxMesses + 3; i++)
            {
                var m = svc.SpawnMess(TavernMessKind.SpilledMug, i * 0.5f, 0f);
                if (first == null) first = m;
            }
            Assert.AreEqual(TavernServiceState.MaxMesses, svc.ActiveMessCount);
            Assert.IsTrue(svc.CleanMess(first.Id, g));
            Assert.AreEqual(TavernServiceState.MaxMesses - 1, svc.ActiveMessCount);
            Assert.AreEqual(startCopper + TavernServiceState.CleanTipCopper, g.Copper);
            Assert.AreEqual(startRep, g.Reputation, "Mopping the floor earns a tip, not renown.");
        }

        [Test]
        public void WaiterAutomatesCleaning()
        {
            var g = new Guild { Copper = 2000 };
            var svc = new TavernServiceState();
            svc.SpawnMess(TavernMessKind.MuddyPrints, 1f, 1f);
            Assert.IsTrue(svc.HireWaiter(g));
            Assert.AreEqual(500, g.Copper);
            Assert.AreEqual(1, svc.TickWaiter(TavernServiceState.WaiterCleanInterval + 0.1f, g));
            Assert.AreEqual(0, svc.ActiveMessCount);
        }

        [Test]
        public void ServeDishPaysBonusWithGourmetLicense()
        {
            var g = new Guild { Copper = 25000, Reputation = 100 };
            g.PlayerGear.AddResource(SurvivalTuning.StewId, 2);
            var svc = new TavernServiceState();
            g.Adventurers.Add(new Adventurer("Ana") { Copper = 5000, Hunger = 30 });
            g.Adventurers.Add(new Adventurer("Luis") { Copper = 5000, Hunger = 20 });

            var r1 = svc.ServeDish(SurvivalTuning.StewId, g);
            Assert.IsTrue(r1.served);
            Assert.AreEqual(70, r1.earnedCopper);

            Assert.IsTrue(g.TryBuyLicense(GuildLicense.GourmetTavern));
            var r2 = svc.ServeDish(SurvivalTuning.StewId, g);
            Assert.IsTrue(r2.served);
            Assert.Greater(r2.earnedCopper, r1.earnedCopper);
        }

        [Test]
        public void DishesAreBoughtByHungryPeopleWithTheirOwnCoins()
        {
            var g = new Guild { Copper = 1000, Reputation = 10 };
            g.PlayerGear.AddResource(SurvivalTuning.StewId, 5);
            var svc = new TavernServiceState();
            Assert.IsFalse(svc.ServeDish(SurvivalTuning.StewId, g).served, "nobody to eat it");
            var full = new Adventurer("Lleno") { Copper = 5000, Hunger = 100 };
            var poor = new Adventurer("Pobre") { Copper = 0, Hunger = 5 };
            var diner = new Adventurer("Ana") { Copper = 5000, Hunger = 20 };
            g.Adventurers.AddRange(new[] { full, poor });
            Assert.IsFalse(svc.ServeDish(SurvivalTuning.StewId, g).served, "one is full, the other has no coins");
            Assert.AreEqual(5, g.PlayerGear.CountResource(SurvivalTuning.StewId), "an unsold dish stays");
            g.Adventurers.Add(diner);

            int served = 0;
            while (served < 5 && svc.ServeDish(SurvivalTuning.StewId, g).served) served++;
            Assert.Greater(served, 0);
            Assert.Less(served, 5, "a fed diner stops buying");
            Assert.Greater(diner.Hunger, 20);
            Assert.AreEqual(1000 + 5000, g.Copper + diner.Copper, "serving moves coins, it never makes them");
            Assert.AreEqual(10, g.Reputation);
        }

        [Test]
        public void ChatParsesBidAndTournamentCommands()
        {
            Assert.AreEqual(ChatCommand.Bid, ChatCommands.Parse("!pujar 300", out string arg1));
            Assert.AreEqual("300", arg1);
            Assert.AreEqual(ChatCommand.Bid, ChatCommands.Parse("!bid 450", out string arg2));
            Assert.AreEqual("450", arg2);
            Assert.AreEqual(ChatCommand.Tournament, ChatCommands.Parse("!torneo", out _));
        }

        [Test]
        public void BossKeyUnlocksLockedChestOnce()
        {
            var keys = new DungeonKeyState();
            Assert.IsFalse(keys.TryUnlockChest(Rank.C, new Random(1), 1).unlocked);
            Assert.IsTrue(keys.GrantKey());
            var res = keys.TryUnlockChest(Rank.C, new Random(1), 1);
            Assert.IsTrue(res.unlocked);
            Assert.NotNull(res.loot);
            Assert.IsNull(res.loot.AppraisedValue);
            Assert.IsFalse(keys.TryUnlockChest(Rank.C, new Random(1), 1).unlocked);
        }
    }
}