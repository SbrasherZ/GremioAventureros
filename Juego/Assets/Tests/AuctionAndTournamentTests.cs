using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public sealed class AuctionAndTournamentTests
    {
        static Weapon Sword(Guild g)
        {
            var w = WeaponGenerator.Generate(WeaponFamily.Sword, 11, 22, Rarity.Rare);
            w.AppraisedValue = 200;
            g.Storage.Add(w);
            return w;
        }

        static Adventurer Bidder(Guild g, string name, int copper, string viewerId = null, AdventurerClass c = AdventurerClass.Warrior)
        {
            var a = new Adventurer(name, Rank.E) { Class = c, Copper = copper, ViewerId = viewerId };
            g.Adventurers.Add(a);
            return a;
        }

        [Test]
        public void AuctionWinnerPaysAndCarriesTheWeapon()
        {
            var g = new Guild { Copper = 0 };
            var w = Sword(g);
            var alice = Bidder(g, "Alice", 500);
            var bob = Bidder(g, "Bob", 500, "bob-id");

            var session = new GuildAuctionSession(w, 200, 3f);
            Assert.AreEqual(BidResult.TooLow, session.TryPlaceBid(g, alice, 150));
            Assert.AreEqual(BidResult.Accepted, session.TryPlaceBid(g, alice, 200));
            Assert.GreaterOrEqual(session.TimeLeft, 5f, "Snipe protection must extend timer to at least 5s.");
            Assert.AreEqual(BidResult.AlreadyLeading, session.TryPlaceBid(g, alice, 300));
            Assert.AreEqual(BidResult.TooLow, session.TryPlaceBid(g, bob, 205));
            Assert.AreEqual(BidResult.Accepted, session.TryPlaceBid(g, bob, 220));
            Assert.IsTrue(g.Storage.Contains(w), "The weapon stays in storage until the hammer falls.");

            Assert.IsTrue(session.Finish(g, new Random(1)));
            Assert.IsFalse(session.Finish(g, new Random(1)), "An auction pays only once.");
            Assert.AreEqual(280, bob.Copper);
            Assert.AreEqual(500, alice.Copper);
            Assert.AreEqual(220, g.Copper + g.SaleTaxToday, "The till gets the bid minus the Crown's tax, nothing more.");
            Assert.IsFalse(g.Storage.Contains(w));
            Assert.IsTrue(bob.MainHand == w || bob.OffHand == w);
        }

        [Test]
        public void AuctionRejectsBidsNobodyCanHonour()
        {
            var g = new Guild { Copper = 7 };
            var w = Sword(g);
            var rich = Bidder(g, "Rica", 5000, "rica-id");
            var mage = Bidder(g, "Maga", 5000, "maga-id", AdventurerClass.Sorcerer);
            var stranger = new Adventurer("Nadie", Rank.E) { Class = AdventurerClass.Warrior, Copper = 5000 };
            var session = new GuildAuctionSession(w, 200);

            Assert.AreEqual(BidResult.CannotPay, session.TryPlaceBid(g, rich, 2000000000));
            Assert.AreEqual(BidResult.CannotPay, session.TryPlaceBid(g, rich, int.MaxValue));
            Assert.AreEqual(BidResult.NotUseful, session.TryPlaceBid(g, mage, 200));
            Assert.AreEqual(BidResult.Closed, session.TryPlaceBid(g, stranger, 200));
            Assert.AreEqual(BidResult.Closed, session.TryPlaceBid(g, null, 200));
            Assert.IsFalse(session.Finish(g, new Random(1)));
            Assert.AreEqual(7, g.Copper);
            Assert.IsTrue(g.Storage.Contains(w));
        }

        [TestCase("spent")]
        [TestCase("withdrawn")]
        [TestCase("gone")]
        public void AuctionIsVoidWhenTheSaleCannotClose(string why)
        {
            var g = new Guild { Copper = 0 };
            var w = Sword(g);
            var a = Bidder(g, "Alice", 500);
            var session = new GuildAuctionSession(w, 200);
            Assert.AreEqual(BidResult.Accepted, session.TryPlaceBid(g, a, 200));
            if (why == "spent") a.Copper = 199;
            if (why == "withdrawn") g.Storage.Remove(w);
            if (why == "gone") g.Adventurers.Remove(a);
            int coins = a.Copper;

            Assert.IsFalse(session.Finish(g, new Random(1)));
            Assert.AreEqual(0, g.Copper);
            Assert.AreEqual(coins, a.Copper);
            Assert.AreEqual(why != "withdrawn", g.Storage.Contains(w));
            Assert.IsFalse(a.MainHand == w || a.OffHand == w);
        }

        [Test]
        public void UnappraisedMagicWeaponsAreNotAuctioned()
        {
            var g = new Guild();
            var w = Sword(g);
            w.AppraisedValue = null;
            Assert.IsFalse(new GuildAuctionSession(w, 200).IsActive);
        }

        [Test]
        public void OnlyNpcsWithEnoughCoinsBidOnTheirOwn()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var g = new Guild { Copper = 0 };
                var w = Sword(g);
                Bidder(g, "Pobre", 0);
                Bidder(g, "Espectador", 100000, "viewer-id");
                var rich = Bidder(g, "Rico", 100000);
                var session = new GuildAuctionSession(w, 200);
                var rng = new Random(seed);
                while (!session.Tick(0.5f, g, rng)) { }
                Assert.IsTrue(session.Leader == null || session.Leader == rich, $"seed {seed}: {session.HighestBidder}");
            }
        }

        [Test]
        public void TournamentRunsFourAndEightFighterBracketsToChampion()
        {
            var g = new Guild { Reputation = 0, Copper = 1000 };
            var entrants = new List<Adventurer>();
            for (int i = 0; i < 8; i++)
                entrants.Add(new Adventurer($"Hero{i}", Rank.E) { Level = i + 1 });

            g.Reputation = 40;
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

            Assert.AreEqual(300, bracket.AwardChampion(g));
            Assert.AreEqual(0, bracket.AwardChampion(g), "one purse per tournament");
            Assert.AreEqual(40 + GuildTournamentBracket.Reputation, g.Reputation);
            Assert.AreEqual(Rank.E, g.Rank, "50 reputation crosses the first threshold at once, without waiting for a load");
            Assert.AreEqual(700, g.Copper, "the guild pays the purse");
            Assert.AreEqual(300, bracket.Champion.Copper);
        }

        [Test]
        public void TournamentsWaitForTheirDayEvenAfterALoad()
        {
            var g = new Guild { Day = 3, Copper = 10000 };
            for (int i = 0; i < 4; i++) g.Adventurers.Add(new Adventurer($"Hero{i}"));
            var rng = new Random(1);
            int held = 0;
            for (int day = 3; day < 3 + 28; day++)
                for (int click = 0; click < 20; click++)
                {
                    g.Day = day;
                    if (!GuildTournamentBracket.CanHold(g)) continue;
                    var b = new GuildTournamentBracket(g.Adventurers);
                    while (!b.IsFinished) b.SimulateNextMatch(rng);
                    b.AwardChampion(g);
                    held++;
                    g = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
                }
            Assert.AreEqual(4, held, "one a week");
            Assert.AreEqual(Rank.E, g.Rank, "120 reputation: the rank rises with it");
            Assert.AreEqual(10000 - 4 * GuildTournamentBracket.DefaultPrize, g.Copper);
            g.Day = 100;
            g.Copper = 0;
            Assert.IsFalse(GuildTournamentBracket.CanHold(g), "no purse, no tournament");
        }

        // Somebody inside a dungeon led the bids, paid, and the weapon left the storage for their hands.
        [Test]
        public void NobodyBidsFromInsideADungeon()
        {
            foreach (bool away in new[] { false, true })
            {
                var g = new Guild();
                var a = new Adventurer("Ana") { Class = AdventurerClass.Warrior, Copper = 100000 };
                g.Adventurers.Add(a);
                if (away) g.OutOn = _ => new Mission("La Cripta", Rank.F, true, 100);
                var session = new GuildAuctionSession(Sword(g), 100);
                var rng = new Random(2);
                while (!session.Tick(0.5f, g, rng)) { }
                Assert.AreEqual(away ? null : a, session.Leader);
            }
        }
    }
}
