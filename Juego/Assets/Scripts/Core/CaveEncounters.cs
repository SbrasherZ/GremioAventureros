using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    /// <summary>
    /// Cave-only encounter scaling and placement rules for giant caverns and the combat chamber before them.
    /// </summary>
    public static class CaveEncounters
    {
        public const double GiantEnemyMinFactor = 2.0;
        public const double GiantEnemyMaxFactor = 3.0;
        public const int GiantMinGroups = 2;
        public const int GiantMaxGroups = 3;
        public const int GiantGroupMinGapCells = 12;
        public const int GiantGroupRadiusCells = 4;
        public const double GiantFarGroupMinShare = 0.6;
        public const int CompensationRemoved = 1;

        public static bool IsPlainMinion(EnemySpec spec) =>
            spec != null && !spec.IsBoss && spec.Elite == EliteKind.None && spec.Duelist == null;

        /// <summary>
        /// Returns a new list containing roomEnemies plus seeded copies of plain minions up to round(count * [min, max]).
        /// Bosses, elites, and duelists are never copied; if none are plain minions, returns a copy of roomEnemies unchanged.
        /// </summary>
        public static List<EnemySpec> GiantCavernEnemies(IReadOnlyList<EnemySpec> roomEnemies, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (roomEnemies == null || roomEnemies.Count == 0) return new List<EnemySpec>();

            var result = new List<EnemySpec>(roomEnemies.Count);
            var plain = new List<EnemySpec>();
            for (int i = 0; i < roomEnemies.Count; i++)
            {
                var spec = roomEnemies[i];
                result.Add(spec);
                if (IsPlainMinion(spec))
                    plain.Add(spec);
            }
            if (plain.Count == 0) return result;

            double factor = GiantEnemyMinFactor + rng.NextDouble() * (GiantEnemyMaxFactor - GiantEnemyMinFactor);
            int targetTotal = (int)Math.Round(roomEnemies.Count * factor, MidpointRounding.AwayFromZero);
            int extras = targetTotal - result.Count;
            for (int i = 0; i < extras; i++)
            {
                var template = plain[i % plain.Count];
                result.Add(template.CopyWithSeed(rng.Next()));
            }
            return result;
        }

        /// <summary>
        /// Picks up to groups walkable cells in giant at least GiantGroupMinGapCells apart, with the first group placed
        /// at least GiantFarGroupMinShare * giant.Radius away from every spine passage end touching the giant chamber.
        /// Falls back to fewer or closer-to-entrance cells when needed; never returns empty if the chamber has floor.
        /// </summary>
        public static List<(int X, int Z)> GiantGroupCentres(CaveMap map, CaveChamber giant, int groups, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var centres = new List<(int X, int Z)>();
            if (map == null || giant == null || groups <= 0) return centres;

            var cells = new List<(int X, int Z)>();
            for (int z = 0; z < map.Height; z++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (map.Walkable(x, z) && map.ChamberAt(x, z) == giant.Id)
                        cells.Add((x, z));
                }
            }
            if (cells.Count == 0) return centres;

            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }

            var spineEnds = new List<(int X, int Z)>();
            if (map.Passages != null)
            {
                for (int i = 0; i < map.Passages.Count; i++)
                {
                    var p = map.Passages[i];
                    if (p == null || !p.OnSpine || p.CentreLine.Count == 0) continue;
                    if (p.From == giant.Id) spineEnds.Add(p.CentreLine[0]);
                    if (p.To == giant.Id) spineEnds.Add(p.CentreLine[p.CentreLine.Count - 1]);
                }
            }

            double minFarDist = GiantFarGroupMinShare * giant.Radius;
            double minFarDistSq = minFarDist * minFarDist;
            int firstIdx = -1;
            int farthestIdx = 0;
            int bestMinDistSq = -1;

            for (int i = 0; i < cells.Count; i++)
            {
                int minDistSq = MinDistSqTo(cells[i], spineEnds);
                if (minDistSq >= minFarDistSq)
                {
                    firstIdx = i;
                    break;
                }
                if (minDistSq > bestMinDistSq)
                {
                    bestMinDistSq = minDistSq;
                    farthestIdx = i;
                }
            }

            centres.Add(cells[firstIdx >= 0 ? firstIdx : farthestIdx]);

            int minGapSq = GiantGroupMinGapCells * GiantGroupMinGapCells;
            while (centres.Count < groups)
            {
                int nextIdx = -1;
                for (int i = 0; i < cells.Count; i++)
                {
                    if (MinDistSqTo(cells[i], centres) >= minGapSq)
                    {
                        nextIdx = i;
                        break;
                    }
                }
                if (nextIdx < 0) break;
                centres.Add(cells[nextIdx]);
            }

            return centres;
        }

        /// <summary>
        /// Returns the Id of the last non-giant Combat chamber on the spine before the giant chamber (by Id order),
        /// or -1 when there is no giant chamber or no such preceding Combat chamber.
        /// </summary>
        public static int CompensationChamber(CaveMap map)
        {
            if (map == null || map.Chambers == null) return -1;

            int giantId = int.MinValue;
            bool hasGiant = false;
            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var c = map.Chambers[i];
                if (c != null && c.Giant && (!hasGiant || c.Id < giantId))
                {
                    giantId = c.Id;
                    hasGiant = true;
                }
            }
            if (!hasGiant) return -1;

            int bestId = -1;
            for (int i = 0; i < map.Chambers.Count; i++)
            {
                var c = map.Chambers[i];
                if (c == null || c.Giant || !c.OnSpine || c.Kind != DungeonRoomKind.Combat) continue;
                if (c.Id < giantId && c.Id > bestId)
                    bestId = c.Id;
            }
            return bestId;
        }

        static int MinDistSqTo((int X, int Z) cell, List<(int X, int Z)> targets)
        {
            if (targets.Count == 0) return int.MaxValue;
            int minDistSq = int.MaxValue;
            for (int i = 0; i < targets.Count; i++)
            {
                int dx = cell.X - targets[i].X;
                int dz = cell.Z - targets[i].Z;
                int d2 = dx * dx + dz * dz;
                if (d2 < minDistSq) minDistSq = d2;
            }
            return minDistSq;
        }
    }
}
