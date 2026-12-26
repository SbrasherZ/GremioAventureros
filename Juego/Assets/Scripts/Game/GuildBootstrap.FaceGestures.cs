using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Facial gestures for role play (author, 2026-11-25): Y opens a short list; a click or the gesture's number plays it on the
// Boss's face, which then eases back to the resting face. Seen by others and in third person (V).
public partial class GuildBootstrap
{
    const float FaceGestureMenuWidth = 220f;
    const float FaceGestureRowHeight = 30f;

    bool showFaceGestures;

    bool FaceGestureMenuOpen(Keyboard keyboard)
    {
        if (showFaceGestures)
        {
            if (keyboard.yKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame) { CloseFaceGestures(); return true; }
            for (int i = 0; i < FaceMoods.Gestures.Length && i < 9; i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame) { PlayBossFaceGesture(i); return true; }
            return true;
        }
        if (guild?.PlayerLook != null && !building && !counterMode && !OtherGuildMenuOpen && keyboard.yKey.wasPressedThisFrame)
        {
            showFaceGestures = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return true;
        }
        return false;
    }

    void CloseFaceGestures()
    {
        showFaceGestures = false;
        Cursor.lockState = chatOpen || OtherGuildMenuOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    // A window, note or panel that frees the cursor (the gestures and the simulated chat aside): Y and F2 do not open over
    // one, and closing them locks the cursor again only when none is left open.
    bool OtherGuildMenuOpen =>
        showPause || showInventoryMenu || ReturnSummaryOpen || MapOpen || counterMode || showPartyNote || showPlotNote || showTradeNote
        || showBossMenu || showStorageMenu || showShowcaseMenu || openShop != null || showContractsMenu || showClassMenu
        || showOuting || showLog || OpenedPanel != Panel.None || CraftingMinigameHud.IsOpen || renamingAdventurer != null || TutorialDialogueShown;

    // Internal (tests).
    internal void PlayBossFaceGesture(int gesture)
    {
        if (playerFigure != null) playerFigure.PlayFaceGesture(gesture);
        CloseFaceGestures();
    }

    void DrawFaceGestures()
    {
        if (!showFaceGestures) return;
        float s = UiTheme.Scale;
        float rowH = Mathf.Round(FaceGestureRowHeight * s);
        float w = Mathf.Round(FaceGestureMenuWidth * s);
        int n = FaceMoods.Gestures.Length;
        var area = new Rect(Mathf.Round(18f * s), (Screen.height - rowH * (n + 2)) * 0.5f, w, rowH * (n + 2));
        GUILayout.BeginArea(area);
        GUILayout.BeginVertical(UiTheme.Window);
        GUILayout.Label("Gestos de la cara", UiTheme.WindowTitle);
        for (int i = 0; i < n; i++)
            if (UiTheme.FitButton($"{i + 1}. {DisplayText.FaceGesture(FaceMoods.Gestures[i].Id)}", UiTheme.Button, rowH))
                PlayBossFaceGesture(i);
        GUILayout.EndVertical();
        UiTheme.Corners(GUILayoutUtility.GetLastRect());
        GUILayout.EndArea();
    }
}
