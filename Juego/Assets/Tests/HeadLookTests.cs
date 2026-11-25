using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class HeadLookTests
    {
        [Test]
        public void PitchIsClampedToTheLimits()
        {
            Assert.AreEqual(-HeadLookTuning.LookUpMax, HeadLook.ClampPitch(-90f), 1e-4f);
            Assert.AreEqual(HeadLookTuning.LookDownMax, HeadLook.ClampPitch(90f), 1e-4f);
            Assert.AreEqual(12f, HeadLook.ClampPitch(12f), 1e-4f);
        }

        [Test]
        public void NeckAndHeadPitchAddUp()
        {
            foreach (float pitch in new[] { -60f, -20f, 0f, 35f, 80f })
            {
                var (neck, head) = HeadLook.SplitPitch(pitch);
                Assert.AreEqual(pitch, neck + head, 1e-4f);
                Assert.AreEqual(pitch * HeadLookTuning.NeckPitchShare, neck, 1e-4f);
            }
        }

        [Test]
        public void BodyStaysWhileTheHeadIsWithinItsLimit()
        {
            Assert.AreEqual(10f, HeadLook.BodyYaw(10f, 10f + HeadLookTuning.HeadYawMax, false, 0.016f), 1e-4f);
            Assert.AreEqual(10f, HeadLook.BodyYaw(10f, 10f - HeadLookTuning.HeadYawMax, false, 0.016f), 1e-4f);
        }

        [Test]
        public void BodyFollowsThePartOfTheTurnPastTheLimit()
        {
            Assert.AreEqual(40f, HeadLook.BodyYaw(0f, 90f, false, 0.016f), 1e-4f); // head 90, limit 50: body 40, head stays at 50
            Assert.AreEqual(-40f, HeadLook.BodyYaw(0f, -90f, false, 0.016f), 1e-4f);
        }

        [Test]
        public void TurnsGoTheShortWayRoundTheCircle()
        {
            Assert.AreEqual(-10f, HeadLook.DeltaAngle(350f, 340f), 1e-4f);
            Assert.AreEqual(20f, HeadLook.DeltaAngle(350f, 10f), 1e-4f);
            float body = HeadLook.BodyYaw(350f, 80f, false, 0.016f); // 90 deg to the right across north: body ends 50 short
            Assert.AreEqual(30f, HeadLook.DeltaAngle(0f, body), 1e-3f);
        }

        [Test]
        public void AligningTurnsTheBodyAtItsSpeedAndNeverPasses()
        {
            float dt = 0.01f;
            float body = HeadLook.BodyYaw(0f, 100f, true, dt);
            Assert.AreEqual(HeadLookTuning.BodyAlignSpeed * dt, body, 1e-3f);
            Assert.AreEqual(100f, HeadLook.BodyYaw(99f, 100f, true, dt), 1e-4f);
        }

        [Test]
        public void YawSplitAddsUpToTheHeadAgainstTheBody()
        {
            var (neck, head) = HeadLook.SplitYaw(0f, 40f);
            Assert.AreEqual(40f, neck + head, 1e-4f);
            Assert.AreEqual(0f, HeadLook.SplitYaw(30f, 30f).neck, 1e-4f);
        }
    }
}
