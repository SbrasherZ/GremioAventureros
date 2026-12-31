using System;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The item slots of the action bar (QuickBar), drawn the same in the guild (bottom centre) and in the arena (after the five
// skill slots): keys 6-9, and in a fight one more slot for the best health potion carried (Q). Items are dragged from the
// inventory's backpack onto a slot and between slots; right click empties a slot; a click with a free cursor uses the item.
// Also the small centred bar shown while an item is at the mouth.
public sealed class QuickBarHud
{
    public const Key HealthKey = Key.Q;
    public static readonly Key[] SlotKeys = { Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };

    // Unscaled pixels.
    public const float SkillSize = 50f, SkillGap = 9f; // the arena's skill slots, on the same line
    const int SkillCount = 5;
    const float SlotSize = 40f, SlotGap = 9f, GroupGap = 26f;
    const float BarBottom = 16f;       // from the screen bottom to the slots
    const float KeyHeight = 12f;       // the key number over the slot's corner
    const float ProgressHeight = 5f;
    const float CastWidth = 220f, CastHeight = 12f, CastLabelHeight = 20f;
    const float CastOffsetY = 96f;     // below the crosshair
    const float EmptyAlpha = 0.35f;    // a slot whose item ran out
    const int HealthSlot = -1, NoSlot = -2, FromPack = -3;

    static readonly Color CastFill = new Color(0.18f, 0.75f, 0.44f);

    string dragId;
    int dragFrom = NoSlot;
    bool dragHeld; // the button has been seen down since the drag began
    const float DropReach = 26f; // how far over and under the bar a dragged item still lands on it
    readonly GearItem[] icons = new GearItem[QuickBar.Size + 2]; // the health slot, the item slots, the dragged one

    // A backpack cell was pressed: its item follows the cursor until the button is let go.
    public void BeginDrag(string itemId)
    {
        if (Consumables.Find(itemId) == null) return;
        dragId = itemId;
        dragFrom = FromPack;
        dragHeld = false;
    }

    // The item whose key went down this frame, or null: 6-9 for the slots, and with healthKey the best health potion carried
    // (the plain minor potion when none is carried, so the caller can say so).
    public static string Pressed(Keyboard k, QuickBar bar, Func<string, int> carried, bool healthKey)
    {
        if (k == null || bar == null || k.altKey.isPressed) return null;
        for (int i = 0; i < SlotKeys.Length; i++)
            if (k[SlotKeys[i]].wasPressedThisFrame && bar[i] != null) return bar[i];
        if (healthKey && k[HealthKey].wasPressedThisFrame) return Consumables.BestHealthPotion(carried)?.Id ?? Guild.PotionId;
        return null;
    }

    public static string Name(NarrativeData story, string itemId)
    {
        string en = ResourceText.EnglishName(itemId, plural: false);
        if (Loc.IsEnglish && !string.IsNullOrEmpty(en))
            return char.ToUpperInvariant(en[0]) + en.Substring(1);
        string unit = story?.FindResource(itemId)?.Unit;
        if (string.IsNullOrEmpty(unit)) return itemId ?? "";
        return char.ToUpperInvariant(unit[0]) + unit.Substring(1);
    }

    // Where the arena's row of skills and items starts, centred as a whole (GUI pixels).
    public static float SkillsLeft => Mathf.Round((Screen.width - SkillsWidth - Px(GroupGap) - Width(true)) * 0.5f);
    static float SkillsWidth => SkillCount * Px(SkillSize) + (SkillCount - 1) * Px(SkillGap);
    static float Width(bool healthSlot)
    {
        int slots = QuickBar.Size + (healthSlot ? 1 : 0);
        return slots * Px(SlotSize) + (slots - 1) * Px(SlotGap);
    }
    static float Px(float v) => HudKit.Px(v);

    /// The screen rectangle the bar takes, key numbers included (GUI pixels): other panels keep out of it.
    public static Rect Bounds(bool healthSlot)
    {
        float top = Screen.height - Px(BarBottom) - Px(SlotSize) - Px(KeyHeight);
        float x = healthSlot ? SkillsLeft + SkillsWidth + Px(GroupGap) : Mathf.Round((Screen.width - Width(false)) * 0.5f);
        return new Rect(x, top, Width(healthSlot), Px(SlotSize) + Px(KeyHeight));
    }

    // Draws the bar and handles its mouse. True when a slot changed; clicked is the item of a slot pressed and let go on it.
    public bool Draw(QuickBar bar, Func<string, int> carried, NarrativeData story, ConsumableUse use, bool healthSlot, out string clicked)
    {
        clicked = null;
        var evt = Event.current;
        if (bar == null || carried == null || evt == null) return false;
        var cursor = evt.mousePosition; // read once: drawing a slanted slot changes GUI.matrix, and Unity recomputes it
        float s = UiTheme.Scale;
        float size = Px(SlotSize), gap = Px(SlotGap);
        var bounds = Bounds(healthSlot);
        float x0 = bounds.x, y = bounds.yMax - size;
        bool changed = false;
        int hover = NoSlot;
        int first = healthSlot ? HealthSlot : 0;
        for (int i = first; i < QuickBar.Size; i++)
        {
            var r = new Rect(x0 + (i - first) * (size + gap), y, size, size);
            string id = i == HealthSlot ? Consumables.BestHealthPotion(carried)?.Id : bar[i];
            DrawSlot(r, i, id, id != null ? carried(id) : 0, i == HealthSlot ? "Q" : (i + 6).ToString(), story, use, s);
            // A dragged item takes the whole strip around the bar, with no dead gaps between the slots.
            var reach = dragId == null ? r : new Rect(r.x - gap * 0.5f, r.y - Px(DropReach), r.width + gap, r.height + Px(DropReach) * 2f);
            if (dragId != null && i >= 0)
            {
                bool over = reach.Contains(cursor);
                float glow = over ? 0.55f : 0.14f + 0.10f * Mathf.Sin(Time.unscaledTime * 6f);
                HudKit.Fill(r, new Color(HudKit.Gold.r, HudKit.Gold.g, HudKit.Gold.b, glow));
                HudKit.Outline(r, HudKit.Gold, over ? 4f : 2f);
            }
            if (!reach.Contains(cursor)) continue;
            hover = i;
            if (evt.type != EventType.MouseDown) continue;
            if (evt.button == 1 && i >= 0)
            {
                bar.Clear(i);
                changed = true;
                evt.Use();
            }
            else if (evt.button == 0 && id != null)
            {
                dragId = id;
                dragFrom = i;
                dragHeld = false;
                evt.Use();
            }
        }

        // Let go: by its event, or by the button itself when the backpack cell that started the drag has kept the event.
        bool down = Mouse.current != null && Mouse.current.leftButton.isPressed;
        dragHeld |= down;
        if (dragId != null && (evt.rawType == EventType.MouseUp && evt.button == 0 || evt.type == EventType.Repaint && dragHeld && !down))
        {
            if (hover != NoSlot && hover == dragFrom) clicked = dragId;
            else if (hover >= 0 && dragFrom >= 0) changed |= bar.Swap(dragFrom, hover);
            else if (hover >= 0) changed |= bar.Assign(hover, dragId);
            dragId = null;
            dragFrom = NoSlot;
        }
        if (dragId != null && evt.type == EventType.Repaint)
        {
            var item = IconFor(icons.Length - 1, dragId, story);
            var at = cursor;
            float big = size * 1.35f;
            GearIcons.Draw(new Rect(at.x - big * 0.5f, at.y - big * 0.5f, big, big), item, GearText.OutlineColor(item), Name(story, dragId));
        }
        return changed;
    }

    // "Bebiendo… / Comiendo…" with the item's name over a thin bar, centred under the crosshair.
    public void DrawCastBar(ConsumableUse use, NarrativeData story)
    {
        if (use == null || !use.Active) return;
        float s = UiTheme.Scale;
        float bw = Mathf.Round(CastWidth * s), bh = Mathf.Round(CastHeight * s), lh = Mathf.Round(CastLabelHeight * s);
        float x = Screen.width * 0.5f - bw * 0.5f, y = Screen.height * 0.5f + Mathf.Round(CastOffsetY * s);
        var def = use.Current;
        string title = Loc.IsEnglish
            ? $"{(def.IsDrink ? "Drinking" : "Eating")}… {Name(story, def.Id)}"
            : $"{(def.IsDrink ? "Bebiendo" : "Comiendo")}… {Name(story, def.Id)}";
        HudKit.Text(new Rect(x - bw * 0.5f, y - lh - 2f, bw * 2f, lh), title, 15f, HudKit.White, anchor: TextAnchor.MiddleCenter, outline: true);
        HudKit.Bar(new Rect(x, y, bw, bh), use.Progress, CastFill);
        HudKit.Text(new Rect(x + bw + Mathf.Round(10f * s), y - 4f, Mathf.Round(60f * s), bh + 8f), $"{Mathf.Max(0f, def.UseSeconds - use.Elapsed):0.0} s", 13f, HudKit.White, outline: true);
    }

    void DrawSlot(Rect r, int slot, string id, int count, string keyText, NarrativeData story, ConsumableUse use, float s)
    {
        var def = Consumables.Find(id);
        HudKit.Slot(r, keyText, def != null && count > 0 ? HudKit.Light : new Color(HudKit.Light.r, HudKit.Light.g, HudKit.Light.b, 0.35f), def != null ? 1f : 0.6f);
        if (def != null)
        {
            var item = IconFor(slot - HealthSlot, id, story);
            var prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, count > 0 ? 1f : EmptyAlpha);
            GearIcons.Draw(new Rect(r.x + 3f, r.y + 2f, r.width - 6f, r.height - 6f), item, Color.clear, Name(story, id));
            GUI.color = prev;
            if (use != null && def.SharesPotionCooldown && use.PotionCooldownLeft > 0f)
            {
                float share = Mathf.Clamp01(use.PotionCooldownLeft / ConsumableTuning.PotionCooldownSeconds);
                HudKit.SlotShade(r, share);
                HudKit.Text(r, $"{use.PotionCooldownLeft:0.0}", 16f, HudKit.White, big: true, anchor: TextAnchor.MiddleCenter);
            }
            if (use != null && use.Current == def)
            {
                float ph = Mathf.Round(ProgressHeight * s);
                Solid(new Rect(r.x, r.yMax - ph, r.width * use.Progress, ph), UiTheme.AccentColor);
            }
            HudKit.Text(new Rect(r.x, r.y, r.width - 2f, r.height - 1f), $"{count}", 13f, count > 0 ? HudKit.White : HudKit.Danger, big: true, anchor: TextAnchor.LowerRight, outline: true);
        }
    }

    // One stack of the item, only to hand GearIcons its id and rarity; kept while the slot holds the same item.
    GearItem IconFor(int cache, string id, NarrativeData story)
    {
        var item = icons[cache];
        if (item == null || item.ResourceId != id)
            icons[cache] = item = GearItem.OfResource(id, 1, story?.FindResource(id)?.Rarity ?? Rarity.Common);
        return item;
    }

    static void Solid(Rect r, Color colour)
    {
        var prev = GUI.color;
        GUI.color = colour;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = prev;
    }
}

// Gulps and crunches made from sine blips and noise, like CombatFx's own sounds: no audio files.
public static class ConsumableSound
{
    const int Rate = 22050;
    const float Length = 1.3f;   // seconds of one clip; a longer use plays it again
    const float Volume = 0.55f;
    const int Beats = 3;         // gulps or bites per clip
    static AudioClip gulp, crunch;

    // Call every frame with the character's use: plays the clip when the use starts and again each Length seconds of it.
    public static void Tick(ConsumableUse use, ref float nextAt, Vector3 at)
    {
        if (use == null || !use.Active) { nextAt = 0f; return; }
        if (use.Elapsed < nextAt) return;
        nextAt = use.Elapsed + Length;
        AudioSource.PlayClipAtPoint(use.Current.IsDrink ? Gulp : Crunch, at, Volume * GameAudio.SfxVolume);
    }

    static AudioClip Gulp => gulp ? gulp : gulp = Make("gulp", (t, beat, noise) =>
        Mathf.Sin(2f * Mathf.PI * (300f - 420f * beat) * beat) * Mathf.Min(1f, beat * 60f) * Mathf.Exp(-beat * 16f) * 0.6f);

    static AudioClip Crunch => crunch ? crunch : crunch = Make("crunch", (t, beat, noise) =>
        noise * Mathf.Exp(-beat * 22f) * 0.5f + Mathf.Sin(2f * Mathf.PI * 140f * beat) * Mathf.Exp(-beat * 30f) * 0.25f);

    // wave(time, time since the current beat began, white noise in -1..1).
    static AudioClip Make(string name, Func<float, float, float, float> wave)
    {
        int n = (int)(Rate * Length);
        var data = new float[n];
        var rng = new System.Random(7);
        float beatLength = Length / Beats;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            data[i] = Mathf.Clamp(wave(t, t % beatLength, (float)rng.NextDouble() * 2f - 1f), -1f, 1f);
        }
        var clip = AudioClip.Create(name, n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
