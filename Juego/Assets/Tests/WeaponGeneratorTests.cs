using System;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class WeaponGeneratorTests
    {
        [Test]
        public void CurrencyShowsGoldSilverAndCopper()
        {
            Assert.AreEqual("0c", Currency.Format(0));
            Assert.AreEqual("5c", Currency.Format(5));
            Assert.AreEqual("5p", Currency.Format(500));
            Assert.AreEqual("1o 23p 45c", Currency.Format(12345));
            Assert.AreEqual("2o 7c", Currency.Format(20007));
            Assert.AreEqual("-1p 50c", Currency.Format(-150));
        }

        static void AssertSameNameParts(Weapon a, Weapon b)
        {
            Assert.AreEqual(a.Type, b.Type);
            Assert.AreEqual(a.Material, b.Material);
            Assert.AreEqual(a.NameEffect, b.NameEffect);
            Assert.AreEqual(a.ProperName, b.ProperName);
        }

        [Test]
        public void SameSeedGivesTheSameSword()
        {
            var a = WeaponGenerator.Generate(WeaponFamily.Sword, 1234);
            var b = WeaponGenerator.Generate(WeaponFamily.Sword, 1234);
            AssertSameNameParts(a, b);
            Assert.AreEqual(a.Damage, b.Damage);
            Assert.AreEqual(a.EstimatedValue, b.EstimatedValue);
            Assert.AreEqual(a.Length, b.Length);
        }

        [Test]
        public void RarityDefinesEffectsAndSkills()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var common = WeaponGenerator.Generate(WeaponFamily.Sword, seed, null, Rarity.Common);
                Assert.IsEmpty(common.Effects);
                Assert.IsNull(common.Passive);
                Assert.IsNull(common.Active);
                Assert.IsNull(common.NameEffect);
                Assert.IsNull(common.ProperName);

                var mythic = WeaponGenerator.Generate(WeaponFamily.Sword, seed, null, Rarity.Mythic);
                Assert.AreEqual(5, mythic.Effects.Count);
                Assert.AreEqual(5, mythic.Effects.Select(e => e.type).Distinct().Count());
                Assert.IsNotNull(mythic.Passive);
                Assert.IsNotNull(mythic.Active);
                Assert.AreEqual(mythic.Effects[0].type, mythic.NameEffect);
                Assert.IsNotNull(mythic.ProperName);
                Assert.Greater(mythic.EstimatedValue, common.EstimatedValue);
            }
        }

        [Test]
        public void BlueprintFixesShapeAndEffectsButNotValues()
        {
            var original = WeaponGenerator.Generate(WeaponFamily.Sword, 77, 1, Rarity.Epic);
            bool someValueDiffers = false;
            for (int values = 2; values < 20; values++)
            {
                var forged = WeaponGenerator.Generate(WeaponFamily.Sword, 77, values, Rarity.Epic);
                AssertSameNameParts(original, forged);
                Assert.AreEqual(original.Length, forged.Length);
                Assert.AreEqual(original.Effects.Select(e => e.type), forged.Effects.Select(e => e.type));
                someValueDiffers |= original.Damage != forged.Damage
                    || !original.Effects.SequenceEqual(forged.Effects);
            }
            Assert.IsTrue(someValueDiffers);
        }

        // Values recorded from the sword-only generator (commit 3236645) before it became the weapon generator:
        // swords saved before then must come back identical.
        [Test]
        public void SwordsGenerateExactlyAsBeforeWeaponFamilies()
        {
            string Print(Weapon s) => FormattableString.Invariant(
                $"{s.Rarity} m{s.Material} {s.Type} L{s.Length:G9} W{s.Width:G9} C{s.Curve:G9} T{s.Tip:G9} G{s.HeadSize:G9} Gr{s.GripLength:G9} P{s.PommelSize:G9} gs{s.HeadShape} ps{s.PommelShape} D{s.Damage} V{s.EstimatedValue} eff[{string.Join(",", s.Effects)}] pa{s.Passive} ac{s.Active} {s.ProperName}");
            var expected = new[]
            {
                "Common m1 Sword L0.787282646 W0.116271622 C0 T0.387194574 G0.311598361 Gr0.186451167 P0.049318742 gs0 ps1 D15 V75 eff[] pa ac ",
                "Mythic m4 Sword L0.920309603 W0.104012288 C0 T0.258195639 G0.220816761 Gr0.216070354 P0.0330379941 gs1 ps0 D94 V21120 eff[(1, 24),(3, 18),(7, 36),(5, 54),(4, 48)] pa2 ac2 Fendris",
                "Legendary m4 Sword L1.03108811 W0.119528674 C0 T0.362253964 G0.231278554 Gr0.155031383 P0.0451120697 gs2 ps0 D88 V10700 eff[(4, 25),(3, 40),(5, 45),(7, 20)] pa0 ac Astgath",
                "Uncommon m0 ShortSword L0.612966478 W0.0865934938 C0.0841370523 T0.331102103 G0.252584547 Gr0.162155584 P0.0528375171 gs0 ps0 D14 V380 eff[(4, 12)] pa ac ",
                "Rare m3 Saber L1.00757718 W0.0788353011 C0.0570818856 T0.324563473 G0.239783093 Gr0.183069155 P0.0524612628 gs0 ps1 D50 V2460 eff[(3, 27),(4, 30)] pa ac ",
                "Epic m4 Greatsword L1.1912204 W0.0890712813 C0.122655027 T0.376506776 G0.238435566 Gr0.338428468 P0.0382111333 gs0 ps1 D80 V7260 eff[(5, 32),(3, 36),(7, 36)] pa3 ac ",
            };
            var actual = new[]
            {
                Print(WeaponGenerator.Generate(WeaponFamily.Sword, 1234)),
                Print(WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Mythic)),
                Print(WeaponGenerator.Generate(WeaponFamily.Sword, 77, 3, Rarity.Legendary)),
                Print(WeaponGenerator.Generate(WeaponFamily.Sword, 42, 7)),
                Print(WeaponGenerator.Generate(WeaponFamily.Sword, 4, null, Rarity.Rare)),
                Print(WeaponGenerator.Generate(WeaponFamily.Sword, 0, null, Rarity.Epic)),
            };

            // And a fingerprint of the first 2000 natural swords.
            long damage = 0, value = 0, rest = 0;
            double shape = 0;
            var types = new int[4];
            for (int seed = 0; seed < 2000; seed++)
            {
                var s = WeaponGenerator.Generate(WeaponFamily.Sword, seed);
                damage += s.Damage;
                value += s.EstimatedValue;
                shape += s.Length + s.Curve + s.Tip + s.HeadSize + s.GripLength + s.PommelSize;
                types[(int)s.Type]++;
                foreach (var e in s.Effects) rest += e.type * 31 + e.value;
                rest += (s.Passive ?? 9) * 7 + (s.Active ?? 9) * 13 + s.HeadShape + 3 * s.PommelShape + s.Material * 5 + (int)s.Rarity * 11 + (s.ProperName?.Length ?? 0);
            }
            CollectionAssert.AreEqual(expected, actual);
            Assert.AreEqual((40209L, 1637710L, 542016L), (damage, value, rest));
            Assert.AreEqual(3558.9930452927947, shape);
            CollectionAssert.AreEqual(new[] { 554, 667, 203, 576 }, types);
        }

        [Test]
        public void HighRaritiesAreRare()
        {
            var count = new int[6];
            for (int seed = 0; seed < 5000; seed++) count[(int)WeaponGenerator.Generate(WeaponFamily.Sword, seed).Rarity]++;
            Assert.Greater(count[0], count[1]);
            Assert.Greater(count[1], count[2]);
            Assert.Greater(count[2], count[3]);
            Assert.Greater(count[3], count[4]);
        }

        static readonly WeaponFamily[] Families = (WeaponFamily[])Enum.GetValues(typeof(WeaponFamily));

        // Everything the generator decides, shape included.
        static string Fingerprint(Weapon w) =>
            FormattableString.Invariant($"{w.Family} {w.Type} {w.Rarity} {w.Material} {w.Length:G9} {w.Width:G9} {w.Curve:G9} {w.Tip:G9} {w.HeadSize:G9} {w.GripLength:G9} {w.PommelSize:G9} ")
            + FormattableString.Invariant($"{w.HeadShape} {w.PommelShape} {w.Detail} {w.Damage} {w.EstimatedValue} [{string.Join(",", w.Effects)}] {w.Passive} {w.Active} {w.ProperName}");

        [Test]
        public void EveryFamilyIsDeterministicAndOnlyMakesItsOwnTypes()
        {
            foreach (var family in Families)
            {
                var types = new System.Collections.Generic.HashSet<WeaponType>();
                for (int seed = 0; seed < 300; seed++)
                {
                    var w = WeaponGenerator.Generate(family, seed);
                    Assert.AreEqual(Fingerprint(w), Fingerprint(WeaponGenerator.Generate(family, seed)), $"{family} {seed}");
                    Assert.AreEqual(family, w.Family);
                    Assert.AreEqual(family, w.Traits.Family, $"{family} made a {w.Type}");
                    Assert.Greater(w.Length, 0, $"{family} {seed}");
                    types.Add(w.Type);
                }
                // A blueprint fixes the shape whatever the value seed.
                var original = WeaponGenerator.Generate(family, 77, 1, Rarity.Epic);
                var forged = WeaponGenerator.Generate(family, 77, 2, Rarity.Epic);
                AssertSameNameParts(original, forged);
                Assert.AreEqual((original.Length, original.HeadShape, original.Detail), (forged.Length, forged.HeadShape, forged.Detail));
                Assert.AreEqual(original.Effects.Select(e => e.type), forged.Effects.Select(e => e.type));
                TestContext.WriteLine($"{family}: {string.Join(", ", types)}");
            }
            // Every type is reachable from its family and has its traits.
            Assert.AreEqual(Enum.GetValues(typeof(WeaponType)).Length, WeaponTraits.TypeCount);
            var reached = Families.SelectMany(f => Enumerable.Range(0, 300).Select(seed => WeaponGenerator.Generate(f, seed).Type)).Distinct().Count();
            Assert.AreEqual(WeaponTraits.TypeCount, reached, "some weapon type never comes out of its family");
        }

        [Test]
        public void RarityRulesAreSharedByEveryFamily()
        {
            var swordDamage = Enumerable.Range(0, 2000).Average(seed => WeaponGenerator.Generate(WeaponFamily.Sword, seed).Damage);
            foreach (var family in Families)
            {
                for (int seed = 0; seed < 40; seed++)
                {
                    // Rarity and material are rolled first, the same for every family.
                    var sword = WeaponGenerator.Generate(WeaponFamily.Sword, seed);
                    var w = WeaponGenerator.Generate(family, seed);
                    Assert.AreEqual((sword.Rarity, sword.Material), (w.Rarity, w.Material), $"{family} {seed}");
                    Assert.AreEqual((int)w.Rarity, w.Effects.Count);

                    var common = WeaponGenerator.Generate(family, seed, null, Rarity.Common);
                    Assert.IsEmpty(common.Effects);
                    Assert.IsNull(common.Passive);
                    Assert.IsNull(common.Active);
                    Assert.IsNull(common.ProperName);

                    var mythic = WeaponGenerator.Generate(family, seed, null, Rarity.Mythic);
                    Assert.AreEqual(5, mythic.Effects.Select(e => e.type).Distinct().Count());
                    Assert.IsNotNull(mythic.Passive);
                    Assert.IsNotNull(mythic.Active);
                    Assert.IsNotNull(mythic.ProperName);
                    Assert.Greater(mythic.EstimatedValue, common.EstimatedValue);
                }
                // Damage, and so value, is spread as the swords' are: the economy does not depend on which family drops.
                var damage = Enumerable.Range(0, 2000).Average(seed => WeaponGenerator.Generate(family, seed).Damage);
                Assert.AreEqual(swordDamage, damage, swordDamage * 0.06, family.ToString());
            }
        }

        [Test]
        public void EveryClassHasWeaponsForItsMainHand()
        {
            var used = new System.Collections.Generic.HashSet<WeaponFamily>();
            foreach (AdventurerClass c in Enum.GetValues(typeof(AdventurerClass)))
            {
                var families = ClassWeapons.Of(c);
                Assert.IsNotEmpty(families, c.ToString());
                used.UnionWith(families);
                foreach (var f in Families) Assert.AreEqual(families.Contains(f), ClassWeapons.CanWield(c, f));
                bool mainHand = families.Any(f => Enumerable.Range(0, 100).Any(seed => WeaponGenerator.Generate(f, seed).Hands != Handedness.OffHandOnly));
                Assert.IsTrue(mainHand, $"{c} has nothing to hold in the main hand");
            }
            CollectionAssert.AreEquivalent(Families, used, "a family no class can wield");
        }

        [Test]
        public void HandsHoldOneTwoHandedOrTwoOneHanded()
        {
            Weapon Of(WeaponType t) => new Weapon { Type = t };
            var dagger = Of(WeaponType.Dagger);
            var sword = Of(WeaponType.Sword);
            var greatsword = Of(WeaponType.Greatsword);
            var shield = Of(WeaponType.Shield);
            Assert.IsTrue(Adventurer.CanHold(sword, dagger), "two one-handed, of different families");
            Assert.IsTrue(Adventurer.CanHold(dagger, sword));
            Assert.IsTrue(Adventurer.CanHold(dagger, Of(WeaponType.Dagger)));
            Assert.IsTrue(Adventurer.CanHold(sword, shield));
            Assert.IsTrue(Adventurer.CanHold(null, shield));
            Assert.IsTrue(Adventurer.CanHold(greatsword, null));
            Assert.IsTrue(Adventurer.CanHold(null, null));
            Assert.IsFalse(Adventurer.CanHold(greatsword, dagger), "two-handed takes both hands");
            Assert.IsFalse(Adventurer.CanHold(sword, greatsword));
            Assert.IsFalse(Adventurer.CanHold(shield, sword), "a shield only goes in the off hand");
            Assert.IsFalse(Adventurer.CanHold(shield, null));
            foreach (var t in new[] { WeaponType.ShortBow, WeaponType.LongBow, WeaponType.Crossbow, WeaponType.Staff, WeaponType.Crook, WeaponType.Knuckles })
                Assert.AreEqual(Handedness.TwoHanded, Of(t).Hands, t.ToString());
            foreach (var t in new[] { WeaponType.Buckler, WeaponType.Shield, WeaponType.TowerShield, WeaponType.Skull, WeaponType.Reliquary })
                Assert.AreEqual(Handedness.OffHandOnly, Of(t).Hands, t.ToString());

            var a = new Adventurer("Ana");
            Assert.Throws<ArgumentException>(() => a.Equip(greatsword, dagger));
            a.Equip(sword, dagger);
            Assert.AreEqual((sword, dagger), (a.MainHand, a.OffHand));
        }
    }
}
