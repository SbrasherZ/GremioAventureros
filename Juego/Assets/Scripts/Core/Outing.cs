using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public static class OutingTuning
    {
        public const int PartySize = 2;
        public const int PericiaBase = 60;
        public const int PericiaPerRank = 5;
        public const float WaveBreakSeconds = 4f;
        public const float ReturnDelaySeconds = 3f;
        public const float SafeReviveHealthShare = 0.5f; // share of max health restored when reviving a fallen companion at a Safe room
        public const float CoreTakeSeconds = 3f;         // seconds holding E to take the dungeon core
        public const float InteractRange = 2.5f;         // metres within which E interacts with a room prop
        public const float GateEnterRange = 1.5f;        // metres within which walking into an open gate enters the next room
        public const float RoomTransitionSeconds = 0.3f; // brief pause when stepping through an open gate
    }

    public enum OutingBlock { None, Viewer, UnskilledClass, Rank }

    // Loot collected on the floor during a Boss-led outing (enemy drops and opened chests).
    public sealed class OutingHaul
    {
        public int Copper;
        public readonly Dictionary<string, int> Resources = new Dictionary<string, int>();
        public readonly List<Weapon> Weapons = new List<Weapon>();
        public bool HasCore;

        public int TotalResourceUnits
        {
            get
            {
                int total = 0;
                foreach (var pair in Resources) total += pair.Value;
                return total;
            }
        }

        public bool IsEmpty => Copper <= 0 && TotalResourceUnits == 0 && Weapons.Count == 0 && !HasCore;

        public void AddResource(string id, int units)
        {
            if (string.IsNullOrEmpty(id) || units <= 0) return;
            Resources[id] = (Resources.TryGetValue(id, out int had) ? had : 0) + units;
        }

        public void AddChest(ChestLoot loot)
        {
            if (loot == null) return;
            if (loot.Copper > 0) Copper += loot.Copper;
            for (int i = 0; i < loot.Resources.Count; i++)
            {
                var (id, units) = loot.Resources[i];
                AddResource(id, units);
            }
            if (loot.Weapon != null) Weapons.Add(loot.Weapon);
        }

        public void AddMineDrop(MineDrop drop)
        {
            if (drop.OreUnits > 0) AddResource(drop.OreResourceId, drop.OreUnits);
            if (drop.StoneUnits > 0) AddResource(drop.StoneResourceId, drop.StoneUnits);
        }
    }

    // An outing led by the Boss into a dungeon contract with guild adventurers.
    public sealed class Outing
    {
        public static Outing Current;
        public static OutingReturn PendingReturn;

        public Mission Mission;
        public Adventurer[] Party;
        public int Seed;
        public DungeonPlan Plan;
        public float Rain;
        public bool Storm;
        // True for every outing for now; becomes an equipment item once Boss tools exist.
        public bool HasPickaxe = true;

        public Outing() { }

        public Outing(Mission mission, Adventurer[] party, int seed)
        {
            Mission = mission;
            Party = party;
            Seed = seed;
        }
    }

    // Carried back from the arena so the guild boots from its save, advances time, and settles or restores the contract.
    public sealed class OutingReturn
    {
        public readonly Outing Outing;
        public readonly bool Won;
        public readonly bool Abandoned;
        public readonly Adventurer[] Fallen;
        public readonly double ElapsedSeconds;
        public readonly OutingHaul Haul;
        public readonly int[] CompanionExperience;

        public OutingReturn(Outing outing, bool won, bool abandoned, Adventurer[] fallen, double elapsedSeconds, OutingHaul haul = null, int[] companionExperience = null)
        {
            Outing = outing;
            Won = won;
            Abandoned = abandoned;
            Fallen = fallen ?? Array.Empty<Adventurer>();
            ElapsedSeconds = elapsedSeconds;
            Haul = haul ?? new OutingHaul();
            int slots = outing?.Party?.Length ?? 0;
            CompanionExperience = new int[slots];
            if (companionExperience != null)
                Array.Copy(companionExperience, CompanionExperience, Math.Min(slots, companionExperience.Length));
        }
    }

    public static class OutingRules
    {
        public static OutingBlock BlockReason(Adventurer a, Mission m, Guild g)
        {
            if (a == null || m == null || g == null) throw new ArgumentNullException();
            if (a.ViewerId != null) return OutingBlock.Viewer;
            if (Array.IndexOf(DuelRules.SkilledClasses, a.Class) < 0) return OutingBlock.UnskilledClass;
            if (!g.CanAccept(a, m)) return OutingBlock.Rank;
            return OutingBlock.None;
        }

        public static bool CanJoin(Adventurer a, Mission m, Guild g) =>
            a != null && m != null && g != null && BlockReason(a, m, g) == OutingBlock.None;

        public static Duelist Companion(Adventurer a)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            return new Duelist
            {
                Class = a.Class,
                Stats = StatRules.Suggested(a.Class, a.Level),
                Skilled = true,
                Pericia = OutingTuning.PericiaBase + OutingTuning.PericiaPerRank * (int)a.Rank,
            };
        }

        public static DungeonPlan PlanFor(Outing o, NarrativeData story = null)
        {
            if (o == null) throw new ArgumentNullException(nameof(o));
            if (o.Mission == null) throw new ArgumentNullException(nameof(o.Mission));
            var profile = PartyProfile.Of(o.Party);
            return o.Plan = DungeonDirector.Plan(o.Mission, profile, o.Seed, story);
        }
    }
}
