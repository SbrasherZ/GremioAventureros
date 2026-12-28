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
            if (missionReq != null)
            {
                if (keyboard.eKey.wasPressedThisFrame) { if (CanApproveRequest(missionReq)) Approve(missionReq, true); }
                else if (keyboard.rKey.wasPressedThisFrame && CanWaitForOneMore(missionReq)) WaitForOneMore(missionReq);
                else if (keyboard.qKey.wasPressedThisFrame) DisbandParty(missionReq, "rechazado por el Jefe", refused: true, rejected: true);
            }
            else if (plotReq != null)
            {
                if (keyboard.eKey.wasPressedThisFrame) SellAskedPlot(plotReq);
                else if (keyboard.rKey.wasPressedThisFrame && !plotReq.PlotNoOtherLeft) AskAnotherPlot(plotReq);
                else if (keyboard.qKey.wasPressedThisFrame) CancelPlotRequest(plotReq);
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

    void DrawCounterBar()
    {
        if (!CounterModeActive || showPause || showContractsMenu || showBossMenu || showOuting || showLog || chatOpen || ReturnSummaryOpen || MapOpen)
            return;
        EnsureCounterStyles();

        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round(CounterBarMaxWidth * s), Screen.width - 40f);
        float bottomMargin = Mathf.Round(CounterBarBottomMargin * s);
        float colGap = Mathf.Round(CounterBarColumnGap * s);
        float queueW = Mathf.Round(CounterQueueWidth * s);
        float actionsW = Mathf.Round(CounterActionsWidth * s);

        bool approve = false, waitMore = false, reject = false;
        bool sell = false, another = false, cancel = false;
        bool openContracts = false, exitCounter = false;

        GUILayout.BeginArea(new Rect((Screen.width - width) * 0.5f, 0f, width, Screen.height - bottomMargin));
        GUILayout.BeginVertical();
        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal(UiTheme.NoteBox, GUILayout.Width(width));

        var missionReq = BossMissionRequest;
        var plotReq = ActivePlotRequest;

        GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
        if (missionReq != null && missionReq.Party.Count > 0 && missionReq.Mission != null)
        {
            DrawPartyRequestContent(missionReq, UiTheme.NoteTitle, counterHeadingStyle, UiTheme.NoteText, UiTheme.NoteButton,
                out approve, out waitMore, out reject);
        }
        else if (plotReq != null && HasTerritory() && territory.PlotByPlanId(plotReq.PlotId) != null)
        {
            DrawPlotRequestContent(plotReq, UiTheme.NoteTitle, UiTheme.NoteText, UiTheme.NoteButton,
                out sell, out another, out cancel);
        }
        else
        {
            CollectProcessingRequests(processingRequestsScratch);
            GUILayout.Label(Loc.T("Mostrador", "Counter"), UiTheme.NoteTitle);
            GUILayout.Space(Mathf.Round(4f * s));
            if (processingRequestsScratch.Count > 0)
            {
                GUILayout.Label(processingRequestsScratch.Count == 1
                    ? Loc.T("La recepcionista está atendiendo", "Receptionist serving a request")
                    : Loc.T("Las recepcionistas están atendiendo", "Receptionists serving requests"), counterHeadingStyle);
                GUILayout.Space(Mathf.Round(4f * s));
                for (int i = 0; i < processingRequestsScratch.Count; i++)
                {
                    var proc = processingRequestsScratch[i];
                    float progress = proc.ProcessTotal > 0f ? Mathf.Clamp01(proc.ProcessTimer / proc.ProcessTotal) : 1f;
                    float remaining = Mathf.Max(0f, proc.ProcessTotal - proc.ProcessTimer);
                    string leaderName = proc.Party[0]?.Data?.ShownName ?? "";
                    string missionName = proc.Mission?.Name ?? "";
                    int winNum = proc.WindowIndex >= 0 ? proc.WindowIndex + 1 : i + 1;
                    GUILayout.BeginHorizontal();
                    UiTheme.Cell(Loc.IsEnglish ? $"Desk {winNum}" : $"Ventanilla {winNum}", UiTheme.NoteText, UiTheme.Tone.Dim, Mathf.Round(RequestWindowWidth * s));
                    UiTheme.Cell($"{leaderName} · {missionName}", UiTheme.NoteText);
                    UiTheme.Cell($"{Mathf.RoundToInt(progress * 100f)} % · {remaining:0} s", UiTheme.NoteText, UiTheme.Tone.Plain,
                        Mathf.Round(RequestProgressWidth * s), TextAnchor.UpperRight, bold: true);
                    GUILayout.EndHorizontal();
                    Rect barRect = GUILayoutUtility.GetRect(1f, Mathf.Round(CounterProcessingBarHeight * s), GUILayout.ExpandWidth(true));
                    GUI.DrawTexture(barRect, SolidTex(ref receptionistBarBgTex, ReceptionistBarBgColor));
                    float innerW = Mathf.Max(0f, (barRect.width - ReceptionistBarBorder * 2f) * progress);
                    float innerH = Mathf.Max(0f, barRect.height - ReceptionistBarBorder * 2f);
                    if (innerW > 0f && innerH > 0f)
                        GUI.DrawTexture(new Rect(barRect.x + ReceptionistBarBorder, barRect.y + ReceptionistBarBorder, innerW, innerH),
                            SolidTex(ref receptionistBarFillTex, ReceptionistBarFillColor));
                    if (i + 1 < processingRequestsScratch.Count)
                        GUILayout.Space(Mathf.Round(4f * s));
                }
            }
            else
            {
                GUILayout.Label(Loc.T("No hay nadie en el mostrador", "Nobody at the counter"), UiTheme.NoteText);
            }
        }
        GUILayout.EndVertical();

        GUILayout.Space(colGap);

        GUILayout.BeginVertical(GUILayout.Width(queueW));
        DrawCounterQueueColumn(s, missionReq ?? plotReq);
        GUILayout.EndVertical();

        GUILayout.Space(colGap);

        float actionBtnH = Mathf.Round(BossButtonHeight * s);
        GUILayout.BeginVertical(GUILayout.Width(actionsW));
        GUILayout.Label(Loc.T("Acciones", "Actions"), counterHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        if (UiTheme.FitButton(Loc.T("Contratos", "Contracts"), UiTheme.NoteButton, actionBtnH))
            openContracts = true;
        GUILayout.Space(Mathf.Round(4f * s));
        if (UiTheme.FitButton(Loc.T("Salir (Esc / S)", "Step back (Esc / S)"), UiTheme.NoteButton, actionBtnH))
            exitCounter = true;
        GUILayout.EndVertical();

        GUILayout.EndHorizontal();
        GUILayout.EndVertical();
        GUILayout.EndArea();

        if (approve && CanApproveRequest(missionReq)) Approve(missionReq, true);
        else if (waitMore && missionReq != null) WaitForOneMore(missionReq);
        else if (reject && missionReq != null) DisbandParty(missionReq, "rechazado por el Jefe", refused: true, rejected: true);
        else if (sell && plotReq != null) SellAskedPlot(plotReq);
        else if (another && plotReq != null) AskAnotherPlot(plotReq);
        else if (cancel && plotReq != null) CancelPlotRequest(plotReq);
        else if (openContracts) OpenContractsMenu();
        else if (exitCounter) BeginExitCounterMode();
    }

    void DrawCounterQueueColumn(float s, CounterRequest shownReq)
    {
        var waiting = new List<(AdventurerNpc npc, string suffix)>(counterRequests.Count + counterQueue.Count);
        foreach (var req in counterRequests)
        {
            if (req == shownReq || req.Party.Count == 0 || req.Kind == CounterRequestKind.Trade) continue; // trades wait at the shop counter
            var leader = req.Party[0];
            if (leader && leader.Data != null && leader.Visible && guild.Adventurers.Contains(leader.Data))
            {
                string suffix = req.State == CounterRequestState.Processing ? Loc.T(" (en trámite)", " (processing)")
                    : req.State == CounterRequestState.HeldForBoss ? Loc.T(" (para el Jefe)", " (for Guildmaster)")
                    : req.State == CounterRequestState.WaitingToRecruit ? Loc.T(" (espera turno para reclutar)", " (waiting to recruit)")
                    : "";
                waiting.Add((leader, suffix));
            }
        }
        foreach (var npc in counterQueue)
            if (npc && npc.Data != null && npc.Visible && guild.Adventurers.Contains(npc.Data) && !waiting.Exists(w => w.npc == npc))
                waiting.Add((npc, ""));

        GUILayout.Label(Loc.IsEnglish ? $"In queue ({waiting.Count})" : $"En cola ({waiting.Count})", counterHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        if (waiting.Count == 0)
        {
            GUILayout.Label(Loc.T("Nadie esperando", "Nobody waiting"), counterSubStyle);
            return;
        }

        int shown = Mathf.Min(waiting.Count, CounterQueuePreviewLimit);
        for (int i = 0; i < shown; i++)
            GUILayout.Label($"· {waiting[i].npc.Data.ShownName}{waiting[i].suffix}", UiTheme.NoteText);
        if (waiting.Count > shown)
            GUILayout.Label(Loc.IsEnglish ? $"· and {waiting.Count - shown} more" : $"· y {waiting.Count - shown} más", counterSubStyle);
    }

    void DrawPartyRequestContent(CounterRequest req, GUIStyle titleStyle, GUIStyle headingStyle, GUIStyle textStyle, GUIStyle buttonStyle,
        out bool approve, out bool waitMore, out bool reject)
    {
        approve = waitMore = reject = false;
        if (req == null || req.Party.Count == 0 || req.Mission == null) return;
        var mission = req.Mission;
        bool isPartyRequest = mission.IsDungeon || req.Party.Count > 1 || mission.MinParty > 1;
        bool belowMinParty = req.Party.Count < mission.MinParty;
        float s = UiTheme.Scale;
        float gap = Mathf.Round(4f * s);
        float factW = Mathf.Round(RequestFactLabelWidth * s);

        GUILayout.Label(isPartyRequest ? Loc.T("Solicitud de grupo", "Party request") : Loc.T("Solicitud de encargo", "Contract request"), titleStyle);
        GUILayout.Space(gap);
        GUILayout.Label(
            Loc.IsEnglish
                ? $"{req.Party[0].Data.ShownName}: \"I'd like to sign up for {mission.Name}\""
                : $"{req.Party[0].Data.ShownName}: «Quiero registrarme para {mission.Name}»",
            textStyle);
        var leader = req.Party[0];
        if (leader.WhyMission == mission && DisplayText.Why(leader.Why) is string reason)
            GUILayout.Label(Loc.IsEnglish ? $"Reason: {reason}" : $"Motivo: {reason}", textStyle);
        GUILayout.Space(gap * 2f);

        // The three things the Boss decides on, big: what it pays, how long they are away, how likely it goes well.
        double hours = req.Duration / Guild.HourSeconds;
        int roundedHours = Mathf.Max(1, Mathf.RoundToInt((float)hours));
        string durationText;
        if (roundedHours < 24)
            durationText = Loc.IsEnglish ? $"about {roundedHours}h" : $"unas {roundedHours} h";
        else
        {
            int days = Mathf.Max(1, Mathf.RoundToInt((float)(hours / 24.0)));
            durationText = Loc.IsEnglish ? (days == 1 ? "1 day" : $"{days} days") : (days == 1 ? "1 día" : $"{days} días");
        }
        int successPercent = Mathf.RoundToInt((float)(req.Risk.success * 100));
        int fallPercent = Mathf.RoundToInt((float)(req.Risk.fall * 100));
        int harmPercent = Mathf.RoundToInt((float)(req.Risk.death * 100));
        var successTone = successPercent >= RiskGoodSuccessPercent ? UiTheme.Tone.Good
            : successPercent < RiskPoorSuccessPercent ? UiTheme.Tone.Risk
            : UiTheme.Tone.Plain;

        GUILayout.BeginHorizontal();
        if (mission.Personal)
            UiTheme.Figure(Loc.T("Paga", "Payout"), Loc.T("Nada", "None"), Loc.T("viaje personal", "personal trip"), textStyle);
        else
            UiTheme.Figure(
                Loc.T("Paga", "Payout"),
                Currency.Format(mission.Reward),
                Loc.IsEnglish
                    ? $"to split · guild share {Currency.Format(guild.GuildShare(mission))}"
                    : $"a repartir · al gremio le quedan {Currency.Format(guild.GuildShare(mission))}",
                textStyle, UiTheme.Tone.Money);
        UiTheme.Figure(Loc.T("Vuelven en", "ETA"), durationText,
            Loc.IsEnglish ? $"rank {mission.Rank} contract" : $"misión de rango {mission.Rank}", textStyle);
        string riskLabel = successTone == UiTheme.Tone.Good ? Loc.T("riesgo bajo", "low risk")
            : successTone == UiTheme.Tone.Risk ? Loc.T("riesgo alto", "high risk")
            : Loc.T("riesgo moderado", "moderate risk");
        UiTheme.Figure(Loc.T("Éxito", "Success"), $"~{successPercent} %", riskLabel, textStyle, successTone);
        GUILayout.EndHorizontal();

        UiTheme.Block(Loc.T("Riesgo", "Risk"), textStyle);
        UiTheme.Fact(Loc.T("Caer", "Downed"), $"~{fallPercent} %", textStyle, factW,
            fallPercent >= RiskHighHarmPercent ? UiTheme.Tone.Risk : UiTheme.Tone.Plain);
        UiTheme.Fact(guild.Hardcore ? Loc.T("Morir", "Death") : Loc.T("Herida grave", "Severe injury"), $"~{harmPercent} %", textStyle, factW,
            harmPercent >= RiskHighHarmPercent ? UiTheme.Tone.Risk : UiTheme.Tone.Plain);
        if (!mission.Personal)
            UiTheme.Fact(Loc.T("Poder / peligro", "Power / threat"),
                Loc.IsEnglish
                    ? $"{Mathf.RoundToInt((float)req.Power)} vs ~{Mathf.RoundToInt((float)req.ShownThreat)}"
                    : $"{Mathf.RoundToInt((float)req.Power)} contra ~{Mathf.RoundToInt((float)req.ShownThreat)}",
                textStyle, factW);
        UiTheme.Fact(Loc.T("Tasación", "Estimate accuracy"),
            Loc.IsEnglish
                ? $"{Mathf.RoundToInt((float)(guild.Precision * 100))}% (reliability of this scout report)"
                : $"{Mathf.RoundToInt((float)(guild.Precision * 100))} % (qué tan fiable es este cálculo)",
            textStyle, factW, UiTheme.Tone.Dim);

        UiTheme.Block(isPartyRequest
            ? (Loc.IsEnglish ? $"Party ({req.Party.Count})" : $"Grupo ({req.Party.Count})")
            : Loc.T("Aventurero", "Adventurer"), textStyle);
        float rankW = Mathf.Round(RequestMemberRankWidth * s);
        float hungerW = Mathf.Round(RequestMemberHungerWidth * s);
        foreach (var npc in req.Party)
        {
            var a = npc.Data;
            GUILayout.BeginHorizontal();
            UiTheme.Cell(Loc.IsEnglish ? a.ShownName : SpanishText.Polish(a.ShownName), textStyle, bold: true);
            UiTheme.Cell(Loc.IsEnglish ? $"rank {a.Rank} · Lv {a.Level}" : $"rango {a.Rank} · nv {a.Level}", textStyle, UiTheme.Tone.Plain, rankW);
            UiTheme.Cell(WeaponName(a), textStyle);
            UiTheme.Cell(Loc.IsEnglish ? $"hunger {Mathf.RoundToInt((float)a.Hunger)}%" : $"hambre {Mathf.RoundToInt((float)a.Hunger)} %", textStyle, UiTheme.Tone.Dim, hungerW, TextAnchor.UpperRight);
            GUILayout.EndHorizontal();
        }

        int leaderRelation = req.Party[0].Data?.BossRelation ?? 0;
        if (leaderRelation != 0 || req.HeldReason != null || req.Resisted)
        {
            UiTheme.Block(Loc.T("Avisos", "Notices"), textStyle);
            if (leaderRelation != 0)
                UiTheme.Fact(Loc.T("Relación con el Jefe", "Standing with Guildmaster"), leaderRelation.ToString(), textStyle, factW,
                    leaderRelation > 0 ? UiTheme.Tone.Good : UiTheme.Tone.Risk);
            if (req.HeldReason != null)
                UiTheme.Fact(Loc.T("La recepcionista la guardó", "Held by receptionist"), req.HeldReason, textStyle, factW);
            if (req.Resisted)
                GUILayout.Label(Loc.T("«Quiero ir solo»", "\"I want to go alone\""), headingStyle);
        }
        bool canWait = CanWaitForOneMore(req);
        // The wait button is always there; when it cannot be used, or will not act at once, the note says why.
        string waitWhy = mission.IsAscension ? Loc.T("Un ascenso sale con quienes se anotaron: no puede sumar a nadie", "An ascension contract departs as signed — nobody else can join")
            : req.Party.Count >= Mission.MaxParty ? (Loc.IsEnglish ? $"Party is already full ({Mission.MaxParty}) — cannot add more" : $"El grupo ya está completo ({Mission.MaxParty}): no puede sumar a nadie")
            : party.Count > 0 ? Loc.T("Otro grupo está reclutando: si le pides uno más, este espera su turno y después lo busca", "Another party is recruiting: requesting one more queues this one until they're free")
            : null;
        GUILayout.Space(gap * 2f);

        string approveLabel = req.Resisted ? Loc.T("Dejarlo ir solo (E)", "Let go solo (E)") : Loc.T("Aprobar (E)", "Approve (E)");
        string waitLabel = req.Resisted ? Loc.T("Exigir compañía (R)", "Insist on party (R)") : Loc.T("Esperar a uno más (R)", "Wait for one more (R)");
        float btnH = Mathf.Round(BossButtonHeight * UiTheme.Scale);

        GUILayout.BeginHorizontal();
        bool prevApproveEnabled = GUI.enabled;
        GUI.enabled = !belowMinParty;
        if (UiTheme.FitButton(approveLabel, buttonStyle, btnH) && !belowMinParty) approve = true;
        GUI.enabled = prevApproveEnabled;
        bool prevEnabled = GUI.enabled;
        GUI.enabled = canWait;
        if (UiTheme.FitButton(waitLabel, buttonStyle, btnH) && canWait) waitMore = true;
        GUI.enabled = prevEnabled;
        if (UiTheme.FitButton(Loc.T("Rechazar (Q)", "Reject (Q)"), buttonStyle, btnH)) reject = true;
        GUILayout.EndHorizontal();
        // Why a button is off, or what it will do, right under the row.
        if (belowMinParty)
            UiTheme.Note(Loc.IsEnglish ? $"Cannot approve: requires at least {mission.MinParty} members" : $"No se puede aprobar: este encargo pide al menos {mission.MinParty}", textStyle, UiTheme.Tone.Risk);
        if (waitWhy != null)
            UiTheme.Note(waitWhy, textStyle);
    }

    void DrawPlotRequestContent(CounterRequest req, GUIStyle titleStyle, GUIStyle textStyle, GUIStyle buttonStyle,
        out bool sell, out bool another, out bool cancel)
    {
        sell = another = cancel = false;
        if (req == null || req.Party.Count == 0) return;
        var asker = req.Party[0];
        var plot = HasTerritory() ? territory.PlotByPlanId(req.PlotId) : null;
        if (plot == null || asker == null) return;

        var a = asker.Data;
        var resale = guild.ResaleHome(req.PlotId);
        int price = resale != null ? guild.ResalePrice(resale, plot.PriceFactor) : guild.PriceFor(plot.PriceFactor);
        string kind = resale != null ? Loc.T("casa en reventa", "resale home") : Loc.T("para casa", "housing plot");
        float gap = Mathf.Round(4f * UiTheme.Scale);

        GUILayout.Label(Loc.T("Solicitud de parcela", "Plot request"), titleStyle);
        GUILayout.Space(gap);
        GUILayout.Label(Loc.IsEnglish
            ? $"{a.ShownName} wants to buy a plot"
            : $"{SpanishText.Polish(a.ShownName)} quiere comprar una parcela", textStyle);
        GUILayout.Space(gap * 2f);
        GUILayout.BeginHorizontal();
        UiTheme.Figure(Loc.T("Parcela", "Plot"), Loc.IsEnglish ? $"#{req.PlotId + 1}" : $"N.º {req.PlotId + 1}", $"{DisplayText.Of(plot.District)} · {kind}", textStyle);
        UiTheme.Figure(Loc.T("Precio", "Price"), Currency.Format(price), null, textStyle, UiTheme.Tone.Money);
        UiTheme.Figure(Loc.IsEnglish ? $"{a.ShownName}'s coin" : $"Tiene {a.ShownName}", Currency.Format(a.Copper), null, textStyle, UiTheme.Tone.Money);
        GUILayout.EndHorizontal();
        GUILayout.Space(gap * 2f);

        float btnH = Mathf.Round(BossButtonHeight * UiTheme.Scale);
        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton(Loc.T("Vender (E)", "Sell (E)"), buttonStyle, btnH)) sell = true;
        GUI.enabled = !req.PlotNoOtherLeft;
        if (UiTheme.FitButton(Loc.T("Que pida otra (R)", "Offer another (R)"), buttonStyle, btnH) && !req.PlotNoOtherLeft) another = true;
        GUI.enabled = true;
        if (UiTheme.FitButton(Loc.T("Cancelar (Q)", "Cancel (Q)"), buttonStyle, btnH)) cancel = true;
        GUILayout.EndHorizontal();
        if (req.PlotNoOtherLeft)
            UiTheme.Note(Loc.T("No puede pedir otra: no puede pagar otra parcela libre", "Cannot request another — cannot afford any other free plot"), textStyle);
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
            ? Loc.T("Sale del almacén.", "Supplied from storage.")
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
            UiTheme.Figure(Loc.T("Almacén", "Storage"), Loc.IsEnglish ? $"{guild.StockUnits} of {Guild.StockCapacity}" : $"{guild.StockUnits} de {Guild.StockCapacity}", Loc.T("unidades guardadas", "units stored"), noteTextStyle);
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
                int fromStock = guild.FromStock(id, units), fromCrown = units - fromStock;
                UiTheme.Note(fromCrown == 0 ? (Loc.IsEnglish ? $"All {units} taken from guild storage." : $"Salen las {units} del almacén.")
                    : fromStock == 0 ? (Loc.IsEnglish ? $"Out of stock: all {units} ordered from the Crown." : $"El almacén no tiene: las {units} se le piden a la Corona.")
                    : (Loc.IsEnglish ? $"{fromStock} from storage, {fromCrown} ordered from the Crown." : $"Salen {fromStock} del almacén y {fromCrown} se le piden a la Corona."),
                    noteTextStyle);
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
