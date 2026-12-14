using System.Collections.Generic;
using AdventurersGuild.Core;

// Spanish player-facing labels and tooltip lines for guild resources (used by inventory and storage tooltips).
public static class ResourceText
{
    public static string Name(Guild guild, string resourceId)
    {
        if (string.IsNullOrEmpty(resourceId)) return "";
        var r = guild?.Story?.FindResource(resourceId);
        if (r != null)
        {
            if (!string.IsNullOrEmpty(r.Units)) return Capital(r.Units);
            if (!string.IsNullOrEmpty(r.Unit)) return Capital(r.Unit);
        }
        return resourceId;
    }

    public static string Name(Guild guild, GearItem item) =>
        item != null && item.Kind == GearKind.Resource ? Name(guild, item.ResourceId) : "";

    public static string RarityLine(GearItem item) =>
        item != null ? $"Recurso · {DisplayText.Of(item.Rarity)}" : "";

    public static string CountLine(GearItem item, int? countOverride = null)
    {
        if (item == null) return "";
        int count = countOverride ?? item.Count;
        return $"Cantidad: x{count}";
    }

    public static string PriceLine(Guild guild, GearItem item)
    {
        if (guild == null || item == null || item.Kind != GearKind.Resource) return null;
        var r = guild.Story?.FindResource(item.ResourceId);
        if (r == null) return null;
        return $"Vale unos {Currency.Format(guild.PriceToday(r))} c/u hoy";
    }

    public static List<string> PurposeLines(Guild guild, GearItem item)
    {
        if (item == null || item.Kind != GearKind.Resource) return new List<string>();
        var lines = PurposeLines(guild, item.ResourceId);
        if (item.IsTorch)
        {
            float secs = item.Fuel > 0f ? item.Fuel : ShowcaseTuning.TorchBurnSeconds;
            int total = System.Math.Max(0, (int)System.Math.Floor(secs));
            int min = total / 60;
            int rem = total % 60;
            lines.Add($"Duración restante: {min}:{rem:00} min.");
        }
        return lines;
    }

    public static List<string> PurposeLines(Guild guild, string resourceId)
    {
        var lines = new List<string>();
        if (guild == null || string.IsNullOrEmpty(resourceId)) return lines;

        var r = guild.Story?.FindResource(resourceId);
        if (r != null && Guild.IsGoods(r))
        {
            if (Guild.JobForBook(resourceId) is MainJob job)
                lines.Add($"Para desbloquear la profesión de {DisplayText.Of(job)}; doble clic para leerlo.");
            else if (resourceId == ShowcaseTuning.CanteenId)
                lines.Add("Para llevar agua; se llena en el pozo de la plaza.");
            else if (resourceId == ShowcaseTuning.TorchId)
                lines.Add("Ilumina cuevas y noches al equiparla en la mano secundaria (T: encender/apagar, G: lanzar al suelo). Clic derecho o doble clic para equipar.");
            else if (resourceId == ShowcaseTuning.AxeId)
                lines.Add("Para talar árboles en los encargos; hay que llevarla en la mochila.");
            else if (resourceId == ShowcaseTuning.RodId)
                lines.Add("Para pescar en los ríos de los encargos; hay que llevarla en la mochila, con carnada.");
            else if (resourceId == ShowcaseTuning.BaitId)
                lines.Add("Carnada para la caña: se va una con cada pez que pica. También se cavan en la tierra húmeda de las orillas.");
            else if (Ammo.KindOf(resourceId) is AmmoKind ammo)
            {
                lines.Add(ammo == AmmoKind.Arrow ? "Munición de arco." : "Munición de ballesta.");
                lines.Add($"Daño del tiro: ×{Ammo.DamageFactor(resourceId):0.#}");
                lines.Add(guild.PlayerGear.ChosenAmmo(ammo) == resourceId ? "En uso." : "Doble clic para usarla.");
            }
            else if (resourceId == ShowcaseTuning.FullCanteenId)
                lines.Add($"Beberla da {NeedsTuning.WaterRestores} de sed y queda vacía.");
            else if (resourceId == NeedsTuning.BreadId)
                lines.Add($"Comerlo da {NeedsTuning.BreadRestores} de hambre.");
            return lines;
        }

        switch (guild.UseOf(resourceId))
        {
            case ResourceUse.Crown:
                lines.Add("Se vende a la Corona");
                break;
            case ResourceUse.Shop:
                lines.Add("Se vende en la tienda del gremio");
                break;
            case ResourceUse.NotBought:
                lines.Add("El gremio no lo compra");
                break;
        }

        foreach (var recipe in Guild.Recipes)
        {
            if (!UsesInput(recipe, resourceId)) continue;
            string product = RecipeProductName(guild, recipe);
            string trade = DisplayText.Of(recipe.Trade);
            lines.Add($"Se usa para fabricar: {product} ({trade})");
        }

        foreach (var recipe in Guild.ArmourRecipes)
            if (recipe.Uses(resourceId))
                lines.Add($"Se usa para fabricar: armadura {DisplayText.Of(recipe.Rarity).ToLowerInvariant()} ({DisplayText.Of(recipe.Job)})");

        if (r != null && r.Crafted)
        {
            if (resourceId == Guild.PotionId)
                lines.Add($"Restaura {(int)System.Math.Round(ConsumableTuning.MinorHealthShare * 100.0)}% de vida.");
            else if (resourceId == Guild.AntidoteId)
                lines.Add("Cura venenos y protege en combate y misiones.");
            else if (resourceId == Guild.ManaPotionId)
                lines.Add($"Restaura {(int)System.Math.Round(PotionRules.ManaShare * 100.0)}% de maná.");
            else if (resourceId == Guild.VigorPotionId)
                lines.Add($"Restaura {(int)PotionRules.VigorAmount} de vigor.");
            bool isAlchemy = resourceId == Guild.PotionId || resourceId == Guild.AntidoteId
                || resourceId == Guild.ManaPotionId || resourceId == Guild.VigorPotionId;
            lines.Add(isAlchemy
                ? "Se prepara en la mesa de alquimia o en Almacén → Alquimia."
                : "Se fabrica en un taller");
        }

        return lines;
    }

    static bool UsesInput(CraftRecipe recipe, string resourceId)
    {
        if (recipe == null || recipe.Inputs == null) return false;
        for (int i = 0; i < recipe.Inputs.Count; i++)
            if (recipe.Inputs[i].resourceId == resourceId)
                return true;
        return false;
    }

    static string RecipeProductName(Guild guild, CraftRecipe recipe)
    {
        if (!string.IsNullOrEmpty(recipe.ProductId))
        {
            var prod = guild?.Story?.FindResource(recipe.ProductId);
            if (prod != null)
                return !string.IsNullOrEmpty(prod.Unit) ? prod.Unit : prod.Units;
            return recipe.ProductId;
        }
        if (recipe.WeaponRarity is Rarity rarity)
            return ForgedWeaponName(rarity);
        return "arma";
    }

    static string ForgedWeaponName(Rarity rarity) => rarity switch
    {
        Rarity.Common => "arma común",
        Rarity.Uncommon => "arma poco común",
        Rarity.Rare => "arma rara",
        Rarity.Epic => "arma épica",
        Rarity.Legendary => "arma legendaria",
        Rarity.Mythic => "arma mítica",
        _ => "arma",
    };

    static string Capital(string text) =>
        string.IsNullOrEmpty(text) ? "" : char.ToUpperInvariant(text[0]) + text.Substring(1);
}
