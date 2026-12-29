using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Interactive physical workstations in the guild hall:
// - Runic Anvil [E] -> opens Runic Forge & Tempering (F9)
// - Kitchen Hearth [E] -> opens Kitchen, Trades & Tavern Service (F5)
// - Auction Podium [E] -> opens Live Auctions & Tournaments (F7)
// - Tailor's table [E] -> sewing, designs and the wardrobe
public partial class GuildBootstrap
{
    const float StationReach = 2.4f;

    // What E acts on among the pieces, the mascot and the tavern's messes: of those in reach and in front, only the one looked at.
    (FurnitureType? type, Transform piece, TavernMess mess, bool pet) LookedAt()
    {
        (FurnitureType? type, Transform piece, TavernMess mess, bool pet) best = default;
        if (!player) return best;
        float bestAngle = float.PositiveInfinity;
        bool Closer(Vector3 spot, float reach)
        {
            Vector3 to = spot - player.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > reach * reach || !Facing(spot)) return false;
            float angle = cam && to.sqrMagnitude >= 0.01f ? Vector3.Angle(new Vector3(cam.forward.x, 0f, cam.forward.z), to) : 0f;
            if (angle >= bestAngle) return false;
            bestAngle = angle;
            return true;
        }
        foreach (var p in placed)
        {
            if (!p.piece) continue;
            var type = Catalog[p.entry].model;
            float reach = type switch
            {
                FurnitureType.RunicAnvil or FurnitureType.KitchenHearth or FurnitureType.AuctionPodium or FurnitureType.TailorTable => StationReach,
                FurnitureType.PurificationAltar => AltarPanel.AltarReach,
                FurnitureType.DisplayMannequin => MannequinPanel.MannequinReach,
                _ => 0f,
            };
            if (reach > 0f && Closer(p.piece.transform.position, reach)) best = (type, p.piece.transform, null, false);
        }
        foreach (var m in TavernService.Messes)
            if (!m.Cleaned && Closer(new Vector3(m.X, 0f, m.Z), TavernMessReach)) best = (null, null, m, false);
        if (activePetGo && Closer(activePetGo.transform.position, PetReach)) best = (null, null, null, true);
        return best;
    }

    internal Transform LookedAtPiece(FurnitureType type)
    {
        var at = LookedAt();
        return at.type == type ? at.piece : null;
    }

    bool hallTookE; // E cleaned a mess or stroked the mascot this frame: nothing else answers it (a card, a chair, the counter, a station behind)

    // E is for the mess or the mascot in front: the prompt of anything else waits.
    bool LookingAtMessOrPet => CanOpenPanel && LookedAt() is var at && (at.mess != null || at.pet);

    void UpdateStations(Keyboard k)
    {
        if (k == null || !k.eKey.wasPressedThisFrame || !CanOpenPanel || hallTookE || LookedAt().type is not FurnitureType station) return;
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
            case FurnitureType.TailorTable:
                if (OpenPanel(Panel.Tailor)) GuildSfx.PlayWoodPlace();
                break;
        }
    }

    void DrawStationPrompt()
    {
        if (!CanOpenPanel) return;
        var st = LookedAt().type;
        if (st == null) return;
        string msg = st.Value switch
        {
            FurnitureType.RunicAnvil => Loc.T("[E] Usar Yunque Rúnico [F9]", "[E] Use Runic Anvil [F9]"),
            FurnitureType.KitchenHearth => Loc.T("[E] Usar Fogón de Cocina [F5]", "[E] Use Kitchen Hearth [F5]"),
            FurnitureType.TailorTable => Loc.T("[E] Usar la mesa de sastre", "[E] Use the tailor's table"),
            FurnitureType.PurificationAltar => Loc.T("[E] Usar el altar de purificación", "[E] Use the purification altar"),
            FurnitureType.DisplayMannequin => Loc.T("[E] Usar el maniquí", "[E] Use the mannequin"),
            _ => Loc.T("[E] Abrir Podio de Subastas [F7]", "[E] Open Auction Podium [F7]"),
        };
        HudKit.Prompt(Screen.width * 0.5f, Screen.height * 0.58f, msg);
    }
}