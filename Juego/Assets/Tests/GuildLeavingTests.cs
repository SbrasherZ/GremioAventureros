using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // What happens to people, parties, homes and purses when someone leaves the guild, dies or is robbed on the way.
    public class GuildLeavingTests
    {
        static string Name(Rank tier, bool dungeon, bool night) => $"{tier}{(dungeon ? " mazmorra" : "")}";

        static Adventurer Add(Guild g, string name, int happiness = 50, int copper = 0)
        {
            var a = new Adventurer(name) { Happiness = happiness, Copper = copper, Traits = new List<string>() };
            g.Adventurers.Add(a);
            return a;
        }

        // Just past the next dawn: a whole day's step would leave everyone thirsty.
        static Dawn Dawn(Guild g)
        {
            g.DayTime = Guild.DaySeconds - 1;
            return g.Advance(2, new Random(1), Name);
        }

        static AwayParty SendAway(Guild g, params Adventurer[] members)
        {
            var party = new AwayParty { Mission = new Mission("Encargo", Rank.F, false, 100), RemainingSeconds = 600 };
            party.Members.AddRange(members);
            g.Away.Add(party);
            return party;
        }

        [Test]
        public void SomeoneWhoLeavesAtDawnWhileAwayLeavesTheRestOfThePartyOnItsMission()
        {
            var g = new Guild { Day = 1 };
            var leaver = Add(g, "Harta", 0);
            var other = Add(g, "Firme");
            var party = SendAway(g, leaver, other);

            CollectionAssert.AreEqual(new[] { leaver }, Dawn(g).Left);
            CollectionAssert.AreEqual(new[] { other }, party.Members);
            CollectionAssert.AreEqual(new[] { party }, g.Away, "the mission goes on without them");
        }

        [Test]
        public void APartyWhoseMembersAllLeaveAtDawnIsNoLongerAway()
        {
            var g = new Guild { Day = 1 };
            var a = Add(g, "Harta", 0);
            var b = Add(g, "Harto", 0);
            var stays = Add(g, "Firme");
            SendAway(g, a, b);
            var kept = SendAway(g, stays);

            CollectionAssert.AreEquivalent(new[] { a, b }, Dawn(g).Left);
            CollectionAssert.AreEqual(new[] { stays }, g.Adventurers);
            CollectionAssert.AreEqual(new[] { kept }, g.Away);
        }

        [Test]
        public void SomeoneCheeredUpBeforeDawnStays()
        {
            var g = new Guild { Day = 1 };
            var a = Add(g, "Dudosa", 0);
            Assert.IsTrue(g.WantsToLeave(a));
            g.AddHappiness(a, Guild.SuccessHappiness);
            Assert.IsFalse(g.WantsToLeave(a));
            Assert.IsEmpty(Dawn(g).Left);
            CollectionAssert.Contains(g.Adventurers, a);
        }

        [Test]
        public void WhoLeavesTakesTheirPurseAndFreesTheirHomeAndShopPlots()
        {
            var g = new Guild { Day = 1, Copper = 700 };
            var a = Add(g, "Harta", 50, 1000000);
            Assert.IsTrue(g.SetPlotUse(5, true));
            Assert.IsTrue(g.BuyPlot(a, 4, 1));
            Assert.IsTrue(g.BuyShopPlot(a, 5, 2));
            int till = g.Copper, purse = a.Copper;
            a.Happiness = 0;

            CollectionAssert.AreEqual(new[] { a }, Dawn(g).Left);
            Assert.AreEqual((till, purse), (g.Copper, a.Copper), "nobody pays anybody");
            Assert.IsEmpty(g.Homes);
            Assert.IsFalse(g.PlotTaken(4));
            Assert.IsFalse(g.PlotTaken(5));
            var next = Add(g, "Nueva", 50, 1000000);
            Assert.IsTrue(g.BuyPlot(next, 4, 3), "the freed plot can be sold again");
            Assert.IsTrue(g.BuyShopPlot(next, 5, 4));
        }

        [Test]
        public void AnyoneCanDepartOnlyOnce()
        {
            var g = new Guild();
            var a = Add(g, "Ana");
            Assert.IsTrue(g.Depart(a));
            Assert.IsFalse(g.Depart(a));
            Assert.IsFalse(g.Depart(null));
            Assert.IsFalse(g.Depart(new Adventurer("Ajena")));
        }

        [Test]
        public void ADeadOwnersHouseKeepsItsChestForWhoeverBuysIt()
        {
            var g = new Guild { Day = 1 };
            var owner = Add(g, "Aldric", 50, 1000000);
            var heir = Add(g, "Mira", 50, 1000000);
            Assert.IsTrue(g.BuyPlot(owner, 2, 77));
            var home = g.HomeOf(owner);
            home.Stage = HomeStage.Cottage;
            home.Chest[Guild.WoodId] = 12;
            home.Chest["hierbas"] = 3;
            int stocked = g.Stock.Values.Sum();

            g.Bury(owner);
            Assert.AreEqual(stocked, g.Stock.Values.Sum(), "the guild does not take what was in the house");
            int price = g.ResalePrice(home, 1.0), purse = heir.Copper, till = g.Copper;
            Assert.IsTrue(g.BuyPlot(heir, 2, 99));
            Assert.AreSame(home, g.HomeOf(heir));
            Assert.AreEqual((12, 3), (home.Chest[Guild.WoodId], home.Chest["hierbas"]));
            Assert.AreEqual((purse - price, till + price), (heir.Copper, g.Copper));
            Assert.AreEqual(1, g.Homes.Count);
        }

        [Test]
        public void DyingOnAMissionTakesThemOutOfTheirPartyButNotTheOthers()
        {
            var g = new Guild { Day = 1 };
            var dead = Add(g, "Aldric");
            var other = Add(g, "Mira");
            var party = SendAway(g, dead, other);
            g.Bury(dead);
            CollectionAssert.AreEqual(new[] { other }, party.Members);
            CollectionAssert.AreEqual(new[] { party }, g.Away);
        }

        // Adventurer mode: the player's own purse or one backpack stack, a tenth rounded up; never the till nor gear.
        [Test]
        public void ThePlayerLeftUnconsciousIsRobbedOfATenthOfTheirPurseOrOfOneStack()
        {
            int coinThefts = 0, stackThefts = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var g = new Guild { Copper = 500 };
                var me = Add(g, "Yo", 50, 301);
                me.ViewerId = Guild.PlayerViewerId;
                var mate = Add(g, "Mira");
                g.PlayerGear.AddResource("hierbas", 25);
                var helmet = GearItem.OfArmour(GearSlot.Head, Armour.Cloth, Rarity.Common, 1);
                Assert.IsTrue(g.PlayerGear.TryAddToBackpack(helmet));

                var outing = new Outing(new Mission("Mazmorra F", Rank.F, true, 400), new[] { mate }, seed);
                var theft = g.SettleOuting(outing, false, new[] { mate }, new Random(seed)).Stolen.Single();
                Assert.AreSame(me, theft.Who);
                bool coins = theft.ResourceId == null;
                if (coins) coinThefts++; else stackThefts++;
                Assert.AreEqual(coins ? (270, 25) : (301, 22), (me.Copper, g.PlayerGear.CountResource("hierbas")));
                Assert.AreEqual(coins ? (31, 0) : (0, 3), (theft.Copper, theft.Units), "the report says what is missing");
                Assert.AreEqual(500, g.Copper, "never the till");
                CollectionAssert.Contains(g.PlayerGear.Backpack, helmet);
            }
            Assert.Greater(coinThefts, 0);
            Assert.Greater(stackThefts, 0);
        }

        [Test]
        public void APlayerWithNothingLosesNothing()
        {
            var g = new Guild { Copper = 500, BossCopper = 0 };
            Array.Clear(g.PlayerGear.Backpack, 0, g.PlayerGear.Backpack.Length);
            var mate = Add(g, "Mira");
            var outing = new Outing(new Mission("Mazmorra F", Rank.F, true, 400), new[] { mate }, 1);
            Assert.IsEmpty(g.SettleOuting(outing, false, new[] { mate }, new Random(1)).Stolen);
            Assert.AreEqual((500, 0), (g.Copper, g.BossCopper));
        }
    }
}
