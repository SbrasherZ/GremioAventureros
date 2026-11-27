using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public static class ErrandRunTuning
    {
        public const double SoloEnemyFactor = 0.7, PairEnemyFactor = 0.85, FullPartyEnemyFactor = 1.0;
        public const int FullPartySize = 3, MinGroupEnemies = 1;
        public const int BanditLevel = 3, BanditPericia = 25;
        public const int GatherUnitsPerSpot = 3, DefaultUnitsPerSpot = 1;
        public const float PickupHoldSeconds = 2.5f, ReturnRadiusMetres = 4f;
    }

    // Party scaling and cloning for an errand before building enemies and tracking progress.
    public static class ErrandRunRules
    {
        // Deep-copies an Errand (including Zone, Enemies and Goals) so ScaleToParty never mutates the saved board mission.
        public static Errand Copy(Errand source)
        {
            if (source == null) return null;

            ErrandZone zoneCopy = source.Zone == null ? null : new ErrandZone
            {
                Id = source.Zone.Id,
                Seed = source.Zone.Seed,
                Uses = source.Zone.Uses,
                Root = source.Zone.Root,
                MapId = source.Zone.MapId,
                Distance = source.Zone.Distance,
            };

            var enemiesCopy = new List<ErrandEnemyGroup>(source.Enemies?.Count ?? 0);
            if (source.Enemies != null)
                for (int i = 0; i < source.Enemies.Count; i++)
                {
                    var g = source.Enemies[i];
                    if (g != null)
                        enemiesCopy.Add(new ErrandEnemyGroup { Species = g.Species, Spot = g.Spot, Count = g.Count });
                }

            var goalsCopy = new List<ErrandGoal>(source.Goals?.Count ?? 0);
            if (source.Goals != null)
                for (int i = 0; i < source.Goals.Count; i++)
                {
                    var g = source.Goals[i];
                    if (g != null)
                        goalsCopy.Add(new ErrandGoal { Kind = g.Kind, Spot = g.Spot, ItemId = g.ItemId, Count = g.Count });
                }

            return new Errand
            {
                TemplateId = source.TemplateId,
                MapId = source.MapId,
                Biome = source.Biome,
                SignerId = source.SignerId,
                SignerName = source.SignerName,
                Title = source.Title,
                Body = source.Body,
                Seed = source.Seed,
                Reward = source.Reward,
                Hours = source.Hours,
                Type = source.Type,
                Rank = source.Rank,
                Night = source.Night,
                Distance = source.Distance,
                Zone = zoneCopy,
                Enemies = enemiesCopy,
                Goals = goalsCopy,
            };
        }

        public static void ScaleToParty(Errand errand, int partySize)
        {
            if (errand == null) throw new ArgumentNullException(nameof(errand));
            double factor = partySize <= 1 ? ErrandRunTuning.SoloEnemyFactor
                : partySize == 2 ? ErrandRunTuning.PairEnemyFactor : ErrandRunTuning.FullPartyEnemyFactor;

            if (errand.Enemies != null)
                for (int i = 0; i < errand.Enemies.Count; i++)
                {
                    var g = errand.Enemies[i];
                    if (g != null && g.Count > 0)
                        g.Count = Math.Max(ErrandRunTuning.MinGroupEnemies, (int)Math.Round(g.Count * factor, MidpointRounding.AwayFromZero));
                }

            if (errand.Goals == null) return;
            for (int i = 0; i < errand.Goals.Count; i++)
            {
                var goal = errand.Goals[i];
                if (goal == null || goal.Kind != ErrandGoalKind.Clear) continue;
                int total = 0;
                if (errand.Enemies != null)
                    for (int j = 0; j < errand.Enemies.Count; j++)
                        if (errand.Enemies[j] != null && errand.Enemies[j].Spot == goal.Spot) total += errand.Enemies[j].Count;
                goal.Count = total;
            }
        }
    }

    // Deterministic enemy specs built from an errand's enemy groups.
    public static class ErrandEncounters
    {
        static readonly GoblinWeapon[] GoblinWeapons =
            { GoblinWeapon.Club, GoblinWeapon.Spear, GoblinWeapon.Daggers, GoblinWeapon.Bow };

        public static List<(EnemySpec Spec, ErrandSpot Spot)> Specs(Errand errand, int seed)
        {
            if (errand == null) throw new ArgumentNullException(nameof(errand));
            var list = new List<(EnemySpec Spec, ErrandSpot Spot)>();
            if (errand.Enemies == null) return list;

            var rng = new Random(seed);
            for (int i = 0; i < errand.Enemies.Count; i++)
            {
                var group = errand.Enemies[i];
                if (group == null || group.Count <= 0) continue;
                for (int k = 0; k < group.Count; k++) list.Add((BuildSpec(group.Species, rng), group.Spot));
            }
            return list;
        }

        static EnemySpec BuildSpec(ErrandSpecies species, Random rng)
        {
            int specSeed = rng.Next(1, int.MaxValue);
            switch (species)
            {
                case ErrandSpecies.Goblin:
                    return new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapons[rng.Next(GoblinWeapons.Length)], Seed = specSeed };
                case ErrandSpecies.Wolf:
                    return new EnemySpec { Species = Species.Wolf, Seed = specSeed };
                case ErrandSpecies.Slime:
                    return new EnemySpec { Species = Species.Slime, Seed = specSeed };
                case ErrandSpecies.Bandit:
                    var cls = DuelRules.SkilledClasses[rng.Next(DuelRules.SkilledClasses.Length)];
                    var duelist = new Duelist { Class = cls, Pericia = ErrandRunTuning.BanditPericia, Stats = StatRules.Suggested(cls, ErrandRunTuning.BanditLevel), Skilled = false };
                    return new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(duelist), Duelist = duelist, Seed = specSeed };
                default:
                    throw new ArgumentOutOfRangeException(nameof(species), species, "Unsupported errand species.");
            }
        }
    }

    public sealed class ErrandPickup { public (int X, int Z) Position; public string ItemId; public int Units; public bool Taken; public int GoalIndex; }

    // Pure runtime progress tracker for playing an errand on a generated forest map.
    public sealed class ErrandRun
    {
        readonly List<ErrandPickup> pickups = new List<ErrandPickup>();
        readonly Dictionary<string, int> extraGathered = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly int[] done;

        public Errand Errand { get; }
        public ForestMap Map { get; }
        public IReadOnlyList<ErrandPickup> Pickups => pickups;
        public int[] Done => (int[])done.Clone();

        public ErrandRun(Errand errand, ForestMap map, int seed)
        {
            Errand = errand ?? throw new ArgumentNullException(nameof(errand));
            Map = map ?? throw new ArgumentNullException(nameof(map));
            int goalCount = errand.Goals?.Count ?? 0;
            done = new int[goalCount];
            if (goalCount == 0) return;

            var rng = new Random(seed);
            var usedCells = new HashSet<(int X, int Z)>();
            bool recoverAtCamp = errand.Type == ErrandType.Recover && HasCampEnemies(errand);
            var camps = map.SpotsOf(ForestSpotKind.Camp);
            ForestSpot camp = camps.Count > 0 ? camps[0] : null;

            for (int g = 0; g < goalCount; g++)
            {
                var goal = errand.Goals[g];
                if (goal == null || goal.Kind != ErrandGoalKind.Bring || goal.Count <= 0) continue;

                var kind = SpotKindFor(goal.ItemId);
                var pool = UnusedSpots(map, kind, usedCells);
                bool usingItems = kind == ForestSpotKind.Item;
                if (pool.Count == 0 && kind != ForestSpotKind.Item) { pool = UnusedSpots(map, ForestSpotKind.Item, usedCells); usingItems = true; }
                if (pool.Count == 0) continue;

                Shuffle(pool, rng);
                if (recoverAtCamp && usingItems && camp != null) SortNearestToCamp(pool, map, camp.X, camp.Z);

                int perSpot = UnitsPerSpot(goal.ItemId);
                int count = Math.Min((goal.Count + perSpot - 1) / perSpot, pool.Count);
                int start = pickups.Count, remaining = goal.Count;
                for (int i = 0; i < count; i++)
                {
                    var spot = pool[i];
                    usedCells.Add((spot.X, spot.Z));
                    int units = Math.Min(perSpot, remaining);
                    remaining -= units;
                    pickups.Add(new ErrandPickup { Position = (spot.X, spot.Z), ItemId = goal.ItemId, Units = units, GoalIndex = g });
                }
                for (int r = 0; r < remaining; r++) pickups[start + (r % count)].Units++;
            }
        }

        public bool Take(int pickupIndex)
        {
            if (pickupIndex < 0 || pickupIndex >= pickups.Count || pickups[pickupIndex].Taken) return false;
            pickups[pickupIndex].Taken = true;
            AddProgress(pickups[pickupIndex].GoalIndex, pickups[pickupIndex].Units);
            return true;
        }

        public void EnemyDown(ErrandSpot spot)
        {
            if (Errand.Goals == null) return;
            for (int i = 0; i < Errand.Goals.Count; i++)
                if (Errand.Goals[i] != null && Errand.Goals[i].Kind == ErrandGoalKind.Clear && Errand.Goals[i].Spot == spot)
                    AddProgress(i, 1);
        }

        // Records extra gathered units (e.g. felled wood), advancing matching Bring goals and adding to GatheredUnits().
        public bool AddGathered(string itemId, int units)
        {
            if (string.IsNullOrEmpty(itemId) || units <= 0) return false;
            extraGathered[itemId] = (extraGathered.TryGetValue(itemId, out int had) ? had : 0) + units;
            if (Errand.Goals != null)
            {
                int remaining = units;
                for (int i = 0; i < Errand.Goals.Count && remaining > 0; i++)
                {
                    var goal = Errand.Goals[i];
                    if (goal == null || goal.Kind != ErrandGoalKind.Bring || !Eq(goal.ItemId, itemId)) continue;
                    int need = goal.Count - done[i];
                    if (need <= 0) continue;
                    int applied = Math.Min(need, remaining);
                    AddProgress(i, applied);
                    remaining -= applied;
                }
            }
            return true;
        }

        public ErrandOutcome Evaluate(bool groupFell, bool expired) => ErrandRules.Evaluate(Errand, done, groupFell, expired);

        // Sums units gathered per item id across all taken pickups and extra gathered resources.
        public Dictionary<string, int> GatheredUnits()
        {
            var totals = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < pickups.Count; i++)
            {
                var pk = pickups[i];
                if (pk == null || !pk.Taken || string.IsNullOrEmpty(pk.ItemId) || pk.Units <= 0) continue;
                totals[pk.ItemId] = (totals.TryGetValue(pk.ItemId, out int had) ? had : 0) + pk.Units;
            }
            foreach (var pair in extraGathered)
            {
                if (string.IsNullOrEmpty(pair.Key) || pair.Value <= 0) continue;
                totals[pair.Key] = (totals.TryGetValue(pair.Key, out int had) ? had : 0) + pair.Value;
            }
            return totals;
        }

        void AddProgress(int goalIndex, int amount)
        {
            if (goalIndex >= 0 && goalIndex < done.Length && amount > 0)
                done[goalIndex] = Math.Min(Errand.Goals[goalIndex].Count, done[goalIndex] + amount);
        }

        static bool HasCampEnemies(Errand e)
        {
            if (e.Enemies == null) return false;
            for (int i = 0; i < e.Enemies.Count; i++)
                if (e.Enemies[i] != null && e.Enemies[i].Spot == ErrandSpot.Camp && e.Enemies[i].Count > 0) return true;
            return false;
        }

        static ForestSpotKind SpotKindFor(string id) =>
            Eq(id, "hierbas") ? ForestSpotKind.Herb : Eq(id, "madera") ? ForestSpotKind.Wood
            : Eq(id, "piedra") ? ForestSpotKind.Stone : (Eq(id, "pez_rio") || Eq(id, "carpa_dorada")) ? ForestSpotKind.Fish
            : ForestSpotKind.Item;

        static int UnitsPerSpot(string id) =>
            !string.IsNullOrEmpty(id) && (Eq(id, "hierbas") || Eq(id, "madera") || Eq(id, "piedra") || id.StartsWith("mineral_", StringComparison.OrdinalIgnoreCase))
                ? ErrandRunTuning.GatherUnitsPerSpot : ErrandRunTuning.DefaultUnitsPerSpot;

        static List<ForestSpot> UnusedSpots(ForestMap map, ForestSpotKind kind, HashSet<(int X, int Z)> used)
        {
            var raw = map.SpotsOf(kind);
            var seen = new HashSet<(int X, int Z)>();
            var list = new List<ForestSpot>(raw.Count);
            for (int i = 0; i < raw.Count; i++)
            {
                var s = raw[i];
                var cell = (s.X, s.Z);
                if (!used.Contains(cell) && seen.Add(cell) && (map.Nav == null || map.Nav.Walkable(s.X, s.Z))) list.Add(s);
            }
            return list;
        }

        static void SortNearestToCamp(List<ForestSpot> spots, ForestMap map, int cx, int cz)
        {
            var nav = map.Nav;
            int campChamber = nav != null && nav.ChamberGrid != null ? nav.ChamberAt(cx, cz) : -1;
            if (campChamber < 0 && nav != null && nav.CoreChamberId >= 0 && nav.Chambers.Count > nav.CoreChamberId)
                campChamber = nav.CoreChamberId;

            var keyed = new List<(ForestSpot Spot, int OutsideRank, int DistSq, int Order)>(spots.Count);
            for (int i = 0; i < spots.Count; i++)
            {
                var s = spots[i];
                bool insideCamp = campChamber >= 0 && nav != null && nav.ChamberAt(s.X, s.Z) == campChamber;
                int outsideRank = insideCamp ? 0 : 1;
                int distSq = (s.X - cx) * (s.X - cx) + (s.Z - cz) * (s.Z - cz);
                keyed.Add((s, outsideRank, distSq, i));
            }
            keyed.Sort((a, b) => a.OutsideRank != b.OutsideRank ? a.OutsideRank.CompareTo(b.OutsideRank)
                : a.DistSq != b.DistSq ? a.DistSq.CompareTo(b.DistSq) : a.Order.CompareTo(b.Order));
            for (int i = 0; i < keyed.Count; i++) spots[i] = keyed[i].Spot;
        }

        static void Shuffle<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
        }

        static bool Eq(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
