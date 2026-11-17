using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Guild exterior built from code: seeded terrain, forests, plots and the boundary that grows with the population.
// shortcut: everything is generated on the main thread at startup; move to Jobs or Unity's Terrain if the map grows or regenerates in play.
public class Territory : MonoBehaviour
{
    public int seed = 1234;

    const float Size = 1800f, Step = 6f;           // 301x301 vertex mesh; vertices on multiples of 6 m from the origin
    const float MountainStart = 600f;              // distant range: peaks ~8-10 degrees above the horizon seen from the guild
    const float FogStart = 180f, FogEnd = 1100f;   // the town (flat radius ~150 m) stays clear; the far range fades into the sky
    const float Lot = 10f, Street = 4f;            // 14 m grid: plot + street
    const int MaxInhabitants = 100;                // the flat area is sized for this population
    const float Margin = 8f, MinRadius = 50f, BoundaryHeight = 30f;
    const int BoundarySegments = 32, MaxTrees = 500;

    [System.Serializable]
    public class Plot
    {
        public int Index;
        public Vector3 Center;
        public bool Occupied;
    }

    // The guild will sell these plots; Occupied is reflected in the marker color on each one-second check.
    public List<Plot> Plots = new List<Plot>();
    public float BoundaryRadius { get; private set; }
    public int Inhabitants { get; private set; }

    readonly List<Vector3> spots = new List<Vector3>(); // possible plot centers, from the center outwards
    readonly List<Renderer> markers = new List<Renderer>();
    readonly List<BoxCollider> segments = new List<BoxCollider>();
    Material baseMat, freeMat, occupiedMat;
    Mesh cube;
    float flatRadius, ox, oz;
    int free;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBoot()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != ArenaBootstrap.SceneName) Boot();
    }

    static void Boot() => new GameObject("Territorio").AddComponent<Territory>();
    internal static void BootTerritory() => Boot();

    void Start()
    {
        var rng = new System.Random(seed);
        ox = (float)rng.NextDouble() * 1000f;
        oz = (float)rng.NextDouble() * 1000f;

        float step = Lot + Street;
        for (int i = -12; i < 12; i++)
            for (int j = -12; j < 12; j++)
            {
                var c = new Vector3((i + 0.5f) * step, 0, (j + 0.5f) * step);
                if (Mathf.Abs(c.x) < 15 && c.z > -40 && c.z < 15) continue; // the guild and the square in front of the south door
                spots.Add(c);
            }
        // By distance (and angle as tiebreaker): the town grows in rings.
        spots.Sort((a, b) => a.sqrMagnitude != b.sqrMagnitude ? a.sqrMagnitude.CompareTo(b.sqrMagnitude)
            : Mathf.Atan2(a.z, a.x).CompareTo(Mathf.Atan2(b.z, b.x)));
        spots.RemoveRange(2 * MaxInhabitants, spots.Count - 2 * MaxInhabitants);
        flatRadius = Radius(spots.Count) + 10f;

        cube = PrimitiveMesh(PrimitiveType.Cube, out baseMat);
        freeMat = Paint(new Color(0.80f, 0.70f, 0.45f));
        occupiedMat = Paint(new Color(0.55f, 0.30f, 0.20f));

        CreateTerrain();
        CreateForests(rng);

        // Aerial perspective: linear fog in the horizon's color (URP's Lit honours RenderSettings.fog).
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = FogStart;
        RenderSettings.fogEndDistance = FogEnd;
        RenderSettings.fogColor = new Color(0.60f, 0.73f, 0.90f); // the skybox just above the horizon

        for (int i = 0; i < BoundarySegments; i++)
        {
            var segment = new GameObject("Limite", typeof(BoxCollider));
            segment.transform.SetParent(transform, false);
            segments.Add(segment.GetComponent<BoxCollider>());
        }
        FitBoundary();

        Debug.Assert(Height(Radius(spots.Count), 0) == 0f && Height(0, -Radius(spots.Count)) == 0f,
            "The maximum boundary must fall on flat terrain");

        // Every second and not in Start: the NPCs are created by GuildBootstrap and may not exist yet.
        InvokeRepeating(nameof(Check), 0f, 1f);
    }

    float Radius(int count) => count == 0 ? MinRadius
        : Mathf.Max(MinRadius, spots[count - 1].magnitude + Lot * 0.7072f + Margin);

    float Noise(float x, float z, float scale) => Mathf.PerlinNoise(x * scale + ox, z * scale + oz);

    float Height(float x, float z)
    {
        float d = Mathf.Sqrt(x * x + z * z);
        float hills = Mathf.SmoothStep(0, 1, (d - flatRadius) / 60f);
        float mountains = Mathf.SmoothStep(0, 1, (d - MountainStart) / 150f);
        float waves = Noise(x, z, 0.012f) * 0.7f + Noise(x, z, 0.04f) * 0.3f;
        float v = Mathf.Abs(Noise(x, z, 0.007f) * 2 - 1);
        float ridge = 1 - v * Mathf.Sqrt(v); // "ridged" noise, crest rounded just enough not to zigzag on the 6 m grid
        return hills * waves * 28f + mountains * (20f + ridge * ridge * 90f + Noise(x, z, 0.03f) * 10f);
    }

    // URP's Lit ignores vertex colors, so the color goes in a texture with one texel per vertex.
    void CreateTerrain()
    {
        int n = Mathf.RoundToInt(Size / Step) + 1;
        var vertices = new Vector3[n * n];
        var uv = new Vector2[n * n];
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float px = -Size / 2 + x * Step, pz = -Size / 2 + z * Step;
                float h = Height(px, pz);
                if (Mathf.Abs(px) < 13 && Mathf.Abs(pz) < 13) h -= 0.05f; // under the guild floor (face at y=0, walls at 10): no z-fighting
                vertices[z * n + x] = new Vector3(px, h, pz);
                uv[z * n + x] = new Vector2((x + 0.5f) / n, (z + 0.5f) / n);
            }

        var triangles = new int[(n - 1) * (n - 1) * 6];
        int t = 0;
        for (int z = 0; z < n - 1; z++)
            for (int x = 0; x < n - 1; x++)
            {
                int a = z * n + x, b = a + 1, c = a + n, d = c + 1;
                // Clockwise seen from above (x to the right, z upwards): the face points to +y.
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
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

        var mesh = new Mesh { name = "Terreno", indexFormat = IndexFormat.UInt32 }; // 90k vertices: does not fit in 16 bits
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();

        var ground = new GameObject("Terreno", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        ground.transform.SetParent(transform, false);
        ground.GetComponent<MeshFilter>().sharedMesh = mesh;
        var material = Paint(Color.white);
        material.mainTexture = texture;
        ground.GetComponent<MeshRenderer>().sharedMaterial = material;
        ground.GetComponent<MeshCollider>().sharedMesh = mesh;
    }

    Color GroundColor(Vector3 p, float slope)
    {
        Color grass = Color.Lerp(new Color(0.30f, 0.50f, 0.20f), new Color(0.42f, 0.58f, 0.25f), Noise(p.x, p.z, 0.08f));
        Color rock = Color.Lerp(new Color(0.40f, 0.38f, 0.36f), new Color(0.55f, 0.52f, 0.48f), Noise(p.x, p.z, 0.05f));
        float toRock = Mathf.Max(Mathf.InverseLerp(0.5f, 0.9f, slope), Mathf.InverseLerp(40f, 65f, p.y));
        float toSnow = Mathf.InverseLerp(100f, 112f, p.y + Noise(p.x, p.z, 0.04f) * 20f) * (1 - Mathf.InverseLerp(1.2f, 1.8f, slope));
        return Color.Lerp(Color.Lerp(grass, rock, toRock), new Color(0.95f, 0.96f, 0.98f), toSnow);
    }

    void CreateForests(System.Random rng)
    {
        Mesh cylinder = PrimitiveMesh(PrimitiveType.Cylinder, out _), sphere = PrimitiveMesh(PrimitiveType.Sphere, out _);
        var trunks = new List<CombineInstance>();
        var crowns = new[] { new List<CombineInstance>(), new List<CombineInstance>() }; // 0: open grove, 1: dense forest
        const float Spacing = 7f;
        float outsideTown = (flatRadius + 15f) * (flatRadius + 15f), forest = flatRadius + 110f; // a ring of hills, sized to stay under MaxTrees
        for (float z = -forest; z < forest; z += Spacing)
            for (float x = -forest; x < forest; x += Spacing)
            {
                float px = x + (float)rng.NextDouble() * Spacing, pz = z + (float)rng.NextDouble() * Spacing;
                float biome = Noise(px + 3000f, pz + 3000f, 0.01f), d2 = px * px + pz * pz;
                if (rng.NextDouble() >= Mathf.InverseLerp(0.55f, 0.8f, biome) || d2 < outsideTown || d2 > forest * forest) continue;
                float y = Height(px, pz);
                float slope = Mathf.Abs(Height(px + 1, pz) - y) + Mathf.Abs(Height(px, pz + 1) - y);
                if (y > 70f || slope > 0.7f) continue;
                // shortcut: on reaching the cap the last ones in the grid (north side) are cut; if it happens often, lower the density.
                if (trunks.Count >= MaxTrees) break;

                bool dense = biome > 0.68f;
                float tall = 2.5f + (float)rng.NextDouble() * 2.5f, wide = 3f + (float)rng.NextDouble() * 2.5f;
                var foot = new Vector3(px, y - 0.5f, pz); // sunk: the mesh interpolates between vertices and does not follow Height exactly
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

    // One mesh and one material per piece type: three draw calls for the whole forest.
    void Combine(string name, List<CombineInstance> parts, Color color)
    {
        if (parts.Count == 0) return;
        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        mesh.CombineMeshes(parts.ToArray(), true, true);
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = Paint(color);
    }

    static Mesh PrimitiveMesh(PrimitiveType type, out Material material)
    {
        var temp = GameObject.CreatePrimitive(type);
        var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
        material = temp.GetComponent<Renderer>().sharedMaterial;
        DestroyImmediate(temp); // Destroy would wait until the end of the frame and its collider at the origin could push the Boss
        return mesh;
    }

    Material Paint(Color color)
    {
        var m = new Material(baseMat) { color = color };
        m.SetFloat("_Smoothness", 0.1f); // the default Lit shines like plastic
        return m;
    }

    void Check()
    {
        Inhabitants = FindObjectsByType<AdventurerNpc>().Length;
        // shortcut: capped at MaxInhabitants (200 plots); more population needs a higher MaxInhabitants and with it a bigger flat area.
        int goal = Mathf.Min(2 * Inhabitants, spots.Count);
        // If the population drops the plots stay: they are already on the map and may be sold.
        if (goal > Plots.Count)
        {
            while (Plots.Count < goal) AddPlot();
            FitBoundary();
        }
        free = 0;
        for (int i = 0; i < Plots.Count; i++)
        {
            markers[i].sharedMaterial = Plots[i].Occupied ? occupiedMat : freeMat;
            if (!Plots[i].Occupied) free++;
        }
    }

    void AddPlot()
    {
        var p = new Plot { Index = Plots.Count, Center = spots[Plots.Count] };
        Plots.Add(p);
        // Slab without collider, 1 to 5 cm above the ground: visible without z-fighting and does not get in the way when walking.
        var marker = new GameObject($"Parcela {p.Index}", typeof(MeshFilter), typeof(MeshRenderer));
        marker.transform.SetParent(transform, false);
        marker.transform.position = p.Center + Vector3.up * 0.03f;
        marker.transform.localScale = new Vector3(Lot, 0.04f, Lot);
        marker.GetComponent<MeshFilter>().sharedMesh = cube;
        markers.Add(marker.GetComponent<MeshRenderer>());
    }

    void FitBoundary()
    {
        BoundaryRadius = Radius(Plots.Count);
        float length = 2 * Mathf.PI * BoundaryRadius / BoundarySegments * 1.1f; // overlapping so no gaps are left between segments
        for (int i = 0; i < BoundarySegments; i++)
        {
            float angle = i * 2 * Mathf.PI / BoundarySegments;
            var dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            // LookRotation(dir) leaves the local x axis tangent to the circle, which is the segment's length.
            segments[i].transform.SetPositionAndRotation(dir * (BoundaryRadius + 0.5f) + Vector3.up * (BoundaryHeight / 2 - 5f), Quaternion.LookRotation(dir));
            segments[i].size = new Vector3(length, BoundaryHeight, 1f);
        }
    }

    void OnGUI()
    {
        GUI.Label(new Rect(Screen.width - 410, Screen.height - 30, 400, 25),
            $"Habitantes {Inhabitants}   Parcelas libres {free}/{Plots.Count}   Límite {BoundaryRadius:0} m");
    }
}
