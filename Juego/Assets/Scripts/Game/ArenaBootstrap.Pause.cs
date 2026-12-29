using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Esc in an outing or a siege: a small pause with «Seguir» and «Abandonar salida». Abandoning has no shortcut of its own
// any more (author, 2026-12-08: K left the outing at once).
public partial class ArenaBootstrap
{
    bool outingPauseOpen, outingPauseInputBefore;
    float outingPauseTimeScale = 1f, outingPausedAt;

    public bool OutingPauseOpen => outingPauseOpen;

    // True while the pause owns the keyboard.
    bool OutingPauseKeys(Keyboard k)
    {
        if (outingPauseOpen)
        {
            if (k.escapeKey.wasPressedThisFrame) CloseOutingPause();
            return true;
        }
        if ((ActiveOuting == null && !InSiege) || !k.escapeKey.wasPressedThisFrame || BuildPanelOpen) return false;
        bool testOver = ActiveOuting != null && ActiveOuting.IsTest && ForestOutcome != null; // its result says that Esc goes back
        if (!Player.Alive && !testOver) return false;
        outingPauseOpen = true;
        outingPausedAt = Time.unscaledTime;
        GameSettings.SetMenuFrameCap(true);
        Fx.EndHitStop();
        outingPauseTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        outingPauseInputBefore = Player.InputEnabled;
        Player.InputEnabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        return true;
    }

    void CloseOutingPause()
    {
        if (!outingPauseOpen) return;
        outingPauseOpen = false;
        outingStartUnscaled += Time.unscaledTime - outingPausedAt; // the guild's clock does not run while paused
        GameSettings.SetMenuFrameCap(false);
        Time.timeScale = outingPauseTimeScale;
        Player.InputEnabled = outingPauseInputBefore;
        Cursor.lockState = CursorLockMode.Locked;
    }

    public void AbandonFromPauseForTest() { CloseOutingPause(); AbandonOuting(); }

    void DrawOutingPause(float w, float h, float s)
    {
        if (!outingPauseOpen) return;
        float pw = Mathf.Round(320f * s), ph = Mathf.Round(170f * s), btnH = Mathf.Round(36f * s);
        GUILayout.BeginArea(new Rect((w - pw) * 0.5f, (h - ph) * 0.5f, pw, ph), UiTheme.Window);
        GUILayout.Label(Loc.T("Pausa", "Paused"), UiTheme.WindowTitle);
        if (GUILayout.Button(Loc.T("Seguir", "Resume"), UiTheme.Button, GUILayout.Height(btnH))) CloseOutingPause();
        bool test = ActiveOuting == null || ActiveOuting.IsTest || InStandaloneCrypt;
        string leaveLabel = InSiege
            ? (activeSiege.Phase == SiegePhase.Finished ? Loc.T("Volver al gremio", "Return to Guild") : Loc.T("Retirarse (cuenta como derrota)", "Retreat (counts as a defeat)"))
            : test
            ? Loc.T("Volver al gremio", "Return to Guild")
            : outingState == OutingState.Won ? Loc.T("Volver al gremio con el botín", "Return to Guild with the loot")
            : Loc.T("Abandonar salida (vuelve al tablón)", "Abandon expedition (return to board)");
        if (GUILayout.Button(leaveLabel, UiTheme.Button, GUILayout.Height(btnH)))
        {
            CloseOutingPause();
            if (InSiege) ToGuild();
            else AbandonOuting();
        }
        GUILayout.EndArea();
    }
}
