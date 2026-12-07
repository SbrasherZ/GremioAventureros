using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = System.Random;

public class WildlifeOutingTests
{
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
        UnityEngine.Random.InitState(20261202);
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

    IEnumerator BootTemplateOuting(string templateId, int seed, bool withCompanion = true)
    {
        var previous = Arena;
        var lib = ArenaBootstrap.GetErrandLibrary();
        var zones = new List<ErrandZone>();
        var rank = lib.FindTemplate(templateId).Ranks[0];
        var errand = lib.Generate(templateId, rank, seed, zones);
        Assert.IsNotNull(errand, $"template {templateId} must generate a rank {rank} errand");

        var warrior = new Adventurer("Bram", Rank.F) { Class = AdventurerClass.Warrior, Level = ForestGameTuning.TestCompanionLevel };
        var mission = new Mission(errand.Title, errand.Rank, false, errand.Reward, 1.0) { Night = errand.Night };
        var party = withCompanion ? new[] { warrior } : new Adventurer[0];
        var outing = new Outing(mission, party, seed) { Errand = errand, IsTest = true };

        Time.timeScale = 1f;
        Outing.Current = outing;
        Outing.PendingReturn = null;
        ArenaBootstrap.LoadOutingForTest(errand.Title);
        yield return null;

        float until = Time.unscaledTime + 10f;
        while (true)
        {
            var current = Object.FindAnyObjectByType<ArenaBootstrap>();
            if (current && current != previous && current.InForestOuting && current.Player && current.ForestRootForTest)
            {
                Arena = current;
                break;
            }
            if (Time.unscaledTime > until) Assert.Fail($"timed out waiting for outing {templateId} (seed {seed}) to boot");
            yield return null;
        }
        yield return null;
        Player = Arena.Player;
        Player.GodMode = true;
        Player.Sheath.DrawNow();
        Arena.Fx.HitStopEnabled = false;
        Arena.StayInArenaOnReturnForTest = true;
    }

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    IEnumerator WaitGameSeconds(float seconds, float timeScale, System.Func<bool> until = null)
    {
        Time.timeScale = timeScale;
        float end = Time.time + seconds;
        while (Time.time < end && (until == null || !until())) yield return null;
        Time.timeScale = 1f;
    }

    Vector3 WalkableAround(Vector3 from, float minDist, float maxDist, Vector3? awayFrom)
    {
        var cave = Arena.Cave;
        Vector3? best = null;
        float bestScore = float.MinValue;
        for (int z = 0; z < cave.Height; z++)
            for (int x = 0; x < cave.Width; x++)
            {
                if (!cave.Walkable(x, z)) continue;
                var (wx, wz) = cave.CellToWorld(x, z);
                var p = new Vector3(wx, 0f, wz);
                float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(from.x, from.z));
                if (d < minDist || d > maxDist) continue;
                float score = awayFrom.HasValue ? Vector2.Distance(new Vector2(wx, wz), new Vector2(awayFrom.Value.x, awayFrom.Value.z)) : d;
                if (score > bestScore) { bestScore = score; best = p; }
            }
        Assert.IsTrue(best.HasValue, $"no walkable cell {minDist}-{maxDist} m away");
        return Arena.OnGround(best.Value);
    }

    bool OpenGround(Vector3 at, float clearance)
    {
        for (int i = 0; i <= 8; i++)
        {
            float a = i * Mathf.PI / 4f, r = i == 8 ? 0f : clearance;
            var cell = Arena.Cave.WorldToCell(at.x + Mathf.Cos(a) * r, at.z + Mathf.Sin(a) * r);
            if (!Arena.Cave.Walkable(cell.X, cell.Z)) return false;
        }
        return true;
    }

    Vector3 FindOpenSpot(float clearance)
    {
        var cave = Arena.Cave;
        for (int z = 4; z < cave.Height - 4; z++)
            for (int x = 4; x < cave.Width - 4; x++)
            {
                if (!cave.Walkable(x, z)) continue;
                var (wx, wz) = cave.CellToWorld(x, z);
                var at = Arena.OnGround(new Vector3(wx, 0f, wz));
                if (OpenGround(at, clearance)) return at;
            }
        Assert.Fail($"no open spot with {clearance:0.0} m clearance found");
        return Vector3.zero;
    }

    void Shoot(string name, GameObject target, float distance = 4f, bool top = false, Vector3? viewFrom = null)
    {
        var bounds = new Bounds(target.transform.position, Vector3.zero);
        foreach (var r in target.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
        var look = bounds.center;
        var dir = top ? new Vector3(0.2f, 1.6f, -0.6f) : new Vector3(0.6f, 0.45f, -1f);
        if (viewFrom.HasValue) dir = new Vector3(viewFrom.Value.x - look.x, 0f, viewFrom.Value.z - look.z).normalized * 2.2f + Vector3.up * 0.9f;
        var from = look + dir.normalized * distance;
        CaptureCameraToLog(name, from, look, 50f);
    }

    static void CaptureCameraToLog(string name, Vector3 from, Vector3 look, float fov)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = 600f;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(look - from));
        foreach (var field in Object.FindObjectsByType<GreeneryField>(FindObjectsSortMode.None)) field.Draw(cam);
        const int w = 1280, h = 800;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }
        var image = new Texture2D(w, h, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        string dirPath = Path.Combine(Application.dataPath, "..", "Logs");
        Directory.CreateDirectory(dirPath);
        File.WriteAllBytes(Path.Combine(dirPath, name + ".png"), image.EncodeToPNG());
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(image);
        Object.Destroy(cam.gameObject);
    }

    [UnityTest]
    public IEnumerator MeadowOuting_PreyAnimalsAliveDormantAndExcludedFromErrandCount()
    {
        yield return BootTemplateOuting("rebano_acosado", 818, withCompanion: false);
        Assert.IsTrue(Arena.InMeadowOuting);

        var wildlife = Arena.ForestWildlifeForTest;
        Assert.Greater(wildlife.Count, 0, "meadow outing must spawn wild animals");
        int errandEnemiesInList = 0;
        foreach (var e in Arena.Enemies)
        {
            if (e && !e.Ally && !e.Spec.IsPrey && !e.Hunter)
                errandEnemiesInList++;
        }
        Assert.AreEqual(Arena.ForestSpawnedEnemyCount, errandEnemiesInList, "wildlife and hunter wolves must not inflate the errand enemy count");
        Assert.IsTrue(Arena.AllHostilesDormantForTest, "dormant hostiles, hunter wolves and wildlife keep AllHostilesDormantForTest true");
        Assert.AreEqual(WildlifeGameTuning.HunterWolvesPerMap, Arena.ForestHuntersForTest.Count, "meadow outing with wolves and prey must spawn hunter wolves");
        foreach (var hunter in Arena.ForestHuntersForTest)
        {
            Assert.IsNotNull(hunter);
            Assert.IsTrue(hunter.Hunter);
            Assert.AreEqual(Species.Wolf, hunter.Spec.Species);
            Assert.AreEqual(EliteKind.None, hunter.Spec.Elite);
            Assert.AreEqual(EnemyTrait.None, hunter.Spec.Trait);
            Assert.IsTrue(hunter.Alive);
            Assert.IsTrue(hunter.Dormant);
            Assert.AreEqual(Awareness.Calm, hunter.PerceptionOfPlayer);
        }

        foreach (var animal in wildlife)
        {
            Assert.IsNotNull(animal);
            Assert.IsTrue(animal.Spec.IsPrey);
            Assert.IsTrue(animal.Alive);
            Assert.IsTrue(animal.Dormant);
            Assert.IsFalse(animal.IsHostilePrey);
            Assert.AreEqual(Awareness.Calm, animal.PerceptionOfPlayer);
        }
    }

    [UnityTest]
    public IEnumerator PreyFlees_PlayerAtEightMetresDrivesAnimalBeyondTwelveMetres()
    {
        ArenaEnemy target = null;
        for (int offset = 0; offset < 6 && target == null; offset++)
        {
            yield return BootTemplateOuting("rebano_acosado", 818 + offset, withCompanion: false);
            target = Arena.ForestWildlifeForTest.FirstOrDefault(a =>
                a && a.Alive && a.Spec.Species is Species.Deer or Species.WildSheep);
        }
        Assert.IsNotNull(target, "a meadow outing must spawn a deer or wild sheep");

        // Keep player away until the spawn shrink finishes, then stand 8 m in front of the animal with clear run room behind it.
        Player.transform.position += Vector3.right * 40f;
        yield return WaitGameSeconds(0.6f, 1f);

        Vector3? playerSpot = null;
        for (int i = 0; i < 9 && !playerSpot.HasValue; i++)
        {
            float deg = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 12f;
            var dir = Quaternion.Euler(0f, deg, 0f) * target.Facing;
            var cand = target.transform.position + dir * 8f;
            var awayDir = -dir;
            var escapeMid = target.transform.position + awayDir * 8f;
            var escapeFar = target.transform.position + awayDir * 14f;
            if (OpenGround(cand, 0.8f) && Arena.HasClearSight(target.transform.position, cand)
                && OpenGround(escapeMid, 1.0f) && OpenGround(escapeFar, 1.0f))
            {
                playerSpot = Arena.OnGround(cand);
            }
        }
        if (!playerSpot.HasValue)
        {
            var openCenter = FindOpenSpot(10f);
            target.transform.position = openCenter;
            playerSpot = Arena.OnGround(openCenter + target.Facing * 8f);
        }

        Player.PlaceAt(playerSpot.Value, 0f);
        Assert.AreEqual(8f, Flat(target.transform.position, Player.transform.position), 0.75f);

        yield return WaitGameSeconds(3f, 1f);

        float afterDist = Flat(target.transform.position, Player.transform.position);
        Assert.Greater(afterDist, 12f, $"spotted prey must flee farther than 12 m within 3 s (was {afterDist:0.0} m)");
        Assert.IsFalse(target.IsHostilePrey);
        Assert.AreEqual(Awareness.Calm, target.PerceptionOfPlayer, "fleeing prey must not trigger combat music or alert");
        Assert.IsTrue(Arena.AllHostilesDormantForTest, "fleeing prey must leave AllHostilesDormantForTest calm");
    }

    [UnityTest]
    public IEnumerator KillingPrey_CreatesCarcassPickupAndTakingRecordsYield()
    {
        yield return BootTemplateOuting("rebano_acosado", 818, withCompanion: false);
        var prey = Arena.ForestWildlifeForTest.FirstOrDefault(a => a && a.Alive);
        Assert.IsNotNull(prey, "meadow outing must have an animal to hunt");

        var (expectedItem, expectedUnits) = Wildlife.Yield(prey.Spec.Species);
        int pickupsBefore = Arena.ForestRun.Pickups.Count;

        prey.KillForTest();
        yield return null;

        Assert.IsFalse(prey.Alive);
        Assert.AreEqual(pickupsBefore + 1, Arena.ForestRun.Pickups.Count, "killing prey must add one carcass pickup");
        var pickup = Arena.ForestRun.Pickups[pickupsBefore];
        Assert.IsTrue(pickup.Carcass);
        Assert.AreEqual(expectedItem, pickup.ItemId);
        Assert.AreEqual(expectedUnits, pickup.Units);
        Assert.IsFalse(pickup.Taken);

        Assert.IsTrue(Arena.TakeForestPickupForTest(pickupsBefore), "skinning pickup must succeed");
        Assert.IsTrue(pickup.Taken);
        var gathered = Arena.ForestRun.GatheredUnits();
        Assert.IsTrue(gathered.TryGetValue(expectedItem, out int unitsGot) && unitsGot >= expectedUnits,
            "skinning must record the animal's yield in GatheredUnits");
        var deliverable = Arena.DeliverableGatheredForReturnForTest();
        Assert.IsTrue(deliverable.TryGetValue(expectedItem, out int keptUnits) && keptUnits >= expectedUnits,
            "carcass hide or wool must remain in DeliverableGatheredForReturn");
    }

    [UnityTest]
    public IEnumerator LanaParaSastra_SpawnsEnoughSheepSkinsProgressAndShowsHud()
    {
        yield return BootTemplateOuting("lana_para_sastra", 818, withCompanion: false);
        Assert.IsTrue(Arena.InMeadowOuting);

        var goal = Arena.ForestRun.Errand.Goals.Single(g => g.Kind == ErrandGoalKind.Game && g.ItemId == WildlifeTuning.WoolId);
        int minRequiredYield = Mathf.CeilToInt(goal.Count * WildlifeGameTuning.GameGoalSlack);
        int liveWoolYield = Arena.ForestWildlifeForTest
            .Where(a => a && a.Alive && a.Spec.Species == Species.WildSheep)
            .Sum(_ => Wildlife.Yield(Species.WildSheep).units);
        Assert.GreaterOrEqual(liveWoolYield, minRequiredYield,
            $"live WildSheep yield {liveWoolYield} must be >= ceil({goal.Count} * {WildlifeGameTuning.GameGoalSlack}) = {minRequiredYield}");

        var sheep = Arena.ForestWildlifeForTest.FirstOrDefault(a => a && a.Alive && a.Spec.Species == Species.WildSheep);
        Assert.IsNotNull(sheep, "lana_para_sastra outing must spawn live wild sheep");

        int pickupsBefore = Arena.ForestRun.Pickups.Count;
        int doneBefore = Arena.ForestRun.Done[0];

        sheep.KillForTest();
        yield return null;

        Assert.AreEqual(pickupsBefore + 1, Arena.ForestRun.Pickups.Count, "killing wild sheep must add one carcass pickup");
        Assert.IsTrue(Arena.TakeForestPickupForTest(pickupsBefore), "skinning sheep carcass pickup must succeed");

        int doneAfter = Arena.ForestRun.Done[0];
        Assert.Greater(doneAfter, doneBefore, "skinning sheep carcass must advance lana Game goal progress");
        StringAssert.Contains("Cazar", Arena.ForestGoalsHudForTest);
    }

    [UnityTest]
    public IEnumerator HurtBoar_EngagesPlayerInsteadOfFleeing()
    {
        // Which outing maps roll a boar is down to the seed (Wildlife.Place, EditMode-tested): spawn one to test the fight.
        yield return BootTemplateOuting("rebano_acosado", 818, withCompanion: false);
        var boarAt = FindOpenSpot(4f);
        var boar = Arena.Spawn(new EnemySpec { Species = Species.Boar, Seed = 4242 }, boarAt, yaw: 0f);
        boar.SetDormant(-1);
        yield return WaitGameSeconds(1.6f, 1f);

        Player.PlaceAt(WalkableAround(boar.transform.position, 5.5f, 7.5f, null), 0f);
        yield return WaitGameSeconds(0.6f, 1f);

        float nonLethal = Mathf.Min(5f, boar.Health * 0.2f);
        var blow = new Blow(nonLethal, Player.Loadout.MainProfile.Kind, Element.None, 0f, 2f, heavy: false, hand: 0);
        Assert.IsTrue(boar.TakeBlow(blow, Player.transform.position, projectile: true));
        yield return null;

        Assert.IsTrue(boar.Alive);
        Assert.IsTrue(boar.IsHostilePrey, "a hurt boar becomes hostile");
        Assert.IsFalse(boar.Dormant);
        Assert.AreNotEqual(EnemyState.Flee, boar.State, "a hurt boar must fight rather than flee");
        Assert.IsFalse(Arena.AllHostilesDormantForTest, "an engaged boar wakes as an active hostile");

        yield return WaitGameSeconds(1.2f, 1f);
        Assert.IsTrue(boar.Alive);
        Assert.That(new[] { EnemyState.Engage, EnemyState.Windup, EnemyState.Strike, EnemyState.Recover }, Does.Contain(boar.State));
    }

    [UnityTest]
    public IEnumerator Gallery_Wildlife()
    {
        yield return BootTemplateOuting("rebano_acosado", 828, withCompanion: false);
        var spot = FindOpenSpot(6f);

        // Move player and any nearby wolves/wildlife away so only the four posed animals occupy the clearing.
        Player.transform.position = spot + Vector3.right * 60f;
        foreach (var e in Arena.Enemies)
            if (e && Flat(e.transform.position, spot) < 15f)
                e.transform.position = spot + Vector3.forward * 40f;

        foreach (var field in Object.FindObjectsByType<GreeneryField>(FindObjectsSortMode.None))
            field.ClearGroundAround(spot, 7f);

        var speciesOrder = new[] { Species.Deer, Species.Boar, Species.Rabbit, Species.WildSheep };
        var seeds = new[] { 5106, 5102, 5103, 5104 }; // a stag and a horned ram
        var animals = new List<ArenaEnemy>(speciesOrder.Length);
        for (int i = 0; i < speciesOrder.Length; i++)
        {
            var spec = new EnemySpec { Species = speciesOrder[i], Seed = seeds[i] };
            var a = Arena.Spawn(spec, spot + Vector3.right * (i - 1.5f) * 1.4f, yaw: 90f); // side on to the camera
            a.SetDormant(-1);
            animals.Add(a);
        }

        yield return WaitGameSeconds(1.5f, 1f);
        foreach (var a in animals) a.enabled = false; // hold the pose for the shots

        float[] offsets = { -2.3f, -0.9f, 0.15f, 1.3f };
        for (int i = 0; i < animals.Count; i++)
        {
            var pos = Arena.OnGround(spot + Vector3.right * offsets[i]);
            animals[i].transform.position = pos;
            animals[i].Body.Pose(null, EnemyState.Engage, 0f, 0f, pos + Vector3.right);
        }

        var lineup = new GameObject("QA fauna");
        lineup.transform.position = Arena.OnGround(spot) + Vector3.up * 0.45f;
        Shoot("caza_animales", lineup, 5.5f, viewFrom: spot + new Vector3(-0.4f, 0f, -5f));
        Shoot("caza_animales_cerca", lineup, 3.8f, viewFrom: spot + new Vector3(0.9f, 0f, -3.4f));
        Object.Destroy(lineup);
    }

    void ClearAllEnemiesAndWildlife(Vector3 awayFrom)
    {
        foreach (var e in Arena.Enemies)
        {
            if (!e) continue;
            e.transform.position = awayFrom + Vector3.forward * 80f;
            e.gameObject.SetActive(false);
        }
    }

    Vector3 FarthestWalkableFrom(Vector3 from)
    {
        var cave = Arena.Cave;
        Vector3 best = from;
        float bestDist = -1f;
        for (int z = 0; z < cave.Height; z++)
            for (int x = 0; x < cave.Width; x++)
            {
                if (!cave.Walkable(x, z)) continue;
                var (wx, wz) = cave.CellToWorld(x, z);
                float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(from.x, from.z));
                if (d > bestDist) { bestDist = d; best = new Vector3(wx, 0f, wz); }
            }
        return Arena.OnGround(best);
    }

    void FindOpenPair(float distance, out Vector3 first, out Vector3 second)
    {
        var cave = Arena.Cave;
        for (int z = 4; z < cave.Height - 4; z += 2)
            for (int x = 4; x < cave.Width - 4; x += 2)
            {
                if (!cave.Walkable(x, z)) continue;
                var (wx, wz) = cave.CellToWorld(x, z);
                var a = Arena.OnGround(new Vector3(wx, 0f, wz));
                if (!OpenGround(a, 1.5f)) continue;
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * Mathf.PI / 4f;
                    var b = Arena.OnGround(a + new Vector3(Mathf.Cos(ang) * distance, 0f, Mathf.Sin(ang) * distance));
                    if (OpenGround(b, 1.5f) && Arena.HasClearLine(a, b) && Arena.HasClearSight(a, b))
                    {
                        first = a;
                        second = b;
                        return;
                    }
                }
            }
        Assert.Fail($"no open pair {distance:0.0} m apart found");
        first = Vector3.zero;
        second = Vector3.zero;
    }

    [UnityTest]
    public IEnumerator HunterWolf_KillsPreyAndLeavesCarcass()
    {
        yield return BootTemplateOuting("rebano_acosado", 818, withCompanion: false);
        FindOpenPair(10f, out var wolfPos, out var sheepPos);
        ClearAllEnemiesAndWildlife(wolfPos);
        Player.PlaceAt(FarthestWalkableFrom(wolfPos), 0f);

        int pickupsBefore = Arena.ForestRun.Pickups.Count;
        int xpBefore = Arena.TotalXp;
        int killsBefore = Arena.Kills;
        int pendingXpBefore = ArenaBootstrap.PendingBossExperience;

        var sheep = Arena.Spawn(new EnemySpec { Species = Species.WildSheep, Seed = 6101 }, sheepPos, yaw: 0f);
        sheep.SetDormant(-1);
        var wolf = Arena.Spawn(new EnemySpec { Species = Species.Wolf, Seed = 6102 }, wolfPos, yaw: 0f);
        wolf.SetDormant(-1);
        wolf.Hunter = true;

        for (int i = 0; i < 30 && sheep.Alive; i++)
            yield return WaitGameSeconds(0.5f, 2f, () => !sheep.Alive);

        Assert.IsFalse(sheep.Alive, "hunter wolf must kill the wild sheep within 15 game seconds");
        Assert.AreEqual(EnemyState.Dead, sheep.State);
        Assert.AreEqual(pickupsBefore + 1, Arena.ForestRun.Pickups.Count, "wolf kill must leave one carcass pickup");
        var pickup = Arena.ForestRun.Pickups[pickupsBefore];
        Assert.IsTrue(pickup.Carcass);
        Assert.AreEqual(WildlifeTuning.WoolId, pickup.ItemId);
        Assert.IsTrue(wolf.Alive, "hunter wolf must stay alive");
        Assert.IsTrue(wolf.Dormant, "hunter wolf must remain dormant and not go for the player");
        Assert.AreEqual(Awareness.Calm, wolf.PerceptionOfPlayer, "hunter wolf must stay calm toward the player");
        Assert.AreEqual(xpBefore, Arena.TotalXp, "wolf kill must give the player no experience");
        Assert.AreEqual(killsBefore, Arena.Kills, "wolf kill must not increment player kills");
        Assert.AreEqual(pendingXpBefore, ArenaBootstrap.PendingBossExperience, "wolf kill must not add pending boss experience");
    }

    [UnityTest]
    public IEnumerator HunterWolf_PatrolsWhenNoPrey()
    {
        yield return BootTemplateOuting("rebano_acosado", 818, withCompanion: false);
        var spot = FindOpenSpot(10f);
        ClearAllEnemiesAndWildlife(spot);
        Player.PlaceAt(FarthestWalkableFrom(spot), 0f);

        var wolf = Arena.Spawn(new EnemySpec { Species = Species.Wolf, Seed = 6201 }, spot, yaw: 0f);
        wolf.SetDormant(-1);
        wolf.Hunter = true;
        Vector3 startPos = wolf.transform.position;

        yield return WaitGameSeconds(12f, 2f);

        Assert.IsTrue(wolf.Alive);
        Assert.IsTrue(wolf.Dormant, "patrolling hunter wolf must stay dormant");
        Assert.GreaterOrEqual(Flat(wolf.transform.position, startPos), 4f, "hunter wolf must patrol at least 4 m in 12 s");
    }

    [UnityTest]
    public IEnumerator PreyFleesFromHunterWolf()
    {
        yield return BootTemplateOuting("rebano_acosado", 818, withCompanion: false);
        FindOpenPair(12f, out var deerPos, out var wolfPos);
        ClearAllEnemiesAndWildlife(deerPos);
        Player.PlaceAt(FarthestWalkableFrom(deerPos), 0f);

        var deer = Arena.Spawn(new EnemySpec { Species = Species.Deer, Seed = 6301 }, deerPos, yaw: 0f);
        deer.SetDormant(-1);
        var wolf = Arena.Spawn(new EnemySpec { Species = Species.Wolf, Seed = 6302 }, wolfPos, yaw: 0f);
        wolf.SetDormant(-1);
        wolf.Hunter = true;

        yield return WaitGameSeconds(1.5f, 1f);

        Assert.AreEqual(EnemyState.Flee, deer.State, "deer 12 m from a hunter wolf must flee within 1.5 s");
    }

    [UnityTest]
    public IEnumerator Gallery_WolfHunt()
    {
        yield return BootTemplateOuting("rebano_acosado", 828, withCompanion: false);
        var spot = FindOpenSpot(6f);

        // Move player and any nearby wolves/wildlife away so only the hunter wolf and deer occupy the clearing.
        Player.transform.position = spot + Vector3.right * 60f;
        foreach (var e in Arena.Enemies)
            if (e && Flat(e.transform.position, spot) < 15f)
                e.transform.position = spot + Vector3.forward * 40f;

        foreach (var field in Object.FindObjectsByType<GreeneryField>(FindObjectsSortMode.None))
            field.ClearGroundAround(spot, 9f);

        var deerPos = Arena.OnGround(spot + Vector3.right * 1.5f);
        var wolfPos = Arena.OnGround(spot - Vector3.right * 1.5f);
        var deer = Arena.Spawn(new EnemySpec { Species = Species.Deer, Seed = 5106 }, deerPos, yaw: 90f);
        deer.SetDormant(-1);
        var wolf = Arena.Spawn(new EnemySpec { Species = Species.Wolf, Seed = 5108 }, wolfPos, yaw: 90f);
        wolf.SetDormant(-1);
        wolf.ForceHunterChaseForTest(deer);

        yield return WaitGameSeconds(1.0f, 1f);
        deer.enabled = false;
        wolf.enabled = false;

        var focus = new GameObject("QA caza_lobo");
        focus.transform.position = (wolf.transform.position + deer.transform.position) * 0.5f + Vector3.up * 0.55f;
        Shoot("caza_lobo", focus, 5.2f, viewFrom: focus.transform.position + new Vector3(0f, 0f, -5f));
        Object.Destroy(focus);

        string shotPath = Path.Combine(Application.dataPath, "..", "Logs", "caza_lobo.png");
        Assert.IsTrue(File.Exists(shotPath) && new FileInfo(shotPath).Length > 0, "caza_lobo.png must be saved to Juego/Logs");
    }

    static int FindDenSeed(string templateId, int startSeed, bool requireCampNearDen)
    {
        var lib = ArenaBootstrap.GetErrandLibrary();
        var tpl = lib.FindTemplate(templateId);
        Assert.IsNotNull(tpl, $"Template {templateId} not found");
        var rank = tpl.Ranks[0];

        for (int seed = startSeed; seed < startSeed + 120; seed++)
        {
            var errand = lib.Generate(templateId, rank, seed, new List<ErrandZone>());
            if (errand == null) continue;
            var errandMap = lib.FindMap(errand.Zone?.MapId ?? errand.MapId);
            int terrainSeed = errand.Zone != null ? errand.Zone.Seed : errand.Seed;
            bool meadow = string.Equals(errand.Biome, "meadow", System.StringComparison.OrdinalIgnoreCase);
            var map = meadow
                ? MeadowGenerator.Generate(errandMap?.Provides, terrainSeed)
                : ForestGenerator.Generate(errandMap?.Provides, terrainSeed);
            var dens = map.SpotsOf(ForestSpotKind.Den);
            if (dens.Count == 0) continue;

            if (requireCampNearDen)
            {
                var camps = map.SpotsOf(ForestSpotKind.Camp);
                if (camps.Count == 0) continue;
                var (dx, dz) = map.Nav.CellToWorld(dens[0].X, dens[0].Z);
                var (cx, cz) = map.Nav.CellToWorld(camps[0].X, camps[0].Z);
                float maxSq = ForestGameTuning.WolfDenMaxCampDistance * ForestGameTuning.WolfDenMaxCampDistance;
                if ((cx - dx) * (cx - dx) + (cz - dz) * (cz - dz) > maxSq) continue;
            }
            return seed;
        }
        Assert.Fail($"No seed with a suitable wolf den found for {templateId} from {startSeed}");
        return -1;
    }

    bool TryFindOpenPairNear(Vector3 anchor, float minDist, float maxDist, float pairGap, out Vector3 first, out Vector3 second)
    {
        var cave = Arena.Cave;
        for (int z = 4; z < cave.Height - 4; z += 2)
            for (int x = 4; x < cave.Width - 4; x += 2)
            {
                if (!cave.Walkable(x, z)) continue;
                var (wx, wz) = cave.CellToWorld(x, z);
                var a = Arena.OnGround(new Vector3(wx, 0f, wz));
                float dAnchor = Flat(a, anchor);
                if (dAnchor < minDist || dAnchor > maxDist || !OpenGround(a, 1.5f)) continue;
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * Mathf.PI / 4f;
                    var b = Arena.OnGround(a + new Vector3(Mathf.Cos(ang) * pairGap, 0f, Mathf.Sin(ang) * pairGap));
                    if (OpenGround(b, 1.5f) && Arena.HasClearLine(a, b) && Arena.HasClearSight(a, b))
                    {
                        first = a;
                        second = b;
                        return true;
                    }
                }
            }
        first = Vector3.zero;
        second = Vector3.zero;
        return false;
    }

    [UnityTest]
    public IEnumerator WolfDen_WolvesRestAtDen()
    {
        int seed = FindDenSeed("huellas_bestia", 818, requireCampNearDen: true);
        yield return BootTemplateOuting("huellas_bestia", seed, withCompanion: false);
        Assert.IsTrue(Arena.DenWorldPos.HasValue, "forest outing must report DenWorldPos when map has a Den spot");
        Vector3 denPos = Arena.DenWorldPos.Value;

        var nearDenCampWolves = new List<ArenaEnemy>();
        foreach (var e in Arena.Enemies)
        {
            if (!e || !e.Alive || e.Ally || e.Hunter || e.Spec == null || e.Spec.Species != Species.Wolf) continue;
            if (!Arena.TryGetEnemySpotWorldForTest(e, out var spotWorld)) continue;
            if (Flat(spotWorld, denPos) <= ForestGameTuning.WolfDenMaxCampDistance)
                nearDenCampWolves.Add(e);
        }

        Assert.Greater(nearDenCampWolves.Count, 0, "expected at least one wolf spawned for a spot within 45 m of the den");
        foreach (var wolf in nearDenCampWolves)
        {
            float dist = Flat(wolf.transform.position, denPos);
            Assert.LessOrEqual(dist, 12f, $"wolf belonging to near-den spot must spawn within 12 m of den apron (was {dist:0.1} m)");
        }
    }

    [UnityTest]
    public IEnumerator HunterWolf_ReturnsToDenAfterEating()
    {
        int seed = FindDenSeed("rebano_acosado", 818, requireCampNearDen: false);
        yield return BootTemplateOuting("rebano_acosado", seed, withCompanion: false);
        Assert.IsTrue(Arena.DenWorldPos.HasValue, "meadow outing must report DenWorldPos");
        Vector3 denPos = Arena.DenWorldPos.Value;

        if (!TryFindOpenPairNear(denPos, 15f, 35f, 10f, out var wolfPos, out var sheepPos))
            FindOpenPair(10f, out wolfPos, out sheepPos);
        ClearAllEnemiesAndWildlife(wolfPos);
        Player.PlaceAt(FarthestWalkableFrom(denPos), 0f);

        var sheep = Arena.Spawn(new EnemySpec { Species = Species.WildSheep, Seed = 6401 }, sheepPos, yaw: 0f);
        sheep.SetDormant(-1);
        var wolf = Arena.Spawn(new EnemySpec { Species = Species.Wolf, Seed = 6402 }, wolfPos, yaw: 0f);
        wolf.SetDormant(-1);
        wolf.Hunter = true;

        for (int i = 0; i < 30 && sheep.Alive; i++)
            yield return WaitGameSeconds(0.5f, 2f, () => !sheep.Alive);
        Assert.IsFalse(sheep.Alive, "hunter wolf must kill the wild sheep");

        for (int i = 0; i < 20 && !wolf.IsHunterEatingForTest; i++)
            yield return WaitGameSeconds(0.25f, 2f, () => wolf.IsHunterEatingForTest);
        wolf.ForceHunterEatDoneForTest();

        for (int i = 0; i < 40 && !(wolf.Dormant && Flat(wolf.transform.position, denPos) <= 4f); i++)
            yield return WaitGameSeconds(1f, 4f, () => wolf.Dormant && Flat(wolf.transform.position, denPos) <= 4f);

        Assert.IsTrue(wolf.Alive, "hunter wolf must stay alive");
        Assert.IsTrue(wolf.Dormant, "hunter wolf must remain dormant after returning home");
        Assert.LessOrEqual(Flat(wolf.transform.position, denPos), 4f,
            "hunter wolf must reach within 4 m of den apron within 40 game seconds");
    }

    [UnityTest]
    public IEnumerator Gallery_WolfDen()
    {
        int seed = FindDenSeed("huellas_bestia", 818, requireCampNearDen: true);
        yield return BootTemplateOuting("huellas_bestia", seed, withCompanion: false);
        Assert.IsTrue(Arena.DenWorldPos.HasValue);
        Vector3 denPos = Arena.DenWorldPos.Value;

        var denSpot = Arena.ForestMap.SpotsOf(ForestSpotKind.Den)[0];
        ForestProp outcrop = default;
        bool foundOutcrop = false;
        for (int i = 0; i < Arena.ForestMap.Props.Count; i++)
        {
            var p = Arena.ForestMap.Props[i];
            if (p.Kind != ForestPropKind.CaveOutcrop) continue;
            var door = SiteCatalog.DoorCell(p);
            if (Mathf.Abs(door.X - denSpot.X) + Mathf.Abs(door.Z - denSpot.Z) <= 2)
            {
                outcrop = p;
                foundOutcrop = true;
                break;
            }
        }
        Assert.IsTrue(foundOutcrop, "den map must include CaveOutcrop prop");

        var forward = Quaternion.Euler(0f, outcrop.Turn, 0f) * Vector3.forward;
        var right = Quaternion.Euler(0f, outcrop.Turn, 0f) * Vector3.right;
        var (ocx, ocz) = Arena.Cave.CellToWorld(outcrop.X, outcrop.Z);
        Vector3 outcropWorld = Arena.OnGround(new Vector3(ocx, 0f, ocz));

        Player.transform.position = FarthestWalkableFrom(denPos);

        // Reuse two wolves near the apron if spawned there, or place two by hand if fewer than two are nearby.
        var denWolves = new List<ArenaEnemy>();
        foreach (var e in Arena.Enemies)
        {
            if (e && e.Alive && !e.Ally && e.Spec != null && e.Spec.Species == Species.Wolf && Flat(e.transform.position, denPos) <= 12f)
                denWolves.Add(e);
        }
        while (denWolves.Count < 2)
        {
            float sign = denWolves.Count == 0 ? -1f : 1f;
            var spawnAt = Arena.Clamp(Arena.OnGround(denPos + right * (sign * 1.4f) + forward * 0.9f), 0.6f);
            var w = Arena.Spawn(new EnemySpec { Species = Species.Wolf, Seed = 7101 + denWolves.Count }, spawnAt, yaw: 0f);
            w.SetDormant(-1);
            denWolves.Add(w);
        }

        Vector3[] restOffsets = { right * -1.45f + forward * 0.65f, right * 1.45f + forward * 1.05f };
        for (int i = 0; i < 2; i++)
        {
            var pos = Arena.Clamp(Arena.OnGround(denPos + restOffsets[i]), 0.6f);
            denWolves[i].transform.position = pos;
        }

        yield return WaitGameSeconds(1.2f, 1f);
        for (int i = 0; i < 2; i++)
        {
            denWolves[i].enabled = false;
            var faceTo = denWolves[i].transform.position + forward + (i == 0 ? right : -right) * 0.5f;
            denWolves[i].Body.Pose(null, EnemyState.Engage, 0f, 0f, faceTo);
        }

        Vector3 camXZ = Arena.OnGround(denPos + forward * 6.8f + right * 1.8f);
        Vector3 from = camXZ + Vector3.up * 1.65f;
        Vector3 lookAt = Vector3.Lerp(denPos, outcropWorld, 0.45f) + Vector3.up * 0.85f;
        CaptureCameraToLog("caza_cueva", from, lookAt, 55f);

        string shotPath = Path.Combine(Application.dataPath, "..", "Logs", "caza_cueva.png");
        Assert.IsTrue(File.Exists(shotPath) && new FileInfo(shotPath).Length > 0, "caza_cueva.png must be saved to Juego/Logs");
    }

    [UnityTest]
    public IEnumerator WolfDen_PlayerWalksIntoTheHollowWherePackSleepsAndFindsLeftovers()
    {
        int seed = 818;
        for (int tries = 0; ; tries++, seed += 7)
        {
            yield return BootTemplateOuting("rebano_acosado", seed, withCompanion: false);
            if (WolfDens.TryGetDen(Arena.ForestMap, out _, out _, out _)) break;
            Assert.Less(tries, 8, "no wolf den in eight meadow seeds");
        }
        Assert.IsTrue(WolfDens.TryGetDen(Arena.ForestMap, out var outcrop, out _, out var hollow));
        var cave = Arena.Cave;
        foreach (var e in Arena.Enemies) if (e) e.Passive = true;

        var den = Arena.ForestMap.SpotsOf(ForestSpotKind.Den)[0];
        int sleepers = Arena.Enemies.Count(e => e && e.Spec.Species == Species.Wolf
            && cave.WorldToCell(e.transform.position.x, e.transform.position.z) is var c
            && c.X >= hollow.X0 - 1 && c.X <= hollow.X1 + 1 && c.Z >= hollow.Z0 - 1 && c.Z <= hollow.Z1 + 1);
        TestContext.WriteLine($"seed {seed}: den at {den.X},{den.Z}, wolves in or at the hollow: {sleepers}");

        var placed = Arena.ForestRun.Loot;
        var stash = WolfDens.StashLoot(Arena.ForestMap);
        foreach (var n in stash)
            Assert.IsTrue(placed.Any(p => p.X == n.X && p.Z == n.Z && p.Copper == n.Copper), $"den leftover at {n.X},{n.Z} is on the map");

        // Gallery shots: from outside, then walk in through the mouth.
        var outward = Quaternion.Euler(0f, outcrop.Turn, 0f) * Vector3.forward;
        var (mx, mz) = cave.CellToWorld((hollow.X0 + hollow.X1) / 2, (hollow.Z0 + hollow.Z1) / 2);
        var mid = Arena.OnGround(new Vector3(mx, 0f, mz));
        var right = Vector3.Cross(Vector3.up, outward);
        CaptureCameraToLog("guarida_lobos_fuera", mid + outward * 18f + right * 7f + Vector3.up * 15f, mid + Vector3.up * 1f, 60f);
        CaptureCameraToLog("guarida_lobos_cerro", mid - outward * 14f + right * 16f + Vector3.up * 17f, mid + Vector3.up * 1f, 60f);
        foreach (var e in Arena.Enemies) if (e && e.Spec.Species == Species.Wolf) e.gameObject.SetActive(false); // an empty hollow to walk into

        Player.PlaceAt(mid + outward * 4.5f, outcrop.Turn + 180f);
        yield return null;
        InputSystem.QueueStateEvent(Keys, new KeyboardState(Key.W));
        yield return WaitGameSeconds(2.2f, 1f);
        InputSystem.QueueStateEvent(Keys, new KeyboardState());
        yield return null;
        var at = cave.WorldToCell(Player.transform.position.x, Player.transform.position.z);
        Assert.That(at.X, Is.InRange(hollow.X0, hollow.X1), "the player walks into the hollow");
        Assert.That(at.Z, Is.InRange(hollow.Z0, hollow.Z1), "the player walks into the hollow");
        var eye = Arena.OnGround(Player.transform.position, ArenaPlayer.EyeHeight); // the test camera rides over the shoulder
        CaptureCameraToLog("guarida_lobos_dentro", mid + outward * 2.6f + Vector3.up * 1.5f, mid - outward * 1.5f + Vector3.up * 0.3f, 70f); // from the mouth, looking in
        CaptureCameraToLog("guarida_lobos_salida", eye, eye + outward * 3f - Vector3.up * 0.3f, 70f);
    }

    // The bear errand on a forest with a den: the bear sleeps in the hollow (no wolf pack beds down there), rears up for
    // its heavy slam, and once felled leaves its carcass to skin for hide, claws and meat.
    [UnityTest]
    public IEnumerator BearDen_BearSleepsInTheDenRearsUpAndLeavesItsCarcass()
    {
        int seed = 901;
        for (int tries = 0; ; tries++, seed += 7)
        {
            yield return BootTemplateOuting("oso_de_la_cueva", seed, withCompanion: false);
            if (Arena.ForestRun.BeastInDen) break;
            Assert.Less(tries, 8, "no den in eight forest seeds");
        }
        Assert.IsTrue(WolfDens.TryGetDen(Arena.ForestMap, out var outcrop, out _, out var hollow));
        var cave = Arena.Cave;
        var bear = Arena.BeastForTest;
        Assert.IsNotNull(bear, "the bear spawns");
        Assert.AreEqual(Species.Bear, bear.Spec.Species);
        Assert.IsTrue(bear.Dormant, "it sleeps in its den");
        var cell = cave.WorldToCell(bear.transform.position.x, bear.transform.position.z);
        Assert.That(cell.X, Is.InRange(hollow.X0, hollow.X1), "asleep inside the hollow");
        Assert.That(cell.Z, Is.InRange(hollow.Z0, hollow.Z1), "asleep inside the hollow");
        Assert.IsNull(Arena.DenWorldPos, "no wolf pack beds down in the bear's den");
        foreach (var e in Arena.Enemies) if (e && e != bear) e.gameObject.SetActive(false); // the bear alone in the shots

        var outward = Quaternion.Euler(0f, outcrop.Turn, 0f) * Vector3.forward;
        var (mx, mz) = cave.CellToWorld((hollow.X0 + hollow.X1) / 2, (hollow.Z0 + hollow.Z1) / 2);
        var mid = Arena.OnGround(new Vector3(mx, 0f, mz));
        Player.PlaceAt(mid + outward * 14f, outcrop.Turn + 180f);
        yield return WaitGameSeconds(1.5f, 1f); // it settles down to lie
        CaptureCameraToLog("oso_cueva_dormido", mid + outward * 3.4f + Vector3.up * 1.7f, mid + Vector3.up * 0.4f, 65f);

        // Awake and fighting: catch it up on its hind legs, winding up the slam.
        Player.PlaceAt(mid + outward * 5f, outcrop.Turn + 180f);
        bear.Wake(propagate: false);
        bool reared = false;
        float until = Time.time + 45f;
        while (Time.time < until)
        {
            if (bear.State == EnemyState.Windup && bear.Attack != null && bear.Attack.Id == "rear_slam" && bear.StateTime > bear.Attack.Windup * 0.8f)
            {
                reared = true;
                break;
            }
            yield return null;
        }
        Assert.IsTrue(reared, "it rears up for its heavy slam");
        var fwd = bear.transform.forward;
        var side = Vector3.Cross(Vector3.up, fwd);
        CaptureCameraToLog("oso_de_pie", bear.transform.position + side * 4.5f + fwd * 1.5f + Vector3.up * 1.4f, bear.transform.position + Vector3.up * 1.1f, 60f);

        // Felled: the body stays and is skinned in one go.
        int lootBefore = Arena.ForestRun.Loot.Count;
        bear.KillForTest();
        yield return WaitGameSeconds(1.5f, 1f);
        Assert.IsTrue(bear, "the carcass stays where it fell");
        Assert.AreEqual(lootBefore + 1, Arena.ForestRun.Loot.Count, "the carcass is a loot node");
        var carcass = Arena.ForestRun.Loot[lootBefore];
        CollectionAssert.AreEquivalent(new[] { ErrandRunTuning.BearHideId, ErrandRunTuning.BearClawId, ErrandRunTuning.BearMeatId },
            carcass.Contents.Select(c => c.ItemId));
        Assert.IsTrue(Arena.ForestRun.BeastDown, "the beast goal is done");
        CaptureCameraToLog("oso_abatido", bear.transform.position + side * 3.5f + fwd * 2f + Vector3.up * 2f, bear.transform.position + Vector3.up * 0.3f, 60f);
    }
}
