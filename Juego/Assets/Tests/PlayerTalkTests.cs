using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class PlayerTalkTests
    {
        static Guild With(Adventurer a)
        {
            var g = new Guild { Day = 3 };
            g.Adventurers.Add(a);
            return g;
        }

        [Test]
        public void OnlyTheFirstTalkOfEachDayRaisesTheRelation()
        {
            var a = new Adventurer("Bram");
            var g = With(a);
            Assert.IsTrue(PlayerTalk.CountTalk(g, a));
            Assert.IsFalse(PlayerTalk.CountTalk(g, a), "twice the same day counts once");
            Assert.AreEqual(PlayerTalk.DailyRelationGain, a.BossRelation);
            g.Day++;
            Assert.IsTrue(PlayerTalk.CountTalk(g, a));
            Assert.AreEqual(2 * PlayerTalk.DailyRelationGain, a.BossRelation);
        }

        [Test]
        public void TheyTellWhatTheyLivedToday()
        {
            var a = new Adventurer("Bram");
            var g = With(a);
            a.Memories.Add(MemoryKind.MissionWon, null, "la Cueva de Goteo", g.Day, Feeling.Pride, MemoryWeights.MissionWon);
            int told = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                var (moment, slots) = PlayerTalk.Topic(g, a, new Random(seed));
                if (moment != "talk_won") continue;
                told++;
                Assert.AreEqual("la Cueva de Goteo", slots["M"]);
            }
            Assert.Greater(told, 100, "a mission of today comes up most of the time");
        }

        [Test]
        public void YesterdayIsNotToday()
        {
            var a = new Adventurer("Bram");
            var g = With(a);
            a.Memories.Add(MemoryKind.MissionWon, null, "la Cueva de Goteo", g.Day - 1, Feeling.Pride, MemoryWeights.MissionWon);
            for (int seed = 0; seed < 100; seed++)
                Assert.AreNotEqual("talk_won", PlayerTalk.Topic(g, a, new Random(seed)).moment);
        }

        [Test]
        public void SomeoneWhoDislikesThePlayerAnswersCurtly()
        {
            var a = new Adventurer("Bram") { BossRelation = PlayerTalk.ColdRelation };
            Assert.AreEqual("talk_cold", PlayerTalk.Topic(With(a), a, new Random(1)).moment);
        }

        [Test]
        public void EveryTopicHasLines()
        {
            var story = NarrativeData.Parse(System.IO.File.ReadAllText("Assets/Resources/Narrativa.json"));
            var slots = new System.Collections.Generic.Dictionary<string, string> { ["M"] = "m", ["X"] = "x", ["N"] = "n" };
            foreach (string m in new[] { "talk_won", "talk_lost", "talk_neardeath", "talk_duel", "talk_frienddied", "talk_purchase", "talk_plan", "talk_goal", "talk_hungry", "talk_thirsty", "talk_random", "talk_cold" })
                Assert.IsNotNull(new Narrator(story).Chatter(null, m, new Random(0), slots), m);
        }
    }
}
