using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The inventory's "Oficios" page (author, 2026-12-07): the main jobs on the left and the gathering jobs on the right, each with
// its level, its experience bar and what its level gives now.
public partial class GuildBootstrap
{
    static string JobNotPractised => Loc.T("Todavía no gana experiencia ni da un beneficio", "Earns no experience and gives no benefit yet");
    static string JobBenefitPending => Loc.T("Sube con el uso; todavía no da un beneficio", "Levels with use; gives no benefit yet");

    void DrawJobsPage(Rect page)
    {
        float gap = HudKit.Px(26f), w = (page.width - gap) * 0.5f;
        float y = HudKit.Heading(page.x, page.y, w, Loc.T("Oficios principales", "Crafts"));
        float h = (page.yMax - y) / ShowcaseTuning.MainJobCount;
        for (int i = 0; i < ShowcaseTuning.MainJobCount; i++)
        {
            var job = (MainJob)i;
            int level = guild.PlayerMainJobLevel(job);
            var (_, current, need) = GatheringRules.ProgressFromExperience(guild.PlayerMainJobExperience(job));
            DrawJobCard(new Rect(page.x, y + i * h, w, h - HudKit.Px(7f)), DisplayText.Of(job), level, level > 0 ? ArmourCraftTuning.RankAt(level) : null, current, need, level >= ShowcaseTuning.MaxMainJobLevel,
                level > 0 ? MainJobBenefit(job, level) : Loc.T("Se aprende con un libro de principiante, en la tienda", "Learned from a beginner's book, at the shop"));
        }
        float x = page.x + w + gap;
        HudKit.Heading(x, page.y, w, Loc.T("Recolección", "Gathering"));
        for (int i = 0; i < GatherTuning.JobCount; i++)
        {
            var job = (GatherJob)i;
            var (level, current, need) = GatheringRules.ProgressFromExperience(guild.ActivePlayerJobExperience(job));
            DrawJobCard(new Rect(x, y + i * h, w, h - HudKit.Px(7f)), DisplayText.Of(job), level, null, current, need, level >= GatherTuning.MaxLevel, GatherJobBenefit(job, level));
        }
    }

    // The level in big letters, the name with its rank, what it gives, and how far the next level is. Level 0: not learned.
    static void DrawJobCard(Rect r, string name, int level, string rank, int current, int need, bool top, string gives)
    {
        bool known = level > 0;
        HudKit.Card(r, back: known ? (Color?)null : new Color(0.10f, 0.16f, 0.32f, 0.35f));
        HudKit.Fill(new Rect(r.x, r.y, HudKit.Px(3f), r.height), known ? HudKit.Good : HudKit.Dim);
        HudKit.Text(new Rect(r.x + HudKit.Px(8f), r.y, HudKit.Px(48f), r.height), known ? level.ToString() : "—", 24f, known ? HudKit.Pale : HudKit.Dim, big: true, anchor: TextAnchor.MiddleCenter);
        float x = r.x + HudKit.Px(66f), right = HudKit.Px(120f), half = r.height * 0.5f;
        HudKit.Fit(new Rect(x, r.y + HudKit.Px(3f), r.xMax - right - x, half), rank != null ? $"{name}  <size={HudKit.Style(12.5f).fontSize}>{rank}</size>" : name, 16f, known ? HudKit.White : HudKit.Dim, big: true);
        HudKit.Fit(new Rect(x, r.y + half, r.xMax - x - HudKit.Px(8f), half - HudKit.Px(3f)), gives, 12f, HudKit.Dim);
        if (known) HudKit.Text(new Rect(r.xMax - right, r.y + HudKit.Px(3f), right - HudKit.Px(12f), half), top ? Loc.T("al máximo", "maxed") : $"{current} / {need} exp", 13f, HudKit.White, anchor: TextAnchor.MiddleRight);
        HudKit.Tip(r, rank != null ? $"{name} · {rank}" : name, gives);
    }

    // Armour jobs: the best rarity and the quality range now, and the next rank's rarity. Cook and alchemist: more margin by hand. Appraiser: precision. The rest give nothing by level yet.
    string MainJobBenefit(MainJob job, int level)
    {
        switch (job)
        {
            case MainJob.Cook: return Loc.T("Cuanto más nivel, más margen con el fuego · una obra maestra da dos porciones", "The higher the level, the more room for error at the fire · a masterwork serves two");
            case MainJob.Alchemist: return Loc.T("Cuanto más nivel, más margen con el caldero · a mano y muy bien hecha, salen dos", "The higher the level, the more room for error at the cauldron · very well made by hand, you get two");
            case MainJob.Appraiser:
                string precision = $"{AppraisalRules.EffectivePrecision(level, guild.BuiltCount(Building.AppraisalCrystal)) * 100f:0} %";
                return Loc.T($"Tasas gratis con la lupa · precisión hasta {precision}", $"Free appraisals with the lens · up to {precision} precise");
        }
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
        if (job == GatherJob.Woodcutter)
            return Loc.T($"Talar un árbol: {FellingRules.FellSeconds(level):0.#} s", $"Felling a tree: {FellingRules.FellSeconds(level):0.#} s");
        if (job != GatherJob.Miner) return JobNotPractised; // only mining and felling teach the Boss's own hands
        return Loc.IsEnglish
            ? $"Mine {GatheringRules.MineSeconds(level):0.#} s · +{GatheringRules.OreChanceBonus(level) * 100f:0.#}% ore · +{GatheringRules.ExtraOreChance(level) * 100f:0.#}% extra drop"
            : $"Minado {GatheringRules.MineSeconds(level):0.#} s · +{GatheringRules.OreChanceBonus(level) * 100f:0.#} % mena · +{GatheringRules.ExtraOreChance(level) * 100f:0.#} % unidad extra";
    }
}
