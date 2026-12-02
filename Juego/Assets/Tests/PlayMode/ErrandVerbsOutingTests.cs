using System.Collections;
using System.Collections.Generic;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

public class ErrandVerbsOutingTests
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
        Random.InitState(20261202);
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

    IEnumerator BootTemplateOuting(string templateId, int seed)
    {
        var previous = Arena;
        var lib = ArenaBootstrap.GetErrandLibrary();
        var zones = new List<ErrandZone>();
        var errand = lib.Generate(templateId, Rank.F, seed, zones);
        Assert.IsNotNull(errand, $"template {templateId} must generate a rank F errand");

        var warrior = new Adventurer("Bram", Rank.F) { Class = AdventurerClass.Warrior, Level = ForestGameTuning.TestCompanionLevel };
        var mission = new Mission(errand.Title, errand.Rank, false, errand.Reward, 1.0) { Night = errand.Night };
        var outing = new Outing(mission, new[] { warrior }, seed) { Errand = errand, IsTest = true };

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

    static List<int> SiteIndicesOfKind(ErrandRun run, ErrandGoalKind kind)
    {
        var list = new List<int>();
        for (int i = 0; i < run.Sites.Count; i++)
            if (run.Sites[i].Kind == kind)
                list.Add(i);
        return list;
    }

    static int GoalIndexOfKind(Errand errand, ErrandGoalKind kind)
    {
        for (int i = 0; i < errand.Goals.Count; i++)
            if (errand.Goals[i].Kind == kind)
                return i;
        return -1;
    }

    [UnityTest]
    public IEnumerator HerdMeadowOuting_SheepExistAndPenningCompletesErrand()
    {
        yield return BootTemplateOuting("ovejas_sueltas", 101);

        Assert.IsTrue(Arena.InMeadowOuting);
        var visuals = Arena.ForestSiteVisualsForTest;
        Assert.IsNotNull(visuals);
        Assert.IsNotNull(visuals.CorralObject, "corral object must be built at PenCell");

        var herdSites = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Herd);
        int herdGoalIdx = GoalIndexOfKind(Arena.ForestRun.Errand, ErrandGoalKind.Herd);
        Assert.GreaterOrEqual(herdGoalIdx, 0);
        int needCount = Arena.ForestRun.Errand.Goals[herdGoalIdx].Count;
        Assert.AreEqual(needCount, herdSites.Count);

        for (int i = 0; i < herdSites.Count; i++)
        {
            int idx = herdSites[i];
            Assert.IsNotNull(Arena.ForestSiteObjectForTest(idx), $"Herd site {idx} object must exist");
            var sheep = Arena.ForestSheepForTest(idx);
            Assert.IsNotNull(sheep, $"HerdSheep component must exist at site {idx}");
            sheep.transform.position = visuals.PenWorldCenter;
        }

        // Allow HerdSheep.Update to detect the pen radius and invoke ForestRun.PenSheep.
        yield return null;
        yield return null;

        Assert.AreEqual(needCount, Arena.ForestRun.Done[herdGoalIdx], "all sheep moved into the pen must count toward Herd goal");
        for (int i = 0; i < herdSites.Count; i++)
            Assert.IsTrue(Arena.ForestSheepForTest(herdSites[i]).Penned);

        var outcome = Arena.ReturnFromForestForTest();
        Assert.AreEqual(ErrandResult.Completed, outcome.Result);
    }

    [UnityTest]
    public IEnumerator FreeOuting_CagesAndCaptivesExistAndFreeingCompletesErrand()
    {
        yield return BootTemplateOuting("viajeros_cautivos", 202);

        var freeSites = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Free);
        int freeGoalIdx = GoalIndexOfKind(Arena.ForestRun.Errand, ErrandGoalKind.Free);
        Assert.GreaterOrEqual(freeGoalIdx, 0);
        int needCount = Arena.ForestRun.Errand.Goals[freeGoalIdx].Count;
        Assert.AreEqual(needCount, freeSites.Count);

        for (int i = 0; i < freeSites.Count; i++)
        {
            int idx = freeSites[i];
            var cage = Arena.ForestSiteObjectForTest(idx);
            Assert.IsNotNull(cage, $"cage at Free site {idx} must exist");
            Assert.IsNotNull(cage.transform.Find("PuertaJaula"), "cage door pivot must exist");
            Assert.IsTrue(Arena.CompleteForestSiteForTest(idx), $"CompleteForestSiteForTest must free site {idx}");
        }

        Assert.AreEqual(needCount, Arena.ForestRun.Done[freeGoalIdx]);
        var outcome = Arena.ReturnFromForestForTest();
        Assert.AreEqual(ErrandResult.Completed, outcome.Result);
    }

    [UnityTest]
    public IEnumerator RepairOuting_BrokenFencesRequireMaterialAndRepairCompletesErrand()
    {
        yield return BootTemplateOuting("cerca_rota", 303);

        var repairSites = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Repair);
        int repairGoalIdx = GoalIndexOfKind(Arena.ForestRun.Errand, ErrandGoalKind.Repair);
        Assert.GreaterOrEqual(repairGoalIdx, 0);
        var repairGoal = Arena.ForestRun.Errand.Goals[repairGoalIdx];
        Assert.AreEqual(repairGoal.Count, repairSites.Count);

        for (int i = 0; i < repairSites.Count; i++)
        {
            var fence = Arena.ForestSiteObjectForTest(repairSites[i]);
            Assert.IsNotNull(fence, $"broken fence site {repairSites[i]} must exist");
            Assert.IsTrue(fence.transform.Find("Rota").gameObject.activeSelf);
            Assert.IsFalse(fence.transform.Find("Reparada").gameObject.activeSelf);
        }

        Assert.IsFalse(Arena.ForestRun.CanRepair(repairSites[0]), "cannot repair without carried material");
        Assert.IsFalse(Arena.CompleteForestSiteForTest(repairSites[0]));

        for (int p = 0; p < Arena.ForestRun.Pickups.Count && Arena.ForestRun.Carried(repairGoal.ItemId) < repairGoal.Count; p++)
        {
            if (Arena.ForestRun.Pickups[p].GoalIndex == ErrandRunTuning.NoGoalIndex)
                Assert.IsTrue(Arena.TakeForestPickupForTest(p));
        }
        Assert.GreaterOrEqual(Arena.ForestRun.Carried(repairGoal.ItemId), repairGoal.Count);

        for (int i = 0; i < repairSites.Count; i++)
        {
            int idx = repairSites[i];
            Assert.IsTrue(Arena.CompleteForestSiteForTest(idx), $"CompleteForestSiteForTest must repair site {idx}");
            var fence = Arena.ForestSiteObjectForTest(idx);
            Assert.IsFalse(fence.transform.Find("Rota").gameObject.activeSelf);
            Assert.IsTrue(fence.transform.Find("Reparada").gameObject.activeSelf);
        }

        Assert.AreEqual(repairGoal.Count, Arena.ForestRun.Done[repairGoalIdx]);
        var outcome = Arena.ReturnFromForestForTest();
        Assert.AreEqual(ErrandResult.Completed, outcome.Result);
    }

    [UnityTest]
    public IEnumerator TrackOuting_CluesRevealInOrderAndWithCampClearCompletesErrand()
    {
        yield return BootTemplateOuting("huellas_bestia", 404);

        var trackSites = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Track);
        trackSites.Sort((a, b) => Arena.ForestRun.Sites[a].Order.CompareTo(Arena.ForestRun.Sites[b].Order));
        int trackGoalIdx = GoalIndexOfKind(Arena.ForestRun.Errand, ErrandGoalKind.Track);
        Assert.GreaterOrEqual(trackGoalIdx, 0);
        int needCount = Arena.ForestRun.Errand.Goals[trackGoalIdx].Count;
        Assert.AreEqual(needCount, trackSites.Count);

        for (int k = 0; k < trackSites.Count; k++)
        {
            var clueGo = Arena.ForestSiteObjectForTest(trackSites[k]);
            Assert.IsNotNull(clueGo, $"Track clue {k} must exist");
            Assert.AreEqual(k == 0, clueGo.activeSelf, "only the first Track clue starts active");
        }

        if (trackSites.Count > 1)
            Assert.IsFalse(Arena.CompleteForestSiteForTest(trackSites[1]), "cannot examine Track clue out of order");

        for (int k = 0; k < trackSites.Count; k++)
        {
            Assert.IsTrue(Arena.CompleteForestSiteForTest(trackSites[k]), $"must examine clue order {k}");
            Assert.IsTrue(Arena.ForestSiteObjectForTest(trackSites[k]).activeSelf, "examined clue stays visible dimmed");
            if (k + 1 < trackSites.Count)
                Assert.IsTrue(Arena.ForestSiteObjectForTest(trackSites[k + 1]).activeSelf, "next clue becomes visible");
        }

        Assert.AreEqual(needCount, Arena.ForestRun.Done[trackGoalIdx]);

        Arena.KillAllForestEnemiesForTest();
        yield return null;

        var outcome = Arena.ReturnFromForestForTest();
        Assert.AreEqual(ErrandResult.Completed, outcome.Result);
    }

    // Gallery for the author: one shot per new site kind (before and after acting), saved to Juego/Logs/verbos_*.png.
    [UnityTest]
    public IEnumerator Gallery_NewSiteKinds()
    {
        var shots = new (string Template, ErrandGoalKind Kind, int Seed)[]
        {
            ("ovejas_sueltas", ErrandGoalKind.Herd, 101), ("viajeros_cautivos", ErrandGoalKind.Free, 202),
            ("cerca_rota", ErrandGoalKind.Repair, 303), ("huellas_bestia", ErrandGoalKind.Track, 404),
        };
        foreach (var shot in shots)
        {
            yield return BootTemplateOuting(shot.Template, shot.Seed);
            var sites = SiteIndicesOfKind(Arena.ForestRun, shot.Kind);
            Assert.Greater(sites.Count, 0, shot.Template);
            var target = Arena.ForestSiteObjectForTest(sites[0]);
            Assert.IsNotNull(target, shot.Template);
            Player.transform.position += Vector3.right * 40f; // keep the player out of the frame
            yield return null;
            Shoot($"verbos_{shot.Template}_a", target);
            if (shot.Kind == ErrandGoalKind.Herd && Arena.ForestSiteVisualsForTest.CorralObject)
                Shoot($"verbos_{shot.Template}_corral", Arena.ForestSiteVisualsForTest.CorralObject, 9f);
            if (shot.Kind == ErrandGoalKind.Repair) Arena.ForestRun.AddGathered("madera", 1);
            if (shot.Kind != ErrandGoalKind.Herd && Arena.CompleteForestSiteForTest(sites[0]))
            {
                for (int i = 0; i < 30; i++) yield return null;
                Shoot($"verbos_{shot.Template}_b", target);
            }
        }
    }

    void Shoot(string name, GameObject target, float distance = 4f)
    {
        var bounds = new Bounds(target.transform.position, Vector3.zero);
        foreach (var r in target.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
        var look = bounds.center;
        var from = look + new Vector3(0.6f, 0.45f, -1f).normalized * distance;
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
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "..", "Logs", name + ".png"), image.EncodeToPNG());
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(image);
        Object.Destroy(cam.gameObject);
    }
}
