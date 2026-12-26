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
    }
}
