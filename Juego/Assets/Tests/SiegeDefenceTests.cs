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

        static AwayParty Leaving(Guild g, Mission m, params string[] names)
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
            var s = SiegeSession.Create(g, 1, new HashSet<Adventurer> { Of(g, "Out") });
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
            var party = Leaving(g, new Mission("Cueva", Rank.F, true, 100) { MinPartyOverride = 2 }, "A", "B", "C");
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
            Leaving(g, m, "A", "B");
            var other = Leaving(g, new Mission("Otra", Rank.F, true, 100), "C");
            CollectionAssert.AreEqual(new[] { m }, SiegeDefenceRules.ResumeAway(g, After(g, "A")));
            CollectionAssert.AreEqual(new[] { m }, g.Board);
            CollectionAssert.AreEqual(new[] { other }, g.Away);
        }

        [Test]
        public void APersonalTripIsJustDropped()
        {
            var g = With("A");
            Leaving(g, new Mission("Bosque", Rank.F, false, 0) { Personal = true }, "A");
            Assert.IsEmpty(SiegeDefenceRules.ResumeAway(g, After(g, "A")));
            Assert.IsEmpty(g.Board);
            Assert.IsEmpty(g.Away);
        }

        [Test]
        public void WithNobodyDownNothingChanges()
        {
            var g = With("A");
            Leaving(g, new Mission("Cueva", Rank.F, true, 100), "A");
            Assert.IsEmpty(SiegeDefenceRules.ResumeAway(g, null));
            Assert.IsEmpty(SiegeDefenceRules.ResumeAway(g, After(g)));
            Assert.AreEqual(1, g.Away.Count);
            Assert.IsEmpty(SiegeDefenceRules.LayUp(g, null));
        }
    }
}
