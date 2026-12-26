using System;
using AdventurersGuild.Core;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    [TestFixture]
    public class ClassPathsTests
    {
        [Test]
        public void EveryBaseClassHasExactlyTwoValidPaths()
        {
            Assert.AreEqual(16, ClassPathRules.All.Length);
            foreach (AdventurerClass c in Enum.GetValues(typeof(AdventurerClass)))
            {
                var opts = ClassPathRules.OptionsFor(c);
                Assert.AreEqual(c, opts[0].BaseClass);
                Assert.AreEqual(c, opts[1].BaseClass);
                Assert.AreNotEqual(opts[0].Path, opts[1].Path);
                Assert.IsFalse(ClassPathRules.CanAwaken(c, 10, opts[0].Path));
                Assert.IsTrue(ClassPathRules.CanAwaken(c, 15, opts[0].Path));
            }
        }
    }
}
