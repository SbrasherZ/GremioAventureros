using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    // The two-bone IK the goblins' elbows and knees are solved with (Game/TwoBoneIk.cs).
    public class TwoBoneIkTests
    {
        const float Upper = 0.3f, Lower = 0.25f;

        [Test]
        public void ReachesATargetInRangeWithBothSegmentsTheirLength()
        {
            var root = new Vector3(0.2f, 1.4f, 0);
            var target = root + new Vector3(0.1f, -0.35f, 0.2f);
            var (joint, end) = TwoBoneIk.Solve(root, target, Vector3.back, Upper, Lower);
            Assert.That(Vector3.Distance(end, target), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(root, joint), Is.EqualTo(Upper).Within(1e-4f));
            Assert.That(Vector3.Distance(joint, end), Is.EqualTo(Lower).Within(1e-4f));
        }

        [Test]
        public void BendsTowardTheHint()
        {
            var root = Vector3.zero;
            var target = new Vector3(0, -0.4f, 0);
            foreach (var hint in new[] { Vector3.forward, Vector3.back, Vector3.right, new Vector3(0.3f, -1, 1) })
            {
                var (joint, _) = TwoBoneIk.Solve(root, target, hint, Upper, Lower);
                var across = Vector3.ProjectOnPlane(joint - root, target - root);
                Assert.That(Vector3.Dot(across, Vector3.ProjectOnPlane(hint, target - root)), Is.GreaterThan(0), $"hint {hint}");
            }
        }

        [Test]
        public void OutOfReachPointsStraightAtTheTarget()
        {
            var root = Vector3.zero;
            var target = new Vector3(1, -1, 0.5f);
            var (joint, end) = TwoBoneIk.Solve(root, target, Vector3.forward, Upper, Lower);
            var dir = target.normalized;
            Assert.That(Vector3.Distance(end, dir * (Upper + Lower)), Is.LessThan(1e-3f));
            Assert.That(Vector3.Distance(joint, dir * Upper), Is.LessThan(1e-3f));
        }
    }
}
