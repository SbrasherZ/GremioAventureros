using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum ChestEntryKind { Copper, Resource, Weapon, Armour }

    // One row in the chest loot table; future items (potions, blueprints) are added by adding a row.
    public sealed class ChestEntry
    {
        public ChestEntryKind Kind;
        public string Id;
        public Rarity MinRarity;
        public double Weight;
    }

    public sealed class ChestLoot
    {
        public Rarity Rarity;
        public int Copper;
        public readonly List<(string resourceId, int units)> Resources = new List<(string resourceId, int units)>();
        public Weapon Weapon;
        public GearItem Armour; // any weight: what the finder cannot wear is sold to another player or the guild
        public bool IsMimic;
    }

    public readonly struct DropRule
    {
        public readonly string ResourceId;
        public readonly double Chance;
        public readonly int MinUnits;
        public readonly int MaxUnits;

        public DropRule(string resourceId, double chance, int minUnits = 1, int maxUnits = 1)
        {
            ResourceId = resourceId;
            Chance = chance;
            MinUnits = minUnits;
            MaxUnits = maxUnits;
        }
    }

    // Chest loot table, chest rarity rolls, and per-species enemy drops.
    public static class DungeonLoot
    {
        static readonly WeaponFamily[] AllWeaponFamilies = (WeaponFamily[])Enum.GetValues(typeof(WeaponFamily));

        // Builds the chest loot table from the narrative data; non-trivial resources share ResourceWeight evenly per rarity.
        public static List<ChestEntry> Table(NarrativeData story)
        {
            var rows = new List<ChestEntry>
            {
                new ChestEntry
                {
                    Kind = ChestEntryKind.Copper,
                    Id = null,
                    MinRarity = Rarity.Common,
                    Weight = DungeonTuning.ChestCopperWeight,
                },
            };

            if (story != null && story.Resources != null)
            {
                var countsByRarity = new Dictionary<Rarity, int>();
                foreach (var r in story.Resources)
                {
                    if (r == null || r.Trivial || r.Crafted || !string.IsNullOrEmpty(r.Goods) || string.IsNullOrEmpty(r.Id)) continue;
                    countsByRarity.TryGetValue(r.Rarity, out int count);
                    countsByRarity[r.Rarity] = count + 1;
                }

                foreach (var r in story.Resources)
                {
                    if (r == null || r.Trivial || r.Crafted || !string.IsNullOrEmpty(r.Goods) || string.IsNullOrEmpty(r.Id)) continue;
                    rows.Add(new ChestEntry
                    {
                        Kind = ChestEntryKind.Resource,
                        Id = r.Id,
                        MinRarity = r.Rarity,
                        Weight = DungeonTuning.ChestResourceWeight / countsByRarity[r.Rarity],
                    });
                }
            }

            rows.Add(new ChestEntry
            {
                Kind = ChestEntryKind.Weapon,
                Id = null,
                MinRarity = Rarity.Common,
                Weight = DungeonTuning.ChestWeaponWeight,
            });

            rows.Add(new ChestEntry { Kind = ChestEntryKind.Armour, MinRarity = Rarity.Common });

            return rows;
        }

        public static Rarity RollChestRarity(Rank rank, DirectorMood mood, Random rng, int extraRolls = 0)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            int rolls = DungeonTuning.ChestRarityRollsByMood[(int)mood] + Math.Max(0, extraRolls);
            Rarity best = Rarity.Common;
            for (int i = 0; i < rolls; i++)
            {
                var rolled = RollSingleChestRarity(rank, rng);
                if (rolled > best) best = rolled;
            }
            return best;
        }

        public static ChestLoot RollChest(Rank rank, DirectorMood mood, Random rng, NarrativeData story = null, int extraRolls = 0)
        {
            var rarity = RollChestRarity(rank, mood, rng, extraRolls);
            return RollChestForRarity(rank, rarity, rng, story);
        }

        public static ChestLoot RollChestForRarity(Rank rank, Rarity rarity, Random rng, NarrativeData story = null)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var table = Table(story);
            var picked = RollEntry(table, rarity, rng);

            var loot = new ChestLoot { Rarity = rarity };
            switch (picked.Kind)
            {
                case ChestEntryKind.Copper:
                    loot.Copper = RollChestCopper(rank, rarity, rng);
                    break;
                case ChestEntryKind.Resource:
                    loot.Copper = Math.Max(1, RollChestCopper(rank, rarity, rng) / DungeonTuning.ChestResourceCopperDivisor);
                    int units = rng.Next(DungeonTuning.ChestResourceMinUnits, DungeonTuning.ChestResourceMaxUnits + 1);
                    loot.Resources.Add((picked.Id, units));
                    break;
                case ChestEntryKind.Weapon:
                    loot.Copper = Math.Max(1, RollChestCopper(rank, rarity, rng) / DungeonTuning.ChestResourceCopperDivisor);
                    var family = AllWeaponFamilies[rng.Next(AllWeaponFamilies.Length)];
                    loot.Weapon = WeaponGenerator.Generate(family, rng.Next(), forcedRarity: rarity);
                    break;
                case ChestEntryKind.Armour:
                    loot.Copper = Math.Max(1, RollChestCopper(rank, rarity, rng) / DungeonTuning.ChestResourceCopperDivisor);
                    var armourSlot = (GearSlot)rng.Next(GearTuning.SlotCount);
                    var armourWeight = ArmouryTuning.ShopWeights[rng.Next(ArmouryTuning.ShopWeights.Length)];
                    loot.Armour = GearItem.OfArmour(armourSlot, armourWeight, rarity, rng.Next(ArmouryTuning.CrownLooks, int.MaxValue),
                        style: GearTuning.RollStyle(armourSlot, armourWeight, rng));
                    break;
            }
            return loot;
        }

        public static (string resourceId, int units)? Drop(EnemySpec e, DungeonPlan plan, NarrativeData story, Random rng)
        {
            if (e == null) throw new ArgumentNullException(nameof(e));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (story == null) return null;

            var rule = DropRuleFor(e);
            if (!rule.HasValue) return null;
            if (story.FindResource(rule.Value.ResourceId) == null) return null;

            if (e.Elite != EliteKind.None)
                return (rule.Value.ResourceId, DungeonTuning.EliteDropUnits);

            double rewardFactor = plan != null ? plan.RewardFactor : 1.0;
            double chance = Math.Min(1.0, rule.Value.Chance * rewardFactor);
            if (rng.NextDouble() >= chance) return null;

            int units = rule.Value.MinUnits == rule.Value.MaxUnits
                ? rule.Value.MinUnits
                : rng.Next(rule.Value.MinUnits, rule.Value.MaxUnits + 1);
            return (rule.Value.ResourceId, units);
        }

        static Rarity RollSingleChestRarity(Rank rank, Random rng)
        {
            double roll = rng.NextDouble() * 100.0;
            double acc = 0;
            int r = (int)rank;
            for (int i = 0; i < DungeonTuning.ChestRarityCount; i++)
            {
                acc += DungeonTuning.ChestRarityPercent[r, i];
                if (roll < acc) return ArmouryTuning.ClampAlphaRarity((Rarity)i);
            }
            return ArmouryTuning.AlphaMaxRarity;
        }

        static ChestEntry RollEntry(List<ChestEntry> table, Rarity chestRarity, Random rng)
        {
            double total = 0;
            ChestEntry lastPositive = null;
            for (int i = 0; i < table.Count; i++)
            {
                double w = EntryWeight(table[i], chestRarity);
                if (w > 0)
                {
                    total += w;
                    lastPositive = table[i];
                }
            }

            if (lastPositive == null) return table[table.Count - 1];
            double roll = rng.NextDouble() * total;
            for (int i = 0; i < table.Count; i++)
            {
                double w = EntryWeight(table[i], chestRarity);
                if (w <= 0) continue;
                if ((roll -= w) < 0) return table[i];
            }
            return lastPositive;
        }

        static double EntryWeight(ChestEntry entry, Rarity chestRarity)
        {
            if (entry.MinRarity > chestRarity) return 0;
            if (entry.Kind == ChestEntryKind.Copper) return DungeonTuning.ChestCopperWeightByRarity[(int)chestRarity];
            if (entry.Kind == ChestEntryKind.Weapon) return DungeonTuning.ChestWeaponWeightByRarity[(int)chestRarity];
            if (entry.Kind == ChestEntryKind.Armour) return DungeonTuning.ChestArmourWeightByRarity[(int)chestRarity];
            int steps = (int)chestRarity - (int)entry.MinRarity;
            return entry.Weight / Math.Pow(DungeonTuning.ChestRarityWeightDivisor, steps);
        }

        static int RollChestCopper(Rank rank, Rarity rarity, Random rng) =>
            Math.Max(1, (int)Math.Round(
                DungeonTuning.ChestCopperBase[(int)rank]
                    * (DungeonTuning.ChestCopperMinFactor + DungeonTuning.ChestCopperSpread * rng.NextDouble())
                    * DungeonTuning.ChestCopperByRarity[(int)rarity],
                MidpointRounding.AwayFromZero));

        static DropRule? DropRuleFor(EnemySpec e) => e.Species switch
        {
            Species.Slime => DungeonTuning.SlimeDrop,
            Species.Goblin => e.Weapon == GoblinWeapon.Focus ? DungeonTuning.ShamanDrop : DungeonTuning.GoblinDrop,
            Species.Wolf => DungeonTuning.WolfDrop,
            Species.HobgoblinChief => DungeonTuning.ChiefDrop,
            _ => null,
        };
    }
}
