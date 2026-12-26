using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public sealed class SiegeAndWallsTests
    {
        [Test]
        public void ProgressiveWallsUpgradeAndPersist()
        {
            var g = new Guild { Copper = 2000, Reputation = 30 };
            Assert.AreEqual(0, g.WallLevel);
            Assert.AreEqual(0f, WallRules.GateMaxHpFor(g));

            Assert.IsTrue(g.TryUpgradeWall()); // 0 -> 1 (250c)
            Assert.AreEqual(1, g.WallLevel);
            Assert.AreEqual(400f, WallRules.GateMaxHpFor(g));

            Assert.IsTrue(g.TryUpgradeWall()); // 1 -> 2 (500c)
            Assert.AreEqual(2, g.WallLevel);
            Assert.AreEqual(800f, WallRules.GateMaxHpFor(g));

            Assert.IsTrue(g.TryUpgradeWall()); // 2 -> 3 (950c)
            Assert.AreEqual(3, g.WallLevel);
            Assert.AreEqual(1400f, WallRules.GateMaxHpFor(g));

            var saved = SaveFormat.Capture(g);
            var loaded = SaveFormat.Restore(saved);
            Assert.AreEqual(3, loaded.WallLevel);
        }

        [Test]
        public void ArmoredVaultBoostsGateHpBy25Percent()
        {
            var g = new Guild { WallLevel = 3, Copper = 2000, Reputation = 80 };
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
    }
}