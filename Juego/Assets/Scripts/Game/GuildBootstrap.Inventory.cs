// Manual check:
// 1. Open the dev panel with Shift + F3, go to the Números tab and click "Dar equipo de prueba" to populate the backpack.
// 2. Press Tab to open the inventory window and verify the Boss name title, info block, WoW-style slots, 3D preview, Combate/Civil toggle, stats box and bottom tabs.
// 3. Hover equipped slots, disabled accessory slots, backpack cells and stat rows to check icon placeholders, rarity borders, comparison diffs and tooltips.
// 4. Left-click to select, right-click or double-click to equip/unequip (Shift+right-click for off hand), and test bag-full error.
// 5. Switch to Casa to check the live guild exterior preview, and switch to Clan / Montura / Mascota for the coming-soon notes.
// 6. Stand at the storage stand or shop counter to test "Guardar en almacén" under the backpack.
using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Boss personal inventory window opened with Tab without pausing the simulation.
public partial class GuildBootstrap
{
    const float InventoryMenuWidth = 1040f;
    const float InventoryMenuHeight = 640f;
    const float InventoryScreenMargin = 40f;
    Rect inventoryArea; // where the window was last drawn
    const float InventoryHudGap = 6f; // between the window and the top sign, and the item bar
    const float InventoryDoubleClickSeconds = 0.35f;
    const float InventoryErrorSeconds = 3f;
    const float InventorySectionGap = 14f;
    const float InventoryColGap = 10f;
    const float InventoryRowGap = 6f;
    const float InventorySmallGap = 4f;
    const float InventoryTitleHeight = 28f;
    const float InventoryTabBarHeight = 28f;
    const float InventorySectionHeaderHeight = 20f;
    const float InventoryInfoRowHeight = 18f;
    const float InventoryInfoPadH = 8f;
    const float InventoryInfoPadV = 5f;
    const float InventoryInfoLeftLabelWidth = 96f;
    const float InventoryInfoRightLabelWidth = 58f;
    const float InventorySlotSize = 54f;
    const float InventorySlotGap = 7f;
    const float InventorySlotMinSize = 28f;
    const float InventoryMinPreviewWidth = 160f;
    const float InventoryIconPadding = 2f;
    const float InventoryCellStripHeight = 14f;
    const float InventoryCellBorderInset = 2f;
    const float InventoryModeToggleHeight = 22f;
    const float InventoryModeToggleWidth = 180f;
    const float InventoryStatsBoxHeight = 104f;
    const float InventoryStatRowHeight = 18f;
    const float InventoryStatsPadH = 8f;
    const float InventoryStatsPadV = 5f;
    const float InventoryStatsHeaderGap = 2f;
    const float InventoryPlaceholderHeadingHeight = 24f;
    const float InventoryPlaceholderDescHeight = 28f;
    const float InventoryBackpackMaxCellSize = 60f;
    const float InventoryBackpackMinCellSize = 24f;
    const float InventoryBackpackCellGap = 5f;
    const float InventoryBackpackGridHeightShare = 0.62f;
    const float InventoryBackpackMinSummaryHeight = 48f;
    const float InventoryErrorLineHeight = 18f;
    const float InventorySelectionBorder = 2f;
    const float InventoryTooltipWidth = 320f;
    const float InventoryTextTooltipWidth = 420f;
    const float InventoryTooltipPadding = 10f;
    const float InventoryTooltipOffset = 14f;
    const float InventoryTooltipBorder = 2.5f;
    const float InventoryTextTooltipBorder = 2f;
    const float InventoryTooltipAlpha = 0.96f;
    const float InventoryTooltipIconSize = 48f;
    const float InventoryTooltipIconGap = 8f;
    const float InventoryTooltipLineGap = 3f;
    const float InventoryTooltipSectionGap = 7f;
    const float InventoryTooltipCompareGap = 8f;
    const float InventoryTooltipDividerHeight = 1f;
    const float InventoryTooltipStatFontSize = 16f;
    const float InventoryTooltipSubheadingFontSize = 11f;
    const float InventoryTooltipHintFontSize = 11f;
    const float InventoryTooltipSocketDiameter = 12f;
    const float InventoryTooltipSocketGap = 5f;
    const int InventorySocketRingTexSize = 24;
    const float InventorySocketRingOuterRadius = 10.5f;
    const float InventorySocketRingInnerRadius = 7.2f;
    const float InventoryPageWidthShare = 596f / 1002f;
    const float InventoryCompareEpsilon = 0.05f;
    const float InventorySidesButtonWidth = 46f; // the "Ambas / Izq. / Der." option beside the Medias slot
    const float InventoryAccessoryPairGap = 28f; // between the Medias group and the Guantes slot
    const float InventorySwatchHeight = 5f; // the crafter's knit colour above a stockings name strip
    const int InventoryCellAbbrevMaxChars = 5;
    const int InventoryCellAbbrevTrimChars = 4;

    static readonly Color InventoryDimColor = new Color(0.70f, 0.74f, 0.78f, 0.75f);
    static readonly Color InventoryPlaceholderActiveTabColor = new Color(0.62f, 0.78f, 0.88f, 0.80f);
    static readonly Color InventoryCellStripColor = new Color(0.04f, 0.06f, 0.10f, 0.82f);
    static readonly Color InventoryErrorColor = new Color(1f, 0.38f, 0.38f, 1f);
    static readonly Color InventoryBetterColor = new Color(0.35f, 0.95f, 0.45f, 1f);
    static readonly Color InventoryWorseColor = new Color(1f, 0.38f, 0.38f, 1f);
    static readonly Color InventoryTooltipDividerColor = new Color(1f, 1f, 1f, 0.16f);
    static readonly Color InventoryTooltipSocketRingColor = new Color(0.70f, 0.74f, 0.78f, 0.55f);
    static readonly Color InventoryDisabledSlotTileColor = new Color(0.05f, 0.08f, 0.13f, 0.72f);
    static readonly Color InventoryDisabledSlotBorderColor = new Color(0.45f, 0.58f, 0.72f, 0.45f);
    static readonly Color InventoryDisabledSlotLabelColor = new Color(0.68f, 0.74f, 0.82f, 0.65f);

    static readonly string[] InventoryModeNames = { "Combate", "Civil" };
    static readonly string[] InventoryModeNamesEn = { "Combat", "Civilian" };
    static readonly string[] InventorySidesLabels = { "Ambas", "Izq.", "Der." }; // the numbers of StockingSides
    static readonly string[] InventorySidesLabelsEn = { "Both", "Left", "Right" };
    static readonly string[] InventoryTuckLabels = { "Afuera", "Dentro" }; // BossGear.TopTuckedIn false, true
    static readonly string[] InventoryTuckLabelsEn = { "Untucked", "Tucked" };
    static readonly InventoryPage[] InventoryTabOrder =
    {
        InventoryPage.State, InventoryPage.Character, InventoryPage.Stats, InventoryPage.Jobs, InventoryPage.Skills,
        InventoryPage.Bestiary, InventoryPage.Expression, InventoryPage.Clan, InventoryPage.House, InventoryPage.Mount, InventoryPage.Pet,
    };
    static readonly string[] InventoryPageLabels = { "Estado", "Inventario", "Atributos", "Oficios", "Habilidades", "Bestiario", "Expresividad", "Clan", "Casa", "Montura", "Mascota" };
    static readonly string[] InventoryPageLabelsEn = { "Status", "Inventory", "Attributes", "Trades", "Skills", "Bestiary", "Expression", "Clan", "Home", "Mount", "Pet" };
    static readonly GearSlot[] InventoryGearSlots = { GearSlot.Head, GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    // Accessory slots have no item kinds yet; shown disabled as placeholders with their note in the hover tooltip.
    static readonly string[] InventoryAccessorySlotNames = { "Anillo", "Anillo", "Amuleto", "Capa", "Accesorio" };
    static readonly string[] InventoryAccessorySlotNamesEn = { "Ring", "Ring", "Amulet", "Cloak", "Trinket" };
    // Rarity initials matching DisplayText.Of(Rarity) for colour-blind readability: Comun, PocoComun, Raro, Epico, Legendario, Mitico.
    static readonly string[] InventoryRarityLetters = { "C", "P", "R", "E", "L", "M" };
    static readonly string[] InventoryRarityLettersEn = { "C", "U", "R", "E", "L", "M" };
    static readonly HiddenStat[] AllHiddenStats = (HiddenStat[])Enum.GetValues(typeof(HiddenStat));
    static readonly WeaponFamily[] TestWeaponPriority =
    {
        WeaponFamily.Sword, WeaponFamily.Shield, WeaponFamily.Bow, WeaponFamily.Crossbow, WeaponFamily.Staff,
        WeaponFamily.Spear, WeaponFamily.Dagger, WeaponFamily.Mace, WeaponFamily.Axe, WeaponFamily.Wand,
    };
    static readonly (string id, int count)[] TestResourceStacks =
    {
        ("hierbas", 5),
        ("mineral_hierro", 20),
        ("carbon", 8),
        ("piel_lobo", 3),
    };

    enum InventoryPage { Character, Stats, Skills, Expression, Clan, House, Mount, Pet, State, Jobs, Bestiary }
    enum InventoryInfoField { Name, Nickname, Rank, City, LevelAndClass }
    enum InventoryClickKind { None, Backpack, ArmourSlot, CivilSlot, MainHand, OffHand }

    bool showInventoryMenu;
    public bool InventoryMenuShown => showInventoryMenu;

    InventoryPage inventoryPage = InventoryPage.Character;
    int selectedBackpackIndex = -1;
    // Internal test hooks: force item, passive or skill tooltips to show cleanly for screenshot/PlayMode tests.
    int inventoryForcedHover = -1;
    int inventoryForcedPassiveHover = -1;
    int inventoryForcedSkillHover = -1;
    public string LastHoveredTextTooltipForTest { get; private set; }
    int stateSkillPickerSlot = -1;
    float inventoryErrorUntil;
    string inventoryErrorText;
    float inventoryLastClickTime = -10f;
    InventoryClickKind inventoryLastClickKind;
    int inventoryLastClickIndex = -1;
    int testGearCursor;

    readonly StatSheet inventoryStats = new StatSheet();

    static Texture2D inventoryWhiteTex;
    static Texture2D inventorySocketRingTex;
    GUIStyle inventoryInfoLabelStyle, inventoryInfoValueStyle, inventoryEmptySlotStyle;
    GUIStyle inventoryCellLabelStyle, inventoryCellRarityStyle, inventoryCellCountStyle;
    GUIStyle inventoryStatLeftStyle, inventoryStatRightStyle, inventoryErrorStyle;
    GUIStyle inventoryTipTitleStyle, inventoryTipBodyStyle, inventoryTipStatStyle, inventoryTipHeadingStyle, inventoryTipHintStyle;
    GUIStyle inventoryBoxHeadingStyle, inventoryMoneyStyle, inventoryCenteredHeadingStyle;
    GUIStyle inventoryDimNoteStyle, inventoryTabButtonStyle, inventoryModeButtonStyle, inventoryTinyButtonStyle;
    int inventoryStylesVersion = -1;

    bool InventoryMenuOpen(Keyboard keyboard)
    {
        bool tabPressed = keyboard.tabKey.wasPressedThisFrame;
        bool escPressed = keyboard.escapeKey.wasPressedThisFrame;
        if (showInventoryMenu)
        {
            if (tabPressed || escPressed)
            {
                if (holoState == HoloState.Opening)
                {
                    BeginHoloClosing(HoloCancelSeconds);
                    CloseInventoryMenu();
                    return escPressed; // TAB hands control back this frame; Esc stays consumed so pause does not open
                }
                CloseInventoryMenu();
            }
            return true;
        }

        if (guild != null && !building && !counterMode && !(BossRole && AtCounterFacing) && !(AtCounter && HasCounterRequest)
            && openShop == null && !showContractsMenu && !showShowcaseMenu
            && tabPressed)
        {
            OpenInventoryMenu();
            BeginHoloOpening();
            return true;
        }
        return false;
    }

    void OpenInventoryMenu()
    {
        if (showInventoryMenu) return;
        showInventoryMenu = true;
        inventoryPage = InventoryPage.Character;
        selectedBackpackIndex = -1;
        stateSkillPickerSlot = -1;
        inventoryForcedPassiveHover = -1;
        inventoryForcedSkillHover = -1;
        inventoryErrorUntil = 0f;
        inventoryLastClickTime = -10f;
        inventoryLastClickKind = InventoryClickKind.None;
        inventoryLastClickIndex = -1;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        InventoryPreviewOpen();
        InventoryHouseOpen();
        SyncInventoryCameras();
        RefreshBossHoloPanel();
        inventoryPreviewDirty = true;
    }

    void CloseInventoryMenu()
    {
        if (!showInventoryMenu) return;
        showInventoryMenu = false;
        selectedBackpackIndex = -1;
        inventoryForcedHover = -1;
        inventoryForcedPassiveHover = -1;
        inventoryForcedSkillHover = -1;
        LastHoveredTextTooltipForTest = null;
        stateSkillPickerSlot = -1;
        InventoryPreviewClose();
        InventoryHouseClose();
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
        OnInventoryMenuClosed();
    }

    void SyncInventoryCameras()
    {
        if (inventoryPreviewCam != null)
            inventoryPreviewCam.enabled = inventoryPage == InventoryPage.Character || inventoryPage == InventoryPage.Expression;
        if (inventoryHouseCam != null)
            inventoryHouseCam.enabled = !inventoryHost && inventoryPage == InventoryPage.House;
    }

    void EnsureInventoryStyles()
    {
        EnsureBossMenuStyles();
        if (inventoryEmptySlotStyle != null && inventoryStylesVersion == UiTheme.Version) return;
        inventoryStylesVersion = UiTheme.Version;

        float s = UiTheme.Scale;
        int tinySize = Mathf.RoundToInt(10f * s);
        int cellSize = Mathf.RoundToInt(10f * s);
        int infoSize = Mathf.RoundToInt(12f * s);
        int modeSize = Mathf.RoundToInt(12f * s);
        int tabSize = Mathf.RoundToInt(13f * s);
        int tipBodySize = Mathf.RoundToInt(13f * s);
        int tipTitleSize = Mathf.RoundToInt(15f * s);

        inventoryInfoLabelStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = infoSize,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryInfoLabelStyle, InventoryDimColor);

        inventoryInfoValueStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = infoSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryInfoValueStyle, Color.white);

        inventoryEmptySlotStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = tinySize,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(2, 2, 2, 2),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryEmptySlotStyle, InventoryDimColor);

        inventoryCellLabelStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = cellSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(1, 1, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryCellLabelStyle, Color.white);

        inventoryCellRarityStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = tinySize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperRight,
            wordWrap = false,
            richText = false,
            padding = new RectOffset(0, 2, 1, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryCellRarityStyle, Color.white);

        inventoryCellCountStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = tinySize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.LowerRight,
            wordWrap = false,
            richText = false,
            padding = new RectOffset(0, 2, 0, 1),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryCellCountStyle, Color.white);

        inventoryStatLeftStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };

        inventoryStatRightStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight,
            wordWrap = false,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };

        inventoryErrorStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryErrorStyle, InventoryErrorColor);

        inventoryTipTitleStyle = new GUIStyle(UiTheme.WindowText)
        {
            fontSize = tipTitleSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryTipTitleStyle, Color.white);

        inventoryTipBodyStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = tipBodySize,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            richText = true,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryTipBodyStyle, Color.white);

        inventoryTipStatStyle = new GUIStyle(UiTheme.WindowText)
        {
            fontSize = Mathf.RoundToInt(InventoryTooltipStatFontSize * s),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryTipStatStyle, Color.white);

        inventoryTipHeadingStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = Mathf.RoundToInt(InventoryTooltipSubheadingFontSize * s),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft,
            wordWrap = false,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryTipHeadingStyle, Color.white);

        inventoryTipHintStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = Mathf.RoundToInt(InventoryTooltipHintFontSize * s),
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryTipHintStyle, Color.white);

        inventoryBoxHeadingStyle = new GUIStyle(pauseHeadingStyle)
        {
            fontSize = Mathf.RoundToInt(14f * s),
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };

        inventoryMoneyStyle = new GUIStyle(inventoryBoxHeadingStyle) { alignment = TextAnchor.MiddleRight };
        SetInventoryStyleTextColor(inventoryMoneyStyle, UiTheme.ToneColor(UiTheme.Tone.Money, UiTheme.WindowText)); // gold, as in every panel

        inventoryCenteredHeadingStyle = new GUIStyle(pauseHeadingStyle)
        {
            fontSize = Mathf.RoundToInt(15f * s),
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };

        inventoryDimNoteStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            richText = false,
        };
        SetInventoryStyleTextColor(inventoryDimNoteStyle, InventoryDimColor);

        inventoryTabButtonStyle = new GUIStyle(UiTheme.Button)
        {
            fontSize = tabSize,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(4, 4, 2, 2),
        };

        inventoryModeButtonStyle = new GUIStyle(UiTheme.Button)
        {
            fontSize = modeSize,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(4, 4, 0, 0),
        };

        inventoryTinyButtonStyle = new GUIStyle(inventoryModeButtonStyle) { fontSize = tinySize, padding = new RectOffset(1, 1, 0, 0) };
    }

    static void SetInventoryStyleTextColor(GUIStyle style, Color color)
    {
        style.normal.textColor = color;
        style.hover.textColor = color;
        style.active.textColor = color;
        style.focused.textColor = color;
    }

    void ShowInventoryError(string message)
    {
        inventoryErrorText = message;
        inventoryErrorUntil = Time.unscaledTime + InventoryErrorSeconds;
    }

    void RebuildInventoryStats()
    {
        inventoryStats.Clear();
        if (guild == null) return;
        // Outside the arena there is no ArenaPlayer; build a transient StatSheet from equipped combat armour only.
        // The Boss has no level or distributed stats yet (vida, vigor, maná, crítico come later from StatRules when the Boss gets a StatBlock).
        inventoryStats.Add(HiddenStat.PhysicalDefence, guild.PlayerGear.PhysicalDefence, StatSources.ArmourSource);
        inventoryStats.Add(HiddenStat.MagicalDefence, guild.PlayerGear.MagicalDefence, StatSources.ArmourSource);
    }

    // Single lookup for character info header fields so later data sources plug in here.
    // Design notes:
    // - Nickname (Apodo): adventurer nickname (docs/borradores/rol_e_identidad.md).
    // - Rank (Rango): adventurer rank.
    // - City (Ciudad): city name the Boss gives, or where their tent, house or plot is, or where they first logged in.
    // - LevelAndClass (Nivel y clase): current Boss class and level.
    string InventoryInfoValue(InventoryInfoField field)
    {
        switch (field)
        {
            case InventoryInfoField.Name:
                return !string.IsNullOrWhiteSpace(guild?.PlayerLook?.Name) ? $"{guild.PlayerLook.Name} {guild.PlayerLook.Surname}".Trim() : Loc.T("Jefe del gremio", "GuildMaster");
            case InventoryInfoField.Nickname:
                return guild?.PlayerLook?.Alias;
            case InventoryInfoField.Rank:
                return null; // shortcut: no data source yet
            case InventoryInfoField.City:
                return null; // shortcut: no data source yet
            case InventoryInfoField.LevelAndClass:
                return BossClassAndLevelLine();
            default:
                return null;
        }
    }

    static bool IsPlaceholderInventoryPage(InventoryPage page) =>
        page == InventoryPage.Clan || page == InventoryPage.Mount || page == InventoryPage.Pet;

    Rect InventoryAreaRect()
    {
        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round(InventoryMenuWidth * s), Screen.width - InventoryScreenMargin);
        // Between the sign at the top and the item bar at the bottom (items are dragged from here onto it): at 1280x720 the
        // window covered both.
        float gap = Mathf.Round(InventoryHudGap * s);
        float top = (topHudBottomY > 0f ? topHudBottomY : InventoryScreenMargin * 0.5f) + gap;
        float bottom = QuickBarHud.Bounds(false).y - gap;
        float height = Mathf.Min(Mathf.Round(InventoryMenuHeight * s), bottom - top);
        return new Rect((Screen.width - width) * 0.5f, top + (bottom - top - height) * 0.5f, width, height);
    }

    internal bool SpendPlayerStat(Stat stat)
    {
        if (guild?.PlayerStats == null || !guild.PlayerStats.Spend(stat)) return false;
        RefreshBossHoloPanel();
        return true;
    }

    public bool RaisePlayerPassive(PassiveId id)
    {
        var build = guild?.PlayerPassives;
        if (build == null || !build.CanRaise(id) || !build.Raise(id)) return false;
        Save();
        RefreshBossHoloPanel();
        return true;
    }

    public bool StateSkillPickerOpen => stateSkillPickerSlot >= 0;

    public void OpenStateSkillPickerForTest(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < HoloPanelLayout.SkillSlotCount)
            stateSkillPickerSlot = slotIndex;
    }

    public int StateSkillPickerOptionCount() => CollectStateSkillPickerOptions().Count;

    public bool ChooseFirstPickerOptionForTest()
    {
        var opts = CollectStateSkillPickerOptions();
        if (opts.Count == 0 || !ChoosePlayerSkill(opts[0].Id)) return false;
        stateSkillPickerSlot = -1;
        return true;
    }

    public void SelectInventoryPageForTest(string pageName)
    {
        if (Enum.TryParse<InventoryPage>(pageName, out var page))
            SelectInventoryPage(page);
    }

    void SelectInventoryPage(InventoryPage page)
    {
        if (inventoryPage == page) return;
        inventoryPage = page;
        stateSkillPickerSlot = -1;
        inventoryForcedPassiveHover = -1;
        inventoryForcedSkillHover = -1;
        SyncInventoryCameras();
        RefreshBossHoloPanel();
    }

    float InventoryStateTabReservePx()
    {
        float s = UiTheme.Scale;
        int padBot = pauseBoxStyle != null ? pauseBoxStyle.padding.bottom : Mathf.RoundToInt(14f * s);
        return Mathf.Round((InventoryTabBarHeight + InventoryRowGap * 2.8f) * s) + padBot;
    }

    System.Collections.Generic.List<SkillRecipe> CollectStateSkillPickerOptions()
    {
        var options = new System.Collections.Generic.List<SkillRecipe>();
        if (guild == null || guild.ClassPending || guild.PendingSkillChoices <= 0) return options;
        foreach (var opt in SkillChoice.Options(guild.PlayerClass))
        {
            if (!guild.PlayerSkillPicks.Contains(opt.Id))
                options.Add(opt);
        }
        return options;
    }

    void DrawInventoryMenu()
    {
        if (!showInventoryMenu || guild == null) return;
        float holoAlpha = HoloImguiAlpha;
        if (holoAlpha <= 0f) return;

        EnsureInventoryStyles();
        SyncInventoryCameras();
        RebuildInventoryStats();

        var gear = guild.PlayerGear;
        if (selectedBackpackIndex >= BossGear.BackpackSize
            || (selectedBackpackIndex >= 0 && gear.Backpack[selectedBackpackIndex] == null))
        {
            selectedBackpackIndex = -1;
        }

        float s = UiTheme.Scale;
        var area = InventoryAreaRect();
        inventoryArea = area;

        bool use3DPanel = holoState != HoloState.Closed && holoPanel != null;
        bool isStatePage = inventoryPage == InventoryPage.State;
        float windowAlpha = isStatePage ? (use3DPanel ? 0f : 1f) : HoloWindowAlpha;

        var pad = pauseBoxStyle.padding;
        float innerX = area.x + pad.left;
        float innerY = area.y + pad.top;
        float innerW = Mathf.Max(0f, area.width - pad.horizontal);
        float innerH = Mathf.Max(0f, area.height - pad.vertical);

        float titleH = Mathf.Round(InventoryTitleHeight * s);
        float tabBarH = Mathf.Round(InventoryTabBarHeight * s);
        float sectionGap = Mathf.Round(InventorySectionGap * s);
        float rowGap = Mathf.Round(InventoryRowGap * s);

        float bodyY = innerY + titleH + rowGap;
        float bottomY = innerY + innerH - tabBarH;
        float bodyH = Mathf.Max(0f, bottomY - rowGap - bodyY);

        float usableW = Mathf.Max(0f, innerW - sectionGap);
        float leftW = Mathf.Round(usableW * InventoryPageWidthShare);
        float rightW = Mathf.Max(0f, usableW - leftW);
        float leftX = innerX;
        float rightX = leftX + leftW + sectionGap;

        float rightBarW = Mathf.Min(innerW * 0.4f, Mathf.Round((BossCloseButtonWidth + 165f) * s));
        float tabsW = Mathf.Max(leftW, innerW - rightBarW - sectionGap);
        var tabsRect = new Rect(leftX, bottomY, tabsW, tabBarH);
        var rightBarRect = new Rect(innerX + innerW - rightBarW, bottomY, rightBarW, tabBarH);

        Vector2 mousePos = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);
        Vector2 hoveredTipPos = mousePos;
        GearItem hoveredItem = null;
        bool hoveredFromBackpack = false;
        string hoveredTextTip = null;

        Color prevGuiColor = GUI.color;
        try
        {
            if (isStatePage && use3DPanel)
            {
                GUI.color = new Color(prevGuiColor.r, prevGuiColor.g, prevGuiColor.b, prevGuiColor.a * holoAlpha);
                var data = BossHoloData();
                DrawInventoryStateInteractive(area, plainFallback: false, data, mousePos, ref hoveredTextTip, ref hoveredTipPos);
                DrawInventoryBottomBar(tabsRect, rightBarRect);
                if (stateSkillPickerSlot >= 0)
                    DrawStateSkillPicker(area, mousePos, ref hoveredTextTip, ref hoveredTipPos);
            }
            else
            {
                float pageAlpha = holoAlpha * windowAlpha;
                if (pageAlpha > 0.002f)
                {
                    GUI.color = new Color(prevGuiColor.r, prevGuiColor.g, prevGuiColor.b, prevGuiColor.a * pageAlpha);
                    GUI.Box(area, GUIContent.none, pauseBoxStyle);

                    var leftRect = new Rect(leftX, bodyY, leftW, bodyH);
                    var rightRect = new Rect(rightX, bodyY, rightW, bodyH);

                    if (!isStatePage)
                    {
                        string title = InventoryInfoValue(InventoryInfoField.Name);
                        GUI.Label(new Rect(innerX, innerY, innerW, titleH), title, pauseTitleStyle);
                    }

                    switch (inventoryPage)
                    {
                        case InventoryPage.Character:
                            DrawInventoryCharacterPage(leftRect, gear, mousePos, ref hoveredItem, ref hoveredTextTip);
                            break;
                        case InventoryPage.Stats:
                            DrawInventoryStatsPage(leftRect, mousePos, ref hoveredTextTip);
                            break;
                        case InventoryPage.Jobs:
                            DrawInventoryJobsPage(new Rect(leftX, bodyY, innerW, bodyH));
                            break;
                        case InventoryPage.Skills:
                            DrawInventorySkillsPage(new Rect(leftX, bodyY, innerW, bodyH), mousePos, ref hoveredTextTip);
                            break;
                        case InventoryPage.Bestiary:
                            DrawInventoryBestiaryPage(new Rect(leftX, bodyY, innerW, bodyH));
                            break;
                        case InventoryPage.Expression:
                            DrawInventoryExpressionPage(leftRect);
                            break;
                        case InventoryPage.House:
                            if (inventoryHost) DrawInventoryComingSoonPage(leftRect, Loc.T("Tu casa se ve desde el gremio", "View your house from the guild"));
                            else DrawInventoryHousePage(leftRect);
                            break;
                        case InventoryPage.Clan:
                            DrawInventoryComingSoonPage(leftRect, Loc.T("Aquí verás el clan al que pertenezcas", "Your clan allegiance will appear here"));
                            break;
                        case InventoryPage.Mount:
                            DrawInventoryComingSoonPage(leftRect, Loc.T("Aquí verás tu montura", "Your mount will appear here"));
                            break;
                        case InventoryPage.Pet:
                            DrawInventoryComingSoonPage(leftRect, Loc.T("Aquí verás tu mascota", "Your companion pet will appear here"));
                            break;
                        case InventoryPage.State:
                            DrawInventoryStateInteractive(area, plainFallback: true, BossHoloData(), mousePos, ref hoveredTextTip, ref hoveredTipPos);
                            break;
                    }

                    if (inventoryPage != InventoryPage.Skills && inventoryPage != InventoryPage.State && inventoryPage != InventoryPage.Jobs && inventoryPage != InventoryPage.Bestiary)
                        DrawInventoryBackpackColumn(rightRect, gear, mousePos, ref hoveredItem, ref hoveredFromBackpack, ref hoveredTipPos);

                    UiTheme.Corners(area);
                }

                GUI.color = new Color(prevGuiColor.r, prevGuiColor.g, prevGuiColor.b, prevGuiColor.a * holoAlpha);
                DrawInventoryBottomBar(tabsRect, rightBarRect);
                if (isStatePage && stateSkillPickerSlot >= 0)
                    DrawStateSkillPicker(area, mousePos, ref hoveredTextTip, ref hoveredTipPos);
            }

            if (Event.current != null && Event.current.type == EventType.Repaint)
                LastHoveredTextTooltipForTest = hoveredTextTip;

            // Tooltips render last so they always stay on top of the window, picker, and corner accents.
            GUI.color = new Color(prevGuiColor.r, prevGuiColor.g, prevGuiColor.b, prevGuiColor.a * holoAlpha);
            if (hoveredItem != null)
                DrawInventoryItemTooltip(hoveredItem, hoveredFromBackpack, gear, hoveredTipPos);
            else if (!string.IsNullOrEmpty(hoveredTextTip))
                DrawInventoryTextTooltip(hoveredTextTip, hoveredTipPos);
        }
        finally
        {
            GUI.color = prevGuiColor;
        }
    }

    void DrawInventoryStateInteractive(Rect area, bool plainFallback, HoloPanelData data, Vector2 mousePos,
        ref string hoveredTextTip, ref Vector2 hoveredTipPos)
    {
        if (guild == null || data == null) return;
        float s = UiTheme.Scale;
        var passives = data.Passives ?? Array.Empty<HoloPassiveData>();
        var layout = HoloPanelLayout.Compute(area.width, area.height, InventoryStateTabReservePx(), passives.Length);
        bool pickerOpen = stateSkillPickerSlot >= 0;

        if (plainFallback)
            DrawPlainStateLayout(area, layout, data);

        // 1. Attribute + buttons when unspent points > 0 (3D HoloPanel draws the box & glyph; IMGUI keeps a transparent click target with hover highlight).
        var stats = guild.PlayerStats;
        if (stats != null && stats.Unspent > 0)
        {
            for (int i = 0; i < HoloPanelLayout.AttributeCount && i < layout.StatPlusButtons.Length; i++)
            {
                var stat = (Stat)i;
                Rect btnRect = HoloPanelLayout.ScreenRect(layout.StatPlusButtons[i], area);
                bool canSpend = !pickerOpen && stats.CanSpend(stat);
                if (!plainFallback && canSpend && btnRect.Contains(mousePos))
                {
                    DrawSolidRect(btnRect, new Color(0.56f, 0.82f, 1f, 0.22f));
                    DrawRectOutline(btnRect, UiTheme.AccentColor, Mathf.Max(1f, Mathf.Round(s)));
                }
                bool prevEnabled = GUI.enabled;
                GUI.enabled = canSpend;
                bool clicked = plainFallback
                    ? GUI.Button(btnRect, "+", inventoryTinyButtonStyle)
                    : GUI.Button(btnRect, GUIContent.none, GUIStyle.none);
                if (clicked)
                    SpendPlayerStat(stat);
                GUI.enabled = prevEnabled;
            }
        }

        // 2. Five skill slots: click empty grey slot opens picker; hover learned slot shows exact skill tooltip (built only while hovered).
        if (data.Skills != null)
        {
            int skCount = Mathf.Min(data.Skills.Length, layout.SkillSlots.Length);
            for (int i = 0; i < skCount; i++)
            {
                var slot = data.Skills[i];
                Rect slotRect = HoloPanelLayout.ScreenRect(layout.SkillSlots[i], area);
                if (!slot.IsLearned)
                {
                    if (!pickerOpen && GUI.Button(slotRect, GUIContent.none, GUIStyle.none))
                        stateSkillPickerSlot = i;
                }
                else if (!pickerOpen && (inventoryForcedSkillHover == i || slotRect.Contains(mousePos)))
                {
                    hoveredTextTip = BossSkillTooltip(slot.Recipe);
                    hoveredTipPos = inventoryForcedSkillHover == i ? slotRect.center : mousePos;
                }
            }
        }

        // 3. Passive diamonds: click raises rank (and saves); hover builds the detailed tooltip only for the hovered passive.
        for (int i = 0; i < passives.Length && i < layout.PassiveSlots.Length; i++)
        {
            var p = passives[i];
            Rect pasRect = HoloPanelLayout.ScreenRect(layout.PassiveSlots[i], area);
            if (!pickerOpen && GUI.Button(pasRect, GUIContent.none, GUIStyle.none))
                RaisePlayerPassive(p.Id);

            if (!pickerOpen && (inventoryForcedPassiveHover == i || pasRect.Contains(mousePos)))
            {
                hoveredTextTip = DisplayText.PassiveTooltip(p.Id, p.Rank, data.PassivePointsLeft);
                hoveredTipPos = inventoryForcedPassiveHover == i ? pasRect.center : mousePos;
            }
        }
    }

    string BossSkillTooltip(SkillRecipe recipe)
    {
        if (recipe == null || guild == null) return null;
        return DisplayText.SkillTooltip(recipe, guild.PlayerGear, guild.PlayerStats, new PassiveCombat(guild.PlayerPassives));
    }

    public string FormatPassiveTooltipForTest(PassiveId id)
    {
        if (guild?.PlayerPassives == null) return null;
        return DisplayText.PassiveTooltip(id, guild.PlayerPassives.Rank(id), guild.PlayerPassives.Left);
    }

    public string FormatSkillTooltipForTest(SkillRecipe recipe) => BossSkillTooltip(recipe);

    void DrawStateSkillPicker(Rect area, Vector2 mousePos, ref string hoveredTextTip, ref Vector2 hoveredTipPos)
    {
        float s = UiTheme.Scale;
        var options = CollectStateSkillPickerOptions();
        float btnW = Mathf.Round(SkillsButtonWidth * s);
        float btnH = Mathf.Round(SkillsButtonHeight * s);
        float pickW = Mathf.Min(area.width - Mathf.Round(24f * s), Mathf.Round(460f * s));

        var winStyle = UiTheme.Window;
        var noteStyle = UiTheme.WindowSmall;
        float contentW = Mathf.Max(40f, pickW - winStyle.padding.horizontal);
        float titleSpace = Mathf.Round(6f * s);
        float optSpace = Mathf.Round(4f * s);
        float rowMarginV = Mathf.Max(UiTheme.Button.margin.vertical, UiTheme.WindowText.margin.vertical);

        float measuredH = Mathf.Ceil(UiTheme.WindowTitle.CalcHeight(new GUIContent("Elegir habilidad"), contentW))
            + UiTheme.WindowTitle.margin.vertical
            + titleSpace;

        for (int i = 0; i < options.Count; i++)
        {
            var opt = options[i];
            measuredH += btnH + rowMarginV;
            string blurb = DisplayText.SkillBlurb(opt);
            if (!string.IsNullOrEmpty(blurb))
                measuredH += Mathf.Ceil(noteStyle.CalcHeight(new GUIContent(blurb), contentW)) + noteStyle.margin.vertical;
            string facts = DisplayText.SkillFacts(opt);
            if (!string.IsNullOrEmpty(facts))
                measuredH += Mathf.Ceil(noteStyle.CalcHeight(new GUIContent(facts), contentW)) + noteStyle.margin.vertical;
            measuredH += optSpace;
        }

        measuredH += optSpace + btnH + UiTheme.Button.margin.vertical;
        float pickH = Mathf.Min(area.height - Mathf.Round(40f * s), Mathf.Ceil(winStyle.padding.vertical + measuredH + Mathf.Round(4f * s)));
        var pickRect = new Rect(
            area.x + Mathf.Floor((area.width - pickW) * 0.5f),
            area.y + Mathf.Floor((area.height - pickH) * 0.5f),
            pickW,
            pickH);

        DrawSolidRect(pickRect, new Color(10f / 255f, 24f / 255f, 52f / 255f, 1f));
        GUILayout.BeginArea(pickRect, winStyle);
        GUILayout.Label("Elegir habilidad", UiTheme.WindowTitle);
        GUILayout.Space(titleSpace);

        if (options.Count > 0)
        {
            var body = UiTheme.WindowText;
            for (int i = 0; i < options.Count; i++)
            {
                var opt = options[i];
                GUILayout.BeginVertical();
                GUILayout.BeginHorizontal();
                UiTheme.ButtonRowCell(DisplayText.Skill(opt), body, 0f, btnH, UiTheme.Tone.Plain, bold: true);
                if (UiTheme.FitButton("Elegir", UiTheme.Button, btnW, btnH) && ChoosePlayerSkill(opt.Id))
                    stateSkillPickerSlot = -1;
                GUILayout.EndHorizontal();
                UiTheme.Note(DisplayText.SkillBlurb(opt), body, UiTheme.Tone.Plain);
                UiTheme.Note(DisplayText.SkillFacts(opt), body);
                GUILayout.EndVertical();
                Rect optRect = GUILayoutUtility.GetLastRect();
                if (pickRect.Contains(mousePos) && Event.current != null && Event.current.type != EventType.Layout
                    && optRect.Contains(Event.current.mousePosition))
                {
                    hoveredTextTip = BossSkillTooltip(opt);
                    hoveredTipPos = mousePos;
                }
                GUILayout.Space(optSpace);
            }
        }

        GUILayout.Space(optSpace);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton("Cerrar", UiTheme.Button, btnW, btnH))
            stateSkillPickerSlot = -1;
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
        UiTheme.Corners(pickRect);
    }

    void DrawPlainStateLayout(Rect area, HoloPanelLayout layout, HoloPanelData data)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(8f * s);
        float rowH = Mathf.Round(20f * s);

        Rect sideRect = HoloPanelLayout.ScreenRect(layout.SidePanel, area);
        Rect mainRect = HoloPanelLayout.ScreenRect(layout.MainPanel, area);
        GUI.Box(sideRect, GUIContent.none, UiTheme.Window);
        GUI.Box(mainRect, GUIContent.none, UiTheme.Window);

        // Plain Side panel
        float sx = sideRect.x + pad, sw = Mathf.Max(20f, sideRect.width - pad * 2f), sy = sideRect.y + pad;
        GUI.Label(new Rect(sx, sy, sw, rowH * 1.4f), $"[{HoloPanel.ClassInitial(data.PlayerClass, data.ClassPending)}]  {Loc.T("NIVEL", "LEVEL")} {data.Level}", inventoryCenteredHeadingStyle);
        sy += rowH * 1.8f;
        DrawPlainSideRow(ref sy, sx, sw, rowH, Loc.T("Rango", "Rank"), data.RankText);
        DrawPlainSideRow(ref sy, sx, sw, rowH, Loc.T("Reino", "Kingdom"), data.KingdomText);
        DrawPlainSideRow(ref sy, sx, sw, rowH, Loc.T("Gremio", "Guild"), data.GuildName);
        DrawPlainSideRow(ref sy, sx, sw, rowH, Loc.T("Días en el mundo", "Days in world"), data.DaysText);
        DrawPlainSideRow(ref sy, sx, sw, rowH, Loc.T("Mazmorras completadas", "Dungeons cleared"), data.DungeonsText);

        // Plain Main panel header + bars
        float mx = mainRect.x + pad, mw = Mathf.Max(40f, mainRect.width - pad * 2f), my = mainRect.y + pad;
        GUI.Label(new Rect(mx, my, mw, rowH * 1.2f), string.IsNullOrEmpty(data.Nickname) ? data.Name : Loc.IsEnglish ? $"{data.Name} · \"{data.Nickname}\"" : $"{data.Name} · «{data.Nickname}»", inventoryCenteredHeadingStyle);
        my += rowH * 1.4f;
        GUI.Label(new Rect(mx, my, mw, rowH), Loc.IsEnglish
            ? $"Class: {data.ClassName}   Title: {data.TitleText}   XP: {data.XpText}"
            : $"Clase: {data.ClassName}   Título: {data.TitleText}   Exp.: {data.XpText}", inventoryInfoLabelStyle);
        my += rowH * 1.2f;
        GUI.Label(new Rect(mx, my, mw, rowH), Loc.IsEnglish
            ? $"HP: {data.HealthText}   {(data.ResourceLabel != null ? $"{data.ResourceLabel}: {data.ResourceText}   " : "")}Stamina: {data.StaminaText}"
            : $"Vida: {data.HealthText}   {(data.ResourceLabel != null ? $"{data.ResourceLabel}: {data.ResourceText}   " : "")}Resist.: {data.StaminaText}", inventoryInfoValueStyle);

        // Plain Attributes list aligned with StatPlusButtons
        Rect attrHead = HoloPanelLayout.ScreenRect(layout.AttributesHeader, area);
        GUI.Label(attrHead, data.UnspentStatPoints > 0
            ? Loc.IsEnglish ? $"ATTRIBUTES ({data.UnspentStatPoints} {(data.UnspentStatPoints == 1 ? "pt" : "pts")})" : $"ATRIBUTOS ({data.UnspentStatPoints} {(data.UnspentStatPoints == 1 ? "punto" : "puntos")})"
            : Loc.T("ATRIBUTOS", "ATTRIBUTES"), inventoryBoxHeadingStyle);
        if (data.Stats != null)
        {
            for (int i = 0; i < data.Stats.Length && i < layout.StatPlusButtons.Length; i++)
            {
                Rect br = HoloPanelLayout.ScreenRect(layout.StatPlusButtons[i], area);
                float labelW = Mathf.Max(20f, br.x - attrHead.x - 4f);
                GUI.Label(new Rect(attrHead.x, br.y, labelW * 0.7f, br.height), data.Stats[i].Label, inventoryStatLeftStyle);
                GUI.Label(new Rect(attrHead.x + labelW * 0.7f, br.y, labelW * 0.3f, br.height), data.Stats[i].Value, inventoryStatRightStyle);
            }
        }

        // Plain Skill slots
        Rect skHead = HoloPanelLayout.ScreenRect(layout.SkillsHeader, area);
        GUI.Label(skHead, Loc.T("HABILIDADES", "SKILLS"), inventoryBoxHeadingStyle);
        if (data.Skills != null)
        {
            for (int i = 0; i < data.Skills.Length && i < layout.SkillSlots.Length; i++)
            {
                Rect sr = HoloPanelLayout.ScreenRect(layout.SkillSlots[i], area);
                var sk = data.Skills[i];
                GUI.Box(sr, GUIContent.none, UiTheme.Window);
                string txt = sk.IsLearned ? $"[{sk.KeyNumber}] {sk.Name}" : $"[+] {sk.KeyNumber}";
                GUI.Label(new Rect(sr.x + 6f, sr.y, Mathf.Max(10f, sr.width - 12f), sr.height), txt, sk.IsLearned ? inventoryStatLeftStyle : inventoryDimNoteStyle);
            }
        }

        // Plain Passives
        Rect pasHead = HoloPanelLayout.ScreenRect(layout.PassivesHeader, area);
        GUI.Label(pasHead, $"PASIVAS ({data.PassivePointsLeft} {(data.PassivePointsLeft == 1 ? "punto" : "puntos")})", inventoryBoxHeadingStyle);
        if (data.Passives != null)
        {
            for (int i = 0; i < data.Passives.Length && i < layout.PassiveSlots.Length; i++)
            {
                Rect pr = HoloPanelLayout.ScreenRect(layout.PassiveSlots[i], area);
                var p = data.Passives[i];
                GUI.Box(pr, GUIContent.none, UiTheme.Window);
                GUI.Label(pr, $"{p.Initial}\n{p.Rank}/{p.MaxRank}", p.Rank > 0 ? inventoryCenteredHeadingStyle : inventoryDimNoteStyle);
            }
        }
    }

    void DrawPlainSideRow(ref float y, float x, float w, float rowH, string label, string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        GUI.Label(new Rect(x, y, w * 0.72f, rowH), label, inventoryStatLeftStyle);
        GUI.Label(new Rect(x + w * 0.72f, y, w * 0.28f, rowH), value, inventoryStatRightStyle);
        y += rowH * 1.15f;
    }

    void DrawInventoryCharacterPage(Rect rect, BossGear gear, Vector2 mousePos, ref GearItem hoveredItem, ref string hoveredTextTip)
    {
        float s = UiTheme.Scale;
        float rowGap = Mathf.Round(InventoryRowGap * s);
        float smallGap = Mathf.Round(InventorySmallGap * s);
        float colGap = Mathf.Round(InventoryColGap * s);

        float infoRowH = Mathf.Round(InventoryInfoRowHeight * s);
        float infoPadV = Mathf.Round(InventoryInfoPadV * s);
        float infoH = infoPadV * 2f + infoRowH * 3f;
        var infoRect = new Rect(rect.x, rect.y, rect.width, infoH);
        DrawInventoryInfoBlock(infoRect);

        float statsH = Mathf.Round(InventoryStatsBoxHeight * s);
        float statsY = rect.yMax - statsH;
        var statsRect = new Rect(rect.x, statsY, rect.width, statsH);

        float equipY = infoRect.yMax + rowGap;
        float equipH = Mathf.Max(80f, statsY - rowGap - equipY);

        float slotGap = Mathf.Round(InventorySlotGap * s);
        int sideCount = InventoryGearSlots.Length;
        float maxSideSlotV = Mathf.Floor((equipH - slotGap * (sideCount - 1)) / sideCount);
        float maxSideSlotH = Mathf.Floor((rect.width - colGap * 2f - Mathf.Round(InventoryMinPreviewWidth * s)) * 0.5f);
        float maxSideSlot = Mathf.Min(maxSideSlotV, maxSideSlotH);
        float slotSize = Mathf.Clamp(Mathf.Round(InventorySlotSize * s), InventorySlotMinSize, Mathf.Max(InventorySlotMinSize, maxSideSlot));

        var items = inventoryCivilTab ? gear.Civil : gear.Armour;
        var clickKind = inventoryCivilTab ? InventoryClickKind.CivilSlot : InventoryClickKind.ArmourSlot;
        for (int i = 0; i < sideCount; i++)
        {
            var slot = InventoryGearSlots[i];
            var slotRect = new Rect(rect.x, equipY + i * (slotSize + slotGap), slotSize, slotSize);
            if (!inventoryCivilTab && slot == GearSlot.Legs && gear.Armour[(int)GearSlot.Chest] is { IsDress: true })
            {
                DrawDisabledAccessorySlot(slotRect, GearText.SlotName(slot), mousePos, ref hoveredTextTip,
                    Loc.T("Piernas: las cubre el vestido (ponerte un pantalón de armadura te lo saca)", "Legs: covered by dress (equipping leg armour swaps back)"));
                continue;
            }
            if (DrawEquippedSlotButton(slotRect, GearText.SlotName(slot), items[(int)slot], clickKind, (int)slot, mousePos, ref hoveredItem, ref hoveredTextTip))
                TryUnequipSlot(slot, inventoryCivilTab);
        }

        float rightSlotX = rect.xMax - slotSize;
        var accNames = Loc.Pick(InventoryAccessorySlotNames, InventoryAccessorySlotNamesEn);
        for (int i = 0; i < accNames.Length; i++)
        {
            var accRect = new Rect(rightSlotX, equipY + i * (slotSize + slotGap), slotSize, slotSize);
            DrawDisabledAccessorySlot(accRect, accNames[i], mousePos, ref hoveredTextTip);
        }

        float middleX = rect.x + slotSize + colGap;
        float middleW = Mathf.Max(40f, rightSlotX - colGap - middleX);
        float modeH = Mathf.Round(InventoryModeToggleHeight * s);
        float weaponsY = equipY + equipH - slotSize;
        float modeY = weaponsY - rowGap - modeH;
        float previewH = Mathf.Max(60f, modeY - smallGap - equipY);

        InventoryPreviewDraw(new Rect(middleX, equipY, middleW, previewH));

        float modeW = Mathf.Min(middleW, Mathf.Round(InventoryModeToggleWidth * s));
        float modeX = middleX + Mathf.Floor((middleW - modeW) * 0.5f);
        DrawInventoryModeToggle(new Rect(modeX, modeY, modeW, modeH));

        // Keep weapon row height reserved on Civil mode so the 3D figure never jumps between modes.
        if (!inventoryCivilTab)
        {
            float weaponsTotalW = slotSize * 2f + colGap;
            float weaponsX = middleX + Mathf.Floor((middleW - weaponsTotalW) * 0.5f);
            var mainRect = new Rect(weaponsX, weaponsY, slotSize, slotSize);
            var offRect = new Rect(weaponsX + slotSize + colGap, weaponsY, slotSize, slotSize);
            if (DrawEquippedSlotButton(mainRect, Loc.T("Mano principal", "Main hand"), gear.MainHand, InventoryClickKind.MainHand, 0, mousePos, ref hoveredItem, ref hoveredTextTip))
                TryUnequipHand(false);
            if (DrawEquippedSlotButton(offRect, Loc.T("Mano secundaria", "Off-hand"), gear.OffHand, InventoryClickKind.OffHand, 1, mousePos, ref hoveredItem, ref hoveredTextTip))
                TryUnequipHand(true);
        }
        else
        {
            DrawInventoryCivilAccessories(middleX, middleW, weaponsY, slotSize, colGap, gear, mousePos, ref hoveredItem, ref hoveredTextTip);
        }

        DrawInventoryStatsBox(statsRect, mousePos, ref hoveredTextTip);
    }

    // The civil accessories, in the row the weapons take on Combate: the Medias slot with its one-leg option beside it, and Guantes.
    void DrawInventoryCivilAccessories(float middleX, float middleW, float y, float slotSize, float colGap, BossGear gear,
        Vector2 mousePos, ref GearItem hoveredItem, ref string hoveredTextTip)
    {
        float s = UiTheme.Scale;
        float sidesW = Mathf.Round(InventorySidesButtonWidth * s);
        float groupGap = Mathf.Round(InventoryAccessoryPairGap * s);
        float totalW = slotSize + colGap + sidesW + groupGap + slotSize + colGap + sidesW + groupGap + sidesW;
        float x = middleX + Mathf.Floor((middleW - totalW) * 0.5f);

        var stockingsRect = new Rect(x, y, slotSize, slotSize);
        if (DrawEquippedSlotButton(stockingsRect, GearText.SlotName(GearSlot.Stockings), gear.Civil[(int)GearSlot.Stockings],
                InventoryClickKind.CivilSlot, (int)GearSlot.Stockings, mousePos, ref hoveredItem, ref hoveredTextTip))
            TryUnequipSlot(GearSlot.Stockings, true);

        DrawSidesOption(new Rect(stockingsRect.xMax + colGap, y, sidesW, slotSize), gear.Civil[(int)GearSlot.Stockings] != null, gear.StockingSides, ChooseStockingSides,
            Loc.T("Qué piernas llevan las medias: ambas, solo la izquierda o solo la derecha", "Choose legs for stockings: both, left, or right"),
            Loc.T("Ponte unas medias para elegir las piernas", "Equip stockings to choose legs"), mousePos, ref hoveredTextTip);

        var glovesRect = new Rect(x + slotSize + colGap + sidesW + groupGap, y, slotSize, slotSize);
        if (DrawEquippedSlotButton(glovesRect, GearText.SlotName(GearSlot.Gloves), gear.Civil[(int)GearSlot.Gloves],
                InventoryClickKind.CivilSlot, (int)GearSlot.Gloves, mousePos, ref hoveredItem, ref hoveredTextTip))
            TryUnequipSlot(GearSlot.Gloves, true);

        DrawSidesOption(new Rect(glovesRect.xMax + colGap, y, sidesW, slotSize), gear.Civil[(int)GearSlot.Gloves] != null, gear.GloveSides, ChooseGloveSides,
            Loc.T("Qué brazos llevan los guantes: ambos, solo el izquierdo o solo el derecho", "Choose arms for gloves: both, left, or right"),
            Loc.T("Ponte unos guantes para elegir los brazos", "Equip gloves to choose arms"), mousePos, ref hoveredTextTip);

        DrawTopTuckOption(new Rect(glovesRect.xMax + colGap + sidesW + groupGap, y, sidesW, slotSize), gear, mousePos, ref hoveredTextTip);
    }

    // The uniform top worn over the skirt or trousers, or tucked in (a look option of the same item); dim without one.
    void DrawTopTuckOption(Rect rect, BossGear gear, Vector2 mousePos, ref string hoveredTextTip)
    {
        var top = gear.Civil[(int)GearSlot.Chest];
        bool worn = top != null && top.Kind == GearKind.Garment && top.Style == GarmentStyles.UniformTop;
        var tuckLabels = Loc.Pick(InventoryTuckLabels, InventoryTuckLabelsEn);
        float gap = Mathf.Round(InventorySmallGap * UiTheme.Scale * 0.5f);
        float h = Mathf.Floor((rect.height - gap * (tuckLabels.Length - 1)) / tuckLabels.Length);
        var prev = GUI.contentColor;
        for (int i = 0; i < tuckLabels.Length; i++)
        {
            var r = new Rect(rect.x, rect.y + i * (h + gap), rect.width, h);
            bool chosen = worn && gear.TopTuckedIn == (i == 1);
            GUI.contentColor = chosen ? UiTheme.AccentColor : (worn ? Color.white : InventoryDimColor);
            if (GUI.Button(r, tuckLabels[i], inventoryTinyButtonStyle) && worn)
                ChooseTopTuckedIn(i == 1);
        }
        GUI.contentColor = prev;
        if (rect.Contains(mousePos))
            hoveredTextTip = worn
                ? Loc.T("La parte de arriba del uniforme: por fuera o metida en la falda o el pantalón", "Uniform top: worn untucked or tucked in")
                : Loc.T("Ponte la parte de arriba del uniforme para elegir cómo llevarla", "Equip the uniform top to choose tuck style");
    }

    // Internal (tests): the uniform top tucked in or not; the preview wears it at once.
    internal void ChooseTopTuckedIn(bool tuckedIn)
    {
        if (guild == null) return;
        guild.PlayerGear.TopTuckedIn = tuckedIn;
        inventoryPreviewDirty = true;
        RefreshPlayerClothes();
        Save();
    }

    // Three small buttons (both sides, left only, right only) for the stockings or the gloves; dim and inert while none are worn.
    void DrawSidesOption(Rect rect, bool worn, int current, System.Action<int> choose, string tipWorn, string tipBare, Vector2 mousePos, ref string hoveredTextTip)
    {
        var sideLabels = Loc.Pick(InventorySidesLabels, InventorySidesLabelsEn);
        float gap = Mathf.Round(InventorySmallGap * UiTheme.Scale * 0.5f);
        float h = Mathf.Floor((rect.height - gap * (sideLabels.Length - 1)) / sideLabels.Length);
        var prev = GUI.contentColor;
        for (int i = 0; i < sideLabels.Length; i++)
        {
            var r = new Rect(rect.x, rect.y + i * (h + gap), rect.width, h);
            bool chosen = worn && current == i;
            GUI.contentColor = chosen ? UiTheme.AccentColor : (worn ? Color.white : InventoryDimColor);
            if (GUI.Button(r, sideLabels[i], inventoryTinyButtonStyle) && worn)
                choose(i);
        }
        GUI.contentColor = prev;
        if (rect.Contains(mousePos))
            hoveredTextTip = worn ? tipWorn : tipBare;
    }

    // Internal (tests): the one-leg option of the worn stockings; the preview and the walking body wear it at once.
    internal void ChooseStockingSides(int sides)
    {
        if (guild == null || sides < 0 || sides >= InventorySidesLabels.Length) return;
        guild.PlayerGear.StockingSides = sides;
        inventoryPreviewDirty = true;
        RefreshPlayerClothes();
        Save();
    }

    // Internal (tests): the one-arm option of the worn gloves.
    internal void ChooseGloveSides(int sides)
    {
        if (guild == null || sides < 0 || sides >= InventorySidesLabels.Length) return;
        guild.PlayerGear.GloveSides = sides;
        inventoryPreviewDirty = true;
        RefreshPlayerClothes();
        Save();
    }

    void DrawInventoryInfoBlock(Rect rect)
    {
        float s = UiTheme.Scale;
        float padH = Mathf.Round(InventoryInfoPadH * s);
        float padV = Mathf.Round(InventoryInfoPadV * s);
        float rowH = Mathf.Round(InventoryInfoRowHeight * s);
        float colGap = Mathf.Round(InventoryColGap * s);
        float leftLabelW = Mathf.Round(InventoryInfoLeftLabelWidth * s);
        float rightLabelW = Mathf.Round(InventoryInfoRightLabelWidth * s);

        GUI.Box(rect, GUIContent.none, UiTheme.Window);

        float x = rect.x + padH;
        float y = rect.y + padV;
        float w = Mathf.Max(0f, rect.width - padH * 2f);
        float colW = Mathf.Max(0f, (w - colGap) * 0.5f);
        float rightX = x + colW + colGap;

        DrawInventoryInfoField(new Rect(x, y, colW, rowH), leftLabelW, Loc.T("Nombre", "Name"), InventoryInfoValue(InventoryInfoField.Name));
        DrawInventoryInfoField(new Rect(rightX, y, colW, rowH), rightLabelW, Loc.T("Apodo", "Alias"), InventoryInfoValue(InventoryInfoField.Nickname));

        y += rowH;
        DrawInventoryInfoField(new Rect(x, y, colW, rowH), leftLabelW, Loc.T("Rango", "Rank"), InventoryInfoValue(InventoryInfoField.Rank));
        DrawInventoryInfoField(new Rect(rightX, y, colW, rowH), rightLabelW, Loc.T("Ciudad", "Town"), InventoryInfoValue(InventoryInfoField.City));

        y += rowH;
        DrawInventoryInfoField(new Rect(x, y, w, rowH), leftLabelW, Loc.T("Nivel y clase", "Level & Class"), InventoryInfoValue(InventoryInfoField.LevelAndClass));
    }

    void DrawInventoryInfoField(Rect rect, float labelWidth, string label, string value)
    {
        float lw = Mathf.Min(labelWidth, rect.width * 0.55f);
        GUI.Label(new Rect(rect.x, rect.y, lw, rect.height), label, inventoryInfoLabelStyle);

        var valRect = new Rect(rect.x + lw, rect.y, Mathf.Max(0f, rect.width - lw), rect.height);
        var prev = GUI.contentColor;
        if (string.IsNullOrEmpty(value))
        {
            GUI.contentColor = InventoryDimColor;
            GUI.Label(valRect, "\u2014", inventoryInfoValueStyle);
        }
        else
        {
            GUI.contentColor = UiTheme.TextColor;
            GUI.Label(valRect, value, inventoryInfoValueStyle);
        }
        GUI.contentColor = prev;
    }

    void DrawInventoryModeToggle(Rect rect)
    {
        var modes = Loc.Pick(InventoryModeNames, InventoryModeNamesEn);
        float gap = Mathf.Round(InventorySmallGap * UiTheme.Scale);
        float btnW = Mathf.Max(1f, (rect.width - gap) * 0.5f);
        var prev = GUI.contentColor;
        for (int i = 0; i < modes.Length; i++)
        {
            bool isCivil = i == 1;
            GUI.contentColor = isCivil == inventoryCivilTab ? UiTheme.AccentColor : Color.white;
            var btnRect = new Rect(rect.x + i * (btnW + gap), rect.y, btnW, rect.height);
            if (GUI.Button(btnRect, modes[i], inventoryModeButtonStyle) && inventoryCivilTab != isCivil)
            {
                inventoryCivilTab = isCivil;
                inventoryPreviewDirty = true;
            }
        }
        GUI.contentColor = prev;
    }

    void DrawDisabledAccessorySlot(Rect rect, string slotName, Vector2 mousePos, ref string hoveredTextTip, string tip = null)
    {
        // Match the exact square tile geometry of the left column without double-dimming via GUI.enabled = false.
        float s = UiTheme.Scale;
        GUI.Box(rect, GUIContent.none, UiTheme.ButtonOff);

        float pad = Mathf.Round(InventoryIconPadding * s);
        var tileRect = new Rect(
            rect.x + pad,
            rect.y + pad,
            Mathf.Max(0f, rect.width - pad * 2f),
            Mathf.Max(0f, rect.height - pad * 2f));
        float border = Mathf.Max(1f, Mathf.Round(InventoryCellBorderInset * s));
        DrawSolidRect(tileRect, InventoryDisabledSlotTileColor);
        DrawRectOutline(tileRect, InventoryDisabledSlotBorderColor, border);

        var prev = GUI.contentColor;
        GUI.contentColor = InventoryDisabledSlotLabelColor;
        GUI.Label(tileRect, slotName, inventoryEmptySlotStyle);
        GUI.contentColor = prev;

        if (rect.Contains(mousePos))
            hoveredTextTip = tip ?? $"{slotName}: {Loc.T("sin objetos aún", "no items yet")}";
    }

    void DrawInventoryComingSoonPage(Rect rect, string description)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(InventoryInfoPadH * 2f * s);
        float headingH = Mathf.Round(InventoryPlaceholderHeadingHeight * s);
        float descH = Mathf.Round(InventoryPlaceholderDescHeight * s);
        float gap = Mathf.Round(InventoryRowGap * s);

        GUI.Box(rect, GUIContent.none, UiTheme.Window);

        float totalH = headingH + gap + descH;
        float startY = rect.y + Mathf.Floor((rect.height - totalH) * 0.5f);
        float innerW = Mathf.Max(0f, rect.width - pad * 2f);

        var prev = GUI.contentColor;
        GUI.contentColor = InventoryDimColor;
        GUI.Label(new Rect(rect.x + pad, startY, innerW, headingH), Loc.T("Próximamente", "Coming soon"), inventoryCenteredHeadingStyle);
        GUI.contentColor = prev;

        GUI.Label(new Rect(rect.x + pad, startY + headingH + gap, innerW, descH), description, inventoryDimNoteStyle);
    }

    void DrawInventoryStatsBox(Rect rect, Vector2 mousePos, ref string hoveredTextTip)
    {
        float s = UiTheme.Scale;
        float boxPadH = Mathf.Round(InventoryStatsPadH * s);
        float boxPadV = Mathf.Round(InventoryStatsPadV * s);
        float headerH = Mathf.Round(InventorySectionHeaderHeight * s);
        float colGap = Mathf.Round(InventoryColGap * s);

        GUI.Box(rect, GUIContent.none, UiTheme.Window);

        float x = rect.x + boxPadH;
        float y = rect.y + boxPadV;
        float w = Mathf.Max(0f, rect.width - boxPadH * 2f);
        float bottom = rect.yMax - boxPadV;

        GUI.Label(new Rect(x, y, w, headerH), Loc.T("Estadísticas", "Statistics"), inventoryBoxHeadingStyle);
        y += headerH + Mathf.Round(InventoryStatsHeaderGap * s);

        const int rowsPerColumn = 4;
        float availH = Mathf.Max(0f, bottom - y);
        float rowH = Mathf.Min(Mathf.Round(InventoryStatRowHeight * s), Mathf.Max(14f, Mathf.Floor(availH / rowsPerColumn)));

        float colW = Mathf.Max(0f, (w - colGap) * 0.5f);
        float leftX = x;
        float rightX = x + colW + colGap;

        var gear = guild.PlayerGear;
        string mainText = gear.MainHand?.Weapon != null ? gear.MainHand.Weapon.Damage.ToString() : "-";
        string offText = gear.OffHand?.Weapon != null ? gear.OffHand.Weapon.Damage.ToString() : "-";

        // Left column: damage rows and defences.
        float ly = y;
        DrawStatRow(new Rect(leftX, ly, colW, rowH), Loc.T("Daño principal", "Main hand dmg"), mainText);
        ly += rowH;
        DrawStatRow(new Rect(leftX, ly, colW, rowH), Loc.T("Daño secundario", "Off-hand dmg"), offText);
        ly += rowH;
        DrawHiddenStatRow(new Rect(leftX, ly, colW, rowH), HiddenStat.PhysicalDefence, mousePos, ref hoveredTextTip);
        ly += rowH;
        DrawHiddenStatRow(new Rect(leftX, ly, colW, rowH), HiddenStat.MagicalDefence, mousePos, ref hoveredTextTip);

        // Right column: the gear's weight and the speed stats.
        float ry = y;
        var carried = gear.CombatLoadout();
        var weightRow = new Rect(rightX, ry, colW, rowH);
        DrawStatRow(weightRow, Loc.T("Peso del equipo", "Gear weight"), $"{carried.Weight:0.0} kg");
        if (weightRow.Contains(mousePos))
        {
            float felt = StatRules.FeltKg(guild.PlayerStats, carried.Weight);
            hoveredTextTip = Loc.IsEnglish
                ? $"Armour {carried.ArmourKg:0.0} kg & weapons {carried.Weight - carried.ArmourKg:0.0} kg"
                  + (felt < carried.Weight - 0.05f ? $"; feels like {felt:0.0} kg with your Strength" : "")
                  + $"\nDodge: {CombatRules.DodgeVigor(carried, felt):0.0} stamina, {CombatRules.DodgeDistance(carried, 0, felt):0.0} m"
                  + $"\nSprint: {CombatRules.SprintVigor(felt):0.0} stamina/s, {CombatRules.GearSpeed(felt) * CombatRules.RunFactor(CombatTuning.PlayerBodyKg + felt) / CombatTuning.RunFactorAtBody * 100f:0}% unencumbered speed"
                  + $"\nKnockback resistance mass: {CombatRules.PlayerKg(carried, CombatRules.BodyKg(guild.PlayerLook)):0} kg"
                : $"Armadura {carried.ArmourKg:0.0} kg y armas {carried.Weight - carried.ArmourKg:0.0} kg"
                  + (felt < carried.Weight - 0.05f ? $"; con tu Fuerza lo sientes como {felt:0.0} kg" : "")
                  + $"\nPaso rápido: {CombatRules.DodgeVigor(carried, felt):0.0} de resistencia, {CombatRules.DodgeDistance(carried, 0, felt):0.0} m"
                  + $"\nCorrer: {CombatRules.SprintVigor(felt):0.0} de resistencia por segundo, {CombatRules.GearSpeed(felt) * CombatRules.RunFactor(CombatTuning.PlayerBodyKg + felt) / CombatTuning.RunFactorAtBody * 100f:0} % de la velocidad sin equipo"
                  + $"\nPeso total contra los empujes: {CombatRules.PlayerKg(carried, CombatRules.BodyKg(guild.PlayerLook)):0} kg";
        }
        ry += rowH;
        for (int i = 0; i < AllHiddenStats.Length; i++)
        {
            var stat = AllHiddenStats[i];
            if (stat == HiddenStat.PhysicalDefence || stat == HiddenStat.MagicalDefence) continue;
            if (ry + rowH > bottom + 1f) break;
            DrawHiddenStatRow(new Rect(rightX, ry, colW, rowH), stat, mousePos, ref hoveredTextTip);
            ry += rowH;
        }
    }

    void DrawHiddenStatRow(Rect rect, HiddenStat stat, Vector2 mousePos, ref string hoveredTextTip)
    {
        DrawStatRow(rect, HiddenStatText.Name(stat), HiddenStatText.Total(inventoryStats, stat));
        if (rect.Contains(mousePos))
            hoveredTextTip = HiddenStatText.Tip(inventoryStats, stat);
    }

    void DrawStatRow(Rect rect, string label, string value)
    {
        float valueW = Mathf.Min(rect.width * 0.42f, Mathf.Ceil(inventoryStatRightStyle.CalcSize(new GUIContent(value)).x) + 4f);
        float labelW = Mathf.Max(0f, rect.width - valueW);
        GUI.Label(new Rect(rect.x, rect.y, labelW, rect.height), label, inventoryStatLeftStyle);
        GUI.Label(new Rect(rect.x + labelW, rect.y, valueW, rect.height), value, inventoryStatRightStyle);
    }

    void DrawInventoryBackpackColumn(Rect rect, BossGear gear, Vector2 mousePos, ref GearItem hoveredItem, ref bool hoveredFromBackpack, ref Vector2 hoveredTipPos)
    {
        float s = UiTheme.Scale;
        float headerH = Mathf.Round(InventorySectionHeaderHeight * s);
        float smallGap = Mathf.Round(InventorySmallGap * s);
        float rowGap = Mathf.Round(InventoryRowGap * s);
        float cellGap = Mathf.Round(InventoryBackpackCellGap * s);
        float maxCell = Mathf.Round(InventoryBackpackMaxCellSize * s);

        int used = BossGear.BackpackSize - gear.FreeCells;
        GUI.Label(new Rect(rect.x, rect.y, rect.width * 0.5f, headerH), $"Mochila ({used}/{BossGear.BackpackSize})", inventoryBoxHeadingStyle);
        CoinIcons.Label(new Rect(rect.x + rect.width * 0.5f, rect.y, rect.width * 0.5f, headerH), Loc.IsEnglish ? $"Coin: {Currency.Format(guild.PlayerCopper)}" : $"Monedas: {Currency.Format(guild.PlayerCopper)}", inventoryMoneyStyle);

        float gridY = rect.y + headerH + smallGap;
        int cols = BossGear.BackpackColumns;
        int rows = BossGear.BackpackRows;
        float cellByW = Mathf.Floor((rect.width - cellGap * (cols - 1)) / cols);
        float cellByH = Mathf.Floor(((rect.height - headerH - smallGap) * InventoryBackpackGridHeightShare - cellGap * (rows - 1)) / rows);
        float cellSize = Mathf.Max(InventoryBackpackMinCellSize, Mathf.Min(maxCell, Mathf.Min(cellByW, cellByH)));
        float gridW = cellSize * cols + cellGap * (cols - 1);
        float gridX = rect.x + Mathf.Floor((rect.width - gridW) * 0.5f);

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int index = r * cols + c;
                var cellRect = new Rect(gridX + c * (cellSize + cellGap), gridY + r * (cellSize + cellGap), cellSize, cellSize);
                DrawBackpackCell(cellRect, index, gear.Backpack[index], mousePos, ref hoveredItem, ref hoveredFromBackpack, ref hoveredTipPos);
            }
        }

        float y = gridY + rows * cellSize + (rows - 1) * cellGap + rowGap;
        if (y >= rect.yMax) return;

        var selectedItem = selectedBackpackIndex >= 0 && selectedBackpackIndex < BossGear.BackpackSize
            ? gear.Backpack[selectedBackpackIndex]
            : null;
        bool canStoreWeapon = BossRole
            && selectedItem != null
            && selectedItem.Kind == GearKind.Weapon
            && selectedItem.Weapon != null
            && (AtStorage || AtShopCounter)
            && guild.Storage.Count < guild.WeaponStorageCapacity;
        bool canStoreResource = BossRole
            && selectedItem != null
            && selectedItem.Kind == GearKind.Resource
            && selectedItem.Count > 0
            && !Guild.IsGoods(guild.Story?.FindResource(selectedItem.ResourceId))
            && (AtStorage || AtShopCounter)
            && guild.StockUnits < guild.StockCapacity;

        if (canStoreWeapon || canStoreResource)
        {
            float btnH = Mathf.Round(BossButtonHeight * s);
            if (y + btnH <= rect.yMax)
            {
                if (GUI.Button(new Rect(rect.x, y, rect.width, btnH), Loc.T("Guardar en almacén", "Move to storeroom"), UiTheme.Button))
                {
                    if (canStoreWeapon) MoveSelectedWeaponToStorage();
                    else MoveSelectedResourceToStorage();
                }
                y += btnH + smallGap;
            }
        }

        if (Time.unscaledTime < inventoryErrorUntil && !string.IsNullOrEmpty(inventoryErrorText))
        {
            float errH = Mathf.Round(InventoryErrorLineHeight * s);
            if (y + errH <= rect.yMax)
            {
                GUI.Label(new Rect(rect.x, y, rect.width, errH), inventoryErrorText, inventoryErrorStyle);
                y += errH + smallGap;
            }
        }

        float remainingH = rect.yMax - y;
        if (remainingH <= 0f) return;

        var hintStyle = UiTheme.WindowSmall;
        string controlsText = Loc.T(
            "Clic izq.: seleccionar · Clic der. o doble clic: equipar / quitar\nShift + clic der.: mano secundaria",
            "Left-click: select · Right / double-click: equip / unequip\nShift + right-click: off-hand");
        float hintH = Mathf.Min(remainingH, hintStyle.CalcHeight(new GUIContent(controlsText), rect.width) + 2f);
        GUI.Label(new Rect(rect.x, y, rect.width, hintH), controlsText, hintStyle);

        float selY = y + hintH + rowGap;
        float selH = rect.yMax - selY;
        if (selectedBackpackIndex >= 0 && selH >= Mathf.Round(InventoryBackpackMinSummaryHeight * s))
        {
            var sel = gear.Backpack[selectedBackpackIndex];
            if (sel != null) DrawSelectedBackpackSummary(new Rect(rect.x, selY, rect.width, selH), sel);
        }
    }

    void DrawSelectedBackpackSummary(Rect rect, GearItem item)
    {
        float s = UiTheme.Scale;
        float padH = Mathf.Round(InventoryStatsPadH * s);
        float padV = Mathf.Round(InventoryStatsPadV * s);
        GUI.Box(rect, GUIContent.none, UiTheme.Window);

        float x = rect.x + padH;
        float y = rect.y + padV;
        float w = Mathf.Max(0f, rect.width - padH * 2f);
        float bottom = rect.yMax - padV;

        var prev = GUI.contentColor;
        string name = GearText.Name(item, guild);
        float nameH = inventoryTipTitleStyle.CalcHeight(new GUIContent(name), w);
        GUI.contentColor = GearText.RarityColor(item);
        GUI.Label(new Rect(x, y, w, Mathf.Min(nameH, bottom - y)), name, inventoryTipTitleStyle);
        y += nameH + 2f;

        GUI.contentColor = UiTheme.TextColor;
        string typeLine = GearText.TypeLine(item);
        if (!string.IsNullOrEmpty(typeLine) && y < bottom)
        {
            float typeH = inventoryTipBodyStyle.CalcHeight(new GUIContent(typeLine), w);
            GUI.Label(new Rect(x, y, w, Mathf.Min(typeH, bottom - y)), typeLine, inventoryTipBodyStyle);
            y += typeH + 2f;
        }
        if (item.Kind == GearKind.Resource)
        {
            string countLine = ResourceText.CountLine(item);
            if (!string.IsNullOrEmpty(countLine) && y < bottom)
            {
                float lineH = inventoryTipBodyStyle.CalcHeight(new GUIContent(countLine), w);
                GUI.Label(new Rect(x, y, w, Mathf.Min(lineH, bottom - y)), countLine, inventoryTipBodyStyle);
                y += lineH + 1f;
            }
            string priceLine = ResourceText.PriceLine(guild, item);
            if (!string.IsNullOrEmpty(priceLine) && y < bottom)
            {
                float lineH = inventoryTipBodyStyle.CalcHeight(new GUIContent(CoinIcons.TextForMeasure(priceLine, inventoryTipBodyStyle.richText)), w);
                CoinIcons.Label(new Rect(x, y, w, Mathf.Min(lineH, bottom - y)), priceLine, inventoryTipBodyStyle);
            }
        }
        else
        {
            foreach (var statLine in GearText.StatLines(item))
            {
                if (y >= bottom) break;
                float lineH = inventoryTipBodyStyle.CalcHeight(new GUIContent(statLine), w);
                GUI.Label(new Rect(x, y, w, Mathf.Min(lineH, bottom - y)), statLine, inventoryTipBodyStyle);
                y += lineH + 1f;
            }
            var magicLines = GearText.PassiveLines(item);
            for (int i = 0; i < magicLines.Count && y < bottom; i++)
            {
                GUI.contentColor = GearText.PassiveColor(magicLines[i].tier);
                float lineH = inventoryTipBodyStyle.CalcHeight(new GUIContent(magicLines[i].text), w);
                GUI.Label(new Rect(x, y, w, Mathf.Min(lineH, bottom - y)), magicLines[i].text, inventoryTipBodyStyle);
                y += lineH + 1f;
            }
        }
        GUI.contentColor = prev;
    }

    bool DrawEquippedSlotButton(Rect rect, string slotLabel, GearItem item, InventoryClickKind clickKind, int clickIndex, Vector2 mousePos, ref GearItem hoveredItem, ref string hoveredTextTip)
    {
        bool unequip = false;
        var evt = Event.current;
        if (item != null && evt != null && evt.type == EventType.MouseDown && evt.button == 1 && rect.Contains(evt.mousePosition))
        {
            unequip = true;
            evt.Use();
        }

        if (GUI.Button(rect, GUIContent.none, item != null ? UiTheme.Button : UiTheme.ButtonOff))
        {
            if (item != null && RegisterInventoryClick(clickKind, clickIndex))
                unequip = true;
        }

        if (item != null)
        {
            DrawItemTile(rect, item);
            if (rect.Contains(mousePos))
                hoveredItem = item;
        }
        else
        {
            GUI.Label(rect, slotLabel, inventoryEmptySlotStyle);
            if (rect.Contains(mousePos))
                hoveredTextTip = $"{slotLabel} ({Loc.T("vacío", "empty")})";
        }

        return unequip;
    }

    void DrawBackpackCell(Rect rect, int index, GearItem item, Vector2 mousePos, ref GearItem hoveredItem, ref bool hoveredFromBackpack, ref Vector2 hoveredTipPos)
    {
        var evt = Event.current;
        QuickBarDragSource(rect, item);
        if (item != null && evt != null && evt.type == EventType.MouseDown && evt.button == 1 && rect.Contains(evt.mousePosition))
        {
            if (item.Kind == GearKind.Resource)
            {
                selectedBackpackIndex = index;
                if (item.IsTorch)
                    TryEquipFromBackpack(index, true);
                else if (Guild.JobForBook(item.ResourceId).HasValue)
                    TryReadJobBookFromBackpack(index);
                else if (item.ResourceId == ShowcaseTuning.AxeId || item.ResourceId == ShowcaseTuning.RodId)
                    ShowPassiveToolBackpackHint(item.ResourceId);
                else ChooseAmmoFromBackpack(item);
            }
            else
            {
                bool offHand = evt.shift || IsShiftHeld();
                TryEquipFromBackpack(index, offHand);
            }
            evt.Use();
            return;
        }

        if (GUI.Button(rect, GUIContent.none, item != null ? UiTheme.Button : UiTheme.ButtonOff))
        {
            if (item != null)
            {
                selectedBackpackIndex = index;
                if (item.Kind == GearKind.Resource)
                {
                    if (item.IsTorch && RegisterInventoryClick(InventoryClickKind.Backpack, index))
                        TryEquipFromBackpack(index, true);
                    else if (Guild.JobForBook(item.ResourceId).HasValue && RegisterInventoryClick(InventoryClickKind.Backpack, index))
                        TryReadJobBookFromBackpack(index);
                    else if ((item.ResourceId == ShowcaseTuning.AxeId || item.ResourceId == ShowcaseTuning.RodId)
                        && RegisterInventoryClick(InventoryClickKind.Backpack, index))
                        ShowPassiveToolBackpackHint(item.ResourceId);
                    else if (Ammo.IsAmmo(item.ResourceId) && RegisterInventoryClick(InventoryClickKind.Backpack, index))
                        ChooseAmmoFromBackpack(item);
                }
                else if (RegisterInventoryClick(InventoryClickKind.Backpack, index))
                {
                    TryEquipFromBackpack(index, false);
                }
            }
            else
            {
                selectedBackpackIndex = -1;
            }
        }

        var current = guild.PlayerGear.Backpack[index];
        if (current != null)
        {
            DrawItemTile(rect, current);
            if (index == inventoryForcedHover)
            {
                hoveredItem = current;
                hoveredFromBackpack = true;
                hoveredTipPos = rect.center;
            }
            else if (inventoryForcedHover < 0 && rect.Contains(mousePos))
            {
                hoveredItem = current;
                hoveredFromBackpack = true;
                hoveredTipPos = mousePos;
            }
        }

        if (index == selectedBackpackIndex && current != null)
            DrawRectOutline(rect, UiTheme.AccentColor, Mathf.Round(InventorySelectionBorder * UiTheme.Scale));
        // The arrows or bolts the quiver shoots: a green frame.
        else if (current != null && current.Kind == GearKind.Resource && Ammo.KindOf(current.ResourceId) is AmmoKind kind && guild.PlayerGear.ChosenAmmo(kind) == current.ResourceId)
            DrawRectOutline(rect, UiTheme.ToneColor(UiTheme.Tone.Good, UiTheme.WindowText), Mathf.Max(1f, Mathf.Round(UiTheme.Scale)));
    }

    // Right click or double click on arrows or bolts: the quiver shoots those from now on.
    void ChooseAmmoFromBackpack(GearItem item)
    {
        if (item == null || !guild.PlayerGear.ChooseAmmo(item.ResourceId)) return;
        ShowFloatingNote($"Carcaj: {ResourceText.Name(guild, item)}");
        Save();
    }

    void DrawItemTile(Rect cellRect, GearItem item)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(InventoryIconPadding * s);
        var iconRect = new Rect(
            cellRect.x + pad,
            cellRect.y + pad,
            Mathf.Max(0f, cellRect.width - pad * 2f),
            Mathf.Max(0f, cellRect.height - pad * 2f));

        Color rarityColor = GearText.RarityColor(item);
        Color frameColor = GearText.OutlineColor(item);
        string placeholderName = item.Kind == GearKind.Resource ? ResourceText.Name(guild, item) : null;
        GearIcons.Draw(iconRect, item, frameColor, placeholderName);

        float borderInset = Mathf.Max(1f, Mathf.Round(InventoryCellBorderInset * s));
        var prev = GUI.contentColor;
        GUI.contentColor = rarityColor;

        if (item.Kind != GearKind.Garment)
        {
            GUI.Label(
                new Rect(iconRect.x + borderInset, iconRect.y + borderInset, Mathf.Max(0f, iconRect.width - borderInset * 2f), Mathf.Round(13f * s)),
                RarityLetter(item.Rarity),
                inventoryCellRarityStyle);
        }

        if (item.Kind == GearKind.Resource)
        {
            GUI.contentColor = Color.white;
            float countH = Mathf.Min(Mathf.Round(InventoryCellStripHeight * s), Mathf.Max(0f, iconRect.height - borderInset * 2f));
            var countRect = new Rect(
                iconRect.x + borderInset,
                iconRect.yMax - borderInset - countH,
                Mathf.Max(0f, iconRect.width - borderInset * 2f),
                countH);
            string label = item.IsTorch && item.Count == 1
                ? $"{Mathf.FloorToInt(item.Fuel / 60f)}:{Mathf.FloorToInt(item.Fuel % 60f):00}"
                : $"x{item.Count}";
            GUI.Label(countRect, label, inventoryCellCountStyle);
        }
        else
        {
            float stripH = Mathf.Min(Mathf.Round(InventoryCellStripHeight * s), Mathf.Max(0f, iconRect.height - borderInset * 2f));
            var stripRect = new Rect(
                iconRect.x + borderInset,
                iconRect.yMax - borderInset - stripH,
                Mathf.Max(0f, iconRect.width - borderInset * 2f),
                stripH);
            DrawSolidRect(stripRect, InventoryCellStripColor);
            GUI.Label(stripRect, CellAbbreviation(item), inventoryCellLabelStyle);
            if (item.Slot == GearSlot.Stockings && item.Tint != 0) // the crafter's knit colour above the name strip
            {
                float swatchH = Mathf.Max(2f, Mathf.Round(InventorySwatchHeight * s));
                DrawSolidRect(new Rect(stripRect.x, stripRect.y - swatchH, stripRect.width, swatchH), StockingGear.Unpack(item.Tint));
            }
        }

        GUI.contentColor = prev;
    }

    void DrawInventoryBottomBar(Rect tabsRect, Rect rightBarRect)
    {
        var pageLabels = Loc.Pick(InventoryPageLabels, InventoryPageLabelsEn);
        float s = UiTheme.Scale;
        float tabGap = Mathf.Round(InventorySmallGap * s);
        int tabCount = InventoryTabOrder.Length;
        // Each tab gets its label's width plus an even share of what is left (or scaled down cleanly if tight).
        float labelsW = 0f;
        for (int i = 0; i < tabCount; i++) labelsW += inventoryTabButtonStyle.CalcSize(new GUIContent(pageLabels[i])).x;
        float availLabelsW = Mathf.Max(1f, tabsRect.width - tabGap * (tabCount - 1));
        float fitScale = Mathf.Min(1f, availLabelsW / Mathf.Max(1f, labelsW));
        float spare = Mathf.Max(0f, availLabelsW - labelsW) / Mathf.Max(1, tabCount);
        float tabX = tabsRect.x;

        var prev = GUI.contentColor;
        for (int i = 0; i < tabCount; i++)
        {
            var page = InventoryTabOrder[i];
            bool selected = page == inventoryPage;
            bool placeholder = IsPlaceholderInventoryPage(page);
            if (placeholder)
                GUI.contentColor = selected ? InventoryPlaceholderActiveTabColor : InventoryDimColor;
            else
                GUI.contentColor = selected ? UiTheme.AccentColor : Color.white;

            float tabW = inventoryTabButtonStyle.CalcSize(new GUIContent(pageLabels[i])).x * fitScale + spare;
            var r = new Rect(tabX, tabsRect.y, tabW, tabsRect.height);
            tabX += tabW + tabGap;
            if (GUI.Button(r, pageLabels[i], inventoryTabButtonStyle) && inventoryPage != page)
                SelectInventoryPage(page);
        }
        GUI.contentColor = prev;

        DrawInventoryCloseKeyHint(rightBarRect);

        float closeW = Mathf.Round(BossCloseButtonWidth * s);
        var closeRect = new Rect(rightBarRect.xMax - closeW, rightBarRect.y, closeW, rightBarRect.height);
        if (GUI.Button(closeRect, Loc.T("Cerrar", "Close"), UiTheme.Button))
            CloseInventoryMenu();
    }

    void DrawInventoryCloseKeyHint(Rect barRect)
    {
        float s = UiTheme.Scale;
        float minKeyW = Mathf.Round(22f * s);
        float gap = Mathf.Round(5f * s);

        var tabContent = new GUIContent("Tab");
        Vector2 tabSize = UiTheme.KeyCap.CalcSize(tabContent);
        float tabW = Mathf.Max(minKeyW, Mathf.Ceil(tabSize.x) + 2f);

        var oContent = new GUIContent(Loc.T("o", "or"));
        Vector2 oSize = UiTheme.WindowSmall.CalcSize(oContent);
        float oW = Mathf.Ceil(oSize.x) + 2f;

        var escContent = new GUIContent("Esc");
        Vector2 escSize = UiTheme.KeyCap.CalcSize(escContent);
        float escW = Mathf.Max(minKeyW, Mathf.Ceil(escSize.x) + 2f);

        var closeContent = new GUIContent(Loc.T("cerrar", "close"));
        Vector2 closeSize = UiTheme.WindowSmall.CalcSize(closeContent);
        float closeW = Mathf.Ceil(closeSize.x) + 2f;

        float rowH = Mathf.Max(Mathf.Ceil(tabSize.y), Mathf.Ceil(escSize.y));
        float y = barRect.y + Mathf.Floor((barRect.height - rowH) * 0.5f);
        float x = barRect.x;

        GUI.Label(new Rect(x, y, tabW, rowH), tabContent, UiTheme.KeyCap);
        x += tabW + gap;
        GUI.Label(new Rect(x, y, oW, rowH), oContent, UiTheme.WindowSmall);
        x += oW + gap;
        GUI.Label(new Rect(x, y, escW, rowH), escContent, UiTheme.KeyCap);
        x += escW + gap;
        GUI.Label(new Rect(x, y, closeW, rowH), closeContent, UiTheme.WindowSmall);
    }

    void DrawInventoryItemTooltip(GearItem item, bool fromBackpack, BossGear gear, Vector2 anchorPos, bool showActionHint = true, int? resourceCountOverride = null)
    {
        if (item == null) return;
        switch (item.Kind)
        {
            case GearKind.Resource:
                DrawResourceItemTooltip(item, anchorPos, resourceCountOverride);
                return;
            case GearKind.Garment:
                DrawGarmentItemTooltip(item, fromBackpack, anchorPos, showActionHint);
                return;
            default:
                DrawCombatGearTooltip(item, fromBackpack, gear, anchorPos, showActionHint);
                return;
        }
    }

    void DrawCombatGearTooltip(GearItem item, bool fromBackpack, BossGear gear, Vector2 anchorPos, bool showActionHint)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(InventoryTooltipPadding * s);
        float border = Mathf.Max(2f, Mathf.Round(InventoryTooltipBorder * s));
        float tipW = Mathf.Min(Mathf.Round(InventoryTooltipWidth * s), Screen.width - 16f);
        float textW = Mathf.Max(40f, tipW - pad * 2f);
        float lineGap = Mathf.Round(InventoryTooltipLineGap * s);
        float sectionGap = Mathf.Round(InventoryTooltipSectionGap * s);
        float compareGap = Mathf.Round(InventoryTooltipCompareGap * s);
        float dividerH = Mathf.Max(1f, Mathf.Round(InventoryTooltipDividerHeight * s));
        float iconSize = Mathf.Round(InventoryTooltipIconSize * s);
        float iconGap = Mathf.Round(InventoryTooltipIconGap * s);
        float headerTextW = Mathf.Max(40f, textW - iconSize - iconGap);

        string name = GearText.Name(item, guild);
        string rarityLine = GearText.RarityLine(item);
        string typeLine = GearText.TypeLine(item);
        if (GearText.MakerLine(item) is string maker && maker != "") typeLine += "\n" + maker;
        string baseStat = GearText.BaseStatLine(item);

        string compareShort = null;
        string compareFull = null;
        Color compareColor = InventoryDimColor;
        if (fromBackpack)
            TryBuildComparison(item, gear, out compareShort, out compareFull, out compareColor);

        var passives = GearText.PassiveLines(item);
        int socketCount = GearText.SocketCount(item);
        string hintLine = showActionHint ? (fromBackpack ? Loc.T("Clic der.: equipar", "Right-click: equip") : Loc.T("Clic der.: quitar", "Right-click: unequip")) : null;

        float nameH = inventoryTipTitleStyle.CalcHeight(new GUIContent(name), headerTextW);
        float rarityH = !string.IsNullOrEmpty(rarityLine)
            ? inventoryTipBodyStyle.CalcHeight(new GUIContent(rarityLine), headerTextW)
            : 0f;
        float typeH = !string.IsNullOrEmpty(typeLine)
            ? inventoryTipBodyStyle.CalcHeight(new GUIContent(typeLine), headerTextW)
            : 0f;
        float headerTextH = nameH + (rarityH > 0f ? lineGap + rarityH : 0f) + (typeH > 0f ? lineGap + typeH : 0f);
        float headerH = Mathf.Max(iconSize, headerTextH);

        float totalH = pad * 2f + headerH;

        bool compareInline = false;
        Vector2 baseSingle = Vector2.zero;
        Vector2 cmpSingle = Vector2.zero;
        float baseStatH = 0f;
        float compareWrapH = 0f;
        if (!string.IsNullOrEmpty(baseStat))
        {
            totalH += sectionGap + dividerH + sectionGap;
            baseSingle = inventoryTipStatStyle.CalcSize(new GUIContent(baseStat));
            if (!string.IsNullOrEmpty(compareShort))
            {
                cmpSingle = inventoryTipBodyStyle.CalcSize(new GUIContent(compareShort));
                compareInline = baseSingle.x + compareGap + cmpSingle.x <= textW;
            }
            if (compareInline)
            {
                baseStatH = Mathf.Max(baseSingle.y, cmpSingle.y);
                totalH += baseStatH;
            }
            else
            {
                baseStatH = inventoryTipStatStyle.CalcHeight(new GUIContent(baseStat), textW);
                totalH += baseStatH;
                if (!string.IsNullOrEmpty(compareFull))
                {
                    compareWrapH = inventoryTipBodyStyle.CalcHeight(new GUIContent(compareFull), textW);
                    totalH += lineGap + compareWrapH;
                }
            }
        }

        float passivesHeadingH = 0f;
        float[] passiveHeights = null;
        if (passives.Count > 0)
        {
            passivesHeadingH = inventoryTipHeadingStyle.CalcHeight(new GUIContent(Loc.T("Pasivas", "Passives")), textW);
            passiveHeights = new float[passives.Count];
            totalH += sectionGap + passivesHeadingH;
            for (int i = 0; i < passives.Count; i++)
            {
                passiveHeights[i] = inventoryTipBodyStyle.CalcHeight(new GUIContent(passives[i].text), textW);
                totalH += lineGap + passiveHeights[i];
            }
        }

        float socketsHeadingH = 0f;
        float socketDiameter = Mathf.Round(InventoryTooltipSocketDiameter * s);
        float socketGap = Mathf.Round(InventoryTooltipSocketGap * s);
        int socketsPerRow = Mathf.Max(1, Mathf.FloorToInt((textW + socketGap) / (socketDiameter + socketGap)));
        int socketRows = socketCount > 0 ? Mathf.CeilToInt((float)socketCount / socketsPerRow) : 0;
        if (socketCount > 0)
        {
            socketsHeadingH = inventoryTipHeadingStyle.CalcHeight(new GUIContent(Loc.T("Ranuras de joyería mágica", "Socket slots")), textW);
            totalH += sectionGap + socketsHeadingH + lineGap + socketRows * socketDiameter + Mathf.Max(0, socketRows - 1) * socketGap;
        }

        float hintH = 0f;
        if (!string.IsNullOrEmpty(hintLine))
        {
            hintH = inventoryTipHintStyle.CalcHeight(new GUIContent(hintLine), textW);
            totalH += sectionGap + hintH;
        }

        var tipRect = PositionTooltipRect(anchorPos, tipW, totalH);
        Color rarityColor = GearText.RarityColor(item);
        Color outlineColor = GearText.OutlineColor(item);
        DrawTooltipBackground(tipRect, outlineColor, border);

        float x = tipRect.x + pad;
        float y = tipRect.y + pad;
        var prev = GUI.contentColor;

        DrawTooltipHeaderIcon(new Rect(x, y, iconSize, iconSize), item, rarityColor, outlineColor, null);

        float headerTextX = x + iconSize + iconGap;
        float hy = y;
        GUI.contentColor = rarityColor;
        GUI.Label(new Rect(headerTextX, hy, headerTextW, nameH), name, inventoryTipTitleStyle);
        hy += nameH;

        if (!string.IsNullOrEmpty(rarityLine))
        {
            hy += lineGap;
            GUI.contentColor = rarityColor;
            GUI.Label(new Rect(headerTextX, hy, headerTextW, rarityH), rarityLine, inventoryTipBodyStyle);
            hy += rarityH;
        }

        if (!string.IsNullOrEmpty(typeLine))
        {
            hy += lineGap;
            GUI.contentColor = InventoryDimColor;
            GUI.Label(new Rect(headerTextX, hy, headerTextW, typeH), typeLine, inventoryTipBodyStyle);
        }

        y += headerH;

        if (!string.IsNullOrEmpty(baseStat))
        {
            y += sectionGap;
            DrawSolidRect(new Rect(x, y, textW, dividerH), InventoryTooltipDividerColor);
            y += dividerH + sectionGap;

            GUI.contentColor = UiTheme.TextColor;
            if (compareInline)
            {
                GUI.Label(new Rect(x, y, baseSingle.x + 2f, baseStatH), baseStat, inventoryTipStatStyle);
                float cmpY = y + Mathf.Floor((baseStatH - cmpSingle.y) * 0.5f);
                GUI.contentColor = compareColor;
                GUI.Label(new Rect(x + baseSingle.x + compareGap, cmpY, cmpSingle.x + 2f, cmpSingle.y), compareShort, inventoryTipBodyStyle);
                y += baseStatH;
            }
            else
            {
                GUI.Label(new Rect(x, y, textW, baseStatH), baseStat, inventoryTipStatStyle);
                y += baseStatH;
                if (!string.IsNullOrEmpty(compareFull))
                {
                    y += lineGap;
                    GUI.contentColor = compareColor;
                    GUI.Label(new Rect(x, y, textW, compareWrapH), compareFull, inventoryTipBodyStyle);
                    y += compareWrapH;
                }
            }
        }

        if (passives.Count > 0)
        {
            y += sectionGap;
            GUI.contentColor = InventoryDimColor;
            GUI.Label(new Rect(x, y, textW, passivesHeadingH), Loc.T("Pasivas", "Passives"), inventoryTipHeadingStyle);
            y += passivesHeadingH;
            for (int i = 0; i < passives.Count; i++)
            {
                y += lineGap;
                GUI.contentColor = GearText.PassiveColor(passives[i].tier);
                GUI.Label(new Rect(x, y, textW, passiveHeights[i]), passives[i].text, inventoryTipBodyStyle);
                y += passiveHeights[i];
            }
        }

        if (socketCount > 0)
        {
            y += sectionGap;
            GUI.contentColor = InventoryDimColor;
            GUI.Label(new Rect(x, y, textW, socketsHeadingH), Loc.T("Ranuras de joyería mágica", "Socket slots"), inventoryTipHeadingStyle);
            y += socketsHeadingH + lineGap;
            DrawEmptySocketRings(x, y, socketCount, socketsPerRow, socketDiameter, socketGap);
            y += socketRows * socketDiameter + Mathf.Max(0, socketRows - 1) * socketGap;
        }

        if (!string.IsNullOrEmpty(hintLine))
        {
            y += sectionGap;
            GUI.contentColor = InventoryDimColor;
            GUI.Label(new Rect(x, y, textW, hintH), hintLine, inventoryTipHintStyle);
        }

        GUI.contentColor = prev;
    }

    void DrawGarmentItemTooltip(GearItem item, bool fromBackpack, Vector2 anchorPos, bool showActionHint)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(InventoryTooltipPadding * s);
        float border = Mathf.Max(2f, Mathf.Round(InventoryTooltipBorder * s));
        float tipW = Mathf.Min(Mathf.Round(InventoryTooltipWidth * s), Screen.width - 16f);
        float textW = Mathf.Max(40f, tipW - pad * 2f);
        float lineGap = Mathf.Round(InventoryTooltipLineGap * s);
        float sectionGap = Mathf.Round(InventoryTooltipSectionGap * s);
        float dividerH = Mathf.Max(1f, Mathf.Round(InventoryTooltipDividerHeight * s));
        float iconSize = Mathf.Round(InventoryTooltipIconSize * s);
        float iconGap = Mathf.Round(InventoryTooltipIconGap * s);
        float headerTextW = Mathf.Max(40f, textW - iconSize - iconGap);

        string name = GearText.Name(item);
        string typeLine = GearText.TypeLine(item);
        string qualityLine = $"{Loc.T("Calidad", "Quality")}: {DisplayText.Of(item.Rarity)}";
        string noBonusLine = Loc.T("Sin bonificaciones", "No stat bonuses");
        string hintLine = showActionHint ? (fromBackpack ? Loc.T("Clic der.: equipar", "Right-click: equip") : Loc.T("Clic der.: quitar", "Right-click: unequip")) : null;

        float nameH = inventoryTipTitleStyle.CalcHeight(new GUIContent(name), headerTextW);
        float typeH = inventoryTipBodyStyle.CalcHeight(new GUIContent(typeLine), headerTextW);
        float headerH = Mathf.Max(iconSize, nameH + lineGap + typeH);
        float qualityH = inventoryTipBodyStyle.CalcHeight(new GUIContent(qualityLine), textW);
        float noBonusH = inventoryTipBodyStyle.CalcHeight(new GUIContent(noBonusLine), textW);
        float hintH = !string.IsNullOrEmpty(hintLine) ? inventoryTipHintStyle.CalcHeight(new GUIContent(hintLine), textW) : 0f;

        float totalH = pad * 2f + headerH + sectionGap + dividerH + sectionGap + qualityH + lineGap + noBonusH;
        if (hintH > 0f) totalH += sectionGap + hintH;

        var tipRect = PositionTooltipRect(anchorPos, tipW, totalH);
        Color rarityColor = GearText.RarityColor(item);
        Color outlineColor = GearText.OutlineColor(item);
        DrawTooltipBackground(tipRect, outlineColor, border);

        float x = tipRect.x + pad;
        float y = tipRect.y + pad;
        var prev = GUI.contentColor;

        DrawTooltipHeaderIcon(new Rect(x, y, iconSize, iconSize), item, rarityColor, outlineColor, null);

        float headerTextX = x + iconSize + iconGap;
        GUI.contentColor = rarityColor;
        GUI.Label(new Rect(headerTextX, y, headerTextW, nameH), name, inventoryTipTitleStyle);
        GUI.contentColor = InventoryDimColor;
        GUI.Label(new Rect(headerTextX, y + nameH + lineGap, headerTextW, typeH), typeLine, inventoryTipBodyStyle);

        y += headerH + sectionGap;
        DrawSolidRect(new Rect(x, y, textW, dividerH), InventoryTooltipDividerColor);
        y += dividerH + sectionGap;

        GUI.contentColor = UiTheme.TextColor;
        GUI.Label(new Rect(x, y, textW, qualityH), qualityLine, inventoryTipBodyStyle);
        y += qualityH + lineGap;

        GUI.contentColor = InventoryDimColor;
        GUI.Label(new Rect(x, y, textW, noBonusH), noBonusLine, inventoryTipBodyStyle);
        y += noBonusH;

        if (hintH > 0f)
        {
            y += sectionGap;
            GUI.contentColor = InventoryDimColor;
            GUI.Label(new Rect(x, y, textW, hintH), hintLine, inventoryTipHintStyle);
        }

        GUI.contentColor = prev;
    }

    void DrawResourceItemTooltip(GearItem item, Vector2 anchorPos, int? resourceCountOverride)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(InventoryTooltipPadding * s);
        float border = Mathf.Max(2f, Mathf.Round(InventoryTooltipBorder * s));
        float tipW = Mathf.Min(Mathf.Round(InventoryTooltipWidth * s), Screen.width - 16f);
        float textW = Mathf.Max(40f, tipW - pad * 2f);
        float lineGap = Mathf.Round(InventoryTooltipLineGap * s);
        float sectionGap = Mathf.Round(InventoryTooltipSectionGap * s);
        float dividerH = Mathf.Max(1f, Mathf.Round(InventoryTooltipDividerHeight * s));
        float iconSize = Mathf.Round(InventoryTooltipIconSize * s);
        float iconGap = Mathf.Round(InventoryTooltipIconGap * s);
        float headerTextW = Mathf.Max(40f, textW - iconSize - iconGap);

        string name = ResourceText.Name(guild, item);
        string rarityLine = ResourceText.RarityLine(item);
        string countLine = ResourceText.CountLine(item, resourceCountOverride);
        string priceLine = ResourceText.PriceLine(guild, item);
        var purposeLines = ResourceText.PurposeLines(guild, item);

        float nameH = inventoryTipTitleStyle.CalcHeight(new GUIContent(name), headerTextW);
        float rarityH = inventoryTipBodyStyle.CalcHeight(new GUIContent(rarityLine), headerTextW);
        float headerH = Mathf.Max(iconSize, nameH + lineGap + rarityH);
        float countH = inventoryTipBodyStyle.CalcHeight(new GUIContent(countLine), textW);
        float priceH = !string.IsNullOrEmpty(priceLine) ? inventoryTipBodyStyle.CalcHeight(new GUIContent(priceLine), textW) : 0f;

        float totalH = pad * 2f + headerH + sectionGap + dividerH + sectionGap + countH;
        if (priceH > 0f) totalH += lineGap + priceH;

        float purposeHeadingH = 0f;
        float[] purposeHeights = null;
        if (purposeLines.Count > 0)
        {
            purposeHeadingH = inventoryTipHeadingStyle.CalcHeight(new GUIContent("Sirve para"), textW);
            purposeHeights = new float[purposeLines.Count];
            totalH += sectionGap + purposeHeadingH;
            for (int i = 0; i < purposeLines.Count; i++)
            {
                purposeHeights[i] = inventoryTipBodyStyle.CalcHeight(new GUIContent(purposeLines[i]), textW);
                totalH += lineGap + purposeHeights[i];
            }
        }

        var tipRect = PositionTooltipRect(anchorPos, tipW, totalH);
        Color rarityColor = GearText.RarityColor(item);
        Color outlineColor = GearText.OutlineColor(item);
        DrawTooltipBackground(tipRect, outlineColor, border);

        float x = tipRect.x + pad;
        float y = tipRect.y + pad;
        var prev = GUI.contentColor;

        DrawTooltipHeaderIcon(new Rect(x, y, iconSize, iconSize), item, rarityColor, outlineColor, name);

        float headerTextX = x + iconSize + iconGap;
        GUI.contentColor = rarityColor;
        GUI.Label(new Rect(headerTextX, y, headerTextW, nameH), name, inventoryTipTitleStyle);
        GUI.Label(new Rect(headerTextX, y + nameH + lineGap, headerTextW, rarityH), rarityLine, inventoryTipBodyStyle);

        y += headerH + sectionGap;
        DrawSolidRect(new Rect(x, y, textW, dividerH), InventoryTooltipDividerColor);
        y += dividerH + sectionGap;

        GUI.contentColor = UiTheme.TextColor;
        GUI.Label(new Rect(x, y, textW, countH), countLine, inventoryTipBodyStyle);
        y += countH;

        if (priceH > 0f)
        {
            y += lineGap;
            CoinIcons.Label(new Rect(x, y, textW, priceH), priceLine, inventoryTipBodyStyle);
            y += priceH;
        }

        if (purposeLines.Count > 0)
        {
            y += sectionGap;
            GUI.contentColor = InventoryDimColor;
            GUI.Label(new Rect(x, y, textW, purposeHeadingH), "Sirve para", inventoryTipHeadingStyle);
            y += purposeHeadingH;
            GUI.contentColor = UiTheme.TextColor;
            for (int i = 0; i < purposeLines.Count; i++)
            {
                y += lineGap;
                GUI.Label(new Rect(x, y, textW, purposeHeights[i]), purposeLines[i], inventoryTipBodyStyle);
                y += purposeHeights[i];
            }
        }

        GUI.contentColor = prev;
    }

    void DrawTooltipHeaderIcon(Rect iconRect, GearItem item, Color rarityColor, Color outlineColor, string placeholderName)
    {
        GearIcons.Draw(iconRect, item, outlineColor, placeholderName);
        if (item.Kind != GearKind.Garment)
        {
            float s = UiTheme.Scale;
            float borderInset = Mathf.Max(1f, Mathf.Round(InventoryCellBorderInset * s));
            GUI.contentColor = rarityColor;
            GUI.Label(
                new Rect(iconRect.x + borderInset, iconRect.y + borderInset, Mathf.Max(0f, iconRect.width - borderInset * 2f), Mathf.Round(13f * s)),
                RarityLetter(item.Rarity),
                inventoryCellRarityStyle);
        }
    }

    static void DrawEmptySocketRings(float x, float y, int count, int perRow, float diameter, float gap)
    {
        var tex = SocketRingTex();
        var prev = GUI.color;
        GUI.color = InventoryTooltipSocketRingColor;
        for (int i = 0; i < count; i++)
        {
            int col = i % perRow;
            int row = i / perRow;
            var r = new Rect(x + col * (diameter + gap), y + row * (diameter + gap), diameter, diameter);
            GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
        }
        GUI.color = prev;
    }

    static Texture2D SocketRingTex()
    {
        if (inventorySocketRingTex != null) return inventorySocketRingTex;
        int size = InventorySocketRingTexSize;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        float center = (size - 1) * 0.5f;
        var pixels = new Color[size * size];
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float dx = px - center;
                float dy = py - center;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float outer = Mathf.Clamp01(InventorySocketRingOuterRadius - dist + 0.5f);
                float inner = Mathf.Clamp01(dist - InventorySocketRingInnerRadius + 0.5f);
                pixels[py * size + px] = new Color(1f, 1f, 1f, outer * inner);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        inventorySocketRingTex = tex;
        return inventorySocketRingTex;
    }

    void DrawInventoryTextTooltip(string text, Vector2 mousePos)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(InventoryTooltipPadding * s);
        float maxW = Mathf.Min(Mathf.Round(InventoryTextTooltipWidth * s), Screen.width - 16f);
        float textW = Mathf.Max(40f, maxW - pad * 2f);
        float textH = inventoryTipBodyStyle.CalcHeight(new GUIContent(text), textW);
        var tipRect = PositionTooltipRect(mousePos, maxW, textH + pad * 2f);
        DrawTooltipBackground(tipRect, UiTheme.BorderColor, InventoryTextTooltipBorder);

        var prev = GUI.contentColor;
        GUI.contentColor = UiTheme.TextColor;
        GUI.Label(new Rect(tipRect.x + pad, tipRect.y + pad, textW, textH), text, inventoryTipBodyStyle);
        GUI.contentColor = prev;
    }

    static Rect PositionTooltipRect(Vector2 mousePos, float width, float height)
    {
        float offset = Mathf.Round(InventoryTooltipOffset * UiTheme.Scale);
        float x = mousePos.x + offset;
        float y = mousePos.y + offset;
        if (x + width > Screen.width - 8f) x = mousePos.x - width - offset;
        if (y + height > Screen.height - 8f) y = mousePos.y - height - offset;
        x = Mathf.Clamp(x, 8f, Mathf.Max(8f, Screen.width - width - 8f));
        y = Mathf.Clamp(y, 8f, Mathf.Max(8f, Screen.height - height - 8f));
        return new Rect(x, y, width, height);
    }

    static void DrawTooltipBackground(Rect rect, Color borderColor, float border)
    {
        DrawSolidRect(rect, borderColor);
        Color bg = UiTheme.WindowBgColor;
        bg.a = InventoryTooltipAlpha;
        DrawSolidRect(new Rect(rect.x + border, rect.y + border, Mathf.Max(0f, rect.width - border * 2f), Mathf.Max(0f, rect.height - border * 2f)), bg);
    }

    static void TryBuildComparison(GearItem item, BossGear gear, out string shortDelta, out string fullLine, out Color color)
    {
        shortDelta = null;
        fullLine = null;
        color = InventoryDimColor;
        if (item == null || gear == null) return;

        if (item.Kind == GearKind.Weapon && item.Weapon != null)
        {
            var equipped = item.Weapon.Hands == Handedness.OffHandOnly ? gear.OffHand?.Weapon : gear.MainHand?.Weapon;
            int equippedDamage = equipped != null ? equipped.Damage : 0;
            int diff = item.Weapon.Damage - equippedDamage;
            if (diff > 0)
            {
                shortDelta = $"(+{diff})";
                fullLine = $"{Loc.T("Daño", "Damage")} +{diff}";
                color = InventoryBetterColor;
            }
            else if (diff < 0)
            {
                shortDelta = $"({diff})";
                fullLine = $"{Loc.T("Daño", "Damage")} {diff}";
                color = InventoryWorseColor;
            }
            else
            {
                shortDelta = "(+0)";
                fullLine = $"{Loc.T("Daño", "Damage")} +0";
                color = InventoryDimColor;
            }
        }
        else if (item.Kind == GearKind.Armour)
        {
            var equipped = gear.Armour[(int)item.Slot];
            float equippedDef = equipped != null ? equipped.PhysicalDefence : 0f;
            float diff = item.PhysicalDefence - equippedDef;
            if (diff > InventoryCompareEpsilon)
            {
                shortDelta = $"(+{diff:0.0})";
                fullLine = $"{Loc.T("Defensa física", "Phys. defence")} +{diff:0.0}";
                color = InventoryBetterColor;
            }
            else if (diff < -InventoryCompareEpsilon)
            {
                shortDelta = $"({diff:0.0})";
                fullLine = $"{Loc.T("Defensa física", "Phys. defence")} {diff:0.0}";
                color = InventoryWorseColor;
            }
            else
            {
                shortDelta = "(+0.0)";
                fullLine = $"{Loc.T("Defensa física", "Phys. defence")} +0.0";
                color = InventoryDimColor;
            }
        }
    }

    bool RegisterInventoryClick(InventoryClickKind kind, int index)
    {
        float now = Time.unscaledTime;
        if (inventoryLastClickKind == kind && inventoryLastClickIndex == index
            && now - inventoryLastClickTime <= InventoryDoubleClickSeconds)
        {
            inventoryLastClickKind = InventoryClickKind.None;
            inventoryLastClickIndex = -1;
            inventoryLastClickTime = -10f;
            return true;
        }
        inventoryLastClickKind = kind;
        inventoryLastClickIndex = index;
        inventoryLastClickTime = now;
        return false;
    }

    void TryEquipFromBackpack(int index, bool offHand)
    {
        var gear = guild.PlayerGear;
        if (index < 0 || index >= BossGear.BackpackSize || gear.Backpack[index] == null) return;
        if (gear.Backpack[index].Kind == GearKind.Resource && !gear.Backpack[index].IsTorch) return;
        if (gear.Equip(index, offHand))
        {
            if (selectedBackpackIndex == index && gear.Backpack[index] == null)
                selectedBackpackIndex = -1;
            inventoryPreviewDirty = true;
            RefreshPlayerClothes();
            RefreshBossHoloPanel();
            Save();
        }
        else if (gear.Backpack[index].IsTorch)
        {
            ShowInventoryError(Loc.T("Sin espacio para guardar lo que llevas en las manos", "No pack space for what you're holding"));
        }
        else
        {
            ShowInventoryError(Loc.T("La mochila está llena", "Backpack is full"));
        }
    }

    void TryReadJobBookFromBackpack(int index)
    {
        var gear = guild.PlayerGear;
        if (index < 0 || index >= BossGear.BackpackSize) return;
        var item = gear.Backpack[index];
        if (item == null || item.Kind != GearKind.Resource) return;
        var maybeJob = Guild.JobForBook(item.ResourceId);
        if (!maybeJob.HasValue) return;
        if (inventoryHost)
        {
            ShowInventoryError(Loc.T("Los libros se leen en el gremio", "Manuals must be read in the guild"));
            return;
        }
        if (guild.PlayerMainJobLevel(maybeJob.Value) > 0)
        {
            ShowInventoryError(Loc.IsEnglish ? $"Already learned {DisplayText.Of(maybeJob.Value)}" : $"Ya sabes {DisplayText.Of(maybeJob.Value)}");
            return;
        }
        if (guild.ReadJobBook(item.ResourceId, out var learned))
        {
            if (selectedBackpackIndex == index && gear.Backpack[index] == null)
                selectedBackpackIndex = -1;
            Log(Loc.IsEnglish ? $"Learned {DisplayText.Of(learned)} (Level 1)" : $"Aprendiste {DisplayText.Of(learned)} (nivel 1)", LogTab.Adventures);
            Save();
        }
    }

    void ShowPassiveToolBackpackHint(string resourceId)
    {
        if (resourceId == ShowcaseTuning.AxeId)
            ShowInventoryError(Loc.T(
                "No se equipa: llévala en la mochila, toma un encargo de bosque (O o tablón) y sal por el portón para talar con E",
                "Not equipped: keep in your pack, take a forest errand (O or board), and exit the gate to chop trees with E"));
        else if (resourceId == ShowcaseTuning.RodId)
            ShowInventoryError(Loc.T(
                "No se equipa: llévala en la mochila con carnada en un encargo fuera del portón para pescar con E",
                "Not equipped: keep in your pack with bait on an errand outside the gate to fish with E"));
    }

    void TryUnequipSlot(GearSlot slot, bool civil)
    {
        if (guild.PlayerGear.Unequip(slot, civil))
        {
            inventoryPreviewDirty = true;
            RefreshPlayerClothes();
            RefreshBossHoloPanel();
            Save();
        }
        else
        {
            ShowInventoryError(Loc.T("La mochila está llena", "Backpack is full"));
        }
    }

    void TryUnequipHand(bool offHand)
    {
        if (guild.PlayerGear.UnequipHand(offHand))
        {
            inventoryPreviewDirty = true;
            RefreshPlayerClothes();
            RefreshBossHoloPanel();
            Save();
        }
        else
        {
            ShowInventoryError(Loc.T("La mochila está llena", "Backpack is full"));
        }
    }

    void MoveSelectedWeaponToStorage()
    {
        if (!BossRole) return;
        var gear = guild.PlayerGear;
        if (selectedBackpackIndex < 0 || selectedBackpackIndex >= BossGear.BackpackSize) return;
        var item = gear.Backpack[selectedBackpackIndex];
        if (item == null || item.Kind != GearKind.Weapon || item.Weapon == null) return;
        if (!(AtStorage || AtShopCounter) || guild.Storage.Count >= guild.WeaponStorageCapacity) return;

        gear.Backpack[selectedBackpackIndex] = null;
        guild.Storage.Add(item.Weapon);
        selectedBackpackIndex = -1;
        Log($"{Loc.T("Guardado en almacén", "Stored")}: {DisplayText.WeaponName(item.Weapon)}", LogTab.Sales);
        Save();
    }

    void MoveSelectedResourceToStorage()
    {
        if (!BossRole) return;
        var gear = guild.PlayerGear;
        if (selectedBackpackIndex < 0 || selectedBackpackIndex >= BossGear.BackpackSize) return;
        var item = gear.Backpack[selectedBackpackIndex];
        if (item == null || item.Kind != GearKind.Resource || item.Count <= 0) return;
        if (!(AtStorage || AtShopCounter)) return;

        int moved = guild.AddStock(item.ResourceId, item.Count);
        if (moved <= 0)
        {
            ShowInventoryError(Loc.T("El almacén está lleno", "Storeroom is full"));
            return;
        }
        gear.RemoveResource(selectedBackpackIndex, moved);
        if (gear.Backpack[selectedBackpackIndex] == null)
            selectedBackpackIndex = -1;
        Log($"{Loc.T("Guardado en almacén", "Stored")}: {ResourceText.Name(guild, item.ResourceId)} ×{moved}", LogTab.Sales);
        Save();
    }

    static bool IsShiftHeld()
    {
        var kb = Keyboard.current;
        return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
    }

    static string RarityLetter(Rarity rarity)
    {
        var arr = Loc.Pick(InventoryRarityLetters, InventoryRarityLettersEn);
        int i = Mathf.Clamp((int)rarity, 0, arr.Length - 1);
        return arr[i];
    }

    static string CellAbbreviation(GearItem item)
    {
        string full = GearText.Name(item);
        if (string.IsNullOrEmpty(full)) return "";
        int start = 0;
        while (start < full.Length && (full[start] == '«' || full[start] == ' ')) start++;
        int end = start;
        while (end < full.Length && full[end] != ' ' && full[end] != '»' && full[end] != ',') end++;
        string word = end > start ? full.Substring(start, end - start) : full;
        if (word.Length <= InventoryCellAbbrevMaxChars) return word;
        return word.Substring(0, InventoryCellAbbrevTrimChars) + ".";
    }

    static void DrawSolidRect(Rect rect, Color color)
    {
        var prev = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, SolidTex(ref inventoryWhiteTex, Color.white));
        GUI.color = prev;
    }

    static void DrawRectOutline(Rect rect, Color color, float thickness)
    {
        DrawSolidRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
        DrawSolidRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
        DrawSolidRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
        DrawSolidRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
    }

    // Dev helper: fills free backpack cells with an interleaved spread of armour (all slots/weights), garments (all styles) and weapons (all families).
    void GiveTestGear()
    {
        if (guild == null) return;
        var gear = guild.PlayerGear;
        int free = gear.FreeCells;
        if (free <= 0)
        {
            Log("La mochila está llena");
            return;
        }

        int rarityCount = Enum.GetValues(typeof(Rarity)).Length;
        var armours = new List<(GearSlot slot, Armour weight, Rarity rarity)>();
        int armourRarity = 0;
        // Put a full Plate set first so 3D armour pieces appear immediately on the first click, then interleave Cloth and Leather.
        for (int i = 0; i < InventoryGearSlots.Length; i++)
            armours.Add((InventoryGearSlots[i], Armour.Plate, (Rarity)(armourRarity++ % rarityCount)));
        for (int i = 0; i < InventoryGearSlots.Length; i++)
            armours.Add((InventoryGearSlots[i], i % 2 == 0 ? Armour.Cloth : Armour.Leather, (Rarity)(armourRarity++ % rarityCount)));
        for (int i = 0; i < InventoryGearSlots.Length; i++)
            armours.Add((InventoryGearSlots[i], i % 2 == 0 ? Armour.Leather : Armour.Cloth, (Rarity)(armourRarity++ % rarityCount)));

        var weapons = new List<(WeaponFamily family, Rarity rarity)>();
        var addedFamilies = new HashSet<WeaponFamily>();
        int weaponRarity = 0;
        for (int i = 0; i < TestWeaponPriority.Length; i++)
        {
            var f = TestWeaponPriority[i];
            if (addedFamilies.Add(f))
                weapons.Add((f, (Rarity)(weaponRarity++ % rarityCount)));
        }
        foreach (WeaponFamily f in Enum.GetValues(typeof(WeaponFamily)))
        {
            if (addedFamilies.Add(f))
                weapons.Add((f, (Rarity)(weaponRarity++ % rarityCount)));
        }

        var garments = new List<(GearSlot slot, int style)>();
        int maxStyles = 0;
        for (int i = 0; i < InventoryGearSlots.Length; i++)
            maxStyles = Mathf.Max(maxStyles, GarmentStyles.Count(InventoryGearSlots[i]));
        for (int style = 0; style < maxStyles; style++)
        {
            for (int i = 0; i < InventoryGearSlots.Length; i++)
            {
                var slot = InventoryGearSlots[i];
                if (style < GarmentStyles.Count(slot))
                    garments.Add((slot, style));
            }
        }

        // Stockings first (every catalog type, in its own colours): they come out of the bag before the clothes.
        for (int type = GloveCatalog.All.Length - 1; type >= 0; type--)
            garments.Insert(0, (GearSlot.Gloves, type));
        for (int type = StockingCatalog.All.Length - 1; type >= 0; type--)
            garments.Insert(0, (GearSlot.Stockings, type));

        // Interleave armour, weapons and garments, then top up with sample resource stacks so every full fill has all four kinds.
        var specs = new List<Func<GearItem>>(armours.Count + weapons.Count + garments.Count);
        int ai = 0, wi = 0, gi = 0;
        while (ai < armours.Count || wi < weapons.Count || gi < garments.Count)
        {
            if (ai < armours.Count)
            {
                var a = armours[ai++];
                specs.Add(() => GearItem.OfArmour(a.slot, a.weight, a.rarity, rng.Next()));
            }
            if (wi < weapons.Count)
            {
                var w = weapons[wi++];
                specs.Add(() => GearItem.OfWeapon(WeaponGenerator.Generate(w.family, rng.Next(), null, w.rarity)));
            }
            if (gi < garments.Count)
            {
                var g = garments[gi++];
                specs.Add(g.slot == GearSlot.Stockings ? () => StockingGear.FromCatalog(g.style) : g.slot == GearSlot.Gloves ? () => GloveGear.FromCatalog(g.style) : () => GearItem.OfGarment(g.slot, g.style, rng.Next()));
            }
        }

        int resourceCellsNeeded = 0;
        for (int i = 0; i < TestResourceStacks.Length; i++)
        {
            var r = TestResourceStacks[i];
            bool fitsExisting = false;
            for (int c = 0; c < gear.Backpack.Length; c++)
            {
                var cell = gear.Backpack[c];
                if (cell != null && cell.Kind == GearKind.Resource && cell.ResourceId == r.id && GearTuning.StackMax - cell.Count >= r.count)
                {
                    fitsExisting = true;
                    break;
                }
            }
            if (!fitsExisting) resourceCellsNeeded++;
        }

        int reservedForResources = gear.FreeCells >= TestResourceStacks.Length * 2
            ? resourceCellsNeeded
            : Mathf.Min(resourceCellsNeeded, gear.FreeCells / 2);
        int equipLimit = Mathf.Max(0, gear.FreeCells - reservedForResources);

        int equipAdded = 0;
        for (int i = 0; i < specs.Count && equipAdded < equipLimit && gear.FreeCells > 0; i++)
        {
            var item = specs[(testGearCursor + i) % specs.Count]();
            if (!gear.TryAddToBackpack(item)) break;
            equipAdded++;
        }

        if (specs.Count > 0)
            testGearCursor = (testGearCursor + equipAdded) % specs.Count;

        int resourceAdded = 0;
        for (int i = 0; i < TestResourceStacks.Length; i++)
        {
            var r = TestResourceStacks[i];
            if (gear.RoomFor(r.id) < r.count) continue;
            var res = guild.Story?.FindResource(r.id);
            Rarity rarity = res != null ? res.Rarity : Rarity.Common;
            if (gear.AddResource(r.id, r.count, rarity) > 0)
                resourceAdded++;
        }

        int added = equipAdded + resourceAdded;
        if (added > 0)
        {
            inventoryPreviewDirty = true;
            Log($"Equipo de prueba agregado: {added} objetos");
            Save();
        }
    }
}
