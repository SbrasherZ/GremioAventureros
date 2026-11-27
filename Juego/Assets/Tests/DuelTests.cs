using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The arena duel's rolls (Core/Duel.cs): one level for both, a high Pericia each, every point spent by the class's preset.
    public class DuelTests
    {
        const int Seeds = 300;

        [Test]
        public void BothFightersShareOneLevelAndRollAHighPericia()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                var (a, b) = DuelRules.Roll(new Random(seed));
                Assert.AreEqual(a.Stats.Level, b.Stats.Level, $"seed {seed}");
                Assert.That(a.Stats.Level, Is.InRange(DuelTuning.MinLevel, DuelTuning.MaxLevel));
                foreach (var d in new[] { a, b })
                {
                    Assert.That(d.Pericia, Is.InRange(DuelTuning.MinPericia, DuelTuning.MaxPericia));
                    var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(d.Class), Duelist = d, Seed = seed };
                    Assert.AreEqual(d.Pericia, new EnemyMind(spec, new Random(1)).Pericia, "the mind fights with the rolled Pericia");
                }
            }
        }

        [Test]
        public void EveryPointIsSpentWithinTheCapsAndTheClassTopStatLeads()
        {
            var classes = new HashSet<AdventurerClass>();
            for (int seed = 0; seed < Seeds; seed++)
            {
                var (a, b) = DuelRules.Roll(new Random(seed));
                foreach (var d in new[] { a, b })
                {
                    classes.Add(d.Class);
                    var s = d.Stats;
                    Assert.AreEqual(StatRules.PointsAt(s.Level), s.Spent, $"{d.Class} level {s.Level}: all points spent");
                    Assert.IsTrue(s.Legal, $"{d.Class} level {s.Level}: within the caps");
                    var top = StatTuning.ClassShares[(int)d.Class][0].stat;
                    for (int i = 0; i < StatBlock.Count; i++)
                        Assert.GreaterOrEqual(s[top], s[(Stat)i], $"{d.Class} level {s.Level}: {top} leads");
                }
            }
            Assert.AreEqual(DuelRules.Classes.Length, classes.Count, "every class turns up");
        }

        static EnemyMind Mind(AdventurerClass c, int pericia, int seed)
        {
            var d = new Duelist { Class = c, Pericia = pericia, Stats = StatRules.Suggested(c, 50) };
            return new EnemyMind(new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(c), Duelist = d, Seed = seed }, new Random(seed));
        }

        [Test]
        public void ADuelistOpensMostlyWithBasicsAndAHeavyNowAndThen()
        {
            foreach (var c in new[] { AdventurerClass.Warrior, AdventurerClass.Knight, AdventurerClass.Brawler, AdventurerClass.Thief })
            {
                var mind = Mind(c, 85, 3);
                var combos = mind.Spec.Combos;
                int heavies = 0, n = 1000;
                for (int i = 0; i < n; i++) if (combos[mind.ChooseCombo(combos)][0].Heavy) heavies++;
                Assert.Less(heavies, n / 2, $"{c}: basics are the bread");
                if (Array.Exists(combos, k => k[0].Heavy))
                    Assert.That(heavies, Is.InRange(n * DuelTuning.HeavyOpenerChance * 0.6, n * DuelTuning.HeavyOpenerChance * 1.4), $"{c}: a heavy now and then");
            }
        }

        [Test]
        public void ADuelistOpensWithAHeavyAgainstAGuardItHasRead()
        {
            var mind = Mind(AdventurerClass.Warrior, 90, 5);
            for (int i = 0; i < 4; i++) mind.See(PlayerMove.Guard, i * 0.5, false);
            Assert.AreEqual(Habit.Turtle, mind.HabitOf());
            for (int i = 0; i < 50; i++) Assert.IsTrue(mind.Spec.Combos[mind.ChooseCombo(mind.Spec.Combos)][0].Heavy);
        }

        [Test]
        public void ADuelistStepsInSometimesAndMoreWithPericia()
        {
            int Steps(int pericia, out int around)
            {
                var mind = Mind(AdventurerClass.Warrior, pericia, 9);
                int n = 0;
                around = 0;
                for (int i = 0; i < 2000; i++)
                {
                    var a = mind.StepIn(i * DuelTuning.StepInCheckSeconds, 1, true);
                    if (a != Approach.None) n++;
                    if (a == Approach.Around) around++;
                }
                return n;
            }
            int low = Steps(1, out int lowAround), high = Steps(100, out int highAround);
            Assert.Greater(low, 0);
            Assert.Greater(high, low, "more with Pericia");
            Assert.AreEqual(0, lowAround, "only a Veteran steps around");
            Assert.Greater(highAround, 0);

            var m = Mind(AdventurerClass.Warrior, 100, 2);
            for (int i = 0; i < 200; i++)
            {
                double t = i * DuelTuning.StepInCooldown;
                Assert.AreEqual(Approach.None, m.StepIn(t, DuelTuning.StepInMaxGap + 0.5f, true), "too far for a step");
                Assert.AreEqual(Approach.None, m.StepIn(t, DuelTuning.StepInMinGap - 0.2f, true), "close enough to strike");
                Assert.AreEqual(Approach.None, m.StepIn(t, 1, false), "no vigor");
            }
            Assert.AreEqual(Approach.None, Mind(AdventurerClass.Marksman, 100, 1).StepIn(0, 1, true), "an archer keeps its distance");
            Assert.AreEqual(Approach.None, new EnemyMind(new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Seed = 1 }, new Random(1)).StepIn(0, 1, true), "the arena's goblins do not");
        }

        [Test]
        public void AMeleeDuelistGuardsSomeBasicsAndParriesNone()
        {
            int guards = 0, parries = 0, n = 400;
            for (int i = 0; i < n; i++)
            {
                var r = Mind(AdventurerClass.Knight, 85, i).See(PlayerMove.Basic, 0, true).Response;
                if (r == EnemyResponse.Guard) guards++;
                if (r == EnemyResponse.Parry) parries++;
            }
            Assert.That(guards, Is.InRange(n / 5, n * 4 / 5), "a guard against basics some of the time");
            Assert.AreEqual(0, parries, "parries are for heavies");
        }

        [Test]
        public void ADuelistsNumbersComeFromItsStats()
        {
            var (a, _) = DuelRules.Roll(new Random(7));
            var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(a.Class), Duelist = a, Seed = 7 };
            Assert.AreEqual(StatRules.MaxHealth(a.Stats), spec.MaxHealth);
            Assert.AreEqual(StatRules.MaxStamina(a.Stats), spec.MaxVigor);
            Assert.AreEqual(StatRules.Potency(a.Stats.E(a.MainStat)), spec.DamageFactor);
            Assert.IsTrue(spec.CanDodge);
            Assert.AreEqual(a.Class == AdventurerClass.Knight, spec.HasShield);
        }

        [Test]
        public void RollSkilledOver500SeedsOnlyYieldsTheSkilledClassesWithSkilledTrue()
        {
            var seen = new HashSet<AdventurerClass>();
            for (int seed = 0; seed < 500; seed++)
            {
                var (a, b) = DuelRules.RollSkilled(new Random(seed));
                Assert.AreEqual(a.Stats.Level, b.Stats.Level, $"seed {seed}");
                foreach (var d in new[] { a, b })
                {
                    Assert.IsTrue(d.Skilled, $"seed {seed}");
                    CollectionAssert.Contains(DuelRules.SkilledClasses, d.Class, $"seed {seed}");
                    seen.Add(d.Class);
                    var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(d), Duelist = d, Seed = seed };
                    if (d.Caster)
                    {
                        Assert.AreEqual(GoblinWeapon.Focus, spec.Weapon);
                        Assert.AreEqual(StatRules.MaxMana(d.Stats), spec.MaxMana);
                        Assert.AreEqual(StatRules.ManaRegen(d.Stats, inCombat: true), spec.ManaRegen);
                    }
                    else
                    {
                        Assert.AreEqual(0f, spec.MaxMana);
                    }
                    Assert.AreEqual(d.Class == AdventurerClass.Brawler ? CombatTuning.KiMax : 0f, spec.MaxKi);
                }
            }
            Assert.AreEqual(DuelRules.SkilledClasses.Length, seen.Count, "all eight skilled classes turn up");
        }

        [Test]
        public void ASkilledWarriorsCombosEndWithFiveRecipeCombosInCatalogOrder()
        {
            var d = new Duelist { Class = AdventurerClass.Warrior, Pericia = 85, Stats = StatRules.Suggested(AdventurerClass.Warrior, 40), Skilled = true };
            var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(d), Duelist = d, Seed = 1 };
            var basicCount = EnemyCatalog.DuelistCombos(GoblinWeapon.Club).Length;
            Assert.AreEqual(basicCount + SkillCatalog.Warrior.Length, spec.Combos.Length);
            for (int i = 0; i < SkillCatalog.Warrior.Length; i++)
                Assert.AreSame(SkillCatalog.Warrior[i], spec.Combos[basicCount + i][0].Recipe);
            Assert.AreSame(spec.Combos, spec.Combos, "cached");
        }

        [Test]
        public void SelfBuffIsEligibleOnlyWithinRangeWhenMissingAndHasShortTimings()
        {
            var warCry = Array.Find(SkillCatalog.Warrior, r => r.Id == "war_cry");
            var step = EnemyCatalog.FromRecipe(warCry, DuelTuning.WarriorSkillPower)[0];
            Assert.AreEqual(DuelTuning.BuffWindup, step.Windup, 1e-4f);
            Assert.AreEqual(DuelTuning.BuffRecovery, step.Recovery, 1e-4f);

            var buffs = new BuffSet();
            Assert.IsFalse(DuelRules.SkillEligible(step, 8f, buffs), "too far at 8 m");
            Assert.IsTrue(DuelRules.SkillEligible(step, 4f, buffs), "eligible at 4 m when buff is missing");
            buffs.Apply(Buff.Might);
            buffs.Apply(Buff.Haste);
            Assert.IsFalse(DuelRules.SkillEligible(step, 4f, buffs), "not eligible once buffs are active");
        }

        [Test]
        public void SkilledDuelistCombosOnlyIncludeSkillsUnlockedAtItsLevel()
        {
            var basicCount = EnemyCatalog.DuelistCombos(GoblinWeapon.Club).Length;
            foreach (int level in new[] { 1, 4, 8, 12, 15, 30 })
            {
                var d = new Duelist { Class = AdventurerClass.Warrior, Pericia = 85, Stats = StatRules.Suggested(AdventurerClass.Warrior, level), Skilled = true };
                var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(d), Duelist = d, Seed = 1 };
                var expected = SkillRules.UnlockedSkills(SkillCatalog.Warrior, level);
                Assert.AreEqual(basicCount + expected.Length, spec.Combos.Length, $"level {level}");
                for (int i = 0; i < expected.Length; i++)
                    Assert.AreSame(expected[i], spec.Combos[basicCount + i][0].Recipe, $"level {level} slot {i}");
            }
        }
    }
}
