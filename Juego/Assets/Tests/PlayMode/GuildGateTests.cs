using System;
using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GuildGateTests : GuildSceneFixture
{
    [UnitySetUp]
    public IEnumerator ClearOutingBefore()
    {
        Outing.Current = null;
        Outing.PendingReturn = null;
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator ClearOutingAfter()
    {
        Outing.Current = null;
        Outing.PendingReturn = null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator GuildBootsWithOpenGateAtEndOfMainRoadAndDistantMountainsWithoutOldRing()
    {
        Assert.IsTrue(Game.GateOpen, "gate should start open");
        Assert.IsFalse(Territory.OldMountainRing, "legacy enclosing mountain ring should be disabled");

        float roadDistance = Vector3.Distance(
            new Vector3(GuildBootstrap.MainRoadStart.x, 0f, GuildBootstrap.MainRoadStart.z),
            new Vector3(Game.GateDoorwayCentre.x, 0f, Game.GateDoorwayCentre.z));
        Assert.AreEqual(GuildBootstrap.MainRoadLength, roadDistance, 0.05f, "gate should sit MainRoadLength from path start");

        Assert.IsNotNull(GameObject.Find("Camino principal"), "main road should exist");
        Assert.IsNotNull(GameObject.Find("Plaza"), "existing square and camp path should remain");
        Assert.IsNotNull(GameObject.Find("Porton"), "gate should exist");

        var terrainMesh = GameObject.Find("Terreno").GetComponent<MeshFilter>().sharedMesh;
        float maxTerrainY = terrainMesh.vertices.Max(v => v.y);
        Assert.LessOrEqual(maxTerrainY, 12.5f, "terrain should only have low rolling hills, not the old mountain ring");

        Assert.IsNotNull(Territory.MountainsRoot, "distant mountain ranges should be built");
        var mountainMeshes = Territory.MountainsRoot.GetComponentsInChildren<MeshFilter>();
        Assert.GreaterOrEqual(mountainMeshes.Length, 4, "expected multiple layered distant ridges");
        Assert.IsEmpty(Territory.MountainsRoot.GetComponentsInChildren<Collider>(), "distant mountains need no colliders");

        foreach (var mf in mountainMeshes)
        {
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 world = mf.transform.TransformPoint(v);
                float dist = new Vector2(world.x, world.z).magnitude;
                Assert.GreaterOrEqual(dist, Territory.MountainNear - 0.01f,
                    $"mountain vertex in {mf.name} at {world} is closer than MountainNear");
            }
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator NoMountainRangeWithinThirtyFiveDegreesOfRoadDirection()
    {
        Vector3 roadDir = new Vector3(
            Game.GateDoorwayCentre.x - GuildBootstrap.MainRoadStart.x,
            0f,
            Game.GateDoorwayCentre.z - GuildBootstrap.MainRoadStart.z).normalized;

        var mountainMeshes = Territory.MountainsRoot.GetComponentsInChildren<MeshFilter>();
        Assert.Greater(mountainMeshes.Length, 0);

        foreach (var mf in mountainMeshes)
        {
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 world = mf.transform.TransformPoint(v);
                Vector3 flat = new Vector3(world.x, 0f, world.z);
                float angle = Vector3.Angle(flat, roadDir);
                Assert.Greater(angle, Territory.RoadClearAngleDeg,
                    $"mountain vertex in {mf.name} at angle {angle:0.0} deg intrudes within {Territory.RoadClearAngleDeg} deg of road");
            }
        }
        yield return null;
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator OutingPanelPreparesOutingWithoutLoadingArenaAndMapStartsIt()
    {
        // Crossing with nothing prepared opens the map with the dungeon entry unavailable and leaves the scene untouched.
        Game.CrossGateForTest();
        Assert.IsTrue(Game.MapOpen, "crossing open gate should open the destination map");
        Assert.IsNull(Outing.Current);
        Assert.IsNull(Game.PreparedOuting);
        Assert.IsTrue(string.IsNullOrEmpty(Game.RequestedSceneForTest));
        Assert.AreEqual("SampleScene", SceneManager.GetActiveScene().name);
        Game.CloseMapForTest();
        Assert.IsFalse(Game.MapOpen);

        // Open the O panel, move down past the contracts to pick two idle eligible adventurers, and confirm with Enter.
        int missionRows = Game.Guild.Board.Count(m => m.IsDungeon && !m.IsAscension && Game.Guild.Available(m));
        Assert.Greater(missionRows, 0, "expected at least one daytime dungeon contract on day 1");
        // Playable errands are listed below the dungeons, so the cursor walks past them too.
        missionRows += Game.Guild.Board.Count(m => ErrandBoardTuning.IsPlayableErrand(m) && Game.Guild.Available(m));

        yield return Press(Key.O);
        for (int i = 0; i < missionRows; i++) yield return Press(Key.DownArrow);
        yield return Press(Key.Space);
        yield return Press(Key.DownArrow);
        yield return Press(Key.Space);
        yield return Press(Key.Enter);

        Assert.IsNotNull(Game.PreparedOuting, "confirming the O panel should prepare the outing");
        Assert.IsNull(Outing.Current, "confirming the O panel must not set Outing.Current");
        Assert.IsTrue(string.IsNullOrEmpty(Game.RequestedSceneForTest), "confirming the O panel must not request Arena");
        Assert.AreEqual("SampleScene", SceneManager.GetActiveScene().name);

        // Reopening O lets the Boss cancel the prepared outing.
        yield return Press(Key.O);
        yield return Press(Key.Delete);
        Assert.IsNull(Game.PreparedOuting, "Delete in reopened O panel should cancel the prepared outing");

        // Prepare via test hook, cross the open gate to open the map, then choose the dungeon to launch the outing.
        var mission = Game.Guild.Board.First(m => m.IsDungeon && !m.IsAscension && Game.Guild.Available(m));
        var eligible = Npcs().Where(n => n.Current == AdventurerNpc.State.Idle && OutingRules.CanJoin(n.Data, mission, Game.Guild)).Take(2).ToArray();
        Assert.AreEqual(2, eligible.Length, "expected two eligible idle adventurers");

        Game.PrepareOutingForTest(mission, eligible[0], eligible[1]);
        Assert.IsNotNull(Game.PreparedOuting);
        Assert.IsNull(Outing.Current);

        Game.CrossGateForTest();
        Assert.IsTrue(Game.MapOpen, "crossing open gate must open the destination map");
        Assert.IsNull(Outing.Current, "crossing open gate must not start the outing before choosing a destination");
        Assert.IsNotNull(Game.PreparedOuting, "prepared outing stays intact until Partir is chosen");

        Game.ChooseDestinationForTest(GuildBootstrap.DungeonDestinationId);
        Assert.IsFalse(Game.MapOpen, "choosing the dungeon destination closes the map");
        Assert.IsNotNull(Outing.Current, "choosing dungeon must set Outing.Current");
        Assert.IsNull(Game.PreparedOuting, "prepared outing is consumed when departing");
        Assert.AreEqual(ArenaBootstrap.SceneName, Game.RequestedSceneForTest, "choosing dungeon must request the arena scene");

        float until = Time.realtimeSinceStartup + 20f;
        while (!UnityEngine.Object.FindAnyObjectByType<ArenaBootstrap>() && Time.realtimeSinceStartup < until)
            yield return null;
        yield return null;
        var arena = UnityEngine.Object.FindAnyObjectByType<ArenaBootstrap>();
        Assert.IsNotNull(arena, "arena should boot after choosing the dungeon");
        Assert.IsNotNull(arena.ActiveOuting);
    }

    [UnityTest]
    public IEnumerator ClosedGateBlocksPlayerAndCrossGateForTestDoesNotStartOuting()
    {
        var mission = Game.Guild.Board.First(m => m.IsDungeon && !m.IsAscension && Game.Guild.Available(m));
        var eligible = Npcs().Where(n => n.Current == AdventurerNpc.State.Idle && OutingRules.CanJoin(n.Data, mission, Game.Guild)).Take(2).ToArray();
        Assert.AreEqual(2, eligible.Length);

        Game.PrepareOutingForTest(mission, eligible[0], eligible[1]);
        Game.ToggleGateForTest();
        Assert.IsFalse(Game.GateOpen, "gate should be closed after toggling");

        Game.CrossGateForTest();
        Assert.IsFalse(Game.MapOpen, "CrossGateForTest must not open map when gate is closed");
        Assert.IsNull(Outing.Current, "CrossGateForTest must not start outing when gate is closed");
        Assert.IsTrue(string.IsNullOrEmpty(Game.RequestedSceneForTest));
        Assert.IsNotNull(Game.PreparedOuting);

        // The doors take GateSwingSeconds to shut; only then is the doorway blocked.
        yield return new WaitForSeconds(GuildBootstrap.GateSwingSeconds + 0.3f);

        // Place Boss on the guild side in front of the closed doorway and push outward (-z).
        PutBossAt(Game.GateDoorwayCentre + new Vector3(0f, 1.1f, 2.0f));
        Boss.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        yield return null;

        KeyDown(Key.W);
        float pushEnd = Time.time + 1.2f;
        while (Time.time < pushEnd)
        {
            Boss.Move(Vector3.back * (5f * Time.deltaTime));
            yield return null;
        }
        KeysUp();

        Assert.Greater(Boss.transform.position.z, Game.GateDoorwayCentre.z, "closed gate must block the player on the guild side");
        Assert.IsNull(Outing.Current, "pushing against closed gate must not start the outing");

        // Pressing E within GateInteractRange toggles the gate open over GateSwingSeconds.
        PutBossAt(Game.GateDoorwayCentre + new Vector3(0f, 1.1f, 2.5f));
        yield return Press(Key.E);
        yield return new WaitForSeconds(GuildBootstrap.GateSwingSeconds + 0.4f);
        Assert.IsTrue(Game.GateOpen, "E within GateInteractRange should swing the gate open");
    }

    [UnityTest]
    public IEnumerator ReturningFromOutingSpawnsPlayerInsideGateFacingGuild()
    {
        var mission = Game.Guild.Board.First(m => m.IsDungeon && !m.IsAscension && Game.Guild.Available(m));
        var eligible = Npcs().Where(n => OutingRules.CanJoin(n.Data, mission, Game.Guild)).Take(2).ToArray();
        Assert.AreEqual(2, eligible.Length);

        var outing = new Outing(mission, new[] { eligible[0].Data, eligible[1].Data }, 123);
        Outing.PendingReturn = new OutingReturn(outing, won: true, abandoned: false, fallen: Array.Empty<Adventurer>(), elapsedSeconds: 30.0);

        yield return BootScene();

        Assert.IsNull(Outing.PendingReturn, "PendingReturn should be settled on return");
        Assert.Greater(Boss.transform.position.z, Game.GateDoorwayCentre.z, "player must stand on the guild side of the gate");

        float dist = Vector2.Distance(
            new Vector2(Boss.transform.position.x, Boss.transform.position.z),
            new Vector2(Game.GateDoorwayCentre.x, Game.GateDoorwayCentre.z));
        Assert.LessOrEqual(dist, 6f, $"player should spawn within 6 m of the gate (was {dist:0.00} m)");

        Vector3 toGuild = new Vector3(-Boss.transform.position.x, 0f, -Boss.transform.position.z).normalized;
        float facing = Vector3.Dot(new Vector3(Boss.transform.forward.x, 0f, Boss.transform.forward.z).normalized, toGuild);
        Assert.Greater(facing, 0.9f, "player should face toward the guild on return");
    }

    [UnityTest]
    public IEnumerator HardcoreReturnBuriesWhoeverNobodyRevived()
    {
        Game.Guild.Hardcore = true;
        var mission = Game.Guild.Board.First(m => m.IsDungeon && !m.IsAscension && Game.Guild.Available(m));
        var eligible = Npcs().Where(n => OutingRules.CanJoin(n.Data, mission, Game.Guild)).Take(2).ToArray();
        Assert.AreEqual(2, eligible.Length);
        // Names the generator cannot repeat: the reboot reseeds it, and a replacement could take a dead one's name.
        eligible[0].Data.Name = eligible[0].Data.Alias = "Prueba En Pie";
        eligible[1].Data.Name = eligible[1].Data.Alias = "Prueba Caído";
        string standing = eligible[0].Data.Name, down = eligible[1].Data.Name;
        Game.Save();

        var outing = new Outing(mission, new[] { eligible[0].Data, eligible[1].Data }, 123);
        Outing.PendingReturn = new OutingReturn(outing, won: true, abandoned: false, fallen: new[] { eligible[1].Data }, elapsedSeconds: 30.0);

        yield return BootScene();

        Assert.IsNull(Outing.PendingReturn);
        Assert.IsTrue(Game.Guild.Adventurers.Exists(a => a.Name == standing));
        Assert.IsFalse(Game.Guild.Adventurers.Exists(a => a.Name == down), "the unconscious one died");
        StringAssert.Contains($"{down}: murió en combate", Game.ReturnSummaryText);
    }

    [UnityTest, Timeout(30000)]
    public IEnumerator PreparingOutingEscortsBossDownMainRoadAndCancellingReleasesThem()
    {
        var mission = Game.Guild.Board.First(m => m.IsDungeon && !m.IsAscension && Game.Guild.Available(m));
        var eligible = Npcs().Where(n => n.Current == AdventurerNpc.State.Idle && OutingRules.CanJoin(n.Data, mission, Game.Guild)).Take(2).ToArray();
        Assert.AreEqual(2, eligible.Length);

        Game.PrepareOutingForTest(mission, eligible[0], eligible[1]);
        yield return null;
        Assert.AreEqual(AdventurerNpc.State.Escorting, eligible[0].Current);
        Assert.AreEqual(AdventurerNpc.State.Escorting, eligible[1].Current);
        Assert.IsTrue(eligible[0].HasPartyTag);
        Assert.IsTrue(eligible[1].HasPartyTag);

        PutBossAt(GuildBootstrap.MainRoadStart + new Vector3(0f, 1.1f, -30f));
        yield return new WaitForSeconds(6f);

        for (int i = 0; i < eligible.Length; i++)
        {
            float dist = Vector2.Distance(
                new Vector2(eligible[i].transform.position.x, eligible[i].transform.position.z),
                new Vector2(Boss.transform.position.x, Boss.transform.position.z));
            Assert.LessOrEqual(dist, 6f, $"escort {eligible[i].Data.Name} should stay within 6 m of Boss (was {dist:0.00} m)");
            Assert.AreEqual(AdventurerNpc.State.Escorting, eligible[i].Current);
        }

        yield return Press(Key.O);
        yield return Press(Key.Delete);
        yield return null;

        Assert.IsNull(Game.PreparedOuting);
        Assert.AreNotEqual(AdventurerNpc.State.Escorting, eligible[0].Current);
        Assert.AreNotEqual(AdventurerNpc.State.Escorting, eligible[1].Current);
        Assert.IsFalse(eligible[0].HasPartyTag);
        Assert.IsFalse(eligible[1].HasPartyTag);
    }

    [UnityTest]
    public IEnumerator EscortingAdventurerCannotBeChosenForSecondOuting()
    {
        var dungeons = Game.Guild.Board.Where(m => m.IsDungeon && !m.IsAscension && Game.Guild.Available(m)).Take(2).ToArray();
        Assert.AreEqual(2, dungeons.Length, "expected at least two daytime dungeon contracts");

        var eligible = Npcs().Where(n => n.Current == AdventurerNpc.State.Idle && OutingRules.CanJoin(n.Data, dungeons[0], Game.Guild)).Take(3).ToArray();
        Assert.AreEqual(3, eligible.Length, "expected at least three eligible adventurers");

        Game.PrepareOutingForTest(dungeons[0], eligible[0], eligible[1]);
        Assert.AreEqual(AdventurerNpc.State.Escorting, eligible[0].Current);
        Assert.AreEqual(AdventurerNpc.State.Escorting, eligible[1].Current);

        Game.PrepareOutingForTest(dungeons[1], eligible[0], eligible[2]);
        Assert.AreSame(dungeons[0], Game.PreparedOuting.Mission, "escorting adventurer cannot be chosen for a second outing");
        Assert.AreSame(eligible[0].Data, Game.PreparedOuting.Party[0]);
        Assert.AreSame(eligible[1].Data, Game.PreparedOuting.Party[1]);
        Assert.AreEqual(AdventurerNpc.State.Escorting, eligible[0].Current);
        Assert.AreEqual(AdventurerNpc.State.Escorting, eligible[1].Current);
        Assert.AreEqual(AdventurerNpc.State.Idle, eligible[2].Current);
        yield return null;
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator GateMapBlocksGreyedDestinationsClosesBackInsideAndStartsDungeonWhenChosen()
    {
        var mission = Game.Guild.Board.First(m => m.IsDungeon && !m.IsAscension && Game.Guild.Available(m));
        var eligible = Npcs().Where(n => n.Current == AdventurerNpc.State.Idle && OutingRules.CanJoin(n.Data, mission, Game.Guild)).Take(2).ToArray();
        Assert.AreEqual(2, eligible.Length);

        Game.PrepareOutingForTest(mission, eligible[0], eligible[1]);
        Game.CrossGateForTest();

        Assert.IsTrue(Game.MapOpen, "crossing open gate should open the map");
        Assert.IsNull(Outing.Current);
        Assert.IsTrue(string.IsNullOrEmpty(Game.RequestedSceneForTest));

        Game.ChooseDestinationForTest(GuildBootstrap.OtherTownDestinationId);
        Assert.IsTrue(Game.MapOpen, "greyed-out other town destination cannot be chosen");
        Assert.IsNull(Outing.Current);
        Assert.IsTrue(string.IsNullOrEmpty(Game.RequestedSceneForTest));

        Game.ChooseDestinationForTest(GuildBootstrap.NearbyForestDestinationId);
        Assert.IsTrue(Game.MapOpen, "greyed-out nearby forest destination cannot be chosen");
        Assert.IsNull(Outing.Current);
        Assert.IsTrue(string.IsNullOrEmpty(Game.RequestedSceneForTest));

        Game.CloseMapForTest();
        Assert.IsFalse(Game.MapOpen);
        Assert.Greater(Boss.transform.position.z, Game.GateDoorwayCentre.z, "closing map must leave Boss on the guild side of the gate");
        Assert.IsNotNull(Game.PreparedOuting, "closing map must keep the outing prepared");

        Game.CrossGateForTest();
        Assert.IsTrue(Game.MapOpen);
        Game.ChooseDestinationForTest(GuildBootstrap.DungeonDestinationId);
        Assert.IsFalse(Game.MapOpen);
        Assert.IsNotNull(Outing.Current);
        Assert.IsNull(Game.PreparedOuting);
        Assert.AreEqual(ArenaBootstrap.SceneName, Game.RequestedSceneForTest);

        float until = Time.realtimeSinceStartup + 20f;
        while (!UnityEngine.Object.FindAnyObjectByType<ArenaBootstrap>() && Time.realtimeSinceStartup < until)
            yield return null;
        yield return null;
        Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<ArenaBootstrap>());
    }

    [UnityTest]
    public IEnumerator GateMapWithNothingPreparedMarksDungeonUnavailableAndDoesNothing()
    {
        Assert.IsNull(Game.PreparedOuting);
        Game.CrossGateForTest();
        Assert.IsTrue(Game.MapOpen);

        var destinations = Game.DestinationsForTest;
        Assert.AreEqual(3, destinations.Count);
        Assert.AreEqual(GuildBootstrap.DungeonDestinationId, destinations[0].Id);
        Assert.IsFalse(destinations[0].Available);
        StringAssert.Contains("Tu grupo no eligió misión (tecla O)", destinations[0].Description);
        Assert.IsFalse(destinations[1].Available);
        Assert.IsFalse(destinations[2].Available);

        Game.ChooseDestinationForTest(GuildBootstrap.DungeonDestinationId);
        Assert.IsTrue(Game.MapOpen, "unavailable dungeon entry must not close map or start outing");
        Assert.IsNull(Outing.Current);
        Assert.IsTrue(string.IsNullOrEmpty(Game.RequestedSceneForTest));

        Game.CloseMapForTest();
        Assert.IsFalse(Game.MapOpen);
        yield return null;
    }

    [UnityTest]
    public IEnumerator ReturningWonOutingWithCoreShowsCrownBlockAndAppliesExactRules()
    {
        var mission = Game.Guild.Board.First(m => m.IsDungeon && !m.IsAscension && Game.Guild.Available(m));
        var eligible = Npcs().Where(n => n.Current == AdventurerNpc.State.Idle && OutingRules.CanJoin(n.Data, mission, Game.Guild)).Take(2).ToArray();
        Assert.AreEqual(2, eligible.Length);

        int repBefore = Game.Guild.Reputation;
        int copperBefore = Game.Guild.Copper;
        int expectedRepDelta = Guild.ReputationFor(mission, MissionResult.Success);
        int expectedContract = (int)Math.Round(mission.Reward * (1 + Game.Guild.Commission));
        int expectedContractProfit = expectedContract - mission.Reward;

        var haul = new OutingHaul { Copper = 45, HasCore = true };
        haul.AddResource("gel_slime", 2);
        var outing = new Outing(mission, new[] { eligible[0].Data, eligible[1].Data }, 123);
        Outing.PendingReturn = new OutingReturn(outing, won: true, abandoned: false, fallen: Array.Empty<Adventurer>(), elapsedSeconds: 30.0, haul: haul);

        yield return BootScene();

        Assert.IsTrue(Game.ReturnSummaryOpen, "return summary should be open after returning from an outing");
        Assert.IsTrue(Game.ReturnSummaryHasCrownBlock, "return summary must show the Crown core block when haul holds the core");
        StringAssert.Contains("Núcleo entregado a la Corona", Game.ReturnSummaryText);
        StringAssert.Contains(eligible[0].Data.ShownName, Game.ReturnSummaryText);
        StringAssert.Contains(eligible[1].Data.ShownName, Game.ReturnSummaryText);

        Assert.AreEqual(expectedRepDelta, Game.Guild.Reputation - repBefore, "guild reputation/prestige must match the rules");
        int expectedCore = mission.Reward / 2;
        Assert.AreEqual(expectedContractProfit + expectedCore, Game.Guild.Copper - copperBefore, "guild copper must match contract profit plus the Crown core payment; the haul copper is shared, never for the till");
        StringAssert.Contains("Pago de la Corona por el núcleo", Game.ReturnSummaryText);

        foreach (var member in outing.Party)
        {
            var npc = Npcs().First(n => n.Data.Name == member.Name);
            float dist = Vector2.Distance(
                new Vector2(npc.transform.position.x, npc.transform.position.z),
                new Vector2(Boss.transform.position.x, Boss.transform.position.z));
            Assert.LessOrEqual(dist, 4f, $"returning survivor {member.Name} should appear beside Boss at the gate");
            Assert.AreEqual(AdventurerNpc.State.Returning, npc.Current);
        }

        yield return Press(Key.E);
        Assert.IsFalse(Game.ReturnSummaryOpen, "E should dismiss the return summary");
    }

    [UnityTest]
    public IEnumerator TerrainIsFlatUnderRoadAndAroundGateWithTowersAndStubsGrounded()
    {
        yield return null;
        Assert.AreEqual(45f, Territory.GateFlatRadius, 0.001f);
        Assert.AreEqual(35f, Territory.GateFlatBlend, 0.001f);

        var terrenoCollider = GameObject.Find("Terreno").GetComponent<MeshCollider>();
        Assert.IsNotNull(terrenoCollider, "Terreno MeshCollider must exist");

        float SampleTerrainY(float x, float z)
        {
            var ray = new Ray(new Vector3(x, 50f, z), Vector3.down);
            Assert.IsTrue(terrenoCollider.Raycast(ray, out var hit, 100f), $"terrain raycast missed at ({x}, {z})");
            return hit.point.y;
        }

        Vector3 gate = Game.GateDoorwayCentre;
        Assert.AreEqual(0f, SampleTerrainY(gate.x, gate.z), 0.001f, "terrain must be y = 0 at the gate");

        // Both gate towers (x = ±5.5 m) and both wall stubs (up to ±13.5 m).
        float towerX = GuildBootstrap.GateWidth * 0.5f + 2f;
        foreach (float side in new[] { -1f, 1f })
        {
            Assert.AreEqual(0f, SampleTerrainY(side * towerX, gate.z), 0.001f, $"terrain must be y = 0 at tower side {side}");
            Assert.AreEqual(0f, SampleTerrainY(side * 13.5f, gate.z), 0.001f, $"terrain must be y = 0 at wall stub side {side}");
        }

        // Along the road centre line every 10 m from MainRoadStartZ to the gate (and past the gate within GateFlatRadius).
        for (float z = GuildBootstrap.MainRoadStartZ; z >= gate.z - 10f; z -= 10f)
            Assert.AreEqual(0f, SampleTerrainY(0f, z), 0.001f, $"terrain must be y = 0 along road centre at z = {z:0.0}");
        Assert.AreEqual(0f, SampleTerrainY(0f, gate.z), 0.001f, "terrain must be y = 0 at gate end of road");

        // Camp pitches and town plots stay flat at y = 0.
        for (int i = 0; i < GuildBootstrap.Pitches; i++)
        {
            Vector3 p = GuildBootstrap.Pitch(i);
            Assert.AreEqual(0f, SampleTerrainY(p.x, p.z), 0.001f, $"camp pitch {i} must stay flat at y = 0");
        }
        foreach (var plot in Territory.Plots)
            Assert.AreEqual(0f, SampleTerrainY(plot.Center.x, plot.Center.z), 0.001f, $"plot {plot.Index} must stay flat at y = 0");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator DepartingAdventurerStaysVisiblePastDoorVanishesAtGateAndReturnsFromGate()
    {
        var npc = Npcs().First(n => n.Current == AdventurerNpc.State.Idle);
        var mission = Game.Guild.Board.First(m => !m.IsDungeon && Game.Guild.Available(m) && Game.Guild.CanAccept(npc.Data, m));
        Assert.IsTrue(Game.Guild.Authorize(npc.Data, mission), "expected an acceptable solo mission");

        const float missionDuration = 4f;
        npc.Depart(mission, missionDuration);
        Assert.AreEqual(AdventurerNpc.State.ToDoor, npc.Current);

        Time.timeScale = 20f;
        bool seenPastDoor = false;
        float deadline = Time.time + 90f;
        while (npc.Current == AdventurerNpc.State.ToDoor && Time.time < deadline)
        {
            if (npc.transform.position.z < GuildHall.EntranceOutside.z - 5f)
            {
                Assert.IsTrue(npc.Visible, "departing adventurer must stay visible past the guild door");
                seenPastDoor = true;
            }
            yield return null;
        }

        Assert.IsTrue(seenPastDoor, "departing adventurer should be observed walking past the guild door");
        Assert.AreEqual(AdventurerNpc.State.OnMission, npc.Current, "adventurer should enter OnMission after reaching the gate");
        Assert.IsFalse(npc.Visible, "adventurer must be hidden once on mission at the gate");
        float distAtHide = Vector2.Distance(
            new Vector2(npc.transform.position.x, npc.transform.position.z),
            new Vector2(Game.GateDoorwayCentre.x, Game.GateDoorwayCentre.z));
        Assert.LessOrEqual(distAtHide, 10f, "adventurer should vanish at the town gate");

        float missionStart = Time.time;
        deadline = Time.time + 30f;
        while (npc.Current == AdventurerNpc.State.OnMission && Time.time < deadline)
            yield return null;

        Assert.GreaterOrEqual(Time.time - missionStart, missionDuration - 0.05f, "mission timer must start counting at the gate");
        Assert.AreEqual(AdventurerNpc.State.Returning, npc.Current, "adventurer should switch to Returning when mission ends");
        Assert.IsTrue(npc.Visible, "returning adventurer must become visible immediately");
        float distAtReturn = Vector2.Distance(
            new Vector2(npc.transform.position.x, npc.transform.position.z),
            new Vector2(Game.GateDoorwayCentre.x, Game.GateDoorwayCentre.z));
        Assert.LessOrEqual(distAtReturn, 10f, "returning adventurer must first show up within 10 m of the gate");

        Time.timeScale = 1f;
    }
}
