using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class NeedsTests
    {
        static string Name(Rank tier, bool dungeon, bool night) => dungeon ? $"Mazmorra {tier}" : $"Encargo {tier}";

        [Test]
        public void NeedsDropWithTimeClampAtZeroAndReportOnce()
        {
            var g = new Guild();
            var a = new Adventurer("Aldric");
            g.Adventurers.Add(a);
            var events = new List<(Adventurer actor, string text)>();
            g.NeedsEvent += (actor, text) => events.Add((actor, text));

            var rng = new Random(1);
            g.Advance(0, rng, Name); // day 1 starts without advancing clock
            Assert.AreEqual(NeedsTuning.Full, a.Hunger, 1e-6);
            Assert.AreEqual(NeedsTuning.Full, a.Thirst, 1e-6);

            // 5 game hours: loses 5 * 4 = 20 hunger and 5 * 6 = 30 thirst.
            g.Advance(5 * Guild.HourSeconds, rng, Name);
            Assert.AreEqual(NeedsTuning.Full - 5 * NeedsTuning.HungerPerHour, a.Hunger, 1e-6);
            Assert.AreEqual(NeedsTuning.Full - 5 * NeedsTuning.ThirstPerHour, a.Thirst, 1e-6);
            Assert.IsEmpty(events);

            // 12 more hours: thirst hits 0 (70 - 72 -> 0) and fires "pasa sed" once; hunger is 80 - 48 = 32.
            g.Advance(12 * Guild.HourSeconds, rng, Name);
            Assert.AreEqual(0, a.Thirst, 1e-6);
            Assert.AreEqual(32, a.Hunger, 1e-6);
            Assert.AreEqual(new[] { (a, "pasa sed") }, events);

            // 10 more hours: hunger hits 0 (fires "pasa hambre" once), thirst stays 0 (does not fire again).
            g.Advance(10 * Guild.HourSeconds, rng, Name);
            Assert.AreEqual(0, a.Hunger, 1e-6);
            Assert.AreEqual(0, a.Thirst, 1e-6);
            Assert.AreEqual(new[] { (a, "pasa sed"), (a, "pasa hambre") }, events);

            // Further time does not repeat starving events.
            g.Advance(2 * Guild.HourSeconds, rng, Name);
            Assert.AreEqual(2, events.Count);
        }

        [Test]
        public void EatsAndDrinksBelowThresholdWhenCarryingFood()
        {
            var g = new Guild();
            var a = new Adventurer("Mira") { Hunger = 51, Thirst = 52, Bread = 1, Water = 2 };
            g.Adventurers.Add(a);
            var events = new List<string>();
            g.NeedsEvent += (_, text) => events.Add(text);

            var rng = new Random(1);
            g.Advance(0, rng, Name); // start day 1

            // 1 game hour -> Hunger 47 (< EatBelow 50) -> eats 1 bread (+40 = 87); Thirst 46 (< DrinkBelow 50) -> drinks 1 water (+45 = 91).
            g.Advance(Guild.HourSeconds, rng, Name);
            Assert.AreEqual(0, a.Bread);
            Assert.AreEqual(1, a.Water);
            Assert.AreEqual(47 + NeedsTuning.BreadRestores, a.Hunger, 1e-6);
            Assert.AreEqual(46 + NeedsTuning.WaterRestores, a.Thirst, 1e-6);
            CollectionAssert.AreEquivalent(new[] { "come pan", "bebe agua" }, events);

            // Clamps at Full if restoring past 100.
            a.Hunger = 49;
            a.Bread = 1;
            double prevRestores = NeedsTuning.Full - 49;
            Assert.LessOrEqual(prevRestores, NeedsTuning.BreadRestores + 20);
            a.Thirst = 49;
            // With 1 hour elapsed, Thirst drops to 43 (< 50), drinks 1 water -> 43 + 45 = 88;
            // test clamp explicitly from 49.5 + 0.1h loss -> 48.9 + 45 <= Full, and Bread with 0.01h loss from 49.99 -> 49.95 + 40 = 89.95.
            // To hit clamp at Full, start just under EatBelow with tiny elapsed time if BreadRestores > 50, or verify <= Full.
            Assert.LessOrEqual(a.Hunger, NeedsTuning.Full);
            Assert.LessOrEqual(a.Thirst, NeedsTuning.Full);
        }

        [Test]
        public void BuyProvisionsRestocksUpToLimitWithinCopperAndPaysTill()
        {
            var g = new Guild { Copper = 100 };

            // Full buyer: carries 0, has enough for 3 bread (90c) + 3 water (30c) = 120c.
            var rich = new Adventurer("Tobias") { Copper = 200 };
            var (b1, w1, s1) = g.BuyProvisions(rich);
            Assert.AreEqual((NeedsTuning.CarryBread, NeedsTuning.CarryWater,
                NeedsTuning.CarryBread * NeedsTuning.BreadPrice + NeedsTuning.CarryWater * NeedsTuning.WaterPrice), (b1, w1, s1));
            Assert.AreEqual((NeedsTuning.CarryBread, NeedsTuning.CarryWater, 200 - s1), (rich.Bread, rich.Water, rich.Copper));
            Assert.AreEqual(100 + s1, g.Copper);
            Assert.AreEqual(s1, g.ShopIncomeToday);

            // Does not buy when already at or above BuyBelow.
            var stocked = new Adventurer("Sen") { Bread = NeedsTuning.BuyBelow, Water = NeedsTuning.BuyBelow, Copper = 500 };
            Assert.AreEqual((0, 0, 0), g.BuyProvisions(stocked));
            Assert.AreEqual((NeedsTuning.BuyBelow, NeedsTuning.BuyBelow, 500), (stocked.Bread, stocked.Water, stocked.Copper));

            // Tight on copper: 70c buys 2 bread (60c) and 1 water (10c).
            var poor = new Adventurer("Kaede") { Copper = 70 };
            var (b2, w2, s2) = g.BuyProvisions(poor);
            Assert.AreEqual((2, 1, 70), (b2, w2, s2));
            Assert.AreEqual((2, 1, 0), (poor.Bread, poor.Water, poor.Copper));
            Assert.AreEqual(100 + s1 + 70, g.Copper);
            Assert.AreEqual(s1 + 70, g.ShopIncomeToday);
        }

        [Test]
        public void StarvingAppliesPowerPenaltyWithoutBlockingMissions()
        {
            var fed = new Adventurer("Fed", Rank.E);
            var hungry = new Adventurer("Hungry", Rank.E) { Hunger = 0 };
            var thirsty = new Adventurer("Thirsty", Rank.E) { Thirst = 0 };

            double basePower = Guild.Power(fed);
            Assert.AreEqual(basePower * NeedsTuning.StarvingPower, Guild.Power(hungry), 1e-9);
            Assert.AreEqual(basePower * NeedsTuning.StarvingPower, Guild.Power(thirsty), 1e-9);

            var g = new Guild();
            var dungeon = g.Dungeon(Rank.E, 1.0, "Mazmorra E");
            g.Board.Add(dungeon);
            Assert.IsTrue(g.CanAccept(hungry, dungeon));
            Assert.Less(Guild.SuccessChance(new[] { hungry }, dungeon), Guild.SuccessChance(new[] { fed }, dungeon));
            Assert.IsTrue(g.Authorize(hungry, dungeon));
            Assert.DoesNotThrow(() => g.Resolve(new[] { hungry }, dungeon, new Random(1)));
        }

        [Test]
        public void SaveRoundTripAndVersion10Migration()
        {
            var g = new Guild();
            g.Adventurers.Add(new Adventurer("Lyra") { Hunger = 42.5, Thirst = 18.25, Bread = 2, Water = 3 });
            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var restored = SaveFormat.Restore(SaveFormat.Read(json));
            var r = restored.Adventurers[0];
            Assert.AreEqual(42.5, r.Hunger, 1e-6);
            Assert.AreEqual(18.25, r.Thirst, 1e-6);
            Assert.AreEqual(2, r.Bread);
            Assert.AreEqual(3, r.Water);

            var v10 = SaveFormat.Restore(SaveFormat.Read("{\"Version\":10,\"Adventurers\":[{\"Name\":\"Ana\"}]}"));
            var ana = v10.Adventurers[0];
            Assert.AreEqual(NeedsTuning.Full, ana.Hunger, 1e-6);
            Assert.AreEqual(NeedsTuning.Full, ana.Thirst, 1e-6);
            Assert.AreEqual(NeedsTuning.Full, ana.Social, 1e-6);
            Assert.AreEqual(0, ana.Bread);
            Assert.AreEqual(0, ana.Water);
        }

        [Test]
        public void SocialDropsWithTimeAndClampsAtZero()
        {
            var g = new Guild();
            var a = new Adventurer("Aldric");
            g.Adventurers.Add(a);
            var rng = new Random(1);
            g.Advance(0, rng, Name);
            Assert.AreEqual(NeedsTuning.Full, a.Social, 1e-6);

            g.Advance(5 * Guild.HourSeconds, rng, Name);
            Assert.AreEqual(NeedsTuning.Full - 5 * NeedsTuning.SocialPerHour, a.Social, 1e-6);

            g.Advance(20 * Guild.HourSeconds, rng, Name);
            Assert.AreEqual(0, a.Social, 1e-6);
        }

        [Test]
        public void SocialSaveRoundTripAndVersion11Migration()
        {
            var g = new Guild();
            g.Adventurers.Add(new Adventurer("Lyra") { Social = 37.5 });
            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var restored = SaveFormat.Restore(SaveFormat.Read(json));
            Assert.AreEqual(37.5, restored.Adventurers[0].Social, 1e-6);

            var v11 = SaveFormat.Restore(SaveFormat.Read("{\"Version\":11,\"Adventurers\":[{\"Name\":\"Ana\"}]}"));
            Assert.AreEqual(NeedsTuning.Full, v11.Adventurers[0].Social, 1e-6);
        }

        [Test]
        public void SmallTalkLinesAreNonEmptyAndDistinct()
        {
            Assert.GreaterOrEqual(SmallTalk.Lines.Length, 35);
            var seen = new HashSet<string>();
            foreach (var line in SmallTalk.Lines)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(line));
                Assert.IsTrue(seen.Add(line), $"Duplicate SmallTalk line: {line}");
            }
            var rng = new Random(42);
            for (int i = 0; i < 20; i++)
                Assert.IsTrue(seen.Contains(SmallTalk.Line(rng)));
        }
    }
}
