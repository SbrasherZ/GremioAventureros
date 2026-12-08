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
            if (!CraftChoice(known > 0 ? $"{DisplayText.Of(job)} · nivel {known}" : $"{DisplayText.Of(job)} · sin aprender", job == craftJob, btnH)) continue;
            craftJob = job;
            craftMaterial = craftWeight = 0;
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(gap);

        int level = guild.PlayerMainJobLevel(craftJob);
        var recipes = Guild.ArmourRecipes.Where(r => r.Job == craftJob && r.Weights.Count > 0).ToList();
        if (recipes.Count == 0)
        {
            UiTheme.Note($"{DisplayText.Of(craftJob)}: todavía no hay recetas de armadura.", pauseBodyStyle);
            return;
        }
        var recipe = recipes[craftMaterial = Mathf.Clamp(craftMaterial, 0, recipes.Count - 1)];
        var weight = recipe.Weights[craftWeight = Mathf.Clamp(craftWeight, 0, recipe.Weights.Count - 1)];
        bool guildStock = craftWithGuildStock && BossRole;

        GUILayout.BeginHorizontal();
        for (int i = 0; i < recipes.Count; i++)
            if (CraftChoice($"{Capital(guild.Story?.FindResource(recipes[i].MainMaterial)?.Units ?? recipes[i].MainMaterial)} · {DisplayText.Of(recipes[i].Rarity)}", i == craftMaterial, btnH))
                craftMaterial = i;
        GUILayout.EndHorizontal();

        if (recipe.Weights.Count > 1 || BossRole)
        {
            GUILayout.Space(gap);
            GUILayout.BeginHorizontal();
            if (recipe.Weights.Count > 1)
                for (int i = 0; i < recipe.Weights.Count; i++)
                    if (CraftChoice(recipe.Weights[i] == Armour.Mail ? "Malla" : "Placas", i == craftWeight, btnH)) craftWeight = i;
            if (BossRole)
            {
                if (CraftChoice("Con tu mochila", !guildStock, btnH)) craftWithGuildStock = false;
                if (CraftChoice("Con el almacén", guildStock, btnH)) craftWithGuildStock = true;
            }
            GUILayout.EndHorizontal();
        }

        var (min, max) = Guild.ArmourQualityRange(level);
        if (level <= 0)
            UiTheme.Note($"Para fabricar hace falta el Libro de {DisplayText.Of(craftJob)} Principiante (Mostrador de Tienda, Libros de trabajo).", pauseBodyStyle, UiTheme.Tone.Risk);
        else
            UiTheme.Note($"Calidad a tu nivel: {Percent(min)} a {Percent(max)} (la de la Corona es {Percent(ArmouryTuning.QualityMin)}). "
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
            GUILayout.Label($"{GearText.SlotName(slot)}{(sample.IsDress ? " y piernas" : "")} · {GearText.Name(sample)}", pauseHeadingStyle);
            GUI.contentColor = Color.white;
            UiTheme.Note(string.Join(" · ", needs.Select(n => NeedText(n.resourceId, n.units, guildStock))), pauseBodyStyle, lacks ? UiTheme.Tone.Risk : UiTheme.Tone.Dim);
            GUILayout.EndVertical();
            GUILayout.BeginVertical(GUILayout.Width(Mathf.Round(CraftDefenceWidth * s)));
            UiTheme.Cell($"Física {sample.PhysicalDefence * worst:0.0} a {sample.PhysicalDefence * best:0.0}", pauseBodyStyle);
            UiTheme.Note($"Mágica {sample.MagicalDefence * worst:0.0} a {sample.MagicalDefence * best:0.0}", pauseBodyStyle);
            GUILayout.EndVertical();
            GUILayout.BeginVertical(GUILayout.Width(Mathf.Round(CraftButtonWidth * s)));
            bool prevEnabled = GUI.enabled;
            GUI.enabled = blocker == null;
            if (UiTheme.FitButton("Fabricar", blocker == null ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(CraftButtonWidth * s), btnH)
                && guild.CraftArmour(recipe, weight, slot, guildStock, rng, style) is GearItem made)
            {
                craftResult = made;
                Log($"Fabricaste {GearText.ArmourPhrase(made)} de calidad {Percent(made.Quality)}", LogTab.Sales);
                int now = guild.PlayerMainJobLevel(craftJob);
                if (now > level) Log($"Tu oficio de {DisplayText.Of(craftJob)} subió a nivel {now}", LogTab.Adventures);
                Save();
            }
            GUI.enabled = prevEnabled;
            if (blocker != null && level > 0 && !lacks) UiTheme.Note(blocker, pauseBodyStyle, UiTheme.Tone.Risk, TextAnchor.UpperCenter);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();

        if (craftResult == null) return;
        GUI.contentColor = GearText.RarityColor(craftResult);
        GUILayout.Label($"Hiciste: {GearText.Name(craftResult)} · calidad {Percent(craftResult.Quality)}", pauseHeadingStyle);
        GUI.contentColor = Color.white;
        UiTheme.Note($"{ShortDefence(craftResult)} · vale ≈{Currency.Format(Guild.ArmourValue(craftResult))} · {GearText.MakerLine(craftResult)}", pauseBodyStyle, UiTheme.Tone.Good);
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
        var r = guild.Story?.FindResource(resourceId);
        string name = r == null ? resourceId : units == 1 ? r.Unit : r.Units;
        return $"{units} {name} (hay {guild.MaterialAtHand(resourceId, guildStock)})";
    }

    static string Percent(float quality) => $"{Mathf.RoundToInt(quality * 100f)} %";
}
