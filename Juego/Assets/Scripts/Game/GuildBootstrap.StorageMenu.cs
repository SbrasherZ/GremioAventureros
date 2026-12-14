using System;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Guild storage window for weapons and resources, opened with E at the display stand without pausing the simulation.
public partial class GuildBootstrap
{
    const float StorageMenuWidth = 760f;
    const float StorageMenuHeight = 520f;
    const float StorageSmallButtonWidth = 28f;
    const float StoragePriceWidth = 76f;
    const float StorageTakeOffButtonWidth = 72f;
    const float StorageActionButtonWidth = 112f;
    const float StorageToBagButtonWidth = 104f;
    const float StorageResourceToBagButtonWidth = StorageToBagButtonWidth;
    const int StorageToBagUnits = 10;
    const float StorageUseButtonWidth = 104f;
    const float StorageSmeltButtonWidth = 176f;
    const double SalePriceStepShare = 0.1;

    enum StorageTab { Weapons, Resources, Smelting, Ammo, Armour, Alchemy }

    static readonly string[] StorageTabNames = { "Armas", "Recursos", "Fundición", "Munición", "Armaduras", "Alquimia" };

    bool showStorageMenu;
    StorageTab storageTab = StorageTab.Weapons;
    Vector2 storageWeaponsScroll;
    Vector2 storageResourcesScroll;
    Vector2 storageSmeltingScroll;
    Vector2 storageAlchemyScroll;
    string smeltFeedback;
    string alchemyFeedback;
    bool alchemyWithGuildStock;

    bool StorageMenuOpen(Keyboard keyboard)
    {
        if (showStorageMenu)
        {
            if (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                CloseStorageMenu();
            return true;
        }

        bool canOpenBossStorage = BossRole && AtStorage;
        bool canOpenAdventurerSmelt = AdventurerMode && AtStorage;
        if (!building && !NearGate() && !(AtCounter && HasCounterRequest) && !(BossRole && AtCounterFacing) && !AtBossChair && keyboard.eKey.wasPressedThisFrame)
        {
            if (AtAlchemyFacing)
            {
                OpenStorageAlchemyTab();
                return true;
            }
            if (canOpenBossStorage || canOpenAdventurerSmelt)
            {
                OpenStorageMenu();
                return true;
            }
        }
        return false;
    }

    void OpenStorageAlchemyTab()
    {
        storageTab = StorageTab.Alchemy;
        OpenStorageMenu();
    }

    void OpenStorageWeaponsTab()
    {
        storageTab = StorageTab.Weapons;
        OpenStorageMenu();
    }

    void OpenStorageMenu()
    {
        if (showStorageMenu) return;
        showStorageMenu = true;
        storageWeaponsScroll = Vector2.zero;
        storageResourcesScroll = Vector2.zero;
        storageSmeltingScroll = Vector2.zero;
        storageAlchemyScroll = Vector2.zero;
        smeltFeedback = null;
        fletchFeedback = null;
        alchemyFeedback = null;
        craftResult = null;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseStorageMenu()
    {
        if (!showStorageMenu) return;
        showStorageMenu = false;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void DrawStorageMenu()
    {
        if (!showStorageMenu) return;
        EnsureBossMenuStyles();

        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round(StorageMenuWidth * s), Screen.width - 40f);
        float height = Mathf.Min(Mathf.Round(StorageMenuHeight * s), Screen.height - 40f);
        float tabH = Mathf.Round(BossTabHeight * s);
        float btnH = Mathf.Round(BossButtonHeight * s);
        float closeW = Mathf.Round(BossCloseButtonWidth * s);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        Vector2 storageMousePos = Event.current != null ? Event.current.mousePosition : new Vector2(-1f, -1f);
        Resource hoveredResource = null;
        int hoveredResourceUnits = 0;

        GUILayout.BeginArea(area, pauseBoxStyle);
        if (AdventurerMode)
        {
            if (storageTab != StorageTab.Armour && storageTab != StorageTab.Alchemy) storageTab = StorageTab.Smelting; // the rest is the guild's
            GUILayout.Label("[ Taller ]", pauseTitleStyle);
            GUILayout.Space(Mathf.Round(6f * s));
            GUILayout.BeginHorizontal();
            foreach (var tab in new[] { StorageTab.Smelting, StorageTab.Armour, StorageTab.Alchemy })
                if (CraftChoice(StorageTabNames[(int)tab], tab == storageTab, tabH)) storageTab = tab;
            GUILayout.EndHorizontal();
            GUILayout.Space(Mathf.Round(8f * s));
            if (storageTab == StorageTab.Armour) DrawStorageArmourTab();
            else if (storageTab == StorageTab.Alchemy) DrawStorageAlchemyTab();
            else DrawStorageSmeltingTab();
        }
        else
        {
            GUILayout.Label($"[ Almacén · {guild.Name} ]", pauseTitleStyle);
            GUILayout.Space(Mathf.Round(6f * s));

            GUILayout.BeginHorizontal();
            for (int i = 0; i < StorageTabNames.Length; i++)
            {
                var tab = (StorageTab)i;
                GUI.contentColor = tab == storageTab ? UiTheme.AccentColor : Color.white;
                if (UiTheme.FitButton(StorageTabNames[i], UiTheme.Button, tabH))
                    storageTab = tab;
            }
            GUI.contentColor = Color.white;
            GUILayout.EndHorizontal();
            GUILayout.Space(Mathf.Round(8f * s));

            if (storageTab == StorageTab.Weapons) DrawStorageWeaponsTab();
            else if (storageTab == StorageTab.Resources) DrawStorageResourcesTab(area, storageMousePos, ref hoveredResource, ref hoveredResourceUnits);
            else if (storageTab == StorageTab.Smelting) DrawStorageSmeltingTab();
            else if (storageTab == StorageTab.Ammo) DrawStorageAmmoTab();
            else if (storageTab == StorageTab.Alchemy) DrawStorageAlchemyTab();
            else DrawStorageArmourTab();
        }

        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.BeginHorizontal();
        DrawCloseKeyHint();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton("Cerrar", UiTheme.Button, closeW, btnH))
            CloseStorageMenu();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
        UiTheme.Corners(area);

        if (hoveredResource != null)
        {
            EnsureInventoryStyles();
            int stackCount = Math.Max(1, Math.Min(hoveredResourceUnits, GearTuning.StackMax));
            var previewItem = GearItem.OfResource(hoveredResource.Id, stackCount, hoveredResource.Rarity);
            DrawInventoryItemTooltip(previewItem, false, guild.PlayerGear, storageMousePos, showActionHint: false, resourceCountOverride: hoveredResourceUnits);
        }
    }

    void DrawStorageWeaponsTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);

        GUILayout.Label(
            $"Almacén {guild.Storage.Count}/{Guild.WeaponStorageCapacity} · a la venta {guild.SaleList.Count}/{guild.SaleListCapacity} · caja {Currency.Format(guild.Copper)}",
            pauseHeadingStyle);
        string shopLine = guild.GuildShopOpen
            ? $"Tienda abierta ({(guild.BossAtShop ? "Jefe en el mostrador" : "recepcionista")})"
            : "Tienda cerrada (nadie atiende)";
        GUILayout.Label(shopLine, pauseBodyStyle);

        int unappraised = 0;
        int totalAppraiseCost = 0;
        foreach (var w in guild.Storage)
        {
            if (w == null || w.AppraisedValue != null) continue;
            unappraised++;
            totalAppraiseCost += guild.AppraisalCostOf(w);
        }

        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.BeginHorizontal();
        bool prevEnabled = GUI.enabled;
        bool canAppraiseAll = unappraised > 0;
        GUI.enabled = canAppraiseAll;
        string appraiseAllLabel = canAppraiseAll
            ? $"Tasar todo ({unappraised} {(unappraised == 1 ? "arma" : "armas")}, {Currency.Format(totalAppraiseCost)})"
            : "Tasar todo (0 armas)";
        if (GUILayout.Button(appraiseAllLabel, canAppraiseAll ? UiTheme.Button : UiTheme.ButtonOff, GUILayout.Height(btnH)))
            AppraiseAllInStorage();
        GUI.enabled = prevEnabled;
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(6f * s));

        if (guild.SaleList.Count == 0 && guild.Storage.Count == 0)
        {
            GUILayout.Label("No hay armas en el almacén.", pauseBodyStyle);
            GUILayout.FlexibleSpace();
            return;
        }

        storageWeaponsScroll = GUILayout.BeginScrollView(storageWeaponsScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        if (guild.SaleList.Count > 0)
        {
            GUILayout.Label("A la venta", pauseHeadingStyle);
            foreach (var offer in guild.SaleList.ToList())
            {
                if (offer?.Weapon == null) continue;
                DrawSaleWeaponRow(offer);
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }

        if (guild.Storage.Count > 0)
        {
            if (guild.SaleList.Count > 0) GUILayout.Space(Mathf.Round(6f * s));
            GUILayout.Label("En almacén", pauseHeadingStyle);
            foreach (var w in guild.Storage.ToList())
            {
                if (w == null) continue;
                DrawStoredWeaponRow(w);
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }

        GUILayout.EndScrollView();
    }

    void DrawSaleWeaponRow(SaleOffer offer)
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float smallW = Mathf.Round(StorageSmallButtonWidth * s);
        float priceW = Mathf.Round(StoragePriceWidth * s);
        float takeOffW = Mathf.Round(StorageTakeOffButtonWidth * s);

        var w = offer.Weapon;
        GUILayout.BeginHorizontal();
        DrawWeaponRowInfo(w);

        bool prevEnabled = GUI.enabled;
        bool canDec = offer.Price > 1;
        GUI.enabled = canDec;
        if (UiTheme.FitButton("−", canDec ? UiTheme.Button : UiTheme.ButtonOff, smallW, btnH))
            AdjustSalePrice(offer, -1);
        GUI.enabled = prevEnabled;

        GUILayout.Label(Currency.Format(offer.Price), pauseBodyStyle, GUILayout.Width(priceW));

        if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
            AdjustSalePrice(offer, 1);

        if (UiTheme.FitButton("Quitar", UiTheme.Button, takeOffW, btnH))
        {
            if (guild.TakeOffSale(w))
            {
                Log($"Retirado de la venta: {DisplayText.WeaponName(w)}", LogTab.Sales);
                Save();
            }
        }
        GUILayout.EndHorizontal();
    }

    void DrawStoredWeaponRow(Weapon w)
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float actionW = Mathf.Round(StorageActionButtonWidth * s);

        GUILayout.BeginHorizontal();
        DrawWeaponRowInfo(w);

        bool prevEnabled = GUI.enabled;
        if (w.AppraisedValue == null)
        {
            int cost = guild.AppraisalCostOf(w);
            bool canAppraise = guild.Copper >= cost;
            GUI.enabled = canAppraise;
            if (UiTheme.FitButton($"Tasar ({Currency.Format(cost)})", canAppraise ? UiTheme.Button : UiTheme.ButtonOff, actionW, btnH))
            {
                if (guild.Appraise(w, rng))
                {
                    Log($"Tasado: {DisplayText.WeaponName(w)} ≈{Currency.Format(w.AppraisedValue.Value)}", LogTab.Sales);
                    Save();
                }
                else
                {
                    Log($"Falta dinero para tasar ({Currency.Format(cost)})", LogTab.Sales);
                }
            }
            GUI.enabled = prevEnabled;
        }

        if (Guild.CrownBuys(w))
        {
            int crownOffer = CrownWeaponOffer(w);
            if (UiTheme.FitButton($"Corona: {Currency.Format(crownOffer)}", UiTheme.Button, actionW, btnH))
            {
                int paid = guild.Sell(w);
                if (paid > 0)
                {
                    Log($"La Corona pagó {Currency.Format(paid)} por {DisplayText.WeaponName(w)}", LogTab.Sales);
                    Save();
                }
            }
        }

        bool needsAppraisal = Weapon.HasHiddenMagic(w);
        if (guild.SaleListCapacity > 0)
        {
            bool canPutOnSale = !needsAppraisal && guild.SaleList.Count < guild.SaleListCapacity;
            GUI.enabled = canPutOnSale;
            if (UiTheme.FitButton("A la venta", canPutOnSale ? UiTheme.Button : UiTheme.ButtonOff, actionW, btnH) && canPutOnSale)
            {
                int price = guild.SuggestedPrice(w);
                if (guild.PutOnSale(w, price))
                {
                    Log($"En venta: {DisplayText.WeaponName(w)} por {Currency.Format(price)}", LogTab.Sales);
                    Save();
                }
            }
            GUI.enabled = prevEnabled;
        }

        if (guild.PlayerGear.FreeCells > 0)
        {
            float toBagW = Mathf.Round(StorageToBagButtonWidth * s);
            if (UiTheme.FitButton("A la mochila", UiTheme.Button, toBagW, btnH))
            {
                if (guild.Storage.Remove(w))
                {
                    if (guild.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(w)))
                    {
                        Log($"A la mochila: {DisplayText.WeaponName(w)}", LogTab.Sales);
                        Save();
                    }
                    else
                    {
                        guild.Storage.Add(w);
                    }
                }
            }
        }

        GUILayout.EndHorizontal();
        if (needsAppraisal)
        {
            GUI.contentColor = UiTheme.WarningColor;
            GUILayout.Label("Tasala primero", UiTheme.WindowSmall);
            GUI.contentColor = Color.white;
        }
    }

    void DrawWeaponRowInfo(Weapon w)
    {
        GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
        GUI.contentColor = WeaponModel.RarityColor[(int)w.Rarity];
        GUILayout.Label(DisplayText.WeaponName(w), pauseHeadingStyle);
        GUI.contentColor = Color.white;
        string appraised = w.AppraisedValue != null
            ? $"Tasado ≈{Currency.Format(w.AppraisedValue.Value)}"
            : "Sin tasar";
        GUILayout.Label($"{DisplayText.Of(w.Rarity)} · {DisplayText.MetalOf(w.Rarity)} · Daño {w.Damage} · {appraised}", pauseBodyStyle);
        var magicLines = GearText.WeaponMagicLines(w);
        for (int i = 0; i < magicLines.Count; i++)
        {
            GUI.contentColor = GearText.PassiveColor(magicLines[i].tier);
            GUILayout.Label(magicLines[i].text, UiTheme.WindowSmall);
        }
        GUI.contentColor = Color.white;
        GUILayout.EndVertical();
    }

    void AppraiseAllInStorage()
    {
        bool any = false;
        Weapon firstUnpaid = null;
        foreach (var w in guild.Storage)
        {
            if (w == null || w.AppraisedValue != null) continue;
            if (guild.Appraise(w, rng))
            {
                Log($"Tasado: {DisplayText.WeaponName(w)} ≈{Currency.Format(w.AppraisedValue.Value)}", LogTab.Sales);
                any = true;
            }
            else
            {
                firstUnpaid ??= w;
                break;
            }
        }
        if (any) Save();
        else if (firstUnpaid != null)
            Log($"Falta dinero para tasar ({Currency.Format(guild.AppraisalCostOf(firstUnpaid))})", LogTab.Sales);
    }

    int CrownWeaponOffer(Weapon w) => guild.CrownOffer(w);

    void AdjustSalePrice(SaleOffer offer, int direction)
    {
        if (offer?.Weapon == null) return;
        int step = Math.Max(1, (int)Math.Round(offer.Price * SalePriceStepShare));
        int next = Math.Max(1, offer.Price + direction * step);
        if (next == offer.Price) return;
        offer.Price = next;
        Log($"Precio de {DisplayText.WeaponName(offer.Weapon)}: {Currency.Format(offer.Price)}", LogTab.Sales);
        Save();
    }

    void DrawStorageResourcesTab(Rect area, Vector2 storageMousePos, ref Resource hoveredResource, ref int hoveredResourceUnits)
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float useW = Mathf.Round(StorageUseButtonWidth * s);
        float toBagW = Mathf.Round(StorageResourceToBagButtonWidth * s);

        GUILayout.Label($"Recursos {guild.StockUnits}/{Guild.StockCapacity} · valen ≈{Currency.Format(guild.StockValue)} hoy", pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(6f * s));

        var rows = ResourceRows();
        if (rows.Count == 0)
        {
            GUILayout.Label("No hay recursos en el almacén.", pauseBodyStyle);
            GUILayout.FlexibleSpace();
        }
        else
        {
            storageResourcesScroll = GUILayout.BeginScrollView(storageResourcesScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            foreach (var r in rows)
            {
                int units = guild.Stock.TryGetValue(r.Id, out int n) ? n : 0;
                int price = guild.PriceToday(r);
                ResourceUse use = guild.UseOf(r.Id);

                GUILayout.BeginHorizontal();
                GUILayout.Label($"{Capital(r.Units)} · ×{units} · {Currency.Format(price)} c/u", pauseBodyStyle, GUILayout.ExpandWidth(true));

                int room = guild.PlayerGear.RoomFor(r.Id);
                int move = Math.Min(Math.Min(units, StorageToBagUnits), room);
                bool prevEnabled = GUI.enabled;
                GUI.enabled = move > 0;
                if (UiTheme.FitButton("A la mochila", move > 0 ? UiTheme.Button : UiTheme.ButtonOff, toBagW, btnH))
                {
                    if (guild.TakeStock(r.Id, move))
                    {
                        int added = guild.PlayerGear.AddResource(r.Id, move, r.Rarity);
                        if (added < move) guild.AddStock(r.Id, move - added);
                        if (added > 0)
                        {
                            Log($"A la mochila: {Capital(r.Units)} ×{added}", LogTab.Sales);
                            Save();
                        }
                    }
                }
                bool canToggleUse = use != ResourceUse.Shop;
                GUI.enabled = canToggleUse;
                if (UiTheme.FitButton(UseNames[(int)use], canToggleUse ? UiTheme.Button : UiTheme.ButtonOff, useW, btnH) && canToggleUse)
                {
                    var next = use == ResourceUse.Crown ? ResourceUse.NotBought : ResourceUse.Crown;
                    guild.SetUse(r.Id, next);
                    Log($"{Capital(r.Units)}: {UseNames[(int)next]}", LogTab.Sales);
                    Save();
                }
                GUI.enabled = prevEnabled;
                GUILayout.EndHorizontal();

                Rect rowRect = GUILayoutUtility.GetLastRect();
                if (Event.current != null && Event.current.type == EventType.Repaint && rowRect.Contains(Event.current.mousePosition))
                {
                    hoveredResource = r;
                    hoveredResourceUnits = units;
                }

                GUILayout.Space(Mathf.Round(4f * s));
            }
            GUILayout.EndScrollView();

            Rect scrollRect = GUILayoutUtility.GetLastRect();
            if (Event.current != null && Event.current.type == EventType.Repaint
                && !scrollRect.Contains(storageMousePos - area.position))
            {
                hoveredResource = null;
            }
        }

        if (guild.SaleValue > 0)
        {
            GUILayout.Space(Mathf.Round(6f * s));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Vender a la Corona ({Currency.Format(guild.SaleValue)})", UiTheme.Button, GUILayout.Height(btnH)))
                SellResourcesToCrown();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
        else if (guild.StockUnits > 0)
        {
            GUILayout.Space(Mathf.Round(4f * s));
            GUILayout.Label("El stock actual está a la venta en el Mostrador.", pauseBodyStyle);
        }
    }

    static string SmeltButtonLabel(int ingots) =>
        ingots == 1 ? "Fundir (1 lingote)" : $"Fundir ({ingots} lingotes)";

    static string SmeltResultMessage(SmeltOutcome outcome) =>
        outcome.Ingots == 1
            ? $"Fundiste {outcome.OreUsed} minerales en 1 lingote"
            : $"Fundiste {outcome.OreUsed} minerales en {outcome.Ingots} lingotes";

    string SmeltResourceLabel(string resourceId)
    {
        var r = narrative?.FindResource(resourceId);
        if (r != null && !string.IsNullOrEmpty(r.Units)) return Capital(r.Units);
        return resourceId ?? "";
    }

    // ---------- Wooden arrows and bolts out of the storeroom's planks (Guild.FletchStock) ----------
    const float FletchNameWidth = 190f, FletchCountWidth = 90f, FletchButtonWidth = 190f, FletchFigureWidth = 170f;
    const int FletchPlanksMax = 99; // planks in one go
    int fletchPlanks = 1;
    string fletchFeedback;

    void OpenStorageAmmoTab()
    {
        storageTab = StorageTab.Ammo;
        OpenStorageMenu();
    }

    void DrawStorageAmmoTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s), small = Mathf.Round(StorageSmallButtonWidth * s);
        int wood = guild.Stock.TryGetValue(Guild.WoodId, out int w) ? w : 0;
        int planks = Mathf.Clamp(fletchPlanks, 1, Mathf.Clamp(wood, 1, FletchPlanksMax));
        fletchPlanks = planks;
        int made = planks * Crafting.CraftArrowsPerWood;
        bool can = wood >= planks;

        GUILayout.BeginHorizontal();
        UiTheme.Figure("En el almacén", wood.ToString(), SmeltResourceLabel(Guild.WoodId).ToLowerInvariant(), pauseBodyStyle, wood > 0 ? UiTheme.Tone.Plain : UiTheme.Tone.Risk, Mathf.Round(FletchFigureWidth * s));
        UiTheme.Figure("Gastas", planks.ToString(), planks == 1 ? "tablón" : "tablones", pauseBodyStyle, can ? UiTheme.Tone.Plain : UiTheme.Tone.Risk, Mathf.Round(FletchFigureWidth * s));
        UiTheme.Figure("Sale", made.ToString(), "flechas o virotes de madera", pauseBodyStyle, UiTheme.Tone.Good);
        GUILayout.EndHorizontal();

        UiTheme.Block("Cuántos tablones", pauseBodyStyle);
        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton("−", UiTheme.Button, small, btnH)) fletchPlanks = Mathf.Max(1, planks - 1);
        UiTheme.ButtonRowCell(planks.ToString(), pauseBodyStyle, Mathf.Round(44f * s), btnH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, true);
        if (UiTheme.FitButton("+", UiTheme.Button, small, btnH)) fletchPlanks = Mathf.Min(Mathf.Clamp(wood, 1, FletchPlanksMax), planks + 1);
        GUILayout.Space(Mathf.Round(8f * s));
        if (UiTheme.FitButton("Todos", UiTheme.Button, Mathf.Round(StorageTakeOffButtonWidth * s), btnH)) fletchPlanks = Mathf.Clamp(wood, 1, FletchPlanksMax);
        GUILayout.Space(Mathf.Round(12f * s));
        UiTheme.ButtonRowCell($"1 tablón = {Crafting.CraftArrowsPerWood}", pauseBodyStyle, 0f, btnH, UiTheme.Tone.Dim);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        UiTheme.Block("Fabricar", pauseBodyStyle);
        foreach (var kind in new[] { AmmoKind.Arrow, AmmoKind.Bolt })
        {
            string id = Ammo.Ids(kind)[0];
            int have = guild.Stock.TryGetValue(id, out int n) ? n : 0;
            GUILayout.BeginHorizontal();
            UiTheme.ButtonRowCell(SmeltResourceLabel(id), pauseBodyStyle, Mathf.Round(FletchNameWidth * s), btnH);
            UiTheme.ButtonRowCell($"hay {have}", pauseBodyStyle, Mathf.Round(FletchCountWidth * s), btnH, UiTheme.Tone.Dim);
            UiTheme.ButtonRowCell($"→ {have + made}", pauseBodyStyle, Mathf.Round(FletchCountWidth * s), btnH, can ? UiTheme.Tone.Good : UiTheme.Tone.Dim, TextAnchor.MiddleLeft, true);
            GUILayout.FlexibleSpace();
            bool prevEnabled = GUI.enabled;
            GUI.enabled = can;
            if (UiTheme.FitButton($"Fabricar {made} {(kind == AmmoKind.Arrow ? "flechas" : "virotes")}", can ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(FletchButtonWidth * s), btnH))
            {
                int done = guild.FletchStock(id, planks);
                if (done > 0)
                {
                    fletchFeedback = $"Fabricaste {done} {SmeltResourceLabel(id).ToLowerInvariant()} con {done / Crafting.CraftArrowsPerWood} {(done == Crafting.CraftArrowsPerWood ? "tablón" : "tablones")}";
                    Log(fletchFeedback, LogTab.Sales);
                    Save();
                }
            }
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();
            GUILayout.Space(Mathf.Round(4f * s));
        }
        if (!can) UiTheme.Note("Faltan tablones de roble en el almacén.", pauseBodyStyle, UiTheme.Tone.Risk, TextAnchor.UpperRight);
        else if (!string.IsNullOrEmpty(fletchFeedback)) UiTheme.Note(fletchFeedback, pauseBodyStyle, UiTheme.Tone.Good, TextAnchor.UpperRight);
        UiTheme.Note("Las de hierro y acero no se fabrican: se compran.", pauseBodyStyle);
        GUILayout.FlexibleSpace();
    }

    void DrawStorageSmeltingTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float smeltBtnW = Mathf.Round(StorageSmeltButtonWidth * s);

        GUILayout.Label($"Fundición · {Crafting.OrePerIngot} minerales por lingote (el sobrante se conserva)", pauseHeadingStyle);
        if (!string.IsNullOrEmpty(smeltFeedback))
        {
            Color prevColor = GUI.contentColor;
            GUI.contentColor = UiTheme.AccentColor;
            GUILayout.Label(smeltFeedback, pauseBodyStyle);
            GUI.contentColor = prevColor;
        }
        GUILayout.Space(Mathf.Round(6f * s));

        storageSmeltingScroll = GUILayout.BeginScrollView(storageSmeltingScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        if (BossRole)
        {
            GUILayout.Label("Almacén del gremio", pauseHeadingStyle);
            GUILayout.Space(Mathf.Round(4f * s));
            for (int i = 0; i < Crafting.SmeltableOres.Length; i++)
            {
                string oreId = Crafting.SmeltableOres[i];
                int oreUnits = guild.Stock.TryGetValue(oreId, out int n) ? n : 0;
                var plan = Crafting.Smelt(oreId, oreUnits);
                int ingotUnits = guild.Stock.TryGetValue(plan.IngotId, out int ing) ? ing : 0;

                GUILayout.BeginHorizontal();
                string lackNote = oreUnits > 0 && plan.Ingots == 0 ? $" · faltan {Crafting.OrePerIngot - oreUnits}" : "";
                GUILayout.Label(
                    $"{SmeltResourceLabel(oreId)} · ×{oreUnits} → {SmeltResourceLabel(plan.IngotId)} (×{ingotUnits}){lackNote}",
                    pauseBodyStyle, GUILayout.ExpandWidth(true));

                bool prevEnabled = GUI.enabled;
                bool canSmelt = plan.Ingots > 0;
                GUI.enabled = canSmelt;
                if (UiTheme.FitButton(SmeltButtonLabel(plan.Ingots), canSmelt ? UiTheme.Button : UiTheme.ButtonOff, smeltBtnW, btnH))
                {
                    var outcome = guild.SmeltStock(oreId);
                    if (outcome.Smelted)
                    {
                        smeltFeedback = SmeltResultMessage(outcome);
                        Log(smeltFeedback, LogTab.Sales);
                        Save();
                    }
                }
                GUI.enabled = prevEnabled;
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(4f * s));
            }

            GUILayout.Space(Mathf.Round(8f * s));
        }
        GUILayout.Label("Mochila", pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));
        for (int i = 0; i < Crafting.SmeltableOres.Length; i++)
        {
            string oreId = Crafting.SmeltableOres[i];
            int oreUnits = guild.PlayerGear.CountResource(oreId);
            string ingotId = Crafting.IngotForOre(oreId);
            int ingotUnits = guild.PlayerGear.CountResource(ingotId);
            int smeltable = guild.PlayerGear.MaxSmeltableIngots(oreId);
            bool fullBag = oreUnits >= Crafting.OrePerIngot && smeltable == 0;

            GUILayout.BeginHorizontal();
            string note = fullBag
                ? " · mochila llena"
                : oreUnits > 0 && oreUnits < Crafting.OrePerIngot
                    ? $" · faltan {Crafting.OrePerIngot - oreUnits}"
                    : "";
            GUILayout.Label(
                $"{SmeltResourceLabel(oreId)} · ×{oreUnits} → {SmeltResourceLabel(ingotId)} (×{ingotUnits}){note}",
                pauseBodyStyle, GUILayout.ExpandWidth(true));

            bool prevEnabled = GUI.enabled;
            bool canSmelt = smeltable > 0;
            GUI.enabled = canSmelt;
            if (UiTheme.FitButton(SmeltButtonLabel(smeltable), canSmelt ? UiTheme.Button : UiTheme.ButtonOff, smeltBtnW, btnH))
            {
                Rarity ingotRarity = narrative?.FindResource(ingotId)?.Rarity ?? Rarity.Common;
                var outcome = guild.PlayerGear.SmeltOre(oreId, ingotRarity);
                if (outcome.Smelted)
                {
                    smeltFeedback = SmeltResultMessage(outcome);
                    Log(smeltFeedback, LogTab.Sales);
                    Save();
                }
            }
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();
            GUILayout.Space(Mathf.Round(4f * s));
        }

        GUILayout.EndScrollView();
    }

    void DrawStorageAlchemyTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float craftBtnW = Mathf.Round(StorageSmeltButtonWidth * s);
        int level = guild.PlayerMainJobLevel(MainJob.Alchemist);
        bool guildStock = alchemyWithGuildStock && BossRole;

        GUILayout.BeginHorizontal();
        GUILayout.Label(level > 0
            ? $"Alquimia · nivel {level} · cada poción da +{Guild.BrewExperience} exp."
            : "Alquimia · sin aprender", pauseHeadingStyle, GUILayout.ExpandWidth(true));
        if (BossRole)
        {
            if (CraftChoice("Con tu mochila", !guildStock, btnH)) alchemyWithGuildStock = false;
            if (CraftChoice("Con el almacén", guildStock, btnH)) alchemyWithGuildStock = true;
        }
        GUILayout.EndHorizontal();

        if (level <= 0)
        {
            GUILayout.Space(Mathf.Round(6f * s));
            UiTheme.Note("Para preparar pociones hace falta el Libro de Alquimista Principiante (Mostrador de Tienda, Libros de trabajo).", pauseBodyStyle, UiTheme.Tone.Risk);
        }
        if (!string.IsNullOrEmpty(alchemyFeedback))
        {
            GUILayout.Space(Mathf.Round(4f * s));
            UiTheme.Note(alchemyFeedback, pauseBodyStyle, UiTheme.Tone.Good);
        }
        GUILayout.Space(Mathf.Round(6f * s));

        storageAlchemyScroll = GUILayout.BeginScrollView(storageAlchemyScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        foreach (var recipe in Guild.AlchemistRecipes)
        {
            var prod = narrative?.FindResource(recipe.ProductId);
            string prodName = prod != null ? Capital(prod.Unit) : recipe.ProductId;
            int carried = guild.PlayerGear.CountResource(recipe.ProductId);
            int stockCount = BossRole && guild.Stock.TryGetValue(recipe.ProductId, out int st) ? st : 0;
            string haveLine = BossRole
                ? $"en mochila {carried} · almacén {stockCount}"
                : $"en mochila {carried}";

            var parts = new System.Collections.Generic.List<string>();
            for (int i = 0; i < recipe.Inputs.Count; i++)
            {
                var (id, need) = recipe.Inputs[i];
                int have = guildStock
                    ? (guild.Stock.TryGetValue(id, out int gHave) ? gHave : 0)
                    : guild.PlayerGear.CountResource(id);
                var ir = narrative?.FindResource(id);
                string iname = ir != null ? ir.Units : id;
                parts.Add($"{iname} {have}/{need}");
            }
            string blocker = guild.PotionBrewBlocker(recipe, guildStock);

            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.Label($"{prodName} ({haveLine})", pauseHeadingStyle);
            UiTheme.Note(string.Join(" · ", parts), pauseBodyStyle);
            GUILayout.EndVertical();

            bool prevEnabled = GUI.enabled;
            bool canBrew = blocker == null;
            GUI.enabled = canBrew;
            if (UiTheme.FitButton("Preparar", canBrew ? UiTheme.Button : UiTheme.ButtonOff, craftBtnW, btnH) && guild.BrewPotion(recipe, guildStock))
            {
                alchemyFeedback = $"Preparaste 1 {prod?.Unit ?? recipe.ProductId}.";
                Log(alchemyFeedback, LogTab.Sales, guild.PlayerAdventurer);
                playerFigure?.Gesture();
                int now = guild.PlayerMainJobLevel(MainJob.Alchemist);
                if (now > level) Log($"Tu oficio de {DisplayText.Of(MainJob.Alchemist)} subió a nivel {now}", LogTab.Adventures);
                Save();
            }
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();
            if (blocker != null) UiTheme.Note(blocker, pauseBodyStyle, UiTheme.Tone.Risk, TextAnchor.UpperRight);
            GUILayout.Space(Mathf.Round(6f * s));
        }
        GUILayout.EndScrollView();
    }
}
