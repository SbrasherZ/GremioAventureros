using System;

namespace AdventurersGuild.Core
{
    public enum TrapKind { SpikePlate, PoisonDart, FrostRune, FireVent }

    public static class TrapTuning
    {
        public const float BaseDetectRadius = 2.6f;
        public const float ScoutDetectBonus = 2.0f; // Thief / Marksman
        public const float LuckDetectPerPoint = 0.08f;
        public const float TriggerRadius = 1.15f;
        public const int DisarmXpBase = 25;
        public const int DisarmCopperBase = 15;
    }

    public sealed class TrapState
    {
        public readonly TrapKind Kind;
        public bool Armed = true;
        public bool Detected;
        public bool Disarmed;

        public TrapState(TrapKind kind) { Kind = kind; }
    }

    public readonly struct TrapTriggerResult
    {
        public readonly float Damage;
        public readonly Status? StatusInflicted;
        public readonly Element Element;
        public TrapTriggerResult(float damage, Status? statusInflicted, Element element)
        {
            Damage = damage;
            StatusInflicted = statusInflicted;
            Element = element;
        }
    }

    public static class TrapRules
    {
        static readonly TrapKind[] All = (TrapKind[])Enum.GetValues(typeof(TrapKind));

        public static TrapKind Roll(int seed, int index)
        {
            var rng = new Random(unchecked(seed * 73856093 ^ index * 19349663));
            return All[rng.Next(All.Length)];
        }

        public static float DetectRadius(AdventurerClass cls, int luck) =>
            TrapTuning.BaseDetectRadius
            + (cls is AdventurerClass.Thief or AdventurerClass.Marksman ? TrapTuning.ScoutDetectBonus : 0f)
            + Math.Max(0, luck - 10) * TrapTuning.LuckDetectPerPoint;

        public static TrapTriggerResult Trigger(TrapState state, Rank rank = Rank.F)
        {
            if (state == null || !state.Armed || state.Disarmed) return default;
            state.Armed = false;
            float scale = 1f + (int)rank * 0.25f;
            return state.Kind switch
            {
                TrapKind.SpikePlate => new TrapTriggerResult(16f * scale, Status.Bleed, Element.None),
                TrapKind.PoisonDart => new TrapTriggerResult(10f * scale, Status.Poison, Element.Nature),
                TrapKind.FrostRune => new TrapTriggerResult(12f * scale, Status.Chill, Element.Ice),
                TrapKind.FireVent => new TrapTriggerResult(18f * scale, Status.Burn, Element.Fire),
                _ => default,
            };
        }

        public static (int xp, int copper) Disarm(TrapState state, Rank rank = Rank.F)
        {
            if (state == null || !state.Armed || state.Disarmed) return (0, 0);
            state.Armed = false;
            state.Disarmed = true;
            int mult = 1 + (int)rank;
            return (TrapTuning.DisarmXpBase * mult, TrapTuning.DisarmCopperBase * mult);
        }

        public static string Name(TrapKind kind, bool english = false) => kind switch
        {
            TrapKind.SpikePlate => english ? "Spike Plate" : "Placa de Pinchos",
            TrapKind.PoisonDart => english ? "Poison Dart" : "Dardo Venenoso",
            TrapKind.FrostRune => english ? "Frost Rune" : "Runa de Escarcha",
            TrapKind.FireVent => english ? "Fire Vent" : "Respiradero Ígneo",
            _ => "",
        };
    }
}
