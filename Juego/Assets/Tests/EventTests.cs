using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class EventTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        [Test]
        public void ActiveOrderRaisesOnlyThatResourcesPriceByMultiplier()
        {
            var data = RealData();
            var g = new Guild { Story = data, Day = 3, Seed = 42 };
            var pelt = data.FindResource("piel_lobo");
            var gel = data.FindResource("gel_slime");
            int basePelt = g.PriceToday(pelt);
            int baseGel = g.PriceToday(gel);

            g.Events.Add(new PriceEvent
            {
                Kind = Guild.CrownOrderKind,
                ResourceId = pelt.Id,
                Multiplier = Guild.CrownOrderMultiplier,
                EndDay = g.Day + 5,
                Wanted = 30,
            });

            Assert.AreEqual(basePelt * Guild.CrownOrderMultiplier, g.PriceToday(pelt), 1.0);
            Assert.Greater(g.PriceToday(pelt), basePelt);
            Assert.AreEqual(baseGel, g.PriceToday(gel));
        }

        [TestCase(20, 0)]
        [TestCase(20, 15)]
        [TestCase(200, 0)]
        public void TheCrownPaysItsOrdersPriceOnlyForWhatItStillLacks(int wanted, int delivered)
        {
            var data = RealData();
            var g = new Guild { Story = data, Day = 3, Seed = 42 };
            var pelt = data.FindResource("piel_lobo");
            int plain = g.PriceToday(pelt);
            g.Events.Add(new PriceEvent
            {
                Kind = Guild.CrownOrderKind,
                ResourceId = pelt.Id,
                Multiplier = Guild.CrownOrderMultiplier,
                EndDay = g.Day + 5,
                Wanted = wanted,
                Delivered = delivered,
            });
            int better = g.PriceToday(pelt), ordered = Math.Min(200, wanted - delivered);
            g.Stock[pelt.Id] = 200;
            int expected = Kingdoms.ApplySalePrice(g.Kingdom, ordered * better + (200 - ordered) * plain);
            Assert.AreEqual(expected, g.SaleValue);
            Assert.AreEqual(expected, g.SellResources());
        }

        [Test]
        public void SellingStockCountsDeliveryAndFillingEndsOrderWithReputation()
        {
            var data = RealData();
            var g = new Guild { Story = data, Day = 2, Seed = 7 };
            var pelt = data.FindResource("piel_lobo");
            int basePelt = g.PriceToday(pelt);
            var order = new PriceEvent
            {
                Kind = Guild.CrownOrderKind,
                ResourceId = pelt.Id,
                Multiplier = Guild.CrownOrderMultiplier,
                EndDay = g.Day + Guild.CrownOrderDays,
                Wanted = 25,
            };
            g.Events.Add(order);

            g.Stock[pelt.Id] = 10;
            g.SellResources();
            Assert.AreEqual(10, order.Delivered);
            Assert.IsNotNull(g.ActiveCrownOrder);
            Assert.AreEqual(0, g.Reputation);

            g.Stock[pelt.Id] = 15;
            g.SellResources();
            Assert.IsNull(g.ActiveCrownOrder);
            Assert.IsEmpty(g.Events);
            Assert.AreEqual(Guild.CrownOrderReputation, g.Reputation);
            Assert.AreEqual(basePelt, g.PriceToday(pelt));

            Assert.AreEqual(pelt.Id, g.TakeOrderFilled(), "told at the sale");
            var dawn = g.Advance(Guild.DaySeconds, new Random(99), (r, d, n) => "Contrato");
            Assert.IsNull(dawn.OrderFilled, "and only once");
        }

        [Test]
        public void OrderPastEndDayEndsWithNoReputation()
        {
            var data = RealData();
            var g = new Guild { Story = data, Day = 2 };
            g.Events.Add(new PriceEvent
            {
                Kind = Guild.CrownOrderKind,
                ResourceId = "piel_lobo",
                Multiplier = Guild.CrownOrderMultiplier,
                EndDay = 4,
                Wanted = 30,
            });

            var day3 = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.IsNull(day3.OrderExpired);
            Assert.IsNotNull(g.ActiveCrownOrder);

            var day4 = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.IsNull(day4.OrderExpired);
            Assert.IsNotNull(g.ActiveCrownOrder, "still active on EndDay itself");

            var day5 = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual("piel_lobo", day5.OrderExpired);
            Assert.AreEqual(0, g.Reputation);
        }

        [Test]
        public void SeededRngStartsOrderWithinFiftyDawnsAndNeverTwoAtOnce()
        {
            var data = RealData();
            var g = new Guild { Story = data };
            var rng = new Random(123);
            var droppedIds = new HashSet<string>(
                data.Places.Select(p => p.Drop).Concat(data.Enemies.Select(e => e.Drop)).Where(id => !string.IsNullOrEmpty(id)));

            bool started = false;
            for (int i = 0; i < 50; i++)
            {
                var dawn = g.Advance(Guild.DaySeconds, rng, (r, d, n) => "Contrato");
                int activeOrders = g.Events.Count(e => e.Kind == Guild.CrownOrderKind);
                Assert.LessOrEqual(activeOrders, 1, "never two Crown orders active at once");
                if (dawn.OrderStarted != null)
                {
                    started = true;
                    var res = data.FindResource(dawn.OrderStarted);
                    Assert.IsNotNull(res);
                    Assert.IsFalse(res.Crafted);
                    Assert.IsFalse(res.Trivial);
                    Assert.IsTrue(droppedIds.Contains(res.Id));
                    var order = g.ActiveCrownOrder;
                    Assert.IsNotNull(order);
                    Assert.That(order.Wanted, Is.InRange(Guild.CrownOrderUnitsMin, Guild.CrownOrderUnitsMax));
                    Assert.AreEqual(Guild.CrownOrderMultiplier, order.Multiplier);
                    Assert.AreEqual(dawn.Day + Guild.CrownOrderDays, order.EndDay);
                }
            }

            Assert.IsTrue(started, "expected at least one Crown order within 50 dawns");
        }

        [Test]
        public void ShopRentIsPaidAtDawnAndBrokeOwnerPaysWhatTheyHave()
        {
            var data = RealData();
            var g = new Guild { Story = data, Day = 1, Copper = 100 };
            var pelt = data.FindResource("piel_lobo");

            var richOwner = new Adventurer("Rico") { Copper = 5000 };
            var brokeOwner = new Adventurer("Pobre") { Copper = 7 };
            g.Adventurers.AddRange(new[] { richOwner, brokeOwner });

            var richShop = new Home { Owner = richOwner, Plot = 0, IsShop = true };
            richShop.ShopForSale[pelt.Id] = 4;
            var brokeShop = new Home { Owner = brokeOwner, Plot = 1, IsShop = true };
            g.Homes.AddRange(new[] { richShop, brokeShop });

            int saleValue = 4 * Guild.ShopSellPrice(pelt);
            int expectedRichRent = Guild.ShopRent + (int)Math.Round(saleValue * Guild.ShopRentShare);
            int expectedTotalRent = expectedRichRent + 7;

            var dawn = g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");

            Assert.AreEqual(5000 - expectedRichRent, richOwner.Copper);
            Assert.AreEqual(0, brokeOwner.Copper);
            Assert.AreEqual(expectedTotalRent, dawn.Rent);
            Assert.AreEqual(expectedTotalRent, g.TownIncomeToday);
            Assert.AreEqual(100 + expectedTotalRent, g.Copper);
        }

        [Test]
        public void EventsSurviveSaveRoundTripAndOlderSavesLoadNone()
        {
            var g = new Guild { Day = 5 };
            g.Events.Add(new PriceEvent
            {
                Kind = Guild.CrownOrderKind,
                ResourceId = "piel_lobo",
                Multiplier = Guild.CrownOrderMultiplier,
                EndDay = 15,
                Wanted = 40,
                Delivered = 12,
            });

            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var restored = SaveFormat.Restore(SaveFormat.Read(json));

            Assert.AreEqual(1, restored.Events.Count);
            var ev = restored.Events[0];
            Assert.AreEqual((Guild.CrownOrderKind, "piel_lobo", Guild.CrownOrderMultiplier, 15, 40, 12),
                (ev.Kind, ev.ResourceId, ev.Multiplier, ev.EndDay, ev.Wanted, ev.Delivered));

            const string v25 = "{\"Version\":25,\"Day\":5}";
            var oldData = SaveFormat.Read(v25);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var oldGuild = SaveFormat.Restore(oldData);
            Assert.IsEmpty(oldGuild.Events);
        }

        // It asked for 41 ingots of cursed steel in 10 days: only rank A and S foes leave them, and the contracts stop at E.
        [TestCase(Rank.F)]
        [TestCase(Rank.E)]
        public void TheCrownOrdersOnlyWhatTheGuildsContractsCanBringHome(Rank rank)
        {
            var story = NarrativeData.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources", "Narrativa.json")));
            bool Open(string ranks) => string.IsNullOrEmpty(ranks) || ranks.Contains("F") || rank == Rank.E && ranks.Contains("E");
            var reachable = new HashSet<string>(story.Enemies.Where(e => Open(e.Ranks)).Select(e => e.Drop).Concat(story.Places.Where(p => Open(p.Ranks)).Select(p => p.Drop)).Where(d => !string.IsNullOrEmpty(d)));
            int orders = 0;
            for (int s = 1; s <= 10; s++)
            {
                var g = new Guild { Rank = rank, Story = story, Kingdom = KingdomId.Corvenna, Seed = s * 31, Copper = 5000 };
                var rng = new Random(s * 977);
                for (int d = 0; d < 60; d++)
                {
                    var dawn = g.Advance(Guild.DaySeconds, rng, (r, dungeon, night) => "Contrato");
                    if (dawn?.OrderStarted == null) continue;
                    orders++;
                    Assert.IsTrue(reachable.Contains(dawn.OrderStarted), dawn.OrderStarted);
                }
            }
            Assert.Greater(orders, 5);
        }
    }
}
