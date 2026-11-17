using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Enemy variation (Core/Enemies.cs): species and modifiers from a seed, the forbidden pairs, experience and what modifiers change.
    public class EnemyTests
    {
        static readonly Species[] Common = { Species.Slime, Species.Goblin, Species.Wolf };

        static string Key(EnemySpec e) => $"{e.Species}/{e.Element}/{e.Trait}/{e.Trait2}/{e.Weapon}/{e.Seed}/{e.Small}";

        [Test]
        public void TheSameSeedGivesTheSameEnemyAndWave()
        {
            foreach (var s in Common)
                for (int seed = 0; seed < 200; seed++)
                    Assert.AreEqual(Key(EnemyGenerator.Generate(s, seed)), Key(EnemyGenerator.Generate(s, seed)));
            foreach (WaveKind kind in System.Enum.GetValues(typeof(WaveKind)))
                for (int seed = 1; seed < 50; seed++)
                    CollectionAssert.AreEqual(EnemyGenerator.Wave(kind, seed).Select(Key).ToList(), EnemyGenerator.Wave(kind, seed).Select(Key).ToList());
            Assert.AreNotEqual(string.Join(",", EnemyGenerator.Wave(WaveKind.Mixed, 1).Select(Key)), string.Join(",", EnemyGenerator.Wave(WaveKind.Mixed, 2).Select(Key)));
        }

        [Test]
        public void TheGeneratorNeverMakesAForbiddenEnemyAndVaries()
        {
            foreach (var s in Common)
            {
                var seen = new HashSet<string>();
                for (int seed = 0; seed < 2000; seed++)
                {
                    var e = EnemyGenerator.Generate(s, seed);
                    Assert.IsTrue(e.Allowed, Key(e));
                    Assert.AreEqual(s, e.Species);
                    Assert.AreEqual(s == Species.Goblin, e.Weapon != GoblinWeapon.None);
                    seen.Add($"{e.Element}/{e.Trait}/{e.Weapon}");
                }
                Assert.Greater(seen.Count, 8, $"{s} comes in many variants");
            }
            foreach (WaveKind kind in System.Enum.GetValues(typeof(WaveKind)))
                for (int seed = 1; seed < 300; seed++)
                    foreach (var e in EnemyGenerator.Wave(kind, seed)) Assert.IsTrue(e.Allowed, $"{kind} {seed}: {Key(e)}");
        }

        [Test]
        public void ForbiddenCombinationsAreRefused()
        {
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Trait = EnemyTrait.Agile, Trait2 = EnemyTrait.Armoured }.Allowed, "two traits only on a boss");
            Assert.IsFalse(new EnemySpec { Species = Species.HobgoblinChief, Trait = EnemyTrait.Agile }.Allowed, "the chief is armoured");
            Assert.IsFalse(new EnemySpec { Species = Species.Wolf, Weapon = GoblinWeapon.Spear }.Allowed, "no weapons without hands");
            Assert.IsFalse(new EnemySpec { Species = Species.Slime, Weapon = GoblinWeapon.Bow }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin }.Allowed, "goblins always carry something");
            Assert.IsFalse(new EnemySpec { Species = Species.Slime, Trait = EnemyTrait.Cowardly }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Wolf, Trait = EnemyTrait.Armoured }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Bow, Trait = EnemyTrait.Brutish }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Bow, Trait = EnemyTrait.Armoured }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Small = true }.Allowed, "only slimes split");
            Assert.IsTrue(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Spear, Trait = EnemyTrait.Agile, Element = Element.Fire }.Allowed);
            Assert.IsTrue(new EnemySpec { Species = Species.Slime, Trait = EnemyTrait.Armoured, Element = Element.Ice }.Allowed);
            foreach (var (a, b, why) in EnemyCatalog.Forbidden) Assert.IsFalse(string.IsNullOrEmpty(why), $"{a}+{b} says why");
        }

        [Test]
        public void ExperienceIsTheSpeciesBaseTimesItsModifiers()
        {
            Assert.AreEqual(10, new EnemySpec { Species = Species.Slime }.Xp);
            Assert.AreEqual(16, new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club }.Xp);
            Assert.AreEqual(18, new EnemySpec { Species = Species.Wolf }.Xp);
            Assert.AreEqual(22, new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Spear, Trait = EnemyTrait.Agile }.Xp, "16 × (1 + 0.15 + 0.25), enemigos.md §6.2");
            Assert.AreEqual(22, new EnemySpec { Species = Species.Wolf, Element = Element.Fire }.Xp, "18 × 1.2 = 21.6");
            Assert.AreEqual(16, new EnemySpec { Species = Species.Slime, Element = Element.Ice, Trait = EnemyTrait.Armoured }.Xp, "10 × (1 + 0.2 ice + 0.4 armoured)");
            Assert.AreEqual(EnemyCatalog.SmallSlimeXp, new EnemySpec { Species = Species.Slime, Small = true, Element = Element.Fire }.Xp);
            Assert.AreEqual(200, new EnemySpec { Species = Species.HobgoblinChief }.Xp);
            Assert.Greater(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Trait = EnemyTrait.Armoured }.Xp, new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club }.Xp);
        }

        [Test]
        public void ModifiersChangeHowItFights()
        {
            var plain = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club };
            EnemySpec With(EnemyTrait t = EnemyTrait.None, Element e = Element.None) => new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Trait = t, Element = e };
            Assert.Greater(With(EnemyTrait.Agile).MoveSpeed, plain.MoveSpeed);
            Assert.Less(With(EnemyTrait.Agile).MaxHealth, plain.MaxHealth);
            Assert.IsTrue(With(EnemyTrait.Agile).CanDodge);
            Assert.IsFalse(plain.CanDodge);
            Assert.IsTrue(With(EnemyTrait.Armoured).Armoured);
            Assert.Greater(With(EnemyTrait.Armoured).MaxHealth, plain.MaxHealth);
            Assert.Less(With(EnemyTrait.Armoured).MoveSpeed, plain.MoveSpeed);
            Assert.IsTrue(With(EnemyTrait.Cowardly).Flees);
            Assert.Greater(With(EnemyTrait.Brutish).DamageFactor, 1);
            Assert.Greater(With(EnemyTrait.Brutish).WindupFactor, 1, "brutes are slower to swing");
            Assert.Greater(With(EnemyTrait.Brutish).Size, plain.Size);
            Assert.Greater(With(EnemyTrait.Brutish).PoiseMax, plain.PoiseMax);
            Assert.Less(With(e: Element.Ice).MoveSpeed, plain.MoveSpeed);
            Assert.Less(With(e: Element.Lightning).WindupShift, 0, "lightning strikes sooner");
            Assert.Less(With(e: Element.Fire).CooldownFactor, 1, "fire is more aggressive");
            Assert.AreEqual(Status.Burn, With(e: Element.Fire).OnHit);
            Assert.AreEqual(Status.Chill, With(e: Element.Ice).OnHit);
            Assert.AreEqual(Status.Shock, With(e: Element.Lightning).OnHit);
            Assert.AreEqual(Status.Poison, With(e: Element.Nature).OnHit);
            Assert.IsNull(plain.OnHit);
            Assert.IsTrue(new EnemySpec { Species = Species.Slime, Trait = EnemyTrait.Brutish }.Splits);
            Assert.IsTrue(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Daggers }.CanParry);
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Bow }.CanBlock);
            Assert.IsTrue(new EnemySpec { Species = Species.HobgoblinChief }.Armoured);
        }

        [Test]
        public void EverySpeciesAndWeaponHasSaneAttacks()
        {
            var specs = new List<EnemySpec> { new EnemySpec { Species = Species.Slime }, new EnemySpec { Species = Species.Wolf }, new EnemySpec { Species = Species.HobgoblinChief } };
            foreach (GoblinWeapon w in System.Enum.GetValues(typeof(GoblinWeapon)))
                if (w != GoblinWeapon.None) specs.Add(new EnemySpec { Species = Species.Goblin, Weapon = w });
            foreach (var e in specs)
            {
                Assert.IsNotEmpty(e.Combos, Key(e));
                foreach (var combo in e.Combos)
                {
                    Assert.LessOrEqual(combo.Length, 4, "at most four steps");
                    Assert.LessOrEqual(combo.Count(a => a.Unblockable), 1, "at most one unblockable per combo");
                    foreach (var a in combo)
                    {
                        Assert.GreaterOrEqual(a.Windup, 0.25f, $"{a.Id}: every blow is telegraphed");
                        Assert.Greater(a.Damage, 0);
                        Assert.Greater(a.Reach, 0);
                    }
                    Assert.GreaterOrEqual(combo[combo.Length - 1].Recovery, 0.4f, $"{combo[0].Id}: a pause after the last blow");
                }
                Assert.IsFalse(string.IsNullOrEmpty(e.Data.Teaches));
            }
            Assert.IsTrue(new EnemySpec { Species = Species.HobgoblinChief }.Combos.Any(c => c.Any(a => a.Unblockable)), "the boss has a red blow");
        }

        // Every melee enemy has exactly one heavy (parryable) blow, told apart by its own id and a readable wind-up. Not the chief
        // (slam and quake) nor the bow.
        [Test]
        public void EveryMeleeEnemyHasOneHeavyBlowWithAReadableWindup()
        {
            var specs = new List<EnemySpec> { new EnemySpec { Species = Species.Slime }, new EnemySpec { Species = Species.Wolf } };
            foreach (var w in new[] { GoblinWeapon.None, GoblinWeapon.Club, GoblinWeapon.Spear, GoblinWeapon.Daggers })
                specs.Add(new EnemySpec { Species = Species.Goblin, Weapon = w }); // None: the claws table
            foreach (var e in specs)
            {
                var all = e.Combos.SelectMany(c => c).ToList();
                var heavyIds = all.Where(a => a.Heavy).Select(a => a.Id).Distinct().ToList();
                Assert.AreEqual(1, heavyIds.Count, $"{Key(e)}: heavy ids {string.Join(",", heavyIds)}");
                Assert.IsFalse(all.Any(a => a.Id == heavyIds[0] && !a.Heavy), $"{Key(e)}: {heavyIds[0]} is always heavy");
                foreach (var a in all.Where(a => a.Heavy))
                {
                    Assert.GreaterOrEqual(a.Windup, 0.55f, $"{a.Id}: a heavy winds up long enough to read");
                    Assert.IsFalse(a.Unblockable || a.Ranged, a.Id);
                }
            }
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Bow }.Combos.Any(c => c.Any(a => a.Heavy)), "arrows are not parried");
        }

        [Test]
        public void WavesHaveTheirSizesAndPacksShareModifiersButNotWeapons()
        {
            Assert.AreEqual(1, EnemyGenerator.Wave(WaveKind.OneSlime, 3).Count);
            Assert.AreEqual(3, EnemyGenerator.Wave(WaveKind.ThreeSlimes, 3).Count);
            Assert.AreEqual(3, EnemyGenerator.Wave(WaveKind.WolfPack, 3).Count);
            var boss = EnemyGenerator.Wave(WaveKind.Boss, 3);
            Assert.AreEqual(Species.HobgoblinChief, boss.Single().Species);
            for (int seed = 1; seed < 100; seed++)
            {
                var pack = EnemyGenerator.Wave(WaveKind.GoblinPack, seed);
                Assert.AreEqual(4, pack.Count);
                Assert.AreEqual(1, pack.Select(e => (e.Element, e.Trait)).Distinct().Count(), "one pack, one set of modifiers");
                Assert.GreaterOrEqual(pack.Select(e => e.Weapon).Distinct().Count(), 3, "mixed weapons");
                var mixed = EnemyGenerator.Wave(WaveKind.Mixed, seed);
                Assert.GreaterOrEqual(mixed.Select(e => e.Species).Distinct().Count(), 2);
            }
            for (int seed = 1; seed < 50; seed++)
            {
                var help = EnemyGenerator.Reinforcement(new EnemySpec { Species = Species.HobgoblinChief }, seed);
                Assert.AreEqual(Species.Goblin, help.Species);
                Assert.AreNotEqual(GoblinWeapon.Bow, help.Weapon);
                Assert.IsTrue(EnemyGenerator.Reinforcement(new EnemySpec { Species = Species.Wolf, Element = Element.Ice, Trait = EnemyTrait.Cowardly }, seed).Allowed);
            }
        }
    }
}
