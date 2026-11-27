using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Named balance constants for felling standing trees on forest errand maps.
    public static class FellingTuning
    {
        public const float FellSeconds = 20f;           // seconds holding E to fell one tree at Woodcutter level 1
        public const float FellSecondsAtMax = 8f;       // seconds holding E to fell one tree at Woodcutter level 100

        public const string WoodItemId = "madera";
        public const int WoodUnitsPerTree = 3;          // units of 'madera' yielded by one felled tree
        public const int WoodcutterXpPerTree = 10;      // Woodcutter experience awarded per felled tree

        public const double BaseWolfChance = 0.35;      // chance to attract wolves after the first tree of a streak
        public const double WolfChancePerStreak = 0.10; // extra chance per earlier tree in the current streak
        public const double MaxWolfChance = 1.0;        // upper bound on wolf attraction chance
        public const double StreakResetSeconds = 60.0;  // seconds without finishing a tree before the streak resets

        public const int MinWolvesPerTrigger = 1;       // minimum wolves spawned when a noise trigger fires
        public const int MaxWolvesPerTrigger = 2;       // maximum wolves spawned when a noise trigger fires
        public const int MaxAliveNoiseWolves = 4;       // cap on living noise-attracted wolves at once
        public const float WolfSpawnMinMetres = 25f;    // minimum distance from the felled tree to spawn noise wolves
        public const float WolfSpawnMaxMetres = 40f;    // maximum distance from the felled tree to spawn noise wolves
        public const float WolfMinSpawnSpreadMetres = 2f; // preferred spacing between wolves spawned together
        public const int GoalSnapRadiusCells = 4;       // fallback radius when snapping player cell to walkable nav
    }

    // Tracks the player's recent tree-felling streak so consecutive trees raise wolf attraction until 60 s pass.
    public sealed class FellingStreak
    {
        double lastFellAt = double.NegativeInfinity;

        public int Count { get; private set; }

        // Number of trees in the current streak at time 'now' (0 once StreakResetSeconds have elapsed since the last tree).
        public int CurrentCount(double now)
        {
            if (Count > 0 && now - lastFellAt >= FellingTuning.StreakResetSeconds)
                return 0;
            return Count;
        }

        // Wolf attraction chance if a tree were finished at time 'now'.
        public double NextWolfChance(double now) => FellingRules.WolfChance(CurrentCount(now));

        // Records a finished tree at 'now' and returns how many earlier trees were already in this streak.
        public int RecordFell(double now)
        {
            int earlier = CurrentCount(now);
            Count = earlier + 1;
            lastFellAt = now;
            return earlier;
        }

        public void Reset()
        {
            Count = 0;
            lastFellAt = double.NegativeInfinity;
        }
    }

    // Pure Unity-free rules for tree felling, wolf noise attraction, and wolf spawn cell selection.
    public static class FellingRules
    {
        public static bool IsFellable(ForestPropKind kind) =>
            kind == ForestPropKind.Tree || kind == ForestPropKind.Pine;

        public static bool IsFellable(ForestProp prop) =>
            prop != null && IsFellable(prop.Kind);

        // Linear felling duration from FellSeconds at Woodcutter level 1 down to FellSecondsAtMax at level 100.
        public static float FellSeconds(int woodcutterLevel)
        {
            int level = woodcutterLevel < GatherTuning.MinLevel
                ? GatherTuning.MinLevel
                : woodcutterLevel > GatherTuning.MaxLevel
                    ? GatherTuning.MaxLevel
                    : woodcutterLevel;
            float share = (float)(level - GatherTuning.MinLevel) / (GatherTuning.MaxLevel - GatherTuning.MinLevel);
            return FellingTuning.FellSeconds + (FellingTuning.FellSecondsAtMax - FellingTuning.FellSeconds) * share;
        }

        public static double WolfChance(int earlierTreesInStreak)
        {
            int earlier = earlierTreesInStreak > 0 ? earlierTreesInStreak : 0;
            double chance = FellingTuning.BaseWolfChance + earlier * FellingTuning.WolfChancePerStreak;
            return chance > FellingTuning.MaxWolfChance ? FellingTuning.MaxWolfChance : chance;
        }

        // Rolls whether felling noise attracts wolves and how many (1..2), capped by remaining capacity under MaxAliveNoiseWolves.
        public static int RollWolfSpawnCount(int earlierTreesInStreak, int aliveNoiseWolves, Random rng, bool forceTrigger = false)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            int alive = aliveNoiseWolves > 0 ? aliveNoiseWolves : 0;
            int capacity = FellingTuning.MaxAliveNoiseWolves - alive;
            if (capacity <= 0) return 0;

            bool triggered = forceTrigger || rng.NextDouble() < WolfChance(earlierTreesInStreak);
            if (!triggered) return 0;

            int rolled = rng.Next(FellingTuning.MinWolvesPerTrigger, FellingTuning.MaxWolvesPerTrigger + 1);
            return rolled < capacity ? rolled : capacity;
        }

        public static EnemySpec CreateWolfSpec(Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            return new EnemySpec { Species = Species.Wolf, Seed = rng.Next(1, int.MaxValue) };
        }

        // Picks up to 'count' walkable cells 25..40 m from treeCell that can reach playerCell via CaveFlow.
        // Prefers cells within CaveNavTuning.FlowRadius steps and interior walkable cells so wolves route cleanly.
        public static List<(int X, int Z)> PickWolfSpawnCells(
            CaveMap nav,
            (int X, int Z) treeCell,
            (int X, int Z) playerCell,
            int count,
            Random rng,
            ISet<(int X, int Z)> excludedCells = null)
        {
            var picked = new List<(int X, int Z)>();
            if (nav == null || rng == null || count <= 0) return picked;

            var goal = playerCell;
            if (!nav.Walkable(goal.X, goal.Z))
            {
                var snapped = nav.NearestWalkable(goal.X, goal.Z, FellingTuning.GoalSnapRadiusCells);
                if (!snapped.HasValue) return picked;
                goal = snapped.Value;
            }

            var flow = new CaveFlow(nav, goal.X, goal.Z, nav.Width * nav.Height);
            var (tx, tz) = nav.CellToWorld(treeCell.X, treeCell.Z);
            float minSq = FellingTuning.WolfSpawnMinMetres * FellingTuning.WolfSpawnMinMetres;
            float maxSq = FellingTuning.WolfSpawnMaxMetres * FellingTuning.WolfSpawnMaxMetres;

            var nearOpen = new List<(int X, int Z)>();
            var nearEdge = new List<(int X, int Z)>();
            var farOpen = new List<(int X, int Z)>();
            var farEdge = new List<(int X, int Z)>();

            for (int z = 0; z < nav.Height; z++)
            {
                for (int x = 0; x < nav.Width; x++)
                {
                    if (!nav.Walkable(x, z)) continue;
                    int steps = flow.DistanceAt(x, z);
                    if (steps < 0) continue;
                    if (excludedCells != null && excludedCells.Contains((x, z))) continue;

                    var (wx, wz) = nav.CellToWorld(x, z);
                    float dx = wx - tx;
                    float dz = wz - tz;
                    float dSq = dx * dx + dz * dz;
                    if (dSq < minSq || dSq > maxSq) continue;

                    bool interior = nav.Walkable(x - 1, z) && nav.Walkable(x + 1, z) && nav.Walkable(x, z - 1) && nav.Walkable(x, z + 1);
                    bool withinFlow = steps <= CaveNavTuning.FlowRadius;
                    if (withinFlow)
                    {
                        if (interior) nearOpen.Add((x, z));
                        else nearEdge.Add((x, z));
                    }
                    else
                    {
                        if (interior) farOpen.Add((x, z));
                        else farEdge.Add((x, z));
                    }
                }
            }

            Shuffle(nearOpen, rng);
            Shuffle(nearEdge, rng);
            Shuffle(farOpen, rng);
            Shuffle(farEdge, rng);

            var candidates = new List<(int X, int Z)>(nearOpen.Count + nearEdge.Count + farOpen.Count + farEdge.Count);
            candidates.AddRange(nearOpen);
            candidates.AddRange(nearEdge);
            candidates.AddRange(farOpen);
            candidates.AddRange(farEdge);
            if (candidates.Count == 0) return picked;

            float spreadSq = FellingTuning.WolfMinSpawnSpreadMetres * FellingTuning.WolfMinSpawnSpreadMetres;
            var pickedWorld = new List<(float X, float Z)>(count);

            for (int n = 0; n < count; n++)
            {
                int chosenIdx = FindCandidateIndex(nav, candidates, picked, pickedWorld, spreadSq);
                if (chosenIdx < 0)
                    chosenIdx = FindCandidateIndex(nav, candidates, picked, pickedWorld, 0f);
                if (chosenIdx < 0) break;

                var cell = candidates[chosenIdx];
                picked.Add(cell);
                pickedWorld.Add(nav.CellToWorld(cell.X, cell.Z));
            }
            return picked;
        }

        static int FindCandidateIndex(
            CaveMap nav,
            List<(int X, int Z)> candidates,
            List<(int X, int Z)> alreadyPicked,
            List<(float X, float Z)> pickedWorld,
            float minSpreadSq)
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (alreadyPicked.Contains(c)) continue;
                if (minSpreadSq > 0f && pickedWorld.Count > 0)
                {
                    var (wx, wz) = nav.CellToWorld(c.X, c.Z);
                    bool tooClose = false;
                    for (int j = 0; j < pickedWorld.Count; j++)
                    {
                        float dx = wx - pickedWorld[j].X;
                        float dz = wz - pickedWorld[j].Z;
                        if (dx * dx + dz * dz < minSpreadSq) { tooClose = true; break; }
                    }
                    if (tooClose) continue;
                }
                return i;
            }
            return -1;
        }

        static void Shuffle<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
