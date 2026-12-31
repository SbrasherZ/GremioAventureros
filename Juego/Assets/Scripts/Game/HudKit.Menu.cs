using AdventurersGuild.Core;
using UnityEngine;

// The menus' pieces, in the same dress as the HUD (docs/borradores/hud, menu_r1..r6): window with a tilted title, slanted tabs
// and buttons, cards, tiles, a small paper and the text that opens over whatever the mouse is on. Laid out in pixels at
// interface scale 1 (Px); a window that does not fit the screen is drawn smaller, never cut.
public static partial class HudKit
{
    public enum Look { Blue, Gold, Dark, Red, Paper }

    static readonly Color CardBack = new Color(0.30f, 0.56f, 1f, 0.13f), CardOver = new Color(0.40f, 0.68f, 1f, 0.24f), CardPicked = new Color(1f, 0.78f, 0.24f, 0.20f);
    static readonly Color SideBack = new Color(0.02f, 0.045f, 0.14f, 0.62f), WellBack = new Color(0.02f, 0.05f, 0.15f, 0.72f);
    static readonly Color CardLine = new Color(0.435f, 0.863f, 1f, 0.55f);
    public static readonly Color PaperInk = new Color(0.23f, 0.15f, 0.07f), PaperDim = new Color(0.44f, 0.33f, 0.19f);
    const float TipWidth = 390f, ScrollBarRoom = 14f;

    static Matrix4x4 menuBefore = Matrix4x4.identity;
    static Rect menuRect;
    static string tipTitle, tipBody;
    static Vector2 tipAt;
    static Texture2D paper;
    static readonly Texture2D[] smiles = new Texture2D[3];

    static Vector2? mouseForTest; // on the screen, for captures
    static Vector2 Mouse => mouseForTest is Vector2 at ? GUIUtility.ScreenToGUIPoint(at) : Event.current.mousePosition;
    static bool Over(Rect r) => GUI.enabled && Event.current != null && r.Contains(Mouse);

    // ---- The window ----

    // The window in the middle of the screen, w × h. title null: the caller writes its own. Always closed by EndMenu.
    // room: the part of the screen it may use (all of it when null); size: under 1 while it opens.
    public static Rect BeginMenu(float w, float h, string title, out bool close, Texture crest = null, float dim = 0.5f, Rect? room = null, float size = 1f, bool back = false)
    {
        menuBefore = GUI.matrix;
        menuColour = GUI.color;
        tipBody = tipTitle = null;
        TakeRevealClick();
        float open = Opening(title ?? $"{w}x{h}"), slow = 1f - (1f - open) * (1f - open);
        if (dim > 0f) Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.08f, dim));
        float pw = Px(w), ph = Px(h), above = Px(26f);
        var into = room ?? new Rect(0f, 0f, Screen.width, Screen.height);
        float k = Mathf.Min(1f, (into.width - 16f) / (pw + above), (into.height - 12f) / (ph + above)) * size * Mathf.Lerp(0.94f, 1f, slow);
        GUI.color = new Color(menuColour.r, menuColour.g, menuColour.b, menuColour.a * Mathf.Lerp(0.2f, 1f, slow));
        if (k < 1f) GUIUtility.ScaleAroundPivot(new Vector2(k, k), into.center);
        var r = new Rect(Mathf.Round(into.x + (into.width - pw) * 0.5f), Mathf.Round(into.y + (into.height - ph + above * 0.6f) * 0.5f), pw, ph);
        Fill(r, new Color(0.035f, 0.078f, 0.21f, 0.5f)); // what is behind must not be read through it
        Window(r, Light);
        if (title != null)
        {
            float x = r.x - Px(12f);
            if (crest)
            {
                if (Painting) GUI.DrawTexture(new Rect(x, r.y - Px(24f), Px(46f), Px(46f)), crest, ScaleMode.ScaleToFit);
                x += Px(50f);
            }
            Tag(x, r.y - Px(20f), title, 25f, Gold, Ink);
        }
        close = EscKey(r, back);
        menuRect = r;
        return r;
    }

    public static void EndMenu()
    {
        if (menuRect.width > 0f) { DrawToast(menuRect); DrawReveal(menuRect); }
        DrawSparks();
        DrawTip();
        GUI.color = menuColour;
        GUI.matrix = menuBefore;
    }

    // Over the scene, with no window: only the texts of the mouse.
    public static void BeginOverlay()
    {
        menuBefore = GUI.matrix;
        menuColour = GUI.color;
        menuRect = default;
        tipBody = tipTitle = null;
    }

    public static void EndOverlay() => EndMenu();

    // A dial on paper: its track is pale ink.
    public static void PaperDial(Rect r, double share, Color c)
    {
        if (!Painting) return;
        Color prev = GUI.color;
        GUI.color = new Color(0.45f, 0.32f, 0.14f, 0.25f * prev.a);
        GUI.DrawTexture(r, Ring(1f));
        GUI.color = new Color(c.r, c.g, c.b, prev.a);
        GUI.DrawTexture(r, Ring((float)share));
        GUI.color = prev;
    }

    static bool EscKey(Rect window, bool back)
    {
        string word = back ? Loc.T("volver", "back") : Loc.T("cerrar", "close");
        float w = Px(48f) + Measure(word, 13f).x;
        var r = new Rect(window.xMax - w - Px(20f), window.y + Px(16f), w, Px(26f));
        float x = Key(r.x, r.center.y, "Esc", secondary: true);
        Text(new Rect(x, r.y, r.xMax - x + Px(10f), r.height), word, 13f, Over(r) ? Pale : White);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }

    // Slanted tabs from x; centre: x is their middle. Returns the one chosen.
    public static int Tabs(float x, float y, string[] labels, int selected, bool centre = false, float size = 14f)
    {
        float h = Px(size * 2.05f), gap = Px(6f), total = -gap;
        foreach (var l in labels) total += Measure(l, size).x + Px(28f) + gap;
        if (centre) x -= total * 0.5f;
        for (int i = 0; i < labels.Length; i++)
        {
            var r = new Rect(x, y, Measure(labels[i], size).x + Px(28f), h);
            bool click = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (click) selected = i;
            Feel(r, click);
            bool on = i == selected;
            Plate(r, on ? Gold : Over(r) ? new Color(0.25f, 0.47f, 0.93f, 0.8f) : new Color(0.07f, 0.17f, 0.42f, 0.85f), on ? Color.white : CardLine);
            Text(r, labels[i], size, on ? Ink : White, anchor: TextAnchor.MiddleCenter);
            x += r.width + gap;
        }
        return selected;
    }

    // ---- Buttons ----

    // After a click that puts something else under the mouse: the second click of a double one must not land on it.
    const float SettleSeconds = 0.4f;
    static float settledAt;
    public static bool Settling => Time.unscaledTime < settledAt;
    public static void Settle() => settledAt = Time.unscaledTime + SettleSeconds;

    static void Plate(Rect r, Color c, Color line)
    {
        if (!Painting) return;
        var before = Slanted(r, Slant);
        Fill(r, c);
        Fill(new Rect(r.x, r.y, r.width, r.height * 0.45f), new Color(1f, 1f, 1f, 0.10f * c.a));
        float t = Mathf.Max(1f, Px(2f));
        Fill(new Rect(r.x, r.yMax - t, r.width, t), line);
        GUI.matrix = before;
    }

    // A light that runs across what the mouse is on.
    static void Shine(Rect r)
    {
        float at = Frac(Now * 0.75f) * 1.5f - 0.25f, w = r.height * 0.5f;
        var before = Slanted(r, Slant);
        float x = r.x + at * r.width, from = Mathf.Max(r.x, x), to = Mathf.Min(r.xMax, x + w);
        if (to > from) Fill(new Rect(from, r.y, to - from, r.height), new Color(1f, 1f, 1f, 0.22f));
        GUI.matrix = before;
    }

    public static bool Button(Rect r, string text, Look look = Look.Blue, bool on = true, string key = null, float size = 15f)
    {
        bool was = GUI.enabled;
        GUI.enabled = was && on;
        bool click = GUI.Button(r, GUIContent.none, GUIStyle.none) && !Settling;
        bool lit = Over(r), live = GUI.enabled;
        Feel(r, click);
        GUI.enabled = was;
        if (!Painting) return click;
        Color c = look switch
        {
            Look.Gold => new Color(1f, 0.76f, 0.20f),
            Look.Dark => new Color(0.09f, 0.20f, 0.48f, 0.85f),
            Look.Red => new Color(0.66f, 0.13f, 0.20f),
            Look.Paper => new Color(0.84f, 0.71f, 0.46f),
            _ => new Color(0.18f, 0.37f, 0.86f),
        };
        Color ink = look == Look.Gold || look == Look.Paper ? Ink : White, line = look == Look.Dark ? CardLine : Color.white;
        if (lit) c = Color.Lerp(c, Color.white, 0.25f);
        bool down = lit && live && UnityEngine.InputSystem.Mouse.current?.leftButton.isPressed == true;
        if (down) r.y += Px(2f);
        if (!live) { c = new Color(0.16f, 0.24f, 0.42f, 0.55f); ink = new Color(Dim.r, Dim.g, Dim.b, 0.6f); line = new Color(CardLine.r, CardLine.g, CardLine.b, 0.25f); }
        Plate(r, c, line);
        if (lit && live) Shine(r);
        if (key == null)
        {
            Fit(r, text, size, ink, big: look != Look.Dark, anchor: TextAnchor.MiddleCenter, pad: 10f);
            return click;
        }
        float keyW = Mathf.Max(Px(23f), Measure(key, 14f).x + Px(12f)) + Px(9f), room = r.width - keyW - Px(24f);
        float w = Mathf.Min(room, Measure(text, size, look != Look.Dark).x), x = Mathf.Round(r.center.x - (keyW + w) * 0.5f);
        x = Key(x, r.center.y - Px(1f), key, secondary: look != Look.Blue || !live);
        Fit(new Rect(x, r.y, w + Px(2f), r.height), text, size, ink, big: look != Look.Dark);
        return click;
    }

    // − value +; returns the step asked, −1, 0 or 1.
    public static int Stepper(Rect r, string value, bool less = true, bool more = true, float size = 18f)
    {
        float b = Mathf.Min(r.height * 1.15f, Px(36f));
        int step = 0;
        if (Button(new Rect(r.x, r.y, b, r.height), "−", Look.Blue, less, size: 17f)) step = -1;
        Fit(new Rect(r.x + b, r.y, r.width - b * 2f, r.height), value, size, White, big: true, anchor: TextAnchor.MiddleCenter, pad: 6f);
        if (Button(new Rect(r.xMax - b, r.y, b, r.height), "+", Look.Blue, more, size: 24f)) step = 1;
        return step;
    }

    // ---- Text ----

    // On one line, smaller if it does not fit; past that, cut with an ellipsis.
    public static void Fit(Rect r, string text, float size, Color color, bool big = false, TextAnchor anchor = TextAnchor.MiddleLeft, float pad = 0f)
    {
        if (!Painting || string.IsNullOrEmpty(text)) return;
        float room = r.width - Px(pad) * 2f, w = Measure(text, size, big).x;
        if (w > room && room > 1f)
        {
            float smaller = Mathf.Max(size * 0.72f, 10f);
            size = Mathf.Max(smaller, size * room / w);
            if (text.IndexOf('<') < 0)
                while (text.Length > 4 && Measure(text, size, big).x > room + 1f) text = text.Substring(0, text.Length - 2).TrimEnd('…', ' ', ',') + "…";
        }
        Text(new Rect(r.x + Px(pad), r.y, room, r.height), text, size, color, big, anchor);
    }

    // A cyan heading with its line; returns the y below it.
    public static float Heading(float x, float y, float w, string text)
    {
        Fit(new Rect(x, y, w, Px(22f)), text, 15.5f, Light, big: true);
        Fill(new Rect(x, y + Px(24f), w, Mathf.Max(1f, Px(1f))), new Color(Light.r, Light.g, Light.b, 0.45f));
        return y + Px(33f);
    }

    // A dim label and its value on one line, or on as many as the value asks; returns the y below it.
    public static float Fact(float x, float y, float w, string label, string value, Color? color = null, float labelW = 92f)
    {
        float lw = Px(labelW), h = Mathf.Max(Px(20f), Height(value, 14f, w - lw));
        Fit(new Rect(x, y, lw - Px(6f), Px(20f)), label, 13f, Dim);
        Text(new Rect(x + lw, y, w - lw, h), value, 14f, color ?? White, anchor: TextAnchor.UpperLeft, wrap: true);
        return y + h + Px(3f);
    }

    // Wrapped text; returns the y below it.
    public static float Note(float x, float y, float w, string text, Color? color = null, float size = 13f)
    {
        if (string.IsNullOrEmpty(text)) return y;
        float h = Height(text, size, w);
        Text(new Rect(x, y, w, h), text, size, color ?? Dim, anchor: TextAnchor.UpperLeft, wrap: true);
        return y + h + Px(3f);
    }

    // ---- Cards ----

    public static void Card(Rect r, Color? line = null, Color? back = null)
    {
        if (!Painting) return;
        Fill(r, back ?? CardBack);
        float t = Mathf.Max(1f, Px(2f));
        Fill(new Rect(r.x, r.yMax - t, r.width, t), line ?? CardLine);
    }

    // The detail at the right of a page: darker, with a gold edge.
    public static void Side(Rect r)
    {
        Fill(r, SideBack);
        Fill(new Rect(r.x, r.y, Mathf.Max(1f, Px(2f)), r.height), Gold);
    }

    // A card that can be picked.
    public static bool Pick(Rect r, bool selected, bool on = true)
    {
        bool click = GUI.Button(r, GUIContent.none, GUIStyle.none);
        if (on) Feel(r, click);
        Card(r, selected ? Gold : CardLine, selected ? CardPicked : on && Over(r) ? CardOver : CardBack);
        return click;
    }

    // The dark square a thing sits in, with its count.
    public static void Well(Rect r, Texture icon, string count = null, Color? edge = null, float alpha = 1f, string name = null)
    {
        if (!Painting) return;
        Fill(r, WellBack);
        Outline(r, edge ?? new Color(Light.r, Light.g, Light.b, 0.35f));
        float inset = r.width * 0.10f;
        if (icon)
        {
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * prev.a);
            GUI.DrawTexture(new Rect(r.x + inset, r.y + inset, r.width - inset * 2f, r.height - inset * 2f), icon, ScaleMode.ScaleToFit);
            GUI.color = prev;
        }
        else if (!string.IsNullOrEmpty(name)) Text(r, name.Substring(0, 1), 40f, new Color(Dim.r, Dim.g, Dim.b, 0.5f * alpha), big: true, anchor: TextAnchor.MiddleCenter);
        if (count != null) Text(new Rect(r.x, r.yMax - Px(19f), r.width - Px(4f), Px(18f)), count, 13f, White, big: true, anchor: TextAnchor.MiddleRight, outline: true);
    }

    public static void Outline(Rect r, Color c, float thick = 1f)
    {
        float t = Mathf.Max(1f, Px(thick));
        Fill(new Rect(r.x, r.y, r.width, t), c);
        Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
        Fill(new Rect(r.x, r.y, t, r.height), c);
        Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
    }

    // A thing to choose: its picture, its name and a line of gold under it (a price, a count). corner: small, at the top.
    public static bool Tile(Rect r, Texture icon, string name, string foot, string corner, bool selected, Color? cornerColor = null, float alpha = 1f)
    {
        bool click = Pick(r, selected);
        if (!Painting) return click;
        float textH = Px(foot == null ? 24f : 44f), side = Mathf.Min(r.width - Px(16f), r.height - textH - Px(14f));
        var pic = new Rect(r.center.x - side * 0.5f, r.y + Px(9f), side, side);
        if (Over(r)) pic = new Rect(pic.x - side * 0.05f, pic.y - side * 0.07f, side * 1.1f, side * 1.1f); // it comes up to the hand
        if (icon)
        {
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * prev.a);
            GUI.DrawTexture(pic, icon, ScaleMode.ScaleToFit);
            GUI.color = prev;
        }
        else if (!string.IsNullOrEmpty(name)) Text(pic, name.Substring(0, 1), 40f, new Color(Dim.r, Dim.g, Dim.b, 0.5f * alpha), big: true, anchor: TextAnchor.MiddleCenter); // no picture yet
        var under = new Rect(r.x + Px(4f), r.yMax - textH - Px(1f), r.width - Px(8f), Px(22f));
        if (Measure(name ?? "", 13f).x * 0.86f <= under.width || name.IndexOf(' ') < 0) Fit(under, name, 13f, White, anchor: TextAnchor.MiddleCenter, pad: 1f);
        else
        {
            // Two short lines, split at the space nearest the middle.
            int cut = -1;
            for (int i = 1; i < name.Length; i++) if (name[i] == ' ' && (cut < 0 || Mathf.Abs(i - name.Length / 2) < Mathf.Abs(cut - name.Length / 2))) cut = i;
            Fit(new Rect(under.x, under.y - Px(9f), under.width, Px(16f)), name.Substring(0, cut), 12f, White, anchor: TextAnchor.MiddleCenter);
            Fit(new Rect(under.x, under.y + Px(5f), under.width, Px(16f)), name.Substring(cut + 1), 12f, White, anchor: TextAnchor.MiddleCenter);
        }
        if (foot != null) Fit(new Rect(r.x, r.yMax - Px(25f), r.width, Px(22f)), foot, 14.5f, Pale, big: true, anchor: TextAnchor.MiddleCenter, pad: 5f);
        if (corner != null) Text(new Rect(r.x + Px(6f), r.y + Px(3f), r.width, Px(17f)), corner, 11.5f, cornerColor ?? Good);
        return click;
    }

    // A small figure: what it is at the left, how much at the right, in big letters.
    public static void Figure(Rect r, string label, string value, string note = null, Color? color = null)
    {
        Card(r);
        Fit(new Rect(r.x, r.y, r.width * 0.55f, r.height), label, 14f, Dim, pad: 12f);
        bool two = !string.IsNullOrEmpty(note);
        Fit(new Rect(r.x + r.width * 0.42f, r.y + (two ? Px(4f) : 0f), r.width * 0.58f, two ? r.height * 0.55f : r.height), value, 20f, color ?? White, big: true, anchor: TextAnchor.MiddleRight, pad: 12f);
        if (two) Fit(new Rect(r.x + r.width * 0.30f, r.yMax - Px(21f), r.width * 0.70f, Px(17f)), note, 11.5f, Dim, anchor: TextAnchor.MiddleRight, pad: 12f);
    }

    // A diamond, full or only its line.
    public static void Diamond(Vector2 centre, float side, Color c, bool full = true)
    {
        if (!Painting) return;
        var before = GUI.matrix;
        GUIUtility.RotateAroundPivot(45f, centre);
        var r = new Rect(centre.x - side * 0.5f, centre.y - side * 0.5f, side, side);
        if (full) Fill(r, c);
        else Outline(r, c);
        GUI.matrix = before;
    }

    // ---- Rank, mood, paper ----

    static readonly Color[] RankInks =
    {
        new Color(0.37f, 0.86f, 0.55f), new Color(0.40f, 0.82f, 0.95f), new Color(0.42f, 0.60f, 1f), new Color(0.72f, 0.52f, 1f),
        new Color(1f, 0.62f, 0.25f), new Color(1f, 0.38f, 0.42f), new Color(1f, 0.82f, 0.28f),
    };
    public static Color RankColor(Rank rank) => RankInks[Mathf.Clamp((int)rank, 0, RankInks.Length - 1)];

    public static void Badge(Rect r, Rank rank)
    {
        if (!Painting) return;
        var before = Slanted(r, -0.14f);
        Fill(r, RankColor(rank));
        GUI.matrix = before;
        Text(r, rank.ToString(), r.height / UiTheme.Scale * 0.66f, Ink, big: true, anchor: TextAnchor.MiddleCenter);
    }

    // mood: −1 unhappy, 0 so so, 1 fine.
    public static void Smile(Rect r, int mood)
    {
        if (!Painting) return;
        int i = Mathf.Clamp(mood, -1, 1) + 1;
        if (!smiles[i])
        {
            Color c = i == 0 ? Danger : i == 1 ? Gold : Good, ink = Ink;
            smiles[i] = Paint(64, 64, (x, y) =>
            {
                float dx = x - 31.5f, dy = y - 31.5f, a = Mathf.Clamp01(31f - Mathf.Sqrt(dx * dx + dy * dy));
                float eye = Mathf.Sqrt((Mathf.Abs(dx) - 11f) * (Mathf.Abs(dx) - 11f) + (dy - 8f) * (dy - 8f)) - 4.5f;
                float bend = i == 1 ? 0f : (i == 2 ? 1f : -1f) * (dx * dx - 100f) / 26f;
                float mouth = Mathf.Max(Mathf.Abs(dy + 11f - bend) - 2.6f, Mathf.Abs(dx) - 14f);
                var k = Color.Lerp(ink, c, Mathf.Clamp01(Mathf.Min(eye, mouth) + 0.5f));
                k.a = a;
                return k;
            });
        }
        GUI.DrawTexture(r, smiles[i]);
    }

    public static void Paper(Rect r)
    {
        if (!Painting) return;
        if (!paper) paper = Paint(64, 64, (x, y) =>
        {
            float dx = (x - 31.5f) / 32f, dy = (y - 38f) / 32f;
            return Color.Lerp(new Color(0.985f, 0.937f, 0.81f), new Color(0.885f, 0.79f, 0.575f), Mathf.Clamp01((dx * dx + dy * dy) * 0.55f));
        });
        Fill(new Rect(r.x + Px(5f), r.y + Px(6f), r.width, r.height), new Color(0f, 0f, 0f, 0.35f));
        GUI.DrawTexture(r, paper);
        Outline(r, new Color(0.55f, 0.38f, 0.16f, 0.7f), 1f);
    }

    // ---- Scrolling ----

    // Leaves room for the bar; inner is the area to draw in, from 0,0. Its height comes from the last pass.
    public static Vector2 BeginScroll(Rect view, Vector2 at, float height, out Rect inner)
    {
        inner = new Rect(0f, 0f, view.width - Px(ScrollBarRoom), Mathf.Max(height, 1f));
        GUISkin skin = UiTheme.Skin ? UiTheme.Skin : GUI.skin;
        return GUI.BeginScrollView(view, at, inner, false, false, GUIStyle.none, skin.verticalScrollbar);
    }

    // ---- The text over what the mouse is on ----

    public static bool Hovered(Rect r) => Painting && r.Contains(Mouse);

    public static void Tip(Rect r, string title, string body)
    {
        if (!Painting || !r.Contains(Mouse) || string.IsNullOrEmpty(title) && string.IsNullOrEmpty(body)) return;
        tipTitle = title;
        tipBody = body;
        tipAt = GUIUtility.GUIToScreenPoint(Mouse);
    }

    static void DrawTip()
    {
        if (!Painting || tipTitle == null && tipBody == null) return;
        var at = GUIUtility.ScreenToGUIPoint(tipAt);
        TipBox(at, tipTitle, tipBody);
        tipTitle = tipBody = null;
    }

    public static void TipBox(Vector2 at, string title, string body, float width = TipWidth)
    {
        float pad = Px(14f), max = Px(width) - pad * 2f;
        float titleH = string.IsNullOrEmpty(title) ? 0f : Height(title, 16.5f, max, true) + Px(4f);
        float bodyH = string.IsNullOrEmpty(body) ? 0f : Height(body, 13.5f, max);
        float w = Mathf.Min(max, Mathf.Max(Measure(title, 16.5f, true).x, Style(13.5f).CalcSize(new GUIContent(body ?? "")).x) + Px(4f)) + pad * 2f;
        if (body != null && Height(body, 13.5f, w - pad * 2f) > bodyH + 1f) w = max + pad * 2f;
        float h = titleH + bodyH + pad * 1.6f;
        float x = at.x + Px(18f), y = at.y + Px(14f);
        if (x + w > Screen.width - 6f) x = at.x - w - Px(12f);
        y = Mathf.Clamp(y, 6f, Mathf.Max(6f, Screen.height - h - 6f));
        var r = new Rect(Mathf.Max(6f, x), y, w, h);
        Fill(new Rect(r.x + Px(4f), r.y + Px(5f), r.width, r.height), new Color(0f, 0f, 0f, 0.4f));
        Fill(r, new Color(0.03f, 0.065f, 0.18f, 0.985f));
        Outline(r, Light);
        Text(new Rect(r.x + pad, r.y + pad * 0.7f, max, titleH), title, 16.5f, Pale, big: true, anchor: TextAnchor.UpperLeft, wrap: true);
        Text(new Rect(r.x + pad, r.y + pad * 0.7f + titleH, w - pad * 2f, bodyH), body, 13.5f, White, anchor: TextAnchor.UpperLeft, wrap: true);
    }
}
