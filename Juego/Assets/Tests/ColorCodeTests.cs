using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class ColorCodeTests
    {
        [Test]
        public void HexReadsLongShortAndWithoutHash()
        {
            Assert.IsTrue(ColorCode.TryParseHex("#F294B8", out uint a));
            Assert.AreEqual(0xF294B8u, a);
            Assert.IsTrue(ColorCode.TryParseHex(" f294b8 ", out uint b));
            Assert.AreEqual(0xF294B8u, b);
            Assert.IsTrue(ColorCode.TryParseHex("#0a3", out uint c));
            Assert.AreEqual(0x00AA33u, c);
            Assert.AreEqual("#00AA33", ColorCode.ToHex(c));
        }

        [Test]
        public void HexRejectsWhatIsNotAColour()
        {
            foreach (string bad in new[] { null, "", "#", "#12345", "#1234567", "#GG0000", "rojo" })
                Assert.IsFalse(ColorCode.TryParseHex(bad, out _), bad ?? "null");
        }

        [Test]
        public void HsvRoundTripsEveryCodeItTouches()
        {
            foreach (uint rgb in new uint[] { 0x000000, 0xFFFFFF, 0x808080, 0xFF0000, 0x00FF00, 0x0000FF, 0xF294B8, 0x1F2440, 0x0D0D10, 0xFF00FF })
            {
                var (r, g, b) = ColorCode.Unpack(rgb);
                var (h, s, v) = ColorCode.RgbToHsv(r, g, b);
                var back = ColorCode.HsvToRgb(h, s, v);
                Assert.AreEqual(ColorCode.ToHex(rgb), ColorCode.ToHex(ColorCode.Pack(back.r, back.g, back.b)));
            }
        }

        [Test]
        public void HsvKnownPoints()
        {
            var (h, s, v) = ColorCode.RgbToHsv(0f, 0f, 1f);
            Assert.AreEqual(2f / 3f, h, 1e-5f);
            Assert.AreEqual(1f, s, 1e-5f);
            Assert.AreEqual(1f, v, 1e-5f);
            Assert.AreEqual(0f, ColorCode.RgbToHsv(0f, 0f, 0f).s); // black: no saturation, no division by zero
            Assert.AreEqual(0xFF0000u, ColorCode.Pack(ColorCode.HsvToRgb(1f, 1f, 1f).r, ColorCode.HsvToRgb(1f, 1f, 1f).g, ColorCode.HsvToRgb(1f, 1f, 1f).b)); // hue wraps
        }

        [Test]
        public void CreatorValueTellsPaletteIndexFromFreeColour()
        {
            Assert.IsFalse(ColorCode.IsFree(0));
            Assert.IsFalse(ColorCode.IsFree(11));
            int black = ColorCode.FreeValue(0x000000); // pure black must not read as palette index 0
            Assert.IsTrue(ColorCode.IsFree(black));
            Assert.AreEqual(0u, ColorCode.RgbOfFree(black));
            Assert.AreEqual(0xFFFFFFu, ColorCode.RgbOfFree(ColorCode.FreeValue(0xFFFFFF)));
            Assert.Greater(ColorCode.FreeValue(0xFFFFFF), 0); // stays a positive int in the save
        }
    }
}
