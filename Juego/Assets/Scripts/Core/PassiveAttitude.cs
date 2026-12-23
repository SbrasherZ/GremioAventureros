using System;

namespace AdventurersGuild.Core
{
    public enum PassiveAttitudeKind { Idle, Sleep, Patrol, Eat, Chatter }

    public static class PassiveAttitudeTuning
    {
        public const float SleepSightFactor = 0.25f;
        public const float SleepHearingFactor = 0.65f;
        public const float EatSightFactor = 0.55f;
        public const float ChatterSightFactor = 0.60f;

        public const float PatrolSpeedFactor = 0.42f;
        public const float PatrolRadiusMin = 2.5f;
        public const float PatrolRadiusMax = 4.5f;
        public const float PatrolPauseMin = 2.0f;
        public const float PatrolPauseMax = 4.0f;
        public const float PatrolArrivalRadius = 0.45f;

        public const float EatHeadDownMin = 4.0f;
        public const float EatHeadDownMax = 7.0f;
        public const float EatLookUpMin = 2.0f;
        public const float EatLookUpMax = 3.5f;

        public const float ChatterMaxRange = 4.0f;
    }

    // Pure rules for out-of-combat enemy passive attitudes (sleep, patrol, eat, chatter) that give stealth tactical value.
    public static class PassiveAttitudeRules
    {
        public static PassiveAttitudeKind Pick(Species species, bool isBandit, bool isBoss, bool hasNearbyMate, Random rng)
        {
            if (rng == null) return PassiveAttitudeKind.Idle;
            if (isBoss) return PassiveAttitudeKind.Idle;

            if (isBandit)
            {
                int roll = rng.Next(100);
                if (hasNearbyMate && roll < 35) return PassiveAttitudeKind.Chatter;
                if (roll < 70) return PassiveAttitudeKind.Patrol;
                return PassiveAttitudeKind.Idle;
            }

            switch (species)
            {
                case Species.Goblin:
                {
                    int roll = rng.Next(100);
                    if (hasNearbyMate && roll < 30) return PassiveAttitudeKind.Chatter;
                    if (roll < 55) return PassiveAttitudeKind.Patrol;
                    if (roll < 75) return PassiveAttitudeKind.Eat;
                    if (roll < 90) return PassiveAttitudeKind.Sleep;
                    return PassiveAttitudeKind.Idle;
                }
                case Species.Wolf:
                {
                    int roll = rng.Next(100);
                    if (roll < 35) return PassiveAttitudeKind.Sleep;
                    if (roll < 65) return PassiveAttitudeKind.Patrol;
                    if (roll < 85) return PassiveAttitudeKind.Eat;
                    return PassiveAttitudeKind.Idle;
                }
                case Species.Bear:
                {
                    int roll = rng.Next(100);
                    if (roll < 45) return PassiveAttitudeKind.Sleep;
                    if (roll < 80) return PassiveAttitudeKind.Eat;
                    return PassiveAttitudeKind.Idle;
                }
                case Species.Slime:
                    return rng.Next(100) < 50 ? PassiveAttitudeKind.Eat : PassiveAttitudeKind.Idle;
                default:
                    return rng.Next(100) < 40 ? PassiveAttitudeKind.Patrol : PassiveAttitudeKind.Idle;
            }
        }

        public static float SightFactor(PassiveAttitudeKind kind) => kind switch
        {
            PassiveAttitudeKind.Sleep => PassiveAttitudeTuning.SleepSightFactor,
            PassiveAttitudeKind.Eat => PassiveAttitudeTuning.EatSightFactor,
            PassiveAttitudeKind.Chatter => PassiveAttitudeTuning.ChatterSightFactor,
            _ => 1f,
        };

        public static float HearingFactor(PassiveAttitudeKind kind) => kind switch
        {
            PassiveAttitudeKind.Sleep => PassiveAttitudeTuning.SleepHearingFactor,
            _ => 1f,
        };
    }
}
