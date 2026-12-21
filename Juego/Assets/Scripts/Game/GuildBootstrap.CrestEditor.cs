using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The crest editor, opened beside the guild's name at the founding: the shield and the banner large on the left, one tab of
// choices at a time on the right, nearly all of it pictures.
public partial class GuildBootstrap
{
    const float CrestPanelWidth = 1180f, CrestPanelHeight = 664f, CrestPreviewWidth = 430f;
    const float CrestTabHeight = 38f, CrestFooterHeight = 44f, CrestSwatch = 38f;
    const int CrestPreviewPixels = 420, CrestTilePixels = 128;

    enum CrestTab { Shape, Field, Figure, Colors, Banner, Image }
    static readonly string[] CrestTabNames = { "Forma", "Campo", "Figura", "Colores", "Estandarte", "Imagen" };

    static readonly CrestFigure[] AllCrestFigures =
        Enum.GetValues(typeof(CrestGroup)).Cast<CrestGroup>().SelectMany(g => CrestRules.Figures(g)).ToArray();
    static readonly string[] CrestShapeNames = { "Clásico", "Francés", "Español", "Suizo", "Cometa", "Redondo", "Inglés", "Angular" };
    static readonly string[] CrestFieldNames =
    {
        "Liso", "Partido", "Cortado", "Tronchado", "Tajado", "Cuartelado", "Palo", "Faja", "Banda", "Chevrón", "Jefe", "Bordura",
        "Cruz", "Aspa", "Jirones", "Ajedrezado", "Losanges", "Bastones", "Barras",
    };
    static readonly string[] CrestBannerNames = { "Recto", "Cola de golondrina", "Punta", "Redondeado", "Dos puntas", "Tres puntas", "Flecos" };
    static readonly string[] CrestColorNames =
    {
        "Oro", "Plata", "Rojo", "Azul", "Negro", "Verde", "Púrpura", "Naranja", "Celeste", "Granate", "Marrón", "Turquesa", "Rosa", "Gris", "Marfil", "Azul noche",
    };
    static readonly string[] CrestTabNamesEn = { "Shape", "Field", "Charge", "Colours", "Banner", "Image" };
    static readonly string[] CrestShapeNamesEn = { "Classic", "French", "Spanish", "Swiss", "Kite", "Round", "English", "Angular" };
    static readonly string[] CrestFieldNamesEn =
    {
        "Plain", "Per Pale", "Per Fess", "Per Bend", "Per Bend Sinister", "Quarterly", "Pale", "Fess", "Bend", "Chevron", "Chief", "Bordure",
        "Cross", "Saltire", "Gyronny", "Chequy", "Lozengy", "Paly", "Barry",
    };
    static readonly string[] CrestBannerNamesEn = { "Straight", "Swallowtail", "Pointed", "Rounded", "Twin-tail", "Three-point", "Fringed" };
    static readonly string[] CrestColorNamesEn =
    {
        "Gold", "Silver", "Red", "Blue", "Black", "Green", "Purple", "Orange", "Sky blue", "Crimson", "Brown", "Turquoise", "Pink", "Grey", "Ivory", "Midnight blue",
    };
    static readonly string[] CrestSizeNames = { "Pequeña", "Mediana", "Grande" };
    static readonly string[] CrestSizeNamesEn = { "Small", "Medium", "Large" };

    bool showCrestEditor;
    Crest draftCrest, crestBefore; // what is being edited, and what "Volver" goes back to
    CrestTab crestTab;
    CrestGroup? crestGroup; // null: all
    Vector2 crestFigureScroll;
    bool crestFigureReveal; // scroll to the chosen figure
    readonly System.Random crestRng = new System.Random();
    string crestImagePath = "", crestChannel, crestImageStatus;
    bool crestChannelKick;
    CrestImages.Pending crestPhoto;
    List<string> crestDropped;
    Vector2 crestDroppedScroll;
    GUIStyle crestTileStyle;
    int crestStylesVersion = -1;

    // Test hooks.
    public bool CrestEditorShown => showCrestEditor;
    public Crest DraftCrestForTest => draftCrest;
    public void OpenCrestEditorForTest() => OpenCrestEditor();
    public void SelectCrestTabForTest(int tab) => SelectCrestTab((CrestTab)tab);
    public void SelectCrestGroupForTest(CrestGroup? group) => SelectCrestGroup(group);
    public void SetCrestForTest(Crest crest) => draftCrest = crest.Clone().Normalize();
    public void RandomCrestForTest() => RandomCrest();
    public void CloseCrestEditorForTest(bool keep) => CloseCrestEditor(keep);
    public void FetchChannelPhotoForTest(bool kick, string channel) { crestChannelKick = kick; crestChannel = channel; FetchChannelPhoto(); }
    public bool CrestPhotoPending => crestPhoto != null;
    public string CrestImageStatus => crestImageStatus;
    public void PollCrestPhotoForTest() => PollCrestPhoto();

    void OpenCrestEditor()
    {
        if (!showKingdomMenu) return;
        draftCrest ??= Crest.Random(crestRng);
        crestBefore = draftCrest.Clone();
        showCrestEditor = true;
        SelectCrestTab(CrestTab.Shape);
        crestImageStatus = null;
        if (string.IsNullOrEmpty(crestChannel))
        {
            crestChannelKick = string.IsNullOrEmpty(GameSettings.TwitchChannel) && !string.IsNullOrEmpty(GameSettings.KickChannel);
            crestChannel = crestChannelKick ? GameSettings.KickChannel : GameSettings.TwitchChannel;
        }
    }

    void CloseCrestEditor(bool keep)
    {
        if (!keep && crestBefore != null) draftCrest = crestBefore;
        crestBefore = null;
        crestPhoto = null; // an answer still on its way is dropped
        showCrestEditor = false;
    }

    void SelectCrestTab(CrestTab tab)
    {
        crestTab = tab;
        crestFigureReveal = true;
        if (tab == CrestTab.Image) crestDropped = CrestImages.Dropped();
    }

    void SelectCrestGroup(CrestGroup? group)
    {
        crestGroup = group;
        crestFigureReveal = true;
    }

    void RandomCrest()
    {
        var made = Crest.Random(crestRng);
        made.ImageFile = draftCrest?.ImageFile; // the dice do not throw away the player's picture
        if (draftCrest != null && draftCrest.HasImage) made.Image = draftCrest.Image;
        draftCrest = made.Normalize();
        crestFigureReveal = true;
    }

    // ---------- Picture as a figure ----------

    void FetchChannelPhoto()
    {
        crestImageStatus = Loc.T("Buscando la foto…", "Fetching profile picture…");
        crestPhoto = CrestImages.FromChannel(crestChannelKick, crestChannel);
    }

    void PollCrestPhoto()
    {
        if (crestPhoto == null || !crestPhoto.Done) return;
        var result = crestPhoto.Finish();
        crestPhoto = null;
        TakePicture(result);
    }

    void TakePicture(CrestImages.Result result)
    {
        if (result.File == null)
        {
            crestImageStatus = result.Error;
            return;
        }
        draftCrest.ImageFile = result.File;
        if (draftCrest.Image == CrestImage.None) draftCrest.Image = CrestImage.Round;
        draftCrest.Normalize();
        crestImageStatus = Loc.T("Imagen lista.", "Image ready.");
    }

    // ---------- Drawing ----------

    void EnsureCrestStyles()
    {
        EnsureClassStyles();
        if (crestTileStyle != null && crestStylesVersion == UiTheme.Version) return;
        crestStylesVersion = UiTheme.Version;
        crestTileStyle = new GUIStyle(UiTheme.WindowSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
    }

    void DrawCrestEditor()
    {
        if (!showCrestEditor || draftCrest == null) return;
        EnsureCrestStyles();
        if (Event.current.type == EventType.Layout) PollCrestPhoto();
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), MainMenuBackdropTex());

        float s = UiTheme.Scale;
        float w = Mathf.Min(CrestPanelWidth * s, Screen.width - 24f), h = Mathf.Min(CrestPanelHeight * s, Screen.height - 24f);
        var window = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.Box(window, GUIContent.none, UiTheme.Window);
        GUI.Box(window, GUIContent.none, UiTheme.Window); // twice: as the founding menu
        UiTheme.Corners(window);
        float pad = 18f * s, gap = 8f * s;
        var r = new Rect(window.x + pad, window.y + pad, w - pad * 2f, h - pad * 2f);

        UiTheme.FitLabel(new Rect(r.x, r.y, r.width, 28f * s), Loc.T("[ Escudo del gremio ]", "[ Guild Crest ]"), UiTheme.WindowTitle);

        float footerH = CrestFooterHeight * s, top = r.y + 38f * s, bottom = r.yMax - footerH - 12f * s;
        float previewW = Mathf.Min(CrestPreviewWidth * s, r.width * 0.4f);
        DrawCrestPreview(new Rect(r.x, top, previewW, bottom - top));

        float x = r.x + previewW + 18f * s, bodyW = r.xMax - x;
        float tabH = CrestTabHeight * s, tabW = (bodyW - gap * (CrestTabNames.Length - 1)) / CrestTabNames.Length;
        for (int i = 0; i < CrestTabNames.Length; i++)
        {
            var tabRect = new Rect(x + i * (tabW + gap), top, tabW, tabH);
            bool on = (int)crestTab == i;
            if (on) DrawSolidRect(tabRect, ClassHighlight(0.35f));
            string tabLabel = Loc.IsEnglish ? CrestTabNamesEn[i] : CrestTabNames[i];
            if (UiTheme.FitButton(tabRect, tabLabel, UiTheme.Button)) SelectCrestTab((CrestTab)i);
            if (on) DrawRectOutline(tabRect, UiTheme.AccentColor, 2f);
        }

        var body = new Rect(x, top + tabH + 12f * s, bodyW, bottom - top - tabH - 12f * s);
        switch (crestTab)
        {
            case CrestTab.Shape:
                DrawCrestTiles(body, 4, 2, Loc.IsEnglish ? CrestShapeNamesEn : CrestShapeNames, (int)draftCrest.Shape, i => With(c => c.Shape = (CrestShape)i), false, true, i => draftCrest.Shape = (CrestShape)i);
                break;
            case CrestTab.Field:
                DrawCrestTiles(body, 5, 4, Loc.IsEnglish ? CrestFieldNamesEn : CrestFieldNames, (int)draftCrest.Field, i => With(c => c.Field = (CrestField)i), false, false, i => draftCrest.Field = (CrestField)i);
                break;
            case CrestTab.Figure: DrawCrestFigures(body, s, gap); break;
            case CrestTab.Colors: DrawCrestColors(body, s); break;
            case CrestTab.Banner:
                DrawCrestTiles(body, 4, 2, Loc.IsEnglish ? CrestBannerNamesEn : CrestBannerNames, (int)draftCrest.Banner, i => With(c => c.Banner = (CrestBanner)i), true, true, i => draftCrest.Banner = (CrestBanner)i);
                break;
            case CrestTab.Image: DrawCrestImage(body, s, gap); break;
        }

        float footerY = r.yMax - footerH, sideW = Mathf.Min(150f * s, r.width * 0.2f), diceW = Mathf.Min(190f * s, r.width * 0.25f);
        if (UiTheme.FitButton(new Rect(r.x, footerY, sideW, footerH), Loc.T("Volver", "Back"), UiTheme.Button)) { CloseCrestEditor(false); return; }
        if (UiTheme.FitButton(new Rect(r.center.x - diceW * 0.5f, footerY, diceW, footerH), Loc.T("Al azar", "Random"), UiTheme.Button)) RandomCrest();
        if (UiTheme.FitButton(new Rect(r.xMax - sideW, footerY, sideW, footerH), Loc.T("Listo", "Done"), UiTheme.Button)) CloseCrestEditor(true);
    }

    Crest With(Action<Crest> change)
    {
        var c = draftCrest.Clone();
        change(c);
        return c.Normalize();
    }

    void DrawCrestPreview(Rect area)
    {
        DrawSolidRect(area, ClassHighlight(0.08f));
        DrawRectOutline(area, UiTheme.BorderColor, 1f);
        // The shield takes what the banner leaves; both end up about the same height.
        float s = UiTheme.Scale, pad = 14f * s;
        float bannerW = (area.width - pad * 3f) * 0.36f, bannerH = Mathf.Min(bannerW * 2.04f, area.height - pad * 2f);
        bannerW = bannerH / 2.04f;
        float shieldSide = Mathf.Min(area.width - bannerW - pad * 2.4f, area.height - pad * 2f);
        GUI.DrawTexture(new Rect(area.x + pad * 0.6f, area.center.y - shieldSide * 0.5f, shieldSide, shieldSide), CrestArt.Shield(draftCrest, CrestPreviewPixels), ScaleMode.ScaleToFit);
        var bannerRect = new Rect(area.xMax - pad - bannerW, area.center.y - bannerH * 0.5f, bannerW, bannerH);
        var rod = new Color(0.36f, 0.25f, 0.16f);
        GUI.DrawTexture(bannerRect, CrestArt.Banner(draftCrest, CrestPreviewPixels), ScaleMode.ScaleToFit);
        DrawSolidRect(new Rect(bannerRect.x - 8f * s, bannerRect.y - 3f * s, bannerW + 16f * s, 7f * s), rod);
    }

    // One tile: its frame lights up when chosen; true when clicked.
    bool CrestTile(Rect rect, bool on, string tooltipName, out Rect inner)
    {
        float s = UiTheme.Scale;
        DrawSolidRect(rect, ClassHighlight(on ? 0.30f : rect.Contains(Event.current.mousePosition) ? 0.18f : 0.07f));
        DrawRectOutline(rect, on ? UiTheme.AccentColor : UiTheme.BorderColor, on ? 2f : 1f);
        float nameH = tooltipName == null ? 0f : 20f * s;
        inner = new Rect(rect.x + 5f * s, rect.y + 5f * s, rect.width - 10f * s, rect.height - 10f * s - nameH);
        if (tooltipName != null) UiTheme.FitLabel(new Rect(rect.x + 2f, rect.yMax - nameH - 2f * s, rect.width - 4f, nameH), tooltipName, crestTileStyle);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    void DrawCrestTiles(Rect body, int columns, int rows, string[] names, int chosen, Func<int, Crest> picture, bool banner, bool figure, Action<int> choose)
    {
        float gap = 8f * UiTheme.Scale, tw = (body.width - gap * (columns - 1)) / columns, th = (body.height - gap * (rows - 1)) / rows;
        for (int i = 0; i < names.Length; i++)
        {
            var rect = new Rect(body.x + i % columns * (tw + gap), body.y + i / columns * (th + gap), tw, th);
            bool clicked = CrestTile(rect, i == chosen, names[i], out var inner);
            if (Event.current.type == EventType.Repaint)
            {
                var c = picture(i);
                GUI.DrawTexture(inner, banner ? CrestArt.Banner(c, CrestTilePixels * 2, figure) : CrestArt.Shield(c, CrestTilePixels, figure), ScaleMode.ScaleToFit);
            }
            if (!clicked) continue;
            choose(i);
            draftCrest.Normalize();
        }
    }

    void DrawCrestFigures(Rect body, float s, float gap)
    {
        // Size and number first, in one row; then the silhouettes.
        float rowH = 36f * s, labelW = 72f * s;
        float half = (body.width - gap * 2f) * 0.58f;
        UiTheme.FitLabel(new Rect(body.x, body.y, labelW, rowH), Loc.T("Tamaño", "Size"), classAccentStyle);
        float bw = (half - labelW - gap * 2f) / 3f;
        for (int i = 0; i < CrestTuning.Sizes; i++)
            if (CrestChoice(new Rect(body.x + labelW + i * (bw + gap), body.y, bw, rowH), Loc.IsEnglish ? CrestSizeNamesEn[i] : CrestSizeNames[i], draftCrest.Size == i)) { draftCrest.Size = i; draftCrest.Normalize(); }
        float x = body.x + half + gap * 2f, rest = body.xMax - x;
        UiTheme.FitLabel(new Rect(x, body.y, labelW, rowH), Loc.T("Cantidad", "Count"), classAccentStyle);
        float cw = (rest - labelW - gap * 2f) / 3f;
        for (int i = 1; i <= CrestTuning.MaxCount; i++)
            if (CrestChoice(new Rect(x + labelW + (i - 1) * (cw + gap), body.y, cw, rowH), i.ToString(), draftCrest.Count == i)) { draftCrest.Count = i; draftCrest.Normalize(); }

        // The groups in two rows; a line marks the one that holds the chosen figure.
        const int GroupColumns = 5, Columns = 8;
        int groups = Enum.GetValues(typeof(CrestGroup)).Length;
        var chosenGroup = CrestRules.GroupOf(draftCrest.Figure);
        float y = body.y + rowH + 10f * s, groupH = 28f * s, tg = 6f * s, gw = (body.width - tg * (GroupColumns - 1)) / GroupColumns;
        for (int i = 0; i <= groups; i++)
        {
            var rect = new Rect(body.x + i % GroupColumns * (gw + tg), y + i / GroupColumns * (groupH + tg), gw, groupH);
            var group = i == 0 ? (CrestGroup?)null : (CrestGroup)(i - 1);
            if (CrestChoice(rect, i == 0 ? Loc.T("Todas", "All") : DisplayText.Of(group.Value), crestGroup == group)) SelectCrestGroup(group);
            if (group == chosenGroup && !draftCrest.HasImage) DrawSolidRect(new Rect(rect.x + 8f * s, rect.yMax - 5f * s, rect.width - 16f * s, 2f * s), UiTheme.AccentColor);
        }
        y += 2f * (groupH + tg) + 4f * s;

        // The silhouettes, scrolled when they do not fit, and the chosen one below whichever group is shown.
        float chosenH = 40f * s;
        var grid = new Rect(body.x, y, body.width, body.yMax - chosenH - 8f * s - y);
        IReadOnlyList<CrestFigure> shown = crestGroup.HasValue ? CrestRules.Figures(crestGroup.Value) : AllCrestFigures;
        int rows = (shown.Count + Columns - 1) / Columns, at = 0;
        float tw = (grid.width - tg * (Columns - 1)) / Columns, th = Mathf.Min((grid.height - tg * (rows - 1)) / rows, tw);
        bool scrolls = th < tw * 0.78f;
        if (scrolls)
        {
            tw = (grid.width - 18f * s - tg * (Columns - 1)) / Columns;
            th = tw * 0.8f;
        }
        for (int i = 0; i < shown.Count; i++) if (shown[i] == draftCrest.Figure) at = i;
        if (crestFigureReveal)
        {
            crestFigureScroll.y = Mathf.Max(0, at / Columns - 1) * (th + tg);
            crestFigureReveal = false;
        }
        CrestFigure? hovered = null;
        if (scrolls) crestFigureScroll = GUI.BeginScrollView(grid, crestFigureScroll, new Rect(0f, 0f, grid.width - 18f * s, rows * (th + tg) - tg));
        else GUI.BeginGroup(grid);
        bool inside = new Rect(0f, scrolls ? crestFigureScroll.y : 0f, grid.width, grid.height).Contains(Event.current.mousePosition);
        for (int i = 0; i < shown.Count; i++)
        {
            var rect = new Rect(i % Columns * (tw + tg), i / Columns * (th + tg), tw, th);
            if (inside && rect.Contains(Event.current.mousePosition)) hovered = shown[i];
            bool clicked = CrestTile(rect, shown[i] == draftCrest.Figure && !draftCrest.HasImage, null, out var inner);
            DrawCrestFigure(inner, shown[i]);
            if (!clicked) continue;
            draftCrest.Figure = shown[i];
            draftCrest.Image = CrestImage.None; // choosing a drawing puts the picture aside
            draftCrest.Normalize();
        }
        if (scrolls) GUI.EndScrollView();
        else GUI.EndGroup();

        var chosen = new Rect(body.x, body.yMax - chosenH, chosenH, chosenH);
        DrawSolidRect(chosen, ClassHighlight(draftCrest.HasImage ? 0.07f : 0.30f));
        DrawRectOutline(chosen, draftCrest.HasImage ? UiTheme.BorderColor : UiTheme.AccentColor, draftCrest.HasImage ? 1f : 2f);
        DrawCrestFigure(new Rect(chosen.x + 4f * s, chosen.y + 4f * s, chosenH - 8f * s, chosenH - 8f * s), draftCrest.Figure);
        float nameW = (body.width - chosenH) * 0.5f;
        UiTheme.FitLabel(new Rect(chosen.xMax + 10f * s, chosen.y, nameW - 10f * s, chosenH), draftCrest.HasImage ? Loc.T("Se usa tu imagen", "Using custom image")
            : Loc.IsEnglish ? $"Selected: {DisplayText.Of(draftCrest.Figure)}" : $"Elegida: {DisplayText.Of(draftCrest.Figure)}", classAccentStyle);
        if (hovered.HasValue) UiTheme.FitLabel(new Rect(chosen.xMax + nameW, chosen.y, nameW, chosenH), DisplayText.Of(hovered.Value), crestTileStyle);
    }

    void DrawCrestFigure(Rect rect, CrestFigure figure)
    {
        if (Event.current.type != EventType.Repaint) return;
        float side = Mathf.Round(Mathf.Min(rect.width, rect.height));
        var before = GUI.color;
        GUI.color = figure == draftCrest.Figure && !draftCrest.HasImage ? UiTheme.AccentColor : UiTheme.TextColor;
        GUI.DrawTexture(new Rect(Mathf.Round(rect.center.x - side * 0.5f), Mathf.Round(rect.center.y - side * 0.5f), side, side), CrestArt.Figure(figure, (int)side));
        GUI.color = before;
    }

    bool CrestChoice(Rect rect, string text, bool on)
    {
        if (on) DrawSolidRect(rect, ClassHighlight(0.35f));
        bool clicked = UiTheme.FitButton(rect, text, UiTheme.Button);
        if (on) DrawRectOutline(rect, UiTheme.AccentColor, 2f);
        return clicked;
    }

    void DrawCrestColors(Rect body, float s)
    {
        bool plain = draftCrest.Field == CrestField.Plain;
        var rows = new List<(string name, int chosen, Action<int> set, Func<int, bool> allowed)>
        {
            (Loc.T("Campo", "Field"), draftCrest.FieldColor, i => draftCrest.FieldColor = i, i => plain || i != draftCrest.SecondColor),
            (Loc.T("Segundo color", "Secondary"), draftCrest.SecondColor, i => draftCrest.SecondColor = i, i => i != draftCrest.FieldColor),
            (Loc.T("Figura", "Charge"), draftCrest.FigureColor, i => draftCrest.FigureColor = i, i => CrestRules.FigureColorAllowed(draftCrest, i)),
            (Loc.T("Borde", "Border"), draftCrest.BorderColor, i => draftCrest.BorderColor = i, i => true),
        };
        if (plain) rows.RemoveAt(1); // nothing of it shows
        float rowH = body.height / 4f;
        for (int row = 0; row < rows.Count; row++)
        {
            var (name, chosen, set, allowed) = rows[row];
            float y = body.y + row * rowH;
            string colorName = Loc.IsEnglish ? CrestColorNamesEn[chosen] : CrestColorNames[chosen];
            UiTheme.FitLabel(new Rect(body.x, y, body.width, 26f * s), $"{name}: {colorName}", classAccentStyle);
            int n = CrestTuning.Palette.Length, columns = n / 2;
            float gap = 6f * s, side = Mathf.Min((rowH - 34f * s - gap) * 0.5f, CrestSwatch * s), wide = Mathf.Min((body.width - gap * (columns - 1)) / columns, side * 2.2f);
            for (int i = 0; i < n; i++)
            {
                var rect = new Rect(body.x + i % columns * (wide + gap), y + 28f * s + i / columns * (side + gap), wide, side);
                bool ok = allowed(i), on = i == chosen;
                var color = CrestArt.ColorOf(i);
                if (!ok) color.a = 0.22f;
                DrawSolidRect(rect, color);
                DrawRectOutline(rect, on ? UiTheme.AccentColor : new Color(0f, 0f, 0f, 0.55f), on ? 3f : 1f);
                if (!ok && !on) // a colour the figure would vanish on
                {
                    GUI.Label(rect, "×", classCentreStyle);
                    continue;
                }
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    set(i);
                    draftCrest.Normalize();
                }
            }
        }
    }

    void DrawCrestImage(Rect body, float s, float gap)
    {
        float rowH = 38f * s, y = body.y, labelW = 150f * s;
        void Heading(string text)
        {
            UiTheme.FitLabel(new Rect(body.x, y, body.width, 26f * s), text, classAccentStyle);
            y += 30f * s;
        }

        Heading(Loc.T("Foto del canal", "Channel profile picture"));
        float platformW = 92f * s, fetchW = 150f * s;
        if (CrestChoice(new Rect(body.x, y, platformW, rowH), "Twitch", !crestChannelKick)) crestChannelKick = false;
        if (CrestChoice(new Rect(body.x + platformW + gap, y, platformW, rowH), "Kick", crestChannelKick)) crestChannelKick = true;
        float fieldX = body.x + (platformW + gap) * 2f;
        crestChannel = GUI.TextField(new Rect(fieldX, y, body.xMax - fieldX - fetchW - gap, rowH), crestChannel ?? "", TwitchChannelFieldMaxLength, UiTheme.Window);
        bool canFetch = crestPhoto == null && !string.IsNullOrWhiteSpace(crestChannel);
        if (UiTheme.FitButton(new Rect(body.xMax - fetchW, y, fetchW, rowH), crestPhoto != null ? Loc.T("Buscando…", "Fetching…") : Loc.T("Traer la foto", "Fetch picture"), canFetch ? UiTheme.Button : UiTheme.ButtonOff) && canFetch)
            FetchChannelPhoto();
        y += rowH + 18f * s;

        Heading(Loc.T("Imagen propia (PNG o JPG)", "Custom image (PNG or JPG)"));
        crestImagePath = GUI.TextField(new Rect(body.x, y, body.width - fetchW - gap, rowH), crestImagePath ?? "", 400, UiTheme.Window);
        bool canUse = !string.IsNullOrWhiteSpace(crestImagePath);
        if (UiTheme.FitButton(new Rect(body.xMax - fetchW, y, fetchW, rowH), Loc.T("Usar archivo", "Use file"), canUse ? UiTheme.Button : UiTheme.ButtonOff) && canUse)
            TakePicture(CrestImages.FromPath(crestImagePath));
        y += rowH + 4f * s;
        UiTheme.FitLabel(new Rect(body.x, y, body.width, 22f * s), Loc.T("Pega la ruta del archivo, o cópialo en la carpeta de escudos y elígelo acá.", "Paste the file path, or drop the image in the crests folder and pick it here."), classSmallStyle);
        y += 28f * s;
        if (UiTheme.FitButton(new Rect(body.x, y, 190f * s, rowH), Loc.T("Abrir la carpeta", "Open folder"), UiTheme.Button)) OpenCrestFolder();
        if (UiTheme.FitButton(new Rect(body.x + 190f * s + gap, y, 150f * s, rowH), Loc.T("Actualizar", "Refresh"), UiTheme.Button)) crestDropped = CrestImages.Dropped();
        y += rowH + gap;

        // The list takes what is left above the last two rows.
        float lastH = rowH + 34f * s;
        var list = new Rect(body.x, y, body.width, Mathf.Max(0f, body.yMax - lastH - y - gap));
        if (crestDropped != null && crestDropped.Count > 0 && list.height > 30f * s)
        {
            float itemH = 32f * s;
            var view = new Rect(0f, 0f, list.width - 20f, crestDropped.Count * (itemH + 4f * s));
            crestDroppedScroll = GUI.BeginScrollView(list, crestDroppedScroll, view);
            for (int i = 0; i < crestDropped.Count; i++)
                if (UiTheme.FitButton(new Rect(0f, i * (itemH + 4f * s), view.width, itemH), Path.GetFileName(crestDropped[i]), UiTheme.Button))
                    TakePicture(CrestImages.FromPath(crestDropped[i]));
            GUI.EndScrollView();
        }

        y = body.yMax - lastH;
        UiTheme.FitLabel(new Rect(body.x, y, body.width, 26f * s), crestImageStatus ?? "", classSmallStyle);
        y += 34f * s;
        UiTheme.FitLabel(new Rect(body.x, y, labelW, rowH), Loc.T("Cómo se usa", "Layout"), classAccentStyle);
        float bw = (body.width - labelW - gap * 2f) / 3f;
        bool has = !string.IsNullOrEmpty(draftCrest.ImageFile);
        var options = new[] { (CrestImage.Round, Loc.T("Redonda", "Medallion")), (CrestImage.WholeField, Loc.T("Todo el campo", "Full field")), (CrestImage.None, Loc.T("Sin imagen", "None")) };
        for (int i = 0; i < options.Length; i++)
        {
            var rect = new Rect(body.x + labelW + i * (bw + gap), y, bw, rowH);
            bool usable = has || options[i].Item1 == CrestImage.None;
            if (!usable) UiTheme.FitButton(rect, options[i].Item2, UiTheme.ButtonOff);
            else if (CrestChoice(rect, options[i].Item2, draftCrest.Image == options[i].Item1)) draftCrest.Image = options[i].Item1;
        }
    }

    static void OpenCrestFolder()
    {
        try
        {
            Directory.CreateDirectory(CrestImages.Folder);
            Application.OpenURL("file:///" + CrestImages.Folder.Replace('\\', '/'));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
    }
}
