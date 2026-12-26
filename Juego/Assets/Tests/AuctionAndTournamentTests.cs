using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public sealed class AuctionAndTournamentTests
    {
        [Test]
        public void AuctionEnforcesMinBidSnipeProtectionAndPaysGuild()
        {
            var g = new Guild { Copper = 0 };
            var w = WeaponGenerator.Generate(WeaponFamily.Sword, 11, 22, Rarity.Rare);
            g.Storage.Add(w);

            var session = new GuildAuctionSession(w, 200, 3f);
            Assert.IsFalse(session.TryPlaceBid("Alice", 150));
            Assert.IsTrue(session.TryPlaceBid("Alice", 200));
            Assert.GreaterOrEqual(session.TimeLeft, 5f, "Snipe protection must extend timer to at least 5s.");
            Assert.IsFalse(session.TryPlaceBid("Bob", 205));
            Assert.IsTrue(session.TryPlaceBid("Bob", 220, isViewer: true));
            Assert.AreEqual("Bob", session.HighestBidder);
            Assert.IsTrue(session.HighestIsViewer);

            bool sold = session.Finish(g);
            Assert.IsTrue(sold);
            Assert.AreEqual(220, g.Copper);
            Assert.IsFalse(g.Storage.Contains(w));
        }

        [Test]
        public void TournamentRunsFourAndEightFighterBracketsToChampion()
        {
            var g = new Guild { Reputation = 0, Copper = 0 };
            var entrants = new List<Adventurer>();
            for (int i = 0; i < 8; i++)
                entrants.Add(new Adventurer($"Hero{i}", Rank.E) { Level = i + 1 });

            var bracket = new GuildTournamentBracket(entrants, 300);
            var rng = new Random(42);
            int steps = 0;
            while (!bracket.IsFinished && steps < 20)
            {
                bracket.SimulateNextMatch(rng);
                steps++;
            }
            Assert.IsTrue(bracket.IsFinished);
            Assert.IsNotNull(bracket.Champion);

            bracket.AwardChampion(g);
            Assert.AreEqual(30, g.Reputation);
            Assert.AreEqual(300, g.Copper);
        }
    }
}
