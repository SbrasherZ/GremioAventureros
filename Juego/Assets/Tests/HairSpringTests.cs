using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    public class HairSpringTests
    {
        const float StepDt = 1f / 60f;
        const float SegmentLength = 0.1f;
        const float Stiffness = 0.4f;
        const float Drag = 0.4f;
        const float HitRadius = 0.02f;

        GameObject head;
        GameObject hairGo;
        Transform root;
        Transform tip;
        HairSpring spring;

        [SetUp]
        public void SetUp()
        {
            head = new GameObject("Head");
            var j0 = new GameObject("HairJoint-0");
            var j1 = new GameObject("HairJoint-1");
            var j2 = new GameObject("HairJoint-2");

            j0.transform.SetParent(head.transform, false);
            j0.transform.localPosition = Vector3.zero;
            root = j0.transform;

            j1.transform.SetParent(j0.transform, false);
            j1.transform.localPosition = new Vector3(0f, -SegmentLength, 0f);

            j2.transform.SetParent(j1.transform, false);
            j2.transform.localPosition = new Vector3(0f, -SegmentLength, 0f);
            tip = j2.transform;

            hairGo = new GameObject("Hair");
            hairGo.transform.SetParent(head.transform, false);
            spring = hairGo.AddComponent<HairSpring>();

            var group = new HairSpringGroupConfig
            {
                stiffness = Stiffness,
                gravityPower = 0f,
                gravityDir = Vector3.down,
                drag = Drag,
                hitRadius = HitRadius,
                roots = new[] { j0.name },
            };
            spring.Init(new[] { group }, 1f, new[] { j0.transform }, null, head.transform, enableColliders: false);
        }

        [TearDown]
        public void TearDown()
        {
            if (head != null) Object.DestroyImmediate(head);
        }

        [Test]
        public void StaysAtRestAfterSixtySteps()
        {
            Vector3 restTip = tip.position;
            for (int i = 0; i < 60; i++)
                spring.Simulate(StepDt);

            Assert.Less(Vector3.Distance(tip.position, restTip), 0.001f);
        }

        [Test]
        public void SettlesOutOfAPlateSphereAndKeepsThatAsRest()
        {
            var plate = new GameObject("Plate");
            plate.transform.SetParent(head.transform, false);
            Vector3 centre = tip.position + new Vector3(0.02f, 0f, 0f);
            const float radius = 0.05f;
            spring.SetExtraColliders(new[] { (plate.transform, centre, radius) });

            spring.Settle(90, 1f / 30f);
            Assert.Greater(Vector3.Distance(tip.position, centre), radius - 0.005f);

            spring.ResetPose();
            Assert.Greater(Vector3.Distance(tip.position, centre), radius - 0.005f, "the settled drape is the new rest");
        }

        [Test]
        public void PinnedJointHoldsRestWhileTheOthersSwing()
        {
            spring.PinJoints(p => p == root.position);
            Assert.AreEqual(1, spring.PinnedCount);
            Quaternion rootRest = root.localRotation;
            Quaternion midRest = root.GetChild(0).localRotation;

            head.transform.position += new Vector3(0.05f, 0f, 0f);
            spring.Simulate(StepDt);

            Assert.AreEqual(rootRest, root.localRotation);
            Assert.AreNotEqual(midRest, root.GetChild(0).localRotation);
        }

        [Test]
        public void TipLagsOnSmallMoveAndSettlesNearNewRest()
        {
            spring.Simulate(StepDt);
            Vector3 initialTip = tip.position;

            const float sideOffset = 0.05f;
            head.transform.position += new Vector3(sideOffset, 0f, 0f);
            Vector3 newRestTip = initialTip + new Vector3(sideOffset, 0f, 0f);

            spring.Simulate(StepDt);
            float firstStepDisplacement = Vector3.Distance(tip.position, initialTip);
            Assert.Less(firstStepDisplacement, sideOffset);

            for (int i = 1; i < 300; i++)
                spring.Simulate(StepDt);

            Assert.Less(Vector3.Distance(tip.position, newRestTip), 0.005f);
        }

        [Test]
        public void LargeHeadJumpResetsChainInOneStep()
        {
            spring.Simulate(StepDt);
            Vector3 initialTip = tip.position;

            var jump = new Vector3(5f, 0f, 0f);
            head.transform.position += jump;
            Vector3 expectedTip = initialTip + jump;

            spring.Simulate(StepDt);

            Assert.Less(Vector3.Distance(tip.position, expectedTip), 1e-5f);
        }

        [Test]
        public void ZoneScaleExtendsTipAndHoldsUnderSimulation()
        {
            const float zoneScale = 1.5f;
            float restDistance = Vector3.Distance(root.position, tip.position);
            HairZone zone = spring.ZoneOf(root);

            spring.SetZoneScales(
                zone == HairZone.Bangs ? zoneScale : 1f,
                zone == HairZone.Sides ? zoneScale : 1f,
                zone == HairZone.Back ? zoneScale : 1f,
                zone == HairZone.Locks ? zoneScale : 1f);

            Assert.AreEqual(restDistance * zoneScale, Vector3.Distance(root.position, tip.position), 0.001f);

            for (int i = 0; i < 60; i++)
                spring.Simulate(StepDt);

            Assert.AreEqual(restDistance * zoneScale, Vector3.Distance(root.position, tip.position), 0.002f);
        }

        [Test]
        public void ZoneScaleLengthensWithoutThickening()
        {
            HairZone zone = spring.ZoneOf(root);
            spring.SetZoneScales(
                zone == HairZone.Bangs ? 1.5f : 1f,
                zone == HairZone.Sides ? 1.5f : 1f,
                zone == HairZone.Back ? 1.5f : 1f,
                zone == HairZone.Locks ? 1.5f : 1f);

            Assert.AreEqual(1f, root.lossyScale.x, 1e-4f);
            Assert.AreEqual(1f, tip.lossyScale.x, 1e-4f);
        }

        [Test]
        public void ClassifiesBackAndBangsInBodyRootFrame()
        {
            var bodyRoot = new GameObject("BodyRoot");
            try
            {
                var testHead = new GameObject("Head");
                testHead.transform.SetParent(bodyRoot.transform, false);

                var backRoot = new GameObject("BackRoot");
                backRoot.transform.SetParent(testHead.transform, false);
                backRoot.transform.localPosition = new Vector3(0f, 0f, -0.05f);

                var bangRoot = new GameObject("BangRoot");
                bangRoot.transform.SetParent(testHead.transform, false);
                bangRoot.transform.localPosition = new Vector3(0f, 0f, 0.05f);
                var bangTip = new GameObject("BangTip");
                bangTip.transform.SetParent(bangRoot.transform, false);
                bangTip.transform.localPosition = new Vector3(0f, 0f, 0.02f);

                var testHair = new GameObject("TestHair");
                testHair.transform.SetParent(bodyRoot.transform, false);
                var testSpring = testHair.AddComponent<HairSpring>();
                var group = new HairSpringGroupConfig
                {
                    stiffness = Stiffness,
                    gravityPower = 0f,
                    gravityDir = Vector3.down,
                    drag = Drag,
                    hitRadius = HitRadius,
                    roots = new[] { backRoot.name, bangRoot.name },
                };
                testSpring.Init(
                    new[] { group },
                    1f,
                    new[] { backRoot.transform, bangRoot.transform },
                    bodyRoot.transform,
                    testHead.transform,
                    enableColliders: false);

                Assert.AreEqual(HairZone.Back, testSpring.ZoneOf(backRoot.transform));
                Assert.AreEqual(HairZone.Bangs, testSpring.ZoneOf(bangRoot.transform));
            }
            finally
            {
                Object.DestroyImmediate(bodyRoot);
            }
        }

        [Test]
        public void WalkingBodyBarelySweepsTheHairBack()
        {
            float free = WalkLag(withBody: false);
            float carried = WalkLag(withBody: true);
            Assert.Greater(free, 0.02f, "the head-only chain should trail a slow walk");
            Assert.Less(carried, free * 0.3f, $"body-carried lag {carried:0.000} m vs free {free:0.000} m");
        }

        [Test]
        public void HairRestingInsideABodySphereIsNotPushedOut()
        {
            var body = new GameObject("Body");
            try
            {
                var testHead = new GameObject("Head");
                testHead.transform.SetParent(body.transform, false);
                testHead.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                var neck = new GameObject("Neck");
                neck.transform.SetParent(body.transform, false);
                neck.transform.localPosition = new Vector3(0f, 1.5f - 0.19f - 0.028f, 0f); // its sphere centre 1 cm under the middle joint's tail
                var j0 = new GameObject("HairJoint-0");
                j0.transform.SetParent(testHead.transform, false);
                var j1 = new GameObject("HairJoint-1");
                j1.transform.SetParent(j0.transform, false);
                j1.transform.localPosition = new Vector3(0f, -SegmentLength, 0f);
                var j2 = new GameObject("HairJoint-2");
                j2.transform.SetParent(j1.transform, false);
                j2.transform.localPosition = new Vector3(0f, -SegmentLength, 0f);
                var testSpring = new GameObject("Hair").AddComponent<HairSpring>();
                testSpring.transform.SetParent(testHead.transform, false);
                var group = new HairSpringGroupConfig
                {
                    stiffness = Stiffness, gravityPower = 0f, gravityDir = Vector3.down, drag = Drag, hitRadius = HitRadius,
                    roots = new[] { j0.name },
                };
                testSpring.Init(new[] { group }, 1f, new[] { j0.transform }, body.transform, testHead.transform, neck.transform);

                Vector3 restTip = j2.transform.position;
                for (int i = 0; i < 60; i++) testSpring.Simulate(StepDt);
                Assert.Less(Vector3.Distance(j2.transform.position, restTip), 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        // tip distance from its rest spot after a second of walking at 1 m/s
        static float WalkLag(bool withBody)
        {
            var body = new GameObject("Body");
            try
            {
                var testHead = new GameObject("Head");
                testHead.transform.SetParent(body.transform, false);
                testHead.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                var j0 = new GameObject("HairJoint-0");
                j0.transform.SetParent(testHead.transform, false);
                var j1 = new GameObject("HairJoint-1");
                j1.transform.SetParent(j0.transform, false);
                j1.transform.localPosition = new Vector3(0f, -SegmentLength, 0f);
                var j2 = new GameObject("HairJoint-2");
                j2.transform.SetParent(j1.transform, false);
                j2.transform.localPosition = new Vector3(0f, -SegmentLength, 0f);

                var testSpring = new GameObject("Hair").AddComponent<HairSpring>();
                testSpring.transform.SetParent(testHead.transform, false);
                var group = new HairSpringGroupConfig
                {
                    stiffness = Stiffness, gravityPower = 0f, gravityDir = Vector3.down, drag = Drag, hitRadius = HitRadius,
                    roots = new[] { j0.name },
                };
                testSpring.Init(new[] { group }, 1f, new[] { j0.transform }, withBody ? body.transform : null, testHead.transform, enableColliders: false);

                Vector3 restOffset = j2.transform.position - body.transform.position;
                for (int i = 0; i < 60; i++)
                {
                    body.transform.position += new Vector3(0f, 0f, 1f * StepDt);
                    testSpring.Simulate(StepDt);
                }
                return Vector3.Distance(j2.transform.position - body.transform.position, restOffset);
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }
    }
}
