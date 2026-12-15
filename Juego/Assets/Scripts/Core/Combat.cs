using System;

namespace AdventurersGuild.Core
{
    // Of an enemy, of a weapon's first elemental effect or of a spell. On magic damage None is plain mana ("maná"). Every creature
    // has a resistance to each (ResistTuning); an elemental creature resists its own and is weak to its opposite: fire/ice, lightning/nature.
    public enum Element { None, Fire, Ice, Lightning, Nature, Light, Dark }

    // Timed effects (DISENO.md, "Estados"): Burn and Poison hurt over time (poison stacks), Bleed hurts only while the victim moves
    // or attacks, Chill (Congelación) slows moving and attacking, Shock (Electrocución) interrupts: no action for an instant,
    // Slow (Ralentización) slows movement physically without dealing damage, Curse (Maldición) cuts outgoing damage and incoming healing.
    public enum Status { Burn, Poison, Bleed, Chill, Shock, Slow, Curse }

    // How a defender came out of an attack.
    public enum DefenceResult { Hit, Blocked, Parried, GuardBroken }

    // How a target reacts to a hit that did not kill it: None (it shrugs it off mid-attack), a short Flinch, or a Stagger
    // (poise broken: open for a while, and armour does not help it).
    public enum HitReaction { None, Flinch, Stagger }

    // How heavy a fighter's gear is, as the player sees it (DISENO.md, "Peso y forcejeo"); the number stays inside.
    public enum WeightClass { Light, Medium, Heavy }

    // Body armour, lightest first: Cloth, Leather, Mail (medium), Plate (plates over mail, heavy). A loadout without worn
    // pieces derives its armour from how it holds its weapons (Loadout).
    public enum Armour { Cloth, Leather, Mail, Plate }

    // How a shove came out (CombatRules.Shove): the target held (a shove then sends its attacker back), staggered, was pushed
    // back, or was launched (thrown through the air, or slammed into the floor, and knocked down: CombatRules.KnockOf).
    public enum ShoveResult { Held, Stagger, Pushed, Launched }

    // Where a heavy blow comes from, named from the striker's own body: Left, Right (a swing that starts at that side and cuts
    // across), Overhead (down into the floor where the target stands) or Thrust (straight ahead; also every frontal body blow).
    // It decides where the target is thrown (CombatRules.ThrowDirection, KnockOf) and which way a guard must turn (GuardSide).
    public enum HeavyArc { Left, Right, Overhead, Thrust }

    // What a shove or a heavy blow does to a body: decided here, only played by the arena. Distance: metres it is moved along
    // the arc (0: in place); Airtime, Height: a launch's flight (0: none); SlamDamage: slammed into the floor; GetUp: seconds
    // knocked down before it stands again (0: it stays on its feet).
    public readonly struct Knock
    {
        public readonly ShoveResult Result;
        public readonly float Distance, Airtime, Height, SlamDamage, GetUp;
        public Knock(ShoveResult result, float distance = 0, float airtime = 0, float height = 0, float slamDamage = 0, float getUp = 0)
        {
            Result = result; Distance = distance; Airtime = airtime; Height = height; SlamDamage = slamDamage; GetUp = getUp;
        }
        public bool Flies => Airtime > 0;
        public bool Down => GetUp > 0;
    }

    // Every number of the real-time combat prototype, in one place. All provisional: tune them by feel.
    // Times in seconds at attack speed 1, damage in health points, distances in metres. The player's health, vigor, mana and
    // their regeneration come from the character's stats (StatRules: 100, 100, 100 with every stat at 10).
    public static class CombatTuning
    {
        // ---- Resources ----
        // In code, Vigor is stamina (shown on screen as "resistencia"); SkillVigor is the skill pool (shown as "vigor").
        public const float VigorRegen = 42;             // stamina per second once VigorRegenDelay has passed since the last spend
        public const float VigorRegenDelay = 0.8f;
        public const float SkillVigorMax = 100f;        // fixed SkillVigor pool for Vigor-resource skills
        public const float SkillVigorRegen = 4f;        // SkillVigor per second in combat once SkillVigorRegenDelay has passed
        public const float SkillVigorRegenDelay = 1.5f; // seconds after last SkillVigor spend before regeneration resumes
        public const float SkillVigorIdleFactor = 2f;   // SkillVigor regeneration multiplier out of combat
        public const float BlockingRegenFactor = 0.3f;  // while the guard is up, stamina comes back this much slower
        public const float LightVigor = 11, HeavyVigor = 20, HeavyVigorPerLevel = 6, DodgeVigor = 18;
        public const float ArrowVigor = 6, BoltVigor = 2; // player stamina per arrow (bow/single-shot crossbow) or bolt (magazine)
        public const float TwoHandedVigorFactor = 1.35f; // a two-handed weapon costs more to swing
        // Bows and crossbows spend ArrowVigor / BoltVigor per shot; a magic focus's basic attack is free and its charged spell spends mana.
        public const float RangedShotTimeFactor = 1.4f; // a single-shot bow or crossbow takes this much longer per shot: the free shot's price
        // The player draws a bow or single-shot crossbow before each arrow (CombatRules.DrawTime): DrawBase seconds at attack
        // speed 1, never under DrawFloor. What a draw looses (plain or over-drawn) hits harder for the slow pace, by its
        // ammunition (AmmoTuning); DrawnShotDamage is the wooden one, the rule's default when no quiver is known.
        public const float DrawBase = 2.0f, DrawFloor = 0.75f, DrawnShotDamage = AmmoTuning.WoodDamage;
        public const float MagicBasicFactor = 0.5f;     // weakens only a magic focus's own basic attack, not its skills (spells use full SpellDamage)
        public const float HealerBasicFactor = 0.35f;   // healer foci (holy symbol, crook) deal less base basic/charged damage than sorcerer/warlock foci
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
        public const float MinAttackSpeed = 0.4f, MaxAttackSpeed = 1.8f; // the cap on what weapons and effects give; wide enough that no weapon type (dagger 1.5, heavy crossbow 0.45) hits it before Dexterity and buffs (docs/borradores/estadisticas_y_danio.md section 3.8)
        public const float ParryWindow = 0.18f;         // the first moment of a block that parries instead
        public const float ParryRecovery = 0.4f;        // a new parry window only this long after the last one opened
        public const float DodgeTime = 0.32f, DodgeDistance = 3.2f; // invulnerable for StatRules.DodgeInvulnerable of it
        public const float PlayerStaggerTime = 0.8f;    // guard broken or parried by an enemy
        public const float PlayerFlinchTime = 0.2f;     // a hit that lands interrupts the attack in progress
        // The quick step by the kg of gear felt (StatRules.FeltKg), kilo by kilo: factor at 0 kg and what each kg adds. Heavier
        // steps shorter (never under DodgeDistanceMin), slower and dearer (author, 2026-12-01: docs/borradores/peso_del_equipo.md).
        public const float DodgeDistanceBase = 1.14f, DodgeDistancePerKg = -0.016f, DodgeDistanceMin = 0.5f;
        public const float DodgeTimeBase = 0.87f, DodgeTimePerKg = 0.0145f;
        public const float DodgeVigorBase = 0.80f, DodgeVigorPerKg = 0.025f;
        // Gear slows every pace but the walk: the trot loses TrotLossPerKg per kg of gear (CombatRules.GearSpeed, never under
        // GearSpeedMin), and the sprint on top of it loses RunLossPerKg of its factor per kg. Real soldiers with a 21.6 kg load
        // sprint 30 m about 32 % slower (DTIC); the two together give that at 21.6 kg, about 1.5 % a kg, the trot a third of it.
        // Plate costs more than its weight (Askew et al. 2012: running in armour ~1.9x the energy), which is why it is the heaviest.
        public const float TrotLossPerKg = 0.006f, GearSpeedMin = 0.7f;
        // Sprint (Shift held): trotting speed × the run factor, by the whole weight (body and gear) in kg: RunFactorAtBody with no
        // gear, RunLossPerKg less per kg of gear, within RunFactorMin..RunFactorMax; then × the run's Dexterity factor
        // (StatRules.RunDexterity). StatTests.RunningSpeedFallsWithWeightAndRisesWithDexterity prints the m/s of each build.
        // It spends CombatRules.SprintVigor (SprintVigorBase and SprintVigorPerKg of gear felt) a second while running (a quick step costs DodgeVigor at once) and vigor does not come back meanwhile.
        public const float RunFactorAtBody = 1.76f, RunLossPerKg = 0.018f, RunFactorMin = 1.1f, RunFactorMax = 1.8f;
        public const float SprintVigorBase = 5, SprintVigorPerKg = 0.18f;

        // ---- Parry: only against heavy blows ----
        public const float OutweighedRatio = 2f;        // attacker's weapon this many times the parrying one's weight: outweighed
        public const float OutweighedParryFactor = 0.5f; // outweighed, the parry window is this share of ParryWindow
        public const float PartialParryReduction = 0.5f; // outweighed and late within the full window: only this share stopped, no vigor
        public const float CounterMultiplier = 1.5f;    // the defender's next blow after a parry
        public const float CounterWindow = 2f;          // seconds the reinforced counter waits for a blow

        // ---- Weight and shoving, in kilograms ----
        // A weapon weighs its family's base (kg for a type of speed 1: a one-handed sword 2 kg) over its type's speed: the slower
        // type of a family is the heavier one.
        public static readonly float[] FamilyWeight = // WeaponFamily order
        {
            2f, 2.5f, 1.5f, 1f, 3f, 3f, 2.5f, 1f, 1.5f, 1.5f, 0.5f, 1f, 1f, 4f, 1.5f, 3f, 1f, 0.5f,
        };
        // kg of a full set, Armour order, near the real ones: robes or a dress under 1 kg, leather ~5, a riveted mail hauberk with
        // its padding ~12 (14-18 with a heavy gambeson), a plate harness over mail ~20 (15-25 by period).
        public static readonly float[] ArmourWeight = { 1, 5, 12, 20 };
        public const float MediumFrom = 10, HeavyFrom = 20;         // kg of gear (armour and all held) from which a loadout is Medium, Heavy
        public const float ArmouredWeightFactor = 1.4f;             // an armoured enemy
        public const float PlayerBodyKg = 75;                       // the body, without gear, of one with no made look
        public const float BodyKgMin = 50, BodyKgPerHeight = 0.25f, BodyKgPerBuild = 0.25f; // the creator's height and weight bars (0..100): 50 to 100 kg
        // Enemies count as an average adventurer; the player's Strength and Constitution come from the stats (StatRules.Push, Poise).
        public const float EnemyStrength = 10, EnemyConstitution = 10;
        // The contest in kilograms: push = Strength × PushPerStrength + kg swung × PushPerGearKg + the move's power; poise = the
        // target's whole kg + Constitution × PoisePerConstitution. Push over poise from which a shove staggers, pushes back, launches.
        public const float PushPerStrength = 3, PushPerGearKg = 5, PoisePerConstitution = 3;
        public const float ShoveStaggerRatio = 0.6f, ShovePushRatio = 1f, ShoveLaunchRatio = 1.6f;
        public const float ShovePushDistance = 1.2f;    // metres
        public const float ShoveRecoil = 0.8f;          // metres the shover goes back when the target holds
        public const float ShoveStaggerTime = 0.6f;
        // A heavy melee blow's power in the contest, by charge level 1..3 (basic blows never shove: KnockbackLight).
        public static readonly float[] HeavyShovePower = { 20, 35, 50 };
        // A launch: metres thrown = LaunchMinDistance + (ratio − ShoveLaunchRatio) × LaunchDistancePerRatio, at most LaunchMaxDistance;
        // seconds in the air = LaunchAirtimeBase + metres × LaunchAirtimePerMetre; peak height = metres × LaunchHeightPerMetre, capped.
        public const float LaunchMinDistance = 2.5f, LaunchDistancePerRatio = 4, LaunchMaxDistance = 8;
        public const float LaunchAirtimeBase = 0.35f, LaunchAirtimePerMetre = 0.07f, LaunchHeightPerMetre = 0.18f, LaunchMaxHeight = 1.4f;
        public const float WallImpactDamagePerMps = 1.2f; // hitting a wall mid-flight: damage per m/s of speed left
        public const float SlamDamage = 6;              // an overhead launch slams it into the floor where it stands
        public const float GetUpBase = 0.8f, GetUpPerKg = 0.012f; // seconds knocked down: base + kg × per kg
        public const float HumanDownSeconds = 3.2f; // a human fighter stays down at least this long: time to get up like a person
        public const float SideSwingForward = 0.3f;     // a sideways throw also carries this share forward, clear of the swinger
        // A heavy's push × the weapon type's factor (CombatRules.PushFactor): rapier, dagger and spear do not push (they pierce);
        // ordinary swords little; greatsword and katana medium; axes, maces, hammers and fists in full.
        public const float NoPush = 0, LightPush = 0.55f, MediumPush = 0.75f, FullPush = 1;

        // ---- Heavy direction: a quick flick of the view while charging picks the side (HeavyFlick) ----
        public const float FlickWindow = 0.1f;          // seconds of camera turn summed
        public const float FlickThreshold = 12;         // degrees within FlickWindow horizontally to count as a flick
        public const float FlickThresholdVertical = 8;  // degrees within FlickWindow vertically (vertical flicks are shorter than horizontal)
        public const float FlickDominance = 1.5f;       // that axis must be this many times the other (a diagonal drift picks nothing)
        // Meeting a heavy from a side: the guard's view turned at least this many degrees toward it (right, left, or up for an overhead).
        public const float GuardTurnAngle = 12;
        public const float MisorientedGuardVigorFactor = 1.8f; // a guard facing the wrong way still blocks, at this much more vigor

        // ---- Piercing heavies (dagger, rapier, spear, bow, crossbow) ----
        public const float PierceSecondFactor = 0.6f;   // the one behind the first target takes this share of the blow
        public const float PierceAngle = 30;            // degrees off the view within which a melee thrust lines targets up
        public const float LightBleedShare = 0.4f;      // a pierce's bleed lasts this share of BleedTime (same hurt per second)
        // Enemies shove the player by the same contest (CombatRules.EnemyPush): a heavy blow with EnemyHeavyPower, a knockback blow
        // (the chief's quake and charge, the spear's sweep) with EnemyKnockbackPower; a body blow (hop, lunge, charge) puts the
        // whole body behind it at PushPerBodyKg instead of a weapon's kg.
        public const float EnemyHeavyPower = 40, EnemyKnockbackPower = 80, PushPerBodyKg = 1;
        // Shield bash: guard up with a shield, left click.
        public const float ShieldBashPower = 28, ShieldBashVigor = 15, ShieldBashCooldown = 0.5f;
        public const float ShieldBashDamage = 0.3f;     // share of the shield's damage
        public const float ShieldBashReach = 1.6f, ShieldBashAngle = 60;

        // ---- Damage ----
        public static readonly float[] ComboMultiplier = { 1f, 1.05f, 1.3f }; // the third blow of a chain hits harder
        public static readonly float[] ChargeMultiplier = { 1.7f, 2.1f, 2.6f }; // heavy, by charge level 1..3
        public const float OffHandShare = 0.7f;         // the off hand's weapon hits for this share of its damage
        public const float DualHeavyFactor = 0.75f;     // dual-wield heavy: both blades, (main + off × share) × this
        public const float ReferenceDamage = 12;        // a common weapon of tier F; enemy health is counted in its blows
        public const float PowerCurve = 1f;             // weapon damage is already the combat number, so CombatRules.Power is now the identity; kept so callers do not change
        public const float MeleeReachBonus = 0.75f;     // arm and body: melee reach is measured from the eyes
        public const float BackstabMultiplier = 1.3f;
        public const float BehindAngle = 110;           // degrees off an enemy's facing past which the attacker is behind it
        public const float ArmourFrontFactor = 0.2f;    // armoured, a physical blow from the front, not staggered, not a heavy: 80 % deflected (magic is not)
        public const float EnemyGuardFactor = 0.25f;    // a goblin's raised guard lets this much through
        public const float HeavyGuardVigorFactor = 1.75f; // × the vigor an enemy pays to block a heavy (with its 1.7× damage: ~3× a light's)
        public const float ShieldCoverAngle = 60;       // degrees off its front within which an enemy's shield stops a shot
        public const float SlimePierce = 0.5f, SlimeBlunt = 1.5f; // gel: a thrust goes through, a blow splatters it
        public const float ArmouredSlash = 0.8f, ArmouredBlunt = 1.25f;
        public const float AreaShare = 0.5f;            // a spell's burst (Area trait): what it hits takes it all, the rest nearby this share

        // ---- Blocking, by what holds the guard: share of the damage stopped, vigor per point of damage stopped ----
        public const float ShieldReduction = 1f, ShieldVigorPerDamage = 1.1f;
        public const float WeaponReduction = 0.7f, WeaponVigorPerDamage = 1.7f;
        public const float TwoHandedReduction = 0.85f, TwoHandedVigorPerDamage = 1.5f;
        public const float RangedReduction = 0.5f, RangedVigorPerDamage = 2f;
        public const float MaxBlockReduction = 0.95f;   // Escudo Hondo: cap on total block absorption
        public const float GuardCrushVigorFactor = 2f;  // heavy enemy blows (club, chief) cost double to block

        // ---- Enemy vigor: the player's rules (Vigor, its regeneration, Defend's block maths) with smaller pools ----
        // The pool is SpeciesData.Vigor × size. Shots are free, as the player's are; raising a guard or a parry costs nothing,
        // each blocked hit does (EnemyGuard, ShieldTakesShot).
        public const float EnemyLightVigor = 8, EnemyHeavyVigor = 14, EnemyDodgeVigor = 12, ShieldChargeVigor = 30;
        public const float ExhaustedShare = 0.25f;      // under this share of its vigor an enemy is exhausted
        public const float ExhaustedPoiseFactor = 0.75f; // an exhausted enemy's poise in a shove (CombatRules.Shove)

        // ---- Poise and reactions ----
        public const float LightPoise = 1, HeavyPoise = 2.2f; // poise damage per point of damage
        public const float PoiseRecoverDelay = 2.5f;    // seconds without being hit before poise is whole again
        public const float StaggerTime = 1.1f, ParriedStaggerTime = 1.7f, FlinchTime = 0.25f;
        // A light blow does not slide the foe back (author, 2026-12-07: a dagger pushing it back was illogical); heavy ones still do.
        public const float KnockbackLight = 0f, KnockbackHeavy = 0.9f;

        // ---- Statuses ----
        public const float BurnTime = 3, BurnPerSecond = 3;
        public const float PoisonTime = 6, PoisonPerSecondPerStack = 1.5f; public const int PoisonMaxStacks = 3;
        public const float BleedTime = 4, BleedPerSecond = 4;
        public const float ChillTime = 3, ChillSlow = 0.6f; // speed factor while chilled
        public const float ShockTime = 0.35f;
        public const float SlowTime = 3f, SlowFactor = 0.6f; // movement speed factor while physically slowed
        public const float CurseTime = 8f;
        public const float CurseDamageFactor = 0.85f;        // Maldición: × damage dealt (-15 %)
        public const float CurseHealFactor = 0.85f;          // Maldición: × healing received (-15 %)
        // Provisional coordinator reading of the author's "veneno cortacura" (2026-11-22): Poison also cuts healing received by 15 %.
        // Easy to revert: set PoisonHealFactor = 1f or remove the Status.Poison check in StatusSet.HealReceivedFactor.
        public const float PoisonHealFactor = 0.85f;

        // ---- Ki (Brawler) ----
        public const float KiMax = 100f;
        public const float KiPerBasic = 5f;
        public const float KiPerHeavy = 12f;
        public const float KiPerParry = 20f;
        public const float KiDecayDelay = 5f;      // seconds without combat before ki begins to decay
        public const float KiDecayPerSecond = 4f;  // ki lost per second once decay starts

        // ---- Hit feel (read by the presentation) ----
        public const float HitStopLight = 0.05f, HitStopHeavy = 0.1f, HitStopParry = 0.18f;
        public const float AimAssistAngle = 30, AimAssistMaxTurn = 15; // degrees; melee only: shots go where the player looks
    }

    // Elemental resistances (author, 2026-11-28): one share per Element on every creature and on the player, 0 by default; only
    // race or species, spells and items change them. Positive: that share of the damage is taken off; negative: vulnerable.
    public static class ResistTuning
    {
        public const float Min = -1f, Max = 0.9f;      // a resistance counts within −100 % (double damage) .. +90 %
        // An elemental creature against its own element and against its opposite: the old fixed ×0.5 and ×1.5.
        public const float OwnElement = 0.5f, OppositeElement = -0.5f;
    }

    // Barriers (author, 2026-11-28). Points of Barrera de Mago in % of the caster's max mana; of Barrera Protectora in % of
    // healing power (what a heal of that % would restore: Toque de Alivio heals 80 %).
    public static class BarrierTuning
    {
        public const float MageBarrierManaPercent = 30f, MageBarrierSeconds = 20f;
        public const float ProtectiveBarrierPercent = 80f, ProtectiveBarrierSeconds = 15f;
    }

    // A barrier with its own life over one fighter: it takes all incoming damage (blows, shots, spells, damage over time, walls
    // and falls) after defence and resistances, until it breaks or its time runs out. Healing never touches it.
    public sealed class Barrier
    {
        public float Points { get; private set; }
        public float Max { get; private set; }
        public float Seconds { get; private set; } // left; PositiveInfinity: until it breaks
        public string Owner { get; private set; }  // who raised it (a name, for messages)
        public bool Broken { get; private set; }   // the last one ended broken by damage, not by time
        public bool Active => Points > 0f && Seconds > 0f;
        public float Share => Active && Max > 0f ? Points / Max : 0f;

        // A new barrier replaces the one standing unless that one still has more points left. False: nothing changed.
        public bool Raise(float points, float seconds, string owner = null)
        {
            if (float.IsNaN(points) || points <= 0f || float.IsNaN(seconds) || seconds <= 0f) return false;
            if (Active && Points > points) return false;
            Points = Max = points;
            Seconds = seconds;
            Owner = owner;
            Broken = false;
            return true;
        }

        // Takes the damage first; returns what gets through to health. broke: this damage emptied it.
        public float Absorb(float damage, out bool broke)
        {
            broke = false;
            if (damage <= 0f || float.IsNaN(damage)) return 0f;
            if (!Active) return damage;
            if (damage < Points) { Points -= damage; return 0f; }
            float through = damage - Points;
            Clear();
            Broken = broke = true;
            return through;
        }

        // Advances its clock; true on the tick its time runs out.
        public bool Tick(float dt)
        {
            if (!Active || dt <= 0f || float.IsPositiveInfinity(Seconds)) return false;
            Seconds -= dt;
            if (Seconds > 0f) return false;
            Clear();
            return true;
        }

        public void Clear() { Points = 0f; Seconds = 0f; Broken = false; }
    }

    // What a weapon brings to a fight, from its real numbers and its type's traits.
    public readonly struct WeaponProfile
    {
        public readonly float Damage, Reach, Speed, ElementShare, Weight;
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
            Damage = CombatRules.Power(w.Damage) * t.DamageFactor;
            Weight = CombatTuning.FamilyWeight[(int)w.Family] / t.Speed;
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

        public readonly Armour Armour;
        public readonly int ArmourTier;
        public readonly float ArmourKg;

        // armour null: a shield wears plate, a two-handed blade mail, a caster cloth, the rest leather.
        // armourKg: what the worn pieces really weigh (WornArmour.Kg); null: a whole set of that armour.
        public Loadout(Weapon main, Weapon off = null, Armour? armour = null, int armourTier = 0, float? armourKg = null)
        {
            if (main == null) throw new ArgumentNullException(nameof(main));
            if (!Adventurer.CanHold(main, off)) throw new ArgumentException("Those two cannot be held together");
            Main = main;
            Off = off;
            MainProfile = WeaponProfile.Of(main);
            OffProfile = off == null ? (WeaponProfile?)null : WeaponProfile.Of(off);
            Armour = armour ?? (HasShield ? Armour.Plate : IsTwoHanded ? Armour.Mail : IsMagic ? Armour.Cloth : Armour.Leather);
            ArmourTier = Math.Clamp(armourTier, 0, DefenceTuning.MaxTier);
            ArmourKg = armourKg ?? CombatTuning.ArmourWeight[(int)Armour];
        }

        // Percentage damage reduction from the loadout's armour and metal tier (docs/borradores/estadisticas_y_danio.md section 4).
        public float DefenceReduction(bool magical) => DefenceRules.Reduction(Armour, ArmourTier, magical);

        // Armour and everything held.
        public float Weight => ArmourKg + MainProfile.Weight + (OffProfile?.Weight ?? 0);
        public WeightClass WeightClass => CombatRules.ClassOf(Weight);
        // What meets a blow in a parry: the shield if there is one, else the main hand.
        public float ParryWeight => HasShield ? OffProfile.Value.Weight : MainProfile.Weight;

        public bool HasShield => OffProfile?.IsShield == true;
        public bool IsDual => OffProfile is WeaponProfile o && !o.IsShield && !o.Ranged && !MainProfile.Ranged;
        public bool IsTwoHanded => MainProfile.Hands == Handedness.TwoHanded && !MainProfile.Ranged;
        public bool IsRanged => MainProfile.Ranged;
        public bool IsMagic => IsRanged && MainProfile.Kind == DamageKind.Magic; // a focus in the main hand: mana instead of vigor
        public bool IsHealerFocus => MainProfile.Family == WeaponFamily.HolySymbol || Main.Type == WeaponType.Crook;
        public float MagicBasicFactor => IsHealerFocus ? CombatTuning.HealerBasicFactor : CombatTuning.MagicBasicFactor;
        // A bow or crossbow takes both hands to hold: no guard, so no parry. Magic foci aim on right-click unless holding a shield.
        public bool CanGuard => !IsRanged || (IsMagic && HasShield);
        // A bow is drawn before each arrow (the right button, free of a guard); a crossbow is not: it loads after the shot.
        public bool Draws => MainProfile.Family == WeaponFamily.Bow;
        // What a heavy blow swings, for the shove contest: the main hand, or both blades when dual wielding.
        public float SwungWeight => MainProfile.Weight + (IsDual ? OffProfile.Value.Weight : 0);

        // Two blades swing at their average pace.
        public float Speed => IsDual ? (MainProfile.Speed + OffProfile.Value.Speed) / 2 : MainProfile.Speed;
        public float VigorFactor => IsTwoHanded ? CombatTuning.TwoHandedVigorFactor : 1;

        // A focus in the off hand (an orb) adds a share of its own power to every spell the main hand casts, and quickens mana's recovery.
        public float SpellBoost => OffProfile is WeaponProfile o && o.FocusBoost > 0 && IsMagic ? o.Damage * o.FocusBoost : 0;
        public float RecoveryFactor => 1 + (OffProfile?.Recovery ?? 0);
        // Full spell base of a magic focus before stat potency and recipe % (MainDamage is this × MagicBasicFactor for a focus).
        public float SpellDamage => MainProfile.Damage * MainProfile.Power + SpellBoost;
        // What one blow or shot of the main hand is worth before the chain or charge multiplies it (a focus's own attacks are weak).
        public float MainDamage => (MainProfile.Damage * MainProfile.Power + SpellBoost) * (IsMagic ? MagicBasicFactor : 1);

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
        public readonly bool Crit;
        public readonly float CritMultiplier;

        public Blow(float damage, DamageKind kind, Element element, float elementShare, float reach, bool heavy, int hand, float area = 0,
            bool crit = false, float critMultiplier = StatTuning.CritMultBase)
        {
            Damage = damage; Kind = kind; Element = element; ElementShare = elementShare; Reach = reach; Heavy = heavy; Hand = hand; Area = area;
            Crit = crit; CritMultiplier = critMultiplier > 0 ? critMultiplier : StatTuning.CritMultBase;
        }

        // The same blow for something caught at the edge of its burst.
        public Blow Splash => new Blow(Damage * CombatTuning.AreaShare, Kind, Element, ElementShare, Reach, Heavy, Hand, 0, Crit, CritMultiplier);
        // The same blow reinforced: the counter after a parry.
        public Blow Counter => new Blow(Damage * CombatTuning.CounterMultiplier, Kind, Element, ElementShare, Reach, Heavy, Hand, Area, Crit, CritMultiplier);

        public float Poise => Damage * (Heavy ? CombatTuning.HeavyPoise : CombatTuning.LightPoise);

        // The same blow with its damage × factor (the attacker's stats and a critical hit: StatRules.DamageFactor).
        public Blow Times(float factor) => new Blow(Damage * factor, Kind, Element, ElementShare, Reach, Heavy, Hand, Area, Crit, CritMultiplier);

        public Blow WithCrit(bool crit, float critMultiplier) => new Blow(Damage, Kind, Element, ElementShare, Reach, Heavy, Hand, Area, crit, critMultiplier);

        // Applies the attacker's critical multiplier when not already critical.
        public Blow ForceCrit()
        {
            if (Crit) return this;
            float mult = CritMultiplier > 0 ? CritMultiplier : StatTuning.CritMultBase;
            return new Blow(Damage * mult, Kind, Element, ElementShare, Reach, Heavy, Hand, Area, true, mult);
        }
    }

    // What a blow did to its target.
    public readonly struct Wound
    {
        public readonly float Damage;
        public readonly bool Deflected;   // armour (physical blows only) or a raised guard took most of it
        public readonly bool GuardBroken; // a blow emptied a goblin's guard (or a heavy went through an endless one)
        public Wound(float damage, bool deflected, bool guardBroken) { Damage = damage; Deflected = deflected; GuardBroken = guardBroken; }
    }

    public static class CombatRules
    {
        // A weapon's generated damage spans ×10 across rarities; in a fight it is compressed so a rare weapon is felt, not a one-shot.
        public static float Power(float weaponDamage) =>
            weaponDamage <= CombatTuning.ReferenceDamage ? weaponDamage
            : CombatTuning.ReferenceDamage * (float)Math.Pow(weaponDamage / CombatTuning.ReferenceDamage, CombatTuning.PowerCurve);

        // speedFactor: the attacker's own (StatRules.AttackSpeedFactor); the total stays within MaxAttackSpeed.
        public static float AttackSpeed(Loadout l, float speedFactor = 1) => Math.Clamp(l.Speed * speedFactor, CombatTuning.MinAttackSpeed, CombatTuning.MaxAttackSpeed);
        public static float SwingTime(Loadout l, float speedFactor = 1) => CombatTuning.LightSwingTime / AttackSpeed(l, speedFactor) * ShotTimeFactor(l);
        public static float HeavyTime(Loadout l, float speedFactor = 1) => CombatTuning.HeavySwingTime / AttackSpeed(l, speedFactor) * ShotTimeFactor(l);

        // Seconds to draw a bow or single-shot crossbow at this attack speed (AttackSpeed × the statuses' pace).
        public static float DrawTime(float attackSpeed) => Math.Max(CombatTuning.DrawFloor, CombatTuning.DrawBase / attackSpeed);

        // Seconds a single-shot crossbow takes to load its next bolt.
        public static float CrossbowReload(Weapon w) => w.Type == WeaponType.HeavyCrossbow ? AmmoTuning.HeavyCrossbowReload : AmmoTuning.CrossbowReload;

        // What the player's deliberate shot is worth over the plain basic blow: the ammunition's factor for a bow; for a
        // single-shot crossbow the bow's damage per second over its longer reload (a bigger blow); 1 for everything else.
        public static float ShotFactor(Loadout l, float ammo = CombatTuning.DrawnShotDamage) => l.MainProfile.Family switch
        {
            WeaponFamily.Bow => ammo,
            WeaponFamily.Crossbow => ammo * CrossbowReload(l.Main) * l.Main.Traits.Speed / CombatTuning.DrawBase,
            _ => 1,
        };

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

        // Physical shots spend stamina per arrow or bolt (same whether plain or charged); a magic focus's basic attack is free.
        public static float LightVigorCost(Loadout l) =>
            l.IsMagic ? 0
            : l.IsRanged ? (l.MainProfile.Magazine > 0 ? CombatTuning.BoltVigor : CombatTuning.ArrowVigor)
            : CombatTuning.LightVigor * l.VigorFactor;
        public static float HeavyVigorCost(Loadout l, int level) =>
            l.IsMagic ? 0
            : l.IsRanged ? (l.MainProfile.Magazine > 0 ? CombatTuning.BoltVigor : CombatTuning.ArrowVigor)
            : HeavyBase(level) * l.VigorFactor;
        // A focus's basic attack is free; its charged spell spends mana, priced like a heavy blow's vigor.
        public static float HeavyManaCost(Loadout l, int level) => l.IsMagic ? SkillManaCost(l, HeavyBase(level)) : 0;
        static float HeavyBase(int level) => CombatTuning.HeavyVigor + CombatTuning.HeavyVigorPerLevel * (level - 1);

        // The three foci differ: a wand attacks fastest (its Speed trait), an orb casts faster, a grimoire spends less mana.
        public static float SkillManaCost(Loadout l, float cost) => l.MainProfile.Family == WeaponFamily.Grimoire ? cost * CombatTuning.GrimoireManaFactor : cost;
        public static float CastTime(Loadout l, float time) => l.OffProfile?.Family == WeaponFamily.Orb ? time * CombatTuning.OrbCastFactor : time;

        // Effective resource cost factor for a skill: passive factor (Fuente Serena), multiplied by GrimoireManaFactor on mana skills.
        public static float SkillCostFactor(Loadout l, SkillRecipe r, float passiveCostFactor = 1f) =>
            l != null && r != null && SkillRules.IsMagic(r) ? SkillManaCost(l, passiveCostFactor) : passiveCostFactor;
        // Effective preparation factor for a skill: passive factor (Lengua Ágil, Palabra Breve), multiplied by OrbCastFactor on magic skills.
        public static float SkillPrepFactor(Loadout l, SkillRecipe r, float passivePrepFactor = 1f) =>
            l != null && r != null && SkillRules.IsMagic(r) ? CastTime(l, passivePrepFactor) : passivePrepFactor;
        // Effective charge speed for a focus charged spell: base speed × Lengua Ágil × (ChargeTime / CastTime(Orb)).
        public static float SpellChargeSpeed(Loadout l, float baseSpeed, float passiveChargeFactor = 1f) =>
            l != null && l.IsMagic ? baseSpeed * passiveChargeFactor * (CombatTuning.ChargeTime / CastTime(l, CombatTuning.ChargeTime)) : baseSpeed;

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

        public static WeightClass ClassOf(float weight) =>
            weight >= CombatTuning.HeavyFrom ? WeightClass.Heavy : weight >= CombatTuning.MediumFrom ? WeightClass.Medium : WeightClass.Light;

        // The one rule for anything that moves someone: push (Strength + the kg the mover swings + the move's power) against
        // poise (the target's whole kg + Constitution). An exhausted target stands less firm.
        public static ShoveResult Shove(float strength, float gearKg, float power, float targetKg, float targetConstitution, bool exhausted = false) =>
            Outcome(ShoveRatio(Push(strength, gearKg, power), targetKg, targetConstitution, exhausted));

        public static float Push(float strength, float gearKg, float power) =>
            strength * CombatTuning.PushPerStrength + gearKg * CombatTuning.PushPerGearKg + power;

        public static float ShoveRatio(float push, float targetKg, float targetConstitution, bool exhausted = false, float poiseFactor = 1)
        {
            float poise = (targetKg + targetConstitution * CombatTuning.PoisePerConstitution)
                * (exhausted ? CombatTuning.ExhaustedPoiseFactor : 1)
                * poiseFactor;
            return push / Math.Max(1e-3f, poise);
        }

        public static ShoveResult Outcome(float ratio) =>
            ratio >= CombatTuning.ShoveLaunchRatio ? ShoveResult.Launched
            : ratio >= CombatTuning.ShovePushRatio ? ShoveResult.Pushed
            : ratio >= CombatTuning.ShoveStaggerRatio ? ShoveResult.Stagger : ShoveResult.Held;

        // A heavy melee blow's push: Strength, what it swings, and its charge, × the main weapon type's PushFactor.
        public static float HeavyPush(float strength, Loadout l, int level) =>
            Push(strength, l.SwungWeight, CombatTuning.HeavyShovePower[Math.Clamp(level, 1, CombatTuning.ChargeLevels) - 1]) * PushFactor(l.Main.Type);

        // How much a heavy of this weapon type pushes (CombatTuning.NoPush..FullPush). Fists keep the full push until the author
        // says otherwise; ranged weapons and foci never swing a melee heavy.
        public static float PushFactor(WeaponType t) => t switch
        {
            WeaponType.ShortSword or WeaponType.Saber or WeaponType.Sword => CombatTuning.LightPush,
            WeaponType.Greatsword or WeaponType.Katana => CombatTuning.MediumPush,
            WeaponType.Axe or WeaponType.GreatAxe or WeaponType.Mace or WeaponType.GreatMace or WeaponType.Hammer or WeaponType.GreatHammer
                or WeaponType.Knuckles or WeaponType.Gauntlets or WeaponType.Claws => CombatTuning.FullPush,
            _ => CombatTuning.NoPush, // rapier, dagger, spear, halberd (they pierce), and everything that shoots
        };

        // What does not push pierces: a heavy (or charged shot) of these goes through its first target into one behind it.
        public static bool Pierces(Loadout l) => l.MainProfile.Family is WeaponFamily.Dagger or WeaponFamily.Rapier or WeaponFamily.Spear
            or WeaponFamily.Bow or WeaponFamily.Crossbow;

        // The pierced blow on the target behind the first.
        public static Blow Pierced(Blow b) => b.Times(CombatTuning.PierceSecondFactor);

        // Does this enemy blow shove the player? Its heavy, knockback and forced-push blows do (a shot never does).
        public static bool Shoves(EnemyAttack a) => (a.Heavy || a.Knockback || a.ForcedPush > 0f) && !a.Ranged;

        // An enemy blow's push: its Strength, the weapon's kg (or its whole body in a body blow), the blow's power.
        public static float EnemyPush(EnemySpec e, EnemyAttack a) =>
            Push(CombatTuning.EnemyStrength, a.Body ? 0 : e.WeaponWeight, a.Power > 0 ? a.Power : a.Knockback ? CombatTuning.EnemyKnockbackPower : CombatTuning.EnemyHeavyPower)
            + (a.Body ? e.Weight * CombatTuning.PushPerBodyKg : 0);

        // The player's whole weight in a contest: body and gear (all of it: strength makes it lighter to carry, not to push).
        public static float PlayerKg(Loadout l, float bodyKg = CombatTuning.PlayerBodyKg) => bodyKg + l.Weight;

        // A made character's body: its height and build bars; 75 kg with neither set or no look.
        public static float BodyKg(CharacterLook look) => look == null ? CombatTuning.PlayerBodyKg
            : CombatTuning.BodyKgMin + CombatTuning.BodyKgPerHeight * look.Get("height", 50) + CombatTuning.BodyKgPerBuild * look.Get("weight", 50);

        // What an enemy blow does to the player (straight back from the blow: HeavyArc.Thrust; its side only matters to the guard).
        public static Knock KnockOnPlayer(EnemySpec e, EnemyAttack a, Loadout l, float constitution = StatTuning.ReferenceStat, float poiseFactor = 1,
            float bodyKg = CombatTuning.PlayerBodyKg) =>
            KnockOf(ShoveRatio(EnemyPush(e, a), PlayerKg(l, bodyKg), constitution, poiseFactor: poiseFactor), HeavyArc.Thrust, PlayerKg(l, bodyKg));

        // A family's own heavy, with no flick: maces and hammers come down overhead; thrusting weapons and fists drive straight;
        // blades, axes and the rest swing across from the right (right to left).
        public static HeavyArc ArcOf(WeaponFamily f) => f switch
        {
            WeaponFamily.Mace => HeavyArc.Overhead,
            WeaponFamily.Rapier or WeaponFamily.Dagger or WeaponFamily.Spear or WeaponFamily.Gauntlets => HeavyArc.Thrust,
            _ => HeavyArc.Right,
        };

        // The heavy the player releases: the side a flick picked (HeavyFlick), else the family's own. Thrusts keep thrusting and
        // shots fly straight, flick or not.
        public static HeavyArc HeavyArcFor(Loadout l, HeavyArc? flicked)
        {
            if (l.IsRanged) return HeavyArc.Thrust;
            var own = ArcOf(l.MainProfile.Family);
            return own == HeavyArc.Thrust || flicked == null ? own : flicked.Value;
        }

        // Which way a heavy throws what it hits, in the striker's frame (right, forward): a swing from the left sends it to the
        // striker's right and a little ahead, from the right to the left; a thrust or an overhead straight ahead (an overhead
        // launch slams it down where it stands: KnockOf).
        public static (float right, float forward) ThrowDirection(HeavyArc arc) => arc switch
        {
            HeavyArc.Left => (1, CombatTuning.SideSwingForward),
            HeavyArc.Right => (-1, CombatTuning.SideSwingForward),
            _ => (0, 1),
        };

        // The side of the attacker's body a guard meets, from where the defender looks: yawOffset degrees right of the line to the
        // attacker, pitchOffset degrees above it. Turned right it meets a blow from the attacker's left (it arrives on the
        // defender's right), turned left one from its right, up an overhead; within GuardTurnAngle of the line, only the front.
        public static HeavyArc GuardSide(float yawOffset, float pitchOffset) =>
            pitchOffset >= CombatTuning.GuardTurnAngle && pitchOffset >= Math.Abs(yawOffset) ? HeavyArc.Overhead
            : yawOffset >= CombatTuning.GuardTurnAngle ? HeavyArc.Left
            : yawOffset <= -CombatTuning.GuardTurnAngle ? HeavyArc.Right
            : HeavyArc.Thrust;

        // Does a guard on that side meet a heavy from this one? A thrust (or a frontal body blow) is met from any side.
        public static bool GuardMeets(HeavyArc blow, HeavyArc guard) => blow == HeavyArc.Thrust || blow == guard;

        // What a contest's ratio does to a body of targetKg hit along arc. Pushed: moved back (overhead: staggered in place).
        // Launched: thrown through the air and knocked down; an overhead blow slams it into the floor where it stands instead.
        public static Knock KnockOf(float ratio, HeavyArc arc, float targetKg)
        {
            var result = Outcome(ratio);
            bool overhead = arc == HeavyArc.Overhead;
            switch (result)
            {
                case ShoveResult.Pushed: return new Knock(result, overhead ? 0 : CombatTuning.ShovePushDistance);
                case ShoveResult.Launched:
                    if (overhead) return new Knock(result, slamDamage: CombatTuning.SlamDamage, getUp: GetUpTime(targetKg));
                    float d = Math.Min(CombatTuning.LaunchMaxDistance, CombatTuning.LaunchMinDistance + (ratio - CombatTuning.ShoveLaunchRatio) * CombatTuning.LaunchDistancePerRatio);
                    return new Knock(result, d, CombatTuning.LaunchAirtimeBase + d * CombatTuning.LaunchAirtimePerMetre,
                        Math.Min(CombatTuning.LaunchMaxHeight, d * CombatTuning.LaunchHeightPerMetre), 0, GetUpTime(targetKg));
                default: return new Knock(result);
            }
        }

        // Forced push (e.g. Palma Rompeolas): moves any target below HugeWeight a fixed distance regardless of poise;
        // titans at or above HugeWeight are only nudged slightly (Held + HugeNudgeMetres) with no shove or stagger animation.
        public static Knock ForcedKnock(float metres, float targetWeight)
        {
            if (metres <= 0f) return new Knock(ShoveResult.Held);
            if (targetWeight >= SkillTuning.HugeWeight) return new Knock(ShoveResult.Held, SkillTuning.HugeNudgeMetres);
            return new Knock(ShoveResult.Pushed, metres);
        }

        // A launched body t seconds into its flight: metres along the throw and above the floor. It leaves fast and slows
        // (ease-out along the ground) on a parabola that peaks at Height halfway.
        public static (float along, float up) FlightAt(Knock k, float t)
        {
            float u = k.Airtime > 0 ? Math.Clamp(t / k.Airtime, 0, 1) : 1;
            return (k.Distance * (1 - (1 - u) * (1 - u)), 4 * k.Height * u * (1 - u));
        }

        // Its speed along the ground then, in m/s.
        public static float FlightSpeed(Knock k, float t) =>
            k.Airtime > 0 ? 2 * k.Distance / k.Airtime * (1 - Math.Clamp(t / k.Airtime, 0, 1)) : 0;

        // Hitting a wall or obstacle mid-flight, at that speed.
        public static float ImpactDamage(float speed) => Math.Max(0, speed) * CombatTuning.WallImpactDamagePerMps;

        // Seconds knocked down before standing again: heavy bodies are slow to get up.
        public static float GetUpTime(float kg) => CombatTuning.GetUpBase + kg * CombatTuning.GetUpPerKg;

        // A shield bash's blow: weak and blunt; the shove is what it is for.
        public static Blow ShieldBash(Loadout l) =>
            new Blow(l.OffProfile.Value.Damage * CombatTuning.ShieldBashDamage, DamageKind.Blunt, Element.None, 0, CombatTuning.ShieldBashReach, false, 1);

        // The quick step by the kg of gear the stepper feels (StatRules.FeltKg; null: the gear's own). lightBonus: extra metres for
        // WeightClass.Light (Sin Peso).
        public static float DodgeDistance(Loadout l, float lightBonus = 0, float? feltKg = null) =>
            CombatTuning.DodgeDistance * Math.Max(CombatTuning.DodgeDistanceMin, CombatTuning.DodgeDistanceBase + CombatTuning.DodgeDistancePerKg * (feltKg ?? l.Weight))
            + (l.WeightClass == WeightClass.Light ? lightBonus : 0);
        public static float DodgeTime(Loadout l, float heavyPenaltyFactor = 1, float? feltKg = null)
        {
            float factor = CombatTuning.DodgeTimeBase + CombatTuning.DodgeTimePerKg * (feltKg ?? l.Weight);
            if (l.WeightClass == WeightClass.Heavy && factor > 1) factor = 1 + (factor - 1) * heavyPenaltyFactor;
            return CombatTuning.DodgeTime * factor;
        }
        public static float DodgeVigor(Loadout l, float? feltKg = null) =>
            CombatTuning.DodgeVigor * (CombatTuning.DodgeVigorBase + CombatTuning.DodgeVigorPerKg * (feltKg ?? l.Weight));
        // Stamina a second of running.
        public static float SprintVigor(float feltKg) => CombatTuning.SprintVigorBase + CombatTuning.SprintVigorPerKg * Math.Max(0, feltKg);

        // Trotting speed over the unburdened one, by the kg of gear (Loadout.Weight): whatever the Dexterity, plate trots slower.
        public static float GearSpeed(float gearKg) => Math.Max(CombatTuning.GearSpeedMin, 1 - CombatTuning.TrotLossPerKg * Math.Max(0, gearKg));

        // Running speed over trotting speed, by the whole weight in kg (PlayerKg) and the run's Dexterity factor (StatRules.RunDexterity).
        // lossFactor: × the weight's effect (Mula de Carga: PassiveCombat.RunLossFactor).
        public static float RunFactor(float totalKg, float agility = 1, float lossFactor = 1) =>
            Math.Clamp(CombatTuning.RunFactorAtBody - CombatTuning.RunLossPerKg * (totalKg - CombatTuning.PlayerBodyKg) * lossFactor, CombatTuning.RunFactorMin, CombatTuning.RunFactorMax) * agility;

        public static float KindFactor(EnemySpec target, DamageKind kind)
        {
            float f = 1;
            if (target.Species == Species.Slime) f *= kind == DamageKind.Pierce ? CombatTuning.SlimePierce : kind == DamageKind.Blunt ? CombatTuning.SlimeBlunt : 1;
            if (target.Armoured) f *= kind == DamageKind.Slash ? CombatTuning.ArmouredSlash : kind == DamageKind.Blunt ? CombatTuning.ArmouredBlunt : 1;
            return f;
        }

        // Slash, pierce and blunt meet armour and DEF; magic meets DEF MAG and the resistance to its element.
        public static bool IsPhysical(DamageKind kind) => kind != DamageKind.Magic;

        // What a resistance leaves of the damage: 1 − it, the resistance kept within ResistTuning.Min..Max (negative: vulnerable).
        public static float ResistFactor(float resistance) => 1 - Math.Clamp(resistance, ResistTuning.Min, ResistTuning.Max);

        public static Element Opposite(Element e) => e switch
        {
            Element.Fire => Element.Ice, Element.Ice => Element.Fire,
            Element.Lightning => Element.Nature, Element.Nature => Element.Lightning, _ => Element.None,
        };

        // What a blow does to an enemy. guarding: the enemy's guard is up and the blow comes from the front. vigor: the enemy's,
        // paid for a blocked blow by the player's block maths (Defend), a heavy × HeavyGuardVigorFactor × heavyGuardFactor
        // (Rompeguardias); run dry, the guard breaks. null: an endless guard, which only a heavy breaks.
        // A weapon's blow is physical (its kind against that body, then DEF) with its elemental share on top; a magic blow is
        // wholly of its element (none: mana). Magic and elemental damage meet DEF MAG and the target's resistance to the element,
        // and armour never deflects a magic blow.
        public static Wound DamageTo(EnemySpec target, Blow b, bool fromBehind, bool staggered, bool guarding, Vigor vigor = null, double now = 0,
            float heavyGuardFactor = 1)
        {
            bool physical = IsPhysical(b.Kind);
            float magicLeft = (1 - target.Reduction(true)) * ResistFactor(target.Resistance(b.Element));
            float main = physical ? b.Damage * KindFactor(target, b.Kind) * (1 - target.Reduction(false)) : b.Damage * magicLeft;
            float total = main + b.Damage * b.ElementShare * magicLeft;
            bool deflected = false, broken = false;
            if (fromBehind) total *= CombatTuning.BackstabMultiplier;
            else if (guarding && !staggered)
            {
                if (vigor == null && b.Heavy) broken = true;
                else if (vigor == null) { total *= CombatTuning.EnemyGuardFactor; deflected = true; }
                else
                {
                    float costFactor = b.Heavy ? CombatTuning.HeavyGuardVigorFactor * heavyGuardFactor : 1;
                    broken = Defend(total, false, false, false, false, true, true, 0, false, EnemyGuard(target), vigor, now, out float taken,
                        costFactor: costFactor) == DefenceResult.GuardBroken;
                    total = taken;
                    deflected = !broken;
                }
            }
            else if (physical && target.Armoured && !staggered && !b.Heavy)
            {
                total *= CombatTuning.ArmourFrontFactor;
                deflected = true;
            }
            return new Wound(total, deflected, broken);
        }

        // An enemy with a shield stops a projectile (arrow, bolt or spell) outright when the shot comes from within ShieldCoverAngle
        // of its front and it is not open (mid-attack, recovering, flinching or staggered): no damage, no poise, its guard holds.
        // From the flank or the back, or while it is committed, the shot lands as usual (DamageTo).
        public static bool ShieldStopsShot(EnemySpec target, bool projectile, float degreesOffFront, bool open) =>
            projectile && target.HasShield && !open && degreesOffFront <= CombatTuning.ShieldCoverAngle;

        // A shot the shield stops is a blocked hit all the same: it costs the blocker a shield's vigor for all it stops.
        // Blocked, or GuardBroken when that empties it.
        public static DefenceResult ShieldTakesShot(Blow b, Vigor vigor, double now) =>
            Defend(b.Damage, false, false, false, true, true, true, 0, false, (CombatTuning.ShieldReduction, CombatTuning.ShieldVigorPerDamage), vigor, now, out _);

        // An enemy's raised guard as Defend reads it: all but EnemyGuardFactor stopped, paid like the player's shield or weapon guard.
        public static (float reduction, float vigorPerDamage) EnemyGuard(EnemySpec e) =>
            (1 - CombatTuning.EnemyGuardFactor, e.HasShield ? CombatTuning.ShieldVigorPerDamage : CombatTuning.WeaponVigorPerDamage);

        // Stamina cost of one step of an enemy's combo. Plain shots and all recipe skills spend no stamina (vigor skills spend VigorCost on SkillVigor).
        public static float EnemyVigorCost(EnemyAttack a)
        {
            if (a.Recipe != null) return 0;
            return a == EnemyCatalog.ShieldCharge ? CombatTuning.ShieldChargeVigor : a.Ranged || a.Cast ? 0 : a.Heavy ? CombatTuning.EnemyHeavyVigor : CombatTuning.EnemyLightVigor;
        }

        // An enemy's attack against a guard. blockHeld: seconds since the block went up; parryReady: that block opened a parry window.
        // Only a heavy blow can be parried (a basic one is only blocked), never a projectile or a spell. weightRatio: the attacker's
        // weapon over what parries (Loadout.ParryWeight); outweighed, the window narrows and its late part only lessens the blow.
        // vigor is spent here; taken is what gets through. facesBlow: the guard is turned to the heavy's side (GuardMeets); a heavy
        // met from the wrong side cannot be parried and costs MisorientedGuardVigorFactor more to block. Basic blows ignore sides.
        public static DefenceResult Defend(float damage, bool unblockable, bool guardCrush, bool heavy, bool projectile, bool blocking, bool inFront,
            float blockHeld, bool parryReady, (float reduction, float vigorPerDamage) guard, Vigor vigor, double now, out float taken, float weightRatio = 1,
            bool facesBlow = true, float costFactor = 1, float blockReductionBonus = 0)
        {
            taken = damage;
            if (!blocking || !inFront || unblockable) return DefenceResult.Hit;
            bool misoriented = heavy && !facesBlow;
            if (parryReady && heavy && !projectile && !misoriented)
            {
                bool outweighed = weightRatio >= CombatTuning.OutweighedRatio;
                if (blockHeld <= CombatTuning.ParryWindow * (outweighed ? CombatTuning.OutweighedParryFactor : 1))
                {
                    taken = 0;
                    return DefenceResult.Parried;
                }
                if (outweighed && blockHeld <= CombatTuning.ParryWindow)
                {
                    taken = damage * (1 - CombatTuning.PartialParryReduction);
                    return DefenceResult.Blocked;
                }
            }
            float reduction = blockReductionBonus > 0
                ? Math.Max(guard.reduction, Math.Min(CombatTuning.MaxBlockReduction, guard.reduction + blockReductionBonus))
                : guard.reduction;
            float stopped = damage * reduction;
            float cost = stopped * guard.vigorPerDamage * (guardCrush ? CombatTuning.GuardCrushVigorFactor : 1) * (misoriented ? CombatTuning.MisorientedGuardVigorFactor : 1) * costFactor;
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

    // The side a player picks for a heavy with a quick flick of the view while charging: the turn summed over the last
    // FlickWindow seconds; past FlickThreshold degrees on one axis (and FlickDominance times the other) it picks that side,
    // right or left, up or down for an overhead. The first flick holds (the turn back onto the target must not undo it); none
    // leaves the weapon's own arc (CombatRules.HeavyArcFor). Where the view ends up does not matter, only how fast it moved.
    public sealed class HeavyFlick
    {
        const int Samples = 64; // frames kept: more than FlickWindow's worth at any playable frame rate
        readonly float[] times = new float[Samples], xs = new float[Samples], ys = new float[Samples];
        int next, count;
        public HeavyArc? Chosen { get; private set; }

        public void Reset() { count = 0; Chosen = null; }

        // One frame's turn of the view at time now (seconds): dx degrees to the right, dy degrees up.
        public void Add(float now, float dx, float dy)
        {
            if (Chosen != null) return;
            times[next] = now; xs[next] = dx; ys[next] = dy;
            next = (next + 1) % Samples;
            count = Math.Min(Samples, count + 1);
            float x = 0, y = 0;
            for (int i = 0; i < count; i++)
            {
                int j = (next - 1 - i + Samples) % Samples;
                if (now - times[j] > CombatTuning.FlickWindow) break;
                x += xs[j]; y += ys[j];
            }
            float ax = Math.Abs(x), ay = Math.Abs(y);
            if (ax >= CombatTuning.FlickThreshold && ax >= ay * CombatTuning.FlickDominance) Chosen = x > 0 ? HeavyArc.Right : HeavyArc.Left;
            else if (ay >= CombatTuning.FlickThresholdVertical && ay >= ax * CombatTuning.FlickDominance) Chosen = HeavyArc.Overhead;
        }
    }

    // Stamina (Vigor in code, "resistencia" on screen): spent by attacks, shots, dodges and blocked hits; comes back after Delay.
    // The same pool class also backs SkillVigor ("vigor" on screen) and mana.
    public sealed class Vigor
    {
        public float Max { get; private set; }
        public float Regen = CombatTuning.VigorRegen; // per second at recovery 1
        public float Delay = CombatTuning.VigorRegenDelay;
        public float Current { get; private set; }
        double lastSpend = double.NegativeInfinity;

        public Vigor(float max) { Max = Math.Max(0f, max); Current = Max; }

        public void SetMax(float max)
        {
            Max = Math.Max(0f, max);
            if (Current > Max) Current = Max;
        }

        public bool CanAct => Current > 0; // any stamina left lets an action start, even one that costs more (it then empties it)
        public void Spend(float amount, double now)
        {
            Current = Math.Max(0, Current - amount);
            lastSpend = now;
        }
        // recovery: a pace multiplier (mana: Loadout.RecoveryFactor, rest factor, out-of-combat factor, hidden stats).
        public void Tick(float dt, double now, bool blocking, float recovery = 1)
        {
            if (now - lastSpend < Delay) return;
            Current = Math.Min(Max, Current + Regen * recovery * (blocking ? CombatTuning.BlockingRegenFactor : 1) * dt);
        }
        public void Refill() { Current = Max; lastSpend = double.NegativeInfinity; }
        public void Gain(float amount) { if (amount > 0f) Current = Math.Min(Max, Current + amount); }
    }

    // Brawler's combat resource: starts at 0, fills on landing blows and successful parries, and decays after a pause out of combat.
    public sealed class Ki
    {
        public readonly float Max;
        public float Current { get; private set; }
        double lastCombat = double.NegativeInfinity;

        public Ki(float max = CombatTuning.KiMax) { Max = Math.Max(0f, max); Current = 0f; }

        public void RecordCombat(double now) => lastCombat = Math.Max(lastCombat, now);

        public void Gain(float amount, double now)
        {
            if (amount <= 0f) return;
            Current = Math.Min(Max, Current + amount);
            RecordCombat(now);
        }

        // Direct gain (e.g. refund) without altering the combat decay clock.
        public void Gain(float amount)
        {
            if (amount <= 0f) return;
            Current = Math.Min(Max, Current + amount);
        }

        public bool Spend(float amount, double now)
        {
            if (amount < 0f || Current < amount) return false;
            Current = Math.Max(0f, Current - amount);
            RecordCombat(now);
            return true;
        }

        public void Tick(float dt, double now)
        {
            if (dt <= 0f || Current <= 0f) return;
            if (now - lastCombat < CombatTuning.KiDecayDelay) return;
            Current = Math.Max(0f, Current - CombatTuning.KiDecayPerSecond * dt);
        }

        // Meditation while resting: raises ki at RestKiPerSecond up to RestKiCap without lowering higher ki or stamping combat.
        public void Meditate(float dt)
        {
            if (dt <= 0f) return;
            float cap = Math.Min(Max, RestTuning.RestKiCap);
            if (Current >= cap) return;
            Current = Math.Min(cap, Current + RestTuning.RestKiPerSecond * dt);
        }

        // Resets ki to starting (0 by default, or Ki Latente's starting amount); stamps lastCombat when starting > 0 and now is given.
        public void Reset(float starting = 0f, double now = double.NegativeInfinity)
        {
            Current = Math.Clamp(starting, 0f, Max);
            lastCombat = Current > 0f ? now : double.NegativeInfinity;
        }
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

        // Empty and idle (it ran out of ammunition, and some came back): the reload starts now.
        public bool StartReload()
        {
            if (Loaded > 0 || Reloading) return false;
            ReloadLeft = ReloadTime;
            return true;
        }

        // True if a bolt went; emptying it starts the reload.
        public bool Fire()
        {
            if (!Ready) return false;
            Loaded--;
            if (Loaded == 0) ReloadLeft = ReloadTime;
            return true;
        }

        // True on the tick the reload finishes; it loads what there is (available: the bolts carried).
        public bool Tick(float dt, int available = int.MaxValue)
        {
            if (ReloadLeft <= 0) return false;
            ReloadLeft -= dt;
            if (ReloadLeft > 0) return false;
            ReloadLeft = 0;
            Loaded = Math.Clamp(available, 0, Size);
            return true;
        }

        public void Refill(int available = int.MaxValue) { Loaded = Math.Clamp(available, 0, Size); ReloadLeft = 0; }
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
        float curseBonus; // extra cut from Maldición Honda (0 = base CombatTuning.CurseDamageFactor / CurseHealFactor)

        // durationFactor: what the victim's resistance leaves of it (1 − StatRules.StatusResist), further halved by Buff.Bless.
        // seconds: optional override for statuses whose duration comes from a recipe (e.g. SkillEffectKind.Slow) or passive (Ocaso Largo).
        // curseStrengthBonus: extra cut subtracted from CurseDamageFactor and CurseHealFactor (Maldición Honda; 0 at rank 0).
        public void Apply(Status s, float durationFactor = 1, BuffSet buffs = null, float? seconds = null, float curseStrengthBonus = 0f)
        {
            int i = (int)s;
            float factor = durationFactor * (buffs?.StatusDurationFactor ?? 1f);
            float baseTime = seconds ?? s switch
            {
                Status.Burn => CombatTuning.BurnTime,
                Status.Poison => CombatTuning.PoisonTime,
                Status.Bleed => CombatTuning.BleedTime,
                Status.Chill => CombatTuning.ChillTime,
                Status.Slow => CombatTuning.SlowTime,
                Status.Curse => CombatTuning.CurseTime,
                _ => CombatTuning.ShockTime,
            };
            if (factor * baseTime <= 0f) return; // fully resisted (or Bless on it): no time, so no stack either
            // A shorter one (a pierce's light bleed: CombatTuning.LightBleedShare) never cuts a longer one short.
            left[i] = Math.Max(left[i], factor * baseTime);
            stacks[i] = s == Status.Poison ? Math.Min(CombatTuning.PoisonMaxStacks, stacks[i] + 1) : 1;
            if (s == Status.Curse && left[i] > 0f) curseBonus = Math.Max(curseBonus, Math.Max(0f, curseStrengthBonus));
        }

        // Removes the one negative status with the most time remaining; returns which was removed, or null if none.
        public Status? Cleanse()
        {
            int best = -1;
            float longest = 0f;
            for (int i = 0; i < Count; i++)
            {
                if (left[i] > longest) { longest = left[i]; best = i; }
            }
            if (best < 0) return null;
            left[best] = 0f;
            stacks[best] = 0;
            if (best == (int)Status.Curse) curseBonus = 0f;
            return (Status)best;
        }

        // Removes this one status (an antidote on Poison); false when it was not active.
        public bool Remove(Status s)
        {
            int i = (int)s;
            if (left[i] <= 0f) return false;
            left[i] = 0f;
            stacks[i] = 0;
            if (s == Status.Curse) curseBonus = 0f;
            return true;
        }

        public bool Has(Status s) => left[(int)s] > 0;
        public float Remaining(Status s) => left[(int)s];
        public int Stacks(Status s) => left[(int)s] > 0 ? stacks[(int)s] : 0;
        public float CurseBonus => Has(Status.Curse) ? curseBonus : 0f;
        public bool Stunned => Has(Status.Shock);
        // Movement speed multiplier: takes the stronger slowdown when both Chill and Slow are active.
        public float SpeedFactor
        {
            get
            {
                float f = 1f;
                if (Has(Status.Chill)) f = Math.Min(f, CombatTuning.ChillSlow);
                if (Has(Status.Slow)) f = Math.Min(f, CombatTuning.SlowFactor);
                return f;
            }
        }
        // Attack speed multiplier: Chill slows attacking, physical Slow does not.
        public float AttackSpeedFactor => Has(Status.Chill) ? CombatTuning.ChillSlow : 1f;
        // Outgoing damage multiplier: Curse cuts damage dealt by 15 % (more with Maldición Honda).
        public float DamageFactor => Has(Status.Curse) ? Math.Max(0f, CombatTuning.CurseDamageFactor - curseBonus) : 1f;
        // Incoming healing multiplier: takes the stronger cut when both Curse and Poison are active (never multiplies).
        // Poison's healing cut is the coordinator's provisional reading of "veneno cortacura" (2026-11-22); revert by removing the Poison check or setting CombatTuning.PoisonHealFactor = 1f.
        public float HealReceivedFactor
        {
            get
            {
                float f = 1f;
                if (Has(Status.Curse)) f = Math.Min(f, Math.Max(0f, CombatTuning.CurseHealFactor - curseBonus));
                if (Has(Status.Poison)) f = Math.Min(f, CombatTuning.PoisonHealFactor);
                return f;
            }
        }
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
                if (left[i] <= 0)
                {
                    left[i] = 0;
                    stacks[i] = 0;
                    if (i == (int)Status.Curse) curseBonus = 0f;
                }
            }
            return damage;
        }

        public void Clear() { Array.Clear(left, 0, Count); Array.Clear(stacks, 0, Count); curseBonus = 0f; }
    }
}
