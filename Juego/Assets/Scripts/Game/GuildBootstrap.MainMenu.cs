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
    const int MainMenuRowCount = 9; // buttons in the column: keep in step with DrawMainMenu; the box height derives from it
    const float MainMenuColumnSlack = 8f;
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
        // Domain reload is off: a test's memory save, seed, chat or roll overrides must not leak into the next Play session.
        Repository = null;
        Seed = null;
        ChatSource = null;
        ResistCompanyOverride = ObeyDemandOverride = null;
    }

    bool showMainMenu;
    bool loadedFromSave;
    bool mainMenuHasSlots; // read when the menu opens: «Cargar partida» needs a filled slot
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
        pendingNewGameSlot = -1;
        mainMenuHasSlots = AnySaveSlotFilled();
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
            if (pausePage == PausePage.Slots && slotAction == SlotAction.NewGame) NewGameAsAdventurer = NewGameAsStreamer = false;
            pausePage = PausePage.Main;
        }
        return true;
    }

    void DrawMainMenu()
    {
        if (!showMainMenu) return;

        float s = UiTheme.Scale;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), MainMenuBackdropTex());

        if (pausePage == PausePage.Tutorial || pausePage == PausePage.Options || pausePage == PausePage.Slots)
        {
            DrawMainMenuSubPage(s);
            DrawMainMenuVersionLabel(s);
            return;
        }

        float left = Mathf.Round(MainMenuLeftMargin * s);
        float top = Mathf.Round(MainMenuTopMargin * s);
        string accentHex = ColorUtility.ToHtmlStringRGB(UiTheme.AccentColor);
        int titlePx = Mathf.RoundToInt(MainMenuTitleSize * s);

        var titleContent = new GUIContent($"<size={titlePx}><b><color=#{accentHex}>GuildMaster Respawn</color></b></size>");
        float titleW = Mathf.Min(Screen.width - left - MainMenuEdgeMargin, Mathf.Ceil(UiTheme.WindowTitle.CalcSize(titleContent).x) + 12f);
        float titleH = Mathf.Ceil(UiTheme.WindowTitle.CalcHeight(titleContent, titleW)) + 4f;
        GUI.Label(new Rect(left, top, titleW, titleH), titleContent, UiTheme.WindowTitle);

        float subY = top + titleH + Mathf.Round(MainMenuSubtitleGap * s);
        // the long light-novel-style subtitle under the big title (author, 2026-12-09)
        var subContent = new GUIContent(Loc.T(
            "Morí y reencarné en otro mundo como el líder de un gremio de aventureros",
            "I died and woke up in another world running an adventurers' guild"));
        var subSize = UiTheme.WindowSmall.CalcSize(subContent);
        float subW = Mathf.Min(Screen.width - left - MainMenuEdgeMargin, Mathf.Ceil(subSize.x) + 4f);
        float subH = Mathf.Ceil(UiTheme.WindowSmall.CalcHeight(subContent, subW)) + 2f;
        GUI.Label(new Rect(left, subY, subW, subH), subContent, UiTheme.WindowSmall);

        float colW = Mathf.Min(Mathf.Round(MainMenuColumnWidth * s), Screen.width - left - MainMenuEdgeMargin);
        float btnH = Mathf.Round(MainMenuButtonHeight * s);
        float gap = Mathf.Round(MainMenuButtonGap * s);
        float wantH = MainMenuRowCount * btnH + (MainMenuRowCount - 1) * gap + UiTheme.Window.padding.vertical + Mathf.Round(MainMenuColumnSlack * s);
        float colH = Mathf.Min(wantH, Screen.height - subY - subH - MainMenuSubPad);
        float colY = Mathf.Max(subY + subH + Mathf.Round(MainMenuSubTopGap * s), (Screen.height - colH) * 0.5f + Mathf.Round(24f * s));
        var colArea = new Rect(left, colY, colW, colH);

        GUILayout.BeginArea(colArea);
        GUILayout.BeginVertical(UiTheme.Window, GUILayout.Width(colW));

        if (loadedFromSave)
        {
            if (GUILayout.Button(Loc.T("Continuar partida", "Continue"), UiTheme.Button, GUILayout.Height(btnH)))
                CloseMainMenuAndResume();
        }
        else
        {
            GUILayout.Button(Loc.T("Continuar partida", "Continue"), UiTheme.ButtonOff, GUILayout.Height(btnH));
        }

        GUILayout.Space(gap);
        if (GUILayout.Button(Loc.T("Cargar partida", "Load game"), mainMenuHasSlots ? UiTheme.Button : UiTheme.ButtonOff, GUILayout.Height(btnH)) && mainMenuHasSlots)
            OpenSaveSlots(SlotAction.Load);

        GUILayout.Space(gap);
        if (GUILayout.Button(Loc.T("Nueva partida (Jefe)", "New game (GuildMaster)"), UiTheme.Button, GUILayout.Height(btnH)))
            StartNewGameFromMenu(adventurer: false);

        GUILayout.Space(gap);
        if (GUILayout.Button(Loc.T("Nueva partida (Streamer)", "New game (Streamer)"), UiTheme.Button, GUILayout.Height(btnH)))
            StartNewGameFromMenu(adventurer: false, streamer: true);

        GUILayout.Space(gap);
        if (GUILayout.Button(Loc.T("Nueva partida (Aventurero)", "New game (Adventurer)"), UiTheme.Button, GUILayout.Height(btnH)))
            StartNewGameFromMenu(adventurer: true);

        GUILayout.Space(gap);
        if (GUILayout.Button(Loc.T("Tutorial", "Guide"), UiTheme.Button, GUILayout.Height(btnH)))
        {
            tutorialPage = 0;
            pausePage = PausePage.Tutorial;
        }

        GUILayout.Space(gap);
        if (GUILayout.Button(Loc.T("Opciones", "Options"), UiTheme.Button, GUILayout.Height(btnH)))
        {
            optionsScroll = Vector2.zero;
            pausePage = PausePage.Options;
        }

        GUILayout.Space(gap);
        GUILayout.BeginHorizontal();
        GUILayout.Button(Loc.T("Servidores", "Servers"), UiTheme.ButtonOff, GUILayout.Height(btnH), GUILayout.ExpandWidth(true));
        GUILayout.Space(gap);
        GUILayout.Label($"<color=#{accentHex}>{Loc.T("Próximamente", "Coming soon")}</color>", UiTheme.WindowSmall,
            GUILayout.Width(Mathf.Round(MainMenuSoonWidth * s)), GUILayout.Height(btnH));
        GUILayout.EndHorizontal();

        GUILayout.Space(gap);
        if (GUILayout.Button(Loc.T("Salir", "Quit"), UiTheme.Button, GUILayout.Height(btnH)))
            QuitGame();

        GUILayout.EndVertical();
        UiTheme.Corners(GUILayoutUtility.GetLastRect());
        GUILayout.EndArea();

        DrawMainMenuVersionLabel(s);
    }

    // The chosen role is read when the character is confirmed (BecomeAdventurer); with a save anywhere the slot is picked first.
    void StartNewGameFromMenu(bool adventurer, bool streamer = false)
    {
        NewGameAsAdventurer = adventurer;
        NewGameAsStreamer = streamer;
        if (AnySaveSlotFilled()) OpenSaveSlots(SlotAction.NewGame);
        else OpenCreator(fromPause: false);
    }

    void DrawMainMenuSubPage(float s)
    {
        EnsurePauseStyles();
        float desiredHeight = pausePage switch
        {
            PausePage.Tutorial => PauseTutorialHeight * s,
            PausePage.Options => PauseOptionsHeight * s,
            _ => PauseSlotsHeight * s,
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
            case PausePage.Slots: DrawSaveSlots(); break;
        }
        GUILayout.EndVertical();
        UiTheme.Corners(GUILayoutUtility.GetLastRect());
        GUILayout.EndArea();
    }

    void DrawMainMenuVersionLabel(float s)
    {
        var content = new GUIContent(Loc.T("Alfa · Máx. nv. 20 / Rara", "Alpha · Max Lv. 20 / Rare"));
        Vector2 size = UiTheme.WindowSmall.CalcSize(content);
        float w = Mathf.Max(Mathf.Ceil(size.x) + 4f, Mathf.Round(MainMenuVersionWidth * s));
        float h = Mathf.Max(Mathf.Ceil(size.y) + 2f, Mathf.Round(MainMenuVersionHeight * s));
        float edge = Mathf.Round(MainMenuEdgeMargin * s);
        GUI.Label(new Rect(Screen.width - size.x - edge, Screen.height - h - edge * 0.5f, w, h), content, UiTheme.WindowSmall);
    }
}
