using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The trades' games on screen (rules in CraftingMinigames.cs): each trade its own scene, a card that tells how it is played before
// it starts, and its answer to each blow, stir, pour or rune. The clock waits for the first press. A or D, or the mouse, steers.
public sealed class CraftingMinigameHud : MonoBehaviour
{
    const float Width = 720f, Height = 520f, FlashSeconds = 0.7f;

    static CraftingMinigameHud instance;
    static AudioClip anvilClip;

    ICraftingMinigame active;
    Action<ICraftingMinigame> onFinished;
    string activeTitle;
    Texture activeThing;
    float flashTimer, hammerTime = 9f, shake;
    string flashLabel;
    Color flashColor = Color.white;
    bool started, mouseSteers;
    int openedFrame;
    bool handsOff; // a test plays it
    Rect steerField; // on the screen: where the mouse's x means 0 to 1
    Vector2 burstAt;
    Color burstColour;
    int burstCount;
    readonly List<(float at, float x, bool good)> trail = new List<(float, float, bool)>();

    // Also on the frame it closes: the Esc that closed it is not the menu's below.
    public static bool IsOpen => instance != null && (instance.active != null || instance.closedFrame == Time.frameCount);
    int closedFrame = -1;

    // thing: the picture of what is being made or looked at.
    public static void Open(ICraftingMinigame session, string title, Action<ICraftingMinigame> callback, Texture thing = null)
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
        instance.activeThing = thing;
        instance.onFinished = callback;
        instance.flashTimer = 0f;
        instance.flashLabel = null;
        instance.started = instance.mouseSteers = false;
        instance.openedFrame = Time.frameCount;
        instance.hammerTime = 9f;
        instance.shake = 0f;
        instance.trail.Clear();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public static void Close()
    {
        if (instance == null) return;
        instance.active = null;
        instance.onFinished = null;
        instance.closedFrame = Time.frameCount;
    }

    void Update()
    {
        if (active == null || handsOff) return;
        var k = Keyboard.current;
        var m = Mouse.current;
        if (k != null && k.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }
        if (Time.frameCount <= openedFrame + 1) return; // the click that opened it

        bool held = (k != null && k.spaceKey.isPressed) || (m != null && m.leftButton.isPressed);
        bool pressed = (k != null && k.spaceKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
        if (!started)
        {
            started = pressed;
            return;
        }
        float axis = 0f;
        if (k != null)
        {
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) axis -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) axis += 1f;
        }
        if (axis != 0f) mouseSteers = false;
        else if (m != null && Mathf.Abs(m.delta.ReadValue().x) > 0.5f) mouseSteers = true;
        if (mouseSteers && axis == 0f && MarkerOf(active) is float at && steerField.width > 1f)
            axis = Mathf.Clamp(((m.position.ReadValue().x - steerField.x) / steerField.width - at) * 40f, -1f, 1f);

        Step(Time.unscaledDeltaTime, held, pressed, axis);
    }

    static float? MarkerOf(ICraftingMinigame g) => g switch { TailorSeamSession t => t.NeedleX, TannerCutSession t => t.BladeX, AppraiserLensSession a => a.LensPos, _ => null };

    void Step(float dt, bool held, bool pressed, float axis)
    {
        int marks = active.Marks, spills = active is AlchemistCauldronSession pot ? pot.Overboils : 0;
        active.Tick(dt, held, pressed, axis);

        if (active is TailorSeamSession seam && (trail.Count == 0 || seam.Elapsed - trail[trail.Count - 1].at > 0.045f)) trail.Add((seam.Elapsed, seam.NeedleX, seam.Aligned));
        if (active is TannerCutSession hide && (trail.Count == 0 || hide.Progress - trail[trail.Count - 1].at > 0.012f)) trail.Add((hide.Progress, hide.BladeX, hide.Aligned));
        if (active.Marks > marks) Answer(active is AlchemistCauldronSession after && after.Overboils > spills);

        hammerTime += dt;
        shake = Mathf.MoveTowards(shake, 0f, dt * 4f);
        if (flashTimer > 0f) flashTimer -= dt;
        if (!active.Completed) return;
        var done = active;
        var cb = onFinished;
        active = null;
        onFinished = null;
        cb?.Invoke(done);
    }

    // What the screen and the ear say of the last blow, stir, pour or rune.
    void Answer(bool spilled)
    {
        var grade = active.LastGrade;
        flashTimer = FlashSeconds;
        (flashLabel, flashColor) = spilled ? (Loc.T("¡SE DESBORDÓ!", "BOILED OVER!"), HudKit.Danger)
            : active is AppraiserLensSession ? (Loc.T("¡RUNA LEÍDA!", "RUNE READ!"), HudKit.Gold)
            : grade switch
            {
                HitGrade.Perfect => (Loc.T("¡PERFECTO!", "PERFECT!"), HudKit.Gold),
                HitGrade.Great => (Loc.T("¡MUY BIEN!", "GREAT!"), HudKit.Light),
                HitGrade.Good => (Loc.T("BIEN", "GOOD"), HudKit.Good),
                _ => (Loc.T("FALLASTE", "MISS"), HudKit.Danger),
            };
        if (active is BlacksmithRingSession smith)
        {
            hammerTime = 0f;
            shake = grade == HitGrade.Miss ? 0.4f : 1f;
            PlayAnvilClang(grade, smith.PerfectStreak);
        }
        else if (grade == HitGrade.Miss) GuildSfx.PlayWaxStamp();
        else GuildSfx.PlayCoinClink();
        burstColour = flashColor;
        burstCount = grade switch { HitGrade.Perfect => 30, HitGrade.Great => 20, HitGrade.Good => 12, _ => 5 };
    }

    static float P(float v) => HudKit.Px(v);

    void OnGUI()
    {
        if (active == null) return;
        GUI.depth = -50; // over the panel it was opened from
        var r = HudKit.BeginMenu(Width, Height, activeTitle ?? DisplayText.Of(active.Job), out bool close, dim: 0.72f);
        var page = new Rect(r.x + P(26f), r.y + P(54f), r.width - P(52f), r.height - P(104f));
        burstAt = page.center;

        switch (active)
        {
            case BlacksmithRingSession g: DrawSmith(page, g); break;
            case CookFlameSession g: DrawCook(page, g); break;
            case AlchemistCauldronSession g: DrawAlchemist(page, g); break;
            case TailorSeamSession g:
                var cloth = Work(page, g.Elapsed / g.Duration, g.NormalizedScore, g.Elapsed);
                HudKit.DrawSeam(cloth, g, trail);
                SteerWithin(cloth);
                break;
            case TannerCutSession g:
                var hide = Work(page, 1f - g.Elapsed / TannerCutSession.MaxSeconds, g.NormalizedScore / Mathf.Max(0.02f, g.Progress), g.Progress);
                hide = new Rect(hide.center.x - hide.height * 0.55f, hide.y, hide.height * 1.1f, hide.height);
                HudKit.DrawHide(hide, g, trail);
                SteerWithin(new Rect(hide.x + hide.width * 0.08f, hide.y, hide.width * 0.84f, hide.height));
                break;
            case AppraiserLensSession g:
                var desk = Work(page, 1f - g.Elapsed / AppraiserLensSession.MaxSeconds, g.Found / (float)AppraiserLensSession.Runes, 0f, stars: false);
                HudKit.DrawLens(desk, g, activeThing);
                SteerWithin(desk);
                burstAt = new Vector2(desk.x + g.LensPos * desk.width, desk.center.y);
                break;
        }

        if (burstCount > 0 && Event.current.type == EventType.Repaint)
        {
            HudKit.Burst(burstAt, burstColour, burstCount, 320f);
            burstCount = 0;
        }
        if (flashTimer > 0f && flashLabel != null)
        {
            float t = 1f - flashTimer / FlashSeconds, up = P(46f) * t;
            HudKit.Text(new Rect(page.x, page.y + P(24f) - up * 0.4f, page.width, P(50f)), flashLabel, 30f + 8f * Mathf.Clamp01(1f - t * 5f), new Color(flashColor.r, flashColor.g, flashColor.b, Mathf.Clamp01(flashTimer / 0.25f)), big: true, anchor: TextAnchor.MiddleCenter, outline: true);
        }
        DrawKeys(r);
        if (!started) DrawHow(r);
        HudKit.EndMenu();
        if (close) Close();
    }

    // The strip above the work: how much is left, and how good it goes; returns the room under it.
    static Rect Work(Rect page, float left, float good, float sinceStart, bool stars = true)
    {
        HudKit.Bar(new Rect(page.x + P(8f), page.y + P(4f), page.width - P(150f), P(12f)), left, HudKit.Light);
        if (stars) DrawStars(page, sinceStart > 0.05f ? good : 0f);
        return new Rect(page.x, page.y + P(28f), page.width, page.height - P(28f));
    }

    static void DrawStars(Rect page, float score) =>
        HudKit.Stars(new Vector2(page.xMax - P(58f), page.y + P(10f)), P(28f), StarsOf(MinigameQualityRules.FromScore(score)));

    public static int StarsOf(CraftQuality q) => (int)q + 1;

    void SteerWithin(Rect r)
    {
        if (Event.current.type != EventType.Repaint) return;
        float wide = GUI.matrix.m00 * r.width;
        steerField = new Rect(GUI.matrix.m00 * r.x + GUI.matrix.m03, 0f, wide, 1f);
    }

    void DrawSmith(Rect page, BlacksmithRingSession g)
    {
        var room = Work(page, g.CurrentStrike / (float)g.TotalStrikes, g.CurrentStrike > 0 ? g.NormalizedScore * g.TotalStrikes / g.CurrentStrike : 0f, g.CurrentStrike);
        float push = shake * P(5f) * Mathf.Sin(Time.unscaledTime * 80f);
        var anvil = new Rect(room.center.x - P(190f) + push, room.yMax - P(178f), P(380f), P(190f));
        HudKit.Flame(new Rect(room.x + P(4f), room.yMax - P(150f), P(150f), P(150f)), 0.6f);
        HudKit.DrawAnvil(anvil);

        // The piece on the anvil: each blow lands on another part of it.
        float size = P(190f), hot = 1f - 0.75f * g.CurrentStrike / g.TotalStrikes;
        var piece = new Vector2(anvil.center.x, anvil.y - P(6f));
        HudKit.Glow(piece, size * 0.62f, new Color(1f, 0.42f, 0.08f, 0.55f * hot));
        if (activeThing) HudKit.Turned(piece, size, size, activeThing, Color.Lerp(Color.white, new Color(1f, 0.52f, 0.16f), hot), 0f);
        else HudKit.Fill(new Rect(piece.x - size * 0.45f, piece.y - P(12f), size * 0.9f, P(24f)), Color.Lerp(new Color(0.6f, 0.64f, 0.72f), new Color(1f, 0.5f, 0.12f), hot));

        int n = hammerTime < 0.12f ? g.CurrentStrike - 1 : g.CurrentStrike; // the ring stays where the hammer falls
        float side = Mathf.Sin(n * 2.4f + 0.7f);
        var spot = new Vector2(piece.x + side * size * 0.26f, piece.y - side * size * 0.20f);
        burstAt = spot;
        if (!g.Completed && hammerTime >= 0.12f) HudKit.DrawBlow(spot, P(118f), g);
        float up = hammerTime < 0.05f ? 0f : Mathf.Clamp01((hammerTime - 0.05f) / 0.28f);
        HudKit.DrawHammer(spot + new Vector2(P(176f), P(12f)), P(200f), Mathf.Lerp(-6f, 52f, 1f - (1f - up) * (1f - up)));
        HudKit.Text(new Rect(room.xMax - P(190f), room.y, P(186f), P(24f)), Loc.T($"Golpe {Mathf.Min(g.CurrentStrike + 1, g.TotalStrikes)} de {g.TotalStrikes}", $"Blow {Mathf.Min(g.CurrentStrike + 1, g.TotalStrikes)} of {g.TotalStrikes}"), 15f, HudKit.White, anchor: TextAnchor.MiddleRight);
        if (g.PerfectStreak > 1) HudKit.Text(new Rect(room.xMax - P(190f), room.y + P(24f), P(186f), P(30f)), Loc.T($"Racha ×{g.PerfectStreak}", $"Streak ×{g.PerfectStreak}"), 21f, HudKit.Gold, big: true, anchor: TextAnchor.MiddleRight, outline: true);
    }

    void DrawCook(Rect page, CookFlameSession g)
    {
        var room = Work(page, g.Elapsed / g.Duration, g.TimeInZone / Mathf.Max(0.2f, g.Elapsed), g.Elapsed);
        HudKit.Gauge(new Rect(room.x + P(22f), room.y + P(26f), P(34f), room.height - P(46f)), g.Heat, g.TargetCenter - g.TargetHalfWidth, g.TargetCenter + g.TargetHalfWidth, g.InZone, new Color(1f, 0.45f + 0.35f * (1f - g.Heat), 0.14f));
        var pot = new Rect(room.center.x - P(150f), room.center.y - P(66f), P(300f), P(190f));
        HudKit.Flame(new Rect(pot.x + P(30f), pot.yMax - P(26f), pot.width - P(60f), P(82f)), 0.15f + g.Heat);
        bool burning = g.Heat > g.TargetCenter + g.TargetHalfWidth;
        HudKit.DrawPot(pot, burning ? new Color(0.45f, 0.22f, 0.10f) : new Color(0.86f, 0.52f, 0.20f), g.Heat);
        var top = new Vector2(pot.center.x, pot.y + P(46f));
        float turn = g.StirSide != 0 ? 0f : Time.unscaledTime * 1.2f;
        if (activeThing) HudKit.Turned(top + new Vector2(Mathf.Cos(turn) * P(16f), Mathf.Sin(turn) * P(5f)), P(84f), P(84f), activeThing, new Color(1f, 1f, 1f, 0.92f), Mathf.Sin(Time.unscaledTime * 2f) * 7f);
        burstAt = top;
        if (g.StirSide == 0) return;
        // The stir it asks for: an arrow, its key and the time left.
        float cx = pot.center.x + g.StirSide * P(205f), cy = room.y + P(100f), nudge = Mathf.PingPong(Time.unscaledTime * 60f, P(12f)) * g.StirSide;
        HudKit.Dial(new Rect(cx - P(44f), cy - P(44f), P(88f), P(88f)), g.StirLeft / CookFlameSession.StirSeconds, HudKit.Gold);
        for (int i = 0; i < 2; i++)
            HudKit.Line(new Vector2(cx + nudge + g.StirSide * P(16f), cy), new Vector2(cx + nudge - g.StirSide * P(8f), cy + (i == 0 ? -P(22f) : P(22f))), P(9f), HudKit.Gold);
        HudKit.Key(cx - P(12f), cy + P(66f), g.StirSide < 0 ? "A" : "D");
        HudKit.Text(new Rect(cx - P(80f), cy - P(78f), P(160f), P(28f)), Loc.T("¡Revuelve!", "Stir!"), 20f, HudKit.White, big: true, anchor: TextAnchor.MiddleCenter, outline: true);
    }

    static readonly Color[] Brews = { new Color(0.24f, 0.62f, 0.90f), new Color(0.36f, 0.80f, 0.42f), new Color(0.88f, 0.42f, 0.72f), new Color(0.95f, 0.72f, 0.24f), new Color(0.62f, 0.44f, 0.95f), new Color(0.30f, 0.86f, 0.80f) };

    void DrawAlchemist(Rect page, AlchemistCauldronSession g)
    {
        var room = Work(page, g.AddedReagents / (float)g.RequiredReagents, g.Marks > 0 ? g.NormalizedScore * g.RequiredReagents / Mathf.Max(1, g.AddedReagents) : 0f, g.Marks);
        Color brew = Brews[g.AddedReagents % Brews.Length];
        if (g.Heat > 0.9f) brew = Color.Lerp(brew, HudKit.Danger, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 24f));
        float jump = g.Heat > 0.85f ? Mathf.Sin(Time.unscaledTime * 60f) * P(3f) * g.Heat : 0f;
        var pot = new Rect(room.center.x - P(170f) + jump, room.center.y - P(60f), P(340f), P(220f));
        HudKit.Flame(new Rect(pot.x + P(40f), pot.yMax - P(26f), pot.width - P(80f), P(76f)), g.Heat);
        HudKit.DrawPot(pot, brew, g.Heat);
        burstAt = new Vector2(pot.center.x, pot.y + P(50f));
        HudKit.Gauge(new Rect(room.x + P(22f), room.y + P(26f), P(34f), room.height - P(46f)), g.Heat, g.Target - g.GoodBand, g.Target + g.GoodBand, Mathf.Abs(g.Heat - g.Target) <= g.GoodBand, brew, (g.Target - g.PerfectBand, g.Target + g.PerfectBand));
        // The flasks still to pour.
        for (int i = 0; i < g.RequiredReagents; i++)
        {
            var at = new Vector2(room.xMax - P(34f), room.y + P(48f) + i * P(58f));
            bool poured = i < g.AddedReagents, next = i == g.AddedReagents;
            Color c = Brews[(i + 1) % Brews.Length];
            float a = poured ? 0.25f : 1f, tilt = next ? Mathf.Sin(Time.unscaledTime * 3f) * 8f : 0f;
            if (next) HudKit.Glow(at, P(38f), new Color(c.r, c.g, c.b, 0.55f));
            HudKit.Disc(new Rect(at.x - P(17f), at.y - P(12f), P(34f), P(34f)), new Color(0.80f, 0.92f, 1f, 0.35f * a));
            HudKit.Disc(new Rect(at.x - P(14f), at.y - P(8f), P(28f), P(28f)), new Color(c.r, c.g, c.b, a));
            HudKit.Turned(at + new Vector2(0f, -P(17f)), P(10f), P(16f), Texture2D.whiteTexture, new Color(0.80f, 0.92f, 1f, 0.6f * a), tilt);
        }
    }

    // ---- Words ----

    (string how, string[] keys) How() => active switch
    {
        BlacksmithRingSession => (Loc.T("Golpea justo cuando el anillo blanco llega al dorado. Cada anillo se cierra a otra velocidad.", "Strike just as the white ring reaches the gold one. Each ring closes at another speed."), new[] { Loc.T("Clic", "Click"), Loc.T("golpear", "strike") }),
        CookFlameSession => (Loc.T("Mantén para avivar el fuego y suelta para bajarlo: el calor va dentro de la franja. Cuando la olla lo pida, revuelve hacia el lado que marca.", "Hold to feed the fire, let go to lower it: keep the heat within the band. When the pot asks, stir to the side shown."), new[] { Loc.T("Clic", "Click"), Loc.T("mantener el fuego", "hold for fire"), "A D", Loc.T("revolver", "stir") }),
        AlchemistCauldronSession => (Loc.T("Mantén para calentar y suelta en la marca dorada: ahí cae el reactivo. Si llega arriba, se desborda.", "Hold to heat and let go at the gold mark: the reagent falls then. At the brim it boils over."), new[] { Loc.T("Clic", "Click"), Loc.T("mantener y soltar", "hold and let go") }),
        TailorSeamSession => (Loc.T("La tela avanza sola: lleva la aguja sobre la línea de tiza.", "The cloth runs by itself: keep the needle on the chalk line."), new[] { "A D", Loc.T("o el ratón: mover la aguja", "or the mouse: move the needle") }),
        TannerCutSession => (Loc.T("Mantén para cortar y sigue la veta. En las curvas afloja, pero no tardes: el cuero se seca.", "Hold to cut and follow the grain. Ease off in the bends, but don't linger: the hide dries."), new[] { Loc.T("Clic", "Click"), Loc.T("mantener el corte", "hold to cut"), "A D", Loc.T("o el ratón: guiar", "or the mouse: steer") }),
        _ => (Loc.T("Hay cuatro runas escondidas y se mueven un poco. La lupa se enciende al acercarte: síguelas para leerlas.", "Four runes are hidden and sway a little. The lens lights up as you near one: follow it to read it."), new[] { "A D", Loc.T("o el ratón: mover la lupa", "or the mouse: move the lens") }),
    };

    void DrawKeys(Rect r)
    {
        var keys = How().keys;
        float total = 0f;
        for (int i = 0; i < keys.Length; i += 2) total += KeyWidth(keys[i]) + HudKit.Measure(keys[i + 1], 14f).x + P(26f);
        float x = r.center.x - total * 0.5f, y = r.yMax - P(26f);
        for (int i = 0; i < keys.Length; i += 2)
        {
            x = HudKit.Key(x, y, keys[i]);
            float w = HudKit.Measure(keys[i + 1], 14f).x;
            HudKit.Text(new Rect(x, y - P(12f), w, P(24f)), keys[i + 1], 14f, HudKit.White);
            x += w + P(26f);
        }
    }

    static float KeyWidth(string key) => Mathf.Max(P(23f), HudKit.Measure(key, 14f).x + P(12f)) + P(9f);

    void DrawHow(Rect r)
    {
        HudKit.Fill(r, new Color(0.02f, 0.035f, 0.10f, 0.62f));
        string how = How().how;
        float w = P(470f), h = HudKit.Height(how, 17f, w - P(52f)) + P(104f);
        var card = new Rect(r.center.x - w * 0.5f, r.center.y - h * 0.5f, w, h);
        HudKit.Fill(card, new Color(0.03f, 0.065f, 0.18f, 0.97f));
        HudKit.Window(card, HudKit.Gold);
        HudKit.Text(new Rect(card.x + P(26f), card.y + P(20f), w - P(52f), h), how, 17f, HudKit.White, anchor: TextAnchor.UpperLeft, wrap: true);
        float glow = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f);
        string go = Loc.T("empezar", "start"), key = Loc.T("Clic", "Click");
        float total = KeyWidth(key) + HudKit.Measure(go, 19f, true).x, x = HudKit.Key(card.center.x - total * 0.5f, card.yMax - P(36f), key);
        HudKit.Text(new Rect(x, card.yMax - P(52f), P(200f), P(32f)), go, 19f, new Color(HudKit.Pale.r, HudKit.Pale.g, HudKit.Pale.b, glow), big: true);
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
        if (BatchMute.Active || GameSettings.UnderTest) return;
        var src = instance.GetComponent<AudioSource>();
        if (!src) src = instance.gameObject.AddComponent<AudioSource>();
        src.pitch = grade switch
        {
            HitGrade.Perfect => 1.15f + Mathf.Min(streak, 6) * 0.04f,
            HitGrade.Great => 1.0f,
            HitGrade.Good => 0.88f,
            _ => 0.62f,
        };
        src.PlayOneShot(anvilClip, 0.55f * GameAudio.SfxVolume);
    }
}
