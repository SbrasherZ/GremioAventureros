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

    IEnumerator BootTemplateOuting(string templateId, int seed, bool withCompanion = true)
    {
        var previous = Arena;
        var lib = ArenaBootstrap.GetErrandLibrary();
        var zones = new List<ErrandZone>();
        var rank = lib.FindTemplate(templateId).Ranks[0]; // rank E templates do not allow rank F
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

    [UnityTest]
    public IEnumerator DefendOuting_GateBuiltAndClearingWavesCompletesErrand()
    {
        yield return BootTemplateOuting("defensa_aprisco", 505);

        var defendSites = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Defend);
        int defendGoalIdx = GoalIndexOfKind(Arena.ForestRun.Errand, ErrandGoalKind.Defend);
        Assert.GreaterOrEqual(defendGoalIdx, 0);
        Assert.AreEqual(1, defendSites.Count);
        int waveCount = Arena.ForestRun.Errand.Goals[defendGoalIdx].Count;

        var gate = Arena.ForestSiteObjectForTest(defendSites[0]);
        Assert.IsNotNull(gate, "Defend gate object must exist");
        Assert.IsFalse(Arena.IsDefendStarted);
        Assert.AreEqual(0, Arena.DefendSpawnedWaveCount, "waves must not spawn before defence starts");

        Assert.IsTrue(Arena.CompleteForestSiteForTest(defendSites[0]), "starting defence must succeed");
        Assert.IsTrue(Arena.IsDefendStarted);
        Assert.AreEqual(ErrandSiteTuning.DefendPointHealth, Arena.DefendHealth, 0.1f);
        Assert.GreaterOrEqual(Arena.DefendSpawnedWaveCount, 1);

        for (int guard = 0; guard < 16 && Arena.ForestRun.WavesLeft > 0; guard++)
        {
            Arena.KillAllForestEnemiesForTest();
            yield return null;
            yield return null;
        }

        Assert.AreEqual(0, Arena.ForestRun.WavesLeft);
        Assert.IsFalse(Arena.IsDefendLost);
        Assert.AreEqual(waveCount, Arena.ForestRun.Done[defendGoalIdx]);

        var outcome = Arena.ReturnFromForestForTest();
        Assert.AreEqual(ErrandResult.Completed, outcome.Result);
    }

    [UnityTest]
    public IEnumerator EscortOuting_MerchantCartAndDestinationExistAndArrivalCompletesErrand()
    {
        yield return BootTemplateOuting("escolta_granjas", 606);

        var escortSites = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Escort);
        escortSites.Sort((a, b) => Arena.ForestRun.Sites[a].Order.CompareTo(Arena.ForestRun.Sites[b].Order));
        int escortGoalIdx = GoalIndexOfKind(Arena.ForestRun.Errand, ErrandGoalKind.Escort);
        Assert.GreaterOrEqual(escortGoalIdx, 0);
        Assert.AreEqual(2, escortSites.Count);

        var merchantObj = Arena.ForestSiteObjectForTest(escortSites[0]);
        var destObj = Arena.ForestSiteObjectForTest(escortSites[1]);
        Assert.IsNotNull(merchantObj, "Escort merchant object must exist");
        Assert.IsNotNull(destObj, "Escort destination object must exist");
        Assert.IsNotNull(merchantObj.transform.parent.Find("CarretaEscolta"), "Escort hand cart must exist on merchant");
        Assert.Greater(Vector3.Distance(merchantObj.transform.position, destObj.transform.position), 8f);
        Assert.AreEqual(ErrandSiteTuning.EscortHealth, Arena.EscortHealth, 0.1f);

        Assert.IsTrue(Arena.CompleteForestSiteForTest(escortSites[0]), "arriving Escort must succeed");
        Assert.IsTrue(Arena.IsEscortArrived);
        Assert.AreEqual(1, Arena.ForestRun.Done[escortGoalIdx]);

        var outcome = Arena.ReturnFromForestForTest();
        Assert.AreEqual(ErrandResult.Completed, outcome.Result);
    }

    [UnityTest]
    public IEnumerator InvestigateOuting_CluesExamineAndAccusingCulpritCompletesErrand()
    {
        yield return BootTemplateOuting("investigar_ovejas", 707);

        var invSites = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Investigate);
        int invGoalIdx = GoalIndexOfKind(Arena.ForestRun.Errand, ErrandGoalKind.Investigate);
        Assert.GreaterOrEqual(invGoalIdx, 0);
        int needCount = Arena.ForestRun.Errand.Goals[invGoalIdx].Count;
        Assert.AreEqual(needCount, invSites.Count);

        for (int i = 0; i < invSites.Count; i++)
        {
            var clueObj = Arena.ForestSiteObjectForTest(invSites[i]);
            Assert.IsNotNull(clueObj, $"Investigate clue {invSites[i]} must exist");
            Assert.IsTrue(Arena.CompleteForestSiteForTest(invSites[i]), $"must examine Investigate clue {i}");
        }

        Assert.AreEqual(needCount, Arena.InvestigateClueLog.Count);
        Assert.IsTrue(Arena.ForestRun.AllCluesExamined());
        Assert.IsTrue(Arena.IsInvestigateAccuseOpen, "accuse panel must open once all clues are examined");

        Assert.IsTrue(Arena.AccuseSuspectForTest(Arena.ForestRun.Culprit), "accusing the deterministic culprit must succeed");
        Assert.IsFalse(Arena.IsInvestigateAccuseOpen);
        Assert.IsTrue(Arena.ForestRun.AccusedCorrectly);
        Assert.AreEqual(needCount, Arena.ForestRun.Done[invGoalIdx]);

        var outcome = Arena.ReturnFromForestForTest();
        Assert.AreEqual(ErrandResult.Completed, outcome.Result);
    }

    [UnityTest]
    public IEnumerator RankEHerdOuting_WolfBesideSheepKillsIt()
    {
        yield return BootTemplateOuting("rebano_acosado", 808, withCompanion: false);
        Assert.AreEqual(Rank.E, Arena.ForestRun.Errand.Rank);

        var herdSites = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Herd);
        Assert.Greater(herdSites.Count, 0, "rank E herd must place sheep sites");
        ArenaEnemy wolf = null;
        foreach (var e in Arena.Enemies)
            if (e && e.Alive && !e.Ally && e.Spec.Species == Species.Wolf) { wolf = e; break; }
        Assert.IsNotNull(wolf, "rank E herd must spawn a wolf pack");

        int site = herdSites[0];
        var sheep = Arena.ForestSheepForTest(site);
        Assert.IsNotNull(sheep);
        wolf.Wake(propagate: false);
        float until = Time.time + ErrandSiteTuning.SheepBiteSeconds + 1.5f;
        while (Time.time < until && !Arena.ForestRun.Sites[site].Lost)
        {
            wolf.transform.position = sheep.transform.position + Vector3.right * 0.5f;
            yield return null;
        }

        Assert.IsTrue(Arena.ForestRun.Sites[site].Lost, "a wolf biting a sheep for SheepBiteSeconds kills it");
        Assert.IsTrue(sheep.Lost);
        sheep.transform.position = Arena.ForestSiteVisualsForTest.PenWorldCenter;
        yield return null;
        yield return null;
        Assert.IsFalse(Arena.ForestRun.Sites[site].Done, "a dead sheep never counts as penned");
    }

    [UnityTest]
    public IEnumerator RankEEscortOuting_AmbushFollowsTheMerchant()
    {
        yield return BootTemplateOuting("escolta_bosque", 909, withCompanion: false);
        Assert.AreEqual(Rank.E, Arena.ForestRun.Errand.Rank);
        Assert.Less(ErrandSiteTuning.EscortHealthRankE, ErrandSiteTuning.EscortHealth);
        Assert.AreEqual(ErrandSiteTuning.EscortHealthRankE, Arena.EscortHealth, 0.1f);

        var merchant = Arena.ForestSiteVisualsForTest.EscortMerchantTransform;
        Assert.IsNotNull(merchant);
        // Player far away: the merchant waits and the ambushers neither see nor hear the player.
        Player.PlaceAt(WalkableAround(merchant.position, 30f, 200f, null), 0f);
        yield return null;

        Arena.TriggerEscortAmbushForTest();
        var ambush = Arena.EscortAmbushEnemiesForTest;
        Assert.Greater(ambush.Count, 0, "the ambush must spawn");

        float until = Time.time + 20f;
        while (Time.time < until && ClosestAmbusher(ambush, merchant.position, out _) > 4f) yield return null;
        Assert.LessOrEqual(ClosestAmbusher(ambush, merchant.position, out var closest), 4f, "ambushers walk to the merchant");

        // Move the merchant: rank E ambushers follow him instead of stopping where the alarm was.
        merchant.position = WalkableAround(merchant.position, 6f, 8f, closest.transform.position) + Vector3.up * ErrandSiteTuning.CaptiveRootHeight;
        until = Time.time + 20f;
        while (Time.time < until && ClosestAmbusher(ambush, merchant.position, out _) > ErrandSiteTuning.EscortHitRadius) yield return null;
        Assert.LessOrEqual(ClosestAmbusher(ambush, merchant.position, out _), ErrandSiteTuning.EscortHitRadius, "ambushers follow the moved merchant");
    }

    static float ClosestAmbusher(IReadOnlyList<ArenaEnemy> ambush, Vector3 at, out ArenaEnemy closest)
    {
        closest = null;
        float best = float.MaxValue;
        foreach (var e in ambush)
        {
            if (!e || !e.Alive) continue;
            float d = Vector2.Distance(new Vector2(e.transform.position.x, e.transform.position.z), new Vector2(at.x, at.z));
            if (d < best) { best = d; closest = e; }
        }
        return best;
    }

    // A walkable ground point between minDist and maxDist from 'from', farthest from 'awayFrom' when given.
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

    [UnityTest]
    public IEnumerator RankEHerdOuting_SleepingWolfStalksSheepOncePlayerIsNear()
    {
        yield return BootTemplateOuting("rebano_acosado", 818, withCompanion: false);
        int site = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Herd)[0];
        var sheep = Arena.ForestSheepForTest(site);
        ArenaEnemy wolf = null;
        foreach (var e in Arena.Enemies)
            if (e && e.Alive && !e.Ally && e.Dormant && e.Spec.Species == Species.Wolf) { wolf = e; break; }
        Assert.IsNotNull(wolf, "rank E herd must spawn a sleeping wolf pack");

        // The wolf sleeps within scent range; the player stands near the sheep but on its far side.
        var sheepPos = sheep.transform.position;
        wolf.transform.position = WalkableAround(sheepPos, 10f, ErrandSiteTuning.WolfScentRadius - 2f, null);
        Player.PlaceAt(WalkableAround(sheepPos, 6f, ErrandSiteTuning.WolfHuntPlayerRadius - 2f, wolf.transform.position), 0f);
        float start = Vector3.Distance(wolf.transform.position, sheep.transform.position);
        float until = Time.time + 8f;
        while (Time.time < until && !Arena.ForestRun.Sites[site].Lost
               && Vector3.Distance(wolf.transform.position, sheep.transform.position) > start * 0.5f) yield return null;
        Assert.Less(Vector3.Distance(wolf.transform.position, sheep.transform.position), start * 0.5f + 0.01f, "a sleeping wolf walks to the sheep once the player is near");
    }

    // Gallery for the author: rank E twists (elite leader, dead sheep, ambush at the merchant), saved to Juego/Logs/rangoe_*.png.
    [UnityTest]
    public IEnumerator Gallery_RankE()
    {
        yield return BootTemplateOuting("rebano_acosado", 828, withCompanion: false);
        Player.transform.position += Vector3.right * 40f;
        ArenaEnemy elite = null, wolf = null;
        foreach (var e in Arena.Enemies)
            if (e && e.Alive && !e.Ally && e.Spec.Species == Species.Wolf)
            {
                if (e.Spec.Elite != EliteKind.None) elite ??= e; else wolf ??= e;
            }
        Assert.IsNotNull(elite, "a rank E wolf pack of 3+ has an elite leader");
        yield return null;
        Shoot("rangoe_elite", elite.gameObject, 4f);
        Shoot("rangoe_elite_top", elite.gameObject, 6f, top: true);
        if (wolf) Shoot("rangoe_lobo_comun", wolf.gameObject, 4f);

        int site = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Herd)[0];
        var sheep = Arena.ForestSheepForTest(site);
        elite.Wake(propagate: false);
        float until = Time.time + ErrandSiteTuning.SheepBiteSeconds + 1.5f;
        while (Time.time < until && !Arena.ForestRun.Sites[site].Lost)
        {
            elite.transform.position = sheep.transform.position + Vector3.right * 0.5f;
            yield return null;
        }
        for (int i = 0; i < 10; i++)
        {
            elite.transform.position = sheep.transform.position + Vector3.right * 1.2f;
            yield return null;
        }
        Shoot("rangoe_oveja_muerta", sheep.gameObject, 4f); // the elite stands beside the sheep it killed, out of the tall grass

        yield return BootTemplateOuting("escolta_bosque", 929, withCompanion: false);
        var merchant = Arena.ForestSiteVisualsForTest.EscortMerchantTransform;
        Player.PlaceAt(WalkableAround(merchant.position, 30f, 200f, null), 0f);
        yield return null;
        Arena.TriggerEscortAmbushForTest();
        until = Time.time + 20f;
        while (Time.time < until && ClosestAmbusher(Arena.EscortAmbushEnemiesForTest, merchant.position, out _) > 3f) yield return null;
        Shoot("rangoe_emboscada", merchant.gameObject, 12f, top: true);
    }

    // Gallery for the author: one shot per new site kind (before and after acting), saved to Juego/Logs/verbos_*.png.
    [UnityTest]
    public IEnumerator Gallery_NewSiteKinds()
    {
        var shots = new (string Template, ErrandGoalKind Kind, int Seed)[]
        {
            ("ovejas_sueltas", ErrandGoalKind.Herd, 101), ("viajeros_cautivos", ErrandGoalKind.Free, 202),
            ("cerca_rota", ErrandGoalKind.Repair, 303), ("huellas_bestia", ErrandGoalKind.Track, 404),
            ("defensa_aprisco", ErrandGoalKind.Defend, 505), ("escolta_granjas", ErrandGoalKind.Escort, 606),
            ("investigar_ovejas", ErrandGoalKind.Investigate, 707),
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
            Shoot($"verbos_{shot.Template}_top", target, 10f, top: true);
            if (shot.Kind == ErrandGoalKind.Herd && Arena.ForestSiteVisualsForTest.CorralObject)
                Shoot($"verbos_{shot.Template}_corral", Arena.ForestSiteVisualsForTest.CorralObject, 9f);
            if (shot.Kind == ErrandGoalKind.Repair) Arena.ForestRun.AddGathered("madera", 1);
            if (shot.Kind == ErrandGoalKind.Defend) Arena.ForestSiteVisualsForTest?.SetDefendHealthRatio(sites[0], 0.25f);
            if (shot.Kind != ErrandGoalKind.Herd && shot.Kind != ErrandGoalKind.Escort && Arena.CompleteForestSiteForTest(sites[0]))
            {
                for (int i = 0; i < 30; i++) yield return null;
                Shoot($"verbos_{shot.Template}_b", target);
            }
        }
    }

    void Shoot(string name, GameObject target, float distance = 4f, bool top = false)
    {
        var bounds = new Bounds(target.transform.position, Vector3.zero);
        foreach (var r in target.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
        var look = bounds.center;
        var from = look + (top ? new Vector3(0.2f, 1.6f, -0.6f) : new Vector3(0.6f, 0.45f, -1f)).normalized * distance;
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
