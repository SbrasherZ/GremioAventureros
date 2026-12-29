using System.Collections.Generic;
using System.Text;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;

// Marks the local centre, rotation and size of one paper notice on a MissionBoard so contract text can be attached later.
public sealed class NoticeSlot : MonoBehaviour
{
    public float Width;
    public float Height;
}

// Attaches real contract text onto the NoticeSlot markers of a built MissionBoard.
public static class BoardNotices
{
    // Glyphs rasterised at 64 px (48 before) and drawn bold in near-black ink, on a paper that glows a little, so the notices
    // read in the dim hall (author, 2026-12-03: "no se ven mucho, por el color de las letras"). Same letter size as before.
    const int TextFontSize = 64;
    const float TextCharacterSize = 0.0030f;
    const float MinTextCharacterSize = 0.0015f;
    const float CoverGlow = 0.35f;            // share of the paper colour it emits, so the hall's light does not grey it
    const string CrownLabel = "<color=#8a1c12>De la Corona</color>";
    const float TextHorizontalFill = 0.88f;
    const float TextLineSpacing = 1.05f;
    const float TextTopMargin = 0.036f;
    const float TextBottomMargin = 0.050f;
    const float TextOffsetZ = -0.0031f;
    const float CoverOffsetZ = -0.0024f;
    const float CoverThickness = 0.0006f;
    const float CoverWidthRatio = 0.96f;
    const float CoverHeightRatio = 0.94f;
    const int MaxNameCharsPerLine = 14;
    const int MaxNameLines = 2;
    const int MaxTotalLines = 6;
    const string NightLabel = "Noche";
    const string BloodMoonLabel = "Luna de sangre";
    const string CombinedTagLabel = "Noche · Sangre";

    static readonly Color CoverColor = new Color(0.98f, 0.94f, 0.82f);
    static readonly Color InkColor = new Color(0.06f, 0.04f, 0.03f, 1f);

    static Font cachedFont;
    static Material coverMaterial;

    public static void Attach(GameObject board, IReadOnlyList<ContractRow> rows)
    {
        if (!board || rows == null || rows.Count == 0) return;

        var slots = board.GetComponentsInChildren<NoticeSlot>();
        int count = Mathf.Min(slots.Length, rows.Count);
        if (count == 0) return;

        ProceduralMesh.Init();
        var font = GetFont();
        var coverMat = GetCoverMaterial();

        for (int i = 0; i < count; i++)
            AttachSlot(slots[i], rows[i], font, coverMat);
    }

    static Font GetFont()
    {
        if (!cachedFont)
            cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return cachedFont;
    }

    static Material GetCoverMaterial()
    {
        if (!coverMaterial)
        {
            coverMaterial = new Material(Furniture.Tinted(CoverColor, Furniture.Plaster, 0.5f, 0.05f).Material);
            coverMaterial.EnableKeyword("_EMISSION");
            coverMaterial.SetColor("_EmissionColor", CoverColor * CoverGlow);
        }
        return coverMaterial;
    }

    static void AttachSlot(NoticeSlot slot, ContractRow row, Font font, Material coverMat)
    {
        var cover = new GameObject("Fondo", typeof(MeshFilter), typeof(MeshRenderer));
        cover.transform.SetParent(slot.transform, false);
        cover.transform.localPosition = new Vector3(0f, 0f, CoverOffsetZ);
        cover.transform.localRotation = Quaternion.identity;
        cover.transform.localScale = new Vector3(slot.Width * CoverWidthRatio, slot.Height * CoverHeightRatio, CoverThickness);
        cover.GetComponent<MeshFilter>().sharedMesh = ProceduralMesh.cube;
        var coverRenderer = cover.GetComponent<MeshRenderer>();
        coverRenderer.sharedMaterial = coverMat;
        coverRenderer.shadowCastingMode = ShadowCastingMode.Off;
        coverRenderer.receiveShadows = false;

        var textGo = new GameObject("Texto");
        textGo.transform.SetParent(slot.transform, false);
        textGo.transform.localPosition = new Vector3(0f, slot.Height * 0.5f - TextTopMargin, TextOffsetZ);
        textGo.transform.localRotation = Quaternion.identity;

        var tm = textGo.AddComponent<TextMesh>();
        if (font != null) tm.font = font;
        tm.fontSize = TextFontSize;
        tm.characterSize = TextCharacterSize;
        tm.lineSpacing = TextLineSpacing;
        tm.anchor = TextAnchor.UpperCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = InkColor;
        tm.fontStyle = FontStyle.Bold;
        tm.richText = true;
        tm.text = FormatNotice(row, slot.Height);
        FitTextWidth(tm, font, slot.Width);

        var textRenderer = textGo.GetComponent<MeshRenderer>();
        if (font != null)
        {
            textRenderer.sharedMaterial = Furniture.PaintedLabelMaterial(font); // tests depth: no ink through walls or papers
            Furniture.TrackLabel(tm, font);
        }
        textRenderer.shadowCastingMode = ShadowCastingMode.Off;
        textRenderer.receiveShadows = false;
    }

    static void FitTextWidth(TextMesh tm, Font font, float paperWidth)
    {
        if (!tm || !font || string.IsNullOrEmpty(tm.text) || paperWidth <= 0f) return;
        float maxMeters = paperWidth * CoverWidthRatio * TextHorizontalFill;
        font.RequestCharactersInTexture(tm.text, TextFontSize, tm.fontStyle);
        float maxLinePixels = 0f;
        float linePixels = 0f;
        bool inTag = false;
        for (int i = 0; i < tm.text.Length; i++)
        {
            char c = tm.text[i];
            if (c == '<') inTag = true;
            if (inTag) { if (c == '>') inTag = false; continue; } // rich-text tags take no room
            if (c == '\n')
            {
                if (linePixels > maxLinePixels) maxLinePixels = linePixels;
                linePixels = 0f;
                continue;
            }
            if (font.GetCharacterInfo(c, out CharacterInfo info, TextFontSize, tm.fontStyle))
                linePixels += info.advance;
        }
        if (linePixels > maxLinePixels) maxLinePixels = linePixels;
        float widthMeters = maxLinePixels * TextCharacterSize * 0.1f;
        if (widthMeters > maxMeters && widthMeters > 0f)
            tm.characterSize = Mathf.Max(MinTextCharacterSize, TextCharacterSize * (maxMeters / widthMeters));
    }

    static string FormatNotice(ContractRow row, float paperHeight)
    {
        float lineHeight = TextFontSize * TextCharacterSize * 0.1f * TextLineSpacing;
        float usableHeight = Mathf.Max(0f, paperHeight - TextTopMargin - TextBottomMargin);
        int maxLines = Mathf.Min(MaxTotalLines, Mathf.Max(1, Mathf.FloorToInt(usableHeight / lineHeight)));

        var lines = new List<string>(maxLines)
        {
            $"{row.Rank} {DisplayText.Of(row.Kind)}"
        };
        if (row.Stake == RivalStake.CrownSpecial && lines.Count < maxLines) lines.Add(CrownLabel); // the rival takes it tomorrow

        var wrappedName = WrapName(row.Name, MaxNameCharsPerLine, MaxNameLines);
        for (int i = 0; i < wrappedName.Count && lines.Count < maxLines; i++)
            lines.Add(wrappedName[i]);

        if (lines.Count < maxLines)
            lines.Add(Currency.Format(row.Reward));

        if (row.Night && row.BloodMoon)
        {
            if (lines.Count + 2 <= maxLines)
            {
                lines.Add(NightLabel);
                lines.Add(BloodMoonLabel);
            }
            else if (lines.Count < maxLines)
            {
                lines.Add(CombinedTagLabel);
            }
        }
        else if (row.Night && lines.Count < maxLines)
        {
            lines.Add(NightLabel);
        }
        else if (row.BloodMoon && lines.Count < maxLines)
        {
            lines.Add(BloodMoonLabel);
        }

        if (lines.Count < maxLines)
            lines.Add(DaysLine(row.DaysLeft));

        var sb = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
        {
            if (i > 0) sb.Append('\n');
            sb.Append(lines[i]);
        }
        return sb.ToString();
    }

    static string DaysLine(int daysLeft) =>
        daysLeft == ContractList.NoDeadline ? "Sin plazo"
        : daysLeft <= 1 ? "Vence hoy" // it leaves at the next dawn, as the board's window says
        : $"Quedan {daysLeft} días";

    static List<string> WrapName(string name, int maxChars, int maxLines)
    {
        var lines = new List<string>(maxLines);
        if (string.IsNullOrWhiteSpace(name) || maxChars <= 0 || maxLines <= 0) return lines;

        string remaining = name.Trim();
        while (remaining.Length > 0 && lines.Count < maxLines)
        {
            if (remaining.Length <= maxChars)
            {
                lines.Add(remaining);
                break;
            }
            if (lines.Count == maxLines - 1)
            {
                int cut = Mathf.Max(0, maxChars - 1);
                lines.Add(remaining.Substring(0, cut).TrimEnd() + "…");
                break;
            }
            int split = remaining.LastIndexOf(' ', maxChars);
            if (split <= 0)
            {
                lines.Add(remaining.Substring(0, maxChars));
                remaining = remaining.Substring(maxChars).TrimStart();
            }
            else
            {
                lines.Add(remaining.Substring(0, split).TrimEnd());
                remaining = remaining.Substring(split + 1).TrimStart();
            }
        }
        return lines;
    }
}
