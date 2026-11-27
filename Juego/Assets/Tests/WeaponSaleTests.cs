using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class WeaponSaleTests
    {
        static Weapon StrongSword(int damageMin, Rarity rarity = Rarity.Common)
        {
            for (int i = 1; i < 200; i++)
            {
                var w = WeaponGenerator.Generate(WeaponFamily.Sword, i, null, rarity);
                if (w.Damage >= damageMin) return w;
            }
            var fallback = WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, rarity);
            fallback.Damage = damageMin;
            return fallback;
        }

        static (Weapon weapon, Adventurer seller, int price)? TryBuy(Guild g, Adventurer buyer, int maxSeeds = 100)
        {
            for (int seed = 1; seed <= maxSeeds; seed++)
            {
                var sale = g.BuyWeapon(buyer, new Random(seed));
                if (sale.HasValue) return sale;
            }
            return null;
        }

        [Test]
        public void PutOnSaleAndTakeOffSaleMoveWeaponsAndRespectCapacity()
        {
            var g = new Guild();
            var outside = WeaponGenerator.Generate(WeaponFamily.Sword, 1);

            Assert.IsFalse(g.PutOnSale(null, 50));
            Assert.IsFalse(g.PutOnSale(outside, 50), "cannot put on sale if not in Storage");

            g.Storage.Add(outside);
            Assert.IsFalse(g.PutOnSale(outside, 0), "price must be at least 1");
            Assert.AreEqual(1, g.Storage.Count);

            Assert.IsTrue(g.PutOnSale(outside, 50));
            Assert.AreEqual(0, g.Storage.Count);
            Assert.AreEqual(1, g.SaleList.Count);
            Assert.AreSame(outside, g.SaleList[0].Weapon);
            Assert.AreEqual(50, g.SaleList[0].Price);

            for (int i = 1; i < g.SaleListCapacity; i++)
            {
                var w = WeaponGenerator.Generate(WeaponFamily.Sword, i + 10, null, Rarity.Common); // Rare+ needs appraisal
                g.Storage.Add(w);
                Assert.IsTrue(g.PutOnSale(w, 40 + i));
            }
            Assert.AreEqual(g.SaleListCapacity, g.SaleList.Count);

            var extra = WeaponGenerator.Generate(WeaponFamily.Sword, 99);
            g.Storage.Add(extra);
            Assert.IsFalse(g.PutOnSale(extra, 60), "cannot exceed SaleListCapacity");
            Assert.AreEqual(1, g.Storage.Count);

            Assert.IsFalse(g.TakeOffSale(extra));
            Assert.IsTrue(g.TakeOffSale(outside));
            Assert.AreEqual(g.SaleListCapacity - 1, g.SaleList.Count);
            Assert.AreEqual(2, g.Storage.Count);
            Assert.IsTrue(g.Storage.Contains(outside));
        }

        [Test]
        public void SuggestedPriceUsesMarkupWhenAppraisedAndMedianWhenUnappraised()
        {
            var g = new Guild();
            var rare = WeaponGenerator.Generate(WeaponFamily.Sword, 5, null, Rarity.Rare);

            Assert.AreEqual((int)Math.Round(WeaponValue.RarityMedian(Rarity.Rare)), g.SuggestedPrice(rare));

            rare.AppraisedValue = 4000;
            Assert.AreEqual((int)Math.Round(4000 * Guild.SuggestedMarkup), g.SuggestedPrice(rare));
        }

        [Test]
        public void NpcBuysBetterWieldableWeaponAtFairPriceAndPaysTillMinusTax()
        {
            var g = new Guild { Copper = 100, BossAtShop = true };
            g.Advance(0, new Random(1), (r, d, n) => "M");

            var staff = WeaponGenerator.Generate(WeaponFamily.Staff, 2, null, Rarity.Common);
            g.Storage.Add(staff);
            Assert.IsTrue(g.PutOnSale(staff, 40));

            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 3, null, Rarity.Common);
            sword.AppraisedValue = 100;
            g.Storage.Add(sword);
            Assert.IsTrue(g.PutOnSale(sword, 100));

            var warrior = new Adventurer("Aldric") { Class = AdventurerClass.Warrior, Copper = 10000 };
            g.Adventurers.Add(warrior);

            var sale = TryBuy(g, warrior);
            Assert.IsTrue(sale.HasValue);
            Assert.AreSame(sword, sale.Value.weapon);
            Assert.IsNull(sale.Value.seller);
            Assert.AreEqual(100, sale.Value.price);

            int tax = (int)Math.Round(100 * Guild.SaleTax);
            Assert.AreEqual(5, tax);
            Assert.AreEqual(10000 - 100, warrior.Copper);
            Assert.AreEqual(100 + 95, g.Copper);
            Assert.AreSame(sword, warrior.MainHand);
            Assert.AreEqual(1, g.SaleList.Count, "unwieldable staff stays on sale");
            Assert.AreSame(staff, g.SaleList[0].Weapon);
            Assert.AreEqual((1, 95, 5), (g.WeaponsSoldToday, g.WeaponSalesToday, g.SaleTaxToday));

            g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "M");
            Assert.AreEqual((0, 0, 0), (g.WeaponsSoldToday, g.WeaponSalesToday, g.SaleTaxToday));
        }

        [Test]
        public void NpcNeverBuysAboveDearBandOfBelievedValue()
        {
            var g = new Guild { BossAtShop = true };
            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 4, null, Rarity.Common);
            sword.AppraisedValue = 100;
            g.Storage.Add(sword);
            Assert.IsTrue(g.PutOnSale(sword, 121)); // 1.21 > DearBand (1.2)

            var warrior = new Adventurer("Aldric") { Class = AdventurerClass.Warrior, Copper = 100000 };
            g.Adventurers.Add(warrior);

            Assert.IsNull(TryBuy(g, warrior, 100));
            Assert.AreEqual(1, g.SaleList.Count);
        }

        [Test]
        public void RareOrBetterRequiresAppraisalToPutOnSaleWhileCommonAndUncommonDoNot()
        {
            var g = new Guild { BossAtShop = true };
            var common = WeaponGenerator.Generate(WeaponFamily.Sword, 5, null, Rarity.Common);
            var uncommon = WeaponGenerator.Generate(WeaponFamily.Sword, 6, null, Rarity.Uncommon);
            var rare = WeaponGenerator.Generate(WeaponFamily.Sword, 7, null, Rarity.Rare);
            var epic = WeaponGenerator.Generate(WeaponFamily.Axe, 8, null, Rarity.Epic);
            int median = (int)Math.Round(WeaponValue.RarityMedian(Rarity.Rare));
            g.Storage.AddRange(new[] { common, uncommon, rare, epic });

            Assert.IsTrue(g.PutOnSale(common, 50));
            Assert.IsTrue(g.PutOnSale(uncommon, 200));
            Assert.IsFalse(g.PutOnSale(rare, median), "unappraised Rare cannot be put on sale");
            Assert.IsFalse(g.PutOnSale(epic, median), "unappraised Epic cannot be put on sale");
            Assert.IsTrue(g.Storage.Contains(rare));
            Assert.IsTrue(g.Storage.Contains(epic));

            // The Crown still buys unappraised Rare+ weapons at the lower share.
            int crownOffer = g.CrownOffer(epic);
            Assert.Greater(crownOffer, 0);
            Assert.AreEqual(crownOffer, g.Sell(epic));

            var warrior = new Adventurer("Aldric") { Class = AdventurerClass.Warrior, Copper = 100000 };
            g.Adventurers.Add(warrior);

            rare.AppraisedValue = median;
            Assert.IsTrue(g.PutOnSale(rare, rare.AppraisedValue.Value));

            var sale = TryBuy(g, warrior, 100);
            Assert.IsTrue(sale.HasValue);
            Assert.AreSame(rare, sale.Value.weapon);
        }

        [Test]
        public void NpcBuysFromAnotherNpcsShopDepositAndOwnerGetsMoneyMinusTax()
        {
            var g = new Guild { Copper = 200 };
            var owner = new Adventurer("Mira") { Class = AdventurerClass.Warrior, Copper = 0 };
            var buyer = new Adventurer("Aldric") { Class = AdventurerClass.Warrior, Copper = 10000 };
            g.Adventurers.AddRange(new[] { owner, buyer });

            var shop = new Home { Owner = owner, Plot = 0, IsShop = true };
            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 8, null, Rarity.Common);
            shop.Weapons.Add(sword);
            g.Homes.Add(shop);

            int expectedPrice = g.ShopWeaponPrice(sword);
            Assert.AreEqual((int)Math.Round(Guild.ShopWeaponMarkup * g.BelievedValue(sword)), expectedPrice);

            // Owner never buys from their own shop deposit.
            Assert.IsNull(TryBuy(g, owner, 50));

            var sale = TryBuy(g, buyer, 100);
            Assert.IsTrue(sale.HasValue);
            Assert.AreSame(sword, sale.Value.weapon);
            Assert.AreSame(owner, sale.Value.seller);
            Assert.AreEqual(expectedPrice, sale.Value.price);

            int tax = (int)Math.Round(expectedPrice * Guild.SaleTax);
            Assert.AreEqual(expectedPrice - tax, owner.Copper);
            Assert.AreEqual(200, g.Copper, "guild till does not receive NPC shop sales");
            Assert.AreEqual(0, shop.Weapons.Count);
            Assert.AreSame(sword, buyer.MainHand);
            Assert.AreEqual((1, 0, tax), (g.WeaponsSoldToday, g.WeaponSalesToday, g.SaleTaxToday));
        }

        [Test]
        public void DroppedWeaponGoesThroughStashLeftover()
        {
            var g = new Guild { BossAtShop = true };
            var buyer = new Adventurer("Aldric") { Class = AdventurerClass.Warrior, Copper = 50000 };
            g.Adventurers.Add(buyer);
            var home = new Home { Owner = buyer, Plot = 0, Stage = HomeStage.Cottage };
            g.Homes.Add(home);

            var oldSword = WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Common);
            oldSword.Damage = 5;
            var weakest = WeaponGenerator.Generate(WeaponFamily.Sword, 2, null, Rarity.Common);
            weakest.Damage = 4;
            buyer.Equip(oldSword, weakest); // both hands full, so the new sword pushes the weakest one out

            var newSword = StrongSword(oldSword.Damage + 5, Rarity.Rare);
            newSword.AppraisedValue = 1000;
            g.Storage.Add(newSword);
            Assert.IsTrue(g.PutOnSale(newSword, 1000));

            var sale = TryBuy(g, buyer, 100);
            Assert.IsTrue(sale.HasValue);
            Assert.AreSame(newSword, buyer.MainHand);
            Assert.AreSame(oldSword, buyer.OffHand);
            Assert.AreEqual(1, home.Weapons.Count, "common spare routed through StashLeftover to home");
            Assert.AreSame(weakest, home.Weapons[0]);
        }

        [Test]
        public void PicksBiggestDamageGainAndBreaksTiesByCheaperPrice()
        {
            var g = new Guild { BossAtShop = true };
            var buyer = new Adventurer("Aldric") { Class = AdventurerClass.Warrior, Copper = 50000 };
            g.Adventurers.Add(buyer);

            var dearer = WeaponGenerator.Generate(WeaponFamily.Sword, 10, null, Rarity.Common);
            dearer.Damage = 12;
            dearer.AppraisedValue = 100;
            var cheaper = WeaponGenerator.Generate(WeaponFamily.Sword, 11, null, Rarity.Common);
            cheaper.Damage = 12;
            cheaper.AppraisedValue = 80;
            g.Storage.Add(dearer);
            g.Storage.Add(cheaper);
            Assert.IsTrue(g.PutOnSale(dearer, 100));
            Assert.IsTrue(g.PutOnSale(cheaper, 80));

            var sale = TryBuy(g, buyer, 100);
            Assert.IsTrue(sale.HasValue);
            Assert.AreSame(cheaper, sale.Value.weapon);
            Assert.AreEqual(80, sale.Value.price);
        }

        [Test]
        public void SaleListSurvivesSaveRoundTripAndOlderSaveLoadsEmpty()
        {
            var g = new Guild();
            var appraised = WeaponGenerator.Generate(WeaponFamily.Sword, 15, 4, Rarity.Rare);
            appraised.AppraisedValue = 3200;
            var plain = WeaponGenerator.Generate(WeaponFamily.Bow, 16, 5, Rarity.Uncommon);
            g.Storage.Add(appraised);
            g.Storage.Add(plain);
            Assert.IsTrue(g.PutOnSale(appraised, 3500));
            Assert.IsTrue(g.PutOnSale(plain, 600));

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var restored = SaveFormat.Restore(SaveFormat.Read(json));

            Assert.AreEqual(1, restored.BuiltCount(Building.ShopCounter));
            Assert.AreEqual(2, restored.SaleList.Count);
            Assert.AreEqual(3500, restored.SaleList[0].Price);
            Assert.AreEqual((appraised.Family, appraised.Rarity, appraised.BlueprintSeed, appraised.ValueSeed, appraised.AppraisedValue),
                (restored.SaleList[0].Weapon.Family, restored.SaleList[0].Weapon.Rarity, restored.SaleList[0].Weapon.BlueprintSeed, restored.SaleList[0].Weapon.ValueSeed, restored.SaleList[0].Weapon.AppraisedValue));
            Assert.AreEqual(600, restored.SaleList[1].Price);
            Assert.AreEqual((plain.Family, plain.Rarity, plain.BlueprintSeed, plain.ValueSeed, plain.AppraisedValue),
                (restored.SaleList[1].Weapon.Family, restored.SaleList[1].Weapon.Rarity, restored.SaleList[1].Weapon.BlueprintSeed, restored.SaleList[1].Weapon.ValueSeed, restored.SaleList[1].Weapon.AppraisedValue));

            const string v22 = "{\"Version\":22,\"Copper\":50}";
            var oldData = SaveFormat.Read(v22);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var oldGuild = SaveFormat.Restore(oldData);
            Assert.AreEqual(0, oldGuild.SaleList.Count);
            Assert.AreEqual(1, oldGuild.BuiltCount(Building.ShopCounter));
        }

        [Test]
        public void SaleListCapacityMatchesWeaponStorageAndDisplayCaseCannotBeBuiltOrRefunded()
        {
            var g = new Guild { Copper = 2 * Guild.Cost(Building.DisplayCase) };
            Assert.AreEqual(Guild.WeaponStorageCapacity, g.SaleListCapacity);
            Assert.IsFalse(g.Build(Building.DisplayCase));
            Assert.AreEqual(0, g.BuiltCount(Building.DisplayCase));
            Assert.AreEqual(2 * Guild.Cost(Building.DisplayCase), g.Copper);
            Assert.IsFalse(g.Refund(Building.DisplayCase));
            Assert.IsFalse(g.Refund(Building.ShopCounter), "permanent shop counter cannot be refunded");
            Assert.AreEqual(1, g.BuiltCount(Building.ShopCounter));
        }

        [Test]
        public void NpcShopAutoAppraisesRareOrBetterOnDepositAndHidesUnpaidOnesUntilAppraised()
        {
            var g = new Guild { Copper = 500 };
            var richOwner = new Adventurer("Mira") { Class = AdventurerClass.Warrior, Copper = 10000 };
            var brokeOwner = new Adventurer("Bram") { Class = AdventurerClass.Warrior, Copper = 0 };
            var buyer = new Adventurer("Aldric") { Class = AdventurerClass.Warrior, Copper = 500000 };
            g.Adventurers.AddRange(new[] { richOwner, brokeOwner, buyer });

            var richShop = new Home { Owner = richOwner, Plot = 0, IsShop = true };
            var brokeShop = new Home { Owner = brokeOwner, Plot = 1, IsShop = true };
            g.Homes.AddRange(new[] { richShop, brokeShop });

            // Rich NPC puts an unappraised Rare weapon into its shop: pays guild AppraisalCostOf and weapon becomes appraised.
            var richSword = StrongSword(24, Rarity.Rare);
            int richCost = g.AppraisalCostOf(richSword);
            g.StashLeftover(richOwner, richSword, new Random(3));
            Assert.IsTrue(richShop.Weapons.Contains(richSword));
            Assert.IsNotNull(richSword.AppraisedValue, "NPC shop auto-appraises Rare+ weapon when owner can pay");
            Assert.AreEqual(10000 - richCost, richOwner.Copper);
            Assert.AreEqual(500 + richCost, g.Copper, "guild till receives appraisal fee");

            // Broke NPC puts an unappraised Epic weapon into its shop: stays unappraised and buyers skip it.
            var brokeSword = StrongSword(35, Rarity.Epic);
            int tillBeforeBroke = g.Copper;
            g.StashLeftover(brokeOwner, brokeSword, new Random(4));
            Assert.IsTrue(brokeShop.Weapons.Contains(brokeSword));
            Assert.IsNull(brokeSword.AppraisedValue);
            Assert.AreEqual(0, brokeOwner.Copper);
            Assert.AreEqual(tillBeforeBroke, g.Copper);

            // Buyer buys the appraised weapon from richShop, never the unappraised Epic from brokeShop (even though Epic has higher damage).
            var sale = TryBuy(g, buyer, 100);
            Assert.IsTrue(sale.HasValue);
            Assert.AreSame(richSword, sale.Value.weapon);
            Assert.AreSame(richOwner, sale.Value.seller);
            Assert.IsTrue(brokeShop.Weapons.Contains(brokeSword));

            // With only brokeShop's unappraised Epic left, BuyWeapon skips it until appraised.
            Assert.IsNull(TryBuy(g, buyer, 100));
            brokeOwner.Copper = 100000;
            g.Advance(Guild.DaySeconds, new Random(5), (r, d, n) => "Contrato");
            Assert.IsNotNull(brokeSword.AppraisedValue, "the next dawn appraises it once the owner can pay");
            var secondSale = TryBuy(g, buyer, 100);
            Assert.IsTrue(secondSale.HasValue);
            Assert.AreSame(brokeSword, secondSale.Value.weapon);
            Assert.AreSame(brokeOwner, secondSale.Value.seller);
        }

        [Test]
        public void HiddenMagicHelperHidesNameSuffixAndEffectsUntilAppraisedForRareOrBetter()
        {
            var common = WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Common);
            var uncommon = WeaponGenerator.Generate(WeaponFamily.Sword, 2, null, Rarity.Uncommon);
            var rare = WeaponGenerator.Generate(WeaponFamily.Sword, 3, null, Rarity.Rare);
            var legendary = WeaponGenerator.Generate(WeaponFamily.Sword, 4, null, Rarity.Legendary);

            Assert.IsFalse(Weapon.HasHiddenMagic(null));
            Assert.IsFalse(Weapon.HasHiddenMagic(common));
            Assert.IsFalse(Weapon.HasHiddenMagic(uncommon));
            Assert.IsTrue(Weapon.HasHiddenMagic(rare));
            Assert.IsTrue(Weapon.HasHiddenMagic(legendary));

            // Uncommon is not hidden: shows effect suffix and effect line even without appraisal.
            string uncommonName = DisplayText.WeaponName(uncommon);
            var uncommonLines = GearText.PassiveLines(GearItem.OfWeapon(uncommon));
            Assert.GreaterOrEqual(uncommonLines.Count, 1);
            Assert.IsFalse(uncommonLines.Exists(l => l.text == GearText.HiddenMagicText));

            // Unappraised Rare hides both its effect suffix in the name and its magic lines.
            string rareHiddenName = DisplayText.WeaponName(rare);
            var rareHiddenLines = GearText.PassiveLines(GearItem.OfWeapon(rare));
            Assert.AreEqual(1, rareHiddenLines.Count);
            Assert.AreEqual(GearText.HiddenMagicText, rareHiddenLines[0].text);

            // Once appraised, Rare reveals its effect suffix and its effects.
            rare.AppraisedValue = 1500;
            Assert.IsFalse(Weapon.HasHiddenMagic(rare));
            string rareAppraisedName = DisplayText.WeaponName(rare);
            Assert.Greater(rareAppraisedName.Length, rareHiddenName.Length, "appraising reveals the effect suffix");
            StringAssert.StartsWith(rareHiddenName, rareAppraisedName);
            var rareAppraisedLines = GearText.PassiveLines(GearItem.OfWeapon(rare));
            Assert.GreaterOrEqual(rareAppraisedLines.Count, rare.Effects.Count);
            Assert.IsFalse(rareAppraisedLines.Exists(l => l.text == GearText.HiddenMagicText));

            // Unappraised Legendary keeps its proper name without suffix and hides effects/passive/active until appraised.
            string legHiddenName = DisplayText.WeaponName(legendary);
            StringAssert.Contains(legendary.ProperName, legHiddenName);
            var legHiddenLines = GearText.WeaponMagicLines(legendary);
            Assert.AreEqual(1, legHiddenLines.Count);
            Assert.AreEqual(GearText.HiddenMagicText, legHiddenLines[0].text);

            legendary.AppraisedValue = 50000;
            string legAppraisedName = DisplayText.WeaponName(legendary);
            Assert.Greater(legAppraisedName.Length, legHiddenName.Length);
            var legAppraisedLines = GearText.WeaponMagicLines(legendary);
            Assert.IsTrue(legAppraisedLines.Exists(l => l.text.StartsWith("Pasiva:")));
            Assert.IsFalse(legAppraisedLines.Exists(l => l.text == GearText.HiddenMagicText));
            Assert.IsNotEmpty(uncommonName);
        }

        [Test]
        public void ClosedGuildShopSkipsGuildListButStillBuysFromNpcShop()
        {
            var g = new Guild();
            Assert.IsFalse(g.GuildShopOpen);

            var guildSword = StrongSword(20, Rarity.Rare);
            guildSword.AppraisedValue = 200;
            g.Storage.Add(guildSword);
            Assert.IsTrue(g.PutOnSale(guildSword, 200));

            var buyer = new Adventurer("Aldric") { Class = AdventurerClass.Warrior, Copper = 10000 };
            g.Adventurers.Add(buyer);
            Assert.IsNull(TryBuy(g, buyer, 100), "closed guild shop does not sell");
            Assert.AreEqual(1, g.SaleList.Count);

            var owner = new Adventurer("Mira") { Class = AdventurerClass.Warrior };
            g.Adventurers.Add(owner);
            var npcShop = new Home { Owner = owner, Plot = 0, IsShop = true };
            var shopSword = WeaponGenerator.Generate(WeaponFamily.Sword, 8, null, Rarity.Common);
            npcShop.Weapons.Add(shopSword);
            g.Homes.Add(npcShop);

            var sale = TryBuy(g, buyer, 100);
            Assert.IsTrue(sale.HasValue);
            Assert.AreSame(shopSword, sale.Value.weapon);
            Assert.AreSame(owner, sale.Value.seller);
            Assert.AreEqual(1, g.SaleList.Count);
        }

        [Test]
        public void BossAtShopOrReceptionistAllowsBuyingFromGuildShop()
        {
            var g = new Guild { Copper = Guild.ReceptionistPrice(0) };

            var first = WeaponGenerator.Generate(WeaponFamily.Sword, 1, null, Rarity.Common);
            first.Damage = 20;
            first.AppraisedValue = 100;
            g.Storage.Add(first);
            Assert.IsTrue(g.PutOnSale(first, 100));

            var buyer = new Adventurer("Aldric") { Class = AdventurerClass.Warrior, Copper = 50000 };
            g.Adventurers.Add(buyer);

            g.BossAtShop = true;
            Assert.IsTrue(g.GuildShopOpen);
            var bossSale = TryBuy(g, buyer, 100);
            Assert.IsTrue(bossSale.HasValue);
            Assert.AreSame(first, bossSale.Value.weapon);
            Assert.IsNull(bossSale.Value.seller);

            var second = WeaponGenerator.Generate(WeaponFamily.Sword, 2, null, Rarity.Rare);
            second.Damage = 30;
            second.AppraisedValue = 200;
            g.Storage.Add(second);
            Assert.IsTrue(g.PutOnSale(second, 200));

            g.BossAtShop = false;
            Assert.IsFalse(g.GuildShopOpen);
            Assert.IsNull(TryBuy(g, buyer, 100));

            Assert.IsTrue(g.HireReceptionist(0, new Random(1)));
            Assert.IsTrue(g.GuildShopOpen);
            var receptionistSale = TryBuy(g, buyer, 100);
            Assert.IsTrue(receptionistSale.HasValue);
            Assert.AreSame(second, receptionistSale.Value.weapon);
            Assert.IsNull(receptionistSale.Value.seller);
        }
    }
}
