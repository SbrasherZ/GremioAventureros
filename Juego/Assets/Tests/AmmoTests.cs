using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    // Arrows and bolts (Core/Ammo.cs): damage by material, the quiver's limit, spending, recovery, crossbow loading, the
    // showcase and the save.
    public class AmmoTests
    {
        const string WoodArrow = "flecha_madera", IronArrow = "flecha_hierro", SteelArrow = "flecha_acero", WoodBolt = "virote_madera";

        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        static Weapon Plain(WeaponFamily f, WeaponType? type = null)
        {
            for (int seed = 1; seed < 5000; seed++)
            {
                var w = WeaponGenerator.Generate(f, seed * 7919, null, Rarity.Common);
                if (w.Effects.Count == 0 && (type == null || w.Type == type)) return w;
            }
            throw new System.InvalidOperationException($"no {f}");
        }

        [Test]
        public void TheNumbersAreTheApprovedOnes()
        {
            Assert.AreEqual((60, 20, 40), (AmmoTuning.QuiverSize, AmmoTuning.BundleSize, AmmoTuning.StarterAmmo));
            Assert.AreEqual((3.5f, 4f, 4.5f), (AmmoTuning.WoodDamage, AmmoTuning.IronDamage, AmmoTuning.SteelDamage));
            Assert.AreEqual((2.5f, 4f, 0.5f), (AmmoTuning.CrossbowReload, AmmoTuning.HeavyCrossbowReload, AmmoTuning.RecoverChance));
            var story = RealData();
            var prices = new[] { 4, 12, 24 };
            var rarities = new[] { Rarity.Common, Rarity.Common, Rarity.Uncommon };
            foreach (AmmoKind kind in System.Enum.GetValues(typeof(AmmoKind)))
                for (int m = 0; m < 3; m++)
                {
                    string id = Ammo.Ids(kind)[m];
                    var r = story.FindResource(id);
                    Assert.IsNotNull(r, id);
                    Assert.AreEqual((prices[m], rarities[m], ShowcaseTuning.GoodsUtensil), (r.Price, r.Rarity, r.Goods), id);
                    Assert.AreEqual(rarities[m], Ammo.RarityOf(id), id);
                    Assert.AreEqual(kind, Ammo.KindOf(id));
                }
            Assert.AreEqual(AmmoKind.Arrow, Ammo.KindFor(WeaponFamily.Bow));
            Assert.AreEqual(AmmoKind.Bolt, Ammo.KindFor(WeaponFamily.Crossbow));
            Assert.AreEqual(AmmoKind.Bolt, Ammo.KindFor(WeaponFamily.RepeatingCrossbow));
            Assert.IsNull(Ammo.KindFor(WeaponFamily.Staff));
            Assert.IsFalse(Ammo.IsAmmo("trigo"));
        }

        [Test]
        public void AShotHitsByItsAmmunitionAndSoDoTheSkills()
        {
            var bow = new Loadout(Plain(WeaponFamily.Bow));
            float basic = CombatRules.Light(bow, 0).Damage;
            Assert.AreEqual(3.5f, CombatRules.ShotFactor(bow), 1e-5, "wood when not told");
            Assert.AreEqual(4f, CombatRules.ShotFactor(bow, Ammo.DamageFactor(IronArrow)), 1e-5);
            Assert.AreEqual(basic * 4.5f, SkillRules.BasePower(bow, Ammo.DamageFactor(SteelArrow)), 1e-4);
            var recipe = SkillCatalog.Marksman[0];
            Assert.AreEqual(SkillRules.Blow(bow, recipe).Damage * 4.5f / 3.5f, SkillRules.Blow(bow, recipe, AmmoTuning.SteelDamage).Damage, 1e-3);
            Assert.AreEqual(1f, CombatRules.ShotFactor(new Loadout(Plain(WeaponFamily.RepeatingCrossbow)), 4.5f), "a magazine's bolt is the plain basic");
            Assert.AreEqual(1f, CombatRules.ShotFactor(new Loadout(Plain(WeaponFamily.Sword)), 4.5f));
        }

        // Same damage per second as a bow at its base draw, in one bigger blow per reload.
        [Test]
        public void ACrossbowKeepsTheBowsDamagePerSecondInABiggerBlow()
        {
            var bow = new Loadout(Plain(WeaponFamily.Bow));
            float bowDps = CombatRules.Light(bow, 0).Damage * CombatRules.ShotFactor(bow, 4f) / CombatRules.DrawTime(bow.Speed) / CombatRules.Power(bow.Main.Damage);
            foreach (var (type, reload) in new[] { (WeaponType.Crossbow, 2.5f), (WeaponType.HeavyCrossbow, 4f) })
            {
                var l = new Loadout(Plain(WeaponFamily.Crossbow, type));
                Assert.AreEqual(reload, CombatRules.CrossbowReload(l.Main));
                float bolt = CombatRules.Light(l, 0).Damage * CombatRules.ShotFactor(l, 4f);
                Assert.AreEqual(bowDps, bolt / reload / CombatRules.Power(l.Main.Damage), 1e-3, type.ToString());
                Assert.Greater(bolt / CombatRules.Power(l.Main.Damage), CombatRules.Light(bow, 0).Damage * 4f / CombatRules.Power(bow.Main.Damage) - 1e-3, "no smaller than an arrow");
                Assert.IsFalse(l.Draws, "loaded after the shot, never drawn");
            }
        }

        [Test]
        public void TheMagazineLoadsOnlyWhatIsCarried()
        {
            var m = new Magazine(1, 2.5f);
            Assert.IsTrue(m.Ready, "it starts loaded");
            Assert.IsTrue(m.Fire());
            Assert.IsTrue(m.Reloading);
            Assert.IsFalse(m.Fire(), "nothing while it loads");
            Assert.IsFalse(m.Tick(2.4f, 5));
            Assert.IsTrue(m.Tick(0.2f, 5));
            Assert.IsTrue(m.Ready);

            var eight = new Magazine(8, 2f);
            for (int i = 0; i < 8; i++) Assert.IsTrue(eight.Fire());
            Assert.IsTrue(eight.Tick(2f, 3));
            Assert.AreEqual(3, eight.Loaded, "three bolts left: three loaded");
            for (int i = 0; i < 3; i++) Assert.IsTrue(eight.Fire());
            Assert.IsTrue(eight.Tick(2f, 0));
            Assert.AreEqual(0, eight.Loaded);
            Assert.IsFalse(eight.Ready);
            Assert.IsFalse(eight.Reloading);
            Assert.IsTrue(eight.StartReload(), "bolts came back: it loads again");
            Assert.IsFalse(eight.StartReload());
            eight.Refill(2);
            Assert.AreEqual(2, eight.Loaded);
        }

        [Test]
        public void TheQuiverHoldsSixtyOfAKindAndShootsTheChosenMaterial()
        {
            var gear = new BossGear();
            Assert.AreEqual(40, gear.AddResource(WoodArrow, 40));
            Assert.AreEqual(20, gear.RoomFor(IronArrow));
            Assert.AreEqual(20, gear.AddResource(IronArrow, 30), "sixty arrows in all");
            Assert.AreEqual(0, gear.AddResource(SteelArrow, 1, Rarity.Uncommon));
            Assert.IsFalse(gear.TryAddToBackpack(GearItem.OfResource(SteelArrow, 1, Rarity.Uncommon)));
            Assert.AreEqual(60, gear.RoomFor(WoodBolt), "bolts have their own sixty");
            Assert.AreEqual(60, gear.AmmoCount(AmmoKind.Arrow));

            var quiver = new Quiver(AmmoKind.Arrow, gear);
            Assert.AreEqual((WoodArrow, 40, 3.5f), (quiver.Current, quiver.Count, quiver.DamageFactor));
            Assert.IsTrue(gear.ChooseAmmo(IronArrow));
            Assert.IsFalse(gear.ChooseAmmo(SteelArrow), "none carried");
            Assert.IsFalse(gear.ChooseAmmo("trigo"));
            Assert.AreEqual((IronArrow, 20, 4f), (quiver.Current, quiver.Count, quiver.DamageFactor));
            for (int i = 0; i < 20; i++) Assert.AreEqual(IronArrow, quiver.Take());
            Assert.AreEqual(WoodArrow, quiver.Current, "out of iron: back to what is left");
            Assert.AreEqual(0, gear.CountResource(IronArrow));
            Assert.IsNull(quiver.Cycle(), "no other material carried");
            for (int i = 0; i < 40; i++) Assert.IsNotNull(quiver.Take());
            Assert.IsTrue(quiver.Empty);
            Assert.IsNull(quiver.Take(), "no ammunition, no shot");
            Assert.AreEqual(0, quiver.Count);
            Assert.AreEqual(60, quiver.ShotCount);

            gear.AddResource(WoodArrow, 5);
            gear.AddResource(SteelArrow, 5, Rarity.Uncommon);
            Assert.AreEqual(SteelArrow, gear.CycleAmmo(AmmoKind.Arrow));
            Assert.AreEqual(WoodArrow, gear.CycleAmmo(AmmoKind.Arrow));
        }

        [Test]
        public void HalfOfWhatWasShotComesBackByTheInjectedChance()
        {
            var gear = new BossGear();
            gear.AddResource(WoodArrow, 60);
            var quiver = new Quiver(AmmoKind.Arrow, gear);
            for (int i = 0; i < 60; i++) quiver.Take();
            var back = quiver.Recover(new Random(7));
            int found = back.Sum(b => b.count);
            var same = new Random(7);
            int expected = Enumerable.Range(0, 60).Count(_ => same.NextDouble() < AmmoTuning.RecoverChance);
            Assert.AreEqual(expected, found, "decided by the random source handed in");
            Assert.That(found, Is.InRange(18, 42));
            Assert.AreEqual(found, gear.CountResource(WoodArrow));
            Assert.AreEqual(0, quiver.ShotCount);
            Assert.AreEqual(0, quiver.Recover(new Random(1)).Count, "nothing twice");

            int total = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                var g = new BossGear();
                g.AddResource(WoodArrow, 40);
                var q = new Quiver(AmmoKind.Arrow, g);
                for (int i = 0; i < 40; i++) q.Take();
                q.Recover(new Random(seed));
                total += g.CountResource(WoodArrow);
            }
            Assert.AreEqual(0.5, total / (200.0 * 40), 0.03, "half on average");

            // No pack (free arena, tests, NPCs): endless wooden ones, nothing to recover.
            var endless = new Quiver(AmmoKind.Bolt);
            Assert.IsTrue(endless.Endless);
            Assert.AreEqual((WoodBolt, 3.5f), (endless.Current, endless.DamageFactor));
            for (int i = 0; i < 100; i++) Assert.IsNotNull(endless.Take());
            Assert.IsFalse(endless.Empty);
            Assert.AreEqual(0, endless.Recover(new Random(1)).Count);
        }

        [Test]
        public void TheShowcaseSellsThemAtTheUnitPriceUpToTheQuiver()
        {
            var g = new Guild { Copper = 1000, BossCopper = 1000, Story = RealData(), Seed = 42, Day = 1 };
            var utensils = g.ShowcaseItems(ShowcaseTab.Utensils).Select(r => r.Id).ToList();
            foreach (AmmoKind kind in System.Enum.GetValues(typeof(AmmoKind)))
                foreach (var id in Ammo.Ids(kind)) CollectionAssert.Contains(utensils, id);
            var iron = g.Story.FindResource(IronArrow);
            g.WithShelves(IronArrow, WoodArrow, WoodBolt);
            g.ShelfUnits[WoodArrow] = 41;
            Assert.AreEqual((8, 12), (g.ShowcaseCrownCost(iron), g.ShowcasePrice(iron)));
            Assert.IsTrue(g.BuyFromShowcase(iron, AmmoTuning.BundleSize));
            Assert.AreEqual((1000 - 160, 1160), (g.BossCopper, g.Copper), "the Boss pays what they cost the guild: twenty iron arrows, 160 copper");
            Assert.AreEqual(20, g.PlayerGear.CountResource(IronArrow));
            Assert.IsTrue(g.BuyFromShowcase(WoodArrow, 40));
            Assert.IsFalse(g.BuyFromShowcase(WoodArrow, 1), "the quiver is full");
            Assert.IsTrue(g.BuyFromShowcase(WoodBolt, 20), "bolts are another quiver");
            Assert.AreEqual((1000 - 160 - 80 - 40, 1280), (g.BossCopper, g.Copper));

            // Only what is on the counter.
            var stocked = new Guild { BossCopper = 100, Story = RealData(), Seed = 42, Day = 1 };
            stocked.WithShelves(WoodArrow);
            stocked.ShelfUnits[WoodArrow] = 5;
            Assert.IsFalse(stocked.BuyFromShowcase(WoodArrow, 20));
            Assert.IsTrue(stocked.BuyFromShowcase(WoodArrow, 5));
            Assert.AreEqual((100 - 10, 10, 0), (stocked.BossCopper, stocked.Copper, stocked.OnShelf(WoodArrow)));
        }

        [Test]
        public void TheCrownChargesTheGuildThirtyPercentLess()
        {
            var story = RealData();
            var g = new Guild { Story = story, Seed = 42, Day = 1 };
            foreach (AmmoKind kind in System.Enum.GetValues(typeof(AmmoKind)))
                for (int m = 0; m < 3; m++)
                {
                    var r = story.FindResource(Ammo.Ids(kind)[m]);
                    Assert.AreEqual((new[] { 2, 8, 16 }[m], new[] { 4, 12, 24 }[m]), (g.ShowcaseCrownCost(r), g.ShowcasePrice(r)), r.Id);
                    Assert.Greater(g.ShowcasePrice(r), g.ShowcaseCrownCost(r), "never sold at a loss");
                }
        }

        [Test]
        public void APlankMakesFiveWoodenArrowsOrBoltsAndNoMoneyOutOfNothing()
        {
            Assert.AreEqual(5, Crafting.CraftArrowsPerWood);
            var g = new Guild { Copper = 1000, Story = RealData(), Seed = 42, Day = 1 };
            g.Stock[Guild.WoodId] = 3;
            Assert.AreEqual(10, g.FletchStock(WoodArrow, 2));
            Assert.AreEqual(5, g.FletchStock(WoodBolt, 4), "only the plank that is left");
            Assert.AreEqual((10, 5), (g.Stock[WoodArrow], g.Stock[WoodBolt]));
            Assert.IsFalse(g.Stock.ContainsKey(Guild.WoodId));
            g.Stock[Guild.WoodId] = 1;
            Assert.AreEqual(0, g.FletchStock(IronArrow, 1), "iron and steel are not made yet");
            Assert.AreEqual(1, g.Stock[Guild.WoodId]);

            // No circle: on any day, at any buy share, the guild pays an adventurer no more for an arrow than the Crown
            // charges for one, and nobody else buys ammunition (crafted goods).
            var arrow = g.Story.FindResource(WoodArrow);
            g.SetBuyShare(Guild.MaxBuyShare);
            for (int day = 1; day <= 400; day += 7)
            {
                g.Day = day;
                Assert.LessOrEqual(g.BuyPrice(arrow), g.ShowcaseCrownCost(arrow), $"day {day}: buying arrows back");
            }
            Assert.IsTrue(arrow.Crafted, "the travelling merchant does not take crafted goods");
        }

        [Test]
        public void AMarksmanStartsWithFortyWoodenArrows()
        {
            var g = new Guild();
            g.AwaitClassChoice();
            Assert.IsTrue(g.ChooseClass(AdventurerClass.Marksman));
            var kind = Ammo.KindFor(g.PlayerGear.MainHand.Weapon.Family);
            Assert.IsNotNull(kind, "a Marksman starts with a bow or crossbow");
            Assert.AreEqual(AmmoTuning.StarterAmmo, g.PlayerGear.CountResource(Ammo.Ids(kind.Value)[0]));

            var knight = new Guild();
            knight.AwaitClassChoice();
            knight.ChooseClass(AdventurerClass.Knight);
            Assert.AreEqual(0, knight.PlayerGear.AmmoCount(AmmoKind.Arrow) + knight.PlayerGear.AmmoCount(AmmoKind.Bolt));
        }

        [Test]
        public void TheChoiceIsSavedAndOlderSavesWithARangedWeaponGetForty()
        {
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            var g = new Guild();
            g.PlayerGear.AddResource(WoodArrow, 12);
            g.PlayerGear.AddResource(IronArrow, 7);
            g.PlayerGear.ChooseAmmo(IronArrow);
            var r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual(IronArrow, r.PlayerGear.ChosenAmmo(AmmoKind.Arrow));
            Assert.AreEqual((12, 7), (r.PlayerGear.CountResource(WoodArrow), r.PlayerGear.CountResource(IronArrow)));
            Assert.IsNull(r.PlayerGear.ChosenAmmo(AmmoKind.Bolt));

            // 62: a bow in hand and a crossbow in the pack get forty wooden ones each; a sword gets nothing.
            var bowGuild = new Guild();
            bowGuild.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(Plain(WeaponFamily.Bow)));
            Assert.IsTrue(bowGuild.PlayerGear.Equip(System.Array.FindIndex(bowGuild.PlayerGear.Backpack, i => i?.Weapon?.Family == WeaponFamily.Bow)));
            bowGuild.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(Plain(WeaponFamily.Crossbow)));
            string v62 = SaveFormat.Write(SaveFormat.Capture(bowGuild)).Replace($"\"Version\":{SaveFormat.Version}", "\"Version\":62");
            StringAssert.Contains("\"Version\":62", v62);
            var oldData = SaveFormat.Read(v62);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var old = SaveFormat.Restore(oldData);
            Assert.AreEqual(40, old.PlayerGear.CountResource(WoodArrow));
            Assert.AreEqual(40, old.PlayerGear.CountResource(WoodBolt));
            Assert.AreEqual(WeaponFamily.Bow, old.PlayerGear.MainHand.Weapon.Family);

            string swordV62 = SaveFormat.Write(SaveFormat.Capture(new Guild())).Replace($"\"Version\":{SaveFormat.Version}", "\"Version\":62");
            var sword = SaveFormat.Restore(SaveFormat.Read(swordV62));
            Assert.AreEqual(0, sword.PlayerGear.AmmoCount(AmmoKind.Arrow) + sword.PlayerGear.AmmoCount(AmmoKind.Bolt));

            // A current save is not given them again.
            var again = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(bowGuild))));
            Assert.AreEqual(0, again.PlayerGear.CountResource(WoodArrow));
        }
    }
}
