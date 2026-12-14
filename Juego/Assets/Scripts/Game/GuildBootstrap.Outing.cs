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
    string returnHaulHeading = "Botín traído";
    readonly List<string> returnGoalLines = new List<string>();
    readonly List<string> returnCompanionLines = new List<string>();
    readonly List<string> returnHaulLines = new List<string>();
    readonly List<string> returnCrownLines = new List<string>();

    public void DismissReturnSummaryForTest() => CloseReturnSummary();

    public bool IsPreparedForOuting(Adventurer a) =>
        a != null && PreparedOuting?.Party != null && Array.IndexOf(PreparedOuting.Party, a) >= 0;

    public void PrepareOutingForTest(Mission mission, AdventurerNpc first, AdventurerNpc second = null)
    {
        outingMission = mission;
        outingPicked.Clear();
        if (first) outingPicked.Add(first);
        if (second) outingPicked.Add(second);
        ConfirmOuting();
    }

    // An errand can be done alone; a dungeon takes its full party.
    static bool HasValidOutingPartyCount(Mission m, int companionCount) =>
        m != null && companionCount >= (ErrandBoardTuning.IsPlayableErrand(m) ? 0 : OutingTuning.PartySize)
        && companionCount <= OutingTuning.PartySize;

    static string FormatPartyNames(Adventurer[] members)
    {
        if (members == null || members.Length == 0) return "solo";
        if (members.Length == 1) return members[0]?.ShownName ?? "";
        if (members.Length == 2) return $"{members[0]?.ShownName} y {members[1]?.ShownName}";
        return string.Join(", ", members.Select(a => a?.ShownName ?? ""));
    }

    static string OutingErrandRowText(Mission m)
    {
        string dist = m.Errand != null ? $" · {DisplayText.Of(m.Errand.Distance)}" : "";
        string night = m.Night ? " · Noche" : "";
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
        return new Outing(mission, partyData ?? Array.Empty<Adventurer>(), rng.Next())
        {
            Errand = errandCopy,
            IsTest = false,
            Rain = Mathf.Clamp01((float)guild.RainStrength),
            Storm = guild.Weather == Weather.Storm,
            Kingdom = guild.Kingdom,
            HasAxe = guild.PlayerHasAxe,
        };
    }

    bool OutingPanelOpen(Keyboard keyboard)
    {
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
        FindObjectsByType<AdventurerNpc>()
            .Where(n => n && n.Current is State.Idle or State.Chatting)
            .OrderBy(n => guild.Adventurers.IndexOf(n.Data))
            .ToList();

    static string OutingBlockText(OutingBlock block) => block switch
    {
        OutingBlock.Viewer => "es de un espectador",
        OutingBlock.UnskilledClass => "clase sin habilidades todavía",
        OutingBlock.Rank => "rango insuficiente",
        OutingBlock.NoClass => "sin clase todavía",
        OutingBlock.Injured => "con heridas graves",
        _ => "",
    };

    void SelectOutingMission(Mission m)
    {
        outingMission = m;
        outingPicked.RemoveAll(n => !n || n.Current is not (State.Idle or State.Chatting) || !OutingRules.CanJoin(n.Data, m, guild));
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
        if (outingMission == null || !missions.Contains(outingMission))
            SelectOutingMission(missions.Count > 0 ? missions[0] : null);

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
        if (!space && !enter) return;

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
        GUILayout.Label("[ Salir en persona ]", UiTheme.WindowTitle, GUILayout.Width(textW));
        if (PreparedOuting != null)
        {
            GUI.contentColor = UiTheme.AccentColor;
            GUILayout.Label($"Grupo actual en escolta: {FormatPartyNames(PreparedOuting.Party)} → {PreparedOuting.Mission.Name}", UiTheme.WindowText, GUILayout.Width(textW - 20f));
            GUI.contentColor = prevColor;
        }
        var dungeons = AvailableOutingDungeons();
        var errands = AvailableOutingErrands();
        var missions = new List<Mission>(dungeons.Count + errands.Count);
        missions.AddRange(dungeons);
        missions.AddRange(errands);
        if (outingMission == null || !missions.Contains(outingMission))
            SelectOutingMission(missions.Count > 0 ? missions[0] : null);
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
        if (missions.Count == 0)
        {
            GUILayout.Label("No hay mazmorras ni encargos disponibles ahora en el tablón.", UiTheme.WindowText, GUILayout.Width(textW - 20f));
        }
        else
        {
            if (dungeons.Count > 0)
            {
                GUILayout.Label("Contratos de mazmorra:", UiTheme.WindowText, GUILayout.Width(textW - 20f));
                for (int i = 0; i < dungeons.Count; i++)
                {
                    var m = dungeons[i];
                    bool selected = m == outingMission;
                    bool focused = outingCursor == i;
                    GUI.contentColor = (selected || focused) ? UiTheme.AccentColor : prevColor;
                    string mark = (focused ? "> " : "  ") + (selected ? "● " : "○ ");
                    if (GUILayout.Button($"{mark}[{m.Rank}] {m.Name} · {Currency.Format(m.Reward)}", UiTheme.Button, GUILayout.Width(textW - 16f)))
                    {
                        outingCursor = i;
                        SelectOutingMission(m);
                    }
                    GUI.contentColor = prevColor;
                }
            }

            if (errands.Count > 0)
            {
                if (dungeons.Count > 0) GUILayout.Space(6);
                GUILayout.Label("Encargos:", UiTheme.WindowText, GUILayout.Width(textW - 20f));
                for (int j = 0; j < errands.Count; j++)
                {
                    int i = dungeons.Count + j;
                    var m = errands[j];
                    bool selected = m == outingMission;
                    bool focused = outingCursor == i;
                    GUI.contentColor = (selected || focused) ? UiTheme.AccentColor : prevColor;
                    string mark = (focused ? "> " : "  ") + (selected ? "● " : "○ ");
                    if (GUILayout.Button($"{mark}{OutingErrandRowText(m)}", UiTheme.Button, GUILayout.Width(textW - 16f)))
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
                GUILayout.Label(posterErrand.Title ?? posterMission.Name ?? "Encargo", UiTheme.NoteTitle, GUILayout.Width(textW - 36f));
                if (!string.IsNullOrWhiteSpace(posterErrand.Body))
                    GUILayout.Label(posterErrand.Body, UiTheme.NoteText, GUILayout.Width(textW - 36f));
                if (!string.IsNullOrWhiteSpace(posterErrand.SignerName))
                    GUILayout.Label($"— {posterErrand.SignerName}", UiTheme.NoteText, GUILayout.Width(textW - 36f));
                GUILayout.EndVertical();
            }

            GUILayout.Space(6);
            string pickPrompt = ErrandBoardTuning.IsPlayableErrand(outingMission)
                ? $"Aventureros en el salón (hasta {OutingTuning.PartySize}: {outingPicked.Count}/{OutingTuning.PartySize}):"
                : $"Aventureros en el salón (elige {OutingTuning.PartySize}: {outingPicked.Count}/{OutingTuning.PartySize}):";
            GUILayout.Label(pickPrompt, UiTheme.WindowText, GUILayout.Width(textW - 20f));
            if (idle.Count == 0)
            {
                GUILayout.Label("No hay aventureros descansando en el salón.", UiTheme.WindowText, GUILayout.Width(textW - 20f));
            }
            else
            {
                int eligibleIdx = 0;
                foreach (var npc in idle)
                {
                    var a = npc.Data;
                    var block = OutingRules.BlockReason(a, outingMission, guild);
                    string info = $"{SpanishText.Polish(a.ShownName)} · {DisplayText.ClassOf(a)} {a.Rank}·nv {a.Level}";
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
        if (GUILayout.Button($"{(confirmFocused ? "> " : "")}Preparar salida (Enter)", canConfirm ? UiTheme.Button : UiTheme.ButtonOff, GUILayout.Width(textW - 16f)))
            ConfirmOuting();
        GUI.contentColor = prevColor;
        GUI.enabled = true;
        if (PreparedOuting != null)
        {
            bool cancelFocused = outingCursor == cancelRow;
            GUI.contentColor = cancelFocused ? UiTheme.AccentColor : prevColor;
            if (GUILayout.Button($"{(cancelFocused ? "> " : "")}Cancelar misión preparada (Supr)", UiTheme.Button, GUILayout.Width(textW - 16f)))
                CancelPreparedOuting();
            GUI.contentColor = prevColor;
        }
        GUILayout.Label("O o Esc: cerrar", UiTheme.WindowSmall, GUILayout.Width(textW));
    }

    void ReleasePreparedEscorts()
    {
        if (AdventurerMode && playerAvatar) playerAvatar.Rest();
        if (PreparedOuting?.Party == null) return;
        var allNpcs = FindObjectsByType<AdventurerNpc>();
        foreach (var member in PreparedOuting.Party)
        {
            var npc = Array.Find(allNpcs, n => n && n.Data == member);
            if (npc && npc.Current == State.Escorting) npc.StopEscort();
        }
    }

    void CancelPreparedOuting()
    {
        if (PreparedOuting == null) return;
        var mission = PreparedOuting.Mission;
        ReleasePreparedEscorts();
        PreparedOuting = null;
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
        if (guild.IsBloodMoon) guild.EmpowerForBloodMoon(outingMission);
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
                : "La misión preparada ya no está disponible; elegí otra (tecla O)");
            return;
        }

        var allNpcs = FindObjectsByType<AdventurerNpc>();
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
                    : "Los aventureros elegidos ya no están listos; elegí otra vez (tecla O)");
                return;
            }
            departing.Add(npc);
        }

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
        SceneSwitch.Load(ArenaBootstrap.SceneName, ArenaBootstrap.Boot, title, isErrand ? "Preparando el bosque…" : "Preparando la mazmorra…");
    }

    // The player's combat experience (kills in the arena, the contract bonus): logs it and the level-ups; saves only when asked,
    // so the contract bonus does not save in the middle of settling the outing.
    void CollectBossExperience(int amount, bool save = true)
    {
        if (amount <= 0) return;
        int levels = guild.GainPlayerExperience(amount);
        string label = AdventurerMode ? $"Experiencia de {guild.PlayerAdventurer.ShownName}" : "Experiencia del Jefe";
        Log($"{label}: +{amount}" + (levels > 0 ? $" · ¡sube a nivel {guild.PlayerStats.Level}! ({levels * StatTuning.PointsPerLevel} puntos por repartir en Atributos y {levels} de pasiva en Habilidades)" : ""));
        if (levels > 0 && guild.PendingSkillChoices > 0) ShowFloatingNote("Tienes una habilidad nueva para elegir: Tab, pestaña Habilidades");
        if (save) Save();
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
        ArenaBootstrap.PendingBossScars.Clear();
        ScarRules.StampBruises(guild?.PlayerLook, guild?.Day ?? 0); // also the ones the arena already wrote into this same look
        if (!applied) return;
        SpawnPlayerBody();
        Save();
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
            AdvanceDay((float)ret.ElapsedSeconds, keep: mission);
            guild.ClaimOutingDead(mission, fallen); // a settled outing does this inside SettleOuting
            Log($"Salida en persona · {mission.Name} · abandonada (el contrato vuelve al tablón; se pierde el botín que no entró en la mochila)");
            returnTitle = $"SALIDA ABANDONADA · [{mission.Rank}] {mission.Name}";
            if (guild.PlayerAdventurer is Adventurer abandonedPlayer && playerKillExperience > 0)
                returnCompanionLines.Add($"{abandonedPlayer.ShownName} (tú): volvió · +{playerKillExperience} exp · sin paga");
            for (int i = 0; i < partyOut.Length; i++)
            {
                var a = partyOut[i];
                if (a == null) continue;
                int prevLevel = a.Level;
                int killXp = KillXp(i);
                if (!dead.Contains(a) && killXp > 0) a.GainExperience(killXp);
                string lvlNote = a.Level > prevLevel ? $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "") : "";
                if (dead.Contains(a))
                    returnCompanionLines.Add($"{a.ShownName}: murió en combate");
                else if (fallen.Contains(a))
                {
                    Log($"   {a.ShownName}: volvió inconsciente · +{killXp} exp de antes de caer{lvlNote}", actor: a);
                    returnCompanionLines.Add($"{a.ShownName}: volvió inconsciente · +{killXp} exp de antes de caer · sin paga{lvlNote}");
                }
                else
                {
                    Log($"   {a.ShownName}: volvió al gremio · +{killXp} de experiencia{lvlNote}", actor: a);
                    returnCompanionLines.Add($"{a.ShownName}: volvió al gremio · +{killXp} exp · sin paga{lvlNote}");
                }
            }
            returnHaulLines.Add("El contrato vuelve al tablón; se pierde el botín que no entró en tu mochila (lo de la mochila sigue contigo).");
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
        AdvanceDay((float)ret.ElapsedSeconds);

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
            returnTitle = $"¡CONTRATO CUMPLIDO! · [{mission.Rank}] {mission.Name}";
            int contractBonus = guild.OutingContractBonus(mission.Rank);
            CollectBossExperience(contractBonus, false);
            Log($"Salida en persona · {mission.Name} · {DisplayText.Of(outcome.Result)} · la Corona pagó {Currency.Format(outcome.Profit + mission.Reward)}, quedan {Currency.Format(outcome.Profit)} al gremio"
                + Withholding(debtBefore) + TavernNote(outcome));
            if (playerAdv != null)
            {
                int playerPaid = playerAdv.Copper - playerCopperBefore;
                string playerLvlNote = playerAdv.Level > playerLevelBefore
                    ? $" · ¡sube a nivel {playerAdv.Level}!" + (playerAdv.IsHero ? " (¡Héroe!)" : "")
                    : "";
                Log($"   {playerAdv.ShownName}: +{Currency.Format(playerPaid)} · +{contractBonus} de experiencia por contrato{playerLvlNote}", actor: playerAdv);
                returnCompanionLines.Add($"{playerAdv.ShownName} (tú): volvió · +{Currency.Format(playerPaid)} · +{playerKillExperience + contractBonus} exp{playerLvlNote}");
            }
            for (int i = 0; i < partyOut.Length; i++)
            {
                var a = partyOut[i];
                int paid = a.Copper - copperBefore[i];
                int killXp = KillXp(i);
                string lvlNote = a.Level > levelBefore[i] ? $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "") : "";
                if (dead.Contains(a))
                {
                    returnCompanionLines.Add($"{a.ShownName}: murió en combate");
                    continue;
                }
                if (fallen.Contains(a))
                {
                    int downXp = killXp + guild.OutingBonus(mission.Rank, down: true);
                    Log($"   {a.ShownName}: volvió inconsciente · +{Currency.Format(paid)} · +{downXp} de experiencia{lvlNote}", actor: a);
                    returnCompanionLines.Add($"{a.ShownName}: volvió inconsciente · +{Currency.Format(paid)} · +{downXp} exp{lvlNote}");
                    continue;
                }
                int xp = killXp + contractBonus;
                string line = $"   {a.ShownName}: +{Currency.Format(paid)} · +{xp} de experiencia{lvlNote}";
                string summaryLine = $"{a.ShownName}: volvió · +{Currency.Format(paid)} · +{xp} exp{lvlNote}";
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
                ? $"Monedas recogidas: +{Currency.Format(haulCopper)} (tu parte: +{Currency.Format(haulDist.PlayerCopper)})"
                : "Monedas recogidas: +0c");
            if (haulCopper > 0)
                Log($"   Botín en cobre: +{Currency.Format(haulCopper)} repartido con el grupo (tu parte +{Currency.Format(haulDist.PlayerCopper)})", actor: playerAdv);
            if (playerAdv == null) // the Boss in person: his share of the coins goes to his purse; the contract's money to the till
                returnCompanionLines.Insert(0, $"Jefe: volvió · +{Currency.Format(outcome.BossPay)} de sueldo · +{playerKillExperience + contractBonus} exp · tu parte de las monedas +{Currency.Format(haulDist.PlayerCopper)} · el gremio cobra {Currency.Format(outcome.Profit)}");

            if (ret.Haul != null && ret.Haul.Resources.Count > 0)
            {
                var resParts = new List<string>(ret.Haul.Resources.Count);
                foreach (var pair in ret.Haul.Resources)
                {
                    var res = narrative?.FindResource(pair.Key);
                    string label = res != null ? (pair.Value == 1 ? res.Unit : res.Units) : pair.Key;
                    resParts.Add($"{pair.Value} {label}");
                }
                string joined = string.Join(", ", resParts);
                string overflowNote = AdventurerMode && haulDist.ResourcesToStorage.Count > 0 ? " (excedente al depósito personal)" : "";
                Log(AdventurerMode ? $"   Recursos a tu mochila: {joined}{overflowNote}" : $"   Recursos al almacén (no entraron en la mochila): {joined}");
                returnHaulLines.Add(AdventurerMode ? $"Recursos: {joined}{overflowNote}" : $"Al almacén (mochila llena): {joined}");
            }
            else if (AdventurerMode)
            {
                returnHaulLines.Add("Recursos: ninguno");
            }

            if (ret.Haul != null && ret.Haul.Weapons.Count > 0)
            {
                var weaponParts = new List<string>(ret.Haul.Weapons.Count);
                foreach (var w in ret.Haul.Weapons)
                    weaponParts.Add($"{DisplayText.WeaponName(w)} [{DisplayText.Of(w.Rarity)}]");
                string joined = string.Join(", ", weaponParts);
                string overflowNote = AdventurerMode && haulDist.WeaponsToStorage.Count > 0 ? " (excedente al depósito personal)" : "";
                Log(AdventurerMode ? $"   Armas a tu mochila: {joined}{overflowNote}" : $"   Armas al almacén (no entraron en la mochila): {joined}");
                returnHaulLines.Add(AdventurerMode ? $"Armas: {joined}{overflowNote}" : $"Armas al almacén (mochila llena): {joined}");
            }

            if (ret.Haul != null && ret.Haul.HasCore)
            {
                Log("   Núcleo entregado a la Corona");
                ReturnSummaryHasCrownBlock = true;
                int repDelta = guild.Reputation - guildRepBefore;
                int crownPaid = outcome.Profit + mission.Reward;
                returnCrownLines.Add($"Prestigio con la Corona: +{repDelta} (total {guild.Reputation})");
                returnCrownLines.Add($"Pago de la Corona por el contrato: {Currency.Format(crownPaid)} ({Currency.Format(outcome.Profit)} al gremio{Withholding(debtBefore)})");
                int corePaid = guild.PayForCore(ret.Haul, mission, true);
                Log(AdventurerMode
                    ? $"   La Corona te pagó {Currency.Format(corePaid)} por el núcleo"
                    : $"   La Corona pagó {Currency.Format(corePaid)} por el núcleo", actor: playerAdv);
                returnCrownLines.Add(AdventurerMode
                    ? $"Pago de la Corona por el núcleo (para ti): +{Currency.Format(corePaid)} (la mitad de los sueldos de la misión)"
                    : $"Pago de la Corona por el núcleo: +{Currency.Format(corePaid)} (la mitad de los sueldos de la misión)");
            }
        }
        else
        {
            returnTitle = $"DERROTA · [{mission.Rank}] {mission.Name}";
            Log($"Salida en persona · {mission.Name} · {DisplayText.Of(outcome.Result)} · sin paga ni botín (reputación {outcome.Reputation}); se pierde el botín que no entró en la mochila");
            for (int i = 0; i < partyOut.Length; i++)
            {
                var a = partyOut[i];
                bool isFallen = fallen.Contains(a);
                int killXp = KillXp(i);
                string lvlNote = a.Level > levelBefore[i] ? $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "") : "";
                if (dead.Contains(a))
                    returnCompanionLines.Add($"{a.ShownName}: murió en combate");
                else if (isFallen)
                {
                    Log($"   {a.ShownName}: volvió inconsciente · +{killXp} exp de antes de caer{lvlNote}", actor: a);
                    returnCompanionLines.Add($"{a.ShownName}: volvió inconsciente · +{killXp} exp de antes de caer · sin paga{lvlNote}");
                }
                else
                {
                    Log($"   {a.ShownName}: vuelve · +{killXp} de experiencia{lvlNote}", actor: a);
                    returnCompanionLines.Add($"{a.ShownName}: volvió · +{killXp} exp · sin paga{lvlNote}");
                }
            }
            if (playerAdv == null) returnCompanionLines.Insert(0, $"Jefe: volvió · +{playerKillExperience} exp · sin paga");
            returnHaulLines.Add("Sin paga; se pierde el botín que no entró en tu mochila (lo de la mochila sigue contigo).");
            foreach (var t in outcome.Stolen)
            {
                bool mine = t.Who == null || t.Who == playerAdv;
                string line = mine ? $"Te robaron {TheftText(t)}" : $"A {t.Who.ShownName} le robaron {TheftText(t)}";
                Log("   " + line, actor: t.Who);
                returnHaulLines.Add(line);
            }
        }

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
        AdvanceDay((float)elapsedSeconds);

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
                ? (int)Math.Round(mission.Reward * progress)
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
        }

        var surplus = ErrandBoardTuning.ComputeSurplus(errand, ret.ErrandGathered, errandOutcome.Result, ret.GroupFell);
        bool bossAlone = settlementParty.Count == 0;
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
        var outcome = guild.SettleErrand(settlementParty, mission, errandOutcome, fallen, null, null, rng, lootCopper, bossInPerson: true);
        var carried = guild.CarryHome(carriedHome);

        int KillXp(int slot) => ret.CompanionExperience != null && slot < ret.CompanionExperience.Length
            ? Math.Max(0, ret.CompanionExperience[slot])
            : 0;

        returnTitle = errandOutcome.Result switch
        {
            ErrandResult.Completed => $"¡ENCARGO CUMPLIDO! · [{mission.Rank}] {mission.Name}",
            ErrandResult.Partial => $"ENCARGO A MEDIAS · [{mission.Rank}] {mission.Name}",
            _ => $"ENCARGO FALLIDO · [{mission.Rank}] {mission.Name}",
        };
        returnHaulHeading = "Sobrante";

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
            returnGoalLines.Add($"Objetivos cumplidos: {goalsCompleted}/{errand.Goals.Count}");
            returnGoalLines.AddRange(perGoalLines);
        }

        if (errandOutcome.Result == ErrandResult.Failed)
        {
            Log($"Encargo · {mission.Name} · {DisplayText.Of(outcome.Result)} · sin paga (reputación {outcome.Reputation})");
        }
        else
        {
            int wagesPaid = livingParty.Count > 0 ? totalPaid : 0;
            Log($"Encargo · {mission.Name} · {DisplayText.Of(outcome.Result)} · la Corona pagó {Currency.Format(outcome.Profit + wagesPaid)}, quedan {Currency.Format(outcome.Profit)} al gremio"
                + Withholding(debtBefore) + TavernNote(outcome));
        }

        if (playerAdv != null)
        {
            int playerPaid = payByMember.TryGetValue(playerAdv, out int p) ? p : 0;
            int playerMissionXp = missionXpByMember.TryGetValue(playerAdv, out int mx) ? mx : 0;
            int playerTotalXp = playerKillExperience + playerMissionXp;
            string playerLvlNote = playerAdv.Level > playerLevelBefore
                ? $" · ¡sube a nivel {playerAdv.Level}!" + (playerAdv.IsHero ? " (¡Héroe!)" : "")
                : "";
            Log($"   {playerAdv.ShownName}: +{Currency.Format(playerPaid)} · +{playerTotalXp} de experiencia{playerLvlNote}", actor: playerAdv);
            returnCompanionLines.Add($"{playerAdv.ShownName} (tú): +{Currency.Format(playerPaid)} · +{playerTotalXp} exp{playerLvlNote}");
        }
        else if (playerKillExperience > 0 || bossAlone || outcome.BossPay > 0)
        {
            string pay = outcome.BossPay > 0 ? $" · +{Currency.Format(outcome.BossPay)} de sueldo" : "";
            string earned = $" · el gremio cobra {Currency.Format(outcome.Profit)}";
            returnCompanionLines.Add($"Jefe: +{playerKillExperience} exp{pay}{earned}");
        }

        for (int i = 0; i < partyOut.Length; i++)
        {
            var a = partyOut[i];
            if (a == null) continue;
            if (dead.Contains(a))
            {
                returnCompanionLines.Add($"{a.ShownName}: murió en combate");
                continue;
            }
            int killXp = KillXp(i);
            if (killXp > 0) a.GainExperience(killXp);
            int paid = payByMember.TryGetValue(a, out int p) ? p : 0;
            int compMissionXp = missionXpByMember.TryGetValue(a, out int mx) ? mx : 0;
            int totalXp = compMissionXp + killXp;
            string lvlNote = a.Level > levelBefore[i] ? $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "") : "";
            string status = fallen.Contains(a) ? "volvió inconsciente" : "volvió";
            Log($"   {a.ShownName}: {status} · +{Currency.Format(paid)} · +{totalXp} de experiencia{lvlNote}", actor: a);
            returnCompanionLines.Add($"{a.ShownName}: {status} · +{Currency.Format(paid)} · +{totalXp} exp{lvlNote}");
        }

        var survivors = livingParty.FindAll(a => !fallen.Contains(a));
        string ResourceList(Dictionary<string, int> units)
        {
            var parts = new List<string>(units.Count);
            foreach (var pair in units)
            {
                var res = guild.Story?.FindResource(pair.Key);
                parts.Add($"{pair.Value} {(res != null ? (pair.Value == 1 ? res.Unit : res.Units) : pair.Key)}");
            }
            return string.Join(", ", parts);
        }
        if (carried.ResourcesToBackpack.Count > 0)
        {
            string joined = ResourceList(carried.ResourcesToBackpack);
            Log($"   Sobrante a tu mochila: {joined}");
            returnHaulLines.Add($"A tu mochila: {joined}");
        }
        if (carried.ResourcesToStorage.Count > 0)
        {
            string joined = ResourceList(carried.ResourcesToStorage);
            string to = AdventurerMode ? "al depósito personal" : "al almacén";
            Log($"   Mochila llena, sobrante {to}: {joined}");
            returnHaulLines.Add($"Mochila llena, {to}: {joined}");
        }
        if (carried.ResourcesToBackpack.Count == 0 && carried.ResourcesToStorage.Count == 0)
            returnHaulLines.Add(ret.GroupFell ? "No trajiste nada: el grupo cayó y se perdió lo recogido." : "No trajiste nada.");
        if (lootCopper > 0 && (survivors.Count > 0 || bossAlone))
        {
            string to = bossAlone ? "a tu bolsa" : "repartido en el grupo";
            Log($"   Monedas encontradas: {Currency.Format(lootCopper)} ({to})");
            returnHaulLines.Add($"Monedas encontradas: {Currency.Format(lootCopper)} ({to})");
        }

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
        var allNpcs = FindObjectsByType<AdventurerNpc>();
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
        if (returnCompanionLines.Count == 0) returnCompanionLines.Add("Fuiste solo.");
        var parts = new List<string> { returnTitle };
        parts.AddRange(returnGoalLines);
        parts.AddRange(returnCompanionLines);
        parts.AddRange(returnHaulLines);
        if (ReturnSummaryHasCrownBlock)
        {
            parts.Add("Núcleo entregado a la Corona");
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
    const float ReturnSummaryBaseWidth = 660f, ReturnSummaryBaseHeight = 560f, ReturnSummaryButtonHeight = 36f;
    const float SummaryTitleBaseFont = 19f, SummarySectionBaseFont = 14f, CrownTitleBaseFont = 15f;
    GUIStyle summaryTitleStyle, summarySectionStyle, crownBlockStyle, crownTitleStyle;
    int summaryStylesVersion = -1;
    Vector2 returnSummaryScroll;

    void EnsureSummaryStyles()
    {
        if (summaryTitleStyle != null && summaryStylesVersion == UiTheme.Version) return;
        summaryStylesVersion = UiTheme.Version;
        float s = UiTheme.Scale;
        summaryTitleStyle = new GUIStyle(UiTheme.WindowTitle) { fontSize = Mathf.RoundToInt(SummaryTitleBaseFont * s), fontStyle = FontStyle.Bold, wordWrap = true };
        summarySectionStyle = new GUIStyle(UiTheme.WindowText) { fontSize = Mathf.RoundToInt(SummarySectionBaseFont * s), fontStyle = FontStyle.Bold, wordWrap = true };
        crownBlockStyle = new GUIStyle(UiTheme.Window);
        crownTitleStyle = new GUIStyle(UiTheme.WindowText) { fontSize = Mathf.RoundToInt(CrownTitleBaseFont * s), fontStyle = FontStyle.Bold, wordWrap = true };
        crownTitleStyle.normal.textColor = new Color(1f, 0.86f, 0.35f);
    }

    void DrawReturnSummary()
    {
        if (!ReturnSummaryOpen) return;
        EnsureSummaryStyles();

        float s = UiTheme.Scale;
        float w = Mathf.Min(Mathf.Round(ReturnSummaryBaseWidth * s), Screen.width - 40f);
        float h = Mathf.Min(Mathf.Round(ReturnSummaryBaseHeight * s), Screen.height - 40f);
        Rect area = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUILayout.BeginArea(area, UiTheme.Window);
        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.Label(returnTitle ?? "", summaryTitleStyle);
        GUILayout.Space(Mathf.Round(8f * s));

        returnSummaryScroll = GUILayout.BeginScrollView(returnSummaryScroll, GUILayout.ExpandHeight(true));
        if (returnGoalLines.Count > 0)
        {
            GUILayout.Label("Objetivos", summarySectionStyle);
            foreach (var line in returnGoalLines)
                GUILayout.Label("  " + line, UiTheme.WindowText);
            GUILayout.Space(Mathf.Round(8f * s));
        }

        GUILayout.Label("Grupo", summarySectionStyle);
        foreach (var line in returnCompanionLines)
        {
            GUILayout.BeginVertical(UiTheme.Window);
            GUILayout.Label(line.Replace(" · ", "\n"), UiTheme.WindowText);
            GUILayout.EndVertical();
            GUILayout.Space(Mathf.Round(4f * s));
        }

        GUILayout.Space(Mathf.Round(8f * s));
        GUILayout.Label(returnHaulHeading ?? "Botín traído", summarySectionStyle);
        foreach (var line in returnHaulLines)
            GUILayout.Label("  " + line, UiTheme.WindowText);

        if (ReturnSummaryHasCrownBlock)
        {
            GUILayout.Space(Mathf.Round(10f * s));
            GUILayout.BeginVertical(crownBlockStyle);
            GUILayout.Label("Núcleo entregado a la Corona", crownTitleStyle);
            foreach (var line in returnCrownLines)
                GUILayout.Label("  " + line, UiTheme.WindowText);
            GUILayout.EndVertical();
        }
        GUILayout.EndScrollView();

        GUILayout.Space(Mathf.Round(6f * s));
        if (UiTheme.FitButton("Continuar (Enter / E)", UiTheme.Button, Mathf.Round(ReturnSummaryButtonHeight * s)))
            CloseReturnSummary();
        GUILayout.EndArea();
        UiTheme.Corners(area);
    }
}
