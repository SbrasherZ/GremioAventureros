using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Live Guild Auctions & Arena Tournaments Panel (F7):
// - Start a 25s live auction for any stored weapon with NPC bidding wars, Twitch/Kick !pujar support, gavel SFX & payout.
// - Run 4- or 8-fighter Guild Tournaments with round-by-round play-by-play narration and champion awards.
public partial class GuildBootstrap
{
    bool showAuctionPanel;
    int auctionTab; // 0 = Subasta, 1 = Torneo
    GuildAuctionSession activeAuction;
    GuildTournamentBracket activeTournament;
    string auctionFeedback;

    void UpdateAuctionShortcut()
    {
        var k = Keyboard.current;
        if (k != null && k.f7Key.wasPressedThisFrame && !showMainMenu && !showCreator && !showPause)
        {
            showAuctionPanel = !showAuctionPanel;
            Cursor.lockState = showAuctionPanel ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = showAuctionPanel;
        }
        else if (showAuctionPanel && k != null && k.escapeKey.wasPressedThisFrame)
        {
            showAuctionPanel = false;
            Cursor.lockState = CursorLockMode.Locked;
        }

        if (activeAuction != null && activeAuction.IsActive && guild != null)
        {
            bool done = activeAuction.Tick(Time.deltaTime, guild, rng);
            if (done)
            {
                bool sold = activeAuction.Finish(guild, rng);
                GuildSfx.PlayGavelBang();
                if (sold) GuildSfx.PlayCoinClink();
                auctionFeedback = sold
                    ? Loc.T($"¡VENDIDO a {activeAuction.HighestBidder} por {activeAuction.CurrentBid}c!", $"SOLD to {activeAuction.HighestBidder} for {activeAuction.CurrentBid}c!")
                    : activeAuction.Leader == null
                    ? Loc.T("Subasta finalizada sin ofertas.", "Auction ended with no bids.")
                    : Loc.T($"Subasta anulada: {activeAuction.HighestBidder} no pudo cerrar la compra.", $"Auction void: {activeAuction.HighestBidder} could not complete the purchase.");
                Save();
            }
        }
    }

    public void StartAuction(Weapon weapon, int startingBid)
    {
        activeAuction = new GuildAuctionSession(weapon, startingBid, 25f, guild.HasLicense(GuildLicense.NobleAuctions));
        GuildSfx.PlayGavelBang();
        auctionFeedback = Loc.T("¡Subasta iniciada! Los NPCs y el chat pueden pujar.", "Auction started! NPCs and chat can bid.");
    }

    // A viewer bids with their own adventurer's coins; returns what to answer in chat.
    string ViewerBid(string userId, string argument)
    {
        if (activeAuction == null || !activeAuction.IsActive) return "no hay subasta activa";
        if (!int.TryParse(argument, out int amount) || amount <= 0) return "usa !pujar <monto> (ejemplo: !pujar 250)";
        var bidder = guild.Adventurers.Find(a => a.ViewerId == userId);
        if (bidder == null) return "primero entra al gremio con !unirse [clase]";
        var result = activeAuction.TryPlaceBid(guild, bidder, amount);
        if (result == BidResult.Accepted) GuildSfx.PlayCoinClink();
        return result switch
        {
            BidResult.Accepted => $"¡puja de {amount}c registrada!",
            BidResult.TooLow => $"la puja mínima es {activeAuction.MinimumBid}c",
            BidResult.AlreadyLeading => "ya vas ganando la subasta",
            BidResult.CannotPay => $"no te alcanza: tienes {bidder.Copper}c",
            BidResult.NotUseful => "tu clase no usa esa arma o ya llevas una mejor",
            _ => "no hay subasta activa",
        };
    }

    void DrawAuctionPanel()
    {
        if (!showAuctionPanel || guild == null) return;
        float s = UiTheme.Scale;
        float w = 580f * s, h = 470f * s;
        var box = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        UiTheme.Corners(box);

        float pad = 16f * s, x = box.x + pad, y = box.y + pad, iw = w - pad * 2f;
        GUI.Label(new Rect(x, y, iw, 28f * s), Loc.T("[ Subastas y Torneos del Gremio ]", "[ Guild Auctions & Tournaments ]"), UiTheme.WindowTitle);
        y += 32f * s;

        float half = (iw - 8f * s) * 0.5f;
        if (GUI.Button(new Rect(x, y, half, 26f * s), Loc.T("Subasta en Vivo", "Live Auction"), UiTheme.Button)) auctionTab = 0;
        if (GUI.Button(new Rect(x + half + 8f * s, y, half, 26f * s), Loc.T("Torneo del Gremio", "Guild Tournament"), UiTheme.Button)) auctionTab = 1;
        y += 34f * s;

        if (auctionTab == 0) DrawAuctionTab(x, y, iw, s);
        else DrawTournamentTab(x, y, iw, s);

        if (!string.IsNullOrEmpty(auctionFeedback))
            GUI.Label(new Rect(x, box.yMax - pad - 56f * s, iw, 24f * s), auctionFeedback, UiTheme.WindowSmall);

        if (GUI.Button(new Rect(box.xMax - pad - 110f * s, box.yMax - pad - 28f * s, 110f * s, 28f * s), Loc.T("Cerrar [F7]", "Close [F7]"), UiTheme.Button))
        {
            showAuctionPanel = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    void DrawAuctionTab(float x, float y, float iw, float s)
    {
        if (activeAuction != null && activeAuction.IsActive)
        {
            GUI.Label(new Rect(x, y, iw, 24f * s),
                Loc.T($"En subasta: {activeAuction.Item.Rarity} {activeAuction.Item.Family} · Tiempo: {activeAuction.TimeLeft:0.0}s",
                      $"Auctioning: {activeAuction.Item.Rarity} {activeAuction.Item.Family} · Time: {activeAuction.TimeLeft:0.0}s"), UiTheme.WindowText);
            y += 26f * s;
            GUI.Label(new Rect(x, y, iw, 24f * s),
                Loc.T($"Puja actual: {activeAuction.CurrentBid}c ({activeAuction.HighestBidder ?? "nadie"})",
                      $"Current bid: {activeAuction.CurrentBid}c ({activeAuction.HighestBidder ?? "none"})"), UiTheme.WindowTitle);
            y += 30f * s;
            GUI.Label(new Rect(x, y, iw, 20f * s), Loc.T("Chat Twitch/Kick: !pujar <monto>", "Twitch/Kick chat: !bid <amount>"), UiTheme.WindowSmall);
            y += 24f * s;
            foreach (var line in activeAuction.BidLog)
            {
                GUI.Label(new Rect(x, y, iw, 20f * s), line, UiTheme.WindowSmall);
                y += 20f * s;
            }
            return;
        }

        GUI.Label(new Rect(x, y, iw, 22f * s), Loc.T("Elige un arma del almacén para subastar:", "Pick a weapon from storage to auction:"), UiTheme.WindowSmall);
        y += 26f * s;
        int shown = 0;
        for (int i = 0; i < guild.Storage.Count && shown < 7; i++)
        {
            var wp = guild.Storage[i];
            if (wp == null) continue;
            bool hidden = Weapon.HasHiddenMagic(wp); // same rule as the shop: nobody buys an unappraised magic weapon
            int baseBid = Mathf.Max(50, (int)(((int)wp.Rarity + 1) * 90 * AppraisalRules.CertifiedValueMultiplier(wp)));
            GUI.enabled = !hidden;
            if (GUI.Button(new Rect(x, y, iw, 28f * s), $"{wp.Rarity} {wp.Family} · " + (hidden ? Loc.T("Tásala primero", "Appraise it first") : $"{Loc.T("Base", "Start")} {baseBid}c"), UiTheme.Button))
                StartAuction(wp, baseBid);
            GUI.enabled = true;
            y += 32f * s;
            shown++;
        }
        if (shown == 0)
            GUI.Label(new Rect(x, y, iw, 26f * s), Loc.T("No hay armas en el almacén para subastar.", "No weapons in storage to auction."), UiTheme.WindowText);
    }

    void DrawTournamentTab(float x, float y, float iw, float s)
    {
        if (activeTournament == null || activeTournament.IsFinished)
        {
            if (activeTournament?.Champion != null)
            {
                GUI.Label(new Rect(x, y, iw, 26f * s),
                    Loc.T($"¡Último campeón: {activeTournament.Champion.ShownName}!", $"Last champion: {activeTournament.Champion.ShownName}!"), UiTheme.WindowTitle);
                y += 30f * s;
            }
            int count = guild.Adventurers.Count;
            GUI.enabled = GuildTournamentBracket.CanHold(guild);
            if (GUI.Button(new Rect(x, y, iw, 30f * s), Loc.T($"Iniciar Torneo ({Mathf.Min(8, count >= 8 ? 8 : 4)} luchadores)", $"Start Tournament ({Mathf.Min(8, count >= 8 ? 8 : 4)} fighters)"), UiTheme.Button))
            {
                activeTournament = new GuildTournamentBracket(guild.Adventurers);
                GuildSfx.PlayGavelBang();
                auctionFeedback = Loc.T("¡Torneo abierto!", "Tournament started!");
            }
            GUI.enabled = true;
            y += 36f * s;
            GUI.Label(new Rect(x, y, iw, 24f * s),
                count < 4 ? Loc.T("Necesitas al menos 4 aventureros en el gremio.", "Need at least 4 adventurers in the guild.")
                : guild.Day < guild.NextTournamentDay ? Loc.T($"Próximo torneo: día {guild.NextTournamentDay}.", $"Next tournament: day {guild.NextTournamentDay}.")
                : Loc.T($"El gremio paga la bolsa del campeón: {GuildTournamentBracket.DefaultPrize}c.", $"The guild pays the champion's purse: {GuildTournamentBracket.DefaultPrize}c."), UiTheme.WindowSmall);
            return;
        }

        if (GUI.Button(new Rect(x, y, iw, 30f * s), Loc.T("Simular siguiente combate", "Simulate next match"), UiTheme.Button))
        {
            string line = activeTournament.SimulateNextMatch(rng);
            GuildSfx.PlayWaxStamp();
            if (activeTournament.IsFinished)
            {
                var rankBefore = guild.Rank;
                int purse = activeTournament.AwardChampion(guild);
                if (guild.Rank > rankBefore) Promote();
                GuildSfx.PlayGachaChime(Rarity.Legendary);
                auctionFeedback = Loc.T($"¡Torneo terminado! +{GuildTournamentBracket.Reputation} de reputación. {activeTournament.Champion.ShownName} se lleva {purse}c.", $"Tournament finished! +{GuildTournamentBracket.Reputation} reputation. {activeTournament.Champion.ShownName} takes {purse}c.");
                Save();
            }
            else if (!string.IsNullOrEmpty(line))
            {
                auctionFeedback = line;
            }
        }
        y += 38f * s;
        foreach (var line in activeTournament.MatchLog)
        {
            GUI.Label(new Rect(x, y, iw, 22f * s), line, UiTheme.WindowSmall);
            y += 22f * s;
        }
    }
}
