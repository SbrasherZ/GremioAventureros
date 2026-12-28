using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// What moves in the menus: they open with a small jump, buttons shine under the mouse, fire, bubbles, steam and sparks, and the
// scene of a thing being made or won (Reveal). All drawn from two soft textures; nothing here changes the game.
public static partial class HudKit
{
    static Texture2D glow, rays, star, pot, anvil, hammer, hide, cloth, needle, knife;

    static float Now => Time.unscaledTime;
    static float Frac(float v) => v - Mathf.Floor(v);
    static float Hash(float v) => Frac(Mathf.Sin(v * 12.9898f + 4.1f) * 43758.547f);

    // Past 1 and back: for what pops in.
    static float Pop(float t)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + 2.2f * t * t * t + 1.2f * t * t;
    }

    // ---- Opening ----

    const float OpenSeconds = 0.18f, OpenGap = 0.25f;
    static readonly Dictionary<string, (float from, float seen)> openings = new Dictionary<string, (float, float)>();
    static Color menuColour = Color.white;

    // 0 to 1 while the menu of that name comes in.
    static Rect underHand;
    static float underHandAt = -9f, tickAt = -9f;

    // The sound of a thing that can be pressed. Ticks once as the pointer comes over it, not while a list scrolls under it.
    static void Feel(Rect r, bool click)
    {
        if (click) { GuildSfx.PlayMenuClick(); return; }
        if (!Painting || !Over(r)) return;
        bool same = Now - underHandAt < 0.2f && Mathf.Abs(underHand.x - r.x) < 3f && Mathf.Abs(underHand.y - r.y) < 3f;
        underHand = r;
        underHandAt = Now;
        if (same || Now - tickAt < 0.07f) return;
        tickAt = Now;
        GuildSfx.PlayMenuHover();
    }

    static float Opening(string name)
    {
        float now = Now;
        if (!openings.TryGetValue(name, out var o) || now - o.seen > OpenGap || now < o.from)
        {
            o.from = now;
            GuildSfx.PlayMenuOpen();
        }
        o.seen = now;
        openings[name] = o;
        return Mathf.Clamp01((now - o.from) / OpenSeconds);
    }

    // ---- Soft shapes ----

    // A soft light, round.
    public static void Glow(Vector2 c, float radius, Color col)
    {
        if (!Painting) return;
        if (!glow) glow = Paint(64, 64, (x, y) =>
        {
            float d = Mathf.Clamp01(1f - Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 31.5f);
            return new Color(1f, 1f, 1f, d * d * (3f - 2f * d));
        });
        Picture(new Rect(c.x - radius, c.y - radius, radius * 2f, radius * 2f), glow, col);
    }

    public static void Disc(Rect r, Color col)
    {
        if (!Painting) return;
        EnsureTextures();
        Picture(r, disc, col);
    }

    static void RingAt(Vector2 c, float radius, Color col, float share = 1f)
    {
        if (Painting) Picture(new Rect(c.x - radius, c.y - radius, radius * 2f, radius * 2f), Ring(share), col);
    }

    static void Picture(Rect r, Texture t, Color col)
    {
        Color prev = GUI.color;
        GUI.color = new Color(col.r, col.g, col.b, col.a * prev.a);
        GUI.DrawTexture(r, t);
        GUI.color = prev;
    }

    // A picture turned (degrees) and sized around its middle.
    public static void Turned(Vector2 c, float w, float h, Texture t, Color col, float degrees)
    {
        if (!Painting || !t) return;
        var before = GUI.matrix;
        GUIUtility.RotateAroundPivot(degrees, c);
        Picture(new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h), t, col);
        GUI.matrix = before;
    }

    // Fire standing on the bottom of r; heat 0 to 1 sets how tall and how lively.
    public static void Flame(Rect r, float heat)
    {
        if (!Painting) return;
        const int tongues = 22;
        heat = Mathf.Clamp01(heat);
        Glow(new Vector2(r.center.x, r.yMax - r.height * 0.15f), r.width * (0.5f + 0.25f * heat), new Color(1f, 0.45f, 0.1f, 0.30f + 0.25f * heat));
        for (int i = 0; i < tongues; i++)
        {
            float life = Frac(Now * (0.9f + 0.7f * Hash(i)) + Hash(i + 40f));
            float side = (Hash(i + 80f) - 0.5f) * (1f - life * 0.75f);
            float x = r.center.x + side * r.width * 0.72f + Mathf.Sin(Now * 7f + i) * r.width * 0.025f;
            float y = r.yMax - life * r.height * (0.35f + 0.65f * heat);
            var c = life < 0.35f ? Color.Lerp(new Color(1f, 0.95f, 0.62f), new Color(1f, 0.68f, 0.16f), life / 0.35f) : Color.Lerp(new Color(1f, 0.68f, 0.16f), new Color(0.86f, 0.16f, 0.05f), (life - 0.35f) / 0.65f);
            c.a = (1f - life) * (0.45f + 0.4f * heat);
            Glow(new Vector2(x, y), r.width * 0.17f * (1.15f - life) * (0.7f + 0.5f * heat), c);
        }
    }

    // Puffs going up from the bottom of r.
    public static void Steam(Rect r, float amount, Color col)
    {
        if (!Painting || amount <= 0f) return;
        for (int i = 0; i < 9; i++)
        {
            float life = Frac(Now * (0.28f + 0.18f * Hash(i + 7f)) + Hash(i + 3f));
            var at = new Vector2(r.x + r.width * (0.2f + 0.6f * Hash(i + 11f)) + Mathf.Sin(Now * 1.3f + i * 2f) * r.width * 0.06f, r.yMax - life * r.height);
            Glow(at, r.width * (0.10f + 0.14f * life), new Color(col.r, col.g, col.b, 0.34f * amount * Mathf.Sin(life * Mathf.PI)));
        }
    }

    // Bubbles that swell and burst on a surface seen from above (r, an oval).
    public static void Bubbles(Rect r, float amount, Color col)
    {
        if (!Painting) return;
        int n = Mathf.RoundToInt(4f + 14f * Mathf.Clamp01(amount));
        for (int i = 0; i < n; i++)
        {
            float beat = Now * (0.6f + 0.9f * Hash(i + 21f) + amount * 0.8f) + Hash(i + 5f), life = Frac(beat), turn = Mathf.Floor(beat);
            float a = Hash(i + turn * 3.7f) * Mathf.PI * 2f, d = Mathf.Sqrt(Hash(i + turn * 1.9f + 9f)) * 0.40f;
            var at = new Vector2(r.center.x + Mathf.Cos(a) * d * r.width, r.center.y + Mathf.Sin(a) * d * r.height);
            float size = r.width * (0.02f + 0.035f * Hash(i)) * (0.4f + life);
            Disc(new Rect(at.x - size, at.y - size, size * 2f, size * 2f), new Color(col.r, col.g, col.b, 0.75f * (1f - life * life)));
            Disc(new Rect(at.x - size * 0.5f, at.y - size * 0.6f, size * 0.5f, size * 0.5f), new Color(1f, 1f, 1f, 0.55f * (1f - life)));
        }
    }

    // ---- Sparks ----

    struct Spark { public Vector2 From, Speed; public float Born, Life, Size, Fall; public Color Tint; }
    static readonly List<Spark> sparks = new List<Spark>();

    // Sparks flying from a point of the menu being drawn; EndMenu draws them.
    public static void Burst(Vector2 at, Color col, int count = 18, float speed = 260f, float fall = 520f, float size = 5f)
    {
        for (int i = 0; i < count; i++)
        {
            float a = Random.value * Mathf.PI * 2f, v = Px(speed) * (0.35f + 0.65f * Random.value);
            sparks.Add(new Spark { From = at, Speed = new Vector2(Mathf.Cos(a), Mathf.Sin(a) - 0.45f) * v, Born = Now, Life = 0.35f + 0.45f * Random.value, Size = Px(size) * (0.5f + Random.value), Fall = Px(fall), Tint = Color.Lerp(col, Color.white, Random.value * 0.5f) });
        }
    }

    static void DrawSparks()
    {
        if (!Painting) return;
        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            var p = sparks[i];
            float t = Now - p.Born;
            if (t >= p.Life || t < 0f) { sparks.RemoveAt(i); continue; }
            var at = p.From + p.Speed * t + Vector2.up * (0.5f * p.Fall * t * t);
            float left = 1f - t / p.Life;
            Glow(at, p.Size * 1.6f, new Color(p.Tint.r, p.Tint.g, p.Tint.b, 0.5f * left));
            Fill(new Rect(at.x - p.Size * 0.3f, at.y - p.Size * 0.3f, p.Size * 0.6f, p.Size * 0.6f), new Color(1f, 1f, 1f, left));
        }
    }

    // ---- Stars ----

    public static void Stars(Vector2 centre, float size, int lit, int of = 3, float shown = 99f)
    {
        if (!Painting) return;
        if (!star) star = Paint(64, 64, (x, y) =>
        {
            float dx = x - 31.5f, dy = y - 29.5f, a = Mathf.Atan2(dx, dy), step = Mathf.PI * 0.4f;
            float near = Mathf.Abs(Mathf.Repeat(a + step * 0.5f, step) - step * 0.5f) / (step * 0.5f); // 0 at a point, 1 between two
            float half = step * 0.5f, tip = 30f, dip = 13f, edge = tip * dip * Mathf.Sin(half) / (tip * Mathf.Sin(near * half) + dip * Mathf.Sin(half - near * half));
            return new Color(1f, 1f, 1f, Mathf.Clamp01(edge - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f));
        });
        for (int i = 0; i < of; i++)
        {
            var c = new Vector2(centre.x + (i - (of - 1) * 0.5f) * size * 1.15f, centre.y);
            Turned(c, size, size, star, new Color(0.10f, 0.18f, 0.40f, 0.9f), 0f);
            if (i >= lit) continue;
            float t = Pop((shown - i * 0.16f) / 0.28f);
            if (shown < i * 0.16f) continue;
            Glow(c, size * 0.9f * t, new Color(1f, 0.78f, 0.25f, 0.35f));
            Turned(c, size * 0.88f * t, size * 0.88f * t, star, Gold, (1f - t) * 90f);
        }
    }

    // ---- The scene of something made or won ----

    public enum Scene { Magic, Furnace, Anvil, Cauldron, Pan, Bench }

    const float MakeSeconds = 0.95f, RevealSeconds = 3.4f, RevealFade = 0.25f;
    static Scene revealScene;
    static Texture revealFrom, revealTo;
    static string revealTitle, revealLine;
    static Color revealColour;
    static int revealStars, revealBlows;
    static float revealAt = -100f;
    static bool revealLanded;

    // Over the menu on screen: what goes in, the making, and what comes out. stars 0: none; from null: straight to the prize.
    public static void Reveal(Scene scene, Texture from, Texture to, string title, string line, Color? colour = null, int stars = 0)
    {
        revealScene = scene;
        revealFrom = from;
        revealTo = to;
        revealTitle = title;
        revealLine = line;
        revealColour = colour ?? Gold;
        revealStars = stars;
        revealAt = from ? Now : Now - MakeSeconds;
        revealLanded = false;
        revealBlows = 0;
    }

    public static bool Revealing => Now - revealAt < RevealSeconds && Now >= revealAt;
    public static void DropReveal() => revealAt = -100f;

    // A click while it shows only sends it away; before the buttons of the menu see it.
    static void TakeRevealClick()
    {
        if (!Revealing || Event.current == null || Event.current.type != EventType.MouseDown) return;
        if (Now - revealAt > MakeSeconds) DropReveal();
        else revealAt = Now - MakeSeconds; // no waiting for the making either
        Event.current.Use();
    }

    static void DrawReveal(Rect menu)
    {
        if (!Painting || !Revealing) return;
        float t = Now - revealAt, a = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((RevealSeconds - t) / RevealFade);
        if (!revealFrom) a = Mathf.Clamp01((RevealSeconds - t) / RevealFade);
        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a);
        Fill(menu, new Color(0.015f, 0.03f, 0.09f, 0.82f));
        var c = new Vector2(menu.center.x, menu.y + menu.height * 0.42f);
        float big = Mathf.Min(Px(150f), menu.height * 0.34f);
        if (t < MakeSeconds) DrawMaking(c, big, t / MakeSeconds);
        else
        {
            float s = t - MakeSeconds, pop = Pop(s / 0.30f);
            if (!revealLanded)
            {
                revealLanded = true;
                Burst(c, revealColour, 34, 420f, 420f, 6f);
            }
            if (!rays) rays = Paint(128, 128, (x, y) =>
            {
                float dx = x - 63.5f, dy = y - 63.5f, d = Mathf.Sqrt(dx * dx + dy * dy) / 63.5f;
                float beam = Mathf.SmoothStep(0.35f, 0.85f, Mathf.Abs(Mathf.Sin(Mathf.Atan2(dy, dx) * 6f)));
                return new Color(1f, 1f, 1f, beam * Mathf.Clamp01(1f - d) * Mathf.Clamp01(d * 4f));
            });
            Turned(c, big * 3.1f * pop, big * 3.1f * pop, rays, new Color(revealColour.r, revealColour.g, revealColour.b, 0.40f), Now * 16f);
            Glow(c, big * 1.05f * pop, new Color(revealColour.r, revealColour.g, revealColour.b, 0.45f));
            if (revealTo) Turned(c + Vector2.up * Mathf.Sin(Now * 2.2f) * Px(4f), big * pop, big * pop, revealTo, Color.white, Mathf.Sin(Now * 1.4f) * 3f);
            else Diamond(c, big * 0.5f * pop, revealColour);
            Glow(c, big * 1.6f, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - s / 0.22f) * 0.9f)); // the flash
            float y = c.y + big * 0.62f;
            if (revealStars > 0) { Stars(new Vector2(c.x, y + Px(12f)), Px(34f), revealStars, 3, s - 0.18f); y += Px(38f); }
            float w = menu.width * 0.86f;
            Text(new Rect(menu.center.x - w * 0.5f, y, w, Px(36f)), revealTitle, HudFit(revealTitle, 26f, w), revealColour, big: true, anchor: TextAnchor.MiddleCenter, outline: true);
            Text(new Rect(menu.center.x - w * 0.5f, y + Px(38f), w, Px(48f)), revealLine, 15f, White, anchor: TextAnchor.UpperCenter, wrap: true);
        }
        GUI.color = prev;
    }

    static float HudFit(string text, float size, float room)
    {
        float w = Measure(text, size, true).x;
        return w <= room ? size : Mathf.Max(13f, size * room / w);
    }

    static void DrawMaking(Vector2 c, float big, float t)
    {
        var floor = new Vector2(c.x, c.y + big * 0.42f);
        float drop = Mathf.Clamp01(t / 0.38f), fall = drop * drop;
        var at = new Vector2(c.x, Mathf.Lerp(c.y - big * 1.15f, c.y, fall));
        float size = big * 0.72f, left = Mathf.Clamp01((1f - t) / 0.35f);
        switch (revealScene)
        {
            case Scene.Furnace:
                Turned(at, size, size, revealFrom, Color.Lerp(Color.white, new Color(1f, 0.55f, 0.15f), t), (1f - fall) * -25f);
                Glow(at, size * 0.8f, new Color(1f, 0.5f, 0.1f, 0.7f * t));
                Flame(new Rect(c.x - big * 0.75f, c.y - big * 0.55f, big * 1.5f, big * 1.15f), t);
                break;
            case Scene.Anvil:
                DrawAnvil(new Rect(c.x - big * 0.8f, c.y + big * 0.05f, big * 1.6f, big * 0.8f));
                Turned(new Vector2(at.x, at.y - big * 0.10f), size * 0.8f, size * 0.8f, revealFrom, Color.white, 0f);
                Glow(new Vector2(at.x, at.y - big * 0.10f), size * 0.6f, new Color(1f, 0.5f, 0.12f, 0.6f * t));
                float beat = (t - 0.38f) / 0.62f * 3f;
                if (beat < 0f) break;
                float swing = Frac(beat), down = swing < 0.5f ? swing * 2f : 1f - (swing - 0.5f) * 2f;
                if (swing >= 0.45f && revealBlows <= (int)beat) { revealBlows = (int)beat + 1; Burst(new Vector2(c.x, c.y - big * 0.05f), new Color(1f, 0.7f, 0.2f), 14); }
                DrawHammer(new Vector2(c.x + big * 0.75f, c.y - big * 0.15f), big * 0.95f, Mathf.Lerp(38f, -8f, down * down));
                break;
            case Scene.Cauldron:
            case Scene.Pan:
                bool pan = revealScene == Scene.Pan;
                Flame(new Rect(c.x - big * 0.5f, floor.y - big * 0.05f, big, big * 0.5f), 0.4f + 0.5f * t);
                Turned(new Vector2(at.x, Mathf.Lerp(c.y - big * 1.25f, c.y - big * 0.15f, fall)), size * (1f - 0.7f * Mathf.Clamp01((t - 0.3f) / 0.2f)), size * (1f - 0.7f * Mathf.Clamp01((t - 0.3f) / 0.2f)), t < 0.5f ? revealFrom : null, Color.white, t * 160f);
                DrawPot(new Rect(c.x - big * 0.72f, c.y - big * 0.35f, big * 1.44f, big * 1.0f), pan ? new Color(0.80f, 0.45f, 0.16f) : Color.Lerp(new Color(0.24f, 0.62f, 0.86f), revealColour, t), 0.3f + 0.7f * t);
                break;
            case Scene.Bench:
                float shake = drop >= 1f ? Mathf.Sin(t * 60f) * 5f * left : 0f;
                Turned(at, size, size, revealFrom, Color.white, shake);
                if (drop >= 1f && Hash(Mathf.Floor(Now * 30f)) > 0.6f) Burst(at + new Vector2((Random.value - 0.5f) * size, (Random.value - 0.5f) * size * 0.5f), Pale, 2, 160f);
                break;
            default:
                Turned(at, size, size, revealFrom, Color.white, 0f);
                for (int i = 0; i < 14; i++) // light gathering in
                {
                    float life = Frac(t * 1.6f + i / 14f), ang = i * 2.4f + t * 3f, d = big * 1.3f * (1f - life);
                    Glow(c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * d, big * 0.07f * (0.5f + life), new Color(revealColour.r, revealColour.g, revealColour.b, life));
                }
                Glow(c, big * t, new Color(revealColour.r, revealColour.g, revealColour.b, 0.7f * t));
                break;
        }
    }

    // ---- The tools of the trades ----

    static float Box(float x, float y, float cx, float cy, float hw, float hh) => Mathf.Max(Mathf.Abs(x - cx) - hw, Mathf.Abs(y - cy) - hh);
    static Color Cut(Color c, float d) { c.a = Mathf.Clamp01(0.5f - d); return c; }

    public static void DrawAnvil(Rect r)
    {
        if (!Painting) return;
        if (!anvil) anvil = Paint(256, 128, (x, y) =>
        {
            float top = Box(x, y, 140f, 98f, 72f, 20f);
            float horn = x < 70f ? Mathf.Abs(y - 104f) - 14f * Mathf.Sqrt(Mathf.Clamp01((x - 8f) / 62f)) : 99f;
            float waistHalf = 26f + Mathf.Pow(Mathf.Abs(y - 58f) / 24f, 2f) * 14f;
            float waist = Mathf.Max(Mathf.Abs(x - 134f) - waistHalf, Mathf.Abs(y - 56f) - 26f);
            float foot = Box(x, y, 134f, 19f, 66f, 14f);
            float d = Mathf.Min(Mathf.Min(top, horn), Mathf.Min(waist, foot));
            float light = 0.20f + 0.16f * Mathf.Clamp01((y - 20f) / 100f) + (y > 112f ? 0.30f : 0f) + (d > -2.5f ? 0.10f : 0f);
            return Cut(new Color(light * 0.92f, light * 0.98f, light * 1.15f), d);
        });
        Picture(new Rect(r.x + r.width * 0.05f, r.yMax - r.height * 0.10f, r.width * 0.95f, r.height * 0.14f), disc ? disc : anvil, new Color(0f, 0f, 0f, 0.35f));
        GUI.DrawTexture(r, anvil);
    }

    // hand: where the handle is held; the head is at its other end, to the left. degrees 0: the blow has landed.
    public static void DrawHammer(Vector2 hand, float length, float degrees)
    {
        if (!Painting) return;
        if (!hammer) hammer = Paint(256, 96, (x, y) =>
        {
            float handle = Box(x, y, 145f, 50f, 110f, 7f), head = Box(x, y, 36f, 48f, 21f, 44f) + 0f;
            float d = Mathf.Min(handle, head);
            Color wood = Color.Lerp(new Color(0.38f, 0.22f, 0.10f), new Color(0.62f, 0.40f, 0.20f), (y - 43f) / 14f);
            float steel = 0.42f + 0.32f * (x - 15f) / 42f + (y < 12f || y > 84f ? 0.18f : 0f);
            return Cut(head <= handle ? new Color(steel, steel * 1.03f, steel * 1.12f) : wood, d);
        });
        var before = GUI.matrix;
        GUIUtility.RotateAroundPivot(degrees, hand);
        GUI.DrawTexture(new Rect(hand.x - length, hand.y - length * 0.1875f, length, length * 0.375f), hammer);
        GUI.matrix = before;
    }

    // The cauldron seen a little from above, its brew bubbling.
    public static void DrawPot(Rect r, Color brew, float boil)
    {
        if (!Painting) return;
        EnsureTextures();
        if (!pot) pot = Paint(192, 128, (x, y) =>
        {
            float dx = (x - 95.5f) / 92f, dy = (y - 70f) / 68f, d = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * 70f;
            if (y > 92f) d = Mathf.Max(d, y - 100f);
            float light = 0.13f + 0.20f * Mathf.Clamp01(1f - Mathf.Sqrt((dx + 0.45f) * (dx + 0.45f) + (dy - 0.05f) * (dy - 0.05f)));
            return Cut(new Color(light, light * 1.02f, light * 1.18f), d);
        });
        GUI.DrawTexture(r, pot);
        var rim = new Rect(r.x + r.width * 0.02f, r.y + r.height * 0.05f, r.width * 0.96f, r.height * 0.40f);
        Disc(rim, new Color(0.34f, 0.36f, 0.44f));
        var inner = new Rect(rim.x + rim.width * 0.05f, rim.y + rim.height * 0.09f, rim.width * 0.90f, rim.height * 0.82f);
        Disc(inner, new Color(brew.r * 0.45f, brew.g * 0.45f, brew.b * 0.45f));
        var top = new Rect(inner.x + inner.width * 0.03f, inner.y + inner.height * 0.10f, inner.width * 0.94f, inner.height * 0.88f);
        Disc(top, brew);
        Disc(new Rect(top.x + top.width * 0.16f, top.y + top.height * 0.16f, top.width * 0.34f, top.height * 0.26f), new Color(1f, 1f, 1f, 0.18f));
        Bubbles(top, boil, Color.Lerp(brew, Color.white, 0.35f));
        Steam(new Rect(r.x + r.width * 0.1f, r.y - r.height * 0.65f, r.width * 0.8f, r.height * 0.85f), 0.25f + 0.75f * boil, Color.Lerp(Color.white, brew, 0.35f));
    }

    static Texture2D Hide => hide ? hide : hide = Paint(160, 192, (x, y) =>
    {
        float dx = (x - 79.5f) / 74f, dy = (y - 95.5f) / 90f, a = Mathf.Atan2(dy, dx);
        float edge = 0.80f + 0.16f * Mathf.Abs(Mathf.Cos(a * 2f + Mathf.PI * 0f)) + 0.03f * Mathf.Sin(a * 9f) + 0.02f * Mathf.Sin(a * 17f + 1f);
        float shape = Mathf.Max(Mathf.Abs(dx) * 0.92f, Mathf.Abs(dy)) * 0.62f + Mathf.Sqrt(dx * dx + dy * dy) * 0.38f;
        float grain = 0.05f * Mathf.PerlinNoise(x * 0.09f, y * 0.03f) + 0.05f * Mathf.PerlinNoise(x * 0.4f + 9f, y * 0.4f);
        return Cut(new Color(0.60f + grain, 0.40f + grain, 0.23f + grain * 0.8f), (shape - edge) * 80f);
    });

    static Texture2D Cloth
    {
        get
        {
            if (cloth) return cloth;
            cloth = Paint(16, 16, (x, y) =>
            {
                bool over = (x / 4 + y / 4) % 2 == 0;
                float v = over ? 0.30f + 0.05f * (1f - Mathf.Abs(x % 4 - 1.5f) / 1.5f) : 0.25f + 0.05f * (1f - Mathf.Abs(y % 4 - 1.5f) / 1.5f);
                return new Color(v * 0.80f, v * 0.86f, v * 1.75f);
            });
            cloth.wrapMode = TextureWrapMode.Repeat;
            return cloth;
        }
    }

    static Texture2D Needle => needle ? needle : needle = Paint(24, 128, (x, y) =>
    {
        float half = 5.5f * Mathf.Clamp01(y / 60f) + 0.4f, d = Mathf.Max(Mathf.Abs(x - 11.5f) - half, y - 122f), eye = Mathf.Max(Mathf.Abs(x - 11.5f) - 1.6f, Mathf.Abs(y - 104f) - 10f);
        float v = 0.62f + 0.34f * Mathf.Clamp01(1f - Mathf.Abs(x - 9f) / 4f);
        return Cut(new Color(v * 0.95f, v, v * 1.05f), Mathf.Max(d, -eye));
    });

    static Texture2D Knife => knife ? knife : knife = Paint(48, 128, (x, y) =>
    {
        float blade = Mathf.Max(Mathf.Max(8f - x, x - 8f - 24f * Mathf.Sqrt(Mathf.Clamp01(y / 46f))), Mathf.Abs(y - 38f) - 37f), grip = Box(x, y, 19f, 98f, 8f, 26f), guard = Box(x, y, 20f, 73f, 16f, 3.5f);
        float d = Mathf.Min(blade, Mathf.Min(grip, guard));
        Color c = guard <= blade && guard <= grip ? new Color(0.92f, 0.72f, 0.25f) : grip <= blade ? new Color(0.36f, 0.20f, 0.11f) : x < 14f ? new Color(0.97f, 0.99f, 1f) : new Color(0.66f, 0.72f, 0.80f);
        return Cut(c, d);
    });

    // ---- The scenes of the trades' games (CraftingMinigameHud) ----

    // A band seen from above: the cloth running up under the needle, the chalk ahead, the stitches behind.
    public static void DrawSeam(Rect r, TailorSeamSession g, List<(float at, float x, bool good)> done)
    {
        if (!Painting) return;
        const float ahead = 2.4f; // seconds seen below the needle
        float needleY = r.y + r.height * 0.32f, perSecond = (r.yMax - needleY) / ahead, tile = Px(22f);
        GUI.DrawTextureWithTexCoords(r, Cloth, new Rect(0f, -g.Elapsed * perSecond / tile, r.width / tile, r.height / tile));
        Fill(new Rect(r.x, r.y, r.width, r.height), new Color(0f, 0f, 0f, 0.08f));
        float band = g.Tolerance * r.width;
        for (float y = r.y; y < r.yMax; y += Px(7f))
        {
            float t = g.Elapsed + (y - needleY) / perSecond;
            if (t < 0f || t > g.Duration + 0.2f) continue;
            float x = r.x + g.SeamAt(t) * r.width;
            Fill(new Rect(x - band, y, band * 2f, Px(7f)), new Color(1f, 1f, 1f, t < g.Elapsed ? 0.03f : 0.10f));
            if (t >= g.Elapsed && Mathf.FloorToInt(t * 9f) % 2 == 0) Fill(new Rect(x - Px(1.5f), y, Px(3f), Px(7f)), new Color(1f, 1f, 1f, 0.75f));
        }
        for (int i = 1; i < done.Count; i++)
        {
            float y = needleY + (done[i].at - g.Elapsed) * perSecond;
            if (y < r.y || i % 2 == 0) continue;
            var (a, b) = (new Vector2(r.x + done[i - 1].x * r.width, needleY + (done[i - 1].at - g.Elapsed) * perSecond), new Vector2(r.x + done[i].x * r.width, y));
            Line(a, b, Px(4f), done[i].good ? Gold : Danger);
        }
        var tip = new Vector2(r.x + g.NeedleX * r.width, needleY);
        float stab = Mathf.Abs(Mathf.Sin(Now * 16f)) * Px(12f);
        Glow(tip, Px(20f), g.Aligned ? new Color(1f, 0.85f, 0.4f, 0.8f) : new Color(1f, 0.3f, 0.3f, 0.7f));
        GUI.DrawTexture(new Rect(tip.x - Px(9f), tip.y - Px(92f) - stab, Px(18f), Px(96f)), Needle);
    }

    public static void DrawHide(Rect r, TannerCutSession g, List<(float at, float x, bool good)> done)
    {
        if (!Painting) return;
        GUI.DrawTexture(new Rect(r.x + Px(5f), r.y + Px(7f), r.width, r.height), Hide, ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0f, 0.4f * GUI.color.a), 0f, 0f);
        GUI.DrawTexture(r, Hide);
        var cut = new Rect(r.x + r.width * 0.08f, r.y + r.height * 0.07f, r.width * 0.84f, r.height * 0.86f);
        float band = g.Tolerance * cut.width, step = cut.height / 90f;
        for (int i = 0; i < 90; i++)
        {
            float p = i / 90f, x = cut.x + g.GrainAt(p) * cut.width, y = cut.y + p * cut.height;
            if (p < g.Progress) continue;
            Fill(new Rect(x - band, y, band * 2f, step + 1f), new Color(1f, 0.9f, 0.7f, 0.15f));
            if (i % 3 != 2) Fill(new Rect(x - Px(1.5f), y, Px(3f), step + 1f), new Color(0.24f, 0.11f, 0.04f, 0.85f));
        }
        for (int i = 1; i < done.Count; i++)
            Line(new Vector2(cut.x + done[i - 1].x * cut.width, cut.y + done[i - 1].at * cut.height), new Vector2(cut.x + done[i].x * cut.width, cut.y + done[i].at * cut.height), Px(4.5f), done[i].good ? new Color(0.10f, 0.05f, 0.03f) : Danger);
        var tip = new Vector2(cut.x + g.BladeX * cut.width, cut.y + g.Progress * cut.height);
        Glow(tip, Px(18f), g.Aligned ? new Color(1f, 0.85f, 0.4f, 0.8f) : new Color(1f, 0.3f, 0.3f, 0.7f));
        Turned(tip + new Vector2(Px(16f), -Px(40f)), Px(34f), Px(90f), Knife, Color.white, 20f);
    }

    static readonly float[] RuneTurns = { 0f, 45f, 90f };

    public static void DrawLens(Rect r, AppraiserLensSession g, Texture thing)
    {
        if (!Painting) return;
        float cy = r.center.y, size = Mathf.Min(r.height * 0.92f, r.width * 0.5f);
        if (thing) Turned(r.center, size, size, thing, new Color(0.42f, 0.50f, 0.72f, 0.75f), 0f);
        for (int i = 0; i < AppraiserLensSession.Runes; i++)
        {
            bool found = i < g.Found, now = i == g.Found && !g.Completed;
            float light = found ? 1f : now ? Mathf.Max(0f, g.Warmth - 0.72f) * 2.2f + g.Clarity * 0.4f : 0f;
            if (light <= 0f) continue;
            var at = new Vector2(r.x + g.SpotOf(i) * r.width, cy + (i - 1.5f) * r.height * 0.15f);
            Color c = found ? Gold : Light;
            Glow(at, Px(34f), new Color(c.r, c.g, c.b, 0.5f * light));
            Rune(at, Px(24f), new Color(c.r, c.g, c.b, light), i);
        }
        var lens = new Vector2(r.x + g.LensPos * r.width, cy);
        float radius = r.height * 0.36f, heat = g.Warmth;
        Color rim = Color.Lerp(new Color(0.35f, 0.52f, 1f), Gold, Mathf.Clamp01(heat * heat));
        Glow(lens, radius * (1.05f + 0.12f * heat * Mathf.Sin(Now * (3f + 14f * heat))), new Color(rim.r, rim.g, rim.b, 0.10f + 0.38f * heat * heat));
        Line(lens + new Vector2(radius * 0.68f, radius * 0.68f), lens + new Vector2(radius * 1.35f, radius * 1.35f), Px(13f), new Color(0.40f, 0.23f, 0.11f));
        RingAt(lens, radius, new Color(0.04f, 0.07f, 0.18f, 0.9f));
        RingAt(lens, radius * 0.97f, rim);
        if (g.Clarity > 0f) RingAt(lens, radius * 0.84f, White, g.Clarity);
    }

    static void Rune(Vector2 at, float size, Color c, int which)
    {
        float t = Mathf.Max(2f, size * 0.14f);
        Diamond(at, size, c, full: false);
        var before = GUI.matrix;
        GUIUtility.RotateAroundPivot(RuneTurns[which % RuneTurns.Length], at);
        Fill(new Rect(at.x - t * 0.5f, at.y - size * 0.8f, t, size * 1.6f), c);
        Fill(new Rect(at.x - size * 0.35f, at.y - t * 0.5f, size * 0.7f, t), c);
        GUI.matrix = before;
    }

    public static void Line(Vector2 a, Vector2 b, float thick, Color c)
    {
        if (!Painting) return;
        var d = b - a;
        float length = d.magnitude;
        if (length < 0.01f) return;
        var before = GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
        Fill(new Rect(a.x, a.y - thick * 0.5f, length + 0.5f, thick), c);
        GUI.matrix = before;
    }

    // A ring closing on its mark, on the hot metal.
    public static void DrawBlow(Vector2 c, float radius, BlacksmithRingSession g)
    {
        if (!Painting) return;
        float mark = BlacksmithRingSession.TargetRadius * radius;
        Glow(c, mark * 2.1f, new Color(1f, 0.55f, 0.12f, 0.35f));
        foreach (var (band, col) in new[] { (g.GoodBand, new Color(0.37f, 0.86f, 0.55f, 0.35f)), (g.GreatBand, new Color(0.40f, 0.72f, 1f, 0.55f)), (g.PerfectBand, new Color(1f, 0.80f, 0.25f, 0.95f)) })
        {
            RingAt(c, mark + band * radius, col);
            RingAt(c, Mathf.Max(2f, mark - band * radius), col);
        }
        float near = Mathf.Clamp01(1f - Mathf.Abs(g.ApproachRadius - BlacksmithRingSession.TargetRadius) / 0.3f);
        RingAt(c, g.ApproachRadius * radius, Color.Lerp(White, Gold, near));
        RingAt(c, g.ApproachRadius * radius * 0.985f, Color.Lerp(White, Gold, near));
    }

    // An upright gauge: the zone wanted, and how high it stands.
    public static void Gauge(Rect r, float level, float zoneFrom, float zoneTo, bool good, Color fill, (float from, float to)? best = null)
    {
        if (!Painting) return;
        Fill(new Rect(r.x - Px(3f), r.y - Px(3f), r.width + Px(6f), r.height + Px(6f)), TrackEdge);
        Fill(r, new Color(Track.r, Track.g, Track.b, 1f));
        float At(float v) => r.yMax - Mathf.Clamp01(v) * r.height;
        Fill(new Rect(r.x, At(level), r.width, r.yMax - At(level)), fill);
        Fill(new Rect(r.x, At(level), r.width * 0.35f, r.yMax - At(level)), new Color(1f, 1f, 1f, 0.25f));
        Color zone = good ? Good : Pale;
        Fill(new Rect(r.x, At(zoneTo), r.width, At(zoneFrom) - At(zoneTo)), new Color(zone.r, zone.g, zone.b, good ? 0.45f : 0.28f));
        if (best is (float from, float to)) Fill(new Rect(r.x, At(to), r.width, At(from) - At(to)), new Color(Gold.r, Gold.g, Gold.b, 0.85f));
        Outline(new Rect(r.x, At(zoneTo), r.width, At(zoneFrom) - At(zoneTo)), zone, 2f);
        Fill(new Rect(r.x - Px(8f), At(level) - Px(2f), r.width + Px(16f), Px(4f)), White);
    }

    // ---- A line at the foot of the menu, for what was just done ----

    const float ToastSeconds = 3f;
    static string toast;
    static Color toastColour;
    static float toastAt = -100f;

    public static void Toast(string text, bool good = true)
    {
        toast = text;
        toastColour = good ? Good : Danger;
        toastAt = Now;
    }

    static void DrawToast(Rect menu)
    {
        float t = Now - toastAt;
        if (!Painting || string.IsNullOrEmpty(toast) || t < 0f || t > ToastSeconds) return;
        float a = Mathf.Clamp01((ToastSeconds - t) / 0.4f), up = Pop(t / 0.25f), w = Mathf.Min(menu.width * 0.86f, Measure(toast, 16f).x + Px(46f)), h = Px(36f);
        var r = new Rect(menu.center.x - w * 0.5f, menu.yMax - h * 0.5f - Px(6f) * up, w, h);
        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, a * prev.a);
        Fill(r, new Color(0.03f, 0.065f, 0.18f, 0.97f));
        Fill(new Rect(r.x, r.y, Px(4f), h), toastColour);
        Outline(r, new Color(toastColour.r, toastColour.g, toastColour.b, 0.7f));
        Fit(r, toast, 16f, White, anchor: TextAnchor.MiddleCenter, pad: 14f);
        GUI.color = prev;
    }

    // Two amounts pulling against each other, from the middle of the bar.
    public static void Duel(Rect r, string left, float a, string right, float b)
    {
        float share = a + b <= 0f ? 0.5f : a / (a + b);
        Bar(r, share, Light, Danger);
        if (Painting)
        {
            float x = r.x + r.width * share;
            Glow(new Vector2(x, r.center.y), r.height * (1.3f + 0.2f * Mathf.Sin(Now * 5f)), new Color(1f, 1f, 1f, 0.7f));
        }
        Text(new Rect(r.x, r.y - Px(24f), r.width, Px(22f)), left, 15f, Light);
        Text(new Rect(r.x, r.y - Px(24f), r.width, Px(22f)), right, 15f, Danger, anchor: TextAnchor.MiddleRight);
    }
}
