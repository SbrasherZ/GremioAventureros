using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The Boss's own money, apart from the till: salary, contributions, robbery and the save.
    public class BossPurseTests
    {
        static string Name(Rank r, bool dungeon, bool night) => "Contrato";

        [Test]
        public void TheSalaryGrowsWithTheGuildsRank()
        {
            Assert.AreEqual(Enum.GetValues(typeof(Rank)).Length, Guild.BossSalaryByRank.Length);
            CollectionAssert.IsOrdered(Guild.BossSalaryByRank);
            CollectionAssert.AllItemsAreUnique(Guild.BossSalaryByRank);
            Assert.AreEqual(Guild.BossSalaryByRank[(int)Rank.C], new Guild { Rank = Rank.C }.BossSalary);
        }

        [Test]
        public void EachDawnAfterTheFirstTheCrownPaysTheSalary()
        {
            var g = new Guild { Copper = 500 };
            var rng = new Random(1);
            Assert.AreEqual(0, g.Advance(0, rng, Name).BossSalary, "nothing worked yet on the first day");
            Assert.AreEqual((0, 500), (g.BossCopper, g.Copper));
            var dawn = g.Advance(Guild.DaySeconds, rng, Name);
            Assert.AreEqual(g.BossSalary, dawn.BossSalary);
            Assert.AreEqual((g.BossSalary, 500), (g.BossCopper, g.Copper));
        }

        [TestCase(0)]
        [TestCase(7)]
        [TestCase(-30)]
        public void APoorTillDoesNotCutTheSalary(int till)
        {
            var g = new Guild { Copper = till, Day = 1 };
            Assert.AreEqual(g.BossSalary, g.Advance(Guild.DaySeconds, new Random(1), Name).BossSalary);
            Assert.AreEqual((g.BossSalary, till), (g.BossCopper, g.Copper));
        }

        [Test]
        public void AdventurerModePaysNoSalaryAndTakesNoContribution()
        {
            var g = new Guild { Copper = 500, BossCopper = 50, Day = 1 };
            var me = new Adventurer("Yo") { ViewerId = Guild.PlayerViewerId, Copper = 30, Water = 1 };
            g.Adventurers.Add(me);
            Assert.AreEqual(0, g.Advance(Guild.DaySeconds, new Random(1), Name).BossSalary);
            Assert.IsFalse(g.ContributeToTill(10));
            Assert.AreEqual((50, 30), (g.BossCopper, g.PlayerCopper), "PlayerCopper is the adventurer's, not the Boss's");
        }

        [Test]
        public void TheBossMayAddToTheTill()
        {
            var g = new Guild { Copper = 500, BossCopper = 100 };
            Assert.IsFalse(g.ContributeToTill(101));
            Assert.IsFalse(g.ContributeToTill(0));
            Assert.IsFalse(g.ContributeToTill(-10), "a negative contribution would take from the till");
            Assert.AreEqual((100, 500), (g.BossCopper, g.Copper));
            Assert.IsTrue(g.ContributeToTill(100));
            Assert.AreEqual((0, 600), (g.BossCopper, g.Copper));
        }

        [Test]
        public void WhatTheBossTakesFromTheCounterIsPaidToTheGuild()
        {
            var wheat = new Resource { Id = "trigo", Unit = "trigo", Units = "trigos", Price = 10, Rarity = Rarity.Common };
            var g = new Guild
            {
                BossCopper = 1000,
                Story = new NarrativeData { Traits = new List<Trait>(), Reports = new List<ReportTemplate>(), Chatter = new List<ChatterLine>(),
                    Places = new List<Place>(), Enemies = new List<Enemy>(), Resources = new List<Resource> { wheat } },
            };
            g.WithShelves(wheat.Id);
            int unit = g.ShowcaseCrownCost(wheat);
            Assert.IsTrue(g.BuyFromShowcase(wheat, 5));
            Assert.AreEqual((1000 - 5 * unit, 5 * unit, 5 * unit), (g.BossCopper, g.Copper, g.ShopIncomeToday));
        }

        [Test]
        public void TheSaveKeepsThePurseAndOlderSavesStartItEmptyWithTheTillWhole()
        {
            var data = SaveFormat.Capture(new Guild { Copper = 700, BossCopper = 35 });
            var r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data)));
            Assert.AreEqual((35, 700), (r.BossCopper, r.Copper));
            data.Version = 65;
            r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(data)));
            Assert.AreEqual((0, 700), (r.BossCopper, r.Copper));
        }
    }
}
