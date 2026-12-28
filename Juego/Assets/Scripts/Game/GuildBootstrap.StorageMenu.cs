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

    static string StorageTabLabel(StorageTab tab) => tab switch
    {
        StorageTab.Weapons => Loc.T("Armas", "Weapons"),
        StorageTab.Resources => Loc.T("Recursos", "Resources"),
        StorageTab.Smelting => Loc.T("Fundición", "Smelting"),
        StorageTab.Ammo => Loc.T("Munición", "Ammo"),
        StorageTab.Armour => Loc.T("Armaduras", "Armour"),
        StorageTab.Alchemy => Loc.T("Alquimia", "Alchemy"),
        _ => "",
    };

    bool showStorageMenu;
    bool storageAlchemyOnly;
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
                if (canOpenBossStorage) storageTab = FetchingForCustomer ? (PendingWish.ForWeapon ? StorageTab.Weapons : StorageTab.Armour) : NearStorageTab();
                OpenStorageMenu();
                return true;
            }
        }
        return false;
    }

    void OpenStorageAlchemyTab()
    {
        storageAlchemyOnly = true;
        storageTab = StorageTab.Alchemy;
        OpenStorageMenu();
    }

    void OpenStorageWeaponsTab()
    {
        storageAlchemyOnly = false;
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
        storageAlchemyOnly = false;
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
            GUILayout.Label(Loc.T("[ Taller ]", "[ Workshop ]"), pauseTitleStyle);
            GUILayout.Space(Mathf.Round(6f * s));
            GUILayout.BeginHorizontal();
            foreach (var tab in new[] { StorageTab.Smelting, StorageTab.Armour, StorageTab.Alchemy })
                if (CraftChoice(StorageTabLabel(tab), tab == storageTab, tabH)) storageTab = tab;
            GUILayout.EndHorizontal();
            GUILayout.Space(Mathf.Round(8f * s));
            if (storageTab == StorageTab.Armour) DrawStorageArmourTab();
            else if (storageTab == StorageTab.Alchemy) DrawStorageAlchemyTab();
            else DrawStorageSmeltingTab();
        }
        else if (storageAlchemyOnly)
        {
            GUILayout.Label(Loc.T("[ Mesa de Alquimia ]", "[ Alchemy Table ]"), pauseTitleStyle);
            GUILayout.Space(Mathf.Round(8f * s));
            DrawStorageAlchemyTab();
        }
        else
        {
            if (storageTab != StorageTab.Weapons && storageTab != StorageTab.Resources && storageTab != StorageTab.Armour)
                storageTab = StorageTab.Weapons;
            GUILayout.Label(Loc.IsEnglish ? $"[ Storage · {guild.Name} ]" : $"[ Almacén · {guild.Name} ]", pauseTitleStyle);
            GUILayout.Space(Mathf.Round(6f * s));

            GUILayout.BeginHorizontal();
            foreach (var tab in new[] { StorageTab.Resources, StorageTab.Weapons, StorageTab.Armour })
            {
                GUI.contentColor = tab == storageTab ? UiTheme.AccentColor : Color.white;
                if (UiTheme.FitButton(StorageTabLabel(tab), UiTheme.Button, tabH))
                    storageTab = tab;
            }
            GUI.contentColor = Color.white;
            GUILayout.EndHorizontal();
            GUILayout.Space(Mathf.Round(8f * s));

            if (storageTab == StorageTab.Weapons) DrawStorageWeaponsTab();
            else if (storageTab == StorageTab.Armour) DrawStoredArmourTab();
            else DrawStorageResourcesTab(area, storageMousePos, ref hoveredResource, ref hoveredResourceUnits);
        }

        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.BeginHorizontal();
        DrawCloseKeyHint();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton(Loc.T("Cerrar", "Close"), UiTheme.Button, closeW, btnH))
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

    void DrawStoredArmourTab()
    {
        float s = UiTheme.Scale;
        storageWeaponsScroll = GUILayout.BeginScrollView(storageWeaponsScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        DrawPiecesForCustomer();
        if (guild.ArmourStorage.Count == 0)
            GUILayout.Label(Loc.IsEnglish ? $"No armour stored (0/{guild.ArmourStorageCapacity})." : $"No hay armaduras guardadas (0/{guild.ArmourStorageCapacity}).", pauseBodyStyle);
        else DrawArmourStorage(s, Mathf.Round(BossButtonHeight * s), Mathf.Round(4f * s));
        GUILayout.EndScrollView();
    }

    void DrawStorageWeaponsTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);

        CoinIcons.LayoutLabel(
            Loc.IsEnglish
                ? $"Storage {guild.Storage.Count}/{guild.WeaponStorageCapacity} · for sale {guild.SaleList.Count} · shop {SlotsLine()} · coffers {Currency.Format(guild.Copper)}"
                : $"Almacén {guild.Storage.Count}/{guild.WeaponStorageCapacity} · a la venta {guild.SaleList.Count} · tienda: {SlotsLine()} · caja {Currency.Format(guild.Copper)}",
            pauseHeadingStyle);
        string shopLine = guild.GuildShopOpen
            ? Loc.IsEnglish
                ? $"Shop open ({(guild.BossAtShop ? "Guildmaster at the counter" : "clerk")})"
                : $"Tienda abierta ({(guild.BossAtShop ? "Jefe en el mostrador" : "recepcionista")})"
            : Loc.T("Tienda cerrada (nadie atiende)", "Shop closed (unattended)");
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
            ? (Loc.IsEnglish
                ? $"Appraise all ({unappraised} {(unappraised == 1 ? "weapon" : "weapons")}, {Currency.Format(totalAppraiseCost)})"
                : $"Tasar todo ({unappraised} {(unappraised == 1 ? "arma" : "armas")}, {Currency.Format(totalAppraiseCost)})")
            : Loc.T("Tasar todo (0 armas)", "Appraise all (0 weapons)");
        if (CoinIcons.LayoutButton(appraiseAllLabel, canAppraiseAll ? UiTheme.Button : UiTheme.ButtonOff, GUILayout.Height(btnH)))
            AppraiseAllInStorage();
        GUI.enabled = prevEnabled;
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(6f * s));

        bool hasBagWeapons = false;
        for (int i = 0; i < guild.PlayerGear.Backpack.Length; i++)
            if (guild.PlayerGear.Backpack[i] is { Kind: GearKind.Weapon, Weapon: not null }) { hasBagWeapons = true; break; }

        if (guild.SaleList.Count == 0 && guild.Storage.Count == 0 && !hasBagWeapons)
        {
            DrawPiecesForCustomer();
            GUILayout.Label(Loc.T("No hay armas en el almacén ni en tu mochila.", "No weapons in storage or your bag."), pauseBodyStyle);
            GUILayout.FlexibleSpace();
            return;
        }

        storageWeaponsScroll = GUILayout.BeginScrollView(storageWeaponsScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        DrawPiecesForCustomer();

        if (guild.SaleList.Count > 0)
        {
            GUILayout.Label(Loc.T("A la venta", "For sale"), pauseHeadingStyle);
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
            GUILayout.Label(Loc.T("En almacén", "In storage"), pauseHeadingStyle);
            foreach (var w in guild.Storage.ToList())
            {
                if (w == null) continue;
                DrawStoredWeaponRow(w);
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }

        if (hasBagWeapons)
        {
            if (guild.SaleList.Count > 0 || guild.Storage.Count > 0) GUILayout.Space(Mathf.Round(8f * s));
            GUILayout.Label(Loc.T("En tu mochila (depositar al gremio)", "In your bag (deposit to guild)"), pauseHeadingStyle);
            float toStoreW = Mathf.Round(StorageToBagButtonWidth * s);
            bool hasSpace = guild.Storage.Count < guild.WeaponStorageCapacity;
            for (int i = 0; i < guild.PlayerGear.Backpack.Length; i++)
            {
                var item = guild.PlayerGear.Backpack[i];
                if (item == null || item.Kind != GearKind.Weapon || item.Weapon == null) continue;
                GUILayout.BeginHorizontal();
                DrawWeaponRowInfo(item.Weapon);
                bool prevBtn = GUI.enabled;
                GUI.enabled = hasSpace;
                if (UiTheme.FitButton(Loc.T("Al almacén", "To storage"), hasSpace ? UiTheme.Button : UiTheme.ButtonOff, toStoreW, btnH) && hasSpace)
                {
                    var w = item.Weapon;
                    guild.PlayerGear.Backpack[i] = null;
                    guild.Storage.Add(w);
                    Log(Loc.IsEnglish ? $"Stored in guild: {DisplayText.WeaponName(w)}" : $"Depositado en el almacén: {DisplayText.WeaponName(w)}", LogTab.Sales);
                    Save();
                    hasSpace = guild.Storage.Count < guild.WeaponStorageCapacity;
                }
                GUI.enabled = prevBtn;
                GUILayout.EndHorizontal();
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

        CoinIcons.LayoutLabel(Currency.Format(offer.Price), pauseBodyStyle, GUILayout.Width(priceW));

        if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
            AdjustSalePrice(offer, 1);

        if (UiTheme.FitButton(Loc.T("Quitar", "Remove"), UiTheme.Button, takeOffW, btnH))
        {
            if (guild.TakeOffSale(w))
            {
                Log(Loc.IsEnglish ? $"Removed from sale: {DisplayText.WeaponName(w)}" : $"Retirado de la venta: {DisplayText.WeaponName(w)}", LogTab.Sales);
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
            if (UiTheme.FitButton(Loc.IsEnglish ? $"Appraise ({Currency.Format(cost)})" : $"Tasar ({Currency.Format(cost)})", canAppraise ? UiTheme.Button : UiTheme.ButtonOff, actionW, btnH))
            {
                if (guild.Appraise(w, rng))
                {
                    Log(Loc.IsEnglish ? $"Appraised: {DisplayText.WeaponName(w)} ≈{Currency.Format(w.AppraisedValue.Value)}" : $"Tasado: {DisplayText.WeaponName(w)} ≈{Currency.Format(w.AppraisedValue.Value)}", LogTab.Sales);
                    Save();
                }
                else
                {
                    Log(Loc.IsEnglish ? $"Not enough coin to appraise ({Currency.Format(cost)})" : $"Falta dinero para tasar ({Currency.Format(cost)})", LogTab.Sales);
                }
            }
            GUI.enabled = prevEnabled;
        }

        if (Guild.CrownBuys(w))
        {
            int crownOffer = CrownWeaponOffer(w);
            if (UiTheme.FitButton(Loc.IsEnglish ? $"Crown: {Currency.Format(crownOffer)}" : $"Corona: {Currency.Format(crownOffer)}", UiTheme.Button, actionW, btnH))
            {
                int paid = guild.Sell(w);
                if (paid > 0)
                {
                    Log(Loc.IsEnglish ? $"The Crown paid {Currency.Format(paid)} for {DisplayText.WeaponName(w)}" : $"La Corona pagó {Currency.Format(paid)} por {DisplayText.WeaponName(w)}", LogTab.Sales);
                    Save();
                }
            }
        }

        bool needsAppraisal = Weapon.HasHiddenMagic(w);
        {
            bool canPutOnSale = !needsAppraisal && guild.ShopSlotsFree > 0;
            GUI.enabled = canPutOnSale;
            if (UiTheme.FitButton(Loc.T("A la venta", "Put on sale"), canPutOnSale ? UiTheme.Button : UiTheme.ButtonOff, actionW, btnH) && canPutOnSale)
            {
                int price = guild.SuggestedPrice(w);
                if (guild.PutOnSale(w, price))
                {
                    Log(Loc.IsEnglish ? $"On sale: {DisplayText.WeaponName(w)} for {Currency.Format(price)}" : $"En venta: {DisplayText.WeaponName(w)} por {Currency.Format(price)}", LogTab.Sales);
                    Save();
                }
            }
            GUI.enabled = prevEnabled;
        }

        if (guild.PlayerGear.FreeCells > 0)
        {
            float toBagW = Mathf.Round(StorageToBagButtonWidth * s);
            if (UiTheme.FitButton(Loc.T("A la mochila", "To bag"), UiTheme.Button, toBagW, btnH))
            {
                if (guild.Storage.Remove(w))
                {
                    if (guild.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(w)))
                    {
                        Log(Loc.IsEnglish ? $"Moved to bag: {DisplayText.WeaponName(w)}" : $"A la mochila: {DisplayText.WeaponName(w)}", LogTab.Sales);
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
            GUILayout.Label(Loc.T("Tasala primero", "Appraise first"), UiTheme.WindowSmall);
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
            ? (Loc.IsEnglish ? $"Appraised ≈{Currency.Format(w.AppraisedValue.Value)}" : $"Tasado ≈{Currency.Format(w.AppraisedValue.Value)}")
            : Loc.T("Sin tasar", "Unappraised");
        GUILayout.Label(
            Loc.IsEnglish
                ? $"{DisplayText.Of(w.Rarity)} · {DisplayText.MetalOf(w.Rarity)} · Damage {w.Damage} · {appraised}"
                : $"{DisplayText.Of(w.Rarity)} · {DisplayText.MetalOf(w.Rarity)} · Daño {w.Damage} · {appraised}",
            pauseBodyStyle);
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
                Log(Loc.IsEnglish ? $"Appraised: {DisplayText.WeaponName(w)} ≈{Currency.Format(w.AppraisedValue.Value)}" : $"Tasado: {DisplayText.WeaponName(w)} ≈{Currency.Format(w.AppraisedValue.Value)}", LogTab.Sales);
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
            Log(Loc.IsEnglish ? $"Not enough coin to appraise ({Currency.Format(guild.AppraisalCostOf(firstUnpaid))})" : $"Falta dinero para tasar ({Currency.Format(guild.AppraisalCostOf(firstUnpaid))})", LogTab.Sales);
    }

    int CrownWeaponOffer(Weapon w) => guild.CrownOffer(w);

    void AdjustSalePrice(SaleOffer offer, int direction)
    {
        if (offer?.Weapon == null) return;
        int step = Math.Max(1, (int)Math.Round(offer.Price * SalePriceStepShare));
        int next = Math.Max(1, offer.Price + direction * step);
        if (next == offer.Price) return;
        offer.Price = next;
        Log(Loc.IsEnglish ? $"Price for {DisplayText.WeaponName(offer.Weapon)}: {Currency.Format(offer.Price)}" : $"Precio de {DisplayText.WeaponName(offer.Weapon)}: {Currency.Format(offer.Price)}", LogTab.Sales);
        Save();
    }

    void DrawStorageResourcesTab(Rect area, Vector2 storageMousePos, ref Resource hoveredResource, ref int hoveredResourceUnits)
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float useW = Mathf.Round(StorageUseButtonWidth * s);
        float toBagW = Mathf.Round(StorageResourceToBagButtonWidth * s);

        CoinIcons.LayoutLabel(
            Loc.IsEnglish
                ? $"Resources {guild.StockUnits}/{guild.StockCapacity} · worth ≈{Currency.Format(guild.StockValue)} today"
                : $"Recursos {guild.StockUnits}/{guild.StockCapacity} · valen ≈{Currency.Format(guild.StockValue)} hoy",
            pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(6f * s));

        var rows = ResourceRows();
        bool hasBagResources = false;
        for (int i = 0; i < guild.PlayerGear.Backpack.Length; i++)
            if (guild.PlayerGear.Backpack[i] is { Kind: GearKind.Resource, Count: > 0 } bItem && !bItem.HasPartialTorchFuel)
            { hasBagResources = true; break; }

        if (rows.Count == 0 && !hasBagResources)
        {
            GUILayout.Label(Loc.T("No hay recursos en el almacén ni en tu mochila.", "No resources in storage or your bag."), pauseBodyStyle);
            GUILayout.FlexibleSpace();
        }
        else
        {
            storageResourcesScroll = GUILayout.BeginScrollView(storageResourcesScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (rows.Count > 0)
            {
                GUILayout.Label(Loc.T("En el almacén del gremio", "In guild storage"), pauseHeadingStyle);
                foreach (var r in rows)
                {
                    int units = guild.Stock.TryGetValue(r.Id, out int n) ? n : 0;
                    int price = guild.PriceToday(r);
                    ResourceUse use = guild.UseOf(r.Id);
                    string rName = ResourceText.Name(guild, r.Id, plural: true);
                    string statusTag = use == ResourceUse.Shop
                        ? Loc.T(" · En venta (mostrador)", " · For sale (counter)")
                        : use == ResourceUse.Crown
                            ? Loc.T(" · Para Corona", " · For Crown")
                            : Loc.T(" · Guardado", " · Kept");

                    GUILayout.BeginHorizontal();
                    CoinIcons.LayoutLabel(
                        Loc.IsEnglish
                            ? $"{Capital(rName)} · ×{units} · {Currency.Format(price)} ea.{statusTag}"
                            : $"{Capital(r.Units)} · ×{units} · {Currency.Format(price)} c/u{statusTag}",
                        pauseBodyStyle, GUILayout.ExpandWidth(true));

                    int room = guild.PlayerGear.RoomFor(r.Id);
                    int move = Math.Min(Math.Min(units, StorageToBagUnits), room);
                    bool prevEnabled = GUI.enabled;
                    GUI.enabled = move > 0;
                    if (UiTheme.FitButton(Loc.T("A la mochila", "To bag"), move > 0 ? UiTheme.Button : UiTheme.ButtonOff, toBagW, btnH))
                    {
                        if (guild.TakeStock(r.Id, move))
                        {
                            int added = guild.PlayerGear.AddResource(r.Id, move, r.Rarity);
                            if (added < move) guild.AddStock(r.Id, move - added);
                            if (added > 0)
                            {
                                Log(Loc.IsEnglish ? $"To bag: {Capital(rName)} ×{added}" : $"A la mochila: {Capital(r.Units)} ×{added}", LogTab.Sales);
                                Save();
                            }
                        }
                    }
                    bool canToggleUse = use != ResourceUse.Shop;
                    GUI.enabled = canToggleUse;
                    if (UiTheme.FitButton(ResourceUseLabel(use), canToggleUse ? UiTheme.Button : UiTheme.ButtonOff, useW, btnH) && canToggleUse)
                    {
                        var next = use == ResourceUse.Crown ? ResourceUse.NotBought : ResourceUse.Crown;
                        guild.SetUse(r.Id, next);
                        Log($"{Capital(rName)}: {ResourceUseLabel(next)}", LogTab.Sales);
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
            }

            if (hasBagResources)
            {
                if (rows.Count > 0) GUILayout.Space(Mathf.Round(8f * s));
                GUILayout.Label(Loc.T("En tu mochila (depositar al gremio)", "In your bag (deposit to guild)"), pauseHeadingStyle);
                int stockRoom = Math.Max(0, guild.StockCapacity - guild.StockUnits);
                for (int i = 0; i < guild.PlayerGear.Backpack.Length; i++)
                {
                    var item = guild.PlayerGear.Backpack[i];
                    if (item == null || item.Kind != GearKind.Resource || item.Count <= 0 || item.HasPartialTorchFuel) continue;
                    string rName = ResourceText.Name(guild, item.ResourceId, plural: item.Count != 1);
                    if (string.IsNullOrEmpty(rName)) rName = item.ResourceId;
                    int move = Math.Min(Math.Min(item.Count, StorageToBagUnits), stockRoom);

                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"{Capital(rName)} · ×{item.Count}", pauseBodyStyle, GUILayout.ExpandWidth(true));
                    bool prevEnabled = GUI.enabled;
                    GUI.enabled = move > 0;
                    if (UiTheme.FitButton(Loc.T("Al almacén", "To storage"), move > 0 ? UiTheme.Button : UiTheme.ButtonOff, toBagW, btnH) && move > 0)
                    {
                        if (guild.PlayerGear.RemoveResource(i, move))
                        {
                            guild.AddStock(item.ResourceId, move);
                            Log(Loc.IsEnglish ? $"Stored in guild: {Capital(rName)} ×{move}" : $"Depositado en el almacén: {Capital(rName)} ×{move}", LogTab.Sales);
                            Save();
                            stockRoom = Math.Max(0, guild.StockCapacity - guild.StockUnits);
                        }
                    }
                    GUI.enabled = prevEnabled;
                    GUILayout.EndHorizontal();
                    GUILayout.Space(Mathf.Round(4f * s));
                }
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
            if (CoinIcons.LayoutButton(Loc.IsEnglish ? $"Sell to the Crown ({Currency.Format(guild.SaleValue)})" : $"Vender a la Corona ({Currency.Format(guild.SaleValue)})", UiTheme.Button, GUILayout.Height(btnH)))
                SellResourcesToCrown();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
        else if (guild.StockUnits > 0)
        {
            GUILayout.Space(Mathf.Round(4f * s));
            GUILayout.Label(Loc.T("El stock actual está a la venta en el Mostrador.", "Current stock is listed at the Shop Counter."), pauseBodyStyle);
        }
    }

    static string SmeltButtonLabel(int ingots) => Loc.IsEnglish
        ? (ingots == 1 ? "Smelt (1 ingot)" : $"Smelt ({ingots} ingots)")
        : (ingots == 1 ? "Fundir (1 lingote)" : $"Fundir ({ingots} lingotes)");

    static string SmeltResultMessage(SmeltOutcome outcome) => Loc.IsEnglish
        ? (outcome.Ingots == 1
            ? $"Smelted {outcome.OreUsed} ore into 1 ingot"
            : $"Smelted {outcome.OreUsed} ore into {outcome.Ingots} ingots")
        : (outcome.Ingots == 1
            ? $"Fundiste {outcome.OreUsed} minerales en 1 lingote"
            : $"Fundiste {outcome.OreUsed} minerales en {outcome.Ingots} lingotes");

    string SmeltResourceLabel(string resourceId)
    {
        string name = ResourceText.Name(guild, resourceId, plural: true);
        if (!string.IsNullOrEmpty(name)) return Capital(name);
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
        UiTheme.Figure(Loc.T("En el almacén", "In storage"), wood.ToString(), SmeltResourceLabel(Guild.WoodId).ToLowerInvariant(), pauseBodyStyle, wood > 0 ? UiTheme.Tone.Plain : UiTheme.Tone.Risk, Mathf.Round(FletchFigureWidth * s));
        UiTheme.Figure(Loc.T("Gastas", "Cost"), planks.ToString(), Loc.IsEnglish ? (planks == 1 ? "plank" : "planks") : (planks == 1 ? "tablón" : "tablones"), pauseBodyStyle, can ? UiTheme.Tone.Plain : UiTheme.Tone.Risk, Mathf.Round(FletchFigureWidth * s));
        UiTheme.Figure(Loc.T("Sale", "Output"), made.ToString(), Loc.T("flechas o virotes de madera", "wooden arrows or bolts"), pauseBodyStyle, UiTheme.Tone.Good);
        GUILayout.EndHorizontal();

        UiTheme.Block(Loc.T("Cuántos tablones", "How many planks"), pauseBodyStyle);
        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton("−", UiTheme.Button, small, btnH)) fletchPlanks = Mathf.Max(1, planks - 1);
        UiTheme.ButtonRowCell(planks.ToString(), pauseBodyStyle, Mathf.Round(44f * s), btnH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, true);
        if (UiTheme.FitButton("+", UiTheme.Button, small, btnH)) fletchPlanks = Mathf.Min(Mathf.Clamp(wood, 1, FletchPlanksMax), planks + 1);
        GUILayout.Space(Mathf.Round(8f * s));
        if (UiTheme.FitButton(Loc.T("Todos", "All"), UiTheme.Button, Mathf.Round(StorageTakeOffButtonWidth * s), btnH)) fletchPlanks = Mathf.Clamp(wood, 1, FletchPlanksMax);
        GUILayout.Space(Mathf.Round(12f * s));
        UiTheme.ButtonRowCell(Loc.IsEnglish ? $"1 plank = {Crafting.CraftArrowsPerWood}" : $"1 tablón = {Crafting.CraftArrowsPerWood}", pauseBodyStyle, 0f, btnH, UiTheme.Tone.Dim);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        UiTheme.Block(Loc.T("Fabricar", "Craft"), pauseBodyStyle);
        foreach (var kind in new[] { AmmoKind.Arrow, AmmoKind.Bolt })
        {
            string id = Ammo.Ids(kind)[0];
            int have = guild.Stock.TryGetValue(id, out int n) ? n : 0;
            GUILayout.BeginHorizontal();
            UiTheme.ButtonRowCell(SmeltResourceLabel(id), pauseBodyStyle, Mathf.Round(FletchNameWidth * s), btnH);
            UiTheme.ButtonRowCell(Loc.IsEnglish ? $"have {have}" : $"hay {have}", pauseBodyStyle, Mathf.Round(FletchCountWidth * s), btnH, UiTheme.Tone.Dim);
            UiTheme.ButtonRowCell($"→ {have + made}", pauseBodyStyle, Mathf.Round(FletchCountWidth * s), btnH, can ? UiTheme.Tone.Good : UiTheme.Tone.Dim, TextAnchor.MiddleLeft, true);
            GUILayout.FlexibleSpace();
            bool prevEnabled = GUI.enabled;
            GUI.enabled = can;
            string craftAmmoBtn = Loc.IsEnglish
                ? $"Craft {made} {(kind == AmmoKind.Arrow ? "arrows" : "bolts")}"
                : $"Fabricar {made} {(kind == AmmoKind.Arrow ? "flechas" : "virotes")}";
            if (UiTheme.FitButton(craftAmmoBtn, can ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(FletchButtonWidth * s), btnH))
            {
                int done = guild.FletchStock(id, planks);
                if (done > 0)
                {
                    fletchFeedback = Loc.IsEnglish
                        ? $"Crafted {done} {SmeltResourceLabel(id).ToLowerInvariant()} using {done / Crafting.CraftArrowsPerWood} {(done == Crafting.CraftArrowsPerWood ? "plank" : "planks")}"
                        : $"Fabricaste {done} {SmeltResourceLabel(id).ToLowerInvariant()} con {done / Crafting.CraftArrowsPerWood} {(done == Crafting.CraftArrowsPerWood ? "tablón" : "tablones")}";
                    Log(fletchFeedback, LogTab.Sales);
                    Save();
                }
            }
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();
            GUILayout.Space(Mathf.Round(4f * s));
        }
        if (!can) UiTheme.Note(Loc.T("Faltan tablones de roble en el almacén.", "Not enough oak planks in storage."), pauseBodyStyle, UiTheme.Tone.Risk, TextAnchor.UpperRight);
        else if (!string.IsNullOrEmpty(fletchFeedback)) UiTheme.Note(fletchFeedback, pauseBodyStyle, UiTheme.Tone.Good, TextAnchor.UpperRight);
        UiTheme.Note(Loc.T("Las de hierro y acero no se fabrican: se compran.", "Iron and steel ammo cannot be crafted — buy them at the counter."), pauseBodyStyle);
        GUILayout.FlexibleSpace();
    }

    void DrawStorageSmeltingTab()
    {
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        float smeltBtnW = Mathf.Round(StorageSmeltButtonWidth * s);

        GUILayout.Label(
            Loc.IsEnglish
                ? $"Smelting · {Crafting.OrePerIngot} ore per ingot (leftover ore is kept)"
                : $"Fundición · {Crafting.OrePerIngot} minerales por lingote (el sobrante se conserva)",
            pauseHeadingStyle);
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
            GUILayout.Label(Loc.T("Almacén del gremio", "Guild storage"), pauseHeadingStyle);
            GUILayout.Space(Mathf.Round(4f * s));
            for (int i = 0; i < Crafting.SmeltableOres.Length; i++)
            {
                string oreId = Crafting.SmeltableOres[i];
                int oreUnits = guild.Stock.TryGetValue(oreId, out int n) ? n : 0;
                var plan = Crafting.Smelt(oreId, oreUnits);
                int ingotUnits = guild.Stock.TryGetValue(plan.IngotId, out int ing) ? ing : 0;

                GUILayout.BeginHorizontal();
                string lackNote = oreUnits > 0 && plan.Ingots == 0
                    ? (Loc.IsEnglish ? $" · need {Crafting.OrePerIngot - oreUnits} more" : $" · faltan {Crafting.OrePerIngot - oreUnits}")
                    : "";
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
        GUILayout.Label(Loc.T("Mochila", "Backpack"), pauseHeadingStyle);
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
                ? Loc.T(" · mochila llena", " · bag full")
                : oreUnits > 0 && oreUnits < Crafting.OrePerIngot
                    ? (Loc.IsEnglish ? $" · need {Crafting.OrePerIngot - oreUnits} more" : $" · faltan {Crafting.OrePerIngot - oreUnits}")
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

    string LocalizedPotionBlocker(CraftRecipe recipe, bool guildStock)
    {
        if (!Loc.IsEnglish) return guild.PotionBrewBlocker(recipe, guildStock);
        if (recipe == null || recipe.Trade != Trade.Apothecary || string.IsNullOrEmpty(recipe.ProductId))
            return "Invalid alchemy recipe.";
        if (guild.PlayerMainJobLevel(MainJob.Alchemist) <= 0)
            return "Requires the Beginner Alchemist Tome.";
        foreach (var (id, need) in recipe.Inputs)
        {
            int have = guildStock
                ? (guild.Stock.TryGetValue(id, out int s) ? s : 0)
                : guild.PlayerGear.CountResource(id);
            if (have < need)
            {
                string name = ResourceText.Name(guild, id, plural: true);
                if (string.IsNullOrEmpty(name)) name = id;
                return $"Missing {name} ({have}/{need}).";
            }
        }
        if (guild.PlayerGear.RoomFor(recipe.ProductId) < 1)
            return "No space in backpack.";
        return null;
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
            ? (Loc.IsEnglish
                ? $"Alchemy · level {level} · each potion grants +{Guild.BrewExperience} XP"
                : $"Alquimia · nivel {level} · cada poción da +{Guild.BrewExperience} exp.")
            : Loc.T("Alquimia · sin aprender", "Alchemy · unlearned"), pauseHeadingStyle, GUILayout.ExpandWidth(true));
        if (BossRole)
        {
            if (CraftChoice(Loc.T("Con tu mochila", "From backpack"), !guildStock, btnH)) alchemyWithGuildStock = false;
            if (CraftChoice(Loc.T("Con el almacén", "From storage"), guildStock, btnH)) alchemyWithGuildStock = true;
        }
        GUILayout.EndHorizontal();

        if (level <= 0)
        {
            GUILayout.Space(Mathf.Round(6f * s));
            UiTheme.Note(Loc.T(
                "Para preparar pociones hace falta el Libro de Alquimista Principiante (tienda del mostrador, Libros de trabajo).",
                "Brewing potions requires the Beginner Alchemist Tome (Shop Counter → Trade manuals)."),
                pauseBodyStyle, UiTheme.Tone.Risk);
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
            string prodUnit = ResourceText.Name(guild, recipe.ProductId, plural: false);
            string prodName = !string.IsNullOrEmpty(prodUnit) ? Capital(prodUnit) : recipe.ProductId;
            int carried = guild.PlayerGear.CountResource(recipe.ProductId);
            int stockCount = BossRole && guild.Stock.TryGetValue(recipe.ProductId, out int st) ? st : 0;
            string haveLine = BossRole
                ? (Loc.IsEnglish ? $"in bag {carried} · storage {stockCount}" : $"en mochila {carried} · almacén {stockCount}")
                : (Loc.IsEnglish ? $"in bag {carried}" : $"en mochila {carried}");

            var parts = new System.Collections.Generic.List<string>();
            for (int i = 0; i < recipe.Inputs.Count; i++)
            {
                var (id, need) = recipe.Inputs[i];
                int have = guildStock
                    ? (guild.Stock.TryGetValue(id, out int gHave) ? gHave : 0)
                    : guild.PlayerGear.CountResource(id);
                string iname = ResourceText.Name(guild, id, plural: true);
                if (string.IsNullOrEmpty(iname)) iname = id;
                parts.Add($"{iname} {have}/{need}");
            }
            string blocker = LocalizedPotionBlocker(recipe, guildStock);

            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.Label($"{prodName} ({haveLine})", pauseHeadingStyle);
            UiTheme.Note(string.Join(" · ", parts), pauseBodyStyle);
            GUILayout.EndVertical();

            bool prevEnabled = GUI.enabled;
            bool canBrew = blocker == null;
            GUI.enabled = canBrew;
            if (UiTheme.FitButton(Loc.T("Preparar", "Brew"), canBrew ? UiTheme.Button : UiTheme.ButtonOff, craftBtnW, btnH) && guild.BrewPotion(recipe, guildStock))
            {
                alchemyFeedback = Loc.IsEnglish
                    ? $"Brewed 1 {prodUnit}."
                    : $"Preparaste 1 {prodUnit}.";
                Log(alchemyFeedback, LogTab.Sales, guild.PlayerAdventurer);
                playerFigure?.Gesture();
                int now = guild.PlayerMainJobLevel(MainJob.Alchemist);
                if (now > level)
                {
                    Log(Loc.IsEnglish
                        ? $"Your {DisplayText.Of(MainJob.Alchemist)} trade rose to level {now}"
                        : $"Tu oficio de {DisplayText.Of(MainJob.Alchemist)} subió a nivel {now}",
                        LogTab.Adventures);
                }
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
