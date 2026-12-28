using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Balance numbers of the one measure both sides of a contract share (MissionPower).
    public static class PowerTuning
    {
        public const float UnarmedDamage = 4;       // a fist on the weapon damage scale (a common weapon deals 6-14)
        public const double HealerSupport = 0.15;   // a healer adds this share of the others' power
        public const double PotionHealth = ConsumableTuning.MinorHealthShare; // a carried potion is that much more health in a dungeon
        public const double RatioExponent = 2;      // chance = r^k / (1 + r^k), r = party power / threat: even power is a coin toss
        public const double MinChance = 0.05, MaxChance = 0.95;
        // Odds go with the square of the ratio, so this step in power makes a rank worth Guild.RankScale in odds.
        public static readonly double RankStep = Math.Sqrt(Guild.RankScale);
        public const double EncounterShare = 0.26;  // share of the summed enemy power that counts: they come a room at a time
        public const int ThreatSeeds = 8;           // dungeon plans averaged for a dungeon's threat
        public const double JobThreatShare = 0.27;  // a job with no enemy list, as a share of its rank's average dungeon
        public const double GatherThreatShare = 0.15; // the same for a gathering trip, and the floor of any errand
        public const int ReferenceWeaponDamage = 10; // the common weapon of the reference adventurer the rank step is measured on
    }

    // Party power against mission threat, both from the numbers combat uses. Guild.SuccessChance is Chance(Party, Threat):
    // the roll and the counter's appraisal read the same function, so what is shown is what happens.
    public static class MissionPower
    {
        // sqrt(health x damage per blow): twice the health or twice the damage is the same gain.
        static double Rating(double health, double blow) => Math.Sqrt(Math.Max(0, health) * Math.Max(0, blow));

        static Stat MainStat(AdventurerClass c) =>
            c == AdventurerClass.Knight ? Stat.Strength : StatTuning.ClassShares[(int)c][0].stat;

        static double Rating(AdventurerClass c, int level, Weapon main, Weapon off, double healthFactor = 1)
        {
            var stats = StatRules.Suggested(c, level);
            var lead = main ?? off;
            double damage = (main?.Damage ?? 0) + Guild.OffHandShare * (off?.Damage ?? 0);
            // Fists hit with the class's own stat; a weapon with its type's. A poor weapon in the wrong hands is never worse than fists.
            double blow = PowerTuning.UnarmedDamage * StatRules.Potency(stats, MainStat(c)) * StatRules.CritFactor(stats, false);
            if (lead != null && damage > 0)
                blow = Math.Max(blow, damage * StatRules.Potency(stats, lead.Traits.Stat) * StatRules.CritFactor(stats, lead.Traits.Damage == DamageKind.Magic));
            return Rating(StatRules.MaxHealth(stats) * healthFactor, blow);
        }

        // Worn armour is that much more health: what is left of a blow after its reduction (empty slots: none).
        // shortcut: physical defence only, most enemies hit with steel; weigh magic in when whole dungeons of casters exist.
        public static double Member(Adventurer a, bool dungeon = false)
        {
            if (a == null) return 0;
            double health = (dungeon && a.Potions > 0 ? 1 + PowerTuning.PotionHealth : 1)
                / (1 - DefenceRules.Reduction(WornArmour.Defence(a.Armour, false)));
            double power = Rating(a.Class, a.Level, a.MainHand, a.OffHand, health)
                * Math.Pow(PowerTuning.RankStep, (int)a.Rank);
            return a.IsStarving ? power * NeedsTuning.StarvingPower : power;
        }

        public static double Party(IReadOnlyList<Adventurer> party, Mission m = null)
        {
            if (party == null) return 0;
            double power = 0, healers = 0;
            bool dungeon = m != null && m.IsDungeon;
            foreach (var a in party)
            {
                double p = Member(a, dungeon);
                power += p;
                if (a != null && a.Class == AdventurerClass.Healer) healers = Math.Max(healers, p);
            }
            // One healer's support counts, on everyone but itself.
            return healers > 0 ? power + PowerTuning.HealerSupport * (power - healers) : power;
        }

        public static double Enemy(EnemySpec e)
        {
            if (e == null) return 0;
            double sum = 0;
            int blows = 0;
            foreach (var combo in e.Combos)
                foreach (var step in combo)
                    if (step.Damage > 0) { sum += step.Damage; blows++; }
            return blows == 0 ? 0 : Rating(e.MaxHealth, sum / blows * e.DamageFactor);
        }

        static readonly ConcurrentDictionary<int, double> dungeonThreat = new ConcurrentDictionary<int, double>();
        static readonly PartyProfile ReferenceParty = new PartyProfile
        {
            Count = DungeonTuning.ReferenceParty, Melee = DungeonTuning.ReferenceParty, AverageLevel = 1,
            Preparedness = DungeonTuning.EmptyPartyPreparedness,
        };

        // The enemies DungeonDirector puts in a rank F dungeon of this difficulty (to the hundredth), averaged over ThreatSeeds plans.
        // shortcut: there are no enemy specs above rank F yet, so higher ranks are this dungeon times RankFactor.
        public static double DungeonEnemies(double difficulty)
        {
            int key = (int)Math.Round(difficulty * 100);
            return dungeonThreat.GetOrAdd(key, k =>
            {
                var mission = new Mission("", Rank.F, true, 0, k / 100.0);
                double sum = 0;
                for (int seed = 1; seed <= PowerTuning.ThreatSeeds; seed++)
                    foreach (var room in DungeonDirector.Plan(mission, ReferenceParty, seed).Rooms)
                        foreach (var e in room.Enemies) sum += Enemy(e);
                return sum / PowerTuning.ThreatSeeds * PowerTuning.EncounterShare;
            });
        }

        // A rank's contract is to a fresh adventurer of that rank what a rank F one is to a fresh rank F adventurer.
        public static double RankFactor(Rank rank) => RankFactors[(int)rank];

        static readonly double[] RankFactors = BuildRankFactors();
        static double[] BuildRankFactors()
        {
            var weapon = new Weapon { Type = WeaponType.Sword, Damage = PowerTuning.ReferenceWeaponDamage };
            double Fresh(Rank r) => Rating(AdventurerClass.Warrior, Adventurer.MinLevel(r), weapon, null);
            var factors = new double[(int)Rank.S + 1];
            for (int r = 0; r < factors.Length; r++)
                factors[r] = Math.Pow(PowerTuning.RankStep, r) * Fresh((Rank)r) / Fresh(Rank.F);
            return factors;
        }

        // partySize only matters to an ascension, whose difficulty is for a full party.
        public static double Threat(Mission m, int partySize = Mission.MaxParty)
        {
            if (m == null || m.Personal) return 0;
            double threat;
            if (m.IsDungeon)
                threat = DungeonEnemies(m.Difficulty) * (m.IsAscension ? (double)partySize / Mission.MaxParty : 1);
            else
            {
                double share = m.Gathers != null || m.Errand != null ? PowerTuning.GatherThreatShare : PowerTuning.JobThreatShare;
                threat = share * DungeonEnemies(1) * m.Difficulty;
                if (m.Errand != null)
                {
                    double enemies = 0;
                    foreach (var (spec, _) in ErrandEncounters.Specs(m.Errand, m.Errand.Seed)) enemies += Enemy(spec);
                    threat = Math.Max(threat, enemies * PowerTuning.EncounterShare);
                }
            }
            return threat * RankFactor(m.Rank) * (m.Night ? Guild.NightDanger(m.NightFoe) : 1) * (m.BloodMoon ? CalendarRules.BloodMoonDifficulty : 1);
        }

        public static double Chance(double power, double threat)
        {
            if (threat <= 0) return PowerTuning.MaxChance;
            double odds = Math.Pow(Math.Max(0, power) / threat, PowerTuning.RatioExponent);
            return Math.Clamp(odds / (1 + odds), PowerTuning.MinChance, PowerTuning.MaxChance);
        }

        // The threat a chance means for a power (the inverse of Chance): what the counter shows after an appraisal.
        public static double ThreatFor(double power, double chance)
        {
            double c = Math.Clamp(chance, 0.01, 0.99);
            return power * Math.Pow((1 - c) / c, 1 / PowerTuning.RatioExponent);
        }
    }
}
