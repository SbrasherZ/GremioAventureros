using System.Globalization;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Guild pause menu opened on Esc: freezes simulation time, frees the cursor, and hosts controls, tutorial, options, new game and quit.
public partial class GuildBootstrap
{
    const float PauseWindowWidth = 500f;
    const float PauseOptionsWidth = 580f;
    const float PauseMainHeight = 421f; // two more buttons: Guardar and Cargar partida
    const float PauseControlsHeight = 540f;
    const float PauseTutorialHeight = 260f;
    const float PauseOptionsHeight = 640f;
    const float PauseButtonHeight = 34f;
    const float OptionsOptionButtonHeight = 30f;
    const float OptionsStepButtonWidth = 42f;
    const int PauseGuiDepth = -100; // above regular HUD (0) and below LoadingScreen (-1000)
    const int TwitchChannelFieldMaxLength = 80;

    enum PausePage { Main, Controls, Tutorial, Options, Slots }

    static readonly (UiStyle Style, string Label)[] StyleOptions =
    {
        (UiStyle.Isekai, "Sistema"),
        (UiStyle.Parchment, "Pergamino"),
        (UiStyle.Stone, "Piedra"),
        (UiStyle.Ledger, "Libro de cuentas"),
    };

    static readonly (float Scale, string Label)[] UiScaleOptions =
    {
        (GameSettings.UiScaleNormal, "Normal"),
        (GameSettings.UiScaleLarge, "Grande"),
        (GameSettings.UiScaleExtraLarge, "Muy grande"),
    };

    static readonly (FullScreenMode Mode, string Label)[] DisplayModeOptions =
    {
        (FullScreenMode.ExclusiveFullScreen, "Pantalla completa"),
        (FullScreenMode.FullScreenWindow, "Ventana sin bordes"),
        (FullScreenMode.Windowed, "Ventana"),
    };

    static readonly (GraphicsLevel Level, string Label)[] GraphicsLevelOptions =
    {
        (GraphicsLevel.Low, "Bajo"),
        (GraphicsLevel.Medium, "Medio"),
        (GraphicsLevel.High, "Alto"),
    };

    static readonly (SkinQuality Quality, string Label)[] SkinOptions =
    {
        (SkinQuality.Simple, "Simple"),
        (SkinQuality.Smooth, "Suave"),
        (SkinQuality.Detailed, "Detallada"),
    };

    static readonly (BodyJiggle.Level Level, string Label)[] BodyPhysicsOptions =
    {
        (BodyJiggle.Level.Off, "Apagada"),
        (BodyJiggle.Level.Subtle, "Sutil"),
        (BodyJiggle.Level.Anime, "Anime"),
    };

    static readonly (SunShadowQuality Quality, string Label)[] SunShadowOptions =
    {
        (SunShadowQuality.Off, "No"),
        (SunShadowQuality.Low, "Baja"),
        (SunShadowQuality.Medium, "Media"),
        (SunShadowQuality.High, "Alta"),
    };

    static readonly (PointLightShadowMode Mode, string Label)[] PointLightShadowOptions =
    {
        (PointLightShadowMode.Off, "No"),
        (PointLightShadowMode.Nearest4, "4 cercanas"),
        (PointLightShadowMode.AllNear, "Todas cercanas"),
    };

    static readonly (SsaoQuality Quality, string Label)[] SsaoOptions =
    {
        (SsaoQuality.Off, "No"),
        (SsaoQuality.Low, "Bajo"),
        (SsaoQuality.High, "Alto"),
    };

    static readonly (int Samples, string Label)[] MsaaOptions =
    {
        (GameSettings.MsaaOff, "No"),
        (GameSettings.Msaa2x, "2x"),
        (GameSettings.Msaa4x, "4x"),
    };

    static readonly (int Level, string Label)[] AnisoOptions =
    {
        (GameSettings.AnisoOff, "No"),
        (GameSettings.Aniso4x, "4x"),
        (GameSettings.Aniso8x, "8x"),
        (GameSettings.Aniso16x, "16x"),
    };

    static readonly (TextureQuality Quality, string Label)[] TextureOptions =
    {
        (TextureQuality.Low, "Baja"),
        (TextureQuality.Medium, "Media"),
        (TextureQuality.High, "Alta (2K)"),
    };

    static readonly (VegetationQuality Quality, string Label)[] VegetationOptions =
    {
        (VegetationQuality.Low, "Baja"),
        (VegetationQuality.Medium, "Media"),
        (VegetationQuality.High, "Alta"),
    };

    static readonly (ScreenAntialiasing Mode, string Label)[] ScreenAaOptions =
    {
        (ScreenAntialiasing.None, "No"),
        (ScreenAntialiasing.Fxaa, "FXAA"),
        (ScreenAntialiasing.Smaa, "SMAA"),
        (ScreenAntialiasing.Taa, "TAA"),
    };

    static readonly (float Metres, string Label)[] FigureDistanceOptions =
    {
        (GameSettings.FigureDistanceLow, "40 m"),
        (GameSettings.FigureDistanceMedium, "80 m"),
        (GameSettings.FigureDistanceHigh, "120 m"),
    };

    struct ControlGroup
    {
        public string Title;
        public string[] Entries;
    }

    static readonly ControlGroup[] ControlGroups =
    {
        new ControlGroup
        {
            Title = "Moverse",
            Entries = new[]
            {
                "WASD: caminar",
                "Ratón: mirar alrededor",
                "Shift izq.: correr",
                "U: desenfundar o enfundar el arma",
            },
        },
        new ControlGroup
        {
            Title = "Recepción",
            Entries = new[]
            {
                "E: abrir solicitud de grupo (en el mostrador)",
                "Q: rechazar grupo (en el mostrador)",
                "C: vender recursos a la Corona (en el mostrador)",
                "H: cambiar política de la recepcionista",
                "J: contratar o despedir recepcionista",
            },
        },
        new ControlGroup
        {
            Title = "Paneles",
            Entries = new[]
            {
                "L: últimos partes",
                "M: muro de hazañas",
                "I: poblado (información)",
                "Tab: inventario",
                "F3: modo desarrollador (números, aventureros, registro) · G: registro (1–6 o ←→: pestañas · Esc: cerrar)",
                "O: salir en persona (↑↓: elegir · Espacio/Enter: marcar o confirmar · Supr/Retroceso: cancelar salida lista · Esc: cerrar)",
            },
        },
        new ControlGroup
        {
            Title = "Construir",
            Entries = new[]
            {
                "B: entrar o salir del modo construir",
                "Z / X: pestaña anterior / siguiente (Funcionales, Adentro, Afuera)",
                "1–4: elegir edificio",
                "Rueda del ratón: recorrer la pestaña actual",
                "Alt: soltar el cursor para elegir pestaña o fila",
                "M: mover la pieza apuntada (clic para soltar, Esc o M para cancelar)",
                "Supr: quitar la pieza apuntada",
                "F: otra variante de la pieza (apuntada o nueva) o estilo de casa",
                "R: girar 90°",
                "Clic izq.: colocar o soltar pieza",
            },
        },
        new ControlGroup
        {
            Title = "Otros",
            Entries = new[]
            {
                "E: acción con lo que tengas cerca (portón, mostrador, almacén, sillón del Jefe, tienda, puerta, pozo, fogata, aventurero)",
                "E: continuar el resumen de vuelta",
                "Enter: elegir destino en el mapa o confirmar en paneles",
                "N (dos veces): partida nueva (otra tecla cancela)",
                "F2: chat simulado (Enter: enviar)",
                "K: ir a la arena de combate",
                "Esc: pausa (o cerrar panel / salir de construir)",
            },
        },
    };

    static readonly (string Title, string Body)[] TutorialPages =
    {
        ("La recepción", "Los aventureros toman solos los encargos de uno. Para una mazmorra arman un grupo junto al mostrador y te piden permiso: acércate al mostrador y aprieta E para leer la nota y aprobar o rechazar."),
        ("El portón", "Al final de la calle está el portón del pueblo. Acércate y aprieta E para abrirlo; con O sales en persona a una mazmorra con dos aventureros."),
        ("El pueblo", "Los aventureros cobran, comen, compran parcelas y levantan casas y tiendas. Con I ves el poblado; el uso y el precio de las parcelas se fijan en tu oficina."),
    };

    /// <summary>
    /// True while the guild pause menu is open (exposed for PlayMode tests).
    /// </summary>
    static bool paused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetPauseStatics() => paused = false;

    public static bool Paused
    {
        get => paused;
        private set
        {
            paused = value;
            GameSettings.SetMenuFrameCap(paused);
        }
    }

    bool showPause;
    PausePage pausePage;
    int tutorialPage;
    float savedTimeScale = 1f;
    Vector2 controlsScroll;
    Vector2 optionsScroll;
    Vector2 pauseMainScroll; // big text or a 720p screen would clip the last buttons of the fixed-height main page
    string twitchChannelInput;
    bool twitchChannelInputLoaded;
    bool chatPlatformKick; // options selector: Kick (true) or Twitch (false)

    static Texture2D pauseBackdropTex, pauseBoxTex;
    GUIStyle pauseBoxStyle, pauseTitleStyle, pauseHeadingStyle, pauseBodyStyle;
    int pauseStylesVersion = -1;

    void OnDestroy()
    {
        if (inventoryHost) { if (showInventoryMenu) CloseInventoryMenu(); CloseHoloImmediate(); return; }
        GameSettings.Changed -= OnGraphicsSettingsChanged;
        CloseHoloImmediate();
        RestoreWorldFromMainMenu();
        if (cam) GraphicsApplier.ClearGuildCamera(cam.GetComponent<Camera>());
        DisposeTwitchChat();
        if (showInventoryMenu) CloseInventoryMenu();
        DestroyTutorialPortrait();
        ClearBuildThumbs();
        RestoreBuildCursor();
        if (showPause) ClosePauseMenu();
        Paused = false;
    }

    /// <summary>
    /// Handles Esc for closing secondary guild panels or toggling/navigating the pause menu.
    /// Returns true while the pause menu is open or Esc closed a panel this frame.
    /// </summary>
    bool PauseMenuOpen(Keyboard keyboard)
    {
        if (showPause)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (pausePage == PausePage.Main) ClosePauseMenu();
                else pausePage = PausePage.Main;
            }
            return true;
        }

        if (!keyboard.escapeKey.wasPressedThisFrame) return false;
        if (inspectedNpc != null) { inspectedNpc = null; ClearModerationUiState(); return true; }
        if (building)
        {
            if (CancelBuildMoveIfActive()) return true;
            SetBuildMode(false);
            return true;
        }
        if (showReports) { showReports = false; return true; }
        if (showWall) { showWall = false; return true; }
        if (showTown) { showTown = false; return true; }

        OpenPauseMenu();
        return true;
    }

    void OpenPauseMenu()
    {
        if (showPause) return;
        pendingBuildAfterSeat = false;
        showPause = true;
        CloseHoloImmediate();
        if (showInventoryMenu) CloseInventoryMenu();
        CloseCounterModeImmediate();
        pausePage = PausePage.Main;
        tutorialPage = 0;
        SyncTwitchChannelInput();
        Paused = true;
        savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ClosePauseMenu()
    {
        if (!showPause) return;
        showPause = false;
        Paused = false;
        Time.timeScale = savedTimeScale;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void EnsurePauseStyles()
    {
        if (pauseBoxStyle != null && pauseStylesVersion == UiTheme.Version) return;
        pauseStylesVersion = UiTheme.Version;
        pauseBoxStyle = new GUIStyle(UiTheme.Window);
        pauseTitleStyle = new GUIStyle(UiTheme.WindowTitle)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(22f * UiTheme.Scale),
        };
        Color accent = UiTheme.AccentColor;
        pauseHeadingStyle = new GUIStyle(UiTheme.WindowText) { fontStyle = FontStyle.Bold };
        pauseHeadingStyle.normal.textColor = accent;
        pauseHeadingStyle.hover.textColor = accent;
        pauseHeadingStyle.active.textColor = accent;
        pauseHeadingStyle.focused.textColor = accent;
        pauseBodyStyle = new GUIStyle(UiTheme.WindowText);
    }

    void DrawPauseMenu()
    {
        if (!showPause) return;

        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), SolidTex(ref pauseBackdropTex, new Color(0f, 0f, 0f, 0.55f)));

        float s = UiTheme.Scale;
        float desiredHeight = pausePage switch
        {
            PausePage.Controls => PauseControlsHeight,
            PausePage.Tutorial => PauseTutorialHeight,
            PausePage.Options => PauseOptionsHeight,
            PausePage.Slots => PauseSlotsHeight,
            _ => BossTutorialActive ? PauseMainHeight + PauseButtonHeight + 8f : PauseMainHeight,
        };
        float desiredWidth = pausePage == PausePage.Options ? PauseOptionsWidth : PauseWindowWidth;
        float width = Mathf.Min(Mathf.Round(desiredWidth * s), Screen.width - 40f);
        float height = Mathf.Min(Mathf.Round(desiredHeight * s), Screen.height - 40f);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUILayout.BeginArea(area, UiTheme.Window);
        switch (pausePage)
        {
            case PausePage.Main: DrawPauseMain(); break;
            case PausePage.Controls: DrawPauseControls(width); break;
            case PausePage.Tutorial: DrawPauseTutorial(); break;
            case PausePage.Options: DrawPauseOptions(); break;
            case PausePage.Slots: DrawSaveSlots(); break;
        }
        GUILayout.EndArea();
        UiTheme.Corners(area);
    }

    void DrawPauseMain()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(PauseButtonHeight * s);
        float gap = Mathf.Round(4f * s);

        GUILayout.Label("[ Pausa ]", UiTheme.WindowTitle);
        GUILayout.Space(Mathf.Round(10f * s));
        pauseMainScroll = GUILayout.BeginScrollView(pauseMainScroll, GUILayout.ExpandHeight(true));
        if (GUILayout.Button("Continuar", UiTheme.Button, GUILayout.Height(btnH))) ClosePauseMenu();
        GUILayout.Space(gap);
        if (GUILayout.Button("Controles", UiTheme.Button, GUILayout.Height(btnH)))
        {
            controlsScroll = Vector2.zero;
            pausePage = PausePage.Controls;
        }
        GUILayout.Space(gap);
        if (GUILayout.Button("Tutorial", UiTheme.Button, GUILayout.Height(btnH)))
        {
            tutorialPage = 0;
            pausePage = PausePage.Tutorial;
        }
        if (BossTutorialActive)
        {
            GUILayout.Space(gap);
            if (GUILayout.Button("Saltar tutorial", UiTheme.Button, GUILayout.Height(btnH)))
                OpenTutorialSkipConfirmFromPause();
        }
        GUILayout.Space(gap);
        if (GUILayout.Button("Opciones", UiTheme.Button, GUILayout.Height(btnH)))
        {
            optionsScroll = Vector2.zero;
            pausePage = PausePage.Options;
        }
        GUILayout.Space(gap);
        if (GUILayout.Button("Guardar partida", UiTheme.Button, GUILayout.Height(btnH))) OpenSaveSlots(SlotAction.Save);
        GUILayout.Space(gap);
        if (GUILayout.Button("Cargar partida", UiTheme.Button, GUILayout.Height(btnH))) OpenSaveSlots(SlotAction.Load);
        GUILayout.Space(gap);
        if (GUILayout.Button("Partida nueva", UiTheme.Button, GUILayout.Height(btnH))) OpenSaveSlots(SlotAction.NewGame);
        GUILayout.Space(gap);
        if (GUILayout.Button("Salir", UiTheme.Button, GUILayout.Height(btnH))) QuitGame();
        GUILayout.EndScrollView();
    }

    void DrawPauseControls(float windowWidth)
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(PauseButtonHeight * s);
        float minKeyW = Mathf.Round(22f * s);
        float keyGap = Mathf.Round(6f * s);
        float rowGap = Mathf.Round(2f * s);
        float groupGap = Mathf.Round(6f * s);
        float scrollInnerW = Mathf.Max(120f, windowWidth - UiTheme.Window.padding.horizontal - 24f);
        string accentHex = ColorUtility.ToHtmlStringRGB(UiTheme.AccentColor);

        GUILayout.Label("[ Controles ]", UiTheme.WindowTitle);
        GUILayout.Space(Mathf.Round(8f * s));
        controlsScroll = GUILayout.BeginScrollView(controlsScroll, GUILayout.ExpandHeight(true));
        foreach (var group in ControlGroups)
        {
            GUILayout.Label($"<color=#{accentHex}><b>{group.Title}</b></color>", UiTheme.WindowText);
            foreach (var entry in group.Entries)
            {
                int colon = entry.IndexOf(": ", System.StringComparison.Ordinal);
                if (colon > 0)
                {
                    string key = entry.Substring(0, colon);
                    string desc = entry.Substring(colon + 2);
                    var keyContent = new GUIContent(key);
                    Vector2 keySize = UiTheme.KeyCap.CalcSize(keyContent);
                    float keyW = Mathf.Max(minKeyW, Mathf.Ceil(keySize.x) + 2f);
                    float keyH = Mathf.Ceil(keySize.y);
                    float descW = Mathf.Max(80f, scrollInnerW - keyW - keyGap);

                    GUILayout.BeginHorizontal();
                    GUILayout.Label(keyContent, UiTheme.KeyCap, GUILayout.Width(keyW), GUILayout.Height(keyH));
                    GUILayout.Space(keyGap);
                    GUILayout.Label(desc, UiTheme.WindowText, GUILayout.Width(descW));
                    GUILayout.EndHorizontal();
                }
                else
                {
                    GUILayout.Label(entry, UiTheme.WindowText, GUILayout.Width(scrollInnerW));
                }
                GUILayout.Space(rowGap);
            }
            GUILayout.Space(groupGap);
        }
        GUILayout.EndScrollView();
        GUILayout.Space(Mathf.Round(8f * s));
        if (GUILayout.Button("Volver", UiTheme.Button, GUILayout.Height(btnH))) pausePage = PausePage.Main;
    }

    void DrawPauseTutorial()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(PauseButtonHeight * s);
        string accentHex = ColorUtility.ToHtmlStringRGB(UiTheme.AccentColor);
        var page = TutorialPages[tutorialPage];

        GUILayout.Label("[ Tutorial ]", UiTheme.WindowTitle);
        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.Label($"<color=#{accentHex}><b>{tutorialPage + 1}/{TutorialPages.Length} · {page.Title}</b></color>", UiTheme.WindowText);
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label(page.Body, UiTheme.WindowText);
        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        bool canPrev = tutorialPage > 0;
        GUI.enabled = canPrev;
        if (UiTheme.FitButton("Anterior", canPrev ? UiTheme.Button : UiTheme.ButtonOff, btnH)) tutorialPage--;
        bool canNext = tutorialPage < TutorialPages.Length - 1;
        GUI.enabled = canNext;
        if (UiTheme.FitButton("Siguiente", canNext ? UiTheme.Button : UiTheme.ButtonOff, btnH)) tutorialPage++;
        GUI.enabled = true;
        if (UiTheme.FitButton("Volver", UiTheme.Button, btnH)) pausePage = PausePage.Main;
        GUILayout.EndHorizontal();
    }

    void DrawPauseOptions()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(PauseButtonHeight * s);
        float optH = Mathf.Round(OptionsOptionButtonHeight * s);
        float stepW = Mathf.Round(OptionsStepButtonWidth * s);
        float sectionGap = Mathf.Round(10f * s);
        float rowGap = Mathf.Round(6f * s);
        float tightGap = Mathf.Round(3f * s);
        string accentHex = ColorUtility.ToHtmlStringRGB(UiTheme.AccentColor);

        GUILayout.Label("[ Opciones ]", UiTheme.WindowTitle);
        GUILayout.Space(Mathf.Round(6f * s));

        optionsScroll = GUILayout.BeginScrollView(optionsScroll, GUILayout.ExpandHeight(true));

        // --- Screen ---
        DrawOptionsSectionHeading("Pantalla", accentHex);
        GUILayout.Space(tightGap);

        GUILayout.Label("Modo de pantalla", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        FullScreenMode currentMode = GameSettings.DisplayMode;
        GUILayout.BeginHorizontal();
        foreach (var option in DisplayModeOptions)
        {
            string label = option.Mode == currentMode
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.DisplayMode = option.Mode;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        var resolutions = GameSettings.GetAvailableResolutions();
        var currentRes = GameSettings.CurrentResolution;
        int resIndex = resolutions.FindIndex(r => r.Equals(currentRes));
        if (resIndex < 0 && resolutions.Count > 0) resIndex = 0;
        GUILayout.Label("Resolución", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        GUILayout.BeginHorizontal();
        bool canStepRes = resolutions.Count > 1;
        GUI.enabled = canStepRes;
        if (UiTheme.FitButton("<", canStepRes ? UiTheme.Button : UiTheme.ButtonOff, stepW, optH))
        {
            int next = (resIndex + 1) % resolutions.Count;
            GameSettings.SetResolution(resolutions[next].Width, resolutions[next].Height);
        }
        GUI.enabled = true;
        string resText = resolutions.Count > 0
            ? $"{resolutions[resIndex]} ({resIndex + 1}/{resolutions.Count})"
            : $"{Screen.width} × {Screen.height}";
        GUILayout.Label(resText, UiTheme.WindowText, GUILayout.Height(optH), GUILayout.ExpandWidth(true));
        GUI.enabled = canStepRes;
        if (UiTheme.FitButton(">", canStepRes ? UiTheme.Button : UiTheme.ButtonOff, stepW, optH))
        {
            int prev = (resIndex - 1 + resolutions.Count) % resolutions.Count;
            GameSettings.SetResolution(resolutions[prev].Width, resolutions[prev].Height);
        }
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        if (!canStepRes)
            UiTheme.Note("No se puede cambiar: esta pantalla ofrece una sola resolución", UiTheme.WindowText);

        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Sincronización vertical (VSync)", GameSettings.VSync, "Activada", "Desactivada", accentHex, optH,
            value => GameSettings.VSync = value);

        GUILayout.Space(rowGap);
        GUILayout.Label(GameSettings.VSync ? "Límite de FPS (solo con VSync desactivada)" : "Límite de FPS", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        int currentFps = GameSettings.FpsLimit;
        GUILayout.BeginHorizontal();
        foreach (int fps in GameSettings.FpsLimits)
        {
            string text = fps == 0 ? "Sin límite" : fps.ToString(CultureInfo.InvariantCulture);
            string label = fps == currentFps ? $"<color=#{accentHex}>{text}</color>" : text;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.FpsLimit = fps;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        float fov = GameSettings.FieldOfView;
        GUILayout.Label($"Campo de visión (FOV): {Mathf.RoundToInt(fov)}°", UiTheme.WindowText);
        float nextFov = Mathf.Round(GUILayout.HorizontalSlider(fov, GameSettings.MinFov, GameSettings.MaxFov));
        if (!Mathf.Approximately(nextFov, fov)) GameSettings.FieldOfView = nextFov;

        GUILayout.Space(rowGap);
        float brightness = GameSettings.Brightness;
        GUILayout.Label($"Brillo: {(brightness >= 0f ? "+" : "")}{brightness:0.0}", UiTheme.WindowText);
        float nextBrightness = GUILayout.HorizontalSlider(brightness, GameSettings.MinBrightness, GameSettings.MaxBrightness);
        if (Mathf.Abs(nextBrightness - brightness) >= GameSettings.BrightnessStep * 0.5f) GameSettings.Brightness = nextBrightness;

        GUILayout.Space(rowGap);
        float renderScale = GameSettings.RenderScale;
        GUILayout.Label(renderScale < 1f
            ? $"Resolución de renderizado: {Mathf.RoundToInt(renderScale * 100f)} % (reescalado STP)"
            : "Resolución de renderizado: 100 %", UiTheme.WindowText);
        float nextScale = GUILayout.HorizontalSlider(renderScale, GameSettings.MinRenderScale, GameSettings.MaxRenderScale);
        if (Mathf.Abs(nextScale - renderScale) >= GameSettings.RenderScaleStep * 0.5f) GameSettings.RenderScale = nextScale;

        // --- Graphics preset ---
        GUILayout.Space(sectionGap);
        DrawOptionsSectionHeading("Gráficos", accentHex);
        GUILayout.Space(tightGap);

        GraphicsLevel currentLevel = GameSettings.GraphicsLevel;
        GUILayout.BeginHorizontal();
        foreach (var option in GraphicsLevelOptions)
        {
            string label = option.Level == currentLevel
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.ApplyPreset(option.Level);
        }
        bool isCustom = currentLevel == GraphicsLevel.Custom;
        string customLabel = isCustom
            ? $"<color=#{accentHex}>Personalizado</color>"
            : "Personalizado";
        GUI.enabled = false;
        UiTheme.FitButton(customLabel, isCustom ? UiTheme.Button : UiTheme.ButtonOff, optH);
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        UiTheme.Note("«Personalizado» no se elige: se marca solo cuando cambias un detalle de abajo", UiTheme.WindowText);

        // --- Individual details ---
        GUILayout.Space(sectionGap);
        DrawOptionsSectionHeading("Detalles", accentHex);
        GUILayout.Space(tightGap);

        GUILayout.Label("Sombras del sol", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        SunShadowQuality currentSunShadow = GameSettings.SunShadow;
        GUILayout.BeginHorizontal();
        foreach (var option in SunShadowOptions)
        {
            string label = option.Quality == currentSunShadow
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.SunShadow = option.Quality;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        float shadowDist = GameSettings.ShadowDistance;
        GUILayout.Label($"Distancia de sombras: {Mathf.RoundToInt(shadowDist)} m", UiTheme.WindowText);
        float nextShadowDist = Mathf.Round(GUILayout.HorizontalSlider(shadowDist, GameSettings.MinShadowDistance, GameSettings.MaxShadowDistance) / GameSettings.ShadowDistanceStep) * GameSettings.ShadowDistanceStep;
        if (!Mathf.Approximately(nextShadowDist, shadowDist)) GameSettings.ShadowDistance = nextShadowDist;

        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Sombras suaves", GameSettings.SoftShadows, "Activadas", "Desactivadas", accentHex, optH,
            value => GameSettings.SoftShadows = value);

        GUILayout.Space(rowGap);
        GUILayout.Label("Sombras de faroles y luces cercanas", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        PointLightShadowMode currentLampShadow = GameSettings.PointLightShadows;
        GUILayout.BeginHorizontal();
        foreach (var option in PointLightShadowOptions)
        {
            string label = option.Mode == currentLampShadow
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.PointLightShadows = option.Mode;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        GUILayout.Label("Oclusión ambiental (SSAO)", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        SsaoQuality currentSsao = GameSettings.Ssao;
        GUILayout.BeginHorizontal();
        foreach (var option in SsaoOptions)
        {
            string label = option.Quality == currentSsao
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.Ssao = option.Quality;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Bloom", GameSettings.Bloom, "Activado", "Desactivado", accentHex, optH,
            value => GameSettings.Bloom = value);

        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Viñeta y corrección de color", GameSettings.VignetteAndColorGrading, "Activado", "Desactivado", accentHex, optH,
            value => GameSettings.VignetteAndColorGrading = value);

        GUILayout.Space(rowGap);
        GUILayout.Label("Antialiasing (MSAA)", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        int currentMsaa = GameSettings.MsaaSamples;
        GUILayout.BeginHorizontal();
        foreach (var option in MsaaOptions)
        {
            string label = option.Samples == currentMsaa
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.MsaaSamples = option.Samples;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        GUILayout.Label("Suavizado de pantalla (TAA apaga el MSAA)", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        ScreenAntialiasing currentAa = GameSettings.ScreenAa;
        GUILayout.BeginHorizontal();
        foreach (var option in ScreenAaOptions)
        {
            string label = option.Mode == currentAa
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.ScreenAa = option.Mode;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        GUILayout.Label("Filtrado anisotrópico", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        int currentAniso = GameSettings.Anisotropic;
        GUILayout.BeginHorizontal();
        foreach (var option in AnisoOptions)
        {
            string label = option.Level == currentAniso
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.Anisotropic = option.Level;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        GUILayout.Label("Calidad de texturas", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        TextureQuality currentTextures = GameSettings.Textures;
        GUILayout.BeginHorizontal();
        foreach (var option in TextureOptions)
        {
            string label = option.Quality == currentTextures
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.Textures = option.Quality;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        GUILayout.Label("Vegetación (la cantidad cambia al volver a cargar la zona)", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        VegetationQuality currentVegetation = GameSettings.Vegetation;
        GUILayout.BeginHorizontal();
        foreach (var option in VegetationOptions)
        {
            string label = option.Quality == currentVegetation
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.Vegetation = option.Quality;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        GUILayout.Label("Distancia de personajes", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        float currentFigDist = GameSettings.FigureDistance;
        GUILayout.BeginHorizontal();
        foreach (var option in FigureDistanceOptions)
        {
            string label = Mathf.Approximately(option.Metres, currentFigDist)
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.FigureDistance = option.Metres;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        float hairDist = GameSettings.HairPhysicsDistance;
        string hairDistLabel = hairDist <= 0f
            ? "Física del pelo: Desactivada"
            : $"Física del pelo: {Mathf.RoundToInt(hairDist)} m";
        GUILayout.Label(hairDistLabel, UiTheme.WindowText);
        float nextHairDist = Mathf.Round(GUILayout.HorizontalSlider(hairDist, GameSettings.MinHairDistance, GameSettings.MaxHairDistance));
        if (!Mathf.Approximately(nextHairDist, hairDist)) GameSettings.HairPhysicsDistance = nextHairDist;

        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Tela en armaduras", GameSettings.ArmourCloth, "Activada", "Desactivada", accentHex, optH,
            value => GameSettings.ArmourCloth = value);

        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Brillo del pelo", GameSettings.HairShine, "Activado", "Desactivado", accentHex, optH,
            value => GameSettings.HairShine = value);

        GUILayout.Space(rowGap);
        GUILayout.Label("Piel y luces de los personajes (Simple: sin antorchas)", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        SkinQuality currentSkin = GameSettings.Skin;
        GUILayout.BeginHorizontal();
        foreach (var option in SkinOptions)
        {
            string label = option.Quality == currentSkin
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.Skin = option.Quality;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(rowGap);
        GUILayout.Label("Física del cuerpo", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        BodyJiggle.Level currentBodyPhysics = GameSettings.BodyPhysics;
        GUILayout.BeginHorizontal();
        foreach (var option in BodyPhysicsOptions)
        {
            string label = option.Level == currentBodyPhysics
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.BodyPhysics = option.Level;
        }
        GUILayout.EndHorizontal();

        // camera effects: personal taste, not part of Bajo / Medio / Alto
        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Desenfoque de movimiento", GameSettings.MotionBlur, "Activado", "Desactivado", accentHex, optH,
            value => GameSettings.MotionBlur = value);

        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Profundidad de campo en el mostrador", GameSettings.DepthOfField, "Activada", "Desactivada", accentHex, optH,
            value => GameSettings.DepthOfField = value);

        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Grano de película", GameSettings.FilmGrain, "Activado", "Desactivado", accentHex, optH,
            value => GameSettings.FilmGrain = value);

        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Aberración cromática", GameSettings.ChromaticAberration, "Activada", "Desactivada", accentHex, optH,
            value => GameSettings.ChromaticAberration = value);

        // --- Audio & controls ---
        GUILayout.Space(sectionGap);
        DrawOptionsSectionHeading("Audio y controles", accentHex);
        GUILayout.Space(tightGap);

        float volume = GameSettings.Volume;
        GUILayout.Label($"Volumen: {Mathf.RoundToInt(volume * 100f)} %", UiTheme.WindowText);
        float nextVolume = GUILayout.HorizontalSlider(volume, GameSettings.MinVolume, GameSettings.MaxVolume);
        if (!Mathf.Approximately(nextVolume, volume)) GameSettings.Volume = nextVolume;
        GameAudio.DrawVolumeSliders();

        GUILayout.Space(rowGap);

        float sensitivity = GameSettings.MouseSensitivity;
        GUILayout.Label($"Sensibilidad del ratón: x{sensitivity.ToString("0.0", CultureInfo.InvariantCulture)}", UiTheme.WindowText);
        float nextSensitivity = GUILayout.HorizontalSlider(sensitivity, GameSettings.MinSensitivity, GameSettings.MaxSensitivity);
        if (!Mathf.Approximately(nextSensitivity, sensitivity)) GameSettings.MouseSensitivity = nextSensitivity;

        // --- Interface ---
        GUILayout.Space(sectionGap);
        DrawOptionsSectionHeading("Interfaz", accentHex);
        GUILayout.Space(tightGap);

        GUILayout.Label("Estilo de la interfaz", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        UiStyle currentStyle = GameSettings.Style;
        GUILayout.BeginHorizontal();
        foreach (var option in StyleOptions)
        {
            string label = option.Style == currentStyle
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.Style = option.Style;
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(rowGap);
        GUILayout.Label("Tamaño del texto", UiTheme.WindowText);
        GUILayout.Space(tightGap);
        float currentUiScale = GameSettings.UiScale;
        GUILayout.BeginHorizontal();
        foreach (var option in UiScaleOptions)
        {
            string label = Mathf.Approximately(option.Scale, currentUiScale)
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (UiTheme.FitButton(label, UiTheme.Button, optH))
                GameSettings.UiScale = option.Scale;
        }
        GUILayout.EndHorizontal();

        // --- Twitch / Kick ---
        GUILayout.Space(sectionGap);
        DrawOptionsSectionHeading("Chat de Twitch o Kick", accentHex);
        GUILayout.Space(tightGap);

        if (!twitchChannelInputLoaded) SyncTwitchChannelInput();
        GUILayout.BeginHorizontal();
        string twitchLabel = !chatPlatformKick ? $"<color=#{accentHex}>Twitch</color>" : "Twitch";
        string kickLabel = chatPlatformKick ? $"<color=#{accentHex}>Kick</color>" : "Kick";
        if (UiTheme.FitButton(twitchLabel, UiTheme.Button, optH)) chatPlatformKick = false;
        if (UiTheme.FitButton(kickLabel, UiTheme.Button, optH)) chatPlatformKick = true;
        GUILayout.EndHorizontal();
        GUILayout.Space(tightGap);
        twitchChannelInput = GUILayout.TextField(twitchChannelInput ?? "", TwitchChannelFieldMaxLength, UiTheme.Window, GUILayout.Height(btnH));
        if (chatPlatformKick)
            GUILayout.Label("Canal de Kick, o el id numérico del chat si la búsqueda falla", UiTheme.WindowSmall);

        GUILayout.Space(tightGap);
        string normalizedChannel = chatPlatformKick ? KickProtocol.NormalizeChannel(twitchChannelInput) : TwitchIrc.NormalizeChannel(twitchChannelInput);
        bool canConnect = normalizedChannel != null;
        bool canDisconnect = ChatSource is IChatLink || !string.IsNullOrEmpty(GameSettings.TwitchChannel) || !string.IsNullOrEmpty(GameSettings.KickChannel);

        GUILayout.BeginHorizontal();
        GUI.enabled = canConnect;
        if (UiTheme.FitButton("Conectar", canConnect ? UiTheme.Button : UiTheme.ButtonOff, optH))
            ConnectChat(chatPlatformKick, normalizedChannel);
        GUI.enabled = canDisconnect;
        if (UiTheme.FitButton("Desconectar", canDisconnect ? UiTheme.Button : UiTheme.ButtonOff, optH))
            DisconnectTwitchChat();
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        if (!canConnect)
            UiTheme.Note("No se puede conectar: escribe primero el canal", UiTheme.WindowText);
        if (!canDisconnect)
            UiTheme.Note("No se puede desconectar: no hay ningún chat conectado", UiTheme.WindowText);

        GUILayout.Space(tightGap);
        GUILayout.Label(TwitchStatusLine(), UiTheme.WindowSmall);

        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Globos de los espectadores (!globo)", GameSettings.ViewerBalloons, "Activados", "Desactivados", accentHex, optH,
            SetViewerBalloons);

        GUILayout.Space(rowGap);
        DrawOptionsToggleRow("Quién puede unirse (!unirse)", !GameSettings.SummonSubscribersOnly, "Todos", "Suscriptores", accentHex, optH,
            everyone => GameSettings.SummonSubscribersOnly = !everyone);
        UiTheme.Note("Los moderadores y el streamer siempre pueden invocar", UiTheme.WindowText);

        GUILayout.EndScrollView();

        GUILayout.Space(Mathf.Round(8f * s));
        if (UiTheme.FitButton("Volver", UiTheme.Button, btnH)) pausePage = PausePage.Main;
    }

    // A titled block (gap, caption, rule) like the ones of the Boss office; the colour comes from the theme.
    static void DrawOptionsSectionHeading(string title, string accentHex)
    {
        UiTheme.Block(title, UiTheme.WindowText, UiTheme.AccentColor);
    }

    static void DrawOptionsToggleRow(string title, bool current, string onLabel, string offLabel, string accentHex, float btnHeight, System.Action<bool> setter)
    {
        GUILayout.Label(title, UiTheme.WindowText);
        GUILayout.BeginHorizontal();
        string onText = current ? $"<color=#{accentHex}>{onLabel}</color>" : onLabel;
        string offText = !current ? $"<color=#{accentHex}>{offLabel}</color>" : offLabel;
        if (UiTheme.FitButton(onText, UiTheme.Button, btnHeight)) setter(true);
        if (UiTheme.FitButton(offText, UiTheme.Button, btnHeight)) setter(false);
        GUILayout.EndHorizontal();
    }

    void SyncTwitchChannelInput()
    {
        if (ChatSource is IChatLink active)
        {
            chatPlatformKick = active is KickChat;
            twitchChannelInput = active.Channel;
        }
        else
        {
            chatPlatformKick = string.IsNullOrEmpty(GameSettings.TwitchChannel) && !string.IsNullOrEmpty(GameSettings.KickChannel);
            twitchChannelInput = chatPlatformKick ? GameSettings.KickChannel : GameSettings.TwitchChannel;
        }
        twitchChannelInputLoaded = true;
    }

    static string TwitchStatusLine()
    {
        if (!(ChatSource is IChatLink link)) return "Desconectado";
        return link.Status switch
        {
            TwitchStatus.Connected => $"Conectado a {link.Platform}: {link.Channel} (F4: comandos para mostrar)",
            TwitchStatus.Connecting => "Conectando...",
            TwitchStatus.Error => string.IsNullOrEmpty(link.LastError) ? "Error" : $"Error: {link.LastError}",
            _ => "Desconectado",
        };
    }

    void QuitGame()
    {
        Save();
        ClosePauseMenu();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
