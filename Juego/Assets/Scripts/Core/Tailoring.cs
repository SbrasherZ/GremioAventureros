using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // Balance numbers of making civil clothes. Prices proposed to the author on 2026-12-28 without objection.
    public static class TailorTuning
    {
        public const int TableFee = 2;          // copper per garment, to the guild
        public const int HatValue = 14, GlovesValue = 14, TrousersValue = 26, ShirtValue = 30, ShoesValue = 28;
        public const int ExperiencePerUnit = 5; // of the tailor's job, per unit of material
        public const int WardrobeSize = 40;     // garments kept besides the ones worn
        public const int BookSize = 60;         // designs
        public const int DesignNameLength = 24;
    }

    // A civil garment that can be sewn: its slot and style (the presentation's GarmentStyles), materials and worth. No rarity, no stats.
    public sealed class GarmentRecipe
    {
        public readonly GearSlot Slot;
        public readonly int Style, Value;
        public readonly IReadOnlyList<(string resourceId, int units)> Inputs;

        internal GarmentRecipe(GearSlot slot, int style, int value, params (string, int)[] inputs)
        {
            Slot = slot;
            Style = style;
            Value = value;
            Inputs = Array.AsReadOnly(inputs);
        }

        public int Experience => Inputs.Sum(i => i.units) * TailorTuning.ExperiencePerUnit;
    }

    // A design kept with a name, to make the same piece again: the seed gives its shape and details, the colour may change.
    // One book for every trade; only the tailor writes in it for now.
    public sealed class CraftDesign
    {
        public MainJob Job;
        public string Name;
        public GearSlot Slot;
        public int Style, Seed;
        public uint Tint;
    }

    public partial class Guild
    {
        // The styles that differ only in colour (the red shirt, the green doublet, the black and grey trousers, the black boots and
        // white gloves) are the same pattern: they are sewn from the first one with another colour.
        public static readonly IReadOnlyList<GarmentRecipe> GarmentRecipes = Array.AsReadOnly(new[]
        {
            new GarmentRecipe(GearSlot.Head, 1, TailorTuning.HatValue, ("lana", 1)),
            new GarmentRecipe(GearSlot.Head, 0, TailorTuning.HatValue, (FlaxId, 1)),
            new GarmentRecipe(GearSlot.Chest, 0, TailorTuning.ShirtValue, (FlaxId, 4)),
            new GarmentRecipe(GearSlot.Chest, 1, TailorTuning.ShirtValue, (FlaxId, 4)),
            new GarmentRecipe(GearSlot.Chest, GearTuning.BossShirtStyle, TailorTuning.ShirtValue, (FlaxId, 4)),
            new GarmentRecipe(GearSlot.Chest, 4, TailorTuning.ShirtValue, (FlaxId, 4)),
            new GarmentRecipe(GearSlot.Legs, 0, TailorTuning.TrousersValue, (FlaxId, 3)),
            new GarmentRecipe(GearSlot.Legs, GearTuning.BossTrousersStyle, TailorTuning.TrousersValue, (FlaxId, 3)),
            new GarmentRecipe(GearSlot.Legs, 4, TailorTuning.TrousersValue, (FlaxId, 3)),
            new GarmentRecipe(GearSlot.Legs, 3, TailorTuning.TrousersValue, (FlaxId, 3)),
            new GarmentRecipe(GearSlot.Legs, 6, TailorTuning.TrousersValue, (FlaxId, 3)),
            new GarmentRecipe(GearSlot.Feet, 0, TailorTuning.ShoesValue, ("cuero", 1), (FlaxId, 1)),
            new GarmentRecipe(GearSlot.Feet, 2, TailorTuning.ShoesValue, ("cuero", 1), (FlaxId, 1)),
            new GarmentRecipe(GearSlot.Hands, 0, TailorTuning.GlovesValue, ("cuero", 1)),
        });

        // The pattern a style is sewn from; null for what no tailor makes here yet (stockings and arm warmers).
        public static GarmentRecipe RecipeOf(GearSlot slot, int style)
        {
            int pattern = (slot, style) switch
            {
                (GearSlot.Chest, 2) => 0,
                (GearSlot.Chest, 3) => 1,
                (GearSlot.Legs, 1) or (GearSlot.Legs, 2) => 0,
                (GearSlot.Feet, 1) => 0,
                (GearSlot.Feet, GearTuning.BossBootsStyle) => 2,
                (GearSlot.Hands, 1) => 0,
                _ => style,
            };
            return GarmentRecipes.FirstOrDefault(r => r.Slot == slot && r.Style == pattern);
        }

        public static int GarmentValue(GearItem item) => item?.Kind == GearKind.Garment ? RecipeOf(item.Slot, item.Style)?.Value ?? 0 : 0;

        // The designs the player keeps.
        public readonly List<CraftDesign> Designs = new List<CraftDesign>();

        // Why the player cannot sew it now (on screen), or null.
        public string SewBlocker(GarmentRecipe recipe, bool guildStock)
        {
            if (recipe == null || (guildStock && AdventurerMode)) return "No se puede coser";
            if (PlayerMainJobLevel(MainJob.Tailor) <= 0) return "Falta el oficio";
            if (recipe.Inputs.Any(i => MaterialAtHand(i.resourceId, guildStock) < i.units)) return "Faltan materiales";
            if (PlayerCopper < TailorTuning.TableFee) return "Falta dinero para la mesa";
            return PlayerGear.Wardrobe.Count < TailorTuning.WardrobeSize ? null : "Ropero lleno";
        }

        // Sews it: materials and the table's fee are spent and the garment goes to the player's wardrobe. seam: how well the needle
        // followed the seam (0..1); it only teaches more, clothes have no quality. Null: not made.
        public GearItem SewGarment(GarmentRecipe recipe, int seed, uint tint, bool guildStock, float seam)
        {
            if (SewBlocker(recipe, guildStock) != null) return null;
            foreach (var (id, units) in recipe.Inputs)
                if (guildStock) Take(Stock, id, units);
                else PlayerGear.RemoveResourceUnits(id, units);
            PlayerCopper -= TailorTuning.TableFee;
            Copper += TailorTuning.TableFee;
            var made = GearItem.OfGarment(recipe.Slot, recipe.Style, seed, tint);
            PlayerGear.Wardrobe.Add(made);
            GainPlayerMainJobExperience(MainJob.Tailor, (int)Math.Round(recipe.Experience * (0.5 + Math.Clamp(seam, 0f, 1f))));
            return made;
        }

        // Keeps the garment's design under a name; null when the book is full or the name is empty or already in it.
        public CraftDesign KeepDesign(GearItem made, string name)
        {
            name = CleanDesignName(name);
            if (made?.Kind != GearKind.Garment || RecipeOf(made.Slot, made.Style) == null || name == null
                || Designs.Count >= TailorTuning.BookSize || DesignNamed(name) != null) return null;
            var design = new CraftDesign { Job = MainJob.Tailor, Name = name, Slot = made.Slot, Style = made.Style, Seed = made.Seed, Tint = made.Tint };
            Designs.Add(design);
            return design;
        }

        public bool RenameDesign(CraftDesign design, string name)
        {
            name = CleanDesignName(name);
            if (name == null || !Designs.Contains(design) || (DesignNamed(name) is CraftDesign other && other != design)) return false;
            design.Name = name;
            return true;
        }

        CraftDesign DesignNamed(string name) => Designs.Find(d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));

        internal static string CleanDesignName(string name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name)) return null;
            return name.Length <= TailorTuning.DesignNameLength ? name : name.Substring(0, TailorTuning.DesignNameLength).TrimEnd();
        }

        // Puts on a garment of the wardrobe; what was worn in that place goes back into it.
        public static bool WearFromWardrobe(GearItem[] civil, List<GearItem> wardrobe, GearItem garment)
        {
            int at = garment == null ? -1 : wardrobe.IndexOf(garment);
            if (at < 0 || garment.Kind != GearKind.Garment) return false;
            int slot = (int)garment.Slot;
            if (civil[slot] is GearItem worn) wardrobe[at] = worn;
            else wardrobe.RemoveAt(at);
            civil[slot] = garment;
            return true;
        }

        // Takes a worn garment off, into the wardrobe; false when it is full or nothing is worn there.
        public static bool StoreInWardrobe(GearItem[] civil, List<GearItem> wardrobe, GearSlot slot)
        {
            if (civil[(int)slot] is not GearItem worn || wardrobe.Count >= TailorTuning.WardrobeSize) return false;
            wardrobe.Add(worn);
            civil[(int)slot] = null;
            return true;
        }
    }
}
