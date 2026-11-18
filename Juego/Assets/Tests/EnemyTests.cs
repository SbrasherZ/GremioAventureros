using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Enemy variation (Core/Enemies.cs): species and modifiers from a seed, the forbidden pairs, experience and what modifiers change.
    public class EnemyTests
    {
        static readonly Species[] Common = { Species.Slime, Species.Goblin, Species.Wolf };

        static string Key(EnemySpec e) => $"{e.Species}/{e.Element}/{e.Trait}/{e.Trait2}/{e.Weapon}/{e.Seed}/{e.Small}/{(e.Skills == null ? "" : string.Join(",", e.Skills.Select(s => s.Id)))}";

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
            Assert.IsFalse(new EnemySpec { Species = Species.Slime, Weapon = GoblinWeapon.Focus }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Wolf, Weapon = GoblinWeapon.Focus }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin }.Allowed, "goblins always carry something");
            Assert.IsFalse(new EnemySpec { Species = Species.Slime, Trait = EnemyTrait.Cowardly }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Wolf, Trait = EnemyTrait.Armoured }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Bow, Trait = EnemyTrait.Brutish }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Bow, Trait = EnemyTrait.Armoured }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Focus, Trait = EnemyTrait.Brutish }.Allowed);
            Assert.IsFalse(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Focus, Trait = EnemyTrait.Armoured }.Allowed);
            Assert.IsTrue(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Focus }.Allowed);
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
            Assert.IsFalse(EnemyGenerator.Shaman(1).Combos.Any(c => c.Any(a => a.Heavy)), "spells are not parried");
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

        [Test]
        public void ShamanHasTwoDistinctSkillsFromCatalogAndRarelyManaBeam()
        {
            int beamCount = 0;
            for (int seed = 1; seed <= 1000; seed++)
            {
                var s = EnemyGenerator.Shaman(seed);
                Assert.IsTrue(s.Allowed);
                Assert.AreEqual(Species.Goblin, s.Species);
                Assert.AreEqual(GoblinWeapon.Focus, s.Weapon);
                Assert.AreEqual(EnemyTrait.None, s.Trait);
                Assert.IsTrue(s.Shoots);
                Assert.IsFalse(s.CanBlock);
                Assert.AreEqual(ShamanTuning.Mana, s.MaxMana);
                Assert.AreEqual(ShamanTuning.Range, s.PreferredRange);
                Assert.AreEqual(Key(s), Key(EnemyGenerator.Shaman(seed)));
                Assert.IsNotNull(s.Skills);
                Assert.AreEqual(ShamanTuning.SkillCount, s.Skills.Length);
                Assert.AreEqual(ShamanTuning.SkillCount, s.Skills.Distinct().Count());
                int i0 = System.Array.IndexOf(SkillCatalog.Sorcerer, s.Skills[0]);
                int i1 = System.Array.IndexOf(SkillCatalog.Sorcerer, s.Skills[1]);
                Assert.GreaterOrEqual(i0, 0);
                Assert.Greater(i1, i0, "skills are kept in catalog order");
                Assert.AreEqual(4, s.Combos.Length, "basic, charged, plus two skill combos");
                if (s.Skills.Any(r => r.Id == "mana_beam")) beamCount++;
            }
            Assert.Greater(beamCount, 0, "at least one shaman has mana_beam");
            Assert.Less(beamCount, 150, "mana_beam is rare for the apprentice");
        }

        [Test]
        public void FromRecipeBuildsEnemyCombosWithRecipeNumbers()
        {
            var dartsRecipe = System.Array.Find(SkillCatalog.Sorcerer, r => r.Id == "magic_darts");
            var darts = EnemyCatalog.FromRecipe(dartsRecipe, ShamanTuning.Power);
            Assert.AreEqual(3, darts.Length);
            for (int i = 0; i < darts.Length; i++)
            {
                Assert.IsTrue(darts[i].Ranged);
                Assert.IsTrue(darts[i].Cast);
                Assert.IsFalse(darts[i].Heavy || darts[i].Unblockable);
                Assert.AreSame(dartsRecipe, darts[i].Recipe);
                Assert.AreEqual("magic_darts", darts[i].Id);
                Assert.AreEqual(8f * 0.45f, darts[i].Damage, 1e-4f);
                Assert.AreEqual(dartsRecipe.Range, darts[i].Reach, 1e-4f);
                Assert.AreEqual(0.1f, darts[i].Active, 1e-4f);
                Assert.AreEqual(i == 0 ? 10f : 0f, darts[i].Mana, 1e-4f);
                Assert.AreEqual(i == 0 ? 0.3f + 0.35f : dartsRecipe.Interval, darts[i].Windup, 1e-4f);
                Assert.AreEqual(i == 0 ? dartsRecipe.Cooldown : 0f, darts[i].Cooldown, 1e-4f);
                Assert.AreEqual(i == darts.Length - 1 ? ShamanTuning.CastRecovery : 0.05f, darts[i].Recovery, 1e-4f);
            }

            var orbRecipe = System.Array.Find(SkillCatalog.Sorcerer, r => r.Id == "arcane_orb");
            var orb = EnemyCatalog.FromRecipe(orbRecipe, ShamanTuning.Power);
            Assert.AreEqual(1, orb.Length);
            Assert.AreEqual(4f, orb[0].Radius, 1e-4f);
            Assert.AreEqual(12f, orb[0].Damage, 1e-4f);
            Assert.IsFalse(orb[0].Ranged || orb[0].Heavy || orb[0].Unblockable);

            var waveRecipe = System.Array.Find(SkillCatalog.Sorcerer, r => r.Id == "mana_wave");
            var wave = EnemyCatalog.FromRecipe(waveRecipe, ShamanTuning.Power);
            Assert.AreEqual(1, wave.Length);
            Assert.IsFalse(wave[0].Ranged);
            Assert.IsTrue(wave[0].Knockback);
            Assert.AreEqual(SkillTuning.ManaWavePower, wave[0].Power, 1e-4f);
            var shaman = EnemyGenerator.Shaman(1);
            Assert.AreEqual(CombatRules.Push(CombatTuning.EnemyStrength, shaman.WeaponWeight, SkillTuning.ManaWavePower), CombatRules.EnemyPush(shaman, wave[0]), 1e-4f);

            var beamRecipe = System.Array.Find(SkillCatalog.Sorcerer, r => r.Id == "mana_beam");
            var beam = EnemyCatalog.FromRecipe(beamRecipe, ShamanTuning.Power);
            Assert.AreEqual(1, beam.Length);
            Assert.AreEqual(0f, beam[0].Radius, 1e-4f);
            Assert.IsFalse(beam[0].Ranged);
        }

        [Test]
        public void GoblinPacksNeverContainAFocusGoblinAndShamanWaveHasOne()
        {
            for (int seed = 1; seed <= 200; seed++)
                Assert.IsFalse(EnemyGenerator.Wave(WaveKind.GoblinPack, seed).Any(e => e.Weapon == GoblinWeapon.Focus), $"seed {seed}");
            var wave = EnemyGenerator.Wave(WaveKind.Shaman, 7);
            Assert.AreEqual(3, wave.Count);
            Assert.AreEqual(GoblinWeapon.Focus, wave[0].Weapon);
            Assert.AreEqual(GoblinWeapon.Club, wave[1].Weapon);
            Assert.AreEqual(GoblinWeapon.Spear, wave[2].Weapon);
            Assert.AreEqual(EnemyTrait.None, wave[1].Trait);
            Assert.AreEqual(Element.None, wave[1].Element);
        }
    }
}
