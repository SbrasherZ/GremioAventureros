using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using State = AdventurerNpc.State;

// Boss-led outings ("Salir en persona", key O): pick an available dungeon contract and two idle adventurers to prepare the
// outing, then walk out through the open guild gate to authorize, save, and load the arena; settle the outcome and elapsed
// real seconds on return.
public partial class GuildBootstrap
{
    static int[] outingPartyIndices;

    public Outing PreparedOuting { get; private set; }
    public string RequestedSceneForTest { get; private set; }
    public bool ReturnSummaryOpen { get; private set; }
    public bool ReturnSummaryHasCrownBlock { get; private set; }
    public string ReturnSummaryText { get; private set; }

    bool showOuting;
    Mission outingMission;
    Mission hoveredOutingErrand;
    Mission pendingHoverOutingErrand;
    readonly List<AdventurerNpc> outingPicked = new List<AdventurerNpc>();
    int outingCursor;
    Vector2 outingScroll;

    string returnTitle;
    string returnHaulHeading = "";
    readonly List<string> returnGoalLines = new List<string>();
    readonly List<string> returnCompanionLines = new List<string>();
    readonly List<string> returnHaulLines = new List<string>();
    readonly List<string> returnCrownLines = new List<string>();

    public void DismissReturnSummaryForTest() => CloseReturnSummary();

    public bool IsPreparedForOuting(Adventurer a) =>
        a != null && PreparedOuting?.Party != null && Array.IndexOf(PreparedOuting.Party, a) >= 0;

    public void PrepareOutingForTest(Mission mission, AdventurerNpc first = null, AdventurerNpc second = null, AdventurerNpc third = null)
    {
        outingMission = mission;
        outingPicked.Clear();
        if (first) outingPicked.Add(first);
        if (second) outingPicked.Add(second);
        if (third) outingPicked.Add(third);
        ConfirmOuting();
    }

    // An errand or Boss dungeon can be entered solo or with up to OutingTuning.PartySize companions (respecting MinParty).
    static bool HasValidOutingPartyCount(Mission m, int companionCount) =>
        m != null && companionCount >= Math.Max(0, m.MinParty - 1)
        && companionCount <= OutingTuning.PartySize;

    static string FormatPartyNames(Adventurer[] members)
    {
        if (members == null || members.Length == 0) return Loc.T("solo", "solo");
        if (members.Length == 1) return members[0]?.ShownName ?? "";
        if (members.Length == 2) return $"{members[0]?.ShownName}{Loc.T(" y ", " and ")}{members[1]?.ShownName}";
        return string.Join(", ", members.Select(a => a?.ShownName ?? ""));
    }

    static string OutingErrandRowText(Mission m)
    {
        string dist = m.Errand != null ? $" · {DisplayText.Of(m.Errand.Distance)} ({ErrandTuning.DistanceHours(m.Errand.Distance)} h)" : ""; // the hours the guild lives meanwhile
        string night = m.Night ? Loc.T(" · Noche", " · Night") : "";
        return $"[{m.Rank}] {m.Name} · {Currency.Format(m.Reward)}{dist}{night}";
    }

    Outing BuildGuildOuting(Mission mission, Adventurer[] partyData)
    {
        Errand errandCopy = null;
        if (mission?.Errand != null)
        {
            errandCopy = ErrandRunRules.Copy(mission.Errand);
            errandCopy.Reward = mission.Reward;
            // Suspects are not saved with the board; take them back from the template so a loaded investigation still has them.
            if ((errandCopy.Suspects == null || errandCopy.Suspects.Count == 0) && ArenaBootstrap.GetErrandLibrary().FindTemplate(errandCopy.TemplateId) is ErrandTemplate tpl)
                errandCopy.Suspects = tpl.Suspects;
        }
        return new Outing(mission, partyData ?? Array.Empty<Adventurer>(), mission is { IsDungeon: true } ? mission.DungeonSeed : rng.Next())
        {
            Errand = errandCopy,
            IsTest = false,
            Rain = Mathf.Clamp01((float)guild.RainStrength),
            Storm = guild.Weather == Weather.Storm,
            Kingdom = guild.Kingdom,
            HasAxe = guild.PlayerHasAxe,
        };
    }

    float cancelOutingUntil; // an adventurer's second O within this time calls the prepared outing off

    bool OutingPanelOpen(Keyboard keyboard)
    {
        if (keyboard.oKey.wasPressedThisFrame && AdventurerMode && !OtherGuildMenuOpen && !showFaceGestures)
        {
            if (PreparedOuting != null)
            {
                // Twice, so a slip does not send the group home: he has no outing panel to cancel it from.
                if (Time.unscaledTime < cancelOutingUntil) { CancelPreparedOuting(); ShowFloatingNote(Loc.T("Salida cancelada: el papel vuelve al tablón", "Outing called off: the paper goes back to the board")); }
                else
                {
                    cancelOutingUntil = Time.unscaledTime + FloatingNoteSeconds;
                    ShowFloatingNote(Loc.T($"«{PreparedOuting.Mission?.Name}» está lista: sal por el portón, o pulsa O otra vez para cancelarla", $"\"{PreparedOuting.Mission?.Name}\" is ready: leave by the gate, or press O again to call it off"));
                }
                return true;
            }
            ShowFloatingNote(Loc.T(
                "Como aventurero, toma una mazmorra o encargo directamente en el tablón de contratos del salón",
                "As an adventurer, take a dungeon or errand directly from the hall's contract board"));
            return true;
        }
        // Not over another menu (the log aside, which it replaces): closing it would lock the cursor inside that one.
        if (keyboard.oKey.wasPressedThisFrame && BossRole && (showOuting || showLog || (!OtherGuildMenuOpen && !showFaceGestures)))
        {
            if (showOuting) CloseOutingPanel();
            else OpenOutingPanel();
            return true;
        }
        if (!showOuting) return false;
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseOutingPanel();
            return true;
        }
        OutingKeys(keyboard);
        return true;
    }

    void OpenOutingPanel()
    {
        showOuting = true;
        showReports = showWall = showTown = showLog = false;
        if (building) SetBuildMode(false);
        outingCursor = 0;
        hoveredOutingErrand = pendingHoverOutingErrand = null;
        outingPicked.Clear();
        var missions = AvailableOutingMissions();
        if (PreparedOuting != null && missions.Contains(PreparedOuting.Mission))
        {
            outingMission = PreparedOuting.Mission;
            var idle = IdleNpcsInHall();
            if (PreparedOuting.Party != null)
                foreach (var member in PreparedOuting.Party)
                {
                    var npc = idle.Find(n => n.Data == member);
                    if (npc && OutingRules.CanJoin(npc.Data, outingMission, guild)) outingPicked.Add(npc);
                }
        }
        else
        {
            outingMission = missions.Count > 0 ? missions[0] : null;
        }
        Cursor.lockState = CursorLockMode.None;
    }

    void CloseOutingPanel()
    {
        showOuting = false;
        hoveredOutingErrand = pendingHoverOutingErrand = null;
        Cursor.lockState = chatOpen || OtherGuildMenuOpen || showFaceGestures ? CursorLockMode.None : CursorLockMode.Locked;
    }

    List<Mission> AvailableOutingDungeons()
    {
        var list = guild.Board.FindAll(m => m.IsDungeon && !m.IsAscension && guild.Available(m));
        if (PreparedOuting?.Mission is Mission prep && prep.IsDungeon && !prep.IsAscension
            && IsMissionActive(prep) && IsMissionTimeOpen(prep) && !list.Contains(prep))
            list.Insert(0, prep);
        return list;
    }

    List<(Mission mission, string reason)> UnavailableOutingDungeons(IReadOnlyCollection<Mission> available)
    {
        var result = new List<(Mission, string)>();
        int nightHour = Guild.PhaseHours[(int)DayPhase.Night];
        foreach (var m in guild.Board)
        {
            if (m == null || !m.IsDungeon || m.IsAscension || available.Contains(m)) continue;
            if (m.Night && !guild.IsNight)
                result.Add((m, Loc.IsEnglish ? $"opens at {nightHour:00}:00" : $"abre a las {nightHour:00}:00"));
            else if (guild.Reserved.Contains(m))
                result.Add((m, Loc.T("pedida en el mostrador", "requested at counter")));
        }
        foreach (var m in guild.Reserved)
        {
            if (m == null || !m.IsDungeon || m.IsAscension || available.Contains(m)) continue;
            if (PreparedOuting?.Mission == m || result.Exists(x => x.Item1 == m)) continue;
            bool atCounter = counterRequests.Exists(r => IsMissionRequest(r) && r.Mission == m);
            bool forming = party.Count > 0 && partyMission == m;
            if (atCounter || forming)
            {
                string why = atCounter
                    ? Loc.T("pedida en el mostrador · recházala allí para liberarla", "requested at counter · decline there to free it")
                    : Loc.T("un grupo está reclutando para ella en el salón", "a party is recruiting for it in the hall");
                result.Add((m, why));
            }
        }
        return result;
    }

    List<Mission> AvailableOutingErrands()
    {
        var list = guild.Board.FindAll(m => ErrandBoardTuning.IsPlayableErrand(m) && guild.Available(m));
        if (PreparedOuting?.Mission is Mission prep && ErrandBoardTuning.IsPlayableErrand(prep)
            && IsMissionActive(prep) && IsMissionTimeOpen(prep) && !list.Contains(prep))
            list.Insert(0, prep);
        return list;
    }

    List<Mission> AvailableOutingMissions()
    {
        var list = AvailableOutingDungeons();
        list.AddRange(AvailableOutingErrands());
        return list;
    }

    List<AdventurerNpc> IdleNpcsInHall() =>
        NpcsThisFrame()
            .Where(n => n && n.Current is State.Idle or State.Chatting)
            .OrderBy(n => guild.Adventurers.IndexOf(n.Data))
            .ToList();

    static string OutingBlockText(OutingBlock block) => block switch
    {
        OutingBlock.Viewer => Loc.T("es de un espectador", "belongs to a viewer"),
        OutingBlock.UnskilledClass => Loc.T("clase sin habilidades todavía", "class has no skills yet"),
        OutingBlock.Rank => Loc.T("rango insuficiente", "rank too low"),
        OutingBlock.NoClass => Loc.T("sin clase todavía", "no class verified yet"),
        OutingBlock.Injured => Loc.T("con heridas graves", "badly injured"),
        _ => "",
    };

    void SelectOutingMission(Mission m)
    {
        outingMission = m;
        outingPicked.RemoveAll(n => !n || n.Current is not (State.Idle or State.Chatting) || !OutingRules.CanJoin(n.Data, m, guild));
    }

    // The one chosen went (a group took it, dawn ran it out): the first comes in its place, but not under a click or an Enter meant for the other.
    void KeepOutingMission(List<Mission> missions)
    {
        if (outingMission != null && missions.Contains(outingMission)) return;
        if (outingMission != null) HudKit.Settle();
        SelectOutingMission(missions.Count > 0 ? missions[0] : null);
    }

    void ToggleOutingPick(AdventurerNpc npc)
    {
        if (outingPicked.Contains(npc)) { outingPicked.Remove(npc); return; }
        if (outingPicked.Count < OutingTuning.PartySize) outingPicked.Add(npc);
    }

    void OutingKeys(Keyboard keyboard)
    {
        if (PreparedOuting != null && (keyboard.deleteKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame))
        {
            CancelPreparedOuting();
            return;
        }

        var missions = AvailableOutingMissions();
        KeepOutingMission(missions);

        var idle = IdleNpcsInHall();
        var eligible = outingMission == null
            ? new List<AdventurerNpc>()
            : idle.FindAll(n => OutingRules.CanJoin(n.Data, outingMission, guild) && !InAnyParty(n));

        bool canConfirm = outingMission != null && HasValidOutingPartyCount(outingMission, outingPicked.Count);
        int confirmRow = missions.Count + eligible.Count;
        int cancelRow = confirmRow + (canConfirm ? 1 : 0);
        int totalRows = cancelRow + (PreparedOuting != null ? 1 : 0);
        if (totalRows == 0) { outingCursor = 0; return; }

        int step = keyboard.downArrowKey.wasPressedThisFrame ? 1 : keyboard.upArrowKey.wasPressedThisFrame ? -1 : 0;
        if (step != 0) outingCursor = (outingCursor + step + totalRows) % totalRows;
        else outingCursor = Mathf.Clamp(outingCursor, 0, totalRows - 1);

        bool space = keyboard.spaceKey.wasPressedThisFrame;
        bool enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
        if (!space && !enter || HudKit.Settling) return;

        if (PreparedOuting != null && outingCursor == cancelRow)
        {
            CancelPreparedOuting();
            return;
        }
        if (enter && canConfirm && outingCursor >= missions.Count)
        {
            ConfirmOuting();
            return;
        }
        if (outingCursor < missions.Count)
        {
            SelectOutingMission(missions[outingCursor]);
        }
        else if (outingCursor < missions.Count + eligible.Count)
        {
            ToggleOutingPick(eligible[outingCursor - missions.Count]);
        }
        else if (canConfirm)
        {
            ConfirmOuting();
        }
    }

    void DrawOuting()
    {
        float panelW = Mathf.Min(460f * UiTheme.Scale, Screen.width * 0.42f);
        float textW = panelW - UiTheme.Window.padding.horizontal;
        Color prevColor = GUI.contentColor;
        GUILayout.Label(Loc.T("Salir en persona", "Head Out"), UiTheme.WindowTitle, GUILayout.Width(textW));
        if (PreparedOuting != null)
        {
            GUI.contentColor = UiTheme.AccentColor;
            GUILayout.Label(
                Loc.IsEnglish
                    ? $"Ready to depart: {FormatPartyNames(PreparedOuting.Party)} → {PreparedOuting.Mission.Name}"
                    : $"Grupo actual en escolta: {FormatPartyNames(PreparedOuting.Party)} → {PreparedOuting.Mission.Name}",
                UiTheme.WindowText, GUILayout.Width(textW - 20f));
            GUI.contentColor = prevColor;
        }
        var dungeons = AvailableOutingDungeons();
        var blockedDungeons = UnavailableOutingDungeons(dungeons);
        var errands = AvailableOutingErrands();
        var missions = new List<Mission>(dungeons.Count + errands.Count);
        missions.AddRange(dungeons);
        missions.AddRange(errands);
        KeepOutingMission(missions);
        if (Event.current.type == EventType.Layout && hoveredOutingErrand != null && !errands.Contains(hoveredOutingErrand))
            hoveredOutingErrand = null;

        var idle = IdleNpcsInHall();
        outingPicked.RemoveAll(n => !n || n.Current is not (State.Idle or State.Chatting) || outingMission == null || !OutingRules.CanJoin(n.Data, outingMission, guild));
        var eligible = outingMission == null
            ? new List<AdventurerNpc>()
            : idle.FindAll(n => OutingRules.CanJoin(n.Data, outingMission, guild) && !InAnyParty(n));

        bool canConfirm = outingMission != null && HasValidOutingPartyCount(outingMission, outingPicked.Count);
        int confirmRow = missions.Count + eligible.Count;
        int cancelRow = confirmRow + (canConfirm ? 1 : 0);
        int totalRows = cancelRow + (PreparedOuting != null ? 1 : 0);
        outingCursor = totalRows > 0 ? Mathf.Clamp(outingCursor, 0, totalRows - 1) : 0;

        if (Event.current.type == EventType.Repaint) pendingHoverOutingErrand = null;

        outingScroll = GUILayout.BeginScrollView(outingScroll);
        GUILayout.Label(Loc.T("Contratos de mazmorra:", "Dungeon contracts:"), UiTheme.WindowText, GUILayout.Width(textW - 20f));
        if (dungeons.Count == 0 && blockedDungeons.Count == 0)
        {
            UiTheme.Note(Loc.T(
                "No quedan mazmorras libres en esta franja (llegan más contratos en la siguiente tanda del día).",
                "No free dungeons in this time slot (new contracts arrive in the next wave today)."),
                UiTheme.WindowText);
        }
        else
        {
            for (int i = 0; i < dungeons.Count; i++)
            {
                var m = dungeons[i];
                bool selected = m == outingMission;
                bool focused = outingCursor == i;
                GUI.contentColor = (selected || focused) ? UiTheme.AccentColor : prevColor;
                string mark = (focused ? "> " : "  ") + (selected ? "● " : "○ ");
                if (CoinIcons.LayoutButton($"{mark}[{m.Rank}] {m.Name} · {Currency.Format(m.Reward)}", UiTheme.Button, GUILayout.Width(textW - 16f)))
                {
                    outingCursor = i;
                    SelectOutingMission(m);
                }
                GUI.contentColor = prevColor;
            }
            for (int k = 0; k < blockedDungeons.Count; k++)
            {
                var (bm, why) = blockedDungeons[k];
                GUI.enabled = false;
                CoinIcons.LayoutButton($"    [{bm.Rank}] {bm.Name} · {Currency.Format(bm.Reward)} ({why})", UiTheme.ButtonOff, GUILayout.Width(textW - 16f));
                GUI.enabled = true;
            }
        }

        if (missions.Count == 0)
        {
            GUILayout.Space(6);
            GUILayout.Label(Loc.T("No hay mazmorras ni encargos disponibles ahora en el tablón.", "No dungeons or errands currently available on the board."), UiTheme.WindowText, GUILayout.Width(textW - 20f));
        }
        else
        {
            if (errands.Count > 0)
            {
                GUILayout.Space(6);
                GUILayout.Label(Loc.T("Encargos:", "Errands:"), UiTheme.WindowText, GUILayout.Width(textW - 20f));
                for (int j = 0; j < errands.Count; j++)
                {
                    int i = dungeons.Count + j;
                    var m = errands[j];
                    bool selected = m == outingMission;
                    bool focused = outingCursor == i;
                    GUI.contentColor = (selected || focused) ? UiTheme.AccentColor : prevColor;
                    string mark = (focused ? "> " : "  ") + (selected ? "● " : "○ ");
                    if (CoinIcons.LayoutButton($"{mark}{OutingErrandRowText(m)}", UiTheme.Button, GUILayout.Width(textW - 16f)))
                    {
                        outingCursor = i;
                        SelectOutingMission(m);
                    }
                    if (Event.current.type == EventType.Repaint && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
                        pendingHoverOutingErrand = m;
                    GUI.contentColor = prevColor;
                }
            }

            var posterMission = hoveredOutingErrand != null && hoveredOutingErrand.Errand != null
                ? hoveredOutingErrand
                : (outingMission?.Errand != null ? outingMission : null);
            if (posterMission?.Errand is Errand posterErrand)
            {
                GUILayout.Space(6);
                GUILayout.BeginVertical(UiTheme.NoteBox, GUILayout.Width(textW - 16f));
                GUILayout.Label(posterErrand.Title ?? posterMission.Name ?? Loc.T("Encargo", "Errand"), UiTheme.NoteTitle, GUILayout.Width(textW - 36f));
                if (!string.IsNullOrWhiteSpace(posterErrand.Body))
                    GUILayout.Label(posterErrand.Body, UiTheme.NoteText, GUILayout.Width(textW - 36f));
                if (!string.IsNullOrWhiteSpace(posterErrand.SignerName))
                    GUILayout.Label($"— {posterErrand.SignerName}", UiTheme.NoteText, GUILayout.Width(textW - 36f));
                GUILayout.EndVertical();
            }

            GUILayout.Space(6);
            int minCompanions = outingMission != null ? Math.Max(0, outingMission.MinParty - 1) : 0;
            string pickPrompt = minCompanions <= 0
                ? (Loc.IsEnglish
                    ? $"Adventurers in the hall (optional, up to {OutingTuning.PartySize}: {outingPicked.Count}/{OutingTuning.PartySize}):"
                    : $"Aventureros en el salón (opcional, hasta {OutingTuning.PartySize}: {outingPicked.Count}/{OutingTuning.PartySize}):")
                : (Loc.IsEnglish
                    ? $"Adventurers in the hall ({minCompanions}–{OutingTuning.PartySize}: {outingPicked.Count}/{OutingTuning.PartySize}):"
                    : $"Aventureros en el salón ({minCompanions} a {OutingTuning.PartySize}: {outingPicked.Count}/{OutingTuning.PartySize}):");
            GUILayout.Label(pickPrompt, UiTheme.WindowText, GUILayout.Width(textW - 20f));
            if (idle.Count == 0)
            {
                GUILayout.Label(Loc.T("No hay aventureros descansando en el salón.", "No adventurers resting in the hall."), UiTheme.WindowText, GUILayout.Width(textW - 20f));
            }
            else
            {
                int eligibleIdx = 0;
                foreach (var npc in idle)
                {
                    var a = npc.Data;
                    var block = OutingRules.BlockReason(a, outingMission, guild);
                    string info = Loc.IsEnglish
                        ? $"{a.ShownName} · {DisplayText.ClassOf(a)} {a.Rank}·Lv {a.Level}"
                        : $"{SpanishText.Polish(a.ShownName)} · {DisplayText.ClassOf(a)} {a.Rank}·nv {a.Level}";
                    if (block != OutingBlock.None)
                    {
                        GUI.enabled = false;
                        GUILayout.Button($"    {info} ({OutingBlockText(block)})", UiTheme.ButtonOff, GUILayout.Width(textW - 16f));
                        GUI.enabled = true;
                        continue;
                    }
                    int row = missions.Count + eligibleIdx++;
                    bool picked = outingPicked.Contains(npc);
                    bool focused = outingCursor == row;
                    GUI.contentColor = (picked || focused) ? UiTheme.AccentColor : prevColor;
                    string prefix = (focused ? "> " : "  ") + (picked ? "[✓] " : "[ ] ");
                    if (GUILayout.Button($"{prefix}{info}", UiTheme.Button, GUILayout.Width(textW - 16f)))
                    {
                        outingCursor = row;
                        ToggleOutingPick(npc);
                    }
                    GUI.contentColor = prevColor;
                }
            }
        }
        GUILayout.EndScrollView();

        if (Event.current.type == EventType.Repaint)
            hoveredOutingErrand = pendingHoverOutingErrand;

        GUILayout.Space(6);
        GUI.enabled = canConfirm;
        bool confirmFocused = canConfirm && outingCursor == confirmRow;
        GUI.contentColor = confirmFocused ? UiTheme.AccentColor : prevColor;
        if (GUILayout.Button($"{(confirmFocused ? "> " : "")}{Loc.T("Preparar salida (Enter)", "Prepare outing (Enter)")}", canConfirm ? UiTheme.Button : UiTheme.ButtonOff, GUILayout.Width(textW - 16f)) && !HudKit.Settling)
            ConfirmOuting();
        GUI.contentColor = prevColor;
        GUI.enabled = true;
        if (PreparedOuting != null)
        {
            bool cancelFocused = outingCursor == cancelRow;
            GUI.contentColor = cancelFocused ? UiTheme.AccentColor : prevColor;
            if (GUILayout.Button($"{(cancelFocused ? "> " : "")}{Loc.T("Cancelar misión preparada (Supr)", "Cancel prepared outing (Del)")}", UiTheme.Button, GUILayout.Width(textW - 16f)))
                CancelPreparedOuting();
            GUI.contentColor = prevColor;
        }
        GUILayout.Label(Loc.T("O o Esc: cerrar", "O or Esc: close"), UiTheme.WindowSmall, GUILayout.Width(textW));
    }

    void ReleasePreparedEscorts()
    {
        if (AdventurerMode && playerAvatar) playerAvatar.Rest();
        if (PreparedOuting?.Party == null) return;
        var allNpcs = NpcsThisFrame();
        foreach (var member in PreparedOuting.Party)
        {
            var npc = Array.Find(allNpcs, n => n && n.Data == member);
            if (npc && npc.Current == State.Escorting) npc.StopEscort();
        }
    }

    // Leaving the hall by another way (the arena, the gate): a prepared outing does not survive it, so it is said.
    void CallOffPreparedOuting()
    {
        if (PreparedOuting == null) return;
        CancelPreparedOuting();
        ShowFloatingNote(Loc.T("Salida cancelada: el papel vuelve al tablón", "Outing called off: the paper goes back to the board"));
    }

    void CancelPreparedOuting()
    {
        if (PreparedOuting == null) return;
        var mission = PreparedOuting.Mission;
        ReleasePreparedEscorts();
        PreparedOuting = null;
        cancelOutingUntil = 0f;
        inviteMission = null;
        ReturnMissionToBoard(mission);
        outingPicked.Clear();
        CloseOutingPanel();
        Log("Misión preparada cancelada");
    }

    void ConfirmOuting()
    {
        bool samePrepared = PreparedOuting != null && PreparedOuting.Mission == outingMission;
        if (outingMission == null
            || (!samePrepared && (!guild.Board.Contains(outingMission) || !guild.Available(outingMission)))
            || (samePrepared && (!IsMissionActive(outingMission) || !IsMissionTimeOpen(outingMission))))
            return;
        if (!HasValidOutingPartyCount(outingMission, outingPicked.Count)) return;
        for (int i = 0; i < outingPicked.Count; i++)
            for (int j = i + 1; j < outingPicked.Count; j++)
                if (outingPicked[i] == outingPicked[j]) return;
        foreach (var npc in outingPicked)
            if (!npc || npc.Current is not (State.Idle or State.Chatting) || !OutingRules.CanJoin(npc.Data, outingMission, guild) || InAnyParty(npc)) return;

        if (PreparedOuting != null && PreparedOuting.Mission != outingMission)
            ReturnMissionToBoard(PreparedOuting.Mission);
        if (!samePrepared)
            ReserveMission(outingMission);
        ReleasePreparedEscorts();
        var partyData = outingPicked.ConvertAll(n => n.Data).ToArray();
        PreparedOuting = BuildGuildOuting(outingMission, partyData);
        for (int i = 0; i < outingPicked.Count; i++)
            outingPicked[i].StartEscort(i);
        CloseOutingPanel();
        Log($"Misión lista: {outingMission.Name} · sal por el portón");
    }

    void StartPreparedOuting()
    {
        var outing = PreparedOuting;
        if (outing == null) return;
        if (guild.ClassPending) { ShowFloatingNote("Primero verifica tu clase en el Cristal de vocación"); return; }
        CloseCounterModeImmediate();
        var mission = outing.Mission;
        var partyMembers = outing.Party ?? Array.Empty<Adventurer>();
        if (mission == null || !IsMissionActive(mission) || !IsMissionTimeOpen(mission) || !HasValidOutingPartyCount(mission, partyMembers.Length))
        {
            ReleasePreparedEscorts();
            PreparedOuting = null;
            ReturnMissionToBoard(mission);
            ShowFloatingNote(AdventurerMode
                ? "La misión preparada ya no está disponible; toma otra del tablón"
                : "La misión preparada ya no está disponible; elige otra (tecla O)");
            return;
        }

        var allNpcs = NpcsThisFrame();
        var departing = new List<AdventurerNpc>(partyMembers.Length);
        foreach (var member in partyMembers)
        {
            var npc = Array.Find(allNpcs, n => n && n.Data == member);
            if (!npc || npc.Current is not (State.Escorting or State.Idle or State.Chatting) || !OutingRules.CanJoin(npc.Data, mission, guild))
            {
                ReleasePreparedEscorts();
                PreparedOuting = null;
                ReturnMissionToBoard(mission);
                ShowFloatingNote(AdventurerMode
                    ? "Los aventureros elegidos ya no están listos; arma otro grupo desde el tablón"
                    : "Los aventureros elegidos ya no están listos; elige otra vez (tecla O)");
                return;
            }
            departing.Add(npc);
        }

        if (guild.IsBloodMoon && mission.IsDungeon && !mission.BloodMoon) // the moon they leave under counts, not the one they prepared under
        {
            guild.EmpowerForBloodMoon(mission);
            outing = BuildGuildOuting(mission, partyMembers);
        }
        if (!SavedForSure()) return;
        bool isErrand = ErrandBoardTuning.IsPlayableErrand(mission);
        DisbandMissionRequests(mission, isErrand ? "el Jefe tomó el encargo" : "el Jefe tomó la mazmorra");

        // With nobody to carry it, the paper stays reserved, so a save made mid-errand still has it.
        if (departing.Count > 0)
        {
            guild.Authorize(departing[0].Data, mission);
            guild.ReleaseReserved(mission);
        }
        RefreshBoards();
        // Escorts are assumed to follow through the gate with the Boss; no waiting for stragglers.
        // Depart sets npc.Mission so Save() writes mission back into data.Board as in-flight: quitting mid-fight equals abandoning.
        foreach (var npc in departing)
            npc.Depart(mission, 60f, departing);

        outingPartyIndices = new int[departing.Count];
        for (int i = 0; i < departing.Count; i++)
            outingPartyIndices[i] = guild.Adventurers.IndexOf(departing[i].Data);
        Outing.Current = outing;
        PreparedOuting = null;
        Save();
        RequestedSceneForTest = ArenaBootstrap.SceneName;
        string title = string.IsNullOrWhiteSpace(outing.Mission?.Name) ? (isErrand ? "Encargo" : "Mazmorra") : outing.Mission.Name;
        ArenaBootstrap.BossGear = guild.PlayerGear;
        ArenaBootstrap.BossGuild = guild;
        ArenaBootstrap.BossLook = guild.PlayerLook;
        ArenaBootstrap.BossStats = guild.PlayerStats;
        ArenaBootstrap.BossClass = guild.PlayerClass;
        ArenaBootstrap.BossSkillPicks = guild.ClassPending ? null : guild.PlayerSkillPicks.ToArray();
        ArenaBootstrap.BossPassives = guild.PlayerPassives.Ranks();
        ArenaBootstrap.BossKingdom = guild.Kingdom;
        ArenaBootstrap.BossPlateName = AdventurerMode ? guild.PlayerAdventurer.ShownName : null;
        ArenaBootstrap.BossGatheringExperience = guild.ActivePlayerJobExperience(GatherJob.Miner);
        ArenaBootstrap.BossWoodcuttingExperience = guild.ActivePlayerJobExperience(GatherJob.Woodcutter);
        SceneSwitch.Load(ArenaBootstrap.SceneName, ArenaBootstrap.Boot, title,
            isErrand ? Loc.T("Preparando el bosque…", "Preparing the forest…") : Loc.T("Preparando la mazmorra…", "Preparing the dungeon…"));
    }

    // The player's combat experience (kills in the arena, the contract bonus): logs it and the level-ups; saves only when asked,
    // so the contract bonus does not save in the middle of settling the outing.
    void CollectBossExperience(int amount, bool save = true)
    {
        if (amount <= 0) return;
        int levels = guild.GainPlayerExperience(amount);
        string label = AdventurerMode ? $"Experiencia de {guild.PlayerAdventurer.ShownName}" : "Experiencia del Jefe";
        if (levels == 0 && guild.PlayerAtTopLevel)
        {
            Log($"{label}: ya está en el nivel {guild.PlayerStats.Level}, el máximo {(AdventurerMode ? $"del rango {guild.PlayerAdventurer.Rank}" : "por ahora")}");
            if (save) Save();
            return;
        }
        Log($"{label}: +{amount}" + (levels > 0 ? $" · ¡sube a nivel {guild.PlayerStats.Level}! ({levels * StatTuning.PointsPerLevel} puntos por repartir en Atributos y {levels} de pasiva en Habilidades)" : ""));
        TellPlayerLevelUp(levels);
        if (save) Save();
    }

    void TellPlayerLevelUp(int levels)
    {
        if (levels <= 0) return;
        if (guild.PendingSkillChoices > 0) Log("Tienes una habilidad nueva para elegir: Tab, pestaña Habilidades");
        HudKit.ShowLevelUp(guild.PlayerStats.Level - levels, guild.PlayerStats.Level);
    }

    // The town lived the hours of the outing; the dish the player ate already ran down out there, second by second.
    void AdvanceOutingTime(double seconds, Mission keep = null)
    {
        var meal = guild.PlayerAdventurer?.FoodBuff ?? guild.BossFoodBuff;
        var left = new FoodBuffState();
        left.CopyFrom(meal);
        AdvanceDay((float)seconds, keep: keep);
        meal.CopyFrom(left);
    }

    // Miner experience earned mining in a cave outing; logs 'Minero nivel N' on level up.
    void CollectBossGatheringExperience(int amount, bool save = true)
    {
        if (amount <= 0) return;
        int levels = guild.GainPlayerJobExperience(GatherJob.Miner, amount);
        if (levels > 0) Log($"Minero nivel {guild.PlayerJobLevel(GatherJob.Miner)}");
        if (save) Save();
    }

    // Woodcutter experience earned felling trees in a forest outing; logs 'Leñador nivel N' on level up.
    void CollectBossWoodcuttingExperience(int amount, bool save = true)
    {
        if (amount <= 0) return;
        int levels = guild.GainPlayerJobExperience(GatherJob.Woodcutter, amount);
        if (levels > 0) Log($"{DisplayText.Of(GatherJob.Woodcutter)} nivel {guild.PlayerJobLevel(GatherJob.Woodcutter)}");
        if (save) Save();
    }

    // Applies scars rolled during the arena or an outing onto the reloaded guild.PlayerLook, then rebuilds the body and saves.
    void CollectBossScars()
    {
        if (ArenaBootstrap.PendingBossScars.Count == 0) return;
        bool applied = false;
        if (guild?.PlayerLook != null)
        {
            foreach (var scar in ArenaBootstrap.PendingBossScars)
                if (ScarRules.Apply(guild.PlayerLook, scar)) applied = true;
        }
        ScarRules.StampBruises(guild?.PlayerLook, guild?.Day ?? 0, ArenaBootstrap.PendingBossScars); // also the ones the arena already wrote into this same look
        ArenaBootstrap.PendingBossScars.Clear();
        if (!applied) return;
        SpawnPlayerBody();
        Save();
    }

    // What an outing taught somebody, for the log and the summary: at their level cap, nothing (Adventurer.GainExperience). who null: the Boss.
    static string GainedExp(int xp, int levelBefore, Adventurer who, bool log = false, bool fell = false)
    {
        bool english = Loc.IsEnglish && !log; // the log is written in Spanish
        if (levelBefore >= (who?.LevelCap ?? BossXp.MaxLevel)) return english ? "at the top level for now" : "ya en su nivel máximo por ahora";
        if (fell) return english ? $"+{xp} XP before falling" : $"+{xp} exp de antes de caer";
        return english ? $"+{xp} XP" : log ? $"+{xp} de experiencia" : $"+{xp} exp";
    }

    // playerKillExperience and playerLevelBefore describe the player before the kills were collected, for the summary line.
    void ApplyOutingReturn(int playerKillExperience, int playerLevelBefore)
    {
        var ret = Outing.PendingReturn;
        Outing.PendingReturn = null;
        if (ret?.Outing == null) { AdvanceDay(0); return; }

        var oldM = ret.Outing.Mission;
        var mission = guild.Board.FindLast(x =>
            x.Name == oldM.Name && x.Rank == oldM.Rank && x.IsDungeon == oldM.IsDungeon
            && x.Reward == oldM.Reward && Math.Abs(x.Difficulty - oldM.Difficulty) < 1e-6
            && x.PostedDay == oldM.PostedDay && x.Night == oldM.Night && x.BloodMoon == oldM.BloodMoon && x.IsAscension == oldM.IsAscension
            && (x.Errand?.Seed ?? 0) == (oldM.Errand?.Seed ?? 0)
            && (x.Errand?.TemplateId ?? "") == (oldM.Errand?.TemplateId ?? "")) ?? oldM;

        Adventurer Rebind(int slot, Adventurer fallback, List<Adventurer> excluded)
        {
            if (fallback == null) return null;
            if (outingPartyIndices != null && slot < outingPartyIndices.Length)
            {
                int idx = outingPartyIndices[slot];
                if (idx >= 0 && idx < guild.Adventurers.Count && guild.Adventurers[idx].Name == fallback.Name
                    && !excluded.Contains(guild.Adventurers[idx]))
                    return guild.Adventurers[idx];
            }
            return guild.Adventurers.Find(a =>
                !excluded.Contains(a) && a.Name == fallback.Name && a.Class == fallback.Class && a.Rank == fallback.Rank
                && a.Level == fallback.Level && a.ViewerId == fallback.ViewerId) ?? fallback;
        }

        var rawParty = ret.Outing.Party ?? Array.Empty<Adventurer>();
        var rebound = new List<Adventurer>(rawParty.Length);
        var partyOut = new Adventurer[rawParty.Length];
        for (int i = 0; i < rawParty.Length; i++)
        {
            var member = Rebind(i, rawParty[i], rebound);
            partyOut[i] = member;
            if (member != null) rebound.Add(member);
        }
        outingPartyIndices = null;

        var fallen = new List<Adventurer>();
        foreach (var f in ret.Fallen)
        {
            for (int i = 0; i < rawParty.Length; i++)
            {
                if (ReferenceEquals(f, rawParty[i]) && partyOut[i] != null && !fallen.Contains(partyOut[i]))
                {
                    fallen.Add(partyOut[i]);
                    break;
                }
            }
        }

        // The unconscious walk back with the group; in hardcore whoever nobody revived is dead (the guild buries them below).
        var dead = guild.Hardcore ? new List<Adventurer>(fallen) : new List<Adventurer>();
        PlaceReturnParty(partyOut, dead);
        returnGoalLines.Clear();
        returnCompanionLines.Clear();
        returnHaulLines.Clear();
        returnCrownLines.Clear();
        returnHaulHeading = "Botín traído";
        ReturnSummaryHasCrownBlock = false;

        int KillXp(int slot) => ret.CompanionExperience != null && slot < ret.CompanionExperience.Length ? Math.Max(0, ret.CompanionExperience[slot]) : 0;

        if (ret.Abandoned)
        {
            foreach (var a in partyOut) if (a != null) a.Blessed = false;
            if (guild.PlayerAdventurer != null) guild.PlayerAdventurer.Blessed = false;
            ReturnMissionToBoard(mission);
            AdvanceOutingTime(ret.ElapsedSeconds, mission);
            var lost = new Outcome { Result = MissionResult.Partial }; // neither won nor lost: the contract is still there
            lost.Dead.AddRange(guild.ClaimOutingDead(mission, fallen)); // a settled outing does this inside SettleOuting
            if (lost.Dead.Count > 0) Paper.Hear(new MissionReport { Mission = mission, Party = lost.Dead, Outcome = lost });
            Log($"Salida en persona · {mission.Name} · abandonada (el contrato vuelve al tablón; se pierde el botín que no entró en la mochila)");
            returnTitle = Loc.IsEnglish ? $"OUTING ABANDONED · [{mission.Rank}] {mission.Name}" : $"SALIDA ABANDONADA · [{mission.Rank}] {mission.Name}";
            if (guild.PlayerAdventurer is Adventurer abandonedPlayer && playerKillExperience > 0)
                returnCompanionLines.Add(Loc.IsEnglish ? $"{abandonedPlayer.ShownName} (you): returned · {GainedExp(playerKillExperience, playerLevelBefore, abandonedPlayer)} · no pay" : $"{abandonedPlayer.ShownName} (tú): volvió · {GainedExp(playerKillExperience, playerLevelBefore, abandonedPlayer)} · sin paga");
            else if (guild.PlayerAdventurer == null)
                returnCompanionLines.Add(Loc.IsEnglish ? $"Guildmaster: returned · {GainedExp(playerKillExperience, playerLevelBefore, null)} · no pay" : $"Jefe: volvió · {GainedExp(playerKillExperience, playerLevelBefore, null)} · sin paga");
            for (int i = 0; i < partyOut.Length; i++)
            {
                var a = partyOut[i];
                if (a == null) continue;
                int prevLevel = a.Level;
                int killXp = KillXp(i);
                if (!dead.Contains(a) && killXp > 0) a.GainExperience(killXp);
                string lvlNote = a.Level > prevLevel ? (Loc.IsEnglish ? $" · reached level {a.Level}!" + (a.IsHero ? " (Hero!)" : "") : $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "")) : "";
                if (dead.Contains(a))
                    returnCompanionLines.Add(Loc.IsEnglish ? $"{a.ShownName}: fell in battle" : $"{a.ShownName}: murió en combate");
                else if (fallen.Contains(a))
                {
                    Log($"   {a.ShownName}: volvió inconsciente · {GainedExp(killXp, prevLevel, a, log: true, fell: true)}{lvlNote}", actor: a);
                    returnCompanionLines.Add(Loc.IsEnglish ? $"{a.ShownName}: returned unconscious · {GainedExp(killXp, prevLevel, a, fell: true)} · no pay{lvlNote}" : $"{a.ShownName}: volvió inconsciente · {GainedExp(killXp, prevLevel, a, fell: true)} · sin paga{lvlNote}");
                }
                else
                {
                    Log($"   {a.ShownName}: volvió al gremio · {GainedExp(killXp, prevLevel, a, log: true)}{lvlNote}", actor: a);
                    returnCompanionLines.Add(Loc.IsEnglish ? $"{a.ShownName}: returned to the hall · {GainedExp(killXp, prevLevel, a)} · no pay{lvlNote}" : $"{a.ShownName}: volvió al gremio · {GainedExp(killXp, prevLevel, a)} · sin paga{lvlNote}");
                }
            }
            returnHaulLines.Add(Loc.T("El contrato vuelve al tablón; se pierde el botín que no entró en tu mochila (lo de la mochila sigue contigo).", "Contract returned to the board; unbagged loot was lost (everything in your backpack was kept)."));
            BuryOutingDead(dead, mission);
            OpenReturnSummary();
            Save();
            return;
        }

        // A cave errand was played as a plain outing (no ErrandOutcome): it settles by won/lost like any contract, not as
        // an errand that could never be evaluated (it always read «fallido»).
        if (ret.ErrandOutcome != null || ErrandBoardTuning.IsPlayableErrand(mission))
        {
            ApplyErrandOutingReturn(ret, mission, partyOut, fallen, dead, playerKillExperience, playerLevelBefore);
            return;
        }

        guild.Board.Remove(mission);
        guild.ReleaseReserved(mission);
        RefreshBoards();
        AdvanceOutingTime(ret.ElapsedSeconds);

        var copperBefore = new int[partyOut.Length];
        var levelBefore = new int[partyOut.Length];
        for (int i = 0; i < partyOut.Length; i++)
        {
            copperBefore[i] = partyOut[i]?.Copper ?? 0;
            levelBefore[i] = partyOut[i]?.Level ?? 0;
        }
        var playerAdv = guild.PlayerAdventurer;
        int playerCopperBefore = playerAdv?.Copper ?? 0;
        int debtBefore = guild.Debt;
        int guildRepBefore = guild.Reputation;
        var guildRankBefore = guild.Rank;

        var outcome = guild.SettleOuting(new Outing(mission, partyOut, ret.Outing.Seed), ret.Won, fallen, rng, ret.CompanionExperience, bossInPerson: true);
        if (ret.Won)
        {
            if (mission.IsDungeon) guild.DungeonsCompleted++;
            returnTitle = Loc.IsEnglish ? $"CONTRACT COMPLETED! · [{mission.Rank}] {mission.Name}" : $"¡CONTRATO CUMPLIDO! · [{mission.Rank}] {mission.Name}";
            int contractBonus = guild.OutingContractBonus(mission.Rank);
            CollectBossExperience(contractBonus, false);
            Log($"Salida en persona · {mission.Name} · {DisplayText.Of(outcome.Result)} · la Corona pagó {Currency.Format(outcome.Profit + mission.Reward)}, quedan {Currency.Format(outcome.Profit)} al gremio"
                + Withholding(debtBefore) + TavernNote(outcome));
            if (playerAdv != null)
            {
                int playerPaid = playerAdv.Copper - playerCopperBefore;
                string playerLvlNote = playerAdv.Level > playerLevelBefore
                    ? (Loc.IsEnglish ? $" · reached level {playerAdv.Level}!" + (playerAdv.IsHero ? " (Hero!)" : "") : $" · ¡sube a nivel {playerAdv.Level}!" + (playerAdv.IsHero ? " (¡Héroe!)" : ""))
                    : "";
                Log($"   {playerAdv.ShownName}: +{Currency.Format(playerPaid)} · {GainedExp(contractBonus, playerLevelBefore, playerAdv, log: true)}{playerLvlNote}", actor: playerAdv);
                returnCompanionLines.Add(Loc.IsEnglish ? $"{playerAdv.ShownName} (you): returned · +{Currency.Format(playerPaid)} · {GainedExp(playerKillExperience + contractBonus, playerLevelBefore, playerAdv)}{playerLvlNote}" : $"{playerAdv.ShownName} (tú): volvió · +{Currency.Format(playerPaid)} · {GainedExp(playerKillExperience + contractBonus, playerLevelBefore, playerAdv)}{playerLvlNote}");
            }
            for (int i = 0; i < partyOut.Length; i++)
            {
                var a = partyOut[i];
                int paid = a.Copper - copperBefore[i];
                int killXp = KillXp(i);
                string lvlNote = a.Level > levelBefore[i] ? (Loc.IsEnglish ? $" · reached level {a.Level}!" + (a.IsHero ? " (Hero!)" : "") : $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "")) : "";
                if (dead.Contains(a))
                {
                    returnCompanionLines.Add(Loc.IsEnglish ? $"{a.ShownName}: fell in battle" : $"{a.ShownName}: murió en combate");
                    continue;
                }
                if (fallen.Contains(a))
                {
                    int downXp = killXp + guild.OutingBonus(mission.Rank, down: true);
                    Log($"   {a.ShownName}: volvió inconsciente · +{Currency.Format(paid)} · {GainedExp(downXp, levelBefore[i], a, log: true)}{lvlNote}", actor: a);
                    returnCompanionLines.Add(Loc.IsEnglish ? $"{a.ShownName}: returned unconscious · +{Currency.Format(paid)} · {GainedExp(downXp, levelBefore[i], a)}{lvlNote}" : $"{a.ShownName}: volvió inconsciente · +{Currency.Format(paid)} · {GainedExp(downXp, levelBefore[i], a)}{lvlNote}");
                    continue;
                }
                int xp = killXp + contractBonus;
                string line = $"   {a.ShownName}: +{Currency.Format(paid)} · {GainedExp(xp, levelBefore[i], a, log: true)}{lvlNote}";
                string summaryLine = Loc.IsEnglish ? $"{a.ShownName}: returned · +{Currency.Format(paid)} · {GainedExp(xp, levelBefore[i], a)}{lvlNote}" : $"{a.ShownName}: volvió · +{Currency.Format(paid)} · {GainedExp(xp, levelBefore[i], a)}{lvlNote}";
                outcome.Found.TryGetValue(a, out var found);
                outcome.FoundArmour.TryGetValue(a, out var foundArmour);
                if (found != null && found.Rarity >= Rarity.Legendary)
                    guild.Record(DeedKind.Find, mission.Rank, $"{a.ShownName} halló {DisplayText.WeaponName(found)} [{DisplayText.Of(found.Rarity)}] en «{mission.Name}»");
                Log(line, actor: a);
                string told = TellFinds(a, Finds(a, found, foundArmour), mission);
                returnCompanionLines.Add(told == null ? summaryLine : $"{summaryLine} · {told}");
            }

            var haulDist = guild.ApplyOutingHaul(ret.Haul, true, Array.FindAll(partyOut, a => !dead.Contains(a)));
            int haulCopper = ret.Haul?.Copper ?? 0;
            returnHaulLines.Add(haulCopper > 0
                ? (Loc.IsEnglish ? $"Coin looted: +{Currency.Format(haulCopper)} (your share: +{Currency.Format(haulDist.PlayerCopper)})" : $"Monedas recogidas: +{Currency.Format(haulCopper)} (tu parte: +{Currency.Format(haulDist.PlayerCopper)})")
                : Loc.T("Monedas recogidas: +0c", "Coin looted: +0c"));
            if (haulCopper > 0)
                Log($"   Botín en cobre: +{Currency.Format(haulCopper)} repartido con el grupo (tu parte +{Currency.Format(haulDist.PlayerCopper)})", actor: playerAdv);
            if (playerAdv == null) // the Boss in person: his share of the coins goes to his purse; the contract's money to the till
                returnCompanionLines.Insert(0, Loc.IsEnglish
                    ? $"Guildmaster: returned · +{Currency.Format(outcome.BossPay)} pay · {GainedExp(playerKillExperience + contractBonus, playerLevelBefore, null)} · coin share +{Currency.Format(haulDist.PlayerCopper)} · guild earns {Currency.Format(outcome.Profit)}"
                    : $"Jefe: volvió · +{Currency.Format(outcome.BossPay)} de sueldo · {GainedExp(playerKillExperience + contractBonus, playerLevelBefore, null)} · tu parte de las monedas +{Currency.Format(haulDist.PlayerCopper)} · el gremio cobra {Currency.Format(outcome.Profit)}");

            if (ret.Haul != null && ret.Haul.Resources.Count > 0)
            {
                var resParts = new List<string>(ret.Haul.Resources.Count);
                foreach (var pair in ret.Haul.Resources)
                {
                    string label = ResourceText.Name(guild, pair.Key, plural: pair.Value != 1);
                    if (string.IsNullOrEmpty(label)) label = pair.Key;
                    resParts.Add($"{pair.Value} {label}");
                }
                string joined = string.Join(", ", resParts);
                string overflowNote = AdventurerMode && haulDist.ResourcesToStorage.Count > 0 ? Loc.T(" (excedente al depósito personal)", " (overflow sent to personal stash)") : "";
                Log(AdventurerMode ? $"   Recursos a tu mochila: {joined}{overflowNote}" : $"   Recursos al almacén (no entraron en la mochila): {joined}");
                returnHaulLines.Add(AdventurerMode
                    ? (Loc.IsEnglish ? $"Resources: {joined}{overflowNote}" : $"Recursos: {joined}{overflowNote}")
                    : (Loc.IsEnglish ? $"To storage (bag full): {joined}" : $"Al almacén (mochila llena): {joined}"));
            }
            else if (AdventurerMode) // what fitted went straight to the bag, node by node
                returnHaulLines.Add(Loc.T("Lo que hayas juntado está en tu mochila.", "Whatever you gathered is in your bag."));

            if (ret.Haul != null && ret.Haul.Weapons.Count > 0)
            {
                var weaponParts = new List<string>(ret.Haul.Weapons.Count);
                foreach (var w in ret.Haul.Weapons)
                    weaponParts.Add($"{DisplayText.WeaponName(w)} [{DisplayText.Of(w.Rarity)}]");
                string joined = string.Join(", ", weaponParts);
                string overflowNote = AdventurerMode && haulDist.WeaponsToStorage.Count > 0 ? Loc.T(" (excedente al depósito personal)", " (overflow sent to personal stash)") : "";
                Log(AdventurerMode ? $"   Armas a tu mochila: {joined}{overflowNote}" : $"   Armas al almacén (no entraron en la mochila): {joined}");
                returnHaulLines.Add(AdventurerMode
                    ? (Loc.IsEnglish ? $"Weapons: {joined}{overflowNote}" : $"Armas: {joined}{overflowNote}")
                    : (Loc.IsEnglish ? $"Weapons to storage (bag full): {joined}" : $"Armas al almacén (mochila llena): {joined}"));
            }

            if (ret.Haul != null && ret.Haul.Armour.Count > 0) // always to the guild's store: nobody has one of their own
            {
                string joined = string.Join(", ", ret.Haul.Armour.ConvertAll(p => $"{GearText.Name(p)} [{DisplayText.Of(p.Rarity)}]"));
                Log($"   Armaduras al almacén (no entraron en la mochila): {joined}");
                returnHaulLines.Add(Loc.IsEnglish ? $"Armour to storage (bag full): {joined}" : $"Armaduras al almacén (mochila llena): {joined}");
            }

            if (ret.Haul != null && ret.Haul.HasCore)
            {
                var coreTier = CoreRules.RollTierForRank(mission.Rank, rng);
                string shardId = CoreRules.ShardIdForTier(coreTier);
                guild.PackOrStock(shardId, 1);
                Log($"   +1 {CoreRules.ShardDisplayName(coreTier)} (todo el grupo recibió 1 fragmento · 3 = 1 núcleo)");
                ReturnSummaryHasCrownBlock = true;
                int repDelta = guild.Reputation - guildRepBefore;
                int crownPaid = outcome.Profit + mission.Reward;
                returnCrownLines.Add(Loc.IsEnglish
                    ? $"Core shattered: +1 {CoreRules.ShardDisplayName(coreTier, true)} (3 = 1 Core)"
                    : $"Núcleo astillado: +1 {CoreRules.ShardDisplayName(coreTier)} (3 = 1 Núcleo)");
                returnCrownLines.Add(Loc.IsEnglish ? $"Standing with Crown: +{repDelta} (total {guild.Reputation})" : $"Prestigio con la Corona: +{repDelta} (total {guild.Reputation})");
                returnCrownLines.Add(Loc.IsEnglish ? $"Crown contract payout: {Currency.Format(crownPaid)} ({Currency.Format(outcome.Profit)} to guild{Withholding(debtBefore)})" : $"Pago de la Corona por el contrato: {Currency.Format(crownPaid)} ({Currency.Format(outcome.Profit)} al gremio{Withholding(debtBefore)})");
                int corePaid = guild.PayForCore(ret.Haul, mission, true);
                Log(AdventurerMode
                    ? $"   La Corona te pagó {Currency.Format(corePaid)} por el núcleo"
                    : $"   La Corona pagó {Currency.Format(corePaid)} por el núcleo", actor: playerAdv);
                returnCrownLines.Add(AdventurerMode
                    ? (Loc.IsEnglish ? $"Crown core bounty (yours): +{Currency.Format(corePaid)} (half of mission wages)" : $"Pago de la Corona por el núcleo (para ti): +{Currency.Format(corePaid)} (la mitad de los sueldos de la misión)")
                    : (Loc.IsEnglish ? $"Crown core bounty: +{Currency.Format(corePaid)} (half of mission wages)" : $"Pago de la Corona por el núcleo: +{Currency.Format(corePaid)} (la mitad de los sueldos de la misión)"));
            }
        }
        else
        {
            returnTitle = Loc.IsEnglish ? $"DEFEAT · [{mission.Rank}] {mission.Name}" : $"DERROTA · [{mission.Rank}] {mission.Name}";
            Log($"Salida en persona · {mission.Name} · {DisplayText.Of(outcome.Result)} · sin paga ni botín (reputación {outcome.Reputation}); se pierde el botín que no entró en la mochila");
            for (int i = 0; i < partyOut.Length; i++)
            {
                var a = partyOut[i];
                bool isFallen = fallen.Contains(a);
                int killXp = KillXp(i);
                string lvlNote = a.Level > levelBefore[i] ? (Loc.IsEnglish ? $" · reached level {a.Level}!" + (a.IsHero ? " (Hero!)" : "") : $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "")) : "";
                if (dead.Contains(a))
                    returnCompanionLines.Add(Loc.IsEnglish ? $"{a.ShownName}: fell in battle" : $"{a.ShownName}: murió en combate");
                else if (isFallen)
                {
                    Log($"   {a.ShownName}: volvió inconsciente · {GainedExp(killXp, levelBefore[i], a, log: true, fell: true)}{lvlNote}", actor: a);
                    returnCompanionLines.Add(Loc.IsEnglish ? $"{a.ShownName}: returned unconscious · {GainedExp(killXp, levelBefore[i], a, fell: true)} · no pay{lvlNote}" : $"{a.ShownName}: volvió inconsciente · {GainedExp(killXp, levelBefore[i], a, fell: true)} · sin paga{lvlNote}");
                }
                else
                {
                    Log($"   {a.ShownName}: vuelve · {GainedExp(killXp, levelBefore[i], a, log: true)}{lvlNote}", actor: a);
                    returnCompanionLines.Add(Loc.IsEnglish ? $"{a.ShownName}: returned · {GainedExp(killXp, levelBefore[i], a)} · no pay{lvlNote}" : $"{a.ShownName}: volvió · {GainedExp(killXp, levelBefore[i], a)} · sin paga{lvlNote}");
                }
            }
            returnCompanionLines.Insert(0, Loc.IsEnglish
                ? $"{(playerAdv == null ? "Guildmaster" : playerAdv.ShownName + " (you)")}: returned · {GainedExp(playerKillExperience, playerLevelBefore, playerAdv)} · no pay"
                : $"{(playerAdv == null ? "Jefe" : playerAdv.ShownName + " (tú)")}: volvió · {GainedExp(playerKillExperience, playerLevelBefore, playerAdv)} · sin paga");
            returnHaulLines.Add(Loc.T("Sin paga; se pierde el botín que no entró en tu mochila (lo de la mochila sigue contigo).", "No pay; unbagged loot was lost (everything in your backpack was kept)."));
            foreach (var t in outcome.Stolen)
            {
                bool mine = t.Who == null || t.Who == playerAdv;
                string line = mine ? $"Te robaron {TheftText(t)}" : $"A {t.Who.ShownName} le robaron {TheftText(t)}";
                Log("   " + line, actor: t.Who);
                returnHaulLines.Add(line);
            }
        }

        TellOuting(mission, outcome, partyOut, levelBefore);
        BuryOutingDead(dead, mission);
        if (guild.Rank > guildRankBefore) Promote();
        OpenReturnSummary();
        Save();
    }

    void ApplyErrandOutingReturn(
        OutingReturn ret,
        Mission mission,
        Adventurer[] partyOut,
        List<Adventurer> fallen,
        List<Adventurer> dead,
        int playerKillExperience,
        int playerLevelBefore)
    {
        var errand = ret.Outing.Errand ?? mission.Errand;
        var errandOutcome = ret.ErrandOutcome ?? new ErrandOutcome { Result = ErrandResult.Failed, Progress = 0.0, Pay = 0 };

        guild.Board.Remove(mission);
        guild.ReleaseReserved(mission);
        RefreshBoards();
        double elapsedSeconds = ErrandBoardTuning.ElapsedOutingSeconds(errand, ret.ElapsedSeconds);
        AdvanceOutingTime(elapsedSeconds);

        var playerAdv = guild.PlayerAdventurer;
        var settlementParty = new List<Adventurer>(partyOut.Length + 1);
        if (playerAdv != null && Array.IndexOf(partyOut, playerAdv) < 0)
            settlementParty.Add(playerAdv);
        for (int i = 0; i < partyOut.Length; i++)
            if (partyOut[i] != null) settlementParty.Add(partyOut[i]);

        var levelBefore = new int[partyOut.Length];
        for (int i = 0; i < partyOut.Length; i++)
            levelBefore[i] = partyOut[i]?.Level ?? 0;

        int debtBefore = guild.Debt;
        var guildRankBefore = guild.Rank;

        double progress = errandOutcome.Result == ErrandResult.Completed
            ? ErrandBoardTuning.FullProgress
            : errandOutcome.Result == ErrandResult.Partial
                ? Math.Clamp(errandOutcome.Progress, ErrandBoardTuning.ZeroProgress, ErrandBoardTuning.FullProgress)
                : ErrandBoardTuning.ZeroProgress;
        int totalPaid = errandOutcome.Result == ErrandResult.Completed
            ? mission.Reward
            : errandOutcome.Result == ErrandResult.Partial
                ? (int)Math.Round(mission.Reward * progress, MidpointRounding.AwayFromZero)
                : 0;

        var livingParty = settlementParty.FindAll(a => !dead.Contains(a));
        // In Boss mode the Boss takes one share too (Guild.PayAmount gives him the last one): the members' shares match it.
        var payShares = OutingRules.SplitCopper(totalPaid, livingParty.Count + (playerAdv == null ? 1 : 0));
        var payByMember = new Dictionary<Adventurer, int>(livingParty.Count);
        var missionXpByMember = new Dictionary<Adventurer, int>(livingParty.Count);
        for (int i = 0; i < livingParty.Count; i++)
        {
            var member = livingParty[i];
            payByMember[member] = payShares[i];
            int baseXp = Guild.ExperienceFor(member, mission, guild.Kingdom);
            missionXpByMember[member] = errandOutcome.Result == ErrandResult.Completed
                ? baseXp
                : errandOutcome.Result == ErrandResult.Partial
                    ? (int)Math.Round(baseXp * progress)
                    : 0;
            if (fallen.Contains(member)) missionXpByMember[member] = Guild.DownedShare(missionXpByMember[member]);
        }

        var surplus = ErrandBoardTuning.ComputeSurplus(errand, ret.ErrandGathered, errandOutcome.Result, ret.GroupFell, ret.ErrandDone);
        bool bossAlone = settlementParty.Count == 0 || (playerAdv == null && livingParty.TrueForAll(fallen.Contains)); // as SettleErrand pays it
        int lootCopper = ret.GroupFell ? 0 : ret.ErrandLootCopper; // the group fell: what was found is lost, like the gathered items
        // The surplus is what the player picked up himself: it goes home in his own pack (CarryHome), not to the group.
        var carriedHome = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var pair in surplus)
        {
            if (string.IsNullOrEmpty(pair.Key) || pair.Value <= 0) continue;
            string resourceId = ErrandBoardTuning.ResourceIdFor(pair.Key);
            if (string.IsNullOrEmpty(resourceId) || guild.Story?.FindResource(resourceId) == null) continue;
            carriedHome[resourceId] = (carriedHome.TryGetValue(resourceId, out int had) ? had : 0) + pair.Value;
        }
        int shownLevel = guild.PlayerStats.Level;
        var outcome = guild.SettleErrand(settlementParty, mission, errandOutcome, fallen, null, null, rng, lootCopper, bossInPerson: true);
        TellPlayerLevelUp(guild.PlayerStats.Level - shownLevel); // an adventurer's contract experience comes inside the settlement
        var carried = guild.CarryHome(carriedHome);

        int KillXp(int slot) => ret.CompanionExperience != null && slot < ret.CompanionExperience.Length
            ? Math.Max(0, ret.CompanionExperience[slot])
            : 0;

        returnTitle = errandOutcome.Result switch
        {
            ErrandResult.Completed => Loc.IsEnglish ? $"ERRAND COMPLETED! · [{mission.Rank}] {mission.Name}" : $"¡ENCARGO CUMPLIDO! · [{mission.Rank}] {mission.Name}",
            ErrandResult.Partial => Loc.IsEnglish ? $"PARTIAL ERRAND · [{mission.Rank}] {mission.Name}" : $"ENCARGO A MEDIAS · [{mission.Rank}] {mission.Name}",
            _ => Loc.IsEnglish ? $"ERRAND FAILED · [{mission.Rank}] {mission.Name}" : $"ENCARGO FALLIDO · [{mission.Rank}] {mission.Name}",
        };
        returnHaulHeading = Loc.T("Sobrante", "Surplus");

        if (errand?.Goals != null && errand.Goals.Count > 0)
        {
            int goalsCompleted = 0;
            var perGoalLines = new List<string>(errand.Goals.Count);
            for (int i = 0; i < errand.Goals.Count; i++)
            {
                var goal = errand.Goals[i];
                if (goal == null) continue;
                int doneCount = ret.ErrandDone != null && i < ret.ErrandDone.Length
                    ? Math.Clamp(ret.ErrandDone[i], 0, goal.Count)
                    : 0;
                if (doneCount >= goal.Count) goalsCompleted++;
                perGoalLines.Add(ArenaBootstrap.ErrandGoalProgressLine(goal, doneCount, errand));
            }
            returnGoalLines.Add(Loc.IsEnglish ? $"Objectives completed: {goalsCompleted}/{errand.Goals.Count}" : $"Objetivos cumplidos: {goalsCompleted}/{errand.Goals.Count}");
            returnGoalLines.AddRange(perGoalLines);
        }

        if (errandOutcome.Result == ErrandResult.Failed)
        {
            Log($"Encargo · {mission.Name} · {DisplayText.Of(outcome.Result)} · sin paga (reputación {outcome.Reputation})");
        }
        else
        {
            int wagesPaid = livingParty.Count > 0 || outcome.BossPay > 0 ? totalPaid : 0; // the Boss alone takes a wage too
            Log($"Encargo · {mission.Name} · {DisplayText.Of(outcome.Result)} · la Corona pagó {Currency.Format(outcome.Profit + wagesPaid)}, quedan {Currency.Format(outcome.Profit)} al gremio"
                + Withholding(debtBefore) + TavernNote(outcome));
        }

        if (playerAdv != null)
        {
            int playerPaid = payByMember.TryGetValue(playerAdv, out int p) ? p : 0;
            int playerMissionXp = missionXpByMember.TryGetValue(playerAdv, out int mx) ? mx : 0;
            int playerTotalXp = playerKillExperience + playerMissionXp;
            string playerLvlNote = playerAdv.Level > playerLevelBefore
                ? (Loc.IsEnglish ? $" · reached level {playerAdv.Level}!" + (playerAdv.IsHero ? " (Hero!)" : "") : $" · ¡sube a nivel {playerAdv.Level}!" + (playerAdv.IsHero ? " (¡Héroe!)" : ""))
                : "";
            Log($"   {playerAdv.ShownName}: +{Currency.Format(playerPaid)} · {GainedExp(playerTotalXp, playerLevelBefore, playerAdv, log: true)}{playerLvlNote}", actor: playerAdv);
            returnCompanionLines.Add(Loc.IsEnglish ? $"{playerAdv.ShownName} (you): +{Currency.Format(playerPaid)} · {GainedExp(playerTotalXp, playerLevelBefore, playerAdv)}{playerLvlNote}" : $"{playerAdv.ShownName} (tú): +{Currency.Format(playerPaid)} · {GainedExp(playerTotalXp, playerLevelBefore, playerAdv)}{playerLvlNote}");
        }
        else if (playerKillExperience > 0 || bossAlone || outcome.BossPay > 0)
        {
            string pay = outcome.BossPay > 0 ? (Loc.IsEnglish ? $" · +{Currency.Format(outcome.BossPay)} pay" : $" · +{Currency.Format(outcome.BossPay)} de sueldo") : "";
            string earned = Loc.IsEnglish ? $" · guild earns {Currency.Format(outcome.Profit)}" : $" · el gremio cobra {Currency.Format(outcome.Profit)}";
            returnCompanionLines.Add(Loc.IsEnglish ? $"Guildmaster: {GainedExp(playerKillExperience, playerLevelBefore, null)}{pay}{earned}" : $"Jefe: {GainedExp(playerKillExperience, playerLevelBefore, null)}{pay}{earned}");
        }

        for (int i = 0; i < partyOut.Length; i++)
        {
            var a = partyOut[i];
            if (a == null) continue;
            if (dead.Contains(a))
            {
                returnCompanionLines.Add(Loc.IsEnglish ? $"{a.ShownName}: fell in battle" : $"{a.ShownName}: murió en combate");
                continue;
            }
            int killXp = KillXp(i);
            if (killXp > 0) a.GainExperience(killXp);
            int paid = payByMember.TryGetValue(a, out int p) ? p : 0;
            int compMissionXp = missionXpByMember.TryGetValue(a, out int mx) ? mx : 0;
            int totalXp = compMissionXp + killXp;
            string lvlNote = a.Level > levelBefore[i] ? (Loc.IsEnglish ? $" · reached level {a.Level}!" + (a.IsHero ? " (Hero!)" : "") : $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "")) : "";
            string status = fallen.Contains(a) ? Loc.T("volvió inconsciente", "returned unconscious") : Loc.T("volvió", "returned");
            Log($"   {a.ShownName}: {status} · +{Currency.Format(paid)} · {GainedExp(totalXp, levelBefore[i], a, log: true)}{lvlNote}", actor: a);
            returnCompanionLines.Add(Loc.IsEnglish ? $"{a.ShownName}: {status} · +{Currency.Format(paid)} · {GainedExp(totalXp, levelBefore[i], a)}{lvlNote}" : $"{a.ShownName}: {status} · +{Currency.Format(paid)} · {GainedExp(totalXp, levelBefore[i], a)}{lvlNote}");
        }

        var survivors = livingParty.FindAll(a => !fallen.Contains(a));
        string ResourceList(Dictionary<string, int> units)
        {
            var parts = new List<string>(units.Count);
            foreach (var pair in units)
            {
                string label = ResourceText.Name(guild, pair.Key, plural: pair.Value != 1);
                if (string.IsNullOrEmpty(label)) label = pair.Key;
                parts.Add($"{pair.Value} {label}");
            }
            return string.Join(", ", parts);
        }
        if (carried.ResourcesToBackpack.Count > 0)
        {
            string joined = ResourceList(carried.ResourcesToBackpack);
            Log($"   Sobrante a tu mochila: {joined}");
            returnHaulLines.Add(Loc.IsEnglish ? $"To your bag: {joined}" : $"A tu mochila: {joined}");
        }
        if (carried.ResourcesToStorage.Count > 0)
        {
            string joined = ResourceList(carried.ResourcesToStorage);
            string to = AdventurerMode ? Loc.T("al depósito personal", "to personal stash") : Loc.T("al almacén", "to guild storage");
            Log($"   Mochila llena, sobrante {to}: {joined}");
            returnHaulLines.Add(Loc.IsEnglish ? $"Bag full, {to}: {joined}" : $"Mochila llena, {to}: {joined}");
        }
        if (carried.ResourcesToBackpack.Count == 0 && carried.ResourcesToStorage.Count == 0)
            returnHaulLines.Add(ret.GroupFell
                ? Loc.T("El grupo cayó y se perdió lo recogido para el encargo. Lo de tu mochila sigue contigo.", "The party fell and what was gathered for the errand is lost. What was in your bag is still yours.")
                : Loc.T("Sin sobrante del encargo. Lo de tu mochila sigue contigo.", "Nothing left over from the errand. What is in your bag is still yours."));
        if (lootCopper > 0 && (survivors.Count > 0 || bossAlone))
        {
            string to = bossAlone ? Loc.T("a tu bolsa", "to your purse") : Loc.T("repartido en el grupo", "split with the party");
            Log($"   Monedas encontradas: {Currency.Format(lootCopper)} ({to})");
            returnHaulLines.Add(Loc.IsEnglish ? $"Coin found: {Currency.Format(lootCopper)} ({to})" : $"Monedas encontradas: {Currency.Format(lootCopper)} ({to})");
        }

        TellOuting(mission, outcome, partyOut, levelBefore);
        BuryOutingDead(dead, mission);
        if (guild.Rank > guildRankBefore) Promote();
        OpenReturnSummary();
        Save();
    }

    void BuryOutingDead(List<Adventurer> dead, Mission mission)
    {
        if (dead.Count == 0) return;
        var allNpcs = FindObjectsByType<AdventurerNpc>();
        BuryDead(dead.ConvertAll(a => Array.Find(allNpcs, n => n && n.Data == a)).FindAll(n => n), mission, null);
    }

    void PlaceReturnParty(Adventurer[] partyOut, List<Adventurer> dead)
    {
        var allNpcs = NpcsThisFrame();
        int slot = 0;
        foreach (var member in partyOut)
        {
            if (dead.Contains(member)) continue;
            var npc = Array.Find(allNpcs, n => n && n.Data == member);
            if (!npc) continue;
            float side = slot == 0 ? -1.2f : 1.2f;
            Vector3 spot = new Vector3(side, 1f, GateDoorwayCentre.z + GateReturnOffset() - 0.4f);
            npc.ReturnToGuildFromGate(spot);
            slot++;
        }
    }

    void OpenReturnSummary()
    {
        if (returnCompanionLines.Count == 0) returnCompanionLines.Add(Loc.T("Fuiste solo.", "You went solo."));
        var parts = new List<string> { returnTitle };
        parts.AddRange(returnGoalLines);
        parts.AddRange(returnCompanionLines);
        parts.AddRange(returnHaulLines);
        if (ReturnSummaryHasCrownBlock)
        {
            parts.Add(Loc.T("Núcleo entregado a la Corona", "Core delivered to the Crown"));
            parts.AddRange(returnCrownLines);
        }
        ReturnSummaryText = string.Join("\n", parts);
        ReturnSummaryOpen = true;
        returnSummaryOpenedAt = Time.unscaledTime;
        Cursor.lockState = CursorLockMode.None;
    }

    void CloseReturnSummary()
    {
        if (!ReturnSummaryOpen) return;
        ReturnSummaryOpen = false;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void ResetReturnSummaryState()
    {
        ReturnSummaryOpen = false;
        ReturnSummaryHasCrownBlock = false;
        ReturnSummaryText = null;
        returnTitle = null;
        returnHaulHeading = "Botín traído";
        returnGoalLines.Clear();
        returnCompanionLines.Clear();
        returnHaulLines.Clear();
        returnCrownLines.Clear();
    }

    bool ReturnSummaryPanelOpen(Keyboard keyboard)
    {
        if (!ReturnSummaryOpen) return false;
        if (Time.unscaledTime - returnSummaryOpenedAt < ReturnSummaryCloseGraceSeconds) return true; // a key held over from the trip must not close it
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame)
        {
            CloseReturnSummary();
            return true;
        }
        return true;
    }

    const float ReturnSummaryCloseGraceSeconds = 0.4f;
    float returnSummaryOpenedAt = float.NegativeInfinity;
    const float ReturnSummaryBaseWidth = 640f;
    Vector2 returnSummaryScroll;

    void DrawReturnSummary()
    {
        if (!ReturnSummaryOpen) return;
        float w = Mathf.Min(HudKit.Px(ReturnSummaryBaseWidth), Screen.width - 40f), pad = HudKit.Px(24f), btnH = HudKit.Px(34f);
        float room = Screen.height - 40f - HudKit.Px(92f) - btnH;
        float inner = Mathf.Min(returnContentHeight > 0f ? returnContentHeight : HudKit.Px(280f), room);
        float h = HudKit.Px(80f) + inner + btnH;
        var area = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        bool lost = returnTitle != null && !returnTitle.Contains("!");
        HudKit.Window(area, lost ? HudKit.Danger : HudKit.Gold);
        // "¡CONTRATO CUMPLIDO! · [E] Nombre": the news on a tilted label over the edge, the contract beside it.
        string title = returnTitle ?? "", contract = "";
        int cut = title.IndexOf(" · ", System.StringComparison.Ordinal);
        if (cut > 0) { contract = title.Substring(cut + 3); title = title.Substring(0, cut); }
        float tagW = HudKit.Tag(area.x + HudKit.Px(16f), area.y - HudKit.Px(16f), title, 23f, lost ? HudKit.Danger : HudKit.Gold, lost ? Color.white : HudKit.Ink);
        HudKit.Text(new Rect(area.x + HudKit.Px(30f) + tagW, area.y + HudKit.Px(4f), area.width - tagW - HudKit.Px(50f), HudKit.Px(28f)), contract, 16f, HudKit.White);

        GUILayout.BeginArea(new Rect(area.x + pad, area.y + HudKit.Px(36f), w - pad * 2f, inner));
        returnSummaryScroll = GUILayout.BeginScrollView(returnSummaryScroll, GUIStyle.none, returnContentHeight > room ? GUI.skin.verticalScrollbar : GUIStyle.none);
        GUILayout.BeginVertical();
        float textW = w - pad * 2f - (returnContentHeight > room ? 20f : 0f);
        if (returnGoalLines.Count > 0)
        {
            SheetLine(Loc.T("Objetivos", "Objectives"), 13f, HudKit.Light, textW);
            foreach (var line in returnGoalLines) SheetLine(line, 15f, HudKit.White, textW);
            GUILayout.Space(HudKit.Px(8f));
        }
        SheetLine(string.IsNullOrEmpty(returnHaulHeading) ? Loc.T("Botín traído", "Recovered loot") : returnHaulHeading, 13f, HudKit.Light, textW);
        foreach (var line in returnHaulLines) SheetLine(line, 15f, HudKit.White, textW);
        if (ReturnSummaryHasCrownBlock)
        {
            GUILayout.Space(HudKit.Px(8f));
            SheetLine(Loc.T("Núcleo entregado a la Corona", "Core delivered to the Crown"), 13f, HudKit.Gold, textW);
            foreach (var line in returnCrownLines) SheetLine(line, 15f, HudKit.White, textW);
        }
        GUILayout.Space(HudKit.Px(8f));
        SheetLine(Loc.T("Grupo", "Party"), 13f, HudKit.Light, textW);
        foreach (var line in returnCompanionLines) SheetLine(line, 15f, HudKit.White, textW, row: true);
        GUILayout.EndVertical();
        if (Event.current.type == EventType.Repaint) returnContentHeight = GUILayoutUtility.GetLastRect().height + 2f;
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        if (HudButton(area.xMax - HudKit.Px(20f), area.yMax - HudKit.Px(24f), "E", Loc.T("Continuar", "Continue"))) CloseReturnSummary();
    }

    float returnContentHeight;

    // One line of the sheet, as high as its text; row: on its own strip of light glass, the name before the colon in gold.
    static void SheetLine(string text, float size, Color color, float width, bool row = false)
    {
        float padH = row ? HudKit.Px(12f) : 0f;
        float h = HudKit.Height(text, size, width - padH * 2f) + HudKit.Px(row ? 8f : 2f);
        var r = GUILayoutUtility.GetRect(width, h, GUIStyle.none);
        if (row)
        {
            int colon = text.IndexOf(':');
            if (colon > 0) text = $"<color=#ffd968>{text.Substring(0, colon)}</color>{text.Substring(colon)}";
            HudKit.Fill(new Rect(r.x, r.y + 1f, r.width, r.height - HudKit.Px(3f)), new Color(0.43f, 0.86f, 1f, 0.09f));
        }
        HudKit.Text(new Rect(r.x + padH, r.y, width - padH * 2f, r.height - (row ? HudKit.Px(2f) : 0f)), text, size, color, wrap: true);
    }

    // A key and what it does, right-aligned on "right" and also a button; true when clicked.
    static bool HudButton(float right, float centreY, string key, string label, bool secondary = false)
    {
        float w = HudKit.Px(40f) + HudKit.Measure(label, 15.5f).x, h = HudKit.Px(30f);
        var r = new Rect(right - w, centreY - h * 0.5f, w, h);
        bool over = r.Contains(Event.current.mousePosition);
        float x = HudKit.Key(r.x, centreY, key, secondary);
        HudKit.Text(new Rect(x, r.y, w, h), label, 15.5f, over ? HudKit.Pale : HudKit.White, outline: true);
        return GUI.Button(r, GUIContent.none, GUIStyle.none);
    }
}
