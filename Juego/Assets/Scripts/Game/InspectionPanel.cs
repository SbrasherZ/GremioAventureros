using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The Crown inspector's report, from "The world today" (F11): a mark for each side of the guild, what he noticed and the next
// step that would raise it the most. The reading itself is in Core/Inspection.cs.
public sealed class InspectionPanel : GuildPanel
{
    public InspectionPanel(GuildBootstrap hall) : base(hall) { }

    const float Width = 960f, RowHeight = 86f;
    List<InspectionMark> marks;

    static float P(float v) => HudKit.Px(v);

    public override void Opened() => marks = Inspection.Of(guild);

    static string Name(InspectionArea area) => area switch
    {
        InspectionArea.People => Loc.T("La gente", "The people"),
        InspectionArea.Town => Loc.T("El pueblo", "The town"),
        InspectionArea.Hall => Loc.T("El salón", "The hall"),
        InspectionArea.Coffers => Loc.T("La caja", "The coffers"),
        InspectionArea.Crown => Loc.T("Los caminos", "The roads"),
        _ => Loc.T("El oficio", "The craft"),
    };

    static Color Ink(Rank grade) => grade >= Rank.A ? new Color(0.10f, 0.45f, 0.20f) : grade >= Rank.D ? new Color(0.62f, 0.38f, 0.05f) : new Color(0.66f, 0.12f, 0.10f);

    public override void Draw()
    {
        marks ??= Inspection.Of(guild);
        var r = HudKit.BeginMenu(Width, 150f + RowHeight * marks.Count, Loc.T("Informe del inspector", "The inspector's report"), out bool close);
        var sheet = new Rect(r.x + P(26f), r.y + P(34f), r.width - P(52f), r.height - P(58f));
        HudKit.Paper(sheet);
        float x = sheet.x + P(24f), w = sheet.width - P(48f), y = sheet.y + P(12f);
        int overall = Inspection.Overall(marks);
        HudKit.Text(new Rect(x, y, w, P(34f)), Loc.T("Nota del gremio", "The guild's mark"), 20f, HudKit.PaperInk, big: true);
        HudKit.Text(new Rect(x, y, w, P(34f)), $"{Inspection.GradeOf(overall)}", 32f, Ink(Inspection.GradeOf(overall)), big: true, anchor: TextAnchor.MiddleRight);
        y += P(42f);
        foreach (var m in marks)
        {
            HudKit.Fill(new Rect(x, y, w, Mathf.Max(1f, P(1f))), HudKit.PaperDim);
            HudKit.Text(new Rect(x, y + P(8f), P(60f), RowHeight * UiTheme.Scale - P(16f)), m.Grade.ToString(), 40f, Ink(m.Grade), big: true, anchor: TextAnchor.MiddleCenter);
            float tx = x + P(78f), tw = w - P(78f);
            HudKit.Text(new Rect(tx, y + P(7f), tw, P(24f)), Name(m.Area), 17f, HudKit.PaperInk, big: true);
            HudKit.Fit(new Rect(tx, y + P(31f), tw, P(22f)), $"«{m.Seen(Loc.IsEnglish)}»", 14.5f, HudKit.PaperDim);
            HudKit.Fit(new Rect(tx, y + P(54f), tw, P(24f)), m.Next(Loc.IsEnglish), 15.5f, HudKit.PaperInk);
            y += P(RowHeight);
        }
        HudKit.EndMenu();
        if (close) ClosePanel();
    }
}
