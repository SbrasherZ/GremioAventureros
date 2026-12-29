using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // Temporary price modifier on a resource. Crown orders use it now; wars, harvests and taxes will plug in later.
    public class PriceEvent
    {
        public string Kind;
        public string ResourceId;
        public double Multiplier;
        public int EndDay;
        public int Wanted, Delivered;
    }

    public partial class Guild
    {
        public const string CrownOrderKind = "CrownOrder";
        public const double CrownOrderChance = 0.15;
        public const int CrownOrderUnitsMin = 20, CrownOrderUnitsMax = 60;
        public const double CrownOrderMultiplier = 1.8;
        public const int CrownOrderDays = 10;
        public const int CrownOrderReputation = 10;

        public const int ShopRent = 20;
        public const double ShopRentShare = 0.01;

        public readonly List<PriceEvent> Events = new List<PriceEvent>();
        string pendingOrderFilled;

        // The order just filled by a sale, once: whoever sells tells it there and then, so a save before the dawn does not lose it.
        public string TakeOrderFilled()
        {
            string id = pendingOrderFilled;
            pendingOrderFilled = null;
            return id;
        }

        public PriceEvent ActiveCrownOrder => Events.Find(e => e != null && e.Kind == CrownOrderKind && e.EndDay >= Day);

        // Product of active event multipliers for this resource on that day. Wars, harvests and taxes plug in here later.
        public double EventMultiplierOn(string resourceId, int day, bool withCrownOrder = true)
        {
            double mult = 1.0;
            foreach (var e in Events)
                if (e != null && e.ResourceId == resourceId && e.EndDay >= day && (withCrownOrder || e.Kind != CrownOrderKind))
                    mult *= e.Multiplier;
            return mult;
        }

        List<Resource> CrownOrderCandidates()
        {
            if (Story == null) return new List<Resource>();
            // Only what the contracts open to the guild can bring home: it asked for cursed steel, which nobody can reach yet.
            bool Open(string ranks)
            {
                for (var r = Rank.F; r <= Rank && r <= MaxContractRank; r++)
                    if (NarrativeData.InRank(ranks, r)) return true;
                return false;
            }
            var dropped = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in Story.Places)
                if (!string.IsNullOrEmpty(p.Drop) && Open(p.Ranks)) dropped.Add(p.Drop);
            foreach (var e in Story.Enemies)
                if (!string.IsNullOrEmpty(e.Drop) && Open(e.Ranks)) dropped.Add(e.Drop);
            var candidates = new List<Resource>();
            foreach (var id in dropped.OrderBy(id => id, StringComparer.Ordinal))
            {
                var r = Story.FindResource(id);
                if (r != null && !r.Crafted && !r.Trivial && string.IsNullOrEmpty(r.Goods)) candidates.Add(r);
            }
            return candidates;
        }

        void UpdateCrownOrder(Dawn dawn, Random rng)
        {
            if (pendingOrderFilled != null)
            {
                dawn.OrderFilled = pendingOrderFilled;
                pendingOrderFilled = null;
            }
            for (int i = Events.Count - 1; i >= 0; i--)
            {
                var e = Events[i];
                if (e == null || Day > e.EndDay)
                {
                    if (e != null && e.Kind == CrownOrderKind) dawn.OrderExpired = e.ResourceId;
                    Events.RemoveAt(i);
                }
            }
            if (ActiveCrownOrder != null || rng == null) return;
            var candidates = CrownOrderCandidates();
            if (candidates.Count == 0 || rng.NextDouble() >= CrownOrderChance) return;
            var picked = candidates[rng.Next(candidates.Count)];
            int wanted = rng.Next(CrownOrderUnitsMin, CrownOrderUnitsMax + 1);
            Events.Add(new PriceEvent
            {
                Kind = CrownOrderKind,
                ResourceId = picked.Id,
                Multiplier = CrownOrderMultiplier,
                EndDay = Day + CrownOrderDays,
                Wanted = wanted,
            });
            dawn.OrderStarted = picked.Id;
        }

        void RecordCrownOrderDelivery(PriceEvent order, int units)
        {
            if (order == null || units <= 0) return;
            order.Delivered += units;
            if (order.Delivered >= order.Wanted)
            {
                Events.Remove(order);
                pendingOrderFilled = order.ResourceId;
                Earn(CrownOrderReputation);
            }
        }

        void CollectShopRent(Dawn dawn)
        {
            foreach (var h in Homes)
            {
                if (!h.IsShop || h.Owner == null) continue;
                long saleValue = 0;
                foreach (var pair in h.ShopForSale)
                    if (pair.Value > 0 && Story?.FindResource(pair.Key) is Resource r)
                        saleValue += (long)pair.Value * ShopSellPrice(r);
                int due = ShopRent + (int)Math.Round(saleValue * ShopRentShare, MidpointRounding.AwayFromZero);
                int pay = Math.Min(Math.Max(0, h.Owner.Copper), due);
                if (pay <= 0) continue;
                h.Owner.Copper -= pay;
                Copper += pay;
                TownIncomeToday += pay;
                dawn.Rent += pay;
            }
        }
    }
}
