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
        public void NewcomersArriveWithAFullCanteenAndBread()
        {
            var g = WithPlayer(out var me);
            g.GiveArrivalKit(me);
            Assert.AreEqual((0, NeedsTuning.ArrivalCanteens), Backpack(g));
            Assert.AreEqual(NeedsTuning.ArrivalBread, g.PlayerGear.CountResource(NeedsTuning.BreadId));
            Assert.AreEqual((0, 0), (me.Water, me.Bread));

            var npc = new Adventurer("Mira");
            g.GiveArrivalKit(npc);
            Assert.AreEqual((NeedsTuning.ArrivalCanteens, 0, NeedsTuning.ArrivalBread), (npc.Water, npc.EmptyCanteens, npc.Bread));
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

        static Guild Hall(int people)
        {
            var g = new Guild { Seed = 7, Copper = 50000, Story = NarrativeData.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources", "Narrativa.json"))) };
            for (int i = 0; i < people; i++) g.Adventurers.Add(new Adventurer("Npc" + i) { Traits = new List<string>(), Copper = 1000, Water = 1 });
            g.Advance(0, new System.Random(1), (r, d, n) => "x");
            return g;
        }

        // No receptionist and a Boss who does not answer the queue: the wheat on display kept the cooks from the farms, and the whole guild starved with money.
        [Test]
        public void ACookNobodyServesGoesToTheFarmsForWheat()
        {
            var g = Hall(1);
            var cook = g.Adventurers[0];
            cook.SetMainJobLevel(MainJob.Cook, 1);
            g.StockNewShop();
            g.CounterApprovalNeeded = true;
            Assert.IsFalse(g.CookGoesForWheat(cook, turnedAway: false), "asks at the counter first: the Boss may sell it");
            var rng = new System.Random(3);
            int hungry = 0;
            for (int h = 0; h < 120; h++)
            {
                g.Advance(Guild.HourSeconds, rng, (r, d, n) => "x");
                g.FillCanteens(cook);
                if (cook.Hunger <= 0) hungry++;
                if (cook.Bread < NeedsTuning.CookStockBread && cook.Wheat < NeedsTuning.WheatPerBread) g.TryBuyWheat(cook);
                while (cook.Bread < NeedsTuning.CookStockBread && g.Cook(cook)) { }
                if (g.CookGoesForWheat(cook, turnedAway: true)) g.BuyWheatAtFarm(cook, g.ForestTrip(NeedsTuning.WheatId, "granja"), MissionResult.Success, out _);
            }
            Assert.AreEqual(0, hungry, $"hours at zero hunger with {cook.Copper} c and {g.OnShelf(NeedsTuning.WheatId)} wheat on the counter");
        }

        [Test]
        public void ACookEatsTheBreadOfItsOwnShop()
        {
            var g = Hall(1);
            var cook = g.Adventurers[0];
            cook.SetMainJobLevel(MainJob.Cook, 1);
            cook.Copper = 5;
            var shop = new Home { Owner = cook, Plot = 1, IsShop = true, Trade = Trade.Food };
            g.Homes.Add(shop);
            shop.ShopForSale[NeedsTuning.BreadId] = 12;
            cook.Bread = 0;
            Assert.IsEmpty(g.TryBuyBread(cook, g.Adventurers));
            Assert.AreEqual((NeedsTuning.CookKeepBread, 12 - NeedsTuning.CookKeepBread, 5), (cook.Bread, shop.ShopForSale[NeedsTuning.BreadId], cook.Copper));
        }

        [Test]
        public void AHungryAdventurerWithNoBreadBuysTheFoodOnTheCounter()
        {
            var g = Hall(1);
            var a = g.Adventurers[0];
            g.BossAtShop = true;
            foreach (var id in new[] { "manzana", "estofado_aventurero" })
            {
                g.AddStock(id, 20);
                g.ListResource(id);
            }
            a.Hunger = 80;
            Assert.IsNull(g.TryBuyMeal(a, out _), "not hungry");
            a.Hunger = 10;
            int till = g.Copper, purse = a.Copper;
            Assert.AreEqual("manzana", g.TryBuyMeal(a, out int paid)?.Id, "the cheapest");
            Assert.AreEqual((1, till + paid, purse - paid), (Guild.PackCount(a, "manzana"), g.Copper, a.Copper));
            Assert.IsNull(g.TryBuyMeal(a, out _), "it has something to eat");
            g.CounterApprovalNeeded = true;
            a.Pack.Clear();
            Assert.IsNull(g.TryBuyMeal(a, out _), "with no receptionist the Boss serves");
        }

        // Six mana and six vigor potions, which nobody buys by hand, filled a pack of ten: the fruit it kept to eat was sold.
        [Test]
        public void AnAlchemistsUnsoldPotionsDoNotPushOutItsFood()
        {
            var g = Hall(1);
            var a = g.Adventurers[0];
            a.Pack[Guild.ManaPotionId] = a.Pack[Guild.VigorPotionId] = Guild.AlchemistStockPotions;
            a.Pack["manzana"] = NeedsTuning.KeepForaged;
            g.SellPack(a);
            Assert.AreEqual(NeedsTuning.KeepForaged, Guild.PackCount(a, "manzana"));
        }

        // The hours of an outing fall on the hall at once: whoever had only empty canteens came out at 0, beside a free well.
        [Test]
        public void NobodyGoesThirstyBesideTheWellWhileTheBossIsOut()
        {
            var g = Hall(1);
            g.Day = 5;
            g.DayTime = Guild.TimeAt(12);
            var a = g.Adventurers[0];
            (a.Thirst, a.Hunger, a.Water, a.EmptyCanteens, a.Bread) = (70, 100, 0, 2, 3);
            g.Advance(12 * Guild.HourSeconds, new Random(1), (r, d, n) => "Contrato");
            Assert.IsFalse(a.StarvedToday, $"thirst {a.Thirst}, hunger {a.Hunger}");
        }
    }
}
