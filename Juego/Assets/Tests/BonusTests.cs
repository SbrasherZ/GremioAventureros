using System;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Every bonus a screen promises, one test each: what it says is what the game reads (GuildBonuses and the rules around it).
    public sealed class BonusTests
    {
        static readonly PartySynergyResult Alone = new PartySynergyResult(PartySynergyKind.None);
        static BossBonuses Of(Guild g, bool blessing = false) => GuildBonuses.Of(g, Alone, blessing);

        [Test]
        public void NothingEquippedGivesNothing()
        {
            foreach (var b in new[] { Of(new Guild()), Of(null) })
            {
                Assert.AreEqual(new[] { 1f, 1f, 1f, 1f, 1f, 1f }, new[] { b.Damage, b.Poise, b.Xp, b.Copper, b.ManaRegen, b.StaminaRegen });
                Assert.AreEqual(0f, b.Crit);
            }
        }

        [Test]
        public void EveryPetGivesWhatItsAuraSays()
        {
            foreach (var pet in GuildPetRules.All)
            {
                var g = new Guild { ActivePet = pet.Kind };
                var b = Of(g);
                Assert.AreEqual(1f + pet.ExpBonus, b.Xp, 1e-5f, pet.NameEn);
                Assert.AreEqual(1f + pet.CopperBonus, b.Copper, 1e-5f, pet.NameEn);
                Assert.AreEqual(1f + pet.ManaRegenBonus, b.ManaRegen, 1e-5f, pet.NameEn);
                Assert.AreEqual(pet.CritBonus, b.Crit, 1e-5f, pet.NameEn);
                Assert.AreEqual(GuildInvasionRules.ComputeDefensePower(new Guild(), 0, 0) + pet.InvasionPowerBonus,
                    GuildInvasionRules.ComputeDefensePower(g, 0, 0), pet.NameEn);
                Assert.IsNotEmpty(pet.Aura(false), pet.NameEn);
            }
        }

        [Test]
        public void EveryTitleGivesWhatItSaysAndCanBeEarned()
        {
            foreach (var t in TitleCatalog.All.Where(t => TitleCatalog.IsAwarded(t.Id)))
            {
                var b = Of(new Guild { EquippedTitle = t.Id });
                Assert.AreEqual(1f + t.DamageBonus, b.Damage, 1e-5f, t.NameEn);
                Assert.AreEqual(t.CritBonus, b.Crit, 1e-5f, t.NameEn);
                Assert.AreEqual(1f + t.XpBonus, b.Xp, 1e-5f, t.NameEn);
                Assert.AreEqual(1f + t.GoldBonus, b.Copper, 1e-5f, t.NameEn);
                Assert.IsNotEmpty(TitleCatalog.Summary(t), t.NameEn);
                Assert.IsNotEmpty(TitleCatalog.Hint(t.Id), t.NameEn);
                Assert.IsNotEmpty(TitleCatalog.Hint(t.Id, english: true), t.NameEn);
            }

            // A guild that has done everything there is to do holds exactly the titles the screen counts.
            var g = new Guild { Day = 1, Copper = 10, Reputation = 1000, ClassPending = false, DungeonsCompleted = 50, Rank = Rank.A };
            g.PlayerStats.SetLevel(60);
            for (int i = 0; i < 20; i++) g.Adventurers.Add(new Adventurer("A" + i) { BossRelation = 100 });
            foreach (MainJob job in Enum.GetValues(typeof(MainJob))) g.SetBossMainJobLevel(job, 20);
            foreach (var job in new[] { GatherJob.Miner, GatherJob.Woodcutter, GatherJob.Fisher }) g.GainPlayerJobExperience(job, 5000);
            foreach (var l in GuildLicenseCatalog.All) g.UnlockedLicenses.Add(l.License);
            foreach (var a in g.Adventurers) g.Homes.Add(new Home { Owner = a, Stage = HomeStage.Cottage });
            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 3, null, Rarity.Common);
            WeaponHistoryRules.Ensure(sword).TemperLevel = WeaponHistoryRules.MaxTemperLevel;
            g.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(sword));
            g.PlayerGear.Equip(Array.FindIndex(g.PlayerGear.Backpack, i => i?.Weapon == sword), offHand: false);
            g.TavernWaiter = true;
            foreach (var s in new[] { Species.Slime, Species.Goblin, Species.Wolf, Species.HobgoblinChief, Species.Skeleton, Species.Zombie, Species.Specter, Species.Bear, Species.Rabbit })
                for (int i = 0; i < 100; i++) g.Bestiary.RecordKill(s, false, true, 1);
            g.Day = 30;
            TitleCatalog.EvaluateUnlocks(g); // poor first, rich later
            g.Copper = 1_000_000;
            TitleCatalog.EvaluateUnlocks(g);
            CollectionAssert.AreEquivalent(TitleCatalog.All.Select(t => t.Id).Where(TitleCatalog.IsAwarded), g.UnlockedTitles);
        }

        [Test]
        public void EveryClassPathGivesItsNumbers()
        {
            foreach (var p in ClassPathRules.All)
            {
                var b = Of(new Guild { BossPath = p.Path });
                Assert.AreEqual(p.DamageFactor, b.Damage, 1e-5f, p.NameEn);
                Assert.AreEqual(p.CritBonus, b.Crit, 1e-5f, p.NameEn);
                Assert.AreEqual(p.PoiseFactor, b.Poise, 1e-5f, p.NameEn);
            }
        }

        [Test]
        public void ThePartysSynergyReachesEveryFactor()
        {
            var party = new[] { new Adventurer("K") { Class = AdventurerClass.Knight }, new Adventurer("H") { Class = AdventurerClass.Healer }, null };
            var s = GuildBonuses.SynergyOf(AdventurerClass.Warrior, party);
            Assert.AreEqual(PartySynergyKind.ClassicTrinity, s.Kind);
            var b = GuildBonuses.Of(new Guild(), s);
            Assert.AreEqual(s.DamageFactor, b.Damage, 1e-5f);
            Assert.AreEqual(s.PoiseFactor, b.Poise, 1e-5f);
            Assert.AreEqual(s.XpFactor, b.Xp, 1e-5f);
            Assert.AreEqual(0.06f, GuildBonuses.Of(new Guild(), GuildBonuses.SynergyOf(AdventurerClass.Thief, new[] { new Adventurer("M") { Class = AdventurerClass.Marksman } })).Crit, 1e-5f);
            Assert.AreEqual(PartySynergyKind.None, GuildBonuses.SynergyOf(AdventurerClass.Warrior, null).Kind);
        }

        [Test]
        public void EveryWorldEventDoesWhatItAnnounces()
        {
            BossBonuses During(WorldEventKind e) => Of(new Guild { ActiveWorldEvent = e });
            Assert.AreEqual(1.50f, During(WorldEventKind.ManaEclipse).ManaRegen, 1e-5f);
            Assert.AreEqual(1.35f, During(WorldEventKind.GoldRush).Copper, 1e-5f);
            Assert.AreEqual(1.25f, During(WorldEventKind.RoyalCaravan).Copper, 1e-5f);
            Assert.AreEqual(1.30f, During(WorldEventKind.GreaterBloodMoon).Xp, 1e-5f);
            Assert.AreEqual(1.20f, During(WorldEventKind.BeastMigration).Xp, 1e-5f);

            var g = new Guild { Day = 5, ActiveWorldEvent = WorldEventKind.HarvestFestival, WorldEventUntilDay = 6 };
            g.Adventurers.Add(new Adventurer("Ana") { Happiness = 50 });
            WorldEventRules.AdvanceDawn(g, new Random(1));
            Assert.AreEqual(50 + WorldEventRules.HarvestHappinessPerDawn, g.Adventurers[0].Happiness);
            g.Day = 7;
            g.Adventurers[0].Happiness = 50;
            WorldEventRules.AdvanceDawn(g, null);
            Assert.AreEqual(50, g.Adventurers[0].Happiness, "the festival is over");
        }

        [Test]
        public void TheFeastAndTheChatBlessingGiveWhatTheySay()
        {
            var g = new Guild { Copper = 1000 };
            Assert.IsTrue(GuildFestivals.HostFeast(g));
            Assert.AreEqual(1.10f, Of(g).Xp, 1e-5f);
            Assert.AreEqual(1.10f, Of(g).StaminaRegen, 1e-5f);
            g.Day += GuildFestivalTuning.FeastDurationDays + 1;
            Assert.AreEqual(1f, Of(g).Xp, 1e-5f, "the feast is over");
            Assert.AreEqual(1.10f, Of(g, blessing: true).Xp, 1e-5f);
            Assert.AreEqual(1.15f, Of(g, blessing: true).ManaRegen, 1e-5f);
            Assert.AreEqual(1.15f, Of(g, blessing: true).StaminaRegen, 1e-5f);
        }

        [Test]
        public void TheAltarAndImperialLicensesPay()
        {
            int plain = CoreRules.Purify(CoreTier.Rare, new Random(3), 3).BonusCopper;
            int master = CoreRules.Purify(CoreTier.Rare, new Random(3), 3, GuildLicenseCatalog.AltarCopperFactor).BonusCopper;
            Assert.AreEqual(plain * GuildLicenseCatalog.AltarCopperFactor, master, 1.5);

            int Paid(bool imperial)
            {
                var g = new Guild { OverflowActive = true };
                if (imperial) g.UnlockedLicenses.Add(GuildLicense.ImperialGuild);
                var siege = SiegeSession.Create(g, 1);
                siege.Conclude();
                int before = g.Copper;
                siege.Apply(g);
                return g.Copper - before;
            }
            Assert.AreEqual(Paid(false) * GuildLicenseCatalog.ImperialRewardFactor, Paid(true), 1.0);
        }

        [Test]
        public void EveryDungeonModifierDoesWhatItAnnounces()
        {
            float Alone(Func<DungeonModifier[], float> read, DungeonModifier only)
            {
                foreach (DungeonModifier m in Enum.GetValues(typeof(DungeonModifier)))
                    if (m != only && !(only == DungeonModifier.RichVein && m == DungeonModifier.CursedMist)) Assert.AreEqual(read(Array.Empty<DungeonModifier>()), read(new[] { m }), $"{m} instead of {only}");
                return read(new[] { only });
            }
            Assert.AreEqual(1.45f, Alone(DungeonModifierRules.CopperMultiplier, DungeonModifier.RichVein), 1e-5f);
            Assert.AreEqual(1.25f, DungeonModifierRules.CopperMultiplier(new[] { DungeonModifier.CursedMist }), 1e-5f);
            Assert.AreEqual(1.15f, Alone(DungeonModifierRules.EnemyHealthMultiplier, DungeonModifier.CursedMist), 1e-5f);
            Assert.AreEqual(0.78f, Alone(DungeonModifierRules.ManaCostMultiplier, DungeonModifier.ArcaneEcho), 1e-5f);
            Assert.AreEqual(1.20f, Alone(DungeonModifierRules.EnemyDamageMultiplier, DungeonModifier.BloodFrenzy), 1e-5f);
            Assert.AreEqual(1.35f, Alone(DungeonModifierRules.XpMultiplier, DungeonModifier.BloodFrenzy), 1e-5f);
            Assert.AreEqual(0.78f, Alone(DungeonModifierRules.EnemySightMultiplier, DungeonModifier.ShadowVeil), 1e-5f);
            Assert.AreEqual(1.25f, Alone(DungeonModifierRules.PlayerPoiseMultiplier, DungeonModifier.IronGolemBlessing), 1e-5f);
            Assert.AreEqual(1, Alone(m => DungeonModifierRules.ChestRarityRolls(m), DungeonModifier.AncientFortune));
        }
    }
}
