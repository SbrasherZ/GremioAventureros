using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Permanent guild Shop Counter window opened with E at the counter without pausing the simulation.
// Offers guild resource listings and weapons on sale ("Del gremio"), Crown showcase goods, and personal weapon appraisal ("Tasación").
public partial class GuildBootstrap
{
    enum CounterMenuTab { Guild, Resources, Books, Utensils, Appraisal }

    const float ShowcaseMenuWidth = 840f;
    const float ShowcaseMenuHeight = 540f;
    const float ShowcaseTabHeight = 32f;
    const float ShowcasePriceWidth = 96f;
    const float ShowcaseBuyButtonWidth = 96f;
    const float ShowcaseBulkButtonWidth = 58f;
    const float ShowcaseToggleButtonWidth = 96f;
    const float ShowcasePutWeaponsButtonWidth = 220f;
    const int ShowcaseBulkUnits = 10;
    const int ShowcaseListingStepDivisor = 20;

    static readonly string[] CounterTabNames = { "Del gremio", "Recursos", "Libros de trabajo", "Utensilios", "Tasación" };

    bool showShowcaseMenu;
    CounterMenuTab counterMenuTab = CounterMenuTab.Guild;
    Vector2 showcaseScroll;
    string showcaseFeedback;

    public bool ShowcaseMenuShown => showShowcaseMenu;

    bool ShowcaseMenuOpen(Keyboard keyboard)
    {
        if (showShowcaseMenu)
        {
            if (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                CloseShowcaseMenu();
            return true;
        }

        if (!building && !NearGate() && !(AtCounter && HasCounterRequest) && !(BossRole && AtCounterFacing)
            && !AtBossChair && !AtStorage && AtShopCounter && keyboard.eKey.wasPressedThisFrame)
        {
            if (BossRole && ArrivedTradeRequest != null) OpenTradeNote();
            else OpenShowcaseMenu();
            return true;
        }
        return false;
    }

    void OpenShowcaseMenu()
    {
        if (showShowcaseMenu) return;
        showShowcaseMenu = true;
        showcaseScroll = Vector2.zero;
        showcaseFeedback = null;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        confirmingNewGame = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseShowcaseMenu()
    {
        if (!showShowcaseMenu) return;
        showShowcaseMenu = false;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    string ShowcaseCannotBuyReason(Resource r, int units)
    {
        if (guild == null || r == null || units <= 0) return "No disponible";
        if (AdventurerMode && !guild.GuildShopOpen)
            return "Tienda cerrada (sin recepcionista)";
        if (r.Id == ShowcaseTuning.CanteenId && guild.PlayerCanteens() + units > ShowcaseTuning.CanteenCarry)
            return $"Máximo {ShowcaseTuning.CanteenCarry} cantimploras en la mochila";
        if (Ammo.KindOf(r.Id) is AmmoKind kind && guild.PlayerGear.AmmoCount(kind) + units > AmmoTuning.QuiverSize)
            return $"Carcaj lleno (máximo {AmmoTuning.QuiverSize})";
        if (guild.PlayerGear.RoomFor(r.Id) < units)
            return "Sin espacio en la mochila";
        long total = (long)guild.ShowcasePlayerPrice(r) * units;
        int money = AdventurerMode ? (guild.PlayerAdventurer?.Copper ?? 0) : guild.Copper;
        if (money < total)
            return AdventurerMode ? "No te alcanzan las monedas" : "No alcanza la caja del gremio";
        return null;
    }

    string GuildListingCannotBuyReason(Resource r, int units, int stockUnits)
    {
        if (guild == null || r == null || units <= 0) return "No disponible";
        if (!guild.GuildShopOpen)
            return "Tienda cerrada (sin recepcionista)";
        if (stockUnits < units)
            return "No hay suficientes unidades en stock";
        if (guild.PlayerGear.RoomFor(r.Id) < units)
            return "Sin espacio en la mochila";
        long total = (long)guild.ListedResourcePlayerPrice(r.Id) * units;
        int money = guild.PlayerAdventurer?.Copper ?? 0;
        if (money < total)
            return "No te alcanzan las monedas";
        return null;
    }

    string GuildWeaponCannotBuyReason(SaleOffer offer)
    {
        if (guild == null || offer?.Weapon == null) return "No disponible";
        if (!guild.GuildShopOpen)
            return "Tienda cerrada (sin recepcionista)";
        if (guild.PlayerGear.FreeCells <= 0)
            return "Sin espacio en la mochila";
        int price = guild.GuildWeaponPlayerPrice(offer);
        int money = guild.PlayerAdventurer?.Copper ?? 0;
        if (money < price)
            return "No te alcanzan las monedas";
        return null;
    }

    string PlayerAppraiseCannotReason(Weapon w)
    {
        if (guild == null || w == null) return "No disponible";
        if (AdventurerMode && !guild.GuildShopOpen)
            return "Tienda cerrada (sin recepcionista)";
        int cost = guild.AppraisalCostOf(w);
        int money = AdventurerMode ? (guild.PlayerAdventurer?.Copper ?? 0) : guild.Copper;
        if (money < cost)
            return AdventurerMode ? "No te alcanzan las monedas" : "No alcanza la caja del gremio";
        return null;
    }

    void BuyShowcaseItem(Resource r, int units)
    {
        if (guild == null || r == null || units <= 0) return;
        if (!guild.BuyFromShowcase(r, units)) return;
        int paid = guild.ShowcasePlayerPrice(r) * units;
        string itemLabel = units == 1 ? r.Unit : $"{units} {r.Units}";
        showcaseFeedback = $"Compraste {itemLabel} por {Currency.Format(paid)}.";
        Log(showcaseFeedback, LogTab.Sales);
        Save();
    }

    void BuyGuildListedItem(Resource r, int units)
    {
        if (guild == null || r == null || units <= 0) return;
        int unitPrice = guild.ListedResourcePlayerPrice(r.Id);
        if (!guild.BuyListedResource(r, units)) return;
        int paid = unitPrice * units;
        string itemLabel = units == 1 ? r.Unit : $"{units} {r.Units}";
        showcaseFeedback = $"Compraste {itemLabel} del gremio por {Currency.Format(paid)}.";
        Log(showcaseFeedback, LogTab.Sales);
        Save();
    }

    void BuyGuildWeaponItem(SaleOffer offer)
    {
        if (guild == null || offer?.Weapon == null) return;
        var w = offer.Weapon;
        int paid = guild.GuildWeaponPlayerPrice(offer);
        if (!guild.BuyGuildWeapon(w)) return;
        showcaseFeedback = $"Compraste {DisplayText.WeaponName(w)} por {Currency.Format(paid)}.";
        Log(showcaseFeedback, LogTab.Sales);
        Save();
    }

    void AppraisePlayerCarriedWeapon(Weapon w)
    {
        if (guild == null || w == null) return;
        if (!guild.AppraisePlayerWeapon(w, rng)) return;
        string approx = w.AppraisedValue != null ? Currency.Format(w.AppraisedValue.Value) : "";
        showcaseFeedback = $"Tasaste {DisplayText.WeaponName(w)} (valor aprox.: ≈{approx}).";
        Log(showcaseFeedback, LogTab.Sales);
        Save();
    }

    void AdjustListingPrice(Resource r, int direction)
    {
        if (guild == null || r == null || !guild.IsListed(r.Id)) return;
        int current = guild.ListingPrice(r.Id);
        int step = Math.Max(1, guild.PriceToday(r) / ShowcaseListingStepDivisor);
        int next = Math.Max(1, current + direction * step);
        if (next == current) return;
        guild.SetListingPrice(r.Id, next);
        Log($"Precio en mostrador de {Capital(r.Units)}: {Currency.Format(next)}", LogTab.Sales);
        Save();
    }

    void DrawShowcaseMenu()
    {
        if (!showShowcaseMenu || guild == null) return;
        EnsureBossMenuStyles();

        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round(ShowcaseMenuWidth * s), Screen.width - 40f);
        float height = Mathf.Min(Mathf.Round(ShowcaseMenuHeight * s), Screen.height - 40f);
        float tabH = Mathf.Round(ShowcaseTabHeight * s);
        float btnH = Mathf.Round(BossButtonHeight * s);
        float closeW = Mathf.Round(BossCloseButtonWidth * s);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        bool switchToWeapons = false;
        GUILayout.BeginArea(area, pauseBoxStyle);
        GUILayout.Label("[ Mostrador de Tienda ]", pauseTitleStyle);
        GUILayout.Space(Mathf.Round(6f * s));

        GUILayout.BeginHorizontal();
        for (int i = 0; i < CounterTabNames.Length; i++)
        {
            var tab = (CounterMenuTab)i;
            GUI.contentColor = tab == counterMenuTab ? UiTheme.AccentColor : Color.white;
            if (UiTheme.FitButton(CounterTabNames[i], UiTheme.Button, tabH))
            {
                counterMenuTab = tab;
                showcaseScroll = Vector2.zero;
                showcaseFeedback = null;
            }
        }
        GUI.contentColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(6f * s));

        string moneyLine;
        if (AdventurerMode)
        {
            moneyLine = $"Tus monedas: {Currency.Format(guild.PlayerAdventurer?.Copper ?? 0)} · huecos libres en mochila: {guild.PlayerGear.FreeCells}/{BossGear.BackpackSize}";
        }
        else if (counterMenuTab == CounterMenuTab.Guild || counterMenuTab == CounterMenuTab.Appraisal)
        {
            moneyLine = $"Caja del gremio: {Currency.Format(guild.Copper)} · armas en venta: {guild.SaleList.Count}/{guild.SaleListCapacity}";
        }
        else
        {
            moneyLine = $"Caja del gremio: {Currency.Format(guild.Copper)} · huecos libres en mochila: {guild.PlayerGear.FreeCells}/{BossGear.BackpackSize} · al costo de la Corona";
        }
        GUILayout.Label(moneyLine, pauseHeadingStyle);

        if (AdventurerMode && !guild.GuildShopOpen)
        {
            GUI.contentColor = UiTheme.WarningColor;
            GUILayout.Label("La tienda está cerrada: no hay recepcionista atendiendo.", pauseHeadingStyle);
            GUI.contentColor = Color.white;
        }
        if (!string.IsNullOrEmpty(showcaseFeedback))
        {
            GUI.contentColor = UiTheme.AccentColor;
            GUILayout.Label(showcaseFeedback, pauseBodyStyle);
            GUI.contentColor = Color.white;
        }

        GUILayout.Space(Mathf.Round(6f * s));
        switch (counterMenuTab)
        {
            case CounterMenuTab.Guild:
                if (AdventurerMode) DrawCounterGuildAdventurerTab(s);
                else DrawCounterGuildBossTab(s, ref switchToWeapons);
                break;
            case CounterMenuTab.Resources:
                DrawCrownShowcaseTab(ShowcaseTab.Resources, s);
                break;
            case CounterMenuTab.Books:
                DrawCrownShowcaseTab(ShowcaseTab.Books, s);
                break;
            case CounterMenuTab.Utensils:
                DrawCrownShowcaseTab(ShowcaseTab.Utensils, s);
                break;
            case CounterMenuTab.Appraisal:
                DrawCounterAppraisalTab(s);
                break;
        }

        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.BeginHorizontal();
        DrawCloseKeyHint();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton("Cerrar", UiTheme.Button, closeW, btnH))
            CloseShowcaseMenu();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
        UiTheme.Corners(area);

        if (switchToWeapons)
        {
            CloseShowcaseMenu();
            OpenStorageWeaponsTab();
        }
    }

    void DrawCounterGuildBossTab(float s, ref bool switchToWeapons)
    {
        float btnH = Mathf.Round(BossButtonHeight * s);
        float smallW = Mathf.Round(StorageSmallButtonWidth * s);
        float priceW = Mathf.Round(ShowcasePriceWidth * s);
        float toggleW = Mathf.Round(ShowcaseToggleButtonWidth * s);
        float putWeaponsW = Mathf.Round(ShowcasePutWeaponsButtonWidth * s);

        GUILayout.BeginHorizontal();
        if (UiTheme.FitButton("Poner armas a la venta", UiTheme.Button, putWeaponsW, btnH))
            switchToWeapons = true;
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(6f * s));

        showcaseScroll = GUILayout.BeginScrollView(showcaseScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        GUILayout.Label("Recursos del almacén", pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));

        var stockResources = new List<Resource>();
        if (narrative?.Resources != null)
        {
            foreach (var r in narrative.Resources)
            {
                if (Guild.IsGoods(r)) continue;
                int units = guild.Stock.TryGetValue(r.Id, out int n) ? n : 0;
                if (units > 0 || guild.IsListed(r.Id))
                    stockResources.Add(r);
            }
        }

        if (stockResources.Count == 0)
        {
            GUILayout.Label("No hay recursos en el almacén.", pauseBodyStyle);
        }
        else
        {
            foreach (var r in stockResources)
            {
                int units = guild.Stock.TryGetValue(r.Id, out int n) ? n : 0;
                int todayPrice = guild.PriceToday(r);
                bool listed = guild.IsListed(r.Id);

                GUILayout.BeginHorizontal();
                GUILayout.Label($"{Capital(r.Units)} · ×{units} · valor hoy {Currency.Format(todayPrice)}", pauseBodyStyle, GUILayout.ExpandWidth(true));

                if (listed)
                {
                    int price = guild.ListingPrice(r.Id);
                    bool prevEnabled = GUI.enabled;
                    bool canDec = price > 1;
                    GUI.enabled = canDec;
                    if (UiTheme.FitButton("−", canDec ? UiTheme.Button : UiTheme.ButtonOff, smallW, btnH) && canDec)
                        AdjustListingPrice(r, -1);
                    GUI.enabled = prevEnabled;

                    GUILayout.Label(Currency.Format(price), pauseHeadingStyle, GUILayout.Width(priceW));

                    if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
                        AdjustListingPrice(r, 1);

                    if (UiTheme.FitButton("Quitar", UiTheme.Button, toggleW, btnH))
                    {
                        if (guild.UnlistResource(r.Id))
                        {
                            Log($"Retirado del mostrador: {Capital(r.Units)}", LogTab.Sales);
                            Save();
                        }
                    }
                }
                else
                {
                    if (UiTheme.FitButton("En venta", UiTheme.Button, toggleW, btnH))
                    {
                        if (guild.ListResource(r.Id))
                        {
                            Log($"En venta en el mostrador: {Capital(r.Units)} a {Currency.Format(guild.ListingPrice(r.Id))}", LogTab.Sales);
                            Save();
                        }
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }

        GUILayout.Space(Mathf.Round(8f * s));
        GUILayout.Label($"Armas en venta ({guild.SaleList.Count}/{guild.SaleListCapacity})", pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));

        if (guild.SaleList.Count == 0)
        {
            GUILayout.Label("No hay armas a la venta.", pauseBodyStyle);
        }
        else
        {
            var offers = new List<SaleOffer>(guild.SaleList);
            foreach (var offer in offers)
            {
                if (offer?.Weapon == null) continue;
                var w = offer.Weapon;
                int approxValue = w.AppraisedValue ?? guild.SuggestedPrice(w);

                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                GUI.contentColor = WeaponModel.RarityColor[(int)w.Rarity];
                GUILayout.Label(DisplayText.WeaponName(w), pauseHeadingStyle);
                GUI.contentColor = Color.white;
                GUILayout.Label($"{DisplayText.Of(w.Rarity)} · Daño {w.Damage} · Valor aprox.: ≈{Currency.Format(approxValue)}", pauseBodyStyle);
                DrawCompactWeaponMagicLines(w);
                GUILayout.EndVertical();

                bool prevEnabled = GUI.enabled;
                bool canDec = offer.Price > 1;
                GUI.enabled = canDec;
                if (UiTheme.FitButton("−", canDec ? UiTheme.Button : UiTheme.ButtonOff, smallW, btnH) && canDec)
                    AdjustSalePrice(offer, -1);
                GUI.enabled = prevEnabled;

                GUILayout.Label(Currency.Format(offer.Price), pauseHeadingStyle, GUILayout.Width(priceW));

                if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
                    AdjustSalePrice(offer, 1);

                if (UiTheme.FitButton("Quitar", UiTheme.Button, toggleW, btnH))
                {
                    if (guild.TakeOffSale(w))
                    {
                        Log($"Retirado de la venta: {DisplayText.WeaponName(w)}", LogTab.Sales);
                        Save();
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }

        GUILayout.EndScrollView();
    }

    void DrawCounterGuildAdventurerTab(float s)
    {
        float btnH = Mathf.Round(BossButtonHeight * s);
        float priceW = Mathf.Round(ShowcasePriceWidth * s);
        float buyW = Mathf.Round(ShowcaseBuyButtonWidth * s);
        float bulkW = Mathf.Round(ShowcaseBulkButtonWidth * s);

        var listedResources = new List<(Resource r, int units)>();
        if (narrative?.Resources != null)
        {
            foreach (var r in narrative.Resources)
            {
                if (Guild.IsGoods(r) || !guild.IsListed(r.Id)) continue;
                if (guild.Stock.TryGetValue(r.Id, out int units) && units > 0)
                    listedResources.Add((r, units));
            }
        }

        var offers = new List<SaleOffer>();
        foreach (var offer in guild.SaleList)
            if (offer?.Weapon != null && !Weapon.HasHiddenMagic(offer.Weapon))
                offers.Add(offer);

        if (listedResources.Count == 0 && offers.Count == 0)
        {
            GUILayout.Label("El gremio no tiene recursos ni armas a la venta.", pauseBodyStyle);
            GUILayout.FlexibleSpace();
            return;
        }

        showcaseScroll = GUILayout.BeginScrollView(showcaseScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        if (listedResources.Count > 0)
        {
            GUILayout.Label("Recursos del gremio", pauseHeadingStyle);
            GUILayout.Space(Mathf.Round(4f * s));
            foreach (var (r, units) in listedResources)
            {
                int unitPrice = guild.ListedResourcePlayerPrice(r.Id);
                string reason1 = GuildListingCannotBuyReason(r, 1, units);
                bool canBuy1 = reason1 == null;
                string reason10 = GuildListingCannotBuyReason(r, ShowcaseBulkUnits, units);
                bool canBuy10 = reason10 == null;
                string label = !string.IsNullOrEmpty(r.Unit) ? Capital(r.Unit) : ResourceText.Name(guild, r.Id);

                GUILayout.BeginHorizontal();
                GUILayout.Label($"{label} · ×{units}", pauseBodyStyle, GUILayout.ExpandWidth(true));
                GUILayout.Label(Currency.Format(unitPrice), pauseHeadingStyle, GUILayout.Width(priceW));

                bool prevEnabled = GUI.enabled;
                GUI.enabled = canBuy1;
                if (UiTheme.FitButton("Comprar", canBuy1 ? UiTheme.Button : UiTheme.ButtonOff, buyW, btnH) && canBuy1)
                    BuyGuildListedItem(r, 1);
                GUI.enabled = canBuy10;
                if (UiTheme.FitButton($"x{ShowcaseBulkUnits}", canBuy10 ? UiTheme.Button : UiTheme.ButtonOff, bulkW, btnH) && canBuy10)
                    BuyGuildListedItem(r, ShowcaseBulkUnits);
                GUI.enabled = prevEnabled;
                GUILayout.EndHorizontal();

                if (reason1 != null)
                {
                    GUI.contentColor = UiTheme.WarningColor;
                    GUILayout.Label(reason1, UiTheme.WindowSmall);
                    GUI.contentColor = Color.white;
                }
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }

        if (offers.Count > 0)
        {
            if (listedResources.Count > 0) GUILayout.Space(Mathf.Round(8f * s));
            GUILayout.Label("Armas en venta", pauseHeadingStyle);
            GUILayout.Space(Mathf.Round(4f * s));
            foreach (var offer in offers)
            {
                var w = offer.Weapon;
                int effectivePrice = guild.GuildWeaponPlayerPrice(offer);
                int approxValue = w.AppraisedValue ?? guild.SuggestedPrice(w);
                string reason = GuildWeaponCannotBuyReason(offer);
                bool canBuy = reason == null;

                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                GUI.contentColor = WeaponModel.RarityColor[(int)w.Rarity];
                GUILayout.Label(DisplayText.WeaponName(w), pauseHeadingStyle);
                GUI.contentColor = Color.white;
                GUILayout.Label($"{DisplayText.Of(w.Rarity)} · Daño {w.Damage} · Valor aprox.: ≈{Currency.Format(approxValue)}", pauseBodyStyle);
                DrawCompactWeaponMagicLines(w);
                GUILayout.EndVertical();

                GUILayout.Label(Currency.Format(effectivePrice), pauseHeadingStyle, GUILayout.Width(priceW));

                bool prevEnabled = GUI.enabled;
                GUI.enabled = canBuy;
                if (UiTheme.FitButton("Comprar", canBuy ? UiTheme.Button : UiTheme.ButtonOff, buyW, btnH) && canBuy)
                    BuyGuildWeaponItem(offer);
                GUI.enabled = prevEnabled;
                GUILayout.EndHorizontal();

                if (reason != null)
                {
                    GUI.contentColor = UiTheme.WarningColor;
                    GUILayout.Label(reason, UiTheme.WindowSmall);
                    GUI.contentColor = Color.white;
                }
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }

        GUILayout.EndScrollView();
    }

    void DrawCrownShowcaseTab(ShowcaseTab tab, float s)
    {
        float btnH = Mathf.Round(BossButtonHeight * s);
        float priceW = Mathf.Round(ShowcasePriceWidth * s);
        float buyW = Mathf.Round(ShowcaseBuyButtonWidth * s);
        float bulkW = Mathf.Round(ShowcaseBulkButtonWidth * s);

        var items = guild.ShowcaseItems(tab);
        if (items.Count == 0)
        {
            GUILayout.Label("No hay artículos disponibles en esta pestaña.", pauseBodyStyle);
            GUILayout.FlexibleSpace();
            return;
        }

        showcaseScroll = GUILayout.BeginScrollView(showcaseScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        bool showBulk = tab == ShowcaseTab.Resources;
        bool ammoBlock = false;
        for (int i = 0; i < items.Count; i++)
        {
            var r = items[i];
            // Arrows and bolts go by the sheaf; the last one is cut to what still fits in the quiver.
            int sheaf = 1;
            int? quiver = null;
            if (Ammo.KindOf(r.Id) is AmmoKind ammoKind)
            {
                quiver = guild.PlayerGear.AmmoCount(ammoKind);
                sheaf = Mathf.Clamp(AmmoTuning.QuiverSize - quiver.Value, 1, AmmoTuning.BundleSize);
                if (!ammoBlock) UiTheme.Block($"Munición, en haces de {AmmoTuning.BundleSize}", pauseBodyStyle, UiTheme.AccentColor);
                ammoBlock = true;
            }
            int unitPrice = guild.ShowcasePlayerPrice(r) * sheaf;
            string reason1 = ShowcaseCannotBuyReason(r, sheaf);
            bool canBuy1 = reason1 == null;
            string reason10 = showBulk ? ShowcaseCannotBuyReason(r, ShowcaseBulkUnits) : null;
            bool canBuy10 = showBulk && reason10 == null;
            string label = !string.IsNullOrEmpty(r.Unit) ? Capital(r.Unit) : ResourceText.Name(guild, r.Id);
            if (r.Id == ShowcaseTuning.CanteenId)
                label += $" ({guild.PlayerCanteens()}/{ShowcaseTuning.CanteenCarry})";
            if (quiver.HasValue)
                label = $"{Capital(r.Units)} ({quiver.Value}/{AmmoTuning.QuiverSize})";

            GUILayout.BeginHorizontal();
            if (quiver.HasValue && GearIcons.OfResource(r.Id) is Texture2D ammoIcon)
                GUILayout.Label(ammoIcon, GUILayout.Width(btnH), GUILayout.Height(btnH));
            GUILayout.Label(label, pauseBodyStyle, GUILayout.ExpandWidth(true));
            GUILayout.Label(Currency.Format(unitPrice), pauseHeadingStyle, GUILayout.Width(priceW));

            bool prevEnabled = GUI.enabled;
            GUI.enabled = canBuy1;
            if (UiTheme.FitButton(quiver.HasValue ? $"Comprar {sheaf}" : "Comprar", canBuy1 ? UiTheme.Button : UiTheme.ButtonOff, buyW, btnH) && canBuy1)
                BuyShowcaseItem(r, sheaf);
            if (showBulk)
            {
                GUI.enabled = canBuy10;
                if (UiTheme.FitButton($"x{ShowcaseBulkUnits}", canBuy10 ? UiTheme.Button : UiTheme.ButtonOff, bulkW, btnH) && canBuy10)
                    BuyShowcaseItem(r, ShowcaseBulkUnits);
            }
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();

            if (reason1 != null)
            {
                GUI.contentColor = UiTheme.WarningColor;
                GUILayout.Label(reason1, UiTheme.WindowSmall);
                GUI.contentColor = Color.white;
            }
            GUILayout.Space(Mathf.Round(4f * s));
        }
        GUILayout.EndScrollView();
    }

    void DrawCounterAppraisalTab(float s)
    {
        float btnH = Mathf.Round(BossButtonHeight * s);
        float priceW = Mathf.Round(ShowcasePriceWidth * s);
        float buyW = Mathf.Round(ShowcaseBuyButtonWidth * s);

        var weapons = new List<(Weapon weapon, string where)>();
        var gear = guild.PlayerGear;
        if (gear.MainHand?.Kind == GearKind.Weapon && Weapon.HasHiddenMagic(gear.MainHand.Weapon))
            weapons.Add((gear.MainHand.Weapon, "Mano principal"));
        if (gear.OffHand?.Kind == GearKind.Weapon && Weapon.HasHiddenMagic(gear.OffHand.Weapon))
            weapons.Add((gear.OffHand.Weapon, "Mano secundaria"));
        for (int i = 0; i < gear.Backpack.Length; i++)
        {
            var item = gear.Backpack[i];
            if (item?.Kind == GearKind.Weapon && Weapon.HasHiddenMagic(item.Weapon))
                weapons.Add((item.Weapon, "Mochila"));
        }

        if (weapons.Count == 0)
        {
            GUILayout.Label("No tenés armas para tasar", pauseBodyStyle);
            GUILayout.FlexibleSpace();
            return;
        }

        showcaseScroll = GUILayout.BeginScrollView(showcaseScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        foreach (var (w, where) in weapons)
        {
            int cost = guild.AppraisalCostOf(w);
            string reason = PlayerAppraiseCannotReason(w);
            bool canAppraise = reason == null;

            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUI.contentColor = WeaponModel.RarityColor[(int)w.Rarity];
            GUILayout.Label(DisplayText.WeaponName(w), pauseHeadingStyle);
            GUI.contentColor = Color.white;
            GUILayout.Label($"{DisplayText.Of(w.Rarity)} · Daño {w.Damage} · {where}", pauseBodyStyle);
            GUILayout.Label(GearText.HiddenMagicText, UiTheme.WindowSmall);
            GUILayout.EndVertical();

            GUILayout.Label(Currency.Format(cost), pauseHeadingStyle, GUILayout.Width(priceW));

            bool prevEnabled = GUI.enabled;
            GUI.enabled = canAppraise;
            if (UiTheme.FitButton("Tasar", canAppraise ? UiTheme.Button : UiTheme.ButtonOff, buyW, btnH) && canAppraise)
                AppraisePlayerCarriedWeapon(w);
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();

            if (reason != null)
            {
                GUI.contentColor = UiTheme.WarningColor;
                GUILayout.Label(reason, UiTheme.WindowSmall);
                GUI.contentColor = Color.white;
            }
            GUILayout.Space(Mathf.Round(4f * s));
        }
        GUILayout.EndScrollView();
    }

    static void DrawCompactWeaponMagicLines(Weapon w)
    {
        var lines = GearText.WeaponMagicLines(w);
        for (int i = 0; i < lines.Count; i++)
        {
            GUI.contentColor = GearText.PassiveColor(lines[i].tier);
            GUILayout.Label(lines[i].text, UiTheme.WindowSmall);
        }
        GUI.contentColor = Color.white;
    }
}
