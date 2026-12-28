using System;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The well-timed swing of the miner and the woodcutter (Core SwingRhythm): with E held, a mark runs along a strip under the bar and
// a click as it crosses the gold moves the work on. Holding E alone still does the whole of it.
public sealed partial class ArenaBootstrap
{
    const float SwingsPerRun = 2f, SwingFlashSeconds = 0.55f;

    readonly SwingRhythm swing = new SwingRhythm();

    // Seconds of work gained now. hit: the blow on the vein or the trunk.
    float SwingGain(float swingSeconds, float duration, Vector3 at, Action hit)
    {
        var m = Mouse.current;
        bool click = m != null && m.leftButton.wasPressedThisFrame && !swing.Tried;
        float share = swing.Tick(Time.deltaTime, swingSeconds * SwingsPerRun, click);
        if (!click) return 0f;
        if (share <= 0f) return 0f;
        hit();
        if (swing.Last == HitGrade.Perfect) Floating(at + Vector3.up * 0.2f, Loc.T("¡Golpe certero!", "Clean blow!"), HudKit.Gold);
        return share * duration;
    }

    void DrawSwing(Rect bar)
    {
        float t = swing.SinceLast / SwingFlashSeconds;
        var r = new Rect(bar.x, bar.yMax + HudKit.Px(9f), bar.width, HudKit.Px(9f));
        HudKit.Fill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(0.80f, 0.95f, 1f, 0.45f));
        HudKit.Fill(r, new Color(0.035f, 0.078f, 0.21f, 0.92f));
        void Zone(float half, Color c) => HudKit.Fill(new Rect(r.x + (SwingRhythm.Gold - half) * r.width, r.y, half * 2f * r.width, r.height), c);
        Zone(swing.GoodHalf, new Color(HudKit.Good.r, HudKit.Good.g, HudKit.Good.b, 0.55f));
        Zone(swing.PerfectHalf, HudKit.Gold);
        float x = r.x + swing.Phase * r.width;
        HudKit.Glow(new Vector2(x, r.center.y), HudKit.Px(13f), new Color(1f, 1f, 1f, swing.Tried ? 0.15f : 0.55f));
        HudKit.Fill(new Rect(x - HudKit.Px(1.5f), r.y - HudKit.Px(4f), HudKit.Px(3f), r.height + HudKit.Px(8f)), swing.Tried ? HudKit.Dim : HudKit.White);
        float y = r.yMax + HudKit.Px(8f);
        if (t < 1f)
        {
            var (word, c) = swing.Last switch { HitGrade.Perfect => (Loc.T("¡PERFECTO!", "PERFECT!"), HudKit.Gold), HitGrade.Good => (Loc.T("BIEN", "GOOD"), HudKit.Good), _ => (Loc.T("A destiempo", "Off beat"), HudKit.Dim) };
            HudKit.Text(new Rect(r.x, y - HudKit.Px(6f) * t, r.width, HudKit.Px(26f)), word, 18f, new Color(c.r, c.g, c.b, 1f - t * t), big: true, anchor: TextAnchor.MiddleCenter, outline: true);
            return;
        }
        string key = Loc.T("Clic", "Click"), what = Loc.T("en lo dorado, avanza más", "on the gold, faster");
        float kw = HudKit.Measure(key, 14f).x + HudKit.Px(21f), w = kw + HudKit.Measure(what, 13f).x, kx = HudKit.Key(r.center.x - w * 0.5f, y + HudKit.Px(13f), key);
        HudKit.Text(new Rect(kx, y, w, HudKit.Px(26f)), what, 13f, HudKit.White, outline: true);
    }
}
