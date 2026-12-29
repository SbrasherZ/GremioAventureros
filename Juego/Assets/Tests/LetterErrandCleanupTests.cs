using System.Linq;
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

        static ErrandLibrary Library() => ErrandLibrary.Parse(System.IO.Directory
            .GetFiles(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources", "Encargos"), "*.json").Select(System.IO.File.ReadAllText));

        static Guild RealGuild() => new Guild
        {
            Day = 6, Copper = 50000, Seed = 77, Errands = Library(),
            Story = NarrativeData.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources", "Narrativa.json"))),
        };

        static void Deliver(Guild g, Mission m, ErrandResult result, double progress) =>
            typeof(Guild).GetMethod("DeliverCustomBringToStock", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(g, new object[] { m, result, progress, null });

        // A stone letter answered with "wood and stone for a house" brought the client's number of logs. (Leather has no errand of its own.)
        [Test]
        public void WhateverALetterAsksForItsErrandBringsAndItCanBeDelivered()
        {
            foreach (var id in LetterTuning.Requestable)
            {
                var templates = CustomErrandCatalog.DeliveryTemplatesFor(id);
                foreach (var template in templates)
                {
                    var g = RealGuild();
                    if (g.Story.FindResource(id) == null) continue; // no letter asks for it either
                    const int asked = 14;
                    var letter = new Letter { Id = 1, Kind = LetterKind.Request, State = LetterState.Accepted, ResourceId = id, Count = asked, Offer = LetterTuning.ComputeOffer(asked, g.Story.FindResource(id).Price), DueDay = 12 };
                    g.Letters.Add(letter);
                    var rank = CustomErrandCatalog.CustomTemplatesFor(g.Errands, Rank.F).Any(t => t.Id == template) ? Rank.F : Rank.E;
                    if (rank == Rank.E) g.Adventurers.Add(new Adventurer("Noe", Rank.E));
                    var m = g.PostLetterErrand(1, template, rank, CustomErrandTuning.MinRewardFor(rank));
                    Assert.IsNotNull(m, $"{id}, {template}: {g.PostLetterErrandBlocker(1, template, rank, CustomErrandTuning.MinRewardFor(rank))}");
                    g.Board.Remove(m);
                    Deliver(g, m, ErrandResult.Completed, 1.0);
                    Assert.IsNull(g.FulfillLetterBlocker(1), $"{id}, {template}: {g.Stored(id)} of {asked}");
                }
            }
        }

        // It came back with half: the letter said "Publicada" until it expired, and could be neither delivered nor posted again.
        [Test]
        public void ALetterWhoseErrandBroughtTooLittleCanBePostedAgain()
        {
            var g = RealGuild();
            var letter = new Letter { Id = 1, Kind = LetterKind.Request, State = LetterState.Accepted, ResourceId = Guild.StoneId, Count = 14, Offer = LetterTuning.ComputeOffer(14, 15), DueDay = 12 };
            g.Letters.Add(letter);
            var m = g.PostLetterErrand(1, ErrandBoardTuning.StoneGatherTemplateId, Rank.F, CustomErrandTuning.MinRewardFor(Rank.F));
            g.Board.Remove(m);
            Deliver(g, m, ErrandResult.Partial, 0.5);
            Assert.AreEqual((7, LetterState.Accepted), (g.Stored(Guild.StoneId), letter.State));
            Assert.IsNull(g.PostLetterErrandBlocker(1, ErrandBoardTuning.StoneGatherTemplateId, Rank.F, CustomErrandTuning.MinRewardFor(Rank.F)));
        }

        [Test]
        public void NobodyAnswersANoteFromTheGrave()
        {
            var g = RealGuild();
            var a = new Adventurer("Noe", Rank.F) { Met = true };
            g.Adventurers.Add(a);
            g.Adventurers.Add(new Adventurer("Ivo", Rank.F));
            Assert.IsNull(g.SendNote(a, LetterTuning.NoteKindOfferErrand));
            g.Bury(a);
            g.DayTime = Guild.DaySeconds - 1;
            g.Advance(5, new System.Random(1), (r, d, n) => "x");
            Assert.IsFalse(g.Letters.Exists(l => l.Kind == LetterKind.Reply));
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
