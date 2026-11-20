using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

public class GuildHallTests : GuildSceneFixture
{
    [UnityTest]
    public IEnumerator BuildingBootsWithFiveRoomFloorsEveryDoorClearAndDoorlessNeighbourWallsBlocked()
    {
        yield return null;
        var salon = GameObject.Find("Salon");
        Assert.IsNotNull(salon, "one root for the building (Salon) must exist");
        Assert.IsNotNull(salon.transform.Find("Tejado"), "Tejado roof root must exist");
        Assert.IsNotNull(salon.transform.Find("Edificio"), "Edificio mesh root must exist");
        var colRoot = salon.transform.Find("Colisiones");
        Assert.IsNotNull(colRoot, "Colisiones collider root must exist");

        var plan = GuildPlan.Starting();
        var floorBoxes = colRoot.GetComponents<BoxCollider>().Where(b => Mathf.Approximately(b.center.y, -0.5f) && Mathf.Approximately(b.size.y, 1f)).ToList();
        Assert.AreEqual(plan.Rooms.Count, floorBoxes.Count, "expected one floor collider per room");
        foreach (var room in plan.Rooms)
        {
            var r = room.Rect;
            Vector3 expectedCenter = new Vector3((r.XMin + r.XMax) * 0.5f, -0.5f, (r.ZMin + r.ZMax) * 0.5f);
            Vector3 expectedSize = new Vector3(r.Width, 1f, r.Depth);
            Assert.IsTrue(floorBoxes.Any(b => (b.center - expectedCenter).sqrMagnitude < 0.001f && (b.size - expectedSize).sqrMagnitude < 0.001f),
                $"missing floor collider for {room.Kind} {room.Rect}");
        }

        // Capsule of NPC radius (0.32 m) sweeps cleanly through every door centre both ways.
        const float NpcRadius = 0.32f;
        foreach (var door in plan.Doors)
        {
            Vector3 dc = GuildHall.DoorCenter(door, 0f);
            Vector3 normal = door.Edge.IsHorizontal ? Vector3.forward : Vector3.right;
            Vector3 lowOffset = Vector3.up * 0.45f;
            Vector3 highOffset = Vector3.up * 1.55f;
            foreach (float dir in new[] { 1f, -1f })
            {
                Vector3 start = dc - normal * (1.1f * dir);
                bool hit = Physics.CapsuleCast(start + lowOffset, start + highOffset, NpcRadius, normal * dir, out var hitInfo, 2.2f, ~0, QueryTriggerInteraction.Ignore);
                Assert.IsFalse(hit, $"collider {hitInfo.collider?.name} blocks door {door.RoomA}<->{door.RoomB} at {dc} (dir {dir})");
            }
        }

        // Physics ray from each room centre to its neighbour's centre through a wall with no door is blocked.
        for (int i = 0; i < plan.Rooms.Count; i++)
        {
            for (int j = i + 1; j < plan.Rooms.Count; j++)
            {
                var a = plan.Rooms[i];
                var b = plan.Rooms[j];
                if (!a.Rect.TrySharedEdge(b.Rect, out _)) continue;
                if (plan.Doors.Any(d => !d.IsEntrance && d.Connects(a.Id) && d.Connects(b.Id))) continue;
                Vector3 ca = new Vector3((a.Rect.XMin + a.Rect.XMax) * 0.5f, 1.2f, (a.Rect.ZMin + a.Rect.ZMax) * 0.5f);
                Vector3 cb = new Vector3((b.Rect.XMin + b.Rect.XMax) * 0.5f, 1.2f, (b.Rect.ZMin + b.Rect.ZMax) * 0.5f);
                Assert.IsTrue(Physics.Linecast(ca, cb, ~0, QueryTriggerInteraction.Ignore),
                    $"ray between {a.Kind} and doorless neighbour {b.Kind} should be blocked by wall");
            }
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator SummonedAdventurerEntersReceptionWithinTwentySeconds()
    {
        var chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        yield return null;

        chat.Send("Novato", "!invocar guerrero");
        yield return null;
        var npc = Npcs().FirstOrDefault(n => n.Data.ViewerId == "novato");
        Assert.IsNotNull(npc, "summoned adventurer should spawn");
        Assert.IsTrue(GuildHall.RoomAt(npc.transform.position)?.Kind == RoomKind.ClassRoom,
            $"newly summoned adventurer should spawn on the circle in ClassRoom, was at {npc.transform.position}");

        Time.timeScale = 4f;
        float deadline = Time.time + 20f;
        while (Time.time < deadline && !(GuildHall.RoomAt(npc.transform.position)?.Kind == RoomKind.Reception && GuildHall.IsInReception(npc.transform.position, -0.25f)))
            yield return null;
        Time.timeScale = 1f;

        Assert.AreEqual(RoomKind.Reception, GuildHall.RoomAt(npc.transform.position)?.Kind,
            $"summoned adventurer did not enter Reception within 20s (ended at {npc.transform.position})");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator BossWalkingFromRoadReachesCounter()
    {
        // Put the Boss out on the road facing north (+z) towards the Reception entrance.
        Vector3 start = new Vector3(GuildHall.EntranceCenter.x, 1.1f, -24f);
        PutBossAt(start);
        Boss.transform.rotation = Quaternion.identity;
        yield return null;

        KeyDown(Key.W);
        float deadline = Time.realtimeSinceStartup + 25f;
        bool reached = false;
        while (Time.realtimeSinceStartup < deadline)
        {
            Vector3 p = Boss.transform.position;
            Vector3 target = p.z < GuildHall.EntranceCenter.z + 0.5f
                ? new Vector3(GuildHall.EntranceCenter.x, p.y, GuildHall.EntranceCenter.z + 1.5f)
                : new Vector3(GuildHall.Counter.x, p.y, GuildHall.Counter.z - 1.2f);
            Vector3 dir = target - p;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) Boss.transform.rotation = Quaternion.LookRotation(dir.normalized);
            yield return null;
            if (Vector3.Distance(Boss.transform.position, GuildHall.Counter) < 3f)
            {
                reached = true;
                break;
            }
        }
        KeysUp();

        Assert.IsTrue(reached, $"Boss walking from road did not reach the counter (ended at {Boss.transform.position}, counter at {GuildHall.Counter})");
    }

    [UnityTest, Timeout(30000)]
    public IEnumerator BossCoversMoreGroundHoldingLeftShiftThanWithout()
    {
        Vector3 start = new Vector3(0f, 1.1f, -50f);
        Quaternion south = Quaternion.Euler(0f, 180f, 0f);

        PutBossAt(start);
        Boss.transform.rotation = south;
        yield return null;

        KeyDown(Key.W);
        float walkEnd = Time.time + 2f;
        while (Time.time < walkEnd) yield return null;
        KeysUp();
        float walkDistance = Vector2.Distance(
            new Vector2(start.x, start.z),
            new Vector2(Boss.transform.position.x, Boss.transform.position.z));

        PutBossAt(start);
        Boss.transform.rotation = south;
        yield return null;

        KeyDown(Key.W, Key.LeftShift);
        float runEnd = Time.time + 2f;
        while (Time.time < runEnd) yield return null;
        KeysUp();
        float runDistance = Vector2.Distance(
            new Vector2(start.x, start.z),
            new Vector2(Boss.transform.position.x, Boss.transform.position.z));

        Assert.Greater(walkDistance, 5f, $"walking for 2 s should cover clear ground (was {walkDistance:0.00} m)");
        Assert.Greater(runDistance, walkDistance * 1.3f,
            $"holding Left Shift should cover substantially more ground in 2 s (run {runDistance:0.00} m vs walk {walkDistance:0.00} m)");
    }
}
