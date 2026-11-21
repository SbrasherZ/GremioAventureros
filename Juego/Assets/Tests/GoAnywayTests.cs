using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class GoAnywayTests
    {
        [Test]
        public void HungryAdventurerGoesAnyway()
        {
            var a = new Adventurer("Miembro", Rank.F)
            {
                Hunger = Guild.GoAnywayHunger,
                Copper = Guild.GoAnywayCopper + 100,
            };

            Assert.IsTrue(Guild.GoesAnyway(a));
        }

        [Test]
        public void BrokeAdventurerGoesAnyway()
        {
            var a = new Adventurer("Miembro", Rank.F)
            {
                Hunger = NeedsTuning.Full,
                Copper = Guild.GoAnywayCopper - 1,
            };

            Assert.IsTrue(Guild.GoesAnyway(a));
        }

        [Test]
        public void FedAdventurerWithMoneyDoesNotGoAnyway()
        {
            var a = new Adventurer("Miembro", Rank.F)
            {
                Hunger = NeedsTuning.Full,
                Copper = Guild.GoAnywayCopper,
            };

            Assert.IsFalse(Guild.GoesAnyway(a));
        }
    }
}
