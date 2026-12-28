using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Making armour (ArmourCrafting.cs): recipes and their cost, quality by job level, the player's bench, NPC shops and the save.
    public class ArmourCraftingTests
    {
        static Guild NewGuild() => new Guild
        {
            Copper = 100000, BossCopper = 100000, Seed = 7, Day = 1, BossAtShop = true,
            Story = NarrativeData.Parse(File.ReadAllText("Assets/Resources/Narrativa.json")),
            PlayerLook = new CharacterLook { Name = "Bruno", Alias = "Mano Firme" },
        };

        // The first recipe of that job and rarity: the wolf pelt and flax ones, listed before the hide and wool ones.
        static ArmourRecipe Recipe(MainJob job, Rarity rarity = Rarity.Common) => Guild.ArmourRecipes.First(r => r.Job == job && r.Rarity == rarity);

        static Adventurer Add(Guild g, string name, AdventurerClass c = AdventurerClass.Knight, int copper = 100000)
        {
            var a = new Adventurer(name) { Class = c, Copper = copper, Water = 1, Traits = new List<string>(), Alias = "Apodo de " + name };
            g.Adventurers.Add(a);
            return a;
        }

        static Home Smithy(Guild g, int jobLevel = 1)
        {
            var smith = Add(g, "Herrera");
            smith.SetMainJobLevel(MainJob.Blacksmith, jobLevel);
            g.SetPlotUse(0, true);
            Assert.IsTrue(g.BuyShopPlot(smith, 0, 1));
            var shop = g.ShopOf(smith);
            Assert.AreEqual(Trade.Smith, shop.Trade);
            return shop;
        }

        // Every slot of every recipe, all materials known and not given away: not even the best piece, made of the Crown's materials and
        // sold to the travelling merchant, pays for itself (the Crown charges 25 % over the list, and prices move up to 15 % a day).
        [Test]
        public void MaterialsCostAtLeastTheMinimumShareOfThePiece()
        {
            var story = NewGuild().Story;
            foreach (var r in Guild.ArmourRecipes)
                foreach (var slot in ArmouryTuning.BuyOrder)
                {
                    string what = $"{r.Job} {r.Rarity} {slot}";
                    Assert.IsTrue(r.Inputs(slot).All(i => story.FindResource(i.resourceId) != null), what);
                    int cost = r.Inputs(slot).Sum(i => story.FindResource(i.resourceId).Price * i.units);
                    int worth = Guild.ArmourValue(GearItem.OfArmour(slot, r.Weights[0], r.Rarity, ArmouryTuning.CrownSeed));
                    Assert.GreaterOrEqual(cost, worth * ArmourCraftTuning.MinCostShare, what);
                    double best = worth * Math.Pow(ArmouryTuning.QualityMax / ArmouryTuning.QualityMin, ArmouryTuning.PriceExponent);
                    Assert.Greater(cost * (100 + ShowcaseTuning.ResourceCrownMarkup) / 100.0 * (1 - Guild.PriceSwing), best * Guild.MerchantWeaponShare, what);
                }
        }

        [Test]
        public void EachWeightHasItsJobAndTheMaterialGivesTheRarity()
        {
            Assert.AreEqual(MainJob.Blacksmith, Guild.ArmourRecipes.Single(r => r.Weights.Contains(Armour.Plate) && r.Rarity == Rarity.Common).Job);
            Assert.IsTrue(Recipe(MainJob.Blacksmith).Weights.Contains(Armour.Mail));
            CollectionAssert.AreEqual(new[] { Armour.Leather }, Recipe(MainJob.Tanner).Weights);
            CollectionAssert.AreEqual(new[] { Armour.Cloth }, Recipe(MainJob.Tailor).Weights);
            Assert.AreEqual(Rarity.Rare, Guild.ArmourRecipes.Single(r => r.MainMaterial == "seda_arana").Rarity);
        }

        [Test]
        public void TheJobLevelRaisesTheQuality()
        {
            Assert.AreEqual((0.88f, 1.00f), Guild.ArmourQualityRange(1));
            var master = Guild.ArmourQualityRange(100);
            Assert.AreEqual(1.05f, master.min, 1e-5f);
            Assert.AreEqual(1.15f, master.max, 1e-5f);
            foreach (int level in new[] { 1, 50, 100 })
            {
                var g = NewGuild();
                g.SetBossMainJobLevel(MainJob.Tailor, level);
                var (min, max) = Guild.ArmourQualityRange(level);
                for (int i = 0; i < 30; i++)
                {
                    g.SetBossMainJobLevel(MainJob.Tailor, 0); // making teaches: back to the level
                    g.SetBossMainJobLevel(MainJob.Tailor, level);
                    g.Stock[Guild.FlaxId] = 7;
                    g.ArmourStorage.Clear();
                    var piece = g.CraftArmour(Recipe(MainJob.Tailor), Armour.Cloth, GearSlot.Chest, true, new Random(i));
                    Assert.That(piece.Quality, Is.InRange(min, max));
                }
            }
        }

        [Test]
        public void TheJobLevelOpensEachRarityAndMythicIsNeverMade()
        {
            Assert.AreEqual(1, ArmourCraftTuning.LevelFor(Rarity.Uncommon));
            Assert.AreEqual(ArmourCraftTuning.RareLevel, ArmourCraftTuning.LevelFor(Rarity.Rare));
            Assert.AreEqual(int.MaxValue, ArmourCraftTuning.LevelFor(Rarity.Epic));
            Assert.AreEqual(int.MaxValue, ArmourCraftTuning.LevelFor(Rarity.Legendary));
            Assert.AreEqual(int.MaxValue, ArmourCraftTuning.LevelFor(Rarity.Mythic));
            Assert.AreEqual(Rarity.Rare, ArmourCraftTuning.BestAt(ShowcaseTuning.MaxMainJobLevel));
            var silk = Guild.ArmourRecipes.Single(r => r.MainMaterial == "seda_arana");
            var g = NewGuild();
            g.Stock["seda_arana"] = 40;
            g.Stock["flor_lunar"] = 10;
            g.SetBossMainJobLevel(MainJob.Tailor, ArmourCraftTuning.RareLevel - 1);
            Assert.AreEqual($"Requiere Oficial (nivel {ArmourCraftTuning.RareLevel})", g.ArmourCraftBlocker(silk, Armour.Cloth, GearSlot.Chest, true));
            g.SetBossMainJobLevel(MainJob.Tailor, ArmourCraftTuning.RareLevel);
            Assert.IsNull(g.ArmourCraftBlocker(silk, Armour.Cloth, GearSlot.Chest, true));

            // a beginner tailor makes the Uncommon (the sorceress dress on a woman mage)
            var uncommon = Guild.ArmourRecipes.Single(r => r.Job == MainJob.Tailor && r.Rarity == Rarity.Uncommon);
            g.SetBossMainJobLevel(MainJob.Tailor, 1);
            g.Stock["lana"] = 14;
            Assert.AreEqual(Rarity.Uncommon, g.CraftArmour(uncommon, Armour.Cloth, GearSlot.Chest, true, new Random(1))?.Rarity);
        }

        [Test]
        public void ThePlayerMakesAPieceFromTheBackpackOrForTheGuildFromItsStoreroom()
        {
            var g = NewGuild();
            var recipe = Recipe(MainJob.Blacksmith);
            Assert.AreEqual("Falta el oficio", g.ArmourCraftBlocker(recipe, Armour.Plate, GearSlot.Chest, false));
            g.PlayerGear.AddResource(ShowcaseTuning.SmithBookId, 1);
            Assert.IsTrue(g.ReadJobBook(ShowcaseTuning.SmithBookId));
            g.PlayerGear.AddResource("mineral_hierro", 4);
            g.PlayerGear.AddResource("carbon", 2);
            Assert.AreEqual("Faltan materiales", g.ArmourCraftBlocker(recipe, Armour.Plate, GearSlot.Chest, false));
            Assert.IsNull(g.CraftArmour(recipe, Armour.Plate, GearSlot.Chest, false, new Random(1)));
            Assert.AreEqual(4, g.PlayerGear.CountResource("mineral_hierro"), "nothing is spent");
            g.PlayerGear.AddResource("carbon", 1);
            Assert.AreEqual("No se puede fabricar", g.ArmourCraftBlocker(recipe, Armour.Leather, GearSlot.Chest, false));

            var piece = g.CraftArmour(recipe, Armour.Plate, GearSlot.Chest, false, new Random(1));
            Assert.AreEqual((GearSlot.Chest, Armour.Plate, Rarity.Common, "Mano Firme"), (piece.Slot, piece.Weight, piece.Rarity, piece.Maker));
            CollectionAssert.Contains(g.PlayerGear.Backpack, piece);
            Assert.AreEqual((0, 0), (g.PlayerGear.CountResource("mineral_hierro"), g.PlayerGear.CountResource("carbon")));
            Assert.AreEqual(ArmourCraftTuning.ExperiencePerPiece, g.PlayerMainJobExperience(MainJob.Blacksmith));

            g.Stock["mineral_hierro"] = 5;
            g.Stock["carbon"] = 3;
            var stored = g.CraftArmour(recipe, Armour.Mail, GearSlot.Chest, true, new Random(2));
            CollectionAssert.AreEqual(new[] { stored }, g.ArmourStorage);
            Assert.AreEqual(1, g.Stock["mineral_hierro"]);
            Assert.IsFalse(g.Stock.ContainsKey("carbon"));
        }

        [Test]
        public void AFullBackpackMakesNothingUnlessItsMaterialsFreeACell()
        {
            var g = NewGuild();
            g.SetBossMainJobLevel(MainJob.Tanner, 1);
            g.PlayerGear.AddResource("piel_lobo", 2);
            while (g.PlayerGear.FreeCells > 0) g.PlayerGear.TryAddToBackpack(GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Common, 1));
            Assert.AreEqual("Mochila llena", g.ArmourCraftBlocker(Recipe(MainJob.Tanner), Armour.Leather, GearSlot.Feet, false));
            Assert.IsNotNull(g.CraftArmour(Recipe(MainJob.Tanner), Armour.Leather, GearSlot.Legs, false, new Random(1)), "both hides leave their cell");
        }

        [Test]
        public void AnNpcSmithMakesAPieceADayAndSellsItToAdventurersAndThePlayer()
        {
            var g = NewGuild();
            var shop = Smithy(g);
            shop.ShopStock["mineral_hierro"] = 20;
            shop.ShopStock["carbon"] = 20;
            g.Advance(Guild.DaySeconds, new Random(3), (r, d, n) => "Contrato");
            var piece = shop.Armour.Single();
            Assert.Contains(piece.Weight, new[] { Armour.Mail, Armour.Plate });
            Assert.AreEqual((Rarity.Common, "Apodo de Herrera"), (piece.Rarity, piece.Maker));
            Assert.Greater(shop.Owner.MainJobExperience(MainJob.Blacksmith), 0);

            var knight = Add(g, "Dama");
            int smith = shop.Owner.Copper, worth = Guild.ArmourValue(piece);
            var (bought, seller, price) = g.BuyArmourAtShop(knight).Value;
            Assert.AreEqual((piece, shop.Owner, worth), (bought, seller, price));
            Assert.AreEqual(piece, knight.Armour[(int)piece.Slot]);
            Assert.AreEqual(smith + worth - Kingdoms.ApplySaleTax(g.Kingdom, worth), shop.Owner.Copper);
            Assert.IsEmpty(shop.Armour);
            Assert.IsNull(g.BuyArmourAtShop(knight));

            for (int i = 0; i < 10; i++)
            {
                shop.ShopStock["mineral_hierro"] = shop.ShopStock["carbon"] = 15;
                g.Advance(Guild.DaySeconds, new Random(i), (r, d, n) => "Contrato");
            }
            Assert.AreEqual(ArmourCraftTuning.ShopDeposit, shop.Armour.Count);
            var other = shop.Armour[0];
            int boss = g.BossCopper;
            Assert.IsTrue(g.PlayerBuysShopArmour(shop, other));
            Assert.AreEqual(boss - Guild.ArmourValue(other), g.BossCopper);
            CollectionAssert.Contains(g.PlayerGear.Backpack, other);
            Assert.IsFalse(g.PlayerBuysShopArmour(shop, other));
        }

        [Test]
        public void ASmithWhoNeverLearntTheJobMakesNoArmourAndWantsItsBook()
        {
            var g = NewGuild();
            var shop = Smithy(g);
            shop.Owner.SetMainJobLevel(MainJob.Blacksmith, 0);
            shop.ShopStock["mineral_hierro"] = 20;
            shop.ShopStock["carbon"] = 20;
            g.Advance(Guild.DaySeconds, new Random(3), (r, d, n) => "Contrato");
            Assert.IsEmpty(shop.Armour);
            Assert.AreEqual(Guild.WantsCookBook(shop.Owner) ? ShowcaseTuning.CookBookId : ShowcaseTuning.SmithBookId, g.WantedBook(shop.Owner));
        }

        [Test]
        public void SomeNpcsBuyACraftersBookAndOpenItsShopWithADownPayment()
        {
            var g = NewGuild().WithShelves(ShowcaseTuning.TailorBookId);
            string name = Enumerable.Range(0, 1000).Select(i => $"Aprendiz {i}").First(n => g.WantedBook(new Adventurer(n)) == ShowcaseTuning.TailorBookId);
            var a = Add(g, name);
            Assert.IsFalse(Guild.IsMerchant(a));
            Assert.IsTrue(g.TryBuyJobBook(a));
            Assert.AreEqual(1, a.MainJobLevel(MainJob.Tailor));
            Assert.IsTrue(Guild.IsMerchant(a));
            Assert.AreEqual(Trade.Tailor, Guild.TradeOf(a));
        }

        [Test]
        public void TheSaveKeepsWhoMadeAPieceAndAShopsArmour()
        {
            var g = NewGuild();
            var shop = Smithy(g);
            var piece = GearItem.OfArmour(GearSlot.Chest, Armour.Plate, Rarity.Uncommon, 9, "la Fragua");
            shop.Armour.Add(piece);
            var data = SaveFormat.Capture(g);
            var back = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data)));
            var made = back.Homes.Single(h => h.IsShop).Armour.Single();
            Assert.AreEqual(("la Fragua", piece.Quality, Rarity.Uncommon), (made.Maker, made.Quality, made.Rarity));
            data.Version = 68;
            Assert.IsEmpty(SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data))).Homes.Single(h => h.IsShop).Armour, "older saves: none");
        }

        [Test]
        public void APieceMadeByHandLandsWhereTheWorkEarned()
        {
            for (int i = 0; i < 12; i++)
            {
                var g = NewGuild();
                g.SetBossMainJobLevel(MainJob.Tailor, 1);
                g.Stock[Guild.FlaxId] = 7;
                var (min, max) = Guild.ArmourQualityRange(1);
                float score = i / 11f;
                var piece = g.CraftArmour(Recipe(MainJob.Tailor), Armour.Cloth, GearSlot.Chest, true, new Random(i), 0, score);
                Assert.AreEqual(min + (max - min) * score, piece.Quality, ArmourCraftTuning.HandSpread + 0.0001f);
                Assert.That(piece.Quality, Is.InRange(min, max));
            }
        }
    }
}
