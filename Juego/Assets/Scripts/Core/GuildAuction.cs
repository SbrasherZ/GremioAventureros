using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public sealed class GuildAuctionSession
    {
        public Weapon Item { get; }
        public int StartingBid { get; }
        public int CurrentBid { get; private set; }
        public int MinStep { get; }
        public string HighestBidder { get; private set; }
        public bool HighestIsViewer { get; private set; }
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
            IsActive = item != null;
            double capMult = nobleAuctions ? 2.30 : (item != null && item.AppraisedValue != null ? 1.85 : 1.35);
            npcCap = (int)(StartingBid * capMult);
            if (item != null)
                BidLog.Add($"Inicio: {StartingBid}c por {item.Rarity} {item.Family}");
        }

        public bool TryPlaceBid(string bidderName, int amount, bool isViewer = false)
        {
            if (!IsActive || string.IsNullOrWhiteSpace(bidderName)) return false;
            int minRequired = string.IsNullOrEmpty(HighestBidder) ? StartingBid : CurrentBid + MinStep;
            if (amount < minRequired) return false;
            CurrentBid = amount;
            HighestBidder = bidderName.Trim();
            HighestIsViewer = isViewer;
            if (TimeLeft < 5f) TimeLeft = 5f; // Snipe protection for dramatic Twitch wars.
            BidLog.Insert(0, $"{(isViewer ? "[Chat] " : "")}{HighestBidder}: {amount}c");
            if (BidLog.Count > 8) BidLog.RemoveAt(BidLog.Count - 1);
            return true;
        }

        public bool Tick(float dt, IReadOnlyList<Adventurer> npcPool, Random rng)
        {
            if (!IsActive || dt <= 0f) return false;
            TimeLeft = Math.Max(0f, TimeLeft - dt);
            npcBidTimer -= dt;
            if (npcBidTimer <= 0f && npcPool != null && npcPool.Count > 0 && TimeLeft > 1.5f)
            {
                npcBidTimer = 2.2f + (float)((rng?.NextDouble() ?? 0.5) * 2.2);
                int nextBid = string.IsNullOrEmpty(HighestBidder) ? StartingBid : CurrentBid + MinStep;
                if (nextBid <= npcCap && (rng?.NextDouble() ?? 0.5) < 0.72)
                {
                    var who = npcPool[(rng ?? new Random()).Next(npcPool.Count)];
                    if (who != null && who.ShownName != HighestBidder)
                        TryPlaceBid(who.ShownName, nextBid, isViewer: !string.IsNullOrEmpty(who.ViewerId));
                }
            }
            return TimeLeft <= 0f;
        }

        public bool Finish(Guild guild)
        {
            if (!IsActive) return false;
            IsActive = false;
            if (guild != null && !string.IsNullOrEmpty(HighestBidder) && Item != null)
            {
                guild.Storage.Remove(Item);
                guild.Copper += CurrentBid;
                Sold = true;
                BidLog.Insert(0, $"¡VENDIDO a {HighestBidder} por {CurrentBid}c!");
                return true;
            }
            BidLog.Insert(0, "Sin ofertas. El arma vuelve al almacén.");
            return false;
        }
    }
}
