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
    Home openShop;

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
        ForgetGoods();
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
        var r = HudKit.BeginMenu(GoodsWidth, GoodsHeight, Loc.T(SpanishText.Polish($"Tienda de {openShop.Owner.ShownName}"), $"{openShop.Owner.ShownName}'s shop"), out bool close);
        var page = new Rect(r.x + P(26f), r.y + P(60f), r.width - P(52f), r.height - P(80f));
        HudKit.Text(new Rect(page.x, r.y + P(20f), page.width - P(120f), P(24f)), Loc.T($"Tus monedas {Currency.Format(guild.PlayerCopper)}", $"Your coin {Currency.Format(guild.PlayerCopper)}")
            + (AdventurerMode ? "" : Loc.T($"     Caja {Currency.Format(guild.Copper)}", $"     Coffers {Currency.Format(guild.Copper)}")), 15f, HudKit.Pale, anchor: TextAnchor.MiddleRight);
        DrawGoods(page, TownShopGoods(openShop), openShop.Weapons.Count > 0
            ? Loc.T("Hoy solo tiene armas, y las vende a los aventureros.", "Only weapons today, and they are sold to the adventurers.")
            : Loc.T("Hoy no tiene nada a la venta.", "Nothing for sale today."));
        HudKit.EndMenu();
        if (close) CloseShopMenu();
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
