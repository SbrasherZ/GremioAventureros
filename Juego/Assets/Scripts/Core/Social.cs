using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    public enum ChatTone { Positive, Neutral, Negative }

    public partial class Guild
    {
        // ---- Social chats, attraction and couples ------------------------------------------------------------------------
        public const double ToneBasePositive = 0.35, ToneBaseNegative = 0.15;
        public const double TonePositiveAffinityScale = 250.0, ToneNegativeAffinityScale = 400.0;
        public const double ToneTraitWeight = 0.1;
        public const double TonePositiveMin = 0.05, TonePositiveMax = 0.9;
        public const double ToneNegativeMin = 0.02, ToneNegativeMax = 0.8;
        public const int ChatPositive = 6, ChatNeutral = 2, ChatNegative = -6;
        public const int SameGenderPercent = 5;
        public const int CoupleAffinity = 80;
        public const string Couple = "couple", Breakup = "breakup";

        readonly HashSet<(Adventurer, Adventurer)> couples = new HashSet<(Adventurer, Adventurer)>();

        public static bool LikesSameGender(Adventurer a) =>
            a != null && SaveFormat.StableHash(a.ViewerId ?? a.Name) % 100 < SameGenderPercent;

        public static bool Attracted(Adventurer a, Adventurer b) =>
            a != null && b != null && a != b && (a.Gender == b.Gender ? LikesSameGender(a) : !LikesSameGender(a));

        public ChatTone RollTone(Adventurer a, Adventurer b, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            int aff = a != null && b != null ? Affinity(a, b) : 0;
            var (likes, clashes) = a != null && b != null ? TraitAffinityCounts(a, b) : (0, 0);
            double pos = Math.Clamp(ToneBasePositive + aff / TonePositiveAffinityScale + likes * ToneTraitWeight, TonePositiveMin, TonePositiveMax);
            double neg = Math.Clamp(ToneBaseNegative - aff / ToneNegativeAffinityScale + clashes * ToneTraitWeight, ToneNegativeMin, ToneNegativeMax);
            double sum = pos + neg;
            if (sum > 1.0)
            {
                pos /= sum;
                neg /= sum;
            }
            double roll = rng.NextDouble();
            if (roll < pos) return ChatTone.Positive;
            if (roll < pos + neg) return ChatTone.Negative;
            return ChatTone.Neutral;
        }

        public Memory LastToldMemory { get; private set; }

        public (ChatTone tone, string moment) ApplyChat(Adventurer a, Adventurer b, Random rng)
        {
            ChatTone tone = RollTone(a, b, rng);
            return (tone, ApplyChat(a, b, tone, rng));
        }

        // rng: with it, whoever speaks may tell something they lived (the hall's talks); null, never.
        public string ApplyChat(Adventurer a, Adventurer b, ChatTone tone, Random rng = null)
        {
            LastToldMemory = null;
            string moment = ApplyChatCore(a, b, tone);
            if (rng != null && a != null && b != null && a != b && tone != ChatTone.Negative && rng.NextDouble() < MemoryBook.GossipChance)
            {
                var memory = a.Memories.Pick(b.Name, Day, rng);
                if (memory != null)
                {
                    a.Memories.MarkTold(memory, b.Name);
                    b.Memories.HearFrom(memory, a.Name, rng);
                    LastToldMemory = memory;
                }
            }
            RecordChatMemory(a, b, tone);
            return moment;
        }

        string ApplyChatCore(Adventurer a, Adventurer b, ChatTone tone)
        {
            if (a == null || b == null || a == b) return null;
            int delta = tone == ChatTone.Positive ? ChatPositive
                : tone == ChatTone.Negative ? ChatNegative
                : ChatNeutral;
            int before = Affinity(a, b);
            SetAffinity(a, b, before + (int)Math.Round(delta * AffinitySpeed(a) * AffinitySpeed(b)));
            int after = Affinity(a, b);

            if (tone == ChatTone.Positive && after >= CoupleAffinity
                && PartnerOf(a) == null && PartnerOf(b) == null
                && Attracted(a, b) && Attracted(b, a))
            {
                couples.Add((a, b));
                a.Memories.Add(MemoryKind.Couple, b.Name, null, Day, Feeling.Affection, MemoryWeights.Couple);
                b.Memories.Add(MemoryKind.Couple, a.Name, null, Day, Feeling.Affection, MemoryWeights.Couple);
                AddHappiness(a, NewCoupleHappiness);
                AddHappiness(b, NewCoupleHappiness);
                return Couple;
            }
            if (AreCouple(a, b) && after < FriendAffinity)
            {
                couples.Remove((a, b));
                couples.Remove((b, a));
                return Breakup;
            }
            return CrossingMoment(before, after);
        }

        void RecordChatMemory(Adventurer a, Adventurer b, ChatTone tone)
        {
            if (a == null || b == null || a == b) return;
            Feeling feeling = tone == ChatTone.Negative ? Feeling.Grudge : Feeling.Joy;
            a.Memories.Add(MemoryKind.Chat, b.Name, null, Day, feeling, MemoryWeights.Chat);
            b.Memories.Add(MemoryKind.Chat, a.Name, null, Day, feeling, MemoryWeights.Chat);
        }

        public bool AreCouple(Adventurer a, Adventurer b) =>
            a != null && b != null && (couples.Contains((a, b)) || couples.Contains((b, a)));

        public Adventurer PartnerOf(Adventurer a)
        {
            if (a == null) return null;
            foreach (var (x, y) in couples)
            {
                if (x == a) return y;
                if (y == a) return x;
            }
            return null;
        }

        public IEnumerable<(Adventurer a, Adventurer b)> Couples() => couples;

        public void SetCouple(Adventurer a, Adventurer b)
        {
            if (a == null || b == null || a == b) return;
            if (PartnerOf(a) != null || PartnerOf(b) != null) return;
            couples.Add((a, b));
        }

        public IEnumerable<Adventurer> FriendsOf(Adventurer a) => RelatedByThreshold(a, FriendAffinity, above: true);

        public IEnumerable<Adventurer> RivalsOf(Adventurer a) => RelatedByThreshold(a, RivalAffinity, above: false);

        IEnumerable<Adventurer> RelatedByThreshold(Adventurer a, int threshold, bool above)
        {
            if (a == null) return Enumerable.Empty<Adventurer>();
            var list = new List<(Adventurer other, int aff)>();
            foreach (var pair in affinity)
                if (pair.Key.Item1 == a && (above ? pair.Value >= threshold : pair.Value <= threshold))
                    list.Add((pair.Key.Item2, pair.Value));
            // Stable sort (ties keep their order), so every runtime lists them the same way.
            return (above ? list.OrderByDescending(x => x.aff) : list.OrderBy(x => x.aff)).Select(x => x.other);
        }
    }
}
