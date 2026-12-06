using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class MeadowOutingTests
{
    const float PlayerBodyHalfHeight = 0.9f;
    const float HeightTolerance = 0.05f;
    const float MinTeleportHeightDelta = 2.0f;
    const float MinArrowHeightDelta = 1.5f;
    const float ArrowMinDist = 5.0f;
    const float ArrowMaxDist = 11.0f;
    const float TallGrassExtraMin = 1.5f;
    const float TallGrassExtraMax = 3.5f;

    ArenaBootstrap Arena;
    ArenaPlayer Player;
    Keyboard Keys;
    Mouse Pointer;
    InputSettings savedSettings, testSettings;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Time.timeScale = 1f;
        ArenaBootstrap.OutingUsesCave = true;
        ArenaBootstrap.CaveFullyLitForTest = false;
        ArenaBootstrap.BossWoodcuttingExperience = 0;
        ArenaBootstrap.PendingBossWoodcuttingExperience = 0;
        ArenaBootstrap.ResetForestTestZonesForTest();
        Random.InitState(20261127);
        Outing.Current = null;
        Outing.PendingReturn = null;
        savedSettings = InputSystem.settings;
        testSettings = Object.Instantiate(savedSettings);
        testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testSettings;
        Keys = InputSystem.AddDevice<Keyboard>();
        Pointer = InputSystem.AddDevice<Mouse>();
        Keys.MakeCurrent();
        Pointer.MakeCurrent();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        ArenaBootstrap.OutingUsesCave = true;
        ArenaBootstrap.CaveFullyLitForTest = false;
        ArenaBootstrap.BossWoodcuttingExperience = 0;
        ArenaBootstrap.PendingBossWoodcuttingExperience = 0;
        ArenaBootstrap.ResetForestTestZonesForTest();
        RenderSettings.fog = false;
        Outing.Current = null;
        Outing.PendingReturn = null;
        Time.timeScale = 1f;
        if (Arena) Object.Destroy(Arena.gameObject);
        foreach (var screen in Object.FindObjectsByType<LoadingScreen>())
            Object.Destroy(screen.gameObject);
        InputSystem.RemoveDevice(Keys);
        InputSystem.RemoveDevice(Pointer);
        InputSystem.settings = savedSettings;
        Object.Destroy(testSettings);
        yield return null;
    }

    IEnumerator BootMeadowTestOuting(int seed)
    {
        var previous = Arena;
        ArenaBootstrap.StartMeadowTestOuting(seed);
        yield return null;

        float until = Time.unscaledTime + 10f;
        while (true)
        {
            var current = Object.FindAnyObjectByType<ArenaBootstrap>();
            if (current && current != previous && current.InMeadowOuting && current.Player && current.ForestRootForTest)
            {
                Arena = current;
                break;
            }
            if (Time.unscaledTime > until) Assert.Fail($"timed out waiting for meadow outing (seed {seed}) to boot");
            yield return null;
        }
        yield return null;
        Player = Arena.Player;
        Player.Sheath.DrawNow(); // as ArenaFixture: the fight is tested with the weapon in hand
        Arena.Fx.HitStopEnabled = false;
        Arena.StayInArenaOnReturnForTest = true;
    }

    static int FindDaySeed(Predicate<Errand> match)
    {
        for (int seed = 1; seed <= 250; seed++)
        {
            var probe = ArenaBootstrap.BuildMeadowTestOuting(seed, new List<ErrandZone>());
            if (probe?.Errand != null && !probe.Errand.Night && match(probe.Errand))
                return seed;
        }
        Assert.Fail("no meadow test seed matched predicate");
        return 1;
    }

    static bool IsWalkable(CaveMap nav, Vector3 pos)
    {
        var (cx, cz) = nav.WorldToCell(pos.x, pos.z);
        return nav.Walkable(cx, cz);
    }

    static float FlatDist(float ax, float az, float bx, float bz)
    {
        float dx = bx - ax, dz = bz - az;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static bool HasClearShotArc(CaveMap nav, float fromX, float fromZ, float toX, float toZ)
    {
        if (!CaveNav.ClearSight(nav, fromX, fromZ, toX, toZ)) return false;
        float startY = Relief.GroundHeight(nav, fromX, fromZ) + CaveNavTuning.EyeHeight;
        float endY = Relief.GroundHeight(nav, toX, toZ) + 0.4f;
        float dist = FlatDist(fromX, fromZ, toX, toZ);
        int steps = Mathf.Max(2, Mathf.CeilToInt(dist / 0.5f));
        for (int i = 1; i < steps; i++)
        {
            float t = i / (float)steps;
            float sx = Mathf.Lerp(fromX, toX, t);
            float sz = Mathf.Lerp(fromZ, toZ, t);
            float rayY = Mathf.Lerp(startY, endY, t);
            if (Relief.GroundHeight(nav, sx, sz) + 0.35f > rayY) return false;
        }
        return true;
    }

    [UnityTest]
    public IEnumerator MeadowUnitsStandOnGroundTeleportFollowsHeightAndCanReturn()
    {
        int seed = FindDaySeed(e => e.Enemies != null && e.Enemies.Sum(g => g.Count) > 0);
        ArenaBootstrap.ResetForestTestZonesForTest();
        yield return BootMeadowTestOuting(seed);

        Assert.IsTrue(Arena.InMeadowOuting, "outing must run as meadow");
        Assert.IsNotNull(Arena.Cave, "Arena.Cave must not be null");
        Assert.IsTrue(Arena.Cave.Relief, "meadow map must enable terrain relief");
        Assert.AreSame(Arena.ForestMap.Nav, Arena.Cave, "Arena.Cave must equal ForestMap.Nav");

        float playerFeetY = Player.transform.position.y - PlayerBodyHalfHeight;
        float playerGroundY = Arena.GroundY(Player.transform.position);
        Assert.IsTrue(IsWalkable(Arena.Cave, Player.transform.position), "player must start on a walkable cell");
        Assert.LessOrEqual(Mathf.Abs(playerFeetY - playerGroundY), HeightTolerance,
            $"player feet ({playerFeetY:0.00}) must sit on GroundY ({playerGroundY:0.00})");

        var living = Arena.Enemies.Where(e => e && e.Alive).ToList();
        Assert.Greater(living.Count, 0, "meadow errand should spawn living units");
        foreach (var unit in living)
        {
            float gy = Arena.GroundY(unit.transform.position);
            Assert.IsTrue(IsWalkable(Arena.Cave, unit.transform.position), $"{unit.Name} must stand on a walkable cell");
            Assert.LessOrEqual(Mathf.Abs(unit.transform.position.y - gy), HeightTolerance,
                $"{unit.Name} y ({unit.transform.position.y:0.00}) must sit on GroundY ({gy:0.00})");
        }

        // Teleport the player to a walkable cell at a clearly different elevation and confirm it stays grounded.
        var nav = Arena.Cave;
        Vector3? dest = null;
        for (int z = 2; z < nav.Height - 2 && !dest.HasValue; z += 2)
        {
            for (int x = 2; x < nav.Width - 2; x += 2)
            {
                if (!nav.Walkable(x, z)) continue;
                var (wx, wz) = nav.CellToWorld(x, z);
                float h = Relief.GroundHeight(nav, wx, wz);
                if (Mathf.Abs(h - playerGroundY) >= MinTeleportHeightDelta && Arena.Inside(new Vector3(wx, 0f, wz), ArenaPlayer.Radius))
                {
                    dest = new Vector3(wx, 0f, wz);
                    break;
                }
            }
        }
        Assert.IsTrue(dest.HasValue, "meadow must have a walkable cell with clearly different height");

        Player.PlaceAt(dest.Value, Player.Yaw);
        for (int f = 0; f < 4; f++) yield return null;

        float movedGroundY = Arena.GroundY(Player.transform.position);
        float movedFeetY = Player.transform.position.y - PlayerBodyHalfHeight;
        Assert.GreaterOrEqual(Mathf.Abs(movedGroundY - playerGroundY), MinTeleportHeightDelta * 0.75f,
            "teleported player must be at a clearly different height");
        Assert.LessOrEqual(Mathf.Abs(movedFeetY - movedGroundY), HeightTolerance,
            $"after teleport, player feet ({movedFeetY:0.00}) must sit on GroundY ({movedGroundY:0.00})");

        var outcome = Arena.ReturnFromForestForTest();
        for (int f = 0; f < 2; f++) yield return null;
        Assert.IsNotNull(outcome, "meadow outing must be able to return");
        Assert.IsNotNull(Arena.ForestOutcome, "Arena.ForestOutcome must be recorded on return");
        Assert.IsNull(Outing.PendingReturn, "test meadow outing must not set Outing.PendingReturn");
    }

    [UnityTest]
    public IEnumerator ArrowFiredAtEnemyAtDifferentHeightHitsTarget()
    {
        int seed = FindDaySeed(e => e.Enemies != null && e.Enemies.Sum(g => g.Count) > 0);
        ArenaBootstrap.ResetForestTestZonesForTest();
        yield return BootMeadowTestOuting(seed);
        Player.GodMode = true;

        var hostiles = Arena.Enemies.Where(e => e && !e.Ally && !e.Spec.IsPrey && !e.Hunter && e.Alive).ToList();
        Assert.Greater(hostiles.Count, 0, "meadow test seed must spawn at least one hostile");
        var target = hostiles[0];
        target.Passive = true;

        for (int i = 0; i < Arena.Party.Length; i++)
            if (Arena.Party[i]) Arena.Party[i].gameObject.SetActive(false);
        for (int i = 1; i < hostiles.Count; i++)
            hostiles[i].gameObject.SetActive(false);

        var nav = Arena.Cave;
        Vector3? shooterSpot = null;
        Vector3? targetSpot = null;
        for (int z = 4; z < nav.Height - 4 && !shooterSpot.HasValue; z += 3)
        {
            for (int x = 4; x < nav.Width - 4 && !shooterSpot.HasValue; x += 3)
            {
                if (!nav.Walkable(x, z)) continue;
                var (pwx, pwz) = nav.CellToWorld(x, z);
                if (!Arena.Inside(new Vector3(pwx, 0f, pwz), ArenaPlayer.Radius)) continue;
                float ph = Relief.GroundHeight(nav, pwx, pwz);

                for (int dz = -10; dz <= 10 && !shooterSpot.HasValue; dz += 2)
                {
                    for (int dx = -10; dx <= 10; dx += 2)
                    {
                        int ex = x + dx, ez = z + dz;
                        if (!nav.InBounds(ex, ez) || !nav.Walkable(ex, ez)) continue;
                        var (ewx, ewz) = nav.CellToWorld(ex, ez);
                        float dist = FlatDist(pwx, pwz, ewx, ewz);
                        if (dist < ArrowMinDist || dist > ArrowMaxDist) continue;
                        float eh = Relief.GroundHeight(nav, ewx, ewz);
                        if (Mathf.Abs(eh - ph) < MinArrowHeightDelta) continue;
                        if (!Arena.Inside(new Vector3(ewx, 0f, ewz), target.Radius)) continue;
                        if (!HasClearShotArc(nav, pwx, pwz, ewx, ewz)) continue;

                        shooterSpot = new Vector3(pwx, 0f, pwz);
                        targetSpot = new Vector3(ewx, 0f, ewz);
                        break;
                    }
                }
            }
        }
        Assert.IsTrue(shooterSpot.HasValue && targetSpot.HasValue,
            "meadow must contain a clear shot pair with a height difference");

        Player.PlaceAt(shooterSpot.Value, 0f);
        target.PlaceAt(targetSpot.Value, 0f);
        target.Wake(propagate: false);
        yield return null;

        Player.LookAt(target.Center);
        float hpBefore = target.Health;
        var blow = new Blow(15f, DamageKind.Pierce, Element.None, 0f, 0f, false, 0);
        Projectile.Fire(Arena, Player.View.transform.position, Player.View.transform.forward, blow, arrow: true);

        float until = Time.time + 0.9f;
        while (Time.time < until && target && target.Alive && target.Health >= hpBefore)
            yield return null;

        for (int f = 0; f < 2; f++) yield return null;
        Assert.IsTrue(!target || !target.Alive || target.Health < hpBefore,
            "arrow aimed at enemy at a different height must hit it");
    }

    [UnityTest]
    public IEnumerator EnemyDoesNotSeePlayerInTallGrassBeyondSpotRange()
    {
        int seed = FindDaySeed(e => e.Enemies != null && e.Enemies.Sum(g => g.Count) > 0);
        ArenaBootstrap.ResetForestTestZonesForTest();
        yield return BootMeadowTestOuting(seed);
        Player.GodMode = true;
        Assert.IsFalse(Arena.ForestIsNight, "tall grass sight test must run in daylight");

        var hostiles = Arena.Enemies.Where(e => e && !e.Ally && !e.Spec.IsPrey && !e.Hunter && e.Alive).ToList();
        Assert.Greater(hostiles.Count, 0, "meadow test seed must spawn at least one hostile");
        var observer = hostiles[0];

        for (int i = 0; i < Arena.Party.Length; i++)
            if (Arena.Party[i]) Arena.Party[i].gameObject.SetActive(false);
        for (int i = 1; i < hostiles.Count; i++)
            hostiles[i].gameObject.SetActive(false);

        var map = Arena.ForestMap;
        var nav = Arena.Cave;
        float minDist = CaveNavTuning.TallGrassSpotRange + TallGrassExtraMin;
        float maxDist = CaveNavTuning.TallGrassSpotRange + TallGrassExtraMax;

        Vector3? grassSpot = null;
        Vector3? observerSpot = null;
        int observerCellX = 0, observerCellZ = 0;

        for (int z = 4; z < nav.Height - 4 && !grassSpot.HasValue; z += 2)
        {
            for (int x = 4; x < nav.Width - 4 && !grassSpot.HasValue; x += 2)
            {
                if (map.At(x, z) != ForestGround.TallGrass || !nav.Walkable(x, z)) continue;
                var (gwx, gwz) = nav.CellToWorld(x, z);
                if (!Arena.Inside(new Vector3(gwx, 0f, gwz), ArenaPlayer.Radius)) continue;

                for (int dz = -10; dz <= 10 && !grassSpot.HasValue; dz += 2)
                {
                    for (int dx = -10; dx <= 10; dx += 2)
                    {
                        int ox = x + dx, oz = z + dz;
                        if (!nav.InBounds(ox, oz) || !nav.Walkable(ox, oz)) continue;
                        var (owx, owz) = nav.CellToWorld(ox, oz);
                        float dist = FlatDist(owx, owz, gwx, gwz);
                        if (dist < minDist || dist > maxDist) continue;
                        if (!Arena.Inside(new Vector3(owx, 0f, owz), observer.Radius)) continue;
                        if (!CaveNav.ClearSight(nav, owx, owz, gwx, gwz)) continue;
                        if (CaveNav.CanSpot(map, owx, owz, gwx, gwz)) continue;

                        grassSpot = new Vector3(gwx, 0f, gwz);
                        observerSpot = new Vector3(owx, 0f, owz);
                        observerCellX = ox;
                        observerCellZ = oz;
                        break;
                    }
                }
            }
        }
        Assert.IsTrue(grassSpot.HasValue && observerSpot.HasValue,
            "meadow must contain a TallGrass cell with clear sight beyond TallGrassSpotRange");

        float testDist = Vector2.Distance(
            new Vector2(observerSpot.Value.x, observerSpot.Value.z),
            new Vector2(grassSpot.Value.x, grassSpot.Value.z));
        var profile = SenseCatalog.Of(observer.Spec.Species);
        Assert.Greater(
            SenseRules.SightStimulus(profile, observer.Mind.Pericia, testDist, 0f, clearLine: true, sneaking: false, light: 1f),
            0f, "without tall grass the observer must be within sight range");

        float yawToPlayer = Mathf.Atan2(grassSpot.Value.x - observerSpot.Value.x, grassSpot.Value.z - observerSpot.Value.z) * Mathf.Rad2Deg;
        Player.PlaceAt(grassSpot.Value, 0f);
        observer.PlaceAt(observerSpot.Value, yawToPlayer);
        observer.SetDormant(nav.ChamberAt(observerCellX, observerCellZ));

        for (int f = 0; f < 16; f++) yield return null;

        Assert.IsTrue(observer.Dormant, "enemy must remain dormant when player stands in tall grass beyond spot range");
        Assert.AreEqual(Awareness.Calm, observer.CurrentAwareness, "enemy awareness must stay Calm in tall grass beyond spot range");
        Assert.LessOrEqual(observer.AlertLevel, 0.001f, "enemy alert level must not rise from sight in tall grass beyond spot range");

        var outcome = Arena.ReturnFromForestForTest();
        for (int f = 0; f < 2; f++) yield return null;
        Assert.IsNotNull(outcome, "meadow run must return cleanly");
    }
}
