using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class FaceMoodsTests
    {
        [Test]
        public void TraitPullsTheFaceItFits()
        {
            int happy = FaceMoods.IndexOf("happy"), stern = FaceMoods.IndexOf("stern");
            int happyHits = 0, sternHits = 0;
            for (int seed = 0; seed < 400; seed++)
            {
                if (FaceMoods.Pick(new[] { "optimist" }, seed) == happy) happyHits++;
                if (FaceMoods.Pick(null, seed) == stern) sternHits++;
            }
            // optimist: happy weighs 4 of 15; no traits: stern 1 of 12
            Assert.Greater(happyHits, 60);
            Assert.Less(sternHits, 60);
        }

        [Test]
        public void SameSeedSameFace()
        {
            Assert.AreEqual(FaceMoods.Pick(new[] { "coward" }, 77), FaceMoods.Pick(new[] { "coward" }, 77));
        }

        [Test]
        public void GestureEasesInHoldsAndFadesOut()
        {
            Assert.AreEqual(0f, FaceMoods.GestureEnvelope(0f));
            Assert.AreEqual(0.5f, FaceMoods.GestureEnvelope(FaceMoods.GestureIn * 0.5f), 1e-4f);
            Assert.AreEqual(1f, FaceMoods.GestureEnvelope(FaceMoods.GestureIn + 1f));
            Assert.AreEqual(0f, FaceMoods.GestureEnvelope(FaceMoods.GestureLength));
        }

        [Test]
        public void UnknownMoodFallsBackToNeutral()
        {
            Assert.AreEqual(0, FaceMoods.ValidMood(-1));
            Assert.AreEqual(0, FaceMoods.ValidMood(FaceMoods.Moods.Length));
        }
    }
}
