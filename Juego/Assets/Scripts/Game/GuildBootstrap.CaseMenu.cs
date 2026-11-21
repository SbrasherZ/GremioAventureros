using System;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Display case configuration window opened with E near a placed display case without pausing the simulation.
public partial class GuildBootstrap
{
    const float CaseMenuReach = 2.5f;
    const float CaseMenuWidth = 660f;
    const float CaseMenuHeight = 560f;

    int openCaseIndex = -1;
    int pickerStall = -1;
    Vector2 caseMenuScroll;
    Vector2 casePickerScroll;

    public bool CaseMenuShown => openCaseIndex >= 0;
    public int OpenCaseIndex => openCaseIndex;

    static bool IsDisplayCaseEntry(int entry) => Catalog[entry].building == Building.DisplayCase;

    GameObject PlacedDisplayCaseAt(int caseIndex)
    {
        if (caseIndex < 0) return null;
        int current = 0;
        foreach (var (entry, _, piece) in placed)
        {
            if (!IsDisplayCaseEntry(entry)) continue;
            if (current == caseIndex) return piece;
            current++;
        }
        return null;
    }

    float? DisplayCaseSqDistance(GameObject piece)
    {
        if (!player || !piece) return null;
        Vector3 p = player.transform.position;
        Vector3 s = piece.transform.position;
        float dx = p.x - s.x, dz = p.z - s.z;
        return dx * dx + dz * dz;
    }

    bool IsCaseInReach(int caseIndex) =>
        guild != null && caseIndex >= 0 && caseIndex < guild.Cases.Count
        && DisplayCaseSqDistance(PlacedDisplayCaseAt(caseIndex)) is float sq
        && sq <= CaseMenuReach * CaseMenuReach;

    int NearbyDisplayCase()
    {
        if (!player || guild == null) return -1;
        int best = -1;
        float bestSq = float.MaxValue;
        float maxSq = CaseMenuReach * CaseMenuReach;
        int caseIndex = 0;
        foreach (var (entry, _, piece) in placed)
        {
            if (!IsDisplayCaseEntry(entry)) continue;
            if (caseIndex < guild.Cases.Count
                && DisplayCaseSqDistance(piece) is float sq && sq <= maxSq && sq < bestSq)
            {
                bestSq = sq;
                best = caseIndex;
            }
            caseIndex++;
        }
        return best;
    }

    bool CaseMenuOpen(Keyboard keyboard)
    {
        if (openCaseIndex >= 0)
        {
            if (!IsCaseInReach(openCaseIndex))
            {
                CloseCaseMenu();
                return false;
            }
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseCaseMenu();
                return true;
            }
            return true;
        }

        if (!building && !NearGate() && !(AtCounter && (partyClosed || plotAsker != null)) && !AtBossChair
            && !AtDisplay && !AtShopCounter
            && !PlotSignMenuShown && openShop == null && !showStorageMenu && !showBossMenu
            && !showPlotNote && !showPartyNote
            && NearbyDisplayCase() is int caseIndex && caseIndex >= 0
            && keyboard.eKey.wasPressedThisFrame)
        {
            OpenCaseMenu(caseIndex);
            return true;
        }
        return false;
    }

    void OpenCaseMenu(int caseIndex)
    {
        if (!IsCaseInReach(caseIndex)) return;
        openCaseIndex = caseIndex;
        pickerStall = -1;
        caseMenuScroll = Vector2.zero;
        casePickerScroll = Vector2.zero;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        confirmingNewGame = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseCaseMenu()
    {
        if (openCaseIndex < 0) return;
        openCaseIndex = -1;
        pickerStall = -1;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void DrawCaseMenu()
    {
        if (openCaseIndex < 0) return;
        if (!IsCaseInReach(openCaseIndex))
        {
            CloseCaseMenu();
            return;
        }
        EnsureBossMenuStyles();

        var dc = guild.Cases[openCaseIndex];
        int level = Mathf.Clamp(dc.Level, 1, Guild.CaseStallsByLevel.Length);
        int cap = Guild.CaseStockByLevel[level - 1];

        float width = Mathf.Min(CaseMenuWidth, Screen.width - 40f);
        float height = Mathf.Min(CaseMenuHeight, Screen.height - 40f);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUILayout.BeginArea(area, pauseBoxStyle);
        GUILayout.Label($"Vitrina {openCaseIndex + 1} · nivel {dc.Level}", pauseTitleStyle);
        GUILayout.Space(4f);
        GUILayout.Label($"{dc.Stalls.Count} puestos, hasta {cap} por puesto", pauseHeadingStyle);
        GUILayout.Space(8f);

        if (pickerStall >= 0 && pickerStall < dc.Stalls.Count)
            DrawCasePicker(openCaseIndex, pickerStall);
        else
            DrawCaseStalls(openCaseIndex, dc);

        GUILayout.Space(6f);
        if (dc.Level < Guild.CaseStallsByLevel.Length)
        {
            int nextStalls = Guild.CaseStallsByLevel[dc.Level];
            int nextCap = Guild.CaseStockByLevel[dc.Level];
            int cost = Guild.CaseUpgradeCost(dc.Level);
            bool prevEnabled = GUI.enabled;
            GUI.enabled = guild.Copper >= cost;
            if (GUILayout.Button($"Mejorar a nivel {dc.Level + 1}: {nextStalls} puestos de hasta {nextCap} ({Currency.Format(cost)})", GUILayout.Height(BossButtonHeight)))
                CaseUpgrade(openCaseIndex);
            GUI.enabled = prevEnabled;
        }
        else
        {
            GUILayout.Label("Nivel máximo", pauseBodyStyle);
        }

        GUILayout.Space(4f);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Cerrar (Esc)", GUILayout.Height(BossButtonHeight)))
            CloseCaseMenu();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    void DrawCaseStalls(int caseIndex, DisplayCaseState dc)
    {
        caseMenuScroll = GUILayout.BeginScrollView(caseMenuScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        for (int i = 0; i < dc.Stalls.Count; i++)
        {
            var stall = dc.Stalls[i];
            bool hasResource = !string.IsNullOrEmpty(stall.Resource);
            var res = hasResource ? guild.Story?.FindResource(stall.Resource) : null;
            string resourceLabel = !hasResource ? "(vacío)"
                : res != null ? Capital(res.Units)
                : stall.Resource;
            string marketSuffix = res != null ? $" · mercado hoy {Currency.Format(guild.PriceToday(res))}" : "";
            GUILayout.Label($"{i + 1}. {resourceLabel} · {stall.Units}/{stall.Target} · tu precio {Currency.Format(stall.Price)}{marketSuffix}", pauseBodyStyle);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(hasResource ? "Cambiar" : "Elegir", GUILayout.Height(BossButtonHeight)))
            {
                pickerStall = i;
                casePickerScroll = Vector2.zero;
            }
            if (hasResource)
            {
                if (GUILayout.Button("Cantidad −", GUILayout.Height(BossButtonHeight))) CaseTarget(caseIndex, i, -1);
                if (GUILayout.Button("Cantidad +", GUILayout.Height(BossButtonHeight))) CaseTarget(caseIndex, i, 1);
                if (GUILayout.Button("Precio −", GUILayout.Height(BossButtonHeight))) CasePrice(caseIndex, i, -1);
                if (GUILayout.Button("Precio +", GUILayout.Height(BossButtonHeight))) CasePrice(caseIndex, i, 1);
                if (GUILayout.Button("Quitar", GUILayout.Height(BossButtonHeight))) CaseClear(caseIndex, i);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);
        }
        GUILayout.EndScrollView();
    }

    void DrawCasePicker(int caseIndex, int stallIndex)
    {
        GUILayout.Label($"Elegir recurso para el puesto {stallIndex + 1}", pauseHeadingStyle);
        GUILayout.Space(4f);
        casePickerScroll = GUILayout.BeginScrollView(casePickerScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        bool any = false;
        if (narrative?.Resources != null)
        {
            foreach (var r in narrative.Resources)
            {
                if (r == null || !guild.Stock.TryGetValue(r.Id, out int units) || units <= 0) continue;
                any = true;
                if (GUILayout.Button($"{Capital(r.Units)} ×{units} · mercado {Currency.Format(guild.PriceToday(r))}", GUILayout.Height(BossButtonHeight)))
                {
                    CaseChoose(caseIndex, stallIndex, r.Id);
                    pickerStall = -1;
                }
                GUILayout.Space(2f);
            }
        }
        if (!any)
            GUILayout.Label("No hay recursos en el almacén.", pauseBodyStyle);
        GUILayout.EndScrollView();
        GUILayout.Space(4f);
        if (GUILayout.Button("Cancelar", GUILayout.Height(BossButtonHeight)))
            pickerStall = -1;
    }

    string CaseResourceName(string id) => guild?.Story?.FindResource(id)?.Units ?? id;

    public void CaseChoose(int c, int s, string id)
    {
        if (guild == null || string.IsNullOrEmpty(id) || !guild.SetStall(c, s, id)) return;
        var stall = guild.Cases[c].Stalls[s];
        Log($"Vitrina {c + 1}, puesto {s + 1}: {CaseResourceName(id)} a {Currency.Format(stall.Price)}", LogTab.Sales);
        Save();
    }

    public void CaseTarget(int c, int s, int delta)
    {
        if (guild == null || c < 0 || c >= guild.Cases.Count) return;
        var stalls = guild.Cases[c].Stalls;
        if (s < 0 || s >= stalls.Count) return;
        var stall = stalls[s];
        int before = stall.Target;
        if (!guild.SetStallTarget(c, s, before + delta) || stall.Target == before) return;
        Log($"Vitrina {c + 1}, puesto {s + 1}: hasta {stall.Target} ({stall.Units}/{stall.Target})", LogTab.Sales);
        Save();
    }

    public void CasePrice(int c, int s, int delta)
    {
        if (guild == null || c < 0 || c >= guild.Cases.Count) return;
        var stalls = guild.Cases[c].Stalls;
        if (s < 0 || s >= stalls.Count) return;
        var stall = stalls[s];
        var res = !string.IsNullOrEmpty(stall.Resource) ? guild.Story?.FindResource(stall.Resource) : null;
        int market = res != null ? guild.PriceToday(res) : stall.Price;
        int step = Math.Max(1, market / 20);
        int before = stall.Price;
        if (!guild.SetStallPrice(c, s, before + delta * step) || stall.Price == before) return;
        string name = !string.IsNullOrEmpty(stall.Resource) ? CaseResourceName(stall.Resource) : "puesto";
        Log($"Vitrina {c + 1}, puesto {s + 1}: {name} a {Currency.Format(stall.Price)}", LogTab.Sales);
        Save();
    }

    public void CaseClear(int c, int s)
    {
        if (guild == null || c < 0 || c >= guild.Cases.Count) return;
        var stalls = guild.Cases[c].Stalls;
        if (s < 0 || s >= stalls.Count) return;
        if (string.IsNullOrEmpty(stalls[s].Resource) || !guild.SetStall(c, s, null)) return;
        Log($"Vitrina {c + 1}, puesto {s + 1}: vacío", LogTab.Sales);
        Save();
    }

    public void CaseUpgrade(int c)
    {
        if (guild == null || !guild.UpgradeCase(c)) return;
        Log($"Vitrina {c + 1} mejorada a nivel {guild.Cases[c].Level}", LogTab.Sales);
        Save();
    }
}
