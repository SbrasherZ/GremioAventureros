using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class ArmourSetsTests
    {
        [Test]
        public void EvaluatesTwoAndFourPieceSetBonuses()
        {
            var worn = new GearItem[GearTuning.SlotCount];
            worn[(int)GearSlot.Head] = GearItem.OfArmour(GearSlot.Head, Armour.Leather, Rarity.Common, 1);
            worn[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Common, 2);
            var two = ArmourSetRules.Evaluate(worn);
            Assert.AreEqual(ArmourSetKind.HunterLeather, two.DominantSet);
            Assert.AreEqual(2, two.Pieces);
            Assert.Greater(two.CritBonus, 0f);

            worn[(int)GearSlot.Hands] = GearItem.OfArmour(GearSlot.Hands, Armour.Leather, Rarity.Common, 3);
            worn[(int)GearSlot.Legs] = GearItem.OfArmour(GearSlot.Legs, Armour.Leather, Rarity.Common, 4);
            var four = ArmourSetRules.Evaluate(worn);
            Assert.AreEqual(4, four.Pieces);
            Assert.Greater(four.CritBonus, two.CritBonus);
            Assert.IsNotEmpty(ArmourSetRules.Name(four.DominantSet));
        }

        [Test]
        public void DressCountsAsTwoClothPieces()
        {
            var worn = new GearItem[GearTuning.SlotCount];
            worn[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Common, 1, style: 1);
            var s = ArmourSetRules.Evaluate(worn);
            Assert.AreEqual(ArmourSetKind.ArcaneCloth, s.DominantSet);
            Assert.AreEqual(2, s.Pieces);
        }
    }
}
