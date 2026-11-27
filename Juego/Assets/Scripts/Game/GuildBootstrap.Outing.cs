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
    readonly List<AdventurerNpc> outingPicked = new List<AdventurerNpc>();
    int outingCursor;
    Vector2 outingScroll;

    string returnTitle;
    readonly List<string> returnCompanionLines = new List<string>();
    readonly List<string> returnHaulLines = new List<string>();
    readonly List<string> returnCrownLines = new List<string>();

    public void DismissReturnSummaryForTest() => CloseReturnSummary();

    public bool IsPreparedForOuting(Adventurer a) =>
        a != null && PreparedOuting?.Party != null && Array.IndexOf(PreparedOuting.Party, a) >= 0;

    public void PrepareOutingForTest(Mission mission, AdventurerNpc first, AdventurerNpc second)
    {
        outingMission = mission;
        outingPicked.Clear();
        if (first) outingPicked.Add(first);
        if (second) outingPicked.Add(second);
        ConfirmOuting();
    }

    bool OutingPanelOpen(Keyboard keyboard)
    {
        if (keyboard.oKey.wasPressedThisFrame && BossRole)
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
        confirmingNewGame = false;
        outingCursor = 0;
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
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    List<Mission> AvailableOutingMissions()
    {
        var list = guild.Board.FindAll(m => m.IsDungeon && !m.IsAscension && guild.Available(m));
        if (PreparedOuting?.Mission is Mission prep && prep.IsDungeon && !prep.IsAscension
            && IsMissionActive(prep) && IsMissionTimeOpen(prep) && !list.Contains(prep))
            list.Insert(0, prep);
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
            : idle.FindAll(n => OutingRules.CanJoin(n.Data, outingMission, guild));

        bool canConfirm = outingMission != null && outingPicked.Count == OutingTuning.PartySize;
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
            GUILayout.Label($"Grupo actual en escolta: {PreparedOuting.Party[0].Name} y {PreparedOuting.Party[1].Name} → {PreparedOuting.Mission.Name}", UiTheme.WindowText, GUILayout.Width(textW - 20f));
            GUI.contentColor = prevColor;
        }
        var missions = AvailableOutingMissions();
        if (outingMission == null || !missions.Contains(outingMission))
            SelectOutingMission(missions.Count > 0 ? missions[0] : null);

        var idle = IdleNpcsInHall();
        outingPicked.RemoveAll(n => !n || n.Current is not (State.Idle or State.Chatting) || outingMission == null || !OutingRules.CanJoin(n.Data, outingMission, guild));
        var eligible = outingMission == null
            ? new List<AdventurerNpc>()
            : idle.FindAll(n => OutingRules.CanJoin(n.Data, outingMission, guild));

        bool canConfirm = outingMission != null && outingPicked.Count == OutingTuning.PartySize;
        int confirmRow = missions.Count + eligible.Count;
        int cancelRow = confirmRow + (canConfirm ? 1 : 0);
        int totalRows = cancelRow + (PreparedOuting != null ? 1 : 0);
        outingCursor = totalRows > 0 ? Mathf.Clamp(outingCursor, 0, totalRows - 1) : 0;

        outingScroll = GUILayout.BeginScrollView(outingScroll);
        if (missions.Count == 0)
        {
            GUILayout.Label("No hay mazmorras disponibles ahora en el tablón.", UiTheme.WindowText, GUILayout.Width(textW - 20f));
        }
        else
        {
            GUILayout.Label("Contratos de mazmorra:", UiTheme.WindowText, GUILayout.Width(textW - 20f));
            for (int i = 0; i < missions.Count; i++)
            {
                var m = missions[i];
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

            GUILayout.Space(6);
            GUILayout.Label($"Aventureros en el salón (elige {OutingTuning.PartySize}: {outingPicked.Count}/{OutingTuning.PartySize}):", UiTheme.WindowText, GUILayout.Width(textW - 20f));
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
                    string info = $"{a.Name} · {DisplayText.ClassOf(a)} {a.Rank}·nv {a.Level}";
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
        if (outingPicked.Count != OutingTuning.PartySize) return;
        if (outingPicked[0] == outingPicked[1]) return;
        foreach (var npc in outingPicked)
            if (!npc || npc.Current is not (State.Idle or State.Chatting) || !OutingRules.CanJoin(npc.Data, outingMission, guild)) return;

        if (PreparedOuting != null && PreparedOuting.Mission != outingMission)
            ReturnMissionToBoard(PreparedOuting.Mission);
        if (!samePrepared)
            ReserveMission(outingMission);
        if (guild.IsBloodMoon) guild.EmpowerForBloodMoon(outingMission);
        ReleasePreparedEscorts();
        PreparedOuting = new Outing(outingMission, new[] { outingPicked[0].Data, outingPicked[1].Data }, rng.Next())
        {
            Rain = Mathf.Clamp01((float)guild.RainStrength),
            Storm = guild.Weather == Weather.Storm,
            Kingdom = guild.Kingdom,
        };
        for (int i = 0; i < outingPicked.Count; i++)
            outingPicked[i].StartEscort(i);
        CloseOutingPanel();
        Log($"Misión lista: {outingMission.Name} · salí por el portón");
    }

    void StartPreparedOuting()
    {
        var outing = PreparedOuting;
        if (outing == null) return;
        if (guild.ClassPending) { ShowFloatingNote("Primero verificá tu clase en el Cristal de vocación"); return; }
        CloseCounterModeImmediate();
        var mission = outing.Mission;
        if (mission == null || !IsMissionActive(mission) || !IsMissionTimeOpen(mission))
        {
            ReleasePreparedEscorts();
            PreparedOuting = null;
            ReturnMissionToBoard(mission);
            ShowFloatingNote(AdventurerMode
                ? "La misión preparada ya no está disponible; tomá otra del tablón"
                : "La misión preparada ya no está disponible; elegí otra (tecla O)");
            return;
        }

        var allNpcs = FindObjectsByType<AdventurerNpc>();
        var departing = new List<AdventurerNpc>(outing.Party.Length);
        foreach (var member in outing.Party)
        {
            var npc = Array.Find(allNpcs, n => n && n.Data == member);
            if (!npc || npc.Current is not (State.Escorting or State.Idle or State.Chatting) || !OutingRules.CanJoin(npc.Data, mission, guild))
            {
                ReleasePreparedEscorts();
                PreparedOuting = null;
                ReturnMissionToBoard(mission);
                ShowFloatingNote(AdventurerMode
                    ? "Los aventureros elegidos ya no están listos; armá otro grupo desde el tablón"
                    : "Los aventureros elegidos ya no están listos; elegí otra vez (tecla O)");
                return;
            }
            departing.Add(npc);
        }

        DisbandMissionRequests(mission, "el Jefe tomó la mazmorra");

        guild.Authorize(departing[0].Data, mission);
        guild.ReleaseReserved(mission);
        RefreshBoards();
        // Escorts are assumed to follow through the gate with the Boss; no waiting for stragglers.
        // Depart sets npc.Mission so Save() writes mission back into data.Board as in-flight: quitting mid-fight equals abandoning.
        foreach (var npc in departing)
            npc.Depart(mission, 60f, departing);

        outingPartyIndices = new[]
        {
            guild.Adventurers.IndexOf(departing[0].Data),
            guild.Adventurers.IndexOf(departing[1].Data),
        };
        Outing.Current = outing;
        PreparedOuting = null;
        Save();
        RequestedSceneForTest = ArenaBootstrap.SceneName;
        string title = string.IsNullOrWhiteSpace(outing.Mission?.Name) ? "Mazmorra" : outing.Mission.Name;
        ArenaBootstrap.BossGear = guild.PlayerGear;
        ArenaBootstrap.BossLook = guild.PlayerLook;
        ArenaBootstrap.BossStats = guild.PlayerStats;
        ArenaBootstrap.BossClass = guild.PlayerClass;
        ArenaBootstrap.BossKingdom = guild.Kingdom;
        ArenaBootstrap.BossPlateName = AdventurerMode ? guild.PlayerAdventurer.Name : null;
        ArenaBootstrap.BossGatheringExperience = guild.ActivePlayerJobExperience(GatherJob.Miner);
        SceneSwitch.Load(ArenaBootstrap.SceneName, ArenaBootstrap.Boot, title, "Preparando la mazmorra…");
    }

    // The player's combat experience (kills in the arena, the contract bonus): logs it and the level-ups; saves only when asked,
    // so the contract bonus does not save in the middle of settling the outing.
    void CollectBossExperience(int amount, bool save = true)
    {
        if (amount <= 0) return;
        int levels = guild.GainPlayerExperience(amount);
        string label = AdventurerMode ? $"Experiencia de {guild.PlayerAdventurer.Name}" : "Experiencia del Jefe";
        Log($"{label}: +{amount}" + (levels > 0 ? $" · ¡sube a nivel {guild.PlayerStats.Level}! ({levels * StatTuning.PointsPerLevel} puntos por repartir en Atributos)" : ""));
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
            && x.PostedDay == oldM.PostedDay && x.Night == oldM.Night && x.BloodMoon == oldM.BloodMoon && x.IsAscension == oldM.IsAscension) ?? oldM;

        Adventurer Rebind(int slot, Adventurer fallback, Adventurer exclude = null)
        {
            if (outingPartyIndices != null && slot < outingPartyIndices.Length)
            {
                int idx = outingPartyIndices[slot];
                if (idx >= 0 && idx < guild.Adventurers.Count && guild.Adventurers[idx].Name == fallback.Name)
                    return guild.Adventurers[idx];
            }
            return guild.Adventurers.Find(a =>
                a != exclude && a.Name == fallback.Name && a.Class == fallback.Class && a.Rank == fallback.Rank
                && a.Level == fallback.Level && a.ViewerId == fallback.ViewerId) ?? fallback;
        }

        var first = Rebind(0, ret.Outing.Party[0]);
        var second = Rebind(1, ret.Outing.Party[1], first);
        outingPartyIndices = null;
        var partyOut = new[] { first, second };

        var fallen = new List<Adventurer>();
        foreach (var f in ret.Fallen)
        {
            if (ReferenceEquals(f, ret.Outing.Party[0])) fallen.Add(first);
            else if (ReferenceEquals(f, ret.Outing.Party[1])) fallen.Add(second);
        }

        // The unconscious walk back with the group; in hardcore whoever nobody revived is dead (the guild buries them below).
        var dead = guild.Hardcore ? new List<Adventurer>(fallen) : new List<Adventurer>();
        PlaceReturnParty(partyOut, dead);
        returnCompanionLines.Clear();
        returnHaulLines.Clear();
        returnCrownLines.Clear();
        ReturnSummaryHasCrownBlock = false;

        int KillXp(int slot) => ret.CompanionExperience != null && slot < ret.CompanionExperience.Length ? Math.Max(0, ret.CompanionExperience[slot]) : 0;

        if (ret.Abandoned)
        {
            foreach (var a in partyOut) if (a != null) a.Blessed = false;
            if (guild.PlayerAdventurer != null) guild.PlayerAdventurer.Blessed = false;
            ReturnMissionToBoard(mission);
            AdvanceDay((float)ret.ElapsedSeconds, keep: mission);
            guild.ClaimOutingDead(mission, fallen); // a settled outing does this inside SettleOuting
            Log($"Salida en persona · {mission.Name} · abandonada (el contrato vuelve al tablón; se pierde el botín recogido)");
            returnTitle = $"SALIDA ABANDONADA · [{mission.Rank}] {mission.Name}";
            for (int i = 0; i < partyOut.Length; i++)
            {
                var a = partyOut[i];
                int prevLevel = a.Level;
                int killXp = KillXp(i);
                if (killXp > 0) a.GainExperience(killXp);
                string lvlNote = a.Level > prevLevel ? $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "") : "";
                if (dead.Contains(a))
                    returnCompanionLines.Add($"{a.Name}: murió en combate");
                else if (fallen.Contains(a))
                {
                    Log($"   {a.Name}: volvió inconsciente · +{killXp} exp de antes de caer{lvlNote}", actor: a);
                    returnCompanionLines.Add($"{a.Name}: volvió inconsciente · +{killXp} exp de antes de caer · sin paga{lvlNote}");
                }
                else
                {
                    Log($"   {a.Name}: volvió al gremio · +{killXp} de experiencia{lvlNote}", actor: a);
                    returnCompanionLines.Add($"{a.Name}: volvió al gremio · +{killXp} exp · sin paga{lvlNote}");
                }
            }
            returnHaulLines.Add("El contrato vuelve al tablón; se pierde el botín recogido.");
            BuryOutingDead(dead, mission);
            OpenReturnSummary();
            Save();
            return;
        }

        guild.Board.Remove(mission);
        guild.ReleaseReserved(mission);
        RefreshBoards();
        AdvanceDay((float)ret.ElapsedSeconds);

        var copperBefore = new[] { first.Copper, second.Copper };
        var levelBefore = new[] { first.Level, second.Level };
        var playerAdv = guild.PlayerAdventurer;
        int playerCopperBefore = playerAdv?.Copper ?? 0;
        int debtBefore = guild.Debt;
        int guildRepBefore = guild.Reputation;
        var guildRankBefore = guild.Rank;

        var outcome = guild.SettleOuting(new Outing(mission, partyOut, ret.Outing.Seed), ret.Won, fallen, rng, ret.CompanionExperience);
        if (ret.Won)
        {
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
                Log($"   {playerAdv.Name}: +{Currency.Format(playerPaid)} · +{contractBonus} de experiencia por contrato{playerLvlNote}", actor: playerAdv);
                returnCompanionLines.Add($"{playerAdv.Name} (tú): volvió · +{Currency.Format(playerPaid)} · +{playerKillExperience + contractBonus} exp{playerLvlNote}");
            }
            for (int i = 0; i < partyOut.Length; i++)
            {
                var a = partyOut[i];
                int paid = a.Copper - copperBefore[i];
                int killXp = KillXp(i);
                string lvlNote = a.Level > levelBefore[i] ? $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "") : "";
                if (dead.Contains(a))
                {
                    returnCompanionLines.Add($"{a.Name}: murió en combate");
                    continue;
                }
                if (fallen.Contains(a))
                {
                    int downXp = killXp + guild.OutingBonus(mission.Rank, down: true);
                    Log($"   {a.Name}: volvió inconsciente · +{Currency.Format(paid)} · +{downXp} de experiencia{lvlNote}", actor: a);
                    returnCompanionLines.Add($"{a.Name}: volvió inconsciente · +{Currency.Format(paid)} · +{downXp} exp{lvlNote}");
                    continue;
                }
                int xp = killXp + contractBonus;
                string line = $"   {a.Name}: +{Currency.Format(paid)} · +{xp} de experiencia{lvlNote}";
                string summaryLine = $"{a.Name}: volvió · +{Currency.Format(paid)} · +{xp} exp{lvlNote}";
                if (outcome.Found.TryGetValue(a, out var found))
                {
                    string rarityName = DisplayText.Of(found.Rarity);
                    string weaponName = DisplayText.WeaponName(found);
                    line += $" · halló {weaponName} [{rarityName}]";
                    summaryLine += $" · halló {weaponName} [{rarityName}]";
                    if (found.Rarity >= Rarity.Legendary)
                        guild.Record(DeedKind.Find, mission.Rank, $"{a.Name} halló {weaponName} [{rarityName}] en «{mission.Name}»");
                }
                Log(line, actor: a);
                returnCompanionLines.Add(summaryLine);
            }

            var haulDist = guild.ApplyOutingHaul(ret.Haul, true, Array.FindAll(partyOut, a => !dead.Contains(a)));
            int haulCopper = ret.Haul?.Copper ?? 0;
            if (AdventurerMode)
            {
                returnHaulLines.Add(haulCopper > 0
                    ? $"Monedas recogidas: +{Currency.Format(haulCopper)} (tu parte: +{Currency.Format(haulDist.PlayerCopper)})"
                    : "Monedas recogidas: +0c");
                if (haulCopper > 0)
                    Log($"   Botín en cobre: +{Currency.Format(haulCopper)} repartido con el grupo (tu parte +{Currency.Format(haulDist.PlayerCopper)})", actor: playerAdv);
            }
            else
            {
                returnHaulLines.Add($"Monedas recogidas: +{Currency.Format(haulCopper)}");
                if (haulCopper > 0)
                    Log($"   Botín en cobre: +{Currency.Format(haulCopper)} a la caja del gremio");
            }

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
                Log(AdventurerMode ? $"   Recursos a tu mochila: {joined}{overflowNote}" : $"   Recursos al almacén: {joined}");
                returnHaulLines.Add($"Recursos: {joined}{overflowNote}");
            }
            else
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
                Log(AdventurerMode ? $"   Armas a tu mochila: {joined}{overflowNote}" : $"   Armas al almacén: {joined}");
                returnHaulLines.Add($"Armas: {joined}{overflowNote}");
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
            Log($"Salida en persona · {mission.Name} · {DisplayText.Of(outcome.Result)} · sin paga ni botín (reputación {outcome.Reputation}); se pierde el botín recogido");
            for (int i = 0; i < partyOut.Length; i++)
            {
                var a = partyOut[i];
                bool isFallen = fallen.Contains(a);
                int killXp = KillXp(i);
                string lvlNote = a.Level > levelBefore[i] ? $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "") : "";
                if (dead.Contains(a))
                    returnCompanionLines.Add($"{a.Name}: murió en combate");
                else if (isFallen)
                {
                    Log($"   {a.Name}: volvió inconsciente · +{killXp} exp de antes de caer{lvlNote}", actor: a);
                    returnCompanionLines.Add($"{a.Name}: volvió inconsciente · +{killXp} exp de antes de caer · sin paga{lvlNote}");
                }
                else
                {
                    Log($"   {a.Name}: vuelve · +{killXp} de experiencia{lvlNote}", actor: a);
                    returnCompanionLines.Add($"{a.Name}: volvió · +{killXp} exp · sin paga{lvlNote}");
                }
            }
            returnHaulLines.Add("Sin paga ni botín; se pierde el botín recogido.");
            foreach (var t in outcome.Stolen)
            {
                bool mine = t.Who == null || t.Who == playerAdv;
                string line = mine ? $"Te robaron {TheftText(t)}" : $"A {t.Who.Name} le robaron {TheftText(t)}";
                Log("   " + line, actor: t.Who);
                returnHaulLines.Add(line);
            }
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
            Vector3 spot = new Vector3(side, 1f, GateDoorwayCentre.z + GateReturnOffsetZ - 0.4f);
            npc.ReturnToGuildFromGate(spot);
            slot++;
        }
    }

    void OpenReturnSummary()
    {
        var parts = new List<string> { returnTitle };
        parts.AddRange(returnCompanionLines);
        parts.AddRange(returnHaulLines);
        if (ReturnSummaryHasCrownBlock)
        {
            parts.Add("Núcleo entregado a la Corona");
            parts.AddRange(returnCrownLines);
        }
        ReturnSummaryText = string.Join("\n", parts);
        ReturnSummaryOpen = true;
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
        returnCompanionLines.Clear();
        returnHaulLines.Clear();
        returnCrownLines.Clear();
    }

    bool ReturnSummaryPanelOpen(Keyboard keyboard)
    {
        if (!ReturnSummaryOpen) return false;
        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame)
        {
            CloseReturnSummary();
            return true;
        }
        return true;
    }

    const float ReturnSummaryBaseWidth = 560f, ReturnSummaryBaseHeight = 520f, ReturnSummaryButtonHeight = 34f;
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
        GUILayout.Label("Grupo", summarySectionStyle);
        foreach (var line in returnCompanionLines)
            GUILayout.Label("  " + line, UiTheme.WindowText);

        GUILayout.Space(Mathf.Round(8f * s));
        GUILayout.Label("Botín traído", summarySectionStyle);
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
