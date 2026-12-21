using System;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The item slots of the action bar (QuickBar), drawn the same in the guild and in the arena: to the right of the five skill
// diamonds, keys 6-9, and in a fight one more slot for the best health potion carried (Q). Items are dragged from the
// inventory's backpack onto a slot and between slots; right click empties a slot; a click with a free cursor uses the item.
// Also the small centred bar shown while an item is at the mouth.
public sealed class QuickBarHud
{
    public const Key HealthKey = Key.Q;
    public static readonly Key[] SlotKeys = { Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };

    // Unscaled pixels.
    const float SlotSize = 44f, SlotGap = 8f;
    const float BarOffsetX = 196f;     // from the screen centre to the first slot: past the fifth skill diamond
    const float BarBottom = 82f;       // from the screen bottom to the slots' top
    const float KeyCapWidth = 22f, KeyCapHeight = 18f, KeyCapGap = 3f;
    const float ProgressHeight = 5f;
    const float CastWidth = 220f, CastHeight = 12f, CastLabelHeight = 20f;
    const float CastOffsetY = 96f;     // below the crosshair
    const float EmptyAlpha = 0.35f;    // a slot whose item ran out
    const int HealthSlot = -1, NoSlot = -2, FromPack = -3;

    static readonly Color CooldownShade = new Color(0f, 0f, 0f, 0.68f);
    static readonly Color CastFill = new Color(0.18f, 0.75f, 0.44f);

    string dragId;
    int dragFrom = NoSlot;
    readonly GearItem[] icons = new GearItem[QuickBar.Size + 2]; // the health slot, the item slots, the dragged one
    GUIStyle label;
    int labelFont = -1;


    // A backpack cell was pressed: its item follows the cursor until the button is let go.
    public void BeginDrag(string itemId)
    {
        if (Consumables.Find(itemId) == null) return;
        dragId = itemId;
        dragFrom = FromPack;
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

    /// The screen rectangle the bar takes, key caps included (GUI pixels): other panels keep out of it.
    public static Rect Bounds(bool healthSlot)
    {
        float s = UiTheme.Scale;
        float size = Mathf.Round(SlotSize * s), gap = Mathf.Round(SlotGap * s);
        int slots = QuickBar.Size + (healthSlot ? 1 : 0);
        return new Rect(Screen.width * 0.5f + Mathf.Round(BarOffsetX * s), Screen.height - Mathf.Round(BarBottom * s),
            slots * size + (slots - 1) * gap, size + Mathf.Round(KeyCapGap * s) + Mathf.Round(KeyCapHeight * s));
    }

    // Draws the bar and handles its mouse. True when a slot changed; clicked is the item of a slot pressed and let go on it.
    public bool Draw(QuickBar bar, Func<string, int> carried, NarrativeData story, ConsumableUse use, bool healthSlot, out string clicked)
    {
        clicked = null;
        var evt = Event.current;
        if (bar == null || carried == null || evt == null) return false;
        float s = UiTheme.Scale;
        EnsureStyle(s);
        float size = Mathf.Round(SlotSize * s), gap = Mathf.Round(SlotGap * s);
        float x0 = Screen.width * 0.5f + Mathf.Round(BarOffsetX * s);
        float y = Screen.height - Mathf.Round(BarBottom * s);
        bool changed = false;
        int hover = NoSlot;
        int first = healthSlot ? HealthSlot : 0;
        for (int i = first; i < QuickBar.Size; i++)
        {
            var r = new Rect(x0 + (i - first) * (size + gap), y, size, size);
            string id = i == HealthSlot ? Consumables.BestHealthPotion(carried)?.Id : bar[i];
            DrawSlot(r, i, id, id != null ? carried(id) : 0, i == HealthSlot ? "Q" : (i + 6).ToString(), story, use, s);
            if (!r.Contains(evt.mousePosition)) continue;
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
                evt.Use();
            }
        }

        // rawType: the backpack cell that started the drag owns the release and has already used the event.
        if (dragId != null && evt.rawType == EventType.MouseUp && evt.button == 0)
        {
            if (hover != NoSlot && hover == dragFrom) clicked = dragId;
            else if (hover >= 0 && dragFrom >= 0) changed |= bar.Swap(dragFrom, hover);
            else if (hover >= 0) changed |= bar.Assign(hover, dragId);
            dragId = null;
            dragFrom = NoSlot;
        }
        if (dragId != null && evt.type == EventType.Repaint)
        {
            // The release was never seen (the panel closed under the cursor): drop the drag.
            if (Mouse.current != null && !Mouse.current.leftButton.isPressed) { dragId = null; dragFrom = NoSlot; }
            else
            {
                var item = IconFor(icons.Length - 1, dragId, story);
                var at = evt.mousePosition;
                GearIcons.Draw(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), item, GearText.OutlineColor(item), Name(story, dragId));
            }
        }
        return changed;
    }

    // "Bebiendo… / Comiendo…" with the item's name over a thin bar, centred under the crosshair.
    public void DrawCastBar(ConsumableUse use, NarrativeData story)
    {
        if (use == null || !use.Active) return;
        float s = UiTheme.Scale;
        EnsureStyle(s);
        float bw = Mathf.Round(CastWidth * s), bh = Mathf.Round(CastHeight * s), lh = Mathf.Round(CastLabelHeight * s);
        float x = Screen.width * 0.5f - bw * 0.5f, y = Screen.height * 0.5f + Mathf.Round(CastOffsetY * s);
        var def = use.Current;
        string title = Loc.IsEnglish
            ? $"{(def.IsDrink ? "Drinking" : "Eating")}… {Name(story, def.Id)}"
            : $"{(def.IsDrink ? "Bebiendo" : "Comiendo")}… {Name(story, def.Id)}";
        var titleRect = new Rect(x - bw * 0.5f, y - lh - 2f, bw * 2f, lh);
        Text(new Rect(titleRect.x + 1f, titleRect.y + 1f, titleRect.width, titleRect.height), title, new Color(0f, 0f, 0f, 0.85f), TextAnchor.MiddleCenter);
        Text(titleRect, title, UiTheme.TextColor, TextAnchor.MiddleCenter);
        var bar = new Rect(x, y, bw, bh);
        Solid(bar, UiTheme.WindowBgColor);
        Solid(new Rect(bar.x + 1f, bar.y + 1f, Mathf.Max(0f, (bar.width - 2f) * use.Progress), Mathf.Max(0f, bar.height - 2f)), CastFill);
        Frame(bar, UiTheme.BorderColor);
        Text(new Rect(bar.xMax + Mathf.Round(6f * s), bar.y - 4f, Mathf.Round(60f * s), bar.height + 8f),
            $"{Mathf.Max(0f, def.UseSeconds - use.Elapsed):0.0} s", UiTheme.TextColor, TextAnchor.MiddleLeft);
    }

    void DrawSlot(Rect r, int slot, string id, int count, string keyText, NarrativeData story, ConsumableUse use, float s)
    {
        Solid(r, UiTheme.WindowBgColor);
        var def = Consumables.Find(id);
        if (def != null)
        {
            var item = IconFor(slot - HealthSlot, id, story);
            var prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, count > 0 ? 1f : EmptyAlpha);
            GearIcons.Draw(r, item, GearText.OutlineColor(item), Name(story, id));
            GUI.color = prev;
            if (use != null && def.SharesPotionCooldown && use.PotionCooldownLeft > 0f)
            {
                float share = Mathf.Clamp01(use.PotionCooldownLeft / ConsumableTuning.PotionCooldownSeconds);
                Solid(new Rect(r.x, r.y, r.width, r.height * share), CooldownShade);
                Text(r, $"{use.PotionCooldownLeft:0.0}", UiTheme.WarningColor, TextAnchor.MiddleCenter);
            }
            if (use != null && use.Current == def)
            {
                float ph = Mathf.Round(ProgressHeight * s);
                Solid(new Rect(r.x, r.yMax - ph, r.width * use.Progress, ph), UiTheme.AccentColor);
            }
            Text(new Rect(r.x, r.y, r.width - 3f, r.height - 1f), $"x{count}", count > 0 ? Color.white : UiTheme.WarningColor, TextAnchor.LowerRight);
        }
        else Frame(r, UiTheme.BorderColor);

        float kw = Mathf.Round(KeyCapWidth * s), kh = Mathf.Round(KeyCapHeight * s);
        var key = new Rect(r.center.x - kw * 0.5f, r.yMax + Mathf.Round(KeyCapGap * s), kw, kh);
        Solid(key, UiTheme.WindowBgColor);
        Frame(key, UiTheme.BorderColor);
        Text(key, keyText, UiTheme.AccentColor, TextAnchor.MiddleCenter);
    }

    // One stack of the item, only to hand GearIcons its id and rarity; kept while the slot holds the same item.
    GearItem IconFor(int cache, string id, NarrativeData story)
    {
        var item = icons[cache];
        if (item == null || item.ResourceId != id)
            icons[cache] = item = GearItem.OfResource(id, 1, story?.FindResource(id)?.Rarity ?? Rarity.Common);
        return item;
    }

    void EnsureStyle(float s)
    {
        int font = Mathf.RoundToInt(11f * s);
        if (label != null && labelFont == font) return;
        labelFont = font;
        label = new GUIStyle(GUI.skin.label) { fontSize = font, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0) };
        label.normal.textColor = label.hover.textColor = label.active.textColor = label.focused.textColor = Color.white;
    }

    void Text(Rect r, string text, Color colour, TextAnchor anchor)
    {
        var prev = GUI.color;
        GUI.color = colour;
        label.alignment = anchor;
        GUI.Label(r, text, label);
        GUI.color = prev;
    }

    static void Solid(Rect r, Color colour)
    {
        var prev = GUI.color;
        GUI.color = colour;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = prev;
    }

    static void Frame(Rect r, Color colour)
    {
        Solid(new Rect(r.x, r.y, r.width, 1f), colour);
        Solid(new Rect(r.x, r.yMax - 1f, r.width, 1f), colour);
        Solid(new Rect(r.x, r.y, 1f, r.height), colour);
        Solid(new Rect(r.xMax - 1f, r.y, 1f, r.height), colour);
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
        AudioSource.PlayClipAtPoint(use.Current.IsDrink ? Gulp : Crunch, at, Volume);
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
