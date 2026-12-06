using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Balance constants for wild animal yields and forest/meadow placement.
    public static class WildlifeTuning
    {
        public const string HideId = "cuero";
        public const string WoolId = "lana";

        public const int DeerYield = 2;
        public const int BoarYield = 3;
        public const int RabbitYield = 1;
        public const int WildSheepYield = 3;

        public const int GroupsPerMap = 4;

        public const int DeerGroupMin = 1;
        public const int DeerGroupMax = 3;
        public const int BoarGroupMin = 1;
        public const int BoarGroupMax = 2;
        public const int RabbitGroupMin = 1;
        public const int RabbitGroupMax = 2;
        public const int WildSheepGroupMin = 2;
        public const int WildSheepGroupMax = 4;

        public const int MinEntranceDistance = 15;
        public const int MinCampDistance = 12;
        public const int GroupSpreadRadius = 3;
        public const int MinGroupSpacing = GroupSpreadRadius * 2;
    }

    // Pure core rules for huntable wild animal resource yields and deterministic map placement.
    public static class Wildlife
    {
        static readonly Species[] ForestSpecies = { Species.Deer, Species.Boar, Species.Rabbit };
        static readonly Species[] MeadowSpecies = { Species.WildSheep, Species.Deer, Species.Rabbit };

        public static (string itemId, int units) Yield(Species s) => s switch
        {
            Species.Deer => (WildlifeTuning.HideId, WildlifeTuning.DeerYield),
            Species.Boar => (WildlifeTuning.HideId, WildlifeTuning.BoarYield),
            Species.Rabbit => (WildlifeTuning.HideId, WildlifeTuning.RabbitYield),
            Species.WildSheep => (WildlifeTuning.WoolId, WildlifeTuning.WildSheepYield),
            _ => throw new ArgumentOutOfRangeException(nameof(s), s, "Only huntable wild animals yield resources."),
        };

        public static List<(Species species, int X, int Z)> Place(ForestMap map, int entranceX, int entranceZ, int campX, int campZ, Random rng) =>
            Place(map, entranceX, entranceZ, campX, campZ, rng, requiredItemId: null, minRequiredYield: 0);

        public static List<(Species species, int X, int Z)> Place(
            ForestMap map, int entranceX, int entranceZ, int campX, int campZ, Random rng,
            string requiredItemId, int minRequiredYield)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var placed = new List<(Species species, int X, int Z)>();
            if (map == null || map.Nav == null) return placed;

            var nav = map.Nav;
            int minEntSq = WildlifeTuning.MinEntranceDistance * WildlifeTuning.MinEntranceDistance;
            int minCampSq = WildlifeTuning.MinCampDistance * WildlifeTuning.MinCampDistance;
            int spreadR = WildlifeTuning.GroupSpreadRadius;
            int spreadSq = spreadR * spreadR;
            int groupSpacingSq = WildlifeTuning.MinGroupSpacing * WildlifeTuning.MinGroupSpacing;

            var validCells = new List<(int X, int Z)>();
            var tallGrassCells = new List<(int X, int Z)>();
            for (int z = 0; z < nav.Height; z++)
            {
                for (int x = 0; x < nav.Width; x++)
                {
                    if (!IsValidCell(map, x, z)) continue;
                    if (ErrandRun.DistSq(x, z, entranceX, entranceZ) < minEntSq) continue;
                    if (ErrandRun.DistSq(x, z, campX, campZ) < minCampSq) continue;
                    var cell = (x, z);
                    validCells.Add(cell);
                    if (IsTallGrass(map, x, z)) tallGrassCells.Add(cell);
                }
            }

            if (validCells.Count == 0) return placed;

            ErrandRun.Shuffle(validCells, rng);
            ErrandRun.Shuffle(tallGrassCells, rng);

            Species[] biomePool = nav.Relief ? MeadowSpecies : ForestSpecies;
            var usedCells = new HashSet<(int X, int Z)>();
            var groupAnchors = new List<(int X, int Z)>(WildlifeTuning.GroupsPerMap);

            for (int g = 0; g < WildlifeTuning.GroupsPerMap; g++)
            {
                Species species = biomePool[rng.Next(biomePool.Length)];
                var (minCount, maxCount) = GroupSizeRange(species);
                int desired = rng.Next(minCount, maxCount + 1);

                (int X, int Z)? anchor = species == Species.Rabbit
                    ? PickAnchor(tallGrassCells, usedCells, groupAnchors, groupSpacingSq) ?? PickAnchor(validCells, usedCells, groupAnchors, groupSpacingSq)
                    : PickAnchor(validCells, usedCells, groupAnchors, groupSpacingSq);

                if (!anchor.HasValue) break;

                PlaceSpeciesGroup(map, species, anchor.Value, desired, spreadR, spreadSq, entranceX, entranceZ, minEntSq, campX, campZ, minCampSq, groupAnchors, usedCells, placed, rng);
            }

            if (minRequiredYield > 0 && !string.IsNullOrEmpty(requiredItemId))
            {
                int currentYield = YieldSum(placed, requiredItemId);
                while (currentYield < minRequiredYield)
                {
                    Species? species = ExtraSpeciesFor(requiredItemId, nav.Relief, rng);
                    if (!species.HasValue) break;

                    var (minCount, maxCount) = GroupSizeRange(species.Value);
                    int desired = rng.Next(minCount, maxCount + 1);
                    var anchor = PickAnchor(validCells, usedCells, groupAnchors, groupSpacingSq);
                    if (!anchor.HasValue) break;

                    int before = placed.Count;
                    PlaceSpeciesGroup(map, species.Value, anchor.Value, desired, spreadR, spreadSq, entranceX, entranceZ, minEntSq, campX, campZ, minCampSq, groupAnchors, usedCells, placed, rng);
                    if (placed.Count == before) break;
                    currentYield += Yield(species.Value).units * (placed.Count - before);
                }
            }

            return placed;
        }

        static Species? ExtraSpeciesFor(string itemId, bool meadow, Random rng)
        {
            if (string.Equals(itemId, WildlifeTuning.WoolId, StringComparison.Ordinal))
                return Species.WildSheep;
            if (string.Equals(itemId, WildlifeTuning.HideId, StringComparison.Ordinal))
                return meadow ? Species.Deer : (rng.Next(2) == 0 ? Species.Deer : Species.Boar);
            return null;
        }

        static int YieldSum(List<(Species species, int X, int Z)> placed, string itemId)
        {
            int total = 0;
            for (int i = 0; i < placed.Count; i++)
            {
                var (id, units) = Yield(placed[i].species);
                if (string.Equals(id, itemId, StringComparison.Ordinal)) total += units;
            }
            return total;
        }

        static void PlaceSpeciesGroup(
            ForestMap map,
            Species species,
            (int X, int Z) center,
            int desired,
            int spreadR,
            int spreadSq,
            int entranceX,
            int entranceZ,
            int minEntSq,
            int campX,
            int campZ,
            int minCampSq,
            List<(int X, int Z)> groupAnchors,
            HashSet<(int X, int Z)> usedCells,
            List<(Species species, int X, int Z)> placed,
            Random rng)
        {
            groupAnchors.Add(center);

            if (species == Species.Rabbit)
            {
                PlaceRabbitGroup(map, center, desired, spreadR, spreadSq, entranceX, entranceZ, minEntSq, campX, campZ, minCampSq, usedCells, placed, rng);
                return;
            }

            usedCells.Add(center);
            placed.Add((species, center.X, center.Z));

            if (desired <= 1) return;
            var nearby = CollectNearby(map, center, spreadR, spreadSq, entranceX, entranceZ, minEntSq, campX, campZ, minCampSq, usedCells);
            ErrandRun.Shuffle(nearby, rng);
            int extras = Math.Min(desired - 1, nearby.Count);
            for (int i = 0; i < extras; i++)
            {
                var cell = nearby[i];
                usedCells.Add(cell);
                placed.Add((species, cell.X, cell.Z));
            }
        }

        static void PlaceRabbitGroup(
            ForestMap map,
            (int X, int Z) center,
            int desired,
            int spreadR,
            int spreadSq,
            int entranceX,
            int entranceZ,
            int minEntSq,
            int campX,
            int campZ,
            int minCampSq,
            HashSet<(int X, int Z)> usedCells,
            List<(Species species, int X, int Z)> placed,
            Random rng)
        {
            var nearby = CollectNearby(map, center, spreadR, spreadSq, entranceX, entranceZ, minEntSq, campX, campZ, minCampSq, usedCells);
            var grass = new List<(int X, int Z)>();
            var other = new List<(int X, int Z)>();
            for (int i = 0; i < nearby.Count; i++)
            {
                var c = nearby[i];
                if (IsTallGrass(map, c.X, c.Z)) grass.Add(c);
                else other.Add(c);
            }

            ErrandRun.Shuffle(grass, rng);
            ErrandRun.Shuffle(other, rng);

            int added = 0;
            for (int i = 0; i < grass.Count && added < desired; i++)
            {
                usedCells.Add(grass[i]);
                placed.Add((Species.Rabbit, grass[i].X, grass[i].Z));
                added++;
            }
            for (int i = 0; i < other.Count && added < desired; i++)
            {
                usedCells.Add(other[i]);
                placed.Add((Species.Rabbit, other[i].X, other[i].Z));
                added++;
            }
        }

        static (int X, int Z)? PickAnchor(
            List<(int X, int Z)> pool,
            HashSet<(int X, int Z)> usedCells,
            List<(int X, int Z)> existingAnchors,
            int minSpacingSq)
        {
            (int X, int Z)? fallback = null;
            for (int i = 0; i < pool.Count; i++)
            {
                var c = pool[i];
                if (usedCells.Contains(c)) continue;
                fallback ??= c;
                bool spaced = true;
                for (int a = 0; a < existingAnchors.Count; a++)
                {
                    if (ErrandRun.DistSq(c.X, c.Z, existingAnchors[a].X, existingAnchors[a].Z) < minSpacingSq)
                    {
                        spaced = false;
                        break;
                    }
                }
                if (spaced) return c;
            }
            return fallback;
        }

        static List<(int X, int Z)> CollectNearby(
            ForestMap map,
            (int X, int Z) center,
            int radius,
            int radiusSq,
            int entranceX,
            int entranceZ,
            int minEntSq,
            int campX,
            int campZ,
            int minCampSq,
            HashSet<(int X, int Z)> usedCells)
        {
            var nav = map.Nav;
            int x0 = Math.Max(0, center.X - radius);
            int x1 = Math.Min(nav.Width - 1, center.X + radius);
            int z0 = Math.Max(0, center.Z - radius);
            int z1 = Math.Min(nav.Height - 1, center.Z + radius);
            var list = new List<(int X, int Z)>();
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (ErrandRun.DistSq(x, z, center.X, center.Z) > radiusSq) continue;
                    if (!IsValidCell(map, x, z) || usedCells.Contains((x, z))) continue;
                    if (ErrandRun.DistSq(x, z, entranceX, entranceZ) < minEntSq) continue;
                    if (ErrandRun.DistSq(x, z, campX, campZ) < minCampSq) continue;
                    list.Add((x, z));
                }
            }
            return list;
        }

        static bool IsTallGrass(ForestMap map, int x, int z) =>
            map.Ground != null && map.At(x, z) == ForestGround.TallGrass;

        static bool IsValidCell(ForestMap map, int x, int z)
        {
            var nav = map.Nav;
            if (nav == null || !nav.InBounds(x, z) || nav.Cell(x, z) != CaveCell.Floor) return false;
            if (map.Ground != null)
            {
                var g = map.At(x, z);
                if (g == ForestGround.Shallow || g == ForestGround.Deep || g == ForestGround.Bridge
                    || g == ForestGround.Building || g == ForestGround.Fence)
                    return false;
            }
            return true;
        }

        static (int min, int max) GroupSizeRange(Species s) => s switch
        {
            Species.Deer => (WildlifeTuning.DeerGroupMin, WildlifeTuning.DeerGroupMax),
            Species.Boar => (WildlifeTuning.BoarGroupMin, WildlifeTuning.BoarGroupMax),
            Species.Rabbit => (WildlifeTuning.RabbitGroupMin, WildlifeTuning.RabbitGroupMax),
            Species.WildSheep => (WildlifeTuning.WildSheepGroupMin, WildlifeTuning.WildSheepGroupMax),
            _ => (1, 1),
        };
    }
}
