using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class RecruitTests
    {
        [Test]
        public void RecruitStandingReturnsExpectedTiersAtThresholds()
        {
            Assert.AreEqual(0, Guild.RecruitStanding(Guild.FriendAffinity));
            Assert.AreEqual(1, Guild.RecruitStanding(0));
            Assert.AreEqual(2, Guild.RecruitStanding(Guild.FrictionAffinity));
        }

        [Test]
        public void SortingByStandingThenAffinityOrdersFriendsNeutralsAndRivals()
        {
            var affinities = new List<int> { -50, 0, 40, -20, 15, 75, -10 };
            var sorted = affinities
                .OrderBy(Guild.RecruitStanding)
                .ThenByDescending(a => a)
                .ToList();

            CollectionAssert.AreEqual(new[] { 75, 40, 15, 0, -10, -20, -50 }, sorted);
        }

        [Test]
        public void RivalJoinsOccursBetweenTenAndTwentyPercentOverTwoThousandCalls()
        {
            var rng = new System.Random(1);
            int joins = 0;
            const int calls = 2000;
            for (int i = 0; i < calls; i++)
                if (Guild.RivalJoins(rng))
                    joins++;

            double rate = (double)joins / calls;
            Assert.GreaterOrEqual(rate, 0.10);
            Assert.LessOrEqual(rate, 0.20);
        }
    }
}
