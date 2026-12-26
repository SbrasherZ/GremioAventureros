using System;

namespace AdventurersGuild.Core
{
    public enum ElementalReactionKind
    {
        None,
        Melt,
        Overload,
        Superconduct,
        ToxicIgnition,
        CursedHemorrhage,
        SacredPurge,
        PermafrostBind,
    }

    public static class ElementalReactionTuning
    {
        public const float TargetCooldownSeconds = 1.25f;

        // Melt (Fire + Chill): high single-target burst, consumes Chill.
        public const float MeltBonusDamageShare = 0.50f; // +50% (1.5x total)

        // Overload (Fire + Shock): explosive AoE + heavy poise break, consumes Shock.
        public const float OverloadAoERadius = 3.5f;
        public const float OverloadBonusDamageShare = 0.65f;
        public const float OverloadPoiseBreak = 35f;

        // Superconduct (Ice + Shock): wide AoE + physical defence shred.
        public const float SuperconductAoERadius = 4.0f;
        public const float SuperconductBonusDamageShare = 0.45f;
        public const float SuperconductDefenceShredSeconds = 8f;
        public const float SuperconductDefenceShredShare = 0.25f;

        // Toxic Ignition (Fire + Poison): detonates poison stacks in AoE, consumes Poison.
        public const float ToxicIgnitionAoERadius = 3.0f;
        public const float ToxicIgnitionPerStackDamage = 14f;

        // Cursed Hemorrhage (Curse + Bleed): heavy bleed burst + lifesteal.
        public const float CursedHemorrhageBonusShare = 0.50f;
        public const float CursedHemorrhageLifestealShare = 0.15f;

        // Sacred Purge (Light + Curse or Poison): cleanses dark/poison and smites.
        public const float SacredPurgeBonusShare = 0.35f;

        // Permafrost Bind (Nature + Chill): roots/slows heavily and empowers next heavy hit.
        public const float PermafrostSlowSeconds = 4.0f;
        public const float PermafrostNextHeavyBonusShare = 0.30f;
    }

    public readonly struct ElementalReactionResult
    {
        public readonly ElementalReactionKind Kind;
        public readonly float BonusDamage;
        public readonly float AoERadius;
        public readonly float AoEDamage;
        public readonly float PoiseBreak;
        public readonly float DefenceShredSeconds;
        public readonly float DefenceShredShare;
        public readonly float LifestealShare;
        public readonly float SlowSeconds;
        public readonly float NextHeavyBonusShare;
        public readonly Status? ConsumedStatus;
        public readonly bool IsReaction => Kind != ElementalReactionKind.None;

        public ElementalReactionResult(
            ElementalReactionKind kind,
            float bonusDamage = 0f,
            float aoERadius = 0f,
            float aoEDamage = 0f,
            float poiseBreak = 0f,
            float defenceShredSeconds = 0f,
            float defenceShredShare = 0f,
            float lifestealShare = 0f,
            float slowSeconds = 0f,
            float nextHeavyBonusShare = 0f,
            Status? consumedStatus = null)
        {
            Kind = kind;
            BonusDamage = bonusDamage;
            AoERadius = aoERadius;
            AoEDamage = aoEDamage;
            PoiseBreak = poiseBreak;
            DefenceShredSeconds = defenceShredSeconds;
            DefenceShredShare = defenceShredShare;
            LifestealShare = lifestealShare;
            SlowSeconds = slowSeconds;
            NextHeavyBonusShare = nextHeavyBonusShare;
            ConsumedStatus = consumedStatus;
        }

        public static ElementalReactionResult None => default;
    }

    public static class ElementalReactionRules
    {
        public static ElementalReactionResult Resolve(
            Element incomingElement,
            Status? incomingStatus,
            StatusSet targetStatuses,
            float baseDamage)
        {
            if (targetStatuses == null || baseDamage <= 0f) return ElementalReactionResult.None;

            bool hasChill = targetStatuses.Has(Status.Chill);
            bool hasShock = targetStatuses.Has(Status.Shock);
            bool hasPoison = targetStatuses.Has(Status.Poison);
            bool hasBleed = targetStatuses.Has(Status.Bleed);
            bool hasCurse = targetStatuses.Has(Status.Curse);
            bool hasBurn = targetStatuses.Has(Status.Burn);
            int poisonStacks = Math.Max(0, targetStatuses.Stacks(Status.Poison));

            bool isFire = incomingElement == Element.Fire || incomingStatus == Status.Burn;
            bool isIce = incomingElement == Element.Ice || incomingStatus == Status.Chill;
            bool isLightning = incomingElement == Element.Lightning || incomingStatus == Status.Shock;
            bool isLight = incomingElement == Element.Light;
            bool isDark = incomingElement == Element.Dark || incomingStatus == Status.Curse;
            bool isNature = incomingElement == Element.Nature || incomingStatus == Status.Poison;
            bool isBleed = incomingStatus == Status.Bleed;

            // Priority order: highest tactical impact first.
            if (isFire && hasPoison)
            {
                float blast = ElementalReactionTuning.ToxicIgnitionPerStackDamage * Math.Max(1, poisonStacks);
                return new ElementalReactionResult(
                    ElementalReactionKind.ToxicIgnition,
                    bonusDamage: blast,
                    aoERadius: ElementalReactionTuning.ToxicIgnitionAoERadius,
                    aoEDamage: blast,
                    poiseBreak: ElementalReactionTuning.OverloadPoiseBreak * 0.6f,
                    consumedStatus: Status.Poison);
            }

            if (isFire && hasShock || (isLightning && hasBurn))
            {
                float blast = baseDamage * ElementalReactionTuning.OverloadBonusDamageShare;
                return new ElementalReactionResult(
                    ElementalReactionKind.Overload,
                    bonusDamage: blast,
                    aoERadius: ElementalReactionTuning.OverloadAoERadius,
                    aoEDamage: blast,
                    poiseBreak: ElementalReactionTuning.OverloadPoiseBreak,
                    consumedStatus: isFire ? Status.Shock : Status.Burn);
            }

            if ((isFire && hasChill) || (isIce && hasBurn))
            {
                return new ElementalReactionResult(
                    ElementalReactionKind.Melt,
                    bonusDamage: baseDamage * ElementalReactionTuning.MeltBonusDamageShare,
                    consumedStatus: isFire ? Status.Chill : Status.Burn);
            }

            if ((isIce && hasShock) || (isLightning && hasChill))
            {
                float blast = baseDamage * ElementalReactionTuning.SuperconductBonusDamageShare;
                return new ElementalReactionResult(
                    ElementalReactionKind.Superconduct,
                    bonusDamage: blast,
                    aoERadius: ElementalReactionTuning.SuperconductAoERadius,
                    aoEDamage: blast,
                    defenceShredSeconds: ElementalReactionTuning.SuperconductDefenceShredSeconds,
                    defenceShredShare: ElementalReactionTuning.SuperconductDefenceShredShare,
                    consumedStatus: isIce ? Status.Shock : Status.Chill);
            }

            if ((isDark && hasBleed) || (isBleed && hasCurse))
            {
                return new ElementalReactionResult(
                    ElementalReactionKind.CursedHemorrhage,
                    bonusDamage: baseDamage * ElementalReactionTuning.CursedHemorrhageBonusShare,
                    lifestealShare: ElementalReactionTuning.CursedHemorrhageLifestealShare,
                    consumedStatus: isDark ? Status.Bleed : Status.Curse);
            }

            if (isLight && (hasCurse || hasPoison))
            {
                return new ElementalReactionResult(
                    ElementalReactionKind.SacredPurge,
                    bonusDamage: baseDamage * ElementalReactionTuning.SacredPurgeBonusShare,
                    consumedStatus: hasCurse ? Status.Curse : Status.Poison);
            }

            if (isNature && hasChill)
            {
                return new ElementalReactionResult(
                    ElementalReactionKind.PermafrostBind,
                    slowSeconds: ElementalReactionTuning.PermafrostSlowSeconds,
                    nextHeavyBonusShare: ElementalReactionTuning.PermafrostNextHeavyBonusShare,
                    consumedStatus: Status.Chill);
            }

            return ElementalReactionResult.None;
        }

        public static string Callout(ElementalReactionKind kind, bool english = false) => kind switch
        {
            ElementalReactionKind.Melt => english ? "MELT!" : "¡DERRETIR!",
            ElementalReactionKind.Overload => english ? "OVERLOAD!" : "¡SOBRECARGA!",
            ElementalReactionKind.Superconduct => english ? "SUPERCONDUCT!" : "¡SUPERCONDUCTOR!",
            ElementalReactionKind.ToxicIgnition => english ? "TOXIC IGNITION!" : "¡IGNICIÓN TÓXICA!",
            ElementalReactionKind.CursedHemorrhage => english ? "CURSED HEMORRHAGE!" : "¡HEMORRAGIA MALDITA!",
            ElementalReactionKind.SacredPurge => english ? "SACRED PURGE!" : "¡PURGA SAGRADA!",
            ElementalReactionKind.PermafrostBind => english ? "PERMAFROST!" : "¡PERMAFROST!",
            _ => "",
        };
    }
}
