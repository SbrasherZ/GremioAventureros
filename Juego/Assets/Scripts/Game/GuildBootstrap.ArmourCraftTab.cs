using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The storeroom's «Armaduras» tab: the workbench where the player makes armour (rules in ArmourCrafting.cs).
public partial class GuildBootstrap
{
    const float CraftButtonWidth = 112f, CraftDefenceWidth = 150f;
    static readonly MainJob[] ArmourJobs = { MainJob.Blacksmith, MainJob.Tanner, MainJob.Tailor };

    MainJob craftJob = MainJob.Blacksmith;
    int craftMaterial, craftWeight; // within the job's recipes and the recipe's weights
    bool craftWithGuildStock;
    GearItem craftResult;
    Vector2 craftScroll;

    void DrawStorageArmourTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float gap = Mathf.Round(4f * s);
        GUILayout.BeginHorizontal();
        foreach (var job in ArmourJobs)
        {
            int known = guild.PlayerMainJobLevel(job);
            string tabLabel = known > 0
                ? Loc.IsEnglish ? $"{DisplayText.Of(job)} · Lv. {known}" : $"{DisplayText.Of(job)} · nivel {known}"
                : $"{DisplayText.Of(job)} · {Loc.T("sin aprender", "unlearned")}";
            if (!CraftChoice(tabLabel, job == craftJob, btnH)) continue;
            craftJob = job;
            craftMaterial = craftWeight = 0;
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(gap);

        int level = guild.PlayerMainJobLevel(craftJob);
        var recipes = Guild.ArmourRecipes.Where(r => r.Job == craftJob && r.Weights.Count > 0).ToList();
        if (recipes.Count == 0)
        {
            UiTheme.Note(Loc.IsEnglish ? $"{DisplayText.Of(craftJob)}: no armour recipes yet." : $"{DisplayText.Of(craftJob)}: todavía no hay recetas de armadura.", pauseBodyStyle);
            return;
        }
        var recipe = recipes[craftMaterial = Mathf.Clamp(craftMaterial, 0, recipes.Count - 1)];
        var weight = recipe.Weights[craftWeight = Mathf.Clamp(craftWeight, 0, recipe.Weights.Count - 1)];
        bool guildStock = craftWithGuildStock && BossRole;

        GUILayout.BeginHorizontal();
        for (int i = 0; i < recipes.Count; i++)
        {
            string matName = Capital(ResourceText.UnitName(guild, recipes[i].MainMaterial, plural: true));
            if (CraftChoice($"{matName} · {DisplayText.Of(recipes[i].Rarity)}", i == craftMaterial, btnH))
                craftMaterial = i;
        }
        foreach (var lockedRarity in new[] { Rarity.Epic, Rarity.Legendary, Rarity.Mythic })
        {
            GUI.enabled = false;
            UiTheme.FitButton($"{DisplayText.Of(lockedRarity)} ({Loc.T("En desarrollo", "In development")})", UiTheme.ButtonOff, btnH);
        }
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        if (recipe.Weights.Count > 1 || BossRole)
        {
            GUILayout.Space(gap);
            GUILayout.BeginHorizontal();
            if (recipe.Weights.Count > 1)
                for (int i = 0; i < recipe.Weights.Count; i++)
                    if (CraftChoice(recipe.Weights[i] == Armour.Mail ? Loc.T("Malla", "Mail") : Loc.T("Placas", "Plate"), i == craftWeight, btnH)) craftWeight = i;
            if (BossRole)
            {
                if (CraftChoice(Loc.T("Con tu mochila", "From backpack"), !guildStock, btnH)) craftWithGuildStock = false;
                if (CraftChoice(Loc.T("Con el almacén", "From storeroom"), guildStock, btnH)) craftWithGuildStock = true;
            }
            GUILayout.EndHorizontal();
        }

        var (min, max) = Guild.ArmourQualityRange(level);
        if (level <= 0)
            UiTheme.Note(Loc.IsEnglish
                ? $"Requires the Apprentice {DisplayText.Of(craftJob)} Manual (Supply Counter → Trade Manuals)."
                : $"Para fabricar hace falta el Libro de {DisplayText.Of(craftJob)} Principiante (tienda del mostrador, Libros de trabajo).", pauseBodyStyle, UiTheme.Tone.Risk);
        else
            UiTheme.Note(Loc.IsEnglish
                ? $"Quality at your level: {Percent(min)} to {Percent(max)} (Crown stock is {Percent(ArmouryTuning.QualityMin)}). "
                  + (guildStock ? "Piece goes to the guild armoury." : "Piece goes to your backpack.")
                : $"Calidad a tu nivel: {Percent(min)} a {Percent(max)} (la de la Corona es {Percent(ArmouryTuning.QualityMin)}). "
                  + (guildStock ? "La pieza queda en el almacén de armaduras." : "La pieza va a tu mochila."), pauseBodyStyle);

        craftScroll = GUILayout.BeginScrollView(craftScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        // A tailor also sews the dress: a Chest in one with its skirt, of the Chest's and the Legs' cloth.
        var rows = ArmouryTuning.BuyOrder.Select(sl => (slot: sl, style: 0)).ToList();
        if (weight == Armour.Cloth) rows.Insert(1, (GearSlot.Chest, GearTuning.DressStyle));
        foreach (var (slot, style) in rows)
        {
            var sample = GearItem.OfArmour(slot, weight, recipe.Rarity, ArmouryTuning.CrownSeed, style: style);
            float worst = min / sample.Quality, best = max / sample.Quality;
            string blocker = guild.ArmourCraftBlocker(recipe, weight, slot, guildStock, style);
            var needs = recipe.Inputs(slot, style);
            bool lacks = needs.Any(n => guild.MaterialAtHand(n.resourceId, guildStock) < n.units);

            GUILayout.Space(gap);
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUI.contentColor = GearText.RarityColor(sample);
            GUILayout.Label($"{GearText.SlotName(slot)}{(sample.IsDress ? Loc.T(" y piernas", " & legs") : "")} · {GearText.Name(sample)}", pauseHeadingStyle);
            GUI.contentColor = Color.white;
            UiTheme.Note(string.Join(" · ", needs.Select(n => NeedText(n.resourceId, n.units, guildStock))), pauseBodyStyle, lacks ? UiTheme.Tone.Risk : UiTheme.Tone.Dim);
            GUILayout.EndVertical();
            GUILayout.BeginVertical(GUILayout.Width(Mathf.Round(CraftDefenceWidth * s)));
            UiTheme.Cell(Loc.IsEnglish ? $"Phys. {sample.PhysicalDefence * worst:0.0}–{sample.PhysicalDefence * best:0.0}" : $"Física {sample.PhysicalDefence * worst:0.0} a {sample.PhysicalDefence * best:0.0}", pauseBodyStyle);
            UiTheme.Note(Loc.IsEnglish ? $"Mag. {sample.MagicalDefence * worst:0.0}–{sample.MagicalDefence * best:0.0}" : $"Mágica {sample.MagicalDefence * worst:0.0} a {sample.MagicalDefence * best:0.0}", pauseBodyStyle);
            GUILayout.EndVertical();
            GUILayout.BeginVertical(GUILayout.Width(Mathf.Round(CraftButtonWidth * s)));
            bool prevEnabled = GUI.enabled;
            GUI.enabled = blocker == null;
            if (UiTheme.FitButton(Loc.T("Fabricar", "Craft"), blocker == null ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(CraftButtonWidth * s), btnH)
                && guild.CraftArmour(recipe, weight, slot, guildStock, rng, style) is GearItem made)
            {
                craftResult = made;
                Log(Loc.IsEnglish ? $"Crafted {GearText.ArmourPhrase(made)} ({Percent(made.Quality)} quality)" : $"Fabricaste {GearText.ArmourPhrase(made)} de calidad {Percent(made.Quality)}", LogTab.Sales);
                int now = guild.PlayerMainJobLevel(craftJob);
                if (now > level) Log(Loc.IsEnglish ? $"{DisplayText.Of(craftJob)} reached level {now}" : $"Tu oficio de {DisplayText.Of(craftJob)} subió a nivel {now}", LogTab.Adventures);
                Save();
            }
            GUI.enabled = prevEnabled;
            if (blocker != null && level > 0 && !lacks) UiTheme.Note(TranslateCraftBlocker(blocker), pauseBodyStyle, UiTheme.Tone.Risk, TextAnchor.UpperCenter);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();

        if (craftResult == null) return;
        GUI.contentColor = GearText.RarityColor(craftResult);
        GUILayout.Label(Loc.IsEnglish ? $"Crafted: {GearText.Name(craftResult)} · {Percent(craftResult.Quality)} quality" : $"Hiciste: {GearText.Name(craftResult)} · calidad {Percent(craftResult.Quality)}", pauseHeadingStyle);
        GUI.contentColor = Color.white;
        UiTheme.Note(Loc.IsEnglish
            ? $"{ShortDefence(craftResult)} · worth ~{Currency.Format(Guild.ArmourValue(craftResult))} · {GearText.MakerLine(craftResult)}"
            : $"{ShortDefence(craftResult)} · vale ≈{Currency.Format(Guild.ArmourValue(craftResult))} · {GearText.MakerLine(craftResult)}", pauseBodyStyle, UiTheme.Tone.Good);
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

    // One of a row of choices, lit when it is the current one.
    static bool CraftChoice(string text, bool chosen, float height)
    {
        GUI.contentColor = chosen ? UiTheme.AccentColor : Color.white;
        bool clicked = UiTheme.FitButton(text, UiTheme.Button, height);
        GUI.contentColor = Color.white;
        return clicked;
    }

    string NeedText(string resourceId, int units, bool guildStock)
    {
        string name = ResourceText.UnitName(guild, resourceId, units != 1);
        return Loc.IsEnglish
            ? $"{units} {name} ({guild.MaterialAtHand(resourceId, guildStock)} held)"
            : $"{units} {name} (hay {guild.MaterialAtHand(resourceId, guildStock)})";
    }

    static string Percent(float quality) => $"{Mathf.RoundToInt(quality * 100f)} %";
}
