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

    bool showContractsMenu;
    Vector2 contractsMenuScroll;
    Mission selectedBoardMission;

    public bool ContractsMenuShown => showContractsMenu;

    public bool TearContractFromBoard(Mission mission)
    {
        if (guild == null || mission == null || !(mission.Custom ? guild.CancelCustomErrand(mission) : guild.TearContract(mission))) return false;
        Log(Loc.IsEnglish ? $"The Guildmaster tore down contract \"{mission.Name}\"" : $"El Jefe rompe el contrato «{mission.Name}»");
        RefreshBoards();
        Save();
        return true;
    }

    // A job in a cave has no map to play it on: the guild's adventurers do it.
    static bool NotInPerson(Mission m) => m != null && !m.IsDungeon && !m.IsAscension && m.Errand != null && m.Rank <= ErrandBoardTuning.HighestPlayableRank && !ErrandBoardTuning.IsPlayableErrand(m);
    static string CaveJobNote => Loc.T("Este encargo lo hacen solo los aventureros del gremio", "Only the guild's adventurers do this job");

    // The Boss takes a paper and needs no counter: an errand is ready to leave at once, alone or with whoever joins;
    // a dungeon opens the outing panel to choose its two companions.
    public bool TakeContractAsBoss(Mission mission)
    {
        if (!BossRole || mission == null) return false;
        int row = AvailableOutingMissions().IndexOf(mission);
        if (row < 0) return false;
        CloseContractsMenu();
        if (ErrandBoardTuning.IsPlayableErrand(mission) && mission.MinParty <= 1) // one of his own that asks for more goes by the panel, like a dungeon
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
            if (m == null || !ContractList.Shown(m) || matched.Contains(m)) continue;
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
        selectedBoardMission = null;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseContractsMenu()
    {
        if (!showContractsMenu) return;
        showContractsMenu = false;
        selectedBoardMission = null;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    const float ContractRowHeight = 58f;
    GUIStyle contractsHeaderStyle, contractsRowStyle, contractsHintStyle, contractsPosterTitleStyle;
    int contractsStylesVersion = -1;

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
        var win = HudKit.BeginMenu(OfficeWidth, OfficeHeight, Loc.T("Tablón de contratos", "Contract board"), out bool close);
        showKingdomSheet = HudKit.Tabs(win.center.x + P(40f), win.y + P(15f), new[] { Loc.T("Contratos", "Contracts"), Loc.T("Hoja del reino", "Kingdom sheet") }, showKingdomSheet ? 1 : 0, centre: true) == 1;
        var page = new Rect(win.x + P(OfficePad), win.y + P(OfficeTop), win.width - P(OfficePad) * 2f, win.height - P(OfficeTop) - P(24f));
        Mission toTear = null, taken = null;
        if (showKingdomSheet)
        {
            EnsureContractsStyles();
            float s = UiTheme.Scale;
            var area = new Rect(page.x + page.width * 0.12f, page.y, page.width * 0.76f, page.height);
            area = DrawPinnedSheetBack(area, s);
            GUILayout.BeginArea(area, SheetPaperStyle);
            DrawKingdomSheet(s, area.width);
            GUILayout.EndArea();
        }
        else DrawContractsPage(page, out taken, out toTear);
        HudKit.EndMenu();

        if (close) CloseContractsMenu();
        else if (toTear != null) TearContractFromBoard(toTear);
        else if (taken != null)
        {
            if (AdventurerMode)
            {
                CloseContractsMenu();
                TakeContract(taken);
            }
            else TakeContractAsBoss(taken);
        }
    }

    static string TimeLeft(ContractRow row) => row.OpensAtHour is int hour ? Loc.T($"abre a las {hour}", $"opens at {hour}:00")
        : row.DaysLeft == ContractList.NoDeadline ? Loc.T("sin plazo", "no deadline") : row.DaysLeft <= 1 ? Loc.T("vence hoy", "due today") : Loc.T($"{row.DaysLeft} días", $"{row.DaysLeft} days");

    void DrawContractsPage(Rect page, out Mission taken, out Mission toTear)
    {
        taken = toTear = null;
        var rows = ContractList.Build(guild);
        var matched = new HashSet<Mission>();
        var missions = rows.ConvertAll(r => MatchBoardContract(r, matched));
        int today = 0;
        foreach (var r in rows) if (r.DaysLeft <= 1) today++;
        if (rows.Count == 0)
        {
            HudKit.Text(page, Loc.T("El tablón está vacío. Mañana llegan papeles nuevos.", "The board is empty. New papers arrive tomorrow."), 17f, HudKit.Dim, anchor: TextAnchor.MiddleCenter);
            return;
        }
        if (selectedBoardMission == null || !missions.Contains(selectedBoardMission))
        {
            if (selectedBoardMission != null) HudKit.Settle(); // torn, taken or run out: another paper comes under the mouse
            selectedBoardMission = missions.Find(m => m != null);
        }

        float sideW = P(470f), listW = page.width - sideW - P(24f), rowH = P(ContractRowHeight), gap = P(7f);
        HudKit.Text(new Rect(page.x, page.y, listW, P(24f)), (rows.Count == 1 ? Loc.T("1 abierto", "1 open") : Loc.T($"{rows.Count} abiertos", $"{rows.Count} open"))
            + (today > 0 ? Loc.T($" · <color=#ff8f98>{today} {(today == 1 ? "vence" : "vencen")} hoy</color>", $" · <color=#ff8f98>{today} due today</color>") : ""), 14f, HudKit.Dim);
        var view = new Rect(page.x, page.y + P(32f), listW, page.height - P(32f));
        contractsMenuScroll = HudKit.BeginScroll(view, contractsMenuScroll, rows.Count * (rowH + gap) - gap, out var inner);
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var r = new Rect(0f, i * (rowH + gap), inner.width, rowH);
            if (HudKit.Pick(r, missions[i] != null && missions[i] == selectedBoardMission) && missions[i] != null) selectedBoardMission = missions[i];
            HudKit.Badge(new Rect(r.x + P(13f), r.y + P(12f), P(33f), P(33f)), row.Rank);
            float tx = r.x + P(62f), rightW = P(130f), tw = r.width - P(62f) - rightW - P(10f);
            string tags = ContractTags(row);
            HudKit.Fit(new Rect(tx, r.y + P(5f), tw, P(27f)), row.Name, 16.5f, HudKit.White, big: true);
            HudKit.Fit(new Rect(tx, r.y + P(31f), tw, P(20f)), ContractKindLabel(row.Kind) + (tags != "" ? " · " + tags : ""), 13f, row.Night ? new Color(0.72f, 0.70f, 1f) : HudKit.Dim);
            HudKit.Fit(new Rect(r.xMax - rightW - P(12f), r.y + P(5f), rightW, P(27f)), Currency.Format(row.Reward), 17f, HudKit.Pale, big: true, anchor: TextAnchor.MiddleRight);
            HudKit.Fit(new Rect(r.xMax - rightW - P(12f), r.y + P(31f), rightW, P(20f)), TimeLeft(row), 13f, row.DaysLeft <= 1 && row.OpensAtHour == null ? HudKit.Danger : HudKit.Dim, anchor: TextAnchor.MiddleRight);
        }
        GUI.EndScrollView();

        int at = missions.IndexOf(selectedBoardMission);
        if (selectedBoardMission != null && at >= 0) DrawContractPaper(new Rect(page.xMax - sideW, page.y, sideW, page.height), rows[at], selectedBoardMission, ref taken, ref toTear);
    }

    // The chosen paper, whole, and what can be done with it.
    void DrawContractPaper(Rect side, ContractRow row, Mission mission, ref Mission taken, ref Mission toTear)
    {
        string cannot = AdventurerMode ? PlayerCannotTake(mission) : AvailableOutingMissions().Contains(mission) ? null
            : row.OpensAtHour is int hour ? Loc.T($"Abre a las {hour}", $"Opens at {hour}:00") : NotInPerson(mission) ? CaveJobNote : Loc.T("Ahora no se puede tomar", "It cannot be taken now");
        float buttonsH = P(cannot != null ? 80f : 56f), pad = P(26f);
        var paper = new Rect(side.x, side.y, side.width - P(6f), side.height - buttonsH - P(8f));
        HudKit.Paper(paper);
        float x = paper.x + pad, w = paper.width - pad * 2f, y = paper.y + P(20f);
        HudKit.Badge(new Rect(paper.xMax - pad - P(48f), y, P(48f), P(48f)), row.Rank);
        string title = !string.IsNullOrWhiteSpace(mission.Errand?.Title) ? mission.Errand.Title : row.Name;
        float tw = w - P(66f), th = HudKit.Height(title, 22f, tw, true);
        HudKit.Text(new Rect(x, y, tw, th), title, 22f, HudKit.PaperInk, big: true, anchor: TextAnchor.UpperLeft, wrap: true);
        y += Mathf.Max(th, P(48f)) + P(2f);
        string about = ContractKindLabel(row.Kind);
        if (title != row.Name) about = $"{row.Name} · {about}";
        string tags = ContractTags(row);
        if (tags != "") about += " · " + tags;
        y = HudKit.Note(x, y, w, about, HudKit.PaperDim, 14f) + P(8f);
        if (!string.IsNullOrWhiteSpace(mission.Errand?.Body))
        {
            y = HudKit.Note(x, y, w, mission.Errand.Body, HudKit.PaperInk, 15f);
            if (!string.IsNullOrWhiteSpace(mission.Errand.SignerName))
            {
                HudKit.Text(new Rect(x, y, w, P(24f)), "— " + mission.Errand.SignerName, 14.5f, HudKit.PaperDim, anchor: TextAnchor.MiddleRight);
                y += P(28f);
            }
            y += P(6f);
        }
        if (guild.MemoryPlaceOf(mission) is string place && place != mission.Name) y = HudKit.Note(x, y, w, Loc.T("Lugar: ", "Place: ") + place, HudKit.PaperInk, 14.5f);
        if (mission.MinParty > 1) y = HudKit.Note(x, y, w, Loc.T($"Hacen falta al menos {mission.MinParty} personas", $"At least {mission.MinParty} people are needed"), HudKit.PaperInk, 14.5f);
        foreach (var m in AnnouncedModifiers(mission)) y = HudKit.Note(x, y, w, $"<color=#a4241d>{DungeonModifierRules.Name(m, Loc.IsEnglish)}</color>: {DungeonModifierRules.Summary(m, Loc.IsEnglish)}", HudKit.PaperInk, 14f);

        float fy = paper.yMax - P(76f);
        HudKit.Fill(new Rect(x, fy, w, Mathf.Max(1f, P(1f))), new Color(0.5f, 0.35f, 0.15f, 0.5f));
        HudKit.Text(new Rect(x, fy + P(8f), w, P(20f)), Loc.T("Paga", "Pays"), 13.5f, HudKit.PaperDim);
        HudKit.Text(new Rect(x, fy + P(26f), w, P(36f)), Currency.Format(row.Reward), 26f, HudKit.PaperInk, big: true);
        HudKit.Text(new Rect(x + w * 0.55f, fy + P(8f), w, P(20f)), row.OpensAtHour != null ? Loc.T("Horario", "Hours") : Loc.T("Plazo", "Time left"), 13.5f, HudKit.PaperDim);
        HudKit.Text(new Rect(x + w * 0.55f, fy + P(26f), w, P(36f)), TimeLeft(row), 21f, HudKit.PaperInk, big: true);

        float by = paper.yMax + P(12f), half = (paper.width - P(12f)) * 0.5f;
        bool boss = !AdventurerMode;
        if (HudKit.Button(new Rect(paper.x, by, boss ? half : paper.width, P(44f)), Loc.T("Tomar", "Take it"), HudKit.Look.Gold, cannot == null, size: 19f)) taken = mission;
        if (boss)
        {
            var tear = new Rect(paper.x + half + P(12f), by, half, P(44f));
            if (HudKit.Button(tear, Loc.T("Romper", "Tear up"), HudKit.Look.Red, !mission.IsAscension, size: 19f)) toTear = mission;
            HudKit.Tip(tear, Loc.T("Romper el papel", "Tear the paper up"), mission.IsAscension ? Loc.T("Un ascenso no se rompe.", "An ascension is not torn up.") : mission.Custom ? Loc.T("Es un encargo tuyo: sale del tablón y recuperas la paga.", "It is your own errand: it leaves the board and you get the pay back.")
                : mission.Stake == RivalStake.Race ? Loc.T($"Le regala el desafío al gremio rival. Cuesta {Mathf.Abs(Guild.TornContractReputation + Guild.RivalChallengeLossReputation)} de reputación.", $"Hands the challenge to the rival guild. Costs {Mathf.Abs(Guild.TornContractReputation + Guild.RivalChallengeLossReputation)} reputation.")
                : Loc.T($"Lo saca del tablón. Cuesta {Mathf.Abs(Guild.TornContractReputation)} de reputación.", $"Takes it off the board. Costs {Mathf.Abs(Guild.TornContractReputation)} reputation."));
        }
        if (cannot != null) HudKit.Fit(new Rect(paper.x, by + P(47f), paper.width, P(22f)), cannot, 14f, HudKit.Danger);
        else HudKit.Tip(new Rect(paper.x, by, boss ? half : paper.width, P(44f)), Loc.T("Tomar", "Take it"), boss ? Loc.T("Sales tú, solo o con compañía.", "You head out, alone or with company.")
            : Loc.T("Después arma tu grupo y haz la fila del mostrador.", "Then gather your party and queue at the counter."));
    }

    static List<DungeonModifier> AnnouncedModifiers(Mission mission) => mission is { IsDungeon: true, PostedDay: > 0 }
        ? DungeonModifierRules.Roll(mission.DungeonSeed, mission.Rank, mission.BloodMoon) : new List<DungeonModifier>();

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
