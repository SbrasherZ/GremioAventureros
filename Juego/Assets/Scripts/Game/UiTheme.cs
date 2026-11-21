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

    static readonly Dictionary<Color32, Texture2D> solidTextures = new();
    static readonly Dictionary<(Color32 fill, Color32 border), Texture2D> framedTextures = new();
    static Texture2D whiteTex;

    static int lastHeight = -1;
    static UiStyle lastStyle = (UiStyle)(-1);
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

    public static float Scale => Mathf.Clamp(Screen.height / 900f, 0.85f, 1.6f);

    public static int BodyFontSize => Mathf.RoundToInt(16f * Scale);
    public static int SmallFontSize => Mathf.RoundToInt(13f * Scale);
    public static int TitleFontSize => Mathf.RoundToInt(18f * Scale);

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
        bool inOnGui = Event.current != null;
        if (!dirty && h == lastHeight && style == lastStyle && window != null && (!inOnGui || builtWithSkin))
            return;

        Build(style, h, inOnGui);
    }

    static void Build(UiStyle style, int screenHeight, bool inOnGui)
    {
        lastStyle = style;
        lastHeight = screenHeight;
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
}
