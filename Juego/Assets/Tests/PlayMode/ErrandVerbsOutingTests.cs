using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
    public IEnumerator DefendOuting_NothingCountsNorStrikesOnceSettled()
    {
        yield return BootTemplateOuting("defensa_aprisco", 505);

        int site = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Defend)[0];
        int goal = GoalIndexOfKind(Arena.ForestRun.Errand, ErrandGoalKind.Defend);
        Assert.IsTrue(Arena.CompleteForestSiteForTest(site));
        yield return null;

        Arena.ReturnFromForestForTest();
        int done = Arena.ForestRun.Done[goal];
        foreach (var e in Arena.Enemies)
            if (e && e.Alive) Assert.IsTrue(e.Passive, $"{e.Name} must stop fighting behind the panel");

        for (int i = 0; i < 4; i++)
        {
            Arena.KillAllForestEnemiesForTest();
            yield return null;
        }
        Assert.AreEqual(done, Arena.ForestRun.Done[goal], "a wave cleared after the verdict must not count");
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

    [UnityTest]
    public IEnumerator RankEHerdOuting_SleepingWolfInTallGrassShakesTheGrass()
    {
        yield return BootTemplateOuting("rebano_acosado", 818, withCompanion: false);
        Player.transform.position += Vector3.right * 40f;
        ArenaEnemy wolf = null;
        foreach (var e in Arena.Enemies)
            if (e && e.Alive && !e.Ally && e.Dormant && e.Spec.Species == Species.Wolf && (wolf == null || wolf.Spec.Elite != EliteKind.None)) wolf = e;
        Assert.IsNotNull(wolf, "rank E herd must spawn a sleeping wolf pack");

        // Into the tall grass cell nearest to it, far from the player.
        var map = Arena.ForestMap;
        Vector3? grass = null;
        float best = float.MaxValue;
        for (int z = 0; z < Arena.Cave.Height; z++)
            for (int x = 0; x < Arena.Cave.Width; x++)
            {
                if (!Arena.Cave.Walkable(x, z) || !DeepInTallGrass(map, x, z)) continue;
                var (wx, wz) = Arena.Cave.CellToWorld(x, z);
                var p = new Vector3(wx, 0f, wz);
                float d = Flat(p, wolf.transform.position);
                if (d < best && Flat(p, Player.transform.position) > 25f) { best = d; grass = p; }
            }
        Assert.IsTrue(grass.HasValue, "a meadow map has tall grass");
        wolf.transform.position = Arena.OnGround(grass.Value);
        yield return null;
        yield return null;
        var rustle = Object.FindObjectsByType<GrassRustle>(FindObjectsSortMode.None)
            .FirstOrDefault(r => Flat(r.transform.position, wolf.transform.position) < 0.1f);
        Assert.IsNotNull(rustle, "a sleeping wolf in tall grass gets a shaking clump over it");
        Assert.IsTrue(wolf.Dormant, "the wolf sleeps on, far from the player");
        wolf.enabled = false; // pinned for the pictures: moved by hand, it would get up and look around
        var spot = new GameObject("QA mata"); // a fixed target: the shaking clump's bounds would move the camera
        spot.transform.position = rustle.transform.position + Vector3.up * 0.6f;
        Shoot("rangoe_hierba_quieta", spot, 8f);
        float until = Time.time + GrassRustleTuning.MaxGapSeconds + 1f;
        while (Time.time < until && !rustle.Shaking) yield return null;
        Assert.IsTrue(rustle.Shaking, "the clump shakes within MaxGapSeconds");
        for (int f = 0; f < 10; f++) // frames for a moving picture of the shake (the author's sheet)
        {
            Shoot($"rangoe_hierba_sacude_{f}", spot, 8f);
            yield return WaitGameSeconds(GrassRustleTuning.ShakeSeconds / 10f, 1f);
        }

        Object.Destroy(spot);
        wolf.enabled = true;
        Assert.IsTrue(Arena.HasGrassRustleForTest(wolf));
        wolf.Wake(propagate: false);
        yield return null;
        yield return null; // Destroy lands at the end of the frame that calls it
        Assert.IsTrue(rustle == null, "an awake wolf leaves no shaking clump behind");
        Assert.IsFalse(Arena.HasGrassRustleForTest(wolf), "the woken wolf's clump is dropped"); // not the total: dormant hunters may walk into tall grass meanwhile
    }

    [UnityTest]
    public IEnumerator RankEHerdOuting_SleepingWolvesLieInTallGrass()
    {
        yield return BootTemplateOuting("rebano_acosado", 818, withCompanion: false);
        yield return null;
        yield return null;

        var wolves = Arena.Enemies
            .Where(e => e && e.Alive && !e.Ally && e.Dormant && e.Spec.Species == Species.Wolf)
            .ToArray();
        Assert.Greater(wolves.Length, 0, "rank E herd must spawn a sleeping wolf pack");

        var map = Arena.ForestMap;
        var rustles = Object.FindObjectsByType<GrassRustle>(FindObjectsSortMode.None);
        int wolvesInTallGrass = 0;
        foreach (var wolf in wolves)
        {
            var (x, z) = Arena.Cave.WorldToCell(wolf.transform.position.x, wolf.transform.position.z);
            if (map.At(x, z) != ForestGround.TallGrass) continue;
            wolvesInTallGrass++;
            var rustle = rustles.FirstOrDefault(r => Flat(r.transform.position, wolf.transform.position) < 0.1f);
            Assert.IsNotNull(rustle, "every dormant wolf in tall grass gets a GrassRustle over it");
        }
        Assert.Greater(wolvesInTallGrass, 0, "at least one dormant wolf stands on tall grass");
    }

    // The cell and its eight neighbours are tall grass: the middle of a patch, not its edge.
    static bool DeepInTallGrass(ForestMap map, int x, int z)
    {
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if (map.At(x + dx, z + dz) != ForestGround.TallGrass) return false;
        return true;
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
        // The elite (a dire wolf) and a common wolf side by side, out of the tall grass, so the author can compare them.
        Assert.IsNotNull(wolf, "the pack has common wolves too");
        yield return WaitGameSeconds(1.5f, 1f); // past their spawning shrink
        var pairAt = elite.transform.position;
        elite.transform.position = Arena.OnGround(pairAt - Vector3.right * 0.9f);
        wolf.transform.position = Arena.OnGround(pairAt + Vector3.right * 0.9f);
        elite.Body.Pose(elite, EnemyState.Engage, 0f, 0f, elite.transform.position + Vector3.back);
        wolf.Body.Pose(wolf, EnemyState.Engage, 0f, 0f, wolf.transform.position + Vector3.back);
        var pair = new GameObject("QA pareja");
        pair.transform.position = Arena.OnGround(pairAt) + Vector3.up * 0.5f;
        ShootClear("rangoe_elite", pair, 4.5f);
        Object.Destroy(pair);
        Shoot("rangoe_elite_cerca", elite.gameObject, 2.2f);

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

        // Goblin elites beside common goblins of the same gear: armoured, armoured elite, agile, swift elite.
        var goblinSpecs = new[]
        {
            new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Trait = EnemyTrait.Armoured, Seed = 4101 },
            EnemyGenerator.Elite(Species.Goblin, EliteKind.Armoured, 4102),
            new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club, Trait = EnemyTrait.Agile, Seed = 4103 },
            EnemyGenerator.Elite(Species.Goblin, EliteKind.Swift, 4104),
        };
        var goblins = new List<ArenaEnemy>();
        foreach (var spec in goblinSpecs) goblins.Add(Arena.Spawn(spec, Arena.OnGround(pairAt)));
        yield return WaitGameSeconds(1.5f, 1f); // past their spawning shrink
        for (int i = 0; i < goblins.Count; i++)
        {
            goblins[i].transform.position = Arena.OnGround(pairAt + Vector3.right * (i - 1.5f) * 1.2f);
            goblins[i].Body.Pose(goblins[i], EnemyState.Engage, 0f, 0f, goblins[i].transform.position + Vector3.back);
        }
        foreach (var e in Arena.Enemies) // the wolves out of the frame
            if (e && e.Spec.Species == Species.Wolf && Flat(e.transform.position, pairAt) < 8f) e.transform.position += Vector3.forward * 30f;
        foreach (var field in Object.FindObjectsByType<GreeneryField>(FindObjectsSortMode.None)) field.ClearGroundAround(pairAt + Vector3.back * 2f, 4.5f);
        var row = new GameObject("QA fila");
        row.transform.position = Arena.OnGround(pairAt) + Vector3.up * 0.8f;
        Shoot("rangoe_goblins_elite", row, 5.5f, viewFrom: pairAt + Vector3.back * 5f);
        Object.Destroy(row);

        yield return BootTemplateOuting("escolta_bosque", 929, withCompanion: false);
        var merchant = Arena.ForestSiteVisualsForTest.EscortMerchantTransform;
        Player.PlaceAt(WalkableAround(merchant.position, 30f, 200f, null), 0f);
        yield return null;
        Arena.TriggerEscortAmbushForTest();
        yield return WaitGameSeconds(60f, 3f, () => ClosestAmbusher(Arena.EscortAmbushEnemiesForTest, merchant.position, out _) <= 3f);
        // Eye level from open ground, on the nearest ambusher (the merchant stands within a few metres): a top view was all leaves.
        float ambushGap = ClosestAmbusher(Arena.EscortAmbushEnemiesForTest, merchant.position, out var ambusher);
        Debug.Log($"[gallery] nearest ambusher {ambushGap:0.0} m from the merchant");
        if (ambusher) ShootClear("rangoe_emboscada", ambusher.gameObject, 6f);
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

    // ---------- Rank E verbs (brief 121) ----------

    readonly List<Key> held = new List<Key>();
    void KeyDown(Key k) { held.Add(k); InputSystem.QueueStateEvent(Keys, new KeyboardState(held.ToArray())); }
    void KeyUp(Key k) { held.Remove(k); InputSystem.QueueStateEvent(Keys, new KeyboardState(held.ToArray())); }

    Vector3 SiteWorld(int siteIndex)
    {
        var p = Arena.ForestRun.Sites[siteIndex].Position;
        var (wx, wz) = Arena.Cave.CellToWorld(p.X, p.Z);
        return Arena.OnGround(new Vector3(wx, 0f, wz));
    }

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    IEnumerator WaitGameSeconds(float seconds, float timeScale, System.Func<bool> until = null)
    {
        Time.timeScale = timeScale;
        float end = Time.time + seconds;
        float wallEnd = Time.unscaledTime + seconds / timeScale + WaitWallSlackSeconds; // a stopped game clock must not hang the run
        while (Time.time < end && (until == null || !until()))
        {
            if (Time.unscaledTime > wallEnd)
            {
                Debug.LogWarning($"[wait] game clock stalled (timeScale {Time.timeScale}, {end - Time.time:0.0} s left); giving up");
                break;
            }
            yield return null;
        }
        Time.timeScale = 1f;
    }

    // Slow batch frames are capped at maximumDeltaTime, so game time can lag the wall clock; this covers that, not a hang.
    const float WaitWallSlackSeconds = 90f;

    [UnityTest]
    public IEnumerator NestOuting_BreedsWhilePlayerIsNearAndBurningStopsIt()
    {
        yield return BootTemplateOuting("guaridas_lobos", 1101, withCompanion: false);
        var nests = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Nest);
        Assert.GreaterOrEqual(nests.Count, 2);
        int nest = nests[0];
        Assert.IsNotNull(Arena.ForestSiteObjectForTest(nest));
        Assert.AreEqual(0, Arena.NestBroodForTest(nest), "nothing breeds before the party comes near");

        Player.PlaceAt(WalkableAround(SiteWorld(nest), 5f, 9f, null), 0f);
        yield return WaitGameSeconds(ErrandSiteTuning.NestSpawnSeconds + 3f, 4f, () => Arena.NestBroodForTest(nest) > 0);
        Assert.AreEqual(1, Arena.NestBroodForTest(nest), "a nest breeds within NestSpawnSeconds while the player is near");

        Assert.IsTrue(Arena.CompleteForestSiteForTest(nest), "holding E burns the nest");
        Assert.IsTrue(Arena.ForestRun.Sites[nest].Done);
        Assert.IsTrue(Arena.ForestSiteVisualsForTest.IsCharred(nest));
        Assert.IsTrue(Arena.ForestSiteVisualsForTest.FireBurningForTest, "a small fire flares up");
        Arena.KillAllForestEnemiesForTest();
        yield return null;
        yield return WaitGameSeconds(ErrandSiteTuning.NestSpawnSeconds + 3f, 4f);
        Assert.AreEqual(0, Arena.NestBroodForTest(nest), "a burned nest breeds no more");
        Assert.IsFalse(Arena.ForestSiteVisualsForTest.FireBurningForTest, "the fire dies out");
    }

    [UnityTest]
    public IEnumerator BeastOuting_WoundedBeastFleesToLairOneLeavingBlood()
    {
        yield return BootTemplateOuting("bestia_oreja_partida", 1202, withCompanion: false);
        var beast = Arena.BeastForTest;
        Assert.IsNotNull(beast, "the marked beast spawns");
        Assert.AreEqual(EliteKind.Swift, beast.Spec.Elite);
        Assert.IsTrue(beast.Dormant, "it sleeps at its first lair");
        Assert.AreEqual(ErrandSiteTuning.BeastScale, beast.Body.transform.localScale.x, 0.01f);
        var lairs = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Beast);
        lairs.Sort((a, b) => Arena.ForestRun.Sites[a].Order.CompareTo(Arena.ForestRun.Sites[b].Order));
        Assert.AreEqual(3, lairs.Count);
        Assert.Less(Flat(beast.transform.position, SiteWorld(lairs[0])), 2f);

        Player.PlaceAt(WalkableAround(beast.transform.position, 5f, 8f, null), 0f);
        beast.Wake(propagate: false);
        beast.SetHealthForTest(beast.MaxHealth * 0.4f);
        yield return null;
        yield return null;
        Assert.AreEqual(lairs[1], Arena.ForestRun.BeastLair, "below half health it breaks off for lair 1");
        Assert.IsTrue(Arena.ForestRun.Sites[lairs[0]].Done);
        Assert.IsTrue(beast.RunTarget.HasValue);
        Assert.GreaterOrEqual(Arena.ForestSiteVisualsForTest.BloodDropCount, 1, "a blood drop where it broke off");

        var lair1 = SiteWorld(lairs[1]);
        float start = Flat(beast.transform.position, lair1);
        yield return WaitGameSeconds(20f, 2f, () => Flat(beast.transform.position, lair1) < start * 0.5f);
        Assert.Less(Flat(beast.transform.position, lair1), start * 0.5f + 0.01f, "it runs toward lair 1");
        Assert.Greater(Arena.ForestSiteVisualsForTest.BloodDropCount, 1, "drops along the run");
        Assert.IsFalse(Arena.ForestRun.BeastDown);
    }

    [UnityTest]
    public IEnumerator RaidOuting_WokenCampSendsRunnerAndTheHornBringsHelp()
    {
        yield return BootTemplateOuting("contrabandistas_cuerno", 1303, withCompanion: false);
        int horn = Arena.ForestRun.HornSite;
        Assert.GreaterOrEqual(horn, 0, "the camp has an alarm horn");
        Assert.IsNotNull(Arena.ForestSiteObjectForTest(horn));
        Player.PlaceAt(WalkableAround(SiteWorld(horn), 30f, 400f, null), 0f);
        yield return null;

        Arena.WakeRaidCampForTest();
        yield return WaitGameSeconds(ErrandSiteTuning.RaidAlarmDelay + 1f, 1f, () => Arena.RaidRunnerForTest);
        var runner = Arena.RaidRunnerForTest;
        Assert.IsNotNull(runner, "a sentinel runs for the horn");
        var hornAt = SiteWorld(horn);
        float startDist = Flat(runner.transform.position, hornAt);
        var startPos = runner.transform.position;
        yield return WaitGameSeconds(30f, 3f, () => Arena.ForestRun.HornBlown);
        Assert.IsTrue(Arena.ForestRun.HornBlown, $"the runner reaches the horn and blows it (runner state={runner.State} dormant={runner.Dormant} "
            + $"alive={runner.Alive} run={runner.RunTarget} start={startDist:0.0} m now={Flat(runner.transform.position, hornAt):0.0} m moved={Flat(runner.transform.position, startPos):0.0} m)");
        Assert.AreEqual(ErrandSiteTuning.RaidReinforcements, Arena.RaidReinforcementsForTest.Count);
        foreach (var e in Arena.RaidReinforcementsForTest)
            Assert.IsTrue(e && e.Alive && !e.Dormant && e.Spec.Duelist != null, "reinforcements arrive awake, bandits like the camp");
    }

    [UnityTest]
    public IEnumerator RaidOuting_RunnerReachesTheHornOnManyMaps()
    {
        var log = new System.Text.StringBuilder();
        int slow = 0;
        foreach (var (template, seed) in new[] { ("contrabandistas_cuerno", 1301), ("contrabandistas_cuerno", 1302), ("contrabandistas_cuerno", 1304),
            ("contrabandistas_cuerno", 1305), ("contrabandistas_cuerno", 1306), ("contrabandistas_cuerno", 1307), ("contrabandistas_cuerno", 1308),
            ("despensa_duendes", 1301), ("despensa_duendes", 1302), ("despensa_duendes", 1303), ("despensa_duendes", 1304), ("despensa_duendes", 1305) })
        {
            yield return BootTemplateOuting(template, seed, withCompanion: false);
            int horn = Arena.ForestRun.HornSite;
            Player.PlaceAt(WalkableAround(SiteWorld(horn), 30f, 400f, null), 0f);
            yield return null;
            Arena.WakeRaidCampForTest();
            yield return WaitGameSeconds(ErrandSiteTuning.RaidAlarmDelay + 1f, 1f, () => Arena.RaidRunnerForTest);
            var runner = Arena.RaidRunnerForTest;
            if (!runner) { log.Append($"{template}/{seed}: no runner; "); slow++; continue; }
            float start = Flat(runner.transform.position, SiteWorld(horn));
            float t0 = Time.time;
            yield return WaitGameSeconds(ErrandRaidRunnerLimit, 3f, () => Arena.ForestRun.HornBlown);
            float took = Time.time - t0;
            if (!Arena.ForestRun.HornBlown) slow++;
            log.Append($"{template}/{seed}: {start:0.0} m in {took:0.0} s{(Arena.ForestRun.HornBlown ? "" : $" STUCK at {Flat(runner.transform.position, SiteWorld(horn)):0.0} m")}; ");
        }
        Debug.Log("[raid sweep] " + log);
        Assert.AreEqual(0, slow, log.ToString());
    }

    // A camp runner covers its few metres well inside this; the old corner snag left some standing for good.
    const float ErrandRaidRunnerLimit = 15f;

    [UnityTest]
    public IEnumerator RaidOuting_SabotagedHornBringsNoHelp()
    {
        yield return BootTemplateOuting("contrabandistas_cuerno", 1313, withCompanion: false);
        int horn = Arena.ForestRun.HornSite;
        Player.PlaceAt(WalkableAround(SiteWorld(horn), 30f, 400f, null), 0f);
        Assert.IsTrue(Arena.CompleteForestSiteForTest(horn), "holding E breaks the horn");
        Assert.IsTrue(Arena.ForestRun.HornSabotaged);

        Arena.WakeRaidCampForTest();
        yield return WaitGameSeconds(ErrandSiteTuning.RaidAlarmDelay + 10f, 3f);
        Assert.IsFalse(Arena.ForestRun.HornBlown);
        Assert.AreEqual(0, Arena.RaidReinforcementsForTest.Count, "no help comes");

        var piles = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Raid).FindAll(i => i != horn);
        foreach (int i in piles) Assert.IsTrue(Arena.CompleteForestSiteForTest(i), "burning a pile");
        Assert.IsTrue(Arena.ForestSiteVisualsForTest.IsCharred(piles[0]));
        Arena.KillAllForestEnemiesForTest();
        yield return null;
        Assert.AreEqual(ErrandResult.Completed, Arena.ReturnFromForestForTest().Result);
    }

    [UnityTest]
    public IEnumerator CargoOuting_LiftingSlowsThePlayerAndThreeHitsBreakIt()
    {
        yield return BootTemplateOuting("remedio_a_tiempo", 1404, withCompanion: false);
        var cargo = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Cargo);
        cargo.Sort((a, b) => Arena.ForestRun.Sites[a].Order.CompareTo(Arena.ForestRun.Sites[b].Order));
        Assert.AreEqual(2, cargo.Count);
        var crate = Arena.ForestSiteVisualsForTest.CargoCrate;
        Assert.IsNotNull(crate, "the crate waits at the pickup");
        ArenaEnemy foe = null;
        foreach (var e in Arena.Enemies) if (e && !e.Ally) { foe = e; break; }
        Assert.IsNotNull(foe);
        Arena.KillAllForestEnemiesForTest();
        yield return null;

        // The player starts at the entrance looking down its longest free line: walk it with empty arms, then with the crate.
        var start = Player.transform.position;
        float yaw = Player.Yaw;
        float Walk()
        {
            return Flat(Player.transform.position, start);
        }
        KeyDown(Key.W);
        yield return WaitGameSeconds(0.8f, 1f);
        KeyUp(Key.W);
        float free = Walk();
        yield return WaitGameSeconds(0.5f, 1f);

        Player.PlaceAt(start, yaw);
        Assert.IsTrue(Arena.CompleteForestSiteForTest(cargo[0]), "holding E lifts the crate");
        Assert.IsTrue(Arena.CarryingCargo);
        yield return null;
        start = Player.transform.position;
        KeyDown(Key.W);
        yield return WaitGameSeconds(0.8f, 1f);
        KeyUp(Key.W);
        float loaded = Walk();
        Assert.Greater(free, 1f, "the free walk moved");
        Assert.AreEqual(ErrandSiteTuning.CargoSpeedFactor, loaded / free, 0.12f, "carrying slows the walk");
        Assert.Less(Flat(crate.position, Player.transform.position), 1.5f, "the crate travels in front of the player");

        for (int i = 0; i < ErrandRunTuning.CargoMaxHits; i++) Player.StruckForTest(foe, 1f);
        yield return null;
        Assert.IsTrue(Arena.ForestRun.CargoBroken, "three blows break the crate");
        Assert.IsFalse(Arena.CarryingCargo);
        Assert.IsFalse(Arena.ForestRun.DeliverCargo());
        Assert.AreNotEqual(ErrandResult.Completed, Arena.ReturnFromForestForTest().Result);
    }

    // Gallery for the author: the rank E verb sites, saved to Juego/Logs/rangoe_verbo_*.png.
    [UnityTest]
    public IEnumerator Gallery_RankEVerbs()
    {
        // Wolf den, burned.
        yield return BootTemplateOuting("guaridas_lobos", 1501, withCompanion: false);
        int den = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Nest)[0];
        var denObj = Arena.ForestSiteObjectForTest(den);
        Player.transform.position += Vector3.right * 40f;
        yield return null;
        ShootClear("rangoe_verbo_nido_lobo", denObj, 5f);
        Arena.CompleteForestSiteForTest(den);
        for (int i = 0; i < 20; i++) yield return null;
        ShootClear("rangoe_verbo_nido_lobo_quemado", denObj, 5f);

        // Slime pool.
        yield return BootTemplateOuting("charcos_limos", 1502, withCompanion: false);
        var pool = Arena.ForestSiteObjectForTest(SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Nest)[0]);
        Player.transform.position += Vector3.right * 40f;
        yield return null;
        ShootClear("rangoe_verbo_nido_limo", pool, 5f);

        // The beast asleep at its lair, then the blood trail of its flight.
        yield return BootTemplateOuting("bestia_oreja_partida", 1503, withCompanion: false);
        var beast = Arena.BeastForTest;
        Player.PlaceAt(WalkableAround(beast.transform.position, 25f, 60f, null), 0f);
        yield return null;
        ShootClear("rangoe_verbo_bestia_guarida", Arena.ForestSiteObjectForTest(Arena.ForestRun.BeastLair), 6f);
        beast.Wake(propagate: false);
        beast.SetHealthForTest(beast.MaxHealth * 0.4f);
        yield return WaitGameSeconds(6f, 1f);
        var visuals = Arena.ForestSiteVisualsForTest;
        var drop = visuals.BloodDropForTest(visuals.BloodDropCount / 2);
        if (drop) ShootClear("rangoe_verbo_rastro_sangre", drop, 4f);

        // Raid: horn and supply pile, before and after.
        yield return BootTemplateOuting("contrabandistas_cuerno", 1504, withCompanion: false);
        int horn = Arena.ForestRun.HornSite;
        int pile = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Raid).Find(i => i != horn);
        var hornObj = Arena.ForestSiteObjectForTest(horn);
        var pileObj = Arena.ForestSiteObjectForTest(pile);
        Player.transform.position += Vector3.right * 40f;
        yield return null;
        ShootClear("rangoe_verbo_cuerno", hornObj, 5f);
        ShootClear("rangoe_verbo_pertrechos", pileObj, 4f);
        Arena.CompleteForestSiteForTest(pile);
        Arena.CompleteForestSiteForTest(horn);
        for (int i = 0; i < 20; i++) yield return null;
        ShootClear("rangoe_verbo_pertrechos_quemados", pileObj, 4f);
        ShootClear("rangoe_verbo_cuerno_roto", hornObj, 5f);

        // Cargo: the crate on the ground, its drop-off, then carried.
        yield return BootTemplateOuting("torta_de_bodas", 1505, withCompanion: false);
        var cargo = SiteIndicesOfKind(Arena.ForestRun, ErrandGoalKind.Cargo);
        cargo.Sort((a, b) => Arena.ForestRun.Sites[a].Order.CompareTo(Arena.ForestRun.Sites[b].Order));
        var crate = Arena.ForestSiteVisualsForTest.CargoCrate.gameObject;
        var playerHome = Player.transform.position;
        Player.transform.position += Vector3.right * 40f;
        yield return null;
        ShootClear("rangoe_verbo_carga_suelo", crate, 3f);
        ShootClear("rangoe_verbo_carga_destino", Arena.ForestSiteObjectForTest(cargo[1]), 5f);
        Player.PlaceAt(playerHome, Player.Yaw);
        Arena.CompleteForestSiteForTest(cargo[0]);
        for (int i = 0; i < 5; i++) yield return null;
        Shoot("rangoe_verbo_carga_llevada", Player.gameObject, 4f);
    }

    // Like Shoot, but walks round the target for a camera spot on open ground with a clear line of sight (forest
    // trees, palisades and tents otherwise hide sites placed in thick woods).
    void ShootClear(string name, GameObject target, float distance = 5f)
    {
        var look = target.transform.position;
        Vector3? best = null;
        float[] clearances = { 3f, 1.5f, 0f }; // out from under the canopies first, then open ground, then any walkable cell
        for (int pass = 0; pass < clearances.Length && !best.HasValue; pass++)
        for (float d = distance; d >= 2.5f && !best.HasValue; d -= 1f)
            for (int a = 0; a < 16 && !best.HasValue; a++)
            {
                float ang = (210f + a * 22.5f) * Mathf.Deg2Rad;
                var from = look + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * d;
                if (!OpenGround(from, clearances[pass]) || !Arena.HasClearSight(from, look)) continue;
                if (Physics.Linecast(from + Vector3.up * 1.5f, look + Vector3.up * 0.5f, out var hit) && !hit.transform.IsChildOf(target.transform)) continue;
                best = from;
            }
        var spot = best ?? look + new Vector3(0.6f, 0f, -1f).normalized * distance;
        foreach (var field in Object.FindObjectsByType<GreeneryField>(FindObjectsSortMode.None)) field.ClearGroundAround(Vector3.Lerp(spot, look, 0.5f), Flat(spot, look) * 0.5f + 0.5f);
        Shoot(name, target, Flat(spot, look), viewFrom: spot);
    }

    // Walkable here and all round within `clearance`, so a wide trunk next to the camera cannot fill the frame.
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
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "..", "Logs", name + ".png"), image.EncodeToPNG());
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(image);
        Object.Destroy(cam.gameObject);
    }
}
