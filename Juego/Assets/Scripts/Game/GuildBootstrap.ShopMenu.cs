using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Price list window for an NPC shop, opened with E at the shop door without pausing the simulation.
public partial class GuildBootstrap
{
    const float ShopReach = 2.5f;
    const float ShopMenuWidth = 480f;
    const float ShopMenuHeight = 460f;
    const float ShopBuyButtonWidth = 82f;

    Home openShop;
    Vector2 shopMenuScroll;

    Home NearbyShop() => NearbyShop(out _);

    Home NearbyShop(out float bestSq)
    {
        bestSq = float.MaxValue;
        if (!player) return null;
        Vector3 p = player.transform.position;
        Home best = null;
        float maxSq = ShopReach * ShopReach;
        foreach (var pair in houses)
        {
            var h = pair.Key;
            var house = pair.Value.house;
            if (!h.IsShop || h.Owner == null || !house) continue;
            // The shop mesh faces -z in local space (rotated toward the street when placed).
            Vector3 door = house.transform.TransformPoint(new Vector3(Furniture.ShopDoorX, 0f, -Furniture.ShopDepth * 0.5f));
            float dx = p.x - door.x, dz = p.z - door.z;
            float sq = dx * dx + dz * dz;
            if (sq <= maxSq && sq < bestSq)
            {
                bestSq = sq;
                best = h;
            }
        }
        return best;
    }

    bool ShopMenuOpen(Keyboard keyboard)
    {
        if (openShop != null)
        {
            if (openShop.Owner == null || !guild.Homes.Contains(openShop)
                || keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                CloseShopMenu();
            return true;
        }

        if (!building && !NearGate() && !(AtCounter && HasCounterRequest) && !AtBossChair
            && NearestTownInteractable(out var shop, out _) == TownInteractableKind.Shop
            && keyboard.eKey.wasPressedThisFrame)
        {
            OpenShopMenu(shop);
            return true;
        }
        return false;
    }

    void OpenShopMenu(Home shop)
    {
        if (shop == null || !shop.IsShop || shop.Owner == null) return;
        openShop = shop;
        shopMenuScroll = Vector2.zero;
        showReports = showWall = showTown = showLog = false;
        inspectedNpc = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseShopMenu()
    {
        if (openShop == null) return;
        openShop = null;
        Cursor.lockState = chatOpen ? CursorLockMode.None : CursorLockMode.Locked;
    }

    void DrawShopMenu()
    {
        if (openShop == null) return;
        if (openShop.Owner == null || !guild.Homes.Contains(openShop))
        {
            CloseShopMenu();
            return;
        }
        EnsureBossMenuStyles();

        float s = UiTheme.Scale;
        float width = Mathf.Min(Mathf.Round(ShopMenuWidth * s), Screen.width - 40f);
        float height = Mathf.Min(Mathf.Round(ShopMenuHeight * s), Screen.height - 40f);
        float btnH = Mathf.Round(BossButtonHeight * s);
        float closeW = Mathf.Round(BossCloseButtonWidth * s);
        var area = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUILayout.BeginArea(area, pauseBoxStyle);
        GUILayout.Label(
            Loc.IsEnglish
                ? $"[ {openShop.Owner.ShownName}'s Shop ]"
                : SpanishText.Polish($"[ Tienda de {openShop.Owner.ShownName} ]"),
            pauseTitleStyle);
        GUILayout.Space(Mathf.Round(6f * s));
        // The shop's own storage is private: only what it puts on sale shows.
        CoinIcons.LayoutLabel(
            Loc.IsEnglish
                ? $"Your coin: {Currency.Format(guild.PlayerCopper)} · free bag slots: {guild.PlayerGear.FreeCells}/{BossGear.BackpackSize}"
                : $"Tus monedas: {Currency.Format(guild.PlayerCopper)} · huecos libres en mochila: {guild.PlayerGear.FreeCells}/{BossGear.BackpackSize}",
            pauseHeadingStyle);
        if (!AdventurerMode)
        {
            UiTheme.Note(Loc.T(
                "Los productos van a tu mochila y los pagas tú; los recursos van al almacén y los paga la caja.",
                "Goods go to your backpack using your coin; resources go to guild storage using guild coffers."),
                pauseBodyStyle);
            CoinIcons.LayoutLabel(
                Loc.IsEnglish
                    ? $"Guild coffers: {Currency.Format(guild.Copper)} · guild storage: {guild.StockUnits}/{Guild.StockCapacity}"
                    : $"Caja del gremio: {Currency.Format(guild.Copper)} · almacén del gremio: {guild.StockUnits}/{Guild.StockCapacity}",
                pauseHeadingStyle);
            if (guild.StockUnits >= Guild.StockCapacity)
                GUILayout.Label(Loc.T(
                    "El almacén del gremio está lleno: vende a la Corona (C en el mostrador) para poder comprar.",
                    "Guild storage is full — sell stock to the Crown (C at the counter) to make room."),
                    pauseBodyStyle);
        }
        GUILayout.Space(Mathf.Round(8f * s));

        var items = new List<(Resource res, int units)>();
        if (guild.Story != null)
        {
            foreach (var pair in openShop.ShopForSale.OrderBy(p => p.Key, StringComparer.Ordinal))
                if (pair.Value > 0 && guild.Story.FindResource(pair.Key) is Resource r)
                    items.Add((r, pair.Value));
        }

        bool sellsArmour = openShop.Armour.Count > 0;
        if (items.Count == 0 && !sellsArmour)
        {
            GUILayout.Label(Loc.T("La tienda no tiene nada a la venta.", "Nothing for sale right now."), pauseBodyStyle);
            GUILayout.FlexibleSpace();
        }
        else
        {
            shopMenuScroll = GUILayout.BeginScrollView(shopMenuScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            foreach (var (r, units) in items)
            {
                int unitPrice = Guild.ShopSellPrice(r);
                string unitName = ResourceText.Name(guild, r.Id, plural: false);
                GUILayout.BeginHorizontal();
                CoinIcons.LayoutLabel(
                    Loc.IsEnglish
                        ? $"{Capital(unitName)} [{DisplayText.Of(r.Rarity)}] · ×{units} · {Currency.Format(unitPrice)} ea."
                        : $"{Capital(r.Unit)} [{DisplayText.Of(r.Rarity)}] · ×{units} · {Currency.Format(unitPrice)} c/u",
                    pauseBodyStyle, GUILayout.ExpandWidth(true));
                DrawShopBuyButton(openShop, r, 1, units, unitPrice);
                DrawShopBuyButton(openShop, r, 5, units, unitPrice);
                GUILayout.EndHorizontal();
                GUILayout.Space(Mathf.Round(4f * s));
            }
            if (sellsArmour) DrawShopArmour(openShop, s, btnH);
            GUILayout.EndScrollView();
        }

        GUILayout.Space(Mathf.Round(6f * s));
        GUILayout.BeginHorizontal();
        DrawCloseKeyHint();
        GUILayout.FlexibleSpace();
        if (UiTheme.FitButton(Loc.T("Cerrar", "Close"), UiTheme.Button, closeW, btnH))
            CloseShopMenu();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
        UiTheme.Corners(area);
    }

    // The pieces the owner made: for the player's backpack, with the player's money.
    void DrawShopArmour(Home shop, float s, float btnH)
    {
        UiTheme.Block(
            Loc.IsEnglish
                ? $"House armour ({shop.Armour.Count}/{ArmourCraftTuning.ShopDeposit})"
                : $"Armaduras de la casa ({shop.Armour.Count}/{ArmourCraftTuning.ShopDeposit})",
            pauseBodyStyle);
        float buyW = Mathf.Round(ShopBuyButtonWidth * s);
        foreach (var piece in shop.Armour.OrderByDescending(Guild.ArmourValue).ToList())
        {
            int price = Guild.ArmourValue(piece);
            string blocker = shop.Owner == guild.PlayerAdventurer ? Loc.T("Es tu tienda", "Your own shop")
                : guild.PlayerGear.FreeCells <= 0 ? Loc.T("Mochila llena", "Bag full")
                : guild.PlayerCopper < price ? Loc.T("No te alcanza", "Can't afford")
                : null;
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUI.contentColor = GearText.RarityColor(piece);
            GUILayout.Label(
                Loc.IsEnglish
                    ? $"{GearText.Name(piece)} · quality {Percent(piece.Quality)}"
                    : $"{GearText.Name(piece)} · calidad {Percent(piece.Quality)}",
                pauseHeadingStyle);
            GUI.contentColor = Color.white;
            UiTheme.Note($"{ShortDefence(piece)}\n{GearText.MakerLine(piece)}", pauseBodyStyle);
            GUILayout.EndVertical();
            UiTheme.ButtonRowCell(Currency.Format(price), pauseBodyStyle, buyW, btnH, UiTheme.Tone.Money, TextAnchor.MiddleRight);
            GUILayout.BeginVertical(GUILayout.Width(buyW));
            bool prevEnabled = GUI.enabled;
            GUI.enabled = blocker == null;
            if (UiTheme.FitButton(Loc.T("Comprar", "Buy"), blocker == null ? UiTheme.Button : UiTheme.ButtonOff, buyW, btnH) && guild.PlayerBuysShopArmour(shop, piece))
            {
                Log(Loc.IsEnglish
                    ? $"{(AdventurerMode ? guild.PlayerAdventurer.ShownName : "The Guildmaster")} bought {GearText.ArmourPhrase(piece)} from {shop.Owner.ShownName} for {Currency.Format(price)}"
                    : $"{(AdventurerMode ? guild.PlayerAdventurer.ShownName : "El Jefe")} compró {GearText.ArmourPhrase(piece)} a {shop.Owner.ShownName} por {Currency.Format(price)}",
                    LogTab.Sales, guild.PlayerAdventurer);
                Save();
            }
            GUI.enabled = prevEnabled;
            if (blocker != null) UiTheme.Note(blocker, pauseBodyStyle, UiTheme.Tone.Risk, TextAnchor.UpperCenter);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Space(Mathf.Round(4f * s));
        }
    }

    void DrawShopBuyButton(Home shop, Resource r, int n, int unitsInStock, int unitPrice)
    {
        float s = UiTheme.Scale;
        float buyW = Mathf.Round(ShopBuyButtonWidth * s);
        float btnH = Mathf.Round(BossButtonHeight * s);
        bool prevEnabled = GUI.enabled;
        bool canBuy = AdventurerMode
            ? unitsInStock >= n
                && shop.Owner != guild.PlayerAdventurer
                && (long)unitPrice * n <= guild.PlayerCopper
                && guild.PlayerGear.RoomFor(r.Id) >= n
            : unitsInStock >= n
                && (long)unitPrice * n <= (Guild.IsGoods(r) ? guild.BossCopper : guild.Copper)
                && (Guild.IsGoods(r) ? guild.PlayerGear.RoomFor(r.Id) >= n : guild.StockUnits + n <= Guild.StockCapacity);
        GUI.enabled = canBuy;
        if (UiTheme.FitButton(Loc.IsEnglish ? $"Buy {n}" : $"Comprar {n}", canBuy ? UiTheme.Button : UiTheme.ButtonOff, buyW, btnH))
            BuyFromShop(shop, r, n);
        GUI.enabled = prevEnabled;
    }

    void BuyFromShop(Home shop, Resource r, int n)
    {
        if (shop == null || shop.Owner == null || r == null) return;
        string ownerName = shop.Owner.ShownName;
        int totalPrice = Guild.ShopSellPrice(r) * n;
        string itemName = ResourceText.Name(guild, r.Id, plural: n != 1);
        if (AdventurerMode)
        {
            if (!guild.PlayerAdventurerBuysAtShop(shop, r, n)) return;
            Log(Loc.IsEnglish
                ? $"{guild.PlayerAdventurer.ShownName} bought {n} {itemName} from {ownerName} for {Currency.Format(totalPrice)}"
                : $"{guild.PlayerAdventurer.ShownName} compró {n} {(n == 1 ? r.Unit : r.Units)} a {ownerName} por {Currency.Format(totalPrice)}",
                LogTab.Sales, guild.PlayerAdventurer);
            Save();
            return;
        }
        if (!guild.BossBuysAtShop(shop, r, n)) return;
        Log(Loc.IsEnglish
            ? $"{(Guild.IsGoods(r) ? "The Guildmaster" : "Guild coffers")} bought {n} {itemName} from {ownerName} for {Currency.Format(totalPrice)}"
            : $"{(Guild.IsGoods(r) ? "El Jefe" : "La caja")} compró {n} {(n == 1 ? r.Unit : r.Units)} a {ownerName} por {Currency.Format(totalPrice)}",
            LogTab.Sales);
        Save();
    }
}
