using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // The night approved on 2026-12-27: who is up, what is met and what it pays.
    public class NightTests
    {
        static NarrativeData Real() => NarrativeData.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources", "Narrativa.json")));

        static List<Mission> ManyNights(Guild g, Rank rank) =>
            Enumerable.Range(0, 300).Select(i => g.Dungeon(rank, 0.8 + i * 0.0015, "Mazmorra", night: true)).ToList();

        [Test]
        public void EveryNightContractPaysMoreTheUndeadMostAndSleepersAreEasier()
        {
            var g = new Guild { Story = Real() };
            var nights = ManyNights(g, Rank.F);
            foreach (NightFoe foe in Enum.GetValues(typeof(NightFoe))) Assert.IsTrue(nights.Exists(m => m.NightFoe == foe), $"no rank F night with {foe}");
            foreach (var m in nights)
            {
                var day = new Mission(m.Name, m.Rank, true, 0, m.Difficulty);
                double danger = MissionPower.Threat(m) / MissionPower.Threat(day);
                Assert.AreEqual(m.NightFoe == NightFoe.Asleep ? 0.8 : 1.25, danger, 1e-9);
                Assert.AreEqual((int)(400 * m.Difficulty * (m.NightFoe == NightFoe.Undead ? 1.75 : 1.5)), m.Reward);
                foreach (var e in g.Story.EnemiesFor(m)) Assert.AreEqual(m.NightFoe, e.NightKind, e.One);
            }
        }

        [Test]
        public void RankFMeetsNoSpectresAndSkeletonsAlsoComeByDay()
        {
            var data = Real();
            Assert.IsFalse(data.NightEnemies(Rank.F).Exists(e => e.One.Contains("espectro") || e.One.Contains("necrófago")));
            Assert.IsTrue(data.EnemiesFor(new Mission("Mazmorra", Rank.F, true, 100)).Exists(e => e.One == "un esqueleto"));
        }

        [Test]
        public void AboutAThirdOfTheGuildIsUpAtNightAndSleepsByDay()
        {
            var people = Enumerable.Range(0, 600).Select(i => new Adventurer("Vecino " + i)).ToList();
            var g = new Guild();
            Assert.AreEqual(200, people.Count(Guild.IsNightOwl), 40);
            for (int hour = 0; hour < 24; hour++)
            {
                g.DayTime = Guild.TimeAt(hour + 0.5);
                int up = people.Count(a => !g.SleepTime(a));
                Assert.Greater(up, people.Count / 4, $"at {hour}:30");
                bool night = hour >= 21 || hour < 6;
                if (night) Assert.IsTrue(people.Where(Guild.IsNightOwl).All(a => !g.SleepTime(a)), $"every night owl up at {hour}:30");
            }
        }

        [Test]
        public void WhoeverIsUpTakesTheNightDungeonFirstEvenTheCoward()
        {
            var g = new Guild { Story = Real() };
            g.Advance(0, new Random(5), (r, d, n) => $"{r}{d}{n}");
            var coward = new Adventurer("Ana") { Traits = new List<string> { "coward" } };
            for (int i = 0; i < 30; i++)
            {
                var m = g.Choose(coward, g.Board.ToList(), new Random(i), out var why);
                Assert.IsTrue(Guild.IsNightDuty(m));
                Assert.AreEqual(ChoiceReason.Duty, why.Kind);
            }
            g.Rank = Rank.C;
            Assert.AreEqual(1, new Guild().NightDungeonCount);
            Assert.AreEqual(2, g.NightDungeonCount, "from rank D there are two");
        }

        [Test]
        public void WhatTheNightFindsSurvivesASaveAndOldOnesWereAwake()
        {
            var g = new Guild { Story = Real() };
            g.Board.AddRange(ManyNights(g, Rank.F).Take(20));
            string json = SaveFormat.Write(SaveFormat.Capture(g));
            var back = SaveFormat.Restore(SaveFormat.Read(json));
            CollectionAssert.AreEqual(g.Board.Select(m => m.NightFoe), back.Board.Select(m => m.NightFoe));
            var old = SaveFormat.Restore(SaveFormat.Read("{\"Version\":90,\"Board\":[{\"Name\":\"Mazmorra nocturna\",\"IsDungeon\":true,\"Reward\":600,\"Difficulty\":1,\"PostedDay\":1,\"Night\":true}]}"));
            Assert.AreEqual((true, NightFoe.Awake, 600), (old.Board[0].Night, old.Board[0].NightFoe, old.Board[0].Reward));
        }
    }
}
