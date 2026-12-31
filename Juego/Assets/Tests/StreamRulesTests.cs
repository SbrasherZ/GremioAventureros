using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The chat's polls, rankings and badges, the siege's bill by name and the world events over the days.
    public class StreamRulesTests
    {
        // Random with written results, to say exactly what a dawn rolls.
        sealed class Scripted : Random
        {
            readonly double chance;
            readonly int pick;
            public int Rolls;
            public Scripted(double chance, int pick = 0) { this.chance = chance; this.pick = pick; }
            public override double NextDouble() { Rolls++; return chance; }
            public override int Next(int maxValue) => Math.Min(pick, maxValue - 1);
        }

        const int HarvestPick = 5, GoldRushPick = 1; // their place in WorldEventRules' pool

        // ---- Polls ----

        [Test]
        public void ATiedPollGoesToTheFirstListedOfTheMostVoted()
        {
            var poll = new StreamPollState();
            poll.Start("¿Qué hacemos?", new[] { "Banquete", "Doble EXP", "Tesoro" }, 10f);
            poll.Vote("u1", 3);
            poll.Vote("u2", 2);
            poll.Vote("u3", 3);
            poll.Vote("u4", 2);
            poll.Vote("u5", 1);
            Assert.AreEqual("Doble EXP", poll.Tick(10f));
        }

        [Test]
        public void VotesOutsideTheListOrAfterTheEndDoNotCount()
        {
            var poll = new StreamPollState();
            Assert.IsFalse(poll.Vote("u1", 1), "no poll yet");
            poll.Start("¿Qué hacemos?", new[] { "Banquete", "Tesoro" }, 10f);
            Assert.IsFalse(poll.Vote("u1", 0));
            Assert.IsFalse(poll.Vote("u1", 3));
            Assert.IsFalse(poll.Vote("", 1));
            Assert.IsTrue(poll.Vote("U1", 2));
            Assert.IsTrue(poll.Vote("u1", 2), "the same vote again");
            Assert.AreEqual(1, poll.TotalVotes, "one viewer, one vote, whatever the capitals");
            Assert.AreEqual("Tesoro", poll.Tick(11f));
            Assert.IsFalse(poll.Vote("u2", 1));
            Assert.IsNull(poll.Tick(1f), "the winner is told once");
        }

        // ---- Rankings and badges ----

        [Test]
        public void TheRichestIsAViewerNeverAnNpcHoweverRich()
        {
            var npc = new Adventurer("Magnate", Rank.A) { Copper = 90000 };
            var poor = new Adventurer("Ana", Rank.C) { Level = 40, Copper = 10, ViewerId = "u1" };
            var rich = new Adventurer("Bram", Rank.F) { Alias = "Bolsillos", Level = 2, Copper = 700, ViewerId = "u2" };
            var row = ViewerTitles.Richest(new[] { npc, null, poor, rich });
            Assert.IsTrue(row.HasValue);
            Assert.AreEqual(("Bolsillos", 700, "RICO"), (row.Value.Name, row.Value.Copper, row.Value.Badge));
            Assert.IsNull(ViewerTitles.Richest(new[] { npc }));
            Assert.IsNull(ViewerTitles.Richest(null));
        }

        [TestCase("subscriber/12", true)]
        [TestCase("vip/1,founder/0", true)]
        [TestCase("vip/1,subscriber/0,premium/1", true)]
        [TestCase("sub-gifter/50", false)]
        [TestCase("vip/1,moderator/1", false)]
        [TestCase("", false)]
        public void OnlySubscriberAndFounderBadgesMakeASubscriber(string badges, bool expected)
        {
            string line = $"@badge-info=subscriber/12;badges={badges};display-name=Ana;mod=0;user-id=7 "
                + ":ana!ana@ana.tmi.twitch.tv PRIVMSG #canal :!perfil";
            Assert.IsTrue(TwitchIrc.TryParsePrivmsg(line, out _, out _, out _, out _, out bool isSubscriber));
            Assert.AreEqual(expected, isSubscriber);
        }

        // ---- The siege's bill ----

        static SiegeSession InTown(Guild g)
        {
            var s = SiegeSession.Create(g, 7);
            s.AdvanceToTownPhase();
            return s;
        }

        [Test]
        public void OnlyTheOwnersOfDamagedHousesPayByNameOrAliasOnce()
        {
            var g = new Guild { WallLevel = 1, Copper = 5000 };
            var byName = new Adventurer("Kira") { Copper = 300, Happiness = 60 };
            var byAlias = new Adventurer("Bram") { Alias = "Puño Rojo", Copper = 300, Happiness = 60 };
            var spared = new Adventurer("Sen") { Copper = 300, Happiness = 60 };
            g.Adventurers.AddRange(new[] { byName, byAlias, spared });
            var s = InTown(g);
            s.RecordPropertyHit(100, "Kira");
            s.RecordPropertyHit(60, "KIRA");
            s.RecordPropertyHit(40, "Puño Rojo");
            s.RecordPropertyHit(0, "Sen");
            s.RecordPropertyHit(-50, "Sen");
            s.Settle(g);

            Assert.AreEqual(2, s.DamagedHomeOwners.Count);
            Assert.AreEqual((250, 250), (byName.Copper, byAlias.Copper), "half of the 200 of damage, shared between two");
            Assert.AreEqual((54, 54), (byName.Happiness, byAlias.Happiness));
            Assert.AreEqual((300, 60), (spared.Copper, spared.Happiness));
            Assert.AreEqual(5000 - 200 + s.RewardCopper, g.Copper);
        }

        [Test]
        public void ASiegeNeverLeavesAnyoneInDebt()
        {
            var g = new Guild { WallLevel = 1, Copper = 30 };
            var owner = new Adventurer("Kira") { Copper = 5, Happiness = 3 };
            g.Adventurers.Add(owner);
            var s = InTown(g);
            s.RecordPropertyHit(400, "Kira");
            s.Defeated = true;
            s.Settle(g);
            Assert.AreEqual((0, 0, 0), (owner.Copper, owner.Happiness, g.Copper));
        }

        [Test]
        public void DamageToNobodysHouseIsPaidByTheGuildAlone()
        {
            var g = new Guild { WallLevel = 1, Copper = 1000 };
            var a = new Adventurer("Kira") { Copper = 300, Happiness = 60 };
            g.Adventurers.Add(a);
            var s = InTown(g);
            s.RecordPropertyHit(100);
            s.Settle(g);
            Assert.AreEqual((300, 60), (a.Copper, a.Happiness));
            Assert.AreEqual(1000 - 100 + s.RewardCopper, g.Copper);
            Assert.IsFalse(s.PerfectGateDefense);
        }

        // ---- World events ----

        [Test]
        public void AWorldEventLastsItsDaysAndNoOtherStartsMeanwhile()
        {
            var g = new Guild { Day = 10 };
            WorldEventRules.AdvanceDawn(g, new Scripted(WorldEventRules.EventChancePerDawn));
            Assert.AreEqual(WorldEventKind.None, g.ActiveWorldEvent, "the chance itself is already a miss");
            WorldEventRules.AdvanceDawn(g, new Scripted(0, GoldRushPick));
            Assert.AreEqual((WorldEventKind.GoldRush, 11), (g.ActiveWorldEvent, g.WorldEventUntilDay));

            g.Day = 11;
            var ignored = new Scripted(0, HarvestPick);
            WorldEventRules.AdvanceDawn(g, ignored);
            Assert.AreEqual((WorldEventKind.GoldRush, 0), (g.ActiveWorldEvent, ignored.Rolls), "its last day");

            g.Day = 12;
            WorldEventRules.AdvanceDawn(g, new Scripted(1));
            Assert.AreEqual((WorldEventKind.None, 0), (g.ActiveWorldEvent, g.WorldEventUntilDay));
            Assert.AreEqual(1f, WorldEventRules.GoldMultiplier(g.ActiveWorldEvent));
        }

        [Test]
        public void TheHarvestFestivalCheersEveryoneOnEachOfItsThreeDawnsUpToTheTop()
        {
            var g = new Guild { Day = 10 };
            var a = new Adventurer("Ana") { Happiness = 40 };
            var top = new Adventurer("Bram") { Happiness = Guild.MaxHappiness - 1 };
            g.Adventurers.AddRange(new[] { a, top });
            var seen = new List<int>();
            for (; g.Day <= 14; g.Day++)
            {
                WorldEventRules.AdvanceDawn(g, new Scripted(g.Day == 10 ? 0 : 1, HarvestPick));
                seen.Add(a.Happiness);
            }
            CollectionAssert.AreEqual(new[] { 46, 52, 58, 58, 58 }, seen);
            Assert.AreEqual(Guild.MaxHappiness, top.Happiness);
        }

        [Test]
        public void AnEventStillRunningSurvivesASaveAndEndsOnItsDay()
        {
            var g = new Guild { Day = 10, ActiveWorldEvent = WorldEventKind.RoyalCaravan, WorldEventUntilDay = 11 };
            var back = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual((WorldEventKind.RoyalCaravan, 11), (back.ActiveWorldEvent, back.WorldEventUntilDay));
            back.Day = 12;
            WorldEventRules.AdvanceDawn(back, null);
            Assert.AreEqual(WorldEventKind.None, back.ActiveWorldEvent);
        }
    }
}
