using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The civil accessories of the Boss (Stockings and Gloves slots): equip, one-side option and the save (versions 45 and 48).
    public class AccessoryTests
    {
        const uint Black = 0x131316FF;
        const uint SkyBlue = 0x8CCCF2FF;
        const uint Pink = 0xF794B8FF;

        static GearItem Stockings(int type = 11) => GearItem.OfStockings(type, Black, SkyBlue, Pink, Pink);

        [Test]
        public void StockingsEquipInTheirOwnSlotAndComeBack()
        {
            var gear = new BossGear();
            var pair = Stockings();
            Assert.IsTrue(gear.TryAddToBackpack(pair));
            int cell = System.Array.IndexOf(gear.Backpack, pair);
            Assert.IsTrue(gear.Equip(cell));
            Assert.AreSame(pair, gear.Civil[(int)GearSlot.Stockings]);
            Assert.IsNull(gear.Backpack[cell]);
            Assert.IsTrue(gear.Armour.All(x => x == null), "an accessory is not armour");

            var other = Stockings(2);
            gear.TryAddToBackpack(other);
            Assert.IsTrue(gear.Equip(System.Array.IndexOf(gear.Backpack, other)));
            Assert.AreSame(other, gear.Civil[(int)GearSlot.Stockings]);
            Assert.Contains(pair, gear.Backpack, "the displaced pair goes back to the bag");

            Assert.IsTrue(gear.Unequip(GearSlot.Stockings, true));
            Assert.IsNull(gear.Civil[(int)GearSlot.Stockings]);
            Assert.IsFalse(gear.Unequip(GearSlot.Gloves, true), "nothing to take off");
            Assert.IsFalse(gear.Unequip(GearSlot.Stockings, false), "stockings are never armour");
        }

        [Test]
        public void StockingsHaveNoRarityAndNoDefence()
        {
            var pair = Stockings();
            Assert.AreEqual(GearKind.Garment, pair.Kind);
            Assert.AreEqual(Rarity.Common, pair.Rarity);
            Assert.AreEqual(0f, pair.PhysicalDefence);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => GearItem.OfArmour(GearSlot.Stockings, Armour.Cloth, Rarity.Common, 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => GearItem.OfStockings(-1, Black));
        }

        [Test]
        public void SaveRoundTripKeepsTypeColoursAndSides()
        {
            var g = new Guild();
            g.PlayerGear.Civil[(int)GearSlot.Stockings] = Stockings(12);
            g.PlayerGear.StockingSides = 2;
            Assert.IsTrue(g.PlayerGear.TryAddToBackpack(GearItem.OfStockings(0, 0xCC9E80FF)));

            var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)))).PlayerGear;

            var worn = loaded.Civil[(int)GearSlot.Stockings];
            Assert.IsNotNull(worn);
            Assert.AreEqual(GearSlot.Stockings, worn.Slot);
            Assert.AreEqual(12, worn.Style);
            Assert.AreEqual((Black, SkyBlue, Pink, Pink), (worn.Tint, worn.Tint2, worn.BandTint, worn.BowTint));
            Assert.AreEqual(2, loaded.StockingSides);
            var bagged = loaded.Backpack.First(x => x != null && x.Slot == GearSlot.Stockings);
            Assert.AreEqual((0, 0xCC9E80FFu, 0u), (bagged.Style, bagged.Tint, bagged.Tint2));
            Assert.IsNull(loaded.Civil[(int)GearSlot.Gloves]);
        }

        [Test]
        public void GlovesEquipInTheirOwnSlotAndSaveTheirSevenColoursAndSides()
        {
            var gear = new BossGear();
            var pair = GearItem.OfGloves(5, 0x11u, 0x22u, 0x33u, 0x44u, 0x55u, 0x66u, 0x77u);
            Assert.AreEqual(Rarity.Common, pair.Rarity);
            Assert.IsTrue(gear.TryAddToBackpack(pair));
            Assert.IsTrue(gear.Equip(System.Array.IndexOf(gear.Backpack, pair)));
            Assert.AreSame(pair, gear.Civil[(int)GearSlot.Gloves]);
            Assert.IsNull(gear.Civil[(int)GearSlot.Stockings]);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => GearItem.OfGloves(-1, Black));

            var g = new Guild();
            g.PlayerGear.Civil[(int)GearSlot.Gloves] = pair;
            g.PlayerGear.GloveSides = 1;
            g.PlayerGear.StockingSides = 2;
            var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)))).PlayerGear;

            var worn = loaded.Civil[(int)GearSlot.Gloves];
            Assert.AreEqual(GearSlot.Gloves, worn.Slot);
            Assert.AreEqual(5, worn.Style);
            Assert.AreEqual(new uint[] { 0x11, 0x22, 0x33, 0x44, 0x55, 0x66, 0x77 },
                new[] { worn.Tint, worn.Tint2, worn.BandTint, worn.CuffTint, worn.TrimTint, worn.MetalTint, worn.LeatherTint });
            Assert.AreEqual((1, 2), (loaded.GloveSides, loaded.StockingSides), "each accessory keeps its own side");
        }

        [Test]
        public void Version44SaveLoadsWithoutAccessories()
        {
            // A version 44 save: five civil entries, no colours and no sides field.
            const string json = "{\"Version\":44,\"PlayerGear\":{\"Backpack\":[],\"Armour\":[],\"Civil\":[null,{\"Kind\":2,\"Slot\":1,\"Style\":1,\"Seed\":7},null,null,null]}}";
            var data = SaveFormat.Read(json);
            Assert.AreEqual(SaveFormat.Version, data.Version);

            var gear = SaveFormat.Restore(data).PlayerGear;
            Assert.AreEqual(GearSlot.Chest, gear.Civil[(int)GearSlot.Chest].Slot, "the old garment stays");
            Assert.IsNull(gear.Civil[(int)GearSlot.Stockings]);
            Assert.IsNull(gear.Civil[(int)GearSlot.Gloves]);
            Assert.AreEqual(0, gear.StockingSides, "both legs");
        }

        [Test]
        public void TheBossStartsInHisOwnClothesAndTakingThemOffIsSaved()
        {
            var g = new Guild();
            var civil = g.PlayerGear.Civil;
            Assert.AreEqual(GearTuning.BossShirtStyle, civil[(int)GearSlot.Chest].Style);
            Assert.AreEqual(GearTuning.BossTrousersStyle, civil[(int)GearSlot.Legs].Style);
            Assert.AreEqual(GearTuning.BossBootsStyle, civil[(int)GearSlot.Feet].Style);

            foreach (var slot in new[] { GearSlot.Chest, GearSlot.Legs, GearSlot.Feet })
                Assert.IsTrue(g.PlayerGear.Unequip(slot, true));
            var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)))).PlayerGear;
            Assert.IsTrue(loaded.Civil.All(x => x == null), "a current save keeps the Boss undressed");
            Assert.AreEqual(3, loaded.Backpack.Count(x => x != null && x.Kind == GearKind.Garment));
        }

        [Test]
        public void AnOlderSaveGetsTheBossClothesOnlyInItsEmptySlots()
        {
            const string json = "{\"Version\":52,\"PlayerGear\":{\"Backpack\":[],\"Armour\":[],\"Civil\":[null,{\"Kind\":2,\"Slot\":1,\"Style\":1,\"Seed\":7},null,null,null,null,null]}}";
            var civil = SaveFormat.Restore(SaveFormat.Read(json)).PlayerGear.Civil;
            Assert.AreEqual(1, civil[(int)GearSlot.Chest].Style, "the worn shirt stays");
            Assert.AreEqual(GearTuning.BossTrousersStyle, civil[(int)GearSlot.Legs].Style);
            Assert.AreEqual(GearTuning.BossBootsStyle, civil[(int)GearSlot.Feet].Style);
            Assert.IsNull(civil[(int)GearSlot.Head]);
        }

        [Test]
        public void AnOutOfRangeSidesValueFallsBackToBothLegs()
        {
            var g = new Guild();
            g.PlayerGear.StockingSides = 9; // a hand-edited file
            var loaded = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)))).PlayerGear;
            Assert.AreEqual(0, loaded.StockingSides);
        }
    }
}
