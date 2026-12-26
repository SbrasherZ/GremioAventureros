using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Interactive physical workstations in the guild hall:
// - Runic Anvil [E] -> opens Runic Forge & Tempering (F9)
// - Kitchen Hearth [E] -> opens Kitchen, Trades & Tavern Service (F5)
// - Auction Podium [E] -> opens Live Auctions & Tournaments (F7)
public partial class GuildBootstrap
{
    const float StationReach = 2.4f;

    FurnitureType? NearestStation(out Transform stationTransform)
    {
        stationTransform = null;
        if (!player) return null;
        Vector3 p = player.transform.position;
        float bestSq = StationReach * StationReach;
        FurnitureType? best = null;
        for (int i = 0; i < placed.Count; i++)
        {
            var m = Catalog[placed[i].entry].model;
            if (m is not (FurnitureType.RunicAnvil or FurnitureType.KitchenHearth or FurnitureType.AuctionPodium)) continue;
            var go = placed[i].piece;
            if (!go) continue;
            Vector3 d = p - go.transform.position;
            float sq = d.x * d.x + d.z * d.z;
            if (sq <= bestSq)
            {
                bestSq = sq;
                best = m;
                stationTransform = go.transform;
            }
        }
        return best;
    }

    void UpdateStations(Keyboard k)
    {
        if (k == null || !k.eKey.wasPressedThisFrame || !CanOpenPanel || NearestStation(out _) is not FurnitureType station) return;
        switch (station)
        {
            case FurnitureType.RunicAnvil:
                if (OpenPanel(Panel.Forge)) GuildSfx.PlayWoodPlace();
                break;
            case FurnitureType.KitchenHearth:
                if (OpenPanel(Panel.Trades)) GuildSfx.PlayCoinClink();
                break;
            case FurnitureType.AuctionPodium:
                if (OpenPanel(Panel.Auction)) GuildSfx.PlayGavelBang();
                break;
        }
    }

    void DrawStationPrompt()
    {
        if (!CanOpenPanel) return;
        var st = NearestStation(out _);
        if (st == null) return;
        string msg = st.Value switch
        {
            FurnitureType.RunicAnvil => Loc.T("[E] Usar Yunque Rúnico [F9]", "[E] Use Runic Anvil [F9]"),
            FurnitureType.KitchenHearth => Loc.T("[E] Usar Fogón de Cocina [F5]", "[E] Use Kitchen Hearth [F5]"),
            _ => Loc.T("[E] Abrir Podio de Subastas [F7]", "[E] Open Auction Podium [F7]"),
        };
        float s = UiTheme.Scale;
        var box = new Rect((Screen.width - 260f * s) * 0.5f, Screen.height * 0.58f, 260f * s, 32f * s);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        GUI.Label(box, msg, UiTheme.WindowSmall);
    }
}