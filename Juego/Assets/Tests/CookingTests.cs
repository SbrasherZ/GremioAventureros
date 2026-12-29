using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class CookingTests
    {
        const int Cook = (int)MainJob.Cook;

        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        static Guild NewGuild(int copper = 0, KingdomId kingdom = KingdomId.None) =>
            new Guild { Copper = copper, Kingdom = kingdom, Story = RealData(), Seed = 42, Day = 1 };

        static Adventurer Add(Guild g, string name, int copper = 0, bool cook = false)
        {
            var a = new Adventurer(name) { Copper = copper, Traits = new System.Collections.Generic.List<string>() };
            if (cook) a.SetMainJobLevel(MainJob.Cook, 1);
            g.Adventurers.Add(a);
            return a;
        }

        static Adventurer AddPlayer(Guild g, int copper = 0)
        {
            var me = Add(g, "Jugador", copper);
            me.ViewerId = Guild.PlayerViewerId;
            return me;
        }

        static int Pan(Guild g) => g.PlayerGear.CountResource(NeedsTuning.BreadId);
        static int Wheat(Guild g) => g.PlayerGear.CountResource(NeedsTuning.WheatId);

        // Every cell but the first holds stone; the first holds this much wheat.
        static void FillBackpack(Guild g, int wheat)
        {
            Array.Clear(g.PlayerGear.Backpack, 0, BossGear.BackpackSize);
            g.PlayerGear.Backpack[0] = GearItem.OfResource(NeedsTuning.WheatId, wheat);
            for (int i = 1; i < BossGear.BackpackSize; i++) g.PlayerGear.Backpack[i] = GearItem.OfResource("piedra", 1);
        }

        [Test]
        public void MainJobExperienceFollowsTheSecondaryJobCurve()
        {
            var a = new Adventurer("Bram");
            Assert.AreEqual(0, a.GainMainJobExperience(MainJob.Cook, 500), "locked job");
            Assert.AreEqual((0, 0), (a.MainJobLevel(MainJob.Cook), a.MainJobExperience(MainJob.Cook)));

            a.SetMainJobLevel(MainJob.Cook, 1);
            Assert.AreEqual(0, a.MainJobExperience(MainJob.Cook));
            int first = GatheringRules.ExperienceToNextLevel(1);
            Assert.AreEqual(0, a.GainMainJobExperience(MainJob.Cook, first - 1));
            Assert.AreEqual(1, a.GainMainJobExperience(MainJob.Cook, 1));
            Assert.AreEqual((2, first), (a.MainJobLevel(MainJob.Cook), a.MainJobExperience(MainJob.Cook)));
            a.GainMainJobExperience(MainJob.Cook, int.MaxValue);
            Assert.AreEqual((GatherTuning.MaxLevel, GatheringRules.MaxExperience), (a.MainJobLevel(MainJob.Cook), a.MainJobExperience(MainJob.Cook)));

            a.SetMainJobLevel(MainJob.Cook, 12);
            Assert.AreEqual(GatheringRules.ExperienceForLevel(12), a.MainJobExperience(MainJob.Cook));
            a.SetMainJobLevel(MainJob.Cook, 0);
            Assert.AreEqual(0, a.MainJobExperience(MainJob.Cook));

            var boss = new Guild();
            Assert.AreEqual(0, boss.GainPlayerMainJobExperience(MainJob.Cook, 500), "locked job");
            boss.SetBossMainJobLevel(MainJob.Cook, 1);
            Assert.AreEqual(1, boss.GainPlayerMainJobExperience(MainJob.Cook, first));
            Assert.AreEqual((2, first), (boss.PlayerMainJobLevel(MainJob.Cook), boss.PlayerMainJobExperience(MainJob.Cook)));
        }

        [Test]
        public void CookTurnsWheatIntoOneLoafAndAwardsExperience()
        {
            var g = NewGuild();
            int need = NeedsTuning.WheatPerBread;
            var npc = Add(g, "Mira");
            npc.Wheat = need + 1;
            Assert.IsFalse(g.Cook(npc), "does not know how");
            npc.SetMainJobLevel(MainJob.Cook, 1);
            Assert.IsTrue(g.Cook(npc));
            Assert.AreEqual((1, 1, NeedsTuning.CookXp), (npc.Wheat, npc.Bread, npc.MainJobExperience(MainJob.Cook)));
            npc.Wheat = need - 1;
            Assert.IsFalse(g.Cook(npc), "not enough wheat");

            // The Boss (null) works from the backpack.
            g.PlayerGear.AddResource(NeedsTuning.WheatId, need + 1);
            Assert.IsTrue(g.Cook(null), "plain bread needs no book");
            Assert.AreEqual((1, 1, 0), (Wheat(g), Pan(g), g.PlayerMainJobExperience(MainJob.Cook)), "and teaches no trade");
            g.SetBossMainJobLevel(MainJob.Cook, 1);
            g.PlayerGear.AddResource(NeedsTuning.WheatId, need);
            Assert.IsTrue(g.Cook(null));
            Assert.AreEqual((1, 2, NeedsTuning.CookXp), (Wheat(g), Pan(g), g.PlayerMainJobExperience(MainJob.Cook)));

            // No room for the loaf: nothing is consumed. The last wheat of a stack frees its cell for it.
            FillBackpack(g, need + 1);
            Assert.IsFalse(g.CanCook(null));
            Assert.IsFalse(g.Cook(null));
            Assert.AreEqual(need + 1, Wheat(g));
            FillBackpack(g, need);
            Assert.IsTrue(g.Cook(null));
            Assert.AreEqual((0, 1), (Wheat(g), Pan(g)));
            Assert.IsFalse(g.Cook(null), "no wheat");

            // The player's own character too, not its NPC counters.
            var adv = NewGuild();
            var me = AddPlayer(adv);
            me.SetMainJobLevel(MainJob.Cook, 1);
            me.Wheat = need;
            Assert.IsFalse(adv.Cook(me), "wheat counts from the backpack");
            adv.PlayerGear.AddResource(NeedsTuning.WheatId, need);
            Assert.IsTrue(adv.Cook(me));
            Assert.AreEqual((1, 0, NeedsTuning.CookXp), (Pan(adv), me.Bread, me.MainJobExperience(MainJob.Cook)));
        }

        [Test]
        public void NpcCookBuysWheatAtTheCounterAndTheTillKeepsIt()
        {
            var g = NewGuild(copper: 100);
            var cook = Add(g, "Mira", 1000, cook: true);
            Assert.IsFalse(g.TryBuyWheat(cook), "shop closed");
            g.BossAtShop = true;
            Assert.IsFalse(g.TryBuyWheat(cook), "none on the counter");
            g.WithShelves(NeedsTuning.WheatId);
            var wheat = g.Story.FindResource(NeedsTuning.WheatId);
            int price = g.ShowcasePrice(wheat);

            Assert.IsTrue(g.TryBuyWheat(cook, out int bought, out int spent));
            Assert.AreEqual((NeedsTuning.CookWheatBatch, NeedsTuning.CookWheatBatch * price), (bought, spent));
            Assert.AreEqual((NeedsTuning.CookWheatBatch, 1000 - spent), (cook.Wheat, cook.Copper));
            Assert.AreEqual((100 + spent, spent), (g.Copper, g.ShopIncomeToday));

            var tight = Add(g, "Sen", 2 * price + price - 1, cook: true);
            Assert.IsTrue(g.TryBuyWheat(tight, out bought, out _));
            Assert.AreEqual((2, 2, price - 1), (bought, tight.Wheat, tight.Copper));
            Assert.IsFalse(g.TryBuyWheat(tight), "cannot afford one");
            Assert.IsFalse(g.TryBuyWheat(Add(g, "Tobias", 1000)), "not a cook");
            var me = AddPlayer(g, 1000);
            me.SetMainJobLevel(MainJob.Cook, 1);
            Assert.IsFalse(g.TryBuyWheat(me), "the player buys at the counter himself");
        }

        [Test]
        public void TryBuyBreadBuysFromCooksFirstThenShopsAndTheTillGetsNothing()
        {
            var g = NewGuild(copper: 100);
            int price = NeedsTuning.BreadPrice;
            var buyer = Add(g, "Tobias", 200);
            Assert.IsEmpty(g.TryBuyBread(buyer, g.Adventurers), "nobody sells: there is no bread at the reception");
            Assert.AreEqual((0, 200, 100), (buyer.Bread, buyer.Copper, g.Copper));

            var cook = Add(g, "Mira", cook: true);
            cook.Bread = NeedsTuning.CookKeepBread + 1;
            var hoarder = Add(g, "Sen");
            hoarder.Bread = 9; // not a cook: does not sell
            var keeper = Add(g, "Kaede");
            g.SetPlotUse(0, true);
            g.Homes.Add(new Home { Owner = keeper, Plot = 0, IsShop = true, Trade = Trade.Food });
            g.ShopOf(keeper).ShopForSale[NeedsTuning.BreadId] = 5;
            int shopPrice = Guild.ShopSellPrice(g.Story.FindResource(NeedsTuning.BreadId));
            Assert.AreEqual(30, shopPrice);

            var sales = g.TryBuyBread(buyer, g.Adventurers);
            CollectionAssert.AreEqual(new[] { (cook, 1, price), (keeper, NeedsTuning.CarryBread - 1, (NeedsTuning.CarryBread - 1) * shopPrice) }, sales);
            Assert.AreEqual((NeedsTuning.CarryBread, 200 - price - 2 * shopPrice), (buyer.Bread, buyer.Copper));
            Assert.AreEqual((NeedsTuning.CookKeepBread, price), (cook.Bread, cook.Copper));
            Assert.AreEqual(((NeedsTuning.CarryBread - 1) * shopPrice, 3), (keeper.Copper, g.ShopOf(keeper).ShopForSale[NeedsTuning.BreadId]));
            Assert.AreEqual((9, 0), (hoarder.Bread, hoarder.Copper));
            Assert.AreEqual((100, 0), (g.Copper, g.ShopIncomeToday));
            Assert.IsTrue(buyer.Memories.Entries.Exists(m => m.Kind == MemoryKind.Purchase && m.Other == "Mira"));
            Assert.IsTrue(buyer.Memories.Entries.Exists(m => m.Kind == MemoryKind.Purchase && m.Other == "Kaede"));

            // Does not buy when already at or above BuyBelow.
            cook.Bread = 6;
            var stocked = Add(g, "Aldric", 500);
            stocked.Bread = NeedsTuning.BuyBelow;
            Assert.IsEmpty(g.TryBuyBread(stocked, g.Adventurers));
            Assert.AreEqual((NeedsTuning.BuyBelow, 500), (stocked.Bread, stocked.Copper));

            // Tight on copper: 70c buys 2 loaves (60c).
            var poor = Add(g, "Lyra", 70);
            CollectionAssert.AreEqual(new[] { (cook, 2, 2 * price) }, g.TryBuyBread(poor, g.Adventurers));
            Assert.AreEqual((2, 10), (poor.Bread, poor.Copper));

            // A cook buys from others, never from itself, and the player's character neither sells nor buys this way.
            g.ShopOf(keeper).ShopForSale.Clear();
            var me = AddPlayer(g, 500);
            me.SetMainJobLevel(MainJob.Cook, 1);
            me.Bread = 9;
            cook.Bread = 0;
            cook.Copper = 500;
            Assert.IsEmpty(g.TryBuyBread(cook, new[] { cook, me }));
            me.Bread = 0;
            cook.Bread = 6;
            Assert.IsEmpty(g.TryBuyBread(me, g.Adventurers));
        }

        [Test]
        public void ThePlayersOwnShopSellsBreadAtTheKingdomPrice()
        {
            var g = NewGuild(kingdom: KingdomId.Ondar);
            var me = AddPlayer(g);
            var buyer = Add(g, "Tobias", 500);
            g.Homes.Add(new Home { Owner = me, Plot = 0, IsShop = true });
            g.ShopOf(me).ShopForSale[NeedsTuning.BreadId] = 1;
            int price = Kingdoms.ApplySalePrice(KingdomId.Ondar, Guild.ShopSellPrice(g.Story.FindResource(NeedsTuning.BreadId)));
            CollectionAssert.AreEqual(new[] { (me, 1, price) }, g.TryBuyBread(buyer, null));
            Assert.AreEqual(price, me.Copper);
        }

        [Test]
        public void TheBossOffersBreadForHisOwnPurse()
        {
            var g = NewGuild(copper: 100);
            var npc = Add(g, "Mira", NeedsTuning.BreadPrice);
            Assert.IsFalse(g.PlayerOffersBread(npc), "no bread");
            g.PlayerGear.AddResource(NeedsTuning.BreadId, 3);
            Assert.IsTrue(g.PlayerOffersBread(npc));
            Assert.AreEqual((1, 0, 2), (npc.Bread, npc.Copper, Pan(g)));
            Assert.AreEqual((NeedsTuning.BreadPrice, 100, 0), (g.BossCopper, g.Copper, g.ShopIncomeToday));
            Assert.IsFalse(g.PlayerOffersBread(npc), "cannot pay");
            npc.Copper = 500;
            npc.Bread = NeedsTuning.CarryBread;
            Assert.IsFalse(g.PlayerOffersBread(npc), "carries enough");
            Assert.IsFalse(g.PlayerAsksBread(Add(g, "Sen", cook: true)), "adventurer mode only");
            Assert.AreEqual(2, Pan(g));
        }

        [Test]
        public void TheAdventurerPlayerTradesBreadHandToHand()
        {
            var g = NewGuild(copper: 100);
            var me = AddPlayer(g, NeedsTuning.BreadPrice);
            var cook = Add(g, "Mira", 100, cook: true);
            cook.Bread = NeedsTuning.CookKeepBread;
            Assert.IsFalse(g.PlayerAsksBread(cook), "keeps its own");
            cook.Bread++;
            Assert.IsTrue(g.PlayerAsksBread(cook));
            Assert.AreEqual((1, 0), (Pan(g), me.Copper));
            Assert.AreEqual((NeedsTuning.CookKeepBread, 100 + NeedsTuning.BreadPrice), (cook.Bread, cook.Copper));
            cook.Bread++;
            Assert.IsFalse(g.PlayerAsksBread(cook), "cannot pay");
            me.Copper = 500;
            FillBackpack(g, 1);
            Assert.IsFalse(g.PlayerAsksBread(cook), "no room");
            Assert.AreEqual(500, me.Copper);

            Array.Clear(g.PlayerGear.Backpack, 0, BossGear.BackpackSize);
            g.PlayerGear.AddResource(NeedsTuning.BreadId, 2);
            Assert.IsFalse(g.PlayerOffersBread(me), "not to itself");
            cook.Bread = 0;
            int cookCopper = cook.Copper;
            Assert.IsTrue(g.PlayerOffersBread(cook));
            Assert.AreEqual((500 + NeedsTuning.BreadPrice, cookCopper - NeedsTuning.BreadPrice, 1, 1), (me.Copper, cook.Copper, cook.Bread, Pan(g)));
            Assert.AreEqual((100, 0), (g.Copper, g.ShopIncomeToday));
        }

        [Test]
        public void ThePlayersCharacterEatsBreadFromTheBackpack()
        {
            var g = NewGuild();
            var me = AddPlayer(g);
            me.Hunger = 52;
            g.PlayerGear.AddResource(NeedsTuning.BreadId, 2);
            var rng = new Random(1);
            Func<Rank, bool, bool, string> name = (tier, dungeon, night) => $"Encargo {tier}";
            g.Advance(0, rng, name);
            g.Advance(Guild.HourSeconds, rng, name);
            Assert.AreEqual(1, Pan(g));
            Assert.AreEqual(52 - NeedsTuning.HungerPerHour + NeedsTuning.BreadRestores, me.Hunger, 1e-6);
        }

        [Test]
        public void NpcCooksOpenFoodShopsAndStockTheirSpareBread()
        {
            var g = NewGuild(copper: 100);
            for (int plot = 0; plot < 3; plot++) g.SetPlotUse(plot, true);
            var cook = Add(g, "Mira", 1000000, cook: true);
            var other = Add(g, "Sen", 1000000);
            var me = AddPlayer(g, 1000000);
            me.SetMainJobLevel(MainJob.Cook, 1);
            Assert.IsTrue(g.BuyShopPlot(cook, 0, 1));
            Assert.IsTrue(g.BuyShopPlot(other, 1, 2));
            Assert.IsTrue(g.BuyShopPlot(me, 2, 3));
            var shop = g.ShopOf(cook);
            Assert.AreEqual(Trade.Food, shop.Trade);
            Assert.AreEqual(Guild.TradeOf("Sen"), g.ShopOf(other).Trade);
            Assert.AreEqual(Guild.TradeOf("Jugador"), g.ShopOf(me).Trade);
            Assert.IsFalse(Guild.Recipes.Any(r => r.Trade == Trade.Food));

            var resold = new Home { Plot = 5, IsShop = true, ForSale = true };
            g.Homes.Add(resold);
            var second = Add(g, "Kaede", 1000000, cook: true);
            Assert.IsTrue(g.BuyResaleShop(second, resold));
            Assert.AreEqual(Trade.Food, resold.Trade);

            cook.Bread = NeedsTuning.CookKeepBread;
            g.StockFoodShop(cook);
            Assert.IsFalse(shop.ShopForSale.ContainsKey(NeedsTuning.BreadId));
            cook.Bread = 10;
            g.StockFoodShop(cook);
            Assert.AreEqual((NeedsTuning.CookKeepBread, 10 - NeedsTuning.CookKeepBread), (cook.Bread, shop.ShopForSale[NeedsTuning.BreadId]));
            cook.Bread = 30;
            g.StockFoodShop(cook);
            Assert.AreEqual(Guild.ShopSaleUnits, shop.ShopForSale[NeedsTuning.BreadId]);
            Assert.AreEqual(30 - (Guild.ShopSaleUnits - (10 - NeedsTuning.CookKeepBread)), cook.Bread);
            other.Bread = 10;
            g.StockFoodShop(other);
            Assert.AreEqual(10, other.Bread, "not a food shop");

            var restored = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))), g.Story);
            var restoredShop = restored.ShopOf(restored.Adventurers[0]);
            Assert.AreEqual((Trade.Food, Guild.ShopSaleUnits), (restoredShop.Trade, restoredShop.ShopForSale[NeedsTuning.BreadId]));

            // Bread is no resource of the guild: not bought on a whim, listed or sold to the Crown; the Boss carries what he buys.
            var bread = g.Story.FindResource(NeedsTuning.BreadId);
            for (int seed = 0; seed < 20; seed++)
                Assert.AreNotEqual(NeedsTuning.BreadId, g.BuyAtShop(other, new Random(seed))?.resource.Id);
            Assert.IsFalse(g.ListResource(NeedsTuning.BreadId));
            Assert.IsFalse(g.IsSoldInShowcase(bread));
            g.Copper = 1000;
            g.BossCopper = 2 * Guild.ShopSellPrice(bread);
            Assert.IsTrue(g.BossBuysAtShop(shop, bread, 2));
            Assert.AreEqual((2, 0, 1000), (Pan(g), g.BossCopper, g.Copper), "what goes to the backpack is paid with his own money");
            Assert.IsFalse(g.BossBuysAtShop(shop, bread, 1));
            Assert.IsFalse(g.Stock.ContainsKey(NeedsTuning.BreadId));
            g.Stock[NeedsTuning.BreadId] = 4;
            Assert.AreEqual(0, g.SaleValue);
            g.SellResources();
            Assert.AreEqual(4, g.Stock[NeedsTuning.BreadId]);
        }

        [Test]
        public void EnsureNpcCooksPrefersThoseWhoWantItAndNeverGivesASecondJob()
        {
            var g = NewGuild();
            var names = Enumerable.Range(0, 400).Select(i => $"Vecino{i}").ToList();
            var willing = names.Where(n => Guild.WantsCookBook(new Adventurer(n))).ToList();
            var unwilling = names.Where(n => !Guild.WantsCookBook(new Adventurer(n))).ToList();
            var me = AddPlayer(g);
            var viewer = Add(g, willing[0]);
            viewer.ViewerId = "chat-1";
            var smith = Add(g, willing[1]);
            smith.SetMainJobLevel(MainJob.Blacksmith, 1);
            var first = Add(g, unwilling[0]);
            var second = Add(g, unwilling[1]);
            var wants = Add(g, willing[2]);

            var promoted = new System.Collections.Generic.List<Adventurer>();
            Assert.AreEqual(NeedsTuning.StartingNpcCooks, g.EnsureNpcCooks(promoted));
            CollectionAssert.AreEqual(new[] { wants, first }, promoted);
            Assert.IsTrue(promoted.TrueForAll(a => a.MainJobLevel(MainJob.Cook) == 1 && a.Copper == 0));
            foreach (var a in new[] { me, viewer, smith, second })
                Assert.AreEqual(0, a.MainJobLevel(MainJob.Cook), a.Name);
            Assert.AreEqual(0, g.EnsureNpcCooks());
        }

        [Test]
        public void SellPackKeepsTheCooksWheat()
        {
            var g = NewGuild(copper: 10000);
            var cook = Add(g, "Mira", cook: true);
            cook.Pack[NeedsTuning.WheatId] = Guild.PackCapacity + 5;
            Assert.AreEqual(0, g.SellPack(cook));
            Assert.AreEqual((Guild.PackCapacity + 5, 0), (cook.Wheat, Guild.PackCount(cook, NeedsTuning.WheatId)));
            Assert.IsFalse(g.Stock.ContainsKey(NeedsTuning.WheatId));

            var other = Add(g, "Sen");
            other.Pack[NeedsTuning.WheatId] = 4;
            Assert.Greater(g.SellPack(other), 0);
            Assert.AreEqual((0, 4), (other.Wheat, g.Stock[NeedsTuning.WheatId]));
        }

        [Test]
        public void CookingSaveRoundTripAndVersion60Migration()
        {
            var g = NewGuild();
            var npc = Add(g, "Mira", cook: true);
            npc.GainMainJobExperience(MainJob.Cook, GatheringRules.ExperienceForLevel(3) + 5);
            npc.Wheat = 4;
            g.SetBossMainJobLevel(MainJob.Cook, 1);
            g.GainPlayerMainJobExperience(MainJob.Cook, 7);
            g.PlayerGear.AddResource(NeedsTuning.BreadId, 2);

            var data = SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)));
            var r = SaveFormat.Restore(data);
            Assert.AreEqual((4, 3, GatheringRules.ExperienceForLevel(3) + 5),
                (r.Adventurers[0].Wheat, r.Adventurers[0].MainJobLevel(MainJob.Cook), r.Adventurers[0].MainJobExperience(MainJob.Cook)));
            Assert.AreEqual((1, 7, 2), (r.BossMainJobLevel(MainJob.Cook), r.BossMainJobExperience(MainJob.Cook), Pan(r)));
            data.Adventurers[0].Wheat = -3;
            Assert.AreEqual(0, SaveFormat.Restore(data).Adventurers[0].Wheat);

            // 60: levels start at their base experience (0 at level 1) and the player's loaves move to the backpack.
            string v60 = "{\"Version\":60,\"PlayerMainJobs\":[0,0,0,5,0,0,0],\"Adventurers\":["
                + "{\"Name\":\"Ana\",\"Bread\":2,\"MainJobs\":[0,0,0,1,0,0,0]},"
                + "{\"Name\":\"Yo\",\"Bread\":3,\"ViewerId\":\"" + Guild.PlayerViewerId + "\"}]}";
            var old = SaveFormat.Restore(SaveFormat.Read(v60));
            var ana = old.Adventurers[0];
            Assert.AreEqual((2, 0, 1, 0), (ana.Bread, ana.Wheat, ana.MainJobLevel(MainJob.Cook), ana.MainJobExperience(MainJob.Cook)));
            Assert.AreEqual((5, GatheringRules.ExperienceForLevel(5)), (old.BossMainJobLevel((MainJob)Cook), old.BossMainJobExperience(MainJob.Cook)));
            Assert.AreEqual((0, 3), (old.PlayerAdventurer.Bread, Pan(old)));
        }

        [Test]
        public void EnsureNpcCooksScalesWithRosterToFourOfTen()
        {
            var g = NewGuild();
            for (int i = 0; i < 10; i++) Add(g, $"Aventurero_{i}");
            var promoted = new System.Collections.Generic.List<Adventurer>();
            Assert.AreEqual(4, g.EnsureNpcCooks(promoted));
            Assert.AreEqual(4, promoted.Count);
            Assert.AreEqual(0, g.EnsureNpcCooks());
        }

        // ---- Food from outside, and cooks who look after the bread (author, 2026-12-29) ----

        static int Packed(Adventurer a) => Guild.ForagedFoods.Sum(id => Guild.PackCount(a, id));

        // "Guardan 4 para comer": the dawn merchant, who empties the packs, leaves them that food.
        [Test]
        public void TheMerchantOfTheDawnLeavesThemTheFoodTheyKeep()
        {
            var g = NewGuild(100000);
            var a = new Adventurer("Mira") { Traits = new System.Collections.Generic.List<string>(), Bread = 5, Water = 5 };
            g.Adventurers.Add(a);
            g.Advance(0, new Random(1), (r, d, n) => "Contrato");
            a.Pack[ForestLootTuning.AppleId] = NeedsTuning.KeepForaged + 2;
            Dawn dawn = null;
            for (int i = 0; i < 48 && dawn == null; i++) dawn = g.Advance(Guild.DaySeconds / 48, new Random(1), (r, d, n) => "Contrato");
            Assert.IsNotNull(dawn);
            Assert.AreEqual((2, NeedsTuning.KeepForaged), (dawn.MerchantUnits, Guild.PackCount(a, ForestLootTuning.AppleId)));
        }

        [Test]
        public void EveryFruitAndVegetableOfTheGameIsForagedAndFillsAnNpcLikeThePlayer()
        {
            var g = NewGuild();
            Assert.AreEqual(6, Guild.ForagedFoods.Distinct().Count());
            foreach (var id in ForestLootTuning.VegetableIds) CollectionAssert.Contains(Guild.ForagedFoods, id);
            double last = double.MaxValue;
            foreach (var id in Guild.ForagedFoods)
            {
                Assert.IsNotNull(g.Story.FindResource(id), id);
                double fills = Consumables.Find(id).Hunger;
                Assert.That(fills, Is.GreaterThan(0).And.LessThanOrEqualTo(last).And.LessThan(NeedsTuning.BreadRestores), id);
                last = fills;
                var a = Add(g, id);
                a.Hunger = NeedsTuning.EatBelow - 1;
                a.Pack[id] = 1;
            }
            g.Advance(0, new Random(1), (r, d, n) => "Contrato");
            g.Advance(1, new Random(1), (r, d, n) => "Contrato");
            foreach (var a in g.Adventurers)
            {
                Assert.AreEqual(0, Guild.PackCount(a, a.Name));
                Assert.AreEqual(NeedsTuning.EatBelow - 1 + Consumables.Find(a.Name).Hunger, a.Hunger, 0.1, a.Name);
            }
        }

        [Test]
        public void AnNpcEatsWhatItGatheredOnlyWithoutBreadAndNoMoreThanItNeeds()
        {
            var g = NewGuild();
            var fed = Add(g, "Ana");
            var hungry = Add(g, "Bram");
            var me = AddPlayer(g);
            foreach (var a in new[] { fed, hungry, me })
            {
                a.Hunger = 35;
                a.Pack[ForestLootTuning.AppleId] = 3;
            }
            fed.Bread = 1;
            g.Advance(0, new Random(1), (r, d, n) => "Contrato");
            g.Advance(1, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual((0, 3), (fed.Bread, Packed(fed)), "bread first");
            Assert.AreEqual(1, Packed(hungry), "two apples take it over the line");
            Assert.AreEqual(3, Packed(me), "the player eats by hand");
        }

        [Test]
        public void AnNpcKeepsAFewFruitsToEatAndSellsTheRest()
        {
            var g = NewGuild(copper: 10000);
            var a = Add(g, "Ana");
            a.Pack[ForestLootTuning.AppleId] = 3;
            a.Pack[ForestLootTuning.BerryId] = 5;
            var haul = new Haul();
            Assert.Greater(g.SellPack(a, haul), 0);
            Assert.AreEqual((3, 1), (Guild.PackCount(a, ForestLootTuning.AppleId), Guild.PackCount(a, ForestLootTuning.BerryId)), "the most filling first");
            Assert.AreEqual((4, 0, NeedsTuning.KeepForaged), (haul.Bought, haul.Kept, haul.ToEat));
            Assert.AreEqual(4, g.Stock[ForestLootTuning.BerryId]);
        }

        [Test]
        public void WhatTheCrownAsksForIsSoldAndNeverEaten()
        {
            var g = NewGuild(copper: 10000);
            g.Events.Add(new PriceEvent { Kind = Guild.CrownOrderKind, ResourceId = ForestLootTuning.PotatoId, EndDay = 5, Wanted = 50, Multiplier = 2 });
            var a = Add(g, "Ana");
            a.Hunger = 10;
            a.Pack[ForestLootTuning.PotatoId] = 3;
            g.Advance(0, new Random(1), (r, d, n) => "Contrato");
            g.Advance(1, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual(3, Packed(a));
            g.SellPack(a);
            Assert.AreEqual((0, 3), (Packed(a), g.Stock[ForestLootTuning.PotatoId]));
        }

        [Test]
        public void JobsBringWheatFromTheFarmsAndFoodFromTheRest()
        {
            var g = NewGuild();
            CollectionAssert.AreEquivalent(new[] { "el camino del molino", "la granja de los Ortiz" },
                g.Story.Places.Where(p => p.Farm).Select(p => p.Name));
            int farmJobs = 0, withWheat = 0, others = 0, withFood = 0;
            for (int seed = 0; seed < 4000; seed++)
            {
                var m = new Mission($"Encargo {seed}", Rank.F, false, 100);
                var h = g.Gather(m, 1, MissionResult.Success, new Random(seed));
                var wheat = h.Items.Where(i => i.resource.Id == NeedsTuning.WheatId).ToList();
                var food = h.Items.Where(i => Guild.ForagedFoods.Contains(i.resource.Id)).ToList();
                foreach (var (_, units) in wheat) Assert.That(units, Is.InRange(NeedsTuning.FarmWheatMin, NeedsTuning.FarmWheatMax));
                foreach (var (_, units) in food) Assert.That(units, Is.InRange(NeedsTuning.ForageMin, NeedsTuning.ForageMax));
                if (h.Place.Farm) { farmJobs++; withWheat += wheat.Count; }
                else { Assert.IsEmpty(wheat, h.Place.Name); others++; withFood += food.Count; }
            }
            Assert.AreEqual(NeedsTuning.FarmWheatPercent / 100.0, withWheat / (double)farmJobs, 0.04);
            Assert.AreEqual(NeedsTuning.ForagePercent / 100.0, withFood / (double)others, 0.04);
        }

        [Test]
        public void OnlyAnOrdinaryJobThatDidNotEndInDefeatBringsFood()
        {
            var g = NewGuild();
            bool Food(Mission m, MissionResult result) => Enumerable.Range(0, 60).Any(seed =>
                g.Gather(m, 4, result, new Random(seed)).Items.Any(i => i.resource.Id == NeedsTuning.WheatId || Guild.ForagedFoods.Contains(i.resource.Id)));
            Assert.IsTrue(Food(new Mission("Encargo", Rank.F, false, 100), MissionResult.Success));
            Assert.IsFalse(Food(new Mission("Encargo", Rank.F, false, 100), MissionResult.Defeat));
            Assert.IsFalse(Food(new Mission("Mazmorra", Rank.F, true, 400), MissionResult.Success));
            Assert.IsFalse(Food(new Mission("Madera", Rank.F, false, 100) { Gathers = Guild.WoodId }, MissionResult.Success));
        }

        [Test]
        public void APartyBringsOneEntryPerResource()
        {
            var g = NewGuild();
            for (int seed = 0; seed < 300; seed++)
            {
                var ids = g.Gather(new Mission($"Encargo {seed}", Rank.F, false, 100), 4, MissionResult.Success, new Random(seed)).Items.Select(i => i.resource.Id).ToList();
                CollectionAssert.AllItemsAreUnique(ids);
            }
        }

        [Test]
        public void ACookBuysAtTheFarmWhatItsOwnTripLacks()
        {
            var g = NewGuild(copper: 500);
            var trip = g.ForestTrip(NeedsTuning.WheatId, "Ir por trigo");
            int price = g.ShowcasePrice(g.Story.FindResource(NeedsTuning.WheatId));
            var cook = Add(g, "Mira", 1000, cook: true);
            cook.Wheat = 5;
            Assert.AreEqual(NeedsTuning.FarmWheat - 5, g.BuyWheatAtFarm(cook, trip, MissionResult.Success, out int spent));
            Assert.AreEqual((NeedsTuning.FarmWheat, 1000 - spent, 500), (cook.Wheat, cook.Copper, g.Copper), "the farmers keep the money");
            Assert.AreEqual((NeedsTuning.FarmWheat - 5) * price, spent);
            Assert.AreEqual(0, g.BuyWheatAtFarm(cook, trip, MissionResult.Success, out spent), "it has enough");
            Assert.AreEqual(0, spent);

            var poor = Add(g, "Bruno", 2 * price + price - 1, cook: true);
            Assert.AreEqual(2, g.BuyWheatAtFarm(poor, trip, MissionResult.Success, out _), "as far as its purse goes");
            Assert.AreEqual(price - 1, poor.Copper);

            var other = Add(g, "Lia", 1000, cook: true);
            Assert.AreEqual(0, g.BuyWheatAtFarm(other, trip, MissionResult.Failure, out _));
            Assert.AreEqual(0, g.BuyWheatAtFarm(other, g.ForestTrip(Guild.WoodId, "Madera"), MissionResult.Success, out _));
            Assert.AreEqual(0, g.BuyWheatAtFarm(other, new Mission("Trigo", Rank.F, false, 90) { Gathers = NeedsTuning.WheatId }, MissionResult.Success, out _), "a contract's wheat");
            Assert.AreEqual(0, g.BuyWheatAtFarm(Add(g, "Tobias", 1000), trip, MissionResult.Success, out _), "not a cook");
            Assert.AreEqual((0, 1000), (other.Wheat, other.Copper));
        }
    }
}
