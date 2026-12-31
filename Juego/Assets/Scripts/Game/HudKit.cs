using System.Collections.Generic;
using System.Text.RegularExpressions;
using AdventurersGuild.Core;
using UnityEngine;

// The pieces of the HUD chosen by the author on 2026-12-28 (docs/borradores/hud, style 6: anime shapes and lettering, isekai
// glass and light), shared by the guild and the fights: slanted dark glass with a line of light under it, slanted bars, yellow
// key caps, round faces inside a ring, and the band of a new level. Sizes are pixels at interface scale 1; the caller gives
// rectangles already scaled (HudKit.Px).
public static partial class HudKit
{
    public static readonly Color Light = new Color(0.435f, 0.863f, 1f);
    public static readonly Color Gold = new Color(1f, 0.784f, 0.239f);
    public static readonly Color Danger = new Color(1f, 0.365f, 0.424f);
    public static readonly Color Good = new Color(0.373f, 0.863f, 0.549f);
    public static readonly Color Ink = new Color(0.095f, 0.133f, 0.31f);
    public static readonly Color White = new Color(0.95f, 0.98f, 1f);
    public static readonly Color Dim = new Color(0.70f, 0.79f, 0.93f);
    public static readonly Color Pale = new Color(1f, 0.85f, 0.41f); // gold lettering
    static readonly Color Track = new Color(0.035f, 0.078f, 0.21f, 0.82f);
    static readonly Color TrackEdge = new Color(0.80f, 0.95f, 1f, 0.75f);

    const float Slant = -0.25f, BarSlant = -0.45f;
    const int DiscSize = 96, RingSteps = 48;

    static Font black, medium;
    static Texture2D glass, soft, disc, circle;
    static readonly Texture2D[] rings = new Texture2D[RingSteps + 1];
    static readonly Dictionary<(int size, bool big, TextAnchor anchor, bool wrap), GUIStyle> styles = new Dictionary<(int, bool, TextAnchor, bool), GUIStyle>();
    static readonly GUIContent probe = new GUIContent();

    public static float Px(float v) => Mathf.Round(v * UiTheme.Scale);
    static bool Painting => Event.current != null && Event.current.type == EventType.Repaint;

    // ---- Lettering ----

    public static Font Black => black ? black : black = Resources.Load<Font>("Interfaz/Kanit-BlackItalic");
    public static Font Medium => medium ? medium : medium = Resources.Load<Font>("Interfaz/Kanit-Medium");

    public static GUIStyle Style(float size, bool big = false, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false)
    {
        int font = Mathf.Max(1, Mathf.RoundToInt(size * UiTheme.Scale));
        var key = (font, big, anchor, wrap);
        if (styles.TryGetValue(key, out var st) && st.font) return st;
        st = new GUIStyle
        {
            font = big ? Black : Medium, fontSize = font, alignment = anchor, wordWrap = wrap, richText = true,
            clipping = TextClipping.Overflow,
        };
        st.normal.textColor = Color.white;
        styles[key] = st;
        return st;
    }

    // Money written by Currency.Format becomes coins. outline: over the bare scene, with no glass behind.
    public static void Text(Rect r, string text, float size, Color color, bool big = false, TextAnchor anchor = TextAnchor.MiddleLeft, bool outline = false, bool wrap = false)
    {
        if (!Painting || string.IsNullOrEmpty(text)) return;
        var st = Style(size, big, anchor, wrap);
        Color prev = GUI.color;
        if (outline)
        {
            GUI.color = new Color(0.03f, 0.06f, 0.16f, 0.62f * color.a * prev.a);
            float d = Mathf.Max(1f, 1.2f * UiTheme.Scale);
            for (int i = 0; i < 4; i++)
                CoinIcons.Label(new Rect(r.x + (i < 2 ? d : -d), r.y + (i % 2 == 0 ? d : -d), r.width, r.height), text, st);
        }
        GUI.color = new Color(color.r, color.g, color.b, color.a * prev.a);
        CoinIcons.Label(r, text, st);
        GUI.color = prev;
    }

    public static Vector2 Measure(string text, float size, bool big = false)
    {
        probe.text = CoinIcons.TextForMeasure(text ?? "", true);
        return Style(size, big).CalcSize(probe);
    }

    public static float Height(string text, float size, float width, bool big = false)
    {
        probe.text = CoinIcons.TextForMeasure(text ?? "", true);
        return Style(size, big, TextAnchor.UpperLeft, wrap: true).CalcHeight(probe, width);
    }

    // ---- Shapes ----

    public static void Fill(Rect r, Color c)
    {
        if (!Painting) return;
        Color prev = GUI.color;
        GUI.color = new Color(c.r, c.g, c.b, c.a * prev.a);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = prev;
    }

    static Matrix4x4 Slanted(Rect r, float slant)
    {
        var before = GUI.matrix;
        var shear = Matrix4x4.identity;
        shear.m01 = slant;
        GUI.matrix = Matrix4x4.identity;
        Vector3 pivot = GUIUtility.GUIToScreenPoint(r.center); // the matrix acts outside any scroll or group
        GUI.matrix = before * Matrix4x4.Translate(pivot) * shear * Matrix4x4.Translate(-pivot);
        return before;
    }

    // Dark glass leaning right, with its line of light. lean false: upright, for a wide window whose text must not leave it.
    public static void Glass(Rect r, Color line, float alpha = 1f, bool lean = true)
    {
        if (!Painting) return;
        EnsureTextures();
        Color prev = GUI.color;
        var before = GUI.matrix;
        if (lean) Slanted(r, Slant);
        GUI.color = new Color(1f, 1f, 1f, alpha * prev.a);
        GUI.DrawTexture(r, glass);
        float t = Mathf.Max(1f, Px(2f)), glow = Px(8f);
        GUI.color = new Color(line.r, line.g, line.b, 0.55f * alpha * prev.a);
        GUI.DrawTexture(new Rect(r.x, r.yMax - glow * 0.5f, r.width, glow), soft);
        GUI.color = new Color(line.r, line.g, line.b, line.a * alpha * prev.a);
        GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
        GUI.matrix = before;
        GUI.color = prev;
    }

    // A wide window of glass: light above and below.
    public static void Window(Rect r, Color line)
    {
        Fill(r, new Color(0.035f, 0.078f, 0.21f, 0.55f));
        Glass(r, line, 1f, lean: false);
        Fill(new Rect(r.x, r.y, r.width, Mathf.Max(1f, Px(2f))), line);
    }

    // A tilted solid label (a name or a heading) in the big lettering; returns its width.
    public static float Tag(float x, float y, string text, float size, Color back, Color ink)
    {
        float w = Measure(text, size, true).x + Px(size * 1.3f), h = Px(size * 1.5f);
        if (!Painting) return w;
        var r = new Rect(x, y, w, h);
        var before = GUI.matrix;
        GUIUtility.RotateAroundPivot(-2f, r.center);
        Fill(r, back);
        Text(r, text, size, ink, big: true, anchor: TextAnchor.MiddleCenter);
        GUI.matrix = before;
        return w;
    }

    public static void Bar(Rect r, float share, Color fill, Color? edge = null)
    {
        if (!Painting) return;
        var before = Slanted(r, BarSlant);
        float e = Mathf.Max(1f, Mathf.Round(UiTheme.Scale));
        Fill(r, edge ?? TrackEdge);
        var inner = new Rect(r.x + e, r.y + e, r.width - e * 2f, r.height - e * 2f);
        Fill(inner, new Color(Track.r, Track.g, Track.b, 1f));
        float w = inner.width * Mathf.Clamp01(share);
        if (w > 0.5f)
        {
            Fill(new Rect(inner.x, inner.y, w, inner.height), fill);
            Fill(new Rect(inner.x, inner.y, w, Mathf.Max(1f, inner.height * 0.38f)), new Color(1f, 1f, 1f, 0.32f));
        }
        GUI.matrix = before;
    }

    // Yellow key cap; returns the x where its label starts.
    public static float Key(float x, float centreY, string key, bool secondary = false)
    {
        float h = Px(23f), w = Mathf.Max(h, Measure(key, 14f).x + Px(12f));
        if (Painting)
        {
            var r = new Rect(x, centreY - h * 0.5f, w, h);
            var before = GUI.matrix;
            GUIUtility.RotateAroundPivot(-4f, r.center);
            Fill(new Rect(r.x, r.y + Px(2f), r.width, r.height), secondary ? new Color(0.50f, 0.58f, 0.77f) : new Color(0.66f, 0.46f, 0.03f));
            Fill(r, secondary ? new Color(0.87f, 0.96f, 1f) : Gold);
            Text(r, key, 14f, Ink, anchor: TextAnchor.MiddleCenter);
            GUI.matrix = before;
        }
        return x + w + Px(9f);
    }

    // A key and what it does on its own glass, centred on cx; returns the bottom. key null: a plain line.
    public static float ActionWidth(string key, string label) =>
        Px(13f) + (key == null ? 0f : Mathf.Max(Px(23f), Measure(key, 14f).x + Px(12f)) + Px(9f)) + Measure(label, 16f).x + Px(18f);

    public static float Action(float cx, float y, string key, string label, Color? line = null)
    {
        float h = Px(33f), pad = Px(13f);
        float w = ActionWidth(key, label);
        var r = new Rect(Mathf.Round(cx - w * 0.5f), y, w, h);
        Glass(r, line ?? Light);
        float x = r.x + pad;
        if (key != null) x = Key(x, r.center.y - Px(1f), key);
        Text(new Rect(x, r.y, r.xMax - x, r.height - Px(2f)), label, 16f, White);
        return r.yMax;
    }

    static readonly Regex promptKey = new Regex(@"^(?:(?<hold>Mantén|Hold) |Pulsa |Press |\[)?(?<key>[A-Z]|Esc)(?:\]|:| para| to)\s+(?<what>.+)$");

    // The prompts the game writes as a sentence («Mantén E para juntar», «[E] Usar…», «E: subir») as a key and its action.
    public static float Prompt(float cx, float y, string sentence)
    {
        var m = promptKey.Match(sentence);
        if (!m.Success) return Action(cx, y, null, sentence);
        string what = m.Groups["what"].Value;
        what = m.Groups["hold"].Success ? Loc.T("Mantén para ", "Hold to ") + what : char.ToUpper(what[0]) + what.Substring(1);
        return Action(cx, y, m.Groups["key"].Value, what);
    }

    // A slanted slot of the action bars, with its key above the corner.
    public static void Slot(Rect r, string key, Color line, float alpha = 1f)
    {
        if (!Painting) return;
        Glass(r, line, alpha);
        if (key != null) Text(new Rect(r.x + r.height * 0.16f, r.y - Px(11f), r.width, Px(14f)), key, 11.5f, new Color(0.56f, 0.90f, 1f), big: true, outline: true);
    }

    // The part of a slot that is still cooling, from the top.
    public static void SlotShade(Rect r, float share)
    {
        if (!Painting || share <= 0f) return;
        var before = Slanted(r, Slant);
        Fill(new Rect(r.x, r.y, r.width, r.height * Mathf.Clamp01(share)), new Color(0.015f, 0.03f, 0.09f, 0.74f));
        GUI.matrix = before;
    }

    // ---- Rounds ----

    // A disc with the share still left drawn around it.
    public static void Dial(Rect r, float share, Color c)
    {
        if (!Painting) return;
        EnsureTextures();
        Color prev = GUI.color;
        GUI.color = new Color(Track.r, Track.g, Track.b, 0.92f * prev.a);
        GUI.DrawTexture(r, disc);
        GUI.color = new Color(c.r, c.g, c.b, prev.a);
        GUI.DrawTexture(r, Ring(share));
        GUI.color = prev;
    }

    // Somebody's face inside its ring; the initial until the picture is ready (HudFaces) or for who has none.
    public static void Face(Rect r, Texture face, string name, Color ring, float share = 1f, bool out_ = false)
    {
        if (!Painting) return;
        Dial(r, share, ring);
        float inset = Mathf.Max(2f, r.width * 0.07f);
        var inner = new Rect(r.x + inset, r.y + inset, r.width - inset * 2f, r.height - inset * 2f);
        Color prev = GUI.color;
        GUI.color = out_ ? new Color(0.42f, 0.44f, 0.50f, prev.a) : prev;
        if (face) GUI.DrawTexture(inner, face);
        else Text(inner, string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1), r.height / UiTheme.Scale * 0.45f, White, big: true, anchor: TextAnchor.MiddleCenter);
        GUI.color = prev;
    }

    public static void Moon(Rect r)
    {
        if (!Painting) return;
        EnsureTextures();
        GUI.DrawTexture(r, circle);
    }

    public static void Sun(Rect r)
    {
        if (!Painting) return;
        EnsureTextures();
        Color prev = GUI.color;
        GUI.color = new Color(1f, 0.85f, 0.41f, 0.35f * prev.a);
        GUI.DrawTexture(new Rect(r.x - r.width * 0.25f, r.y - r.height * 0.25f, r.width * 1.5f, r.height * 1.5f), disc);
        GUI.color = new Color(1f, 0.85f, 0.41f, prev.a);
        GUI.DrawTexture(r, disc);
        GUI.color = prev;
    }

    // ---- The band of a new level ----

    const float LevelBandSeconds = 4.5f, LevelBandFade = 0.35f;
    static float levelBandFrom = -100f;
    static int levelFrom, levelTo;

    public static void ShowLevelUp(int from, int to)
    {
        levelFrom = from;
        levelTo = to;
        levelBandFrom = -1f; // starts the first time it is drawn: the way back to the guild ends in a loading screen
    }

    public static bool LevelUpShown => levelBandFrom == -1f || Time.unscaledTime - levelBandFrom < LevelBandSeconds;

    public static void DrawLevelUp(Texture face, string name)
    {
        if (!Painting || !LevelUpShown) return;
        if (levelBandFrom == -1f) levelBandFrom = Time.unscaledTime;
        float age = Time.unscaledTime - levelBandFrom;
        float a = Mathf.Clamp01(Mathf.Min(age, LevelBandSeconds - age) / LevelBandFade);
        EnsureTextures();
        Color prev = GUI.color;
        var before = GUI.matrix;
        float w = Mathf.Min(Px(1120f), Screen.width), h = Px(100f), cx = Screen.width * 0.5f;
        var band = new Rect(cx - w * 0.5f, Screen.height * 0.17f, w, h);
        GUIUtility.RotateAroundPivot(-2f, band.center);
        GUI.color = new Color(1f, 1f, 1f, a);
        BandLayer(band, new Color(0.09f, 0.22f, 0.58f, 0.94f));
        float t = Mathf.Max(1f, Px(2f));
        BandLayer(new Rect(band.x, band.y, w, t), Light);
        BandLayer(new Rect(band.x, band.yMax - t, w, t), Light);
        float left = cx - Px(270f) + (1f - a) * Px(40f);
        Face(new Rect(left, band.y - Px(2f), Px(104f), Px(104f)), face, name, Light);
        float x = left + Px(126f);
        Text(new Rect(x, band.y + Px(6f), Px(420f), Px(50f)), Loc.T("¡Subiste de nivel!", "Level up!"), 34f, White, big: true, outline: true);
        Text(new Rect(x, band.y + Px(56f), Px(120f), Px(34f)), $"{levelFrom} <color=#ffd968>» {levelTo}</color>", 24f, White, big: true);
        int gained = levelTo - levelFrom, stats = gained * StatTuning.PointsPerLevel;
        Text(new Rect(x + Px(118f), band.y + Px(54f), Px(220f), Px(20f)), Loc.T($"<color=#ffd968>+{stats}</color> puntos de atributos", $"<color=#ffd968>+{stats}</color> attribute points"), 14f, White);
        Text(new Rect(x + Px(118f), band.y + Px(73f), Px(220f), Px(20f)), Loc.T($"<color=#ffd968>+{gained}</color> {(gained == 1 ? "punto" : "puntos")} de pasiva", $"<color=#ffd968>+{gained}</color> passive point{(gained == 1 ? "" : "s")}"), 14f, White);
        float kx = Key(x + Px(310f), band.y + Px(73f), "TAB");
        Text(new Rect(kx, band.y + Px(60f), Px(90f), Px(26f)), Loc.T("Repartir", "Spend"), 15f, White);
        GUI.matrix = before;
        GUI.color = prev;
    }

    // Fades out towards both ends.
    static void BandLayer(Rect r, Color c)
    {
        Color prev = GUI.color;
        GUI.color = new Color(c.r, c.g, c.b, c.a * prev.a);
        var ends = new Rect(0f, 0f, 1f, 1f);
        GUI.DrawTextureWithTexCoords(r, bandTex, ends);
        GUI.color = prev;
    }

    // ---- Textures ----

    static Texture2D bandTex;

    static void EnsureTextures()
    {
        if (glass) return;
        Color a = new Color(0.035f, 0.078f, 0.21f, 0.86f), b = new Color(0.055f, 0.133f, 0.345f, 0.74f);
        // Clear first and last columns: the bilinear filter softens the slanted sides.
        glass = Paint(128, 1, (x, y) => { var c = Color.Lerp(a, b, x / 127f); if (x == 0 || x == 127) c.a = 0f; return c; });
        soft = Paint(1, 32, (x, y) => { float d = 1f - Mathf.Abs(y - 15.5f) / 15.5f; return new Color(1f, 1f, 1f, d * d); });
        bandTex = Paint(128, 1, (x, y) => new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.5f - Mathf.Abs(x / 127f - 0.5f)) * 3.4f))));
        float c0 = (DiscSize - 1) * 0.5f, r0 = DiscSize * 0.5f - 1f;
        disc = Paint(DiscSize, DiscSize, (x, y) => new Color(1f, 1f, 1f, Mathf.Clamp01(r0 - Mathf.Sqrt((x - c0) * (x - c0) + (y - c0) * (y - c0)) + 0.5f)));
        circle = Paint(48, 48, (x, y) =>
        {
            float dx = x - 23.5f, dy = y - 23.5f;
            float moon = Mathf.Clamp01(20f - Mathf.Sqrt(dx * dx + dy * dy)) * Mathf.Clamp01(Mathf.Sqrt((dx - 9f) * (dx - 9f) + (dy - 7f) * (dy - 7f)) - 17f);
            return new Color(0.87f, 0.96f, 1f, moon);
        });
    }

    static Texture2D Ring(float share)
    {
        int step = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(share) * RingSteps), 0, RingSteps);
        if (rings[step]) return rings[step];
        float c = (DiscSize - 1) * 0.5f, outer = DiscSize * 0.5f - 1f, inner = outer - DiscSize * 0.062f;
        float end = step / (float)RingSteps;
        return rings[step] = Paint(DiscSize, DiscSize, (x, y) =>
        {
            float dx = x - c, dy = y - c, d = Mathf.Sqrt(dx * dx + dy * dy);
            float turn = Mathf.Atan2(dx, dy) / (2f * Mathf.PI); // clockwise from the top (texture y is up)
            if (turn < 0f) turn += 1f;
            return new Color(1f, 1f, 1f, turn > end ? 0f : Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f));
        });
    }

    static Texture2D Paint(int w, int h, System.Func<int, int, Color> at)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) tex.SetPixel(x, y, at(x, y));
        tex.Apply();
        return tex;
    }
}
