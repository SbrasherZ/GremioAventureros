using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Rendering;

// A name over someone's head in the world: text with a dark drop shadow, turned to whichever camera renders it (the
// Boss's or a screenshot's), a little larger with distance so it stays readable on stream, faded out past Near and hidden
// past Far. Walls hide it. Cheap: two text meshes per tag, re-coloured only when the fade changes.
public class NameTag : MonoBehaviour
{
    public static readonly Color GuildColor = new Color(0.95f, 0.93f, 0.88f), ViewerColor = new Color(1f, 0.78f, 0.28f), StaffColor = new Color(0.55f, 0.92f, 0.86f);
    const string RankColor = "#c9b892", SubtitleColor = "#f2cf66";
    const float Near = 11, Far = 17, LineHeight = 0.115f; // metres; the tag is this tall at 7 m and closer, up to 1.6 times further away
    const int FontSize = 64, SubtitleFontSize = 44;

    static readonly List<NameTag> Tags = new List<NameTag>();
    static Font font;
    static float characterSize;

    TextMesh text, shadow;
    MeshRenderer textRenderer, shadowRenderer;
    Color color;
    float shownAlpha = -1;

    // name in color; rank (may be null) after it, in a muted gold; optional subtitle on a second line.
    // Names are already free of markup (ChatCommands.SanitizeName).
    public static NameTag Create(Transform parent, string name, string rank, Color color, string subtitle = null)
    {
        if (!font)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            characterSize = LineHeight * 10f / FontSize; // a TextMesh line is about fontSize × characterSize / 10 units
        }
        var go = new GameObject("Placa de nombre");
        go.transform.SetParent(parent, false);
        var tag = go.AddComponent<NameTag>();
        tag.color = color;
        name = SpanishText.Polish(name);
        string plain = rank == null ? name : $"{name} {rank}";
        string rich = rank == null ? name : $"{name} <color={RankColor}>{rank}</color>";
        if (!string.IsNullOrEmpty(subtitle))
        {
            plain += $"\n<size={SubtitleFontSize}>{subtitle}</size>";
            rich += $"\n<size={SubtitleFontSize}><color={SubtitleColor}>{subtitle}</color></size>";
        }
        (tag.shadow, tag.shadowRenderer) = Text(go.transform, new Vector3(0.007f, -0.007f, 0.01f), plain);
        (tag.text, tag.textRenderer) = Text(go.transform, Vector3.zero, rich);
        tag.Fade(1);
        return tag;
    }

    static (TextMesh, MeshRenderer) Text(Transform parent, Vector3 offset, string content)
    {
        var go = new GameObject("Texto");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = offset;
        var t = go.AddComponent<TextMesh>();
        t.font = font;
        t.fontSize = FontSize;
        t.characterSize = characterSize;
        t.anchor = TextAnchor.LowerCenter;
        t.alignment = TextAlignment.Center;
        t.richText = true;
        t.text = content;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = font.material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return (t, r);
    }

    void OnEnable()
    {
        if (Tags.Count == 0) RenderPipelineManager.beginCameraRendering += Facing;
        Tags.Add(this);
    }

    void OnDisable()
    {
        Tags.Remove(this);
        if (Tags.Count == 0) RenderPipelineManager.beginCameraRendering -= Facing;
    }

    static void Facing(ScriptableRenderContext context, Camera camera)
    {
        var from = camera.transform.position;
        var rotation = camera.transform.rotation;
        foreach (var tag in Tags) tag.Face(from, rotation);
    }

    void Face(Vector3 from, Quaternion rotation)
    {
        float distance = Vector3.Distance(from, transform.position);
        float alpha = 1 - Mathf.InverseLerp(Near, Far, distance);
        bool show = alpha > 0.02f;
        textRenderer.enabled = shadowRenderer.enabled = show;
        if (!show) return;
        transform.rotation = rotation;
        transform.localScale = Vector3.one * Mathf.Clamp(distance / 7f, 0.75f, 1.6f);
        Fade(alpha);
    }

    void Fade(float alpha)
    {
        if (Mathf.Abs(alpha - shownAlpha) < 0.04f) return;
        shownAlpha = alpha;
        text.color = new Color(color.r, color.g, color.b, alpha);
        shadow.color = new Color(0, 0, 0, 0.75f * alpha);
    }
}
