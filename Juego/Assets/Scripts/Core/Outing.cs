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
        public const float ReviveHealthShare = 0.2f;     // share of max health an unconscious companion wakes up with
        public const float CampfireWakeSeconds = 30f;    // seconds beside a campfire (within InteractRange) before they wake up
        public const float DragSpeedFactor = 0.4f;       // share of the player's pace while dragging someone
        public const float DragDistance = 1.2f;          // metres the dragged body trails behind the player
        public const float DragGrabAngle = 70f;          // degrees off the view direction within which the body can be grabbed
        public const float CoreTakeSeconds = 3f;         // seconds holding E to take the dungeon core
        public const float InteractRange = 2.5f;         // metres within which E interacts with a room prop
        public const float GateEnterRange = 1.5f;        // metres within which walking into an open gate enters the next room
        public const float RoomTransitionSeconds = 0.3f; // brief pause when stepping through an open gate
    }

    public enum OutingBlock { None, Viewer, UnskilledClass, Rank, NoClass, Injured }

    // Personal overflow storage for the player's items and resources when PlayerGear's backpack is full.
    // Separate from Guild.Storage and Guild.Stock so adventurer-mode loot never leaks into the guild's coffers.
    public sealed class PlayerStorage
    {
        public readonly List<Weapon> Weapons = new List<Weapon>();
        public readonly Dictionary<string, int> Resources = new Dictionary<string, int>();

        public bool IsEmpty => Weapons.Count == 0 && Resources.Count == 0;

        public void AddResource(string id, int units)
        {
            if (string.IsNullOrEmpty(id) || units <= 0) return;
            Resources[id] = (Resources.TryGetValue(id, out int had) ? had : 0) + units;
        }

        public void AddWeapon(Weapon weapon)
        {
            if (weapon != null) Weapons.Add(weapon);
        }

        internal void Clear()
        {
            Weapons.Clear();
            Resources.Clear();
        }
    }

    // Result of distributing an adventurer-mode outing haul between the player (leader) and companions.
    public sealed class OutingHaulDistribution
    {
        public int PlayerCopper;
        public int[] CompanionCopper = Array.Empty<int>();
        public readonly Dictionary<string, int> ResourcesToBackpack = new Dictionary<string, int>();
        public readonly Dictionary<string, int> ResourcesToStorage = new Dictionary<string, int>();
        public readonly List<Weapon> WeaponsToBackpack = new List<Weapon>();
        public readonly List<Weapon> WeaponsToStorage = new List<Weapon>();

        public bool AnyOverflow => ResourcesToStorage.Count > 0 || WeaponsToStorage.Count > 0;
    }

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
        public Errand Errand;
        public bool IsTest;
        public float Rain;
        public bool Storm;
        public KingdomId Kingdom = KingdomId.None;
        // True for every outing for now; becomes an equipment item once Boss tools exist.
        public bool HasPickaxe = true;
        // A guild outing sets it from the player's backpack (Guild.PlayerHasAxe); test outings keep the default.
        public bool HasAxe = true;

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
        public readonly ErrandOutcome ErrandOutcome;
        public readonly Dictionary<string, int> ErrandGathered;
        public readonly int[] ErrandDone;
        public readonly bool GroupFell;
        public readonly int ErrandLootCopper; // copper found on the errand map (ForestLoot)

        public OutingReturn(
            Outing outing,
            bool won,
            bool abandoned,
            Adventurer[] fallen,
            double elapsedSeconds,
            OutingHaul haul = null,
            int[] companionExperience = null,
            ErrandOutcome errandOutcome = null,
            IReadOnlyDictionary<string, int> errandGathered = null,
            int[] errandDone = null,
            bool groupFell = false,
            int errandLootCopper = 0)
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
            ErrandOutcome = errandOutcome;
            ErrandGathered = errandGathered != null
                ? new Dictionary<string, int>(errandGathered, StringComparer.Ordinal)
                : new Dictionary<string, int>(StringComparer.Ordinal);
            ErrandDone = errandDone != null ? (int[])errandDone.Clone() : Array.Empty<int>();
            GroupFell = groupFell;
            ErrandLootCopper = Math.Max(0, errandLootCopper);
        }
    }

    public static class OutingRules
    {
        public static OutingBlock BlockReason(Adventurer a, Mission m, Guild g)
        {
            if (a == null || m == null || g == null) throw new ArgumentNullException();
            if (a.ViewerId != null) return OutingBlock.Viewer;
            if (Array.IndexOf(DuelRules.SkilledClasses, a.Class) < 0) return OutingBlock.UnskilledClass;
            if (a.ClassPending) return OutingBlock.NoClass;
            if (g.IsInjured(a)) return OutingBlock.Injured;
            if (!g.CanAccept(a, m)) return OutingBlock.Rank;
            return OutingBlock.None;
        }

        public static bool CanJoin(Adventurer a, Mission m, Guild g) =>
            a != null && m != null && g != null && BlockReason(a, m, g) == OutingBlock.None;

        // Splits total copper evenly across count recipients; any remainder goes +1 each to the first (total % count) entries.
        public static int[] SplitCopper(int total, int count)
        {
            if (count <= 0) return Array.Empty<int>();
            var shares = new int[count];
            if (total <= 0) return shares;
            int baseShare = total / count;
            int remainder = total % count;
            for (int i = 0; i < count; i++)
                shares[i] = baseShare + (i < remainder ? 1 : 0);
            return shares;
        }

        // Pays each companion its equal share of the haul's coins; the player's own (PlayerCopper) is the caller's to pay.
        public static OutingHaulDistribution ShareHaulCopper(OutingHaul haul, IReadOnlyList<Adventurer> companions)
        {
            int compCount = companions?.Count ?? 0;
            var result = new OutingHaulDistribution { CompanionCopper = new int[compCount] };
            if (haul == null || haul.Copper <= 0) return result;
            var shares = SplitCopper(haul.Copper, 1 + compCount);
            result.PlayerCopper = shares[0];
            for (int i = 0; i < compCount; i++)
            {
                result.CompanionCopper[i] = shares[i + 1];
                if (companions[i] != null) companions[i].Copper += shares[i + 1];
            }
            return result;
        }

        // Distributes an adventurer-mode outing haul: coins split equally between the player (leader, index 0) and companions;
        // weapons and resources go to the leader's backpack (gear), with any overflow placed in personalStorage so nothing is lost.
        public static OutingHaulDistribution DistributeAdventurerHaul(
            OutingHaul haul,
            Adventurer leader,
            IReadOnlyList<Adventurer> companions,
            BossGear gear,
            PlayerStorage personalStorage,
            NarrativeData story = null)
        {
            if (haul == null || leader == null) return new OutingHaulDistribution { CompanionCopper = new int[companions?.Count ?? 0] };
            var result = ShareHaulCopper(haul, companions);
            leader.Copper += result.PlayerCopper;

            foreach (var pair in haul.Resources)
            {
                if (string.IsNullOrEmpty(pair.Key) || pair.Value <= 0) continue;
                Rarity rarity = story?.FindResource(pair.Key)?.Rarity ?? Rarity.Common;
                int toBag = gear != null ? gear.AddResource(pair.Key, pair.Value, rarity) : 0;
                int overflow = pair.Value - toBag;
                if (toBag > 0) Guild.Add(result.ResourcesToBackpack, pair.Key, toBag);
                if (overflow > 0)
                {
                    personalStorage?.AddResource(pair.Key, overflow);
                    Guild.Add(result.ResourcesToStorage, pair.Key, overflow);
                }
            }

            foreach (var w in haul.Weapons)
            {
                if (w == null) continue;
                if (gear != null && gear.TryAddToBackpack(GearItem.OfWeapon(w)))
                {
                    result.WeaponsToBackpack.Add(w);
                }
                else
                {
                    personalStorage?.AddWeapon(w);
                    result.WeaponsToStorage.Add(w);
                }
            }

            return result;
        }

        public static Duelist Companion(Adventurer a)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            return new Duelist
            {
                Who = a,
                Class = a.Class,
                Stats = StatRules.Suggested(a.Class, a.Level),
                Skilled = true,
                Known = SkillChoice.Known(a),
                Passives = PassivePlan.For(a),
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
