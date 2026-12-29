using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Scene integration and interaction loop for Herd, Free, Repair, Track, Defend, Escort, and Investigate errand sites.
public sealed partial class ArenaBootstrap
{
    const string SiteBarId = "player.site";
    const string DefendHpBarId = "forest.defend.hp";
    const string EscortHpBarId = "forest.escort.hp";
    static string NeedRepairMaterialLine => Loc.T("Necesitas un tronco de madera para reparar este tramo", "You need a log of wood to repair this section");
    static string AlertFreeLine => Loc.T("En alerta: no puedes liberar", "In combat: cannot free captive");
    static string AlertRepairLine => Loc.T("En alerta: no puedes reparar", "In combat: cannot repair");
    static string AlertTrackLine => Loc.T("En alerta: no puedes examinar", "In combat: cannot inspect");
    static string AlertDefendLine => Loc.T("En alerta: no puedes iniciar la defensa", "In combat: cannot start defence");
    static string AlertInvestigateLine => Loc.T("En alerta: no puedes investigar", "In combat: cannot investigate");
    const string SheepLostLine = "¡Los lobos mataron una oveja!";

    public static void LoadOutingForTest(string title) => SceneSwitch.Load(SceneName, Boot, title, "Preparando el encargo…");

    public bool IsInteractingWithSite => activeSiteIndex >= 0;
    public float SiteHoldProgress => activeSiteIndex >= 0 && siteHoldDuration > 0f ? Mathf.Clamp01(siteHoldTime / siteHoldDuration) : 0f;
    public float SiteHoldRemainingSeconds => activeSiteIndex >= 0 ? Mathf.Max(0f, siteHoldDuration - siteHoldTime) : 0f;
    public ErrandSiteVisuals ForestSiteVisualsForTest => forestSiteVisuals;

    public bool IsDefendStarted => defendStarted;
    public bool IsDefendLost => defendLost;
    public float DefendHealth => defendPointHealth;
    public int DefendSpawnedWaveCount => defendSpawnedWaves;
    public float EscortHealth => escortHealth;
    public float EscortMaxHealth => ErrandRunRules.HasRankTwists(ForestRun?.Errand) ? ErrandSiteTuning.EscortHealthRankE : ErrandSiteTuning.EscortHealth;
    public bool IsEscortArrived => escortArrived;
    public bool IsInvestigateAccuseOpen => investigateAccuseOpen;
    public IReadOnlyList<string> InvestigateClueLog => investigateClueLog;

    ErrandSiteVisuals forestSiteVisuals;
    int activeSiteIndex = -1;
    Vector3 siteHoldStartPos;
    float siteHoldTime;
    float siteHoldDuration;
    bool siteNeedsRelease;
    int pennedSheepVisualCount;

    // Defend runtime state
    bool defendStarted;
    bool defendLost;
    int defendSiteIndex = -1;
    Vector3 defendSiteWorld;
    float defendPointHealth = ErrandSiteTuning.DefendPointHealth;
    int defendSpawnedWaves;
    int defendTotalWaves;
    float defendNextWaveAt;
    readonly List<List<ArenaEnemy>> defendPendingWaves = new List<List<ArenaEnemy>>();

    // Escort runtime state
    float escortHealth = ErrandSiteTuning.EscortHealth;
    bool escortLost;
    bool escortArrived;
    readonly List<ArenaEnemy> escortAmbushEnemies = new List<ArenaEnemy>();

    // Herd runtime state (rank E): seconds a wolf has been biting each herd site's sheep
    readonly Dictionary<int, float> sheepBiteTimers = new Dictionary<int, float>();

    // Investigate runtime state
    readonly List<string> investigateClueLog = new List<string>();
    bool investigateAccuseOpen;
    bool investigateInputBefore = true;

    void ClearErrandSitesState()
    {
        forestSiteVisuals = null;
        activeSiteIndex = -1;
        siteHoldTime = 0f;
        siteHoldDuration = 0f;
        siteNeedsRelease = false;
        pennedSheepVisualCount = 0;

        defendStarted = false;
        defendLost = false;
        defendSiteIndex = -1;
        defendSiteWorld = Vector3.zero;
        defendPointHealth = ErrandSiteTuning.DefendPointHealth;
        defendSpawnedWaves = 0;
        defendTotalWaves = 0;
        defendNextWaveAt = 0f;
        defendPendingWaves.Clear();

        escortHealth = ErrandSiteTuning.EscortHealth;
        escortLost = false;
        escortArrived = false;
        escortAmbushEnemies.Clear();
        sheepBiteTimers.Clear();

        investigateClueLog.Clear();
        investigateAccuseOpen = false;
        investigateInputBefore = true;
        ClearRankEVerbsState();
    }

    void InitErrandSites()
    {
        forestSiteVisuals = forestRoot ? forestRoot.GetComponentInChildren<ErrandSiteVisuals>(true) : null;
        pennedSheepVisualCount = 0;
        if (forestSiteVisuals != null)
        {
            forestSiteVisuals.BindRuntime(Player ? Player.transform : null, forestEntranceWorld, OnSheepPennedFromScene);
            if (forestSiteVisuals.HasEscort)
            {
                escortHealth = EscortMaxHealth;
                escortLost = false;
                escortArrived = false;
                forestSiteVisuals.BindEscortCallbacks(HasEnemyNearEscort, OnEscortMidpointAmbush, OnEscortArrivedFromScene);
            }
        }

        if (ForestRun?.Errand?.Goals != null && ForestRun?.Sites != null)
        {
            for (int g = 0; g < ForestRun.Errand.Goals.Count; g++)
            {
                var goal = ForestRun.Errand.Goals[g];
                if (goal != null && goal.Kind == ErrandGoalKind.Defend)
                {
                    defendTotalWaves = goal.Count;
                    defendPointHealth = ErrandSiteTuning.DefendPointHealth;
                    for (int s = 0; s < ForestRun.Sites.Count; s++)
                    {
                        if (ForestRun.Sites[s].Kind == ErrandGoalKind.Defend)
                        {
                            defendSiteIndex = s;
                            var (wx, wz) = Cave.CellToWorld(ForestRun.Sites[s].Position.X, ForestRun.Sites[s].Position.Z);
                            defendSiteWorld = OnGround(wx, wz);
                            break;
                        }
                    }
                    break;
                }
            }
        }
        InitRankEVerbs();
    }

    Vector3 OnSheepPennedFromScene(int siteIndex)
    {
        Vector3 spot = forestSiteVisuals != null
            ? forestSiteVisuals.CorralSpotForSlot(pennedSheepVisualCount)
            : Vector3.zero;
        if (ForestRun != null && ForestRun.PenSheep(siteIndex))
        {
            pennedSheepVisualCount++;
            GameAudio.Play(Snd.Pickup);
            Note("Oveja en el corral");
            if (forestSiteVisuals != null)
                Floating(forestSiteVisuals.PenWorldCenter + Vector3.up * 0.9f, Loc.T("¡Al corral!", "Into the pen!"), ForestGameTuning.PickupBarColor);
        }
        return spot;
    }

    bool IsSiteInteractable(int siteIndex)
    {
        if (ForestRun?.Sites == null || siteIndex < 0 || siteIndex >= ForestRun.Sites.Count) return false;
        var site = ForestRun.Sites[siteIndex];
        if (site.Done) return false;
        return site.Kind switch
        {
            ErrandGoalKind.Free => true,
            ErrandGoalKind.Repair => true,
            ErrandGoalKind.Track => site.Order == ForestRun.NextClue,
            ErrandGoalKind.Defend => !defendStarted && !defendLost,
            ErrandGoalKind.Investigate => true,
            ErrandGoalKind.Nest => true,
            ErrandGoalKind.Raid => site.Order == ErrandRunTuning.RaidPileOrder || (!ForestRun.HornSabotaged && !ForestRun.HornBlown),
            ErrandGoalKind.Cargo => site.Order == 0 && !ForestRun.CargoCarrying && !ForestRun.CargoFailed && !ForestRun.CargoDelivered,
            _ => false,
        };
    }

    // Where a site is now: its cell, except the cargo crate, which moves with whoever carried it.
    Vector3 ForestSiteFlatWorld(int siteIndex)
    {
        var site = ForestRun.Sites[siteIndex];
        if (site.Kind == ErrandGoalKind.Cargo && site.Order == 0 && forestSiteVisuals && forestSiteVisuals.CargoCrate)
            return forestSiteVisuals.CargoCrate.position;
        var (wx, wz) = Cave.CellToWorld(site.Position.X, site.Position.Z);
        return new Vector3(wx, 0f, wz);
    }

    // Burning, breaking the horn and lifting the crate go on in a fight; a blow still cancels the hold (OnPlayerStruck).
    static bool HoldAllowedInAlert(ErrandGoalKind kind) => kind is ErrandGoalKind.Nest or ErrandGoalKind.Raid or ErrandGoalKind.Cargo;

    int NearestForestSite(out float bestDist)
    {
        bestDist = ForestGameTuning.PickupInteractRange;
        if (ForestRun?.Sites == null || Cave == null || !Player) return -1;
        int best = -1;
        Vector3 p = Player.transform.position;
        var sites = ForestRun.Sites;
        for (int i = 0; i < sites.Count; i++)
        {
            if (!IsSiteInteractable(i)) continue;
            float d = FlatDistance(p, ForestSiteFlatWorld(i));
            if (d <= bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        return best;
    }

    void NearestForestInteractable(out int pickupIndex, out int siteIndex)
    {
        pickupIndex = NearestForestPickup();
        siteIndex = NearestForestSite(out float siteDist);
        if (pickupIndex < 0 || siteIndex < 0 || !Player || Cave == null) return;

        var pk = ForestRun.Pickups[pickupIndex];
        var (px, pz) = Cave.CellToWorld(pk.Position.X, pk.Position.Z);
        float pickupDist = FlatDistance(Player.transform.position, new Vector3(px, 0f, pz));
        if (pickupDist <= siteDist) siteIndex = -1;
        else pickupIndex = -1;
    }

    void UpdateForestSiteHold(Keyboard k, int nearSite)
    {
        if (!k.eKey.isPressed)
        {
            if (activeSiteIndex >= 0) CancelForestSiteHold();
            return;
        }
        if (siteNeedsRelease) return;
        if (Player.Current != ArenaPlayer.Action.Idle || Player.Cast != null)
        {
            CancelForestSiteHold(requireRelease: true);
            return;
        }

        int heldOrNear = activeSiteIndex >= 0 ? activeSiteIndex : nearSite;
        if (InForestCombatAlert && !(heldOrNear >= 0 && HoldAllowedInAlert(ForestRun.Sites[heldOrNear].Kind)))
        {
            int idx = heldOrNear;
            CancelForestSiteHold(requireRelease: true);
            if (idx >= 0 && idx < ForestRun.Sites.Count)
            {
                string line = AlertLineForSite(ForestRun.Sites[idx].Kind);
                Note(line);
                Floating(Player.transform.position + Player.Forward * 1.1f + Vector3.up * 0.4f, line, UiTheme.WarningColor);
            }
            return;
        }

        if (activeSiteIndex < 0)
        {
            if (nearSite < 0) return;
            var cand = ForestRun.Sites[nearSite];
            if (cand.Kind == ErrandGoalKind.Repair && !ForestRun.CanRepair(nearSite))
            {
                if (k.eKey.wasPressedThisFrame)
                {
                    Note(NeedRepairMaterialLine);
                    Floating(Player.transform.position + Player.Forward * 1.1f + Vector3.up * 0.4f, NeedRepairMaterialLine, UiTheme.WarningColor);
                }
                siteNeedsRelease = true;
                return;
            }

            activeSiteIndex = nearSite;
            siteHoldStartPos = Player.transform.position;
            siteHoldTime = 0f;
            siteHoldDuration = HoldSecondsForSite(cand);
        }

        if (!IsSiteInteractable(activeSiteIndex))
        {
            CancelForestSiteHold();
            return;
        }

        var site = ForestRun.Sites[activeSiteIndex];
        if (site.Kind == ErrandGoalKind.Repair && !ForestRun.CanRepair(activeSiteIndex))
        {
            CancelForestSiteHold(requireRelease: true);
            Note(NeedRepairMaterialLine);
            return;
        }

        if (FlatDistance(Player.transform.position, siteHoldStartPos) > ForestGameTuning.PickupCancelMoveDistance
            || FlatDistance(Player.transform.position, ForestSiteFlatWorld(activeSiteIndex)) > ForestGameTuning.PickupInteractRange)
        {
            CancelForestSiteHold(requireRelease: true);
            return;
        }

        siteHoldTime += Time.deltaTime;
        if (siteHoldTime >= siteHoldDuration)
            CompleteForestSite(activeSiteIndex);
    }

    public void CancelForestSiteHold(bool requireRelease = false)
    {
        activeSiteIndex = -1;
        siteHoldTime = 0f;
        siteHoldDuration = 0f;
        if (requireRelease) siteNeedsRelease = true;
    }

    bool CompleteForestSite(int siteIndex)
    {
        if (!InForestOuting || ForestRun?.Sites == null || Cave == null) return false;
        if (siteIndex < 0 || siteIndex >= ForestRun.Sites.Count) return false;
        var site = ForestRun.Sites[siteIndex];
        var (wx, wz) = Cave.CellToWorld(site.Position.X, site.Position.Z);
        Vector3 siteWorld = OnGround(wx, wz);

        switch (site.Kind)
        {
            case ErrandGoalKind.Free:
            {
                if (!ForestRun.Free(siteIndex)) return false;
                GameAudio.Play(Snd.Pickup);
                string thanks = forestSiteVisuals != null
                    ? forestSiteVisuals.ReleaseCaptive(siteIndex)
                    : ErrandSiteTuning.FreeThankLines[0];
                Floating(siteWorld + Vector3.up * 1.1f, Loc.T("¡Libre!", "Free!"), ErrandSiteTuning.FreeBarColor);
                Note(thanks);
                CancelForestSiteHold(requireRelease: true);
                return true;
            }
            case ErrandGoalKind.Repair:
            {
                if (!ForestRun.Repair(siteIndex)) return false;
                GameAudio.Play(Snd.WoodChop);
                forestSiteVisuals?.ApplyRepairVisual(siteIndex);
                Floating(siteWorld + Vector3.up * 0.9f, Loc.T("Tramo reparado", "Section repaired"), ErrandSiteTuning.RepairBarColor);
                CancelForestSiteHold(requireRelease: true);
                return true;
            }
            case ErrandGoalKind.Track:
            {
                if (!ForestRun.Find(siteIndex)) return false;
                GameAudio.Play(Snd.Pickup);
                forestSiteVisuals?.RefreshTrackVisibility();

                int nextOrder = ForestRun.NextClue;
                if (nextOrder >= 0 && TryGetTrackSiteWorld(nextOrder, out Vector3 nextWorld))
                {
                    Vector3 refPos = Player ? Player.transform.position : siteWorld;
                    string way = WayTo(nextWorld) ?? CompassWordSpanish(nextWorld - refPos); // nothing on screen shows the north
                    Note(Loc.T($"El rastro sigue: {way}", $"The trail goes on: {way}"));
                    Floating(siteWorld + Vector3.up * 0.7f, way, ErrandSiteTuning.TrackBarColor);
                }
                else
                {
                    Note("La guarida está cerca");
                    Floating(siteWorld + Vector3.up * 0.7f, "La guarida está cerca", ErrandSiteTuning.TrackBarColor);
                }
                CancelForestSiteHold(requireRelease: true);
                return true;
            }
            case ErrandGoalKind.Defend:
            {
                if (defendStarted || defendLost) return false;
                StartForestDefense(siteIndex, siteWorld);
                CancelForestSiteHold(requireRelease: true);
                return true;
            }
            case ErrandGoalKind.Escort:
            {
                if (escortLost || escortArrived) return false;
                forestSiteVisuals?.CompleteEscortForTest();
                OnEscortArrivedFromScene();
                CancelForestSiteHold(requireRelease: true);
                return escortArrived;
            }
            case ErrandGoalKind.Investigate:
            {
                string clue = ForestRun.Examine(siteIndex);
                if (clue == null) return false;
                GameAudio.Play(Snd.Pickup);
                forestSiteVisuals?.ApplyInvestigateVisual(siteIndex);
                if (!string.IsNullOrWhiteSpace(clue))
                {
                    investigateClueLog.Add(clue);
                    Note(clue);
                }
                Floating(siteWorld + Vector3.up * 0.8f, "Pista anotada", ErrandSiteTuning.InvestigateBarColor);
                CancelForestSiteHold(requireRelease: true);
                if (ForestRun.AllCluesExamined() && !ForestRun.HasAccused && ForestRun.Errand?.Suspects != null && ForestRun.Errand.Suspects.Count > 0)
                    OpenInvestigateAccusePanel();
                return true;
            }
            case ErrandGoalKind.Nest:
            case ErrandGoalKind.Raid:
            case ErrandGoalKind.Cargo:
            {
                bool ok = CompleteRankESite(siteIndex, siteWorld);
                CancelForestSiteHold(requireRelease: true);
                return ok;
            }
            default:
                return false;
        }
    }

    // ---------- Defend wave defense runtime ----------

    void StartForestDefense(int siteIndex, Vector3 siteWorld)
    {
        defendStarted = true;
        defendLost = false;
        defendSiteIndex = siteIndex;
        defendSiteWorld = siteWorld;
        defendPointHealth = ErrandSiteTuning.DefendPointHealth;
        defendSpawnedWaves = 0;
        GameAudio.Play(Snd.Pickup);
        SpawnNextDefendWave();
        Floating(siteWorld + Vector3.up * 1.4f, Loc.T("¡Defensa iniciada!", "Defence begun!"), ErrandSiteTuning.DefendBarColor);
    }

    void SpawnNextDefendWave()
    {
        if (defendLost || Cave == null || ForestRun?.Errand == null || defendSpawnedWaves >= defendTotalWaves) return;

        int waveNum = defendSpawnedWaves + 1;
        int waveSeed = unchecked((ActiveOuting?.Seed ?? 1) + waveNum * 7919);
        var specs = ErrandEncounters.Specs(ForestRun.Errand, waveSeed);
        var patrolSpecs = new List<EnemySpec>();
        for (int i = 0; i < specs.Count; i++)
            if (specs[i].Spot == ErrandSpot.Patrol)
                patrolSpecs.Add(specs[i].Spec);
        if (waveNum == defendTotalWaves && ErrandEncounters.DefendFinalWaveElite(ForestRun.Errand, waveSeed) is EnemySpec finalElite)
            patrolSpecs.Add(finalElite);

        if (patrolSpecs.Count == 0)
        {
            defendSpawnedWaves++;
            ForestRun.WaveCleared(); // an empty wave counts as beaten, or the defence could never finish
            defendNextWaveAt = Time.time + ErrandSiteTuning.DefendWaveGapSeconds;
            return;
        }

        var site = ForestRun.Sites[defendSiteIndex];
        var flow = new CaveFlow(Cave, site.Position.X, site.Position.Z, Cave.Width * Cave.Height);
        var fireCells = CollectForestFireCells();
        var hiddenCandidates = new List<Vector3>();
        var farCandidates = new List<Vector3>();
        var fallbackCells = new List<(Vector3 Pos, float Dist)>();
        float minDist = ErrandSiteTuning.DefendMinWaveSpawnDistance;

        for (int z = 0; z < Cave.Height; z++)
            for (int x = 0; x < Cave.Width; x++)
            {
                if (!Cave.Walkable(x, z) || fireCells.Contains((x, z))) continue;
                if (flow.DistanceAt(x, z) < 0) continue;
                var (wx, wz) = Cave.CellToWorld(x, z);
                var p = OnGround(wx, wz);
                float d = FlatDistance(p, defendSiteWorld);
                if (d >= minDist)
                {
                    farCandidates.Add(p);
                    if (IsOutOfPlayerView(p)) hiddenCandidates.Add(p);
                }
                else if (d >= 4f)
                {
                    fallbackCells.Add((p, d));
                }
            }

        var rng = new System.Random(waveSeed ^ 0x4D3F);
        List<Vector3> primaryPool;
        if (hiddenCandidates.Count > 0)
        {
            Shuffle(hiddenCandidates, rng);
            Shuffle(farCandidates, rng);
            primaryPool = hiddenCandidates;
            for (int i = 0; i < farCandidates.Count; i++)
                if (!primaryPool.Contains(farCandidates[i])) primaryPool.Add(farCandidates[i]);
        }
        else if (farCandidates.Count > 0)
        {
            Shuffle(farCandidates, rng);
            primaryPool = farCandidates;
        }
        else
        {
            fallbackCells.Sort((a, b) => b.Dist.CompareTo(a.Dist));
            primaryPool = new List<Vector3>(fallbackCells.Count);
            for (int i = 0; i < fallbackCells.Count; i++) primaryPool.Add(fallbackCells[i].Pos);
        }

        var used = new List<Vector3>();
        var waveList = new List<ArenaEnemy>(patrolSpecs.Count);
        for (int i = 0; i < patrolSpecs.Count; i++)
        {
            var pos = PickForestEnemySpot(primaryPool, used) ?? Clamp(defendSiteWorld + new Vector3(4f, 0f, 4f), 0.6f);
            used.Add(pos);
            var toSite = defendSiteWorld - pos;
            float yaw = toSite.sqrMagnitude > 0.01f ? Mathf.Atan2(toSite.x, toSite.z) * Mathf.Rad2Deg : 0f;
            var enemy = Spawn(patrolSpecs[i], pos, yaw: yaw);
            var cell = Cave.WorldToCell(pos.x, pos.z);
            enemy.SetDormant(Cave.ChamberAt(cell.X, cell.Z));
            enemy.ReceiveAlarm(defendSiteWorld, immediateAlert: false, fromPlayer: false);
            waveList.Add(enemy);
            ForestSpawnedEnemyCount++;
        }

        defendPendingWaves.Add(waveList);
        defendSpawnedWaves++;
        defendNextWaveAt = Time.time + ErrandSiteTuning.DefendWaveGapSeconds;
        Note($"Oleada {waveNum}/{defendTotalWaves} en camino");
    }

    bool IsOutOfPlayerView(Vector3 worldPos)
    {
        if (!Player) return true;
        Vector3 pPos = Player.transform.position;
        Vector3 delta = worldPos - pPos;
        delta.y = 0f;
        if (delta.sqrMagnitude < 1f) return false;
        float dot = Vector3.Dot(Player.Forward, delta.normalized);
        if (dot <= 0.1f) return true;
        return !HasClearSight(pPos, worldPos);
    }

    void UpdateForestDefend()
    {
        if (!defendStarted || defendLost || ForestRun == null) return;

        // Check completed waves and apply damage from enemies hugging the gate unguarded.
        int attackers = 0;
        for (int w = defendPendingWaves.Count - 1; w >= 0; w--)
        {
            var wave = defendPendingWaves[w];
            bool anyAlive = false;
            for (int i = 0; i < wave.Count; i++)
            {
                var e = wave[i];
                if (!e || !e.Alive) continue;
                anyAlive = true;

                if (e.Dormant && e.AlertLevel < SenseTuning.AlarmSuspicion)
                    e.ReceiveAlarm(defendSiteWorld, immediateAlert: false, fromPlayer: false);

                if (FlatDistance(e.transform.position, defendSiteWorld) <= ErrandSiteTuning.DefendDamageRadius)
                {
                    bool playerGuarding = Player && Player.Alive
                        && FlatDistance(e.transform.position, Player.transform.position) <= ErrandSiteTuning.DefendPlayerGuardRadius;
                    if (!playerGuarding) attackers++;
                }
            }

            if (!anyAlive)
            {
                defendPendingWaves.RemoveAt(w);
                if (ForestRun.WaveCleared())
                {
                    int cleared = defendTotalWaves - ForestRun.WavesLeft;
                    Note(ForestRun.WavesLeft > 0
                        ? $"Oleada superada ({cleared}/{defendTotalWaves})"
                        : "¡Defensa completada!");
                }
            }
        }

        if (attackers > 0 && ForestRun.WavesLeft > 0)
        {
            defendPointHealth = Mathf.Max(0f, defendPointHealth - attackers * ErrandSiteTuning.DefendDamagePerSecond * Time.deltaTime);
            forestSiteVisuals?.SetDefendHealthRatio(defendSiteIndex, defendPointHealth / ErrandSiteTuning.DefendPointHealth);

            if (defendPointHealth <= 0f)
            {
                defendLost = true;
                Note("¡Han destruido el portón! Defensa perdida");
                Floating(defendSiteWorld + Vector3.up * 1.4f, Loc.T("¡Portón caído!", "Gate down!"), UiTheme.WarningColor);
                return;
            }
        }

        if (ForestRun.WavesLeft > 0 && defendSpawnedWaves < defendTotalWaves)
        {
            if (defendPendingWaves.Count == 0 || Time.time >= defendNextWaveAt)
                SpawnNextDefendWave();
        }
    }

    // ---------- Escort runtime ----------

    bool HasEnemyNearEscort(Vector3 merchantPos)
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (e && e.Alive && !e.Ally && (!e.Spec.IsPrey || e.IsHostilePrey) && FlatDistance(e.transform.position, merchantPos) <= ErrandSiteTuning.EscortEnemyPauseRadius)
                return true;
        }
        return false;
    }

    void OnEscortMidpointAmbush(Vector3 merchantPos)
    {
        if (escortLost || escortArrived || Cave == null || ForestRun?.Errand == null) return;
        int ambushSeed = unchecked((ActiveOuting?.Seed ?? 1) ^ 0x6A41);
        var specs = ErrandEncounters.Specs(ForestRun.Errand, ambushSeed);
        var patrolSpecs = new List<EnemySpec>();
        for (int i = 0; i < specs.Count; i++)
            if (specs[i].Spot == ErrandSpot.Patrol)
                patrolSpecs.Add(specs[i].Spec);
        if (patrolSpecs.Count == 0) return;

        var dest = forestSiteVisuals ? forestSiteVisuals.EscortDestinationWorld : merchantPos;
        var anchor = Vector3.MoveTowards(merchantPos, Vector3.Lerp(merchantPos, dest, 0.35f), ErrandSiteTuning.EscortAmbushAheadMax);
        var fireCells = CollectForestFireCells();
        var candidates = new List<Vector3>();
        for (int z = 0; z < Cave.Height; z++)
            for (int x = 0; x < Cave.Width; x++)
            {
                if (!Cave.Walkable(x, z) || fireCells.Contains((x, z))) continue;
                var (wx, wz) = Cave.CellToWorld(x, z);
                var p = OnGround(wx, wz);
                float dMerch = FlatDistance(p, merchantPos);
                float dAnchor = FlatDistance(p, anchor);
                if (dMerch >= 6f && dMerch <= 16f && dAnchor <= 12f)
                    candidates.Add(p);
            }

        var rng = new System.Random(ambushSeed);
        if (candidates.Count == 0)
        {
            var cell = Cave.NearestWalkable(Cave.WorldToCell(anchor.x, anchor.z).X, Cave.WorldToCell(anchor.x, anchor.z).Z, 6);
            if (cell.HasValue)
            {
                var (wx, wz) = Cave.CellToWorld(cell.Value.X, cell.Value.Z);
                candidates.Add(OnGround(wx, wz));
            }
        }
        else Shuffle(candidates, rng);

        var used = new List<Vector3>();
        for (int i = 0; i < patrolSpecs.Count; i++)
        {
            var pos = PickForestEnemySpot(candidates, used) ?? Clamp(anchor, 0.6f);
            used.Add(pos);
            var toMerch = merchantPos - pos;
            float yaw = toMerch.sqrMagnitude > 0.01f ? Mathf.Atan2(toMerch.x, toMerch.z) * Mathf.Rad2Deg : 0f;
            var enemy = Spawn(patrolSpecs[i], pos, yaw: yaw);
            var c = Cave.WorldToCell(pos.x, pos.z);
            enemy.SetDormant(Cave.ChamberAt(c.X, c.Z));
            enemy.ReceiveAlarm(merchantPos, immediateAlert: false, fromPlayer: false);
            escortAmbushEnemies.Add(enemy);
            ForestSpawnedEnemyCount++;
        }

        Note("¡Emboscada en el camino!");
        Floating(merchantPos + Vector3.up * 1.4f, Loc.T("¡Emboscada!", "Ambush!"), UiTheme.WarningColor);
    }

    void OnEscortArrivedFromScene()
    {
        if (escortLost || escortArrived || ForestRun == null) return;
        if (!ForestRun.Arrived()) return;
        escortArrived = true;
        GameAudio.Play(Snd.Pickup);
        Note(Loc.T("Tu escolta terminó: llegó a destino", "Your escort is done: safely there"));
        Vector3 at = forestSiteVisuals != null ? forestSiteVisuals.EscortDestinationWorld : Vector3.zero;
        Floating(at + Vector3.up * 1.1f, Loc.T("¡A salvo!", "Safe!"), ForestGameTuning.PickupBarColor);
    }

    void UpdateForestEscort()
    {
        if (forestSiteVisuals == null || !forestSiteVisuals.HasEscort || escortLost || escortArrived) return;
        var merch = forestSiteVisuals.EscortMerchantTransform;
        if (!merch) return;

        // Rank E: ambushers stalk the merchant (dormant investigation toward him) until the party engages them.
        if (ErrandRunRules.HasRankTwists(ForestRun?.Errand))
            for (int i = 0; i < escortAmbushEnemies.Count; i++)
            {
                var e = escortAmbushEnemies[i];
                if (e && e.Alive && e.Dormant) e.ReceiveAlarm(merch.position, immediateAlert: false, fromPlayer: false);
            }

        // Enemies remain focused on player/allies via ArenaEnemy, but any hostile within EscortHitRadius physically strikes the merchant.
        int closeEnemies = 0;
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (e && e.Alive && !e.Ally && (!e.Spec.IsPrey || e.IsHostilePrey) && FlatDistance(e.transform.position, merch.position) <= ErrandSiteTuning.EscortHitRadius)
                closeEnemies++;
        }
        if (closeEnemies > 0)
        {
            escortHealth = Mathf.Max(0f, escortHealth - closeEnemies * ErrandSiteTuning.EscortDamagePerSecond * Time.deltaTime);
            if (escortHealth <= 0f)
            {
                escortLost = true;
                forestSiteVisuals.MarkEscortDead();
                Note(Loc.T("Cayó a quien escoltabas", "The one you escorted has fallen"));
                Floating(merch.position + Vector3.up * 1.2f, Loc.T("Escolta fallida", "Escort failed"), UiTheme.WarningColor);
            }
        }
    }

    // ---------- Herd wolves runtime (rank E) ----------

    // A wolf that stays within SheepBiteRadius of an unpenned sheep for SheepBiteSeconds kills it.
    // Once the player is near a sheep, sleeping wolves within WolfScentRadius stalk it too; before that only awake wolves bite,
    // so a sheep never dies unseen before the party gets there.
    void UpdateForestHerdWolves()
    {
        if (forestSiteVisuals == null || ForestRun?.Sites == null || !ErrandRunRules.HasRankTwists(ForestRun.Errand)) return;
        var sites = ForestRun.Sites;
        for (int i = 0; i < sites.Count; i++)
        {
            var site = sites[i];
            if (site.Kind != ErrandGoalKind.Herd || site.Done || site.Lost) continue;
            var sheep = forestSiteVisuals.SheepForSite(i);
            bool hunted = sheep && !sheep.Penned && Player
                && FlatDistance(Player.transform.position, sheep.transform.position) <= ErrandSiteTuning.WolfHuntPlayerRadius;
            if (hunted) LureWolvesTo(sheep.transform.position);
            if (!sheep || sheep.Penned || !HasWolfNear(sheep.transform.position, includeDormant: hunted))
            {
                sheepBiteTimers.Remove(i);
                continue;
            }
            float bitten = (sheepBiteTimers.TryGetValue(i, out float had) ? had : 0f) + Time.deltaTime;
            sheepBiteTimers[i] = bitten;
            if (bitten < ErrandSiteTuning.SheepBiteSeconds || !ForestRun.LoseSheep(i)) continue;
            sheepBiteTimers.Remove(i);
            sheep.MarkLost();
            Note(SheepLostLine);
            Floating(sheep.transform.position + Vector3.up * 0.9f, Loc.T("¡Oveja perdida!", "Sheep lost!"), UiTheme.WarningColor);
        }
    }

    bool HasWolfNear(Vector3 pos, bool includeDormant)
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (e && e.Alive && !e.Ally && (includeDormant || !e.Dormant) && e.Spec.Species == Species.Wolf
                && FlatDistance(e.transform.position, pos) <= ErrandSiteTuning.SheepBiteRadius)
                return true;
        }
        return false;
    }

    // Sleeping wolves that smell the sheep walk to it (same lure as the escort ambush); awake ones keep fighting the party.
    void LureWolvesTo(Vector3 sheepPos)
    {
        for (int i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (e && e.Alive && !e.Ally && e.Dormant && e.Spec.Species == Species.Wolf
                && FlatDistance(e.transform.position, sheepPos) <= ErrandSiteTuning.WolfScentRadius)
                e.ReceiveAlarm(sheepPos, immediateAlert: false, fromPlayer: false);
        }
    }

    // ---------- Investigate accusation UI ----------

    void OpenInvestigateAccusePanel()
    {
        if (investigateAccuseOpen || ForestRun == null || ForestRun.HasAccused) return;
        investigateAccuseOpen = true;
        investigateInputBefore = Player ? Player.InputEnabled : true;
        if (Player) Player.InputEnabled = false;
        Cursor.lockState = CursorLockMode.None;
    }

    bool SubmitInvestigateAccusation(string suspectId)
    {
        if (ForestRun == null) return false;
        string suspectName = suspectId;
        if (ForestRun.Errand?.Suspects != null)
            for (int i = 0; i < ForestRun.Errand.Suspects.Count; i++)
                if (string.Equals(ForestRun.Errand.Suspects[i].Id, suspectId, StringComparison.OrdinalIgnoreCase))
                {
                    suspectName = ForestRun.Errand.Suspects[i].Name;
                    break;
                }

        bool right = ForestRun.Accuse(suspectId);
        investigateAccuseOpen = false;
        if (Player) Player.InputEnabled = investigateInputBefore;
        Cursor.lockState = CursorLockMode.Locked;

        if (right)
        {
            GameAudio.Play(Snd.Pickup);
            Note(Loc.T($"Acusación correcta: ¡fue {suspectName}!", $"Correct accusation: it was {suspectName}!"));
            Banner(Loc.T($"¡Caso resuelto!\nEl culpable era {suspectName}", $"Case solved!\nThe culprit was {suspectName}"), 3f);
        }
        else if (ForestRun.HasAccused)
        {
            Note(Loc.T($"Acusación equivocada: no era {suspectName}", $"Wrong accusation: it wasn't {suspectName}"));
            Banner(Loc.T($"Sospechoso equivocado\nNo era {suspectName}", $"Wrong suspect\nIt wasn't {suspectName}"), 3f);
        }
        return right;
    }

    void DrawInvestigateAccusePanel(float w, float h, float s)
    {
        if (!investigateAccuseOpen || ForestRun?.Errand?.Suspects == null || ForestOutcome != null) return;
        var suspects = ForestRun.Errand.Suspects;
        if (suspects.Count == 0) return;

        float panelW = Mathf.Min(Mathf.Round(420f * s), w - Mathf.Round(36f * s));
        float pad = Mathf.Round(18f * s);
        float gap = Mathf.Round(8f * s);
        float innerW = panelW - pad * 2f;

        string whoTitle = Loc.T("¿Quién fue?", "Who did it?");
        string whoSub = Loc.T("Elige al culpable según las pistas:", "Choose the culprit based on the clues:");
        float titleH = Mathf.Ceil(UiTheme.WindowTitle.CalcHeight(new GUIContent(whoTitle), innerW));
        float subH = Mathf.Ceil(UiTheme.WindowText.CalcHeight(new GUIContent(whoSub), innerW));
        float clueLinesH = 0f;
        for (int i = 0; i < investigateClueLog.Count; i++)
            clueLinesH += Mathf.Ceil(UiTheme.WindowSmall.CalcHeight(new GUIContent($"• {investigateClueLog[i]}"), innerW)) + 3f;

        float btnH = Mathf.Round(30f * s);
        float panelH = pad * 2f + titleH + subH + clueLinesH + gap * 3f + suspects.Count * (btnH + gap);
        var panelRect = new Rect(w * 0.5f - panelW * 0.5f, h * 0.5f - panelH * 0.5f, panelW, panelH);

        GUI.Box(panelRect, GUIContent.none, UiTheme.Window);

        float y = panelRect.y + pad;
        Color prev = GUI.color;
        GUI.color = UiTheme.TextColor;
        GUI.Label(new Rect(panelRect.x + pad, y, innerW, titleH), whoTitle, UiTheme.WindowTitle);
        y += titleH + gap * 0.5f;

        GUI.Label(new Rect(panelRect.x + pad, y, innerW, subH), whoSub, UiTheme.WindowText);
        y += subH + gap * 0.5f;

        GUI.color = new Color(UiTheme.TextColor.r, UiTheme.TextColor.g, UiTheme.TextColor.b, 0.88f);
        for (int i = 0; i < investigateClueLog.Count; i++)
        {
            string line = $"• {investigateClueLog[i]}";
            float lh = Mathf.Ceil(UiTheme.WindowSmall.CalcHeight(new GUIContent(line), innerW));
            GUI.Label(new Rect(panelRect.x + pad, y, innerW, lh), line, UiTheme.WindowSmall);
            y += lh + 3f;
        }
        y += gap;

        GUI.color = Color.white;
        for (int i = 0; i < suspects.Count; i++)
        {
            var sup = suspects[i];
            if (GUI.Button(new Rect(panelRect.x + pad, y, innerW, btnH), sup.Name, UiTheme.Button))
            {
                SubmitInvestigateAccusation(sup.Id);
                break;
            }
            y += btnH + gap;
        }
        GUI.color = prev;
    }

    HashSet<(int X, int Z)> CollectForestFireCells()
    {
        var fireCells = new HashSet<(int X, int Z)>();
        if (ForestMap?.Props != null)
            for (int i = 0; i < ForestMap.Props.Count; i++)
                if (SiteCatalog.IsFireProp(ForestMap.Props[i].Kind))
                    fireCells.Add((ForestMap.Props[i].X, ForestMap.Props[i].Z));
        return fireCells;
    }

    bool TryGetTrackSiteWorld(int order, out Vector3 worldPos)
    {
        worldPos = Vector3.zero;
        if (ForestRun?.Sites == null || Cave == null) return false;
        for (int i = 0; i < ForestRun.Sites.Count; i++)
        {
            var s = ForestRun.Sites[i];
            if (s.Kind == ErrandGoalKind.Track && s.Order == order)
            {
                var (wx, wz) = Cave.CellToWorld(s.Position.X, s.Position.Z);
                worldPos = OnGround(wx, wz);
                return true;
            }
        }
        return false;
    }

    static float HoldSecondsForSite(ErrandSite site) => site.Kind switch
    {
        ErrandGoalKind.Nest => ErrandSiteTuning.NestBurnSeconds,
        ErrandGoalKind.Raid => site.Order == ErrandRunTuning.RaidHornOrder ? ErrandSiteTuning.RaidSabotageSeconds : ErrandSiteTuning.NestBurnSeconds,
        ErrandGoalKind.Cargo => ErrandSiteTuning.CargoLiftSeconds,
        ErrandGoalKind.Track => ErrandSiteTuning.TrackExamineSeconds,
        ErrandGoalKind.Investigate => ErrandSiteTuning.InvestigateExamineSeconds,
        ErrandGoalKind.Defend => ErrandSiteTuning.DefendStartHoldSeconds,
        ErrandGoalKind.Repair => ErrandSiteTuning.RepairHoldSeconds,
        _ => ErrandSiteTuning.FreeHoldSeconds,
    };

    static string AlertLineForSite(ErrandGoalKind kind) => kind switch
    {
        ErrandGoalKind.Repair => AlertRepairLine,
        ErrandGoalKind.Track => AlertTrackLine,
        ErrandGoalKind.Defend => AlertDefendLine,
        ErrandGoalKind.Investigate => AlertInvestigateLine,
        _ => AlertFreeLine,
    };

    string SiteInteractPrompt(int siteIndex)
    {
        if (ForestRun?.Sites == null || siteIndex < 0 || siteIndex >= ForestRun.Sites.Count) return "";
        var site = ForestRun.Sites[siteIndex];
        if (site.Kind == ErrandGoalKind.Repair && !ForestRun.CanRepair(siteIndex))
            return NeedRepairMaterialLine;
        if (InForestCombatAlert && !HoldAllowedInAlert(site.Kind))
            return AlertLineForSite(site.Kind);
        return site.Kind switch
        {
            ErrandGoalKind.Nest => Loc.T("Mantén E para quemar el nido", "Hold E to burn the nest"),
            ErrandGoalKind.Raid => site.Order == ErrandRunTuning.RaidHornOrder ? Loc.T("Mantén E para romper el cuerno", "Hold E to smash the horn") : Loc.T("Mantén E para quemar los pertrechos", "Hold E to burn the supplies"),
            ErrandGoalKind.Cargo => Loc.T("Mantén E para levantar la carga", "Hold E to lift the cargo"),
            ErrandGoalKind.Free => Loc.T("Mantén E para liberar", "Hold E to free"),
            ErrandGoalKind.Repair => Loc.T("Mantén E para reparar", "Hold E to repair"),
            ErrandGoalKind.Track => Loc.T("Mantén E para examinar", "Hold E to inspect"),
            ErrandGoalKind.Defend => Loc.T("Mantén E para empezar la defensa", "Hold E to start defence"),
            ErrandGoalKind.Investigate => Loc.T("Mantén E para examinar", "Hold E to inspect"),
            _ => "",
        };
    }

    string FormatRepairMaterialsSuffix()
    {
        var goals = ForestRun?.Errand?.Goals;
        if (goals == null || goals.Count == 0) return "";
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parts = new List<string>();
        for (int i = 0; i < goals.Count; i++)
        {
            var g = goals[i];
            if (g == null || g.Kind != ErrandGoalKind.Repair || string.IsNullOrEmpty(g.ItemId)) continue;
            if (!seen.Add(g.ItemId)) continue;
            parts.Add($"{Capitalize(ItemShortName(g.ItemId))}: {ForestRun.Carried(g.ItemId)}");
        }
        return parts.Count > 0 ? string.Join(" · ", parts) : "";
    }

    static string CompassWordSpanish(Vector3 delta)
    {
        float deg = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
        if (deg < 0f) deg += 360f;
        if (deg < 22.5f || deg >= 337.5f) return "norte";
        if (deg < 67.5f) return "noreste";
        if (deg < 112.5f) return "este";
        if (deg < 157.5f) return "sureste";
        if (deg < 202.5f) return "sur";
        if (deg < 247.5f) return "suroeste";
        if (deg < 292.5f) return "oeste";
        return "noroeste";
    }

    void DrawSiteBar(float w, float h, float s)
    {
        if (!InForestOuting || !IsInteractingWithSite || ForestRun?.Sites == null || activeSiteIndex >= ForestRun.Sites.Count)
        {
            shownBars.Remove(SiteBarId);
            DrawFellBar(w, h, s);
            return;
        }
        shownBars.Remove(FellBarId);
        var site = ForestRun.Sites[activeSiteIndex];
        float fraction = SiteHoldProgress;
        float remaining = SiteHoldRemainingSeconds;

        float labelW = Mathf.Round(CastLabelWidth * s);
        float labelH = Mathf.Round(CastLabelHeight * s);
        float barW = Mathf.Round(CastBarWidth * s);
        float barH = Mathf.Round(CastBarHeight * s);
        float labelY = h * 0.5f + Mathf.Round(CastBarOffsetY * s);
        float barY = labelY + labelH + Mathf.Round(CastLabelGap * s);

        (string title, Color color) = site.Kind switch
        {
            ErrandGoalKind.Free => (Loc.T("Liberando… cautivo", "Freeing… captive"), ErrandSiteTuning.FreeBarColor),
            ErrandGoalKind.Repair => (Loc.T("Reparando… cerca", "Repairing… fence"), ErrandSiteTuning.RepairBarColor),
            ErrandGoalKind.Track => (Loc.T("Examinando… rastro", "Inspecting… track"), ErrandSiteTuning.TrackBarColor),
            ErrandGoalKind.Defend => (Loc.T("Preparando… defensa", "Preparing… defence"), ErrandSiteTuning.DefendBarColor),
            ErrandGoalKind.Investigate => (Loc.T("Examinando… pista", "Inspecting… clue"), ErrandSiteTuning.InvestigateBarColor),
            ErrandGoalKind.Nest => (Loc.T("Quemando… nido", "Burning… nest"), ErrandSiteTuning.NestBarColor),
            ErrandGoalKind.Raid => site.Order == ErrandRunTuning.RaidHornOrder
                ? (Loc.T("Rompiendo… cuerno", "Smashing… horn"), ErrandSiteTuning.HornBarColor)
                : (Loc.T("Quemando… pertrechos", "Burning… supplies"), ErrandSiteTuning.NestBarColor),
            ErrandGoalKind.Cargo => (Loc.T("Levantando… carga", "Lifting… cargo"), ErrandSiteTuning.CargoBarColor),
            _ => (Loc.T("Interactuando…", "Interacting…"), ForestGameTuning.PickupBarColor),
        };

        var labelRect = new Rect(w * 0.5f - labelW * 0.5f, labelY, labelW, labelH);
        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(labelRect.x + 1f, labelRect.y + 1f, labelRect.width, labelRect.height), title, centred);
        GUI.color = UiTheme.TextColor;
        GUI.Label(labelRect, title, centred);
        GUI.color = prev;

        shownBars[SiteBarId] = fraction;
        var barRect = new Rect(w * 0.5f - barW * 0.5f, barY, barW, barH);
        DrawFancyBar(barRect, SiteBarId, fraction, color, $"{remaining:0.0} s", ticks: false, isHealth: false);
    }

    Dictionary<string, int> DeliverableGatheredForReturn()
    {
        if (ForestRun == null) return null;
        var gathered = ForestRun.GatheredUnits();
        if (gathered == null || gathered.Count == 0) return gathered;

        // Exclude GoalIndex == -1 repair materials left on site and repair units already spent on fences.
        // Keep carcass pickups from skinned wildlife so hide and wool are credited on return.
        var noGoalPickups = new Dictionary<string, int>(StringComparer.Ordinal);
        var pickups = ForestRun.Pickups;
        for (int i = 0; i < pickups.Count; i++)
        {
            var pk = pickups[i];
            if (!pk.Taken || pk.GoalIndex != ErrandRunTuning.NoGoalIndex || pk.Carcass || string.IsNullOrEmpty(pk.ItemId))
                continue;
            noGoalPickups[pk.ItemId] = (noGoalPickups.TryGetValue(pk.ItemId, out int had) ? had : 0) + pk.Units;
        }

        var repairSpent = new Dictionary<string, int>(StringComparer.Ordinal);
        var goals = ForestRun.Errand?.Goals;
        var done = ForestRun.Done;
        if (goals != null && done != null)
        {
            for (int i = 0; i < goals.Count && i < done.Length; i++)
            {
                var g = goals[i];
                if (g == null || g.Kind != ErrandGoalKind.Repair || string.IsNullOrEmpty(g.ItemId) || done[i] <= 0)
                    continue;
                repairSpent[g.ItemId] = (repairSpent.TryGetValue(g.ItemId, out int had) ? had : 0) + done[i];
            }
        }

        if (noGoalPickups.Count == 0 && repairSpent.Count == 0)
            return gathered;

        var filtered = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var pair in gathered)
        {
            noGoalPickups.TryGetValue(pair.Key, out int siteMaterialUnits);
            repairSpent.TryGetValue(pair.Key, out int repairedUnits);
            int remaining = pair.Value - Math.Max(siteMaterialUnits, repairedUnits);
            if (remaining > 0)
                filtered[pair.Key] = remaining;
        }
        return filtered;
    }

    // ---------- Test helpers ----------

    public bool CompleteForestSiteForTest(int siteIndex) => CompleteForestSite(siteIndex);

    public bool AccuseSuspectForTest(string suspectId) => SubmitInvestigateAccusation(suspectId);

    public Dictionary<string, int> DeliverableGatheredForReturnForTest() => DeliverableGatheredForReturn();

    public GameObject ForestSiteObjectForTest(int siteIndex) => forestSiteVisuals?.SiteObjectForTest(siteIndex);

    public HerdSheep ForestSheepForTest(int siteIndex) => forestSiteVisuals?.SheepForSite(siteIndex);

    public IReadOnlyList<ArenaEnemy> EscortAmbushEnemiesForTest => escortAmbushEnemies;

    public void TriggerEscortAmbushForTest()
    {
        var merch = forestSiteVisuals?.EscortMerchantTransform;
        if (merch) OnEscortMidpointAmbush(merch.position);
    }
}
