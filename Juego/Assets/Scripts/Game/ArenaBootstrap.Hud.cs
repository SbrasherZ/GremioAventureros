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
    static readonly Color HealthGreen = new Color(0.37f, 0.86f, 0.55f);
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
    readonly List<(Vector3 at, string text, Color color, float born, int line)> floaters = new List<(Vector3, string, Color, float, int)>();
    readonly Dictionary<string, float> shownBars = new Dictionary<string, float>();
    string banner;
    float bannerUntil, hurtUntil, hurtStrength;
    int lastSkillKey = -1;
    float lastSkillKeyUntil;
    int stylesFontSize = -1;
    GUIStyle small, centred, big, floating;
    Texture2D eyeHalfTex, eyeOpenTex, vignetteTex;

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
        if (showNumber) floaters.Add((PlayerFloaterSpot, $"-{amount:0.#}", new Color(1f, 0.35f, 0.3f), Time.unscaledTime, 0));
    }

    public void DotFloater(float amount, Status kind) =>
        floaters.Add((PlayerFloaterSpot, $"-{amount:0.#}", kind == Status.Burn ? BurnFloaterColor : StatusBorderColor(kind), Time.unscaledTime, 0));

    Vector3 PlayerFloaterSpot => Player.transform.position + Player.Forward * 1.2f + Vector3.up * 0.4f;

    public void Healed(ArenaEnemy target, float amount)
    {
        if (amount <= 0f) return;
        Fx.HealMotes(target ? target.transform.position : Player.transform.position);
        string text = $"+{amount:0.#}";
        if (target) Floating(target, text, HealthGreen);
        else Floating(Player.transform.position + Player.Forward * 1.2f + Vector3.up * 0.4f, text, HealthGreen);
    }

    public void Floating(ArenaEnemy e, string text, Color c) => floaters.Add((e.Center + Vector3.up * (e.Height * 0.6f), text, c, Time.unscaledTime, SaidNow(e)));

    // How many texts were born over it in this same frame: the next one goes a line above, not on top.
    int SaidNow(ArenaEnemy e, string only = null)
    {
        int n = 0;
        var at = e.Center + Vector3.up * (e.Height * 0.6f);
        foreach (var f in floaters)
            if (f.born == Time.unscaledTime && (f.at - at).sqrMagnitude < 0.01f && (only == null || f.text == only)) n++;
        return n;
    }

    public void Floating(Vector3 at, string text, Color c) => floaters.Add((at, text, c, Time.unscaledTime, 0));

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
        floaters.Add((e.Center + Vector3.up * (e.Height * 0.5f) + jitter, numText, numColor, Time.unscaledTime, 0));
        if (b.Crit && Fx) Fx.HitStop(0.045f);
        if (w.GuardBroken)
        {
            if (SaidNow(e, Loc.T("¡guardia rota!", "guard broken!")) == 0) Floating(e, Loc.T("¡GUARDIA ROTA!", "GUARD BROKEN!"), new Color(0.35f, 0.9f, 1f));
            if (Fx) Fx.HitStop(0.055f);
        }
        else if (behind && !w.Deflected && SaidNow(e, Loc.T("¡por la espalda!", "from behind!")) == 0) // an ambush has said it already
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
        floating = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(18f * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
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
            topRightBottom = DrawTopRightLine($"{ActiveOuting.Mission.Name} · {place} · {Loc.T("quedan", "left")} {alive}", w, s);
            topRightBottom = DrawTopRightLine(HaulLine(weaponsText), w, s, topRightBottom);

            var near = CanExplore ? NearestCaveProp() : null;
            if (CanExplore && LivingNodePrompt() is string nodePrompt) DrawInteractPrompt(w, h, s, nodePrompt);
            else if (near != null)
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
            else if (CanExplore && NearestClosedSecretDoor() >= 0)
            {
                string prompt = secretHoldTime > 0
                    ? Loc.T($"Mantén E para abrir el pasaje ({secretHoldTime:0.0}/{CaveTuningGame.SecretOpenSeconds:0.0} s)", $"Hold E to open the passage ({secretHoldTime:0.0}/{CaveTuningGame.SecretOpenSeconds:0.0} s)")
                    : Loc.T("Mantén E para examinar la roca", "Hold E to examine the rock");
                DrawInteractPrompt(w, h, s, prompt);
            }
            else if (CanExplore && NearestDroppedTorch() >= 0)
            {
                DrawInteractPrompt(w, h, s, PickUpTorchPrompt);
            }
            else if (CanExplore && !IsMining && NearestMineableVeinCell() is CaveVeinCellEntry veinCell)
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
            topRightBottom = DrawTopRightLine($"{ActiveOuting.Mission.Name} · {Loc.T("Sala", "Room")} {OutingRoomIndex + 1} {Loc.T("de", "of")} {OutingRoomCount} ({roomKind}){leftText}", w, s);
            topRightBottom = DrawTopRightLine(HaulLine(weaponsText), w, s, topRightBottom);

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
        else if (!InSiege)
        {
            string waveLine = $"{DisplayText.WaveName((int)Wave, WaveNames[(int)Wave])}" + (Wave == WaveKind.Mixed ? $" ({Loc.T("semilla", "seed")} {WaveSeed})" : "")
                + $" · {Loc.T("quedan", "left")} {alive} · {Loc.T("exp de la oleada", "wave xp")} +{WaveXp} · {Loc.T("total", "total")} {TotalXp} · {Loc.T("caídas", "downs")} {Deaths}";
            topRightBottom = DrawTopRightLine(waveLine, w, s);
        }

        if (Duelists == null && ActiveOuting != null) DrawDownedPrompt(w, h, s);

        if (ShowNumbers && MindLine() is string mind)
        {
            GUI.color = UiTheme.TextColor;
            GUI.Label(new Rect(Mathf.Round(16f * s), Mathf.Round(36f * s), Mathf.Round(680f * s), Mathf.Round(22f * s)), mind, small);
            GUI.color = Color.white;
        }
        if (Party.Length > 0 && !BuildPanelOpen) PartyHud();
        if (banner != null && Time.unscaledTime < bannerUntil) DrawBanner(w, h, s);

        topRightBottom = DrawControlsAndHints(w, h, s, topRightBottom);
        topRightBottom = DrawLootFeed(w, s, topRightBottom);
        DrawStyleComboHud(w, h, s, topRightBottom);
        DrawWeaponActivePill(w, h, s);
        DrawArenaSurvivalBars(w, h, s);
        DrawDungeonExitBanner(w, h, s);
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

    string HaulLine(string weaponsText) =>
        $"{Loc.T("Botín", "Loot")}: {Currency.Format(OutingHaul.Copper)} · {OutingHaul.TotalResourceUnits} {Loc.T("recursos", "resources")}{weaponsText}";

    // One line below the E prompt's place, so both can show at the campfire. What is being eaten or drunk shows there too.
    void DrawDownedPrompt(float w, float h, float s)
    {
        if (CanExplore && Player && !Player.Consumable.Active && DownedPrompt() is string prompt)
            DrawInteractPrompt(w, h + Mathf.Round(76f * s), s, prompt); // the line is centred: half of this
    }

    static string PickUpTorchPrompt => Loc.T("Pulsa E para recoger la antorcha", "Press E to pick up the torch");

    void DrawInteractPrompt(float w, float h, float s, string prompt) => HudKit.Prompt(w * 0.5f, h * 0.5f + Mathf.Round(36f * s), prompt);

    // The first line is the goal, in gold; the ones under it are smaller.
    float DrawTopRightLine(string text, float w, float s, float? topY = null)
    {
        float size = topY == null ? 15f : 13.5f, pad = HudKit.Px(16f), margin = HudKit.Px(14f);
        float boxW = Mathf.Min(w * 0.42f, HudKit.Measure(text, size).x + pad * 2f + 2f);
        float boxH = Mathf.Max(HudKit.Px(topY == null ? 32f : 26f), HudKit.Height(text, size, boxW - pad * 2f) + HudKit.Px(6f));
        var r = new Rect(w - boxW - margin - HudKit.Px(4f), (topY ?? margin) + (topY == null ? 0f : HudKit.Px(3f)), boxW, boxH);
        HudKit.Glass(r, topY == null ? HudKit.Gold : HudKit.Light, topY == null ? 1f : 0.85f);
        HudKit.Text(new Rect(r.x + pad, r.y, r.width - pad * 2f, r.height - 2f), text, size, topY == null ? HudKit.White : HudKit.Dim, wrap: true);
        return r.yMax;
    }

    // Returns where its last card ends.
    float DrawLootFeed(float w, float s, float topRightBottom)
    {
        if (lootFeed.Count == 0) return topRightBottom;
        float now = Time.unscaledTime;
        float totalLife = LootFeedHoldSeconds + LootFeedFadeSeconds;
        for (int i = lootFeed.Count - 1; i >= 0; i--)
            if (now - lootFeed[i].CreatedAt >= totalLife)
                lootFeed.RemoveAt(i);
        if (lootFeed.Count == 0) return topRightBottom;

        float margin = Mathf.Round(12f * s);
        float cardW = Mathf.Round(290f * s);
        float cardH = Mathf.Round(42f * s);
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

            float tx = x + HudKit.Px(16f), tw = cardW - HudKit.Px(28f);
            float line = cardH * 0.5f, bodyH = Mathf.Max(line, HudKit.Height(e.Body, 14.5f, tw)); // a long list takes as many lines as it needs
            var rect = new Rect(x, y, cardW, cardH + bodyH - line);
            HudKit.Glass(rect, e.Empty ? HudKit.Dim : HudKit.Gold, alpha);
            Color head = e.Empty ? HudKit.Dim : HudKit.Pale;
            HudKit.Text(new Rect(tx, rect.y + HudKit.Px(2f), tw, cardH * 0.45f), e.Header, 12.5f, new Color(head.r, head.g, head.b, alpha));
            HudKit.Text(new Rect(tx, rect.y + cardH * 0.44f, tw, bodyH), e.Body, 14.5f, new Color(1f, 1f, 1f, alpha), wrap: true);
            y += rect.height + gap;
        }
        GUI.contentColor = prevContent;
        GUI.color = prev;
        return y - gap;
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
        float panelW = HudKit.Px(170f), panelH = HudKit.Px(76f);
        float y = Mathf.Max(h * 0.28f, topRightBottom + HudKit.Px(12f));
        var rect = new Rect(w - panelW - HudKit.Px(22f), y, panelW, panelH);
        HudKit.Glass(rect, accent, 0.85f);
        float right = rect.xMax - HudKit.Px(12f);
        if (!string.IsNullOrEmpty(rankLabel))
            HudKit.Text(new Rect(rect.x + HudKit.Px(16f), rect.y, HudKit.Px(80f), HudKit.Px(46f)), rankLabel, 34f, accent, big: true, outline: true);
        HudKit.Text(new Rect(right - HudKit.Px(110f), rect.y + HudKit.Px(4f), HudKit.Px(110f), HudKit.Px(22f)), $"{combo.Count} HIT", 17f, HudKit.White, big: true, anchor: TextAnchor.MiddleRight);
        string title = CombatComboState.RankTitle(rank, Loc.IsEnglish);
        if (!string.IsNullOrEmpty(title))
            HudKit.Text(new Rect(right - HudKit.Px(110f), rect.y + HudKit.Px(25f), HudKit.Px(110f), HudKit.Px(18f)), title, 12.5f, accent, anchor: TextAnchor.MiddleRight);
        HudKit.Bar(new Rect(rect.x + HudKit.Px(12f), rect.y + HudKit.Px(47f), panelW - HudKit.Px(26f), HudKit.Px(7f)), combo.DecayShare, accent);
        string bonus = Loc.T($"+{combo.CritBonus * 100f:0}% crít · +{(combo.XpMultiplier - 1f) * 100f:0}% exp", $"+{combo.CritBonus * 100f:0}% crit · +{(combo.XpMultiplier - 1f) * 100f:0}% XP");
        HudKit.Text(new Rect(rect.x, rect.y + HudKit.Px(56f), panelW, HudKit.Px(17f)), bonus, 12f, HudKit.Dim, anchor: TextAnchor.MiddleCenter);
    }

    void DrawWeaponActivePill(float w, float h, float s)
    {
        if (!Player) return;
        var spec = WeaponActiveRules.ForWeapon(Player.WeaponWithActive);
        if (spec == null) return;
        var state = Player.WeaponActive;
        if (state.Ready)
        {
            HudKit.Action(w * 0.5f, h - HudKit.Px(128f), "G", WeaponActiveRules.Callout(spec.Value.Index, Loc.IsEnglish).Trim('!', '¡'), HudKit.Gold);
            return;
        }
        float bw = HudKit.Px(110f), y = h - HudKit.Px(106f);
        HudKit.Bar(new Rect((w - bw) * 0.5f, y, bw, HudKit.Px(7f)), state.Share, HudKit.Gold);
        HudKit.Text(new Rect((w - bw) * 0.5f, y - HudKit.Px(18f), bw, HudKit.Px(17f)), $"G · {state.CooldownLeft:0} s", 12.5f, HudKit.Dim, anchor: TextAnchor.MiddleCenter, outline: true);
    }

    void DrawArenaSurvivalBars(float w, float h, float s)
    {
        if (!Player || BossGuild == null) return;
        var bar = QuickBarHud.Bounds(true);
        GuildBootstrap.DrawNeedDials(Player.CurrentSurvival(), bar.xMax + HudKit.Px(120f), bar.yMax, dishAbove: true);
    }

    void DrawDungeonExitBanner(float w, float h, float s)
    {
        if (!CoreRecoveredReadyToExit || ActiveOuting == null) return;
        HudKit.Action(w * 0.5f, 56f * s, "L", Loc.T(
            "¡Mazmorra completada! Salir (puedes seguir saqueando cofres)",
            "Dungeon cleared! Leave (you can keep looting chests)"), HudKit.Gold);
    }

    void DrawBanner(float w, float h, float s)
    {
        float boxW = Mathf.Min(HudKit.Px(720f), w - HudKit.Px(40f));
        float a = Mathf.Clamp01((bannerUntil - Time.unscaledTime) / 0.3f);
        var before = GUI.matrix;
        float top = InSiege ? Mathf.Max(h * 0.17f, SiegeWindow.yMax + HudKit.Px(80f)) : h * 0.17f; // under the siege's window and the chief's bar
        var r = new Rect((w - boxW) * 0.5f, top, boxW, HudKit.Height(banner, 27f, boxW, true));
        GUIUtility.RotateAroundPivot(-2f, r.center);
        HudKit.Text(r, banner, 27f, new Color(HudKit.White.r, HudKit.White.g, HudKit.White.b, a), big: true, anchor: TextAnchor.MiddleCenter, outline: true, wrap: true);
        GUI.matrix = before;
    }

    // Returns where the last line of the top right corner ends.
    float DrawControlsAndHints(float w, float h, float s, float topRightBottom = 0f)
    {
        float margin = Mathf.Round(10f * s);
        float topY = Mathf.Max(Mathf.Round(42f * s), topRightBottom + Mathf.Round(6f * s));
        if (Cave != null && (!InForestOuting || ForestIsNight || InCrypt)) // the rest of the keys are in the H panel
        {
            float secs = PlayerTorchRemainingSeconds;
            topRightBottom = DrawTopRightLine(HasActiveTorchInHand
                ? Loc.T(
                    $"Antorcha {Mathf.FloorToInt(secs / 60f)}:{Mathf.FloorToInt(secs % 60f):00} · T {(PlayerTorchLit ? "apagar" : "encender")} · G lanzar",
                    $"Torch {Mathf.FloorToInt(secs / 60f)}:{Mathf.FloorToInt(secs % 60f):00} · T {(PlayerTorchLit ? "put out" : "light")} · G throw")
                : Loc.T("T antorcha", "T torch"), w, s, Mathf.Max(HudKit.Px(10f), topRightBottom));
            topY = topRightBottom + Mathf.Round(6f * s);
        }
        // Remembered for next frame's enemy tags: they draw before this HUD and would peek out from under it.
        topRightHudRect = new Rect(w * TopRightHudLeftShare, 0f, w * (1f - TopRightHudLeftShare), topY);

        if (ControlsHelpOpen)
        {
            float panelW = Mathf.Min(Mathf.Round(310f * s), w - margin * 2f);
            float innerW = panelW - UiTheme.Window.padding.horizontal;
            string body1 = Loc.T(
                "Clic izq.: golpe (clics seguidos: cadena de 3)\nMantener clic izq.: cargar pesado, soltar: golpear\n(cargando, un giro rápido del ratón a un lado o arriba:\nel pesado sale desde ese lado)\n(ballesta de repetición: mantener = ráfaga hasta vaciar el cargador)\nArco: mantén clic der. hasta tensar y suéltalo para disparar\n(si lo mantienes más: tiro cargado); clic izq. cancela\nBallesta: clic izq. dispara; se carga sola después, caminando lento\nN: cambiar de flechas o virotes\nClic der. mantenido: guardia (al alzarla: parry a pesados;\nno con arco ni ballesta)\nEstrella dorada: alza la guardia al brillar más\nRoja: esquiva · Blanca: basta con bloquear\nEl rayo largo dice hacia dónde mirar\nCon guardia y escudo, clic izq.: golpe de escudo\nEspacio + dirección: paso rápido (solo Espacio: atrás)\nShift mantenido: correr (gasta un poco de resistencia)\nCtrl izq. mantenido: sigilo\nX: descansar (W: levantarse, doble W: rápido)\nU: enfundar o desenfundar (enfundada, un clic la saca)\nF: arrastrar a un compañero caído (junto a una fogata despierta)\nWASD y ratón: moverse y mirar",
                "Left click: attack (tap chain: 3-hit combo)\nHold left click: charge heavy, release: strike\n(while charging, flick mouse sideways or up:\nheavy swings from that angle)\n(repeating crossbow: hold = burst until magazine empties)\nBow: hold right click until drawn, release to fire\n(hold longer: power shot); left click cancels\nCrossbow: left click fires; reloads automatically while walking slowly\nN: switch arrows or bolts\nHold right click: guard (raising into a heavy parries;\nnot available with bow or crossbow)\nGold star: raise your guard as it shines brightest\nRed: dodge · White: just block\nThe long ray shows which side to look\nWhile guarding with a shield, left click: shield bash\nSpace + direction: quickstep (Space alone: backstep)\nHold Shift: sprint (spends stamina)\nHold Left Ctrl: stealth\nX: rest (W: stand up, double-tap W: fast rise)\nU: sheathe or draw weapon (when sheathed, clicking draws)\nF: drag a downed companion (wakes beside a campfire)\nWASD and mouse: move and look");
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
                        : InSiege
                            ? Loc.T("H: controles · Tab: inventario · O: números\nEsc: pausa · K: retirarse (cuenta como derrota)", "H: controls · Tab: inventory · O: numbers\nEsc: pause · K: retreat (counts as a defeat)")
                            : Loc.T("F1 un slime · F2 tres slimes · F3 goblins\nF4 lobos · F5 mixta · G mixta nueva · F6 jefe · F7 chamán\nR: reiniciar oleada · O: números · H: controles\nTab: inventario (con tu personaje)\nV: duelo de aventureros (repetir: otro)\nB: Duelo con habilidades (repetir: otro)\nP: aliados · J: encargo de bosque · M: pradera (prueba) · L: cripta (prueba)\nC: personaje (nivel y estadísticas)\nEsc: soltar el ratón · K: volver al gremio", "F1 one slime · F2 three slimes · F3 goblins\nF4 wolves · F5 mixed · G new mixed · F6 boss · F7 shaman\nR: reset wave · O: numbers · H: controls\nTab: inventory (with your character)\nV: adventurer duel (repeat: another)\nB: Skill duel (repeat: another)\nP: allies · J: forest errand · M: meadow (test) · L: crypt (test)\nC: character (level and stats)\nEsc: release mouse · K: return to guild"));

            string ctrlTitle = Loc.T("Controles", "Controls");
            string ctrlSub = PracticeArena ? Loc.T("ARENA DE COMBATE (prototipo)", "COMBAT ARENA (prototype)") : "";
            float titleH = UiTheme.WindowTitle.CalcHeight(new GUIContent(ctrlTitle), innerW);
            float subH = UiTheme.WindowSmall.CalcHeight(new GUIContent(ctrlSub), innerW);
            float around = titleH + subH + UiTheme.Window.padding.vertical + Mathf.Round(20f * s);
            // What does not fit in the height of the screen goes on in another column.
            int fits = Mathf.Max(1, Mathf.FloorToInt((w - margin * 2f - UiTheme.Window.padding.horizontal) / innerW));
            var columns = TextColumns.Split(body1 + "\n" + body2, h - topY - Mathf.Round(36f * s) - around, fits, t => UiTheme.WindowSmall.CalcHeight(new GUIContent(t), innerW));
            float bodyH = 0f;
            foreach (string column in columns) bodyH = Mathf.Max(bodyH, UiTheme.WindowSmall.CalcHeight(new GUIContent(column), innerW));
            panelW = innerW * columns.Count + UiTheme.Window.padding.horizontal;

            var panelRect = new Rect(w - panelW - margin, topY, panelW, Mathf.Min(h - topY - margin, around + bodyH));
            GUI.Box(panelRect, GUIContent.none, UiTheme.Window);
            float px = panelRect.x + UiTheme.Window.padding.left, py = panelRect.y + UiTheme.Window.padding.top;
            GUI.Label(new Rect(px, py, innerW, titleH), ctrlTitle, UiTheme.WindowTitle);
            py += titleH;
            if (ctrlSub != "") GUI.Label(new Rect(px, py, innerW, subH), ctrlSub, UiTheme.WindowSmall);
            py += subH;
            for (int i = 0; i < columns.Count; i++)
                GUI.Label(new Rect(px + innerW * i, py, innerW, bodyH), columns[i], UiTheme.WindowSmall);
        }

        // Small "H: controles" key hint at bottom right.
        string help = Loc.T("Controles", "Controls");
        float hx = w - HudKit.Px(50f) - HudKit.Measure(help, 13f).x;
        hx = HudKit.Key(hx, h - HudKit.Px(26f), "H", secondary: true);
        HudKit.Text(new Rect(hx, h - HudKit.Px(37f), w - hx, HudKit.Px(22f)), help, 13f, HudKit.White, outline: true);
        return topRightBottom;
    }

    void DrawFloatingNumbers(float h, float s)
    {
        int baseFont = Mathf.RoundToInt(18f * s);
        foreach (var (at, text, color, born, line) in floaters)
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
            float sx = p.x - fw * 0.5f, sy = h - p.y - fh * 0.5f - line * Mathf.Round(22f * s);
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
        AdventurerClass playerClass = preset ?? AdventurerClass.Warrior;
        var l = Player.Loadout;
        float face = HudKit.Px(74f), left = HudKit.Px(16f), bottom = h - HudKit.Px(16f);
        float hpW = HudKit.Px(212f), barW = HudKit.Px(166f), hpH = HudKit.Px(17f), barH = HudKit.Px(9f), gap = HudKit.Px(8f);

        // Big letters, a low window or a quiver: with no room beside the skills, the frame goes over them.
        float reach = left + face + HudKit.Px(18f) + hpW + (Player.Quiver != null ? HudKit.Px(130f) : 0f);
        if (reach > (SkillsAvailable ? QuickBarHud.SkillsLeft : QuickBarHud.Bounds(true).x)) bottom = QuickBarHud.Bounds(true).y - HudKit.Px(36f);

        // Bars from the bottom up: what the class spends, then stamina, then life.
        var rows = resourceRows;
        rows.Clear();
        if (Player.Magazine is Magazine mag)
            rows.Add(("player.mag", mag.Reloading ? 1f - mag.ReloadLeft / mag.ReloadTime : mag.Loaded / (float)mag.Size, MagazineBarColor,
                mag.Reloading ? Loc.T($"Recargando {mag.ReloadLeft:0.0} s", $"Reloading {mag.ReloadLeft:0.0} s") : mag.Size > 1 ? $"{mag.Loaded}/{mag.Size}" : mag.Loaded > 0 ? Loc.T("Cargada", "Loaded") : Loc.T("Sin virote", "No bolt")));
        if (preset == AdventurerClass.Brawler || (SkillsAvailable && HasSkillResource(Player.Skills, SkillResource.Ki)))
            rows.Add(("player.ki", Player.Ki.Current / Player.Ki.Max, KiBarColor, $"{Player.Ki.Current:0}"));
        if (l.IsMagic || (SkillsAvailable && HasSkillResource(Player.Skills, SkillResource.Mana)))
            rows.Add(("player.mana", Player.Mana.Max > 0f ? Player.Mana.Current / Player.Mana.Max : 0f, ManaBarColor,
                l.IsMagic && l.SpellBoost > 0 ? Loc.T($"{Player.Mana.Current:0} · orbe +{l.SpellBoost:0.#}", $"{Player.Mana.Current:0} · orb +{l.SpellBoost:0.#}") : $"{Player.Mana.Current:0}"));
        if (SkillsAvailable && HasSkillResource(Player.Skills, SkillResource.Vigor))
            rows.Add(("player.skillvigor", Player.SkillVigor.Max > 0f ? Player.SkillVigor.Current / Player.SkillVigor.Max : 0f, SkillVigorBarColor, $"{Player.SkillVigor.Current:0}"));
        rows.Add(("player.vigor", Player.Vigor.Max > 0f ? Player.Vigor.Current / Player.Vigor.Max : 0f, VigorBarColor, $"{Player.Vigor.Current:0}"));

        float barsH = hpH + rows.Count * (barH + gap);
        float x = left + face + HudKit.Px(12f), y = bottom - barsH;
        var medal = new Rect(left, bottom - face, face, face);
        var hp = new Rect(x + HudKit.Px(6f), y, hpW, hpH);
        HudKit.Text(new Rect(x + HudKit.Px(8f), y - HudKit.Px(28f), HudKit.Px(300f), HudKit.Px(24f)), BossPlateName ?? BossLook?.Name ?? Loc.T("Jefe del gremio", "Guildmaster"), 19f, HudKit.White, big: true, outline: true);
        DrawFancyBar(hp, "player.hp", Player.Health / Player.MaxHealth, HealthRed, $"{Mathf.Max(0f, Player.Health):0}/{Player.MaxHealth:0}");
        DrawBarrierStrip(hp, Player.Barrier, s);
        y += hpH + gap;
        for (int i = rows.Count - 1; i >= 0; i--, y += barH + gap)
        {
            var bar = new Rect(x, y, barW, barH);
            DrawFancyBar(bar, rows[i].id, rows[i].share, rows[i].fill, null, isHealth: false);
            HudKit.Text(new Rect(bar.xMax + HudKit.Px(10f), y - HudKit.Px(5f), HudKit.Px(140f), barH + HudKit.Px(10f)), rows[i].label, 13f, HudKit.White, outline: true);
        }

        HudKit.Face(medal, PlayerFace(), DisplayText.Of(playerClass), Player.Health < Player.MaxHealth * HealthYellowAbove ? HudKit.Danger : HudKit.Light);
        var badge = new Rect(medal.xMax - HudKit.Px(24f), medal.yMax - HudKit.Px(24f), HudKit.Px(28f), HudKit.Px(24f));
        HudKit.Glass(badge, HudKit.Gold);
        HudKit.Text(badge, Player.Stats.Level.ToString(), 14f, HudKit.Pale, big: true, anchor: TextAnchor.MiddleCenter);

        // The quiver beside the bars: the count large, what is loaded under it; red when empty.
        if (Player.Quiver is Quiver quiver)
        {
            string count = quiver.Endless ? "∞" : quiver.Count.ToString();
            string loaded = quiver.Empty ? (quiver.Kind == AmmoKind.Arrow ? Loc.T("Sin flechas", "No arrows") : Loc.T("Sin virotes", "No bolts")) : QuickBarHud.Name(QuickStory, quiver.Current);
            float qx = hp.xMax + HudKit.Px(20f);
            HudKit.Text(new Rect(qx, hp.y - HudKit.Px(8f), HudKit.Px(160f), HudKit.Px(26f)), count, 21f, quiver.Empty ? HudKit.Danger : HudKit.White, big: true, outline: true);
            HudKit.Text(new Rect(qx, hp.y + HudKit.Px(17f), HudKit.Px(160f), HudKit.Px(18f)), loaded, 12.5f, quiver.Empty ? HudKit.Danger : HudKit.Dim, outline: true);
        }

        // Statuses, boons, stealth and the like as small tags over the frame.
        float tagX = x + HudKit.Px(8f), tagGap = HudKit.Px(6f);
        float tagY = hp.y - HudKit.Px(52f);
        void Tag(string label, Color c) => tagX += DrawStatusTag(new Vector2(tagX, tagY), label, c, s) + tagGap;
        foreach (Status st in AllStatuses)
        {
            if (!Player.Statuses.Has(st)) continue;
            string stacks = st == Status.Poison && Player.Statuses.Stacks(st) > 1 ? $" ×{Player.Statuses.Stacks(st)}" : "";
            Tag($"{DisplayText.Of(st)}{stacks} {Player.Statuses.Remaining(st):0} s", StatusBorderColor(st));
        }
        foreach (Buff bf in AllBuffs)
            if (Player.Buffs.Has(bf)) Tag($"{DisplayText.Of(bf)} {Player.Buffs.Remaining(bf):0} s", BuffBorderColor);
        if (Player.Hidden) Tag(Loc.T($"Oculto {Player.StealthLeft:0} s", $"Hidden {Player.StealthLeft:0} s"), BuffBorderColor);
        if (Player.Sneaking) Tag(Loc.T("Sigilo", "Stealth"), BuffBorderColor);
        if (Player.Resting) Tag(Loc.T("Descansando", "Resting"), HealthGreen);
        if (Player.InAlert) Tag(Loc.T("En alerta", "In combat"), HudKit.Gold);
        if (Player.GodMode) Tag(Loc.T("(invulnerable)", "(god mode)"), HudKit.Gold);
    }

    readonly List<(string id, float share, Color fill, string label)> resourceRows = new List<(string, float, Color, string)>();

    Texture PlayerFace() => BossLook == null ? null : HudFaces.OfPlayer(BossLook, BossGear, BossClass);

    static bool HasSkillResource(SkillBar bar, SkillResource resource)
    {
        if (bar == null) return false;
        for (int i = 0; i < bar.Slots.Length; i++)
            if (bar.Slots[i].Resource == resource) return true;
        return false;
    }

    float DrawStatusTag(Vector2 pos, string text, Color borderColor, float s)
    {
        float w = HudKit.Measure(text, 12f).x + HudKit.Px(16f), h = HudKit.Px(19f);
        var r = new Rect(pos.x, pos.y, w, h);
        HudKit.Glass(r, borderColor);
        HudKit.Text(new Rect(r.x, r.y, r.width, r.height - 1f), text, 12f, Color.Lerp(borderColor, Color.white, 0.55f), anchor: TextAnchor.MiddleCenter);
        return w;
    }

    // Skill slots at bottom centre, before the items: the key over the corner, the short name above for the last key pressed, the
    // cost below on the right, the cooldown shade with its seconds, dimmed when locked (showing its level) or unaffordable.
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

        float side = HudKit.Px(QuickBarHud.SkillSize), step = side + HudKit.Px(QuickBarHud.SkillGap);
        float x0 = QuickBarHud.SkillsLeft, y0 = QuickBarHud.Bounds(true).yMax - side;
        double now = Time.timeAsDouble;

        if (lastSkillKey >= 0 && lastSkillKey < count && Time.unscaledTime < lastSkillKeyUntil)
        {
            string activeName = bar.Unchosen(lastSkillKey) ? Loc.T("Habilidad por elegir", "Skill to choose") : DisplayText.Skill(bar.Slots[lastSkillKey]);
            float nw = HudKit.Px(260f);
            HudKit.Text(new Rect(x0 + lastSkillKey * step + side * 0.5f - nw * 0.5f, y0 - HudKit.Px(34f), nw, HudKit.Px(20f)), activeName, 15f, HudKit.White, big: true, anchor: TextAnchor.MiddleCenter, outline: true);
        }

        for (int i = 0; i < count; i++)
        {
            var recipe = bar.Slots[i];
            bool unlocked = bar.Unlocked(i, Player.Stats.Level);
            float left = bar.CooldownLeft(i, now);
            bool mana = recipe.Resource == SkillResource.Mana;
            bool ki = recipe.Resource == SkillResource.Ki;
            float lifeCostFactor = Player.Passives.SkillLifeCostFactor(recipe);
            bool canPayLife = SkillRules.CanPayLife(recipe, Player.Health, Player.MaxHealth, lifeCostFactor);
            float cost = recipe.Cost * Player.SkillCostFactorFor(recipe); // what UseSkill will charge
            bool affordable = canPayLife && (ki ? Player.Ki.Current >= cost
                : (mana ? Player.Mana.Current : Player.SkillVigor.Current) >= cost);
            bool ready = unlocked && left <= 0f && affordable;

            var sq = new Rect(x0 + i * step, y0, side, side);
            float dim = (!unlocked || !affordable) ? 0.45f : 1f;
            Color line = lastSkillKey == i && Time.unscaledTime < lastSkillKeyUntil ? Color.white : ready ? HudKit.Light : HudKit.Dim;
            HudKit.Slot(sq, (i + 1).ToString(), new Color(line.r, line.g, line.b, dim));

            float cooldown = Player.SkillCooldownFor(recipe);
            bool cooling = unlocked && left > 0f && cooldown > 0f;
            // Its two letters, its level while locked, or the seconds while it cools.
            string centerText = !unlocked ? (Player.Stats.Level >= bar.SlotLevel(i) ? "?" : Loc.T($"nv {bar.SlotLevel(i)}", $"lv {bar.SlotLevel(i)}")) : ShortSkillGlyph(recipe);
            if (!cooling) HudKit.Text(sq, centerText, unlocked ? 18f : 13f, new Color(1f, 1f, 1f, dim), big: unlocked, anchor: TextAnchor.MiddleCenter);
            else
            {
                HudKit.SlotShade(sq, left / cooldown);
                HudKit.Text(sq, left < 10f ? $"{left:0.0}" : $"{left:0}", 19f, HudKit.White, big: true, anchor: TextAnchor.MiddleCenter);
            }

            if (bar.Unchosen(i) || !unlocked) continue;
            bool hasLifeCost = recipe.LifeShare > 0f;
            Color costCol = hasLifeCost ? new Color(1f, 0.6f, 0.6f, dim)
                : ki ? new Color(KiBarColor.r, KiBarColor.g, KiBarColor.b, dim)
                : mana ? new Color(0.62f, 0.83f, 1f, dim)
                : new Color(0.84f, 0.68f, 1f, dim);
            HudKit.Text(new Rect(sq.x - side * 0.4f, sq.y, side * 1.36f, sq.height - 1f), hasLifeCost ? $"{cost:0}+{recipe.LifeShare * lifeCostFactor * 100f:0}%" : $"{cost:0}", 11.5f, costCol, anchor: TextAnchor.LowerRight, outline: true);
        }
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
            float bw = Mathf.Round((isElite ? 92f : 62f) * s), bh = Mathf.Round((isElite ? 8f : 6f) * s);
            // Name and bar under the top-right HUD would peek out from beneath it: hidden while they overlap.
            if (topRightHudRect.Overlaps(new Rect(sx - Mathf.Round(120f * s), sy - Mathf.Round(40f * s), Mathf.Round(240f * s), Mathf.Round(50f * s)))) continue;
            var barRect = new Rect(sx - bw * 0.5f, sy - bh * 0.5f, bw, bh);
            string barLabel = ShowNumbers ? $"{e.Health:0}/{e.MaxHealth:0}" : null;
            DrawFancyBar(barRect, $"enemy.{e.GetHashCode()}", e.Health / e.MaxHealth, e.Ally ? HudKit.Good : HudKit.Danger, barLabel,
                isHealth: false, edge: isElite ? HudKit.Gold : hasTrait ? new Color(0.75f, 0.82f, 0.90f) : (Color?)null);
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
            float tw = HudKit.Px(260f), th = HudKit.Px(70f);
            Color nameColor = isElite ? HudKit.Pale : hasTrait ? new Color(0.95f, 0.90f, 0.72f) : e.Ally ? HudKit.Good : HudKit.White;
            HudKit.Text(new Rect(sx - tw * 0.5f, sy - bh * 0.5f - th - 2f, tw, th), nameTag, isElite ? 14.5f : 12.5f, nameColor, anchor: TextAnchor.LowerCenter, outline: true);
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
            float barW = HudKit.Px(400f), barH = HudKit.Px(14f), topY = InSiege ? SiegeWindow.yMax + HudKit.Px(6f) : HudKit.Px(12f), titleH = HudKit.Px(30f);
            string bossTagText = boss.Spec.Duelist != null ? $"{Loc.T("JEFE · nv", "BOSS · Lv.")} {boss.Spec.Duelist.Stats.Level}" : Loc.T("JEFE", "BOSS");
            float nameW = HudKit.Measure(boss.Name, 22f, true).x, tagW = HudKit.Measure(bossTagText, 13f, true).x + HudKit.Px(13f * 1.3f);
            float rowX = (w - nameW - tagW - HudKit.Px(12f)) * 0.5f;
            HudKit.Tag(rowX, topY + HudKit.Px(5f), bossTagText, 13f, HudKit.Danger, Color.white);
            HudKit.Text(new Rect(rowX + tagW + HudKit.Px(12f), topY, nameW, titleH), boss.Name, 22f, HudKit.White, big: true, outline: true);

            string bossLabel = ShowNumbers ? $"{Mathf.Max(0f, boss.Health):0}/{boss.MaxHealth:0}" : null;
            var barRect = new Rect(w * 0.5f - barW * 0.5f, topY + titleH + Mathf.Round(3f * s), barW, barH);
            DrawFancyBar(barRect, $"boss.{boss.GetHashCode()}", boss.Health / boss.MaxHealth, HudKit.Danger, bossLabel, isHealth: false, edge: HudKit.Gold);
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
                HudKit.Text(new Rect(barRect.x, barRect.yMax + Mathf.Round(2f * s), barRect.width, Mathf.Round(18f * s)), phaseText, 13f,
                    boss.BossPhase.Current == BossPhase.Phase3Desperation ? HudKit.Danger : HudKit.Gold, anchor: TextAnchor.MiddleCenter, outline: true);
            }

            // Boss statuses, buffs, and StateTag under the boss bar.
            float bTagX = barRect.x;
            float bTagY = barRect.yMax + Mathf.Round((string.IsNullOrEmpty(phaseText) ? 4f : 22f) * s);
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

    // The group down the left side, as in an MMO: face, name and life of each.
    void PartyHud()
    {
        float face = HudKit.Px(44f), x = HudKit.Px(16f), y = HudKit.Px(18f);
        float barW = HudKit.Px(124f), barH = HudKit.Px(9f), tx = x + face + HudKit.Px(9f);
        foreach (var e in Party)
        {
            if (!e) continue;
            float share = e.Health / e.MaxHealth;
            HudKit.Face(new Rect(x, y, face, face), HudFaces.Of(e.GetComponentInChildren<AdventurerFigure>()), e.Name,
                !e.Alive ? HudKit.Dim : share < HealthGreenAbove ? HudKit.Danger : HudKit.Light, 1f, out_: !e.Alive);
            HudKit.Text(new Rect(tx, y + HudKit.Px(1f), HudKit.Px(240f), HudKit.Px(20f)), e.Name + (!e.Alive ? Loc.T(" (caído)", " (downed)") : ""), 14.5f, e.Alive ? HudKit.White : HudKit.Dim, outline: true);
            var bar = new Rect(tx, y + HudKit.Px(26f), barW, barH);
            DrawFancyBar(bar, $"party.{e.GetHashCode()}", share, HealthGreen, null);
            DrawBarrierStrip(bar, e.Barrier, UiTheme.Scale);
            HudKit.Text(new Rect(bar.xMax + HudKit.Px(8f), bar.y - HudKit.Px(5f), HudKit.Px(90f), barH + HudKit.Px(10f)), $"{Mathf.Max(0, e.Health):0}/{e.MaxHealth:0}", 12.5f, e.Alive ? HudKit.White : HudKit.Dim, outline: true);
            y += face + HudKit.Px(9f);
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

    void DrawFancyBar(Rect r, string id, float fraction, Color fill, string label, bool ticks = false, bool isHealth = true, Color? edge = null)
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

        HudKit.Bar(r, shown, isHealth ? HealthColorFor(shown) : fill, edge);
        if (!string.IsNullOrEmpty(label))
            HudKit.Text(r, label, Mathf.Clamp(r.height / UiTheme.Scale * 0.86f, 12f, 15f), HudKit.White, big: true, anchor: TextAnchor.MiddleCenter, outline: true);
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
        HudKit.Text(labelRect, title, 15f, HudKit.White, anchor: TextAnchor.MiddleCenter, outline: true);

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
        HudKit.Text(labelRect, title, 15f, HudKit.White, anchor: TextAnchor.MiddleCenter, outline: true);

        shownBars[MineBarId] = fraction;
        var barRect = new Rect(w * 0.5f - barW * 0.5f, barY, barW, barH);
        DrawFancyBar(barRect, MineBarId, fraction, MineBarColor, $"{remaining:0.0} s", ticks: false, isHealth: false);
        DrawSwing(barRect);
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
        if (vignetteTex) Destroy(vignetteTex);
    }
}
