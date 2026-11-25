using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class IdleStanceTests
    {
        const int Seeds = 2000;

        [Test]
        public void SameSeedAndTraitsGiveTheSameStance()
        {
            var traits = new[] { "coward", "lazy" };
            for (int seed = 0; seed < 50; seed++)
                Assert.AreEqual(IdleStances.Pick(true, traits, seed), IdleStances.Pick(true, traits, seed));
        }

        [Test]
        public void WithoutTraitsNormalIsTheMostCommonForEachSex()
        {
            foreach (bool female in new[] { false, true })
            {
                var counts = Enumerable.Range(0, Seeds).Select(s => IdleStances.Pick(female, null, s))
                    .GroupBy(n => n).OrderByDescending(g => g.Count()).ToList();
                Assert.AreEqual(IdleStances.Normal, counts[0].Key, female ? "female" : "male");
            }
        }

        [Test]
        public void ACowardWomanIsShyOrTurnedAwayMoreOften()
        {
            int Shy(string[] traits) => Enumerable.Range(0, Seeds)
                .Count(s => IdleStances.Pick(true, traits, s) is "Timida" or "Espalda");
            int coward = Shy(new[] { "coward" }), plain = Shy(new string[0]);
            Assert.Greater(coward, plain * 9 / 5, $"coward {coward}, plain {plain}");
        }

        [Test]
        public void EveryPickIsAStanceOfItsSex()
        {
            var allTraits = new[] { "loyal", "protector", "proud", "braggart", "reckless", "spiteful", "loner", "knowitall",
                "doomsayer", "nostalgic", "lazy", "glutton", "optimist", "lucky", "greedy", "coward", "unknown" };
            for (int seed = 0; seed < Seeds; seed++)
            {
                var traits = new[] { allTraits[seed % allTraits.Length], allTraits[(seed / 7) % allTraits.Length] };
                CollectionAssert.Contains(IdleStances.MaleWithNormal, IdleStances.Pick(false, traits, seed));
                CollectionAssert.Contains(IdleStances.FemaleWithNormal, IdleStances.Pick(true, traits, seed));
            }
        }

        [Test]
        public void ExpresividadChoicesFallBackToTheFirstOfTheSex()
        {
            Assert.AreEqual("Cruzada", IdleStances.ValidStance("Cruzada", true));
            Assert.AreEqual(IdleStances.Normal, IdleStances.ValidStance("Cruzada", false), "a stance the other sex lacks");
            Assert.AreEqual(IdleStances.Normal, IdleStances.ValidStance(null, true));
            Assert.AreEqual("Jarras", IdleStances.ValidStance("Jarras", false), "both sexes have it");
            Assert.AreEqual(IdleStances.MaleSits[0], IdleStances.ValidSit("Seiza", false));
            Assert.AreEqual(IdleStances.FemaleSits[0], IdleStances.ValidSit(null, true));
        }

        [Test]
        public void ExpresividadIsSavedAndOldSavesGetNormal()
        {
            var g = SaveFormat.Restore(SaveFormat.Read("{\"Version\":43,\"PlayerName\":\"Ana\",\"PlayerFemale\":true,\"PlayerLook\":[]}"));
            Assert.AreEqual(IdleStances.Normal, g.PlayerLook.IdleStance);
            Assert.AreEqual(IdleStances.FemaleSits[0], g.PlayerLook.SitStyle);

            g.PlayerLook.IdleStance = "Timida";
            var back = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual("Timida", back.PlayerLook.IdleStance);
            Assert.AreEqual(IdleStances.FemaleSits[0], back.PlayerLook.SitStyle);
        }

        [Test]
        public void TheFaceStancesAreRealStancesAndNormalIsNotOne()
        {
            foreach (var name in IdleStances.FaceStances)
                Assert.IsTrue(System.Array.IndexOf(IdleStances.Male, name) >= 0 || System.Array.IndexOf(IdleStances.Female, name) >= 0, name);
            Assert.IsFalse(IdleStances.ReachesFace(IdleStances.Normal));
            Assert.IsTrue(IdleStances.ReachesFace("Pensativa"));
            Assert.IsFalse(IdleStances.ReachesFace("Dama"));
        }
    }
}
