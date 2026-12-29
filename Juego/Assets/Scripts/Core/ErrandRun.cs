using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public static class ErrandRunTuning
    {
        public const double SoloEnemyFactor = 0.7, PairEnemyFactor = 0.85, FullPartyEnemyFactor = 1.0;
        public const int FullPartySize = 3, MinGroupEnemies = 1;
        public const int BanditLevel = 3, BanditPericia = 25;
        public const int BanditLevelRankE = 18, BanditPericiaRankE = 35;
        // Indexed by (int)errand.Rank; ranks past the end use the last entry.
        public static readonly int[] BanditLevels = { BanditLevel, BanditLevelRankE };
        public static readonly int[] BanditPericias = { BanditPericia, BanditPericiaRankE };
        // From this rank on: elite group leaders and the verb twists (defend elite, escort lure, herd wolves).
        public const Rank TwistMinRank = Rank.E;
        public const int EliteGroupMinCount = 3;
        public const int BridgeRepairRadius = 12, BridgeRepairSpacing = 4; // metres: the sections stay in sight of the bridge and apart from each other
        public const int GatherUnitsPerSpot = 3, DefaultUnitsPerSpot = 1;
        public const float PickupHoldSeconds = 2.5f, ReturnRadiusMetres = 4f;
        public const int TrackClueMinSpacing = 6, InvestigateClueMinSpacing = 6, MinHerdEntranceDistance = 15, EscortStartSearchRadius = 4, CampFallbackRadius = 8, NoGoalIndex = -1;
        public const int CulpritSeedSalt = 0x51A73B;

        // Rank E verbs (Nest, Beast, Raid, Cargo); distances in cells (1 cell = 1 m).
        public const int NestMinSpacing = 12, NestMinEntranceDistance = 20;
        public const int BeastLairs = 3, BeastLairMinSpacing = 15;
        public const double BeastFleeFraction = 0.5, BeastSecondFleeFraction = 0.25;
        public const float BeastEmpower = 1.5f;
        // A Beast goal whose ItemId is this hunts a bear (its first lair the map's den, if any); with none, the dire wolf.
        public const string BearBeastId = "oso";
        public const string BearHideId = "piel_oso", BearClawId = "garra_oso", BearMeatId = "carne_oso";
        public const int BearHideUnits = 1, BearClawUnits = 2, BearMeatUnits = 3;
        public const int RaidSiteRadius = 10, RaidSiteMinCampDistance = 3, RaidPileMinSpacing = 3, RaidFireClearance = 2;
        public const int RaidPileOrder = 0, RaidHornOrder = 1;
        public const int CargoMaxHits = 3;
        public const double CargoSeconds = 300;
        public const int BeastSeedSalt = 0x4B3A57, NestSeedSalt = 0x2E57, RaidSeedSalt = 0x7A1D;
    }

    // Party scaling and cloning for an errand before building enemies and tracking progress.
    public static class ErrandRunRules
    {
        public static bool HasRankTwists(Errand errand) => errand != null && errand.Rank >= ErrandRunTuning.TwistMinRank;

        public static int ByRank(int[] values, Rank rank) => values[Math.Min((int)rank, values.Length - 1)];

        // What a nest breeds: the species of the first Wolf or Slime group.
        public static ErrandSpecies? NestSpecies(Errand errand) =>
            FirstGroup(errand, g => g.Species == ErrandSpecies.Wolf || g.Species == ErrandSpecies.Slime)?.Species;

        // Who answers a raided camp's horn: the species of the first Bandit or Goblin group at Camp.
        public static ErrandSpecies? RaidCampSpecies(Errand errand) =>
            FirstGroup(errand, g => g.Spot == ErrandSpot.Camp && (g.Species == ErrandSpecies.Bandit || g.Species == ErrandSpecies.Goblin))?.Species;

        // The marked beast of this errand is a bear (the Beast goal says so), not the dire wolf.
        public static bool BeastIsBear(Errand errand)
        {
            if (errand?.Goals == null) return false;
            foreach (var g in errand.Goals)
                if (g != null && g.Kind == ErrandGoalKind.Beast && g.ItemId == ErrandRunTuning.BearBeastId) return true;
            return false;
        }

        // What a felled bear gives when it is skinned and butchered.
        public static LootNode BearCarcass((int X, int Z) cell)
        {
            var node = new LootNode { Kind = LootNodeKind.Ground, X = cell.X, Z = cell.Z };
            node.Contents.Add((ErrandRunTuning.BearHideId, ErrandRunTuning.BearHideUnits));
            node.Contents.Add((ErrandRunTuning.BearClawId, ErrandRunTuning.BearClawUnits));
            node.Contents.Add((ErrandRunTuning.BearMeatId, ErrandRunTuning.BearMeatUnits));
            return node;
        }

        // The marked beast breaks off below half health, and again below a quarter.
        public static bool BeastFleesAt(int fleesSoFar, double healthFraction) =>
            fleesSoFar == 0 ? healthFraction < ErrandRunTuning.BeastFleeFraction
            : fleesSoFar == 1 && healthFraction < ErrandRunTuning.BeastSecondFleeFraction;

        static ErrandEnemyGroup FirstGroup(Errand errand, Func<ErrandEnemyGroup, bool> match)
        {
            if (errand?.Enemies == null) return null;
            for (int i = 0; i < errand.Enemies.Count; i++)
                if (errand.Enemies[i] != null && match(errand.Enemies[i])) return errand.Enemies[i];
            return null;
        }

        // Deep-copies an Errand (including Zone, Enemies, Goals and Suspects) so ScaleToParty never mutates the saved board mission.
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

            var suspectsCopy = new List<ErrandSuspect>(source.Suspects?.Count ?? 0);
            if (source.Suspects != null)
                for (int i = 0; i < source.Suspects.Count; i++)
                {
                    var s = source.Suspects[i];
                    if (s != null)
                        suspectsCopy.Add(new ErrandSuspect { Id = s.Id, Name = s.Name, Clues = s.Clues != null ? new List<string>(s.Clues) : new List<string>(0) });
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
                Suspects = suspectsCopy,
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
            bool twists = ErrandRunRules.HasRankTwists(errand);
            for (int i = 0; i < errand.Enemies.Count; i++)
            {
                var group = errand.Enemies[i];
                if (group == null || group.Count <= 0) continue;
                bool eliteLeader = twists && group.Count >= ErrandRunTuning.EliteGroupMinCount
                    && (group.Species == ErrandSpecies.Goblin || group.Species == ErrandSpecies.Wolf);
                for (int k = 0; k < group.Count; k++)
                    list.Add((eliteLeader && k == 0 ? BuildElite(group.Species, rng) : BuildSpec(group.Species, errand.Rank, rng), group.Spot));
            }
            return list;
        }

        // Rank E+ defend: one extra elite on the final wave (the Patrol group's species if Goblin or Wolf, else an armoured Goblin); null below.
        public static EnemySpec DefendFinalWaveElite(Errand errand, int seed)
        {
            if (!ErrandRunRules.HasRankTwists(errand)) return null;
            var rng = new Random(seed);
            if (errand.Enemies != null)
                for (int i = 0; i < errand.Enemies.Count; i++)
                {
                    var g = errand.Enemies[i];
                    if (g != null && g.Spot == ErrandSpot.Patrol && (g.Species == ErrandSpecies.Goblin || g.Species == ErrandSpecies.Wolf))
                        return BuildElite(g.Species, rng);
                }
            return EnemyGenerator.Elite(Species.Goblin, EliteKind.Armoured, rng.Next(1, int.MaxValue));
        }

        // The marked beast: a Swift elite wolf made tougher by Empower, or a bear (already as tough: no Empower).
        public static EnemySpec BeastSpec(Errand errand, int seed)
        {
            int specSeed = new Random(unchecked(seed ^ ErrandRunTuning.BeastSeedSalt)).Next(1, int.MaxValue);
            if (ErrandRunRules.BeastIsBear(errand)) return new EnemySpec { Species = Species.Bear, Seed = specSeed };
            var spec = EnemyGenerator.Elite(Species.Wolf, EliteKind.Swift, specSeed);
            spec.Empower = ErrandRunTuning.BeastEmpower;
            return spec;
        }

        // One more enemy of a group's species, built as the group's own (a nest's brood, a horn's reinforcement).
        public static EnemySpec Spawned(ErrandSpecies species, Rank rank, int seed) => BuildSpec(species, rank, new Random(seed));

        // Wolf elites are always Swift; Goblin elites are Armoured or Swift from the seeded stream.
        static EnemySpec BuildElite(ErrandSpecies species, Random rng)
        {
            int specSeed = rng.Next(1, int.MaxValue);
            if (species == ErrandSpecies.Wolf) return EnemyGenerator.Elite(Species.Wolf, EliteKind.Swift, specSeed);
            return EnemyGenerator.Elite(Species.Goblin, rng.Next(2) == 0 ? EliteKind.Armoured : EliteKind.Swift, specSeed);
        }

        static EnemySpec BuildSpec(ErrandSpecies species, Rank rank, Random rng)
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
                    var duelist = new Duelist
                    {
                        Class = cls, Pericia = ErrandRunRules.ByRank(ErrandRunTuning.BanditPericias, rank),
                        Stats = StatRules.Suggested(cls, ErrandRunRules.ByRank(ErrandRunTuning.BanditLevels, rank)), Skilled = false
                    };
                    return new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(duelist), Duelist = duelist, Bandit = true, Seed = specSeed };
                default:
                    throw new ArgumentOutOfRangeException(nameof(species), species, "Unsupported errand species.");
            }
        }
    }

    public sealed class ErrandPickup { public (int X, int Z) Position; public string ItemId; public int Units; public bool Taken; public int GoalIndex; public bool Carcass; }

    // Lost: runtime only (never saved); a herd sheep killed by wolves, which can no longer be penned.
    public sealed class ErrandSite { public (int X, int Z) Position; public ErrandGoalKind Kind; public int GoalIndex; public int Order; public bool Done; public bool Lost; }

    // Pure runtime progress tracker for playing an errand on a generated forest or meadow map.
    public sealed class ErrandRun
    {
        static readonly ForestSpotKind[] HerdTiers =
        {
            ForestSpotKind.Clearing, ForestSpotKind.Farm, ForestSpotKind.Item,
            ForestSpotKind.Wood, ForestSpotKind.Herb, ForestSpotKind.Stone, ForestSpotKind.Patrol
        };
        static readonly ForestSpotKind[] RepairTiers =
        {
            ForestSpotKind.Farm, ForestSpotKind.Clearing, ForestSpotKind.Item, // a fence is never on a bridge: see PlaceBridgeRepairs
            ForestSpotKind.Wood, ForestSpotKind.Herb, ForestSpotKind.Stone, ForestSpotKind.Patrol
        };
        static readonly ForestSpotKind[] DefendTiers =
        {
            ForestSpotKind.Clearing, ForestSpotKind.Farm, ForestSpotKind.Item,
            ForestSpotKind.Wood, ForestSpotKind.Herb, ForestSpotKind.Stone, ForestSpotKind.Patrol, ForestSpotKind.Entrance
        };
        static readonly ForestSpotKind[] EscortDestTiers =
        {
            ForestSpotKind.Item, ForestSpotKind.Clearing, ForestSpotKind.Farm
        };
        static readonly ForestSpotKind[] EscortFallbackTiers =
        {
            ForestSpotKind.Wood, ForestSpotKind.Herb, ForestSpotKind.Stone, ForestSpotKind.Patrol, ForestSpotKind.Bridge
        };
        static readonly ForestSpotKind[] InvestigateTiers =
        {
            ForestSpotKind.Item, ForestSpotKind.Clearing, ForestSpotKind.Farm, ForestSpotKind.Patrol
        };
        static readonly ForestSpotKind[] InvestigateFallbackTiers =
        {
            ForestSpotKind.Wood, ForestSpotKind.Herb, ForestSpotKind.Stone, ForestSpotKind.Bridge
        };
        static readonly ForestSpotKind[] TrackPrimaryTiers =
        {
            ForestSpotKind.Patrol, ForestSpotKind.Item, ForestSpotKind.Clearing
        };
        static readonly ForestSpotKind[] TrackFallbackTiers =
        {
            ForestSpotKind.Wood, ForestSpotKind.Herb, ForestSpotKind.Stone, ForestSpotKind.Farm, ForestSpotKind.Bridge
        };
        static readonly ForestSpotKind[] NestTiers = { ForestSpotKind.Patrol, ForestSpotKind.Clearing, ForestSpotKind.Stone };
        static readonly ForestSpotKind[] BeastLairTiers = { ForestSpotKind.Clearing, ForestSpotKind.Patrol, ForestSpotKind.Item };
        static readonly ForestSpotKind[] SpacedFallbackTiers =
        {
            ForestSpotKind.Item, ForestSpotKind.Wood, ForestSpotKind.Herb, ForestSpotKind.Stone, ForestSpotKind.Farm, ForestSpotKind.Bridge
        };

        readonly List<ErrandPickup> pickups = new List<ErrandPickup>();
        readonly List<ErrandSite> sites = new List<ErrandSite>();
        readonly Dictionary<string, int> extraGathered = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly Dictionary<string, int> spent = new Dictionary<string, int>(StringComparer.Ordinal);
        // Base loot (ForestLoot): runtime only, never saved; it adds to GatheredUnits but never to goal progress.
        readonly List<LootNode> loot = new List<LootNode>();
        readonly Dictionary<string, int> lootGathered = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly int seed;
        readonly int[] done;
        readonly ErrandSuspect culpritSuspect;
        bool accused;

        public Errand Errand { get; }
        public ForestMap Map { get; }
        public IReadOnlyList<ErrandPickup> Pickups => pickups;
        public IReadOnlyList<ErrandSite> Sites => sites;
        public IReadOnlyList<LootNode> Loot => loot;
        // Copper found loose or in containers; settled on top of the errand pay.
        public int LootCopper { get; private set; }
        public (int X, int Z)? PenCell { get; }
        public string Culprit => culpritSuspect?.Id;
        public bool HasAccused => accused;
        public bool AccusedCorrectly { get; private set; }
        public int WavesLeft
        {
            get
            {
                if (Errand.Goals == null) return 0;
                int left = 0;
                for (int i = 0; i < Errand.Goals.Count; i++)
                {
                    var g = Errand.Goals[i];
                    if (g != null && g.Kind == ErrandGoalKind.Defend)
                        left += Math.Max(0, g.Count - done[i]);
                }
                return left;
            }
        }
        public int NextClue
        {
            get
            {
                int best = -1;
                for (int i = 0; i < sites.Count; i++)
                {
                    var s = sites[i];
                    if (s.Kind == ErrandGoalKind.Track && !s.Done && (best < 0 || s.Order < best))
                        best = s.Order;
                }
                return best;
            }
        }
        public int[] Done => (int[])done.Clone();

        // Raid horn: runtime only (never saved).
        public bool HornSabotaged { get; private set; }
        public bool HornBlown { get; private set; }
        public int HornSite => SiteOf(ErrandGoalKind.Raid, ErrandRunTuning.RaidHornOrder);

        // Marked beast: the lair it holds now (lowest Order not done), -1 once killed.
        public bool BeastDown { get; private set; }
        // A bear's first lair is the map's den: no wolf pack sleeps there then.
        public bool BeastInDen { get; private set; }
        public int BeastLair
        {
            get
            {
                int best = -1;
                for (int i = 0; i < sites.Count; i++)
                    if (sites[i].Kind == ErrandGoalKind.Beast && !sites[i].Done && (best < 0 || sites[i].Order < sites[best].Order)) best = i;
                return best;
            }
        }

        // Cargo: runtime only (never saved); the clock starts at the first lift and the game feeds it through TickCargo.
        public bool CargoCarrying { get; private set; }
        public bool CargoLifted { get; private set; }
        public bool CargoDelivered { get; private set; }
        public bool CargoBroken { get; private set; }
        public bool CargoLate { get; private set; }
        public bool CargoFailed => CargoBroken || CargoLate;
        public int CargoHits { get; private set; }
        public double CargoSecondsLeft { get; private set; } = ErrandRunTuning.CargoSeconds;

        public ErrandRun(Errand errand, ForestMap map, int seed)
        {
            Errand = errand ?? throw new ArgumentNullException(nameof(errand));
            Map = map ?? throw new ArgumentNullException(nameof(map));
            this.seed = seed;
            int goalCount = errand.Goals?.Count ?? 0;
            done = new int[goalCount];
            if (errand.Suspects != null && errand.Suspects.Count > 0)
            {
                int idx = new Random(unchecked(errand.Seed ^ ErrandRunTuning.CulpritSeedSalt)).Next(errand.Suspects.Count);
                culpritSuspect = errand.Suspects[idx];
            }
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
                PlacePickups(goal.ItemId, goal.Count, g, map, rng, usedCells, recoverAtCamp, camp);
            }

            bool hasHerd = false;
            for (int g = 0; g < goalCount; g++)
                if (errand.Goals[g] != null && errand.Goals[g].Kind == ErrandGoalKind.Herd) { hasHerd = true; break; }
            if (hasHerd)
            {
                PenCell = ResolvePenCell(map);
                if (PenCell.HasValue) usedCells.Add(PenCell.Value);
            }

            for (int g = 0; g < goalCount; g++)
            {
                var goal = errand.Goals[g];
                if (goal == null || goal.Count <= 0) continue;
                switch (goal.Kind)
                {
                    case ErrandGoalKind.Herd:
                        AddSitesFromTiers(g, goal.Count, ErrandGoalKind.Herd, map, rng, usedCells, HerdTiers, preferAwayFromEntrance: true);
                        break;
                    case ErrandGoalKind.Free:
                        PlaceFreeSites(g, goal.Count, map, rng, usedCells, camp);
                        break;
                    case ErrandGoalKind.Repair:
                        int atBridge = goal.Spot == ErrandSpot.Bridge ? PlaceBridgeRepairs(g, goal.Count, map, usedCells) : 0;
                        AddSitesFromTiers(g, goal.Count - atBridge, ErrandGoalKind.Repair, map, rng, usedCells, RepairTiers, preferAwayFromEntrance: false);
                        PlacePickups(goal.ItemId, goal.Count, ErrandRunTuning.NoGoalIndex, map, rng, usedCells, recoverAtCamp, camp);
                        break;
                    case ErrandGoalKind.Track:
                        PlaceTrackSites(g, goal.Count, map, rng, usedCells, camp);
                        break;
                    case ErrandGoalKind.Defend:
                        AddSitesFromTiers(g, 1, ErrandGoalKind.Defend, map, rng, usedCells, DefendTiers, preferAwayFromEntrance: false);
                        break;
                    case ErrandGoalKind.Escort:
                        PlaceEscortSites(g, map, rng, usedCells, camp, ErrandGoalKind.Escort);
                        break;
                    case ErrandGoalKind.Investigate:
                        PlaceInvestigateSites(g, goal.Count, map, rng, usedCells);
                        break;
                    case ErrandGoalKind.Nest:
                        AddSpacedSites(g, goal.Count, ErrandGoalKind.Nest, map, rng, usedCells, NestTiers,
                            ErrandRunTuning.NestMinSpacing, ErrandRunTuning.NestMinEntranceDistance, ordered: false);
                        break;
                    case ErrandGoalKind.Beast:
                    {
                        int first = 0;
                        var dens = map.SpotsOf(ForestSpotKind.Den);
                        if (ErrandRunRules.BeastIsBear(errand) && dens.Count > 0)
                        {
                            var den = (dens[0].X, dens[0].Z);
                            usedCells.Add(den);
                            sites.Add(new ErrandSite { Position = den, Kind = ErrandGoalKind.Beast, GoalIndex = g, Order = 0 });
                            BeastInDen = true;
                            first = 1;
                        }
                        AddSpacedSites(g, ErrandRunTuning.BeastLairs - first, ErrandGoalKind.Beast, map, rng, usedCells, BeastLairTiers,
                            ErrandRunTuning.BeastLairMinSpacing, 0, ordered: true, orderBase: first);
                        break;
                    }
                    case ErrandGoalKind.Raid:
                        PlaceRaidSites(g, goal.Count, map, rng, usedCells, camp);
                        break;
                    case ErrandGoalKind.Cargo:
                        PlaceEscortSites(g, map, rng, usedCells, camp, ErrandGoalKind.Cargo);
                        break;
                }
            }
        }

        public int AddPickup(string itemId, int units, (int X, int Z) cell)
        {
            if (string.IsNullOrEmpty(itemId)) throw new ArgumentException("Item id must not be empty.", nameof(itemId));
            if (units <= 0) throw new ArgumentOutOfRangeException(nameof(units), "Units must be positive.");
            int index = pickups.Count;
            pickups.Add(new ErrandPickup
            {
                Position = cell,
                ItemId = itemId,
                Units = units,
                GoalIndex = FindGameGoalIndex(itemId),
                Carcass = true,
            });
            return index;
        }

        public bool Take(int pickupIndex)
        {
            if (pickupIndex < 0 || pickupIndex >= pickups.Count || pickups[pickupIndex].Taken) return false;
            pickups[pickupIndex].Taken = true;
            AddProgress(pickups[pickupIndex].GoalIndex, pickups[pickupIndex].Units);
            return true;
        }

        public bool PenSheep(int siteIndex) => CompleteSite(siteIndex, ErrandGoalKind.Herd);

        // Wolves killed the sheep of this herd site: it stays not done and can no longer be penned.
        public bool LoseSheep(int siteIndex)
        {
            if (siteIndex < 0 || siteIndex >= sites.Count) return false;
            var site = sites[siteIndex];
            if (site.Kind != ErrandGoalKind.Herd || site.Done || site.Lost) return false;
            site.Lost = true;
            return true;
        }

        public bool Free(int siteIndex) => CompleteSite(siteIndex, ErrandGoalKind.Free);

        public bool Find(int siteIndex) =>
            siteIndex >= 0 && siteIndex < sites.Count && sites[siteIndex].Order == NextClue && CompleteSite(siteIndex, ErrandGoalKind.Track);

        public bool WaveCleared()
        {
            int goalIdx = FindGoalIndex(ErrandGoalKind.Defend);
            if (goalIdx < 0 || done[goalIdx] >= Errand.Goals[goalIdx].Count) return false;
            AddProgress(goalIdx, 1);
            if (done[goalIdx] >= Errand.Goals[goalIdx].Count)
            {
                for (int i = 0; i < sites.Count; i++)
                    if (sites[i].Kind == ErrandGoalKind.Defend && sites[i].GoalIndex == goalIdx)
                        sites[i].Done = true;
            }
            return true;
        }

        public bool Arrived()
        {
            int goalIdx = FindGoalIndex(ErrandGoalKind.Escort);
            if (goalIdx < 0 || done[goalIdx] >= Errand.Goals[goalIdx].Count) return false;
            AddProgress(goalIdx, 1);
            for (int i = 0; i < sites.Count; i++)
                if (sites[i].Kind == ErrandGoalKind.Escort && sites[i].GoalIndex == goalIdx)
                    sites[i].Done = true;
            return true;
        }

        public bool BurnNest(int siteIndex) => CompleteSite(siteIndex, ErrandGoalKind.Nest);

        public bool BurnSupply(int siteIndex) =>
            siteIndex >= 0 && siteIndex < sites.Count && sites[siteIndex].Order == ErrandRunTuning.RaidPileOrder && CompleteSite(siteIndex, ErrandGoalKind.Raid);

        // The horn is broken before anyone blows it: no reinforcements. It does not count toward the piles.
        public bool SabotageHorn()
        {
            int horn = HornSite;
            if (horn < 0 || HornSabotaged || HornBlown) return false;
            HornSabotaged = true;
            sites[horn].Done = true;
            return true;
        }

        // A camp runner reached an unbroken horn.
        public bool BlowHorn()
        {
            if (HornSite < 0 || HornSabotaged || HornBlown) return false;
            HornBlown = true;
            return true;
        }

        // The wounded beast leaves its lair for the next one: the lair it held is done; returns the next lair's site, or -1.
        public int BeastFled()
        {
            int current = BeastLair;
            if (BeastDown || current < 0) return -1;
            int next = -1;
            for (int i = 0; i < sites.Count; i++)
                if (sites[i].Kind == ErrandGoalKind.Beast && !sites[i].Done && sites[i].Order > sites[current].Order
                    && (next < 0 || sites[i].Order < sites[next].Order)) next = i;
            if (next < 0) return -1;
            sites[current].Done = true;
            return next;
        }

        public bool BeastKilled()
        {
            int goalIdx = FindGoalIndex(ErrandGoalKind.Beast);
            if (goalIdx < 0 || BeastDown) return false;
            BeastDown = true;
            AddProgress(goalIdx, Errand.Goals[goalIdx].Count);
            for (int i = 0; i < sites.Count; i++)
                if (sites[i].Kind == ErrandGoalKind.Beast) sites[i].Done = true;
            return true;
        }

        public bool LiftCargo()
        {
            if (FindGoalIndex(ErrandGoalKind.Cargo) < 0 || CargoCarrying || CargoFailed || CargoDelivered) return false;
            CargoCarrying = true;
            CargoLifted = true;
            return true;
        }

        public bool DropCargo()
        {
            if (!CargoCarrying) return false;
            CargoCarrying = false;
            return true;
        }

        // An enemy blow landed on the carrier: true once the crate is broken.
        public bool CargoHit()
        {
            if (!CargoCarrying || CargoFailed) return false;
            CargoHits++;
            if (CargoHits >= ErrandRunTuning.CargoMaxHits)
            {
                CargoBroken = true;
                CargoCarrying = false;
            }
            return CargoBroken;
        }

        public void TickCargo(double seconds)
        {
            if (!CargoLifted || CargoFailed || CargoDelivered || seconds <= 0) return;
            CargoSecondsLeft = Math.Max(0, CargoSecondsLeft - seconds);
            if (CargoSecondsLeft > 0) return;
            CargoLate = true;
            CargoCarrying = false;
        }

        public bool DeliverCargo()
        {
            int goalIdx = FindGoalIndex(ErrandGoalKind.Cargo);
            if (goalIdx < 0 || !CargoCarrying || CargoFailed || CargoDelivered) return false;
            CargoDelivered = true;
            CargoCarrying = false;
            AddProgress(goalIdx, 1);
            for (int i = 0; i < sites.Count; i++)
                if (sites[i].Kind == ErrandGoalKind.Cargo) sites[i].Done = true;
            return true;
        }

        public string Examine(int siteIndex)
        {
            if (siteIndex < 0 || siteIndex >= sites.Count) return null;
            var site = sites[siteIndex];
            if (site.Kind != ErrandGoalKind.Investigate || site.Done) return null;
            site.Done = true;

            if (site.GoalIndex >= 0 && site.GoalIndex < Errand.Goals.Count)
            {
                int cap = Math.Max(0, Errand.Goals[site.GoalIndex].Count - 1);
                if (done[site.GoalIndex] < cap) done[site.GoalIndex] = Math.Min(cap, done[site.GoalIndex] + 1);
            }

            if (culpritSuspect?.Clues == null || culpritSuspect.Clues.Count == 0) return "";
            int clueIdx = Math.Abs(site.Order) % culpritSuspect.Clues.Count;
            return culpritSuspect.Clues[clueIdx];
        }

        public bool AllCluesExamined()
        {
            int goalIdx = FindGoalIndex(ErrandGoalKind.Investigate);
            if (goalIdx < 0) return false;
            bool anySite = false;
            for (int i = 0; i < sites.Count; i++)
            {
                var s = sites[i];
                if (s.Kind == ErrandGoalKind.Investigate && s.GoalIndex == goalIdx)
                {
                    anySite = true;
                    if (!s.Done) return false;
                }
            }
            return anySite;
        }

        public bool Accuse(string suspectId)
        {
            int goalIdx = FindGoalIndex(ErrandGoalKind.Investigate);
            if (goalIdx < 0 || accused || !AllCluesExamined() || string.IsNullOrWhiteSpace(suspectId) || culpritSuspect == null)
                return false;

            accused = true;
            if (!Eq(suspectId, culpritSuspect.Id))
            {
                AccusedCorrectly = false;
                return false;
            }

            AccusedCorrectly = true;
            done[goalIdx] = Errand.Goals[goalIdx].Count;
            return true;
        }

        public int Carried(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;
            var gathered = GatheredUnits();
            int have = gathered.TryGetValue(itemId, out int g) ? g : 0;
            int used = spent.TryGetValue(itemId, out int s) ? s : 0;
            return Math.Max(0, have - used);
        }

        public bool CanRepair(int siteIndex)
        {
            if (siteIndex < 0 || siteIndex >= sites.Count) return false;
            var site = sites[siteIndex];
            if (site.Kind != ErrandGoalKind.Repair || site.Done) return false;
            if (site.GoalIndex < 0 || site.GoalIndex >= Errand.Goals.Count) return false;
            string material = Errand.Goals[site.GoalIndex]?.ItemId;
            return !string.IsNullOrEmpty(material) && Carried(material) >= 1;
        }

        public bool Repair(int siteIndex)
        {
            if (!CanRepair(siteIndex)) return false;
            var site = sites[siteIndex];
            string material = Errand.Goals[site.GoalIndex].ItemId;
            spent[material] = (spent.TryGetValue(material, out int had) ? had : 0) + 1;
            site.Done = true;
            AddProgress(site.GoalIndex, 1);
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

        // Spreads the base loot over the map from the run's seed (once; later calls keep the first spread).
        public IReadOnlyList<LootNode> PlaceLoot(NarrativeData story)
        {
            if (loot.Count == 0)
            {
                loot.AddRange(ForestLoot.Place(Map, Errand.Rank, seed, story));
                loot.AddRange(WolfDens.StashLoot(Map)); // leftovers at the back of the wolf den, if the map has one
            }
            return loot;
        }

        // A node that turns up during the run (a felled bear's carcass); returns its index, for OpenLoot.
        public int AddLoot(LootNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            loot.Add(node);
            return loot.Count - 1;
        }

        // Takes, breaks or opens one loot node: its contents go to the gathered items and its copper to LootCopper.
        // Returns the node the first time, null after that or for a bad index.
        // copperFactor: the outing's copper bonuses (titles, pets, world events).
        public LootNode OpenLoot(int index, float copperFactor = 1f)
        {
            if (index < 0 || index >= loot.Count || loot[index].Opened) return null;
            var node = loot[index];
            node.Opened = true;
            for (int i = 0; i < node.Contents.Count; i++)
            {
                var (id, units) = node.Contents[i];
                if (string.IsNullOrEmpty(id) || units <= 0) continue;
                lootGathered[id] = (lootGathered.TryGetValue(id, out int had) ? had : 0) + units;
            }
            node.Copper = Math.Max(0, (int)Math.Round(node.Copper * copperFactor, MidpointRounding.AwayFromZero));
            LootCopper += node.Copper;
            return node;
        }

        // Units of opened loot the Boss put in his own pack: they leave the gathered items, so the end hands over only the rest.
        public void CarryLoot(string itemId, int units)
        {
            if (string.IsNullOrEmpty(itemId) || units <= 0 || !lootGathered.TryGetValue(itemId, out int had)) return;
            if (had <= units) lootGathered.Remove(itemId);
            else lootGathered[itemId] = had - units;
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
            foreach (var pair in lootGathered)
                totals[pair.Key] = (totals.TryGetValue(pair.Key, out int had) ? had : 0) + pair.Value;
            return totals;
        }

        int FindGoalIndex(ErrandGoalKind kind)
        {
            if (Errand.Goals == null) return -1;
            for (int i = 0; i < Errand.Goals.Count; i++)
                if (Errand.Goals[i] != null && Errand.Goals[i].Kind == kind)
                    return i;
            return -1;
        }

        int FindGameGoalIndex(string itemId)
        {
            if (Errand?.Goals == null || string.IsNullOrEmpty(itemId)) return ErrandRunTuning.NoGoalIndex;
            for (int i = 0; i < Errand.Goals.Count; i++)
            {
                var g = Errand.Goals[i];
                if (g != null && g.Kind == ErrandGoalKind.Game && Eq(g.ItemId, itemId))
                    return i;
            }
            return ErrandRunTuning.NoGoalIndex;
        }

        int SiteOf(ErrandGoalKind kind, int order)
        {
            for (int i = 0; i < sites.Count; i++)
                if (sites[i].Kind == kind && sites[i].Order == order) return i;
            return -1;
        }

        bool CompleteSite(int siteIndex, ErrandGoalKind expectedKind)
        {
            if (siteIndex < 0 || siteIndex >= sites.Count) return false;
            var site = sites[siteIndex];
            if (site.Kind != expectedKind || site.Done || site.Lost) return false;
            site.Done = true;
            AddProgress(site.GoalIndex, 1);
            return true;
        }

        void AddProgress(int goalIndex, int amount)
        {
            if (goalIndex >= 0 && goalIndex < done.Length && amount > 0)
                done[goalIndex] = Math.Min(Errand.Goals[goalIndex].Count, done[goalIndex] + amount);
        }

        void PlacePickups(string itemId, int totalUnits, int goalIndex, ForestMap map, Random rng,
            HashSet<(int X, int Z)> usedCells, bool recoverAtCamp, ForestSpot camp)
        {
            var kind = SpotKindFor(itemId);
            var pool = UnusedSpots(map, kind, usedCells);
            bool usingItems = kind == ForestSpotKind.Item;
            if (pool.Count == 0 && kind != ForestSpotKind.Item) { pool = UnusedSpots(map, ForestSpotKind.Item, usedCells); usingItems = true; }
            if (pool.Count == 0) return;

            Shuffle(pool, rng);
            if (recoverAtCamp && usingItems && camp != null) SortNearestToCamp(pool, map, camp.X, camp.Z);

            int perSpot = UnitsPerSpot(itemId);
            int count = Math.Min((totalUnits + perSpot - 1) / perSpot, pool.Count);
            int start = pickups.Count, remaining = totalUnits;
            for (int i = 0; i < count; i++)
            {
                var spot = pool[i];
                usedCells.Add((spot.X, spot.Z));
                int units = Math.Min(perSpot, remaining);
                remaining -= units;
                pickups.Add(new ErrandPickup { Position = (spot.X, spot.Z), ItemId = itemId, Units = units, GoalIndex = goalIndex });
            }
            for (int r = 0; r < remaining; r++) pickups[start + (r % count)].Units++;
        }

        void AddSitesFromTiers(int goalIndex, int count, ErrandGoalKind siteKind, ForestMap map, Random rng,
            HashSet<(int X, int Z)> usedCells, ForestSpotKind[] tiers, bool preferAwayFromEntrance)
        {
            int placed = 0;
            int entX = 0, entZ = 0;
            bool hasEnt = preferAwayFromEntrance && TryGetEntranceCell(map, out entX, out entZ);
            int minEntSq = ErrandRunTuning.MinHerdEntranceDistance * ErrandRunTuning.MinHerdEntranceDistance;

            for (int t = 0; t < tiers.Length && placed < count; t++)
            {
                var pool = UnusedSpots(map, tiers[t], usedCells);
                if (pool.Count == 0) continue;
                Shuffle(pool, rng);

                if (hasEnt)
                {
                    var far = new List<ForestSpot>(pool.Count);
                    var near = new List<ForestSpot>();
                    for (int i = 0; i < pool.Count; i++)
                    {
                        var s = pool[i];
                        if (DistSq(s.X, s.Z, entX, entZ) >= minEntSq) far.Add(s);
                        else near.Add(s);
                    }
                    far.AddRange(near);
                    pool = far;
                }

                for (int i = 0; i < pool.Count && placed < count; i++)
                {
                    var s = pool[i];
                    usedCells.Add((s.X, s.Z));
                    sites.Add(new ErrandSite { Position = (s.X, s.Z), Kind = siteKind, GoalIndex = goalIndex, Order = 0 });
                    placed++;
                }
            }
        }

        // The sections of a broken bridge: on both banks, beside it and out of the way of who crosses. Returns how many fit.
        int PlaceBridgeRepairs(int goalIndex, int count, ForestMap map, HashSet<(int X, int Z)> usedCells)
        {
            var bridges = map.SpotsOf(ForestSpotKind.Bridge);
            if (bridges.Count == 0 || map.Nav == null) return 0;
            var bridge = bridges[0];
            int r = ErrandRunTuning.BridgeRepairRadius, spacing = ErrandRunTuning.BridgeRepairSpacing;
            var banks = new List<ForestSpot>();
            for (int z = Math.Max(0, bridge.Z - r); z <= Math.Min(map.Nav.Height - 1, bridge.Z + r); z++)
                for (int x = Math.Max(0, bridge.X - r); x <= Math.Min(map.Nav.Width - 1, bridge.X + r); x++)
                    if (!usedCells.Contains((x, z)) && map.Nav.Walkable(x, z) && DistSq(x, z, bridge.X, bridge.Z) <= r * r
                        && map.At(x, z) is ForestGround.Grass or ForestGround.TallGrass or ForestGround.Woods or ForestGround.Field)
                        banks.Add(new ForestSpot { X = x, Z = z });
            banks.Sort((a, b) =>
            {
                int d = DistSq(a.X, a.Z, bridge.X, bridge.Z).CompareTo(DistSq(b.X, b.Z, bridge.X, bridge.Z));
                return d != 0 ? d : (a.Z, a.X).CompareTo((b.Z, b.X));
            });
            var chosen = new List<ForestSpot>();
            foreach (var s in banks)
            {
                if (chosen.Count >= count) break;
                if (chosen.Exists(o => DistSq(o.X, o.Z, s.X, s.Z) < spacing * spacing)) continue;
                chosen.Add(s);
                usedCells.Add((s.X, s.Z));
                sites.Add(new ErrandSite { Position = (s.X, s.Z), Kind = ErrandGoalKind.Repair, GoalIndex = goalIndex, Order = 0 });
            }
            return chosen.Count;
        }

        void PlaceFreeSites(int goalIndex, int count, ForestMap map, Random rng, HashSet<(int X, int Z)> usedCells, ForestSpot camp)
        {
            var pool = UnusedSpots(map, ForestSpotKind.Item, usedCells);
            Shuffle(pool, rng);
            bool hasCamp = TryGetCampCell(map, camp, out int cx, out int cz);
            if (hasCamp) SortNearestToCamp(pool, map, cx, cz);

            int placed = 0;
            for (int i = 0; i < pool.Count && placed < count; i++)
            {
                var s = pool[i];
                usedCells.Add((s.X, s.Z));
                sites.Add(new ErrandSite { Position = (s.X, s.Z), Kind = ErrandGoalKind.Free, GoalIndex = goalIndex, Order = 0 });
                placed++;
            }

            if (placed >= count || !hasCamp || map.Nav == null) return;

            var nav = map.Nav;
            int r = ErrandRunTuning.CampFallbackRadius;
            var fallback = new List<ForestSpot>();
            int x0 = Math.Max(0, cx - r), x1 = Math.Min(nav.Width - 1, cx + r);
            int z0 = Math.Max(0, cz - r), z1 = Math.Min(nav.Height - 1, cz + r);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    if (DistSq(x, z, cx, cz) <= r * r && !usedCells.Contains((x, z)) && nav.Walkable(x, z))
                        fallback.Add(new ForestSpot { X = x, Z = z });

            if (fallback.Count == 0) return;
            Shuffle(fallback, rng);
            SortNearestToCamp(fallback, map, cx, cz, keepCenterLast: true);

            for (int i = 0; i < fallback.Count && placed < count; i++)
            {
                var s = fallback[i];
                usedCells.Add((s.X, s.Z));
                sites.Add(new ErrandSite { Position = (s.X, s.Z), Kind = ErrandGoalKind.Free, GoalIndex = goalIndex, Order = 0 });
                placed++;
            }
        }

        void PlaceTrackSites(int goalIndex, int count, ForestMap map, Random rng, HashSet<(int X, int Z)> usedCells, ForestSpot camp)
        {
            var seen = new HashSet<(int X, int Z)>();
            var primary = CollectUnused(map, TrackPrimaryTiers, usedCells, seen);
            Shuffle(primary, rng);

            bool hasCamp = TryGetCampCell(map, camp, out int cx, out int cz);
            if (hasCamp) SortFarthestFromPoint(primary, cx, cz);

            int target = Math.Min(count, primary.Count);
            var chosen = new List<ForestSpot>(count);
            var picked = new bool[primary.Count];
            int minSq = ErrandRunTuning.TrackClueMinSpacing * ErrandRunTuning.TrackClueMinSpacing;

            for (int i = 0; i < primary.Count && chosen.Count < target; i++)
            {
                var s = primary[i];
                if (chosen.Count == 0 || DistSq(s.X, s.Z, chosen[chosen.Count - 1].X, chosen[chosen.Count - 1].Z) >= minSq)
                {
                    chosen.Add(s);
                    picked[i] = true;
                }
            }
            for (int i = 0; i < primary.Count && chosen.Count < target; i++)
                if (!picked[i]) chosen.Add(primary[i]);

            if (chosen.Count < count)
            {
                var fallback = CollectUnused(map, TrackFallbackTiers, usedCells, seen);
                Shuffle(fallback, rng);
                if (hasCamp) SortFarthestFromPoint(fallback, cx, cz);
                for (int i = 0; i < fallback.Count && chosen.Count < count; i++) chosen.Add(fallback[i]);
            }

            if (hasCamp) SortFarthestFromPoint(chosen, cx, cz);

            for (int i = 0; i < chosen.Count; i++)
            {
                var s = chosen[i];
                usedCells.Add((s.X, s.Z));
                sites.Add(new ErrandSite { Position = (s.X, s.Z), Kind = ErrandGoalKind.Track, GoalIndex = goalIndex, Order = i });
            }
        }

        // Escort and Cargo: a start beside the entrance (Order 0) and the farthest reachable destination outside the camp (Order 1).
        void PlaceEscortSites(int goalIndex, ForestMap map, Random rng, HashSet<(int X, int Z)> usedCells, ForestSpot camp, ErrandGoalKind kind)
        {
            if (!TryGetEntranceCell(map, out int entX, out int entZ)) return;

            var nav = map.Nav;
            CaveFlow flow = nav != null ? new CaveFlow(nav, entX, entZ, nav.Width * nav.Height) : null;
            int campChamber = -1;
            if (TryGetCampCell(map, camp, out int cx, out int cz) && nav != null && nav.ChamberGrid != null)
                campChamber = nav.ChamberAt(cx, cz);
            if (campChamber < 0 && nav != null && nav.CoreChamberId >= 0 && nav.Chambers.Count > nav.CoreChamberId)
                campChamber = nav.CoreChamberId;

            bool OutsideCamp(ForestSpot s) =>
                campChamber < 0 || nav == null || nav.ChamberGrid == null || nav.ChamberAt(s.X, s.Z) != campChamber;

            var seen = new HashSet<(int X, int Z)>();
            var primary = CollectUnused(map, EscortDestTiers, usedCells, seen);
            var candidates = primary.FindAll(OutsideCamp);
            if (candidates.Count == 0) candidates = primary;
            if (candidates.Count == 0)
            {
                var fallback = CollectUnused(map, EscortFallbackTiers, usedCells, seen);
                candidates = fallback.FindAll(OutsideCamp);
                if (candidates.Count == 0) candidates = fallback;
            }

            (int X, int Z)? dest = null;
            if (candidates.Count > 0)
            {
                Shuffle(candidates, rng);
                int bestScore = int.MinValue;
                int bestDistSq = -1;
                for (int i = 0; i < candidates.Count; i++)
                {
                    var c = candidates[i];
                    int pathDist = flow != null ? flow.DistanceAt(c.X, c.Z) : -1;
                    int d2 = DistSq(c.X, c.Z, entX, entZ);
                    if (pathDist > bestScore || (pathDist == bestScore && d2 > bestDistSq))
                    {
                        bestScore = pathDist;
                        bestDistSq = d2;
                        dest = (c.X, c.Z);
                    }
                }
            }
            else if (nav != null)
            {
                int bestDistSq = -1;
                for (int z = 0; z < nav.Height; z++)
                    for (int x = 0; x < nav.Width; x++)
                    {
                        if (!nav.Walkable(x, z) || usedCells.Contains((x, z))) continue;
                        if (campChamber >= 0 && nav.ChamberGrid != null && nav.ChamberAt(x, z) == campChamber) continue;
                        int d2 = DistSq(x, z, entX, entZ);
                        if (d2 > bestDistSq) { bestDistSq = d2; dest = (x, z); }
                    }
            }

            var start = FindEscortStartCell(map, entX, entZ, usedCells, dest);
            usedCells.Add(start);
            sites.Add(new ErrandSite { Position = start, Kind = kind, GoalIndex = goalIndex, Order = 0 });

            if (dest.HasValue && dest.Value != start)
            {
                usedCells.Add(dest.Value);
                sites.Add(new ErrandSite { Position = dest.Value, Kind = kind, GoalIndex = goalIndex, Order = 1 });
            }
        }

        static (int X, int Z) FindEscortStartCell(ForestMap map, int entX, int entZ, HashSet<(int X, int Z)> usedCells, (int X, int Z)? dest)
        {
            var nav = map.Nav;
            if (nav == null) return (entX, entZ);
            if (!usedCells.Contains((entX, entZ)) && (!dest.HasValue || dest.Value != (entX, entZ)))
            {
                int r = ErrandRunTuning.EscortStartSearchRadius;
                int bestSq = int.MaxValue;
                (int X, int Z)? best = null;
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int x = entX + dx, z = entZ + dz;
                        int d2 = dx * dx + dz * dz;
                        if (d2 == 0 || !nav.Walkable(x, z) || usedCells.Contains((x, z))) continue;
                        if (dest.HasValue && dest.Value == (x, z)) continue;
                        if (d2 < bestSq) { bestSq = d2; best = (x, z); }
                    }
                if (best.HasValue) return best.Value;
                return (entX, entZ);
            }

            int maxR = Math.Max(nav.Width, nav.Height);
            int minDistSq = int.MaxValue;
            (int X, int Z) fallbackStart = (entX, entZ);
            for (int z = 0; z < nav.Height; z++)
                for (int x = 0; x < nav.Width; x++)
                {
                    if (!nav.Walkable(x, z) || usedCells.Contains((x, z))) continue;
                    if (dest.HasValue && dest.Value == (x, z)) continue;
                    int d2 = DistSq(x, z, entX, entZ);
                    if (d2 < minDistSq && d2 <= maxR * maxR) { minDistSq = d2; fallbackStart = (x, z); }
                }
            return fallbackStart;
        }

        // Nests and beast lairs: tier spots first (then the fallback tiers), at least minSpacing apart when the map allows,
        // those at least minEntranceDistance from the entrance first. ordered: Order 0..count-1, else all Order 0.
        void AddSpacedSites(int goalIndex, int count, ErrandGoalKind kind, ForestMap map, Random rng, HashSet<(int X, int Z)> usedCells,
            ForestSpotKind[] tiers, int minSpacing, int minEntranceDistance, bool ordered, int orderBase = 0)
        {
            var seen = new HashSet<(int X, int Z)>();
            var pool = CollectUnused(map, tiers, usedCells, seen);
            Shuffle(pool, rng);
            var fallback = CollectUnused(map, SpacedFallbackTiers, usedCells, seen);
            Shuffle(fallback, rng);
            pool.AddRange(fallback);

            if (minEntranceDistance > 0 && TryGetEntranceCell(map, out int ex, out int ez))
            {
                int minEntSq = minEntranceDistance * minEntranceDistance;
                var far = pool.FindAll(s => DistSq(s.X, s.Z, ex, ez) >= minEntSq);
                far.AddRange(pool.FindAll(s => DistSq(s.X, s.Z, ex, ez) < minEntSq));
                pool = far;
            }

            var chosen = new List<ForestSpot>(count);
            var picked = new bool[pool.Count];
            int minSq = minSpacing * minSpacing;
            for (int i = 0; i < pool.Count && chosen.Count < count; i++)
            {
                bool farFromAll = true;
                for (int j = 0; j < chosen.Count && farFromAll; j++)
                    farFromAll = DistSq(pool[i].X, pool[i].Z, chosen[j].X, chosen[j].Z) >= minSq;
                if (farFromAll) { chosen.Add(pool[i]); picked[i] = true; }
            }
            for (int i = 0; i < pool.Count && chosen.Count < count; i++)
                if (!picked[i]) chosen.Add(pool[i]);

            for (int i = 0; i < chosen.Count; i++)
            {
                usedCells.Add((chosen[i].X, chosen[i].Z));
                sites.Add(new ErrandSite { Position = (chosen[i].X, chosen[i].Z), Kind = kind, GoalIndex = goalIndex, Order = ordered ? orderBase + i : 0 });
            }
        }

        // Raid: supply piles (RaidPileOrder) and one alarm horn (RaidHornOrder) on walkable cells around the camp, clear of its fires.
        void PlaceRaidSites(int goalIndex, int count, ForestMap map, Random rng, HashSet<(int X, int Z)> usedCells, ForestSpot camp)
        {
            var nav = map.Nav;
            if (nav == null || !TryGetCampCell(map, camp, out int cx, out int cz)) return;

            var fires = new List<(int X, int Z)>();
            if (map.Props != null)
                for (int i = 0; i < map.Props.Count; i++)
                    if (SiteCatalog.IsFireProp(map.Props[i].Kind)) fires.Add((map.Props[i].X, map.Props[i].Z));
            int fireSq = ErrandRunTuning.RaidFireClearance * ErrandRunTuning.RaidFireClearance;

            int r = ErrandRunTuning.RaidSiteRadius, rMin = ErrandRunTuning.RaidSiteMinCampDistance;
            var ring = new List<ForestSpot>();
            for (int z = cz - r; z <= cz + r; z++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    int d2 = DistSq(x, z, cx, cz);
                    if (d2 > r * r || d2 < rMin * rMin || !nav.Walkable(x, z) || usedCells.Contains((x, z))) continue;
                    if (fires.Exists(f => DistSq(x, z, f.X, f.Z) <= fireSq)) continue;
                    ring.Add(new ForestSpot { X = x, Z = z });
                }
            Shuffle(ring, rng);

            int want = count + 1; // the piles, then the horn
            var chosen = new List<ForestSpot>(want);
            int minSq = ErrandRunTuning.RaidPileMinSpacing * ErrandRunTuning.RaidPileMinSpacing;
            for (int i = 0; i < ring.Count && chosen.Count < want; i++)
                if (chosen.TrueForAll(c => DistSq(c.X, c.Z, ring[i].X, ring[i].Z) >= minSq)) chosen.Add(ring[i]);
            for (int i = 0; i < ring.Count && chosen.Count < want; i++)
                if (!chosen.Contains(ring[i])) chosen.Add(ring[i]);

            for (int i = 0; i < chosen.Count; i++)
            {
                usedCells.Add((chosen[i].X, chosen[i].Z));
                int order = i < count ? ErrandRunTuning.RaidPileOrder : ErrandRunTuning.RaidHornOrder;
                sites.Add(new ErrandSite { Position = (chosen[i].X, chosen[i].Z), Kind = ErrandGoalKind.Raid, GoalIndex = goalIndex, Order = order });
            }
        }

        void PlaceInvestigateSites(int goalIndex, int count, ForestMap map, Random rng, HashSet<(int X, int Z)> usedCells)
        {
            var seen = new HashSet<(int X, int Z)>();
            var primary = CollectUnused(map, InvestigateTiers, usedCells, seen);
            Shuffle(primary, rng);

            var chosen = new List<ForestSpot>(count);
            var picked = new bool[primary.Count];
            int minSq = ErrandRunTuning.InvestigateClueMinSpacing * ErrandRunTuning.InvestigateClueMinSpacing;

            for (int i = 0; i < primary.Count && chosen.Count < count; i++)
            {
                var s = primary[i];
                bool farFromAll = true;
                for (int j = 0; j < chosen.Count; j++)
                    if (DistSq(s.X, s.Z, chosen[j].X, chosen[j].Z) < minSq) { farFromAll = false; break; }
                if (farFromAll) { chosen.Add(s); picked[i] = true; }
            }
            for (int i = 0; i < primary.Count && chosen.Count < count; i++)
                if (!picked[i]) chosen.Add(primary[i]);

            if (chosen.Count < count)
            {
                var fallback = CollectUnused(map, InvestigateFallbackTiers, usedCells, seen);
                Shuffle(fallback, rng);
                for (int i = 0; i < fallback.Count && chosen.Count < count; i++) chosen.Add(fallback[i]);
            }

            if (chosen.Count < count && map.Nav != null)
            {
                var nav = map.Nav;
                var extra = new List<ForestSpot>();
                for (int z = 0; z < nav.Height; z++)
                    for (int x = 0; x < nav.Width; x++)
                    {
                        var cell = (x, z);
                        if (nav.Walkable(x, z) && !usedCells.Contains(cell) && seen.Add(cell))
                            extra.Add(new ForestSpot { X = x, Z = z });
                    }
                Shuffle(extra, rng);
                for (int i = 0; i < extra.Count && chosen.Count < count; i++) chosen.Add(extra[i]);
            }

            for (int i = 0; i < chosen.Count; i++)
            {
                var s = chosen[i];
                usedCells.Add((s.X, s.Z));
                sites.Add(new ErrandSite { Position = (s.X, s.Z), Kind = ErrandGoalKind.Investigate, GoalIndex = goalIndex, Order = i });
            }
        }

        const int PenPropClearRadiusCells = 7; // keep the sheep corral away from woodcutter yards, cabins, and other POI props
        const int PenOpenHalfSpanCells = 3;    // 7x7 walkable footprint for an open-field fallback corral

        static bool HasNearbyStructureProp(ForestMap map, int cx, int cz, int radiusCells)
        {
            if (map?.Props == null) return false;
            int r2 = radiusCells * radiusCells;
            for (int i = 0; i < map.Props.Count; i++)
            {
                var p = map.Props[i];
                if (p.Kind == ForestPropKind.Bush || p.Kind == ForestPropKind.FlowerBed)
                    continue;
                int dx = p.X - cx, dz = p.Z - cz;
                if (dx * dx + dz * dz <= r2) return true;
            }
            return false;
        }

        static bool IsOpenCorralFootprint(ForestMap map, int cx, int cz)
        {
            if (map?.Nav == null) return false;
            for (int dz = -PenOpenHalfSpanCells; dz <= PenOpenHalfSpanCells; dz++)
                for (int dx = -PenOpenHalfSpanCells; dx <= PenOpenHalfSpanCells; dx++)
                    if (!map.Nav.Walkable(cx + dx, cz + dz))
                        return false;
            return !HasNearbyStructureProp(map, cx, cz, PenPropClearRadiusCells);
        }

        static (int X, int Z)? ResolvePenCell(ForestMap map)
        {
            // A sheep pen belongs beside an inhabited farm rather than isolated in the wilds, while still keeping clear of woodcutter yards and structure props.
            bool hasEnt = TryGetEntranceCell(map, out int entX, out int entZ);
            var farms = UnusedSpots(map, ForestSpotKind.Farm, null);
            if (farms.Count > 0 && map?.Nav != null)
            {
                var farm = farms[0];
                (int X, int Z)? bestNearFarm = null;
                int bestFarmSq = int.MaxValue;
                int w = map.Nav.Width, h = map.Nav.Height;
                for (int z = PenOpenHalfSpanCells + 2; z < h - PenOpenHalfSpanCells - 2; z += 2)
                {
                    for (int x = PenOpenHalfSpanCells + 2; x < w - PenOpenHalfSpanCells - 2; x += 2)
                    {
                        if (!IsOpenCorralFootprint(map, x, z)) continue;
                        int d2 = DistSq(x, z, farm.X, farm.Z);
                        if (d2 < 36 || d2 > 30 * 30) continue; // right beside the farm, not on top of the farmhouse
                        if (!bestNearFarm.HasValue || d2 < bestFarmSq) { bestNearFarm = (x, z); bestFarmSq = d2; }
                    }
                }
                if (bestNearFarm.HasValue) return bestNearFarm;
            }

            // Fallback: prefer an empty clearing with no woodcutter yard / cabin / POI props; never build the corral on top of a lumber yard.
            var clearings = UnusedSpots(map, ForestSpotKind.Clearing, null);
            if (clearings.Count > 0)
            {
                ForestSpot bestClean = null;
                int bestCleanSq = int.MaxValue;
                for (int i = 0; i < clearings.Count; i++)
                {
                    var c = clearings[i];
                    if (HasNearbyStructureProp(map, c.X, c.Z, PenPropClearRadiusCells)) continue;
                    int d2 = hasEnt ? DistSq(c.X, c.Z, entX, entZ) : i;
                    if (bestClean == null || d2 < bestCleanSq) { bestClean = c; bestCleanSq = d2; }
                }
                if (bestClean != null) return (bestClean.X, bestClean.Z);
            }

            // Fallback: scan for an open 7x7 walkable meadow/grass patch free of structure props, nearest to the entrance.
            if (map?.Nav != null)
            {
                (int X, int Z)? bestOpen = null;
                int bestOpenSq = int.MaxValue;
                int w = map.Nav.Width, h = map.Nav.Height;
                for (int z = PenOpenHalfSpanCells + 2; z < h - PenOpenHalfSpanCells - 2; z += 2)
                {
                    for (int x = PenOpenHalfSpanCells + 2; x < w - PenOpenHalfSpanCells - 2; x += 2)
                    {
                        if (!IsOpenCorralFootprint(map, x, z)) continue;
                        int d2 = hasEnt ? DistSq(x, z, entX, entZ) : 0;
                        if (hasEnt && d2 < 36) continue; // not right on top of the entrance
                        if (!bestOpen.HasValue || d2 < bestOpenSq) { bestOpen = (x, z); bestOpenSq = d2; }
                    }
                }
                if (bestOpen.HasValue) return bestOpen;
            }

            if (farms.Count > 0) return (farms[0].X, farms[0].Z);
            if (clearings.Count > 0) return (clearings[0].X, clearings[0].Z);

            return hasEnt ? ((int X, int Z)?)(entX, entZ) : null;
        }

        static bool TryGetEntranceCell(ForestMap map, out int x, out int z)
        {
            var entrances = UnusedSpots(map, ForestSpotKind.Entrance, null);
            if (entrances.Count > 0) { x = entrances[0].X; z = entrances[0].Z; return true; }
            if (map.Nav != null && map.Nav.Walkable(map.Nav.Entrance.X, map.Nav.Entrance.Z))
            {
                x = map.Nav.Entrance.X;
                z = map.Nav.Entrance.Z;
                return true;
            }
            x = 0; z = 0;
            return false;
        }

        static bool TryGetCampCell(ForestMap map, ForestSpot camp, out int x, out int z)
        {
            if (camp != null) { x = camp.X; z = camp.Z; return true; }
            if (map.Nav != null && map.Nav.CoreChamberId >= 0 && map.Nav.CoreChamberId < map.Nav.Chambers.Count)
            {
                var ch = map.Nav.Chambers[map.Nav.CoreChamberId];
                x = ch.X; z = ch.Z;
                return true;
            }
            x = 0; z = 0;
            return false;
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

        static List<ForestSpot> CollectUnused(ForestMap map, ForestSpotKind[] kinds, HashSet<(int X, int Z)> used, HashSet<(int X, int Z)> seen)
        {
            var list = new List<ForestSpot>();
            for (int k = 0; k < kinds.Length; k++)
            {
                var raw = map.SpotsOf(kinds[k]);
                for (int i = 0; i < raw.Count; i++)
                {
                    var s = raw[i];
                    var cell = (s.X, s.Z);
                    if ((used == null || !used.Contains(cell)) && seen.Add(cell) && (map.Nav == null || map.Nav.Walkable(s.X, s.Z)))
                        list.Add(s);
                }
            }
            return list;
        }

        static List<ForestSpot> UnusedSpots(ForestMap map, ForestSpotKind kind, HashSet<(int X, int Z)> used)
        {
            var raw = map.SpotsOf(kind);
            var seen = new HashSet<(int X, int Z)>();
            var list = new List<ForestSpot>(raw.Count);
            for (int i = 0; i < raw.Count; i++)
            {
                var s = raw[i];
                var cell = (s.X, s.Z);
                if ((used == null || !used.Contains(cell)) && seen.Add(cell) && (map.Nav == null || map.Nav.Walkable(s.X, s.Z))) list.Add(s);
            }
            return list;
        }

        static void SortNearestToCamp(List<ForestSpot> spots, ForestMap map, int cx, int cz, bool keepCenterLast = false)
        {
            var nav = map.Nav;
            int campChamber = nav != null && nav.ChamberGrid != null ? nav.ChamberAt(cx, cz) : -1;
            if (campChamber < 0 && nav != null && nav.CoreChamberId >= 0 && nav.Chambers.Count > nav.CoreChamberId)
                campChamber = nav.CoreChamberId;

            var keyed = new List<(ForestSpot Spot, int OutsideRank, int CenterRank, int DistSq, int Order)>(spots.Count);
            for (int i = 0; i < spots.Count; i++)
            {
                var s = spots[i];
                bool insideCamp = campChamber >= 0 && nav != null && nav.ChamberGrid != null && nav.ChamberAt(s.X, s.Z) == campChamber;
                int outsideRank = insideCamp ? 0 : 1;
                int distSq = DistSq(s.X, s.Z, cx, cz);
                int centerRank = keepCenterLast && distSq == 0 ? 1 : 0;
                keyed.Add((s, outsideRank, centerRank, distSq, i));
            }
            keyed.Sort((a, b) => a.OutsideRank != b.OutsideRank ? a.OutsideRank.CompareTo(b.OutsideRank)
                : a.CenterRank != b.CenterRank ? a.CenterRank.CompareTo(b.CenterRank)
                : a.DistSq != b.DistSq ? a.DistSq.CompareTo(b.DistSq) : a.Order.CompareTo(b.Order));
            for (int i = 0; i < keyed.Count; i++) spots[i] = keyed[i].Spot;
        }

        static void SortFarthestFromPoint(List<ForestSpot> spots, int cx, int cz)
        {
            var keyed = new List<(ForestSpot Spot, int DistSq, int Order)>(spots.Count);
            for (int i = 0; i < spots.Count; i++)
                keyed.Add((spots[i], DistSq(spots[i].X, spots[i].Z, cx, cz), i));
            keyed.Sort((a, b) => a.DistSq != b.DistSq ? b.DistSq.CompareTo(a.DistSq) : a.Order.CompareTo(b.Order));
            for (int i = 0; i < keyed.Count; i++) spots[i] = keyed[i].Spot;
        }

        internal static int DistSq(int ax, int az, int bx, int bz) => (ax - bx) * (ax - bx) + (az - bz) * (az - bz);

        internal static void Shuffle<T>(List<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
        }

        static bool Eq(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
