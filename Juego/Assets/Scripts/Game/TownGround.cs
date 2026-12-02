using System;
using System.Threading.Tasks;
using AdventurersGuild.Core;
using UnityEngine;
using Object = UnityEngine.Object;

// The town's floor painted as one surface: grass, worn verge, dirt streets and the cobbled square are four scanned layers
// (OutdoorSurfaces, Resources/Terceros/Entorno/Suelo.shader) mixed by a control map and tinted by a colour map, both
// covering the whole plan. Territory hands over its street meshes; their footprint is drawn into the map and its edges are
// broken up with noise, so no street ends in a straight line. Repainted only when a band of plots opens: the pixels are
// worked out off the main thread and sent to the GPU one map per frame.
public sealed class TownGround
{
    public const int Texels = 2048;
    public const float Half = 290f;              // metres from the centre; past the widest wall and the road beyond the gate
    const float TexelMetres = 2f * Half / Texels;

    const int EdgeBlur = 3, VergeBlur = 12;      // texels: how wide an edge frays and how far the worn grass reaches
    const float VergeFrom = 0.03f, VergeTo = 0.45f, VergeNoise = 0.45f, VergeTint = 0.80f; // worn verge along street edges
    const float FineScale = 1.1f, MidScale = 0.31f, WideScale = 0.045f; // noise cycles per metre
    const float EdgeFray = 0.75f;                // noise added to the blurred footprint before it is cut
    const float LanePatch = 0.64f;               // weeds take the middle of an alley where the noise passes this
    const float SquareRimMetres = 1.6f;          // the cobbles thin out into the dirt over this
    const float RutDark = 0.17f, RutWidth = 0.045f, RutAt = 0.33f;
    const float DetailFadeMetres = 40f;          // towards the map's border it matches the plain terrain around it
    static readonly Color CobbleShade = new Color(0.78f, 0.81f, 0.88f); // towards the square's own slabs; the scan's own average is already in OutdoorSurfaces.MacroGain

    static readonly Color DirtA = new Color(0.53f, 0.455f, 0.345f), DirtB = new Color(0.45f, 0.38f, 0.285f);
    static readonly Color WornGrass = new Color(0.45f, 0.45f, 0.24f);

    readonly RenderTexture colour, control;
    Task painting;
    readonly Color32[] colourPixels = new Color32[Texels * Texels], controlPixels = new Color32[Texels * Texels];

    public Material Terrain { get; }  // for the terrain mesh, whose UVs span Territory's whole terrain
    public Material Slab { get; }     // for a mesh whose UVs are MapUv

    public static Vector2 MapUv(float x, float z) => new Vector2((x + Half) / (2f * Half), (z + Half) / (2f * Half));

    // terrainUv: MapUv from the terrain's own UVs, scale (xy) and offset (zw).
    public TownGround(Vector4 terrainUv)
    {
        colour = Map("Pueblo color", false);
        control = Map("Pueblo capas", true);
        Slab = OutdoorSurfaces.Town(colour, control);
        Terrain = new Material(Slab);
        Terrain.SetTextureScale("_MainTex", new Vector2(terrainUv.x, terrainUv.y));
        Terrain.SetTextureOffset("_MainTex", new Vector2(terrainUv.z, terrainUv.w));
    }

    // Render textures, so the GPU makes their mipmaps.
    static RenderTexture Map(string name, bool linear)
    {
        var map = new RenderTexture(Texels, Texels, 0, RenderTextureFormat.ARGB32, linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB)
        {
            name = name,
            useMipMap = true,
            autoGenerateMips = false,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 8,
        };
        map.Create();
        return map;
    }

    static void Send(Color32[] pixels, RenderTexture map, bool linear)
    {
        var staging = new Texture2D(Texels, Texels, TextureFormat.RGBA32, false, linear);
        staging.SetPixels32(pixels);
        staging.Apply(false);
        Graphics.Blit(staging, map);
        map.GenerateMips();
        Object.Destroy(staging);
    }

    public bool Painting => painting != null && !painting.IsCompleted;
    public void SendColour() { painting?.GetAwaiter().GetResult(); Send(colourPixels, colour, false); }
    public void SendLayers() => Send(controlPixels, control, true);

    // Share of the ground that is grass (worn or not) at a point of the town.
    public float GrassAt(float x, float z)
    {
        var c = controlPixels[Texel(z) * Texels + Texel(x)];
        return (c.r + c.g) / 255f;
    }

    // lanes: plain dirt; roads: trodden dirt with wheel ruts, their U running across. grass: the colour of the land.
    // Not while Painting; once it is over, SendColour and SendLayers show it.
    public void Paint(Mesh lanes, Mesh roads, Rect mainRoad, Color cobbles, float offsetX, float offsetZ, Func<float, float, Color> grass)
    {
        var lane = (lanes.vertices, lanes.uv, lanes.triangles);
        var road = (roads.vertices, roads.uv, roads.triangles);
        painting = Task.Run(() => Work(lane, road, mainRoad, cobbles, offsetX, offsetZ, grass));
    }

    void Work((Vector3[], Vector2[], int[]) lanes, (Vector3[], Vector2[], int[]) roads, Rect mainRoad, Color cobbles, float offsetX, float offsetZ, Func<float, float, Color> grass)
    {
        var lane = new byte[Texels * Texels];
        var road = new byte[Texels * Texels]; // 1 + 254 U, 0 outside
        Draw(lanes, lane, false);
        Draw(roads, road, true);
        for (int z = Texel(mainRoad.yMin); z <= Texel(mainRoad.yMax); z++)
            for (int x = Texel(mainRoad.xMin); x <= Texel(mainRoad.xMax); x++)
                road[z * Texels + x] = (byte)(1 + 254 * Mathf.InverseLerp(mainRoad.xMin, mainRoad.xMax, Metres(x)));

        var dirt = new byte[Texels * Texels];
        for (int i = 0; i < dirt.Length; i++) dirt[i] = lane[i] > 0 || road[i] > 0 ? (byte)255 : (byte)0;
        var edge = Blur(dirt, EdgeBlur);
        var verge = Blur(dirt, VergeBlur);
        var cobbleTint = cobbles * CobbleShade;
        float square = (float)TownTuning.PlazaRadius;

        // A quarter of the cores: at full speed the game's own frames stalled while it worked.
        Parallel.For(0, Texels, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 4) }, pz =>
        {
            float z = Metres(pz);
            for (int px = 0; px < Texels; px++)
            {
                float x = Metres(px);
                int i = pz * Texels + px;
                float fine = Mathf.PerlinNoise(x * FineScale + offsetX, z * FineScale + offsetZ) - 0.5f;
                float mid = Mathf.PerlinNoise(x * MidScale + offsetZ, z * MidScale + offsetX) - 0.5f;
                float wide = Mathf.PerlinNoise(x * WideScale + offsetX, z * WideScale + offsetX) - 0.5f;

                float foot = edge[i] / 255f;
                float fray = (fine * 0.6f + mid * 0.4f) * EdgeFray;
                float isDirt = foot <= 0f ? 0f : foot >= 1f ? 1f : Smooth(0.3f, 0.7f, foot + fray);
                if (road[i] == 0 && lane[i] > 0)
                    isDirt *= 1f - 0.85f * Smooth(LanePatch, LanePatch + 0.12f, 0.5f + mid + wide * 0.4f + fine * 0.2f);
                float worn = verge[i] == 0 ? 0f : Smooth(VergeFrom, VergeTo, verge[i] / 255f + mid * VergeNoise) * (1f - isDirt);
                float r = Mathf.Sqrt(x * x + z * z);
                float stone = r > square + SquareRimMetres ? 0f
                    : Smooth(0f, SquareRimMetres, square - r + SquareRimMetres * (0.5f + (fine + mid) * 0.9f));
                isDirt *= 1f - stone;
                worn *= 1f - stone;

                var land = grass(x, z);
                float detail = Mathf.Clamp01((Half - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))) / DetailFadeMetres);
                land *= 1f + (fine * 0.22f + mid * 0.28f) * detail;
                var soil = Color.Lerp(DirtB, DirtA, 0.5f + wide * 1.2f + mid * 0.5f);
                if (road[i] > 0)
                {
                    float u = (road[i] - 1) / 254f, off = Mathf.Min(Mathf.Abs(u - RutAt), Mathf.Abs(u - (1f - RutAt)));
                    soil *= 1f - RutDark * Mathf.Exp(-off * off / (RutWidth * RutWidth)) * (0.75f + mid);
                }
                soil *= 1f + fine * 0.16f;
                var paving = cobbleTint * (1f + wide * 0.35f + mid * 0.22f);

                var c = Color.Lerp(Color.Lerp(land, WornGrass, worn * VergeTint), soil, isDirt);
                c = Color.Lerp(c, paving, stone);
                c.a = 1f;
                colourPixels[i] = c;
                float green = Mathf.Max(0f, 1f - isDirt - stone);
                controlPixels[i] = new Color(green * (1f - worn), green * worn, isDirt, stone);
            }
        });
    }

    public void Destroy()
    {
        painting?.Wait();
        colour.Release();
        control.Release();
        Object.Destroy(colour);
        Object.Destroy(control);
        Object.Destroy(Slab);
        Object.Destroy(Terrain);
    }

    static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
    static float Metres(int texel) => -Half + (texel + 0.5f) * TexelMetres;
    static int Texel(float metres) => Mathf.Clamp(Mathf.FloorToInt((metres + Half) / TexelMetres), 0, Texels - 1);

    // The triangles of a flat mesh into the map: 255, or 1 + 254 U.
    static void Draw((Vector3[], Vector2[], int[]) mesh, byte[] into, bool keepU)
    {
        var (v, uv, t) = mesh;
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
            float area = (b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x);
            if (Mathf.Abs(area) < 1e-6f) continue;
            int x0 = Texel(Mathf.Min(a.x, Mathf.Min(b.x, c.x))), x1 = Texel(Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
            int z0 = Texel(Mathf.Min(a.z, Mathf.Min(b.z, c.z))), z1 = Texel(Mathf.Max(a.z, Mathf.Max(b.z, c.z)));
            for (int pz = z0; pz <= z1; pz++)
                for (int px = x0; px <= x1; px++)
                {
                    float x = Metres(px), z = Metres(pz);
                    float wb = ((x - a.x) * (c.z - a.z) - (z - a.z) * (c.x - a.x)) / area;
                    float wc = ((b.x - a.x) * (z - a.z) - (b.z - a.z) * (x - a.x)) / area;
                    if (wb < 0f || wc < 0f || wb + wc > 1f) continue;
                    into[pz * Texels + px] = keepU
                        ? (byte)(1 + 254 * Mathf.Clamp01(uv[t[i]].x * (1f - wb - wc) + uv[t[i + 1]].x * wb + uv[t[i + 2]].x * wc))
                        : (byte)255;
                }
        }
    }

    static byte[] Blur(byte[] from, int radius)
    {
        var across = new byte[from.Length];
        var both = new byte[from.Length];
        int width = 2 * radius + 1;
        Parallel.For(0, Texels, line => Run(from, across, line * Texels, 1));
        Parallel.For(0, Texels, line => Run(across, both, line, Texels));
        return both;

        void Run(byte[] source, byte[] target, int start, int step)
        {
            int sum = 0;
            for (int k = -radius; k <= radius; k++) sum += source[start + Math.Max(0, k) * step];
            for (int k = 0; k < Texels; k++)
            {
                target[start + k * step] = (byte)(sum / width);
                sum += source[start + Math.Min(Texels - 1, k + radius + 1) * step] - source[start + Math.Max(0, k - radius) * step];
            }
        }
    }
}
