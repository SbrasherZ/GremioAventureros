using System;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Decoration ambience (Core/Ambience.cs, approved 2026-12-03) and its happiness bonus at dawn.
    public class AmbienceTests
    {
        static string Name(Rank tier, bool dungeon, bool night) => tier.ToString();

        [Test]
        public void PiecesAddTheirPointsAndUsePiecesAddNothing()
        {
            Assert.AreEqual(AmbienceRules.FountainAmbience, AmbienceRules.Of(new[] { "Fountain" }));
            Assert.AreEqual(AmbienceRules.HearthAmbience + AmbienceRules.RugAmbience, AmbienceRules.Of(new[] { "Hearth", "Rug" }));
            Assert.AreEqual(0, AmbienceRules.Of(new[] { "Chair", "Bench", "Barrel", "Crate", "WeaponRack", "Counter", "TableSet", null }));
            Assert.AreEqual(0, AmbienceRules.Of(null));
        }

        [Test]
        public void OnlyTheFirstFourOfEachKindCount()
        {
            var lamps = Enumerable.Repeat("StreetLamp", 7).ToList();
            Assert.AreEqual(AmbienceRules.PiecesCountedPerKind * AmbienceRules.StreetLampAmbience, AmbienceRules.Of(lamps));
            lamps.Add("Fountain");
            Assert.AreEqual(AmbienceRules.PiecesCountedPerKind * AmbienceRules.StreetLampAmbience + AmbienceRules.FountainAmbience, AmbienceRules.Of(lamps));
        }

        [Test]
        public void HappinessIsOnePerTwentyUpToThree()
        {
            Assert.AreEqual(0, AmbienceRules.HappinessPerDay(19));
            Assert.AreEqual(1, AmbienceRules.HappinessPerDay(20));
            Assert.AreEqual(2, AmbienceRules.HappinessPerDay(53));
            Assert.AreEqual(3, AmbienceRules.HappinessPerDay(200));
            Assert.AreEqual(2, AmbienceRules.ToNextHappiness(38));
            Assert.AreEqual(0, AmbienceRules.ToNextHappiness(60));
        }

        [Test]
        public void TheExampleSquareGivesOneAndTheArchTwo()
        {
            var square = new[] { "Fountain", "GuildStatue", "StreetLamp", "StreetLamp", "StreetLamp", "StreetLamp", "Planter", "Planter", "Hearth" };
            Assert.AreEqual(38, AmbienceRules.Of(square));
            Assert.AreEqual(1, AmbienceRules.HappinessPerDay(AmbienceRules.Of(square)));
            Assert.AreEqual(53, AmbienceRules.Of(square.Append("EntranceArch")));
            Assert.AreEqual(2, AmbienceRules.HappinessPerDay(AmbienceRules.Of(square.Append("EntranceArch"))));
        }

        [Test]
        public void AmbienceAddsHappinessToEveryoneAtDawnAndTheDoomsayerLess()
        {
            var g = new Guild { Day = 1, Ambience = 60 }; // +3, the cap
            var a = new Adventurer("Ana") { Happiness = 50 };
            var doom = new Adventurer("Ago") { Happiness = 50, Traits = new System.Collections.Generic.List<string> { Guild.DoomsayerTrait } };
            g.Adventurers.AddRange(new[] { a, doom });
            g.DayTime = Guild.DaySeconds - 1; // just before dawn: a whole day would leave them thirsty
            g.Advance(2, new Random(1), Name);
            Assert.AreEqual(53, a.Happiness);
            Assert.AreEqual(52, doom.Happiness, "×0.75 of 3");
        }
    }
}
