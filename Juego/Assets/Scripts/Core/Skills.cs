using System;

namespace AdventurersGuild.Core
{
    // Active skills as recipes (docs/HABILIDADES.md §1): pure data the engine runs piece by piece, with no per-skill code.
    // Only the pieces the Warrior's five need exist so far; another class adds its shapes and effects to these enums.

    // Shape: Melee (one target in front, at the weapon's reach), Cone (all in front within Range and Angle), Area (all within
    // Range around the caster), Self (no target).
    public enum SkillShape { Melee, Cone, Area, Self }
    public enum SkillEffectKind { Damage, Inflict, SelfDash, Push, Grant }
    // Self buffs (DISENO.md, "Estados"): Might is Fortaleza (+damage), Haste is Celeridad (+attack and move speed).
    public enum Buff { Might, Haste }
    // Which existing clip plays it: None (no swing, e.g. a buff), Basic (the basic swing), Heavy (the released heavy, overhead).
    public enum SkillMotion { None, Basic, Heavy }
    public enum SkillRefusal { None, Cooldown, Vigor }

    // One effect of a recipe. Value: damage in % of potency, dash metres, or push power (CombatRules.Push), by Kind.
    public readonly struct SkillEffect
    {
        public readonly SkillEffectKind Kind;
        public readonly float Value;
        public readonly Status Status;
        public readonly Buff Buff;

        SkillEffect(SkillEffectKind kind, float value, Status status = default, Buff buff = default) { Kind = kind; Value = value; Status = status; Buff = buff; }

        public static SkillEffect Damage(float percent) => new SkillEffect(SkillEffectKind.Damage, percent);
        public static SkillEffect Inflict(Status s) => new SkillEffect(SkillEffectKind.Inflict, 0, s);
        public static SkillEffect Dash(float metres) => new SkillEffect(SkillEffectKind.SelfDash, metres);
        public static SkillEffect Push(float power) => new SkillEffect(SkillEffectKind.Push, power);
        public static SkillEffect Grant(Buff b) => new SkillEffect(SkillEffectKind.Grant, 0, buff: b);
    }

    // A skill: shape and measures, element, effects, cost (vigor for now), preparation and cooldown in seconds.
    public sealed class SkillRecipe
    {
        public string Id;          // English key; the Spanish name is in DisplayText
        public int Level;          // unlock level (stored, not enforced yet)
        public SkillShape Shape;
        public float Range;        // metres; 0 = the weapon's reach
        public float Angle;        // a cone's full width in degrees
        public int Hits = 1;       // how many times its damage lands (one swing each)
        public Element Element;    // None = physical: the weapon's own kind and element
        public SkillEffect[] Effects = Array.Empty<SkillEffect>();
        public float Cost, Prep, Cooldown;
        public SkillMotion Motion;

        public bool Has(SkillEffectKind k) { foreach (var e in Effects) if (e.Kind == k) return true; return false; }
        public float Sum(SkillEffectKind k) { float s = 0; foreach (var e in Effects) if (e.Kind == k) s += e.Value; return s; }
    }

    public static class SkillTuning
    {
        public const float VigorHold = 1.5f;       // extra seconds without vigor regen after a skill, on top of VigorRegenDelay
        public const float BuffTime = 8;          // seconds, every buff (HABILIDADES.md §1.2)
        public const float MightDamage = 1.15f;    // Fortaleza: × damage
        public const float HasteSpeed = 1.15f;     // Celeridad: × attack and move speed
        public const float MeleeHalfAngle = 62;    // degrees off the view a single-target blow reaches (the basic swing's arc)
        public const float Touching = 0.25f;       // metres: this close, any angle counts (as in the basic swing)
        public const float ShoulderPower = 35;     // Embestida's push power in the weight contest (a level-2 heavy's)
        public const float DashStopShare = 0.8f;   // a self dash stops once a foe is within this share of the weapon's reach
    }

    // The five base skills per class, in unlock order. HABILIDADES.md §2.1.
    public static class SkillCatalog
    {
        public static readonly SkillRecipe[] Warrior =
        {
            new SkillRecipe { Id = "wide_slash", Level = 1, Shape = SkillShape.Cone, Range = 3, Angle = 120, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Damage(90) }, Cost = 15, Prep = 0, Cooldown = 8 },
            new SkillRecipe { Id = "shoulder_charge", Level = 5, Shape = SkillShape.Melee, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Dash(6), SkillEffect.Damage(80), SkillEffect.Push(SkillTuning.ShoulderPower) }, Cost = 15, Prep = 0, Cooldown = 10 },
            new SkillRecipe { Id = "war_cry", Level = 10, Shape = SkillShape.Self, Motion = SkillMotion.None,
                Effects = new[] { SkillEffect.Grant(Buff.Might), SkillEffect.Grant(Buff.Haste) }, Cost = 15, Prep = 0, Cooldown = 14 },
            new SkillRecipe { Id = "breaker", Level = 18, Shape = SkillShape.Melee, Motion = SkillMotion.Heavy,
                Effects = new[] { SkillEffect.Damage(260) }, Cost = 25, Prep = 0.6f, Cooldown = 12 },
            new SkillRecipe { Id = "steel_whirl", Level = 26, Shape = SkillShape.Area, Range = 3, Hits = 2, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Damage(70) }, Cost = 40, Prep = 0.3f, Cooldown = 20 },
        };
    }

    public static class SkillRules
    {
        // One hit's damage: the basic attack's (potency) × the recipe's damage %. Stats, crits and buffs are applied after, as on any blow.
        public static float HitDamage(float basic, SkillRecipe r) => basic * r.Sum(SkillEffectKind.Damage) / 100f;

        // Does a target at distance (metres from the caster, minus its radius) and angle (degrees off the view) fall in the shape?
        // Melee picks only the nearest such target; that choice is the caller's.
        public static bool Reaches(SkillRecipe r, float weaponReach, float distance, float angle)
        {
            float range = r.Range > 0 ? r.Range : weaponReach;
            if (r.Shape == SkillShape.Self || distance > range) return false;
            if (r.Shape == SkillShape.Area || distance <= SkillTuning.Touching) return true;
            return angle <= (r.Shape == SkillShape.Cone ? r.Angle / 2 : SkillTuning.MeleeHalfAngle);
        }
    }

    // The skill slots of one fighter: cost and cooldown bookkeeping. Times are absolute seconds.
    public sealed class SkillBar
    {
        public readonly SkillRecipe[] Slots;
        readonly double[] readyAt;

        public SkillBar(SkillRecipe[] slots) { Slots = slots; readyAt = new double[slots.Length]; Reset(); }

        public float CooldownLeft(int i, double now) => (float)Math.Max(0, readyAt[i] - now);

        // Pays the cost and starts the cooldown, or says why not. Unlike a basic blow, a skill needs its whole cost in vigor.
        public SkillRefusal Use(int i, Vigor vigor, double now)
        {
            var r = Slots[i];
            if (now < readyAt[i]) return SkillRefusal.Cooldown;
            if (vigor.Current < r.Cost) return SkillRefusal.Vigor;
            vigor.Spend(r.Cost, now + SkillTuning.VigorHold); // stamped ahead: the regen pause after a skill is that much longer
            readyAt[i] = now + r.Cooldown;
            return SkillRefusal.None;
        }

        public void Reset() { for (int i = 0; i < readyAt.Length; i++) readyAt[i] = double.NegativeInfinity; }

        // Every cooldown running ends this many seconds sooner (Ritmo de Batalla).
        public void Shorten(float seconds) { for (int i = 0; i < readyAt.Length; i++) readyAt[i] -= seconds; }
    }

    // A skill being performed: the motion's wind-up stretched by the preparation, then one swing per hit.
    // Hit k lands at hitAt × swing + Prep + k × swing; the whole lasts Prep + Hits × swing.
    public sealed class SkillCast
    {
        public readonly SkillRecipe Recipe;
        readonly float swing, hitAt;
        public float Time { get; private set; }
        public int Landed { get; private set; }

        // swing: seconds of one swing of the motion; hitAt: the fraction of it where the blow lands.
        public SkillCast(SkillRecipe r, float swing, float hitAt) { Recipe = r; this.swing = Math.Max(1e-3f, swing); this.hitAt = hitAt; }

        public float FirstHit => hitAt * swing + Recipe.Prep;
        public float Length => Recipe.Prep + Recipe.Hits * swing;
        public bool Done => Landed >= Recipe.Hits && Time >= Length;

        // Advances the clock; returns how many hits are due now.
        public int Advance(float dt)
        {
            Time += dt;
            int due = 0;
            while (Landed < Recipe.Hits && Time >= FirstHit + Landed * swing) { Landed++; due++; }
            return due;
        }

        // 0..1 through the current swing, for the arms: a slow wind-up through the preparation, then the swings one after another.
        public float Progress
        {
            get
            {
                if (Time < FirstHit) return hitAt * Time / FirstHit;
                float u = (Time - Recipe.Prep) / swing;
                return u >= Recipe.Hits - 1 ? Math.Min(1, u - (Recipe.Hits - 1)) : u - (float)Math.Floor(u);
            }
        }
    }

    // Timed buffs on one fighter, like StatusSet.
    public sealed class BuffSet
    {
        static readonly int Count = Enum.GetValues(typeof(Buff)).Length;
        readonly float[] left = new float[Count];

        public void Apply(Buff b, float seconds = SkillTuning.BuffTime) => left[(int)b] = Math.Max(left[(int)b], seconds);
        public bool Has(Buff b) => left[(int)b] > 0;
        public float Remaining(Buff b) => left[(int)b];
        public void Tick(float dt) { for (int i = 0; i < Count; i++) left[i] = Math.Max(0, left[i] - dt); }
        public void Clear() => Array.Clear(left, 0, Count);

        public float DamageFactor => Has(Buff.Might) ? SkillTuning.MightDamage : 1;
        public float SpeedFactor => Has(Buff.Haste) ? SkillTuning.HasteSpeed : 1;
    }
}
