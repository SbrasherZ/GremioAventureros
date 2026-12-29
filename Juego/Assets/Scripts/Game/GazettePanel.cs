using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The guild's paper (P): yesterday, told at dawn with whoever made the news on the front page. What it tells, and in what order,
// is in Core/Gazette.cs; its lines, in Resources/Gaceta.json.
public sealed class GazettePanel : GuildPanel
{
    const float Width = 980f, Height = 680f;

    static Gazette lastHall; // the hall's scene is made anew after an outing: its paper waits here, as Outing.PendingReturn does
    Gazette gazette;

    public GazettePanel(GuildBootstrap hall) : base(hall)
    {
        var asset = Resources.Load<TextAsset>("Gaceta");
        try { gazette = new Gazette(asset ? GazetteData.Parse(asset.text) : null); }
        catch (System.Exception e)
        {
            Debug.LogWarning("Gaceta.json: " + e.Message);
            gazette = new Gazette(null);
        }
    }

    public bool HasIssue => gazette.Last != null && gazette.Of == guild;

    public override void Tick(Keyboard k)
    {
        if (guild != null && gazette.Of != guild) gazette.Begin(guild); // a new game or a loaded one
        lastHall = gazette;
    }

    // Back from an outing or a siege: the same guild, read again.
    public void Follow()
    {
        if (lastHall != null) gazette = lastHall;
        gazette.Follow(guild);
    }

    public void Hear(MissionReport r, string boss = null) { if (gazette.Of == guild) gazette.Hear(r, boss); }

    public bool Print(int dayTold) => gazette.Of == guild && gazette.Print(dayTold, rng) != null;

    public void ScrubName(string oldName, string newName, string removedText) => gazette.ScrubName(oldName, newName, removedText);

    static float P(float v) => HudKit.Px(v);

    public override void Draw()
    {
        var r = HudKit.BeginMenu(Width, Height, Loc.T("La Gaceta del Gremio", "The Guild Gazette"), out bool close);
        var issue = gazette.Last;
        if (issue != null) DrawIssue(new Rect(r.x + P(30f), r.y + P(58f), r.width - P(60f), r.height - P(84f)), issue);
        HudKit.EndMenu();
        if (close) ClosePanel();
    }

    void DrawIssue(Rect sheet, GazetteIssue issue)
    {
        bool en = Loc.IsEnglish;
        HudKit.Paper(sheet);
        var page = new Rect(sheet.x + P(28f), sheet.y + P(16f), sheet.width - P(56f), sheet.height - P(32f));
        float y = page.y;
        HudKit.Text(new Rect(page.x, y, page.width, P(22f)), Loc.T($"Número {issue.Number}", $"Issue {issue.Number}"), 14f, HudKit.PaperDim);
        HudKit.Text(new Rect(page.x, y, page.width, P(22f)), Loc.T("Precio: una sonrisa", "Price: one smile"), 14f, HudKit.PaperDim, anchor: TextAnchor.MiddleRight);
        HudKit.Text(new Rect(page.x, y, page.width, P(22f)), Loc.T($"Lo que pasó el día {issue.Day}", $"What happened on day {issue.Day}"), 14f, HudKit.PaperInk, anchor: TextAnchor.MiddleCenter);
        y = Rule(page, y + P(26f), 3f);

        // The front page
        float face = P(150f), tx = page.x + face + P(26f), tw = page.xMax - tx;
        HudKit.Face(new Rect(page.x, y + P(8f), face, face), FaceOf(issue.Front.Who), issue.Front.Who?.ShownName, HudKit.PaperInk);
        float ty = y + P(8f);
        ty = Wrapped(tx, ty, tw, issue.Front.Title(en), 31f, HudKit.PaperInk, true) + P(8f);
        Wrapped(tx, ty, tw, issue.Front.Text(en), 18f, HudKit.PaperInk, false);
        y = Rule(page, y + face + P(26f), 1.5f);

        // The rest of the day, in columns
        int n = issue.Briefs.Count;
        float foot = page.yMax - P(112f), gap = P(24f), w = n == 0 ? 0f : (page.width - gap * (n - 1)) / n;
        for (int i = 0; i < n; i++)
        {
            float x = page.x + i * (w + gap);
            if (i > 0) HudKit.Fill(new Rect(x - gap * 0.5f, y + P(4f), Mathf.Max(1f, P(1f)), foot - y - P(16f)), HudKit.PaperDim);
            float by = Wrapped(x, y + P(4f), w, issue.Briefs[i].Title(en), 19f, HudKit.PaperInk, true) + P(5f);
            Wrapped(x, by, w, issue.Briefs[i].Text(en), 15f, HudKit.PaperInk, false);
        }

        // Yesterday in figures, and an advertisement
        y = Rule(page, foot, 1.5f);
        float half = page.width * 0.42f;
        HudKit.Text(new Rect(page.x, y, half, P(24f)), Loc.T("El día en números", "The day in figures"), 17f, HudKit.PaperInk, big: true);
        HudKit.Text(new Rect(page.x, y + P(26f), half, P(22f)), Loc.T($"Contratos cumplidos: {issue.Done}", $"Contracts done: {issue.Done}"), 15f, HudKit.PaperInk);
        HudKit.Text(new Rect(page.x, y + P(47f), half, P(22f)), Loc.T($"Fallidos: {issue.Failed}     Recién llegados: {issue.Arrived}", $"Failed: {issue.Failed}     Newcomers: {issue.Arrived}"), 15f, HudKit.PaperInk);
        if (issue.Advert == null) return;
        var box = new Rect(page.x + half + P(16f), y + P(2f), page.width - half - P(16f), page.yMax - y - P(2f));
        HudKit.Outline(box, HudKit.PaperDim, 1.5f);
        float ay = Wrapped(box.x + P(12f), box.y + P(7f), box.width - P(24f), issue.Advert.Title(en), 16f, HudKit.PaperInk, true) + P(2f);
        Wrapped(box.x + P(12f), ay, box.width - P(24f), issue.Advert.Text(en), 14f, HudKit.PaperInk, false);
    }

    static float Rule(Rect page, float y, float thick)
    {
        HudKit.Fill(new Rect(page.x, y, page.width, Mathf.Max(1f, P(thick))), HudKit.PaperInk);
        return y + P(thick + 8f);
    }

    static float Wrapped(float x, float y, float w, string text, float size, Color ink, bool big)
    {
        float h = HudKit.Height(text, size, w, big);
        HudKit.Text(new Rect(x, y, w, h), text, size, ink, big: big, anchor: TextAnchor.UpperLeft, wrap: true);
        return y + h;
    }

    Texture FaceOf(Adventurer a) => a == null ? null : HudFaces.Of(hall.FigureOf(a));
}
