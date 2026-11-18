using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using State = AdventurerNpc.State;

// Boss-led outings ("Salir en persona", key O): pick an available dungeon contract and two idle adventurers, authorize and
// send them out, save before leaving so quitting mid-fight restores the contract on the board, switch to the arena, and settle
// the outcome and elapsed real seconds on return.
public partial class GuildBootstrap
{
    static int[] outingPartyIndices;

    bool showOuting;
    Mission outingMission;
    readonly List<AdventurerNpc> outingPicked = new List<AdventurerNpc>();
    int outingCursor;
    Vector2 outingScroll;

    bool OutingPanelOpen(Keyboard keyboard)
    {
        if (keyboard.oKey.wasPressedThisFrame)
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
        showReports = showWall = showTown = false;
        if (building) SetBuildMode(false);
        confirmingNewGame = false;
        outingCursor = 0;
        outingPicked.Clear();
        var missions = AvailableOutingMissions();
        outingMission = missions.Count > 0 ? missions[0] : null;
        Cursor.lockState = CursorLockMode.None;
    }

    void CloseOutingPanel()
    {
        showOuting = false;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    List<Mission> AvailableOutingMissions() =>
        guild.Board.FindAll(m => m.IsDungeon && !m.IsAscension && guild.Available(m));

    List<AdventurerNpc> IdleNpcsInHall() =>
        FindObjectsByType<AdventurerNpc>()
            .Where(n => n && n.Current == State.Idle)
            .OrderBy(n => guild.Adventurers.IndexOf(n.Data))
            .ToList();

    static string OutingBlockText(OutingBlock block) => block switch
    {
        OutingBlock.Viewer => "es de un espectador",
        OutingBlock.UnskilledClass => "clase sin habilidades todavía",
        OutingBlock.Rank => "rango insuficiente",
        _ => "",
    };

    void SelectOutingMission(Mission m)
    {
        outingMission = m;
        outingPicked.RemoveAll(n => !n || n.Current != State.Idle || !OutingRules.CanJoin(n.Data, m, guild));
    }

    void ToggleOutingPick(AdventurerNpc npc)
    {
        if (outingPicked.Contains(npc)) { outingPicked.Remove(npc); return; }
        if (outingPicked.Count < OutingTuning.PartySize) outingPicked.Add(npc);
    }

    void OutingKeys(Keyboard keyboard)
    {
        var missions = AvailableOutingMissions();
        if (outingMission == null || !missions.Contains(outingMission))
            SelectOutingMission(missions.Count > 0 ? missions[0] : null);

        var idle = IdleNpcsInHall();
        var eligible = outingMission == null
            ? new List<AdventurerNpc>()
            : idle.FindAll(n => OutingRules.CanJoin(n.Data, outingMission, guild));

        bool canConfirm = outingMission != null && outingPicked.Count == OutingTuning.PartySize;
        int totalRows = missions.Count + eligible.Count + (canConfirm ? 1 : 0);
        if (totalRows == 0) { outingCursor = 0; return; }

        int step = keyboard.downArrowKey.wasPressedThisFrame ? 1 : keyboard.upArrowKey.wasPressedThisFrame ? -1 : 0;
        if (step != 0) outingCursor = (outingCursor + step + totalRows) % totalRows;
        else outingCursor = Mathf.Clamp(outingCursor, 0, totalRows - 1);

        bool space = keyboard.spaceKey.wasPressedThisFrame;
        bool enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
        if (!space && !enter) return;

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
        GUILayout.Label("SALIR EN PERSONA (O / Esc: cerrar)");
        var missions = AvailableOutingMissions();
        if (outingMission == null || !missions.Contains(outingMission))
            SelectOutingMission(missions.Count > 0 ? missions[0] : null);

        var idle = IdleNpcsInHall();
        outingPicked.RemoveAll(n => !n || n.Current != State.Idle || outingMission == null || !OutingRules.CanJoin(n.Data, outingMission, guild));
        var eligible = outingMission == null
            ? new List<AdventurerNpc>()
            : idle.FindAll(n => OutingRules.CanJoin(n.Data, outingMission, guild));

        bool canConfirm = outingMission != null && outingPicked.Count == OutingTuning.PartySize;
        int totalRows = missions.Count + eligible.Count + (canConfirm ? 1 : 0);
        outingCursor = totalRows > 0 ? Mathf.Clamp(outingCursor, 0, totalRows - 1) : 0;

        outingScroll = GUILayout.BeginScrollView(outingScroll, GUILayout.Height(Mathf.Max(220, Screen.height - 320)));
        if (missions.Count == 0)
        {
            GUILayout.Label("No hay mazmorras disponibles ahora en el tablón.", wrap, GUILayout.Width(TextWidth - 20));
        }
        else
        {
            GUILayout.Label("Contratos de mazmorra:", wrap, GUILayout.Width(TextWidth - 20));
            for (int i = 0; i < missions.Count; i++)
            {
                var m = missions[i];
                bool selected = m == outingMission;
                bool focused = outingCursor == i;
                GUI.contentColor = selected ? Color.yellow : Color.white;
                string mark = (focused ? "> " : "  ") + (selected ? "● " : "○ ");
                if (GUILayout.Button($"{mark}[{m.Rank}] {m.Name} · {Currency.Format(m.Reward)}", GUILayout.Width(TextWidth - 16)))
                {
                    outingCursor = i;
                    SelectOutingMission(m);
                }
                GUI.contentColor = Color.white;
            }

            GUILayout.Space(6);
            GUILayout.Label($"Aventureros en el salón (elige {OutingTuning.PartySize}: {outingPicked.Count}/{OutingTuning.PartySize}):", wrap, GUILayout.Width(TextWidth - 20));
            if (idle.Count == 0)
            {
                GUILayout.Label("No hay aventureros descansando en el salón.", wrap, GUILayout.Width(TextWidth - 20));
            }
            else
            {
                int eligibleIdx = 0;
                foreach (var npc in idle)
                {
                    var a = npc.Data;
                    var block = OutingRules.BlockReason(a, outingMission, guild);
                    string info = $"{a.Name} · {DisplayText.Of(a.Class)} {a.Rank}·nv {a.Level}";
                    if (block != OutingBlock.None)
                    {
                        GUI.enabled = false;
                        GUI.contentColor = new Color(1f, 1f, 1f, 0.55f);
                        GUILayout.Button($"    {info} ({OutingBlockText(block)})", GUILayout.Width(TextWidth - 16));
                        GUI.contentColor = Color.white;
                        GUI.enabled = true;
                        continue;
                    }
                    int row = missions.Count + eligibleIdx++;
                    bool picked = outingPicked.Contains(npc);
                    bool focused = outingCursor == row;
                    GUI.contentColor = picked ? Color.yellow : Color.white;
                    string prefix = (focused ? "> " : "  ") + (picked ? "[✓] " : "[ ] ");
                    if (GUILayout.Button($"{prefix}{info}", GUILayout.Width(TextWidth - 16)))
                    {
                        outingCursor = row;
                        ToggleOutingPick(npc);
                    }
                    GUI.contentColor = Color.white;
                }
            }
        }
        GUILayout.EndScrollView();

        GUILayout.Space(6);
        GUI.enabled = canConfirm;
        bool confirmFocused = canConfirm && outingCursor == missions.Count + eligible.Count;
        if (GUILayout.Button($"{(confirmFocused ? "> " : "")}Confirmar salida (Enter)", GUILayout.Width(TextWidth - 16)))
            ConfirmOuting();
        GUI.enabled = true;
    }

    void ConfirmOuting()
    {
        if (outingMission == null || !guild.Board.Contains(outingMission) || !guild.Available(outingMission)) return;
        if (outingPicked.Count != OutingTuning.PartySize) return;
        foreach (var npc in outingPicked)
            if (!npc || npc.Current != State.Idle || !OutingRules.CanJoin(npc.Data, outingMission, guild)) return;

        var mission = outingMission;
        if (party.Count > 0 && partyMission == mission) DisbandParty("el Jefe tomó la mazmorra");

        var departing = new List<AdventurerNpc>(outingPicked);
        guild.Authorize(departing[0].Data, mission);
        // Depart sets npc.Mission so Save() writes mission back into data.Board as in-flight: quitting mid-fight equals abandoning.
        foreach (var npc in departing)
            npc.Depart(mission, 60f, departing);

        outingPartyIndices = new[]
        {
            guild.Adventurers.IndexOf(departing[0].Data),
            guild.Adventurers.IndexOf(departing[1].Data),
        };
        Outing.Current = new Outing(mission, new[] { departing[0].Data, departing[1].Data }, rng.Next());
        CloseOutingPanel();
        Save();
        SceneSwitch.Load(ArenaBootstrap.SceneName, ArenaBootstrap.Boot);
    }

    void ApplyOutingReturn()
    {
        var ret = Outing.PendingReturn;
        Outing.PendingReturn = null;
        if (ret?.Outing == null) { AdvanceDay(0); return; }

        var oldM = ret.Outing.Mission;
        var mission = guild.Board.FindLast(x =>
            x.Name == oldM.Name && x.Rank == oldM.Rank && x.IsDungeon == oldM.IsDungeon
            && x.Reward == oldM.Reward && Math.Abs(x.Difficulty - oldM.Difficulty) < 1e-6
            && x.PostedDay == oldM.PostedDay && x.Night == oldM.Night && x.IsAscension == oldM.IsAscension) ?? oldM;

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

        if (ret.Abandoned)
        {
            AdvanceDay((float)ret.ElapsedSeconds, keep: mission);
            Log($"Salida en persona · {mission.Name} · abandonada (el contrato vuelve al tablón; se pierde el botín recogido)");
            banner = $"SALIDA ABANDONADA\n{mission.Name} vuelve al tablón";
            bannerUntil = Time.unscaledTime + 5f;
            Save();
            return;
        }

        guild.Board.Remove(mission);
        AdvanceDay((float)ret.ElapsedSeconds);

        var copperBefore = new[] { first.Copper, second.Copper };
        var levelBefore = new[] { first.Level, second.Level };
        int debtBefore = guild.Debt;
        var guildRankBefore = guild.Rank;

        var outcome = guild.SettleOuting(new Outing(mission, partyOut, ret.Outing.Seed), ret.Won, fallen, rng);
        if (ret.Won)
        {
            Log($"Salida en persona · {mission.Name} · {DisplayText.Of(outcome.Result)} · la Corona pagó {Currency.Format(outcome.Profit + mission.Reward)}, quedan {Currency.Format(outcome.Profit)} al gremio"
                + Withholding(debtBefore) + TavernNote(outcome));
            for (int i = 0; i < partyOut.Length; i++)
            {
                var a = partyOut[i];
                if (fallen.Contains(a))
                {
                    Log($"   {a.Name}: cayó en combate y vuelve sin experiencia (+{Currency.Format(a.Copper - copperBefore[i])})");
                    continue;
                }
                int xp = Guild.ExperienceFor(a, mission);
                string line = $"   {a.Name}: +{Currency.Format(a.Copper - copperBefore[i])} · +{xp} de experiencia";
                if (a.Level > levelBefore[i]) line += $" · ¡sube a nivel {a.Level}!" + (a.IsHero ? " (¡Héroe!)" : "");
                if (outcome.Found.TryGetValue(a, out var found))
                {
                    string rarityName = DisplayText.Of(found.Rarity);
                    string weaponName = DisplayText.WeaponName(found);
                    line += $" · halló {weaponName} [{rarityName}]";
                    if (found.Rarity >= Rarity.Legendary)
                        guild.Record(DeedKind.Find, mission.Rank, $"{a.Name} halló {weaponName} [{rarityName}] en «{mission.Name}»");
                }
                Log(line);
            }
            Log("   El núcleo se entrega a la Corona");
            guild.ApplyOutingHaul(ret.Haul, true);
            if (ret.Haul != null)
            {
                if (ret.Haul.Copper > 0)
                    Log($"   Botín en cobre: +{Currency.Format(ret.Haul.Copper)} a la caja del gremio");
                if (ret.Haul.Resources.Count > 0)
                {
                    var resParts = new List<string>(ret.Haul.Resources.Count);
                    foreach (var pair in ret.Haul.Resources)
                    {
                        var res = narrative?.FindResource(pair.Key);
                        string label = res != null ? (pair.Value == 1 ? res.Unit : res.Units) : pair.Key;
                        resParts.Add($"{pair.Value} {label}");
                    }
                    Log($"   Recursos al almacén: {string.Join(", ", resParts)}");
                }
                if (ret.Haul.Weapons.Count > 0)
                {
                    var weaponParts = new List<string>(ret.Haul.Weapons.Count);
                    foreach (var w in ret.Haul.Weapons)
                        weaponParts.Add($"{DisplayText.WeaponName(w)} [{DisplayText.Of(w.Rarity)}]");
                    Log($"   Armas al almacén: {string.Join(", ", weaponParts)}");
                }
            }
            banner = $"¡CONTRATO CUMPLIDO!\n{mission.Name} · +{Currency.Format(outcome.Profit)} al gremio";
            bannerUntil = Time.unscaledTime + 6f;
        }
        else
        {
            Log($"Salida en persona · {mission.Name} · {DisplayText.Of(outcome.Result)} · sin paga ni botín (reputación {outcome.Reputation}); se pierde el botín recogido");
            foreach (var a in partyOut)
                Log(fallen.Contains(a) ? $"   {a.Name}: cayó en combate y vuelve sin experiencia" : $"   {a.Name}: vuelve sin experiencia");
            banner = $"DERROTA\n{mission.Name} · sin paga ni botín";
            bannerUntil = Time.unscaledTime + 6f;
        }

        if (guild.Rank > guildRankBefore) Promote();
        Save();
    }
}
