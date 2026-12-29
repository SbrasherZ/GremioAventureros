using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class CryptUndeadTests
    {
        [Test]
        public void UndeadSpeciesHaveDistinctWeaknessesAndSenses()
        {
            var skel = new EnemySpec { Species = Species.Skeleton, Seed = 1 };
            var zomb = new EnemySpec { Species = Species.Zombie, Seed = 2 };
            var spec = new EnemySpec { Species = Species.Specter, Seed = 3 };

            Assert.Less(skel.Resistance(Element.Light), 0f);
            Assert.Greater(skel.Resistance(Element.Dark), 0f);
            Assert.Less(zomb.Resistance(Element.Fire), 0f);
            Assert.Less(spec.Resistance(Element.Light), 0f);
            Assert.Greater(spec.Resistance(Element.Dark), 0f);

            Assert.Greater(SenseCatalog.Of(Species.Skeleton).SightRange, 0f);
            Assert.Greater(SenseCatalog.Of(Species.Zombie).SightRange, 0f);
            Assert.Greater(SenseCatalog.Of(Species.Specter).SightRange, 0f);
        }

        // It reached 12 m at once, like a sword with a very long blade: no bolt in the air, and through the rock.
        [Test]
        public void TheWraithsBoltIsASpellInFlight()
        {
            var bolt = EnemyCatalog.Of(Species.Specter).Combos[0][0];
            Assert.IsTrue(bolt.Ranged && bolt.Spell);
            Assert.AreEqual(Status.Curse, bolt.Inflicts);
        }

        // A species without its own row stopped every crypt from loading (0.2.6 to 0.3.0).
        [Test]
        public void EverySpeciesHasItsFightingSkill()
        {
            foreach (Species s in System.Enum.GetValues(typeof(Species)))
            {
                var spec = new EnemySpec { Species = s, Seed = 5 };
                int skill = EnemyPericia.Roll(spec) - (spec.IsBoss ? EnemyAiTuning.BossPericiaBonus : 0);
                Assert.That(skill, Is.InRange(EnemyAiTuning.SpeciesPericiaMin[(int)s], EnemyAiTuning.SpeciesPericiaMax[(int)s]), s.ToString());
            }
        }
    }
}
