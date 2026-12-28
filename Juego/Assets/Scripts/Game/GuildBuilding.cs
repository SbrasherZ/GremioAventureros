using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The guild's building as modelled in Blender (herramientas/blender/gremio_nuevo, approved 2026-12-27): rooms, roof timbers, wall lamps,
// summoning circle and vocation crystal, in three weights for the three graphics levels. It fits one plan, GuildPlan.Starting(); any other
// plan keeps GuildHall's code-built walls. Pieces are merged by room and material: 240 pieces would be over a thousand draws.
public sealed class GuildBuilding : MonoBehaviour
{
    const string Folder = "GremioNuevo/";
    static readonly string[] Weights = { "baja", "media", "alta" }; // by quality level: Bajo, Medio, Alto

    public const float WindowHalf = 0.62f, WindowSill = 1.3f, WindowHead = 2.85f;
    public const float GableHalf = 0.195f; // Reception's east gable, from the wall's middle to its outer face
    public static readonly Vector3 Crystal = new Vector3(19.15f, 0f, 9.5f);
    static readonly Vector3 CrystalGem = new Vector3(0f, 1.6f, 0f);

    // What stands on the floor besides the walls: hall pillars and the class room's columns (bases, in metres).
    const float PillarSize = 0.66f, ColumnSize = 0.56f, PillarTall = 4f;
    static readonly Vector2[] Pillars = { new Vector2(-3f, 1f), new Vector2(3f, 1f), new Vector2(-3f, 9f), new Vector2(3f, 9f) };
    static readonly float[] ColumnX = { 10.5f, 13.5f, 16.5f, 19.5f }, ColumnZ = { 6.5f, 12.5f };
    const float CrystalStepsReach = 1.25f, CrystalStepsHeight = 0.3f, CrystalHalf = 0.35f, CrystalTall = 2.2f;

    static readonly Vector3 LampFlame = new Vector3(0f, 2.2f, -0.27f);
    static readonly Color LampColor = new Color(1f, 0.72f, 0.42f), MagicColor = new Color(0.4f, 0.8f, 1f);
    const float LampRange = 6.5f, LampIntensity = 1.6f, CircleRange = 7f, CircleIntensity = 2.2f, CrystalRange = 4.5f, CrystalIntensity = 1.4f;

    [Serializable] class Spot { public string p, s; public float x, y, z, g; public bool t, v; } // piece, room, place, turn, roof, window
    [Serializable] class Layout { public Spot[] piezas; }
    [Serializable] class Look { public string n, @base, nor; public float r, g, b, rug, met, fr, luz; public bool vidrio; }
    [Serializable] class Looks { public Look[] materiales; }

    static Layout layout;
    static Dictionary<string, Material> looks;
    static readonly List<(string name, bool roof, Mesh mesh, Material material)> Merged = new List<(string, bool, Mesh, Material)>();
    static int mergedWeight = -1;
    int shownWeight = -1;

    static Spot[] Spots => (layout ??= JsonUtility.FromJson<Layout>(Resources.Load<TextAsset>(Folder + "edificio").text)).piezas;

    static int Weight => Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, Weights.Length - 1);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Merged.Clear(); looks = null; mergedWeight = looksWeight = -1; }

    public static bool Fits(GuildPlan plan)
    {
        var made = GuildPlan.Starting().Rooms;
        return plan.Rooms.Count == made.Count && made.All(m => plan.Rooms.Any(r => r.Kind == m.Kind && r.Rect.Equals(m.Rect)));
    }

    // The hall's roof has two dormers to the south and a lantern on the ridge, open below (Lucarna and Linterna; numbers in distribucion.py).
    static readonly float[] DormerX = { -6f, 6f };
    const float DormerFrom = 4.814f, DormerTo = 6.279f, DormerHole = 0.5f, DormerRun = 1f, DormerPeak = 8.971f, DormerSlope = 1.12f, DormerEave = 0.3f, DormerLongest = 3.2f;
    const float LanternAcross = 0.72f, LanternAlong = 0.6f, LanternTop = 1.57f; // over the ridge
    static readonly float[] BeamLightX = { -6f, 0f, 6f }; // the roof is far over the wall lamps
    const float BeamLightHeight = 7f, BeamLightRange = 9f, BeamLightIntensity = 2.2f;
    const float LanternLight = 0.9f, LanternRange = 9f, LanternIntensity = 2f;

    // Holes for the shingles, x along the ridge from its middle and y in metres down from it.
    internal static IEnumerable<Rect> RoofHoles(bool south)
    {
        yield return Rect.MinMaxRect(-LanternAlong, 0f, LanternAlong, LanternAcross);
        if (south)
            foreach (float x in DormerX) yield return Rect.MinMaxRect(x - DormerHole, DormerFrom, x + DormerHole, DormerTo);
    }

    // Shingles of the dormers and the lantern.
    internal static void RoofTops(FurnitureKit k, Vector3 middle, float ridge)
    {
        foreach (float x in DormerX)
            GuildHall.GableRoof(k, middle + new Vector3(x, 0f, -DormerTo), DormerRun, DormerPeak, DormerSlope, ridge - GuildHall.RoofPitch * DormerTo, GuildHall.RoofPitch, DormerEave, DormerLongest);
        var top = middle + Vector3.up * (ridge + LanternTop);
        k.Shape(k.S.Roof, k.Temp(ProceduralMesh.Lathe(new[] { new Vector2(1.62f, -0.1f), new Vector2(1.6f, 0f), new Vector2(0.72f, 0.75f), new Vector2(0f, 2.05f) }, 4, true)), top, new Vector3(0f, 45f, 0f));
        k.Rod(k.S.Metal, top + Vector3.up * 1.95f, top + Vector3.up * 2.6f, 0.02f);
        k.Ball(k.S.Metal, top + Vector3.up * 2.2f, Vector3.one * 0.14f);
    }

    // Windows of an outer wall, as offsets from its middle along the world's axis.
    public static List<(float offset, bool small)> WindowsOf(WallSegment seg)
    {
        var list = new List<(float, bool)>();
        float midX = (seg.XMin + seg.XMax) * 0.5f, midZ = (seg.ZMin + seg.ZMax) * 0.5f;
        foreach (var p in Spots)
            if (p.v && (seg.Edge.IsHorizontal ? Mathf.Abs(p.z - midZ) < 0.1f && p.x > seg.XMin && p.x < seg.XMax
                    : Mathf.Abs(p.x - midX) < 0.1f && p.z > seg.ZMin && p.z < seg.ZMax))
                list.Add((seg.Edge.IsHorizontal ? p.x - midX : p.z - midZ, false));
        return list;
    }

    public static bool HasLancets(WallSegment seg) =>
        Array.Exists(Spots, p => p.p == "Testero" && seg.Side == WallSide.East && p.z > seg.ZMin && p.z < seg.ZMax);

    // The guild's own shield over every door, in place of the model's.
    internal static void GuildShields(FurnitureKit k)
    {
        const float Face = 0.36f, PillarFace = 0.208f, PillarShieldHeight = 2.855f, PillarShield = 0.235f; // flat on the post, between its two mouldings (2.68 to 3.02 m)
        foreach (var p in Pillars)
            for (int side = 0; side < 4; side++)
            {
                k.Push(new Vector3(p.x, PillarShieldHeight, p.y), 90f * side);
                k.Push(new Vector3(0f, 0f, -PillarFace), 0f);
                Furniture.HallEmblem(k, PillarShield);
                k.Pop();
                k.Pop();
            }
        foreach (var p in Spots)
        {
            var (height, size) = p.p.Contains("Muro_entrada") ? (3.2f, 0.36f) : p.p.Contains("Muro_porton") ? (3.06f, 0.3f) : p.p.Contains("Muro_puerta") ? (2.54f, 0.19f) : default;
            if (size == 0f) continue;
            k.Push(new Vector3(p.x, 0f, p.z), p.g);
            k.Push(new Vector3(0f, height, -Face), 0f);
            Furniture.HallEmblem(k, size);
            k.Pop();
            k.Pop();
        }
    }

    // Puts the building under the hall's root, with what blocks the way; `taken` gets the floor it covers.
    public static void Raise(GameObject hall, List<Rect> taken)
    {
        var self = new GameObject("Edificio modelado").AddComponent<GuildBuilding>();
        self.transform.SetParent(hall.transform.Find("Edificio"), false);
        self.Show();

        var solids = hall.transform.Find("Colisiones").gameObject;
        void Post(float x, float z, float size)
        {
            var box = solids.AddComponent<BoxCollider>();
            box.center = new Vector3(x, PillarTall * 0.5f, z);
            box.size = new Vector3(size, PillarTall, size);
            taken.Add(new Rect(x - size * 0.5f, z - size * 0.5f, size, size));
        }
        foreach (var p in Pillars) Post(p.x, p.y, PillarSize);
        foreach (float x in ColumnX)
            foreach (float z in ColumnZ) Post(x, z, ColumnSize);
        taken.Add(new Rect(Crystal.x - CrystalStepsReach, Crystal.z - CrystalStepsReach, 2f * CrystalStepsReach, 2f * CrystalStepsReach));
        for (int i = 0; i < 4; i++) // the round steps: four crossed boxes make an octagon
        {
            var step = new GameObject("Gradas del cristal").AddComponent<BoxCollider>();
            step.transform.SetParent(solids.transform, false);
            step.transform.SetPositionAndRotation(Crystal + Vector3.up * (CrystalStepsHeight * 0.5f), Quaternion.Euler(0f, 45f * i, 0f));
            step.size = new Vector3(2f * CrystalStepsReach, CrystalStepsHeight, 2f * CrystalStepsReach * Mathf.Tan(Mathf.PI / 8f));
        }
        var gem = solids.AddComponent<BoxCollider>();
        gem.center = Crystal + Vector3.up * (CrystalTall * 0.5f);
        gem.size = new Vector3(2f * CrystalHalf, CrystalTall, 2f * CrystalHalf);

        foreach (var p in Spots)
            if (p.p == "FarolPared") self.Lamp("Farol", new Vector3(p.x, p.y, p.z) + Quaternion.Euler(0f, p.g, 0f) * LampFlame, LampColor, LampRange, LampIntensity);
        self.Lamp("Luz del círculo", GuildHall.Circle + Vector3.up * 1.2f, MagicColor, CircleRange, CircleIntensity);
        var hallMiddle = GuildHall.CurrentPlan.Reception.Rect;
        var underLantern = new Vector3((hallMiddle.XMin + hallMiddle.XMax) * 0.5f, 0f, (hallMiddle.ZMin + hallMiddle.ZMax) * 0.5f);
        foreach (float x in BeamLightX) self.Lamp("Luz de las vigas", underLantern + new Vector3(x, BeamLightHeight, 0f), LampColor, BeamLightRange, BeamLightIntensity);
        self.Lamp("Luz de la linterna", underLantern + Vector3.up * (GuildHall.RoofOver(underLantern) - LanternLight), LampColor, LanternRange, LanternIntensity);
        self.Lamp("Luz del cristal", Crystal + CrystalGem, MagicColor, CrystalRange, CrystalIntensity);
    }

    // One of the entrance's two leaves, shut, hinged at the parent's origin: -1 left, 1 right.
    public static void EntranceLeaf(Transform hinge, int side)
    {
        Merge(Weight);
        var leaf = Instantiate(Resources.Load<GameObject>(Folder + Weights[mergedWeight] + (side < 0 ? "/HojaEntrada_izq" : "/HojaEntrada_der")), hinge, false);
        leaf.name = "Hoja";
        var r = leaf.GetComponentInChildren<MeshRenderer>();
        r.sharedMaterials = r.sharedMaterials.Select(m => looks[LookName(m)]).ToArray();
    }

    static string LookName(Material m) => m.name.Substring(m.name.IndexOf('_') + 1); // U_Piedra: Unity makes one material per model

    void Lamp(string name, Vector3 at, Color color, float range, float intensity)
    {
        var l = new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(transform, false);
        l.transform.position = at;
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = intensity;
        l.shadows = LightShadows.None;
    }

    void Update()
    {
        if (shownWeight != Weight) Show(); // the player changed the graphics level
    }

    void Show()
    {
        shownWeight = Weight;
        Merge(shownWeight);
        var roof = transform.parent.parent.Find("Tejado");
        foreach (var parent in new[] { transform, roof })
            foreach (var old in parent.GetComponentsInChildren<MeshRenderer>(true))
                if (old.name.StartsWith(PartPrefix, StringComparison.Ordinal))
                {
                    old.transform.SetParent(null);
                    if (Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject);
                }
        foreach (var (name, isRoof, mesh, material) in Merged)
        {
            var go = new GameObject(PartPrefix + name);
            go.transform.SetParent(isRoof ? roof : transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            if (material.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    const string PartPrefix = "Parte ";
    static int looksWeight = -1;

    static void LoadLooks(int weight)
    {
        if (looksWeight == weight && looks != null && looks.Values.All(m => m)) return;
        looks = new Dictionary<string, Material>();
        looksWeight = weight;
        foreach (string file in new[] { "materiales_", "materiales_mostrador_", "materiales_almacen_" })
            foreach (var l in JsonUtility.FromJson<Looks>(Resources.Load<TextAsset>(Folder + file + Weights[weight]).text).materiales)
                if (!looks.ContainsKey(l.n)) looks[l.n] = MaterialOf(l);
    }

    // ---------- Pieces of the same workshop that the player places ----------

    // One model in the weight of the graphics level, changed when that level changes.
    sealed class Piece : MonoBehaviour
    {
        string model;
        int shown = -1;

        public void Show(string name)
        {
            model = name;
            shown = Weight;
            LoadLooks(shown);
            var old = transform.Find(ModelName);
            if (old)
            {
                old.SetParent(null);
                if (Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject);
            }
            var go = Instantiate(Resources.Load<GameObject>(Folder + Weights[shown] + "/" + model), transform, false);
            go.name = ModelName;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => looks[LookName(m) == "Escudo" ? "RobleOscuro" : LookName(m)]).ToArray(); // a plain board behind the guild's own shield
        }

        void Update() { if (shown != Weight) Show(model); }
        const string ModelName = "Modelo";
    }

    public const string ShopEnd = "Tienda"; // the child at the middle of the counter's shop end
    const float CounterTop = 1.05f, CounterDepth = 0.8f, CanopyPost = 0.34f, CanopyTall = 3f, CanopyOut = 0.2f; // measured on the models
    const float CounterShield = 0.42f, CounterShieldHeight = 0.565f, CounterShieldFace = -0.41f;
    const float CounterLampHeight = 1.7f, CounterLampRange = 5.2f, CounterLampIntensity = 1.4f;

    // The guild's counter at a level: its front towards -z.
    public static GameObject Counter(int level, int seed, FurnitureStyle style)
    {
        var root = new GameObject("Mostrador");
        root.AddComponent<Piece>().Show("Mostrador_" + level);
        var shop = new GameObject(ShopEnd).transform;
        shop.SetParent(root.transform, false);
        shop.localPosition = new Vector3(GuildHall.CounterLane(level, level), 0f, 0f);

        if (level == CounterRules.MaxLevel)
        {
            var k = new FurnitureKit(seed, style, false);
            Furniture.HallEmblem(k, CounterShield);
            var shield = k.Build("Escudo").transform;
            shield.SetParent(root.transform, false);
            shield.localPosition = new Vector3((GuildHall.CounterLane(level, 0) + GuildHall.CounterLane(level, level - 1)) * 0.5f, CounterShieldHeight, CounterShieldFace);
        }

        float length = GuildHall.CounterLength(level);
        var solid = root.AddComponent<PieceColliders>();
        solid.Boxes.Add((new Vector3(0f, CounterTop * 0.5f, 0f), new Vector3(length, CounterTop, CounterDepth)));
        if (level > 1)
            foreach (int side in new[] { -1, 1 })
                solid.Boxes.Add((new Vector3(side * (length * 0.5f + CanopyOut), CanopyTall * 0.5f, 0f), new Vector3(CanopyPost, CanopyTall, CanopyPost)));
        foreach (int side in new[] { -1, 1 })
        {
            var l = new GameObject("Luz del mostrador").AddComponent<Light>();
            l.transform.SetParent(root.transform, false);
            l.transform.localPosition = new Vector3(side * length * 0.25f, CounterLampHeight, 0f);
            l.type = LightType.Point;
            l.color = LampColor;
            l.range = CounterLampRange;
            l.intensity = CounterLampIntensity;
            l.shadows = LightShadows.None;
        }
        return root;
    }


    // The storeroom's furniture, bare: StoreFurniture lays the guild's goods on it. Front towards -z.
    public static GameObject Store(FurnitureType type, string name)
    {
        var root = new GameObject(name);
        var solid = root.AddComponent<PieceColliders>();
        var (model, size, back) = type switch
        {
            FurnitureType.StorageRack => ("EstanteAlmacen", new Vector3(2f, 2.16f, 0.5f), 0f),
            FurnitureType.StoreWeaponRack => ("ArmeroAlmacen", new Vector3(2.69f, 1.48f, 0.44f), 0f),
            _ => ("Perchero", new Vector3(0.56f, 1.8f, 0.46f), 0.02f),
        };
        root.AddComponent<Piece>().Show(model);
        solid.Boxes.Add((new Vector3(0f, size.y * 0.5f, back), size));
        if (type == FurnitureType.StorageRack) root.AddComponent<StoreShelf>();
        else if (type == FurnitureType.StoreWeaponRack) root.AddComponent<StoreWeaponRack>();
        else root.AddComponent<StoreArmourStand>();
        return root;
    }

    // One mesh per room, roof or not, and material; kept until the graphics level changes.
    static void Merge(int weight)
    {
        if (mergedWeight == weight && Merged.Count > 0 && Merged.All(m => m.mesh && m.material)) return;
        foreach (var m in Merged)
        {
            if (Application.isPlaying) Destroy(m.mesh); else DestroyImmediate(m.mesh);
        }
        Merged.Clear();
        mergedWeight = weight;
        string folder = Folder + Weights[weight] + "/";
        LoadLooks(weight);
        var models = new Dictionary<string, (Mesh mesh, Matrix4x4 own, string[] materials)>();
        var parts = new Dictionary<(string room, bool roof, string material), List<CombineInstance>>();
        foreach (var p in Spots)
        {
            if (!models.TryGetValue(p.p, out var model))
            {
                var filter = Resources.Load<GameObject>(folder + p.p).GetComponentInChildren<MeshFilter>();
                model = (filter.sharedMesh, filter.transform.localToWorldMatrix, filter.GetComponent<MeshRenderer>().sharedMaterials.Select(LookName).ToArray());
                models[p.p] = model;
            }
            var at = Matrix4x4.TRS(new Vector3(p.x, p.y, p.z), Quaternion.Euler(0f, p.g, 0f), Vector3.one) * model.own;
            for (int i = 0; i < model.materials.Length; i++)
            {
                if (model.materials[i] == "Escudo") continue; // GuildShields
                var key = (p.s, p.t, model.materials[i]);
                if (!parts.TryGetValue(key, out var list)) parts[key] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = model.mesh, subMeshIndex = i, transform = at });
            }
        }
        foreach (var (key, list) in parts)
        {
            var mesh = new Mesh { name = key.room + " " + key.material, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(list.ToArray(), true, true);
            if (!Application.isEditor) mesh.UploadMeshData(true); // tests read it
            Merged.Add((mesh.name, key.roof, mesh, looks[key.material]));
        }
    }

    const float ReliefOfShader = 0.55f; // SalonPintado turns every normal map down by this; the relief here is already set for this look

    static Material MaterialOf(Look l)
    {
        var color = new Color(l.r, l.g, l.b);
        if (l.vidrio)
        {
            bool stained = l.n.StartsWith("Vitral", StringComparison.Ordinal);
            var tint = color.gamma;
            tint.a = stained ? 0.8f : 0.3f;
            return BlenderPropLoader.MakeGlass(l.n, tint, 0.9f);
        }
        var m = new Material(Resources.Load<Shader>("Salon/SalonPintado")) { name = l.n };
        if (l.luz > 0f)
        {
            m.SetColor("_BaseColor", color.gamma);
            m.SetColor("_EmissionColor", color * l.luz);
            return m;
        }
        m.SetFloat("_Tone", 1f);
        m.SetColor("_BaseColor", color.gamma); // the tints were chosen in linear light
        m.SetFloat("_Metallic", l.met);
        if (!string.IsNullOrEmpty(l.@base)) m.SetTexture("_BaseMap", Resources.Load<Texture2D>(Folder + "texturas/" + l.@base));
        if (!string.IsNullOrEmpty(l.nor)) m.SetTexture("_BumpMap", Resources.Load<Texture2D>(Folder + "texturas/" + l.nor));
        m.SetFloat("_BumpScale", l.fr / ReliefOfShader);
        return m;
    }
}
