using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The Boss's side of the shop's own goods (Core/ShopShelves.cs): the counter's slots, and the orders to the Crown made in the office.
public partial class GuildBootstrap
{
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

    // ---------- Orders to the Crown (the office) ----------

    List<string> SupplyIds()
    {
        if (supplyTab == SupplyTab.Armour)
            return (from w in ArmouryTuning.ShopWeights from slot in ArmouryTuning.BuyOrder select Guild.ArmourKindId(w, slot)).ToList();
        return guild.ShowcaseItems(supplyTab switch { SupplyTab.Books => ShowcaseTab.Books, SupplyTab.Resources => ShowcaseTab.Resources, _ => ShowcaseTab.Utensils }).ConvertAll(r => r.Id);
    }
}
