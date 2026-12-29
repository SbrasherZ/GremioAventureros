using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Counter mode for the Boss ("ponerse al mostrador"): smooth move to behind the counter east of the receptionist,
// locked position/camera with free cursor, and an inline parchment bar showing the current request, queue and actions.
public partial class GuildBootstrap
{
    const float CounterMoveDuration = 0.5f;
    const float CounterStandingY = 1.1f;
    const float CounterTargetPitch = 8f;
    const float CounterPlayerRadius = 0.5f;
    const float CounterReceptionistMinDist = 0.8f;
    const float WindowSpotClearRadius = 0.45f;
    const float CounterSpotSearchStep = 0.25f;
    const float CounterTeleportThreshold = 0.25f;
    const float CounterBarMaxWidth = 960f;
    const float CounterBarBottomMargin = 14f;
    const float CounterBarColumnGap = 14f;
    const float CounterQueueWidth = 220f;
    const float CounterActionsWidth = 170f;
    const float CounterProcessingBarHeight = 8f;
    const int CounterQueuePreviewLimit = 5;
    const float RequestBubbleSeconds = 10f;
    // Layout of the request notes (party, plot, trade): column widths at scale 1 and the colour thresholds of the odds.
    // The thresholds only pick a colour; they are not rules.
    const float RequestFactLabelWidth = 150f, RequestMemberRankWidth = 108f, RequestMemberHungerWidth = 96f;
    const float RequestWindowWidth = 96f, RequestProgressWidth = 96f;
    const float TradeEachWidth = 96f, TradeCrownWidth = 150f, TradeStoredWidth = 84f;
    const float TradeQtyButtonWidth = 26f, TradeQtyCellWidth = 54f, TradeQtyRowHeight = 26f;
    const int RiskGoodSuccessPercent = 70, RiskPoorSuccessPercent = 40, RiskHighHarmPercent = 10;

    Adventurer tradeSelectionAdventurer;
    readonly Dictionary<string, int> tradeSelectedUnits = new Dictionary<string, int>(System.StringComparer.Ordinal);

    void ResetTradeSelection()
    {
        tradeSelectionAdventurer = null;
        tradeSelectedUnits.Clear();
    }

    void SyncTradeSelection(TradeOffer offer)
    {
        if (offer == null || !offer.Selling)
        {
            ResetTradeSelection();
            return;
        }
        if (tradeSelectionAdventurer != offer.Adventurer)
        {
            tradeSelectionAdventurer = offer.Adventurer;
            tradeSelectedUnits.Clear();
            foreach (var (id, units) in offer.Items)
                tradeSelectedUnits[id] = units;
            return;
        }
        foreach (var (id, units) in offer.Items)
        {
            if (!tradeSelectedUnits.TryGetValue(id, out int chosen))
                tradeSelectedUnits[id] = units;
            else
                tradeSelectedUnits[id] = Mathf.Clamp(chosen, 0, units);
        }
    }

    readonly List<CounterRequest> processingRequestsScratch = new List<CounterRequest>();

    enum CounterTransition { None, Entering, Exiting }

    bool counterMode;
    CounterTransition counterTransition;
    float counterMoveElapsed;
    Vector3 counterStartPos, counterTargetPos, counterReturnPos, prevCounterControlledPos;
    float counterStartYaw, counterTargetYaw, counterReturnYaw;
    float counterStartPitch, counterTargetPitch, counterReturnPitch;

    GUIStyle counterHeadingStyle, counterSubStyle;
    int counterStylesVersion = -1;

    public bool InCounterMode => CounterModeActive;

    // Leader of the request the Boss is looking at, for tests that must tell requests apart now that several can wait.
    public AdventurerNpc PartyLeader => BossMissionRequest != null && BossMissionRequest.Party.Count > 0 ? BossMissionRequest.Party[0] : null;

    public bool CanWaitForOneMoreNow => party.Count == 0 && CanWaitForOneMore(BossMissionRequest); // false while another party is still forming (R then queues the wait)
    public bool CanApproveNow => CanApproveRequest(BossMissionRequest);

    public bool TryGetClosedRequest(AdventurerNpc npc, out int size, out Mission mission)
    {
        foreach (var r in counterRequests)
            if (IsMissionRequest(r) && r.Party.Contains(npc)) { size = r.Party.Count; mission = r.Mission; return true; }
        size = 0; mission = null;
        return false;
    }
    void ShowPendingRequestBubble(CounterRequest req)
    {
        if (req == null || req.Party.Count == 0) return;
        var leader = req.Party[0];
        if (!leader || string.IsNullOrEmpty(leader.PendingRequestMessage)) return;
        string text = leader.PendingRequestMessage;
        leader.PendingRequestMessage = null;
        if (!GameSettings.ViewerBalloons) return;
        Color? tint = !string.IsNullOrEmpty(leader.Data?.ViewerId) ? ViewerBubbleColor(leader.Data.ViewerId) : (Color?)null;
        ShowBubble(leader, text, RequestBubbleSeconds, tint, BalloonBubbleWidth, viewerBalloon: true);
    }

    bool CounterModeActive => counterMode && counterTransition != CounterTransition.Exiting;

    bool AtCounterFacing =>
        player && AtCounter && !GuildHall.OnShopEnd(player.transform.position) && Facing(GuildHall.CounterAcross(player.transform.position));

    bool CanEnterCounterMode() =>
        !counterMode && BossRole && !building && !NearGate()
        && !AtBossChair && !AtMissionBoard && !showShowcaseMenu
        && NearbyShop() == null && NearbyOpenHouseDoor(out _) == null
        && inspectedNpc == null
        && AtCounterFacing;

    // Where the Boss stands to serve: behind his window or, if something is in the way, at the nearest clear place along the counter.
    Vector3 FindCounterBehindSpot()
    {
        var ideal = GuildHall.BossCounterSpot;
        ideal.y = CounterStandingY;
        if (IsCounterSpotClear(ideal)) return ideal;
        float half = GuildHall.CounterLength(GuildHall.CounterLevel) * 0.5f, lane = GuildHall.BossLane, back = GuildHall.CounterLocal(ideal).z;
        for (float d = CounterSpotSearchStep; d <= 2f * half; d += CounterSpotSearchStep)
            foreach (float x in new[] { lane - d, lane + d })
            {
                var spot = GuildHall.CounterPoint(x, back, CounterStandingY);
                if (Mathf.Abs(x) <= half && IsCounterSpotClear(spot)) return spot;
            }
        return ideal;
    }

    bool IsCounterSpotClear(Vector3 spot)
    {
        if (!IsBehindCounterAreaClear(spot, CounterPlayerRadius)) return false;
        int activeWindows = ActiveWindowCount();
        for (int i = 0; i < activeWindows; i++)
        {
            var rec = GuildHall.WindowSpot(i);
            if (new Vector2(spot.x - rec.x, spot.z - rec.z).magnitude < CounterReceptionistMinDist) return false;
        }
        return true;
    }

    public bool IsWindowSpotClear(Vector3 spot) => IsBehindCounterAreaClear(spot, WindowSpotClearRadius);

    bool IsBehindCounterAreaClear(Vector3 spot, float radius)
    {
        var foot = new Rect(spot.x - radius, spot.z - radius, 2f * radius, 2f * radius);
        return GuildHall.CounterLocal(spot).z > 0f && FloorBlocker(foot) == null;
    }

    // What covers that bit of floor inside the building, by its name on screen; null: nothing.
    string FloorBlocker(Rect foot)
    {
        if (!GuildHall.Inside(foot)) return Loc.T("una pared", "a wall");
        foreach (var r in hallTaken)
            if (r.Overlaps(foot)) return Loc.T("un pilar", "a pillar");
        for (int i = 0; i < placed.Count; i++)
        {
            var (entry, _, piece) = placed[i];
            if (piece && piece.activeInHierarchy && !IsCounter(entry) && Furniture.TakesFloor(Catalog[entry].model) && Furniture.Footprint(piece).Overlaps(foot))
                return NameOf(entry);
        }
        return null;
    }

    // ---------- Queues that something stands in ----------
    // The Boss may put the counter anywhere: a covered place in a queue is only pointed out (author, 2026-12-27), and customers skip it.

    const int QueuePlacesChecked = 4;
    const float QueuePlaceRadius = 0.28f, QueueCheckSeconds = 2f;
    readonly bool[,] queueCovered = new bool[CounterRules.MaxLevel + 1, QueuePlacesChecked];
    float nextQueueCheck;

    // What stands in queue `lane` of a counter at this place, or null; `covered` gets each place's answer.
    string QueueBlocker(Vector3 at, float yaw, int level, int lane, bool[,] covered = null)
    {
        string first = null;
        for (int i = 0; i < QueuePlacesChecked; i++)
        {
            var p = at + Quaternion.Euler(0f, yaw, 0f) * new Vector3(GuildHall.CounterLane(level, lane), 0f, QueueFirstZ - i * GuildHall.CounterQueueStepZ);
            string what = FloorBlocker(new Rect(p.x - QueuePlaceRadius, p.z - QueuePlaceRadius, 2f * QueuePlaceRadius, 2f * QueuePlaceRadius));
            if (covered != null) covered[lane, i] = what != null;
            first ??= what;
        }
        return first;
    }

    const float QueueFirstZ = GuildHall.CounterFrontZ;

    // "Fila 1 tapada por un pilar · fila de tienda tapada por Barril"; null: all free.
    string QueueWarning(Vector3 at, float yaw, int level)
    {
        string text = null;
        for (int lane = 0; lane <= level; lane++)
            if (QueueBlocker(at, yaw, level, lane) is string what)
            {
                string name = lane == level ? Loc.T("fila de la tienda", "shop queue") : Loc.T($"fila {lane + 1}", $"queue {lane + 1}");
                text = (text == null ? "" : text + " · ") + Loc.T($"{name} tapada por {what}", $"{name} blocked by {what}");
            }
        return text == null ? null : Capital(text);
    }

    bool QueuePlaceCovered(float lane, int depth)
    {
        if (depth >= QueuePlacesChecked) return false;
        if (Time.time >= nextQueueCheck)
        {
            nextQueueCheck = Time.time + QueueCheckSeconds;
            for (int l = 0; l <= GuildHall.CounterLevel; l++)
                QueueBlocker(new Vector3(GuildHall.Counter.x, 0f, GuildHall.Counter.z), GuildHall.CounterYaw, GuildHall.CounterLevel, l, queueCovered);
        }
        for (int l = 0; l <= GuildHall.CounterLevel; l++)
            if (Mathf.Abs(GuildHall.CounterLane(GuildHall.CounterLevel, l) - lane) < 0.01f) return queueCovered[l, depth];
        return false;
    }

    void EnterCounterMode()
    {
        if (counterMode || !player) return;
        counterMode = true;
        counterTransition = CounterTransition.Entering;
        counterMoveElapsed = 0f;
        counterReturnPos = player.transform.position;
        counterReturnYaw = player.transform.eulerAngles.y;
        counterReturnPitch = pitch;

        counterStartPos = counterReturnPos;
        counterStartYaw = counterReturnYaw;
        counterStartPitch = counterReturnPitch;
        counterTargetPos = FindCounterBehindSpot();
        counterTargetYaw = GuildHall.CounterYaw + 180f;
        counterTargetPitch = CounterTargetPitch;
        prevCounterControlledPos = counterStartPos;

        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        SyncBossClaim();
        SyncCounterQueuePositions();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void BeginExitCounterMode()
    {
        if (!counterMode || counterTransition == CounterTransition.Exiting || !player) return;
        CloseContractsMenu();
        bossRequest = null;
        counterTransition = CounterTransition.Exiting;
        counterMoveElapsed = 0f;
        counterStartPos = player.transform.position;
        counterStartYaw = player.transform.eulerAngles.y;
        counterStartPitch = pitch;
        counterTargetPos = counterReturnPos;
        counterTargetYaw = counterReturnYaw;
        counterTargetPitch = counterReturnPitch;
        prevCounterControlledPos = counterStartPos;
        SyncCounterQueuePositions();
    }

    public void CloseCounterModeImmediate()
    {
        if (!counterMode) return;
        counterMode = false;
        counterTransition = CounterTransition.None;
        counterMoveElapsed = 0f;
        bossRequest = null;
        CloseContractsMenu();
        SyncCounterQueuePositions();
        if (player) player.enabled = true;
        if (!showPause && !showMainMenu && !showCreator && !showKingdomMenu)
            Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    // Eye to the head of the party leader being attended, once the camera has settled behind the counter; 0 otherwise.
    float CounterFocusMetres()
    {
        if (!CounterModeActive || counterTransition != CounterTransition.None || !cam) return 0f;
        var leader = PartyLeader;
        if (!leader) return 0f;
        return Vector3.Distance(cam.position, leader.transform.position + Vector3.up * CounterFocusHeadHeight);
    }

    const float CounterFocusHeadHeight = 1.45f; // metres above an adventurer's feet the eye rests on

    void TickCounterTransition()
    {
        GraphicsApplier.SetConversationFocus(CounterFocusMetres());
        if (!counterMode) return;
        if (!player || showPause || Outing.Current != null)
        {
            CloseCounterModeImmediate();
            return;
        }
        if (Vector3.Distance(player.transform.position, prevCounterControlledPos) > CounterTeleportThreshold)
        {
            CloseCounterModeImmediate();
            return;
        }

        if (counterTransition != CounterTransition.None)
        {
            counterMoveElapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(counterMoveElapsed / CounterMoveDuration);
            float t = Mathf.SmoothStep(0f, 1f, rawT);
            Vector3 pos = Vector3.Lerp(counterStartPos, counterTargetPos, t);
            float yaw = Mathf.LerpAngle(counterStartYaw, counterTargetYaw, t);
            pitch = Mathf.LerpAngle(counterStartPitch, counterTargetPitch, t);
            ApplyCounterTransform(pos, yaw, pitch);

            if (rawT >= 1f)
            {
                if (counterTransition == CounterTransition.Exiting)
                {
                    counterMode = false;
                    counterTransition = CounterTransition.None;
                    if (!showPause && !chatOpen && !showContractsMenu && !showOuting && !showLog && !ReturnSummaryOpen && !MapOpen)
                        Cursor.lockState = CursorLockMode.Locked;
                    return;
                }
                counterTransition = CounterTransition.None;
            }
        }
        else
        {
            ApplyCounterTransform(counterTargetPos, counterTargetYaw, counterTargetPitch);
        }

        SyncCounterCursor();
    }

    void ApplyCounterTransform(Vector3 pos, float yaw, float camPitch)
    {
        player.enabled = false;
        player.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        player.enabled = true;
        if (cam) cam.localEulerAngles = new Vector3(camPitch, 0f, 0f);
        prevCounterControlledPos = player.transform.position;
    }

    void SyncCounterCursor()
    {
        if (!CounterModeActive || showPause || showMainMenu || showCreator || showKingdomMenu) return;
        if (showOuting || showLog || chatOpen || ReturnSummaryOpen || MapOpen || showContractsMenu) return;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    bool CounterModeOpen(Keyboard keyboard, Mouse mouse)
    {
        if (counterMode)
        {
            if (counterTransition == CounterTransition.Exiting)
                return true;

            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
            {
                BeginExitCounterMode();
                return true;
            }
            if (keyboard.cKey.wasPressedThisFrame && guild.SaleValue > 0)
                SellResourcesToCrown();

            var missionReq = BossMissionRequest;
            var plotReq = ActivePlotRequest;
            if (HudKit.Settling) return true; // the next paper is not read yet
            if (missionReq != null)
            {
                var read = missionReq;
                if (keyboard.eKey.wasPressedThisFrame) { if (CanApproveRequest(missionReq)) Approve(missionReq, true); }
                else if (keyboard.rKey.wasPressedThisFrame && CanWaitForOneMore(missionReq)) WaitForOneMore(missionReq);
                else if (keyboard.qKey.wasPressedThisFrame) DisbandParty(missionReq, "rechazado por el Jefe", refused: true, rejected: true);
                if (BossMissionRequest != read) HudKit.Settle(); // a second press does not answer the next group
            }
            else if (plotReq != null)
            {
                if (keyboard.eKey.wasPressedThisFrame) SellAskedPlot(plotReq);
                else if (keyboard.rKey.wasPressedThisFrame && !plotReq.PlotNoOtherLeft) AskAnotherPlot(plotReq);
                else if (keyboard.qKey.wasPressedThisFrame) CancelPlotRequest(plotReq);
                if (ActivePlotRequest != plotReq) HudKit.Settle();
            }
            return true;
        }

        bool trigger = keyboard.eKey.wasPressedThisFrame || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        if (trigger && CanEnterCounterMode())
        {
            EnterCounterMode();
            return true;
        }
        return false;
    }

    void EnsureCounterStyles()
    {
        if (counterHeadingStyle != null && counterStylesVersion == UiTheme.Version) return;
        counterStylesVersion = UiTheme.Version;
        Color ink = UiTheme.NoteTextColor;
        Color mutedInk = Color.Lerp(ink, UiTheme.NoteBgColor, 0.35f);

        counterHeadingStyle = new GUIStyle(UiTheme.NoteText)
        {
            fontStyle = FontStyle.Bold,
        };
        counterSubStyle = new GUIStyle(UiTheme.NoteText)
        {
            fontSize = UiTheme.SmallFontSize,
        };
        counterSubStyle.normal.textColor = counterSubStyle.hover.textColor =
            counterSubStyle.active.textColor = counterSubStyle.focused.textColor = mutedInk;
    }

    void CollectProcessingRequests(List<CounterRequest> results)
    {
        results.Clear();
        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (IsMissionRequest(r) && r.State == CounterRequestState.Processing && r.Party.Count > 0)
                results.Add(r);
        }
        results.Sort((a, b) => a.WindowIndex.CompareTo(b.WindowIndex));
    }

    // The piece asked for and what the asker wears there now.
    void DrawTradeArmour(TradeOffer offer)
    {
        var piece = offer.Armour;
        var worn = offer.Adventurer.Armour[(int)piece.Slot];
        UiTheme.Block(GearText.SlotName(piece.Slot), noteTextStyle);
        UiTheme.Cell($"{GearText.Name(piece)} · {DisplayText.Of(piece.Rarity)}", noteTextStyle, bold: true);
        UiTheme.Note(GearText.BaseStatLine(piece), noteTextStyle);
        UiTheme.Note(worn == null
            ? Loc.T("Ahora no lleva nada ahí.", "Slot currently empty.")
            : (Loc.IsEnglish ? $"Replaces: {GearText.Name(worn)} ({GearText.BaseStatLine(worn)})." : $"Reemplaza: {GearText.Name(worn)} ({GearText.BaseStatLine(worn)})."),
            noteTextStyle);
        UiTheme.Note(offer.FromStorage
            ? Loc.T("Sale del mostrador.", "From the counter.")
            : (Loc.IsEnglish ? $"Ordered from the Crown for {Currency.Format(Guild.ArmourCrownCost(piece))}." : $"Se le pide a la Corona, que se lleva {Currency.Format(Guild.ArmourCrownCost(piece))}."),
            noteTextStyle);
    }

    void DrawTradeRequestContent(CounterRequest req, out bool accept, out bool refuse)
    {
        accept = refuse = false;
        var offer = req.Offer;
        SyncTradeSelection(offer);
        float s = UiTheme.Scale;
        float gap = Mathf.Round(4f * s);

        int totalOffered = 0, totalChosen = 0;
        if (offer.Selling)
        {
            foreach (var (id, units) in offer.Items)
            {
                totalOffered += units;
                totalChosen += tradeSelectedUnits.TryGetValue(id, out int u) ? Mathf.Clamp(u, 0, units) : units;
            }
        }
        bool partialSale = offer.Selling && totalChosen != totalOffered;
        int shownPrice = offer.Selling ? guild.TradePrice(offer, tradeSelectedUnits) : offer.Price;

        GUILayout.Label(offer.Selling ? Loc.T("Venta", "Sale offer") : Loc.T("Compra", "Purchase request"), noteTitleStyle);
        GUILayout.Space(gap);
        GUILayout.Label(
            Loc.IsEnglish
                ? $"{offer.Adventurer.ShownName} wants to {(offer.Selling ? "sell you" : "buy")} {TradeItems(offer)}"
                : $"{SpanishText.Polish(offer.Adventurer.ShownName)} quiere {(offer.Selling ? "venderte" : "comprar")} {TradeItems(offer)}",
            noteTextStyle);
        GUILayout.Space(gap * 2f);
        GUILayout.BeginHorizontal();
        string priceNote = partialSale
            ? (Loc.IsEnglish ? $"for {totalChosen}/{totalOffered} units (full offer {Currency.Format(offer.Price)})" : $"por {totalChosen}/{totalOffered} uds. (oferta completa {Currency.Format(offer.Price)})")
            : null;
        UiTheme.Figure(
            partialSale ? Loc.T("Precio a pagar", "Selected price") : Loc.T("Precio total", "Total price"),
            Currency.Format(shownPrice),
            priceNote,
            noteTextStyle,
            UiTheme.Tone.Money);
        if (offer.Selling)
            UiTheme.Figure(Loc.T("Almacén", "Storage"), Loc.IsEnglish ? $"{guild.StockUnits} of {guild.StockCapacity}" : $"{guild.StockUnits} de {guild.StockCapacity}", Loc.T("unidades guardadas", "units stored"), noteTextStyle);
        GUILayout.EndHorizontal();

        if (offer.Armour != null) DrawTradeArmour(offer);
        else UiTheme.Block(offer.Selling && totalOffered > 1 ? Loc.T("Cantidad a comprar y precio por unidad", "Quantity to buy & unit price") : Loc.T("Por unidad", "Per unit"), noteTextStyle);
        float qtyBtnW = Mathf.Round(TradeQtyButtonWidth * s);
        float qtyCellW = Mathf.Round(TradeQtyCellWidth * s);
        float qtyRowH = Mathf.Round(TradeQtyRowHeight * s);
        foreach (var (id, units) in offer.Items)
        {
            if (!(guild.Story.FindResource(id) is Resource r)) continue;
            guild.Stock.TryGetValue(id, out int stored);
            int each = offer.Selling ? guild.BuyPrice(r) : offer.Price / System.Math.Max(1, units);
            string rName = ResourceText.Name(guild, id, plural: true);
            int chosen = offer.Selling && tradeSelectedUnits.TryGetValue(id, out int c) ? Mathf.Clamp(c, 0, units) : units;
            GUILayout.BeginHorizontal();
            UiTheme.InlineIcon(GearIcons.OfResource(id));
            UiTheme.Cell(Capital(rName), noteTextStyle, bold: true);
            if (offer.Selling && totalOffered > 1)
            {
                bool prevEn = GUI.enabled;
                GUI.enabled = chosen > 0;
                if (UiTheme.FitButton("−", noteButtonStyle, qtyBtnW, qtyRowH) && chosen > 0)
                    tradeSelectedUnits[id] = chosen - 1;
                GUI.enabled = prevEn;
                UiTheme.ButtonRowCell($"{chosen}/{units}", noteTextStyle, qtyCellW, qtyRowH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, bold: true);
                GUI.enabled = chosen < units;
                if (UiTheme.FitButton("+", noteButtonStyle, qtyBtnW, qtyRowH) && chosen < units)
                    tradeSelectedUnits[id] = chosen + 1;
                GUI.enabled = prevEn;
            }
            UiTheme.Cell(Loc.IsEnglish ? $"{Currency.Format(each)} ea." : $"{Currency.Format(each)} c/u", noteTextStyle, UiTheme.Tone.Money, Mathf.Round(TradeEachWidth * s), TextAnchor.UpperRight);
            UiTheme.Cell(Loc.IsEnglish ? $"Crown rate {Currency.Format(guild.PriceToday(r))}" : $"Corona hoy {Currency.Format(guild.PriceToday(r))}", noteTextStyle, UiTheme.Tone.Dim, Mathf.Round(TradeCrownWidth * s), TextAnchor.UpperRight);
            UiTheme.Cell(offer.Selling ? (Loc.IsEnglish ? $"held {stored}" : $"tienes {stored}") : (Loc.IsEnglish ? $"stock {stored}" : $"almacén {stored}"), noteTextStyle, UiTheme.Tone.Dim, Mathf.Round(TradeStoredWidth * s), TextAnchor.UpperRight);
            GUILayout.EndHorizontal();
            if (!offer.Selling)
            {
                UiTheme.Note(Loc.IsEnglish ? $"{guild.OnShelf(id)} on the counter." : $"En el mostrador hay {guild.OnShelf(id)}.", noteTextStyle);
            }
        }
        if (offer.Selling && totalOffered > 1)
        {
            GUILayout.Space(gap);
            GUILayout.BeginHorizontal();
            bool prevEn = GUI.enabled;
            GUI.enabled = totalChosen > 1;
            if (UiTheme.FitButton(Loc.T("Solo 1", "Only 1"), noteButtonStyle, Mathf.Round(84f * s), qtyRowH) && totalChosen > 1)
            {
                bool keptOne = false;
                foreach (var (id, units) in offer.Items)
                {
                    if (!keptOne && units > 0) { tradeSelectedUnits[id] = 1; keptOne = true; }
                    else tradeSelectedUnits[id] = 0;
                }
            }
            GUI.enabled = totalChosen < totalOffered;
            if (UiTheme.FitButton(Loc.T("Comprar todo", "Select all"), noteButtonStyle, Mathf.Round(114f * s), qtyRowH) && totalChosen < totalOffered)
            {
                foreach (var (id, units) in offer.Items)
                    tradeSelectedUnits[id] = units;
            }
            GUI.enabled = prevEn;
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
        string rawBlocker = guild.TradeBlocker(offer, offer.Selling ? tradeSelectedUnits : null);
        string blocker = Loc.IsEnglish && rawBlocker == "Elige al menos 1 unidad" ? "Select at least 1 unit" : rawBlocker;
        GUILayout.Space(gap * 2f);

        float btnH = Mathf.Round(BossButtonHeight * UiTheme.Scale);
        GUILayout.BeginHorizontal();
        GUI.enabled = blocker == null;
        string acceptLabel = partialSale
            ? (Loc.IsEnglish ? $"Buy {totalChosen} (E)" : $"Comprar {totalChosen} (E)")
            : Loc.T("Aceptar (E)", "Accept (E)");
        if (UiTheme.FitButton(acceptLabel, noteButtonStyle, btnH) && blocker == null) accept = true;
        GUI.enabled = true;
        if (UiTheme.FitButton(Loc.T("Rechazar (Q)", "Decline (Q)"), noteButtonStyle, btnH)) refuse = true;
        GUILayout.EndHorizontal();
        if (blocker != null)
            UiTheme.Note(Loc.IsEnglish ? $"Cannot accept: {blocker}" : $"No se puede aceptar: {blocker}", noteTextStyle, UiTheme.Tone.Risk);
    }
}
