using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Class verification (author, 2026-11-25): whoever reincarnates arrives at the summoning circle with no class and walks to the
// vocation crystal. NPCs and viewers reveal theirs on arrival; the player gets a short tutorial with a marker, then the class
// menu (the eight classes, a confirmation because it is for life, and the first stat points). Rules: Core/ClassChoice.cs.
public partial class GuildBootstrap
{
    const float ClassCrystalReach = 2.4f;        // metres from the crystal where E verifies
    const float CrystalStandDistance = 1.65f;    // metres in front of the crystal where an NPC stands, clear of its steps
    const int CrystalStandSpread = 50;           // degrees either side, so arrivals do not all stand on one point
    const float CrystalMarkerHeight = 1.85f;     // metres over the floor
    const float ClassTutorialTop = 92f, ClassTutorialWidth = 640f;
    const float ClassMenuWidth = 1080f, ClassMenuHeight = 680f, ClassListWidth = 210f, ClassListButtonHeight = 46f;
    const float ClassConfirmWidth = 520f, ClassConfirmHeight = 220f, ClassStatsWidth = 720f, ClassStatsHeight = 680f;

    // Test switch (as ResistCompanyOverride): true makes NPCs and viewers arrive already verified and armed, for tests about other things.
    public static bool NpcsArriveVerified;

    enum ClassPage { Classes, Confirm, Stats }

    bool showClassMenu;
    ClassPage classPage;
    AdventurerClass classPick;
    GUIStyle classNameStyle, classAccentStyle, classTextStyle, classSmallStyle, classCentreStyle, classBigCentreStyle;
    int classStylesVersion = -1;

    public bool ClassMenuShown => showClassMenu;

    // Test hooks: each one is one click of the menu.
    public void OpenClassMenuForTest() => OpenClassMenu();
    public void SelectClassForTest(AdventurerClass c) => classPick = c;
    public void AskClassForTest() => classPage = ClassPage.Confirm;
    public void ConfirmClassForTest() => ConfirmClass();
    public void FinishClassMenuForTest() => CloseClassMenu();
    public Vector3 PlayerPositionForClassTest => player.transform.position;

    // ---- Arriving ----------------------------------------------------------------------------------------------------

    // Nobody else reincarnates while a new Boss is still before step 6 of the advisor tutorial.
    // Under SkipTutorialForTest (used by existing PlayMode fixtures), falls back to holding until ClassPending clears.
    bool ArrivalsOnHold => !guild.AdventurerMode
        && (!guild.TutorialAllowsArrivals || (SkipTutorialForTest && guild.ClassPending));

    void Arrive(Adventurer a)
    {
        if (NpcsArriveVerified) Guild.GiveStarterKit(a, rng);
        else Guild.Reincarnate(a);
        guild.GiveArrivalKit(a);
    }

    public static Vector3 CrystalStandSpot(int seed)
    {
        Vector3 toRoom = GuildHall.Circle - GuildHall.CrystalSpot;
        toRoom.y = 0f;
        float yaw = (seed & 0x7fffffff) % (CrystalStandSpread * 2 + 1) - CrystalStandSpread;
        return GuildHall.CrystalSpot + Quaternion.Euler(0f, yaw, 0f) * toRoom.normalized * CrystalStandDistance + Vector3.up; // an NPC's root is 1 m up
    }

    public bool VerifyAtCrystal(AdventurerNpc npc)
    {
        if (!Guild.VerifyClass(npc.Data, rng)) return false;
        Log(Loc.IsEnglish
            ? $"{npc.Data.ShownName} verified their class at the crystal: {DisplayText.Of(npc.Data.Class)}"
            : $"{npc.Data.ShownName} verifica su clase en el cristal: {DisplayText.Of(npc.Data.Class)}", LogTab.Town, npc.Data);
        return true;
    }

    // The player appears on the summoning circle, looking at the crystal.
    void PlaceAtSummoningCircle()
    {
        if (!player) return;
        Vector3 look = GuildHall.CrystalSpot - Circle;
        look.y = 0f;
        player.enabled = false;
        player.transform.SetPositionAndRotation(Circle + new Vector3(0f, 1.1f, 0f), look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity);
        player.enabled = true;
        pitch = 0f;
        if (cam) cam.localEulerAngles = Vector3.zero;
        prevPlayerPos = player.transform.position;
    }

    // ---- The player at the crystal -----------------------------------------------------------------------------------

    float CrystalDistance
    {
        get
        {
            Vector3 d = GuildHall.CrystalSpot - player.transform.position;
            d.y = 0f;
            return d.magnitude;
        }
    }

    bool AtClassCrystal => guild != null && guild.ClassPending && GuildHall.HasCrystalPlaced && !building && player && CrystalDistance <= ClassCrystalReach && Facing(GuildHall.CrystalSpot);

    bool ClassMenuOpen(Keyboard keyboard)
    {
        if (showClassMenu)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (classPage == ClassPage.Confirm) classPage = ClassPage.Classes;
                else CloseClassMenu();
            }
            return true;
        }
        if (!AtClassCrystal || !keyboard.eKey.wasPressedThisFrame) return false;
        OpenClassMenu();
        return true;
    }

    void OpenClassMenu()
    {
        if (guild == null || !guild.ClassPending) return;
        showClassMenu = true;
        classPage = ClassPage.Classes;
        classPick = AdventurerClass.Warrior;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ConfirmClass()
    {
        if (!guild.ChooseClass(classPick)) return;
        classPage = ClassPage.Stats;
        string name = string.IsNullOrEmpty(guild.PlayerShownName)
            ? guild.PlayerLook?.Name ?? Loc.T("El Jefe", "The Guildmaster")
            : guild.PlayerShownName;
        Log(Loc.IsEnglish
            ? $"{name} verified their class at the crystal: {DisplayText.Of(classPick)}"
            : $"{name} verifica su clase en el cristal: {DisplayText.Of(classPick)}");
        Save();
    }

    void CloseClassMenu()
    {
        if (!showClassMenu) return;
        showClassMenu = false;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
        if (guild.ClassPending) return;
        NotifyTutorialClassVerified();
        SummonUpToCapacity(); // the others start arriving once arrivals are released
        ShowFloatingNote(Loc.IsEnglish
            ? $"Class verified: {DisplayText.Of(guild.PlayerClass)}. Your weapon is equipped (Tab)."
            : $"Clase verificada: {DisplayText.Of(guild.PlayerClass)}. Tu arma ya está en tu equipo (Tab).");
        Save();
    }

    // ---- Drawing -----------------------------------------------------------------------------------------------------

    void EnsureClassStyles()
    {
        if (classNameStyle != null && classStylesVersion == UiTheme.Version) return;
        classStylesVersion = UiTheme.Version;
        float s = UiTheme.Scale;
        classTextStyle = new GUIStyle(UiTheme.WindowText) { alignment = TextAnchor.MiddleLeft, wordWrap = true };
        classSmallStyle = new GUIStyle(UiTheme.WindowSmall) { alignment = TextAnchor.MiddleLeft, wordWrap = true };
        classCentreStyle = new GUIStyle(classTextStyle) { alignment = TextAnchor.MiddleCenter };
        classAccentStyle = new GUIStyle(classTextStyle) { fontStyle = FontStyle.Bold };
        classNameStyle = new GUIStyle(classAccentStyle) { fontSize = Mathf.RoundToInt(30f * s), wordWrap = false };
        SetInventoryStyleTextColor(classAccentStyle, UiTheme.AccentColor);
        SetInventoryStyleTextColor(classNameStyle, UiTheme.AccentColor);
        classBigCentreStyle = new GUIStyle(classNameStyle) { alignment = TextAnchor.MiddleCenter };
    }

    void DrawClassTutorial()
    {
        if (guild == null || !guild.ClassPending || BossTutorialActive || !player || showClassMenu || showPause || showInventoryMenu || showBossMenu
            || showStorageMenu || showShowcaseMenu || openShop != null || MapOpen || ReturnSummaryOpen || OpenedPanel != Panel.None) return;
        EnsureClassStyles();
        float s = UiTheme.Scale;
        float w = Mathf.Min(ClassTutorialWidth * s, Screen.width - 40f), h = 86f * s, pad = 12f * s;
        var box = new Rect((Screen.width - w) * 0.5f, ClassTutorialTop * s, w, h);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        float x = box.x + pad, inner = w - pad * 2f;
        UiTheme.FitLabel(new Rect(x, box.y + 6f * s, inner, 24f * s),
            Loc.T("[ Tutorial ] Acabas de reencarnar y todavía no tienes clase.", "[ Tutorial ] You have just reincarnated and have no class yet."),
            classAccentStyle);
        UiTheme.FitLabel(new Rect(x, box.y + 32f * s, inner, h - 38f * s),
            (building ? Loc.T("Aprieta B para dejar de construir. ", "Press B to stop building. ") : "") + Loc.T("Ve al Cristal de vocación, el que brilla junto al círculo, y aprieta E para verificarla.", "Walk up to the Vocation Crystal glowing beside the circle and press E to verify it."),
            classTextStyle);

        var view = cam ? cam.GetComponent<Camera>() : null;
        if (!view || AtClassCrystal) return;
        Vector3 at = view.WorldToScreenPoint(GuildHall.CrystalSpot + Vector3.up * CrystalMarkerHeight);
        float mw = 240f * s, mh = 44f * s;
        // Behind the camera the projection is mirrored: the marker goes to the bottom edge, on the side to turn to.
        float mx = at.z > 0f ? at.x : Screen.width - at.x, my = at.z > 0f ? Screen.height - at.y : Screen.height;
        var marker = new Rect(Mathf.Clamp(mx - mw * 0.5f, 8f, Screen.width - mw - 8f), Mathf.Clamp(my - mh, box.yMax + 8f, Screen.height - mh - 60f * s), mw, mh);
        GUI.Box(marker, GUIContent.none, UiTheme.Window);
        UiTheme.FitLabel(marker, Loc.IsEnglish ? $"▼ Vocation Crystal · {CrystalDistance:0}m" : $"▼ Cristal de vocación · {CrystalDistance:0} m", classCentreStyle);
    }

    void DrawClassMenu()
    {
        if (!showClassMenu || showPause) return;
        EnsureClassStyles();
        DrawSolidRect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.65f));
        float s = UiTheme.Scale;
        var (width, height) = classPage switch
        {
            ClassPage.Classes => (ClassMenuWidth, ClassMenuHeight),
            ClassPage.Confirm => (ClassConfirmWidth, ClassConfirmHeight),
            _ => (ClassStatsWidth, ClassStatsHeight),
        };
        float w = Mathf.Min(width * s, Screen.width - 32f), h = Mathf.Min(height * s, Screen.height - 32f);
        var window = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.Box(window, GUIContent.none, UiTheme.Window);
        GUI.Box(window, GUIContent.none, UiTheme.Window); // twice: the theme's window is see-through and this one holds a lot of text
        float pad = 18f * s;
        var inner = new Rect(window.x + pad, window.y + pad, w - pad * 2f, h - pad * 2f);
        if (classPage == ClassPage.Classes) DrawClassList(inner, s);
        else if (classPage == ClassPage.Confirm) DrawClassConfirm(inner, s);
        else DrawClassStats(inner, s);
    }

    void DrawClassList(Rect r, float s)
    {
        float gap = 8f * s;
        UiTheme.FitLabel(new Rect(r.x, r.y, r.width, 28f * s), Loc.T("[ Cristal de vocación ] Elige tu clase", "[ Vocation Crystal ] Choose your class"), UiTheme.WindowTitle);
        UiTheme.FitLabel(new Rect(r.x, r.y + 30f * s, r.width, 22f * s),
            Loc.T("Es para toda la vida: más adelante solo vas a elegir una vía dentro de ella.", "Your choice is permanent — later you will specialize within it."), classSmallStyle);
        float top = r.y + 60f * s;

        float listW = ClassListWidth * s;
        float buttonH = Mathf.Min(ClassListButtonHeight * s, (r.yMax - top - gap * 7f) / 8f);
        for (int i = 0; i < 8; i++)
        {
            var c = (AdventurerClass)i;
            var button = new Rect(r.x, top + i * (buttonH + gap), listW, buttonH);
            if (c == classPick) DrawSolidRect(button, ClassHighlight(0.35f));
            if (UiTheme.FitButton(button, DisplayText.Of(c), UiTheme.Button)) classPick = c;
            if (c == classPick) DrawRectOutline(button, UiTheme.AccentColor, 2f);
        }

        float x = r.x + listW + 20f * s, w = r.xMax - x, y = top;
        UiTheme.FitLabel(new Rect(x, y, w, 38f * s), DisplayText.Of(classPick), classNameStyle);
        y += 40f * s;
        UiTheme.FitLabel(new Rect(x, y, w, 22f * s), Loc.IsEnglish ? $"Weapon: {DisplayText.ClassWeapon(classPick)}" : $"Arma: {DisplayText.ClassWeapon(classPick)}", classTextStyle);
        y += 24f * s;
        UiTheme.FitLabel(new Rect(x, y, w, 22f * s), DisplayText.ClassRole(classPick), classTextStyle);
        y += 28f * s;

        var advice = new Rect(x, y, w, 56f * s);
        DrawSolidRect(advice, ClassHighlight(0.16f));
        DrawRectOutline(advice, UiTheme.BorderColor, 1f);
        UiTheme.FitLabel(new Rect(x + gap, y + 3f * s, w - gap * 2f, 22f * s), Loc.T("Recomendación de estadísticas a subir", "Recommended stats to raise"), classSmallStyle);
        var (first, second) = ClassGuide.Advice[(int)classPick];
        UiTheme.FitLabel(new Rect(x + gap, y + 26f * s, w - gap * 2f, 26f * s),
            Loc.IsEnglish ? $"1st {StatList(first)}        2nd {StatList(second)}" : $"1.º {StatList(first)}        2.º {StatList(second)}",
            classAccentStyle);
        y += advice.height + gap;

        UiTheme.FitLabel(new Rect(x, y, w, 22f * s),
            Loc.T("Habilidades: la 1.ª ya es tuya; en los niveles 3, 6 y 10 eliges una de las del medio; la Definitiva llega al 15",
                  "Skills: your 1st is unlocked now; at levels 3, 6, and 10 you pick from the middle tier; Ultimate unlocks at 15"),
            classSmallStyle);
        y += 24f * s;
        float footer = 96f * s;
        var skills = DuelRules.Skills(classPick);
        float rowH = (r.yMax - footer - y) / skills.Length;
        float levelW = 52f * s, nameW = Mathf.Min(200f * s, w * 0.32f);
        for (int i = 0; i < skills.Length; i++, y += rowH)
        {
            var row = new Rect(x, y, w, rowH - 3f * s);
            DrawSolidRect(row, ClassHighlight(i % 2 == 0 ? 0.10f : 0.05f));
            UiTheme.FitLabel(new Rect(x + gap, row.y, levelW, row.height),
                i > 0 && i < skills.Length - 1 ? Loc.T("A elegir", "Choice") : (Loc.IsEnglish ? $"Lv {skills[i].Level}" : $"Nv {skills[i].Level}"),
                classSmallStyle);
            UiTheme.FitLabel(new Rect(x + gap + levelW, row.y, nameW, row.height), DisplayText.Skill(skills[i]), classAccentStyle);
            float dx = x + gap * 2f + levelW + nameW;
            UiTheme.FitLabel(new Rect(dx, row.y, x + w - dx - gap, row.height), DisplayText.SkillBlurb(skills[i]), classTextStyle);
        }

        y = r.yMax - footer + 4f * s;
        var stats = guild.PlayerStats;
        var sample = StatRules.Suggested(classPick, stats.Level);
        string shares = string.Join(" · ", StatTuning.ClassShares[(int)classPick].Select(p => $"{DisplayText.Of(p.stat)} {sample[p.stat]}"));
        UiTheme.FitLabel(new Rect(x, y, w, 40f * s),
            Loc.IsEnglish
                ? $"Starting base: all seven at {StatTuning.StatStart} plus {StatRules.PointsAt(stats.Level)} points to spend (cap {stats.Cap}). "
                  + $"Typical build: {shares} (HP {StatRules.MaxHealth(sample):0} · stamina {StatRules.MaxStamina(sample):0} · mana {StatRules.MaxMana(sample):0})."
                : $"De partida: las siete en {StatTuning.StatStart} y {StatRules.PointsAt(stats.Level)} puntos para repartir (tope {stats.Cap}). "
                  + $"Reparto típico: {shares} (vida {StatRules.MaxHealth(sample):0} · resistencia {StatRules.MaxStamina(sample):0} · maná {StatRules.MaxMana(sample):0}).",
            classSmallStyle);
        float chooseW = Mathf.Min(260f * s, w);
        if (UiTheme.FitButton(new Rect(r.xMax - chooseW, r.yMax - 44f * s, chooseW, 44f * s), Loc.T("Elegir esta clase", "Choose this class"), UiTheme.Button)) classPage = ClassPage.Confirm;
        UiTheme.FitLabel(new Rect(x, r.yMax - 34f * s, w - chooseW - gap, 24f * s), Loc.T("Esc: pensarlo un rato más", "Esc: think it over"), classSmallStyle);
    }

    void DrawClassConfirm(Rect r, float s)
    {
        UiTheme.FitLabel(new Rect(r.x, r.y, r.width, 40f * s), Loc.T("¿Seguro? La clase no se puede cambiar", "Are you sure? Class cannot be changed later"), classCentreStyle);
        UiTheme.FitLabel(new Rect(r.x, r.y + 52f * s, r.width, 44f * s), DisplayText.Of(classPick), classBigCentreStyle);
        float h = 46f * s, w = (r.width - 12f * s) * 0.5f;
        if (UiTheme.FitButton(new Rect(r.x, r.yMax - h, w, h), Loc.T("Sí, esta es mi clase", "Yes, claim this class"), UiTheme.Button)) ConfirmClass();
        if (UiTheme.FitButton(new Rect(r.xMax - w, r.yMax - h, w, h), Loc.T("No, volver", "No, go back"), UiTheme.Button)) classPage = ClassPage.Classes;
    }

    void DrawClassStats(Rect r, float s)
    {
        var stats = guild.PlayerStats;
        float gap = 8f * s;
        UiTheme.FitLabel(new Rect(r.x, r.y, r.width, 28f * s),
            Loc.IsEnglish ? $"[ Starting Attributes ] {DisplayText.Of(guild.PlayerClass)}" : $"[ Tus primeros puntos ] {DisplayText.Of(guild.PlayerClass)}",
            UiTheme.WindowTitle);
        GUI.Label(new Rect(r.x, r.y + 30f * s, r.width, 48f * s), DisplayText.ClassAbout(guild.PlayerClass), classTextStyle); // two lines at full size
        var (first, second) = ClassGuide.Advice[(int)guild.PlayerClass];
        UiTheme.FitLabel(new Rect(r.x, r.y + 80f * s, r.width, 24f * s),
            Loc.IsEnglish
                ? $"Recommended: 1st {StatList(first)} · 2nd {StatList(second)}. Only a suggestion — spend points as you wish."
                : $"Recomendado: 1.º {StatList(first)} · 2.º {StatList(second)}. Es solo un consejo: reparte como quieras.",
            classTextStyle);
        UiTheme.FitLabel(new Rect(r.x, r.y + 108f * s, r.width, 26f * s),
            Loc.IsEnglish
                ? $"{SpanishText.Count(stats.Unspent, "point", "points")} left · max per attribute {stats.Cap}"
                : $"{(stats.Unspent == 1 ? "Queda" : "Quedan")} {SpanishText.Count(stats.Unspent, "punto", "puntos")} · máximo por estadística {stats.Cap}",
            classAccentStyle);
        float y = r.y + 140f * s, footer = 90f * s;
        float rowH = (r.yMax - footer - y) / StatBlock.Count;
        float nameW = 140f * s, tagW = 42f * s, btn = Mathf.Min(34f * s, rowH - 4f * s), valueW = 44f * s;
        for (int i = 0; i < StatBlock.Count; i++, y += rowH)
        {
            var stat = (Stat)i;
            var row = new Rect(r.x, y, r.width, rowH - 3f * s);
            string tag = first.Contains(stat) ? Loc.T("1.º", "1st") : second.Contains(stat) ? Loc.T("2.º", "2nd") : null;
            DrawSolidRect(row, ClassHighlight(tag != null ? 0.18f : 0.06f));
            UiTheme.FitLabel(new Rect(row.x + gap, row.y, nameW, row.height), DisplayText.Of(stat), classAccentStyle);
            if (tag != null) UiTheme.FitLabel(new Rect(row.x + gap + nameW, row.y, tagW, row.height), tag, classAccentStyle);
            float bx = row.xMax - gap - btn * 2f - valueW, by = row.y + (row.height - btn) * 0.5f;
            float dx = row.x + gap * 2f + nameW + tagW;
            UiTheme.FitLabel(new Rect(dx, row.y, bx - dx - gap, row.height), StatShortEffect(stat), classSmallStyle);
            GUI.enabled = stats.CanRefund(stat);
            if (GUI.Button(new Rect(bx, by, btn, btn), "−", UiTheme.Button)) stats.Refund(stat);
            GUI.enabled = true;
            UiTheme.FitLabel(new Rect(bx + btn, row.y, valueW, row.height), stats[stat].ToString(), classCentreStyle);
            GUI.enabled = stats.CanSpend(stat);
            if (GUI.Button(new Rect(bx + btn + valueW, by, btn, btn), "+", UiTheme.Button)) stats.Spend(stat);
            GUI.enabled = true;
        }
        y = r.yMax - footer + 6f * s;
        UiTheme.FitLabel(new Rect(r.x, y, r.width, 24f * s),
            Loc.IsEnglish
                ? $"HP {StatRules.MaxHealth(stats):0} · stamina {StatRules.MaxStamina(stats):0} · mana {StatRules.MaxMana(stats):0}"
                : $"Vida {StatRules.MaxHealth(stats):0} · resistencia {StatRules.MaxStamina(stats):0} · maná {StatRules.MaxMana(stats):0}",
            classTextStyle);
        float doneW = 200f * s;
        UiTheme.FitLabel(new Rect(r.x, r.yMax - 44f * s, r.width - doneW - gap, 44f * s),
            Loc.T("Los puntos que sobren se reparten después en Atributos (Tab).", "Unspent points can be assigned anytime in Attributes (Tab)."),
            classSmallStyle);
        if (UiTheme.FitButton(new Rect(r.xMax - doneW, r.yMax - 44f * s, doneW, 44f * s), Loc.T("Listo", "Done"), UiTheme.Button)) CloseClassMenu();
    }

    static string StatList(Stat[] stats) => string.Join(Loc.T(" o ", " or "), stats.Select(DisplayText.Of));

    static Color ClassHighlight(float alpha)
    {
        var c = UiTheme.AccentColor;
        c.a = alpha;
        return c;
    }
}
