using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class GazetteTests
    {
        static GazetteData Data() => GazetteData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Gaceta.json")));

        static (Guild g, Gazette paper, Adventurer a, Adventurer b) Town()
        {
            var g = new Guild();
            var a = new Adventurer("Ana"); var b = new Adventurer("Bruno");
            g.Adventurers.Add(a); g.Adventurers.Add(b);
            var paper = new Gazette(Data());
            paper.Begin(g);
            return (g, paper, a, b);
        }

        static MissionReport Back(MissionResult result, params Adventurer[] party) =>
            new MissionReport { Mission = new Mission("Limpiar la cantera", Rank.F, false, 100), Party = party, Outcome = new Outcome { Result = result } };

        [Test]
        public void EveryKindOfNewsHasItsLinesAndEveryLineFillsUp()
        {
            var data = Data();
            Assert.GreaterOrEqual(data.Lines.Count, 40);
            var slots = new Dictionary<string, string> { ["A"] = "Ana", ["B"] = "Bruno", ["G"] = "Ana y Bruno", ["M"] = "la cantera", ["X"] = "un arco", ["K"] = "E" };
            foreach (GazetteKind kind in Enum.GetValues(typeof(GazetteKind)))
                Assert.IsTrue(data.Lines.Any(l => l.Kind == kind.ToString() && !l.Group), kind.ToString());
            foreach (var l in data.Lines)
                foreach (string t in new[] { l.TitleEs, l.TextEs, l.TitleEn, l.TextEn })
                {
                    string filled = Narrator.Fill(t, slots);
                    Assert.IsNotNull(filled, t);
                    StringAssert.DoesNotContain("{", filled);
                    Assert.LessOrEqual(filled.Length, 200, t);
                }
        }

        [Test]
        public void AQuietDayHasNoPaper()
        {
            var (_, paper, _, _) = Town();
            Assert.IsNull(paper.Print(1, new Random(1)));
            Assert.IsNull(paper.Last);
        }

        [Test]
        public void TheBiggestNewsIsOnTheFrontPage()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var (g, paper, a, b) = Town();
                paper.Hear(Back(MissionResult.Success, b));
                paper.Hear(Back(MissionResult.Failure, a));
                a.Rank = Rank.E;
                var c = new Adventurer("Caro"); g.Adventurers.Add(c);
                var issue = paper.Print(3, new Random(seed));
                Assert.AreEqual(GazetteKind.RankUp, issue.Front.Kind);
                Assert.AreSame(a, issue.Front.Who);
                Assert.AreEqual(Gazette.Briefs, issue.Briefs.Count);
                Assert.AreEqual((1, 1, 1, 3), (issue.Done, issue.Failed, issue.Arrived, issue.Day));
                Assert.AreEqual(GazetteKind.Advert, issue.Advert.Kind);
                CollectionAssert.AllItemsAreUnique(issue.Briefs.Select(x => x.Kind).ToList(), "different news before a second one of the same kind");
            }
        }

        [Test]
        public void TheSameNewsIsNotPrintedTwice()
        {
            var (_, paper, a, _) = Town();
            a.Rank = Rank.E;
            paper.Hear(Back(MissionResult.Success, a));
            Assert.IsNotNull(paper.Print(1, new Random(1)));
            Assert.IsNull(paper.Print(2, new Random(1)));
            Assert.AreEqual(1, paper.Last.Number, "the last issue can still be read");
        }

        [Test]
        public void ACoupleIsOnePieceOfNewsAndSoIsItsEnd()
        {
            var (g, paper, a, b) = Town();
            g.SetCouple(a, b);
            var issue = paper.Print(1, new Random(1));
            Assert.AreEqual(GazetteKind.Couple, issue.Front.Kind);
            Assert.AreEqual(0, issue.Briefs.Count);
            StringAssert.Contains("Ana", issue.Front.Title(false) + issue.Front.Text(false));
            StringAssert.Contains("Bruno", issue.Front.Title(false) + issue.Front.Text(false));
        }

        [Test]
        public void NobodyJokesAboutTheDead()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var (g, paper, a, b) = Town();
                var r = Back(MissionResult.Defeat, a, b);
                r.Outcome.Dead.Add(a);
                paper.Hear(r);
                g.Adventurers.Remove(a);
                b.Rank = Rank.E;
                var issue = paper.Print(1, new Random(seed));
                Assert.AreEqual(GazetteKind.Death, issue.Front.Kind);
                Assert.IsNull(issue.Advert);
                Assert.IsFalse(issue.Briefs.Any(x => x.Kind is GazetteKind.Left or GazetteKind.Failure), "told once, and not as a failure");
            }
        }

        [Test]
        public void ItOnlyLooks()
        {
            var (g, paper, a, _) = Town();
            string before = g.Copper + "/" + g.Reputation + "/" + a.Level + "/" + a.Memories.Entries.Count;
            paper.Hear(Back(MissionResult.Success, a));
            paper.Print(1, new Random(1));
            Assert.AreEqual(before, g.Copper + "/" + g.Reputation + "/" + a.Level + "/" + a.Memories.Entries.Count);
        }

        [Test]
        public void ALongSeasonDoesNotRepeatItselfEveryDay()
        {
            var (_, paper, a, b) = Town();
            var rng = new Random(5);
            var fronts = new List<string>();
            for (int day = 1; day <= 8; day++)
            {
                paper.Hear(Back(day % 2 == 0 ? MissionResult.Success : MissionResult.Failure, a));
                fronts.Add(paper.Print(day, rng).Front.TitleEs);
            }
            Assert.GreaterOrEqual(fronts.Distinct().Count(), 6);
        }

        // After an outing in person the guild is read again from its save: other objects, the same people.
        [Test]
        public void ThePaperGoesOnWithTheSameGuildReadAgain()
        {
            var (g, paper, a, b) = Town();
            paper.Hear(Back(MissionResult.Success, a));
            Assert.AreEqual(1, paper.Print(1, new Random(1)).Number);
            paper.Hear(Back(MissionResult.Failure, b));

            var (again, _, a2, b2) = Town();
            again.Seed = g.Seed;
            paper.Follow(again);
            Assert.AreSame(again, paper.Of);
            Assert.AreEqual(1, paper.Last.Number, "yesterday's paper is still there to read");
            Assert.AreSame(a2, paper.Last.Front.Who);
            again.SetCouple(a2, b2);
            var next = paper.Print(2, new Random(1));
            Assert.AreEqual(2, next.Number);
            Assert.AreEqual(1, next.Failed, "what was heard before leaving is told");
            Assert.AreEqual(0, next.Arrived, "nobody is a newcomer");
            Assert.AreEqual(GazetteKind.Couple, next.Front.Kind);
            Assert.IsFalse(next.Briefs.Append(next.Front).Any(x => x.Kind == GazetteKind.Left || x.Kind == GazetteKind.Newcomer));

            var other = new Guild { Seed = g.Seed + 1 };
            paper.Follow(other);
            Assert.IsNull(paper.Last, "another guild has its own paper");
        }

        [Test]
        public void TheBossInPersonIsToldByName()
        {
            var (_, paper, a, _) = Town();
            paper.Hear(Back(MissionResult.Success), "Tadeo");
            var alone = paper.Print(1, new Random(1));
            Assert.AreEqual(1, alone.Done);
            StringAssert.Contains("Tadeo", alone.Front.TitleEs + alone.Front.TextEs);
            Assert.IsNull(alone.Front.Who);

            paper.Hear(Back(MissionResult.Success, a), "Tadeo");
            var led = paper.Print(2, new Random(1)).Front;
            StringAssert.Contains("Tadeo y Ana", led.TextEs);
        }

        // On a stream a name that was taken down cannot come back at dawn on the front page.
        [Test]
        public void ANameTakenDownIsInNoPage()
        {
            var (g, paper, a, b) = Town();
            paper.Hear(Back(MissionResult.Success, a, b));
            paper.Print(1, new Random(1));
            paper.Hear(Back(MissionResult.Success, a));
            paper.Hear(Back(MissionResult.Success, b, a));
            g.Adventurers.Remove(a);
            paper.ScrubName("Ana", null, "alguien");
            bool Named(GazetteIssue i) => i.Briefs.Append(i.Front).Any(x => new[] { x.TitleEs, x.TextEs, x.TitleEn, x.TextEn }.Any(t => t.Contains("Ana")) || x.Who == a);
            Assert.IsFalse(Named(paper.Last), "yesterday's");
            var next = paper.Print(2, new Random(1));
            Assert.IsFalse(Named(next), "tomorrow's");
            Assert.IsFalse(next.Briefs.Append(next.Front).Any(x => x.Kind == GazetteKind.Left), "no farewell");
        }
    }
}
