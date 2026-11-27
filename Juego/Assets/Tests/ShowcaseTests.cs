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
            Assert.AreEqual(Guild.CounterSaleSlots, g.SaleListCapacity);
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
            Assert.AreEqual(57, SaveFormat.Version);
            Assert.AreEqual(SaveFormat.Version, dNone.Version);
            var gNone = SaveFormat.Restore(dNone);
            Assert.AreEqual(250, gNone.Copper);
            Assert.AreEqual(1, gNone.BuiltCount(Building.ShopCounter));

            // 2) Old save with 2 counters in default kingdom: refunds 2 * ShopCounterCost and keeps saved placement.
            const string v56Two = "{\"Version\":56,\"Copper\":100,\"Built\":[1,0,0,0,0,2],"
                + "\"Placements\":[{\"Type\":5,\"X\":2.5,\"Y\":0,\"Z\":4.0,\"Yaw\":90,\"Seed\":123}]}";
            var dTwo = SaveFormat.Read(v56Two);
            Assert.AreEqual(1, dTwo.Placements.Count);
            Assert.AreEqual(2.5f, dTwo.Placements[0].X);
            Assert.AreEqual(4.0f, dTwo.Placements[0].Z);
            Assert.AreEqual(90f, dTwo.Placements[0].Yaw);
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
        public void ShowcaseTabsAndPricesFollowTuningAndKingdomSalePriceFloor()
        {
            var g = NewGuildWithRealData(copper: 5000);
            var wheat = g.Story.FindResource("trigo");
            var book = g.Story.FindResource(ShowcaseTuning.CookBookId);
            var canteen = g.Story.FindResource(ShowcaseTuning.CanteenId);
            var potion = g.Story.FindResource("pocion_menor");

            Assert.IsNotNull(wheat);
            Assert.AreEqual(("fardo de trigo", "fardos de trigo", 4, Rarity.Common, true, false),
                (wheat.Unit, wheat.Units, wheat.Price, wheat.Rarity, wheat.Trivial, wheat.Crafted));
            Assert.IsNotNull(book);
            Assert.AreEqual((ShowcaseTuning.GoodsBook, true, 100), (book.Goods, book.Crafted, book.Price));
            Assert.IsNotNull(canteen);
            Assert.AreEqual((ShowcaseTuning.GoodsUtensil, true, 20), (canteen.Goods, canteen.Crafted, canteen.Price));

            var resItems = g.ShowcaseItems(ShowcaseTab.Resources);
            var bookItems = g.ShowcaseItems(ShowcaseTab.Books);
            var utensilItems = g.ShowcaseItems(ShowcaseTab.Utensils);

            Assert.IsTrue(resItems.Exists(r => r.Id == "trigo"));
            Assert.IsFalse(resItems.Exists(r => r.Crafted || Guild.IsGoods(r)));
            CollectionAssert.AreEqual(new[] { ShowcaseTuning.CookBookId }, bookItems.Select(r => r.Id).ToArray());
            CollectionAssert.AreEqual(new[] { ShowcaseTuning.CanteenId }, utensilItems.Select(r => r.Id).ToArray());
            Assert.IsFalse(g.IsSoldInShowcase(potion));

            int expectedWheatCrown = Math.Max(1, g.PriceToday(wheat) * (100 + ShowcaseTuning.ResourceCrownMarkup) / 100);
            Assert.AreEqual(expectedWheatCrown, g.ShowcaseCrownCost(wheat));
            Assert.AreEqual(expectedWheatCrown * ShowcaseTuning.ResourcePriceFactor, g.ShowcasePrice(wheat));

            Assert.AreEqual(ShowcaseTuning.BookCrownCost, g.ShowcaseCrownCost(book));
            Assert.AreEqual(ShowcaseTuning.BookPrice, g.ShowcasePrice(book));
            Assert.AreEqual(ShowcaseTuning.CanteenCrownCost, g.ShowcaseCrownCost(canteen));
            Assert.AreEqual(ShowcaseTuning.CanteenPrice, g.ShowcasePrice(canteen));

            // Ondar applies sale price modifier, never below Crown cost.
            var ondar = NewGuildWithRealData(copper: 5000, kingdom: KingdomId.Ondar);
            int expectedOndarBook = Math.Max(ShowcaseTuning.BookCrownCost, Kingdoms.ApplySalePrice(KingdomId.Ondar, ShowcaseTuning.BookPrice));
            Assert.AreEqual(expectedOndarBook, ondar.ShowcasePrice(book));
            Assert.GreaterOrEqual(ondar.ShowcasePrice(wheat), ondar.ShowcaseCrownCost(wheat));
        }

        [Test]
        public void BuyFromShowcaseMoneyFlowWorksInBossAndAdventurerModes()
        {
            // Boss mode: pays only Crown cost from till, never into red.
            var boss = NewGuildWithRealData(copper: 150);
            var book = boss.Story.FindResource(ShowcaseTuning.CookBookId);
            Assert.IsFalse(boss.BuyFromShowcase(book, 2), "must not go into the red");
            Assert.AreEqual(150, boss.Copper);
            Assert.AreEqual(0, boss.PlayerGear.CountResource(ShowcaseTuning.CookBookId));

            Assert.IsTrue(boss.BuyFromShowcase(book, 1));
            Assert.AreEqual(150 - ShowcaseTuning.BookCrownCost, boss.Copper);
            Assert.AreEqual(0, boss.ShopIncomeToday, "Boss buys at Crown cost with no shop margin");
            Assert.AreEqual(1, boss.PlayerGear.CountResource(ShowcaseTuning.CookBookId));

            // Adventurer mode: pays sale price, till receives margin and ShopIncomeToday adds margin.
            var advGuild = AdventurerGuild(guildCopper: 50, playerCopper: 300, open: true);
            var me = advGuild.PlayerAdventurer;
            int price = advGuild.ShowcasePrice(book);
            int margin = price - ShowcaseTuning.BookCrownCost;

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
            var g = NewGuildWithRealData(copper: 1000);
            var canteen = g.Story.FindResource(ShowcaseTuning.CanteenId);

            Assert.IsFalse(g.BuyFromShowcase(canteen, ShowcaseTuning.CanteenCarry + 1));
            Assert.AreEqual(1000, g.Copper);
            Assert.AreEqual(0, g.PlayerGear.CountResource(ShowcaseTuning.CanteenId));

            Assert.IsTrue(g.BuyFromShowcase(canteen, 2));
            Assert.IsFalse(g.BuyFromShowcase(canteen, 2), "2 + 2 exceeds CanteenCarry");
            Assert.AreEqual(2, g.PlayerGear.CountResource(ShowcaseTuning.CanteenId));

            Assert.IsTrue(g.BuyFromShowcase(canteen, 1));
            Assert.AreEqual(ShowcaseTuning.CanteenCarry, g.PlayerGear.CountResource(ShowcaseTuning.CanteenId));
            Assert.IsFalse(g.BuyFromShowcase(canteen, 1));
            Assert.AreEqual(1000 - ShowcaseTuning.CanteenCarry * ShowcaseTuning.CanteenCrownCost, g.Copper);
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
            var boss = NewGuildWithRealData(copper: 500);
            Assert.AreEqual(0, boss.PlayerMainJobLevel(MainJob.Cook));
            Assert.IsFalse(boss.ReadJobBook(ShowcaseTuning.CookBookId), "no book in backpack");
            Assert.IsFalse(boss.ReadJobBook(ShowcaseTuning.CanteenId), "canteen is not a job book");

            Assert.IsTrue(boss.BuyFromShowcase(ShowcaseTuning.CookBookId, 2));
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
            for (int i = 0; i < 400; i++)
            {
                string candidate = $"Aventurero_{i}";
                bool wants = Guild.WantsCookBook(new Adventurer(candidate));
                if (wants)
                {
                    willingCount++;
                    willingName ??= candidate;
                }
                else
                {
                    unwillingName ??= candidate;
                }
            }
            Assert.IsNotNull(willingName);
            Assert.IsNotNull(unwillingName);
            Assert.That(willingCount, Is.InRange(60, 140), "hash should pick roughly CookWishPercent of names");

            var g = NewGuildWithRealData(copper: 100);
            int bookPrice = g.ShowcaseBookSalePrice();
            int comfort = bookPrice * ShowcaseTuning.NpcBookComfort;

            // Closed shop blocks NPC purchase.
            var npc = new Adventurer(willingName) { Copper = comfort };
            Assert.IsFalse(g.TryBuyJobBook(npc));
            Assert.AreEqual(0, npc.MainJobLevel(MainJob.Cook));

            // Open shop via BossAtShop.
            g.BossAtShop = true;

            // Chat viewer rejected.
            var viewer = new Adventurer(willingName) { ViewerId = "viewer_1", Copper = comfort * 2 };
            Assert.IsFalse(g.TryBuyJobBook(viewer));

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
            int expectedMargin = bookPrice - ShowcaseTuning.BookCrownCost;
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
            var g = NewGuildWithRealData(copper: 500);
            Assert.IsTrue(g.BuyFromShowcase(ShowcaseTuning.CookBookId, 1));
            Assert.IsTrue(g.ReadJobBook(ShowcaseTuning.CookBookId));

            var cook = new Adventurer("Bram");
            cook.SetMainJobLevel(MainJob.Cook, 12);
            var builder = new Adventurer("Ceci");
            builder.SetMainJobLevel(MainJob.Builder, 7);
            g.Adventurers.AddRange(new[] { cook, builder });

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var read = SaveFormat.Read(json);
            Assert.AreEqual(57, SaveFormat.Version);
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
    }
}
