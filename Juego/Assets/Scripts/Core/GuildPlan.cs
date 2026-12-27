using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // Pure floor-plan rules for the guild building: integer 1 m cells, x east, z north, origin at the centre of the guild plot.
    // Room.Floor exists for basement (-1) and upper (1) floors, but every rule in this task only operates on floor 0 (ground).
    // Note: Guild does not hold a GuildPlan yet and it is not saved yet; it joins the save format (with a version bump and
    // migration) in the task that lets the Boss edit the floor plan.

    public enum RoomKind
    {
        Reception,
        ClassRoom,
        BossOffice,
        BossQuarters,
        Storage,
        DiningHall,
        Kitchen,
        Hostel,
        Smithy,
        Shop,
        Stable,
    }

    public enum PlanProblem
    {
        None,
        OutsidePlot,
        TooSmall,
        OverlapsRoom,
        NoConnection,
        ForbiddenConnection,
        DuplicateReception,
        RoomNotFound,
        MustMoveOneEdge,
        DoorWallLost,
        WrongSize,
        ReceptionFixed,
        LeavesUnreachable,
        NoEntranceWall,
        BlocksEntrance,
    }

    public enum WallSide { South, North, West, East }

    public static class GuildPlanTuning
    {
        public const int PlotHalf = 28; // the reserved guild plot is 56 x 56 metres around the origin
        public const int MinRoomSide = 3;
        public const int DoorWidth = 1;
        public const int EntranceWidth = 3;
        public const double MoveCostShare = 0.25;

        public static readonly CellRect PlotBounds = new CellRect(-PlotHalf, -PlotHalf, PlotHalf, PlotHalf);

        // shortcut: provisional copper per square metre costs; the author will tune them.
        static readonly int[] CostPerSqm =
        {
            20, // Reception
            30, // ClassRoom
            30, // BossOffice
            30, // BossQuarters
            15, // Storage
            25, // DiningHall
            35, // Kitchen
            30, // Hostel
            45, // Smithy
            40, // Shop
            25, // Stable
        };

        public static int CostPerSquareMetre(RoomKind kind) => CostPerSqm[(int)kind];
    }

    public readonly struct CellEdge : IEquatable<CellEdge>
    {
        public readonly int XMin, ZMin, XMax, ZMax;

        public CellEdge(int xMin, int zMin, int xMax, int zMax)
        {
            if (xMin != xMax && zMin != zMax)
                throw new ArgumentException("A cell edge must be axis-aligned");
            if (xMax < xMin || zMax < zMin)
                throw new ArgumentException("CellEdge endpoints must be ordered");
            XMin = xMin;
            ZMin = zMin;
            XMax = xMax;
            ZMax = zMax;
        }

        public bool IsHorizontal => ZMin == ZMax;
        public bool IsVertical => XMin == XMax;
        public int Length => (XMax - XMin) + (ZMax - ZMin);

        public CellEdge CenteredSlice(int width)
        {
            if (width <= 0 || width > Length)
                throw new InvalidOperationException($"Slice width {width} does not fit edge length {Length}");
            int offset = (Length - width) / 2;
            return IsHorizontal
                ? new CellEdge(XMin + offset, ZMin, XMin + offset + width, ZMin)
                : new CellEdge(XMin, ZMin + offset, XMin, ZMin + offset + width);
        }

        public bool Contains(CellEdge other) =>
            IsHorizontal == other.IsHorizontal &&
            (IsHorizontal
                ? ZMin == other.ZMin && XMin <= other.XMin && XMax >= other.XMax
                : XMin == other.XMin && ZMin <= other.ZMin && ZMax >= other.ZMax);

        public bool Equals(CellEdge other) =>
            XMin == other.XMin && ZMin == other.ZMin && XMax == other.XMax && ZMax == other.ZMax;

        public override bool Equals(object obj) => obj is CellEdge other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = XMin;
                h = h * 397 ^ ZMin;
                h = h * 397 ^ XMax;
                h = h * 397 ^ ZMax;
                return h;
            }
        }

        public static bool operator ==(CellEdge a, CellEdge b) => a.Equals(b);
        public static bool operator !=(CellEdge a, CellEdge b) => !a.Equals(b);
        public override string ToString() => $"({XMin},{ZMin})..({XMax},{ZMax})";
    }

    public readonly struct WallSegment : IEquatable<WallSegment>
    {
        public readonly WallSide Side;
        public readonly CellEdge Edge;

        public WallSegment(WallSide side, CellEdge edge)
        {
            Side = side;
            Edge = edge;
        }

        public int XMin => Edge.XMin;
        public int ZMin => Edge.ZMin;
        public int XMax => Edge.XMax;
        public int ZMax => Edge.ZMax;
        public int Length => Edge.Length;

        public bool Equals(WallSegment other) => Side == other.Side && Edge.Equals(other.Edge);
        public override bool Equals(object obj) => obj is WallSegment other && Equals(other);
        public override int GetHashCode() { unchecked { return ((int)Side * 397) ^ Edge.GetHashCode(); } }
        public static bool operator ==(WallSegment a, WallSegment b) => a.Equals(b);
        public static bool operator !=(WallSegment a, WallSegment b) => !a.Equals(b);
        public override string ToString() => $"{Side} {Edge}";
    }

    public readonly struct CellRect : IEquatable<CellRect>
    {
        public readonly int XMin, ZMin, XMax, ZMax; // exclusive max

        public CellRect(int xMin, int zMin, int xMax, int zMax)
        {
            XMin = xMin;
            ZMin = zMin;
            XMax = xMax;
            ZMax = zMax;
        }

        public int Width => XMax - XMin;
        public int Depth => ZMax - ZMin;
        public int Area => Width > 0 && Depth > 0 ? Width * Depth : 0;

        public bool Overlaps(CellRect other) =>
            Width > 0 && Depth > 0 && other.Width > 0 && other.Depth > 0 &&
            XMin < other.XMax && XMax > other.XMin && ZMin < other.ZMax && ZMax > other.ZMin;

        public bool Contains(CellRect other) =>
            other.Width >= 0 && other.Depth >= 0 &&
            XMin <= other.XMin && XMax >= other.XMax && ZMin <= other.ZMin && ZMax >= other.ZMax;

        public bool Contains(int x, int z) =>
            x >= XMin && x < XMax && z >= ZMin && z < ZMax;

        public int SharedEdgeLength(CellRect other) =>
            TrySharedEdge(other, out var edge) ? edge.Length : 0;

        public bool TrySharedEdge(CellRect other, out CellEdge edge)
        {
            if (Width > 0 && Depth > 0 && other.Width > 0 && other.Depth > 0)
            {
                if (XMax == other.XMin || other.XMax == XMin)
                {
                    int z0 = Math.Max(ZMin, other.ZMin);
                    int z1 = Math.Min(ZMax, other.ZMax);
                    if (z1 > z0)
                    {
                        int x = XMax == other.XMin ? XMax : XMin;
                        edge = new CellEdge(x, z0, x, z1);
                        return true;
                    }
                }
                if (ZMax == other.ZMin || other.ZMax == ZMin)
                {
                    int x0 = Math.Max(XMin, other.XMin);
                    int x1 = Math.Min(XMax, other.XMax);
                    if (x1 > x0)
                    {
                        int z = ZMax == other.ZMin ? ZMax : ZMin;
                        edge = new CellEdge(x0, z, x1, z);
                        return true;
                    }
                }
            }
            edge = default;
            return false;
        }

        public bool Equals(CellRect other) =>
            XMin == other.XMin && ZMin == other.ZMin && XMax == other.XMax && ZMax == other.ZMax;

        public override bool Equals(object obj) => obj is CellRect other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = XMin;
                h = h * 397 ^ ZMin;
                h = h * 397 ^ XMax;
                h = h * 397 ^ ZMax;
                return h;
            }
        }

        public static bool operator ==(CellRect a, CellRect b) => a.Equals(b);
        public static bool operator !=(CellRect a, CellRect b) => !a.Equals(b);
        public override string ToString() => $"[{XMin}..{XMax}, {ZMin}..{ZMax}] ({Width}x{Depth})";
    }

    public class Room
    {
        public const int BasementFloor = -1;
        public const int GroundFloor = 0;
        public const int UpperFloor = 1;

        public int Id { get; internal set; }
        public RoomKind Kind { get; internal set; }
        public CellRect Rect { get; internal set; }
        // 0 ground, 1 upper, -1 basement; every rule in this task only works on floor 0.
        public int Floor { get; internal set; }

        public Room(int id, RoomKind kind, CellRect rect, int floor = GroundFloor)
        {
            Id = id;
            Kind = kind;
            Rect = rect;
            Floor = floor;
        }
    }

    public class Door
    {
        public int RoomA { get; internal set; }
        public int RoomB { get; internal set; } // GuildPlan.Outside for the guild entrance
        public CellEdge Edge { get; internal set; }

        public bool IsEntrance => RoomA == GuildPlan.Outside || RoomB == GuildPlan.Outside;
        public int Width => Edge.Length;

        public Door(int roomA, int roomB, CellEdge edge)
        {
            RoomA = roomA;
            RoomB = roomB;
            Edge = edge;
        }

        public bool Connects(int roomId) => RoomA == roomId || RoomB == roomId;

        public int Other(int roomId) =>
            RoomA == roomId ? RoomB : RoomB == roomId ? RoomA : throw new ArgumentException($"Room {roomId} is not on this door");
    }

    public class GuildPlan
    {
        public const int Outside = -1;

        readonly List<Room> rooms = new List<Room>();
        readonly List<Door> doors = new List<Door>();
        int nextRoomId = 1;

        public IReadOnlyList<Room> Rooms => rooms;
        public IReadOnlyList<Door> Doors => doors;

        public Room FindRoom(int roomId) => rooms.Find(r => r.Id == roomId);
        public Room Reception => rooms.Find(r => r.Kind == RoomKind.Reception);
        public Door Entrance => doors.Find(d => d.IsEntrance);

        public static bool CanConnect(RoomKind a, RoomKind b) =>
            (a != RoomKind.BossQuarters || b == RoomKind.BossOffice) &&
            (b != RoomKind.BossQuarters || a == RoomKind.BossOffice);

        public static int Cost(RoomKind kind, CellRect rect) =>
            rect.Area * GuildPlanTuning.CostPerSquareMetre(kind);

        public int Cost(int roomId) =>
            FindRoom(roomId) is Room r ? Cost(r.Kind, r.Rect) : 0;

        public static int ResizeCost(RoomKind kind, CellRect oldRect, CellRect newRect) =>
            Math.Max(0, newRect.Area - oldRect.Area) * GuildPlanTuning.CostPerSquareMetre(kind);

        public int ResizeCost(int roomId, CellRect newRect) =>
            FindRoom(roomId) is Room r ? ResizeCost(r.Kind, r.Rect, newRect) : 0;

        public static int MoveCost(RoomKind kind, CellRect rect) =>
            (int)(Cost(kind, rect) * GuildPlanTuning.MoveCostShare);

        public int MoveCost(int roomId) =>
            FindRoom(roomId) is Room r ? MoveCost(r.Kind, r.Rect) : 0;

        public bool CanAdd(RoomKind kind, CellRect rect, out PlanProblem reason)
        {
            if (kind == RoomKind.Reception && Reception != null)
            {
                reason = PlanProblem.DuplicateReception;
                return false;
            }
            if (!CheckBoundsAndOverlap(rect, ignoreRoomId: 0, Room.GroundFloor, out reason))
                return false;
            if (kind == RoomKind.Reception && !TryLongestSouthExterior(rect, ignoreRoomId: 0, GuildPlanTuning.EntranceWidth, out _))
            {
                reason = PlanProblem.NoEntranceWall;
                return false;
            }
            if (kind != RoomKind.Reception && BlocksEntranceAt(rect))
            {
                reason = PlanProblem.BlocksEntrance;
                return false;
            }
            if (rooms.Count > 0 && !TryBestNeighbour(kind, rect, ignoreRoomId: 0, Room.GroundFloor, out _, out _, out reason))
                return false;

            reason = PlanProblem.None;
            return true;
        }

        public Room Add(RoomKind kind, CellRect rect) => Add(kind, rect, null);

        // opensOn: the room its door gives onto, when it must not be the one it shares the longest wall with.
        Room Add(RoomKind kind, CellRect rect, Room opensOn)
        {
            if (!CanAdd(kind, rect, out var reason))
                throw new InvalidOperationException($"Cannot add {kind} at {rect}: {reason}");

            var room = new Room(nextRoomId++, kind, rect, Room.GroundFloor);
            if (rooms.Count > 0)
            {
                TryBestNeighbour(kind, rect, ignoreRoomId: 0, Room.GroundFloor, out var neighbour, out var shared, out _);
                if (opensOn != null && rect.TrySharedEdge(opensOn.Rect, out var chosen)) (neighbour, shared) = (opensOn, chosen);
                doors.Add(new Door(room.Id, neighbour.Id, shared.CenteredSlice(GuildPlanTuning.DoorWidth)));
            }
            rooms.Add(room);
            if (kind == RoomKind.Reception)
            {
                TryLongestSouthExterior(rect, room.Id, GuildPlanTuning.EntranceWidth, out var southWall);
                doors.Add(new Door(room.Id, Outside, southWall.CenteredSlice(GuildPlanTuning.EntranceWidth)));
            }
            return room;
        }

        public bool CanResize(int roomId, CellRect newRect, out PlanProblem reason)
        {
            var room = FindRoom(roomId);
            if (room == null)
            {
                reason = PlanProblem.RoomNotFound;
                return false;
            }

            var old = room.Rect;
            int changedEdges = (newRect.XMin != old.XMin ? 1 : 0)
                + (newRect.XMax != old.XMax ? 1 : 0)
                + (newRect.ZMin != old.ZMin ? 1 : 0)
                + (newRect.ZMax != old.ZMax ? 1 : 0);
            if (changedEdges != 1)
            {
                reason = PlanProblem.MustMoveOneEdge;
                return false;
            }
            if (!CheckBoundsAndOverlap(newRect, roomId, room.Floor, out reason))
                return false;
            if (room.Kind != RoomKind.Reception && BlocksEntranceAt(newRect))
            {
                reason = PlanProblem.BlocksEntrance;
                return false;
            }

            foreach (var d in doors)
            {
                if (!d.Connects(roomId)) continue;
                if (d.IsEntrance)
                {
                    if (!TryLongestSouthExterior(newRect, roomId, GuildPlanTuning.EntranceWidth, out _))
                    {
                        reason = PlanProblem.NoEntranceWall;
                        return false;
                    }
                    continue;
                }
                var neighbour = FindRoom(d.Other(roomId));
                if (neighbour == null || !newRect.TrySharedEdge(neighbour.Rect, out var shared)
                    || shared.Length < GuildPlanTuning.DoorWidth + 1)
                {
                    reason = PlanProblem.DoorWallLost;
                    return false;
                }
            }

            if (rooms.Count > 1 && !TryBestNeighbour(room.Kind, newRect, roomId, room.Floor, out _, out _, out reason))
                return false;

            // Existing doors are kept (at most re-centred on their shared walls), so connectivity is preserved; check anyway.
            if (ReachableWith(rooms, doors).Count != rooms.Count)
            {
                reason = PlanProblem.LeavesUnreachable;
                return false;
            }

            reason = PlanProblem.None;
            return true;
        }

        public bool Resize(int roomId, CellRect newRect)
        {
            if (!CanResize(roomId, newRect, out _)) return false;

            var room = FindRoom(roomId);
            room.Rect = newRect;
            foreach (var d in doors)
            {
                if (!d.Connects(roomId)) continue;
                if (d.IsEntrance)
                {
                    TryLongestSouthExterior(newRect, roomId, GuildPlanTuning.EntranceWidth, out var southWall);
                    d.Edge = southWall.CenteredSlice(GuildPlanTuning.EntranceWidth);
                }
                else
                {
                    var neighbour = FindRoom(d.Other(roomId));
                    newRect.TrySharedEdge(neighbour.Rect, out var shared);
                    d.Edge = shared.CenteredSlice(GuildPlanTuning.DoorWidth);
                }
            }
            return true;
        }

        public bool CanMove(int roomId, CellRect newRect, out PlanProblem reason)
        {
            var room = FindRoom(roomId);
            if (room == null)
            {
                reason = PlanProblem.RoomNotFound;
                return false;
            }
            if (room.Kind == RoomKind.Reception)
            {
                reason = PlanProblem.ReceptionFixed;
                return false;
            }
            if (newRect.Width != room.Rect.Width || newRect.Depth != room.Rect.Depth)
            {
                reason = PlanProblem.WrongSize;
                return false;
            }
            if (!CheckBoundsAndOverlap(newRect, roomId, room.Floor, out reason))
                return false;
            if (BlocksEntranceAt(newRect))
            {
                reason = PlanProblem.BlocksEntrance;
                return false;
            }

            Room newNeighbour = null;
            CellEdge newShared = default;
            if (rooms.Count > 1 && !TryBestNeighbour(room.Kind, newRect, roomId, room.Floor, out newNeighbour, out newShared, out reason))
                return false;

            var candidateDoors = new List<Door>();
            foreach (var d in doors)
                if (!d.Connects(roomId)) candidateDoors.Add(d);
            if (newNeighbour != null)
                candidateDoors.Add(new Door(roomId, newNeighbour.Id, newShared.CenteredSlice(GuildPlanTuning.DoorWidth)));

            if (ReachableWith(rooms, candidateDoors).Count < rooms.Count)
            {
                reason = PlanProblem.LeavesUnreachable;
                return false;
            }

            reason = PlanProblem.None;
            return true;
        }

        public bool Move(int roomId, CellRect newRect)
        {
            if (!CanMove(roomId, newRect, out _)) return false;

            var room = FindRoom(roomId);
            doors.RemoveAll(d => d.Connects(roomId));
            room.Rect = newRect;
            if (rooms.Count > 1 && TryBestNeighbour(room.Kind, newRect, roomId, room.Floor, out var neighbour, out var shared, out _))
                doors.Add(new Door(roomId, neighbour.Id, shared.CenteredSlice(GuildPlanTuning.DoorWidth)));
            return true;
        }

        public bool CanRemove(int roomId, out PlanProblem reason)
        {
            var room = FindRoom(roomId);
            if (room == null)
            {
                reason = PlanProblem.RoomNotFound;
                return false;
            }
            if (room.Kind == RoomKind.Reception)
            {
                reason = PlanProblem.ReceptionFixed;
                return false;
            }

            var remainingRooms = rooms.Where(r => r.Id != roomId).ToList();
            var remainingDoors = doors.Where(d => !d.Connects(roomId)).ToList();
            if (ReachableWith(remainingRooms, remainingDoors).Count < remainingRooms.Count)
            {
                reason = PlanProblem.LeavesUnreachable;
                return false;
            }

            reason = PlanProblem.None;
            return true;
        }

        public bool Remove(int roomId)
        {
            if (!CanRemove(roomId, out _)) return false;
            doors.RemoveAll(d => d.Connects(roomId));
            rooms.RemoveAll(r => r.Id == roomId);
            return true;
        }

        public HashSet<int> Reachable() => ReachableWith(rooms, doors);

        public bool IsValid
        {
            get
            {
                if (rooms.Count == 0) return false;

                int entrances = 0;
                Room reception = null;
                for (int i = 0; i < rooms.Count; i++)
                {
                    var a = rooms[i];
                    if (a.Floor != Room.GroundFloor) return false;
                    if (a.Rect.Width < GuildPlanTuning.MinRoomSide || a.Rect.Depth < GuildPlanTuning.MinRoomSide) return false;
                    if (!GuildPlanTuning.PlotBounds.Contains(a.Rect)) return false;
                    if (a.Kind == RoomKind.Reception)
                    {
                        if (reception != null) return false;
                        reception = a;
                    }
                    for (int j = i + 1; j < rooms.Count; j++)
                        if (a.Floor == rooms[j].Floor && a.Rect.Overlaps(rooms[j].Rect)) return false;
                }
                if (reception == null) return false;

                foreach (var d in doors)
                {
                    if (d.IsEntrance)
                    {
                        entrances++;
                        if (entrances > 1) return false;
                        if (d.Other(Outside) != reception.Id) return false;
                        if (d.Width != GuildPlanTuning.EntranceWidth || !d.Edge.IsHorizontal || d.Edge.ZMin != reception.Rect.ZMin)
                            return false;
                        if (d.Edge.XMin < reception.Rect.XMin || d.Edge.XMax > reception.Rect.XMax) return false;
                        foreach (var r in rooms)
                            if (r.Id != reception.Id && r.Floor == reception.Floor && r.Rect.ZMax == reception.Rect.ZMin
                                && d.Edge.XMin < r.Rect.XMax && d.Edge.XMax > r.Rect.XMin)
                                return false;
                    }
                    else
                    {
                        var a = FindRoom(d.RoomA);
                        var b = FindRoom(d.RoomB);
                        if (a == null || b == null || a.Id == b.Id || a.Floor != b.Floor) return false;
                        if (!CanConnect(a.Kind, b.Kind)) return false;
                        if (!a.Rect.TrySharedEdge(b.Rect, out var shared) || shared.Length < GuildPlanTuning.DoorWidth + 1)
                            return false;
                        if (d.Width != GuildPlanTuning.DoorWidth || !shared.Contains(d.Edge)) return false;
                    }
                }
                if (entrances != 1) return false;

                return Reachable().Count == rooms.Count;
            }
        }

        // Returns the wall segments of a room not shared with another room on the same floor (windows go here when drawing).
        // Note: Reception's south exterior wall still includes the entrance span; the drawer skips windows across Entrance.
        public List<WallSegment> ExteriorWalls(int roomId)
        {
            var result = new List<WallSegment>();
            var room = FindRoom(roomId);
            if (room == null) return result;

            var r = room.Rect;
            AppendUnsharedHorizontal(result, WallSide.South, r.ZMin, r.XMin, r.XMax, room, other => other.Rect.ZMax == r.ZMin);
            AppendUnsharedHorizontal(result, WallSide.North, r.ZMax, r.XMin, r.XMax, room, other => other.Rect.ZMin == r.ZMax);
            AppendUnsharedVertical(result, WallSide.West, r.XMin, r.ZMin, r.ZMax, room, other => other.Rect.XMax == r.XMin);
            AppendUnsharedVertical(result, WallSide.East, r.XMax, r.ZMin, r.ZMax, room, other => other.Rect.XMin == r.XMax);
            return result;
        }

        // Starting layout inside PlotHalf = 28 (56 x 56 plot):
        // Reception 18 x 18; east of it BossOffice and ClassRoom, 12 x 9 each; Storage 7 x 5. The west side is free to grow into.
        public static GuildPlan Starting()
        {
            var plan = new GuildPlan();
            var hall = plan.Add(RoomKind.Reception, new CellRect(-9, -4, 9, 14));
            plan.Add(RoomKind.ClassRoom, new CellRect(9, 5, 21, 14));
            plan.Add(RoomKind.BossOffice, new CellRect(9, -4, 21, 5), opensOn: hall); // not on the class room beside it
            plan.Add(RoomKind.Storage, new CellRect(-4, 14, 3, 19));
            return plan;
        }

        // Bounding rectangle of all rooms on the ground floor.
        public (int xMin, int zMin, int xMax, int zMax) Bounds()
        {
            if (rooms.Count == 0) return (0, 0, 0, 0);
            int xMin = rooms[0].Rect.XMin, zMin = rooms[0].Rect.ZMin;
            int xMax = rooms[0].Rect.XMax, zMax = rooms[0].Rect.ZMax;
            for (int i = 1; i < rooms.Count; i++)
            {
                var r = rooms[i].Rect;
                if (r.XMin < xMin) xMin = r.XMin;
                if (r.ZMin < zMin) zMin = r.ZMin;
                if (r.XMax > xMax) xMax = r.XMax;
                if (r.ZMax > zMax) zMax = r.ZMax;
            }
            return (xMin, zMin, xMax, zMax);
        }

        // Returns the room containing (x, z), preferring strict interior so boundary points do not jump rooms; null if outside.
        public Room RoomAt(double x, double z)
        {
            foreach (var r in rooms)
                if (x > r.Rect.XMin && x < r.Rect.XMax && z > r.Rect.ZMin && z < r.Rect.ZMax)
                    return r;
            foreach (var r in rooms)
                if (x >= r.Rect.XMin && x <= r.Rect.XMax && z >= r.Rect.ZMin && z <= r.Rect.ZMax)
                    return r;
            return null;
        }

        public int NodeAt(double x, double z) => RoomAt(x, z)?.Id ?? Outside;

        // Breadth-first search over rooms and doors (Outside = -1 through Entrance). Empty when already in the same node.
        public List<Door> DoorRoute(int startRoomId, int endRoomId)
        {
            var path = new List<Door>();
            if (startRoomId == endRoomId) return path;

            var parent = new Dictionary<int, (int prev, Door via)>();
            var visited = new HashSet<int> { startRoomId };
            var queue = new Queue<int>();
            queue.Enqueue(startRoomId);

            bool found = false;
            while (queue.Count > 0 && !found)
            {
                int current = queue.Dequeue();
                foreach (var d in doors)
                {
                    if (!d.Connects(current)) continue;
                    int next = d.Other(current);
                    if (!visited.Add(next)) continue;
                    parent[next] = (current, d);
                    if (next == endRoomId) { found = true; break; }
                    queue.Enqueue(next);
                }
            }
            if (!found) return path;

            for (int node = endRoomId; node != startRoomId; node = parent[node].prev)
                path.Add(parent[node].via);
            path.Reverse();
            return path;
        }

        public List<Door> DoorRoute(double ax, double az, double bx, double bz) =>
            DoorRoute(NodeAt(ax, az), NodeAt(bx, bz));

        bool CheckBoundsAndOverlap(CellRect rect, int ignoreRoomId, int floor, out PlanProblem reason)
        {
            if (rect.Width < GuildPlanTuning.MinRoomSide || rect.Depth < GuildPlanTuning.MinRoomSide)
            {
                reason = PlanProblem.TooSmall;
                return false;
            }
            if (!GuildPlanTuning.PlotBounds.Contains(rect))
            {
                reason = PlanProblem.OutsidePlot;
                return false;
            }
            foreach (var other in rooms)
            {
                if (other.Id == ignoreRoomId || other.Floor != floor) continue;
                if (other.Rect.Overlaps(rect))
                {
                    reason = PlanProblem.OverlapsRoom;
                    return false;
                }
            }
            reason = PlanProblem.None;
            return true;
        }

        bool BlocksEntranceAt(CellRect rect)
        {
            var entrance = Entrance;
            if (entrance == null) return false;
            return rect.ZMax == entrance.Edge.ZMin
                && rect.XMin < entrance.Edge.XMax
                && rect.XMax > entrance.Edge.XMin;
        }

        bool TryBestNeighbour(RoomKind kind, CellRect rect, int ignoreRoomId, int floor,
            out Room bestNeighbour, out CellEdge bestShared, out PlanProblem reason)
        {
            bestNeighbour = null;
            bestShared = default;
            bool hadLongEnoughWall = false;
            int bestLength = 0;

            foreach (var other in rooms)
            {
                if (other.Id == ignoreRoomId || other.Floor != floor) continue;
                if (!rect.TrySharedEdge(other.Rect, out var shared)) continue;
                if (shared.Length < GuildPlanTuning.DoorWidth + 1) continue;
                hadLongEnoughWall = true;
                if (!CanConnect(kind, other.Kind)) continue;
                if (shared.Length > bestLength || (shared.Length == bestLength && bestNeighbour != null && other.Id < bestNeighbour.Id))
                {
                    bestLength = shared.Length;
                    bestNeighbour = other;
                    bestShared = shared;
                }
            }

            if (bestNeighbour != null)
            {
                reason = PlanProblem.None;
                return true;
            }
            reason = hadLongEnoughWall ? PlanProblem.ForbiddenConnection : PlanProblem.NoConnection;
            return false;
        }

        bool TryLongestSouthExterior(CellRect rect, int ignoreRoomId, int minLength, out CellEdge bestWall)
        {
            bestWall = default;
            var blocked = new List<(int a, int b)>();
            foreach (var other in rooms)
            {
                if (other.Id == ignoreRoomId || other.Floor != Room.GroundFloor) continue;
                if (other.Rect.ZMax != rect.ZMin) continue;
                int a = Math.Max(rect.XMin, other.Rect.XMin);
                int b = Math.Min(rect.XMax, other.Rect.XMax);
                if (b > a) blocked.Add((a, b));
            }
            blocked.Sort((p, q) => p.a.CompareTo(q.a));

            int bestLen = 0;
            int cursor = rect.XMin;
            foreach (var (a, b) in blocked)
            {
                if (a > cursor && a - cursor >= minLength && a - cursor > bestLen)
                {
                    bestLen = a - cursor;
                    bestWall = new CellEdge(cursor, rect.ZMin, a, rect.ZMin);
                }
                if (b > cursor) cursor = b;
            }
            if (rect.XMax > cursor && rect.XMax - cursor >= minLength && rect.XMax - cursor > bestLen)
            {
                bestLen = rect.XMax - cursor;
                bestWall = new CellEdge(cursor, rect.ZMin, rect.XMax, rect.ZMin);
            }
            return bestLen >= minLength;
        }

        void AppendUnsharedHorizontal(List<WallSegment> result, WallSide side, int z, int xMin, int xMax,
            Room room, Func<Room, bool> touchesLine)
        {
            var blocked = new List<(int a, int b)>();
            foreach (var other in rooms)
            {
                if (other.Id == room.Id || other.Floor != room.Floor || !touchesLine(other)) continue;
                int a = Math.Max(xMin, other.Rect.XMin);
                int b = Math.Min(xMax, other.Rect.XMax);
                if (b > a) blocked.Add((a, b));
            }
            EmitFreeSpans(blocked, xMin, xMax, (s, e) => result.Add(new WallSegment(side, new CellEdge(s, z, e, z))));
        }

        void AppendUnsharedVertical(List<WallSegment> result, WallSide side, int x, int zMin, int zMax,
            Room room, Func<Room, bool> touchesLine)
        {
            var blocked = new List<(int a, int b)>();
            foreach (var other in rooms)
            {
                if (other.Id == room.Id || other.Floor != room.Floor || !touchesLine(other)) continue;
                int a = Math.Max(zMin, other.Rect.ZMin);
                int b = Math.Min(zMax, other.Rect.ZMax);
                if (b > a) blocked.Add((a, b));
            }
            EmitFreeSpans(blocked, zMin, zMax, (s, e) => result.Add(new WallSegment(side, new CellEdge(x, s, x, e))));
        }

        static void EmitFreeSpans(List<(int a, int b)> blocked, int start, int end, Action<int, int> emit)
        {
            blocked.Sort((p, q) => p.a.CompareTo(q.a));
            int cursor = start;
            foreach (var (a, b) in blocked)
            {
                if (a > cursor) emit(cursor, a);
                if (b > cursor) cursor = b;
            }
            if (cursor < end) emit(cursor, end);
        }

        static HashSet<int> ReachableWith(IReadOnlyList<Room> roomList, IReadOnlyList<Door> doorList)
        {
            var reachable = new HashSet<int>();
            var existing = new HashSet<int>();
            foreach (var r in roomList) existing.Add(r.Id);

            var queue = new Queue<int>();
            foreach (var d in doorList)
            {
                if (!d.IsEntrance) continue;
                int start = d.Other(Outside);
                if (existing.Contains(start) && reachable.Add(start))
                    queue.Enqueue(start);
            }

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                foreach (var d in doorList)
                {
                    if (d.IsEntrance || !d.Connects(current)) continue;
                    int next = d.Other(current);
                    if (existing.Contains(next) && reachable.Add(next))
                        queue.Enqueue(next);
                }
            }
            return reachable;
        }
    }
}
