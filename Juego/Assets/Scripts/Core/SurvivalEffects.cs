using System;

namespace AdventurersGuild.Core
{
    public enum FoodBuffKind { None, HeartyStew, HunterRoast, ArcaneSoup, GuildFeast }

    public readonly struct FoodBuffSpec
    {
        public readonly FoodBuffKind Kind;
        public readonly float DurationSeconds;
        public readonly float HealthMult;
        public readonly float StrengthMult;
        public readonly float MaxStaminaMult;
        public readonly float StaminaRegenMult;
        public readonly float MaxManaMult;
        public readonly float ManaRegenMult;
        public readonly float CritBonus;
        public readonly string DisplayNameEs;
        public readonly string DisplayNameEn;

        public FoodBuffSpec(FoodBuffKind kind, float durationSeconds, float healthMult = 1f, float strengthMult = 1f,
            float maxStaminaMult = 1f, float staminaRegenMult = 1f, float maxManaMult = 1f, float manaRegenMult = 1f,
            float critBonus = 0f, string displayNameEs = "", string displayNameEn = "")
        {
            Kind = kind;
            DurationSeconds = durationSeconds;
            HealthMult = healthMult;
            StrengthMult = strengthMult;
            MaxStaminaMult = maxStaminaMult;
            StaminaRegenMult = staminaRegenMult;
            MaxManaMult = maxManaMult;
            ManaRegenMult = manaRegenMult;
            CritBonus = critBonus;
            DisplayNameEs = displayNameEs;
            DisplayNameEn = displayNameEn;
        }
    }

    public sealed class FoodBuffState
    {
        public FoodBuffKind Kind { get; private set; }
        public float RemainingSeconds { get; private set; }
        public bool Active => Kind != FoodBuffKind.None && RemainingSeconds > 0f;

        public void Apply(FoodBuffKind kind, float durationSeconds)
        {
            if (kind == FoodBuffKind.None || durationSeconds <= 0f) return;
            Kind = kind;
            RemainingSeconds = durationSeconds;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f || RemainingSeconds <= 0f) return;
            RemainingSeconds = Math.Max(0f, RemainingSeconds - dt);
            if (RemainingSeconds <= 0f) Kind = FoodBuffKind.None;
        }

        public void CopyFrom(FoodBuffState other)
        {
            Kind = other.Kind;
            RemainingSeconds = other.RemainingSeconds;
        }

        public void Clear()
        {
            Kind = FoodBuffKind.None;
            RemainingSeconds = 0f;
        }
    }

    public readonly struct SurvivalSnapshot
    {
        public readonly double Hunger;
        public readonly double Thirst;
        public readonly float MaxHealthMult;
        public readonly float StrengthMult;
        public readonly float MaxStaminaMult;
        public readonly float StaminaRegenMult;
        public readonly float MaxManaMult;
        public readonly float ManaRegenMult;
        public readonly float CritBonus;
        public readonly FoodBuffKind Buff;
        public readonly float BuffRemainingSeconds;

        public bool IsHungry => Hunger < SurvivalTuning.WarningThreshold;
        public bool IsStarving => Hunger <= SurvivalTuning.CriticalThreshold;
        public bool IsThirsty => Thirst < SurvivalTuning.WarningThreshold;
        public bool IsDehydrated => Thirst <= SurvivalTuning.CriticalThreshold;

        public SurvivalSnapshot(double hunger, double thirst, float maxHealthMult, float strengthMult,
            float maxStaminaMult, float staminaRegenMult, float maxManaMult, float manaRegenMult,
            float critBonus, FoodBuffKind buff, float buffRemainingSeconds)
        {
            Hunger = hunger;
            Thirst = thirst;
            MaxHealthMult = maxHealthMult;
            StrengthMult = strengthMult;
            MaxStaminaMult = maxStaminaMult;
            StaminaRegenMult = staminaRegenMult;
            MaxManaMult = maxManaMult;
            ManaRegenMult = manaRegenMult;
            CritBonus = critBonus;
            Buff = buff;
            BuffRemainingSeconds = buffRemainingSeconds;
        }
    }

    public static class SurvivalTuning
    {
        public const double DebuffStartsBelow = 50.0;
        public const double WarningThreshold = 35.0;
        public const double CriticalThreshold = 15.0;

        // Worst-case multipliers at 0 hunger / 0 thirst.
        public const float MinStrengthMult = 0.70f;
        public const float MinMaxManaMult = 0.65f;
        public const float MinManaRegenMult = 0.45f;
        public const float MinMaxStaminaMult = 0.65f;
        public const float MinStaminaRegenMult = 0.45f;

        // Elaborated foods (bread stays basic with no buff).
        public const string StewId = "estofado_aventurero";
        public const string RoastId = "asado_cazador";
        public const string ArcaneSoupId = "sopa_arcana";
        public const string FeastId = "banquete_gremio";

        public const double StewHunger = 65.0;
        public const double RoastHunger = 60.0;
        public const double ArcaneSoupHunger = 50.0;
        public const double ArcaneSoupThirst = 20.0;
        public const double FeastHunger = 90.0;
        public const double FeastThirst = 30.0;
    }

    public static class SurvivalRules
    {
        static readonly FoodBuffSpec NoneSpec = new FoodBuffSpec(FoodBuffKind.None, 0f);

        static readonly FoodBuffSpec[] Specs =
        {
            NoneSpec,
            new FoodBuffSpec(FoodBuffKind.HeartyStew, 180f, healthMult: 1.15f, strengthMult: 1.12f,
                displayNameEs: "Estofado vigorizante", displayNameEn: "Hearty Stew"),
            new FoodBuffSpec(FoodBuffKind.HunterRoast, 180f, staminaRegenMult: 1.20f, critBonus: 0.10f,
                displayNameEs: "Asado del cazador", displayNameEn: "Hunter's Roast"),
            new FoodBuffSpec(FoodBuffKind.ArcaneSoup, 180f, maxManaMult: 1.20f, manaRegenMult: 1.25f,
                displayNameEs: "Sopa arcana", displayNameEn: "Arcane Soup"),
            new FoodBuffSpec(FoodBuffKind.GuildFeast, 240f, strengthMult: 1.12f, maxStaminaMult: 1.15f, maxManaMult: 1.15f,
                displayNameEs: "Banquete del gremio", displayNameEn: "Guild Feast"),
        };

        public static FoodBuffSpec SpecOf(FoodBuffKind kind)
        {
            int idx = (int)kind;
            return idx >= 0 && idx < Specs.Length ? Specs[idx] : NoneSpec;
        }

        public static FoodBuffKind BuffForFood(string itemId) => itemId switch
        {
            SurvivalTuning.StewId => FoodBuffKind.HeartyStew,
            SurvivalTuning.RoastId => FoodBuffKind.HunterRoast,
            SurvivalTuning.ArcaneSoupId => FoodBuffKind.ArcaneSoup,
            SurvivalTuning.FeastId => FoodBuffKind.GuildFeast,
            _ => FoodBuffKind.None, // Bread, apples and raw vegetables grant no buff.
        };

        public static SurvivalSnapshot Evaluate(double hunger, double thirst, FoodBuffState buff = null)
        {
            double h = Math.Clamp(hunger, 0.0, NeedsTuning.Full);
            double t = Math.Clamp(thirst, 0.0, NeedsTuning.Full);

            float hSeverity = h >= SurvivalTuning.DebuffStartsBelow ? 0f : (float)((SurvivalTuning.DebuffStartsBelow - h) / SurvivalTuning.DebuffStartsBelow);
            float tSeverity = t >= SurvivalTuning.DebuffStartsBelow ? 0f : (float)((SurvivalTuning.DebuffStartsBelow - t) / SurvivalTuning.DebuffStartsBelow);

            float str = Lerp(1f, SurvivalTuning.MinStrengthMult, hSeverity);
            float maxMana = Lerp(1f, SurvivalTuning.MinMaxManaMult, hSeverity);
            float manaRegen = Lerp(1f, SurvivalTuning.MinManaRegenMult, hSeverity);
            float maxSta = Lerp(1f, SurvivalTuning.MinMaxStaminaMult, tSeverity);
            float staRegen = Lerp(1f, SurvivalTuning.MinStaminaRegenMult, tSeverity);
            float maxHp = 1f;
            float crit = 0f;

            FoodBuffKind activeKind = FoodBuffKind.None;
            float rem = 0f;
            if (buff != null && buff.Active)
            {
                var spec = SpecOf(buff.Kind);
                activeKind = spec.Kind;
                rem = buff.RemainingSeconds;
                maxHp *= spec.HealthMult;
                str *= spec.StrengthMult;
                maxSta *= spec.MaxStaminaMult;
                staRegen *= spec.StaminaRegenMult;
                maxMana *= spec.MaxManaMult;
                manaRegen *= spec.ManaRegenMult;
                crit += spec.CritBonus;
            }

            return new SurvivalSnapshot(h, t, maxHp, str, maxSta, staRegen, maxMana, manaRegen, crit, activeKind, rem);
        }

        static float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0f, 1f);
    }
}
