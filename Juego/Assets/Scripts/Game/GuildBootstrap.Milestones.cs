using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// A card at the top right with the face of whoever has good news: a rank, a new skill, a great find, a house, a couple.
// Until now all of it went by in the log. The rules (what counts, in what order, how long) are in Core/Milestones.cs.
public partial class GuildBootstrap
{
    const float MilestoneWidth = 340f, MilestoneHeight = 76f, MilestoneTop = 64f, MilestoneSlideSeconds = 0.35f; // under the coffers
    const int LaughGesture = 0; // FaceMoods.Gestures

    readonly MilestoneQueue milestones = new MilestoneQueue();

    void HearMilestones(MissionReport r, IList<int> levelBefore, IList<Rank> rankBefore)
    {
        foreach (var m in Milestone.Of(r, levelBefore, rankBefore)) milestones.Add(m);
    }

    // An outing led in person, once settled: the paper tells who went, and each companion's good news has its card.
    void TellOuting(Mission mission, Outcome outcome, Adventurer[] party, int[] levelBefore)
    {
        var companions = new List<Adventurer>();
        var levels = new List<int>();
        for (int i = 0; i < party.Length; i++)
        {
            if (party[i] == null) continue;
            companions.Add(party[i]);
            levels.Add(levelBefore[i]);
        }
        MissionReport Report(List<Adventurer> who)
        {
            var r = new MissionReport { Mission = mission, Party = who, Outcome = outcome };
            foreach (var a in who)
                if (outcome.Found.TryGetValue(a, out var found) && found != null)
                    r.Found.Add((a, DisplayText.WeaponName(found), found.Rarity, DisplayText.Of(found.Rarity)));
            return r;
        }
        HearMilestones(Report(companions), levels, companions.ConvertAll(a => a.Rank));
        var me = guild.PlayerAdventurer;
        if (me != null && !companions.Contains(me)) companions.Insert(0, me);
        Paper.Hear(Report(companions), me == null ? guild.PlayerMakerName : null);
    }

    void CardForFinishedHome(Home h)
    {
        if (h?.Owner != null && h.Stage >= HomeStage.Cottage && !h.IsShop) milestones.Add(new Milestone(MilestoneKind.House, new[] { h.Owner }));
    }

    void DrawMilestone()
    {
        if (Event.current.type != EventType.Repaint || HudCoveredByPanel || showLog || building) return; // it waits for its turn to be seen
        bool fresh = milestones.Tick(Time.unscaledDeltaTime);
        var m = milestones.Shown;
        if (m == null) return;
        AdventurerFigure figure = null;
        foreach (var npc in NpcsThisFrame())
        {
            if (!npc || npc.Data != m.Who[0]) continue;
            figure = npc.Figure;
            break;
        }
        if (fresh)
        {
            GuildSfx.PlayGachaChime(m.Kind == MilestoneKind.RankUp ? Rarity.Epic : m.Kind == MilestoneKind.Find ? m.Rarity : Rarity.Uncommon);
            foreach (var npc in NpcsThisFrame())
                if (npc && npc.Figure && System.Linq.Enumerable.Contains(m.Who, npc.Data)) npc.Figure.PlayFaceGesture(LaughGesture);
        }
        float slide = Mathf.Clamp01(Mathf.Min(milestones.Age, MilestoneTuning.Seconds - milestones.Age) / MilestoneSlideSeconds);
        slide = 1f - (1f - slide) * (1f - slide);
        Color line = m.Kind == MilestoneKind.Find ? WeaponModel.RarityColor[(int)m.Rarity] : m.Kind == MilestoneKind.Couple ? new Color(1f, 0.55f, 0.68f) : HudKit.Gold;
        float w = HudKit.Px(MilestoneWidth), h = HudKit.Px(MilestoneHeight), face = h - HudKit.Px(12f);
        var r = new Rect(Screen.width - (w + HudKit.Px(HudMargin + 6f)) * slide, Mathf.Max(HudKit.Px(MilestoneTop), messengerBottom + HudKit.Px(8f)), w, h);
        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, slide * prev.a);
        HudKit.Glass(r, line);
        HudKit.Face(new Rect(r.x + HudKit.Px(8f), r.y + HudKit.Px(6f), face, face), HudFaces.Of(figure), m.Who[0].ShownName, line);
        float x = r.x + face + HudKit.Px(22f), tw = r.xMax - x - HudKit.Px(14f);
        HudKit.Text(new Rect(x, r.y + HudKit.Px(6f), tw, HudKit.Px(28f)), m.Title(Loc.IsEnglish), 20f, line, big: true);
        HudKit.Text(new Rect(x, r.y + HudKit.Px(33f), tw, HudKit.Px(38f)), m.Detail(Loc.IsEnglish), 13.5f, HudKit.White, anchor: TextAnchor.UpperLeft, wrap: true);
        GUI.color = prev;
    }
}
