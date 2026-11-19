using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Guild rules. No Unity: must be able to run on a headless server.
    // All randomness comes in through the Random passed in, so the server controls it.
    // Traits, relationships, the guild's own rank and its wall of deeds live in Guild.Story.cs.
    public partial class Guild
    {
        public int Copper;
        public int ResourceValue; // loose value of resources from before they had names (older saves); sold with the stock (Guild.Town.cs)
        public int Debt;
        public readonly List<Adventurer> Adventurers = new List<Adventurer>();
        public readonly List<Mission> Board = new List<Mission>();
        internal readonly int[] built = new int[5]; // per Building; internal: SaveFormat reads and restores it

        public static int Cost(Building b) => b switch
        {
            Building.Table => 50,
            Building.MissionBoard => 150,
            Building.AppraisalCrystal => 300,
            Building.DisplayCase => 200, // shortcut: placeholder price
            _ => 400, // Tavern
        };

        public int BuiltCount(Building b) => built[(int)b];

        public bool Build(Building b)
        {
            if (Copper < Cost(b)) return false;
            Copper -= Cost(b);
            built[(int)b]++;
            return true;
        }

        // Purchases with no rule effect (decoration): paid from the till, never into the red.
        public bool Spend(int copper)
        {
            if (copper < 0 || Copper < copper) return false;
            Copper -= copper;
            return true;
        }

        // What each building contributes.
        public int Capacity => 8 + 2 * BuiltCount(Building.Table);
        public double RewardMultiplier => 1 + 0.2 * BuiltCount(Building.MissionBoard);
        public double Precision => Math.Min(1, 0.5 + 0.15 * BuiltCount(Building.AppraisalCrystal));
        public double Commission => Math.Min(0.4, 0.2 + 0.05 * BuiltCount(Building.Tavern));

        // Any mission accepts its own rank, one below and one above. An ascension, only those ready to ascend from its rank.
        public bool CanAccept(Adventurer a, Mission m) =>
            m.IsAscension ? a.CanAscend && a.Rank == m.Rank : Math.Abs((int)a.Rank - (int)m.Rank) <= 1;

        // What the receptionist says about the difficulty within the tier: 0 low, 1 average, 2 high.
        // precision 0..1: chance of being right; if wrong, says one of the other two.
        public int EstimateDifficulty(Mission m, double precision, Random rng)
        {
            int actual = Math.Clamp((int)((m.Difficulty - Mission.MinDifficulty) / (Mission.MaxDifficulty - Mission.MinDifficulty) * 3), 0, 2);
            return rng.NextDouble() < precision ? actual : (actual + 1 + rng.Next(2)) % 3;
        }

        public static double SuccessChance(Adventurer a, Mission m) =>
            Math.Clamp(0.7 + 0.2 * ((int)a.Rank - (int)m.Rank) + 0.05 * a.Gear - (m.Night ? NightJobPenalty : 0), 0.05, 0.95);

        // Dungeon calibration (same rank, difficulty 1, members at the reference level): 1 unarmed ≈ 20 %, 4 unarmed ≈ 59 %,
        // 4 with a 12-damage sword ≈ 89 %.
        public const double RankScale = 5;        // each rank is worth five of the previous one: two ranks up is nearly impossible
        public const double DamagePerUnit = 8;    // every 8 weapon damage adds what the unarmed member is worth
        public const double SuccessPerUnit = 0.2; // chance of an unarmed member against a dungeon of their rank
        public const double DefeatPerRank = 0.5;  // on failure, chance of losing gear per rank the mission is above them
        // Level inside the rank moves power: the middle level of the tier (8th of 15, 5th of S's 10) is the rank's power, ×1;
        // the top level ×1.56 in every tier (as with the old 10-level tiers, so the ascension calibration holds); a fresh one
        // ×0.64 in a 15-level tier (×0.70 in S). The top of a rank is clearly stronger than a fresh one and still weaker than
        // a fresh one of the next rank (×3.2).
        public static int ReferenceLevelInTier(Rank rank) => (Adventurer.TierSize(rank) + 1) / 2;
        public const double TopLevelShare = 0.5 * 5 / 9; // share of a rank the top level adds over the reference one

        public static double Power(Adventurer a)
        {
            int reference = ReferenceLevelInTier(a.Rank);
            double levels = a.LevelInTier - reference;
            return Math.Pow(RankScale, (int)a.Rank + TopLevelShare * levels / (Adventurer.TierSize(a.Rank) - reference))
                * (1 + WieldedDamage(a) / DamagePerUnit);
        }

        // shortcut: provisional share until combat exists; a second weapon (or a shield, or a focus) helps but is not a second main hand.
        public const double OffHandShare = 0.5;
        public static double WieldedDamage(Adventurer a) => (a.MainHand?.Damage ?? 0) + OffHandShare * (a.OffHand?.Damage ?? 0);

        // Ascension: difficulty for a full party, above any normal dungeon of the tier (0.8-1.3), and scaled to the members who go:
        // they are all at the same rank and top level, so headcount is their unarmed power; weapons stay out so they tilt the odds.
        // Unarmed, any size: ≈ 56 %; everyone with a 12-damage sword ≈ 87 %.
        public const double AscensionDifficulty = 1.7;
        public const int AscensionCooldownMissions = 3; // after failing, missions each member must finish before retrying

        // Each unit of power equal to the difficulty has SuccessPerUnit to clear it, as independent rolls.
        public static double SuccessChance(IReadOnlyList<Adventurer> party, Mission m)
        {
            double power = 0;
            foreach (var a in party) power += Power(a);
            double difficulty = Math.Pow(RankScale, (int)m.Rank) * m.Difficulty * (m.IsAscension ? (double)party.Count / Mission.MaxParty : 1)
                * (m.Night ? NightDifficulty : 1);
            return Math.Clamp(1 - Math.Pow(1 - SuccessPerUnit, power / difficulty), 0.05, 0.95);
        }

        // Per member, not split: full for a mission of their rank, half one below, one and a half one above.
        public const int ExperiencePerRank = 50;
        static readonly double[] ExperienceByRelativeTier = { 0.5, 1, 1.5 };

        public static int ExperienceFor(Adventurer a, Mission m) =>
            (int)(ExperiencePerRank * ((int)a.Rank + 1) * ExperienceByRelativeTier[Math.Clamp((int)m.Rank - (int)a.Rank + 1, 0, 2)]);

        // Authorizing is free: it only validates the rank and takes the mission off the board.
        public bool Authorize(Adventurer a, Mission m)
        {
            if (!CanAccept(a, m)) return false;
            Board.Remove(m);
            return true;
        }

        // Only for missions already authorized with Authorize. A dungeon is resolved as a party of one.
        public MissionResult Resolve(Adventurer a, Mission m, Random rng) => ResolveAlone(a, m, rng).Result;

        // The same, with everything the mission report needs (see Outcome).
        public Outcome ResolveAlone(Adventurer a, Mission m, Random rng)
        {
            if (m.IsDungeon) return Resolve(new[] { a }, m, rng);
            if (!CanAccept(a, m)) throw new InvalidOperationException("Rank not allowed for this mission");
            return Run(new[] { a }, m, SuccessChance(a, m), rng);
        }

        // Party dungeon. On failure, each member rolls their defeat separately; Defeat if any of them suffered it.
        // An ascension raises every member one rank on success; on failure nobody ascends and each waits the cooldown.
        public Outcome Resolve(IReadOnlyList<Adventurer> party, Mission m, Random rng)
        {
            if (!m.IsDungeon || party.Count < m.MinParty || party.Count > Mission.MaxParty) throw new InvalidOperationException("Invalid party for this mission");
            foreach (var a in party)
                if (!CanAccept(a, m)) throw new InvalidOperationException("Rank not allowed for this mission");
            return Run(party, m, SuccessChance(party, m), rng);
        }

        // Traits and relationships nudge the chance by at most TraitSuccessCap; the random draws are the same as without them.
        Outcome Run(IReadOnlyList<Adventurer> party, Mission m, double baseChance, Random rng)
        {
            var o = new Outcome();
            o.Modifier = SuccessModifier(party, m, o.Moments);
            o.Chance = Math.Clamp(baseChance + o.Modifier, 0.05, 0.95);
            double roll = rng.NextDouble();
            bool success = roll < o.Chance;
            o.Decisive = success != roll < baseChance;
            foreach (var a in party) Finished(a);
            if (success)
            {
                Pay(party, m, o);
                if (m.IsAscension) foreach (var a in party) a.Ascend();
            }
            else
                foreach (var a in party)
                {
                    if (m.IsAscension) a.AscensionCooldown = AscensionCooldownMissions;
                    if (Defeat(a, party, m, rng, o)) o.Defeated.Add(a);
                }
            o.Result = success ? MissionResult.Success : o.Defeated.Count > 0 ? MissionResult.Defeat : MissionResult.Failure;
            RecordOutcome(party, m, o);
            return o;
        }

        // Settles a Boss-led outing: reuses Pay, DistributeLoot, relationship, preference and reputation rules.
        // Fallen companions still receive their reward share on victory, but get no experience or loot roll; loss loses no gear.
        public Outcome SettleOuting(Outing outing, bool won, IReadOnlyList<Adventurer> fallen, Random rng)
        {
            if (outing == null) throw new ArgumentNullException(nameof(outing));
            if (outing.Mission == null || outing.Party == null || outing.Party.Length != OutingTuning.PartySize)
                throw new InvalidOperationException("Invalid outing");
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            var party = outing.Party;
            var m = outing.Mission;
            var o = new Outcome();
            foreach (var a in party) Finished(a);

            bool IsFallen(Adventurer a)
            {
                if (fallen == null) return false;
                for (int i = 0; i < fallen.Count; i++)
                    if (ReferenceEquals(fallen[i], a)) return true;
                return false;
            }

            if (won)
            {
                o.Result = MissionResult.Success;
                Pay(party, m, o, a => !IsFallen(a));
                foreach (var a in party)
                {
                    if (IsFallen(a)) continue;
                    var weapon = DistributeLoot(a, m, rng, o);
                    if (weapon != null) o.Found[a] = weapon;
                }
            }
            else
            {
                o.Result = MissionResult.Failure;
            }

            RecordOutcome(party, m, o);
            return o;
        }

        // Applies the haul brought back from a won Boss-led outing: copper to the till, resources to stock, and weapons to storage.
        // A lost or abandoned outing applies nothing.
        public void ApplyOutingHaul(OutingHaul haul, bool won)
        {
            if (!won || haul == null) return;
            if (haul.Copper > 0) Copper += haul.Copper;
            foreach (var pair in haul.Resources)
                if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0)
                    Add(Stock, pair.Key, pair.Value);
            foreach (var w in haul.Weapons)
                if (w != null) Storage.Add(w);
        }

        public const double CoreRewardShare = 0.5; // the Crown pays this share of the mission's wages for a delivered core

        public static int CorePayment(Mission m) => (int)(m.Reward * CoreRewardShare);

        // The Crown's own payment for the dungeon core brought back from a won outing; goes straight to the till.
        public int PayForCore(OutingHaul haul, Mission m, bool won)
        {
            if (!won || haul == null || !haul.HasCore || m == null) return 0;
            int paid = CorePayment(m);
            Copper += paid;
            return paid;
        }

        void RecordOutcome(IReadOnlyList<Adventurer> party, Mission m, Outcome o)
        {
            NotePreferences(party, m, o);
            Relate(party, m, o);
            o.Reputation = ReputationFor(m, o.Result);
            Earn(o.Reputation);
        }

        static void Finished(Adventurer a) { if (a.AscensionCooldown > 0) a.AscensionCooldown--; }

        // The Crown pays the contract (reward + Commission); the reward is split evenly and the guild keeps the rest.
        void Pay(IReadOnlyList<Adventurer> party, Mission m, Outcome o, Func<Adventurer, bool> getsExperience = null)
        {
            int contract = (int)Math.Round(m.Reward * (1 + Commission));
            // The debt withholding is at most half the guild's share: adventurers are paid in full and the till does not go down.
            int collected = CollectFromCrown(contract, (contract - m.Reward) / 2);
            Copper -= m.Reward;
            o.Profit = collected - m.Reward;
            for (int i = 0; i < party.Count; i++)
            {
                int share = m.Reward / party.Count + (i < m.Reward % party.Count ? 1 : 0);
                party[i].Copper += share;
                if (getsExperience == null || getsExperience(party[i]))
                    party[i].GainExperience(ExperienceFor(party[i], m));
                SpendAtTavern(party[i], share, o);
            }
        }

        // Only a mission above their rank can cost them their gear, and more so the higher it is. Traits and a friend in the party
        // scale that chance; when the scaling is what kept their gear, the outcome says who saved them.
        bool Defeat(Adventurer a, IReadOnlyList<Adventurer> party, Mission m, Random rng, Outcome o)
        {
            double chance = DefeatPerRank * ((int)m.Rank - (int)a.Rank);
            double roll = rng.NextDouble();
            var (factor, saver) = DefeatFactor(a, party);
            if (roll >= chance * factor)
            {
                if (roll < chance && saver != null) { saver.Decisive = true; o.Moments.Add(saver); }
                return false;
            }
            a.Gear = 0;
            a.MainHand = a.OffHand = null;
            return true;
        }

        public const int AppraisalCost = 25;
        public readonly List<Weapon> Storage = new List<Weapon>();

        // After a successful mission: a weapon of one of their class's families may drop (better rarity at higher rank).
        // The adventurer keeps the best pair of hands they can wield out of what they hold and the find, and sells the rest
        // to the guild at 30 % of its value.
        // Loot traits: more chance of a drop, or extra rarity rolls; outcome, when given, hears when they came into play.
        public Weapon DistributeLoot(Adventurer a, Mission m, Random rng, Outcome o = null)
        {
            double extraChance = 0;
            int baseRolls = (int)m.Rank / 2 + 1, extraRolls = 0;
            foreach (var t in TraitsOf(a)) { extraChance += t.Loot / 100; extraRolls += Math.Max(0, t.LootRolls); }
            if (rng.NextDouble() >= Math.Clamp(0.5 + extraChance, 0, 1)) return null;
            var families = ClassWeapons.Of(a.Class);
            Weapon found = null;
            int bestRoll = 0;
            for (int i = 0; i < baseRolls + extraRolls; i++)
            {
                var family = families[rng.Next(families.Count)];
                var candidate = WeaponGenerator.Generate(family, rng.Next());
                if (found == null || candidate.Rarity > found.Rarity) { found = candidate; bestRoll = i; }
            }
            if (o != null)
                foreach (var t in TraitsOf(a))
                    if (t.Loot > 0 || (t.LootRolls > 0 && bestRoll >= baseRolls)) o.Moments.Add(new Moment(t.Id, a));

            var held = new[] { a.MainHand, a.OffHand, found };
            var (main, off) = BestHands(a, held);
            if (main != a.MainHand || off != a.OffHand) a.Equip(main, off);
            foreach (var leftover in held)
            {
                if (leftover == null || leftover == main || leftover == off) continue;
                int payment = leftover.EstimatedValue * 3 / 10;
                if (Copper >= payment) { Copper -= payment; a.Copper += payment; Storage.Add(leftover); }
            }
            return found;
        }

        // What they hold now stays unless another valid pair is strictly better by WieldedDamage. Weapons outside their class's
        // families count for nothing, so an old sword in a sorcerer's hand gives way to the first staff or wand.
        static (Weapon main, Weapon off) BestHands(Adventurer a, Weapon[] pool)
        {
            double Score(Weapon main, Weapon off) =>
                (main != null && a.CanWield(main) ? main.Damage : 0) + OffHandShare * (off != null && a.CanWield(off) ? off.Damage : 0);
            var best = (a.MainHand, a.OffHand);
            double bestScore = Score(a.MainHand, a.OffHand);
            var options = new List<Weapon>(pool) { null }; // an empty hand is always an option
            foreach (var main in options)
                foreach (var off in options)
                {
                    var (m, o) = (main != null && a.CanWield(main) ? main : null, off != null && a.CanWield(off) ? off : null);
                    if ((m == null && o == null) || (m != null && m == o) || !Adventurer.CanHold(m, o)) continue;
                    if (Score(m, o) > bestScore) { best = (m, o); bestScore = Score(m, o); }
                }
            return best;
        }

        // The appraiser charges and gives an approximate value; the maximum error goes down with the guild's precision.
        public bool Appraise(Weapon s, Random rng)
        {
            if (s.AppraisedValue != null || Copper < AppraisalCost) return false;
            Copper -= AppraisalCost;
            double error = (1 - Precision) * 0.5 * (rng.NextDouble() * 2 - 1);
            s.AppraisedValue = (int)(s.EstimatedValue * (1 + error));
            return true;
        }

        // Unappraised, the merchant pays half; appraised, 90 % of the real value.
        public int Sell(Weapon s)
        {
            if (!Storage.Remove(s)) return 0;
            int payment = s.EstimatedValue * (s.AppraisedValue != null ? 9 : 5) / 10;
            Copper += payment;
            return payment;
        }

        // The Crown pays amount; with debt it withholds 25 % (no more than withholdingCap) until it is paid off.
        int CollectFromCrown(int amount, int withholdingCap)
        {
            int withheld = Math.Min(Debt, Math.Min(amount / 4, withholdingCap));
            Debt -= withheld;
            Copper += amount - withheld;
            return amount - withheld;
        }

        // One loan at a time; its size and interest come with the guild's rank (LoanByRank in Guild.Story.cs).
        public bool TakeLoan()
        {
            if (Debt > 0) return false;
            Copper += Loan;
            Debt = DebtPerLoan;
            return true;
        }
    }
}
