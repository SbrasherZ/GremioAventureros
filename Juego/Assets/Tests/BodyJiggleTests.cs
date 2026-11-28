using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    public class BodyJiggleTests
    {
        const float Dt = 1f / 60f;
        const float TipLength = 0.08f; // about Bust1 → Bust2 on the VRoid woman
        const float WalkBob = 0.019f; // the walk's measured hip bounce
        const float StepRate = 2f; // steps per second
        const float DashRamp = 0.15f;
        const float DashHold = 0.3f;

        GameObject chest;
        Transform bust;
        BodyJiggle jiggle;

        [SetUp]
        public void SetUp()
        {
            BodyJiggle.Setting = BodyJiggle.Level.Anime;
            chest = new GameObject("UpperChest");
            var b1 = new GameObject("LeftBust1").transform;
            b1.SetParent(chest.transform, false);
            b1.localPosition = new Vector3(0.05f, 0f, 0.06f);
            var b2 = new GameObject("LeftBust2").transform;
            b2.SetParent(b1, false);
            b2.localPosition = new Vector3(0f, -0.02f, TipLength);
            bust = b1;
            jiggle = chest.AddComponent<BodyJiggle>();
            jiggle.Init(null, new[] { (b1, b2, JiggleZone.Bust) });
            jiggle.Simulate(Dt); // first step only takes the rest
        }

        [TearDown]
        public void TearDown()
        {
            BodyJiggle.Setting = BodyJiggle.Level.Anime;
            Object.DestroyImmediate(chest);
        }

        float Walk(float seconds)
        {
            float peak = 0f;
            Vector3 start = chest.transform.position;
            for (float t = 0f; t < seconds; t += Dt)
            {
                chest.transform.position = start + Vector3.up * (WalkBob * 0.5f * Mathf.Cos(2f * Mathf.PI * StepRate * t));
                jiggle.Simulate(Dt);
                if (t > 1f) peak = Mathf.Max(peak, jiggle.Swing(0).magnitude);
            }
            return peak;
        }

        // A dash: 0.15 s speeding up to `speed`, 0.3 s at it, 0.15 s braking, then 1.5 s standing.
        (float peak, float after) Dash(float speed)
        {
            float peak = 0f, v = 0f, accel = speed / DashRamp;
            for (float t = 0f; t < 2.1f; t += Dt)
            {
                v = t < DashRamp ? accel * t : t < DashRamp + DashHold ? speed : Mathf.Max(0f, speed - accel * (t - DashRamp - DashHold));
                chest.transform.position += Vector3.forward * (v * Dt);
                jiggle.Simulate(Dt);
                peak = Mathf.Max(peak, jiggle.Swing(0).magnitude);
            }
            return (peak, jiggle.Swing(0).magnitude);
        }

        // Author, 2026-11-28: the hand-to-mouth idle ran the forearm through a big bust.
        (Transform upper, Transform lower, Transform hand) Arm(Vector3 shoulder, Vector3 elbow, Vector3 wrist)
        {
            var upper = new GameObject("LeftUpperArm").transform;
            upper.SetParent(chest.transform, false);
            upper.position = shoulder;
            var lower = new GameObject("LeftLowerArm").transform;
            lower.SetParent(upper, false);
            lower.position = elbow;
            var hand = new GameObject("LeftHand").transform;
            hand.SetParent(lower, false);
            hand.position = wrist;
            jiggle.SetArms(new[] { (lower, hand, (Transform)null) });
            return (upper, lower, hand);
        }

        float ForearmToBust(Transform lower, Transform hand)
        {
            Vector3 c = jiggle.BustSpheres(0f)[0].bone.TransformPoint(jiggle.BustSpheres(0f)[0].local);
            Vector3 seg = hand.position - lower.position;
            float t = Mathf.Clamp01(Vector3.Dot(c - lower.position, seg) / seg.sqrMagnitude);
            return (lower.position + seg * t - c).magnitude;
        }

        [Test]
        public void ForearmAcrossTheFrontOfABigBustSwingsOutAndTheHandStays()
        {
            jiggle.SetSize(1f);
            var (upper, lower, hand) = Arm(new Vector3(0.18f, 0.12f, 0f), new Vector3(0.16f, -0.15f, 0.10f), new Vector3(0.02f, 0.12f, 0.13f));
            float clear = jiggle.BustSpheres(0f)[0].radius + BodyJiggle.ForearmRadius + BodyJiggle.ArmClearMargin;
            Assert.Less(ForearmToBust(lower, hand), clear - 0.03f, "the pose starts well inside the bust");
            Vector3 wrist = hand.position;
            Quaternion turn = hand.rotation;

            jiggle.ClearArms();

            Assert.GreaterOrEqual(ForearmToBust(lower, hand), clear - 0.001f, "forearm out of the bust");
            Assert.Less((hand.position - wrist).magnitude, 0.001f, "the hand stays where the clip put it");
            Assert.Less(Quaternion.Angle(turn, hand.rotation), 0.1f, "and keeps its turn");
            Assert.Greater(lower.position.x, 0.16f, "the elbow went out, away from the body");

            Quaternion settled = upper.rotation;
            jiggle.ClearArms();
            Assert.Less(Quaternion.Angle(settled, upper.rotation), 0.01f, "a clear arm is left alone");
        }

        [Test]
        public void ForearmUnderTheBustIsLeftToTheLift()
        {
            jiggle.SetSize(1f);
            var (upper, lower, hand) = Arm(new Vector3(0.18f, 0.12f, 0f), new Vector3(0.20f, -0.09f, 0.10f), new Vector3(-0.10f, -0.08f, 0.13f));
            Quaternion before = upper.rotation;
            jiggle.ClearArms();
            Assert.Less(Quaternion.Angle(before, upper.rotation), 0.01f, "crossed arms under the bust: the bust rises onto them instead");
        }

        [Test]
        public void StandingStillStaysAtRest()
        {
            Quaternion rest = bust.localRotation;
            for (int i = 0; i < 120; i++) jiggle.Simulate(Dt);
            Assert.Less(jiggle.Swing(0).magnitude, 1e-4f);
            Assert.Less(Quaternion.Angle(rest, bust.localRotation), 0.01f);
        }

        [Test]
        public void BiggerBustSwingsWiderAndStaysUnderItsCap()
        {
            float last = 0f;
            foreach (float size in new[] { 0f, 0.5f, 1f })
            {
                jiggle.SetSize(size);
                jiggle.Simulate(Dt);
                float walk = Walk(4f);
                var (dash, after) = Dash(5f);
                TestContext.WriteLine($"size {size:0.0}: {jiggle.Frequency:0.0} Hz, cap {jiggle.MaxSwing * 100f:0.0} cm, walk {walk * 100f:0.00} cm, dash stop {dash * 100f:0.00} cm, 1.5 s later {after * 1000f:0.0} mm");
                Assert.Greater(walk, last, "a bigger bust should swing more on the same walk");
                Assert.LessOrEqual(dash, jiggle.MaxSwing + 1e-4f);
                Assert.Less(after, 0.001f, "it should settle within 1.5 s after the dash stops");
                last = walk;
            }
        }

        [Test]
        public void SubtleSwingsLessThanAnime()
        {
            jiggle.SetSize(0.5f);
            float anime = Walk(4f);
            BodyJiggle.Setting = BodyJiggle.Level.Subtle;
            float subtle = Walk(4f);
            TestContext.WriteLine($"walk at size 0.5: anime {anime * 100f:0.00} cm, subtle {subtle * 100f:0.00} cm");
            Assert.Less(subtle, anime);
        }

        [Test]
        public void HalfCupHoldsTheBustWobbleOnlyAcross()
        {
            jiggle.SetSize(1f);
            var (freeDash, _) = Dash(5f);
            jiggle.SetZoneHeld(JiggleZone.Bust, true);
            jiggle.Simulate(Dt);
            float vertical = 0f;
            Vector3 start = chest.transform.position;
            for (float t = 0f; t < 4f; t += Dt)
            {
                chest.transform.position = start + Vector3.up * (WalkBob * 0.5f * Mathf.Cos(2f * Mathf.PI * StepRate * t));
                jiggle.Simulate(Dt);
                vertical = Mathf.Max(vertical, Mathf.Abs(jiggle.Swing(0).y));
            }
            var (heldDash, after) = Dash(5f);
            TestContext.WriteLine($"held: walk vertical {vertical * 1000f:0.00} mm, dash {heldDash * 100f:0.00} cm (free {freeDash * 100f:0.00} cm)");
            Assert.Less(vertical, 0.001f, "held from below: no up-and-down bounce on the walk");
            Assert.Greater(heldDash, 0.0005f, "it still wobbles");
            Assert.Less(heldDash, freeDash * 0.5f);
            Assert.Less(after, 0.001f);
        }

        [Test]
        public void OffAndRigidPlateKeepTheBoneAtRest()
        {
            Quaternion rest = bust.localRotation;
            jiggle.SetZoneEnabled(JiggleZone.Bust, false);
            Walk(2f);
            Assert.Less(Quaternion.Angle(rest, bust.localRotation), 0.01f);

            jiggle.SetZoneEnabled(JiggleZone.Bust, true);
            BodyJiggle.Setting = BodyJiggle.Level.Off;
            Walk(2f);
            Assert.Less(Quaternion.Angle(rest, bust.localRotation), 0.01f);
        }

        [Test]
        public void TeleportDoesNotFling()
        {
            chest.transform.position += Vector3.right * 10f;
            jiggle.Simulate(Dt);
            Assert.Less(jiggle.Swing(0).magnitude, 1e-4f);
        }
    }
}
