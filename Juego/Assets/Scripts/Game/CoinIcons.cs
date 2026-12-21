using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Procedural gold, silver, and copper coin icons and automatic inline replacement of Currency.Format ("1o 2p 3c") tokens in IMGUI.
public static class CoinIcons
{
    public enum CoinKind
    {
        Gold,
        Silver,
        Copper,
    }

    public readonly struct CoinSpan
    {
        public readonly int PlainIndex;
        public readonly CoinKind Kind;

        public CoinSpan(int plainIndex, CoinKind kind)
        {
            PlainIndex = plainIndex;
            Kind = kind;
        }
    }

    public sealed class Parsed
    {
        public static readonly Parsed None = new Parsed(null, null, null);
        public readonly string RichText;
        public readonly string PlainText;
        public readonly CoinSpan[] Spans;

        public bool HasCoins => Spans != null && Spans.Length > 0;

        public Parsed(string richText, string plainText, CoinSpan[] spans)
        {
            RichText = richText;
            PlainText = plainText;
            Spans = spans;
        }
    }

    const int IconTexSize = 32;
    const int CacheCapacity = 512;
    const char PlaceholderChar = 'M';
    const string TransparentPlaceholder = "<color=#00000000>M</color>";

    static Texture2D goldTex, silverTex, copperTex;
    static readonly Dictionary<string, Parsed> parseCache = new Dictionary<string, Parsed>(256);
    static readonly GUIContent measureContent = new GUIContent();
    static readonly GUIContent layoutContent = new GUIContent();
    static GUIStyle measureStyle;
    static GUIStyle richScratchStyle;

    public static Texture2D Gold => goldTex ? goldTex : (goldTex = BuildCoinTexture("CoinGold",
        new Color(1.00f, 0.80f, 0.20f),
        new Color(1.00f, 0.97f, 0.72f),
        new Color(0.68f, 0.43f, 0.05f),
        new Color(0.27f, 0.16f, 0.02f)));

    public static Texture2D Silver => silverTex ? silverTex : (silverTex = BuildCoinTexture("CoinSilver",
        new Color(0.83f, 0.88f, 0.95f),
        new Color(1.00f, 1.00f, 1.00f),
        new Color(0.47f, 0.54f, 0.64f),
        new Color(0.18f, 0.22f, 0.29f)));

    public static Texture2D Copper => copperTex ? copperTex : (copperTex = BuildCoinTexture("CoinCopper",
        new Color(0.88f, 0.51f, 0.27f),
        new Color(1.00f, 0.79f, 0.60f),
        new Color(0.53f, 0.24f, 0.10f),
        new Color(0.24f, 0.10f, 0.04f)));

    public static Texture2D TextureOf(CoinKind kind) => kind switch
    {
        CoinKind.Gold => Gold,
        CoinKind.Silver => Silver,
        _ => Copper,
    };

    static Texture2D BuildCoinTexture(string name, Color baseCol, Color hiCol, Color shadowCol, Color outlineCol)
    {
        var tex = new Texture2D(IconTexSize, IconTexSize, TextureFormat.RGBA32, false)
        {
            name = name,
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };

        var pixels = new Color32[IconTexSize * IconTexSize];
        float center = (IconTexSize - 1) * 0.5f;
        float radius = IconTexSize * 0.46f;

        for (int y = 0; y < IconTexSize; y++)
        {
            for (int x = 0; x < IconTexSize; x++)
            {
                float nx = (x - center) / radius;
                float ny = (y - center) / radius; // +y is up in Texture2D
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r >= 1.04f)
                {
                    pixels[y * IconTexSize + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float alpha = Mathf.Clamp01((1.03f - r) / 0.08f);
                // Top-left light direction (-0.65, +0.76)
                float light = Mathf.Clamp((-nx * 0.65f + ny * 0.76f), -1f, 1f);

                Color col;
                if (r > 0.85f)
                {
                    float outlineT = Mathf.Clamp01((r - 0.85f) / 0.12f);
                    Color rim = light >= 0f
                        ? Color.Lerp(baseCol, hiCol, light * 0.75f)
                        : Color.Lerp(baseCol, shadowCol, -light * 0.85f);
                    col = Color.Lerp(rim, outlineCol, outlineT);
                }
                else if (r > 0.66f)
                {
                    // Raised bevelled rim
                    col = light >= 0f
                        ? Color.Lerp(baseCol, hiCol, 0.25f + light * 0.70f)
                        : Color.Lerp(baseCol, shadowCol, 0.15f + (-light) * 0.75f);
                }
                else if (r > 0.57f)
                {
                    // Inner engraved groove (inverted bevel)
                    col = light >= 0f
                        ? Color.Lerp(baseCol, shadowCol, 0.45f + light * 0.35f)
                        : Color.Lerp(baseCol, hiCol, 0.15f + (-light) * 0.45f);
                }
                else
                {
                    // Inner coin face with subtle embossed diamond emblem and top-left gleam
                    float faceGrad = (-nx * 0.45f + ny * 0.55f);
                    col = faceGrad >= 0f
                        ? Color.Lerp(baseCol, hiCol, faceGrad * 0.50f)
                        : Color.Lerp(baseCol, shadowCol, -faceGrad * 0.45f);

                    float diamond = Mathf.Abs(nx) * 1.15f + Mathf.Abs(ny) * 0.85f;
                    if (diamond < 0.30f && diamond > 0.17f)
                        col = Color.Lerp(col, light >= -0.1f ? hiCol : shadowCol, 0.55f);

                    float specDx = nx + 0.24f;
                    float specDy = ny - 0.26f;
                    float spec = Mathf.Exp(-(specDx * specDx + specDy * specDy) / 0.045f);
                    col = Color.Lerp(col, hiCol, spec * 0.55f);
                }

                col.a = alpha;
                pixels[y * IconTexSize + x] = col;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        return tex;
    }

    static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    public static bool MightContainCoins(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Length < 2) return false;
        for (int i = 1; i < text.Length; i++)
        {
            char c = text[i];
            if ((c == 'o' || c == 'p' || c == 'c') && text[i - 1] >= '0' && text[i - 1] <= '9')
                return true;
        }
        return false;
    }

    public static bool TryParse(string text, out Parsed parsed)
    {
        if (!MightContainCoins(text))
        {
            parsed = Parsed.None;
            return false;
        }

        if (parseCache.TryGetValue(text, out parsed))
            return parsed.HasCoins;

        var rich = new StringBuilder(text.Length + 32);
        var plain = new StringBuilder(text.Length);
        List<CoinSpan> spans = null;

        int i = 0;
        int len = text.Length;
        while (i < len)
        {
            char c = text[i];
            if (c == '<')
            {
                int close = text.IndexOf('>', i + 1);
                if (close > i && IsRichTextTag(text, i, close))
                {
                    rich.Append(text, i, close - i + 1);
                    i = close + 1;
                    continue;
                }
            }

            char prevPlain = plain.Length > 0 ? plain[plain.Length - 1] : '\0';
            if (c >= '0' && c <= '9' && !IsWordChar(prevPlain))
            {
                int dEnd = i + 1;
                while (dEnd < len && text[dEnd] >= '0' && text[dEnd] <= '9')
                    dEnd++;
                int digitCount = dEnd - i;
                if (dEnd < len)
                {
                    char unit = text[dEnd];
                    bool validUnit = (unit == 'o' && digitCount >= 1 && digitCount <= 9)
                        || ((unit == 'p' || unit == 'c') && digitCount >= 1 && digitCount <= 2);
                    if (validUnit)
                    {
                        bool nextBoundary = dEnd + 1 >= len || !IsWordChar(text[dEnd + 1]);
                        if (nextBoundary)
                        {
                            rich.Append(text, i, digitCount);
                            plain.Append(text, i, digitCount);
                            int glyphIndex = plain.Length;
                            plain.Append(PlaceholderChar);
                            rich.Append(TransparentPlaceholder);
                            spans ??= new List<CoinSpan>(3);
                            CoinKind kind = unit == 'o' ? CoinKind.Gold : unit == 'p' ? CoinKind.Silver : CoinKind.Copper;
                            spans.Add(new CoinSpan(glyphIndex, kind));
                            i = dEnd + 1;
                            continue;
                        }
                    }
                }
            }

            rich.Append(c);
            plain.Append(c);
            i++;
        }

        parsed = spans != null && spans.Count > 0
            ? new Parsed(rich.ToString(), plain.ToString(), spans.ToArray())
            : Parsed.None;

        if (parseCache.Count >= CacheCapacity)
            parseCache.Clear();
        parseCache[text] = parsed;
        return parsed.HasCoins;
    }

    static bool IsRichTextTag(string s, int open, int close)
    {
        int bodyLen = close - open - 1;
        if (bodyLen <= 0 || bodyLen > 32) return false;
        int start = open + 1;
        if (s[start] == '/') start++;
        if (start >= close) return false;
        // Unity IMGUI rich-text tags: b, i, size, color
        return StartsWithTag(s, start, close, "b")
            || StartsWithTag(s, start, close, "i")
            || StartsWithTag(s, start, close, "color")
            || StartsWithTag(s, start, close, "size");
    }

    static bool StartsWithTag(string s, int pos, int close, string tag)
    {
        if (pos + tag.Length > close) return false;
        for (int k = 0; k < tag.Length; k++)
        {
            char a = s[pos + k];
            if (a >= 'A' && a <= 'Z') a = (char)(a + 32);
            if (a != tag[k]) return false;
        }
        int after = pos + tag.Length;
        return after == close || s[after] == '=' || s[after] == ' ';
    }

    public static string TextForMeasure(string text, bool richStyle)
    {
        if (!TryParse(text, out Parsed p)) return text;
        return richStyle ? p.RichText : p.PlainText;
    }

    static GUIStyle EnsureRichStyle(GUIStyle style)
    {
        if (style.richText) return style;
        richScratchStyle = new GUIStyle(style) { richText = true };
        return richScratchStyle;
    }

    public static void Label(Rect rect, string text, GUIStyle style)
    {
        GUIStyle s = style ?? UiTheme.WindowText;
        if (!TryParse(text, out Parsed parsed))
        {
            GUI.Label(rect, text ?? string.Empty, s);
            return;
        }
        GUIStyle drawStyle = EnsureRichStyle(s);
        GUI.Label(rect, parsed.RichText, drawStyle);
        if (Event.current != null && Event.current.type == EventType.Repaint)
            DrawOverlay(rect, parsed, drawStyle);
    }

    public static bool Button(Rect rect, string text, GUIStyle style)
    {
        GUIStyle s = style ?? UiTheme.Button;
        if (!TryParse(text, out Parsed parsed))
            return GUI.Button(rect, text ?? string.Empty, s);

        GUIStyle drawStyle = EnsureRichStyle(s);
        bool clicked = GUI.Button(rect, parsed.RichText, drawStyle);
        if (Event.current != null && Event.current.type == EventType.Repaint)
            DrawOverlay(rect, parsed, drawStyle);
        return clicked;
    }

    public static void LayoutLabel(string text, GUIStyle style, params GUILayoutOption[] options)
    {
        GUIStyle s = style ?? UiTheme.WindowText;
        if (!TryParse(text, out Parsed parsed))
        {
            GUILayout.Label(text ?? string.Empty, s, options);
            return;
        }
        GUIStyle drawStyle = EnsureRichStyle(s);
        layoutContent.text = parsed.RichText;
        Rect rect = GUILayoutUtility.GetRect(layoutContent, drawStyle, options);
        GUI.Label(rect, parsed.RichText, drawStyle);
        if (Event.current != null && Event.current.type == EventType.Repaint)
            DrawOverlay(rect, parsed, drawStyle);
    }

    public static bool LayoutButton(string text, GUIStyle style, params GUILayoutOption[] options)
    {
        GUIStyle s = style ?? UiTheme.Button;
        if (!TryParse(text, out Parsed parsed))
            return GUILayout.Button(text ?? string.Empty, s, options);

        GUIStyle drawStyle = EnsureRichStyle(s);
        layoutContent.text = parsed.RichText;
        Rect rect = GUILayoutUtility.GetRect(layoutContent, drawStyle, options);
        bool clicked = GUI.Button(rect, parsed.RichText, drawStyle);
        if (Event.current != null && Event.current.type == EventType.Repaint)
            DrawOverlay(rect, parsed, drawStyle);
        return clicked;
    }

    public static void DrawOverlay(Rect rect, Parsed parsed, GUIStyle style)
    {
        if (parsed == null || !parsed.HasCoins || rect.width <= 1f || rect.height <= 1f)
            return;

        if (measureStyle == null)
            measureStyle = new GUIStyle(style);
        else
            CopyLayoutMetrics(style, measureStyle);
        measureStyle.richText = false;

        measureContent.text = parsed.PlainText;
        float lineH = Mathf.Max(12f, measureStyle.lineHeight);
        int fontPx = measureStyle.fontSize > 0 ? measureStyle.fontSize : UiTheme.BodyFontSize;
        float coinSize = Mathf.Clamp(Mathf.Round(fontPx * 0.92f), 11f, Mathf.Round(lineH * 0.96f));

        Color prevColor = GUI.color;
        float alpha = GUI.enabled ? prevColor.a : prevColor.a * 0.55f;
        GUI.color = new Color(1f, 1f, 1f, alpha);

        for (int i = 0; i < parsed.Spans.Length; i++)
        {
            CoinSpan span = parsed.Spans[i];
            Vector2 p0 = measureStyle.GetCursorPixelPosition(rect, measureContent, span.PlainIndex);
            Vector2 p1 = measureStyle.GetCursorPixelPosition(rect, measureContent, span.PlainIndex + 1);
            if (Mathf.Abs(p1.y - p0.y) > 1.5f)
                p0 = new Vector2(p1.x - coinSize * 0.85f, p1.y);

            float cx = (p0.x + p1.x) * 0.5f + 1f;
            float cy = p0.y + lineH * 0.5f;
            var coinRect = new Rect(
                Mathf.Round(cx - coinSize * 0.5f),
                Mathf.Round(cy - coinSize * 0.5f),
                coinSize,
                coinSize);

            if (coinRect.xMax < rect.xMin || coinRect.xMin > rect.xMax
                || coinRect.yMax < rect.yMin || coinRect.yMin > rect.yMax)
                continue;

            GUI.DrawTexture(coinRect, TextureOf(span.Kind), ScaleMode.ScaleToFit);
        }

        GUI.color = prevColor;
    }

    static void CopyLayoutMetrics(GUIStyle src, GUIStyle dst)
    {
        dst.font = src.font;
        dst.fontSize = src.fontSize;
        dst.fontStyle = src.fontStyle;
        dst.alignment = src.alignment;
        dst.wordWrap = src.wordWrap;
        dst.clipping = src.clipping;
        dst.contentOffset = src.contentOffset;
        dst.fixedWidth = src.fixedWidth;
        dst.fixedHeight = src.fixedHeight;
        dst.stretchWidth = src.stretchWidth;
        dst.stretchHeight = src.stretchHeight;
        dst.padding = src.padding;
        dst.margin = src.margin;
        dst.border = src.border;
    }
}
