using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Counter mode for the Boss ("ponerse al mostrador"): smooth move to behind the counter east of the receptionist,
// locked position/camera with free cursor, and an inline parchment bar showing the current request, queue and actions.
public partial class GuildBootstrap
{
    const float CounterMoveDuration = 0.5f;
    const float CounterSpotOffsetX = GuildHall.BossCounterOffsetX;
    const float CounterSpotOffsetZ = 1.15f;
    const float CounterStandingY = 1.1f;
    const float CounterTargetYaw = 180f;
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
    const int RiskGoodSuccessPercent = 70, RiskPoorSuccessPercent = 40, RiskHighHarmPercent = 10;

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
        player && AtCounter && Facing(GuildHall.Counter);

    bool CanEnterCounterMode() =>
        !counterMode && BossRole && !building && !NearGate()
        && !AtBossChair && !AtMissionBoard && !showShowcaseMenu
        && NearbyShop() == null && NearbyOpenHouseDoor(out _) == null
        && inspectedNpc == null
        && AtCounterFacing;

    Vector3 FindCounterBehindSpot()
    {
        var ideal = new Vector3(
            GuildHall.Counter.x + CounterSpotOffsetX,
            CounterStandingY,
            GuildHall.Counter.z + CounterSpotOffsetZ);
        if (IsCounterSpotClear(ideal.x, ideal.z))
            return ideal;

        var reception = GuildHall.CurrentPlan?.Reception;
        if (reception == null) return ideal;
        var inner = GuildHall.InnerRect(reception.Rect);
        float xMin = inner.xMin + CounterPlayerRadius;
        float xMax = inner.xMax - CounterPlayerRadius;
        float zMin = Mathf.Max(GuildHall.Counter.z + CounterPlayerRadius, inner.yMin + CounterPlayerRadius);
        float zMax = inner.yMax - CounterPlayerRadius;

        Vector3 best = ideal;
        float bestDistSq = float.MaxValue;
        for (float z = zMin; z <= zMax + 0.001f; z += CounterSpotSearchStep)
        {
            for (float x = xMin; x <= xMax + 0.001f; x += CounterSpotSearchStep)
            {
                if (!IsCounterSpotClear(x, z)) continue;
                float dx = x - ideal.x, dz = z - ideal.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    best = new Vector3(x, CounterStandingY, z);
                }
            }
        }
        return best;
    }

    bool IsCounterSpotClear(float x, float z)
    {
        if (!IsBehindCounterAreaClear(x, z, CounterPlayerRadius))
            return false;

        int activeWindows = ActiveWindowCount();
        for (int i = 0; i < activeWindows; i++)
        {
            var rec = GuildHall.WindowSpot(i, activeWindows);
            float rx = x - rec.x, rz = z - rec.z;
            if (rx * rx + rz * rz < CounterReceptionistMinDist * CounterReceptionistMinDist)
                return false;
        }
        return true;
    }

    public bool IsWindowSpotClear(Vector3 spot)
    {
        if (!IsBehindCounterAreaClear(spot.x, spot.z, WindowSpotClearRadius))
            return false;

        float bx = GuildHall.Counter.x + CounterSpotOffsetX, bz = GuildHall.Counter.z + CounterSpotOffsetZ;
        float dx = spot.x - bx, dz = spot.z - bz;
        return dx * dx + dz * dz >= CounterReceptionistMinDist * CounterReceptionistMinDist;
    }

    bool IsBehindCounterAreaClear(float x, float z, float radius)
    {
        var reception = GuildHall.CurrentPlan?.Reception;
        if (reception != null)
        {
            var inner = GuildHall.InnerRect(reception.Rect);
            if (x < inner.xMin + radius || x > inner.xMax - radius
                || z < inner.yMin + radius || z > inner.yMax - radius)
                return false;
        }
        if (z <= GuildHall.Counter.z) return false;

        var foot = Rect.MinMaxRect(x - radius, z - radius, x + radius, z + radius);
        foreach (var r in hallTaken)
            if (r.Overlaps(foot)) return false;
        foreach (var p in placed)
            if (Catalog[p.entry].model != FurnitureType.Rug && Furniture.TakesFloor(Catalog[p.entry].model)
                && Furniture.Footprint(p.piece).Overlaps(foot))
                return false;

        if (GuildHall.KeepClear != null && GuildHall.KeepClear.Length > 0)
        {
            foreach (var kc in GuildHall.KeepClear)
            {
                if (kc.yMax > GuildHall.Counter.z + 0.1f && kc.yMin >= GuildHall.Counter.z - 0.01f
                    && foot.xMin >= kc.xMin - 0.01f && foot.xMax <= kc.xMax + 0.01f
                    && foot.yMin >= kc.yMin - 0.01f && foot.yMax <= kc.yMax + 0.01f)
                    return true;
            }
            return false;
        }
        return true;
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
        counterTargetYaw = CounterTargetYaw;
        counterTargetPitch = CounterTargetPitch;
        prevCounterControlledPos = counterStartPos;

        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        confirmingNewGame = false;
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
        if (!CounterModeActive || showPause || showContractsMenu || showCounterErrands || showBossMenu || showOuting || showLog || chatOpen || ReturnSummaryOpen || MapOpen)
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
        bool openContracts = false, openErrands = false, exitCounter = false;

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
            GUILayout.Label("Mostrador", UiTheme.NoteTitle);
            GUILayout.Space(Mathf.Round(4f * s));
            if (processingRequestsScratch.Count > 0)
            {
                GUILayout.Label(processingRequestsScratch.Count == 1
                    ? "La recepcionista está atendiendo"
                    : "Las recepcionistas están atendiendo", counterHeadingStyle);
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
                    UiTheme.Cell($"Ventanilla {winNum}", UiTheme.NoteText, UiTheme.Tone.Dim, Mathf.Round(RequestWindowWidth * s));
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
                GUILayout.Label("No hay nadie en el mostrador", UiTheme.NoteText);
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
        GUILayout.Label("Acciones", counterHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        if (UiTheme.FitButton("Contratos", UiTheme.NoteButton, actionBtnH))
            openContracts = true;
        GUILayout.Space(Mathf.Round(4f * s));
        if (!AdventurerMode && UiTheme.FitButton("Crear encargo", UiTheme.NoteButton, actionBtnH))
            openErrands = true;
        GUILayout.Space(Mathf.Round(4f * s));
        if (UiTheme.FitButton("Salir (Esc / S)", UiTheme.NoteButton, actionBtnH))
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
        else if (openErrands) OpenCounterErrandsMenu();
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
                string suffix = req.State == CounterRequestState.Processing ? " (en trámite)"
                    : req.State == CounterRequestState.HeldForBoss ? " (para el Jefe)"
                    : req.State == CounterRequestState.WaitingToRecruit ? " (espera turno para reclutar)"
                    : "";
                waiting.Add((leader, suffix));
            }
        }
        foreach (var npc in counterQueue)
            if (npc && npc.Data != null && npc.Visible && guild.Adventurers.Contains(npc.Data) && !waiting.Exists(w => w.npc == npc))
                waiting.Add((npc, ""));

        GUILayout.Label($"En cola ({waiting.Count})", counterHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        if (waiting.Count == 0)
        {
            GUILayout.Label("Nadie esperando", counterSubStyle);
            return;
        }

        int shown = Mathf.Min(waiting.Count, CounterQueuePreviewLimit);
        for (int i = 0; i < shown; i++)
            GUILayout.Label($"· {waiting[i].npc.Data.ShownName}{waiting[i].suffix}", UiTheme.NoteText);
        if (waiting.Count > shown)
            GUILayout.Label($"· y {waiting.Count - shown} más", counterSubStyle);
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

        GUILayout.Label(isPartyRequest ? "Solicitud de grupo" : "Solicitud de encargo", titleStyle);
        GUILayout.Space(gap);
        GUILayout.Label($"{req.Party[0].Data.ShownName}: «Quiero registrarme para {mission.Name}»", textStyle);
        GUILayout.Space(gap * 2f);

        // The three things the Boss decides on, big: what it pays, how long they are away, how likely it goes well.
        double hours = req.Duration / Guild.HourSeconds;
        int roundedHours = Mathf.Max(1, Mathf.RoundToInt((float)hours));
        string durationText;
        if (roundedHours < 24)
            durationText = $"unas {roundedHours} h";
        else
        {
            int days = Mathf.Max(1, Mathf.RoundToInt((float)(hours / 24.0)));
            durationText = days == 1 ? "1 día" : $"{days} días";
        }
        int successPercent = Mathf.RoundToInt((float)(req.Risk.success * 100));
        int fallPercent = Mathf.RoundToInt((float)(req.Risk.fall * 100));
        int harmPercent = Mathf.RoundToInt((float)(req.Risk.death * 100));
        var successTone = successPercent >= RiskGoodSuccessPercent ? UiTheme.Tone.Good
            : successPercent < RiskPoorSuccessPercent ? UiTheme.Tone.Risk
            : UiTheme.Tone.Plain;

        GUILayout.BeginHorizontal();
        if (mission.Personal)
            UiTheme.Figure("Paga", "Nada", "viaje personal", textStyle);
        else
            UiTheme.Figure("Paga", Currency.Format(mission.Reward), $"a repartir · al gremio le quedan {Currency.Format(guild.GuildShare(mission))}", textStyle, UiTheme.Tone.Money);
        UiTheme.Figure("Vuelven en", durationText, $"misión de rango {mission.Rank}", textStyle);
        UiTheme.Figure("Éxito", $"~{successPercent} %", null, textStyle, successTone);
        GUILayout.EndHorizontal();

        UiTheme.Block("Riesgo", textStyle);
        UiTheme.Fact("Caer", $"~{fallPercent} %", textStyle, factW,
            fallPercent >= RiskHighHarmPercent ? UiTheme.Tone.Risk : UiTheme.Tone.Plain);
        UiTheme.Fact(guild.Hardcore ? "Morir" : "Herida grave", $"~{harmPercent} %", textStyle, factW,
            harmPercent >= RiskHighHarmPercent ? UiTheme.Tone.Risk : UiTheme.Tone.Plain);
        if (!mission.Personal)
            UiTheme.Fact("Poder / peligro", $"{Mathf.RoundToInt((float)req.Power)} contra ~{Mathf.RoundToInt((float)req.ShownThreat)}", textStyle, factW);
        UiTheme.Fact("Tasación", $"{Mathf.RoundToInt((float)(guild.Precision * 100))} % (qué tan fiable es este cálculo)", textStyle, factW, UiTheme.Tone.Dim);

        UiTheme.Block(isPartyRequest ? $"Grupo ({req.Party.Count})" : "Aventurero", textStyle);
        float rankW = Mathf.Round(RequestMemberRankWidth * s);
        float hungerW = Mathf.Round(RequestMemberHungerWidth * s);
        foreach (var npc in req.Party)
        {
            var a = npc.Data;
            GUILayout.BeginHorizontal();
            UiTheme.Cell(SpanishText.Polish(a.ShownName), textStyle, bold: true);
            UiTheme.Cell($"rango {a.Rank} · nv {a.Level}", textStyle, UiTheme.Tone.Plain, rankW);
            UiTheme.Cell(WeaponName(a), textStyle);
            UiTheme.Cell($"hambre {Mathf.RoundToInt((float)a.Hunger)} %", textStyle, UiTheme.Tone.Dim, hungerW, TextAnchor.UpperRight);
            GUILayout.EndHorizontal();
        }

        int leaderRelation = req.Party[0].Data?.BossRelation ?? 0;
        if (leaderRelation != 0 || req.HeldReason != null || req.Resisted)
        {
            UiTheme.Block("Avisos", textStyle);
            if (leaderRelation != 0)
                UiTheme.Fact("Relación con el Jefe", leaderRelation.ToString(), textStyle, factW,
                    leaderRelation > 0 ? UiTheme.Tone.Good : UiTheme.Tone.Risk);
            if (req.HeldReason != null)
                UiTheme.Fact("La recepcionista la guardó", req.HeldReason, textStyle, factW);
            if (req.Resisted)
                GUILayout.Label("«Quiero ir solo»", headingStyle);
        }
        bool canWait = CanWaitForOneMore(req);
        // The wait button is always there; when it cannot be used, or will not act at once, the note says why.
        string waitWhy = mission.IsAscension ? "Un ascenso sale con quienes se anotaron: no puede sumar a nadie"
            : req.Party.Count >= Mission.MaxParty ? $"El grupo ya está completo ({Mission.MaxParty}): no puede sumar a nadie"
            : party.Count > 0 ? "Otro grupo está reclutando: si le pedís uno más, este espera su turno y después lo busca"
            : null;
        GUILayout.Space(gap * 2f);

        string approveLabel = req.Resisted ? "Dejarlo ir solo (E)" : "Aprobar (E)";
        string waitLabel = req.Resisted ? "Exigir compañía (R)" : "Esperar a uno más (R)";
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
        if (UiTheme.FitButton("Rechazar (Q)", buttonStyle, btnH)) reject = true;
        GUILayout.EndHorizontal();
        // Why a button is off, or what it will do, right under the row.
        if (belowMinParty)
            UiTheme.Note($"No se puede aprobar: este encargo pide al menos {mission.MinParty}", textStyle, UiTheme.Tone.Risk);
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
        string kind = resale != null ? "casa en reventa" : "para casa";
        float gap = Mathf.Round(4f * UiTheme.Scale);

        GUILayout.Label("Solicitud de parcela", titleStyle);
        GUILayout.Space(gap);
        GUILayout.Label($"{SpanishText.Polish(a.ShownName)} quiere comprar una parcela", textStyle);
        GUILayout.Space(gap * 2f);
        GUILayout.BeginHorizontal();
        UiTheme.Figure("Parcela", $"N.º {req.PlotId + 1}", $"{DisplayText.Of(plot.District)} · {kind}", textStyle);
        UiTheme.Figure("Precio", Currency.Format(price), null, textStyle, UiTheme.Tone.Money);
        UiTheme.Figure($"Tiene {a.ShownName}", Currency.Format(a.Copper), null, textStyle, UiTheme.Tone.Money);
        GUILayout.EndHorizontal();
        GUILayout.Space(gap * 2f);

        float btnH = Mathf.Round(BossButtonHeight * UiTheme.Scale);
        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton("Vender (E)", buttonStyle, btnH)) sell = true;
        GUI.enabled = !req.PlotNoOtherLeft;
        if (UiTheme.FitButton("Que pida otra (R)", buttonStyle, btnH) && !req.PlotNoOtherLeft) another = true;
        GUI.enabled = true;
        if (UiTheme.FitButton("Cancelar (Q)", buttonStyle, btnH)) cancel = true;
        GUILayout.EndHorizontal();
        if (req.PlotNoOtherLeft)
            UiTheme.Note("No puede pedir otra: no puede pagar otra parcela libre", textStyle);
    }

    // The piece asked for and what the asker wears there now.
    void DrawTradeArmour(TradeOffer offer)
    {
        var piece = offer.Armour;
        var worn = offer.Adventurer.Armour[(int)piece.Slot];
        UiTheme.Block(GearText.SlotName(piece.Slot), noteTextStyle);
        UiTheme.Cell($"{GearText.Name(piece)} · {DisplayText.Of(piece.Rarity)}", noteTextStyle, bold: true);
        UiTheme.Note(GearText.BaseStatLine(piece), noteTextStyle);
        UiTheme.Note(worn == null ? "Ahora no lleva nada ahí." : $"Reemplaza: {GearText.Name(worn)} ({GearText.BaseStatLine(worn)}).", noteTextStyle);
        UiTheme.Note(offer.FromStorage ? "Sale del almacén." : $"Se le pide a la Corona, que se lleva {Currency.Format(Guild.ArmourCrownCost(piece))}.", noteTextStyle);
    }

    void DrawTradeRequestContent(CounterRequest req, out bool accept, out bool refuse)
    {
        accept = refuse = false;
        var offer = req.Offer;
        float s = UiTheme.Scale;
        float gap = Mathf.Round(4f * s);

        GUILayout.Label(offer.Selling ? "Venta" : "Compra", noteTitleStyle);
        GUILayout.Space(gap);
        GUILayout.Label($"{SpanishText.Polish(offer.Adventurer.ShownName)} quiere {(offer.Selling ? "venderte" : "comprar")} {TradeItems(offer)}", noteTextStyle);
        GUILayout.Space(gap * 2f);
        GUILayout.BeginHorizontal();
        UiTheme.Figure("Precio total", Currency.Format(offer.Price), null, noteTextStyle, UiTheme.Tone.Money);
        if (offer.Selling)
            UiTheme.Figure("Almacén", $"{guild.StockUnits} de {Guild.StockCapacity}", "unidades guardadas", noteTextStyle);
        GUILayout.EndHorizontal();

        if (offer.Armour != null) DrawTradeArmour(offer);
        else UiTheme.Block("Por unidad", noteTextStyle);
        foreach (var (id, units) in offer.Items)
        {
            if (!(guild.Story.FindResource(id) is Resource r)) continue;
            guild.Stock.TryGetValue(id, out int stored);
            int each = offer.Selling ? guild.BuyPrice(r) : offer.Price / System.Math.Max(1, units);
            GUILayout.BeginHorizontal();
            UiTheme.InlineIcon(GearIcons.OfResource(id));
            UiTheme.Cell(Capital(r.Units), noteTextStyle, bold: true);
            UiTheme.Cell($"{Currency.Format(each)} c/u", noteTextStyle, UiTheme.Tone.Money, Mathf.Round(TradeEachWidth * s), TextAnchor.UpperRight);
            UiTheme.Cell($"Corona hoy {Currency.Format(guild.PriceToday(r))}", noteTextStyle, UiTheme.Tone.Dim, Mathf.Round(TradeCrownWidth * s), TextAnchor.UpperRight);
            UiTheme.Cell(offer.Selling ? $"tenés {stored}" : $"almacén {stored}", noteTextStyle, UiTheme.Tone.Dim, Mathf.Round(TradeStoredWidth * s), TextAnchor.UpperRight);
            GUILayout.EndHorizontal();
            if (!offer.Selling)
            {
                int fromStock = guild.FromStock(id, units), fromCrown = units - fromStock;
                UiTheme.Note(fromCrown == 0 ? $"Salen las {units} del almacén."
                    : fromStock == 0 ? $"El almacén no tiene: las {units} se le piden a la Corona."
                    : $"Salen {fromStock} del almacén y {fromCrown} se le piden a la Corona.", noteTextStyle);
            }
        }
        string blocker = guild.TradeBlocker(offer);
        GUILayout.Space(gap * 2f);

        float btnH = Mathf.Round(BossButtonHeight * UiTheme.Scale);
        GUILayout.BeginHorizontal();
        GUI.enabled = blocker == null;
        if (UiTheme.FitButton("Aceptar (E)", noteButtonStyle, btnH) && blocker == null) accept = true;
        GUI.enabled = true;
        if (UiTheme.FitButton("Rechazar (Q)", noteButtonStyle, btnH)) refuse = true;
        GUILayout.EndHorizontal();
        if (blocker != null)
            UiTheme.Note($"No se puede aceptar: {blocker}", noteTextStyle, UiTheme.Tone.Risk);
    }
}
