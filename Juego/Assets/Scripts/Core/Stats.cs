using System;

namespace AdventurersGuild.Core
{
    // The character's seven statistics and what they give (docs/borradores/estadisticas.md, recommended scheme). A value of
    // ReferenceStat in every stat at level 1 gives exactly today's arena numbers (health 100, vigor 100, potency 1...).
    // There is no Agility: the quick step and getting up come from Dexterity (Quickness, Agility).
    public static class StatTuning
    {
        // ---- Points ----
        public const int StatStart = 1, CreationPoints = 20, PointsPerLevel = 2;
        public const int StatCapBase = 10, StatCapMax = 99;      // no stat above StatCapBase + level, nor StatCapMax
        public const int MinLevel = 1, MaxLevel = Adventurer.HeroLevel;
        public const float SoftCapFrom = 50, SoftCapRate = 0.5f; // each point over SoftCapFrom is worth SoftCapRate
        public const int ReferenceStat = 10;                     // the arena's average adventurer

        // ---- Resources ----
        // In code, the stamina pool stays named Vigor (attacks, dodge, sprint, block, shield bash); on screen it is "resistencia".
        public const float HealthBase = 70, HealthPerCon = 3, HealthPerLevel = 1;
        public const float StaminaBase = 100, StaminaPerLevel = 1;
        public const float ManaBase = 150, ManaPerInt = 2, ManaPerLevel = 1.5f;
        public const float ManaRegenCombatBase = 0.5f, ManaRegenCombatPerWis = 0.02f;
        public const float ManaRegenIdleBase = 2f, ManaRegenIdlePerWis = 0.05f;

        // ---- Damage and critical hits ----
        public const float PotencyBase = 0.7f, PotencyPerPoint = 0.03f;
        public const float CritBase = 0.05f, CritPerLuck = 0.002f, CritCap = 0.4f;
        public const float CritMultBase = 1.5f, CritMultPerPoint = 0.005f; // by Dexterity (physical) or Intelligence (magic)

        // ---- Movement and defence ----
        public const float AttackSpeedBase = 0.97f, AttackSpeedPerDex = 0.003f; // the total keeps CombatTuning.MaxAttackSpeed
        public const float DrawSpeedPerDex = 0.005f; // author's trial value; 0.004 is the other candidate
        public const float StrengthRelief = 0.01f, StrengthReliefMax = 0.30f;   // of the gear's weight (FeltKg)
        public const float DodgeVigorBase = 1.03f, DodgeVigorPerDex = 0.003f;   // also the get-up time's factor (Quickness)
        public const float DodgeInvulnBase = 0.23f, DodgeInvulnPerDex = 0.001f, DodgeInvulnMax = 0.30f;
        public const float BlockVigorBase = 1.05f, BlockVigorPerStr = 0.005f;
        // Dexterity's agility (not in the draft): the quick step's distance, × (base + per × E(DES)), capped.
        public const float AgilityBase = 0.97f, AgilityPerDex = 0.003f, AgilityMax = 1.15f;
        // The run's own Dexterity factor (StatRules.RunDexterity): RunDexMin at Dexterity 1, rising about 1.7 % a point at first
        // and ever less after (half the way by ~14 points, 95 % by ~60), toward RunDexMax.
        public const float RunDexMin = 0.85f, RunDexMax = 1.2f, RunDexScale = 20;
        public const float CarryBase = 30, CarryPerStr = 1.5f; // kg
        public const float StatusResistK = 150;                // duration cut = E / (E + K)

        // ---- Suggested builds: each class's shares of its points, largest first (draft §4) ----
        public static readonly (Stat stat, float share)[][] ClassShares = // AdventurerClass order
        {
            new[] { (Stat.Strength, 0.50f), (Stat.Constitution, 0.35f), (Stat.Dexterity, 0.15f) },     // Warrior
            new[] { (Stat.Constitution, 0.50f), (Stat.Strength, 0.35f), (Stat.Wisdom, 0.15f) },        // Knight
            new[] { (Stat.Dexterity, 0.50f), (Stat.Constitution, 0.30f), (Stat.Strength, 0.20f) },     // Brawler
            new[] { (Stat.Dexterity, 0.50f), (Stat.Luck, 0.30f), (Stat.Constitution, 0.20f) },         // Thief
            new[] { (Stat.Dexterity, 0.55f), (Stat.Constitution, 0.25f), (Stat.Luck, 0.20f) },         // Marksman
            new[] { (Stat.Intelligence, 0.55f), (Stat.Constitution, 0.25f), (Stat.Wisdom, 0.20f) },    // Sorcerer
            new[] { (Stat.Intelligence, 0.45f), (Stat.Constitution, 0.35f), (Stat.Wisdom, 0.20f) },    // Warlock
            new[] { (Stat.Wisdom, 0.55f), (Stat.Constitution, 0.30f), (Stat.Intelligence, 0.15f) },    // Healer
        };
    }

    // One character's statistics at a level. Spend and Refund keep it within the rules; Reference() is outside them on purpose.
    public sealed class StatBlock
    {
        public static readonly int Count = Enum.GetValues(typeof(Stat)).Length;
        readonly int[] values = new int[Count];
        public int Level { get; private set; }

        public StatBlock(int level = StatTuning.MinLevel)
        {
            Level = Math.Clamp(level, StatTuning.MinLevel, StatTuning.MaxLevel);
            Reset();
        }

        // Today's arena: level 1 and every stat at ReferenceStat (more points than the rules give at level 1).
        public static StatBlock Reference()
        {
            var b = new StatBlock();
            for (int i = 0; i < Count; i++) b.values[i] = StatTuning.ReferenceStat;
            return b;
        }

        public int this[Stat s] => values[(int)s];
        public float E(Stat s) => StatRules.Effective(values[(int)s]);

        public int Spent { get { int n = 0; foreach (int v in values) n += v - StatTuning.StatStart; return n; } }
        public int Unspent => StatRules.PointsAt(Level) - Spent;
        public int Cap => StatRules.CapAt(Level);

        public bool Legal
        {
            get
            {
                foreach (int v in values) if (v < StatTuning.StatStart || v > Cap) return false;
                return Spent <= StatRules.PointsAt(Level);
            }
        }

        public bool CanSpend(Stat s) => Unspent > 0 && values[(int)s] < Cap;
        public bool Spend(Stat s) { if (!CanSpend(s)) return false; values[(int)s]++; return true; }
        public bool CanRefund(Stat s) => values[(int)s] > StatTuning.StatStart;
        public bool Refund(Stat s) { if (!CanRefund(s)) return false; values[(int)s]--; return true; }
        public void Reset() { for (int i = 0; i < Count; i++) values[i] = StatTuning.StatStart; }

        // A new level keeps the stats while they stay legal; otherwise it starts over.
        public void SetLevel(int level)
        {
            Level = Math.Clamp(level, StatTuning.MinLevel, StatTuning.MaxLevel);
            if (!Legal) Reset();
        }

        // Unchecked: for the suggested builds and the balance tests (Legal says whether the result is).
        public void Set(Stat s, int value) => values[(int)s] = value;

        public StatBlock Copy()
        {
            var b = new StatBlock(Level);
            Array.Copy(values, b.values, Count);
            return b;
        }
    }

    // Every number a character's stats give. E(X): the effective value (Effective).
    public static class StatRules
    {
        public static int PointsAt(int level) => StatTuning.CreationPoints + StatTuning.PointsPerLevel * (Math.Max(1, level) - 1);
        public static int CapAt(int level) => Math.Min(StatTuning.StatCapMax, StatTuning.StatCapBase + level);

        public static float Effective(int value) =>
            value <= StatTuning.SoftCapFrom ? value : StatTuning.SoftCapFrom + (value - StatTuning.SoftCapFrom) * StatTuning.SoftCapRate;

        // ---- Resources ----
        public static float MaxHealth(StatBlock b) =>
            StatTuning.HealthBase + StatTuning.HealthPerCon * b.E(Stat.Constitution) + StatTuning.HealthPerLevel * (b.Level - 1);
        public static float MaxStamina(StatBlock b) =>
            StatTuning.StaminaBase + StatTuning.StaminaPerLevel * (b.Level - 1);
        public static float MaxMana(StatBlock b) =>
            StatTuning.ManaBase + StatTuning.ManaPerInt * b.E(Stat.Intelligence) + StatTuning.ManaPerLevel * (b.Level - 1);
        public static float ManaRegen(StatBlock b, bool inCombat) => inCombat
            ? StatTuning.ManaRegenCombatBase + StatTuning.ManaRegenCombatPerWis * b.E(Stat.Wisdom)
            : StatTuning.ManaRegenIdleBase + StatTuning.ManaRegenIdlePerWis * b.E(Stat.Wisdom);

        // ---- Damage ----
        public static float Potency(float effective) => StatTuning.PotencyBase + StatTuning.PotencyPerPoint * effective;
        // A weapon's blows scale with its type's stat (WeaponTraits.Stat).
        public static float Potency(StatBlock b, Weapon w) => Potency(b.E(w.Traits.Stat));
        public static float Potency(StatBlock b, Stat stat) => Potency(b.E(stat));
        // Healing scales like damage, using Wisdom for the Healer.
        public static float HealFactor(StatBlock b, bool crit = false, float critMultFactor = 1, float critMultBonus = 0) =>
            Potency(b, Stat.Wisdom) * (crit ? CritMultiplier(b, true, critMultFactor, critMultBonus) : 1);

        public static float CritChance(StatBlock b, float bonus = 0) =>
            Math.Min(StatTuning.CritCap, StatTuning.CritBase + StatTuning.CritPerLuck * b.E(Stat.Luck) + bonus);
        // bonus: the hidden-stat sheet's flat addition (StatSheet, HiddenStat.CritMultiplier), after the passive factor.
        public static float CritMultiplier(StatBlock b, bool magic, float factor = 1, float bonus = 0) =>
            (StatTuning.CritMultBase + StatTuning.CritMultPerPoint * b.E(magic ? Stat.Intelligence : Stat.Dexterity)) * factor + bonus;
        // The average gain per blow from critical hits.
        public static float CritFactor(StatBlock b, bool magic) => 1 + CritChance(b) * (CritMultiplier(b, magic) - 1);
        public static bool RollCrit(StatBlock b, Random rng, bool force = false, float bonus = 0) =>
            force || rng.NextDouble() < CritChance(b, bonus);

        // What a blow of weapon w is multiplied by: its stat's potency (omitted when potency is false, e.g. a focus's basic attack), and the critical multiplier if it crits.
        public static float DamageFactor(StatBlock b, Weapon w, bool crit, float critMultFactor = 1, bool potency = true, float critMultBonus = 0) =>
            (potency ? Potency(b, w) : 1) * (crit ? CritMultiplier(b, w.Traits.Damage == DamageKind.Magic, critMultFactor, critMultBonus) : 1);

        // ---- Movement and defence ----
        // Physical attacks only: a spell's pace is the focus's.
        public static float AttackSpeedFactor(StatBlock b) => StatTuning.AttackSpeedBase + StatTuning.AttackSpeedPerDex * b.E(Stat.Dexterity);
        // The kg of gear it feels running and stepping: Strength over the reference carries StrengthRelief of it a point, up to
        // StrengthReliefMax. Never the weight in a shove (CombatRules.PlayerKg).
        public static float FeltKg(StatBlock b, float gearKg) =>
            gearKg * (1 - Math.Clamp(StatTuning.StrengthRelief * (b.E(Stat.Strength) - StatTuning.ReferenceStat), 0f, StatTuning.StrengthReliefMax));

        // How fast a bow or crossbow is drawn (CombatRules.DrawTime): Dexterity weighs more here than on a swing.
        public static float DrawSpeedFactor(StatBlock b) => StatTuning.AttackSpeedBase + StatTuning.DrawSpeedPerDex * b.E(Stat.Dexterity);
        // The quick step's vigor and the time to get up after a knockdown: × this.
        public static float Quickness(StatBlock b) => StatTuning.DodgeVigorBase - StatTuning.DodgeVigorPerDex * b.E(Stat.Dexterity);
        // Dodge invulnerability in seconds: Dexterity up to DodgeInvulnMax, plus any passive bonus (Desliz).
        public static float DodgeInvulnerable(StatBlock b, float bonus = 0) =>
            Math.Min(StatTuning.DodgeInvulnMax, StatTuning.DodgeInvulnBase + StatTuning.DodgeInvulnPerDex * b.E(Stat.Dexterity)) + Math.Max(0f, bonus);
        // The quick step's distance and the run's speed: × this.
        public static float Agility(StatBlock b) =>
            Math.Min(StatTuning.AgilityMax, StatTuning.AgilityBase + StatTuning.AgilityPerDex * b.E(Stat.Dexterity));
        // Running speed's Dexterity factor: weighs far more than the step's Agility, with diminishing returns (CombatRules.RunFactor).
        public static float RunDexterity(StatBlock b) =>
            StatTuning.RunDexMin + (StatTuning.RunDexMax - StatTuning.RunDexMin)
            * (1 - (float)Math.Exp(-(b.E(Stat.Dexterity) - StatTuning.StatStart) / StatTuning.RunDexScale));
        public static float BlockVigorFactor(StatBlock b) => StatTuning.BlockVigorBase - StatTuning.BlockVigorPerStr * b.E(Stat.Strength);
        public static float CarryCapacity(StatBlock b) => StatTuning.CarryBase + StatTuning.CarryPerStr * b.E(Stat.Strength);

        // The shove contest's inputs (CombatRules.Push, ShoveRatio): Strength pushes, Constitution stands firm.
        public static float Push(StatBlock b) => b.E(Stat.Strength);
        public static float Poise(StatBlock b) => b.E(Stat.Constitution);

        // Share of a status's duration taken off. Burn, poison, bleed: Constitution; chill, shock, slow and curse (control/affliction): Constitution and Wisdom.
        public static float StatusResist(StatBlock b, Status s)
        {
            float e = s is Status.Burn or Status.Poison or Status.Bleed ? b.E(Stat.Constitution)
                : (b.E(Stat.Constitution) + b.E(Stat.Wisdom)) / 2;
            return e / (e + StatTuning.StatusResistK);
        }

        // ---- Suggested builds ----
        // A class's typical build at a level: its points split by ClassShares, each stat within the level's cap. What a capped stat
        // cannot take goes in equal parts to the class's other stats; the rounding remainders go by largest fraction, ties to
        // the larger share.
        const double Rounding = 1e-6; // float shares: 0.55f × 20 is not quite 11, and a tie must stay a tie
        public static StatBlock Suggested(AdventurerClass c, int level)
        {
            var shares = StatTuning.ClassShares[(int)c];
            int n = shares.Length, points = PointsAt(level), room = CapAt(level) - StatTuning.StatStart;
            var want = new double[n];
            var capped = new bool[n];
            for (int i = 0; i < n; i++) want[i] = points * shares[i].share;
            for (bool again = true; again;)
            {
                again = false;
                double overflow = 0;
                int free = 0;
                for (int i = 0; i < n; i++)
                {
                    if (!capped[i] && want[i] > room) { overflow += want[i] - room; want[i] = room; capped[i] = true; again = true; }
                    if (!capped[i]) free++;
                }
                if (free == 0) break;
                for (int i = 0; i < n; i++) if (!capped[i]) want[i] += overflow / free;
            }
            var b = new StatBlock(level);
            int given = 0;
            var got = new int[n];
            for (int i = 0; i < n; i++) { got[i] = (int)Math.Floor(want[i] + Rounding); given += got[i]; }
            while (given < points)
            {
                int best = -1;
                for (int i = 0; i < n; i++)
                    if (got[i] < room && (best < 0 || want[i] - got[i] > want[best] - got[best] + Rounding)) best = i;
                if (best < 0) break;
                got[best]++;
                given++;
            }
            for (int i = 0; i < n; i++) b.Set(shares[i].stat, StatTuning.StatStart + got[i]);
            return b;
        }
    }

    // Player armour defence tuning (docs/borradores/estadisticas_y_danio.md section 4).
    public static class DefenceTuning
    {
        public const float K = 100f;          // fixed denominator constant: reduction = D / (D + K)
        public const float TierFactor = 1.4f; // each metal tier multiplies defence by this
        public const float Cap = 0.9f;        // maximum armour damage reduction (90 %)
        public const int MaxTier = 6;         // tiers 0..6: bronze, iron, steel, mithril, orichalcum, lunar, adamantite

        // Complete set defence at tier 0 (bronze), in Armour enum order: Cloth, Leather, Mail, Plate.
        public static readonly (float physical, float magical)[] SetBase =
        {
            (20f, 20f), // Cloth (light)
            (36f, 14f), // Leather (light)
            (46f, 11f), // Mail (medium)
            (56f, 8f),  // Plate (heavy)
        };
    }

    // Percentage damage reduction with diminishing returns, physical and magical separately (docs/borradores/estadisticas_y_danio.md section 4).
    public static class DefenceRules
    {
        public static float Defence(Armour armour, int tier, bool magical, float quality = 1f)
        {
            int t = Math.Clamp(tier, 0, DefenceTuning.MaxTier);
            var set = DefenceTuning.SetBase[(int)armour];
            float baseValue = magical ? set.magical : set.physical;
            return baseValue * (float)Math.Pow(DefenceTuning.TierFactor, t) * quality;
        }

        public static float Reduction(float defence)
        {
            if (defence <= 0f) return 0f;
            return Math.Min(DefenceTuning.Cap, defence / (defence + DefenceTuning.K));
        }

        public static float Reduction(Armour armour, int tier, bool magical, float quality = 1f) =>
            Reduction(Defence(armour, tier, magical, quality));
    }
}
