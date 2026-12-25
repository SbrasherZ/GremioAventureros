using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    /// <summary>Numbers for characters that never share a spot: sizes, who gives way and how a blocked walker gets free.</summary>
    public static class CrowdTuning
    {
        public const float BodyRadius = 0.28f;      // a standing character, as the others see it
        public const float ObstacleRadius = 0.24f;  // against walls and objects: two still pass through a 1.2 m door
        public const float BossRadius = 0.35f;

        // The lower rank gives way when two overlap; equal ranks share the push.
        public const int IdleRank = 1;
        public const int WalkRank = 2;
        public const int SpotRank = 3;     // standing on, or walking to, a place that is its own (the counter line)
        public const int ShoveRank = 4;    // blocked for a while: pushes the rest out of its way
        public const int PlayerRank = 100; // the player gives way only to someone pinned against a wall

        public const int SeparateIterations = 8;
        public const float MaxSubStep = 0.2f;    // metres: a long frame never jumps over a body or a wall
        public const float LookAhead = 0.5f;
        public const float SettleRadius = 1.0f;  // a taken destination counts as reached this close to it
        public const float WaypointReach = 0.8f; // a point of passage is also passed level with it, this far to a side
        public const float WaypointShort = 0.1f; // never counted as passed more than this before it (a doorway is a boundary)
        public const float DetourReach = 0.3f;
        public const float Doorstep = 3.0f;      // a destination inside an object (a house, a tent) opens the objects this close to it
        public const float ReplanSeconds = 1.0f;
        public const float RetargetMetres = 0.5f; // a destination that moved this far is planned again
        public const float StuckWindow = 1.0f;
        public const float StuckMetres = 0.25f;  // less than this in a whole window is blocked
        public const int GhostAfterWindows = 3;  // blocked this many windows: walks through for a moment
        public const float GhostSeconds = 1.8f;
        public const float LateFactor = 3f;      // a leg that takes this many times its straight walk, plus the grace, ghosts too
        public const float LateGraceSeconds = 10f;
        public const float DetourFactor = 1.5f;  // time allowed over a planned way round, plus the same grace
        public const float PathCell = 0.3f;
        public const float PathMargin = 7f;      // metres around the box of start and goal that the path may use
        public const int PathMaxCells = 12000;
        public const float WidePathMargin = 16f; // second try when that finds no way: a gate on the far side of a yard
        public const int WidePathMaxCells = 30000;
        public const float PathGreed = 1.3f;    // over 1, long ways cost far fewer cells and may be up to this much longer
    }

    /// <summary>True where a body of this radius touches no wall or object.</summary>
    public delegate bool SpotFree(float x, float z, float radius);

    /// <summary>A character on the floor: a disc that no other disc may overlap.</summary>
    public sealed class CrowdBody
    {
        public float X, Z;
        public float Radius = CrowdTuning.BodyRadius;
        public int Rank = CrowdTuning.IdleRank;
        public bool Fixed;   // never moves (staff behind a counter)
        public bool Ghost;   // passes through others for a moment, to get free
        public bool Moving;

        public bool Overlaps(float x, float z, float radius)
        {
            float dx = x - X, dz = z - Z, min = radius + Radius;
            return dx * dx + dz * dz < min * min;
        }
    }

    public static class Crowd
    {
        const int SweepThreshold = 24;
        [ThreadStatic] static CrowdBody[] sweepBuf;

        /// <summary>Pushes overlapping bodies apart without putting any into a wall.</summary>
        public static void Separate(IReadOnlyList<CrowdBody> bodies, SpotFree free, int iterations = CrowdTuning.SeparateIterations)
        {
            int count = bodies.Count;
            if (count <= 1) return;
            if (count > SweepThreshold)
            {
                SeparateSweep(bodies, count, free, iterations);
                return;
            }
            for (int it = 0; it < iterations; it++)
            {
                bool any = false;
                for (int i = 0; i < count; i++)
                {
                    var a = bodies[i];
                    if (a.Ghost) continue;
                    for (int j = i + 1; j < count; j++)
                    {
                        var b = bodies[j];
                        if (b.Ghost || (a.Fixed && b.Fixed)) continue;
                        if (ResolvePair(a, b, i, j, free)) any = true;
                    }
                }
                if (!any) return;
            }
        }

        static void SeparateSweep(IReadOnlyList<CrowdBody> bodies, int count, SpotFree free, int iterations)
        {
            if (sweepBuf == null || sweepBuf.Length < count) sweepBuf = new CrowdBody[Math.Max(64, count)];
            float maxR = 0f;
            for (int i = 0; i < count; i++)
            {
                var b = bodies[i];
                sweepBuf[i] = b;
                if (b.Radius > maxR) maxR = b.Radius;
            }
            for (int it = 0; it < iterations; it++)
            {
                for (int i = 1; i < count; i++)
                {
                    var key = sweepBuf[i];
                    float kx = key.X;
                    int p = i - 1;
                    while (p >= 0 && sweepBuf[p].X > kx) { sweepBuf[p + 1] = sweepBuf[p]; p--; }
                    sweepBuf[p + 1] = key;
                }
                bool any = false;
                for (int i = 0; i < count; i++)
                {
                    var a = sweepBuf[i];
                    if (a.Ghost) continue;
                    float limit = a.Radius + maxR + 0.5f;
                    for (int j = i + 1; j < count; j++)
                    {
                        var b = sweepBuf[j];
                        if (b.X - a.X >= limit) break;
                        if (b.Ghost || (a.Fixed && b.Fixed)) continue;
                        if (ResolvePair(a, b, i, j, free)) any = true;
                    }
                }
                if (!any) return;
            }
        }

        static bool ResolvePair(CrowdBody a, CrowdBody b, int i, int j, SpotFree free)
        {
            float dx = b.X - a.X, dz = b.Z - a.Z, min = a.Radius + b.Radius;
            float sq = dx * dx + dz * dz;
            if (sq >= min * min - 1e-6f) return false;
            float d = (float)Math.Sqrt(sq);
            if (d > 1e-4f) { dx /= d; dz /= d; }
            else // exactly on top of each other: any direction, but always the same one for this pair
            {
                double angle = i * 2.399963 + j;
                dx = (float)Math.Cos(angle);
                dz = (float)Math.Sin(angle);
            }
            float push = min - d;
            float shareA = a.Fixed ? 0f : b.Fixed ? 1f : a.Rank == b.Rank ? 0.5f : a.Rank < b.Rank ? 1f : 0f;
            float pushA = push * shareA, pushB = push - pushA;
            // What one cannot give (a wall behind it) the other takes.
            if (pushA > 0f && !Shift(a, -dx, -dz, pushA, free)) { pushB += pushA; pushA = 0f; }
            if (pushB > 0f && !Shift(b, dx, dz, pushB, free) && pushA <= 0f && !a.Fixed) Shift(a, -dx, -dz, pushB, free);
            return true;
        }

        // Straight, then sliding to either side; a body already inside something (a doorstep) may move anywhere.
        static bool Shift(CrowdBody body, float dx, float dz, float push, SpotFree free)
        {
            if (body.Fixed) return false;
            float radius = Math.Min(body.Radius, CrowdTuning.ObstacleRadius);
            bool inside = free != null && !free(body.X, body.Z, radius);
            for (int k = 0; k < 3; k++)
            {
                float ux = k == 0 ? dx : k == 1 ? -dz : dz;
                float uz = k == 0 ? dz : k == 1 ? dx : -dx;
                float x = body.X + ux * push, z = body.Z + uz * push;
                if (!inside && free != null && !free(x, z, radius)) continue;
                body.X = x;
                body.Z = z;
                return true;
            }
            return false;
        }

        /// <summary>The deepest overlap in metres among bodies that are not passing through.</summary>
        public static float WorstOverlap(IReadOnlyList<CrowdBody> bodies)
        {
            float worst = 0f;
            for (int i = 0; i < bodies.Count; i++)
                for (int j = i + 1; j < bodies.Count; j++)
                {
                    CrowdBody a = bodies[i], b = bodies[j];
                    if (a.Ghost || b.Ghost) continue;
                    float dx = b.X - a.X, dz = b.Z - a.Z;
                    worst = Math.Max(worst, a.Radius + b.Radius - (float)Math.Sqrt(dx * dx + dz * dz));
                }
            return worst;
        }
    }

    /// <summary>
    /// How one character walks to a point: around objects along a grid path, around others keeping to its right, beside a
    /// destination somebody else stands on, and, blocked for too long, through them for a moment so nobody stays stuck.
    /// </summary>
    public sealed class Walker
    {
        // Degrees off the wanted direction, tried in order: positive is to the walker's right.
        static readonly float[] Angles = { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 110f, -110f };
        static readonly float[] AngleCos = Array.ConvertAll(Angles, d => (float)Math.Cos(d * Math.PI / 180.0));
        static readonly float[] AngleSin = Array.ConvertAll(Angles, d => (float)Math.Sin(d * Math.PI / 180.0));

        readonly List<(float X, float Z)> path = new List<(float X, float Z)>();
        float legX, legZ, goalX, goalZ, planX, planZ, replanIn, windowTime, windowX, windowZ, legTime, legBudget, ghostLeft;
        int blockedWindows, legGhosts;
        bool hasGoal, needPlan;

        // Open's inputs for the current Step, kept in fields so its delegate is made once per walker, not per step.
        readonly SpotFree open;
        CrowdBody openBody;
        SpotFree openFree;
        float openTx, openTz;
        bool startBlocked, targetBlocked;

        public Walker() => open = Open;

        // Passing through goes through characters first; only a second time on the same leg, through objects too.
        bool Open(float x, float z, float r) => openFree == null || (openBody.Ghost && legGhosts > 1) || startBlocked || openFree(x, z, r)
            || (targetBlocked && Distance(x, z, openTx, openTz) < CrowdTuning.Doorstep);

        /// <summary>Times this walker had to pass through somebody or something to get free.</summary>
        public int Ghosted { get; private set; }

        /// <summary>
        /// Moves body towards the target for dt seconds. True once there: on the point itself, or beside it when someone who
        /// will not give way stands on it. final is false for a point of passage; holdRank is the rank it will stand there with.
        /// </summary>
        public bool Step(CrowdBody body, float tx, float tz, bool final, int holdRank, float speed, float dt,
            IReadOnlyList<CrowdBody> others, SpotFree free)
        {
            if (!hasGoal || Distance(tx, tz, goalX, goalZ) > CrowdTuning.RetargetMetres) Restart(body, tx, tz, speed);
            goalX = tx;
            goalZ = tz;
            float left = Distance(body.X, body.Z, tx, tz);
            if (left <= 1e-4f) return Arrive(body, tx, tz, holdRank);
            // Passing beside is enough for a point of passage: insisting on it while somebody walks over it means circling.
            if (final ? left <= CrowdTuning.SettleRadius && Taken(body, tx, tz, holdRank, others)
                : left <= CrowdTuning.WaypointReach && Level(body, tx, tz))
            {
                Stand(body, holdRank);
                return true;
            }
            if (speed <= 0f || dt <= 0f) return false;

            Watch(body, speed, dt);
            body.Ghost = ghostLeft > 0f;
            body.Moving = true;
            body.Rank = Math.Max(holdRank, blockedWindows > 0 ? CrowdTuning.ShoveRank : CrowdTuning.WalkRank);

            float radius = CrowdTuning.ObstacleRadius;
            targetBlocked = free != null && !free(tx, tz, radius);
            startBlocked = free != null && !free(body.X, body.Z, radius);
            openBody = body;
            openFree = free;
            openTx = tx;
            openTz = tz;

            replanIn -= dt;
            if (needPlan && replanIn <= 0f)
            {
                needPlan = false;
                replanIn = CrowdTuning.ReplanSeconds;
                path.Clear();
                if (!startBlocked && !GridPath.Clear(body.X, body.Z, tx, tz, radius, open)
                    && GridPath.Find(body.X, body.Z, tx, tz, radius, open, path))
                {
                    // A way round is longer than the straight walk the time allowed was reckoned on.
                    float way = 0f, fx = body.X, fz = body.Z;
                    foreach (var (px, pz) in path)
                    {
                        way += Distance(fx, fz, px, pz);
                        (fx, fz) = (px, pz);
                    }
                    way += Distance(fx, fz, tx, tz);
                    legBudget = Math.Max(legBudget, legTime + way / speed * CrowdTuning.DetourFactor + CrowdTuning.LateGraceSeconds);
                }
                planX = tx;
                planZ = tz;
            }
            else if (Distance(planX, planZ, tx, tz) > CrowdTuning.RetargetMetres)
            {
                needPlan = true;
                legTime = 0f; // a destination that walks (the one being followed) is not a walk that takes too long
            }

            float remaining = speed * dt;
            while (remaining > 1e-5f)
            {
                while (path.Count > 0 && Distance(body.X, body.Z, path[0].X, path[0].Z) < CrowdTuning.DetourReach) path.RemoveAt(0);
                bool last = path.Count == 0;
                float ax = last ? tx : path[0].X, az = last ? tz : path[0].Z;
                float dist = Distance(body.X, body.Z, ax, az);
                float step = Math.Min(Math.Min(remaining, CrowdTuning.MaxSubStep), dist);
                if (step <= 1e-5f) break;
                float dx = (ax - body.X) / dist, dz = (az - body.Z) / dist;
                float probe = Math.Min(dist, Math.Max(step, CrowdTuning.LookAhead));
                float toGoal = Distance(body.X, body.Z, tx, tz);
                float rightOfWay = final && toGoal < CrowdTuning.SettleRadius ? toGoal : float.MaxValue;
                // An object dead ahead that the plan did not foresee (a leg too long to plan whole): plan again from here.
                if (!Open(body.X + dx * probe, body.Z + dz * probe, radius)) needPlan = true;
                if (!Choose(body, dx, dz, step, probe, others, open, (tx, tz, holdRank, rightOfWay), out float nx, out float nz))
                {
                    needPlan = true;
                    break;
                }
                body.X = nx;
                body.Z = nz;
                remaining -= step;
                if (last && Distance(nx, nz, tx, tz) <= 1e-4f) return Arrive(body, tx, tz, holdRank);
            }
            return false;
        }

        /// <summary>Forgets the leg (the character was moved or is doing something else).</summary>
        public void Reset(CrowdBody body)
        {
            hasGoal = false;
            ghostLeft = 0f;
            blockedWindows = 0;
            path.Clear();
            body.Ghost = false;
        }

        void Restart(CrowdBody body, float tx, float tz, float speed)
        {
            hasGoal = true;
            needPlan = true;
            legX = body.X;
            legZ = body.Z;
            replanIn = 0f;
            path.Clear();
            windowTime = legTime = 0f;
            windowX = body.X;
            windowZ = body.Z;
            blockedWindows = legGhosts = 0;
            legBudget = Distance(body.X, body.Z, tx, tz) / Math.Max(0.1f, speed) * CrowdTuning.LateFactor + CrowdTuning.LateGraceSeconds;
        }

        // Come as far along the leg as the point itself.
        bool Level(CrowdBody body, float tx, float tz)
        {
            float length = Distance(legX, legZ, tx, tz);
            return length < 1e-3f
                || ((body.X - legX) * (tx - legX) + (body.Z - legZ) * (tz - legZ)) / length >= length - CrowdTuning.WaypointShort;
        }

        // Blocked: first plan again and shove, then pass through for a moment.
        void Watch(CrowdBody body, float speed, float dt)
        {
            if (ghostLeft > 0f)
            {
                ghostLeft -= dt;
                return;
            }
            legTime += dt;
            windowTime += dt;
            if (windowTime >= CrowdTuning.StuckWindow)
            {
                float moved = Distance(body.X, body.Z, windowX, windowZ);
                blockedWindows = moved < Math.Min(CrowdTuning.StuckMetres, speed * windowTime * 0.5f) ? blockedWindows + 1 : 0;
                if (blockedWindows > 0) needPlan = true;
                windowTime = 0f;
                windowX = body.X;
                windowZ = body.Z;
            }
            if (blockedWindows >= CrowdTuning.GhostAfterWindows || legTime > legBudget)
            {
                Ghosted++;
                legGhosts++;
                ghostLeft = CrowdTuning.GhostSeconds;
                blockedWindows = 0;
                legTime = 0f;
                path.Clear();
                needPlan = true;
                replanIn = CrowdTuning.GhostSeconds;
            }
        }

        // The first direction that is open and walks into nobody; failing that, straight at whoever is there (they get pushed).
        static bool Choose(CrowdBody body, float dx, float dz, float step, float probe, IReadOnlyList<CrowdBody> others,
            SpotFree open, (float X, float Z, int Rank, float RightOfWay) goal, out float nx, out float nz)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < Angles.Length; i++)
                {
                    float cos = AngleCos[i], sin = AngleSin[i];
                    float ux = dx * cos + dz * sin, uz = dz * cos - dx * sin;
                    nx = body.X + ux * step;
                    nz = body.Z + uz * step;
                    if (!open(nx, nz, CrowdTuning.ObstacleRadius)) continue;
                    if (pass == 0)
                    {
                        float px = body.X + ux * probe, pz = body.Z + uz * probe;
                        if (!open(px, pz, CrowdTuning.ObstacleRadius) || Into(body, nx, nz, px, pz, others, goal)) continue;
                    }
                    return true;
                }
            }
            nx = body.X;
            nz = body.Z;
            return false;
        }

        // Not steered around: those it may shove; whoever stands on its own spot with less right to it; and, finishing a walk,
        // whoever is farther from the destination (or two sent to one point would circle each other).
        static bool Into(CrowdBody body, float nx, float nz, float px, float pz, IReadOnlyList<CrowdBody> others,
            (float X, float Z, int Rank, float RightOfWay) goal)
        {
            if (body.Ghost || others == null) return false;
            for (int i = 0; i < others.Count; i++)
            {
                var o = others[i];
                if (o == body || o.Ghost || (body.Rank >= CrowdTuning.ShoveRank && o.Rank < body.Rank && !o.Fixed)) continue;
                if (!o.Overlaps(px, pz, body.Radius) && !o.Overlaps(nx, nz, body.Radius)) continue;
                if (!o.Fixed && !o.Moving && o.Rank < goal.Rank && o.Overlaps(goal.X, goal.Z, body.Radius)) continue;
                if (!o.Fixed && o.Moving && Distance(o.X, o.Z, goal.X, goal.Z) > goal.RightOfWay) continue;
                // Walking away from someone already touching is always allowed.
                if (Distance(nx, nz, o.X, o.Z) > Distance(body.X, body.Z, o.X, o.Z)) continue;
                return true;
            }
            return false;
        }

        static bool Taken(CrowdBody body, float x, float z, int holdRank, IReadOnlyList<CrowdBody> others)
        {
            if (others == null) return false;
            for (int i = 0; i < others.Count; i++)
            {
                var o = others[i];
                if (o != body && !o.Ghost && (o.Fixed || (!o.Moving && o.Rank >= holdRank)) && o.Overlaps(x, z, body.Radius)) return true;
            }
            return false;
        }

        bool Arrive(CrowdBody body, float tx, float tz, int holdRank)
        {
            body.X = tx;
            body.Z = tz;
            Stand(body, holdRank);
            return true;
        }

        void Stand(CrowdBody body, int holdRank)
        {
            body.Moving = false;
            body.Rank = holdRank;
            body.Ghost = false;
            ghostLeft = 0f;
            blockedWindows = legGhosts = 0;
            windowTime = legTime = 0f;
            windowX = body.X;
            windowZ = body.Z;
        }

        static float Distance(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx, dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }
    }

    /// <summary>A* over a grid laid on the fly between two points: only the cells it visits are asked about.</summary>
    public static class GridPath
    {
        static readonly (int X, int Z)[] Around = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

        /// <summary>True when a straight walk between the points touches nothing.</summary>
        public static bool Clear(float ax, float az, float bx, float bz, float radius, SpotFree free)
        {
            float dx = bx - ax, dz = bz - az;
            float length = (float)Math.Sqrt(dx * dx + dz * dz);
            int samples = (int)Math.Ceiling(length / radius);
            for (int i = 1; i <= samples; i++)
                if (!free(ax + dx * i / samples, az + dz * i / samples, radius)) return false;
            return true;
        }

        /// <summary>Fills result with the points to pass through before the goal; false (and empty) when no way was found.</summary>
        public static bool Find(float ax, float az, float bx, float bz, float radius, SpotFree free, List<(float X, float Z)> result) =>
            Search(ax, az, bx, bz, radius, free, result, CrowdTuning.PathMargin, CrowdTuning.PathMaxCells)
            || Search(ax, az, bx, bz, radius, free, result, CrowdTuning.WidePathMargin, CrowdTuning.WidePathMaxCells);

        static bool Search(float ax, float az, float bx, float bz, float radius, SpotFree free, List<(float X, float Z)> result,
            float metres, int maxCells)
        {
            result.Clear();
            const float Cell = CrowdTuning.PathCell;
            int gx = (int)Math.Round((bx - ax) / Cell), gz = (int)Math.Round((bz - az) / Cell);
            int margin = (int)(metres / Cell);
            int minX = Math.Min(0, gx) - margin, maxX = Math.Max(0, gx) + margin;
            int minZ = Math.Min(0, gz) - margin, maxZ = Math.Max(0, gz) + margin;

            var cost = new Dictionary<(int, int), float> { [(0, 0)] = 0f };
            var from = new Dictionary<(int, int), (int, int)>();
            var open = new Dictionary<(int, int), bool>();
            var heap = new List<(float Score, int X, int Z)>();
            bool Free(int x, int z)
            {
                if (!open.TryGetValue((x, z), out bool ok)) open[(x, z)] = ok = free(ax + x * Cell, az + z * Cell, radius);
                return ok;
            }
            float Estimate(int x, int z)
            {
                int dx = Math.Abs(x - gx), dz = Math.Abs(z - gz);
                return (Math.Max(dx, dz) + 0.4142f * Math.Min(dx, dz)) * CrowdTuning.PathGreed;
            }

            Push(heap, (Estimate(0, 0), 0, 0));
            int visited = 0;
            while (heap.Count > 0 && visited++ < maxCells)
            {
                var (score, x, z) = Pop(heap);
                if (score > cost[(x, z)] + Estimate(x, z) + 1e-3f) continue; // an older, worse entry
                if (Math.Abs(x - gx) <= 1 && Math.Abs(z - gz) <= 1)
                {
                    var cells = new List<(float X, float Z)>();
                    for (var at = (x, z); at != (0, 0); at = from[at]) cells.Add((ax + at.Item1 * Cell, az + at.Item2 * Cell));
                    cells.Reverse();
                    // Keep only the corners: from each point, the farthest one reachable in a straight line.
                    float fx = ax, fz = az;
                    for (int i = 0; i < cells.Count;)
                    {
                        int far = i;
                        while (far + 1 < cells.Count && Clear(fx, fz, cells[far + 1].X, cells[far + 1].Z, radius, free)) far++;
                        result.Add(cells[far]);
                        (fx, fz) = cells[far];
                        i = far + 1;
                    }
                    return true;
                }
                foreach (var (ox, oz) in Around)
                {
                    int nx = x + ox, nz = z + oz;
                    if (nx < minX || nx > maxX || nz < minZ || nz > maxZ || !Free(nx, nz)) continue;
                    if (ox != 0 && oz != 0 && (!Free(x + ox, z) || !Free(x, z + oz))) continue; // never cut a corner
                    float next = cost[(x, z)] + (ox != 0 && oz != 0 ? 1.4142f : 1f);
                    if (cost.TryGetValue((nx, nz), out float had) && had <= next) continue;
                    cost[(nx, nz)] = next;
                    from[(nx, nz)] = (x, z);
                    Push(heap, (next + Estimate(nx, nz), nx, nz));
                }
            }
            return false;
        }

        static void Push(List<(float Score, int X, int Z)> heap, (float Score, int X, int Z) item)
        {
            heap.Add(item);
            for (int i = heap.Count - 1; i > 0;)
            {
                int parent = (i - 1) / 2;
                if (heap[parent].Score <= heap[i].Score) break;
                (heap[parent], heap[i]) = (heap[i], heap[parent]);
                i = parent;
            }
        }

        static (float Score, int X, int Z) Pop(List<(float Score, int X, int Z)> heap)
        {
            var top = heap[0];
            heap[0] = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            for (int i = 0; ;)
            {
                int best = i, l = 2 * i + 1, r = l + 1;
                if (l < heap.Count && heap[l].Score < heap[best].Score) best = l;
                if (r < heap.Count && heap[r].Score < heap[best].Score) best = r;
                if (best == i) return top;
                (heap[best], heap[i]) = (heap[i], heap[best]);
                i = best;
            }
        }
    }
}
