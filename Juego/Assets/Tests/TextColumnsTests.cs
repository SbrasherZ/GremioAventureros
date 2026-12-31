using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class TextColumnsTests
    {
        static float Lines(string t) => t.Split('\n').Length;
        static readonly string Ten = string.Join("\n", Enumerable.Range(1, 10));

        [Test]
        public void NothingIsLostAndNoColumnIsTallerThanTheScreen()
        {
            var columns = TextColumns.Split(Ten, 4, 5, Lines);
            Assert.AreEqual(3, columns.Count);
            Assert.IsTrue(columns.All(c => Lines(c) <= 4));
            Assert.AreEqual(Ten, string.Join("\n", columns));
        }

        [Test]
        public void WhatFitsStaysInOneAndTheLastColumnTakesTheRest()
        {
            Assert.AreEqual(1, TextColumns.Split(Ten, 10, 5, Lines).Count);
            var two = TextColumns.Split(Ten, 3, 2, Lines);
            Assert.AreEqual(2, two.Count);
            Assert.AreEqual(Ten, string.Join("\n", two));
            Assert.AreEqual(1, TextColumns.Split("", 1, 3, Lines).Count);
        }
    }
}
