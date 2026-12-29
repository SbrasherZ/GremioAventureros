using AdventurersGuild.Core;
using UnityEngine;

public sealed class TitlesPanel : GuildPanel
{
    public TitlesPanel(GuildBootstrap hall) : base(hall) { }

    Vector2 titlesScroll;
    string titleToast;
    float titleToastUntil;

    ClassPath asked; // the path clicked once: the choice is for good, so it asks

    public override void Opened()
    {
        asked = ClassPath.None;
        if (Award()) Save();
    }

    // Gives the titles earned by now and says so; also at dawn and on the way back from an outing (GuildBootstrap.AwardTitles).
    public bool Award()
    {
        var newly = TitleCatalog.EvaluateUnlocks(guild);
        if (newly.Count == 0) return false;
        string names = string.Join(", ", newly.ConvertAll(t => TitleCatalog.Name(t, Loc.IsEnglish)));
        titleToast = newly.Count == 1 ? Loc.T($"Título nuevo: {names}", $"New title: {names}") : Loc.T($"Títulos nuevos: {names}", $"New titles: {names}");
        if (newly.Count > MaxNamedTitles) titleToast = Loc.T($"{newly.Count} títulos nuevos (F10)", $"{newly.Count} new titles (F10)");
        titleToastUntil = Time.unscaledTime + ToastSeconds;
        return true;
    }

    public override void DrawAlways()
    {
        if (string.IsNullOrEmpty(titleToast) || Time.unscaledTime >= titleToastUntil || CraftingMinigameHud.IsOpen) return;
        float left = titleToastUntil - Time.unscaledTime, a = Mathf.Clamp01(left / 0.4f) * Mathf.Clamp01((ToastSeconds - left) / 0.25f);
        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a);
        float w = HudKit.Measure(titleToast, 24f, true).x + P(110f), h = P(56f);
        var r = new Rect((Screen.width - w) * 0.5f, P(72f) - (1f - a) * P(24f), w, h);
        HudKit.Glow(r.center, w * 0.42f, new Color(1f, 0.78f, 0.25f, 0.28f));
        HudKit.Glass(r, HudKit.Gold);
        HudKit.Text(r, titleToast, 24f, HudKit.Gold, big: true, anchor: TextAnchor.MiddleCenter, outline: true);
        GUI.color = prev;
    }

    const float Width = 980f, Height = 600f, ToastSeconds = 4.5f;
    const int MaxNamedTitles = 2; // more do not fit on a line
    static float P(float v) => HudKit.Px(v);

    public override void Draw()
    {
        var r = HudKit.BeginMenu(Width, Height, Loc.T("Títulos y vía de clase", "Titles & class path"), out bool close);
        var page = new Rect(r.x + P(26f), r.y + P(58f), r.width - P(52f), r.height - P(78f));

        // The class path: two ways, one choice for good.
        var options = ClassPathRules.OptionsFor(guild.PlayerClass);
        bool open = (guild.PlayerStats?.Level ?? 1) >= ClassPathRules.UnlockLevel, chosen = guild.BossPath != ClassPath.None;
        float y = HudKit.Heading(page.x, page.y, page.width, Loc.T($"Vía de {DisplayText.Of(guild.PlayerClass)}", $"{DisplayText.Of(guild.PlayerClass)} path"));
        y = HudKit.Note(page.x, y, page.width, chosen ? Loc.T("Ya elegiste tu vía.", "You have chosen your path.") : open ? Loc.T("Elige una. No se puede cambiar.", "Choose one. It cannot be changed.") : Loc.T($"Se abre al nivel {ClassPathRules.UnlockLevel}.", $"It opens at level {ClassPathRules.UnlockLevel}."), open && !chosen ? HudKit.Gold : HudKit.Dim, 14.5f) + P(4f);
        float gap = P(14f), w = (page.width - gap * Mathf.Max(0, options.Length - 1)) / Mathf.Max(1, options.Length), h = P(92f);
        for (int i = 0; i < options.Length; i++)
        {
            var opt = options[i];
            var c = new Rect(page.x + i * (w + gap), y, w, h);
            bool mine = guild.BossPath == opt.Path, free = open && !chosen;
            bool click = HudKit.Pick(c, mine, free);
            float shade = mine || free ? 1f : 0.55f;
            var mark = new Vector2(c.x + P(40f), c.center.y);
            if (mine || free && HudKit.Hovered(c)) HudKit.Glow(mark, P(40f), new Color(1f, 0.78f, 0.25f, 0.5f));
            HudKit.Diamond(mark, P(28f), new Color(HudKit.Gold.r, HudKit.Gold.g, HudKit.Gold.b, shade), full: mine);
            HudKit.Fit(new Rect(c.x + P(76f), c.y + P(16f), w - P(90f), P(30f)), Loc.IsEnglish ? opt.NameEn : opt.NameEs, 20f, new Color(1f, 1f, 1f, shade), big: true);
            bool sure = free && asked == opt.Path;
            HudKit.Fit(new Rect(c.x + P(76f), c.y + P(48f), w - P(90f), P(24f)), sure ? Loc.T("¿Seguro? Aprieta otra vez para quedártela", "Sure? Press again to keep it") : Loc.IsEnglish ? opt.BonusEn : opt.BonusEs, 15f,
                sure ? HudKit.Gold : new Color(HudKit.Good.r, HudKit.Good.g, HudKit.Good.b, shade));
            if (!click || !free || HudKit.Settling) continue;
            if (!sure)
            {
                asked = opt.Path;
                HudKit.Settle();
                continue;
            }
            guild.BossPath = opt.Path;
            HudKit.Reveal(HudKit.Scene.Magic, null, null, Loc.IsEnglish ? opt.NameEn : opt.NameEs, Loc.IsEnglish ? opt.BonusEn : opt.BonusEs);
            GuildSfx.PlayGachaChime(Rarity.Legendary);
            Save();
        }
        y += h + P(20f);

        y = HudKit.Heading(page.x, y, page.width, Loc.T($"Títulos · {guild.UnlockedTitles.Count} de {TitleCatalog.AwardedCount}", $"Titles · {guild.UnlockedTitles.Count} of {TitleCatalog.AwardedCount}"));
        var owned = System.Array.FindAll(TitleCatalog.All, t => guild.UnlockedTitles.Contains(t.Id));
        // Those still to earn come after, dim, with how: something to chase.
        var toEarn = System.Array.FindAll(TitleCatalog.All, t => TitleCatalog.IsAwarded(t.Id) && !guild.UnlockedTitles.Contains(t.Id));
        titlesScroll = GuildBootstrap.DrawThings(new Rect(page.x, y, page.width, page.yMax - y), titlesScroll, 2, 62f, owned.Length + toEarn.Length, (i, c) =>
        {
            if (i >= owned.Length)
            {
                var next = toEarn[i - owned.Length];
                HudKit.Card(c, new Color(HudKit.Light.r, HudKit.Light.g, HudKit.Light.b, 0.2f));
                HudKit.Fit(new Rect(c.x + P(16f), c.y + P(7f), c.width - P(32f), P(26f)), Loc.IsEnglish ? next.NameEn : next.NameEs, 17f, new Color(HudKit.Dim.r, HudKit.Dim.g, HudKit.Dim.b, 0.75f), big: true);
                HudKit.Fit(new Rect(c.x + P(16f), c.y + P(33f), c.width - P(32f), P(22f)), $"{TitleCatalog.Hint(next.Id, Loc.IsEnglish)} · {TitleCatalog.Summary(next, Loc.IsEnglish)}", 13.5f, HudKit.Dim);
                return;
            }
            var t = owned[i];
            bool worn = guild.EquippedTitle == t.Id;
            if (HudKit.Pick(c, worn) && !worn)
            {
                guild.EquippedTitle = t.Id;
                HudKit.Toast(Loc.T($"Ahora eres «{t.NameEs}»", $"You are now «{t.NameEn}»"));
                GuildSfx.PlayCoinClink();
                Save();
            }
            HudKit.Fit(new Rect(c.x + P(16f), c.y + P(7f), c.width - P(120f), P(26f)), Loc.IsEnglish ? t.NameEn : t.NameEs, 17f, worn ? HudKit.Gold : HudKit.White, big: true);
            HudKit.Fit(new Rect(c.x + P(16f), c.y + P(33f), c.width - P(32f), P(22f)), TitleCatalog.Summary(t, Loc.IsEnglish), 13.5f, HudKit.Good);
            if (worn) HudKit.Text(new Rect(c.x, c.y + P(7f), c.width - P(14f), P(26f)), Loc.T("puesto", "worn"), 13.5f, HudKit.Gold, anchor: TextAnchor.MiddleRight);
        });
        HudKit.EndMenu();
        if (close) ClosePanel();
    }
}
