using UnityEngine;
using UnityEngine.InputSystem;

// Start-of-game main menu drawn over an opaque themed backdrop before gameplay begins.
public partial class GuildBootstrap
{
    const int MainMenuBackdropHeight = 64;
    const float MainMenuBackdropBorderTint = 0.10f;
    const float MainMenuTitleSize = 46f;
    const float MainMenuLeftMargin = 72f;
    const float MainMenuTopMargin = 80f;
    const float MainMenuColumnWidth = 340f;
    const float MainMenuColumnHeight = 420f;
    const float MainMenuButtonHeight = 44f;
    const float MainMenuButtonGap = 6f;
    const float MainMenuSubTopGap = 28f;
    const float MainMenuSubtitleGap = 4f;
    const float MainMenuSoonWidth = 104f;
    const float MainMenuVersionWidth = 120f;
    const float MainMenuVersionHeight = 26f;
    const float MainMenuEdgeMargin = 16f;
    const float MainMenuSubPad = 40f;

    static readonly Color MainMenuBgTopColor = new Color(0.05f, 0.12f, 0.24f, 1f);
    static readonly Color MainMenuBgBottomColor = new Color(0.015f, 0.025f, 0.05f, 1f);

    public static bool MainMenuShown { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetMainMenuState()
    {
        MainMenuShown = false;
        NewGameAsAdventurer = NewGameAsStreamer = false;
        SkipTutorialForTest = false;
    }

    bool showMainMenu;
    bool loadedFromSave;
    bool gamePlayed;
    bool worldHiddenForMainMenu;
    CameraClearFlags savedGuildCamClearFlags;
    Color savedGuildCamBgColor;
    int savedGuildCamCullingMask;
    static Texture2D mainMenuBackdropTex;
    static int mainMenuBackdropVersion = -1;

    public bool MainMenuOpen => showMainMenu;

    // Test hook: opens the start menu in batch-mode PlayMode tests where Start skips it.
    public void OpenMainMenuForTest() => OpenMainMenu();

    void HideWorldForMainMenu()
    {
        bool holoWasUp = holoState == HoloState.Opening || holoState == HoloState.Open;
        CloseHoloImmediate();
        if (holoWasUp && showInventoryMenu) CloseInventoryMenu();
        var guildCam = cam ? cam.GetComponent<Camera>() : null;
        if (!guildCam) return;
        if (!worldHiddenForMainMenu)
        {
            savedGuildCamClearFlags = guildCam.clearFlags;
            savedGuildCamBgColor = guildCam.backgroundColor;
            savedGuildCamCullingMask = guildCam.cullingMask;
            worldHiddenForMainMenu = true;
        }
        guildCam.clearFlags = CameraClearFlags.SolidColor;
        guildCam.backgroundColor = MainMenuBgBottomColor;
        guildCam.cullingMask = 0;
    }

    void RestoreWorldFromMainMenu()
    {
        if (!worldHiddenForMainMenu) return;
        worldHiddenForMainMenu = false;
        var guildCam = cam ? cam.GetComponent<Camera>() : null;
        if (!guildCam) return;
        guildCam.clearFlags = savedGuildCamClearFlags;
        guildCam.backgroundColor = savedGuildCamBgColor;
        guildCam.cullingMask = savedGuildCamCullingMask;
    }

    static Texture2D MainMenuBackdropTex()
    {
        if (mainMenuBackdropTex && mainMenuBackdropVersion == UiTheme.Version)
            return mainMenuBackdropTex;
        mainMenuBackdropVersion = UiTheme.Version;
        if (!mainMenuBackdropTex)
        {
            mainMenuBackdropTex = new Texture2D(1, MainMenuBackdropHeight, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }
        Color border = UiTheme.BorderColor;
        Color top = Color.Lerp(MainMenuBgTopColor, new Color(border.r, border.g, border.b, 1f), MainMenuBackdropBorderTint);
        top.a = 1f;
        Color bottom = MainMenuBgBottomColor;
        bottom.a = 1f;
        var pixels = new Color[MainMenuBackdropHeight];
        for (int y = 0; y < MainMenuBackdropHeight; y++)
        {
            float t = (float)y / (MainMenuBackdropHeight - 1);
            pixels[y] = Color.Lerp(bottom, top, t);
        }
        mainMenuBackdropTex.SetPixels(pixels);
        mainMenuBackdropTex.Apply();
        return mainMenuBackdropTex;
    }

    void OpenMainMenu()
    {
        showMainMenu = true;
        showCreator = false;
        showKingdomMenu = false;
        pendingBossLook = null;
        pausePage = PausePage.Main;
        tutorialPage = 0;
        Paused = true;
        if (Time.timeScale > 0f) savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        confirmingNewGame = false;
        HideWorldForMainMenu();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseMainMenuAndResume()
    {
        showMainMenu = false;
        showCreator = false;
        showKingdomMenu = false;
        pendingBossLook = null;
        showPause = false;
        pausePage = PausePage.Main;
        gamePlayed = true;
        Paused = false;
        RestoreWorldFromMainMenu();
        skipNextSimFrame = true;
        Time.timeScale = savedTimeScale > 0f ? savedTimeScale : 1f;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    bool HandleMainMenuInput(Keyboard keyboard)
    {
        if (showCreator)
        {
            HandleCreatorInput(keyboard);
            return true;
        }
        if (!showMainMenu) return false;
        if (keyboard.escapeKey.wasPressedThisFrame && pausePage != PausePage.Main)
        {
            if (pausePage == PausePage.ConfirmNewGame) NewGameAsAdventurer = NewGameAsStreamer = false;
            pausePage = PausePage.Main;
        }
        return true;
    }

    void DrawMainMenu()
    {
        if (!showMainMenu) return;

        float s = UiTheme.Scale;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), MainMenuBackdropTex());

        if (pausePage == PausePage.Tutorial || pausePage == PausePage.Options || pausePage == PausePage.ConfirmNewGame)
        {
            DrawMainMenuSubPage(s);
            DrawMainMenuVersionLabel(s);
            return;
        }

        float left = Mathf.Round(MainMenuLeftMargin * s);
        float top = Mathf.Round(MainMenuTopMargin * s);
        string accentHex = ColorUtility.ToHtmlStringRGB(UiTheme.AccentColor);
        int titlePx = Mathf.RoundToInt(MainMenuTitleSize * s);

        var titleContent = new GUIContent($"<size={titlePx}><b><color=#{accentHex}>Gremio de Aventureros</color></b></size>");
        float titleW = Mathf.Min(Screen.width - left - MainMenuEdgeMargin, Mathf.Ceil(UiTheme.WindowTitle.CalcSize(titleContent).x) + 12f);
        float titleH = Mathf.Ceil(UiTheme.WindowTitle.CalcHeight(titleContent, titleW)) + 4f;
        GUI.Label(new Rect(left, top, titleW, titleH), titleContent, UiTheme.WindowTitle);

        float subY = top + titleH + Mathf.Round(MainMenuSubtitleGap * s);
        var subContent = new GUIContent("Simulador de gremio isekai");
        float subH = Mathf.Ceil(UiTheme.WindowSmall.CalcSize(subContent).y) + 2f;
        GUI.Label(new Rect(left, subY, titleW, subH), subContent, UiTheme.WindowSmall);

        float colW = Mathf.Min(Mathf.Round(MainMenuColumnWidth * s), Screen.width - left - MainMenuEdgeMargin);
        float colH = Mathf.Min(Mathf.Round(MainMenuColumnHeight * s), Screen.height - subY - subH - MainMenuSubPad);
        float colY = Mathf.Max(subY + subH + Mathf.Round(MainMenuSubTopGap * s), (Screen.height - colH) * 0.5f + Mathf.Round(24f * s));
        var colArea = new Rect(left, colY, colW, colH);

        float btnH = Mathf.Round(MainMenuButtonHeight * s);
        float gap = Mathf.Round(MainMenuButtonGap * s);

        GUILayout.BeginArea(colArea);
        GUILayout.BeginVertical(UiTheme.Window, GUILayout.Width(colW));

        if (loadedFromSave)
        {
            if (GUILayout.Button("Continuar partida", UiTheme.Button, GUILayout.Height(btnH)))
                CloseMainMenuAndResume();
        }
        else
        {
            GUILayout.Button("Continuar partida", UiTheme.ButtonOff, GUILayout.Height(btnH));
        }

        GUILayout.Space(gap);
        if (GUILayout.Button("Nueva partida (Jefe)", UiTheme.Button, GUILayout.Height(btnH)))
            StartNewGameFromMenu(adventurer: false);

        GUILayout.Space(gap);
        if (GUILayout.Button("Nueva partida (Streamer)", UiTheme.Button, GUILayout.Height(btnH)))
            StartNewGameFromMenu(adventurer: false, streamer: true);

        GUILayout.Space(gap);
        if (GUILayout.Button("Nueva partida (Aventurero)", UiTheme.Button, GUILayout.Height(btnH)))
            StartNewGameFromMenu(adventurer: true);

        GUILayout.Space(gap);
        if (GUILayout.Button("Tutorial", UiTheme.Button, GUILayout.Height(btnH)))
        {
            tutorialPage = 0;
            pausePage = PausePage.Tutorial;
        }

        GUILayout.Space(gap);
        if (GUILayout.Button("Opciones", UiTheme.Button, GUILayout.Height(btnH)))
        {
            optionsScroll = Vector2.zero;
            pausePage = PausePage.Options;
        }

        GUILayout.Space(gap);
        GUILayout.BeginHorizontal();
        GUILayout.Button("Servidores", UiTheme.ButtonOff, GUILayout.Height(btnH), GUILayout.ExpandWidth(true));
        GUILayout.Space(gap);
        GUILayout.Label($"<color=#{accentHex}>Próximamente</color>", UiTheme.WindowSmall,
            GUILayout.Width(Mathf.Round(MainMenuSoonWidth * s)), GUILayout.Height(btnH));
        GUILayout.EndHorizontal();

        GUILayout.Space(gap);
        if (GUILayout.Button("Salir", UiTheme.Button, GUILayout.Height(btnH)))
            QuitGame();

        GUILayout.EndVertical();
        UiTheme.Corners(GUILayoutUtility.GetLastRect());
        GUILayout.EndArea();

        DrawMainMenuVersionLabel(s);
    }

    // The chosen role is read when the character is confirmed (BecomeAdventurer); the creator opens right away, after the overwrite warning if there is a save.
    void StartNewGameFromMenu(bool adventurer, bool streamer = false)
    {
        NewGameAsAdventurer = adventurer;
        NewGameAsStreamer = streamer;
        if (loadedFromSave) pausePage = PausePage.ConfirmNewGame;
        else OpenCreator(fromPause: false);
    }

    void DrawMainMenuSubPage(float s)
    {
        EnsurePauseStyles();
        float desiredHeight = pausePage switch
        {
            PausePage.Tutorial => PauseTutorialHeight * s,
            PausePage.Options => PauseOptionsHeight * s,
            _ => PauseConfirmHeight * s,
        };
        float desiredWidth = pausePage == PausePage.Options ? Mathf.Round(PauseOptionsWidth * s) : PauseWindowWidth;
        float width = Mathf.Min(desiredWidth, Screen.width - MainMenuSubPad);
        float height = Mathf.Min(desiredHeight, Screen.height - MainMenuSubPad);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUILayout.BeginArea(area);
        GUILayout.BeginVertical(UiTheme.Window, GUILayout.Width(width), GUILayout.Height(height));
        switch (pausePage)
        {
            case PausePage.Tutorial: DrawPauseTutorial(); break;
            case PausePage.Options: DrawPauseOptions(); break;
            case PausePage.ConfirmNewGame: DrawMainMenuConfirmNewGame(s); break;
        }
        GUILayout.EndVertical();
        UiTheme.Corners(GUILayoutUtility.GetLastRect());
        GUILayout.EndArea();
    }

    void DrawMainMenuConfirmNewGame(float s)
    {
        float btnH = Mathf.Round(PauseButtonHeight * s);
        float gap = Mathf.Round(MainMenuButtonGap * s);
        GUILayout.Label("Nueva partida", UiTheme.WindowTitle);
        GUILayout.Space(gap);
        GUILayout.Label("¿Empezar de cero? Se pierde la partida guardada.", UiTheme.WindowText);
        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton("Sí, empezar", UiTheme.Button, btnH))
        {
            pausePage = PausePage.Main;
            OpenCreator(fromPause: false);
        }
        GUILayout.Space(gap);
        if (UiTheme.FitButton("No", UiTheme.Button, btnH))
        {
            NewGameAsAdventurer = NewGameAsStreamer = false;
            pausePage = PausePage.Main;
        }
        GUILayout.EndHorizontal();
    }

    void DrawMainMenuVersionLabel(float s)
    {
        var content = new GUIContent("Pre-beta");
        Vector2 size = UiTheme.WindowSmall.CalcSize(content);
        float w = Mathf.Max(Mathf.Ceil(size.x) + 4f, Mathf.Round(MainMenuVersionWidth * s));
        float h = Mathf.Max(Mathf.Ceil(size.y) + 2f, Mathf.Round(MainMenuVersionHeight * s));
        float edge = Mathf.Round(MainMenuEdgeMargin * s);
        GUI.Label(new Rect(Screen.width - size.x - edge, Screen.height - h - edge * 0.5f, w, h), content, UiTheme.WindowSmall);
    }
}
