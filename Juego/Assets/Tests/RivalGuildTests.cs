using System.Linq;
using NUnit.Framework;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class RivalGuildTests
    {
        static readonly System.Func<Rank, bool, bool, string> Names = (r, d, n) => "Cripta de Valdeluz";

        static Guild Dawned(int seed = 5)
        {
            var g = new Guild { Seed = seed, Reputation = 100 };
            g.Advance(0, new Random(1), Names); // day 1: the rival is met
            g.RivalInbox.Clear();
            return g;
        }

        static Mission Stake(Guild g, RivalStake stake)
        {
            var m = g.Dungeon(Rank.F, 1, "Cripta de Valdeluz");
            m.Stake = stake;
            m.PostedDay = g.Day;
            g.Board.Add(m);
            return m;
        }

        [Test]
        public void RivalIsBornFromTheSeedWithItsOwnArms()
        {
            var ours = Crest.FromSeed(3);
            var a = RivalGuild.Create(11, 0, ours);
            var b = RivalGuild.Create(11, 0, ours);
            Assert.AreEqual(a.Name, b.Name);
            Assert.AreEqual(a.BossName, b.BossName);
            Assert.AreNotEqual(ours.Key(), a.Crest.Key());
            Assert.AreEqual(Guild.RivalStartReputation, a.Reputation);
            Assert.AreEqual(Rank.C, RivalGuild.Create(11, 500, ours).Rank, "an older save's rival starts level with our reputation");
        }

        static Guild WithADuelTomorrow(out Adventurer best, out Adventurer second)
        {
            var g = new Guild { Seed = 7, Day = 9, DayTime = 0, Copper = 1000, Rival = RivalGuild.Create(7, 20, null) };
            g.Adventurers.Add(best = new Adventurer("Bruna") { Level = 12 });
            g.Adventurers.Add(second = new Adventurer("Ciro") { Level = 4 });
            g.Rival.DuelDay = 10;
            g.Rival.TheirChampion = "Otro";
            g.Rival.NextChallengeDay = 99;
            g.SetSiteCount(4);
            g.Sites[0] = new GuildSiteState { SiteId = 0, Kind = GuildSiteKind.TrainingGround, Level = 1 }; // without one the rival sends no duel
            return g;
        }

        // The best one "at home": neither badly hurt in bed nor out on a contract.
        [TestCase(true)]
        [TestCase(false)]
        public void TheDuelIsNotFoughtByWhoeverIsInBedOrOut(bool hurt)
        {
            var g = WithADuelTomorrow(out var best, out var second);
            if (hurt) best.InjuredUntilDay = 15;
            else g.OutOn = a => a == best ? new Mission("Cueva", Rank.F, true, 100, 1) : null;
            g.Advance(Guild.DaySeconds, new Random(1), (r, d, n) => "Contrato");
            var duel = g.RivalInbox.Single(n => n.Duel && n.Kind is RivalNewsKind.ChallengeWon or RivalNewsKind.ChallengeLost);
            Assert.AreEqual(second.Name, duel.Champion);
        }

        [Test]
        public void TheRaceIsStillOnWhileOurGroupHasItsPaper()
        {
            var g = WithADuelTomorrow(out var best, out _);
            var race = new Mission("Cueva", Rank.F, true, 100, 1) { Stake = RivalStake.Race, PostedDay = 9 };
            g.Board.Add(race);
            Assert.IsTrue(g.Reserve(race));
            Assert.AreSame(race, g.ActiveRace, "a party is forming");
            g.ReleaseReserved(race);
            Assert.IsNull(g.ActiveRace);
            g.OutOn = a => a == best ? race : null;
            Assert.AreSame(race, g.ActiveRace, "on the road");
        }

        [Test]
        public void RivalRankFollowsOurThresholdsAndIsNeverTakenAway()
        {
            var r = RivalGuild.Create(1, 0, null);
            Assert.IsTrue(r.Earn(Guild.RankThresholds[(int)Rank.E] - r.Reputation));
            Assert.AreEqual(Rank.E, r.Rank);
            r.Earn(-1000);
            Assert.AreEqual(0, r.Reputation);
            Assert.AreEqual(Rank.E, r.Rank);
        }

        [Test]
        public void SpecialContractLeftOnTheBoardGoesToTheRival()
        {
            var g = Dawned();
            var m = Stake(g, RivalStake.CrownSpecial);
            int theirs = g.Rival.Reputation;
            g.Advance(Guild.DaySeconds, new Random(2), Names);
            Assert.IsFalse(g.Board.Contains(m));
            Assert.GreaterOrEqual(g.Rival.Reputation, theirs + Guild.SpecialContractReputation);
            Assert.IsTrue(g.Rival.Deeds.Any(d => d.Kind == RivalDeedKind.CrownContract && d.Name == m.Name));
            Assert.IsTrue(g.RivalInbox.Any(n => n.Kind == RivalNewsKind.CrownSpecialTaken && n.Mission == m.Name));
        }

        [Test]
        public void SpecialContractPaysExtraReputationOnSuccess()
        {
            var g = new Guild();
            var m = g.Dungeon(Rank.E, 1, "x");
            int plain = Guild.ReputationFor(m, MissionResult.Success);
            m.Stake = RivalStake.CrownSpecial;
            Assert.AreEqual(plain + Guild.SpecialContractReputation, Guild.ReputationFor(m, MissionResult.Success));
            Assert.AreEqual(Guild.FailureReputation, Guild.ReputationFor(m, MissionResult.Failure));
        }

        [Test]
        public void RaceLeftUnclearedIsLostAtItsLastDawn()
        {
            var g = Dawned();
            var race = Stake(g, RivalStake.Race);
            Assert.AreSame(race, g.ActiveRace);
            g.Advance(Guild.DaySeconds, new Random(2), Names);
            Assert.AreSame(race, g.ActiveRace, "a race lasts as long as a contract");
            g.RivalInbox.Clear();
            int ours = g.Reputation;
            var dawn = g.Advance(Guild.DaySeconds, new Random(3), Names);
            var lost = g.RivalInbox.Single(n => n.Kind == RivalNewsKind.ChallengeLost);
            Assert.AreEqual(race.Name, lost.Mission);
            Assert.IsFalse(g.Board.Contains(race));
            Assert.AreEqual(ours + dawn.Reputation + Guild.RivalChallengeLossReputation, g.Reputation);
        }

        [Test]
        public void TearingARaceForfeitsIt()
        {
            var g = Dawned();
            var race = Stake(g, RivalStake.Race);
            int ours = g.Reputation;
            Assert.IsTrue(g.TearContract(race));
            Assert.AreEqual(ours + Guild.TornContractReputation + Guild.RivalChallengeLossReputation, g.Reputation);
            Assert.IsTrue(g.RivalInbox.Any(n => n.Kind == RivalNewsKind.ChallengeLost));
            Assert.IsNull(g.ActiveRace);
        }

        [Test]
        public void DuelWithNobodyAtHomeIsLost()
        {
            var g = Dawned();
            g.Rival.DuelDay = g.Day + 1;
            g.Rival.TheirChampion = "Brena";
            g.Advance(Guild.DaySeconds, new Random(2), Names);
            var lost = g.RivalInbox.Single(n => n.Kind == RivalNewsKind.ChallengeLost);
            Assert.IsTrue(lost.Duel);
            Assert.IsNull(lost.Champion);
            Assert.AreEqual(0, g.Rival.DuelDay);
        }

        [Test]
        public void DuelOddsFollowTheLevelGapWithinBounds()
        {
            Assert.AreEqual(Guild.RivalDuelOdds, Guild.DuelOdds(10, 10), 1e-9);
            Assert.AreEqual(Guild.RivalDuelOdds + 2 * Guild.RivalDuelLevelStep, Guild.DuelOdds(12, 10), 1e-9);
            Assert.AreEqual(Guild.RivalDuelMaxOdds, Guild.DuelOdds(60, 1), 1e-9);
            Assert.AreEqual(Guild.RivalDuelMinOdds, Guild.DuelOdds(1, 60), 1e-9);
        }

        [Test]
        public void OverMonthsTheRivalClimbsAndSendsStakes()
        {
            var g = Dawned(seed: 77);
            int specials = 0, challenges = 0;
            for (int d = 0; d < 120; d++)
            {
                g.Advance(Guild.DaySeconds, new Random(d), Names);
                specials += g.RivalInbox.Count(n => n.Kind == RivalNewsKind.CrownSpecialOffered);
                challenges += g.RivalInbox.Count(n => n.Kind == RivalNewsKind.RaceChallenge || n.Kind == RivalNewsKind.DuelChallenge);
                g.RivalInbox.Clear();
            }
            Assert.GreaterOrEqual(g.Rival.Rank, Rank.D);
            Assert.Greater(specials, 3);
            Assert.Greater(challenges, 3);
            Assert.LessOrEqual(g.Rival.Deeds.Count, Guild.RivalMaxDeeds);
        }

        [Test]
        public void RivalAndStakesSurviveASave()
        {
            var g = Dawned();
            Stake(g, RivalStake.CrownSpecial);
            g.Rival.DuelDay = 9;
            g.Rival.Record(1, RivalDeedKind.Dungeon, Rank.F, "Cueva");
            var r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual(g.Rival.Name, r.Rival.Name);
            Assert.AreEqual(g.Rival.Reputation, r.Rival.Reputation);
            Assert.AreEqual(g.Rival.Crest.Key(), r.Rival.Crest.Key());
            Assert.AreEqual(9, r.Rival.DuelDay);
            Assert.AreEqual("Cueva", r.Rival.Deeds.Last().Name);
            Assert.AreEqual(1, r.Board.Count(m => m.Stake == RivalStake.CrownSpecial));
        }

        [Test]
        public void SaveFromBeforeTheRivalMeetsItAtTheNextDawn()
        {
            var g = SaveFormat.Restore(SaveFormat.Read("{\"Version\":70,\"Reputation\":200,\"Day\":4}"));
            Assert.IsNull(g.Rival);
            g.Advance(Guild.DaySeconds, new Random(1), Names);
            Assert.IsNotNull(g.Rival);
            Assert.GreaterOrEqual(g.Rival.Reputation, 200);
        }

        // The letter told a duel in the training ground the player had demolished the day before.
        [Test]
        public void WithNoTrainingGroundNobodyFightsInIt()
        {
            foreach (bool demolished in new[] { false, true })
            {
                var g = Dawned();
                g.Adventurers.Add(new Adventurer("Ana") { Class = AdventurerClass.Warrior });
                g.SetSiteCount(4);
                g.Sites[0] = new GuildSiteState { SiteId = 0, Kind = GuildSiteKind.TrainingGround, Level = 1 };
                g.Rival.DuelDay = g.Day + 1;
                g.Rival.TheirChampion = "Kenta";
                if (demolished) g.DemolishSite(0);
                g.Advance(Guild.DaySeconds, new Random(1), Names);
                Assert.AreEqual(demolished ? null : "Ana", g.RivalInbox.Single(n => n.Duel).Champion);
            }
        }
    }
}
