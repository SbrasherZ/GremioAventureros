using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Purchases and sales that wait for the Boss at the counter (CounterTrade.cs).
    public class CounterTradeTests
    {
        static Guild NewGuild(int copper = 1000, bool approval = true) => new Guild
        {
            Copper = copper, Seed = 42, Day = 1, CounterApprovalNeeded = approval,
            Story = NarrativeData.Parse(File.ReadAllText("Assets/Resources/Narrativa.json")),
        }.WithShelves(ShowcaseTuning.CanteenId, NeedsTuning.WheatId, ShowcaseTuning.CookBookId, ShowcaseTuning.TorchId);

        // water 1: carries a canteen, so no canteen offer
        static Adventurer Add(Guild g, string name, int copper = 0, bool cook = false, int water = 1)
        {
            var a = new Adventurer(name) { Copper = copper, Water = water, Traits = new List<string>() };
            if (cook) a.SetMainJobLevel(MainJob.Cook, 1);
            g.Adventurers.Add(a);
            return a;
        }

        static string NameThatWantsTheBook() =>
            Enumerable.Range(0, 1000).Select(i => $"Lector {i}").First(n => Guild.WantsCookBook(new Adventurer(n)));

        static int Buy(Guild g, string id) => g.BuyPrice(g.Story.FindResource(id));

        static (string, int)[] Items(TradeOffer o) => o.Items.Select(i => (i.resourceId, i.units)).ToArray();

        [Test]
        public void WithoutACanteenItWantsOneAndNeverATorchFirst()
        {
            var g = NewGuild();
            var a = Add(g, "Mira", copper: 5000, water: 0);
            a.Experience = 50;
            Assert.AreEqual(ShowcaseTuning.CanteenId, g.NextTradeOffer(a).Items[0].resourceId);
            g.ShelfUnits[ShowcaseTuning.CanteenId] = 0;
            Assert.IsFalse(g.NextTradeOffer(a)?.Items.Any(i => i.resourceId == ShowcaseTuning.TorchId) ?? false, "none left: it keeps its money");
            a.Water = 1;
            (g.CounterApprovalNeeded, g.BossAtShop) = (false, true);
            Assert.IsTrue(g.TryBuyTorch(a), "with water, a torch");
        }

        [Test]
        public void SellPackKeepsTheUnitsOnlyWhileTheBossHasToApprove()
        {
            var g = NewGuild();
            var cook = Add(g, "Mira", cook: true);
            cook.Pack[Guild.WoodId] = 4;
            cook.Pack[NeedsTuning.WheatId] = 3;
            var haul = new Haul();
            Assert.AreEqual(0, g.SellPack(cook, haul));
            Assert.AreEqual((4, 3, 1000, 0), (Guild.PackCount(cook, Guild.WoodId), cook.Wheat, g.Copper, g.StockUnits));
            Assert.AreEqual((true, false, false, 4), (haul.AwaitsBoss, haul.NoMoney, haul.Full, haul.Kept));

            // A shop owner keeps them too; only what its pack cannot hold goes to the deposit.
            var keeper = Add(g, "Sen");
            var shop = new Home { Owner = keeper, Plot = 0, IsShop = true };
            g.Homes.Add(shop);
            keeper.Pack[Guild.WoodId] = Guild.PackCapacityOf(keeper) + 5;
            g.SellPack(keeper);
            Assert.AreEqual(Guild.PackCapacityOf(keeper), Guild.PackCount(keeper, Guild.WoodId));
            Assert.AreEqual(5, shop.ShopStock.Values.Sum() + shop.ShopForSale.Values.Sum());
            Assert.AreEqual(0, g.StockUnits);

            g.CounterApprovalNeeded = false;
            int pay = 4 * Buy(g, Guild.WoodId);
            Assert.AreEqual(pay, g.SellPack(cook));
            Assert.AreEqual((0, pay, 1000 - pay, 4, pay),
                (Guild.PackCount(cook, Guild.WoodId), cook.Copper, g.Copper, g.StockUnits, g.PaidForResourcesToday));

            var adventurerGame = NewGuild();
            var me = Add(adventurerGame, "Jugador");
            me.ViewerId = Guild.PlayerViewerId;
            me.Pack[Guild.WoodId] = 2;
            Assert.Greater(adventurerGame.SellPack(me), 0, "the player's own character sells as before");

            // A viewer's adventurer queues like any other, so its units stay in the pack too.
            g.CounterApprovalNeeded = true;
            var watched = Add(g, "Ana");
            watched.ViewerId = "ana";
            watched.Pack[Guild.WoodId] = 2;
            Assert.AreEqual(0, g.SellPack(watched));
            Assert.AreEqual(2, Guild.PackCount(watched, Guild.WoodId));
            var sale = g.NextTradeOffer(watched);
            Assert.IsTrue(sale.Selling && g.AcceptTrade(sale));
            Assert.AreEqual((0, sale.Price), (Guild.PackCount(watched, Guild.WoodId), watched.Copper));
            Assert.IsNull(g.NextTradeOffer(watched), "sold once");
        }

        [Test]
        public void OffersComeCanteenFirstThenWheatThenBookThenSale()
        {
            var g = NewGuild();
            var wheat = g.Story.FindResource(NeedsTuning.WheatId);
            int unit = g.ShowcasePrice(wheat);
            var cook = Add(g, "Mira", 1000, cook: true, water: 0);
            cook.Pack[Guild.WoodId] = 5;

            var o = g.NextTradeOffer(cook);
            Assert.IsFalse(o.Selling);
            CollectionAssert.AreEqual(new[] { (ShowcaseTuning.CanteenId, 1) }, Items(o));
            cook.EmptyCanteens = 1;
            o = g.NextTradeOffer(cook);
            CollectionAssert.AreEqual(new[] { (NeedsTuning.WheatId, NeedsTuning.CookWheatBatch) }, Items(o));
            Assert.AreEqual(NeedsTuning.CookWheatBatch * unit, o.Price);

            // Wheat only when it can pay what it lacks for a loaf.
            cook.Wheat = 1;
            cook.Copper = (NeedsTuning.WheatPerBread - 2) * unit;
            Assert.IsTrue(g.NextTradeOffer(cook).Selling);
            cook.Copper = (NeedsTuning.WheatPerBread - 1) * unit;
            CollectionAssert.AreEqual(new[] { (NeedsTuning.WheatId, NeedsTuning.WheatPerBread - 1) }, Items(g.NextTradeOffer(cook)));
            cook.Wheat = NeedsTuning.WheatPerBread;
            o = g.NextTradeOffer(cook);
            Assert.IsTrue(o.Selling);
            CollectionAssert.AreEqual(new[] { (Guild.WoodId, 5) }, Items(o));
            Assert.AreEqual(5 * Buy(g, Guild.WoodId), o.Price);

            var reader = Add(g, NameThatWantsTheBook(), g.ShowcaseBookSalePrice() * ShowcaseTuning.NpcBookComfort);
            reader.Pack[Guild.WoodId] = 2;
            o = g.NextTradeOffer(reader);
            Assert.IsFalse(o.Selling);
            CollectionAssert.AreEqual(new[] { (ShowcaseTuning.CookBookId, 1) }, Items(o));
            reader.Copper--;
            Assert.IsTrue(g.NextTradeOffer(reader).Selling);
        }

        [Test]
        public void ASaleOfferHoldsWhatTheGuildWouldBuyAsFarAsRoomAndTillReach()
        {
            var g = NewGuild();
            var a = Add(g, "Kaede");
            a.Pack[Guild.StoneId] = 3;
            a.Pack[Guild.WoodId] = 12;
            a.Pack["piel_lobo"] = 2;
            a.Pack["esporas"] = 4;
            a.Pack[ShowcaseTuning.CookBookId] = 1; // crafted: never bought
            g.SetUse("esporas", ResourceUse.NotBought);
            g.Homes.Add(new Home { Owner = a, Plot = 0, Stage = HomeStage.Plot }); // keeps 10 wood and 10 stone to build

            var o = g.NextTradeOffer(a);
            CollectionAssert.AreEquivalent(new[] { (Guild.WoodId, 2), ("piel_lobo", 2) }, Items(o));
            Assert.GreaterOrEqual(Buy(g, o.Items[0].resourceId), Buy(g, o.Items[1].resourceId), "dearest first");
            Assert.AreEqual(o.Items.Sum(i => i.units * Buy(g, i.resourceId)), o.Price);

            string first = o.Items[0].resourceId;
            g.Stock[Guild.StoneId] = Guild.BaseStockCapacity - 1;
            CollectionAssert.AreEqual(new[] { (first, 1) }, Items(g.NextTradeOffer(a)));
            g.Stock.Clear();
            g.Copper = Buy(g, first);
            CollectionAssert.AreEqual(new[] { (first, 1) }, Items(g.NextTradeOffer(a)));
            g.Copper = 0;
            Assert.IsNull(g.NextTradeOffer(a));
        }

        [Test]
        public void ViewersAskLikeAnyOtherAndNothingIsOfferedForThePlayerOrWithoutApproval()
        {
            var g = NewGuild();
            var viewer = Add(g, "Ana", 1000, water: 0);
            viewer.ViewerId = "ana";
            viewer.Pack[Guild.WoodId] = 3;
            CollectionAssert.AreEqual(new[] { (ShowcaseTuning.CanteenId, 1) }, Items(g.NextTradeOffer(viewer)));
            viewer.Water = 1;
            Assert.IsTrue(g.NextTradeOffer(viewer).Selling);
            Assert.IsNull(g.NextTradeOffer(null));

            var npc = Add(g, "Bram", 1000, water: 0);
            Assert.IsNotNull(g.NextTradeOffer(npc));
            g.CounterApprovalNeeded = false;
            Assert.IsNull(g.NextTradeOffer(npc));

            g.CounterApprovalNeeded = true;
            viewer.ViewerId = Guild.PlayerViewerId;
            Assert.IsNull(g.NextTradeOffer(viewer));
        }

        [Test]
        public void AcceptingMovesMoneyAndGoodsLikeTheAutomaticPath()
        {
            var g = NewGuild();
            var cook = Add(g, "Mira", 1000, cook: true);
            var o = g.NextTradeOffer(cook);
            Assert.IsNull(g.TradeBlocker(o));
            Assert.IsTrue(g.AcceptTrade(o));
            Assert.AreEqual((1000 - o.Price, NeedsTuning.CookWheatBatch, 1000 + o.Price, o.Price),
                (cook.Copper, cook.Wheat, g.Copper, g.ShopIncomeToday));
            Assert.IsTrue(cook.Memories.Entries.Any(m => m.Kind == MemoryKind.Purchase));

            var reader = Add(g, NameThatWantsTheBook(), 1000);
            Assert.IsTrue(g.AcceptTrade(g.NextTradeOffer(reader)));
            Assert.AreEqual((1, 1000 - g.ShowcaseBookSalePrice()), (reader.MainJobLevel(MainJob.Cook), reader.Copper));

            var seller = Add(g, "Kaede");
            seller.Pack[Guild.WoodId] = 5;
            o = g.NextTradeOffer(seller);
            int till = g.Copper;
            Assert.IsTrue(g.AcceptTrade(o));
            Assert.AreEqual((o.Price, till - o.Price, 5, o.Price, 0),
                (seller.Copper, g.Copper, g.Stock[Guild.WoodId], g.PaidForResourcesToday, Guild.PackCount(seller, Guild.WoodId)));
            Assert.IsTrue(seller.Memories.Entries.Any(m => m.Kind == MemoryKind.GoodSale || m.Kind == MemoryKind.BadSale));
            Assert.IsFalse(g.AcceptTrade(o), "it no longer has the wood");
        }

        // Author, 2026-12-27: only what is on the counter is sold, and the till keeps all of it.
        [Test]
        public void OnlyWhatIsOnTheCounterIsSoldAndTheTillKeepsItAll()
        {
            var g = NewGuild();
            var wheat = g.Story.FindResource(NeedsTuning.WheatId);
            int unitPrice = g.ShowcasePrice(wheat), unitCrown = g.ShowcaseCrownCost(wheat);
            g.ShelfUnits[NeedsTuning.WheatId] = 3;
            g.Stock[NeedsTuning.WheatId] = 7;
            var cook = Add(g, "Mira", 1000, cook: true);
            var o = g.NextTradeOffer(cook);
            Assert.AreEqual((3, 3 * unitPrice), (o.Items[0].units, o.Price));
            Assert.IsTrue(g.AcceptTrade(o));
            Assert.AreEqual((0, 7, 1000 + 3 * unitPrice, 3), (g.OnShelf(NeedsTuning.WheatId), g.StockUnits, g.Copper, cook.Wheat), "the storeroom is another inventory");
            cook.Wheat = 0;
            Assert.AreEqual(null, g.NextTradeOffer(cook)?.Items.Find(i => i.resourceId == NeedsTuning.WheatId).resourceId, "sold out");

            // The player as an adventurer: the Crown still supplies what the counter lacks, and takes its cost.
            g.ShelfUnits[NeedsTuning.WheatId] = 2;
            g.BossAtShop = true; // the shop is open
            var me = Add(g, "Yo", 1000);
            me.ViewerId = Guild.PlayerViewerId;
            int till = g.Copper;
            Assert.IsTrue(g.BuyFromShowcase(wheat, 3));
            Assert.AreEqual((0, till + 2 * unitPrice + (unitPrice - unitCrown), 1000 - 3 * unitPrice),
                (g.OnShelf(NeedsTuning.WheatId), g.Copper, me.Copper));
        }

        [Test]
        public void NpcsBuyNothingByThemselvesWhileTheBossHasToApprove()
        {
            var g = NewGuild();
            g.BossAtShop = true;
            var cook = Add(g, "Mira", 1000, cook: true, water: 0);
            var reader = Add(g, NameThatWantsTheBook(), 1000);
            Assert.IsFalse(g.TryBuyCanteen(cook));
            Assert.IsFalse(g.TryBuyWheat(cook));
            Assert.IsFalse(g.TryBuyJobBook(reader));
            Assert.AreEqual((1000, 1000, 1000), (cook.Copper, reader.Copper, g.Copper));
            var watched = Add(g, "Ana", 1000, water: 0);
            watched.ViewerId = "ana";
            Assert.IsFalse(g.TryBuyCanteen(watched), "a viewer's adventurer asks as well");

            g.CounterApprovalNeeded = false;
            Assert.IsTrue(g.TryBuyCanteen(cook));
            Assert.IsTrue(g.TryBuyWheat(cook));
            Assert.IsTrue(g.TryBuyJobBook(reader));
        }

        [Test]
        public void ABlockedOfferSaysWhyAndChangesNothing()
        {
            var g = NewGuild();
            var seller = Add(g, "Kaede");
            seller.Pack[Guild.WoodId] = 5;
            var sale = g.NextTradeOffer(seller);

            void Blocked(TradeOffer o, string reason)
            {
                var before = (o.Adventurer.Copper, o.Adventurer.EmptyCanteens, Guild.PackCount(o.Adventurer, Guild.WoodId), g.Copper, g.StockUnits, g.ShopIncomeToday);
                Assert.AreEqual(reason, g.TradeBlocker(o));
                Assert.IsFalse(g.AcceptTrade(o));
                Assert.AreEqual(before, (o.Adventurer.Copper, o.Adventurer.EmptyCanteens, Guild.PackCount(o.Adventurer, Guild.WoodId), g.Copper, g.StockUnits, g.ShopIncomeToday));
            }

            g.Copper = 0;
            Blocked(sale, "No alcanza la caja");
            g.Copper = 1000;
            g.Stock[Guild.StoneId] = Guild.BaseStockCapacity - 4;
            Blocked(sale, "Almacén lleno");
            g.Stock.Clear();
            seller.Pack[Guild.WoodId] = 4;
            Blocked(sale, "Ya no lo tiene");

            var thirsty = Add(g, "Bram", 1000, water: 0);
            var canteen = g.NextTradeOffer(thirsty);
            thirsty.Copper = canteen.Price - 1;
            Blocked(canteen, "Ya no le alcanza el dinero");
            thirsty.Copper = 1000;
            thirsty.Water = 1;
            Blocked(canteen, "Ya no puede comprarlo");
        }

        [Test]
        public void AdventurersDoNotBuySpareCanteensOnceTheyOwnOne()
        {
            var g = NewGuild();
            var veteran = Add(g, "Bram", copper: 500, cook: true, water: 1);
            veteran.Wheat = NeedsTuning.WheatPerBread;
            veteran.Experience = 25;

            var offer = g.NextTradeOffer(veteran);
            if (offer != null)
                CollectionAssert.DoesNotContain(Items(offer), (ShowcaseTuning.CanteenId, 1));

            g.CounterApprovalNeeded = false;
            g.BossAtShop = true;
            Assert.IsFalse(g.TryBuySpareCanteen(veteran, out int paid));
            Assert.AreEqual(0, paid);
            Assert.AreEqual((1, 0), (veteran.Water, veteran.EmptyCanteens));
        }

        [Test]
        public void BossCanBuyPartialUnitsFromNpcSaleOfferLeavingRemainderInPack()
        {
            var g = NewGuild();
            var seller = Add(g, "Kaede", copper: 0);
            seller.Pack[Guild.WoodId] = 5;
            seller.Pack[Guild.StoneId] = 4;

            var offer = g.NextTradeOffer(seller);
            Assert.IsNotNull(offer);
            Assert.IsTrue(offer.Selling);

            var emptyPick = new System.Collections.Generic.Dictionary<string, int>
            {
                [Guild.WoodId] = 0,
                [Guild.StoneId] = 0,
            };
            Assert.AreEqual("Elige al menos 1 unidad", g.TradeBlocker(offer, emptyPick));
            Assert.IsFalse(g.AcceptTrade(offer, emptyPick));

            int woodPrice = g.BuyPrice(g.Story.FindResource(Guild.WoodId));
            int stonePrice = g.BuyPrice(g.Story.FindResource(Guild.StoneId));
            int expectedPaid = woodPrice * 2 + stonePrice * 1;
            int guildCopperBefore = g.Copper;

            var partialPick = new System.Collections.Generic.Dictionary<string, int>
            {
                [Guild.WoodId] = 2,
                [Guild.StoneId] = 1,
            };
            Assert.AreEqual(expectedPaid, g.TradePrice(offer, partialPick));
            Assert.IsNull(g.TradeBlocker(offer, partialPick));
            Assert.IsTrue(g.AcceptTrade(offer, partialPick));

            Assert.AreEqual(guildCopperBefore - expectedPaid, g.Copper);
            Assert.AreEqual(expectedPaid, seller.Copper);
            Assert.AreEqual(2, g.Stock[Guild.WoodId]);
            Assert.AreEqual(1, g.Stock[Guild.StoneId]);
            Assert.AreEqual(3, Guild.PackCount(seller, Guild.WoodId));
            Assert.AreEqual(3, Guild.PackCount(seller, Guild.StoneId));
        }
    }
}
