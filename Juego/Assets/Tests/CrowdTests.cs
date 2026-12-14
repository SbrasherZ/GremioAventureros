using System.Collections.Generic;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class CrowdTests
    {
        const float Dt = 0.05f, Speed = 1.4f, Tolerance = 0.03f;

        static CrowdBody At(float x, float z, int rank = CrowdTuning.IdleRank) => new CrowdBody { X = x, Z = z, Rank = rank };
        static readonly SpotFree Everywhere = (x, z, r) => true;

        // A wall along z = 0 with one opening of the given width around x = 0.
        static SpotFree Door(float width) => (x, z, r) =>
            System.Math.Abs(z) > 0.25f + r || System.Math.Abs(x) <= width * 0.5f - r;

        sealed class Run
        {
            public readonly List<CrowdBody> Bodies = new List<CrowdBody>();
            public readonly List<(CrowdBody Body, Walker Walker, float X, float Z, int Rank)> Walks =
                new List<(CrowdBody, Walker, float, float, int)>();
            public float WorstOverlap;
            public int Arrived;

            public CrowdBody Walk(float x, float z, float tx, float tz, int rank = CrowdTuning.IdleRank)
            {
                var body = At(x, z);
                Bodies.Add(body);
                Walks.Add((body, new Walker(), tx, tz, rank));
                return body;
            }

            public bool For(float seconds, SpotFree free)
            {
                for (float t = 0; t < seconds; t += Dt)
                {
                    Arrived = 0;
                    foreach (var w in Walks)
                        if (w.Walker.Step(w.Body, w.X, w.Z, true, w.Rank, Speed, Dt, Bodies, free)) Arrived++;
                    Crowd.Separate(Bodies, free);
                    WorstOverlap = System.Math.Max(WorstOverlap, Crowd.WorstOverlap(Bodies));
                    foreach (var b in Bodies)
                        Assert.IsTrue(b.Ghost || free(b.X, b.Z, CrowdTuning.ObstacleRadius - 0.01f), $"a body is inside a wall at {b.X:0.00}, {b.Z:0.00}");
                    if (Arrived == Walks.Count) return true;
                }
                return false;
            }

            public int Ghosted
            {
                get { int n = 0; foreach (var w in Walks) n += w.Walker.Ghosted; return n; }
            }
        }

        [Test]
        public void SeparatePushesApartBodiesOnTheSamePointAndNeverMovesAFixedOne()
        {
            var bodies = new List<CrowdBody>();
            for (int i = 0; i < 6; i++) bodies.Add(At(1f, 1f));
            var staff = At(1f, 1f);
            staff.Fixed = true;
            bodies.Add(staff);

            for (int i = 0; i < 20; i++) Crowd.Separate(bodies, Everywhere);

            Assert.LessOrEqual(Crowd.WorstOverlap(bodies), Tolerance);
            Assert.AreEqual(1f, staff.X);
            Assert.AreEqual(1f, staff.Z);
        }

        [Test]
        public void TheLowerRankGivesWayAndAWallMakesTheOtherTakeThePush()
        {
            var player = At(0f, 0.1f, CrowdTuning.PlayerRank);
            var idle = At(0.4f, 0.1f);
            Crowd.Separate(new[] { player, idle }, Everywhere);
            Assert.AreEqual(0f, player.X);
            Assert.GreaterOrEqual(idle.X, 0.55f);

            // The idle one has a wall at its back and nowhere to slide: the player is held instead.
            SpotFree corridor = (x, z, r) => x <= 0.4f && System.Math.Abs(z - 0.1f) < 0.01f;
            player.X = 0f;
            idle.X = 0.4f;
            Crowd.Separate(new[] { player, idle }, corridor);
            Assert.AreEqual(0.4f, idle.X, 1e-4f);
            Assert.Less(player.X, -0.1f);
        }

        [Test]
        public void TwoWalkingHeadOnPassEachOtherWithoutOverlapping()
        {
            var run = new Run();
            run.Walk(0f, 0f, 0f, 6f);
            run.Walk(0f, 6f, 0f, 0f);
            Assert.IsTrue(run.For(12f, Everywhere));
            Assert.LessOrEqual(run.WorstOverlap, Tolerance);
            Assert.AreEqual(0, run.Ghosted);
        }

        [Test]
        public void AWalkerGoesAroundSomeoneStandingAndAroundABoxInTheWay()
        {
            var run = new Run();
            run.Walk(0f, 0f, 0f, 8f);
            run.Bodies.Add(At(0f, 2f));
            SpotFree table = (x, z, r) => System.Math.Abs(x) > 1.2f + r || System.Math.Abs(z - 5f) > 0.4f + r;
            Assert.IsTrue(run.For(15f, table));
            Assert.LessOrEqual(run.WorstOverlap, Tolerance);
            Assert.AreEqual(0, run.Ghosted);
        }

        [Test]
        public void TwoSentToOneSpotEndSideBySide()
        {
            var run = new Run();
            var a = run.Walk(-3f, 0f, 0f, 0f);
            var b = run.Walk(3f, 0.1f, 0f, 0f);
            Assert.IsTrue(run.For(10f, Everywhere));
            Assert.IsTrue(run.For(2f, Everywhere)); // and they stay there
            Assert.LessOrEqual(run.WorstOverlap, Tolerance);
            float dx = a.X - b.X, dz = a.Z - b.Z;
            Assert.GreaterOrEqual(dx * dx + dz * dz, 0.5f * 0.5f);
        }

        [Test]
        public void TheOwnerOfASpotPushesAnIdlerOffIt()
        {
            var run = new Run();
            run.Bodies.Add(At(0f, 4f));
            var owner = run.Walk(0f, 0f, 0f, 4f, CrowdTuning.SpotRank);
            Assert.IsTrue(run.For(12f, Everywhere));
            Assert.AreEqual(4f, owner.Z, 1e-3f);
            Assert.LessOrEqual(run.WorstOverlap, Tolerance);
        }

        [Test]
        public void ACrowdGetsThroughADoorFromBothSides()
        {
            var run = new Run();
            for (int i = 0; i < 5; i++)
            {
                run.Walk(-1.4f + 0.7f * i, -2.5f, -1.4f + 0.7f * i, 2.5f);
                run.Walk(-1.4f + 0.7f * i, 2.5f, -1.4f + 0.7f * i, -2.5f);
            }
            Assert.IsTrue(run.For(60f, Door(1.2f)), $"only {run.Arrived} of {run.Walks.Count} got through");
        }

        [Test]
        public void SomeoneStandingInANarrowPassageNeverStopsAWalkerForGood()
        {
            var run = new Run();
            var plug = At(0f, 0f, CrowdTuning.PlayerRank);
            plug.Fixed = true;
            run.Bodies.Add(plug);
            run.Walk(0f, -2f, 0f, 2f);
            Assert.IsTrue(run.For(25f, Door(0.7f)));
            Assert.GreaterOrEqual(run.Ghosted, 1);
        }

        [Test]
        public void AHundredCrossingARoomAllArrive()
        {
            var run = new Run();
            for (int i = 0; i < 100; i++)
            {
                float x = i % 10, z = i / 10;
                run.Walk(x, z, 9f - x, 9f - z);
            }
            Assert.IsTrue(run.For(90f, Everywhere), $"only {run.Arrived} of 100 arrived");
        }

        [Test]
        public void AFarDestinationInsideAFenceWithItsGateOnTheOtherSideIsReachedWithoutCrossingTheFence()
        {
            // A 10 m yard around (0, 40), open only on its far side; the walk starts at the origin, 40 m before it.
            SpotFree yard = (x, z, r) =>
            {
                float dx = System.Math.Abs(x), dz = System.Math.Abs(z - 40f);
                bool onFence = System.Math.Max(dx, dz) < 5.1f + r && System.Math.Max(dx, dz) > 4.9f - r;
                return !onFence || (z > 40f && dx < 1.2f - r);
            };
            var run = new Run();
            run.Walk(0f, 0f, 1f, 39f);
            Assert.IsTrue(run.For(60f, yard));
            Assert.AreEqual(0, run.Ghosted);
        }

        [Test]
        public void SomeoneAgainstTheFenceFindsTheGateOnTheOtherSideOfTheYard()
        {
            // As the training ground: 4.7 m to each side, the 2.4 m gate to the east; the walker starts against the west side.
            SpotFree yard = (x, z, r) =>
            {
                float dx = System.Math.Abs(x), dz = System.Math.Abs(z);
                bool onFence = System.Math.Max(dx, dz) < 4.8f + r && System.Math.Max(dx, dz) > 4.6f - r;
                return !onFence || (x > 0f && dz < 1.2f - r);
            };
            var run = new Run();
            run.Walk(-5.1f, 0.1f, -2.8f, 0.4f);
            Assert.IsTrue(run.For(25f, yard));
            Assert.AreEqual(0, run.Ghosted);
        }

        [Test]
        public void APointOfPassageSomebodyIsWalkingOverIsPassedWithoutCircling()
        {
            var walker = At(0f, -2f);
            var other = At(0f, 0f);
            other.Moving = true;
            var bodies = new List<CrowdBody> { walker, other };
            var walk = new Walker();
            float t = 0f;
            while (t < 4f && !walk.Step(walker, 0f, 0f, false, CrowdTuning.IdleRank, Speed, Dt, bodies, Everywhere))
            {
                t += Dt;
                Crowd.Separate(bodies, Everywhere);
                other.X = 0f;
                other.Z = 0f;
            }
            Assert.Less(t, 2f);
            Assert.GreaterOrEqual(walker.Z, -CrowdTuning.WaypointShort - 0.01f); // not counted before getting there
        }

        [Test]
        public void ADestinationInsideAnObjectIsStillReached()
        {
            var run = new Run();
            var sleeper = run.Walk(0f, 0f, 0f, 5f);
            SpotFree house = (x, z, r) => System.Math.Abs(x) > 1f + r || System.Math.Abs(z - 5f) > 1f + r;
            for (float t = 0; t < 8f; t += Dt)
                if (run.Walks[0].Walker.Step(sleeper, 0f, 5f, true, CrowdTuning.IdleRank, Speed, Dt, run.Bodies, house)) break;
            Assert.AreEqual(5f, sleeper.Z, 1e-3f);
        }

        [Test]
        public void LargeCrowdSeparatesCleanlyWithoutOverlap()
        {
            var bodies = new List<CrowdBody>();
            for (int i = 0; i < 64; i++)
                bodies.Add(At((i % 8) * 0.25f, (i / 8) * 0.25f));
            for (int k = 0; k < 20; k++) Crowd.Separate(bodies, Everywhere);
            for (int i = 0; i < bodies.Count; i++)
                for (int j = i + 1; j < bodies.Count; j++)
                    Assert.IsFalse(bodies[i].Overlaps(bodies[j].X - 0.01f * (bodies[j].X - bodies[i].X), bodies[j].Z - 0.01f * (bodies[j].Z - bodies[i].Z), bodies[j].Radius * 0.95f),
                        $"pair {i},{j} still deeply overlapping");
        }
    }
}
