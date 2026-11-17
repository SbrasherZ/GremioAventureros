using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class SwordGeneratorTests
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

        static void AssertSameNameParts(Sword a, Sword b)
        {
            Assert.AreEqual(a.BladeType, b.BladeType);
            Assert.AreEqual(a.Material, b.Material);
            Assert.AreEqual(a.NameEffect, b.NameEffect);
            Assert.AreEqual(a.ProperName, b.ProperName);
        }

        [Test]
        public void SameSeedGivesTheSameSword()
        {
            var a = SwordGenerator.Generate(1234);
            var b = SwordGenerator.Generate(1234);
            AssertSameNameParts(a, b);
            Assert.AreEqual(a.Damage, b.Damage);
            Assert.AreEqual(a.EstimatedValue, b.EstimatedValue);
            Assert.AreEqual(a.BladeLength, b.BladeLength);
        }

        [Test]
        public void RarityDefinesEffectsAndSkills()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var common = SwordGenerator.Generate(seed, null, Rarity.Common);
                Assert.IsEmpty(common.Effects);
                Assert.IsNull(common.Passive);
                Assert.IsNull(common.Active);
                Assert.IsNull(common.NameEffect);
                Assert.IsNull(common.ProperName);

                var mythic = SwordGenerator.Generate(seed, null, Rarity.Mythic);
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
            var original = SwordGenerator.Generate(77, 1, Rarity.Epic);
            bool someValueDiffers = false;
            for (int values = 2; values < 20; values++)
            {
                var forged = SwordGenerator.Generate(77, values, Rarity.Epic);
                AssertSameNameParts(original, forged);
                Assert.AreEqual(original.BladeLength, forged.BladeLength);
                Assert.AreEqual(original.Effects.Select(e => e.type), forged.Effects.Select(e => e.type));
                someValueDiffers |= original.Damage != forged.Damage
                    || !original.Effects.SequenceEqual(forged.Effects);
            }
            Assert.IsTrue(someValueDiffers);
        }

        [Test]
        public void HighRaritiesAreRare()
        {
            var count = new int[6];
            for (int seed = 0; seed < 5000; seed++) count[(int)SwordGenerator.Generate(seed).Rarity]++;
            Assert.Greater(count[0], count[1]);
            Assert.Greater(count[1], count[2]);
            Assert.Greater(count[2], count[3]);
            Assert.Greater(count[3], count[4]);
        }
    }
}
