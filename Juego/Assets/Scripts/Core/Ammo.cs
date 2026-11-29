using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Arrows go in bows, bolts in every crossbow. Saved by resource id, never by number.
    public enum AmmoKind { Arrow, Bolt }

    public static class AmmoTuning
    {
        public const int QuiverSize = 60;   // arrows (all materials together) the player carries; the same again for bolts
        public const int BundleSize = 20;   // the showcase sells them in sheaves
        public const int CrownCostDivisor = 2; // the guild buys them from the Crown at half the price it sells them for
        public const int StarterAmmo = 40;  // wooden ones a Marksman starts with (and an older save carrying a bow or crossbow)
        // A drawn shot over the plain basic blow, by material (iron ties with a sword over the same time). Unit prices
        // (4, 12 and 24 copper) and rarities are in Narrativa.json.
        public const float WoodDamage = 3.5f, IronDamage = 4f, SteelDamage = 4.5f;
        public const float RecoverChance = 0.5f; // each one shot comes back with this chance once the fight is over
        // A single-shot crossbow loads after shooting, the player walking slowly meanwhile; it starts loaded.
        public const float CrossbowReload = 2.5f, HeavyCrossbowReload = 4f;
        public const float ReloadWalkFactor = 0.5f;
    }

    public static class Ammo
    {
        static readonly string[][] ids =
        {
            new[] { "flecha_madera", "flecha_hierro", "flecha_acero" },
            new[] { "virote_madera", "virote_hierro", "virote_acero" },
        };
        static readonly float[] damage = { AmmoTuning.WoodDamage, AmmoTuning.IronDamage, AmmoTuning.SteelDamage };

        // Wood, iron, steel.
        public static IReadOnlyList<string> Ids(AmmoKind kind) => ids[(int)kind];

        public static AmmoKind? KindOf(string id)
        {
            for (int k = 0; k < ids.Length; k++)
                if (Array.IndexOf(ids[k], id) >= 0) return (AmmoKind)k;
            return null;
        }

        public static bool IsAmmo(string id) => KindOf(id).HasValue;

        static int Material(string id) => KindOf(id) is AmmoKind k ? Array.IndexOf(ids[(int)k], id) : -1;

        // Unknown ids shoot like wood.
        public static float DamageFactor(string id) => Material(id) is var m && m >= 0 ? damage[m] : AmmoTuning.WoodDamage;

        public static Rarity RarityOf(string id) => Material(id) == 2 ? Rarity.Uncommon : Rarity.Common;

        public static AmmoKind? KindFor(WeaponFamily family) => family switch
        {
            WeaponFamily.Bow => AmmoKind.Arrow,
            WeaponFamily.Crossbow or WeaponFamily.RepeatingCrossbow => AmmoKind.Bolt,
            _ => (AmmoKind?)null,
        };
    }

    // The ammunition of one fight: what is loaded, what was shot and what comes back. It reads and spends the pack itself
    // (BossGear); with no pack (free arena, tests, NPCs) the wooden ammunition never runs out.
    public sealed class Quiver
    {
        public readonly AmmoKind Kind;
        readonly BossGear gear;
        readonly Dictionary<string, int> shot = new Dictionary<string, int>();

        public Quiver(AmmoKind kind, BossGear gear = null) { Kind = kind; this.gear = gear; }

        public bool Endless => gear == null;
        // The id loaded: the chosen one while it lasts, else whatever is left; null when out.
        public string Current => Endless ? Ammo.Ids(Kind)[0] : gear.ChosenAmmo(Kind);
        public int Count => Endless ? int.MaxValue : gear.CountResource(Current);
        public bool Empty => Current == null;
        public float DamageFactor => Ammo.DamageFactor(Current);
        public int ShotCount { get { int n = 0; foreach (var pair in shot) n += pair.Value; return n; } }

        // One leaves the pack: its id, or null with none left.
        public string Take()
        {
            string id = Current;
            if (id == null) return null;
            if (Endless) return id;
            gear.RemoveResourceUnits(id, 1);
            shot[id] = shot.TryGetValue(id, out int n) ? n + 1 : 1;
            return id;
        }

        // The next material carried; null when there is no other.
        public string Cycle() => Endless ? null : gear.CycleAmmo(Kind);

        // The fight is over: each one shot comes back with RecoverChance, into the pack. What came back, by id.
        public List<(string id, int count)> Recover(Random rng)
        {
            var back = new List<(string, int)>();
            foreach (var pair in shot)
            {
                int found = 0;
                for (int i = 0; i < pair.Value; i++)
                    if (rng.NextDouble() < AmmoTuning.RecoverChance) found++;
                found = Endless ? 0 : gear.AddResource(pair.Key, found, Ammo.RarityOf(pair.Key));
                if (found > 0) back.Add((pair.Key, found));
            }
            shot.Clear();
            return back;
        }
    }
}
