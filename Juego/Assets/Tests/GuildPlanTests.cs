using System;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class GuildPlanTests
    {
        [Test]
        public void StartingPlanIsValidHasExpectedRoomsEntranceAndDoors()
        {
            var plan = GuildPlan.Starting();
            Assert.IsTrue(plan.IsValid, "Starting plan must be valid");
            Assert.AreEqual(5, plan.Rooms.Count);
            Assert.AreEqual(5, plan.Reachable().Count);

            var reception = plan.Rooms.Single(r => r.Kind == RoomKind.Reception);
            var classRoom = plan.Rooms.Single(r => r.Kind == RoomKind.ClassRoom);
            var office = plan.Rooms.Single(r => r.Kind == RoomKind.BossOffice);
            var quarters = plan.Rooms.Single(r => r.Kind == RoomKind.BossQuarters);
            var storage = plan.Rooms.Single(r => r.Kind == RoomKind.Storage);

            Assert.AreEqual(new CellRect(-9, -4, 9, 8), reception.Rect);
            Assert.AreEqual((18, 12, 216), (reception.Rect.Width, reception.Rect.Depth, reception.Rect.Area));
            Assert.AreEqual(new CellRect(-17, -4, -9, 4), classRoom.Rect);
            Assert.AreEqual((8, 8, 64), (classRoom.Rect.Width, classRoom.Rect.Depth, classRoom.Rect.Area));
            Assert.AreEqual(new CellRect(9, -4, 16, 2), office.Rect);
            Assert.AreEqual((7, 6, 42), (office.Rect.Width, office.Rect.Depth, office.Rect.Area));
            Assert.AreEqual(new CellRect(9, 2, 16, 7), quarters.Rect);
            Assert.AreEqual((7, 5, 35), (quarters.Rect.Width, quarters.Rect.Depth, quarters.Rect.Area));
            Assert.AreEqual(new CellRect(-3, 8, 2, 12), storage.Rect);
            Assert.AreEqual((5, 4, 20), (storage.Rect.Width, storage.Rect.Depth, storage.Rect.Area));

            Assert.AreEqual(1, plan.Doors.Count(d => d.IsEntrance), "exactly one entrance");
            Assert.AreEqual(4, plan.Doors.Count(d => !d.IsEntrance), "exactly four inner doors");

            var entrance = plan.Entrance;
            Assert.IsNotNull(entrance);
            Assert.AreEqual(reception.Id, entrance.Other(GuildPlan.Outside));
            Assert.AreEqual(GuildPlanTuning.EntranceWidth, entrance.Width);
            Assert.IsTrue(entrance.Edge.IsHorizontal);
            Assert.AreEqual(reception.Rect.ZMin, entrance.Edge.ZMin);
            Assert.IsTrue(entrance.Edge.XMin >= reception.Rect.XMin && entrance.Edge.XMax <= reception.Rect.XMax);

            // BossQuarters shares a 5 m wall with Reception, yet connects only to BossOffice.
            Assert.AreEqual(5, quarters.Rect.SharedEdgeLength(reception.Rect));
            var quartersDoors = plan.Doors.Where(d => d.Connects(quarters.Id)).ToList();
            Assert.AreEqual(1, quartersDoors.Count);
            Assert.AreEqual(office.Id, quartersDoors[0].Other(quarters.Id));
        }

        [Test]
        public void InvalidAdditionsAreRefusedWithTheRightPlanProblem()
        {
            var plan = GuildPlan.Starting();

            Assert.IsFalse(plan.CanAdd(RoomKind.DiningHall, new CellRect(-2, 5, 3, 9), out var reason));
            Assert.AreEqual(PlanProblem.OverlapsRoom, reason);

            Assert.IsFalse(plan.CanAdd(RoomKind.DiningHall, new CellRect(16, -4, 29, 0), out reason));
            Assert.AreEqual(PlanProblem.OutsidePlot, reason);

            Assert.IsFalse(plan.CanAdd(RoomKind.DiningHall, new CellRect(16, -4, 18, 0), out reason));
            Assert.AreEqual(PlanProblem.TooSmall, reason);

            Assert.IsFalse(plan.CanAdd(RoomKind.DiningHall, new CellRect(15, 15, 20, 20), out reason));
            Assert.AreEqual(PlanProblem.NoConnection, reason);

            // Shares only 1 m (< DoorWidth + 1) with Storage (-3..2, 8..12).
            Assert.IsFalse(plan.CanAdd(RoomKind.DiningHall, new CellRect(2, 11, 6, 15), out reason));
            Assert.AreEqual(PlanProblem.NoConnection, reason);

            // BossQuarters touching only non-office rooms cannot connect.
            Assert.IsFalse(plan.CanAdd(RoomKind.BossQuarters, new CellRect(2, 8, 6, 12), out reason));
            Assert.AreEqual(PlanProblem.ForbiddenConnection, reason);

            // Only one Reception per plan.
            Assert.IsFalse(plan.CanAdd(RoomKind.Reception, new CellRect(16, -4, 21, 0), out reason));
            Assert.AreEqual(PlanProblem.DuplicateReception, reason);

            // Cannot block the entrance on Reception's south wall.
            Assert.IsFalse(plan.CanAdd(RoomKind.DiningHall, new CellRect(-3, -8, 2, -4), out reason));
            Assert.AreEqual(PlanProblem.BlocksEntrance, reason);
        }

        [Test]
        public void AddingDiningHallCreatesOneDoorOnLongestSharedWall()
        {
            var plan = GuildPlan.Starting();
            var storage = plan.Rooms.Single(r => r.Kind == RoomKind.Storage);

            // Shares 3 m with Reception (z = 8, x = 2..5) and 4 m with Storage (x = 2, z = 8..12).
            var dining = plan.Add(RoomKind.DiningHall, new CellRect(2, 8, 5, 13));
            Assert.IsTrue(plan.IsValid);

            var doors = plan.Doors.Where(d => d.Connects(dining.Id)).ToList();
            Assert.AreEqual(1, doors.Count);
            Assert.AreEqual(storage.Id, doors[0].Other(dining.Id));
            Assert.AreEqual(GuildPlanTuning.DoorWidth, doors[0].Width);
            Assert.AreEqual(new CellEdge(2, 9, 2, 10), doors[0].Edge);
        }

        [Test]
        public void EnlargingReceptionCostsAddedAreaAndIsBlockedUntilClassRoomMoves()
        {
            var plan = GuildPlan.Starting();
            var reception = plan.Reception;
            var classRoom = plan.Rooms.Single(r => r.Kind == RoomKind.ClassRoom);
            var office = plan.Rooms.Single(r => r.Kind == RoomKind.BossOffice);

            var southExpanded = new CellRect(-9, -6, 9, 8);
            int expectedSouthCost = 36 * GuildPlanTuning.CostPerSquareMetre(RoomKind.Reception);
            Assert.AreEqual(expectedSouthCost, plan.ResizeCost(reception.Id, southExpanded));
            Assert.IsTrue(plan.CanResize(reception.Id, southExpanded, out _));
            Assert.IsTrue(plan.Resize(reception.Id, southExpanded));
            Assert.IsTrue(plan.IsValid);
            Assert.AreEqual(-6, plan.Entrance.Edge.ZMin, "entrance follows the moved south wall");
            Assert.AreEqual(0, plan.ResizeCost(reception.Id, new CellRect(-9, -5, 9, 8)), "shrinking has no cost or refund");

            // Enlarging west into ClassRoom (-17..-9, -4..4) is refused.
            var westExpanded = new CellRect(-11, -6, 9, 8);
            Assert.IsFalse(plan.CanResize(reception.Id, westExpanded, out var reason));
            Assert.AreEqual(PlanProblem.OverlapsRoom, reason);
            Assert.IsFalse(plan.Resize(reception.Id, westExpanded));

            // Move ClassRoom to the east of BossOffice (16..24, -5..3, same 8 x 8 size).
            var movedClassRect = new CellRect(16, -5, 24, 3);
            Assert.IsTrue(plan.CanMove(classRoom.Id, movedClassRect, out _));
            Assert.IsTrue(plan.Move(classRoom.Id, movedClassRect));
            Assert.IsTrue(plan.IsValid);
            var classDoor = plan.Doors.Single(d => d.Connects(classRoom.Id));
            Assert.AreEqual(office.Id, classDoor.Other(classRoom.Id));

            // Now Reception can enlarge westwards into the vacated space.
            int expectedWestCost = 28 * GuildPlanTuning.CostPerSquareMetre(RoomKind.Reception);
            Assert.AreEqual(expectedWestCost, plan.ResizeCost(reception.Id, westExpanded));
            Assert.IsTrue(plan.Resize(reception.Id, westExpanded));
            Assert.IsTrue(plan.IsValid);
        }

        [Test]
        public void MovingCostsShareOfRoomCostDisconnectingMoveOrRemovalRefusedAndReceptionIsFixed()
        {
            var plan = GuildPlan.Starting();
            var reception = plan.Reception;
            var classRoom = plan.Rooms.Single(r => r.Kind == RoomKind.ClassRoom);
            var office = plan.Rooms.Single(r => r.Kind == RoomKind.BossOffice);
            var quarters = plan.Rooms.Single(r => r.Kind == RoomKind.BossQuarters);

            int classCost = 64 * GuildPlanTuning.CostPerSquareMetre(RoomKind.ClassRoom);
            Assert.AreEqual((int)(classCost * GuildPlanTuning.MoveCostShare), plan.MoveCost(classRoom.Id));

            // Moving or removing BossOffice leaves BossQuarters unreachable.
            Assert.IsFalse(plan.CanMove(office.Id, new CellRect(1, -10, 8, -4), out var reason));
            Assert.AreEqual(PlanProblem.LeavesUnreachable, reason);
            Assert.IsFalse(plan.Move(office.Id, new CellRect(1, -10, 8, -4)));

            Assert.IsFalse(plan.CanRemove(office.Id, out reason));
            Assert.AreEqual(PlanProblem.LeavesUnreachable, reason);
            Assert.IsFalse(plan.Remove(office.Id));

            // Reception cannot be moved or removed.
            Assert.IsFalse(plan.CanMove(reception.Id, new CellRect(-9, -3, 9, 9), out reason));
            Assert.AreEqual(PlanProblem.ReceptionFixed, reason);
            Assert.IsFalse(plan.Move(reception.Id, new CellRect(-9, -3, 9, 9)));

            Assert.IsFalse(plan.CanRemove(reception.Id, out reason));
            Assert.AreEqual(PlanProblem.ReceptionFixed, reason);
            Assert.IsFalse(plan.Remove(reception.Id));

            // Removing BossQuarters first unblocks removing BossOffice.
            Assert.IsTrue(plan.Remove(quarters.Id));
            Assert.IsTrue(plan.Remove(office.Id));
            Assert.IsTrue(plan.IsValid);
            Assert.AreEqual(3, plan.Rooms.Count);
        }

        [Test]
        public void ResizeReCentresDoorOnShortenedWallAndRefusesWhenWallBecomesTooShort()
        {
            var plan = GuildPlan.Starting();
            var reception = plan.Reception;
            var classRoom = plan.Rooms.Single(r => r.Kind == RoomKind.ClassRoom);
            var storage = plan.Rooms.Single(r => r.Kind == RoomKind.Storage);
            Assert.IsTrue(plan.Remove(storage.Id));

            var door = plan.Doors.Single(d => d.Connects(reception.Id) && d.Connects(classRoom.Id));
            Assert.AreEqual(new CellEdge(-9, -1, -9, 0), door.Edge);

            // Move ClassRoom north to (-17..-9, 5..13) so its shared wall with Reception is (5..8), length 3.
            Assert.IsTrue(plan.Move(classRoom.Id, new CellRect(-17, 5, -9, 13)));
            door = plan.Doors.Single(d => d.Connects(reception.Id) && d.Connects(classRoom.Id));
            Assert.AreEqual(new CellEdge(-9, 6, -9, 7), door.Edge);

            // Shrink Reception north wall to z = 7: shared wall shrinks from (5..8) to (5..7), length 2; door re-centres onto (-9, 5, -9, 6).
            var shortened = new CellRect(-9, -4, 9, 7);
            Assert.IsTrue(plan.CanResize(reception.Id, shortened, out _));
            Assert.IsTrue(plan.Resize(reception.Id, shortened));
            Assert.IsTrue(plan.IsValid);
            Assert.AreEqual(new CellEdge(-9, 5, -9, 6), door.Edge);

            // Shrink further to z = 6: shared wall becomes length 1 (< DoorWidth + 1), must be refused.
            var tooShort = new CellRect(-9, -4, 9, 6);
            Assert.IsFalse(plan.CanResize(reception.Id, tooShort, out var reason));
            Assert.AreEqual(PlanProblem.DoorWallLost, reason);
            Assert.IsFalse(plan.Resize(reception.Id, tooShort));
            Assert.AreEqual(new CellEdge(-9, 5, -9, 6), door.Edge);

            // Dragging two edges at once is refused.
            Assert.IsFalse(plan.CanResize(reception.Id, new CellRect(-8, -4, 8, 7), out reason));
            Assert.AreEqual(PlanProblem.MustMoveOneEdge, reason);
        }

        [Test]
        public void ExteriorWallsAndDisplayTextCoverAllEnumValues()
        {
            var plan = GuildPlan.Starting();
            var receptionWalls = plan.ExteriorWalls(plan.Reception.Id);
            // South (-9..9 at z=-4), North split around Storage (-9..-3 and 2..9 at z=8), West above ClassRoom (4..8 at x=-9), East above BossQuarters (7..8 at x=9).
            Assert.AreEqual(5, receptionWalls.Count);
            Assert.IsTrue(receptionWalls.Contains(new WallSegment(WallSide.South, new CellEdge(-9, -4, 9, -4))));
            Assert.IsTrue(receptionWalls.Contains(new WallSegment(WallSide.North, new CellEdge(-9, 8, -3, 8))));
            Assert.IsTrue(receptionWalls.Contains(new WallSegment(WallSide.North, new CellEdge(2, 8, 9, 8))));
            Assert.IsTrue(receptionWalls.Contains(new WallSegment(WallSide.West, new CellEdge(-9, 4, -9, 8))));
            Assert.IsTrue(receptionWalls.Contains(new WallSegment(WallSide.East, new CellEdge(9, 7, 9, 8))));

            foreach (RoomKind kind in Enum.GetValues(typeof(RoomKind)))
                Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayText.Of(kind)), $"missing DisplayText for {kind}");

            foreach (PlanProblem problem in Enum.GetValues(typeof(PlanProblem)))
                if (problem != PlanProblem.None)
                    Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayText.Of(problem)), $"missing DisplayText for {problem}");
        }

        [Test]
        public void DoorRouteConnectsRoomsAndOutsideThroughExpectedDoors()
        {
            var plan = GuildPlan.Starting();
            var reception = plan.Reception;
            var classRoom = plan.Rooms.Single(r => r.Kind == RoomKind.ClassRoom);
            var office = plan.Rooms.Single(r => r.Kind == RoomKind.BossOffice);
            var quarters = plan.Rooms.Single(r => r.Kind == RoomKind.BossQuarters);
            var storage = plan.Rooms.Single(r => r.Kind == RoomKind.Storage);

            var classDoor = plan.Doors.Single(d => d.Connects(classRoom.Id) && d.Connects(reception.Id));
            var storageDoor = plan.Doors.Single(d => d.Connects(storage.Id) && d.Connects(reception.Id));
            var officeDoor = plan.Doors.Single(d => d.Connects(office.Id) && d.Connects(reception.Id));
            var quartersDoor = plan.Doors.Single(d => d.Connects(quarters.Id) && d.Connects(office.Id));

            // Circle (-13, 0) to counter queue (-1, 4.25): passes exactly the ClassRoom door.
            var circleToQueue = plan.DoorRoute(-13, 0, -1, 4.25);
            CollectionAssert.AreEqual(new[] { classDoor }, circleToQueue);

            // Outside (0, -10) to Storage (-0.5, 10): passes the entrance and the Storage door.
            var outsideToStorage = plan.DoorRoute(0, -10, -0.5, 10);
            CollectionAssert.AreEqual(new[] { plan.Entrance, storageDoor }, outsideToStorage);

            // BossQuarters (12.5, 4) from Reception (0, 0): reached only through BossOffice.
            var receptionToQuarters = plan.DoorRoute(0, 0, 12.5, 4);
            CollectionAssert.AreEqual(new[] { officeDoor, quartersDoor }, receptionToQuarters);
        }
    }
}
