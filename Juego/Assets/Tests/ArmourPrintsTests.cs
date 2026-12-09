using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class ArmourPrintsTests
    {
        [Test]
        public void OnlyRareAndUpClothIsPrinted()
        {
            Assert.IsFalse(ArmourPrints.Has(GearItem.OfArmour(GearSlot.Legs, Armour.Cloth, Rarity.Uncommon, 5)));
            Assert.IsTrue(ArmourPrints.Has(GearItem.OfArmour(GearSlot.Legs, Armour.Cloth, Rarity.Rare, 5)));
            Assert.IsTrue(ArmourPrints.Has(GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Epic, 5)));
            Assert.IsFalse(ArmourPrints.Has(GearItem.OfArmour(GearSlot.Legs, Armour.Leather, Rarity.Rare, 5)));
            Assert.IsFalse(ArmourPrints.Has(null));
        }

        [Test]
        public void EachSeedHasItsOwnMotifAndThreadAndOneCutComesInAll()
        {
            var seeds = Enumerable.Range(0, 400).ToArray();
            CollectionAssert.AreEquivalent(Enumerable.Range(0, ArmourPrints.Motifs.Length), seeds.Select(ArmourPrints.Motif).Distinct());
            CollectionAssert.AreEquivalent(ArmourPrints.Threads, seeds.Select(ArmourPrints.Thread).Distinct());
            var oneCut = seeds.Where(s => s % 8 == 0).ToArray(); // the witch's model variant is seed % 8
            Assert.AreEqual(ArmourPrints.Motifs.Length, oneCut.Select(ArmourPrints.Motif).Distinct().Count());
            Assert.AreEqual(ArmourPrints.Motif(1234), ArmourPrints.Motif(1234));
            Assert.AreEqual(ArmourPrints.Thread(1234), ArmourPrints.Thread(1234));
        }

        [Test]
        public void ElvenMotifsAreAllReachableAndEachHasItsMask()
        {
            var seeds = Enumerable.Range(0, 400).ToArray();
            CollectionAssert.AreEquivalent(Enumerable.Range(0, ArmourPrints.ElvenMotifs.Length), seeds.Select(ArmourPrints.ElvenMotif).Distinct());
            CollectionAssert.AreEqual(Enumerable.Range(0, 5), seeds.Select(s => ArmourPrints.Choice(s, 5)).Distinct().OrderBy(i => i));
            foreach (var motif in ArmourPrints.ElvenMotifs)
                Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources", "Armaduras", "texturas", $"estampado_{motif}_mask.png")), motif);
        }
    }
}
