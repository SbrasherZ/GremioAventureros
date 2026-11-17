using System;

namespace AdventurersGuild.Core
{
    // Of an enemy, or of a weapon's first elemental effect. Opposites (double damage one way, half the other): fire/ice, lightning/nature.
    public enum Element { None, Fire, Ice, Lightning, Nature }

    // Timed effects (DISENO.md, "Estados"): Burn and Poison hurt over time (poison stacks), Bleed hurts only while the victim moves
    // or attacks, Chill (Congelación) slows moving and attacking, Shock (Electrocución) interrupts: no action for an instant.
    public enum Status { Burn, Poison, Bleed, Chill, Shock }

    // How a defender came out of an attack.
    public enum DefenceResult { Hit, Blocked, Parried, GuardBroken }

    // How a target reacts to a hit that did not kill it: None (it shrugs it off mid-attack), a short Flinch, or a Stagger
    // (poise broken: open for a while, and armour does not help it).
    public enum HitReaction { None, Flinch, Stagger }

    // Every number of the real-time combat prototype, in one place. All provisional: tune them by feel.
    // Times in seconds at attack speed 1, damage in health points (the player has PlayerHealth), distances in metres.
    public static class CombatTuning
    {
        // ---- Player resources ----
        public const float PlayerHealth = 100, PlayerVigor = 100;
        public const float VigorRegen = 42;             // per second, once VigorRegenDelay has passed since the last spend
        public const float VigorRegenDelay = 0.8f;
        public const float BlockingRegenFactor = 0.3f;  // while the guard is up, vigor comes back this much slower
        public const float LightVigor = 11, HeavyVigor = 20, HeavyVigorPerLevel = 6, DodgeVigor = 18;
        public const float TwoHandedVigorFactor = 1.35f; // a two-handed weapon costs more to swing
        // Shooting costs no vigor (bows and crossbows are limited by their reload instead); a magic focus spends mana, not vigor.
        public const float PlayerMana = 100;
        public const float ManaRegenFactor = 0.3f;      // mana comes back at this share of vigor's pace
        public const float RangedShotTimeFactor = 1.4f; // a single-shot bow or crossbow takes this much longer per shot: the free shot's price
        public const float MagicBasicFactor = 0.5f;     // a focus's own attacks are free and weak: a mage's damage is in the skills
        public const float OrbCastFactor = 0.75f;       // an orb in the off hand: skills cast in this share of the time
        public const float GrimoireManaFactor = 0.7f;   // a grimoire in the main hand: skills cost this share of their mana

        // ---- Timing ----
        public const float LightSwingTime = 0.5f;       // one basic swing from wind-up to recovery
        public const float LightHitAt = 0.42f;          // fraction of the swing when the blow lands
        public const float LightWindup = 0.32f;         // fraction where a held click stops and waits to become a charge
        public const float ComboWindow = 0.35f;         // after a swing ends, a click within this still continues the chain
        public const int ComboLength = 3;
        public const float HoldThreshold = 0.2f;        // a click held longer than this becomes a charge
        public const float ChargeTime = 0.9f;           // from the threshold to full charge
        public const int ChargeLevels = 3;
        public const float HeavySwingTime = 0.75f, HeavyHitAt = 0.4f;
        public const float MinAttackSpeed = 0.6f, MaxAttackSpeed = 1.35f; // the cap on what weapons and effects give
        public const float ParryWindow = 0.18f;         // the first moment of a block that parries instead
        public const float ParryRecovery = 0.4f;        // a new parry window only this long after the last one opened
        public const float DodgeTime = 0.32f, DodgeInvulnerable = 0.24f, DodgeDistance = 3.2f;
        public const float PlayerStaggerTime = 0.8f;    // guard broken or parried by an enemy
        public const float PlayerFlinchTime = 0.2f;     // a hit that lands interrupts the attack in progress

        // ---- Damage ----
        public static readonly float[] ComboMultiplier = { 1f, 1.05f, 1.3f }; // the third blow of a chain hits harder
        public static readonly float[] ChargeMultiplier = { 1.7f, 2.1f, 2.6f }; // heavy, by charge level 1..3
        public const float OffHandShare = 0.7f;         // the off hand's weapon hits for this share of its damage
        public const float DualHeavyFactor = 0.75f;     // dual-wield heavy: both blades, (main + off × share) × this
        public const float ReferenceDamage = 12;        // a common weapon of tier F; enemy health is counted in its blows
        public const float PowerCurve = 0.5f;           // weapon damage over the reference is compressed: ref × (damage/ref)^curve
        public const float MeleeReachBonus = 0.75f;     // arm and body: melee reach is measured from the eyes
        public const float BackstabMultiplier = 1.3f;
        public const float ArmourFrontFactor = 0.2f;    // armoured, from the front, not staggered, not a heavy: 80 % absorbed
        public const float EnemyGuardFactor = 0.25f;    // a goblin's raised guard lets this much through (a heavy breaks it)
        public const float ElementResist = 0.5f, ElementWeak = 1.5f;
        public const float SlimePierce = 0.5f, SlimeBlunt = 1.5f; // gel: a thrust goes through, a blow splatters it
        public const float ArmouredSlash = 0.8f, ArmouredBlunt = 1.25f;
        public const float AreaShare = 0.5f;            // a spell's burst (Area trait): what it hits takes it all, the rest nearby this share

        // ---- Blocking, by what holds the guard: share of the damage stopped, vigor per point of damage stopped ----
        public const float ShieldReduction = 1f, ShieldVigorPerDamage = 1.1f;
        public const float WeaponReduction = 0.7f, WeaponVigorPerDamage = 1.7f;
        public const float TwoHandedReduction = 0.85f, TwoHandedVigorPerDamage = 1.5f;
        public const float RangedReduction = 0.5f, RangedVigorPerDamage = 2f;
        public const float GuardCrushVigorFactor = 2f;  // heavy enemy blows (club, chief) cost double to block

        // ---- Poise and reactions ----
        public const float LightPoise = 1, HeavyPoise = 2.2f; // poise damage per point of damage
        public const float PoiseRecoverDelay = 2.5f;    // seconds without being hit before poise is whole again
        public const float StaggerTime = 1.1f, ParriedStaggerTime = 1.7f, FlinchTime = 0.25f;
        public const float KnockbackLight = 0.25f, KnockbackHeavy = 0.9f;

        // ---- Statuses ----
        public const float BurnTime = 3, BurnPerSecond = 3;
        public const float PoisonTime = 6, PoisonPerSecondPerStack = 1.5f; public const int PoisonMaxStacks = 3;
        public const float BleedTime = 4, BleedPerSecond = 4;
        public const float ChillTime = 3, ChillSlow = 0.6f; // speed factor while chilled
        public const float ShockTime = 0.35f;

        // ---- Hit feel (read by the presentation) ----
        public const float HitStopLight = 0.05f, HitStopHeavy = 0.1f, HitStopParry = 0.18f;
        public const float AimAssistAngle = 30, AimAssistMaxTurn = 15; // degrees; melee only: shots go where the player looks
    }

    // What a weapon brings to a fight, from its real numbers and its type's traits.
    public readonly struct WeaponProfile
    {
        public readonly float Damage, Reach, Speed, ElementShare;
        public readonly float Power, Reload, Area, FocusBoost, Recovery; // the type's traits (WeaponTraits)
        public readonly int Magazine;
        public readonly DamageKind Kind;
        public readonly Handedness Hands;
        public readonly WeaponFamily Family;
        public readonly Element Element;

        public bool Ranged => Family is WeaponFamily.Bow or WeaponFamily.Crossbow or WeaponFamily.Staff or WeaponFamily.Wand
            or WeaponFamily.DarkFocus or WeaponFamily.HolySymbol or WeaponFamily.RepeatingCrossbow or WeaponFamily.Grimoire or WeaponFamily.Orb;
        public bool IsShield => Family == WeaponFamily.Shield;

        WeaponProfile(Weapon w)
        {
            var t = w.Traits;
            Family = w.Family;
            Hands = t.Hands;
            Kind = t.Damage;
            Reach = t.Reach;
            Power = t.Power;
            Magazine = t.Magazine;
            Reload = t.Reload;
            Area = t.Area;
            FocusBoost = t.FocusBoost;
            Recovery = t.Recovery;
            Damage = CombatRules.Power(w.Damage);
            float speed = t.Speed;
            Element = Element.None;
            ElementShare = 0;
            foreach (var (type, value) in w.Effects)
            {
                if (type == 5) speed *= 1 + value / 100f; // "Velocidad de ataque"
                else if (type <= 2 && Element == Element.None)
                {
                    Element = type == 0 ? Element.Fire : type == 1 ? Element.Ice : Element.Lightning;
                    ElementShare = value / 100f;
                }
            }
            Speed = Math.Clamp(speed, CombatTuning.MinAttackSpeed, CombatTuning.MaxAttackSpeed);
        }

        public static WeaponProfile Of(Weapon w) => new WeaponProfile(w);
    }

    // What the player holds: a weapon in each hand, a weapon and a shield, one weapon in both hands, or a ranged weapon.
    public sealed class Loadout
    {
        public readonly Weapon Main, Off;
        public readonly WeaponProfile MainProfile;
        public readonly WeaponProfile? OffProfile;

        public Loadout(Weapon main, Weapon off = null)
        {
            if (main == null) throw new ArgumentNullException(nameof(main));
            if (!Adventurer.CanHold(main, off)) throw new ArgumentException("Those two cannot be held together");
            Main = main;
            Off = off;
            MainProfile = WeaponProfile.Of(main);
            OffProfile = off == null ? (WeaponProfile?)null : WeaponProfile.Of(off);
        }

        public bool HasShield => OffProfile?.IsShield == true;
        public bool IsDual => OffProfile is WeaponProfile o && !o.IsShield && !o.Ranged && !MainProfile.Ranged;
        public bool IsTwoHanded => MainProfile.Hands == Handedness.TwoHanded && !MainProfile.Ranged;
        public bool IsRanged => MainProfile.Ranged;
        public bool IsMagic => IsRanged && MainProfile.Kind == DamageKind.Magic; // a focus in the main hand: mana instead of vigor

        // Two blades swing at their average pace.
        public float Speed => IsDual ? (MainProfile.Speed + OffProfile.Value.Speed) / 2 : MainProfile.Speed;
        public float VigorFactor => IsTwoHanded ? CombatTuning.TwoHandedVigorFactor : 1;

        // A focus in the off hand (an orb) adds a share of its own power to every spell the main hand casts, and quickens mana's recovery.
        public float SpellBoost => OffProfile is WeaponProfile o && o.FocusBoost > 0 && IsMagic ? o.Damage * o.FocusBoost : 0;
        public float RecoveryFactor => 1 + (OffProfile?.Recovery ?? 0);
        // What one blow or shot of the main hand is worth before the chain or charge multiplies it (a focus's own attacks are weak).
        public float MainDamage => (MainProfile.Damage * MainProfile.Power + SpellBoost) * (IsMagic ? CombatTuning.MagicBasicFactor : 1);

        public (float reduction, float vigorPerDamage) Guard =>
            HasShield ? (CombatTuning.ShieldReduction, CombatTuning.ShieldVigorPerDamage)
            : IsRanged ? (CombatTuning.RangedReduction, CombatTuning.RangedVigorPerDamage)
            : IsTwoHanded ? (CombatTuning.TwoHandedReduction, CombatTuning.TwoHandedVigorPerDamage)
            : (CombatTuning.WeaponReduction, CombatTuning.WeaponVigorPerDamage);

        // The hand that swings step i of the basic chain: dual wield alternates, starting with the main hand. 0 main, 1 off.
        public int HandFor(int step) => IsDual && step % 2 == 1 ? 1 : 0;
    }

    // One blow on its way: damage before the target's defences, of what kind, with what element share, and its poise damage.
    public readonly struct Blow
    {
        public readonly float Damage, ElementShare, Reach;
        public readonly float Area; // a spell's burst radius where it lands (0: only what it hits)
        public readonly DamageKind Kind;
        public readonly Element Element;
        public readonly bool Heavy;
        public readonly int Hand; // 0 main, 1 off, 2 both

        public Blow(float damage, DamageKind kind, Element element, float elementShare, float reach, bool heavy, int hand, float area = 0)
        {
            Damage = damage; Kind = kind; Element = element; ElementShare = elementShare; Reach = reach; Heavy = heavy; Hand = hand; Area = area;
        }

        // The same blow for something caught at the edge of its burst.
        public Blow Splash => new Blow(Damage * CombatTuning.AreaShare, Kind, Element, ElementShare, Reach, Heavy, Hand);

        public float Poise => Damage * (Heavy ? CombatTuning.HeavyPoise : CombatTuning.LightPoise);
    }

    // What a blow did to its target.
    public readonly struct Wound
    {
        public readonly float Damage;
        public readonly bool Deflected;   // armour or a raised guard took most of it
        public readonly bool GuardBroken; // a heavy went through a goblin's guard
        public Wound(float damage, bool deflected, bool guardBroken) { Damage = damage; Deflected = deflected; GuardBroken = guardBroken; }
    }

    public static class CombatRules
    {
        // A weapon's generated damage spans ×10 across rarities; in a fight it is compressed so a rare weapon is felt, not a one-shot.
        public static float Power(float weaponDamage) =>
            weaponDamage <= CombatTuning.ReferenceDamage ? weaponDamage
            : CombatTuning.ReferenceDamage * (float)Math.Pow(weaponDamage / CombatTuning.ReferenceDamage, CombatTuning.PowerCurve);

        public static float SwingTime(Loadout l) => CombatTuning.LightSwingTime / l.Speed * ShotTimeFactor(l);
        public static float HeavyTime(Loadout l) => CombatTuning.HeavySwingTime / l.Speed * ShotTimeFactor(l);

        // A bow or crossbow shoots for free, so each shot reloads longer (a magazine's price is its own reload, Weapon.cs).
        static float ShotTimeFactor(Loadout l) => l.IsRanged && !l.IsMagic && l.MainProfile.Magazine == 0 ? CombatTuning.RangedShotTimeFactor : 1;

        // Seconds held → charge level: 0 still a basic attack, 1..ChargeLevels a heavy. Attack speed shortens the charge too.
        public static int ChargeLevel(float held, float speed)
        {
            if (held < CombatTuning.HoldThreshold) return 0;
            return 1 + (int)(ChargeProgress(held, speed) * (CombatTuning.ChargeLevels - 1) + 1e-4f);
        }

        // 0 at the threshold, 1 at full charge.
        public static float ChargeProgress(float held, float speed) =>
            Math.Clamp((held - CombatTuning.HoldThreshold) * speed / CombatTuning.ChargeTime, 0, 1);

        // Shooting and casting a focus's own attack cost no vigor; skills will.
        public static float LightVigorCost(Loadout l) => l.IsRanged ? 0 : CombatTuning.LightVigor * l.VigorFactor;
        public static float HeavyVigorCost(Loadout l, int level) => l.IsRanged ? 0 : HeavyBase(level) * l.VigorFactor;
        // A focus's basic attack is free; its charged spell spends mana, priced like a heavy blow's vigor.
        public static float HeavyManaCost(Loadout l, int level) => l.IsMagic ? SkillManaCost(l, HeavyBase(level)) : 0;
        static float HeavyBase(int level) => CombatTuning.HeavyVigor + CombatTuning.HeavyVigorPerLevel * (level - 1);

        // The three foci differ: a wand attacks fastest (its Speed trait), an orb casts faster, a grimoire spends less mana.
        public static float SkillManaCost(Loadout l, float cost) => l.MainProfile.Family == WeaponFamily.Grimoire ? cost * CombatTuning.GrimoireManaFactor : cost;
        public static float CastTime(Loadout l, float time) => l.OffProfile?.Family == WeaponFamily.Orb ? time * CombatTuning.OrbCastFactor : time;

        // Step i (0-based) of the basic chain.
        public static Blow Light(Loadout l, int step)
        {
            int hand = l.HandFor(step);
            var p = hand == 1 ? l.OffProfile.Value : l.MainProfile;
            float damage = (hand == 1 ? p.Damage * p.Power : l.MainDamage) * CombatTuning.ComboMultiplier[step % CombatTuning.ComboLength] * (hand == 1 ? CombatTuning.OffHandShare : 1);
            return new Blow(damage, p.Kind, p.Element, p.ElementShare, Reach(p), false, hand, p.Area);
        }

        // A released charge; dual wield strikes with both blades, the off hand leading.
        public static Blow Heavy(Loadout l, int level)
        {
            var m = l.MainProfile;
            float mult = CombatTuning.ChargeMultiplier[Math.Clamp(level, 1, CombatTuning.ChargeLevels) - 1];
            if (l.IsDual)
            {
                var o = l.OffProfile.Value;
                return new Blow((l.MainDamage + o.Damage * o.Power * CombatTuning.OffHandShare) * CombatTuning.DualHeavyFactor * mult, m.Kind, m.Element, m.ElementShare,
                    Math.Max(Reach(m), Reach(o)), true, 2);
            }
            return new Blow(l.MainDamage * mult, m.Kind, m.Element, m.ElementShare, Reach(m), true, 0, m.Area);
        }

        static float Reach(WeaponProfile p) => p.Ranged ? p.Reach : p.Reach + CombatTuning.MeleeReachBonus;

        public static float KindFactor(EnemySpec target, DamageKind kind)
        {
            float f = 1;
            if (target.Species == Species.Slime) f *= kind == DamageKind.Pierce ? CombatTuning.SlimePierce : kind == DamageKind.Blunt ? CombatTuning.SlimeBlunt : 1;
            if (target.Armoured) f *= kind == DamageKind.Slash ? CombatTuning.ArmouredSlash : kind == DamageKind.Blunt ? CombatTuning.ArmouredBlunt : 1;
            return f;
        }

        public static float ElementFactor(Element defender, Element attack) =>
            attack == Element.None || defender == Element.None ? 1
            : attack == defender ? CombatTuning.ElementResist
            : attack == Opposite(defender) ? CombatTuning.ElementWeak : 1;

        public static Element Opposite(Element e) => e switch
        {
            Element.Fire => Element.Ice, Element.Ice => Element.Fire,
            Element.Lightning => Element.Nature, Element.Nature => Element.Lightning, _ => Element.None,
        };

        // What a blow does to an enemy. guarding: the enemy's guard is up and the blow comes from the front.
        public static Wound DamageTo(EnemySpec target, Blow b, bool fromBehind, bool staggered, bool guarding)
        {
            float physical = b.Damage * KindFactor(target, b.Kind);
            float elemental = b.Damage * b.ElementShare * ElementFactor(target.Element, b.Element);
            float total = physical + elemental;
            bool deflected = false, broken = false;
            if (fromBehind) total *= CombatTuning.BackstabMultiplier;
            else if (guarding && !staggered)
            {
                if (b.Heavy) broken = true;
                else { total *= CombatTuning.EnemyGuardFactor; deflected = true; }
            }
            else if (target.Armoured && !staggered && !b.Heavy)
            {
                total *= CombatTuning.ArmourFrontFactor;
                deflected = true;
            }
            return new Wound(total, deflected, broken);
        }

        // An enemy's attack against a guard. blockHeld: seconds since the block went up; parryReady: that block opened a parry window.
        // vigor is spent here; taken is what gets through.
        public static DefenceResult Defend(float damage, bool unblockable, bool guardCrush, bool projectile, bool blocking, bool inFront,
            float blockHeld, bool parryReady, (float reduction, float vigorPerDamage) guard, Vigor vigor, double now, out float taken)
        {
            taken = damage;
            if (!blocking || !inFront || unblockable) return DefenceResult.Hit;
            if (parryReady && !projectile && blockHeld <= CombatTuning.ParryWindow)
            {
                taken = 0;
                return DefenceResult.Parried;
            }
            float stopped = damage * guard.reduction;
            float cost = stopped * guard.vigorPerDamage * (guardCrush ? CombatTuning.GuardCrushVigorFactor : 1);
            if (vigor.Current >= cost)
            {
                vigor.Spend(cost, now);
                taken = damage - stopped;
                return DefenceResult.Blocked;
            }
            // Not enough vigor: the guard gives way, letting through what the vigor could not pay for.
            float paid = cost > 0 ? vigor.Current / cost : 1;
            vigor.Spend(vigor.Current, now);
            taken = damage - stopped * paid;
            return DefenceResult.GuardBroken;
        }
    }

    // Stamina: spent by attacks, dodges and blocked hits; comes back after a short pause. The same pool, slower, is a mage's mana.
    public sealed class Vigor
    {
        public readonly float Max;
        public float Current { get; private set; }
        double lastSpend = double.NegativeInfinity;

        public Vigor(float max) { Max = max; Current = max; }

        public bool CanAct => Current > 0; // any vigor left lets an action start, even one that costs more (it then empties it)
        public void Spend(float amount, double now)
        {
            Current = Math.Max(0, Current - amount);
            lastSpend = now;
        }
        // recovery: a pace multiplier (mana: ManaRegenFactor × Loadout.RecoveryFactor, which an orb in the off hand raises).
        public void Tick(float dt, double now, bool blocking, float recovery = 1)
        {
            if (now - lastSpend < CombatTuning.VigorRegenDelay) return;
            Current = Math.Min(Max, Current + CombatTuning.VigorRegen * recovery * (blocking ? CombatTuning.BlockingRegenFactor : 1) * dt);
        }
        public void Refill() { Current = Max; lastSpend = double.NegativeInfinity; }
    }

    // The bolts of a weapon with a magazine (WeaponTraits.Magazine): each shot takes one; the last one starts the reload,
    // and nothing fires until it is over.
    public sealed class Magazine
    {
        public readonly int Size;
        public readonly float ReloadTime;
        public int Loaded { get; private set; }
        public float ReloadLeft { get; private set; }
        public bool Reloading => ReloadLeft > 0;
        public bool Ready => Loaded > 0 && !Reloading;

        public Magazine(int size, float reloadTime) { Size = size; ReloadTime = reloadTime; Loaded = size; }

        // True if a bolt went; emptying it starts the reload.
        public bool Fire()
        {
            if (!Ready) return false;
            Loaded--;
            if (Loaded == 0) ReloadLeft = ReloadTime;
            return true;
        }

        // True on the tick the reload finishes.
        public bool Tick(float dt)
        {
            if (ReloadLeft <= 0) return false;
            ReloadLeft -= dt;
            if (ReloadLeft > 0) return false;
            ReloadLeft = 0;
            Loaded = Size;
            return true;
        }

        public void Refill() { Loaded = Size; ReloadLeft = 0; }
    }

    // Poise: damage soaked before a stagger; whole again after a while without being hit.
    public sealed class Poise
    {
        public float Max;
        public float Taken { get; private set; }
        double lastHit = double.NegativeInfinity;

        public Poise(float max) { Max = max; }

        // True when this hit breaks it (and it starts over).
        public bool Hit(float amount, double now)
        {
            if (now - lastHit > CombatTuning.PoiseRecoverDelay) Taken = 0;
            lastHit = now;
            Taken += amount;
            if (Taken < Max) return false;
            Taken = 0;
            return true;
        }
    }

    // The timed effects on one fighter. No allocation once built.
    public sealed class StatusSet
    {
        public static readonly int Count = Enum.GetValues(typeof(Status)).Length;
        readonly float[] left = new float[Count];
        readonly int[] stacks = new int[Count];

        public void Apply(Status s)
        {
            int i = (int)s;
            left[i] = s switch
            {
                Status.Burn => CombatTuning.BurnTime, Status.Poison => CombatTuning.PoisonTime, Status.Bleed => CombatTuning.BleedTime,
                Status.Chill => CombatTuning.ChillTime, _ => CombatTuning.ShockTime,
            };
            stacks[i] = s == Status.Poison ? Math.Min(CombatTuning.PoisonMaxStacks, stacks[i] + 1) : 1;
        }

        public bool Has(Status s) => left[(int)s] > 0;
        public float Remaining(Status s) => left[(int)s];
        public int Stacks(Status s) => left[(int)s] > 0 ? stacks[(int)s] : 0;
        public bool Stunned => Has(Status.Shock);
        public float SpeedFactor => Has(Status.Chill) ? CombatTuning.ChillSlow : 1;
        public bool Any { get { foreach (float t in left) if (t > 0) return true; return false; } }

        // Advances the clocks; returns the damage taken during dt. active: moving or attacking (what makes a bleed hurt).
        public float Tick(float dt, bool active)
        {
            float damage = 0;
            for (int i = 0; i < Count; i++)
            {
                if (left[i] <= 0) continue;
                float t = Math.Min(dt, left[i]);
                damage += (Status)i switch
                {
                    Status.Burn => CombatTuning.BurnPerSecond * t,
                    Status.Poison => CombatTuning.PoisonPerSecondPerStack * stacks[i] * t,
                    Status.Bleed => active ? CombatTuning.BleedPerSecond * t : 0,
                    _ => 0,
                };
                left[i] -= dt;
                if (left[i] <= 0) { left[i] = 0; stacks[i] = 0; }
            }
            return damage;
        }

        public void Clear() { Array.Clear(left, 0, Count); Array.Clear(stacks, 0, Count); }
    }
}
