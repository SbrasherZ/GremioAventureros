using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum BidResult { Accepted, Closed, TooLow, AlreadyLeading, CannotPay, NotUseful }

    // The weapon stays in the guild's storage until the hammer falls, so saving or quitting mid-auction cannot lose it.
    public sealed class GuildAuctionSession
    {
        public Weapon Item { get; }
        public int StartingBid { get; }
        public int CurrentBid { get; private set; }
        public int MinStep { get; }
        public Adventurer Leader { get; private set; }
        public string HighestBidder => Leader?.ShownName;
        public int MinimumBid => Leader == null ? StartingBid : CurrentBid + MinStep;
        public float TimeLeft { get; private set; }
        public bool IsActive { get; private set; }
        public bool Sold { get; private set; }
        public readonly List<string> BidLog = new List<string>();

        float npcBidTimer = 2.6f;
        readonly int npcCap;

        public GuildAuctionSession(Weapon item, int startingBid, float durationSeconds = 25f, bool nobleAuctions = false)
        {
            Item = item;
            StartingBid = Math.Max(20, startingBid);
            CurrentBid = StartingBid;
            MinStep = Math.Max(10, StartingBid / 10);
            TimeLeft = Math.Max(5f, durationSeconds);
            IsActive = item != null && !Weapon.HasHiddenMagic(item);
            double capMult = nobleAuctions ? 2.30 : (item != null && item.AppraisedValue != null ? 1.85 : 1.35);
            npcCap = (int)(StartingBid * capMult);
            if (item != null)
                BidLog.Add($"Inicio: {StartingBid}c por {item.Rarity} {item.Family}");
        }

        public BidResult TryPlaceBid(Guild guild, Adventurer bidder, int amount)
        {
            if (!IsActive || guild == null || bidder == null || bidder == guild.PlayerAdventurer || !guild.Adventurers.Contains(bidder))
                return BidResult.Closed;
            if (bidder == Leader) return BidResult.AlreadyLeading;
            if (amount < MinimumBid) return BidResult.TooLow;
            if (bidder.Copper < amount) return BidResult.CannotPay;
            if (!guild.WouldWield(bidder, Item)) return BidResult.NotUseful;
            CurrentBid = amount;
            Leader = bidder;
            if (TimeLeft < 5f) TimeLeft = 5f; // Snipe protection for dramatic Twitch wars.
            BidLog.Insert(0, $"{(Guild.IsChatViewer(bidder) ? "[Chat] " : "")}{HighestBidder}: {amount}c");
            if (BidLog.Count > 8) BidLog.RemoveAt(BidLog.Count - 1);
            return BidResult.Accepted;
        }

        public bool Tick(float dt, Guild guild, Random rng)
        {
            if (!IsActive || dt <= 0f) return false;
            TimeLeft = Math.Max(0f, TimeLeft - dt);
            npcBidTimer -= dt;
            if (npcBidTimer <= 0f && guild != null && rng != null && TimeLeft > 1.5f)
            {
                npcBidTimer = 2.2f + (float)(rng.NextDouble() * 2.2);
                int nextBid = MinimumBid;
                if (nextBid <= npcCap && rng.NextDouble() < 0.72)
                {
                    // Viewers only spend their coins by their own command.
                    var bidders = guild.Adventurers.FindAll(a => a != null && a != Leader && a != guild.PlayerAdventurer
                        && !Guild.IsChatViewer(a) && guild.OutOn?.Invoke(a) == null && guild.WouldSpendOnGear(a, nextBid) && guild.WouldWield(a, Item));
                    if (bidders.Count > 0) TryPlaceBid(guild, bidders[rng.Next(bidders.Count)], nextBid);
                }
            }
            return TimeLeft <= 0f;
        }

        // shortcut: when the winner can no longer pay, the auction is void; add a runner-up if that proves common.
        public bool Finish(Guild guild, Random rng)
        {
            if (!IsActive) return false;
            IsActive = false;
            Sold = guild != null && Leader != null && guild.SellAuctioned(Item, Leader, CurrentBid, rng);
            BidLog.Insert(0, Sold ? $"¡VENDIDO a {HighestBidder} por {CurrentBid}c!"
                : Leader == null ? "Sin ofertas. El arma sigue en el almacén."
                : $"Subasta anulada: {HighestBidder} no pudo cerrar la compra.");
            return Sold;
        }
    }
}
