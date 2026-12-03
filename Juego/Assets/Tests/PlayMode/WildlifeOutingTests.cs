using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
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
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 50f;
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
            if (e && !e.Ally && !e.Spec.IsPrey)
                errandEnemiesInList++;
        }
        Assert.AreEqual(Arena.ForestSpawnedEnemyCount, errandEnemiesInList, "wildlife must not inflate the errand enemy count");
        Assert.IsTrue(Arena.AllHostilesDormantForTest, "dormant hostiles and wildlife keep AllHostilesDormantForTest true");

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
}
