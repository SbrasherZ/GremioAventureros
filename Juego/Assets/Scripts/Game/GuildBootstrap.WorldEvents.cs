using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class GuildBootstrap
{
    bool showWorldEventsPanel;
    public static WorldEventKind ActiveWorldEventForSky;
    string worldEventNotice;
    float worldEventNoticeUntil;

    void UpdateWorldEventsShortcut()
    {
        if (guild != null) ActiveWorldEventForSky = guild.ActiveWorldEvent;
        var k = Keyboard.current;
        if (k != null && k.f11Key.wasPressedThisFrame && !building && !showCreator && !showClassMenu)
        {
            showWorldEventsPanel = !showWorldEventsPanel;
            if (showWorldEventsPanel)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
    }

    void DrawWorldEventsPanel()
    {
        if (guild == null) return;
        float s = UiTheme.Scale;

        // Subtle warning banner when a Dungeon Overflow threatens the town!
        if (guild.OverflowActive)
        {
            float bw = Mathf.Round(460f * s), bh = Mathf.Round(34f * s);
            var br = new Rect((Screen.width - bw) * 0.5f, Mathf.Round(10f * s), bw, bh);
            GUI.Box(br, GUIContent.none, UiTheme.Window);
            var st = new GUIStyle(UiTheme.WindowSmall) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            GUI.color = new Color(1f, 0.35f, 0.25f);
            GUI.Label(br, Loc.T("¡DESBORDE DE MAZMORRA ACTIVO! Pulsa F11 para gestionar", "DUNGEON OVERFLOW ACTIVE! Press F11"), st);
            GUI.color = Color.white;
        }

        if (!showWorldEventsPanel) return;
        float pw = Mathf.Min(Mathf.Round(490f * s), Screen.width - 40f);
        float ph = Mathf.Min(Mathf.Round(360f * s), Screen.height - 40f);
        var rect = new Rect((Screen.width - pw) * 0.5f, (Screen.height - ph) * 0.5f, pw, ph);

        GUILayout.BeginArea(rect, UiTheme.Window);
        GUILayout.Label(Loc.T("MUNDO, DESBORDES Y BANQUETES (F11)", "WORLD, OVERFLOWS & FEASTS (F11)"), UiTheme.WindowTitle);
        GUILayout.Space(6f * s);

        if (guild.ActiveWorldEvent != WorldEventKind.None)
        {
            GUILayout.Label(Loc.T($"Evento mundial: {WorldEventRules.Name(guild.ActiveWorldEvent)} — {WorldEventRules.Summary(guild.ActiveWorldEvent)}", $"World Event: {WorldEventRules.Name(guild.ActiveWorldEvent, true)} — {WorldEventRules.Summary(guild.ActiveWorldEvent, true)}"), UiTheme.WindowTitle);
            GUILayout.Label(Loc.T($"Hasta el día {guild.WorldEventUntilDay}", $"Until day {guild.WorldEventUntilDay}"), UiTheme.WindowSmall);
        }
        else
            GUILayout.Label(Loc.T("Evento mundial: cielo tranquilo hoy.", "World Event: calm skies today."), UiTheme.WindowSmall);

        GUILayout.Space(8f * s);
        GUILayout.Label(Loc.T($"Presión de desborde: {guild.OverflowPressure}/{DungeonOverflowTuning.MaxPressure}", $"Overflow pressure: {guild.OverflowPressure}/{DungeonOverflowTuning.MaxPressure}"), UiTheme.WindowSmall);
        if (guild.OverflowActive)
        {
            if (GUILayout.Button(Loc.T($"Interceptar desborde (+{DungeonOverflowTuning.InterceptReputation} rep, +{Currency.Format(DungeonOverflowTuning.InterceptCopperReward)})", $"Intercept overflow (+{DungeonOverflowTuning.InterceptReputation} rep)"), UiTheme.Button))
            {
                if (DungeonOverflowRules.Intercept(guild))
                {
                    worldEventNotice = Loc.T("¡Desborde contenido! La Corona recompensa al gremio.", "Overflow contained! Crown rewards the guild.");
                    worldEventNoticeUntil = Time.unscaledTime + 4f;
                    Save();
                }
            }
        }

        GUILayout.Space(10f * s);
        bool feastOn = GuildFestivals.FeastActive(guild);
        GUILayout.Label(
            feastOn
                ? Loc.T($"Banquete activo hasta el día {guild.FeastBuffUntilDay} (+10% EXP y aguante)", $"Feast active until day {guild.FeastBuffUntilDay} (+10% XP & stamina)")
                : Loc.T("Taberna: organiza un banquete para animar al gremio.", "Tavern: host a feast to boost guild morale."),
            UiTheme.WindowSmall);
        if (GUILayout.Button(Loc.T($"Organizar Banquete ({Currency.Format(GuildFestivalTuning.FeastCopperCost)})", $"Host Tavern Feast ({Currency.Format(GuildFestivalTuning.FeastCopperCost)})"), UiTheme.Button))
        {
            if (GuildFestivals.HostFeast(guild))
            {
                worldEventNotice = Loc.T("¡Banquete celebrado! +18 Felicidad y hambre/sed restaurados.", "Feast hosted! +18 Happiness & needs restored.");
                worldEventNoticeUntil = Time.unscaledTime + 4f;
                Save();
            }
            else
            {
                worldEventNotice = Loc.T("No hay suficiente cobre en la caja del gremio.", "Not enough copper in the guild till.");
                worldEventNoticeUntil = Time.unscaledTime + 4f;
            }
        }

        if (!string.IsNullOrEmpty(worldEventNotice) && Time.unscaledTime < worldEventNoticeUntil)
        {
            GUILayout.Space(6f * s);
            GUILayout.Label(worldEventNotice, UiTheme.WindowSmall);
        }

        GUILayout.FlexibleSpace();
        if (GUILayout.Button(Loc.T("Cerrar", "Close"), UiTheme.Button))
            showWorldEventsPanel = false;
        GUILayout.EndArea();
        UiTheme.Corners(rect);
    }
}
