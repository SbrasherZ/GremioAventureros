using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static ProceduralMesh;

public sealed partial class ArenaBootstrap
{
    enum CaveFloorSlot
    {
        Bare = 0,
        Fungus = 1,
        Crystal = 2,
        MossWet = 3,
        Rubble = 4,
        BarePatch = 5,
    }

    sealed class CaveWallLoop
    {
        public Vector2[] Outline;
        public Vector2[] Normals;
        public float[] ArcLengths;
        public Vector3[,] Rings; // [vertexIndex, ringIndex 0..WallRings-1]
        public Vector3[,] RingNormals;
        public bool[] WetSeg;
        public bool[] WaterSeg;
        public CaveFloorSlot[] FloorSlotSeg;
        public (int X, int Z)[] ChunkCellSeg;
    }

    sealed class LoopSpatialGrid
    {
        const int GridPad = 3;

        readonly Vector2[] segA;
        readonly Vector2[] segB;
        readonly Vector2[] segAB;
        readonly float[] segInvLenSq;
        readonly Vector2[] segNorm;
        readonly Vector2[] segVertNormA;
        readonly Vector2[] segVertNormB;
        readonly int[] cellStart;
        readonly int[] cellSegIndices;
        readonly int gridW;
        readonly int gridH;
        int[] visitedStamp;
        int stampId;

        public bool IsEmpty => segA.Length == 0;

        public LoopSpatialGrid(CaveMap map, IReadOnlyList<Vector2[]> polylines, IReadOnlyList<Vector2[]> fallbackNormals = null)
        {
            gridW = map.Width + GridPad * 2;
            gridH = map.Height + GridPad * 2;
            int totalCells = gridW * gridH;

            int totalSegs = 0;
            for (int l = 0; l < polylines.Count; l++)
                totalSegs += polylines[l].Length;

            segA = new Vector2[totalSegs];
            segB = new Vector2[totalSegs];
            segAB = new Vector2[totalSegs];
            segInvLenSq = new float[totalSegs];
            segNorm = new Vector2[totalSegs];
            segVertNormA = new Vector2[totalSegs];
            segVertNormB = new Vector2[totalSegs];
            visitedStamp = new int[totalSegs];
            cellStart = new int[totalCells + 1];

            if (totalSegs == 0)
            {
                cellSegIndices = Array.Empty<int>();
                return;
            }

            var cellBuckets = new List<int>[totalCells];
            int segCursor = 0;

            for (int l = 0; l < polylines.Count; l++)
            {
                var pts = polylines[l];
                int n = pts.Length;
                var sn = new Vector2[n];
                var vn = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    int next = (i + 1) % n;
                    Vector2 ab = pts[next] - pts[i];
                    if (ab.sqrMagnitude > 1e-8f)
                        sn[i] = new Vector2(ab.y, -ab.x).normalized;
                    else if (fallbackNormals != null && l < fallbackNormals.Count && i < fallbackNormals[l].Length)
                        sn[i] = fallbackNormals[l][i];
                    else
                        sn[i] = Vector2.up;
                }
                for (int i = 0; i < n; i++)
                {
                    int prev = (i - 1 + n) % n;
                    Vector2 avg = sn[prev] + sn[i];
                    vn[i] = avg.sqrMagnitude > 1e-8f ? avg.normalized : sn[i];
                }

                for (int i = 0; i < n; i++)
                {
                    int next = (i + 1) % n;
                    Vector2 a = pts[i], b = pts[next];
                    Vector2 ab = b - a;
                    float lenSq = ab.sqrMagnitude;
                    int s = segCursor++;
                    segA[s] = a;
                    segB[s] = b;
                    segAB[s] = ab;
                    segInvLenSq[s] = lenSq > 1e-8f ? 1f / lenSq : 0f;
                    segNorm[s] = sn[i];
                    segVertNormA[s] = vn[i];
                    segVertNormB[s] = vn[next];

                    var (ax, az) = map.WorldToCell(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
                    var (bx, bz) = map.WorldToCell(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
                    int minX = Math.Clamp(ax - 1 + GridPad, 0, gridW - 1);
                    int maxX = Math.Clamp(bx + 1 + GridPad, 0, gridW - 1);
                    int minZ = Math.Clamp(az - 1 + GridPad, 0, gridH - 1);
                    int maxZ = Math.Clamp(bz + 1 + GridPad, 0, gridH - 1);
                    for (int gz = minZ; gz <= maxZ; gz++)
                    {
                        int row = gz * gridW;
                        for (int gx = minX; gx <= maxX; gx++)
                        {
                            int cIdx = row + gx;
                            var bucket = cellBuckets[cIdx];
                            if (bucket == null) cellBuckets[cIdx] = bucket = new List<int>(4);
                            bucket.Add(s);
                        }
                    }
                }
            }

            int totalRefs = 0;
            for (int c = 0; c < totalCells; c++)
            {
                cellStart[c] = totalRefs;
                if (cellBuckets[c] != null) totalRefs += cellBuckets[c].Count;
            }
            cellStart[totalCells] = totalRefs;

            cellSegIndices = new int[totalRefs];
            int writePos = 0;
            for (int c = 0; c < totalCells; c++)
            {
                var bucket = cellBuckets[c];
                if (bucket == null) continue;
                for (int k = 0; k < bucket.Count; k++)
                    cellSegIndices[writePos++] = bucket[k];
            }
        }

        public float SignedDistance(CaveMap map, Vector2 p, Func<int, int, bool> fallbackInside, int searchRadius = 3)
        {
            var (cx, cz) = map.WorldToCell(p.x, p.y);
            if (segA.Length == 0) return fallbackInside(cx, cz) ? 4f : -4f;

            int centerGx = Math.Clamp(cx + GridPad, 0, gridW - 1);
            int centerGz = Math.Clamp(cz + GridPad, 0, gridH - 1);
            int minGx = Math.Max(0, centerGx - searchRadius);
            int maxGx = Math.Min(gridW - 1, centerGx + searchRadius);
            int minGz = Math.Max(0, centerGz - searchRadius);
            int maxGz = Math.Min(gridH - 1, centerGz + searchRadius);

            int stamp = ++stampId;
            if (stamp == int.MaxValue)
            {
                Array.Clear(visitedStamp, 0, visitedStamp.Length);
                stamp = stampId = 1;
            }

            float bestDistSq = float.MaxValue;
            Vector2 bestClosest = p;
            Vector2 bestNormal = Vector2.up;
            bool found = false;

            for (int gz = minGz; gz <= maxGz; gz++)
            {
                int row = gz * gridW;
                for (int gx = minGx; gx <= maxGx; gx++)
                {
                    int cIdx = row + gx;
                    int end = cellStart[cIdx + 1];
                    for (int k = cellStart[cIdx]; k < end; k++)
                    {
                        int s = cellSegIndices[k];
                        if (visitedStamp[s] == stamp) continue;
                        visitedStamp[s] = stamp;

                        Vector2 a = segA[s];
                        Vector2 ab = segAB[s];
                        float invLenSq = segInvLenSq[s];
                        float t = invLenSq > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) * invLenSq) : 0f;
                        Vector2 q = a + ab * t;
                        float dSq = (p - q).sqrMagnitude;
                        if (dSq < bestDistSq)
                        {
                            bestDistSq = dSq;
                            bestClosest = q;
                            bestNormal = t <= 1e-4f ? segVertNormA[s]
                                : t >= 1f - 1e-4f ? segVertNormB[s]
                                : segNorm[s];
                            found = true;
                        }
                    }
                }
            }

            if (!found) return fallbackInside(cx, cz) ? 4f : -4f;
            float sign = Vector2.Dot(p - bestClosest, bestNormal) >= 0f ? 1f : -1f;
            return sign * Mathf.Sqrt(bestDistSq);
        }
    }

    sealed class DisplacedWallGrid
    {
        const int GridPad = 3;

        struct SegRef
        {
            public int LoopIdx;
            public int SegIdx;
        }

        readonly SegRef[] segRefs;
        readonly int[] cellStart;
        readonly int[] cellSegIndices;
        readonly int gridW;
        readonly int gridH;
        readonly int[] visitedStamp;
        int stampId;

        public DisplacedWallGrid(CaveMap map, IReadOnlyList<CaveWallLoop> loops)
        {
            gridW = map.Width + GridPad * 2;
            gridH = map.Height + GridPad * 2;
            int totalCells = gridW * gridH;

            int totalSegs = 0;
            for (int l = 0; l < loops.Count; l++)
                totalSegs += loops[l].Outline.Length;

            segRefs = new SegRef[totalSegs];
            visitedStamp = new int[totalSegs];
            cellStart = new int[totalCells + 1];

            if (totalSegs == 0)
            {
                cellSegIndices = Array.Empty<int>();
                return;
            }

            var cellBuckets = new List<int>[totalCells];
            int ringsCount = CaveTuningGame.WallRings;
            int segCursor = 0;

            for (int l = 0; l < loops.Count; l++)
            {
                var loop = loops[l];
                int n = loop.Outline.Length;
                for (int i = 0; i < n; i++)
                {
                    int next = (i + 1) % n;
                    float minX = float.MaxValue, maxX = float.MinValue;
                    float minZ = float.MaxValue, maxZ = float.MinValue;
                    for (int r = 0; r < ringsCount; r++)
                    {
                        Vector3 p0 = loop.Rings[i, r];
                        Vector3 p1 = loop.Rings[next, r];
                        if (p0.x < minX) minX = p0.x; if (p0.x > maxX) maxX = p0.x;
                        if (p0.z < minZ) minZ = p0.z; if (p0.z > maxZ) maxZ = p0.z;
                        if (p1.x < minX) minX = p1.x; if (p1.x > maxX) maxX = p1.x;
                        if (p1.z < minZ) minZ = p1.z; if (p1.z > maxZ) maxZ = p1.z;
                    }

                    int s = segCursor++;
                    segRefs[s] = new SegRef { LoopIdx = l, SegIdx = i };

                    var (ax, az) = map.WorldToCell(minX, minZ);
                    var (bx, bz) = map.WorldToCell(maxX, maxZ);
                    int minGx = Math.Clamp(ax - 1 + GridPad, 0, gridW - 1);
                    int maxGx = Math.Clamp(bx + 1 + GridPad, 0, gridW - 1);
                    int minGz = Math.Clamp(az - 1 + GridPad, 0, gridH - 1);
                    int maxGz = Math.Clamp(bz + 1 + GridPad, 0, gridH - 1);
                    for (int gz = minGz; gz <= maxGz; gz++)
                    {
                        int row = gz * gridW;
                        for (int gx = minGx; gx <= maxGx; gx++)
                        {
                            int cIdx = row + gx;
                            var bucket = cellBuckets[cIdx];
                            if (bucket == null) cellBuckets[cIdx] = bucket = new List<int>(4);
                            bucket.Add(s);
                        }
                    }
                }
            }

            int totalRefs = 0;
            for (int c = 0; c < totalCells; c++)
            {
                cellStart[c] = totalRefs;
                if (cellBuckets[c] != null) totalRefs += cellBuckets[c].Count;
            }
            cellStart[totalCells] = totalRefs;

            cellSegIndices = new int[totalRefs];
            int writePos = 0;
            for (int c = 0; c < totalCells; c++)
            {
                var bucket = cellBuckets[c];
                if (bucket == null) continue;
                for (int k = 0; k < bucket.Count; k++)
                    cellSegIndices[writePos++] = bucket[k];
            }
        }

        public bool QueryClosest(
            CaveMap map,
            IReadOnlyList<CaveWallLoop> loops,
            Vector2 targetXZ,
            Vector2 wantNormal,
            float heightY,
            float maxRange,
            out Vector3 hitPos,
            out Vector2 hitNormalXZ)
        {
            hitPos = new Vector3(targetXZ.x, heightY, targetXZ.y);
            hitNormalXZ = wantNormal;
            if (segRefs.Length == 0) return false;

            var (cx, cz) = map.WorldToCell(targetXZ.x, targetXZ.y);
            int radius = Mathf.CeilToInt(maxRange / map.CellSize) + 1;
            int centerGx = Math.Clamp(cx + GridPad, 0, gridW - 1);
            int centerGz = Math.Clamp(cz + GridPad, 0, gridH - 1);
            int minGx = Math.Max(0, centerGx - radius);
            int maxGx = Math.Min(gridW - 1, centerGx + radius);
            int minGz = Math.Max(0, centerGz - radius);
            int maxGz = Math.Min(gridH - 1, centerGz + radius);

            int stamp = ++stampId;
            if (stamp == int.MaxValue)
            {
                Array.Clear(visitedStamp, 0, visitedStamp.Length);
                stamp = stampId = 1;
            }

            float bestDistSq = float.MaxValue;
            bool found = false;

            for (int gz = minGz; gz <= maxGz; gz++)
            {
                int row = gz * gridW;
                for (int gx = minGx; gx <= maxGx; gx++)
                {
                    int cIdx = row + gx;
                    int end = cellStart[cIdx + 1];
                    for (int k = cellStart[cIdx]; k < end; k++)
                    {
                        int s = cellSegIndices[k];
                        if (visitedStamp[s] == stamp) continue;
                        visitedStamp[s] = stamp;

                        var sr = segRefs[s];
                        var loop = loops[sr.LoopIdx];
                        int n = loop.Outline.Length;
                        int i = sr.SegIdx;
                        int next = (i + 1) % n;

                        Vector2 a = SampleRingXZAtY(loop, i, heightY);
                        Vector2 b = SampleRingXZAtY(loop, next, heightY);
                        Vector2 ab = b - a;
                        float lenSq = ab.sqrMagnitude;
                        if (lenSq < 1e-8f) continue;

                        Vector2 segN = new Vector2(ab.y, -ab.x) / Mathf.Sqrt(lenSq);
                        if (Vector2.Dot(segN, wantNormal) < 0.25f) continue;

                        float t = Mathf.Clamp01(Vector2.Dot(targetXZ - a, ab) / lenSq);
                        Vector2 p = a + ab * t;
                        float dSq = (p - targetXZ).sqrMagnitude;
                        if (dSq < bestDistSq)
                        {
                            bestDistSq = dSq;
                            hitPos = new Vector3(p.x, heightY, p.y);
                            hitNormalXZ = segN;
                            found = true;
                        }
                    }
                }
            }

            return found && bestDistSq <= maxRange * maxRange;
        }
    }

    sealed class CaveWallLayout
    {
        public int Width;
        public int Height;
        public float CellSize;
        public bool[] WalkableCells;
        public bool[] WaterCells;
        public bool[] WetCells;
        public bool[] RubbleCells;
        public bool[] NearWalkable;
        public float[] DistToWalkable;
        public float[] DistToRock;
        public float[] DistToWater;
        public float[] DistToDry;
        public bool[] ThinRockCells;
        public CaveFloorSlot[] CellFloorSlots;
        public bool HasWater;
        public readonly List<CaveWallLoop> Loops = new List<CaveWallLoop>();
        public LoopSpatialGrid WallOutlineGrid;
        public LoopSpatialGrid WallFootGrid;
        public LoopSpatialGrid TopWallGrid;
        public LoopSpatialGrid WaterShoreGrid;
        public DisplacedWallGrid DisplacedWalls;

        public bool IsWalkable(int x, int z) =>
            (uint)x < (uint)Width && (uint)z < (uint)Height && WalkableCells[z * Width + x];

        public bool IsWater(int x, int z) =>
            (uint)x < (uint)Width && (uint)z < (uint)Height && WaterCells[z * Width + x];
    }

    sealed class CaveMeshScratch
    {
        public MeshBuilder[] FloorBuilders;
        public readonly MeshBuilder WaterBuilder = new MeshBuilder();
        public readonly MeshBuilder WallBuilder = new MeshBuilder();
        public readonly MeshBuilder WetWallBuilder = new MeshBuilder();
        public readonly MeshBuilder CeilBuilder = new MeshBuilder();

        public bool[] ActiveVerts = Array.Empty<bool>();
        public float[] DOutline = Array.Empty<float>();
        public float[] DTop = Array.Empty<float>();
        public float[] DFoot = Array.Empty<float>();
        public float[] DWater = Array.Empty<float>();
        public float[] RoofY = Array.Empty<float>();
        public float[] FloorY = Array.Empty<float>();

        public int[] CeilVerts = Array.Empty<int>();
        public int[] WaterVerts = Array.Empty<int>();
        public int[][] FloorVerts;
        public bool[] HasFloor = Array.Empty<bool>();

        public readonly Dictionary<long, int> DryWallVerts = new Dictionary<long, int>(512);
        public readonly Dictionary<long, int> WetWallVerts = new Dictionary<long, int>(512);

        public void EnsureFloorSlotCount(int slots)
        {
            if (FloorBuilders != null && FloorBuilders.Length == slots) return;
            FloorBuilders = new MeshBuilder[slots];
            FloorVerts = new int[slots][];
            HasFloor = new bool[slots];
            for (int i = 0; i < slots; i++)
            {
                FloorBuilders[i] = new MeshBuilder();
                FloorVerts[i] = Array.Empty<int>();
            }
        }

        public void EnsurePadBuffers(int padCount)
        {
            if (ActiveVerts.Length >= padCount) return;
            ActiveVerts = new bool[padCount];
            DOutline = new float[padCount];
            DTop = new float[padCount];
            DFoot = new float[padCount];
            DWater = new float[padCount];
            RoofY = new float[padCount];
            FloorY = new float[padCount];
        }

        public void EnsureVertCaches(int vertCount, int slots)
        {
            EnsureFloorSlotCount(slots);
            if (CeilVerts.Length < vertCount)
            {
                CeilVerts = new int[vertCount];
                WaterVerts = new int[vertCount];
                for (int i = 0; i < slots; i++)
                    FloorVerts[i] = new int[vertCount];
            }
            FillInt(CeilVerts, vertCount, -1);
            FillInt(WaterVerts, vertCount, -1);
            for (int i = 0; i < slots; i++)
                FillInt(FloorVerts[i], vertCount, -1);
        }

        static void FillInt(int[] arr, int count, int value)
        {
            for (int i = 0; i < count; i++) arr[i] = value;
        }

        public void ClearBuilders()
        {
            for (int i = 0; i < FloorBuilders.Length; i++) FloorBuilders[i].Clear();
            WaterBuilder.Clear();
            WallBuilder.Clear();
            WetWallBuilder.Clear();
            CeilBuilder.Clear();
        }
    }

    static readonly Dictionary<string, Material> CaveMaterialCache = new Dictionary<string, Material>();
    static readonly Dictionary<string, Material> RockPropMaterialCache = new Dictionary<string, Material>();
    static readonly Dictionary<string, GameObject> RockPropPrefabCache = new Dictionary<string, GameObject>();
    static readonly Dictionary<string, Bounds> RockPropBoundsCache = new Dictionary<string, Bounds>();
    static readonly HashSet<string> WarnedMissingCaveAssets = new HashSet<string>();

    Material caveWetWallMat;
    CaveWallLayout caveWallLayout;
    CaveMeshScratch caveMeshScratch;

    static void PruneCaveStaticCaches()
    {
        PruneDeadDict(CaveMaterialCache);
        PruneDeadDict(RockPropMaterialCache);
        if (RockPropPrefabCache.Count > 0)
        {
            var dead = new List<string>();
            foreach (var kv in RockPropPrefabCache)
                if (!kv.Value) dead.Add(kv.Key);
            for (int i = 0; i < dead.Count; i++)
            {
                RockPropPrefabCache.Remove(dead[i]);
                RockPropBoundsCache.Remove(dead[i]);
            }
        }
    }

    static void PruneDeadDict<T>(Dictionary<string, T> dict) where T : UnityEngine.Object
    {
        if (dict.Count == 0) return;
        var dead = new List<string>();
        foreach (var kv in dict)
            if (!kv.Value) dead.Add(kv.Key);
        for (int i = 0; i < dead.Count; i++)
            dict.Remove(dead[i]);
    }

    // ---------- Cave materials from Terceros/Cueva ----------

    static Texture2D LoadCaveTexture(string resourcePath)
    {
        var tex = Resources.Load<Texture2D>(resourcePath);
        if (!tex && WarnedMissingCaveAssets.Add(resourcePath))
            Debug.LogWarning($"Falta textura de cueva en Resources/{resourcePath}; se usa color plano.");
        return tex;
    }

    static Texture2D LoadCaveDiffuse(string folder, string id)
    {
        string diffPath = $"{folder}/{id}_diff_2k";
        var diff = Resources.Load<Texture2D>(diffPath);
        if (diff) return diff;
        string colPath = $"{folder}/{id}_col_2k";
        var col = Resources.Load<Texture2D>(colPath);
        if (col) return col;
        if (WarnedMissingCaveAssets.Add(diffPath))
            Debug.LogWarning($"Falta textura difusa de cueva en Resources/{diffPath} (o _col_2k); se usa color plano.");
        return null;
    }

    static Texture2D LoadCaveHeight(string folder, string id)
    {
        string dispPath = $"{folder}/{id}_disp_2k";
        var disp = Resources.Load<Texture2D>(dispPath);
        if (disp) return disp;
        string heightPath = $"{folder}/{id}_height_2k";
        var height = Resources.Load<Texture2D>(heightPath);
        if (height) return height;
        if (WarnedMissingCaveAssets.Add(dispPath))
            Debug.LogWarning($"Falta mapa de altura de cueva en Resources/{dispPath} (o _height_2k); se omite parallax.");
        return null;
    }

    static Material CreateCaveRockMaterial(string cacheKey, string textureId, Color tintColor, Color fallbackColor, float metallic, Color glow, float smoothness)
    {
        if (CaveMaterialCache.TryGetValue(cacheKey, out var cached) && cached)
            return cached;

        string folder = $"Terceros/Cueva/texturas/{textureId}";
        var baseTex = LoadCaveDiffuse(folder, textureId);
        var normalTex = LoadCaveTexture($"{folder}/{textureId}_nor_gl_2k");
        var aoTex = LoadCaveTexture($"{folder}/{textureId}_ao_2k");
        var heightTex = LoadCaveHeight(folder, textureId);

        Color color = baseTex ? tintColor : fallbackColor;
        // Clone the pipeline's URP Lit material via MaterialFor, matching CombatFx.Transparent.
        // shortcut: the roughness map is unused because URP Lit wants smoothness in an alpha channel; upgrade with a packed mask if it looks too flat.
        var m = new Material(MaterialFor(Color.white, metallic, glow, false, null, smoothness))
        {
            name = $"MatCueva_{cacheKey}",
            color = color,
        };
        m.SetFloat("_Smoothness", smoothness);
        if (baseTex) m.SetTexture("_BaseMap", baseTex);
        if (normalTex)
        {
            m.SetTexture("_BumpMap", normalTex);
            m.SetFloat("_BumpScale", CaveTuningGame.RockNormalStrength);
            m.EnableKeyword("_NORMALMAP");
        }
        if (aoTex)
        {
            m.SetTexture("_OcclusionMap", aoTex);
            m.SetFloat("_OcclusionStrength", 1f);
        }
        if (heightTex)
        {
            m.SetTexture("_ParallaxMap", heightTex);
            m.SetFloat("_Parallax", CaveTuningGame.ParallaxStrength);
            m.EnableKeyword("_PARALLAXMAP");
        }

        CaveMaterialCache[cacheKey] = m;
        return m;
    }

    static Material CreateCaveWaterMaterial()
    {
        if (CaveMaterialCache.TryGetValue("CaveWater", out var cached) && cached)
            return cached;

        // URP Lit alpha-blended transparent surface matching CombatFx.Transparent so the sloped bed reads softly beneath.
        var m = new Material(MaterialFor(Color.white, 0f, Color.black, false, null, CaveTuningGame.WaterSmoothness))
        {
            name = "MatCueva_Agua",
            color = CaveTuningGame.WaterColor,
        };
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Metallic", 0.25f);
        m.SetFloat("_Smoothness", CaveTuningGame.WaterSmoothness);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        CaveMaterialCache["CaveWater"] = m;
        return m;
    }

    void InitCaveMaterials()
    {
        if (!OutingUsesCave) return;
        caveFloorMats = new[]
        {
            CreateCaveRockMaterial("FloorBare", "rocks_ground_02", CaveTuningGame.FloorRockTint, CaveTuningGame.FloorColor, 0f, Color.black, CaveTuningGame.RockSmoothness),
            CreateCaveRockMaterial("FloorFungus", "rocks_ground_02", CaveTuningGame.FungusFloorTint, CaveTuningGame.FungusFloorColor, 0f, Color.black, CaveTuningGame.RockSmoothness),
            CreateCaveRockMaterial("FloorCrystal", "rocks_ground_02", CaveTuningGame.CrystalFloorTint, CaveTuningGame.CrystalFloorColor, 0.1f, CaveTuningGame.CrystalFloorColor * 0.12f, 0.38f),
            CreateCaveRockMaterial("FloorMossWet", "mossy_rock", CaveTuningGame.WetRockTint, CaveTuningGame.MossFloorColor, 0f, Color.black, CaveTuningGame.WetRockSmoothness),
            CreateCaveRockMaterial("FloorRubble", "rocks_ground_05", CaveTuningGame.RubbleFloorTint, CaveTuningGame.RubbleFloorColor, 0f, Color.black, CaveTuningGame.RockSmoothness),
            CreateCaveRockMaterial("FloorBarePatch", "rocks_ground_02", CaveTuningGame.FloorPatchTint, CaveTuningGame.FloorColor * 0.85f, 0f, Color.black, CaveTuningGame.RockSmoothness),
        };
        caveWaterMat = CreateCaveWaterMaterial();
        caveWallMat = CreateCaveRockMaterial("WallDarkRock", "dark_rock", CaveTuningGame.WallRockTint, CaveTuningGame.RockColor, 0f, Color.black, CaveTuningGame.RockSmoothness);
        caveWetWallMat = CreateCaveRockMaterial("WallMossyRock", "mossy_rock", CaveTuningGame.WetRockTint, CaveTuningGame.MossFloorColor, 0f, Color.black, CaveTuningGame.WetRockSmoothness);
        caveCeilMat = CreateCaveRockMaterial("CeilDarkRock", "dark_rock", CaveTuningGame.CeilingRockTint, CaveTuningGame.CeilingColor, 0f, Color.black, CaveTuningGame.RockSmoothness);
    }

    internal static Material MaterialForRockModel(string modelId)
    {
        if (RockPropMaterialCache.TryGetValue(modelId, out var cached) && cached)
            return cached;

        string folder = $"Terceros/Cueva/modelos/{modelId}/textures";
        var baseTex = LoadCaveDiffuse(folder, modelId);
        var normalTex = LoadCaveTexture($"{folder}/{modelId}_nor_gl_2k");

        Color color = baseTex ? CaveTuningGame.RockPropTint : CaveTuningGame.RockColor;
        // shortcut: the roughness map is unused because URP Lit wants smoothness in an alpha channel; upgrade with a packed mask if it looks too flat.
        var m = new Material(MaterialFor(Color.white, 0f, Color.black, false, null, CaveTuningGame.RockSmoothness))
        {
            name = $"MatProp_{modelId}",
            color = color,
            enableInstancing = true,
        };
        m.SetFloat("_Smoothness", CaveTuningGame.RockSmoothness);
        if (baseTex) m.SetTexture("_BaseMap", baseTex);
        if (normalTex)
        {
            m.SetTexture("_BumpMap", normalTex);
            m.SetFloat("_BumpScale", CaveTuningGame.RockNormalStrength);
            m.EnableKeyword("_NORMALMAP");
        }

        RockPropMaterialCache[modelId] = m;
        return m;
    }

    internal static GameObject LoadRockModelPrefab(string modelId)
    {
        if (RockPropPrefabCache.TryGetValue(modelId, out var cached) && cached)
            return cached;

        string path = $"Terceros/Cueva/modelos/{modelId}/{modelId}_2k";
        var prefab = Resources.Load<GameObject>(path);
        if (!prefab && WarnedMissingCaveAssets.Add(path))
            Debug.LogWarning($"Falta modelo de roca en Resources/{path}; se usa geometría procedural.");
        RockPropPrefabCache[modelId] = prefab;
        if (prefab)
            RockPropBoundsCache[modelId] = MeasurePrefabLocalBounds(prefab);
        return prefab;
    }

    static Bounds MeasurePrefabLocalBounds(GameObject root)
    {
        var filters = root.GetComponentsInChildren<MeshFilter>(true);
        var b = new Bounds();
        bool hasAny = false;
        var rootInv = root.transform.worldToLocalMatrix;
        for (int i = 0; i < filters.Length; i++)
        {
            var mf = filters[i];
            if (!mf.sharedMesh) continue;
            var mb = mf.sharedMesh.bounds;
            var mat = rootInv * mf.transform.localToWorldMatrix;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3(sx, sy, sz));
                Vector3 lc = mat.MultiplyPoint3x4(c);
                if (!hasAny) { b = new Bounds(lc, Vector3.zero); hasAny = true; }
                else b.Encapsulate(lc);
            }
        }
        return hasAny ? b : new Bounds(Vector3.zero, Vector3.one);
    }

    // ---------- Deterministic seeded value noise ----------

    static float CaveHash3(int seed, int x, int y, int z)
    {
        unchecked
        {
            uint h = (uint)seed * 374761393u + (uint)x * 668265263u + (uint)y * 2147483647u + (uint)z * 1274126177u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffffu) / 65535f;
        }
    }

    static float CaveNoise2D(int seed, float x, float z)
    {
        int x0 = Mathf.FloorToInt(x);
        int z0 = Mathf.FloorToInt(z);
        float tx = x - x0;
        float tz = z - z0;
        tx = tx * tx * (3f - 2f * tx);
        tz = tz * tz * (3f - 2f * tz);

        float c00 = CaveHash3(seed, x0, 0, z0);
        float c10 = CaveHash3(seed, x0 + 1, 0, z0);
        float c01 = CaveHash3(seed, x0, 0, z0 + 1);
        float c11 = CaveHash3(seed, x0 + 1, 0, z0 + 1);

        return Mathf.Lerp(Mathf.Lerp(c00, c10, tx), Mathf.Lerp(c01, c11, tx), tz);
    }

    static float CaveNoise3D(int seed, float x, float y, float z)
    {
        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        int z0 = Mathf.FloorToInt(z);
        float tx = x - x0;
        float ty = y - y0;
        float tz = z - z0;
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);
        tz = tz * tz * (3f - 2f * tz);

        float c000 = CaveHash3(seed, x0, y0, z0);
        float c100 = CaveHash3(seed, x0 + 1, y0, z0);
        float c010 = CaveHash3(seed, x0, y0 + 1, z0);
        float c110 = CaveHash3(seed, x0 + 1, y0 + 1, z0);
        float c001 = CaveHash3(seed, x0, y0, z0 + 1);
        float c101 = CaveHash3(seed, x0 + 1, y0, z0 + 1);
        float c011 = CaveHash3(seed, x0, y0 + 1, z0 + 1);
        float c111 = CaveHash3(seed, x0 + 1, y0 + 1, z0 + 1);

        float x00 = Mathf.Lerp(c000, c100, tx);
        float x10 = Mathf.Lerp(c010, c110, tx);
        float x01 = Mathf.Lerp(c001, c101, tx);
        float x11 = Mathf.Lerp(c011, c111, tx);
        return Mathf.Lerp(Mathf.Lerp(x00, x10, ty), Mathf.Lerp(x01, x11, ty), tz);
    }

    // ---------- Precomputed BFS distance fields, cell masks, and floor slots ----------

    static readonly int[] BfsDx4 = { 1, -1, 0, 0 };
    static readonly int[] BfsDz4 = { 0, 0, 1, -1 };

    static void ComputeBfsDistanceTransform(int w, int h, float cellSize, bool[] isSeed, float[] outDist)
    {
        int total = w * h;
        var seedX = new int[total];
        var seedZ = new int[total];
        var qx = new int[total];
        var qz = new int[total];
        // A cell can be relaxed more than once, so the queue is a ring where each cell waits at most once.
        var queued = new bool[total];
        int head = 0, tail = 0, count = 0;

        for (int z = 0; z < h; z++)
        {
            int row = z * w;
            for (int x = 0; x < w; x++)
            {
                int idx = row + x;
                if (isSeed[idx])
                {
                    seedX[idx] = x;
                    seedZ[idx] = z;
                    outDist[idx] = 0f;
                    qx[tail] = x;
                    qz[tail] = z;
                    tail = (tail + 1) % total;
                    queued[idx] = true;
                    count++;
                }
                else
                {
                    seedX[idx] = -1;
                    outDist[idx] = 100f;
                }
            }
        }

        while (count > 0)
        {
            int cx = qx[head];
            int cz = qz[head];
            head = (head + 1) % total;
            count--;
            int cIdx = cz * w + cx;
            queued[cIdx] = false;
            int sx = seedX[cIdx];
            int sz = seedZ[cIdx];

            for (int d = 0; d < 4; d++)
            {
                int nx = cx + BfsDx4[d];
                int nz = cz + BfsDz4[d];
                if ((uint)nx >= (uint)w || (uint)nz >= (uint)h) continue;
                int nIdx = nz * w + nx;
                int ddx = nx - sx;
                int ddz = nz - sz;
                float dist = Mathf.Sqrt(ddx * ddx + ddz * ddz) * cellSize;
                if (seedX[nIdx] < 0 || dist + 1e-4f < outDist[nIdx])
                {
                    seedX[nIdx] = sx;
                    seedZ[nIdx] = sz;
                    outDist[nIdx] = dist;
                    if (queued[nIdx]) continue;
                    queued[nIdx] = true;
                    qx[tail] = nx;
                    qz[tail] = nz;
                    tail = (tail + 1) % total;
                    count++;
                }
            }
        }
    }

    static float SampleDistanceFieldBilinear(float[] field, CaveMap map, CaveWallLayout layout, float wx, float wz)
    {
        float cxF = wx / layout.CellSize + map.Entrance.X;
        float czF = wz / layout.CellSize + map.Entrance.Z;
        int w = layout.Width, h = layout.Height;
        int x0 = Math.Clamp(Mathf.FloorToInt(cxF), 0, w - 1);
        int z0 = Math.Clamp(Mathf.FloorToInt(czF), 0, h - 1);
        int x1 = Math.Min(x0 + 1, w - 1);
        int z1 = Math.Min(z0 + 1, h - 1);
        float tx = Mathf.Clamp01(cxF - x0);
        float tz = Mathf.Clamp01(czF - z0);
        float d00 = field[z0 * w + x0];
        float d10 = field[z0 * w + x1];
        float d01 = field[z1 * w + x0];
        float d11 = field[z1 * w + x1];
        return Mathf.Lerp(Mathf.Lerp(d00, d10, tx), Mathf.Lerp(d01, d11, tx), tz);
    }

    static void BuildCellMasks(CaveMap map, out bool[] wetCells, out bool[] rubbleCells)
    {
        int w = map.Width, h = map.Height;
        wetCells = new bool[w * h];
        rubbleCells = new bool[w * h];

        void MarkArea(bool[] mask, int cx, int cz, int radius)
        {
            for (int dz = -radius; dz <= radius; dz++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                int nx = cx + dx, nz = cz + dz;
                if (map.InBounds(nx, nz)) mask[nz * w + nx] = true;
            }
        }

        for (int z = 0; z < h; z++)
        {
            for (int x = 0; x < w; x++)
            {
                if (map.Cell(x, z) == CaveCell.Water) MarkArea(wetCells, x, z, 1);
                var b = map.Biome(x, z);
                if (b == CaveBiome.Moss) wetCells[z * w + x] = true;
                else if (b == CaveBiome.Rubble) rubbleCells[z * w + x] = true;
            }
        }

        for (int i = 0; i < map.Features.Count; i++)
        {
            var f = map.Features[i];
            if (f.Kind != CaveFeatureKind.DripPool && f.Kind != CaveFeatureKind.FallenRocks) continue;
            bool isDrip = f.Kind == CaveFeatureKind.DripPool;
            var targetMask = isDrip ? wetCells : rubbleCells;
            if (f.Cells.Count > 0)
            {
                for (int c = 0; c < f.Cells.Count; c++)
                    MarkArea(targetMask, f.Cells[c].X, f.Cells[c].Z, 1);
            }
            else
            {
                MarkArea(targetMask, f.X, f.Z, 1);
            }
        }
    }

    static CaveFloorSlot FloorSlotAt(CaveMap map, CaveWallLayout layout, int cx, int cz)
    {
        if (!map.InBounds(cx, cz)) return CaveFloorSlot.Bare;
        int idx = cz * map.Width + cx;
        if (layout.WetCells[idx]) return CaveFloorSlot.MossWet;
        if (layout.RubbleCells[idx]) return CaveFloorSlot.Rubble;
        switch (map.Biome(cx, cz))
        {
            case CaveBiome.Fungus: return CaveFloorSlot.Fungus;
            case CaveBiome.Crystal: return CaveFloorSlot.Crystal;
            case CaveBiome.Moss: return CaveFloorSlot.MossWet;
            case CaveBiome.Rubble: return CaveFloorSlot.Rubble;
            default:
                var (wx, wz) = map.CellToWorld(cx, cz);
                float patch = CaveNoise2D(map.Seed + 404, wx * CaveTuningGame.FloorPatchNoiseFreq, wz * CaveTuningGame.FloorPatchNoiseFreq);
                return patch > CaveTuningGame.FloorPatchThreshold ? CaveFloorSlot.BarePatch : CaveFloorSlot.Bare;
        }
    }

    // ---------- Wall constraints, 3D multi-scale rock noise, and horseshoe arch/dome heightfields ----------

    static float LocalApexHeight(CaveMap map, float wx, float wz, out float chamberWeight)
    {
        float pNoise = CaveNoise2D(map.Seed + 101, wx * 0.14f, wz * 0.14f);
        float passageH = Mathf.Lerp(CaveTuningGame.PassageCeilingMin + 0.22f, CaveTuningGame.PassageCeilingMax - 0.10f, pNoise);
        float bestH = passageH;
        chamberWeight = 0f;

        for (int i = 0; i < map.Chambers.Count; i++)
        {
            var ch = map.Chambers[i];
            var (cx, cz) = map.CellToWorld(ch.X, ch.Z);
            float chRadius = Mathf.Max(1.5f, ch.Radius * map.CellSize);
            float rOuter = (ch.Giant ? chRadius * (1f + CaveTuning.ChamberNoiseAmplitude) : chRadius) + CaveTuningGame.ChamberTransitionMetres;
            float dx = wx - cx, dz = wz - cz;
            float distSq = dx * dx + dz * dz;
            if (distSq >= rOuter * rOuter) continue;

            float peakH = ch.Giant
                ? Mathf.Lerp(CaveTuningGame.GiantCeilingMin, CaveTuningGame.GiantCeilingMax, CaveHash3(map.Seed, ch.Id, 0, 917))
                : Mathf.Lerp(CaveTuningGame.ChamberCeilingMin, CaveTuningGame.ChamberCeilingMax,
                    Mathf.InverseLerp(CaveTuningGame.ChamberCeilingRefMinRadius, CaveTuningGame.ChamberCeilingRefMaxRadius, ch.Radius));
            float u = Mathf.Sqrt(distSq) / rOuter;
            float dome = Mathf.Cos(u * Mathf.PI * 0.5f);
            dome *= dome;
            if (dome > chamberWeight) chamberWeight = dome;
            float h = Mathf.Lerp(passageH, peakH, dome);
            if (h > bestH) bestH = h;
        }

        return bestH;
    }

    static float WallTopHeightAt(CaveMap map, float wx, float wz)
    {
        float apexH = LocalApexHeight(map, wx, wz, out _);
        return Mathf.Max(CaveTuningGame.WallTopMinHeight, apexH * CaveTuningGame.WallTopShare);
    }

    static float SampleRockDisplacement3D(int seed, Vector3 p)
    {
        float nLarge = (CaveNoise3D(seed + 311, p.x / CaveTuningGame.NoiseLargeMetres, p.y / CaveTuningGame.NoiseLargeMetres, p.z / CaveTuningGame.NoiseLargeMetres) * 2f - 1f) * CaveTuningGame.NoiseLargeAmplitude;
        float nMed = (CaveNoise3D(seed + 313, p.x / CaveTuningGame.NoiseMediumMetres, p.y / CaveTuningGame.NoiseMediumMetres, p.z / CaveTuningGame.NoiseMediumMetres) * 2f - 1f) * CaveTuningGame.NoiseMediumAmplitude;
        float nSmall = (CaveNoise3D(seed + 317, p.x / CaveTuningGame.NoiseSmallMetres, p.y / CaveTuningGame.NoiseSmallMetres, p.z / CaveTuningGame.NoiseSmallMetres) * 2f - 1f) * CaveTuningGame.NoiseSmallAmplitude;
        float rSample = CaveNoise3D(seed + 331, p.x / CaveTuningGame.NoiseRidgeMetres, p.y / CaveTuningGame.NoiseRidgeMetres, p.z / CaveTuningGame.NoiseRidgeMetres) * 2f - 1f;
        float ridge = 1f - Mathf.Abs(rSample);
        float nRidge = (ridge * ridge * 2f - 1f) * CaveTuningGame.NoiseRidgeAmplitude;
        return nLarge + nMed + nSmall + nRidge;
    }

    static float DistanceToRockCellBox(CaveMap map, CaveWallLayout layout, float wx, float wz)
    {
        var (cx, cz) = map.WorldToCell(wx, wz);
        if (layout != null)
        {
            if (!layout.IsWalkable(cx, cz)) return 0f;
            float bfs = layout.DistToRock[cz * layout.Width + cx];
            if (bfs >= 1.6f * layout.CellSize) return bfs;
        }
        else if (!map.Walkable(cx, cz))
        {
            return 0f;
        }

        float half = map.CellSize * 0.5f;
        float bestSq = float.MaxValue;
        for (int dz = -1; dz <= 1; dz++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int nx = cx + dx, nz = cz + dz;
            bool walk = layout != null ? layout.IsWalkable(nx, nz) : map.Walkable(nx, nz);
            if (walk) continue;
            var (rx, rz) = map.CellToWorld(nx, nz);
            float qx = Mathf.Clamp(wx, rx - half, rx + half);
            float qz = Mathf.Clamp(wz, rz - half, rz + half);
            float dSq = (wx - qx) * (wx - qx) + (wz - qz) * (wz - qz);
            if (dSq < bestSq) bestSq = dSq;
        }
        return bestSq < float.MaxValue ? Mathf.Sqrt(bestSq) : 2f;
    }

    static float RoofSurfaceHeight(CaveMap map, CaveWallLayout layout, float wx, float wz)
    {
        float dTop;
        if (layout?.TopWallGrid != null)
        {
            float bfsRock = SampleDistanceFieldBilinear(layout.DistToRock, map, layout, wx, wz);
            float bfsWalk = SampleDistanceFieldBilinear(layout.DistToWalkable, map, layout, wx, wz);
            if (bfsRock >= 3.8f) dTop = bfsRock - 0.5f;
            else if (bfsWalk >= 2.8f) dTop = -(bfsWalk - 0.5f);
            else dTop = layout.TopWallGrid.SignedDistance(map, new Vector2(wx, wz), (cx, cz) => layout.IsWalkable(cx, cz), 3);
        }
        else
        {
            dTop = 1f;
        }
        return RoofSurfaceHeightFromDistances(map, layout, wx, wz, dTop);
    }

    static float RoofSurfaceHeightFromDistances(CaveMap map, CaveWallLayout layout, float wx, float wz, float dTop)
    {
        float apexH = LocalApexHeight(map, wx, wz, out float chamberWeight);
        float wallTopH = Mathf.Max(CaveTuningGame.WallTopMinHeight, apexH * CaveTuningGame.WallTopShare);
        float archSpan = Mathf.Lerp(CaveTuningGame.PassageArchSpan, CaveTuningGame.ChamberArchSpan, chamberWeight);

        float u = Mathf.Clamp01(dTop / Mathf.Max(0.2f, archSpan));
        // Half-ellipse profile: vertical spring at top wall ring (u = 0) rounding smoothly to apex (u = 1).
        float arch = Mathf.Sqrt(Mathf.Max(0f, 1f - (1f - u) * (1f - u)));
        float baseY = Mathf.Lerp(wallTopH, apexH, arch);

        float rockDisp = SampleRockDisplacement3D(map.Seed, new Vector3(wx, baseY, wz));
        float verticalScale = Mathf.Lerp(0.26f, 0.62f, chamberWeight) * Mathf.Lerp(0.25f, 1f, arch);

        float stalactite = 0f;
        if (chamberWeight > 0.02f && arch > 0.05f)
        {
            float sr = 1f - Mathf.Abs(CaveNoise3D(
                map.Seed + 809,
                wx / CaveTuningGame.StalactiteRidgeMetres,
                baseY / CaveTuningGame.StalactiteRidgeMetres,
                wz / CaveTuningGame.StalactiteRidgeMetres) * 2f - 1f);
            stalactite = sr * sr * sr * CaveTuningGame.StalactiteDropMax * chamberWeight * arch;
        }

        float rawY = baseY + rockDisp * verticalScale - stalactite;

        float distToRock = DistanceToRockCellBox(map, layout, wx, wz);
        float edgeFloor = Mathf.Max(CaveTuningGame.WallTopMinHeight - 0.06f, wallTopH - 0.10f);
        float standT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distToRock / CaveTuningGame.MinCeilingWallClearance));
        float minAllowed = Mathf.Lerp(edgeFloor, CaveTuningGame.MinCeilingHeight, standT);

        float knee = minAllowed + 0.20f;
        float y = rawY < knee
            ? knee - 0.20f * (float)Math.Tanh((knee - rawY) / 0.20f)
            : rawY;

        if (distToRock >= CaveTuningGame.MinCeilingWallClearance - 1e-4f)
            y = Mathf.Max(y, CaveTuningGame.MinCeilingHeight);
        return y;
    }

    float FloorSurfaceHeight(CaveMap map, float wx, float wz) =>
        FloorSurfaceHeight(map, caveWallLayout, wx, wz);

    static float FloorSurfaceHeight(CaveMap map, CaveWallLayout layout, float wx, float wz)
    {
        float dWater = -4f;
        if (layout != null && layout.HasWater && layout.WaterShoreGrid != null)
        {
            float bfsWater = SampleDistanceFieldBilinear(layout.DistToWater, map, layout, wx, wz);
            float bfsDry = SampleDistanceFieldBilinear(layout.DistToDry, map, layout, wx, wz);
            if (bfsWater >= 2.2f) dWater = -bfsWater;
            else if (bfsDry >= 2.2f) dWater = bfsDry;
            else dWater = layout.WaterShoreGrid.SignedDistance(map, new Vector2(wx, wz), (cx, cz) => layout.IsWater(cx, cz), 2);
        }

        float dFoot = 4f;
        if (layout?.WallFootGrid != null)
        {
            float bfsRock = SampleDistanceFieldBilinear(layout.DistToRock, map, layout, wx, wz);
            float bfsWalk = SampleDistanceFieldBilinear(layout.DistToWalkable, map, layout, wx, wz);
            if (bfsRock >= 2.6f) dFoot = bfsRock - 0.5f;
            else if (bfsWalk >= 2.6f) dFoot = -(bfsWalk - 0.5f);
            else dFoot = layout.WallFootGrid.SignedDistance(map, new Vector2(wx, wz), (cx, cz) => layout.IsWalkable(cx, cz), 3);
        }

        return FloorSurfaceHeightFromDistances(map, wx, wz, dWater, dFoot);
    }

    static float FloorSurfaceHeightFromDistances(CaveMap map, float wx, float wz, float dWater, float dFoot)
    {
        float rawUndul = (CaveNoise2D(map.Seed + 707, wx * 0.22f, wz * 0.22f) * 2f - 1f) * CaveTuningGame.FloorUndulation;
        // Fade floor undulation near water shores so dry ground sits cleanly above WaterSurfaceDrop.
        float dryShoreMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.15f, -0.75f, dWater));
        float undul = rawUndul * dryShoreMask;

        float wt = Mathf.Clamp01((dWater + 0.15f) / (CaveTuningGame.WaterShoreSlopeWidth + 0.15f));
        float smoothWt = wt * wt * (3f - 2f * wt);
        float baseFloor = Mathf.Lerp(undul, -CaveTuningGame.WaterBedDepth, smoothWt);

        float skirt = 0f;
        if (dFoot < CaveTuningGame.SkirtWidth)
        {
            float su = Mathf.Clamp01(1f - dFoot / CaveTuningGame.SkirtWidth);
            float skirtNoise = 0.65f + 0.35f * CaveNoise2D(map.Seed + 606, wx * 0.9f, wz * 0.9f);
            float dryMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, -0.05f, dWater));
            skirt = su * su * (3f - 2f * su) * CaveTuningGame.SkirtHeight * skirtNoise * dryMask;
        }

        return baseFloor + skirt;
    }

    static Vector2 GridCornerWorld(CaveMap map, int vx, int vz) =>
        new Vector2((vx - map.Entrance.X - 0.5f) * map.CellSize, (vz - map.Entrance.Z - 0.5f) * map.CellSize);

    static float RockThicknessBetweenWalkableAreas(CaveMap map, CaveWallLayout layout, Vector2 nearestWalkPt, Vector2 intoRockDir)
    {
        float half = map.CellSize * 0.5f;
        var (wcx, wcz) = map.WorldToCell(nearestWalkPt.x, nearestWalkPt.y);
        if (layout != null && (uint)wcx < (uint)layout.Width && (uint)wcz < (uint)layout.Height && !layout.ThinRockCells[wcz * layout.Width + wcx])
            return float.MaxValue;

        float minThickness = float.MaxValue;
        float maxCheck = CaveTuningGame.WallRecessMax * 2f;
        float maxCheckSq = maxCheck * maxCheck;

        for (int dz = -4; dz <= 4; dz++)
        {
            for (int dx = -4; dx <= 4; dx++)
            {
                int bx = wcx + dx, bz = wcz + dz;
                bool walk = layout != null ? layout.IsWalkable(bx, bz) : map.Walkable(bx, bz);
                if (!walk) continue;
                var (rx, rz) = map.CellToWorld(bx, bz);
                float qx = Mathf.Clamp(nearestWalkPt.x, rx - half, rx + half);
                float qz = Mathf.Clamp(nearestWalkPt.y, rz - half, rz + half);
                Vector2 delta = new Vector2(qx - nearestWalkPt.x, qz - nearestWalkPt.y);
                float dSq = delta.sqrMagnitude;
                if (dSq < 0.01f || dSq >= maxCheckSq || dSq >= minThickness * minThickness) continue;
                float dist = Mathf.Sqrt(dSq);
                if (Vector2.Dot(delta / dist, intoRockDir) <= 0.35f) continue;

                Vector2 mid = nearestWalkPt + delta * 0.5f;
                var (mx, mz) = map.WorldToCell(mid.x, mid.y);
                bool midWalk = layout != null ? layout.IsWalkable(mx, mz) : map.Walkable(mx, mz);
                if (midWalk) continue;

                minThickness = dist;
            }
        }

        return minThickness;
    }

    static float MaxRecessLimitAt(CaveMap map, CaveWallLayout layout, Vector2 nearestWalkPt, Vector2 intoRockDir)
    {
        float thickness = RockThicknessBetweenWalkableAreas(map, layout, nearestWalkPt, intoRockDir);
        if (thickness >= CaveTuningGame.WallRecessMax * 2f)
            return CaveTuningGame.WallRecessMax;
        return Mathf.Max(0.02f, thickness * CaveTuningGame.ThinRockRecessShare);
    }

    static Vector2 ConstrainPointToWallRule(CaveMap map, CaveWallLayout layout, Vector2 p, float heightY)
    {
        float half = map.CellSize * 0.5f;
        var (cx, cz) = map.WorldToCell(p.x, p.y);
        bool inWalkable = layout != null ? layout.IsWalkable(cx, cz) : map.Walkable(cx, cz);

        if (layout != null && (uint)cx < (uint)layout.Width && (uint)cz < (uint)layout.Height)
        {
            int cIdx = cz * layout.Width + cx;
            if (inWalkable && layout.DistToRock[cIdx] > 2.0f * layout.CellSize) return p;
            if (!inWalkable && layout.DistToWalkable[cIdx] > 3.0f * layout.CellSize)
            {
                // Still clamp back if somehow deep in rock; search radius 3 is needed only if >2 cells from walkable.
            }
        }

        float bestDistSq = float.MaxValue;
        Vector2 bestClosest = p;
        bool found = false;

        for (int dz = -2; dz <= 2; dz++)
        {
            for (int dx = -2; dx <= 2; dx++)
            {
                int nx = cx + dx, nz = cz + dz;
                bool nw = layout != null ? layout.IsWalkable(nx, nz) : map.Walkable(nx, nz);
                if (nw == inWalkable) continue;
                var (wx, wz) = map.CellToWorld(nx, nz);
                float qx = Mathf.Clamp(p.x, wx - half, wx + half);
                float qz = Mathf.Clamp(p.y, wz - half, wz + half);
                float dSq = (p.x - qx) * (p.x - qx) + (p.y - qz) * (p.y - qz);
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestClosest = new Vector2(qx, qz);
                    found = true;
                }
            }
        }

        if (!found)
        {
            for (int dz = -3; dz <= 3; dz++)
            {
                for (int dx = -3; dx <= 3; dx++)
                {
                    if (Mathf.Abs(dx) <= 2 && Mathf.Abs(dz) <= 2) continue;
                    int nx = cx + dx, nz = cz + dz;
                    bool nw = layout != null ? layout.IsWalkable(nx, nz) : map.Walkable(nx, nz);
                    if (nw == inWalkable) continue;
                    var (wx, wz) = map.CellToWorld(nx, nz);
                    float qx = Mathf.Clamp(p.x, wx - half, wx + half);
                    float qz = Mathf.Clamp(p.y, wz - half, wz + half);
                    float dSq = (p.x - qx) * (p.x - qx) + (p.y - qz) * (p.y - qz);
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        bestClosest = new Vector2(qx, qz);
                        found = true;
                    }
                }
            }
        }

        if (!found) return p;
        float dist = Mathf.Sqrt(bestDistSq);
        if (dist < 1e-6f) return p;

        float rawMax;
        if (inWalkable)
        {
            rawMax = heightY < CaveTuningGame.HeadClearHeight + 0.015f
                ? CaveTuningGame.WallIntrusionLow
                : CaveTuningGame.WallOverhangMax;
        }
        else
        {
            Vector2 intoRock = (p - bestClosest) / dist;
            rawMax = MaxRecessLimitAt(map, layout, bestClosest, intoRock);
        }

        float limit = Mathf.Max(0.01f, rawMax - 0.004f);
        if (dist <= limit) return p;
        return bestClosest + (p - bestClosest) * (limit / dist);
    }

    static float MeasureClearSpan(CaveMap map, CaveWallLayout layout, Vector2 startXZ, Vector2 inwardNormal)
    {
        const float Step = 0.25f;
        const float MaxProbe = 5.0f;
        for (float d = 0.25f; d <= MaxProbe; d += Step)
        {
            Vector2 p = startXZ + inwardNormal * d;
            var (cx, cz) = map.WorldToCell(p.x, p.y);
            bool walk = layout != null ? layout.IsWalkable(cx, cz) : map.Walkable(cx, cz);
            if (!walk) return d;
        }
        return MaxProbe;
    }

    struct GridBoundaryEdge
    {
        public int Vx0, Vz0, Vx1, Vz1;
        public int InX, InZ;
        public int OutX, OutZ;
    }

    static List<(List<Vector2> pts, List<(int X, int Z)> inCells, List<(int X, int Z)> outCells)> ExtractBoundaryLoops(
        CaveMap map,
        Func<int, int, bool> isInside)
    {
        var edges = new List<GridBoundaryEdge>();
        var outgoing = new Dictionary<(int, int), List<int>>();

        void AddEdge(int vx0, int vz0, int vx1, int vz1, int ix, int iz, int ox, int oz)
        {
            int idx = edges.Count;
            edges.Add(new GridBoundaryEdge { Vx0 = vx0, Vz0 = vz0, Vx1 = vx1, Vz1 = vz1, InX = ix, InZ = iz, OutX = ox, OutZ = oz });
            if (!outgoing.TryGetValue((vx0, vz0), out var list))
                outgoing[(vx0, vz0)] = list = new List<int>(2);
            list.Add(idx);
        }

        for (int cz = 0; cz < map.Height; cz++)
        {
            for (int cx = 0; cx < map.Width; cx++)
            {
                if (!isInside(cx, cz)) continue;
                if (!isInside(cx, cz + 1)) AddEdge(cx, cz + 1, cx + 1, cz + 1, cx, cz, cx, cz + 1);
                if (!isInside(cx + 1, cz)) AddEdge(cx + 1, cz + 1, cx + 1, cz, cx, cz, cx + 1, cz);
                if (!isInside(cx, cz - 1)) AddEdge(cx + 1, cz, cx, cz, cx, cz, cx, cz - 1);
                if (!isInside(cx - 1, cz)) AddEdge(cx, cz, cx, cz + 1, cx, cz, cx - 1, cz);
            }
        }

        var result = new List<(List<Vector2>, List<(int, int)>, List<(int, int)>)>();
        var used = new bool[edges.Count];
        for (int startIdx = 0; startIdx < edges.Count; startIdx++)
        {
            if (used[startIdx]) continue;

            var rawPts = new List<Vector2>();
            var rawIn = new List<(int X, int Z)>();
            var rawOut = new List<(int X, int Z)>();

            int curIdx = startIdx;
            while (curIdx >= 0)
            {
                used[curIdx] = true;
                var e = edges[curIdx];
                rawPts.Add(GridCornerWorld(map, e.Vx0, e.Vz0));
                rawIn.Add((e.InX, e.InZ));
                rawOut.Add((e.OutX, e.OutZ));

                var endKey = (e.Vx1, e.Vz1);
                if (!outgoing.TryGetValue(endKey, out var cands)) break;

                int inDx = e.Vx1 - e.Vx0;
                int inDz = e.Vz1 - e.Vz0;
                int rightDx = inDz, rightDz = -inDx;
                int leftDx = -inDz, leftDz = inDx;

                int nextIdx = -1;
                int bestPriority = 99;
                for (int c = 0; c < cands.Count; c++)
                {
                    int candIdx = cands[c];
                    if (used[candIdx]) continue;
                    var ce = edges[candIdx];
                    int cdx = ce.Vx1 - ce.Vx0;
                    int cdz = ce.Vz1 - ce.Vz0;
                    int prio = (cdx == rightDx && cdz == rightDz) ? 0 : (cdx == inDx && cdz == inDz) ? 1 : (cdx == leftDx && cdz == leftDz) ? 2 : 3;
                    if (prio < bestPriority) { bestPriority = prio; nextIdx = candIdx; }
                }
                curIdx = nextIdx;
            }

            if (rawPts.Count >= 3)
                result.Add((rawPts, rawIn, rawOut));
        }

        return result;
    }

    static void ResampleClosedLoop(
        List<Vector2> pts,
        List<(int X, int Z)> inCells,
        List<(int X, int Z)> outCells,
        float targetStep,
        out Vector2[] outPts,
        out (int X, int Z)[] outInCells,
        out (int X, int Z)[] outOutCells)
    {
        int m = pts.Count;
        var cum = new float[m + 1];
        for (int i = 0; i < m; i++)
            cum[i + 1] = cum[i] + Vector2.Distance(pts[i], pts[(i + 1) % m]);

        float total = cum[m];
        int count = Mathf.Max(8, Mathf.RoundToInt(total / Mathf.Max(0.1f, targetStep)));
        float ds = total / count;

        outPts = new Vector2[count];
        outInCells = inCells != null ? new (int, int)[count] : null;
        outOutCells = outCells != null ? new (int, int)[count] : null;

        int seg = 0;
        for (int k = 0; k < count; k++)
        {
            float s = k * ds;
            while (seg + 1 < m && cum[seg + 1] < s) seg++;
            float segLen = cum[seg + 1] - cum[seg];
            float t = segLen > 1e-6f ? Mathf.Clamp01((s - cum[seg]) / segLen) : 0f;
            outPts[k] = Vector2.Lerp(pts[seg], pts[(seg + 1) % m], t);
            if (outInCells != null) outInCells[k] = inCells[seg];
            if (outOutCells != null) outOutCells[k] = outCells[seg];
        }
    }

    static Vector2[] SmoothLoopMovingAverage(Vector2[] pts, float spanMetres)
    {
        int n = pts.Length;
        float total = 0f;
        for (int i = 0; i < n; i++)
            total += Vector2.Distance(pts[i], pts[(i + 1) % n]);
        float avgStep = Mathf.Max(0.05f, total / n);
        int halfWin = Mathf.Max(1, Mathf.RoundToInt(0.5f * spanMetres / avgStep));

        var smoothed = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            Vector2 sum = Vector2.zero;
            float wSum = 0f;
            for (int k = -halfWin; k <= halfWin; k++)
            {
                int idx = ((i + k) % n + n) % n;
                float w = 0.5f * (1f + Mathf.Cos(Mathf.PI * k / (halfWin + 1f)));
                sum += pts[idx] * w;
                wSum += w;
            }
            smoothed[i] = sum / Mathf.Max(1e-5f, wSum);
        }
        return smoothed;
    }

    static CaveWallLayout BuildCaveWallLayout(CaveMap map)
    {
        int w = map.Width, h = map.Height, total = w * h;
        var layout = new CaveWallLayout
        {
            Width = w,
            Height = h,
            CellSize = map.CellSize,
            WalkableCells = new bool[total],
            WaterCells = new bool[total],
            NearWalkable = new bool[total],
            DistToWalkable = new float[total],
            DistToRock = new float[total],
            DistToWater = new float[total],
            DistToDry = new float[total],
            ThinRockCells = new bool[total],
            CellFloorSlots = new CaveFloorSlot[total],
        };

        var rockSeeds = new bool[total];
        var drySeeds = new bool[total];
        for (int z = 0; z < h; z++)
        {
            int row = z * w;
            for (int x = 0; x < w; x++)
            {
                int idx = row + x;
                bool walk = map.Walkable(x, z);
                bool water = map.Cell(x, z) == CaveCell.Water;
                layout.WalkableCells[idx] = walk;
                layout.WaterCells[idx] = water;
                rockSeeds[idx] = !walk;
                drySeeds[idx] = !water;
            }
        }

        ComputeBfsDistanceTransform(w, h, map.CellSize, layout.WalkableCells, layout.DistToWalkable);
        ComputeBfsDistanceTransform(w, h, map.CellSize, rockSeeds, layout.DistToRock);
        ComputeBfsDistanceTransform(w, h, map.CellSize, layout.WaterCells, layout.DistToWater);
        ComputeBfsDistanceTransform(w, h, map.CellSize, drySeeds, layout.DistToDry);

        // Precompute near-walkable mask and thin-rock candidate cells (rock near two separated walkable regions).
        for (int z = 0; z < h; z++)
        {
            int row = z * w;
            for (int x = 0; x < w; x++)
            {
                int idx = row + x;
                if (layout.DistToWalkable[idx] <= 2.9f * map.CellSize)
                    layout.NearWalkable[idx] = true;

                if (layout.WalkableCells[idx] || layout.DistToWalkable[idx] <= 2.0f * map.CellSize)
                {
                    // Check if a rock cell near walkable could lie between two separated walkable areas within 2*WallRecessMax.
                    if (layout.DistToWalkable[idx] <= 1.5f * map.CellSize)
                    {
                        bool hasWalkXPos = false, hasWalkXNeg = false, hasWalkZPos = false, hasWalkZNeg = false;
                        for (int d = 1; d <= 4; d++)
                        {
                            if (!hasWalkXPos && layout.IsWalkable(x + d, z) && !layout.IsWalkable(x + 1, z)) hasWalkXPos = true;
                            if (!hasWalkXNeg && layout.IsWalkable(x - d, z) && !layout.IsWalkable(x - 1, z)) hasWalkXNeg = true;
                            if (!hasWalkZPos && layout.IsWalkable(x, z + d) && !layout.IsWalkable(x, z + 1)) hasWalkZPos = true;
                            if (!hasWalkZNeg && layout.IsWalkable(x, z - d) && !layout.IsWalkable(x, z - 1)) hasWalkZNeg = true;
                        }
                        if (hasWalkXPos || hasWalkXNeg || hasWalkZPos || hasWalkZNeg)
                            layout.ThinRockCells[idx] = true;
                        else
                        {
                            // Fallback: mark true if there are walkable cells on opposite sides of a rock cell in [-4..4].
                            int minWx = int.MaxValue, maxWx = int.MinValue, minWz = int.MaxValue, maxWz = int.MinValue;
                            for (int dz = -4; dz <= 4; dz++)
                            for (int dx = -4; dx <= 4; dx++)
                            {
                                if (!layout.IsWalkable(x + dx, z + dz)) continue;
                                if (dx < minWx) minWx = dx; if (dx > maxWx) maxWx = dx;
                                if (dz < minWz) minWz = dz; if (dz > maxWz) maxWz = dz;
                            }
                            if ((maxWx - minWx >= 3) || (maxWz - minWz >= 3))
                                layout.ThinRockCells[idx] = true;
                        }
                    }
                }
            }
        }

        BuildCellMasks(map, out layout.WetCells, out layout.RubbleCells);

        // Precompute floor slot per cell (with NearestWalkable fallback for edge/skirt cells).
        for (int z = 0; z < h; z++)
        {
            int row = z * w;
            for (int x = 0; x < w; x++)
            {
                int idx = row + x;
                if (!layout.NearWalkable[idx]) continue;
                int sx = x, sz = z;
                if (!layout.WalkableCells[idx])
                {
                    var nearest = map.NearestWalkable(x, z, 3);
                    if (nearest.HasValue) { sx = nearest.Value.X; sz = nearest.Value.Z; }
                }
                layout.CellFloorSlots[idx] = FloorSlotAt(map, layout, sx, sz);
            }
        }

        // Pass 1: extract, resample, smooth, and constrain base outlines for walls and water shores.
        var rawWallLoops = ExtractBoundaryLoops(map, (x, z) => layout.IsWalkable(x, z));
        var baseOutlines = new List<Vector2[]>(rawWallLoops.Count);
        var baseNormalsList = new List<Vector2[]>(rawWallLoops.Count);
        var loopInCells = new List<(int X, int Z)[]>(rawWallLoops.Count);
        var loopOutCells = new List<(int X, int Z)[]>(rawWallLoops.Count);

        for (int l = 0; l < rawWallLoops.Count; l++)
        {
            var (rawPts, rawIn, rawOut) = rawWallLoops[l];
            ResampleClosedLoop(rawPts, rawIn, rawOut, CaveTuningGame.WallStepMetres, out var resampled, out var resIn, out var resOut);
            var averaged = SmoothLoopMovingAverage(resampled, CaveTuningGame.OutlineSmoothSpanMetres);

            var marched = new List<Vector2>(resampled.Length);
            for (int i = 0; i < resampled.Length; i++)
            {
                Vector2 p = resampled[i];
                Vector2 target = averaged[i];
                float dist = Vector2.Distance(p, target);
                int steps = Mathf.Max(1, Mathf.CeilToInt(dist / 0.12f));
                for (int s = 1; s <= steps; s++)
                {
                    Vector2 cand = Vector2.Lerp(p, target, s / (float)steps);
                    p = ConstrainPointToWallRule(map, layout, cand, 0f);
                }
                marched.Add(p);
            }

            ResampleClosedLoop(marched, new List<(int, int)>(resIn), new List<(int, int)>(resOut), CaveTuningGame.WallStepMetres,
                out var outline, out var finalIn, out var finalOut);
            for (int i = 0; i < outline.Length; i++)
                outline[i] = ConstrainPointToWallRule(map, layout, outline[i], 0f);

            int n = outline.Length;
            var normals = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = outline[(i - 1 + n) % n];
                Vector2 next = outline[(i + 1) % n];
                Vector2 tang = next - prev;
                normals[i] = tang.sqrMagnitude > 1e-8f ? new Vector2(tang.y, -tang.x).normalized : Vector2.up;
            }

            baseOutlines.Add(outline);
            baseNormalsList.Add(normals);
            loopInCells.Add(finalIn);
            loopOutCells.Add(finalOut);
        }

        layout.WallOutlineGrid = new LoopSpatialGrid(map, baseOutlines, baseNormalsList);

        var rawWaterLoops = ExtractBoundaryLoops(map, (x, z) => layout.IsWater(x, z));
        layout.HasWater = rawWaterLoops.Count > 0;
        var waterOutlines = new List<Vector2[]>(rawWaterLoops.Count);
        for (int l = 0; l < rawWaterLoops.Count; l++)
        {
            var (rawPts, _, _) = rawWaterLoops[l];
            ResampleClosedLoop(rawPts, null, null, CaveTuningGame.WallStepMetres, out var resampled, out _, out _);
            var averaged = SmoothLoopMovingAverage(resampled, CaveTuningGame.OutlineSmoothSpanMetres);
            ResampleClosedLoop(new List<Vector2>(averaged), null, null, CaveTuningGame.WallStepMetres, out var waterLoop, out _, out _);
            waterOutlines.Add(waterLoop);
        }
        layout.WaterShoreGrid = new LoopSpatialGrid(map, waterOutlines);

        // Pass 2: build 9-ring displaced walls, seamless loop normals, and foot/top/displaced spatial grids.
        var footPolys = new List<Vector2[]>(baseOutlines.Count);
        var topPolys = new List<Vector2[]>(baseOutlines.Count);

        for (int l = 0; l < baseOutlines.Count; l++)
        {
            var wallLoop = BuildWallRingsLoop(map, layout, baseOutlines[l], baseNormalsList[l], loopInCells[l], loopOutCells[l]);
            layout.Loops.Add(wallLoop);

            int n = wallLoop.Outline.Length;
            var footXZ = new Vector2[n];
            var topXZ = new Vector2[n];
            int lastRing = CaveTuningGame.WallRings - 1;
            for (int i = 0; i < n; i++)
            {
                footXZ[i] = new Vector2(wallLoop.Rings[i, 0].x, wallLoop.Rings[i, 0].z);
                topXZ[i] = new Vector2(wallLoop.Rings[i, lastRing].x, wallLoop.Rings[i, lastRing].z);
            }
            footPolys.Add(footXZ);
            topPolys.Add(topXZ);
        }

        layout.WallFootGrid = new LoopSpatialGrid(map, footPolys, baseNormalsList);
        layout.TopWallGrid = new LoopSpatialGrid(map, topPolys, baseNormalsList);
        layout.DisplacedWalls = new DisplacedWallGrid(map, layout.Loops);

        return layout;
    }

    static CaveWallLoop BuildWallRingsLoop(
        CaveMap map,
        CaveWallLayout layout,
        Vector2[] baseOutline,
        Vector2[] normals,
        (int X, int Z)[] walkCells,
        (int X, int Z)[] rockCells)
    {
        int n = baseOutline.Length;
        int ringsCount = CaveTuningGame.WallRings;
        var rings = new Vector3[n, ringsCount];
        var ringXZ = new Vector2[ringsCount];

        for (int i = 0; i < n; i++)
        {
            var wc = walkCells[i];
            var wcPrev = walkCells[(i - 1 + n) % n];
            bool isWater = layout.IsWater(wc.X, wc.Z) || layout.IsWater(wcPrev.X, wcPrev.Z);
            float yFloor = isWater ? -CaveTuningGame.WaterBedDepth : 0f;
            float yBot = yFloor - CaveTuningGame.WallFloorTuck;

            Vector2 origin = baseOutline[i];
            Vector2 norm = normals[i];
            float apexH = LocalApexHeight(map, origin.x, origin.y, out _);
            float wallTopH = Mathf.Max(CaveTuningGame.WallTopMinHeight, apexH * CaveTuningGame.WallTopShare);
            float clearSpan = MeasureClearSpan(map, layout, origin, norm);

            float maxRecessHere = MaxRecessLimitAt(map, layout, origin, -norm);
            float maxSafeOverhang = wallTopH < CaveTuningGame.HeadClearHeight + 0.05f
                ? CaveTuningGame.WallIntrusionLow
                : Mathf.Min(CaveTuningGame.WallOverhangMax, Mathf.Max(CaveTuningGame.WallIntrusionLow, clearSpan * 0.25f));

            for (int r = 0; r < ringsCount; r++)
            {
                float t = r / (float)(ringsCount - 1);
                float yApprox = Mathf.Lerp(yFloor, wallTopH, t);

                float leanT = Mathf.Clamp01((t - CaveTuningGame.WallLeanStartFraction) / (1f - CaveTuningGame.WallLeanStartFraction));
                float leanSmooth = leanT * leanT * (3f - 2f * leanT);

                float bias = t < CaveTuningGame.WallLeanStartFraction
                    ? Mathf.Lerp(CaveTuningGame.WallLowRecessBias, -0.25f, t / CaveTuningGame.WallLeanStartFraction)
                    : Mathf.Lerp(-0.25f, CaveTuningGame.WallHighOverhangBias, leanSmooth);

                float archLean = leanSmooth * maxSafeOverhang * 0.85f;
                float noise3D = SampleRockDisplacement3D(map.Seed, new Vector3(origin.x, yApprox, origin.y));
                float rawOffset = bias + archLean + noise3D;

                float allowedIn = yApprox < CaveTuningGame.HeadClearHeight + 0.015f
                    ? CaveTuningGame.WallIntrusionLow
                    : Mathf.Lerp(CaveTuningGame.WallIntrusionLow, maxSafeOverhang, Mathf.InverseLerp(CaveTuningGame.HeadClearHeight, CaveTuningGame.HeadClearHeight + 0.5f, yApprox));

                float softOffset = rawOffset >= 0f
                    ? allowedIn * (float)Math.Tanh(rawOffset / Mathf.Max(0.05f, allowedIn))
                    : -maxRecessHere * (float)Math.Tanh(-rawOffset / Mathf.Max(0.05f, maxRecessHere));

                Vector2 candXZ = origin + norm * softOffset;
                ringXZ[r] = ConstrainPointToWallRule(map, layout, candXZ, yApprox);
            }

            // Evaluate final roof edge height at the top wall ring (dTop = 0) and ensure exact wall-rule compliance.
            Vector2 topFinalXZ = ringXZ[ringsCount - 1];
            float yCeil = RoofSurfaceHeightFromDistances(map, layout, topFinalXZ.x, topFinalXZ.y, 0f) + CaveTuningGame.WallCeilingTuck;
            topFinalXZ = ConstrainPointToWallRule(map, layout, topFinalXZ, yCeil);
            yCeil = RoofSurfaceHeightFromDistances(map, layout, topFinalXZ.x, topFinalXZ.y, 0f) + CaveTuningGame.WallCeilingTuck;
            if (yCeil < CaveTuningGame.HeadClearHeight + 0.015f)
                topFinalXZ = ConstrainPointToWallRule(map, layout, topFinalXZ, yCeil);

            for (int r = 0; r < ringsCount; r++)
            {
                float t = r / (float)(ringsCount - 1);
                if (r == 0)
                {
                    rings[i, 0] = new Vector3(ringXZ[0].x, yBot, ringXZ[0].y);
                }
                else if (r == ringsCount - 1)
                {
                    rings[i, r] = new Vector3(topFinalXZ.x, yCeil, topFinalXZ.y);
                }
                else
                {
                    float y = Mathf.Lerp(yFloor, yCeil - CaveTuningGame.WallCeilingTuck, t);
                    Vector2 finalXZ = ConstrainPointToWallRule(map, layout, ringXZ[r], y);
                    rings[i, r] = new Vector3(finalXZ.x, y, finalXZ.y);
                }
            }
        }

        // Compute smooth area-weighted vertex normals across the whole closed loop (zero seams at chunk or wet/dry borders).
        var ringNormals = new Vector3[n, ringsCount];
        for (int i = 0; i < n; i++)
        {
            int next = (i + 1) % n;
            for (int r = 0; r + 1 < ringsCount; r++)
            {
                Vector3 p00 = rings[i, r];
                Vector3 p01 = rings[i, r + 1];
                Vector3 p11 = rings[next, r + 1];
                Vector3 p10 = rings[next, r];

                Vector3 fn0 = Vector3.Cross(p01 - p00, p11 - p00);
                Vector3 fn1 = Vector3.Cross(p11 - p00, p10 - p00);
                ringNormals[i, r] += fn0 + fn1;
                ringNormals[i, r + 1] += fn0;
                ringNormals[next, r + 1] += fn0 + fn1;
                ringNormals[next, r] += fn1;
            }
        }
        for (int i = 0; i < n; i++)
        {
            for (int r = 0; r < ringsCount; r++)
            {
                Vector3 vn = ringNormals[i, r];
                ringNormals[i, r] = vn.sqrMagnitude > 1e-10f ? vn.normalized : new Vector3(normals[i].x, 0f, normals[i].y);
            }
        }

        var outlineFoot = new Vector2[n];
        var displacedNormals = new Vector2[n];
        var arc = new float[n + 1];
        for (int i = 0; i < n; i++)
            outlineFoot[i] = new Vector2(rings[i, 0].x, rings[i, 0].z);

        for (int i = 0; i < n; i++)
        {
            Vector2 prev = outlineFoot[(i - 1 + n) % n];
            Vector2 next = outlineFoot[(i + 1) % n];
            Vector2 tang = next - prev;
            displacedNormals[i] = tang.sqrMagnitude > 1e-8f ? new Vector2(tang.y, -tang.x).normalized : normals[i];
            arc[i + 1] = arc[i] + Vector2.Distance(outlineFoot[i], outlineFoot[(i + 1) % n]);
        }

        var wetSeg = new bool[n];
        var waterSeg = new bool[n];
        var slotSeg = new CaveFloorSlot[n];
        var chunkCellSeg = new (int X, int Z)[n];
        for (int i = 0; i < n; i++)
        {
            var wc = walkCells[i];
            var rc = rockCells[i];
            bool wet = (map.InBounds(wc.X, wc.Z) && layout.WetCells[wc.Z * map.Width + wc.X]) ||
                       (map.InBounds(rc.X, rc.Z) && layout.WetCells[rc.Z * map.Width + rc.X]);
            wetSeg[i] = wet;
            waterSeg[i] = layout.IsWater(wc.X, wc.Z);
            slotSeg[i] = FloorSlotAt(map, layout, wc.X, wc.Z);
            chunkCellSeg[i] = (Math.Clamp(wc.X, 0, map.Width - 1), Math.Clamp(wc.Z, 0, map.Height - 1));
        }

        return new CaveWallLoop
        {
            Outline = outlineFoot,
            Normals = displacedNormals,
            ArcLengths = arc,
            Rings = rings,
            RingNormals = ringNormals,
            WetSeg = wetSeg,
            WaterSeg = waterSeg,
            FloorSlotSeg = slotSeg,
            ChunkCellSeg = chunkCellSeg,
        };
    }

    // ---------- Chunked mesh builder (undulating floor + rubble skirt, sloped water bed + smooth sheet, 9-ring walls, horseshoe arch/dome roof) ----------

    void BuildCaveChunk(CaveMap map, int cx0, int cz0, int cx1, int cz1)
    {
        if (!OutingUsesCave || map == null || caveWallLayout == null || !caveRoot) return;

        var chunkGo = new GameObject($"Bloque_{cx0}_{cz0}");
        chunkGo.transform.SetParent(caveRoot.transform, false);
        var owned = chunkGo.AddComponent<OwnedMeshes>();
        caveChunks[(cx0, cz0)] = chunkGo;

        caveMeshScratch ??= new CaveMeshScratch();
        var sc = caveMeshScratch;
        sc.EnsureFloorSlotCount(caveFloorMats.Length);
        sc.ClearBuilders();

        var floorBuilders = sc.FloorBuilders;
        var waterB = sc.WaterBuilder;
        var wallB = sc.WallBuilder;
        var wetWallB = sc.WetWallBuilder;
        var ceilB = sc.CeilBuilder;
        bool hasWater = false, hasWall = false, hasWetWall = false, hasCeil = false;
        var hasFloor = sc.HasFloor;
        Array.Clear(hasFloor, 0, hasFloor.Length);

        float cellSize = map.CellSize;
        int sub = CaveTuningGame.CaveSubGridStep;
        float subStep = cellSize / sub;
        float invTwoSubStep = 1f / (2f * subStep);
        float floorTile = CaveTuningGame.FloorTextureMetres;
        float rockTile = CaveTuningGame.RockTextureMetres;

        int cStartZ = cz0 == 0 ? -2 : cz0;
        int cEndZ = cz1 == map.Height ? cz1 + 2 : cz1;
        int cStartX = cx0 == 0 ? -2 : cx0;
        int cEndX = cx1 == map.Width ? cx1 + 2 : cx1;

        int gxMin = cStartX * sub;
        int gzMin = cStartZ * sub;
        int vertW = (cEndX - cStartX) * sub + 1;
        int vertH = (cEndZ - cStartZ) * sub + 1;
        int padW = vertW + 2;
        int padH = vertH + 2;
        int padOriginGx = gxMin - 1;
        int padOriginGz = gzMin - 1;
        int padCount = padW * padH;

        sc.EnsurePadBuffers(padCount);
        sc.EnsureVertCaches(vertW * vertH, caveFloorMats.Length);
        Array.Clear(sc.ActiveVerts, 0, padCount);

        var layout = caveWallLayout;
        int mapW = layout.Width, mapH = layout.Height;

        bool CellNearWalkableFast(int x, int z)
        {
            if ((uint)x < (uint)mapW && (uint)z < (uint)mapH)
                return layout.NearWalkable[z * mapW + x];
            for (int dz = -2; dz <= 2; dz++)
            for (int dx = -2; dx <= 2; dx++)
                if (layout.IsWalkable(x + dx, z + dz)) return true;
            return false;
        }

        // Mark active sub-grid vertices (plus a 1-vertex border for finite-difference heightfield normals).
        for (int cz = cStartZ; cz < cEndZ; cz++)
        {
            for (int cx = cStartX; cx < cEndX; cx++)
            {
                if (!CellNearWalkableFast(cx, cz)) continue;
                int baseLx = (cx - cStartX) * sub + 1;
                int baseLz = (cz - cStartZ) * sub + 1;
                for (int dz = -1; dz <= sub + 1; dz++)
                {
                    int row = (baseLz + dz) * padW;
                    for (int dx = -1; dx <= sub + 1; dx++)
                        sc.ActiveVerts[row + baseLx + dx] = true;
                }
            }
        }

        Vector2 SubGridWorld(int gx, int gz) => new Vector2(
            (gx / (float)sub - map.Entrance.X - 0.5f) * cellSize,
            (gz / (float)sub - map.Entrance.Z - 0.5f) * cellSize);

        bool hasWaterInMap = layout.HasWater;
        for (int pz = 0; pz < padH; pz++)
        {
            int gz = padOriginGz + pz;
            int row = pz * padW;
            for (int px = 0; px < padW; px++)
            {
                int pIdx = row + px;
                if (!sc.ActiveVerts[pIdx]) continue;
                int gx = padOriginGx + px;
                Vector2 p = SubGridWorld(gx, gz);

                float bfsRock = SampleDistanceFieldBilinear(layout.DistToRock, map, layout, p.x, p.y);
                float bfsWalk = SampleDistanceFieldBilinear(layout.DistToWalkable, map, layout, p.x, p.y);

                float dOut, dTop, dFoot;
                if (bfsRock >= 3.8f)
                {
                    float dApprox = bfsRock - 0.5f;
                    dOut = dApprox;
                    dTop = dApprox;
                    dFoot = dApprox;
                }
                else if (bfsWalk >= 2.8f)
                {
                    float dApprox = -(bfsWalk - 0.5f);
                    dOut = dApprox;
                    dTop = dApprox;
                    dFoot = dApprox;
                }
                else
                {
                    dOut = layout.WallOutlineGrid.SignedDistance(map, p, (x, z) => layout.IsWalkable(x, z), 3);
                    dTop = layout.TopWallGrid.SignedDistance(map, p, (x, z) => layout.IsWalkable(x, z), 3);
                    dFoot = layout.WallFootGrid.SignedDistance(map, p, (x, z) => layout.IsWalkable(x, z), 3);
                }

                float dWater = -4f;
                if (hasWaterInMap)
                {
                    float bfsWater = SampleDistanceFieldBilinear(layout.DistToWater, map, layout, p.x, p.y);
                    float bfsDry = SampleDistanceFieldBilinear(layout.DistToDry, map, layout, p.x, p.y);
                    if (bfsWater >= 2.2f) dWater = -bfsWater;
                    else if (bfsDry >= 2.2f) dWater = bfsDry;
                    else dWater = layout.WaterShoreGrid.SignedDistance(map, p, (x, z) => layout.IsWater(x, z), 2);
                }

                sc.DOutline[pIdx] = dOut;
                sc.DTop[pIdx] = dTop;
                sc.DFoot[pIdx] = dFoot;
                sc.DWater[pIdx] = dWater;
                sc.RoofY[pIdx] = RoofSurfaceHeightFromDistances(map, layout, p.x, p.y, dTop);
                sc.FloorY[pIdx] = FloorSurfaceHeightFromDistances(map, p.x, p.y, dWater, dFoot);
            }
        }

        int GetCeilVert(int gx, int gz)
        {
            int vx = gx - gxMin, vz = gz - gzMin;
            int vCacheIdx = vz * vertW + vx;
            int idx = sc.CeilVerts[vCacheIdx];
            if (idx >= 0) return idx;

            int pIdx = (vz + 1) * padW + (vx + 1);
            Vector2 p = SubGridWorld(gx, gz);
            float y = sc.RoofY[pIdx];
            if (sc.DTop[pIdx] < 0f && sc.DOutline[pIdx] < CaveTuningGame.WallOverhangMax + 0.05f)
                y += 0.03f; // tuck outer edge behind overhanging top wall ring

            float dyDx = (sc.RoofY[pIdx + 1] - sc.RoofY[pIdx - 1]) * invTwoSubStep;
            float dyDz = (sc.RoofY[pIdx + padW] - sc.RoofY[pIdx - padW]) * invTwoSubStep;
            Vector3 norm = new Vector3(dyDx, -1f, dyDz).normalized;

            idx = ceilB.Add(new Vector3(p.x, y, p.y), new Vector2(p.x / rockTile, p.y / rockTile), norm);
            sc.CeilVerts[vCacheIdx] = idx;
            return idx;
        }

        Color FloorTintAt(float px, float pz)
        {
            float n = CaveNoise2D(map.Seed + 707, px * 0.45f, pz * 0.45f);
            return Color.Lerp(new Color(0.84f, 0.82f, 0.80f), Color.white, n);
        }

        int GetFloorVert(int slotIdx, int gx, int gz)
        {
            int vx = gx - gxMin, vz = gz - gzMin;
            int vCacheIdx = vz * vertW + vx;
            var cache = sc.FloorVerts[slotIdx];
            int idx = cache[vCacheIdx];
            if (idx >= 0) return idx;

            int pIdx = (vz + 1) * padW + (vx + 1);
            Vector2 p = SubGridWorld(gx, gz);
            float y = sc.FloorY[pIdx];
            float dyDx = (sc.FloorY[pIdx + 1] - sc.FloorY[pIdx - 1]) * invTwoSubStep;
            float dyDz = (sc.FloorY[pIdx + padW] - sc.FloorY[pIdx - padW]) * invTwoSubStep;
            Vector3 norm = new Vector3(-dyDx, 1f, -dyDz).normalized;

            idx = floorBuilders[slotIdx].Add(
                new Vector3(p.x, y, p.y),
                new Vector2(p.x / floorTile, p.y / floorTile),
                norm,
                FloorTintAt(p.x, p.y));
            cache[vCacheIdx] = idx;
            return idx;
        }

        int GetWaterVert(int gx, int gz)
        {
            int vx = gx - gxMin, vz = gz - gzMin;
            int vCacheIdx = vz * vertW + vx;
            int idx = sc.WaterVerts[vCacheIdx];
            if (idx >= 0) return idx;

            Vector2 p = SubGridWorld(gx, gz);
            idx = waterB.Add(
                new Vector3(p.x, -CaveTuningGame.WaterSurfaceDrop, p.y),
                new Vector2(p.x / floorTile, p.y / floorTile),
                Vector3.up);
            sc.WaterVerts[vCacheIdx] = idx;
            return idx;
        }

        int FloorSlotForWorld(float wx, float wz, float dWater)
        {
            if (dWater > -0.05f) return (int)CaveFloorSlot.MossWet;
            var (cx, cz) = map.WorldToCell(wx, wz);
            if ((uint)cx < (uint)mapW && (uint)cz < (uint)mapH)
                return (int)layout.CellFloorSlots[cz * mapW + cx];
            return (int)CaveFloorSlot.Bare;
        }

        for (int cz = cStartZ; cz < cEndZ; cz++)
        {
            for (int cx = cStartX; cx < cEndX; cx++)
            {
                if (!CellNearWalkableFast(cx, cz)) continue;

                int gx0 = cx * sub, gz0 = cz * sub;
                for (int sz = 0; sz < sub; sz++)
                {
                    int vz0 = gz0 + sz, vz1 = vz0 + 1;
                    int pz0 = (vz0 - gzMin + 1) * padW;
                    int pz1 = (vz1 - gzMin + 1) * padW;

                    for (int sx = 0; sx < sub; sx++)
                    {
                        int vx0 = gx0 + sx, vx1 = vx0 + 1;
                        int px0 = vx0 - gxMin + 1;
                        int px1 = px0 + 1;

                        int i00 = pz0 + px0;
                        int i10 = pz0 + px1;
                        int i11 = pz1 + px1;
                        int i01 = pz1 + px0;

                        // Roof arch/dome sub-quad
                        bool anyInRoof =
                            sc.DOutline[i00] >= CaveTuningGame.WallOverhangMax + 0.05f ||
                            sc.DOutline[i10] >= CaveTuningGame.WallOverhangMax + 0.05f ||
                            sc.DOutline[i11] >= CaveTuningGame.WallOverhangMax + 0.05f ||
                            sc.DOutline[i01] >= CaveTuningGame.WallOverhangMax + 0.05f ||
                            sc.DTop[i00] >= -subStep ||
                            sc.DTop[i10] >= -subStep ||
                            sc.DTop[i11] >= -subStep ||
                            sc.DTop[i01] >= -subStep;
                        if (anyInRoof)
                        {
                            int c00 = GetCeilVert(vx0, vz0);
                            int c10 = GetCeilVert(vx1, vz0);
                            int c11 = GetCeilVert(vx1, vz1);
                            int c01 = GetCeilVert(vx0, vz1);
                            ceilB.Quad(c00, c10, c11, c01);
                            hasCeil = true;
                        }

                        // Floor + rubble skirt + sloped water bed sub-quad
                        float f00 = sc.DFoot[i00], f10 = sc.DFoot[i10], f11 = sc.DFoot[i11], f01 = sc.DFoot[i01];
                        bool anyInFloor = map.Walkable(cx, cz) || f00 >= -subStep || f10 >= -subStep || f11 >= -subStep || f01 >= -subStep;
                        if (anyInFloor)
                        {
                            Vector2 mid = SubGridWorld(vx0, vz0) + new Vector2(subStep * 0.5f, subStep * 0.5f);
                            float midDWater = hasWaterInMap
                                ? 0.25f * (sc.DWater[i00] + sc.DWater[i10] + sc.DWater[i11] + sc.DWater[i01])
                                : -4f;
                            int slotIdx = FloorSlotForWorld(mid.x, mid.y, midDWater);

                            int fa = GetFloorVert(slotIdx, vx0, vz0);
                            int fbv = GetFloorVert(slotIdx, vx0, vz1);
                            int fc = GetFloorVert(slotIdx, vx1, vz1);
                            int fd = GetFloorVert(slotIdx, vx1, vz0);
                            floorBuilders[slotIdx].Quad(fa, fbv, fc, fd);
                            hasFloor[slotIdx] = true;

                            if (hasWaterInMap)
                            {
                                bool anyInWater =
                                    (sc.DWater[i00] >= -subStep && f00 >= -subStep) ||
                                    (sc.DWater[i01] >= -subStep && f01 >= -subStep) ||
                                    (sc.DWater[i11] >= -subStep && f11 >= -subStep) ||
                                    (sc.DWater[i10] >= -subStep && f10 >= -subStep);
                                if (anyInWater)
                                {
                                    int wa = GetWaterVert(vx0, vz0);
                                    int wb = GetWaterVert(vx0, vz1);
                                    int wc = GetWaterVert(vx1, vz1);
                                    int wd = GetWaterVert(vx1, vz0);
                                    waterB.Quad(wa, wb, wc, wd);
                                    hasWater = true;
                                }
                            }
                        }
                    }
                }
            }
        }

        // Emit wall segments owned by this chunk using precomputed seamless loop normals.
        int ringsCount = CaveTuningGame.WallRings;
        for (int l = 0; l < layout.Loops.Count; l++)
        {
            var loop = layout.Loops[l];
            int n = loop.Outline.Length;
            sc.DryWallVerts.Clear();
            sc.WetWallVerts.Clear();

            int GetWallVertex(MeshBuilder wb, Dictionary<long, int> cache, int rawVertIdx, int ring, float uCoord)
            {
                int wrapped = rawVertIdx % n;
                int cacheKeyIdx = rawVertIdx == n ? n : wrapped;
                long key = ((long)cacheKeyIdx << 8) | (uint)ring;
                if (cache.TryGetValue(key, out int vIdx)) return vIdx;
                Vector3 p = loop.Rings[wrapped, ring];
                Vector3 norm = loop.RingNormals[wrapped, ring];
                vIdx = wb.Add(p, new Vector2(uCoord, p.y / rockTile), norm);
                cache[key] = vIdx;
                return vIdx;
            }

            for (int i = 0; i < n; i++)
            {
                var cell = loop.ChunkCellSeg[i];
                if (cell.X < cx0 || cell.X >= cx1 || cell.Z < cz0 || cell.Z >= cz1) continue;

                int nextRaw = i + 1;
                float u0 = loop.ArcLengths[i] / rockTile;
                float u1 = loop.ArcLengths[i + 1] / rockTile;

                bool isWet = loop.WetSeg[i];
                var wb = isWet ? wetWallB : wallB;
                var wCache = isWet ? sc.WetWallVerts : sc.DryWallVerts;

                for (int r = 0; r + 1 < ringsCount; r++)
                {
                    int v00 = GetWallVertex(wb, wCache, i, r, u0);
                    int v01 = GetWallVertex(wb, wCache, i, r + 1, u0);
                    int v11 = GetWallVertex(wb, wCache, nextRaw, r + 1, u1);
                    int v10 = GetWallVertex(wb, wCache, nextRaw, r, u1);
                    wb.Quad(v00, v01, v11, v10);
                }
                if (isWet) hasWetWall = true;
                else hasWall = true;
            }
        }

        for (int b = 0; b < floorBuilders.Length; b++)
            if (hasFloor[b]) AttachCaveMesh($"{BiomeMeshPrefixes[b]}_{cx0}_{cz0}", floorBuilders[b].Build(BiomeMeshPrefixes[b], false, true), caveFloorMats[b], owned, chunkGo.transform);
        if (hasWater) AttachCaveMesh($"Agua_{cx0}_{cz0}", waterB.Build("AguaCueva", false, false), caveWaterMat, owned, chunkGo.transform);
        if (hasWall) AttachCaveMesh($"Roca_{cx0}_{cz0}", wallB.Build("RocaCueva", false, true), caveWallMat, owned, chunkGo.transform);
        if (hasWetWall) AttachCaveMesh($"RocaMusgo_{cx0}_{cz0}", wetWallB.Build("RocaMusgoCueva", false, true), caveWetWallMat, owned, chunkGo.transform);
        if (hasCeil) AttachCaveMesh($"Techo_{cx0}_{cz0}", ceilB.Build("TechoCueva", false, true), caveCeilMat, owned, chunkGo.transform);
    }

    // ---------- World UVs for code-made cave features + displaced wall projection ----------

    static void ApplyWorldRockUVs(GameObject go, float tileMetres)
    {
        var filters = go.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            var mf = filters[i];
            var mesh = mf.sharedMesh;
            if (!mesh) continue;
            var verts = mesh.vertices;
            var norms = mesh.normals;
            if (norms == null || norms.Length != verts.Length)
            {
                mesh.RecalculateNormals();
                norms = mesh.normals;
            }
            var uvs = new Vector2[verts.Length];
            var l2w = mf.transform.localToWorldMatrix;
            for (int v = 0; v < verts.Length; v++)
            {
                Vector3 w = l2w.MultiplyPoint3x4(verts[v]);
                Vector3 wn = l2w.MultiplyVector(norms[v]);
                float ax = Mathf.Abs(wn.x), ay = Mathf.Abs(wn.y), az = Mathf.Abs(wn.z);
                uvs[v] = ay >= ax && ay >= az
                    ? new Vector2(w.x / tileMetres, w.z / tileMetres)
                    : ax >= az
                        ? new Vector2(w.z / tileMetres, w.y / tileMetres)
                        : new Vector2(w.x / tileMetres, w.y / tileMetres);
            }
            mesh.SetUVs(0, uvs);
            bool hasIndices = false; // GetIndexCount reads the count; mesh.triangles copied every index of every submesh
            for (int sm = 0; sm < mesh.subMeshCount && !hasIndices; sm++) hasIndices = mesh.GetIndexCount(sm) > 0;
            if (hasIndices) mesh.RecalculateTangents();
        }
    }

    bool ProjectOntoDisplacedWall(Vector3 refWorldPos, Vector2 faceNormalXZ, float heightY, out Vector3 hitPos, out Vector2 hitNormalXZ)
    {
        hitPos = new Vector3(refWorldPos.x, heightY, refWorldPos.z);
        hitNormalXZ = faceNormalXZ.sqrMagnitude > 1e-6f ? faceNormalXZ.normalized : Vector2.up;
        if (caveWallLayout == null || caveWallLayout.Loops.Count == 0 || caveWallLayout.DisplacedWalls == null || Cave == null)
            return false;

        Vector2 targetXZ = new Vector2(refWorldPos.x, refWorldPos.z);
        float maxRange = CaveTuningGame.WallRecessMax + 0.6f;
        return caveWallLayout.DisplacedWalls.QueryClosest(
            Cave,
            caveWallLayout.Loops,
            targetXZ,
            hitNormalXZ,
            heightY,
            maxRange,
            out hitPos,
            out hitNormalXZ);
    }

    static Vector2 SampleRingXZAtY(CaveWallLoop loop, int vertIdx, float y)
    {
        int ringsCount = CaveTuningGame.WallRings;
        Vector3 bot = loop.Rings[vertIdx, 0];
        if (y <= bot.y) return new Vector2(bot.x, bot.z);
        for (int r = 0; r + 1 < ringsCount; r++)
        {
            Vector3 p0 = loop.Rings[vertIdx, r];
            Vector3 p1 = loop.Rings[vertIdx, r + 1];
            if (y <= p1.y || r + 1 == ringsCount - 1)
            {
                float span = p1.y - p0.y;
                float t = span > 1e-5f ? Mathf.Clamp01((y - p0.y) / span) : 0f;
                return new Vector2(Mathf.Lerp(p0.x, p1.x, t), Mathf.Lerp(p0.z, p1.z, t));
            }
        }
        Vector3 top = loop.Rings[vertIdx, ringsCount - 1];
        return new Vector2(top.x, top.z);
    }

    // ---------- Scanned rock props (FallenRocks, Breakdown stone_01, boulder_01, and culling) ----------

    static bool IsSafeFromWalkableCellCentres(CaveMap map, Vector2 xz, float minClearance)
    {
        var (cx, cz) = map.WorldToCell(xz.x, xz.y);
        float minSq = minClearance * minClearance;
        for (int dz = -1; dz <= 1; dz++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int nx = cx + dx, nz = cz + dz;
            if (!map.Walkable(nx, nz)) continue;
            var (wx, wz) = map.CellToWorld(nx, nz);
            float dSq = (xz.x - wx) * (xz.x - wx) + (xz.y - wz) * (xz.y - wz);
            if (dSq < minSq) return false;
        }
        return true;
    }

    GameObject TrySpawnScannedRockProp(string modelId, Vector3 worldXZ, float floorY, float targetSize, float yawDeg, float tiltX, float tiltZ, bool castShadows, Transform parent)
    {
        if (!OutingUsesCave || Cave == null) return null;
        if (caveRockPropRoots.Count >= CaveTuningGame.RockPropsPerCaveMax) return null;
        var prefab = LoadRockModelPrefab(modelId);
        if (!prefab) return null;

        var bounds = RockPropBoundsCache[modelId];
        float maxHoriz = Mathf.Max(bounds.size.x, bounds.size.z, 0.01f);
        float scale = targetSize / maxHoriz;
        float embed = Mathf.Min(0.06f, bounds.size.y * scale * 0.12f);

        var go = Instantiate(prefab, parent);
        go.name = $"PropRoca_{modelId}_{caveRockPropRoots.Count}";
        go.transform.position = new Vector3(worldXZ.x, floorY - bounds.min.y * scale - embed, worldXZ.z);
        go.transform.rotation = Quaternion.Euler(tiltX, yawDeg, tiltZ);
        go.transform.localScale = Vector3.one * scale;

        var mat = MaterialForRockModel(modelId);
        var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sharedMaterial = mat;
            renderers[i].shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        caveRockPropRoots.Add(go);
        caveRockCullEntries.Add((go.transform.position, renderers, true));
        return go;
    }

    void BuildCaveBreakdownRubbleAndBoulders(CaveMap map, Transform featuresRoot)
    {
        if (!OutingUsesCave || map == null || !featuresRoot) return;
        var propsRoot = new GameObject("RocasEscaneadas");
        propsRoot.transform.SetParent(featuresRoot, false);
        var rng = new System.Random(unchecked(map.Seed * 1993 + 73));

        // 1. Place up to BouldersPerCaveMax boulders against chamber rock walls (never on a walkable cell centre).
        var boulderSpots = new List<(Vector2 xz, float yaw, float floorY)>();
        var secretCells = new HashSet<(int X, int Z)>();
        for (int i = 0; i < map.SecretDoors.Count; i++)
            for (int c = 0; c < map.SecretDoors[i].Cells.Count; c++)
                secretCells.Add(map.SecretDoors[i].Cells[c]);

        (int dx, int dz)[] card = { (1, 0), (-1, 0), (0, 1), (0, -1) };
        for (int cz = 1; cz < map.Height - 1; cz++)
        {
            for (int cx = 1; cx < map.Width - 1; cx++)
            {
                if (map.Walkable(cx, cz) || secretCells.Contains((cx, cz))) continue;
                for (int d = 0; d < card.Length; d++)
                {
                    int nx = cx + card[d].dx, nz = cz + card[d].dz;
                    if (!map.Walkable(nx, nz)) continue;
                    int cid = map.ChamberAt(nx, nz);
                    if (cid < 0 || cid >= map.Chambers.Count) continue;
                    var ch = map.Chambers[cid];
                    if (ch.Kind == DungeonRoomKind.Entrance || ch.Kind == DungeonRoomKind.Core) continue;

                    var (rx, rz) = map.CellToWorld(cx, cz);
                    Vector2 faceN = new Vector2(card[d].dx, card[d].dz);
                    Vector3 refPos = new Vector3(rx + faceN.x * 0.5f, 0.35f, rz + faceN.y * 0.5f);
                    Vector2 cand;
                    if (ProjectOntoDisplacedWall(refPos, faceN, 0.35f, out var hitPos, out var hitN))
                        cand = new Vector2(hitPos.x, hitPos.z) + hitN * 0.18f;
                    else
                        cand = new Vector2(rx + card[d].dx * 0.14f, rz + card[d].dz * 0.14f);

                    if (!IsSafeFromWalkableCellCentres(map, cand, 0.45f)) continue;
                    float yaw = Mathf.Atan2(hitN.x, hitN.y) * Mathf.Rad2Deg + ((float)rng.NextDouble() - 0.5f) * 50f;
                    float y = FloorSurfaceHeight(map, cand.x, cand.y);
                    boulderSpots.Add((cand, yaw, y));
                    break;
                }
            }
        }

        Shuffle(boulderSpots, rng);
        int bouldersPlaced = 0;
        for (int i = 0; i < boulderSpots.Count && bouldersPlaced < CaveTuningGame.BouldersPerCaveMax; i++)
        {
            var spot = boulderSpots[i];
            if (caveRockPropRoots.Count >= CaveTuningGame.RockPropsPerCaveMax) break;
            float size = Mathf.Lerp(CaveTuningGame.BoulderMinScale, CaveTuningGame.BoulderMaxScale, (float)rng.NextDouble());
            var go = TrySpawnScannedRockProp("boulder_01", new Vector3(spot.xz.x, 0f, spot.xz.y), spot.floorY, size, spot.yaw,
                ((float)rng.NextDouble() - 0.5f) * 14f, ((float)rng.NextDouble() - 0.5f) * 14f, true, propsRoot.transform);
            if (go) bouldersPlaced++;
        }

        // 2. Place stone_01 rubble along displaced wall feet in Breakdown chambers.
        var rubbleSpots = new List<(Vector2 xz, float floorY, float yaw)>();
        for (int cz = 1; cz < map.Height - 1; cz++)
        {
            for (int cx = 1; cx < map.Width - 1; cx++)
            {
                if (!map.Walkable(cx, cz)) continue;
                int cid = map.ChamberAt(cx, cz);
                if (cid < 0 || cid >= map.Chambers.Count || !map.Chambers[cid].Breakdown) continue;

                for (int d = 0; d < card.Length; d++)
                {
                    int rx = cx + card[d].dx, rz = cz + card[d].dz;
                    if (map.Walkable(rx, rz)) continue;
                    var (wx, wz) = map.CellToWorld(cx, cz);
                    float along = ((float)rng.NextDouble() - 0.5f) * 0.45f;
                    Vector2 faceN = new Vector2(-card[d].dx, -card[d].dz);
                    Vector3 refPos = new Vector3(
                        wx + card[d].dx * 0.5f - card[d].dz * along,
                        0.22f,
                        wz + card[d].dz * 0.5f + card[d].dx * along);
                    Vector2 edge;
                    if (ProjectOntoDisplacedWall(refPos, faceN, 0.22f, out var hitPos, out var hitN))
                        edge = new Vector2(hitPos.x, hitPos.z) + hitN * 0.14f;
                    else
                        edge = new Vector2(wx + card[d].dx * 0.40f - card[d].dz * along, wz + card[d].dz * 0.40f + card[d].dx * along);
                    if (!IsSafeFromWalkableCellCentres(map, edge, CaveTuningGame.RockPropMinCentreClearance)) continue;
                    float y = FloorSurfaceHeight(map, edge.x, edge.y);
                    rubbleSpots.Add((edge, y, (float)rng.NextDouble() * 360f));
                }
            }
        }

        Shuffle(rubbleSpots, rng);
        for (int i = 0; i < rubbleSpots.Count && caveRockPropRoots.Count < CaveTuningGame.RockPropsPerCaveMax; i++)
        {
            var spot = rubbleSpots[i];
            float size = Mathf.Lerp(CaveTuningGame.WallRubbleMinScale, CaveTuningGame.WallRubbleMaxScale, (float)rng.NextDouble());
            TrySpawnScannedRockProp("stone_01", new Vector3(spot.xz.x, 0f, spot.xz.y), spot.floorY, size, spot.yaw,
                ((float)rng.NextDouble() - 0.5f) * 16f, ((float)rng.NextDouble() - 0.5f) * 16f, false, propsRoot.transform);
        }
    }

    void UpdateCaveRockPropCulling()
    {
        if (!OutingUsesCave || Cave == null || caveRockCullEntries.Count == 0 || !Player) return;
        Vector3 p = Player.transform.position;
        float maxSq = CaveTuningGame.RockPropCullDistance * CaveTuningGame.RockPropCullDistance;
        for (int i = 0; i < caveRockCullEntries.Count; i++)
        {
            var entry = caveRockCullEntries[i];
            float dx = entry.pos.x - p.x;
            float dz = entry.pos.z - p.z;
            bool shouldShow = dx * dx + dz * dz <= maxSq;
            if (shouldShow == entry.visible) continue;
            for (int r = 0; r < entry.renderers.Length; r++)
                if (entry.renderers[r]) entry.renderers[r].enabled = shouldShow;
            caveRockCullEntries[i] = (entry.pos, entry.renderers, shouldShow);
        }
    }
}
