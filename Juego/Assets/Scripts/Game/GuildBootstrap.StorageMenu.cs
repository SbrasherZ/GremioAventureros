using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Guild storage window for weapons and resources, opened with E at the display stand without pausing the simulation.
public partial class GuildBootstrap
{
    const float StorageSmallButtonWidth = 28f;
    const float StorageTakeOffButtonWidth = 72f;
    const int StorageToBagUnits = 10;
    const double SalePriceStepShare = 0.1;

    enum StorageTab { Weapons, Resources, Smelting, Armour, Alchemy }

    static string StorageTabLabel(StorageTab tab) => tab switch
    {
        StorageTab.Weapons => Loc.T("Armas", "Weapons"),
        StorageTab.Resources => Loc.T("Recursos", "Resources"),
        StorageTab.Smelting => Loc.T("Fundición", "Smelting"),
        StorageTab.Armour => Loc.T("Armaduras", "Armour"),
        StorageTab.Alchemy => Loc.T("Alquimia", "Alchemy"),
        _ => "",
    };

    bool showStorageMenu;
    bool storageAlchemyOnly;
    StorageTab storageTab = StorageTab.Weapons;

    bool StorageMenuOpen(Keyboard keyboard)
    {
        if (showStorageMenu)
        {
            if (CraftingMinigameHud.IsOpen) return true; // it reads its own keys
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
        ForgetGoods();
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
        if (!showStorageMenu || CraftingMinigameHud.IsOpen) return;
        var r = HudKit.BeginMenu(GoodsWidth, GoodsHeight, AdventurerMode ? Loc.T("Taller", "Workshop") : storageAlchemyOnly ? Loc.T("Mesa de alquimia", "Alchemy table") : Loc.T("Almacén", "Storeroom"), out bool close);
        var page = new Rect(r.x + P(26f), r.y + P(68f), r.width - P(52f), r.height - P(88f));

        var tabs = AdventurerMode ? new[] { StorageTab.Smelting, StorageTab.Armour, StorageTab.Alchemy } // the rest is the guild's
            : storageAlchemyOnly ? new[] { StorageTab.Alchemy } : new[] { StorageTab.Resources, StorageTab.Weapons, StorageTab.Armour };
        if (Array.IndexOf(tabs, storageTab) < 0) storageTab = tabs[tabs.Length > 1 && !AdventurerMode ? 1 : 0];
        if (tabs.Length > 1)
        {
            var now = tabs[HudKit.Tabs(page.x, r.y + P(24f), Array.ConvertAll(tabs, StorageTabLabel), Array.IndexOf(tabs, storageTab))];
            if (now != storageTab) { storageTab = now; ForgetGoods(); }
        }

        if (AdventurerMode || storageAlchemyOnly)
        {
            if (storageTab == StorageTab.Armour) DrawArmourWork(page);
            else if (storageTab == StorageTab.Alchemy) DrawAlchemy(page);
            else DrawSmelting(page);
        }
        else DrawStoreroom(page, r.y + P(24f));
        HudKit.EndMenu();
        if (close) CloseStorageMenu();
    }

    void DrawStoreroom(Rect page, float top)
    {
        string holds = storageTab switch
        {
            StorageTab.Weapons => Loc.T($"{guild.Storage.Count} de {guild.WeaponStorageCapacity} armas", $"{guild.Storage.Count} of {guild.WeaponStorageCapacity} weapons"),
            StorageTab.Armour => Loc.T($"{guild.ArmourStorage.Count} de {guild.ArmourStorageCapacity} armaduras", $"{guild.ArmourStorage.Count} of {guild.ArmourStorageCapacity} pieces"),
            _ => Loc.T($"{guild.StockUnits} de {guild.StockCapacity} recursos", $"{guild.StockUnits} of {guild.StockCapacity} resources"),
        };
        HudKit.Text(new Rect(page.x, top, page.width - P(110f), P(28f)), holds + "     " + Loc.T($"Caja {Currency.Format(guild.Copper)}", $"Coffers {Currency.Format(guild.Copper)}"), 15f, HudKit.Pale, anchor: TextAnchor.MiddleRight);

        var line = new Rect(page.x + P(5f), page.yMax - P(34f), P(330f), P(34f));
        if (storageTab == StorageTab.Resources)
        {
            if (guild.SaleValue > 0)
            {
                page.yMax -= P(44f);
                if (HudKit.Button(line, Loc.T($"Vender a la Corona · {Currency.Format(guild.SaleValue)}", $"Sell to the Crown · {Currency.Format(guild.SaleValue)}"), HudKit.Look.Gold)) SellResourcesToCrown();
            }
            DrawGoods(page, StoredResources(), Loc.T("No hay recursos en el almacén ni en tu mochila.", "No resources in storage or your bag."));
            return;
        }

        bool weapons = storageTab == StorageTab.Weapons;
        if (ActiveTradeRequest is { Fetching: true } req && req.Offer.Wish is Wish wish && wish.ForWeapon == weapons)
        {
            HudKit.Fit(new Rect(page.x, page.y, page.width, P(24f)), Loc.T($"{wish.Customer.ShownName} busca: {WishShort(wish)}", $"{wish.Customer.ShownName} wants: {WishShort(wish)}"), 16f, HudKit.Gold, big: true);
            page.yMin += P(32f);
        }
        if (weapons)
        {
            int count = 0, cost = 0;
            foreach (var w in guild.Storage)
            {
                if (w == null || w.AppraisedValue != null) continue;
                count++;
                cost += guild.AppraisalCostOf(w);
            }
            if (count > 0)
            {
                page.yMax -= P(44f);
                if (HudKit.Button(line, Loc.T($"Tasar todo ({count}) · {Currency.Format(cost)}", $"Appraise all ({count}) · {Currency.Format(cost)}"))) AppraiseAllInStorage();
            }
            DrawGoods(page, StoredWeapons(), Loc.T("No hay armas en el almacén ni en tu mochila.", "No weapons in storage or your bag."));
            return;
        }
        var goods = new List<Good>();
        ForCustomer(goods, false);
        StoredArmour(goods);
        foreach (var offer in guild.ArmourSaleList.ToList()) ArmourOnSale(goods, offer);
        DrawGoods(page, goods, Loc.T("No hay armaduras guardadas.", "No armour stored."));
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
}
