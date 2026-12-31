using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    // Buying and selling moves goods and copper from one hand to another: none is created and none is lost.
    public class CommerceRulesTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json")));

        static Guild NewGuild(int copper = 10000) => new Guild { Day = 1, Copper = copper, BossAtShop = true, Story = RealData() };

        static Adventurer Add(Guild g, string name, int copper = 100000, string viewerId = null)
        {
            var a = new Adventurer(name) { Copper = copper, Traits = new List<string>(), ViewerId = viewerId };
            g.Adventurers.Add(a);
            return a;
        }

        // Every coin of the town, with what the Crown kept in taxes.
        static int Copper(Guild g) => g.Copper + g.BossCopper + g.SaleTaxToday + g.Adventurers.Sum(a => a.Copper);

        // Every unit of a resource, wherever it is.
        static int Units(Guild g, string id)
        {
            int Of(Dictionary<string, int> d) => d.TryGetValue(id, out int n) ? n : 0;
            return Of(g.Stock) + Of(g.ShelfUnits) + g.PlayerGear.CountResource(id) + g.Adventurers.Sum(a => Of(a.Pack))
                + g.Homes.Sum(h => Of(h.Chest) + Of(h.ShopStock) + Of(h.ShopForSale))
                + (id == Guild.PotionId ? g.Adventurers.Sum(a => a.Potions) : 0);
        }

        // ---- Armour on the counter ----

        static (Guild g, Adventurer me, ArmourOffer offer) ListedPiece()
        {
            var g = NewGuild();
            g.Kingdom = KingdomId.Corvenna;
            var me = Add(g, "Yo", 1000, Guild.PlayerViewerId);
            var piece = GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Rare, 900);
            g.ArmourStorage.Add(piece);
            Assert.IsTrue(g.PutArmourOnSale(piece, 300));
            return (g, me, g.ArmourSaleList[0]);
        }

        [Test]
        public void ThePlayerBuysAListedPieceOnceAndTheTillGetsItLessTheTax()
        {
            var (g, me, offer) = ListedPiece();
            int price = g.ListedArmourPrice(offer), tax = Kingdoms.ApplySaleTax(g.Kingdom, price), all = Copper(g);
            Assert.Greater(tax, 0);
            Assert.IsTrue(g.BuyListedArmour(offer));
            Assert.AreEqual((1000 - price, 10000 + price - tax, tax), (me.Copper, g.Copper, g.SaleTaxToday));
            Assert.AreEqual(all, Copper(g));
            Assert.AreEqual(price - tax, g.ShopIncomeToday);
            Assert.IsEmpty(g.ArmourSaleList);
            Assert.AreEqual(1, g.PlayerGear.Backpack.Count(i => i == offer.Piece));
            Assert.IsFalse(g.BuyListedArmour(offer), "already sold");
            Assert.AreEqual(1000 - price, me.Copper);
        }

        [TestCase("closed")]
        [TestCase("a coin short")]
        [TestCase("bag full")]
        [TestCase("taken off")]
        public void AListedPieceThatCannotBeBoughtStaysAsItWas(string why)
        {
            var (g, me, offer) = ListedPiece();
            if (why == "closed") g.BossAtShop = false;
            if (why == "a coin short") me.Copper = g.ListedArmourPrice(offer) - 1;
            if (why == "bag full")
                while (g.PlayerGear.TryAddToBackpack(GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Common, 1))) { }
            if (why == "taken off") Assert.IsTrue(g.TakeArmourOffSale(offer));
            int purse = me.Copper;

            Assert.IsFalse(g.BuyListedArmour(offer));
            Assert.AreEqual((purse, 10000, 0), (me.Copper, g.Copper, g.SaleTaxToday));
            CollectionAssert.DoesNotContain(g.PlayerGear.Backpack, offer.Piece);
            Assert.AreEqual(why == "taken off" ? (0, 1) : (1, 0), (g.ArmourSaleList.Count, g.ArmourStorage.Count));
        }

        // ---- The auction ----

        static Weapon Bow(Rarity rarity, int appraised)
        {
            var w = WeaponGenerator.Generate(WeaponFamily.Bow, 11, 22, rarity);
            w.AppraisedValue = appraised;
            return w;
        }

        [Test]
        public void TheWeaponAnAuctionReplacesIsSoldNotLostNorCopied()
        {
            var g = NewGuild();
            g.SetWeaponBuyShare(Guild.MaxWeaponBuyShare); // the guild takes what is left over
            var buyer = Add(g, "Alice");
            buyer.Class = AdventurerClass.Marksman; // both hands on the bow: the old one has no hand left
            var old = Bow(Rarity.Uncommon, 100);
            var won = Bow(Rarity.Rare, 400);
            Assert.Greater(won.Damage, old.Damage);
            buyer.Equip(old);
            g.Storage.Add(won);
            int all = Copper(g);

            Assert.IsTrue(g.SellAuctioned(won, buyer, 500, new Random(1)));
            Assert.AreSame(won, buyer.MainHand);
            CollectionAssert.AreEqual(new[] { old }, g.Storage);
            Assert.AreEqual(all, Copper(g));

            Assert.IsFalse(g.SellAuctioned(old, buyer, 500, new Random(1)), "it holds a better one");
            Assert.IsFalse(g.SellAuctioned(won, buyer, 500, new Random(1)), "it is no longer the guild's");
            Assert.AreEqual(all, Copper(g));
            CollectionAssert.AreEqual(new[] { old }, g.Storage);
        }

        // ---- Hand to hand ----

        [Test]
        public void TradesBetweenPeopleMoveCopperAndGoodsWithoutCreatingAny()
        {
            string[] ids = { Guild.WoodId, Guild.StoneId, Guild.PotionId, "piel_lobo" };
            int sales = 0, builds = 0, potions = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var g = NewGuild();
                var rng = new Random(seed);
                Assert.IsTrue(g.SetPlotUse(0, true));
                var keeper = Add(g, "Tendera");
                var builder = Add(g, "Obrera");
                var alchemist = Add(g, "Alquimista");
                var me = Add(g, "Yo", 5000, Guild.PlayerViewerId);
                Assert.IsTrue(g.BuyShopPlot(keeper, 0, 1));
                Assert.IsTrue(g.BuyPlot(builder, 1, 2));
                g.ShopOf(keeper).ShopForSale["piel_lobo"] = 1 + rng.Next(5);
                keeper.Pack[Guild.WoodId] = rng.Next(12);
                g.Stock[Guild.WoodId] = rng.Next(30);
                g.Stock[Guild.StoneId] = 5 + rng.Next(30);
                alchemist.SetMainJobLevel(MainJob.Alchemist, 1);
                alchemist.Potions = Guild.AlchemistKeepPotions + rng.Next(4);
                g.PlayerGear.AddResource(Guild.PotionId, 1);
                int all = Copper(g);
                var units = ids.Select(id => Units(g, id)).ToArray();

                if (g.BuyAtShop(builder, rng) != null) sales++;
                if (g.BuyMaterials(builder) != null) builds++;
                potions += g.TryBuyPotions(builder, new[] { alchemist }).Count;
                if (g.PlayerOffersPotion(keeper)) potions++;
                if (g.PlayerAsksPotion(alchemist)) potions++;

                Assert.AreEqual(all, Copper(g), $"seed {seed}: copper");
                CollectionAssert.AreEqual(units, ids.Select(id => Units(g, id)).ToArray(), $"seed {seed}: units");
            }
            Assert.IsTrue(sales > 0 && builds > 0 && potions > 0, $"{sales} sales, {builds} builds, {potions} potions");
        }

        // ---- The backpack's room ----

        [Test]
        public void TheRoomSaidIsTheRoomThereIsAndNoStackPassesItsLimit()
        {
            string[] ids = { "hierbas", "carbon", "flecha_hierro" };
            for (int seed = 0; seed < 200; seed++)
            {
                var rng = new Random(seed);
                var gear = new BossGear();
                for (int i = 0; i < gear.Backpack.Length; i++)
                    gear.Backpack[i] = rng.Next(4) == 0 ? null
                        : rng.Next(3) == 0 ? GearItem.OfResource(ids[rng.Next(2)], 1 + rng.Next(GearTuning.StackMax))
                        : GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Common, i);
                foreach (var id in ids)
                {
                    int room = gear.RoomFor(id), had = gear.CountResource(id);
                    Assert.AreEqual(room, gear.AddResource(id, room + 7), $"seed {seed}: {id}");
                    Assert.AreEqual((had + room, 0), (gear.CountResource(id), gear.RoomFor(id)), $"seed {seed}: {id}");
                }
                Assert.IsTrue(gear.Backpack.All(c => c == null || c.Kind != GearKind.Resource || c.Count <= GearTuning.StackMax), $"seed {seed}");
            }
        }

        // ---- Works ordered in the middle of a day ----

        [Test]
        public void AWorkOrderedInTheAfternoonTakesItsWholeDayNotUntilDawn()
        {
            var g = new Guild { Day = 1, DayTime = Guild.DaySeconds * 0.5, Copper = 5000 };
            g.SetSiteCount(1);
            g.Stock[Guild.WoodId] = g.Stock[Guild.StoneId] = 100;
            Assert.IsTrue(g.StartSite(0, GuildSiteKind.Park));

            var dawn = g.Advance(Guild.DaySeconds * 0.6, new Random(1), (r, d, n) => "Contrato");
            Assert.IsNotNull(dawn);
            Assert.IsEmpty(dawn.SitesBuilt);
            Assert.AreEqual((true, 0), (g.Sites[0].Building, g.FinishedSiteCount(GuildSiteKind.Park)), "half a day of work");
            g.Advance(Guild.DaySeconds * 0.35, new Random(1), (r, d, n) => "Contrato");
            Assert.IsTrue(g.Sites[0].Building);
            g.Advance(Guild.DaySeconds * 0.1, new Random(1), (r, d, n) => "Contrato");
            Assert.AreEqual((false, 1), (g.Sites[0].Building, g.FinishedSiteCount(GuildSiteKind.Park)));
        }
    }
}
