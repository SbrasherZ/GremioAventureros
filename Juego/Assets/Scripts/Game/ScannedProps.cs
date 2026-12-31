using System.Collections.Generic;
using UnityEngine;
using static ProceduralMesh;

// Numbers of ScannedProps (photo-scanned 2K props from Poly Haven under Resources/Terceros/Props/<id>/).
public static class ScannedPropsTuning
{
    public const string Folder = "Terceros/Props";
    public const float NormalStrength = 1f;
    public const float SmoothnessScale = 1f;    // multiplies the scanned smoothness (mask alpha, URP Lit "Metallic Alpha")
    public const float FallbackSmoothness = 0.2f;
    public const int MaxSamplePoints = 1500;     // vertices kept per model to measure its bounds once it is turned and scaled
    public const float MinSize = 0.01f;          // a model smaller than this (metres, unscaled) is taken as broken
    public const float AxisEpsilon = 0.0001f;
    public const float TurnHeavyEndDownDeg = 180f;
    // Scanned metal plate shipped with the armours (grey base and normal map), for the iron and brass of the errand zones.
    public const string MetalBase = "Armaduras/texturas/cuero_ligero_metal_hierro_base";
    public const string MetalNormal = "Armaduras/texturas/acero_nor"; // the leather kit's iron shares it (Editor/ArmourSharedMaps.txt)
    public const float MetalBaseLevel = 0.40f; // average grey of that base: the tint is divided by it, so it keeps its brightness
}

// Spawns a scanned prop (model + diffuse + OpenGL normal + metal/smoothness mask) where the code-built shape would be.
// The model is measured from its bounds, scaled to the wanted size, turned and then lowered so its lowest point touches
// the ground point exactly, whatever pivot or axis the FBX has. Materials are built once per prop (and tint) and shared with
// GPU instancing; there are no colliders (walkability comes from the nav grid). Spawn returns false and creates nothing when
// the model is not in Resources: the caller then keeps its code-built shape.
public static class ScannedProps
{
    public enum Fit { Height, Longest }

    sealed class Model
    {
        public GameObject Prefab;
        public Vector3[] Points;       // vertices (or box corners) in the prefab's own space, root node included
        public bool HasVertices;       // Points are real vertices, not box corners
        public Vector3 Centroid;       // average of the vertices
        public Quaternion Stand = Quaternion.identity; // turns the longest axis to +Y, heavy end down
        public Vector3 StoodSize;      // size of the bounds once stood up
    }

    static readonly Dictionary<string, Model> Models = new Dictionary<string, Model>();
    static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    static readonly HashSet<string> Warned = new HashSet<string>();

    // Domain reload is off: forget what was loaded, so models imported between two plays are found.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Models.Clear();
        Materials.Clear();
        Warned.Clear();
    }

    public static bool Has(string id) => Find(id) != null;

    static Model Find(string id)
    {
        if (Models.TryGetValue(id, out var cached) && (cached == null || cached.Prefab)) return cached;
        string path = $"{ScannedPropsTuning.Folder}/{id}/{id}_2k";
        var prefab = Resources.Load<GameObject>(path);
        Model model = prefab ? Measure(prefab) : null;
        if (model == null && Warned.Add(path)) Debug.LogWarning($"Falta modelo escaneado en Resources/{path}; se usa la forma procedural.");
        Models[id] = model;
        return model;
    }

    static Model Measure(GameObject prefab)
    {
        var points = new List<Vector3>();
        bool real = false;
        var centroid = Vector3.zero;
        int centroidCount = 0;
        var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            var mesh = filters[i].sharedMesh;
            if (!mesh) continue;
            var node = filters[i].transform.localToWorldMatrix;
            if (mesh.isReadable)
            {
                var vertices = mesh.vertices;
                int stride = Mathf.Max(1, vertices.Length / ScannedPropsTuning.MaxSamplePoints);
                for (int v = 0; v < vertices.Length; v += stride)
                {
                    var p = node.MultiplyPoint3x4(vertices[v]);
                    points.Add(p);
                    centroid += p;
                    centroidCount++;
                }
                real = true;
            }
            else
            {
                var b = mesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                    points.Add(node.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((corner & 1) * 2 - 1, (corner >> 1 & 1) * 2 - 1, (corner >> 2 & 1) * 2 - 1))));
            }
        }
        if (points.Count == 0) return null;
        var model = new Model { Prefab = prefab, Points = points.ToArray(), HasVertices = real };
        if (centroidCount > 0) model.Centroid = centroid / centroidCount;
        var size = BoundsOf(model.Points, Quaternion.identity, 1f).size;
        if (Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < ScannedPropsTuning.MinSize) return null;

        // Stand-up rotation: the longest axis becomes +Y; the heavier end (more vertices) goes down.
        if (size.x >= size.y && size.x >= size.z) model.Stand = Quaternion.Euler(0f, 0f, 90f);
        else if (size.z >= size.y && size.z >= size.x) model.Stand = Quaternion.Euler(-90f, 0f, 0f);
        var stood = BoundsOf(model.Points, model.Stand, 1f);
        if (real)
        {
            var heavy = model.Stand * model.Centroid;
            if (heavy.y > stood.center.y + ScannedPropsTuning.AxisEpsilon)
            {
                model.Stand = Quaternion.Euler(0f, 0f, ScannedPropsTuning.TurnHeavyEndDownDeg) * model.Stand;
                stood = BoundsOf(model.Points, model.Stand, 1f);
            }
        }
        model.StoodSize = stood.size;
        return model;
    }

    static Bounds BoundsOf(Vector3[] points, Quaternion rotation, float scale)
    {
        var first = rotation * points[0] * scale;
        var b = new Bounds(first, Vector3.zero);
        for (int i = 1; i < points.Length; i++) b.Encapsulate(rotation * points[i] * scale);
        return b;
    }

    // The model's shared material: scanned diffuse, normal map and metal/smoothness mask, cloned through MaterialFor like the cave rocks.
    static Material MaterialOf(string id, Color tint)
    {
        string key = id + "|" + ColorUtility.ToHtmlStringRGBA(tint);
        if (Materials.TryGetValue(key, out var cached) && cached) return cached;
        string folder = $"{ScannedPropsTuning.Folder}/{id}";
        var diffuse = Resources.Load<Texture2D>($"{folder}/{id}_diff_2k");
        var normal = Resources.Load<Texture2D>($"{folder}/{id}_nor_gl_2k");
        var mask = Resources.Load<Texture2D>($"{folder}/{id}_mask");
        var m = new Material(MaterialFor(Color.white, 0f, Color.black, false, null, ScannedPropsTuning.FallbackSmoothness))
        {
            name = $"MatProp_{id}",
            color = tint,
            enableInstancing = true,
        };
        if (diffuse) m.SetTexture("_BaseMap", diffuse);
        if (normal)
        {
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", ScannedPropsTuning.NormalStrength);
            m.EnableKeyword("_NORMALMAP");
        }
        if (mask)
        {
            m.SetTexture("_MetallicGlossMap", mask); // R: metal; alpha: smoothness
            m.SetFloat("_SmoothnessTextureChannel", 0f);
            m.SetFloat("_Smoothness", ScannedPropsTuning.SmoothnessScale);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        Materials[key] = m;
        return m;
    }

    // Scanned metal under a tint, with the caller's own metallic and smoothness (so light levels stay as they were).
    public static Material Metal(Color tint, float metallic, float smoothness)
    {
        string key = $"metal|{ColorUtility.ToHtmlStringRGBA(tint)}|{metallic}|{smoothness}";
        if (Materials.TryGetValue(key, out var cached) && cached) return cached;
        var diffuse = Resources.Load<Texture2D>(ScannedPropsTuning.MetalBase);
        var normal = Resources.Load<Texture2D>(ScannedPropsTuning.MetalNormal);
        var colour = diffuse ? tint / ScannedPropsTuning.MetalBaseLevel : tint;
        colour.a = 1f;
        var m = new Material(MaterialFor(colour, metallic, Color.black, false, null, smoothness)) { name = "MatMetalEscaneado" };
        if (diffuse) m.SetTexture("_BaseMap", diffuse);
        if (normal)
        {
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", ScannedPropsTuning.NormalStrength);
            m.EnableKeyword("_NORMALMAP");
        }
        Materials[key] = m;
        return m;
    }

    // Spawns the prop `id` under `parent` with its lowest point on `ground` (parent-local) and turned `yawDegrees` around Y.
    // wanted: metres, of the model's height or of its longest side (measured on the model before it is turned).
    // tilt: extra Euler turn (degrees) applied before the yaw, e.g. (90, 0, 0) lays an upright barrel on its side; the
    // lowest point still touches the ground. standLongest: first turns the longest axis up (heavy end down), for tools.
    public static bool Spawn(Transform parent, string id, Vector3 ground, float yawDegrees, float wanted, Fit fit = Fit.Longest,
        Vector3 tilt = default, Color? tint = null, bool standLongest = false) =>
        Spawn(parent, id, ground, yawDegrees, wanted, out _, fit, tilt, tint, standLongest);

    // Same, and returns the prop's bounds in `parent`-local space (the top of a crate is where the next one rests).
    public static bool Spawn(Transform parent, string id, Vector3 ground, float yawDegrees, float wanted, out Bounds bounds,
        Fit fit = Fit.Longest, Vector3 tilt = default, Color? tint = null, bool standLongest = false)
    {
        bounds = new Bounds(ground, Vector3.zero);
        var model = Find(id);
        if (model == null || !parent) return false;
        return Place(parent, model, MaterialOf(id, tint ?? Color.white), id, ground, yawDegrees, wanted, fit, tilt, standLongest, out bounds);
    }

    // Any other model with its own material (the cave rocks loaded by ArenaBootstrap), placed the same way.
    public static bool Spawn(Transform parent, GameObject prefab, Material material, Vector3 ground, float yawDegrees, float wanted, out Bounds bounds,
        Fit fit = Fit.Height, Vector3 tilt = default)
    {
        bounds = new Bounds(ground, Vector3.zero);
        if (!parent || !prefab || !material) return false;
        var model = Measure(prefab);
        if (model == null) return false;
        return Place(parent, model, material, prefab.name, ground, yawDegrees, wanted, fit, tilt, false, out bounds);
    }

    static bool Place(Transform parent, Model model, Material material, string name, Vector3 ground, float yawDegrees, float wanted, Fit fit,
        Vector3 tilt, bool standLongest, out Bounds bounds)
    {
        bounds = new Bounds(ground, Vector3.zero);
        // Measure the size the wanted number applies to: the model as it stands (or stood up for tools).
        Quaternion baseRotation = standLongest ? ModelStand(model) : Quaternion.identity;
        var natural = BoundsOf(model.Points, baseRotation, 1f).size;
        float measured = fit == Fit.Height ? natural.y : Mathf.Max(natural.x, Mathf.Max(natural.y, natural.z));
        if (measured < ScannedPropsTuning.MinSize) return false;
        float scale = wanted / measured;

        Quaternion rotation = Quaternion.Euler(tilt) * baseRotation;
        var turned = BoundsOf(model.Points, rotation, scale);
        // Centre it over the ground point and put its lowest point on it, whatever pivot the model has.
        var offset = new Vector3(-turned.center.x, -turned.min.y, -turned.center.z);

        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = ground;
        root.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
        var holder = new GameObject("Modelo");
        holder.transform.SetParent(root.transform, false);
        holder.transform.localPosition = offset;
        holder.transform.localRotation = rotation;
        holder.transform.localScale = Vector3.one * scale;
        var clone = Object.Instantiate(model.Prefab, holder.transform, false);

        var colliders = clone.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++) DestroyNow(colliders[i]);
        var renderers = clone.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            var mats = r.sharedMaterials;
            if (mats == null || mats.Length == 0) mats = new Material[1];
            for (int m = 0; m < mats.Length; m++) mats[m] = material;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = true;
        }

        // Bounds in the parent's space: yaw about the ground point, then the offset.
        var yaw = Quaternion.Euler(0f, yawDegrees, 0f);
        var world = new Bounds(ground + yaw * (offset + rotation * model.Points[0] * scale), Vector3.zero);
        for (int i = 1; i < model.Points.Length; i++) world.Encapsulate(ground + yaw * (offset + rotation * model.Points[i] * scale));
        bounds = world;
        return true;
    }

    // The stand-up turn of a model; cached models carry it, a model measured on the fly carries it too.
    static Quaternion ModelStand(Model model) => model.Stand;

    static void DestroyNow(Object o)
    {
        if (Application.isPlaying) Object.Destroy(o);
        else Object.DestroyImmediate(o);
    }
}
