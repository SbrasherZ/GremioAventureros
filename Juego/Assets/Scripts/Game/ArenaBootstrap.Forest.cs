using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Walkable forest errand outing in the Arena scene: reuses Cave navigation/clamping/dormancy/companions while
// skipping dungeon-only plan, meshes, veins, secrets and props. Test entry via J or StartForestTestOuting(seed).
public sealed partial class ArenaBootstrap
{
    const string ForestBiomeName = "forest";
    const string MeadowBiomeName = "meadow";
    const string PickupBarId = "player.pickup";
    const string FellBarId = "player.fell";
    static readonly string[] PlaceTagPriority = { "fort", "mill", "farm", "ruins", "river", "meadow", "path", "stream", "clearing", "trees" };
    static readonly (int dx, int dz)[] ForestDir8 =
    {
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (1, 1), (1, -1), (-1, 1), (-1, -1),
    };

    static ErrandLibrary errandLibrary;
    static readonly List<ErrandZone> sessionErrandZones = new List<ErrandZone>();

    public ForestMap ForestMap { get; private set; }
    public ErrandRun ForestRun { get; private set; }
    public ErrandOutcome ForestOutcome { get; private set; }
    public bool InForestOuting => !InCrypt && ForestMap != null && IsForestOuting(ActiveOuting);
    public bool InMeadowOuting => InForestOuting && IsMeadowBiome(ActiveOuting?.Errand?.Biome);
    public bool ForestIsNight => ActiveOuting?.Errand?.Night ?? false;
    public string ForestZonePlace { get; private set; }
    public Vector3 ForestEntranceWorld => forestEntranceWorld;
    public Vector3? DenWorldPos { get; private set; }
    public int ForestSpawnedEnemyCount { get; private set; }
    public GameObject ForestRootForTest => forestRoot;
    public bool IsTakingPickup => activePickupIndex >= 0;
    public float PickupProgress => activePickupIndex >= 0 ? Mathf.Clamp01(pickupHoldTime / ErrandRunTuning.PickupHoldSeconds) : 0f;
    public float PickupRemainingSeconds => activePickupIndex >= 0 ? Mathf.Max(0f, ErrandRunTuning.PickupHoldSeconds - pickupHoldTime) : 0f;
    // Real Woodcutter level and experience: handed over from the guild plus what was earned felling in this outing.
    public int PlayerWoodcuttingExperience => BossWoodcuttingExperience + sessionWoodcuttingExperience;
    public int PlayerWoodcuttingLevel => GatheringRules.LevelFromExperience(PlayerWoodcuttingExperience);
    public bool IsFelling => activeFellPropIndex >= 0;
    public float FellProgress => activeFellPropIndex >= 0 && fellDuration > 0f ? Mathf.Clamp01(fellHoldTime / fellDuration) : 0f;
    public float FellRemainingSeconds => activeFellPropIndex >= 0 ? Mathf.Max(0f, fellDuration - fellHoldTime) : 0f;
    public int FelledTreeCount => felledTreeCount;
    public int AliveForestNoiseWolfCount => CountAliveNoiseWolves();
    public bool ForceFellingWolfRollForTest;

    GameObject forestRoot;
    ForestTreeVisuals forestTreeVisuals;
    GameObject[] forestPickupVisuals = Array.Empty<GameObject>();
    readonly Dictionary<ArenaEnemy, ErrandSpot> forestEnemySpots = new Dictionary<ArenaEnemy, ErrandSpot>();
    readonly Dictionary<ArenaEnemy, (int X, int Z)> forestEnemyCells = new Dictionary<ArenaEnemy, (int X, int Z)>();
    readonly List<ArenaEnemy> forestWildlife = new List<ArenaEnemy>();
    readonly List<ArenaEnemy> forestHunters = new List<ArenaEnemy>();
    readonly HashSet<ArenaEnemy> forestNoiseWolves = new HashSet<ArenaEnemy>();
    readonly Dictionary<ArenaEnemy, Vector3> forestNoiseWolfTargets = new Dictionary<ArenaEnemy, Vector3>();
    readonly FellingStreak forestFellStreak = new FellingStreak();
    Vector3 forestEntranceWorld;
    bool forestLeftEntrance;
    bool forestGroupFell;
    int activePickupIndex = -1;
    Vector3 pickupStartPos;
    float pickupHoldTime;
    bool pickupNeedsRelease;
    int activeFellPropIndex = -1;
    Vector3 fellStartPos;
    Vector3 fellTreeWorld;
    float fellHoldTime, fellDuration, nextAxeSoundAt;
    bool fellNeedsRelease;
    int felledTreeCount;
    int sessionWoodcuttingExperience;

    static bool IsMeadowBiome(string biome) =>
        string.Equals(biome, MeadowBiomeName, StringComparison.OrdinalIgnoreCase);

    static bool IsForestOuting(Outing o) =>
        o?.Errand != null
        && (string.Equals(o.Errand.Biome, ForestBiomeName, StringComparison.OrdinalIgnoreCase)
            || IsMeadowBiome(o.Errand.Biome));

    public static ErrandLibrary GetErrandLibrary()
    {
        if (errandLibrary != null) return errandLibrary;
        var assets = Resources.LoadAll<TextAsset>("Encargos");
        if (assets == null || assets.Length == 0)
            throw new InvalidOperationException("No errand JSON assets found under Resources/Encargos.");
        Array.Sort(assets, (a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));
        var jsons = new string[assets.Length];
        for (int i = 0; i < assets.Length; i++) jsons[i] = assets[i].text;
        return errandLibrary = ErrandLibrary.Parse(jsons);
    }

    public static void ResetForestTestZonesForTest()
    {
        sessionErrandZones.Clear();
        openedCryptSecretsByZoneSeed.Clear();
    }

    public static Outing BuildForestTestOuting(int seed, List<ErrandZone> zones = null, string biome = ForestBiomeName)
    {
        var lib = GetErrandLibrary();
        var targetZones = zones ?? sessionErrandZones;
        Errand errand = null;

        for (int attempt = 0; attempt < ForestGameTuning.MaxRollAttempts; attempt++)
        {
            int rollSeed = unchecked(seed + attempt * ForestGameTuning.RollSeedStep);
            var probeZones = CloneZones(targetZones);
            var trial = lib.Roll(Rank.F, rollSeed, probeZones);
            if (trial != null && string.Equals(trial.Biome, biome, StringComparison.OrdinalIgnoreCase))
            {
                errand = lib.Roll(Rank.F, rollSeed, targetZones);
                break;
            }
        }

        if (errand == null)
        {
            for (int i = 0; i < lib.Templates.Count; i++)
            {
                var tpl = lib.Templates[i];
                if (!tpl.Allows(Rank.F)) continue;
                var maps = lib.CompatibleMaps(tpl.Id);
                for (int m = 0; m < maps.Count; m++)
                {
                    if (!string.Equals(maps[m].Biome, biome, StringComparison.OrdinalIgnoreCase)) continue;
                    errand = lib.Generate(tpl.Id, Rank.F, seed, targetZones);
                    break;
                }
                if (errand != null) break;
            }
        }
        if (errand == null)
            throw new InvalidOperationException($"No rank F {biome} errand template available.");

        var warrior = new Adventurer("Bram", Rank.F) { Class = AdventurerClass.Warrior, Level = ForestGameTuning.TestCompanionLevel };
        var marksman = new Adventurer("Lira", Rank.F) { Class = AdventurerClass.Marksman, Level = ForestGameTuning.TestCompanionLevel };
        var mission = new Mission(errand.Title, errand.Rank, false, errand.Reward, 1.0) { Night = errand.Night };
        return new Outing(mission, new[] { warrior, marksman }, seed) { Errand = errand, IsTest = true };
    }

    // Rolls a forest errand, builds a temporary party and mission, and reloads the Arena scene cleanly like the guild does.
    public static void StartForestTestOuting(int seed)
    {
        var outing = BuildForestTestOuting(seed, sessionErrandZones);
        Time.timeScale = 1f;
        Outing.Current = outing;
        Outing.PendingReturn = null;
        string title = string.IsNullOrWhiteSpace(outing.Errand?.Title) ? "Encargo de bosque" : outing.Errand.Title;
        SceneSwitch.Load(SceneName, Boot, title, "Preparando el bosque…");
    }

    public static Outing BuildMeadowTestOuting(int seed, List<ErrandZone> zones = null) =>
        BuildForestTestOuting(seed, zones, MeadowBiomeName);

    public static void StartMeadowTestOuting(int seed)
    {
        var outing = BuildMeadowTestOuting(seed, sessionErrandZones);
        Time.timeScale = 1f;
        Outing.Current = outing;
        Outing.PendingReturn = null;
        string title = string.IsNullOrWhiteSpace(outing.Errand?.Title) ? "Encargo de pradera" : outing.Errand.Title;
        SceneSwitch.Load(SceneName, Boot, title, "Preparando la pradera…");
    }

    static List<ErrandZone> CloneZones(List<ErrandZone> source)
    {
        var copy = new List<ErrandZone>(source.Count);
        for (int i = 0; i < source.Count; i++)
        {
            var z = source[i];
            if (z == null) continue;
            copy.Add(new ErrandZone { Id = z.Id, Seed = z.Seed, Uses = z.Uses, Root = z.Root, MapId = z.MapId, Distance = z.Distance });
        }
        return copy;
    }

    void ClearForestVisualsAndState()
    {
        if (forestRoot) Destroy(forestRoot);
        forestRoot = null;
        forestTreeVisuals = null;
        forestPickupVisuals = Array.Empty<GameObject>();
        forestLootVisuals = Array.Empty<GameObject>();
        forestEnemySpots.Clear();
        forestEnemyCells.Clear();
        forestWildlife.Clear();
        forestHunters.Clear();
        forestNoiseWolves.Clear();
        forestNoiseWolfTargets.Clear();
        forestFellStreak.Reset();
        ClearForestGrassRustles();
        ClearForestFishing();
        ForestMap = null;
        ForestRun = null;
        ForestOutcome = null;
        ForestZonePlace = null;
        ForestSpawnedEnemyCount = 0;
        forestEntranceWorld = Vector3.zero;
        DenWorldPos = null;
        forestLeftEntrance = false;
        forestGroupFell = false;
        activePickupIndex = -1;
        pickupHoldTime = 0f;
        pickupNeedsRelease = false;
        activeFellPropIndex = -1;
        fellHoldTime = 0f;
        fellDuration = 0f;
        nextAxeSoundAt = 0f;
        fellNeedsRelease = false;
        felledTreeCount = 0;
        sessionWoodcuttingExperience = 0;
        ForceFellingWolfRollForTest = false;
        ResetForestCryptState();
        ClearErrandSitesState();
    }

    void BeginForestOuting(Outing outing)
    {
        ClearCaveVisualsAndState();
        ClearForestVisualsAndState();
        ControlsHelpOpen = false;
        OutingPlan = null;

        var errand = outing.Errand;
        var lib = GetErrandLibrary();
        ErrandRunRules.ScaleToParty(errand, 1 + Party.Length);

        MainThreadWatchdog.Mark("forest: map generation");
        var errandMap = lib.FindMap(errand.Zone?.MapId ?? errand.MapId);
        int terrainSeed = errand.Zone != null ? errand.Zone.Seed : errand.Seed;
        ForestMap = IsMeadowBiome(errand.Biome)
            ? MeadowGenerator.Generate(errandMap?.Provides, terrainSeed)
            : ForestGenerator.Generate(errandMap?.Provides, terrainSeed);
        Cave = ForestMap.Nav;
        var denSpots = ForestMap.SpotsOf(ForestSpotKind.Den);
        if (denSpots.Count > 0)
        {
            var (dx, dz) = Cave.CellToWorld(denSpots[0].X, denSpots[0].Z);
            DenWorldPos = OnGround(dx, dz);
        }
        ForestRun = new ErrandRun(errand, ForestMap, outing.Seed);
        if (ForestRun.BeastInDen) DenWorldPos = null; // the bear sleeps in the den: no wolf pack beds down there
        ForestZonePlace = ResolveZonePlaceName(lib, errandMap, errand.Zone);

        MainThreadWatchdog.Mark("forest: visuals");
        forestRoot = ForestVisuals.Build(ForestMap, errand, ForestRun, out forestPickupVisuals, out forestTreeVisuals);
        MainThreadWatchdog.Mark("forest: fishing, loot, light");
        SetUpForestFishing();
        SpawnForestLoot();
        SetupForestLighting(errand.Night);

        var entrances = ForestMap.SpotsOf(ForestSpotKind.Entrance);
        var entCell = entrances.Count > 0 ? (entrances[0].X, entrances[0].Z) : Cave.Entrance;
        var (ex, ez) = Cave.CellToWorld(entCell.X, entCell.Z);
        forestEntranceWorld = OnGround(ex, ez);

        float yaw = OpenestYaw(forestEntranceWorld);
        var facing = Quaternion.Euler(0f, yaw, 0f);
        Player.PlaceAt(Clamp(forestEntranceWorld, ArenaPlayer.Radius), yaw);
        int livingCount = 0;
        for (int i = 0; i < Party.Length; i++)
            if (Party[i] && Party[i].Alive) livingCount++;
        int livingIndex = 0;
        for (int i = 0; i < Party.Length; i++)
        {
            var c = Party[i];
            if (!c) continue;
            if (c.Alive)
            {
                // Behind the player, so the first view of the forest is clear.
                var spot = Clamp(CompanionSpot(forestEntranceWorld, facing * Vector3.right, facing * Vector3.back, livingIndex++, livingCount), 0.6f);
                c.PlaceAt(spot, yaw);
            }
            else c.gameObject.SetActive(false);
        }

        MainThreadWatchdog.Mark("forest: enemies, wildlife, sites");
        if (errand.Night) SetupCaveTorches(outing.Seed);
        SpawnForestEnemies(errand, outing.Seed);
        SpawnForestWildlife(outing.Seed, entCell);
        SpawnForestHunters(outing.Seed, entCell);
        DetectForestMausoleumEntrance();
        InitErrandSites();

        MainThreadWatchdog.Mark("forest: built, first frames");
        OutingGateOpen = false;
        outingState = OutingState.RoomActive;
        // One map in four has no room for the cave the paper speaks of: the bear is at a lair in the open.
        string bearOut = errand.TemplateId == "oso_de_la_cueva" && !ForestRun.BeastInDen ? Loc.T("\nEl oso salió de su cueva: búscalo entre los árboles", "\nThe bear has left its cave: look for it among the trees") : "";
        Banner($"{errand.Title}\n— {errand.SignerName}{bearOut}", ForestGameTuning.StartBannerSeconds);
        Note(errand.Body);
    }

    // Looks down the longest free line in the northern half circle; ties go to the smallest turn.
    float OpenestYaw(Vector3 from)
    {
        float best = 0f;
        int bestLength = -1;
        for (int turn = 0; turn <= 90; turn += 15)
            for (int side = 1; side >= -1; side -= 2)
            {
                var dir = Quaternion.Euler(0f, turn * side, 0f) * Vector3.forward;
                int length = 0;
                while (length < ForestGameTuning.EntranceLookMetres
                       && CaveNav.ClearLine(Cave, from.x, from.z, from.x + dir.x * (length + 1), from.z + dir.z * (length + 1)))
                    length++;
                if (length > bestLength) { bestLength = length; best = turn * side; }
            }
        return best;
    }

    void SetupForestLighting(bool night)
    {
        Light dirLight = null;
        foreach (var l in FindObjectsByType<Light>())
            if (l.type == LightType.Directional) { dirLight = l; break; }
        if (!dirLight)
        {
            dirLight = new GameObject(night ? "Luna" : "Sol").AddComponent<Light>();
            dirLight.type = LightType.Directional;
        }
        dirLight.enabled = true;

        if (night)
        {
            dirLight.transform.rotation = Quaternion.Euler(ForestGameTuning.NightMoonPitch, ForestGameTuning.NightMoonYaw, 0f);
            dirLight.intensity = ForestGameTuning.NightMoonIntensity;
            dirLight.color = ForestGameTuning.NightMoonColor;
            dirLight.shadows = LightShadows.None;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ForestGameTuning.NightAmbientColor;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = ForestGameTuning.NightFogColor;
            RenderSettings.fogDensity = ForestGameTuning.NightFogDensity;

            float span = ForestMap?.Nav != null ? Mathf.Max(ForestMap.Nav.Width, ForestMap.Nav.Height) * ForestMap.Nav.CellSize : 0f;
            float minFar = span > 0f ? Mathf.Max(ForestGameTuning.MinOutingFarClipPlane, span * 2f) : ForestGameTuning.MinOutingFarClipPlane;
            if (Player && Player.View)
            {
                Player.View.clearFlags = CameraClearFlags.SolidColor;
                Player.View.backgroundColor = ForestGameTuning.NightSkyColor;
                if (Player.View.farClipPlane < minFar) Player.View.farClipPlane = minFar;
            }
        }
        else
        {
            dirLight.transform.rotation = Quaternion.Euler(ForestGameTuning.DaySunPitch, ForestGameTuning.DaySunYaw, 0f);
            dirLight.intensity = ForestGameTuning.DaySunIntensity;
            dirLight.color = ForestGameTuning.DaySunColor;
            dirLight.shadows = LightShadows.Soft;
            dirLight.shadowStrength = ForestGameTuning.DaySunShadowStrength;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ForestGameTuning.DayAmbientSky;
            RenderSettings.ambientEquatorColor = ForestGameTuning.DayAmbientEquator;
            RenderSettings.ambientGroundColor = ForestGameTuning.DayAmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            bool relief = ForestMap?.Nav != null && ForestMap.Nav.Relief;
            float span = ForestMap?.Nav != null ? Mathf.Max(ForestMap.Nav.Width, ForestMap.Nav.Height) * ForestMap.Nav.CellSize : 0f;
            float fogRef = relief ? ForestGameTuning.MeadowFogRefSpan : ForestGameTuning.ForestFogRefSpan;
            float fogScale = span > 0f ? Mathf.Max(1f, span / fogRef) : 1f;
            RenderSettings.fogColor = relief ? ForestGameTuning.MeadowDayFogColor : ForestGameTuning.ForestDayFogColor;
            RenderSettings.fogStartDistance = (relief ? ForestGameTuning.MeadowDayFogStart : ForestGameTuning.DayFogStart) * fogScale;
            RenderSettings.fogEndDistance = (relief ? ForestGameTuning.MeadowDayFogEnd : ForestGameTuning.DayFogEnd) * fogScale;

            if (Player && Player.View)
            {
                Player.View.clearFlags = CameraClearFlags.SolidColor;
                Player.View.backgroundColor = ForestGameTuning.DaySkyColor;
                float minFar = span > 0f ? Mathf.Max(ForestGameTuning.MinOutingFarClipPlane, span * 2f) : ForestGameTuning.MinOutingFarClipPlane;
                if (Player.View.farClipPlane < minFar) Player.View.farClipPlane = minFar;
            }
        }

        yardSun = dirLight;
        yardSunBaseIntensity = dirLight.intensity;
        yardSunBaseColor = dirLight.color;
    }

    static bool HasGoalKind(Errand errand, ErrandGoalKind kind)
    {
        if (errand?.Goals == null) return false;
        for (int i = 0; i < errand.Goals.Count; i++)
            if (errand.Goals[i] != null && errand.Goals[i].Kind == kind)
                return true;
        return false;
    }

    void SpawnForestEnemies(Errand errand, int seed)
    {
        var specs = ErrandEncounters.Specs(errand, seed);
        ForestSpawnedEnemyCount = 0;
        if (specs.Count == 0) return;

        bool deferPatrolToRuntime = HasGoalKind(errand, ErrandGoalKind.Defend) || HasGoalKind(errand, ErrandGoalKind.Escort);

        var patrolSpots = ForestMap.SpotsOf(ForestSpotKind.Patrol);
        var campSpots = ForestMap.SpotsOf(ForestSpotKind.Camp);
        var spotRng = new System.Random(unchecked(seed * 419 + 37));

        var candidatesBySpot = new Dictionary<(int X, int Z), List<Vector3>>();
        var wolfCandidatesBySpot = new Dictionary<(int X, int Z), List<Vector3>>();
        var usedBySpot = new Dictionary<(int X, int Z), List<Vector3>>();
        var chamberBySpot = new Dictionary<(int X, int Z), int>();
        var fireCells = CollectForestFireCells();
        var denUsed = new List<Vector3>();

        List<Vector3> CandidatesFor(ForestSpot spot, out int chamberId)
        {
            var key = (spot.X, spot.Z);
            if (candidatesBySpot.TryGetValue(key, out var cached))
            {
                chamberId = chamberBySpot[key];
                return cached;
            }
            chamberId = ResolveChamberIdForSpot(spot);
            chamberBySpot[key] = chamberId;

            float fallbackSq = ForestGameTuning.EnemyFallbackSearchRadius * ForestGameTuning.EnemyFallbackSearchRadius;
            int region = chamberId; // an out parameter cannot be captured by the local function
            bool InSpotRegion(int x, int z) =>
                region >= 0 ? Cave.ChamberAt(x, z) == region
                    : (x - spot.X) * (x - spot.X) + (z - spot.Z) * (z - spot.Z) <= fallbackSq;

            var openCells = new List<Vector3>();
            var edgeCells = new List<Vector3>();

            // Flood-fill from the spot inside its chamber so enemies never spawn in sealed corners or inside walls.
            var visited = new HashSet<(int X, int Z)>();
            var queue = new Queue<(int X, int Z)>();
            if (Cave.Walkable(spot.X, spot.Z) && InSpotRegion(spot.X, spot.Z))
            {
                visited.Add((spot.X, spot.Z));
                queue.Enqueue((spot.X, spot.Z));
            }
            while (queue.Count > 0)
            {
                var (cx, cz) = queue.Dequeue();
                if (!fireCells.Contains((cx, cz)))
                {
                    var (wx, wz) = Cave.CellToWorld(cx, cz);
                    var p = OnGround(wx, wz);
                    bool interior = Cave.Walkable(cx - 1, cz) && Cave.Walkable(cx + 1, cz) && Cave.Walkable(cx, cz - 1) && Cave.Walkable(cx, cz + 1);
                    if (interior) openCells.Add(p);
                    else edgeCells.Add(p);
                }

                for (int d = 0; d < ForestDir8.Length; d++)
                {
                    int dx = ForestDir8[d].dx, dz = ForestDir8[d].dz;
                    int nx = cx + dx, nz = cz + dz;
                    if (!Cave.Walkable(nx, nz) || !InSpotRegion(nx, nz)) continue;
                    if (dx != 0 && dz != 0 && (!Cave.Walkable(cx + dx, cz) || !Cave.Walkable(cx, cz + dz))) continue;
                    if (visited.Add((nx, nz))) queue.Enqueue((nx, nz));
                }
            }

            if (openCells.Count == 0 && edgeCells.Count == 0)
            {
                for (int z = 0; z < Cave.Height; z++)
                    for (int x = 0; x < Cave.Width; x++)
                    {
                        if (!Cave.Walkable(x, z) || !InSpotRegion(x, z) || fireCells.Contains((x, z))) continue;
                        var (wx, wz) = Cave.CellToWorld(x, z);
                        var p = OnGround(wx, wz);
                        bool interior = Cave.Walkable(x - 1, z) && Cave.Walkable(x + 1, z) && Cave.Walkable(x, z - 1) && Cave.Walkable(x, z + 1);
                        if (interior) openCells.Add(p);
                        else edgeCells.Add(p);
                    }
            }

            Shuffle(openCells, spotRng);
            Shuffle(edgeCells, spotRng);
            var list = new List<Vector3>(openCells.Count + edgeCells.Count);
            list.AddRange(openCells);
            list.AddRange(edgeCells);
            candidatesBySpot[key] = list;
            usedBySpot[key] = new List<Vector3>();
            return list;
        }

        List<Vector3> WolfCandidatesFor(ForestSpot spot, List<Vector3> baseCandidates)
        {
            var key = (spot.X, spot.Z);
            if (wolfCandidatesBySpot.TryGetValue(key, out var cached)) return cached;

            var (sx, sz) = Cave.CellToWorld(spot.X, spot.Z);
            var denCells = new List<Vector3>();
            var denKeys = new HashSet<(int X, int Z)>();
            if (DenWorldPos is Vector3 denWorld)
            {
                float maxCampSq = ForestGameTuning.WolfDenMaxCampDistance * ForestGameTuning.WolfDenMaxCampDistance;
                float sdx = sx - denWorld.x, sdz = sz - denWorld.z;
                if (sdx * sdx + sdz * sdz <= maxCampSq)
                {
                    var denCell = Cave.WorldToCell(denWorld.x, denWorld.z);
                    float denRadius = ForestGameTuning.WolfDenRestRadius;
                    float denRadiusSq = denRadius * denRadius;
                    int rCells = Mathf.CeilToInt(denRadius / Mathf.Max(0.1f, Cave.CellSize));
                    var rawCells = new List<(int X, int Z, float DistSq)>();
                    for (int gz = Math.Max(0, denCell.Z - rCells); gz <= Math.Min(Cave.Height - 1, denCell.Z + rCells); gz++)
                        for (int gx = Math.Max(0, denCell.X - rCells); gx <= Math.Min(Cave.Width - 1, denCell.X + rCells); gx++)
                        {
                            if (!Cave.Walkable(gx, gz) || fireCells.Contains((gx, gz))) continue;
                            if (ForestMap.At(gx, gz) == ForestGround.Shallow) continue;
                            var (wx, wz) = Cave.CellToWorld(gx, gz);
                            float wdx = wx - denWorld.x, wdz = wz - denWorld.z;
                            float dSq = wdx * wdx + wdz * wdz;
                            if (dSq <= denRadiusSq) rawCells.Add((gx, gz, dSq));
                        }
                    Shuffle(rawCells, spotRng);
                    var scored = new List<(Vector3 Pos, float DistSq, int Tie)>(rawCells.Count);
                    for (int i = 0; i < rawCells.Count; i++)
                    {
                        var (gx, gz, dSq) = rawCells[i];
                        denKeys.Add((gx, gz));
                        var (wx, wz) = Cave.CellToWorld(gx, gz);
                        scored.Add((OnGround(wx, wz), dSq, i));
                    }
                    scored.Sort((a, b) =>
                    {
                        int c = a.DistSq.CompareTo(b.DistSq);
                        return c != 0 ? c : a.Tie.CompareTo(b.Tie);
                    });
                    for (int i = 0; i < scored.Count; i++)
                        denCells.Add(scored[i].Pos);
                }
            }

            float radiusSq = ForestGameTuning.WolfGrassRestRadius * ForestGameTuning.WolfGrassRestRadius;
            var deep = new List<Vector3>();
            var edge = new List<Vector3>();
            var rest = new List<Vector3>();
            for (int i = 0; i < baseCandidates.Count; i++)
            {
                var p = baseCandidates[i];
                if (denKeys.Count > 0 && denKeys.Contains(Cave.WorldToCell(p.x, p.z))) continue;
                float dx = p.x - sx, dz = p.z - sz;
                if (dx * dx + dz * dz <= radiusSq && InTallGrass(p, deep: false))
                {
                    if (InTallGrass(p, deep: true)) deep.Add(p);
                    else edge.Add(p);
                }
                else
                {
                    rest.Add(p);
                }
            }

            var list = new List<Vector3>(denCells.Count + deep.Count + edge.Count + rest.Count);
            list.AddRange(denCells);
            list.AddRange(deep);
            list.AddRange(edge);
            list.AddRange(rest);
            wolfCandidatesBySpot[key] = list;
            return list;
        }

        int patrolToggle = 0;
        for (int i = 0; i < specs.Count; i++)
        {
            var (spec, errandSpot) = specs[i];
            if (errandSpot == ErrandSpot.Patrol && deferPatrolToRuntime) continue;
            ForestSpot target = errandSpot == ErrandSpot.Patrol
                ? (patrolSpots.Count > 0 ? patrolSpots[patrolToggle++ % patrolSpots.Count] : (campSpots.Count > 0 ? campSpots[0] : null))
                : (campSpots.Count > 0 ? campSpots[0] : (patrolSpots.Count > 0 ? patrolSpots[0] : null));
            if (target == null) continue;

            var candidates = CandidatesFor(target, out int chamberId);
            if (spec.Species == Species.Wolf) candidates = WolfCandidatesFor(target, candidates);
            var used = usedBySpot[(target.X, target.Z)];
            var effectiveUsed = used;
            if (spec.Species == Species.Wolf && denUsed.Count > 0)
            {
                effectiveUsed = new List<Vector3>(used.Count + denUsed.Count);
                effectiveUsed.AddRange(used);
                effectiveUsed.AddRange(denUsed);
            }
            var (cx, cz) = Cave.CellToWorld(target.X, target.Z);
            var fallback = Clamp(OnGround(cx, cz), 0.6f);
            var pos = PickForestEnemySpot(candidates, effectiveUsed) ?? fallback;
            used.Add(pos);
            if (DenWorldPos is Vector3 dw && FlatDistance(pos, dw) <= ForestGameTuning.WolfDenRestRadius)
                denUsed.Add(pos);

            float yaw = (float)(spotRng.NextDouble() * 360.0);
            var enemy = Spawn(spec, pos, yaw: yaw);
            enemy.SetDormant(chamberId);
            forestEnemySpots[enemy] = errandSpot;
            forestEnemyCells[enemy] = (target.X, target.Z);
            ForestSpawnedEnemyCount++;
        }
    }

    void SpawnForestWildlife(int seed, (int X, int Z) entCell)
    {
        if (ForestMap == null || Cave == null) return;
        var campSpots = ForestMap.SpotsOf(ForestSpotKind.Camp);
        var campCell = campSpots.Count > 0 ? (campSpots[0].X, campSpots[0].Z) : entCell;
        var wildRng = new System.Random(unchecked(seed * 733 + 91));
        string gameItemId = null;
        int minGameYield = 0;
        var goals = ActiveOuting?.Errand?.Goals;
        if (goals != null)
        {
            for (int i = 0; i < goals.Count; i++)
            {
                var g = goals[i];
                if (g != null && g.Kind == ErrandGoalKind.Game && !string.IsNullOrEmpty(g.ItemId) && g.Count > 0)
                {
                    gameItemId = g.ItemId;
                    minGameYield = Mathf.CeilToInt(g.Count * WildlifeGameTuning.GameGoalSlack);
                    break;
                }
            }
        }
        var placements = gameItemId != null
            ? Wildlife.Place(ForestMap, entCell.X, entCell.Z, campCell.X, campCell.Z, wildRng, gameItemId, minGameYield)
            : Wildlife.Place(ForestMap, entCell.X, entCell.Z, campCell.X, campCell.Z, wildRng);
        for (int i = 0; i < placements.Count; i++)
        {
            var (species, cx, cz) = placements[i];
            var (wx, wz) = Cave.CellToWorld(cx, cz);
            var pos = Clamp(OnGround(wx, wz), 0.6f);
            float yaw = (float)(wildRng.NextDouble() * 360.0);
            var spec = new EnemySpec { Species = species, Seed = wildRng.Next(1, int.MaxValue) };
            var animal = Spawn(spec, pos, yaw: yaw);
            animal.SetDormant(Cave.ChamberAt(cx, cz));
            forestWildlife.Add(animal);
        }
    }

    void SpawnForestHunters(int seed, (int X, int Z) entCell)
    {
        if (ForestMap == null || Cave == null) return;

        bool hasWolf = false;
        foreach (var kv in forestEnemySpots)
            if (kv.Key && kv.Key.Spec != null && kv.Key.Spec.Species == Species.Wolf) { hasWolf = true; break; }
        if (!hasWolf && ActiveOuting?.Errand?.Enemies != null)
            for (int i = 0; i < ActiveOuting.Errand.Enemies.Count; i++)
            {
                var g = ActiveOuting.Errand.Enemies[i];
                if (g != null && g.Species == ErrandSpecies.Wolf && g.Count > 0) { hasWolf = true; break; }
            }
        if (!hasWolf) return;

        var livingPrey = new List<ArenaEnemy>();
        for (int i = 0; i < forestWildlife.Count; i++)
        {
            var a = forestWildlife[i];
            if (a && a.Alive && a.Spec != null && a.Spec.IsPrey) livingPrey.Add(a);
        }
        if (livingPrey.Count == 0) return;

        var hunterRng = new System.Random(unchecked(seed * 977 + 53));
        Shuffle(livingPrey, hunterRng);

        var fireCells = CollectForestFireCells();
        int minEntSq = WildlifeTuning.MinEntranceDistance * WildlifeTuning.MinEntranceDistance;
        int searchCells = Mathf.CeilToInt(WildlifeGameTuning.HunterSpawnMaxDistance / Mathf.Max(0.1f, Cave.CellSize)) + 1;

        for (int h = 0; h < WildlifeGameTuning.HunterWolvesPerMap; h++)
        {
            (int X, int Z)? chosenCell = null;
            for (int pIdx = 0; pIdx < livingPrey.Count && !chosenCell.HasValue; pIdx++)
            {
                var prey = livingPrey[(h + pIdx) % livingPrey.Count];
                var preyCell = Cave.WorldToCell(prey.transform.position.x, prey.transform.position.z);
                int x0 = Math.Max(0, preyCell.X - searchCells);
                int x1 = Math.Min(Cave.Width - 1, preyCell.X + searchCells);
                int z0 = Math.Max(0, preyCell.Z - searchCells);
                int z1 = Math.Min(Cave.Height - 1, preyCell.Z + searchCells);

                var candidates = new List<(int X, int Z)>();
                for (int z = z0; z <= z1; z++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        if (!IsValidHunterCell(ForestMap, x, z) || fireCells.Contains((x, z))) continue;
                        if ((x - entCell.X) * (x - entCell.X) + (z - entCell.Z) * (z - entCell.Z) < minEntSq) continue;
                        var (wx, wz) = Cave.CellToWorld(x, z);
                        float dist = FlatDistance(new Vector3(wx, 0f, wz), prey.transform.position);
                        if (dist >= WildlifeGameTuning.HunterSpawnMinDistance && dist <= WildlifeGameTuning.HunterSpawnMaxDistance)
                            candidates.Add((x, z));
                    }
                }
                if (candidates.Count > 0)
                {
                    Shuffle(candidates, hunterRng);
                    chosenCell = candidates[0];
                }
            }
            if (!chosenCell.HasValue) break;

            var (cx, cz) = chosenCell.Value;
            var (cwx, cwz) = Cave.CellToWorld(cx, cz);
            var pos = Clamp(OnGround(cwx, cwz), 0.6f);
            float yaw = (float)(hunterRng.NextDouble() * 360.0);
            var spec = new EnemySpec { Species = Species.Wolf, Seed = hunterRng.Next(1, int.MaxValue) };
            var wolf = Spawn(spec, pos, yaw: yaw);
            wolf.SetDormant(Cave.ChamberAt(cx, cz));
            wolf.Hunter = true;
            forestHunters.Add(wolf);
        }
    }

    static bool IsValidHunterCell(ForestMap map, int x, int z)
    {
        var nav = map?.Nav;
        if (nav == null || !nav.InBounds(x, z) || nav.Cell(x, z) != CaveCell.Floor) return false;
        if (map.Ground != null)
        {
            var g = map.At(x, z);
            if (g == ForestGround.Shallow || g == ForestGround.Deep || g == ForestGround.Bridge
                || g == ForestGround.Building || g == ForestGround.Fence)
                return false;
        }
        return true;
    }

    int ResolveChamberIdForSpot(ForestSpot spot)
    {
        int cid = Cave.ChamberAt(spot.X, spot.Z);
        if (cid >= 0) return cid;
        int bestId = -1;
        int bestSq = int.MaxValue;
        for (int i = 0; i < Cave.Chambers.Count; i++)
        {
            var ch = Cave.Chambers[i];
            int dx = ch.X - spot.X, dz = ch.Z - spot.Z;
            int sq = dx * dx + dz * dz;
            if (sq < bestSq) { bestSq = sq; bestId = ch.Id; }
        }
        return bestId;
    }

    static Vector3? PickForestEnemySpot(List<Vector3> candidates, List<Vector3> used) =>
        PickCaveEnemySpot(candidates, used, CaveTuningGame.MinEnemySpawnSpread)
        ?? PickCaveEnemySpot(candidates, used, ForestGameTuning.EnemySpawnSpreadFallbackMid)
        ?? PickCaveEnemySpot(candidates, used, ForestGameTuning.EnemySpawnSpreadFallbackMin);

    bool InTallGrass(Vector3 worldPos, bool deep)
    {
        if (ForestMap == null) return false;
        var (x, z) = Cave.WorldToCell(worldPos.x, worldPos.z);
        if (ForestMap.At(x, z) != ForestGround.TallGrass) return false;
        if (!deep) return true;
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if (ForestMap.At(x + dx, z + dz) != ForestGround.TallGrass) return false;
        return true;
    }

    void UpdateForestOuting()
    {
        if (!InForestOuting || Cave == null) return;

        if (ForestIsNight)
        {
            UpdateTorchesBurnAndGround(Time.deltaTime);
        }

        if (!Player || !Player.Alive) { CancelForestPickup(); return; }

        if (ForestOutcome != null) { CancelForestPickup(); return; } // settled: nothing counts any more, however long the panel stays open

        UpdateForestNoiseWolves();
        UpdateForestDefend();
        UpdateForestEscort();
        UpdateForestHerdWolves();
        UpdateForestRankEVerbs();
        UpdateForestGrassRustles();

        float distToEntrance = FlatDistance(Player.transform.position, forestEntranceWorld);
        if (distToEntrance > ErrandRunTuning.ReturnRadiusMetres)
            forestLeftEntrance = true;

        var k = Keyboard.current;
        if (k == null || !Player.InputEnabled || outingState != OutingState.RoomActive || investigateAccuseOpen)
        {
            CancelForestPickup();
            if (IsFishing) EndFishing(null);
            if (k == null || !k.eKey.isPressed) { pickupNeedsRelease = false; fellNeedsRelease = false; siteNeedsRelease = false; }
            return;
        }

        if (!k.eKey.isPressed) { pickupNeedsRelease = false; fellNeedsRelease = false; siteNeedsRelease = false; }

        if (CarryingCargo)
        {
            // Arms full: E only sets the crate down.
            CancelForestFelling();
            if (k.eKey.wasPressedThisFrame && !siteNeedsRelease) SetCargoDown();
            return;
        }

        if (UpdateFishing(k))
        {
            CancelForestFelling();
            return;
        }

        NearestForestInteractable(out int nearPickup, out int nearSite);
        if (activePickupIndex >= 0 || (activeSiteIndex < 0 && nearPickup >= 0))
        {
            CancelForestFelling();
            UpdateForestPickupHold(k, nearPickup);
            return;
        }

        if (activeSiteIndex >= 0 || nearSite >= 0)
        {
            CancelForestFelling();
            UpdateForestSiteHold(k, nearSite);
            return;
        }

        if (UpdateForestLoot(k))
        {
            CancelForestFelling();
            return;
        }

        int dropTorch = ForestIsNight ? NearestDroppedTorch() : -1;
        if (dropTorch >= 0 && !pickupNeedsRelease && !fellNeedsRelease && !siteNeedsRelease && k.eKey.wasPressedThisFrame)
        {
            CancelForestFelling();
            PickupDroppedTorch(dropTorch);
            return;
        }

        if (CanEnterForestCrypt())
        {
            CancelForestFelling();
            if (!pickupNeedsRelease && !fellNeedsRelease && !siteNeedsRelease && (k.eKey.wasPressedThisFrame || WalkingIntoCryptDoor()))
                BeginEnterCryptFromForest();
            return;
        }

        if (CanReturnAtForestEntrance())
        {
            CancelForestFelling();
            if (!pickupNeedsRelease && !fellNeedsRelease && !siteNeedsRelease && k.eKey.wasPressedThisFrame)
                FinishForestOuting(groupFell: false);
            return;
        }

        if (!pickupNeedsRelease && !fellNeedsRelease && !siteNeedsRelease && !IsFelling && TryStartFishingOrDigging(k))
        {
            CancelForestFelling();
            return;
        }

        UpdateForestFelling(k);
    }

    bool CanReturnAtForestEntrance()
    {
        if (!InForestOuting || outingState != OutingState.RoomActive || !Player || !Player.Alive) return false;
        if (FlatDistance(Player.transform.position, forestEntranceWorld) > ErrandRunTuning.ReturnRadiusMetres) return false;
        return forestLeftEntrance || (Time.unscaledTime - outingStartUnscaled) >= ForestGameTuning.ReturnUnlockSeconds;
    }

    int NearestForestPickup()
    {
        if (ForestRun == null || !Player) return -1;
        int best = -1;
        float bestDist = ForestGameTuning.PickupInteractRange;
        var p = Player.transform.position;
        var pickups = ForestRun.Pickups;
        for (int i = 0; i < pickups.Count; i++)
        {
            var pk = pickups[i];
            if (pk.Taken || IsFishItem(pk.ItemId)) continue; // fish are caught with a rod (ArenaBootstrap.Fishing)
            var (wx, wz) = Cave.CellToWorld(pk.Position.X, pk.Position.Z);
            float d = FlatDistance(p, new Vector3(wx, 0f, wz));
            if (d <= bestDist) { bestDist = d; best = i; }
        }
        return best;
    }

    void UpdateForestPickupHold(Keyboard k, int nearPickup)
    {
        if (!k.eKey.isPressed)
        {
            if (activePickupIndex >= 0) CancelForestPickup();
            return;
        }
        if (pickupNeedsRelease) return;
        if (Player.Current != ArenaPlayer.Action.Idle || Player.Cast != null)
        {
            CancelForestPickup(requireRelease: true);
            return;
        }

        if (activePickupIndex < 0)
        {
            if (nearPickup < 0) return;
            activePickupIndex = nearPickup;
            pickupStartPos = Player.transform.position;
            pickupHoldTime = 0f;
        }

        if (activePickupIndex >= ForestRun.Pickups.Count || ForestRun.Pickups[activePickupIndex].Taken)
        {
            CancelForestPickup();
            return;
        }

        var pk = ForestRun.Pickups[activePickupIndex];
        var (wx, wz) = Cave.CellToWorld(pk.Position.X, pk.Position.Z);
        if (FlatDistance(Player.transform.position, pickupStartPos) > ForestGameTuning.PickupCancelMoveDistance
            || FlatDistance(Player.transform.position, new Vector3(wx, 0f, wz)) > ForestGameTuning.PickupInteractRange)
        {
            CancelForestPickup(requireRelease: true);
            return;
        }

        pickupHoldTime += Time.deltaTime;
        if (pickupHoldTime >= ErrandRunTuning.PickupHoldSeconds)
            CompleteForestPickup(activePickupIndex);
    }

    public void CancelForestPickup(bool requireRelease = false)
    {
        activePickupIndex = -1;
        pickupHoldTime = 0f;
        if (requireRelease) pickupNeedsRelease = true;
        CancelForestSiteHold(requireRelease);
        if (activeFellPropIndex >= 0)
            CancelForestFelling(requireRelease, requireRelease ? "Tala interrumpida" : null);
        else if (requireRelease)
            fellNeedsRelease = true;
    }

    public void CancelForestFelling(bool requireRelease = false, string reason = null)
    {
        bool wasFelling = activeFellPropIndex >= 0;
        activeFellPropIndex = -1;
        fellHoldTime = 0f;
        fellDuration = 0f;
        nextAxeSoundAt = 0f;
        if (requireRelease) fellNeedsRelease = true;
        if (wasFelling && !string.IsNullOrEmpty(reason)) Note(reason);
    }

    bool InForestCombatAlert =>
        (Player && !RestRules.CanCraftOrGather(Player.InAlert)) || HighestPlayerPerception == Awareness.Alert;

    static string NeedAxeLine => Loc.T("Necesitas un hacha de leñador", "You need a logging axe");

    // The nearest standing tree in reach that the player faces. Facing matters: beside a fresh stump, a tree behind or to
    // the side used to offer itself, and it looked as if the stump could be felled again.
    int NearestFellableTree()
    {
        if (ForestMap == null || Cave == null || !Player) return -1;
        int best = -1;
        float range = ForestGameTuning.FellInteractRange;
        float bestDist = range;
        var p = Player.transform.position;
        var forward = Player.Forward;
        var cam = GraphicsApplier.ActiveCamera;
        float minDot = ForestGameTuning.FellFacingMinDot;
        if (cam)
        {
            var cf = cam.transform.forward;
            // Looking down at the ground is not aiming at a trunk.
            if (cf.y < ForestGameTuning.FellMaxLookDownY) return -1;
            var flat = new Vector3(cf.x, 0f, cf.z);
            if (flat.sqrMagnitude > 1e-4f) { forward = flat.normalized; minDot = ForestGameTuning.FellAimMinDot; } // narrow cone around where the camera points
        }
        var props = ForestMap.Props;
        for (int i = 0; i < props.Count; i++)
        {
            var prop = props[i];
            if (!FellingRules.IsFellable(prop) || !Cave.InBounds(prop.X, prop.Z)) continue;
            var (wx, wz) = Cave.CellToWorld(prop.X, prop.Z);
            if (Mathf.Abs(wx - p.x) > range || Mathf.Abs(wz - p.z) > range) continue;
            float d = FlatDistance(p, new Vector3(wx, 0f, wz));
            if (d > bestDist) continue;
            if (d > 1e-3f && ((wx - p.x) * forward.x + (wz - p.z) * forward.z) / d < minDot) continue;
            if (!HasReachableAdjacentCell(p, prop.X, prop.Z)) continue;
            bestDist = d;
            best = i;
        }
        return best;
    }

    bool HasReachableAdjacentCell(Vector3 fromWorld, int cellX, int cellZ)
    {
        for (int d = 0; d < ForestDir8.Length; d++)
        {
            int nx = cellX + ForestDir8[d].dx;
            int nz = cellZ + ForestDir8[d].dz;
            if (!Cave.Walkable(nx, nz)) continue;
            var (nwx, nwz) = Cave.CellToWorld(nx, nz);
            if (HasClearLine(fromWorld, new Vector3(nwx, 0f, nwz))) return true;
        }
        return false;
    }

    // Companions do not fell trees; only the player holds E to chop standing trees.
    void UpdateForestFelling(Keyboard k)
    {
        if (!k.eKey.isPressed)
        {
            if (activeFellPropIndex >= 0) CancelForestFelling();
            return;
        }
        if (fellNeedsRelease || pickupNeedsRelease || siteNeedsRelease) return;

        if (ActiveOuting != null && !ActiveOuting.HasAxe)
        {
            CancelForestFelling();
            if (k.eKey.wasPressedThisFrame && NearestFellableTree() >= 0)
            {
                Note(NeedAxeLine);
                Floating(Player.transform.position + Player.Forward * 1.1f + Vector3.up * 0.4f, NeedAxeLine, UiTheme.WarningColor);
            }
            return;
        }

        if (Player.Current != ArenaPlayer.Action.Idle || Player.Cast != null)
        {
            CancelForestFelling(requireRelease: true);
            return;
        }

        if (activeFellPropIndex < 0)
        {
            int target = NearestFellableTree();
            if (target < 0) return;
            if (InForestCombatAlert)
            {
                if (k.eKey.wasPressedThisFrame)
                {
                    Note("En alerta: no puedes talar");
                    Floating(Player.transform.position + Player.Forward * 1.1f + Vector3.up * 0.4f, "En alerta: no puedes talar", UiTheme.WarningColor);
                }
                return;
            }
            var prop = ForestMap.Props[target];
            var (wx, wz) = Cave.CellToWorld(prop.X, prop.Z);
            activeFellPropIndex = target;
            fellStartPos = Player.transform.position;
            fellTreeWorld = OnGround(wx, wz);
            fellHoldTime = 0f;
            fellDuration = FellingRules.FellSeconds(PlayerWoodcuttingLevel);
            nextAxeSoundAt = Time.time;
            swing.Restart(PlayerWoodcuttingLevel);
        }

        if (activeFellPropIndex >= ForestMap.Props.Count || !FellingRules.IsFellable(ForestMap.Props[activeFellPropIndex]))
        {
            CancelForestFelling();
            return;
        }

        if (FlatDistance(Player.transform.position, fellStartPos) > ForestGameTuning.FellCancelMoveDistance
            || FlatDistance(Player.transform.position, fellTreeWorld) > ForestGameTuning.FellInteractRange)
        {
            CancelForestFelling(requireRelease: true, reason: "Tala cancelada");
            return;
        }

        // Felling strikes are loud enough for nearby hostiles to hear, like mining.
        Player.MarkActionNoise();
        if (Time.time >= nextAxeSoundAt)
        {
            if (Fx)
            {
                Vector3 dir = Player.transform.position - fellTreeWorld;
                dir.y = 0f;
                dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.up;
                GameAudio.Next(Snd.WoodChop); // the axe on the trunk instead of a blow on flesh
                Fx.Impact(fellTreeWorld + Vector3.up * 0.9f, dir, heavy: false, slime: false, Element.None);
            }
            nextAxeSoundAt = Time.time + ForestGameTuning.AxeSwingIntervalSeconds;
        }

        fellHoldTime += Time.deltaTime + SwingGain(ForestGameTuning.AxeSwingIntervalSeconds, fellDuration, fellTreeWorld + Vector3.up * 0.9f, () =>
        {
            if (!Fx) return;
            GameAudio.Next(Snd.WoodChop);
            Fx.Impact(fellTreeWorld + Vector3.up * 0.9f, (Player.transform.position - fellTreeWorld).normalized, heavy: true, slime: false, Element.None);
        });
        if (fellHoldTime >= fellDuration)
            CompleteForestFelling(activeFellPropIndex);
    }

    bool CompleteForestFelling(int propIndex)
    {
        if (!InForestOuting || ForestMap == null || ForestRun == null || Cave == null) return false;
        if (propIndex < 0 || propIndex >= ForestMap.Props.Count) return false;
        var prop = ForestMap.Props[propIndex];
        if (!FellingRules.IsFellable(prop)) return false;

        var (wx, wz) = Cave.CellToWorld(prop.X, prop.Z);
        var treeWorld = OnGround(wx, wz);

        // shortcut: felled tree cell stays non-walkable in ForestMap.Nav (stump blocks movement like the trunk did).
        if (forestTreeVisuals != null)
        {
            if (!forestTreeVisuals.FellTree(propIndex)) return false;
        }
        else
        {
            prop.Kind = ForestPropKind.TreeStump;
        }
        felledTreeCount++;

        if (Fx)
        {
            Vector3 dir = Player ? Player.transform.position - treeWorld : Vector3.up;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.up;
            Fx.Impact(treeWorld + Vector3.up * 0.8f, dir, heavy: true, slime: false, Element.None);
            Fx.Dust(treeWorld, 10);
        }

        ForestRun.AddGathered(FellingTuning.WoodItemId, FellingTuning.WoodUnitsPerTree);
        string desc = FormatItemCount(FellingTuning.WoodItemId, FellingTuning.WoodUnitsPerTree);
        Floating(treeWorld + Vector3.up * 0.8f, $"+{desc}", ForestGameTuning.FellBarColor);
        Note($"Talado: {desc}");

        bool isTest = ActiveOuting == null || ActiveOuting.IsTest;
        if (!isTest)
        {
            int levelBefore = PlayerWoodcuttingLevel;
            int woodXp = FellingTuning.WoodcutterXpPerTree;
            if (woodXp > 0)
            {
                sessionWoodcuttingExperience += woodXp;
                PendingBossWoodcuttingExperience += woodXp;
            }
            int levelAfter = PlayerWoodcuttingLevel;
            if (levelAfter > levelBefore)
            {
                string levelUpLine = $"{DisplayText.Of(GatherJob.Woodcutter)} nivel {levelAfter}";
                Note(levelUpLine);
                Floating(treeWorld + Vector3.up * 1.15f, levelUpLine, UiTheme.AccentColor);
                Banner(levelUpLine, 2.5f);
            }
        }

        TrySpawnFellingNoiseWolves(prop.X, prop.Z, treeWorld);
        CancelForestFelling(requireRelease: true);
        return true;
    }

    int CountAliveNoiseWolves()
    {
        forestNoiseWolves.RemoveWhere(e => !e || !e.Alive);
        return forestNoiseWolves.Count;
    }

    void TrySpawnFellingNoiseWolves(int treeX, int treeZ, Vector3 treeWorld)
    {
        int earlier = forestFellStreak.RecordFell(Time.timeAsDouble);
        int aliveWolves = CountAliveNoiseWolves();
        int seed = unchecked((ActiveOuting?.Seed ?? 1) * 7919 ^ (treeX * 193) ^ (treeZ * 389) ^ (felledTreeCount * 101));
        var wolfRng = new System.Random(seed);

        int toSpawn = FellingRules.RollWolfSpawnCount(earlier, aliveWolves, wolfRng, forceTrigger: ForceFellingWolfRollForTest);
        if (toSpawn <= 0 || !Player) return;

        var playerCell = Cave.WorldToCell(Player.transform.position.x, Player.transform.position.z);
        var fireCells = CollectForestFireCells();

        var cells = FellingRules.PickWolfSpawnCells(Cave, (treeX, treeZ), playerCell, toSpawn, wolfRng, fireCells);
        if (cells.Count == 0) return;

        var searchCell = Cave.NearestWalkable(treeX, treeZ, 2);
        Vector3 searchPos;
        if (searchCell.HasValue)
        {
            var (swx, swz) = Cave.CellToWorld(searchCell.Value.X, searchCell.Value.Z);
            searchPos = OnGround(swx, swz);
        }
        else
        {
            searchPos = treeWorld;
        }

        int spawned = 0;
        for (int i = 0; i < cells.Count; i++)
        {
            var (cx, cz) = cells[i];
            var (wx, wz) = Cave.CellToWorld(cx, cz);
            var spawnPos = OnGround(wx, wz);
            var toTree = searchPos - spawnPos;
            float yaw = toTree.sqrMagnitude > 1e-4f ? Mathf.Atan2(toTree.x, toTree.z) * Mathf.Rad2Deg : 0f;
            var spec = FellingRules.CreateWolfSpec(wolfRng);
            var wolf = Spawn(spec, spawnPos, yaw: yaw);
            wolf.SetDormant(Cave.ChamberAt(cx, cz));
            wolf.ReceiveAlarm(searchPos, immediateAlert: false, fromPlayer: false);
            forestNoiseWolves.Add(wolf);
            forestNoiseWolfTargets[wolf] = searchPos;
            spawned++;
        }

        if (spawned > 0)
            Note(spawned == 1 ? "El ruido atrajo a un lobo" : $"El ruido atrajo a {spawned} lobos");
    }

    void UpdateForestNoiseWolves()
    {
        if (forestNoiseWolfTargets.Count == 0) return;
        List<ArenaEnemy> done = null;
        foreach (var pair in forestNoiseWolfTargets)
        {
            var wolf = pair.Key;
            var target = pair.Value;
            if (!wolf || !wolf.Alive || !wolf.Dormant || FlatDistance(wolf.transform.position, target) <= ForestGameTuning.WolfSearchArriveRadius)
            {
                done ??= new List<ArenaEnemy>();
                done.Add(wolf);
                continue;
            }
            if (wolf.AlertLevel < SenseTuning.AlarmSuspicion)
                wolf.ReceiveAlarm(target, immediateAlert: false, fromPlayer: false);
        }
        if (done != null)
            for (int i = 0; i < done.Count; i++)
                forestNoiseWolfTargets.Remove(done[i]);
    }

    bool CompleteForestPickup(int index)
    {
        if (ForestRun == null || index < 0 || index >= ForestRun.Pickups.Count) return false;
        var pk = ForestRun.Pickups[index];
        if (!ForestRun.Take(index)) return false;
        GameAudio.Play(Snd.Pickup);

        if (index < forestPickupVisuals.Length && forestPickupVisuals[index])
        {
            Destroy(forestPickupVisuals[index]);
            forestPickupVisuals[index] = null;
        }

        string desc = FormatItemCount(pk.ItemId, pk.Units);
        var (wx, wz) = Cave.CellToWorld(pk.Position.X, pk.Position.Z);
        Floating(OnGround(wx, wz, 0.8f), $"+{desc}", ForestGameTuning.PickupFloaterColor);
        string pastVerb = pk.Carcass ? "Despellejado" : IsGatherItem(pk.ItemId) ? "Juntado" : "Recogido";
        Note($"{pastVerb}: {desc}");
        CancelForestPickup(requireRelease: true);
        return true;
    }

    void OnForestEnemyKilled(ArenaEnemy e)
    {
        if (!InForestOuting || ForestRun == null || ForestOutcome != null || e == null) return;
        forestNoiseWolves.Remove(e);
        forestNoiseWolfTargets.Remove(e);
        forestWildlife.Remove(e);
        forestHunters.Remove(e);
        if (e.Spec != null && e.Spec.IsPrey)
        {
            var (itemId, units) = Wildlife.Yield(e.Spec.Species);
            var cell = Cave != null ? Cave.WorldToCell(e.transform.position.x, e.transform.position.z) : (0, 0);
            int pickupIdx = ForestRun.AddPickup(itemId, units, cell);
            if (pickupIdx >= forestPickupVisuals.Length)
                Array.Resize(ref forestPickupVisuals, pickupIdx + 1);
            forestPickupVisuals[pickupIdx] = e.gameObject;
            return;
        }
        if (e.Spec != null && e.Spec.Species == Species.Bear && Cave != null)
        {
            // The felled bear stays where it fell, to be skinned: its hide, claws and meat in one go.
            var at = Cave.WorldToCell(e.transform.position.x, e.transform.position.z);
            int lootIdx = ForestRun.AddLoot(ErrandRunRules.BearCarcass((at.X, at.Z)));
            if (lootIdx >= forestLootVisuals.Length) Array.Resize(ref forestLootVisuals, lootIdx + 1);
            forestLootVisuals[lootIdx] = e.gameObject;
        }
        if (forestEnemySpots.Remove(e, out var spot))
            ForestRun.EnemyDown(spot);
    }

    void FinishForestOuting(bool groupFell)
    {
        if (!InForestOuting || ForestRun == null || ForestOutcome != null) return;
        CancelForestPickup();
        if (investigateAccuseOpen)
        {
            investigateAccuseOpen = false;
            if (Player) Player.InputEnabled = false;
        }
        // The Boss falling fails the errand (DECISIONES 2026-11-26), but what was gathered is lost only if the whole group fell
        // (ErrandBoardTuning.ComputeSurplus): companions still standing carry it back.
        forestGroupFell = groupFell && !Array.Exists(Party, p => p && p.Alive);
        ForestOutcome = ForestRun.Evaluate(groupFell, expired: false);
        outingState = ForestOutcome.Result == ErrandResult.Failed ? OutingState.Lost : OutingState.Won;
        if (Player) Player.InputEnabled = false;
        foreach (var e in Enemies)
            if (e) e.Passive = true; // he cannot defend himself behind the panel: nobody strikes any more
        Cursor.lockState = CursorLockMode.None;
        bool isTest = ActiveOuting == null || ActiveOuting.IsTest;
        if (!isTest)
        {
            nextOutingStepAt = Time.unscaledTime + OutingTuning.ReturnDelaySeconds;
            Note($"Encargo terminado: {ResultWordTitle(ForestOutcome.Result)} · Paga: {Currency.Format(ForestOutcome.Pay)}");
        }
        else
        {
            Note($"Encargo terminado: {ResultWordTitle(ForestOutcome.Result)} · Paga: {Currency.Format(ForestOutcome.Pay)} (de prueba, no se cobra)");
        }
    }

    // ---------- Forest HUD and Result Panel ----------

    void DrawForestHud(float w, float h, float s, out float topRightBottom)
    {
        var errand = ActiveOuting.Errand;
        float dist = Player ? FlatDistance(Player.transform.position, forestEntranceWorld) : 0f;
        string header = string.IsNullOrEmpty(ForestZonePlace)
            ? errand.Title
            : $"{errand.Title} · {ForestZonePlace}";
        topRightBottom = DrawTopRightLine(header, w, s);

        string goalsLine = FormatForestGoalsInline();
        string repairMat = FormatRepairMaterialsSuffix();
        string goalAndCarry = string.IsNullOrEmpty(repairMat)
            ? goalsLine
            : (string.IsNullOrEmpty(goalsLine) ? repairMat : $"{goalsLine} · {repairMat}");
        string pen = PenDirectionText() ?? FirstClueText();
        if (pen != null) goalAndCarry = string.IsNullOrEmpty(goalAndCarry) ? pen : $"{goalAndCarry} · {pen}";
        string progressText = string.IsNullOrEmpty(goalAndCarry)
            ? Loc.T($"Entrada a {dist:0} m", $"Entrance {dist:0} m")
            : Loc.T($"{goalAndCarry} · Entrada a {dist:0} m", $"{goalAndCarry} · Entrance {dist:0} m");
        topRightBottom = DrawTopRightLine(progressText, w, s, topRightBottom + Mathf.Round(4f * s));

        if (defendSiteIndex >= 0)
        {
            int hpCur = Mathf.CeilToInt(defendPointHealth);
            int hpMax = Mathf.CeilToInt(ErrandSiteTuning.DefendPointHealth);
            string status = defendLost ? Loc.T($"Portón caído ({hpCur}/{hpMax})", $"Gate fallen ({hpCur}/{hpMax})") : Loc.T($"Portón: {hpCur}/{hpMax}", $"Gate: {hpCur}/{hpMax}");
            topRightBottom = DrawTopRightLine(status, w, s, topRightBottom + Mathf.Round(4f * s));
            float barW = Mathf.Round(170f * s), barH = Mathf.Round(10f * s);
            var barRect = new Rect(w - barW - Mathf.Round(10f * s), topRightBottom + Mathf.Round(3f * s), barW, barH);
            float ratio = Mathf.Clamp01(defendPointHealth / ErrandSiteTuning.DefendPointHealth);
            shownBars[DefendHpBarId] = ratio;
            DrawFancyBar(barRect, DefendHpBarId, ratio, ErrandSiteTuning.DefendBarColor, $"{hpCur}/{hpMax}", ticks: false, isHealth: true);
            topRightBottom = barRect.yMax;
        }
        else
        {
            shownBars.Remove(DefendHpBarId);
        }

        if (forestSiteVisuals != null && forestSiteVisuals.HasEscort)
        {
            int hpCur = Mathf.CeilToInt(escortHealth);
            int hpMax = Mathf.CeilToInt(EscortMaxHealth);
            string status = escortLost ? Loc.T("Escolta fallida", "Escort failed") : Loc.T($"Salud de tu escolta: {hpCur}/{hpMax}", $"Escort HP: {hpCur}/{hpMax}");
            topRightBottom = DrawTopRightLine(status, w, s, topRightBottom + Mathf.Round(4f * s));
            float barW = Mathf.Round(170f * s), barH = Mathf.Round(10f * s);
            var barRect = new Rect(w - barW - Mathf.Round(10f * s), topRightBottom + Mathf.Round(3f * s), barW, barH);
            float ratio = Mathf.Clamp01(escortHealth / EscortMaxHealth);
            shownBars[EscortHpBarId] = ratio;
            DrawFancyBar(barRect, EscortHpBarId, ratio, HealthGreen, $"{hpCur}/{hpMax}", ticks: false, isHealth: true);
            topRightBottom = barRect.yMax;
        }
        else
        {
            shownBars.Remove(EscortHpBarId);
        }

        string rankELine = RankEVerbsStatusLine();
        if (!string.IsNullOrEmpty(rankELine))
            topRightBottom = DrawTopRightLine(rankELine, w, s, topRightBottom + Mathf.Round(4f * s));

        if (investigateClueLog.Count > 0)
        {
            string logText = Loc.T("Pistas:\n", "Clues:\n") + string.Join("\n", investigateClueLog);
            topRightBottom = DrawTopRightLine(logText, w, s, topRightBottom + Mathf.Round(4f * s));
        }

        if (investigateAccuseOpen)
        {
            DrawInvestigateAccusePanel(w, h, s);
            return;
        }

        if (outingState != OutingState.RoomActive || ForestOutcome != null || IsTakingPickup || IsInteractingWithSite || IsFelling || IsFishing || activeWormSpot >= 0) return;

        if (CarryingCargo)
        {
            DrawInteractPrompt(w, h, s, Loc.T("E: soltar la carga", "E: drop cargo"));
            return;
        }

        NearestForestInteractable(out int nearPickup, out int nearSite);
        if (nearPickup >= 0)
        {
            var pk = ForestRun.Pickups[nearPickup];
            string prompt = pk.Carcass
                ? Loc.T("Mantén E para despellejar", "Hold E to skin")
                : IsGatherItem(pk.ItemId)
                    ? Loc.T("Mantén E para juntar", "Hold E to gather")
                    : Loc.T("Mantén E para recoger", "Hold E to pick up");
            DrawInteractPrompt(w, h, s, prompt);
        }
        else if (nearSite >= 0)
        {
            DrawInteractPrompt(w, h, s, SiteInteractPrompt(nearSite));
        }
        else if (NearestForestLoot() is int nearLoot && nearLoot >= 0)
        {
            DrawInteractPrompt(w, h, s, LootPrompt(nearLoot));
        }
        else if (ForestIsNight && NearestDroppedTorch() >= 0)
        {
            DrawInteractPrompt(w, h, s, PickUpTorchPrompt);
        }
        else if (CanEnterForestCrypt())
        {
            DrawInteractPrompt(w, h, s, Loc.T("E: bajar a la cripta", "E: descend into the crypt"));
        }
        else if (CanReturnAtForestEntrance())
        {
            var preview = ForestRun.Evaluate(groupFell: false, expired: false);
            DrawInteractPrompt(w, h, s, Loc.T($"E: volver al gremio (así: {ResultWordLower(preview.Result)})", $"E: return to guild (status: {ResultWordLower(preview.Result)})"));
        }
        else if ((WormPrompt() ?? FishingPrompt()) is string fishPrompt)
        {
            DrawInteractPrompt(w, h, s, fishPrompt);
        }
        else if (NearestFellableTree() >= 0)
        {
            string prompt = ActiveOuting != null && !ActiveOuting.HasAxe
                ? NeedAxeLine
                : InForestCombatAlert
                    ? Loc.T("En alerta: no puedes talar", "In combat: cannot chop")
                    : Loc.T("Mantén E para talar", "Hold E to chop");
            DrawInteractPrompt(w, h, s, prompt);
        }
    }

    void DrawPickupBar(float w, float h, float s)
    {
        if (!InForestOuting || !IsTakingPickup || activePickupIndex >= ForestRun.Pickups.Count)
        {
            shownBars.Remove(PickupBarId);
            DrawSiteBar(w, h, s);
            return;
        }
        shownBars.Remove(SiteBarId);
        shownBars.Remove(FellBarId);
        var pk = ForestRun.Pickups[activePickupIndex];
        float fraction = PickupProgress;
        float remaining = PickupRemainingSeconds;

        float labelW = Mathf.Round(CastLabelWidth * s);
        float labelH = Mathf.Round(CastLabelHeight * s);
        float barW = Mathf.Round(CastBarWidth * s);
        float barH = Mathf.Round(CastBarHeight * s);
        float labelY = h * 0.5f + Mathf.Round(CastBarOffsetY * s);
        float barY = labelY + labelH + Mathf.Round(CastLabelGap * s);

        string verb = pk.Carcass ? Loc.T("Despellejando…", "Skinning…") : IsGatherItem(pk.ItemId) ? Loc.T("Juntando…", "Gathering…") : Loc.T("Recogiendo…", "Collecting…");
        string title = $"{verb} {ItemShortName(pk.ItemId)}";
        var labelRect = new Rect(w * 0.5f - labelW * 0.5f, labelY, labelW, labelH);
        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(labelRect.x + 1f, labelRect.y + 1f, labelRect.width, labelRect.height), title, centred);
        GUI.color = UiTheme.TextColor;
        GUI.Label(labelRect, title, centred);
        GUI.color = prev;

        shownBars[PickupBarId] = fraction;
        var barRect = new Rect(w * 0.5f - barW * 0.5f, barY, barW, barH);
        DrawFancyBar(barRect, PickupBarId, fraction, ForestGameTuning.PickupBarColor, $"{remaining:0.0} s", ticks: false, isHealth: false);
    }

    void DrawFellBar(float w, float h, float s)
    {
        if (!InForestOuting || !IsFelling || ForestMap == null || activeFellPropIndex >= ForestMap.Props.Count)
        {
            shownBars.Remove(FellBarId);
            return;
        }
        var prop = ForestMap.Props[activeFellPropIndex];
        float fraction = FellProgress;
        float remaining = FellRemainingSeconds;

        float labelW = Mathf.Round(CastLabelWidth * s);
        float labelH = Mathf.Round(CastLabelHeight * s);
        float barW = Mathf.Round(CastBarWidth * s);
        float barH = Mathf.Round(CastBarHeight * s);
        float labelY = h * 0.5f + Mathf.Round(CastBarOffsetY * s);
        float barY = labelY + labelH + Mathf.Round(CastLabelGap * s);

        string treeWord = prop.Kind == ForestPropKind.Pine ? Loc.T("pino", "pine") : Loc.T("árbol", "tree");
        string title = Loc.T($"Talando… {treeWord}", $"Chopping… {treeWord}");
        var labelRect = new Rect(w * 0.5f - labelW * 0.5f, labelY, labelW, labelH);
        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(labelRect.x + 1f, labelRect.y + 1f, labelRect.width, labelRect.height), title, centred);
        GUI.color = UiTheme.TextColor;
        GUI.Label(labelRect, title, centred);
        GUI.color = prev;

        shownBars[FellBarId] = fraction;
        var barRect = new Rect(w * 0.5f - barW * 0.5f, barY, barW, barH);
        DrawFancyBar(barRect, FellBarId, fraction, ForestGameTuning.FellBarColor, $"{remaining:0.0} s", ticks: false, isHealth: false);
        DrawSwing(barRect);
    }

    void DrawForestResultPanel(float w, float h, float s)
    {
        if (!InForestOuting || ForestOutcome == null || ForestRun == null) return;
        var errand = ForestRun.Errand;
        var done = ForestRun.Done;

        float panelW = Mathf.Min(Mathf.Round(ForestGameTuning.ResultPanelWidth * s), w - Mathf.Round(40f * s));
        float pad = Mathf.Round(ForestGameTuning.ResultPanelPadding * s);
        float innerW = panelW - pad * 2f;
        float gap = Mathf.Round(ForestGameTuning.ResultLineGap * s);

        var goalLines = new List<string>(errand.Goals.Count);
        for (int i = 0; i < errand.Goals.Count; i++)
            goalLines.Add(ErrandGoalProgressLine(errand.Goals[i], done[i], errand));

        bool isTest = ActiveOuting == null || ActiveOuting.IsTest;
        string resultLabel = ResultWordTitle(ForestOutcome.Result);
        string payLine = isTest
            ? Loc.T($"Paga: {Currency.Format(ForestOutcome.Pay)} (de prueba, no se cobra)", $"Pay: {Currency.Format(ForestOutcome.Pay)} (test run, unpaid)")
            : Loc.T($"Paga: {Currency.Format(ForestOutcome.Pay)}", $"Pay: {Currency.Format(ForestOutcome.Pay)}");
        string footerLine = isTest ? Loc.T("J: bosque · M: pradera · Esc: volver", "J: forest · M: meadow · Esc: back") : Loc.T("Enter: volver al gremio", "Enter: return to guild");

        float titleH = Mathf.Ceil(UiTheme.WindowTitle.CalcHeight(new GUIContent(errand.Title), innerW));
        float resH = Mathf.Ceil(big.CalcHeight(new GUIContent(resultLabel), innerW));
        float goalsH = 0f;
        for (int i = 0; i < goalLines.Count; i++)
            goalsH += Mathf.Ceil(UiTheme.WindowText.CalcHeight(new GUIContent(goalLines[i]), innerW)) + gap * 0.5f;
        float payH = Mathf.Ceil(UiTheme.WindowText.CalcHeight(new GUIContent(payLine), innerW));
        float footH = Mathf.Ceil(UiTheme.WindowSmall.CalcHeight(new GUIContent(footerLine), innerW));
        string lootLine = ForestLootSummary(lost: forestGroupFell);
        float lootH = string.IsNullOrEmpty(lootLine) ? 0f : Mathf.Ceil(UiTheme.WindowText.CalcHeight(new GUIContent(lootLine), innerW)) + gap * 0.5f;

        float panelH = pad * 2f + titleH + resH + goalsH + lootH + payH + footH + gap * 5f;
        var panelRect = new Rect(w * 0.5f - panelW * 0.5f, h * 0.5f - panelH * 0.5f, panelW, panelH);

        GUI.Box(panelRect, GUIContent.none, UiTheme.Window);

        float y = panelRect.y + pad;
        Color prev = GUI.color;

        GUI.color = UiTheme.TextColor;
        GUI.Label(new Rect(panelRect.x + pad, y, innerW, titleH), errand.Title, UiTheme.WindowTitle);
        y += titleH + gap;

        GUI.color = ForestOutcome.Result switch
        {
            ErrandResult.Completed => ForestGameTuning.ResultCompletedColor,
            ErrandResult.Partial => ForestGameTuning.ResultPartialColor,
            _ => ForestGameTuning.ResultFailedColor,
        };
        GUI.Label(new Rect(panelRect.x + pad, y, innerW, resH), resultLabel, big);
        y += resH + gap * 1.5f;

        GUI.color = UiTheme.TextColor;
        for (int i = 0; i < goalLines.Count; i++)
        {
            float lh = Mathf.Ceil(UiTheme.WindowText.CalcHeight(new GUIContent(goalLines[i]), innerW));
            GUI.Label(new Rect(panelRect.x + pad, y, innerW, lh), goalLines[i], UiTheme.WindowText);
            y += lh + gap * 0.5f;
        }
        if (lootH > 0f)
        {
            GUI.Label(new Rect(panelRect.x + pad, y, innerW, lootH), lootLine, UiTheme.WindowText);
            y += lootH;
        }
        y += gap;

        GUI.color = UiTheme.AccentColor;
        GUI.Label(new Rect(panelRect.x + pad, y, innerW, payH), payLine, UiTheme.WindowText);
        y += payH + gap * 1.5f;

        GUI.color = UiTheme.TextColor;
        GUI.Label(new Rect(panelRect.x + pad, y, innerW, footH), footerLine, centred);
        GUI.color = prev;
    }

    // ---------- Spanish text helpers ----------

    static string ResolveZonePlaceName(ErrandLibrary lib, ErrandMap map, ErrandZone zone)
    {
        if (zone == null || string.IsNullOrWhiteSpace(zone.Root)) return "";
        if (map?.Provides != null)
        {
            for (int p = 0; p < PlaceTagPriority.Length; p++)
            {
                string tag = PlaceTagPriority[p];
                bool hasTag = false;
                for (int i = 0; i < map.Provides.Count; i++)
                    if (string.Equals(map.Provides[i], tag, StringComparison.OrdinalIgnoreCase)) { hasTag = true; break; }
                if (!hasTag) continue;
                var place = lib.FindPlace(tag);
                if (place != null) return Capitalize(place.Name.Replace("{root}", zone.Root));
            }
        }
        return zone.Root;
    }

    // While sheep are still loose: how far the corral is and which way, from where the player looks (it was not found, 2026-12-07).
    string PenDirectionText()
    {
        if (!Player || !forestSiteVisuals || ForestRun?.Errand?.Goals == null) return null;
        bool herdLeft = false;
        for (int i = 0; i < ForestRun.Errand.Goals.Count; i++)
        {
            var g = ForestRun.Errand.Goals[i];
            if (g != null && g.Kind == ErrandGoalKind.Herd && ForestRun.Done[i] < g.Count) { herdLeft = true; break; }
        }
        if (!herdLeft || !System.Linq.Enumerable.Any(ForestRun.Sites, x => x.Kind == ErrandGoalKind.Herd && !x.Done && !x.Lost)) return null; // none left to bring in
        string way = WayTo(forestSiteVisuals.PenWorldCenter);
        return way == null ? null : Loc.T($"Corral a {way}", $"Pen {way}");
    }

    // The poster says where the trail starts; the prints lead from one clue to the next.
    string FirstClueText()
    {
        if (ForestRun == null || ForestRun.NextClue != 0 || !TryGetTrackSiteWorld(0, out var place)) return null;
        string way = WayTo(place);
        return way == null ? null : Loc.T($"El rastro empieza a {way}", $"The trail starts {way}");
    }

    // "120 m, a la derecha": how far a place is and on which side of where the player looks; null when it is unknown or right here.
    string WayTo(Vector3 place)
    {
        if (!Player || place == Vector3.zero) return null;
        Vector3 to = place - Player.transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.01f) return null;
        Vector3 look = Player.View ? Player.View.transform.forward : Player.transform.forward;
        look.y = 0f;
        float angle = Vector3.SignedAngle(look, to, Vector3.up);
        string side = Mathf.Abs(angle) <= 45f ? Loc.T("adelante", "ahead") : Mathf.Abs(angle) >= 135f ? Loc.T("atrás", "behind") : angle > 0f ? Loc.T("a la derecha", "to the right") : Loc.T("a la izquierda", "to the left");
        return Loc.T($"{to.magnitude:0} m, {side}", $"{to.magnitude:0} m {side}");
    }

    string FormatForestGoalsInline()
    {
        if (ForestRun?.Errand?.Goals == null || ForestRun.Errand.Goals.Count == 0) return "";
        var done = ForestRun.Done;
        var parts = new List<string>(ForestRun.Errand.Goals.Count);
        for (int i = 0; i < ForestRun.Errand.Goals.Count; i++)
        {
            var g = ForestRun.Errand.Goals[i];
            parts.Add(g.Kind == ErrandGoalKind.Investigate && ForestRun.AllCluesExamined() && !ForestRun.HasAccused
                ? Loc.T($"Pistas {g.Count}/{g.Count}: acusa a un sospechoso", $"Clues {g.Count}/{g.Count}: accuse a suspect")
                : $"{GoalLabelSpanish(g, ForestRun.Errand)} {done[i]}/{g.Count}");
        }
        return string.Join(" · ", parts);
    }

    public static string ErrandGoalLabel(ErrandGoal goal, Errand errand = null) => GoalLabelSpanish(goal, errand);

    public static string ErrandGoalProgressLine(ErrandGoal goal, int doneCount, Errand errand = null)
    {
        string label = GoalLabelSpanish(goal, errand);
        string sep = goal?.Kind == ErrandGoalKind.Game ? " " : ": ";
        return $"{label}{sep}{doneCount}/{goal?.Count ?? 0}";
    }

    static string GoalLabelSpanish(ErrandGoal goal, Errand errand = null)
    {
        if (goal == null) return "";
        switch (goal.Kind)
        {
            case ErrandGoalKind.Clear:
                return goal.Spot == ErrandSpot.Camp ? CampLabel(errand) : Loc.T("Patrulla", "Patrol");
            case ErrandGoalKind.Herd:
                return Loc.T("Ovejas en el corral", "Sheep penned");
            case ErrandGoalKind.Free:
                return Loc.T("Cautivos liberados", "Captives freed");
            case ErrandGoalKind.Repair:
                return Loc.T("Tramos reparados", "Sections repaired");
            case ErrandGoalKind.Track:
                return Loc.T("Rastros", "Tracks");
            case ErrandGoalKind.Defend:
                return Loc.T("Oleadas", "Waves");
            case ErrandGoalKind.Escort:
                return Loc.T("Escolta a salvo", "Escort safe");
            case ErrandGoalKind.Investigate:
                return Loc.T("Pistas", "Clues");
            case ErrandGoalKind.Nest:
                return Loc.T("Nidos quemados", "Nests burned");
            case ErrandGoalKind.Beast:
                return Loc.T("Bestia marcada", "Beast tracked");
            case ErrandGoalKind.Raid:
                return Loc.T("Pertrechos quemados", "Supplies burned");
            case ErrandGoalKind.Cargo:
                return Loc.T("Carga entregada", "Cargo delivered");
            case ErrandGoalKind.Game:
                return Loc.T($"Cazar y despellejar: {goal.ItemId}", $"Hunt & skin: {goal.ItemId}");
            default:
            {
                if (Loc.IsEnglish) return Capitalize(ResourceText.EnglishName(goal.ItemId, plural: goal.Count != 1));
                var obj = GetErrandLibrary().FindObject(goal.ItemId);
                if (obj == null) return goal.ItemId ?? "";
                return Capitalize(goal.Count == 1 ? obj.One : obj.Many);
            }
        }
    }

    // What the camp spot is for the species that hold it: a wolf den or a slime pool is no camp (pasada 3, n.º 10).
    static string CampLabel(Errand errand)
    {
        ErrandSpecies? species = null;
        if (errand?.Enemies != null)
            foreach (var group in errand.Enemies)
                if (group != null && group.Spot == ErrandSpot.Camp) { species = group.Species; break; }
        return species switch
        {
            ErrandSpecies.Wolf => Loc.T("Guarida", "Den"),
            ErrandSpecies.Slime => Loc.T("Foco de slimes", "Slime pool"),
            _ => Loc.T("Campamento", "Camp"),
        };
    }

    static string FormatItemCount(string itemId, int units)
    {
        if (Loc.IsEnglish) return $"{units} {ResourceText.EnglishName(itemId, plural: units != 1)}";
        var obj = GetErrandLibrary().FindObject(itemId);
        if (obj == null) return $"{units} {itemId}";
        return $"{units} {(units == 1 ? obj.One : obj.Many)}";
    }

    static string ItemShortName(string itemId)
    {
        if (Loc.IsEnglish) return ResourceText.EnglishName(itemId, plural: false);
        var obj = GetErrandLibrary().FindObject(itemId);
        return obj != null ? obj.One : (itemId ?? "objeto");
    }

    static bool IsGatherItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return false;
        return string.Equals(itemId, "hierbas", StringComparison.OrdinalIgnoreCase)
            || string.Equals(itemId, "madera", StringComparison.OrdinalIgnoreCase)
            || string.Equals(itemId, "piedra", StringComparison.OrdinalIgnoreCase)
            || string.Equals(itemId, "pez_rio", StringComparison.OrdinalIgnoreCase)
            || string.Equals(itemId, "carpa_dorada", StringComparison.OrdinalIgnoreCase);
    }

    static string ResultWordLower(ErrandResult r) => r switch
    {
        ErrandResult.Completed => Loc.T("cumplida", "completed"),
        ErrandResult.Partial => Loc.T("parcial", "partial"),
        _ => Loc.T("fallida", "failed"),
    };

    static string ResultWordTitle(ErrandResult r) => r switch
    {
        ErrandResult.Completed => Loc.T("Cumplida", "Completed"),
        ErrandResult.Partial => Loc.T("Parcial", "Partial"),
        _ => Loc.T("Fallida", "Failed"),
    };

    static string Capitalize(string text) =>
        string.IsNullOrEmpty(text) ? "" : char.ToUpperInvariant(text[0]) + text.Substring(1);

    // ---------- Test helpers ----------

    public bool TakeForestPickupForTest(int pickupIndex) => CompleteForestPickup(pickupIndex);

    public bool FellForestTreeForTest(int propIndex) => CompleteForestFelling(propIndex);

    public bool IsTreeFelledForTest(int propIndex) => forestTreeVisuals != null && forestTreeVisuals.IsFelled(propIndex);

    public GameObject TreeChunkObjectForTest(int propIndex) => forestTreeVisuals?.ChunkObjectForProp(propIndex);

    public int TreeChunkTrianglesForTest(int propIndex) => forestTreeVisuals?.ChunkTriangles(propIndex) ?? 0;

    public List<ArenaEnemy> GetAliveForestNoiseWolvesForTest()
    {
        CountAliveNoiseWolves();
        return new List<ArenaEnemy>(forestNoiseWolves);
    }

    public void TakeAllForestPickupsForTest()
    {
        if (!InForestOuting || ForestRun == null) return;
        for (int i = 0; i < ForestRun.Pickups.Count; i++)
            if (!ForestRun.Pickups[i].Taken) CompleteForestPickup(i);
    }

    public IReadOnlyList<ArenaEnemy> ForestWildlifeForTest => forestWildlife;
    public IReadOnlyList<ArenaEnemy> ForestHuntersForTest => forestHunters;
    public string ForestGoalsHudForTest => FormatForestGoalsInline();

    public bool TryGetEnemySpotWorldForTest(ArenaEnemy enemy, out Vector3 worldPos)
    {
        if (enemy != null && Cave != null && forestEnemyCells.TryGetValue(enemy, out var cell))
        {
            var (wx, wz) = Cave.CellToWorld(cell.X, cell.Z);
            worldPos = OnGround(wx, wz);
            return true;
        }
        worldPos = Vector3.zero;
        return false;
    }

    public void KillAllForestEnemiesForTest()
    {
        if (!InForestOuting) return;
        for (int pass = 0; pass < 16 && Enemies.Exists(e => e && !e.Ally && !e.Spec.IsPrey && e.Alive); pass++)
            foreach (var e in Enemies.ToArray())
                if (e && !e.Ally && !e.Spec.IsPrey && e.Alive) e.KillForTest();
    }

    public ErrandOutcome ReturnFromForestForTest()
    {
        if (!InForestOuting) return null;
        if (ForestOutcome == null) FinishForestOuting(groupFell: false);
        return ForestOutcome;
    }
}
