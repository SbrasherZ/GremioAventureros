using System.Collections.Generic;
using System.Threading.Tasks;
using AdventurersGuild.Core;
using UnityEngine;

// Ground and water of the outdoor errand zones. ForestVisuals still paints one small colour map per ground chunk from the
// zone's rules (paths, furrows, ash, tall grass); here that map becomes the tint of four scanned surfaces laid out in
// world metres (Resources/Terceros/Entorno/Suelo.shader), mixed by a control map built from the same cells: grass,
// forest floor, dirt and mud. Water gets scrolling ripples and a reflecting surface (Agua.shader). Every entry point
// returns null when its shader or its scans are missing, and ForestVisuals then keeps the flat look it had.
public static class OutdoorSurfaces
{
    const string GroundMaterialPath = "Terceros/Entorno/suelo", GroundShaderName = "Gremio/Suelo";
    const string WaterMaterialPath = "Terceros/Entorno/agua", WaterShaderName = "Gremio/Agua";

    // Packed sets under PbrSets.Folder and the metres one repeat covers (Poly Haven's own sizes; mud doubled so its
    // puddles do not repeat along a whole river).
    const string GrassSet = "leafy_grass", MeadowGrassSet = "sparse_grass", ForestFloorSet = "forest_ground_04";
    const string DirtSet = "dirt_floor", MudSet = "brown_mud_03", CobbleSet = "cobblestone_floor_08";
    public const float GrassMetres = 2f, MeadowGrassMetres = 2f, ForestFloorMetres = 3.15f, DirtMetres = 2.07f, MudMetres = 2.6f;
    public const float GrassSmoothness = 0.08f, ForestFloorSmoothness = 0.08f, DirtSmoothness = 0.06f, MudSmoothness = 0.38f;
    public const float CobbleMetres = 2f, CobbleSmoothness = 0.2f;
    public const float TownHeightBlend = 5f; // the joints between cobbles fill with dirt before the stones do
    public const float MacroGain = 1.6f;       // the packed bases average 0.6 linear: this gives the zone's colours back
    public const float NormalStrength = 1f;
    public const float BlendSharpness = 1.5f;
    public const float BankMud = 0.5f;         // share of mud on dry cells beside water (wet banks)

    // Ground under the trees is darker: a cheap stand-in for ambient occlusion, baked into the colour map.
    public const float CanopyShade = 0.24f;
    public const float CanopyRadiusCells = 2.6f;
    public const float CanopyShadePerTree = 0.55f;

    // Water. The current itself comes per vertex from RiverWater; WaterFlow is only the drift of still water.
    public const int RippleSize = 256, RippleWaves = 28, RippleSeed = 7121;
    public const float RippleStrength = 0.45f, RippleTiling = 0.45f, RippleSlope = 7f;
    public const int FoamSize = 256, FoamSeed = 3307;
    public const float FoamTiling = 0.9f;
    public const float FlowCycleSeconds = 1.6f; // one stretch of the flow-mapped ripples before it fades into the other
    public const float WaterSmoothness = 0.93f, WaterFresnel = 4f;
    public static readonly Color FoamColor = new Color(0.86f, 0.9f, 0.9f, 0.9f);
    public static readonly Vector4 WaterFlow = new Vector4(0.05f, 0.02f, -0.03f, 0.04f); // metres per second, two layers
    public static readonly Color WaterHorizon = new Color(0.36f, 0.46f, 0.42f, 1f); // the banks' trees, not open sky
    public static readonly Color NightWaterHorizon = new Color(0.10f, 0.14f, 0.22f, 1f);

    static Shader groundShader, waterShader;
    static Material groundTemplate, waterTemplate;
    static readonly Dictionary<string, Texture2D[]> sets = new Dictionary<string, Texture2D[]>(); // id -> base, normal
    static Texture2D ripples, foam;
    static bool looked;

    static ForestMap preparedMap;
    static Color[] cellWeights;
    static float[] cellShade;

    // Domain reload is off: look again on the next play, so assets imported between two plays are found.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        looked = false;
        groundShader = waterShader = null;
        groundTemplate = waterTemplate = null;
        sets.Clear();
        ripples = foam = null;
        Forget();
    }

    // Drops the per-zone tables once a zone is built.
    public static void Forget()
    {
        preparedMap = null;
        cellWeights = null;
        cellShade = null;
    }

    static void Look()
    {
        if (looked) return;
        looked = true;
        groundTemplate = Resources.Load<Material>(GroundMaterialPath);
        groundShader = groundTemplate ? groundTemplate.shader : Shader.Find(GroundShaderName);
        waterTemplate = Resources.Load<Material>(WaterMaterialPath);
        waterShader = waterTemplate ? waterTemplate.shader : Shader.Find(WaterShaderName);
    }

    static Texture2D[] Set(string id)
    {
        if (sets.TryGetValue(id, out var maps) && (maps == null || maps[0])) return maps;
        var baseMap = Resources.Load<Texture2D>($"{PbrSets.Folder}/{id}/{id}_base");
        maps = baseMap ? new[] { baseMap, Resources.Load<Texture2D>($"{PbrSets.Folder}/{id}/{id}_nor") } : null;
        return sets[id] = maps;
    }

    public static bool GroundReady(bool meadow)
    {
        Look();
        return groundShader && Set(meadow ? MeadowGrassSet : GrassSet) != null && Set(ForestFloorSet) != null
            && Set(DirtSet) != null && Set(MudSet) != null;
    }

    // The material of one ground chunk; null when the shader or a scan is missing.
    public static Material Ground(Texture2D colourMap, Texture2D control, bool meadow)
    {
        if (!GroundReady(meadow)) return null;
        return Layered(colourMap, control, new[] { meadow ? MeadowGrassSet : GrassSet, ForestFloorSet, DirtSet, MudSet },
            new Vector4(meadow ? MeadowGrassMetres : GrassMetres, ForestFloorMetres, DirtMetres, MudMetres),
            new Vector4(GrassSmoothness, ForestFloorSmoothness, DirtSmoothness, MudSmoothness));
    }

    public static bool TownReady()
    {
        Look();
        return groundShader && Set(GrassSet) != null && Set(MeadowGrassSet) != null && Set(DirtSet) != null && Set(CobbleSet) != null;
    }

    // The town's floor: grass, worn grass, dirt, cobbles. Without a control map (the land around it) it is all grass.
    public static Material Town(Texture colourMap, Texture control)
    {
        var m = Layered(colourMap, control, new[] { GrassSet, MeadowGrassSet, DirtSet, CobbleSet },
            new Vector4(GrassMetres, MeadowGrassMetres, DirtMetres, CobbleMetres),
            new Vector4(GrassSmoothness, GrassSmoothness, DirtSmoothness, CobbleSmoothness));
        m.SetFloat("_HeightBlend", TownHeightBlend);
        return m;
    }

    static Material Layered(Texture colourMap, Texture control, string[] ids, Vector4 metres, Vector4 smoothness)
    {
        var m = groundTemplate ? new Material(groundTemplate) : new Material(groundShader);
        m.SetTexture("_MainTex", colourMap);
        if (control) m.SetTexture("_Control", control);
        for (int i = 0; i < ids.Length; i++)
        {
            var maps = Set(ids[i]);
            m.SetTexture("_Layer" + i, maps[0]);
            if (maps[1]) m.SetTexture("_Normal" + i, maps[1]);
        }
        m.SetVector("_Tiling", new Vector4(1f / metres.x, 1f / metres.y, 1f / metres.z, 1f / metres.w));
        m.SetVector("_Smooth", smoothness);
        m.SetFloat("_MacroGain", MacroGain);
        m.SetFloat("_NormalStrength", NormalStrength);
        m.SetFloat("_Sharpness", BlendSharpness);
        return m;
    }

    // The margin beyond the map: one colour and one surface. The two one-pixel maps go to `owned`.
    public static Material Skirt(Color colour, bool meadow, List<Object> owned)
    {
        if (!GroundReady(meadow)) return null;
        var tint = Pixel(colour, false);
        var control = Pixel(meadow ? new Color(1f, 0f, 0f, 0f) : new Color(0f, 1f, 0f, 0f), true);
        var m = Ground(tint, control, meadow);
        m.name = "BordeExterior";
        owned.Add(tint);
        owned.Add(control);
        owned.Add(m);
        return m;
    }

    static Texture2D Pixel(Color colour, bool linear)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false, linear) { wrapMode = TextureWrapMode.Clamp };
        t.SetPixel(0, 0, colour);
        t.Apply();
        return t;
    }

    // Layer weights (R grass, G forest floor, B dirt, A mud) for one chunk, texel for texel with its colour map.
    public static Texture2D ControlMap(ForestMap map, int cx0, int cz0, int cw, int ch, int texelsPerCell)
    {
        Prepare(map);
        int tw = cw * texelsPerCell + 1, th = ch * texelsPerCell + 1;
        var pixels = new Color32[tw * th];
        var weights = cellWeights;
        Parallel.For(0, th, pz => // rows on worker threads: Bilinear only reads
        {
            float fz = cz0 + pz / (float)texelsPerCell;
            for (int px = 0; px < tw; px++)
                pixels[pz * tw + px] = Bilinear(map.Nav, weights, cx0 + px / (float)texelsPerCell, fz);
        });
        var tex = new Texture2D(tw, th, TextureFormat.RGBA32, true, true)
        {
            name = $"SueloCapas_{cx0}_{cz0}",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    // The zone's ground colour at a point (cell units), darkened under the trees.
    public static Color Shaded(ForestMap map, Color colour, float fx, float fz)
    {
        Prepare(map);
        float gx = fx - 0.5f, gz = fz - 0.5f;
        int x0 = Mathf.FloorToInt(gx), z0 = Mathf.FloorToInt(gz);
        float tx = gx - x0, tz = gz - z0;
        float shade = Mathf.Lerp(Mathf.Lerp(ShadeAt(map.Nav, x0, z0), ShadeAt(map.Nav, x0 + 1, z0), tx),
            Mathf.Lerp(ShadeAt(map.Nav, x0, z0 + 1), ShadeAt(map.Nav, x0 + 1, z0 + 1), tx), tz);
        float keep = 1f - CanopyShade * shade;
        return new Color(colour.r * keep, colour.g * keep, colour.b * keep, colour.a);
    }

    static float ShadeAt(CaveMap nav, int x, int z) =>
        cellShade[Mathf.Clamp(z, 0, nav.Height - 1) * nav.Width + Mathf.Clamp(x, 0, nav.Width - 1)];

    static Color Bilinear(CaveMap nav, Color[] cells, float fx, float fz)
    {
        // Cell (x, z) has its centre at (x + 0.5, z + 0.5).
        float gx = fx - 0.5f, gz = fz - 0.5f;
        int x0 = Mathf.FloorToInt(gx), z0 = Mathf.FloorToInt(gz);
        float tx = gx - x0, tz = gz - z0;
        Color At(int x, int z) => cells[Mathf.Clamp(z, 0, nav.Height - 1) * nav.Width + Mathf.Clamp(x, 0, nav.Width - 1)];
        return Color.Lerp(Color.Lerp(At(x0, z0), At(x0 + 1, z0), tx), Color.Lerp(At(x0, z0 + 1), At(x0 + 1, z0 + 1), tx), tz);
    }

    internal static void Prepare(ForestMap map)
    {
        if (preparedMap == map && cellWeights != null) return;
        preparedMap = map;
        var nav = map.Nav;
        int w = nav.Width, h = nav.Height;
        cellWeights = new Color[w * h];
        cellShade = new float[w * h];
        for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
            {
                var g = map.At(x, z);
                Color weights;
                switch (g)
                {
                    case ForestGround.Shallow:
                    case ForestGround.Deep:
                    case ForestGround.Bridge:
                        weights = new Color(0f, 0f, 0f, 1f);
                        break;
                    case ForestGround.Thicket:
                    case ForestGround.Woods:
                        weights = new Color(0f, 1f, 0f, 0f);
                        break;
                    case ForestGround.Grass:
                    case ForestGround.Fence:
                    case ForestGround.TallGrass:
                        weights = new Color(1f, 0f, 0f, 0f);
                        break;
                    default: // paths, trails, fields, building floors, cliffs
                        weights = new Color(0f, 0f, 1f, 0f);
                        break;
                }
                if (weights.a < 1f && (IsWater(map.At(x - 1, z)) || IsWater(map.At(x + 1, z)) || IsWater(map.At(x, z - 1)) || IsWater(map.At(x, z + 1))))
                {
                    weights *= 1f - BankMud;
                    weights.a = BankMud;
                }
                cellWeights[z * w + x] = weights;
            }

        int reach = Mathf.CeilToInt(CanopyRadiusCells);
        for (int i = 0; i < map.Props.Count; i++)
        {
            var p = map.Props[i];
            if (p.Kind != ForestPropKind.Tree && p.Kind != ForestPropKind.Pine) continue;
            for (int dz = -reach; dz <= reach; dz++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    int x = p.X + dx, z = p.Z + dz;
                    if (!nav.InBounds(x, z)) continue;
                    float fall = 1f - Mathf.Sqrt(dx * dx + dz * dz) / CanopyRadiusCells;
                    if (fall > 0f) cellShade[z * w + x] = Mathf.Min(1f, cellShade[z * w + x] + fall * CanopyShadePerTree);
                }
        }
    }

    static bool IsWater(ForestGround g) => g == ForestGround.Shallow || g == ForestGround.Deep;

    // Flowing, reflecting water: shallow colour over a shallow bed, deep colour over the channel (alphas: how solid
    // each looks from above); the mesh carries the current, depth and foam (RiverWater). Null without the shader.
    public static Material Water(Color shallow, Color deep, bool night)
    {
        Look();
        if (!waterShader) return null;
        var m = waterTemplate ? new Material(waterTemplate) : new Material(waterShader);
        m.name = "AguaBosque";
        m.SetColor("_BaseColor", shallow);
        m.SetColor("_DeepColor", deep);
        m.SetTexture("_FoamTex", Foam());
        m.SetFloat("_FoamTiling", FoamTiling);
        m.SetColor("_FoamColor", night ? FoamColor * 0.35f : FoamColor);
        m.SetFloat("_FlowCycle", FlowCycleSeconds);
        m.SetColor("_HorizonColor", night ? NightWaterHorizon : WaterHorizon);
        m.SetTexture("_BumpMap", Ripples());
        m.SetFloat("_BumpScale", RippleStrength);
        m.SetFloat("_Tiling", RippleTiling);
        m.SetVector("_Flow", WaterFlow);
        m.SetFloat("_Smoothness", WaterSmoothness);
        m.SetFloat("_Fresnel", WaterFresnel);
        return m;
    }

    // A small tiling normal map of many crossing waves in random directions, drawn once: whole waves across the picture,
    // so it repeats cleanly; the long waves are the tall ones, so it reads as a wind-ruffled surface, not a pattern.
    static Texture2D Ripples()
    {
        if (ripples) return ripples;
        int n = RippleSize;
        var rng = new System.Random(RippleSeed);
        var waves = new (int kx, int ky, float amp, float phase)[RippleWaves];
        for (int i = 0; i < waves.Length; i++)
        {
            int kx, ky;
            do { kx = rng.Next(-14, 15); ky = rng.Next(-14, 15); } while (kx * kx + ky * ky < 4);
            float k = Mathf.Sqrt(kx * kx + ky * ky);
            waves[i] = (kx, ky, Mathf.Pow(k, -1.7f), (float)rng.NextDouble() * Mathf.PI * 2f);
        }
        var pixels = new Color32[n * n];
        const float tau = Mathf.PI * 2f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = 0f, dy = 0f;
                foreach (var wave in waves)
                {
                    float c = Mathf.Cos(tau * (wave.kx * x + wave.ky * y) / n + wave.phase) * wave.amp;
                    dx += c * wave.kx;
                    dy += c * wave.ky;
                }
                var normal = new Vector3(-dx * RippleSlope, -dy * RippleSlope, 1f).normalized;
                pixels[y * n + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f);
            }
        ripples = new Texture2D(n, n, TextureFormat.RGBA32, true, true)
        {
            name = "OndasAgua",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4,
        };
        ripples.SetPixels32(pixels);
        ripples.Apply();
        return ripples;
    }

    // Tiling foam: bubbly cells over soft clouds (periodic value noise), white where it is high. The shader keeps only
    // the tops of it where the foam mask is weak, so a bank shows thin streaks and a ford a broken white sheet.
    static Texture2D Foam()
    {
        if (foam) return foam;
        int n = FoamSize;
        var rng = new System.Random(FoamSeed);
        float Lattice(float[] grid, int period, float u, float v)
        {
            float gx = u * period, gy = v * period;
            int x0 = Mathf.FloorToInt(gx), y0 = Mathf.FloorToInt(gy);
            float tx = gx - x0, ty = gy - y0;
            tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            int X(int i) => ((i % period) + period) % period;
            float a = grid[X(y0) * period + X(x0)], b = grid[X(y0) * period + X(x0 + 1)];
            float c = grid[X(y0 + 1) * period + X(x0)], d = grid[X(y0 + 1) * period + X(x0 + 1)];
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }
        int[] periods = { 6, 12, 24, 48 };
        float[] weights = { 0.45f, 0.3f, 0.17f, 0.08f };
        var grids = new float[periods.Length][];
        for (int o = 0; o < periods.Length; o++)
        {
            grids[o] = new float[periods[o] * periods[o]];
            for (int i = 0; i < grids[o].Length; i++) grids[o][i] = (float)rng.NextDouble();
        }
        // Bubbles: distance to the nearest of a few jittered points per cell of a periodic grid.
        const int bubbleCells = 20;
        var pts = new Vector2[bubbleCells * bubbleCells];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble());
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (float)x / n, v = (float)y / n, cloud = 0f;
                for (int o = 0; o < periods.Length; o++) cloud += Lattice(grids[o], periods[o], u, v) * weights[o];
                float cx = u * bubbleCells, cy = v * bubbleCells, best = 9f;
                int ix = Mathf.FloorToInt(cx), iy = Mathf.FloorToInt(cy);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int px = ix + dx, py = iy + dy;
                        var p = pts[(((py % bubbleCells) + bubbleCells) % bubbleCells) * bubbleCells + ((px % bubbleCells) + bubbleCells) % bubbleCells];
                        float ddx = px + p.x - cx, ddy = py + p.y - cy, d = ddx * ddx + ddy * ddy;
                        if (d < best) best = d;
                    }
                float bubble = 1f - Mathf.Clamp01(Mathf.Sqrt(best) * 1.4f); // high on the cells' middles
                float value = Mathf.Clamp01(cloud * 0.75f + bubble * 0.45f - 0.1f);
                byte b8 = (byte)Mathf.RoundToInt(value * 255f);
                pixels[y * n + x] = new Color32(b8, b8, b8, 255);
            }
        foam = new Texture2D(n, n, TextureFormat.RGBA32, true, true)
        {
            name = "EspumaAgua",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = 4,
        };
        foam.SetPixels32(pixels);
        foam.Apply();
        return foam;
    }
}
