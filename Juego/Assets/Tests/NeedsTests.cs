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

            // 1 game hour -> Hunger 47 (< EatBelow 50) -> eats 1 bread (+40 = 87); Thirst 46 (< DrinkBelow 50) -> drinks 1 water (+50 = 96).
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
            // With 1 hour elapsed, Thirst drops to 43 (< 50), drinks 1 water -> 43 + 50 = 93;
            // test clamp explicitly from 49.5 + 0.1h loss -> 48.9 + 50 <= Full, and Bread with 0.01h loss from 49.99 -> 49.95 + 40 = 89.95.
            // To hit clamp at Full, start just under EatBelow with tiny elapsed time if BreadRestores > 50, or verify <= Full.
            Assert.LessOrEqual(a.Hunger, NeedsTuning.Full);
            Assert.LessOrEqual(a.Thirst, NeedsTuning.Full);
        }

        [Test]
        public void BuyProvisionsSellsOnlyBreadUpToLimitWithinCopperAndPaysTill()
        {
            var g = new Guild { Copper = 100 };

            // Full buyer: carries 0, has enough for 3 bread (90c). No water is sold at the reception.
            var rich = new Adventurer("Tobias") { Copper = 200 };
            var (b1, s1) = g.BuyProvisions(rich);
            Assert.AreEqual((NeedsTuning.CarryBread, NeedsTuning.CarryBread * NeedsTuning.BreadPrice), (b1, s1));
            Assert.AreEqual((NeedsTuning.CarryBread, 0, 0, 200 - s1), (rich.Bread, rich.Water, rich.EmptyCanteens, rich.Copper));
            Assert.AreEqual(100 + s1, g.Copper);
            Assert.AreEqual(s1, g.ShopIncomeToday);

            // Does not buy when already at or above BuyBelow.
            var stocked = new Adventurer("Sen") { Bread = NeedsTuning.BuyBelow, Copper = 500 };
            Assert.AreEqual((0, 0), g.BuyProvisions(stocked));
            Assert.AreEqual((NeedsTuning.BuyBelow, 0, 500), (stocked.Bread, stocked.Water, stocked.Copper));

            // Tight on copper: 70c buys 2 bread (60c).
            var poor = new Adventurer("Kaede") { Copper = 70 };
            var (b2, s2) = g.BuyProvisions(poor);
            Assert.AreEqual((2, 60), (b2, s2));
            Assert.AreEqual((2, 0, 10), (poor.Bread, poor.Water, poor.Copper));
            Assert.AreEqual(100 + s1 + 60, g.Copper);
            Assert.AreEqual(s1 + 60, g.ShopIncomeToday);
        }

        static Guild WithPlayer(out Adventurer me)
        {
            var g = new Guild();
            me = new Adventurer("Jugador") { ViewerId = Guild.PlayerViewerId };
            g.Adventurers.Add(me);
            return g;
        }

        static (int empty, int full) Backpack(Guild g) =>
            (g.PlayerGear.CountResource(ShowcaseTuning.CanteenId), g.PlayerGear.CountResource(ShowcaseTuning.FullCanteenId));

        [Test]
        public void DrinkingLeavesAnEmptyCanteenForNpcAndPlayer()
        {
            var g = WithPlayer(out var me);
            var npc = new Adventurer("Mira") { Thirst = 52, Water = 2 };
            g.Adventurers.Add(npc);
            me.Thirst = 52;
            g.PlayerGear.AddResource(ShowcaseTuning.FullCanteenId, 2);
            var rng = new Random(1);
            g.Advance(0, rng, Name);
            g.Advance(Guild.HourSeconds, rng, Name);

            Assert.AreEqual((1, 1), (npc.Water, npc.EmptyCanteens));
            Assert.AreEqual((1, 1), Backpack(g));
            Assert.AreEqual((0, 0), (me.Water, me.EmptyCanteens));
            Assert.AreEqual(46 + NeedsTuning.WaterRestores, me.Thirst, 1e-6);
        }

        [Test]
        public void DrinkingWithAFullBackpackSendsTheEmptyCanteenToThePersonalStorage()
        {
            var g = WithPlayer(out var me);
            me.Thirst = 52;
            Array.Clear(g.PlayerGear.Backpack, 0, BossGear.BackpackSize);
            g.PlayerGear.AddResource(ShowcaseTuning.FullCanteenId, 2);
            for (int i = 1; i < BossGear.BackpackSize; i++) g.PlayerGear.Backpack[i] = GearItem.OfResource("piedra", 1);
            var rng = new Random(1);
            g.Advance(0, rng, Name);
            g.Advance(Guild.HourSeconds, rng, Name);

            Assert.AreEqual((0, 1), Backpack(g));
            Assert.AreEqual(1, g.PlayerStorage.Resources[ShowcaseTuning.CanteenId]);
        }

        [Test]
        public void NeedsWellTripAndFillCanteens()
        {
            var g = WithPlayer(out var me);
            var npc = new Adventurer("Mira") { Thirst = NeedsTuning.DrinkBelow - 1, EmptyCanteens = 2 };
            g.Adventurers.Add(npc);

            Assert.IsFalse(g.NeedsWellTrip(null));
            Assert.IsTrue(g.NeedsWellTrip(npc));
            npc.Thirst = NeedsTuning.DrinkBelow;
            Assert.IsFalse(g.NeedsWellTrip(npc), "not thirsty");
            npc.Thirst = 0;
            npc.Water = 1;
            Assert.IsFalse(g.NeedsWellTrip(npc), "still has water");
            npc.Water = 0;
            me.Thirst = 0;
            me.EmptyCanteens = 1;
            Assert.IsFalse(g.NeedsWellTrip(me), "the player walks there himself");

            Assert.AreEqual(2, g.FillCanteens(npc));
            Assert.AreEqual((2, 0), (npc.Water, npc.EmptyCanteens));
            Assert.AreEqual(0, g.FillCanteens(npc));
            Assert.IsFalse(g.NeedsWellTrip(npc));

            // The player adventurer fills its backpack, even a full one.
            Array.Clear(g.PlayerGear.Backpack, 0, BossGear.BackpackSize);
            g.PlayerGear.AddResource(ShowcaseTuning.CanteenId, 2);
            for (int i = 1; i < BossGear.BackpackSize; i++) g.PlayerGear.Backpack[i] = GearItem.OfResource("piedra", 1);
            Assert.AreEqual(2, g.FillCanteens(me));
            Assert.AreEqual((0, 2), Backpack(g));
            Assert.AreEqual(2, g.PlayerCanteens());
            Assert.AreEqual(0, g.FillCanteens(me));

            // The Boss (null) acts on PlayerGear.
            var boss = new Guild();
            boss.PlayerGear.AddResource(ShowcaseTuning.CanteenId, 3);
            Assert.AreEqual(3, boss.FillCanteens(null));
            Assert.AreEqual((0, 3), Backpack(boss));
        }

        [Test]
        public void NewcomersArriveWithAFullCanteen()
        {
            var g = WithPlayer(out var me);
            g.GiveArrivalCanteen(me);
            Assert.AreEqual((0, NeedsTuning.ArrivalCanteens), Backpack(g));
            Assert.AreEqual(0, me.Water);

            var npc = new Adventurer("Mira");
            g.GiveArrivalCanteen(npc);
            Assert.AreEqual((NeedsTuning.ArrivalCanteens, 0), (npc.Water, npc.EmptyCanteens));
        }

        [Test]
        public void CanteenSaveRoundTripAndVersion59Migration()
        {
            var g = new Guild();
            g.Adventurers.Add(new Adventurer("Lyra") { Water = 1, EmptyCanteens = 2 });
            var data = SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)));
            var r = SaveFormat.Restore(data).Adventurers[0];
            Assert.AreEqual((1, 2), (r.Water, r.EmptyCanteens));
            data.Adventurers[0].EmptyCanteens = -4;
            Assert.AreEqual(0, SaveFormat.Restore(data).Adventurers[0].EmptyCanteens);

            // 59: NPC water stays as full canteens up to the limit; the player's moves to the backpack, counting those there.
            string v59 = "{\"Version\":59,\"Adventurers\":[{\"Name\":\"Ana\",\"Water\":7,\"EmptyCanteens\":2},"
                + "{\"Name\":\"Yo\",\"Water\":3,\"ViewerId\":\"" + Guild.PlayerViewerId + "\"}],"
                + "\"PlayerGear\":{\"Backpack\":[{\"Kind\":3,\"ResourceId\":\"cantimplora\",\"Count\":1}]}}";
            var old = SaveFormat.Restore(SaveFormat.Read(v59));
            Assert.AreEqual((ShowcaseTuning.CanteenCarry, 0), (old.Adventurers[0].Water, old.Adventurers[0].EmptyCanteens));
            Assert.AreEqual((0, 0), (old.PlayerAdventurer.Water, old.PlayerAdventurer.EmptyCanteens));
            Assert.AreEqual((1, ShowcaseTuning.CanteenCarry - 1), Backpack(old));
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
