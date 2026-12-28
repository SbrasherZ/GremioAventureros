using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Parchment contract-board window opened with E or left click when facing the hall's mission board.
public partial class GuildBootstrap
{
    const float ContractBoardReach = 3.5f;
    const float ContractBoardAngle = 35f;
    const float ContractBoardCenterHeight = 1.575f;
    const float ContractsMenuWidth = 820f;
    const float ContractsMenuHeight = 520f;
    const float ContractsRankWidth = 44f;
    const float ContractsKindWidth = 104f;
    const float ContractsRewardWidth = 96f;
    const float ContractsTimingWidth = 132f;
    const float ContractsTearWidth = 74f;
    const float ContractsTearHeight = 24f;

    bool showContractsMenu;
    Vector2 contractsMenuScroll;
    Mission selectedBoardMission;
    Mission hoveredBoardMission;
    Mission pendingHoverBoardMission;
    GUIStyle contractsHeaderStyle, contractsRowStyle, contractsHintStyle, contractsPosterTitleStyle;
    int contractsStylesVersion = -1;

    public bool ContractsMenuShown => showContractsMenu;

    public bool TearContractFromBoard(Mission mission)
    {
        if (guild == null || mission == null || !guild.TearContract(mission)) return false;
        Log(Loc.IsEnglish ? $"The Guildmaster tore down contract \"{mission.Name}\"" : $"El Jefe rompe el contrato «{mission.Name}»");
        RefreshBoards();
        Save();
        return true;
    }

    // The Boss takes a paper and needs no counter: an errand is ready to leave at once, alone or with whoever joins;
    // a dungeon opens the outing panel to choose its two companions.
    public bool TakeContractAsBoss(Mission mission)
    {
        if (!BossRole || mission == null) return false;
        int row = AvailableOutingMissions().IndexOf(mission);
        if (row < 0) return false;
        CloseContractsMenu();
        if (ErrandBoardTuning.IsPlayableErrand(mission))
        {
            outingMission = mission;
            outingPicked.Clear();
            ConfirmOuting();
            ShowFloatingNote(Loc.IsEnglish
                ? $"Accepted \"{mission.Name}\": head out the gate, or talk to adventurers to invite up to {OutingTuning.PartySize}"
                : $"Tomaste «{mission.Name}»: sal por el portón, o antes suma hasta {OutingTuning.PartySize} hablando con ellos");
            return true;
        }
        OpenOutingPanel();
        SelectOutingMission(mission);
        inviteMission = mission;
        outingCursor = row;
        return true;
    }

    static ContractKind ContractKindOf(Mission m) =>
        m.IsAscension ? ContractKind.Ascension
        : m.IsDungeon ? ContractKind.Dungeon
        : !string.IsNullOrEmpty(m.Gathers) ? ContractKind.Gathering
        : ContractKind.Job;

    Mission MatchBoardContract(ContractRow row, HashSet<Mission> matched)
    {
        foreach (var m in guild.Board)
        {
            if (m == null || m.PostedDay <= 0 || m.Personal || matched.Contains(m)) continue;
            int daysLeft = ContractList.DaysLeft(guild, m);
            if ((m.Name ?? "") == row.Name && m.Rank == row.Rank && m.Reward == row.Reward
                && m.Night == row.Night && m.BloodMoon == row.BloodMoon
                && ContractKindOf(m) == row.Kind && daysLeft == row.DaysLeft)
            {
                matched.Add(m);
                return m;
            }
        }
        return null;
    }

    bool AtMissionBoard
    {
        get
        {
            if (!player || !cam || guild == null || !GuildHall.HallBoard) return false;
            Vector3 p = player.transform.position;
            Vector3 boardPos = GuildHall.MissionBoardSpot;
            float dx = p.x - boardPos.x, dz = p.z - boardPos.z;
            if (dx * dx + dz * dz > ContractBoardReach * ContractBoardReach) return false;

            Vector3 boardForward = Quaternion.Euler(0f, GuildHall.MissionBoardYaw, 0f) * Vector3.back;
            if (Vector3.Dot(p - boardPos, boardForward) <= 0f) return false;

            Vector3 boardCenter = boardPos + Vector3.up * ContractBoardCenterHeight;
            Vector3 toBoard = boardCenter - cam.position;
            return toBoard.sqrMagnitude < 0.0001f || Vector3.Angle(cam.forward, toBoard) <= ContractBoardAngle;
        }
    }

    bool CanOpenContractsMenu() =>
        !building && !NearGate() && !(AtCounter && HasCounterRequest) && !AtBossChair
        && !AtStorage && !AtShopCounter && openShop == null
        && !showStorageMenu && !showShowcaseMenu && !showBossMenu && !showPlotNote && !showTradeNote && !showPartyNote
        && !showPause && !showOuting && !showLog && !showReports && !showWall && !showTown && !chatOpen
        && !ReturnSummaryOpen && !MapOpen && inspectedNpc == null
        && AtMissionBoard;

    bool ContractsMenuOpen(Keyboard keyboard, Mouse mouse)
    {
        if (showContractsMenu)
        {
            if (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                CloseContractsMenu();
            return true;
        }

        bool trigger = keyboard.eKey.wasPressedThisFrame || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        if (trigger && CanOpenContractsMenu())
        {
            OpenContractsMenu();
            return true;
        }
        return false;
    }

    void OpenContractsMenu()
    {
        if (showContractsMenu) return;
        showContractsMenu = true;
        contractsMenuScroll = Vector2.zero;
        selectedBoardMission = hoveredBoardMission = pendingHoverBoardMission = null;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseContractsMenu()
    {
        if (!showContractsMenu) return;
        showContractsMenu = false;
        selectedBoardMission = hoveredBoardMission = pendingHoverBoardMission = null;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void EnsureContractsStyles()
    {
        if (contractsHeaderStyle != null && contractsStylesVersion == UiTheme.Version) return;
        contractsStylesVersion = UiTheme.Version;
        Color ink = UiTheme.NoteTextColor;
        Color mutedInk = Color.Lerp(ink, UiTheme.NoteBgColor, 0.3f);
        contractsHeaderStyle = new GUIStyle(UiTheme.NoteText)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
        };
        contractsRowStyle = new GUIStyle(UiTheme.NoteText);
        contractsHintStyle = new GUIStyle(UiTheme.NoteText)
        {
            fontSize = UiTheme.SmallFontSize,
        };
        contractsHintStyle.normal.textColor = contractsHintStyle.hover.textColor =
            contractsHintStyle.active.textColor = contractsHintStyle.focused.textColor = mutedInk;
        contractsPosterTitleStyle = new GUIStyle(UiTheme.NoteText)
        {
            fontStyle = FontStyle.Bold,
        };
    }

    void DrawContractsMenu()
    {
        if (!showContractsMenu || guild == null) return;
        EnsureContractsStyles();

        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round(ContractsMenuWidth * s), Screen.width - 40f);
        float height = Mathf.Min(Mathf.Round(ContractsMenuHeight * s), Screen.height - 40f);
        float btnH = Mathf.Round(BossButtonHeight * s);
        float closeW = Mathf.Round(BossCloseButtonWidth * s);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        List<ContractRow> rows = ContractList.Build(guild);
        int expiringToday = 0;
        foreach (var r in rows)
            if (r.DaysLeft <= 1) expiringToday++;

        if (selectedBoardMission != null && !guild.Board.Contains(selectedBoardMission))
            selectedBoardMission = null;
        if (hoveredBoardMission != null && !guild.Board.Contains(hoveredBoardMission))
            hoveredBoardMission = null;
        Mission previewMission = hoveredBoardMission ?? selectedBoardMission;
        if (Event.current.type == EventType.Repaint)
            pendingHoverBoardMission = null;

        if (showKingdomSheet) area = DrawPinnedSheetBack(area, s);
        GUILayout.BeginArea(area, showKingdomSheet ? SheetPaperStyle : UiTheme.NoteBox);
        GUILayout.Label(showKingdomSheet ? Loc.T("Hoja del reino", "Kingdom charter") : Loc.T("Tablón de contratos", "Contract Board"), UiTheme.NoteTitle);
        GUILayout.Space(Mathf.Round(2f * s));
        Mission toTear = null;
        if (showKingdomSheet) DrawKingdomSheet(s, area.width);
        else
        {
        string openWord = Loc.IsEnglish ? "open" : (rows.Count == 1 ? "abierto" : "abiertos");
        GUILayout.Label(Loc.IsEnglish ? $"{rows.Count} {openWord} · expiring today: {expiringToday}" : $"{rows.Count} {openWord}, vencen hoy: {expiringToday}", contractsHeaderStyle);
        GUILayout.Space(Mathf.Round(8f * s));

        if (rows.Count == 0)
        {
            GUILayout.Label(Loc.T("No hay contratos abiertos en el tablón.", "No open contracts on the board."), contractsRowStyle);
            GUILayout.FlexibleSpace();
        }
        else
        {
            var matched = new HashSet<Mission>();
            contractsMenuScroll = GUILayout.BeginScrollView(contractsMenuScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            foreach (var row in rows)
            {
                var mission = MatchBoardContract(row, matched);
                if (DrawContractRow(row, mission, s))
                    toTear = mission;
                GUILayout.Space(Mathf.Round(4f * s));
            }
            GUILayout.EndScrollView();
        }
        }

        if (!showKingdomSheet && previewMission?.Errand is Errand previewErrand)
        {
            GUILayout.Space(Mathf.Round(6f * s));
            GUILayout.BeginVertical(UiTheme.NoteBox);
            GUILayout.Label(previewErrand.Title ?? "", contractsPosterTitleStyle);
            if (!string.IsNullOrWhiteSpace(previewErrand.Body))
                GUILayout.Label(previewErrand.Body, contractsRowStyle);
            if (!string.IsNullOrWhiteSpace(previewErrand.SignerName))
                GUILayout.Label($"— {previewErrand.SignerName}", contractsHintStyle);
            GUILayout.EndVertical();
        }

        GUILayout.Space(Mathf.Round(4f * s));
        int tearCost = Mathf.Abs(Guild.TornContractReputation);
        if (!showKingdomSheet)
        GUILayout.Label(AdventurerMode
            ? Loc.T("Tomar una mazmorra o encargo de bosque: después arma tu grupo y haz la fila del mostrador", "Take a dungeon or forest errand: then gather your party and queue at the counter")
            : Loc.IsEnglish
                ? $"Take: head out solo or with companions · Tearing a contract costs {tearCost} reputation"
                : $"Tomar: sales solo o con compañía · Romper un papel cuesta {tearCost} de reputación", contractsHintStyle);
        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.BeginHorizontal();
        DrawNoteCloseKeyHint();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton(showKingdomSheet ? Loc.T("Contratos", "Contracts") : Loc.T("Hoja del reino", "Kingdom charter"), UiTheme.NoteButton, closeW * 1.6f, btnH))
            showKingdomSheet = !showKingdomSheet;
        if (UiTheme.FitButton(Loc.T("Cerrar", "Close"), UiTheme.NoteButton, closeW, btnH))
            CloseContractsMenu();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();

        if (Event.current.type == EventType.Repaint)
            hoveredBoardMission = pendingHoverBoardMission;

        if (toTear != null) TearContractFromBoard(toTear);
        if (contractTaken != null)
        {
            var taken = contractTaken;
            contractTaken = null;
            if (AdventurerMode)
            {
                CloseContractsMenu();
                TakeContract(taken);
            }
            else TakeContractAsBoss(taken);
        }
    }

    static List<DungeonModifier> AnnouncedModifiers(Mission mission) => mission is { IsDungeon: true, PostedDay: > 0 }
        ? DungeonModifierRules.Roll(mission.DungeonSeed, mission.Rank, mission.BloodMoon) : new List<DungeonModifier>();

    bool DrawContractRow(ContractRow row, Mission mission, float s)
    {
        float rankW = Mathf.Round(ContractsRankWidth * s);
        float kindW = Mathf.Round(ContractsKindWidth * s);
        float rewardW = Mathf.Round(ContractsRewardWidth * s);
        float timingW = Mathf.Round(ContractsTimingWidth * s);
        float tearW = Mathf.Round(ContractsTearWidth * s);
        float tearH = Mathf.Round(ContractsTearHeight * s);

        string tags = ContractTags(row);
        string modTag = string.Join(", ", AnnouncedModifiers(mission).ConvertAll(m => DungeonModifierRules.Name(m, Loc.IsEnglish)));
        if (mission != null && guild.MemoryPlaceOf(mission) is string place && place != mission.Name)
            tags = tags.Length > 0 ? $"{place}, {tags}" : place;
        if (modTag.Length > 0) tags = tags.Length > 0 ? $"{tags}, {modTag}" : modTag;
        string title = tags.Length > 0 ? $"{row.Name} ({tags})" : row.Name;
        string timing = row.OpensAtHour is int openHour
            ? (Loc.IsEnglish ? $"opens at {openHour:00}:00" : $"abre a las {openHour:00}:00")
            : row.DaysLeft <= 1 ? Loc.T("vence hoy", "due today") : (Loc.IsEnglish ? $"{row.DaysLeft} days" : $"{row.DaysLeft} días");

        bool tear = false;
        GUILayout.BeginHorizontal();
        UiTheme.FitLabel($"[{row.Rank}]", contractsRowStyle, rankW, tearH);
        GUILayout.Label(title, contractsRowStyle, GUILayout.ExpandWidth(true));
        UiTheme.FitLabel(ContractKindLabel(row.Kind), contractsRowStyle, kindW, tearH);
        UiTheme.FitLabel(Currency.Format(row.Reward), contractsRowStyle, rewardW, tearH);
        UiTheme.FitLabel(timing, contractsRowStyle, timingW, tearH);
        bool prevEnabled = GUI.enabled;
        string cannotTake = mission != null && AdventurerMode ? PlayerCannotTake(mission) : null;
        bool canTake = mission != null && (AdventurerMode ? cannotTake == null : AvailableOutingMissions().Contains(mission));
        GUI.enabled = canTake;
        if (UiTheme.FitButton(Loc.T("Tomar", "Take"), UiTheme.NoteButton, tearW, tearH) && canTake)
            contractTaken = mission;
        if (!AdventurerMode) // the player's adventurer does not tear papers
        {
            bool canTear = mission != null && !mission.IsAscension;
            GUI.enabled = canTear;
            if (UiTheme.FitButton(Loc.T("Romper", "Tear"), UiTheme.NoteButton, tearW, tearH) && canTear)
                tear = true;
        }
        GUI.enabled = prevEnabled;
        GUILayout.EndHorizontal();

        if (mission != null && mission.Errand != null)
        {
            Rect rowRect = GUILayoutUtility.GetLastRect();
            if (Event.current.type == EventType.Repaint && rowRect.Contains(Event.current.mousePosition))
                pendingHoverBoardMission = mission;
            else if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && rowRect.Contains(Event.current.mousePosition))
                selectedBoardMission = mission;
        }
        if (cannotTake != null) // the adventurer sees why «Tomar» is off, under the button
        {
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.Label(cannotTake, contractsHintStyle);
            GUILayout.EndHorizontal();
        }
        return tear;
    }

    void DrawNoteCloseKeyHint()
    {
        float s = UiTheme.Scale;
        float minKeyW = Mathf.Round(22f * s);
        float gap = Mathf.Round(5f * s);
        var eContent = new GUIContent("E");
        Vector2 eSize = UiTheme.KeyCap.CalcSize(eContent);
        float eW = Mathf.Max(minKeyW, Mathf.Ceil(eSize.x) + 2f);
        var oContent = new GUIContent(Loc.T("o", "or"));
        Vector2 oSize = contractsHintStyle.CalcSize(oContent);
        var escContent = new GUIContent("Esc");
        Vector2 escSize = UiTheme.KeyCap.CalcSize(escContent);
        float escW = Mathf.Max(minKeyW, Mathf.Ceil(escSize.x) + 2f);
        float rowH = Mathf.Max(Mathf.Ceil(eSize.y), Mathf.Ceil(escSize.y));

        GUILayout.Label(eContent, UiTheme.KeyCap, GUILayout.Width(eW), GUILayout.Height(rowH));
        GUILayout.Space(gap);
        GUILayout.Label(oContent, contractsHintStyle, GUILayout.Width(Mathf.Ceil(oSize.x) + 2f), GUILayout.Height(rowH));
        GUILayout.Space(gap);
        GUILayout.Label(escContent, UiTheme.KeyCap, GUILayout.Width(escW), GUILayout.Height(rowH));
        GUILayout.Space(gap);
        GUILayout.Label(Loc.T("cerrar", "close"), contractsHintStyle, GUILayout.Height(rowH));
    }

    static string ContractKindLabel(ContractKind kind) => DisplayText.Of(kind);

    static string ContractTags(ContractRow row)
    {
        if (row.Stake == RivalStake.CrownSpecial) return Loc.T("Corona: para el primero", "Crown: first come");
        if (row.Stake == RivalStake.Race) return Loc.T("Desafío del gremio rival", "Rival guild challenge");
        if (row.Night && row.BloodMoon) return Loc.T("Noche, Luna de Sangre", "Night, Blood Moon");
        if (row.Night) return row.NightFoe switch
        {
            NightFoe.Asleep => Loc.T("Noche: duermen", "Night: asleep"),
            NightFoe.Undead => Loc.T("Noche: no muertos", "Night: undead"),
            _ => Loc.T("Noche", "Night"),
        };
        if (row.BloodMoon) return Loc.T("Luna de Sangre", "Blood Moon");
        return "";
    }
}
