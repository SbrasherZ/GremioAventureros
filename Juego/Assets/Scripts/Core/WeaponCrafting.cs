using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public sealed class WeaponCraftRecipe
    {
        public readonly Rarity Rarity;
        public readonly int CopperCost;
        public readonly (string resourceId, int units)[] Inputs;
        public readonly int Experience;

        public WeaponCraftRecipe(Rarity rarity, int copperCost, int experience, params (string resourceId, int units)[] inputs)
        {
            Rarity = rarity;
            CopperCost = copperCost;
            Experience = experience;
            Inputs = inputs ?? Array.Empty<(string, int)>();
        }
    }

    public static class WeaponCrafting
    {
        public static readonly WeaponFamily[] CraftableFamilies = (WeaponFamily[])Enum.GetValues(typeof(WeaponFamily));

        public static readonly IReadOnlyList<WeaponCraftRecipe> Recipes = Array.AsReadOnly(new[]
        {
            new WeaponCraftRecipe(Rarity.Common, 45, 50, ("mineral_hierro", 2), ("carbon", 1)),
            new WeaponCraftRecipe(Rarity.Uncommon, 140, 110, ("lingote_viejo", 3), ("carbon", 2)),
            new WeaponCraftRecipe(Rarity.Rare, 380, 220, ("lingote_viejo", 4), ("colmillo_ogro", 2), ("carbon", 2)),
        });

        public static WeaponCraftRecipe RecipeFor(Rarity rarity)
        {
            for (int i = 0; i < Recipes.Count; i++)
                if (Recipes[i].Rarity == rarity) return Recipes[i];
            return null;
        }

        public static bool CanAfford(Guild g, Rarity rarity, bool useGuildStock = true)
        {
            if (g == null) return false;
            var recipe = RecipeFor(rarity);
            if (recipe == null) return false;
            int purse = useGuildStock ? g.Copper : g.PlayerCopper;
            if (purse < recipe.CopperCost) return false;
            foreach (var (id, need) in recipe.Inputs)
            {
                int have = useGuildStock ? (g.Stock.TryGetValue(id, out int s) ? s : 0) : g.PlayerGear.CountResource(id);
                if (have < need) return false;
            }
            return true;
        }

        // Forges a procedural weapon of any of the 18 families (including Brawler Gauntlets/Knuckles/Claws).
        // Higher Blacksmith level rolls better value seeds and guarantees stronger Damage.
        public static Weapon Forge(Guild g, WeaponFamily family, Rarity rarity, Random rng, bool useGuildStock = true, bool forceFromCopperOnly = false)
        {
            if (g == null) return null;
            var recipe = RecipeFor(rarity);
            if (recipe == null) return null;

            int blacksmithLevel = Math.Max(1, g.PlayerMainJobLevel(MainJob.Blacksmith));
            if (blacksmithLevel < ArmourCraftTuning.LevelFor(rarity)) return null;

            if (forceFromCopperOnly)
            {
                int flatCost = recipe.CopperCost * 3;
                if (g.PlayerCopper < flatCost) return null;
                g.PlayerCopper -= flatCost;
            }
            else
            {
                if (!CanAfford(g, rarity, useGuildStock)) return null;
                if (useGuildStock) g.Copper -= recipe.CopperCost;
                else g.PlayerCopper -= recipe.CopperCost;
                foreach (var (id, need) in recipe.Inputs)
                {
                    if (useGuildStock)
                    {
                        g.Stock[id] = g.Stock[id] - need;
                        if (g.Stock[id] <= 0) g.Stock.Remove(id);
                    }
                    else
                    {
                        g.PlayerGear.RemoveResourceUnits(id, need);
                    }
                }
            }

            rng ??= new Random(g.Day * 997 + g.Storage.Count * 31 + (int)family);
            int bpSeed = rng.Next();
            int bestValSeed = rng.Next();
            int attempts = Math.Clamp(1 + blacksmithLevel / 25, 1, 5);
            Weapon best = WeaponGenerator.Generate(family, bpSeed, bestValSeed, rarity);
            for (int i = 1; i < attempts; i++)
            {
                var candidate = WeaponGenerator.Generate(family, bpSeed, rng.Next(), rarity);
                if (candidate.Damage > best.Damage) best = candidate;
            }

            best.History = new WeaponChronicle
            {
                FinderName = g.PlayerLook?.Name ?? "Herrero",
                OriginDungeon = "Forja del Gremio",
                ForgedDay = Math.Max(1, g.Day),
            };

            g.GainPlayerMainJobExperience(MainJob.Blacksmith, recipe.Experience);
            if (!g.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(best)))
                g.Storage.Add(best);
            return best;
        }
    }
}
