using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Boss new-game step between the character creator and reincarnation (author, 2026-11-25):
// lets the Boss name their guild, choose the mode (normal or hardcore, fixed for good) and one of the five kingdoms
// (capital, description, sale tax, pro and con)
// while the world stays hidden and paused. Adventurer mode skips this menu and joins the guild's kingdom directly.
public partial class GuildBootstrap
{
    const float KingdomMenuWidth = 940f;
    const float KingdomMenuHeight = 580f;
    const float KingdomListWidth = 220f;
    const float KingdomListButtonHeight = 46f;
    const float KingdomNameLabelWidth = 160f;
    const float KingdomNameFieldHeight = 34f;
    const float KingdomModeButtonWidth = 170f;
    const float KingdomCrestSize = 92f, KingdomCrestButtonWidth = 150f;
    const int KingdomCrestPixels = 192;
    const float KingdomConfirmButtonWidth = 200f;
    const float KingdomBackButtonWidth = 130f;
    const float KingdomFooterButtonHeight = 44f;

    bool showKingdomMenu;
    CharacterLook pendingBossLook;
    KingdomId kingdomPick = KingdomId.Corvenna;
    string draftGuildName = Guild.DefaultGuildName;
    bool draftHardcore;
    GUIStyle kingdomNameFieldStyle;
    int kingdomFieldStyleVersion = -1;

    GUIStyle KingdomNameFieldStyle()
    {
        if (kingdomNameFieldStyle != null && kingdomFieldStyleVersion == UiTheme.Version) return kingdomNameFieldStyle;
        kingdomFieldStyleVersion = UiTheme.Version;
        kingdomNameFieldStyle = new GUIStyle(UiTheme.Window)
        {
            wordWrap = false,
            richText = false,
            clipping = TextClipping.Clip,
            alignment = TextAnchor.MiddleLeft,
        };
        return kingdomNameFieldStyle;
    }

    public bool KingdomMenuShown => showKingdomMenu;

    // Test hooks for the Boss name and kingdom menu.
    public void SelectKingdomForTest(KingdomId kingdom)
    {
        if (Kingdoms.IsPlayable(kingdom)) kingdomPick = kingdom;
    }

    public void SetGuildNameForTest(string name) =>
        draftGuildName = name ?? "";

    public void SelectHardcoreForTest(bool hardcore) => draftHardcore = hardcore;

    public void ConfirmKingdomForTest() => ConfirmKingdomChoice();

    void OpenKingdomMenu(CharacterLook look)
    {
        pendingBossLook = look;
        showKingdomMenu = true;
        kingdomPick = Kingdoms.IsPlayable(kingdomPick) ? kingdomPick : KingdomId.Corvenna;
        if (string.IsNullOrWhiteSpace(draftGuildName))
            draftGuildName = Guild.DefaultGuildName;
        draftCrest ??= Crest.Random(crestRng);
        showCrestEditor = false;
        Paused = true;
        if (Time.timeScale > 0f) savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        HideWorldForMainMenu();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ReturnFromKingdomMenuToCreator()
    {
        showKingdomMenu = false;
        showCrestEditor = false;
        showCreator = true;
        if (pendingBossLook != null && draftLook == null)
            draftLook = pendingBossLook;
        BuildCreatorStage();
    }

    void ConfirmKingdomChoice()
    {
        if (!showKingdomMenu || pendingBossLook == null) return;
        string trimmed = draftGuildName?.Trim() ?? "";
        if (trimmed.Length == 0) return;

        var look = pendingBossLook;
        var chosenKingdom = Kingdoms.IsPlayable(kingdomPick) ? kingdomPick : KingdomId.Corvenna;
        string finalGuildName = Guild.NormalizeName(trimmed);
        showKingdomMenu = false;
        pendingBossLook = null;
        bool hardcore = draftHardcore;
        draftHardcore = false;
        bool streamer = NewGameAsStreamer;
        var crest = draftCrest;
        draftCrest = null;
        showCrestEditor = false;
        StartNewWorld(look, adventurer: false, kingdom: chosenKingdom, guildName: finalGuildName, hardcore: hardcore, crest: crest, streamer: streamer);
    }

    void StartNewWorld(CharacterLook finalLook, bool adventurer, KingdomId kingdom, string guildName, bool hardcore = false, Crest crest = null, bool streamer = false)
    {
        // Always start a fresh guild on day 1 morning when confirming a new character, never keeping the boot guild.
        NewGame(holdArrivals: !adventurer, kingdom: kingdom, guildName: guildName, startBossTutorial: !adventurer && !SkipTutorialForTest, // an adventurer joins a guild that already has people
            hardcore: hardcore, crest: crest, streamer: streamer);
        PlaceAtSummoningCircle(); // where the reincarnated arrive
        if (adventurer) BecomeAdventurer(finalLook); // before the body: the avatar stands where the player will
        guild.AwaitClassChoice(); // no class and empty hands until the vocation crystal
        NewGameAsAdventurer = NewGameAsStreamer = false; // the menu button chooses it again each time; a new game from the pause menu is the Boss's

        guild.PlayerLook = finalLook;
        SpawnPlayerBody();
        loadedFromSave = true;
        DestroyCreatorStage();
        CloseMainMenuAndResume();
        Save();
    }

    void HandleKingdomMenuInput(Keyboard keyboard)
    {
        if (!keyboard.escapeKey.wasPressedThisFrame) return;
        if (GUIUtility.keyboardControl != 0) GUIUtility.keyboardControl = 0; // the first Esc only leaves the text field, so the typed name stays
        else if (showCrestEditor) CloseCrestEditor(false);
        else ReturnFromKingdomMenuToCreator();
    }

    static string KingdomName(KingdomInfo info) => Loc.IsEnglish && info.Id switch
    {
        KingdomId.None => "Unaligned",
        KingdomId.Ondar => "League of Ondar",
        _ => info.Name,
    } is string en ? en : info.Name;

    static string KingdomCapital(KingdomInfo info) => Loc.IsEnglish && info.Id == KingdomId.Ascuria ? "Black Ash" : info.Capital;

    static string KingdomDescription(KingdomInfo info) => Loc.IsEnglish
        ? info.Id switch
        {
            KingdomId.Corvenna => "The grain kingdom: rolling plains, rivers, and strictly regulated guilds along the human frontier.",
            KingdomId.Marhold => "The stone kingdom: mountain strongholds, rich mines, and a martial monarchy.",
            KingdomId.Ondar => "The sea kingdom: bustling port cities built on low taxes and maritime trade.",
            KingdomId.Selvarda => "The forest kingdom: endless timber, ancient shrines, and organic stonework.",
            KingdomId.Ascuria => "The demon realm: volcanic badlands ruled by the Demon King, where strength commands respect.",
            _ => "Independent guild with no royal charter (baseline rules).",
        }
        : info.Description;

    static string KingdomProText(KingdomInfo info) => Loc.IsEnglish
        ? info.Id switch
        {
            KingdomId.Corvenna => "More contracts on the board, refreshed more often (+30%).",
            KingdomId.Marhold => "Ore veins yield ore more frequently (+25% chance).",
            KingdomId.Ondar => "Merchant caravan visits twice weekly (Mon & Fri), plus more tourists (coming soon).",
            KingdomId.Selvarda => "Furniture and guild construction cost 20% less.",
            KingdomId.Ascuria => "+15% combat experience.",
            _ => "No kingdom bonuses.",
        }
        : info.ProText;

    static string KingdomConText(KingdomInfo info) => Loc.IsEnglish
        ? info.Id switch
        {
            KingdomId.Corvenna => "Contracts and dungeons pay 15% less.",
            KingdomId.Marhold => "Trees yield 20% less timber.",
            KingdomId.Ondar => "Loans carry +3% higher interest and your sales pay 10% less.",
            KingdomId.Selvarda => "Ore veins yield ore 10% less often.",
            KingdomId.Ascuria => "Enemies have 10% more health.",
            _ => "No kingdom drawbacks.",
        }
        : info.ConText;

    void DrawKingdomMenu()
    {
        if (!showKingdomMenu) return;
        if (showCrestEditor)
        {
            DrawCrestEditor();
            return;
        }
        EnsureClassStyles();

        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), MainMenuBackdropTex());

        float s = UiTheme.Scale;
        float w = Mathf.Min(KingdomMenuWidth * s, Screen.width - 32f);
        float h = Mathf.Min(KingdomMenuHeight * s, Screen.height - 32f);
        var window = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.Box(window, GUIContent.none, UiTheme.Window);
        GUI.Box(window, GUIContent.none, UiTheme.Window); // twice: same legibility treatment as the class menu
        UiTheme.Corners(window);

        float pad = 18f * s;
        float gap = 8f * s;
        var r = new Rect(window.x + pad, window.y + pad, w - pad * 2f, h - pad * 2f);

        // The crest at the left of the heading and the name.
        float crestSide = KingdomCrestSize * s, headX = r.x + crestSide + 14f * s, headW = r.xMax - headX;
        if (draftCrest != null && Event.current.type == EventType.Repaint)
            GUI.DrawTexture(new Rect(r.x, r.y, crestSide, crestSide), CrestArt.Shield(draftCrest, KingdomCrestPixels), ScaleMode.ScaleToFit);
        UiTheme.FitLabel(new Rect(headX, r.y, headW, 28f * s), Loc.T("[ Fundación del gremio ] Elige nombre, escudo y reino", "[ Guild Charter ] Choose name, crest & kingdom"), UiTheme.WindowTitle);
        UiTheme.FitLabel(new Rect(headX, r.y + 30f * s, headW, 22f * s),
            Loc.T("Tu gremio nacerá en el reino que elijas y seguirá sus leyes, impuestos y ventajas.", "Your guild will take root in the chosen realm under its laws, taxes, and traits."), classSmallStyle);

        // Guild name row.
        float nameY = r.y + 60f * s;
        float nameH = KingdomNameFieldHeight * s;
        float nameLabelW = Mathf.Min(KingdomNameLabelWidth * s, headW * 0.24f);
        UiTheme.FitLabel(new Rect(headX, nameY, nameLabelW, nameH), Loc.T("Nombre del gremio", "Guild name"), classAccentStyle);
        float fieldX = headX + nameLabelW + gap;
        float modeW = Mathf.Min(KingdomModeButtonWidth * s, headW * 0.24f);
        float crestButtonW = Mathf.Min(KingdomCrestButtonWidth * s, headW * 0.22f);
        float fieldW = Mathf.Max(120f, r.xMax - fieldX - modeW - crestButtonW - gap * 2f);
        if (UiTheme.FitButton(new Rect(r.xMax - modeW - gap - crestButtonW, nameY, crestButtonW, nameH), Loc.T("Editar escudo", "Edit crest"), UiTheme.Button))
        {
            OpenCrestEditor();
            return;
        }
        if (UiTheme.FitButton(new Rect(r.xMax - modeW, nameY, modeW, nameH), draftHardcore ? Loc.T("Modo: Hardcore", "Mode: Hardcore") : Loc.T("Modo: Normal", "Mode: Normal"), UiTheme.Button))
            draftHardcore = !draftHardcore;
        string editedName = GUI.TextField(new Rect(fieldX, nameY, fieldW, nameH), draftGuildName ?? "", Guild.MaxGuildNameLength, KingdomNameFieldStyle());
        if (editedName != draftGuildName)
            draftGuildName = editedName.Length > Guild.MaxGuildNameLength ? editedName.Substring(0, Guild.MaxGuildNameLength) : editedName;

        // Body: left kingdom list, right selected kingdom details.
        float bodyTop = nameY + nameH + 14f * s;
        float footerH = KingdomFooterButtonHeight * s;
        float bodyBottom = r.yMax - footerH - 12f * s;
        float bodyH = Mathf.Max(180f, bodyBottom - bodyTop);

        var playable = Kingdoms.Playable;
        float listW = Mathf.Min(KingdomListWidth * s, r.width * 0.32f);
        float buttonH = Mathf.Min(KingdomListButtonHeight * s, (bodyH - gap * (playable.Count - 1)) / playable.Count);
        for (int i = 0; i < playable.Count; i++)
        {
            var entry = playable[i];
            var buttonRect = new Rect(r.x, bodyTop + i * (buttonH + gap), listW, buttonH);
            bool selected = entry.Id == kingdomPick;
            if (selected) DrawSolidRect(buttonRect, ClassHighlight(0.35f));
            if (UiTheme.FitButton(buttonRect, KingdomName(entry), UiTheme.Button)) kingdomPick = entry.Id;
            if (selected) DrawRectOutline(buttonRect, UiTheme.AccentColor, 2f);
        }

        var info = Kingdoms.Of(kingdomPick);
        float dx = r.x + listW + 20f * s;
        float dw = Mathf.Max(160f, r.xMax - dx);
        float y = bodyTop;

        UiTheme.FitLabel(new Rect(dx, y, dw, 38f * s), KingdomName(info), classNameStyle);
        y += 40f * s;

        int saleTaxPercent = Mathf.RoundToInt((float)(info.SaleTax * 100.0));
        UiTheme.FitLabel(new Rect(dx, y, dw, 24f * s),
            Loc.IsEnglish
                ? $"Capital: {KingdomCapital(info)}   ·   Sales tax: {saleTaxPercent}%"
                : $"Capital: {info.Capital}   ·   Impuesto de venta: {saleTaxPercent} %",
            classAccentStyle);
        y += 28f * s;

        float descH = Mathf.Min(64f * s, Mathf.Max(42f * s, (bodyBottom - y) * 0.30f));
        UiTheme.FitLabel(new Rect(dx, y, dw, descH), KingdomDescription(info), classTextStyle);
        y += descH + gap;

        float cardsAvail = Mathf.Max(90f, bodyBottom - y);
        float cardH = (cardsAvail - gap) * 0.5f;

        // Pro card.
        var proRect = new Rect(dx, y, dw, cardH);
        DrawSolidRect(proRect, ClassHighlight(0.16f));
        DrawRectOutline(proRect, UiTheme.BorderColor, 1f);
        UiTheme.FitLabel(new Rect(dx + gap, proRect.y + 4f * s, dw - gap * 2f, 22f * s), Loc.T("Ventaja", "Strength"), classAccentStyle);
        UiTheme.FitLabel(new Rect(dx + gap, proRect.y + 26f * s, dw - gap * 2f, Mathf.Max(20f, proRect.height - 30f * s)), KingdomProText(info), classTextStyle);

        // Con card.
        var conRect = new Rect(dx, proRect.yMax + gap, dw, cardH);
        Color conTint = UiTheme.WarningColor;
        conTint.a = 0.14f;
        DrawSolidRect(conRect, conTint);
        DrawRectOutline(conRect, UiTheme.BorderColor, 1f);
        UiTheme.FitLabel(new Rect(dx + gap, conRect.y + 4f * s, dw - gap * 2f, 22f * s), Loc.T("Desventaja", "Drawback"), classAccentStyle);
        UiTheme.FitLabel(new Rect(dx + gap, conRect.y + 26f * s, dw - gap * 2f, Mathf.Max(20f, conRect.height - 30f * s)), KingdomConText(info), classTextStyle);

        // Footer: back button, hint and "Reencarnar" button.
        float footerY = r.yMax - footerH;
        float backW = Mathf.Min(KingdomBackButtonWidth * s, r.width * 0.25f);
        float confirmW = Mathf.Min(KingdomConfirmButtonWidth * s, r.width * 0.35f);
        if (UiTheme.FitButton(new Rect(r.x, footerY, backW, footerH), Loc.T("Volver", "Back"), UiTheme.Button))
            ReturnFromKingdomMenuToCreator();

        bool hasGuildName = !string.IsNullOrWhiteSpace(draftGuildName);
        float hintX = r.x + backW + gap;
        float hintW = Mathf.Max(0f, r.xMax - confirmW - gap - hintX);
        if (hintW > 40f)
        {
            string modeText = draftHardcore
                ? Loc.T("Hardcore: quien caiga en combate puede morir para siempre.", "Hardcore: fallen adventurers can die permanently.")
                : Loc.T("Normal: nadie muere para siempre.", "Normal: no one dies permanently.");
            string hintText = hasGuildName
                ? $"{modeText} {Loc.T("El modo no se puede cambiar.", "Mode cannot be changed later.")}"
                : Loc.T("Escribe un nombre para el gremio", "Enter a name for your guild");
            UiTheme.FitLabel(new Rect(hintX, footerY, hintW, footerH), hintText, classSmallStyle);
        }

        var confirmRect = new Rect(r.xMax - confirmW, footerY, confirmW, footerH);
        string reincarnateLabel = Loc.T("Reencarnar", "Reincarnate");
        if (hasGuildName)
        {
            if (UiTheme.FitButton(confirmRect, reincarnateLabel, UiTheme.Button))
                ConfirmKingdomChoice();
        }
        else
        {
            UiTheme.FitButton(confirmRect, reincarnateLabel, UiTheme.ButtonOff);
        }
    }
}
