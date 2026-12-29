using System.Globalization;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Guild pause menu opened on Esc: freezes simulation time, frees the cursor, and hosts controls, tutorial, options, new game and quit.
public partial class GuildBootstrap
{
    const float PauseWindowWidth = 500f;
    const float PauseOptionsWidth = 760f;
    const float PauseMainRow = 48f, PauseMainWidth = 420f, PauseMainHeight = 76f + 8f * PauseMainRow;
    const float PauseControlsHeight = 540f;
    const float PauseTutorialHeight = 320f;
    const float PauseOptionsHeight = 620f;
    const float PauseButtonHeight = 34f;
    const float OptionsTabHeight = 34f;
    const float OptionsOptionButtonHeight = 28f;
    const float OptionsStepButtonWidth = 38f;
    const float OptionsControlColumnWidth = 340f;
    const float OptionsValueLabelWidth = 64f;
    const int PauseGuiDepth = -100; // above regular HUD (0) and below LoadingScreen (-1000)
    const int TwitchChannelFieldMaxLength = 80;

    enum PausePage { Main, Controls, Tutorial, Options, Slots }
    enum OptionsTab { Display, Graphics, Audio, Other, Stream }

    static readonly (OptionsTab Tab, string Es, string En)[] OptionsTabs =
    {
        (OptionsTab.Display, "Pantalla", "Display"),
        (OptionsTab.Graphics, "Gráficos", "Graphics"),
        (OptionsTab.Audio, "Sonido", "Audio"),
        (OptionsTab.Other, "Otros", "Other"),
        (OptionsTab.Stream, "Stream", "Stream"),
    };

    static readonly (GameLanguage Lang, string Label)[] LanguageOptions =
    {
        (GameLanguage.Spanish, "Español"),
        (GameLanguage.English, "English"),
    };

    static readonly (UiStyle Style, string Es, string En)[] StyleOptions =
    {
        (UiStyle.Isekai, "Sistema", "System"),
        (UiStyle.Parchment, "Pergamino", "Parchment"),
        (UiStyle.Stone, "Piedra", "Stone"),
        (UiStyle.Ledger, "Libro de cuentas", "Ledger"),
    };

    static readonly (float Scale, string Es, string En)[] UiScaleOptions =
    {
        (GameSettings.UiScaleNormal, "Normal", "Normal"),
        (GameSettings.UiScaleLarge, "Grande", "Large"),
        (GameSettings.UiScaleExtraLarge, "Muy grande", "Extra large"),
    };

    static readonly (FullScreenMode Mode, string Es, string En)[] DisplayModeOptions =
    {
        (FullScreenMode.ExclusiveFullScreen, "Pantalla completa", "Fullscreen"),
        (FullScreenMode.FullScreenWindow, "Sin bordes", "Borderless"),
        (FullScreenMode.Windowed, "Ventana", "Windowed"),
    };

    static readonly (GraphicsLevel Level, string Es, string En)[] GraphicsLevelOptions =
    {
        (GraphicsLevel.Low, "Bajo", "Low"),
        (GraphicsLevel.Medium, "Medio", "Medium"),
        (GraphicsLevel.High, "Alto", "High"),
    };

    static readonly (SkinQuality Quality, string Es, string En)[] SkinOptions =
    {
        (SkinQuality.Simple, "Simple", "Simple"),
        (SkinQuality.Smooth, "Suave", "Smooth"),
        (SkinQuality.Detailed, "Detallada", "Detailed"),
    };

    static readonly (BodyJiggle.Level Level, string Es, string En)[] BodyPhysicsOptions =
    {
        (BodyJiggle.Level.Off, "Apagada", "Off"),
        (BodyJiggle.Level.Subtle, "Sutil", "Subtle"),
        (BodyJiggle.Level.Anime, "Anime", "Anime"),
    };

    static readonly (SunShadowQuality Quality, string Es, string En)[] SunShadowOptions =
    {
        (SunShadowQuality.Off, "No", "Off"),
        (SunShadowQuality.Low, "Baja", "Low"),
        (SunShadowQuality.Medium, "Media", "Med"),
        (SunShadowQuality.High, "Alta", "High"),
    };

    static readonly (PointLightShadowMode Mode, string Es, string En)[] PointLightShadowOptions =
    {
        (PointLightShadowMode.Off, "No", "Off"),
        (PointLightShadowMode.Nearest4, "4 cercanas", "Nearest 4"),
        (PointLightShadowMode.AllNear, "Todas", "All near"),
    };

    static readonly (SsaoQuality Quality, string Es, string En)[] SsaoOptions =
    {
        (SsaoQuality.Off, "No", "Off"),
        (SsaoQuality.Low, "Bajo", "Low"),
        (SsaoQuality.High, "Alto", "High"),
    };

    static readonly (int Samples, string Es, string En)[] MsaaOptions =
    {
        (GameSettings.MsaaOff, "No", "Off"),
        (GameSettings.Msaa2x, "2x", "2x"),
        (GameSettings.Msaa4x, "4x", "4x"),
    };

    static readonly (int Level, string Es, string En)[] AnisoOptions =
    {
        (GameSettings.AnisoOff, "No", "Off"),
        (GameSettings.Aniso4x, "4x", "4x"),
        (GameSettings.Aniso8x, "8x", "8x"),
        (GameSettings.Aniso16x, "16x", "16x"),
    };

    static readonly (TextureQuality Quality, string Es, string En)[] TextureOptions =
    {
        (TextureQuality.Low, "Baja", "Low"),
        (TextureQuality.Medium, "Media", "Medium"),
        (TextureQuality.High, "Alta (2K)", "High (2K)"),
    };

    static readonly (VegetationQuality Quality, string Es, string En)[] VegetationOptions =
    {
        (VegetationQuality.Low, "Baja", "Low"),
        (VegetationQuality.Medium, "Media", "Medium"),
        (VegetationQuality.High, "Alta", "High"),
    };

    static readonly (ScreenAntialiasing Mode, string Es, string En)[] ScreenAaOptions =
    {
        (ScreenAntialiasing.None, "No", "Off"),
        (ScreenAntialiasing.Fxaa, "FXAA", "FXAA"),
        (ScreenAntialiasing.Smaa, "SMAA", "SMAA"),
        (ScreenAntialiasing.Taa, "TAA", "TAA"),
    };

    static readonly (float Metres, string Es, string En)[] FigureDistanceOptions =
    {
        (GameSettings.FigureDistanceLow, "40 m", "40 m"),
        (GameSettings.FigureDistanceMedium, "80 m", "80 m"),
        (GameSettings.FigureDistanceHigh, "120 m", "120 m"),
    };

    struct ControlGroup
    {
        public string Title;
        public string[] Entries;
    }

    static readonly ControlGroup[] ControlGroupsEs =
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
                "Z: caminar despacio (otra vez: normal)",
                "V: primera o tercera persona",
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
                "F1: guía de paneles (F3 a F11) · G: registro (1–6 o ←→: pestañas · Esc: cerrar)",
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
                "T: hablar con el aventurero que miras · R: invitarlo al grupo · F: darle la mano",
                "Y: gestos",
                "E: continuar el resumen de vuelta",
                "Enter: elegir destino en el mapa o confirmar en paneles",
                "E: mantener para minar o talar, con el pico o el hacha en la mochila",
                "Clic: al minar o talar, en lo dorado, para avanzar más",
                "F2: chat simulado (Enter: enviar)",
                "En pelea: estrella dorada, alza la guardia (parry); roja, esquiva; blanca, bloquea",
                "K: ir a la arena de combate",
                "Esc: pausa (o cerrar panel / salir de construir)",
            },
        },
    };

    static readonly ControlGroup[] ControlGroupsEn =
    {
        new ControlGroup
        {
            Title = "Movement",
            Entries = new[]
            {
                "WASD: walk",
                "Mouse: look around",
                "Left Shift: sprint",
                "U: draw or sheathe weapon",
                "Z: walk slowly (again: normal)",
                "V: first or third person",
            },
        },
        new ControlGroup
        {
            Title = "Front Desk",
            Entries = new[]
            {
                "E: inspect party request (at the counter)",
                "Q: turn away party (at the counter)",
                "C: sell resources to the Crown (at the counter)",
                "H: change receptionist policy",
                "J: hire or dismiss receptionist",
            },
        },
        new ControlGroup
        {
            Title = "Panels",
            Entries = new[]
            {
                "L: latest field reports",
                "M: wall of deeds",
                "I: town overview",
                "Tab: inventory",
                "F1: panel guide (F3 to F11) · G: guild log (1–6 or ←→: tabs · Esc: close)",
                "O: head out in person (↑↓: choose · Space/Enter: toggle or confirm · Del/Backspace: cancel queued outing · Esc: close)",
            },
        },
        new ControlGroup
        {
            Title = "Building",
            Entries = new[]
            {
                "B: toggle build mode",
                "Z / X: previous / next tab (Functional, Indoors, Outdoors)",
                "1–4: pick building",
                "Mouse wheel: scroll active tab",
                "Alt: free cursor to click tabs or rows",
                "M: move pointed piece (click to place, Esc or M to cancel)",
                "Delete: remove pointed piece",
                "F: cycle piece variant or house style",
                "R: rotate 90°",
                "Left click: place or drop piece",
            },
        },
        new ControlGroup
        {
            Title = "Other",
            Entries = new[]
            {
                "E: interact with target (gate, counter, storeroom, GuildMaster chair, shop, door, well, campfire, adventurer)",
                "T: talk to the adventurer you look at · R: invite them to the group · F: shake hands",
                "Y: gestures",
                "E: continue debrief",
                "Enter: confirm destination or dialog",
                "F2: simulated chat (Enter: send)",
                "E: hold to mine or chop, with the pickaxe or the axe in your pack",
                "Click: while mining or chopping, on the golden mark, to get further",
                "In a fight: golden star, raise your guard (parry); red, dodge; white, block",
                "K: enter combat arena",
                "Esc: pause (or close panel / exit build mode)",
            },
        },
    };

    static readonly (string EsTitle, string EsBody, string EnTitle, string EnBody)[] TutorialPages =
    {
        (
            "La recepción",
            "Los aventureros toman solos los encargos de uno. Para una mazmorra arman un grupo junto al mostrador y te piden permiso: acércate al mostrador y aprieta E para leer la nota y aprobar o rechazar.",
            "The Front Desk",
            "Adventurers pick up solo errands on their own. For dungeons they form a party at your counter and ask for clearance: walk up and press E to review the slip and approve or decline."
        ),
        (
            "El portón y la tala",
            "El portón al final de la calle ya empieza abierto: elige una mazmorra o encargo con O (o en el tablón de contratos) con hasta tres compañeros y cruza el umbral caminando para partir (E abre o cierra sus hojas). Los árboles del pueblo no se talan: compra el hacha en el mostrador (si no hay, el Jefe la encarga en su oficina, en Compras), llévala en la mochila y mantén E frente a los árboles de los encargos de bosque.",
            "The Gate & Woodcutting",
            "The gate at the end of the road starts open: pick a dungeon or errand with O (or at the contract board) with up to three companions and walk through the threshold to depart (E opens or closes the gate doors). Town trees cannot be chopped: buy an axe at the counter (if there is none, the Guildmaster orders it in the office, under Purchases), keep it in your backpack, and hold E at trees during forest errands."
        ),
        (
            "El pueblo",
            "Los aventureros cobran, comen, compran parcelas y levantan casas y tiendas. Con I ves el poblado; el uso y el precio de las parcelas se fijan en tu oficina.",
            "The Growing Town",
            "Adventurers earn coin, eat, buy empty plots, and build homes and workshops. Press I to inspect the town; plot zoning and land prices are managed from your office desk."
        ),
        (
            "Los oficios",
            "Compra el libro de un oficio en el mostrador y léelo para aprenderlo; si no hay, el Jefe lo encarga en su oficina, en Compras. La forja, la cocina, la alquimia y la mesa de sastre tienen su minijuego: hecho a mano, lo bien que trabajes decide el resultado. Al subir de nivel hay más margen. Al coser, la prenda va a tu ropero y puedes guardar su diseño.",
            "Trades",
            "Buy a trade's book at the counter and read it to learn it; if there is none, the Guildmaster orders it in the office, under Purchases. The forge, the kitchen, alchemy and the tailor's table each have their own game: made by hand, how well you work decides the result. Levels give you more margin. What you sew goes to your wardrobe, and you can keep its design."
        ),
        (
            "Las hordas",
            "Las mazmorras que nadie despeja se acumulan y terminan mandando una horda al pueblo. Mejora la muralla en tu oficina, pestaña Pueblo. Cuando llegue, defiende el portón tú mismo desde F3 o deja que lo hagan tus aventureros.",
            "Hordes",
            "Dungeons nobody clears pile up and end up sending a horde to the town. Upgrade the wall in your office, Town tab. When it comes, defend the gate yourself from F3 or leave it to your adventurers."
        ),
    };

    static bool paused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetPauseStatics() => paused = false;

    /// <summary>
    /// True while the guild pause menu is open (exposed for PlayMode tests).
    /// </summary>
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
    OptionsTab optionsTab;
    int tutorialPage;
    float savedTimeScale = 1f;
    Vector2 controlsScroll;
    Vector2 optionsScroll;
    string twitchChannelInput;
    bool twitchChannelInputLoaded;
    bool chatPlatformKick; // options selector: Kick (true) or Twitch (false)

    static Texture2D pauseBoxTex;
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
        if (showAdventurerCard) { showAdventurerCard = false; return true; }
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

        DrawPauseWindow();
    }

    string PauseTitle => pausePage switch
    {
        PausePage.Controls => Loc.T("Controles", "Controls"),
        PausePage.Tutorial => Loc.T("Tutorial", "Guide"),
        PausePage.Options => Loc.T("Opciones", "Options"),
        PausePage.Slots => slotAction switch
        {
            SlotAction.Save => Loc.T("Guardar partida", "Save game"),
            SlotAction.Load => Loc.T("Cargar partida", "Load game"),
            _ => Loc.T("Partida nueva", "New game"),
        },
        _ => Loc.T("Pausa", "Pause"),
    };

    // The pause's window, and the main menu's when it shows one of these pages.
    void DrawPauseWindow()
    {
        float height = pausePage switch
        {
            PausePage.Controls => PauseControlsHeight,
            PausePage.Tutorial => PauseTutorialHeight,
            PausePage.Options => PauseOptionsHeight,
            PausePage.Slots => PauseSlotsHeight,
            _ => BossTutorialActive ? PauseMainHeight + PauseMainRow : PauseMainHeight,
        };
        var r = HudKit.BeginMenu(pausePage switch { PausePage.Options => PauseOptionsWidth, PausePage.Main => PauseMainWidth, _ => PauseWindowWidth }, height, PauseTitle, out bool close, dim: 0.6f, back: pausePage != PausePage.Main);
        var page = new Rect(r.x + P(26f), r.y + P(56f), r.width - P(52f), r.height - P(76f));
        if (pausePage == PausePage.Main) DrawPauseMain(page);
        else
        {
            GUILayout.BeginArea(page);
            switch (pausePage)
            {
                case PausePage.Controls: DrawPauseControls(page.width + UiTheme.Window.padding.horizontal); break;
                case PausePage.Tutorial: DrawPauseTutorial(); break;
                case PausePage.Options: DrawPauseOptions(); break;
                case PausePage.Slots: DrawSaveSlots(); break;
            }
            GUILayout.EndArea();
        }
        HudKit.EndMenu();
        if (!close) return;
        if (pausePage != PausePage.Main) pausePage = PausePage.Main;
        else ClosePauseMenu();
    }

    void DrawPauseMain(Rect page)
    {
        float y = page.y;
        bool Row(string text, HudKit.Look look = HudKit.Look.Blue)
        {
            bool click = HudKit.Button(new Rect(page.x + P(6f), y, page.width - P(12f), P(PauseMainRow - 9f)), text, look, size: 16f);
            y += P(PauseMainRow);
            return click;
        }
        if (Row(Loc.T("Continuar", "Resume"), HudKit.Look.Gold)) ClosePauseMenu();
        if (Row(Loc.T("Controles", "Controls"))) { controlsScroll = Vector2.zero; pausePage = PausePage.Controls; }
        if (Row(Loc.T("Tutorial", "Tutorial"))) { tutorialPage = 0; pausePage = PausePage.Tutorial; }
        if (BossTutorialActive && Row(Loc.T("Saltar tutorial", "Skip tutorial"))) OpenTutorialSkipConfirmFromPause();
        if (Row(Loc.T("Opciones", "Options"))) { optionsScroll = Vector2.zero; pausePage = PausePage.Options; }
        if (Row(Loc.T("Guardar partida", "Save game"))) OpenSaveSlots(SlotAction.Save);
        if (Row(Loc.T("Cargar partida", "Load game"))) OpenSaveSlots(SlotAction.Load);
        if (Row(Loc.T("Partida nueva", "New game"))) OpenSaveSlots(SlotAction.NewGame);
        if (Row(Loc.T("Salir", "Quit"), HudKit.Look.Dark)) QuitGame();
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

        controlsScroll = GUILayout.BeginScrollView(controlsScroll, GUILayout.ExpandHeight(true));
        var groups = Loc.IsEnglish ? ControlGroupsEn : ControlGroupsEs;
        foreach (var group in groups)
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
        if (GUILayout.Button(Loc.T("Volver", "Back"), UiTheme.Button, GUILayout.Height(btnH))) pausePage = PausePage.Main;
    }

    void DrawPauseTutorial()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(PauseButtonHeight * s);
        string accentHex = ColorUtility.ToHtmlStringRGB(UiTheme.AccentColor);
        var page = TutorialPages[tutorialPage];

        string title = Loc.T(page.EsTitle, page.EnTitle);
        string body = Loc.T(page.EsBody, page.EnBody);
        GUILayout.Label($"<color=#{accentHex}><b>{tutorialPage + 1}/{TutorialPages.Length} · {title}</b></color>", UiTheme.WindowText);
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label(body, UiTheme.WindowText);
        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        bool canPrev = tutorialPage > 0;
        GUI.enabled = canPrev;
        if (UiTheme.FitButton(Loc.T("Anterior", "Previous"), canPrev ? UiTheme.Button : UiTheme.ButtonOff, btnH)) tutorialPage--;
        bool canNext = tutorialPage < TutorialPages.Length - 1;
        GUI.enabled = canNext;
        if (UiTheme.FitButton(Loc.T("Siguiente", "Next"), canNext ? UiTheme.Button : UiTheme.ButtonOff, btnH)) tutorialPage++;
        GUI.enabled = true;
        if (UiTheme.FitButton(Loc.T("Volver", "Back"), UiTheme.Button, btnH)) pausePage = PausePage.Main;
        GUILayout.EndHorizontal();
    }

    void DrawPauseOptions()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(PauseButtonHeight * s);
        float tabH = Mathf.Round(OptionsTabHeight * s);
        float optH = Mathf.Round(OptionsOptionButtonHeight * s);
        float stepW = Mathf.Round(OptionsStepButtonWidth * s);
        float ctrlW = Mathf.Round(OptionsControlColumnWidth * s);
        float valW = Mathf.Round(OptionsValueLabelWidth * s);
        float sectionGap = Mathf.Round(12f * s);
        float rowGap = Mathf.Round(8f * s);
        float tightGap = Mathf.Round(4f * s);
        string accentHex = ColorUtility.ToHtmlStringRGB(UiTheme.AccentColor);


        // Top horizontal category bar
        GUILayout.BeginHorizontal();
        foreach (var tab in OptionsTabs)
        {
            bool active = tab.Tab == optionsTab;
            string tabName = Loc.T(tab.Es, tab.En);
            string label = active ? $"<color=#{accentHex}><b>{tabName}</b></color>" : tabName;
            if (UiTheme.FitButton(label, active ? UiTheme.Button : UiTheme.ButtonOff, tabH))
            {
                optionsTab = tab.Tab;
                optionsScroll = Vector2.zero;
            }
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(rowGap);

        optionsScroll = GUILayout.BeginScrollView(optionsScroll, GUILayout.ExpandHeight(true));

        switch (optionsTab)
        {
            case OptionsTab.Display:
                DrawOptionsDisplayTab(accentHex, optH, stepW, ctrlW, valW, rowGap, sectionGap, tightGap);
                break;
            case OptionsTab.Graphics:
                DrawOptionsGraphicsTab(accentHex, optH, ctrlW, valW, rowGap, sectionGap, tightGap);
                break;
            case OptionsTab.Audio:
                DrawOptionsAudioTab(ctrlW, valW, rowGap, sectionGap, tightGap);
                break;
            case OptionsTab.Other:
                DrawOptionsOtherTab(accentHex, optH, ctrlW, valW, rowGap, sectionGap, tightGap);
                break;
            case OptionsTab.Stream:
                DrawOptionsStreamTab(accentHex, btnH, optH, ctrlW, rowGap, sectionGap, tightGap);
                break;
        }

        GUILayout.EndScrollView();

        GUILayout.Space(Mathf.Round(8f * s));
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton(Loc.T("Volver", "Back"), UiTheme.Button, Mathf.Round(140f * s), btnH))
            pausePage = PausePage.Main;
        GUILayout.EndHorizontal();
    }

    void DrawOptionsDisplayTab(string accentHex, float optH, float stepW, float ctrlW, float valW, float rowGap, float sectionGap, float tightGap)
    {
        DrawOptionsSectionHeading(Loc.T("Ventana y resolución", "Window & resolution"), accentHex);
        GUILayout.Space(tightGap);

        DrawOptionsPillRow(
            Loc.T("Modo de pantalla", "Display mode"),
            null,
            GameSettings.DisplayMode,
            DisplayModeOptions,
            mode => GameSettings.DisplayMode = mode,
            accentHex, optH, ctrlW);

        var resolutions = GameSettings.GetAvailableResolutions();
        var currentRes = GameSettings.CurrentResolution;
        int resIndex = resolutions.FindIndex(r => r.Equals(currentRes));
        if (resIndex < 0 && resolutions.Count > 0) resIndex = 0;
        bool canStepRes = resolutions.Count > 1;
        string resText = resolutions.Count > 0
            ? $"{resolutions[resIndex]} ({resIndex + 1}/{resolutions.Count})"
            : $"{Screen.width} × {Screen.height}";
        DrawOptionsRow(
            Loc.T("Resolución", "Resolution"),
            canStepRes ? null : Loc.T("Solo hay una resolución disponible en esta pantalla", "Only one resolution reported for this display"),
            ctrlW, rowGap,
            () =>
            {
                GUI.enabled = canStepRes;
                if (UiTheme.FitButton("<", canStepRes ? UiTheme.Button : UiTheme.ButtonOff, stepW, optH))
                    GameSettings.SetResolution(resolutions[(resIndex + 1) % resolutions.Count].Width, resolutions[(resIndex + 1) % resolutions.Count].Height);
                GUI.enabled = true;
                GUILayout.Label(resText, UiTheme.WindowText, GUILayout.Height(optH), GUILayout.ExpandWidth(true));
                GUI.enabled = canStepRes;
                if (UiTheme.FitButton(">", canStepRes ? UiTheme.Button : UiTheme.ButtonOff, stepW, optH))
                {
                    int prev = (resIndex - 1 + resolutions.Count) % resolutions.Count;
                    GameSettings.SetResolution(resolutions[prev].Width, resolutions[prev].Height);
                }
                GUI.enabled = true;
            });

        GUILayout.Space(sectionGap);
        DrawOptionsSectionHeading(Loc.T("Sincronización y cámara", "Sync & camera"), accentHex);
        GUILayout.Space(tightGap);

        DrawOptionsToggleRow(
            Loc.T("Sincronización vertical (VSync)", "Vertical sync (VSync)"),
            null,
            GameSettings.VSync,
            Loc.T("Activada", "On"),
            Loc.T("Desactivada", "Off"),
            accentHex, optH, ctrlW, rowGap,
            value => GameSettings.VSync = value);

        int currentFps = GameSettings.FpsLimit;
        DrawOptionsRow(
            Loc.T("Límite de FPS", "Frame rate cap"),
            GameSettings.VSync ? Loc.T("Solo aplica con VSync desactivada", "Only applies when VSync is off") : null,
            ctrlW, rowGap,
            () =>
            {
                foreach (int fps in GameSettings.FpsLimits)
                {
                    string text = fps == 0 ? Loc.T("Libre", "Uncapped") : fps.ToString(CultureInfo.InvariantCulture);
                    string label = fps == currentFps ? $"<color=#{accentHex}>{text}</color>" : text;
                    if (UiTheme.FitButton(label, UiTheme.Button, optH))
                        GameSettings.FpsLimit = fps;
                }
            });

        float fov = GameSettings.FieldOfView;
        DrawOptionsSliderRow(
            Loc.T("Campo de visión (FOV)", "Field of view (FOV)"),
            null,
            $"{Mathf.RoundToInt(fov)}°",
            fov, GameSettings.MinFov, GameSettings.MaxFov,
            ctrlW, valW, rowGap,
            next =>
            {
                float rounded = Mathf.Round(next);
                if (!Mathf.Approximately(rounded, fov)) GameSettings.FieldOfView = rounded;
            });

        float brightness = GameSettings.Brightness;
        DrawOptionsSliderRow(
            Loc.T("Brillo", "Brightness"),
            null,
            $"{(brightness >= 0f ? "+" : "")}{brightness:0.0}",
            brightness, GameSettings.MinBrightness, GameSettings.MaxBrightness,
            ctrlW, valW, rowGap,
            next =>
            {
                if (Mathf.Abs(next - brightness) >= GameSettings.BrightnessStep * 0.5f) GameSettings.Brightness = next;
            });

        float renderScale = GameSettings.RenderScale;
        DrawOptionsSliderRow(
            Loc.T("Escala de renderizado", "Render scale"),
            renderScale < 1f ? Loc.T("Reescalado STP activo", "STP upscaling active") : null,
            $"{Mathf.RoundToInt(renderScale * 100f)}%",
            renderScale, GameSettings.MinRenderScale, GameSettings.MaxRenderScale,
            ctrlW, valW, rowGap,
            next =>
            {
                if (Mathf.Abs(next - renderScale) >= GameSettings.RenderScaleStep * 0.5f) GameSettings.RenderScale = next;
            });
    }

    void DrawOptionsGraphicsTab(string accentHex, float optH, float ctrlW, float valW, float rowGap, float sectionGap, float tightGap)
    {
        DrawOptionsSectionHeading(Loc.T("Calidad general", "Overall preset"), accentHex);
        GUILayout.Space(tightGap);

        GraphicsLevel currentLevel = GameSettings.GraphicsLevel;
        bool isCustom = currentLevel == GraphicsLevel.Custom;
        DrawOptionsRow(
            Loc.T("Perfil gráfico", "Graphics preset"),
            Loc.T("«Personalizado» se marca al ajustar un detalle debajo", "Switches to Custom automatically when you tweak details below"),
            ctrlW, rowGap,
            () =>
            {
                foreach (var option in GraphicsLevelOptions)
                {
                    string text = Loc.T(option.Es, option.En);
                    string label = option.Level == currentLevel ? $"<color=#{accentHex}>{text}</color>" : text;
                    if (UiTheme.FitButton(label, UiTheme.Button, optH))
                        GameSettings.ApplyPreset(option.Level);
                }
                string customText = Loc.T("Personalizado", "Custom");
                string customLabel = isCustom ? $"<color=#{accentHex}>{customText}</color>" : customText;
                GUI.enabled = false;
                UiTheme.FitButton(customLabel, isCustom ? UiTheme.Button : UiTheme.ButtonOff, optH);
                GUI.enabled = true;
            });

        GUILayout.Space(sectionGap);
        DrawOptionsSectionHeading(Loc.T("Iluminación y sombras", "Lighting & shadows"), accentHex);
        GUILayout.Space(tightGap);

        DrawOptionsPillRow(Loc.T("Sombras del sol", "Sun shadows"), null, GameSettings.SunShadow, SunShadowOptions, v => GameSettings.SunShadow = v, accentHex, optH, ctrlW);

        float shadowDist = GameSettings.ShadowDistance;
        DrawOptionsSliderRow(
            Loc.T("Distancia de sombras", "Shadow distance"),
            null,
            $"{Mathf.RoundToInt(shadowDist)} m",
            shadowDist, GameSettings.MinShadowDistance, GameSettings.MaxShadowDistance,
            ctrlW, valW, rowGap,
            next =>
            {
                float snapped = Mathf.Round(next / GameSettings.ShadowDistanceStep) * GameSettings.ShadowDistanceStep;
                if (!Mathf.Approximately(snapped, shadowDist)) GameSettings.ShadowDistance = snapped;
            });

        DrawOptionsToggleRow(Loc.T("Sombras suaves", "Soft shadows"), null, GameSettings.SoftShadows, Loc.T("Sí", "On"), Loc.T("No", "Off"), accentHex, optH, ctrlW, rowGap, v => GameSettings.SoftShadows = v);
        DrawOptionsPillRow(Loc.T("Sombras de faroles", "Point-light shadows"), null, GameSettings.PointLightShadows, PointLightShadowOptions, v => GameSettings.PointLightShadows = v, accentHex, optH, ctrlW);

        GUILayout.Space(sectionGap);
        DrawOptionsSectionHeading(Loc.T("Postproceso y nitidez", "Post-processing & clarity"), accentHex);
        GUILayout.Space(tightGap);

        DrawOptionsPillRow(Loc.T("Oclusión ambiental (SSAO)", "Ambient occlusion (SSAO)"), null, GameSettings.Ssao, SsaoOptions, v => GameSettings.Ssao = v, accentHex, optH, ctrlW);
        DrawOptionsPillRow(Loc.T("Antialiasing (MSAA)", "MSAA"), null, GameSettings.MsaaSamples, MsaaOptions, v => GameSettings.MsaaSamples = v, accentHex, optH, ctrlW);
        DrawOptionsPillRow(Loc.T("Suavizado de pantalla", "Screen AA"), Loc.T("TAA desactiva el MSAA", "TAA disables MSAA"), GameSettings.ScreenAa, ScreenAaOptions, v => GameSettings.ScreenAa = v, accentHex, optH, ctrlW);
        DrawOptionsPillRow(Loc.T("Filtrado anisotrópico", "Anisotropic filtering"), null, GameSettings.Anisotropic, AnisoOptions, v => GameSettings.Anisotropic = v, accentHex, optH, ctrlW);
        DrawOptionsPillRow(Loc.T("Calidad de texturas", "Texture quality"), null, GameSettings.Textures, TextureOptions, v => GameSettings.Textures = v, accentHex, optH, ctrlW);
        DrawOptionsToggleRow("Bloom", null, GameSettings.Bloom, Loc.T("Sí", "On"), Loc.T("No", "Off"), accentHex, optH, ctrlW, rowGap, v => GameSettings.Bloom = v);
        DrawOptionsToggleRow(Loc.T("Haces de luz volumétricos", "Volumetric light shafts"), null, GameSettings.VolumetricLightShafts, Loc.T("Sí", "On"), Loc.T("No", "Off"), accentHex, optH, ctrlW, rowGap, v => GameSettings.VolumetricLightShafts = v);
        DrawOptionsToggleRow(Loc.T("Viñeta y corrección de color", "Vignette & colour grading"), null, GameSettings.VignetteAndColorGrading, Loc.T("Sí", "On"), Loc.T("No", "Off"), accentHex, optH, ctrlW, rowGap, v => GameSettings.VignetteAndColorGrading = v);
        DrawOptionsToggleRow(Loc.T("Desenfoque de movimiento", "Motion blur"), null, GameSettings.MotionBlur, Loc.T("Sí", "On"), Loc.T("No", "Off"), accentHex, optH, ctrlW, rowGap, v => GameSettings.MotionBlur = v);
        DrawOptionsToggleRow(Loc.T("Profundidad de campo", "Counter depth of field"), null, GameSettings.DepthOfField, Loc.T("Sí", "On"), Loc.T("No", "Off"), accentHex, optH, ctrlW, rowGap, v => GameSettings.DepthOfField = v);
        DrawOptionsToggleRow(Loc.T("Grano de película", "Film grain"), null, GameSettings.FilmGrain, Loc.T("Sí", "On"), Loc.T("No", "Off"), accentHex, optH, ctrlW, rowGap, v => GameSettings.FilmGrain = v);
        DrawOptionsToggleRow(Loc.T("Aberración cromática", "Chromatic aberration"), null, GameSettings.ChromaticAberration, Loc.T("Sí", "On"), Loc.T("No", "Off"), accentHex, optH, ctrlW, rowGap, v => GameSettings.ChromaticAberration = v);

        GUILayout.Space(sectionGap);
        DrawOptionsSectionHeading(Loc.T("Personajes y mundo", "Characters & world"), accentHex);
        GUILayout.Space(tightGap);

        DrawOptionsPillRow(Loc.T("Vegetación", "Foliage density"), Loc.T("Aplica al recargar la zona", "Applies on next zone load"), GameSettings.Vegetation, VegetationOptions, v => GameSettings.Vegetation = v, accentHex, optH, ctrlW);
        DrawOptionsPillRow(Loc.T("Distancia de personajes", "Character draw distance"), null, GameSettings.FigureDistance, FigureDistanceOptions, v => GameSettings.FigureDistance = v, accentHex, optH, ctrlW);

        float hairDist = GameSettings.HairPhysicsDistance;
        DrawOptionsSliderRow(
            Loc.T("Física del pelo", "Hair physics range"),
            null,
            hairDist <= 0f ? Loc.T("No", "Off") : $"{Mathf.RoundToInt(hairDist)} m",
            hairDist, GameSettings.MinHairDistance, GameSettings.MaxHairDistance,
            ctrlW, valW, rowGap,
            next =>
            {
                float rounded = Mathf.Round(next);
                if (!Mathf.Approximately(rounded, hairDist)) GameSettings.HairPhysicsDistance = rounded;
            });

        DrawOptionsToggleRow(Loc.T("Tela en armaduras", "Armour cloth physics"), null, GameSettings.ArmourCloth, Loc.T("Sí", "On"), Loc.T("No", "Off"), accentHex, optH, ctrlW, rowGap, v => GameSettings.ArmourCloth = v);
        DrawOptionsToggleRow(Loc.T("Brillo del pelo", "Hair shine"), null, GameSettings.HairShine, Loc.T("Sí", "On"), Loc.T("No", "Off"), accentHex, optH, ctrlW, rowGap, v => GameSettings.HairShine = v);
        DrawOptionsPillRow(Loc.T("Piel y luces", "Skin & lighting"), Loc.T("Simple desactiva luces de antorcha", "Simple disables dynamic torch lights"), GameSettings.Skin, SkinOptions, v => GameSettings.Skin = v, accentHex, optH, ctrlW);
        DrawOptionsPillRow(Loc.T("Física del cuerpo", "Body physics"), null, GameSettings.BodyPhysics, BodyPhysicsOptions, v => GameSettings.BodyPhysics = v, accentHex, optH, ctrlW);
    }

    void DrawOptionsAudioTab(float ctrlW, float valW, float rowGap, float sectionGap, float tightGap)
    {
        string accentHex = ColorUtility.ToHtmlStringRGB(UiTheme.AccentColor);
        DrawOptionsSectionHeading(Loc.T("Volumen", "Volume"), accentHex);
        GUILayout.Space(tightGap);

        float volume = GameSettings.Volume;
        DrawOptionsSliderRow(
            Loc.T("Volumen maestro", "Master volume"),
            null,
            $"{Mathf.RoundToInt(volume * 100f)}%",
            volume, GameSettings.MinVolume, GameSettings.MaxVolume,
            ctrlW, valW, rowGap,
            next =>
            {
                if (!Mathf.Approximately(next, volume)) GameSettings.Volume = next;
            });
        GameAudio.DrawVolumeSliders();
        GUILayout.Space(sectionGap);
    }

    void DrawOptionsOtherTab(string accentHex, float optH, float ctrlW, float valW, float rowGap, float sectionGap, float tightGap)
    {
        DrawOptionsSectionHeading(Loc.T("Idioma e interfaz", "Language & interface"), accentHex);
        GUILayout.Space(tightGap);

        GameLanguage currentLang = GameSettings.Language;
        DrawOptionsRow(
            Loc.T("Idioma / Language", "Language / Idioma"),
            Loc.T("Cambia toda la interfaz entre español e inglés", "Switches the game UI between Spanish and English"),
            ctrlW, rowGap,
            () =>
            {
                foreach (var opt in LanguageOptions)
                {
                    string label = opt.Lang == currentLang ? $"<color=#{accentHex}><b>{opt.Label}</b></color>" : opt.Label;
                    if (UiTheme.FitButton(label, opt.Lang == currentLang ? UiTheme.Button : UiTheme.ButtonOff, optH))
                        GameSettings.Language = opt.Lang;
                }
            });

        DrawOptionsPillRow(Loc.T("Estilo de la interfaz", "UI theme"), null, GameSettings.Style, StyleOptions, s => GameSettings.Style = s, accentHex, optH, ctrlW);
        DrawOptionsPillRow(Loc.T("Tamaño del texto", "Text size"), null, GameSettings.UiScale, UiScaleOptions, sc => GameSettings.UiScale = sc, accentHex, optH, ctrlW);

        GUILayout.Space(sectionGap);
        DrawOptionsSectionHeading(Loc.T("Controles", "Controls"), accentHex);
        GUILayout.Space(tightGap);

        float sensitivity = GameSettings.MouseSensitivity;
        DrawOptionsSliderRow(
            Loc.T("Sensibilidad del ratón", "Mouse sensitivity"),
            null,
            $"x{sensitivity.ToString("0.0", CultureInfo.InvariantCulture)}",
            sensitivity, GameSettings.MinSensitivity, GameSettings.MaxSensitivity,
            ctrlW, valW, rowGap,
            next =>
            {
                if (!Mathf.Approximately(next, sensitivity)) GameSettings.MouseSensitivity = next;
            });
    }

    void DrawOptionsStreamTab(string accentHex, float btnH, float optH, float ctrlW, float rowGap, float sectionGap, float tightGap)
    {
        DrawOptionsSectionHeading(Loc.T("Chat de Twitch o Kick", "Twitch / Kick chat"), accentHex);
        GUILayout.Space(tightGap);

        if (!twitchChannelInputLoaded) SyncTwitchChannelInput();
        DrawOptionsRow(
            Loc.T("Plataforma", "Platform"),
            null,
            ctrlW, rowGap,
            () =>
            {
                string twitchLabel = !chatPlatformKick ? $"<color=#{accentHex}>Twitch</color>" : "Twitch";
                string kickLabel = chatPlatformKick ? $"<color=#{accentHex}>Kick</color>" : "Kick";
                if (UiTheme.FitButton(twitchLabel, UiTheme.Button, optH)) chatPlatformKick = false;
                if (UiTheme.FitButton(kickLabel, UiTheme.Button, optH)) chatPlatformKick = true;
            });

        GUILayout.Label(Loc.T("Canal", "Channel"), UiTheme.WindowText);
        GUILayout.Space(tightGap);
        twitchChannelInput = GUILayout.TextField(twitchChannelInput ?? "", TwitchChannelFieldMaxLength, UiTheme.Window, GUILayout.Height(btnH));
        if (chatPlatformKick)
            UiTheme.Note(Loc.T("Canal de Kick, o el id numérico del chat si la búsqueda falla", "Kick channel name, or numeric chatroom id if lookup fails"), UiTheme.WindowText);

        GUILayout.Space(tightGap);
        string normalizedChannel = chatPlatformKick ? KickProtocol.NormalizeChannel(twitchChannelInput) : TwitchIrc.NormalizeChannel(twitchChannelInput);
        bool canConnect = normalizedChannel != null;
        bool canDisconnect = ChatSource is IChatLink || !string.IsNullOrEmpty(GameSettings.TwitchChannel) || !string.IsNullOrEmpty(GameSettings.KickChannel);

        GUILayout.BeginHorizontal();
        GUI.enabled = canConnect;
        if (UiTheme.FitButton(Loc.T("Conectar", "Connect"), canConnect ? UiTheme.Button : UiTheme.ButtonOff, optH))
            ConnectChat(chatPlatformKick, normalizedChannel);
        GUI.enabled = canDisconnect;
        if (UiTheme.FitButton(Loc.T("Desconectar", "Disconnect"), canDisconnect ? UiTheme.Button : UiTheme.ButtonOff, optH))
            DisconnectTwitchChat();
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        if (!canConnect)
            UiTheme.Note(Loc.T("Escribe primero el nombre del canal", "Enter a channel name first"), UiTheme.WindowText);

        GUILayout.Space(tightGap);
        GUILayout.Label(TwitchStatusLine(), UiTheme.WindowSmall);

        GUILayout.Space(sectionGap);
        DrawOptionsSectionHeading(Loc.T("Reglas de espectadores", "Viewer rules"), accentHex);
        GUILayout.Space(tightGap);

        DrawOptionsToggleRow(
            Loc.T("Globos de espectadores (!globo)", "Viewer chat bubbles (!globo)"),
            null,
            GameSettings.ViewerBalloons,
            Loc.T("Activados", "On"),
            Loc.T("Desactivados", "Off"),
            accentHex, optH, ctrlW, rowGap,
            SetViewerBalloons);

        DrawOptionsToggleRow(
            Loc.T("Quién puede unirse (!unirse)", "Who can join (!unirse)"),
            Loc.T("Los moderadores y el streamer siempre pueden invocar", "Mods and the broadcaster can always summon"),
            !GameSettings.SummonSubscribersOnly,
            Loc.T("Todos", "Everyone"),
            Loc.T("Suscriptores", "Subscribers"),
            accentHex, optH, ctrlW, rowGap,
            everyone => GameSettings.SummonSubscribersOnly = !everyone);
    }

    static void DrawOptionsRow(string title, string subtitle, float ctrlW, float rowGap, System.Action drawControl)
    {
        GUILayout.BeginHorizontal();
        GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
        GUILayout.Label(title, UiTheme.WindowText);
        if (!string.IsNullOrEmpty(subtitle))
            UiTheme.Note(subtitle, UiTheme.WindowSmall, UiTheme.Tone.Dim);
        GUILayout.EndVertical();
        GUILayout.BeginHorizontal(GUILayout.Width(ctrlW));
        drawControl();
        GUILayout.EndHorizontal();
        GUILayout.EndHorizontal();
        GUILayout.Space(rowGap);
    }

    static void DrawOptionsPillRow<T>(string title, string subtitle, T current, (T Value, string Es, string En)[] items, System.Action<T> setter, string accentHex, float optH, float ctrlW)
    {
        float s = UiTheme.Scale;
        DrawOptionsRow(title, subtitle, ctrlW, Mathf.Round(6f * s), () =>
        {
            foreach (var item in items)
            {
                bool active = System.Collections.Generic.EqualityComparer<T>.Default.Equals(item.Value, current);
                string text = Loc.T(item.Es, item.En);
                string label = active ? $"<color=#{accentHex}>{text}</color>" : text;
                if (UiTheme.FitButton(label, active ? UiTheme.Button : UiTheme.ButtonOff, optH))
                    setter(item.Value);
            }
        });
    }

    static void DrawOptionsSliderRow(string title, string subtitle, string valueText, float value, float min, float max, float ctrlW, float valW, float rowGap, System.Action<float> onChanged)
    {
        DrawOptionsRow(title, subtitle, ctrlW, rowGap, () =>
        {
            float next = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(ctrlW - valW));
            GUILayout.Label(valueText, UiTheme.WindowText, GUILayout.Width(valW));
            onChanged(next);
        });
    }

    // A titled block (gap, caption, rule) like the ones of the Boss office; the colour comes from the theme.
    static void DrawOptionsSectionHeading(string title, string accentHex)
    {
        UiTheme.Block(title, UiTheme.WindowText, UiTheme.AccentColor);
    }

    static void DrawOptionsToggleRow(string title, string subtitle, bool current, string onLabel, string offLabel, string accentHex, float btnHeight, float ctrlW, float rowGap, System.Action<bool> setter)
    {
        DrawOptionsRow(title, subtitle, ctrlW, rowGap, () =>
        {
            string onText = current ? $"<color=#{accentHex}>{onLabel}</color>" : onLabel;
            string offText = !current ? $"<color=#{accentHex}>{offLabel}</color>" : offLabel;
            if (UiTheme.FitButton(onText, current ? UiTheme.Button : UiTheme.ButtonOff, btnHeight)) setter(true);
            if (UiTheme.FitButton(offText, !current ? UiTheme.Button : UiTheme.ButtonOff, btnHeight)) setter(false);
        });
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
        if (!(ChatSource is IChatLink link)) return Loc.T("Desconectado", "Disconnected");
        return link.Status switch
        {
            TwitchStatus.Connected => Loc.T($"Conectado a {link.Platform}: {link.Channel} (F4: comandos para mostrar)", $"Connected to {link.Platform}: {link.Channel} (F4: streamer commands)"),
            TwitchStatus.Connecting => Loc.T("Conectando…", "Connecting…"),
            TwitchStatus.Error => string.IsNullOrEmpty(link.LastError) ? Loc.T("Error", "Error") : $"Error: {link.LastError}",
            _ => Loc.T("Desconectado", "Disconnected"),
        };
    }

    bool quitUnsaved; // told that the game cannot be saved: a second press leaves all the same

    void QuitGame()
    {
        if (!SavedForSure() && !quitUnsaved)
        {
            quitUnsaved = true;
            HudKit.Toast(Loc.T("No se pudo guardar. Vuelve a pulsar Salir para irte sin guardar.", "The game could not be saved. Press Quit again to leave without saving."), good: false);
            return;
        }
        ClosePauseMenu();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
