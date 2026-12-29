using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // Something a trait or a relationship did during a mission, for the report to tell. Kind is a trait id or one of the
    // relationship kinds below; A is who it is about, B the other one (the saved, the friend, the rival).
    public class Moment
    {
        public string Kind;
        public Adventurer A, B;
        public bool Decisive; // it changed the result: kept someone's gear, or turned the roll
        public Moment(string kind, Adventurer a, Adventurer b = null) { Kind = kind; A = a; B = b; }
    }

    // What was taken from someone left unconscious: part of one stack (ResourceId, Units) or part of their coins (Copper).
    public readonly struct Theft
    {
        public readonly Adventurer Who; // null: the Boss
        public readonly string ResourceId;
        public readonly int Units, Copper;
        public Theft(Adventurer who, string resourceId, int units, int copper) { Who = who; ResourceId = resourceId; Units = units; Copper = copper; }
    }

    // Everything a resolved mission leaves for the report. Deconstructs like the old (result, defeated) pair.
    public class Outcome
    {
        public MissionResult Result;
        public readonly List<Adventurer> Defeated = new List<Adventurer>();
        public readonly List<Adventurer> Dead = new List<Adventurer>();    // hardcore only
        public readonly List<Adventurer> Injured = new List<Adventurer>(); // normal mode: badly hurt, resting Guild.InjuryDays
        public readonly List<Theft> Stolen = new List<Theft>();
        public double Chance;    // final chance of success, modifiers included
        public double Modifier;  // what traits and relationships added (capped)
        public bool Decisive;    // without the modifier the roll would have gone the other way
        public int Reputation;   // what the guild earned or lost with the Crown
        public int Profit;       // what the guild kept from the contract before tavern spending and loot buy-backs
        public int BossPay;      // the Boss's own share of the wages, to his purse, when he went in person in Boss mode
        public int Tavern;       // what the party spent at the guild's tavern (already in the till)
        public int PotionsUsed, AntidotesUsed;
        public readonly List<Moment> Moments = new List<Moment>();
        public readonly Dictionary<Adventurer, Weapon> Found = new Dictionary<Adventurer, Weapon>();
        public readonly Dictionary<Adventurer, GearItem> FoundArmour = new Dictionary<Adventurer, GearItem>();

        public void Deconstruct(out MissionResult result, out List<Adventurer> defeated) { result = Result; defeated = Defeated; }
    }

    public enum DeedKind { Ascension, Find, Loss, Death }

    // A line on the wall of deeds. Text is display text written by the presentation layer when it happened.
    public class Deed
    {
        public DeedKind Kind;
        public Rank Rank;
        public string Text;
    }

    public partial class Guild
    {
        // ---- Traits ----------------------------------------------------------------------------------------------------
        // The catalogue comes from the narrative data (NarrativeData); adventurers keep only trait ids, so a save never loses
        // them even if the data is missing. Unknown ids are ignored by every rule.
        public NarrativeData Story = NarrativeData.Empty;
        public const int TraitsPerAdventurer = 2;
        public const double TraitSuccessCap = 0.08;   // traits + relationships, on the party's chance, either way
        public const double RelationSuccessCap = 0.03; // the relationships' share of it

        public IEnumerable<Trait> TraitsOf(Adventurer a)
        {
            if (a.Traits == null) yield break;
            foreach (var id in a.Traits)
            {
                var t = Story.Find(id);
                if (t != null) yield return t;
            }
        }

        // Same seed, same traits (for a viewer: a hash of their user id). Never two that exclude each other.
        public List<string> RollTraits(int seed)
        {
            var rng = new Random(seed);
            var chosen = new List<Trait>();
            while (chosen.Count < TraitsPerAdventurer)
            {
                var options = Story.Traits.FindAll(t => !chosen.Contains(t) && !chosen.Exists(c => NarrativeData.Excludes(c, t)));
                if (options.Count == 0) break;
                chosen.Add(options[rng.Next(options.Count)]);
            }
            return chosen.ConvertAll(t => t.Id);
        }

        // Anyone without traits (older saves, or created while the data was missing) gets them from their user id or name.
        public void EnsureTraits()
        {
            if (Story.Traits.Count == 0) return;
            foreach (var a in Adventurers)
                if (a.Traits == null || a.Traits.Count == 0) a.Traits = RollTraits(SaveFormat.StableHash(a.ViewerId ?? a.Name));
        }

        // Each success trait counts when its condition holds; friends and rivals in the party add theirs. Moments says which did.
        public double SuccessModifier(IReadOnlyList<Adventurer> party, Mission m, List<Moment> moments = null)
        {
            double traits = 0, relations = 0;
            foreach (var a in party)
                foreach (var t in TraitsOf(a))
                    if (t.Success != 0 && Applies(t.When, a, party, m))
                    {
                        traits += t.Success / 100;
                        moments?.Add(new Moment(t.Id, a, t.When == "friend" ? Friend(a, party) : null));
                    }
            for (int i = 0; i < party.Count; i++)
                for (int j = i + 1; j < party.Count; j++)
                {
                    int f = Affinity(party[i], party[j]);
                    if (f >= FriendAffinity) { relations += RelationSuccess; moments?.Add(new Moment(Friends, party[i], party[j])); }
                    else if (f <= RivalAffinity) { relations -= RelationSuccess; moments?.Add(new Moment(Rivals, party[i], party[j])); }
                }
            relations = Math.Clamp(relations, -RelationSuccessCap, RelationSuccessCap);
            return Math.Clamp(traits + relations, -TraitSuccessCap, TraitSuccessCap);
        }

        // When a success trait applies. Unknown conditions never do.
        bool Applies(string when, Adventurer a, IReadOnlyList<Adventurer> party, Mission m) => when switch
        {
            null or "" => true,
            "above" => m.Rank > a.Rank,
            "small" => party.Count <= 2,
            "full" => party.Count >= Mission.MaxParty,
            "ascension" => m.IsAscension,
            "friend" => Friend(a, party) != null,
            _ => false,
        };

        Adventurer Friend(Adventurer a, IReadOnlyList<Adventurer> party)
        {
            foreach (var b in party)
                if (b != a && Affinity(a, b) >= FriendAffinity) return b;
            return null;
        }

        // Own traits, a protector in the party and a friend in the party scale the chance of being defeated (and robbed). The first that lowers it
        // is who gets the credit if it saves them.
        (double factor, Moment saver) DefeatFactor(Adventurer a, IReadOnlyList<Adventurer> party)
        {
            double factor = 1;
            Moment saver = null;
            foreach (var t in TraitsOf(a))
            {
                factor *= 1 + t.Defeat;
                if (t.Defeat < 0) saver ??= new Moment(t.Id, a);
            }
            bool friend = false;
            foreach (var b in party)
            {
                if (b == a) continue;
                foreach (var t in TraitsOf(b))
                {
                    factor *= 1 + t.PartyDefeat;
                    if (t.PartyDefeat < 0) saver ??= new Moment(t.Id, b, a);
                }
                if (!friend && Affinity(a, b) >= FriendAffinity)
                {
                    friend = true;
                    factor *= FriendCover;
                    saver ??= new Moment(Cover, b, a);
                }
            }
            return (Math.Max(0, factor), saver);
        }

        // Money trait: part of their pay goes to the guild's own tavern, if it has one.
        void SpendAtTavern(Adventurer a, int share, Outcome o)
        {
            if (BuiltCount(Building.Tavern) == 0) return;
            foreach (var t in TraitsOf(a))
            {
                int spent = (int)(share * Math.Clamp(t.Tavern, 0, 1));
                if (spent <= 0) continue;
                a.Copper -= spent;
                Copper += spent;
                o.Tavern += spent;
                o.Moments.Add(new Moment(t.Id, a));
            }
        }

        // Behaviour: which mission they pick at the counter. Each preference narrows the options only if something is left,
        // so a trait can never leave an adventurer without work. by: the trait that changed the choice, if any.
        // What is left after the traits' fixed preferences is weighed (MissionChoice.cs); why: what really decided it.
        public Mission Choose(Adventurer a, List<Mission> options, Random rng, out MissionReason why)
        {
            var duty = options.FindAll(IsNightDuty); // before any taste: it has to be closed
            if (duty.Count > 0)
            {
                why = new MissionReason(ChoiceReason.Duty);
                return duty[rng.Next(duty.Count)];
            }
            Trait by = null;
            var pool = options;
            foreach (var t in TraitsOf(a))
            {
                if (string.IsNullOrEmpty(t.Prefer)) continue;
                var kept = pool.FindAll(m => Prefers(t.Prefer, a, m, pool));
                if (kept.Count == 0 || kept.Count == pool.Count) continue;
                pool = kept;
                by ??= t;
            }
            var chosen = Weigh(a, pool, rng, out why);
            if (by != null) why = new MissionReason(ChoiceReason.Trait, by);
            return chosen;
        }

        static bool Prefers(string prefer, Adventurer a, Mission m, List<Mission> pool) => prefer switch
        {
            "above" => m.Rank > a.Rank,
            "notAbove" => m.Rank <= a.Rank,
            "notBelow" => m.Rank >= a.Rank,
            "reward" => m.Reward == pool.Max(x => x.Reward),
            _ => true,
        };

        // A preference that shows in the mission (the reckless one out on a mission above their rank) is a moment too.
        void NotePreferences(IReadOnlyList<Adventurer> party, Mission m, Outcome o)
        {
            foreach (var a in party)
                foreach (var t in TraitsOf(a))
                    if (t.Prefer == "above" && m.Rank > a.Rank) o.Moments.Add(new Moment(t.Id, a));
        }

        // Behaviour in the hall: how long they rest between missions, and after the Boss turns their party down.
        public double RestFactor(Adventurer a)
        {
            double f = 1;
            foreach (var t in TraitsOf(a)) f *= 1 + t.Rest;
            return Math.Clamp(f, 0.25, 4);
        }

        public double RejectedRestFactor(Adventurer a)
        {
            double f = 1;
            foreach (var t in TraitsOf(a)) f *= 1 + t.RejectRest;
            return Math.Clamp(f, 1, 5);
        }

        public const double SoloDeathLimit = 0.03;
        public const double BoldSoloDeathLimit = 0.08;
        public const double CautiousSoloDeathLimit = 0.01;

        // Maximum solo death risk an adventurer accepts before looking for a safer dungeon or forming a party.
        // The design calls the cautious trait Cauteloso; the closest existing trait is coward (Cobarde).
        public double SoloDeathLimitFor(Adventurer a)
        {
            if (a?.Traits == null) return SoloDeathLimit;
            double? limit = null;
            foreach (var id in a.Traits)
            {
                double? traitLimit = id switch
                {
                    "coward" => CautiousSoloDeathLimit,
                    "reckless" or "braggart" => BoldSoloDeathLimit,
                    _ => null,
                };
                if (traitLimit.HasValue)
                    limit = limit.HasValue ? Math.Min(limit.Value, traitLimit.Value) : traitLimit.Value;
            }
            return limit ?? SoloDeathLimit;
        }

        // Order: go alone if safe enough; otherwise step down one tier for the safest solo dungeon within the limit; otherwise form a party.
        public Mission PlanSolo(Adventurer a, Mission chosen, IReadOnlyList<Mission> options, out bool alone)
        {
            if (chosen.MinParty > 1)
            {
                alone = false;
                return chosen;
            }
            if (!chosen.IsDungeon)
            {
                alone = true;
                return chosen;
            }
            double limit = SoloDeathLimitFor(a);
            var solo = new[] { a };
            if (Risk(solo, chosen).death <= limit)
            {
                alone = true;
                return chosen;
            }
            Mission safer = null;
            double bestDeath = limit;
            if (options != null)
            {
                foreach (var m in options)
                {
                    if (m == null || !m.IsDungeon || m.IsAscension || (int)m.Rank != (int)chosen.Rank - 1 || !CanAccept(a, m))
                        continue;
                    double death = Risk(solo, m).death;
                    if (death <= limit && (safer == null || death < bestDeath))
                    {
                        safer = m;
                        bestDeath = death;
                    }
                }
            }
            if (safer != null)
            {
                alone = true;
                return safer;
            }
            alone = false;
            return chosen;
        }

        // Hunger in Model.cs is on a 0-100 scale where 100 = sated (NeedsTuning.Full) and 0 = starving: at or below 60
        // (or below 100 copper) the leader still needs the pay when nobody else joins after waiting for one more.
        public const double GoAnywayHunger = 60;
        public const int GoAnywayCopper = 100;

        public static bool GoesAnyway(Adventurer a) => a.Hunger <= GoAnywayHunger || a.Copper < GoAnywayCopper;

        // ---- Boss relationship & solo dungeon company requests -----------------------------------------------------------
        // One relationship per adventurer with the Boss (-MaxBossRelation..MaxBossRelation; positive = likes the Boss).
        // When asked to find company for a solo dungeon request, bold/proud or needy adventurers may resist, and demanding
        // company lowers the relation (more on bold/proud traits, and further if they refuse in anger).
        public const int MaxBossRelation = 100;
        public const double ResistBase = 0.20;
        public const double ResistBoldTrait = 0.40;
        public const double ResistNeed = 0.25;
        public const double ResistCoward = 0.20;
        public const double ResistRelationScale = 400.0;
        public const double ResistMax = 0.90;
        public const double ObeyBase = 0.75;
        public const double ObeyBoldTrait = 0.25;
        public const double ObeyRelationScale = 200.0;
        public const double ObeyMin = 0.10;
        public const double ObeyMax = 0.95;
        public const int DemandRelationDrop = 8;
        public const int DemandRelationDropBold = 16;
        public const int AngerRelationDrop = 6;
        public const int ApproveRelationGain = 1;
        public const int AngryRelation = -40;
        public const double AngryRestSeconds = 120; // real seconds a Game NPC waits before returning to the board after getting angry
        public const int RelationDailyRecovery = 2;

        static bool HasTrait(Adventurer a, string traitId) => a?.Traits != null && a.Traits.Contains(traitId);
        static bool IsBoldOrProud(Adventurer a) => HasTrait(a, "reckless") || HasTrait(a, "braggart") || HasTrait(a, "proud");

        public static int AddBossRelation(Adventurer a, int delta)
        {
            if (a == null) return 0;
            a.BossRelation = Math.Clamp(a.BossRelation + delta, -MaxBossRelation, MaxBossRelation);
            return a.BossRelation;
        }

        public static bool IsAngryAtBoss(Adventurer a) => a != null && a.BossRelation <= AngryRelation;

        public static double ResistCompanyChance(Adventurer a, Mission m)
        {
            if (a == null || m == null || !m.IsDungeon) return 0;
            double chance = ResistBase;
            if (IsBoldOrProud(a)) chance += ResistBoldTrait;
            if (GoesAnyway(a)) chance += ResistNeed;
            if (HasTrait(a, "coward")) chance -= ResistCoward;
            chance -= a.BossRelation / ResistRelationScale;
            return Math.Clamp(chance, 0, ResistMax);
        }

        public static bool RollResistsCompany(Adventurer a, Mission m, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (a == null || m == null || !m.IsDungeon) return false;
            return rng.NextDouble() < ResistCompanyChance(a, m);
        }

        public static double ObeyDemandChance(Adventurer a)
        {
            if (a == null) return ObeyBase;
            double chance = ObeyBase;
            if (IsBoldOrProud(a)) chance -= ObeyBoldTrait;
            chance += a.BossRelation / ObeyRelationScale;
            return Math.Clamp(chance, ObeyMin, ObeyMax);
        }

        public static bool RollObeysDemand(Adventurer a, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            return rng.NextDouble() < ObeyDemandChance(a);
        }

        public static int ApplyDemand(Adventurer a, bool obeyed)
        {
            if (a == null) return 0;
            int drop = IsBoldOrProud(a) ? DemandRelationDropBold : DemandRelationDrop;
            if (!obeyed) drop += AngerRelationDrop;
            return AddBossRelation(a, -drop);
        }

        public static int NoteApproved(Adventurer a) => AddBossRelation(a, ApproveRelationGain);

        static int DriftTowardZero(int value, int step) =>
            value > 0 ? Math.Max(0, value - step) : value < 0 ? Math.Min(0, value + step) : 0;

        // The relation no longer sends anyone away (2026-12-02): at AngryRelation or under it costs happiness each day
        // (UpdateHappiness), and happiness at 0 is the one reason to leave.
        void UpdateBossRelations()
        {
            foreach (var a in Adventurers)
                if (a != null) a.BossRelation = DriftTowardZero(a.BossRelation, RelationDailyRecovery);
        }

        // ---- Relationships -----------------------------------------------------------------------------------------------
        // One affinity per pair, -100..100, changed by sharing missions. Rules read it only at FriendAffinity and RivalAffinity;
        // the narration also notices CloseAffinity, FrictionAffinity and InseparableAffinity.
        public const int MaxAffinity = 100, FriendAffinity = 40, RivalAffinity = -40, CloseAffinity = 20, FrictionAffinity = -20, InseparableAffinity = 75;
        public const double RelationSuccess = 0.01; // per pair of friends (+) or rivals (-) in the party
        public const double FriendCover = 0.75;     // chance of being defeated with a friend in the party
        // Party recruitment: friends first, then neutrals, rivals last, and a rival nearly always says no.
        public const double RivalJoinChance = 0.15;
        public static int RecruitStanding(int affinity) => affinity >= FriendAffinity ? 0 : affinity <= FrictionAffinity ? 2 : 1;
        public static bool RivalJoins(System.Random rng) => rng.NextDouble() < RivalJoinChance;
        // Per shared mission. Clashing traits outweigh a success (the draft's -3 never let a clashing pair become rivals while winning).
        public const int AffinitySuccess = 4, AffinityFailure = 1, AffinityDefeat = -2, AffinityAscension = 10, AffinityLikes = 3, AffinityClashes = -6;
        // Relationship moment kinds (trait ids are the other kind).
        public const string Friends = "friends", Rivals = "rivals", Cover = "cover", NewFriends = "new_friends", NewRivals = "new_rivals",
            Close = "close", Friction = "friction", Inseparable = "inseparable";

        readonly Dictionary<(Adventurer, Adventurer), int> affinity = new Dictionary<(Adventurer, Adventurer), int>();

        public int Affinity(Adventurer a, Adventurer b) => affinity.TryGetValue((a, b), out int f) ? f : 0;

        public void SetAffinity(Adventurer a, Adventurer b, int value)
        {
            if (a == b) return;
            affinity[(a, b)] = affinity[(b, a)] = Math.Clamp(value, -MaxAffinity, MaxAffinity);
        }

        // Every pair with a relationship, once each.
        public IEnumerable<(Adventurer a, Adventurer b, int affinity)> Relations()
        {
            foreach (var pair in affinity)
                if (Adventurers.IndexOf(pair.Key.Item1) < Adventurers.IndexOf(pair.Key.Item2)) yield return (pair.Key.Item1, pair.Key.Item2, pair.Value);
        }

        // Someone left the guild: their relationships go with them.
        public void Forget(Adventurer a)
        {
            var keys = new List<(Adventurer, Adventurer)>();
            foreach (var k in affinity.Keys)
                if (k.Item1 == a || k.Item2 == a) keys.Add(k);
            foreach (var k in keys) affinity.Remove(k);
            couples.RemoveWhere(p => p.Item1 == a || p.Item2 == a);
        }

        (int likes, int clashes) TraitAffinityCounts(Adventurer a, Adventurer b)
        {
            int likes = 0, clashes = 0;
            foreach (var ta in TraitsOf(a))
                foreach (var tb in TraitsOf(b))
                {
                    if (NarrativeData.Likes(ta, tb)) likes++;
                    if (NarrativeData.Clashes(ta, tb)) clashes++;
                }
            return (likes, clashes);
        }

        static string CrossingMoment(int before, int after) =>
            Crossed(before, after, InseparableAffinity) ? Inseparable : Crossed(before, after, FriendAffinity) ? NewFriends
            : Crossed(before, after, CloseAffinity) ? Close : Crossed(-before, -after, -RivalAffinity) ? NewRivals
            : Crossed(-before, -after, -FrictionAffinity) ? Friction : null;

        void Relate(IReadOnlyList<Adventurer> party, Mission m, Outcome o)
        {
            if (o.Result == MissionResult.Partial) return;
            int shared = o.Result == MissionResult.Success ? (m.IsAscension ? AffinityAscension : AffinitySuccess)
                : o.Result == MissionResult.Failure ? AffinityFailure : AffinityDefeat;
            for (int i = 0; i < party.Count; i++)
                for (int j = i + 1; j < party.Count; j++)
                {
                    var (a, b) = (party[i], party[j]);
                    var (likes, clashes) = TraitAffinityCounts(a, b);
                    double speed = AffinitySpeed(a) * AffinitySpeed(b);
                    int before = Affinity(a, b);
                    SetAffinity(a, b, before + (int)Math.Round((shared + likes * AffinityLikes + clashes * AffinityClashes) * speed));
                    string crossed = CrossingMoment(before, Affinity(a, b));
                    if (crossed != null) o.Moments.Add(new Moment(crossed, a, b));
                }
        }

        static bool Crossed(int before, int after, int threshold) => before < threshold && after >= threshold;

        double AffinitySpeed(Adventurer a)
        {
            double f = 1;
            foreach (var t in TraitsOf(a)) f *= 1 + t.Affinity;
            return Math.Clamp(f, 0, 3);
        }

        // ---- Guild rank with the Crown -----------------------------------------------------------------------------------
        // Reputation comes from the record with the Crown; the rank (the guild's charter) rises at each threshold and is never
        // taken away. Placeholders: the 15-minute simulation reaches E.
        public int Reputation;
        public Rank Rank;
        public static readonly int[] RankThresholds = { 0, 40, 150, 450, 1200, 3000, 7000 }; // reputation for F, E, D, C, B, A, S
        public const int ReputationPerTier = 1;   // a job; × DungeonReputation for a dungeon; per tier of the mission (F = 1)
        public const int DungeonReputation = 2, AscensionReputation = 5; // ascension: extra per tier
        public const int FailureReputation = -1, DefeatReputation = -2, RefusedPartyReputation = -1;

        // What the rank unlocks: the top tier of dungeon the Crown entrusts to the guild (jobs and ascensions are never gated),
        // and the size and interest of its loan. At F the loan is the old 500 for 600.
        public Rank MaxDungeonRank => Rank < MaxContractRank ? Rank : MaxContractRank;
        static readonly int[] LoanByRank = { 500, 1000, 2000, 4000, 8000, 16000, 32000 };
        static readonly int[] LoanInterestByRank = { 20, 18, 15, 12, 10, 10, 10 }; // percent of the loan, fixed
        public int Loan => LoanByRank[(int)Rank];
        public int LoanInterest => Kingdoms.ApplyLoanRate(Kingdom, LoanInterestByRank[(int)Rank]);
        public int DebtPerLoan => Loan * (100 + LoanInterest) / 100;
        public int NextRankReputation => Rank == Rank.S ? RankThresholds[(int)Rank.S] : RankThresholds[(int)Rank + 1];

        public static int ReputationFor(Mission m, MissionResult result) => m != null && m.Personal ? 0 : result switch
        {
            MissionResult.Success => ReputationPerTier * ((int)m.Rank + 1) * (m.IsDungeon ? DungeonReputation : 1)
                + (m.IsAscension ? AscensionReputation * ((int)m.Rank + 1) : 0)
                + (m.Stake == RivalStake.CrownSpecial ? SpecialContractReputation : 0),
            MissionResult.Partial => 0,
            MissionResult.Failure => FailureReputation,
            _ => DefeatReputation,
        };

        // Returns true if the guild rose a rank. Reputation never goes below zero.
        public bool Earn(int reputation)
        {
            Reputation = Math.Max(0, Reputation + reputation);
            bool promoted = false;
            while (Rank < Rank.S && Reputation >= RankThresholds[(int)Rank + 1]) { Rank++; promoted = true; }
            return promoted;
        }

        // A party request the Boss turned down or let expire: the Crown notices contracts left waiting.
        public void PartyRefused(IReadOnlyList<Adventurer> party = null, Mission mission = null, bool byBoss = false)
        {
            Earn(RefusedPartyReputation);
            if (party == null) return;
            foreach (var a in party)
            {
                a?.Memories.Add(MemoryKind.RefusedByBoss, Memory.BossId, mission?.Name, Day, Feeling.Grudge, MemoryWeights.RefusedByBoss);
                if (byBoss) NoteRejected(a);
            }
        }

        // ---- Wall of deeds -----------------------------------------------------------------------------------------------
        public readonly List<Deed> Deeds = new List<Deed>();
        public const int MaxDeeds = 40;

        // Only the first ascension to each rank is a deed; the oldest finds and losses make room for new ones.
        public bool Record(DeedKind kind, Rank rank, string text)
        {
            if (kind == DeedKind.Ascension && Deeds.Exists(d => d.Kind == DeedKind.Ascension && d.Rank == rank)) return false;
            Deeds.Add(new Deed { Kind = kind, Rank = rank, Text = text });
            if (Deeds.Count > MaxDeeds)
            {
                int oldest = Deeds.FindIndex(d => d.Kind != DeedKind.Ascension);
                Deeds.RemoveAt(oldest < 0 ? 0 : oldest);
            }
            return true;
        }
    }
}
