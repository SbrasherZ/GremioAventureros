using System;

namespace AdventurersGuild.Core
{
    // Active skills as recipes (docs/HABILIDADES.md §1): pure data the engine runs piece by piece, with no per-skill code.
    // Only the pieces the Warrior's and the Marksman's five need exist so far; another class adds its shapes and effects to these enums.

    // Shape: Melee (one target in front, at the weapon's reach), Cone (all in front within Range and Angle), Area (all within
    // Range around the caster), Self (no target). Shooting ones need a bow, crossbow or focus: Shot (Arrows projectiles out to
    // Range, fanned over Angle, each stopping at the first it hits), Ground (all within Radius of where the crosshair meets
    // the floor, at most Range away), Line (all within Radius half-width of a Range-metre line straight ahead).
    public enum SkillShape { Melee, Cone, Area, Self, Shot, Ground, Line }
    // Homing: the shots curve onto a mark taken at cast (SkillRules.Mark); Value > 0 requires a mark, 0 flies straight if none.
    // InflictElement: inflicts the status of the blow's element (SkillRules.StatusOf). Silence: cuts a cast in progress with loss.
    public enum SkillEffectKind { Damage, Inflict, SelfDash, Push, Grant, Homing, InflictElement, Silence }
    // Self buffs (DISENO.md, "Estados"): Might is Fortaleza (+damage), Haste is Celeridad (+attack and move speed).
    public enum Buff { Might, Haste }
    // Which existing clip plays it: None (no swing, e.g. a buff), Basic (the basic swing), Heavy (the released heavy, overhead).
    public enum SkillMotion { None, Basic, Heavy }
    public enum SkillResource { Vigor, Mana }
    public enum SkillRefusal { None, Cooldown, Vigor, Mana }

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
        public static SkillEffect Grant(Buff b) => new SkillEffect(SkillEffectKind.Grant, 0, buff: b);
        public static SkillEffect Homing(bool required = true) => new SkillEffect(SkillEffectKind.Homing, required ? 1 : 0);
        public static SkillEffect InflictElement() => new SkillEffect(SkillEffectKind.InflictElement, 0);
        public static SkillEffect Silence() => new SkillEffect(SkillEffectKind.Silence, 0);
    }

    // A skill: shape and measures, element, effects, cost (vigor or mana), preparation and cooldown in seconds.
    public sealed class SkillRecipe
    {
        public string Id;          // English key; the Spanish name is in DisplayText
        public int Level;          // unlock level (stored, not enforced yet)
        public SkillShape Shape;
        public float Range;        // metres; 0 = the weapon's reach
        public float Angle;        // a cone's or a Shot's fan's full width in degrees
        public float Radius;       // a Ground area's radius or a Line's half-width in metres
        public int Arrows = 1;     // a Shot's arrows per hit, fanned over Angle; an enemy can take several of them
        public int Hits = 1;       // how many times its damage lands (one swing each, or one every Interval)
        public float Interval;     // > 0: the hits land on their own clock after the one motion, this many seconds apart (SkillPulse)
        public Element Element;    // None = the weapon's own kind and element unless Pure is set
        public bool Pure;          // true: carries Element.None regardless of the weapon in hand
        public SkillResource Resource;
        public SkillEffect[] Effects = Array.Empty<SkillEffect>();
        public float Cost, Prep, Cooldown;
        public SkillMotion Motion;

        public bool Has(SkillEffectKind k) { foreach (var e in Effects) if (e.Kind == k) return true; return false; }
        public float Sum(SkillEffectKind k) { float s = 0; foreach (var e in Effects) if (e.Kind == k) s += e.Value; return s; }
    }

    public static class SkillTuning
    {
        public const float VigorHold = 1.5f;       // extra seconds without regen after a skill, on top of VigorRegenDelay
        public const float BuffTime = 8;           // seconds, every buff (HABILIDADES.md §1.2)
        public const float MightDamage = 1.15f;    // Fortaleza: × damage
        public const float HasteSpeed = 1.15f;     // Celeridad: × attack and move speed
        public const float MeleeHalfAngle = 62;    // degrees off the view a single-target blow reaches (the basic swing's arc)
        public const float Touching = 0.25f;       // metres: this close, any angle counts (as in the basic swing)
        public const float ShoulderPower = 35;     // Embestida's push power in the weight contest (a level-2 heavy's)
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
        public const float ManaWavePower = 40;     // Onda de Maná: push power in the weight contest (near Embestida's 35)
        public const float BeamHalfWidth = 0.6f;   // Rayo de Maná: half-width of the line in metres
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
            new SkillRecipe { Id = "volley_burst", Level = 1, Shape = SkillShape.Shot, Range = 25, Hits = SkillTuning.RafagaArrows, Interval = SkillTuning.RafagaGap,
                Motion = SkillMotion.Basic, Effects = new[] { SkillEffect.Damage(60) }, Cost = 20, Prep = 0, Cooldown = 12 },
            new SkillRecipe { Id = "arrow_fan", Level = 5, Shape = SkillShape.Shot, Range = 20, Arrows = SkillTuning.FanArrows[0], Angle = SkillTuning.FanAngle,
                Motion = SkillMotion.Basic, Effects = new[] { SkillEffect.Damage(SkillTuning.FanDamage[0]) }, Cost = 20, Prep = 0.3f, Cooldown = 10 },
            new SkillRecipe { Id = "twin_bolts", Level = 10, Shape = SkillShape.Shot, Range = 25, Hits = 2, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Damage(80), SkillEffect.Homing() }, Cost = 15, Prep = 0.3f, Cooldown = 8 },
            new SkillRecipe { Id = "fall_back", Level = 18, Shape = SkillShape.Shot, Range = 25, Motion = SkillMotion.Basic,
                Effects = new[] { SkillEffect.Dash(-6), SkillEffect.Damage(120) }, Cost = 15, Prep = 0, Cooldown = 12 },
            new SkillRecipe { Id = "feather_downpour", Level = 26, Shape = SkillShape.Ground, Range = 30, Radius = 5, Hits = 3, Interval = 1,
                Motion = SkillMotion.Basic, Effects = new[] { SkillEffect.Damage(50) }, Cost = 30, Prep = 0.8f, Cooldown = 20 },
        };

        public static readonly SkillRecipe[] Sorcerer =
        {
            new SkillRecipe { Id = "magic_darts", Level = 1, Shape = SkillShape.Shot, Range = 25, Hits = SkillTuning.MagicDartsCount, Interval = SkillTuning.MagicDartsGap,
                Motion = SkillMotion.Basic, Resource = SkillResource.Mana, Pure = true,
                Effects = new[] { SkillEffect.Damage(45), SkillEffect.Homing(false) }, Cost = 10, Prep = 0.3f, Cooldown = 3 },
            new SkillRecipe { Id = "mana_wave", Level = 5, Shape = SkillShape.Cone, Range = 6, Angle = 90,
                Motion = SkillMotion.Basic, Resource = SkillResource.Mana, Pure = true,
                Effects = new[] { SkillEffect.Damage(80), SkillEffect.Push(SkillTuning.ManaWavePower) }, Cost = 20, Prep = 0.3f, Cooldown = 10 },
            new SkillRecipe { Id = "focus_spark", Level = 10, Shape = SkillShape.Shot, Range = 20,
                Motion = SkillMotion.Basic, Resource = SkillResource.Mana,
                Effects = new[] { SkillEffect.Damage(120), SkillEffect.InflictElement() }, Cost = 20, Prep = 0.5f, Cooldown = 8 },
            new SkillRecipe { Id = "arcane_orb", Level = 18, Shape = SkillShape.Ground, Range = 25, Radius = 4,
                Motion = SkillMotion.Basic, Resource = SkillResource.Mana, Pure = true,
                Effects = new[] { SkillEffect.Damage(150) }, Cost = 35, Prep = 1.5f, Cooldown = 16 },
            new SkillRecipe { Id = "mana_beam", Level = 26, Shape = SkillShape.Line, Range = 30, Radius = SkillTuning.BeamHalfWidth,
                Motion = SkillMotion.Heavy, Resource = SkillResource.Mana, Pure = true,
                Effects = new[] { SkillEffect.Damage(240) }, Cost = 45, Prep = 1.8f, Cooldown = 20 },
        };
    }

    public static class SkillRules
    {
        // One hit's damage: the basic attack's (potency) × the recipe's damage %. Stats, crits and buffs are applied after, as on any blow.
        public static float HitDamage(float basic, SkillRecipe r) => basic * r.Sum(SkillEffectKind.Damage) / 100f;

        // The basic attack a skill's % is of: a drawn weapon's (bow, single-shot crossbow) counts its draw, so 100 % is one
        // normal drawn arrow (CombatTuning.DrawnShotDamage).
        public static float BasePower(Loadout l) => CombatRules.Light(l, 0).Damage * (l.Draws ? CombatTuning.DrawnShotDamage : 1);

        // Kinds of skill derived from recipe data (passives act on kinds, never on skill ids).
        public static bool IsHeavy(SkillRecipe r) => r.Motion == SkillMotion.Heavy;
        public static bool IsDisplacement(SkillRecipe r) => r.Has(SkillEffectKind.SelfDash);
        public static bool IsProjectile(SkillRecipe r) => r.Shape == SkillShape.Shot;
        public static bool IsMagic(SkillRecipe r) => r.Resource == SkillResource.Mana;
        public static bool Silences(SkillRecipe r) => r.Has(SkillEffectKind.Silence);

        // One hit's blow before stats and passives: BasePower × the recipe's %, with no element when Pure (else the recipe's
        // Element, or the weapon's own when Element is None).
        public static Blow Blow(Loadout l, SkillRecipe r)
        {
            var basic = CombatRules.Light(l, 0);
            var element = r.Pure ? Element.None : r.Element != Element.None ? r.Element : basic.Element;
            float share = r.Pure ? 0 : r.Element != Element.None ? 1 : basic.ElementShare;
            return new Blow(HitDamage(BasePower(l), r), basic.Kind, element, share, basic.Reach, IsHeavy(r), 0);
        }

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
            if (r.Shape is SkillShape.Self or SkillShape.Shot or SkillShape.Line || distance > range) return false;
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

        // Shooting shapes need a bow or crossbow in hand; mana skills need a magic focus; the others a melee weapon (Self needs neither).
        public static bool Shoots(SkillRecipe r) => r.Resource == SkillResource.Vigor && r.Shape is SkillShape.Shot or SkillShape.Ground;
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

        public SkillBar(SkillRecipe[] slots) { Slots = slots; readyAt = new double[slots.Length]; Reset(); }

        public float CooldownLeft(int i, double now) => (float)Math.Max(0, readyAt[i] - now);

        // Pays the cost and starts the cooldown, or says why not. Unlike a basic blow, a skill needs its whole cost in vigor or mana.
        public SkillRefusal Use(int i, Vigor vigor, double now, Vigor mana = null)
        {
            var r = Slots[i];
            if (now < readyAt[i]) return SkillRefusal.Cooldown;
            bool usesMana = SkillRules.IsMagic(r);
            var pool = usesMana ? mana : vigor;
            if (pool == null || pool.Current < r.Cost) return usesMana ? SkillRefusal.Mana : SkillRefusal.Vigor;
            pool.Spend(r.Cost, now + SkillTuning.VigorHold); // stamped ahead: the regen pause after a skill is that much longer
            readyAt[i] = now + r.Cooldown;
            return SkillRefusal.None;
        }

        // Gives the slot's cost back to the pool it was paid from and makes the slot ready at once.
        public void Refund(int i, Vigor vigor, Vigor mana = null)
        {
            if (i < 0 || i >= Slots.Length) return;
            var r = Slots[i];
            var pool = SkillRules.IsMagic(r) ? mana : vigor;
            pool?.Gain(r.Cost);
            readyAt[i] = double.NegativeInfinity;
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

        public void Apply(Buff b, float seconds = SkillTuning.BuffTime) => left[(int)b] = Math.Max(left[(int)b], seconds);
        public bool Has(Buff b) => left[(int)b] > 0;
        public float Remaining(Buff b) => left[(int)b];
        public void Tick(float dt)
        {
            for (int i = 0; i < Count; i++) left[i] = Math.Max(0, left[i] - dt);
        }
        public void Clear() => Array.Clear(left, 0, Count);

        public float DamageFactor => Has(Buff.Might) ? SkillTuning.MightDamage : 1;
        public float SpeedFactor => Has(Buff.Haste) ? SkillTuning.HasteSpeed : 1;
    }
}
