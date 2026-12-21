using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The shop counter's «Armaduras» tab: the Crown's starter pack, its plain pieces and the storeroom's better ones.
public partial class GuildBootstrap
{
    const float ArmourPackButtonWidth = 380f;
    const float ArmourSellButtonWidth = 150f;
    static readonly string[] ArmourWeightNames = { "Tela", "Cuero", "Cota", "Placas" }; // ArmouryTuning.ShopWeights
    static readonly string[] ArmourWeightNamesEn = { "Cloth", "Leather", "Mail", "Plate" };
    static readonly string[] ArmourWeightWearers = { "el luchador, los hechiceros y el sanador", "el ladrón, el tirador y los guerreros ligeros", "los guerreros medios", "el caballero y los guerreros pesados" };
    static readonly string[] ArmourWeightWearersEn = { "Brawlers, casters, and Healers", "Thieves, Marksmen, and light Warriors", "medium-armour Warriors", "Knights and heavy Warriors" };
    int armourWeightShown;

    string ArmourCannotBuyReason(int price)
    {
        if (AdventurerMode && !guild.GuildShopOpen) return Loc.T("Tienda cerrada (sin recepcionista)", "Shop closed (no receptionist)");
        if (guild.PlayerGear.FreeCells <= 0) return Loc.T("Sin espacio en la mochila", "No space in backpack");
        return guild.PlayerCopper >= price ? null : Loc.T("No te alcanzan las monedas", "Not enough coin");
    }

    void DrawCounterArmourTab(float s)
    {
        float btnH = Mathf.Round(BossButtonHeight * s);
        float gap = Mathf.Round(4f * s);
        showcaseScroll = GUILayout.BeginScrollView(showcaseScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        if (guild.CrownArmourPack) DrawArmourStock(s, btnH, gap);
        else if (AdventurerMode) GUILayout.Label(Loc.T("El gremio todavía no vende armaduras.", "The guild doesn't sell armour yet."), pauseBodyStyle);
        else
        {
            GUILayout.Label(Loc.T("Pack inicial de la Corona", "Crown Starter Pack"), pauseHeadingStyle);
            GUILayout.Space(gap);
            GUILayout.Label(Loc.T(
                "La Corona entrega el primer lote de equipo. Desde entonces el mostrador vende sus piezas de tela, cuero y hierro, "
                + "sueltas y sin límite: son las más simples; las mejores se encuentran en las salidas o se fabrican. La Corona cobra la mitad de cada venta "
                + "y el resto queda en la caja. Se compra una sola vez.",
                "The Crown supplies your first shipment of gear. From then on the counter stocks plain cloth, leather, and iron pieces in unlimited supply—stronger gear comes from expeditions or crafting. The Crown takes half of each sale and the guild keeps the rest. One-time unlock."), pauseBodyStyle);
            GUILayout.Space(gap * 2f);
            bool can = guild.Copper >= ArmouryTuning.CrownPackCost;
            bool prevEnabled = GUI.enabled;
            GUI.enabled = can;
            if (UiTheme.FitButton(Loc.IsEnglish ? $"Buy Starter Pack ({Currency.Format(ArmouryTuning.CrownPackCost)})" : $"Comprar el Pack inicial ({Currency.Format(ArmouryTuning.CrownPackCost)})",
                    can ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(ArmourPackButtonWidth * s), btnH) && can && guild.BuyCrownArmourPack())
            {
                showcaseFeedback = Loc.IsEnglish
                    ? $"Bought the Crown Starter Pack for {Currency.Format(ArmouryTuning.CrownPackCost)}: armour is now on sale."
                    : $"Compraste el Pack inicial de la Corona por {Currency.Format(ArmouryTuning.CrownPackCost)}: ya se venden armaduras.";
                Log(showcaseFeedback, LogTab.Sales);
                Save();
            }
            GUI.enabled = prevEnabled;
            if (!can)
            {
                GUI.contentColor = UiTheme.WarningColor;
                CoinIcons.LayoutLabel(Loc.IsEnglish ? $"Not enough guild coin ({Currency.Format(guild.Copper)} in till)" : $"No alcanza la caja del gremio: hay {Currency.Format(guild.Copper)}", UiTheme.WindowSmall);
                GUI.contentColor = Color.white;
            }
        }

        DrawArmourOnSale(s, btnH, gap);
        if (!AdventurerMode) DrawArmourStorage(s, btnH, gap);
        GUILayout.EndScrollView();
    }

    // One weight at a time: a row per slot with the Crown's piece, its defence and its price.
    void DrawArmourStock(float s, float btnH, float gap)
    {
        var wNames = Loc.Pick(ArmourWeightNames, ArmourWeightNamesEn);
        var wWearers = Loc.Pick(ArmourWeightWearers, ArmourWeightWearersEn);
        GUILayout.BeginHorizontal();
        for (int i = 0; i < wNames.Length; i++)
        {
            GUI.contentColor = i == armourWeightShown ? UiTheme.AccentColor : Color.white;
            if (UiTheme.FitButton(wNames[i], UiTheme.Button, btnH)) armourWeightShown = i;
        }
        GUI.contentColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.Label(Loc.IsEnglish ? $"Worn by {wWearers[armourWeightShown]}." : $"La compran {wWearers[armourWeightShown]}.", UiTheme.WindowSmall);

        var weight = ArmouryTuning.ShopWeights[armourWeightShown];
        string cannot = null;
        foreach (var slot in ArmouryTuning.BuyOrder)
        {
            var piece = guild.CrownPiece(weight, slot);
            int price = guild.ArmourPlayerPrice(piece);
            string reason = ArmourCannotBuyReason(price);
            cannot ??= reason;
            GUILayout.Space(gap);
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUI.contentColor = GearText.RarityColor(piece);
            GUILayout.Label($"{GearText.SlotName(slot)} · {GearText.Name(piece)}", pauseHeadingStyle);
            GUI.contentColor = Color.white;
            GUILayout.Label(ShortDefence(piece), pauseBodyStyle);
            GUILayout.EndVertical();
            CoinIcons.LayoutLabel(Currency.Format(price), pauseHeadingStyle, GUILayout.Width(Mathf.Round(ShowcasePriceWidth * s)));
            bool prevEnabled = GUI.enabled;
            GUI.enabled = reason == null;
            if (UiTheme.FitButton(Loc.T("Comprar", "Buy"), reason == null ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(ShowcaseBuyButtonWidth * s), btnH)
                && reason == null && guild.BuyArmour(weight, slot))
                ArmourBought(piece, price);
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();
        }
        if (cannot != null)
        {
            GUI.contentColor = UiTheme.WarningColor;
            GUILayout.Label(cannot, UiTheme.WindowSmall);
            GUI.contentColor = Color.white;
        }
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

    void DrawArmourRowInfo(GearItem piece)
    {
        GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
        GUI.contentColor = GearText.RarityColor(piece);
        GUILayout.Label(GearText.Name(piece), pauseHeadingStyle);
        GUI.contentColor = Color.white;
        CoinIcons.LayoutLabel($"{DisplayText.Of(piece.Rarity)} · {ShortDefence(piece)} · {Loc.T("Valor", "Value")} ≈{Currency.Format(Guild.ArmourValue(piece))}"
            + (string.IsNullOrEmpty(piece.Maker) ? "" : $" · {GearText.MakerLine(piece)}"), pauseBodyStyle);
        GUILayout.EndVertical();
    }

    void DrawArmourOnSale(float s, float btnH, float gap)
    {
        if (guild.ArmourSaleList.Count == 0) return;
        float smallW = Mathf.Round(StorageSmallButtonWidth * s);
        float priceW = Mathf.Round(ShowcasePriceWidth * s);
        GUILayout.Space(gap * 2f);
        GUILayout.Label(Loc.IsEnglish
            ? $"Storeroom armour for sale ({guild.ArmourSaleList.Count}/{guild.SaleListCapacity})"
            : $"Armaduras del almacén a la venta ({guild.ArmourSaleList.Count}/{guild.SaleListCapacity})", pauseHeadingStyle);
        foreach (var offer in new List<ArmourOffer>(guild.ArmourSaleList))
        {
            GUILayout.Space(gap);
            GUILayout.BeginHorizontal();
            DrawArmourRowInfo(offer.Piece);
            bool prevEnabled = GUI.enabled;
            if (AdventurerMode)
            {
                int price = guild.ListedArmourPrice(offer);
                string reason = ArmourCannotBuyReason(price);
                CoinIcons.LayoutLabel(Currency.Format(price), pauseHeadingStyle, GUILayout.Width(priceW));
                GUI.enabled = reason == null;
                if (UiTheme.FitButton(Loc.T("Comprar", "Buy"), reason == null ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(ShowcaseBuyButtonWidth * s), btnH)
                    && reason == null && guild.BuyListedArmour(offer))
                    ArmourBought(offer.Piece, price);
            }
            else
            {
                GUI.enabled = offer.Price > 1;
                if (UiTheme.FitButton("−", offer.Price > 1 ? UiTheme.Button : UiTheme.ButtonOff, smallW, btnH)) AdjustArmourPrice(offer, -1);
                GUI.enabled = prevEnabled;
                CoinIcons.LayoutLabel(Currency.Format(offer.Price), pauseHeadingStyle, GUILayout.Width(priceW));
                if (UiTheme.FitButton("+", UiTheme.Button, smallW, btnH)) AdjustArmourPrice(offer, 1);
                if (UiTheme.FitButton(Loc.T("Quitar", "Delist"), UiTheme.Button, Mathf.Round(ShowcaseToggleButtonWidth * s), btnH) && guild.TakeArmourOffSale(offer))
                {
                    Log($"{Loc.T("Retirado de la venta", "Delisted")}: {GearText.Name(offer.Piece)}", LogTab.Sales);
                    Save();
                }
            }
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();
        }
    }

    void AdjustArmourPrice(ArmourOffer offer, int direction)
    {
        int step = Math.Max(1, (int)Math.Round(offer.Price * SalePriceStepShare));
        offer.Price = Math.Max(1, offer.Price + direction * step);
        Save();
    }

    void DrawArmourStorage(float s, float btnH, float gap)
    {
        if (guild.ArmourStorage.Count == 0) return;
        float sellW = Mathf.Round(ArmourSellButtonWidth * s);
        float bagW = Mathf.Round(StorageToBagButtonWidth * s);
        float saleW = Mathf.Round(ShowcaseToggleButtonWidth * s);
        GUILayout.Space(gap * 2f);
        GUILayout.Label(Loc.IsEnglish
            ? $"Armour in storeroom ({guild.ArmourStorage.Count}/{Guild.WeaponStorageCapacity})"
            : $"Armaduras en el almacén ({guild.ArmourStorage.Count}/{Guild.WeaponStorageCapacity})", pauseHeadingStyle);
        foreach (var piece in new List<GearItem>(guild.ArmourStorage))
        {
            GUILayout.Space(gap);
            GUILayout.BeginHorizontal();
            DrawArmourRowInfo(piece);
            bool prevEnabled = GUI.enabled;
            bool canList = guild.ArmourSaleList.Count < guild.SaleListCapacity;
            GUI.enabled = canList;
            int price = guild.SuggestedArmourPrice(piece);
            if (UiTheme.FitButton(Loc.T("A la venta", "List for sale"), canList ? UiTheme.Button : UiTheme.ButtonOff, saleW, btnH) && canList && guild.PutArmourOnSale(piece, price))
            {
                Log($"{Loc.T("En venta", "Listed")}: {GearText.Name(piece)} {Loc.T("por", "for")} {Currency.Format(price)}", LogTab.Sales);
                Save();
            }
            GUI.enabled = prevEnabled;
            if (UiTheme.FitButton($"{Loc.T("Mercader", "Merchant")}: {Currency.Format(Guild.MerchantArmourPay(piece))}", UiTheme.Button, sellW, btnH))
            {
                int paid = guild.SellArmour(piece);
                if (paid > 0) Log(Loc.IsEnglish ? $"Merchant paid {Currency.Format(paid)} for {GearText.Name(piece)}" : $"El mercader pagó {Currency.Format(paid)} por {GearText.Name(piece)}", LogTab.Sales);
                Save();
            }
            bool room = guild.PlayerGear.FreeCells > 0;
            GUI.enabled = room;
            if (UiTheme.FitButton(Loc.T("A la mochila", "To pack"), room ? UiTheme.Button : UiTheme.ButtonOff, bagW, btnH) && room
                && guild.ArmourStorage.Remove(piece))
            {
                guild.PlayerGear.TryAddToBackpack(piece);
                Log($"{Loc.T("A la mochila", "Taken")}: {GearText.Name(piece)}", LogTab.Sales);
                Save();
            }
            GUI.enabled = prevEnabled;
            GUILayout.EndHorizontal();
        }
    }
}
