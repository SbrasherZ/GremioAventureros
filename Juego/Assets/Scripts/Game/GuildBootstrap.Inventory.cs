// Manual check:
// 1. Open the dev panel with F3, go to the Números tab and click "Dar equipo de prueba" to populate the backpack.
// 2. Press Tab to open the inventory window and verify Combate / Civil tabs, 3D preview controls and the Estadísticas box.
// 3. Hover backpack cells, equipped slots and stat rows to check rarity colours, comparison diffs and stat tooltips.
// 4. Left-click to select, right-click or double-click to equip/unequip (Shift+right-click for off hand), and test bag-full error.
// 5. Stand at the storage stand or shop counter to test "Guardar en almacén" and "A la mochila" in the Storage window.
using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Boss personal inventory window opened with Tab without pausing the simulation.
public partial class GuildBootstrap
{
    const float InventoryMenuWidth = 980f;
    const float InventoryMenuHeight = 600f;
    const float InventoryScreenMargin = 40f;
    const float InventoryDoubleClickSeconds = 0.35f;
    const float InventoryErrorSeconds = 3f;
    const float InventoryColGap = 10f;
    const float InventoryRowGap = 6f;
    const float InventorySmallGap = 4f;
    const float InventoryTitleHeight = 28f;
    const float InventorySectionHeaderHeight = 20f;
    const float InventoryCopperHeight = 22f;
    const float InventoryHandsHeight = 60f;
    const float InventoryRightSlotHeight = 36f;
    const float InventoryStatRowHeight = 21f;
    const float InventoryCellBarHeight = 3f;
    const float InventorySelectionBorder = 2f;
    const float InventoryStoreButtonWidth = 172f;
    const float InventoryTooltipWidth = 250f;
    const float InventoryTooltipPadding = 8f;
    const float InventoryTooltipOffset = 14f;
    const float InventoryTooltipBorder = 2f;
    const float InventoryTooltipAlpha = 0.96f;
    const float InventorySlotLeftShare = 154f / 926f;
    const float InventoryPreviewShare = 260f / 926f;
    const float InventorySlotRightShare = 216f / 926f;
    const float InventoryCompareEpsilon = 0.05f;
    const int InventoryCellAbbrevMaxChars = 5;
    const int InventoryCellAbbrevTrimChars = 4;

    static readonly Color InventoryDimColor = new Color(0.70f, 0.74f, 0.78f, 0.75f);
    static readonly Color InventoryErrorColor = new Color(1f, 0.38f, 0.38f, 1f);
    static readonly Color InventoryBetterColor = new Color(0.35f, 0.95f, 0.45f, 1f);
    static readonly Color InventoryWorseColor = new Color(1f, 0.38f, 0.38f, 1f);

    static readonly string[] InventoryTabNames = { "Combate", "Civil" };
    static readonly GearSlot[] InventoryGearSlots = { GearSlot.Head, GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet };
    // Accessory slots have no item kinds yet; shown disabled as placeholders.
    static readonly string[] InventoryAccessorySlotNames = { "Anillo", "Anillo", "Amuleto", "Capa", "Accesorio" };
    // Rarity initials matching DisplayText.Of(Rarity) for colour-blind readability: Comun, PocoComun, Raro, Epico, Legendario, Mitico.
    static readonly string[] InventoryRarityLetters = { "C", "P", "R", "E", "L", "M" };
    static readonly HiddenStat[] AllHiddenStats = (HiddenStat[])Enum.GetValues(typeof(HiddenStat));
    static readonly WeaponFamily[] TestWeaponPriority =
    {
        WeaponFamily.Sword, WeaponFamily.Shield, WeaponFamily.Bow, WeaponFamily.Crossbow, WeaponFamily.Staff,
        WeaponFamily.Spear, WeaponFamily.Dagger, WeaponFamily.Mace, WeaponFamily.Axe, WeaponFamily.Wand,
    };

    enum InventoryClickKind { None, Backpack, ArmourSlot, CivilSlot, MainHand, OffHand }

    bool showInventoryMenu;
    public bool InventoryMenuShown => showInventoryMenu;

    int selectedBackpackIndex = -1;
    float inventoryErrorUntil;
    string inventoryErrorText;
    float inventoryLastClickTime = -10f;
    InventoryClickKind inventoryLastClickKind;
    int inventoryLastClickIndex = -1;
    int testGearCursor;

    readonly StatSheet inventoryStats = new StatSheet();

    static Texture2D inventoryWhiteTex;
    GUIStyle inventorySlotLabelStyle, inventorySlotItemStyle, inventoryCellLabelStyle, inventoryCellRarityStyle;
    GUIStyle inventoryStatLeftStyle, inventoryStatRightStyle, inventoryCopperStyle, inventoryErrorStyle;
    GUIStyle inventoryTipTitleStyle, inventoryTipBodyStyle, inventoryBoxHeadingStyle, inventoryDimNoteStyle;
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
        inventoryPreviewDirty = true;
    }

    void CloseInventoryMenu()
    {
        if (!showInventoryMenu) return;
        showInventoryMenu = false;
        selectedBackpackIndex = -1;
        InventoryPreviewClose();
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void EnsureInventoryStyles()
    {
        EnsureBossMenuStyles();
        if (inventorySlotLabelStyle != null && inventoryStylesVersion == UiTheme.Version) return;
        inventoryStylesVersion = UiTheme.Version;

        float s = UiTheme.Scale;
        int tinySize = Mathf.RoundToInt(10f * s);
        int cellSize = Mathf.RoundToInt(11f * s);
        int slotItemSize = Mathf.RoundToInt(13f * s);
        int tipTitleSize = Mathf.RoundToInt(15f * s);

        inventorySlotLabelStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = cellSize,
            alignment = TextAnchor.UpperLeft,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventorySlotLabelStyle, Color.white);

        inventorySlotItemStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = slotItemSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = true,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(0, 0, 0, 0),
            margin = new RectOffset(0, 0, 0, 0),
        };
        SetInventoryStyleTextColor(inventorySlotItemStyle, Color.white);

        inventoryCellLabelStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontSize = cellSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            clipping = TextClipping.Clip,
            richText = false,
            padding = new RectOffset(2, 2, 0, 0),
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

        inventoryCopperStyle = new GUIStyle(pauseHeadingStyle)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = false,
            richText = false,
        };

        inventoryErrorStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = false,
            richText = false,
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
            fontSize = slotItemSize,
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

        inventoryDimNoteStyle = new GUIStyle(UiTheme.WindowSmall)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            richText = false,
        };
        SetInventoryStyleTextColor(inventoryDimNoteStyle, InventoryDimColor);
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

    void DrawInventoryMenu()
    {
        if (!showInventoryMenu || guild == null) return;
        EnsureInventoryStyles();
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
        float tabH = Mathf.Round(BossTabHeight * s);
        float btnH = Mathf.Round(BossButtonHeight * s);
        float colGap = Mathf.Round(InventoryColGap * s);
        float rowGap = Mathf.Round(InventoryRowGap * s);
        float smallGap = Mathf.Round(InventorySmallGap * s);

        GUI.Label(new Rect(innerX, innerY, innerW, titleH), "[ Inventario ]", pauseTitleStyle);

        float tabY = innerY + titleH + smallGap;
        float tabW = (innerW - smallGap) * 0.5f;
        var prevContentColor = GUI.contentColor;
        for (int i = 0; i < InventoryTabNames.Length; i++)
        {
            bool isCivil = i == 1;
            GUI.contentColor = isCivil == inventoryCivilTab ? UiTheme.AccentColor : Color.white;
            var tabRect = new Rect(innerX + i * (tabW + smallGap), tabY, tabW, tabH);
            if (GUI.Button(tabRect, InventoryTabNames[i], UiTheme.Button) && inventoryCivilTab != isCivil)
            {
                inventoryCivilTab = isCivil;
                inventoryPreviewDirty = true;
            }
        }
        GUI.contentColor = prevContentColor;

        float bodyY = tabY + tabH + rowGap;
        float bottomY = innerY + innerH - btnH;
        float bodyH = Mathf.Max(0f, bottomY - rowGap - bodyY);

        float usableW = Mathf.Max(0f, innerW - colGap * 3f);
        float colAW = Mathf.Round(usableW * InventorySlotLeftShare);
        float colBW = Mathf.Round(usableW * InventoryPreviewShare);
        float colCW = Mathf.Round(usableW * InventorySlotRightShare);
        float colDW = Mathf.Max(0f, usableW - colAW - colBW - colCW);

        float colAX = innerX;
        float colBX = colAX + colAW + colGap;
        float colCX = colBX + colBW + colGap;
        float colDX = colCX + colCW + colGap;

        Vector2 mousePos = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);
        GearItem hoveredItem = null;
        bool hoveredFromBackpack = false;
        string hoveredStatTip = null;

        DrawInventoryLeftColumn(new Rect(colAX, bodyY, colAW, bodyH), gear, mousePos, ref hoveredItem);
        DrawInventoryCenterColumn(new Rect(colBX, bodyY, colBW, bodyH), gear, mousePos, ref hoveredItem);
        DrawInventoryRightColumn(new Rect(colCX, bodyY, colCW, bodyH), mousePos, ref hoveredStatTip);
        DrawInventoryBackpackColumn(new Rect(colDX, bodyY, colDW, bodyH), gear, mousePos, ref hoveredItem, ref hoveredFromBackpack);

        DrawInventoryBottomBar(new Rect(innerX, bottomY, innerW, btnH), gear);

        UiTheme.Corners(area);

        // Tooltips render last so they always stay on top of the window and corner accents.
        if (hoveredItem != null)
            DrawInventoryItemTooltip(hoveredItem, hoveredFromBackpack, gear, mousePos);
        else if (!string.IsNullOrEmpty(hoveredStatTip))
            DrawInventoryTextTooltip(hoveredStatTip, mousePos);
    }

    void DrawInventoryLeftColumn(Rect rect, BossGear gear, Vector2 mousePos, ref GearItem hoveredItem)
    {
        float s = UiTheme.Scale;
        float headerH = Mathf.Round(InventorySectionHeaderHeight * s);
        float smallGap = Mathf.Round(InventorySmallGap * s);
        float rowGap = Mathf.Round(InventoryRowGap * s);

        string header = inventoryCivilTab ? "Ropa civil" : "Armadura";
        GUI.Label(new Rect(rect.x, rect.y, rect.width, headerH), header, inventoryBoxHeadingStyle);

        float listY = rect.y + headerH + smallGap;
        float listH = Mathf.Max(0f, rect.height - headerH - smallGap);
        int count = InventoryGearSlots.Length;
        float maxSlotH = Mathf.Round(66f * s);
        float slotH = Mathf.Min(maxSlotH, Mathf.Max(28f, Mathf.Floor((listH - rowGap * (count - 1)) / count)));

        var items = inventoryCivilTab ? gear.Civil : gear.Armour;
        var clickKind = inventoryCivilTab ? InventoryClickKind.CivilSlot : InventoryClickKind.ArmourSlot;
        for (int i = 0; i < count; i++)
        {
            var slot = InventoryGearSlots[i];
            var item = items[(int)slot];
            var slotRect = new Rect(rect.x, listY + i * (slotH + rowGap), rect.width, slotH);
            if (DrawEquippedSlotButton(slotRect, GearText.SlotName(slot), item, clickKind, (int)slot, mousePos, ref hoveredItem))
                TryUnequipSlot(slot, inventoryCivilTab);
        }
    }

    void DrawInventoryCenterColumn(Rect rect, BossGear gear, Vector2 mousePos, ref GearItem hoveredItem)
    {
        float s = UiTheme.Scale;
        float rowGap = Mathf.Round(InventoryRowGap * s);
        float smallGap = Mathf.Round(InventorySmallGap * s);
        float handsH = Mathf.Round(InventoryHandsHeight * s);
        float copperH = Mathf.Round(InventoryCopperHeight * s);

        // Keep preview height identical across Combate and Civil tabs so the 3D figure never jumps.
        float belowPreviewH = handsH + rowGap + copperH + smallGap;
        float previewH = Mathf.Max(80f, rect.height - belowPreviewH);
        var previewRect = new Rect(rect.x, rect.y, rect.width, previewH);
        InventoryPreviewDraw(previewRect);

        if (!inventoryCivilTab)
        {
            float handsY = previewRect.yMax + rowGap;
            float handW = (rect.width - rowGap) * 0.5f;
            var mainRect = new Rect(rect.x, handsY, handW, handsH);
            var offRect = new Rect(rect.x + handW + rowGap, handsY, handW, handsH);
            if (DrawEquippedSlotButton(mainRect, "Mano principal", gear.MainHand, InventoryClickKind.MainHand, 0, mousePos, ref hoveredItem))
                TryUnequipHand(false);
            if (DrawEquippedSlotButton(offRect, "Mano secundaria", gear.OffHand, InventoryClickKind.OffHand, 1, mousePos, ref hoveredItem))
                TryUnequipHand(true);
        }

        var copperRect = new Rect(rect.x, rect.yMax - copperH, rect.width, copperH);
        GUI.Label(copperRect, $"Caja: {Currency.Format(guild.Copper)}", inventoryCopperStyle);
    }

    void DrawInventoryRightColumn(Rect rect, Vector2 mousePos, ref string hoveredStatTip)
    {
        float s = UiTheme.Scale;
        float headerH = Mathf.Round(InventorySectionHeaderHeight * s);
        float smallGap = Mathf.Round(InventorySmallGap * s);
        float rowGap = Mathf.Round(InventoryRowGap * s);

        string header = inventoryCivilTab ? "Adornos" : "Accesorios";
        GUI.Label(new Rect(rect.x, rect.y, rect.width, headerH), header, inventoryBoxHeadingStyle);

        int slotCount = InventoryAccessorySlotNames.Length;
        float rightSlotH = Mathf.Round(InventoryRightSlotHeight * s);
        float topAreaH = slotCount * rightSlotH + (slotCount - 1) * smallGap;
        float maxTopAreaH = Mathf.Max(60f, rect.height * 0.45f);
        if (topAreaH > maxTopAreaH)
        {
            rightSlotH = Mathf.Max(22f, Mathf.Floor((maxTopAreaH - (slotCount - 1) * smallGap) / slotCount));
            topAreaH = slotCount * rightSlotH + (slotCount - 1) * smallGap;
        }

        float slotsY = rect.y + headerH + smallGap;
        if (inventoryCivilTab)
        {
            var noteBox = new Rect(rect.x, slotsY, rect.width, topAreaH);
            GUI.Box(noteBox, GUIContent.none, UiTheme.Window);
            GUI.Label(noteBox, "Sin adornos de pelo todavía", inventoryDimNoteStyle);
        }
        else
        {
            bool prevEnabled = GUI.enabled;
            GUI.enabled = false;
            float pad = Mathf.Round(5f * s);
            float labelH = Mathf.Round(14f * s);
            var prevColor = GUI.contentColor;
            for (int i = 0; i < slotCount; i++)
            {
                var r = new Rect(rect.x, slotsY + i * (rightSlotH + smallGap), rect.width, rightSlotH);
                GUI.Button(r, GUIContent.none, UiTheme.ButtonOff);
                float textW = Mathf.Max(0f, r.width - pad * 2f);
                GUI.contentColor = UiTheme.TextColor;
                GUI.Label(new Rect(r.x + pad, r.y + 3f, textW, labelH), InventoryAccessorySlotNames[i], inventorySlotLabelStyle);
                GUI.contentColor = InventoryDimColor;
                GUI.Label(new Rect(r.x + pad, r.y + 3f + labelH, textW, Mathf.Max(0f, r.height - labelH - 5f)), "sin objetos aún", inventorySlotLabelStyle);
            }
            GUI.contentColor = prevColor;
            GUI.enabled = prevEnabled;
        }

        float statsY = slotsY + topAreaH + rowGap;
        float statsH = Mathf.Max(0f, rect.yMax - statsY);
        DrawInventoryStatsBox(new Rect(rect.x, statsY, rect.width, statsH), mousePos, ref hoveredStatTip);
    }

    void DrawInventoryStatsBox(Rect rect, Vector2 mousePos, ref string hoveredStatTip)
    {
        float s = UiTheme.Scale;
        float boxPadH = Mathf.Round(8f * s);
        float boxPadV = Mathf.Round(6f * s);
        float headerH = Mathf.Round(InventorySectionHeaderHeight * s);
        float smallGap = Mathf.Round(InventorySmallGap * s);

        GUI.Box(rect, GUIContent.none, UiTheme.Window);

        float x = rect.x + boxPadH;
        float y = rect.y + boxPadV;
        float w = Mathf.Max(0f, rect.width - boxPadH * 2f);
        float bottom = rect.yMax - boxPadV;

        GUI.Label(new Rect(x, y, w, headerH), "Estadísticas", inventoryBoxHeadingStyle);
        y += headerH + smallGap;

        int totalRows = 2 + AllHiddenStats.Length;
        float availH = Mathf.Max(0f, bottom - y - smallGap);
        float rowH = Mathf.Min(Mathf.Round(InventoryStatRowHeight * s), Mathf.Max(15f, Mathf.Floor(availH / Mathf.Max(1, totalRows))));

        var gear = guild.PlayerGear;
        string mainText = gear.MainHand?.Weapon != null ? gear.MainHand.Weapon.Damage.ToString() : "-";
        string offText = gear.OffHand?.Weapon != null ? gear.OffHand.Weapon.Damage.ToString() : "-";

        DrawStatRow(new Rect(x, y, w, rowH), "Daño principal", mainText);
        y += rowH;
        DrawStatRow(new Rect(x, y, w, rowH), "Daño secundario", offText);
        y += rowH + smallGap;

        for (int i = 0; i < AllHiddenStats.Length; i++)
        {
            if (y + rowH > bottom + 1f) break;
            var stat = AllHiddenStats[i];
            var rowRect = new Rect(x, y, w, rowH);
            DrawStatRow(rowRect, HiddenStatText.Name(stat), HiddenStatText.Total(inventoryStats, stat));
            if (rowRect.Contains(mousePos))
                hoveredStatTip = HiddenStatText.Tip(inventoryStats, stat);
            y += rowH;
        }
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

        int used = BossGear.BackpackSize - gear.FreeCells;
        GUI.Label(new Rect(rect.x, rect.y, rect.width, headerH), $"Mochila ({used}/{BossGear.BackpackSize})", inventoryBoxHeadingStyle);

        float gridY = rect.y + headerH + smallGap;
        float cellGap = smallGap;
        int cols = BossGear.BackpackColumns;
        int rows = BossGear.BackpackRows;
        float cellByW = Mathf.Floor((rect.width - cellGap * (cols - 1)) / cols);
        float cellByH = Mathf.Floor(((rect.height - headerH - smallGap) * 0.65f - cellGap * (rows - 1)) / rows);
        float cellSize = Mathf.Max(24f, Mathf.Min(cellByW, cellByH));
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

        float infoY = gridY + rows * cellSize + (rows - 1) * cellGap + rowGap;
        float infoH = Mathf.Max(0f, rect.yMax - infoY);
        if (infoH <= 0f) return;

        var hintStyle = UiTheme.WindowSmall;
        string controlsText = "Clic izq.: seleccionar · Clic der. o doble clic: equipar / quitar\nShift + clic der.: mano secundaria";
        float hintH = Mathf.Min(infoH, hintStyle.CalcHeight(new GUIContent(controlsText), rect.width) + 2f);
        GUI.Label(new Rect(rect.x, infoY, rect.width, hintH), controlsText, hintStyle);

        float selY = infoY + hintH + rowGap;
        float selH = rect.yMax - selY;
        if (selectedBackpackIndex >= 0 && selH >= Mathf.Round(48f * s))
        {
            var sel = gear.Backpack[selectedBackpackIndex];
            if (sel != null) DrawSelectedBackpackSummary(new Rect(rect.x, selY, rect.width, selH), sel);
        }
    }

    void DrawSelectedBackpackSummary(Rect rect, GearItem item)
    {
        float s = UiTheme.Scale;
        float padH = Mathf.Round(8f * s);
        float padV = Mathf.Round(6f * s);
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

    bool DrawEquippedSlotButton(Rect rect, string slotLabel, GearItem item, InventoryClickKind clickKind, int clickIndex, Vector2 mousePos, ref GearItem hoveredItem)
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

        float pad = Mathf.Round(5f * UiTheme.Scale);
        float labelH = Mathf.Round(14f * UiTheme.Scale);
        var prev = GUI.contentColor;

        GUI.contentColor = InventoryDimColor;
        GUI.Label(new Rect(rect.x + pad, rect.y + 3f, Mathf.Max(0f, rect.width - pad * 2f), labelH), slotLabel, inventorySlotLabelStyle);

        var itemRect = new Rect(rect.x + pad, rect.y + 3f + labelH, Mathf.Max(0f, rect.width - pad * 2f), Mathf.Max(0f, rect.height - labelH - 6f));
        if (item != null)
        {
            GUI.contentColor = GearText.RarityColor(item);
            GUI.Label(itemRect, GearText.Name(item), inventorySlotItemStyle);
            if (rect.Contains(mousePos))
                hoveredItem = item;
        }
        else
        {
            GUI.contentColor = InventoryDimColor;
            GUI.Label(itemRect, "vacío", inventorySlotItemStyle);
        }
        GUI.contentColor = prev;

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
            var rarityColor = GearText.RarityColor(current);
            float barH = Mathf.Round(InventoryCellBarHeight * UiTheme.Scale);
            DrawSolidRect(new Rect(rect.x + 2f, rect.y + 2f, Mathf.Max(0f, rect.width - 4f), barH), rarityColor);

            var prev = GUI.contentColor;
            GUI.contentColor = rarityColor;
            if (current.Kind != GearKind.Garment)
            {
                string letter = RarityLetter(current.Rarity);
                GUI.Label(new Rect(rect.x, rect.y + barH, rect.width, Mathf.Round(14f * UiTheme.Scale)), letter, inventoryCellRarityStyle);
            }
            GUI.Label(new Rect(rect.x, rect.y + barH + 2f, rect.width, Mathf.Max(0f, rect.height - barH - 4f)),
                CellAbbreviation(current), inventoryCellLabelStyle);
            GUI.contentColor = prev;

            if (rect.Contains(mousePos))
            {
                hoveredItem = current;
                hoveredFromBackpack = true;
            }
        }

        if (index == selectedBackpackIndex && current != null)
            DrawRectOutline(rect, UiTheme.AccentColor, Mathf.Round(InventorySelectionBorder * UiTheme.Scale));
    }

    void DrawInventoryBottomBar(Rect rect, BossGear gear)
    {
        float s = UiTheme.Scale;
        float closeW = Mathf.Round(BossCloseButtonWidth * s);
        float storeW = Mathf.Round(InventoryStoreButtonWidth * s);
        float gap = Mathf.Round(8f * s);

        float hintRight = DrawInventoryCloseKeyHint(rect);

        var closeRect = new Rect(rect.xMax - closeW, rect.y, closeW, rect.height);
        if (GUI.Button(closeRect, "Cerrar", UiTheme.Button))
            CloseInventoryMenu();

        float rightEdge = closeRect.x - gap;
        bool canStore = selectedBackpackIndex >= 0 && selectedBackpackIndex < BossGear.BackpackSize
            && gear.Backpack[selectedBackpackIndex] != null
            && gear.Backpack[selectedBackpackIndex].Kind == GearKind.Weapon
            && gear.Backpack[selectedBackpackIndex].Weapon != null
            && (AtStorage || AtShopCounter)
            && guild.Storage.Count < Guild.WeaponStorageCapacity;

        if (canStore)
        {
            var storeRect = new Rect(rightEdge - storeW, rect.y, storeW, rect.height);
            if (GUI.Button(storeRect, "Guardar en almacén", UiTheme.Button))
                MoveSelectedWeaponToStorage();
            rightEdge = storeRect.x - gap;
        }

        if (Time.unscaledTime < inventoryErrorUntil && !string.IsNullOrEmpty(inventoryErrorText))
        {
            float errX = hintRight + gap * 2f;
            float errW = Mathf.Max(0f, rightEdge - errX);
            if (errW > 40f)
                GUI.Label(new Rect(errX, rect.y, errW, rect.height), inventoryErrorText, inventoryErrorStyle);
        }
    }

    float DrawInventoryCloseKeyHint(Rect barRect)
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
        return x + closeW;
    }

    void DrawInventoryItemTooltip(GearItem item, bool compareAgainstEquipped, BossGear gear, Vector2 mousePos)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(InventoryTooltipPadding * s);
        float tipW = Mathf.Min(Mathf.Round(InventoryTooltipWidth * s), Screen.width - 16f);
        float textW = Mathf.Max(40f, tipW - pad * 2f);
        float lineGap = Mathf.Round(3f * s);

        string name = GearText.Name(item);
        string typeLine = GearText.TypeLine(item);
        var statLines = new List<string>();
        foreach (var line in GearText.StatLines(item))
            statLines.Add(line);

        string compareLine = null;
        Color compareColor = InventoryDimColor;
        if (compareAgainstEquipped)
            TryBuildComparison(item, gear, out compareLine, out compareColor);

        float nameH = inventoryTipTitleStyle.CalcHeight(new GUIContent(name), textW);
        float totalH = pad * 2f + nameH;
        float typeH = 0f;
        if (!string.IsNullOrEmpty(typeLine))
        {
            typeH = inventoryTipBodyStyle.CalcHeight(new GUIContent(typeLine), textW);
            totalH += lineGap + typeH;
        }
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
        var prev = GUI.contentColor;

        GUI.contentColor = GearText.RarityColor(item);
        GUI.Label(new Rect(x, y, textW, nameH), name, inventoryTipTitleStyle);
        y += nameH;

        if (!string.IsNullOrEmpty(typeLine))
        {
            y += lineGap;
            GUI.contentColor = InventoryDimColor;
            GUI.Label(new Rect(x, y, textW, typeH), typeLine, inventoryTipBodyStyle);
            y += typeH;
        }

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
