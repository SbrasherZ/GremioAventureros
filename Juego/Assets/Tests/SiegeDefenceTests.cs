using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class SiegeDefenceTests
    {
        static Guild With(params string[] names)
        {
            var g = new Guild { Day = 20 };
            foreach (var n in names) g.Adventurers.Add(new Adventurer(n) { Class = AdventurerClass.Warrior });
            return g;
        }

        static Adventurer Of(Guild g, string name) => g.Adventurers.Find(a => a.Name == name);

        static AwayParty Away(Guild g, Mission m, params string[] names)
        {
            var party = new AwayParty { Mission = m, RemainingSeconds = 300 };
            party.Members.AddRange(names.Select(n => Of(g, n)));
            g.Away.Add(party);
            return party;
        }

        static SiegeSession After(Guild g, params string[] fallen)
        {
            var s = SiegeSession.Create(g, 1);
            s.Fallen.UnionWith(fallen);
            return s;
        }

        [Test]
        public void EveryoneFitAtTheGuildDefendsHoweverMany()
        {
            var g = With(Enumerable.Range(0, 25).Select(i => $"A{i}").ToArray());
            Assert.AreEqual(25, SiegeSession.Create(g, 1).Defenders.Count);
        }

        [Test]
        public void TheHurtTheClasslessThePlayerAndThoseOutsideDoNot()
        {
            var g = With("Fit", "Hurt", "New", "Me", "Out", "Viewer");
            Of(g, "Hurt").InjuredUntilDay = g.Day + 1;
            Of(g, "New").ClassPending = true;
            Of(g, "Me").ViewerId = Guild.PlayerViewerId;
            Of(g, "Viewer").ViewerId = "7";
            Away(g, new Mission("Cueva", Rank.F, true, 100), "Out");
            var s = SiegeSession.Create(g, 1, g.Away);
            CollectionAssert.AreEqual(new[] { "Fit", "Viewer" }, s.Defenders.Select(a => a.Name));
        }

        [Test]
        public void TheFallenAreHurtAndStayInBedUntilHealed([Values] bool hardcore)
        {
            var g = With("Down", "Up");
            g.Hardcore = hardcore;
            foreach (var a in g.Adventurers) { a.Bread = 1; a.Water = 1; }
            var hurt = SiegeDefenceRules.LayUp(g, new HashSet<string> { "Down" });
            CollectionAssert.AreEqual(new[] { Of(g, "Down") }, hurt);
            Assert.AreEqual(2, g.Adventurers.Count, "nobody dies");
            Assert.IsTrue(g.KeepsToBed(Of(g, "Down")));
            Assert.IsFalse(g.KeepsToBed(Of(g, "Up")));
            g.Day += Guild.InjuryDays;
            Assert.IsFalse(g.KeepsToBed(Of(g, "Down")), "healed");
        }

        [Test]
        public void ThePatientGetsUpOnlyForWhatIsMissing()
        {
            var g = With("Down");
            var a = Of(g, "Down");
            SiegeDefenceRules.LayUp(g, new HashSet<string> { "Down" });
            a.Bread = a.Water = 0;
            Assert.IsTrue(g.KeepsToBed(a), "not hungry yet");
            a.Hunger = NeedsTuning.EatBelow - 1;
            Assert.IsFalse(g.KeepsToBed(a));
            a.Bread = 1;
            Assert.IsTrue(g.KeepsToBed(a));
            a.Thirst = NeedsTuning.DrinkBelow - 1;
            Assert.IsFalse(g.KeepsToBed(a));
        }

        [Test]
        public void AGroupLeavesWithoutItsFallenWhenEnoughAreLeft()
        {
            var g = With("A", "B", "C");
            var party = Away(g, new Mission("Cueva", Rank.F, true, 100) { MinPartyOverride = 2 }, "A", "B", "C");
            Assert.IsEmpty(SiegeDefenceRules.ResumeAway(g, After(g, "B")));
            CollectionAssert.AreEqual(new[] { Of(g, "A"), Of(g, "C") }, party.Members);
            Assert.AreEqual(300, party.RemainingSeconds, "it was on hold");
            Assert.IsEmpty(g.Board);
        }

        [Test]
        public void AGroupLeftShortGivesItsContractBackOnce()
        {
            var g = With("A", "B", "C");
            var m = new Mission("Cueva", Rank.F, true, 100) { MinPartyOverride = 2 };
            Away(g, m, "A", "B");
            var other = Away(g, new Mission("Otra", Rank.F, true, 100), "C");
            CollectionAssert.AreEqual(new[] { m }, SiegeDefenceRules.ResumeAway(g, After(g, "A")));
            CollectionAssert.AreEqual(new[] { m }, g.Board);
            CollectionAssert.AreEqual(new[] { other }, g.Away);
        }

        [Test]
        public void APersonalTripIsJustDropped()
        {
            var g = With("A");
            Away(g, new Mission("Bosque", Rank.F, false, 0) { Personal = true }, "A");
            Assert.IsEmpty(SiegeDefenceRules.ResumeAway(g, After(g, "A")));
            Assert.IsEmpty(g.Board);
            Assert.IsEmpty(g.Away);
        }

        [Test]
        public void WithNobodyDownNothingChanges()
        {
            var g = With("A");
            Away(g, new Mission("Cueva", Rank.F, true, 100), "A");
            Assert.IsEmpty(SiegeDefenceRules.ResumeAway(g, null));
            Assert.IsEmpty(SiegeDefenceRules.ResumeAway(g, After(g)));
            Assert.AreEqual(1, g.Away.Count);
            Assert.IsEmpty(SiegeDefenceRules.LayUp(g, null));
        }

        [Test]
        public void WhoeverComesBackDuringTheSiegeJoinsItOnce()
        {
            var g = With("Home", "Soon", "Hurt", "Late");
            Away(g, new Mission("Corta", Rank.F, true, 100), "Soon", "Hurt").RemainingSeconds = 60;
            Away(g, new Mission("Larga", Rank.F, true, 100), "Late").RemainingSeconds = 500;
            Of(g, "Hurt").InjuredUntilDay = g.Day + 1;
            var s = SiegeSession.Create(g, 1, g.Away);
            CollectionAssert.AreEqual(new[] { "Home" }, s.Defenders.Select(a => a.Name));
            var back = new List<string>();
            for (int i = 0; i < 100; i++)
            {
                var now = s.Tick(g, 1).ConvertAll(a => a.Name);
                if (now.Count > 0) Assert.AreEqual(60, s.Seconds, 0.001);
                back.AddRange(now);
            }
            CollectionAssert.AreEqual(new[] { "Soon" }, back);
        }

        [Test]
        public void TimeRunsForThoseOutsideAndStopsForThoseLeaving()
        {
            var g = With("Out", "Back", "Leaving");
            var long_ = Away(g, new Mission("Larga", Rank.F, true, 100), "Out");
            var short_ = Away(g, new Mission("Corta", Rank.F, true, 100), "Back");
            var held = Away(g, new Mission("Por salir", Rank.F, true, 100), "Leaving");
            short_.RemainingSeconds = 50;
            var s = SiegeSession.Create(g, 1, g.Away, new HashSet<Adventurer> { Of(g, "Leaving") });
            CollectionAssert.AreEqual(new[] { "Leaving" }, s.Defenders.Select(a => a.Name));
            s.Tick(g, 120);
            s.Fallen.Add("Back"); // fell after coming back: its mission was already done
            Assert.IsEmpty(SiegeDefenceRules.ResumeAway(g, s));
            Assert.AreEqual((180.0, 0.0, 300.0), (long_.RemainingSeconds, short_.RemainingSeconds, held.RemainingSeconds));
            CollectionAssert.AreEqual(new[] { Of(g, "Back") }, short_.Members);
        }

        [Test]
        public void AGroupStillWaitingForOneAtTheGuildDoesNotComeBack()
        {
            var g = With("AtTheGate", "Inside");
            var party = Away(g, new Mission("Cueva", Rank.F, true, 100), "AtTheGate", "Inside");
            var s = SiegeSession.Create(g, 1, g.Away, new HashSet<Adventurer> { Of(g, "Inside") });
            CollectionAssert.AreEqual(new[] { "Inside" }, s.Defenders.Select(a => a.Name), "whoever is past the gate does not come");
            Assert.IsEmpty(s.Tick(g, 1000));
            SiegeDefenceRules.ResumeAway(g, s);
            Assert.AreEqual(300, party.RemainingSeconds);
        }

        [Test]
        public void TheClockStopsWithTheSiege()
        {
            var g = With("Out");
            Away(g, new Mission("Cueva", Rank.F, true, 100), "Out");
            var s = SiegeSession.Create(g, 1, g.Away);
            s.Tick(g, 10);
            s.Conclude();
            Assert.IsEmpty(s.Tick(g, 1000));
            Assert.AreEqual(10, s.Seconds);
        }

        // The report on screen ends the siege in the arena; the hall pays it later. With the Imperial licence they used to differ.
        [Test]
        public void TheReportShowsWhatTheHallPays()
        {
            var g = With("A");
            g.UnlockedLicenses.Add(GuildLicense.ImperialGuild);
            var s = SiegeSession.Create(g, 7);
            s.Conclude();
            int copper = s.RewardCopper, reputation = s.RewardReputation, till = g.Copper;
            s.Apply(g);
            Assert.AreEqual((copper, reputation), (g.Copper - till, s.RewardReputation));
            Assert.AreEqual(492, copper, "410 with the licence's fifth more, as before");
        }
    }
}
