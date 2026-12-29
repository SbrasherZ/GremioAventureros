using System.Reflection;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // A request letter answered by a custom errand: the escrow is never lost nor paid twice.
    public class LetterErrandCleanupTests
    {
        const int Escrow = 40, Offer = 30, Units = 5;

        static (Guild g, Letter letter, Mission m) Posted()
        {
            var g = new Guild { Day = 3 };
            var m = new Mission("Leña", Rank.F, false, Escrow) { Custom = true, MissionId = 9, LetterId = 4, Escrow = Escrow };
            var letter = new Letter
            {
                Id = 4, Kind = LetterKind.Request, State = LetterState.Posted, ResourceId = Guild.WoodId, Count = Units,
                Offer = Offer, DueDay = 5, MissionLink = m.MissionId,
            };
            g.Letters.Add(letter);
            g.Stock[Guild.WoodId] = Units;
            return (g, letter, m);
        }

        static AwayParty SendAway(Guild g, Mission m, Adventurer a)
        {
            g.Adventurers.Add(a);
            var p = new AwayParty { Mission = m, RemainingSeconds = 60 };
            p.Members.Add(a);
            g.Away.Add(p);
            return p;
        }

        // Author, 2026-12-08: a personal errand that fails refunds its escrow and its letter goes back to Accepted.
        [Test]
        public void AFailedErrandRefundsTheEscrowAndTheLetterGoesBackToAccepted()
        {
            var (g, letter, m) = Posted();
            var a = new Adventurer("Noe", Rank.F);
            SendAway(g, m, a);
            var o = g.SettleErrand(new[] { a }, m, new ErrandOutcome { Result = ErrandResult.Failed }, null, null, new System.Random(5));
            Assert.AreEqual(MissionResult.Failure, o.Result);
            Assert.AreEqual(Escrow, g.Copper);
            Assert.AreEqual(0, m.Escrow);
            Assert.AreEqual(LetterState.Accepted, letter.State);
            Assert.AreEqual(0, letter.MissionLink);
        }

        // A personal errand of another biome (a cave) is played in person as a plain outing: losing it refunds the escrow too.
        [Test]
        public void ALostOutingOnAPersonalErrandRefundsTheEscrowAndTheLetterGoesBackToAccepted()
        {
            var (g, letter, m) = Posted();
            var a = new Adventurer("Noe", Rank.F);
            var b = new Adventurer("Ivo", Rank.F);
            g.Adventurers.Add(a);
            g.Adventurers.Add(b);
            var o = g.SettleOuting(new Outing(m, new[] { a, b }, 1), won: false, new Adventurer[0], new System.Random(5), bossInPerson: true);
            Assert.AreEqual(MissionResult.Failure, o.Result);
            Assert.AreEqual(Escrow, g.Copper);
            Assert.AreEqual(0, m.Escrow);
            Assert.AreEqual(LetterState.Accepted, letter.State);
        }

        [Test]
        public void FulfillingAPostedLetterTakesItsErrandOffTheBoardAndRefundsTheEscrow()
        {
            var (g, letter, m) = Posted();
            g.Board.Add(m);
            Assert.IsTrue(g.FulfillLetter(letter.Id));
            Assert.IsFalse(g.Board.Contains(m));
            Assert.AreEqual(Escrow + Offer, g.Copper);
            Assert.AreEqual(LetterState.Filled, letter.State);
        }

        [Test]
        public void FulfillingIsRefusedWhileThePostedErrandIsAway()
        {
            var (g, letter, m) = Posted();
            SendAway(g, m, new Adventurer("Ana", Rank.F));
            Assert.IsNotNull(g.FulfillLetterBlocker(letter.Id));
            Assert.IsFalse(g.FulfillLetter(letter.Id));
            Assert.AreEqual(Units, g.Stock[Guild.WoodId]);
            Assert.AreEqual(LetterState.Posted, letter.State);
        }

        [Test]
        public void AnOverdueLetterExpiresEvenWhileItsErrandIsAway()
        {
            // DECISIONES 2026-12-07 («Pasada de limpieza», rule 2): it expires on time; the away party keeps its escrow.
            var (g, letter, m) = Posted();
            var party = SendAway(g, m, new Adventurer("Ana", Rank.F));
            g.Day = letter.DueDay + 1;
            var expire = typeof(Guild).GetMethod("ExpireLetters", BindingFlags.Instance | BindingFlags.NonPublic);
            expire.Invoke(g, null);
            Assert.AreEqual(LetterState.Expired, letter.State);
            Assert.Contains(party, g.Away, "the party is still out");
        }

        [Test]
        public void TheLastMemberLeavingOrDyingRefundsTheEscrowAndFreesTheLetter()
        {
            foreach (bool dies in new[] { false, true })
            {
                var (g, letter, m) = Posted();
                var a = new Adventurer("Ana", Rank.F);
                SendAway(g, m, a);
                if (dies) g.Bury(a);
                else Assert.IsTrue(g.Depart(a));
                Assert.IsEmpty(g.Away, dies ? "Bury" : "Depart");
                Assert.AreEqual(Escrow, g.Copper);
                Assert.AreEqual(LetterState.Accepted, letter.State);
                Assert.AreEqual(0, letter.MissionLink);
            }
        }

        // The letter ran out while somebody had its errand at the counter; turned down, the paper went back for nobody, escrow held.
        [Test]
        public void AnErrandWhoseLetterRanOutLeavesTheBoardAtTheNextDawn()
        {
            var (g, letter, m) = Posted();
            g.Reserved.Add(m);
            g.Day = letter.DueDay + 1;
            var expire = typeof(Guild).GetMethod("ExpireLetters", BindingFlags.Instance | BindingFlags.NonPublic);
            expire.Invoke(g, null);
            Assert.AreEqual(LetterState.Expired, letter.State);
            g.Reserved.Remove(m);
            g.Board.Add(m);
            g.Day++;
            expire.Invoke(g, null);
            Assert.IsEmpty(g.Board);
            Assert.AreEqual(Escrow, g.Copper);
        }

        [Test]
        public void CancellingTheErrandFreesItsLetter()
        {
            var (g, letter, m) = Posted();
            g.Board.Add(m);
            Assert.IsTrue(g.CancelCustomErrand(m));
            Assert.AreEqual((LetterState.Accepted, 0, Escrow), (letter.State, letter.MissionLink, g.Copper));
        }
    }
}
