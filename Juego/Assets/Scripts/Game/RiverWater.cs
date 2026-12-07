using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Rivers and streams of the outdoor errand zones, shaped from the zone's water cells: a bed carved below the ground
// (deep in the middle of a river, a wade at a ford or a brook) with the water a hand or two below the bank, so the
// bank shows as a cut of earth; the bank line wobbles off the cell grid; and the current runs along each band of water,
// fastest in the middle and slow at the banks. Everything lives on the cell corners: the ground mesh and the walkers
// (ArenaBootstrap.GroundY) sink by the same Drop, and the water mesh carries the flow, depth and shore foam.
public static class RiverWater
{
    // Water level below the ground: a river's, a brook's, and how far from deep water the river's level reaches.
    public const float RiverLevel = 0.25f, StreamLevel = 0.12f, LevelBlendMetres = 5f;
    // Bed below the ground, metres. Deep: from the bank lip to the full channel two metres in. Wade: water depth over
    // the bed of a ford or a brook, from its edge to its middle.
    public const float BankLip = 0.02f;
    public const float DeepEdgeDepth = 0.5f, DeepChannelDepth = 1.7f, DeepRampMetres = 2.2f;
    public const float WadeEdgeWater = 0.08f, WadeMidWater = 0.2f, ShallowRampMetres = 1.5f;
    // How far a bank corner moves off the grid (metres, toward land when positive), and the waviness of that line.
    public const float BankWobble = 0.42f, BankWobbleFine = 0.1f, BankWobbleFreq = 0.27f;
    // Current, metres per second, at the middle of a band; the banks keep BankSpeedShare of it.
    public const float RiverSpeed = 0.85f, StreamSpeed = 0.6f, FordSpeedBoost = 1.35f, BankSpeedShare = 0.25f;
    // Foam: white water within this many metres of a bank, and over a shallow bed in a fast current.
    public const float ShoreFoamMetres = 0.7f, ShoreFoamShare = 0.4f, RiffleFoam = 0.55f;
    // Water depth that reads as fully deep (vertex colour red = depth / this).
    public const float FullDepthMetres = 1.5f;

    public sealed class Field
    {
        public int Cols, Rows;           // corners: (width + 1) x (height + 1)
        public float[] Drop;             // bed below the relief at each corner (0 on land)
        public float[] FlowX, FlowZ;     // current at each corner, metres per second
        public float[] Shore;            // metres to the nearest bank corner (0 at the bank, large on land)
        public bool[] Wet;               // corner touches water
        public byte[] Shallow;           // number of touching shallow cells (fords, brooks)
        public float[] Level;            // water level below the relief
        public float[] OffX, OffZ;       // where a bank corner of the ground mesh moves (metres)
    }

    static ForestMap cachedMap;
    static Field cached;

    public static bool IsWater(ForestGround g) => g == ForestGround.Shallow || g == ForestGround.Deep || g == ForestGround.Bridge;

    public static Field For(ForestMap map)
    {
        if (map == null) return null;
        if (ReferenceEquals(map, cachedMap)) return cached;
        cachedMap = map;
        cached = Build(map);
        return cached;
    }

    static Field Build(ForestMap map)
    {
        var nav = map.Nav;
        int w = nav.Width, h = nav.Height, cols = w + 1, rows = h + 1, n = cols * rows;
        var f = new Field
        {
            Cols = cols, Rows = rows, Drop = new float[n], FlowX = new float[n], FlowZ = new float[n],
            Shore = new float[n], Wet = new bool[n], Shallow = new byte[n], Level = new float[n],
            OffX = new float[n], OffZ = new float[n],
        };
        var deepCount = new byte[n];
        var land = new bool[n];

        // 1. What each corner touches.
        for (int gz = 0; gz < rows; gz++)
            for (int gx = 0; gx < cols; gx++)
            {
                int i = gz * cols + gx, water = 0, deep = 0, shallow = 0;
                for (int dz = -1; dz <= 0; dz++)
                    for (int dx = -1; dx <= 0; dx++)
                    {
                        var g = map.At(gx + dx, gz + dz);
                        if (g == ForestGround.Shallow) { shallow++; water++; }
                        else if (g == ForestGround.Deep || g == ForestGround.Bridge) { deep++; water++; }
                    }
                f.Wet[i] = water > 0;
                land[i] = water < 4;
                deepCount[i] = (byte)deep;
                f.Shallow[i] = (byte)shallow;
            }

        // 2. Metres to the nearest bank corner, and to the nearest corner of deep water (the river's level).
        f.Shore = Chamfer(cols, rows, i => land[i], nav.CellSize);
        var toDeep = Chamfer(cols, rows, i => deepCount[i] > 0, nav.CellSize);
        for (int i = 0; i < n; i++) f.Level[i] = Mathf.Lerp(RiverLevel, StreamLevel, Smooth(toDeep[i] / LevelBlendMetres));

        // 3. The bed: a lip at the bank, then a deep channel or a shallow wade, mixed by what the corner touches.
        for (int i = 0; i < n; i++)
        {
            if (!f.Wet[i]) continue;
            if (land[i]) { f.Drop[i] = BankLip; continue; }
            float s = f.Shore[i];
            float deepBed = Mathf.Lerp(DeepEdgeDepth, DeepChannelDepth, Smooth(s / DeepRampMetres));
            float shallowBed = f.Level[i] + Mathf.Lerp(WadeEdgeWater, WadeMidWater, Smooth(s / ShallowRampMetres));
            // A corner of a ford stays a wade, so its whole cell can be walked; the deep cell beside it slopes away.
            f.Drop[i] = f.Shallow[i] > 0 ? shallowBed : deepBed;
        }

        // 4. Bank corners leave the grid: away from the water or into it, along a wavy line, so no bank runs ruler-straight.
        float ox = Hash01(map.Seed + 11) * 400f, oz = Hash01(map.Seed + 23) * 400f;
        for (int gz = 0; gz < rows; gz++)
            for (int gx = 0; gx < cols; gx++)
            {
                int i = gz * cols + gx;
                if (!f.Wet[i] || !land[i]) continue;
                Vector2 away = Vector2.zero;
                for (int dz = -1; dz <= 0; dz++)
                    for (int dx = -1; dx <= 0; dx++)
                        if (IsWater(map.At(gx + dx, gz + dz))) away -= new Vector2(dx + 0.5f, dz + 0.5f);
                if (away.sqrMagnitude < 1e-4f) continue; // water on opposite corners: leave it be
                away.Normalize();
                float wobble = (Mathf.PerlinNoise(gx * BankWobbleFreq + ox, gz * BankWobbleFreq + oz) * 2f - 1f) * BankWobble
                    + (Hash01(map.Seed ^ (i * 7919)) * 2f - 1f) * BankWobbleFine;
                f.OffX[i] = away.x * wobble * nav.CellSize;
                f.OffZ[i] = away.y * wobble * nav.CellSize;
            }

        // 5. The current: each column's runs of wet corners are cross-sections of a band of water; the band runs from
        // one column to the next, so its direction follows the line through the runs' middles.
        float sign = Hash01(map.Seed) < 0.5f ? 1f : -1f;
        var runs = new List<(int z0, int z1, float mid)>[cols];
        for (int gx = 0; gx < cols; gx++)
        {
            var list = runs[gx] = new List<(int, int, float)>();
            int gz = 0;
            while (gz < rows)
            {
                if (!f.Wet[gz * cols + gx]) { gz++; continue; }
                int z0 = gz;
                while (gz < rows && f.Wet[gz * cols + gx]) gz++;
                list.Add((z0, gz - 1, (z0 + gz - 1) * 0.5f));
            }
        }
        float MidNear(int gx, float mid, float fallback)
        {
            if (gx < 0 || gx >= cols) return fallback;
            float best = fallback, bestD = 3f; // a run more than 3 cells away is another band
            foreach (var r in runs[gx])
            {
                float d = Mathf.Abs(r.mid - mid);
                if (d < bestD) { bestD = d; best = r.mid; }
            }
            return best;
        }
        for (int gx = 0; gx < cols; gx++)
            foreach (var r in runs[gx])
            {
                float slope = (MidNear(gx + 1, r.mid, r.mid) - MidNear(gx - 1, r.mid, r.mid)) * 0.5f;
                var dir = new Vector2(sign, sign * slope).normalized;
                float half = Mathf.Max(0.5f, (r.z1 - r.z0) * 0.5f);
                bool river = false;
                for (int gz = r.z0; gz <= r.z1; gz++) if (deepCount[gz * cols + gx] > 0) { river = true; break; }
                float top = river ? RiverSpeed : StreamSpeed;
                for (int gz = r.z0; gz <= r.z1; gz++)
                {
                    int i = gz * cols + gx;
                    float u = Mathf.Clamp01(Mathf.Abs(gz - r.mid) / (half + 0.5f));
                    float speed = top * Mathf.Lerp(1f, BankSpeedShare, u * u);
                    if (river && f.Shallow[i] > 0) speed *= FordSpeedBoost; // water hurries over a ford
                    f.FlowX[i] = dir.x * speed;
                    f.FlowZ[i] = dir.y * speed;
                }
            }
        return f;
    }

    // Chamfer distance (metres) from every corner where `source` holds.
    static float[] Chamfer(int cols, int rows, Func<int, bool> source, float cell)
    {
        const float Diag = 1.41421356f;
        int n = cols * rows;
        var dist = new float[n];
        for (int i = 0; i < n; i++) dist[i] = source(i) ? 0f : float.MaxValue;
        for (int pass = 0; pass < 2; pass++)
        {
            int step = pass == 0 ? 1 : -1;
            int zs = pass == 0 ? 0 : rows - 1, ze = pass == 0 ? rows : -1;
            int xs = pass == 0 ? 0 : cols - 1, xe = pass == 0 ? cols : -1;
            for (int gz = zs; gz != ze; gz += step)
                for (int gx = xs; gx != xe; gx += step)
                {
                    int i = gz * cols + gx;
                    float d = dist[i];
                    void Try(int x, int z, float cost)
                    {
                        if (x < 0 || z < 0 || x >= cols || z >= rows) return;
                        float o = dist[z * cols + x];
                        if (o < float.MaxValue && o + cost < d) d = o + cost;
                    }
                    Try(gx - step, gz, 1f);
                    Try(gx, gz - step, 1f);
                    Try(gx - step, gz - step, Diag);
                    Try(gx + step, gz - step, Diag);
                    dist[i] = d;
                }
        }
        for (int i = 0; i < n; i++) if (dist[i] < float.MaxValue) dist[i] *= cell;
        return dist;
    }

    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    static float Hash01(int seed)
    {
        unchecked
        {
            uint x = (uint)seed * 2654435761u ^ 0x9E3779B9u;
            x ^= x >> 15; x *= 0x2C1B3C6Du; x ^= x >> 12;
            return (x & 0xFFFFFF) / 16777216f;
        }
    }

    // Corner grid coordinates of a world point.
    static void ToCorner(CaveMap nav, float wx, float wz, out float gx, out float gz)
    {
        gx = wx / nav.CellSize + nav.Entrance.X + 0.5f;
        gz = wz / nav.CellSize + nav.Entrance.Z + 0.5f;
    }

    static float Bilinear(Field f, float[] a, float gx, float gz)
    {
        gx = Mathf.Clamp(gx, 0f, f.Cols - 1.001f);
        gz = Mathf.Clamp(gz, 0f, f.Rows - 1.001f);
        int x = (int)gx, z = (int)gz;
        float tx = gx - x, tz = gz - z;
        int i = z * f.Cols + x;
        float a0 = Mathf.Lerp(a[i], a[i + 1], tx);
        float a1 = Mathf.Lerp(a[i + f.Cols], a[i + f.Cols + 1], tx);
        return Mathf.Lerp(a0, a1, tz);
    }

    // Metres from a world point to the nearest water cell, searched out to max (max when there is none that close).
    // shortcut: a square scan of up to (2·max)² cells, fine at a few calls a second; cache a distance field if it gets hot.
    public static float NearestWaterMetres(ForestMap map, float wx, float wz, float max)
    {
        if (map?.Nav == null) return max;
        var (cx, cz) = map.Nav.WorldToCell(wx, wz);
        int r = Mathf.CeilToInt(max);
        float best = max * max;
        for (int dz = -r; dz <= r; dz++)
            for (int dx = -r; dx <= r; dx++)
            {
                float d2 = dx * dx + dz * dz;
                if (d2 >= best || !IsWater(map.At(cx + dx, cz + dz))) continue;
                best = d2;
            }
        return Mathf.Sqrt(best);
    }

    // How far a walker sinks at a world point: only in shallow water (a ford, a brook), on the same bed the mesh shows.
    // Deep water is not walkable and a bridge's deck stays where it is.
    public static float WadeDrop(ForestMap map, float wx, float wz)
    {
        var (cx, cz) = map.Nav.WorldToCell(wx, wz);
        if (map.At(cx, cz) != ForestGround.Shallow) return 0f;
        return DropAt(map, wx, wz);
    }

    // How far the bed sinks under a world point (0 away from water).
    public static float DropAt(ForestMap map, float wx, float wz)
    {
        var f = For(map);
        if (f == null) return 0f;
        ToCorner(map.Nav, wx, wz, out float gx, out float gz);
        return Bilinear(f, f.Drop, gx, gz);
    }

    public static float CornerDrop(ForestMap map, int gx, int gz)
    {
        var f = For(map);
        if (f == null || gx < 0 || gz < 0 || gx >= f.Cols || gz >= f.Rows) return 0f;
        return f.Drop[gz * f.Cols + gx];
    }

    // Where a corner of the ground mesh sits off the grid (0 except on a bank).
    public static Vector2 CornerOffset(ForestMap map, int gx, int gz)
    {
        var f = For(map);
        if (f == null || gx < 0 || gz < 0 || gx >= f.Cols || gz >= f.Rows) return Vector2.zero;
        int i = gz * f.Cols + gx;
        return new Vector2(f.OffX[i], f.OffZ[i]);
    }

    public static float LevelAt(ForestMap map, float wx, float wz)
    {
        var f = For(map);
        if (f == null) return StreamLevel;
        ToCorner(map.Nav, wx, wz, out float gx, out float gz);
        return Bilinear(f, f.Level, gx, gz);
    }

    // Water level at a world point.
    public static float SurfaceY(ForestMap map, float wx, float wz) =>
        (map.Nav.Relief ? Relief.GroundHeight(map.Nav, wx, wz) : 0f) - LevelAt(map, wx, wz);

    public static Vector2 FlowAt(ForestMap map, float wx, float wz)
    {
        var f = For(map);
        if (f == null) return Vector2.zero;
        ToCorner(map.Nav, wx, wz, out float gx, out float gz);
        return new Vector2(Bilinear(f, f.FlowX, gx, gz), Bilinear(f, f.FlowZ, gx, gz));
    }

    // Water depth (surface to bed) at a world point.
    public static float DepthAt(ForestMap map, float wx, float wz) => Mathf.Max(0f, DropAt(map, wx, wz) - LevelAt(map, wx, wz));

    // One vertex of the water sheet: uv = current (m/s), colour r = depth share, g = shore foam, b = riffle foam.
    public static void AddVertexData(ForestMap map, float wx, float wz, out Vector2 flow, out Color data)
    {
        var f = For(map);
        ToCorner(map.Nav, wx, wz, out float gx, out float gz);
        flow = new Vector2(Bilinear(f, f.FlowX, gx, gz), Bilinear(f, f.FlowZ, gx, gz));
        float depth = Mathf.Max(0f, Bilinear(f, f.Drop, gx, gz) - Bilinear(f, f.Level, gx, gz));
        float shore = Bilinear(f, f.Shore, gx, gz);
        float shoreFoam = (1f - Smooth(shore / ShoreFoamMetres)) * ShoreFoamShare;
        float shallowBed = 1f - Smooth(depth / (WadeMidWater * 1.5f));
        float riffle = RiffleFoam * shallowBed * Mathf.Clamp01(flow.magnitude / RiverSpeed);
        data = new Color(Mathf.Clamp01(depth / FullDepthMetres), shoreFoam, Mathf.Clamp01(riffle), 1f);
    }
}
