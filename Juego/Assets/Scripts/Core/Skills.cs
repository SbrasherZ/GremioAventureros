using System;

namespace AdventurersGuild.Core
{
    // Active skills as recipes (docs/HABILIDADES.md §1): pure data the engine runs piece by piece, with no per-skill code.
    // Only the pieces the Warrior's and the Marksman's five need exist so far; another class adds its shapes and effects to these enums.

    // Shape: Melee (one target in front, at the weapon's reach), Cone (all in front within Range and Angle), Area (all within
    // Range around the caster), Self (no target). Shooting ones need a bow or crossbow: Shot (Arrows projectiles out to Range,
    // fanned over Angle, each stopping at the first it hits), Ground (all within Radius of where the crosshair meets the floor,
    // at most Range away).
    public enum SkillShape { Melee, Cone, Area, Self, Shot, Ground }
    // Homing: the shots curve onto a mark taken at cast (SkillRules.Mark); no mark, no cast.
    // QuickDraws: the next Count bow draws take Value seconds each, for at most Window seconds (BuffSet); needs a bow.
    public enum SkillEffectKind { Damage, Inflict, SelfDash, Push, Grant, Homing, QuickDraws }
    // Self buffs (DISENO.md, "Estados"): Might is Fortaleza (+damage), Haste is Celeridad (+attack and move speed).
    public enum Buff { Might, Haste }
    // Which existing clip plays it: None (no swing, e.g. a buff), Basic (the basic swing), Heavy (the released heavy, overhead).
    public enum SkillMotion { None, Basic, Heavy }
    public enum SkillRefusal { None, Cooldown, Vigor }

    // One effect of a recipe. Value: damage in % of potency, dash metres (negative: backward), push power (CombatRules.Push),
    // or a quick draw's seconds, by Kind.
    public readonly struct SkillEffect
    {
        public readonly SkillEffectKind Kind;
        public readonly float Value;
        public readonly Status Status;
        public readonly Buff Buff;
        public readonly int Count;     // QuickDraws: how many draws
        public readonly float Window;  // QuickDraws: seconds before the unused ones are lost

        SkillEffect(SkillEffectKind kind, float value, Status status = default, Buff buff = default, int count = 0, float window = 0)
        { Kind = kind; Value = value; Status = status; Buff = buff; Count = count; Window = window; }

        public static SkillEffect Damage(float percent) => new SkillEffect(SkillEffectKind.Damage, percent);
        public static SkillEffect Inflict(Status s) => new SkillEffect(SkillEffectKind.Inflict, 0, s);
        public static SkillEffect Dash(float metres) => new SkillEffect(SkillEffectKind.SelfDash, metres);
        public static SkillEffect Push(float power) => new SkillEffect(SkillEffectKind.Push, power);
        public static SkillEffect Grant(Buff b) => new SkillEffect(SkillEffectKind.Grant, 0, buff: b);
        public static SkillEffect Homing() => new SkillEffect(SkillEffectKind.Homing, 0);
        public static SkillEffect QuickDraws(int count, float drawTime, float window) => new SkillEffect(SkillEffectKind.QuickDraws, drawTime, count: count, window: window);
    }

    // A skill: shape and measures, element, effects, cost (vigor for now), preparation and cooldown in seconds.
    public sealed class SkillRecipe
    {
        public string Id;          // English key; the Spanish name is in DisplayText
        public int Level;          // unlock level (stored, not enforced yet)
        public SkillShape Shape;
        public float Range;        // metres; 0 = the weapon's reach
        public float Angle;        // a cone's or a Shot's fan's full width in degrees
        public float Radius;       // a Ground area's radius in metres
        public int Arrows = 1;     // a Shot's arrows per hit, fanned over Angle; an enemy takes at most one of them
        public int Hits = 1;       // how many times its damage lands (one swing each, or one every Interval)
        public float Interval;     // > 0: the hits land on their own clock after the one motion, this many seconds apart (SkillPulse)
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
        public const float DashStopShare = 0.8f;   // a forward self dash stops once a foe is within this share of the weapon's reach
        public const float MarkHalfAngle = 20;     // degrees off the crosshair a homing skill can take its mark
        public const int RafagaDraws = 3;          // Ráfaga: quick draws per cast
        public const float RafagaDrawTime = 0.3f;  // Ráfaga: seconds each of those draws takes
        public const float RafagaWindow = 8;       // Ráfaga: seconds before the unused draws are lost
        public const int FanArrows = 5;            // Abanico de Flechas: arrows at once
        public const float FanAngle = 40;          // Abanico de Flechas: the fan's full width in degrees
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

        public static readonly SkillRecipe[] Marksman =
        {
            new SkillRecipe { Id = "volley_burst", Level = 1, Shape = SkillShape.Self, Motion = SkillMotion.None,
                Effects = new[] { SkillEffect.QuickDraws(SkillTuning.RafagaDraws, SkillTuning.RafagaDrawTime, SkillTuning.RafagaWindow) },
                Cost = 30, Prep = 0, Cooldown = 18 },
            new SkillRecipe { Id = "arrow_fan", Level = 5, Shape = SkillShape.Shot, Range = 20, Arrows = SkillTuning.FanArrows, Angle = SkillTuning.FanAngle,
                Motion = SkillMotion.Basic, Effects = new[] { SkillEffect.Damage(60) }, Cost = 20, Prep = 0.3f, Cooldown = 10 },
            new SkillRecipe { Id = "twin_bolts", Level = 10, Shape = SkillShape.Shot, Range = 25, Hits = 2, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Damage(80), SkillEffect.Homing() }, Cost = 15, Prep = 0.3f, Cooldown = 8 },
            new SkillRecipe { Id = "fall_back", Level = 18, Shape = SkillShape.Shot, Range = 25, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Dash(-6), SkillEffect.Damage(120) }, Cost = 15, Prep = 0, Cooldown = 12 },
            new SkillRecipe { Id = "feather_downpour", Level = 26, Shape = SkillShape.Ground, Range = 30, Radius = 5, Hits = 3, Interval = 1,
                Motion = SkillMotion.Basic, Effects = new[] { SkillEffect.Damage(50) }, Cost = 30, Prep = 0.8f, Cooldown = 20 },
        };
    }

    public static class SkillRules
    {
        // One hit's damage: the basic attack's (potency) × the recipe's damage %. Stats, crits and buffs are applied after, as on any blow.
        public static float HitDamage(float basic, SkillRecipe r) => basic * r.Sum(SkillEffectKind.Damage) / 100f;

        // Does a target at distance (metres from the caster, minus its radius) and angle (degrees off the view) fall in the shape?
        // Melee picks only the nearest such target; that choice is the caller's.
        // For Ground, distance is from the area's centre. A Shot reaches what its projectiles meet, not this.
        public static bool Reaches(SkillRecipe r, float weaponReach, float distance, float angle)
        {
            float range = r.Shape == SkillShape.Ground ? r.Radius : r.Range > 0 ? r.Range : weaponReach;
            if (r.Shape is SkillShape.Self or SkillShape.Shot || distance > range) return false;
            if (r.Shape is SkillShape.Area or SkillShape.Ground || distance <= SkillTuning.Touching) return true;
            return angle <= (r.Shape == SkillShape.Cone ? r.Angle / 2 : SkillTuning.MeleeHalfAngle);
        }

        // Shooting shapes and quick draws need a bow or crossbow in hand; the others a melee weapon (any other Self needs neither).
        public static bool Shoots(SkillRecipe r) => r.Shape is SkillShape.Shot or SkillShape.Ground || r.Has(SkillEffectKind.QuickDraws);

        // A Shot's arrows as degrees off the crosshair (positive: right): Arrows of them evenly over Angle, centred.
        public static float[] FanAngles(SkillRecipe r)
        {
            var a = new float[Math.Max(1, r.Arrows)];
            for (int i = 0; i < a.Length && a.Length > 1; i++) a[i] = -r.Angle / 2 + r.Angle * i / (a.Length - 1);
            return a;
        }

        // Swings the motion plays: one per hit, or a single one when the hits come on their own clock (Interval).
        public static int CastHits(SkillRecipe r) => r.Interval > 0 ? 1 : r.Hits;

        // A homing skill's mark: of the candidates (distance in metres, angle off the crosshair in degrees), the one closest to
        // the crosshair within the recipe's Range and MarkHalfAngle; -1 if none.
        public static int Mark(SkillRecipe r, (float distance, float angle)[] candidates)
        {
            int best = -1;
            for (int i = 0; i < candidates.Length; i++)
            {
                var (d, a) = candidates[i];
                if (d > r.Range || a > SkillTuning.MarkHalfAngle) continue;
                if (best < 0 || a < candidates[best].angle) best = i;
            }
            return best;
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

        public SkillPulse(SkillRecipe r) { hits = r.Hits; interval = r.Interval; }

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
        readonly float swing, hitAt, prep;
        public float Time { get; private set; }
        public int Landed { get; private set; }

        // swing: seconds of one swing of the motion; hitAt: the fraction of it where the blow lands;
        public SkillCast(SkillRecipe r, float swing, float hitAt)
        {
            Recipe = r; this.swing = Math.Max(1e-3f, swing); this.hitAt = hitAt; prep = r.Prep;
        }

        public int Hits => SkillRules.CastHits(Recipe);
        public float FirstHit => hitAt * swing + prep;
        public float Length => prep + Hits * swing;
        public bool Done => Landed >= Hits && Time >= Length;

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

    // Timed buffs on one fighter, like StatusSet, and the quick draws (Ráfaga) still to use.
    public sealed class BuffSet
    {
        static readonly int Count = Enum.GetValues(typeof(Buff)).Length;
        readonly float[] left = new float[Count];
        float quickTime;

        public void Apply(Buff b, float seconds = SkillTuning.BuffTime) => left[(int)b] = Math.Max(left[(int)b], seconds);
        public bool Has(Buff b) => left[(int)b] > 0;
        public float Remaining(Buff b) => left[(int)b];
        public void Tick(float dt)
        {
            for (int i = 0; i < Count; i++) left[i] = Math.Max(0, left[i] - dt);
            QuickWindow = Math.Max(0, QuickWindow - dt);
            if (QuickWindow <= 0) QuickDraws = 0;
        }
        public void Clear() { Array.Clear(left, 0, Count); QuickDraws = 0; QuickWindow = 0; }

        // Quick draws: the next QuickDraws draws take a fixed short time; each arrow loosed spends one; the window's end, all.
        public int QuickDraws { get; private set; }
        public float QuickWindow { get; private set; }
        public void StartQuickDraws(SkillEffect e) { QuickDraws = e.Count; quickTime = e.Value; QuickWindow = e.Window; }
        public float DrawTime(float normal) => QuickDraws > 0 ? quickTime : normal;
        public void Loosed() { if (QuickDraws > 0) QuickDraws--; }

        public float DamageFactor => Has(Buff.Might) ? SkillTuning.MightDamage : 1;
        public float SpeedFactor => Has(Buff.Haste) ? SkillTuning.HasteSpeed : 1;
    }
}
