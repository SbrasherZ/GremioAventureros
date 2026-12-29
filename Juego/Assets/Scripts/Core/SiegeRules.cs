using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum SiegePhase { None, GateDefense, TownDefense, Finished }

    public readonly struct WallTierSpec
    {
        public readonly int Level;
        public readonly string NameEs;
        public readonly string NameEn;
        public readonly int UpgradeCost;
        public readonly int MinReputation;
        public readonly float GateMaxHp;

        public WallTierSpec(int level, string nameEs, string nameEn, int upgradeCost, int minReputation, float gateMaxHp)
        {
            Level = level;
            NameEs = nameEs;
            NameEn = nameEn;
            UpgradeCost = upgradeCost;
            MinReputation = minReputation;
            GateMaxHp = gateMaxHp;
        }
    }

    public static class WallRules
    {
        public const int MaxLevel = 5;

        static readonly WallTierSpec[] Tiers =
        {
            new WallTierSpec(0, "Sin muralla (pueblo abierto)", "No Wall (Open Town)", 0, 0, 0f),
            new WallTierSpec(1, "Empalizada simple de troncos", "Simple Log Palisade", 1000, 0, 400f),
            new WallTierSpec(2, "Empalizada reforzada", "Reinforced Palisade", 3000, 15, 800f),
            new WallTierSpec(3, "Muro de piedra rústica", "Rustic Stone Wall", 8000, 30, 1400f),
            new WallTierSpec(4, "Muralla de sillares", "Ashlar Stone Wall", 20000, 50, 2200f),
            new WallTierSpec(5, "Muralla Imperial con almenas", "Imperial Battlement Wall", 50000, 80, 3500f),
        };

        public static IReadOnlyList<WallTierSpec> All => Tiers;

        public static WallTierSpec SpecOf(int level)
        {
            int clamped = Math.Clamp(level, 0, MaxLevel);
            return Tiers[clamped];
        }

        public static float GateMaxHpFor(Guild guild)
        {
            if (guild == null) return 0f;
            float baseHp = SpecOf(guild.WallLevel).GateMaxHp;
            if (baseHp > 0f && guild.HasLicense(GuildLicense.ArmoredVault))
                baseHp *= 1.25f;
            return baseHp;
        }
    }

    public sealed partial class Guild
    {
        public int WallLevel;
        public int NextTournamentDay; // no guild tournament before this day
        public bool TavernWaiter;     // hired for good (TavernServiceState.HireWaiter)
        public Weapon MannequinWeapon; // on show in the hall; still in Storage
        public int SecretInvasionPool; // Hidden threat pool escalated by neglected dungeons (0..24)

        public bool CanUpgradeWall()
        {
            if (WallLevel >= WallRules.MaxLevel) return false;
            var next = WallRules.SpecOf(WallLevel + 1);
            return Copper >= next.UpgradeCost && Reputation >= next.MinReputation;
        }

        public bool TryUpgradeWall()
        {
            if (!CanUpgradeWall()) return false;
            var next = WallRules.SpecOf(WallLevel + 1);
            Copper -= next.UpgradeCost;
            WallLevel = next.Level;
            return true;
        }
    }

    public sealed class SiegeEnemyEntry
    {
        public Species Species;
        public EliteKind Elite;
        public bool IsBoss;
        public string Label;
        public int PropertyDamagePerHit;
        public readonly EnemySpec Spec; // weapon, element, traits and seed: the same invader at the gate and in the town

        public const int DamagePerHit = 18, EliteDamagePerHit = 28, BossDamagePerHit = 45;

        public SiegeEnemyEntry(EnemySpec spec) : this(spec.Species, spec.Elite, spec.IsBoss, null,
            spec.IsBoss ? BossDamagePerHit : spec.Elite != EliteKind.None ? EliteDamagePerHit : DamagePerHit) => Spec = spec;

        public SiegeEnemyEntry(Species species, EliteKind elite = EliteKind.None, bool isBoss = false, string label = null, int propertyDamagePerHit = DamagePerHit)
        {
            Species = species;
            Elite = elite;
            IsBoss = isBoss;
            Label = label ?? species.ToString();
            PropertyDamagePerHit = propertyDamagePerHit;
        }
    }

    public static class SiegeEscalationRules
    {
        public const int MaxPool = 24;

        // 10 days open = 10% daily chance to add enemies to the next invasion (capped at 75%).
        public static double DailyChanceForAge(int daysOpen) =>
            Math.Min(0.75, Math.Max(1, daysOpen) * 0.01);

        public static int TickDaily(Guild guild, Random rng)
        {
            if (guild?.Board == null || rng == null) return 0;
            int added = 0;
            for (int i = 0; i < guild.Board.Count; i++)
            {
                var m = guild.Board[i];
                if (m == null || !m.IsDungeon || m.PostedDay <= 0) continue;
                int age = Math.Max(1, guild.Day - m.PostedDay);
                if (rng.NextDouble() < DailyChanceForAge(age))
                {
                    int weight = m.Rank >= Rank.B ? 3 : (m.Rank >= Rank.D ? 2 : 1);
                    int next = Math.Min(MaxPool, guild.SecretInvasionPool + weight);
                    added += next - guild.SecretInvasionPool;
                    guild.SecretInvasionPool = next;
                }
            }
            return added;
        }
    }

    public sealed class SiegeSession
    {
        public const int PerfectBonusCopper = 150;
        public const int PerfectBonusRep = 20;
        public const int DefeatReputationLoss = 20;

        public int Seed { get; }
        public int WallLevel { get; }
        public float GateMaxHp { get; }
        public float GateHp { get; private set; }
        public SiegePhase Phase { get; private set; } = SiegePhase.GateDefense;
        public SiegeQueue Queue { get; }
        public int EscalatedExtraEnemies { get; }
        public IReadOnlyList<Adventurer> Defenders { get; }                     // from the first wave (SiegeDefenceRules)
        public readonly HashSet<string> Fallen = new HashSet<string>();          // the names of those who did not get up again
        public readonly HashSet<string> OnTheRoad = new HashSet<string>();       // the names of those out of the guild when it began
        readonly double rewardFactor;                                            // the licences the guild had when it began
        public double Seconds { get; private set; }                              // how long it lasted, in the guild clock's seconds
        readonly List<AwayParty> toReturn = new List<AwayParty>();

        public readonly List<SiegeEnemyEntry> BreachedEnemies = new List<SiegeEnemyEntry>();
        public readonly HashSet<string> DamagedHomeOwners = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public int KilledAtGate { get; set; }
        public int KilledInTown { get; set; }
        public int PropertyDamageCopper { get; private set; }
        public bool PerfectGateDefense { get; private set; }
        public bool Defeated { get; set; }
        public int GuildRepairCost { get; private set; }
        public int RewardCopper { get; private set; }
        public int RewardReputation { get; private set; }
        public CoreTier RewardShardTier { get; private set; } = CoreTier.Rare;
        public int RewardShardCount { get; private set; }

        public bool GateBroken => GateHp <= 0f;

        SiegeSession(int seed, int wallLevel, float gateMaxHp, int escalatedExtraEnemies, SiegeQueue queue, IReadOnlyList<Adventurer> defenders, double rewardFactor)
        {
            this.rewardFactor = rewardFactor;
            Seed = seed;
            WallLevel = wallLevel;
            GateMaxHp = gateMaxHp;
            GateHp = gateMaxHp;
            EscalatedExtraEnemies = Math.Max(0, escalatedExtraEnemies);
            Queue = queue;
            Defenders = defenders;
        }

        // away: every group on a mission. leaving: those of them still inside, who stay to defend and hold their group back.
        public static SiegeSession Create(Guild guild, int seed, IEnumerable<AwayParty> away = null, ICollection<Adventurer> leaving = null)
        {
            int level = guild != null ? Math.Clamp(guild.WallLevel, 0, WallRules.MaxLevel) : 0;
            float maxHp = WallRules.GateMaxHpFor(guild);
            int extra = guild != null ? Math.Clamp(guild.SecretInvasionPool, 0, SiegeEscalationRules.MaxPool) : 0;
            var outside = new HashSet<Adventurer>();
            var road = new List<AwayParty>();
            foreach (var party in away ?? Array.Empty<AwayParty>())
            {
                bool heldBack = false;
                foreach (var a in party.Members)
                    if (leaving?.Contains(a) == true) heldBack = true;
                    else outside.Add(a);
                if (!heldBack) road.Add(party);
            }
            var session = new SiegeSession(seed, level, maxHp, extra, new SiegeQueue(SiegeWaveRules.Roll(guild, new Random(seed), extra)),
                SiegeDefenceRules.Defenders(guild, outside), guild != null && guild.HasLicense(GuildLicense.ImperialGuild) ? GuildLicenseCatalog.ImperialRewardFactor : 1);
            foreach (var party in road)
            {
                session.toReturn.Add(party);
                foreach (var a in party.Members) session.OnTheRoad.Add(a.Name);
            }
            return session;
        }

        // The clock runs for those out of the guild: who comes back now, in the middle of it, joins the defence.
        public List<Adventurer> Tick(Guild guild, double seconds)
        {
            var back = new List<Adventurer>();
            if (Phase == SiegePhase.Finished || seconds <= 0) return back;
            Seconds += seconds;
            for (int i = toReturn.Count - 1; i >= 0; i--)
            {
                if (toReturn[i].RemainingSeconds > Seconds) continue;
                foreach (var a in toReturn[i].Members)
                    if (SiegeDefenceRules.CanDefend(guild, a)) back.Add(a);
                toReturn.RemoveAt(i);
            }
            return back;
        }

        public void DamageGate(float dmg)
        {
            if (dmg <= 0f || GateHp <= 0f) return;
            GateHp = Math.Max(0f, GateHp - dmg);
        }

        public void RecordBreach(SiegeEnemyEntry entry)
        {
            if (entry != null) BreachedEnemies.Add(entry);
        }

        public void AdvanceToTownPhase(IEnumerable<SiegeEnemyEntry> remainingOutside = null)
        {
            if (remainingOutside != null)
            {
                foreach (var e in remainingOutside)
                    if (e != null) BreachedEnemies.Add(e);
            }
            Phase = SiegePhase.TownDefense;
            Queue.MoveToTown(BreachedEnemies);
        }

        public void RecordPropertyHit(int damageCopper, string ownerName = null)
        {
            if (damageCopper <= 0) return;
            PropertyDamageCopper += damageCopper;
            if (!string.IsNullOrEmpty(ownerName))
                DamagedHomeOwners.Add(ownerName);
        }

        bool applied;

        public void Settle(Guild guild)
        {
            Conclude();
            Apply(guild);
        }

        // Works out the report without touching any guild: the arena plays on a copy that is dropped on the way back.
        public void Conclude()
        {
            if (Phase == SiegePhase.Finished) return;
            Phase = SiegePhase.Finished;
            PerfectGateDefense = !Defeated && BreachedEnemies.Count == 0 && KilledInTown == 0 && PropertyDamageCopper == 0;

            GuildRepairCost = PropertyDamageCopper;
            if (Defeated)
            {
                RewardCopper = 0;
                RewardReputation = 0;
                RewardShardCount = 0;
            }
            else
            {
                RewardCopper = (int)Math.Round((260 + (PerfectGateDefense ? PerfectBonusCopper : 0)) * rewardFactor);
                RewardReputation = (int)Math.Round((50 + (PerfectGateDefense ? PerfectBonusRep : 0)) * rewardFactor);
                RewardShardTier = WallLevel >= 4 ? CoreTier.Epic : CoreTier.Rare;
                RewardShardCount = 2;
            }

        }

        // Pays the report into the guild that stays, once.
        public void Apply(Guild guild)
        {
            if (guild == null || applied || Phase != SiegePhase.Finished) return;
            applied = true;
            DungeonOverflowRules.EndInvasion(guild);
            if (GuildRepairCost > 0)
                guild.Copper = Math.Max(0, guild.Copper - GuildRepairCost);
            if (!Defeated)
            {
                guild.Copper += RewardCopper;
                guild.Earn(RewardReputation);
                string sid = CoreRules.ShardIdForTier(RewardShardTier);
                if (guild.PlayerGear == null || guild.PlayerGear.AddResource(sid, RewardShardCount) < RewardShardCount)
                    guild.Stock[sid] = (guild.Stock.TryGetValue(sid, out int c) ? c : 0) + RewardShardCount;
            }
            else
            {
                guild.Earn(-DefeatReputationLoss);
            }

            // Apply small repair & morale hit to owners of damaged houses/shops.
            if (DamagedHomeOwners.Count > 0 && guild.Adventurers != null)
            {
                int perOwnerCost = Math.Max(10, PropertyDamageCopper / Math.Max(1, DamagedHomeOwners.Count * 2));
                for (int i = 0; i < guild.Adventurers.Count; i++)
                {
                    var a = guild.Adventurers[i];
                    if (a == null) continue;
                    if (DamagedHomeOwners.Contains(a.Name) || (!string.IsNullOrEmpty(a.ShownName) && DamagedHomeOwners.Contains(a.ShownName)))
                    {
                        a.Copper = Math.Max(0, a.Copper - perOwnerCost);
                        a.Happiness = Math.Max(0, a.Happiness - 6);
                    }
                }
            }
        }
    }
}