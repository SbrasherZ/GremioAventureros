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

        [Test]
        public void ADuelistsNumbersComeFromItsStats()
        {
            var (a, _) = DuelRules.Roll(new Random(7));
            var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(a.Class), Duelist = a, Seed = 7 };
            Assert.AreEqual(StatRules.MaxHealth(a.Stats), spec.MaxHealth);
            Assert.AreEqual(StatRules.MaxVigor(a.Stats), spec.MaxVigor);
            Assert.AreEqual(StatRules.Potency(a.Stats.E(a.MainStat)), spec.DamageFactor);
            Assert.IsTrue(spec.CanDodge);
        }
    }
}
