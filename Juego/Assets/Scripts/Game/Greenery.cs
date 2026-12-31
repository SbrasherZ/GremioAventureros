using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;

// Plants of the outdoor errand zones: trees, bushes, ferns, flowers, grass, logs, stumps and loose rocks rebuilt from
// Poly Haven scans (CC0; herramientas/blender/entorno_vegetacion.py, Assets/Terceros/LEEME.md) and drawn with GPU
// instancing by a GreeneryField. The rules still decide what blocks and what hides: this file only draws what a
// ForestMap already holds (tree, pine, bush and rock props, tall grass cells) and dresses the cells that hold nothing.
// When the scans are not in Resources, Greenery.Ready is false and ForestVisuals keeps its code-built plants.

public enum GreeneryClass { Tree, Bush, Prop, Small, Grass, TallGrass }
public enum GreeneryRole { Conifer, Broadleaf, Bush, Shrub, Fern, Weed, Flower, Grass, TallGrass, Log, Stump, Sticks, Rock }

public static class GreeneryTuning
{
    public const string Folder = "Terceros/Entorno/vegetacion";
    public const string MaterialPath = "Terceros/Entorno/follaje";
    public const string ShaderName = "Gremio/Follaje";

    public const float ChunkMetres = 20f;
    public const int MaxBatch = 1023;          // instances per draw call
    public const float ShadowKeepMetres = 30f; // chunks this near are drawn even off screen: their shadows fall into view
    // The collected batches are drawn again while the camera stays within these of where they were collected (and nothing changed).
    public const float ReuseMoveMetres = 0.25f;
    public const float ReuseTurnDegrees = 1f;

    // Metres at the High graphics level: full mesh up to Lod0, light mesh up to Lod1, then the crossed billboard (the
    // classes without one keep the light mesh) up to Cull. Multiplied by DistanceScale.
    public const float TreeLod0 = 48f, TreeLod1 = 120f, TreeCull = 480f;
    public const float BushLod0 = 28f, BushLod1 = 80f, BushCull = 190f;
    public const float PropLod0 = 26f, PropLod1 = 120f, PropCull = 120f;
    public const float SmallLod0 = 18f, SmallLod1 = 70f, SmallCull = 70f;
    public const float GrassLod0 = 16f, GrassLod1 = 75f, GrassCull = 75f;
    public const float TallGrassLod0 = 24f, TallGrassLod1 = 140f, TallGrassCull = 140f; // far: tall grass hides, it must read from a distance
    public const float FadeStartShare = 0.78f;  // small plants and grass shrink away over the last 22 % of their distance
    public const float DistanceScaleLow = 0.45f, DistanceScaleMedium = 0.70f, DistanceScaleHigh = 1f;
    public const float DensityScaleLow = 0.35f, DensityScaleMedium = 0.65f, DensityScaleHigh = 1f;

    // Plants per one metre cell at the High graphics level, by ground. Paths, trails, fields and water get none.
    public const float GladeGrass = 1.2f, GladeFlowers = 0.05f, GladeWeeds = 0.05f;
    public const float MeadowGrass = 1.6f, MeadowFlowers = 0.09f, MeadowWeeds = 0.04f;
    public const float WoodsGrass = 0.5f, WoodsFerns = 0.25f, WoodsWeeds = 0.08f, WoodsSticks = 0.03f;
    public const float ThicketFerns = 0.35f, ThicketBushes = 0.10f, ThicketLogs = 0.012f, ThicketSticks = 0.04f, ThicketStumps = 0.008f;
    public const float DeepThicketShrubs = 0.045f; // head-high shrubs, only where nobody walks beside them
    public const float ThicketEdgeBushes = 0.6f;  // blocked cells beside walkable ground read as a wall of undergrowth
    public const float DeepThicketBoost = 1.6f;   // thicket with no walkable neighbour is denser
    public const float BankFerns = 0.3f, BankWeeds = 0.3f;
    public const float FenceGrass = 0.6f;
    public const float RuinFerns = 1.2f, RuinWeeds = 0.8f; // at the foot of old walls, standing stones and graves
    public const float TallGrassTufts = 3f;       // never thinned below TallGrassMinTufts by the graphics level
    public const float TallGrassMinTufts = 2f;
    public const float FlowerPatchFrequency = 0.11f, FlowerPatchThreshold = 0.62f; // flowers grow in patches (Perlin noise)

    // Sizes.
    public const float BushPropHeight = 1.25f;     // a Bush prop of scale 1
    public const float RockPropHeight = 0.62f;     // a Rock prop of scale 1
    // Cliff banks: scanned rocks piled over a Cliff cell so the drop is hidden and reads as not walkable.
    public const float CliffRockRadius = 0.62f;        // metres: horizontal reach of the main rock of a cell
    public const float CliffRockRadiusJitter = 0.14f;  // +- share of that reach
    public const float CliffRockHeightShare = 1.0f;    // main rock height as a share of the bank height
    public const float CliffRockMinHeight = 0.95f;     // metres
    public const float CliffRockSink = 0.10f;          // main rock base below the lowest neighbouring ground
    public const float CliffSecondRockChance = 0.75f;  // the second, overlapping rock of a cell
    public const float CliffSecondRockOffset = 0.34f;  // metres towards the drop
    public const float CliffSecondRockRadiusShare = 0.82f;
    public const float CliffSecondRockHeightShare = 0.74f;
    public const float CliffSecondRockSink = 0.06f;
    public const float ScatterMinScale = 0.8f, ScatterMaxScale = 1.3f;
    public const float GrassMinScale = 0.85f, GrassMaxScale = 1.35f;
    public const float TreeBaseSink = 0.18f;       // metres: buries the flat pale root flare the scanned broadleaf trunks stand on
    public const float TallGrassHeight = 0.95f;    // waist high, like the code-built blades it replaces
    public const float TreeMinScale = 0.9f, TreeMaxScale = 1.15f;
    public const float DominantTreeShare = 0.6f;   // share of a zone's trees that are its seed's own species

    // Look.
    public const float LeafCutoff = 0.38f, BillboardCutoff = 0.42f;
    public const float TreeRoundShading = 0.75f, PlantRoundShading = 0.6f;
    public const float TreeRoundCentre = 0.55f;    // share of the height
    public const float PlantRoundCentre = -0.4f;   // metres: under the plant, so its normals fan up and out
    public const float LeafTranslucency = 0.45f;
    public const float TreeSway = 0.10f, BushSway = 0.05f, GrassSway = 0.07f, LeafFlutter = 0.012f, SwaySpeed = 1.1f;
    public const float FootShade = 0.35f;          // plants darken towards the ground (cheap ambient occlusion)
    public static readonly Color TintA = Color.white;
    public static readonly Color TintB = new Color(0.80f, 0.90f, 0.72f);
    public static readonly Color TallGrassTintA = new Color(1.00f, 0.96f, 0.62f); // drier than the lawn: it has to stand out
    public static readonly Color TallGrassTintB = new Color(0.86f, 0.90f, 0.52f);
}

public sealed class GreeneryKind
{
    public string Name;
    public GreeneryRole Role;
    public GreeneryClass Class;
    public readonly Mesh[] Wood = new Mesh[2];   // LOD0, LOD1
    public readonly Mesh[] Leaves = new Mesh[2];
    public Mesh Billboard;
    public Material WoodMat, LeafMat, BillboardMat;
    public float Height, Radius;
    public Matrix4x4 Fix = Matrix4x4.identity; // node transform the import left on the meshes

    public int Triangles(int lod)
    {
        if (lod >= 2) return Greenery.Triangles(Billboard);
        return Greenery.Triangles(Wood[lod]) + Greenery.Triangles(Leaves[lod]);
    }
}

public static class Greenery
{
    static readonly (string name, GreeneryRole role, GreeneryClass cls)[] Defs =
    {
        ("abeto_a", GreeneryRole.Conifer, GreeneryClass.Tree), ("abeto_b", GreeneryRole.Conifer, GreeneryClass.Tree),
        ("pino_a", GreeneryRole.Conifer, GreeneryClass.Tree), ("pino_b", GreeneryRole.Conifer, GreeneryClass.Tree),
        ("arbol_a", GreeneryRole.Broadleaf, GreeneryClass.Tree), ("arbol_c", GreeneryRole.Broadleaf, GreeneryClass.Tree),
        ("arbol_d", GreeneryRole.Broadleaf, GreeneryClass.Tree),
        ("arbusto_c", GreeneryRole.Bush, GreeneryClass.Bush), ("arbusto_d", GreeneryRole.Bush, GreeneryClass.Bush),
        ("arbusto_a", GreeneryRole.Bush, GreeneryClass.Bush), ("arbusto_b", GreeneryRole.Bush, GreeneryClass.Bush),
        ("matorral_a", GreeneryRole.Shrub, GreeneryClass.Bush), ("matorral_b", GreeneryRole.Shrub, GreeneryClass.Bush),
        ("helecho_a", GreeneryRole.Fern, GreeneryClass.Small), ("helecho_b", GreeneryRole.Fern, GreeneryClass.Small),
        ("mata", GreeneryRole.Weed, GreeneryClass.Small), ("ortiga", GreeneryRole.Weed, GreeneryClass.Small),
        ("maleza", GreeneryRole.Weed, GreeneryClass.Small),
        ("diente_de_leon", GreeneryRole.Flower, GreeneryClass.Small), ("flor_amarilla", GreeneryRole.Flower, GreeneryClass.Small),
        ("flor_margarita", GreeneryRole.Flower, GreeneryClass.Small), ("flor_violeta", GreeneryRole.Flower, GreeneryClass.Small),
        ("pasto_a", GreeneryRole.Grass, GreeneryClass.Grass), ("pasto_b", GreeneryRole.Grass, GreeneryClass.Grass),
        ("pasto_alto", GreeneryRole.TallGrass, GreeneryClass.TallGrass),
        ("tronco_a", GreeneryRole.Log, GreeneryClass.Prop), ("tronco_b", GreeneryRole.Log, GreeneryClass.Prop),
        ("tocon_a", GreeneryRole.Stump, GreeneryClass.Prop), ("tocon_b", GreeneryRole.Stump, GreeneryClass.Prop),
        ("ramas_secas", GreeneryRole.Sticks, GreeneryClass.Prop),
        ("roca_a", GreeneryRole.Rock, GreeneryClass.Prop), ("roca_b", GreeneryRole.Rock, GreeneryClass.Prop),
        ("roca_c", GreeneryRole.Rock, GreeneryClass.Prop),
    };

    static readonly List<GreeneryKind> kinds = new List<GreeneryKind>();
    static readonly Dictionary<GreeneryRole, int[]> byRole = new Dictionary<GreeneryRole, int[]>();
    static bool loaded, ready;

    public static IReadOnlyList<GreeneryKind> Kinds { get { Load(); return kinds; } }

    // True when the scans a forest cannot do without are in Resources: a conifer, a broadleaf tree and grass.
    public static bool Ready { get { Load(); return ready; } }

    public static int[] Of(GreeneryRole role)
    {
        Load();
        return byRole.TryGetValue(role, out var list) ? list : Array.Empty<int>();
    }

    public static float DistanceScale => GameSettings.Vegetation switch
    {
        VegetationQuality.Low => GreeneryTuning.DistanceScaleLow,
        VegetationQuality.Medium => GreeneryTuning.DistanceScaleMedium,
        _ => GreeneryTuning.DistanceScaleHigh,
    };

    public static float DensityScale => GameSettings.Vegetation switch
    {
        VegetationQuality.Low => GreeneryTuning.DensityScaleLow,
        VegetationQuality.Medium => GreeneryTuning.DensityScaleMedium,
        _ => GreeneryTuning.DensityScaleHigh,
    };

    // Full mesh, light mesh and cull distance of a class, before DistanceScale.
    public static (float lod0, float lod1, float cull) Distances(GreeneryClass cls) => cls switch
    {
        GreeneryClass.Tree => (GreeneryTuning.TreeLod0, GreeneryTuning.TreeLod1, GreeneryTuning.TreeCull),
        GreeneryClass.Bush => (GreeneryTuning.BushLod0, GreeneryTuning.BushLod1, GreeneryTuning.BushCull),
        GreeneryClass.Prop => (GreeneryTuning.PropLod0, GreeneryTuning.PropLod1, GreeneryTuning.PropCull),
        GreeneryClass.Small => (GreeneryTuning.SmallLod0, GreeneryTuning.SmallLod1, GreeneryTuning.SmallCull),
        GreeneryClass.Grass => (GreeneryTuning.GrassLod0, GreeneryTuning.GrassLod1, GreeneryTuning.GrassCull),
        _ => (GreeneryTuning.TallGrassLod0, GreeneryTuning.TallGrassLod1, GreeneryTuning.TallGrassCull),
    };

    internal static int Triangles(Mesh mesh) => mesh ? (int)(mesh.GetIndexCount(0) / 3) : 0;

    // Domain reload is off: forget what was loaded, so scans imported between two plays are found.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        kinds.Clear();
        byRole.Clear();
        loaded = ready = false;
    }

    static void Load()
    {
        if (loaded && (kinds.Count == 0 || kinds[0].LeafMat || kinds[0].WoodMat)) return;
        loaded = true;
        kinds.Clear();
        byRole.Clear();
        ready = false;

        var template = Resources.Load<Material>(GreeneryTuning.MaterialPath);
        var shader = template ? template.shader : Shader.Find(GreeneryTuning.ShaderName);
        if (!shader) return;

        var roles = new Dictionary<GreeneryRole, List<int>>();
        for (int i = 0; i < Defs.Length; i++)
        {
            var kind = LoadKind(Defs[i].name, Defs[i].role, Defs[i].cls, template, shader);
            if (kind == null) continue;
            if (!roles.TryGetValue(kind.Role, out var list)) roles[kind.Role] = list = new List<int>();
            list.Add(kinds.Count);
            kinds.Add(kind);
        }
        foreach (var pair in roles) byRole[pair.Key] = pair.Value.ToArray();
        ready = roles.ContainsKey(GreeneryRole.Conifer) && roles.ContainsKey(GreeneryRole.Broadleaf) && roles.ContainsKey(GreeneryRole.Grass);
    }

    // The second fir and the second pine have the first one's bark: one picture for both.
    static string BarkOf(string name) => name switch { "abeto_b" => "abeto_a", "pino_b" => "pino_a", _ => name };

    static GreeneryKind LoadKind(string name, GreeneryRole role, GreeneryClass cls, Material template, Shader shader)
    {
        string path = $"{GreeneryTuning.Folder}/{name}/{name}";
        var model = Resources.Load<GameObject>(path);
        if (!model) return null;

        // The meshes are drawn without their nodes: whatever the import left on the nodes (it should be nothing: the
        // exporter bakes axes and scale) goes into every instance's matrix instead.
        var kind = new GreeneryKind { Name = name, Role = role, Class = cls };
        var filters = model.GetComponentsInChildren<MeshFilter>(true);
        var rootInverse = model.transform.worldToLocalMatrix;
        var bounds = new Bounds();
        bool any = false;
        for (int i = 0; i < filters.Length; i++)
        {
            var mesh = filters[i].sharedMesh;
            if (!mesh) continue;
            string n = filters[i].gameObject.name;
            if (n.EndsWith("_lod0_madera", StringComparison.Ordinal)) kind.Wood[0] = mesh;
            else if (n.EndsWith("_lod1_madera", StringComparison.Ordinal)) kind.Wood[1] = mesh;
            else if (n.EndsWith("_lod0_hojas", StringComparison.Ordinal)) kind.Leaves[0] = mesh;
            else if (n.EndsWith("_lod1_hojas", StringComparison.Ordinal)) kind.Leaves[1] = mesh;
            else if (n.EndsWith("_lod2", StringComparison.Ordinal)) kind.Billboard = mesh;
            else continue;
            var fix = rootInverse * filters[i].transform.localToWorldMatrix;
            if (!any) kind.Fix = fix;
            var b = mesh.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var p = fix.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((corner & 1) * 2 - 1, (corner >> 1 & 1) * 2 - 1, (corner >> 2 & 1) * 2 - 1)));
                if (any) bounds.Encapsulate(p); else { bounds = new Bounds(p, Vector3.zero); any = true; }
            }
        }
        if (!any || (!kind.Wood[0] && !kind.Leaves[0])) return null;
        if (!kind.Wood[1]) kind.Wood[1] = kind.Wood[0];
        if (!kind.Leaves[1]) kind.Leaves[1] = kind.Leaves[0];
        kind.Height = Mathf.Max(0.05f, bounds.max.y);
        kind.Radius = Mathf.Max(0.05f, Mathf.Max(Mathf.Max(Mathf.Abs(bounds.min.x), bounds.max.x), Mathf.Max(Mathf.Abs(bounds.min.z), bounds.max.z)));

        bool tree = cls == GreeneryClass.Tree;
        float sway = tree ? GreeneryTuning.TreeSway : cls == GreeneryClass.Bush ? GreeneryTuning.BushSway
            : cls == GreeneryClass.Prop ? 0f : GreeneryTuning.GrassSway;
        bool tall = cls == GreeneryClass.TallGrass;

        Material Make(string suffix)
        {
            var m = template ? new Material(template) : new Material(shader);
            m.name = name + suffix;
            m.enableInstancing = true;
            m.SetFloat("_Sway", sway);
            m.SetFloat("_SwaySpeed", GreeneryTuning.SwaySpeed);
            m.SetFloat("_SwayHeight", kind.Height);
            m.SetColor("_BaseColor", tall ? GreeneryTuning.TallGrassTintA : GreeneryTuning.TintA);
            m.SetColor("_TintB", tall ? GreeneryTuning.TallGrassTintB : GreeneryTuning.TintB);
            return m;
        }

        if (kind.Wood[0])
        {
            string trunk = BarkOf(name);
            string barkPath = $"{GreeneryTuning.Folder}/{trunk}/{trunk}";
            var bark = Resources.Load<Texture2D>($"{barkPath}_corteza_base");
            var barkNormal = Resources.Load<Texture2D>($"{barkPath}_corteza_nor");
            var m = kind.WoodMat = Make("_madera");
            if (bark) m.SetTexture("_BaseMap", bark);
            if (barkNormal) m.SetTexture("_BumpMap", barkNormal);
            m.SetFloat("_BumpScale", barkNormal ? 1f : 0f);
            m.SetFloat("_Cutoff", 0f);
            m.SetFloat("_Cull", (float)CullMode.Back);
            m.SetFloat("_Translucency", 0f);
            m.SetColor("_TintB", GreeneryTuning.TintA);
        }
        var atlas = Resources.Load<Texture2D>($"{path}_hojas");
        if (kind.Leaves[0] && atlas)
        {
            var m = kind.LeafMat = Make("_hojas");
            DressLeaves(m, atlas, GreeneryTuning.LeafCutoff, kind, tree);
            m.SetFloat("_Flutter", GreeneryTuning.LeafFlutter);
            m.SetFloat("_Occlusion", tree ? 0f : GreeneryTuning.FootShade);
        }
        else
        {
            kind.Leaves[0] = kind.Leaves[1] = null;
        }
        var board = Resources.Load<Texture2D>($"{path}_cartel");
        if (kind.Billboard && board)
        {
            var m = kind.BillboardMat = Make("_cartel");
            DressLeaves(m, board, GreeneryTuning.BillboardCutoff, kind, tree);
        }
        else
        {
            kind.Billboard = null;
        }
        return kind.WoodMat || kind.LeafMat ? kind : null;
    }

    static void DressLeaves(Material m, Texture2D map, float cutoff, GreeneryKind kind, bool tree)
    {
        m.SetTexture("_BaseMap", map);
        m.SetFloat("_Cutoff", cutoff);
        m.SetFloat("_Cull", (float)CullMode.Off);
        m.SetFloat("_Translucency", GreeneryTuning.LeafTranslucency);
        m.SetFloat("_SphereNormals", tree ? GreeneryTuning.TreeRoundShading : GreeneryTuning.PlantRoundShading);
        m.SetFloat("_SphereCentre", tree ? kind.Height * GreeneryTuning.TreeRoundCentre : GreeneryTuning.PlantRoundCentre);
    }

    // ---------- Which plant stands where ----------

    // The species of a tree prop: most of a zone's trees are the pair its seed picked, the rest are mixed in.
    public static int TreeKind(ForestProp prop, int seed)
    {
        var list = Of(prop.Kind == ForestPropKind.Pine ? GreeneryRole.Conifer : GreeneryRole.Broadleaf);
        if (list.Length == 0) list = Of(prop.Kind == ForestPropKind.Pine ? GreeneryRole.Broadleaf : GreeneryRole.Conifer);
        if (list.Length == 0) return -1;
        int dominant = (int)(ForestVisuals.Hash01(seed, 7717 + (int)prop.Kind) * list.Length) % list.Length;
        if (ForestVisuals.Hash01(prop.X * 97 + prop.Z * 31, seed) < GreeneryTuning.DominantTreeShare) return list[dominant];
        return list[(int)(ForestVisuals.Hash01(prop.X * 13 + prop.Z * 71, seed + 5) * list.Length) % list.Length];
    }

    public static void AddTree(GreeneryField field, CaveMap nav, ForestProp prop, int seed, int id)
    {
        int kind = TreeKind(prop, seed);
        if (kind < 0) return;
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float y = nav.Relief ? Relief.GroundHeight(nav, wx, wz) - ForestGameTuning.ReliefTrunkExtraSink : 0f;
        if (prop.Kind == ForestPropKind.Tree) y -= GreeneryTuning.TreeBaseSink;
        float scale = prop.Scale * Mathf.Lerp(GreeneryTuning.TreeMinScale, GreeneryTuning.TreeMaxScale, ForestVisuals.Hash01(prop.X * 41 + prop.Z * 17, seed));
        field.Add(kind, new Vector3(wx, y, wz), prop.Turn, scale, scale, id);
    }

    // A stump where a tree was felled.
    public static bool AddStump(GreeneryField field, CaveMap nav, ForestProp prop, int seed, int id)
    {
        var stumps = Of(GreeneryRole.Stump);
        if (stumps.Length == 0) return false;
        var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
        float y = nav.Relief ? Relief.GroundHeight(nav, wx, wz) - ForestGameTuning.ReliefPropSink : 0f;
        int kind = stumps[(int)(ForestVisuals.Hash01(prop.X * 29 + prop.Z * 53, seed) * stumps.Length) % stumps.Length];
        field.Add(kind, new Vector3(wx, y, wz), prop.Turn, prop.Scale, prop.Scale, id);
        return true;
    }

    // A rocky bank on a Cliff cell: one or two scanned rocks (role Rock) overlapping, with seeded yaw, scale and sink, drawn
    // through the field's instancing. baseY: the lowest neighbouring ground; topY: the rim the bank must reach. downhill: unit
    // x/z direction of the drop. False (nothing added) when there are no rock scans: the caller keeps its code-built bank.
    public static bool AddCliffBank(GreeneryField field, CaveMap nav, int x, int z, int seed, float baseY, float topY, Vector2 downhill)
    {
        var rocks = Of(GreeneryRole.Rock);
        if (!field || rocks.Length == 0) return false;
        var (wx, wz) = nav.CellToWorld(x, z);
        int salt = x * 211 + z * 307;
        float bankH = Mathf.Max(GreeneryTuning.CliffRockMinHeight, topY - baseY);
        int pick = rocks[(int)(ForestVisuals.Hash01(salt + 3, seed) * rocks.Length) % rocks.Length];
        float jitter = 1f + (ForestVisuals.Hash01(salt + 7, seed) - 0.5f) * 2f * GreeneryTuning.CliffRockRadiusJitter;
        float reach = GreeneryTuning.CliffRockRadius * jitter;
        field.Add(pick, new Vector3(wx, baseY - GreeneryTuning.CliffRockSink, wz), ForestVisuals.Hash01(salt + 11, seed) * 360f,
            reach / Kinds[pick].Radius, bankH * GreeneryTuning.CliffRockHeightShare / Kinds[pick].Height);

        if (ForestVisuals.Hash01(salt + 13, seed) < GreeneryTuning.CliffSecondRockChance)
        {
            int pick2 = rocks[(int)(ForestVisuals.Hash01(salt + 17, seed) * rocks.Length) % rocks.Length];
            float reach2 = reach * GreeneryTuning.CliffSecondRockRadiusShare * (1f + (ForestVisuals.Hash01(salt + 19, seed) - 0.5f) * 0.3f);
            float y2 = baseY - GreeneryTuning.CliffSecondRockSink;
            float off = GreeneryTuning.CliffSecondRockOffset;
            field.Add(pick2, new Vector3(wx + downhill.x * off, y2, wz + downhill.y * off), ForestVisuals.Hash01(salt + 23, seed) * 360f,
                reach2 / Kinds[pick2].Radius, bankH * GreeneryTuning.CliffSecondRockHeightShare / Kinds[pick2].Height);
        }
        return true;
    }

    // One plant as GameObjects of its own: an errand pickup is hidden when taken, so it cannot live in a field.
    public static void SpawnPlant(Transform parent, int index, Vector3 at, float yawDegrees, float scale)
    {
        var kind = Kinds[index];
        var matrix = Matrix4x4.TRS(at, Quaternion.Euler(0f, yawDegrees, 0f), Vector3.one * scale) * kind.Fix;
        Part(kind.Wood[0], kind.WoodMat);
        Part(kind.Leaves[0], kind.LeafMat);

        void Part(Mesh mesh, Material material)
        {
            if (!mesh || !material) return;
            var go = new GameObject(kind.Name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = matrix.GetColumn(3);
            go.transform.localRotation = matrix.rotation;
            go.transform.localScale = matrix.lossyScale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }

    // Everything but the standing trees of the map (ForestTreeVisuals adds those, so one can be felled): bush and rock
    // props, tall grass, ground cover by kind of ground, and the band of trees beyond the map's edge.
    public static GreeneryField Dress(ForestMap map, Transform root, bool night)
    {
        var go = new GameObject("Vegetacion");
        go.transform.SetParent(root, false);
        var field = go.AddComponent<GreeneryField>();
        field.Night = night;

        var nav = map.Nav;
        int w = nav.Width, h = nav.Height, seed = map.Seed;
        float density = DensityScale;
        var hasProp = new bool[w * h];
        for (int i = 0; i < map.Props.Count; i++)
        {
            var p = map.Props[i];
            if (nav.InBounds(p.X, p.Z)) hasProp[p.Z * w + p.X] = true;
        }

        var bushes = Of(GreeneryRole.Bush);
        var shrubs = Of(GreeneryRole.Shrub);
        var rocks = Of(GreeneryRole.Rock);
        for (int i = 0; i < map.Props.Count; i++)
        {
            var prop = map.Props[i];
            if (!nav.InBounds(prop.X, prop.Z)) continue;
            if (prop.Width == 1 && prop.Depth == 1 && !prop.Charred && IsOldStone(prop.Kind))
            {
                // Ferns and weeds grow out of the foot of old walls and stones.
                Scatter(field, nav, prop.X, prop.Z, seed, 12, GreeneryRole.Fern, GreeneryTuning.RuinFerns * density);
                Scatter(field, nav, prop.X, prop.Z, seed, 13, GreeneryRole.Weed, GreeneryTuning.RuinWeeds * density);
                continue;
            }
            // A bush that blocks has to look solid: the full shrubs, shrunk, before the thin twiggy bushes.
            int[] list = prop.Kind == ForestPropKind.Bush ? (shrubs.Length > 0 ? shrubs : bushes) : prop.Kind == ForestPropKind.Rock ? rocks : null;
            if (list == null || list.Length == 0) continue;
            int pick = list[(int)(ForestVisuals.Hash01(prop.X * 17 + prop.Z * 37, seed) * list.Length) % list.Length];
            float wanted = (prop.Kind == ForestPropKind.Bush ? GreeneryTuning.BushPropHeight : GreeneryTuning.RockPropHeight) * prop.Scale;
            float scale = wanted / Kinds[pick].Height;
            var (wx, wz) = nav.CellToWorld(prop.X, prop.Z);
            float y = nav.Relief ? Relief.GroundHeight(nav, wx, wz) - ForestGameTuning.ReliefPropSink : 0f;
            field.Add(pick, new Vector3(wx, y, wz), prop.Turn, scale, scale);
        }

        float noiseX = ForestVisuals.Hash01(seed, 211) * 300f, noiseZ = ForestVisuals.Hash01(seed, 223) * 300f;
        for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
            {
                var g = map.At(x, z);
                bool free = !hasProp[z * w + x];
                switch (g)
                {
                    case ForestGround.TallGrass:
                        Scatter(field, nav, x, z, seed, 1, GreeneryRole.TallGrass,
                            Mathf.Max(GreeneryTuning.TallGrassMinTufts, GreeneryTuning.TallGrassTufts * density), tallGrass: true);
                        break;
                    case ForestGround.Grass:
                    {
                        if (!free) break;
                        bool meadow = nav.Relief;
                        Scatter(field, nav, x, z, seed, 2, GreeneryRole.Grass, (meadow ? GreeneryTuning.MeadowGrass : GreeneryTuning.GladeGrass) * density);
                        Scatter(field, nav, x, z, seed, 3, GreeneryRole.Weed, (meadow ? GreeneryTuning.MeadowWeeds : GreeneryTuning.GladeWeeds) * density);
                        float patch = Mathf.PerlinNoise(x * GreeneryTuning.FlowerPatchFrequency + noiseX, z * GreeneryTuning.FlowerPatchFrequency + noiseZ);
                        if (patch > GreeneryTuning.FlowerPatchThreshold)
                        {
                            // One flower species per patch.
                            int species = (int)(Mathf.PerlinNoise(x * 0.031f + noiseZ, z * 0.031f + noiseX) * 97f);
                            float share = (patch - GreeneryTuning.FlowerPatchThreshold) / (1f - GreeneryTuning.FlowerPatchThreshold);
                            Scatter(field, nav, x, z, seed, 4, GreeneryRole.Flower,
                                (meadow ? GreeneryTuning.MeadowFlowers : GreeneryTuning.GladeFlowers) * (2f + 10f * share) * density, species);
                        }
                        if (TouchesWater(map, x, z))
                        {
                            Scatter(field, nav, x, z, seed, 5, GreeneryRole.Fern, GreeneryTuning.BankFerns * density);
                            Scatter(field, nav, x, z, seed, 6, GreeneryRole.Weed, GreeneryTuning.BankWeeds * density);
                        }
                        break;
                    }
                    case ForestGround.Fence:
                        Scatter(field, nav, x, z, seed, 2, GreeneryRole.Grass, GreeneryTuning.FenceGrass * density);
                        break;
                    case ForestGround.Woods:
                        if (!free) break;
                        Scatter(field, nav, x, z, seed, 2, GreeneryRole.Grass, GreeneryTuning.WoodsGrass * density);
                        Scatter(field, nav, x, z, seed, 5, GreeneryRole.Fern, GreeneryTuning.WoodsFerns * density);
                        Scatter(field, nav, x, z, seed, 3, GreeneryRole.Weed, GreeneryTuning.WoodsWeeds * density);
                        Scatter(field, nav, x, z, seed, 7, GreeneryRole.Sticks, GreeneryTuning.WoodsSticks * density);
                        break;
                    case ForestGround.Thicket:
                    {
                        bool edge = TouchesWalkable(nav, x, z);
                        float boost = edge ? 1f : GreeneryTuning.DeepThicketBoost;
                        Scatter(field, nav, x, z, seed, 5, GreeneryRole.Fern, GreeneryTuning.ThicketFerns * boost * density);
                        if (!free) break;
                        // The wall of undergrowth along the walkable ground is never thinned: it shows what blocks.
                        Scatter(field, nav, x, z, seed, 8, GreeneryRole.Bush, edge ? GreeneryTuning.ThicketEdgeBushes : GreeneryTuning.ThicketBushes * boost * density);
                        if (!edge) Scatter(field, nav, x, z, seed, 11, GreeneryRole.Shrub, GreeneryTuning.DeepThicketShrubs * density);
                        Scatter(field, nav, x, z, seed, 7, GreeneryRole.Sticks, GreeneryTuning.ThicketSticks * density);
                        Scatter(field, nav, x, z, seed, 9, GreeneryRole.Log, GreeneryTuning.ThicketLogs * density);
                        Scatter(field, nav, x, z, seed, 10, GreeneryRole.Stump, GreeneryTuning.ThicketStumps * density);
                        break;
                    }
                }
            }

        // A band of trees outside the map hides the bare skirt on the horizon (broadleaf on relief meadows, pines in forests).
        int band = Mathf.RoundToInt(ForestGameTuning.OuterTreeBandMetres / nav.CellSize);
        int step = nav.Relief ? ForestGameTuning.OuterTreeSpacingCells * 2 : ForestGameTuning.OuterTreeSpacingCells;
        for (int z = -band; z < h + band; z += step)
            for (int x = -band; x < w + band; x += step)
            {
                int px = x + (int)(ForestVisuals.Hash01(x * 53 + z, seed) * step), pz = z + (int)(ForestVisuals.Hash01(z * 71 + x, seed) * step);
                if (nav.InBounds(px, pz)) continue;
                var prop = new ForestProp
                {
                    Kind = nav.Relief ? ForestPropKind.Tree : ForestPropKind.Pine, X = px, Z = pz,
                    Scale = 0.9f + 0.4f * ForestVisuals.Hash01(px * 13 + pz, seed), Turn = px * 37 + pz * 11,
                };
                AddTree(field, nav, prop, seed, -1);
            }
        return field;
    }

    // `perCell` plants of a role on one cell: the whole part for sure, the fraction by chance. Deterministic.
    static void Scatter(GreeneryField field, CaveMap nav, int x, int z, int seed, int salt, GreeneryRole role, float perCell,
        int species = -1, bool tallGrass = false)
    {
        var list = Of(role);
        if (list.Length == 0 || perCell <= 0f) return;
        int cellSalt = x * 193 + z * 389 + salt * 7919;
        int count = (int)perCell;
        if (ForestVisuals.Hash01(cellSalt, seed) < perCell - count) count++;
        var (wx, wz) = nav.CellToWorld(x, z);
        float cell = nav.CellSize;
        for (int i = 0; i < count; i++)
        {
            int s = cellSalt + i * 53;
            float px = wx + (ForestVisuals.Hash01(s + 7, seed) - 0.5f) * cell;
            float pz = wz + (ForestVisuals.Hash01(s + 19, seed) - 0.5f) * cell;
            float y = nav.Relief ? Relief.GroundHeight(nav, px, pz) : 0f;
            int kind = list[(species >= 0 ? species : (int)(ForestVisuals.Hash01(s + 31, seed) * list.Length)) % list.Length];
            float size = role == GreeneryRole.Grass || tallGrass
                ? Mathf.Lerp(GreeneryTuning.GrassMinScale, GreeneryTuning.GrassMaxScale, ForestVisuals.Hash01(s + 47, seed))
                : Mathf.Lerp(GreeneryTuning.ScatterMinScale, GreeneryTuning.ScatterMaxScale, ForestVisuals.Hash01(s + 47, seed));
            float tall = tallGrass ? GreeneryTuning.TallGrassHeight / Kinds[kind].Height * Mathf.Lerp(0.85f, 1.1f, ForestVisuals.Hash01(s + 61, seed)) : size;
            field.Add(kind, new Vector3(px, y, pz), ForestVisuals.Hash01(s + 79, seed) * 360f, size, tall);
        }
    }

    static bool IsOldStone(ForestPropKind kind) =>
        kind == ForestPropKind.WallPiece || kind == ForestPropKind.Rubble || kind == ForestPropKind.StandingStone
        || kind == ForestPropKind.BrokenColumn || kind == ForestPropKind.Grave;

    static bool TouchesWalkable(CaveMap nav, int x, int z)
    {
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if ((dx != 0 || dz != 0) && nav.Walkable(x + dx, z + dz)) return true;
        return false;
    }

    static bool TouchesWater(ForestMap map, int x, int z)
    {
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var g = map.At(x + dx, z + dz);
                if (g == ForestGround.Shallow || g == ForestGround.Deep) return true;
            }
        return false;
    }
}

// Draws the plants of one zone: instances grouped by 20 metre chunk and by kind, each frame sorted by distance into the
// full mesh, the light mesh or the billboard, and sent in batches with Graphics.RenderMeshInstanced.
public sealed class GreeneryField : MonoBehaviour
{
    sealed class Group
    {
        public int Kind;
        public readonly List<Matrix4x4> Matrices = new List<Matrix4x4>();
        public List<int> Ids; // only groups that hold fellable trees
    }

    sealed class Chunk
    {
        public Bounds Bounds;
        public bool Any;
        public readonly List<Group> Groups = new List<Group>();
    }

    sealed class Batch
    {
        public Matrix4x4[] Data = new Matrix4x4[256];
        public int Count;

        public void Add(in Matrix4x4 m)
        {
            if (Count == Data.Length) Array.Resize(ref Data, Data.Length * 2);
            Data[Count++] = m;
        }

        public void AddRange(List<Matrix4x4> list)
        {
            int need = Count + list.Count;
            if (need > Data.Length) Array.Resize(ref Data, Mathf.NextPowerOfTwo(need));
            list.CopyTo(Data, Count);
            Count = need;
        }
    }

    public bool Night;
    public bool NoShadows;
    public float TreeCullMetres; // over 0: how far this field's trees are drawn, whatever the graphics level (billboards, cheap)
    public int InstanceCount { get; private set; }

    // What the last frame drew, for the performance test and for tuning.
    public int LastDrawCalls { get; private set; }
    public int LastInstances { get; private set; }
    public int LastTriangles { get; private set; }

    readonly Dictionary<long, Chunk> chunks = new Dictionary<long, Chunk>();
    readonly List<Chunk> chunkList = new List<Chunk>();
    readonly Dictionary<int, (Chunk chunk, Group group)> byId = new Dictionary<int, (Chunk, Group)>();
    readonly Plane[] planes = new Plane[6];
    Batch[] batches; // kind * 3 + lod
    Bounds worldBounds;
    bool anyBounds;
    float appliedScale = -1f;
    Camera view;
    int version;                 // bumped by every change to the instances
    int builtVersion = -1;       // what the batches were collected from
    Camera builtCamera;
    Vector3 builtEye;
    Quaternion builtTurn;
    float builtScale, builtTreeCull, builtFov, builtAspect;

    public void Add(int kind, Vector3 position, float yawDegrees, float scale, float heightScale, int id = -1)
    {
        var kinds = Greenery.Kinds;
        if (kind < 0 || kind >= kinds.Count) return;
        var k = kinds[kind];
        long key = ((long)Mathf.FloorToInt(position.x / GreeneryTuning.ChunkMetres) << 32) ^ (uint)Mathf.FloorToInt(position.z / GreeneryTuning.ChunkMetres);
        if (!chunks.TryGetValue(key, out var chunk))
        {
            chunks[key] = chunk = new Chunk();
            chunkList.Add(chunk);
        }
        Group group = null;
        for (int i = 0; i < chunk.Groups.Count; i++)
            if (chunk.Groups[i].Kind == kind) { group = chunk.Groups[i]; break; }
        if (group == null) chunk.Groups.Add(group = new Group { Kind = kind });

        group.Matrices.Add(Matrix4x4.TRS(position, Quaternion.Euler(0f, yawDegrees, 0f), new Vector3(scale, heightScale, scale)) * k.Fix);
        if (id >= 0)
        {
            group.Ids ??= new List<int>();
            while (group.Ids.Count < group.Matrices.Count - 1) group.Ids.Add(-1);
            group.Ids.Add(id);
            byId[id] = (chunk, group);
        }
        else group.Ids?.Add(-1);

        float reach = k.Radius * scale + 0.5f;
        var box = new Bounds(position + Vector3.up * (k.Height * heightScale * 0.5f), new Vector3(reach * 2f, k.Height * heightScale + 0.5f, reach * 2f));
        if (chunk.Any) chunk.Bounds.Encapsulate(box); else { chunk.Bounds = box; chunk.Any = true; }
        if (anyBounds) worldBounds.Encapsulate(box); else { worldBounds = box; anyBounds = true; }
        InstanceCount++;
        version++;
    }

    // Takes out the instance added with this id (a felled tree). False when there is none.
    public bool Remove(int id)
    {
        if (!byId.TryGetValue(id, out var at)) return false;
        byId.Remove(id);
        int i = at.group.Ids.IndexOf(id);
        if (i < 0) return false;
        int last = at.group.Matrices.Count - 1;
        at.group.Matrices[i] = at.group.Matrices[last];
        at.group.Ids[i] = at.group.Ids[last];
        at.group.Matrices.RemoveAt(last);
        at.group.Ids.RemoveAt(last);
        InstanceCount--;
        version++;
        return true;
    }

    // Takes out grass and small plants (not trees, bushes or rocks) within radius, so a clue on the ground stays readable.
    public int ClearGroundAround(Vector3 center, float radius)
    {
        var kinds = Greenery.Kinds;
        float r2 = radius * radius;
        int removed = 0;
        for (int c = 0; c < chunkList.Count; c++)
        {
            var chunk = chunkList[c];
            if (!chunk.Any || chunk.Bounds.SqrDistance(center) > r2) continue;
            foreach (var grp in chunk.Groups)
            {
                var cls = kinds[grp.Kind].Class;
                if (cls != GreeneryClass.Grass && cls != GreeneryClass.TallGrass && cls != GreeneryClass.Small) continue;
                for (int i = grp.Matrices.Count - 1; i >= 0; i--)
                {
                    var m = grp.Matrices[i];
                    float dx = m.m03 - center.x, dz = m.m23 - center.z;
                    if (dx * dx + dz * dz > r2) continue;
                    int last = grp.Matrices.Count - 1;
                    grp.Matrices[i] = grp.Matrices[last];
                    grp.Matrices.RemoveAt(last);
                    if (grp.Ids != null && grp.Ids.Count > last)
                    {
                        if (grp.Ids[i] >= 0) byId.Remove(grp.Ids[i]);
                        grp.Ids[i] = grp.Ids[last];
                        grp.Ids.RemoveAt(last);
                        if (i < grp.Ids.Count && grp.Ids[i] >= 0) byId[grp.Ids[i]] = (chunk, grp);
                    }
                    removed++;
                }
            }
        }
        InstanceCount -= removed;
        if (removed > 0) version++;
        return removed;
    }

    public bool Has(int id) => byId.ContainsKey(id);

    // Triangles of the full mesh of the instance with this id; 0 when there is none.
    public int TrianglesOf(int id) => byId.TryGetValue(id, out var at) ? Greenery.Kinds[at.group.Kind].Triangles(0) : 0;

    // Copies (kind, world position) of every instance of the given class in this field.
    public void CopyInstances(GreeneryClass cls, List<(int kind, Vector3 position)> into)
    {
        var kinds = Greenery.Kinds;
        for (int c = 0; c < chunkList.Count; c++)
        {
            var groups = chunkList[c].Groups;
            for (int g = 0; g < groups.Count; g++)
            {
                var grp = groups[g];
                if (kinds[grp.Kind].Class != cls) continue;
                var mats = grp.Matrices;
                for (int i = 0; i < mats.Count; i++)
                {
                    var m = mats[i];
                    into.Add((grp.Kind, new Vector3(m.m03, m.m13, m.m23)));
                }
            }
        }
    }

    void LateUpdate()
    {
        if (!view || !view.isActiveAndEnabled) view = FindView();
        if (view) Draw(view);
    }

    static Camera FindView()
    {
        var active = GraphicsApplier.ActiveCamera;
        if (active) return active;
        var all = Camera.allCameras;
        for (int i = 0; i < all.Length; i++)
            if (all[i] && !all[i].targetTexture) return all[i];
        return null;
    }

    void ApplyLevel(float scale)
    {
        if (Mathf.Approximately(scale, appliedScale)) return;
        appliedScale = scale;
        var kinds = Greenery.Kinds;
        for (int i = 0; i < kinds.Count; i++)
        {
            var k = kinds[i];
            bool fades = k.Class == GreeneryClass.Small || k.Class == GreeneryClass.Grass || k.Class == GreeneryClass.TallGrass;
            float cull = Greenery.Distances(k.Class).cull * scale;
            if (k.LeafMat)
            {
                k.LeafMat.SetFloat("_FadeEnd", fades ? cull : 0f);
                k.LeafMat.SetFloat("_FadeStart", fades ? cull * GreeneryTuning.FadeStartShare : 0f);
            }
        }
    }

    public void Draw(Camera camera)
    {
        var kinds = Greenery.Kinds;
        LastDrawCalls = LastInstances = LastTriangles = 0;
        if (kinds.Count == 0 || chunkList.Count == 0) return;
        float scale = Greenery.DistanceScale;
        ApplyLevel(scale);
        if (batches == null || batches.Length != kinds.Count * 3)
        {
            batches = new Batch[kinds.Count * 3];
            for (int i = 0; i < batches.Length; i++) batches[i] = new Batch();
            builtVersion = -1;
        }
        var camTransform = camera.transform;
        Vector3 eye = camTransform.position;
        Quaternion turn = camTransform.rotation;
        bool reuse = builtVersion == version && builtCamera == camera && builtScale == scale && builtTreeCull == TreeCullMetres
            && builtFov == camera.fieldOfView && builtAspect == camera.aspect
            && (eye - builtEye).sqrMagnitude < GreeneryTuning.ReuseMoveMetres * GreeneryTuning.ReuseMoveMetres
            && Quaternion.Angle(turn, builtTurn) < GreeneryTuning.ReuseTurnDegrees;
        if (!reuse)
        {
            CollectBatches(camera, eye, scale);
            builtVersion = version;
            builtCamera = camera;
            builtEye = eye;
            builtTurn = turn;
            builtScale = scale;
            builtTreeCull = TreeCullMetres;
            builtFov = camera.fieldOfView;
            builtAspect = camera.aspect;
        }
        SendBatches();
    }

    void CollectBatches(Camera camera, Vector3 eye, float scale)
    {
        var kinds = Greenery.Kinds;
        for (int i = 0; i < batches.Length; i++) batches[i].Count = 0;
        GeometryUtility.CalculateFrustumPlanes(camera, planes);
        float keep = GreeneryTuning.ShadowKeepMetres;
        for (int c = 0; c < chunkList.Count; c++)
        {
            var chunk = chunkList[c];
            float near = Mathf.Sqrt(chunk.Bounds.SqrDistance(eye));
            if (near > keep && !GeometryUtility.TestPlanesAABB(planes, chunk.Bounds)) continue;
            float far = near + chunk.Bounds.size.magnitude;
            for (int g = 0; g < chunk.Groups.Count; g++)
            {
                var group = chunk.Groups[g];
                if (group.Matrices.Count == 0) continue;
                var k = kinds[group.Kind];
                var d = Greenery.Distances(k.Class);
                float lod0 = d.lod0 * scale, lod1 = d.lod1 * scale, cull = d.cull * scale;
                if (TreeCullMetres > 0f && k.Class == GreeneryClass.Tree) cull = TreeCullMetres;
                if (near >= cull) continue;
                bool board = k.Billboard;
                int slot = group.Kind * 3;
                if (far <= lod0) batches[slot].AddRange(group.Matrices);
                else if (near >= lod1) batches[slot + (board ? 2 : 1)].AddRange(group.Matrices);
                else
                {
                    float lod0Sq = lod0 * lod0, lod1Sq = lod1 * lod1, cullSq = cull * cull;
                    var list = group.Matrices;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var m = list[i];
                        float dx = m.m03 - eye.x, dy = m.m13 - eye.y, dz = m.m23 - eye.z;
                        float sq = dx * dx + dy * dy + dz * dz;
                        if (sq >= cullSq) continue;
                        batches[slot + (sq < lod0Sq ? 0 : sq < lod1Sq || !board ? 1 : 2)].Add(m);
                    }
                }
            }
        }
    }

    void SendBatches()
    {
        var kinds = Greenery.Kinds;
        for (int kind = 0; kind < kinds.Count; kind++)
        {
            var k = kinds[kind];
            bool casts = k.Class == GreeneryClass.Tree || k.Class == GreeneryClass.Bush || k.Class == GreeneryClass.Prop;
            for (int lod = 0; lod < 3; lod++)
            {
                var batch = batches[kind * 3 + lod];
                if (batch.Count == 0) continue;
                if (lod == 2)
                {
                    Send(k.Billboard, k.BillboardMat, batch, casts && k.Class == GreeneryClass.Tree);
                }
                else
                {
                    Send(k.Wood[lod], k.WoodMat, batch, casts);
                    Send(k.Leaves[lod], k.LeafMat, batch, casts);
                }
            }
        }
    }

    void Send(Mesh mesh, Material material, Batch batch, bool castShadows)
    {
        if (!mesh || !material) return;
        var rp = new RenderParams(material)
        {
            worldBounds = worldBounds,
            shadowCastingMode = castShadows && !Night && !NoShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
            receiveShadows = true,
            layer = gameObject.layer,
        };
        for (int start = 0; start < batch.Count; start += GreeneryTuning.MaxBatch)
        {
            int count = Mathf.Min(GreeneryTuning.MaxBatch, batch.Count - start);
            Graphics.RenderMeshInstanced(rp, mesh, 0, batch.Data, count, start);
            LastDrawCalls++;
        }
        LastInstances += batch.Count;
        LastTriangles += batch.Count * Greenery.Triangles(mesh);
    }
}
