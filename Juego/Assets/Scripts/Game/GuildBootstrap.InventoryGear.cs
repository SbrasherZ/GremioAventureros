using AdventurersGuild.Core;
using UnityEngine;

// The "Equipo" page (docs/borradores/hud/menu_5): what is worn around the figure at the left, the backpack at the right. Right
// click or double click puts on and takes off.
public partial class GuildBootstrap
{
    void DrawGearPage(Rect page)
    {
        var gear = guild.PlayerGear;
        float left = HudKit.Px(556f);
        DrawWornGear(new Rect(page.x, page.y, left, page.height), gear);
        float x = page.x + left + HudKit.Px(28f);
        HudKit.Fill(new Rect(x - HudKit.Px(14f), page.y, Mathf.Max(1f, HudKit.Px(1f)), page.height), new Color(HudKit.Light.r, HudKit.Light.g, HudKit.Light.b, 0.35f));
        DrawBackpack(new Rect(x, page.y, page.xMax - x, page.height), gear);
    }

    void DrawWornGear(Rect rect, BossGear gear)
    {
        float cell = HudKit.Px(66f), gap = HudKit.Px(9f);
        var items = inventoryCivilTab ? gear.Civil : gear.Armour;
        var kind = inventoryCivilTab ? InventoryClickKind.CivilSlot : InventoryClickKind.ArmourSlot;
        for (int i = 0; i < InventoryGearSlots.Length; i++)
        {
            var slot = InventoryGearSlots[i];
            var r = new Rect(rect.x, rect.y + i * (cell + gap), cell, cell);
            if (!inventoryCivilTab && slot == GearSlot.Legs && gear.Armour[(int)GearSlot.Chest] is { IsDress: true })
                EmptySlot(r, GearText.SlotName(slot), Loc.T("Las cubre el vestido. Ponerte un pantalón de armadura te lo saca.", "The dress covers them. Leg armour takes it off."), 0.45f);
            else if (WornSlot(r, GearText.SlotName(slot), items[(int)slot], kind, (int)slot)) TryUnequipSlot(slot, inventoryCivilTab);
        }

        // Nothing exists yet to wear in these.
        var others = Loc.Pick(InventoryAccessorySlotNames, InventoryAccessorySlotNamesEn);
        for (int i = 0; i < others.Length; i++)
            EmptySlot(new Rect(rect.xMax - cell, rect.y + i * (cell + gap), cell, cell), others[i], Loc.T("Todavía no hay objetos de este tipo.", "There are no items of this kind yet."), 0.45f);

        float height = (cell + gap) * InventoryGearSlots.Length - gap;
        InventoryPreviewDraw(new Rect(rect.x + cell + HudKit.Px(14f), rect.y, rect.width - (cell + HudKit.Px(14f)) * 2f, height));
        DrawActiveEffects(new Rect(rect.x + cell + HudKit.Px(24f), rect.y + HudKit.Px(8f), HudKit.Px(188f), height));

        // Combat or civil, and what goes with each.
        float y = rect.y + height + HudKit.Px(13f), row = HudKit.Px(56f);
        int now = HudKit.Tabs(rect.x + HudKit.Px(4f), y + HudKit.Px(13f), Loc.Pick(InventoryModeNames, InventoryModeNamesEn), inventoryCivilTab ? 1 : 0);
        if (now == 1 != inventoryCivilTab)
        {
            inventoryCivilTab = now == 1;
            inventoryPreviewDirty = true;
        }
        float x = rect.x + HudKit.Px(206f);
        if (!inventoryCivilTab)
        {
            if (WornSlot(new Rect(x, y, row, row), Loc.T("Mano principal", "Main hand"), gear.MainHand, InventoryClickKind.MainHand, 0)) TryUnequipHand(false);
            if (WornSlot(new Rect(x + row + gap, y, row, row), Loc.T("Otra mano", "Off hand"), gear.OffHand, InventoryClickKind.OffHand, 1)) TryUnequipHand(true);
        }
        else
        {
            // The one-leg and one-arm options, and the uniform top tucked in or not.
            if (WornSlot(new Rect(x, y, row, row), GearText.SlotName(GearSlot.Stockings), gear.Civil[(int)GearSlot.Stockings], InventoryClickKind.CivilSlot, (int)GearSlot.Stockings)) TryUnequipSlot(GearSlot.Stockings, true);
            WearOption(new Rect(x + row + HudKit.Px(5f), y, HudKit.Px(52f), row), gear.Civil[(int)GearSlot.Stockings] != null, Loc.Pick(InventorySidesLabels, InventorySidesLabelsEn), gear.StockingSides, ChooseStockingSides, Loc.T("En qué piernas llevas las medias", "Which legs wear the stockings"));
            x += row + HudKit.Px(68f);
            if (WornSlot(new Rect(x, y, row, row), GearText.SlotName(GearSlot.Gloves), gear.Civil[(int)GearSlot.Gloves], InventoryClickKind.CivilSlot, (int)GearSlot.Gloves)) TryUnequipSlot(GearSlot.Gloves, true);
            WearOption(new Rect(x + row + HudKit.Px(5f), y, HudKit.Px(52f), row), gear.Civil[(int)GearSlot.Gloves] != null, Loc.Pick(InventorySidesLabels, InventorySidesLabelsEn), gear.GloveSides, ChooseGloveSides, Loc.T("En qué brazos llevas los guantes", "Which arms wear the gloves"));
            x += row + HudKit.Px(68f);
            var top = gear.Civil[(int)GearSlot.Chest];
            WearOption(new Rect(x, y, HudKit.Px(76f), row), top != null && top.Kind == GearKind.Garment && top.Style == GarmentStyles.UniformTop, Loc.Pick(InventoryTuckLabels, InventoryTuckLabelsEn),
                gear.TopTuckedIn ? 1 : 0, i => ChooseTopTuckedIn(i == 1), Loc.T("La parte de arriba del uniforme, por fuera o metida", "The uniform top, out or tucked in"));
        }

        // Numbers.
        y += row + HudKit.Px(10f);
        float line = HudKit.Px(21f), half = (rect.width - HudKit.Px(30f)) * 0.5f, x2 = rect.x + half + HudKit.Px(30f);
        GearFigure(new Rect(rect.x, y, half, line), Loc.T("Daño principal", "Main hand damage"), gear.MainHand?.Weapon != null ? WeaponHistoryRules.EffectiveDamage(gear.MainHand.Weapon).ToString() : "—");
        GearFigure(new Rect(x2, y, half, line), Loc.T("Daño secundario", "Off hand damage"), gear.OffHand?.Weapon != null ? WeaponHistoryRules.EffectiveDamage(gear.OffHand.Weapon).ToString() : "—");
        y += line;
        GearFigure(new Rect(rect.x, y, half, line), HiddenStat.PhysicalDefence);
        GearFigure(new Rect(x2, y, half, line), HiddenStat.MagicalDefence);
        y += line;
        var weight = new Rect(rect.x, y, half, line);
        GearFigure(weight, Loc.T("Peso del equipo", "Gear weight"), $"{gear.CombatLoadout().Weight:0.0} kg");
        if (HudKit.Hovered(weight)) HudKit.Tip(weight, Loc.T("Peso del equipo", "Gear weight"), GearWeightDetail());
    }

    // What helps or hurts the Boss right now (hunger, thirst, the last dish, the feast), beside the figure.
    void DrawActiveEffects(Rect r)
    {
        var now = PlayerSurvival();
        float y = r.y;
        void Line(string text, float size, Color color)
        {
            HudKit.Fit(new Rect(r.x, y, r.width, HudKit.Px(18f)), text, size, color);
            y += HudKit.Px(18f);
        }
        void Part(float mult, string es, string en)
        {
            int percent = Mathf.RoundToInt((mult - 1f) * 100f);
            if (percent != 0) Line($"{(percent > 0 ? "+" : "−")}{Mathf.Abs(percent)} % {Loc.T(es, en)}", 12f, HudKit.White);
        }
        void Parts(float health, float strength, float stamina, float staminaRegen, float mana, float manaRegen, float crit)
        {
            Part(health, "de vida", "health");
            Part(strength, "de fuerza", "strength");
            Part(stamina, "de resistencia", "stamina");
            Part(staminaRegen, "de recuperar resistencia", "stamina recovery");
            Part(mana, "de maná", "mana");
            Part(manaRegen, "de recuperar maná", "mana recovery");
            Part(1f + crit, "de crítico", "critical chance");
            y += HudKit.Px(5f);
        }
        void Need(SurvivalSnapshot s) => Parts(s.MaxHealthMult, s.StrengthMult, s.MaxStaminaMult, s.StaminaRegenMult, s.MaxManaMult, s.ManaRegenMult, s.CritBonus);

        Line(Loc.T("Efectos activos", "Active effects"), 13.5f, HudKit.Dim);
        float start = y;
        if (now.Thirst < SurvivalTuning.DebuffStartsBelow)
        {
            Line(Loc.T($"Sed ({now.Thirst:0} de 100)", $"Thirst ({now.Thirst:0} of 100)"), 13f, HudKit.Danger);
            Need(SurvivalRules.Evaluate(NeedsTuning.Full, now.Thirst));
        }
        if (now.Hunger < SurvivalTuning.DebuffStartsBelow)
        {
            Line(Loc.T($"Hambre ({now.Hunger:0} de 100)", $"Hunger ({now.Hunger:0} of 100)"), 13f, HudKit.Danger);
            Need(SurvivalRules.Evaluate(now.Hunger, NeedsTuning.Full));
        }
        if (now.Buff != FoodBuffKind.None)
        {
            var b = SurvivalRules.SpecOf(now.Buff);
            Line($"{Loc.T(b.DisplayNameEs, b.DisplayNameEn)} · {now.BuffRemainingSeconds:0} s", 13f, HudKit.Good);
            Parts(b.HealthMult, b.StrengthMult, b.MaxStaminaMult, b.StaminaRegenMult, b.MaxManaMult, b.ManaRegenMult, b.CritBonus);
        }
        if (GuildFestivals.FeastActive(guild))
        {
            Line(Loc.T($"Banquete, hasta el día {guild.FeastBuffUntilDay}", $"Feast, until day {guild.FeastBuffUntilDay}"), 13f, HudKit.Good);
            Part(1f + GuildFestivalTuning.FeastXpBonus, "de experiencia", "experience");
            Part(1f + GuildFestivalTuning.FeastStaminaRegenBonus, "de recuperar resistencia", "stamina recovery");
        }
        if (y == start) Line(Loc.T("Ninguno", "None"), 12f, HudKit.Dim);
    }

    void GearFigure(Rect r, HiddenStat stat)
    {
        GearFigure(r, HiddenStatText.Name(stat), HiddenStatText.Total(inventoryStats, stat));
        if (HudKit.Hovered(r)) HudKit.Tip(r, HiddenStatText.Name(stat), HiddenStatText.Tip(inventoryStats, stat));
    }

    static void GearFigure(Rect r, string label, string value)
    {
        HudKit.Fit(new Rect(r.x, r.y, r.width * 0.62f, r.height), label, 13.5f, HudKit.Dim);
        HudKit.Fit(new Rect(r.x + r.width * 0.55f, r.y, r.width * 0.45f, r.height), value, 14.5f, HudKit.White, anchor: TextAnchor.MiddleRight);
    }

    static void EmptySlot(Rect r, string name, string tip, float alpha = 1f)
    {
        HudKit.Well(r, null, edge: new Color(HudKit.Light.r, HudKit.Light.g, HudKit.Light.b, 0.35f * alpha));
        HudKit.Text(new Rect(r.x + HudKit.Px(3f), r.y, r.width - HudKit.Px(6f), r.height), name, 11f, new Color(HudKit.Dim.r, HudKit.Dim.g, HudKit.Dim.b, Mathf.Max(alpha, 0.6f)), anchor: TextAnchor.MiddleCenter, wrap: true);
        HudKit.Tip(r, name, tip);
    }

    // True: take it off (right click or double click).
    bool WornSlot(Rect r, string name, GearItem item, InventoryClickKind kind, int index)
    {
        if (item == null)
        {
            EmptySlot(r, name, null);
            return false;
        }
        var evt = Event.current;
        bool off = false;
        if (evt.type == EventType.MouseDown && evt.button == 1 && r.Contains(evt.mousePosition))
        {
            off = true;
            evt.Use();
        }
        if (GUI.Button(r, GUIContent.none, GUIStyle.none) && RegisterInventoryClick(kind, index)) off = true;
        HudKit.Well(r, null);
        DrawItemTile(r, item);
        HoverGear(r, item, false);
        return off;
    }

    // Small choices one under another; dim and inert while what they are about is not worn.
    static void WearOption(Rect r, bool worn, string[] labels, int chosen, System.Action<int> choose, string tip)
    {
        float gap = HudKit.Px(3f), h = (r.height - gap * (labels.Length - 1)) / labels.Length;
        for (int i = 0; i < labels.Length; i++)
            if (HudKit.Button(new Rect(r.x, r.y + i * (h + gap), r.width, h), labels[i], worn && i == chosen ? HudKit.Look.Gold : HudKit.Look.Dark, worn, size: 11f)) choose(i);
        HudKit.Tip(r, null, tip);
    }

    void DrawBackpack(Rect rect, BossGear gear)
    {
        HudKit.Text(new Rect(rect.x, rect.y, rect.width, HudKit.Px(28f)), Loc.T("Mochila", "Backpack"), 20f, HudKit.White, big: true);
        HudKit.Text(new Rect(rect.x + HudKit.Measure(Loc.T("Mochila", "Backpack"), 20f, true).x + HudKit.Px(10f), rect.y + HudKit.Px(2f), rect.width, HudKit.Px(28f)), $"{BossGear.BackpackSize - gear.FreeCells}/{BossGear.BackpackSize}", 14f, HudKit.Dim);
        HudKit.Text(new Rect(rect.x + rect.width * 0.45f, rect.y, rect.width * 0.55f, HudKit.Px(28f)), Currency.Format(guild.PlayerCopper), 17f, HudKit.Pale, big: true, anchor: TextAnchor.MiddleRight);

        int cols = BossGear.BackpackColumns, rows = BossGear.BackpackRows;
        float gap = HudKit.Px(8f), top = rect.y + HudKit.Px(37f), foot = HudKit.Px(78f);
        float cell = Mathf.Floor(Mathf.Min((rect.width - gap * (cols - 1)) / cols, (rect.yMax - foot - top - gap * (rows - 1)) / rows));
        float x = rect.x + Mathf.Floor((rect.width - cell * cols - gap * (cols - 1)) * 0.5f);
        for (int i = 0; i < cols * rows; i++)
            BackpackCell(new Rect(x + i % cols * (cell + gap), top + i / cols * (cell + gap), cell, cell), i, gear.Backpack[i]);

        // The foot: put away, what went wrong, and the keys.
        float y = top + rows * (cell + gap) + HudKit.Px(3f);
        var picked = selectedBackpackIndex >= 0 ? gear.Backpack[selectedBackpackIndex] : null;
        bool near = BossRole && picked != null && (AtStorage || AtShopCounter);
        bool weapon = near && picked.Kind == GearKind.Weapon && picked.Weapon != null && guild.Storage.Count < guild.WeaponStorageCapacity;
        bool resource = near && picked.Kind == GearKind.Resource && picked.Count > 0 && !Guild.IsGoods(guild.Story?.FindResource(picked.ResourceId)) && guild.StockUnits < guild.StockCapacity;
        bool armour = near && picked.Kind == GearKind.Armour && guild.ArmourStorage.Count < guild.ArmourStorageCapacity;
        bool canStore = weapon || resource || armour;
        if (canStore)
        {
            if (HudKit.Button(new Rect(rect.x + HudKit.Px(6f), y, HudKit.Px(230f), HudKit.Px(32f)), Loc.T("Guardar en el almacén", "Put in the storeroom")))
            {
                if (weapon) MoveSelectedWeaponToStorage();
                else if (armour) MoveSelectedArmourToStorage();
                else MoveSelectedResourceToStorage();
            }
        }
        if (Time.unscaledTime < inventoryErrorUntil && !string.IsNullOrEmpty(inventoryErrorText))
        {
            float ex = canStore ? HudKit.Px(250f) : 0f;
            HudKit.Fit(new Rect(rect.x + ex, y, rect.width - ex, HudKit.Px(32f)), inventoryErrorText, 14f, HudKit.Danger);
        }
        else if (!canStore)
        {
            float ky = y + HudKit.Px(16f), kx = HudKit.Key(rect.x, ky, Loc.T("Clic der.", "Right click"));
            string put = Loc.T("poner, quitar o usar", "put on, take off or use");
            HudKit.Text(new Rect(kx, y, rect.width, HudKit.Px(32f)), put, 13f, HudKit.Dim);
            kx = HudKit.Key(kx + HudKit.Measure(put, 13f).x + HudKit.Px(18f), ky, "Shift", secondary: true);
            HudKit.Text(new Rect(kx, y, rect.width, HudKit.Px(32f)), Loc.T("con clic der.: a la otra mano", "with right click: other hand"), 13f, HudKit.Dim);
        }
    }

    void BackpackCell(Rect r, int index, GearItem item)
    {
        if (item == null)
        {
            HudKit.Well(r, null);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) selectedBackpackIndex = -1;
            return;
        }
        QuickBarDragSource(r, item);
        var evt = Event.current;
        if (evt.type == EventType.MouseDown && evt.button == 1 && r.Contains(evt.mousePosition))
        {
            bool offHand = item.Kind != GearKind.Resource && (evt.shift || IsShiftHeld());
            evt.Use();
            UseFromBackpack(index, item, offHand);
            return;
        }
        if (GUI.Button(r, GUIContent.none, GUIStyle.none))
        {
            selectedBackpackIndex = index;
            if (RegisterInventoryClick(InventoryClickKind.Backpack, index)) UseFromBackpack(index, item, false);
        }

        var current = guild.PlayerGear.Backpack[index];
        HudKit.Well(r, null);
        if (current == null) return;
        DrawItemTile(r, current);
        HoverGear(r, current, true, forced: index == inventoryForcedHover);
        if (index == selectedBackpackIndex) HudKit.Outline(r, HudKit.Gold, 2f);
        // The arrows or bolts the quiver shoots: a green frame.
        else if (current.Kind == GearKind.Resource && Ammo.KindOf(current.ResourceId) is AmmoKind kind && guild.PlayerGear.ChosenAmmo(kind) == current.ResourceId)
            HudKit.Outline(r, HudKit.Good, 2f);
    }

    // Right click or double click on a backpack item: worn, read, lit or loaded, by what it is.
    void UseFromBackpack(int index, GearItem item, bool offHand)
    {
        if (item.Kind != GearKind.Resource)
        {
            TryEquipFromBackpack(index, offHand);
            return;
        }
        selectedBackpackIndex = index;
        if (item.IsTorch) TryEquipFromBackpack(index, true);
        else if (Guild.JobForBook(item.ResourceId).HasValue) TryReadJobBookFromBackpack(index);
        else if (item.ResourceId == ShowcaseTuning.AxeId || item.ResourceId == ShowcaseTuning.RodId) ShowPassiveToolBackpackHint(item.ResourceId);
        else if (Ammo.IsAmmo(item.ResourceId)) ChooseAmmoFromBackpack(item);
        else if (Consumables.Find(item.ResourceId) is ConsumableDef consumable) UseConsumableFromBackpack(consumable);
    }
}
