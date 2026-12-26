using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public sealed class LicensesInvasionAndKeysTests
    {
        [Test]
        public void GuildLicensesBuyCheckAndPersist()
        {
            var g = new Guild { Copper = 20000, Reputation = 60 };
            Assert.IsFalse(g.HasLicense(GuildLicense.NobleAuctions));
            Assert.IsTrue(g.CanBuyLicense(GuildLicense.NobleAuctions));
            Assert.IsTrue(g.TryBuyLicense(GuildLicense.NobleAuctions));
            Assert.IsTrue(g.HasLicense(GuildLicense.NobleAuctions));
            Assert.IsFalse(g.TryBuyLicense(GuildLicense.NobleAuctions));
            Assert.IsFalse(g.CanBuyLicense(GuildLicense.ImperialGuild), "ImperialGuild requires 80 reputation.");

            var saved = SaveFormat.Capture(g);
            var loaded = SaveFormat.Restore(saved);
            Assert.IsTrue(loaded.HasLicense(GuildLicense.NobleAuctions));
            Assert.IsFalse(loaded.HasLicense(GuildLicense.RoyalForge));
        }

        [Test]
        public void GuildInvasionDefenseScalesWithRosterTrophiesDummiesAndVaultLicense()
        {
            var g = new Guild { Day = 2, Copper = 30000, Reputation = 60 };
            g.Adventurers.Add(new Adventurer("A", Rank.C) { Level = 10 });
            g.Adventurers.Add(new Adventurer("B", Rank.C) { Level = 10 });

            int baseDef = GuildInvasionRules.ComputeDefensePower(g, 0, 0);
            int boostedDef = GuildInvasionRules.ComputeDefensePower(g, 3, 3);
            Assert.Greater(boostedDef, baseDef);

            Assert.IsTrue(g.TryBuyLicense(GuildLicense.ArmoredVault));
            int licensedDef = GuildInvasionRules.ComputeDefensePower(g, 3, 3);
            Assert.Greater(licensedDef, boostedDef);

            g.OverflowActive = true;
            var res = GuildInvasionRules.ResolveDefense(g, 3, 3, new Random(7));
            Assert.IsTrue(res.Victory);
            Assert.AreEqual(2, res.ShardCount);
        }

        [Test]
        public void DungeonKeyUnlocksBossChestExactlyOnceWithGuaranteedRarePlusLoot()
        {
            var keys = new DungeonKeyState();
            Assert.IsFalse(keys.TryUnlockChest(Rank.C, new Random(5), 5).unlocked);
            Assert.IsTrue(keys.GrantKey());
            Assert.IsFalse(keys.GrantKey());

            var res = keys.TryUnlockChest(Rank.C, new Random(5), 5);
            Assert.IsTrue(res.unlocked);
            Assert.IsNotNull(res.loot);
            Assert.IsNull(res.loot.AppraisedValue);
            Assert.GreaterOrEqual(res.loot.Rarity, Rarity.Rare);
            Assert.IsFalse(keys.TryUnlockChest(Rank.C, new Random(6), 6).unlocked);
        }
    }
}
