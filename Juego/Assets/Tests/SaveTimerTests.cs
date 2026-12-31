using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class SaveTimerTests
    {
        [Test]
        public void ManyRequestsAreOneSaveAndNoneWaitsLongerThanTheDelay()
        {
            var timer = new SaveTimer();
            int saves = 0;
            double first = -1, waited = 0;
            for (double now = 0; now < 60; now += 0.25) // a viewer writes four times a second for a minute
            {
                timer.Ask(now);
                if (first < 0) first = now;
                if (!timer.Due(now)) continue;
                waited = System.Math.Max(waited, now - first);
                first = -1;
                timer.Written();
                saves++;
            }
            Assert.LessOrEqual(waited, SaveTimer.Delay);
            Assert.AreEqual(60 / (SaveTimer.Delay + 0.25), saves, 1.0);
        }

        [Test]
        public void ASaveMadeForAnotherReasonLeavesNothingWaiting()
        {
            var timer = new SaveTimer();
            Assert.IsFalse(timer.Due(1e9), "nobody asked");
            timer.Ask(10);
            Assert.IsTrue(timer.Pending);
            timer.Written(); // the player bought something half a second later: that save holds it all
            Assert.IsFalse(timer.Pending);
            Assert.IsFalse(timer.Due(1e9));
        }
    }
}
