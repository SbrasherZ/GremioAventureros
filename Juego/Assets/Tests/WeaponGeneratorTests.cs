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

        // Re-recorded for the metal ranges (docs/borradores/estadisticas_y_danio.md section 3.7): Material now equals the rarity and Damage,
        // EstimatedValue and their sums changed on purpose; shape, effects, passive, active and name are unchanged and still pinned here.
        // Values recorded from the sword-only generator (commit 3236645) before it became the weapon generator:
        // swords saved before then must come back identical.
#if UNITY_5_3_OR_NEWER // compares the last bit of a float, which Unity's Mono rounds in its own way
        [Test]
        public void SwordsGenerateExactlyAsBeforeWeaponFamilies()
        {
            string Print(Weapon s) => FormattableString.Invariant(
                $"{s.Rarity} m{s.Material} {s.Type} L{s.Length:G9} W{s.Width:G9} C{s.Curve:G9} T{s.Tip:G9} G{s.HeadSize:G9} Gr{s.GripLength:G9} P{s.PommelSize:G9} gs{s.HeadShape} ps{s.PommelShape} D{s.Damage} V{s.EstimatedValue} eff[{string.Join(",", s.Effects)}] pa{s.Passive} ac{s.Active} {s.ProperName}");
            var expected = new[]
            {
                "Common m0 Sword L0.787282646 W0.116271622 C0 T0.387194574 G0.311598361 Gr0.186451167 P0.049318742 gs0 ps1 D11 V55 eff[] pa ac ",
                "Mythic m5 Sword L0.920309603 W0.104012288 C0 T0.258195639 G0.220816761 Gr0.216070354 P0.0330379941 gs1 ps0 D53 V19890 eff[(1, 24),(3, 18),(7, 36),(5, 54),(4, 48)] pa2 ac2 Fendris",
                "Legendary m4 Sword L1.03108811 W0.119528674 C0 T0.362253964 G0.231278554 Gr0.155031383 P0.0451120697 gs2 ps0 D43 V9575 eff[(4, 25),(3, 40),(5, 45),(7, 20)] pa0 ac Astgath",
                "Uncommon m1 ShortSword L0.612966478 W0.0865934938 C0.0841370523 T0.331102103 G0.252584547 Gr0.162155584 P0.0528375171 gs0 ps0 D20 V440 eff[(4, 12)] pa ac ",
                "Rare m2 Saber L1.00757718 W0.0788353011 C0.0570818856 T0.324563473 G0.239783093 Gr0.183069155 P0.0524612628 gs0 ps1 D25 V2085 eff[(3, 27),(4, 30)] pa ac ",
                "Epic m3 Greatsword L1.1912204 W0.0890712813 C0.122655027 T0.376506776 G0.238435566 Gr0.338428468 P0.0382111333 gs0 ps1 D33 V6320 eff[(5, 32),(3, 36),(7, 36)] pa3 ac ",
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
            Assert.AreEqual((28656L, 1493430L, 540036L), (damage, value, rest));
            Assert.AreEqual(3558.9930452927947, shape);
            CollectionAssert.AreEqual(new[] { 554, 667, 203, 576 }, types);
        }
#endif

        // A hash of everything the generator decides for 300 natural seeds and 20 forged ones of a family (floats to 4 decimals).
        static int FamilyPrint(WeaponFamily f)
        {
            string Print(Weapon w) => FormattableString.Invariant($"{w.Family} {w.Type} {w.Rarity} {w.Material} {w.Length:F4} {w.Width:F4} {w.Curve:F4} {w.Tip:F4} {w.HeadSize:F4} {w.GripLength:F4} {w.PommelSize:F4} ")
                + FormattableString.Invariant($"{w.HeadShape} {w.PommelShape} {w.Detail} {w.Damage} {w.EstimatedValue} [{string.Join(",", w.Effects)}] {w.Passive} {w.Active} {w.ProperName}");
            var all = string.Join("|", Enumerable.Range(0, 300).Select(s => Print(WeaponGenerator.Generate(f, s)))
                .Concat(Enumerable.Range(0, 20).Select(s => Print(WeaponGenerator.Generate(f, s * 7919, s + 1, (Rarity)(s % 6))))));
            return SaveFormat.StableHash(all);
        }

        // Re-recorded in Unity on 2026-11-22 for the metal damage ranges (Material = rarity, new Damage and EstimatedValue), and the dark focus
        // family again for the retired skull (it always comes out a totem now). Shape, effects and names are unchanged.
        // Pins every family that existed before the repeating crossbow, grimoire and orb were added as families of their own, so
        // older weapons (saved by family and seeds) keep coming out exactly the same. Recorded in Unity when they were added; the
        // generator of commit b44602e and this one were checked to print the same for these families outside Unity first.
#if UNITY_5_3_OR_NEWER // compares the last bit of a float, which Unity's Mono rounds in its own way
        [Test]
        public void OlderFamiliesGenerateExactlyAsBeforeTheNewFamilies()
        {
            var expected = new[]
            {
                1763426994, 1921057831, 1990913568, 96040830, 1349062904, 300921333, 2125180949, 2139606724,
                1631194090, 290369408, 1682068603, 1644389040, 1756733238, 194682471, 544540591,
            };
            var actual = Enumerable.Range(0, expected.Length).Select(f => FamilyPrint((WeaponFamily)f)).ToArray();
            CollectionAssert.AreEqual(expected, actual, string.Join(", ", actual));
            Assert.AreEqual(15, (int)WeaponFamily.RepeatingCrossbow, "new families are appended");
            Assert.AreEqual((int)WeaponType.Claws + 1, (int)WeaponType.RepeatingCrossbow, "new types are appended");
        }
#endif

        [Test]
        public void TheNewTypesAreDeterministicAndCarryTheirTraits()
        {
            foreach (var (family, type) in new[] { (WeaponFamily.RepeatingCrossbow, WeaponType.RepeatingCrossbow), (WeaponFamily.Grimoire, WeaponType.Grimoire), (WeaponFamily.Orb, WeaponType.Orb) })
            {
                Assert.AreEqual(FamilyPrint(family), FamilyPrint(family), family.ToString());
                var shapes = new System.Collections.Generic.HashSet<(int, int, int)>();
                for (int seed = 0; seed < 100; seed++)
                {
                    var w = WeaponGenerator.Generate(family, seed);
                    Assert.AreEqual(type, w.Type);
                    shapes.Add((w.HeadShape, w.PommelShape, w.Detail));
                }
                Assert.GreaterOrEqual(shapes.Count, 6, $"{family}: its shape variants all come up");
            }
            var bow = WeaponTraits.Of(WeaponType.ShortBow);
            var crossbow = WeaponTraits.Of(WeaponType.Crossbow);
            var repeater = WeaponTraits.Of(WeaponType.RepeatingCrossbow);
            Assert.AreEqual(Handedness.TwoHanded, repeater.Hands);
            Assert.Less(repeater.Power, 1, "a light bolt");
            Assert.Greater(repeater.Speed, Math.Max(bow.Speed, crossbow.Speed), "the fastest to shoot");
            Assert.Less(repeater.Reach, crossbow.Reach, "shorter range than the crossbow");
            Assert.Greater(repeater.Magazine, 1);
            Assert.Greater(repeater.Reload, 0);

            var wand = WeaponTraits.Of(WeaponType.Wand);
            var grimoire = WeaponTraits.Of(WeaponType.Grimoire);
            Assert.AreEqual((Handedness.OneHanded, DamageKind.Magic, Stat.Intelligence), (grimoire.Hands, grimoire.Damage, grimoire.Stat));
            Assert.Less(grimoire.Speed, wand.Speed, "slow");
            Assert.Greater(grimoire.Power, 1, "strong");
            Assert.Greater(grimoire.Area, 0, "it bursts");

            var orb = WeaponTraits.Of(WeaponType.Orb);
            Assert.AreEqual(Handedness.OffHandOnly, orb.Hands);
            Assert.AreEqual(0, orb.Power, "it does not attack");
            Assert.Greater(orb.FocusBoost, 0);
            Assert.Greater(orb.Recovery, 0);

            // Every older type keeps plain traits: full power, no magazine, no area, no focus.
            for (int t = 0; t <= (int)WeaponType.Claws; t++)
            {
                var o = WeaponTraits.Of((WeaponType)t);
                Assert.AreEqual((1f, 0, 0f, 0f, 0f), (o.Power, o.Magazine, o.Area, o.FocusBoost, o.Recovery), ((WeaponType)t).ToString());
            }
        }

        [Test]
        public void TheNewFamiliesGoToTheirClasses()
        {
            Assert.IsTrue(ClassWeapons.CanWield(AdventurerClass.Marksman, WeaponFamily.RepeatingCrossbow));
            // The Warrior wields melee families and the shield; no magic, ranged or gauntlets.
            foreach (var f in new[] { WeaponFamily.Sword, WeaponFamily.Katana, WeaponFamily.Rapier, WeaponFamily.Dagger, WeaponFamily.Axe, WeaponFamily.Mace, WeaponFamily.Spear, WeaponFamily.Shield })
                Assert.IsTrue(ClassWeapons.CanWield(AdventurerClass.Warrior, f), f.ToString());
            foreach (var f in new[] { WeaponFamily.Bow, WeaponFamily.Crossbow, WeaponFamily.Gauntlets, WeaponFamily.Staff, WeaponFamily.Wand, WeaponFamily.DarkFocus, WeaponFamily.HolySymbol })
                Assert.IsFalse(ClassWeapons.CanWield(AdventurerClass.Warrior, f), f.ToString());
            foreach (var c in new[] { AdventurerClass.Sorcerer, AdventurerClass.Warlock })
            {
                Assert.IsTrue(ClassWeapons.CanWield(c, WeaponFamily.Grimoire), c.ToString());
                Assert.IsTrue(ClassWeapons.CanWield(c, WeaponFamily.Orb), c.ToString());
            }
            Assert.IsTrue(ClassWeapons.CanWield(AdventurerClass.Healer, WeaponFamily.Orb));
            Assert.IsFalse(ClassWeapons.CanWield(AdventurerClass.Healer, WeaponFamily.Grimoire));
            foreach (var c in new[] { AdventurerClass.Warrior, AdventurerClass.Knight, AdventurerClass.Brawler, AdventurerClass.Thief })
                foreach (var f in new[] { WeaponFamily.RepeatingCrossbow, WeaponFamily.Grimoire, WeaponFamily.Orb })
                    Assert.IsFalse(ClassWeapons.CanWield(c, f), $"{c} {f}");
            foreach (var c in new[] { AdventurerClass.Sorcerer, AdventurerClass.Warlock, AdventurerClass.Healer })
                Assert.IsFalse(ClassWeapons.CanWield(c, WeaponFamily.RepeatingCrossbow), c.ToString());
            Assert.IsFalse(ClassWeapons.CanWield(AdventurerClass.Marksman, WeaponFamily.Orb));
        }

        [Test]
        public void CasterHandsPairSensibly()
        {
            Weapon Of(WeaponType t) => new Weapon { Type = t };
            var (wand, grimoire, orb, staff, totem, sceptre, reliquary, dagger, mace, repeater) = (Of(WeaponType.Wand), Of(WeaponType.Grimoire), Of(WeaponType.Orb),
                Of(WeaponType.Staff), Of(WeaponType.Totem), Of(WeaponType.Sceptre), Of(WeaponType.Reliquary), Of(WeaponType.Dagger), Of(WeaponType.Mace), Of(WeaponType.RepeatingCrossbow));
            foreach (var (main, off) in new (Weapon, Weapon)[] { (wand, orb), (wand, grimoire), (grimoire, orb), (grimoire, wand), (grimoire, totem), (totem, orb), (sceptre, orb), (sceptre, reliquary), (dagger, orb), (mace, orb), (null, orb), (repeater, null) })
                Assert.IsTrue(Adventurer.CanHold(main, off), $"{main?.Type} + {off?.Type}");
            foreach (var (main, off) in new (Weapon, Weapon)[] { (orb, null), (orb, wand), (staff, orb), (repeater, orb), (repeater, wand), (wand, repeater) })
                Assert.IsFalse(Adventurer.CanHold(main, off), $"{main?.Type} + {off?.Type}");
        }

        // NPCs that find the new weapons keep only pairs their hands can hold, of their own class's families; casters do end up
        // holding an orb in the off hand, and marksmen a repeating crossbow.
        [Test]
        public void LootGivesCastersAndMarksmenValidPairsWithTheNewWeapons()
        {
            var rng = new Random(5);
            var seen = new System.Collections.Generic.HashSet<(AdventurerClass, WeaponType?, WeaponType?)>();
            foreach (var c in new[] { AdventurerClass.Sorcerer, AdventurerClass.Warlock, AdventurerClass.Healer, AdventurerClass.Marksman })
                for (int run = 0; run < 40; run++)
                {
                    var g = new Guild { Copper = 10_000_000 };
                    var a = new Adventurer("Ana", Rank.C) { Class = c };
                    var m = new Mission("Mazmorra", Rank.C, true, 100);
                    for (int i = 0; i < 12; i++)
                    {
                        g.DistributeLoot(a, m, rng);
                        Assert.IsTrue(Adventurer.CanHold(a.MainHand, a.OffHand), $"{c}: {a.MainHand?.Type} + {a.OffHand?.Type}");
                        Assert.IsTrue(a.MainHand == null || a.CanWield(a.MainHand), $"{c} holds {a.MainHand?.Type}");
                        Assert.IsTrue(a.OffHand == null || a.CanWield(a.OffHand), $"{c} holds {a.OffHand?.Type}");
                    }
                    seen.Add((c, a.MainHand?.Type, a.OffHand?.Type));
                }
            TestContext.WriteLine(string.Join("\n", seen));
            foreach (var c in new[] { AdventurerClass.Sorcerer, AdventurerClass.Warlock, AdventurerClass.Healer })
                Assert.IsTrue(seen.Any(s => s.Item1 == c && s.Item3 == WeaponType.Orb), $"no {c} kept an orb");
            Assert.IsTrue(seen.Any(s => s.Item1 == AdventurerClass.Marksman && s.Item2 == WeaponType.RepeatingCrossbow), "no marksman kept a repeating crossbow");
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
            // Every active (non-retired) type is reachable from its family and has its traits.
            var allTypes = (WeaponType[])Enum.GetValues(typeof(WeaponType));
            Assert.AreEqual(allTypes.Length, WeaponTraits.TypeCount);
            var activeTypes = allTypes.Where(t => !WeaponTraits.IsRetired(t)).ToArray();
            var reached = Families.SelectMany(f => Enumerable.Range(0, 300).Select(seed => WeaponGenerator.Generate(f, seed).Type)).Distinct().ToArray();
            CollectionAssert.AreEquivalent(activeTypes, reached, "some active weapon type never comes out of its family, or a retired type did");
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
            foreach (var t in new[] { WeaponType.Buckler, WeaponType.Shield, WeaponType.TowerShield, WeaponType.Reliquary, WeaponType.Orb })
                Assert.AreEqual(Handedness.OffHandOnly, Of(t).Hands, t.ToString());

            var a = new Adventurer("Ana");
            Assert.Throws<ArgumentException>(() => a.Equip(greatsword, dagger));
            a.Equip(sword, dagger);
            Assert.AreEqual((sword, dagger), (a.MainHand, a.OffHand));
        }

        [Test]
        public void RankRarityTablesSumToRollScale()
        {
            foreach (Rank rank in Enum.GetValues(typeof(Rank)))
            {
                var chances = WeaponGenerator.RarityChancesFor(rank);
                Assert.AreEqual(Enum.GetValues(typeof(Rarity)).Length, chances.Count, rank.ToString());
                Assert.AreEqual(WeaponGenerator.RarityRollScale, chances.Sum(), rank.ToString());
            }
        }

        [Test]
        public void RollRarityRespectsRankCapsAndYieldsLegendariesAtRankS()
        {
            var rng = new Random(42);
            for (int i = 0; i < 20000; i++)
                Assert.LessOrEqual(WeaponGenerator.RollRarity(Rank.F, rng), ArmouryTuning.AlphaMaxRarity);

            int rareS = 0;
            for (int i = 0; i < 20000; i++)
            {
                var rolled = WeaponGenerator.RollRarity(Rank.S, rng);
                Assert.LessOrEqual(rolled, ArmouryTuning.AlphaMaxRarity);
                if (rolled == Rarity.Rare) rareS++;
            }
            Assert.Greater(rareS, 0);
        }

        [Test]
        public void DistributeLootDropsLessOftenOnJobsThanDungeons()
        {
            const int runs = 2000;
            int CountDrops(bool isDungeon)
            {
                var g = new Guild { Copper = 10_000_000 };
                var a = new Adventurer("Ana");
                var m = new Mission(isDungeon ? "Mazmorra" : "Encargo", Rank.F, isDungeon, 10);
                var rng = new Random(100);
                int drops = 0;
                for (int i = 0; i < runs; i++)
                    if (g.DistributeLoot(a, m, rng) != null) drops++;
                return drops;
            }

            int jobDrops = CountDrops(false);
            int dungeonDrops = CountDrops(true);
            Assert.Greater(jobDrops, 0);
            Assert.Less(jobDrops, dungeonDrops);
        }

        [Test]
        public void WeaponValueMedianTracksRarityPowerAndDropRarity()
        {
            const int sample = 2000;
            foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
            {
                var values = Enumerable.Range(0, sample)
                    .Select(seed => WeaponGenerator.Generate(WeaponFamily.Sword, seed, null, rarity).Value)
                    .OrderBy(v => v)
                    .ToArray();
                double median = (values[sample / 2 - 1] + values[sample / 2]) / 2.0;
                double expected = WeaponValue.BaseCopper * WeaponValue.Power[(int)rarity] * WeaponValue.DropRarity[(int)rarity];
                Assert.AreEqual(expected, median, expected * 0.15, rarity.ToString());
                if (rarity == Rarity.Legendary) Assert.Greater(median, 150000);
                if (rarity == Rarity.Mythic) Assert.Greater(median, 2500000);
            }
        }

        [Test]
        public void MaterialEqualsRarityForEveryFamily()
        {
            foreach (WeaponFamily family in Enum.GetValues(typeof(WeaponFamily)))
                foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
                    for (int seed = 0; seed < 300; seed++)
                    {
                        var w = WeaponGenerator.Generate(family, seed, null, rarity);
                        Assert.AreEqual((int)rarity, w.Material, $"{family} {rarity} seed {seed}");
                    }
        }

        [Test]
        public void DamageStaysWithinMetalRangeAndRisesWithRarity()
        {
            const int sample = 2000;
            double previousAverage = double.NegativeInfinity;
            foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
            {
                int r = (int)rarity;
                long sum = 0;
                for (int seed = 0; seed < sample; seed++)
                {
                    var w = WeaponGenerator.Generate(WeaponFamily.Sword, seed, null, rarity);
                    Assert.That(w.Damage, Is.InRange(WeaponGenerator.DamageMin[r], WeaponGenerator.DamageMax[r]), $"{rarity} seed {seed}");
                    sum += w.Damage;
                }
                double average = (double)sum / sample;
                Assert.Greater(average, previousAverage, rarity.ToString());
                previousAverage = average;
            }
        }

        [Test]
        public void DamageIgnoresShapeAcrossDifferentBlueprintSeeds()
        {
            const int valueSeed = 777;
            foreach (WeaponFamily family in Enum.GetValues(typeof(WeaponFamily)))
                foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
                {
                    int expected = WeaponGenerator.Generate(family, 0, valueSeed, rarity).Damage;
                    for (int blueprintSeed = 1; blueprintSeed < 50; blueprintSeed++)
                    {
                        var w = WeaponGenerator.Generate(family, blueprintSeed, valueSeed, rarity);
                        Assert.AreEqual(expected, w.Damage, $"{family} {rarity} blueprint {blueprintSeed}");
                    }
                }
        }

        [Test]
        public void DifferentValueSeedsSpreadCommonSwordDamage()
        {
            int distinct = Enumerable.Range(0, 200)
                .Select(valueSeed => WeaponGenerator.Generate(WeaponFamily.Sword, 1, valueSeed, Rarity.Common).Damage)
                .Distinct()
                .Count();
            Assert.GreaterOrEqual(distinct, 8);
        }

        [Test]
        public void DamageFactorMatchesTargetDpsForFactoredFamilies()
        {
            foreach (WeaponType type in Enum.GetValues(typeof(WeaponType)))
            {
                var t = WeaponTraits.Of(type);
                bool rangedFactored = t.Family is WeaponFamily.Bow or WeaponFamily.Crossbow;
                bool meleeFactored = t.Family is WeaponFamily.Sword or WeaponFamily.Katana or WeaponFamily.Rapier or WeaponFamily.Dagger
                    or WeaponFamily.Axe or WeaponFamily.Mace or WeaponFamily.Spear or WeaponFamily.Gauntlets;
                if (!rangedFactored && !meleeFactored) continue;
                float target = rangedFactored ? WeaponTuning.DpsRanged
                    : t.Reach < WeaponTuning.ShortReach ? WeaponTuning.DpsShortReach
                    : t.Hands == Handedness.TwoHanded ? WeaponTuning.DpsTwoHand
                    : WeaponTuning.DpsOneHand;
                Assert.AreEqual(target, t.DamageFactor * t.Speed, 1e-4f, type.ToString());
            }
        }

        [Test]
        public void DamageFactorIsOneForFociShieldsAndRepeatingCrossbow()
        {
            foreach (var type in new[]
            {
                WeaponType.Staff, WeaponType.Crook, WeaponType.Wand, WeaponType.Totem, WeaponType.Skull,
                WeaponType.Sceptre, WeaponType.Reliquary, WeaponType.Buckler, WeaponType.Shield, WeaponType.TowerShield,
                WeaponType.Grimoire, WeaponType.Orb, WeaponType.RepeatingCrossbow,
            })
                Assert.AreEqual(1f, WeaponTraits.Of(type).DamageFactor, 1e-4f, type.ToString());
        }

        [Test]
        public void DamageFactorReferenceValuesMatchDesign()
        {
            Assert.AreEqual(1f, WeaponTraits.Of(WeaponType.Sword).DamageFactor, 1e-4f);
            Assert.AreEqual(0.633f, WeaponTraits.Of(WeaponType.Dagger).DamageFactor, 1e-3f);
            Assert.AreEqual(1.917f, WeaponTraits.Of(WeaponType.GreatHammer).DamageFactor, 1e-3f);
            Assert.AreEqual(WeaponTuning.DpsTwoHand / 0.7f, WeaponTraits.Of(WeaponType.Greatsword).DamageFactor, 1e-4f);
            Assert.AreEqual(WeaponTuning.DpsShortReach / 1.4f, WeaponTraits.Of(WeaponType.Knuckles).DamageFactor, 1e-4f);
            Assert.AreEqual(WeaponTuning.DpsRanged / 0.8f, WeaponTraits.Of(WeaponType.LongBow).DamageFactor, 1e-4f);
            Assert.AreEqual(WeaponTuning.DpsRanged / 0.45f, WeaponTraits.Of(WeaponType.HeavyCrossbow).DamageFactor, 1e-4f);
        }

        [Test]
        public void MeleeTypesKeepDamagePerSecondCloseToSword()
        {
            const int sample = 500;
            double AverageDps(WeaponType targetType)
            {
                var family = WeaponTraits.Of(targetType).Family;
                double sum = 0;
                int count = 0;
                for (int seed = 0; count < sample; seed++)
                {
                    var w = WeaponGenerator.Generate(family, seed, null, Rarity.Common);
                    if (w.Type != targetType) continue;
                    var t = w.Traits;
                    sum += w.Damage * t.DamageFactor * t.Speed;
                    count++;
                }
                return sum / sample;
            }

            double swordDps = AverageDps(WeaponType.Sword);
            foreach (WeaponType type in Enum.GetValues(typeof(WeaponType)))
            {
                var f = WeaponTraits.Of(type).Family;
                if (f is not (WeaponFamily.Sword or WeaponFamily.Katana or WeaponFamily.Rapier or WeaponFamily.Dagger
                    or WeaponFamily.Axe or WeaponFamily.Mace or WeaponFamily.Spear or WeaponFamily.Gauntlets)) continue;
                double dps = AverageDps(type);
                Assert.That(dps, Is.InRange(swordDps * 0.9, swordDps * 1.2), $"{type}: dps {dps:0.00} vs sword {swordDps:0.00}");
            }
        }

        [Test]
        public void DarkFocusNeverGeneratesRetiredSkullAndStillGeneratesTotem()
        {
            Assert.IsTrue(WeaponTraits.IsRetired(WeaponType.Skull));
            foreach (WeaponType t in Enum.GetValues(typeof(WeaponType)))
                if (t != WeaponType.Skull) Assert.IsFalse(WeaponTraits.IsRetired(t), t.ToString());

            int totems = 0;
            for (int seed = 0; seed < 2000; seed++)
            {
                var w = WeaponGenerator.Generate(WeaponFamily.DarkFocus, seed);
                Assert.AreNotEqual(WeaponType.Skull, w.Type, $"seed {seed}");
                if (w.Type == WeaponType.Totem) totems++;
            }
            Assert.AreEqual(2000, totems);
        }
    }
}
