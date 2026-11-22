using System.Globalization;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Guild pause menu opened on Esc: freezes simulation time, frees the cursor, and hosts controls, tutorial, options, new game and quit.
public partial class GuildBootstrap
{
    const float PauseWindowWidth = 500f;
    const float PauseMainHeight = 345f;
    const float PauseControlsHeight = 540f;
    const float PauseTutorialHeight = 260f;
    const float PauseOptionsHeight = 470f;
    const float PauseConfirmHeight = 185f;
    const float PauseButtonHeight = 34f;
    const int PauseGuiDepth = -100; // above regular HUD (0) and below LoadingScreen (-1000)
    const int TwitchChannelFieldMaxLength = 80;

    enum PausePage { Main, Controls, Tutorial, Options, ConfirmNewGame }

    static readonly (UiStyle Style, string Label)[] StyleOptions =
    {
        (UiStyle.Isekai, "Sistema"),
        (UiStyle.Parchment, "Pergamino"),
        (UiStyle.Stone, "Piedra"),
        (UiStyle.Ledger, "Libro de cuentas"),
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
                "1–4: elegir edificio",
                "Rueda del ratón: recorrer el catálogo",
                "F: otra variante de la pieza (o estilo de la casa apuntada)",
                "R: girar 90°",
                "Clic izq.: colocar pieza",
            },
        },
        new ControlGroup
        {
            Title = "Otros",
            Entries = new[]
            {
                "E: acción con lo que tengas cerca (portón, mostrador, almacén, sillón del Jefe, vitrina, tienda, cartel de parcela, puerta, aventurero)",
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
        ("La recepción", "Los aventureros toman solos los encargos de uno. Para una mazmorra arman un grupo junto al mostrador y te piden permiso: acercate al mostrador y apretá E para leer la nota y aprobar o rechazar."),
        ("El portón", "Al final de la calle está el portón del pueblo. Acercate y apretá E para abrirlo; con O salís en persona a una mazmorra con dos aventureros."),
        ("El pueblo", "Los aventureros cobran, comen, compran parcelas y levantan casas y tiendas. Con I ves el poblado; con E en el cartel de una parcela libre la pasás a parcela de tienda, y el precio de las parcelas se fija en tu oficina."),
    };

    /// <summary>
    /// True while the guild pause menu is open (exposed for PlayMode tests).
    /// </summary>
    public static bool Paused { get; private set; }

    bool showPause;
    PausePage pausePage;
    int tutorialPage;
    float savedTimeScale = 1f;
    Vector2 controlsScroll;
    string twitchChannelInput;
    bool twitchChannelInputLoaded;

    static Texture2D pauseBackdropTex, pauseBoxTex;
    GUIStyle pauseBoxStyle, pauseTitleStyle, pauseHeadingStyle, pauseBodyStyle;
    int pauseStylesVersion = -1;

    void OnDestroy()
    {
        DisposeTwitchChat();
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
        if (inspectedNpc != null) { inspectedNpc = null; return true; }
        if (building) { SetBuildMode(false); return true; }
        if (showReports) { showReports = false; return true; }
        if (showWall) { showWall = false; return true; }
        if (showTown) { showTown = false; return true; }

        OpenPauseMenu();
        return true;
    }

    void OpenPauseMenu()
    {
        if (showPause) return;
        showPause = true;
        CloseCounterModeImmediate();
        pausePage = PausePage.Main;
        tutorialPage = 0;
        SyncTwitchChannelInput();
        Paused = true;
        savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        confirmingNewGame = false;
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
            PausePage.ConfirmNewGame => PauseConfirmHeight,
            _ => PauseMainHeight,
        };
        float width = Mathf.Min(Mathf.Round(PauseWindowWidth * s), Screen.width - 40f);
        float height = Mathf.Min(Mathf.Round(desiredHeight * s), Screen.height - 40f);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUILayout.BeginArea(area, UiTheme.Window);
        switch (pausePage)
        {
            case PausePage.Main: DrawPauseMain(); break;
            case PausePage.Controls: DrawPauseControls(width); break;
            case PausePage.Tutorial: DrawPauseTutorial(); break;
            case PausePage.Options: DrawPauseOptions(); break;
            case PausePage.ConfirmNewGame: DrawPauseConfirmNewGame(); break;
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
        GUILayout.Space(gap);
        if (GUILayout.Button("Opciones", UiTheme.Button, GUILayout.Height(btnH))) pausePage = PausePage.Options;
        GUILayout.Space(gap);
        if (GUILayout.Button("Partida nueva", UiTheme.Button, GUILayout.Height(btnH))) pausePage = PausePage.ConfirmNewGame;
        GUILayout.Space(gap);
        if (GUILayout.Button("Salir", UiTheme.Button, GUILayout.Height(btnH))) QuitGame();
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
        if (GUILayout.Button("Anterior", canPrev ? UiTheme.Button : UiTheme.ButtonOff, GUILayout.Height(btnH))) tutorialPage--;
        bool canNext = tutorialPage < TutorialPages.Length - 1;
        GUI.enabled = canNext;
        if (GUILayout.Button("Siguiente", canNext ? UiTheme.Button : UiTheme.ButtonOff, GUILayout.Height(btnH))) tutorialPage++;
        GUI.enabled = true;
        if (GUILayout.Button("Volver", UiTheme.Button, GUILayout.Height(btnH))) pausePage = PausePage.Main;
        GUILayout.EndHorizontal();
    }

    void DrawPauseOptions()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(PauseButtonHeight * s);
        string accentHex = ColorUtility.ToHtmlStringRGB(UiTheme.AccentColor);

        GUILayout.Label("[ Opciones ]", UiTheme.WindowTitle);
        GUILayout.Space(Mathf.Round(8f * s));

        float volume = GameSettings.Volume;
        GUILayout.Label($"Volumen: {Mathf.RoundToInt(volume * 100f)} %", UiTheme.WindowText);
        float nextVolume = GUILayout.HorizontalSlider(volume, GameSettings.MinVolume, GameSettings.MaxVolume);
        if (!Mathf.Approximately(nextVolume, volume)) GameSettings.Volume = nextVolume;

        GUILayout.Space(Mathf.Round(8f * s));

        float sensitivity = GameSettings.MouseSensitivity;
        GUILayout.Label($"Sensibilidad del ratón: x{sensitivity.ToString("0.0", CultureInfo.InvariantCulture)}", UiTheme.WindowText);
        float nextSensitivity = GUILayout.HorizontalSlider(sensitivity, GameSettings.MinSensitivity, GameSettings.MaxSensitivity);
        if (!Mathf.Approximately(nextSensitivity, sensitivity)) GameSettings.MouseSensitivity = nextSensitivity;

        GUILayout.Space(Mathf.Round(8f * s));

        GUILayout.Label("Estilo de la interfaz", UiTheme.WindowText);
        GUILayout.Space(Mathf.Round(4f * s));
        UiStyle currentStyle = GameSettings.Style;
        GUILayout.BeginHorizontal();
        foreach (var option in StyleOptions)
        {
            string label = option.Style == currentStyle
                ? $"<color=#{accentHex}>{option.Label}</color>"
                : option.Label;
            if (GUILayout.Button(label, UiTheme.Button, GUILayout.Height(btnH)))
                GameSettings.Style = option.Style;
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label("El tamaño del HUD se podrá cambiar más adelante.", UiTheme.WindowSmall);

        GUILayout.Space(Mathf.Round(10f * s));
        GUILayout.Label("Chat de Twitch", UiTheme.WindowText);
        GUILayout.Space(Mathf.Round(4f * s));

        if (!twitchChannelInputLoaded) SyncTwitchChannelInput();
        twitchChannelInput = GUILayout.TextField(twitchChannelInput ?? "", TwitchChannelFieldMaxLength, UiTheme.Window, GUILayout.Height(btnH));

        GUILayout.Space(Mathf.Round(4f * s));
        string normalizedChannel = TwitchIrc.NormalizeChannel(twitchChannelInput);
        bool canConnect = normalizedChannel != null;
        bool canDisconnect = ChatSource is TwitchChat || !string.IsNullOrEmpty(GameSettings.TwitchChannel);

        GUILayout.BeginHorizontal();
        GUI.enabled = canConnect;
        if (GUILayout.Button("Conectar", canConnect ? UiTheme.Button : UiTheme.ButtonOff, GUILayout.Height(btnH)))
            ConnectTwitchChat(normalizedChannel);
        GUI.enabled = canDisconnect;
        if (GUILayout.Button("Desconectar", canDisconnect ? UiTheme.Button : UiTheme.ButtonOff, GUILayout.Height(btnH)))
            DisconnectTwitchChat();
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.Label(TwitchStatusLine(), UiTheme.WindowSmall);

        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Volver", UiTheme.Button, GUILayout.Height(btnH))) pausePage = PausePage.Main;
    }

    void SyncTwitchChannelInput()
    {
        twitchChannelInput = ChatSource is TwitchChat active ? active.Channel : GameSettings.TwitchChannel;
        twitchChannelInputLoaded = true;
    }

    static string TwitchStatusLine()
    {
        if (!(ChatSource is TwitchChat twitch)) return "Desconectado";
        return twitch.Status switch
        {
            TwitchStatus.Connected => $"Conectado a #{twitch.Channel}",
            TwitchStatus.Connecting => "Conectando...",
            TwitchStatus.Error => string.IsNullOrEmpty(twitch.LastError) ? "Error" : $"Error: {twitch.LastError}",
            _ => "Desconectado",
        };
    }

    void DrawPauseConfirmNewGame()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(PauseButtonHeight * s);

        GUILayout.Label("[ Partida nueva ]", UiTheme.WindowTitle);
        GUILayout.Space(Mathf.Round(10f * s));
        GUILayout.Label("¿Empezar de cero? Se pierde la partida guardada.", UiTheme.WindowText);
        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Sí, empezar", UiTheme.Button, GUILayout.Height(btnH)))
        {
            OpenCreator(fromPause: true);
        }
        if (GUILayout.Button("No", UiTheme.Button, GUILayout.Height(btnH))) pausePage = PausePage.Main;
        GUILayout.EndHorizontal();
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
