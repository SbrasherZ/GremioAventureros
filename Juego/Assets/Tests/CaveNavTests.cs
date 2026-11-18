using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class CaveNavTests
    {
        static Adventurer Warrior(Rank rank) =>
            new Adventurer("Aldric", rank) { Class = AdventurerClass.Warrior, Level = Adventurer.MinLevel(rank) };

        static Adventurer Sorcerer(Rank rank) =>
            new Adventurer("Kaede", rank) { Class = AdventurerClass.Sorcerer, Level = Adventurer.MinLevel(rank) };

        [Test]
        public void FlowFollowsUCorridorWithoutRockOrCornerCuttingAndMarksUnreachableSelf()
        {
            var map = CaveMap.FromText(
                "###########",
                "#..#####..#",
                "#..#####..#",
                "#..~......#",
                "###########",
                "#.#........",
                "###########"
            );

            var goal = (9, 1);
            var flow = CaveFlow.Build(map, goal);

            var cur = (1, 1);
            var visited = new HashSet<(int, int)>();
            int limit = map.Width * map.Height;

            for (int step = 0; step < limit && cur != goal; step++)
            {
                Assert.IsTrue(visited.Add(cur), $"flow cycled at {cur}");
                var next = flow.Next(cur.Item1, cur.Item2);
                Assert.AreNotEqual(cur, next, $"flow stalled at {cur} before reaching {goal}");
                Assert.IsTrue(map.Walkable(next.X, next.Z), $"stepped onto rock at {next}");

                int dx = next.X - cur.Item1;
                int dz = next.Z - cur.Item2;
                Assert.LessOrEqual(Math.Abs(dx), 1);
                Assert.LessOrEqual(Math.Abs(dz), 1);
                if (dx != 0 && dz != 0)
                {
                    Assert.IsTrue(map.Walkable(cur.Item1 + dx, cur.Item2) && map.Walkable(cur.Item1, cur.Item2 + dz),
                        $"diagonal step {cur} -> {next} cut a rock corner");
                }
                cur = next;
            }

            Assert.AreEqual(goal, cur, "flow must reach goal along U-shaped corridor");
            Assert.AreEqual(goal, flow.Next(goal.Item1, goal.Item2), "at goal Next returns itself");
            Assert.AreEqual((1, 5), flow.Next(1, 5), "unreachable cell returns itself");
            Assert.AreEqual((4, 1), flow.Next(4, 1), "rock cell returns itself");
        }

        [Test]
        public void ClearLineDetectsWallsAndStaysTrueAlongCorridor()
        {
            var map = CaveMap.FromText(
                "###########",
                "#E.#####..#",
                "#..#####..#",
                "#..~......#",
                "###########"
            );

            var leftArm = map.CellToWorld(1, 1);
            var rightArm = map.CellToWorld(9, 1);
            Assert.IsFalse(CaveNav.ClearLine(map, leftArm, rightArm), "wall separates the two arms of the U");

            var corridorStart = map.CellToWorld(1, 3);
            var corridorEnd = map.CellToWorld(9, 3);
            Assert.IsTrue(CaveNav.ClearLine(map, corridorStart, corridorEnd), "straight corridor with water has clear line");
        }

        [Test]
        public void FlowFromBossReachesEntranceAcrossThirtyGeneratedCaves()
        {
            var configs = new[]
            {
                (rank: Rank.F, difficulty: 0.8),
                (rank: Rank.F, difficulty: 1.0),
                (rank: Rank.C, difficulty: 1.3),
            };

            for (int i = 0; i < 30; i++)
            {
                var (rank, diff) = configs[i % configs.Length];
                var party = PartyProfile.Of(new[] { Warrior(rank), Sorcerer(rank) });
                var mission = new Mission($"Cueva {i}", rank, true, 400, diff);
                var plan = DungeonDirector.Plan(mission, party, i + 1);
                var map = CaveGenerator.Generate(plan, i + 101);

                var boss = map.Chambers.First(c => c.Kind == DungeonRoomKind.Boss);
                var flow = CaveFlow.Build(map, map.Entrance, maxRadius: map.Width * map.Height);

                var cur = (boss.X, boss.Z);
                int maxSteps = map.Width * map.Height;
                int steps = 0;

                while (cur != map.Entrance && steps < maxSteps)
                {
                    var next = flow.Next(cur.X, cur.Z);
                    Assert.AreNotEqual(cur, next, $"seed {i + 1}: stalled at {cur} on way from boss to entrance");
                    Assert.IsTrue(map.Walkable(next.X, next.Z), $"seed {i + 1}: stepped onto rock at {next}");

                    int dx = next.X - cur.X;
                    int dz = next.Z - cur.Z;
                    if (dx != 0 && dz != 0)
                    {
                        Assert.IsTrue(map.Walkable(cur.X + dx, cur.Z) && map.Walkable(cur.X, cur.Z + dz),
                            $"seed {i + 1}: diagonal step {cur} -> {next} cut a rock corner");
                    }

                    cur = next;
                    steps++;
                }

                Assert.AreEqual(map.Entrance, cur, $"seed {i + 1}: flow from boss did not reach entrance");
            }
        }

        [Test]
        public void FlowRespectsDefaultRadiusLimit()
        {
            int len = CaveNavTuning.FlowRadius + 15;
            var row = "#" + new string('.', len) + "#";
            var wall = new string('#', len + 2);
            var map = CaveMap.FromText(wall, row, wall);

            var flow = CaveFlow.Build(map, (1, 1));
            Assert.GreaterOrEqual(flow.DistanceAt(1 + CaveNavTuning.FlowRadius, 1), 0);
            Assert.AreEqual(-1, flow.DistanceAt(1 + CaveNavTuning.FlowRadius + 1, 1));
            Assert.AreEqual((1 + CaveNavTuning.FlowRadius + 1, 1), flow.Next(1 + CaveNavTuning.FlowRadius + 1, 1));
        }
    }
}
