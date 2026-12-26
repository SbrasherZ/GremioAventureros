using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The arena's combat HUD, with OnGUI: health, vigor and statuses bottom left, the wave and experience at the top, a bar over
// each enemy with its name and modifiers in Spanish, the boss's bar, the controls on the right, and with O the numbers.
public sealed partial class ArenaBootstrap
{
    // Bars drain once per frame, on Repaint (decision 2026-12-08). Before, every OnGUI event (Layout and Repaint at
    // least) moved them, so these are twice the old 0.15 and 2.5: the same visible speed.
    const float MinDrainSpeed = 0.3f;
    const float DrainGapFactor = 5f;
    const float HealthGreenAbove = 0.50f;
    const float HealthYellowAbove = 0.20f;
    const float FloaterLifetime = 1.1f;
    const float FloaterOutlinePx = 1.5f;
    const float TopRightHudLeftShare = 0.55f; // the objectives and key hint lines reach about this far left
    Rect topRightHudRect;
    const float FloaterPopSeconds = 0.15f;
    const float FloaterStartScale = 1.4f;
    const float BarShear = -0.25f;
    const float CastBarWidth = 220f;
    const float CastBarHeight = 14f;
    const float CastBarOffsetY = 40f;
    const float CastLabelWidth = 280f;
    const float CastLabelHeight = 20f;
    const float CastLabelGap = 2f;
    const string CastBarId = "player.cast";
    const string MineBarId = "player.mine";

    static readonly Status[] AllStatuses = (Status[])System.Enum.GetValues(typeof(Status)); // the tags loop these every OnGUI event
    static readonly Buff[] AllBuffs = (Buff[])System.Enum.GetValues(typeof(Buff));
    static readonly Color HealthGreen = new Color(0.18f, 0.75f, 0.44f);
    static readonly Color HealthYellow = new Color(0.90f, 0.71f, 0.13f);
    static readonly Color HealthRed = new Color(0.84f, 0.23f, 0.23f);
    // VigorBarColor is stamina ("resistencia" on screen); SkillVigorBarColor is skill vigor ("vigor" on screen).
    static readonly Color VigorBarColor = new Color(1f, 0.55f, 0.12f); // fixed orange: never mistaken for the green, yellow or red health
    static readonly Color SkillVigorBarColor = new Color(0.68f, 0.42f, 0.95f); // violet for SkillVigor ("vigor"): apart from health, stamina and mana
    static readonly Color ManaBarColor = new Color(0.25f, 0.45f, 0.90f);
    static readonly Color MineBarColor = new Color(0.84f, 0.56f, 0.24f);
    static readonly Color KiBarColor = new Color(0.95f, 0.85f, 0.45f); // pale gold for the Brawler's ki
    static readonly Color MagazineBarColor = new Color(0.75f, 0.55f, 0.20f);
    static readonly Color DebuffBorderColor = new Color(0.84f, 0.23f, 0.23f);
    static readonly Color PoisonBorderColor = new Color(0.35f, 0.85f, 0.35f);
    static readonly Color SlowBorderColor = new Color(0.85f, 0.72f, 0.30f);
    static readonly Color CurseBorderColor = new Color(0.62f, 0.28f, 0.85f);
    static readonly Color BurnFloaterColor = new Color(1f, 0.55f, 0.15f); // orange: apart from bleed's red and poison's green
    static readonly Color BuffBorderColor = new Color(0.35f, 0.85f, 1.00f);

    readonly List<string> notes = new List<string>();
    readonly List<(Vector3 at, string text, Color color, float born)> floaters = new List<(Vector3, string, Color, float)>();
    readonly Dictionary<string, float> shownBars = new Dictionary<string, float>();
    string banner;
    float bannerUntil, hurtUntil, hurtStrength;
    int lastSkillKey = -1;
    float lastSkillKeyUntil;
    int stylesFontSize = -1;
    GUIStyle small, centred, big, tagStyle, floating, barLabelStyle, medallionStyle, bossNameStyle, pillTextStyle;
    Texture2D eyeHalfTex, eyeOpenTex, medallionTex, vignetteTex;
    Color32 medallionFillCached, medallionRingCached;

    public IReadOnlyList<string> Notes => notes;

    public void Note(string line)
    {
        notes.Add(line);
        if (notes.Count > 12) notes.RemoveAt(0);
    }

    void Banner(string text, float seconds)
    {
        banner = text;
        bannerUntil = Time.unscaledTime + seconds;
    }

    // showNumber false: damage over time, whose summed number DotFloater pops once a second.
    public void Hurt(float amount, bool showNumber = true)
    {
        CancelCaveMining(requireRelease: true, reason: Loc.T("Minado interrumpido", "Mining interrupted"));
        hurtUntil = Time.unscaledTime + 0.35f;
        hurtStrength = Mathf.Clamp(amount / 20f, 0.25f, 0.6f);
        if (showNumber) floaters.Add((PlayerFloaterSpot, $"-{amount:0.#}", new Color(1f, 0.35f, 0.3f), Time.unscaledTime));
    }

    public void DotFloater(float amount, Status kind) =>
        floaters.Add((PlayerFloaterSpot, $"-{amount:0.#}", kind == Status.Burn ? BurnFloaterColor : StatusBorderColor(kind), Time.unscaledTime));

    Vector3 PlayerFloaterSpot => Player.transform.position + Player.Forward * 1.2f + Vector3.up * 0.4f;

    public void Healed(ArenaEnemy target, float amount)
    {
        if (amount <= 0f) return;
        Fx.HealMotes(target ? target.transform.position : Player.transform.position);
        string text = $"+{amount:0.#}";
        if (target) Floating(target, text, HealthGreen);
        else Floating(Player.transform.position + Player.Forward * 1.2f + Vector3.up * 0.4f, text, HealthGreen);
    }

    public void Floating(ArenaEnemy e, string text, Color c) => floaters.Add((e.Center + Vector3.up * (e.Height * 0.6f), text, c, Time.unscaledTime));

    public void Floating(Vector3 at, string text, Color c) => floaters.Add((at, text, c, Time.unscaledTime));

    // A blow of the player landed: floating number always, a line in the log when the numbers are shown, "desviado" when deflected.
    public void Struck(ArenaEnemy e, Blow b, Wound w, bool behind)
    {
        string hand = b.Hand == 1 ? Loc.T("mano izq.", "off-hand") : b.Hand == 2 ? Loc.T("dos armas", "dual wield") : Loc.T("mano der.", "main hand");
        // damage numbers always pop (DECISIONES 2026-11-20); O only adds the log line
        Vector3 jitter = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(-0.05f, 0.15f), Random.Range(-0.22f, 0.22f));
        Color numColor = w.Deflected ? new Color(0.7f, 0.7f, 0.75f)
            : b.Crit ? new Color(1f, 0.88f, 0.22f)
            : b.Heavy ? new Color(1f, 0.6f, 0.2f)
            : Color.white;
        string numText = b.Crit ? $"{w.Damage:0.#}!" : $"{w.Damage:0.#}";
        floaters.Add((e.Center + Vector3.up * (e.Height * 0.5f) + jitter, numText, numColor, Time.unscaledTime));
        if (b.Crit && Fx) Fx.HitStop(0.045f);
        if (w.GuardBroken)
        {
            Floating(e, Loc.T("¡GUARDIA ROTA!", "GUARD BROKEN!"), new Color(0.35f, 0.9f, 1f));
            if (Fx) Fx.HitStop(0.055f);
        }
        else if (behind && !w.Deflected)
        {
            Floating(e, Loc.T("¡ESPALDA!", "BACKSTAB!"), new Color(1f, 0.72f, 0.28f));
        }
        if (ShowNumbers)
        {
            Note($"{(b.Heavy ? Loc.T("Pesado", "Heavy") : Loc.T("Golpe", "Hit"))} ({hand}, {KindName(b.Kind)}) {b.Damage:0.#} → {w.Damage:0.#}"
                + (behind ? Loc.T(" · por la espalda", " · backstab") : "")
                + (w.Deflected ? Loc.T(" · desviado", " · deflected") : "")
                + (w.GuardBroken ? Loc.T(" · rompe la guardia", " · guard broken") : "")
                + $" · {e.Name} {e.Health:0}/{e.MaxHealth:0}");
        }
        if (w.Deflected) Floating(e, Loc.T("desviado", "deflected"), new Color(0.75f, 0.75f, 0.8f));
    }

    static string KindName(DamageKind k) => k switch
    {
        DamageKind.Slash => Loc.T("corte", "slash"),
        DamageKind.Pierce => Loc.T("perforación", "pierce"),
        DamageKind.Blunt => Loc.T("contundente", "blunt"),
        _ => Loc.T("mágico", "magic"),
    };

    void Floaters() => floaters.RemoveAll(f => Time.unscaledTime - f.born > FloaterLifetime);

    void Styles()
    {
        int smallFont = UiTheme.SmallFontSize;
        if (small != null && stylesFontSize == smallFont) return;
        stylesFontSize = smallFont;
        float s = UiTheme.Scale;

        small = new GUIStyle(GUI.skin.label) { fontSize = smallFont, wordWrap = true };
        centred = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(13f * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20f * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
        tagStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(11f * s), alignment = TextAnchor.LowerCenter, fontStyle = FontStyle.Bold };
        floating = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(18f * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        barLabelStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(11f * s),
            alignment = TextAnchor.MiddleRight,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset(Mathf.RoundToInt(4f * s), Mathf.RoundToInt(6f * s), 0, 0)
        };
        medallionStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20f * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        bossNameStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(15f * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        pillTextStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(11f * s),
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset(Mathf.RoundToInt(5f * s), Mathf.RoundToInt(5f * s), 0, 0)
        };
    }

    void OnGUI()
    {
        if (Player == null || LoadingScreen.Open) return; // no HUD ghosting through the loading screen's fade (pasada 3, n.º 13)
        Styles();
        float w = Screen.width, h = Screen.height, s = UiTheme.Scale;

        if (Time.unscaledTime < hurtUntil)
        {
            EnsureVignetteTexture();
            float alpha = hurtStrength * (hurtUntil - Time.unscaledTime) / 0.35f;
            GUI.color = new Color(0.85f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0, 0, w, h), vignetteTex, ScaleMode.StretchToFill);
        }
        if (outingState == OutingState.RoomTransition)
        {
            float t = 1f - Mathf.Clamp01((nextOutingStepAt - Time.unscaledTime) / OutingTuning.RoomTransitionSeconds);
            GUI.color = new Color(0, 0, 0, t * 0.85f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
        }
        DrawCryptFade(w, h);
        DrawSiegeHud();
        GUI.color = Color.white;

        EnemyBars();
        DrawFloatingNumbers(h, s);
        GUI.color = Color.white;

        // Crosshair, awareness indicator, and the charge level beside it.
        float crossW = Mathf.Round(20f * s), crossH = Mathf.Round(24f * s);
        GUI.Label(new Rect(w / 2 - crossW * 0.5f, h / 2 - crossH * 0.5f, crossW, crossH), "+", centred);
        AwarenessIndicator(w, h);
        if (Player.Current == ArenaPlayer.Action.Charge)
        {
            string dots = "";
            // A bow's draw fills the same dots, then "listo"; over-drawn they show the charge level.
            bool draw = Player.Loadout.Draws && Player.ChargeLevel == 0;
            int filled = draw ? (int)(Player.DrawProgress * CombatTuning.ChargeLevels) : Player.ChargeLevel;
            for (int i = 1; i <= CombatTuning.ChargeLevels; i++) dots += i <= filled ? "●" : "○";
            if (draw && Player.DrawProgress >= 1) dots = Loc.T("listo", "ready");
            // The heavy's side beside the dots (ArenaPlayer.HeavyArc): a flick of the view while charging changes it.
            if (!Player.Loadout.IsRanged)
                dots = Player.HeavyArc switch { HeavyArc.Left => "◀ " + dots, HeavyArc.Right => dots + " ▶", HeavyArc.Overhead => "▼ " + dots + " ▼", _ => dots };
            GUI.color = new Color(1f, 0.8f, 0.4f);
            float dotsW = Mathf.Round(160f * s), dotsH = Mathf.Round(22f * s);
            GUI.Label(new Rect(w / 2 - dotsW * 0.5f, h / 2 + Mathf.Round(14f * s), dotsW, dotsH), dots, centred);
            GUI.color = Color.white;
        }
        DrawCastBar(w, h, s);
        DrawMineBar(w, h, s);
        DrawPickupBar(w, h, s);
        DrawFishingHud(w, h, s);

        DrawPlayerFrame(h, s);
        SkillSlots(w, h);
        DrawQuickBar();

        // The room or wave, the haul, the experience, the deaths.
        int alive = 0;
        foreach (var e in Enemies)
            if (e && e.Alive && !e.Ally && (!e.Spec.IsPrey || e.IsHostilePrey))
                alive++;

        float topRightBottom = 0f;
        if (Duelists != null) DuelHud(w);
        else if (InCrypt)
        {
            DrawCryptHud(w, h, s, out topRightBottom);
        }
        else if (InForestOuting)
        {
            DrawForestHud(w, h, s, out topRightBottom);
        }
        else if (ActiveOuting != null && Cave != null)
        {
            var ch = CurrentCaveChamber();
            string place = ch == null ? Loc.T("Pasaje", "Passage") : ch.Secret ? Loc.T("Cámara secreta", "Secret chamber") : ch.PlanRoom >= 0 ? DisplayText.Of(ch.Kind) : Loc.T("Caverna", "Cavern");
            string weaponsText = OutingHaul.Weapons.Count > 0
                ? $" · {OutingHaul.Weapons.Count} {(OutingHaul.Weapons.Count == 1 ? Loc.T("arma", "weapon") : Loc.T("armas", "weapons"))}"
                : "";
            topRightBottom = DrawTopRightLine($"{ActiveOuting.Mission.Name} · {place} · {Loc.T("quedan", "left")} {alive} · {Loc.T("Botín", "Loot")}: {Currency.Format(OutingHaul.Copper)} · {OutingHaul.TotalResourceUnits} {Loc.T("recursos", "resources")}{weaponsText}", w, s);

            var near = outingState == OutingState.RoomActive ? NearestCaveProp() : null;
            if (near != null)
            {
                string prompt = near.Room.Kind switch
                {
                    DungeonRoomKind.Safe => Loc.T("Pulsa E para descansar", "Press E to rest"),
                    DungeonRoomKind.Chest => Loc.T("Pulsa E para abrir el cofre", "Press E to open the chest"),
                    DungeonRoomKind.Core => coreHoldTime > 0
                        ? Loc.T($"Mantén E para tomar el núcleo ({coreHoldTime:0.0}/{OutingTuning.CoreTakeSeconds:0} s)", $"Hold E to take the core ({coreHoldTime:0.0}/{OutingTuning.CoreTakeSeconds:0} s)")
                        : Loc.T("Mantén E para tomar el núcleo", "Hold E to take the core"),
                    _ => null,
                };
                if (prompt != null) DrawInteractPrompt(w, h, s, prompt);
            }
            else if (outingState == OutingState.RoomActive && NearestClosedSecretDoor() >= 0)
            {
                string prompt = secretHoldTime > 0
                    ? Loc.T($"Mantén E para abrir el pasaje ({secretHoldTime:0.0}/{CaveTuningGame.SecretOpenSeconds:0.0} s)", $"Hold E to open the passage ({secretHoldTime:0.0}/{CaveTuningGame.SecretOpenSeconds:0.0} s)")
                    : Loc.T("Mantén E para examinar la roca", "Hold E to examine the rock");
                DrawInteractPrompt(w, h, s, prompt);
            }
            else if (outingState == OutingState.RoomActive && NearestDroppedTorch() >= 0)
            {
                DrawInteractPrompt(w, h, s, Loc.T("Pulsa E para recoger la antorcha", "Press E to pick up the torch"));
            }
            else if (outingState == OutingState.RoomActive && !IsMining && NearestMineableVeinCell() is CaveVeinCellEntry veinCell)
            {
                string prompt = ActiveOuting.HasPickaxe
                    ? Loc.T($"Mantén E para minar ({VeinOreDisplayName(veinCell.Vein.Ore)})", $"Hold E to mine ({VeinOreDisplayName(veinCell.Vein.Ore)})")
                    : Loc.T("Necesitas un pico", "You need a pickaxe");
                DrawInteractPrompt(w, h, s, prompt);
            }
        }
        else if (ActiveOuting != null && CurrentRoom != null)
        {
            string roomKind = DisplayText.Of(CurrentRoom.Kind);
            string leftText = CurrentRoom.Kind is DungeonRoomKind.Combat or DungeonRoomKind.Boss ? $" · {Loc.T("quedan", "left")} {alive}" : "";
            string weaponsText = OutingHaul.Weapons.Count > 0
                ? $" · {OutingHaul.Weapons.Count} {(OutingHaul.Weapons.Count == 1 ? Loc.T("arma", "weapon") : Loc.T("armas", "weapons"))}"
                : "";
            topRightBottom = DrawTopRightLine($"{ActiveOuting.Mission.Name} · {Loc.T("Sala", "Room")} {OutingRoomIndex + 1} {Loc.T("de", "of")} {OutingRoomCount} ({roomKind}){leftText} · {Loc.T("Botín", "Loot")}: {Currency.Format(OutingHaul.Copper)} · {OutingHaul.TotalResourceUnits} {Loc.T("recursos", "resources")}{weaponsText}", w, s);

            if (outingState == OutingState.RoomActive && !propUsed && PlayerNearProp())
            {
                string prompt = CurrentRoom.Kind switch
                {
                    DungeonRoomKind.Safe => Loc.T("Pulsa E para descansar", "Press E to rest"),
                    DungeonRoomKind.Chest => Loc.T("Pulsa E para abrir el cofre", "Press E to open the chest"),
                    DungeonRoomKind.Core => coreHoldTime > 0
                        ? Loc.T($"Mantén E para tomar el núcleo ({coreHoldTime:0.0}/{OutingTuning.CoreTakeSeconds:0} s)", $"Hold E to take the core ({coreHoldTime:0.0}/{OutingTuning.CoreTakeSeconds:0} s)")
                        : Loc.T("Mantén E para tomar el núcleo", "Hold E to take the core"),
                    _ => null,
                };
                if (prompt != null) DrawInteractPrompt(w, h, s, prompt);
            }
        }
        else
        {
            string waveLine = $"{DisplayText.WaveName((int)Wave, WaveNames[(int)Wave])}" + (Wave == WaveKind.Mixed ? $" ({Loc.T("semilla", "seed")} {WaveSeed})" : "")
                + $" · {Loc.T("quedan", "left")} {alive} · {Loc.T("exp de la oleada", "wave xp")} +{WaveXp} · {Loc.T("total", "total")} {TotalXp} · {Loc.T("caídas", "downs")} {Deaths}";
            topRightBottom = DrawTopRightLine(waveLine, w, s);
        }

        if (Duelists == null && ActiveOuting != null) DrawDownedPrompt(w, h, s);

        if (Duelists == null && ActiveOuting != null && !InForestOuting && !InCrypt)
        {
            float xpY = topRightBottom > 0f ? topRightBottom + Mathf.Round(4f * s) : Mathf.Round(10f * s);
            topRightBottom = DrawTopRightLine($"+{PendingBossExperience} exp en esta salida", w, s, xpY);
        }

        if (ShowNumbers && MindLine() is string mind)
        {
            GUI.color = UiTheme.TextColor;
            GUI.Label(new Rect(Mathf.Round(16f * s), Mathf.Round(36f * s), Mathf.Round(680f * s), Mathf.Round(22f * s)), mind, small);
            GUI.color = Color.white;
        }
        if (Party.Length > 0 && !BuildPanelOpen) PartyHud();
        if (banner != null && Time.unscaledTime < bannerUntil) DrawBanner(w, h, s);

        DrawControlsAndHints(w, h, s, topRightBottom);
        DrawStyleComboHud(w, h, s, topRightBottom);
        DrawWeaponActivePill(w, h, s);
        DrawArenaSurvivalBars(w, h, s);
        DrawDungeonExitBanner(w, h, s);
        DrawLootFeed(w, s, topRightBottom);
        if (BuildPanelOpen) BuildPanel(w, h);
        DrawOutingPause(w, h, s);
        if (InForestOuting && ForestOutcome != null) DrawForestResultPanel(w, h, s);

        // The log: only when ShowNumbers is on.
        if (ShowNumbers && notes.Count > 0)
        {
            int count = notes.Count;
            float lineH = Mathf.Round(17f * s);
            float logW = Mathf.Round(580f * s);
            float ly = h - Mathf.Round(42f * s) - lineH * count;
            GUI.color = new Color(UiTheme.TextColor.r, UiTheme.TextColor.g, UiTheme.TextColor.b, 0.88f);
            for (int i = 0; i < count; i++, ly += lineH)
                GUI.Label(new Rect(w - logW - Mathf.Round(12f * s), ly, logW, lineH + 2f), notes[i], small);
            GUI.color = Color.white;
        }
    }

    // One line below the E prompt's place, so both can show at the campfire.
    void DrawDownedPrompt(float w, float h, float s)
    {
        if (outingState == OutingState.RoomActive && DownedPrompt() is string prompt)
            DrawInteractPrompt(w, h + Mathf.Round(52f * s), s, prompt);
    }

    void DrawInteractPrompt(float w, float h, float s, string prompt)
    {
        GUI.color = UiTheme.WarningColor;
        float pw = Mathf.Round(420f * s), ph = Mathf.Round(24f * s);
        GUI.Label(new Rect(w / 2 - pw * 0.5f, h / 2 + Mathf.Round(36f * s), pw, ph), prompt, centred);
        GUI.color = Color.white;
    }

    float DrawTopRightLine(string text, float w, float s, float? topY = null)
    {
        var content = new GUIContent(CoinIcons.TextForMeasure(text, UiTheme.WindowSmall.richText));
        Vector2 textSize = UiTheme.WindowSmall.CalcSize(content);
        float padH = Mathf.Round(10f * s), padV = Mathf.Round(4f * s);
        float boxW = Mathf.Min(w * 0.62f, Mathf.Ceil(textSize.x) + padH * 2f);
        float textH = Mathf.Ceil(UiTheme.WindowSmall.CalcHeight(content, boxW - padH * 2f));
        float boxH = Mathf.Max(Mathf.Ceil(textSize.y), textH) + padV * 2f;
        float margin = Mathf.Round(10f * s);
        var r = new Rect(w - boxW - margin, topY ?? margin, boxW, boxH);
        DrawThemedFrame(r, UiTheme.WindowBgColor, UiTheme.BorderColor, 1);
        CoinIcons.Label(new Rect(r.x + padH, r.y + padV, r.width - padH * 2f, r.height - padV * 2f), text, UiTheme.WindowSmall);
        return r.yMax;
    }

    void DrawLootFeed(float w, float s, float topRightBottom)
    {
        if (lootFeed.Count == 0) return;
        float now = Time.unscaledTime;
        float totalLife = LootFeedHoldSeconds + LootFeedFadeSeconds;
        for (int i = lootFeed.Count - 1; i >= 0; i--)
            if (now - lootFeed[i].CreatedAt >= totalLife)
                lootFeed.RemoveAt(i);
        if (lootFeed.Count == 0) return;

        float margin = Mathf.Round(12f * s);
        float cardW = Mathf.Round(330f * s);
        float cardH = Mathf.Round(46f * s);
        float gap = Mathf.Round(6f * s);
        float x = w - cardW - margin;
        float y = topRightBottom + Mathf.Round(12f * s);

        Color prev = GUI.color;
        Color prevContent = GUI.contentColor;
        for (int i = lootFeed.Count - 1; i >= 0; i--)
        {
            var e = lootFeed[i];
            float age = now - e.CreatedAt;
            float alpha = age <= LootFeedHoldSeconds
                ? 1f
                : Mathf.Clamp01(1f - (age - LootFeedHoldSeconds) / LootFeedFadeSeconds);

            var rect = new Rect(x, y, cardW, cardH);
            GUI.color = new Color(0.08f, 0.11f, 0.16f, 0.82f * alpha);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = new Color(e.Empty ? 0.55f : 0.92f, e.Empty ? 0.55f : 0.76f, e.Empty ? 0.58f : 0.36f, 0.90f * alpha);
            GUI.DrawTexture(new Rect(rect.x, rect.y, Mathf.Round(4f * s), rect.height), Texture2D.whiteTexture);

            GUI.color = Color.white;
            GUI.contentColor = new Color(e.Empty ? 0.75f : 0.98f, e.Empty ? 0.75f : 0.85f, e.Empty ? 0.78f : 0.45f, alpha);
            GUI.Label(new Rect(rect.x + Mathf.Round(12f * s), rect.y + Mathf.Round(4f * s), rect.width - Mathf.Round(18f * s), Mathf.Round(18f * s)), e.Header, small);

            GUI.contentColor = new Color(1f, 1f, 1f, alpha);
            CoinIcons.Label(new Rect(rect.x + Mathf.Round(12f * s), rect.y + Mathf.Round(22f * s), rect.width - Mathf.Round(18f * s), Mathf.Round(22f * s)), e.Body, UiTheme.WindowText);
            y += cardH + gap;
        }
        GUI.contentColor = prevContent;
        GUI.color = prev;
    }

    void DrawStyleComboHud(float w, float h, float s, float topRightBottom)
    {
        if (!Player || Duelists != null) return;
        var combo = Player.Combo;
        if (combo.Count <= 0 && combo.Score <= 0f) return;
        var rank = combo.Rank;
        string rankLabel = CombatComboState.RankLabel(rank);
        Color accent = rank switch
        {
            StyleRank.SSS => new Color(1f, 0.28f, 0.45f),
            StyleRank.SS => new Color(1f, 0.55f, 0.15f),
            StyleRank.S => new Color(1f, 0.85f, 0.22f),
            StyleRank.A => new Color(0.85f, 0.45f, 1f),
            StyleRank.B => new Color(0.35f, 0.85f, 1f),
            StyleRank.C => new Color(0.45f, 0.95f, 0.55f),
            _ => new Color(0.82f, 0.84f, 0.88f),
        };
        float panelW = Mathf.Round(176f * s);
        float panelH = Mathf.Round(82f * s);
        float margin = Mathf.Round(16f * s);
        float y = Mathf.Max(h * 0.28f, topRightBottom + Mathf.Round(12f * s));
        var rect = new Rect(w - panelW - margin, y, panelW, panelH);
        DrawThemedFrame(rect, new Color(UiTheme.WindowBgColor.r, UiTheme.WindowBgColor.g, UiTheme.WindowBgColor.b, 0.72f), accent, 2);

        if (!string.IsNullOrEmpty(rankLabel))
        {
            var prevCol = GUI.color;
            var rankStyle = new GUIStyle(big) { fontSize = Mathf.RoundToInt(34f * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            GUI.color = accent;
            GUI.Label(new Rect(rect.x + 12f * s, rect.y + 4f * s, 96f * s, 40f * s), rankLabel, rankStyle);
            GUI.color = prevCol;
        }
        var hitStyle = new GUIStyle(UiTheme.WindowTitle) { fontSize = Mathf.RoundToInt(14f * s), alignment = TextAnchor.MiddleRight };
        GUI.Label(new Rect(rect.x + 8f * s, rect.y + 8f * s, rect.width - 18f * s, 22f * s), $"{combo.Count} HIT", hitStyle);

        string title = CombatComboState.RankTitle(rank, Loc.IsEnglish);
        if (!string.IsNullOrEmpty(title))
        {
            var subStyle = new GUIStyle(UiTheme.WindowSmall) { fontSize = Mathf.RoundToInt(11f * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
            GUI.color = accent;
            GUI.Label(new Rect(rect.x + 8f * s, rect.y + 28f * s, rect.width - 18f * s, 18f * s), title, subStyle);
            GUI.color = Color.white;
        }

        var barRect = new Rect(rect.x + 12f * s, rect.y + 50f * s, rect.width - 24f * s, 7f * s);
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(barRect, Texture2D.whiteTexture);
        GUI.color = accent;
        GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * combo.DecayShare, barRect.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        string bonus = Loc.T($"+{combo.CritBonus * 100f:0}% crít · +{(combo.XpMultiplier - 1f) * 100f:0}% EXP", $"+{combo.CritBonus * 100f:0}% crit · +{(combo.XpMultiplier - 1f) * 100f:0}% XP");
        var capStyle = new GUIStyle(UiTheme.WindowSmall) { fontSize = Mathf.RoundToInt(10f * s), alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(rect.x + 6f * s, rect.y + 59f * s, rect.width - 12f * s, 18f * s), bonus, capStyle);
    }

    void DrawWeaponActivePill(float w, float h, float s)
    {
        if (!Player || Player.Loadout?.Main == null) return;
        var spec = WeaponActiveRules.ForWeapon(Player.Loadout.Main);
        if (spec == null) return;
        var state = Player.WeaponActive;
        float pw = 210f * s, ph = 32f * s;
        var r = new Rect((w - pw) * 0.5f, h - ph - 20f * s, pw, ph);
        bool ready = state.Ready;
        Color fill = ready ? new Color(0.14f, 0.24f, 0.14f, 0.90f) : new Color(0.10f, 0.12f, 0.16f, 0.85f);
        Color border = ready ? new Color(0.95f, 0.78f, 0.26f, 0.95f) : new Color(0.45f, 0.50f, 0.58f, 0.85f);
        DrawThemedFrame(r, fill, border, 2);
        if (!ready)
        {
            GUI.color = new Color(0.95f, 0.78f, 0.26f, 0.28f);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, (r.width - 4f) * state.Share, r.height - 4f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        string label = ready
            ? $"[G] {WeaponActiveRules.Callout(spec.Value.Index, Loc.IsEnglish).TrimEnd('!', '¡')}"
            : $"[G] {state.CooldownLeft:0.0} s";
        var style = new GUIStyle(UiTheme.WindowSmall)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(11f * s),
        };
        style.normal.textColor = ready ? new Color(1f, 0.90f, 0.45f) : new Color(0.78f, 0.82f, 0.88f);
        GUI.Label(r, label, style);
    }

    void DrawArenaSurvivalBars(float w, float h, float s)
    {
        if (!Player || BossGuild == null) return;
        var surv = Player.CurrentSurvival();
        float bw = 164f * s, bh = 13f * s, gap = 4f * s;
        float x = (w - bw) * 0.5f, y = h - 148f * s;
        DrawMiniNeedBar(new Rect(x, y, bw, bh), Loc.T("Hambre", "Hunger"), (float)(surv.Hunger / NeedsTuning.Full),
            new Color(0.92f, 0.58f, 0.16f), surv.IsHungry, surv.IsStarving, surv.IsHungry ? Loc.T(" (-FUE/-MAN)", " (-STR/-MP)") : "", s);
        DrawMiniNeedBar(new Rect(x, y + bh + gap, bw, bh), Loc.T("Sed", "Thirst"), (float)(surv.Thirst / NeedsTuning.Full),
            new Color(0.22f, 0.72f, 0.96f), surv.IsThirsty, surv.IsDehydrated, surv.IsThirsty ? Loc.T(" (-RES)", " (-STA)") : "", s);
        if (surv.Buff != FoodBuffKind.None)
        {
            var spec = SurvivalRules.SpecOf(surv.Buff);
            string bt = $"{(Loc.IsEnglish ? spec.DisplayNameEn : spec.DisplayNameEs)} · {surv.BuffRemainingSeconds:0}s";
            var bs = new GUIStyle(UiTheme.WindowSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(10f * s) };
            bs.normal.textColor = new Color(0.62f, 0.96f, 0.62f);
            GUI.Label(new Rect(x - 30f * s, y - 16f * s, bw + 60f * s, 15f * s), bt, bs);
        }
    }

    static void DrawMiniNeedBar(Rect r, string label, float fill, Color color, bool warn, bool critical, string debuff, float s)
    {
        float pulse = critical ? 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 8f) : 1f;
        GUI.color = warn ? new Color(0.95f, 0.24f, 0.20f, 0.85f * pulse) : new Color(0.18f, 0.22f, 0.28f, 0.85f);
        GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), Texture2D.whiteTexture);
        GUI.color = new Color(0.06f, 0.08f, 0.11f, 0.90f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = color;
        GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, Mathf.Max(0f, (r.width - 2f) * Mathf.Clamp01(fill)), r.height - 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        var st = new GUIStyle(UiTheme.WindowSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(9f * s) };
        st.normal.textColor = Color.white;
        GUI.Label(r, $"{label} {fill * 100f:0}%{debuff}", st);
    }

    void DrawDungeonExitBanner(float w, float h, float s)
    {
        if (!CoreRecoveredReadyToExit || ActiveOuting == null) return;
        float bw = Mathf.Min(560f * s, w - 40f), bh = 42f * s;
        var r = new Rect((w - bw) * 0.5f, 56f * s, bw, bh);
        DrawThemedFrame(r, new Color(0.14f, 0.12f, 0.05f, 0.92f), new Color(0.96f, 0.78f, 0.24f, 0.96f), 2);
        string msg = Loc.T(
            "¡Mazmorra completada! Núcleo obtenido · [L] Salir (puedes seguir saqueando cofres)",
            "Dungeon cleared! Core obtained · [L] Exit (you can keep looting chests)");
        var st = new GUIStyle(UiTheme.WindowSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(12f * s) };
        st.normal.textColor = new Color(1f, 0.92f, 0.50f);
        GUI.Label(r, msg, st);
    }

    void DrawBanner(float w, float h, float s)
    {
        var content = new GUIContent(banner);
        float maxW = Mathf.Min(Mathf.Round(540f * s), w - Mathf.Round(40f * s));
        Vector2 size = big.CalcSize(content);
        float padH = Mathf.Round(20f * s), padV = Mathf.Round(10f * s);
        float boxW = Mathf.Clamp(Mathf.Ceil(size.x) + padH * 2f, Mathf.Round(240f * s), maxW);
        float innerH = Mathf.Ceil(big.CalcHeight(content, boxW - padH * 2f));
        float boxH = Mathf.Max(Mathf.Round(44f * s), innerH + padV * 2f);
        var r = new Rect(w / 2 - boxW * 0.5f, h * 0.20f, boxW, boxH);
        GUI.Box(r, GUIContent.none, UiTheme.Window);
        UiTheme.Corners(r);
        Color prev = GUI.color;
        GUI.color = UiTheme.TextColor;
        GUI.Label(new Rect(r.x + padH, r.y + padV, r.width - padH * 2f, r.height - padV * 2f), content, big);
        GUI.color = prev;
    }

    void DrawControlsAndHints(float w, float h, float s, float topRightBottom = 0f)
    {
        float margin = Mathf.Round(10f * s);
        float topY = Mathf.Max(Mathf.Round(42f * s), topRightBottom + Mathf.Round(6f * s));
        if (Cave != null)
        {
            float secs = PlayerTorchRemainingSeconds;
            string torchStatus = HasActiveTorchInHand
                ? Loc.T(
                    $"Antorcha {Mathf.FloorToInt(secs / 60f)}:{Mathf.FloorToInt(secs % 60f):00} · T: {(PlayerTorchLit ? "apagar" : "encender")} · G: lanzar",
                    $"Torch {Mathf.FloorToInt(secs / 60f)}:{Mathf.FloorToInt(secs % 60f):00} · T: {(PlayerTorchLit ? "extinguish" : "light")} · G: throw")
                : Loc.T("T: antorcha", "T: torch");
            var caveContent = new GUIContent(InCrypt
                ? (InStandaloneCrypt
                    ? Loc.T($"{torchStatus} · E: subir / secreto · Ctrl: sigilo · L: otra cripta · H: controles · Esc: pausa", $"{torchStatus} · E: stairs / secret · Ctrl: stealth · L: another crypt · H: controls · Esc: pause")
                    : Loc.T($"{torchStatus} · E: subir / secreto · Ctrl: sigilo · H: controles · Esc: pausa", $"{torchStatus} · E: stairs / secret · Ctrl: stealth · H: controls · Esc: pause"))
                : InForestOuting
                    ? (ForestIsNight
                        ? Loc.T($"{torchStatus} · E: recoger / cripta / volver · Ctrl: sigilo · J: bosque · M: pradera · H: controles · Esc: pausa", $"{torchStatus} · E: gather / crypt / return · Ctrl: stealth · J: forest · M: meadow · H: controls · Esc: pause")
                        : Loc.T("E: recoger / cripta / volver · Ctrl: sigilo · J: bosque · M: pradera · H: controles · Esc: pausa", "E: gather / crypt / return · Ctrl: stealth · J: forest · M: meadow · H: controls · Esc: pause"))
                    : Loc.T($"{torchStatus} · E: interactuar · Ctrl: sigilo · H: controles · Esc: pausa", $"{torchStatus} · E: interact · Ctrl: stealth · H: controls · Esc: pause"));
            Vector2 cSize = UiTheme.WindowSmall.CalcSize(caveContent);
            float padH = Mathf.Round(8f * s), padV = Mathf.Round(3f * s);
            float cw = Mathf.Ceil(cSize.x) + padH * 2f, ch = Mathf.Ceil(cSize.y) + padV * 2f;
            var cr = new Rect(w - cw - margin, topY, cw, ch);
            DrawThemedFrame(cr, UiTheme.WindowBgColor, UiTheme.BorderColor, 1);
            GUI.Label(new Rect(cr.x + padH, cr.y + padV, cr.width - padH * 2f, cr.height - padV * 2f), caveContent, UiTheme.WindowSmall);
            topY = cr.yMax + Mathf.Round(6f * s);
        }
        // Remembered for next frame's enemy tags: they draw before this HUD and would peek out from under it.
        topRightHudRect = new Rect(w * TopRightHudLeftShare, 0f, w * (1f - TopRightHudLeftShare), topY);

        if (ControlsHelpOpen)
        {
            float panelW = Mathf.Min(Mathf.Round(310f * s), w - margin * 2f);
            float innerW = panelW - UiTheme.Window.padding.horizontal;
            string body1 = Loc.T(
                "Clic izq.: golpe (clics seguidos: cadena de 3)\nMantener clic izq.: cargar pesado, soltar: golpear\n(cargando, un giro rápido del ratón a un lado o arriba:\nel pesado sale desde ese lado)\n(ballesta de repetición: mantener = ráfaga hasta vaciar el cargador)\nArco: clic der. mantenido tensa; tensado, clic izq.\ndispara (mantener: tiro cargado); una flecha por tensada\nBallesta: clic izq. dispara; se carga sola después, caminando lento\nN: cambiar de flechas o virotes\nClic der. mantenido: guardia (al alzarla: parry a pesados;\nno con arco ni ballesta)\nCon guardia y escudo, clic izq.: golpe de escudo\nEspacio + dirección: paso rápido (solo Espacio: atrás)\nShift mantenido: correr (gasta un poco de resistencia)\nCtrl izq. mantenido: sigilo\nX: descansar (W: levantarse, doble W: rápido)\nU: enfundar o desenfundar (enfundada, un clic la saca)\nF: arrastrar a un compañero caído (junto a una fogata despierta)\nWASD y ratón: moverse y mirar",
                "Left click: attack (tap chain: 3-hit combo)\nHold left click: charge heavy, release: strike\n(while charging, flick mouse sideways or up:\nheavy swings from that angle)\n(repeating crossbow: hold = burst until magazine empties)\nBow: hold right click to draw; left click fires\n(hold: power shot); one arrow per draw\nCrossbow: left click fires; reloads automatically while walking slowly\nN: switch arrows or bolts\nHold right click: guard (raising into a heavy parries;\nnot available with bow or crossbow)\nWhile guarding with a shield, left click: shield bash\nSpace + direction: quickstep (Space alone: backstep)\nHold Shift: sprint (spends stamina)\nHold Left Ctrl: stealth\nX: rest (W: stand up, double-tap W: fast rise)\nU: sheathe or draw weapon (when sheathed, clicking draws)\nF: drag a downed companion (wakes beside a campfire)\nWASD and mouse: move and look");
            string panelC = PracticeArena ? Loc.T("\nC: personaje (nivel y estadísticas)", "\nC: character (level and stats)") : "";
            string body2 = (SkillsAvailable ? Loc.T($"1-5: habilidades de {DisplayText.Of(preset ?? AdventurerClass.Warrior)}\n", $"1-5: {DisplayText.Of(preset ?? AdventurerClass.Warrior)} skills\n") : "")
                + (PracticeArena ? Loc.T("Alt + 1-8: armas (repetir: otra versión)\n1 espada y escudo · 2 dos armas · 3 a dos manos · 4 arco\n5 bastón · 6 ballesta de repetición · 7 varita y orbe\n8 grimorio y orbe\n", "Alt + 1-8: weapons (repeat: variant)\n1 sword & shield · 2 dual wield · 3 two-handed · 4 bow\n5 staff · 6 repeating crossbow · 7 wand & orb\n8 grimoire & orb\n") : "")
                + (InCrypt
                    ? Loc.T("E: subir por la escalera / abrir pasaje secreto\nT: antorcha", "E: climb stairs / open secret passage\nT: torch")
                      + (InStandaloneCrypt ? Loc.T(" · L: otra cripta (siguiente rareza)", " · L: another crypt (next rarity)") : "")
                      + Loc.T("\nH: controles · Tab: inventario · O: números", "\nH: controls · Tab: inventory · O: numbers") + panelC + Loc.T("\nEsc: pausa (volver al gremio)", "\nEsc: pause (return to guild)")
                    : InForestOuting
                        ? Loc.T("E: juntar / recoger · bajar en el mausoleo · volver al gremio\nJ: encargo de bosque · M: encargo de pradera (prueba)", "E: gather / pick up · descend at mausoleum · return to guild\nJ: forest errand · M: meadow errand (test)")
                          + (ForestIsNight ? Loc.T(" · T: antorcha", " · T: torch") : "")
                          + Loc.T("\nH: controles · Tab: inventario · O: números", "\nH: controls · Tab: inventory · O: numbers") + panelC + Loc.T("\nEsc: pausa (volver al gremio)", "\nEsc: pause (return to guild)")
                        : ActiveOuting != null
                            ? Loc.T("E: hoguera / cofre / núcleo / pasaje / minar veta\nT: antorcha · H: controles\nTab: inventario · O: números", "E: campfire / chest / core / passage / mine vein\nT: torch · H: controls\nTab: inventory · O: numbers") + panelC + Loc.T("\nEsc: pausa (abandonar salida: vuelve al tablón)", "\nEsc: pause (abandon outing: back to board)")
                            : Loc.T("F1 un slime · F2 tres slimes · F3 goblins\nF4 lobos · F5 mixta · G mixta nueva · F6 jefe · F7 chamán\nR: reiniciar oleada · O: números · H: controles\nTab: inventario (con tu personaje)\nV: duelo de aventureros (repetir: otro)\nB: Duelo con habilidades (repetir: otro)\nP: aliados · J: encargo de bosque · M: pradera (prueba) · L: cripta (prueba)\nC: personaje (nivel y estadísticas)\nEsc: soltar el ratón · K: volver al gremio", "F1 one slime · F2 three slimes · F3 goblins\nF4 wolves · F5 mixed · G new mixed · F6 boss · F7 shaman\nR: reset wave · O: numbers · H: controls\nTab: inventory (with your character)\nV: adventurer duel (repeat: another)\nB: Skill duel (repeat: another)\nP: allies · J: forest errand · M: meadow (test) · L: crypt (test)\nC: character (level and stats)\nEsc: release mouse · K: return to guild"));

            string ctrlTitle = Loc.T("[ Controles ]", "[ Controls ]");
            string ctrlSub = Loc.T("ARENA DE COMBATE (prototipo)", "COMBAT ARENA (prototype)");
            float titleH = UiTheme.WindowTitle.CalcHeight(new GUIContent(ctrlTitle), innerW);
            float subH = UiTheme.WindowSmall.CalcHeight(new GUIContent(ctrlSub), innerW);
            float b1H = UiTheme.WindowSmall.CalcHeight(new GUIContent(body1), innerW);
            float b2H = UiTheme.WindowSmall.CalcHeight(new GUIContent(body2), innerW);
            float panelH = Mathf.Min(h - topY - Mathf.Round(36f * s), titleH + subH + b1H + b2H + UiTheme.Window.padding.vertical + Mathf.Round(20f * s));

            var panelRect = new Rect(w - panelW - margin, topY, panelW, panelH);
            GUILayout.BeginArea(panelRect, UiTheme.Window);
            GUILayout.Label(ctrlTitle, UiTheme.WindowTitle);
            GUILayout.Label(ctrlSub, UiTheme.WindowSmall);
            GUILayout.Label(body1, UiTheme.WindowSmall);
            GUILayout.Label(body2, UiTheme.WindowSmall);
            GUILayout.EndArea();
            UiTheme.Corners(panelRect);
        }

        // Small "H: controles" key hint at bottom right.
        var keyContent = new GUIContent("H");
        var lblContent = new GUIContent(Loc.T("controles", "controls"));
        Vector2 kSize = UiTheme.KeyCap.CalcSize(keyContent);
        Vector2 lSize = UiTheme.WindowSmall.CalcSize(lblContent);
        float keyW = Mathf.Max(Mathf.Round(20f * s), Mathf.Ceil(kSize.x) + 2f);
        float rowH = Mathf.Max(Mathf.Ceil(kSize.y), Mathf.Ceil(lSize.y));
        float gap = Mathf.Round(5f * s);
        float padH2 = Mathf.Round(6f * s), padV2 = Mathf.Round(3f * s);
        float hintW = keyW + gap + Mathf.Ceil(lSize.x) + padH2 * 2f;
        float hintH = rowH + padV2 * 2f;
        var hintRect = new Rect(w - hintW - margin, h - hintH - margin, hintW, hintH);
        DrawThemedFrame(hintRect, UiTheme.WindowBgColor, UiTheme.BorderColor, 1);
        GUI.Label(new Rect(hintRect.x + padH2, hintRect.y + padV2, keyW, rowH), keyContent, UiTheme.KeyCap);
        GUI.Label(new Rect(hintRect.x + padH2 + keyW + gap, hintRect.y + padV2, Mathf.Ceil(lSize.x) + 2f, rowH), lblContent, UiTheme.WindowSmall);
    }

    void DrawFloatingNumbers(float h, float s)
    {
        int baseFont = Mathf.RoundToInt(18f * s);
        foreach (var (at, text, color, born) in floaters)
        {
            float age = Time.unscaledTime - born;
            if (age < 0 || age > FloaterLifetime) continue;
            var p = Player.View.WorldToScreenPoint(at + Vector3.up * (age * 0.9f));
            if (p.z <= 0) continue;

            float popT = Mathf.Clamp01(age / FloaterPopSeconds);
            float scale = Mathf.Lerp(FloaterStartScale, 1f, popT);
            float alpha = 1f - Mathf.Clamp01(age / FloaterLifetime);
            floating.fontSize = Mathf.Max(10, Mathf.RoundToInt(baseFont * scale));

            float fw = Mathf.Max(Mathf.Round(180f * s), Mathf.Ceil(floating.CalcSize(new GUIContent(text)).x) + Mathf.Round(16f * s));
            float fh = Mathf.Round(36f * s);
            float sx = p.x - fw * 0.5f, sy = h - p.y - fh * 0.5f;
            GUI.color = new Color(0f, 0f, 0f, 0.9f * alpha);
            for (int dx = -1; dx <= 1; dx += 2) // outline on all four diagonals so it reads on any ground
                for (int dy = -1; dy <= 1; dy += 2)
                    GUI.Label(new Rect(sx + dx * FloaterOutlinePx, sy + dy * FloaterOutlinePx, fw, fh), text, floating);
            GUI.color = new Color(color.r, color.g, color.b, color.a * alpha);
            GUI.Label(new Rect(sx, sy, fw, fh), text, floating);
        }
        floating.fontSize = baseFont;
    }

    void DrawPlayerFrame(float h, float s)
    {
        EnsureMedallionTexture();
        AdventurerClass playerClass = preset ?? AdventurerClass.Warrior;
        string className = DisplayText.Of(playerClass);
        string glyph = ClassGlyph(playerClass);

        float marginX = Mathf.Round(14f * s);
        float medalSize = Mathf.Round(52f * s);
        float nvH = Mathf.Round(15f * s);
        float tagsH = Mathf.Round(18f * s);
        float bottomMargin = Mathf.Round(10f * s);

        var l = Player.Loadout;
        float barW = Mathf.Round(210f * s);
        float plateH = Mathf.Round(17f * s);
        float hpH = Mathf.Round(15f * s);
        float vigH = Mathf.Round(10f * s);
        float resH = Mathf.Round(10f * s);
        float rowGap = Mathf.Round(3f * s);

        bool showSkillVigor = SkillsAvailable && HasSkillResource(Player.Skills, SkillResource.Vigor);
        bool showMana = l.IsMagic || (SkillsAvailable && HasSkillResource(Player.Skills, SkillResource.Mana));
        bool showKi = preset == AdventurerClass.Brawler || (SkillsAvailable && HasSkillResource(Player.Skills, SkillResource.Ki));
        bool showMag = Player.Magazine != null;
        int extraBars = (showSkillVigor ? 1 : 0) + (showMana ? 1 : 0) + (showKi ? 1 : 0) + (showMag ? 1 : 0);
        float barsTotalH = plateH + rowGap + hpH + rowGap + vigH + extraBars * (rowGap + resH);

        float frameTop = h - bottomMargin - tagsH - Mathf.Round(4f * s) - Mathf.Max(medalSize + nvH, barsTotalH);
        var medalRect = new Rect(marginX, frameTop, medalSize, medalSize);
        GUI.color = Color.white;
        GUI.DrawTexture(medalRect, medallionTex);

        // Shadowed class glyph inside the medallion.
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(medalRect.x + 1f, medalRect.y + 1f, medalRect.width, medalRect.height), glyph, medallionStyle);
        GUI.color = UiTheme.AccentColor;
        GUI.Label(medalRect, glyph, medallionStyle);

        // "nv <level>" badge under the medallion.
        var nvRect = new Rect(marginX - Mathf.Round(2f * s), medalRect.yMax - Mathf.Round(2f * s), medalSize + Mathf.Round(4f * s), nvH);
        DrawThemedFrame(nvRect, UiTheme.WindowBgColor, UiTheme.AccentColor, 1);
        GUI.color = UiTheme.TextColor;
        GUI.Label(nvRect, $"{Loc.T("nv", "lv")} {Player.Stats.Level}", pillTextStyle);
        GUI.color = Color.white;

        float barsX = medalRect.xMax + Mathf.Round(10f * s);

        // Slanted name plate: "<adventurer or Jefe del gremio> · <class>"
        var plateRect = new Rect(barsX, frameTop, barW, plateH);
        DrawSlantedPlate(plateRect, $"{BossPlateName ?? Loc.T("Jefe del gremio", "Guildmaster")} · {className}");

        // Health bar (red/yellow/green by shown fraction, ticks, label "<cur>/<max>")
        var hpRect = new Rect(barsX, plateRect.yMax + rowGap, barW, hpH);
        DrawFancyBar(hpRect, "player.hp", Player.Health / Player.MaxHealth, HealthRed, $"{Mathf.Max(0f, Player.Health):0}/{Player.MaxHealth:0}", ticks: true);
        DrawBarrierStrip(hpRect, Player.Barrier, s);

        // Stamina bar (Vigor in code, "resistencia" on screen; label only when not full)
        var vigRect = new Rect(barsX, hpRect.yMax + rowGap, barW, vigH);
        string vigLabel = Player.Vigor.Current < Player.Vigor.Max - 0.5f ? $"{Player.Vigor.Current:0}/{Player.Vigor.Max:0}" : null;
        float vigFrac = Player.Vigor.Max > 0f ? Player.Vigor.Current / Player.Vigor.Max : 0f;
        DrawFancyBar(vigRect, "player.vigor", vigFrac, VigorBarColor, vigLabel, ticks: false, isHealth: false);

        float afterBarsY = vigRect.yMax;
        // SkillVigor bar ("vigor" on screen): only when the skill bar has Vigor-resource skills; coexists with magazine.
        if (showSkillVigor)
        {
            var skillVigRect = new Rect(barsX, afterBarsY + rowGap, barW, resH);
            float skillVigFrac = Player.SkillVigor.Max > 0f ? Player.SkillVigor.Current / Player.SkillVigor.Max : 0f;
            DrawFancyBar(skillVigRect, "player.skillvigor", skillVigFrac, SkillVigorBarColor, $"{Player.SkillVigor.Current:0}/{Player.SkillVigor.Max:0}", ticks: false, isHealth: false);
            afterBarsY = skillVigRect.yMax;
        }
        if (showMana)
        {
            var manaRect = new Rect(barsX, afterBarsY + rowGap, barW, resH);
            float manaFrac = Player.Mana.Max > 0f ? Player.Mana.Current / Player.Mana.Max : 0f;
            DrawFancyBar(manaRect, "player.mana", manaFrac, ManaBarColor, $"{Player.Mana.Current:0}/{Player.Mana.Max:0}", ticks: false, isHealth: false);
            if (l.IsMagic && l.SpellBoost > 0)
            {
                GUI.color = UiTheme.TextColor;
                GUI.Label(new Rect(manaRect.xMax + Mathf.Round(8f * s), manaRect.y - Mathf.Round(3f * s), Mathf.Round(240f * s), Mathf.Round(18f * s)),
                    Loc.T($"Orbe +{l.SpellBoost:0.#} · maná ×{l.RecoveryFactor:0.##}", $"Orb +{l.SpellBoost:0.#} · mana ×{l.RecoveryFactor:0.##}"), UiTheme.WindowSmall);
                GUI.color = Color.white;
            }
            afterBarsY = manaRect.yMax;
        }
        // Ki bar: visible only for a Brawler.
        if (showKi)
        {
            var kiRect = new Rect(barsX, afterBarsY + rowGap, barW, resH);
            DrawFancyBar(kiRect, "player.ki", Player.Ki.Current / Player.Ki.Max, KiBarColor, $"{Player.Ki.Current:0}/{Player.Ki.Max:0}", ticks: false, isHealth: false);
            afterBarsY = kiRect.yMax;
        }
        // Magazine bar for a repeating crossbow: coexists with vigor/mana/ki bars.
        if (Player.Magazine is Magazine mag)
        {
            var magRect = new Rect(barsX, afterBarsY + rowGap, barW, resH);
            string bolts = mag.Reloading ? Loc.T($"Recargando {mag.ReloadLeft:0.0}s", $"Reloading {mag.ReloadLeft:0.0}s") : mag.Size > 1 ? $"{mag.Loaded}/{mag.Size}" : mag.Loaded > 0 ? Loc.T("Cargada", "Loaded") : Loc.T("Sin virote", "No bolt");
            float magFrac = mag.Reloading ? 1f - mag.ReloadLeft / mag.ReloadTime : mag.Loaded / (float)mag.Size;
            DrawFancyBar(magRect, "player.mag", magFrac, MagazineBarColor, bolts, ticks: false, isHealth: false);
            afterBarsY = magRect.yMax;
        }

        // The quiver beside the bars: the count large, what is loaded under it; red when empty.
        if (Player.Quiver is Quiver quiver)
        {
            string count = quiver.Endless ? "∞" : quiver.Count.ToString();
            string loaded = quiver.Empty ? (quiver.Kind == AmmoKind.Arrow ? Loc.T("Sin flechas", "No arrows") : Loc.T("Sin virotes", "No bolts")) : QuickBarHud.Name(QuickStory, quiver.Current);
            float pad = Mathf.Round(6f * s);
            float qx = barsX + barW + Mathf.Round(10f * s);
            float qw = Mathf.Ceil(Mathf.Max(UiTheme.WindowTitle.CalcSize(new GUIContent(count)).x, UiTheme.WindowSmall.CalcSize(new GUIContent(loaded)).x)) + 2 * pad;
            // On its own dark plate, as the status tags: bare text is lost against sand and sky.
            Color plate = UiTheme.WindowBgColor;
            plate.a = Mathf.Max(plate.a, 0.85f);
            DrawThemedFrame(new Rect(qx, hpRect.y - Mathf.Round(6f * s), qw, Mathf.Round(46f * s)), plate, quiver.Empty ? UiTheme.WarningColor : UiTheme.BorderColor, 1);
            GUI.color = quiver.Empty ? UiTheme.WarningColor : UiTheme.AccentColor;
            GUI.Label(new Rect(qx + pad, hpRect.y - Mathf.Round(4f * s), qw, Mathf.Round(22f * s)), count, UiTheme.WindowTitle);
            GUI.color = quiver.Empty ? UiTheme.WarningColor : UiTheme.TextColor;
            GUI.Label(new Rect(qx + pad, hpRect.y + Mathf.Round(18f * s), qw, Mathf.Round(18f * s)), loaded, UiTheme.WindowSmall);
            GUI.color = Color.white;
        }

        // Player statuses, buffs, Sigilo, (corriendo) and (invulnerable) as small framed tags under the frame.
        float tagX = marginX;
        float tagY = Mathf.Max(nvRect.yMax, afterBarsY) + Mathf.Round(4f * s);
        float tagGap = Mathf.Round(4f * s);
        foreach (Status st in AllStatuses)
        {
            if (!Player.Statuses.Has(st)) continue;
            string stacks = st == Status.Poison && Player.Statuses.Stacks(st) > 1 ? $" ×{Player.Statuses.Stacks(st)}" : "";
            string label = $"{DisplayText.Of(st)}{stacks} {Player.Statuses.Remaining(st):0.0}s";
            Color border = StatusBorderColor(st);
            tagX += DrawStatusTag(new Vector2(tagX, tagY), label, border, s) + tagGap;
        }
        foreach (Buff bf in AllBuffs)
        {
            if (!Player.Buffs.Has(bf)) continue;
            string label = $"{DisplayText.Of(bf)} {Player.Buffs.Remaining(bf):0.0}s";
            tagX += DrawStatusTag(new Vector2(tagX, tagY), label, BuffBorderColor, s) + tagGap;
        }
        if (Player.Hidden)
            tagX += DrawStatusTag(new Vector2(tagX, tagY), Loc.T($"Oculto {Player.StealthLeft:0.0}s", $"Hidden {Player.StealthLeft:0.0}s"), BuffBorderColor, s) + tagGap;
        if (Player.Sneaking)
            tagX += DrawStatusTag(new Vector2(tagX, tagY), Loc.T("Sigilo", "Stealth"), BuffBorderColor, s) + tagGap;
        if (Player.Resting)
            tagX += DrawStatusTag(new Vector2(tagX, tagY), Loc.T("Descansando", "Resting"), HealthGreen, s) + tagGap;
        if (Player.InAlert)
            tagX += DrawStatusTag(new Vector2(tagX, tagY), Loc.T("En alerta", "In combat"), UiTheme.WarningColor, s) + tagGap;
        if (Player.Sprinting)
            tagX += DrawStatusTag(new Vector2(tagX, tagY), Loc.T("(corriendo)", "(sprinting)"), UiTheme.BorderColor, s) + tagGap;
        if (Player.GodMode)
            DrawStatusTag(new Vector2(tagX, tagY), Loc.T("(invulnerable)", "(god mode)"), UiTheme.WarningColor, s);
    }

    static bool HasSkillResource(SkillBar bar, SkillResource resource)
    {
        if (bar == null) return false;
        for (int i = 0; i < bar.Slots.Length; i++)
            if (bar.Slots[i].Resource == resource) return true;
        return false;
    }

    static string ClassGlyph(AdventurerClass c) => c switch
    {
        AdventurerClass.Warrior => "G",
        AdventurerClass.Knight => "C",
        AdventurerClass.Brawler => "L",
        AdventurerClass.Thief => "D",
        AdventurerClass.Marksman => "T",
        AdventurerClass.Sorcerer => "H",
        AdventurerClass.Warlock => "B",
        AdventurerClass.Healer => "S",
        _ => "G",
    };

    void DrawSlantedPlate(Rect r, string text)
    {
        Matrix4x4 prevMat = GUI.matrix;
        Color prevCol = GUI.color;
        Vector2 pivot = r.center;
        Matrix4x4 shear = Matrix4x4.identity;
        shear.m01 = BarShear;
        GUI.matrix = prevMat * Matrix4x4.Translate(pivot) * shear * Matrix4x4.Translate(-pivot);

        DrawThemedFrame(r, UiTheme.WindowBgColor, UiTheme.BorderColor, 1);
        float accentW = Mathf.Max(2f, Mathf.Round(3f * UiTheme.Scale));
        GUI.color = UiTheme.AccentColor;
        GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, accentW, r.height - 2f), Texture2D.whiteTexture);

        GUI.matrix = prevMat;
        float padL = accentW + Mathf.Round(6f * UiTheme.Scale);
        GUI.color = new Color(0f, 0f, 0f, 0.75f);
        GUI.Label(new Rect(r.x + padL + 1f, r.y + 1f, r.width - padL - 2f, r.height), text, UiTheme.WindowSmall);
        GUI.color = UiTheme.TextColor;
        GUI.Label(new Rect(r.x + padL, r.y, r.width - padL - 2f, r.height), text, UiTheme.WindowSmall);
        GUI.color = prevCol;
    }

    float DrawStatusTag(Vector2 pos, string text, Color borderColor, float s)
    {
        var content = new GUIContent(text);
        Vector2 size = pillTextStyle.CalcSize(content);
        float w = Mathf.Ceil(size.x) + Mathf.Round(8f * s);
        float h = Mathf.Max(Mathf.Round(16f * s), Mathf.Ceil(size.y) + Mathf.Round(2f * s));
        var r = new Rect(pos.x, pos.y, w, h);
        Color bg = UiTheme.WindowBgColor;
        bg.a = Mathf.Max(bg.a, 0.85f);
        DrawThemedFrame(r, bg, borderColor, 1);
        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), content, pillTextStyle);
        GUI.color = Color.Lerp(borderColor, Color.white, 0.45f);
        GUI.Label(r, content, pillTextStyle);
        GUI.color = prev;
        return w;
    }

    // Skill diamonds at bottom centre: up to 5 rotated squares with key number below, short name above for last key pressed,
    // cost in a corner, top-to-bottom cooldown overlay with seconds left, dimmed when locked (showing unlock level) or unaffordable.
    void SkillSlots(float w, float h)
    {
        if (!SkillsAvailable) return;
        var bar = Player.Skills;
        int count = Mathf.Min(5, bar.Slots.Length);
        if (count == 0) return;

        var k = Keyboard.current;
        if (k != null && !k.altKey.isPressed && Player.InputEnabled) // keys a menu holds cast nothing: no glow
        {
            for (int i = 0; i < count; i++)
            {
                if (k[LoadoutKeys[i]].wasPressedThisFrame)
                {
                    lastSkillKey = i;
                    lastSkillKeyUntil = Time.unscaledTime + 2.2f;
                }
            }
        }

        float s = UiTheme.Scale;
        float side = Mathf.Round(42f * s);
        float step = Mathf.Round(64f * s);
        float cy = h - Mathf.Round(58f * s);
        float totalW = (count - 1) * step;
        float startCx = w * 0.5f - totalW * 0.5f;
        double now = Time.timeAsDouble;

        if (lastSkillKey >= 0 && lastSkillKey < count && Time.unscaledTime < lastSkillKeyUntil)
        {
            string activeName = bar.Unchosen(lastSkillKey) ? "Habilidad por elegir" : DisplayText.Skill(bar.Slots[lastSkillKey]);
            var nameContent = new GUIContent(activeName);
            Vector2 nSize = pillTextStyle.CalcSize(nameContent);
            float nw = Mathf.Ceil(nSize.x) + Mathf.Round(12f * s);
            float nh = Mathf.Round(17f * s);
            var nameRect = new Rect(w * 0.5f - nw * 0.5f, cy - side * 0.72f - nh - Mathf.Round(4f * s), nw, nh);
            DrawThemedFrame(nameRect, UiTheme.WindowBgColor, UiTheme.AccentColor, 1);
            GUI.color = UiTheme.TextColor;
            GUI.Label(nameRect, nameContent, pillTextStyle);
            GUI.color = Color.white;
        }

        for (int i = 0; i < count; i++)
        {
            var recipe = bar.Slots[i];
            bool unlocked = bar.Unlocked(i, Player.Stats.Level);
            float left = bar.CooldownLeft(i, now);
            bool mana = recipe.Resource == SkillResource.Mana;
            bool ki = recipe.Resource == SkillResource.Ki;
            bool canPayLife = SkillRules.CanPayLife(recipe, Player.Health, Player.MaxHealth);
            float cost = recipe.Cost * Player.SkillCostFactorFor(recipe); // what UseSkill will charge
            bool affordable = canPayLife && (ki ? Player.Ki.Current >= cost
                : (mana ? Player.Mana.Current : Player.SkillVigor.Current) >= cost);
            bool ready = unlocked && left <= 0f && affordable;

            float cx = startCx + i * step;
            var sq = new Rect(cx - side * 0.5f, cy - side * 0.5f, side, side);
            Vector2 pivot = new Vector2(cx, cy);
            float dim = (!unlocked || !affordable) ? 0.45f : 1f;

            Matrix4x4 prevMat = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, pivot);

            Color borderCol = (lastSkillKey == i && Time.unscaledTime < lastSkillKeyUntil) ? Color.white : UiTheme.AccentColor;
            borderCol.a *= dim;
            Color bgCol = UiTheme.WindowBgColor;
            bgCol.a = Mathf.Clamp01(bgCol.a * (ready ? 1f : 0.85f));
            DrawThemedFrame(sq, bgCol, borderCol, 2);

            float cooldown = Player.SkillCooldownFor(recipe);
            if (unlocked && left > 0f && cooldown > 0f)
            {
                float cdFrac = Mathf.Clamp01(left / cooldown);
                float inner = side - 4f;
                GUI.color = new Color(0f, 0f, 0f, 0.68f);
                GUI.DrawTexture(new Rect(sq.x + 2f, sq.y + 2f, inner, inner * cdFrac), Texture2D.whiteTexture);
            }
            GUI.matrix = prevMat;

            // Glyph or short abbreviation inside the diamond, unlock level when locked, or cooldown seconds when cooling down.
            string centerText = !unlocked ? (Player.Stats.Level >= bar.SlotLevel(i) ? "?" : $"{bar.SlotLevel(i)}") : left > 0f ? $"{left:0.0}" : ShortSkillGlyph(recipe);
            GUI.color = new Color(0f, 0f, 0f, 0.85f * dim);
            GUI.Label(new Rect(sq.x + 1f, sq.y + 1f, sq.width, sq.height), centerText, pillTextStyle);
            GUI.color = !unlocked
                ? new Color(UiTheme.TextColor.r, UiTheme.TextColor.g, UiTheme.TextColor.b, dim)
                : left > 0f
                    ? UiTheme.WarningColor
                    : new Color(UiTheme.TextColor.r, UiTheme.TextColor.g, UiTheme.TextColor.b, dim);
            GUI.Label(sq, centerText, pillTextStyle);

            // Cost in top-right corner of the diamond (or centred above when it also spends life).
            bool hasLifeCost = recipe.LifeShare > 0f;
            string costText = bar.Unchosen(i) ? "" : hasLifeCost ? $"{cost:0} · {recipe.LifeShare * 100f:0} % vida"
                : ki ? $"{cost:0} ki"
                : $"{cost:0}";
            Color costCol = hasLifeCost ? new Color(1f, 0.55f, 0.55f, dim)
                : ki ? new Color(KiBarColor.r, KiBarColor.g, KiBarColor.b, dim)
                : mana ? new Color(0.55f, 0.78f, 1f, dim)
                : new Color(SkillVigorBarColor.r, SkillVigorBarColor.g, SkillVigorBarColor.b, dim);
            float costW = Mathf.Round((hasLifeCost ? 86f : 44f) * s); // fits "100" and "60 ki" on one line
            var costRect = new Rect(hasLifeCost ? cx - costW * 0.5f : cx + side * 0.22f, cy - side * 0.70f, costW, Mathf.Round(14f * s));
            GUI.color = new Color(0f, 0f, 0f, 0.85f * dim);
            GUI.Label(new Rect(costRect.x + 1f, costRect.y + 1f, costRect.width, costRect.height), costText, pillTextStyle);
            GUI.color = costCol;
            GUI.Label(costRect, costText, pillTextStyle);

            // Key number under each diamond.
            float keyW = Mathf.Round(22f * s), keyH = Mathf.Round(20f * s);
            var keyRect = new Rect(cx - keyW * 0.5f, cy + side * 0.66f, keyW, keyH);
            DrawThemedFrame(keyRect, UiTheme.WindowBgColor, UiTheme.BorderColor, 1);
            GUI.color = new Color(UiTheme.AccentColor.r, UiTheme.AccentColor.g, UiTheme.AccentColor.b, dim);
            GUI.Label(keyRect, (i + 1).ToString(), pillTextStyle);
        }
        GUI.color = Color.white;
    }

    static string ShortSkillGlyph(SkillRecipe r)
    {
        string name = DisplayText.Skill(r);
        if (string.IsNullOrEmpty(name)) return "?";
        int space = name.IndexOf(' ');
        if (space > 0 && space + 1 < name.Length)
            return $"{char.ToUpperInvariant(name[0])}{char.ToUpperInvariant(name[space + 1])}";
        return name.Length >= 2 ? name.Substring(0, 2).ToUpperInvariant() : name.ToUpperInvariant();
    }

    void EnemyBars()
    {
        if (Event.current.type != EventType.Repaint) return; // labels and bars only: nothing to lay out or click
        float s = UiTheme.Scale;
        ArenaEnemy boss = null;
        foreach (var e in Enemies)
        {
            if (!e || !e.Alive) continue;
            if (e.Spec.IsBoss && !e.Spec.IsPrey) { if (!e.Dormant) boss = e; continue; }
            var p = Player.View.WorldToScreenPoint(e.transform.position + Vector3.up * (e.Height + 0.25f));
            if (p.z <= 0 || p.z > 30) continue;
            // A hostile behind rock or unlit in the dark cave shows no name or bar: it would give its position away.
            if (!ShouldShowEnemyBar(e)) continue;
            float sx = p.x, sy = Screen.height - p.y;
            bool isElite = !e.Ally && e.Spec.Elite != EliteKind.None;
            bool hasTrait = !e.Ally && !isElite && e.Spec.Trait != EnemyTrait.None;
            float bw = Mathf.Round((isElite ? 104f : 86f) * s), bh = Mathf.Round((isElite ? 9f : 7f) * s);
            // Name and bar under the top-right HUD would peek out from beneath it: hidden while they overlap.
            if (topRightHudRect.Overlaps(new Rect(sx - Mathf.Round(120f * s), sy - Mathf.Round(40f * s), Mathf.Round(240f * s), Mathf.Round(50f * s)))) continue;
            var barRect = new Rect(sx - bw * 0.5f, sy - bh * 0.5f, bw, bh);
            if (isElite || hasTrait)
            {
                // Subtle WoW-style metallic frame around Elite (gold) or Trait (silver) health bars.
                Color frameCol = isElite ? new Color(1f, 0.80f, 0.20f, 0.95f) : new Color(0.75f, 0.82f, 0.90f, 0.85f);
                float pad = isElite ? 2f : 1f;
                DrawThemedFrame(new Rect(barRect.x - pad, barRect.y - pad, barRect.width + pad * 2f, barRect.height + pad * 2f),
                    new Color(0.06f, 0.06f, 0.08f, 0.85f), frameCol, isElite ? 2 : 1);
            }
            string barLabel = ShowNumbers ? $"{e.Health:0}/{e.MaxHealth:0}" : null;
            DrawFancyBar(barRect, $"enemy.{e.GetHashCode()}", e.Health / e.MaxHealth, HealthRed, barLabel, ticks: false);
            DrawBarrierStrip(barRect, e.Barrier, s);

            string state = StateTag(e);
            string carried = e.Spec.Species == Species.Goblin && e.Spec.Duelist == null ? DisplayText.Carried(e.Spec.Weapon) : "";
            string extra = string.IsNullOrEmpty(carried) ? "" : " " + carried;
            string shown = outingCompanions.TryGetValue(e, out var who) ? who.WorldName : e.Name; // a companion: nothing before shaking hands
            string prefix = isElite ? "★ " : hasTrait ? "◆ " : "";
            string affixLine = "";
            if (isElite && e.Affixes.Length > 0)
            {
                var names = new string[e.Affixes.Length];
                for (int ai = 0; ai < e.Affixes.Length; ai++) names[ai] = EliteAffixRules.Label(e.Affixes[ai], Loc.IsEnglish);
                affixLine = $"\n[{string.Join(" · ", names)}]";
            }
            string nameTag = prefix + shown + extra + affixLine + (state != null ? $"\n{state}" : "");
            float tw = Mathf.Round(240f * s), th = Mathf.Round((affixLine.Length > 0 ? 44f : 30f) * s);
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(sx - tw * 0.5f + 1f, sy - bh * 0.5f - th - 1f, tw, th), nameTag, tagStyle);
            GUI.color = isElite ? new Color(1f, 0.85f, 0.28f) : hasTrait ? new Color(0.95f, 0.90f, 0.72f) : UiTheme.TextColor;
            GUI.Label(new Rect(sx - tw * 0.5f, sy - bh * 0.5f - th - 2f, tw, th), nameTag, tagStyle);
            if (e.Statuses.Any)
            {
                float eTagX = sx - bw * 0.5f;
                float eTagY = sy + bh * 0.5f + Mathf.Round(2f * s);
                float eGap = Mathf.Round(3f * s);
                foreach (Status st in AllStatuses)
                {
                    if (!e.Statuses.Has(st)) continue;
                    string stacks = st == Status.Poison && e.Statuses.Stacks(st) > 1 ? $" ×{e.Statuses.Stacks(st)}" : "";
                    string label = $"{DisplayText.Of(st)}{stacks} {e.Statuses.Remaining(st):0.0}s";
                    eTagX += DrawStatusTag(new Vector2(eTagX, eTagY), label, StatusBorderColor(st), s) + eGap;
                }
            }
            GUI.color = Color.white;
        }
        if (boss)
        {
            float w = Screen.width;
            float barW = Mathf.Round(380f * s), barH = Mathf.Round(14f * s);
            float topY = Mathf.Round(10f * s);
            float titleH = Mathf.Round(20f * s);

            // Boss name in WarningColor bold + small red tag "JEFE" (with level if Duelist is present).
            string bossTagText = boss.Spec.Duelist != null ? $"JEFE · nv {boss.Spec.Duelist.Stats.Level}" : "JEFE";
            var nameContent = new GUIContent(boss.Name);
            var tagContent = new GUIContent(bossTagText);
            Vector2 nameSize = bossNameStyle.CalcSize(nameContent);
            Vector2 tagSize = pillTextStyle.CalcSize(tagContent);
            float tagW = Mathf.Ceil(tagSize.x) + Mathf.Round(10f * s);
            float tagH = Mathf.Round(16f * s);
            float gap = Mathf.Round(6f * s);
            float rowW = Mathf.Ceil(nameSize.x) + gap + tagW;
            float rowX = w * 0.5f - rowW * 0.5f;

            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(rowX + 1f, topY + 1f, Mathf.Ceil(nameSize.x) + 4f, titleH), nameContent, bossNameStyle);
            GUI.color = UiTheme.WarningColor;
            GUI.Label(new Rect(rowX, topY, Mathf.Ceil(nameSize.x) + 4f, titleH), nameContent, bossNameStyle);
            GUI.color = Color.white;

            var jefeRect = new Rect(rowX + Mathf.Ceil(nameSize.x) + gap, topY + (titleH - tagH) * 0.5f, tagW, tagH);
            DrawThemedFrame(jefeRect, new Color(0.45f, 0.08f, 0.08f, 0.92f), DebuffBorderColor, 1);
            GUI.color = Color.white;
            GUI.Label(jefeRect, tagContent, pillTextStyle);

            string bossLabel = ShowNumbers ? $"{Mathf.Max(0f, boss.Health):0}/{boss.MaxHealth:0}" : null;
            var barRect = new Rect(w * 0.5f - barW * 0.5f, topY + titleH + Mathf.Round(3f * s), barW, barH);
            DrawFancyBar(barRect, $"boss.{boss.GetHashCode()}", boss.Health / boss.MaxHealth, HealthRed, bossLabel, ticks: true);
            DrawBarrierStrip(barRect, boss.Barrier, s);

            // Phase threshold ticks at 65% and 30%.
            GUI.color = new Color(1f, 0.92f, 0.45f, 0.9f);
            float t2 = barRect.x + barRect.width * BossPhaseTuning.Phase2HealthShare;
            float t3 = barRect.x + barRect.width * BossPhaseTuning.Phase3HealthShare;
            GUI.DrawTexture(new Rect(t2 - 1f, barRect.y - 1f, 2f, barRect.height + 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(t3 - 1f, barRect.y - 1f, 2f, barRect.height + 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            string phaseText = BossPhaseState.Subtitle(boss.BossPhase.Current, Loc.IsEnglish);
            if (!string.IsNullOrEmpty(phaseText))
            {
                var pStyle = new GUIStyle(UiTheme.WindowSmall) { fontSize = Mathf.RoundToInt(10f * s), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                GUI.color = boss.BossPhase.Current == BossPhase.Phase3Desperation ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.82f, 0.25f);
                GUI.Label(new Rect(barRect.x, barRect.yMax + Mathf.Round(2f * s), barRect.width, Mathf.Round(15f * s)), phaseText, pStyle);
                GUI.color = Color.white;
            }

            // Boss statuses, buffs, and StateTag under the boss bar.
            float bTagX = barRect.x;
            float bTagY = barRect.yMax + Mathf.Round(4f * s);
            float bGap = Mathf.Round(4f * s);
            foreach (Status st in AllStatuses)
            {
                if (!boss.Statuses.Has(st)) continue;
                string stacks = st == Status.Poison && boss.Statuses.Stacks(st) > 1 ? $" ×{boss.Statuses.Stacks(st)}" : "";
                string label = $"{DisplayText.Of(st)}{stacks} {boss.Statuses.Remaining(st):0.0}s";
                Color border = StatusBorderColor(st);
                bTagX += DrawStatusTag(new Vector2(bTagX, bTagY), label, border, s) + bGap;
            }
            foreach (Buff bf in AllBuffs)
            {
                if (!boss.Buffs.Has(bf)) continue;
                string label = $"{DisplayText.Of(bf)} {boss.Buffs.Remaining(bf):0.0}s";
                bTagX += DrawStatusTag(new Vector2(bTagX, bTagY), label, BuffBorderColor, s) + bGap;
            }
            if (StateTag(boss) is string bState)
                DrawStatusTag(new Vector2(bTagX, bTagY), bState, UiTheme.WarningColor, s);
        }
    }

    public bool ShouldShowEnemyBar(ArenaEnemy e)
    {
        if (!e || !e.Alive) return false;
        if (Cave == null || e.Ally) return true;
        if (!HasClearSight(Player.transform.position, e.transform.position)) return false;
        if (CaveFullyLitForTest || (InForestOuting && !ForestIsNight)) return true;
        return IsLitByTorchOrCampfire(e.transform.position);
    }

    // Debug (with O): what the nearest enemy last read, its Pericia and its vigor, to watch the AI think.
    // e.g. "Goblin con dagas · lee: básicos sin parar → guardia · pericia 8 · vigor 12/60 agotado".
    string MindLine()
    {
        ArenaEnemy nearest = null;
        float best = float.MaxValue;
        foreach (var e in Enemies)
        {
            if (!e || !e.Alive || e.Ally || (e.Spec.IsPrey && !e.IsHostilePrey) || e.Mind == null) continue;
            float d = (e.transform.position - Player.transform.position).sqrMagnitude;
            if (d < best) { best = d; nearest = e; }
        }
        if (!nearest) return null;
        var m = nearest.Mind;
        string read = m.LastRead == Habit.Feint && !m.LastCorrect ? Loc.T("mordió la finta", "took the bait")
            : $"{Loc.T("lee:", "reads:")} {DisplayText.Of(m.LastRead)}" + (m.LastRead != Habit.None && !m.LastCorrect ? Loc.T(" (falla)", " (miss)") : "");
        return $"{nearest.Name} · {read}"
            + (m.LastResponse != EnemyResponse.None ? $" → {DisplayText.Of(m.LastResponse)}" : "") + $" · {Loc.T("pericia", "skill")} {m.Pericia}"
            + $" · {Loc.T("resistencia", "stamina")} {nearest.Vigor.Current:0}/{nearest.Vigor.Max:0}" + (m.Mood == VigorMood.Spent ? Loc.T(" agotado", " spent") : m.Mood == VigorMood.Rest ? Loc.T(" recupera", " recovering") : "")
            + $" · {nearest.Spec.Weight:0} kg";
    }

    static Color StatusBorderColor(Status st) => st switch
    {
        Status.Poison => PoisonBorderColor,
        Status.Slow => SlowBorderColor,
        Status.Curse => CurseBorderColor,
        _ => DebuffBorderColor,
    };

    static string StateTag(ArenaEnemy e) => e.State switch
    {
        EnemyState.Block => Loc.T("GUARDIA", "GUARD"),
        EnemyState.ParryStance => Loc.T("¡PARRY!", "PARRY!"),
        EnemyState.Stagger => Loc.T("ATURDIDO", "STAGGERED"),
        EnemyState.Flee => Loc.T("HUYE", "FLEEING"),
        EnemyState.Dodge => Loc.T("ESQUIVA", "DODGE"),
        EnemyState.Airborne => Loc.T("DESPEDIDO", "LAUNCHED"),
        EnemyState.Down => Loc.T("DERRIBADO", "DOWNED"),
        _ => null,
    };

    void PartyHud()
    {
        float s = UiTheme.Scale;
        float x = Mathf.Round(16f * s);
        float y = Mathf.Round(60f * s);
        float nameW = Mathf.Round(135f * s);
        float barW = Mathf.Round(105f * s);
        float barH = Mathf.Round(12f * s);
        float rowH = Mathf.Round(20f * s);
        foreach (var e in Party)
        {
            if (!e) continue;
            string label = e.Name + (!e.Alive ? Loc.T(" (caído)", " (downed)") : "");
            GUI.color = UiTheme.TextColor;
            GUI.Label(new Rect(x, y, nameW, rowH), label, UiTheme.WindowSmall);
            GUI.color = Color.white;
            DrawFancyBar(new Rect(x + nameW + Mathf.Round(4f * s), y + Mathf.Round(3f * s), barW, barH),
                $"party.{e.GetHashCode()}", e.Health / e.MaxHealth, HealthGreen, $"{Mathf.Max(0, e.Health):0}/{e.MaxHealth:0}", ticks: false);
            DrawBarrierStrip(new Rect(x + nameW + Mathf.Round(4f * s), y + Mathf.Round(3f * s), barW, barH), e.Barrier, s);
            y += rowH;
        }
    }

    static Color HealthColorFor(float shownFraction)
    {
        if (shownFraction > HealthGreenAbove) return HealthGreen;
        if (shownFraction >= HealthYellowAbove) return HealthYellow;
        return HealthRed;
    }

    // A fighter's barrier (Core/Barrier): a thin strip just over its health bar, as full as the barrier is.
    const float BarrierStripHeight = 3f; // pixels at interface scale 1
    void DrawBarrierStrip(Rect healthBar, Barrier barrier, float scale)
    {
        if (barrier == null || !barrier.Active) return;
        float t = Mathf.Max(2f, Mathf.Round(BarrierStripHeight * scale));
        var strip = new Rect(healthBar.x, healthBar.y - t - 1f, healthBar.width, t);
        var prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(strip, Texture2D.whiteTexture);
        GUI.color = CombatFx.PureTint;
        GUI.DrawTexture(new Rect(strip.x, strip.y, strip.width * barrier.Share, t), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    void DrawFancyBar(Rect r, string id, float fraction, Color fill, string label, bool ticks, bool isHealth = true)
    {
        float target = Mathf.Clamp01(fraction);
        if (!shownBars.TryGetValue(id, out float shown))
        {
            shown = target;
        }
        else if (Event.current.type == EventType.Repaint)
        {
            float speed = Mathf.Max(MinDrainSpeed, Mathf.Abs(target - shown) * DrainGapFactor);
            shown = Mathf.MoveTowards(shown, target, speed * Time.unscaledDeltaTime);
        }
        shownBars[id] = shown;

        Color barColor = isHealth ? HealthColorFor(shown) : fill;
        Matrix4x4 prevMat = GUI.matrix;
        Color prevCol = GUI.color;

        Vector2 pivot = r.center;
        Matrix4x4 shear = Matrix4x4.identity;
        shear.m01 = BarShear;
        GUI.matrix = prevMat * Matrix4x4.Translate(pivot) * shear * Matrix4x4.Translate(-pivot);

        // Dark track (black alpha 0.6) with a 1 px BorderColor frame.
        DrawThemedFrame(r, new Color(0f, 0f, 0f, 0.6f), UiTheme.BorderColor, 1);

        // Fill + highlight strip on the top third (white alpha 0.25).
        float innerW = Mathf.Max(0f, (r.width - 2f) * shown);
        float innerH = Mathf.Max(0f, r.height - 2f);
        if (innerW > 0.5f && innerH > 0.5f)
        {
            GUI.color = barColor;
            GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, innerW, innerH), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, 0.25f);
            GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, innerW, Mathf.Max(1f, innerH / 3f)), Texture2D.whiteTexture);
        }

        // Optional tick marks every 10 % (black alpha 0.4, 1 px).
        if (ticks && r.width > 20f)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.4f);
            for (int i = 1; i < 10; i++)
            {
                float tx = r.x + 1f + (r.width - 2f) * (i * 0.1f);
                GUI.DrawTexture(new Rect(tx, r.y + 1f, 1f, innerH), Texture2D.whiteTexture);
            }
        }

        GUI.matrix = prevMat;

        // Right-aligned label inside with a 1 px dark shadow.
        if (!string.IsNullOrEmpty(label))
        {
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), label, barLabelStyle);
            GUI.color = UiTheme.TextColor;
            GUI.Label(r, label, barLabelStyle);
        }

        GUI.color = prevCol;
    }

    // Legacy wrapper for ArenaBootstrap.Duel.cs.
    void Bar(Rect r, float fraction, Color c, string label) =>
        DrawFancyBar(r, $"duel.{r.x:0}.{r.y:0}", fraction, c, label, ticks: true);

    void DrawCastBar(float w, float h, float s)
    {
        var cast = Player.Cast;
        if (cast == null || !cast.Preparing)
        {
            shownBars.Remove(CastBarId);
            return;
        }
        float total = cast.FirstHit > 0f ? cast.FirstHit : cast.Recipe.Prep;
        float fraction = total > 0f ? Mathf.Clamp01(cast.Time / total) : 1f;
        float remaining = Mathf.Max(0f, total - cast.Time);

        float labelW = Mathf.Round(CastLabelWidth * s);
        float labelH = Mathf.Round(CastLabelHeight * s);
        float barW = Mathf.Round(CastBarWidth * s);
        float barH = Mathf.Round(CastBarHeight * s);
        float labelY = h * 0.5f + Mathf.Round(CastBarOffsetY * s);
        float barY = labelY + labelH + Mathf.Round(CastLabelGap * s);

        string title = Loc.T($"Casteando… {DisplayText.Skill(cast.Recipe)}", $"Casting… {DisplayText.Skill(cast.Recipe)}");
        var labelRect = new Rect(w * 0.5f - labelW * 0.5f, labelY, labelW, labelH);
        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(labelRect.x + 1f, labelRect.y + 1f, labelRect.width, labelRect.height), title, centred);
        GUI.color = UiTheme.TextColor;
        GUI.Label(labelRect, title, centred);
        GUI.color = prev;

        // Track real-time cast progress directly without health-bar drain lag on fast spells.
        shownBars[CastBarId] = fraction;
        var barRect = new Rect(w * 0.5f - barW * 0.5f, barY, barW, barH);
        DrawFancyBar(barRect, CastBarId, fraction, ManaBarColor, $"{remaining:0.0} s", ticks: false, isHealth: false);
    }

    void DrawMineBar(float w, float h, float s)
    {
        if (!IsMining)
        {
            shownBars.Remove(MineBarId);
            return;
        }
        float fraction = MineProgress;
        float remaining = MineRemainingSeconds;

        float labelW = Mathf.Round(CastLabelWidth * s);
        float labelH = Mathf.Round(CastLabelHeight * s);
        float barW = Mathf.Round(CastBarWidth * s);
        float barH = Mathf.Round(CastBarHeight * s);
        float labelY = h * 0.5f + Mathf.Round(CastBarOffsetY * s);
        float barY = labelY + labelH + Mathf.Round(CastLabelGap * s);

        string title = Loc.T($"Minando… {VeinOreDisplayName(MiningOre ?? CaveOre.None)}", $"Mining… {VeinOreDisplayName(MiningOre ?? CaveOre.None)}");
        var labelRect = new Rect(w * 0.5f - labelW * 0.5f, labelY, labelW, labelH);
        Color prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(labelRect.x + 1f, labelRect.y + 1f, labelRect.width, labelRect.height), title, centred);
        GUI.color = UiTheme.TextColor;
        GUI.Label(labelRect, title, centred);
        GUI.color = prev;

        shownBars[MineBarId] = fraction;
        var barRect = new Rect(w * 0.5f - barW * 0.5f, barY, barW, barH);
        DrawFancyBar(barRect, MineBarId, fraction, MineBarColor, $"{remaining:0.0} s", ticks: false, isHealth: false);
    }

    static void DrawThemedFrame(Rect r, Color fill, Color border, int borderPx)
    {
        Color prev = GUI.color;
        GUI.color = fill;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = border;
        float b = borderPx;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, b), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.yMax - b, r.width, b), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.y + b, b, Mathf.Max(0f, r.height - b * 2f)), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.xMax - b, r.y + b, b, Mathf.Max(0f, r.height - b * 2f)), Texture2D.whiteTexture);
        GUI.color = prev;
    }

    void AwarenessIndicator(float w, float h)
    {
        var awareness = HighestPlayerPerception;
        if (awareness == Awareness.Calm) return;
        EnsureEyeTextures();
        float s = UiTheme.Scale;
        bool alert = awareness == Awareness.Alert;
        var tex = alert ? eyeOpenTex : eyeHalfTex;
        string text = alert ? Loc.T("Te vieron", "Spotted") : Loc.T("Sospechan", "Suspicious");
        GUI.color = alert ? new Color(1f, 0.35f, 0.3f) : new Color(1f, 0.85f, 0.35f);
        float cy = h / 2 - Mathf.Round(64f * s);
        float ew = Mathf.Round(32f * s), eh = Mathf.Round(18f * s);
        float lw = Mathf.Round(140f * s), lh = Mathf.Round(22f * s);
        GUI.DrawTexture(new Rect(w / 2 - ew * 0.5f, cy, ew, eh), tex);
        GUI.Label(new Rect(w / 2 - lw * 0.5f, cy + eh, lw, lh), text, centred);
        GUI.color = Color.white;
    }

    void EnsureMedallionTexture()
    {
        Color32 fill = UiTheme.WindowBgColor;
        Color32 ring = UiTheme.AccentColor;
        if (medallionTex && fill.Equals(medallionFillCached) && ring.Equals(medallionRingCached)) return;
        if (medallionTex) Destroy(medallionTex);
        medallionFillCached = fill;
        medallionRingCached = ring;
        medallionTex = BuildMedallionTexture(UiTheme.WindowBgColor, UiTheme.AccentColor);
    }

    static Texture2D BuildMedallionTexture(Color fill, Color ring)
    {
        const int Size = 64;
        const float OuterR = 31f;
        const float InnerR = 28f; // 3 px ring
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float c = (Size - 1) * 0.5f;
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color innerFill = fill;
        innerFill.a = Mathf.Max(fill.a, 0.88f);
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                float dx = x - c, dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                Color col;
                if (d > OuterR + 0.5f) col = clear;
                else if (d >= InnerR)
                {
                    float edgeAlpha = Mathf.Clamp01(OuterR + 0.5f - d);
                    col = new Color(ring.r, ring.g, ring.b, ring.a * edgeAlpha);
                }
                else col = innerFill;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        return tex;
    }

    void EnsureVignetteTexture()
    {
        if (vignetteTex) return;
        const int Size = 64;
        vignetteTex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        float half = (Size - 1) * 0.5f;
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                float nx = Mathf.Abs(x - half) / half;
                float ny = Mathf.Abs(y - half) / half;
                float edge = Mathf.Max(nx, ny);
                float radial = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) / 1.25f);
                float t = Mathf.Clamp01((Mathf.Max(edge, radial) - 0.45f) / 0.55f);
                vignetteTex.SetPixel(x, y, new Color(1f, 1f, 1f, t * t));
            }
        }
        vignetteTex.Apply();
    }

    void EnsureEyeTextures()
    {
        if (eyeHalfTex && eyeOpenTex) return;
        eyeHalfTex = BuildEyeTexture(halfOpen: true);
        eyeOpenTex = BuildEyeTexture(halfOpen: false);
    }

    static Texture2D BuildEyeTexture(bool halfOpen)
    {
        const int W = 32, H = 18;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var clear = new Color(0, 0, 0, 0);
        float cx = (W - 1) * 0.5f, cy = (H - 1) * 0.5f;
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float nx = (x - cx) / (W * 0.48f);
                float ny = (y - cy) / (H * 0.45f);
                // Almond eye boundary: |ny| <= 1 - nx^2.
                float lid = Mathf.Max(0f, 1f - nx * nx);
                Color c = clear;
                if (Mathf.Abs(ny) <= lid)
                {
                    if (halfOpen && ny > lid * 0.1f)
                    {
                        c = new Color(1f, 1f, 1f, 0.35f); // half-lowered upper lid
                    }
                    else
                    {
                        float pupilDist = Mathf.Sqrt(nx * nx * 2.2f + ny * ny);
                        c = pupilDist < 0.32f ? new Color(0.1f, 0.1f, 0.1f, 0.95f) : Color.white;
                    }
                }
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    void OnDestroy()
    {
        GameSettings.SetMenuFrameCap(false);
        MainThreadWatchdog.Mark("old arena torn down");
        if (!SceneSwitch.Loading) MainThreadWatchdog.Disarm(); // a test teardown or leaving play: nothing beats any more
        if (eyeHalfTex) Destroy(eyeHalfTex);
        if (eyeOpenTex) Destroy(eyeOpenTex);
        if (medallionTex) Destroy(medallionTex);
        if (vignetteTex) Destroy(vignetteTex);
    }
}
