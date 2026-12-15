using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Class verification at the vocation crystal: recommendations, the one fixed choice, NPC arrivals and the save.
    public class ClassChoiceTests
    {
        static readonly AdventurerClass[] Classes = (AdventurerClass[])Enum.GetValues(typeof(AdventurerClass));

        static Guild Saved(Guild g, int? version = null)
        {
            var data = SaveFormat.Capture(g);
            if (version is int v) data.Version = v;
            return SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data)));
        }

        [Test]
        public void EveryClassHasARecommendationThatFollowsItsBuild()
        {
            Assert.AreEqual(Classes.Length, ClassGuide.Advice.Length);
            foreach (var c in Classes)
            {
                var (first, second) = ClassGuide.Advice[(int)c];
                var shares = StatTuning.ClassShares[(int)c];
                CollectionAssert.AreEqual(new[] { shares[0].stat }, first, c.ToString());
                CollectionAssert.Contains(second, shares[1].stat, c.ToString());
                CollectionAssert.DoesNotContain(second, first[0], c.ToString());
            }
            CollectionAssert.AreEqual(new[] { Stat.Constitution, Stat.Dexterity }, ClassGuide.Advice[(int)AdventurerClass.Warrior].Second);
        }

        [Test]
        public void HealerStartsWithOneHandedSceptreAcrossSeeds()
        {
            var (defaultMain, defaultOff) = ClassGuide.StarterWeapons(AdventurerClass.Healer);
            Assert.AreEqual(WeaponFamily.HolySymbol, defaultMain.Family, "default seed");
            Assert.AreEqual(WeaponType.Sceptre, defaultMain.Type, "default seed");
            Assert.AreEqual(Handedness.OneHanded, defaultMain.Hands, "default seed");
            Assert.IsNull(defaultOff);

            for (int seed = 0; seed < 40; seed++)
            {
                var (main, off) = ClassGuide.StarterWeapons(AdventurerClass.Healer, seed);
                Assert.AreEqual(WeaponFamily.HolySymbol, main.Family, $"seed {seed}");
                Assert.AreEqual(WeaponType.Sceptre, main.Type, $"seed {seed}");
                Assert.AreEqual(Handedness.OneHanded, main.Hands, $"seed {seed}");
                Assert.IsNull(off);
            }

            var healer = new Adventurer("Lia") { Class = AdventurerClass.Healer };
            Guild.GiveStarterKit(healer, new Random(7));
            Assert.AreEqual(WeaponType.Sceptre, healer.MainHand.Type);
        }

        [Test]
        public void StarterWeaponsCanBeWieldedByTheirClass()
        {
            foreach (var c in Classes)
                for (int seed = 0; seed < 40; seed++)
                {
                    var (main, off) = ClassGuide.StarterWeapons(c, seed);
                    Assert.IsTrue(Adventurer.CanHold(main, off), $"{c} {seed}");
                    Assert.IsTrue(ClassWeapons.CanWield(c, main.Family), $"{c} {seed}");
                    Assert.AreEqual(Rarity.Common, main.Rarity);
                    Assert.AreEqual(c == AdventurerClass.Knight, off != null);
                    if (off != null) Assert.AreEqual(WeaponFamily.Shield, off.Family);
                }
        }

        [Test]
        public void ANewCharacterHasNoClassAndTheChoiceIsMadeOnce()
        {
            Assert.IsFalse(new Guild().ClassPending, "a guild without a new character is verified");
            var g = new Guild();
            g.AwaitClassChoice();
            Assert.IsTrue(g.ClassPending);
            Assert.IsNull(g.PlayerGear.MainHand);
            Assert.IsNull(g.PlayerGear.OffHand);

            Assert.IsFalse(g.ChooseClass((AdventurerClass)99));
            Assert.IsTrue(g.ChooseClass(AdventurerClass.Knight));
            Assert.AreEqual(AdventurerClass.Knight, g.PlayerClass);
            Assert.AreEqual(WeaponFamily.Shield, g.PlayerGear.OffHand.Weapon.Family);

            Assert.IsFalse(g.ChooseClass(AdventurerClass.Healer), "the class is fixed");
            Assert.AreEqual(AdventurerClass.Knight, g.PlayerClass);
        }

        [Test]
        public void InAdventurerModeTheGuildMemberTakesTheClass()
        {
            var g = new Guild();
            var me = new Adventurer("Yo") { ViewerId = Guild.PlayerViewerId };
            Guild.GiveStarterKit(me, new Random(1));
            g.Adventurers.Add(me);
            g.AwaitClassChoice();
            Assert.IsTrue(me.ClassPending);
            Assert.IsNull(me.MainHand);

            Assert.IsTrue(g.ChooseClass(AdventurerClass.Marksman));
            Assert.IsFalse(me.ClassPending);
            Assert.AreEqual(AdventurerClass.Marksman, me.Class);
            Assert.AreEqual(AdventurerClass.Marksman, g.PlayerClass);
            Assert.IsTrue(me.CanWield(me.MainHand));
        }

        [Test]
        public void AReincarnatedNpcTakesNoContractUntilItVerifies()
        {
            var g = new Guild();
            var a = new Adventurer("Mira") { Class = AdventurerClass.Thief };
            Guild.Reincarnate(a);
            var job = g.Job(Rank.F, "Encargo");
            Assert.IsNull(a.MainHand);
            Assert.AreEqual(Guild.StarterCopper, a.Copper);
            Assert.IsFalse(g.CanAccept(a, job));
            Assert.AreEqual(OutingBlock.NoClass, OutingRules.BlockReason(a, g.Dungeon(Rank.F, 1, "Cueva"), g));

            Assert.IsTrue(Guild.VerifyClass(a, new Random(1)));
            Assert.AreEqual(AdventurerClass.Thief, a.Class, "the class it came with");
            Assert.AreEqual(WeaponFamily.Dagger, a.MainHand.Family);
            Assert.IsTrue(g.CanAccept(a, job));
            Assert.IsFalse(Guild.VerifyClass(a, new Random(1)));
        }

        [Test]
        public void TheSaveKeepsPendingAndChosenClasses()
        {
            var g = new Guild();
            var npc = new Adventurer("Mira");
            Guild.Reincarnate(npc);
            g.Adventurers.Add(npc);
            g.AwaitClassChoice();
            var waiting = Saved(g);
            Assert.IsTrue(waiting.ClassPending);
            Assert.IsTrue(waiting.Adventurers[0].ClassPending);
            Assert.IsNull(waiting.PlayerGear.MainHand, "the starter kit must not come back");

            g.ChooseClass(AdventurerClass.Sorcerer);
            var chosen = Saved(g);
            Assert.IsFalse(chosen.ClassPending);
            Assert.AreEqual(AdventurerClass.Sorcerer, chosen.PlayerClass);
            Assert.AreEqual(WeaponFamily.Staff, chosen.PlayerGear.MainHand.Weapon.Family);
        }

        [Test]
        public void SavesOlderThan50AreAlreadyVerified()
        {
            var g = new Guild();
            var npc = new Adventurer("Mira");
            g.Adventurers.Add(npc);
            g.AwaitClassChoice();
            npc.ClassPending = true;
            g.BossClass = AdventurerClass.Healer;
            var old = Saved(g, version: 49);
            Assert.IsFalse(old.ClassPending);
            Assert.IsFalse(old.Adventurers[0].ClassPending);
            Assert.AreEqual(AdventurerClass.Warrior, old.PlayerClass);
        }
    }
}
