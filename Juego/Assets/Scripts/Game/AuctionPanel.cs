using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Live Guild Auctions & Arena Tournaments Panel (F7):
// - Start a 25s live auction for any stored weapon with NPC bidding wars, Twitch/Kick !pujar support, gavel SFX & payout.
// - Run 4- or 8-fighter Guild Tournaments with round-by-round play-by-play narration and champion awards.
public sealed class AuctionPanel : GuildPanel
{
    public AuctionPanel(GuildBootstrap hall) : base(hall) { }

    int auctionTab; // 0 = Subasta, 1 = Torneo
    GuildAuctionSession activeAuction;
    GuildTournamentBracket activeTournament;
    string auctionFeedback;

    public GuildTournamentBracket Tournament => activeTournament;

    public override void Tick(Keyboard k)
    {
        if (activeAuction != null && activeAuction.IsActive)
        {
            bool done = activeAuction.Tick(Time.deltaTime, guild, rng);
            if (done)
            {
                bool sold = activeAuction.Finish(guild, rng);
                GuildSfx.PlayGavelBang();
                if (sold) GuildSfx.PlayCoinClink();
                auctionFeedback = sold
                    ? Loc.T($"¡VENDIDO a {activeAuction.HighestBidder} por {Currency.Format(activeAuction.CurrentBid)}!", $"SOLD to {activeAuction.HighestBidder} for {Currency.Format(activeAuction.CurrentBid)}!")
                    : activeAuction.Leader == null
                    ? Loc.T("Subasta finalizada sin ofertas.", "Auction ended with no bids.")
                    : Loc.T($"Subasta anulada: {activeAuction.HighestBidder} no pudo cerrar la compra.", $"Auction void: {activeAuction.HighestBidder} could not complete the purchase.");
                Save();
            }
        }
    }

    public void StartAuction(Weapon weapon, int startingBid)
    {
        activeAuction = new GuildAuctionSession(weapon, startingBid, AuctionSeconds, guild.HasLicense(GuildLicense.NobleAuctions));
        GuildSfx.PlayGavelBang();
        auctionFeedback = Loc.T("¡Subasta iniciada! Los NPCs y el chat pueden pujar.", "Auction started! NPCs and chat can bid.");
    }

    // A viewer bids with their own adventurer's coins; returns what to answer in chat.
    public string ViewerBid(string userId, string argument)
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

    const float Width = 1120f, Height = 610f, AuctionSeconds = 25f;
    int shownBid;
    float bidAt = -100f;

    static float P(float v) => HudKit.Px(v);

    public override void Draw()
    {
        bool live = activeAuction != null && activeAuction.IsActive;
        var r = HudKit.BeginMenu(Width, Height, auctionTab == 0 ? Loc.T("Casa de subastas", "Auction house") : Loc.T("Torneo del gremio", "Guild tournament"), out bool close);
        var page = new Rect(r.x + P(26f), r.y + P(68f), r.width - P(52f), r.height - P(88f));
        int now = HudKit.Tabs(page.x, r.y + P(24f), new[] { live ? Loc.T("Subasta en vivo", "Live auction") : Loc.T("Subastar", "Auction"), Loc.T("Torneo", "Tournament") }, auctionTab);
        if (now != auctionTab) { auctionTab = now; hall.ForgetGoods(); }
        if (auctionTab == 1) DrawTournament(page);
        else if (live) DrawLive(page);
        else DrawChoose(page);
        HudKit.EndMenu();
        if (close) ClosePanel();
    }

    void DrawChoose(Rect page)
    {
        HudKit.Fit(new Rect(page.x, page.y, page.width, P(30f)), string.IsNullOrEmpty(auctionFeedback) ? Loc.T("Elige un arma del almacén. Pujan los del gremio y quien mire por el chat.", "Pick a weapon from storage. The guild bids, and whoever watches from chat.") : auctionFeedback, 15f, string.IsNullOrEmpty(auctionFeedback) ? HudKit.Dim : HudKit.Gold);
        page.yMin += P(42f);
        var goods = new List<GuildBootstrap.Good>();
        foreach (var w in guild.Storage)
        {
            if (w == null) continue;
            var weapon = w;
            int start = Mathf.Max(50, (int)(((int)weapon.Rarity + 1) * 90 * AppraisalRules.CertifiedValueMultiplier(weapon)));
            var g = hall.WeaponGood("subasta", weapon);
            g.Foot = Currency.Format(start);
            // same rule as the shop: nobody buys an unappraised magic weapon
            goods.Add(g.Can(Loc.T($"Subastar desde {Currency.Format(start)}", $"Auction from {Currency.Format(start)}"), () => StartAuction(weapon, start), Weapon.HasHiddenMagic(weapon) ? Loc.T("Primero hay que tasarla", "Appraise it first") : null, HudKit.Look.Gold));
        }
        hall.DrawGoods(page, goods, Loc.T("No hay armas en el almacén para subastar.", "No weapons in storage to auction."));
    }

    void DrawLive(Rect page)
    {
        var a = activeAuction;
        if (a.CurrentBid != shownBid || a.Leader == null && bidAt > 0f)
        {
            if (a.Leader != null && a.CurrentBid > shownBid) bidAt = Time.unscaledTime;
            shownBid = a.CurrentBid;
        }
        float leftW = P(430f), beat = Mathf.Clamp01(1f - (Time.unscaledTime - bidAt) / 0.4f);
        var left = new Rect(page.x, page.y, leftW, page.height);
        HudKit.Card(left);
        var c = new Vector2(left.center.x, left.y + P(185f));
        Color rarity = WeaponModel.RarityColor[(int)a.Item.Rarity];
        HudKit.Glow(c, P(180f), new Color(rarity.r, rarity.g, rarity.b, 0.35f + 0.3f * beat));
        HudKit.Turned(c + Vector2.up * Mathf.Sin(Time.unscaledTime * 1.6f) * P(6f), P(240f), P(240f), GearIcons.OfWeapon(a.Item), Color.white, Mathf.Sin(Time.unscaledTime * 0.9f) * 6f);
        HudKit.Fit(new Rect(left.x, left.yMax - P(118f), leftW, P(34f)), DisplayText.WeaponName(a.Item), 22f, rarity, big: true, anchor: TextAnchor.MiddleCenter, pad: 16f);
        HudKit.Fit(new Rect(left.x, left.yMax - P(84f), leftW, P(22f)), $"{DisplayText.Of(a.Item.Rarity)} · {Loc.T("daño", "damage")} {a.Item.Damage}", 14.5f, HudKit.Dim, anchor: TextAnchor.MiddleCenter);
        bool last = a.TimeLeft < 6f;
        HudKit.Bar(new Rect(left.x + P(28f), left.yMax - P(48f), leftW - P(56f), P(16f)), a.TimeLeft / AuctionSeconds, last ? Color.Lerp(HudKit.Danger, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 14f)) : HudKit.Light);
        HudKit.Text(new Rect(left.x, left.yMax - P(30f), leftW, P(24f)), last ? Loc.T("¡A la una, a las dos…!", "Going once, going twice…!") : $"{a.TimeLeft:0} s", 15f, last ? HudKit.Danger : HudKit.White, anchor: TextAnchor.MiddleCenter);

        float x = left.xMax + P(26f), w = page.xMax - x, y = page.y;
        HudKit.Text(new Rect(x, y, w, P(24f)), a.Leader == null ? Loc.T("Precio de salida", "Starting price") : Loc.T("Puja más alta", "Highest bid"), 15f, HudKit.Dim);
        HudKit.Text(new Rect(x, y + P(22f), w, P(60f)), Currency.Format(a.Leader == null ? a.StartingBid : a.CurrentBid), 36f + 8f * beat, Color.Lerp(HudKit.White, HudKit.Gold, 0.4f + 0.6f * beat), big: true);
        y += P(88f);
        if (a.Leader != null)
        {
            HudKit.Face(new Rect(x, y, P(62f), P(62f)), hall.FaceOf(a.Leader), a.Leader.ShownName, HudKit.Gold);
            HudKit.Fit(new Rect(x + P(76f), y, w - P(76f), P(62f)), a.Leader.ShownName, 22f, HudKit.Gold, big: true);
        }
        else HudKit.Text(new Rect(x, y, w, P(62f)), Loc.T("Nadie pujó todavía", "No bids yet"), 16f, HudKit.Dim);
        y += P(80f);
        y = HudKit.Heading(x, y, w, Loc.T("Pujas", "Bids"));
        foreach (var line in a.BidLog)
        {
            if (line.StartsWith("Inicio:")) continue; // the starting price is above
            if (y > page.yMax - P(56f)) break;
            HudKit.Fit(new Rect(x, y, w, P(22f)), line, 14.5f, HudKit.White);
            y += P(24f);
        }
        HudKit.Text(new Rect(x, page.yMax - P(26f), w, P(24f)), Loc.T("Desde el chat: !pujar <monto>", "From chat: !bid <amount>"), 13.5f, HudKit.Dim);
    }

    void DrawTournament(Rect page)
    {
        var t = activeTournament;
        if (t == null || t.IsFinished)
        {
            int count = guild.Adventurers.Count, fighters = count >= 8 ? 8 : 4;
            var c = new Vector2(page.center.x, page.y + P(150f));
            HudKit.Glow(c, P(150f), new Color(1f, 0.78f, 0.25f, 0.30f));
            if (t?.Champion != null) HudKit.Face(new Rect(c.x - P(75f), c.y - P(75f), P(150f), P(150f)), hall.FaceOf(t.Champion), t.Champion.ShownName, HudKit.Gold);
            else HudKit.Turned(c, P(170f), P(170f), GearIcons.OfResource("arma_sword"), Color.white, Mathf.Sin(Time.unscaledTime) * 5f);
            HudKit.Text(new Rect(page.x, c.y + P(88f), page.width, P(40f)), t?.Champion != null ? Loc.T($"Último campeón: {t.Champion.ShownName}", $"Last champion: {t.Champion.ShownName}") : Loc.T("¿Quién es el mejor del gremio?", "Who is the best of the guild?"), 24f, HudKit.Gold, big: true, anchor: TextAnchor.MiddleCenter);
            HudKit.Text(new Rect(page.x, c.y + P(130f), page.width, P(26f)), Loc.T($"El gremio paga {Currency.Format(GuildTournamentBracket.DefaultPrize)} al campeón y gana {GuildTournamentBracket.Reputation} de reputación.", $"The guild pays the champion {Currency.Format(GuildTournamentBracket.DefaultPrize)} and earns {GuildTournamentBracket.Reputation} reputation."), 15f, HudKit.White, anchor: TextAnchor.MiddleCenter);
            bool can = GuildTournamentBracket.CanHold(guild);
            string why = count < 4 ? Loc.T("Hacen falta 4 aventureros en el gremio.", "It takes 4 adventurers in the guild.") : guild.Day < guild.NextTournamentDay ? Loc.T($"El próximo puede ser el día {guild.NextTournamentDay}.", $"The next can be on day {guild.NextTournamentDay}.") : !can ? Loc.T("Ahora no se puede.", "Not possible now.") : null;
            if (HudKit.Button(new Rect(page.center.x - P(170f), c.y + P(182f), P(340f), P(48f)), Loc.T($"Abrir el torneo · {fighters} luchadores", $"Open the tournament · {fighters} fighters"), HudKit.Look.Gold, can, size: 17f))
            {
                activeTournament = new GuildTournamentBracket(guild.Adventurers);
                GuildSfx.PlayGavelBang();
            }
            HudKit.Text(new Rect(page.x, c.y + P(240f), page.width, P(24f)), why, 14.5f, HudKit.Danger, anchor: TextAnchor.MiddleCenter);
            return;
        }

        // The next duel in the middle, who waits below, and what has happened at the right.
        float leftW = page.width * 0.60f;
        var left = new Rect(page.x, page.y, leftW, page.height);
        HudKit.Card(left);
        HudKit.Text(new Rect(left.x, left.y + P(10f), leftW, P(30f)), Loc.T($"Ronda {t.RoundNumber}", $"Round {t.RoundNumber}"), 21f, HudKit.Light, big: true, anchor: TextAnchor.MiddleCenter);
        var pending = t.CurrentRound.Count > 0 ? t.CurrentRound : t.NextRound;
        for (int i = 0; i < Mathf.Min(2, pending.Count); i++)
        {
            float cx = left.center.x + (i == 0 ? -1f : 1f) * P(150f), push = Mathf.PingPong(Time.unscaledTime * 26f, P(8f)) * (i == 0 ? 1f : -1f);
            HudKit.Face(new Rect(cx - P(62f) + push, left.y + P(62f), P(124f), P(124f)), hall.FaceOf(pending[i]), pending[i].ShownName, i == 0 ? HudKit.Light : HudKit.Danger);
            HudKit.Fit(new Rect(cx - P(130f), left.y + P(192f), P(260f), P(28f)), pending[i].ShownName, 18f, HudKit.White, big: true, anchor: TextAnchor.MiddleCenter);
            HudKit.Text(new Rect(cx - P(130f), left.y + P(220f), P(260f), P(20f)), Loc.T($"nivel {pending[i].Level}", $"level {pending[i].Level}"), 13.5f, HudKit.Dim, anchor: TextAnchor.MiddleCenter);
        }
        if (pending.Count > 1) HudKit.Text(new Rect(left.x, left.y + P(98f), leftW, P(56f)), "VS", 38f, HudKit.Gold, big: true, anchor: TextAnchor.MiddleCenter, outline: true);
        float small = P(48f), wx = left.x + P(24f);
        for (int i = t.CurrentRound.Count > 0 ? 2 : pending.Count; i < t.CurrentRound.Count; i++, wx += small + P(12f)) HudKit.Face(new Rect(wx, left.y + P(272f), small, small), hall.FaceOf(t.CurrentRound[i]), t.CurrentRound[i].ShownName, HudKit.Dim);
        if (t.CurrentRound.Count > 0) foreach (var won in t.NextRound) { HudKit.Face(new Rect(wx, left.y + P(272f), small, small), hall.FaceOf(won), won.ShownName, HudKit.Gold); wx += small + P(12f); }
        if (HudKit.Button(new Rect(left.center.x - P(150f), left.yMax - P(66f), P(300f), P(46f)), Loc.T("¡A pelear!", "Fight!"), HudKit.Look.Gold, size: 18f))
        {
            string line = t.SimulateNextMatch(rng);
            GuildSfx.PlayWaxStamp();
            HudKit.Burst(new Vector2(left.center.x, left.y + P(126f)), HudKit.Gold, 34, 380f);
            if (t.IsFinished)
            {
                var rankBefore = guild.Rank;
                int purse = t.AwardChampion(guild);
                if (guild.Rank > rankBefore) Promote();
                GuildSfx.PlayGachaChime(Rarity.Legendary);
                HudKit.Reveal(HudKit.Scene.Magic, null, hall.FaceOf(t.Champion), Loc.T($"¡{t.Champion.ShownName}, campeón!", $"{t.Champion.ShownName} is champion!"), Loc.T($"Se lleva {Currency.Format(purse)}. El gremio gana {GuildTournamentBracket.Reputation} de reputación.", $"Takes {Currency.Format(purse)}. The guild earns {GuildTournamentBracket.Reputation} reputation."));
                Save();
            }
            else if (!string.IsNullOrEmpty(line)) HudKit.Toast(line);
        }
        float x = left.xMax + P(24f), y = HudKit.Heading(x, page.y, page.xMax - x, Loc.T("Combates", "Matches"));
        foreach (var line in t.MatchLog) y = HudKit.Note(x, y, page.xMax - x, line, HudKit.White, 14f) + P(4f);
    }
}
