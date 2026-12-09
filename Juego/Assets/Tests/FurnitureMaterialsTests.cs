using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Paying for decorations with the guild's stock (Core/FurnitureMaterials.cs, author 2026-12-07).
    public class FurnitureMaterialsTests
    {
        [Test]
        public void PaysTheWholeBillOrNothing()
        {
            var g = new Guild();
            g.Stock[Guild.WoodId] = 10;
            g.Stock["mineral_hierro"] = 3;
            Assert.IsFalse(FurnitureMaterials.Pay(g, "TreasureChest")); // 6 wood + 4 iron: one iron short
            Assert.AreEqual(10, g.Stock[Guild.WoodId]);
            Assert.AreEqual(3, g.Stock["mineral_hierro"]);
            g.Stock["mineral_hierro"] = 4;
            Assert.IsTrue(FurnitureMaterials.Pay(g, "TreasureChest"));
            Assert.AreEqual(4, g.Stock[Guild.WoodId]);
            Assert.IsFalse(g.Stock.ContainsKey("mineral_hierro"));
        }

        [Test]
        public void WoodAndStoneBenchesAreSeparateAndMagicIsCopperOnly()
        {
            Assert.AreEqual(Guild.WoodId, FurnitureMaterials.Of("PlazaBench")[0].Id);
            Assert.AreEqual(Guild.StoneId, FurnitureMaterials.Of("StoneBench")[0].Id);
            Assert.AreEqual(0, FurnitureMaterials.Of("ManaLamp").Count);
            Assert.AreEqual(0, FurnitureMaterials.Of("RealmOrb").Count);
            Assert.IsFalse(FurnitureMaterials.Pay(new Guild(), "RealmOrb"));
        }
    }
}
