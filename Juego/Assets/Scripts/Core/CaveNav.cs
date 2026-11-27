using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    /// <summary>
    /// Tuning constants for cave navigation flow fields and line-of-sight sampling.
    /// </summary>
    public static class CaveNavTuning
    {
        public const int FlowRadius = 70;
        public const float RebuildSeconds = 0.4f;
        public const float LineSampleStep = 0.5f; // fraction of CaveMap.CellSize per sample
        public const float EyeHeight = 1.6f;
        public const float TargetHeight = 1.2f;
        public const float TallGrassSpotRange = 6f;
    }

    /// <summary>
    /// Distance field over walkable CaveMap cells toward one goal cell, built by breadth-first search.
    /// </summary>
    public sealed class CaveFlow
    {
        static readonly (int dx, int dz)[] Dir8 =
        {
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1),
        };

        readonly CaveMap map;
        readonly int[] dist;

        public (int X, int Z) Goal { get; }
        public int MaxRadius { get; }
        public int Width => map.Width;
        public int Height => map.Height;

        public CaveFlow(CaveMap map, int goalX, int goalZ, int maxRadius = CaveNavTuning.FlowRadius)
        {
            this.map = map ?? throw new ArgumentNullException(nameof(map));
            Goal = (goalX, goalZ);
            MaxRadius = Math.Max(0, maxRadius);
            dist = new int[map.Width * map.Height];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;

            if (!map.Walkable(goalX, goalZ)) return;

            var queue = new Queue<(int X, int Z)>();
            dist[goalZ * map.Width + goalX] = 0;
            queue.Enqueue((goalX, goalZ));

            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                int d = dist[cz * map.Width + cx];
                if (d >= MaxRadius) continue;

                for (int i = 0; i < Dir8.Length; i++)
                {
                    var (dx, dz) = Dir8[i];
                    int nx = cx + dx;
                    int nz = cz + dz;
                    if (!map.Walkable(nx, nz)) continue;
                    // Never cut a rock corner on diagonal steps.
                    if (dx != 0 && dz != 0 && (!map.Walkable(cx + dx, cz) || !map.Walkable(cx, cz + dz))) continue;
                    int nIdx = nz * map.Width + nx;
                    if (dist[nIdx] >= 0) continue;
                    dist[nIdx] = d + 1;
                    queue.Enqueue((nx, nz));
                }
            }
        }

        public static CaveFlow Build(CaveMap map, (int X, int Z) goal, int maxRadius = CaveNavTuning.FlowRadius) =>
            new CaveFlow(map, goal.X, goal.Z, maxRadius);

        /// <summary>
        /// Steps from (x, z) to the goal in cells, or -1 if unreachable within MaxRadius.
        /// </summary>
        public int DistanceAt(int x, int z) => map.InBounds(x, z) ? dist[z * map.Width + x] : -1;

        /// <summary>
        /// Neighbouring cell (8 directions, never cutting a rock corner) one step closer to the goal,
        /// or (x, z) itself when unreachable or already at the goal.
        /// </summary>
        public (int X, int Z) Next(int x, int z)
        {
            int cur = DistanceAt(x, z);
            if (cur <= 0) return (x, z);

            int want = cur - 1;
            var best = (x, z);
            int bestGoalDistSq = int.MaxValue;

            for (int i = 0; i < Dir8.Length; i++)
            {
                var (dx, dz) = Dir8[i];
                int nx = x + dx;
                int nz = z + dz;
                if (DistanceAt(nx, nz) != want) continue;
                // Never cut a rock corner on diagonal steps.
                if (dx != 0 && dz != 0 && (!map.Walkable(x + dx, z) || !map.Walkable(x, z + dz))) continue;
                int gdx = Goal.X - nx;
                int gdz = Goal.Z - nz;
                int gSq = gdx * gdx + gdz * gdz;
                if (gSq < bestGoalDistSq)
                {
                    bestGoalDistSq = gSq;
                    best = (nx, nz);
                }
            }
            return best;
        }
    }

    /// <summary>
    /// Pure cave navigation queries over CaveMap.
    /// </summary>
    public static class CaveNav
    {
        /// <summary>
        /// True when a straight walk between two world points stays on walkable cells (sampled every half cell).
        /// </summary>
        public static bool ClearLine(CaveMap map, (float X, float Z) from, (float X, float Z) to) =>
            ClearLine(map, from.X, from.Z, to.X, to.Z);

        /// <summary>
        /// True when a straight walk between two world points stays on walkable cells (sampled every half cell).
        /// </summary>
        public static bool ClearLine(CaveMap map, float fromX, float fromZ, float toX, float toZ) =>
            ClearSegment(map, fromX, fromZ, toX, toZ, sightOnly: false);

        /// <summary>
        /// True when a straight sightline from the first point (observer) to the second point (target) hits no
        /// sight-blocking cell (sampled every half cell). When map.Relief is true, the ray runs from ground plus
        /// EyeHeight at the first point to ground plus TargetHeight at the second and is blocked if interpolated
        /// ground rises above the ray at any sample.
        /// </summary>
        public static bool ClearSight(CaveMap map, (float X, float Z) from, (float X, float Z) to) =>
            ClearSight(map, from.X, from.Z, to.X, to.Z);

        /// <summary>
        /// True when a straight sightline from the first point (observer) to the second point (target) hits no
        /// sight-blocking cell (sampled every half cell). When map.Relief is true, the ray runs from ground plus
        /// EyeHeight at the first point to ground plus TargetHeight at the second and is blocked if interpolated
        /// ground rises above the ray at any sample.
        /// </summary>
        public static bool ClearSight(CaveMap map, float fromX, float fromZ, float toX, float toZ) =>
            ClearSegment(map, fromX, fromZ, toX, toZ, sightOnly: true);

        /// <summary>
        /// True when the observer can spot the target: requires ClearSight from observer to target, and if the
        /// target is standing in TallGrass, also requires horizontal distance within TallGrassSpotRange.
        /// Observer-to-target argument order matters: EyeHeight is applied at observer, TargetHeight at target,
        /// and only the target's cell is checked for TallGrass concealment.
        /// </summary>
        public static bool CanSpot(ForestMap forestMap, (float X, float Z) observer, (float X, float Z) target) =>
            CanSpot(forestMap, observer.X, observer.Z, target.X, target.Z);

        /// <summary>
        /// True when the observer can spot the target: requires ClearSight from observer to target, and if the
        /// target is standing in TallGrass, also requires horizontal distance within TallGrassSpotRange.
        /// Observer-to-target argument order matters: EyeHeight is applied at observer, TargetHeight at target,
        /// and only the target's cell is checked for TallGrass concealment.
        /// </summary>
        public static bool CanSpot(ForestMap forestMap, float observerX, float observerZ, float targetX, float targetZ)
        {
            if (forestMap == null) throw new ArgumentNullException(nameof(forestMap));
            if (forestMap.Nav == null) throw new ArgumentNullException(nameof(forestMap.Nav));
            var nav = forestMap.Nav;
            var (tx, tz) = nav.WorldToCell(targetX, targetZ);
            if (forestMap.At(tx, tz) == ForestGround.TallGrass)
            {
                float dx = targetX - observerX;
                float dz = targetZ - observerZ;
                float range = CaveNavTuning.TallGrassSpotRange;
                if (dx * dx + dz * dz > range * range) return false;
            }
            return ClearSight(nav, observerX, observerZ, targetX, targetZ);
        }

        static bool ClearSegment(CaveMap map, float fromX, float fromZ, float toX, float toZ, bool sightOnly)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            float dx = toX - fromX;
            float dz = toZ - fromZ;
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            float step = Math.Max(0.05f, map.CellSize * CaveNavTuning.LineSampleStep);
            if (dist <= 1e-5f)
            {
                var (cx, cz) = map.WorldToCell(fromX, fromZ);
                return sightOnly ? !map.BlocksSight(cx, cz) : map.Walkable(cx, cz);
            }

            bool checkRelief = sightOnly && map.Relief;
            float startY = 0f, endY = 0f;
            if (checkRelief)
            {
                startY = Relief.GroundHeight(map, fromX, fromZ) + CaveNavTuning.EyeHeight;
                endY = Relief.GroundHeight(map, toX, toZ) + CaveNavTuning.TargetHeight;
            }

            int steps = Math.Max(1, (int)Math.Ceiling(dist / step));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float sx = fromX + dx * t;
                float sz = fromZ + dz * t;
                var (cx, cz) = map.WorldToCell(sx, sz);
                if (sightOnly ? map.BlocksSight(cx, cz) : !map.Walkable(cx, cz)) return false;
                if (checkRelief)
                {
                    float lineY = startY + (endY - startY) * t;
                    if (Relief.GroundHeight(map, sx, sz) > lineY) return false;
                }
            }
            return true;
        }
    }
}
