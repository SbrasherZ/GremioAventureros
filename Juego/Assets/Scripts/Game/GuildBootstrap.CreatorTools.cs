using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Creator comfort (author, 2026-11-25, from docs/investigacion/creadores_de_personaje.md E1, F1, F2): front, profile and
// back views, wheel zoom, hiding the panels, undo and redo, and reset or random for the open section only.
public partial class GuildBootstrap
{
    const float CreatorViewBarWidth = 470f;
    const float CreatorViewBarHeight = 44f;
    const float CreatorWheelStep = 0.12f;       // of the body-to-face zoom per wheel notch
    const float CreatorUndoMergeSeconds = 0.6f; // edits closer than this (a slider drag) are one undo step
    const int CreatorUndoMax = 60;
    static readonly (string Label, float Yaw)[] CreatorViews = { ("Frente", 0f), ("Perfil", 90f), ("Espalda", 180f) };

    float creatorZoomTarget;
    bool creatorHideUi;
    readonly List<(Dictionary<string, int> Values, bool Female)> creatorUndo = new List<(Dictionary<string, int>, bool)>();
    readonly List<(Dictionary<string, int> Values, bool Female)> creatorRedo = new List<(Dictionary<string, int>, bool)>();
    (Dictionary<string, int> Values, bool Female) creatorLastState;
    float creatorLastChange = -10f;

    void ResetCreatorTools()
    {
        creatorZoomTarget = 0f;
        creatorHideUi = false;
        creatorUndo.Clear();
        creatorRedo.Clear();
        creatorLastState = Snapshot();
    }

    (Dictionary<string, int>, bool) Snapshot() =>
        (new Dictionary<string, int>(draftLook.Values, StringComparer.Ordinal), draftLook.Female);

    static bool SameState((Dictionary<string, int> Values, bool Female) a, Dictionary<string, int> values, bool female)
    {
        if (a.Values == null || a.Female != female || a.Values.Count != values.Count) return false;
        foreach (var kv in values)
            if (!a.Values.TryGetValue(kv.Key, out int v) || v != kv.Value) return false;
        return true;
    }

    // Once per frame: a change starts a new undo step unless it continues the last one (a slider being dragged).
    void TrackCreatorUndo()
    {
        if (SameState(creatorLastState, draftLook.Values, draftLook.Female)) return;
        if (Time.unscaledTime - creatorLastChange > CreatorUndoMergeSeconds && creatorLastState.Values != null)
        {
            creatorUndo.Add(creatorLastState);
            if (creatorUndo.Count > CreatorUndoMax) creatorUndo.RemoveAt(0);
            creatorRedo.Clear();
        }
        creatorLastChange = Time.unscaledTime;
        creatorLastState = Snapshot();
    }

    void CreatorUndoStep(bool redo)
    {
        var from = redo ? creatorRedo : creatorUndo;
        var to = redo ? creatorUndo : creatorRedo;
        if (from.Count == 0) return;
        to.Add(Snapshot());
        var state = from[from.Count - 1];
        from.RemoveAt(from.Count - 1);
        draftLook.Values = new Dictionary<string, int>(state.Values, StringComparer.Ordinal);
        draftLook.Female = state.Female;
        creatorLastState = Snapshot();
        creatorLastChange = -10f;
    }

    void CreatorToolKeys(Keyboard keyboard)
    {
        bool ctrl = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
        if (!ctrl) return;
        if (keyboard.zKey.wasPressedThisFrame) CreatorUndoStep(redo: keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        else if (keyboard.yKey.wasPressedThisFrame) CreatorUndoStep(redo: true);
    }

    // Wheel over the clear middle of the screen: closer or farther, between the whole body and the face.
    void CreatorWheelZoom(Mouse mouse, float leftEdge, float rightEdge)
    {
        if (mouse == null) return;
        float wheel = mouse.scroll.ReadValue().y;
        float x = mouse.position.ReadValue().x;
        if (wheel == 0f || x <= leftEdge || x >= rightEdge) return;
        creatorZoomTarget = Mathf.Clamp01(creatorZoomTarget + Mathf.Sign(wheel) * CreatorWheelStep);
    }

    void DrawCreatorViewBar(float s, float margin)
    {
        float w = Mathf.Round(CreatorViewBarWidth * s);
        float h = Mathf.Round(CreatorViewBarHeight * s);
        float btnH = Mathf.Round(CreatorControlButtonHeight * s);
        var area = new Rect((Screen.width - w) * 0.5f, margin, w, h);
        GUILayout.BeginArea(area);
        GUILayout.BeginHorizontal(UiTheme.Window, GUILayout.Width(w), GUILayout.Height(h));
        foreach (var (label, yaw) in CreatorViews)
            if (UiTheme.FitButton(label, UiTheme.Button, btnH)) creatorYaw = yaw;
        GUILayout.Space(Mathf.Round(CreatorRowGap * s));
        if (UiTheme.FitButton(creatorHideUi ? "Mostrar menús" : "Ocultar menús", UiTheme.Button, btnH))
            creatorHideUi = !creatorHideUi;
        GUILayout.EndHorizontal();
        UiTheme.Corners(GUILayoutUtility.GetLastRect());
        GUILayout.EndArea();
    }

    // Under the section title: undo, redo, and reset or random for this section's controls only.
    void DrawCreatorSectionTools(float s)
    {
        float btnH = Mathf.Round(CreatorControlButtonHeight * s);
        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton("Deshacer", creatorUndo.Count > 0 ? UiTheme.Button : UiTheme.ButtonOff, btnH)) CreatorUndoStep(false);
        if (UiTheme.FitButton("Rehacer", creatorRedo.Count > 0 ? UiTheme.Button : UiTheme.ButtonOff, btnH)) CreatorUndoStep(true);
        if (UiTheme.FitButton("Restablecer sección", UiTheme.Button, btnH)) ResetCreatorSection();
        if (UiTheme.FitButton("Aleatorio sección", UiTheme.Button, btnH)) RandomizeCreatorValues(InOpenSection);
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(CreatorRowGap * s) * 0.5f);
    }

    bool InOpenSection(CreatorControlDef def) => def.Branch == creatorBranch && def.SubBranch == creatorSubBranch;

    void ResetCreatorSection()
    {
        foreach (var def in CreatorControls)
        {
            if (!InOpenSection(def) || !MatchesSex(def.Filter, draftLook.Female)) continue;
            draftLook.Set(def.Id, def.Id == "chest" ? ChestDefault(draftLook.Female) : def.DefaultValue);
            if (def.Id == "eye_color") draftLook.Set(HumanBody.EyeRightLookId, 0);
            if (def.Id == "hair_color") draftLook.Set("hair_two_tone", 0);
        }
    }
}
