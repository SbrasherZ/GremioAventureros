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
            var g = new Guild { Copper = Guild.ShopCounterCost };
            Assert.IsTrue(g.Build(Building.ShopCounter));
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
                var w = WeaponGenerator.Generate(WeaponFamily.Sword, i + 10);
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
            var g = new Guild { Copper = Guild.ShopCounterCost + 100, BossAtShop = true };
            Assert.IsTrue(g.Build(Building.ShopCounter));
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
            var g = new Guild { Copper = Guild.ShopCounterCost, BossAtShop = true };
            Assert.IsTrue(g.Build(Building.ShopCounter));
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
        public void UnappraisedRareAtMedianIsTooDearButAppraisedAtAppraisalSells()
        {
            var g = new Guild { Copper = Guild.ShopCounterCost, BossAtShop = true };
            Assert.IsTrue(g.Build(Building.ShopCounter));
            var rare = WeaponGenerator.Generate(WeaponFamily.Sword, 7, null, Rarity.Rare);
            int median = (int)Math.Round(WeaponValue.RarityMedian(Rarity.Rare));
            g.Storage.Add(rare);
            Assert.IsTrue(g.PutOnSale(rare, median));

            var warrior = new Adventurer("Aldric") { Class = AdventurerClass.Warrior, Copper = 100000 };
            g.Adventurers.Add(warrior);

            // Unappraised Rare is believed at 0.5 * median, so median price is ratio 2.0 > 1.2.
            Assert.IsNull(TryBuy(g, warrior, 100));

            Assert.IsTrue(g.TakeOffSale(rare));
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
            var g = new Guild { Copper = Guild.ShopCounterCost, BossAtShop = true };
            Assert.IsTrue(g.Build(Building.ShopCounter));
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
            var g = new Guild { Copper = Guild.ShopCounterCost, BossAtShop = true };
            Assert.IsTrue(g.Build(Building.ShopCounter));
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
            var g = new Guild { Copper = Guild.ShopCounterCost };
            Assert.IsTrue(g.Build(Building.ShopCounter));
            Assert.IsTrue(g.HireShopkeeper());
            var appraised = WeaponGenerator.Generate(WeaponFamily.Sword, 15, 4, Rarity.Rare);
            appraised.AppraisedValue = 3200;
            var plain = WeaponGenerator.Generate(WeaponFamily.Bow, 16, 5, Rarity.Uncommon);
            g.Storage.Add(appraised);
            g.Storage.Add(plain);
            Assert.IsTrue(g.PutOnSale(appraised, 3500));
            Assert.IsTrue(g.PutOnSale(plain, 600));

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var restored = SaveFormat.Restore(SaveFormat.Read(json));

            Assert.IsTrue(restored.ShopkeeperHired);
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
            Assert.IsFalse(oldGuild.ShopkeeperHired);
            Assert.AreEqual(0, oldGuild.BuiltCount(Building.ShopCounter));
        }

        [Test]
        public void WithoutCounterPutOnSaleAndHireFailAndCasesGiveZeroCapacity()
        {
            var g = new Guild { Copper = 2 * Guild.Cost(Building.DisplayCase) };
            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 1);
            g.Storage.Add(sword);

            Assert.AreEqual(0, g.SaleListCapacity);
            Assert.IsFalse(g.PutOnSale(sword, 50));
            Assert.IsFalse(g.HireShopkeeper());
            Assert.AreEqual(1, g.Storage.Count);

            Assert.IsTrue(g.Build(Building.DisplayCase));
            Assert.IsTrue(g.Build(Building.DisplayCase));
            Assert.AreEqual(0, g.SaleListCapacity, "display cases alone do not open the weapon sale list");
            Assert.IsFalse(g.PutOnSale(sword, 50));
        }

        [Test]
        public void OneCounterAndTwoCasesGiveTwentyCapacity()
        {
            var g = new Guild { Copper = Guild.ShopCounterCost + 2 * Guild.Cost(Building.DisplayCase) };
            Assert.IsTrue(g.Build(Building.ShopCounter));
            Assert.IsTrue(g.Build(Building.DisplayCase));
            Assert.IsTrue(g.Build(Building.DisplayCase));
            Assert.AreEqual(20, g.SaleListCapacity);
        }

        [Test]
        public void RefundingCounterOrCaseReturnsExcessLastFirstAndLastCounterDismissesShopkeeper()
        {
            var g = new Guild { Copper = 2 * Guild.ShopCounterCost + Guild.Cost(Building.DisplayCase) };
            Assert.IsTrue(g.Build(Building.ShopCounter));
            Assert.IsTrue(g.Build(Building.DisplayCase));
            Assert.IsTrue(g.HireShopkeeper());
            Assert.AreEqual(15, g.SaleListCapacity);

            var weapons = new Weapon[15];
            for (int i = 0; i < 15; i++)
            {
                weapons[i] = WeaponGenerator.Generate(WeaponFamily.Sword, i + 1);
                g.Storage.Add(weapons[i]);
                Assert.IsTrue(g.PutOnSale(weapons[i], 50 + i));
            }

            Assert.IsTrue(g.Refund(Building.DisplayCase));
            Assert.AreEqual(10, g.SaleListCapacity);
            Assert.AreEqual(10, g.SaleList.Count);
            Assert.AreEqual(5, g.Storage.Count);
            Assert.IsTrue(g.ShopkeeperHired, "shopkeeper stays while a counter remains");
            for (int i = 0; i < 5; i++)
                Assert.AreSame(weapons[14 - i], g.Storage[i], "last offers go back to Storage first");

            Assert.IsTrue(g.Build(Building.ShopCounter));
            Assert.AreEqual(20, g.SaleListCapacity);
            Assert.IsTrue(g.Refund(Building.ShopCounter));
            Assert.IsTrue(g.ShopkeeperHired, "refunding one of two counters keeps the shopkeeper");

            Assert.IsTrue(g.Refund(Building.ShopCounter));
            Assert.AreEqual(0, g.SaleListCapacity);
            Assert.AreEqual(0, g.SaleList.Count);
            Assert.AreEqual(15, g.Storage.Count);
            Assert.IsFalse(g.ShopkeeperHired, "refunding the last counter dismisses the shopkeeper");
        }

        [Test]
        public void ClosedGuildShopSkipsGuildListButStillBuysFromNpcShop()
        {
            var g = new Guild { Copper = Guild.ShopCounterCost };
            Assert.IsTrue(g.Build(Building.ShopCounter));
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
        public void BossAtShopOrHiredShopkeeperAllowsBuyingFromGuildShop()
        {
            var g = new Guild { Copper = Guild.ShopCounterCost };
            Assert.IsTrue(g.Build(Building.ShopCounter));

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

            Assert.IsTrue(g.HireShopkeeper());
            Assert.IsTrue(g.GuildShopOpen);
            var keeperSale = TryBuy(g, buyer, 100);
            Assert.IsTrue(keeperSale.HasValue);
            Assert.AreSame(second, keeperSale.Value.weapon);
            Assert.IsNull(keeperSale.Value.seller);
        }

        [Test]
        public void ShopkeeperIsPaidAtDawnAndQuitsWhenTillIsShort()
        {
            var rng = new Random(1);
            static string Name(Rank r, bool d, bool n) => "M";
            var g = new Guild { Copper = Guild.ShopCounterCost + Guild.ShopkeeperWage + 10, ReceptionistDismissed = true };
            Assert.IsTrue(g.Build(Building.ShopCounter));
            Assert.IsTrue(g.HireShopkeeper());

            var day1 = g.Advance(0, rng, Name);
            Assert.AreEqual((0, false, true), (day1.ShopkeeperWage, day1.ShopkeeperQuit, g.ShopkeeperHired), "nothing paid on the first dawn");

            var day2 = g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreEqual((Guild.ShopkeeperWage, false, true, 10), (day2.ShopkeeperWage, day2.ShopkeeperQuit, g.ShopkeeperHired, g.Copper));

            var day3 = g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreEqual((0, true, false, 10), (day3.ShopkeeperWage, day3.ShopkeeperQuit, g.ShopkeeperHired, g.Copper), "quits without putting till into the red");

            var day4 = g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreEqual((0, false, false, 10), (day4.ShopkeeperWage, day4.ShopkeeperQuit, g.ShopkeeperHired, g.Copper));
        }
    }
}
