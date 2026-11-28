using System.Collections;
using System.Collections.Generic;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

// Builds one forest zone and one meadow zone with the scanned plants and ground, and logs what a frame at the entrance
// costs: instances, instanced draw calls and triangles of the greenery field, static meshes of the zone, and (in the
// editor) the frame's own draw call and triangle counters. The budgets are loose ceilings for the High graphics level,
// there to catch a density or a distance that got out of hand, not to tune by.
public class OutdoorPerformanceTests
{
    const int WarmUpFrames = 5;
    const int MaxGreeneryInstancesPerZone = 120000;
    const int MaxGreeneryDrawCallsPerFrame = 700;
    const int MaxGreeneryTrianglesPerFrame = 3500000;

    ArenaBootstrap Arena;
    Keyboard Keys;
    Mouse Pointer;
    InputSettings savedSettings, testSettings;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Time.timeScale = 1f;
        ArenaBootstrap.OutingUsesCave = true;
        ArenaBootstrap.CaveFullyLitForTest = false;
        ArenaBootstrap.ResetForestTestZonesForTest();
        Random.InitState(20261128);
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

    IEnumerator Boot(bool meadow, int seed)
    {
        var previous = Arena;
        if (meadow) ArenaBootstrap.StartMeadowTestOuting(seed);
        else ArenaBootstrap.StartForestTestOuting(seed);
        yield return null;

        float until = Time.unscaledTime + 20f;
        while (true)
        {
            var current = Object.FindAnyObjectByType<ArenaBootstrap>();
            if (current && current != previous && current.InForestOuting && current.InMeadowOuting == meadow && current.Player && current.ForestRootForTest)
            {
                Arena = current;
                break;
            }
            if (Time.unscaledTime > until) Assert.Fail($"timed out waiting for the {(meadow ? "meadow" : "forest")} outing (seed {seed}) to boot");
            yield return null;
        }
        Arena.Player.GodMode = true;
        Arena.StayInArenaOnReturnForTest = true;
    }

    static int FindDaySeed(bool meadow)
    {
        for (int seed = 1; seed <= 250; seed++)
        {
            var probe = meadow
                ? ArenaBootstrap.BuildMeadowTestOuting(seed, new List<ErrandZone>())
                : ArenaBootstrap.BuildForestTestOuting(seed, new List<ErrandZone>());
            if (probe?.Errand != null && !probe.Errand.Night) return seed;
        }
        Assert.Fail("no day seed found");
        return 1;
    }

    IEnumerator Measure(bool meadow)
    {
        string zone = meadow ? "meadow" : "forest";
        yield return Boot(meadow, FindDaySeed(meadow));
        for (int i = 0; i < WarmUpFrames; i++) yield return null;
        yield return null; // not WaitForEndOfFrame: it never fires in batch mode; the field keeps last frame's counters

        var root = Arena.ForestRootForTest;
        int staticRenderers = 0, staticTriangles = 0;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf || !mf.sharedMesh) continue;
            staticRenderers++;
            for (int s = 0; s < mf.sharedMesh.subMeshCount; s++) staticTriangles += (int)(mf.sharedMesh.GetIndexCount(s) / 3);
        }
        var field = root.GetComponentInChildren<GreeneryField>();
        string frame = "";
#if UNITY_EDITOR
        frame = $"; editor frame counters: {UnityEditor.UnityStats.drawCalls} draw calls, " +
                $"{UnityEditor.UnityStats.setPassCalls} set-pass calls, {UnityEditor.UnityStats.triangles} triangles";
#endif
        Debug.Log($"[OutdoorPerformance] {zone} seed {Arena.ForestMap.Seed}, graphics {GameSettings.GraphicsLevel}: " +
                  $"zone meshes {staticRenderers} renderers, {staticTriangles} triangles (all chunks, before culling); " +
                  (field
                      ? $"greenery {field.InstanceCount} instances in the zone, last frame {field.LastInstances} instances in {field.LastDrawCalls} draw calls, {field.LastTriangles} triangles"
                      : "no greenery field (scans not in Resources: code-built plants)") + frame);

        Assert.Greater(staticRenderers, 0, $"the {zone} zone must have built its ground");
        if (!Greenery.Ready)
        {
            Assert.IsNull(field, "without the scans the zone must fall back to its code-built plants");
            Assert.Ignore("Scanned plants are not in Resources/Terceros/Entorno: nothing to measure but the fallback.");
        }
        Assert.IsNotNull(field, $"the {zone} zone must draw its plants through a greenery field");
        Assert.Greater(field.InstanceCount, 0, "the greenery field must hold plants");
        Assert.LessOrEqual(field.InstanceCount, MaxGreeneryInstancesPerZone, "plants in the whole zone");
        Assert.Greater(field.LastInstances, 0, "plants must be drawn around the entrance");
        Assert.LessOrEqual(field.LastDrawCalls, MaxGreeneryDrawCallsPerFrame, "instanced draw calls in one frame");
        Assert.LessOrEqual(field.LastTriangles, MaxGreeneryTrianglesPerFrame, "instanced triangles in one frame");
    }

    [UnityTest]
    public IEnumerator ForestZoneStaysWithinItsPlantBudget()
    {
        yield return Measure(false);
    }

    [UnityTest]
    public IEnumerator MeadowZoneStaysWithinItsPlantBudget()
    {
        yield return Measure(true);
    }
}
