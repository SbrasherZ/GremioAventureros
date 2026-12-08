using UnityEngine;

// Full-screen loading overlay shown across scene transitions until the new scene boots and settles.
public sealed class LoadingScreen : MonoBehaviour
{
    public const int LoadingMinFrames = 10;
    public const float LoadingMinSeconds = 0.6f;
    public const float LoadingMaxSeconds = 12f;
    public const float FadeOutSeconds = 0.25f;

    const float MaxWaitProgress = 0.9f;
    const float ProgressRate = 2.8f;

    static LoadingScreen active;

    public static bool Open => active != null;

    string title;
    string line;
    bool booted;
    int framesAfterBoot;
    float bootTime;
    float showTime;
    bool fadingOut;
    float fadeElapsed;
    float alpha = 1f;
    float progress;

    Texture2D pixel;
    GUIStyle titleStyle;
    GUIStyle lineStyle;

    public static LoadingScreen Show(string title, string line)
    {
        if (active != null)
        {
            Destroy(active.gameObject);
            active = null;
        }

        var go = new GameObject("LoadingScreen");
        DontDestroyOnLoad(go);
        var screen = go.AddComponent<LoadingScreen>();
        screen.title = title ?? string.Empty;
        screen.line = line ?? string.Empty;
        screen.showTime = Time.unscaledTime;
        active = screen;
        return screen;
    }

    public void MarkBooted()
    {
        if (booted) return;
        booted = true;
        framesAfterBoot = 0;
        bootTime = Time.unscaledTime;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (fadingOut)
        {
            fadeElapsed += dt;
            alpha = Mathf.Clamp01(1f - fadeElapsed / FadeOutSeconds);
            if (fadeElapsed >= FadeOutSeconds)
            {
                if (active == this) active = null;
                Destroy(gameObject);
            }
            return;
        }

        float animDt = Mathf.Min(dt, 0.1f);
        progress = Mathf.Lerp(progress, MaxWaitProgress, 1f - Mathf.Exp(-ProgressRate * animDt));

        bool ready;
        if (!booted)
        {
            // The scene never came up (load failed before its boot ran): never leave the player behind a black screen.
            ready = Time.unscaledTime - showTime >= LoadingMaxSeconds;
        }
        else
        {
            framesAfterBoot++;
            float elapsed = Time.unscaledTime - bootTime;
            bool minMet = framesAfterBoot >= LoadingMinFrames && elapsed >= LoadingMinSeconds;
            ready = elapsed >= LoadingMaxSeconds || (minMet && !IsShaderCompiling());
        }
        if (!ready) return;

        fadingOut = true;
        fadeElapsed = 0f;
        progress = 1f;
    }

    void OnGUI()
    {
        if (alpha <= 0f) return;

        GUI.depth = -1000;
        EnsureResources();

        float w = Screen.width;
        float h = Screen.height;
        float scale = Mathf.Clamp(h / 1080f, 0.7f, 1.5f);

        Color prevColor = GUI.color;

        GUI.color = new Color(0.05f, 0.05f, 0.07f, alpha);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), pixel);

        titleStyle.fontSize = Mathf.RoundToInt(44f * scale);
        lineStyle.fontSize = Mathf.RoundToInt(20f * scale);

        float textWidth = w * 0.8f;
        float textX = (w - textWidth) * 0.5f;
        float cy = h * 0.5f;

        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(new Rect(textX, cy - 64f * scale, textWidth, 64f * scale), title, titleStyle);
        if (!string.IsNullOrEmpty(line))
            GUI.Label(new Rect(textX, cy + 6f * scale, textWidth, 32f * scale), line, lineStyle);

        float barWidth = Mathf.Max(240f, Mathf.Min(w * 0.45f, 520f * scale));
        float barHeight = Mathf.Max(4f, Mathf.Round(6f * scale));
        float barX = (w - barWidth) * 0.5f;
        float barY = cy + 52f * scale;

        GUI.color = new Color(0.16f, 0.17f, 0.21f, alpha);
        GUI.DrawTexture(new Rect(barX, barY, barWidth, barHeight), pixel);

        float fillWidth = barWidth * Mathf.Clamp01(progress);
        if (fillWidth > 0f)
        {
            GUI.color = new Color(0.84f, 0.68f, 0.35f, alpha);
            GUI.DrawTexture(new Rect(barX, barY, fillWidth, barHeight), pixel);
        }

        GUI.color = prevColor;
    }

    void OnDestroy()
    {
        if (active == this) active = null;
        if (pixel != null)
        {
            Destroy(pixel);
            pixel = null;
        }
    }

    void EnsureResources()
    {
        if (pixel == null)
        {
            pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            pixel.SetPixel(0, 0, Color.white);
            pixel.Apply();
        }

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
            };
            titleStyle.normal.textColor = new Color(0.95f, 0.92f, 0.85f, 1f);
        }

        if (lineStyle == null)
        {
            lineStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
            };
            lineStyle.normal.textColor = new Color(0.72f, 0.70f, 0.67f, 1f);
        }
    }

    static bool IsShaderCompiling()
    {
#if UNITY_EDITOR
        return UnityEditor.ShaderUtil.anythingCompiling;
#else
        return false;
#endif
    }
}
