using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

/// <summary>
/// Named visual and interaction constants for the four interactive errand site kinds (Herd, Free, Repair, Track).
/// </summary>
public static class ErrandSiteTuning
{
    public const float TrackExamineSeconds = 1.0f;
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
    public const float TrackStickScale = 1.6f; // big enough to show above the meadow grass
    public const int TrackPrintCount = 5;
    public const float TrackPrintSpacing = 0.75f;
    public const float TrackStickFallbackLen = 0.72f;
    public const float FoundClueDimFactor = 0.45f;

    public static readonly Color TrackMudTint = new Color(0.22f, 0.16f, 0.12f);
    public static readonly Color TrackBloodTint = new Color(0.38f, 0.05f, 0.05f);
    public static readonly Color FreeBarColor = new Color(0.32f, 0.62f, 0.78f);
    public static readonly Color RepairBarColor = new Color(0.76f, 0.56f, 0.26f);
    public static readonly Color TrackBarColor = new Color(0.68f, 0.64f, 0.34f);

    public static readonly string[] FreeThankLines =
    {
        "¡Gracias, me sacaste justo a tiempo!",
        "¡Te debo la vida, aventurero!",
        "¡Pensé que no saldría nunca de esa jaula!",
    };
}

/// <summary>
/// Builds and updates scene visuals for Herd pens/sheep, Free cages/captives, Repair fence sections, and Track clues.
/// </summary>
public sealed class ErrandSiteVisuals : MonoBehaviour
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

    sealed class TrackEntry
    {
        public int SiteIndex;
        public int Order;
        public GameObject Root;
        public bool Dimmed;
    }

    ForestMap map;
    ErrandRun run;
    OwnedForestResources owned;
    Vector3 penCenter;
    Vector3 entranceWorld;
    Func<int, Vector3> onSheepPenned;

    readonly Dictionary<int, HerdSheep> sheepBySite = new Dictionary<int, HerdSheep>();
    readonly Dictionary<int, FreeEntry> freeBySite = new Dictionary<int, FreeEntry>();
    readonly Dictionary<int, RepairEntry> repairBySite = new Dictionary<int, RepairEntry>();
    readonly Dictionary<int, TrackEntry> trackBySite = new Dictionary<int, TrackEntry>();
    readonly List<HerdSheep> allSheep = new List<HerdSheep>();
    readonly List<GameObject> allSiteObjects = new List<GameObject>();

    public IReadOnlyList<HerdSheep> Sheep => allSheep;
    public Vector3 PenWorldCenter => penCenter;
    public GameObject CorralObject { get; private set; }

    internal static ErrandSiteVisuals Build(ForestMap map, ErrandRun run, Transform parent, OwnedForestResources owned)
    {
        if (map == null || run == null) return null;
        if (!run.PenCell.HasValue && (run.Sites == null || run.Sites.Count == 0)) return null;

        var container = new GameObject("ZonasEncargo");
        if (parent) container.transform.SetParent(parent, false);
        var visuals = container.AddComponent<ErrandSiteVisuals>();
        visuals.Initialize(map, run, owned);
        return visuals;
    }

    public void BindRuntime(Transform player, Vector3 entrance, Func<int, Vector3> penCallback)
    {
        entranceWorld = entrance;
        onSheepPenned = penCallback;
        for (int i = 0; i < allSheep.Count; i++)
            if (allSheep[i]) allSheep[i].SetPlayer(player);
    }

    public GameObject SiteObjectForTest(int siteIndex)
    {
        if (sheepBySite.TryGetValue(siteIndex, out var sheep) && sheep) return sheep.gameObject;
        if (freeBySite.TryGetValue(siteIndex, out var free)) return free.Root;
        if (repairBySite.TryGetValue(siteIndex, out var rep)) return rep.Root;
        if (trackBySite.TryGetValue(siteIndex, out var trk)) return trk.Root;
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
        var iron = new Finish(ScannedProps.Metal(ForestGameTuning.IronTint, ForestGameTuning.IronMetallic, ForestGameTuning.IronSmoothness), 1f);

        if (run.PenCell.HasValue)
        {
            var (px, pz) = map.Nav.CellToWorld(run.PenCell.Value.X, run.PenCell.Value.Z);
            penCenter = new Vector3(px, GroundAt(map, px, pz), pz);
            BuildCorral(run.PenCell.Value, planks, darkWood, style);
        }

        var sites = run.Sites;
        if (sites == null) return;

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

    Vector3 StepCaptiveWalkable(Vector3 currentPos, Vector3 desiredDir, float step)
    {
        float[] angles = { 0f, 35f, -35f, 70f, -70f, 105f, -105f };
        for (int i = 0; i < angles.Length; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, angles[i], 0f) * desiredDir;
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

    TrackEntry BuildTrackClue(ErrandSite site, int siteIndex, int seed, Vector3 pos, Vector3 aimWorld, bool wolfTracks, FurnitureStyle style, Finish darkWood)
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
            var blood = Furniture.Tinted(ErrandSiteTuning.TrackBloodTint, Furniture.Dirt, 0.35f, 0.36f);
            for (int d = 0; d < 4; d++)
            {
                float alongDist = (d - 1.5f) * 0.38f + ((seed >> d) & 1) * 0.06f;
                float latOffset = ((d & 1) == 0 ? 0.07f : -0.09f);
                Vector3 dropPos = WithLocalY(pos, dir * alongDist + perp * latOffset, ErrandSiteTuning.TrackGroundLift + 0.005f);
                ck.Ball(blood, dropPos, new Vector3(0.18f, 0.03f, 0.21f));
            }
        }

        var meshGo = ck.Build("Huellas");
        meshGo.transform.SetParent(root.transform, false);

        return new TrackEntry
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

    Finish MudFinish()
    {
        Texture2D mudBase = Resources.Load<Texture2D>($"{PbrSets.Folder}/brown_mud_03/brown_mud_03_base");
        if (mudBase)
        {
            var mat = new Material(MaterialFor(ErrandSiteTuning.TrackMudTint, 0f, Color.black, false, mudBase, 0.28f));
            mat.name = "HuellaBarro";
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
                mat.SetFloat("_Smoothness", 0.30f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            owned?.Assets.Add(mat);
            return new Finish(mat, OutdoorSurfaces.MudMetres);
        }
        return Furniture.Tinted(ErrandSiteTuning.TrackMudTint, Furniture.Dirt, 0.9f, 0.28f);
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

    void DimClue(TrackEntry entry)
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
