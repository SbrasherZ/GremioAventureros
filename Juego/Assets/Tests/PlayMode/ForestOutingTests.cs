using System;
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
using Random = UnityEngine.Random;

public class ForestOutingTests
{
    static readonly string ForestScreenshotFolder =
        Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "forest"));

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
        Random.InitState(20261126);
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

    IEnumerator BootForestTestOuting(int seed)
    {
        var previous = Arena;
        ArenaBootstrap.StartForestTestOuting(seed);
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
            if (Time.unscaledTime > until) Assert.Fail($"timed out waiting for forest outing (seed {seed}) to boot");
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
            var probe = ArenaBootstrap.BuildForestTestOuting(seed, new List<ErrandZone>());
            if (probe?.Errand != null && !probe.Errand.Night && match(probe.Errand))
                return seed;
        }
        Assert.Fail("no forest test seed matched predicate");
        return 1;
    }

    static bool IsWalkable(CaveMap nav, Vector3 pos)
    {
        var (cx, cz) = nav.WorldToCell(pos.x, pos.z);
        return nav.Walkable(cx, cz);
    }

    [UnityTest]
    public IEnumerator ForestTestOutingCompletesWhenClearedAndFailsOnImmediateReturn()
    {
        int seed = FindDaySeed(e =>
            e.Enemies != null && e.Enemies.Sum(g => g.Count) > 0
            && e.Goals != null && e.Goals.Any(g => g.Kind == ErrandGoalKind.Bring));

        // Expected scaled enemy count for the fixed seed and 3-member party (player + 2 companions).
        var probe = ArenaBootstrap.BuildForestTestOuting(seed, new List<ErrandZone>());
        ErrandRunRules.ScaleToParty(probe.Errand, 1 + (probe.Party?.Length ?? 0));
        int expectedEnemies = ErrandEncounters.Specs(probe.Errand, probe.Seed).Count;

        // First run: verify nav, entrance, scaled walkable enemies, complete all objectives and return -> Completed.
        ArenaBootstrap.ResetForestTestZonesForTest();
        yield return BootForestTestOuting(seed);

        Assert.IsNotNull(Arena.Cave, "Arena.Cave must not be null in a forest outing");
        Assert.AreSame(Arena.ForestMap.Nav, Arena.Cave, "Arena.Cave must equal ForestMap.Nav");
        Assert.IsNull(Arena.OutingPlan, "OutingPlan must be null in a forest outing");

        Assert.IsTrue(IsWalkable(Arena.Cave, Player.transform.position), "player starts on a walkable cell");
        Assert.LessOrEqual(
            Vector2.Distance(
                new Vector2(Player.transform.position.x, Player.transform.position.z),
                new Vector2(Arena.ForestEntranceWorld.x, Arena.ForestEntranceWorld.z)),
            2f, "player starts at the forest entrance");

        var hostiles = Arena.Enemies.Where(e => e && !e.Ally && !e.Spec.IsPrey && !e.Hunter && e.Alive).ToList();
        Assert.AreEqual(expectedEnemies, Arena.ForestSpawnedEnemyCount, "spawned forest enemies match scaled count");
        Assert.AreEqual(expectedEnemies, hostiles.Count, "live hostiles match scaled count");
        foreach (var enemy in hostiles)
            Assert.IsTrue(IsWalkable(Arena.Cave, enemy.transform.position), $"{enemy.Name} stands on a walkable cell");

        Arena.TakeAllForestPickupsForTest();
        Arena.KillAllForestEnemiesForTest();
        yield return null;

        var completed = Arena.ReturnFromForestForTest();
        Assert.IsNotNull(completed, "returning from forest yields an outcome");
        Assert.AreEqual(ErrandResult.Completed, completed.Result, "all pickups taken and enemies killed gives Completed");
        Assert.IsNull(Outing.PendingReturn, "test forest outing must not set Outing.PendingReturn");

        // Second run: returning immediately yields Failed.
        yield return BootForestTestOuting(seed);
        var failed = Arena.ReturnFromForestForTest();
        Assert.IsNotNull(failed, "immediate return yields an outcome");
        Assert.AreEqual(ErrandResult.Failed, failed.Result, "returning immediately gives Failed");
        Assert.IsNull(Outing.PendingReturn, "failed forest outing must not set Outing.PendingReturn");
    }

    static int TotalTrianglesIn(GameObject root)
    {
        if (!root) return 0;
        int total = 0;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            if (mf && mf.sharedMesh) total += mf.sharedMesh.triangles.Length / 3;
        return total;
    }

    [UnityTest]
    public IEnumerator FellingTreeLeavesStumpGathersWoodAndSpawnsNoiseWolvesUpToCap()
    {
        int seed = FindDaySeed(e => e.Enemies != null && e.Enemies.Sum(g => g.Count) > 0);
        ArenaBootstrap.ResetForestTestZonesForTest();
        yield return BootForestTestOuting(seed);
        Player.GodMode = true;

        Assert.IsTrue(Arena.ActiveOuting.HasAxe, "forest outing assumes the player carries an axe");

        var standingTrees = new List<int>();
        for (int i = 0; i < Arena.ForestMap.Props.Count; i++)
            if (FellingRules.IsFellable(Arena.ForestMap.Props[i]) && Arena.Cave.InBounds(Arena.ForestMap.Props[i].X, Arena.ForestMap.Props[i].Z))
                standingTrees.Add(i);
        Assert.GreaterOrEqual(standingTrees.Count, 8, "forest map must have plenty of standing trees");

        int firstTree = standingTrees[0];
        var firstChunkBefore = Arena.TreeChunkObjectForTest(firstTree);
        Assert.IsNotNull(firstChunkBefore, "standing tree must belong to a tree chunk mesh");
        // Scanned trees are instances of the greenery field, not meshes under the chunk object: count both.
        int firstChunkTrisBefore = Arena.TreeChunkTrianglesForTest(firstTree);

        int otherChunkTree = -1;
        for (int i = 1; i < standingTrees.Count; i++)
        {
            if (Arena.TreeChunkObjectForTest(standingTrees[i]) != firstChunkBefore)
            {
                otherChunkTree = standingTrees[i];
                break;
            }
        }
        Assert.GreaterOrEqual(otherChunkTree, 0, "expected a standing tree in another chunk");
        var otherChunkBefore = Arena.TreeChunkObjectForTest(otherChunkTree);

        Arena.ForceFellingWolfRollForTest = true;
        Assert.IsTrue(Arena.FellForestTreeForTest(firstTree), "felling a standing tree must succeed");

        // Stump replaced the tree in data and chunk mesh without rebuilding other chunks, and cannot be felled again.
        Assert.AreEqual(ForestPropKind.TreeStump, Arena.ForestMap.Props[firstTree].Kind, "felled tree prop becomes a stump");
        Assert.IsTrue(Arena.IsTreeFelledForTest(firstTree), "tree visuals must record tree as felled");
        Assert.IsFalse(Arena.FellForestTreeForTest(firstTree), "a felled tree cannot be felled again");
        var firstChunkAfter = Arena.TreeChunkObjectForTest(firstTree);
        Assert.IsNotNull(firstChunkAfter, "tree chunk still renders remaining trees and the new stump");
        Assert.Less(Arena.TreeChunkTrianglesForTest(firstTree), firstChunkTrisBefore, "replacing a tree with a stump reduces chunk triangle count");
        Assert.AreSame(otherChunkBefore, Arena.TreeChunkObjectForTest(otherChunkTree), "other tree chunks must not be rebuilt");

        // Gathered wood counted by ErrandRun; test outing gives no persistent woodcutter experience.
        var gatheredAfterFirst = Arena.ForestRun.GatheredUnits();
        Assert.IsTrue(gatheredAfterFirst.TryGetValue(FellingTuning.WoodItemId, out int woodCount));
        Assert.AreEqual(FellingTuning.WoodUnitsPerTree, woodCount, "one felled tree yields 3 madera");
        Assert.AreEqual(0, ArenaBootstrap.PendingBossWoodcuttingExperience, "test errand must not award persistent woodcutter XP");

        // Forced wolf roll spawned 1 or 2 walkable, searching wolves 25..40 m from the felled tree.
        var firstWolves = Arena.GetAliveForestNoiseWolvesForTest();
        Assert.That(firstWolves.Count, Is.InRange(FellingTuning.MinWolvesPerTrigger, FellingTuning.MaxWolvesPerTrigger));
        var (tx, tz) = Arena.Cave.CellToWorld(Arena.ForestMap.Props[firstTree].X, Arena.ForestMap.Props[firstTree].Z);
        var treeWorld = new Vector3(tx, 0f, tz);
        foreach (var wolf in firstWolves)
        {
            Assert.AreEqual(Species.Wolf, wolf.Spec.Species);
            Assert.IsTrue(wolf.Alive);
            Assert.IsTrue(IsWalkable(Arena.Cave, wolf.transform.position), "noise wolf must spawn on a walkable cell");
            Assert.IsTrue(wolf.Dormant && wolf.CurrentAwareness == Awareness.Suspicious, "noise wolf must spawn already searching");
            float dist = Vector2.Distance(
                new Vector2(wolf.transform.position.x, wolf.transform.position.z),
                new Vector2(treeWorld.x, treeWorld.z));
            Assert.That(dist, Is.InRange(FellingTuning.WolfSpawnMinMetres - 0.6f, FellingTuning.WolfSpawnMaxMetres + 0.6f));
        }

        // Fell additional trees with forced wolf roll to reach the cap of 4 and confirm it never exceeds 4.
        int felled = 1;
        for (int i = 1; i < standingTrees.Count && felled < 6; i++)
        {
            Assert.IsTrue(Arena.FellForestTreeForTest(standingTrees[i]));
            felled++;
            Assert.LessOrEqual(Arena.AliveForestNoiseWolfCount, FellingTuning.MaxAliveNoiseWolves, "noise wolves must never exceed the cap");
        }
        Assert.AreEqual(FellingTuning.MaxAliveNoiseWolves, Arena.AliveForestNoiseWolfCount, "forced rolls must fill up to the cap of 4");
        Assert.AreEqual(felled * FellingTuning.WoodUnitsPerTree, Arena.ForestRun.GatheredUnits()[FellingTuning.WoodItemId]);

        // Killing a noise wolf frees a slot without advancing Clear goals; the next forced roll refills up to the cap.
        var doneBeforeKill = Arena.ForestRun.Done;
        var wolvesAtCap = Arena.GetAliveForestNoiseWolvesForTest();
        wolvesAtCap[0].KillForTest();
        yield return null;
        Assert.AreEqual(FellingTuning.MaxAliveNoiseWolves - 1, Arena.AliveForestNoiseWolfCount, "dead noise wolf must free its cap slot");
        CollectionAssert.AreEqual(doneBeforeKill, Arena.ForestRun.Done, "killing a noise wolf must never advance Clear goals");

        Assert.IsTrue(Arena.FellForestTreeForTest(standingTrees[felled]));
        Assert.AreEqual(FellingTuning.MaxAliveNoiseWolves, Arena.AliveForestNoiseWolfCount, "freed slot allows spawning back up to the cap");
    }

    [UnityTest]
    public IEnumerator CaptureForestEntranceAndTopDownOverview()
    {
        int seed = FindDaySeed(_ => true);
        ArenaBootstrap.ResetForestTestZonesForTest();
        yield return BootForestTestOuting(seed);
        Player.GodMode = true;
        Assert.IsFalse(Arena.ForestIsNight, "screenshot run must be a daytime errand with sun");

        Directory.CreateDirectory(ForestScreenshotFolder);
        var nav = Arena.Cave;

        // 1. First-person view at the entrance looking north with the sun.
        Vector3 fpFrom = Arena.ForestEntranceWorld + Vector3.up * ArenaPlayer.EyeHeight;
        Vector3 fpLookAt = fpFrom + Vector3.forward * 14f - Vector3.up * 0.2f;
        yield return null;
        Capture("bosque_entrada", fpFrom, fpLookAt, 68f, ForestGameTuning.DaySkyColor);

        // 2. High top-down overview of the whole 100x100 forest map (fog temporarily off for clear altitude view).
        var (midX, midZ) = nav.CellToWorld(nav.Width / 2, nav.Height / 2);
        Vector3 topFrom = new Vector3(midX, 118f, midZ - 12f);
        Vector3 topLookAt = new Vector3(midX, 0f, midZ);
        bool prevFog = RenderSettings.fog;
        try
        {
            RenderSettings.fog = false;
            yield return null;
            Capture("bosque_desde_arriba", topFrom, topLookAt, 52f, ForestGameTuning.DaySkyColor);
        }
        finally
        {
            RenderSettings.fog = prevFog;
        }

        string entrancePath = Path.Combine(ForestScreenshotFolder, "bosque_entrada.png");
        string overviewPath = Path.Combine(ForestScreenshotFolder, "bosque_desde_arriba.png");
        Assert.IsTrue(File.Exists(entrancePath) && new FileInfo(entrancePath).Length > 0, "bosque_entrada.png exists");
        Assert.IsTrue(File.Exists(overviewPath) && new FileInfo(overviewPath).Length > 0, "bosque_desde_arriba.png exists");
    }

    // Trailer clip: entering a daytime forest errand, then rising over the trees. Frames in Logs/trailer/6_bosque,
    // encoded by herramientas/blender/trailer_montaje.py.
    [UnityTest, Timeout(900000)]
    public IEnumerator RecordTrailerForest()
    {
        const int Fps = 30, Frames = 210;
        int seed = FindDaySeed(_ => true);
        ArenaBootstrap.ResetForestTestZonesForTest();
        yield return BootForestTestOuting(seed);
        Player.GodMode = true;
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "trailer", "6_bosque"));
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        // Walk in at eye height as the player does, the view and arms being the player's own.
        var nav = Arena.Cave;
        Vector3 start = Arena.ForestEntranceWorld, end = start;
        for (float d = 0.5f; d <= 9f && IsWalkable(nav, start + Vector3.forward * d); d += 0.5f) end = start + Vector3.forward * d;
        var bob = new ViewBob(); // the game's step bob, which the player's own walking would drive
        Vector3 last = start;
        Time.captureFramerate = Fps;
        for (int i = 0; i < Frames; i++)
        {
            float t = Mathf.SmoothStep(0f, 1f, i / (Frames - 1f));
            Vector3 foot = Vector3.Lerp(start, end, t);
            bob.Tick(Vector3.Distance(foot, last) * Fps, true, 1f / Fps);
            last = foot;
            Player.PlaceAt(foot, 0f);
            Player.LookAt(foot + Vector3.up * ArenaPlayer.EyeHeight + new Vector3(Mathf.Sin(t * 2.2f) * 4f, -0.6f, 14f));
            yield return null;
            var view = Player.View.transform;
            var eye = view.position + view.parent.rotation * bob.Offset;
            var image = Render(eye, eye + view.forward, 68f, 1920, 1080, 500f, ForestGameTuning.DaySkyColor);
            File.WriteAllBytes(Path.Combine(folder, $"f{i + 1:0000}.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
        Time.captureFramerate = 0;
    }

    static void Capture(string name, Vector3 from, Vector3 lookAt, float fov, Color background)
    {
        var image = Render(from, lookAt, fov, 1600, 900, 500f, background);
        string path = Path.Combine(ForestScreenshotFolder, name + ".png");
        File.WriteAllBytes(path, image.EncodeToPNG());
        Object.Destroy(image);
        Debug.Log($"[QA] forest: {path}");
    }

    static Texture2D Render(Vector3 from, Vector3 lookAt, float fov, int width, int height, float far, Color background)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = far;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

        // Plants are instanced draws queued per frame for the player's view: queue them for this camera's LODs and culling.
        foreach (var field in Object.FindObjectsByType<GreeneryField>(FindObjectsSortMode.None)) field.Draw(cam);

        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }

        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        image.Apply();
        RenderTexture.active = null;

        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }
}
