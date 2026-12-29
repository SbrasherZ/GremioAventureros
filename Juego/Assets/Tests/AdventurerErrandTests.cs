using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class AdventurerErrandTests
    {
        static Adventurer Member(string n) { var a = new Adventurer(n) { Class = AdventurerClass.Warrior }; Guild.GiveStarterKit(a, new Random(n.Length)); return a; }
        static Guild Mine(out Adventurer me)
        {
            var g = new Guild();
            me = Member("Yo"); me.ViewerId = Guild.PlayerViewerId;
            g.Adventurers.Add(me);
            return g;
        }

        // The board offers up to 3 companions, and the player is one more in the same list: it threw, and nobody was paid.
        [Test]
        public void AnErrandWithTheThreeCompanionsTheBoardOffersIsPaid()
        {
            var g = Mine(out var me);
            var party = new List<Adventurer> { me };
            foreach (var n in new[] { "Ana", "Beto", "Caro" }) { var a = Member(n); g.Adventurers.Add(a); party.Add(a); }
            var m = new Mission("Encargo", Rank.F, false, 100);
            Assert.AreEqual(4, 1 + OutingTuning.PartySize);
int before = party.Sum(a => a.Copper) + g.Copper;
            var o = g.SettleErrand(party, m, new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1 }, new List<Adventurer>(), null, null, new Random(1), 0, bossInPerson: true);
            Assert.AreEqual(MissionResult.Success, o.Result);
            Assert.Greater(party.Sum(a => a.Copper) + g.Copper, before);
            party.Add(Member("Dora"));
            Assert.Throws<ArgumentException>(() => g.SettleErrand(party, m, new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1 }, new List<Adventurer>(), null, null, new Random(1), 0, bossInPerson: true));
        }
    }
}
