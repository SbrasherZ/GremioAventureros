using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The guild's HUD in the chosen style (HudKit; docs/borradores/hud, style 6): the clock top left, under it who needs the Boss and
// for how long, the guild's money only where it is spent or when it changes, what the keys do under the crosshair, and the log
// bottom left without a box. Nothing here measures progress: bars and rings are for what runs out (author, 2026-12-28).
public partial class GuildBootstrap
{
    const float HudMargin = 14f;                   // pixels at interface scale 1, like every size below
    const float ClockHeight = 46f;
    const float NeedRowHeight = 42f, NeedRowGap = 11f, NeedDial = 46f, NeedRowText = 176f;
    const int NeedRowsMax = 5;
    const float PatienceShort = 0.25f;             // share of the wait left under which its ring turns red
    const float PurseNoticeSeconds = 5f;
    const float ToastWidth = 400f;

    readonly struct Need
    {
        public readonly string Title, Detail, Name;
        public readonly Texture Face;
        public readonly float Share; // of the wait still left
        public readonly bool Important;
        public Need(string title, string detail, float share, string name = null, Texture face = null, bool important = false)
        {
            Title = title; Detail = detail; Share = share; Name = name; Face = face; Important = important;
        }
    }

    readonly List<Need> needs = new List<Need>();
    long purseSeen = long.MinValue, purseChange;
    float purseShown; // runs up or down to what the coffers hold
    float purseUntil;

    void DrawTopHud()
    {
        // The centre of the top: the invasion's notice, the player's hint, an invitation, a viewer's notice and the banner, each
        // under the one before.
        if (guild == null) return;
        if (InvasionNoticeShown) topHudBottomY = HudKit.Px(WorldPanel.NoticeTop + 33f);
        string hint = AdventurerMode && !HudCoveredByPanel ? PlayerHint() : null;
        float hintY = InvasionNoticeShown ? topHudBottomY + HudKit.Px(6f) : HudKit.Px(HudMargin), hintLeft = 0f;
        if (hint != null) hintLeft = (Screen.width - HudKit.ActionWidth(null, hint)) * 0.5f;
        if (!HudCoveredByPanel && !showLog)
        {
            var clock = DrawClock();
            float y = clock.yMax;
            if (StreamBoxShown) y = StreamBox.yMax;
            if (hint != null && hintLeft < clock.xMax + HudKit.Px(8f)) // big letters or a narrow window: the hint takes the line under it
            {
                hintY = Mathf.Max(hintY, y + HudKit.Px(8f));
                y = hintY + HudKit.Px(33f);
            }
            if (!building && !(showOuting || showReports || showWall || showTown)) DrawNeeds(y + HudKit.Px(13f));
        }
        DrawPurse();
        DrawMilestone();
        if (hint != null) topHudBottomY = HudKit.Action(Screen.width * 0.5f, hintY, null, hint, HudKit.Gold);
        DrawPlayerInviteBox();
        if (!HudCoveredByPanel) HudKit.DrawLevelUp(HudKit.LevelUpShown ? PlayerFace() : null, guild.PlayerLook?.Name);
    }

    public bool InvasionNoticeShown => guild != null && guild.OverflowActive && OpenedPanel == Panel.None && !CraftingMinigameHud.IsOpen && (!HudCoveredByPanel || CounterModeActive);

    Rect DrawClock()
    {
        string date = Loc.IsEnglish
            ? $"{DisplayText.Weekday(guild.Weekday)}, {DisplayText.DateIn(guild.DayOfMonth, guild.Season)}"
            : $"{DisplayText.Weekday(guild.Weekday)}, {guild.DayOfMonth} {DisplayText.OfSeason(guild.Season)}";
        date = Capital(date);
        string sky = guild.IsBloodMoon ? Loc.T("Luna de Sangre", "Blood Moon")
            : guild.Weather is Weather.Rain or Weather.Storm ? DisplayText.Of(guild.Weather) : null;
        string hour = Clock(guild.Hour);
        float h = HudKit.Px(ClockHeight), icon = HudKit.Px(22f), pad = HudKit.Px(14f);
        float hourW = HudKit.Measure(hour, 25f, true).x;
        float textW = Mathf.Max(HudKit.Measure(date, 13.5f).x, sky != null ? HudKit.Measure(sky, 12.5f).x : 0f);
        var r = new Rect(HudKit.Px(HudMargin + 6f), HudKit.Px(HudMargin), pad * 2f + icon + hourW + textW + HudKit.Px(22f), h);
        HudKit.Glass(r, guild.IsBloodMoon ? HudKit.Danger : HudKit.Light);
        float x = r.x + pad;
        var at = new Rect(x, r.center.y - icon * 0.5f, icon, icon);
        if (guild.IsNight) HudKit.Moon(at); else HudKit.Sun(new Rect(at.x + icon * 0.14f, at.y + icon * 0.14f, icon * 0.72f, icon * 0.72f));
        x += icon + HudKit.Px(10f);
        HudKit.Text(new Rect(x, r.y, hourW, h), hour, 25f, HudKit.White, big: true);
        x += hourW + HudKit.Px(12f);
        if (sky == null) HudKit.Text(new Rect(x, r.y, textW, h), date, 13.5f, HudKit.White);
        else
        {
            HudKit.Text(new Rect(x, r.y + HudKit.Px(5f), textW, h * 0.45f), date, 13.5f, HudKit.White);
            HudKit.Text(new Rect(x, r.y + h * 0.48f, textW, h * 0.42f), sky, 12.5f, guild.IsBloodMoon ? HudKit.Danger : HudKit.Dim);
        }
        return r;
    }

    // ---- Who needs the player ----

    // Everything the game already asks of the player, with the time left of each: the counter, the shop, a plot, the night's
    // dungeon, the party ready at the gate. What the receptionist answers on her own is not here.
    void CollectNeeds()
    {
        needs.Clear();
        if (PreparedOuting != null && !AdventurerMode)
            needs.Add(new Need(PreparedOuting.Mission.Name, Loc.T("Tu grupo está listo: sal por el portón", "Your party is ready: leave by the gate"), 1f, "!", important: true));
        if (BossRole)
        {
            foreach (var r in counterRequests)
            {
                if (r.Party.Count == 0 || !r.Party[0]) continue;
                var npc = r.Party[0];
                string who = npc.Data.ShownName;
                Texture face = HudFaces.Of(npc.Figure);
                if (IsMissionRequest(r))
                {
                    if (r.State != CounterRequestState.HeldForBoss && !(r.State == CounterRequestState.Queued && ActiveWindowCount() == 0)) continue;
                    float cap = CanServeRequest(r) ? r.PatienceCap : AwayPatience;
                    string title = r.Party.Count == 1
                        ? Loc.IsEnglish ? $"{who} asks for a permit" : $"{who} pide permiso"
                        : Loc.IsEnglish ? $"A party of {r.Party.Count} asks for a permit" : $"Un grupo de {r.Party.Count} pide permiso";
                    string detail = r.Mission == null ? "" : Loc.IsEnglish ? $"Rank {r.Mission.Rank} · {RiskWords(r)}" : $"Rango {r.Mission.Rank} · {RiskWords(r)}";
                    needs.Add(new Need(title, detail, PatienceLeft(r) / Mathf.Max(1f, cap), who, face));
                }
                else if (!r.Arrived) continue;
                else if (r.Kind == CounterRequestKind.Plot)
                    needs.Add(new Need(Loc.IsEnglish ? $"{who} asks for a plot" : $"{who} pide una parcela", Loc.T("En el mostrador", "At the counter"),
                        PatienceLeft(r) / Mathf.Max(1f, r.PatienceCap), who, face));
                else if (r.Fetching) // waits for the Boss to come back from the storeroom
                    needs.Add(new Need(Loc.IsEnglish ? $"{who} waits for you" : $"{who} te espera",
                        heldPiece != null
                            ? (Loc.IsEnglish ? $"You carry: {GearText.Name(heldPiece)}" : $"Llevas: {GearText.Name(heldPiece)}")
                            : (Loc.IsEnglish ? $"In the storeroom: {WishShort(r.Offer.Wish)}" : $"Busca en el almacén {WishShort(r.Offer.Wish)}"),
                        r.FetchLeft / HandSaleTuning.WaitSeconds, who, face, important: true));
                else if (r.Offer?.Wish != null)
                    needs.Add(new Need(Loc.IsEnglish ? $"{who} wants {WishShort(r.Offer.Wish)}" : $"{who} pide {WishShort(r.Offer.Wish)}", Loc.T("En la tienda", "At the shop"),
                        1f - r.QueueWait / WishPatience, who, face));
                else if (r.Offer != null)
                    needs.Add(new Need(r.Offer.Selling
                            ? (Loc.IsEnglish ? $"{who} wants to sell" : $"{who} quiere vender")
                            : (Loc.IsEnglish ? $"{who} wants to buy" : $"{who} quiere comprar"),
                        Loc.T("En la tienda", "At the shop"), PatienceLeft(r) / Mathf.Max(1f, r.PatienceCap), who, face));
            }
            if (guild.IsNight && guild.Board.Find(m => Guild.IsNightDuty(m) && guild.Available(m)) != null)
                needs.Add(new Need(Loc.T("Mazmorra nocturna abierta", "Night dungeon open"), Loc.T("Ciérrala antes del amanecer", "Close it before dawn"),
                    (float)(((Guild.DawnHour - guild.Hour + 24) % 24) / NightHours), important: true));
        }
        if (guild.PendingSkillChoices is int skills and > 0)
            needs.Add(new Need(Loc.IsEnglish ? (skills == 1 ? "A skill to choose" : $"{skills} skills to choose") : skills == 1 ? "Una habilidad para elegir" : $"{skills} habilidades para elegir",
                Loc.T("TAB, Habilidades", "TAB, Skills"), 1f, "!"));
    }

    static readonly float NightHours = 24 - Guild.PhaseHours[3] + Guild.DawnHour;

    static string RiskWords(CounterRequest r)
    {
        int success = Mathf.RoundToInt((float)r.Risk.success * 100f);
        return success >= RiskGoodSuccessPercent ? Loc.T("riesgo bajo", "low risk")
            : success < RiskPoorSuccessPercent ? Loc.T("riesgo alto", "high risk") : Loc.T("riesgo moderado", "moderate risk");
    }

    void DrawNeeds(float y)
    {
        if (Event.current.type != EventType.Repaint) return;
        CollectNeeds();
        float h = HudKit.Px(NeedRowHeight), dial = HudKit.Px(NeedDial), x = HudKit.Px(HudMargin);
        for (int i = 0; i < needs.Count && i < NeedRowsMax; i++, y += h + HudKit.Px(NeedRowGap))
        {
            var n = needs[i];
            string title = Capital(n.Title);
            Color line = n.Share < PatienceShort ? HudKit.Danger : n.Important ? HudKit.Gold : HudKit.Light;
            float textW = Mathf.Max(HudKit.Px(NeedRowText), HudKit.Measure(title, 14.5f).x, HudKit.Measure(n.Detail, 12.5f).x);
            HudKit.Glass(new Rect(x + dial * 0.5f, y, dial * 0.5f + textW + HudKit.Px(26f), h), line);
            var ring = new Rect(x, y + (h - dial) * 0.5f, dial, dial);
            if (n.Name == null) // the night's dungeon
            {
                HudKit.Dial(ring, n.Share, line);
                HudKit.Moon(new Rect(ring.x + dial * 0.26f, ring.y + dial * 0.26f, dial * 0.48f, dial * 0.48f));
            }
            else HudKit.Face(ring, n.Face, n.Name, line, n.Share);
            float tx = x + dial + HudKit.Px(10f);
            HudKit.Text(new Rect(tx, y + HudKit.Px(2f), textW, h * 0.5f), title, 14.5f, n.Important ? HudKit.Pale : HudKit.White);
            HudKit.Text(new Rect(tx, y + h * 0.47f, textW, h * 0.45f), n.Detail, 12.5f, HudKit.Dim);
        }
        if (needs.Count > NeedRowsMax)
            HudKit.Text(new Rect(x + dial, y - HudKit.Px(4f), HudKit.Px(200f), HudKit.Px(18f)), Loc.IsEnglish ? $"and {needs.Count - NeedRowsMax} more" : $"y {needs.Count - NeedRowsMax} más", 13f, HudKit.White, outline: true);
    }

    // The player's own face, from a copy of the body: the one on the scene has its head hidden from the camera.
    Texture PlayerFace()
    {
        var look = guild?.PlayerLook;
        return look == null ? null : HudFaces.OfPlayer(look, guild.PlayerGear, guild.ClassPending ? null : guild.PlayerClass);
    }

    // ---- The guild's money ----

    // Not always on screen: one read it as one's own money (author, 2026-12-28). It shows where it is spent, and a moment when it changes.
    void DrawPurse()
    {
        if (AdventurerMode || Event.current.type != EventType.Repaint) return;
        long copper = guild.Copper;
        if (purseSeen == long.MinValue) { purseSeen = copper; purseShown = copper; }
        purseShown = Mathf.Abs(purseShown - copper) < 1f ? copper : Mathf.Lerp(purseShown, copper, 1f - Mathf.Exp(-7f * Time.unscaledDeltaTime));
        if (copper != purseSeen)
        {
            purseChange = Time.unscaledTime < purseUntil ? purseChange + copper - purseSeen : copper - purseSeen;
            purseSeen = copper;
            purseUntil = Time.unscaledTime + PurseNoticeSeconds;
        }
        bool changed = Time.unscaledTime < purseUntil && purseChange != 0;
        if (HudCoveredByPanel || !changed && !building && !AtCounterFacing && !AtShopCounterFacing && !AtStorage && !AtBossChair) return;
        string label = Loc.T("Caja del gremio", "Guild coffers"), money = Currency.Format(purseShown == copper ? guild.Copper : Mathf.RoundToInt(purseShown));
        string delta = changed ? (purseChange > 0 ? "+" : "−") + Currency.Format(System.Math.Abs(purseChange)) : null;
        float pad = HudKit.Px(16f), gap = HudKit.Px(10f), h = HudKit.Px(36f);
        float lw = HudKit.Measure(label, 13f).x, mw = HudKit.Measure(money, 17f).x, dw = delta != null ? HudKit.Measure(delta, 14f).x + gap : 0f;
        float w = pad * 2f + lw + gap + mw + dw;
        var r = new Rect(Screen.width - w - HudKit.Px(HudMargin + 6f), HudKit.Px(HudMargin), w, h);
        HudKit.Glass(r, HudKit.Gold);
        HudKit.Text(new Rect(r.x + pad, r.y, lw, h), label, 13f, HudKit.Dim);
        HudKit.Text(new Rect(r.x + pad + lw + gap, r.y, mw, h), money, 17f, HudKit.Pale);
        if (delta != null) HudKit.Text(new Rect(r.x + pad + lw + gap * 2f + mw, r.y, dw, h), delta, 14f, purseChange > 0 ? HudKit.Good : HudKit.Danger);
    }

    // ---- The log's last lines ----

    void DrawLogToasts()
    {
        logToasts.RemoveAll(t => Time.unscaledTime >= t.until);
        if (logToasts.Count == 0 || Event.current.type != EventType.Repaint) return;
        float width = Mathf.Min(HudKit.Px(ToastWidth), Screen.width * 0.34f), x = HudKit.Px(HudMargin + 4f);
        float y = (building && buildStripTop > 0f ? buildStripTop : Screen.height) - HudKit.Px(HudMargin);
        for (int i = logToasts.Count - 1; i >= 0; i--)
        {
            var (text, until, tint) = logToasts[i];
            float th = HudKit.Height(text, 14.5f, width);
            y -= th + HudKit.Px(4f);
            float alpha = Mathf.Clamp01(until - Time.unscaledTime);
            HudKit.Fill(new Rect(x - HudKit.Px(8f), y + HudKit.Px(3f), Mathf.Max(2f, HudKit.Px(2.5f)), th - HudKit.Px(6f)),
                new Color(HudKit.Light.r, HudKit.Light.g, HudKit.Light.b, alpha));
            HudKit.Text(new Rect(x, y, width, th), text, 14.5f, new Color(tint.r, tint.g, tint.b, alpha), anchor: TextAnchor.UpperLeft, outline: true, wrap: true);
        }
        logToastsTop = y; // the viewers' chat stacks above it
    }

    // ---- What the keys do ----

    void DrawActionHint()
    {
        if (showInventoryMenu || showBossMenu || showStorageMenu || showShowcaseMenu || openShop != null || showContractsMenu) return; // those keys wait
        if (quickUse.Active) return; // its bar takes this place, and the hands are busy
        if (LookingAtMessOrPet || !ActionTarget(out string title, actionRows)) return;
        if (Event.current.type != EventType.Repaint) return;
        float cx = Screen.width * 0.5f, y = Screen.height * 0.5f + HudKit.Px(52f);
        HudKit.Text(new Rect(cx - HudKit.Px(300f), y, HudKit.Px(600f), HudKit.Px(22f)), Loc.IsEnglish ? title : SpanishText.Polish(title), 15f, HudKit.Light,
            anchor: TextAnchor.MiddleCenter, outline: true);
        y += HudKit.Px(26f);
        bool any = actionRows.Exists(r => r.key != null);
        foreach (var (key, label) in actionRows)
            // A row without a key says why nothing can be done here; beside others it only listed what the game does not have yet.
            if (key != null || !any) y = HudKit.Action(cx, y, key, label) + HudKit.Px(6f);
    }

    // ---- Hunger and thirst: only when they run low ----

    // Rings to the left of the item slots, the food's boon over them.
    // dishAbove: the line of the last dish goes over the dials, where there is something at their left.
    public static void DrawNeedDials(SurvivalSnapshot surv, float right, float bottom, bool dishAbove = false)
    {
        if (Event.current.type != EventType.Repaint) return;
        float size = HudKit.Px(42f), x = right;
        void Dial(string label, double value, Color c, bool critical)
        {
            x -= size;
            float share = (float)(value / NeedsTuning.Full);
            Color line = critical ? Color.Lerp(HudKit.Danger, Color.white, 0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f)) : c;
            var r = new Rect(x, bottom - size, size, size);
            HudKit.Dial(r, share, line);
            HudKit.Text(r, $"{share * 100f:0}", 15f, HudKit.White, anchor: TextAnchor.MiddleCenter);
            HudKit.Text(new Rect(r.x - size * 0.5f, r.y - HudKit.Px(18f), size * 2f, HudKit.Px(18f)), label, 12.5f, line, anchor: TextAnchor.MiddleCenter, outline: true);
            x -= HudKit.Px(14f);
        }
        if (surv.IsThirsty) Dial(Loc.T("Sed", "Thirst"), surv.Thirst, new Color(0.35f, 0.78f, 1f), surv.IsDehydrated);
        if (surv.IsHungry) Dial(Loc.T("Hambre", "Hunger"), surv.Hunger, new Color(1f, 0.66f, 0.25f), surv.IsStarving);
        if (surv.Buff == FoodBuffKind.None) return;
        var spec = SurvivalRules.SpecOf(surv.Buff);
        float w = HudKit.Px(220f);
        if (dishAbove) (x, bottom) = (right, bottom - size - HudKit.Px(18f));
        HudKit.Text(new Rect(x - w, bottom - HudKit.Px(26f), w, HudKit.Px(20f)), $"{(Loc.IsEnglish ? spec.DisplayNameEn : spec.DisplayNameEs)} · {surv.BuffRemainingSeconds:0} s", 13f, HudKit.Good,
            anchor: TextAnchor.MiddleRight, outline: true);
    }
}
