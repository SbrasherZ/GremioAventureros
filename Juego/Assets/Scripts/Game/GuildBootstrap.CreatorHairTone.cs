using AdventurersGuild.Core;
using UnityEngine;

// Creator, Peinado: «Dos colores» under the hair colour. Off by default; switched on it opens the second colour,
// its style and the three bars (author, 2026-11-25). Values live in the look (HairToneLook.From reads them).
public partial class GuildBootstrap
{
    static readonly string[] HairToneStyleNames = { "Puntas", "Raíces", "Mechas", "Coletas / atrás", "Flequillo" }; // HairToneStyle order
    const int HairToneStylesPerRow = 3;
    readonly ColorPicker creatorHairTonePicker = new ColorPicker();

    static readonly string[] HairToneStyleNamesEn = { "Tips", "Roots", "Streaks", "Tails / back", "Bangs" };

    void DrawCreatorHairTone(float s)
    {
        float btnH = Mathf.Round(CreatorControlButtonHeight * s);
        float gap = Mathf.Round(CreatorRowGap * s);
        bool on = draftLook.Get("hair_two_tone") == 1;
        Color prev = GUI.contentColor;

        GUILayout.Space(gap);
        GUILayout.BeginHorizontal();
        GUILayout.Label(Loc.T("Dos colores", "Two-tone hair"), UiTheme.WindowText);
        GUILayout.FlexibleSpace();
        GUI.contentColor = on ? UiTheme.AccentColor : prev;
        if (UiTheme.FitButton(on ? Loc.T("Sí", "Yes") : Loc.T("No", "No"), UiTheme.Button, Mathf.Round(CreatorArrowButtonWidth * s * 2f), btnH))
            draftLook.Set("hair_two_tone", on ? 0 : 1);
        GUI.contentColor = prev;
        GUILayout.EndHorizontal();
        if (!on) return;

        GUILayout.Label(Loc.T("Estilo de dos colores", "Two-tone style"), UiTheme.WindowText);
        int style = draftLook.Get("hair_tone_style");
        for (int row = 0; row < HairToneStyleNames.Length; row += HairToneStylesPerRow)
        {
            GUILayout.BeginHorizontal();
            for (int i = row; i < Mathf.Min(row + HairToneStylesPerRow, HairToneStyleNames.Length); i++)
            {
                GUI.contentColor = i == style ? UiTheme.AccentColor : prev;
                string styleLabel = Loc.IsEnglish ? HairToneStyleNamesEn[i] : HairToneStyleNames[i];
                if (UiTheme.FitButton(styleLabel, UiTheme.Button, btnH))
                    draftLook.Set("hair_tone_style", i);
            }
            GUI.contentColor = prev;
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(gap * 0.5f);
        GUILayout.Label(Loc.T("Segundo color", "Secondary colour"), UiTheme.WindowText);
        var (r, g, b) = ColorCode.Unpack(HairToneLook.From(draftLook).Rgb2);
        var second = new Color(r, g, b);
        if (creatorHairTonePicker.Draw(ref second, s))
            draftLook.Set("hair_color_2", ColorCode.FreeValue(ColorCode.Pack(second.r, second.g, second.b)));

        HairToneBar("hair_tone_start", Loc.T("Dónde empieza el cambio", "Transition start"), HairToneTuning.DefaultStart, s);
        HairToneBar("hair_tone_soft", Loc.T("Difuminado", "Blend softness"), HairToneTuning.DefaultSoft, s);
        HairToneBar("hair_tone_streaks", Loc.T("Cantidad de mechas", "Streak density"), HairToneTuning.DefaultStreaks, s);
    }

    void HairToneBar(string id, string label, int fallback, float s)
    {
        int current = draftLook.Get(id, fallback);
        GUILayout.Space(Mathf.Round(CreatorRowGap * s) * 0.5f);
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, UiTheme.WindowText);
        GUILayout.FlexibleSpace();
        GUILayout.Label(current.ToString(), UiTheme.WindowSmall);
        GUILayout.EndHorizontal();
        int next = Mathf.Clamp(Mathf.RoundToInt(GUILayout.HorizontalSlider(current, 0, 100)), 0, 100);
        if (next != current) draftLook.Set(id, next);
    }
}
