using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class GuildBootstrap
{
    bool showTitlesPanel;
    Vector2 titlesScroll;
    string titleToast;
    float titleToastUntil;

    void UpdateTitlesShortcut()
    {
        var k = Keyboard.current;
        if (k != null && k.f10Key.wasPressedThisFrame && !building && !showCreator && !showClassMenu)
        {
            var newly = TitleCatalog.EvaluateUnlocks(guild);
            if (newly.Count > 0)
            {
                titleToast = Loc.T($"¡TÍTULO OBTENIDO: {TitleCatalog.Name(newly[0])}!", $"TITLE UNLOCKED: {TitleCatalog.Name(newly[0], true)}!");
                titleToastUntil = Time.unscaledTime + 4.5f;
                Save();
            }
            showTitlesPanel = !showTitlesPanel;
            if (showTitlesPanel)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
    }

    void DrawTitlesAndPathsPanel()
    {
        if (guild == null) return;
        float s = UiTheme.Scale;

        if (!string.IsNullOrEmpty(titleToast) && Time.unscaledTime < titleToastUntil)
        {
            float tw = Mathf.Round(420f * s), th = Mathf.Round(44f * s);
            var toastRect = new Rect((Screen.width - tw) * 0.5f, Mathf.Round(68f * s), tw, th);
            GUI.Box(toastRect, GUIContent.none, UiTheme.Window);
            UiTheme.Corners(toastRect);
            var style = new GUIStyle(UiTheme.WindowTitle) { alignment = TextAnchor.MiddleCenter };
            GUI.color = new Color(1f, 0.88f, 0.35f);
            GUI.Label(toastRect, titleToast, style);
            GUI.color = Color.white;
        }

        if (!showTitlesPanel) return;
        float pw = Mathf.Min(Mathf.Round(560f * s), Screen.width - 40f);
        float ph = Mathf.Min(Mathf.Round(480f * s), Screen.height - 40f);
        var rect = new Rect((Screen.width - pw) * 0.5f, (Screen.height - ph) * 0.5f, pw, ph);

        GUILayout.BeginArea(rect, UiTheme.Window);
        GUILayout.Label(Loc.T("TÍTULOS ISEKAI Y VÍAS DE CLASE (F10)", "ISEKAI TITLES & CLASS PATHS (F10)"), UiTheme.WindowTitle);
        string activeTitle = guild.EquippedTitle == TitleId.None ? Loc.T("Ninguno", "None") : TitleCatalog.Name(guild.EquippedTitle, Loc.IsEnglish);
        GUILayout.Label(Loc.T($"Título equipado: {activeTitle}", $"Equipped title: {activeTitle}"), UiTheme.WindowSmall);

        // Class Path Awakening (Level 15+)
        var options = ClassPathRules.OptionsFor(guild.PlayerClass);
        int lv = guild.PlayerStats?.Level ?? 1;
        GUILayout.Space(6f * s);
        GUILayout.Label(Loc.T($"Vía de Clase ({DisplayText.Of(guild.PlayerClass)} · desbloqueo Nv {ClassPathRules.UnlockLevel}):", $"Class Path ({DisplayText.Of(guild.PlayerClass)} · unlocks Lv {ClassPathRules.UnlockLevel}):"), UiTheme.WindowTitle);
        if (guild.BossPath != ClassPath.None)
        {
            var chosen = ClassPathRules.Of(guild.BossPath);
            GUILayout.Label(Loc.T($"Despierta: {chosen.NameEs} ({chosen.BonusEs})", $"Awakened: {chosen.NameEn} ({chosen.BonusEs})"), UiTheme.WindowSmall);
        }
        else
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < options.Length; i++)
            {
                var opt = options[i];
                bool prev = GUI.enabled;
                GUI.enabled = lv >= ClassPathRules.UnlockLevel;
                if (GUILayout.Button($"{(Loc.IsEnglish ? opt.NameEn : opt.NameEs)}\n{opt.BonusEs}", UiTheme.Button))
                {
                    guild.BossPath = opt.Path;
                    titleToast = Loc.T($"¡DESPERTAR: {opt.NameEs}!", $"AWAKENED: {opt.NameEn}!");
                    titleToastUntil = Time.unscaledTime + 4.5f;
                    Save();
                }
                GUI.enabled = prev;
            }
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(8f * s);
        GUILayout.Label(Loc.T($"Títulos desbloqueados ({guild.UnlockedTitles.Count}/{TitleCatalog.All.Length}):", $"Unlocked titles ({guild.UnlockedTitles.Count}/{TitleCatalog.All.Length}):"), UiTheme.WindowSmall);
        titlesScroll = GUILayout.BeginScrollView(titlesScroll);
        for (int i = 0; i < TitleCatalog.All.Length; i++)
        {
            var t = TitleCatalog.All[i];
            bool owned = guild.UnlockedTitles.Contains(t.Id);
            if (!owned) continue;
            string label = $"{(Loc.IsEnglish ? t.NameEn : t.NameEs)}";
            if (guild.EquippedTitle == t.Id) label = "★ " + label;
            if (GUILayout.Button(label, UiTheme.Button))
            {
                guild.EquippedTitle = t.Id;
                Save();
            }
        }
        GUILayout.EndScrollView();

        if (GUILayout.Button(Loc.T("Cerrar", "Close"), UiTheme.Button))
            showTitlesPanel = false;
        GUILayout.EndArea();
        UiTheme.Corners(rect);
    }
}
