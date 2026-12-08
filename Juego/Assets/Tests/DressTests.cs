using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The dress (author, 2026-12-08): a cloth Chest in one with its skirt that takes the Legs armour slot too and counts as both.
    public class DressTests
    {
        static GearItem Dress(int seed = 12000, Rarity rarity = Rarity.Common) =>
            GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, rarity, seed, style: GearTuning.DressStyle);

        static GearItem Piece(GearSlot slot, Armour weight = Armour.Cloth, Rarity rarity = Rarity.Common, int seed = 12000) =>
            GearItem.OfArmour(slot, weight, rarity, seed);

        static Guild NewGuild() => new Guild
        {
            Copper = 100000, Seed = 42, Day = 1, BossAtShop = true, CrownArmourPack = true,
            Story = NarrativeData.Parse(File.ReadAllText("Assets/Resources/Narrativa.json")),
        };

        static Adventurer Add(Guild g, string name, AdventurerClass c, Gender sex = Gender.Female)
        {
            var a = new Adventurer(name) { Class = c, Gender = sex, Copper = 100000, Water = 1, Traits = new List<string>() };
            a.SetMainJobLevel(MainJob.Blacksmith, 1);
            g.Adventurers.Add(a);
            return a;
        }

        [Test]
        public void OnlyAClothChestOfTheDressStyleIsADress()
        {
            Assert.IsTrue(Dress().IsDress);
            Assert.IsFalse(Piece(GearSlot.Chest).IsDress, "the plain style");
            Assert.IsFalse(GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Common, 1, style: GearTuning.DressStyle).IsDress, "cloth only");
            Assert.IsFalse(GearItem.OfArmour(GearSlot.Legs, Armour.Cloth, Rarity.Common, 1, style: GearTuning.DressStyle).IsDress, "a Chest piece");
        }

        [Test]
        public void ADressWeighsDefendsAndCostsAsChestPlusLegs()
        {
            foreach (var r in new[] { Rarity.Common, Rarity.Rare })
            {
                GearItem dress = Dress(12000, r), chest = Piece(GearSlot.Chest, rarity: r), legs = Piece(GearSlot.Legs, rarity: r);
                Assert.AreEqual(chest.PhysicalDefence + legs.PhysicalDefence, dress.PhysicalDefence, 1e-4);
                Assert.AreEqual(chest.MagicalDefence + legs.MagicalDefence, dress.MagicalDefence, 1e-4);
                Assert.AreEqual(chest.Kg + legs.Kg, dress.Kg, 1e-4);
                Assert.AreEqual(Guild.ArmourValue(chest) + Guild.ArmourValue(legs), Guild.ArmourValue(dress), 1, "one copper of rounding");
            }
            Assert.AreEqual(0f, GearTuning.DressBonusShare, "no bonus for now (author)");
            var set = WornArmour.Set(new[] { null, Dress(), null, null, Piece(GearSlot.Feet, Armour.Leather) });
            Assert.AreEqual(Armour.Cloth, set.weight, "a dress counts as two pieces: cloth beats one leather piece");
        }

        [Test]
        public void ADressTakesTheLegsArmourOffAndLegsArmourTheDress()
        {
            var gear = new BossGear();
            var legs = Piece(GearSlot.Legs);
            var civil = GearItem.OfGarment(GearSlot.Legs, 1, 0);
            gear.Armour[(int)GearSlot.Legs] = legs;
            gear.Civil[(int)GearSlot.Legs] = civil;
            var dress = Dress();
            gear.Backpack[0] = dress;
            Assert.IsTrue(gear.Equip(0));
            Assert.AreSame(dress, gear.Armour[(int)GearSlot.Chest]);
            Assert.IsNull(gear.Armour[(int)GearSlot.Legs]);
            Assert.AreSame(civil, gear.Civil[(int)GearSlot.Legs], "civil legs stay free");
            Assert.IsTrue(gear.Backpack.Contains(legs));

            int at = System.Array.IndexOf(gear.Backpack, legs);
            Assert.IsTrue(gear.Equip(at));
            Assert.AreSame(legs, gear.Armour[(int)GearSlot.Legs]);
            Assert.IsNull(gear.Armour[(int)GearSlot.Chest], "Legs armour takes the dress off");
            Assert.IsTrue(gear.Backpack.Contains(dress));
        }

        [Test]
        public void ADressOverChestAndLegsNeedsRoomForBoth()
        {
            var gear = new BossGear();
            GearItem chest = Piece(GearSlot.Chest), legs = Piece(GearSlot.Legs), dress = Dress();
            gear.Armour[(int)GearSlot.Chest] = chest;
            gear.Armour[(int)GearSlot.Legs] = legs;
            for (int i = 0; i < gear.Backpack.Length; i++) gear.Backpack[i] = GearItem.OfResource("lino", 1);
            gear.Backpack[0] = dress;
            Assert.IsFalse(gear.Equip(0), "two pieces come off and only one cell frees");
            Assert.AreSame(chest, gear.Armour[(int)GearSlot.Chest]);
            Assert.AreSame(legs, gear.Armour[(int)GearSlot.Legs]);
            gear.Backpack[1] = null;
            Assert.IsTrue(gear.Equip(0));
            Assert.AreSame(dress, gear.Armour[(int)GearSlot.Chest]);
            Assert.IsTrue(gear.Backpack.Contains(chest) && gear.Backpack.Contains(legs));
        }

        [Test]
        public void AdventurersWeighADressAgainstChestAndLegsAndNeverPutLegsUnderIt()
        {
            var g = NewGuild();
            var a = Add(g, "Ana", AdventurerClass.Healer);
            foreach (var slot in new[] { GearSlot.Head, GearSlot.Hands, GearSlot.Feet }) a.Armour[(int)slot] = Piece(slot, rarity: Rarity.Epic);
            a.Armour[(int)GearSlot.Chest] = Piece(GearSlot.Chest, rarity: Rarity.Rare);
            a.Armour[(int)GearSlot.Legs] = Piece(GearSlot.Legs, rarity: Rarity.Rare);
            // A Rare dress is no better than a Rare chest plus Rare legs.
            g.ArmourSaleList.Add(new ArmourOffer { Piece = Dress(12000, Rarity.Rare), Price = 10 });
            Assert.IsFalse(g.TryBuyArmour(a, out _, out _));
            g.ArmourSaleList.Clear();
            var epic = Dress(12000, Rarity.Epic);
            g.ArmourSaleList.Add(new ArmourOffer { Piece = epic, Price = 10 });
            Assert.IsTrue(g.TryBuyArmour(a, out var bought, out _));
            Assert.AreSame(epic, bought);
            Assert.AreSame(epic, a.Armour[(int)GearSlot.Chest]);
            Assert.IsNull(a.Armour[(int)GearSlot.Legs], "the legs piece left with the chest");
            g.ArmourSaleList.Add(new ArmourOffer { Piece = Piece(GearSlot.Legs, rarity: Rarity.Mythic), Price = 10 });
            Assert.IsFalse(g.TryBuyArmour(a, out _, out _), "no Legs armour under a dress");
            Assert.IsNull(a.Armour[(int)GearSlot.Legs]);
        }

        [Test]
        public void ADressIsSewnFromTheChestAndTheLegsMaterials()
        {
            var recipe = Guild.ArmourRecipes.First(r => r.Job == MainJob.Tailor && r.Rarity == Rarity.Common);
            var chest = recipe.Inputs(GearSlot.Chest).ToDictionary(i => i.resourceId, i => i.units);
            var legs = recipe.Inputs(GearSlot.Legs).ToDictionary(i => i.resourceId, i => i.units);
            foreach (var (id, units) in recipe.Inputs(GearSlot.Chest, GearTuning.DressStyle))
                Assert.AreEqual(chest[id] + legs[id], units, id);
            var g = NewGuild();
            var leather = Guild.ArmourRecipes.First(r => r.Job == MainJob.Tanner);
            Assert.AreEqual("No se puede fabricar", g.ArmourCraftBlocker(leather, Armour.Leather, GearSlot.Chest, false, GearTuning.DressStyle), "a dress is cloth");
            Assert.AreEqual("No se puede fabricar", g.ArmourCraftBlocker(recipe, Armour.Cloth, GearSlot.Legs, false, GearTuning.DressStyle), "a dress is a Chest piece");
        }

        [Test]
        public void FoundClothChestsComeAsDressesAboutHalfTheTime()
        {
            var rng = new System.Random(5);
            int dresses = Enumerable.Range(0, 2000).Count(_ => GearTuning.RollStyle(GearSlot.Chest, Armour.Cloth, rng) == GearTuning.DressStyle);
            Assert.AreEqual(1000, dresses, 80);
            Assert.AreEqual(0, GearTuning.RollStyle(GearSlot.Chest, Armour.Leather, rng));
            Assert.AreEqual(0, GearTuning.RollStyle(GearSlot.Legs, Armour.Cloth, rng));
        }

        [Test]
        public void OlderSavesPutWomenArchersTunicsIntoDresses()
        {
            var g = NewGuild();
            var tunic = Add(g, "Ana", AdventurerClass.Marksman);         // seed 12000: look 0, a tunic
            var crop = Add(g, "Bea", AdventurerClass.Marksman);          // seed 12001: look 1, a crop top
            var man = Add(g, "Ciro", AdventurerClass.Marksman, Gender.Male);
            var mage = Add(g, "Dana", AdventurerClass.Sorcerer);
            foreach (var a in new[] { tunic, man, mage })
            {
                a.Armour[(int)GearSlot.Chest] = Piece(GearSlot.Chest);
                a.Armour[(int)GearSlot.Legs] = Piece(GearSlot.Legs, seed: 7);
            }
            crop.Armour[(int)GearSlot.Chest] = Piece(GearSlot.Chest, seed: 12001);
            crop.Armour[(int)GearSlot.Legs] = Piece(GearSlot.Legs, seed: 7);
            string now = SaveFormat.Write(SaveFormat.Capture(g));
            string old = now.Replace($"\"Version\":{SaveFormat.Version}", "\"Version\":78");
            StringAssert.Contains("\"Version\":78", old);

            var r = SaveFormat.Restore(SaveFormat.Read(old));
            Adventurer Of(string n) => r.Adventurers.Single(x => x.Name == n);
            var ana = Of("Ana");
            Assert.IsTrue(ana.Armour[(int)GearSlot.Chest].IsDress);
            Assert.AreEqual(12000, ana.Armour[(int)GearSlot.Chest].Seed, "the same look");
            Assert.IsNull(ana.Armour[(int)GearSlot.Legs]);
            Assert.AreEqual(100000 + Guild.MerchantArmourPay(Piece(GearSlot.Legs, seed: 7)), ana.Copper, "her old legs went to the merchant");
            foreach (var n in new[] { "Bea", "Ciro", "Dana" })
            {
                Assert.IsFalse(Of(n).Armour[(int)GearSlot.Chest].IsDress, n);
                Assert.IsNotNull(Of(n).Armour[(int)GearSlot.Legs], n);
            }

            var again = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(r))));
            Assert.IsTrue(again.Adventurers.Single(x => x.Name == "Ana").Armour[(int)GearSlot.Chest].IsDress, "the dress survives a new save");
            Assert.IsFalse(again.Adventurers.Single(x => x.Name == "Bea").Armour[(int)GearSlot.Chest].IsDress, "79 converts nothing more");
        }
    }
}
