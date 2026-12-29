using System;
using System.Linq;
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

        [Test]
        public void WhoIsOutOnAMissionDoesNotHoldTheGate()
        {
            var g = new Guild();
            var home = new Adventurer("Mira", Rank.F) { Level = 3 };
            var away = new Adventurer("Bram", Rank.F) { Level = 9 };
            g.Adventurers.Add(home);
            int alone = GuildInvasionRules.ComputeDefensePower(g, 0, 0);
            g.Adventurers.Add(away);
            Assert.Greater(GuildInvasionRules.ComputeDefensePower(g, 0, 0), alone);
            Assert.AreEqual(alone, GuildInvasionRules.ComputeDefensePower(g, 0, 0, new[] { away }));
            var party = new AwayParty();
            party.Members.Add(away);
            g.Away.Add(party);
            Assert.AreEqual(alone, GuildInvasionRules.ComputeDefensePower(g, 0, 0), "nor one on a saved mission");
            g.Away.Clear();
            away.InjuredUntilDay = g.Day + 2;
            Assert.AreEqual(alone, GuildInvasionRules.ComputeDefensePower(g, 0, 0), "nor the badly hurt, who keep to bed as in the siege");
        }

        [TestCase(1, "1 arma")]
        [TestCase(0, "0 armas")]
        [TestCase(3, "3 armas")]
        public void ThingsAreCountedInTheSingularOrThePlural(int n, string expected) => Assert.AreEqual(expected, SpanishText.Count(n, "arma", "armas"));

        [Test]
        public void EveryClassPathSaysItsBonusInBothLanguages()
        {
            foreach (var p in ClassPathRules.All)
            {
                Assert.AreEqual(p.BonusEs.Count(char.IsDigit), p.BonusEn.Count(char.IsDigit), p.NameEn);
                foreach (var word in new[] { "daño", "crít", "aplomo", "sagrado", "físico" }) StringAssert.DoesNotContain(word, p.BonusEn);
            }
        }
    }
}
