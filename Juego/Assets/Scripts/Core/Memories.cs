using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum MemoryKind
    {
        MissionWon,
        MissionLost,
        NearDeath,
        FriendDied,
        Duel,
        GoodSale,
        BadSale,
        Purchase,
        Home,
        Couple,
        OutingWithBoss,
        RefusedByBoss,
        Chat,
        Gossip,
        BossVisit
    }

    public enum Feeling
    {
        Pride,
        Fear,
        Grudge,
        Affection,
        Joy,
        Shame
    }

    public class Memory
    {
        public const string BossId = "boss";

        public MemoryKind Kind;
        public string Other; // other adventurer name, or BossId
        public string Place; // may be null
        public int Day;
        public Feeling Feeling;
        public int Weight; // 1..5
        public int Count = 1;
        public string HeardFrom; // null when lived first hand
        public bool Exaggerated;
        public List<string> ToldTo = new List<string>();
    }

    public static class MemoryWeights
    {
        public const int MissionWon = 2;
        public const int MissionWonAboveRank = 3;
        public const int MissionLost = 3;
        public const int NearDeath = 5;
        public const int FriendDied = 5;
        public const int Duel = 3;
        public const int GoodSale = 1;
        public const int BadSale = 1;
        public const int Purchase = 1;
        public const int Home = 5;
        public const int Couple = 5;
        public const int OutingWithBoss = 3;
        public const int RefusedByBoss = 2;
        public const int Chat = 1;
        public const int BossVisit = 1;
    }

    public class MemoryBook
    {
        public const string BossId = Memory.BossId;
        public const int MaxMemories = 500;
        public const int MinWeight = 1, MaxWeight = 5;
        public const int ForgetDaysWeight1 = 3;
        public const int ForgetDaysWeight2 = 7;
        public const int ForgetDaysWeight3 = 21;
        public const int ForgetDaysWeight4 = 60;
        public const double GossipChance = 0.35;
        public const double GossipExaggerationChance = 0.3;

        public readonly List<Memory> Entries = new List<Memory>();

        public static int? ForgetDays(int weight) => weight switch
        {
            1 => ForgetDaysWeight1,
            2 => ForgetDaysWeight2,
            3 => ForgetDaysWeight3,
            4 => ForgetDaysWeight4,
            _ => null, // weight 5 (and above) is never forgotten
        };

        public static double Score(Memory m, int today)
        {
            int age = Math.Max(0, today - m.Day);
            double recency = 1.0 / (1.0 + age);
            return m.Weight * recency;
        }

        public Memory Add(MemoryKind kind, string other, string place, int day, Feeling feeling, int weight)
        {
            int clampedWeight = Math.Clamp(weight, MinWeight, MaxWeight);
            foreach (var existing in Entries)
            {
                if (existing.HeardFrom == null
                    && existing.Kind == kind
                    && string.Equals(existing.Other, other, StringComparison.Ordinal)
                    && string.Equals(existing.Place, place, StringComparison.Ordinal))
                {
                    existing.Count++;
                    if (day > existing.Day) existing.Day = day;
                    if (clampedWeight > existing.Weight) existing.Weight = clampedWeight;
                    return existing;
                }
            }

            var added = new Memory
            {
                Kind = kind,
                Other = other,
                Place = place,
                Day = day,
                Feeling = feeling,
                Weight = clampedWeight,
                Count = 1,
                HeardFrom = null,
                Exaggerated = false,
            };
            Entries.Add(added);
            TrimToCapacity(Math.Max(day, LatestDay()));
            return added;
        }

        public void Forget(int today)
        {
            Entries.RemoveAll(m =>
            {
                int? limit = ForgetDays(m.Weight);
                return limit.HasValue && today - m.Day >= limit.Value;
            });
            TrimToCapacity(today);
        }

        // What was lived with the Boss, not what others told about their own.
        public List<Memory> WithBoss() =>
            Entries.FindAll(m => m.HeardFrom == null && string.Equals(m.Other, BossId, StringComparison.Ordinal));

        public Memory Pick(string listenerName, int today, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (string.IsNullOrEmpty(listenerName)) return null;

            var candidates = new List<Memory>();
            double totalScore = 0;
            foreach (var m in Entries)
            {
                if (m.Other == listenerName || m.HeardFrom == listenerName || m.ToldTo != null && m.ToldTo.Contains(listenerName)) continue; // they were there
                double s = Score(m, today);
                if (s <= 0) continue;
                candidates.Add(m);
                totalScore += s;
            }
            if (candidates.Count == 0) return null;

            double roll = rng.NextDouble() * totalScore;
            double acc = 0;
            for (int i = 0; i < candidates.Count - 1; i++)
            {
                acc += Score(candidates[i], today);
                if (roll < acc) return candidates[i];
            }
            return candidates[candidates.Count - 1];
        }

        public void MarkTold(Memory memory, string listener)
        {
            if (memory == null || string.IsNullOrEmpty(listener)) return;
            memory.ToldTo ??= new List<string>();
            if (!memory.ToldTo.Contains(listener)) memory.ToldTo.Add(listener);
        }

        public Memory HearFrom(Memory told, string teller, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (told == null || string.IsNullOrEmpty(teller)) return null;

            foreach (var existing in Entries)
            {
                if (existing.HeardFrom != null
                    && existing.Kind == told.Kind
                    && string.Equals(existing.Other, told.Other, StringComparison.Ordinal)
                    && string.Equals(existing.Place, told.Place, StringComparison.Ordinal))
                {
                    return null;
                }
            }

            var copy = new Memory
            {
                Kind = told.Kind,
                Other = told.Other,
                Place = told.Place,
                Day = told.Day,
                Feeling = told.Feeling,
                Weight = Math.Clamp(told.Weight - 1, MinWeight, MaxWeight),
                Count = Math.Max(1, told.Count),
                HeardFrom = teller,
                Exaggerated = rng.NextDouble() < GossipExaggerationChance,
            };
            Entries.Add(copy);
            TrimToCapacity(Math.Max(copy.Day, LatestDay()));
            return copy;
        }

        int LatestDay()
        {
            int max = 0;
            foreach (var m in Entries)
                if (m.Day > max) max = m.Day;
            return max;
        }

        void TrimToCapacity(int today)
        {
            while (Entries.Count > MaxMemories)
            {
                int worstIndex = 0;
                double worstScore = Score(Entries[0], today);
                int worstDay = Entries[0].Day;
                for (int i = 1; i < Entries.Count; i++)
                {
                    double s = Score(Entries[i], today);
                    if (s < worstScore || (s == worstScore && Entries[i].Day < worstDay))
                    {
                        worstScore = s;
                        worstDay = Entries[i].Day;
                        worstIndex = i;
                    }
                }
                Entries.RemoveAt(worstIndex);
            }
        }
    }

    public partial class Guild
    {
        // A moderator renamed someone (newName) or removed them (newName null: the memories about them go, and the wall of
        // deeds calls them deedName). Nothing the guild remembers may keep a name that was taken down.
        public void ScrubName(string oldName, string newName, string deedName = null)
        {
            if (string.IsNullOrEmpty(oldName)) return;
            foreach (var a in Adventurers)
            {
                if (a.Memories == null) continue;
                if (newName == null) a.Memories.Entries.RemoveAll(m => m.Other == oldName || m.HeardFrom == oldName);
                foreach (var m in a.Memories.Entries)
                {
                    if (m.Other == oldName) m.Other = newName;
                    if (m.HeardFrom == oldName) m.HeardFrom = newName;
                    if (newName == null) m.ToldTo?.RemoveAll(n => n == oldName);
                    else
                        for (int i = 0; i < (m.ToldTo?.Count ?? 0); i++)
                            if (m.ToldTo[i] == oldName) m.ToldTo[i] = newName;
                }
            }
            string Clean(string text) => ActivityLog.ReplaceWholeWord(text, oldName, newName ?? deedName);
            foreach (var deed in Deeds)
                if (deed?.Text != null) deed.Text = Clean(deed.Text);
            foreach (var fact in News.Facts) // the hall's talk
                foreach (var slot in new List<string>(fact.Slots.Keys)) fact.Slots[slot] = Clean(fact.Slots[slot]);
            foreach (var l in Letters)
            {
                if (l == null) continue;
                (l.FromName, l.ToName, l.Subject, l.Body) = (Clean(l.FromName), Clean(l.ToName), Clean(l.Subject), Clean(l.Body));
                if (l.AdventurerName == oldName) l.AdventurerName = newName ?? deedName;
            }
            foreach (var p in PendingReplies)
            {
                if (p == null) continue;
                (p.FromName, p.ToName, p.Subject, p.Body) = (Clean(p.FromName), Clean(p.ToName), Clean(p.Subject), Clean(p.Body));
                if (p.AdventurerName == oldName) p.AdventurerName = newName ?? deedName; // Unlist finds the reply by it
            }
        }
    }
}
