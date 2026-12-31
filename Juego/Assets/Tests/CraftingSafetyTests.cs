using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    // Nothing is spent on what is not made, what is made lands in one place, and a failed temper costs what it says.
    public class CraftingSafetyTests
    {
        const string Iron = "mineral_hierro", Coal = "carbon";

        // Random with a written roll.
        sealed class Roll : Random
        {
            readonly double value;
            public Roll(double value) { this.value = value; }
            public override double NextDouble() => value;
        }

        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        // A Boss with money and materials of his own, and a guild with more of both.
        static Guild NewForge(int iron = 5, int coal = 5, int purse = 1000)
        {
            var g = new Guild { Day = 2, Copper = 5000, BossCopper = purse };
            g.Stock[Iron] = 50;
            g.Stock[Coal] = 50;
            if (iron > 0) g.PlayerGear.AddResource(Iron, iron);
            if (coal > 0) g.PlayerGear.AddResource(Coal, coal);
            return g;
        }

        static (int till, int purse, int stockIron, int stockCoal, int iron, int coal, int xp, int weapons) Everything(Guild g) =>
            (g.Copper, g.BossCopper, g.Stock[Iron], g.Stock[Coal], g.PlayerGear.CountResource(Iron), g.PlayerGear.CountResource(Coal),
                g.PlayerMainJobExperience(MainJob.Blacksmith), Weapons(g));

        static int Weapons(Guild g) => g.Storage.Count + g.PlayerGear.Backpack.Count(i => i?.Kind == GearKind.Weapon);

        static void FillBag(BossGear gear)
        {
            while (gear.TryAddToBackpack(GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Common, 1))) { }
            Assert.AreEqual(0, gear.FreeCells);
        }

        // ---- The forge ----

        [Test]
        public void ForgingWithOwnMaterialsNeverTouchesTheGuilds()
        {
            var g = NewForge();
            int before = Weapons(g);
            var w = WeaponCrafting.Forge(g, WeaponFamily.Sword, Rarity.Common, new Random(1), useGuildStock: false);
            Assert.IsNotNull(w);
            Assert.AreEqual((5000, 50, 50), (g.Copper, g.Stock[Iron], g.Stock[Coal]));
            Assert.AreEqual((1000 - 45, 3, 4), (g.BossCopper, g.PlayerGear.CountResource(Iron), g.PlayerGear.CountResource(Coal)));
            Assert.AreEqual(before + 1, Weapons(g));
        }

        [Test]
        public void ForgingWithTheGuildsMaterialsNeverTouchesThePlayers()
        {
            var g = NewForge();
            Assert.IsNotNull(WeaponCrafting.Forge(g, WeaponFamily.Sword, Rarity.Common, new Random(1), useGuildStock: true));
            Assert.AreEqual((5000 - 45, 48, 49), (g.Copper, g.Stock[Iron], g.Stock[Coal]));
            Assert.AreEqual((1000, 5, 5), (g.BossCopper, g.PlayerGear.CountResource(Iron), g.PlayerGear.CountResource(Coal)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ForgingWithCopperOnlyCostsTripleOutOfThePurseAndNoMaterials(bool useGuildStock)
        {
            var g = NewForge(purse: 135);
            Assert.IsNotNull(WeaponCrafting.Forge(g, WeaponFamily.Axe, Rarity.Common, new Random(1), useGuildStock, forceFromCopperOnly: true));
            Assert.AreEqual((5000, 50, 50), (g.Copper, g.Stock[Iron], g.Stock[Coal]));
            Assert.AreEqual((0, 5, 5), (g.BossCopper, g.PlayerGear.CountResource(Iron), g.PlayerGear.CountResource(Coal)));
        }

        [TestCase(1, 5, 1000, false, Rarity.Common, TestName = "ARefusedForgeSpendsNothing(iron short)")]
        [TestCase(5, 0, 1000, false, Rarity.Common, TestName = "ARefusedForgeSpendsNothing(coal short)")]
        [TestCase(5, 5, 44, false, Rarity.Common, TestName = "ARefusedForgeSpendsNothing(copper short)")]
        [TestCase(5, 5, 134, true, Rarity.Common, TestName = "ARefusedForgeSpendsNothing(copper only, short)")]
        [TestCase(5, 5, 9000, true, Rarity.Rare, TestName = "ARefusedForgeSpendsNothing(rare, by a novice)")]
        [TestCase(5, 5, 9000, true, Rarity.Legendary, TestName = "ARefusedForgeSpendsNothing(no recipe)")]
        public void ARefusedForgeSpendsNothing(int iron, int coal, int purse, bool copperOnly, Rarity rarity)
        {
            var g = NewForge(iron, coal, purse);
            var before = Everything(g);
            Assert.IsNull(WeaponCrafting.Forge(g, WeaponFamily.Sword, rarity, new Random(1), useGuildStock: false, forceFromCopperOnly: copperOnly));
            Assert.AreEqual(before, Everything(g));
        }

        [Test]
        public void AWeaponForgedByTheBossWithAFullBagGoesToTheGuildsStoreroom()
        {
            var g = NewForge();
            FillBag(g.PlayerGear);
            var w = WeaponCrafting.Forge(g, WeaponFamily.Spear, Rarity.Common, new Random(1), useGuildStock: true);
            CollectionAssert.AreEqual(new[] { w }, g.Storage);
            Assert.IsFalse(g.PlayerGear.Backpack.Any(i => i?.Weapon == w), "in one place only");
        }

        // ---- Tempering ----

        static Weapon Tempered(int level)
        {
            var w = WeaponGenerator.Generate(WeaponFamily.Katana, 77);
            WeaponHistoryRules.Ensure(w).TemperLevel = level;
            return w;
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(4)]
        public void AFailedTemperLosesOneLevelAndACrystalKeepsIt(int level)
        {
            int cost = EnchantTuning.TemperCopperCost[level];
            var fails = new Roll(EnchantTuning.TemperSuccessChance[level]);

            var bare = Tempered(level);
            int copper = 5000;
            Assert.AreEqual(EnchantResult.FailedSafe, EnchantRules.TryTemper(bare, ref copper, fails));
            Assert.AreEqual((level - 1, 5000 - cost), (bare.History.TemperLevel, copper));

            var guarded = Tempered(level);
            copper = 5000;
            Assert.AreEqual(EnchantResult.FailedSafe, EnchantRules.TryTemper(guarded, ref copper, fails, protectWithCrystal: true));
            Assert.AreEqual((level, 5000 - cost - EnchantTuning.ProtectionCrystalCost), (guarded.History.TemperLevel, copper));
        }

        [Test]
        public void TheFirstTemperCannotFailAndTheTopLevelTakesNoMoney()
        {
            var w = Tempered(0);
            int copper = EnchantTuning.TemperCopperCost[0];
            Assert.AreEqual(EnchantResult.Success, EnchantRules.TryTemper(w, ref copper, new Roll(0.999999)));
            Assert.AreEqual((1, 0), (w.History.TemperLevel, copper));

            var top = Tempered(WeaponHistoryRules.MaxTemperLevel);
            copper = 5000;
            Assert.AreEqual(EnchantResult.MaxLevel, EnchantRules.TryTemper(top, ref copper, new Roll(0), protectWithCrystal: true));
            Assert.AreEqual((WeaponHistoryRules.MaxTemperLevel, 5000), (top.History.TemperLevel, copper));
        }

        [Test]
        public void TheCrystalsPriceCountsBeforeTempering()
        {
            var w = Tempered(2);
            int needed = EnchantTuning.TemperCopperCost[2] + EnchantTuning.ProtectionCrystalCost, copper = needed - 1;
            Assert.AreEqual(EnchantResult.NotEnoughCopper, EnchantRules.TryTemper(w, ref copper, new Roll(0), protectWithCrystal: true));
            Assert.AreEqual((2, needed - 1), (w.History.TemperLevel, copper));
        }

        [Test]
        public void AnInfusionThatCannotBePaidKeepsTheOldElement()
        {
            var w = Tempered(0);
            int copper = 2 * EnchantTuning.InfuseCopperCost - 1;
            Assert.AreEqual(EnchantResult.Success, EnchantRules.InfuseElement(w, Element.Fire, ref copper));
            Assert.AreEqual(EnchantResult.NotEnoughCopper, EnchantRules.InfuseElement(w, Element.Ice, ref copper));
            Assert.AreEqual((Element.Fire, EnchantTuning.InfuseCopperCost - 1), (w.History.EnchantmentElement, copper));
            Assert.AreEqual(EnchantResult.InvalidWeapon, EnchantRules.InfuseElement(w, Element.None, ref copper));
        }

        // ---- The alchemist's table ----

        [Test]
        public void ASealNeedsTheTradeAndItsCopperAndIsMadeOnce()
        {
            var g = new Guild { Copper = 15 };
            Assert.IsFalse(CoreRules.CraftPurifierSeal(g), "without the trade");
            g.SetBossMainJobLevel(MainJob.Alchemist, 1);
            g.Copper = 14;
            Assert.IsFalse(CoreRules.CraftPurifierSeal(g), "a coin short");
            Assert.AreEqual((14, 0), (g.Copper, g.PlayerGear.CountResource(CoreRules.PurifierSealId)));

            g.Copper = 30;
            Assert.IsTrue(CoreRules.CraftPurifierSeal(g));
            Assert.IsTrue(CoreRules.CraftPurifierSeal(g, extraUnits: 2));
            Assert.IsFalse(CoreRules.CraftPurifierSeal(g));
            Assert.AreEqual((0, 4), (g.Copper, g.PlayerGear.CountResource(CoreRules.PurifierSealId)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AFullBagBrewsNothingAndKeepsTheHerbs(bool fromGuildStock)
        {
            var g = new Guild { Day = 1, Story = RealData() };
            g.SetBossMainJobLevel(MainJob.Alchemist, 1);
            g.PlayerGear.AddResource("hierbas", 20);
            g.PlayerGear.AddResource("gel_slime", 20);
            g.Stock["hierbas"] = 20;
            g.Stock["gel_slime"] = 20;
            FillBag(g.PlayerGear);

            Assert.IsFalse(g.BrewPotion(Guild.MinorPotionRecipe, fromGuildStock));
            Assert.AreEqual((20, 20, 20, 20), (g.PlayerGear.CountResource("hierbas"), g.PlayerGear.CountResource("gel_slime"), g.Stock["hierbas"], g.Stock["gel_slime"]));
            Assert.AreEqual(0, g.PlayerMainJobExperience(MainJob.Alchemist));

            // A started stack of potions is room enough.
            g.PlayerGear.Backpack[g.PlayerGear.Backpack.Length - 1] = GearItem.OfResource(Guild.PotionId, GearTuning.StackMax - 1);
            Assert.IsTrue(g.BrewPotion(Guild.MinorPotionRecipe, fromGuildStock));
            Assert.AreEqual(GearTuning.StackMax, g.PlayerGear.CountResource(Guild.PotionId));
            Assert.AreEqual(fromGuildStock ? (20, 18) : (18, 20), (g.PlayerGear.CountResource("hierbas"), g.Stock["hierbas"]));
            Assert.IsFalse(g.BrewPotion(Guild.MinorPotionRecipe, fromGuildStock), "and now it is full");
        }
    }
}
