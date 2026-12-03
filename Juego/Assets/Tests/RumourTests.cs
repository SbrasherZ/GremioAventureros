using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Hall rumours: the guild's news (facts of the day, forgotten after GuildNews.TalkDays) and the rounds said about them.
    public class RumourTests
    {
        static NarrativeData RealData() =>
            NarrativeData.Parse(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "Resources", "Narrativa.json")));

        static GuildFact FactOf(NewsKind kind) => new GuildFact
        {
            Kind = kind, Day = 1,
            Slots = new Dictionary<string, string> { ["A"] = "Ivana", ["M"] = "La Cueva del Eco", ["X"] = "Espada de mitril", ["R"] = "los Halcones de Ceniza", ["P"] = "25", ["N"] = "20" },
        };

        [Test]
        public void FactsAreTalkedAboutForTwoDaysThenForgotten()
        {
            var news = new GuildNews();
            news.Add(3, NewsKind.Expired);
            Assert.AreEqual(1, news.Fresh(3 + GuildNews.TalkDays - 1).Count());
            Assert.AreEqual(0, news.Fresh(3 + GuildNews.TalkDays).Count());
            news.Dawn(3 + GuildNews.TalkDays, 0, 0.2);
            Assert.AreEqual(0, news.Facts.Count, "dawn forgets old facts");
        }

        [Test]
        public void DawnNotesExpiredContractsAndOnlyACommissionRise()
        {
            var news = new GuildNews();
            news.Dawn(1, 0, 0.20); // first look: nothing to compare with
            Assert.AreEqual(0, news.Facts.Count);
            news.Dawn(2, 2, 0.25);
            Assert.That(news.Facts.Select(f => f.Kind), Is.EquivalentTo(new[] { NewsKind.Expired, NewsKind.CommissionUp }));
            var rise = news.Facts.Single(f => f.Kind == NewsKind.CommissionUp);
            Assert.AreEqual("20", rise.Slots["N"]);
            Assert.AreEqual("25", rise.Slots["P"]);
            news.Dawn(3, 0, 0.20);
            Assert.IsFalse(news.Facts.Any(f => f.Day == 3), "a fall is not told");
        }

        [Test]
        public void PickTakesTheLeastToldNewestFact()
        {
            var news = new GuildNews();
            var old = news.Add(1, NewsKind.Expired);
            var recent = news.Add(1, NewsKind.NewPiece, ("X", "Fuente chica"));
            Assert.AreSame(recent, news.Pick(1));
            Assert.AreSame(old, news.Pick(1));
            Assert.AreSame(recent, news.Pick(1));
            Assert.IsNull(news.Pick(1 + GuildNews.TalkDays));
        }

        [Test]
        public void TheListKeepsOnlyTheLatestFacts()
        {
            var news = new GuildNews();
            for (int i = 0; i < GuildNews.MaxFacts + 3; i++) news.Add(1, NewsKind.Expired);
            Assert.AreEqual(GuildNews.MaxFacts, news.Facts.Count);
        }

        [Test]
        public void AMissionReportGivesRareFindsDeathsAndInjuries()
        {
            var news = new GuildNews();
            var ivana = new Adventurer("Ivana");
            var bruno = new Adventurer("Bruno");
            var outcome = new Outcome();
            outcome.Dead.Add(bruno);
            outcome.Injured.Add(ivana);
            var r = new MissionReport { Mission = new Mission("La Cueva del Eco", Rank.F, true, 400), Party = new[] { ivana, bruno }, Outcome = outcome };
            r.Found.Add((ivana, "Espada de mitril", Rarity.Rare, "Rara"));
            r.Found.Add((bruno, "Daga de hierro", Rarity.Common, "Común"));
            news.Hear(r, 4);
            Assert.That(news.Facts.Select(f => f.Kind), Is.EquivalentTo(new[] { NewsKind.RareLoot, NewsKind.Death, NewsKind.Injured }));
            Assert.AreEqual("Espada de mitril", news.Facts[0].Slots["X"]);
        }

        [Test]
        public void RivalNewsBecomeFactsWithTheirNameReadyForMidSentence()
        {
            var news = new GuildNews();
            news.Hear(new RivalNews { Kind = RivalNewsKind.CrownSpecialTaken, Mission = "Escoltar al recaudador" }, "Los Halcones de Ceniza", 5);
            news.Hear(new RivalNews { Kind = RivalNewsKind.CrownSpecialOffered, Mission = "Otro" }, "Los Halcones de Ceniza", 5); // the messenger's, not a rumour
            Assert.AreEqual(1, news.Facts.Count);
            Assert.AreEqual(NewsKind.RivalCrown, news.Facts[0].Kind);
            Assert.AreEqual("los Halcones de Ceniza", news.Facts[0].Slots["R"]);
        }

        [Test]
        public void TheTellerIsNeverTheLastOneAndRoundsHoldTwoToFour()
        {
            var rng = new Random(7);
            var near = new List<string> { "a", "b", "c", "d", "e", "f" };
            for (int i = 0; i < 200; i++)
            {
                var s = Rumours.PickSpeakers(near, "a", rng);
                Assert.AreNotEqual("a", s[0]);
                Assert.That(s.Count, Is.InRange(Rumours.MinSpeakers, Rumours.MaxSpeakers));
                Assert.AreEqual(s.Count, s.Distinct().Count());
            }
            Assert.AreEqual(1, Rumours.PickSpeakers(new List<string> { "b" }, "a", rng).Count, "someone alone near the Boss tells it alone");
            Assert.AreEqual(0, Rumours.PickSpeakers(new List<string> { "a" }, "a", rng).Count, "never the same teller twice in a row");
            for (int i = 0; i < 100; i++)
                Assert.That(Rumours.NextGap(rng), Is.InRange(Rumours.MinGapSeconds, Rumours.MaxGapSeconds));
        }

        [Test]
        public void EveryFactHasFullRoundsInTheRealData()
        {
            var narrator = new Narrator(RealData());
            var rng = new Random(3);
            var people = new IList<string>[] { new[] { "loner" }, new[] { "braggart" }, new[] { "doomsayer" }, new[] { "loyal", "greedy" } };
            foreach (NewsKind kind in Enum.GetValues(typeof(NewsKind)))
                for (int i = 0; i < 20; i++)
                {
                    var lines = Rumours.Round(narrator, FactOf(kind), people, rng);
                    Assert.AreEqual(people.Length, lines.Count, $"{kind}: every speaker gets a line");
                    Assert.AreEqual(lines.Count, lines.Distinct().Count(), $"{kind}: no line twice in a round");
                    Assert.IsFalse(lines.Any(l => l.Contains("{") || l.Contains("}")), $"{kind}: every slot filled");
                }
        }

        [Test]
        public void ARoundAnswersByTrait()
        {
            var narrator = new Narrator(RealData());
            var rng = new Random(1);
            var data = RealData();
            var braggart = data.Chatter.Where(c => c.Trait == "braggart" && c.Moment == "rumour_rivalcrown_reply").Select(c => Narrator.Fill(c.Text, FactOf(NewsKind.RivalCrown).Slots)).ToList();
            Assert.That(braggart, Has.Member("Si me mandaban a mí, ese contrato era nuestro."));
            int own = 0;
            for (int i = 0; i < 100; i++)
                if (braggart.Contains(Rumours.Round(narrator, FactOf(NewsKind.RivalCrown), new IList<string>[] { new string[0], new[] { "braggart" } }, rng)[1])) own++;
            Assert.Greater(own, 50, "a trait with lines for the fact answers with them most of the time");
        }
    }
}
