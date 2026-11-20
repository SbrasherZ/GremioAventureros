using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class NameGenTests
    {
        [Test]
        public void GeneratesDeterministicSpanishFantasyNames()
        {
            var a = NameGen.Make(new Random(42));
            var b = NameGen.Make(new Random(42));
            Assert.IsFalse(string.IsNullOrWhiteSpace(a));
            Assert.AreEqual(a, b);
            Assert.IsTrue(char.IsUpper(a[0]));
        }

        [Test]
        public void AvoidsNamesAlreadyInUseAndFallsBackToNumbers()
        {
            var rng = new Random(7);
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < 450; i++)
            {
                string name = NameGen.Make(rng, used);
                Assert.IsTrue(used.Add(name), $"duplicate name generated at step {i}: {name}");
            }

            Assert.AreEqual(450, used.Count);
            Assert.IsTrue(used.SetEquals(new HashSet<string>(used, StringComparer.OrdinalIgnoreCase)));
        }

        [Test]
        public void NamesMadeForEachGenderAreGuessedBackAsThatGender()
        {
            var rng = new Random(19);
            for (int i = 0; i < 200; i++)
            {
                string male = NameGen.Make(rng, Gender.Male);
                string female = NameGen.Make(rng, Gender.Female);
                Assert.AreEqual(Gender.Male, NameGen.GuessGender(male), male);
                Assert.AreEqual(Gender.Female, NameGen.GuessGender(female), female);
            }
        }

        [Test]
        public void NumberedFallbackAndStartingNamesResolveGender()
        {
            var rng = new Random(5);
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < 250; i++)
            {
                string name = NameGen.Make(rng, Gender.Female, used);
                Assert.IsTrue(used.Add(name));
                Assert.AreEqual(Gender.Female, NameGen.GuessGender(name), name);
            }

            foreach (string m in new[] { "Aldric", "Tobias", "Sen", "Haruto", "Dorian", "Bram", "Ren" })
                Assert.AreEqual(Gender.Male, NameGen.StartingGender(m), m);
            foreach (string f in new[] { "Mira", "Kaede", "Lyra", "Yuki", "Elise" })
                Assert.AreEqual(Gender.Female, NameGen.StartingGender(f), f);
            Assert.IsNull(NameGen.StartingGender("Alna"));
            Assert.AreEqual(Gender.Male, NameGen.GuessGender(null));
        }
    }
}
