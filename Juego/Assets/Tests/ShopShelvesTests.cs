using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The shop's own goods (ShopShelves.cs): slots, refilling, orders to the Crown and the save.
    public class ShopShelvesTests
    {
        const string Canteen = ShowcaseTuning.CanteenId, Wheat = NeedsTuning.WheatId, Torch = ShowcaseTuning.TorchId;

        static Guild NewGuild(int copper = 10000) => new Guild
        {
            Copper = copper, Seed = 42, Day = 1, DayTime = 2 * Guild.HourSeconds,
            Story = NarrativeData.Parse(File.ReadAllText("Assets/Resources/Narrativa.json")),
        };

        static void Pass(Guild g, double hours) => g.Advance(hours * Guild.HourSeconds, new Random(1), (r, d, n) => "Contrato");

        [Test]
        public void EachProductTakesASlotOfTwentyAndTheLevelSetsHowMany()
        {
            var g = NewGuild();
            Assert.AreEqual((10, 15, 20), (ShopTuning.Slots(1), ShopTuning.Slots(2), ShopTuning.Slots(3)));
            g.Stock["piel_lobo"] = 33;
            Assert.IsTrue(g.ListResource("piel_lobo"));
            Assert.AreEqual((20, 13, 1), (g.OnShelf("piel_lobo"), g.Stock["piel_lobo"], g.ShopSlotsUsed));
            var others = g.Story.Resources.Where(r => Guild.CanDisplay(r) && r.Id != "piel_lobo").Take(9).ToList();
            foreach (var r in others) Assert.IsTrue(g.ListResource(r.Id), r.Id);
            Assert.AreEqual(0, g.ShopSlotsFree);
            string extra = g.Story.Resources.First(r => Guild.CanDisplay(r) && !g.IsListed(r.Id)).Id;
            Assert.IsFalse(g.ListResource(extra), "full");
            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 5, null, Rarity.Common);
            g.Storage.Add(sword);
            Assert.IsFalse(g.PutOnSale(sword, 50), "a weapon takes a slot too");
            Assert.IsTrue(g.UnlistResource("piel_lobo"));
            Assert.AreEqual((33, 0), (g.Stock["piel_lobo"], g.OnShelf("piel_lobo")), "back to the storeroom");
            Assert.IsTrue(g.PutOnSale(sword, 50));
            Assert.IsFalse(g.ListResource(extra));
            g.CounterLevel = 2;
            Assert.IsTrue(g.ListResource(extra));
        }

        [Test]
        public void TheReceptionistRefillsTheEmptiestSlotAndWithoutHerTheBossDoes()
        {
            var g = NewGuild();
            g.StockNewShop();
            g.ShelfUnits[Canteen] = 3;
            g.ShelfUnits[Torch] = 8;
            g.Stock[Canteen] = 10;
            g.Stock[Torch] = 40;
            Pass(g, 2);
            Assert.AreEqual((3, 8), (g.OnShelf(Canteen), g.OnShelf(Torch)), "nobody at the counter");
            Assert.IsTrue(g.HireReceptionist(0, new Random(1)));
            Pass(g, ShopTuning.RestockHours);
            Assert.AreEqual((13, 8), (g.OnShelf(Canteen), g.OnShelf(Torch)));
            Pass(g, ShopTuning.RestockHours);
            Assert.AreEqual((13, 20, 28), (g.OnShelf(Canteen), g.OnShelf(Torch), g.Stock[Torch]));
            g.ShelfUnits[Torch] = 0;
            Assert.AreEqual(20, g.FillShop());
        }

        [Test]
        public void AnOrderIsPaidNowAndArrivesAtDawnOrUrgentWithinTheHour()
        {
            var g = NewGuild(1000);
            Assert.AreEqual((28, 40, 8, 12), (g.SupplyCost(Canteen), g.SupplyCost(Canteen, true), g.SupplyCost(Torch), g.SupplyCost(Torch, true)));
            Assert.IsTrue(g.OrderSupplies(Canteen, 10));
            Assert.IsTrue(g.OrderSupplies(Torch, 5, urgent: true));
            Assert.AreEqual(1000 - 280 - 60, g.Copper);
            Pass(g, 0.5);
            Assert.AreEqual(0, g.StockUnits);
            Pass(g, 0.6);
            Assert.AreEqual((5, 0), (g.Stored(Torch), g.Stored(Canteen)));
            CollectionAssert.AreEqual(new[] { (Torch, 5) }, g.SuppliesArrived);
            Pass(g, 22);
            Assert.AreEqual((2, 10, 0), (g.Day, g.Stored(Canteen), g.SupplyOrders.Count));
        }

        [Test]
        public void AnOrderNeedsMoneyRoomAndSomethingTheCrownSends()
        {
            var g = NewGuild(100);
            Assert.AreEqual("No alcanza la caja", g.SupplyBlocker(Canteen, 4));
            g.Copper = 100000;
            Assert.IsTrue(g.OrderSupplies(Torch, 100));
            Assert.AreEqual("No hay lugar en el almacén", g.SupplyBlocker(Canteen, 51), "what is on its way counts");
            Assert.IsNull(g.SupplyBlocker(Canteen, 50));
            Assert.AreEqual("La Corona no lo envía", g.SupplyBlocker("pocion_menor", 1));
            Assert.AreEqual("La Corona no lo envía", g.SupplyBlocker(Guild.ArmourKindId(Armour.Plate, GearSlot.Chest), 1), "not before the pack");

            // Room lost on the way: the rest waits at the door.
            g.Stock[Guild.StoneId] = Guild.BaseStockCapacity - 30;
            Pass(g, 23);
            Assert.AreEqual((30, 70), (g.Stored(Torch), g.SuppliesPending(Torch)));
            g.Stock.Clear();
            Pass(g, 0.1);
            Assert.AreEqual((70, 0), (g.Stored(Torch), g.SupplyOrders.Count));
        }

        [Test]
        public void AStandingOrderRepeatsEveryDawnWhileItIsNeededAndPayable()
        {
            var g = NewGuild(300);
            g.SetStandingOrder(Canteen, 10);
            Pass(g, 23);
            Assert.AreEqual((10, 20), (g.SuppliesPending(Canteen), g.Copper), "ordered at dawn");
            Pass(g, 24);
            Assert.AreEqual((10, 0), (g.Stored(Canteen), g.SuppliesPending(Canteen)), "arrived; there are enough, so no other");
            g.Stock.Clear();
            Pass(g, 24);
            Assert.AreEqual(0, g.SuppliesPending(Canteen), "the till cannot pay it");
            g.Copper = 300;
            Pass(g, 24);
            Assert.AreEqual(10, g.SuppliesPending(Canteen));
            g.SetStandingOrder(Canteen, 0);
            Assert.IsEmpty(g.StandingOrders);
        }

        [Test]
        public void ArmourIsOrderedByKindAndTheReceptionistPutsOutAnother()
        {
            var g = NewGuild();
            g.CrownArmourPack = true;
            string kind = Guild.ArmourKindId(Armour.Cloth, GearSlot.Chest);
            Assert.AreEqual((42, 60), (g.SupplyCost(kind), g.SupplyCost(kind, true)));
            Assert.IsTrue(g.OrderSupplies(kind, 2, urgent: true));
            Pass(g, 1.1);
            Assert.AreEqual(2, g.Stored(kind));
            Assert.IsTrue(g.PutArmourOnSale(g.ArmourStorage[0], 60));
            Assert.IsTrue(g.HireReceptionist(0, new Random(1)));
            var a = new Adventurer("Mira") { Class = AdventurerClass.Healer, Copper = 5000, Water = 1, Traits = new List<string>() };
            g.Adventurers.Add(a);
            Assert.IsTrue(g.TryBuyArmour(a, out var piece, out int price));
            Assert.AreEqual((GearSlot.Chest, 60), (piece.Slot, price));
            Assert.AreEqual((1, 0), (g.ArmourSaleList.Count, g.Stored(kind)));
        }

        [Test]
        public void TheSaveKeepsShelvesAndOrdersAndAnOlderOneFillsTheSlots()
        {
            var g = NewGuild();
            g.StockNewShop();
            g.ShelfUnits[Torch] = 7;
            Assert.IsTrue(g.OrderSupplies(Canteen, 5));
            g.SetStandingOrder(Wheat, 20);
            var r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual((20, 20, 7), (r.OnShelf(Canteen), r.OnShelf(Wheat), r.OnShelf(Torch)));
            Assert.AreEqual((5, 24.0, 20), (r.SuppliesPending(Canteen), r.SupplyOrders[0].DueHours, r.StandingOrders[Wheat]));

            var data = SaveFormat.Capture(NewGuild());
            data.Version = 88;
            data.CrownArmourPack = true;
            data.CounterLevel = 1;
            data.Stock = new List<StockData> { new StockData { Id = "piel_lobo", Units = 26 } };
            data.Listings = new List<ListingData> { new ListingData { Id = "piel_lobo", Price = 9 } };
            data.SaleList = Enumerable.Range(0, 8).Select(i => new SaleOfferData { Weapon = SaveFormat.Capture(Armed(i)).Storage[0], Price = 40 + i }).ToList();
            var old = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data)));
            Assert.AreEqual((20, 6, 9), (old.OnShelf("piel_lobo"), old.Stock["piel_lobo"], old.ListingPrice("piel_lobo")));
            Assert.AreEqual((20, 20, 20), (old.OnShelf(Canteen), old.OnShelf(Wheat), old.OnShelf(Torch)));
            Assert.AreEqual((6, 2, 0), (old.SaleList.Count, old.Storage.Count, old.ShopSlotsFree), "what has no slot goes to the storeroom");
            Assert.AreEqual(20, old.ArmourStorage.Count, "the pack's pieces");
        }

        static Guild Armed(int seed)
        {
            var g = new Guild();
            g.Storage.Add(WeaponGenerator.Generate(WeaponFamily.Sword, seed + 10, null, Rarity.Common));
            return g;
        }

        // Paid for eight hours, and the shelves were as empty on the return: a dawn, or the end of her shift, in the middle
        // of the outing lost all her work.
        [TestCase(1.0, 7.0, TestName = "AcrossADawnTheReceptionistFillsTheShelves")]
        [TestCase(8.0, 9.0, TestName = "TheHoursBeforeHerShiftEndsFillTheShelves")]
        public void TheReceptionistFillsTheShelvesWhileTheBossIsOut(double from, double hours)
        {
            var g = new Guild { Copper = 10000, Day = 5, DayTime = Guild.TimeAt(from) };
            g.Stock["piel_lobo"] = 60;
            g.Listings["piel_lobo"] = 10;
            Assert.IsTrue(g.HireReceptionist(0, new Random(1)));
            g.Advance(hours * Guild.HourSeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual(ShopTuning.SlotUnits, g.OnShelf("piel_lobo"));
        }
    }
}
