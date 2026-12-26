using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Quick-Help Controls Legend toggled with [F1]: gives players and streamers an instant overview
// of all core guild, crafting, dungeon, and live-stream shortcuts.
public partial class GuildBootstrap
{
    bool showQuickHelp;

    void UpdateHelpShortcut()
    {
        var k = Keyboard.current;
        if (k == null) return;
        if (k.f1Key.wasPressedThisFrame && !showMainMenu && !showCreator && !showPause)
        {
            showQuickHelp = !showQuickHelp;
        }
        else if (showQuickHelp && k.escapeKey.wasPressedThisFrame)
        {
            showQuickHelp = false;
        }
    }

    void DrawQuickHelp()
    {
        if (!showQuickHelp) return;
        float s = UiTheme.Scale;
        float w = 520f * s, h = 420f * s;
        var box = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        UiTheme.Corners(box);

        float pad = 16f * s, x = box.x + pad, y = box.y + pad, iw = w - pad * 2f;
        GUI.Label(new Rect(x, y, iw, 28f * s), Loc.T("[ Guía Rápida de Controles · F1 ]", "[ Quick Controls Guide · F1 ]"), UiTheme.WindowTitle);
        y += 34f * s;

        string[] lines =
        {
            Loc.T("B  — Modo Construcción (muebles + vista previa de filas)", "B  — Build Mode (furniture + queue preview)"),
            Loc.T("H  — Guía de muebles (dentro de Construcción)", "H  — Furniture guide (in Build Mode)"),
            Loc.T("E  — Interactuar (mostradores, tablón, maniquí, altar, limpiar)", "E  — Interact (counters, board, mannequin, altar, clean)"),
            Loc.T("G  — Habilidad activa de arma (en mazmorra / combate)", "G  — Weapon active skill (in dungeon / combat)"),
            Loc.T("L  — Salir de mazmorra completada (exploración libre)", "L  — Exit cleared dungeon (free-roam)"),
            Loc.T("F2 — Chat simulado (offline) / pruebas", "F2 — Simulated chat (offline) / testing"),
            Loc.T("F3 — Licencias de Gremio e Invasiones", "F3 — Guild Licenses & Invasions"),
            Loc.T("F4 — Guía de comandos Twitch / Kick", "F4 — Twitch / Kick command guide"),
            Loc.T("F5 — Cocina y Oficios (minijuegos + Sellos Purificadores)", "F5 — Kitchen & Trades (minigames + Purifier Seals)"),
            Loc.T("F6 — Overlay de Streamer (Hype + Encuestas)", "F6 — Streamer Overlay (Hype + Polls)"),
            Loc.T("F7 — Subastas en Vivo y Torneos del Gremio", "F7 — Live Auctions & Guild Tournaments"),
            Loc.T("F8 — Placa de Aventurero (exportar PNG)", "F8 — Adventurer Plaque (export PNG)"),
            Loc.T("F9 — Forja Rúnica (Temple + Infusión Elemental)", "F9 — Runic Forge (Temper + Elemental Infusion)"),
            Loc.T("F10 — Títulos Isekai y 16 Vías de Clase", "F10 — Isekai Titles & 16 Class Paths"),
            Loc.T("F11 — Eventos del Mundo, Desbordes y Banquetes", "F11 — World Events, Overflows & Feasts"),
        };

        for (int i = 0; i < lines.Length; i++)
        {
            GUI.Label(new Rect(x, y, iw, 22f * s), lines[i], UiTheme.WindowSmall);
            y += 22f * s;
        }
    }
}