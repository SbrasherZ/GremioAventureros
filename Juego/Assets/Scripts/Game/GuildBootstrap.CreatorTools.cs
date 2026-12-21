using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// Creator comfort (author, 2026-11-25, from docs/investigacion/creadores_de_personaje.md E1, F1, F2): front, profile and
// back views, wheel zoom, hiding the panels, undo and redo, reset or random for the open section only, and preview lights.
public partial class GuildBootstrap
{
    const float CreatorViewBarWidth = 500f;
    const float CreatorViewBarHeight = 114f;
    const float CreatorWheelStep = 0.12f;       // of the body-to-face zoom per wheel notch
    const float CreatorUndoMergeSeconds = 0.6f; // edits closer than this (a slider drag) are one undo step
    const int CreatorUndoMax = 60;
    static readonly (string Label, float Yaw)[] CreatorViews = { ("Frente", 0f), ("Perfil", 90f), ("Espalda", 180f) };
    static readonly string[] CreatorViewsEn = { "Front", "Side", "Back" };

    // Preview lighting presets copied from GuildBootstrap.Day.cs (Sky / Moon), Furniture.Pieces.cs (WarmLight / Chandelier),
    // and CaveTuningGame.cs (Torch / CaveDarkAmbient) so colours in the creator match how the game lights them.
    enum CreatorLightPreset { Studio, Guild, Day, Night, Torch }
    static readonly string[] CreatorLightLabels = { "Estudio", "Gremio", "Día", "Noche", "Antorcha" };
    static readonly string[] CreatorLightLabelsEn = { "Studio", "Guild", "Day", "Night", "Torch" };

    // Gremio (warm interior: Furniture.WarmLight + chandelier intensity/range).
    static readonly Color CreatorGuildKeyColor = new Color(1f, 0.72f, 0.45f);
    const float CreatorGuildKeyIntensity = 1.05f;
    static readonly Vector3 CreatorGuildKeyEuler = new Vector3(52f, 195f, 0f);
    static readonly Color CreatorGuildLampColor = new Color(1f, 0.72f, 0.45f);
    const float CreatorGuildLampIntensity = 3.2f;
    const float CreatorGuildLampRange = 13f;
    static readonly Vector3 CreatorGuildLampPos = new Vector3(0.45f, 2.75f, 1.35f);
    static readonly Color CreatorGuildAmbient = new Color(0.36f, 0.28f, 0.21f);
    static readonly Color CreatorGuildBackdrop = new Color(0.10f, 0.07f, 0.05f, 1f);

    // Día (sun outside: GuildBootstrap.Day.cs midday Sky elevation 45, intensity 2, white sun).
    static readonly Color CreatorDaySunColor = Color.white;
    const float CreatorDaySunIntensity = 2.0f;
    static readonly Vector3 CreatorDaySunEuler = new Vector3(45f, 205f, 0f);
    static readonly Color CreatorDayAmbient = new Color(0.58f, 0.64f, 0.74f);
    static readonly Color CreatorDayBackdrop = new Color(0.14f, 0.22f, 0.34f, 1f);

    // Noche (cool and dim: GuildBootstrap.Day.cs MoonLightColor, MoonLightElevation 35, full moon ~0.6, night ambient ratio).
    static readonly Color CreatorNightMoonColor = new Color(0.62f, 0.70f, 1f);
    const float CreatorNightMoonIntensity = 0.55f;
    static readonly Vector3 CreatorNightMoonEuler = new Vector3(35f, 155f, 0f);
    static readonly Color CreatorNightAmbient = new Color(0.16f, 0.19f, 0.28f);
    static readonly Color CreatorNightBackdrop = new Color(0.03f, 0.04f, 0.09f, 1f);

    // Antorcha (warm, low, from one side: CaveTuningGame TorchColor, TorchIntensity 4, TorchRange 11, near CaveDarkAmbient).
    static readonly Color CreatorTorchColor = CaveTuningGame.TorchColor;
    const float CreatorTorchKeyIntensity = 1.15f;
    static readonly Vector3 CreatorTorchKeyEuler = new Vector3(-8f, 125f, 0f);
    const float CreatorTorchPointIntensity = 4.0f;
    const float CreatorTorchPointRange = 11f;
    static readonly Vector3 CreatorTorchPointPos = new Vector3(-1.05f, 0.95f, 0.85f);
    static readonly Color CreatorTorchAmbient = new Color(0.05f, 0.045f, 0.06f);
    static readonly Color CreatorTorchBackdrop = new Color(0.04f, 0.03f, 0.03f, 1f);

    float creatorZoomTarget;
    bool creatorHideUi;
    CreatorLightPreset creatorLightPreset = CreatorLightPreset.Studio;
    Light creatorStagePointLight;
    Light creatorStageDirLight;
    bool creatorLightingSaved;
    AmbientMode creatorSavedAmbientMode;
    Color creatorSavedAmbientLight;
    Color creatorSavedAmbientSky;
    Color creatorSavedAmbientEquator;
    Color creatorSavedAmbientGround;
    float creatorSavedAmbientIntensity;
    SphericalHarmonicsL2 creatorSavedAmbientProbe;
    Light creatorSavedSun;
    bool creatorSavedSunEnabled;
    Quaternion creatorSavedSunRotation;
    Color creatorSavedSunColor;
    float creatorSavedSunIntensity;
    LightShadows creatorSavedSunShadows;
    readonly List<(Dictionary<string, int> Values, bool Female)> creatorUndo = new List<(Dictionary<string, int>, bool)>();
    readonly List<(Dictionary<string, int> Values, bool Female)> creatorRedo = new List<(Dictionary<string, int>, bool)>();
    (Dictionary<string, int> Values, bool Female) creatorLastState;
    float creatorLastChange = -10f;

    void ResetCreatorTools()
    {
        creatorZoomTarget = 0f;
        creatorHideUi = false;
        creatorLightPreset = CreatorLightPreset.Studio;
        ApplyCreatorLighting();
        creatorUndo.Clear();
        creatorRedo.Clear();
        creatorLastState = Snapshot();
    }

    // Creates stage lights on creatorStage and snapshots global RenderSettings + scene sun for exact restore on close.
    void SetupCreatorLights()
    {
        if (!creatorStage) return;

        if (!creatorLightingSaved)
        {
            creatorLightingSaved = true;
            creatorSavedAmbientMode = RenderSettings.ambientMode;
            creatorSavedAmbientLight = RenderSettings.ambientLight;
            creatorSavedAmbientSky = RenderSettings.ambientSkyColor;
            creatorSavedAmbientEquator = RenderSettings.ambientEquatorColor;
            creatorSavedAmbientGround = RenderSettings.ambientGroundColor;
            creatorSavedAmbientIntensity = RenderSettings.ambientIntensity;
            creatorSavedAmbientProbe = RenderSettings.ambientProbe;

            Light sceneSun = sun;
            if (!sceneSun)
            {
                foreach (var l in FindObjectsByType<Light>())
                {
                    if (l.type == LightType.Directional && !l.transform.IsChildOf(creatorStage.transform))
                    {
                        sceneSun = l;
                        break;
                    }
                }
            }
            creatorSavedSun = sceneSun;
            if (creatorSavedSun)
            {
                creatorSavedSunEnabled = creatorSavedSun.enabled;
                creatorSavedSunRotation = creatorSavedSun.transform.rotation;
                creatorSavedSunColor = creatorSavedSun.color;
                creatorSavedSunIntensity = creatorSavedSun.intensity;
                creatorSavedSunShadows = creatorSavedSun.shadows;
            }
        }

        creatorStagePointLight = new GameObject("CreadorLuzPuntual").AddComponent<Light>();
        creatorStagePointLight.transform.SetParent(creatorStage.transform, false);
        creatorStagePointLight.type = LightType.Point;
        creatorStagePointLight.shadows = LightShadows.None;
        creatorStagePointLight.enabled = false;

        if (!creatorSavedSun)
        {
            creatorStageDirLight = new GameObject("CreadorLuzDireccional").AddComponent<Light>();
            creatorStageDirLight.transform.SetParent(creatorStage.transform, false);
            creatorStageDirLight.type = LightType.Directional;
            creatorStageDirLight.shadows = LightShadows.None;
            creatorStageDirLight.enabled = false;
        }

        creatorLightPreset = CreatorLightPreset.Studio;
        ApplyCreatorLighting();
    }

    void RestoreGlobalCreatorLighting()
    {
        if (!creatorLightingSaved) return;
        RenderSettings.ambientMode = creatorSavedAmbientMode;
        RenderSettings.ambientLight = creatorSavedAmbientLight;
        RenderSettings.ambientSkyColor = creatorSavedAmbientSky;
        RenderSettings.ambientEquatorColor = creatorSavedAmbientEquator;
        RenderSettings.ambientGroundColor = creatorSavedAmbientGround;
        RenderSettings.ambientIntensity = creatorSavedAmbientIntensity;
        RenderSettings.ambientProbe = creatorSavedAmbientProbe;

        if (creatorSavedSun)
        {
            creatorSavedSun.enabled = creatorSavedSunEnabled;
            creatorSavedSun.transform.rotation = creatorSavedSunRotation;
            creatorSavedSun.color = creatorSavedSunColor;
            creatorSavedSun.intensity = creatorSavedSunIntensity;
            creatorSavedSun.shadows = creatorSavedSunShadows;
        }
    }

    void RestoreCreatorLighting()
    {
        if (!creatorLightingSaved) return;
        RestoreGlobalCreatorLighting();
        creatorLightingSaved = false;
        creatorSavedSun = null;
    }

    void ApplyCreatorLighting()
    {
        if (!creatorStage) return;

        Light dirLight = creatorSavedSun ? creatorSavedSun : creatorStageDirLight;

        if (creatorLightPreset == CreatorLightPreset.Studio)
        {
            RestoreGlobalCreatorLighting();
            if (creatorStagePointLight) creatorStagePointLight.enabled = false;
            if (creatorStageDirLight) creatorStageDirLight.enabled = false;
            if (creatorCam) creatorCam.backgroundColor = CreatorBackdrop;
            return;
        }

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientIntensity = 1f;

        switch (creatorLightPreset)
        {
            case CreatorLightPreset.Guild:
                RenderSettings.ambientLight = CreatorGuildAmbient;
                SetCreatorDirLight(dirLight, CreatorGuildKeyColor, CreatorGuildKeyIntensity, CreatorGuildKeyEuler);
                SetCreatorPointLight(CreatorGuildLampPos, CreatorGuildLampColor, CreatorGuildLampIntensity, CreatorGuildLampRange);
                if (creatorCam) creatorCam.backgroundColor = CreatorGuildBackdrop;
                break;
            case CreatorLightPreset.Day:
                RenderSettings.ambientLight = CreatorDayAmbient;
                SetCreatorDirLight(dirLight, CreatorDaySunColor, CreatorDaySunIntensity, CreatorDaySunEuler);
                if (creatorStagePointLight) creatorStagePointLight.enabled = false;
                if (creatorCam) creatorCam.backgroundColor = CreatorDayBackdrop;
                break;
            case CreatorLightPreset.Night:
                RenderSettings.ambientLight = CreatorNightAmbient;
                SetCreatorDirLight(dirLight, CreatorNightMoonColor, CreatorNightMoonIntensity, CreatorNightMoonEuler);
                if (creatorStagePointLight) creatorStagePointLight.enabled = false;
                if (creatorCam) creatorCam.backgroundColor = CreatorNightBackdrop;
                break;
            case CreatorLightPreset.Torch:
                RenderSettings.ambientLight = CreatorTorchAmbient;
                SetCreatorDirLight(dirLight, CreatorTorchColor, CreatorTorchKeyIntensity, CreatorTorchKeyEuler);
                SetCreatorPointLight(CreatorTorchPointPos, CreatorTorchColor, CreatorTorchPointIntensity, CreatorTorchPointRange);
                if (creatorCam) creatorCam.backgroundColor = CreatorTorchBackdrop;
                break;
        }
    }

    static void SetCreatorDirLight(Light dirLight, Color color, float intensity, Vector3 euler)
    {
        if (!dirLight) return;
        dirLight.enabled = true;
        dirLight.color = color;
        dirLight.intensity = intensity;
        dirLight.transform.rotation = Quaternion.Euler(euler);
        dirLight.shadows = LightShadows.None;
    }

    void SetCreatorPointLight(Vector3 localPos, Color color, float intensity, float range)
    {
        if (!creatorStagePointLight) return;
        creatorStagePointLight.enabled = true;
        creatorStagePointLight.transform.localPosition = localPos;
        creatorStagePointLight.color = color;
        creatorStagePointLight.intensity = intensity;
        creatorStagePointLight.range = range;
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
        float gap = Mathf.Round(CreatorRowGap * s);
        Color prevColor = GUI.contentColor;
        var area = new Rect((Screen.width - w) * 0.5f, margin, w, h);
        GUILayout.BeginArea(area);
        GUILayout.BeginVertical(UiTheme.Window, GUILayout.Width(w), GUILayout.Height(h));

        GUILayout.BeginHorizontal();
        for (int i = 0; i < CreatorViews.Length; i++)
        {
            string viewLabel = Loc.IsEnglish ? CreatorViewsEn[i] : CreatorViews[i].Label;
            if (UiTheme.FitButton(viewLabel, UiTheme.Button, btnH)) creatorYaw = CreatorViews[i].Yaw;
        }
        GUILayout.Space(gap);
        if (UiTheme.FitButton(
            creatorHideUi ? Loc.T("Mostrar menús", "Show UI") : Loc.T("Ocultar menús", "Hide UI"),
            UiTheme.Button, btnH))
            creatorHideUi = !creatorHideUi;
        GUILayout.EndHorizontal();

        GUILayout.Space(Mathf.Round(gap * 0.5f));

        GUILayout.BeginHorizontal();
        GUILayout.Label(Loc.T("Luz:", "Lighting:"), UiTheme.WindowSmall, GUILayout.ExpandWidth(false), GUILayout.Height(btnH));
        GUILayout.Space(Mathf.Round(gap * 0.5f));
        for (int i = 0; i < CreatorLightLabels.Length; i++)
        {
            var preset = (CreatorLightPreset)i;
            GUI.contentColor = creatorLightPreset == preset ? UiTheme.AccentColor : prevColor;
            string lightLabel = Loc.IsEnglish ? CreatorLightLabelsEn[i] : CreatorLightLabels[i];
            if (UiTheme.FitButton(lightLabel, UiTheme.Button, btnH) && creatorLightPreset != preset)
            {
                creatorLightPreset = preset;
                ApplyCreatorLighting();
            }
        }
        GUI.contentColor = prevColor;
        GUILayout.EndHorizontal();

        GUILayout.Space(Mathf.Round(gap * 0.5f));
        DrawCreatorOutfitPoseRow(btnH, gap);

        GUILayout.EndVertical();
        UiTheme.Corners(GUILayoutUtility.GetLastRect());
        GUILayout.EndArea();
    }

    // Under the section title: undo, redo, and reset or random for this section's controls only.
    void DrawCreatorSectionTools(float s)
    {
        float btnH = Mathf.Round(CreatorControlButtonHeight * s);
        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton(Loc.T("Deshacer", "Undo"), creatorUndo.Count > 0 ? UiTheme.Button : UiTheme.ButtonOff, btnH)) CreatorUndoStep(false);
        if (UiTheme.FitButton(Loc.T("Rehacer", "Redo"), creatorRedo.Count > 0 ? UiTheme.Button : UiTheme.ButtonOff, btnH)) CreatorUndoStep(true);
        if (UiTheme.FitButton(Loc.T("Restablecer sección", "Reset tab"), UiTheme.Button, btnH)) ResetCreatorSection();
        if (UiTheme.FitButton(Loc.T("Aleatorio sección", "Random tab"), UiTheme.Button, btnH)) RandomizeCreatorValues(InOpenSection);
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
