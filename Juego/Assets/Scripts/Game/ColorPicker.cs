using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Free colour picker (IMGUI, laid out with GUILayout inside any window): hue x saturation square, brightness bar,
// a #RRGGBB field synced both ways, a preview swatch and the last colours used. One instance per edited colour.
// Used by the character creator (hair); meant for every crafted dyeable piece too (the tailor's table, when it exists).
public sealed class ColorPicker
{
    const float SquareSize = 150f;
    const float BarWidth = 20f;
    const float Gap = 8f;
    const float FieldWidth = 92f;
    const float SwatchSize = 22f;
    const float PreviewHeight = 30f;
    const int TextureSize = 48;    // square and bar are drawn bilinear from this many texels a side
    const int RecentMax = 8;
    const string RecentKey = "ColorPicker.Recent"; // PlayerPrefs: shared by every picker and every character

    float hue, sat, val;
    uint rgb = 0xFFFFFFFFu;        // what the field and the textures show; impossible value forces the first sync
    string hexText = "";
    bool hexBad;
    Texture2D square, bar;
    float squareV = -1f, barH = -1f, barS = -1f;

    static List<uint> recent;

    // Draws the picker and returns true when the user changed the colour (it is then written into colour; alpha kept).
    public bool Draw(ref Color colour, float scale)
    {
        uint wanted = ColorCode.Pack(colour.r, colour.g, colour.b);
        if (wanted != rgb) // set from outside (palette swatch, random, reset): follow it
        {
            rgb = wanted;
            (hue, sat, val) = ColorCode.RgbToHsv(colour.r, colour.g, colour.b);
            hexText = ColorCode.ToHex(rgb);
            hexBad = false;
        }

        bool changed = false, typedColour = false;
        uint? picked = null;
        float sq = Mathf.Round(SquareSize * scale);
        float gap = Mathf.Round(Gap * scale);

        GUILayout.BeginHorizontal();
        Rect sqRect = GUILayoutUtility.GetRect(sq, sq, GUILayout.Width(sq), GUILayout.Height(sq));
        GUILayout.Space(gap);
        Rect barRect = GUILayoutUtility.GetRect(Mathf.Round(BarWidth * scale), sq, GUILayout.Width(Mathf.Round(BarWidth * scale)), GUILayout.Height(sq));
        GUILayout.Space(gap);

        if (Drag(sqRect, out Vector2 p)) { hue = p.x; sat = 1f - p.y; changed = true; }
        if (Drag(barRect, out Vector2 q)) { val = 1f - q.y; changed = true; }
        if (Event.current.type == EventType.Repaint)
        {
            GUI.DrawTexture(sqRect, SquareTexture());
            GUI.DrawTexture(barRect, BarTexture());
            Color mark = val > 0.5f ? Color.black : Color.white;
            Frame(new Rect(sqRect.x + hue * sqRect.width - 4f, sqRect.y + (1f - sat) * sqRect.height - 4f, 8f, 8f), mark);
            Frame(new Rect(barRect.x - 2f, barRect.y + (1f - val) * barRect.height - 2f, barRect.width + 4f, 4f), mark);
        }

        GUILayout.BeginVertical();
        GUILayout.Label("Código", UiTheme.WindowSmall);
        string typed = GUILayout.TextField(hexText, 7, UiTheme.Window, GUILayout.Width(Mathf.Round(FieldWidth * scale)));
        if (typed != hexText)
        {
            hexText = typed;
            hexBad = !ColorCode.TryParseHex(typed, out uint parsed);
            if (!hexBad)
            {
                var (r, g, b) = ColorCode.Unpack(parsed);
                (hue, sat, val) = ColorCode.RgbToHsv(r, g, b);
                colour = new Color(r, g, b, colour.a);
                rgb = parsed; // the text stays as typed; the square follows
                typedColour = true;
            }
        }
        if (hexBad)
        {
            var prev = GUI.contentColor;
            GUI.contentColor = UiTheme.WarningColor;
            GUILayout.Label("Usa #RRGGBB", UiTheme.WindowSmall);
            GUI.contentColor = prev;
        }
        Rect preview = GUILayoutUtility.GetRect(Mathf.Round(FieldWidth * scale), Mathf.Round(PreviewHeight * scale),
            GUILayout.Width(Mathf.Round(FieldWidth * scale)), GUILayout.Height(Mathf.Round(PreviewHeight * scale)));
        Swatch(preview, colour, false);
        GUILayout.EndVertical();
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        var recentList = Recent();
        if (recentList.Count > 0)
        {
            GUILayout.Label("Últimos usados", UiTheme.WindowSmall);
            float sw = Mathf.Round(SwatchSize * scale);
            GUILayout.BeginHorizontal();
            foreach (uint c in recentList)
            {
                Rect r = GUILayoutUtility.GetRect(sw, sw, GUILayout.Width(sw), GUILayout.Height(sw));
                var (cr, cg, cb) = ColorCode.Unpack(c);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                    picked = c;
                Swatch(r, new Color(cr, cg, cb), c == rgb);
                GUILayout.Space(Mathf.Round(4f * scale));
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        // No early returns above: GUILayout groups must close in every event.
        if (picked.HasValue)
        {
            var (pr, pg, pb) = ColorCode.Unpack(picked.Value);
            colour = new Color(pr, pg, pb, colour.a);
            return true; // the sync at the top of the next Draw moves square, bar and field
        }
        if (typedColour) return true;
        if (!changed) return false;
        var (nr, ng, nb) = ColorCode.HsvToRgb(hue, sat, val);
        colour = new Color(nr, ng, nb, colour.a);
        rgb = ColorCode.Pack(nr, ng, nb);
        hexText = ColorCode.ToHex(rgb);
        hexBad = false;
        return true;
    }

    // Call when a colour is committed (character created, piece crafted): it goes first in «Últimos usados».
    public static void Remember(Color colour)
    {
        uint c = ColorCode.Pack(colour.r, colour.g, colour.b);
        var list = Recent();
        list.Remove(c);
        list.Insert(0, c);
        if (list.Count > RecentMax) list.RemoveRange(RecentMax, list.Count - RecentMax);
        PlayerPrefs.SetString(RecentKey, string.Join(" ", list.ConvertAll(ColorCode.ToHex)));
    }

    static List<uint> Recent()
    {
        if (recent != null) return recent;
        recent = new List<uint>(RecentMax);
        foreach (string code in PlayerPrefs.GetString(RecentKey, "").Split(' '))
            if (ColorCode.TryParseHex(code, out uint c) && recent.Count < RecentMax) recent.Add(c);
        return recent;
    }

    // Mouse down inside rect grabs it; dragging keeps reporting (clamped) until release. pos is 0..1 from the top-left.
    static bool Drag(Rect rect, out Vector2 pos)
    {
        int id = GUIUtility.GetControlID(FocusType.Passive, rect);
        var e = Event.current;
        pos = default;
        bool grab = e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition);
        if (grab) GUIUtility.hotControl = id;
        else if (GUIUtility.hotControl == id && e.type == EventType.MouseUp) { GUIUtility.hotControl = 0; e.Use(); return false; }
        if (!grab && !(GUIUtility.hotControl == id && e.type == EventType.MouseDrag)) return false;
        pos = new Vector2(Mathf.Clamp01((e.mousePosition.x - rect.x) / rect.width), Mathf.Clamp01((e.mousePosition.y - rect.y) / rect.height));
        e.Use();
        return true;
    }

    Texture2D SquareTexture()
    {
        if (square && Mathf.Approximately(squareV, val)) return square;
        square ??= NewTexture(TextureSize, TextureSize);
        var px = new Color[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        for (int x = 0; x < TextureSize; x++)
        {
            var (r, g, b) = ColorCode.HsvToRgb(x / (TextureSize - 1f), y / (TextureSize - 1f), val);
            px[y * TextureSize + x] = new Color(r, g, b); // texture rows go up, the square's saturation goes up too
        }
        square.SetPixels(px);
        square.Apply();
        squareV = val;
        return square;
    }

    Texture2D BarTexture()
    {
        if (bar && Mathf.Approximately(barH, hue) && Mathf.Approximately(barS, sat)) return bar;
        bar ??= NewTexture(1, TextureSize);
        for (int y = 0; y < TextureSize; y++)
        {
            var (r, g, b) = ColorCode.HsvToRgb(hue, sat, y / (TextureSize - 1f));
            bar.SetPixel(0, y, new Color(r, g, b));
        }
        bar.Apply();
        barH = hue;
        barS = sat;
        return bar;
    }

    static Texture2D NewTexture(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false)
    {
        hideFlags = HideFlags.HideAndDontSave,
        wrapMode = TextureWrapMode.Clamp,
        filterMode = FilterMode.Bilinear,
    };

    static void Swatch(Rect r, Color c, bool selected)
    {
        if (Event.current.type != EventType.Repaint) return;
        var prev = GUI.color;
        GUI.color = selected ? UiTheme.AccentColor : UiTheme.BorderColor;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        float border = selected ? 2f : 1f;
        GUI.color = new Color(c.r, c.g, c.b, 1f);
        GUI.DrawTexture(new Rect(r.x + border, r.y + border, r.width - border * 2f, r.height - border * 2f), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    static void Frame(Rect r, Color c)
    {
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.y, 1f, r.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.xMax - 1f, r.y, 1f, r.height), Texture2D.whiteTexture);
        GUI.color = prev;
    }
}
