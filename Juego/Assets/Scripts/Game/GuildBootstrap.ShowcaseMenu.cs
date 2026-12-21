using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Permanent guild Shop Counter window opened with E at the counter without pausing the simulation.
// Offers guild resource listings and weapons on sale ("Del gremio"), Crown showcase goods, and personal weapon appraisal ("Tasación").
public partial class GuildBootstrap
{
    enum CounterMenuTab { Guild, Resources, Books, Utensils, Armour, Appraisal }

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

    static string CounterTabLabel(CounterMenuTab tab) => tab switch
    {
        CounterMenuTab.Guild => Loc.T("Del gremio", "Guild stock"),
        CounterMenuTab.Resources => Loc.T("Recursos", "Resources"),
        CounterMenuTab.Books => Loc.T("Libros de trabajo", "Trade manuals"),
        CounterMenuTab.Utensils => Loc.T("Utensilios", "Supplies"),
        CounterMenuTab.Armour => Loc.T("Armaduras", "Armour"),
        CounterMenuTab.Appraisal => Loc.T("Tasación", "Appraisal"),
        _ => "",
    };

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
            && !AtBossChair && !AtStorage && AtShopCounterFacing && keyboard.eKey.wasPressedThisFrame)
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
        if (guild == null || r == null || units <= 0) return Loc.T("No disponible", "Unavailable");
        if (AdventurerMode && !guild.GuildShopOpen)
            return Loc.T("Tienda cerrada (sin recepcionista)", "Shop closed (no receptionist)");
        if (r.Id == ShowcaseTuning.CanteenId && guild.PlayerCanteens() + units > ShowcaseTuning.CanteenCarry)
            return Loc.IsEnglish ? $"Max {ShowcaseTuning.CanteenCarry} canteens in backpack" : $"Máximo {ShowcaseTuning.CanteenCarry} cantimploras en la mochila";
        if (Ammo.KindOf(r.Id) is AmmoKind kind && guild.PlayerGear.AmmoCount(kind) + units > AmmoTuning.QuiverSize)
            return Loc.IsEnglish ? $"Quiver full (max {AmmoTuning.QuiverSize})" : $"Carcaj lleno (máximo {AmmoTuning.QuiverSize})";
        if (guild.PlayerGear.RoomFor(r.Id) < units)
            return Loc.T("Sin espacio en la mochila", "No space in backpack");
        long total = (long)guild.ShowcasePlayerPrice(r) * units;
        if (guild.PlayerCopper < total)
            return Loc.T("No te alcanzan las monedas", "Not enough coin");
        return null;
    }

    string GuildListingCannotBuyReason(Resource r, int units, int stockUnits)
    {
        if (guild == null || r == null || units <= 0) return Loc.T("No disponible", "Unavailable");
        if (!guild.GuildShopOpen)
            return Loc.T("Tienda cerrada (sin recepcionista)", "Shop closed (no receptionist)");
        if (stockUnits < units)
            return Loc.T("No hay suficientes unidades en stock", "Not enough units in stock");
        if (guild.PlayerGear.RoomFor(r.Id) < units)
            return Loc.T("Sin espacio en la mochila", "No space in backpack");
        long total = (long)guild.ListedResourcePlayerPrice(r.Id) * units;
        int money = guild.PlayerAdventurer?.Copper ?? 0;
        if (money < total)
            return Loc.T("No te alcanzan las monedas", "Not enough coin");
        return null;
    }

    string GuildWeaponCannotBuyReason(SaleOffer offer)
    {
        if (guild == null || offer?.Weapon == null) return Loc.T("No disponible", "Unavailable");
        if (!guild.GuildShopOpen)
            return Loc.T("Tienda cerrada (sin recepcionista)", "Shop closed (no receptionist)");
        if (guild.PlayerGear.FreeCells <= 0)
            return Loc.T("Sin espacio en la mochila", "No space in backpack");
        int price = guild.GuildWeaponPlayerPrice(offer);
        int money = guild.PlayerAdventurer?.Copper ?? 0;
        if (money < price)
            return Loc.T("No te alcanzan las monedas", "Not enough coin");
        return null;
    }

    string PlayerAppraiseCannotReason(Weapon w)
    {
        if (guild == null || w == null) return Loc.T("No disponible", "Unavailable");
        if (AdventurerMode && !guild.GuildShopOpen)
            return Loc.T("Tienda cerrada (sin recepcionista)", "Shop closed (no receptionist)");
        int cost = guild.AppraisalCostOf(w);
        if (guild.PlayerCopper < cost)
            return Loc.T("No te alcanzan las monedas", "Not enough coin");
        return null;
    }

    void BuyShowcaseItem(Resource r, int units)
    {
        if (guild == null || r == null || units <= 0) return;
        if (!guild.BuyFromShowcase(r, units)) return;
        int paid = guild.ShowcasePlayerPrice(r) * units;
        string itemName = ResourceText.Name(guild, r.Id, plural: units != 1);
        string itemLabel = units == 1 ? itemName : $"{units} {itemName}";
        showcaseFeedback = Loc.IsEnglish
            ? $"Bought {itemLabel} for {Currency.Format(paid)}."
            : $"Compraste {itemLabel} por {Currency.Format(paid)}.";
        if (r.Id == ShowcaseTuning.AxeId)
            showcaseFeedback += Loc.T(
                " Llévala en la mochila y toma un encargo de bosque (tecla O o tablón) saliendo por el portón para talar con E.",
                " Keep it in your pack and take a forest errand (key O or board) out through the gate to chop trees with E.");
        else if (r.Id == ShowcaseTuning.RodId)
            showcaseFeedback += Loc.T(
                " Llévala en la mochila con carnada en un encargo de bosque fuera del portón para pescar con E.",
                " Keep it in your pack with bait on a forest errand outside the gate to fish with E.");
        Log(showcaseFeedback, LogTab.Sales);
        Save();
    }

    void BuyGuildListedItem(Resource r, int units)
    {
        if (guild == null || r == null || units <= 0) return;
        int unitPrice = guild.ListedResourcePlayerPrice(r.Id);
        if (!guild.BuyListedResource(r, units)) return;
        int paid = unitPrice * units;
        string itemName = ResourceText.Name(guild, r.Id, plural: units != 1);
        string itemLabel = units == 1 ? itemName : $"{units} {itemName}";
        showcaseFeedback = Loc.IsEnglish
            ? $"Bought {itemLabel} from guild stock for {Currency.Format(paid)}."
            : $"Compraste {itemLabel} del gremio por {Currency.Format(paid)}.";
        Log(showcaseFeedback, LogTab.Sales);
        Save();
    }

    void BuyGuildWeaponItem(SaleOffer offer)
    {
        if (guild == null || offer?.Weapon == null) return;
        var w = offer.Weapon;
        int paid = guild.GuildWeaponPlayerPrice(offer);
        if (!guild.BuyGuildWeapon(w)) return;
        showcaseFeedback = Loc.IsEnglish
            ? $"Bought {DisplayText.WeaponName(w)} for {Currency.Format(paid)}."
            : $"Compraste {DisplayText.WeaponName(w)} por {Currency.Format(paid)}.";
        Log(showcaseFeedback, LogTab.Sales);
        Save();
    }

    void AppraisePlayerCarriedWeapon(Weapon w)
    {
        if (guild == null || w == null) return;
        if (!guild.AppraisePlayerWeapon(w, rng)) return;
        string approx = w.AppraisedValue != null ? Currency.Format(w.AppraisedValue.Value) : "";
        showcaseFeedback = Loc.IsEnglish
            ? $"Appraised {DisplayText.WeaponName(w)} (approx. value: ≈{approx})."
            : $"Tasaste {DisplayText.WeaponName(w)} (valor aprox.: ≈{approx}).";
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
        string rName = ResourceText.Name(guild, r.Id, plural: true);
        Log(Loc.IsEnglish ? $"Counter price for {Capital(rName)}: {Currency.Format(next)}" : $"Precio en mostrador de {Capital(r.Units)}: {Currency.Format(next)}", LogTab.Sales);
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
        GUILayout.Label(Loc.T("[ Mostrador de Tienda ]", "[ Shop Counter ]"), pauseTitleStyle);
        GUILayout.Space(Mathf.Round(6f * s));

        GUILayout.BeginHorizontal();
        for (int i = 0; i < 6; i++)
        {
            var tab = (CounterMenuTab)i;
            GUI.contentColor = tab == counterMenuTab ? UiTheme.AccentColor : Color.white;
            if (UiTheme.FitButton(CounterTabLabel(tab), UiTheme.Button, tabH))
            {
                counterMenuTab = tab;
                showcaseScroll = Vector2.zero;
                showcaseFeedback = null;
            }
        }
        GUI.contentColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(6f * s));

        // The Boss sees whichever purse pays in the open tab: the till for the guild's business, their own for the rest.
        string moneyLine;
        if (!AdventurerMode && counterMenuTab == CounterMenuTab.Guild)
            moneyLine = Loc.IsEnglish
                ? $"Guild coffers: {Currency.Format(guild.Copper)} · weapons for sale: {guild.SaleList.Count}/{guild.SaleListCapacity}"
                : $"Caja del gremio: {Currency.Format(guild.Copper)} · armas en venta: {guild.SaleList.Count}/{guild.SaleListCapacity}";
        else if (!AdventurerMode && counterMenuTab == CounterMenuTab.Armour && !guild.CrownArmourPack)
            moneyLine = Loc.IsEnglish ? $"Guild coffers: {Currency.Format(guild.Copper)}" : $"Caja del gremio: {Currency.Format(guild.Copper)}";
        else
            moneyLine = (Loc.IsEnglish
                ? $"Your coin: {Currency.Format(guild.PlayerCopper)} · free bag slots: {guild.PlayerGear.FreeCells}/{BossGear.BackpackSize}"
                : $"Tus monedas: {Currency.Format(guild.PlayerCopper)} · huecos libres en mochila: {guild.PlayerGear.FreeCells}/{BossGear.BackpackSize}")
                + (AdventurerMode || counterMenuTab == CounterMenuTab.Appraisal ? "" : Loc.T(" · al costo de la Corona", " · at Crown rate"));
        CoinIcons.LayoutLabel(moneyLine, pauseHeadingStyle);

        if (AdventurerMode && !guild.GuildShopOpen)
        {
            GUI.contentColor = UiTheme.WarningColor;
            GUILayout.Label(Loc.T("La tienda está cerrada: no hay recepcionista atendiendo.", "The shop is closed — no receptionist on duty."), pauseHeadingStyle);
            GUI.contentColor = Color.white;
        }
        if (!string.IsNullOrEmpty(showcaseFeedback))
        {
            GUI.contentColor = UiTheme.AccentColor;
            CoinIcons.LayoutLabel(showcaseFeedback, pauseBodyStyle);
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
            case CounterMenuTab.Armour:
                DrawCounterArmourTab(s);
                break;
            case CounterMenuTab.Appraisal:
                DrawCounterAppraisalTab(s);
                break;
        }

        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.BeginHorizontal();
        DrawCloseKeyHint();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton(Loc.T("Cerrar", "Close"), UiTheme.Button, closeW, btnH))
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
        if (UiTheme.FitButton(Loc.T("Poner armas a la venta", "Put weapons on sale"), UiTheme.Button, putWeaponsW, btnH))
            switchToWeapons = true;
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(Mathf.Round(6f * s));

        showcaseScroll = GUILayout.BeginScrollView(showcaseScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        GUILayout.Label(Loc.T("Recursos del almacén", "Storage resources"), pauseHeadingStyle);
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
            GUILayout.Label(Loc.T("No hay recursos en el almacén.", "No resources in storage."), pauseBodyStyle);
        }
        else
        {
            foreach (var r in stockResources)
            {
                int units = guild.Stock.TryGetValue(r.Id, out int n) ? n : 0;
                int todayPrice = guild.PriceToday(r);
                bool listed = guild.IsListed(r.Id);
                string rName = ResourceText.Name(guild, r.Id, plural: true);

                GUILayout.BeginHorizontal();
                CoinIcons.LayoutLabel(
                    Loc.IsEnglish
                        ? $"{Capital(rName)} · ×{units} · today's rate {Currency.Format(todayPrice)}"
                        : $"{Capital(r.Units)} · ×{units} · valor hoy {Currency.Format(todayPrice)}",
                    pauseBodyStyle, GUILayout.ExpandWidth(true));

                if (listed)
                {
                    int price = guild.ListingPrice(r.Id);
                    bool prevEnabled = GUI.enabled;
                    bool canDec = price > 1;
                    GUI.enabled = canDec;
                    if (UiTheme.FitButton("−", canDec ? UiTheme.Button : UiTheme.ButtonOff, smallW, btnH) && canDec)
                        AdjustListingPrice(r, -1);
                    GUI.enabled = prevEnabled;

                    CoinIcons.LayoutLabel(Currency.Format(price), pauseHeadingStyle, GUILayout.Width(priceW));

                    if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
                        AdjustListingPrice(r, 1);

                    if (UiTheme.FitButton(Loc.T("Quitar", "Remove"), UiTheme.Button, toggleW, btnH))
                    {
                        if (guild.UnlistResource(r.Id))
                        {
                            Log(Loc.IsEnglish ? $"Unlisted from counter: {Capital(rName)}" : $"Retirado del mostrador: {Capital(r.Units)}", LogTab.Sales);
                            Save();
                        }
                    }
                }
                else
                {
                    if (UiTheme.FitButton(Loc.T("En venta", "List for sale"), UiTheme.Button, toggleW, btnH))
                    {
                        if (guild.ListResource(r.Id))
                        {
                            Log(Loc.IsEnglish
                                ? $"Listed on counter: {Capital(rName)} at {Currency.Format(guild.ListingPrice(r.Id))}"
                                : $"En venta en el mostrador: {Capital(r.Units)} a {Currency.Format(guild.ListingPrice(r.Id))}", LogTab.Sales);
                            Save();
                        }
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(4f * s));
            }
        }

        GUILayout.Space(Mathf.Round(8f * s));
        GUILayout.Label(Loc.IsEnglish ? $"Weapons for sale ({guild.SaleList.Count}/{guild.SaleListCapacity})" : $"Armas en venta ({guild.SaleList.Count}/{guild.SaleListCapacity})", pauseHeadingStyle);
        GUILayout.Space(Mathf.Round(4f * s));

        if (guild.SaleList.Count == 0)
        {
            GUILayout.Label(Loc.T("No hay armas a la venta.", "No weapons for sale."), pauseBodyStyle);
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
                CoinIcons.LayoutLabel(
                    Loc.IsEnglish
                        ? $"{DisplayText.Of(w.Rarity)} · Damage {w.Damage} · Est. value: ≈{Currency.Format(approxValue)}"
                        : $"{DisplayText.Of(w.Rarity)} · Daño {w.Damage} · Valor aprox.: ≈{Currency.Format(approxValue)}",
                    pauseBodyStyle);
                DrawCompactWeaponMagicLines(w);
                GUILayout.EndVertical();

                bool prevEnabled = GUI.enabled;
                bool canDec = offer.Price > 1;
                GUI.enabled = canDec;
                if (UiTheme.FitButton("−", canDec ? UiTheme.Button : UiTheme.ButtonOff, smallW, btnH) && canDec)
                    AdjustSalePrice(offer, -1);
                GUI.enabled = prevEnabled;

                CoinIcons.LayoutLabel(Currency.Format(offer.Price), pauseHeadingStyle, GUILayout.Width(priceW));

                if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH))
                    AdjustSalePrice(offer, 1);

                if (UiTheme.FitButton(Loc.T("Quitar", "Remove"), UiTheme.Button, toggleW, btnH))
                {
                    if (guild.TakeOffSale(w))
                    {
                        Log(Loc.IsEnglish ? $"Removed from sale: {DisplayText.WeaponName(w)}" : $"Retirado de la venta: {DisplayText.WeaponName(w)}", LogTab.Sales);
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
            GUILayout.Label(Loc.T("El gremio no tiene recursos ni armas a la venta.", "The guild has no resources or weapons for sale."), pauseBodyStyle);
            GUILayout.FlexibleSpace();
            return;
        }

        showcaseScroll = GUILayout.BeginScrollView(showcaseScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        if (listedResources.Count > 0)
        {
            GUILayout.Label(Loc.T("Recursos del gremio", "Guild resources"), pauseHeadingStyle);
            GUILayout.Space(Mathf.Round(4f * s));
            foreach (var (r, units) in listedResources)
            {
                int unitPrice = guild.ListedResourcePlayerPrice(r.Id);
                string reason1 = GuildListingCannotBuyReason(r, 1, units);
                bool canBuy1 = reason1 == null;
                string reason10 = GuildListingCannotBuyReason(r, ShowcaseBulkUnits, units);
                bool canBuy10 = reason10 == null;
                string unitName = ResourceText.Name(guild, r.Id, plural: false);
                string label = !string.IsNullOrEmpty(unitName) ? Capital(unitName) : r.Id;

                GUILayout.BeginHorizontal();
                GUILayout.Label($"{label} · ×{units}", pauseBodyStyle, GUILayout.ExpandWidth(true));
                CoinIcons.LayoutLabel(Currency.Format(unitPrice), pauseHeadingStyle, GUILayout.Width(priceW));

                bool prevEnabled = GUI.enabled;
                GUI.enabled = canBuy1;
                if (UiTheme.FitButton(Loc.T("Comprar", "Buy"), canBuy1 ? UiTheme.Button : UiTheme.ButtonOff, buyW, btnH) && canBuy1)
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
            GUILayout.Label(Loc.T("Armas en venta", "Weapons for sale"), pauseHeadingStyle);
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
                CoinIcons.LayoutLabel(
                    Loc.IsEnglish
                        ? $"{DisplayText.Of(w.Rarity)} · Damage {w.Damage} · Est. value: ≈{Currency.Format(approxValue)}"
                        : $"{DisplayText.Of(w.Rarity)} · Daño {w.Damage} · Valor aprox.: ≈{Currency.Format(approxValue)}",
                    pauseBodyStyle);
                DrawCompactWeaponMagicLines(w);
                GUILayout.EndVertical();

                CoinIcons.LayoutLabel(Currency.Format(effectivePrice), pauseHeadingStyle, GUILayout.Width(priceW));

                bool prevEnabled = GUI.enabled;
                GUI.enabled = canBuy;
                if (UiTheme.FitButton(Loc.T("Comprar", "Buy"), canBuy ? UiTheme.Button : UiTheme.ButtonOff, buyW, btnH) && canBuy)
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
            GUILayout.Label(Loc.T("No hay artículos disponibles en esta pestaña.", "No items available in this tab."), pauseBodyStyle);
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
                if (!ammoBlock) UiTheme.Block(
                    Loc.IsEnglish ? $"Ammunition, in bundles of {AmmoTuning.BundleSize}" : $"Munición, en haces de {AmmoTuning.BundleSize}",
                    pauseBodyStyle, UiTheme.AccentColor);
                ammoBlock = true;
            }
            int unitPrice = guild.ShowcasePlayerPrice(r) * sheaf;
            string reason1 = ShowcaseCannotBuyReason(r, sheaf);
            bool canBuy1 = reason1 == null;
            string reason10 = showBulk ? ShowcaseCannotBuyReason(r, ShowcaseBulkUnits) : null;
            bool canBuy10 = showBulk && reason10 == null;
            string unitName = ResourceText.Name(guild, r.Id, plural: false);
            string unitsName = ResourceText.Name(guild, r.Id, plural: true);
            string label = !string.IsNullOrEmpty(unitName) ? Capital(unitName) : r.Id;
            if (r.Id == ShowcaseTuning.CanteenId)
                label += $" ({guild.PlayerCanteens()}/{ShowcaseTuning.CanteenCarry})";
            if (quiver.HasValue)
                label = $"{Capital(unitsName)} ({quiver.Value}/{AmmoTuning.QuiverSize})";

            GUILayout.BeginHorizontal();
            if (quiver.HasValue && GearIcons.OfResource(r.Id) is Texture2D ammoIcon)
                GUILayout.Label(ammoIcon, GUILayout.Width(btnH), GUILayout.Height(btnH));
            GUILayout.Label(label, pauseBodyStyle, GUILayout.ExpandWidth(true));
            CoinIcons.LayoutLabel(Currency.Format(unitPrice), pauseHeadingStyle, GUILayout.Width(priceW));

            bool prevEnabled = GUI.enabled;
            GUI.enabled = canBuy1;
            string buyBtn = quiver.HasValue
                ? (Loc.IsEnglish ? $"Buy {sheaf}" : $"Comprar {sheaf}")
                : Loc.T("Comprar", "Buy");
            if (UiTheme.FitButton(buyBtn, canBuy1 ? UiTheme.Button : UiTheme.ButtonOff, buyW, btnH) && canBuy1)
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
            if (tab == ShowcaseTab.Utensils || tab == ShowcaseTab.Books)
            {
                var purpose = ResourceText.PurposeLines(guild, r.Id);
                for (int p = 0; p < purpose.Count; p++)
                    UiTheme.Note(purpose[p], pauseBodyStyle);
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
            weapons.Add((gear.MainHand.Weapon, Loc.T("Mano principal", "Main hand")));
        if (gear.OffHand?.Kind == GearKind.Weapon && Weapon.HasHiddenMagic(gear.OffHand.Weapon))
            weapons.Add((gear.OffHand.Weapon, Loc.T("Mano secundaria", "Off hand")));
        for (int i = 0; i < gear.Backpack.Length; i++)
        {
            var item = gear.Backpack[i];
            if (item?.Kind == GearKind.Weapon && Weapon.HasHiddenMagic(item.Weapon))
                weapons.Add((item.Weapon, Loc.T("Mochila", "Backpack")));
        }

        if (weapons.Count == 0)
        {
            GUILayout.Label(Loc.T("No tienes armas para tasar", "You have no unappraised weapons"), pauseBodyStyle);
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
            GUILayout.Label(
                Loc.IsEnglish
                    ? $"{DisplayText.Of(w.Rarity)} · Damage {w.Damage} · {where}"
                    : $"{DisplayText.Of(w.Rarity)} · Daño {w.Damage} · {where}",
                pauseBodyStyle);
            GUILayout.Label(GearText.HiddenMagicLabel, UiTheme.WindowSmall);
            GUILayout.EndVertical();

            CoinIcons.LayoutLabel(Currency.Format(cost), pauseHeadingStyle, GUILayout.Width(priceW));

            bool prevEnabled = GUI.enabled;
            GUI.enabled = canAppraise;
            if (UiTheme.FitButton(Loc.T("Tasar", "Appraise"), canAppraise ? UiTheme.Button : UiTheme.ButtonOff, buyW, btnH) && canAppraise)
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
