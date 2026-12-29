using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Permanent guild Shop Counter window opened with E at the counter without pausing the simulation.
// The Boss runs its slots here (GuildBootstrap.ShopSlots.cs); an adventurer buys guild goods and, there, also the Crown's. Plus weapon appraisal.
public partial class GuildBootstrap
{
    enum CounterMenuTab { Guild, Resources, Books, Utensils, Armour, Appraisal }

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

        if (!building && !NearGate() && !AtBossChair && !AtStorage && AtShopCounterFacing && keyboard.eKey.wasPressedThisFrame)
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
        ForgetGoods();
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
                " Llévala en la mochila y toma un encargo de bosque en el tablón de contratos saliendo por el portón para talar con E.",
                " Keep it in your pack and take a forest errand at the contract board out through the gate to chop trees with E.");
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
        var r = HudKit.BeginMenu(GoodsWidth, GoodsHeight, Loc.T("Tienda del gremio", "Guild shop"), out bool close);
        var page = new Rect(r.x + P(26f), r.y + P(60f), r.width - P(52f), r.height - P(80f));
        // The Boss orders the Crown's goods in the office.
        var tabs = AdventurerMode ? (CounterMenuTab[])Enum.GetValues(typeof(CounterMenuTab)) : new[] { CounterMenuTab.Guild, CounterMenuTab.Armour, CounterMenuTab.Appraisal };
        int at = Mathf.Max(0, Array.IndexOf(tabs, counterMenuTab)), now = HudKit.Tabs(page.x, r.y + P(24f), Array.ConvertAll(tabs, CounterTabLabel), at);
        if (now != at || counterMenuTab != tabs[now])
        {
            counterMenuTab = tabs[now];
            ForgetGoods();
            showcaseFeedback = null;
        }
        page.yMin += P(8f);

        // The purse that pays in the open tab: the till for the guild's business, the player's own for the rest.
        bool till = !AdventurerMode && counterMenuTab is CounterMenuTab.Guild or CounterMenuTab.Armour;
        string purse = till ? Loc.T($"Caja {Currency.Format(guild.Copper)}", $"Coffers {Currency.Format(guild.Copper)}") : Loc.T($"Tus monedas {Currency.Format(guild.PlayerCopper)}", $"Your coin {Currency.Format(guild.PlayerCopper)}");
        HudKit.Text(new Rect(page.x, r.y + P(24f), page.width - P(110f), P(28f)), purse + (till ? "     " + Capital(SlotsLine()) : ""), 15f, HudKit.Pale, anchor: TextAnchor.MiddleRight);

        var line = new Rect(page.x, page.yMax - P(34f), page.width, P(34f));
        string word = AdventurerMode && !guild.GuildShopOpen ? Loc.T("La tienda está cerrada: no hay recepcionista.", "The shop is closed: no receptionist on duty.") : showcaseFeedback;
        bool counter = !AdventurerMode && counterMenuTab == CounterMenuTab.Guild, toWeapons = false;
        if (counter || !string.IsNullOrEmpty(word)) page.yMax -= P(44f);
        switch (counterMenuTab)
        {
            case CounterMenuTab.Guild:
                DrawGoods(page, AdventurerMode ? GuildStockForAdventurer() : CounterGoods(), Loc.T("No hay nada a la venta.", "Nothing for sale."));
                break;
            case CounterMenuTab.Resources: DrawGoods(page, CrownGoods(ShowcaseTab.Resources), Loc.T("Hoy no hay.", "None today.")); break;
            case CounterMenuTab.Books: DrawGoods(page, CrownGoods(ShowcaseTab.Books), Loc.T("Hoy no hay.", "None today.")); break;
            case CounterMenuTab.Utensils: DrawGoods(page, CrownGoods(ShowcaseTab.Utensils), Loc.T("Hoy no hay.", "None today.")); break;
            case CounterMenuTab.Armour: DrawCounterArmourTab(page); break;
            default: DrawGoods(page, WeaponsToAppraise(), Loc.T("No llevas armas sin tasar.", "You carry nothing to appraise.")); break;
        }
        float wordX = line.x;
        if (counter)
        {
            if (HudKit.Button(new Rect(line.x + P(5f), line.y, P(170f), line.height), Loc.T("Rellenar todo", "Refill all")) && guild.FillShop() > 0) Save();
            toWeapons = HudKit.Button(new Rect(line.x + P(185f), line.y, P(210f), line.height), Loc.T("Poner armas a la venta", "Put weapons on sale"), HudKit.Look.Dark);
            wordX += P(412f);
        }
        if (!string.IsNullOrEmpty(word)) HudKit.Fit(new Rect(wordX, line.y, line.xMax - wordX, line.height), word, 14.5f, AdventurerMode && !guild.GuildShopOpen ? HudKit.Danger : HudKit.Good);
        HudKit.EndMenu();

        if (close) CloseShowcaseMenu();
        else if (toWeapons)
        {
            CloseShowcaseMenu();
            OpenStorageWeaponsTab();
        }
    }
}
