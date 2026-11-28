using System;
using System.Collections.Generic;
using UnityEngine;

public enum UiStyle
{
    Isekai,
    Parchment,
    Stone,
    Ledger
}

/// <summary>
/// Shared IMGUI theme and layout helpers for window (summoned HUD/menus) and note (guild paper) surfaces.
/// </summary>
public static class UiTheme
{
    struct Palette
    {
        public Color WinBg;
        public Color WinBorder;
        public Color WinAccent;
        public Color WinText;
        public Color WinWarning;
        public Color WinButton;
        public Color WinButtonHover;
        public Color NoteBg;
        public Color NoteBorder;
        public Color NoteText;
        public Color NoteButton;
        public Color NoteButtonHover;
    }

    public const int MinFitFontSize = 10;
    public const int FitButtonMaxLines = 2;

    const int FitCompactPadH = 4;
    const int FitCompactPadV = 2;
    const float FitMeasureEpsilon = 0.5f;
    const float FitLineSlack = 2f;
    const float FitPaddingHeightRatio = 0.30f;
    const float FitPaddingWidthRatio = 0.25f;

    static readonly Dictionary<Color32, Texture2D> solidTextures = new();
    static readonly Dictionary<(Color32 fill, Color32 border), Texture2D> framedTextures = new();
    static readonly Dictionary<GUIStyle, GUIStyle> fitStyleCache = new();
    static readonly GUIContent fitContent = new();
    static readonly GUIContent fitProbeContent = new("Ag");
    static readonly GUIContent fitWordContent = new();
    static Texture2D whiteTex;
    static Font fallbackFont;
    static int fitStyleCacheVersion = -1;

    const float ReferenceScreenHeight = 900f;
    const float MinScreenScale = 1.0f;
    const float MaxScreenScale = 1.6f;

    static int lastHeight = -1;
    static UiStyle lastStyle = (UiStyle)(-1);
    static float lastUiScale = -1f;
    static bool dirty = true;
    static bool builtWithSkin;
    static int version;

    public static int Version { get { Ensure(); return version; } }

    static Palette currentPalette;
    static GUIStyle window;
    static GUIStyle windowTitle;
    static GUIStyle windowText;
    static GUIStyle windowSmall;
    static GUIStyle keyCap;
    static GUIStyle button;
    static GUIStyle buttonOff;
    static GUIStyle noteBox;
    static GUIStyle noteTitle;
    static GUIStyle noteText;
    static GUIStyle noteButton;

    public static float Scale =>
        Mathf.Clamp(Screen.height / ReferenceScreenHeight, MinScreenScale, MaxScreenScale) * GameSettings.EffectiveUiScale;

    public static int BodyFontSize => Mathf.RoundToInt(16f * Scale);
    public static int SmallFontSize => Mathf.RoundToInt(13f * Scale);
    public static int TitleFontSize => Mathf.RoundToInt(18f * Scale);
    public static int MinScaledFitFontSize => Mathf.Max(1, Mathf.RoundToInt(MinFitFontSize * Scale));

    public static Color WindowBgColor { get { Ensure(); return currentPalette.WinBg; } }
    public static Color BorderColor { get { Ensure(); return currentPalette.WinBorder; } }
    public static Color AccentColor { get { Ensure(); return currentPalette.WinAccent; } }
    public static Color TextColor { get { Ensure(); return currentPalette.WinText; } }
    public static Color WarningColor { get { Ensure(); return currentPalette.WinWarning; } }
    public static Color NoteBgColor { get { Ensure(); return currentPalette.NoteBg; } }
    public static Color NoteBorderColor { get { Ensure(); return currentPalette.NoteBorder; } }
    public static Color NoteTextColor { get { Ensure(); return currentPalette.NoteText; } }

    public static GUIStyle Window { get { Ensure(); return window; } }
    public static GUIStyle WindowTitle { get { Ensure(); return windowTitle; } }
    public static GUIStyle WindowText { get { Ensure(); return windowText; } }
    public static GUIStyle WindowSmall { get { Ensure(); return windowSmall; } }
    public static GUIStyle KeyCap { get { Ensure(); return keyCap; } }
    public static GUIStyle Button { get { Ensure(); return button; } }
    public static GUIStyle ButtonOff { get { Ensure(); return buttonOff; } }
    public static GUIStyle NoteBox { get { Ensure(); return noteBox; } }
    public static GUIStyle NoteTitle { get { Ensure(); return noteTitle; } }
    public static GUIStyle NoteText { get { Ensure(); return noteText; } }
    public static GUIStyle NoteButton { get { Ensure(); return noteButton; } }

    /// <summary>
    /// Marks cached styles dirty and rebuilds immediately if called during OnGUI.
    /// </summary>
    public static void Rebuild()
    {
        dirty = true;
        version++;
        if (Event.current != null)
            Ensure();
    }

    static void Ensure()
    {
        UiStyle style = GameSettings.Style;
        int h = Screen.height;
        float uiScale = GameSettings.EffectiveUiScale;
        bool inOnGui = Event.current != null;
        if (!dirty && h == lastHeight && style == lastStyle && Mathf.Approximately(uiScale, lastUiScale) && window != null && (!inOnGui || builtWithSkin))
            return;

        Build(style, h, uiScale, inOnGui);
    }

    static void Build(UiStyle style, int screenHeight, float uiScale, bool inOnGui)
    {
        lastStyle = style;
        lastHeight = screenHeight;
        lastUiScale = uiScale;
        dirty = false;
        builtWithSkin = inOnGui;
        version++;

        currentPalette = GetPalette(style);
        float s = Scale;
        int bodySize = Mathf.RoundToInt(16f * s);
        int smallSize = Mathf.RoundToInt(13f * s);
        int titleSize = Mathf.RoundToInt(18f * s);

        int padH = Mathf.RoundToInt(12f * s);
        int padV = Mathf.RoundToInt(8f * s);
        int btnPadH = Mathf.RoundToInt(10f * s);
        int btnPadV = Mathf.RoundToInt(6f * s);
        int keyPadH = Mathf.RoundToInt(5f * s);
        int keyPadV = Mathf.RoundToInt(2f * s);

        GUIStyle baseBox = inOnGui ? GUI.skin.box : new GUIStyle();
        GUIStyle baseLabel = inOnGui ? GUI.skin.label : new GUIStyle();
        GUIStyle baseButton = inOnGui ? GUI.skin.button : new GUIStyle();

        Texture2D winBoxTex = FramedTex(currentPalette.WinBg, currentPalette.WinBorder);
        window = new GUIStyle(baseBox)
        {
            border = new RectOffset(2, 2, 2, 2),
            padding = new RectOffset(padH, padH, padV, padV),
            wordWrap = true,
            richText = true,
            fontSize = bodySize,
            alignment = TextAnchor.UpperLeft
        };
        SetAllBackgrounds(window, winBoxTex);
        SetAllTextColors(window, currentPalette.WinText);

        windowTitle = new GUIStyle(baseLabel)
        {
            fontSize = titleSize,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            richText = true,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(0, 0, 1, 2),
            margin = new RectOffset(0, 0, 0, 2)
        };
        SetAllTextColors(windowTitle, currentPalette.WinAccent);

        windowText = new GUIStyle(baseLabel)
        {
            fontSize = bodySize,
            wordWrap = true,
            richText = true,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(0, 0, 1, 1),
            margin = new RectOffset(0, 0, 1, 1)
        };
        SetAllTextColors(windowText, currentPalette.WinText);

        windowSmall = new GUIStyle(baseLabel)
        {
            fontSize = smallSize,
            wordWrap = true,
            richText = true,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(0, 0, 1, 1),
            margin = new RectOffset(0, 0, 1, 1)
        };
        SetAllTextColors(windowSmall, currentPalette.WinText);

        Color keyFill = Color.Lerp(currentPalette.WinBg, currentPalette.WinBorder, 0.16f);
        keyFill.a = Mathf.Max(currentPalette.WinBg.a, 0.92f);
        Texture2D keyTex = FramedTex(keyFill, currentPalette.WinBorder);
        keyCap = new GUIStyle(baseBox)
        {
            border = new RectOffset(2, 2, 2, 2),
            padding = new RectOffset(keyPadH, keyPadH, keyPadV, keyPadV),
            margin = new RectOffset(0, 0, 0, 0),
            fontSize = smallSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            richText = false
        };
        SetAllBackgrounds(keyCap, keyTex);
        SetAllTextColors(keyCap, currentPalette.WinAccent);

        Texture2D winBtnTex = FramedTex(currentPalette.WinButton, currentPalette.WinBorder);
        Texture2D winBtnHoverTex = FramedTex(currentPalette.WinButtonHover, currentPalette.WinAccent);
        button = new GUIStyle(baseButton)
        {
            border = new RectOffset(2, 2, 2, 2),
            padding = new RectOffset(btnPadH, btnPadH, btnPadV, btnPadV),
            fontSize = bodySize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            richText = true
        };
        SetButtonStates(button, winBtnTex, winBtnHoverTex, currentPalette.WinText, currentPalette.WinAccent);

        Color disabledText = new Color(currentPalette.WinText.r, currentPalette.WinText.g, currentPalette.WinText.b, 0.45f);
        buttonOff = new GUIStyle(button);
        SetButtonStates(buttonOff, winBtnTex, winBtnTex, disabledText, disabledText);

        Texture2D noteBoxTex = FramedTex(currentPalette.NoteBg, currentPalette.NoteBorder);
        noteBox = new GUIStyle(baseBox)
        {
            border = new RectOffset(2, 2, 2, 2),
            padding = new RectOffset(padH, padH, padV, padV),
            wordWrap = true,
            richText = true,
            fontSize = bodySize,
            alignment = TextAnchor.UpperLeft
        };
        SetAllBackgrounds(noteBox, noteBoxTex);
        SetAllTextColors(noteBox, currentPalette.NoteText);

        Color noteTitleColor = style is UiStyle.Stone or UiStyle.Ledger ? currentPalette.WinAccent : currentPalette.NoteText;
        noteTitle = new GUIStyle(baseLabel)
        {
            fontSize = titleSize,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            richText = true,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(0, 0, 1, 2),
            margin = new RectOffset(0, 0, 0, 4)
        };
        SetAllTextColors(noteTitle, noteTitleColor);

        noteText = new GUIStyle(baseLabel)
        {
            fontSize = bodySize,
            wordWrap = true,
            richText = true,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(0, 0, 1, 1),
            margin = new RectOffset(0, 0, 1, 1)
        };
        SetAllTextColors(noteText, currentPalette.NoteText);

        Texture2D noteBtnTex = FramedTex(currentPalette.NoteButton, currentPalette.NoteBorder);
        Texture2D noteBtnHoverTex = FramedTex(currentPalette.NoteButtonHover, currentPalette.NoteBorder);
        noteButton = new GUIStyle(baseButton)
        {
            border = new RectOffset(2, 2, 2, 2),
            padding = new RectOffset(btnPadH, btnPadH, btnPadV, btnPadV),
            fontSize = bodySize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            richText = true
        };
        SetButtonStates(noteButton, noteBtnTex, noteBtnHoverTex, currentPalette.NoteText, currentPalette.NoteText);
    }

    /// <summary>
    /// Draws two short L-shaped corner brackets at top-left and bottom-right of <paramref name="r"/> for the Isekai style.
    /// </summary>
    public static void Corners(Rect r)
    {
        Ensure();
        if (lastStyle != UiStyle.Isekai) return;

        float len = Mathf.Round(10f * Scale);
        const float thick = 2f;
        Texture2D tex = WhiteTex();
        Color prev = GUI.color;
        GUI.color = currentPalette.WinAccent;

        // Top-left L bracket
        GUI.DrawTexture(new Rect(r.xMin, r.yMin, len, thick), tex);
        GUI.DrawTexture(new Rect(r.xMin, r.yMin, thick, len), tex);

        // Bottom-right L bracket
        GUI.DrawTexture(new Rect(r.xMax - len, r.yMax - thick, len, thick), tex);
        GUI.DrawTexture(new Rect(r.xMax - thick, r.yMax - len, thick, len), tex);

        GUI.color = prev;
    }

    /// <summary>
    /// Draws a hint line (parts split by three spaces; each part split at the first ": ")
    /// as a horizontal row of KeyCap + WindowText labels inside one Window box.
    /// </summary>
    public static void KeyHint(string hint)
    {
        if (string.IsNullOrEmpty(hint)) return;
        Ensure();

        float s = Scale;
        float minKeyW = Mathf.Round(22f * s);
        float keyGap = Mathf.Round(4f * s);
        float partGap = Mathf.Round(12f * s);

        string[] parts = hint.Split(new[] { "   " }, StringSplitOptions.RemoveEmptyEntries);
        GUILayout.BeginHorizontal(window, GUILayout.ExpandWidth(false));
        for (int i = 0; i < parts.Length; i++)
        {
            if (i > 0) GUILayout.Space(partGap);
            string part = parts[i].Trim();
            int colon = part.IndexOf(": ", StringComparison.Ordinal);
            if (colon > 0)
            {
                string key = part.Substring(0, colon);
                string label = part.Substring(colon + 2);

                var keyContent = new GUIContent(key);
                Vector2 keySize = keyCap.CalcSize(keyContent);
                float keyW = Mathf.Max(minKeyW, Mathf.Ceil(keySize.x) + 2f);
                float keyH = Mathf.Ceil(keySize.y);

                var labelContent = new GUIContent(label);
                Vector2 labelSize = windowText.CalcSize(labelContent);
                float labelW = Mathf.Ceil(labelSize.x) + 2f;
                float rowH = Mathf.Max(keyH, Mathf.Ceil(labelSize.y));

                GUILayout.Label(keyContent, keyCap, GUILayout.Width(keyW), GUILayout.MinWidth(minKeyW), GUILayout.Height(rowH));
                GUILayout.Space(keyGap);
                GUILayout.Label(labelContent, windowText, GUILayout.Width(labelW), GUILayout.Height(rowH));
            }
            else
            {
                var content = new GUIContent(part);
                Vector2 size = windowText.CalcSize(content);
                GUILayout.Label(content, windowText, GUILayout.Width(Mathf.Ceil(size.x) + 2f), GUILayout.Height(Mathf.Ceil(size.y)));
            }
        }
        GUILayout.EndHorizontal();
    }

    /// <summary>
    /// Computes the largest font size (down to <see cref="MinScaledFitFontSize"/>) that fits <paramref name="text"/>
    /// inside (<paramref name="width"/>, <paramref name="height"/>), using a single line first and falling back to
    /// at most <see cref="FitButtonMaxLines"/> wrapped lines.
    /// </summary>
    public static int FitFontSize(string text, GUIStyle baseStyle, float width, float height, out bool wordWrap)
    {
        Ensure();
        GUIStyle style = PrepareFitStyle(text, baseStyle ?? button, width, height);
        wordWrap = style.wordWrap;
        return style.fontSize;
    }

    /// <summary>
    /// Prepares a cached scratch style copied from <paramref name="baseStyle"/> whose font size, word wrap and
    /// padding are adjusted so <paramref name="text"/> fits inside (<paramref name="width"/>, <paramref name="height"/>).
    /// </summary>
    public static GUIStyle PrepareFitStyle(string text, GUIStyle baseStyle, float width, float height)
    {
        Ensure();
        GUIStyle source = baseStyle ?? button;
        GUIStyle scratch = GetScratchStyle(source);

        int baseSize = source.fontSize > 0 ? source.fontSize : BodyFontSize;
        int minSize = Mathf.Min(baseSize, MinScaledFitFontSize);
        RectOffset basePad = source.padding;

        scratch.font = source.font != null ? source.font : GetFallbackFont();
        scratch.fontStyle = source.fontStyle;
        scratch.richText = source.richText;
        scratch.alignment = source.alignment;
        scratch.clipping = TextClipping.Clip;

        if (string.IsNullOrEmpty(text) || width <= 0f || height <= 0f)
        {
            scratch.fontSize = baseSize;
            scratch.wordWrap = false;
            scratch.padding = basePad;
            return scratch;
        }

        fitContent.text = text;

        // 1. Keep base size and original padding whenever the label already fits on one line.
        scratch.fontSize = baseSize;
        scratch.wordWrap = false;
        scratch.padding = basePad;
        Vector2 baseMeasure = scratch.CalcSize(fitContent);
        if (baseMeasure.x <= width - FitMeasureEpsilon && baseMeasure.y <= height - FitMeasureEpsilon)
            return scratch;

        // Compact padding only when the rect is tight relative to the base style's padding.
        int compactH = Mathf.RoundToInt(FitCompactPadH * Scale);
        int compactV = Mathf.RoundToInt(FitCompactPadV * Scale);
        bool tightW = basePad.horizontal > width * FitPaddingWidthRatio;
        bool tightH = basePad.vertical > height * FitPaddingHeightRatio;
        RectOffset fitPad = (tightW || tightH)
            ? new RectOffset(
                tightW ? Mathf.Min(basePad.left, compactH) : basePad.left,
                tightW ? Mathf.Min(basePad.right, compactH) : basePad.right,
                tightH ? Mathf.Min(basePad.top, compactV) : basePad.top,
                tightH ? Mathf.Min(basePad.bottom, compactV) : basePad.bottom)
            : basePad;

        // 2. Shrink font on a single line down to minSize.
        scratch.padding = fitPad;
        scratch.wordWrap = false;
        for (int fs = baseSize; fs >= minSize; fs--)
        {
            scratch.fontSize = fs;
            Vector2 sz = scratch.CalcSize(fitContent);
            if (sz.x <= width - FitMeasureEpsilon && sz.y <= height - FitMeasureEpsilon)
                return scratch;
        }

        // 3. Wrap across at most FitButtonMaxLines lines, choosing the largest font that fits width and height.
        for (int fs = baseSize; fs >= minSize; fs--)
        {
            scratch.fontSize = fs;
            scratch.wordWrap = false;
            float oneLineH = Mathf.Max(1f, scratch.CalcSize(fitProbeContent).y - fitPad.vertical);
            float maxTwoLinesH = fitPad.vertical + oneLineH * FitButtonMaxLines + FitLineSlack;
            float maxWordW = MaxWordWidth(text, scratch);

            scratch.wordWrap = true;
            float wrappedH = scratch.CalcHeight(fitContent, width);
            if (wrappedH <= height + FitMeasureEpsilon && wrappedH <= maxTwoLinesH && maxWordW <= width - FitMeasureEpsilon)
                return scratch;
        }

        // 4. Floor at minSize with word wrap enabled.
        scratch.fontSize = minSize;
        scratch.wordWrap = true;
        return scratch;
    }

    /// <summary>
    /// Draws a button in <paramref name="rect"/> whose label shrinks and wraps (up to two lines) to fit without clipping.
    /// </summary>
    public static bool FitButton(Rect rect, string text, GUIStyle baseStyle)
    {
        GUIStyle style = PrepareFitStyle(text, baseStyle, rect.width, rect.height);
        return GUI.Button(rect, text ?? string.Empty, style);
    }

    /// <summary>
    /// Draws a fixed-size layout button whose label shrinks and wraps (up to two lines) to fit without clipping.
    /// </summary>
    public static bool FitButton(string text, GUIStyle baseStyle, float width, float height)
    {
        Ensure();
        GUIStyle fallback = baseStyle ?? button;
        Rect rect = GUILayoutUtility.GetRect(GUIContent.none, fallback, GUILayout.Width(width), GUILayout.Height(height));
        if (Event.current != null && Event.current.type == EventType.Layout)
            return GUI.Button(rect, text ?? string.Empty, fallback);
        return FitButton(rect, text, fallback);
    }

    /// <summary>
    /// Draws an expanding fixed-height layout button whose label shrinks and wraps (up to two lines) to fit its allocated rect.
    /// </summary>
    public static bool FitButton(string text, GUIStyle baseStyle, float height)
    {
        Ensure();
        GUIStyle fallback = baseStyle ?? button;
        Rect rect = GUILayoutUtility.GetRect(GUIContent.none, fallback, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true), GUILayout.Height(height));
        if (Event.current != null && Event.current.type == EventType.Layout)
            return GUI.Button(rect, text ?? string.Empty, fallback);
        return FitButton(rect, text, fallback);
    }

    /// <summary>
    /// Draws a label in <paramref name="rect"/> whose text shrinks and wraps (up to two lines) to fit without clipping.
    /// </summary>
    public static void FitLabel(Rect rect, string text, GUIStyle baseStyle)
    {
        GUIStyle style = PrepareFitStyle(text, baseStyle ?? windowText, rect.width, rect.height);
        GUI.Label(rect, text ?? string.Empty, style);
    }

    /// <summary>
    /// Draws a fixed-size layout label whose text shrinks and wraps (up to two lines) to fit without clipping.
    /// </summary>
    public static void FitLabel(string text, GUIStyle baseStyle, float width, float height)
    {
        Ensure();
        GUIStyle fallback = baseStyle ?? windowText;
        Rect rect = GUILayoutUtility.GetRect(GUIContent.none, fallback, GUILayout.Width(width), GUILayout.Height(height));
        if (Event.current != null && Event.current.type == EventType.Layout)
            GUI.Label(rect, text ?? string.Empty, fallback);
        else
            FitLabel(rect, text, fallback);
    }

    /// <summary>
    /// Draws an expanding fixed-height layout label whose text shrinks and wraps (up to two lines) to fit its allocated rect.
    /// </summary>
    public static void FitLabel(string text, GUIStyle baseStyle, float height)
    {
        Ensure();
        GUIStyle fallback = baseStyle ?? windowText;
        Rect rect = GUILayoutUtility.GetRect(GUIContent.none, fallback, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true), GUILayout.Height(height));
        if (Event.current != null && Event.current.type == EventType.Layout)
            GUI.Label(rect, text ?? string.Empty, fallback);
        else
            FitLabel(rect, text, fallback);
    }

    static GUIStyle GetScratchStyle(GUIStyle source)
    {
        if (fitStyleCacheVersion != version)
        {
            fitStyleCache.Clear();
            fitStyleCacheVersion = version;
        }
        if (!fitStyleCache.TryGetValue(source, out GUIStyle scratch))
        {
            scratch = new GUIStyle(source);
            fitStyleCache[source] = scratch;
        }
        return scratch;
    }

    static Font GetFallbackFont()
    {
        if (Event.current != null && GUI.skin != null && GUI.skin.font != null)
            return GUI.skin.font;
        if (!fallbackFont)
            fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return fallbackFont;
    }

    static string StripRichText(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('<') < 0) return text;
        var sb = new System.Text.StringBuilder(text.Length);
        bool inside = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '<') { inside = true; continue; }
            if (c == '>' && inside) { inside = false; continue; }
            if (!inside) sb.Append(c);
        }
        return sb.ToString();
    }

    static float MaxWordWidth(string text, GUIStyle style)
    {
        string plain = style.richText ? StripRichText(text) : text;
        bool prevWrap = style.wordWrap;
        style.wordWrap = false;
        float maxW = 0f;
        int start = 0;
        for (int i = 0; i <= plain.Length; i++)
        {
            if (i == plain.Length || char.IsWhiteSpace(plain[i]))
            {
                if (i > start)
                {
                    fitWordContent.text = plain.Substring(start, i - start);
                    float w = style.CalcSize(fitWordContent).x;
                    if (w > maxW) maxW = w;
                }
                start = i + 1;
            }
        }
        style.wordWrap = prevWrap;
        return maxW;
    }

    static Palette GetPalette(UiStyle style)
    {
        Color parchmentNoteBg = Hex(0xefe3c4);
        Color parchmentNoteBorder = Hex(0x7a5a32);
        Color parchmentNoteText = Hex(0x3b2a17);
        Color parchmentNoteBtn = Hex(0xd9c08c);
        Color parchmentNoteBtnHover = Hex(0xc9a86a);

        switch (style)
        {
            case UiStyle.Parchment:
            {
                Color winBg = Hex(0x3a2a1c, 0.92f);
                Color winBorder = Hex(0xb8893f);
                Color winAccent = Hex(0xe8c27a);
                Color winText = Hex(0xf1e4c4);
                return new Palette
                {
                    WinBg = winBg,
                    WinBorder = winBorder,
                    WinAccent = winAccent,
                    WinText = winText,
                    WinWarning = Hex(0xffd27a),
                    WinButton = BlendButton(winBg, winBorder, 0.20f, 0.95f),
                    WinButtonHover = BlendButton(winBg, winAccent, 0.32f, 0.98f),
                    NoteBg = parchmentNoteBg,
                    NoteBorder = parchmentNoteBorder,
                    NoteText = parchmentNoteText,
                    NoteButton = parchmentNoteBtn,
                    NoteButtonHover = parchmentNoteBtnHover
                };
            }
            case UiStyle.Stone:
            {
                Color winBg = Hex(0x2c2f33, 0.92f);
                Color winBorder = Hex(0x6b737a);
                Color winAccent = Hex(0x7fd1c7);
                Color winText = Hex(0xdfe6e8);
                Color btn = BlendButton(winBg, winBorder, 0.22f, 0.95f);
                Color btnHover = BlendButton(winBg, winAccent, 0.30f, 0.98f);
                return new Palette
                {
                    WinBg = winBg,
                    WinBorder = winBorder,
                    WinAccent = winAccent,
                    WinText = winText,
                    WinWarning = Hex(0xffd27a),
                    WinButton = btn,
                    WinButtonHover = btnHover,
                    NoteBg = winBg,
                    NoteBorder = winBorder,
                    NoteText = winText,
                    NoteButton = btn,
                    NoteButtonHover = btnHover
                };
            }
            case UiStyle.Ledger:
            {
                Color winBg = Hex(0xfbf6ea, 0.95f);
                Color winBorder = Hex(0x8e2b2b);
                Color winAccent = Hex(0x8e2b2b);
                Color winText = Hex(0x2a2622);
                Color btn = BlendButton(winBg, winBorder, 0.10f, 0.98f);
                Color btnHover = BlendButton(winBg, winBorder, 0.20f, 0.98f);
                return new Palette
                {
                    WinBg = winBg,
                    WinBorder = winBorder,
                    WinAccent = winAccent,
                    WinText = winText,
                    WinWarning = Hex(0x8e2b2b),
                    WinButton = btn,
                    WinButtonHover = btnHover,
                    NoteBg = winBg,
                    NoteBorder = winBorder,
                    NoteText = winText,
                    NoteButton = btn,
                    NoteButtonHover = btnHover
                };
            }
            default:
            {
                Color winBg = new Color(12f / 255f, 32f / 255f, 64f / 255f, 0.80f);
                Color winBorder = Hex(0x6fc3ff);
                Color winAccent = Hex(0x8fd3ff);
                Color winText = Hex(0xe8f3ff);
                return new Palette
                {
                    WinBg = winBg,
                    WinBorder = winBorder,
                    WinAccent = winAccent,
                    WinText = winText,
                    WinWarning = Hex(0xffd27a),
                    WinButton = BlendButton(winBg, winBorder, 0.20f, 0.90f),
                    WinButtonHover = BlendButton(winBg, winAccent, 0.34f, 0.95f),
                    NoteBg = parchmentNoteBg,
                    NoteBorder = parchmentNoteBorder,
                    NoteText = parchmentNoteText,
                    NoteButton = parchmentNoteBtn,
                    NoteButtonHover = parchmentNoteBtnHover
                };
            }
        }
    }

    static Color Hex(int rgb, float a = 1f)
    {
        float r = ((rgb >> 16) & 0xFF) / 255f;
        float g = ((rgb >> 8) & 0xFF) / 255f;
        float b = (rgb & 0xFF) / 255f;
        return new Color(r, g, b, a);
    }

    static Color BlendButton(Color bg, Color tint, float t, float alpha)
    {
        Color c = Color.Lerp(bg, tint, t);
        c.a = alpha;
        return c;
    }

    static void SetAllBackgrounds(GUIStyle style, Texture2D tex)
    {
        style.normal.background = tex;
        style.hover.background = tex;
        style.active.background = tex;
        style.focused.background = tex;
    }

    static void SetAllTextColors(GUIStyle style, Color color)
    {
        style.normal.textColor = color;
        style.hover.textColor = color;
        style.active.textColor = color;
        style.focused.textColor = color;
    }

    static void SetButtonStates(GUIStyle style, Texture2D normalTex, Texture2D hoverTex, Color normalText, Color hoverText)
    {
        style.normal.background = normalTex;
        style.hover.background = hoverTex;
        style.active.background = hoverTex;
        style.focused.background = hoverTex;
        style.normal.textColor = normalText;
        style.hover.textColor = hoverText;
        style.active.textColor = hoverText;
        style.focused.textColor = hoverText;
    }

    static Texture2D WhiteTex()
    {
        if (whiteTex) return whiteTex;
        whiteTex = SolidTex(Color.white);
        return whiteTex;
    }

    static Texture2D SolidTex(Color color)
    {
        Color32 key = color;
        if (solidTextures.TryGetValue(key, out Texture2D tex) && tex)
            return tex;

        tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point
        };
        tex.SetPixel(0, 0, color);
        tex.Apply();
        solidTextures[key] = tex;
        return tex;
    }

    static Texture2D FramedTex(Color fill, Color border)
    {
        var key = ((Color32)fill, (Color32)border);
        if (framedTextures.TryGetValue(key, out Texture2D tex) && tex)
            return tex;

        const int size = 16;
        tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point
        };
        var pixels = new Color32[size * size];
        Color32 fill32 = fill;
        Color32 border32 = border;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isEdge = x == 0 || x == size - 1 || y == 0 || y == size - 1;
                pixels[y * size + x] = isEdge ? border32 : fill32;
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        framedTextures[key] = tex;
        return tex;
    }

    // ---------- Readable blocks: titled groups, one fact per line, key numbers big, colour that means something ----------

    /// <summary>What a value's colour says, the same in every panel: green good, red risk, gold money, dim secondary.</summary>
    public enum Tone { Plain, Good, Risk, Money, Dim }

    const float BlockGap = 10f;
    const float BlockRuleGap = 3f;
    const float BlockRuleAlpha = 0.35f;
    const float DimAlpha = 0.72f;
    const float BigFontSize = 22f;
    const float InlineIconSize = 20f;
    const float InlineIconGap = 5f;

    static readonly Color GoodOnDark = Hex(0x7ee08a), GoodOnLight = Hex(0x2f6b2a);
    static readonly Color RiskOnDark = Hex(0xff7a6b), RiskOnLight = Hex(0xa3261c);
    static readonly Color MoneyOnDark = Hex(0xffd66b), MoneyOnLight = Hex(0x80560a);

    static readonly Dictionary<(GUIStyle source, int size, FontStyle face, TextAnchor anchor), GUIStyle> blockStyleCache = new();
    static int blockStyleCacheVersion = -1;

    public static int BigNumberFontSize => Mathf.RoundToInt(BigFontSize * Scale);

    /// <summary>
    /// Colour of <paramref name="tone"/> on the surface <paramref name="baseStyle"/> writes on: light text means a dark
    /// surface (summoned windows), dark text a light one (parchment notes, the Ledger style).
    /// </summary>
    public static Color ToneColor(Tone tone, GUIStyle baseStyle)
    {
        Ensure();
        Color text = (baseStyle ?? windowText).normal.textColor;
        bool darkSurface = text.grayscale > 0.5f;
        switch (tone)
        {
            case Tone.Good: return darkSurface ? GoodOnDark : GoodOnLight;
            case Tone.Risk: return darkSurface ? RiskOnDark : RiskOnLight;
            case Tone.Money: return darkSurface ? MoneyOnDark : MoneyOnLight;
            case Tone.Dim: return new Color(text.r, text.g, text.b, text.a * DimAlpha);
            default: return text;
        }
    }

    static GUIStyle BlockStyle(GUIStyle baseStyle, int size, FontStyle face, TextAnchor anchor, Color color)
    {
        Ensure();
        GUIStyle source = baseStyle ?? windowText;
        if (blockStyleCacheVersion != version)
        {
            blockStyleCache.Clear();
            blockStyleCacheVersion = version;
        }
        var key = (source, size, face, anchor);
        if (!blockStyleCache.TryGetValue(key, out GUIStyle style))
        {
            style = new GUIStyle(source) { fontSize = size, fontStyle = face, alignment = anchor, wordWrap = true, richText = true };
            blockStyleCache[key] = style;
        }
        SetAllTextColors(style, color);
        return style;
    }

    /// <summary>Starts a titled block: a gap above, a small bold caption and a thin rule under it.</summary>
    public static void Block(string title, GUIStyle baseStyle, Color? color = null)
    {
        float s = Scale;
        Color ink = color ?? ToneColor(Tone.Dim, baseStyle);
        GUILayout.Space(Mathf.Round(BlockGap * s));
        GUILayout.Label((title ?? string.Empty).ToUpperInvariant(), BlockStyle(baseStyle, SmallFontSize, FontStyle.Bold, TextAnchor.MiddleLeft, ink));
        Rect rule = GUILayoutUtility.GetRect(1f, Mathf.Max(1f, Mathf.Round(s)), GUILayout.ExpandWidth(true));
        if (Event.current.type == EventType.Repaint)
        {
            Color prev = GUI.color;
            GUI.color = new Color(ink.r, ink.g, ink.b, BlockRuleAlpha);
            GUI.DrawTexture(rule, WhiteTex());
            GUI.color = prev;
        }
        GUILayout.Space(Mathf.Round(BlockRuleGap * s));
    }

    /// <summary>One fact per line: a small dim label in a fixed column and its value beside it, with an optional inline icon.</summary>
    public static void Fact(string label, string value, GUIStyle baseStyle, float labelWidth, Tone tone = Tone.Plain, Texture icon = null)
    {
        GUIStyle source = baseStyle ?? windowText;
        int bodySize = source.fontSize > 0 ? source.fontSize : BodyFontSize;
        GUILayout.BeginHorizontal();
        GUILayout.Label(label ?? string.Empty, BlockStyle(source, SmallFontSize, FontStyle.Normal, TextAnchor.UpperLeft, ToneColor(Tone.Dim, source)), GUILayout.Width(labelWidth));
        if (icon) InlineIcon(icon);
        GUILayout.Label(value ?? string.Empty, BlockStyle(source, bodySize, FontStyle.Normal, TextAnchor.UpperLeft, ToneColor(tone, source)));
        GUILayout.EndHorizontal();
    }

    /// <summary>
    /// A key number: small dim caption, the value big and bold, and an optional small dim note under it.
    /// Put several inside one horizontal group for a row of figures; <paramref name="width"/> 0 shares the row evenly.
    /// </summary>
    public static void Figure(string caption, string value, string note, GUIStyle baseStyle, Tone tone = Tone.Plain, float width = 0f)
    {
        GUIStyle source = baseStyle ?? windowText;
        if (width > 0f) GUILayout.BeginVertical(GUILayout.Width(width));
        else GUILayout.BeginVertical();
        GUILayout.Label((caption ?? string.Empty).ToUpperInvariant(), BlockStyle(source, SmallFontSize, FontStyle.Normal, TextAnchor.UpperLeft, ToneColor(Tone.Dim, source)));
        GUILayout.Label(value ?? string.Empty, BlockStyle(source, BigNumberFontSize, FontStyle.Bold, TextAnchor.UpperLeft, ToneColor(tone, source)));
        if (!string.IsNullOrEmpty(note))
            GUILayout.Label(note, BlockStyle(source, SmallFontSize, FontStyle.Normal, TextAnchor.UpperLeft, ToneColor(Tone.Dim, source)));
        GUILayout.EndVertical();
    }

    /// <summary>A list row: icon (or its empty place, so names line up), name, and the count right-aligned in a fixed column.</summary>
    public static void ItemRow(Texture icon, string name, string count, GUIStyle baseStyle, float countWidth, Tone tone = Tone.Plain)
    {
        GUIStyle source = baseStyle ?? windowText;
        int bodySize = source.fontSize > 0 ? source.fontSize : BodyFontSize;
        GUILayout.BeginHorizontal();
        InlineIcon(icon);
        GUILayout.Label(name ?? string.Empty, BlockStyle(source, bodySize, FontStyle.Normal, TextAnchor.UpperLeft, ToneColor(Tone.Plain, source)));
        GUILayout.Label(count ?? string.Empty, BlockStyle(source, bodySize, FontStyle.Bold, TextAnchor.UpperRight, ToneColor(tone, source)), GUILayout.Width(countWidth));
        GUILayout.EndHorizontal();
    }

    /// <summary>A small secondary line: a caption, a legend, or the reason under a button that is switched off.</summary>
    public static void Note(string text, GUIStyle baseStyle, Tone tone = Tone.Dim, TextAnchor anchor = TextAnchor.UpperLeft)
    {
        if (string.IsNullOrEmpty(text)) return;
        GUIStyle source = baseStyle ?? windowText;
        GUILayout.Label(text, BlockStyle(source, SmallFontSize, FontStyle.Normal, anchor, ToneColor(tone, source)));
    }

    /// <summary>A body-size line in a tone, for a cell of a hand-made row.</summary>
    public static void Cell(string text, GUIStyle baseStyle, Tone tone = Tone.Plain, float width = 0f, TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false)
    {
        GUIStyle source = baseStyle ?? windowText;
        int bodySize = source.fontSize > 0 ? source.fontSize : BodyFontSize;
        GUIStyle style = BlockStyle(source, bodySize, bold ? FontStyle.Bold : FontStyle.Normal, anchor, ToneColor(tone, source));
        if (width > 0f) GUILayout.Label(text ?? string.Empty, style, GUILayout.Width(width));
        else GUILayout.Label(text ?? string.Empty, style);
    }

    /// <summary>A cell as tall as the buttons beside it, its text centred on their line (a label or value next to − + or an action).</summary>
    public static void ButtonRowCell(string text, GUIStyle baseStyle, float width, float height, Tone tone = Tone.Plain, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
    {
        GUIStyle source = baseStyle ?? windowText;
        int bodySize = source.fontSize > 0 ? source.fontSize : BodyFontSize;
        GUIStyle style = BlockStyle(source, bodySize, bold ? FontStyle.Bold : FontStyle.Normal, anchor, ToneColor(tone, source));
        if (width > 0f) GUILayout.Label(text ?? string.Empty, style, GUILayout.Width(width), GUILayout.Height(height));
        else GUILayout.Label(text ?? string.Empty, style, GUILayout.Height(height));
    }

    /// <summary>Reserves a square the height of a text line and draws <paramref name="icon"/> in it (nothing when null).</summary>
    public static void InlineIcon(Texture icon)
    {
        float s = Scale;
        float size = Mathf.Round(InlineIconSize * s);
        Rect r = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
        if (icon && Event.current.type == EventType.Repaint)
            GUI.DrawTexture(r, icon, ScaleMode.ScaleToFit);
        GUILayout.Space(Mathf.Round(InlineIconGap * s));
    }
}
