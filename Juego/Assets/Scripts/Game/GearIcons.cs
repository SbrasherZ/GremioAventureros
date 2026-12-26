using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Item icon lookup and placeholder rendering for the Boss's inventory slots, backpack cells and tooltips.
public static class GearIcons
{
    const float IconBorderWidth = 2f;
    const float PlaceholderGlyphAlpha = 0.36f;
    const float PlaceholderGlyphHeightRatio = 0.50f;
    const int PlaceholderGlyphMinFontSize = 12;

    static readonly Color IconTileColor = new Color(0.06f, 0.09f, 0.14f, 0.92f);

    static Texture2D whiteTex;
    static GUIStyle glyphStyle;
    static int glyphStyleVersion = -1;

    const string IconFolder = "Iconos/";
    static readonly Dictionary<string, Texture2D> iconCache = new Dictionary<string, Texture2D>();

    // Item icon from Resources/Iconos/<id>.png (rendered in Blender from the 3D model).
    // Supports resources, all 18 weapon families, and all 7 armour/garment slots.
    public static Texture2D Of(GearItem item)
    {
        if (item == null) return null;
        if (item.Kind == GearKind.Resource) return OfResource(item.ResourceId);
        if (item.Kind == GearKind.Weapon && item.Weapon != null)
            return OfWeapon(item.Weapon);
        if (item.Kind is GearKind.Armour or GearKind.Garment)
            return OfResource("armadura_" + item.Slot.ToString().ToLowerInvariant());
        return null;
    }

    public static Texture2D OfWeapon(Weapon w) =>
        w == null ? null : OfResource("arma_" + w.Family.ToString().ToLowerInvariant());

    // Same lookup by resource id, for the inline icons of lists outside the inventory (what an adventurer carries, the storeroom).
    public static Texture2D OfResource(string resourceId)
    {
        if (string.IsNullOrEmpty(resourceId)) return null;
        if (iconCache.TryGetValue(resourceId, out Texture2D cached)) return cached;
        Texture2D icon = Resources.Load<Texture2D>(IconFolder + resourceId);
        iconCache[resourceId] = icon;
        return icon;
    }

    // Draws the item's icon inside rect (or a dim letter placeholder while no icon art exists), framed by its rarity colour.
    public static void Draw(Rect rect, GearItem item, Color rarity, string placeholderName = null)
    {
        if (rect.width <= 0f || rect.height <= 0f) return;

        float border = Mathf.Max(1f, Mathf.Round(IconBorderWidth * UiTheme.Scale));
        DrawSolid(rect, IconTileColor);

        var inner = new Rect(
            rect.x + border,
            rect.y + border,
            Mathf.Max(0f, rect.width - border * 2f),
            Mathf.Max(0f, rect.height - border * 2f));

        // Subtle rarity-tinted studio backdrop so every inventory cell pops with color.
        if (item != null)
            DrawSolid(inner, Color.Lerp(IconTileColor, rarity, 0.22f));

        Texture2D icon = Of(item);
        if (icon != null)
        {
            GUI.DrawTexture(inner, icon, ScaleMode.ScaleToFit);
        }
        else if (item != null)
        {
            string glyph = PlaceholderGlyph(item, placeholderName);
            if (!string.IsNullOrEmpty(glyph))
            {
                EnsureGlyphStyle();
                glyphStyle.fontSize = Mathf.Max(PlaceholderGlyphMinFontSize, Mathf.RoundToInt(inner.height * PlaceholderGlyphHeightRatio));
                var prevColor = GUI.contentColor;
                GUI.contentColor = new Color(rarity.r, rarity.g, rarity.b, PlaceholderGlyphAlpha);
                GUI.Label(inner, glyph, glyphStyle);
                GUI.contentColor = prevColor;
            }
        }

        DrawBorder(rect, rarity, border);
    }

    static string PlaceholderGlyph(GearItem item, string placeholderName)
    {
        if (item.Kind == GearKind.Resource)
            return FirstLetter(!string.IsNullOrEmpty(placeholderName) ? placeholderName : item.ResourceId);
        string source = item.Kind == GearKind.Weapon
            ? GearText.TypeLine(item)
            : GearText.SlotName(item.Slot);
        return FirstLetter(source);
    }

    static string FirstLetter(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (!char.IsWhiteSpace(c))
                return char.ToUpperInvariant(c).ToString();
        }
        return "";
    }

    static void EnsureGlyphStyle()
    {
        if (glyphStyle != null && glyphStyleVersion == UiTheme.Version) return;
        glyphStyleVersion = UiTheme.Version;
        glyphStyle = new GUIStyle(UiTheme.WindowText)
        {
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        glyphStyle.normal.textColor = Color.white;
        glyphStyle.hover.textColor = Color.white;
        glyphStyle.active.textColor = Color.white;
        glyphStyle.focused.textColor = Color.white;
    }

    static Texture2D WhiteTex()
    {
        if (whiteTex != null) return whiteTex;
        whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
        };
        whiteTex.SetPixel(0, 0, Color.white);
        whiteTex.Apply();
        return whiteTex;
    }

    static void DrawSolid(Rect rect, Color color)
    {
        var prev = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, WhiteTex());
        GUI.color = prev;
    }

    static void DrawBorder(Rect rect, Color color, float thickness)
    {
        DrawSolid(new Rect(rect.x, rect.y, rect.width, thickness), color);
        DrawSolid(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
        DrawSolid(new Rect(rect.x, rect.y, thickness, rect.height), color);
        DrawSolid(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
    }
}
