using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class InspectionTests
    {
        static Guild With(int people)
        {
            var g = new Guild();
            for (int i = 0; i < people; i++) g.Adventurers.Add(new Adventurer("N" + i));
            return g;
        }

        static InspectionMark Of(Guild g, InspectionArea area) => Inspection.Of(g).Single(m => m.Area == area);

        [Test]
        public void EveryAreaIsMarkedAndTalksInBothLanguagesWhateverTheGuildIsLike()
        {
            var guilds = new List<Guild> { With(0), With(1), With(10) };
            var rich = With(3); rich.Copper = 100000; rich.OverflowPressure = 100; rich.OverflowActive = true;
            guilds.Add(rich);
            foreach (var g in guilds)
            {
                var marks = Inspection.Of(g);
                CollectionAssert.AreEquivalent(Enum.GetValues(typeof(InspectionArea)), marks.Select(m => m.Area).ToList());
                foreach (var m in marks)
                {
                    Assert.IsTrue(m.Score >= 0 && m.Score <= 100, m.Area + " " + m.Score);
                    foreach (string t in new[] { m.SeenEs, m.SeenEn, m.NextEs, m.NextEn }) Assert.IsFalse(string.IsNullOrWhiteSpace(t), m.Area.ToString());
                    Assert.AreNotEqual(m.NextEs, m.NextEn);
                }
                Assert.IsTrue(Inspection.Overall(marks) >= 0);
            }
        }

        // The exam is taken by two or more of the same rank.
        [Test]
        public void NobodyIsSentAloneToAnExamForTwo()
        {
            var g = With(2);
            void Ready(Adventurer a)
            {
                while (!a.CanAscend && a.Level < 100) a.GainExperience(Adventurer.ExperienceToLevelUp(a.Level));
                Assert.IsTrue(a.CanAscend);
            }
            Ready(g.Adventurers[0]);
            StringAssert.Contains("le falta compañía", Of(g, InspectionArea.Training).NextEs);
            Ready(g.Adventurers[1]);
            StringAssert.Contains("ya pueden dar el examen", Of(g, InspectionArea.Training).NextEs);
        }

        [Test]
        public void HeNamesTheOneWhoIsWorstOff()
        {
            var g = With(3);
            foreach (var a in g.Adventurers) a.Happiness = 90;
            g.Adventurers[1].Happiness = 20;
            StringAssert.Contains(g.Adventurers[1].ShownName, Of(g, InspectionArea.People).NextEs);
        }

        [Test]
        public void HousesRaiseTheTownAndTheRichestTentIsNext()
        {
            var g = With(2);
            var a = g.Adventurers[0]; var b = g.Adventurers[1];
            int before = Of(g, InspectionArea.Town).Score;
            Assert.AreEqual(0, before);
            a.Copper = b.Copper = 1000000;
            Assert.IsTrue(Enumerable.Range(0, 60).Any(i => g.BuyPlot(a, i, 1)));
            int plot = Of(g, InspectionArea.Town).Score;
            g.HomeOf(a).Stage = HomeStage.Cottage;
            var town = Of(g, InspectionArea.Town);
            Assert.Less(before, plot);
            Assert.Less(plot, town.Score);
            StringAssert.Contains(b.ShownName, town.NextEs);
            b.Copper = 0;
            StringAssert.Contains(Currency.Format(g.PlotPrice), Of(g, InspectionArea.Town).NextEs);
        }

        [Test]
        public void TheHallAsksForWhatIsMissingAndEndsUpHappy()
        {
            var g = With(1);
            g.Copper = 1000000;
            int last = -1;
            StringAssert.Contains("gratis", Of(g, InspectionArea.Hall).NextEs);
            foreach (var b in new[] { Building.MissionBoard, Building.AppraisalCrystal, Building.Tavern, Building.MissionBoard })
            {
                int times = b == Building.MissionBoard ? 1 : 4;
                for (int i = 0; i < times; i++) g.Build(b);
                int now = Of(g, InspectionArea.Hall).Score;
                Assert.Greater(now, last, b.ToString());
                last = now;
            }
        }

        [Test]
        public void ADebtAndAHordeWeighAndAreSaidFirst()
        {
            var g = With(1);
            g.Copper = Inspection.GoodCushion;
            Assert.AreEqual(100, Of(g, InspectionArea.Coffers).Score);
            g.Debt = g.DebtPerLoan;
            var coffers = Of(g, InspectionArea.Coffers);
            Assert.Less(coffers.Score, 100);
            StringAssert.Contains(Currency.Format(g.Debt), coffers.NextEs);

            Assert.AreEqual(100, Of(g, InspectionArea.Crown).Score);
            g.OverflowPressure = DungeonOverflowTuning.MaxPressure;
            g.OverflowActive = true;
            Assert.AreEqual(0, Of(g, InspectionArea.Crown).Score);
            StringAssert.Contains("horda", Of(g, InspectionArea.Crown).NextEs);
        }

        [Test]
        public void HeComesOnceAWeekAndNeverOnTheFirstDay()
        {
            Assert.IsFalse(Inspection.VisitsOn(1));
            var days = Enumerable.Range(1, 29).Where(Inspection.VisitsOn).ToList();
            CollectionAssert.AreEqual(new[] { 8, 15, 22, 29 }, days);
        }

        [Test]
        public void HeOnlyLooks()
        {
            var g = With(4);
            string Now() => g.Copper + "/" + g.Reputation + "/" + g.OverflowPressure + "/" + string.Join(",", g.Adventurers.Select(a => a.Happiness + ":" + a.Copper + ":" + a.Level));
            string before = Now();
            Inspection.Of(g);
            Assert.AreEqual(before, Now());
        }
    }
}
