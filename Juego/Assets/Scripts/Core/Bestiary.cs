using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum BestiaryTier { Unknown, Studied, Hunter, Master }

    public static class BestiaryTuning
    {
        public const int StudiedKills = 5;
        public const int HunterKills = 15;
        public const int MasterKills = 50;

        public const float StudiedDamageBonus = 0.05f;
        public const float HunterDamageBonus = 0.10f;
        public const float MasterDamageBonus = 0.15f;
    }

    public sealed class BestiaryEntry
    {
        public Species Species;
        public int Kills;
        public int EliteKills;
        public int BossKills;
        public int LastDefeatedDay;

        public BestiaryTier Tier => Kills >= BestiaryTuning.MasterKills ? BestiaryTier.Master
            : Kills >= BestiaryTuning.HunterKills ? BestiaryTier.Hunter
            : Kills >= BestiaryTuning.StudiedKills ? BestiaryTier.Studied
            : BestiaryTier.Unknown;

        public float DamageBonus => Tier switch
        {
            BestiaryTier.Master => BestiaryTuning.MasterDamageBonus,
            BestiaryTier.Hunter => BestiaryTuning.HunterDamageBonus,
            BestiaryTier.Studied => BestiaryTuning.StudiedDamageBonus,
            _ => 0f,
        };

        public bool WeaknessRevealed => Tier >= BestiaryTier.Studied;
    }

    public sealed class BestiaryBook
    {
        public readonly Dictionary<Species, BestiaryEntry> Entries = new Dictionary<Species, BestiaryEntry>();

        public BestiaryEntry RecordKill(Species species, bool elite, bool boss, int day)
        {
            if (!Entries.TryGetValue(species, out var entry))
            {
                entry = new BestiaryEntry { Species = species };
                Entries[species] = entry;
            }
            entry.Kills++;
            if (elite) entry.EliteKills++;
            if (boss) entry.BossKills++;
            entry.LastDefeatedDay = Math.Max(entry.LastDefeatedDay, day);
            return entry;
        }

        public BestiaryEntry Get(Species species) => Entries.TryGetValue(species, out var e) ? e : null;
        public float DamageBonusFor(Species species) => Entries.TryGetValue(species, out var e) ? e.DamageBonus : 0f;
        public bool WeaknessRevealed(Species species) => Entries.TryGetValue(species, out var e) && e.WeaknessRevealed;
        public int TotalKills
        {
            get
            {
                int sum = 0;
                foreach (var e in Entries.Values) sum += e.Kills;
                return sum;
            }
        }

        public void Load(IEnumerable<BestiaryEntry> entries)
        {
            Entries.Clear();
            if (entries == null) return;
            foreach (var e in entries)
                if (e != null && e.Kills > 0) Entries[e.Species] = e;
        }
    }
}
