using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// What the player makes with their own hands, shown as goods (Goods.cs): smelting, arrows, armour and potions. The forge (F9),
// the alchemy table and the Adventurer's workshop show these same pages. Each thing can be made quickly, as always, or by hand
// with its trade's game (CraftingMinigameHud), where the work done sets how good it comes out.
public partial class GuildBootstrap
{
    static readonly MainJob[] ArmourJobs = { MainJob.Blacksmith, MainJob.Tanner, MainJob.Tailor };
    static readonly int[] FletchLots = { 1, 5, 20 }; // planks in one go

    MainJob craftJob = MainJob.Blacksmith;
    int craftMaterial, craftWeight; // within the job's recipes and the recipe's weights
    bool workFromStock = true;      // the Boss may work with the storeroom; an Adventurer never does

    internal bool WorkFromStock => workFromStock && BossRole;
    internal int AtHand(string id) => guild.MaterialAtHand(id, WorkFromStock);

    // The strip over a page of work: a line at the left, whose materials at the right; page loses its height.
    internal void WorkStrip(ref Rect page, string line)
    {
        float h = P(30f), tabs = 0f;
        if (BossRole)
        {
            string[] names = { Loc.T("Con el almacén", "From storage"), Loc.T("Con tu mochila", "From your bag") };
            foreach (var n in names) tabs += HudKit.Measure(n, 13f).x + P(34f);
            workFromStock = HudKit.Tabs(page.xMax - tabs, page.y, names, workFromStock ? 0 : 1, size: 13f) == 0;
        }
        HudKit.Fit(new Rect(page.x, page.y, page.width - tabs - P(16f), h), line, 14.5f, HudKit.Dim);
        page.yMin += h + P(12f);
    }

    internal Part NeedOf(string id, int units) => new Part { Icon = GearIcons.OfResource(id), Name = Capital(ResourceText.Name(guild, id, plural: true) is { Length: > 0 } n ? n : id), Have = AtHand(id), Units = units };

    internal string TradeLine(MainJob job)
    {
        int level = guild.PlayerMainJobLevel(job);
        return level > 0
            ? Loc.T($"{DisplayText.Of(job)} · nivel {level}", $"{DisplayText.Of(job)} · level {level}")
            : Loc.T($"{DisplayText.Of(job)} · sin aprender: su libro está en la tienda del mostrador", $"{DisplayText.Of(job)} · unlearned: its book is at the shop counter");
    }

    // Tells the log when the work raised the trade.
    internal void TellTradeLevel(MainJob job, int before)
    {
        int now = guild.PlayerMainJobLevel(job);
        if (now > before) Log(Loc.T($"Tu oficio de {DisplayText.Of(job)} subió a nivel {now}", $"Your {DisplayText.Of(job)} trade rose to level {now}"), LogTab.Adventures);
    }

    internal static string QualityWord(CraftQuality q) => q switch
    {
        CraftQuality.Masterwork => Loc.T("Obra maestra", "Masterwork"),
        CraftQuality.Refined => Loc.T("Buen trabajo", "Fine work"),
        _ => Loc.T("Trabajo sencillo", "Plain work"),
    };

    internal static string ByHand => Loc.T("Hacer a mano", "Make by hand");
    internal static string Quickly => Loc.T("Rápido", "Quickly");

    // ---- Smelting ----

    internal void DrawSmelting(Rect page)
    {
        WorkStrip(ref page, Loc.T($"{Crafting.OrePerIngot} minerales dan 1 lingote. El sobrante se conserva.", $"{Crafting.OrePerIngot} ore make 1 ingot. What is left over is kept."));
        var goods = new List<Good>();
        foreach (string ore in Crafting.SmeltableOres)
        {
            string id = ore, ingot = Crafting.IngotForOre(id);
            int have = AtHand(id), ingots = WorkFromStock ? Crafting.Smelt(id, have).Ingots : guild.PlayerGear.MaxSmeltableIngots(id);
            string ingotName = ResourceText.Name(guild, ingot, plural: ingots != 1);
            var g = ResourceGood("fundir", new Resource { Id = id, Rarity = narrative?.FindResource(id)?.Rarity ?? Rarity.Common }, making: true);
            g.Foot = ingots > 0 ? $"→ {ingots}" : have.ToString();
            g.Corner = ingots > 0 ? Loc.T("listo", "ready") : null;
            g.Needs.Add(NeedOf(id, Crafting.OrePerIngot));
            g.Text = Loc.T($"Sale: {ingotName}\nYa tienes {AtHand(ingot)}", $"Makes: {ingotName}\nYou have {AtHand(ingot)}");
            string blocker = ingots > 0 ? null : have >= Crafting.OrePerIngot ? BagFullLine : Loc.T("Falta mineral", "Not enough ore");
            goods.Add(g.Can(ingots > 0 ? Loc.T($"Fundir todo · {ingots} {(ingots == 1 ? "lingote" : "lingotes")}", $"Smelt it all · {ingots} {(ingots == 1 ? "ingot" : "ingots")}") : Loc.T("Fundir", "Smelt"), () =>
            {
                var done = WorkFromStock ? guild.SmeltStock(id) : guild.PlayerGear.SmeltOre(id, narrative?.FindResource(ingot)?.Rarity ?? Rarity.Common);
                if (!done.Smelted) return;
                string line = Loc.T($"Fundiste {done.OreUsed} minerales en {done.Ingots} {(done.Ingots == 1 ? "lingote" : "lingotes")}", $"Smelted {done.OreUsed} ore into {done.Ingots} {(done.Ingots == 1 ? "ingot" : "ingots")}");
                HudKit.Reveal(HudKit.Scene.Furnace, GearIcons.OfResource(id), GearIcons.OfResource(ingot), $"+{done.Ingots} {ResourceText.Name(guild, ingot, plural: done.Ingots != 1)}", line, new Color(1f, 0.66f, 0.24f));
                GuildSfx.PlayGavelBang();
                Log(line, LogTab.Sales);
                Save();
            }, blocker, HudKit.Look.Gold));
        }
        DrawGoods(page, goods, "");
    }

    internal static string BagFullLine => Loc.T("Tu mochila está llena", "Your bag is full");

    // ---- Wooden arrows and bolts, out of the storeroom's planks (Guild.FletchStock) ----

    internal void DrawFletching(Rect page)
    {
        int wood = guild.Stock.TryGetValue(Guild.WoodId, out int w) ? w : 0;
        HudKit.Fit(new Rect(page.x, page.y, page.width, P(30f)), Loc.T($"1 tablón da {Crafting.CraftArrowsPerWood}. Sale del almacén y vuelve a él. Las de hierro y acero se compran.", $"1 plank makes {Crafting.CraftArrowsPerWood}. From storage and back to it. Iron and steel ones are bought."), 14.5f, HudKit.Dim);
        page.yMin += P(42f);
        var goods = new List<Good>();
        foreach (var kind in new[] { AmmoKind.Arrow, AmmoKind.Bolt })
        {
            string id = Ammo.Ids(kind)[0];
            int have = guild.Stock.TryGetValue(id, out int n) ? n : 0;
            var g = ResourceGood("municion", new Resource { Id = id, Rarity = Rarity.Common }, making: true);
            g.Foot = have.ToString();
            g.Needs.Add(new Part { Icon = GearIcons.OfResource(Guild.WoodId), Name = Capital(ResourceText.Name(guild, Guild.WoodId, plural: true)), Have = wood, Units = 1 });
            foreach (int lot in FletchLots)
            {
                int planks = lot;
                g.Can(Loc.T($"{planks * Crafting.CraftArrowsPerWood} con {planks} {(planks == 1 ? "tablón" : "tablones")}", $"{planks * Crafting.CraftArrowsPerWood} from {planks} {(planks == 1 ? "plank" : "planks")}"), () =>
                {
                    int done = guild.FletchStock(id, planks);
                    if (done <= 0) return;
                    string line = Loc.T($"Fabricaste {done} con {planks} {(planks == 1 ? "tablón" : "tablones")}", $"Made {done} from {planks} {(planks == 1 ? "plank" : "planks")}");
                    HudKit.Reveal(HudKit.Scene.Bench, GearIcons.OfResource(Guild.WoodId), GearIcons.OfResource(id), $"+{done} {ResourceText.Name(guild, id, plural: true)}", line);
                    GuildSfx.PlayWoodPlace();
                    Log(line, LogTab.Sales);
                    Save();
                }, wood >= planks ? null : planks == FletchLots[0] ? Loc.T("Faltan tablones de roble", "Not enough oak planks") : "", planks == FletchLots[0] ? HudKit.Look.Gold : HudKit.Look.Blue);
            }
            goods.Add(g);
        }
        DrawGoods(page, goods, "");
    }

    // ---- Armour ----

    internal void DrawArmourWork(Rect page)
    {
        int pick = HudKit.Tabs(page.x, page.y, Array.ConvertAll(ArmourJobs, j => DisplayText.Of(j)), Array.IndexOf(ArmourJobs, craftJob), size: 13f);
        if (ArmourJobs[pick] != craftJob) { craftJob = ArmourJobs[pick]; craftMaterial = craftWeight = 0; pickedGood = null; }
        page.yMin += P(38f);

        int level = guild.PlayerMainJobLevel(craftJob);
        var recipes = Guild.ArmourRecipes.Where(r => r.Job == craftJob && r.Weights.Count > 0).ToList();
        var recipe = recipes[craftMaterial = Mathf.Clamp(craftMaterial, 0, recipes.Count - 1)];
        var (min, max) = Guild.ArmourQualityRange(level);
        WorkStrip(ref page, TradeLine(craftJob) + (level > 0 ? Loc.T($" · calidad de {Percent(min)} a {Percent(max)}", $" · quality {Percent(min)} to {Percent(max)}") : ""));

        int mat = HudKit.Tabs(page.x, page.y, recipes.Select(r => $"{Capital(ResourceText.UnitName(guild, r.MainMaterial, plural: true))} · {DisplayText.Of(r.Rarity)}").ToArray(), craftMaterial, size: 12.5f);
        if (mat != craftMaterial) { craftMaterial = mat; pickedGood = null; }
        if (recipe.Weights.Count > 1)
        {
            var names = recipe.Weights.Select(w => w == Armour.Mail ? Loc.T("Malla", "Mail") : Loc.T("Placas", "Plate")).ToArray();
            craftWeight = HudKit.Tabs(page.xMax - names.Sum(n => HudKit.Measure(n, 12.5f).x + P(34f)), page.y, names, Mathf.Clamp(craftWeight, 0, names.Length - 1), size: 12.5f);
        }
        page.yMin += P(36f);
        var weight = recipe.Weights[craftWeight = Mathf.Clamp(craftWeight, 0, recipe.Weights.Count - 1)];

        // A tailor also sews the dress: a Chest in one with its skirt, of the Chest's and the Legs' cloth.
        var rows = ArmouryTuning.BuyOrder.Select(sl => (slot: sl, style: 0)).ToList();
        if (weight == Armour.Cloth) rows.Insert(1, (GearSlot.Chest, GearTuning.DressStyle));
        var goods = new List<Good>();
        foreach (var (slot, style) in rows)
        {
            var sample = GearItem.OfArmour(slot, weight, recipe.Rarity, ArmouryTuning.CrownSeed, style: style);
            float worst = min / sample.Quality, best = max / sample.Quality;
            string blocker = TranslateCraftBlocker(guild.ArmourCraftBlocker(recipe, weight, slot, WorkFromStock, style));
            var g = new Good
            {
                Id = $"pieza{slot}{style}", Icon = GearIcons.Of(sample), Name = GearText.Name(sample), Rarity = GearText.RarityColor(sample),
                Kind = $"{GearText.SlotName(slot)}{(sample.IsDress ? Loc.T(" y piernas", " & legs") : "")}\n{DisplayText.Of(recipe.Rarity)}",
                Foot = GearText.SlotName(slot), Corner = blocker == null ? Loc.T("listo", "ready") : null,
                Text = Loc.T($"Defensa física: {sample.PhysicalDefence * worst:0.0} a {sample.PhysicalDefence * best:0.0}\nDefensa mágica: {sample.MagicalDefence * worst:0.0} a {sample.MagicalDefence * best:0.0}\nA mano, lo bien que trabajes decide la calidad.",
                    $"Physical defence: {sample.PhysicalDefence * worst:0.0} to {sample.PhysicalDefence * best:0.0}\nMagical defence: {sample.MagicalDefence * worst:0.0} to {sample.MagicalDefence * best:0.0}\nBy hand, how well you work sets the quality."),
            };
            foreach (var (id, units) in recipe.Inputs(slot, style)) g.Needs.Add(NeedOf(id, units));
            goods.Add(g.Can(ByHand, () => CraftingMinigameHud.Open(ArmourGame(recipe, level), $"{DisplayText.Of(recipe.Job)} · {GearText.Name(sample)}", done => MakeArmourPiece(recipe, weight, slot, style, done), GearIcons.Of(sample)), blocker, HudKit.Look.Gold)
                .Can(Quickly, () => MakeArmourPiece(recipe, weight, slot, style, null), blocker == null ? null : ""));
        }
        DrawGoods(page, goods, "");
    }

    ICraftingMinigame ArmourGame(ArmourRecipe recipe, int level) => recipe.Job switch
    {
        MainJob.Blacksmith => new BlacksmithRingSession(recipe.Rarity, level, guild.HasLicense(GuildLicense.RoyalForge), rng.Next()),
        MainJob.Tanner => new TannerCutSession(level, recipe.Rarity, rng.Next()),
        _ => new TailorSeamSession(level, recipe.Rarity, rng.Next()),
    };

    // by: the game played, or null when made quickly (its quality is then rolled, as an NPC's).
    // The shops and the NPCs use the guild's materials too: they can be gone when the minigame ends.
    internal static string WorkBlocked => Loc.T("No se pudo terminar: ya no están los materiales o no hay lugar. No gastaste nada.", "It could not be finished: the materials are gone or there is no room. Nothing was spent.");

    void MakeArmourPiece(ArmourRecipe recipe, Armour weight, GearSlot slot, int style, ICraftingMinigame by)
    {
        int before = guild.PlayerMainJobLevel(recipe.Job);
        if (guild.CraftArmour(recipe, weight, slot, WorkFromStock, rng, style, by?.NormalizedScore) is not GearItem made) { HudKit.Toast(WorkBlocked, good: false); return; }
        string where = WorkFromStock ? Loc.T("Queda en el almacén", "It goes to storage") : Loc.T("Va a tu mochila", "It goes to your bag");
        HudKit.Reveal(by == null ? recipe.Job == MainJob.Blacksmith ? HudKit.Scene.Anvil : HudKit.Scene.Bench : HudKit.Scene.Magic, by == null ? GearIcons.OfResource(recipe.MainMaterial) : null, GearIcons.Of(made), GearText.Name(made),
            $"{(by == null ? "" : QualityWord(by.Quality) + " · ")}{Loc.T("calidad", "quality")} {Percent(made.Quality)} · {ShortDefence(made)}\n{where}", GearText.RarityColor(made), by == null ? 0 : CraftingMinigameHud.StarsOf(by.Quality));
        GuildSfx.PlayGachaChime(made.Rarity);
        Log(Loc.T($"Fabricaste {GearText.ArmourPhrase(made)} de calidad {Percent(made.Quality)}", $"Crafted {GearText.ArmourPhrase(made)} ({Percent(made.Quality)} quality)"), LogTab.Sales);
        TellTradeLevel(recipe.Job, before);
        Save();
    }

    static string TranslateCraftBlocker(string blocker)
    {
        if (!Loc.IsEnglish || string.IsNullOrEmpty(blocker)) return blocker;
        if (blocker == "No se puede fabricar") return "Cannot be crafted";
        if (blocker == "Falta el oficio") return "Trade not learned";
        if (blocker == "Faltan materiales") return "Missing materials";
        if (blocker == "Almacén de armaduras lleno") return "Armoury storage full";
        if (blocker == "Mochila llena") return "Backpack full";
        if (blocker.StartsWith("Requiere ")) return blocker.Replace("Requiere ", "Requires ").Replace("nivel ", "Lv. ");
        return blocker;
    }

    static string Percent(float quality) => $"{Mathf.RoundToInt(quality * 100f)} %";

    // ---- Potions and the purifier seal ----

    const int SealBrewCost = 15; // copper of the coffers: salts and wax for one seal

    internal void DrawAlchemy(Rect page)
    {
        WorkStrip(ref page, TradeLine(MainJob.Alchemist));
        int level = guild.PlayerMainJobLevel(MainJob.Alchemist);
        string bonus = Loc.T("A mano y muy bien hecha, salen dos.", "By hand and very well made, you get two.");
        var goods = new List<Good>();
        foreach (var r in Guild.AlchemistRecipes)
        {
            var recipe = r;
            string blocker = LocalizedPotionBlocker(recipe, WorkFromStock);
            var g = ResourceGood("pocion", new Resource { Id = recipe.ProductId, Rarity = narrative?.FindResource(recipe.ProductId)?.Rarity ?? Rarity.Common }, making: true);
            g.Foot = Loc.T($"tienes {guild.PlayerGear.CountResource(recipe.ProductId)}", $"you have {guild.PlayerGear.CountResource(recipe.ProductId)}");
            g.Corner = blocker == null ? Loc.T("listo", "ready") : null;
            g.Text += "\n" + bonus;
            foreach (var (id, units) in recipe.Inputs) g.Needs.Add(NeedOf(id, units));
            goods.Add(g.Can(ByHand, () => CraftingMinigameHud.Open(new AlchemistCauldronSession(level, 1, rng.Next()), $"{DisplayText.Of(MainJob.Alchemist)} · {g.Name}", done => Brew(recipe, (AlchemistCauldronSession)done)), blocker, HudKit.Look.Gold)
                .Can(Quickly, () => Brew(recipe, null), blocker == null ? null : ""));
        }
        var seal = ResourceGood("sello", new Resource { Id = CoreRules.PurifierSealId, Rarity = narrative?.FindResource(CoreRules.PurifierSealId)?.Rarity ?? Rarity.Common }, making: true);
        seal.Foot = Currency.Format(SealBrewCost);
        seal.Text += "\n" + bonus;
        goods.Add(seal.Can(ByHand, () => CraftingMinigameHud.Open(new AlchemistCauldronSession(level, 1, rng.Next()), $"{DisplayText.Of(MainJob.Alchemist)} · {seal.Name}", done =>
        {
            int made = guild.PayIntoPack(SealBrewCost, CoreRules.PurifierSealId, 1 + ((AlchemistCauldronSession)done).BonusUnits), before = guild.PlayerMainJobLevel(MainJob.Alchemist);
            if (made <= 0) { HudKit.Toast(WorkBlocked, good: false); return; }
            guild.GainPlayerMainJobExperience(MainJob.Alchemist, 20);
            RevealBrew(CoreRules.PurifierSealId, made, done);
            TellTradeLevel(MainJob.Alchemist, before);
            Save();
        }), level <= 0 ? Loc.T("Falta el oficio", "Trade not learned") : guild.PlayerGear.RoomFor(CoreRules.PurifierSealId) <= 0 ? BagFullLine : guild.Copper < SealBrewCost ? Loc.T("No alcanza la caja", "The coffers fall short") : null, HudKit.Look.Gold));
        DrawGoods(page, goods, "");
    }

    void Brew(CraftRecipe recipe, AlchemistCauldronSession by)
    {
        int before = guild.PlayerMainJobLevel(MainJob.Alchemist), extra = by != null && guild.PlayerGear.RoomFor(recipe.ProductId) > 1 ? by.BonusUnits : 0;
        if (!guild.BrewPotion(recipe, WorkFromStock, extra)) { HudKit.Toast(WorkBlocked, good: false); return; }
        RevealBrew(recipe.ProductId, 1 + extra, by, recipe.Inputs[0].resourceId);
        Log(Loc.T($"Preparaste {1 + extra} {ResourceText.Name(guild, recipe.ProductId, plural: extra > 0)}", $"Brewed {1 + extra} {ResourceText.Name(guild, recipe.ProductId, plural: extra > 0)}"), LogTab.Sales, guild.PlayerAdventurer);
        playerFigure?.Gesture();
        TellTradeLevel(MainJob.Alchemist, before);
        Save();
    }

    void RevealBrew(string id, int made, ICraftingMinigame by, string from = null)
    {
        HudKit.Reveal(by == null ? HudKit.Scene.Cauldron : HudKit.Scene.Magic, by == null ? GearIcons.OfResource(from) : null, GearIcons.OfResource(id), $"+{made} {ResourceText.Name(guild, id, plural: made != 1)}",
            by == null ? "" : QualityWord(by.Quality), new Color(0.55f, 0.90f, 1f), by == null ? 0 : CraftingMinigameHud.StarsOf(by.Quality));
        GuildSfx.PlayGachaChime(made > 1 ? Rarity.Rare : Rarity.Common);
    }

    string LocalizedPotionBlocker(CraftRecipe recipe, bool guildStock)
    {
        if (!Loc.IsEnglish) return guild.PotionBrewBlocker(recipe, guildStock);
        if (guild.PotionBrewBlocker(recipe, guildStock) == null) return null;
        if (guild.PlayerMainJobLevel(MainJob.Alchemist) <= 0) return "Trade not learned";
        return recipe.Inputs.Any(i => guild.MaterialAtHand(i.resourceId, guildStock) < i.units) ? "Missing materials" : BagFullLine;
    }
}
