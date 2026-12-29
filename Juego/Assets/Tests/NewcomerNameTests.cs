using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class NewcomerNameTests
    {
        // The hall took the first starter name nobody alive had: the dead one came back with the same surname, alias and face.
        [Test]
        public void TheNameOfSomeoneWhoDiedIsNotGivenAgain()
        {
            var g = new Guild();
            var gone = new Adventurer("Aldric") { Gender = Gender.Male, Class = AdventurerClass.Warrior };
            var here = new Adventurer("Mira") { Gender = Gender.Female, Class = AdventurerClass.Healer };
            g.Adventurers.Add(gone);
            g.Adventurers.Add(here);
            g.EnsureNames();
            g.Adventurers.Remove(gone);
            Assert.IsTrue(g.NamesTaken().Contains("aldric"), "whoever died keeps the name");
            Assert.IsTrue(g.NamesTaken().Contains("Mira"));
            Assert.IsFalse(g.NamesTaken().Contains("Sen"));
        }
    }
}
