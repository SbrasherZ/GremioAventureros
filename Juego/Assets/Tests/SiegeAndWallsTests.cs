using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public sealed class SiegeAndWallsTests
    {
        [Test]
        public void ProgressiveWallsUpgradeAndPersist()
        {
            var g = new Guild { Copper = 15000, Reputation = 35 };
            Assert.AreEqual(0, g.WallLevel);
            Assert.AreEqual(0f, WallRules.GateMaxHpFor(g));

            Assert.IsTrue(g.TryUpgradeWall()); // 0 -> 1 (1000c)
            Assert.AreEqual(1, g.WallLevel);
            Assert.AreEqual(400f, WallRules.GateMaxHpFor(g));

            Assert.IsTrue(g.TryUpgradeWall()); // 1 -> 2 (3000c)
            Assert.AreEqual(2, g.WallLevel);
            Assert.AreEqual(800f, WallRules.GateMaxHpFor(g));

            Assert.IsTrue(g.TryUpgradeWall()); // 2 -> 3 (8000c)
            Assert.AreEqual(3, g.WallLevel);
            Assert.AreEqual(1400f, WallRules.GateMaxHpFor(g));

            var saved = SaveFormat.Capture(g);
            var loaded = SaveFormat.Restore(saved);
            Assert.AreEqual(3, loaded.WallLevel);
        }

        [Test]
        public void ArmoredVaultBoostsGateHpBy25Percent()
        {
            var g = new Guild { WallLevel = 3, Copper = 30000, Reputation = 80 };
            Assert.AreEqual(1400f, WallRules.GateMaxHpFor(g));
            Assert.IsTrue(g.TryBuyLicense(GuildLicense.ArmoredVault));
            Assert.AreEqual(1750f, WallRules.GateMaxHpFor(g), 0.1f);
        }

        [Test]
        public void PerfectGateDefenseGrantsBonusAndZeroRepairs()
        {
            var g = new Guild { WallLevel = 2, Copper = 100, Reputation = 10 };
            var s = SiegeSession.Create(g, 42);
            Assert.AreEqual(SiegePhase.GateDefense, s.Phase);
            s.KilledAtGate = 13;
            s.Settle(g);

            Assert.AreEqual(SiegePhase.Finished, s.Phase);
            Assert.IsTrue(s.PerfectGateDefense);
            Assert.AreEqual(0, s.GuildRepairCost);
            Assert.AreEqual(260 + SiegeSession.PerfectBonusCopper, s.RewardCopper);
            Assert.AreEqual(50 + SiegeSession.PerfectBonusRep, s.RewardReputation);
        }

        [Test]
        public void BreachTransitionsToTownPhaseAndBillsRepairs()
        {
            var g = new Guild { WallLevel = 1, Copper = 500, Reputation = 20 };
            var owner = new Adventurer("Kira") { Copper = 200, Happiness = 60 };
            g.Adventurers.Add(owner);

            var s = SiegeSession.Create(g, 77);
            s.DamageGate(450f);
            Assert.IsTrue(s.GateBroken);

            var goblin = new SiegeEnemyEntry(Species.Goblin);
            s.RecordBreach(goblin);
            s.AdvanceToTownPhase();
            Assert.AreEqual(SiegePhase.TownDefense, s.Phase);

            s.RecordPropertyHit(60, "Kira");
            s.KilledInTown = 1;
            s.Settle(g);

            Assert.IsFalse(s.PerfectGateDefense);
            Assert.AreEqual(60, s.GuildRepairCost);
            Assert.IsTrue(s.DamagedHomeOwners.Contains("Kira"));
            Assert.Less(owner.Copper, 200);
            Assert.Less(owner.Happiness, 60);
        }

        // The arena fights on a copy of the guild: what it announces has to reach the guild that boots from the save.
        [TestCase(false)]
        [TestCase(true)]
        public void SiegeReportReachesTheHallOnce(bool defeated)
        {
            var away = new Guild { WallLevel = 2, Copper = 1000, Reputation = 30, SecretInvasionPool = 9, OverflowActive = true, OverflowPressure = 100 };
            away.Adventurers.Add(new Adventurer("Kira") { Copper = 200, Happiness = 60 });
            string save = SaveFormat.Write(SaveFormat.Capture(away));
            var siege = SiegeSession.Create(away, 42);
            if (defeated) { siege.AdvanceToTownPhase(); siege.RecordPropertyHit(100, "Kira"); siege.Defeated = true; }
            siege.Conclude();
            Assert.AreEqual((1000, 30), (away.Copper, away.Reputation), "the arena's copy is dropped: nothing is paid there");

            var hall = SaveFormat.Restore(SaveFormat.Read(save));
            siege.Apply(hall);
            siege.Apply(hall);
            Assert.AreEqual(1000 + siege.RewardCopper - siege.GuildRepairCost, hall.Copper);
            Assert.AreEqual(defeated ? 30 - SiegeSession.DefeatReputationLoss : 30 + siege.RewardReputation, hall.Reputation);
            Assert.AreEqual(defeated ? Rank.F : Rank.E, hall.Rank);
            Assert.IsFalse(hall.OverflowActive);
            Assert.AreEqual((0, 0), (hall.OverflowPressure, hall.SecretInvasionPool));
            if (defeated) Assert.Less(hall.Adventurers[0].Copper, 200);
        }

        [Test]
        public void KillsOfAnOutingStayInTheBestiary()
        {
            var away = new Guild();
            away.Bestiary.RecordKill(Species.Goblin, false, false, 1);
            var hall = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(away))));
            for (int i = 0; i < 4; i++) away.Bestiary.RecordKill(Species.Goblin, false, false, 2);
            away.Bestiary.RecordKill(Species.Slime, true, false, 2);
            hall.AdoptBossFrom(away);
            Assert.AreEqual(5, hall.Bestiary.Get(Species.Goblin).Kills);
            Assert.AreEqual(1, hall.Bestiary.Get(Species.Slime).EliteKills);
        }

        [Test]
        public void NeglectedDungeonsEscalateSecretInvasionPool()
        {
            Assert.AreEqual(0.10, SiegeEscalationRules.DailyChanceForAge(10), 0.0001);
            var g = new Guild { Day = 25, Copper = 1000 };
            g.Board.Add(new Mission("Mazmorra olvidada", Rank.F, isDungeon: true, reward: 100) { PostedDay = 1 });

            // Force many rolls with high age so pool grows deterministically.
            var rng = new System.Random(1);
            int addedTotal = 0;
            for (int i = 0; i < 40; i++)
                addedTotal += SiegeEscalationRules.TickDaily(g, rng);

            Assert.Greater(addedTotal, 0);
            Assert.Greater(g.SecretInvasionPool, 0);
            Assert.LessOrEqual(g.SecretInvasionPool, SiegeEscalationRules.MaxPool);

            var saved = SaveFormat.Capture(g);
            var loaded = SaveFormat.Restore(saved);
            Assert.AreEqual(g.SecretInvasionPool, loaded.SecretInvasionPool);

            var siege = SiegeSession.Create(loaded, 9);
            Assert.AreEqual(loaded.SecretInvasionPool, siege.EscalatedExtraEnemies);
            siege.Settle(loaded);
            Assert.AreEqual(0, loaded.SecretInvasionPool);
        }

        [Test]
        public void TheShardsWonAreTheTiersOwnAndNoneIsPaidTwiceWhenOnlyPartFits()
        {
            var g = new Guild
            {
                Copper = 1000, WallLevel = 2,
                Story = NarrativeData.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources", "Narrativa.json"))),
            };
            var siege = SiegeSession.Create(g, 9);
            siege.Settle(g);
            Assert.IsFalse(siege.Defeated);
            Assert.Greater(siege.RewardShardCount, 1);
            string id = CoreRules.ShardIdForTier(siege.RewardShardTier);
            var cell = System.Array.Find(g.PlayerGear.Backpack, i => i?.ResourceId == id);
            Assert.AreEqual(g.Story.FindResource(id).Rarity, cell.Rarity, "a rare shard reads as rare");

            // One unit fits on the pile and the pack has no other room.
            var full = new Guild { Copper = 1000, WallLevel = 2, Story = g.Story };
            for (int i = 0; i < full.PlayerGear.Backpack.Length; i++)
                full.PlayerGear.Backpack[i] = GearItem.OfResource(i == 0 ? id : "piedra", i == 0 ? GearTuning.StackMax - 1 : GearTuning.StackMax);
            var second = SiegeSession.Create(full, 9);
            second.Settle(full);
            Assert.AreEqual(GearTuning.StackMax, full.PlayerGear.CountResource(id));
            Assert.AreEqual(second.RewardShardCount - 1, full.Stock.TryGetValue(id, out int stored) ? stored : 0);
        }
    }
}
