using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The storeroom's capacity per piece of furniture (Storeroom.cs) and the Boss's hand to hand sale (HandSale.cs).
    public class HandSaleTests
    {
        static Guild NewGuild() => new Guild
        {
            Copper = 1000, Seed = 42, Day = 1, CounterApprovalNeeded = true, CrownArmourPack = true,
            Story = NarrativeData.Parse(File.ReadAllText("Assets/Resources/Narrativa.json")),
        };

        static Weapon Blade(Rarity rarity) => Enumerable.Range(0, 5000).Select(i => WeaponGenerator.Generate(WeaponFamily.Sword, i))
            .First(w => w.Rarity == rarity && !Weapon.HasHiddenMagic(w));

        // A mage with a fine weapon in hand unless told otherwise: it only lacks armour.
        static Adventurer Customer(Guild g, int copper, AdventurerClass cls = AdventurerClass.Knight, bool armed = true)
        {
            var a = new Adventurer("Mira") { Copper = copper, Water = 1, Class = cls, ViewerId = "mira", Traits = new List<string>() };
            if (armed) a.Equip(Blade(Rarity.Uncommon), null);
            g.Adventurers.Add(a);
            return a;
        }

        static GearItem Piece(Guild g, GearSlot slot, Armour weight, int seed = 9000)
        {
            var p = GearItem.OfArmour(slot, weight, Rarity.Common, seed);
            g.ArmourStorage.Add(p);
            return p;
        }

        [Test]
        public void EachPieceOfFurnitureAddsRoomAndTakingItAwayLosesNothing()
        {
            var g = NewGuild();
            Assert.AreEqual((150, 40, 40), (g.StockCapacity, g.WeaponStorageCapacity, g.ArmourStorageCapacity));
            (g.StorageShelves, g.WeaponStands, g.ArmourStands) = (2, 1, 3);
            Assert.AreEqual((350, 50, 55), (g.StockCapacity, g.WeaponStorageCapacity, g.ArmourStorageCapacity));
            Assert.AreEqual(300, g.AddStock(Guild.WoodId, 300));
            g.StorageShelves = 0;
            Assert.AreEqual(300, g.StockUnits);
            Assert.AreEqual(0, g.AddStock(Guild.WoodId, 1));
        }

        [Test]
        public void APileGrowsInFourSteps() =>
            CollectionAssert.AreEqual(new[] { 0, 1, 1, 2, 3, 4, 4 }, new[] { 0, 1, 4, 5, 15, 40, 900 }.Select(StoreroomTuning.PileOf));

        [Test]
        public void NobodyAsksForArmourBeforeTheGuildDealsInIt()
        {
            var g = NewGuild();
            g.CrownArmourPack = false;
            var a = Customer(g, copper: 2000);
            Assert.IsNull(g.NextWish(a));
            Piece(g, GearSlot.Chest, Armour.Plate);
            Assert.AreEqual(GearSlot.Chest, g.NextWish(a).Slot, "with armour in the storeroom it does");
        }

        [Test]
        public void ItAsksOnlyForWhatIsNotOnDisplayAndItCouldPay()
        {
            var g = NewGuild();
            var a = Customer(g, copper: 2000);
            var wish = g.NextWish(a);
            Assert.AreEqual((false, GearSlot.Chest, Armour.Plate), (wish.ForWeapon, wish.Slot, wish.Weight));
            Assert.AreEqual(wish.Slot, g.NextTradeAsker(new Dictionary<Adventurer, double>(), 0, _ => true).Wish.Slot);

            var listed = Piece(g, GearSlot.Chest, Armour.Plate);
            g.ShelfUnits.Clear();
            Assert.IsTrue(g.PutArmourOnSale(listed, 50));
            Assert.AreNotEqual(GearSlot.Chest, g.NextWish(a).Slot, "a chest piece is on display");
            a.Copper = 0;
            Assert.IsNull(g.NextWish(a));

            a.Copper = 2000;
            a.MainHand = null;
            Assert.IsTrue(g.NextWish(a).ForWeapon, "unarmed, a weapon comes first");
            Assert.AreEqual(HandSaleTuning.MaxWishes, 2);
            Assert.IsFalse(g.NextWish(a, new[] { g.NextWish(a) }).ForWeapon, "told no, it asks for something else");
        }

        [Test]
        public void ThePieceIsPaidPutOnAndLeavesTheStoreroomAtTheBosssPrice()
        {
            var g = NewGuild();
            var a = Customer(g, copper: 2000);
            var wish = g.NextWish(a);
            var piece = Piece(g, GearSlot.Chest, Armour.Plate);
            int price = g.HandPrice(piece);
            Assert.AreEqual(WishAnswer.TooDear, g.AnswerTo(wish, piece, price * 2));
            Assert.IsFalse(g.SellByHand(wish, piece, price * 2, new Random(1)));
            Assert.AreEqual((2000, 1000, 1), (a.Copper, g.Copper, g.ArmourStorage.Count), "a no changes nothing");

            Assert.IsTrue(g.SellByHand(wish, piece, price, new Random(1)));
            int tax = Kingdoms.ApplySaleTax(g.Kingdom, price);
            Assert.AreEqual((2000 - price, 1000 + price - tax, 0), (a.Copper, g.Copper, g.ArmourStorage.Count));
            Assert.AreSame(piece, a.Armour[(int)GearSlot.Chest]);
            Assert.AreEqual(WishAnswer.Gone, g.AnswerTo(wish, piece, price));
        }

        [Test]
        public void ItTurnsDownWhatDoesNotServeAndWhatItCannotSpare()
        {
            var g = NewGuild();
            var a = Customer(g, copper: 2000);
            var wish = g.NextWish(a);
            Assert.AreEqual(WishAnswer.NotForMe, g.AnswerTo(wish, Piece(g, GearSlot.Head, Armour.Plate), 5));
            var chest = Piece(g, GearSlot.Chest, Armour.Plate);
            a.Copper = g.HandPrice(chest); // all it has: it keeps some
            Assert.AreEqual(WishAnswer.CannotPay, g.AnswerTo(wish, chest, g.HandPrice(chest)));
        }

        [Test]
        public void AWeaponIsWieldedAtOnce()
        {
            var g = NewGuild();
            var a = Customer(g, copper: 100000, armed: false);
            var wish = g.NextWish(a);
            var blade = Blade(Rarity.Uncommon);
            blade.AppraisedValue = 300;
            g.Storage.Add(blade);
            var item = GearItem.OfWeapon(blade);
            Assert.IsTrue(g.Suits(wish, item));
            Assert.IsTrue(g.SellByHand(wish, item, g.HandPrice(item), new Random(1)));
            Assert.AreSame(blade, a.MainHand);
            Assert.IsEmpty(g.Storage);
        }

        [Test]
        public void WhoeverWaitedForNothingRemembersIt()
        {
            var g = NewGuild();
            var a = Customer(g, copper: 2000);
            g.LeftWaiting(g.NextWish(a));
            Assert.IsTrue(a.Memories.Entries.Any(m => m.Kind == MemoryKind.RefusedByBoss && m.Feeling == Feeling.Grudge));
        }
    }
}
