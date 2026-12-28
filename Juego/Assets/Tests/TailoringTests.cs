using System.IO;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Civil clothes (Tailoring.cs): recipes, the table's fee, the book of designs, wardrobes and the save.
    public class TailoringTests
    {
        static Guild NewGuild(int tailor = 1)
        {
            var g = new Guild
            {
                Copper = 1000, BossCopper = 100, Seed = 7, Day = 1,
                Story = NarrativeData.Parse(File.ReadAllText("Assets/Resources/Narrativa.json")),
                PlayerLook = new CharacterLook { Name = "Bruno" },
            };
            if (tailor > 0) g.SetBossMainJobLevel(MainJob.Tailor, tailor);
            return g;
        }

        static GarmentRecipe Shirt => Guild.RecipeOf(GearSlot.Chest, 0);

        [Test]
        public void EveryStyleHasMaterialsThatExistAndIsWorthMoreThanTheTable()
        {
            var story = NewGuild().Story;
            foreach (var (slot, styles) in new[] { (GearSlot.Head, 2), (GearSlot.Chest, 6), (GearSlot.Legs, 7), (GearSlot.Feet, 4), (GearSlot.Hands, 2) })
                for (int style = 0; style < styles; style++)
                {
                    var r = Guild.RecipeOf(slot, style);
                    Assert.IsNotNull(r, $"{slot} {style}");
                    Assert.IsTrue(r.Inputs.All(i => story.FindResource(i.resourceId) != null && i.units > 0), $"{slot} {style}");
                    Assert.Greater(Guild.GarmentValue(GearItem.OfGarment(slot, style, 5)), TailorTuning.TableFee);
                }
            Assert.AreEqual(30, Shirt.Value);
            CollectionAssert.AreEqual(new[] { (Guild.FlaxId, 4) }, Shirt.Inputs);
            Assert.AreEqual(0, Guild.GarmentValue(GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Common, 1)));
        }

        [Test]
        public void SewingSpendsTheMaterialsAndTheFeeAndKeepsTheChosenColour()
        {
            Assert.AreEqual("Falta el oficio", NewGuild(tailor: 0).SewBlocker(Shirt, true));
            var g = NewGuild();
            Assert.AreEqual("Faltan materiales", g.SewBlocker(Shirt, true));
            Assert.IsNull(g.SewGarment(Shirt, 9, 0, true, 1f));
            g.Stock[Guild.FlaxId] = 9;
            var made = g.SewGarment(Shirt, 9, 0x102030FF, true, 1f);
            Assert.AreEqual((GearSlot.Chest, 0, 9, 0x102030FFu), (made.Slot, made.Style, made.Seed, made.Tint));
            Assert.AreEqual((5, 98, 1002), (g.Stock[Guild.FlaxId], g.PlayerCopper, g.Copper));
            CollectionAssert.AreEqual(new[] { made }, g.PlayerGear.Wardrobe);
            g.BossCopper = 1;
            Assert.AreEqual("Falta dinero para la mesa", g.SewBlocker(Shirt, true));
            g.BossCopper = 100;
            while (g.PlayerGear.Wardrobe.Count < TailorTuning.WardrobeSize) g.PlayerGear.Wardrobe.Add(made);
            Assert.AreEqual("Ropero lleno", g.SewBlocker(Shirt, true));
        }

        [Test]
        public void ADesignIsKeptOnceUnderItsNameAndMakesTheSameGarment()
        {
            var g = NewGuild();
            var made = GearItem.OfGarment(GearSlot.Legs, 3, 77, 0xAA0000FF);
            Assert.IsNull(g.KeepDesign(made, "   "));
            var d = g.KeepDesign(made, "  Fiesta ");
            Assert.AreEqual(("Fiesta", 77, 0xAA0000FFu), (d.Name, d.Seed, d.Tint));
            Assert.IsNull(g.KeepDesign(made, "fiesta"), "the name is taken");
            Assert.IsNull(g.KeepDesign(GearItem.OfArmour(GearSlot.Legs, Armour.Cloth, Rarity.Common, 1), "Armadura"), "armour quality comes from its seed: not in the book");
            var other = g.KeepDesign(made, "Otra");
            Assert.IsFalse(g.RenameDesign(other, "FIESTA"));
            Assert.IsTrue(g.RenameDesign(d, "FIESTA"), "its own name in capitals");
            g.Stock[Guild.FlaxId] = 3;
            var again = g.SewGarment(Guild.RecipeOf(d.Slot, d.Style), d.Seed, d.Tint, true, 0f);
            Assert.AreEqual((made.Style, made.Seed, made.Tint), (again.Style, again.Seed, again.Tint));
        }

        [Test]
        public void WearingFromTheWardrobeSwapsAndLosesNothing()
        {
            var gear = BossGear.Starter();
            var was = gear.Civil[(int)GearSlot.Chest];
            var shirt = GearItem.OfGarment(GearSlot.Chest, 0, 3);
            Assert.IsFalse(Guild.WearFromWardrobe(gear.Civil, gear.Wardrobe, shirt), "not in it");
            gear.Wardrobe.Add(shirt);
            Assert.IsTrue(Guild.WearFromWardrobe(gear.Civil, gear.Wardrobe, shirt));
            Assert.AreSame(shirt, gear.Civil[(int)GearSlot.Chest]);
            CollectionAssert.AreEqual(new[] { was }, gear.Wardrobe);
            Assert.IsTrue(Guild.StoreInWardrobe(gear.Civil, gear.Wardrobe, GearSlot.Chest));
            Assert.IsFalse(Guild.StoreInWardrobe(gear.Civil, gear.Wardrobe, GearSlot.Chest), "nothing worn now");
            Assert.IsTrue(Guild.WearFromWardrobe(gear.Civil, gear.Wardrobe, was));
            CollectionAssert.AreEqual(new[] { shirt }, gear.Wardrobe);
        }

        [Test]
        public void WardrobesColoursAndDesignsSurviveTheSave()
        {
            var g = NewGuild();
            g.PlayerGear.Civil[(int)GearSlot.Chest] = GearItem.OfGarment(GearSlot.Chest, 0, 5, 0x112233FF);
            g.PlayerGear.Wardrobe.Add(GearItem.OfGarment(GearSlot.Legs, 3, 6, 0x445566FF));
            var ana = new Adventurer("Ana");
            ana.Wardrobe.Add(GearItem.OfGarment(GearSlot.Head, 1, 8, 0x778899FF));
            g.Adventurers.Add(ana);
            g.KeepDesign(g.PlayerGear.Wardrobe[0], "Fiesta");
            var back = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual((5, 0x112233FFu), (back.PlayerGear.Civil[(int)GearSlot.Chest].Seed, back.PlayerGear.Civil[(int)GearSlot.Chest].Tint));
            Assert.AreEqual((GearSlot.Legs, 3, 6, 0x445566FFu), (back.PlayerGear.Wardrobe.Single().Slot, back.PlayerGear.Wardrobe[0].Style, back.PlayerGear.Wardrobe[0].Seed, back.PlayerGear.Wardrobe[0].Tint));
            Assert.AreEqual(0x778899FFu, back.Adventurers.Single(a => a.Name == "Ana").Wardrobe.Single().Tint);
            var d = back.Designs.Single();
            Assert.AreEqual(("Fiesta", MainJob.Tailor, GearSlot.Legs, 3, 6, 0x445566FFu), (d.Name, d.Job, d.Slot, d.Style, d.Seed, d.Tint));

            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":93,\"Adventurers\":[{\"Name\":\"Ana\"}]}"));
            Assert.IsEmpty(old.Designs);
            Assert.IsEmpty(old.PlayerGear.Wardrobe);
            Assert.IsEmpty(old.Adventurers[0].Wardrobe);
        }
    }
}
