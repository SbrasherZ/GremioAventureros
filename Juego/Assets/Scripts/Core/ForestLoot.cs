using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum LootNodeKind { Ground, Crate, Barrel, Chest }

    // One piece of loose loot or one container on an outing map. Runtime only: never saved.
    public sealed class LootNode
    {
        public LootNodeKind Kind;
        public int X, Z;
        public readonly List<(string ItemId, int Units)> Contents = new List<(string ItemId, int Units)>();
        public int Copper;
        public bool Opened;
    }

    // Every number of the base loot spread over forest and meadow outing maps. Distances in cells (1 cell = 1 m).
    public static class ForestLootTuning
    {
        public const int SeedPrime = 7907, SeedSalt = 0x4C4F4F54;

        // Counts scale with the reachable walkable cells, capped.
        public const int GroundMin = 14, GroundMax = 40, GroundCellsPerNode = 400;
        public const int ContainerMin = 4, ContainerMax = 12, ContainerCellsPerNode = 1400;
        public const int ChestMax = 2, ChestTwoMinCells = 9000;
        public const double ChestChance = 0.5; // each chest slot rolls once
        public const double BarrelShare = 0.4; // share of containers that are barrels

        public const int MinSpacing = 5;            // between loot nodes (apples of one tree excepted)
        public const int MinEntranceDistance = 6;
        public const int ChestMinEntranceDistance = 25;
        public const int SpotClearance = 1;         // Chebyshev cells kept free around every spot
        public const int ContainerAnchorRadius = 3; // crates and barrels lie this close to a farm, camp, ruin or crate stack
        public const int GladeClearance = 2;        // herbs: no woods or thicket this close

        public const int AppleMin = 1, AppleMax = 2;
        public const int EdgeUnitsMin = 1, EdgeUnitsMax = 2; // mushrooms and berries per find
        public const int CoinMin = 1, CoinMax = 5;

        // Ground kind weights.
        public const int AppleWeight = 4, EdgeWeight = 5, HerbWeight = 4, VegetableWeight = 3, CoinWeight = 3, TrinketWeight = 1;

        public const int ContainerItemsMin = 1, ContainerItemsMax = 3;
        public const double ContainerEmptyChance = 0.15, ContainerCopperChance = 0.35;
        public const int ContainerCopperMin = 1, ContainerCopperMax = 6;
        public const DirectorMood ChestMood = DirectorMood.Fair;

        public const string AppleId = "manzana", MushroomId = "hongo", BerryId = "baya", HerbId = "hierbas";
        public const string CarrotId = "zanahoria", CabbageId = "repollo", PotatoId = "papa";
        public static readonly string[] VegetableIds = { CarrotId, CabbageId, PotatoId };
        public static readonly string[] TrinketIds = { "anillo_laton", "pulsera_cobre", "piedra_pulida", "pluma", "asta" };
        public static readonly string[] ContainerItemIds = { AppleId, PotatoId, CarrotId, CabbageId, HerbId, MushroomId, "pluma" };
    }

    // Deterministic loot placement on a generated forest or meadow map, with its own Random: the map is only read, never changed.
    public static class ForestLoot
    {
        enum GroundKind { Apple, Edge, Herb, Vegetable, Coin, Trinket }

        static readonly ForestPropKind[] AnchorProps =
        {
            ForestPropKind.Barn, ForestPropKind.Shed, ForestPropKind.House, ForestPropKind.Cottage, ForestPropKind.Stable, ForestPropKind.Mill, ForestPropKind.Well,
            ForestPropKind.Tent, ForestPropKind.Campfire, ForestPropKind.Palisade, ForestPropKind.Lookout, ForestPropKind.LeanTo, ForestPropKind.LogCabin,
            ForestPropKind.WoodShed, ForestPropKind.Woodpile, ForestPropKind.CrateStack, ForestPropKind.CargoCrate, ForestPropKind.CargoBarrel,
            ForestPropKind.WallPiece, ForestPropKind.Rubble, ForestPropKind.RuinedKeep, ForestPropKind.CollapsedTower, ForestPropKind.BrokenColumn,
            ForestPropKind.FortWall, ForestPropKind.FortTower, ForestPropKind.WreckedWagon,
        };

        // Every item id Place can put on the ground or in a crate (chests add Story resources on top).
        public static IEnumerable<string> ItemIds()
        {
            yield return ForestLootTuning.AppleId;
            yield return ForestLootTuning.MushroomId;
            yield return ForestLootTuning.BerryId;
            yield return ForestLootTuning.HerbId;
            foreach (var id in ForestLootTuning.VegetableIds) yield return id;
            foreach (var id in ForestLootTuning.TrinketIds) yield return id;
            foreach (var id in ForestLootTuning.ContainerItemIds) yield return id;
        }

        public static bool IsVegetable(string id) => Array.IndexOf(ForestLootTuning.VegetableIds, id) >= 0;

        // Ground loot, crates and barrels, and rare chests (rarity rolled by the errand rank, never weapons).
        public static List<LootNode> Place(ForestMap map, Rank rank, int seed, NarrativeData story)
        {
            var nodes = new List<LootNode>();
            if (map?.Nav == null || map.Ground == null) return nodes;
            int mixed = unchecked(seed * ForestLootTuning.SeedPrime ^ ForestLootTuning.SeedSalt);
            var rng = new Random(mixed);
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height;

            var (entX, entZ) = Entrance(map);
            var valid = ValidCells(map, entX, entZ, out int reachable);
            var any = new List<(int X, int Z)>();
            var edge = new List<(int X, int Z)>();
            var glade = new List<(int X, int Z)>();
            var field = new List<(int X, int Z)>();
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    if (!valid[z * w + x]) continue;
                    any.Add((x, z));
                    if (NearGround(map, x, z, 1, IsWoodsGround)) edge.Add((x, z));
                    var g = map.At(x, z);
                    if ((g == ForestGround.Grass || g == ForestGround.TallGrass) && !NearGround(map, x, z, ForestLootTuning.GladeClearance, IsWoodsGround))
                        glade.Add((x, z));
                    if (g == ForestGround.Field || NearGround(map, x, z, 1, gg => gg == ForestGround.Field)) field.Add((x, z));
                }
            var trees = new List<ForestProp>();
            for (int i = 0; i < map.Props.Count; i++)
                if (map.Props[i].Kind == ForestPropKind.Tree) trees.Add(map.Props[i]);
            var anchored = AnchoredCells(map, valid);

            ErrandRun.Shuffle(any, rng);
            ErrandRun.Shuffle(edge, rng);
            ErrandRun.Shuffle(glade, rng);
            ErrandRun.Shuffle(field, rng);
            ErrandRun.Shuffle(trees, rng);
            ErrandRun.Shuffle(anchored, rng);

            var pools = new Dictionary<GroundKind, Pool>
            {
                [GroundKind.Edge] = new Pool(edge),
                [GroundKind.Herb] = new Pool(glade),
                [GroundKind.Vegetable] = new Pool(field),
                [GroundKind.Coin] = new Pool(any),
                [GroundKind.Trinket] = new Pool(any),
            };
            int treeCursor = 0;
            var dead = new HashSet<GroundKind>();

            // Ground loot.
            int groundTarget = Clamp(reachable / ForestLootTuning.GroundCellsPerNode, ForestLootTuning.GroundMin, ForestLootTuning.GroundMax);
            int ground = 0;
            while (ground < groundTarget)
            {
                var kind = PickKind(rng, dead);
                if (!kind.HasValue) break;
                if (kind.Value == GroundKind.Apple)
                {
                    int added = PlaceApples(map, valid, trees, ref treeCursor, nodes, rng, groundTarget - ground);
                    if (added == 0) dead.Add(GroundKind.Apple);
                    ground += added;
                    continue;
                }
                var cell = pools[kind.Value].Next(nodes, ForestLootTuning.MinSpacing);
                if (!cell.HasValue) { dead.Add(kind.Value); continue; }
                var node = new LootNode { Kind = LootNodeKind.Ground, X = cell.Value.X, Z = cell.Value.Z };
                switch (kind.Value)
                {
                    case GroundKind.Edge:
                        node.Contents.Add((rng.Next(2) == 0 ? ForestLootTuning.MushroomId : ForestLootTuning.BerryId,
                            rng.Next(ForestLootTuning.EdgeUnitsMin, ForestLootTuning.EdgeUnitsMax + 1)));
                        break;
                    case GroundKind.Herb: node.Contents.Add((ForestLootTuning.HerbId, 1)); break;
                    case GroundKind.Vegetable: node.Contents.Add((ForestLootTuning.VegetableIds[rng.Next(ForestLootTuning.VegetableIds.Length)], 1)); break;
                    case GroundKind.Coin: node.Copper = rng.Next(ForestLootTuning.CoinMin, ForestLootTuning.CoinMax + 1); break;
                    default: node.Contents.Add((ForestLootTuning.TrinketIds[rng.Next(ForestLootTuning.TrinketIds.Length)], 1)); break;
                }
                nodes.Add(node);
                ground++;
            }

            // Crates and barrels: near farms, camps, ruins and crate stacks first, then anywhere.
            int containerTarget = Clamp(reachable / ForestLootTuning.ContainerCellsPerNode, ForestLootTuning.ContainerMin, ForestLootTuning.ContainerMax);
            var near = new Pool(anchored);
            var anywhere = new Pool(any);
            for (int c = 0; c < containerTarget; c++)
            {
                var cell = near.Next(nodes, ForestLootTuning.MinSpacing) ?? anywhere.Next(nodes, ForestLootTuning.MinSpacing);
                if (!cell.HasValue) break;
                var node = new LootNode
                {
                    Kind = rng.NextDouble() < ForestLootTuning.BarrelShare ? LootNodeKind.Barrel : LootNodeKind.Crate,
                    X = cell.Value.X, Z = cell.Value.Z,
                };
                if (rng.NextDouble() >= ForestLootTuning.ContainerEmptyChance)
                {
                    int items = rng.Next(ForestLootTuning.ContainerItemsMin, ForestLootTuning.ContainerItemsMax + 1);
                    for (int i = 0; i < items; i++)
                        AddUnits(node.Contents, ForestLootTuning.ContainerItemIds[rng.Next(ForestLootTuning.ContainerItemIds.Length)], 1);
                    if (rng.NextDouble() < ForestLootTuning.ContainerCopperChance)
                        node.Copper = rng.Next(ForestLootTuning.ContainerCopperMin, ForestLootTuning.ContainerCopperMax + 1);
                }
                nodes.Add(node);
            }

            // Chests: rare, away from the entrance, by a ruin or camp when there is one.
            int chestSlots = reachable >= ForestLootTuning.ChestTwoMinCells ? ForestLootTuning.ChestMax : 1;
            int minChestSq = ForestLootTuning.ChestMinEntranceDistance * ForestLootTuning.ChestMinEntranceDistance;
            var farAnchored = new Pool(anchored.FindAll(p => ErrandRun.DistSq(p.X, p.Z, entX, entZ) >= minChestSq));
            var farAny = new Pool(any.FindAll(p => ErrandRun.DistSq(p.X, p.Z, entX, entZ) >= minChestSq));
            for (int c = 0; c < chestSlots; c++)
            {
                if (rng.NextDouble() >= ForestLootTuning.ChestChance) continue;
                var cell = farAnchored.Next(nodes, ForestLootTuning.MinSpacing) ?? farAny.Next(nodes, ForestLootTuning.MinSpacing);
                if (!cell.HasValue) break;
                var rarity = DungeonLoot.RollChestRarity(rank, ForestLootTuning.ChestMood, rng);
                var loot = DungeonLoot.RollChestForRarity(rank, rarity, rng, story);
                var node = new LootNode { Kind = LootNodeKind.Chest, X = cell.Value.X, Z = cell.Value.Z, Copper = loot.Copper };
                foreach (var (id, units) in loot.Resources) AddUnits(node.Contents, id, units); // a rolled weapon is left out
                nodes.Add(node);
            }
            return nodes;
        }

        // Walkable, reachable from the entrance, dry, off props and spots, not at the entrance.
        public static bool[] ValidCells(ForestMap map, int entX, int entZ, out int reachable)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height;
            var valid = new bool[w * h];
            var flow = new CaveFlow(nav, entX, entZ, w * h);
            var blocked = new bool[w * h];
            for (int i = 0; i < map.Props.Count; i++)
            {
                SiteCatalog.PropBounds(map.Props[i], out int minX, out int maxX, out int minZ, out int maxZ);
                for (int z = Math.Max(0, minZ); z <= Math.Min(h - 1, maxZ); z++)
                    for (int x = Math.Max(0, minX); x <= Math.Min(w - 1, maxX); x++)
                        blocked[z * w + x] = true;
            }
            int r = ForestLootTuning.SpotClearance;
            for (int i = 0; i < map.Spots.Count; i++)
            {
                var s = map.Spots[i];
                for (int z = Math.Max(0, s.Z - r); z <= Math.Min(h - 1, s.Z + r); z++)
                    for (int x = Math.Max(0, s.X - r); x <= Math.Min(w - 1, s.X + r); x++)
                        blocked[z * w + x] = true;
            }
            int entSq = ForestLootTuning.MinEntranceDistance * ForestLootTuning.MinEntranceDistance;
            reachable = 0;
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    if (!nav.Walkable(x, z) || flow.DistanceAt(x, z) < 0) continue;
                    var g = map.At(x, z);
                    if (g == ForestGround.Shallow || g == ForestGround.Deep || g == ForestGround.Bridge
                        || g == ForestGround.Building || g == ForestGround.Fence || g == ForestGround.Cliff) continue;
                    reachable++;
                    int idx = z * w + x;
                    if (blocked[idx] || ErrandRun.DistSq(x, z, entX, entZ) < entSq) continue;
                    valid[idx] = true;
                }
            return valid;
        }

        public static (int X, int Z) Entrance(ForestMap map)
        {
            for (int i = 0; i < map.Spots.Count; i++)
                if (map.Spots[i].Kind == ForestSpotKind.Entrance) return (map.Spots[i].X, map.Spots[i].Z);
            return map.Nav.Entrance;
        }

        static int PlaceApples(ForestMap map, bool[] valid, List<ForestProp> trees, ref int cursor, List<LootNode> nodes, Random rng, int room)
        {
            int w = map.Nav.Width;
            for (; cursor < trees.Count; cursor++)
            {
                var t = trees[cursor];
                var around = new List<(int X, int Z)>();
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = t.X + dx, z = t.Z + dz;
                        if ((dx != 0 || dz != 0) && map.Nav.InBounds(x, z) && valid[z * w + x]) around.Add((x, z));
                    }
                ErrandRun.Shuffle(around, rng);
                int first = around.FindIndex(c => Spaced(nodes, c.X, c.Z, ForestLootTuning.MinSpacing));
                if (first < 0) continue;
                int want = Math.Min(room, rng.Next(ForestLootTuning.AppleMin, ForestLootTuning.AppleMax + 1));
                int added = 0;
                for (int i = 0; i < around.Count && added < want; i++)
                {
                    int k = (first + i) % around.Count;
                    if (i > 0 && !Spaced(nodes, around[k].X, around[k].Z, 1)) continue;
                    var node = new LootNode { Kind = LootNodeKind.Ground, X = around[k].X, Z = around[k].Z };
                    node.Contents.Add((ForestLootTuning.AppleId, 1));
                    nodes.Add(node);
                    added++;
                }
                cursor++;
                return added;
            }
            return 0;
        }

        static GroundKind? PickKind(Random rng, HashSet<GroundKind> dead)
        {
            int total = 0;
            for (int k = 0; k <= (int)GroundKind.Trinket; k++)
                if (!dead.Contains((GroundKind)k)) total += Weight((GroundKind)k);
            if (total <= 0) return null;
            int roll = rng.Next(total);
            for (int k = 0; k <= (int)GroundKind.Trinket; k++)
            {
                if (dead.Contains((GroundKind)k)) continue;
                roll -= Weight((GroundKind)k);
                if (roll < 0) return (GroundKind)k;
            }
            return null;
        }

        static int Weight(GroundKind k) => k switch
        {
            GroundKind.Apple => ForestLootTuning.AppleWeight,
            GroundKind.Edge => ForestLootTuning.EdgeWeight,
            GroundKind.Herb => ForestLootTuning.HerbWeight,
            GroundKind.Vegetable => ForestLootTuning.VegetableWeight,
            GroundKind.Coin => ForestLootTuning.CoinWeight,
            _ => ForestLootTuning.TrinketWeight,
        };

        static List<(int X, int Z)> AnchoredCells(ForestMap map, bool[] valid)
        {
            var nav = map.Nav;
            int w = nav.Width, h = nav.Height, r = ForestLootTuning.ContainerAnchorRadius;
            var mark = new bool[w * h];
            void Around(int minX, int maxX, int minZ, int maxZ)
            {
                for (int z = Math.Max(0, minZ - r); z <= Math.Min(h - 1, maxZ + r); z++)
                    for (int x = Math.Max(0, minX - r); x <= Math.Min(w - 1, maxX + r); x++)
                        if (valid[z * w + x]) mark[z * w + x] = true;
            }
            for (int i = 0; i < map.Props.Count; i++)
            {
                if (Array.IndexOf(AnchorProps, map.Props[i].Kind) < 0) continue;
                SiteCatalog.PropBounds(map.Props[i], out int minX, out int maxX, out int minZ, out int maxZ);
                Around(minX, maxX, minZ, maxZ);
            }
            for (int i = 0; i < map.Spots.Count; i++)
            {
                var s = map.Spots[i];
                if (s.Kind == ForestSpotKind.Camp || s.Kind == ForestSpotKind.Farm) Around(s.X, s.X, s.Z, s.Z);
            }
            var list = new List<(int X, int Z)>();
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                    if (mark[z * w + x]) list.Add((x, z));
            return list;
        }

        static bool IsWoodsGround(ForestGround g) => g == ForestGround.Woods || g == ForestGround.Thicket;

        static bool NearGround(ForestMap map, int x, int z, int radius, Func<ForestGround, bool> match)
        {
            for (int dz = -radius; dz <= radius; dz++)
                for (int dx = -radius; dx <= radius; dx++)
                    if ((dx != 0 || dz != 0) && map.Nav.InBounds(x + dx, z + dz) && match(map.At(x + dx, z + dz))) return true;
            return false;
        }

        static bool Spaced(List<LootNode> nodes, int x, int z, int spacing)
        {
            int sq = spacing * spacing;
            for (int i = 0; i < nodes.Count; i++)
                if (ErrandRun.DistSq(x, z, nodes[i].X, nodes[i].Z) < sq) return false;
            return true;
        }

        static void AddUnits(List<(string ItemId, int Units)> contents, string id, int units)
        {
            for (int i = 0; i < contents.Count; i++)
                if (contents[i].ItemId == id) { contents[i] = (id, contents[i].Units + units); return; }
            contents.Add((id, units));
        }

        static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;

        // A shuffled cell list walked once: a cell rejected for spacing stays rejected, since nodes only grow.
        sealed class Pool
        {
            readonly List<(int X, int Z)> cells;
            int cursor;
            public Pool(List<(int X, int Z)> cells) { this.cells = cells; }

            public (int X, int Z)? Next(List<LootNode> nodes, int spacing)
            {
                for (; cursor < cells.Count; cursor++)
                    if (Spaced(nodes, cells[cursor].X, cells[cursor].Z, spacing)) return cells[cursor++];
                return null;
            }
        }
    }
}
