using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The inventory's "Oficios" page (author, 2026-12-07): the main jobs on the left and the gathering jobs on the right, each with
// its level, its experience bar and what its level gives now.
public partial class GuildBootstrap
{
    const float InventoryJobsColumnGap = 18f;
    const float InventoryJobsRankWidth = 92f;
    const float InventoryJobsUnlearnedAlpha = 0.45f;
    static string JobBenefitPending => Loc.T("Sube con el uso · beneficio por definir", "Levels through use · bonus in development");
    GUIStyle jobNoteStyle, jobNoteSource; // the dim note, left-aligned under the job's name (the shared one is centred); remade with it
    GUIStyle JobNoteStyle => jobNoteSource == inventoryDimNoteStyle ? jobNoteStyle
        : jobNoteStyle = new GUIStyle(jobNoteSource = inventoryDimNoteStyle) { alignment = TextAnchor.MiddleLeft };

    void DrawInventoryJobsPage(Rect rect)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(InventoryStatsPadH * s);
        float headerH = Mathf.Round(InventorySectionHeaderHeight * s);
        float gap = Mathf.Round(InventorySmallGap * s);
        float colGap = Mathf.Round(InventoryJobsColumnGap * s);

        GUI.Box(rect, GUIContent.none, UiTheme.Window);
        float x = rect.x + pad, y = rect.y + pad, w = Mathf.Max(0f, rect.width - pad * 2f);
        float colW = Mathf.Max(0f, (w - colGap) * 0.5f);
        float top = y + headerH + gap;
        int rows = Mathf.Max(ShowcaseTuning.MainJobCount, GatherTuning.JobCount);
        // a row is the name line and the benefit line; shrunk to fit a short window
        float rowH = Mathf.Min(Mathf.Round((InventoryJobRowHeight + InventoryInfoRowHeight + InventoryJobRowGap * 3f) * s),
            Mathf.Floor((rect.yMax - pad - top) / rows));

        GUI.Label(new Rect(x, y, colW, headerH), Loc.T("Oficios principales", "Crafting trades"), inventoryBoxHeadingStyle);
        for (int i = 0; i < ShowcaseTuning.MainJobCount; i++)
            DrawMainJobRow(new Rect(x, top + i * rowH, colW, rowH), (MainJob)i);

        float x2 = x + colW + colGap;
        GUI.Label(new Rect(x2, y, colW, headerH), Loc.T("Oficios secundarios", "Gathering skills"), inventoryBoxHeadingStyle);
        for (int i = 0; i < GatherTuning.JobCount; i++)
            DrawGatherJobRow(new Rect(x2, top + i * rowH, colW, rowH), (GatherJob)i);
    }

    // Name, level, rank and bar on the first line; what the level gives on the second. Unlearned: dimmed, and where to learn it.
    void DrawMainJobRow(Rect row, MainJob job)
    {
        int level = guild.PlayerMainJobLevel(job);
        if (level <= 0)
        {
            var prev = GUI.color;
            GUI.color = new Color(prev.r, prev.g, prev.b, prev.a * InventoryJobsUnlearnedAlpha);
            JobLines(row, out var top, out var note);
            GUI.Label(top, DisplayText.Of(job), inventoryStatLeftStyle);
            GUI.Label(note, Loc.T("Sin aprender · libro de principiante en el Mostrador", "Unlearned · buy manual at the Supply Counter"), JobNoteStyle);
            GUI.color = prev;
            return;
        }
        var (_, current, need) = GatheringRules.ProgressFromExperience(guild.PlayerMainJobExperience(job));
        DrawJobRow(row, DisplayText.Of(job), level, ArmourCraftTuning.RankAt(level), current, need, level >= ShowcaseTuning.MaxMainJobLevel, MainJobBenefit(job, level));
    }

    void DrawGatherJobRow(Rect row, GatherJob job)
    {
        var (level, current, need) = GatheringRules.ProgressFromExperience(guild.ActivePlayerJobExperience(job));
        DrawJobRow(row, DisplayText.Of(job), level, null, current, need, level >= GatherTuning.MaxLevel, GatherJobBenefit(job, level));
    }

    void DrawJobRow(Rect row, string name, int level, string rank, int current, int need, bool atCap, string benefit)
    {
        float s = UiTheme.Scale;
        float gap = Mathf.Round(InventorySmallGap * s);
        float nameW = Mathf.Round(InventoryJobNameWidth * s), levelW = Mathf.Round(InventoryJobLevelWidth * s);
        float rankW = rank != null ? Mathf.Round(InventoryJobsRankWidth * s) : 0f;
        JobLines(row, out var top, out var note);
        GUI.Label(new Rect(top.x, top.y, nameW, top.height), name, inventoryStatLeftStyle);
        GUI.Label(new Rect(top.x + nameW, top.y, levelW, top.height), Loc.IsEnglish ? $"Lv. {level}" : $"Nv. {level}", inventoryStatRightStyle);
        float bx = top.x + nameW + levelW + gap;
        if (rank != null) GUI.Label(new Rect(bx, top.y, rankW, top.height), rank, inventoryStatLeftStyle);
        bx += rankW;
        float barH = Mathf.Min(top.height, Mathf.Round(InventoryJobBarHeight * s));
        DrawJobExperienceBar(new Rect(bx, top.y + (top.height - barH) * 0.5f, Mathf.Max(0f, top.xMax - bx), barH), current, need, atCap);
        GUI.Label(note, benefit, JobNoteStyle);
    }

    static void JobLines(Rect row, out Rect top, out Rect note)
    {
        float lineH = Mathf.Floor(row.height * InventoryJobRowHeight / (InventoryJobRowHeight + InventoryInfoRowHeight + InventoryJobRowGap * 3f));
        top = new Rect(row.x, row.y, row.width, lineH);
        note = new Rect(row.x, row.y + lineH, row.width, Mathf.Max(0f, row.height - lineH - Mathf.Round(InventoryJobRowGap * 2f * UiTheme.Scale)));
    }

    // Armour jobs: the best rarity and the quality range now, and the next rank's rarity. The rest give nothing by level yet.
    static string MainJobBenefit(MainJob job, int level)
    {
        if (!Guild.ArmourRecipes.Any(r => r.Job == job)) return JobBenefitPending;
        var best = ArmourCraftTuning.BestAt(level);
        var (min, max) = Guild.ArmourQualityRange(level);
        string text = Loc.IsEnglish
            ? $"Up to {DisplayText.Of(best)} · quality {min:0.00}–{max:0.00}"
            : $"Hasta {DisplayText.Of(best)} · calidad {min:0.00}–{max:0.00}";
        if (best < ArmouryTuning.AlphaMaxRarity)
        {
            var next = best + 1;
            text += Loc.IsEnglish
                ? $" · next rank (Lv. {ArmourCraftTuning.LevelFor(next)}): {DisplayText.Of(next)}"
                : $" · {ArmourCraftTuning.RankFor(next)} (nv. {ArmourCraftTuning.LevelFor(next)}): {DisplayText.Of(next)}";
        }
        else
            text += Loc.T(" · Épico+ en desarrollo (Alfa)", " · Epic+ in development (Alpha)");
        return text;
    }

    static string GatherJobBenefit(GatherJob job, int level)
    {
        if (job != GatherJob.Miner) return JobBenefitPending;
        return Loc.IsEnglish
            ? $"Mine {GatheringRules.MineSeconds(level):0.#} s · +{GatheringRules.OreChanceBonus(level) * 100f:0.#}% ore · +{GatheringRules.ExtraOreChance(level) * 100f:0.#}% extra drop"
            : $"Minado {GatheringRules.MineSeconds(level):0.#} s · +{GatheringRules.OreChanceBonus(level) * 100f:0.#} % mena · +{GatheringRules.ExtraOreChance(level) * 100f:0.#} % unidad extra";
    }
}
