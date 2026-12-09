using System;
using System.Collections;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static ProceduralMesh;

// Guild exterior built from code around TownPlan: seeded terrain, distant mountains, forests, esplanade cobbles,
// warped ring streets and fanned avenues, plot borders, free-plot greenery and trees, street-edge plants, sale signs, and the open-band boundary.
// shortcut: meshes are built on the main thread on startup and when a new band opens or a plot sells.
public class Territory : MonoBehaviour
{
    public int seed = 1234;

    // Set true only to restore the legacy enclosing mountain ring for comparison.
    public static bool OldMountainRing = false;

    public const float MountainNear = 600f;
    public const float MountainFar = 1500f;
    public const float RoadClearAngleDeg = 35f;
    public const float GateFlatRadius = 45f;
    public const float GateFlatBlend = 35f;
    public const float TerrainFlatMargin = 15f;
    public const float SignTextDistance = 40f;

    const float Size = 4000f, Step = 10f;            // 401x401 vertex mesh extending well beyond MountainFar so no edge is visible
    const float MountainStart = 800f;               // legacy enclosing ring start when OldMountainRing is true
    const float HillEnd = 540f, MaxHillHeight = 12f;
    const float MountainPeakMin = 120f, MountainPeakMax = 320f;
    const float SnowLineMin = 195f, SnowLineMax = 240f;
    const float RoadFlattenHalf = 15f, RoadFlattenBlend = 30f;
    public const float FogStart = 325f, FogEnd = 2100f;    // town, main road and gate stay clear; distant ranges fade into the horizon
    static readonly Color HorizonSkyColor = new Color(0.60f, 0.73f, 0.90f);
    static readonly Color HouseSignColor = new Color(0.58f, 0.78f, 0.50f);
    static readonly Color BusinessSignColor = new Color(0.42f, 0.62f, 0.84f);
    const string HouseSignUseText = "parcela para casa", BusinessSignUseText = "parcela para negocio";
    const float SignTitleY = 1.11f, SignUseY = 0.98f, SignPriceY = 0.85f;
    const float SignUseMaxWidth = 0.82f, SignUseLineHeight = 0.09f;
    public const float LotHalf = (float)(TownTuning.RowDepth * 0.5);
    public const int MaxInhabitants = 100;
    const float Margin = 8f, MinRadius = 50f, BoundaryHeight = 30f, GuildGroundMargin = 3f;
    const int BoundarySegments = 48, MaxTrees = 500;

    // Reserved 56 x 56 m guild plot centred on the origin; town plots stay outside PlazaRadius.
    public static readonly Rect GuildLand = Rect.MinMaxRect(
        -GuildPlanTuning.PlotHalf, -GuildPlanTuning.PlotHalf,
        GuildPlanTuning.PlotHalf, GuildPlanTuning.PlotHalf);

    public static bool IsGuildLand(Vector3 point) =>
        Mathf.Abs(point.x) <= GuildPlanTuning.PlotHalf && Mathf.Abs(point.z) <= GuildPlanTuning.PlotHalf;

    [System.Serializable]
    public class Plot
    {
        public int Index;
        public int PlanId;
        public int Band;
        public Vector3 Center;
        public Vector3[] Corners;
        public float FacingDegrees;
        public District District;
        public float PriceFactor;
        public float FrontWidth;
        public bool Occupied;

        public Vector3 FacingDirection
        {
            get
            {
                float rad = FacingDegrees * Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
            }
        }

        // The way a door with this turn faces (TownPlan.DoorDegrees), and the rotation of a building whose door faces it.
        public Vector3 DoorDirection(int turn)
        {
            float rad = (FacingDegrees - 90f * (turn & 3)) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
        }

        public Quaternion BuildingRotation(int turn) => Quaternion.LookRotation(-DoorDirection(turn));

        // The two corners of the plot's side that faces `dir`.
        public (Vector3 a, Vector3 b) SideFacing(Vector3 dir)
        {
            int best = 0;
            float bestAlong = float.NegativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                float along = Vector3.Dot(0.5f * (Corners[i] + Corners[(i + 1) % 4]) - Center, dir);
                if (along > bestAlong) { bestAlong = along; best = i; }
            }
            return (Corners[best], Corners[(best + 1) % 4]);
        }
    }

    // The side a home's door faces; the front when its saved side no longer opens onto a street.
    public int DoorTurnOf(Home h) =>
        h != null && h.DoorTurn != 0 && Plan != null && Plan.DoorSideOpen(h.Plot, h.DoorTurn) ? h.DoorTurn & 3 : 0;

    public readonly struct TownTreeInfo
    {
        public readonly Vector3 Position;
        public readonly float CrownRadius;

        public TownTreeInfo(Vector3 position, float crownRadius)
        {
            Position = position;
            CrownRadius = crownRadius;
        }
    }

    sealed class SaleSignEntry
    {
        public Plot Plot;
        public GameObject Root;
        public GameObject TextRoot;
        public TextMesh UseMesh;
        public TextMesh PriceMesh;
        public Vector3 Position;
        public int ShownPrice;
        public bool ShownBusiness;
    }

    public TownPlan Plan { get; private set; }
    public int OpenBands { get; private set; }
    public List<Plot> Plots = new List<Plot>();
    public float BoundaryRadius { get; private set; }
    public int Inhabitants { get; private set; }
    public Transform MountainsRoot { get; private set; }
    public int SpotCount => spots.Count;
    public IReadOnlyList<Vector3> Spots => spots;
    public IReadOnlyList<TownTreeInfo> TownTrees => townTrees;
    public GreeneryField TownGreenery => plotGreenery;
    public bool IsTownDressed => dressed && dressing == null && !needPaint && !needLand;

    public Plot PlotByPlanId(int planId) => byPlanId.TryGetValue(planId, out var p) ? p : null;
    public Plot PlotAt(Vector3 point)
    {
        var tp = Plan?.PlotAt(point.x, point.z);
        return tp != null ? PlotByPlanId(tp.Id) : null;
    }
    public GameObject SaleSignFor(int planId) => saleSigns.TryGetValue(planId, out var entry) ? entry.Root : null;

    readonly List<Vector3> spots = new List<Vector3>();
    readonly Dictionary<int, Plot> byPlanId = new Dictionary<int, Plot>();
    readonly List<BoxCollider> segments = new List<BoxCollider>();
    readonly Dictionary<int, SaleSignEntry> saleSigns = new Dictionary<int, SaleSignEntry>();
    readonly List<GameObject> worldObjects = new List<GameObject>();
    readonly List<GameObject> openTownObjects = new List<GameObject>();
    readonly List<GameObject> freeGrassObjects = new List<GameObject>();
    readonly List<TownTreeInfo> townTrees = new List<TownTreeInfo>();

    TownGround ground;         // null: the flat surfaces (a scan or the shader is missing, or the legacy ring)
    GreeneryField landGreenery; // trees and bushes around the open town
    GreeneryField plotGreenery; // grass, flowers, shrubs, tall grass and trees on the free plots, plus avenue-verge and street-edge plants
    bool needPaint, needLand;   // still to do by Dress
    bool dressed;               // once the town has been dressed whole, later changes are spread over frames
    Coroutine dressing;
    Mesh lanes, roads;          // the streets' footprint, until it is painted
    GameObject lanesObject, roadsObject;
    int paintedHomesSignature;

    // The floor is one scanned surface (TownGround) instead of separate flat meshes.
    public static bool PaintsGround => !OldMountainRing && OutdoorSurfaces.TownReady();

    Material baseMat, plainDirtMat, troddenRoadMat, cobbleMat, stoneBorderMat, grassPatchMat, grassTuftMat;
    Mesh cube, signMesh;
    Material[] houseSignMaterials, businessSignMaterials;
    float ox, oz;
    int free;
    bool hasStarted;
    Guild boundGuild;
    FurnitureStyle townStyle;
    double maxBoundaryCorridorRadius;

    static Texture2D plainDirtTexture;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBoot()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != ArenaBootstrap.SceneName) Boot();
    }

    static void Boot() => new GameObject("Territorio").AddComponent<Territory>();
    internal static void BootTerritory() => Boot();

    public void BindGuild(int guildSeed, Guild guild)
    {
        boundGuild = guild;
        if (!hasStarted)
        {
            seed = guildSeed;
            return;
        }
        if (seed != guildSeed || Plan == null)
        {
            seed = guildSeed;
            RebuildForSeed();
        }
        else
        {
            SyncTown(guild);
            RefreshSignPrices();
        }
    }

    void Start()
    {
        hasStarted = true;
        var gb = FindAnyObjectByType<GuildBootstrap>();
        if (gb != null)
        {
            boundGuild ??= gb.Guild;
            if (gb.HasHallSeed) seed = gb.HallSeed;
        }

        cube = PrimitiveMesh(PrimitiveType.Cube, out baseMat);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = FogStart;
        RenderSettings.fogEndDistance = FogEnd;
        RenderSettings.fogColor = HorizonSkyColor;

        for (int i = 0; i < BoundarySegments; i++)
        {
            var segment = new GameObject("Limite", typeof(BoxCollider));
            segment.transform.SetParent(transform, false);
            segments.Add(segment.GetComponent<BoxCollider>());
        }

        RebuildForSeed();

        // Every second and not in Start: the NPCs are created by GuildBootstrap and may not exist yet.
        InvokeRepeating(nameof(Check), 0f, 1f);
        if (gb != null) gb.RefreshTown();
    }

    void Update()
    {
        UpdateSaleSignTexts();
    }

    void OnDestroy() => ground?.Destroy();

    void RebuildForSeed()
    {
        ClearObjectList(worldObjects);
        ClearOpenTownMeshes();
        ClearFreeGrass();
        ClearSaleSigns();
        Plots.Clear();
        byPlanId.Clear();
        spots.Clear();
        townTrees.Clear();
        paintedHomesSignature = 0;
        MountainsRoot = null;
        signMesh = null;
        houseSignMaterials = businessSignMaterials = null;

        var rng = new System.Random(seed);
        ox = (float)rng.NextDouble() * 1000f;
        oz = (float)rng.NextDouble() * 1000f;

        Plan = TownPlan.Generate(seed);
        foreach (var tp in Plan.Plots)
            spots.Add(new Vector3((float)tp.Centre.X, 0f, (float)tp.Centre.Z));

        townStyle = FurnitureStyle.FromSeed(seed);
        EnsureTownMaterials();
        if (dressing != null) StopCoroutine(dressing);
        dressing = null;
        dressed = false;
        // the old seed's plants go with it; this seed's build asks for its own paint and land again
        if (plotGreenery) Destroy(plotGreenery.gameObject);
        if (landGreenery) Destroy(landGreenery.gameObject);
        plotGreenery = landGreenery = null;
        needPaint = needLand = false;
        ground?.Destroy();
        ground = PaintsGround ? new TownGround(TownMapFromTerrainUv) : null;

        CreateTerrain();
        if (!OldMountainRing) CreateMountainRanges();
        if (!Greenery.Ready) CreateForests(rng); // else PlantSurroundings
        BuildEsplanadeCobbles();

        OpenBands = 0;
        SyncTown(boundGuild);

        Debug.Assert(Height((float)Plan.WallRadius(0.0), 0f) == 0f
            && Height(0f, -(float)Plan.WallRadius(TownTuning.MainAvenueAngle)) == 0f,
            "The town interior and gate must fall on flat terrain");
    }

    void EnsureTownMaterials()
    {
        cobbleMat = Furniture.Tinted(
            Color.Lerp(townStyle.Stone.Material.color, new Color(0.55f, 0.55f, 0.55f), 0.5f),
            Furniture.Cobbles, 0.9f, 0.1f).Material;
        troddenRoadMat = MaterialFor(Color.white, 0f, Color.black, false, GuildBootstrap.SharedRoadTexture, 0.04f);
        plainDirtMat = MaterialFor(Color.white, 0f, Color.black, false, PlainDirtTexture(), 0.04f);
        stoneBorderMat = townStyle.Stone.Material;
        grassPatchMat = Paint(new Color(0.30f, 0.49f, 0.20f));
        grassTuftMat = Paint(new Color(0.25f, 0.45f, 0.17f));
    }

    public void SyncTown(Guild guild) => SyncTownInternal(guild, false);

    void SyncTownInternal(Guild guild, bool forceFreeGrassRebuild)
    {
        if (Plan == null) return;
        if (guild != null) boundGuild = guild;

        int ownedCount = boundGuild?.Homes.Count ?? 0;
        int targetBands = Math.Max(OpenBands, Plan.OpenBands(ownedCount));
        if (boundGuild != null)
        {
            for (int i = 0; i < boundGuild.Homes.Count; i++)
            {
                var tp = Plan.Plot(boundGuild.Homes[i].Plot);
                if (tp != null && tp.Band + 1 > targetBands)
                    targetBands = tp.Band + 1;
            }
        }
        targetBands = Math.Clamp(targetBands, Math.Min(TownTuning.OpenBandsAtStart, TownTuning.MaxBands), TownTuning.MaxBands);

        if (targetBands != OpenBands)
        {
            OpenBands = targetBands;
            RebuildOpenBandTown();
        }
        else
        {
            UpdatePlotOccupancy(forceFreeGrassRebuild);
        }
    }

    public void OnPlotsOccupiedChanged()
    {
        if (Plan == null) return;
        SyncTownInternal(boundGuild, true);
    }

    public void RefreshSignPrices()
    {
        foreach (var entry in saleSigns.Values)
            ApplySign(entry);
    }

    public void RefreshSign(int planId)
    {
        if (saleSigns.TryGetValue(planId, out var entry))
            ApplySign(entry);
    }

    int PlotPrice(Plot plot)
    {
        if (boundGuild != null)
        {
            var tp = Plan?.Plot(plot.PlanId);
            if (tp != null) return boundGuild.PriceFor(tp);
            return boundGuild.PriceFor(boundGuild.IsBusiness(plot.PlanId) ? TownTuning.PriceFactor(plot.District, true) : plot.PriceFactor);
        }
        return (int)Math.Round(Guild.DefaultPlotPrice * plot.PriceFactor, MidpointRounding.AwayFromZero);
    }

    static string SignUseText(bool business) => business ? BusinessSignUseText : HouseSignUseText;

    void ApplySign(SaleSignEntry entry)
    {
        bool business = boundGuild != null && boundGuild.IsBusiness(entry.Plot.PlanId);
        int price = PlotPrice(entry.Plot);
        entry.ShownBusiness = business;
        entry.ShownPrice = price;
        if (entry.Root)
        {
            EnsureSignMesh();
            entry.Root.GetComponent<MeshRenderer>().sharedMaterials = business ? businessSignMaterials : houseSignMaterials;
        }
        if (entry.UseMesh)
        {
            string useText = SignUseText(business);
            entry.UseMesh.text = useText;
            float height = Mathf.Min(SignUseLineHeight, SignUseMaxWidth / Mathf.Max(1, useText.Length * 0.5f));
            entry.UseMesh.characterSize = height * 10f / entry.UseMesh.fontSize;
        }
        if (entry.PriceMesh) entry.PriceMesh.text = Currency.Format(price);
    }

    void RebuildOpenBandTown()
    {
        Plots.Clear();
        byPlanId.Clear();

        for (int i = 0; i < Plan.Plots.Count; i++)
        {
            var tp = Plan.Plots[i];
            if (tp.Band >= OpenBands) continue;
            var corners = new Vector3[4];
            for (int c = 0; c < 4; c++)
                corners[c] = new Vector3((float)tp.Corners[c].X, 0f, (float)tp.Corners[c].Z);
            var plot = new Plot
            {
                Index = Plots.Count,
                PlanId = tp.Id,
                Band = tp.Band,
                Center = new Vector3((float)tp.Centre.X, 0f, (float)tp.Centre.Z),
                Corners = corners,
                FacingDegrees = (float)tp.FacingDegrees,
                District = tp.District,
                PriceFactor = (float)tp.PriceFactor,
                FrontWidth = (float)tp.FrontWidth,
                Occupied = boundGuild != null && boundGuild.PlotTaken(tp.Id),
            };
            Plots.Add(plot);
            byPlanId[plot.PlanId] = plot;
        }

        ClearOpenTownMeshes();
        BuildStreets();
        BuildPlotBorders();
        needLand = true;
        RebuildFreePlotGrassAndSigns();
        FitBoundary();
        UpdateFreeCount();
    }

    void UpdatePlotOccupancy(bool forceFreeGrassRebuild)
    {
        bool occChanged = false;
        if (boundGuild != null)
        {
            free = 0;
            for (int i = 0; i < Plots.Count; i++)
            {
                bool taken = boundGuild.PlotTaken(Plots[i].PlanId);
                if (Plots[i].Occupied != taken)
                {
                    Plots[i].Occupied = taken;
                    occChanged = true;
                }
                if (!taken) free++;
            }
        }
        bool homesChanged = CurrentHomesSignature() != paintedHomesSignature;
        if (occChanged || forceFreeGrassRebuild)
        {
            BuildStreets();
            RebuildFreePlotGrassAndSigns();
        }
        else if (homesChanged)
        {
            BuildStreets();
            StartDressing();
        }
    }

    int CurrentHomesSignature()
    {
        if (boundGuild == null) return 0;
        unchecked
        {
            int hash = 17;
            for (int i = 0; i < boundGuild.Homes.Count; i++)
            {
                var h = boundGuild.Homes[i];
                hash = hash * 31 + h.Plot;
                hash = hash * 31 + (int)h.Stage;
                hash = hash * 31 + h.Seed;
                hash = hash * 31 + h.DoorTurn;
            }
            return hash;
        }
    }

    void UpdateFreeCount()
    {
        free = 0;
        for (int i = 0; i < Plots.Count; i++)
            if (!Plots[i].Occupied) free++;
    }

    void Check()
    {
        Inhabitants = FindObjectsByType<AdventurerNpc>().Length;
        if (Plan == null) return;
        if (boundGuild == null) boundGuild = FindAnyObjectByType<GuildBootstrap>()?.Guild;
        SyncTown(boundGuild);
        UpdateFreeCount();
    }

    // ---------- Terrain ----------

    float Noise(float x, float z, float scale) => Mathf.PerlinNoise(x * scale + ox, z * scale + oz);

    float Height(float x, float z)
    {
        if (OldMountainRing) return LegacyRingHeight(x, z);
        float d = Mathf.Sqrt(x * x + z * z);
        float angleDeg = Mathf.Atan2(z, x) * Mathf.Rad2Deg;
        float wallR = Plan != null ? (float)Plan.WallRadius(angleDeg) : (float)TownTuning.WallBaseRadius;
        float flatEdge = wallR + TerrainFlatMargin;
        float hillIn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(flatEdge, flatEdge + 55f, d));
        float hillOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HillEnd, HillEnd + 70f, d));
        float waves = Noise(x, z, 0.011f) * 0.65f + Noise(x, z, 0.032f) * 0.35f;
        float h = hillIn * hillOut * waves * MaxHillHeight;

        float gateZ = Plan != null
            ? -(float)Plan.WallRadius(TownTuning.MainAvenueAngle)
            : GuildBootstrap.MainRoadStartZ - GuildBootstrap.MainRoadLength;
        float gateDist = Mathf.Sqrt(x * x + (z - gateZ) * (z - gateZ));
        float gateMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(GateFlatRadius, GateFlatRadius + GateFlatBlend, gateDist));
        if (z <= 0f && z >= gateZ)
        {
            float roadMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(RoadFlattenHalf, RoadFlattenHalf + RoadFlattenBlend, Mathf.Abs(x)));
            h *= roadMask * gateMask;
        }
        else
        {
            h *= gateMask;
        }
        return h;
    }

    float LegacyRingHeight(float x, float z)
    {
        float d = Mathf.Sqrt(x * x + z * z);
        float legacyStart = (float)TownTuning.WallBaseRadius;
        float hills = Mathf.SmoothStep(0, 1, (d - legacyStart) / 60f);
        float mountains = Mathf.SmoothStep(0, 1, (d - MountainStart) / 150f);
        float waves = Noise(x, z, 0.012f) * 0.7f + Noise(x, z, 0.04f) * 0.3f;
        float v = Mathf.Abs(Noise(x, z, 0.007f) * 2 - 1);
        float ridge = 1 - v * Mathf.Sqrt(v);
        return hills * waves * 28f + mountains * (20f + ridge * ridge * 90f + Noise(x, z, 0.03f) * 10f);
    }

    // URP's Lit ignores vertex colors, so the color goes in a texture with one texel per vertex.
    void CreateTerrain()
    {
        int n = Mathf.RoundToInt(Size / Step) + 1;
        var vertices = new Vector3[n * n];
        var uv = new Vector2[n * n];
        var guildBounds = GuildHall.PlanBounds;
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float px = -Size / 2 + x * Step, pz = -Size / 2 + z * Step;
                float h = Height(px, pz);
                if (px > guildBounds.xMin - GuildGroundMargin && px < guildBounds.xMax + GuildGroundMargin
                    && pz > guildBounds.yMin - GuildGroundMargin && pz < guildBounds.yMax + GuildGroundMargin)
                    h -= 0.05f; // under the guild floor (face at y=0): no z-fighting
                vertices[z * n + x] = new Vector3(px, h, pz);
                uv[z * n + x] = new Vector2((x + 0.5f) / n, (z + 0.5f) / n);
            }

        // The quads under the town's map are a second submesh, with the map's own material.
        int edge = Mathf.RoundToInt((Size * 0.5f - TownGround.Half) / Step), far = n - 1 - edge;
        var land = new List<int>((n - 1) * (n - 1) * 6);
        var town = new List<int>();
        for (int z = 0; z < n - 1; z++)
            for (int x = 0; x < n - 1; x++)
            {
                int a = z * n + x, b = a + 1, c = a + n, d = c + 1;
                var list = ground != null && x >= edge && x < far && z >= edge && z < far ? town : land;
                list.Add(a); list.Add(c); list.Add(b);
                list.Add(b); list.Add(c); list.Add(d);
            }

        var colors = new Color32[n * n];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int x0 = Mathf.Max(x - 1, 0), x1 = Mathf.Min(x + 1, n - 1), z0 = Mathf.Max(z - 1, 0), z1 = Mathf.Min(z + 1, n - 1);
                float dx = (vertices[z * n + x1].y - vertices[z * n + x0].y) / ((x1 - x0) * Step);
                float dz = (vertices[z1 * n + x].y - vertices[z0 * n + x].y) / ((z1 - z0) * Step);
                colors[z * n + x] = GroundColor(vertices[z * n + x], Mathf.Sqrt(dx * dx + dz * dz));
            }
        var texture = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
        texture.SetPixels32(colors);
        texture.Apply();

        var mesh = new Mesh { name = "Terreno", indexFormat = IndexFormat.UInt32 };
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.subMeshCount = ground != null ? 2 : 1;
        mesh.SetTriangles(land, 0);
        if (ground != null) mesh.SetTriangles(town, 1);
        mesh.RecalculateNormals();

        var go = new GameObject("Terreno", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        go.transform.SetParent(transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        if (ground != null)
        {
            go.GetComponent<MeshRenderer>().sharedMaterials = new[] { OutdoorSurfaces.Town(texture, null), ground.Terrain };
        }
        else
        {
            var material = Paint(Color.white);
            material.mainTexture = texture;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
        go.GetComponent<MeshCollider>().sharedMesh = mesh;
        worldObjects.Add(go);
    }

    // TownGround.MapUv of the terrain's UVs (CreateTerrain: half a texel in, one texel per vertex).
    static Vector4 TownMapFromTerrainUv
    {
        get
        {
            float span = Size + Step, start = -Size * 0.5f - Step * 0.5f, side = 2f * TownGround.Half;
            return new Vector4(span / side, span / side, (start + TownGround.Half) / side, (start + TownGround.Half) / side);
        }
    }

    const float GrassPatchScale = 0.08f, GrassDryScale = 0.013f, GrassDryShare = 0.55f;
    static readonly Color GrassA = new Color(0.25f, 0.375f, 0.16f), GrassB = new Color(0.35f, 0.445f, 0.21f), GrassDry = new Color(0.44f, 0.445f, 0.24f);

    Color GrassColor(float x, float z) => Color.Lerp(
        Color.Lerp(GrassA, GrassB, Noise(x, z, GrassPatchScale)), GrassDry,
        GrassDryShare * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 0.8f, Noise(x + 700f, z + 300f, GrassDryScale))));

    Color GroundColor(Vector3 p, float slope)
    {
        Color grass = GrassColor(p.x, p.z);
        Color rock = Color.Lerp(new Color(0.40f, 0.38f, 0.36f), new Color(0.55f, 0.52f, 0.48f), Noise(p.x, p.z, 0.05f));
        float toRock = Mathf.Max(Mathf.InverseLerp(0.5f, 0.9f, slope), Mathf.InverseLerp(40f, 65f, p.y));
        float toSnow = Mathf.InverseLerp(100f, 112f, p.y + Noise(p.x, p.z, 0.04f) * 20f) * (1 - Mathf.InverseLerp(1.2f, 1.8f, slope));
        return Color.Lerp(Color.Lerp(grass, rock, toRock), new Color(0.95f, 0.96f, 0.98f), toSnow);
    }

    // ---------- Distant mountain ranges ----------

    struct RidgeSpec
    {
        public string Name;
        public float StartDeg, EndDeg, InnerRadius, OuterRadius, PeakHeight, SeedOffset;
    }

    // Layered distant mountain arcs with wide gaps and a clear > 35 degree corridor in the main road direction (-z).
    static readonly RidgeSpec[] MountainRidges =
    {
        new RidgeSpec { Name = "Cordillera Este Baja", StartDeg = 58f, EndDeg = 122f, InnerRadius = 640f, OuterRadius = 925f, PeakHeight = 165f, SeedOffset = 11.3f },
        new RidgeSpec { Name = "Cordillera Este Alta", StartDeg = 68f, EndDeg = 130f, InnerRadius = 960f, OuterRadius = 1335f, PeakHeight = 275f, SeedOffset = 37.7f },
        new RidgeSpec { Name = "Cordillera Norte Baja", StartDeg = 164f, EndDeg = 232f, InnerRadius = 635f, OuterRadius = 865f, PeakHeight = 145f, SeedOffset = 71.1f },
        new RidgeSpec { Name = "Cordillera Norte Media", StartDeg = 168f, EndDeg = 240f, InnerRadius = 850f, OuterRadius = 1160f, PeakHeight = 250f, SeedOffset = 109.4f },
        new RidgeSpec { Name = "Cordillera Norte Alta", StartDeg = 178f, EndDeg = 238f, InnerRadius = 1120f, OuterRadius = 1450f, PeakHeight = 320f, SeedOffset = 157.9f },
        new RidgeSpec { Name = "Cordillera Oeste Baja", StartDeg = 274f, EndDeg = 314f, InnerRadius = 650f, OuterRadius = 925f, PeakHeight = 170f, SeedOffset = 211.6f },
        new RidgeSpec { Name = "Cordillera Oeste Alta", StartDeg = 270f, EndDeg = 316f, InnerRadius = 945f, OuterRadius = 1315f, PeakHeight = 285f, SeedOffset = 263.2f },
    };

    void CreateMountainRanges()
    {
        var root = new GameObject("Cordilleras");
        root.transform.SetParent(transform, false);
        MountainsRoot = root.transform;
        worldObjects.Add(root);
        for (int i = 0; i < MountainRidges.Length; i++)
            BuildRidge(root.transform, MountainRidges[i]);
    }

    float RidgedFbm(float x, float z, float seedOffset)
    {
        float sum = 0f, freq = 0.0044f, amp = 0.55f, weight = 1f, norm = 0f;
        for (int o = 0; o < 4; o++)
        {
            float p = Mathf.PerlinNoise(x * freq + ox + seedOffset, z * freq + oz + seedOffset * 1.37f);
            float signal = 1f - Mathf.Abs(p * 2f - 1f);
            signal *= signal;
            signal *= weight;
            weight = Mathf.Clamp01(signal * 1.6f);
            sum += signal * amp;
            norm += amp;
            freq *= 2.15f;
            amp *= 0.5f;
        }
        return sum / norm;
    }

    void BuildRidge(Transform parent, RidgeSpec spec)
    {
        const int USteps = 88, VSteps = 20;
        int cols = USteps + 1, rows = VSteps + 1;
        var vertices = new Vector3[cols * rows];
        var uv = new Vector2[cols * rows];
        float midR = 0.5f * (spec.InnerRadius + spec.OuterRadius);
        float halfR = 0.5f * (spec.OuterRadius - spec.InnerRadius);
        float minR = MountainNear + 5f, maxR = MountainFar - 5f;

        for (int iu = 0; iu < cols; iu++)
        {
            float u = iu / (float)USteps;
            float deg = Mathf.Lerp(spec.StartDeg, spec.EndDeg, u);
            float rad = deg * Mathf.Deg2Rad;
            float arcFade = Mathf.SmoothStep(0f, 0.16f, u) * Mathf.SmoothStep(1f, 0.84f, u);
            float crestV = (Mathf.PerlinNoise(u * 4.5f + spec.SeedOffset, spec.SeedOffset * 0.7f) - 0.5f) * 0.45f;
            float radialShift = (Mathf.PerlinNoise(u * 3.2f + spec.SeedOffset * 1.9f, ox * 0.01f) - 0.5f) * 16f;

            for (int iv = 0; iv < rows; iv++)
            {
                float v = -1f + 2f * iv / VSteps;
                float r = Mathf.Clamp(midR + v * halfR + radialShift * (1f - Mathf.Abs(v)), minR, maxR);
                float px = r * Mathf.Sin(rad);
                float pz = -r * Mathf.Cos(rad);

                float distFromCrest = Mathf.Abs(v - crestV) / (v > crestV ? (1f - crestV) : (1f + crestV));
                float crossProfile = Mathf.Pow(Mathf.Clamp01(1f - distFromCrest), 1.45f);
                float envelope = arcFade * crossProfile;

                float ridged = RidgedFbm(px, pz, spec.SeedOffset);
                float peakScale = Mathf.Clamp(spec.PeakHeight, MountainPeakMin, MountainPeakMax);
                float spur = 0.82f + 0.18f * Mathf.PerlinNoise(px * 0.015f + spec.SeedOffset, pz * 0.015f);
                float h = envelope * (0.28f + 0.72f * ridged) * peakScale * spur;
                if (envelope < 0.08f) h -= (1f - envelope / 0.08f) * 2f;

                int idx = iu * rows + iv;
                vertices[idx] = new Vector3(px, h, pz);
                uv[idx] = new Vector2((iu + 0.5f) / cols, (iv + 0.5f) / rows);
            }
        }

        var triangles = new int[USteps * VSteps * 6];
        int t = 0;
        for (int iu = 0; iu < USteps; iu++)
            for (int iv = 0; iv < VSteps; iv++)
            {
                int a = iu * rows + iv, b = a + 1, c = a + rows, d = c + 1;
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                triangles[t++] = b; triangles[t++] = d; triangles[t++] = c;
            }

        var colors = new Color32[cols * rows];
        for (int iu = 0; iu < cols; iu++)
            for (int iv = 0; iv < rows; iv++)
            {
                int idx = iu * rows + iv;
                Vector3 p = vertices[idx];
                int iu0 = Mathf.Max(iu - 1, 0), iu1 = Mathf.Min(iu + 1, USteps);
                int iv0 = Mathf.Max(iv - 1, 0), iv1 = Mathf.Min(iv + 1, VSteps);
                Vector3 du = vertices[iu1 * rows + iv] - vertices[iu0 * rows + iv];
                Vector3 dv = vertices[iu * rows + iv1] - vertices[iu * rows + iv0];
                Vector3 n = Vector3.Cross(du, dv).normalized;
                float slope = 1f - Mathf.Abs(n.y);
                float dist = Mathf.Sqrt(p.x * p.x + p.z * p.z);
                colors[idx] = MountainColor(p, slope, dist);
            }

        var tex = new Texture2D(cols, rows, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        tex.SetPixels32(colors);
        tex.Apply();

        var mesh = new Mesh { name = spec.Name };
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject(spec.Name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        var mat = Paint(Color.white);
        mat.mainTexture = tex;
        mat.SetFloat("_Smoothness", 0.05f);
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
    }

    Color MountainColor(Vector3 p, float slope, float dist)
    {
        Color foothill = Color.Lerp(new Color(0.24f, 0.34f, 0.21f), new Color(0.32f, 0.38f, 0.24f), Noise(p.x, p.z, 0.015f));
        Color rock = Color.Lerp(new Color(0.34f, 0.35f, 0.38f), new Color(0.47f, 0.44f, 0.41f), Noise(p.x, p.z, 0.025f));
        Color snow = new Color(0.92f, 0.95f, 0.99f);

        float toRock = Mathf.Max(Mathf.InverseLerp(0.18f, 0.45f, slope), Mathf.InverseLerp(28f, 80f, p.y));
        float snowNoise = (Noise(p.x, p.z, 0.02f) - 0.5f) * 35f;
        float toSnow = Mathf.InverseLerp(SnowLineMin, SnowLineMax, p.y + snowNoise) * (1f - Mathf.InverseLerp(0.55f, 0.85f, slope));
        Color baseColor = Color.Lerp(Color.Lerp(foothill, rock, toRock), snow, toSnow);

        float haze = Mathf.SmoothStep(MountainNear, MountainFar * 1.15f, dist) * 0.35f;
        return Color.Lerp(baseColor, HorizonSkyColor, haze);
    }

    // ---------- Forests ----------

    void CreateForests(System.Random rng)
    {
        Mesh cylinder = PrimitiveMesh(PrimitiveType.Cylinder, out _), sphere = PrimitiveMesh(PrimitiveType.Sphere, out _);
        var trunks = new List<CombineInstance>();
        var crowns = new[] { new List<CombineInstance>(), new List<CombineInstance>() };
        const float Spacing = 7f;
        float maxFlat = 0f;
        for (int a = 0; a < 360; a += 10)
            maxFlat = Mathf.Max(maxFlat, (float)Plan.WallRadius(a) + TerrainFlatMargin);
        float forest = maxFlat + 115f;
        float gateZ = -(float)Plan.WallRadius(TownTuning.MainAvenueAngle);

        for (float z = -forest; z < forest; z += Spacing)
            for (float x = -forest; x < forest; x += Spacing)
            {
                float px = x + (float)rng.NextDouble() * Spacing, pz = z + (float)rng.NextDouble() * Spacing;
                float angleDeg = Mathf.Atan2(pz, px) * Mathf.Rad2Deg;
                float minR = (float)Plan.WallRadius(angleDeg) + TerrainFlatMargin;
                float d2 = px * px + pz * pz;
                if (d2 < minR * minR || d2 > forest * forest) continue;
                // Keep the main road and gate corridor clear of trees.
                if (pz < 0f && pz > gateZ - 45f && (Mathf.Abs(px) < 14f || (Mathf.Abs(pz - gateZ) < 35f && Mathf.Abs(px) < 24f))) continue;

                float biome = Noise(px + 3000f, pz + 3000f, 0.01f);
                if (rng.NextDouble() >= Mathf.InverseLerp(0.55f, 0.8f, biome)) continue;
                float y = Height(px, pz);
                float slope = Mathf.Abs(Height(px + 1, pz) - y) + Mathf.Abs(Height(px, pz + 1) - y);
                if (y > 70f || slope > 0.7f) continue;
                // shortcut: on reaching the cap the last ones in the grid (north side) are cut; if it happens often, lower the density.
                if (trunks.Count >= MaxTrees) break;

                bool dense = biome > 0.68f;
                float tall = 2.5f + (float)rng.NextDouble() * 2.5f, wide = 3f + (float)rng.NextDouble() * 2.5f;
                var foot = new Vector3(px, y - 0.5f, pz);
                trunks.Add(new CombineInstance { mesh = cylinder,
                    transform = Matrix4x4.TRS(foot + Vector3.up * tall / 2, Quaternion.identity, new Vector3(0.5f, tall / 2, 0.5f)) });
                var crown = dense ? new Vector3(wide * 0.8f, wide * 1.8f, wide * 0.8f) : new Vector3(wide, wide * 1.1f, wide);
                crowns[dense ? 1 : 0].Add(new CombineInstance { mesh = sphere,
                    transform = Matrix4x4.TRS(foot + Vector3.up * (tall + crown.y * 0.2f), Quaternion.identity, crown) });
            }
        Combine("Troncos", trunks, new Color(0.35f, 0.22f, 0.12f));
        Combine("Copas", crowns[0], new Color(0.25f, 0.50f, 0.18f));
        Combine("Copas bosque", crowns[1], new Color(0.12f, 0.32f, 0.14f));
    }

    void Combine(string name, List<CombineInstance> parts, Color color)
    {
        if (parts.Count == 0) return;
        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        mesh.CombineMeshes(parts.ToArray(), true, true);
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = Paint(color);
        worldObjects.Add(go);
    }

    // ---------- Procedural Town Meshes ----------

    void BuildEsplanadeCobbles()
    {
        var bounds = GuildHall.PlanBounds;
        var angles = new List<float>();
        for (int i = 0; i < 72; i++) angles.Add(i * 5f);
        Vector2[] boxCorners =
        {
            new Vector2(bounds.xMin, bounds.yMin),
            new Vector2(bounds.xMax, bounds.yMin),
            new Vector2(bounds.xMax, bounds.yMax),
            new Vector2(bounds.xMin, bounds.yMax),
        };
        foreach (var c in boxCorners)
        {
            float deg = Mathf.Atan2(c.y, c.x) * Mathf.Rad2Deg;
            if (deg < 0f) deg += 360f;
            angles.Add(deg);
        }
        angles.Sort();

        var unique = new List<float>(angles.Count);
        foreach (float a in angles)
            if (unique.Count == 0 || Mathf.Abs(a - unique[unique.Count - 1]) > 0.05f)
                unique.Add(a);

        float RayRectDistance(float cos, float sin)
        {
            float tMin = float.MaxValue;
            if (cos > 1e-5f) tMin = Mathf.Min(tMin, bounds.xMax / cos);
            else if (cos < -1e-5f) tMin = Mathf.Min(tMin, bounds.xMin / cos);
            if (sin > 1e-5f) tMin = Mathf.Min(tMin, bounds.yMax / sin);
            else if (sin < -1e-5f) tMin = Mathf.Min(tMin, bounds.yMin / sin);
            return Mathf.Max(1f, tMin);
        }

        const float Y = 0.006f;
        const float Tile = 0.45f;
        const int Rings = 4;
        Vector2 Uv(Vector3 p) => ground != null ? TownGround.MapUv(p.x, p.z) : new Vector2(p.x * Tile, p.z * Tile);
        var mb = new MeshBuilder();
        int n = unique.Count;
        for (int i = 0; i < n; i++)
        {
            float a0 = unique[i] * Mathf.Deg2Rad;
            float a1 = unique[(i + 1) % n] * Mathf.Deg2Rad;
            float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
            float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
            float rIn0 = RayRectDistance(c0, s0), rIn1 = RayRectDistance(c1, s1);
            float rOut = (float)TownTuning.PlazaRadius;

            for (int r = 0; r < Rings; r++)
            {
                float t0 = r / (float)Rings, t1 = (r + 1) / (float)Rings;
                float ra0 = Mathf.Lerp(rIn0, rOut, t0), rb0 = Mathf.Lerp(rIn0, rOut, t1);
                float ra1 = Mathf.Lerp(rIn1, rOut, t0), rb1 = Mathf.Lerp(rIn1, rOut, t1);
                Vector3 p00 = new Vector3(ra0 * c0, Y, ra0 * s0);
                Vector3 p01 = new Vector3(rb0 * c0, Y, rb0 * s0);
                Vector3 p11 = new Vector3(rb1 * c1, Y, rb1 * s1);
                Vector3 p10 = new Vector3(ra1 * c1, Y, ra1 * s1);
                int i0 = mb.Add(p00, Uv(p00), Vector3.up);
                int i1 = mb.Add(p01, Uv(p01), Vector3.up);
                int i2 = mb.Add(p11, Uv(p11), Vector3.up);
                int i3 = mb.Add(p10, Uv(p10), Vector3.up);
                mb.Quad(i0, i3, i2, i1);
            }
        }

        worldObjects.Add(CreateMeshObject("Explanada", mb.Build("Explanada", false), ground != null ? ground.Slab : cobbleMat, ShadowCastingMode.Off));
    }

    void BuildStreets()
    {
        var plainMb = new MeshBuilder();
        var troddenMb = new MeshBuilder();
        const float PlainY = 0.010f;
        const float RingY = 0.013f;
        const float AveY = 0.022f;
        const float AngleStep = 2.5f;

        // 1. Plain dirt: FirstBandGap around PlazaRadius, BackGaps, alleys, and avenue shoulders inside open bands.
        AddPolarBand(plainMb, TownTuning.PlazaRadius - 0.15, TownTuning.FirstBandBaseRadius + 0.15,
            0.0, 360.0, PlainY, AngleStep, planWarp: true, outerWarpOnly: true);

        var plotsBySector = new Dictionary<(int band, int row, int sector), List<TownPlot>>();
        for (int i = 0; i < Plan.Plots.Count; i++)
        {
            var tp = Plan.Plots[i];
            if (tp.Band >= OpenBands) continue;
            var key = (tp.Band, tp.Row, tp.Sector);
            if (!plotsBySector.TryGetValue(key, out var list))
                plotsBySector[key] = list = new List<TownPlot>();
            list.Add(tp);
        }
        foreach (var list in plotsBySector.Values)
            list.Sort((a, b) => a.SectorAngleStart.CompareTo(b.SectorAngleStart));

        int aveCount = Plan.Avenues.Count;
        for (int band = 0; band < OpenBands; band++)
        {
            double bandBase = TownPlan.BandStartRadius(band);
            double backGapMid = bandBase + TownTuning.RowDepth;
            double gapR0 = backGapMid - TownTuning.BackGap - 0.05;
            double gapR1 = backGapMid + TownTuning.BackGap + 0.05;

            for (int sector = 0; sector < aveCount; sector++)
            {
                var aveStart = Plan.Avenues[sector];
                var aveEnd = Plan.Avenues[(sector + 1) % aveCount];
                double span = PositiveMod(aveEnd.AngleDegrees - aveStart.AngleDegrees, 360.0);
                double usableStart = aveStart.IsMain && band >= TownTuning.CampFromBand ? TownTuning.CampHalfAngle : 0.0;
                double usableEnd = aveEnd.IsMain && band >= TownTuning.CampFromBand ? span - TownTuning.CampHalfAngle : span;
                if (usableEnd <= usableStart) continue;

                AddPolarBand(plainMb, gapR0, gapR1,
                    aveStart.AngleDegrees + usableStart, aveStart.AngleDegrees + usableEnd,
                    PlainY, AngleStep, planWarp: true);

                for (int row = 0; row < TownTuning.RowsPerBand; row++)
                {
                    double rInner = bandBase + row * TownTuning.RowDepth;
                    double rOuter = rInner + TownTuning.RowDepth;
                    if (row == 0) rOuter -= TownTuning.BackGap; else rInner += TownTuning.BackGap;

                    plotsBySector.TryGetValue((band, row, sector), out var rowPlots);
                    double cursor = usableStart;
                    if (rowPlots != null)
                    {
                        for (int p = 0; p < rowPlots.Count; p++)
                        {
                            double ps = Math.Max(usableStart, rowPlots[p].SectorAngleStart);
                            double pe = Math.Min(usableEnd, rowPlots[p].SectorAngleEnd);
                            if (ps > cursor + 1e-4)
                                AddPolarBand(plainMb, rInner, rOuter, aveStart.AngleDegrees + cursor, aveStart.AngleDegrees + ps, PlainY, AngleStep, planWarp: true);
                            cursor = Math.Max(cursor, pe);
                        }
                    }
                    if (usableEnd > cursor + 1e-4)
                        AddPolarBand(plainMb, rInner, rOuter, aveStart.AngleDegrees + cursor, aveStart.AngleDegrees + usableEnd, PlainY, AngleStep, planWarp: true);
                }
            }

            // 2. Ring streets (trodden dirt with wheel ruts).
            double ringR0 = bandBase + TownTuning.BandDepth;
            double ringR1 = ringR0 + TownTuning.RingStreetWidth;
            AddRingStreet(troddenMb, ringR0, ringR1, RingY, AngleStep);
        }

        // 3. Minor avenues (trodden dirt with wheel ruts; the main avenue is Camino principal).
        double outerBase = Plan.OuterStreetBaseRadius(OpenBands);
        for (int i = 0; i < aveCount; i++)
        {
            var av = Plan.Avenues[i];
            if (av.IsMain) continue;
            AddMinorAvenue(troddenMb, av, outerBase, AveY);
        }

        // 4. Dirt paths from each home's door straight to its plot front edge and just past it.
        if (boundGuild != null)
        {
            for (int i = 0; i < boundGuild.Homes.Count; i++)
            {
                var home = boundGuild.Homes[i];
                var plot = PlotByPlanId(home.Plot);
                var tp = Plan.Plot(home.Plot);
                if (plot == null || tp == null) continue;
                int turn = DoorTurnOf(home);
                Vector3 door = plot.Center + plot.BuildingRotation(turn)
                    * Furniture.Layout(home.Seed, home.Stage, plot.District).DoorStep;
                var (edgeA, edgeB) = plot.SideFacing(plot.DoorDirection(turn));
                AddDoorPath(plainMb, door, edgeA, edgeB, plot.DoorDirection(turn), PlainY);
            }
        }
        paintedHomesSignature = CurrentHomesSignature();

        if (lanes) Destroy(lanes);
        if (roads) Destroy(roads);
        lanes = plainMb.Build("Calles tierra", false);
        roads = troddenMb.Build("Calles principales", false);
        if (ground != null)
        {
            needPaint = true; // Dress
            return;
        }
        if (lanesObject) { openTownObjects.Remove(lanesObject); Destroy(lanesObject); }
        if (roadsObject) { openTownObjects.Remove(roadsObject); Destroy(roadsObject); }
        lanesObject = CreateMeshObject("Calles tierra", lanes, plainDirtMat, ShadowCastingMode.Off);
        roadsObject = CreateMeshObject("Calles principales", roads, troddenRoadMat, ShadowCastingMode.Off);
        openTownObjects.Add(lanesObject);
        openTownObjects.Add(roadsObject);
    }

    static void AddDoorPath(MeshBuilder mb, Vector3 door, Vector3 edgeA, Vector3 edgeB, Vector3 facingDirection, float y)
    {
        const float Tile = 0.25f;
        Vector2 door2 = new Vector2(door.x, door.z);
        Vector2 a2 = new Vector2(edgeA.x, edgeA.z);
        Vector2 b2 = new Vector2(edgeB.x, edgeB.z);
        Vector2 ab = b2 - a2;
        float abLenSq = ab.sqrMagnitude;
        float t = abLenSq > 1e-6f ? Mathf.Clamp01(Vector2.Dot(door2 - a2, ab) / abLenSq) : 0.5f;
        Vector2 edgePt2 = a2 + ab * t;
        Vector2 dir2 = edgePt2 - door2;
        if (dir2.sqrMagnitude > 1e-6f) dir2.Normalize();
        else dir2 = new Vector2(facingDirection.x, facingDirection.z).normalized;

        Vector2 end2 = edgePt2 + dir2 * DoorPathPastEdge;
        Vector2 side2 = new Vector2(dir2.y, -dir2.x) * (DoorPathWidth * 0.5f);

        Vector3 p0 = new Vector3(door2.x - side2.x, y, door2.y - side2.y);
        Vector3 p1 = new Vector3(door2.x + side2.x, y, door2.y + side2.y);
        Vector3 p2 = new Vector3(end2.x + side2.x, y, end2.y + side2.y);
        Vector3 p3 = new Vector3(end2.x - side2.x, y, end2.y - side2.y);

        int v0 = mb.Add(p0, new Vector2(p0.x * Tile, p0.z * Tile), Vector3.up);
        int v1 = mb.Add(p1, new Vector2(p1.x * Tile, p1.z * Tile), Vector3.up);
        int v2 = mb.Add(p2, new Vector2(p2.x * Tile, p2.z * Tile), Vector3.up);
        int v3 = mb.Add(p3, new Vector2(p3.x * Tile, p3.z * Tile), Vector3.up);
        mb.Quad(v0, v3, v2, v1);
    }

    void AddPolarBand(MeshBuilder mb, double r0Base, double r1Base, double angleStartDeg, double angleEndDeg,
        float y, float maxStepDeg, bool planWarp, bool outerWarpOnly = false)
    {
        double span = angleEndDeg - angleStartDeg;
        if (span <= 1e-5) return;
        int steps = Math.Max(1, (int)Math.Ceiling(span / maxStepDeg));
        const float Tile = 0.25f;

        for (int i = 0; i < steps; i++)
        {
            double a0 = angleStartDeg + span * (i / (double)steps);
            double a1 = angleStartDeg + span * ((i + 1) / (double)steps);
            double rIn0 = planWarp && !outerWarpOnly ? Plan.Radius(r0Base, a0) : r0Base;
            double rIn1 = planWarp && !outerWarpOnly ? Plan.Radius(r0Base, a1) : r0Base;
            double rOut0 = planWarp ? Plan.Radius(r1Base, a0) : r1Base;
            double rOut1 = planWarp ? Plan.Radius(r1Base, a1) : r1Base;

            Vector3 p00 = PolarVec(rIn0, a0, y);
            Vector3 p01 = PolarVec(rOut0, a0, y);
            Vector3 p11 = PolarVec(rOut1, a1, y);
            Vector3 p10 = PolarVec(rIn1, a1, y);
            int v0 = mb.Add(p00, new Vector2(p00.x * Tile, p00.z * Tile), Vector3.up);
            int v1 = mb.Add(p01, new Vector2(p01.x * Tile, p01.z * Tile), Vector3.up);
            int v2 = mb.Add(p11, new Vector2(p11.x * Tile, p11.z * Tile), Vector3.up);
            int v3 = mb.Add(p10, new Vector2(p10.x * Tile, p10.z * Tile), Vector3.up);
            mb.Quad(v0, v3, v2, v1);
        }
    }

    void AddRingStreet(MeshBuilder mb, double r0Base, double r1Base, float y, float stepDeg)
    {
        int steps = Math.Max(8, (int)Math.Ceiling(360.0 / stepDeg));
        double rMid = 0.5 * (r0Base + r1Base);
        double vDist = 0.0;
        const int WidthDivs = 4;

        for (int i = 0; i < steps; i++)
        {
            double a0 = 360.0 * (i / (double)steps);
            double a1 = 360.0 * ((i + 1) / (double)steps);
            double rIn0 = Plan.Radius(r0Base, a0), rOut0 = Plan.Radius(r1Base, a0);
            double rIn1 = Plan.Radius(r0Base, a1), rOut1 = Plan.Radius(r1Base, a1);
            double arcStep = rMid * (a1 - a0) * Mathf.Deg2Rad;
            double v0 = vDist * 0.15;
            double v1 = (vDist + arcStep) * 0.15;
            vDist += arcStep;

            int row0 = mb.VertexCount;
            for (int c = 0; c <= WidthDivs; c++)
            {
                float u = c / (float)WidthDivs;
                double r = rIn0 + (rOut0 - rIn0) * u;
                mb.Add(PolarVec(r, a0, y), new Vector2(u, (float)v0), Vector3.up);
            }
            int row1 = mb.VertexCount;
            for (int c = 0; c <= WidthDivs; c++)
            {
                float u = c / (float)WidthDivs;
                double r = rIn1 + (rOut1 - rIn1) * u;
                mb.Add(PolarVec(r, a1, y), new Vector2(u, (float)v1), Vector3.up);
            }
            for (int c = 0; c < WidthDivs; c++)
                mb.Quad(row0 + c, row1 + c, row1 + c + 1, row0 + c + 1);
        }
    }

    void AddMinorAvenue(MeshBuilder mb, Avenue av, double outerBase, float y)
    {
        double rad = av.AngleDegrees * Mathf.Deg2Rad;
        Vector3 dir = new Vector3((float)Math.Cos(rad), 0f, (float)Math.Sin(rad));
        Vector3 right = new Vector3(dir.z, 0f, -dir.x);
        float halfW = (float)av.Width * 0.5f;
        float startR = (float)TownTuning.PlazaRadius - 0.5f;
        float endR = (float)Plan.Radius(outerBase, av.AngleDegrees);
        int rows = Math.Max(2, Mathf.CeilToInt((endR - startR) / 4f));
        const int Cols = 4;

        int startVert = mb.VertexCount;
        for (int r = 0; r <= rows; r++)
        {
            float dist = Mathf.Lerp(startR, endR, r / (float)rows);
            float v = (dist - startR) * 0.15f;
            for (int c = 0; c <= Cols; c++)
            {
                float u = c / (float)Cols;
                float lat = (u * 2f - 1f) * halfW;
                Vector3 pos = dir * dist + right * lat + Vector3.up * y;
                mb.Add(pos, new Vector2(u, v), Vector3.up);
            }
        }
        int stride = Cols + 1;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < Cols; c++)
            {
                int a = startVert + r * stride + c;
                int b = a + 1;
                int d = a + stride;
                int e = d + 1;
                mb.Quad(a, d, e, b);
            }
    }

    void BuildPlotBorders()
    {
        var mb = new MeshBuilder();
        var prng = new System.Random(seed ^ 0x51A7);
        for (int i = 0; i < Plots.Count; i++)
        {
            var plot = Plots[i];
            int tpRow = Plan.Plot(plot.PlanId)?.Row ?? 0;
            int frontEdge = tpRow == 0 ? 0 : 2;
            for (int e = 0; e < 4; e++)
            {
                Vector3 a = plot.Corners[e];
                Vector3 b = plot.Corners[(e + 1) & 3];
                Vector3 toCenterA = (plot.Center - a).normalized;
                Vector3 toCenterB = (plot.Center - b).normalized;
                a += toCenterA * 0.16f;
                b += toCenterB * 0.16f;

                float len = Vector3.Distance(a, b);
                if (len < 0.8f) continue;
                Vector3 dir = (b - a) / len;
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                float mid = len * 0.5f;

                int count = Mathf.Max(2, Mathf.FloorToInt(len / 0.95f));
                for (int s = 0; s < count; s++)
                {
                    float t = (s + 0.5f) / count * len;
                    if (e == frontEdge && Mathf.Abs(t - mid) < 0.85f) continue; // gap for sale sign / front gate
                    Vector3 center = a + dir * t;
                    float sx = 0.66f + (float)prng.NextDouble() * 0.18f;
                    float sy = 0.12f + (float)prng.NextDouble() * 0.05f;
                    float sz = 0.22f + (float)prng.NextDouble() * 0.06f;
                    AddBox(mb, center + Vector3.up * (sy * 0.5f), dir, side, Vector3.up, sx, sy, sz);
                }
            }
        }
        openTownObjects.Add(CreateMeshObject("Bordes parcelas", mb.Build("Bordes parcelas", true), stoneBorderMat, ShadowCastingMode.On));
    }

    void RebuildFreePlotGrassAndSigns()
    {
        ClearFreeGrass();

        var patchMb = new MeshBuilder();
        var tuftMb = new MeshBuilder();
        var grng = new System.Random(seed ^ 0x3A55);

        var stillFreeIds = new HashSet<int>();

        for (int i = 0; i < Plots.Count; i++)
        {
            var plot = Plots[i];
            if (plot.Occupied) continue;
            stillFreeIds.Add(plot.PlanId);

            // Short grass patch inset slightly inside the stone border.
            Vector3[] q = new Vector3[4];
            for (int c = 0; c < 4; c++)
                q[c] = Vector3.Lerp(plot.Corners[c], plot.Center, 0.03f) + Vector3.up * 0.024f;

            int v0 = patchMb.Add(q[0], new Vector2(q[0].x * 0.2f, q[0].z * 0.2f), Vector3.up);
            int v1 = patchMb.Add(q[1], new Vector2(q[1].x * 0.2f, q[1].z * 0.2f), Vector3.up);
            int v2 = patchMb.Add(q[2], new Vector2(q[2].x * 0.2f, q[2].z * 0.2f), Vector3.up);
            int v3 = patchMb.Add(q[3], new Vector2(q[3].x * 0.2f, q[3].z * 0.2f), Vector3.up);
            patchMb.Quad(v0, v1, v2, v3);

            // Scattered short grass tufts inside the plot.
            for (int t = 0; t < 6; t++)
            {
                float u = 0.16f + (float)grng.NextDouble() * 0.68f;
                float v = 0.16f + (float)grng.NextDouble() * 0.68f;
                Vector3 pos = Vector3.Lerp(Vector3.Lerp(q[0], q[1], u), Vector3.Lerp(q[3], q[2], u), v);
                for (int b = 0; b < 3; b++)
                {
                    float yaw = (float)(grng.NextDouble() * Math.PI * 2.0);
                    Vector3 bd = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                    Vector3 bs = new Vector3(-bd.z, 0f, bd.x);
                    float h = 0.14f + (float)grng.NextDouble() * 0.12f;
                    Vector3 off = bd * ((float)grng.NextDouble() * 0.08f - 0.04f);
                    AddBox(tuftMb, pos + off + Vector3.up * (h * 0.5f), bd, bs, Vector3.up, 0.06f, h, 0.04f);
                }
            }

            // Sale sign at the middle of the front edge facing the street.
            bool business = boundGuild != null && boundGuild.IsBusiness(plot.PlanId);
            int price = PlotPrice(plot);
            if (!saleSigns.TryGetValue(plot.PlanId, out var entry))
            {
                entry = CreateSaleSign(plot, price, business);
                saleSigns[plot.PlanId] = entry;
            }
            else
            {
                entry.Plot = plot;
                ApplySign(entry);
            }
        }

        // Remove signs for sold plots.
        var toRemove = new List<int>();
        foreach (var id in saleSigns.Keys)
            if (!stillFreeIds.Contains(id)) toRemove.Add(id);
        for (int i = 0; i < toRemove.Count; i++)
        {
            if (saleSigns[toRemove[i]].Root) Destroy(saleSigns[toRemove[i]].Root);
            saleSigns.Remove(toRemove[i]);
        }

        StartDressing();
        if (ground != null && Greenery.Ready)
        {
            UpdateSaleSignTexts();
            return;
        }
        if (patchMb.VertexCount > 0)
            freeGrassObjects.Add(CreateMeshObject("Pasto parcelas", patchMb.Build("Pasto parcelas", false), grassPatchMat, ShadowCastingMode.Off));
        if (tuftMb.VertexCount > 0)
            freeGrassObjects.Add(CreateMeshObject("Matas parcelas", tuftMb.Build("Matas parcelas", true), grassTuftMat, ShadowCastingMode.Off));
        UpdateSaleSignTexts();
    }

    // ---------- Plants ----------

    const float PlotGrassMinScale = 0.5f, PlotGrassMaxScale = 0.85f; // shorter than the meadows': someone cuts it
    const float PlotGrass = 0.9f, PlotWeeds = 0.03f, PlotFlowers = 0.8f; // per square metre at the High level; flowers only in patches
    const float PlotShrubs = 0.04f, PlotTallGrass = 0.45f; // per square metre at the High level; both in patches
    const float PlotInset = 0.5f;                  // metres off the plot's stone border
    const float FlowerPatchScale = 0.07f, FlowerPatchFrom = 0.52f;
    const float ShrubPatchScale = 0.08f, ShrubPatchFrom = 0.58f;
    const float TallGrassPatchScale = 0.07f, TallGrassPatchFrom = 0.58f;
    const float PlotShrubMinScale = 0.55f, PlotShrubMaxScale = 0.85f;
    const float PlotTallGrassMinScale = 0.70f, PlotTallGrassMaxScale = 1.0f;
    const float VergeGrass = 1.1f, VergeFlowers = 0.45f, VergeWidth = 1.6f; // per metre of road side
    public const float CrownClear = 1.0f;
    const float PlotTreesPerSquareMetre = 0.005f;
    const float PlotTreePatchScale = 0.03f, PlotTreePatchFrom = 0.35f, PlotTreePatchFull = 0.8f;
    const int PlotTreesMax = 4, PlotTreeTries = 12;
    const float PlotTreeEdgeClear = 0.5f, TrunkClearOfPlants = 1.2f;
    const float PlotTreeMinScale = 0.75f * GreeneryTuning.TreeMinScale;
    const float PlotTreeMaxScale = 0.95f * GreeneryTuning.TreeMaxScale;
    const float StreetTrunkRadius = 0.3f, StreetTrunkHeight = 3f;
    const float VergePlantMinOffset = 0.2f, VergePlantWidth = 1.2f;
    const float VergePlantsPerMetre = 0.6f, VergeCornerClear = 3f, VergeAvenueClear = 1.5f;
    const float VergeShrubMinScale = 0.35f, VergeShrubMaxScale = 0.55f;
    const float DoorPathWidth = 1.2f, DoorPathPastEdge = 0.5f;
    const float RimGrass = 0.5f, RimMetres = 16f;  // the strip just outside the town, per square metre
    const float LandSpacing = 8f;                  // grid of trees and bushes around the town
    const float LandDepth = 115f;                  // how far past the wall it goes, as the code-built forest did
    const float WoodsFrom = 0.5f, WoodsFull = 0.78f, WoodsDense = 0.68f; // biome noise
    const float ForestEdgeBand = 40f, ForestEdgePatchScale = 0.02f, ForestEdgePatchFrom = 0.55f;
    const float ForestEdgeTreeChance = 0.6f, ForestEdgePropChance = 0.35f;
    const float LoneTree = 0.07f, LoneBush = 0.10f;
    const int MaxLandTrees = 1200;
    const float LandTreeCull = 700f;
    const float RoadClearMetres = 14f, GateClearMetres = 24f;

    const double DressSliceMs = 4.0; // main thread time per frame while the town is dressed again

    // Paints the floor and plants what changed: at once the first time, in slices over the next frames after that. The old
    // plants stay until the new ones are in.
    void StartDressing()
    {
        if (dressing != null) StopCoroutine(dressing);
        dressing = null;
        var steps = Dress();
        if (dressed) dressing = StartCoroutine(steps);
        else while (steps.MoveNext()) { }
        dressed = true;
    }

    IEnumerator Dress()
    {
        if (needPaint && ground != null)
        {
            while (ground.Painting) yield return null; // one that a newer change overtook
            float half = (float)Plan.MainAvenue.Width * 0.5f;
            float end = -(float)Plan.WallRadius(TownTuning.MainAvenueAngle) - GuildBootstrap.MainRoadContinuePastGate;
            ground.Paint(lanes, roads, Rect.MinMaxRect(-half, end, half, -(float)TownTuning.PlazaRadius + 2f), cobbleMat.color, ox, oz, GrassColor);
            yield return null;
            while (dressed && ground.Painting) yield return null;
            ground.SendColour();
            yield return null;
            ground.SendLayers();
            needPaint = false;
            yield return null;
        }
        if (Greenery.Ready && ground != null)
        {
            var fresh = NewField("Pasto del pueblo");
            var freshTrees = new List<TownTreeInfo>();
            var planting = PlantFreePlots(fresh, freshTrees);
            while (planting.MoveNext()) yield return null;
            if (plotGreenery) Destroy(plotGreenery.gameObject);
            plotGreenery = fresh;
            townTrees.Clear();
            townTrees.AddRange(freshTrees);
            fresh.enabled = true;
        }
        if (Greenery.Ready && needLand)
        {
            var fresh = NewField("Vegetación alrededor del pueblo");
            fresh.TreeCullMetres = LandTreeCull;
            var planting = PlantSurroundings(fresh);
            while (planting.MoveNext()) yield return null;
            if (landGreenery) Destroy(landGreenery.gameObject);
            landGreenery = fresh;
            fresh.enabled = true;
            needLand = false;
        }
        dressing = null;
    }

    // Not drawn until it is whole. One that was left half planted goes first.
    GreeneryField NewField(string name)
    {
        foreach (var left in GetComponentsInChildren<GreeneryField>())
            if (!left.enabled) Destroy(left.gameObject);
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var field = go.AddComponent<GreeneryField>();
        field.enabled = false;
        return field;
    }

    static void Plant(GreeneryField field, System.Random rng, GreeneryRole role, Vector3 at, float minScale, float maxScale, float pick = -1f, bool matchTallGrassHeight = false)
    {
        var kinds = Greenery.Of(role);
        if (kinds.Length == 0) return;
        float roll = pick >= 0f ? pick : (float)rng.NextDouble();
        int kind = kinds[(int)(roll * kinds.Length) % kinds.Length];
        float scale = Mathf.Lerp(minScale, maxScale, (float)rng.NextDouble());
        float heightScale = matchTallGrassHeight ? GreeneryTuning.TallGrassHeight / Greenery.Kinds[kind].Height * scale : scale;
        field.Add(kind, at, (float)rng.NextDouble() * 360f, scale, heightScale);
    }

    void TryPlantFlowerPatch(GreeneryField field, System.Random rng, Vector3 p)
    {
        if (Noise(p.x, p.z, FlowerPatchScale) < FlowerPatchFrom) return;
        float species = Noise(p.x + 500f, p.z, 0.02f) * 0.999f; // one flower per patch
        Plant(field, rng, GreeneryRole.Flower, p, GreeneryTuning.ScatterMinScale, GreeneryTuning.ScatterMaxScale, species);
    }

    // Trees, grass, weeds, flowers, shrubs and tall grass on unoccupied plots, plus avenue-verge and street-edge plants.
    IEnumerator PlantFreePlots(GreeneryField field, List<TownTreeInfo> freshTrees)
    {
        field.NoShadows = true;
        field.TreeCullMetres = LandTreeCull;
        var slice = System.Diagnostics.Stopwatch.StartNew();
        float density = Greenery.DensityScale;
        var broadleaf = Greenery.Of(GreeneryRole.Broadleaf);
        var kinds = Greenery.Kinds;

        bool TryAcceptPlotTree(Vector2 pos, float crownRadius, Vector3[] corners)
        {
            if (!PointInQuad(pos, corners)) return false;
            if (MinEdgeDistance(pos, corners) < crownRadius + PlotTreeEdgeClear) return false;
            if (pos.magnitude < (float)TownTuning.PlazaRadius + crownRadius + CrownClear) return false;
            if (NearTent(pos.x, pos.y)) return false;
            if (!ClearOfTownTrees(pos, crownRadius, freshTrees)) return false;
            return true;
        }

        foreach (var plot in Plots)
        {
            if (plot.Occupied) continue;
            var plotRng = new System.Random(unchecked(seed ^ 0x3A55 ^ (plot.PlanId * 7919)));
            var c = plot.Corners;
            float width = Vector3.Distance(c[0], c[1]), depth = Vector3.Distance(c[1], c[2]);
            float u0 = Mathf.Min(0.4f, PlotInset / width), v0 = Mathf.Min(0.4f, PlotInset / depth);
            float area = width * depth;

            int firstPlotTree = freshTrees.Count;
            if (broadleaf.Length > 0)
            {
                float patch = Noise(plot.Center.x + 3700f, plot.Center.z + 2300f, PlotTreePatchScale);
                if (patch >= PlotTreePatchFrom)
                {
                    var treeRng = new System.Random(unchecked(seed ^ (plot.PlanId * 48611) ^ 0x2F41));
                    float patchShare = Mathf.InverseLerp(PlotTreePatchFrom, PlotTreePatchFull, patch);
                    int baseCount = Mathf.RoundToInt(area * PlotTreesPerSquareMetre);
                    int treeCount = Mathf.Min(PlotTreesMax, Mathf.RoundToInt(baseCount * patchShare));
                    for (int t = 0; t < treeCount; t++)
                    {
                        for (int attempt = 0; attempt < PlotTreeTries; attempt++)
                        {
                            float u = (float)treeRng.NextDouble(), v = (float)treeRng.NextDouble();
                            Vector3 p = Vector3.Lerp(Vector3.Lerp(c[0], c[1], u), Vector3.Lerp(c[3], c[2], u), v);
                            int kind = broadleaf[treeRng.Next(broadleaf.Length)];
                            float scale = Mathf.Lerp(PlotTreeMinScale, PlotTreeMaxScale, (float)treeRng.NextDouble());
                            float yaw = (float)treeRng.NextDouble() * 360f;
                            float crownRadius = kinds[kind].Radius * scale;
                            if (!TryAcceptPlotTree(new Vector2(p.x, p.z), crownRadius, c)) continue;
                            PlantTownTree(field, freshTrees, kind, p.x, p.z, yaw, scale, crownRadius);
                            break;
                        }
                    }
                }
            }

            bool ClearOfPlotTrunks(Vector3 p)
            {
                float clearSq = TrunkClearOfPlants * TrunkClearOfPlants;
                for (int t = firstPlotTree; t < freshTrees.Count; t++)
                {
                    Vector3 tp = freshTrees[t].Position;
                    float dx = p.x - tp.x, dz = p.z - tp.z;
                    if (dx * dx + dz * dz < clearSq) return false;
                }
                return true;
            }

            void Cover(GreeneryRole role, float perMetre)
            {
                int count = Mathf.RoundToInt(area * perMetre * density);
                for (int i = 0; i < count; i++)
                {
                    float u = Mathf.Lerp(u0, 1f - u0, (float)plotRng.NextDouble()), v = Mathf.Lerp(v0, 1f - v0, (float)plotRng.NextDouble());
                    var p = Vector3.Lerp(Vector3.Lerp(c[0], c[1], u), Vector3.Lerp(c[3], c[2], u), v);
                    if (ground.GrassAt(p.x, p.z) < 0.5f || !ClearOfPlotTrunks(p)) continue;
                    switch (role)
                    {
                        case GreeneryRole.Grass:
                            Plant(field, plotRng, role, p, PlotGrassMinScale, PlotGrassMaxScale);
                            break;
                        case GreeneryRole.Flower:
                            TryPlantFlowerPatch(field, plotRng, p);
                            break;
                        case GreeneryRole.Shrub:
                            if (Noise(p.x + 2100f, p.z + 1500f, ShrubPatchScale) >= ShrubPatchFrom)
                                Plant(field, plotRng, role, p, PlotShrubMinScale, PlotShrubMaxScale);
                            break;
                        case GreeneryRole.TallGrass:
                            if (Noise(p.x + 1200f, p.z + 800f, TallGrassPatchScale) >= TallGrassPatchFrom)
                                Plant(field, plotRng, role, p, PlotTallGrassMinScale, PlotTallGrassMaxScale, matchTallGrassHeight: true);
                            break;
                        default:
                            Plant(field, plotRng, role, p, GreeneryTuning.ScatterMinScale, GreeneryTuning.ScatterMaxScale);
                            break;
                    }
                }
            }

            Cover(GreeneryRole.Grass, PlotGrass);
            Cover(GreeneryRole.Weed, PlotWeeds);
            Cover(GreeneryRole.Flower, PlotFlowers);
            Cover(GreeneryRole.Shrub, PlotShrubs);
            Cover(GreeneryRole.TallGrass, PlotTallGrass);
            if (slice.Elapsed.TotalMilliseconds < DressSliceMs) continue;
            yield return null;
            slice.Restart();
        }

        var aveRng = new System.Random(unchecked(seed ^ 0x6A09));
        float half = (float)Plan.MainAvenue.Width * 0.5f, gate = (float)Plan.WallRadius(TownTuning.MainAvenueAngle);
        int tufts = Mathf.RoundToInt((gate - (float)TownTuning.PlazaRadius) * VergeGrass * density);
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < tufts; i++)
            {
                var p = new Vector3(side * (half + (float)aveRng.NextDouble() * VergeWidth), 0f, -Mathf.Lerp((float)TownTuning.PlazaRadius + 2f, gate - 4f, (float)aveRng.NextDouble()));
                if (ground.GrassAt(p.x, p.z) > 0.4f) Plant(field, aveRng, GreeneryRole.Grass, p, PlotGrassMinScale, PlotGrassMaxScale);
            }
        int vergeFlowers = Mathf.RoundToInt((gate - (float)TownTuning.PlazaRadius) * VergeFlowers * density);
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < vergeFlowers; i++)
            {
                var p = new Vector3(side * (half + (float)aveRng.NextDouble() * VergeWidth), 0f, -Mathf.Lerp((float)TownTuning.PlazaRadius + 2f, gate - 4f, (float)aveRng.NextDouble()));
                if (ground.GrassAt(p.x, p.z) > 0.4f && Plan.PlotAt(p.x, p.z) == null && !NearTent(p.x, p.z))
                    TryPlantFlowerPatch(field, aveRng, p);
            }

        // Low plants along the street-facing and side edges of every plot.
        foreach (var plot in Plots)
        {
            var tp = Plan.Plot(plot.PlanId);
            if (tp == null) continue;
            var vergeRng = new System.Random(unchecked(seed ^ (plot.PlanId * 48611) ^ 0x7E13));
            int backEdge = tp.Row == 0 ? 2 : 0;

            for (int e = 0; e < 4; e++)
            {
                if (e == backEdge) continue;
                Vector3 a = plot.Corners[e];
                Vector3 b = plot.Corners[(e + 1) & 3];
                float edgeLen = Vector3.Distance(a, b);
                float usableLen = edgeLen - 2f * VergeCornerClear;
                if (usableLen <= 0f) continue;

                Vector3 edgeDir = (b - a) / edgeLen;
                Vector3 normal = new Vector3(-edgeDir.z, 0f, edgeDir.x);
                Vector3 edgeMid = 0.5f * (a + b);
                if (Vector3.Dot(normal, edgeMid - plot.Center) < 0f) normal = -normal;

                int count = Mathf.RoundToInt(usableLen * VergePlantsPerMetre * density);
                for (int i = 0; i < count; i++)
                {
                    float t = Mathf.Lerp(VergeCornerClear, edgeLen - VergeCornerClear, (float)vergeRng.NextDouble());
                    float outDist = Mathf.Lerp(VergePlantMinOffset, VergePlantWidth, (float)vergeRng.NextDouble());
                    Vector3 p = a + edgeDir * t + normal * outDist;

                    if (!Plan.IsStreet(p.x, p.z)) continue;
                    if (p.z < 0f && Mathf.Abs(p.x) < half - VergeAvenueClear) continue;
                    if (NearTent(p.x, p.z)) continue;

                    float roll = (float)vergeRng.NextDouble();
                    if (roll < 0.45f)
                        Plant(field, vergeRng, GreeneryRole.Weed, p, GreeneryTuning.ScatterMinScale, GreeneryTuning.ScatterMaxScale);
                    else if (roll < 0.80f)
                        TryPlantFlowerPatch(field, vergeRng, p);
                    else
                        Plant(field, vergeRng, GreeneryRole.Shrub, p, VergeShrubMinScale, VergeShrubMaxScale);
                }
            }
            if (slice.Elapsed.TotalMilliseconds >= DressSliceMs)
            {
                yield return null;
                slice.Restart();
            }
        }
    }

    static void PlantTownTree(GreeneryField field, List<TownTreeInfo> freshTrees, int kind, float x, float z, float yaw, float scale, float crownRadius)
    {
        field.Add(kind, new Vector3(x, -GreeneryTuning.TreeBaseSink, z), yaw, scale, scale);
        var colGo = new GameObject("Tronco", typeof(CapsuleCollider));
        colGo.transform.SetParent(field.transform, false);
        colGo.transform.position = new Vector3(x, StreetTrunkHeight * 0.5f, z);
        var col = colGo.GetComponent<CapsuleCollider>();
        col.radius = StreetTrunkRadius;
        col.height = StreetTrunkHeight;
        freshTrees.Add(new TownTreeInfo(new Vector3(x, 0f, z), crownRadius));
    }

    static bool ClearOfTownTrees(Vector2 pos, float crownRadius, List<TownTreeInfo> existing)
    {
        for (int i = 0; i < existing.Count; i++)
        {
            var other = existing[i];
            float req = crownRadius + other.CrownRadius;
            float dx = pos.x - other.Position.x, dz = pos.y - other.Position.z;
            if (dx * dx + dz * dz < req * req) return false;
        }
        return true;
    }

    static float MinEdgeDistance(Vector2 p, Vector3[] corners)
    {
        float minSq = float.MaxValue;
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = new Vector2(corners[i].x, corners[i].z);
            Vector2 b = new Vector2(corners[(i + 1) & 3].x, corners[(i + 1) & 3].z);
            float sq = PointToSegmentSqrDistance(p, a, b);
            if (sq < minSq) minSq = sq;
        }
        return Mathf.Sqrt(minSq);
    }

    static bool PointInQuad(Vector2 p, Vector3[] corners)
    {
        bool pos = false, neg = false;
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = new Vector2(corners[i].x, corners[i].z);
            Vector2 b = new Vector2(corners[(i + 1) & 3].x, corners[(i + 1) & 3].z);
            float cross = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            if (cross > 1e-4f) pos = true;
            else if (cross < -1e-4f) neg = true;
            if (pos && neg) return false;
        }
        return true;
    }

    static float PointToSegmentSqrDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 1e-8f) return (p - a).sqrMagnitude;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return (p - (a + ab * t)).sqrMagnitude;
    }

    // Trees, bushes and tall grass where nobody can walk: from just outside the open town to past the wall, thinned to lone trees
    // where the noise makes no wood. The gate, its road and the camp stay clear.
    IEnumerator PlantSurroundings(GreeneryField field)
    {
        var slice = System.Diagnostics.Stopwatch.StartNew();
        var rng = new System.Random(seed ^ 0x5B1D);
        float density = Greenery.DensityScale;
        double openBase = Plan.OuterStreetBaseRadius(OpenBands) + Margin;
        float gateZ = -(float)Plan.WallRadius(TownTuning.MainAvenueAngle);

        // Where the land starts in a direction: past the limit of the open town, or past the wall around the camp and the gate.
        float StartAt(float angle) => Mathf.Abs(Mathf.DeltaAngle(angle, (float)TownTuning.MainAvenueAngle)) <= TownTuning.CampHalfAngle + 4f
            ? (float)Plan.WallRadius(angle) + TerrainFlatMargin
            : (float)Plan.Radius(openBase, angle) + 2f;
        bool Clear(float x, float z) => z < 0f && z > gateZ - 60f && (Mathf.Abs(x) < RoadClearMetres || Mathf.Abs(z - gateZ) < 35f && Mathf.Abs(x) < GateClearMetres);

        float reach = 0f;
        for (int a = 0; a < 360; a += 10) reach = Mathf.Max(reach, (float)Plan.WallRadius(a) + TerrainFlatMargin + LandDepth);
        int trees = 0;
        for (float gz = -reach; gz < reach; gz += LandSpacing)
        {
            if (slice.Elapsed.TotalMilliseconds > DressSliceMs) { yield return null; slice.Restart(); }
            for (float gx = -reach; gx < reach; gx += LandSpacing)
            {
                float x = gx + (float)rng.NextDouble() * LandSpacing, z = gz + (float)rng.NextDouble() * LandSpacing;
                float treeRoll = (float)rng.NextDouble(), bushRoll = (float)rng.NextDouble(), propRoll = (float)rng.NextDouble();
                float r = Mathf.Sqrt(x * x + z * z);
                float startR = StartAt(Mathf.Atan2(z, x) * Mathf.Rad2Deg);
                if (r > reach || r < startR + 3f || Clear(x, z) || NearTent(x, z)) continue;
                var at = new Vector3(x, Height(x, z) - 0.1f, z);
                float biome = Noise(x + 3000f, z + 3000f, 0.01f);
                bool inEdgePatch = r - startR <= ForestEdgeBand && Noise(x + 4700f, z + 1900f, ForestEdgePatchScale) > ForestEdgePatchFrom;
                float treeChance = Mathf.Max(LoneTree, Mathf.InverseLerp(WoodsFrom, WoodsFull, biome));
                if (inEdgePatch) treeChance = Mathf.Max(treeChance, ForestEdgeTreeChance);
                // shortcut: past the cap the last rows (north) get no trees; lower the density if a seed reaches it.
                if (trees < MaxLandTrees && treeRoll < treeChance)
                {
                    trees++;
                    Plant(field, rng, biome > WoodsDense ? GreeneryRole.Conifer : GreeneryRole.Broadleaf, at, GreeneryTuning.TreeMinScale, GreeneryTuning.TreeMaxScale);
                }
                else if (inEdgePatch && propRoll < ForestEdgePropChance)
                {
                    GreeneryRole role = propRoll < ForestEdgePropChance * 0.45f ? GreeneryRole.Rock
                        : propRoll < ForestEdgePropChance * 0.75f ? GreeneryRole.Log : GreeneryRole.Stump;
                    Plant(field, rng, role, at, GreeneryTuning.ScatterMinScale, GreeneryTuning.ScatterMaxScale);
                }
                else if (bushRoll < LoneBush * (1f + biome))
                {
                    Plant(field, rng, bushRoll < LoneBush * 0.5f ? GreeneryRole.Shrub : GreeneryRole.Bush, at, GreeneryTuning.ScatterMinScale, GreeneryTuning.ScatterMaxScale);
                }
            }
        }

        // The rim the player sees from the outer street.
        double rim = Plan.OuterStreetBaseRadius(OpenBands);
        int grass = Mathf.RoundToInt(2f * Mathf.PI * (float)rim * RimMetres * RimGrass * density);
        for (int i = 0; i < grass; i++)
        {
            if (slice.Elapsed.TotalMilliseconds > DressSliceMs) { yield return null; slice.Restart(); }
            float angle = (float)rng.NextDouble() * 360f, r = (float)Plan.Radius(rim, angle) + 0.6f + (float)rng.NextDouble() * RimMetres;
            float x = r * Mathf.Cos(angle * Mathf.Deg2Rad), z = r * Mathf.Sin(angle * Mathf.Deg2Rad);
            if (Clear(x, z) || ground != null && ground.GrassAt(x, z) < 0.5f || NearTent(x, z)) continue;
            Plant(field, rng, i % 12 == 0 ? GreeneryRole.Weed : GreeneryRole.Grass, new Vector3(x, Height(x, z), z), GreeneryTuning.GrassMinScale, GreeneryTuning.GrassMaxScale);
        }
    }

    bool NearTent(float x, float z)
    {
        foreach (var t in Plan.TentSpots)
            if ((t.X - x) * (t.X - x) + (t.Z - z) * (t.Z - z) < 9.0) return true;
        double fx = Plan.CampfireSpot.X - x, fz = Plan.CampfireSpot.Z - z;
        return fx * fx + fz * fz < 16.0;
    }

    SaleSignEntry CreateSaleSign(Plot plot, int price, bool business)
    {
        EnsureSignMesh();
        var tp = Plan.Plot(plot.PlanId);
        Point2 frontMid = tp != null && tp.Row == 1
            ? 0.5 * (tp.Corners[3] + tp.Corners[2])
            : 0.5 * (tp.Corners[0] + tp.Corners[1]);
        Vector3 facing = plot.FacingDirection;
        Vector3 pos = new Vector3((float)frontMid.X, 0f, (float)frontMid.Z) - facing * 0.30f;

        var go = new GameObject($"Cartel parcela {plot.PlanId + 1}", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-facing));
        go.GetComponent<MeshFilter>().sharedMesh = signMesh;
        go.GetComponent<MeshRenderer>().sharedMaterials = business ? businessSignMaterials : houseSignMaterials;

        return new SaleSignEntry
        {
            Plot = plot,
            Root = go,
            Position = pos,
            ShownPrice = price,
            ShownBusiness = business,
        };
    }

    void EnsureSignMesh()
    {
        if (signMesh != null) return;
        var k = new FurnitureKit(4041, townStyle);
        // Wooden post, top cross-arm, and hanging board facing -z.
        k.Box(townStyle.DarkWood, new Vector3(0f, 0.72f, 0.02f), new Vector3(0.08f, 1.44f, 0.08f));
        k.Box(townStyle.DarkWood, new Vector3(0f, 1.38f, -0.05f), new Vector3(0.98f, 0.08f, 0.22f));
        foreach (float sx in new[] { -0.32f, 0.32f })
            k.Box(townStyle.Metal, new Vector3(sx, 1.24f, -0.08f), new Vector3(0.03f, 0.22f, 0.03f));
        var houseBoard = Furniture.Plain(HouseSignColor, 0f, 0.25f);
        var businessBoard = Furniture.Plain(BusinessSignColor, 0f, 0.25f);
        k.Box(houseBoard, new Vector3(0f, 0.98f, -0.08f), new Vector3(0.90f, 0.44f, 0.05f));

        var built = k.Build("MoldeCartel");
        // Combine the sub-meshes cleanly into a single shared mesh with materials preserved via a child container or single combined mesh.
        var filters = built.GetComponentsInChildren<MeshFilter>();
        if (filters.Length == 1)
        {
            signMesh = filters[0].sharedMesh;
            houseSignMaterials = filters[0].GetComponent<MeshRenderer>().sharedMaterials;
        }
        else
        {
            // FurnitureKit produces one child per material; combine with mergeSubMeshes = false so materials stay distinct.
            var combines = new CombineInstance[filters.Length];
            var mats = new Material[filters.Length];
            for (int i = 0; i < filters.Length; i++)
            {
                combines[i] = new CombineInstance { mesh = filters[i].sharedMesh, transform = Matrix4x4.identity };
                mats[i] = filters[i].GetComponent<MeshRenderer>().sharedMaterial;
            }
            signMesh = new Mesh { name = "Cartel en venta" };
            signMesh.CombineMeshes(combines, false, false);
            houseSignMaterials = mats;
        }
        businessSignMaterials = (Material[])houseSignMaterials.Clone();
        for (int i = 0; i < businessSignMaterials.Length; i++)
            if (businessSignMaterials[i] == houseBoard.Material)
                businessSignMaterials[i] = businessBoard.Material;
        DestroyImmediate(built);
    }

    void UpdateSaleSignTexts()
    {
        if (saleSigns.Count == 0) return;
        var cam = GraphicsApplier.ActiveCamera;
        if (!cam) cam = FindAnyObjectByType<Camera>();
        if (!cam) return;

        Vector3 camPos = cam.transform.position;
        float maxDistSq = SignTextDistance * SignTextDistance;

        foreach (var entry in saleSigns.Values)
        {
            bool visible = (camPos - entry.Position).sqrMagnitude <= maxDistSq;
            if (!visible)
            {
                if (entry.TextRoot && entry.TextRoot.activeSelf)
                    entry.TextRoot.SetActive(false);
                continue;
            }

            if (!entry.TextRoot)
            {
                var holder = new GameObject("Texto");
                holder.transform.SetParent(entry.Root.transform, false);
                Furniture.Label(holder.transform, "EN VENTA", new Vector3(0f, SignTitleY, -0.108f), 0f, 0.80f, 0.10f);
                Furniture.Label(holder.transform, SignUseText(entry.ShownBusiness), new Vector3(0f, SignUseY, -0.108f), 0f, SignUseMaxWidth, SignUseLineHeight);
                Furniture.Label(holder.transform, Currency.Format(entry.ShownPrice), new Vector3(0f, SignPriceY, -0.108f), 0f, 0.80f, 0.10f);
                var meshes = holder.GetComponentsInChildren<TextMesh>();
                if (meshes.Length > 2)
                {
                    entry.UseMesh = meshes[1];
                    entry.PriceMesh = meshes[2];
                }
                entry.TextRoot = holder;
            }
            else if (!entry.TextRoot.activeSelf)
            {
                entry.TextRoot.SetActive(true);
            }
        }
    }

    // ---------- Boundary ----------

    void FitBoundary()
    {
        if (Plan == null || segments.Count == 0) return;
        double openOuterBase = Plan.OuterStreetBaseRadius(OpenBands) + Margin;
        double maxOpenR = 0.0;
        double maxCorridorR = 0.0;

        Vector3[] pts = new Vector3[BoundarySegments];
        for (int i = 0; i < BoundarySegments; i++)
        {
            double angle = i * (360.0 / BoundarySegments);
            double rOpen = Plan.Radius(openOuterBase, angle);
            if (rOpen > maxOpenR) maxOpenR = rOpen;

            double deltaMain = Math.Abs(Mathf.DeltaAngle((float)angle, (float)TownTuning.MainAvenueAngle));
            double r = deltaMain <= TownTuning.CampHalfAngle
                ? Plan.WallRadius(angle) + 2.0
                : rOpen;
            if (r > maxCorridorR) maxCorridorR = r;

            double rad = angle * Math.PI / 180.0;
            float px = (float)(r * Math.Cos(rad));
            float pz = (float)(r * Math.Sin(rad));
            // Push the doorway segment past the gate so the gate doors and Crossing detection handle it cleanly.
            if (pz < 0f && Mathf.Abs(px) < GuildBootstrap.GateWidth * 0.5f + 2.5f)
                pz = -(float)Plan.WallRadius(TownTuning.MainAvenueAngle) - 8f;
            pts[i] = new Vector3(px, 0f, pz);
        }

        BoundaryRadius = (float)maxOpenR;
        maxBoundaryCorridorRadius = maxCorridorR;

        for (int i = 0; i < BoundarySegments; i++)
        {
            Vector3 p0 = pts[i];
            Vector3 p1 = pts[(i + 1) % BoundarySegments];
            Vector3 seg = p1 - p0;
            float len = seg.magnitude;
            if (len < 0.1f) { segments[i].enabled = false; continue; }
            segments[i].enabled = true;
            Vector3 normal = Vector3.Cross(seg / len, Vector3.up);
            Vector3 mid = 0.5f * (p0 + p1);
            segments[i].transform.SetPositionAndRotation(mid + Vector3.up * (BoundaryHeight * 0.5f - 5f), Quaternion.LookRotation(normal));
            segments[i].size = new Vector3(len + 1f, BoundaryHeight, 1f);
        }
    }

    public bool IsInsideTownBounds(Vector3 p)
    {
        if (Plan == null) return new Vector2(p.x, p.z).magnitude <= BoundaryRadius;
        float r = Mathf.Sqrt(p.x * p.x + p.z * p.z);
        float angle = Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg;
        double openOuterBase = Plan.OuterStreetBaseRadius(OpenBands) + Margin;
        if (r <= Plan.Radius(openOuterBase, angle) + 1.0) return true;
        float deltaMain = Mathf.Abs(Mathf.DeltaAngle(angle, (float)TownTuning.MainAvenueAngle));
        return deltaMain <= TownTuning.CampHalfAngle + 1f && r <= Math.Max(maxBoundaryCorridorRadius, Plan.WallRadius(angle) + 3.0);
    }

    // ---------- Helpers ----------

    static Vector3 PolarVec(double radius, double angleDeg, float y)
    {
        double rad = angleDeg * Math.PI / 180.0;
        return new Vector3((float)(radius * Math.Cos(rad)), y, (float)(radius * Math.Sin(rad)));
    }

    static double PositiveMod(double value, double modulus)
    {
        double r = value % modulus;
        return r < 0.0 ? r + modulus : r;
    }

    static void AddBox(MeshBuilder mb, Vector3 center, Vector3 dirX, Vector3 dirZ, Vector3 dirY, float sx, float sy, float sz)
    {
        Vector3 hx = dirX * (sx * 0.5f), hy = dirY * (sy * 0.5f), hz = dirZ * (sz * 0.5f);
        void Face(Vector3 normal, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i0 = mb.Add(a, Vector2.zero, normal);
            int i1 = mb.Add(b, Vector2.right, normal);
            int i2 = mb.Add(c, Vector2.one, normal);
            int i3 = mb.Add(d, Vector2.up, normal);
            mb.Quad(i0, i1, i2, i3);
        }
        Vector3 p000 = center - hx - hy - hz, p100 = center + hx - hy - hz;
        Vector3 p101 = center + hx - hy + hz, p001 = center - hx - hy + hz;
        Vector3 p010 = center - hx + hy - hz, p110 = center + hx + hy - hz;
        Vector3 p111 = center + hx + hy + hz, p011 = center - hx + hy + hz;
        Face(dirY, p010, p011, p111, p110);
        Face(-dirZ, p000, p010, p110, p100);
        Face(dirZ, p101, p111, p011, p001);
        Face(-dirX, p001, p011, p010, p000);
        Face(dirX, p100, p110, p111, p101);
    }

    GameObject CreateMeshObject(string name, Mesh mesh, Material mat, ShadowCastingMode shadows)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = shadows;
        return go;
    }

    static Texture2D PlainDirtTexture()
    {
        if (plainDirtTexture) return plainDirtTexture;
        const int W = 64, H = 64;
        var pixels = new Color32[W * H];
        Color dirtA = new Color(0.57f, 0.48f, 0.35f);
        Color dirtB = new Color(0.51f, 0.42f, 0.30f);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)H;
                float n = Mathf.PerlinNoise(
                    Mathf.Sin(u * 2f * Mathf.PI) * 2.5f + 4f,
                    Mathf.Sin(v * 2f * Mathf.PI) * 2.5f + Mathf.Cos(v * 2f * Mathf.PI) * 2.5f + 7f);
                pixels[y * W + x] = Color.Lerp(dirtB, dirtA, n);
            }
        plainDirtTexture = new Texture2D(W, H, TextureFormat.RGBA32, true)
        {
            name = "Textura tierra llana",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear,
            anisoLevel = 4,
        };
        plainDirtTexture.SetPixels32(pixels);
        plainDirtTexture.Apply();
        return plainDirtTexture;
    }

    void ClearOpenTownMeshes()
    {
        ClearObjectList(openTownObjects);
        lanesObject = roadsObject = null;
    }
    void ClearFreeGrass() => ClearObjectList(freeGrassObjects);

    void ClearSaleSigns()
    {
        foreach (var entry in saleSigns.Values)
            if (entry.Root) Destroy(entry.Root);
        saleSigns.Clear();
    }

    // Every mesh in these objects was built by code for that object alone (never a shared primitive), so it goes with it.
    static void ClearObjectList(List<GameObject> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (!list[i]) continue;
            foreach (var mf in list[i].GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh) Destroy(mf.sharedMesh);
            Destroy(list[i]);
        }
        list.Clear();
    }

    static Mesh PrimitiveMesh(PrimitiveType type, out Material material)
    {
        var temp = GameObject.CreatePrimitive(type);
        var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
        material = ProceduralMesh.LitBase; // the primitive's own material is the error shader in a player build
        DestroyImmediate(temp); // Destroy would wait until the end of the frame and its collider at the origin could push the Boss
        return mesh;
    }

    Material Paint(Color color)
    {
        var m = new Material(baseMat) { color = color };
        m.SetFloat("_Smoothness", 0.1f); // the default Lit shines like plastic
        return m;
    }

    public bool HideFacts; // the build menu's strip takes the bottom of the screen

    // The facts' text, made again only when one of them changes (OnGUI runs several times a frame).
    GUIContent factsLine, factsStacked;
    (int, int, int, float) factsKey;

    void OnGUI()
    {
        if (HideFacts || Event.current.type != EventType.Repaint) return; // draws only: no input
        var key = (Inhabitants, free, Plots.Count, BoundaryRadius);
        if (factsLine == null || !key.Equals(factsKey))
        {
            factsKey = key;
            string[] facts = { $"Habitantes {Inhabitants}", $"Parcelas libres {free}/{Plots.Count}", $"Límite {BoundaryRadius:0} m" };
            factsLine = new GUIContent(string.Join("   ", facts));
            factsStacked = new GUIContent(string.Join("\n", facts));
        }
        RectOffset pad = UiTheme.Window.padding;
        float margin = Mathf.Round(10f * UiTheme.Scale);
        Rect Box(GUIContent c)
        {
            Vector2 textSize = UiTheme.WindowSmall.CalcSize(c);
            float w = Mathf.Ceil(textSize.x) + pad.horizontal + 4f, h = Mathf.Ceil(textSize.y) + pad.vertical;
            return new Rect(Screen.width - w - margin, Screen.height - h - margin, w, h);
        }
        var content = factsLine;
        Rect boxRect = Box(content);
        // On a narrow screen the one line runs under the item bar (keys 6-9): stacked, it fits beside it.
        if (boxRect.Overlaps(QuickBarHud.Bounds(false)))
        {
            content = factsStacked;
            boxRect = Box(content);
        }
        GUI.Box(boxRect, GUIContent.none, UiTheme.Window);
        GUI.Label(new Rect(boxRect.x + pad.left, boxRect.y + pad.top, boxRect.width - pad.horizontal, boxRect.height - pad.vertical), content, UiTheme.WindowSmall);
    }
}
