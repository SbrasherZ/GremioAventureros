using System;

namespace AdventurersGuild.Core
{
    public static class WeaponActiveTuning
    {
        public const float CooldownSeconds = 24f;

        // 0: Tajo dimensional
        public const float DimensionalRange = 6.0f;
        public const float DimensionalDamageFactor = 1.85f;
        public const float DimensionalHalfAngle = 70f;

        // 1: Hoja llameante
        public const float BlazingRadius = 4.5f;
        public const float BlazingDamageFactor = 1.65f;

        // 2: Juicio celestial
        public const float CelestialRadius = 5.0f;
        public const float CelestialDamageFactor = 1.75f;
        public const float CelestialHealShare = 0.15f;

        // 3: Paso sombrío
        public const float ShadowDashDistance = 5.5f;
        public const float ShadowRange = 3.8f;
        public const float ShadowDamageFactor = 1.55f;
    }

    public readonly struct WeaponActiveSpec
    {
        public readonly int Index;
        public readonly Element Element;
        public readonly float Radius;
        public readonly float DamageFactor;
        public readonly float DashDistance;
        public readonly float HealShare;
        public readonly Status? Inflicts;
        public readonly bool IgnoresGuard;

        public WeaponActiveSpec(int index, Element element, float radius, float damageFactor,
            float dashDistance = 0f, float healShare = 0f, Status? inflicts = null, bool ignoresGuard = false)
        {
            Index = index;
            Element = element;
            Radius = radius;
            DamageFactor = damageFactor;
            DashDistance = dashDistance;
            HealShare = healShare;
            Inflicts = inflicts;
            IgnoresGuard = ignoresGuard;
        }
    }

    public static class WeaponActiveRules
    {
        static readonly WeaponActiveSpec[] Specs =
        {
            new WeaponActiveSpec(0, Element.None, WeaponActiveTuning.DimensionalRange, WeaponActiveTuning.DimensionalDamageFactor, ignoresGuard: true),
            new WeaponActiveSpec(1, Element.Fire, WeaponActiveTuning.BlazingRadius, WeaponActiveTuning.BlazingDamageFactor, inflicts: Status.Burn),
            new WeaponActiveSpec(2, Element.Light, WeaponActiveTuning.CelestialRadius, WeaponActiveTuning.CelestialDamageFactor, healShare: WeaponActiveTuning.CelestialHealShare),
            new WeaponActiveSpec(3, Element.Dark, WeaponActiveTuning.ShadowRange, WeaponActiveTuning.ShadowDamageFactor, dashDistance: WeaponActiveTuning.ShadowDashDistance, inflicts: Status.Curse),
        };

        public static WeaponActiveSpec? ForWeapon(Weapon w)
        {
            if (w?.Active == null) return null;
            int idx = w.Active.Value;
            if (idx < 0 || idx >= Specs.Length) return null;
            return Specs[idx];
        }

        public static string Callout(int index, bool english = false) => index switch
        {
            0 => english ? "DIMENSIONAL SLASH!" : "¡TAJO DIMENSIONAL!",
            1 => english ? "BLAZING BLADE!" : "¡HOJA LLAMEANTE!",
            2 => english ? "CELESTIAL JUDGMENT!" : "¡JUICIO CELESTIAL!",
            3 => english ? "SHADOW STEP!" : "¡PASO SOMBRÍO!",
            _ => "",
        };
    }

    public sealed class WeaponActiveState
    {
        public float CooldownLeft { get; private set; }
        public bool Ready => CooldownLeft <= 0f;
        public float Share => Math.Clamp(1f - CooldownLeft / WeaponActiveTuning.CooldownSeconds, 0f, 1f);

        public void Trigger() => CooldownLeft = WeaponActiveTuning.CooldownSeconds;
        public void Tick(float dt)
        {
            if (dt > 0f && CooldownLeft > 0f)
                CooldownLeft = Math.Max(0f, CooldownLeft - dt);
        }
        public void Reset() => CooldownLeft = 0f;
    }
}
