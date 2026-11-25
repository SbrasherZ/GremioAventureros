using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class HairToneTests
    {
        static HairToneLook Look(HairToneStyle style, float start = 0.5f, float soft = 0f, float streaks = 0.25f) =>
            new HairToneLook(true, style, 0x121216, start, soft, streaks);

        [Test]
        public void OffUntilTheCreatorSwitchesItOn()
        {
            var look = new CharacterLook();
            look.Set("hair_tone_style", (int)HairToneStyle.Streaks);
            Assert.IsFalse(HairToneLook.From(look).On);
            Assert.AreEqual(0f, HairTone.Mix(HairToneLook.From(look), 1f, 0f, HairToneTuning.ZoneBack));
            look.Set("hair_two_tone", 1);
            var on = HairToneLook.From(look);
            Assert.IsTrue(on.On);
            Assert.AreEqual(HairToneStyle.Streaks, on.Style);
            Assert.AreEqual((uint)HairToneTuning.DefaultColour2, on.Rgb2);
            Assert.AreEqual(HairToneTuning.DefaultStart / 100f, on.Start, 1e-5f);
        }

        [Test]
        public void TipsTakeTheSecondColourPastTheStartRootsTheOtherWay()
        {
            var tips = Look(HairToneStyle.Tips);
            Assert.AreEqual(0f, HairTone.Mix(tips, 0.2f, 0.9f, HairToneTuning.ZoneBangs));
            Assert.AreEqual(1f, HairTone.Mix(tips, 0.8f, 0.9f, HairToneTuning.ZoneBangs));
            var roots = Look(HairToneStyle.Roots);
            Assert.AreEqual(1f, HairTone.Mix(roots, 0.2f, 0.9f, HairToneTuning.ZoneBack));
            Assert.AreEqual(0f, HairTone.Mix(roots, 0.8f, 0.9f, HairToneTuning.ZoneBack));
        }

        [Test]
        public void BlendingSpreadsTheChangeAndKeepsItInOrder()
        {
            var soft = Look(HairToneStyle.Tips, 0.5f, 1f);
            float a = HairTone.Mix(soft, 0.3f, 0f, 1), b = HairTone.Mix(soft, 0.5f, 0f, 1), c = HairTone.Mix(soft, 0.7f, 0f, 1);
            Assert.That(a, Is.GreaterThan(0f).And.LessThan(b));
            Assert.AreEqual(0.5f, b, 1e-5f);
            Assert.That(c, Is.GreaterThan(b).And.LessThan(1f));
        }

        [Test]
        public void StreaksAreWholeStrandsAndTheAmountPicksHowMany()
        {
            int Count(float amount)
            {
                int n = 0;
                for (int s = 0; s < 200; s++)
                    if (HairTone.Mix(Look(HairToneStyle.Streaks, streaks: amount), 0.5f, HairTone.StrandHash(s), 1) > 0.5f) n++;
                return n;
            }
            Assert.AreEqual(0, Count(0f));
            Assert.AreEqual(200, Count(1f));
            Assert.That(Count(0.25f), Is.InRange(30, 70)); // about a quarter of the strands
            Assert.AreEqual(HairTone.StrandHash(7), HairTone.StrandHash(7)); // the same strands every time
        }

        [Test]
        public void ZoneStylesColourOnlyTheirZone()
        {
            var back = Look(HairToneStyle.BackAndTails);
            Assert.AreEqual(1f, HairTone.Mix(back, 0.5f, 0f, HairToneTuning.ZoneBack));
            Assert.AreEqual(1f, HairTone.Mix(back, 0.5f, 0f, HairToneTuning.ZoneLocks));
            Assert.AreEqual(0f, HairTone.Mix(back, 0.5f, 0f, HairToneTuning.ZoneBangs));
            var bangs = Look(HairToneStyle.Bangs);
            Assert.AreEqual(1f, HairTone.Mix(bangs, 0.1f, 0f, HairToneTuning.ZoneBangs));
            Assert.AreEqual(0f, HairTone.Mix(bangs, 0.9f, 0f, HairToneTuning.ZoneBack));
        }
    }
}
