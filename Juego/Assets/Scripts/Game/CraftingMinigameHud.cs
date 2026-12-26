using System;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Interactive visual HUD + synthesized anvil SFX for all 6 exclusive job minigames.
public sealed class CraftingMinigameHud : MonoBehaviour
{
    static CraftingMinigameHud instance;
    static AudioClip anvilClip;
    static Texture2D ringTex;

    ICraftingMinigame active;
    Action<ICraftingMinigame> onFinished;
    string activeTitle;
    float flashTimer;
    string flashLabel;
    Color flashColor = Color.white;
    float hammerAngle;

    public static bool IsOpen => instance != null && instance.active != null;

    public static void Open(ICraftingMinigame session, string title, Action<ICraftingMinigame> callback)
    {
        if (session == null) return;
        if (instance == null)
        {
            var go = new GameObject("CraftingMinigameHud");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CraftingMinigameHud>();
        }
        instance.active = session;
        instance.activeTitle = title;
        instance.onFinished = callback;
        instance.flashTimer = 0f;
        instance.flashLabel = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public static void Close()
    {
        if (instance == null) return;
        instance.active = null;
        instance.onFinished = null;
    }

    void Update()
    {
        if (active == null) return;
        var k = Keyboard.current;
        var m = Mouse.current;
        if (k != null && k.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        bool held = (k != null && k.spaceKey.isPressed) || (m != null && m.leftButton.isPressed);
        bool pressed = (k != null && k.spaceKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
        float axis = 0f;
        if (k != null)
        {
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) axis -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) axis += 1f;
        }

        int prevStrike = active is BlacksmithRingSession bs0 ? bs0.CurrentStrike : 0;
        active.Tick(Time.unscaledDeltaTime, held, pressed, axis);

        if (active is BlacksmithRingSession bs && bs.CurrentStrike > prevStrike)
        {
            hammerAngle = 42f;
            PlayAnvilClang(bs.LastGrade, bs.PerfectStreak);
            flashTimer = 0.55f;
            (flashLabel, flashColor) = bs.LastGrade switch
            {
                HitGrade.Perfect => (Loc.T("¡PERFECTO!", "PERFECT!"), new Color(1f, 0.85f, 0.22f)),
                HitGrade.Great => (Loc.T("¡MUY BIEN!", "GREAT!"), new Color(0.28f, 0.72f, 1f)),
                HitGrade.Good => (Loc.T("BIEN", "GOOD"), new Color(0.38f, 0.92f, 0.48f)),
                _ => (Loc.T("FALLADO", "MISS"), new Color(0.96f, 0.30f, 0.26f)),
            };
        }

        hammerAngle = Mathf.MoveTowards(hammerAngle, 0f, Time.unscaledDeltaTime * 180f);
        if (flashTimer > 0f) flashTimer -= Time.unscaledDeltaTime;

        if (active.Completed)
        {
            var done = active;
            var cb = onFinished;
            active = null;
            onFinished = null;
            cb?.Invoke(done);
        }
    }

    void OnGUI()
    {
        if (active == null) return;
        float s = UiTheme.Scale;
        float w = 440f * s, h = 370f * s;
        var box = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUI.Box(box, GUIContent.none, UiTheme.Window);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        UiTheme.Corners(box);

        var titleStyle = new GUIStyle(UiTheme.WindowTitle) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(18f * s) };
        GUI.Label(new Rect(box.x + 12f * s, box.y + 12f * s, w - 24f * s, 28f * s), activeTitle ?? active.Job.ToString(), titleStyle);

        var body = new Rect(box.x + 20f * s, box.y + 48f * s, w - 40f * s, h - 92f * s);
        switch (active)
        {
            case BlacksmithRingSession bs: DrawBlacksmith(body, bs, s); break;
            case CookFlameSession ck: DrawCook(body, ck, s); break;
            case AlchemistCauldronSession al: DrawAlchemist(body, al, s); break;
            case TailorSeamSession tl: DrawTailor(body, tl, s); break;
            case TannerCutSession tn: DrawTanner(body, tn, s); break;
            case AppraiserLensSession ap: DrawAppraiser(body, ap, s); break;
        }

        string hint = active switch
        {
            BlacksmithRingSession => Loc.T("Clic / Espacio al coincidir el anillo dorado · Esc cancelar", "Click / Space on the gold ring · Esc cancel"),
            CookFlameSession => Loc.T("Mantén Espacio/Clic para subir llama · Esc cancelar", "Hold Space/Click to raise flame · Esc cancel"),
            AlchemistCauldronSession => Loc.T("Mantén Espacio para purgar · Pulsa en zona verde · Esc cancelar", "Hold Space to vent · Tap in green zone · Esc cancel"),
            TailorSeamSession => Loc.T("A / D para seguir la costura · Esc cancelar", "A / D to follow seam · Esc cancel"),
            TannerCutSession => Loc.T("Mantén Espacio + A/D para cortar por la veta · Esc cancelar", "Hold Space + A/D along hide grain · Esc cancel"),
            _ => Loc.T("A / D para enfocar la lupa rúnica · Esc cancelar", "A / D to focus rune lens · Esc cancel"),
        };
        var hintStyle = new GUIStyle(UiTheme.WindowSmall) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(box.x + 12f * s, box.yMax - 30f * s, w - 24f * s, 22f * s), hint, hintStyle);
    }

    void DrawBlacksmith(Rect body, BlacksmithRingSession bs, float s)
    {
        EnsureRingTexture();
        Vector2 c = new Vector2(body.center.x, body.center.y - 8f * s);
        float maxR = Mathf.Min(body.width, body.height) * 0.44f;

        void DrawCircle(float normR, Color col)
        {
            float d = maxR * 2f * Mathf.Clamp01(normR);
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - d * 0.5f, c.y - d * 0.5f, d, d), ringTex);
            GUI.color = Color.white;
        }

        // Green -> Blue -> Gold target bands.
        DrawCircle(BlacksmithRingSession.TargetRadius + bs.GoodBand, new Color(0.28f, 0.85f, 0.40f, 0.45f));
        DrawCircle(BlacksmithRingSession.TargetRadius + bs.GreatBand, new Color(0.25f, 0.65f, 1.0f, 0.60f));
        DrawCircle(BlacksmithRingSession.TargetRadius + bs.PerfectBand, new Color(1.0f, 0.82f, 0.20f, 0.90f));
        // Shrinking approach ring.
        DrawCircle(bs.ApproachRadius, new Color(1f, 0.97f, 0.86f, 0.95f));

        // Center progress & hammer feedback.
        var infoStyle = new GUIStyle(UiTheme.WindowText) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(14f * s) };
        GUI.Label(new Rect(body.x, body.y, body.width, 24f * s),
            Loc.T($"Golpe {bs.CurrentStrike}/{bs.TotalStrikes} · Puntaje {bs.NormalizedScore * 100f:0}% · Racha {bs.PerfectStreak}",
                  $"Strike {bs.CurrentStrike}/{bs.TotalStrikes} · Score {bs.NormalizedScore * 100f:0}% · Streak {bs.PerfectStreak}"), infoStyle);

        if (flashTimer > 0f && !string.IsNullOrEmpty(flashLabel))
        {
            var fs = new GUIStyle(UiTheme.WindowTitle) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(22f * s) };
            fs.normal.textColor = flashColor;
            GUI.Label(new Rect(c.x - 110f * s, c.y - 18f * s, 220f * s, 36f * s), flashLabel, fs);
        }

        // Simple swinging hammer bar on the right.
        var prev = GUI.matrix;
        Vector2 pivot = new Vector2(c.x + maxR * 0.82f, c.y + maxR * 0.25f);
        GUIUtility.RotateAroundPivot(-hammerAngle, pivot);
        GUI.color = new Color(0.55f, 0.36f, 0.20f);
        GUI.DrawTexture(new Rect(pivot.x - 4f * s, pivot.y - 44f * s, 8f * s, 48f * s), Texture2D.whiteTexture);
        GUI.color = new Color(0.76f, 0.78f, 0.84f);
        GUI.DrawTexture(new Rect(pivot.x - 16f * s, pivot.y - 54f * s, 32f * s, 16f * s), Texture2D.whiteTexture);
        GUI.matrix = prev;
        GUI.color = Color.white;
    }

    static void DrawBarGame(Rect body, string top, float targetMin, float targetMax, float marker, Color zoneCol, Color markerCol, float progress, float s)
    {
        var st = new GUIStyle(UiTheme.WindowText) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        GUI.Label(new Rect(body.x, body.y + 8f * s, body.width, 24f * s), top, st);

        var track = new Rect(body.x + 24f * s, body.center.y - 22f * s, body.width - 48f * s, 44f * s);
        GUI.color = new Color(0.08f, 0.10f, 0.14f, 0.95f);
        GUI.DrawTexture(track, Texture2D.whiteTexture);
        float z0 = track.x + Mathf.Clamp01(targetMin) * track.width;
        float z1 = track.x + Mathf.Clamp01(targetMax) * track.width;
        GUI.color = zoneCol;
        GUI.DrawTexture(new Rect(z0, track.y + 2f, Mathf.Max(4f, z1 - z0), track.height - 4f), Texture2D.whiteTexture);
        float mx = track.x + Mathf.Clamp01(marker) * track.width;
        GUI.color = markerCol;
        GUI.DrawTexture(new Rect(mx - 4f * s, track.y - 6f * s, 8f * s, track.height + 12f * s), Texture2D.whiteTexture);

        var prog = new Rect(track.x, track.yMax + 26f * s, track.width, 16f * s);
        GUI.color = new Color(0.10f, 0.12f, 0.16f, 0.92f);
        GUI.DrawTexture(prog, Texture2D.whiteTexture);
        GUI.color = new Color(0.95f, 0.78f, 0.24f);
        GUI.DrawTexture(new Rect(prog.x + 2f, prog.y + 2f, (prog.width - 4f) * Mathf.Clamp01(progress), prog.height - 4f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    static void DrawCook(Rect body, CookFlameSession ck, float s) =>
        DrawBarGame(body,
            Loc.T($"Punto de cocción · {ck.NormalizedScore * 100f:0}% · Buff +{ck.NormalizedScore * 50f:0}%",
                  $"Heat control · {ck.NormalizedScore * 100f:0}% · Buff +{ck.NormalizedScore * 50f:0}%"),
            ck.TargetCenter - ck.TargetHalfWidth, ck.TargetCenter + ck.TargetHalfWidth, ck.Heat,
            new Color(0.96f, 0.56f, 0.16f, 0.70f), new Color(1f, 0.92f, 0.35f), ck.Elapsed / ck.Duration, s);

    static void DrawAlchemist(Rect body, AlchemistCauldronSession al, float s) =>
        DrawBarGame(body,
            Loc.T($"Reactivos {al.AddedReagents}/{al.RequiredReagents} · Presión {al.Pressure * 100f:0}% · Desbordes {al.Overboils}",
                  $"Reagents {al.AddedReagents}/{al.RequiredReagents} · Pressure {al.Pressure * 100f:0}% · Overboils {al.Overboils}"),
            0.0f, 0.78f, al.Pressure,
            new Color(0.24f, 0.86f, 0.44f, 0.55f), al.Pressure > 0.78f ? Color.red : Color.cyan,
            al.AddedReagents / (float)Mathf.Max(1, al.RequiredReagents), s);

    static void DrawTailor(Rect body, TailorSeamSession tl, float s) =>
        DrawBarGame(body,
            Loc.T($"Costura · Precisión {tl.NormalizedScore * 100f:0}%", $"Stitching · Accuracy {tl.NormalizedScore * 100f:0}%"),
            tl.SeamX - tl.Tolerance, tl.SeamX + tl.Tolerance, tl.NeedleX,
            new Color(0.70f, 0.45f, 0.95f, 0.60f), Color.white, tl.Elapsed / tl.Duration, s);

    static void DrawTanner(Rect body, TannerCutSession tn, float s) =>
        DrawBarGame(body,
            Loc.T($"Corte de cuero · Precisión {tn.NormalizedScore * 100f:0}%", $"Hide cutting · Accuracy {tn.NormalizedScore * 100f:0}%"),
            tn.GrainX - tn.Tolerance, tn.GrainX + tn.Tolerance, tn.BladeX,
            new Color(0.72f, 0.48f, 0.24f, 0.65f), new Color(0.95f, 0.95f, 0.98f), tn.Progress, s);

    static void DrawAppraiser(Rect body, AppraiserLensSession ap, float s) =>
        DrawBarGame(body,
            Loc.T($"Foco de lupa rúnica · Claridad {ap.Clarity * 100f:0}%", $"Rune lens focus · Clarity {ap.Clarity * 100f:0}%"),
            ap.FocusPoint - ap.FocusBand, ap.FocusPoint + ap.FocusBand, ap.LensPos,
            new Color(0.24f, 0.82f, 1.0f, 0.65f), new Color(1f, 0.90f, 0.35f), ap.Clarity, s);

    static void EnsureRingTexture()
    {
        if (ringTex) return;
        const int sz = 128;
        ringTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[sz * sz];
        float half = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                float alpha = d >= 0.84f && d <= 0.98f ? 1f - Mathf.Abs(d - 0.91f) / 0.075f : 0f;
                px[y * sz + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            }
        ringTex.SetPixels(px);
        ringTex.Apply();
    }

    static void PlayAnvilClang(HitGrade grade, int streak)
    {
        if (anvilClip == null)
        {
            const int sr = 44100;
            int len = sr / 3;
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 11f);
                data[i] = (Mathf.Sin(t * 2f * Mathf.PI * 1040f) * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 2280f) * 0.3f) * env;
            }
            anvilClip = AudioClip.Create("anvil_clang", len, 1, sr, false);
            anvilClip.SetData(data, 0);
        }
        var src = instance.GetComponent<AudioSource>();
        if (!src) src = instance.gameObject.AddComponent<AudioSource>();
        src.pitch = grade switch
        {
            HitGrade.Perfect => 1.15f + Mathf.Min(streak, 6) * 0.04f,
            HitGrade.Great => 1.0f,
            HitGrade.Good => 0.88f,
            _ => 0.62f,
        };
        src.PlayOneShot(anvilClip, 0.55f);
    }
}
