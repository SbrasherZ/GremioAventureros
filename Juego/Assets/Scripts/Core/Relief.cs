using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    /// <summary>
    /// Tuning constants and profiles for outdoor terrain relief, flattening, and walkable slope limits.
    /// </summary>
    public static class ReliefTuning
    {
        public const float MaxWalkStep = 0.5f;
        public const float MaxDiagStep = 0.7f;
        public const float StepEpsilon = 1e-4f;
        public const int MaxRelaxIterations = 256;
        public const int MaxStepSweepPasses = 64;
        public const float UnboundedHeight = 1e6f;
        public const float UnboundedCheckThreshold = 5e5f;
        public const float HalfBlend = 0.5f;

        // Rolling meadow height-field profile (amplitude in metres, wavelength in cells).
        public const float MeadowAmplitude = 9.0f;
        public const float MeadowWavelength = 42f;
        public const int MeadowOctaves = 3;
        public const float DefaultPersistence = 0.45f;
        public const float DefaultLacunarity = 2.0f;

        public const int PathSmoothPasses = 4;
        public const float MinRescaleSpan = 1e-4f;

        // Deterministic integer lattice hash constants for value noise.
        public const uint NoisePrimeX = 374761393u;
        public const uint NoisePrimeZ = 668265263u;
        public const uint NoisePrimeSeed = 2147483647u;
        public const uint NoiseMixA = 2246822519u;
        public const uint NoiseMixB = 3266489917u;
        public const uint NoiseHashMask = 0x00ffffffu;
        public const int NoiseOctaveSeedStep = 1013904223;
        public const int NoiseOffsetSeedX = 1664525;
        public const int NoiseOffsetSeedZ = 1013904223;
        public const float NoiseOffsetSpan = 256f;

        public static readonly ReliefProfile MeadowProfile = new ReliefProfile
        {
            Amplitude = MeadowAmplitude,
            Wavelength = MeadowWavelength,
            Octaves = MeadowOctaves,
            Persistence = DefaultPersistence,
            Lacunarity = DefaultLacunarity,
        };
    }

    /// <summary>
    /// Value-noise parameters describing an outdoor terrain relief profile.
    /// </summary>
    public struct ReliefProfile
    {
        public float Amplitude;
        public float Wavelength;
        public int Octaves;
        public float Persistence;
        public float Lacunarity;
    }

    /// <summary>
    /// Pure terrain relief rules: seeded smooth value noise, level/path flattening with smooth blends,
    /// walkable neighbour step guarantees, and bilinear ground height interpolation.
    /// </summary>
    public static class Relief
    {
        static readonly (int dx, int dz)[] Dir8 =
        {
            (1, 0), (-1, 0), (0, 1), (0, -1),
            (1, 1), (1, -1), (-1, 1), (-1, -1),
        };

        /// <summary>
        /// Writes a deterministic smooth multi-octave value noise height field into map.Heights.
        /// </summary>
        public static void FillHeightField(CaveMap map, ReliefProfile profile, int seed)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            int w = map.Width, h = map.Height, total = w * h;
            if (total <= 0) return;
            if (map.Heights == null || map.Heights.Length != total)
                map.Heights = new float[total];

            int octaves = Math.Max(1, profile.Octaves);
            float baseWavelength = Math.Max(1f, profile.Wavelength);
            float persistence = profile.Persistence > 0f ? profile.Persistence : ReliefTuning.DefaultPersistence;
            float lacunarity = profile.Lacunarity > 0f ? profile.Lacunarity : ReliefTuning.DefaultLacunarity;

            var freqs = new float[octaves];
            var amps = new float[octaves];
            var offX = new float[octaves];
            var offZ = new float[octaves];
            var seeds = new int[octaves];
            float ampSum = 0f;

            for (int o = 0; o < octaves; o++)
            {
                freqs[o] = (float)Math.Pow(lacunarity, o) / baseWavelength;
                amps[o] = (float)Math.Pow(persistence, o);
                ampSum += amps[o];
                int oSeed = unchecked(seed + o * ReliefTuning.NoiseOctaveSeedStep);
                seeds[o] = oSeed;
                offX[o] = Hash01(o, ReliefTuning.NoiseOffsetSeedX, oSeed) * ReliefTuning.NoiseOffsetSpan;
                offZ[o] = Hash01(o, ReliefTuning.NoiseOffsetSeedZ, oSeed) * ReliefTuning.NoiseOffsetSpan;
            }

            float invAmpSum = ampSum > 0f ? 1f / ampSum : 1f;
            float scale = invAmpSum * profile.Amplitude;
            var heights = map.Heights;

            // Outer octave loop caches lattice corners along each row while producing identical values.
            for (int o = 0; o < octaves; o++)
            {
                float freq = freqs[o];
                float ox = offX[o];
                float oz = offZ[o];
                float weight = amps[o] * scale;
                int oSeed = seeds[o];
                bool first = o == 0;

                for (int z = 0; z < h; z++)
                {
                    float fz = z * freq + oz;
                    int z0 = (int)Math.Floor(fz);
                    float tz = Smoothstep(fz - z0);
                    int row = z * w;
                    int prevX0 = int.MinValue;
                    float v00 = 0f, v10 = 0f, v01 = 0f, v11 = 0f;

                    for (int x = 0; x < w; x++)
                    {
                        float fx = x * freq + ox;
                        int x0 = (int)Math.Floor(fx);
                        if (x0 != prevX0)
                        {
                            prevX0 = x0;
                            v00 = Hash01(x0, z0, oSeed);
                            v10 = Hash01(x0 + 1, z0, oSeed);
                            v01 = Hash01(x0, z0 + 1, oSeed);
                            v11 = Hash01(x0 + 1, z0 + 1, oSeed);
                        }
                        float tx = Smoothstep(fx - x0);
                        float v0 = v00 + (v10 - v00) * tx;
                        float v1 = v01 + (v11 - v01) * tx;
                        float val = (v0 + (v1 - v0) * tz) * weight;
                        if (first) heights[row + x] = val;
                        else heights[row + x] += val;
                    }
                }
            }
        }

        /// <summary>
        /// Bilinearly interpolated ground height in metres at world coordinates (worldX, worldZ).
        /// Returns 0 when map.Relief is false.
        /// </summary>
        public static float GroundHeight(CaveMap map, float worldX, float worldZ)
        {
            if (map == null || !map.Relief || map.Heights == null || map.Width <= 0 || map.Height <= 0 || map.CellSize <= 0f)
                return 0f;
            float gx = worldX / map.CellSize + map.Entrance.X;
            float gz = worldZ / map.CellSize + map.Entrance.Z;
            return SampleRawGridHeight(map, gx, gz);
        }

        /// <summary>
        /// Flattens all given cells to a single target height and smoothly blends surrounding ground within blendRadius.
        /// Optionally marks the flattened cells in locked so later passes preserve their level.
        /// </summary>
        public static void FlattenCells(CaveMap map, IReadOnlyList<(int X, int Z)> cells, float targetHeight, int blendRadius, bool[] locked = null)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (cells == null || cells.Count == 0 || map.Heights == null) return;

            int w = map.Width, h = map.Height;
            int minX = w, maxX = -1, minZ = h, maxZ = -1;
            for (int i = 0; i < cells.Count; i++)
            {
                int x = cells[i].X, z = cells[i].Z;
                if (!map.InBounds(x, z)) continue;
                int idx = z * w + x;
                map.Heights[idx] = targetHeight;
                if (locked != null && idx < locked.Length) locked[idx] = true;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (z < minZ) minZ = z;
                if (z > maxZ) maxZ = z;
            }

            if (blendRadius <= 0 || maxX < minX) return;

            int r = blendRadius;
            int rSq = r * r;
            int bx0 = Math.Max(0, minX - r), bx1 = Math.Min(w - 1, maxX + r);
            int bz0 = Math.Max(0, minZ - r), bz1 = Math.Min(h - 1, maxZ + r);
            int bw = bx1 - bx0 + 1, bh = bz1 - bz0 + 1, bTotal = bw * bh;

            var inSet = new bool[bTotal];
            var minDistSq = new int[bTotal];
            for (int i = 0; i < bTotal; i++) minDistSq[i] = int.MaxValue;

            for (int i = 0; i < cells.Count; i++)
            {
                int x = cells[i].X, z = cells[i].Z;
                if (!map.InBounds(x, z)) continue;
                int bIdx = (z - bz0) * bw + (x - bx0);
                inSet[bIdx] = true;
                minDistSq[bIdx] = 0;
            }

            for (int i = 0; i < cells.Count; i++)
            {
                int cx = cells[i].X, cz = cells[i].Z;
                if (!map.InBounds(cx, cz)) continue;
                if (IsInterior8(inSet, bw, bh, cx - bx0, cz - bz0)) continue;

                int x0 = Math.Max(bx0, cx - r), x1 = Math.Min(bx1, cx + r);
                int z0 = Math.Max(bz0, cz - r), z1 = Math.Min(bz1, cz + r);
                for (int z = z0; z <= z1; z++)
                {
                    int dz = z - cz;
                    int dzSq = dz * dz;
                    int bRow = (z - bz0) * bw - bx0;
                    for (int x = x0; x <= x1; x++)
                    {
                        int dx = x - cx;
                        int dSq = dx * dx + dzSq;
                        if (dSq > rSq) continue;
                        int bIdx = bRow + x;
                        if (dSq < minDistSq[bIdx]) minDistSq[bIdx] = dSq;
                    }
                }
            }

            float denom = r + 1f;
            var heights = map.Heights;
            for (int z = bz0; z <= bz1; z++)
            {
                int row = z * w;
                int bRow = (z - bz0) * bw - bx0;
                for (int x = bx0; x <= bx1; x++)
                {
                    int dSq = minDistSq[bRow + x];
                    if (dSq <= 0 || dSq > rSq) continue;
                    int idx = row + x;
                    if (locked != null && idx < locked.Length && locked[idx]) continue;
                    float t = (float)Math.Sqrt(dSq) / denom;
                    float s = Smoothstep(t);
                    heights[idx] = targetHeight + (heights[idx] - targetHeight) * s;
                }
            }
        }

        /// <summary>
        /// Flattens the given cells to their average height with a smooth surround blend; returns that level.
        /// </summary>
        public static float FlattenCellsToAverage(CaveMap map, IReadOnlyList<(int X, int Z)> cells, int blendRadius, bool[] locked = null)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (cells == null || cells.Count == 0 || map.Heights == null) return 0f;

            double sum = 0;
            int count = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                int x = cells[i].X, z = cells[i].Z;
                if (!map.InBounds(x, z)) continue;
                sum += map.Heights[z * map.Width + x];
                count++;
            }
            if (count == 0) return 0f;
            float avg = (float)(sum / count);
            FlattenCells(map, cells, avg, blendRadius, locked);
            return avg;
        }

        /// <summary>
        /// Flattens water cells to one constant level (lowest cell height so water sits in the valley and never runs uphill)
        /// with a smooth blend into the banks, locking the water cells if a lock array is supplied.
        /// </summary>
        public static float FlattenWater(CaveMap map, IReadOnlyList<(int X, int Z)> waterCells, int blendRadius, bool[] locked = null)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (waterCells == null || waterCells.Count == 0 || map.Heights == null) return 0f;

            float minH = float.MaxValue;
            for (int i = 0; i < waterCells.Count; i++)
            {
                int x = waterCells[i].X, z = waterCells[i].Z;
                if (!map.InBounds(x, z)) continue;
                float h = map.Heights[z * map.Width + x];
                if (h < minH) minH = h;
            }
            if (minH == float.MaxValue) return 0f;
            FlattenCells(map, waterCells, minH, blendRadius, locked);
            return minH;
        }

        /// <summary>
        /// Grades a path along its centerline: smooths elevation longitudinally (respecting locked cells such as
        /// water crossings), flattens across the road width, and blends smoothly into surrounding ground.
        /// </summary>
        public static void FlattenPath(CaveMap map, IReadOnlyList<(float X, float Z)> centerline, float halfWidth, int blendRadius, int smoothWindow, bool[] locked = null)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (centerline == null || centerline.Count == 0 || map.Heights == null) return;

            int w = map.Width, h = map.Height;
            int n = centerline.Count;
            var profile = new float[n];
            var pointLocked = new bool[n];

            float minPx = w, maxPx = 0f, minPz = h, maxPz = 0f;
            for (int i = 0; i < n; i++)
            {
                float px = centerline[i].X, pz = centerline[i].Z;
                if (px < minPx) minPx = px;
                if (px > maxPx) maxPx = px;
                if (pz < minPz) minPz = pz;
                if (pz > maxPz) maxPz = pz;

                profile[i] = SampleRawGridHeight(map, px, pz);
                int ix = ForestGenerator.Clamp((int)Math.Round(px), 0, w - 1);
                int iz = ForestGenerator.Clamp((int)Math.Round(pz), 0, h - 1);
                if (locked != null && locked[iz * w + ix])
                {
                    pointLocked[i] = true;
                    profile[i] = map.Heights[iz * w + ix];
                }
            }

            if (smoothWindow > 0 && n > 1)
            {
                var next = new float[n];
                for (int pass = 0; pass < ReliefTuning.PathSmoothPasses; pass++)
                {
                    for (int i = 0; i < n; i++)
                    {
                        if (pointLocked[i]) { next[i] = profile[i]; continue; }
                        int lo = Math.Max(0, i - smoothWindow);
                        int hi = Math.Min(n - 1, i + smoothWindow);
                        float sum = 0f;
                        for (int j = lo; j <= hi; j++) sum += profile[j];
                        next[i] = sum / (hi - lo + 1);
                    }
                    Array.Copy(next, profile, n);
                }
            }

            float totalR = Math.Max(0f, halfWidth) + Math.Max(0, blendRadius);
            float totalRSq = totalR * totalR;
            int rCeil = (int)Math.Ceiling(totalR);
            int bx0 = Math.Max(0, (int)Math.Floor(minPx) - rCeil);
            int bx1 = Math.Min(w - 1, (int)Math.Ceiling(maxPx) + rCeil);
            int bz0 = Math.Max(0, (int)Math.Floor(minPz) - rCeil);
            int bz1 = Math.Min(h - 1, (int)Math.Ceiling(maxPz) + rCeil);
            int bw = bx1 - bx0 + 1, bh = bz1 - bz0 + 1, bTotal = bw * bh;
            if (bTotal <= 0) return;

            var bestDistSq = new float[bTotal];
            var bestH = new float[bTotal];
            for (int i = 0; i < bTotal; i++) bestDistSq[i] = float.MaxValue;

            for (int i = 0; i < n; i++)
            {
                float px = centerline[i].X, pz = centerline[i].Z, ph = profile[i];
                int x0 = Math.Max(bx0, (int)Math.Floor(px) - rCeil);
                int x1 = Math.Min(bx1, (int)Math.Ceiling(px) + rCeil);
                int z0 = Math.Max(bz0, (int)Math.Floor(pz) - rCeil);
                int z1 = Math.Min(bz1, (int)Math.Ceiling(pz) + rCeil);
                for (int z = z0; z <= z1; z++)
                {
                    float dz = z - pz;
                    float dzSq = dz * dz;
                    int bRow = (z - bz0) * bw - bx0;
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x - px;
                        float dSq = dx * dx + dzSq;
                        if (dSq > totalRSq) continue;
                        int bIdx = bRow + x;
                        if (dSq < bestDistSq[bIdx])
                        {
                            bestDistSq[bIdx] = dSq;
                            bestH[bIdx] = ph;
                        }
                    }
                }
            }

            var heights = map.Heights;
            for (int z = bz0; z <= bz1; z++)
            {
                int row = z * w;
                int bRow = (z - bz0) * bw - bx0;
                for (int x = bx0; x <= bx1; x++)
                {
                    int bIdx = bRow + x;
                    float dSq = bestDistSq[bIdx];
                    if (dSq > totalRSq) continue;
                    int idx = row + x;
                    if (locked != null && idx < locked.Length && locked[idx]) continue;
                    float d = (float)Math.Sqrt(dSq);
                    if (d <= halfWidth || blendRadius <= 0)
                        heights[idx] = bestH[bIdx];
                    else
                    {
                        float t = (d - halfWidth) / blendRadius;
                        float s = Smoothstep(t);
                        heights[idx] = bestH[bIdx] + (heights[idx] - bestH[bIdx]) * s;
                    }
                }
            }
        }

        /// <summary>
        /// Projects walkable cell heights onto the exact Lipschitz feasible set so every straight 4-neighbour pair
        /// differs by at most MaxWalkStep and every diagonal 8-neighbour pair differs by at most MaxDiagStep,
        /// preserving feasible locked cells and converging by construction.
        /// </summary>
        public static void EnforceWalkStepLimits(CaveMap map, bool[] locked = null)
        {
            if (map == null || map.Heights == null) return;
            int w = map.Width, h = map.Height, total = w * h;
            if (total <= 0) return;

            float straightLim = ReliefTuning.MaxWalkStep - ReliefTuning.StepEpsilon;
            float diagLim = ReliefTuning.MaxDiagStep - ReliefTuning.StepEpsilon;

            var cells = map.Cells;
            var walkable = new bool[total];
            bool hasLocked = false;
            int lockLen = locked != null ? locked.Length : 0;
            for (int i = 0; i < total; i++)
            {
                bool wk = cells != null && i < cells.Length && cells[i] != CaveCell.Rock;
                walkable[i] = wk;
                if (wk && i < lockLen && locked[i])
                    hasLocked = true;
            }

            var clamped = new float[total];
            Array.Copy(map.Heights, clamped, total);

            // First clamp unlocked heights into the feasible interval imposed by locked cells.
            if (hasLocked)
            {
                var lockMax = new float[total];
                var lockMin = new float[total];
                for (int i = 0; i < total; i++)
                {
                    if (walkable[i] && i < lockLen && locked[i])
                    {
                        float hv = map.Heights[i];
                        lockMax[i] = hv;
                        lockMin[i] = hv;
                    }
                    else
                    {
                        lockMax[i] = ReliefTuning.UnboundedHeight;
                        lockMin[i] = -ReliefTuning.UnboundedHeight;
                    }
                }

                SweepUpperEnvelope(lockMax, walkable, w, h, straightLim, diagLim);
                SweepLowerEnvelope(lockMin, walkable, w, h, straightLim, diagLim);

                for (int i = 0; i < total; i++)
                {
                    if (!walkable[i]) continue;
                    float lo = lockMin[i], hi = lockMax[i];
                    if (lo <= hi)
                    {
                        if (clamped[i] < lo) clamped[i] = lo;
                        else if (clamped[i] > hi) clamped[i] = hi;
                    }
                    else
                    {
                        // If two locked sets are mutually infeasible, midpoint resolves the conflict while keeping step limits.
                        clamped[i] = (lo + hi) * ReliefTuning.HalfBlend;
                    }
                }
            }

            // Symmetric L-infinity optimal projection: midpoint of exact upper and lower Lipschitz envelopes.
            var upper = new float[total];
            var lower = new float[total];
            Array.Copy(clamped, upper, total);
            Array.Copy(clamped, lower, total);

            SweepUpperEnvelope(upper, walkable, w, h, straightLim, diagLim);
            SweepLowerEnvelope(lower, walkable, w, h, straightLim, diagLim);

            var heights = map.Heights;
            for (int i = 0; i < total; i++)
                if (walkable[i])
                    heights[i] = (upper[i] + lower[i]) * ReliefTuning.HalfBlend;
        }

        /// <summary>
        /// True when every pair of 8-neighbour walkable cells satisfies MaxWalkStep (straight) and MaxDiagStep (diagonal).
        /// </summary>
        public static bool CheckWalkStepLimits(CaveMap map)
        {
            if (map == null || map.Heights == null || map.Cells == null) return true;
            int w = map.Width, h = map.Height;
            var cells = map.Cells;
            var heights = map.Heights;
            for (int z = 0; z < h; z++)
            {
                int row = z * w;
                bool hasNextZ = z + 1 < h;
                int nextRow = row + w;
                for (int x = 0; x < w; x++)
                {
                    int idx = row + x;
                    if (cells[idx] == CaveCell.Rock) continue;
                    float ha = heights[idx];

                    if (x + 1 < w && cells[idx + 1] != CaveCell.Rock
                        && Math.Abs(ha - heights[idx + 1]) > ReliefTuning.MaxWalkStep)
                        return false;
                    if (hasNextZ)
                    {
                        if (cells[nextRow + x] != CaveCell.Rock
                            && Math.Abs(ha - heights[nextRow + x]) > ReliefTuning.MaxWalkStep)
                            return false;
                        if (x + 1 < w && cells[nextRow + x + 1] != CaveCell.Rock
                            && Math.Abs(ha - heights[nextRow + x + 1]) > ReliefTuning.MaxDiagStep)
                            return false;
                        if (x > 0 && cells[nextRow + x - 1] != CaveCell.Rock
                            && Math.Abs(ha - heights[nextRow + x - 1]) > ReliefTuning.MaxDiagStep)
                            return false;
                    }
                }
            }
            return true;
        }

        /// <summary>
        /// Finds the minimum and maximum heights among all walkable cells; returns false if no walkable cell exists.
        /// </summary>
        public static bool WalkableHeightBounds(CaveMap map, out float minHeight, out float maxHeight)
        {
            minHeight = float.MaxValue;
            maxHeight = float.MinValue;
            if (map == null || map.Heights == null || map.Cells == null) return false;

            int total = map.Width * map.Height;
            var cells = map.Cells;
            var heights = map.Heights;
            bool found = false;
            for (int i = 0; i < total; i++)
            {
                if (cells[i] == CaveCell.Rock) continue;
                float v = heights[i];
                if (v < minHeight) minHeight = v;
                if (v > maxHeight) maxHeight = v;
                found = true;
            }
            if (!found) { minHeight = 0f; maxHeight = 0f; }
            return found;
        }

        /// <summary>
        /// Applies a uniform affine transform to all heights in map.Heights so [fromMin, fromMin + fromSpan]
        /// maps to [toMin, toMin + toSpan], preserving flat regions.
        /// </summary>
        public static void RescaleHeights(CaveMap map, float fromMin, float fromSpan, float toMin, float toSpan)
        {
            if (map == null || map.Heights == null || fromSpan <= ReliefTuning.MinRescaleSpan) return;
            float scale = toSpan / fromSpan;
            var heights = map.Heights;
            for (int i = 0; i < heights.Length; i++)
                heights[i] = toMin + (heights[i] - fromMin) * scale;
        }

        /// <summary>
        /// Quintic smoothstep mapping [0, 1] -> [0, 1] with zero first and second derivatives at endpoints.
        /// </summary>
        public static float Smoothstep(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        internal static float SampleRawGridHeight(CaveMap map, float gx, float gz)
        {
            int maxX = map.Width - 1;
            int maxZ = map.Height - 1;
            if (gx < 0f) gx = 0f;
            else if (gx > maxX) gx = maxX;
            if (gz < 0f) gz = 0f;
            else if (gz > maxZ) gz = maxZ;

            int x0 = (int)Math.Floor(gx);
            int z0 = (int)Math.Floor(gz);
            int x1 = x0 < maxX ? x0 + 1 : maxX;
            int z1 = z0 < maxZ ? z0 + 1 : maxZ;
            float tx = gx - x0;
            float tz = gz - z0;

            int row0 = z0 * map.Width;
            int row1 = z1 * map.Width;
            float h00 = map.Heights[row0 + x0];
            float h10 = map.Heights[row0 + x1];
            float h01 = map.Heights[row1 + x0];
            float h11 = map.Heights[row1 + x1];
            float h0 = h00 + (h10 - h00) * tx;
            float h1 = h01 + (h11 - h01) * tx;
            return h0 + (h1 - h0) * tz;
        }

        static void SweepUpperEnvelope(float[] u, bool[] walkable, int w, int h, float straightLim, float diagLim)
        {
            bool changed = true;
            for (int pass = 0; pass < ReliefTuning.MaxStepSweepPasses && changed; pass++)
            {
                changed = false;
                if (SweepUpperDirection(u, walkable, w, h, 0, w, 1, 0, h, 1, straightLim, diagLim)) changed = true;
                if (SweepUpperDirection(u, walkable, w, h, w - 1, -1, -1, 0, h, 1, straightLim, diagLim)) changed = true;
                if (SweepUpperDirection(u, walkable, w, h, w - 1, -1, -1, h - 1, -1, -1, straightLim, diagLim)) changed = true;
                if (SweepUpperDirection(u, walkable, w, h, 0, w, 1, h - 1, -1, -1, straightLim, diagLim)) changed = true;
            }
            if (changed)
                FinishUpperEnvelopeQueue(u, walkable, w, h, straightLim, diagLim);
        }

        static bool SweepUpperDirection(float[] u, bool[] walkable, int w, int h,
            int xStart, int xEnd, int xStep, int zStart, int zEnd, int zStep, float straightLim, float diagLim)
        {
            bool changed = false;
            float threshold = ReliefTuning.UnboundedCheckThreshold;
            for (int z = zStart; z != zEnd; z += zStep)
            {
                int prevZ = z - zStep;
                bool hasPrevZ = prevZ >= 0 && prevZ < h;
                int row = z * w;
                int prevRow = prevZ * w;

                for (int x = xStart; x != xEnd; x += xStep)
                {
                    int idx = row + x;
                    if (!walkable[idx]) continue;

                    float cur = u[idx];
                    float best = cur;
                    int prevX = x - xStep;
                    bool hasPrevX = prevX >= 0 && prevX < w;

                    if (hasPrevX)
                    {
                        int nIdx = row + prevX;
                        if (walkable[nIdx])
                        {
                            float nv = u[nIdx];
                            if (nv < threshold && nv + straightLim < best) best = nv + straightLim;
                        }
                    }
                    if (hasPrevZ)
                    {
                        int nIdx = prevRow + x;
                        if (walkable[nIdx])
                        {
                            float nv = u[nIdx];
                            if (nv < threshold && nv + straightLim < best) best = nv + straightLim;
                        }
                        if (hasPrevX)
                        {
                            int dIdx = prevRow + prevX;
                            if (walkable[dIdx])
                            {
                                float nv = u[dIdx];
                                if (nv < threshold && nv + diagLim < best) best = nv + diagLim;
                            }
                        }
                        int nextX = x + xStep;
                        if (nextX >= 0 && nextX < w)
                        {
                            int dIdx = prevRow + nextX;
                            if (walkable[dIdx])
                            {
                                float nv = u[dIdx];
                                if (nv < threshold && nv + diagLim < best) best = nv + diagLim;
                            }
                        }
                    }

                    if (best < cur)
                    {
                        u[idx] = best;
                        changed = true;
                    }
                }
            }
            return changed;
        }

        static void FinishUpperEnvelopeQueue(float[] u, bool[] walkable, int w, int h, float straightLim, float diagLim)
        {
            int total = w * h;
            var queue = new Queue<int>();
            var inQueue = new bool[total];
            float threshold = ReliefTuning.UnboundedCheckThreshold;

            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    if (!walkable[idx] || u[idx] >= threshold) continue;
                    for (int d = 0; d < Dir8.Length; d++)
                    {
                        int nx = x + Dir8[d].dx, nz = z + Dir8[d].dz;
                        if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                        int nIdx = nz * w + nx;
                        if (!walkable[nIdx]) continue;
                        float lim = (Dir8[d].dx == 0 || Dir8[d].dz == 0) ? straightLim : diagLim;
                        if (u[idx] + lim < u[nIdx])
                        {
                            if (!inQueue[idx]) { inQueue[idx] = true; queue.Enqueue(idx); }
                            break;
                        }
                    }
                }

            while (queue.Count > 0)
            {
                int idx = queue.Dequeue();
                inQueue[idx] = false;
                int x = idx % w, z = idx / w;
                float hv = u[idx];
                for (int d = 0; d < Dir8.Length; d++)
                {
                    int nx = x + Dir8[d].dx, nz = z + Dir8[d].dz;
                    if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                    int nIdx = nz * w + nx;
                    if (!walkable[nIdx]) continue;
                    float lim = (Dir8[d].dx == 0 || Dir8[d].dz == 0) ? straightLim : diagLim;
                    float cand = hv + lim;
                    if (cand < u[nIdx])
                    {
                        u[nIdx] = cand;
                        if (!inQueue[nIdx]) { inQueue[nIdx] = true; queue.Enqueue(nIdx); }
                    }
                }
            }
        }

        static void SweepLowerEnvelope(float[] l, bool[] walkable, int w, int h, float straightLim, float diagLim)
        {
            bool changed = true;
            for (int pass = 0; pass < ReliefTuning.MaxStepSweepPasses && changed; pass++)
            {
                changed = false;
                if (SweepLowerDirection(l, walkable, w, h, 0, w, 1, 0, h, 1, straightLim, diagLim)) changed = true;
                if (SweepLowerDirection(l, walkable, w, h, w - 1, -1, -1, 0, h, 1, straightLim, diagLim)) changed = true;
                if (SweepLowerDirection(l, walkable, w, h, w - 1, -1, -1, h - 1, -1, -1, straightLim, diagLim)) changed = true;
                if (SweepLowerDirection(l, walkable, w, h, 0, w, 1, h - 1, -1, -1, straightLim, diagLim)) changed = true;
            }
            if (changed)
                FinishLowerEnvelopeQueue(l, walkable, w, h, straightLim, diagLim);
        }

        static bool SweepLowerDirection(float[] l, bool[] walkable, int w, int h,
            int xStart, int xEnd, int xStep, int zStart, int zEnd, int zStep, float straightLim, float diagLim)
        {
            bool changed = false;
            float threshold = -ReliefTuning.UnboundedCheckThreshold;
            for (int z = zStart; z != zEnd; z += zStep)
            {
                int prevZ = z - zStep;
                bool hasPrevZ = prevZ >= 0 && prevZ < h;
                int row = z * w;
                int prevRow = prevZ * w;

                for (int x = xStart; x != xEnd; x += xStep)
                {
                    int idx = row + x;
                    if (!walkable[idx]) continue;

                    float cur = l[idx];
                    float best = cur;
                    int prevX = x - xStep;
                    bool hasPrevX = prevX >= 0 && prevX < w;

                    if (hasPrevX)
                    {
                        int nIdx = row + prevX;
                        if (walkable[nIdx])
                        {
                            float nv = l[nIdx];
                            if (nv > threshold && nv - straightLim > best) best = nv - straightLim;
                        }
                    }
                    if (hasPrevZ)
                    {
                        int nIdx = prevRow + x;
                        if (walkable[nIdx])
                        {
                            float nv = l[nIdx];
                            if (nv > threshold && nv - straightLim > best) best = nv - straightLim;
                        }
                        if (hasPrevX)
                        {
                            int dIdx = prevRow + prevX;
                            if (walkable[dIdx])
                            {
                                float nv = l[dIdx];
                                if (nv > threshold && nv - diagLim > best) best = nv - diagLim;
                            }
                        }
                        int nextX = x + xStep;
                        if (nextX >= 0 && nextX < w)
                        {
                            int dIdx = prevRow + nextX;
                            if (walkable[dIdx])
                            {
                                float nv = l[dIdx];
                                if (nv > threshold && nv - diagLim > best) best = nv - diagLim;
                            }
                        }
                    }

                    if (best > cur)
                    {
                        l[idx] = best;
                        changed = true;
                    }
                }
            }
            return changed;
        }

        static void FinishLowerEnvelopeQueue(float[] l, bool[] walkable, int w, int h, float straightLim, float diagLim)
        {
            int total = w * h;
            var queue = new Queue<int>();
            var inQueue = new bool[total];
            float threshold = -ReliefTuning.UnboundedCheckThreshold;

            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int idx = z * w + x;
                    if (!walkable[idx] || l[idx] <= threshold) continue;
                    for (int d = 0; d < Dir8.Length; d++)
                    {
                        int nx = x + Dir8[d].dx, nz = z + Dir8[d].dz;
                        if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                        int nIdx = nz * w + nx;
                        if (!walkable[nIdx]) continue;
                        float lim = (Dir8[d].dx == 0 || Dir8[d].dz == 0) ? straightLim : diagLim;
                        if (l[idx] - lim > l[nIdx])
                        {
                            if (!inQueue[idx]) { inQueue[idx] = true; queue.Enqueue(idx); }
                            break;
                        }
                    }
                }

            while (queue.Count > 0)
            {
                int idx = queue.Dequeue();
                inQueue[idx] = false;
                int x = idx % w, z = idx / w;
                float hv = l[idx];
                for (int d = 0; d < Dir8.Length; d++)
                {
                    int nx = x + Dir8[d].dx, nz = z + Dir8[d].dz;
                    if (nx < 0 || nx >= w || nz < 0 || nz >= h) continue;
                    int nIdx = nz * w + nx;
                    if (!walkable[nIdx]) continue;
                    float lim = (Dir8[d].dx == 0 || Dir8[d].dz == 0) ? straightLim : diagLim;
                    float cand = hv - lim;
                    if (cand > l[nIdx])
                    {
                        l[nIdx] = cand;
                        if (!inQueue[nIdx]) { inQueue[nIdx] = true; queue.Enqueue(nIdx); }
                    }
                }
            }
        }

        static float Hash01(int ix, int iz, int seed)
        {
            unchecked
            {
                uint h = (uint)ix * ReliefTuning.NoisePrimeX ^ (uint)iz * ReliefTuning.NoisePrimeZ ^ (uint)seed * ReliefTuning.NoisePrimeSeed;
                h ^= h >> 16;
                h *= ReliefTuning.NoiseMixA;
                h ^= h >> 13;
                h *= ReliefTuning.NoiseMixB;
                h ^= h >> 16;
                return (h & ReliefTuning.NoiseHashMask) / (float)ReliefTuning.NoiseHashMask;
            }
        }

        static bool IsInterior8(bool[] set, int w, int h, int x, int z)
        {
            if (x <= 0 || x >= w - 1 || z <= 0 || z >= h - 1) return false;
            return set[z * w + x - 1] && set[z * w + x + 1]
                && set[(z - 1) * w + x] && set[(z + 1) * w + x]
                && set[(z - 1) * w + x - 1] && set[(z - 1) * w + x + 1]
                && set[(z + 1) * w + x - 1] && set[(z + 1) * w + x + 1];
        }
    }
}
