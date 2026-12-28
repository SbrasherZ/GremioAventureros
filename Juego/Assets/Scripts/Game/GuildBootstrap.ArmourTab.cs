using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The shop counter's «Armaduras» tab: the Crown's starter pack, its plain pieces and the storeroom's better ones.
public partial class GuildBootstrap
{
    static readonly string[] ArmourWeightNames = { "Tela", "Cuero", "Cota", "Placas" }; // ArmouryTuning.ShopWeights
    static readonly string[] ArmourWeightNamesEn = { "Cloth", "Leather", "Mail", "Plate" };
    int armourWeightShown;

    string ArmourCannotBuyReason(int price)
    {
        if (AdventurerMode && !guild.GuildShopOpen) return Loc.T("Tienda cerrada (sin recepcionista)", "Shop closed (no receptionist)");
        if (guild.PlayerGear.FreeCells <= 0) return Loc.T("Sin espacio en la mochila", "No space in backpack");
        return guild.PlayerCopper >= price ? null : Loc.T("No te alcanzan las monedas", "Not enough coin");
    }

    void DrawCounterArmourTab(Rect page)
    {
        if (!AdventurerMode && !guild.CrownArmourPack)
        {
            float w = P(620f), x = page.center.x - w * 0.5f, y = page.y + P(90f);
            HudKit.Text(new Rect(x, y, w, P(36f)), Loc.T("Pack inicial de la Corona", "Crown starter pack"), 25f, HudKit.White, big: true, anchor: TextAnchor.MiddleCenter);
            HudKit.Text(new Rect(x, y + P(48f), w, P(84f)), Loc.T("Una pieza simple de cada tipo llega al almacén. Desde entonces puedes pedir más en la Oficina, en Compras. Se compra una sola vez.",
                "One plain piece of every kind reaches the storeroom. From then on you can order more in the office, under Purchases. Bought only once."), 16f, HudKit.Dim, anchor: TextAnchor.UpperCenter, wrap: true);
            bool can = guild.Copper >= ArmouryTuning.CrownPackCost;
            if (HudKit.Button(new Rect(page.center.x - P(150f), y + P(146f), P(300f), P(44f)), Loc.T($"Comprar · {Currency.Format(ArmouryTuning.CrownPackCost)}", $"Buy · {Currency.Format(ArmouryTuning.CrownPackCost)}"), HudKit.Look.Gold, can, size: 18f) && guild.BuyCrownArmourPack())
            {
                showcaseFeedback = Loc.T("Compraste el Pack inicial de la Corona: sus piezas están en el almacén.", "Bought the Crown starter pack: its pieces are in storage.");
                Log(showcaseFeedback, LogTab.Sales);
                Save();
            }
            HudKit.Text(new Rect(x, y + P(198f), w, P(24f)), Loc.T($"En la caja del gremio hay {Currency.Format(guild.Copper)}", $"The guild has {Currency.Format(guild.Copper)}"), 14f, can ? HudKit.Dim : HudKit.Danger, anchor: TextAnchor.MiddleCenter);
            return;
        }

        var goods = new List<Good>();
        foreach (var offer in guild.ArmourSaleList.ToList()) ArmourOnSale(goods, offer);
        if (!AdventurerMode) StoredArmour(goods);
        else if (guild.CrownArmourPack)
        {
            armourWeightShown = HudKit.Tabs(page.x, page.y, Loc.Pick(ArmourWeightNames, ArmourWeightNamesEn), armourWeightShown, size: 13f);
            page.yMin += P(38f);
            CrownArmourGoods(goods);
        }
        DrawGoods(page, goods, AdventurerMode ? Loc.T("El gremio todavía no vende armaduras.", "The guild does not sell armour yet.")
            : Loc.T("No hay armaduras. Se piden a la Corona en la Oficina, en Compras.", "No armour. Order it from the Crown in the office, under Purchases."));
    }

    static string ShortDefence(GearItem piece) => Loc.IsEnglish
        ? $"Phys. {piece.PhysicalDefence:0.0} · Mag. {piece.MagicalDefence:0.0}"
        : $"Física {piece.PhysicalDefence:0.0} · Mágica {piece.MagicalDefence:0.0}";

    void ArmourBought(GearItem piece, int price)
    {
        showcaseFeedback = Loc.IsEnglish
            ? $"Bought {GearText.ArmourPhrase(piece)} for {Currency.Format(price)}."
            : $"Compraste {GearText.ArmourPhrase(piece)} por {Currency.Format(price)}.";
        Log(showcaseFeedback, LogTab.Sales);
        Save();
    }

    void AdjustArmourPrice(ArmourOffer offer, int direction)
    {
        int step = Math.Max(1, (int)Math.Round(offer.Price * SalePriceStepShare));
        offer.Price = Math.Max(1, offer.Price + direction * step);
        Save();
    }
}
