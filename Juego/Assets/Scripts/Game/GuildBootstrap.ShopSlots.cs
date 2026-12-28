using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The Boss's side of the shop's own goods (Core/ShopShelves.cs): the counter's slots, and the orders to the Crown made in the office.
public partial class GuildBootstrap
{
    const float SlotBarWidth = 90f, SupplyQuantityWidth = 64f, SupplyActionWidth = 118f;
    const int SupplyStep = 5, SupplyArmourStep = 1;
    enum SupplyTab { Utensils, Books, Resources, Armour }
    SupplyTab supplyTab;
    Vector2 supplyScroll;
    readonly Dictionary<string, int> supplyUnits = new Dictionary<string, int>();

    static string SupplyTabLabel(SupplyTab tab) => tab switch
    {
        SupplyTab.Utensils => CounterTabLabel(CounterMenuTab.Utensils),
        SupplyTab.Books => CounterTabLabel(CounterMenuTab.Books),
        SupplyTab.Resources => CounterTabLabel(CounterMenuTab.Resources),
        _ => CounterTabLabel(CounterMenuTab.Armour),
    };

    string SlotsLine() => Loc.IsEnglish ? $"slots {guild.ShopSlotsUsed}/{guild.ShopSlots}" : $"casillas {guild.ShopSlotsUsed}/{guild.ShopSlots}";

    string SupplyName(string id, bool plural = true) => Guild.IsArmourKind(id, out var weight, out var slot)
        ? $"{GearText.SlotName(slot)} · {Loc.Pick(ArmourWeightNames, ArmourWeightNamesEn)[Array.IndexOf(ArmouryTuning.ShopWeights, weight)]}"
        : Capital(ResourceText.Name(guild, id, plural));

    void LogSuppliesArrived()
    {
        if (guild.SuppliesArrived.Count == 0) return;
        string what = string.Join(", ", guild.SuppliesArrived.Select(a => $"{a.units} × {SupplyName(a.id)}"));
        Log(Loc.IsEnglish ? $"The Crown's order reached the storeroom: {what}" : $"Llegó al almacén el pedido a la Corona: {what}", LogTab.Sales);
        ShowFloatingNote(Loc.T("Llegó el pedido de la Corona", "The Crown's order has arrived"));
    }

    // ---------- The counter's slots ----------

    void DrawShopSlots(float s, float btnH)
    {
        float smallW = Mathf.Round(StorageSmallButtonWidth * s), priceW = Mathf.Round(ShowcasePriceWidth * s);
        float toggleW = Mathf.Round(ShowcaseToggleButtonWidth * s), gap = Mathf.Round(4f * s);

        GUILayout.Label(Loc.T("En el mostrador", "On the counter"), pauseHeadingStyle);
        GUILayout.Space(gap);
        foreach (var id in guild.Listings.Keys.OrderBy(k => guild.OnShelf(k)).ThenBy(k => k, StringComparer.Ordinal).ToList())
        {
            var r = guild.Story?.FindResource(id);
            if (r == null) continue;
            int units = guild.OnShelf(id), stored = guild.Stored(id);
            GUILayout.BeginHorizontal();
            UiTheme.InlineIcon(GearIcons.OfResource(id));
            GUI.contentColor = units == 0 ? UiTheme.WarningColor : Color.white;
            GUILayout.Label($"{SupplyName(id)} · {units}/{ShopTuning.SlotUnits}{(units == 0 ? Loc.T(" · agotado", " · sold out") : "")}", units == 0 ? pauseBodyStyle : pauseHeadingStyle, GUILayout.ExpandWidth(true));
            GUI.contentColor = Color.white;
            GUILayout.Label(Loc.IsEnglish ? $"storage {stored}" : $"almacén {stored}", pauseBodyStyle, GUILayout.Width(Mathf.Round(SlotBarWidth * s)));

            bool before = GUI.enabled;
            if (!Guild.HasListPrice(r))
            {
                bool lower = guild.ListingPrice(id) > 1;
                GUI.enabled = lower;
                if (UiTheme.FitButton("−", lower ? UiTheme.Button : UiTheme.ButtonOff, smallW, btnH) && lower) AdjustListingPrice(r, -1);
                GUI.enabled = before;
            }
            else GUILayout.Space(smallW + gap); // the prices stay in a column
            GUILayout.Space(2f * gap);
            CoinIcons.LayoutLabel(Currency.Format(guild.ShopPrice(r)), pauseHeadingStyle, GUILayout.Width(priceW));
            if (Guild.HasListPrice(r)) GUILayout.Space(smallW + gap);
            else if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH)) AdjustListingPrice(r, 1);

            bool canFill = stored > 0 && units < ShopTuning.SlotUnits;
            GUI.enabled = canFill;
            if (UiTheme.FitButton(Loc.T("Rellenar", "Refill"), canFill ? UiTheme.Button : UiTheme.ButtonOff, toggleW, btnH) && canFill && guild.FillSlot(id) > 0) Save();
            int sheaf = Ammo.IsAmmo(id) ? Mathf.Min(units, AmmoTuning.BundleSize) : 1;
            bool canBuy = units > 0 && ShowcaseCannotBuyReason(r, sheaf) == null;
            GUI.enabled = canBuy;
            if (UiTheme.FitButton(sheaf > 1 ? Loc.T($"Llevar {sheaf}", $"Take {sheaf}") : Loc.T("Llevar", "Take"), canBuy ? UiTheme.Button : UiTheme.ButtonOff, toggleW, btnH) && canBuy)
                BuyShowcaseItem(r, sheaf);
            GUI.enabled = before;
            if (UiTheme.FitButton(Loc.T("Quitar", "Remove"), UiTheme.Button, toggleW, btnH) && guild.UnlistResource(id))
            {
                Log(Loc.IsEnglish ? $"Unlisted from counter: {SupplyName(id)}" : $"Retirado del mostrador: {SupplyName(id)}", LogTab.Sales);
                Save();
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(gap);
        }

        var waiting = (narrative?.Resources ?? new List<Resource>()).FindAll(r => guild.Stored(r.Id) > 0 && !guild.IsListed(r.Id) && Guild.CanDisplay(r));
        if (waiting.Count == 0) return;
        GUILayout.Space(gap);
        GUILayout.Label(Loc.T("En el almacén, sin exponer", "In storage, not on display"), pauseHeadingStyle);
        GUILayout.Space(gap);
        bool room = guild.ShopSlotsFree > 0;
        foreach (var r in waiting)
        {
            GUILayout.BeginHorizontal();
            UiTheme.InlineIcon(GearIcons.OfResource(r.Id));
            GUILayout.Label($"{SupplyName(r.Id)} · ×{guild.Stored(r.Id)}", pauseBodyStyle, GUILayout.ExpandWidth(true));
            bool before = GUI.enabled;
            GUI.enabled = room;
            if (UiTheme.FitButton(Loc.T("Exponer", "Display"), room ? UiTheme.Button : UiTheme.ButtonOff, toggleW, btnH) && room && guild.ListResource(r.Id))
            {
                Log(Loc.IsEnglish ? $"Listed on counter: {SupplyName(r.Id)} at {Currency.Format(guild.ShopPrice(r))}"
                    : $"En venta en el mostrador: {SupplyName(r.Id)} a {Currency.Format(guild.ShopPrice(r))}", LogTab.Sales);
                Save();
            }
            GUI.enabled = before;
            GUILayout.EndHorizontal();
            GUILayout.Space(gap);
        }
        if (!room) UiTheme.Note(Loc.T("No quedan casillas: quita algo o mejora el mostrador.", "No free slots: remove something or upgrade the counter."), pauseBodyStyle, UiTheme.Tone.Risk);
    }

    // ---------- Orders to the Crown (the office) ----------

    void DrawBossSuppliesTab()
    {
        float s = UiTheme.Scale, btnH = Mathf.Round(BossButtonHeight * s), gap = Mathf.Round(4f * s);
        CoinIcons.LayoutLabel(Loc.IsEnglish
            ? $"Coffers: {Currency.Format(guild.Copper)} · storage {guild.StockUnits}/{guild.StockCapacity} · armour {guild.ArmourStorage.Count}/{guild.ArmourStorageCapacity}"
            : $"Caja: {Currency.Format(guild.Copper)} · almacén {guild.StockUnits}/{guild.StockCapacity} · armaduras {guild.ArmourStorage.Count}/{guild.ArmourStorageCapacity}", pauseHeadingStyle);
        UiTheme.Note(Loc.T(
            $"Llega al almacén al amanecer, un {100 - ShopTuning.WholesalePercent} % más barato que en la tienda. Urgente: en una hora, al precio de tienda. «Cada día» repite el pedido al amanecer si hay plata, lugar y hace falta.",
            $"Reaches storage at dawn, {100 - ShopTuning.WholesalePercent}% below the shop price. Urgent: within the hour, at the shop price. \"Daily\" repeats the order at dawn while there is coin, room and need."), pauseBodyStyle);
        if (guild.SupplyOrders.Count > 0)
            UiTheme.Note(Loc.T("En camino: ", "On its way: ") + string.Join(", ", guild.SupplyOrders.Select(o => $"{o.Units} × {SupplyName(o.Id)}")), pauseBodyStyle, UiTheme.Tone.Good);

        GUILayout.BeginHorizontal();
        foreach (SupplyTab tab in Enum.GetValues(typeof(SupplyTab)))
        {
            GUI.contentColor = tab == supplyTab ? UiTheme.AccentColor : Color.white;
            if (UiTheme.FitButton(SupplyTabLabel(tab), UiTheme.Button, btnH)) { supplyTab = tab; supplyScroll = Vector2.zero; }
        }
        GUI.contentColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.Space(gap);

        supplyScroll = GUILayout.BeginScrollView(supplyScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (supplyTab == SupplyTab.Armour && !guild.CrownArmourPack)
            GUILayout.Label(Loc.T("Primero hace falta el Pack inicial de la Corona: se compra en la tienda, pestaña Armaduras.", "You need the Crown Starter Pack first: buy it at the shop, Armour tab."), pauseBodyStyle);
        else
            foreach (var id in SupplyIds()) DrawSupplyRow(id, s, btnH, gap);
        GUILayout.EndScrollView();
    }

    List<string> SupplyIds()
    {
        if (supplyTab == SupplyTab.Armour)
            return (from w in ArmouryTuning.ShopWeights from slot in ArmouryTuning.BuyOrder select Guild.ArmourKindId(w, slot)).ToList();
        return guild.ShowcaseItems(supplyTab switch { SupplyTab.Books => ShowcaseTab.Books, SupplyTab.Resources => ShowcaseTab.Resources, _ => ShowcaseTab.Utensils }).ConvertAll(r => r.Id);
    }

    void DrawSupplyRow(string id, float s, float btnH, float gap)
    {
        bool armour = supplyTab == SupplyTab.Armour;
        int step = armour || supplyTab == SupplyTab.Books ? SupplyArmourStep : SupplyStep;
        int units = supplyUnits.TryGetValue(id, out int u) ? u : step;
        float smallW = Mathf.Round(StorageSmallButtonWidth * s), actionW = Mathf.Round(SupplyActionWidth * s);
        int daily = guild.StandingOrders.TryGetValue(id, out int d) ? d : 0;

        GUILayout.BeginHorizontal();
        if (!armour) UiTheme.InlineIcon(GearIcons.OfResource(id));
        GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
        GUILayout.Label(SupplyName(id), pauseHeadingStyle);
        CoinIcons.LayoutLabel(Loc.IsEnglish
            ? $"{Currency.Format(guild.SupplyCost(id))} each · {Currency.Format(guild.SupplyCost(id, true))} urgent · {guild.Stored(id)} stored" + (daily > 0 ? $" · {daily} daily" : "")
            : $"{Currency.Format(guild.SupplyCost(id))} c/u · urgente {Currency.Format(guild.SupplyCost(id, true))} · tienes {guild.Stored(id)}" + (daily > 0 ? $" · {daily} cada día" : ""), pauseBodyStyle);
        GUILayout.EndVertical();

        if (UiTheme.FitButton("−", units > step ? UiTheme.Button : UiTheme.ButtonOff, smallW, btnH) && units > step) supplyUnits[id] = units - step;
        UiTheme.ButtonRowCell($"{units}", pauseHeadingStyle, Mathf.Round(SupplyQuantityWidth * s), btnH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, bold: true);
        if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH)) supplyUnits[id] = units + step;

        string blocker = guild.SupplyBlocker(id, units);
        SupplyButton(id, units, false, blocker == null, actionW, btnH);
        SupplyButton(id, units, true, guild.SupplyBlocker(id, units, true) == null, actionW, btnH);
        if (UiTheme.FitButton(daily > 0 ? Loc.T("Dejar", "Stop daily") : Loc.T("Cada día", "Daily"), UiTheme.Button, actionW, btnH))
        {
            guild.SetStandingOrder(id, daily > 0 ? 0 : units);
            Save();
        }
        GUILayout.EndHorizontal();
        if (blocker != null) UiTheme.Note(blocker, pauseBodyStyle, UiTheme.Tone.Risk);
        GUILayout.Space(gap);
    }

    void SupplyButton(string id, int units, bool urgent, bool can, float width, float height)
    {
        bool before = GUI.enabled;
        GUI.enabled = can;
        int cost = guild.SupplyCost(id, urgent) * units;
        if (UiTheme.FitButton(urgent ? Loc.T("Urgente", "Urgent") : Loc.T("Pedir", "Order"), can ? UiTheme.Button : UiTheme.ButtonOff, width, height) && can
            && guild.OrderSupplies(id, units, urgent))
        {
            Log(Loc.IsEnglish ? $"Ordered from the Crown: {units} × {SupplyName(id)} for {Currency.Format(cost)}"
                : $"Pedido a la Corona: {units} × {SupplyName(id)} por {Currency.Format(cost)}", LogTab.Sales);
            Save();
        }
        GUI.enabled = before;
    }
}
