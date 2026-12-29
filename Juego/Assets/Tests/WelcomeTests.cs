using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace AdventurersGuild.Core.Tests
{
    public class WelcomeTests
    {
        static (Guild g, Adventurer back, Adventurer other, Adventurer third) Hall()
        {
            var g = new Guild();
            var all = new[] { "Ana", "Bruno", "Caro" }.Select(n => new Adventurer(n)).ToArray();
            g.Adventurers.AddRange(all);
            return (g, all[0], all[1], all[2]);
        }

        [Test]
        public void EveryReactionHasItsLinesAndItsFace()
        {
            var narrator = new Narrator(NarrativeData.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "Narrativa.json"))));
            var slots = new Dictionary<string, string> { ["B"] = "Ana" };
            foreach (string tie in new[] { "partner", "friend", "rival", "any", "reply" })
                foreach (WelcomeOutcome o in Enum.GetValues(typeof(WelcomeOutcome)))
                    Assert.IsNotNull(narrator.Chatter(new string[0], $"welcome_{tie}_{o.ToString().ToLowerInvariant()}", new Random(1), slots), $"{tie} {o}");
            for (int seed = 0; seed < 60; seed++)
            {
                var (g, back, b, c) = Hall();
                g.SetAffinity(back, b, seed % 3 == 0 ? 60 : -60);
                foreach (WelcomeOutcome o in Enum.GetValues(typeof(WelcomeOutcome)))
                    foreach (var line in Welcome.React(g, new[] { back }, o, new[] { b, c }, new Random(seed)))
                        Assert.IsTrue(FaceMoods.Gestures.Any(f => f.Id == line.Gesture), line.Gesture);
            }
        }

        [Test]
        public void ThePartnerSpeaksFirstAndGetsAnAnswer()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var (g, back, partner, friend) = Hall();
                g.SetCouple(back, partner);
                g.SetAffinity(back, friend, 60);
                var said = Welcome.React(g, new[] { back }, WelcomeOutcome.Won, new[] { friend, partner }, new Random(seed));
                Assert.AreEqual(3, said.Count);
                Assert.AreSame(partner, said[0].Who);
                Assert.AreSame(back, said[0].To);
                Assert.AreSame(friend, said[1].Who);
                Assert.AreEqual("welcome_reply_won", said[2].Moment);
                Assert.AreSame(back, said[2].Who);
            }
        }

        [Test]
        public void EverybodyLooksAtTheOneWhoIsHurt()
        {
            var (g, back, hurt, rival) = Hall();
            hurt.InjuredUntilDay = g.Day + 2;
            Assert.IsTrue(g.IsInjured(hurt));
            g.SetAffinity(rival, back, 60); // a friend of the one who is well
            var party = new[] { back, hurt };
            var r = new MissionReport { Mission = new Mission("Cueva", Rank.F, true, 100), Party = party, Outcome = new Outcome { Result = MissionResult.Success } };
            Assert.AreEqual(WelcomeOutcome.Hurt, Welcome.OutcomeOf(g, r));
            for (int seed = 0; seed < 30; seed++)
                foreach (var line in Welcome.React(g, party, WelcomeOutcome.Hurt, new[] { rival }, new Random(seed)))
                    Assert.AreSame(hurt, line.To);
        }

        // Their own is back in one piece: the bandages are for the other one.
        [Test]
        public void ThePartnerOfWhoCameBackWholeLooksAtTheOneWhoIsHurt()
        {
            var (g, back, hurt, partner) = Hall();
            g.SetCouple(back, partner);
            hurt.InjuredUntilDay = g.Day + 2;
            int said = 0;
            for (int seed = 0; seed < 30; seed++)
                foreach (var line in Welcome.React(g, new[] { back, hurt }, WelcomeOutcome.Hurt, new[] { partner }, new Random(seed)))
                {
                    said++;
                    Assert.AreSame(hurt, line.Moment.StartsWith("welcome_reply") ? line.Who : line.To, line.Moment);
                }
            Assert.Greater(said, 0);
        }

        [Test]
        public void NobodyWelcomesThemselvesNorTalksToAnEmptyHall()
        {
            var (g, back, b, _) = Hall();
            Assert.AreEqual(0, Welcome.React(g, new[] { back, b }, WelcomeOutcome.Won, new[] { back, b }, new Random(1)).Count);
            Assert.AreEqual(0, Welcome.React(g, new[] { back }, WelcomeOutcome.Won, new Adventurer[0], new Random(1)).Count);
        }

        [Test]
        public void ACrowdDoesNotShout()
        {
            var g = new Guild();
            var all = Enumerable.Range(0, 12).Select(i => new Adventurer("N" + i)).ToList();
            g.Adventurers.AddRange(all);
            for (int seed = 0; seed < 50; seed++)
                Assert.LessOrEqual(Welcome.React(g, new[] { all[0] }, WelcomeOutcome.Won, all, new Random(seed)).Count, Welcome.MaxSpeakers + 1);
        }
    }
}
