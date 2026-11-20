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
    const float StorageUseButtonWidth = 104f;
    const double SalePriceStepShare = 0.1;

    enum StorageTab { Weapons, Resources }

    static readonly string[] StorageTabNames = { "Armas", "Recursos" };

    bool showStorageMenu;
    StorageTab storageTab = StorageTab.Weapons;
    Vector2 storageWeaponsScroll;
    Vector2 storageResourcesScroll;

    bool StorageMenuOpen(Keyboard keyboard)
    {
        if (showStorageMenu)
        {
            if (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                CloseStorageMenu();
            return true;
        }

        if (!building && !NearGate() && !(AtCounter && (partyClosed || plotAsker != null)) && !AtBossChair
            && (AtDisplay || AtShopCounter) && keyboard.eKey.wasPressedThisFrame)
        {
            if (AtShopCounter) storageTab = StorageTab.Weapons;
            OpenStorageMenu();
            return true;
        }
        return false;
    }

    void OpenStorageMenu()
    {
        if (showStorageMenu) return;
        showStorageMenu = true;
        storageWeaponsScroll = Vector2.zero;
        storageResourcesScroll = Vector2.zero;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        confirmingNewGame = false;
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

        float width = Mathf.Min(StorageMenuWidth, Screen.width - 40f);
        float height = Mathf.Min(StorageMenuHeight, Screen.height - 40f);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUILayout.BeginArea(area, pauseBoxStyle);
        GUILayout.Label("Almacén del gremio", pauseTitleStyle);
        GUILayout.Space(6f);

        GUILayout.BeginHorizontal();
        for (int i = 0; i < StorageTabNames.Length; i++)
        {
            var tab = (StorageTab)i;
            GUI.contentColor = tab == storageTab ? Color.yellow : Color.white;
            if (GUILayout.Button(StorageTabNames[i], GUILayout.Height(BossTabHeight)))
                storageTab = tab;
        }
        GUI.contentColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.Space(8f);

        if (storageTab == StorageTab.Weapons) DrawStorageWeaponsTab();
        else DrawStorageResourcesTab();

        GUILayout.Space(6f);
        GUILayout.BeginHorizontal();
        GUILayout.Label("E o Esc: cerrar", pauseBodyStyle);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Cerrar", GUILayout.Width(BossCloseButtonWidth), GUILayout.Height(BossButtonHeight)))
            CloseStorageMenu();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    void DrawStorageWeaponsTab()
    {
        GUILayout.Label(
            $"Almacén {guild.Storage.Count}/{Guild.WeaponStorageCapacity} · a la venta {guild.SaleList.Count}/{guild.SaleListCapacity} · caja {Currency.Format(guild.Copper)}",
            pauseHeadingStyle);
        string shopLine = guild.SaleListCapacity == 0
            ? "Sin tienda: construí un Mostrador de tienda (B) para vender armas"
            : guild.GuildShopOpen
                ? $"Tienda abierta ({(guild.ShopkeeperHired ? "tendero" : "Jefe en el mostrador")})"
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

        GUILayout.Space(4f);
        GUILayout.BeginHorizontal();
        bool prevEnabled = GUI.enabled;
        GUI.enabled = unappraised > 0;
        string appraiseAllLabel = unappraised > 0
            ? $"Tasar todo ({unappraised} {(unappraised == 1 ? "arma" : "armas")}, {Currency.Format(totalAppraiseCost)})"
            : "Tasar todo (0 armas)";
        if (GUILayout.Button(appraiseAllLabel, GUILayout.Height(BossButtonHeight)))
            AppraiseAllInStorage();
        GUI.enabled = prevEnabled;
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(6f);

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
                GUILayout.Space(4f);
            }
        }

        if (guild.Storage.Count > 0)
        {
            if (guild.SaleList.Count > 0) GUILayout.Space(6f);
            GUILayout.Label("En almacén", pauseHeadingStyle);
            foreach (var w in guild.Storage.ToList())
            {
                if (w == null) continue;
                DrawStoredWeaponRow(w);
                GUILayout.Space(4f);
            }
        }

        GUILayout.EndScrollView();
    }

    void DrawSaleWeaponRow(SaleOffer offer)
    {
        var w = offer.Weapon;
        GUILayout.BeginHorizontal();
        DrawWeaponRowInfo(w);

        bool prevEnabled = GUI.enabled;
        GUI.enabled = offer.Price > 1;
        if (GUILayout.Button("−", GUILayout.Width(StorageSmallButtonWidth), GUILayout.Height(BossButtonHeight)))
            AdjustSalePrice(offer, -1);
        GUI.enabled = prevEnabled;

        GUILayout.Label(Currency.Format(offer.Price), pauseBodyStyle, GUILayout.Width(StoragePriceWidth));

        if (GUILayout.Button("+", GUILayout.Width(StorageSmallButtonWidth), GUILayout.Height(BossButtonHeight)))
            AdjustSalePrice(offer, 1);

        if (GUILayout.Button("Quitar", GUILayout.Width(StorageTakeOffButtonWidth), GUILayout.Height(BossButtonHeight)))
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
        GUILayout.BeginHorizontal();
        DrawWeaponRowInfo(w);

        bool prevEnabled = GUI.enabled;
        if (w.AppraisedValue == null)
        {
            int cost = guild.AppraisalCostOf(w);
            GUI.enabled = guild.Copper >= cost;
            if (GUILayout.Button($"Tasar ({Currency.Format(cost)})", GUILayout.Width(StorageActionButtonWidth), GUILayout.Height(BossButtonHeight)))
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
            if (GUILayout.Button($"Corona: {Currency.Format(crownOffer)}", GUILayout.Width(StorageActionButtonWidth), GUILayout.Height(BossButtonHeight)))
            {
                int paid = guild.Sell(w);
                if (paid > 0)
                {
                    Log($"La Corona pagó {Currency.Format(paid)} por {DisplayText.WeaponName(w)}", LogTab.Sales);
                    Save();
                }
            }
        }

        if (guild.SaleListCapacity > 0)
        {
            GUI.enabled = guild.SaleList.Count < guild.SaleListCapacity;
            if (GUILayout.Button("A la venta", GUILayout.Width(StorageActionButtonWidth), GUILayout.Height(BossButtonHeight)))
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

        GUILayout.EndHorizontal();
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
        GUILayout.Label($"{DisplayText.Of(w.Rarity)} · Daño {w.Damage} · {appraised}", pauseBodyStyle);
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

    int CrownWeaponOffer(Weapon w)
    {
        double share = w.AppraisedValue != null ? Guild.CrownAppraisedShare : Guild.CrownUnappraisedShare;
        return (int)Math.Round(w.Value * guild.PriceIndex * share);
    }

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

    void DrawStorageResourcesTab()
    {
        GUILayout.Label($"Recursos {guild.StockUnits}/{Guild.StockCapacity} · valen ≈{Currency.Format(guild.StockValue)} hoy", pauseHeadingStyle);
        GUILayout.Space(6f);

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
                int inShop = guild.Shop.TryGetValue(r.Id, out int s) ? s : 0;
                int price = guild.PriceToday(r);
                ResourceUse use = guild.UseOf(r.Id);

                GUILayout.BeginHorizontal();
                string shopSuffix = inShop > 0 ? $" (+{inShop} en vitrina)" : "";
                GUILayout.Label($"{Capital(r.Units)} · ×{units}{shopSuffix} · {Currency.Format(price)} c/u", pauseBodyStyle, GUILayout.ExpandWidth(true));
                if (GUILayout.Button(UseNames[(int)use], GUILayout.Width(StorageUseButtonWidth), GUILayout.Height(BossButtonHeight)))
                {
                    var next = (ResourceUse)(((int)use + 1) % UseNames.Length);
                    guild.SetUse(r.Id, next);
                    Log($"{Capital(r.Units)}: {UseNames[(int)next]}", LogTab.Sales);
                    Save();
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(4f);
            }
            GUILayout.EndScrollView();
        }

        if (guild.SaleValue > 0)
        {
            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"Vender a la Corona ({Currency.Format(guild.SaleValue)})", GUILayout.Height(BossButtonHeight)))
                SellResourcesToCrown();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
        else if (guild.StockUnits > 0)
        {
            GUILayout.Space(4f);
            GUILayout.Label("El stock actual está reservado para las vitrinas.", pauseBodyStyle);
        }
    }
}
