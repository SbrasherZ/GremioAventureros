using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

/// <summary>
/// Named visual and interaction constants for interactive errand site kinds.
/// </summary>
public static class ErrandSiteTuning
{
    public const float TrackExamineSeconds = 1.0f;
    public const float InvestigateExamineSeconds = 1.0f;
    public const float DefendStartHoldSeconds = 1.2f;
    public const float FreeHoldSeconds = ErrandRunTuning.PickupHoldSeconds;
    public const float RepairHoldSeconds = ErrandRunTuning.PickupHoldSeconds;

    public const float CageWidth = 1.4f;
    public const float CageDepth = 1.4f;
    public const float CageHeight = 1.8f;
    public const float CagePostThick = 0.09f;
    public const float CageBarRadius = 0.028f;
    public const int CageBarsPerSide = 4;
    public const float CageLashingThick = 0.045f;
    public const float CageDoorOpenDeg = 105f;
    public const float CageDoorSpeed = 240f;

    public const float CaptiveRootHeight = 1.0f;
    public const float CaptiveWalkSpeed = 2.4f;
    public const float CaptiveArriveRadius = 2.2f;
    public const float CaptiveMaxEscapeSeconds = 25.0f;

    public const float RepairFenceLength = 3.0f;
    public const float FencePostSink = 0.14f;
    public const float BrokenPostLeanDeg = 27f;

    public const float TrackGroundLift = 0.018f;
    public const float TrackPrintWidth = 0.34f;
    public const float TrackPrintLength = 0.5f;
    public const float TrackPrintHeight = 0.03f;
    public const float ClueClearRadius = 2.2f; // grass removed around track and investigation clues
    public const float TrackStickScale = 1.6f; // big enough to show above the meadow grass
    public const int TrackPrintCount = 5;
    public const float TrackPrintSpacing = 0.75f;
    public const float TrackStickFallbackLen = 0.72f;
    public const float FoundClueDimFactor = 0.45f;

    // Defend gate visual and gameplay constants
    public const float DefendGateWidth = 2.6f;
    public const float DefendGateHeight = 2.2f;
    public const float DefendGatePostThick = 0.20f;
    public const int DefendGatePlankCount = 6;
    public const float DefendGatePlankThick = 0.09f;
    public const float DefendGateMaxTiltDeg = 26f;
    public const float DefendBarDropDeg = 22f;
    public const float DefendPointHealth = 100f;
    public const float DefendWaveGapSeconds = 25f;
    public const float DefendDamagePerSecond = 6f;
    public const float DefendDamageRadius = 2.0f;
    public const float DefendPlayerGuardRadius = 4.0f;
    public const float DefendMinWaveSpawnDistance = 18.0f;

    // Escort merchant, hand cart, and gameplay constants
    public const float EscortWalkSpeed = 2.5f;
    public const float EscortWaitDistance = 12.0f;
    public const float EscortEnemyPauseRadius = 10.0f;
    public const float EscortArriveRadius = 2.2f;
    public const float EscortTurnSpeed = 8.0f;
    public const float EscortHealth = 60f;
    public const float EscortHealthRankE = 40f;
    public const float EscortHitRadius = 2.0f;
    public const float EscortDamagePerSecond = 8f;
    public const float EscortAmbushAheadMax = 8f; // metres ahead of the merchant the ambush gathers: 35 % of a long road put it 40+ m off, out of the 6-16 m ring
    public const float EscortCartBackOffset = 1.15f;
    public const float EscortCartBedLength = 1.28f;
    public const float EscortCartBedWidth = 0.88f;
    public const float EscortCartBedHeight = 0.42f;
    public const float EscortCartSideHeight = 0.36f;
    public const float EscortCartWheelRadius = 0.36f;
    public const int EscortCartWheelSpokes = 6;

    // Rank E herd: an awake wolf this close to an unpenned sheep for this long kills it
    public const float SheepBiteRadius = 1.5f;
    public const float SheepBiteSeconds = 2.0f;
    public const float WolfHuntPlayerRadius = 15f; // the player this close to a sheep sets sleeping wolves on it
    public const float WolfScentRadius = 20f;      // how far a sleeping wolf smells that sheep

    // Investigate clue visual constants
    public const float InvestigateAxeLength = 0.64f;
    public const float InvestigateClothWidth = 0.48f;
    public const float InvestigateClothLength = 0.62f;

    // Rank E verbs (brief 121): nests, marked beast, raid with alarm horn, cargo against the clock
    public const float NestActiveRadius = 25f;      // the player this close to an unburned nest makes it breed
    public const float NestSpawnSeconds = 20f;
    public const int NestMaxAlive = 2;              // per nest
    public const float NestBurnSeconds = 4f;        // hold E to burn a nest or a supply pile
    public const float NestSpawnOffset = 1.6f;      // a brood appears this far from the nest centre
    public const float NestClearRadius = 3.0f;      // grass removed around nests, lairs, piles, the horn and the cargo spots
    public const float BeastScale = 1.35f;
    public const float BeastTrailSpacing = 1.5f;
    public const float BeastRegenPerSecond = 0.03f; // share of max health per second at a lair
    public const float BeastCalmRadius = 12f;       // no player this close: the beast regains health
    public const float RunArriveRadius = 1.5f;      // a scripted run (horn runner, fleeing beast) ends this close
    public const float RunSpeedFactor = 1.15f;      // of the enemy's move speed
    public const float RaidAlarmDelay = 5f;
    public const int RaidReinforcements = 3;
    public const float RaidSabotageSeconds = 3f;
    public const float RaidReinforceDistance = 14f; // reinforcements appear this far from the camp, toward the entrance
    public const float CargoSpeedFactor = 0.7f;
    public const float CargoLiftSeconds = 1f;
    public const float CargoCarryForward = 0.5f;    // the crate in front of the carrier
    public const float CargoCarryHeight = 0f;       // crate bottom at the waist (the carrier's root is 0.9 m up): held against the chest
    public const float CargoCrateSize = 0.62f;
    public const float BurnFireSeconds = 14f;       // the small fire on a burned site dies out over this time
    public const float BurnCharFactor = 0.32f;
    public const float BurnFireLightRange = 6f;
    public const float BurnFireLightIntensity = 2.2f;
    public const float BloodDropLift = 0.012f;      // a flat splash sits just over the ground mesh
    public const float BloodSplashRadius = 0.11f;   // main splash, metres
    public const float BloodGloss = 0.6f;           // multiplies the scanned mud's smoothness: wet, but full gloss mirrored the sky purple
    public const float WolfDenRockSize = 1.9f;
    public const float WolfDenSideRockSize = 1.1f;
    public const float SlimePoolRadius = 1.3f;
    public const float LairRockSize = 1.3f;
    public const float SupplyCrateSize = 0.72f;
    public const float SupplyBarrelSize = 0.95f;
    public const float HornPostHeight = 2.3f;

    public static readonly Color SlimeMoundTint = new Color(0.26f, 0.27f, 0.16f); // over the grey scanned mud
    public static readonly Color SlimePoolTint = new Color(0.28f, 0.44f, 0.10f);  // a murky, wet green, not a painted one
    public static readonly Color LairStrawTint = new Color(0.55f, 0.46f, 0.30f);
    public static readonly Color NestBarColor = new Color(0.90f, 0.46f, 0.18f);
    public static readonly Color HornBarColor = new Color(0.70f, 0.62f, 0.44f);
    public static readonly Color CargoBarColor = new Color(0.62f, 0.50f, 0.34f);

    public static readonly Color TrackMudTint = new Color(0.22f, 0.16f, 0.12f);
    public static readonly Color TrackBloodTint = new Color(0.30f, 0.035f, 0.025f);
    public static readonly Color TornClothTint = new Color(0.58f, 0.44f, 0.32f);
    public static readonly Color FreeBarColor = new Color(0.32f, 0.62f, 0.78f);
    public static readonly Color RepairBarColor = new Color(0.76f, 0.56f, 0.26f);
    public static readonly Color TrackBarColor = new Color(0.68f, 0.64f, 0.34f);
    public static readonly Color DefendBarColor = new Color(0.82f, 0.44f, 0.22f);
    public static readonly Color InvestigateBarColor = new Color(0.52f, 0.74f, 0.66f);

    public static readonly string[] FreeThankLines =
    {
        "¡Gracias, me sacaste justo a tiempo!",
        "¡Te debo la vida, aventurero!",
        "¡Pensé que no saldría nunca de esa jaula!",
    };
}

/// <summary>
/// Builds and updates scene visuals for Herd, Free, Repair, Track, Defend, Escort, and Investigate errand sites.
/// </summary>
public sealed partial class ErrandSiteVisuals : MonoBehaviour
{
    sealed class FreeEntry
    {
        public int SiteIndex;
        public GameObject Root;
        public Transform DoorPivot;
        public float DoorAngle;
        public float TargetDoorAngle;
        public Transform CaptiveTransform;
        public AdventurerFigure CaptiveFigure;
        public bool Freed;
        public bool Escaped;
        public float EscapeElapsed;
    }

    sealed class RepairEntry
    {
        public int SiteIndex;
        public GameObject Root;
        public GameObject Broken;
        public GameObject Intact;
    }

    sealed class ClueEntry
    {
        public int SiteIndex;
        public int Order;
        public GameObject Root;
        public bool Dimmed;
    }

    sealed class DefendPlank
    {
        public Transform Transform;
        public Quaternion RestRot;
        public float TiltDeg;
        public float YawDeg;
    }

    sealed class DefendEntry
    {
        public int SiteIndex;
        public GameObject Root;
        public readonly List<DefendPlank> Planks = new List<DefendPlank>();
        public Transform CrossBar;
        public Quaternion BarRestRot;
        public Vector3 BarRestPos;
        public float LastRatio = 1f;
    }

    sealed class EscortState
    {
        public int StartSiteIndex = -1;
        public int DestSiteIndex = -1;
        public GameObject MerchantRoot;
        public Transform MerchantTransform;
        public AdventurerFigure Figure;
        public Transform CartRoot;
        public Transform LeftWheel;
        public Transform RightWheel;
        public GameObject DestRoot;
        public CaveFlow Flow;
        public (int X, int Z) DestCell;
        public Vector3 DestWorld;
        public int TotalSteps;
        public bool AmbushTriggered;
        public bool Arrived;
        public bool Dead;
        public float WheelSpinDeg;
    }

    ForestMap map;
    ErrandRun run;
    OwnedForestResources owned;
    Vector3 penCenter;
    Vector3 entranceWorld;
    Func<int, Vector3> onSheepPenned;
    Transform playerTransform;
    Func<Vector3, bool> hasNearbyEnemy;
    Action<Vector3> onEscortMidpoint;
    Action onEscortArrived;

    readonly Dictionary<int, HerdSheep> sheepBySite = new Dictionary<int, HerdSheep>();
    readonly Dictionary<int, FreeEntry> freeBySite = new Dictionary<int, FreeEntry>();
    readonly Dictionary<int, RepairEntry> repairBySite = new Dictionary<int, RepairEntry>();
    readonly Dictionary<int, ClueEntry> trackBySite = new Dictionary<int, ClueEntry>();
    readonly Dictionary<int, DefendEntry> defendBySite = new Dictionary<int, DefendEntry>();
    readonly Dictionary<int, ClueEntry> investigateBySite = new Dictionary<int, ClueEntry>();
    EscortState escort;
    readonly List<HerdSheep> allSheep = new List<HerdSheep>();
    readonly List<GameObject> allSiteObjects = new List<GameObject>();

    public IReadOnlyList<HerdSheep> Sheep => allSheep;
    public Vector3 PenWorldCenter => penCenter;
    public GameObject CorralObject { get; private set; }
    public Transform EscortMerchantTransform => escort?.MerchantTransform;
    public Vector3 EscortDestinationWorld => escort != null ? escort.DestWorld : Vector3.zero;
    public bool HasEscort => escort != null;

    internal static ErrandSiteVisuals Build(ForestMap map, ErrandRun run, Transform parent, OwnedForestResources owned)
    {
        if (map == null || run == null) return null;
        if (!run.PenCell.HasValue && (run.Sites == null || run.Sites.Count == 0)) return null;

        var container = new GameObject("ZonasEncargo");
        if (parent) container.transform.SetParent(parent, false);
        var visuals = container.AddComponent<ErrandSiteVisuals>();
        visuals.Initialize(map, run, owned);
        // Ground clues sat hidden in tall meadow grass: open the grass around them (the field is built before the sites).
        var fields = parent ? parent.GetComponentsInChildren<GreeneryField>(true) : Array.Empty<GreeneryField>();
        for (int i = 0; i < run.Sites.Count; i++)
        {
            var kind = run.Sites[i].Kind;
            bool rankE = kind is ErrandGoalKind.Nest or ErrandGoalKind.Beast or ErrandGoalKind.Raid or ErrandGoalKind.Cargo;
            if (kind != ErrandGoalKind.Track && kind != ErrandGoalKind.Investigate && !rankE) continue;
            var site = visuals.SiteObjectForTest(i);
            if (!site) continue;
            float radius = rankE ? ErrandSiteTuning.NestClearRadius : ErrandSiteTuning.ClueClearRadius;
            foreach (var field in fields) field.ClearGroundAround(site.transform.position, radius);
        }
        return visuals;
    }

    public void BindRuntime(Transform player, Vector3 entrance, Func<int, Vector3> penCallback)
    {
        playerTransform = player;
        entranceWorld = entrance;
        onSheepPenned = penCallback;
        for (int i = 0; i < allSheep.Count; i++)
            if (allSheep[i]) allSheep[i].SetPlayer(player);
    }

    public void BindEscortCallbacks(Func<Vector3, bool> enemyNearCheck, Action<Vector3> ambushCallback, Action arrivedCallback)
    {
        hasNearbyEnemy = enemyNearCheck;
        onEscortMidpoint = ambushCallback;
        onEscortArrived = arrivedCallback;
    }

    public void MarkEscortDead()
    {
        if (escort == null || escort.Dead) return;
        escort.Dead = true;
        if (escort.Figure != null)
            escort.Figure.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    public void CompleteEscortForTest()
    {
        if (escort == null) return;
        escort.Arrived = true;
        if (escort.MerchantTransform)
            escort.MerchantTransform.position = new Vector3(escort.DestWorld.x, GroundAt(map, escort.DestWorld.x, escort.DestWorld.z) + ErrandSiteTuning.CaptiveRootHeight, escort.DestWorld.z);
    }

    public void SetDefendHealthRatio(int siteIndex, float ratio)
    {
        if (!defendBySite.TryGetValue(siteIndex, out var entry)) return;
        float clamped = Mathf.Clamp01(ratio);
        entry.LastRatio = clamped;
        float damage = 1f - clamped;

        for (int i = 0; i < entry.Planks.Count; i++)
        {
            var p = entry.Planks[i];
            if (!p.Transform) continue;
            if (damage <= 0.05f)
            {
                p.Transform.localRotation = p.RestRot;
            }
            else
            {
                float t = Mathf.Clamp01((damage - 0.05f) / 0.95f);
                p.Transform.localRotation = p.RestRot * Quaternion.Euler(p.TiltDeg * t, p.YawDeg * t, p.TiltDeg * 0.7f * t);
            }
        }

        if (entry.CrossBar)
        {
            if (damage <= 0.1f)
            {
                entry.CrossBar.localRotation = entry.BarRestRot;
                entry.CrossBar.localPosition = entry.BarRestPos;
            }
            else
            {
                float t = Mathf.Clamp01((damage - 0.1f) / 0.9f);
                entry.CrossBar.localRotation = entry.BarRestRot * Quaternion.Euler(0f, 0f, -ErrandSiteTuning.DefendBarDropDeg * t);
                entry.CrossBar.localPosition = entry.BarRestPos + Vector3.down * (0.28f * t);
            }
        }
    }

    public GameObject SiteObjectForTest(int siteIndex)
    {
        if (sheepBySite.TryGetValue(siteIndex, out var sheep) && sheep) return sheep.gameObject;
        if (freeBySite.TryGetValue(siteIndex, out var free)) return free.Root;
        if (repairBySite.TryGetValue(siteIndex, out var rep)) return rep.Root;
        if (trackBySite.TryGetValue(siteIndex, out var trk)) return trk.Root;
        if (defendBySite.TryGetValue(siteIndex, out var def)) return def.Root;
        if (investigateBySite.TryGetValue(siteIndex, out var inv)) return inv.Root;
        if (rankEBySite.TryGetValue(siteIndex, out var rankE)) return rankE;
        if (escort != null)
        {
            if (siteIndex == escort.StartSiteIndex) return escort.MerchantRoot;
            if (siteIndex == escort.DestSiteIndex) return escort.DestRoot;
        }
        return null;
    }

    public HerdSheep SheepForSite(int siteIndex) =>
        sheepBySite.TryGetValue(siteIndex, out var s) ? s : null;

    public Vector3 CorralSpotForSlot(int slotIndex)
    {
        Vector2[] offsets =
        {
            new Vector2(-1.1f, -1.1f),
            new Vector2( 1.1f, -1.1f),
            new Vector2(-1.1f,  1.1f),
            new Vector2( 1.1f,  1.1f),
            new Vector2( 0.0f, -0.4f),
            new Vector2( 0.0f,  0.8f),
        };
        var off = offsets[Math.Abs(slotIndex) % offsets.Length];
        float x = penCenter.x + off.x;
        float z = penCenter.z + off.y;
        return new Vector3(x, GroundAt(map, x, z), z);
    }

    public string ReleaseCaptive(int siteIndex)
    {
        if (!freeBySite.TryGetValue(siteIndex, out var entry)) return ErrandSiteTuning.FreeThankLines[0];
        entry.TargetDoorAngle = ErrandSiteTuning.CageDoorOpenDeg;
        entry.Freed = true;
        entry.EscapeElapsed = 0f;
        int idx = Math.Abs(siteIndex + (map?.Seed ?? 0)) % ErrandSiteTuning.FreeThankLines.Length;
        return ErrandSiteTuning.FreeThankLines[idx];
    }

    public void ApplyRepairVisual(int siteIndex)
    {
        if (!repairBySite.TryGetValue(siteIndex, out var entry)) return;
        if (entry.Broken) entry.Broken.SetActive(false);
        if (entry.Intact) entry.Intact.SetActive(true);
    }

    public void ApplyInvestigateVisual(int siteIndex)
    {
        if (investigateBySite.TryGetValue(siteIndex, out var entry) && !entry.Dimmed)
            DimClue(entry);
    }

    public void RefreshTrackVisibility()
    {
        if (run == null) return;
        int next = run.NextClue;
        foreach (var pair in trackBySite)
        {
            var entry = pair.Value;
            if (!entry.Root) continue;
            bool done = pair.Key >= 0 && pair.Key < run.Sites.Count && run.Sites[pair.Key].Done;
            bool visible = done || entry.Order == next;
            entry.Root.SetActive(visible);
            if (done && !entry.Dimmed)
                DimClue(entry);
        }
    }

    void Initialize(ForestMap forestMap, ErrandRun errandRun, OwnedForestResources resources)
    {
        map = forestMap;
        run = errandRun;
        owned = resources;

        var style = FurnitureStyle.FromSeed(map.Seed);
        var planks = Furniture.Tinted(ForestGameTuning.WeatheredPlankTint, Furniture.Siding, 2f, 0.2f);
        var darkWood = Furniture.Tinted(ForestGameTuning.WeatheredTimberTint, Furniture.Timber, 1f, 0.25f);
        var rope = Furniture.Tinted(ForestGameTuning.RopeColor, Furniture.Burlap, 0.5f, 0.08f);
        var cloth = Furniture.Tinted(ErrandSiteTuning.TornClothTint, Furniture.Burlap, 0.5f, 0.08f);
        var sackCloth = Furniture.Tinted(ForestGameTuning.SackClothColor, Furniture.Burlap, 0.6f, 0.08f);
        var iron = new Finish(ScannedProps.Metal(ForestGameTuning.IronTint, ForestGameTuning.IronMetallic, ForestGameTuning.IronSmoothness), 1f);

        if (run.PenCell.HasValue)
        {
            var (px, pz) = map.Nav.CellToWorld(run.PenCell.Value.X, run.PenCell.Value.Z);
            penCenter = new Vector3(px, GroundAt(map, px, pz), pz);
            BuildCorral(run.PenCell.Value, planks, darkWood, style);
        }

        var sites = run.Sites;
        if (sites == null) return;

        int escortStartIdx = -1, escortDestIdx = -1;
        for (int i = 0; i < sites.Count; i++)
        {
            if (sites[i].Kind != ErrandGoalKind.Escort) continue;
            if (sites[i].Order == 0) escortStartIdx = i;
            else escortDestIdx = i;
        }
        if (escortStartIdx >= 0)
            BuildEscortVisuals(sites, escortStartIdx, escortDestIdx, style, planks, darkWood, sackCloth, iron);

        bool wolfTracks = HasWolfEnemy(run.Errand);
        for (int i = 0; i < sites.Count; i++)
        {
            var site = sites[i];
            int seed = unchecked(map.Seed * 313 + i * 997 + site.Position.X * 19 + site.Position.Z * 43);
            var (wx, wz) = map.Nav.CellToWorld(site.Position.X, site.Position.Z);
            var pos = new Vector3(wx, GroundAt(map, wx, wz), wz);

            switch (site.Kind)
            {
                case ErrandGoalKind.Herd:
                {
                    var sheep = HerdSheep.Spawn(transform, map, i, seed, pos, penCenter, null, HandleSheepPenned);
                    sheepBySite[i] = sheep;
                    allSheep.Add(sheep);
                    allSiteObjects.Add(sheep.gameObject);
                    break;
                }
                case ErrandGoalKind.Free:
                {
                    var entry = BuildCage(site, i, seed, pos, style, planks, darkWood, rope, iron);
                    freeBySite[i] = entry;
                    allSiteObjects.Add(entry.Root);
                    break;
                }
                case ErrandGoalKind.Repair:
                {
                    var entry = BuildRepairFence(site, i, seed, pos, style, planks, darkWood);
                    repairBySite[i] = entry;
                    allSiteObjects.Add(entry.Root);
                    break;
                }
                case ErrandGoalKind.Track:
                {
                    Vector3 aim = NextTrackTargetWorld(sites, i);
                    var entry = BuildTrackClue(site, i, seed, pos, aim, wolfTracks, style, darkWood);
                    trackBySite[i] = entry;
                    allSiteObjects.Add(entry.Root);
                    break;
                }
                case ErrandGoalKind.Defend:
                {
                    var entry = BuildDefendGate(site, i, seed, pos, style, planks, darkWood, iron);
                    defendBySite[i] = entry;
                    allSiteObjects.Add(entry.Root);
                    break;
                }
                case ErrandGoalKind.Investigate:
                {
                    var entry = BuildInvestigateClue(site, i, seed, pos, style, planks, darkWood, cloth);
                    investigateBySite[i] = entry;
                    allSiteObjects.Add(entry.Root);
                    break;
                }
                case ErrandGoalKind.Nest:
                case ErrandGoalKind.Beast:
                case ErrandGoalKind.Raid:
                case ErrandGoalKind.Cargo:
                    BuildRankESite(site, i, seed, pos, style, planks, darkWood, rope, sackCloth);
                    break;
            }
        }

        RefreshTrackVisibility();
    }

    Vector3 HandleSheepPenned(int siteIndex) =>
        onSheepPenned != null ? onSheepPenned(siteIndex) : CorralSpotForSlot(siteIndex);

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        UpdateCages(dt);
        UpdateEscort(dt);
        UpdateFires(dt);
    }

    void UpdateCages(float dt)
    {
        foreach (var pair in freeBySite)
        {
            var e = pair.Value;
            if (!e.Root) continue;

            if (e.DoorPivot && Mathf.Abs(e.DoorAngle - e.TargetDoorAngle) > 0.5f)
            {
                e.DoorAngle = Mathf.MoveTowards(e.DoorAngle, e.TargetDoorAngle, ErrandSiteTuning.CageDoorSpeed * dt);
                e.DoorPivot.localRotation = Quaternion.Euler(0f, -e.DoorAngle, 0f);
            }

            if (!e.CaptiveTransform || e.Escaped) continue;

            if (!e.Freed)
            {
                e.CaptiveFigure?.Tick(dt, null, true);
                continue;
            }

            e.EscapeElapsed += dt;
            Vector3 cPos = e.CaptiveTransform.position;
            Vector2 flatDiff = new Vector2(entranceWorld.x - cPos.x, entranceWorld.z - cPos.z);
            if (flatDiff.magnitude <= ErrandSiteTuning.CaptiveArriveRadius || e.EscapeElapsed >= ErrandSiteTuning.CaptiveMaxEscapeSeconds)
            {
                e.Escaped = true;
                Destroy(e.CaptiveTransform.gameObject);
                e.CaptiveTransform = null;
                e.CaptiveFigure = null;
                continue;
            }

            Vector3 desired = new Vector3(flatDiff.x, 0f, flatDiff.y).normalized;
            Vector3 next = StepCaptiveWalkable(cPos, desired, ErrandSiteTuning.CaptiveWalkSpeed * dt);
            e.CaptiveTransform.position = next;
            Vector3 lookTarget = next + desired * 2f;
            e.CaptiveFigure?.Tick(dt, lookTarget, false);
        }
    }

    void UpdateEscort(float dt)
    {
        if (escort == null || !escort.MerchantTransform) return;

        if (escort.Dead) return;

        if (escort.Arrived)
        {
            escort.Figure?.Tick(dt, null, true);
            return;
        }

        Vector3 mPos = escort.MerchantTransform.position;
        Vector2 toDest = new Vector2(escort.DestWorld.x - mPos.x, escort.DestWorld.z - mPos.z);
        if (toDest.magnitude <= ErrandSiteTuning.EscortArriveRadius)
        {
            escort.Arrived = true;
            escort.Figure?.Tick(dt, null, true);
            onEscortArrived?.Invoke();
            return;
        }

        bool playerFar = playerTransform && Vector2.Distance(new Vector2(playerTransform.position.x, playerTransform.position.z), new Vector2(mPos.x, mPos.z)) > ErrandSiteTuning.EscortWaitDistance;
        bool enemyNear = hasNearbyEnemy != null && hasNearbyEnemy(mPos);
        if (playerFar || enemyNear || !playerTransform)
        {
            escort.Figure?.Tick(dt, playerTransform ? (Vector3?)playerTransform.position : null, true);
            return;
        }

        Vector3 desiredDir = new Vector3(toDest.x, 0f, toDest.y).normalized;
        if (escort.Flow != null && map?.Nav != null)
        {
            var (mx, mz) = map.Nav.WorldToCell(mPos.x, mPos.z);
            int d = escort.Flow.DistanceAt(mx, mz);
            if (!escort.AmbushTriggered && escort.TotalSteps > 0 && d >= 0 && d <= escort.TotalSteps / 2)
            {
                escort.AmbushTriggered = true;
                onEscortMidpoint?.Invoke(mPos);
            }
            if (d > 0)
            {
                var nextCell = escort.Flow.Next(mx, mz);
                var (nx, nz) = map.Nav.CellToWorld(nextCell.X, nextCell.Z);
                Vector2 stepVec = new Vector2(nx - mPos.x, nz - mPos.z);
                if (stepVec.sqrMagnitude > 0.01f)
                    desiredDir = new Vector3(stepVec.x, 0f, stepVec.y).normalized;
            }
        }
        else if (!escort.AmbushTriggered && toDest.magnitude <= Vector2.Distance(new Vector2(entranceWorld.x, entranceWorld.z), new Vector2(escort.DestWorld.x, escort.DestWorld.z)) * 0.55f)
        {
            escort.AmbushTriggered = true;
            onEscortMidpoint?.Invoke(mPos);
        }

        float step = ErrandSiteTuning.EscortWalkSpeed * dt;
        Vector3 nextPos = StepCaptiveWalkable(mPos, desiredDir, step);
        escort.MerchantTransform.position = nextPos;
        escort.Figure?.Tick(dt, nextPos + desiredDir * 2f, false);

        if (escort.CartRoot)
        {
            Vector3 backPos = nextPos - desiredDir * ErrandSiteTuning.EscortCartBackOffset;
            float cartY = GroundAt(map, backPos.x, backPos.z);
            escort.CartRoot.position = new Vector3(backPos.x, cartY, backPos.z);
            Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
            escort.CartRoot.rotation = Quaternion.Slerp(escort.CartRoot.rotation, targetRot, Mathf.Min(1f, ErrandSiteTuning.EscortTurnSpeed * dt));

            float moved = Vector2.Distance(new Vector2(nextPos.x, nextPos.z), new Vector2(mPos.x, mPos.z));
            escort.WheelSpinDeg += (moved / Mathf.Max(0.1f, ErrandSiteTuning.EscortCartWheelRadius)) * Mathf.Rad2Deg;
            Quaternion wheelRot = Quaternion.Euler(escort.WheelSpinDeg, 0f, 0f);
            if (escort.LeftWheel) escort.LeftWheel.localRotation = wheelRot;
            if (escort.RightWheel) escort.RightWheel.localRotation = wheelRot;
        }
    }

    static readonly float[] CaptiveStepAngles = { 0f, 35f, -35f, 70f, -70f, 105f, -105f }; // degrees tried, in order

    Vector3 StepCaptiveWalkable(Vector3 currentPos, Vector3 desiredDir, float step)
    {
        for (int i = 0; i < CaptiveStepAngles.Length; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, CaptiveStepAngles[i], 0f) * desiredDir;
            float nx = currentPos.x + dir.x * step;
            float nz = currentPos.z + dir.z * step;
            if (CanStand(nx, nz))
                return new Vector3(nx, GroundAt(map, nx, nz) + ErrandSiteTuning.CaptiveRootHeight, nz);
        }
        return new Vector3(currentPos.x, GroundAt(map, currentPos.x, currentPos.z) + ErrandSiteTuning.CaptiveRootHeight, currentPos.z);
    }

    void BuildCorral((int X, int Z) penCell, Finish planks, Finish darkWood, FurnitureStyle style)
    {
        var k = new FurnitureKit(map.Seed ^ 0x4301, style);
        float half = HerdTuning.CorralHalfSpan;
        float gateHalf = HerdTuning.CorralGateHalfWidth;
        int gateSide = ChooseCorralGateSide(penCell); // 0:+Z, 1:-Z, 2:+X, 3:-X

        void AddPostAt(float lx, float lz)
        {
            float gy = GroundAt(map, penCenter.x + lx, penCenter.z + lz) - penCenter.y;
            k.Box(darkWood,
                new Vector3(lx, gy + (ForestGameTuning.FencePostHeight - ErrandSiteTuning.FencePostSink) * 0.5f, lz),
                new Vector3(ForestGameTuning.FencePostWidth, ForestGameTuning.FencePostHeight + ErrandSiteTuning.FencePostSink, ForestGameTuning.FencePostWidth));
        }

        void AddRailSegment(float ax, float az, float bx, float bz)
        {
            float ay = GroundAt(map, penCenter.x + ax, penCenter.z + az) - penCenter.y;
            float by = GroundAt(map, penCenter.x + bx, penCenter.z + bz) - penCenter.y;
            k.Beam(planks,
                new Vector3(ax, ay + ForestGameTuning.FenceRailLowY, az),
                new Vector3(bx, by + ForestGameTuning.FenceRailLowY, bz),
                ForestGameTuning.FenceRailThick, ForestGameTuning.FenceRailHeight);
            k.Beam(planks,
                new Vector3(ax, ay + ForestGameTuning.FenceRailHighY, az),
                new Vector3(bx, by + ForestGameTuning.FenceRailHighY, bz),
                ForestGameTuning.FenceRailThick, ForestGameTuning.FenceRailHeight);
        }

        void BuildEdge(Vector2 start, Vector2 end, bool withGate)
        {
            Vector2 delta = end - start;
            float len = delta.magnitude;
            Vector2 dir = delta / Mathf.Max(0.01f, len);

            if (!withGate)
            {
                int spans = 3;
                for (int i = 0; i < spans; i++)
                {
                    Vector2 p0 = Vector2.Lerp(start, end, i / (float)spans);
                    Vector2 p1 = Vector2.Lerp(start, end, (i + 1) / (float)spans);
                    if (i > 0) AddPostAt(p0.x, p0.y);
                    AddRailSegment(p0.x, p0.y, p1.x, p1.y);
                }
                return;
            }

            Vector2 mid = (start + end) * 0.5f;
            Vector2 gateA = mid - dir * gateHalf;
            Vector2 gateB = mid + dir * gateHalf;
            AddPostAt(gateA.x, gateA.y);
            AddPostAt(gateB.x, gateB.y);
            AddRailSegment(start.x, start.y, gateA.x, gateA.y);
            AddRailSegment(gateB.x, gateB.y, end.x, end.y);
        }

        // Four corner posts.
        AddPostAt(-half, -half);
        AddPostAt( half, -half);
        AddPostAt( half,  half);
        AddPostAt(-half,  half);

        // Four sides (+Z, -Z, +X, -X), one with the entrance gap facing the zone.
        BuildEdge(new Vector2(-half,  half), new Vector2( half,  half), gateSide == 0);
        BuildEdge(new Vector2(-half, -half), new Vector2( half, -half), gateSide == 1);
        BuildEdge(new Vector2( half, -half), new Vector2( half,  half), gateSide == 2);
        BuildEdge(new Vector2(-half, -half), new Vector2(-half,  half), gateSide == 3);

        var go = k.Build("Corral");
        go.transform.SetParent(transform, false);
        go.transform.position = penCenter;
        CorralObject = go;
    }

    int ChooseCorralGateSide((int X, int Z) penCell)
    {
        // Aim toward the centroid of Herd sites (or center of the map), avoiding unwalkable gate cells.
        Vector3 zoneAim = Vector3.zero;
        int count = 0;
        if (run?.Sites != null)
        {
            for (int i = 0; i < run.Sites.Count; i++)
            {
                if (run.Sites[i].Kind != ErrandGoalKind.Herd) continue;
                var (wx, wz) = map.Nav.CellToWorld(run.Sites[i].Position.X, run.Sites[i].Position.Z);
                zoneAim += new Vector3(wx, 0f, wz);
                count++;
            }
        }
        if (count > 0) zoneAim /= count;
        else
        {
            var (mx, mz) = map.Nav.CellToWorld(map.Nav.Width / 2, map.Nav.Height / 2);
            zoneAim = new Vector3(mx, 0f, mz);
        }

        Vector2 toZone = new Vector2(zoneAim.x - penCenter.x, zoneAim.z - penCenter.z);
        if (toZone.sqrMagnitude < 0.01f) toZone = Vector2.up;
        toZone.Normalize();

        Vector2[] normals = { Vector2.up, Vector2.down, Vector2.right, Vector2.left };
        int best = 0;
        float bestScore = float.NegativeInfinity;
        for (int i = 0; i < normals.Length; i++)
        {
            Vector3 outside = penCenter + new Vector3(normals[i].x, 0f, normals[i].y) * (HerdTuning.CorralHalfSpan + 1.0f);
            float score = Vector2.Dot(toZone, normals[i]);
            if (CanStand(outside.x, outside.z)) score += 2f;
            if (score > bestScore) { bestScore = score; best = i; }
        }
        return best;
    }

    FreeEntry BuildCage(ErrandSite site, int siteIndex, int seed, Vector3 pos, FurnitureStyle style, Finish planks, Finish darkWood, Finish rope, Finish iron)
    {
        var root = new GameObject($"Jaula_{siteIndex}");
        root.transform.SetParent(transform, false);
        float yaw = CageDoorYaw(site);
        root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

        float w = ErrandSiteTuning.CageWidth;
        float d = ErrandSiteTuning.CageDepth;
        float h = ErrandSiteTuning.CageHeight;
        float hw = w * 0.5f, hd = d * 0.5f;
        float post = ErrandSiteTuning.CagePostThick;

        // Static cage body (floor plinth, 4 corner posts, top frame, back & side bars, rope lashings).
        var fk = new FurnitureKit(seed, style);
        fk.Box(planks, new Vector3(0f, -0.07f, 0f), new Vector3(w + 0.08f, 0.14f, d + 0.08f));
        fk.Box(planks, new Vector3(0f, h - 0.04f, 0f), new Vector3(w + 0.06f, 0.08f, d + 0.06f));

        float[] sx = { -hw + post * 0.5f, hw - post * 0.5f };
        float[] sz = { -hd + post * 0.5f, hd - post * 0.5f };
        for (int ix = 0; ix < 2; ix++)
            for (int iz = 0; iz < 2; iz++)
            {
                fk.Box(planks, new Vector3(sx[ix], h * 0.5f, sz[iz]), new Vector3(post, h, post));
                // Rope lashings around upper & lower corner joints.
                fk.Box(rope, new Vector3(sx[ix], 0.16f, sz[iz]), new Vector3(post + ErrandSiteTuning.CageLashingThick, 0.07f, post + ErrandSiteTuning.CageLashingThick));
                fk.Box(rope, new Vector3(sx[ix], h - 0.14f, sz[iz]), new Vector3(post + ErrandSiteTuning.CageLashingThick, 0.07f, post + ErrandSiteTuning.CageLashingThick));
            }

        // Top beams along all 4 sides + intermediate mid rails on back & sides.
        fk.Box(planks, new Vector3(0f, h - 0.06f, -hd + post * 0.5f), new Vector3(w, 0.10f, post));
        fk.Box(planks, new Vector3(-hw + post * 0.5f, h - 0.06f, 0f), new Vector3(post, 0.10f, d));
        fk.Box(planks, new Vector3(hw - post * 0.5f, h - 0.06f, 0f), new Vector3(post, 0.10f, d));

        // Vertical dark wood bars on back (-Z), left (-X), right (+X).
        int bars = ErrandSiteTuning.CageBarsPerSide;
        for (int b = 1; b <= bars; b++)
        {
            float frac = b / (float)(bars + 1);
            float bx = Mathf.Lerp(-hw + post, hw - post, frac);
            float bz = Mathf.Lerp(-hd + post, hd - post, frac);
            fk.Rod(darkWood, new Vector3(bx, 0.02f, -hd + post * 0.5f), new Vector3(bx, h - 0.08f, -hd + post * 0.5f), ErrandSiteTuning.CageBarRadius);
            fk.Rod(darkWood, new Vector3(-hw + post * 0.5f, 0.02f, bz), new Vector3(-hw + post * 0.5f, h - 0.08f, bz), ErrandSiteTuning.CageBarRadius);
            fk.Rod(darkWood, new Vector3(hw - post * 0.5f, 0.02f, bz), new Vector3(hw - post * 0.5f, h - 0.08f, bz), ErrandSiteTuning.CageBarRadius);

            // Rope cross-lashing near mid-height on each side.
            fk.Box(rope, new Vector3(bx, h * 0.5f, -hd + post * 0.5f), new Vector3(0.08f, 0.06f, 0.08f));
        }
        fk.Box(rope, new Vector3(0f, h * 0.5f, -hd + post * 0.5f), new Vector3(w - post * 2f, 0.045f, 0.06f));
        fk.Box(rope, new Vector3(-hw + post * 0.5f, h * 0.5f, 0f), new Vector3(0.06f, 0.045f, d - post * 2f));
        fk.Box(rope, new Vector3(hw - post * 0.5f, h * 0.5f, 0f), new Vector3(0.06f, 0.045f, d - post * 2f));

        var frameGo = fk.Build("EstructuraJaula");
        frameGo.transform.SetParent(root.transform, false);

        // Hinged front door (+Z face, hinge at left corner x = -hw + post, z = +hd - post*0.5f).
        var doorPivot = new GameObject("PuertaJaula");
        doorPivot.transform.SetParent(root.transform, false);
        doorPivot.transform.localPosition = new Vector3(-hw + post, 0f, hd - post * 0.5f);

        float doorSpan = w - post * 2f;
        var dk = new FurnitureKit(seed + 19, style);
        dk.Box(planks, new Vector3(doorSpan * 0.5f, 0.12f, 0f), new Vector3(doorSpan, 0.09f, post * 0.9f));
        dk.Box(planks, new Vector3(doorSpan * 0.5f, h - 0.12f, 0f), new Vector3(doorSpan, 0.09f, post * 0.9f));
        dk.Box(planks, new Vector3(doorSpan - 0.04f, h * 0.5f, 0f), new Vector3(0.08f, h - 0.18f, post * 0.9f));
        dk.Box(planks, new Vector3(doorSpan * 0.5f, h * 0.5f, 0f), new Vector3(doorSpan, 0.07f, post * 0.8f));
        for (int b = 1; b <= bars - 1; b++)
        {
            float bx = doorSpan * (b / (float)bars);
            dk.Rod(darkWood, new Vector3(bx, 0.12f, 0f), new Vector3(bx, h - 0.12f, 0f), ErrandSiteTuning.CageBarRadius);
            dk.Box(rope, new Vector3(bx, h * 0.5f, 0f), new Vector3(0.07f, 0.06f, 0.07f));
        }
        // Iron hinges and latch on the front door.
        dk.Box(iron, new Vector3(0.06f, 0.32f, 0.02f), new Vector3(0.14f, 0.06f, 0.04f));
        dk.Box(iron, new Vector3(0.06f, h - 0.34f, 0.02f), new Vector3(0.14f, 0.06f, 0.04f));
        dk.Box(iron, new Vector3(doorSpan - 0.05f, h * 0.52f, 0.03f), new Vector3(0.11f, 0.12f, 0.05f));

        var doorGo = dk.Build("BarrotesPuerta");
        doorGo.transform.SetParent(doorPivot.transform, false);

        // Spawn captive worker inside cage.
        var captiveGo = new GameObject($"Cautivo_{siteIndex}");
        captiveGo.transform.SetParent(transform, false);
        captiveGo.transform.position = new Vector3(pos.x, pos.y + ErrandSiteTuning.CaptiveRootHeight, pos.z);
        string captiveName = siteIndex == 0 ? "Prisionero" : $"Prisionero {siteIndex + 1}";
        var figure = AdventurerFigure.CreateStaff(captiveGo.transform, Attire.Worker, seed ^ 0x51A7, captiveName);
        figure.FaceNow(yaw);
        figure.Tick(0f, null, true);

        return new FreeEntry
        {
            SiteIndex = siteIndex,
            Root = root,
            DoorPivot = doorPivot.transform,
            CaptiveTransform = captiveGo.transform,
            CaptiveFigure = figure,
        };
    }

    DefendEntry BuildDefendGate(ErrandSite site, int siteIndex, int seed, Vector3 pos, FurnitureStyle style, Finish planks, Finish darkWood, Finish iron)
    {
        var root = new GameObject($"PortonDefensa_{siteIndex}");
        root.transform.SetParent(transform, false);
        float yaw = CageDoorYaw(site);
        root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

        float w = ErrandSiteTuning.DefendGateWidth;
        float h = ErrandSiteTuning.DefendGateHeight;
        float pt = ErrandSiteTuning.DefendGatePostThick;
        float hw = w * 0.5f;

        // Heavy timber gate posts, lintel, and sill.
        var frameKit = new FurnitureKit(seed, style);
        frameKit.Box(planks, new Vector3(0f, 0.06f, 0f), new Vector3(w + 0.30f, 0.12f, pt + 0.14f));
        frameKit.Box(darkWood, new Vector3(-hw, h * 0.5f, 0f), new Vector3(pt, h + 0.18f, pt));
        frameKit.Box(darkWood, new Vector3( hw, h * 0.5f, 0f), new Vector3(pt, h + 0.18f, pt));
        frameKit.Box(darkWood, new Vector3(0f, h + 0.08f, 0f), new Vector3(w + pt * 1.4f, 0.22f, pt + 0.06f));
        // Heavy iron corner brackets on lintel & hinges on gate posts.
        frameKit.Box(iron, new Vector3(-hw, 0.36f, pt * 0.45f), new Vector3(0.24f, 0.10f, 0.06f));
        frameKit.Box(iron, new Vector3( hw, 0.36f, pt * 0.45f), new Vector3(0.24f, 0.10f, 0.06f));
        frameKit.Box(iron, new Vector3(-hw, h - 0.36f, pt * 0.45f), new Vector3(0.24f, 0.10f, 0.06f));
        frameKit.Box(iron, new Vector3( hw, h - 0.36f, pt * 0.45f), new Vector3(0.24f, 0.10f, 0.06f));
        var frameGo = frameKit.Build("MarcoPorton");
        frameGo.transform.SetParent(root.transform, false);

        var entry = new DefendEntry { SiteIndex = siteIndex, Root = root };

        // Individual vertical weathered planks that can tilt/splinter as point health drops.
        int count = ErrandSiteTuning.DefendGatePlankCount;
        float innerW = w - pt;
        float plankW = innerW / count - 0.03f;
        float plankH = h - 0.12f;
        for (int p = 0; p < count; p++)
        {
            float lx = -innerW * 0.5f + (p + 0.5f) * (innerW / count);
            var pk = new FurnitureKit(seed + p * 31, style);
            pk.Box(planks, new Vector3(0f, plankH * 0.5f, 0f), new Vector3(plankW, plankH, ErrandSiteTuning.DefendGatePlankThick));
            pk.Box(iron, new Vector3(0f, plankH * 0.22f, ErrandSiteTuning.DefendGatePlankThick * 0.52f), new Vector3(plankW * 0.86f, 0.06f, 0.025f));
            pk.Box(iron, new Vector3(0f, plankH * 0.78f, ErrandSiteTuning.DefendGatePlankThick * 0.52f), new Vector3(plankW * 0.86f, 0.06f, 0.025f));
            var plankGo = pk.Build($"TablaPorton_{p}");
            plankGo.transform.SetParent(root.transform, false);
            plankGo.transform.localPosition = new Vector3(lx, 0.10f, 0f);

            float tilt = (((p & 1) == 0 ? 1f : -1f) * ErrandSiteTuning.DefendGateMaxTiltDeg) * (0.55f + 0.45f * ((seed >> (p + 1)) & 1));
            float yawTilt = ((p % 3) - 1) * 14f;
            entry.Planks.Add(new DefendPlank
            {
                Transform = plankGo.transform,
                RestRot = plankGo.transform.localRotation,
                TiltDeg = tilt,
                YawDeg = yawTilt,
            });
        }

        // Sturdy timber locking crossbar across the front face.
        var barKit = new FurnitureKit(seed + 193, style);
        barKit.Box(darkWood, Vector3.zero, new Vector3(w + 0.22f, 0.14f, 0.12f));
        barKit.Box(iron, new Vector3(-hw + 0.04f, 0f, 0f), new Vector3(0.12f, 0.17f, 0.15f));
        barKit.Box(iron, new Vector3( hw - 0.04f, 0f, 0f), new Vector3(0.12f, 0.17f, 0.15f));
        var barGo = barKit.Build("TrancaPorton");
        barGo.transform.SetParent(root.transform, false);
        barGo.transform.localPosition = new Vector3(0f, h * 0.48f, pt * 0.36f);
        entry.CrossBar = barGo.transform;
        entry.BarRestRot = barGo.transform.localRotation;
        entry.BarRestPos = barGo.transform.localPosition;

        return entry;
    }

    void BuildEscortVisuals(IReadOnlyList<ErrandSite> sites, int startSiteIdx, int destSiteIdx, FurnitureStyle style, Finish planks, Finish darkWood, Finish sackCloth, Finish iron)
    {
        var startSite = sites[startSiteIdx];
        var (sx, sz) = map.Nav.CellToWorld(startSite.Position.X, startSite.Position.Z);
        var startPos = new Vector3(sx, GroundAt(map, sx, sz) + ErrandSiteTuning.CaptiveRootHeight, sz);

        (int X, int Z) destCell = destSiteIdx >= 0 ? sites[destSiteIdx].Position : startSite.Position;
        var (dx, dz) = map.Nav.CellToWorld(destCell.X, destCell.Z);
        var destPos = new Vector3(dx, GroundAt(map, dx, dz), dz);

        Vector2 toDest = new Vector2(destPos.x - sx, destPos.z - sz);
        float startYaw = toDest.sqrMagnitude > 0.01f ? Mathf.Atan2(toDest.x, toDest.y) * Mathf.Rad2Deg : 0f;
        Vector3 startFwd = toDest.sqrMagnitude > 0.01f ? new Vector3(toDest.x, 0f, toDest.y).normalized : Vector3.forward;

        int seed = map.Seed ^ 0x6E27;
        var merchantGo = new GameObject("MercaderEscolta");
        merchantGo.transform.SetParent(transform, false);
        merchantGo.transform.position = startPos;
        var figure = AdventurerFigure.CreateStaff(merchantGo.transform, Attire.Worker, seed, "Mercader");
        figure.FaceNow(startYaw);
        figure.Tick(0f, null, true);

        // Two-wheeled weathered-plank hand cart towed behind the merchant.
        var cartRoot = new GameObject("CarretaEscolta");
        cartRoot.transform.SetParent(transform, false);
        Vector3 cartPos = new Vector3(sx - startFwd.x * ErrandSiteTuning.EscortCartBackOffset, GroundAt(map, sx - startFwd.x * ErrandSiteTuning.EscortCartBackOffset, sz - startFwd.z * ErrandSiteTuning.EscortCartBackOffset), sz - startFwd.z * ErrandSiteTuning.EscortCartBackOffset);
        cartRoot.transform.SetPositionAndRotation(cartPos, Quaternion.Euler(0f, startYaw, 0f));

        float bedL = ErrandSiteTuning.EscortCartBedLength;
        float bedW = ErrandSiteTuning.EscortCartBedWidth;
        float bedH = ErrandSiteTuning.EscortCartBedHeight;
        float sideH = ErrandSiteTuning.EscortCartSideHeight;
        float wr = ErrandSiteTuning.EscortCartWheelRadius;

        var ck = new FurnitureKit(seed + 17, style);
        // Bed planks, low slatted sides, tailgate, and pull shafts.
        ck.Box(planks, new Vector3(0f, bedH, 0f), new Vector3(bedW, 0.08f, bedL));
        ck.Box(planks, new Vector3(-bedW * 0.5f + 0.04f, bedH + sideH * 0.5f, 0f), new Vector3(0.06f, sideH, bedL));
        ck.Box(planks, new Vector3( bedW * 0.5f - 0.04f, bedH + sideH * 0.5f, 0f), new Vector3(0.06f, sideH, bedL));
        ck.Box(planks, new Vector3(0f, bedH + sideH * 0.5f, -bedL * 0.5f + 0.04f), new Vector3(bedW, sideH, 0.06f));
        ck.Box(darkWood, new Vector3(0f, bedH - 0.06f, 0f), new Vector3(bedW + 0.24f, 0.07f, 0.08f));
        // Two pull shafts reaching forward (+Z).
        ck.Beam(darkWood, new Vector3(-bedW * 0.36f, bedH, bedL * 0.45f), new Vector3(-bedW * 0.30f, bedH + 0.18f, bedL * 0.5f + 0.65f), 0.06f, 0.06f);
        ck.Beam(darkWood, new Vector3( bedW * 0.36f, bedH, bedL * 0.45f), new Vector3( bedW * 0.30f, bedH + 0.18f, bedL * 0.5f + 0.65f), 0.06f, 0.06f);
        // Burlap cargo sack & weathered crate resting on the cart bed.
        ck.Ball(sackCloth, new Vector3(-0.14f, bedH + 0.22f, -0.15f), new Vector3(0.42f, 0.34f, 0.52f));
        ck.Box(planks, new Vector3(0.16f, bedH + 0.22f, 0.16f), new Vector3(0.36f, 0.32f, 0.36f));
        var cartBodyGo = ck.Build("CuerpoCarreta");
        cartBodyGo.transform.SetParent(cartRoot.transform, false);

        Transform BuildWheel(string name, float sideX)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(cartRoot.transform, false);
            pivot.transform.localPosition = new Vector3(sideX, wr, 0f);
            var wk = new FurnitureKit(seed + (sideX < 0f ? 41 : 73), style);
            wk.Box(darkWood, Vector3.zero, new Vector3(0.11f, 0.12f, 0.12f));
            int spokes = ErrandSiteTuning.EscortCartWheelSpokes;
            for (int s = 0; s < spokes; s++)
            {
                float a0 = 2f * Mathf.PI * s / spokes;
                float a1 = 2f * Mathf.PI * (s + 1) / spokes;
                Vector3 d0 = new Vector3(0f, Mathf.Sin(a0) * wr, Mathf.Cos(a0) * wr);
                Vector3 d1 = new Vector3(0f, Mathf.Sin(a1) * wr, Mathf.Cos(a1) * wr);
                wk.Beam(planks, Vector3.zero, d0, 0.04f, 0.04f);
                wk.Beam(darkWood, d0, d1, 0.055f, 0.065f);
                wk.Beam(iron, d0 * 1.03f, d1 * 1.03f, 0.03f, 0.055f);
            }
            var meshGo = wk.Build("MallaRueda");
            meshGo.transform.SetParent(pivot.transform, false);
            return pivot.transform;
        }

        Transform leftWheel = BuildWheel("RuedaIzq", -(bedW * 0.5f + 0.08f));
        Transform rightWheel = BuildWheel("RuedaDer", bedW * 0.5f + 0.08f);

        // Destination signpost/drop-off marker at Order 1.
        GameObject destGo = null;
        if (destSiteIdx >= 0)
        {
            var dk = new FurnitureKit(seed + 111, style);
            dk.Box(darkWood, new Vector3(0f, 1.0f, 0f), new Vector3(0.14f, 2.0f, 0.14f));
            dk.Box(planks, new Vector3(0.28f, 1.72f, 0f), new Vector3(0.62f, 0.22f, 0.06f));
            dk.Box(planks, new Vector3(-0.36f, 0.22f, 0.22f), new Vector3(0.46f, 0.42f, 0.44f));
            dk.Ball(sackCloth, new Vector3(0.32f, 0.20f, -0.18f), new Vector3(0.40f, 0.36f, 0.44f));
            destGo = dk.Build($"DestinoEscolta_{destSiteIdx}");
            destGo.transform.SetParent(transform, false);
            destGo.transform.SetPositionAndRotation(destPos, Quaternion.Euler(0f, startYaw + 180f, 0f));
            allSiteObjects.Add(destGo);
        }

        allSiteObjects.Add(merchantGo);
        allSiteObjects.Add(cartRoot);

        CaveFlow flow = map?.Nav != null ? new CaveFlow(map.Nav, destCell.X, destCell.Z, map.Nav.Width * map.Nav.Height) : null;
        int totalSteps = flow != null ? flow.DistanceAt(startSite.Position.X, startSite.Position.Z) : -1;

        escort = new EscortState
        {
            StartSiteIndex = startSiteIdx,
            DestSiteIndex = destSiteIdx,
            MerchantRoot = merchantGo,
            MerchantTransform = merchantGo.transform,
            Figure = figure,
            CartRoot = cartRoot.transform,
            LeftWheel = leftWheel,
            RightWheel = rightWheel,
            DestRoot = destGo,
            Flow = flow,
            DestCell = destCell,
            DestWorld = destPos,
            TotalSteps = totalSteps,
        };
    }

    ClueEntry BuildInvestigateClue(ErrandSite site, int siteIndex, int seed, Vector3 pos, FurnitureStyle style, Finish planks, Finish darkWood, Finish cloth)
    {
        var root = new GameObject($"PistaInvestigacion_{site.Order}_{siteIndex}");
        root.transform.SetParent(transform, false);
        root.transform.position = pos;

        float yaw = (((seed & 0xff) / 255f) - 0.5f) * 360f;
        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 perp = new Vector3(-dir.z, 0f, dir.x);

        int variant = Math.Abs(site.Order) % 3;
        var ck = new FurnitureKit(seed, style);
        var mud = MudFinish();

        if (variant == 0)
        {
            // Torn burlap cloth draped near disturbed mud prints.
            ck.Box(cloth, WithLocalY(pos, Vector3.zero, 0.03f),
                new Vector3(ErrandSiteTuning.InvestigateClothWidth, 0.035f, ErrandSiteTuning.InvestigateClothLength), new Vector3(4f, yaw, -6f));
            ck.Box(cloth, WithLocalY(pos, perp * 0.20f + dir * 0.14f, 0.025f),
                new Vector3(0.24f, 0.025f, 0.30f), new Vector3(-5f, yaw + 28f, 3f));
            AddStickScatter(root.transform, ck, pos, dir, perp, yaw, seed, darkWood);
        }
        else if (variant == 1)
        {
            // Dropped tool (scanned axe if loaded, otherwise weathered timber tool fallback) + prints.
            if (!ScannedProps.Has("wooden_axe_03") ||
                !ScannedProps.Spawn(root.transform, "wooden_axe_03", WithLocalY(pos, Vector3.zero, 0.01f),
                    yaw, ErrandSiteTuning.InvestigateAxeLength, ScannedProps.Fit.Longest, new Vector3(90f, 0f, 0f)))
            {
                ck.Rod(darkWood, WithLocalY(pos, -dir * 0.28f, 0.04f), WithLocalY(pos, dir * 0.28f, 0.04f), 0.035f);
                var iron = new Finish(ScannedProps.Metal(ForestGameTuning.IronTint, ForestGameTuning.IronMetallic, ForestGameTuning.IronSmoothness), 1f);
                ck.Box(iron, WithLocalY(pos, dir * 0.24f + perp * 0.06f, 0.05f), new Vector3(0.14f, 0.04f, 0.22f), new Vector3(0f, yaw, 0f));
            }
        }
        else
        {
            // Cluster of trampled prints and broken sticks.
            AddStickScatter(root.transform, ck, pos, dir, perp, yaw, seed, darkWood);
        }

        int printCount = 4;
        for (int p = 0; p < printCount; p++)
        {
            float along = (p - 1.5f) * 0.52f;
            float lat = (p % 2 == 0 ? -0.14f : 0.14f);
            Vector3 localPos = WithLocalY(pos, dir * along + perp * lat, ErrandSiteTuning.TrackGroundLift);
            ck.Ball(mud, localPos, new Vector3(ErrandSiteTuning.TrackPrintWidth, ErrandSiteTuning.TrackPrintHeight, ErrandSiteTuning.TrackPrintLength));
        }

        var meshGo = ck.Build("DetallesPista");
        meshGo.transform.SetParent(root.transform, false);

        return new ClueEntry
        {
            SiteIndex = siteIndex,
            Order = site.Order,
            Root = root,
        };
    }

    void AddStickScatter(Transform rootTransform, FurnitureKit ck, Vector3 pos, Vector3 dir, Vector3 perp, float yaw, int seed, Finish darkWood)
    {
        if (Greenery.Ready)
        {
            int[] sticks = Greenery.Of(GreeneryRole.Sticks);
            if (sticks != null && sticks.Length > 0)
            {
                Greenery.SpawnPlant(rootTransform, sticks[Math.Abs(seed) % sticks.Length], -dir * 0.22f, yaw + 18f, ErrandSiteTuning.TrackStickScale * 0.9f);
                return;
            }
        }
        Vector3 b0 = -dir * 0.26f - perp * 0.18f;
        Vector3 b1 = b0 + (Quaternion.Euler(0f, 36f, 0f) * dir) * ErrandSiteTuning.TrackStickFallbackLen;
        ck.Rod(darkWood, WithLocalY(pos, b0, 0.04f), WithLocalY(pos, b1, 0.05f), 0.028f);
    }

    float CageDoorYaw(ErrandSite site)
    {
        var (wx, wz) = map.Nav.CellToWorld(site.Position.X, site.Position.Z);
        var (ex, ez) = map.Nav.CellToWorld(map.Nav.Entrance.X, map.Nav.Entrance.Z);
        Vector2 toEnt = new Vector2(ex - wx, ez - wz);
        if (toEnt.sqrMagnitude < 0.01f) return 0f;
        return Mathf.Atan2(toEnt.x, toEnt.y) * Mathf.Rad2Deg;
    }

    RepairEntry BuildRepairFence(ErrandSite site, int siteIndex, int seed, Vector3 pos, FurnitureStyle style, Finish planks, Finish darkWood)
    {
        var root = new GameObject($"Cerca_{siteIndex}");
        root.transform.SetParent(transform, false);
        root.transform.position = pos;

        float yawDeg = (((seed & 0xff) / 255f) - 0.5f) * 180f;
        Vector3 along = new Vector3(Mathf.Cos(yawDeg * Mathf.Deg2Rad), 0f, Mathf.Sin(yawDeg * Mathf.Deg2Rad));
        float halfLen = ErrandSiteTuning.RepairFenceLength * 0.5f;

        float Gy(Vector3 localOffset)
        {
            Vector3 wp = pos + localOffset;
            return GroundAt(map, wp.x, wp.z) - pos.y;
        }

        // Broken state: two upright outer posts, one leaning post, rails fallen at angles.
        var bk = new FurnitureKit(seed, style);
        Vector3 leftBase = -along * halfLen;
        Vector3 midBase = Vector3.zero;
        Vector3 rightBase = along * halfLen;
        float leftY = Gy(leftBase), midY = Gy(midBase), rightY = Gy(rightBase);

        void StandingPost(FurnitureKit kit, Vector3 at, float gy)
        {
            kit.Box(darkWood,
                new Vector3(at.x, gy + (ForestGameTuning.FencePostHeight - ErrandSiteTuning.FencePostSink) * 0.5f, at.z),
                new Vector3(ForestGameTuning.FencePostWidth, ForestGameTuning.FencePostHeight + ErrandSiteTuning.FencePostSink, ForestGameTuning.FencePostWidth),
                new Vector3(0f, yawDeg, 0f));
        }

        StandingPost(bk, leftBase, leftY);
        StandingPost(bk, rightBase, rightY);

        // Leaning middle post.
        bk.Push(new Vector3(midBase.x, midY, midBase.z), Quaternion.Euler(ErrandSiteTuning.BrokenPostLeanDeg, yawDeg + 18f, 12f));
        bk.Box(darkWood,
            new Vector3(0f, (ForestGameTuning.FencePostHeight - ErrandSiteTuning.FencePostSink) * 0.5f, 0f),
            new Vector3(ForestGameTuning.FencePostWidth, ForestGameTuning.FencePostHeight + ErrandSiteTuning.FencePostSink, ForestGameTuning.FencePostWidth));
        bk.Pop();

        // Fallen/slanted broken planks resting across the gap on the ground.
        Vector3 side = new Vector3(-along.z, 0f, along.x);
        bk.Beam(planks,
            leftBase + new Vector3(0f, leftY + ForestGameTuning.FenceRailLowY * 0.6f, 0f),
            midBase + side * 0.35f + new Vector3(0f, midY + 0.05f, 0f),
            ForestGameTuning.FenceRailThick, ForestGameTuning.FenceRailHeight);
        bk.Beam(planks,
            midBase - side * 0.25f + new Vector3(0f, midY + 0.05f, 0f),
            rightBase + new Vector3(0f, rightY + 0.08f, 0f),
            ForestGameTuning.FenceRailThick, ForestGameTuning.FenceRailHeight);
        bk.Beam(planks,
            leftBase + side * 0.22f + new Vector3(0f, leftY + 0.05f, 0f),
            midBase + along * 0.45f - side * 0.15f + new Vector3(0f, midY + 0.06f, 0f),
            ForestGameTuning.FenceRailThick, ForestGameTuning.FenceRailHeight);

        var brokenGo = bk.Build("Rota");
        brokenGo.transform.SetParent(root.transform, false);

        // Intact repaired state (initially hidden): clean 3-post, 2-rail weathered plank fence.
        var ik = new FurnitureKit(seed + 41, style);
        StandingPost(ik, leftBase, leftY);
        StandingPost(ik, midBase, midY);
        StandingPost(ik, rightBase, rightY);

        void IntactSpan(Vector3 a, float ay, Vector3 b, float by)
        {
            ik.Beam(planks, new Vector3(a.x, ay + ForestGameTuning.FenceRailLowY, a.z),
                new Vector3(b.x, by + ForestGameTuning.FenceRailLowY, b.z),
                ForestGameTuning.FenceRailThick, ForestGameTuning.FenceRailHeight);
            ik.Beam(planks, new Vector3(a.x, ay + ForestGameTuning.FenceRailHighY, a.z),
                new Vector3(b.x, by + ForestGameTuning.FenceRailHighY, b.z),
                ForestGameTuning.FenceRailThick, ForestGameTuning.FenceRailHeight);
        }

        IntactSpan(leftBase, leftY, midBase, midY);
        IntactSpan(midBase, midY, rightBase, rightY);

        var intactGo = ik.Build("Reparada");
        intactGo.transform.SetParent(root.transform, false);
        intactGo.SetActive(false);

        return new RepairEntry
        {
            SiteIndex = siteIndex,
            Root = root,
            Broken = brokenGo,
            Intact = intactGo,
        };
    }

    ClueEntry BuildTrackClue(ErrandSite site, int siteIndex, int seed, Vector3 pos, Vector3 aimWorld, bool wolfTracks, FurnitureStyle style, Finish darkWood)
    {
        var root = new GameObject($"Rastro_{site.Order}_{siteIndex}");
        root.transform.SetParent(transform, false);
        root.transform.position = pos;

        Vector3 dir = aimWorld - pos;
        dir.y = 0f;
        dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
        float aimYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        Vector3 perp = new Vector3(-dir.z, 0f, dir.x);

        // Dry branches: prefer scanned Greenery sticks if loaded, plus scanned timber fallback when Greenery is absent.
        bool spawnedScannedSticks = false;
        if (Greenery.Ready)
        {
            int[] sticks = Greenery.Of(GreeneryRole.Sticks);
            if (sticks != null && sticks.Length > 0)
            {
                int idx0 = sticks[Math.Abs(seed) % sticks.Length];
                Greenery.SpawnPlant(root.transform, idx0, -dir * 0.25f, aimYaw + 24f, ErrandSiteTuning.TrackStickScale);
                if (sticks.Length > 1 || (seed & 1) == 0)
                {
                    int idx1 = sticks[Math.Abs(seed + 3) % sticks.Length];
                    Greenery.SpawnPlant(root.transform, idx1, dir * 0.28f + perp * 0.22f, aimYaw - 38f, ErrandSiteTuning.TrackStickScale * 0.85f);
                }
                spawnedScannedSticks = true;
            }
        }

        var ck = new FurnitureKit(seed, style);
        if (!spawnedScannedSticks)
        {
            Vector3 b0 = -dir * 0.30f - perp * 0.16f;
            Vector3 b1 = b0 + (Quaternion.Euler(0f, 34f, 0f) * dir) * ErrandSiteTuning.TrackStickFallbackLen;
            Vector3 b2 = dir * 0.12f + perp * 0.26f;
            Vector3 b3 = b2 - (Quaternion.Euler(0f, -26f, 0f) * dir) * (ErrandSiteTuning.TrackStickFallbackLen * 0.85f);
            ck.Rod(darkWood, WithLocalY(pos, b0, 0.04f), WithLocalY(pos, b1, 0.05f), 0.032f);
            ck.Rod(darkWood, WithLocalY(pos, b2, 0.04f), WithLocalY(pos, b3, 0.05f), 0.026f);
        }

        // Flattened mud prints pointing toward the next clue (using scanned ground/mud material).
        var mud = MudFinish();
        int printCount = ErrandSiteTuning.TrackPrintCount;
        for (int p = 0; p < printCount; p++)
        {
            float alongDist = (p - (printCount - 1) * 0.5f) * ErrandSiteTuning.TrackPrintSpacing;
            float latOffset = (p % 2 == 0 ? -0.13f : 0.13f);
            Vector3 localXZ = dir * alongDist + perp * latOffset;
            Vector3 localPos = WithLocalY(pos, localXZ, ErrandSiteTuning.TrackGroundLift);
            // Flattened ovals read as trampled prints; boxes read as dropped planks.
            ck.Ball(mud, localPos, new Vector3(ErrandSiteTuning.TrackPrintWidth, ErrandSiteTuning.TrackPrintHeight, ErrandSiteTuning.TrackPrintLength));
        }

        // Dark red drops for wolf templates.
        if (wolfTracks)
        {
            var blood = MudFinish(ErrandSiteTuning.TrackBloodTint, ErrandSiteTuning.BloodGloss, "Sangre");
            for (int d = 0; d < 4; d++)
            {
                float alongDist = (d - 1.5f) * 0.38f + ((seed >> d) & 1) * 0.06f;
                float latOffset = ((d & 1) == 0 ? 0.07f : -0.09f);
                Vector3 dropPos = WithLocalY(pos, dir * alongDist + perp * latOffset, ErrandSiteTuning.TrackGroundLift + 0.005f);
                BloodSplash(ck, blood, dropPos, seed * 13 + d, 0.9f);
            }
        }

        var meshGo = ck.Build("Huellas");
        meshGo.transform.SetParent(root.transform, false);

        return new ClueEntry
        {
            SiteIndex = siteIndex,
            Order = site.Order,
            Root = root,
        };
    }

    Vector3 WithLocalY(Vector3 origin, Vector3 localXZ, float lift)
    {
        float gy = GroundAt(map, origin.x + localXZ.x, origin.z + localXZ.z) - origin.y;
        return new Vector3(localXZ.x, gy + lift, localXZ.z);
    }

    Finish MudFinish() => MudFinish(ErrandSiteTuning.TrackMudTint, 0.28f, "HuellaBarro");

    // The scanned brown mud under a tint: tracks, and (glossier, recoloured) slime film and blood.
    Finish MudFinish(Color tint, float smoothness, string name)
    {
        Texture2D mudBase = Resources.Load<Texture2D>($"{PbrSets.Folder}/brown_mud_03/brown_mud_03_base");
        if (mudBase)
        {
            var mat = new Material(MaterialFor(tint, 0f, Color.black, false, mudBase, smoothness));
            mat.name = name;
            Texture2D mudNor = Resources.Load<Texture2D>($"{PbrSets.Folder}/brown_mud_03/brown_mud_03_nor");
            Texture2D mudMask = Resources.Load<Texture2D>($"{PbrSets.Folder}/brown_mud_03/brown_mud_03_mask");
            if (mudNor)
            {
                mat.SetTexture("_BumpMap", mudNor);
                mat.SetFloat("_BumpScale", PbrSets.NormalStrength);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (mudMask)
            {
                mat.SetTexture("_MetallicGlossMap", mudMask);
                mat.SetFloat("_Smoothness", smoothness);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            owned?.Assets.Add(mat);
            return new Finish(mat, OutdoorSurfaces.MudMetres);
        }
        return Furniture.Tinted(tint, Furniture.Dirt, 0.9f, smoothness);
    }

    Vector3 NextTrackTargetWorld(IReadOnlyList<ErrandSite> sites, int currentIdx)
    {
        int currentOrder = sites[currentIdx].Order;
        int bestNext = -1;
        int bestOrder = int.MaxValue;
        for (int i = 0; i < sites.Count; i++)
        {
            if (sites[i].Kind != ErrandGoalKind.Track) continue;
            if (sites[i].Order > currentOrder && sites[i].Order < bestOrder)
            {
                bestOrder = sites[i].Order;
                bestNext = i;
            }
        }
        if (bestNext >= 0)
        {
            var (wx, wz) = map.Nav.CellToWorld(sites[bestNext].Position.X, sites[bestNext].Position.Z);
            return new Vector3(wx, GroundAt(map, wx, wz), wz);
        }

        // After the last clue, aim toward the beast den or bandit camp if present.
        var camps = map.SpotsOf(ForestSpotKind.Camp);
        if (camps != null && camps.Count > 0)
        {
            var (cx, cz) = map.Nav.CellToWorld(camps[0].X, camps[0].Z);
            return new Vector3(cx, GroundAt(map, cx, cz), cz);
        }

        var (mx, mz) = map.Nav.CellToWorld(map.Nav.Width / 2, map.Nav.Height / 2);
        return new Vector3(mx, GroundAt(map, mx, mz), mz);
    }

    void DimClue(ClueEntry entry)
    {
        entry.Dimmed = true;
        if (!entry.Root) return;
        var renderers = entry.Root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            if (!r || !r.sharedMaterial) continue;
            var mat = new Material(r.sharedMaterial);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", mat.GetColor("_BaseColor") * ErrandSiteTuning.FoundClueDimFactor);
            else
                mat.color = mat.color * ErrandSiteTuning.FoundClueDimFactor;
            r.sharedMaterial = mat;
            owned?.Assets.Add(mat);
        }
    }

    bool CanStand(float wx, float wz)
    {
        if (map?.Nav == null) return true;
        var (cx, cz) = map.Nav.WorldToCell(wx, wz);
        return map.Nav.Walkable(cx, cz);
    }

    static bool HasWolfEnemy(Errand errand)
    {
        if (errand?.Enemies == null) return false;
        for (int i = 0; i < errand.Enemies.Count; i++)
            if (errand.Enemies[i].Species == ErrandSpecies.Wolf)
                return true;
        return false;
    }

    static float GroundAt(ForestMap map, float wx, float wz)
    {
        if (map?.Nav != null && map.Nav.Relief) return Relief.GroundHeight(map.Nav, wx, wz);
        return 0f;
    }
}
