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
            Assert.AreEqual(startRep + TavernServiceState.CleanReputation, g.Reputation);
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

            var r1 = svc.ServeDish(SurvivalTuning.StewId, g);
            Assert.IsTrue(r1.served);
            Assert.AreEqual(70, r1.earnedCopper);

            Assert.IsTrue(g.TryBuyLicense(GuildLicense.GourmetTavern));
            var r2 = svc.ServeDish(SurvivalTuning.StewId, g);
            Assert.IsTrue(r2.served);
            Assert.Greater(r2.earnedCopper, r1.earnedCopper);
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