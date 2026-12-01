using System;

namespace AdventurersGuild.Core
{
    // Active skills as recipes (docs/HABILIDADES.md §1): pure data the engine runs piece by piece, with no per-skill code.
    // Only the pieces the Warrior's and the Marksman's five need exist so far; another class adds its shapes and effects to these enums.

    // Shape: Melee (one target in front, at the weapon's reach), Cone (all in front within Range and Angle), Area (all within
    // Range around the caster), Self (no target). Shooting ones need a bow, crossbow or focus: Shot (Arrows projectiles out to
    // Range, fanned over Angle, each stopping at the first it hits), Ground (all within Radius of where the crosshair meets
    // the floor, at most Range away), Line (all within Radius half-width of a Range-metre line straight ahead), Ally (one living ally in Range, or self).
    public enum SkillShape { Melee, Cone, Area, Self, Shot, Ground, Line, Ally }
    // Homing: the shots curve onto a mark taken at cast (SkillRules.Mark); Value > 0 requires a mark, 0 flies straight if none.
    // InflictElement: inflicts the status of the blow's element (SkillRules.StatusOf). Silence: cuts a cast in progress with loss.
    // Barrier, ManaBarrier: raise a barrier (Core/Barrier) for the recipe's Duration on the caster (Self) or an ally (Ally);
    // its points are Value % of healing power, or Value % of the caster's max mana (SkillRules.BarrierPoints).
    public enum SkillEffectKind { Damage, Inflict, SelfDash, Push, Grant, Homing, InflictElement, Silence, Stun, Provoke, BackBonus, Stealth, Riposte, BlinkBehind, Heal, Cleanse, ForcedPush, Slow, GainKi, Drain, Barrier, ManaBarrier }
    // Self buffs (DISENO.md, "Estados"): Might is Fortaleza (+damage), Haste is Celeridad (+attack and move speed), Guard is Guardia (-damage taken), Bless is Bendición (halves incoming status durations), Flurry is Frenesí (+attack speed only).
    public enum Buff { Might, Haste, Guard, Bless, Flurry }
    // Which existing clip plays it: None (no swing, e.g. a buff), Basic (the basic swing), Heavy (the released heavy, overhead).
    public enum SkillMotion { None, Basic, Heavy }
    public enum SkillResource { Vigor, Mana, Ki }
    public enum SkillRefusal { None, Cooldown, Vigor, Mana, Locked, Ki, Health }

    // One effect of a recipe. Value: damage in % of potency, dash metres (negative: backward) or push power (CombatRules.Push), by Kind.
    public readonly struct SkillEffect
    {
        public readonly SkillEffectKind Kind;
        public readonly float Value;
        public readonly Status Status;
        public readonly Buff Buff;

        SkillEffect(SkillEffectKind kind, float value, Status status = default, Buff buff = default)
        { Kind = kind; Value = value; Status = status; Buff = buff; }

        public static SkillEffect Damage(float percent) => new SkillEffect(SkillEffectKind.Damage, percent);
        public static SkillEffect Inflict(Status s) => new SkillEffect(SkillEffectKind.Inflict, 0, s);
        public static SkillEffect Dash(float metres) => new SkillEffect(SkillEffectKind.SelfDash, metres);
        public static SkillEffect Push(float power) => new SkillEffect(SkillEffectKind.Push, power);
        public static SkillEffect Grant(Buff b, float seconds = 0) => new SkillEffect(SkillEffectKind.Grant, seconds, buff: b);
        public static SkillEffect Homing(bool required = true) => new SkillEffect(SkillEffectKind.Homing, required ? 1 : 0);
        public static SkillEffect InflictElement() => new SkillEffect(SkillEffectKind.InflictElement, 0);
        public static SkillEffect Silence() => new SkillEffect(SkillEffectKind.Silence, 0);
        public static SkillEffect Stun(float seconds) => new SkillEffect(SkillEffectKind.Stun, seconds);
        public static SkillEffect Provoke(float seconds) => new SkillEffect(SkillEffectKind.Provoke, seconds);
        public static SkillEffect BackBonus(float percent) => new SkillEffect(SkillEffectKind.BackBonus, percent);
        public static SkillEffect Stealth(float seconds) => new SkillEffect(SkillEffectKind.Stealth, seconds);
        public static SkillEffect Riposte(float window) => new SkillEffect(SkillEffectKind.Riposte, window);
        public static SkillEffect BlinkBehind(float range) => new SkillEffect(SkillEffectKind.BlinkBehind, range);
        public static SkillEffect Heal(float percent) => new SkillEffect(SkillEffectKind.Heal, percent);
        public static SkillEffect Cleanse() => new SkillEffect(SkillEffectKind.Cleanse, 0);
        public static SkillEffect ForcedPush(float metres) => new SkillEffect(SkillEffectKind.ForcedPush, metres);
        public static SkillEffect Slow(float seconds) => new SkillEffect(SkillEffectKind.Slow, seconds);
        public static SkillEffect GainKi(float amount) => new SkillEffect(SkillEffectKind.GainKi, amount);
        public static SkillEffect Drain(float percent) => new SkillEffect(SkillEffectKind.Drain, percent);
        public static SkillEffect Barrier(float percent) => new SkillEffect(SkillEffectKind.Barrier, percent);
        public static SkillEffect ManaBarrier(float percent) => new SkillEffect(SkillEffectKind.ManaBarrier, percent);
    }

    // A skill: shape and measures, element, effects, cost (vigor, mana or ki, plus optional LifeShare), preparation and cooldown in seconds.
    public sealed class SkillRecipe
    {
        public string Id;          // English key; the Spanish name is in DisplayText
        public int Level;          // unlock level (enforced by SkillRules.Unlocked and SkillBar.Use)
        public SkillShape Shape;
        public float Range;        // metres; 0 = the weapon's reach
        public float Angle;        // a cone's or a Shot's fan's full width in degrees
        public float Radius;       // a Ground area's radius or a Line's half-width in metres
        public int Arrows = 1;     // a Shot's arrows per hit, fanned over Angle; an enemy can take several of them
        public int Hits = 1;       // how many times its damage lands (one swing each, or one every Interval)
        public float Interval;     // > 0: the hits land on their own clock after the one motion, this many seconds apart (SkillPulse)
        public float Duration;     // seconds the barrier it raises lasts (Barrier, ManaBarrier)
        public Element Element;    // None = the weapon's own kind and element unless Pure is set
        public bool Pure;          // true: carries Element.None regardless of the weapon in hand
        public bool Thrown;        // true: a Shot cast with a melee weapon (thrown dagger)
        public bool InvulnerableDash; // true: SelfDash reuses dodge invulnerability and applies Grant buffs when the dash ends
        public SkillResource Resource;
        public SkillEffect[] Effects = Array.Empty<SkillEffect>();
        public float Cost, LifeShare, Prep, Cooldown; // LifeShare: 0..1 share of max health spent on cast (refused if health <= cost)
        public SkillMotion Motion;

        public bool Has(SkillEffectKind k) { foreach (var e in Effects) if (e.Kind == k) return true; return false; }
        public float Sum(SkillEffectKind k) { float s = 0; foreach (var e in Effects) if (e.Kind == k) s += e.Value; return s; }
    }

    public static class SkillTuning
    {
        // By position: the fixed skill, the three choices (SkillChoice) and the ultimate.
        public static readonly int[] UnlockLevels = { 1, 3, 6, 10, 15 };
        public const float VigorHold = 1.5f;       // extra seconds without regen after a skill, on top of VigorRegenDelay
        public const float BuffTime = 8;           // seconds, every buff (HABILIDADES.md §1.2)
        public const float MightDamage = 1.15f;    // Fortaleza: × damage
        public const float HasteSpeed = 1.15f;     // Celeridad: × attack and move speed
        public const float GuardTaken = 0.80f;     // Guardia: × damage taken
        public const float MeleeHalfAngle = 62;    // degrees off the view a single-target blow reaches (the basic swing's arc)
        public const float Touching = 0.25f;       // metres: this close, any angle counts (as in the basic swing)
        public const float ShoulderPower = 35;     // Embestida's push power in the weight contest (a level-2 heavy's)
        public const float ShieldSlamPower = 50;   // Embate de Escudo's push power in the weight contest
        public const float StunResist = 5f;        // seconds an enemy resists another stun after one ends (HABILIDADES.md §1.2)
        public const float ProvokeRadius = 8f;     // Desafío: area radius in metres
        public const float ProvokeSeconds = 5f;    // Desafío: duration on a common enemy
        public const float BossProvokeSeconds = 3f; // Desafío: reduced duration on a boss
        public const float BossProvokeImmunity = 8f; // seconds a boss resists another provoke after one
        public const float DashStopShare = 0.8f;   // a forward self dash stops once a foe is within this share of the weapon's reach
        public const float MarkHalfAngle = 20;     // degrees off the crosshair a homing skill can take its mark
        public const int RafagaArrows = 3;         // Ráfaga: arrows it looses by itself, one after another
        public const float RafagaGap = 0.25f;      // Ráfaga: seconds between them
        public const float FanAngle = 40;          // Abanico de Flechas: the fan's full width in degrees
        // Abanico de Flechas by skill level: arrows and damage % per arrow. Only step 0 is used until skill levels exist.
        public static readonly int[] FanArrows = { 3, 4, 5, 6, 7 };
        public static readonly float[] FanDamage = { 50, 55, 60, 65, 70 };
        public const int MagicDartsCount = 3;      // Dardos Mágicos: projectiles loosed one after another
        public const float MagicDartsGap = 0.12f;  // Dardos Mágicos: seconds between them
        public const float BeamHalfWidth = 0.6f;   // Rayo de Maná: half-width of the line in metres
        public const float StealthSeconds = 4f;    // Velo de Humo: stealth duration in seconds
        public const float StealthNearRange = 2f;  // metres: enemies still notice a stealthed caster closer than this
        public const float StompPower = 40;        // Pisotón de Hierro: push power in the weight contest
        public const float RiposteWindow = 0.8f;   // Contragolpe de Escudo: guard window in seconds
        public const float LeapRange = 10f;        // Salto Ventajoso: mark and blink range in metres
        public const float BlinkBehindGap = 0.8f;  // metres behind the target's body radius where BlinkBehind lands
        public const float BlessStatusFactor = 0.5f; // Bendición: duration multiplier for statuses applied to the holder
        public const float AllyTargetRange = 15f;    // metres within which an Ally-targeted skill reaches
        public const float AllyLookHalfAngle = 15f;  // degrees off the crosshair for the look-at ally cone
        public const float DawnSparkRange = 20f;     // Chispa de Alba: light bolt range in metres
        public const float ReliefCircleRange = 20f;  // Círculo de Alivio: ground target range in metres
        public const float ReliefCircleRadius = 5f;  // Círculo de Alivio: healing circle radius in metres
        public const float FlurryAttackSpeed = 1.25f;// Frenesí: × attack speed only (not movement)
        public const float FlurryTime = 4f;          // Frenesí: duration in seconds (Paso Fugaz)
        public const int KnuckleBurstHits = 3;       // Ráfaga de Nudillos: rapid punches
        public const float KnuckleBurstDamage = 40f; // Ráfaga de Nudillos: % damage per punch
        public const float KnuckleBurstKi = 5f;      // Ráfaga de Nudillos: ki gained per landing hit
        public const float FleetingStepMetres = 5f;  // Paso Fugaz: forward invulnerable dash distance in metres
        public const float PalmPushMetres = 3f;      // Palma Rompeolas: fixed forced push distance in metres
        public const float HugeWeight = 500f;        // kg: titans at or above this weight resist forced pushes (well above the Hobgoblin Chief's 170 kg)
        public const float HugeNudgeMetres = 0.4f;   // metres a titan is nudged back with no shove or stagger animation
        public const float LowSweepRadius = 3f;      // Barrido Bajo: area radius in metres
        public const float LowSweepSlowSeconds = 3f; // Barrido Bajo: Slow duration in seconds
        public const float FistPathRange = 10f;      // Senda del Puño: line length in metres
        public const float FistPathHalfWidth = 0.75f;// Senda del Puño: half-width of the energy fist line in metres
        public const float FistPathPower = 45f;      // Senda del Puño: push power in the weight contest
        public const float UmbralBoltRange = 22f;       // Saeta Umbría: homing dark bolt range in metres
        public const float UmbralBoltDamage = 50f;      // Saeta Umbría: % of full spell power (half of a spell)
        public const float DuskMarkRange = 22f;         // Marca del Ocaso: homing dark bolt range in metres
        public const float DuskMarkDamage = 20f;        // Marca del Ocaso: % of full spell power (+ Curse)
        public const float VitalSipRange = 15f;         // Sorbo Vital: homing dark bolt range in metres
        public const float VitalSipDamage = 70f;        // Sorbo Vital: % of full spell power
        public const float VitalSipDrain = 50f;         // Sorbo Vital: % of landed damage returned as healing
        public const float PenumbraPoolRange = 20f;     // Charco de Penumbra: ground target range in metres
        public const float PenumbraPoolRadius = 4f;     // Charco de Penumbra: ground pool radius in metres
        public const float PenumbraPoolDuration = 6f;   // Charco de Penumbra: persistence in seconds
        public const int PenumbraPoolHits = 6;          // Charco de Penumbra: pulses over persistence (1 per second)
        public const float PenumbraPoolInterval = 1f;   // Charco de Penumbra: seconds between pulses
        public const float PenumbraPoolPulseDamage = 6.75f; // Charco de Penumbra: % of full spell power per pulse (6 × 6.75 = 40.5 %, ~40 % over 6 s)
        public const float PenumbraPoolSlowSeconds = 2f;// Charco de Penumbra: Slow duration refreshed on each pulse
        public const float BloodPriceRange = 25f;       // Precio de Sangre: homing dark bolt range in metres
        public const float BloodPriceDamage = 140f;     // Precio de Sangre: % of full spell power (+ Curse)
        public const float BloodPriceLifeShare = 0.20f; // Precio de Sangre: share of max health spent on cast (20 %)
    }

    // The five base skills per class, in unlock order. HABILIDADES.md §2.1.
    public static class SkillCatalog
    {
        public static readonly SkillRecipe[] Warrior =
        {
            new SkillRecipe { Id = "wide_slash", Level = SkillTuning.UnlockLevels[0], Shape = SkillShape.Cone, Range = 3, Angle = 120, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Damage(90) }, Cost = 40, Prep = 0, Cooldown = 8 },
            new SkillRecipe { Id = "shoulder_charge", Level = SkillTuning.UnlockLevels[1], Shape = SkillShape.Melee, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Dash(6), SkillEffect.Damage(80), SkillEffect.Push(SkillTuning.ShoulderPower) }, Cost = 40, Prep = 0, Cooldown = 15 },
            new SkillRecipe { Id = "war_cry", Level = SkillTuning.UnlockLevels[2], Shape = SkillShape.Self, Motion = SkillMotion.None,
                Effects = new[] { SkillEffect.Grant(Buff.Might), SkillEffect.Grant(Buff.Haste) }, Cost = 40, Prep = 0, Cooldown = 24 },
            new SkillRecipe { Id = "breaker", Level = SkillTuning.UnlockLevels[3], Shape = SkillShape.Melee, Motion = SkillMotion.Heavy,
                Effects = new[] { SkillEffect.Damage(260) }, Cost = 60, Prep = 0.6f, Cooldown = 24 },
            new SkillRecipe { Id = "steel_whirl", Level = SkillTuning.UnlockLevels[4], Shape = SkillShape.Area, Range = 3, Hits = 2, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Damage(70) }, Cost = 100, Prep = 0.3f, Cooldown = 60 },
        };

        public static readonly SkillRecipe[] Knight =
        {
            new SkillRecipe { Id = "challenge", Level = SkillTuning.UnlockLevels[0], Shape = SkillShape.Area, Range = SkillTuning.ProvokeRadius, Motion = SkillMotion.None,
                Effects = new[] { SkillEffect.Provoke(SkillTuning.ProvokeSeconds) }, Cost = 25, Prep = 0, Cooldown = 12 },
            new SkillRecipe { Id = "iron_stance", Level = SkillTuning.UnlockLevels[1], Shape = SkillShape.Self, Motion = SkillMotion.None,
                Effects = new[] { SkillEffect.Grant(Buff.Guard) }, Cost = 25, Prep = 0, Cooldown = 24 },
            new SkillRecipe { Id = "shield_slam", Level = SkillTuning.UnlockLevels[2], Shape = SkillShape.Melee, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Dash(8), SkillEffect.Damage(100), SkillEffect.Push(SkillTuning.ShieldSlamPower), SkillEffect.Stun(0.6f) },
                Cost = 50, Prep = 0, Cooldown = 20 },
            new SkillRecipe { Id = "iron_stomp", Level = SkillTuning.UnlockLevels[3], Shape = SkillShape.Area, Range = 3, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Damage(80), SkillEffect.Push(SkillTuning.StompPower), SkillEffect.Stun(0.6f) },
                Cost = 60, Prep = 0, Cooldown = 30 },
            new SkillRecipe { Id = "shield_riposte", Level = SkillTuning.UnlockLevels[4], Shape = SkillShape.Self, Motion = SkillMotion.None,
                Effects = new[] { SkillEffect.Riposte(SkillTuning.RiposteWindow), SkillEffect.Damage(250), SkillEffect.Stun(1.5f) },
                Cost = 40, Prep = 0, Cooldown = 45 },
        };

        public static readonly SkillRecipe[] Thief =
        {
            new SkillRecipe { Id = "double_stab", Level = SkillTuning.UnlockLevels[0], Shape = SkillShape.Melee, Hits = 2, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Damage(60), SkillEffect.BackBonus(60) }, Cost = 25, Prep = 0, Cooldown = 5 },
            new SkillRecipe { Id = "thrown_dagger", Level = SkillTuning.UnlockLevels[1], Shape = SkillShape.Shot, Range = 18, Thrown = true, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Damage(120) }, Cost = 25, Prep = 0, Cooldown = 8 },
            new SkillRecipe { Id = "smoke_veil", Level = SkillTuning.UnlockLevels[2], Shape = SkillShape.Self, Motion = SkillMotion.None,
                Effects = new[] { SkillEffect.Dash(-4), SkillEffect.Stealth(SkillTuning.StealthSeconds), SkillEffect.Grant(Buff.Haste) },
                Cost = 25, Prep = 0, Cooldown = 24 },
            new SkillRecipe { Id = "advantage_leap", Level = SkillTuning.UnlockLevels[3], Shape = SkillShape.Melee, Range = SkillTuning.LeapRange, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Homing(), SkillEffect.BlinkBehind(SkillTuning.LeapRange), SkillEffect.Damage(120) },
                Cost = 50, Prep = 0, Cooldown = 24 },
            new SkillRecipe { Id = "ambush", Level = SkillTuning.UnlockLevels[4], Shape = SkillShape.Melee, Motion = SkillMotion.Heavy,
                Effects = new[] { SkillEffect.Damage(200), SkillEffect.BackBonus(150) },
                Cost = 60, Prep = 0.4f, Cooldown = 45 },
        };

        public static readonly SkillRecipe[] Marksman =
        {
            new SkillRecipe { Id = "volley_burst", Level = SkillTuning.UnlockLevels[0], Shape = SkillShape.Shot, Range = 25, Hits = SkillTuning.RafagaArrows, Interval = SkillTuning.RafagaGap,
                Motion = SkillMotion.Basic, Effects = new[] { SkillEffect.Damage(60) }, Cost = 50, Prep = 0, Cooldown = 12 },
            new SkillRecipe { Id = "arrow_fan", Level = SkillTuning.UnlockLevels[1], Shape = SkillShape.Shot, Range = 20, Arrows = SkillTuning.FanArrows[0], Angle = SkillTuning.FanAngle,
                Motion = SkillMotion.Basic, Effects = new[] { SkillEffect.Damage(SkillTuning.FanDamage[0]) }, Cost = 50, Prep = 0.3f, Cooldown = 14 },
            new SkillRecipe { Id = "twin_bolts", Level = SkillTuning.UnlockLevels[2], Shape = SkillShape.Shot, Range = 25, Hits = 2, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Damage(80), SkillEffect.Homing() }, Cost = 40, Prep = 0.3f, Cooldown = 14 },
            new SkillRecipe { Id = "fall_back", Level = SkillTuning.UnlockLevels[3], Shape = SkillShape.Shot, Range = 25, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Dash(-6), SkillEffect.Damage(120) }, Cost = 40, Prep = 0, Cooldown = 20 },
            new SkillRecipe { Id = "feather_downpour", Level = SkillTuning.UnlockLevels[4], Shape = SkillShape.Ground, Range = 30, Radius = 5, Hits = 3, Interval = 1,
                Motion = SkillMotion.Basic, Effects = new[] { SkillEffect.Damage(50) }, Cost = 75, Prep = 0.8f, Cooldown = 60 },
        };

        public static readonly SkillRecipe[] Sorcerer =
        {
            new SkillRecipe { Id = "magic_darts", Level = SkillTuning.UnlockLevels[0], Shape = SkillShape.Shot, Range = 25, Hits = SkillTuning.MagicDartsCount, Interval = SkillTuning.MagicDartsGap,
                Motion = SkillMotion.Basic, Resource = SkillResource.Mana, Pure = true,
                Effects = new[] { SkillEffect.Damage(22.5f), SkillEffect.Homing(false) }, Cost = 10, Prep = 0.3f, Cooldown = 3 },
            new SkillRecipe { Id = "mage_barrier", Level = SkillTuning.UnlockLevels[1], Shape = SkillShape.Self,
                Motion = SkillMotion.None, Resource = SkillResource.Mana, Pure = true,
                Effects = new[] { SkillEffect.ManaBarrier(BarrierTuning.MageBarrierManaPercent) }, Duration = BarrierTuning.MageBarrierSeconds,
                Cost = 25, Prep = 0, Cooldown = 30 },
            new SkillRecipe { Id = "focus_spark", Level = SkillTuning.UnlockLevels[2], Shape = SkillShape.Shot, Range = 20,
                Motion = SkillMotion.Basic, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Damage(60), SkillEffect.InflictElement() }, Cost = 20, Prep = 0.5f, Cooldown = 14 },
            new SkillRecipe { Id = "arcane_orb", Level = SkillTuning.UnlockLevels[3], Shape = SkillShape.Ground, Range = 25, Radius = 4,
                Motion = SkillMotion.Basic, Resource = SkillResource.Mana, Pure = true,
                Effects = new[] { SkillEffect.Damage(75) }, Cost = 35, Prep = 1.5f, Cooldown = 28 },
            new SkillRecipe { Id = "mana_beam", Level = SkillTuning.UnlockLevels[4], Shape = SkillShape.Line, Range = 30, Radius = SkillTuning.BeamHalfWidth,
                Motion = SkillMotion.Heavy, Resource = SkillResource.Mana, Pure = true,
                Effects = new[] { SkillEffect.Damage(120) }, Cost = 45, Prep = 1.8f, Cooldown = 60 },
        };

        public static readonly SkillRecipe[] Healer =
        {
            new SkillRecipe { Id = "soothing_touch", Level = SkillTuning.UnlockLevels[0], Shape = SkillShape.Ally, Range = SkillTuning.AllyTargetRange,
                Element = Element.Light, Motion = SkillMotion.Basic, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Heal(80) }, Cost = 15, Prep = 1.2f, Cooldown = 2 },
            new SkillRecipe { Id = "dawn_spark", Level = SkillTuning.UnlockLevels[1], Shape = SkillShape.Shot, Range = SkillTuning.DawnSparkRange,
                Element = Element.Light, Motion = SkillMotion.Basic, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Damage(65) }, Cost = 10, Prep = 0.5f, Cooldown = 4 },
            new SkillRecipe { Id = "protective_barrier", Level = SkillTuning.UnlockLevels[2], Shape = SkillShape.Ally, Range = SkillTuning.AllyTargetRange,
                Element = Element.Light, Motion = SkillMotion.Basic, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Barrier(BarrierTuning.ProtectiveBarrierPercent) }, Duration = BarrierTuning.ProtectiveBarrierSeconds,
                Cost = 20, Prep = 0.6f, Cooldown = 20 },
            new SkillRecipe { Id = "relief_circle", Level = SkillTuning.UnlockLevels[3], Shape = SkillShape.Ground, Range = SkillTuning.ReliefCircleRange, Radius = SkillTuning.ReliefCircleRadius,
                Element = Element.Light, Motion = SkillMotion.Basic, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Heal(75), SkillEffect.Cleanse() }, Cost = 35, Prep = 2.5f, Cooldown = 28 },
            new SkillRecipe { Id = "swift_succour", Level = SkillTuning.UnlockLevels[4], Shape = SkillShape.Ally, Range = SkillTuning.AllyTargetRange,
                Element = Element.Light, Motion = SkillMotion.None, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Heal(140), SkillEffect.Cleanse() }, Cost = 30, Prep = 0, Cooldown = 75 },
        };

        public static readonly SkillRecipe[] Brawler =
        {
            new SkillRecipe { Id = "knuckle_burst", Level = SkillTuning.UnlockLevels[0], Shape = SkillShape.Melee, Hits = SkillTuning.KnuckleBurstHits,
                Motion = SkillMotion.Basic, Resource = SkillResource.Ki,
                Effects = new[] { SkillEffect.Damage(SkillTuning.KnuckleBurstDamage), SkillEffect.GainKi(SkillTuning.KnuckleBurstKi) },
                Cost = 0, Prep = 0, Cooldown = 4 },
            new SkillRecipe { Id = "fleeting_step", Level = SkillTuning.UnlockLevels[1], Shape = SkillShape.Self, InvulnerableDash = true,
                Motion = SkillMotion.None, Resource = SkillResource.Ki,
                Effects = new[] { SkillEffect.Dash(SkillTuning.FleetingStepMetres), SkillEffect.Grant(Buff.Flurry, SkillTuning.FlurryTime) },
                Cost = 15, Prep = 0, Cooldown = 16 },
            new SkillRecipe { Id = "rift_palm", Level = SkillTuning.UnlockLevels[2], Shape = SkillShape.Melee,
                Motion = SkillMotion.Basic, Resource = SkillResource.Ki,
                Effects = new[] { SkillEffect.Damage(150), SkillEffect.ForcedPush(SkillTuning.PalmPushMetres) },
                Cost = 25, Prep = 0, Cooldown = 20 },
            new SkillRecipe { Id = "low_sweep", Level = SkillTuning.UnlockLevels[3], Shape = SkillShape.Area, Range = SkillTuning.LowSweepRadius,
                Motion = SkillMotion.Basic, Resource = SkillResource.Ki,
                Effects = new[] { SkillEffect.Damage(90), SkillEffect.Slow(SkillTuning.LowSweepSlowSeconds) },
                Cost = 30, Prep = 0, Cooldown = 28 },
            new SkillRecipe { Id = "fist_path", Level = SkillTuning.UnlockLevels[4], Shape = SkillShape.Line, Range = SkillTuning.FistPathRange, Radius = SkillTuning.FistPathHalfWidth,
                Motion = SkillMotion.Heavy, Resource = SkillResource.Ki,
                Effects = new[] { SkillEffect.Damage(200), SkillEffect.Push(SkillTuning.FistPathPower) },
                Cost = 60, Prep = 0, Cooldown = 60 },
        };

        public static readonly SkillRecipe[] Warlock =
        {
            new SkillRecipe { Id = "umbral_bolt", Level = SkillTuning.UnlockLevels[0], Shape = SkillShape.Shot, Range = SkillTuning.UmbralBoltRange,
                Element = Element.Dark, Motion = SkillMotion.Basic, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Damage(SkillTuning.UmbralBoltDamage), SkillEffect.Homing() },
                Cost = 10, Prep = 0.4f, Cooldown = 2 },
            new SkillRecipe { Id = "dusk_mark", Level = SkillTuning.UnlockLevels[1], Shape = SkillShape.Shot, Range = SkillTuning.DuskMarkRange,
                Element = Element.Dark, Motion = SkillMotion.Basic, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Damage(SkillTuning.DuskMarkDamage), SkillEffect.Inflict(Status.Curse), SkillEffect.Homing() },
                Cost = 15, Prep = 0, Cooldown = 18 },
            new SkillRecipe { Id = "vital_sip", Level = SkillTuning.UnlockLevels[2], Shape = SkillShape.Shot, Range = SkillTuning.VitalSipRange,
                Element = Element.Dark, Motion = SkillMotion.Basic, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Damage(SkillTuning.VitalSipDamage), SkillEffect.Drain(SkillTuning.VitalSipDrain), SkillEffect.Homing() },
                Cost = 25, Prep = 0.8f, Cooldown = 20 },
            new SkillRecipe { Id = "penumbra_pool", Level = SkillTuning.UnlockLevels[3], Shape = SkillShape.Ground,
                Range = SkillTuning.PenumbraPoolRange, Radius = SkillTuning.PenumbraPoolRadius,
                Hits = SkillTuning.PenumbraPoolHits, Interval = SkillTuning.PenumbraPoolInterval,
                Element = Element.Dark, Motion = SkillMotion.Basic, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Damage(SkillTuning.PenumbraPoolPulseDamage), SkillEffect.Slow(SkillTuning.PenumbraPoolSlowSeconds), SkillEffect.Inflict(Status.Poison) },
                Cost = 30, Prep = 0.6f, Cooldown = 30 },
            new SkillRecipe { Id = "blood_price", Level = SkillTuning.UnlockLevels[4], Shape = SkillShape.Shot, Range = SkillTuning.BloodPriceRange,
                Element = Element.Dark, Motion = SkillMotion.Heavy, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Damage(SkillTuning.BloodPriceDamage), SkillEffect.Inflict(Status.Curse), SkillEffect.Homing() },
                Cost = 40, LifeShare = SkillTuning.BloodPriceLifeShare, Prep = 0.8f, Cooldown = 60 },
        };
    }

    public static class SkillRules
    {
        public static bool Unlocked(SkillRecipe r, int level) => r != null && level >= r.Level;

        public static SkillRecipe[] UnlockedSkills(SkillRecipe[] set, int level)
        {
            if (set == null || set.Length == 0) return Array.Empty<SkillRecipe>();
            int count = 0;
            foreach (var r in set) if (Unlocked(r, level)) count++;
            if (count == 0) return Array.Empty<SkillRecipe>();
            var unlocked = new SkillRecipe[count];
            for (int i = 0, j = 0; i < set.Length; i++)
                if (Unlocked(set[i], level)) unlocked[j++] = set[i];
            return unlocked;
        }

        // One hit's damage: the basic attack's (potency) × the recipe's damage %. Stats, crits and buffs are applied after, as on any blow.
        public static float HitDamage(float basic, SkillRecipe r) => basic * r.Sum(SkillEffectKind.Damage) / 100f;
        // One heal's base amount before Wisdom potency (and optional crit): basic potency × the recipe's heal %.
        public static float HitHeal(float basic, SkillRecipe r) => basic * r.Sum(SkillEffectKind.Heal) / 100f;
        // Adds heal amount to health without exceeding maxHealth.
        public static float Heal(float health, float maxHealth, float amount) =>
            amount <= 0f ? Math.Min(maxHealth, health) : Math.Min(maxHealth, health + amount);
        // Adds heal amount scaled by the target's active statuses (Curse / Poison healing cut), capped at maxHealth.
        public static float Heal(float health, float maxHealth, float amount, StatusSet statuses) =>
            Heal(health, maxHealth, amount * (statuses?.HealReceivedFactor ?? 1f));
        // Raw healing returned by a Drain effect before the caster's healing-cut statuses (applied by Heal).
        public static float DrainHeal(float damageDealt, float drainPercent, float drainFactor = 1f) =>
            damageDealt > 0f && drainPercent > 0f && drainFactor > 0f ? damageDealt * (drainPercent / 100f) * drainFactor : 0f;
        // Applies Drain healing from damageDealt to health, obeying the caster's healing-cut statuses and capping at maxHealth.
        public static float ApplyDrain(float health, float maxHealth, float damageDealt, float drainPercent, StatusSet casterStatuses = null, float drainFactor = 1f) =>
            Heal(health, maxHealth, DrainHeal(damageDealt, drainPercent, drainFactor), casterStatuses);
        // Health points spent by a recipe's LifeShare out of maxHealth (0 when LifeShare <= 0).
        public static float LifeCost(SkillRecipe r, float maxHealth, float lifeCostFactor = 1f) =>
            r != null && r.LifeShare > 0f && maxHealth > 0f ? maxHealth * r.LifeShare * Math.Max(0f, lifeCostFactor) : 0f;
        // True when the caster has strictly more health than the recipe's life cost (a life cost never kills the caster).
        public static bool CanPayLife(SkillRecipe r, float health, float maxHealth, float lifeCostFactor = 1f) =>
            r == null || r.LifeShare <= 0f || (maxHealth > 0f && health > LifeCost(r, maxHealth, lifeCostFactor));

        // What a skill's 100 % is worth before stat potency: for a magic focus, the full spell power without MagicBasicFactor;
        // for a bow or single-shot crossbow, one normal shot with the ammunition loaded (CombatRules.ShotFactor; ammo is its
        // AmmoTuning factor, wood when not told); else the plain basic blow.
        public static float BasePower(Loadout l, float ammo = CombatTuning.DrawnShotDamage) => l.IsMagic
            ? l.MainDamage / CombatTuning.MagicBasicFactor
            : CombatRules.Light(l, 0).Damage * CombatRules.ShotFactor(l, ammo);

        // Kinds of skill derived from recipe data (passives act on kinds, never on skill ids).
        public static bool IsHeavy(SkillRecipe r) => r.Motion == SkillMotion.Heavy;
        public static bool IsDisplacement(SkillRecipe r) => r.Has(SkillEffectKind.SelfDash);
        public static bool IsProjectile(SkillRecipe r) => r.Shape == SkillShape.Shot;
        public static bool IsMagic(SkillRecipe r) => r.Resource == SkillResource.Mana;
        public static bool UsesKi(SkillRecipe r) => r != null && r.Resource == SkillResource.Ki;
        public static bool Silences(SkillRecipe r) => r.Has(SkillEffectKind.Silence);
        public static bool Heals(SkillRecipe r) => r != null && r.Has(SkillEffectKind.Heal);
        public static bool Cleanses(SkillRecipe r) => r != null && r.Has(SkillEffectKind.Cleanse);
        public static bool Shields(SkillRecipe r) => r != null && (r.Has(SkillEffectKind.Barrier) || r.Has(SkillEffectKind.ManaBarrier));
        // Points of the barrier a recipe raises: its share of the caster's max mana (Barrera de Mago) plus its share of healing
        // power (Barrera Protectora). healPower: what a 100 % heal of this caster restores, its Wisdom and bonuses already in.
        public static float BarrierPoints(SkillRecipe r, float maxMana, float healPower) => r == null ? 0f
            : Math.Max(0f, maxMana) * r.Sum(SkillEffectKind.ManaBarrier) / 100f + Math.Max(0f, healPower) * r.Sum(SkillEffectKind.Barrier) / 100f;
        public static bool IsZone(SkillRecipe r) => r != null && (r.Shape == SkillShape.Ground || r.Shape == SkillShape.Area) && r.Interval > 0f;
        public static bool CostsLife(SkillRecipe r) => r != null && r.LifeShare > 0f;
        // Total persistence of an Interval recipe in seconds, scaled by durationFactor (Sombra Persistente).
        public static float ZoneDuration(SkillRecipe r, float durationFactor = 1f) =>
            r != null && r.Interval > 0f ? r.Hits * r.Interval * Math.Max(0f, durationFactor) : 0f;
        // Extra pulses added to a zone recipe by durationFactor (rounded to the nearest whole pulse; 0 when neutral).
        public static int ZoneExtraHits(SkillRecipe r, float durationFactor = 1f) =>
            IsZone(r) && durationFactor > 1f ? Math.Max(0, (int)Math.Round(r.Hits * durationFactor, MidpointRounding.AwayFromZero) - r.Hits) : 0;

        // Seconds a provoke lasts on this enemy: common enemies take the full time; a boss takes less and resists while immune.
        public static float ProvokeSeconds(bool isBoss, double now, double bossImmuneUntil, float bonusSeconds = 0) =>
            !isBoss ? SkillTuning.ProvokeSeconds + bonusSeconds : now < bossImmuneUntil ? 0 : SkillTuning.BossProvokeSeconds + bonusSeconds;

        // Damage multiplier for a BackBonus hit: scales potency from damagePercent to damagePercent + bonusPercent when behind.
        public static float BackFactor(float damagePercent, float bonusPercent, bool behind) =>
            behind && damagePercent > 0 && bonusPercent > 0 ? (damagePercent + bonusPercent) / damagePercent : 1f;

        // Damage multiplier for a recipe hit's BackBonus (1 when the recipe has no BackBonus or neither behind nor hidden).
        public static float RecipeBackFactor(SkillRecipe r, bool behind, bool hidden = false)
        {
            if (r == null) return 1f;
            float bonus = r.Sum(SkillEffectKind.BackBonus);
            return bonus > 0f ? BackFactor(r.Sum(SkillEffectKind.Damage), bonus, behind || hidden) : 1f;
        }

        // Whether stealth still hides the caster from an enemy at distance metres.
        public static bool StealthHolds(float remaining, float distance) =>
            remaining > 0 && distance > SkillTuning.StealthNearRange;

        // Whether a provoke applies given the player's remaining stealth and distance:
        // a companion's provoke wins over stealth, while a player's is ignored while hidden beyond StealthNearRange.
        public static bool ProvokeHolds(bool provokerIsPlayer, float stealthRemaining, float distance) =>
            !provokerIsPlayer || !StealthHolds(stealthRemaining, distance);

        // Destination behind a target at (posX, posZ) facing (facingX, facingZ) with body radius:
        // position minus normalized facing times (radius + BlinkBehindGap). Falls back to +Z facing if zero.
        public static (float x, float z) BehindSpot(float posX, float posZ, float facingX, float facingZ, float radius)
        {
            float len = (float)Math.Sqrt(facingX * facingX + facingZ * facingZ);
            float fx = len > 1e-6f ? facingX / len : 0f;
            float fz = len > 1e-6f ? facingZ / len : 1f;
            float offset = radius + SkillTuning.BlinkBehindGap;
            return (posX - fx * offset, posZ - fz * offset);
        }

        // Whether an attacker at (attackerX, attackerZ) is behind a target at (targetX, targetZ) facing (facingX, facingZ),
        // matching the CombatTuning.BehindAngle test used by ArenaPlayer and ArenaEnemy hits.
        public static bool IsBehind(float targetX, float targetZ, float facingX, float facingZ, float attackerX, float attackerZ)
        {
            double flen = Math.Sqrt((double)facingX * facingX + (double)facingZ * facingZ);
            double tx = (double)attackerX - targetX, tz = (double)attackerZ - targetZ;
            double tlen = Math.Sqrt(tx * tx + tz * tz);
            if (flen <= 1e-6 || tlen <= 1e-6) return false;
            double cos = Math.Clamp((facingX * tx + facingZ * tz) / (flen * tlen), -1.0, 1.0);
            double angleDeg = Math.Acos(cos) * (180.0 / Math.PI);
            return angleDeg > CombatTuning.BehindAngle;
        }

        // One hit's blow before stats and passives: BasePower × the recipe's %, with no element when Pure (else the recipe's
        // Element, or the weapon's own when Element is None).
        public static Blow Blow(Loadout l, SkillRecipe r, float ammo = CombatTuning.DrawnShotDamage)
        {
            var basic = CombatRules.Light(l, 0);
            var element = r.Pure ? Element.None : r.Element != Element.None ? r.Element : basic.Element;
            float share = r.Pure ? 0 : r.Element != Element.None ? 1 : basic.ElementShare;
            return new Blow(HitDamage(BasePower(l, ammo), r), basic.Kind, element, share, basic.Reach, IsHeavy(r), 0);
        }

        // Shared weapon-stat and element-passive multiplier used by both ArenaPlayer.WithStats and ExpectedBlow.
        public static float BlowStatMultiplier(StatBlock stats, Weapon weapon, Element element, PassiveCombat passives,
            bool crit = false, float critMultBonus = 0f, bool potency = true, float extraFactor = 1f)
        {
            float critMultFactor = passives?.CritMultiplierFactor ?? 1f;
            return StatRules.DamageFactor(stats, weapon, crit, critMultFactor, potency, critMultBonus)
                * extraFactor
                * (passives?.ElementDamageFactor(element) ?? 1f);
        }

        // Always-on skill damage passives that do not depend on a moment of the fight.
        public static float AlwaysOnSkillFactor(SkillRecipe r, PassiveCombat passives) =>
            passives == null
                ? 1f
                : (IsHeavy(r) ? passives.HeavySkillFactor : 1f) * passives.LifeCostSkillDamageFactor(r);

        // One hit's blow with stats and always-on passives (no crit, no buffs, no target resistance, no fight-moment conditionals).
        public static Blow ExpectedBlow(Loadout l, SkillRecipe r, StatBlock stats, PassiveCombat passives = null, float ammo = CombatTuning.DrawnShotDamage)
        {
            var blow = Blow(l, r, ammo);
            return blow.Times(BlowStatMultiplier(stats, l.Main, blow.Element, passives))
                .Times(AlwaysOnSkillFactor(r, passives));
        }

        // Expected damage per hit for tooltips and non-combat previews; returns 0 if the recipe deals no damage.
        public static float ExpectedHit(Loadout l, SkillRecipe r, StatBlock stats, PassiveCombat passives = null, float ammo = CombatTuning.DrawnShotDamage) =>
            l != null && r != null && stats != null && r.Has(SkillEffectKind.Damage)
                ? ExpectedBlow(l, r, stats, passives, ammo).Damage
                : 0f;

        // Shared heal scaling used by both ArenaPlayer.HealScaled and ExpectedHeal.
        public static float AlwaysOnHeal(float baseHeal, StatBlock stats, PassiveCombat passives = null, bool crit = false, float critMultBonus = 0f) =>
            baseHeal <= 0f ? 0f : baseHeal * StatRules.HealFactor(stats, crit, passives?.CritMultiplierFactor ?? 1f, critMultBonus) * (passives?.HealFactor ?? 1f);

        // Expected heal per hit for tooltips and non-combat previews; returns 0 if the recipe does no healing.
        public static float ExpectedHeal(Loadout l, SkillRecipe r, StatBlock stats, PassiveCombat passives = null, float ammo = CombatTuning.DrawnShotDamage) =>
            l != null && r != null && stats != null && r.Has(SkillEffectKind.Heal)
                ? AlwaysOnHeal(HitHeal(BasePower(l, ammo), r), stats, passives)
                : 0f;

        // Boss's active combat loadout (bare fists when unarmed) and ammo damage factor matching ArenaPlayer.EquipBoss.
        public static Loadout EffectiveLoadout(BossGear gear) =>
            gear?.CombatLoadout() ?? new Loadout(Weapon.Fists());

        public static float AmmoDamageFactor(Loadout l, BossGear gear) =>
            l != null && Ammo.KindFor(l.MainProfile.Family) is AmmoKind kind
                ? new Quiver(kind, gear).DamageFactor
                : CombatTuning.DrawnShotDamage;

        // The status an elemental blow inflicts, or null for Element.None.
        public static Status? StatusOf(Element e) => e switch
        {
            Element.Fire => Status.Burn,
            Element.Ice => Status.Chill,
            Element.Lightning => Status.Shock,
            Element.Nature => Status.Poison,
            _ => null,
        };

        // Does a target at distance (metres from the caster, minus its radius) and angle (degrees off the view) fall in the shape?
        // Melee picks only the nearest such target; that choice is the caller's.
        // For Ground, distance is from the area's centre. Shot and Line use their own tests (arrows, ReachesLine).
        public static bool Reaches(SkillRecipe r, float weaponReach, float distance, float angle, float rangeFactor = 1)
        {
            float range = r.Shape == SkillShape.Ground ? r.Radius : r.Range > 0 ? r.Range * rangeFactor : weaponReach;
            if (r.Shape is SkillShape.Self or SkillShape.Shot or SkillShape.Line or SkillShape.Ally || distance > range) return false;
            if (r.Shape is SkillShape.Area or SkillShape.Ground || distance <= SkillTuning.Touching) return true;
            return angle <= (r.Shape == SkillShape.Cone ? r.Angle / 2 : SkillTuning.MeleeHalfAngle);
        }

        // Shortest distance in 2D from point (px, pz) to the segment from (ax, az) to (bx, bz).
        public static float SegmentDistance(float px, float pz, float ax, float az, float bx, float bz)
        {
            float abx = bx - ax, abz = bz - az;
            float len2 = abx * abx + abz * abz;
            float t = len2 > 1e-8f ? Math.Clamp(((px - ax) * abx + (pz - az) * abz) / len2, 0f, 1f) : 0f;
            float dx = px - (ax + abx * t), dz = pz - (az + abz * t);
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        // Does a target of radius targetRadius at (px, pz) from the caster fall within a Line recipe along (dirX, dirZ)?
        public static bool ReachesLine(SkillRecipe r, float px, float pz, float dirX, float dirZ, float targetRadius = 0, float rangeFactor = 1)
        {
            if (r.Shape != SkillShape.Line) return false;
            float len = (float)Math.Sqrt(dirX * dirX + dirZ * dirZ);
            if (len <= 1e-6f) return false;
            float ux = dirX / len, uz = dirZ / len;
            float range = r.Range * rangeFactor;
            float along = px * ux + pz * uz;
            if (along + targetRadius < 0 || along - targetRadius > range) return false;
            return SegmentDistance(px, pz, 0, 0, ux * range, uz * range) - targetRadius <= r.Radius;
        }

        // Shooting shapes need a bow or crossbow in hand (unless Thrown); mana skills need a magic focus; the others a melee weapon (Self needs neither).
        public static bool Shoots(SkillRecipe r) => r.Resource == SkillResource.Vigor && !r.Thrown && r.Shape is SkillShape.Shot or SkillShape.Ground;
        public static bool NeedsFocus(SkillRecipe r) => IsMagic(r);

        // A Shot's arrows as degrees off the crosshair (positive: right): Arrows (+ extra) of them evenly over Angle, centred.
        public static float[] FanAngles(SkillRecipe r, int extra = 0) =>
            FanAngles(Math.Max(1, r.Arrows) + Math.Max(0, extra), r.Angle);

        public static float[] FanAngles(int arrows, float angle)
        {
            var a = new float[Math.Max(1, arrows)];
            for (int i = 0; i < a.Length && a.Length > 1; i++) a[i] = -angle / 2 + angle * i / (a.Length - 1);
            return a;
        }

        // Swings the motion plays: one per hit, or a single one when the hits come on their own clock (Interval).
        public static int CastHits(SkillRecipe r) => r.Interval > 0 ? 1 : r.Hits;

        // A homing skill's mark: of the candidates (distance in metres, angle off the crosshair in degrees), the one closest to
        // the crosshair within the recipe's Range and MarkHalfAngle; -1 if none.
        public static int Mark(SkillRecipe r, (float distance, float angle)[] candidates, float rangeFactor = 1)
        {
            int best = -1;
            float range = r.Range * rangeFactor;
            for (int i = 0; i < candidates.Length; i++)
            {
                var (d, a) = candidates[i];
                if (d > range || a > SkillTuning.MarkHalfAngle) continue;
                if (best < 0 || a < candidates[best].angle) best = i;
            }
            return best;
        }

        // Ally targeting rule:
        // 1. Living ally with clear line of sight inside the crosshair cone (distance <= range, angle <= lookHalfAngle), closest to crosshair.
        // 2. Otherwise, living ally with clear line of sight in range with the lowest life share.
        // 3. Otherwise, -1 (the caster themself, who is always a valid target).
        public static int PickAlly((bool alive, float distance, float angle, float lifeShare, bool clearLine)[] candidates,
            float range = SkillTuning.AllyTargetRange, float lookHalfAngle = SkillTuning.AllyLookHalfAngle)
        {
            if (candidates == null || candidates.Length == 0) return -1;
            int lookedAt = -1;
            int lowest = -1;
            for (int i = 0; i < candidates.Length; i++)
            {
                var c = candidates[i];
                if (!c.alive || !c.clearLine || c.distance > range) continue;
                if (c.angle <= lookHalfAngle)
                {
                    if (lookedAt < 0 || c.angle < candidates[lookedAt].angle
                        || (c.angle == candidates[lookedAt].angle && c.distance < candidates[lookedAt].distance))
                        lookedAt = i;
                }
                if (lowest < 0 || c.lifeShare < candidates[lowest].lifeShare
                    || (c.lifeShare == candidates[lowest].lifeShare && c.distance < candidates[lowest].distance))
                    lowest = i;
            }
            return lookedAt >= 0 ? lookedAt : lowest;
        }
    }

    // A recipe's hits on their own clock (Interval > 0): the first at once, then one every Interval until Hits have landed.
    public sealed class SkillPulse
    {
        readonly int hits;
        readonly float interval;
        float time;
        public int Landed { get; private set; }
        public bool Done => Landed >= hits;

        public SkillPulse(SkillRecipe r, int extraHits = 0) { hits = r.Hits + Math.Max(0, extraHits); interval = r.Interval; }

        // Advances the clock; returns how many hits are due now.
        public int Advance(float dt)
        {
            time += dt;
            int due = 0;
            while (Landed < hits && time >= Landed * interval - 1e-5f) { Landed++; due++; }
            return due;
        }
    }

    // The skill slots of one fighter: cost and cooldown bookkeeping. Times are absolute seconds.
    public sealed class SkillBar
    {
        public readonly SkillRecipe[] Slots;
        readonly double[] readyAt;
        readonly float[] lastPaid;
        readonly float[] lastLifePaid;

        readonly int choices; // middle slots chosen; int.MaxValue: nothing to choose, the level alone unlocks (the practice arena)

        public SkillBar(SkillRecipe[] slots, int choices = int.MaxValue) { Slots = slots; this.choices = choices; readyAt = new double[slots.Length]; lastPaid = new float[slots.Length]; lastLifePaid = new float[slots.Length]; Reset(); }

        // A middle slot still waiting for the player's choice (SkillChoice), whatever the level.
        public bool Unchosen(int i) => i > choices && i < Slots.Length - 1;
        public int SlotLevel(int i) => choices == int.MaxValue ? Slots[i].Level : SkillTuning.UnlockLevels[i];
        public bool Unlocked(int i, int level) => i >= 0 && i < Slots.Length && !Unchosen(i) && level >= SlotLevel(i);

        public float CooldownLeft(int i, double now) => (float)Math.Max(0, readyAt[i] - now);

        // Pays the cost and starts the cooldown, or says why not. Unlike a basic blow, a skill needs its whole cost in vigor, mana or ki.
        public SkillRefusal Use(int i, Vigor vigor, double now, Vigor mana = null, int level = int.MaxValue,
            float cooldownFactor = 1f, float cooldownReduction = 0f, float costFactor = 1f, Ki ki = null)
        {
            float unused = 0f;
            return Use(i, vigor, now, ref unused, 0f, mana, level, cooldownFactor, cooldownReduction, costFactor, ki);
        }

        // Overload that also checks and pays any SkillRecipe.LifeShare cost out of health (refused if health <= cost).
        public SkillRefusal Use(int i, Vigor vigor, double now, ref float health, float maxHealth, Vigor mana = null, int level = int.MaxValue,
            float cooldownFactor = 1f, float cooldownReduction = 0f, float costFactor = 1f, Ki ki = null, float lifeCostFactor = 1f)
        {
            var r = Slots[i];
            if (!Unlocked(i, level)) return SkillRefusal.Locked;
            if (now < readyAt[i]) return SkillRefusal.Cooldown;
            float cost = r.Cost * Math.Max(0f, costFactor);
            bool usesKi = r.Resource == SkillResource.Ki;
            bool usesMana = SkillRules.IsMagic(r);
            var pool = usesMana ? mana : vigor;
            if (usesKi)
            {
                if (ki == null || ki.Current < cost) return SkillRefusal.Ki;
            }
            else if (pool == null || pool.Current < cost)
            {
                return usesMana ? SkillRefusal.Mana : SkillRefusal.Vigor;
            }
            float lifeCost = SkillRules.LifeCost(r, maxHealth, lifeCostFactor);
            if (r.LifeShare > 0f && !SkillRules.CanPayLife(r, health, maxHealth, lifeCostFactor)) return SkillRefusal.Health;

            if (usesKi)
            {
                if (cost > 0f) ki.Spend(cost, now);
                else ki.RecordCombat(now);
            }
            else
            {
                // SkillVigor already carries its own 1.5 s Delay; extra VigorHold stamp applies only to mana skills.
                pool.Spend(cost, usesMana ? now + SkillTuning.VigorHold : now);
            }
            if (lifeCost > 0f) health -= lifeCost;
            lastPaid[i] = cost;
            lastLifePaid[i] = lifeCost;
            readyAt[i] = now + Math.Max(0f, r.Cooldown * Math.Max(0f, cooldownFactor) - Math.Max(0f, cooldownReduction));
            return SkillRefusal.None;
        }

        // Gives the slot's cost back to the pool it was paid from and makes the slot ready at once.
        public void Refund(int i, Vigor vigor, Vigor mana = null, Ki ki = null)
        {
            float unused = 0f;
            Refund(i, vigor, ref unused, 0f, mana, ki);
        }

        // Gives both resource and life costs back (life is refunded directly without healing cuts, capped at maxHealth) and clears cooldown.
        public void Refund(int i, Vigor vigor, ref float health, float maxHealth, Vigor mana = null, Ki ki = null)
        {
            if (i < 0 || i >= Slots.Length) return;
            var r = Slots[i];
            float amount = lastPaid[i] >= 0f ? lastPaid[i] : r.Cost;
            if (r.Resource == SkillResource.Ki) ki?.Gain(amount);
            else (SkillRules.IsMagic(r) ? mana : vigor)?.Gain(amount);
            if (lastLifePaid[i] > 0f && maxHealth > 0f) health = Math.Min(maxHealth, health + lastLifePaid[i]);
            lastPaid[i] = -1f;
            lastLifePaid[i] = 0f;
            readyAt[i] = double.NegativeInfinity;
        }

        public void Reset()
        {
            for (int i = 0; i < readyAt.Length; i++)
            {
                readyAt[i] = double.NegativeInfinity;
                lastPaid[i] = -1f;
                lastLifePaid[i] = 0f;
            }
        }

        // Every cooldown running ends this many seconds sooner (Ritmo de Batalla).
        public void Shorten(float seconds) { for (int i = 0; i < readyAt.Length; i++) readyAt[i] -= seconds; }
    }

    // A skill being performed: the motion's wind-up stretched by the preparation, then one swing per hit.
    // Hit k lands at hitAt × swing + Prep + k × swing; the whole lasts Prep + Hits × swing.
    public sealed class SkillCast
    {
        public readonly SkillRecipe Recipe;
        readonly float swing, hitAt, prep;
        public float Time { get; private set; }
        public int Landed { get; private set; }

        // swing: seconds of one swing of the motion; hitAt: the fraction of it where the blow lands;
        public SkillCast(SkillRecipe r, float swing, float hitAt, float prepFactor = 1)
        {
            Recipe = r; this.swing = Math.Max(1e-3f, swing); this.hitAt = hitAt; prep = r.Prep * prepFactor;
        }

        public int Hits => SkillRules.CastHits(Recipe);
        public float FirstHit => hitAt * swing + prep;
        public float Length => prep + Hits * swing;
        public bool Done => Landed >= Hits && Time >= Length;
        public bool Preparing => Recipe.Prep > 0 && Landed == 0;

        // Advances the clock; returns how many hits are due now.
        public int Advance(float dt)
        {
            Time += dt;
            int due = 0;
            while (Landed < Hits && Time >= FirstHit + Landed * swing) { Landed++; due++; }
            return due;
        }

        // 0..1 through the current swing, for the arms: a slow wind-up through the preparation, then the swings one after another.
        public float Progress
        {
            get
            {
                if (Time < FirstHit) return hitAt * Time / FirstHit;
                float u = (Time - prep) / swing;
                return u >= Hits - 1 ? Math.Min(1, u - (Hits - 1)) : u - (float)Math.Floor(u);
            }
        }
    }

    // Timed buffs on one fighter, like StatusSet.
    public sealed class BuffSet
    {
        static readonly int Count = Enum.GetValues(typeof(Buff)).Length;
        readonly float[] left = new float[Count];

        public static float DefaultDuration(Buff b) => b == Buff.Flurry ? SkillTuning.FlurryTime : SkillTuning.BuffTime;
        public static bool RaisesAttackSpeed(Buff b) => b is Buff.Haste or Buff.Flurry;

        public void Apply(Buff b, float? seconds = null) => left[(int)b] = Math.Max(left[(int)b], seconds ?? DefaultDuration(b));
        public bool Has(Buff b) => left[(int)b] > 0;
        public float Remaining(Buff b) => left[(int)b];
        public void Tick(float dt)
        {
            for (int i = 0; i < Count; i++) left[i] = Math.Max(0, left[i] - dt);
        }
        public void Clear() => Array.Clear(left, 0, Count);

        public float DamageFactor => Has(Buff.Might) ? SkillTuning.MightDamage : 1;
        public float SpeedFactor => Has(Buff.Haste) ? SkillTuning.HasteSpeed : 1;
        public float AttackSpeedFactor => SpeedFactor * (Has(Buff.Flurry) ? SkillTuning.FlurryAttackSpeed : 1);
        public float DamageTakenFactor => Has(Buff.Guard) ? SkillTuning.GuardTaken : 1;
        public float StatusDurationFactor => Has(Buff.Bless) ? SkillTuning.BlessStatusFactor : 1;
    }
}
