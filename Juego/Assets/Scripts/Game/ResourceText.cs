using System.Collections.Generic;
using AdventurersGuild.Core;

// Spanish player-facing labels and tooltip lines for guild resources (used by inventory and storage tooltips).
public static class ResourceText
{
    static readonly Dictionary<string, (string Unit, string Units)> EnglishNames = new()
    {
        ["gel_slime"] = ("jar of slime gel", "jars of slime gel"),
        ["estofado_aventurero"] = ("adventurer's stew", "adventurer's stews"),
        ["asado_cazador"] = ("hunter's roast", "hunter's roasts"),
        ["sopa_arcana"] = ("arcane soup", "arcane soups"),
        ["banquete_gremio"] = ("guild feast", "guild feasts"),
        ["sello_purificador"] = ("purifier seal", "purifier seals"),
        ["nucleo_comun"] = ("common core", "common cores"),
        ["nucleo_poco_comun"] = ("uncommon core", "uncommon cores"),
        ["nucleo_raro"] = ("rare core", "rare cores"),
        ["nucleo_epico"] = ("epic core", "epic cores"),
        ["nucleo_legendario"] = ("legendary core", "legendary cores"),
        ["nucleo_mitico"] = ("mythic core", "mythic cores"),
        ["fragmento_comun"] = ("common core shard", "common core shards"),
        ["fragmento_poco_comun"] = ("uncommon core shard", "uncommon core shards"),
        ["fragmento_raro"] = ("rare core shard", "rare core shards"),
        ["fragmento_epico"] = ("epic core shard", "epic core shards"),
        ["fragmento_legendario"] = ("legendary core shard", "legendary core shards"),
        ["fragmento_mitico"] = ("mythic core shard", "mythic core shards"),
        ["fragmento_nucleo"] = ("core shard", "core shards"),
        ["oreja_goblin"] = ("goblin ear", "goblin ears"),
        ["piel_lobo"] = ("wolf pelt", "wolf pelts"),
        ["piel_oso"] = ("bear pelt", "bear pelts"),
        ["garra_oso"] = ("bear claw", "bear claws"),
        ["carne_oso"] = ("cut of bear meat", "cuts of bear meat"),
        ["cuero"] = ("hide", "hides"),
        ["lana"] = ("fleece of wool", "fleeces of wool"),
        ["colmillo_curvo"] = ("curved fang", "curved fangs"),
        ["esporas"] = ("pouch of brown spores", "pouches of brown spores"),
        ["mineral_cobre"] = ("chunk of copper ore", "chunks of copper ore"),
        ["carbon"] = ("lump of coal", "lumps of coal"),
        ["mineral_hierro"] = ("chunk of iron ore", "chunks of iron ore"),
        ["hierbas"] = ("bundle of healing herbs", "bundles of healing herbs"),
        ["insignia_clan"] = ("clan badge", "clan badges"),
        ["hueso_antiguo"] = ("ancient bone", "ancient bones"),
        ["seda_arana"] = ("skein of spider silk", "skeins of spider silk"),
        ["escama_pantano"] = ("bog scale", "bog scales"),
        ["mercancia_robada"] = ("bundle of stolen goods", "bundles of stolen goods"),
        ["hierba_cienaga"] = ("bundle of marsh weed", "bundles of marsh weed"),
        ["madera_roble"] = ("oak plank", "oak planks"),
        ["piedra"] = ("stone block", "stone blocks"),
        ["colmillo_ogro"] = ("ogre tusk", "ogre tusks"),
        ["esquirla_gargola"] = ("gargoyle shard", "gargoyle shards"),
        ["corazon_piedra"] = ("stone heart", "stone hearts"),
        ["lingote_viejo"] = ("old iron ingot", "old iron ingots"),
        ["escama_guiverno"] = ("wyvern scale", "wyvern scales"),
        ["acero_maldito"] = ("cursed steel ingot", "cursed steel ingots"),
        ["cuerno_demonio"] = ("demon horn", "demon horns"),
        ["ala_murcielago"] = ("bat wing", "bat wings"),
        ["chispa_fatua"] = ("vial of wisp spark", "vials of wisp spark"),
        ["flor_lunar"] = ("moonblossom", "moonblossoms"),
        ["velo_espectral"] = ("shred of spectral veil", "shreds of spectral veil"),
        ["garra_necrofago"] = ("ghoul claw", "ghoul claws"),
        ["esencia_sombra"] = ("vial of shadow essence", "vials of shadow essence"),
        ["pocion_menor"] = ("minor healing potion", "minor healing potions"),
        ["antidoto"] = ("antidote", "antidotes"),
        ["pocion_mana_menor"] = ("minor mana potion", "minor mana potions"),
        ["pocion_vigor_menor"] = ("minor stamina draught", "minor stamina draughts"),
        ["mochila_grande"] = ("heavy pack", "heavy packs"),
        ["lingote_cobre"] = ("copper ingot", "copper ingots"),
        ["lingote_hierro"] = ("iron ingot", "iron ingots"),
        ["trigo"] = ("sheaf of wheat", "sheaves of wheat"),
        ["lino"] = ("bundle of flax", "bundles of flax"),
        ["libro_herrero"] = ("Apprentice Smith Manual", "Apprentice Smith Manuals"),
        ["libro_curtidor"] = ("Apprentice Tanner Manual", "Apprentice Tanner Manuals"),
        ["libro_sastre"] = ("Apprentice Tailor Manual", "Apprentice Tailor Manuals"),
        ["libro_cocinero"] = ("Apprentice Cook Manual", "Apprentice Cook Manuals"),
        ["libro_tasador"] = ("Apprentice Appraiser Manual", "Apprentice Appraiser Manuals"),
        ["pez_rio"] = ("river fish", "river fish"),
        ["carpa_dorada"] = ("golden carp", "golden carp"),
        ["libro_alquimista"] = ("Apprentice Alchemist Manual", "Apprentice Alchemist Manuals"),
        ["cantimplora"] = ("empty canteen", "empty canteens"),
        ["antorcha"] = ("torch", "torches"),
        ["hacha_lenador"] = ("woodcutter's axe", "woodcutter's axes"),
        ["cana_pescar"] = ("fishing rod", "fishing rods"),
        ["lombrices"] = ("earthworm", "earthworms"),
        ["flecha_madera"] = ("wooden arrow", "wooden arrows"),
        ["flecha_hierro"] = ("iron-tipped arrow", "iron-tipped arrows"),
        ["flecha_acero"] = ("steel-tipped arrow", "steel-tipped arrows"),
        ["virote_madera"] = ("wooden bolt", "wooden bolts"),
        ["virote_hierro"] = ("iron bolt", "iron bolts"),
        ["virote_acero"] = ("steel bolt", "steel bolts"),
        ["cantimplora_llena"] = ("full canteen", "full canteens"),
        ["pan"] = ("loaf of bread", "loaves of bread"),
        ["manzana"] = ("apple", "apples"),
        ["hongo"] = ("mushroom", "mushrooms"),
        ["baya"] = ("handful of berries", "handfuls of berries"),
        ["zanahoria"] = ("carrot", "carrots"),
        ["repollo"] = ("cabbage", "cabbages"),
        ["papa"] = ("potato", "potatoes"),
        ["anillo_laton"] = ("brass ring", "brass rings"),
        ["pulsera_cobre"] = ("copper bracelet", "copper bracelets"),
        ["piedra_pulida"] = ("polished stone", "polished stones"),
        ["pluma"] = ("feather", "feathers"),
        ["asta"] = ("antler tip", "antler tips"),
    };

    public static string UnitName(Guild guild, string resourceId, bool plural = true)
    {
        if (string.IsNullOrEmpty(resourceId)) return "";
        if (Loc.IsEnglish && EnglishNames.TryGetValue(resourceId, out var en))
            return plural ? en.Units : en.Unit;
        var r = guild?.Story?.FindResource(resourceId);
        if (r != null)
        {
            string s = plural ? r.Units : r.Unit;
            if (!string.IsNullOrEmpty(s)) return s;
            return !string.IsNullOrEmpty(r.Units) ? r.Units : r.Unit ?? resourceId;
        }
        return resourceId;
    }

    public static string EnglishName(string resourceId, bool plural = false)
    {
        if (string.IsNullOrEmpty(resourceId)) return "";
        if (EnglishNames.TryGetValue(resourceId, out var en))
            return plural ? en.Units : en.Unit;
        return resourceId;
    }

    public static string Name(Guild guild, string resourceId, bool plural)
    {
        if (string.IsNullOrEmpty(resourceId)) return "";
        return Capital(UnitName(guild, resourceId, plural));
    }

    public static string Name(Guild guild, string resourceId)
    {
        if (string.IsNullOrEmpty(resourceId)) return "";
        return Capital(UnitName(guild, resourceId, plural: true));
    }

    public static string Name(Guild guild, GearItem item) =>
        item != null && item.Kind == GearKind.Resource ? Name(guild, item.ResourceId) : "";

    public static string RarityLine(GearItem item) =>
        item != null ? $"{Loc.T("Recurso", "Resource")} · {DisplayText.Of(item.Rarity)}" : "";

    public static string CountLine(GearItem item, int? countOverride = null)
    {
        if (item == null) return "";
        int count = countOverride ?? item.Count;
        return $"{Loc.T("Cantidad", "Count")}: x{count}";
    }

    public static string PriceLine(Guild guild, GearItem item)
    {
        if (guild == null || item == null || item.Kind != GearKind.Resource) return null;
        var r = guild.Story?.FindResource(item.ResourceId);
        if (r == null) return null;
        string fmt = Currency.Format(guild.PriceToday(r));
        return (Loc.IsEnglish ? $"Worth ~{fmt} each today" : $"Vale unos {fmt} c/u hoy") + OrderNote(guild, r);
    }

    // With a Crown order on, the day's price holds only for the units it still lacks.
    public static string OrderNote(Guild guild, Resource r)
    {
        if (guild?.ActiveCrownOrder is not PriceEvent order || r == null || order.ResourceId != r.Id) return "";
        int left = System.Math.Max(0, order.Wanted - order.Delivered);
        string rest = Currency.Format(guild.PriceOn(r, guild.Day, withCrownOrder: false));
        return Loc.T($"\nEse precio es por los {left} que pide la Corona; el resto, a {rest}", $"\nThat price is for the {left} the Crown still wants; the rest, at {rest}");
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
            lines.Add(Loc.IsEnglish ? $"Burn time left: {min}:{rem:00} min" : $"Duración restante: {min}:{rem:00} min.");
        }
        return lines;
    }

    // What a food fills, or null when it is not one.
    static string MealLine(string resourceId)
    {
        var def = Consumables.Find(resourceId);
        if (def == null || def.Kind != ConsumableKind.Food) return null;
        return def.Thirst > 0
            ? Loc.T($"Comerlo da {def.Hunger:0} de hambre y {def.Thirst:0} de sed.", $"Restores {def.Hunger:0} hunger and {def.Thirst:0} thirst.")
            : Loc.T($"Comerlo da {def.Hunger:0} de hambre.", $"Restores {def.Hunger:0} hunger.");
    }

    public static List<string> PurposeLines(Guild guild, string resourceId)
    {
        var lines = new List<string>();
        if (guild == null || string.IsNullOrEmpty(resourceId)) return lines;

        var r = guild.Story?.FindResource(resourceId);
        if (r != null && Guild.IsGoods(r))
        {
            if (Guild.JobForBook(resourceId) is MainJob job)
                lines.Add(Loc.IsEnglish
                    ? $"Unlocks the {DisplayText.Of(job)} trade; double-click to read."
                    : $"Para desbloquear la profesión de {DisplayText.Of(job)}; doble clic para leerlo.");
            else if (resourceId == ShowcaseTuning.CanteenId)
                lines.Add(Loc.T("Para llevar agua; se llena en el pozo de la plaza.", "Carries water; refill at the town square well."));
            else if (resourceId == ShowcaseTuning.TorchId)
                lines.Add(Loc.T(
                    "Ilumina cuevas y noches al equiparla en la mano secundaria (T: encender/apagar, G: lanzar al suelo). Clic derecho o doble clic para equipar.",
                    "Lights caves and nights when held in your off-hand (T: toggle flame, G: toss on the ground). Right-click or double-click to equip."));
            else if (resourceId == ShowcaseTuning.AxeId)
                lines.Add(Loc.T(
                    "No se equipa: llévala en la mochila. Los árboles del pueblo no se talan; toma un encargo de bosque en el tablón de contratos, sal por el portón y mantén E frente a un árbol.",
                    "Not equipped — keep it in your pack. Town trees cannot be felled; take a forest errand at the contract board, exit through the gate, and hold E at a tree."));
            else if (resourceId == ShowcaseTuning.RodId)
                lines.Add(Loc.T(
                    "No se equipa: llévala en la mochila con carnada. Toma un encargo de bosque en el tablón de contratos, sal por el portón y mantén E en la orilla del río.",
                    "Not equipped — keep it in your pack with bait. Take a forest errand at the contract board, exit through the gate, and hold E at a riverbank."));
            else if (resourceId == ShowcaseTuning.BaitId)
                lines.Add(Loc.T("Carnada para la caña: se va una con cada pez que pica. También se cavan en la tierra húmeda de las orillas.", "Fishing bait: uses one per bite. You can also dig up more along damp riverbanks."));
            else if (Ammo.KindOf(resourceId) is AmmoKind ammo)
            {
                lines.Add(ammo == AmmoKind.Arrow
                    ? Loc.T("Munición de arco.", "Bow ammunition.")
                    : Loc.T("Munición de ballesta.", "Crossbow ammunition."));
                lines.Add($"{Loc.T("Daño del tiro", "Shot damage")}: ×{Ammo.DamageFactor(resourceId):0.#}");
                if (ammo == AmmoKind.Bolt) lines.Add(RepeatingNote);
                lines.Add(guild.PlayerGear.ChosenAmmo(ammo) == resourceId
                    ? Loc.T("En uso.", "Equipped.")
                    : Loc.T("Doble clic para usarla.", "Double-click to equip."));
            }
            else if (resourceId == ShowcaseTuning.FullCanteenId)
                lines.Add(Loc.IsEnglish
                    ? $"Restores {NeedsTuning.WaterRestores} thirst and empties the canteen."
                    : $"Beberla da {NeedsTuning.WaterRestores} de sed y queda vacía.");
            else if (MealLine(resourceId) is string goodsMeal) lines.Add(goodsMeal);
            return lines;
        }

        bool dish = SurvivalRules.BuffForFood(resourceId) != FoodBuffKind.None;
        if (dish) lines.AddRange(EffectLines(guild, resourceId)); // a dish is carried for what it does besides filling
        else if (MealLine(resourceId) is string meal) lines.Add(meal);

        switch (guild.UseOf(resourceId))
        {
            case ResourceUse.Crown:
                lines.Add(Loc.T("Se vende a la Corona", "Sold to the Crown"));
                break;
            case ResourceUse.Shop:
                lines.Add(Loc.T("Se vende en la tienda del gremio", "Sold in the guild shop"));
                break;
            case ResourceUse.NotBought:
                lines.Add(Loc.T("El gremio no lo compra", "Not bought by the guild"));
                break;
        }

        foreach (var recipe in Guild.Recipes)
        {
            if (!UsesInput(recipe, resourceId)) continue;
            string product = RecipeProductName(guild, recipe);
            string trade = DisplayText.Of(recipe.Trade);
            lines.Add(Loc.IsEnglish ? $"Used to craft: {product} ({trade})" : $"Se usa para fabricar: {product} ({trade})");
        }

        foreach (var recipe in Guild.ArmourRecipes)
            if (recipe.Uses(resourceId))
                lines.Add(Loc.IsEnglish
                    ? $"Used to craft: {DisplayText.Of(recipe.Rarity).ToLowerInvariant()} armour ({DisplayText.Of(recipe.Job)})"
                    : $"Se usa para fabricar: armadura {Feminine(DisplayText.Of(recipe.Rarity).ToLowerInvariant())} ({DisplayText.Of(recipe.Job)})");

        foreach (var recipe in WeaponCrafting.Recipes)
            if (Takes(recipe.Inputs, resourceId))
                lines.Add(Loc.T($"En el yunque: arma {Feminine(DisplayText.Of(recipe.Rarity).ToLowerInvariant())}", $"At the anvil: {DisplayText.Of(recipe.Rarity).ToLowerInvariant()} weapon"));
        foreach (var recipe in Guild.GarmentRecipes)
            if (Takes(recipe.Inputs, resourceId))
            {
                lines.Add(Loc.T("En la mesa de sastre: ropa", "At the tailor's table: clothes"));
                break;
            }
        if (resourceId == NeedsTuning.WheatId) lines.Add(Loc.T("En la cocina: pan", "In the kitchen: bread"));
        if (resourceId == Guild.WoodId || resourceId == Guild.StoneId)
            lines.Add(Loc.T("Con esto se levantan las casas del pueblo", "The town's houses are built with it"));
        if (resourceId == Guild.WoodId) lines.Add(Loc.T("En el taller: flechas y virotes de madera", "At the workshop: wooden arrows and bolts"));

        if (r != null && r.Crafted)
        {
            if (resourceId == Guild.PotionId)
                lines.Add(Loc.IsEnglish
                    ? $"Restores {(int)System.Math.Round(ConsumableTuning.MinorHealthShare * 100.0)}% health."
                    : $"Restaura {(int)System.Math.Round(ConsumableTuning.MinorHealthShare * 100.0)}% de vida.");
            else if (resourceId == Guild.AntidoteId)
                lines.Add(Loc.T("Cura venenos y protege en combate y misiones.", "Cures poison and guards against toxins in combat and missions."));
            else if (resourceId == Guild.ManaPotionId)
                lines.Add(Loc.IsEnglish
                    ? $"Restores {(int)System.Math.Round(PotionRules.ManaShare * 100.0)}% mana."
                    : $"Restaura {(int)System.Math.Round(PotionRules.ManaShare * 100.0)}% de maná.");
            else if (resourceId == Guild.VigorPotionId)
                lines.Add(Loc.IsEnglish
                    ? $"Restores {(int)PotionRules.VigorAmount} stamina."
                    : $"Restaura {(int)PotionRules.VigorAmount} de vigor.");
            else if (resourceId == CoreRules.PurifierSealId)
                lines.AddRange(EffectLines(guild, resourceId));
            // Dungeon loot, not workshop goods: what they are for is the altar.
            else if (CoreRules.TierOfId(resourceId) != null)
            {
                lines.Add(Loc.T("Se purifica en el altar con un sello: da un arma sin tasar, monedas y un material.", "Purified at the altar with a seal: gives an unappraised weapon, coins and a material."));
                return lines;
            }
            else if (CoreRules.IsShard(resourceId))
            {
                lines.Add(Loc.T($"En el altar, {CoreRules.ShardsPerCore} fragmentos iguales forman un núcleo.", $"At the altar, {CoreRules.ShardsPerCore} matching shards make one core."));
                return lines;
            }
            bool isAlchemy = resourceId == CoreRules.PurifierSealId || resourceId == Guild.PotionId || resourceId == Guild.AntidoteId
                || resourceId == Guild.ManaPotionId || resourceId == Guild.VigorPotionId;
            lines.Add(dish ? Loc.T("Se cocina en la cocina (F5).", "Cooked in the kitchen (F5).") : isAlchemy
                ? Loc.T("Se prepara en la mesa de alquimia o en la cocina (F5).", "Brewed at the alchemy bench or in the kitchen (F5).")
                : Loc.T("Se fabrica en un taller", "Crafted at a workshop"));
        }

        return lines;
    }

    static bool Takes(IReadOnlyList<(string resourceId, int units)> inputs, string resourceId)
    {
        for (int i = 0; i < inputs.Count; i++)
            if (inputs[i].resourceId == resourceId) return true;
        return false;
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
            string name = UnitName(guild, recipe.ProductId, plural: false);
            return string.IsNullOrEmpty(name) ? recipe.ProductId : name;
        }
        if (recipe.WeaponRarity is Rarity rarity)
            return ForgedWeaponName(rarity);
        return Loc.T("arma", "weapon");
    }

    static string ForgedWeaponName(Rarity rarity) => Loc.IsEnglish
        ? rarity switch
        {
            Rarity.Common => "common weapon",
            Rarity.Uncommon => "uncommon weapon",
            Rarity.Rare => "rare weapon",
            Rarity.Epic => "epic weapon",
            Rarity.Legendary => "legendary weapon",
            Rarity.Mythic => "mythic weapon",
            _ => "weapon",
        }
        : rarity switch
        {
            Rarity.Common => "arma común",
            Rarity.Uncommon => "arma poco común",
            Rarity.Rare => "arma rara",
            Rarity.Epic => "arma épica",
            Rarity.Legendary => "arma legendaria",
            Rarity.Mythic => "arma mítica",
            _ => "arma",
        };

    // CombatRules.ShotFactor: only the bow and the single-shot crossbow gain from the ammunition's material.
    static string RepeatingNote => Loc.T("La ballesta de repetición pega igual con cualquier virote.", "The repeating crossbow hits the same with any bolt.");

    // What it does for whoever uses it, and nothing of where it comes from or goes: for the workshops.
    public static List<string> EffectLines(Guild guild, string id)
    {
        var lines = new List<string>();
        void Add(string es, string en) => lines.Add(Loc.T(es, en));
        void More(float mult, string es, string en) { if (mult > 1f) Add($"+{(mult - 1f) * 100f:0} % {es}", $"+{(mult - 1f) * 100f:0} % {en}"); }
        if (id == CoreRules.PurifierSealId) Add("Purifica un núcleo en el altar.", "Purifies one core at the altar.");
        else if (Ammo.KindOf(id) is AmmoKind kind)
        {
            Add($"Daño del tiro: ×{Ammo.DamageFactor(id):0.#}", $"Shot damage: ×{Ammo.DamageFactor(id):0.#}");
            if (kind == AmmoKind.Bolt) lines.Add(RepeatingNote);
        }
        else if (id == Guild.AntidoteId) Add("Cura venenos y protege en combate y misiones.", "Cures poison and guards against toxins in combat and missions.");
        else if (id == Guild.ManaPotionId) Add($"Restaura {PotionRules.ManaShare * 100f:0} % de maná.", $"Restores {PotionRules.ManaShare * 100f:0} % mana.");
        else if (id == Guild.VigorPotionId) Add($"Restaura {PotionRules.VigorAmount:0} de vigor.", $"Restores {PotionRules.VigorAmount:0} stamina.");
        else if (Consumables.Find(id) is ConsumableDef d)
        {
            if (d.HealthShare > 0f) Add($"Restaura {d.HealthShare * 100f:0} % de vida.", $"Restores {d.HealthShare * 100f:0} % health.");
            if (d.Hunger > 0) Add($"Comerlo da {d.Hunger:0} de hambre.", $"Restores {d.Hunger:0} hunger.");
            if (d.Thirst > 0) Add($"Quita {d.Thirst:0} de sed.", $"Restores {d.Thirst:0} thirst.");
            var b = SurvivalRules.SpecOf(SurvivalRules.BuffForFood(id));
            if (b.Kind != FoodBuffKind.None)
            {
                Add($"Durante {b.DurationSeconds / 60f:0} minutos:", $"For {b.DurationSeconds / 60f:0} minutes:");
                More(b.HealthMult, "de vida", "health");
                More(b.StrengthMult, "de fuerza", "strength");
                More(b.MaxStaminaMult, "de resistencia", "stamina");
                More(b.StaminaRegenMult, "de recuperación de resistencia", "stamina recovery");
                More(b.MaxManaMult, "de maná", "mana");
                More(b.ManaRegenMult, "de recuperación de maná", "mana recovery");
                More(1f + b.CritBonus, "de crítico", "critical chance");
            }
        }
        return lines;
    }

    internal static string Capital(string text) =>
        string.IsNullOrEmpty(text) ? "" : char.ToUpperInvariant(text[0]) + text.Substring(1);

    // "raro" is "rara" beside a feminine word; "común" does not change.
    static string Feminine(string adjective) => adjective.EndsWith("o", System.StringComparison.Ordinal) ? adjective.Substring(0, adjective.Length - 1) + "a" : adjective;
}
