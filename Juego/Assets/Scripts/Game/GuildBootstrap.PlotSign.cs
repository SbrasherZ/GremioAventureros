using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Plot use window opened with E at a free plot's sale sign without pausing the simulation.
public partial class GuildBootstrap
{
    const float PlotSignReach = 2.5f;
    const float PlotSignMenuWidth = 400f;
    const float PlotSignMenuHeight = 190f;

    Territory.Plot openPlotSign;

    public bool PlotSignMenuShown => openPlotSign != null;

    bool IsFreePlotSign(Territory.Plot plot, out GameObject sign)
    {
        sign = null;
        if (plot == null || !HasTerritory() || guild == null) return false;
        if (plot.Occupied || guild.PlotTaken(plot.PlanId)) return false;
        sign = territory.SaleSignFor(plot.PlanId);
        return sign != null;
    }

    float? PlotSignSqDistance(Territory.Plot plot)
    {
        if (!player || !IsFreePlotSign(plot, out var sign)) return null;
        Vector3 p = player.transform.position;
        Vector3 s = sign.transform.position;
        float dx = p.x - s.x, dz = p.z - s.z;
        return dx * dx + dz * dz;
    }

    bool IsPlotSignInReach(Territory.Plot plot) =>
        PlotSignSqDistance(plot) is float sq && sq <= PlotSignReach * PlotSignReach;

    Territory.Plot NearbyFreePlotSign() => NearbyFreePlotSign(out _);

    Territory.Plot NearbyFreePlotSign(out float bestSq)
    {
        bestSq = float.MaxValue;
        if (!player || !HasTerritory() || guild == null) return null;
        Territory.Plot best = null;
        float maxSq = PlotSignReach * PlotSignReach;
        foreach (var plot in territory.Plots)
        {
            if (PlotSignSqDistance(plot) is float sq && sq <= maxSq && sq < bestSq)
            {
                bestSq = sq;
                best = plot;
            }
        }
        return best;
    }

    bool PlotSignMenuOpen(Keyboard keyboard)
    {
        if (openPlotSign != null)
        {
            if (!IsPlotSignInReach(openPlotSign))
            {
                ClosePlotSignMenu();
                return false;
            }
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                ClosePlotSignMenu();
                return true;
            }
            if (keyboard.eKey.wasPressedThisFrame)
                TogglePlotUse(openPlotSign);
            return true;
        }

        if (!building && !NearGate() && !(AtCounter && (partyClosed || plotAsker != null)) && !AtBossChair
            && !AtDisplay && !AtShopCounter && !CaseMenuShown
            && NearestTownInteractable(out _, out var plot, out _) == TownInteractableKind.PlotSign
            && keyboard.eKey.wasPressedThisFrame)
        {
            OpenPlotSignMenu(plot);
            return true;
        }
        return false;
    }

    void OpenPlotSignMenu(Territory.Plot plot)
    {
        if (!IsFreePlotSign(plot, out _)) return;
        openPlotSign = plot;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        confirmingNewGame = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ClosePlotSignMenu()
    {
        if (openPlotSign == null) return;
        openPlotSign = null;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void DrawPlotSignMenu()
    {
        if (openPlotSign == null) return;
        if (!IsPlotSignInReach(openPlotSign))
        {
            ClosePlotSignMenu();
            return;
        }
        EnsureBossMenuStyles();

        bool isBusiness = guild.IsBusiness(openPlotSign.PlanId);
        string priceText = Currency.Format(PlotPrice(openPlotSign));
        string statusLine = isBusiness ? $"Para tienda · {priceText}" : $"Para casa · {priceText}";
        string buttonLabel = isBusiness ? "Cambiar a parcela de casa (E)" : "Cambiar a parcela de tienda (E)";

        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round(PlotSignMenuWidth * s), Screen.width - 40f);
        float height = Mathf.Min(Mathf.Round(PlotSignMenuHeight * s), Screen.height - 40f);
        float btnH = Mathf.Round(BossButtonHeight * s);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUILayout.BeginArea(area, pauseBoxStyle);
        GUILayout.Label($"[ Parcela {openPlotSign.PlanId + 1} ({DisplayText.Of(openPlotSign.District)}) ]", pauseTitleStyle);
        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.Label(statusLine, pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(12f * s));
        if (GUILayout.Button(buttonLabel, UiTheme.Button, GUILayout.Height(btnH)))
            TogglePlotUse(openPlotSign);
        GUILayout.FlexibleSpace();
        GUILayout.Label("Cerrar (Esc)", pauseBodyStyle);
        GUILayout.EndArea();
        UiTheme.Corners(area);
    }
}
