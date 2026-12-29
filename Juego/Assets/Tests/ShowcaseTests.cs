using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class ShowcaseTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        static Guild NewGuildWithRealData(int copper = 0, KingdomId kingdom = KingdomId.None) =>
            new Guild { Copper = copper, Kingdom = kingdom, Story = RealData(), Seed = 42, Day = 1 };

        static Guild AdventurerGuild(int guildCopper, int playerCopper, KingdomId kingdom = KingdomId.None, bool open = true)
        {
            var g = NewGuildWithRealData(guildCopper, kingdom);
            var me = new Adventurer("Jugador") { ViewerId = Guild.PlayerViewerId, Copper = playerCopper };
            g.Adventurers.Add(me);
            if (open)
            {
                g.Copper += Guild.ReceptionistPrice(0);
                Assert.IsTrue(g.HireReceptionist(0, new Random(1)));
            }
            return g;
        }

        [Test]
        public void NewGuildStartsWithOnePermanentCounterThatCannotBeBoughtOrRefunded()
        {
            var g = new Guild { Copper = Guild.ShopCounterCost * 3 };
            Assert.AreEqual(1, g.BuiltCount(Building.ShopCounter));
            Assert.AreEqual(ShopTuning.Slots(1), g.ShopSlotsFree);
            Assert.IsFalse(g.GuildShopOpen, "closed until Boss is at counter or a receptionist is hired");

            Assert.IsFalse(g.Build(Building.ShopCounter));
            Assert.AreEqual(1, g.BuiltCount(Building.ShopCounter));
            Assert.AreEqual(Guild.ShopCounterCost * 3, g.Copper);

            Assert.IsFalse(g.Refund(Building.ShopCounter));
            Assert.AreEqual(1, g.BuiltCount(Building.ShopCounter));
            Assert.AreEqual(Guild.ShopCounterCost * 3, g.Copper);
        }

        [Test]
        public void MigrationBelow57RefundsOldCountersWithKingdomDiscountAndSetsCountToOne()
        {
            // 1) Old save with 0 counters: no refund, count becomes 1, ignores legacy ShopkeeperHired.
            const string v56None = "{\"Version\":56,\"Copper\":250,\"Built\":[0,0,0,0,0,0],\"ShopkeeperHired\":true}";
            var dNone = SaveFormat.Read(v56None);
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            Assert.AreEqual(SaveFormat.Version, dNone.Version);
            var gNone = SaveFormat.Restore(dNone);
            Assert.AreEqual(250, gNone.Copper);
            Assert.AreEqual(1, gNone.BuiltCount(Building.ShopCounter));

            // 2) Old save with 2 counters in default kingdom: refunds 2 * ShopCounterCost; its placement goes, the shop being an end of the one counter since 88.
            const string v56Two = "{\"Version\":56,\"Copper\":100,\"Built\":[1,0,0,0,0,2],"
                + "\"Placements\":[{\"Type\":5,\"X\":2.5,\"Y\":0,\"Z\":4.0,\"Yaw\":90,\"Seed\":123}]}";
            var dTwo = SaveFormat.Read(v56Two);
            Assert.AreEqual(0, dTwo.Placements.Count);
            var gTwo = SaveFormat.Restore(dTwo);
            Assert.AreEqual(100 + 2 * Guild.Cost(Building.ShopCounter), gTwo.Copper);
            Assert.AreEqual(1, gTwo.BuiltCount(Building.ShopCounter));
            Assert.AreEqual(1, gTwo.BuiltCount(Building.Table));

            // 3) Old save in Selvarda: refunds at Selvarda's discounted building cost.
            int selvardaRefund = 2 * Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, Guild.Cost(Building.ShopCounter));
            string v56Selvarda = $"{{\"Version\":56,\"Copper\":50,\"Kingdom\":{(int)KingdomId.Selvarda},\"Built\":[0,0,0,0,0,2]}}";
            var gSelvarda = SaveFormat.Restore(SaveFormat.Read(v56Selvarda));
            Assert.AreEqual(50 + selvardaRefund, gSelvarda.Copper);
            Assert.AreEqual(1, gSelvarda.BuiltCount(Building.ShopCounter));
            Assert.Less(selvardaRefund, 2 * Guild.Cost(Building.ShopCounter));
        }

        [Test]
        public void WoodcuttersAxeIsACommonUtensilBoughtAtTheShowcase()
        {
            var g = NewGuildWithRealData();
            g.BossCopper = 5000;
            var axe = g.Story.FindResource(ShowcaseTuning.AxeId);
            Assert.AreEqual((ShowcaseTuning.GoodsUtensil, Rarity.Common), (axe.Goods, axe.Rarity));
            Assert.AreEqual((42, 60), (g.ShowcaseCrownCost(axe), g.ShowcasePrice(axe)));
            Assert.IsFalse(g.PlayerHasAxe);
            Assert.IsFalse(g.BuyFromShowcase(axe, 1), "none on the counter");
            g.WithShelves(axe.Id);
            Assert.IsTrue(g.BuyFromShowcase(axe, 1));
            Assert.IsTrue(g.PlayerHasAxe, "the axe in the backpack is what lets the player fell trees");
        }

        [Test]
        public void ShowcaseTabsAndPricesFollowTuningAndKingdomSalePriceFloor()
        {
            var g = NewGuildWithRealData(copper: 5000);
            var wheat = g.Story.FindResource("trigo");
            var book = g.Story.FindResource(ShowcaseTuning.CookBookId);
            var canteen = g.Story.FindResource(ShowcaseTuning.CanteenId);
            var potion = g.Story.FindResource("pocion_menor");

            Assert.IsNotNull(wheat);
            Assert.AreEqual(("fardo de trigo", "fardos de trigo", 2, Rarity.Common, true, false),
                (wheat.Unit, wheat.Units, wheat.Price, wheat.Rarity, wheat.Trivial, wheat.Crafted));
            Assert.IsNotNull(book);
            Assert.AreEqual((ShowcaseTuning.GoodsBook, true, 100), (book.Goods, book.Crafted, book.Price));
            Assert.IsNotNull(canteen);
            Assert.AreEqual((ShowcaseTuning.GoodsUtensil, true, 20), (canteen.Goods, canteen.Crafted, canteen.Price));
            var fullCanteen = g.Story.FindResource(ShowcaseTuning.FullCanteenId);
            Assert.AreEqual(("agua", true, 20, Rarity.Common), (fullCanteen.Goods, fullCanteen.Crafted, fullCanteen.Price, fullCanteen.Rarity));
            Assert.IsFalse(g.IsSoldInShowcase(fullCanteen));
            Assert.IsFalse(g.ListResource(ShowcaseTuning.FullCanteenId));

            var resItems = g.ShowcaseItems(ShowcaseTab.Resources);
            var bookItems = g.ShowcaseItems(ShowcaseTab.Books);
            var utensilItems = g.ShowcaseItems(ShowcaseTab.Utensils);

            Assert.IsTrue(resItems.Exists(r => r.Id == "trigo"));
            Assert.IsFalse(resItems.Exists(r => r.Crafted || Guild.IsGoods(r)));
            CollectionAssert.AreEquivalent(new[] { ShowcaseTuning.CookBookId, ShowcaseTuning.SmithBookId, ShowcaseTuning.TannerBookId, ShowcaseTuning.TailorBookId, ShowcaseTuning.AlchemistBookId, ShowcaseTuning.AppraiserBookId }, bookItems.Select(r => r.Id).ToArray());
            CollectionAssert.AreEqual(new[] { ShowcaseTuning.CanteenId, ShowcaseTuning.TorchId, ShowcaseTuning.AxeId, ShowcaseTuning.RodId, ShowcaseTuning.BaitId }, utensilItems.Select(r => r.Id).Where(id => !Ammo.IsAmmo(id)).ToArray());
            var rod = g.Story.FindResource(ShowcaseTuning.RodId);
            var bait = g.Story.FindResource(ShowcaseTuning.BaitId);
            Assert.AreEqual((Rarity.Common, Rarity.Common), (rod.Rarity, bait.Rarity), "fishing gear is tagged with its rarity");
            Assert.AreEqual((35, 1), (g.ShowcaseCrownCost(rod), g.ShowcaseCrownCost(bait)));
            Assert.AreEqual((ShowcaseTuning.RodPrice, ShowcaseTuning.BaitPrice), (g.ShowcasePrice(rod), g.ShowcasePrice(bait)));
            Assert.IsFalse(g.IsSoldInShowcase(potion));

            int wheatPrice = Math.Max(1, g.PriceToday(wheat) * (100 + ShowcaseTuning.ResourceCrownMarkup) / 100) * ShowcaseTuning.ResourcePriceFactor;
            Assert.AreEqual((ShopTuning.Wholesale(wheatPrice), wheatPrice), (g.ShowcaseCrownCost(wheat), g.ShowcasePrice(wheat)));

            Assert.AreEqual(140, g.ShowcaseCrownCost(book));
            Assert.AreEqual(ShowcaseTuning.BookPrice, g.ShowcasePrice(book));
            Assert.AreEqual(28, g.ShowcaseCrownCost(canteen));
            Assert.AreEqual(ShowcaseTuning.CanteenPrice, g.ShowcasePrice(canteen));

            // Ondar applies sale price modifier, never below Crown cost.
            var ondar = NewGuildWithRealData(copper: 5000, kingdom: KingdomId.Ondar);
            int expectedOndarBook = Math.Max(140, Kingdoms.ApplySalePrice(KingdomId.Ondar, ShowcaseTuning.BookPrice));
            Assert.AreEqual(expectedOndarBook, ondar.ShowcasePrice(book));
            Assert.GreaterOrEqual(ondar.ShowcasePrice(wheat), ondar.ShowcaseCrownCost(wheat));
        }

        [Test]
        public void BuyFromShowcaseMoneyFlowWorksInBossAndAdventurerModes()
        {
            // Boss mode: pays only the Crown's cost from his own money, never into the red; the till neither pays nor lends.
            var boss = NewGuildWithRealData(copper: 1000).WithShelves(ShowcaseTuning.CookBookId);
            boss.BossCopper = 150;
            var book = boss.Story.FindResource(ShowcaseTuning.CookBookId);
            Assert.IsFalse(boss.BuyFromShowcase(book, 2), "must not go into the red");
            Assert.AreEqual((150, 1000), (boss.BossCopper, boss.Copper));
            Assert.AreEqual(0, boss.PlayerGear.CountResource(ShowcaseTuning.CookBookId));

            Assert.IsTrue(boss.BuyFromShowcase(book, 1));
            Assert.AreEqual((10, 1140), (boss.BossCopper, boss.Copper), "at cost, and the till keeps it: the guild had paid the Crown");
            Assert.AreEqual((140, ShopTuning.SlotUnits - 1), (boss.ShopIncomeToday, boss.OnShelf(book.Id)));
            Assert.AreEqual(1, boss.PlayerGear.CountResource(ShowcaseTuning.CookBookId));

            // Adventurer mode: pays sale price, till receives margin and ShopIncomeToday adds margin.
            var advGuild = AdventurerGuild(guildCopper: 50, playerCopper: 300, open: true);
            var me = advGuild.PlayerAdventurer;
            int price = advGuild.ShowcasePrice(book);
            int margin = price - 140; // nobody runs the guild: the Crown supplies it

            Assert.IsFalse(advGuild.BuyFromShowcase(book, 2), "not enough adventurer copper");
            Assert.AreEqual(300, me.Copper);
            Assert.AreEqual(50, advGuild.Copper);

            Assert.IsTrue(advGuild.BuyFromShowcase(book, 1));
            Assert.AreEqual(300 - price, me.Copper);
            Assert.AreEqual(50 + margin, advGuild.Copper);
            Assert.AreEqual(margin, advGuild.ShopIncomeToday);
            Assert.AreEqual(1, advGuild.PlayerGear.CountResource(ShowcaseTuning.CookBookId));
        }

        [Test]
        public void ClosedShopBlocksAdventurerShowcasePurchasesUntilReceptionistOrBossOpensIt()
        {
            var g = AdventurerGuild(guildCopper: 50, playerCopper: 500, open: false);
            var book = g.Story.FindResource(ShowcaseTuning.CookBookId);
            Assert.IsFalse(g.GuildShopOpen);

            Assert.IsFalse(g.BuyFromShowcase(book, 1));
            Assert.AreEqual(500, g.PlayerAdventurer.Copper);
            Assert.AreEqual(50, g.Copper);
            Assert.AreEqual(0, g.PlayerGear.CountResource(ShowcaseTuning.CookBookId));

            g.Copper += Guild.ReceptionistPrice(0);
            Assert.IsTrue(g.HireReceptionist(0, new Random(2)));
            Assert.IsTrue(g.GuildShopOpen);
            Assert.IsTrue(g.BuyFromShowcase(book, 1));
            Assert.AreEqual(1, g.PlayerGear.CountResource(ShowcaseTuning.CookBookId));
        }

        [Test]
        public void CanteenCarryLimitIsEnforcedAtomically()
        {
            var g = NewGuildWithRealData();
            g.BossCopper = 1000;
            g.WithShelves(ShowcaseTuning.CanteenId);
            var canteen = g.Story.FindResource(ShowcaseTuning.CanteenId);

            Assert.IsFalse(g.BuyFromShowcase(canteen, ShowcaseTuning.CanteenCarry + 1));
            Assert.AreEqual(1000, g.BossCopper);
            Assert.AreEqual(0, g.PlayerGear.CountResource(ShowcaseTuning.CanteenId));

            Assert.IsTrue(g.BuyFromShowcase(canteen, 2));
            Assert.IsFalse(g.BuyFromShowcase(canteen, 2), "2 + 2 exceeds CanteenCarry");
            Assert.AreEqual(2, g.PlayerGear.CountResource(ShowcaseTuning.CanteenId));

            Assert.IsTrue(g.BuyFromShowcase(canteen, 1));
            Assert.AreEqual(ShowcaseTuning.CanteenCarry, g.PlayerGear.CountResource(ShowcaseTuning.CanteenId));
            Assert.IsFalse(g.BuyFromShowcase(canteen, 1));
            Assert.AreEqual(1000 - ShowcaseTuning.CanteenCarry * 28, g.BossCopper);

            // Full canteens count towards the limit too.
            Assert.AreEqual(ShowcaseTuning.CanteenCarry, g.FillCanteens(null));
            Assert.IsFalse(g.BuyFromShowcase(canteen, 1));
            Assert.IsTrue(g.PlayerGear.RemoveResourceUnits(ShowcaseTuning.FullCanteenId, 1));
            Assert.IsTrue(g.BuyFromShowcase(canteen, 1));
        }

        [Test]
        public void NpcTryBuyCanteenRespectsEligibilityOpenShopMoneyAndMemory()
        {
            var g = NewGuildWithRealData(copper: 100);
            int price = g.ShowcasePrice(g.Story.FindResource(ShowcaseTuning.CanteenId));
            var npc = new Adventurer("Mira") { Copper = price };
            Assert.IsFalse(g.TryBuyCanteen(npc), "closed shop");

            g.BossAtShop = true;
            Assert.IsFalse(g.TryBuyCanteen(null));
            var me = new Adventurer("Jugador") { ViewerId = Guild.PlayerViewerId, Copper = price };
            g.Adventurers.Add(me);
            Assert.IsFalse(g.TryBuyCanteen(me), "the player buys at the counter window");
            Assert.IsFalse(g.TryBuyCanteen(new Adventurer("Llena") { Copper = price, Water = 1 }));
            Assert.IsFalse(g.TryBuyCanteen(new Adventurer("Vacia") { Copper = price, EmptyCanteens = 1 }));
            Assert.IsFalse(g.TryBuyCanteen(new Adventurer("Pobre") { Copper = price - 1 }));
            Assert.AreEqual((100, 0), (g.Copper, g.ShopIncomeToday));

            Assert.IsTrue(g.TryBuyCanteen(npc, out int paid));
            Assert.AreEqual(price, paid);
            Assert.AreEqual((0, 0, 1), (npc.Copper, npc.Water, npc.EmptyCanteens));
            int margin = price - 28; // adventurer mode
            Assert.AreEqual((100 + margin, margin), (g.Copper, g.ShopIncomeToday));
            Assert.IsTrue(npc.Memories.Entries.Exists(m => m.Kind == MemoryKind.Purchase && m.Other == Memory.BossId));
        }

        [Test]
        public void ActiveCrownOrderExcludesResourceFromShowcase()
        {
            var g = NewGuildWithRealData(copper: 5000);
            var pelt = g.Story.FindResource("piel_lobo");
            Assert.IsNotNull(pelt);
            Assert.IsTrue(g.IsSoldInShowcase(pelt));

            g.Events.Add(new PriceEvent
            {
                Kind = Guild.CrownOrderKind,
                ResourceId = pelt.Id,
                Multiplier = Guild.CrownOrderMultiplier,
                EndDay = g.Day + 3,
                Wanted = 20,
            });

            Assert.IsFalse(g.IsSoldInShowcase(pelt));
            Assert.IsFalse(g.ShowcaseItems(ShowcaseTab.Resources).Exists(r => r.Id == pelt.Id));
            Assert.IsFalse(g.BuyFromShowcase(pelt, 1));
            Assert.AreEqual(5000, g.Copper);
        }

        [Test]
        public void GoodsNeverAppearInDungeonChestsOrCrownOrders()
        {
            var story = RealData();
            var goodsIds = new HashSet<string>(story.Resources.Where(Guild.IsGoods).Select(r => r.Id), StringComparer.Ordinal);
            Assert.IsTrue(goodsIds.Contains(ShowcaseTuning.CookBookId));
            Assert.IsTrue(goodsIds.Contains(ShowcaseTuning.CanteenId));
            Assert.IsTrue(goodsIds.Contains(ShowcaseTuning.FullCanteenId));

            var table = DungeonLoot.Table(story);
            foreach (var row in table)
            {
                if (row.Kind == ChestEntryKind.Resource)
                    Assert.IsFalse(goodsIds.Contains(row.Id), $"Goods item {row.Id} must never appear in chests");
            }

            // Advance many days across multiple guilds to trigger many Crown orders.
            for (int seed = 1; seed <= 25; seed++)
            {
                var g = new Guild { Story = story, Seed = seed };
                var rng = new Random(seed);
                for (int d = 0; d < 20; d++)
                {
                    var dawn = g.Advance(d == 0 ? 0 : Guild.DaySeconds, rng, (r, dg, n) => "M");
                    if (dawn?.OrderStarted != null)
                        Assert.IsFalse(goodsIds.Contains(dawn.OrderStarted), $"Goods item {dawn.OrderStarted} must never be a Crown order");
                }
            }
        }

        [Test]
        public void ReadJobBookUnlocksCookInBothModesAndRejectsDuplicatesOrMissing()
        {
            // Boss mode.
            var boss = NewGuildWithRealData();
            boss.BossCopper = 500;
            Assert.AreEqual(0, boss.PlayerMainJobLevel(MainJob.Cook));
            Assert.IsFalse(boss.ReadJobBook(ShowcaseTuning.CookBookId), "no book in backpack");
            Assert.IsFalse(boss.ReadJobBook(ShowcaseTuning.CanteenId), "canteen is not a job book");

            Assert.IsTrue(boss.WithShelves(ShowcaseTuning.CookBookId).BuyFromShowcase(ShowcaseTuning.CookBookId, 2));
            Assert.IsTrue(boss.ReadJobBook(ShowcaseTuning.CookBookId, out var learned));
            Assert.AreEqual(MainJob.Cook, learned);
            Assert.AreEqual(1, boss.PlayerMainJobLevel(MainJob.Cook));
            Assert.AreEqual(1, boss.BossMainJobLevel(MainJob.Cook));
            Assert.AreEqual(1, boss.PlayerGear.CountResource(ShowcaseTuning.CookBookId), "consumed exactly one book");

            Assert.IsFalse(boss.ReadJobBook(ShowcaseTuning.CookBookId), "already unlocked");
            Assert.AreEqual(1, boss.PlayerGear.CountResource(ShowcaseTuning.CookBookId), "second book not consumed");

            // Adventurer mode.
            var advGuild = AdventurerGuild(guildCopper: 0, playerCopper: 500, open: true);
            Assert.IsTrue(advGuild.BuyFromShowcase(ShowcaseTuning.CookBookId, 1));
            Assert.IsTrue(advGuild.ReadJobBook(ShowcaseTuning.CookBookId));
            Assert.AreEqual(1, advGuild.PlayerMainJobLevel(MainJob.Cook));
            Assert.AreEqual(1, advGuild.PlayerAdventurer.MainJobLevel(MainJob.Cook));
            Assert.AreEqual(0, advGuild.BossMainJobLevel(MainJob.Cook));
        }

        [Test]
        public void NpcTryBuyJobBookRespectsEligibilityMoneyMarginAndMemory()
        {
            string willingName = null, unwillingName = null;
            int willingCount = 0;
            var probeGuild = new Guild();
            for (int i = 0; i < 400; i++)
            {
                string candidate = $"Aventurero_{i}";
                var candAdv = new Adventurer(candidate);
                bool wants = Guild.WantsCookBook(candAdv);
                if (wants)
                {
                    willingCount++;
                    willingName ??= candidate;
                }
                else if (probeGuild.WantedBook(candAdv) == null)
                {
                    unwillingName ??= candidate;
                }
            }
            Assert.IsNotNull(willingName);
            Assert.IsNotNull(unwillingName);
            Assert.That(willingCount, Is.InRange(60, 140), "hash should pick roughly CookWishPercent of names");

            var g = NewGuildWithRealData(copper: 100).WithShelves(ShowcaseTuning.CookBookId);
            int bookPrice = g.ShowcaseBookSalePrice();
            int comfort = bookPrice * ShowcaseTuning.NpcBookComfort;

            // Closed shop blocks NPC purchase.
            var npc = new Adventurer(willingName) { Copper = comfort };
            Assert.IsFalse(g.TryBuyJobBook(npc));
            Assert.AreEqual(0, npc.MainJobLevel(MainJob.Cook));

            // Open shop via BossAtShop.
            g.BossAtShop = true;

            // A chat viewer's buys it like any other (in a guild of its own here: the till below stays as it was).
            var viewer = new Adventurer(willingName) { ViewerId = "viewer_1", Copper = comfort * 2 };
            var viewerGuild = NewGuildWithRealData(copper: 100).WithShelves(ShowcaseTuning.CookBookId);
            Assert.IsFalse(viewerGuild.TryBuyJobBook(viewer), "closed shop");
            viewerGuild.BossAtShop = true;
            Assert.IsTrue(viewerGuild.TryBuyJobBook(viewer));
            Assert.AreEqual(1, viewer.MainJobLevel(MainJob.Cook));

            // PlayerAdventurer rejected.
            var playerAdv = new Adventurer(willingName) { ViewerId = Guild.PlayerViewerId, Copper = comfort * 2 };
            g.Adventurers.Add(playerAdv);
            Assert.IsFalse(g.TryBuyJobBook(playerAdv));

            // Unwilling name rejected.
            var unwilling = new Adventurer(unwillingName) { Copper = comfort * 2 };
            Assert.IsFalse(g.TryBuyJobBook(unwilling));

            // Below comfort threshold rejected.
            var shortCopper = new Adventurer(willingName) { Copper = comfort - 1 };
            Assert.IsFalse(g.TryBuyJobBook(shortCopper));

            // Already has another principal job rejected.
            var smith = new Adventurer(willingName) { Copper = comfort * 2 };
            smith.SetMainJobLevel(MainJob.Blacksmith, 1);
            Assert.IsFalse(g.TryBuyJobBook(smith));

            // Eligible NPC buys, pays price, till receives margin, learns Cook level 1, adds Purchase memory about Boss.
            Assert.IsTrue(g.TryBuyJobBook(npc, out int paid));
            Assert.AreEqual(bookPrice, paid);
            Assert.AreEqual(comfort - bookPrice, npc.Copper);
            int expectedMargin = bookPrice; // from the counter: already paid to the Crown
            Assert.AreEqual(100 + expectedMargin, g.Copper);
            Assert.AreEqual(expectedMargin, g.ShopIncomeToday);
            Assert.AreEqual(1, npc.MainJobLevel(MainJob.Cook));
            Assert.IsTrue(npc.Memories.Entries.Exists(m => m.Kind == MemoryKind.Purchase && m.Other == Memory.BossId));

            // Cannot buy again once they have a principal job.
            npc.Copper = comfort * 2;
            Assert.IsFalse(g.TryBuyJobBook(npc));
        }

        [Test]
        public void MainJobsSurviveSaveRoundTripClampOutOfRangeAndMigrateFromV56()
        {
            var g = NewGuildWithRealData();
            g.BossCopper = 500;
            g.WithShelves(ShowcaseTuning.CookBookId);
            Assert.IsTrue(g.BuyFromShowcase(ShowcaseTuning.CookBookId, 1));
            Assert.IsTrue(g.ReadJobBook(ShowcaseTuning.CookBookId));

            var cook = new Adventurer("Bram");
            cook.SetMainJobLevel(MainJob.Cook, 12);
            var builder = new Adventurer("Ceci");
            builder.SetMainJobLevel(MainJob.Builder, 7);
            g.Adventurers.AddRange(new[] { cook, builder });

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var read = SaveFormat.Read(json);
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)
            Assert.AreEqual(SaveFormat.Version, read.Version);
            var restored = SaveFormat.Restore(read);

            Assert.AreEqual(1, restored.BossMainJobLevel(MainJob.Cook));
            Assert.AreEqual(0, restored.BossMainJobLevel(MainJob.Blacksmith));
            Assert.AreEqual(12, restored.Adventurers[0].MainJobLevel(MainJob.Cook));
            Assert.AreEqual(7, restored.Adventurers[1].MainJobLevel(MainJob.Builder));

            // Out-of-range clamping and null/short/long array tolerance.
            var edge = SaveFormat.Capture(g);
            edge.PlayerMainJobs = new[] { -5, 150, 3 }; // shorter + out-of-range
            edge.Adventurers[0].MainJobs = null;
            edge.Adventurers[1].MainJobs = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }; // longer
            var edgeRestored = SaveFormat.Restore(edge);
            Assert.AreEqual(0, edgeRestored.BossMainJobLevel(MainJob.Blacksmith));
            Assert.AreEqual(100, edgeRestored.BossMainJobLevel(MainJob.Tanner));
            Assert.AreEqual(3, edgeRestored.BossMainJobLevel(MainJob.Tailor));
            Assert.AreEqual(0, edgeRestored.BossMainJobLevel(MainJob.Cook));
            Assert.AreEqual(0, edgeRestored.Adventurers[0].MainJobLevel(MainJob.Cook));
            Assert.AreEqual(7, edgeRestored.Adventurers[1].MainJobLevel(MainJob.Builder));

            // Version 56 save defaults all principal jobs to 0.
            const string v56 = "{\"Version\":56,\"Copper\":200,\"Adventurers\":[{\"Name\":\"Viejo\",\"Rank\":0,\"Level\":1}]}";
            var migrated = SaveFormat.Restore(SaveFormat.Read(v56));
            for (int i = 0; i < ShowcaseTuning.MainJobCount; i++)
            {
                Assert.AreEqual(0, migrated.BossMainJobLevel((MainJob)i));
                Assert.AreEqual(0, migrated.Adventurers[0].MainJobLevel((MainJob)i));
            }
        }

        [Test]
        public void AdventurerBuysListedResourcesAtomicallyThroughSalePriceIntoPlayerGear()
        {
            // Boss mode cannot use BuyListedResource.
            var boss = NewGuildWithRealData(copper: 500);
            boss.BossAtShop = true;
            boss.Stock["piel_lobo"] = 10;
            Assert.IsTrue(boss.ListResource("piel_lobo", 20));
            Assert.IsFalse(boss.BuyListedResource("piel_lobo", 1));

            // Closed shop blocks adventurer purchase.
            var closed = AdventurerGuild(guildCopper: 50, playerCopper: 500, open: false);
            closed.Stock["piel_lobo"] = 10;
            Assert.IsTrue(closed.ListResource("piel_lobo", 20));
            Assert.IsFalse(closed.BuyListedResource("piel_lobo", 1));
            Assert.AreEqual(500, closed.PlayerAdventurer.Copper);
            Assert.AreEqual(10, closed.OnShelf("piel_lobo"));

            // Open shop in Ondar applies Kingdoms.ApplySalePrice, all-or-nothing on stock, copper and backpack room.
            var g = AdventurerGuild(guildCopper: 100, playerCopper: 200, kingdom: KingdomId.Ondar, open: true);
            var me = g.PlayerAdventurer;
            g.Stock["piel_lobo"] = 8;
            Assert.IsTrue(g.ListResource("piel_lobo", 50));
            int expectedUnit = Kingdoms.ApplySalePrice(KingdomId.Ondar, 50); // 45
            Assert.AreEqual(expectedUnit, g.ListedResourcePlayerPrice("piel_lobo"));

            // Not enough stock -> atomic failure.
            Assert.IsFalse(g.BuyListedResource("piel_lobo", 9));
            Assert.AreEqual((8, 200, 100, 0), (g.OnShelf("piel_lobo"), me.Copper, g.Copper, g.PlayerGear.CountResource("piel_lobo")));

            // Not enough copper -> atomic failure (5 * 45 = 225 > 200).
            Assert.IsFalse(g.BuyListedResource("piel_lobo", 5));
            Assert.AreEqual((8, 200, 100, 0), (g.OnShelf("piel_lobo"), me.Copper, g.Copper, g.PlayerGear.CountResource("piel_lobo")));

            // Valid purchase of 4 units (4 * 45 = 180).
            Assert.IsTrue(g.BuyListedResource("piel_lobo", 4));
            Assert.AreEqual((4, 200 - 4 * expectedUnit, 100 + 4 * expectedUnit, 4 * expectedUnit, 4),
                (g.OnShelf("piel_lobo"), me.Copper, g.Copper, g.ShopIncomeToday, g.PlayerGear.CountResource("piel_lobo")));

            // Full backpack -> atomic failure even with enough stock and copper.
            me.Copper = 1000;
            for (int i = 0; i < BossGear.BackpackSize; i++)
                if (g.PlayerGear.Backpack[i] == null)
                    g.PlayerGear.Backpack[i] = GearItem.OfResource("piedra", GearTuning.StackMax);
            // Fill the remaining piel_lobo stack to max too.
            g.PlayerGear.AddResource("piel_lobo", GearTuning.StackMax - 4);
            Assert.AreEqual(0, g.PlayerGear.RoomFor("piel_lobo"));
            Assert.IsFalse(g.BuyListedResource("piel_lobo", 1));
            Assert.AreEqual((4, 1000), (g.OnShelf("piel_lobo"), me.Copper));
        }

        [Test]
        public void AdventurerBuysGuildWeaponWithSalePriceAndTaxIntoBackpack()
        {
            var g = AdventurerGuild(guildCopper: 200, playerCopper: 5000, kingdom: KingdomId.Ondar, open: false);
            var me = g.PlayerAdventurer;
            var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 12, null, Rarity.Rare);
            sword.AppraisedValue = 1000;
            g.Storage.Add(sword);
            Assert.IsTrue(g.PutOnSale(sword, 1000));

            // Closed shop blocks purchase.
            Assert.IsFalse(g.BuyGuildWeapon(sword));
            Assert.AreEqual(1, g.SaleList.Count);

            // Open shop: applies Ondar sale price and sale tax.
            g.BossAtShop = true;
            int expectedPrice = Kingdoms.ApplySalePrice(KingdomId.Ondar, 1000); // 900
            int expectedTax = Kingdoms.ApplySaleTax(KingdomId.Ondar, expectedPrice);
            int expectedNet = expectedPrice - expectedTax;
            Assert.AreEqual(expectedPrice, g.GuildWeaponPlayerPrice(g.SaleList[0]));

            // Full backpack blocks purchase.
            for (int i = 0; i < BossGear.BackpackSize; i++)
                g.PlayerGear.Backpack[i] = GearItem.OfResource("piedra", 1);
            Assert.IsFalse(g.BuyGuildWeapon(sword));
            g.PlayerGear.Backpack[0] = null;

            // Insufficient copper blocks purchase.
            me.Copper = expectedPrice - 1;
            Assert.IsFalse(g.BuyGuildWeapon(sword));

            // Valid purchase moves weapon to backpack, charges player, credits till minus tax.
            me.Copper = 5000;
            Assert.IsTrue(g.BuyGuildWeapon(sword));
            Assert.AreEqual(0, g.SaleList.Count);
            Assert.AreSame(sword, g.PlayerGear.Backpack[0].Weapon);
            Assert.AreEqual(5000 - expectedPrice, me.Copper);
            Assert.AreEqual(200 + expectedNet, g.Copper);
            Assert.AreEqual((1, expectedNet, expectedTax), (g.WeaponsSoldToday, g.WeaponSalesToday, g.SaleTaxToday));
        }

        [Test]
        public void PlayerAppraisesOwnWeaponsInBothModesFromHandsAndBackpack()
        {
            // Boss mode: paid with his own money into the till, works even while GuildShopOpen is false.
            var boss = NewGuildWithRealData();
            boss.BossCopper = 50000;
            var mainRare = WeaponGenerator.Generate(WeaponFamily.Sword, 21, null, Rarity.Rare);
            var bagEpic = WeaponGenerator.Generate(WeaponFamily.Axe, 22, null, Rarity.Epic);
            var foreign = WeaponGenerator.Generate(WeaponFamily.Bow, 23, null, Rarity.Rare);
            Assert.IsTrue(boss.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(mainRare)));
            Assert.IsTrue(boss.PlayerGear.Equip(0));
            Assert.AreSame(mainRare, boss.PlayerGear.MainHand.Weapon);
            Assert.IsTrue(boss.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(bagEpic)));

            Assert.IsFalse(boss.GuildShopOpen);
            Assert.IsFalse(boss.AppraisePlayerWeapon(foreign, new Random(1)), "must own the weapon");

            int costMain = boss.AppraisalCostOf(mainRare);
            Assert.IsTrue(boss.AppraisePlayerWeapon(mainRare, new Random(2)));
            Assert.IsNotNull(mainRare.AppraisedValue);
            Assert.AreEqual((50000 - costMain, costMain), (boss.BossCopper, boss.Copper));
            Assert.IsFalse(boss.AppraisePlayerWeapon(mainRare, new Random(3)), "already appraised");

            int copperBeforeBag = boss.BossCopper;
            int costBag = boss.AppraisalCostOf(bagEpic);
            Assert.IsTrue(boss.AppraisePlayerWeapon(bagEpic, new Random(4)));
            Assert.IsNotNull(bagEpic.AppraisedValue);
            Assert.AreEqual((copperBeforeBag - costBag, costMain + costBag), (boss.BossCopper, boss.Copper));

            // Adventurer mode: paid from own Copper into till, requires GuildShopOpen.
            var adv = AdventurerGuild(guildCopper: 100, playerCopper: 50000, open: false);
            var me = adv.PlayerAdventurer;
            var offRare = WeaponGenerator.Generate(WeaponFamily.Shield, 24, null, Rarity.Rare);
            var advBag = WeaponGenerator.Generate(WeaponFamily.Dagger, 25, null, Rarity.Rare);
            Assert.IsTrue(adv.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(offRare)));
            Assert.IsTrue(adv.PlayerGear.Equip(0));
            Assert.AreSame(offRare, adv.PlayerGear.OffHand.Weapon);
            Assert.IsTrue(adv.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(advBag)));

            Assert.IsFalse(adv.AppraisePlayerWeapon(offRare, new Random(5)), "closed shop blocks adventurer appraisal");
            Assert.IsNull(offRare.AppraisedValue);

            adv.BossAtShop = true;
            int costOff = adv.AppraisalCostOf(offRare);
            me.Copper = costOff - 1;
            Assert.IsFalse(adv.AppraisePlayerWeapon(offRare, new Random(5)), "not enough adventurer copper");

            me.Copper = 50000;
            Assert.IsTrue(adv.AppraisePlayerWeapon(offRare, new Random(6)));
            Assert.IsNotNull(offRare.AppraisedValue);
            Assert.AreEqual(50000 - costOff, me.Copper);
            Assert.AreEqual(100 + costOff, adv.Copper, "till receives adventurer appraisal payment");

            int costAdvBag = adv.AppraisalCostOf(advBag);
            int meBefore = me.Copper, tillBefore = adv.Copper;
            Assert.IsTrue(adv.AppraisePlayerWeapon(advBag, new Random(7)));
            Assert.IsNotNull(advBag.AppraisedValue);
            Assert.AreEqual(meBefore - costAdvBag, me.Copper);
            Assert.AreEqual(tillBefore + costAdvBag, adv.Copper);
        }

        [Test]
        public void MigrationFromVersion58RefundsDisplayCasesMigratesStallsDropsPlacementsAndReturnsUnappraisedSaleList()
        {
            var rareUnappraised = WeaponGenerator.Generate(WeaponFamily.Sword, 31, 31, Rarity.Rare);
            var rareAppraised = WeaponGenerator.Generate(WeaponFamily.Sword, 32, 32, Rarity.Rare);
            rareAppraised.AppraisedValue = 2500;
            var uncommonUnappraised = WeaponGenerator.Generate(WeaponFamily.Bow, 33, 33, Rarity.Uncommon);

            // Helper to build a v58 SaveData JSON with 2 built display cases (level 2 and level 3), overlapping stalls,
            // placements (1 DisplayCase + 1 Table), and mixed SaleList entries.
            string BuildV58Json(KingdomId kingdom)
            {
                var d = new SaveData
                {
                    Version = 58,
                    Kingdom = kingdom,
                    Copper = 1000,
                    Built = new[] { 1, 0, 0, 0, 2, 1 },
                    Stock = new List<StockData> { new StockData { Id = "piel_lobo", Units = 3 } },
                    Cases = new List<CaseData>
                    {
                        new CaseData
                        {
                            Level = 2,
                            Stalls = new List<StallData>
                            {
                                new StallData { Resource = "piel_lobo", Target = 15, Units = 6, Price = 18 },
                                new StallData { Resource = "hueso_antiguo", Target = 10, Units = 4, Price = 25 },
                            },
                        },
                        new CaseData
                        {
                            Level = 3,
                            Stalls = new List<StallData>
                            {
                                new StallData { Resource = "piel_lobo", Target = 20, Units = 5, Price = 99 }, // second stall for same resource: units return, first price wins
                            },
                        },
                    },
                    Placements = new List<PlacementData>
                    {
                        new PlacementData { Type = Building.DisplayCase, X = 1f, Y = 0f, Z = 1f, Yaw = 0f, Seed = 10 },
                        new PlacementData { Type = Building.Table, X = 3f, Y = 0f, Z = 2f, Yaw = 90f, Seed = 11 },
                    },
                    SaleList = new List<SaleOfferData>
                    {
                        new SaleOfferData { Weapon = new WeaponData { Family = rareUnappraised.Family, BlueprintSeed = rareUnappraised.BlueprintSeed, ValueSeed = rareUnappraised.ValueSeed, Rarity = rareUnappraised.Rarity, AppraisedValue = null }, Price = 2000 },
                        new SaleOfferData { Weapon = new WeaponData { Family = rareAppraised.Family, BlueprintSeed = rareAppraised.BlueprintSeed, ValueSeed = rareAppraised.ValueSeed, Rarity = rareAppraised.Rarity, AppraisedValue = 2500 }, Price = 3000 },
                        new SaleOfferData { Weapon = new WeaponData { Family = uncommonUnappraised.Family, BlueprintSeed = uncommonUnappraised.BlueprintSeed, ValueSeed = uncommonUnappraised.ValueSeed, Rarity = uncommonUnappraised.Rarity, AppraisedValue = null }, Price = 400 },
                    },
                };
                return SaveFormat.Write(d);
            }

            // 1) Default kingdom: case 0 (L2) refunds 200 + 400 = 600; case 1 (L3) refunds 200 + 400 + 800 = 1400; total = 2000.
            var readDefault = SaveFormat.Read(BuildV58Json(KingdomId.None));
            Assert.AreEqual(SaveFormat.Version, readDefault.Version);
            Assert.AreEqual(1, readDefault.Placements.Count, "DisplayCase placement dropped, Table kept");
            Assert.AreEqual(Building.Table, readDefault.Placements[0].Type);
            var gDefault = SaveFormat.Restore(readDefault, RealData());
            Assert.AreEqual(1000 + 2000, gDefault.Copper);
            Assert.AreEqual(0, gDefault.BuiltCount(Building.DisplayCase));
            Assert.AreEqual(1, gDefault.BuiltCount(Building.Table));
            Assert.AreEqual(3 + 6 + 5, gDefault.OnShelf("piel_lobo"), "all stall units, now in one slot");
            Assert.AreEqual(4, gDefault.OnShelf("hueso_antiguo"));
            Assert.AreEqual(18, gDefault.ListingPrice("piel_lobo"), "first stall price wins per resource");
            Assert.AreEqual(25, gDefault.ListingPrice("hueso_antiguo"));
            Assert.AreEqual(1, gDefault.Storage.Count, "unappraised Rare moved back to Storage");
            Assert.AreEqual(Rarity.Rare, gDefault.Storage[0].Rarity);
            Assert.IsNull(gDefault.Storage[0].AppraisedValue);
            Assert.AreEqual(2, gDefault.SaleList.Count, "appraised Rare and unappraised Uncommon stay on SaleList");
            Assert.AreEqual(2500, gDefault.SaleList[0].Weapon.AppraisedValue);
            Assert.AreEqual(Rarity.Uncommon, gDefault.SaleList[1].Weapon.Rarity);

            // 2) Selvarda: refund uses kingdom-discounted build and upgrade costs.
            int baseDiscount = Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, Guild.Cost(Building.DisplayCase));
            int up1Discount = Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, Guild.Cost(Building.DisplayCase) * 2 * 1);
            int up2Discount = Kingdoms.ApplyBuildingCost(KingdomId.Selvarda, Guild.Cost(Building.DisplayCase) * 2 * 2);
            int expectedSelvardaRefund = (baseDiscount + up1Discount) + (baseDiscount + up1Discount + up2Discount);
            var gSelvarda = SaveFormat.Restore(SaveFormat.Read(BuildV58Json(KingdomId.Selvarda)), RealData());
            Assert.AreEqual(1000 + expectedSelvardaRefund, gSelvarda.Copper);
            Assert.Less(expectedSelvardaRefund, 2000);
            Assert.AreEqual(0, gSelvarda.BuiltCount(Building.DisplayCase));
        }

        // A catch the errand did not ask for goes home with whoever fished it, so both need to exist and be worth something.
        [Test]
        public void EveryFishCaughtIsARealResourceTheCrownBuys()
        {
            var data = RealData();
            foreach (var id in new[] { "pez_rio", "carpa_dorada" })
            {
                var fish = data.FindResource(id);
                Assert.IsNotNull(fish, id);
                Assert.Greater(fish.Price, 0, id);
                Assert.IsFalse(Guild.IsGoods(fish), id);
            }
            Assert.Greater(data.FindResource("carpa_dorada").Price, data.FindResource("pez_rio").Price);
        }
    }
}
