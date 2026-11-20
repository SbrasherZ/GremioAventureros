using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

// Guild pause menu opened on Esc: freezes simulation time, frees the cursor, and hosts controls, tutorial, options, new game and quit.
public partial class GuildBootstrap
{
    const float PauseWindowWidth = 420f;
    const float PauseMainHeight = 320f;
    const float PauseControlsHeight = 480f;
    const float PauseTutorialHeight = 255f;
    const float PauseOptionsHeight = 225f;
    const float PauseConfirmHeight = 175f;
    const float PauseButtonHeight = 32f;
    const int PauseGuiDepth = -100; // above regular HUD (0) and below LoadingScreen (-1000)

    enum PausePage { Main, Controls, Tutorial, Options, ConfirmNewGame }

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
                "P: pedir préstamo (en el mostrador)",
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
                "I: poblado y recursos (T: casa/negocio en parcela · Y/U: precio parcela · ↑↓←→: recursos)",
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
            Title = "Vitrina",
            Entries = new[]
            {
                "Z / X: elegir arma del almacén",
                "T: tasar arma",
                "V: vender arma al mercader",
            },
        },
        new ControlGroup
        {
            Title = "Otros",
            Entries = new[]
            {
                "E: abrir o cerrar portón (en el portón) / continuar resumen de vuelta",
                "E: ficha de un aventurero (cerca y mirándolo) · menú del Jefe (en su sillón) · comprar (en la puerta de una tienda)",
                "F3: modo desarrollador",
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
        ("El pueblo", "Los aventureros cobran, comen, compran parcelas y levantan casas y tiendas. Con I ves el poblado y marcás parcelas de negocio con T."),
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

    static Texture2D pauseBackdropTex, pauseBoxTex;
    GUIStyle pauseBoxStyle, pauseTitleStyle, pauseHeadingStyle, pauseBodyStyle;

    void OnDestroy()
    {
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
        pausePage = PausePage.Main;
        tutorialPage = 0;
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
        if (pauseBoxStyle != null) return;
        pauseBoxStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(18, 18, 16, 16) };
        pauseBoxStyle.normal.background = SolidTex(ref pauseBoxTex, new Color(0.10f, 0.10f, 0.12f, 0.95f));
        pauseTitleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold };
        pauseHeadingStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, wordWrap = true };
        pauseHeadingStyle.normal.textColor = new Color(1f, 0.86f, 0.35f);
        pauseBodyStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
    }

    void DrawPauseMenu()
    {
        if (!showPause) return;
        EnsurePauseStyles();

        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), SolidTex(ref pauseBackdropTex, new Color(0f, 0f, 0f, 0.55f)));

        float desiredHeight = pausePage switch
        {
            PausePage.Controls => PauseControlsHeight,
            PausePage.Tutorial => PauseTutorialHeight,
            PausePage.Options => PauseOptionsHeight,
            PausePage.ConfirmNewGame => PauseConfirmHeight,
            _ => PauseMainHeight,
        };
        float width = Mathf.Min(PauseWindowWidth, Screen.width - 40f);
        float height = Mathf.Min(desiredHeight, Screen.height - 40f);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUILayout.BeginArea(area, pauseBoxStyle);
        switch (pausePage)
        {
            case PausePage.Main: DrawPauseMain(); break;
            case PausePage.Controls: DrawPauseControls(); break;
            case PausePage.Tutorial: DrawPauseTutorial(); break;
            case PausePage.Options: DrawPauseOptions(); break;
            case PausePage.ConfirmNewGame: DrawPauseConfirmNewGame(); break;
        }
        GUILayout.EndArea();
    }

    void DrawPauseMain()
    {
        GUILayout.Label("Pausa", pauseTitleStyle);
        GUILayout.Space(10f);
        if (GUILayout.Button("Continuar", GUILayout.Height(PauseButtonHeight))) ClosePauseMenu();
        GUILayout.Space(4f);
        if (GUILayout.Button("Controles", GUILayout.Height(PauseButtonHeight)))
        {
            controlsScroll = Vector2.zero;
            pausePage = PausePage.Controls;
        }
        GUILayout.Space(4f);
        if (GUILayout.Button("Tutorial", GUILayout.Height(PauseButtonHeight)))
        {
            tutorialPage = 0;
            pausePage = PausePage.Tutorial;
        }
        GUILayout.Space(4f);
        if (GUILayout.Button("Opciones", GUILayout.Height(PauseButtonHeight))) pausePage = PausePage.Options;
        GUILayout.Space(4f);
        if (GUILayout.Button("Partida nueva", GUILayout.Height(PauseButtonHeight))) pausePage = PausePage.ConfirmNewGame;
        GUILayout.Space(4f);
        if (GUILayout.Button("Salir", GUILayout.Height(PauseButtonHeight))) QuitGame();
    }

    void DrawPauseControls()
    {
        GUILayout.Label("Controles", pauseTitleStyle);
        GUILayout.Space(8f);
        controlsScroll = GUILayout.BeginScrollView(controlsScroll, GUILayout.ExpandHeight(true));
        foreach (var group in ControlGroups)
        {
            GUILayout.Label(group.Title, pauseHeadingStyle);
            foreach (var entry in group.Entries)
                GUILayout.Label("· " + entry, pauseBodyStyle);
            GUILayout.Space(6f);
        }
        GUILayout.EndScrollView();
        GUILayout.Space(8f);
        if (GUILayout.Button("Volver", GUILayout.Height(PauseButtonHeight))) pausePage = PausePage.Main;
    }

    void DrawPauseTutorial()
    {
        var page = TutorialPages[tutorialPage];
        GUILayout.Label("Tutorial", pauseTitleStyle);
        GUILayout.Space(6f);
        GUILayout.Label($"{tutorialPage + 1}/{TutorialPages.Length} · {page.Title}", pauseHeadingStyle);
        GUILayout.Space(4f);
        GUILayout.Label(page.Body, pauseBodyStyle);
        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        GUI.enabled = tutorialPage > 0;
        if (GUILayout.Button("Anterior", GUILayout.Height(PauseButtonHeight))) tutorialPage--;
        GUI.enabled = tutorialPage < TutorialPages.Length - 1;
        if (GUILayout.Button("Siguiente", GUILayout.Height(PauseButtonHeight))) tutorialPage++;
        GUI.enabled = true;
        if (GUILayout.Button("Volver", GUILayout.Height(PauseButtonHeight))) pausePage = PausePage.Main;
        GUILayout.EndHorizontal();
    }

    void DrawPauseOptions()
    {
        GUILayout.Label("Opciones", pauseTitleStyle);
        GUILayout.Space(10f);

        float volume = GameSettings.Volume;
        GUILayout.Label($"Volumen: {Mathf.RoundToInt(volume * 100f)} %", pauseBodyStyle);
        float nextVolume = GUILayout.HorizontalSlider(volume, GameSettings.MinVolume, GameSettings.MaxVolume);
        if (!Mathf.Approximately(nextVolume, volume)) GameSettings.Volume = nextVolume;

        GUILayout.Space(10f);

        float sensitivity = GameSettings.MouseSensitivity;
        GUILayout.Label($"Sensibilidad del ratón: x{sensitivity.ToString("0.0", CultureInfo.InvariantCulture)}", pauseBodyStyle);
        float nextSensitivity = GUILayout.HorizontalSlider(sensitivity, GameSettings.MinSensitivity, GameSettings.MaxSensitivity);
        if (!Mathf.Approximately(nextSensitivity, sensitivity)) GameSettings.MouseSensitivity = nextSensitivity;

        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Volver", GUILayout.Height(PauseButtonHeight))) pausePage = PausePage.Main;
    }

    void DrawPauseConfirmNewGame()
    {
        GUILayout.Label("Partida nueva", pauseTitleStyle);
        GUILayout.Space(10f);
        GUILayout.Label("¿Empezar de cero? Se pierde la partida guardada.", pauseBodyStyle);
        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Sí, empezar", GUILayout.Height(PauseButtonHeight)))
        {
            ClosePauseMenu();
            NewGame();
        }
        if (GUILayout.Button("No", GUILayout.Height(PauseButtonHeight))) pausePage = PausePage.Main;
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
