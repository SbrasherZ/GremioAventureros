using System;

namespace AdventurersGuild.Core
{
    public enum Awareness { Calm, Suspicious, Alert }

    public enum AlarmCall { None, Shout, Howl }

    public enum MoveNoise { Still, Sneaking, Walking, Running, Fighting }

    /// <summary>
    /// Balance numbers for enemy senses, noise propagation, and stealth.
    /// </summary>
    public static class SenseTuning
    {
        public const float PericiaScaleMin = 0.85f;
        public const float PericiaScaleMax = 1.15f;

        // MoveNoise order: Still, Sneaking, Walking, Running, Fighting (metres).
        public static readonly float[] MoveNoiseRadii = { 0f, 2.5f, 7f, 16f, 26f };
        public const float ArmourNoiseBase = 0.6f;
        public const float ArmourNoiseWeight = 0.4f;
        public const float RockDampening = 0.5f;

        public const float EdgeSight = 0.25f;
        public const float FarSight = 0.3f;
        public const float CrouchSight = 0.5f;
        public const float DarkSightFactor = 0.35f;

        public const float SightGain = 1.6f;
        public const float SoundGain = 0.9f;
        public const float CalmDecay = 0.12f;
        public const float SuspectAt = 0.4f;
        public const float CalmAt = 0.20f;
        public const float AlertAt = 1f;
        public const float AlarmSuspicion = 0.6f; // minimum level set by an alarm call so the listener can investigate before decaying

        // Search-then-give-up-but-stay-wary behaviour comes later.
        public const bool AlertNeverEnds = true;

        public const float SuspiciousSpeed = 0.5f;
        public const float SneakSpeedFactor = 0.5f;
        public const float FightingNoiseWindow = 1.5f;
    }

    /// <summary>
    /// Per-species sensory parameters.
    /// </summary>
    public sealed class SenseProfile
    {
        public readonly Species Species;
        public readonly float SightRange;
        public readonly float SightHalfAngle;
        public readonly float ScanArc;
        public readonly float ScanPeriod;
        public readonly float HearingFactor;
        public readonly float SmellFactor; // stored, unused for now
        public readonly AlarmCall CallsOthers;
        public readonly float CallRange;

        public SenseProfile(Species species, float sightRange, float sightHalfAngle, float scanArc, float scanPeriod,
            float hearingFactor, float smellFactor, AlarmCall callsOthers, float callRange)
        {
            Species = species;
            SightRange = sightRange;
            SightHalfAngle = sightHalfAngle;
            ScanArc = scanArc;
            ScanPeriod = scanPeriod;
            HearingFactor = hearingFactor;
            SmellFactor = smellFactor;
            CallsOthers = callsOthers;
            CallRange = callRange;
        }
    }

    /// <summary>
    /// Named sensory profiles indexed by Species.
    /// </summary>
    public static class SenseCatalog
    {
        static readonly SenseProfile[] Table = // Species order: Slime, Goblin, Wolf, HobgoblinChief, Deer, Boar, Rabbit, WildSheep, Bear
        {
            new SenseProfile(Species.Slime, 5f, 180f, 0f, 0f, 0.6f, 0f, AlarmCall.None, 0f),
            new SenseProfile(Species.Goblin, 24f, 55f, 70f, 5f, 1.0f, 0.2f, AlarmCall.Shout, 18f),
            new SenseProfile(Species.Wolf, 16f, 50f, 40f, 4f, 1.8f, 2.0f, AlarmCall.Howl, 40f),
            new SenseProfile(Species.HobgoblinChief, 26f, 55f, 70f, 5f, 1.0f, 0.2f, AlarmCall.Shout, 25f),
            new SenseProfile(Species.Deer, 26f, 75f, 80f, 3.5f, 1.6f, 1.2f, AlarmCall.None, 0f),
            new SenseProfile(Species.Boar, 14f, 50f, 45f, 4.5f, 1.1f, 1.5f, AlarmCall.None, 0f),
            new SenseProfile(Species.Rabbit, 10f, 85f, 90f, 3.0f, 1.8f, 0.6f, AlarmCall.None, 0f),
            new SenseProfile(Species.WildSheep, 16f, 70f, 60f, 4.5f, 1.0f, 0.5f, AlarmCall.None, 0f),
            new SenseProfile(Species.Bear, 14f, 50f, 40f, 5f, 1.3f, 1.8f, AlarmCall.None, 0f),
            new SenseProfile(Species.Skeleton, 22f, 65f, 60f, 4.5f, 0.8f, 0f, AlarmCall.None, 0f),
            new SenseProfile(Species.Zombie, 16f, 55f, 50f, 4.0f, 0.9f, 1.2f, AlarmCall.None, 0f),
            new SenseProfile(Species.Specter, 26f, 110f, 90f, 6.0f, 1.2f, 0f, AlarmCall.None, 0f),
        };

        public static SenseProfile Of(Species s) => Table[(int)s];
    }

    /// <summary>
    /// Pure rules for noise radii from movement, fighting, and rock dampening.
    /// </summary>
    public static class NoiseRules
    {
        public static float Radius(MoveNoise move, float armourNoise = 1f, float carried = 0f)
        {
            // carried: smell input from food in the pack, ignored today.
            _ = carried;
            float baseRadius = SenseTuning.MoveNoiseRadii[(int)move];
            // armourNoise: light armour 0, medium 0.3, heavy 1 when armour exists; applied only to movement noise.
            if (move is MoveNoise.Sneaking or MoveNoise.Walking or MoveNoise.Running)
                return baseRadius * (SenseTuning.ArmourNoiseBase + SenseTuning.ArmourNoiseWeight * armourNoise);
            return baseRadius;
        }

        public static float EffectiveRadius(float radius, bool clearLine) =>
            clearLine ? radius : radius * SenseTuning.RockDampening;
    }

    /// <summary>
    /// Pure sight, hearing, and calm scanning calculations.
    /// </summary>
    public static class SenseRules
    {
        public static float PericiaScale(int pericia)
        {
            int p = Math.Clamp(pericia, 1, 100);
            return SenseTuning.PericiaScaleMin + (SenseTuning.PericiaScaleMax - SenseTuning.PericiaScaleMin) * (p - 1) / 99f;
        }

        public static float EffectiveSightRange(SenseProfile profile, int pericia) =>
            profile.SightRange * PericiaScale(pericia);

        public static float EffectiveHearing(SenseProfile profile, int pericia) =>
            profile.HearingFactor * PericiaScale(pericia);

        public static float ScanOffset(SenseProfile profile, float time)
        {
            if (profile.ScanArc <= 0f || profile.ScanPeriod <= 0f) return 0f;
            return (float)Math.Sin(2.0 * Math.PI * time / profile.ScanPeriod) * (profile.ScanArc * 0.5f);
        }

        public static float SightStimulus(SenseProfile profile, int pericia, float distance, float angleDeg, bool clearLine, bool sneaking, float light = 1f)
        {
            // light: 1 when the target carries a lit torch or stands within a light, DarkSightFactor in darkness.
            float range = EffectiveSightRange(profile, pericia);
            if (!clearLine || range <= 0f || distance > range || angleDeg > profile.SightHalfAngle) return 0f;

            // A creature that feels all around (half angle 180: no eyes, no facing) notices equally well from any side.
            float angleT = profile.SightHalfAngle > 0f && profile.SightHalfAngle < 180f ? Math.Clamp(angleDeg / profile.SightHalfAngle, 0f, 1f) : 0f;
            float angleFactor = 1f - (1f - SenseTuning.EdgeSight) * angleT;
            float distT = Math.Clamp(distance / range, 0f, 1f);
            float distFactor = 1f - (1f - SenseTuning.FarSight) * distT;
            return angleFactor * distFactor * (sneaking ? SenseTuning.CrouchSight : 1f) * light;
        }

        public static float SoundStimulus(SenseProfile profile, int pericia, float noiseRadius, float distance, bool clearLine)
        {
            // Keen ears hear farther: the hearing factor stretches the radius the noise reaches, not only how loud it seems.
            float effectiveRadius = NoiseRules.EffectiveRadius(noiseRadius, clearLine) * EffectiveHearing(profile, pericia);
            if (effectiveRadius <= 0f || distance >= effectiveRadius) return 0f;
            return 1f - Math.Clamp(distance / effectiveRadius, 0f, 1f);
        }
    }

    /// <summary>
    /// Per-enemy alertness tracker (0..1) driving Calm, Suspicious, and Alert states.
    /// </summary>
    public sealed class Alertness
    {
        public float Level { get; private set; }
        public Awareness Awareness { get; private set; }
        public bool HasLastKnownIntruder { get; private set; }
        public (float X, float Z) LastKnownIntruder { get; private set; }

        public Awareness Tick(float dt, float sightStimulus, float soundStimulus)
        {
            if (Awareness == Awareness.Alert && SenseTuning.AlertNeverEnds)
            {
                Level = SenseTuning.AlertAt;
                return Awareness;
            }
            if (dt <= 0f) return Awareness;

            float sight = Math.Max(0f, sightStimulus);
            float sound = Math.Max(0f, soundStimulus);
            if (sight <= 0f && sound <= 0f)
                Level = Math.Max(0f, Level - SenseTuning.CalmDecay * dt);
            else
                Level = Math.Min(SenseTuning.AlertAt, Level + (sight * SenseTuning.SightGain + sound * SenseTuning.SoundGain) * dt);

            if (Level >= SenseTuning.AlertAt)
            {
                Level = SenseTuning.AlertAt;
                Awareness = Awareness.Alert;
            }
            else if (Level >= SenseTuning.SuspectAt || (Awareness == Awareness.Suspicious && Level > SenseTuning.CalmAt))
            {
                Awareness = Awareness.Suspicious;
            }
            else
            {
                Awareness = Awareness.Calm;
                HasLastKnownIntruder = false;
            }
            return Awareness;
        }

        public void OnHurt()
        {
            Level = SenseTuning.AlertAt;
            Awareness = Awareness.Alert;
        }

        public void HearAlarm(float intruderX = 0f, float intruderZ = 0f, bool immediateAlert = false)
        {
            HasLastKnownIntruder = true;
            LastKnownIntruder = (intruderX, intruderZ);
            if (immediateAlert || (Awareness == Awareness.Alert && SenseTuning.AlertNeverEnds))
            {
                OnHurt();
                return;
            }
            Level = Math.Max(Level, SenseTuning.AlarmSuspicion);
            Awareness = Awareness.Suspicious;
        }

        public void Reset()
        {
            Level = 0f;
            Awareness = Awareness.Calm;
            HasLastKnownIntruder = false;
            LastKnownIntruder = default;
        }
    }
}
