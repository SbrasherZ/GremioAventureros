// Manual check:
// 1. Open the dev panel with F3, go to the Números tab and click "Dar equipo de prueba" to populate the backpack.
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
    const float InventoryTooltipWidth = 270f;
    const float InventoryTooltipPadding = 8f;
    const float InventoryTooltipOffset = 14f;
    const float InventoryTooltipBorder = 2f;
    const float InventoryTooltipAlpha = 0.96f;
    const float InventoryTooltipIconSize = 48f;
    const float InventoryTooltipIconGap = 8f;
    const float InventoryPageWidthShare = 596f / 1002f;
    const float InventoryCompareEpsilon = 0.05f;
    const int InventoryCellAbbrevMaxChars = 5;
    const int InventoryCellAbbrevTrimChars = 4;

    static readonly Color InventoryDimColor = new Color(0.70f, 0.74f, 0.78f, 0.75f);
    static readonly Color InventoryPlaceholderActiveTabColor = new Color(0.62f, 0.78f, 0.88f, 0.80f);
    static readonly Color InventoryCellStripColor = new Color(0.04f, 0.06f, 0.10f, 0.82f);
    static readonly Color InventoryErrorColor = new Color(1f, 0.38f, 0.38f, 1f);
    static readonly Color InventoryBetterColor = new Color(0.35f, 0.95f, 0.45f, 1f);
    static readonly Color InventoryWorseColor = new Color(1f, 0.38f, 0.38f, 1f);

    static readonly string[] InventoryModeNames = { "Combate", "Civil" };
    static readonly string[] InventoryPageLabels = { "Personaje", "Clan", "Casa", "Montura", "Mascota" };
    static readonly GearSlot[] InventoryGearSlots = { GearSlot.Head, GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    // Accessory slots have no item kinds yet; shown disabled as placeholders with their note in the hover tooltip.
    static readonly string[] InventoryAccessorySlotNames = { "Anillo", "Anillo", "Amuleto", "Capa", "Accesorio" };
    // Rarity initials matching DisplayText.Of(Rarity) for colour-blind readability: Comun, PocoComun, Raro, Epico, Legendario, Mitico.
    static readonly string[] InventoryRarityLetters = { "C", "P", "R", "E", "L", "M" };
    static readonly HiddenStat[] AllHiddenStats = (HiddenStat[])Enum.GetValues(typeof(HiddenStat));
    static readonly WeaponFamily[] TestWeaponPriority =
    {
        WeaponFamily.Sword, WeaponFamily.Shield, WeaponFamily.Bow, WeaponFamily.Crossbow, WeaponFamily.Staff,
        WeaponFamily.Spear, WeaponFamily.Dagger, WeaponFamily.Mace, WeaponFamily.Axe, WeaponFamily.Wand,
    };

    enum InventoryPage { Character, Clan, House, Mount, Pet }
    enum InventoryInfoField { Name, Nickname, Rank, City, LevelAndClass }
    enum InventoryClickKind { None, Backpack, ArmourSlot, CivilSlot, MainHand, OffHand }

    bool showInventoryMenu;
    public bool InventoryMenuShown => showInventoryMenu;

    InventoryPage inventoryPage = InventoryPage.Character;
    int selectedBackpackIndex = -1;
    float inventoryErrorUntil;
    string inventoryErrorText;
    float inventoryLastClickTime = -10f;
    InventoryClickKind inventoryLastClickKind;
    int inventoryLastClickIndex = -1;
    int testGearCursor;

    readonly StatSheet inventoryStats = new StatSheet();

    static Texture2D inventoryWhiteTex;
    GUIStyle inventoryInfoLabelStyle, inventoryInfoValueStyle, inventoryEmptySlotStyle;
    GUIStyle inventoryCellLabelStyle, inventoryCellRarityStyle;
    GUIStyle inventoryStatLeftStyle, inventoryStatRightStyle, inventoryErrorStyle;
    GUIStyle inventoryTipTitleStyle, inventoryTipBodyStyle, inventoryBoxHeadingStyle, inventoryCenteredHeadingStyle;
    GUIStyle inventoryDimNoteStyle, inventoryTabButtonStyle, inventoryModeButtonStyle;
    int inventoryStylesVersion = -1;

    bool InventoryMenuOpen(Keyboard keyboard)
    {
        if (showInventoryMenu)
        {
            if (keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                CloseInventoryMenu();
            return true;
        }

        if (guild != null && !building && !counterMode && !AtCounterFacing && !(AtCounter && HasCounterRequest)
            && openShop == null && !PlotSignMenuShown && !CaseMenuShown && !showContractsMenu
            && keyboard.tabKey.wasPressedThisFrame)
        {
            OpenInventoryMenu();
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
        inventoryErrorUntil = 0f;
        inventoryLastClickTime = -10f;
        inventoryLastClickKind = InventoryClickKind.None;
        inventoryLastClickIndex = -1;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        confirmingNewGame = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        InventoryPreviewOpen();
        InventoryHouseOpen();
        SyncInventoryCameras();
        inventoryPreviewDirty = true;
    }

    void CloseInventoryMenu()
    {
        if (!showInventoryMenu) return;
        showInventoryMenu = false;
        selectedBackpackIndex = -1;
        InventoryPreviewClose();
        InventoryHouseClose();
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void SyncInventoryCameras()
    {
        if (inventoryPreviewCam != null)
            inventoryPreviewCam.enabled = inventoryPage == InventoryPage.Character;
        if (inventoryHouseCam != null)
            inventoryHouseCam.enabled = inventoryPage == InventoryPage.House;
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
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventoryTipBodyStyle, Color.white);

        inventoryBoxHeadingStyle = new GUIStyle(pauseHeadingStyle)
        {
            fontSize = Mathf.RoundToInt(14f * s),
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };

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
    // - LevelAndClass (Nivel y clase): Boss level and class do not exist yet.
    string InventoryInfoValue(InventoryInfoField field)
    {
        switch (field)
        {
            case InventoryInfoField.Name:
                return !string.IsNullOrWhiteSpace(guild?.PlayerLook?.Name) ? guild.PlayerLook.Name : "Jefe del gremio";
            case InventoryInfoField.Nickname:
                return null; // shortcut: no data source yet
            case InventoryInfoField.Rank:
                return null; // shortcut: no data source yet
            case InventoryInfoField.City:
                return null; // shortcut: no data source yet
            case InventoryInfoField.LevelAndClass:
                return null; // shortcut: no data source yet
            default:
                return null;
        }
    }

    static bool IsPlaceholderInventoryPage(InventoryPage page) =>
        page == InventoryPage.Clan || page == InventoryPage.Mount || page == InventoryPage.Pet;

    void DrawInventoryMenu()
    {
        if (!showInventoryMenu || guild == null) return;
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
        float width = Mathf.Min(Mathf.Round(InventoryMenuWidth * s), Screen.width - InventoryScreenMargin);
        float height = Mathf.Min(Mathf.Round(InventoryMenuHeight * s), Screen.height - InventoryScreenMargin);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUI.Box(area, GUIContent.none, pauseBoxStyle);

        var pad = pauseBoxStyle.padding;
        float innerX = area.x + pad.left;
        float innerY = area.y + pad.top;
        float innerW = Mathf.Max(0f, area.width - pad.horizontal);
        float innerH = Mathf.Max(0f, area.height - pad.vertical);

        float titleH = Mathf.Round(InventoryTitleHeight * s);
        float tabBarH = Mathf.Round(InventoryTabBarHeight * s);
        float sectionGap = Mathf.Round(InventorySectionGap * s);
        float rowGap = Mathf.Round(InventoryRowGap * s);

        string title = InventoryInfoValue(InventoryInfoField.Name);
        GUI.Label(new Rect(innerX, innerY, innerW, titleH), title, pauseTitleStyle);

        float bodyY = innerY + titleH + rowGap;
        float bottomY = innerY + innerH - tabBarH;
        float bodyH = Mathf.Max(0f, bottomY - rowGap - bodyY);

        float usableW = Mathf.Max(0f, innerW - sectionGap);
        float leftW = Mathf.Round(usableW * InventoryPageWidthShare);
        float rightW = Mathf.Max(0f, usableW - leftW);
        float leftX = innerX;
        float rightX = leftX + leftW + sectionGap;

        var leftRect = new Rect(leftX, bodyY, leftW, bodyH);
        var rightRect = new Rect(rightX, bodyY, rightW, bodyH);

        Vector2 mousePos = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);
        GearItem hoveredItem = null;
        bool hoveredFromBackpack = false;
        string hoveredTextTip = null;

        switch (inventoryPage)
        {
            case InventoryPage.Character:
                DrawInventoryCharacterPage(leftRect, gear, mousePos, ref hoveredItem, ref hoveredTextTip);
                break;
            case InventoryPage.House:
                DrawInventoryHousePage(leftRect);
                break;
            case InventoryPage.Clan:
                DrawInventoryComingSoonPage(leftRect, "Aquí verás el clan al que pertenezcas");
                break;
            case InventoryPage.Mount:
                DrawInventoryComingSoonPage(leftRect, "Aquí verás tu montura");
                break;
            case InventoryPage.Pet:
                DrawInventoryComingSoonPage(leftRect, "Aquí verás tu mascota");
                break;
        }

        DrawInventoryBackpackColumn(rightRect, gear, mousePos, ref hoveredItem, ref hoveredFromBackpack);

        DrawInventoryBottomBar(
            new Rect(leftX, bottomY, leftW, tabBarH),
            new Rect(rightX, bottomY, rightW, tabBarH));

        UiTheme.Corners(area);

        // Tooltips render last so they always stay on top of the window and corner accents.
        if (hoveredItem != null)
            DrawInventoryItemTooltip(hoveredItem, hoveredFromBackpack, gear, mousePos);
        else if (!string.IsNullOrEmpty(hoveredTextTip))
            DrawInventoryTextTooltip(hoveredTextTip, mousePos);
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
        float maxSideSlot = Mathf.Floor((equipH - slotGap * (sideCount - 1)) / sideCount);
        float slotSize = Mathf.Clamp(Mathf.Round(InventorySlotSize * s), InventorySlotMinSize, Mathf.Max(InventorySlotMinSize, maxSideSlot));

        var items = inventoryCivilTab ? gear.Civil : gear.Armour;
        var clickKind = inventoryCivilTab ? InventoryClickKind.CivilSlot : InventoryClickKind.ArmourSlot;
        for (int i = 0; i < sideCount; i++)
        {
            var slot = InventoryGearSlots[i];
            var slotRect = new Rect(rect.x, equipY + i * (slotSize + slotGap), slotSize, slotSize);
            if (DrawEquippedSlotButton(slotRect, GearText.SlotName(slot), items[(int)slot], clickKind, (int)slot, mousePos, ref hoveredItem, ref hoveredTextTip))
                TryUnequipSlot(slot, inventoryCivilTab);
        }

        float rightSlotX = rect.xMax - slotSize;
        for (int i = 0; i < InventoryAccessorySlotNames.Length; i++)
        {
            var accRect = new Rect(rightSlotX, equipY + i * (slotSize + slotGap), slotSize, slotSize);
            DrawDisabledAccessorySlot(accRect, InventoryAccessorySlotNames[i], mousePos, ref hoveredTextTip);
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
            if (DrawEquippedSlotButton(mainRect, "Mano principal", gear.MainHand, InventoryClickKind.MainHand, 0, mousePos, ref hoveredItem, ref hoveredTextTip))
                TryUnequipHand(false);
            if (DrawEquippedSlotButton(offRect, "Mano secundaria", gear.OffHand, InventoryClickKind.OffHand, 1, mousePos, ref hoveredItem, ref hoveredTextTip))
                TryUnequipHand(true);
        }

        DrawInventoryStatsBox(statsRect, mousePos, ref hoveredTextTip);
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

        DrawInventoryInfoField(new Rect(x, y, colW, rowH), leftLabelW, "Nombre", InventoryInfoValue(InventoryInfoField.Name));
        DrawInventoryInfoField(new Rect(rightX, y, colW, rowH), rightLabelW, "Apodo", InventoryInfoValue(InventoryInfoField.Nickname));

        y += rowH;
        DrawInventoryInfoField(new Rect(x, y, colW, rowH), leftLabelW, "Rango", InventoryInfoValue(InventoryInfoField.Rank));
        DrawInventoryInfoField(new Rect(rightX, y, colW, rowH), rightLabelW, "Ciudad", InventoryInfoValue(InventoryInfoField.City));

        y += rowH;
        DrawInventoryInfoField(new Rect(x, y, w, rowH), leftLabelW, "Nivel y clase", InventoryInfoValue(InventoryInfoField.LevelAndClass));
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
        float gap = Mathf.Round(InventorySmallGap * UiTheme.Scale);
        float btnW = Mathf.Max(1f, (rect.width - gap) * 0.5f);
        var prev = GUI.contentColor;
        for (int i = 0; i < InventoryModeNames.Length; i++)
        {
            bool isCivil = i == 1;
            GUI.contentColor = isCivil == inventoryCivilTab ? UiTheme.AccentColor : Color.white;
            var btnRect = new Rect(rect.x + i * (btnW + gap), rect.y, btnW, rect.height);
            if (GUI.Button(btnRect, InventoryModeNames[i], inventoryModeButtonStyle) && inventoryCivilTab != isCivil)
            {
                inventoryCivilTab = isCivil;
                inventoryPreviewDirty = true;
            }
        }
        GUI.contentColor = prev;
    }

    void DrawDisabledAccessorySlot(Rect rect, string slotName, Vector2 mousePos, ref string hoveredTextTip)
    {
        bool prevEnabled = GUI.enabled;
        GUI.enabled = false;
        GUI.Button(rect, GUIContent.none, UiTheme.ButtonOff);
        GUI.Label(rect, slotName, inventoryEmptySlotStyle);
        GUI.enabled = prevEnabled;

        if (rect.Contains(mousePos))
            hoveredTextTip = $"{slotName}: sin objetos aún";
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
        GUI.Label(new Rect(rect.x + pad, startY, innerW, headingH), "Próximamente", inventoryCenteredHeadingStyle);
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

        GUI.Label(new Rect(x, y, w, headerH), "Estadísticas", inventoryBoxHeadingStyle);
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
        DrawStatRow(new Rect(leftX, ly, colW, rowH), "Daño principal", mainText);
        ly += rowH;
        DrawStatRow(new Rect(leftX, ly, colW, rowH), "Daño secundario", offText);
        ly += rowH;
        DrawHiddenStatRow(new Rect(leftX, ly, colW, rowH), HiddenStat.PhysicalDefence, mousePos, ref hoveredTextTip);
        ly += rowH;
        DrawHiddenStatRow(new Rect(leftX, ly, colW, rowH), HiddenStat.MagicalDefence, mousePos, ref hoveredTextTip);

        // Right column: speed stats and guild copper.
        float ry = y;
        for (int i = 0; i < AllHiddenStats.Length; i++)
        {
            var stat = AllHiddenStats[i];
            if (stat == HiddenStat.PhysicalDefence || stat == HiddenStat.MagicalDefence) continue;
            if (ry + rowH > bottom + 1f) break;
            DrawHiddenStatRow(new Rect(rightX, ry, colW, rowH), stat, mousePos, ref hoveredTextTip);
            ry += rowH;
        }

        if (ry + rowH <= bottom + 1f)
        {
            var prev = GUI.contentColor;
            GUI.contentColor = UiTheme.AccentColor;
            DrawStatRow(new Rect(rightX, ry, colW, rowH), "Caja", Currency.Format(guild.Copper));
            GUI.contentColor = prev;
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

    void DrawInventoryBackpackColumn(Rect rect, BossGear gear, Vector2 mousePos, ref GearItem hoveredItem, ref bool hoveredFromBackpack)
    {
        float s = UiTheme.Scale;
        float headerH = Mathf.Round(InventorySectionHeaderHeight * s);
        float smallGap = Mathf.Round(InventorySmallGap * s);
        float rowGap = Mathf.Round(InventoryRowGap * s);
        float cellGap = Mathf.Round(InventoryBackpackCellGap * s);
        float maxCell = Mathf.Round(InventoryBackpackMaxCellSize * s);

        int used = BossGear.BackpackSize - gear.FreeCells;
        GUI.Label(new Rect(rect.x, rect.y, rect.width, headerH), $"Mochila ({used}/{BossGear.BackpackSize})", inventoryBoxHeadingStyle);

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
                DrawBackpackCell(cellRect, index, gear.Backpack[index], mousePos, ref hoveredItem, ref hoveredFromBackpack);
            }
        }

        float y = gridY + rows * cellSize + (rows - 1) * cellGap + rowGap;
        if (y >= rect.yMax) return;

        bool canStore = selectedBackpackIndex >= 0 && selectedBackpackIndex < BossGear.BackpackSize
            && gear.Backpack[selectedBackpackIndex] != null
            && gear.Backpack[selectedBackpackIndex].Kind == GearKind.Weapon
            && gear.Backpack[selectedBackpackIndex].Weapon != null
            && (AtStorage || AtShopCounter)
            && guild.Storage.Count < Guild.WeaponStorageCapacity;

        if (canStore)
        {
            float btnH = Mathf.Round(BossButtonHeight * s);
            if (y + btnH <= rect.yMax)
            {
                if (GUI.Button(new Rect(rect.x, y, rect.width, btnH), "Guardar en almacén", UiTheme.Button))
                    MoveSelectedWeaponToStorage();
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
        string controlsText = "Clic izq.: seleccionar · Clic der. o doble clic: equipar / quitar\nShift + clic der.: mano secundaria";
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
        string name = GearText.Name(item);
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
        foreach (var statLine in GearText.StatLines(item))
        {
            if (y >= bottom) break;
            float lineH = inventoryTipBodyStyle.CalcHeight(new GUIContent(statLine), w);
            GUI.Label(new Rect(x, y, w, Mathf.Min(lineH, bottom - y)), statLine, inventoryTipBodyStyle);
            y += lineH + 1f;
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
                hoveredTextTip = $"{slotLabel} (vacío)";
        }

        return unequip;
    }

    void DrawBackpackCell(Rect rect, int index, GearItem item, Vector2 mousePos, ref GearItem hoveredItem, ref bool hoveredFromBackpack)
    {
        var evt = Event.current;
        if (item != null && evt != null && evt.type == EventType.MouseDown && evt.button == 1 && rect.Contains(evt.mousePosition))
        {
            bool offHand = evt.shift || IsShiftHeld();
            TryEquipFromBackpack(index, offHand);
            evt.Use();
            return;
        }

        if (GUI.Button(rect, GUIContent.none, item != null ? UiTheme.Button : UiTheme.ButtonOff))
        {
            if (item != null)
            {
                selectedBackpackIndex = index;
                if (RegisterInventoryClick(InventoryClickKind.Backpack, index))
                    TryEquipFromBackpack(index, false);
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
            if (rect.Contains(mousePos))
            {
                hoveredItem = current;
                hoveredFromBackpack = true;
            }
        }

        if (index == selectedBackpackIndex && current != null)
            DrawRectOutline(rect, UiTheme.AccentColor, Mathf.Round(InventorySelectionBorder * UiTheme.Scale));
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
        GearIcons.Draw(iconRect, item, rarityColor);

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

        float stripH = Mathf.Min(Mathf.Round(InventoryCellStripHeight * s), Mathf.Max(0f, iconRect.height - borderInset * 2f));
        var stripRect = new Rect(
            iconRect.x + borderInset,
            iconRect.yMax - borderInset - stripH,
            Mathf.Max(0f, iconRect.width - borderInset * 2f),
            stripH);
        DrawSolidRect(stripRect, InventoryCellStripColor);
        GUI.Label(stripRect, CellAbbreviation(item), inventoryCellLabelStyle);

        GUI.contentColor = prev;
    }

    void DrawInventoryBottomBar(Rect tabsRect, Rect rightBarRect)
    {
        float s = UiTheme.Scale;
        float tabGap = Mathf.Round(InventorySmallGap * s);
        int tabCount = InventoryPageLabels.Length;
        float tabW = tabCount > 0 ? Mathf.Max(1f, (tabsRect.width - tabGap * (tabCount - 1)) / tabCount) : 0f;

        var prev = GUI.contentColor;
        for (int i = 0; i < tabCount; i++)
        {
            var page = (InventoryPage)i;
            bool selected = page == inventoryPage;
            bool placeholder = IsPlaceholderInventoryPage(page);
            if (placeholder)
                GUI.contentColor = selected ? InventoryPlaceholderActiveTabColor : InventoryDimColor;
            else
                GUI.contentColor = selected ? UiTheme.AccentColor : Color.white;

            var r = new Rect(tabsRect.x + i * (tabW + tabGap), tabsRect.y, tabW, tabsRect.height);
            if (GUI.Button(r, InventoryPageLabels[i], inventoryTabButtonStyle) && inventoryPage != page)
            {
                inventoryPage = page;
                SyncInventoryCameras();
            }
        }
        GUI.contentColor = prev;

        DrawInventoryCloseKeyHint(rightBarRect);

        float closeW = Mathf.Round(BossCloseButtonWidth * s);
        var closeRect = new Rect(rightBarRect.xMax - closeW, rightBarRect.y, closeW, rightBarRect.height);
        if (GUI.Button(closeRect, "Cerrar", UiTheme.Button))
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

        var oContent = new GUIContent("o");
        Vector2 oSize = UiTheme.WindowSmall.CalcSize(oContent);
        float oW = Mathf.Ceil(oSize.x) + 2f;

        var escContent = new GUIContent("Esc");
        Vector2 escSize = UiTheme.KeyCap.CalcSize(escContent);
        float escW = Mathf.Max(minKeyW, Mathf.Ceil(escSize.x) + 2f);

        var closeContent = new GUIContent("cerrar");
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

    void DrawInventoryItemTooltip(GearItem item, bool compareAgainstEquipped, BossGear gear, Vector2 mousePos)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(InventoryTooltipPadding * s);
        float tipW = Mathf.Min(Mathf.Round(InventoryTooltipWidth * s), Screen.width - 16f);
        float textW = Mathf.Max(40f, tipW - pad * 2f);
        float lineGap = Mathf.Round(3f * s);
        float iconSize = Mathf.Round(InventoryTooltipIconSize * s);
        float iconGap = Mathf.Round(InventoryTooltipIconGap * s);
        float headerTextW = Mathf.Max(40f, textW - iconSize - iconGap);

        string name = GearText.Name(item);
        string typeLine = GearText.TypeLine(item);
        var statLines = new List<string>();
        foreach (var line in GearText.StatLines(item))
            statLines.Add(line);

        string compareLine = null;
        Color compareColor = InventoryDimColor;
        if (compareAgainstEquipped)
            TryBuildComparison(item, gear, out compareLine, out compareColor);

        float nameH = inventoryTipTitleStyle.CalcHeight(new GUIContent(name), headerTextW);
        float typeH = !string.IsNullOrEmpty(typeLine)
            ? inventoryTipBodyStyle.CalcHeight(new GUIContent(typeLine), headerTextW)
            : 0f;
        float headerTextH = nameH + (typeH > 0f ? lineGap + typeH : 0f);
        float headerH = Mathf.Max(iconSize, headerTextH);

        float totalH = pad * 2f + headerH;
        var statHeights = new float[statLines.Count];
        for (int i = 0; i < statLines.Count; i++)
        {
            statHeights[i] = inventoryTipBodyStyle.CalcHeight(new GUIContent(statLines[i]), textW);
            totalH += lineGap + statHeights[i];
        }
        float compareH = 0f;
        if (!string.IsNullOrEmpty(compareLine))
        {
            compareH = inventoryTipBodyStyle.CalcHeight(new GUIContent(compareLine), textW);
            totalH += lineGap * 2f + compareH;
        }

        var tipRect = PositionTooltipRect(mousePos, tipW, totalH);
        DrawTooltipBackground(tipRect);

        float x = tipRect.x + pad;
        float y = tipRect.y + pad;
        var rarityColor = GearText.RarityColor(item);
        var prev = GUI.contentColor;

        var iconRect = new Rect(x, y, iconSize, iconSize);
        GearIcons.Draw(iconRect, item, rarityColor);
        if (item.Kind != GearKind.Garment)
        {
            float borderInset = Mathf.Max(1f, Mathf.Round(InventoryCellBorderInset * s));
            GUI.contentColor = rarityColor;
            GUI.Label(
                new Rect(iconRect.x + borderInset, iconRect.y + borderInset, Mathf.Max(0f, iconRect.width - borderInset * 2f), Mathf.Round(13f * s)),
                RarityLetter(item.Rarity),
                inventoryCellRarityStyle);
        }

        float headerTextX = x + iconSize + iconGap;
        float hy = y;
        GUI.contentColor = rarityColor;
        GUI.Label(new Rect(headerTextX, hy, headerTextW, nameH), name, inventoryTipTitleStyle);
        hy += nameH;

        if (!string.IsNullOrEmpty(typeLine))
        {
            hy += lineGap;
            GUI.contentColor = InventoryDimColor;
            GUI.Label(new Rect(headerTextX, hy, headerTextW, typeH), typeLine, inventoryTipBodyStyle);
        }

        y += headerH;

        GUI.contentColor = UiTheme.TextColor;
        for (int i = 0; i < statLines.Count; i++)
        {
            y += lineGap;
            GUI.Label(new Rect(x, y, textW, statHeights[i]), statLines[i], inventoryTipBodyStyle);
            y += statHeights[i];
        }

        if (!string.IsNullOrEmpty(compareLine))
        {
            y += lineGap * 2f;
            GUI.contentColor = compareColor;
            GUI.Label(new Rect(x, y, textW, compareH), compareLine, inventoryTipBodyStyle);
        }

        GUI.contentColor = prev;
    }

    void DrawInventoryTextTooltip(string text, Vector2 mousePos)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(InventoryTooltipPadding * s);
        float maxW = Mathf.Min(Mathf.Round(InventoryTooltipWidth * s), Screen.width - 16f);
        float textW = Mathf.Max(40f, maxW - pad * 2f);
        float textH = inventoryTipBodyStyle.CalcHeight(new GUIContent(text), textW);
        var tipRect = PositionTooltipRect(mousePos, maxW, textH + pad * 2f);
        DrawTooltipBackground(tipRect);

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

    static void DrawTooltipBackground(Rect rect)
    {
        float border = InventoryTooltipBorder;
        DrawSolidRect(rect, UiTheme.BorderColor);
        Color bg = UiTheme.WindowBgColor;
        bg.a = InventoryTooltipAlpha;
        DrawSolidRect(new Rect(rect.x + border, rect.y + border, Mathf.Max(0f, rect.width - border * 2f), Mathf.Max(0f, rect.height - border * 2f)), bg);
    }

    static void TryBuildComparison(GearItem item, BossGear gear, out string line, out Color color)
    {
        line = null;
        color = InventoryDimColor;
        if (item == null || gear == null) return;

        if (item.Kind == GearKind.Weapon && item.Weapon != null)
        {
            var equipped = item.Weapon.Hands == Handedness.OffHandOnly ? gear.OffHand?.Weapon : gear.MainHand?.Weapon;
            int equippedDamage = equipped != null ? equipped.Damage : 0;
            int diff = item.Weapon.Damage - equippedDamage;
            if (diff > 0)
            {
                line = $"Daño +{diff}";
                color = InventoryBetterColor;
            }
            else if (diff < 0)
            {
                line = $"Daño {diff}";
                color = InventoryWorseColor;
            }
            else
            {
                line = "Daño +0";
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
                line = $"Defensa física +{diff:0.0}";
                color = InventoryBetterColor;
            }
            else if (diff < -InventoryCompareEpsilon)
            {
                line = $"Defensa física {diff:0.0}";
                color = InventoryWorseColor;
            }
            else
            {
                line = "Defensa física +0.0";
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
        if (gear.Equip(index, offHand))
        {
            if (selectedBackpackIndex == index && gear.Backpack[index] == null)
                selectedBackpackIndex = -1;
            inventoryPreviewDirty = true;
            Save();
        }
        else
        {
            ShowInventoryError("La mochila está llena");
        }
    }

    void TryUnequipSlot(GearSlot slot, bool civil)
    {
        if (guild.PlayerGear.Unequip(slot, civil))
        {
            inventoryPreviewDirty = true;
            Save();
        }
        else
        {
            ShowInventoryError("La mochila está llena");
        }
    }

    void TryUnequipHand(bool offHand)
    {
        if (guild.PlayerGear.UnequipHand(offHand))
        {
            inventoryPreviewDirty = true;
            Save();
        }
        else
        {
            ShowInventoryError("La mochila está llena");
        }
    }

    void MoveSelectedWeaponToStorage()
    {
        var gear = guild.PlayerGear;
        if (selectedBackpackIndex < 0 || selectedBackpackIndex >= BossGear.BackpackSize) return;
        var item = gear.Backpack[selectedBackpackIndex];
        if (item == null || item.Kind != GearKind.Weapon || item.Weapon == null) return;
        if (!(AtStorage || AtShopCounter) || guild.Storage.Count >= Guild.WeaponStorageCapacity) return;

        gear.Backpack[selectedBackpackIndex] = null;
        guild.Storage.Add(item.Weapon);
        selectedBackpackIndex = -1;
        Log($"Guardado en almacén: {DisplayText.WeaponName(item.Weapon)}", LogTab.Sales);
        Save();
    }

    static bool IsShiftHeld()
    {
        var kb = Keyboard.current;
        return kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
    }

    static string RarityLetter(Rarity rarity)
    {
        int i = Mathf.Clamp((int)rarity, 0, InventoryRarityLetters.Length - 1);
        return InventoryRarityLetters[i];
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

        // Interleave armour, weapons and garments so a single click fills the 30-cell bag with a balanced spread of all three.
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
                specs.Add(() => GearItem.OfGarment(g.slot, g.style, rng.Next()));
            }
        }

        int added = 0;
        for (int i = 0; i < specs.Count && gear.FreeCells > 0; i++)
        {
            var item = specs[(testGearCursor + i) % specs.Count]();
            if (!gear.TryAddToBackpack(item)) break;
            added++;
        }

        if (specs.Count > 0)
            testGearCursor = (testGearCursor + added) % specs.Count;

        if (added > 0)
        {
            inventoryPreviewDirty = true;
            Log($"Equipo de prueba agregado: {added} objetos");
            Save();
        }
    }
}
