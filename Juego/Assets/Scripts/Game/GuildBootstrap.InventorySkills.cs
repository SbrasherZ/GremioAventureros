using AdventurersGuild.Core;
using UnityEngine;

// The "Habilidades" page (DECISIONES 2026-11-30; docs/borradores/hud/menu_6): the player's five skills, with the ones still to
// choose, and their passives. A line each; the mouse on one opens everything it does. Choices are final except for "Reasignar",
// free inside the guild during the beta.
public partial class GuildBootstrap
{
    Vector2 passivesScroll;
    float passivesHeight;

    bool PlayerInsideGuild => player && GuildHall.RoomAt(player.transform.position) != null;
    bool CanReassign => ProgressionTuning.FreeReassign && PlayerInsideGuild;

    void DrawSkillsPage(Rect page)
    {
        if (guild.ClassPending)
        {
            HudKit.Text(page, Loc.T("Primero verifica tu clase en el Cristal de vocación", "Choose your class at the Vocation Crystal first"), 17f, HudKit.White, anchor: TextAnchor.MiddleCenter, wrap: true);
            return;
        }
        float gap = HudKit.Px(26f), w = (page.width - gap) * 0.5f;
        DrawSkillList(new Rect(page.x, page.y, w, page.height));
        DrawPassiveList(new Rect(page.x + w + gap, page.y, w, page.height));
    }

    // Title, the figure under it and "Reasignar"; returns the y below.
    float SkillHeading(Rect r, string title, string figure, bool good, string note, bool canReset, out bool reset)
    {
        float btn = HudKit.Px(112f);
        HudKit.Fit(new Rect(r.x, r.y, r.width - btn, HudKit.Px(26f)), title, 20f, HudKit.White, big: true);
        HudKit.Text(new Rect(r.x, r.y + HudKit.Px(26f), r.width, HudKit.Px(19f)), figure, 14f, good ? HudKit.Good : HudKit.Dim);
        HudKit.Tip(new Rect(r.x, r.y, r.width - btn - HudKit.Px(10f), HudKit.Px(45f)), title, note);
        reset = false;
        if (canReset && ProgressionTuning.FreeReassign)
        {
            var b = new Rect(r.xMax - btn, r.y + HudKit.Px(6f), btn, HudKit.Px(30f));
            reset = HudKit.Button(b, Loc.T("Reasignar", "Reset"), HudKit.Look.Dark, CanReassign, size: 13.5f);
            HudKit.Tip(b, null, CanReassign ? Loc.T("Gratis dentro del gremio", "Free in the guild") : Loc.T("Solo dentro del gremio", "Only in the guild"));
        }
        return r.y + HudKit.Px(53f);
    }

    void DrawSkillList(Rect rect)
    {
        int level = guild.PlayerStats.Level, chosen = guild.PlayerSkillPicks.Count, pending = guild.PendingSkillChoices;
        string of = DisplayText.Of(guild.PlayerClass);
        float y = SkillHeading(rect, Loc.T($"Habilidades de {of}", $"{of} skills"), pending > 0 ? Loc.T($"{pending} para elegir", $"{pending} to choose") : NextSkillChoice(level),
            pending > 0, NextSkillChoice(level), chosen > 0, out bool reset);
        if (reset && guild.ReassignSkills()) { Save(); RefreshBossHoloPanel(); }

        var order = SkillChoice.Order(guild.PlayerClass, guild.PlayerSkillPicks);
        float gap = HudKit.Px(8f), h = Mathf.Min(HudKit.Px(84f), (rect.yMax - y - gap * (order.Length - 1)) / order.Length);
        for (int i = 0; i < order.Length; i++, y += h + gap)
        {
            var skill = order[i];
            bool last = i == order.Length - 1, open = !last && i > chosen, now = open && pending > 0;
            bool ready = last ? level >= SkillTuning.UnlockLevels[i] : !open;
            var r = new Rect(rect.x, y, rect.width, h);
            Color edge = now ? HudKit.Gold : ready ? HudKit.Good : HudKit.Dim;
            HudKit.Card(r, back: now ? new Color(1f, 0.78f, 0.24f, 0.17f) : (Color?)null);
            HudKit.Fill(new Rect(r.x, r.y, HudKit.Px(3f), r.height), edge);
            var mark = new Vector2(r.x + HudKit.Px(42f), r.center.y);
            HudKit.Diamond(mark, HudKit.Px(35f), now || ready ? edge : new Color(0.16f, 0.27f, 0.45f));
            HudKit.Text(new Rect(mark.x - HudKit.Px(20f), mark.y - HudKit.Px(15f), HudKit.Px(40f), HudKit.Px(30f)), open ? now ? "+" : "·" : (i + 1).ToString(), 18f, now || ready ? HudKit.Ink : HudKit.Dim, big: true, anchor: TextAnchor.MiddleCenter);

            float side = HudKit.Px(104f), x = r.x + HudKit.Px(82f), w = r.width - HudKit.Px(94f) - side;
            HudKit.Fit(new Rect(x, r.y + h * 0.13f, w, HudKit.Px(26f)), DisplayText.Skill(skill), 17f, ready || now ? HudKit.White : HudKit.Dim, big: true);
            HudKit.Text(new Rect(x, r.y + h * 0.13f + HudKit.Px(26f), w, h * 0.87f - HudKit.Px(28f)), DisplayText.SkillBlurb(skill), 12.5f, HudKit.Dim, anchor: TextAnchor.UpperLeft, wrap: true);
            var right = new Rect(r.xMax - side - HudKit.Px(12f), r.center.y - HudKit.Px(17f), side, HudKit.Px(34f));
            if (now)
            {
                if (HudKit.Button(right, Loc.T("Elegir", "Choose"), HudKit.Look.Gold)) ChoosePlayerSkill(skill.Id);
            }
            else HudKit.Fit(right, open ? Loc.T("Sin elegir", "Not chosen") : i == 0 ? Loc.T("Fija", "Fixed") : !last ? Loc.T("Elegida", "Chosen") : ready ? Loc.T("Definitiva", "Ultimate")
                : Loc.T($"Nivel {SkillTuning.UnlockLevels[i]}", $"Level {SkillTuning.UnlockLevels[i]}"), 14f, ready ? HudKit.Good : HudKit.Dim, anchor: TextAnchor.MiddleRight);
            DetailTip(r, () => DisplayText.SkillDetail(skill, guild.PlayerGear, guild.PlayerStats, new PassiveCombat(guild.PlayerPassives)));
        }
    }

    // Internal (tests).
    internal bool ChoosePlayerSkill(string id)
    {
        if (!guild.ChooseSkill(id)) return false;
        Save();
        RefreshBossHoloPanel();
        return true;
    }

    static string NextSkillChoice(int level)
    {
        for (int i = 1; i < SkillTuning.UnlockLevels.Length; i++)
            if (level < SkillTuning.UnlockLevels[i])
                return i < SkillTuning.UnlockLevels.Length - 1
                    ? Loc.T($"Próxima elección en el nivel {SkillTuning.UnlockLevels[i]}", $"Next choice at level {SkillTuning.UnlockLevels[i]}")
                    : Loc.T($"La definitiva llega en el nivel {SkillTuning.UnlockLevels[i]}", $"The ultimate comes at level {SkillTuning.UnlockLevels[i]}");
        return Loc.T("Teclas 1 a 5", "Keys 1 to 5");
    }

    void DrawPassiveList(Rect rect)
    {
        var build = guild.PlayerPassives;
        float y = SkillHeading(rect, Loc.T("Pasivas", "Passives"), build.Left == 1 ? Loc.T("1 punto sin gastar", "1 point unspent") : Loc.T($"{build.Left} puntos sin gastar", $"{build.Left} points unspent"), build.Left > 0,
            Loc.T($"Ganas un punto por nivel desde el 2. Los rangos cuestan {string.Join(", ", PassiveTuning.RankCost)}.", $"One point a level from level 2 on. Ranks cost {string.Join(", ", PassiveTuning.RankCost)}."),
            build.Spent > 0, out bool reset);
        if (reset && guild.ReassignPassives()) { Save(); RefreshBossHoloPanel(); }

        var view = new Rect(rect.x, y, rect.width, rect.yMax - y);
        passivesScroll = HudKit.BeginScroll(view, passivesScroll, passivesHeight, out var inner);
        float h = HudKit.Px(66f), gap = HudKit.Px(6f), btn = HudKit.Px(92f), iy = 0f;
        bool? general = null;
        foreach (var d in PassiveCatalog.All)
        {
            if (!build.Usable(d.Id)) continue;
            if (general == false && d.Class == null) iy = HudKit.Heading(0f, iy + HudKit.Px(6f), inner.width, Loc.T("De cualquier clase", "Any class"));
            general = d.Class == null;
            int rank = build.Rank(d.Id);
            var r = new Rect(0f, iy, inner.width, h);
            iy += h + gap;
            HudKit.Card(r);
            HudKit.Fill(new Rect(r.x, r.y, HudKit.Px(3f), r.height), rank > 0 ? HudKit.Good : HudKit.Dim);
            float dots = PassiveTuning.Ranks * HudKit.Px(18f), w = r.width - btn - dots - HudKit.Px(48f);
            HudKit.Fit(new Rect(HudKit.Px(16f), r.y + HudKit.Px(4f), w, HudKit.Px(22f)), DisplayText.Of(d.Id), 15.5f, rank > 0 ? HudKit.White : HudKit.Dim, big: true);
            HudKit.Text(new Rect(HudKit.Px(16f), r.y + HudKit.Px(26f), w + dots * 0.55f, h - HudKit.Px(27f)), Sentence(DisplayText.Describe(d.Id, rank)), 11.5f, HudKit.Dim, anchor: TextAnchor.UpperLeft, wrap: true);
            for (int i = 0; i < PassiveTuning.Ranks; i++)
                HudKit.Diamond(new Vector2(r.xMax - btn - dots - HudKit.Px(12f) + i * HudKit.Px(18f), r.y + HudKit.Px(15f)), HudKit.Px(9f), i < rank ? HudKit.Gold : HudKit.Dim, i < rank);
            var right = new Rect(r.xMax - btn - HudKit.Px(10f), r.center.y - HudKit.Px(15f), btn, HudKit.Px(30f));
            if (rank == PassiveTuning.Ranks) HudKit.Text(right, Loc.T("Al máximo", "Maxed"), 13.5f, HudKit.Good, anchor: TextAnchor.MiddleRight);
            else if (HudKit.Button(right, Loc.T($"Subir ({PassiveTuning.RankCost[rank]})", $"Raise ({PassiveTuning.RankCost[rank]})"), HudKit.Look.Blue, build.CanRaise(d.Id), size: 13f)) RaisePlayerPassive(d.Id);
            DetailTip(r, () => DisplayText.PassiveDetail(d.Id, rank, build.Left));
        }
        passivesHeight = iy;
        GUI.EndScrollView();
    }

    static string Sentence(string s) => s.Length > 0 ? char.ToUpper(s[0]) + s.Substring(1) : s;
}
