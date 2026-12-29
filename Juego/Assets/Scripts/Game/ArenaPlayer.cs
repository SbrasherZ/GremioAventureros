using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The player in the arena: first-person movement, the basic chain, charged heavies, block and parry, the dodge step,
// health, vigor (mana with a magic focus) and statuses. Rules and numbers come from Core (CombatRules, CombatTuning); this turns input into them.
// Left click: a basic blow (clicks in a row chain up to three); held: charges a heavy, released: strikes (a heavy shoves what
// it hits by the weight contest). Right click held: guard up (not with a bow or crossbow); its first moment parries a heavy
// blow; with a shield, a left click then bashes. Space: a quick step in the direction held (back if none), shorter and dearer the heavier the loadout.
// A bow or single-shot crossbow (Loadout.Draws) instead: right held draws (shown as a Charge); drawn, a left click looses an
// arrow, held it over-draws through the charge levels and its release looses the charged shot; one arrow per draw.
// Shift held: run, for a little vigor per second. Guard or a step while charging cancels the heavy: a feint. What enemies can see is announced through Moved.
// Health, vigor, mana, damage, critical hits, shoves and resistances come from the character's stats (Stats, StatRules).
// 1-5 (through the arena): skills, run from their recipes (Core/Skills.cs) by UseSkill.
public sealed partial class ArenaPlayer : MonoBehaviour
{
    public const float Speed = GaitTuning.StandardSpeed, Sensitivity = 0.1f, Radius = 0.4f, EyeHeight = 1.62f;
    // Airborne: thrown by an enemy's blow (CombatRules.KnockOnPlayer); Down: knocked down, getting up. No input in either.
    public enum Action { Idle, Swing, Charge, Heavy, Dodge, Stagger, Dead, Airborne, Down }
    // The view when thrown or knocked down: kept gentle (the body moves, the camera only tilts a little, never spins).
    const float AirPitch = 6, DownEyeDrop = 0.9f, DownPitch = 10, DownRoll = 8; // metres, degrees
    const float DownDropShare = 0.1f, GetUpShare = 0.35f; // of the get-up time: falling to the floor, rising again
    const float Fov = 70, DrawFov = 62, FovEase = 40; // degrees; drawing a bow narrows the view, eased at FovEase degrees a second
    public const float SitEyeDrop = 0.55f;       // metres the camera lowers while resting
    public const float SitCameraTime = 0.8f;     // seconds for the camera to lower into a sit
    public const float StandUpTime = 1.2f;       // seconds for a normal stand-up (one press of W)
    public const float StandUpFastTime = 0.45f;  // seconds for a fast stand-up (double-tap W or hit while resting)
    public const float DoubleTapWindow = 0.3f;   // seconds between two W presses to trigger fast stand-up

    ArenaBootstrap arena;
    CharacterController body;
    Transform cam;
    float eyeHeight = EyeHeight; // the standing eye's height above the feet: the body's own when it has one
    public FirstPersonBody Body { get; private set; }
    public Camera View { get; private set; }
    public FirstPersonRig Rig { get; private set; }
    public Loadout Loadout { get; private set; }
    // The bolts of a repeating crossbow, or the one bolt of a single-shot crossbow (loaded again after each shot, walking slowly); null for everything else.
    public Magazine Magazine { get; private set; }
    // Arrows or bolts for a bow or crossbow (Core/Ammo.cs): the Boss's own pack, or endless wooden ones for a loadout picked in
    // the arena (free arena, tests); null for everything else.
    public Quiver Quiver { get; private set; }
    readonly System.Random ammoRng = new System.Random();
    float nextNoAmmoNote;
    int AmmoLeft => Quiver?.Count ?? int.MaxValue;
    public bool HasAmmo => Quiver == null || !Quiver.Empty;
    bool LoadsBolt => Loadout.MainProfile.Family == WeaponFamily.Crossbow;
    // What a deliberate shot is worth over the plain basic with the ammunition loaded (CombatRules.ShotFactor).
    float AmmoFactor => Quiver?.DamageFactor ?? CombatTuning.DrawnShotDamage;
    public float ShotFactor => CombatRules.ShotFactor(Loadout, AmmoFactor);

    void NoAmmo()
    {
        if (Time.time < nextNoAmmoNote) return;
        nextNoAmmoNote = Time.time + 1f;
        Note?.Invoke(Quiver.Kind == AmmoKind.Arrow ? "sin flechas" : "sin virotes");
    }

    // One arrow or bolt leaves the pack; the guild is told (it boots again from its save).
    void SpendAmmo()
    {
        string id = Quiver?.Take();
        if (id != null && !Quiver.Endless) ArenaBootstrap.AmmoSpent(id, 1);
    }

    // The next material carried (key N in the arena).
    public string CycleAmmo() => Quiver == null || Quiver.Endless ? null : Quiver.Cycle();

    // The fight is over (or the arena is left): half of what was shot comes back to the pack, by chance.
    public void RecoverAmmo()
    {
        if (Quiver == null || Quiver.ShotCount == 0 || !Alive) return;
        int total = 0;
        foreach (var (id, count) in Quiver.Recover(ammoRng))
        {
            ArenaBootstrap.AmmoSpent(id, -count);
            total += count;
        }
        Note?.Invoke($"recuperas {total} {(Quiver.Kind == AmmoKind.Arrow ? "flechas" : "virotes")}");
    }
    public StatBlock Stats { get; private set; } = StatBlock.Reference();
    // Vigor is stamina in code (shown on screen as "resistencia"); SkillVigor is the skill resource (shown as "vigor").
    public Vigor Vigor { get; private set; }
    public Vigor SkillVigor { get; private set; }
    public Vigor Mana { get; private set; } // spent by magic skills and charged focus spells
    public Ki Ki { get; private set; } = new Ki(); // Brawler's combat resource: 0 at fight start, gained on hits and parries
    public readonly StatusSet Statuses = new StatusSet();
    public readonly CombatComboState Combo = new CombatComboState();
    public readonly WeaponActiveState WeaponActive = new WeaponActiveState();
    public WeaponPassiveBonus WeaponPassives => WeaponPassiveRules.Evaluate(Loadout?.Main, Loadout?.Off);
    public ArmourSetSummary ArmourSetBonus => ArmourSetRules.Evaluate(ArenaBootstrap.BossGear?.Armour);
    public void AddShake(float amount) => shake = Mathf.Max(shake, Mathf.Clamp01(amount));
    public readonly BuffSet Buffs = new BuffSet();
    public readonly StatSheet Sheet = new StatSheet();
    public readonly Barrier Barrier = new Barrier(); // takes all incoming damage first (Damage)
    public readonly CombatAlert CombatAlert = new CombatAlert();
    public bool InAlert => CombatAlert.IsAlert(Time.timeAsDouble);
    public bool Resting { get; private set; }
    public bool StandingUp { get; private set; }
    public float SitWeight { get; private set; } // 0 standing .. 1 seated, for camera drop and body presentation
    public event System.Action<bool> RestingChanged;
    public bool LastStandUpFast { get; private set; } // the last (or current) stand-up is the fast one; companions match it
    // Keys 1-5 (ArenaPlayer.UseSkill): a class's recipes (Core/Skills.cs), the Warrior's until the arena sets another
    // (UseSkillSet). Unlock levels are enforced against Stats.Level.
    public SkillBar Skills { get; private set; } = new SkillBar(SkillCatalog.Warrior);
    public void UseSkillSet(SkillRecipe[] set, int choices = int.MaxValue) { if (Skills.Slots != set) Skills = new SkillBar(set, choices); }
    // Passive ranks (Core/Passives.cs), the guild's (ArenaBootstrap.SelectBossLoadout) or the practice build panel's; each modifier is read where its rule is.
    public readonly PassiveCombat Passives = new PassiveCombat(new PassiveBuild());
    public SkillCast Cast { get; private set; } // the skill being performed; its motion is shown as a Swing or a Heavy
    int castSlot = -1;
    SkillUse castUse; // per-use passive state for Cast (Sobrecarga, Proyectil Extra, Economía Arcana)
    float dashLeft, dashSpeed, dashSign = 1; // a skill's self dash: metres left, speed, +1 ahead or -1 back
    float skillDodgeDistance; // > 0 while an InvulnerableDash skill (e.g. fleeting_step) uses Action.Dodge
    SkillRecipe pendingDashRecipe; // grants its buffs when the invulnerable dash finishes
    ArenaEnemy mark; // a homing skill's target, taken at cast
    SkillRecipe riposteRecipe;
    SkillUse riposteUse;
    float riposteLeft;
    public float StealthLeft { get; private set; }
    public bool Hidden => StealthLeft > 0;
    public bool HiddenFrom(float flatDistance) => SkillRules.StealthHolds(StealthLeft, flatDistance);
    // Areas still landing their hits on their own clock (a recipe with an Interval): where, which recipe, any mark and the cast's passive state.
    readonly System.Collections.Generic.List<(SkillPulse pulse, SkillRecipe recipe, Vector3 at, ArenaEnemy mark, SkillUse use)> pulses = new();
    float lastMaxHealth;
    float kiAtCast;
    public float Health { get; private set; }
    bool ShieldOrHeavy => Loadout != null && (Loadout.HasShield || Loadout.WeightClass == WeightClass.Heavy);
    public float MaxHealth => StatRules.MaxHealth(Stats) * Passives.MaxHealthFactor(ShieldOrHeavy) * Sheet.Factor(HiddenStat.MaxHealth) * CurrentSurvival().MaxHealthMult;
    public bool GodMode;       // hits land and are shown but take no health (the scripted bot)
    public bool InputEnabled = true;
    // The weapon put away or in the hand (author, 2026-11-28). Outside it starts put away and the first click draws it.
    public readonly Sheath Sheath = new Sheath();
    public bool InTown;                 // hook: no place the arena plays is a town yet
    public int Karma = Sheath.NoKarma;  // hook: karma is not data yet
    bool sheathShown = true;            // what the rig and the body last showed: put away
    public bool Sprinting { get; private set; }
    public bool WalkToggled { get; private set; } // Z: walk at GaitTuning.WalkSpeed instead of the standard trot; Shift still runs
    public bool Sneaking { get; private set; }
    float lastCombatNoiseAt = float.NegativeInfinity;
    public MoveNoise Noise
    {
        get
        {
            if (!Alive) return MoveNoise.Still;
            if (Attacking || Cast != null || Time.time - lastCombatNoiseAt <= SenseTuning.FightingNoiseWindow) return MoveNoise.Fighting;
            if (Current == Action.Dodge) return MoveNoise.Running;
            if (HorizontalSpeed <= 0.05f) return MoveNoise.Still;
            if (Sprinting) return MoveNoise.Running;
            if (Sneaking) return MoveNoise.Sneaking;
            return MoveNoise.Walking;
        }
    }
    void MarkCombatNoise() => lastCombatNoiseAt = Time.time;
    public void MarkActionNoise() => MarkCombatNoise();
    // Critical hits: Core's rule with the randomness injected; a fixed seed so a test run repeats.
    public System.Random Rng = new System.Random(CritSeed);
    const int CritSeed = 20261117;

    public Action Current { get; private set; }
    public float ActionTime { get; private set; } // seconds in the current action
    float actionLength;
    public float Progress { get; private set; }   // 0..1 through a swing, a heavy or a dodge
    public int ComboStep { get; private set; }
    public int ChargeLevel { get; private set; }
    public void ChargeChime(int level) => arena.Fx.ChargeChime(level);
    public float ChargeProgress { get; private set; }
    // A bow's draw (Loadout.Draws, a Charge): 0..1 through CombatRules.DrawTime; at 1 it is drawn and a left click looses.
    public float DrawProgress { get; private set; }
    public bool Drawn => Current == Action.Charge && Loadout.Draws && DrawProgress >= 1;
    public int LastHand { get; private set; } = -1;
    public bool Blocking { get; private set; }
    public float BlockWeight { get; private set; } // 0..1, eased, for the arms
    // A crossbow raises no guard (Loadout.CanGuard): its right button shoulders it and aims down it, the view narrowed like a drawn bow's.
    public bool Aiming { get; private set; }
    public float AimWeight { get; private set; } // 0..1, eased over AimRaiseTime, for the arms
    const float AimRaiseTime = 0.15f;              // s to bring the crossbow from the hip to the eye
    // Burns, poison and bleed hurt every frame; their number pops once per this many seconds with the sum (pasada 3, n.º 2).
    const float DotFloaterSeconds = 1f;
    float dotUnshown, dotUnshownFor;
    Status dotKind;
    // A click with the weapon put away draws it and swings the moment it is out (an auto-draw on attack, pasada 3, n.º 1).
    bool swingWhenDrawn;
    public float ParryFlick => parryReady && Blocking ? Mathf.Clamp01(1 - (Time.time - blockStart) / CombatTuning.ParryWindow) : 0;
    public bool Whiffed { get; private set; }      // the heavy in recovery missed: goblins punish it
    public bool InHeavyRecovery => Current == Action.Heavy && Progress > CombatTuning.HeavyHitAt;
    public bool Attacking => Current is Action.Swing or Action.Heavy;
    public bool Invulnerable => Current == Action.Dodge && (pendingDashRecipe != null || ActionTime < StatRules.DodgeInvulnerable(Stats, Passives.DodgeInvulnerableBonus)); // Paso Fugaz: all the way through
    public bool Alive => Current != Action.Dead;
    public float HorizontalSpeed { get; private set; }
    public float TurnRate { get; private set; }
    public float PitchRate { get; private set; }
    public Vector3 DodgeShift { get; private set; }
    public Vector3 Forward => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
    public float Yaw => yaw;
    // Where the heavy charging or swinging now comes from: the side a flick of the view picked while charging, else the
    // weapon's own (CombatRules.HeavyArcFor). The arms and the HUD show it.
    public HeavyArc HeavyArc => Current == Action.Charge && Loadout != null ? CombatRules.HeavyArcFor(Loadout, flick.Chosen) : releasedArc;

    // For the HUD, the debug numbers and the tests.
    public event System.Action<int, bool> Swung;              // hand (0 main, 1 off, 2 both), heavy
    public event System.Action<string> Note;                   // a line for the "show numbers" log
    public event System.Action<PlayerMove> Moved;              // what enemies can see: the move's animation has started
    public DefenceResult? LastDefence { get; private set; }
    public float LastTaken { get; private set; }
    public ShoveResult? LastShove { get; private set; }
    public int Hits { get; private set; }

    Blow pendingBlow;
    readonly HeavyFlick flick = new HeavyFlick();
    HeavyArc releasedArc = HeavyArc.Thrust;
    bool resolved, buffered, held, parryReady;
    bool arrowSpent, overdraw; // a draw's arrow loosed (let the right button go to nock the next); the left held on a full draw
    bool inPlayerBlow, killedInBlow; // defers Desvanecer until after EndStealth on the killing blow
    readonly ViewBob viewBob = new ViewBob();
    float pressTime, comboUntil = -1, blockStart, lastParryOpen = -10, shake, kick, assistLeft, staggerLength, lastMove, counterUntil = -1, bashReadyAt;
    int guardSeen; // "guard" moves already shown for the guard held now
    float yaw, pitch;
    float standUpDuration = StandUpTime;
    double lastStandTapAt = double.NegativeInfinity;
    Vector3 dodgeDir, flightDir;
    Knock flight;
    float flightAlong;
    ScarSource knockSource;

    const float BodyHalfHeight = 0.9f;
    const float GroundRayStep = 0.25f;
    const int GroundRayRefineSteps = 5;

    public static ArenaPlayer Create(ArenaBootstrap arena, Vector3 at, float yaw)
    {
        var go = new GameObject("Jugador");
        go.transform.position = arena ? arena.OnGround(at, BodyHalfHeight) : at + Vector3.up * BodyHalfHeight;
        var p = go.AddComponent<ArenaPlayer>();
        p.arena = arena;
        arena.EnemyKilled += p.OnEnemyKilled;
        p.yaw = yaw;
        p.body = go.AddComponent<CharacterController>();
        p.body.height = 1.8f;
        p.body.radius = Radius;
        // Enemies and companions give way to the player; Paso Fugaz goes through them.
        CrowdMember.Add(go, Radius, CrowdTuning.SpotRank).Presence = () => p.Alive
            && !(p.Current == Action.Dodge && p.skillDodgeDistance > 0f);
        var cam = new GameObject("Camara", typeof(Camera), typeof(AudioListener));
        p.cam = cam.transform;
        p.cam.SetParent(go.transform, false);
        p.cam.localPosition = new Vector3(0, p.eyeHeight - 0.9f, 0);
        p.View = cam.GetComponent<Camera>(); CombatStar.Eye = p.View;
        p.View.nearClipPlane = 0.03f;
        p.View.fieldOfView = Fov;
        GraphicsApplier.SetOutingCamera(p.View);
        p.Rig = FirstPersonRig.Create(p.cam, p);
        p.SetStats(p.Stats);
        return p;
    }

    void Awake()
    {
        Passives.Build.Changed += SyncMaxHealth;
    }

    // The Boss's own body seen from the eyes (FirstPersonBody), made from its look and the plate it wears; the camera takes its eye height.
    public void AttachBody(CharacterLook look, BossGear gear, AdventurerClass? cls = null)
    {
        if (Body) Destroy(Body.Figure.gameObject);
        var root = new GameObject("CuerpoJefe").transform;
        root.SetParent(transform, false);
        root.localPosition = new Vector3(0, AdventurerFigure.FeetBelowRoot - body.height / 2, 0); // the figure hangs 1 m below its root; the player's origin is half a body above the floor
        var figure = GuildBootstrap.BuildBossCombatFigure(root, look, gear, hideHelmet: false, cls);
        figure.RigArms();
        Body = FirstPersonBody.Create(figure, cam, transform, Rig, () => Attacking || Cast != null || Blocking || Aiming || Current == Action.Charge);
        eyeHeight = Body.EyeHeightAboveFeet;
        if (Loadout != null) { Body.OnEquip(Loadout); Body.SetSheathed(!Sheath.InHand); }
    }

    (float physical, float magical) wornDefence; // of the last EquipBoss

    // ammo: the pack the arrows or bolts come from (the Boss's own); null: endless wooden ones.
    // sameFight: something else was changed in the middle of it; a weapon that stays in the hand keeps its bolts, its reload and what it shot.
    public void Equip(Loadout l, BossGear ammo = null, bool sameFight = false)
    {
        bool keepsWeapon = sameFight && Loadout != null && ReferenceEquals(Loadout.Main, l.Main);
        if (!keepsWeapon) RecoverAmmo();
        Loadout = l;
        Sheet.Add(HiddenStat.PhysicalDefence, DefenceRules.Defence(l.Armour, l.ArmourTier, false), StatSources.ArmourSource);
        Sheet.Add(HiddenStat.MagicalDefence, DefenceRules.Defence(l.Armour, l.ArmourTier, true), StatSources.ArmourSource);
        if (!keepsWeapon)
        {
            Quiver = Ammo.KindFor(l.MainProfile.Family) is AmmoKind kind ? new Quiver(kind, ammo) : null;
            Magazine = l.MainProfile.Magazine > 0 ? new Magazine(l.MainProfile.Magazine, l.MainProfile.Reload)
                : LoadsBolt ? new Magazine(1, CombatRules.CrossbowReload(l.Main)) : null;
            Magazine?.Refill(AmmoLeft);
        }
        if (l.MainProfile.Family == WeaponFamily.Gauntlets) Sheath.DrawNow(); // worn, never put away
        Rig.Equip(l);
        if (Body) { Body.OnEquip(l); Body.SetSheathed(!Sheath.InHand); }
        sheathShown = !Sheath.InHand;
        SyncMaxHealth();
        EndRestImmediate();
        Reset(Action.Idle);
        ComboStep = 0;
    }

    // The Boss's own gear: its weapons and armour weight class, with the defence of the pieces actually worn (none worn: none).
    // An empty main hand fights with the fists. sameFight: in the middle of an outing, only what changed. False, changing nothing, without gear.
    public bool EquipBoss(BossGear gear, bool sameFight = false)
    {
        var l = gear?.CombatLoadout();
        if (l == null) return false;
        if (sameFight && Loadout != null && ReferenceEquals(Loadout.Main, l.Main) && ReferenceEquals(Loadout.Off, l.Off) && Loadout.Armour == l.Armour
            && Loadout.ArmourTier == l.ArmourTier && Loadout.ArmourKg == l.ArmourKg && wornDefence == (gear.PhysicalDefence, gear.MagicalDefence)) return true; // a potion moved, bolts chosen: nothing worn changed
        Equip(l, gear, sameFight);
        wornDefence = (gear.PhysicalDefence, gear.MagicalDefence);
        Sheet.RemoveSource(StatSources.ArmourSource);
        Sheet.Add(HiddenStat.PhysicalDefence, gear.PhysicalDefence, StatSources.ArmourSource);
        Sheet.Add(HiddenStat.MagicalDefence, gear.MagicalDefence, StatSources.ArmourSource);
        return true;
    }

    // A new build: health, stamina (Vigor), SkillVigor and mana from it, all full; ki starts at StartingKi.
    public void SetStats(StatBlock stats)
    {
        Stats = stats;
        Vigor = new Vigor(StatRules.MaxStamina(stats) * Sheet.Factor(HiddenStat.MaxStamina)) { Regen = CombatTuning.VigorRegen };
        SkillVigor = new Vigor(CombatTuning.SkillVigorMax * Sheet.Factor(HiddenStat.MaxSkillVigor)) { Regen = CombatTuning.SkillVigorRegen, Delay = CombatTuning.SkillVigorRegenDelay };
        Mana = new Vigor(StatRules.MaxMana(stats) * Sheet.Factor(HiddenStat.MaxMana)) { Regen = StatRules.ManaRegen(stats, InAlert) };
        Ki.Reset(Passives.StartingKi, Time.timeAsDouble);
        lastMaxHealth = MaxHealth;
        Health = lastMaxHealth;
    }

    // Points spent mid-outing in the Tab inventory: the new stats, with the pools rescaled and nothing refilled.
    public void UpdateStats(StatBlock stats)
    {
        Stats = stats;
        SyncPoolMaxes();
    }

    public SurvivalSnapshot CurrentSurvival()
    {
        var g = ArenaBootstrap.BossGuild;
        if (g == null) return SurvivalRules.Evaluate(NeedsTuning.Full, NeedsTuning.Full);
        var adv = g.PlayerAdventurer;
        if (adv != null) return SurvivalRules.Evaluate(adv.Hunger, adv.Thirst, adv.FoodBuff);
        return SurvivalRules.Evaluate(g.BossHunger, g.BossThirst, g.BossFoodBuff);
    }

    void SyncPoolMaxes()
    {
        SyncMaxHealth();
        var surv = CurrentSurvival();
        Vigor.SetMax(StatRules.MaxStamina(Stats) * Sheet.Factor(HiddenStat.MaxStamina) * surv.MaxStaminaMult);
        SkillVigor.SetMax(CombatTuning.SkillVigorMax * Sheet.Factor(HiddenStat.MaxSkillVigor));
        Mana.SetMax(StatRules.MaxMana(Stats) * Sheet.Factor(HiddenStat.MaxMana) * surv.MaxManaMult);
    }

    // Keeps current health at the same share of MaxHealth when equipment or passives change it, without exceeding MaxHealth or killing a living player.
    public void SyncMaxHealth()
    {
        float next = MaxHealth;
        float prev = lastMaxHealth;
        lastMaxHealth = next;
        if (!Alive || prev <= 0f || Mathf.Approximately(prev, next)) return;
        Health = PassiveCombat.RescaleHealth(Health, prev, next);
    }

    // A status, shortened by the stats' resistance and Blessing.
    public void Afflict(Status s, float? seconds = null) =>
        Statuses.Apply(s, (1 - StatRules.StatusResist(Stats, s)) * Passives.StatusFactor, Buffs, seconds);

    bool UsesKi => Skills != null && Skills.Slots.Length > 0 && Skills.Slots[0].Resource == SkillResource.Ki;

    void GainKi(float amount, double now)
    {
        if (amount <= 0f) return;
        float scaled = amount * Passives.KiGainFactor;
        float before = Ki.Current;
        Ki.Gain(scaled, now);
        float gained = Ki.Current - before;
        if (UsesKi && gained > 0f) Note?.Invoke($"ki +{gained:0.#} ({Ki.Current:0}/{Ki.Max:0})");
    }

    // Restores up to amount health on the living player (obeying Curse/Poison healing cuts), capped at MaxHealth; returns health actually restored.
    public float Heal(float amount)
    {
        if (!Alive || amount <= 0f) return 0f;
        float before = Health;
        Health = SkillRules.Heal(Health, MaxHealth, amount * Sheet.HealingReceivedFactor, Statuses);
        return Health - before;
    }

    // Removes the longest-remaining negative status from the living player; returns which was removed, or null.
    public Status? Cleanse()
    {
        if (!Alive) return null;
        return Statuses.Cleanse();
    }

    // Grants Blessing to the living player, halving incoming status durations.
    public void Bless(float seconds = SkillTuning.BuffTime)
    {
        if (!Alive || seconds <= 0f) return;
        Buffs.Apply(Buff.Bless, seconds);
    }

    // Raises a barrier over the living player (an ally's Barrera Protectora, or its own); false if a stronger one stands.
    public bool Shield(float points, float seconds, string owner = null) => Alive && Barrier.Raise(points, seconds, owner);

    // Fortificación: flat physical defence for a while (StatSheet; adding again refreshes it, no stacking).
    public void Fortify(float seconds = FortifyTuning.Seconds)
    {
        if (!Alive || seconds <= 0f) return;
        Sheet.Add(HiddenStat.PhysicalDefence, FortifyTuning.Defence, StatSources.Fortify, seconds);
        Note?.Invoke($"Fortificación +{FortifyTuning.Defence:0} de defensa {seconds:0.#} s");
    }

    public float DrinkManaPotion()
    {
        if (!Alive || Mana == null) return 0f;
        float gained = PotionRules.ApplyMana(Mana);
        Note?.Invoke($"Poción de maná: +{gained:0.#} maná ({Mana.Current:0}/{Mana.Max:0})");
        return gained;
    }

    public float DrinkVigorPotion()
    {
        if (!Alive || SkillVigor == null) return 0f;
        float gained = PotionRules.ApplyVigor(SkillVigor);
        Note?.Invoke($"Poción de vigor: +{gained:0.#} vigor ({SkillVigor.Current:0}/{SkillVigor.Max:0})");
        return gained;
    }

    // A timed buff on the player: BuffSet keeps its timer; the sheet copies its hidden-stat share at once (and every frame in
    // Update, which also catches buffs written straight into Buffs, like Reflejos' Celeridad).
    public void Grant(Buff b, float? seconds = null)
    {
        Buffs.Apply(b, seconds);
        Sheet.SyncBuffs(Buffs);
    }

    // Attack speed from Dexterity, for physical attacks only (a spell keeps the focus's pace).
    // Celeridad and Frenesí speed every attack, their bonuses added in the sheet; Carcaj Ligero a bow's or crossbow's.
    float SpeedFactor => (Loadout.IsMagic ? 1 : StatRules.AttackSpeedFactor(Stats)) * Sheet.AttackSpeedFactor * QuiverFactor;
    float QuiverFactor => Loadout.IsRanged && !Loadout.IsMagic ? Passives.QuiverFactor : 1;
    // The draw has its own Dexterity weight and no MaxAttackSpeed cap: only DrawFloor stops it.
    public float DrawSpeed => Loadout.Speed * StatRules.DrawSpeedFactor(Stats) * Sheet.ReloadSpeedFactor * Statuses.AttackSpeedFactor * QuiverFactor;

    // Headless test setup and non-crit blow query for EditMode parity tests against SkillRules.ExpectedHit.
    public void EquipHeadlessForTest(Loadout l, StatBlock stats, BossGear ammo = null)
    {
        Loadout = l;
        Quiver = Ammo.KindFor(l.MainProfile.Family) is AmmoKind kind ? new Quiver(kind, ammo) : null;
        Stats = stats;
        Passives.Build.Clear();
    }

    public Blow SkillBlowNonCritForTest(SkillRecipe r) => SkillBlow(r, suppressCrit: true);

    // On top of the stats' own chance: the gear's sheet, food, the guild's bonuses, the style combo the HUD shows and the weapon's passive.
    public float ExtraCrit => Sheet.Total(HiddenStat.CritChance) + CurrentSurvival().CritBonus + Bonuses.Crit + Combo.CritBonus + WeaponPassives.CritBonus;

    // The blow with this build's potency (omitted for a focus's basic attack), Fortaleza, Maldición, Concentración, Luz Severa and, if it crits, the critical multiplier.
    Blow WithStats(Blow b, bool forceCrit = false, bool basicFocus = false, bool suppressCrit = false)
    {
        var surv = CurrentSurvival();
        bool crit = !suppressCrit && StatRules.RollCrit(Stats, Rng, forceCrit, ExtraCrit);
        var weapon = b.Hand == 1 ? Loadout.Off : Loadout.Main;
        bool magic = weapon.Traits.Damage == DamageKind.Magic;
        float critMultFactor = Passives.CritMultiplierFactor;
        float critMultBonus = Sheet.Total(HiddenStat.CritMultiplier);
        float critMult = StatRules.CritMultiplier(Stats, magic, critMultFactor, critMultBonus);
        if (crit) Note?.Invoke("¡crítico!");
        // Fortaleza and any physical or magical damage bonus come from the sheet (StatSheet.DamageFactor), plus hunger/food Strength mult on physical hits.
        float extra = Sheet.DamageFactor(magic) * Statuses.DamageFactor * Passives.ConcentrationFactor(Time.timeAsDouble) * (magic ? 1f : surv.StrengthMult);
        return b.Times(SkillRules.BlowStatMultiplier(Stats, weapon, b.Element, Passives, crit, critMultBonus, !basicFocus, extra))
            .WithCrit(crit, critMult);
    }

    // Back to full, at a spot, for a new wave.
    public void Restore(Vector3 at, float facing)
    {
        Statuses.Clear();
        Buffs.Clear();
        Barrier.Clear();
        Sheet.RemoveSource(StatSources.Fortify);
        Sheet.SyncBuffs(Buffs);
        SyncPoolMaxes();
        lastMaxHealth = MaxHealth;
        Health = lastMaxHealth;
        Vigor.Refill();
        SkillVigor.Refill();
        Mana.Refill();
        Ki.Reset(Passives.StartingKi, Time.timeAsDouble);
        Magazine?.Refill(AmmoLeft);
        Skills.Reset();
        pulses.Clear();
        Passives.Reset();
        CombatAlert.Reset();
        EndRestImmediate();
        Sneaking = false;
        StealthLeft = 0;
        ClearRiposte();
        lastCombatNoiseAt = float.NegativeInfinity;
        Reset(Action.Idle, false);
        Teleport(at);
        yaw = facing;
        pitch = 0;
    }

    public void Teleport(Vector3 at)
    {
        body.enabled = false; // a CharacterController overwrites a plain transform move
        transform.position = arena ? arena.OnGround(at, BodyHalfHeight) : at + Vector3.up * BodyHalfHeight;
        body.enabled = true;
    }

    // Moves to a new room's start without touching health, vigor, mana, statuses, buffs or cooldowns.
    public void PlaceAt(Vector3 at, float facing)
    {
        Blocking = false;
        ClearRiposte();
        held = false;
        Sprinting = false;
        Sneaking = false;
        EndRestImmediate();
        Reset(Action.Idle, false);
        Teleport(at);
        yaw = facing;
        pitch = 0;
        Apply();
    }

    // Rests at a Safe room's campfire: full health, stamina, vigor and mana.
    public void Rest()
    {
        SyncPoolMaxes();
        lastMaxHealth = MaxHealth;
        Health = lastMaxHealth;
        Vigor.Refill();
        SkillVigor.Refill();
        Mana.Refill();
        Ki.Reset(Passives.StartingKi, Time.timeAsDouble);
        Magazine?.Refill(AmmoLeft);
        Statuses.Clear();
        EndRestImmediate();
    }

    // Aim helper for the bot and the tests: turn at once to look at a point.
    public void LookAt(Vector3 point)
    {
        var d = point - cam.position;
        yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -HeadLookTuning.LookUpMax, HeadLookTuning.LookDownMax);
        Apply();
    }

    // Screenshots: hold a moment of an action still (time frozen) so the arms can be seen mid-swing, charging or guarding.
    public void PoseForShot(Action a, float progress, int step, int chargeLevel, bool blocking)
    {
        Reset(a, false);
        Progress = progress;
        ComboStep = step;
        ChargeLevel = chargeLevel;
        ChargeProgress = chargeLevel / (float)CombatTuning.ChargeLevels;
        ActionTime = 1;
        // The right button's pose: a guard, or with a crossbow the aim (a bow's draw is PoseForDraw).
        Blocking = blocking && Loadout.CanGuard;
        BlockWeight = Blocking ? 1 : 0;
        Aiming = blocking && !Loadout.CanGuard && !Loadout.Draws;
        AimWeight = Aiming ? 1 : 0;
        blockStart = Time.time - 1;
        Rig.Animate(0);
    }

    // For the gallery tests: the bow drawn this far (0..1), with the clock frozen.
    public void PoseForDraw(float drawn)
    {
        Reset(Action.Charge, false);
        DrawProgress = drawn;
        ActionTime = 1;
        Rig.Animate(0);
    }

    // For the gallery tests: the arms `time` seconds into a skill's cast (a 0.45 s swing), with the clock frozen.
    public float PoseForCast(SkillRecipe r, float time)
    {
        bool heavy = SkillRules.IsHeavy(r);
        Reset(heavy ? Action.Heavy : Action.Swing, false);
        Cast = new SkillCast(r, 0.45f, heavy ? CombatTuning.HeavyHitAt : CombatTuning.LightHitAt);
        Cast.Advance(time);
        Progress = Cast.Progress;
        ActionTime = 1;
        Rig.Animate(0);
        return Cast.FirstHit;
    }

    void ClearRiposte()
    {
        riposteLeft = 0;
        riposteRecipe = null;
        riposteUse = null;
    }

    void OnDestroy()
    {
        if (arena) arena.EnemyKilled -= OnEnemyKilled;
        Passives.Build.Changed -= SyncMaxHealth;
    }

    void OnEnemyKilled(ArenaEnemy e)
    {
        if (!Alive || !e || e.Ally || e.Dueling) return;
        TryContagion(e); // the curse is the player's, whoever lands the last blow
        if (e.FelledByCompanion) return;
        Combo.Register(StyleEvent.Kill, e.Spec.IsBoss ? 2f : e.Spec.Elite != EliteKind.None ? 1.5f : 1f);
        float vig = WeaponPassives.VigorOnKill;
        if (vig > 0f) Vigor.Gain(vig);
        if (inPlayerBlow) { killedInBlow = true; return; }
        TryVanish();
    }

    void TryContagion(ArenaEnemy dead)
    {
        float range = Passives.ContagionRange;
        if (range <= 0f || !arena) return;
        float remaining = dead.Statuses.Remaining(Status.Curse);
        if (remaining <= 0f) return;
        var others = new System.Collections.Generic.List<ArenaEnemy>();
        var candidates = new System.Collections.Generic.List<(bool alive, float distance)>();
        foreach (var o in arena.Enemies)
        {
            if (!o || o == dead || !o.Alive || o.Ally || o.Dueling || o.Dormant) continue;
            var d = o.transform.position - dead.transform.position;
            d.y = 0;
            others.Add(o);
            candidates.Add((true, d.magnitude));
        }
        int i = Passives.ContagionTarget(remaining, candidates.ToArray());
        if (i < 0) return;
        var target = others[i];
        float curseBonus = Mathf.Max(dead.Statuses.CurseBonus, Passives.CurseStrengthBonus);
        target.Statuses.Apply(Status.Curse, buffs: target.Buffs, seconds: remaining, curseStrengthBonus: curseBonus);
        arena.Floating(target, DisplayText.Of(Status.Curse), CombatFx.DarkTint);
        Note?.Invoke($"Contagio: {DisplayText.Of(Status.Curse)} ({remaining:0.#} s) → {target.Name}");
    }

    void TryVanish()
    {
        float seconds = Passives.VanishOnKill(Time.timeAsDouble, StealthLeft);
        if (seconds <= 0) return;
        StealthLeft = seconds;
        Note?.Invoke($"Desvanecer: sigilo {seconds:0.##} s");
    }

    void EndStealth()
    {
        if (StealthLeft <= 0) return;
        StealthLeft = 0;
        Note?.Invoke("sigilo terminado");
        NotifyStealthEnded();
    }

    void NotifyStealthEnded()
    {
        if (!arena) return;
        for (int i = 0; i < arena.Enemies.Count; i++)
            if (arena.Enemies[i]) arena.Enemies[i].OnStealthEnded();
    }

    void RefundSkill(int slot)
    {
        float hp = Health;
        Skills.Refund(slot, SkillVigor, ref hp, MaxHealth, Mana, Ki);
        Health = hp;
    }

    void Reset(Action a, bool refund = true)
    {
        if (refund && a != Action.Dead && Cast != null && Cast.Landed == 0 && castSlot >= 0)
        {
            RefundSkill(castSlot);
            Note?.Invoke($"{DisplayText.Skill(Cast.Recipe)}: casteo cortado, se puede volver a lanzar");
        }
        Current = a;
        ActionTime = 0;
        Progress = 0;
        resolved = false;
        Cast = null; // anything that changes the action (a stagger, a throw) cuts a skill short
        castSlot = -1;
        castUse = null;
        dashLeft = 0;
        skillDodgeDistance = 0;
        pendingDashRecipe = null;
        DrawProgress = 0;
        overdraw = false;
        if (a != Action.Idle) ClearRiposte();
        if (a == Action.Dead) { StealthLeft = 0; pulses.Clear(); } // a skill's pulses end with the caster
        if (a is Action.Dead or Action.Airborne or Action.Down) EndRestImmediate();
        else if (a != Action.Idle && Resting) ForceFastStandUp();
        if (a != Action.Charge) { ChargeLevel = 0; ChargeProgress = 0; }
        else flick.Reset();
    }

    void Update()
    {
        if (!arena) return;
        float dt = Time.deltaTime;
        double now = Time.timeAsDouble;
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        bool alert = CombatAlert.IsAlert(now);
        float restPool = RestRules.PoolFactor(Resting);
        Buffs.Tick(dt);
        Combo.Tick(dt);
        WeaponActive.Tick(dt);
        ArenaBootstrap.BossGuild?.BossFoodBuff.Tick(dt);
        ArenaBootstrap.BossGuild?.PlayerAdventurer?.FoodBuff.Tick(dt);
        GraphicsApplier.TickTransientFx();
        Sheet.Tick(dt);
        if (Barrier.Tick(dt)) Note?.Invoke("la barrera se disipa");
        Sheet.SyncBuffs(Buffs);
        SyncPoolMaxes();
        var surv = CurrentSurvival();
        var bonuses = Bonuses;
        Vigor.Tick(dt, now, Blocking, Passives.RegenFactor(now) * restPool * Sheet.Factor(HiddenStat.StaminaRegen) * surv.StaminaRegenMult * bonuses.StaminaRegen);
        SkillVigor.Tick(dt, now, false, (alert ? 1f : CombatTuning.SkillVigorIdleFactor) * restPool * Sheet.Factor(HiddenStat.SkillVigorRegen));
        Mana.Regen = StatRules.ManaRegen(Stats, alert);
        Mana.Tick(dt, now, false, (Loadout?.RecoveryFactor ?? 1f) * restPool * Sheet.Factor(HiddenStat.ManaRegen) * surv.ManaRegenMult * bonuses.ManaRegen);
        if (Resting) Ki.Meditate(dt);
        else Ki.Tick(dt, now);
        if (Alive && Health > 0f)
            Heal(RestRules.HealthRegenPerSecond(MaxHealth, alert, Resting) * dt);
        if (StealthLeft > 0)
        {
            StealthLeft = Mathf.Max(0, StealthLeft - dt);
            if (StealthLeft == 0)
            {
                Note?.Invoke("sigilo terminado");
                NotifyStealthEnded();
            }
        }
        if (riposteLeft > 0)
        {
            riposteLeft -= dt;
            if (riposteLeft <= 0)
            {
                var r = riposteRecipe;
                ClearRiposte();
                if (mouse == null || !mouse.rightButton.isPressed || !Loadout.CanGuard) Blocking = false;
                if (r != null) Note?.Invoke($"{DisplayText.Skill(r)}: sin golpe");
            }
        }
        TickPulses(dt);
        TickConsumable(dt);
        // Reload speed means the same on a magazine as on a draw: the sheet, Frío and Carcaj Ligero (decision D6).
        // A single-shot crossbow's reload also takes what quickens a bow's draw (DrawSpeed), so the two keep the same damage per second.
        if (Magazine != null)
        {
            if (AmmoLeft > 0) Magazine.StartReload(); // empty and idle: bolts came back
            float pace = Sheet.ReloadSpeedFactor * Statuses.AttackSpeedFactor * QuiverFactor
                * (LoadsBolt ? StatRules.DrawSpeedFactor(Stats) * Loadout.Speed / Loadout.Main.Traits.Speed : 1);
            if (Magazine.Tick(dt * pace, AmmoLeft))
                Note?.Invoke(Magazine.Loaded == 0 ? "sin virotes" : LoadsBolt ? "ballesta cargada" : $"cargador lleno: {Magazine.Loaded} virotes");
        }
        if (Quiver != null && Quiver.ShotCount > 0 && !alert) RecoverAmmo();

        // Statuses: burns and poison hurt; a shock stuns for an instant.
        float dot = Statuses.Tick(dt, HorizontalSpeed > 0.5f || Attacking);
        if (dot > 0 && Alive)
        {
            dotKind = Statuses.Has(Status.Bleed) ? Status.Bleed : Statuses.Has(Status.Poison) ? Status.Poison : Status.Burn;
            Damage(dot * Sheet.DamageTakenFactor(), null, overTime: true);
        }
        if (dotUnshown > 0 && ((dotUnshownFor += dt) >= DotFloaterSeconds || !Statuses.Any || !Alive))
        {
            arena.DotFloater(dotUnshown, dotKind);
            dotUnshown = dotUnshownFor = 0;
        }
        if (Current == Action.Dead) { Settle(dt); return; }

        ActionTime += dt;
        if (Statuses.Stunned && ((Cast != null && Cast.Landed == 0) || Current == Action.Charge)) Reset(Action.Idle);
        // A menu took the keys mid-charge: dropped, or it would fire at full charge the moment the keys come back.
        if (!InputEnabled && Current == Action.Charge) Reset(Action.Idle);
        bool stunned = Statuses.Stunned || Current is Action.Stagger or Action.Airborne or Action.Down;
        if ((Current is Action.Stagger or Action.Down) && ActionTime >= staggerLength) Reset(Action.Idle);
        if (stunned && Resting) ForceFastStandUp();

        bool canRead = InputEnabled && keyboard != null && mouse != null && !stunned;
        bool dragging = arena.Dragged; // both hands on an unconscious companion: no attacks, guard, dodge, sneak or sprint
        if (canRead && !dragging) TickRestInput(keyboard, now);
        TickRestPose(dt);

        bool restLocked = Resting || StandingUp;
        bool wantSneak = !stunned && !restLocked && (arena.PlayerSneakingForTest || (canRead && keyboard.leftCtrlKey.isPressed));
        Vector2 move = Vector2.zero;
        Aiming = false; // Guard sets it while the right button is held
        if (canRead)
        {
            Look(mouse);
            if (!restLocked)
            {
                move = new Vector2((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0), (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
                if (!dragging)
                {
                    if (arena.Gathering) held = false; // the click is the pickaxe's or the axe's (SwingRhythm)
                    else if (!Sheath.Ready)
                    {
                        // Put away: a click draws it and the swing follows once it is out (no blow, no guard mid-gesture).
                        // A bow waits for its own draw (right button); in a town nobody without karma attacks.
                        if (mouse.leftButton.wasPressedThisFrame)
                        {
                            Sheath.Draw();
                            swingWhenDrawn = Sheath.Current == Sheath.State.Drawing && Sheath.MayAttack(InTown, Karma) && !Loadout.Draws;
                        }
                        held = false;
                        if (Blocking && riposteLeft <= 0) Blocking = false;
                    }
                    else if (!Sheath.MayAttack(InTown, Karma))
                    {
                        if (mouse.leftButton.wasPressedThisFrame) Note?.Invoke("En la ciudad no se ataca");
                        held = false;
                        if (Blocking && riposteLeft <= 0) Blocking = false;
                    }
                    else if (arena.CarryingCargo)
                    {
                        // Both arms around the errand crate: no blow, no guard (dodge still works).
                        held = false;
                        if (Blocking && riposteLeft <= 0) Blocking = false;
                    }
                    else
                    {
                        if (swingWhenDrawn && Current == Action.Idle && !Blocking) StartSwing(0, now);
                        else Attack(mouse, now);
                        Guard(mouse);
                    }
                    if (keyboard.uKey.wasPressedThisFrame && Current == Action.Idle && !Blocking && Cast == null && Loadout.MainProfile.Family != WeaponFamily.Gauntlets) Sheath.Toggle();
                    if (keyboard.gKey.wasPressedThisFrame && Current == Action.Idle && Sheath.Ready && !arena.CarryingCargo && WeaponActive.Ready && WeaponActiveRules.ForWeapon(WeaponWithActive) is WeaponActiveSpec act)
                        TriggerWeaponActive(act);
                    if (keyboard.spaceKey.wasPressedThisFrame) Dodge(move, now);
                }
                else
                {
                    Blocking = false;
                    held = false;
                }
                if (keyboard.zKey.wasPressedThisFrame) WalkToggled = !WalkToggled;
                Sneaking = !dragging && wantSneak && Current != Action.Dodge;
                if (dragging || Sneaking) Sprinting = false;
                Sprint(!dragging && !Sneaking && keyboard.shiftKey.isPressed && move.sqrMagnitude > 0, dt, now);
            }
            else
            {
                if (Blocking && riposteLeft <= 0) Blocking = false;
                held = false;
                Sprinting = false;
                Sneaking = false;
            }
        }
        else
        {
            TurnRate = PitchRate = 0;
            if (Blocking && riposteLeft <= 0) { Blocking = false; }
            held = false;
            Sprinting = false;
            Sneaking = wantSneak && Current != Action.Dodge;
        }
        if (Sheath.Current != Sheath.State.Drawing) swingWhenDrawn = false; // spent, or dropped (stunned, dashing, put away)
        TickSheath(dt);
        Advance(dt, now, mouse);
        View.fieldOfView = Mathf.MoveTowards(View.fieldOfView, (Current == Action.Charge && Loadout.Draws) || Aiming ? DrawFov : Fov, FovEase * dt);
        if (Blocking && Time.time - blockStart >= (guardSeen + 1) * EnemyAiTuning.SustainedGuardSeconds) { guardSeen++; Moved?.Invoke(PlayerMove.Guard); }
        Walk(move, dt);
        viewBob.Tick(HorizontalSpeed, Current != Action.Airborne && Current != Action.Dodge && DownAmount <= 0f, dt, ViewBob.StrideFor(Sprinting ? Gait.Run : WalkToggled ? Gait.Walk : Gait.Trot));
        Apply();
        BlockWeight = Mathf.MoveTowards(BlockWeight, Blocking ? 1 : 0, dt / 0.09f);
        AimWeight = Mathf.MoveTowards(AimWeight, Aiming ? 1 : 0, dt / AimRaiseTime);
    }

    // The gesture runs whatever else the player does (running and dashing go on); the weapon changes place at its middle.
    void TickSheath(float dt)
    {
        Sheath.Tick(dt);
        bool away = !Sheath.InHand;
        if (away != sheathShown)
        {
            sheathShown = away;
            if (Body) Body.SetSheathed(away);
        }
        if (Body) Body.Figure.SheathGesture = Sheath.Busy ? Sheath.Progress : -1f;
    }

    void TickRestInput(Keyboard keyboard, double now)
    {
        if (keyboard.xKey.wasPressedThisFrame)
        {
            if (Resting) BeginStandUp(fast: false);
            else if (!StandingUp && Current == Action.Idle && !Blocking && Cast == null)
            {
                if (RestRules.CanRest(CombatAlert.IsAlert(now))) StartRest();
                else Note?.Invoke("En alerta: no puedes descansar");
            }
            return;
        }
        if (keyboard.wKey.wasPressedThisFrame)
        {
            if (Resting)
            {
                BeginStandUp(fast: false);
                lastStandTapAt = now;
            }
            else if (StandingUp)
            {
                if (now - lastStandTapAt <= DoubleTapWindow)
                {
                    standUpDuration = Mathf.Min(standUpDuration, StandUpFastTime);
                    lastStandTapAt = double.NegativeInfinity;
                    LastStandUpFast = true;
                }
                else
                {
                    lastStandTapAt = now;
                }
            }
        }
    }

    void TickRestPose(float dt)
    {
        if (Resting)
        {
            SitWeight = Mathf.MoveTowards(SitWeight, 1f, dt / SitCameraTime);
        }
        else if (StandingUp)
        {
            SitWeight = Mathf.MoveTowards(SitWeight, 0f, dt / Mathf.Max(1e-4f, standUpDuration));
            if (SitWeight <= 0f)
            {
                SitWeight = 0f;
                StandingUp = false;
            }
        }
    }

    // Test hooks for X and W (the tests cannot press keys).
    public void StartRestForTest() => StartRest();
    public void StandUpForTest(bool fast) => BeginStandUp(fast);

    void StartRest()
    {
        Resting = true;
        StandingUp = false;
        Sprinting = false;
        Sneaking = false;
        Blocking = false;
        held = false;
        lastStandTapAt = double.NegativeInfinity;
        RestingChanged?.Invoke(true);
    }

    void BeginStandUp(bool fast)
    {
        bool wasResting = Resting;
        Resting = false;
        StandingUp = SitWeight > 0f;
        standUpDuration = fast ? StandUpFastTime : StandUpTime;
        LastStandUpFast = fast;
        if (wasResting) RestingChanged?.Invoke(false);
    }

    void ForceFastStandUp()
    {
        if (Resting)
        {
            lastStandTapAt = double.NegativeInfinity;
            BeginStandUp(fast: true);
        }
        else if (StandingUp)
        {
            standUpDuration = Mathf.Min(standUpDuration, StandUpFastTime);
            lastStandTapAt = double.NegativeInfinity;
            LastStandUpFast = true;
        }
    }

    void EndRestImmediate()
    {
        bool wasResting = Resting;
        Resting = false;
        StandingUp = false;
        SitWeight = 0f;
        lastStandTapAt = double.NegativeInfinity;
        LastStandUpFast = true;
        if (wasResting) RestingChanged?.Invoke(false);
    }

    void Look(Mouse mouse)
    {
        Vector2 turn = mouse.delta.ReadValue() * (Sensitivity * GameSettings.MouseSensitivity);
        TurnRate = turn.x / Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
        PitchRate = turn.y / Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
        yaw += turn.x;
        pitch = Mathf.Clamp(pitch - turn.y, -HeadLookTuning.LookUpMax, HeadLookTuning.LookDownMax);
        if (Current == Action.Charge) flick.Add(Time.unscaledTime, turn.x, turn.y); // the heavy's side, from how fast the view moved
    }

    // ---------- Attacks ----------

    void Attack(Mouse mouse, double now)
    {
        if (Loadout.Draws) { Draw(mouse, now); return; }
        var button = mouse.leftButton;
        if (button.wasPressedThisFrame)
        {
            held = true;
            pressTime = Time.time;
            if (Blocking && Loadout.HasShield) ShieldBash(now);
            else if (Magazine != null && Current == Action.Idle && !Blocking) StartSwing(Time.time <= comboUntil ? ComboStep : 0, now);
            else if ((Current == Action.Swing && resolved) || (Current == Action.Heavy && resolved)) buffered = true;
        }
        if (button.wasReleasedThisFrame)
        {
            bool wasHeld = held;
            held = false;
            if (Current == Action.Charge) Release(now);
            else if (wasHeld && Magazine == null && Current == Action.Idle && !Blocking && Cast == null)
                StartSwing(Time.time <= comboUntil ? ComboStep : 0, now);
        }
        // A magazine fires as long as the button is held, and never charges.
        if (Magazine != null)
        {
            bool firing = held && button.isPressed;
            if (firing && Current == Action.Idle && !Blocking && Magazine.Ready) StartSwing(Time.time <= comboUntil ? ComboStep : 0, now);
            else if (Current == Action.Swing) buffered = firing;
            return;
        }
        // Held past the threshold from Idle: enters Charge directly without triggering a normal swing first.
        if (held && button.isPressed && Current == Action.Idle && Cast == null && !Blocking && Time.time - pressTime >= CombatTuning.HoldThreshold)
        {
            Reset(Action.Charge);
            ActionTime = Time.time - pressTime - CombatTuning.HoldThreshold;
            Moved?.Invoke(PlayerMove.ChargeStart);
        }
    }

    // A bow or single-shot crossbow: the right button held draws (DrawProgress filling) and once drawn over-draws through
    // the charge levels; releasing the right button looses the arrow (plain if under charge threshold, else charged).
    // Pressing the left button while drawing cancels the shot (a feint) without loosing. One arrow per draw.
    void Draw(Mouse mouse, double now)
    {
        bool aim = mouse.rightButton.isPressed;
        var left = mouse.leftButton;
        if (!aim) arrowSpent = false;
        if (Quiver.Empty) // nothing to nock
        {
            if (left.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) NoAmmo();
            if (Current == Action.Charge) Reset(Action.Idle);
            return;
        }
        if (left.wasPressedThisFrame && !aim) Note?.Invoke("tensa y suelta con clic derecho (izq. cancela)");
        if (Current == Action.Idle && aim && !arrowSpent) { Reset(Action.Charge); Moved?.Invoke(PlayerMove.ChargeStart); }
        if (Current != Action.Charge) return;
        // Left click while drawing cancels the shot cleanly (feint).
        if (left.wasPressedThisFrame)
        {
            arrowSpent = true;
            overdraw = false;
            Moved?.Invoke(PlayerMove.Feint);
            Reset(Action.Idle);
            return;
        }
        // Once fully drawn, continuing to hold right click starts over-draw charge levels.
        if (DrawProgress >= 1 && !overdraw) { overdraw = true; pressTime = Time.time; }
        // Releasing right click fires if fully drawn, or drops the draw if released early.
        if (!aim)
        {
            if (DrawProgress >= 1) Loose(now);
            else { Moved?.Invoke(PlayerMove.Feint); Reset(Action.Idle); }
        }
    }

    // The draw was the wind-up: the arrow leaves at once, harder for the slow pace by its material (ShotFactor).
    void Loose(double now)
    {
        arrowSpent = true;
        if (!CanSwing) { Reset(Action.Idle); Note?.Invoke("sin resistencia"); return; }
        float shot = ShotFactor; // before the arrow leaves the quiver: the last one of a material changes what is loaded
        bool charged = ChargeLevel > 0;
        if (charged) Release(now);
        else StartSwing(0, now);
        Progress = charged ? CombatTuning.HeavyHitAt : CombatTuning.LightHitAt;
        pendingBlow = pendingBlow.Times(shot);
    }

    void StartSwing(int step, double now)
    {
        if (!CanSwing) { Note?.Invoke("sin resistencia"); return; }
        if (Quiver != null && Quiver.Empty) { NoAmmo(); return; }
        float shot = ShotFactor; // before the bolt leaves the quiver
        if (Magazine != null)
        {
            if (!Magazine.Fire()) return; // reloading: the click is lost
            if (Magazine.Reloading && !LoadsBolt) Note?.Invoke($"cargador vacío: recargando ({Magazine.ReloadTime:0.0} s)");
        }
        SpendAmmo();
        float cost = CombatRules.LightVigorCost(Loadout);
        if (cost > 0) Vigor.Spend(cost, now); // a spend of 0 (magic focus) must not hold back regeneration
        Passives.Fought(now);
        CombatAlert.RecordCombat(now);
        MarkCombatNoise();
        Reset(Action.Swing);
        ComboStep = step % CombatTuning.ComboLength;
        actionLength = CombatRules.SwingTime(Loadout, SpeedFactor) / Statuses.AttackSpeedFactor;
        pendingBlow = Countered(WithStats(CombatRules.Light(Loadout, ComboStep), basicFocus: Loadout.IsMagic).Times(Passives.BasicDamageFactor));
        LastHand = pendingBlow.Hand;
        buffered = false;
        Swung?.Invoke(pendingBlow.Hand, false);
        Moved?.Invoke(Loadout.IsRanged ? PlayerMove.Shot : PlayerMove.Basic);
        AimAssist(pendingBlow.Reach);
        // A crossbow's bolt was loaded beforehand: it leaves at the click, with the bigger blow of its slow reload.
        if (LoadsBolt) { pendingBlow = pendingBlow.Times(shot); Progress = CombatTuning.LightHitAt; }
        arena.Fx.Whoosh(0.9f + 0.1f * ComboStep);
        if (!Loadout.IsRanged) arena.Fx.SwingArc(transform.position, Forward, pendingBlow.Reach, Loadout.MainProfile.Family, ComboStep, false, Loadout.IsTwoHanded, actionLength * CombatTuning.LightHitAt);
    }

    void Release(double now)
    {
        bool magic = Loadout.IsMagic;
        if (magic ? !Mana.CanAct : !CanSwing) { Reset(Action.Idle); Note?.Invoke(magic ? "sin maná para el hechizo cargado" : "sin resistencia para el pesado"); return; }
        int level = Mathf.Max(1, ChargeLevel);
        float cost = magic ? CombatRules.HeavyManaCost(Loadout, level) * DungeonManaCost : CombatRules.HeavyVigorCost(Loadout, level);
        if (cost > 0) (magic ? Mana : Vigor).Spend(cost, now);
        SpendAmmo(); // a bow's charged arrow (Loose)
        Passives.Fought(now);
        CombatAlert.RecordCombat(now);
        MarkCombatNoise();
        releasedArc = CombatRules.HeavyArcFor(Loadout, flick.Chosen);
        bool flicked = flick.Chosen != null && releasedArc == flick.Chosen;
        Reset(Action.Heavy);
        actionLength = CombatRules.HeavyTime(Loadout, SpeedFactor) / Statuses.AttackSpeedFactor;
        pendingBlow = Countered(WithStats(CombatRules.Heavy(Loadout, level)).Times(Passives.ChargedHeavyFactor));
        ChargeLevel = level;
        LastHand = pendingBlow.Hand;
        buffered = false;
        Whiffed = false;
        Swung?.Invoke(pendingBlow.Hand, true);
        Moved?.Invoke(PlayerMove.Heavy);
        AimAssist(pendingBlow.Reach);
        Note?.Invoke($"pesado nivel {level}: {(magic ? "maná" : "resistencia")} −{cost:0}" + (flicked ? $" · {DisplayText.Of(releasedArc)}" : ""));
        arena.Fx.Whoosh(0.7f);
        if (!Loadout.IsRanged) arena.Fx.SwingArc(transform.position, Forward, pendingBlow.Reach, Loadout.MainProfile.Family, 2, true, Loadout.IsTwoHanded, actionLength * CombatTuning.HeavyHitAt);
    }

    void Advance(float dt, double now, Mouse mouse)
    {
        if (Cast != null) AdvanceSkill(dt);
        else switch (Current)
        {
            case Action.Swing:
            {
                // A held click waits at the end of the wind-up for the threshold.
                float next = Progress + dt / actionLength;
                // Only while still winding up: a new click after the wind-up must not pull the blow back (clicking fast never hit).
                if (held && Magazine == null && !resolved && Progress <= CombatTuning.LightWindup && next > CombatTuning.LightWindup && Time.time - pressTime < CombatTuning.HoldThreshold) next = CombatTuning.LightWindup;
                Progress = Mathf.Min(1, next);
                if (!resolved && Progress >= CombatTuning.LightHitAt)
                {
                    resolved = true;
                    // shortcut: a shot counts as landed when it leaves (Strike can't know); fine while Ritmo is the Warrior's, melee.
                    if (Strike(pendingBlow) > 0) Passives.BasicLanded(Skills);
                }
                if (Progress >= 1)
                {
                    int nextStep = (ComboStep + 1) % CombatTuning.ComboLength;
                    if (buffered && CanSwing && (Magazine == null || Magazine.Ready)) StartSwing(nextStep, now);
                    else { ComboStep = nextStep; comboUntil = Time.time + CombatTuning.ComboWindow; Reset(Action.Idle); }
                }
                break;
            }
            case Action.Charge when Loadout.Draws:
            {
                // The draw fills at the attack speed; the left button held on a full draw goes through the charge levels.
                DrawProgress = Mathf.Min(1, DrawProgress + dt / CombatRules.DrawTime(DrawSpeed));
                // The over-draw at the attack speed, Mano Rápida on top.
                float speed = CombatRules.AttackSpeed(Loadout, SpeedFactor) * Statuses.AttackSpeedFactor * Passives.QuickHandFactor;
                float heldFor = overdraw ? Time.time - pressTime : 0;
                ChargeLevel = CombatRules.ChargeLevel(heldFor, speed);
                ChargeProgress = CombatRules.ChargeProgress(heldFor, speed);
                break;
            }
            case Action.Charge:
            {
                float speed = CombatRules.SpellChargeSpeed(Loadout, CombatRules.AttackSpeed(Loadout, SpeedFactor) * Statuses.AttackSpeedFactor, Passives.SpellChargeFactor);
                float heldFor = ActionTime + CombatTuning.HoldThreshold;
                ChargeLevel = CombatRules.ChargeLevel(heldFor, speed);
                ChargeProgress = CombatRules.ChargeProgress(heldFor, speed);
                if (mouse != null && !mouse.leftButton.isPressed && InputEnabled)
                {
                    Debug.Log($"[heavy] released without a release event, level {ChargeLevel}, vigor {Vigor.Current:0}"); // temporary: hunting the early heavy
                    Release(now); // a release missed between frames
                }
                break;
            }
            case Action.Heavy:
            {
                Progress = Mathf.Min(1, Progress + dt / actionLength);
                if (!resolved && Progress >= CombatTuning.HeavyHitAt)
                {
                    resolved = true;
                    Whiffed = Strike(pendingBlow) == 0;
                    Passives.HeavyResolved(!Whiffed);
                    if (Whiffed) Moved?.Invoke(PlayerMove.HeavyMissed);
                }
                if (Progress >= 1)
                {
                    Whiffed = false;
                    // Held again during the recovery: the next heavy charges at once (heavies chain, slow and strong).
                    if (buffered && held && mouse != null && mouse.leftButton.isPressed) { Reset(Action.Charge); ActionTime = 0; Moved?.Invoke(PlayerMove.ChargeStart); }
                    else Reset(Action.Idle);
                    ComboStep = 0;
                }
                break;
            }
            case Action.Dodge:
            {
                Progress = Mathf.Min(1, ActionTime / CombatRules.DodgeTime(Loadout, Passives.HeavyPenaltyFactor, FeltKg));
                if (Progress >= 1)
                {
                    var finishedDash = pendingDashRecipe;
                    Reset(Action.Idle);
                    if (finishedDash != null)
                    {
                        ApplyRecipeGrants(finishedDash);
                        if (SkillRules.IsDisplacement(finishedDash)) Passives.Repositioned(now);
                    }
                }
                break;
            }
            case Action.Airborne:
            {
                // Along the throw Core gave; a wall stops it and hurts by the speed left. Either way it lands knocked down.
                float along = CombatRules.FlightAt(flight, ActionTime).along;
                var beforeAir = transform.position;
                var flags = body.enabled ? body.Move(flightDir * (along - flightAlong)) : CollisionFlags.None;
                flightAlong = along;
                bool hitWall = (flags & CollisionFlags.Sides) != 0;
                if (arena.Cave != null && !arena.Inside(transform.position, Radius))
                {
                    hitWall = true;
                    var clamped = arena.Clamp(transform.position, Radius, beforeAir);
                    clamped.y = arena.GroundY(clamped) + BodyHalfHeight;
                    MoveToGround(clamped);
                }
                else
                {
                    SnapToGround();
                }
                if (hitWall)
                {
                    float hurt = CombatRules.ImpactDamage(CombatRules.FlightSpeed(flight, ActionTime)) * (1f - Sheet.Reduction(false)) * Sheet.DamageTakenFactor(); // a wall is physical damage: armour counts (D5)
                    Note?.Invoke($"contra el muro: −{hurt:0}");
                    shake = Mathf.Max(shake, 0.4f);
                    Damage(hurt, null);
                    if (Alive) KnockedDown();
                }
                else if (ActionTime >= flight.Airtime) KnockedDown();
                break;
            }
        }
        if (assistLeft != 0)
        {
            float step = Mathf.Sign(assistLeft) * Mathf.Min(Mathf.Abs(assistLeft), 200 * dt);
            yaw += step;
            assistLeft -= step;
        }
        shake = Mathf.MoveTowards(shake, 0, dt * 2.5f);
        kick = Mathf.MoveTowards(kick, 0, dt * 25);
    }

    // The blow lands now: every enemy in reach and in the arc takes it (a thrust only the nearest). Returns how many were hit.
    int Strike(Blow b)
    {
        b = b.Times(Passives.ConsumeShieldEdge(Time.timeAsDouble)); // Filo tras el Escudo: consumed on the next attack
        if (Loadout.IsRanged)
        {
            if (!Loadout.IsMagic) b = b.Times(Passives.AlertShot(Time.timeAsDouble)); // Pie Atento: an arrow or bolt takes it
            Color? boltTint = Loadout.IsMagic && Loadout.IsHealerFocus && b.Element == Element.None ? CombatFx.HealTint : (Color?)null;
            Projectile.Fire(arena, ShotOrigin(), cam.forward, b, Loadout.MainProfile.Family is WeaponFamily.Bow or WeaponFamily.Crossbow or WeaponFamily.RepeatingCrossbow,
                b.Heavy && CombatRules.Pierces(Loadout), boltTint);
            arena.Fx.Whoosh(1.4f);
            EndStealth();
            return 1;
        }
        var eye = cam.position;
        var forward = Forward;
        // A piercing heavy goes through the nearest in its line into the next one behind (CombatRules.Pierces).
        bool pierce = b.Heavy && CombatRules.Pierces(Loadout);
        bool thrust = b.Kind == DamageKind.Pierce && !b.Heavy;
        float arc = pierce || thrust ? CombatTuning.PierceAngle : b.Heavy ? 75 : 62;
        // A heavy shoves what it hits by the weight contest (CombatRules.KnockOf), thrown the way it swings (CombatRules.ThrowDirection).
        float push = b.Heavy ? CombatRules.HeavyPush(StatRules.Push(Stats), Loadout, ChargeLevel) : 0;
        var swing = releasedArc;
        var (right, ahead) = CombatRules.ThrowDirection(swing);
        var sideways = (Quaternion.Euler(0, yaw, 0) * Vector3.right * right + forward * ahead).normalized;
        int hits = 0;
        bool landed = false;
        ArenaEnemy nearest = null, behind = null;
        float nearestDistance = float.MaxValue, behindDistance = float.MaxValue;
        inPlayerBlow = true;
        killedInBlow = false;
        try
        {
            foreach (var e in arena.Enemies.ToArray()) // a kill may spawn more (a slime splits)
            {
                if (!e || !e.Alive || e.Ally) continue;
                var d = e.transform.position - eye;
                d.y = 0;
                float distance = d.magnitude - e.Radius;
                if (distance > b.Reach) continue;
                if (distance > 0.25f && Vector3.Angle(forward, d) > arc) continue;
                if (thrust || pierce)
                {
                    if (distance < nearestDistance) { behind = nearest; behindDistance = nearestDistance; nearest = e; nearestDistance = distance; }
                    else if (distance < behindDistance) { behind = e; behindDistance = distance; }
                    continue;
                }
                if (e.TakeBlow(b, transform.position, false, push, swing, sideways)) landed = true;
                hits++;
            }
            if (nearest != null) { if (nearest.TakeBlow(b, transform.position, false, pierce: pierce)) landed = true; hits++; }
            if (pierce && behind != null) { if (behind.TakeBlow(CombatRules.Pierced(b), transform.position, false, pierce: true)) landed = true; hits++; }
            if (landed)
            {
                EndStealth();
                CombatAlert.RecordCombat(Time.timeAsDouble);
                GainKi(b.Heavy ? CombatTuning.KiPerHeavy : CombatTuning.KiPerBasic, Time.timeAsDouble);
            }
        }
        finally { inPlayerBlow = false; }
        if (killedInBlow) { killedInBlow = false; TryVanish(); }
        if (hits > 0)
        {
            Hits += hits;
            Combo.Register(b.Heavy ? StyleEvent.HeavyHit : StyleEvent.LightHit, hits > 1 ? 1.25f : 1f);
            kick = b.Heavy ? 2.5f : 1.2f;
            if (b.Heavy) AddShake(0.16f);
            arena.Fx.HitStop(b.Heavy ? CombatTuning.HitStopHeavy : CombatTuning.HitStopLight);
        }
        return hits;
    }

    // The hand that G uses: the main one, or the off hand's when only that one has an active (a shield, an orb).
    public Weapon WeaponWithActive => WeaponActiveRules.ForWeapon(Loadout?.Main) != null ? Loadout.Main : Loadout?.Off;

    void TriggerWeaponActive(WeaponActiveSpec act)
    {
        WeaponActive.Trigger();
        string callout = WeaponActiveRules.Callout(act.Index, Loc.IsEnglish);
        Note?.Invoke(callout);
        if (act.DashDistance > 0f) Push(Forward * act.DashDistance);
        if (act.HealShare > 0f) Heal(MaxHealth * act.HealShare);

        float baseDmg = (Loadout?.Main?.Damage ?? 12) * WeaponHistoryRules.TemperDamageFactor(Loadout?.Main) * act.DamageFactor;
        var origin = transform.position;
        float rSq = act.Radius * act.Radius;
        int hitCount = 0;
        foreach (var e in arena.Enemies.ToArray())
        {
            if (!e || !e.Alive || e.Ally || e.Dueling) continue;
            var d = e.transform.position - origin;
            d.y = 0f;
            if (d.sqrMagnitude > rSq) continue;
            if (act.Index == 0 && d.sqrMagnitude > 0.25f && Vector3.Angle(Forward, d) > WeaponActiveTuning.DimensionalHalfAngle) continue;
            if (!arena.HasClearSight(origin, e.transform.position)) continue; // as the skills: not through a wall
            e.Hurt(baseDmg, callout, byWeapon: true);
            if (act.Inflicts is Status st) e.Afflict(st);
            hitCount++;
        }

        if (act.Index == 2) arena.Fx.LevelUpPillar(origin);
        else arena.Fx.ElementalReactionBurst(origin + Forward * 1.6f + Vector3.up, act.Index == 1 ? ElementalReactionKind.Melt : act.Index == 3 ? ElementalReactionKind.CursedHemorrhage : ElementalReactionKind.Overload, act.Radius * 0.75f);
        arena.Fx.HitStop(0.12f);
        AddShake(0.32f);
        GraphicsApplier.PulseBloom(0.65f, 0.35f);
        Combo.Register(StyleEvent.SkillHit, hitCount > 0 ? 1.8f : 1.0f);
    }

    // No lock-on: a shot leaves at the muzzle's depth on the line through the crosshair, so it goes exactly where the player looks.
    Vector3 ShotOrigin() => cam.position + cam.forward * Vector3.Dot(Rig.Muzzle - cam.position, cam.forward);

    // After a parry, the next blow is a reinforced counter.
    Blow Countered(Blow b)
    {
        if (Time.time > counterUntil) return b;
        counterUntil = -1;
        Note?.Invoke("contraataque reforzado");
        return b.Counter;
    }

    // Guard up with a shield, a left click: a weak blow that shoves the enemy in front, by weight; one too heavy sends the player back.
    void ShieldBash(double now)
    {
        if (Time.time < bashReadyAt) return;
        if (!Vigor.CanAct) { Note?.Invoke("sin resistencia"); return; }
        bashReadyAt = Time.time + CombatTuning.ShieldBashCooldown;
        Vigor.Spend(CombatTuning.ShieldBashVigor, now);
        Passives.Fought(now);
        CombatAlert.RecordCombat(now);
        MarkCombatNoise();
        Rig.Jolt(0.05f);
        arena.Fx.Whoosh(0.8f);
        Moved?.Invoke(PlayerMove.ShieldBash);
        var target = arena.NearestInCone(cam.position, Forward, CombatTuning.ShieldBashReach, CombatTuning.ShieldBashAngle);
        if (!target) { Note?.Invoke("golpe de escudo al aire"); return; }
        float ratio = CombatRules.ShoveRatio(CombatRules.Push(StatRules.Push(Stats), Loadout.OffProfile.Value.Weight, CombatTuning.ShieldBashPower),
            target.Spec.Weight, CombatTuning.EnemyConstitution, target.Exhausted);
        var knock = CombatRules.KnockOf(ratio, HeavyArc.Thrust, target.Spec.Weight);
        var result = knock.Result;
        LastShove = result;
        inPlayerBlow = true;
        killedInBlow = false;
        try
        {
            if (target.Shoved(WithStats(CombatRules.ShieldBash(Loadout)).Times(Passives.ConsumeShieldEdge(now)), knock, transform.position, withWeapon: false))
            {
                EndStealth();
                CombatAlert.RecordCombat(now);
            }
        }
        finally { inPlayerBlow = false; }
        if (killedInBlow) { killedInBlow = false; TryVanish(); }
        if (result == ShoveResult.Held) Push(-Forward * CombatTuning.ShoveRecoil);
        Hits++;
        Note?.Invoke($"golpe de escudo: {target.Name} {DisplayText.Of(result)}" + (result == ShoveResult.Held ? " · retrocedes" : ""));
    }

    // ---------- Skills (recipes: Core/Skills.cs) ----------

    // What a skill's cost and cooldown are multiplied by (weapon, passives, sheet): UseSkill pays with these and the HUD shows them.
    BossBonuses Bonuses => arena ? arena.Bonuses : GuildBonuses.None;
    float DungeonManaCost => DungeonModifierRules.ManaCostMultiplier(arena ? arena.OutingPlan?.Modifiers : null);

    public float SkillCostFactorFor(SkillRecipe r) => CombatRules.SkillCostFactor(Loadout, r, Passives.SkillCostFactor(r)) * Sheet.Factor(HiddenStat.SkillCost)
        * (r.Resource == SkillResource.Mana ? DungeonManaCost : 1f);
    public float SkillCooldownFactorFor(SkillRecipe r) => Passives.SkillCooldownFactor(r) * Sheet.Factor(HiddenStat.SkillCooldown);
    // The full cooldown SkillBar.Use starts with those factors.
    public float SkillCooldownFor(SkillRecipe r) => Mathf.Max(0f, r.Cooldown * Mathf.Max(0f, SkillCooldownFactorFor(r)) - Mathf.Max(0f, Passives.SkillCooldownReduction(r)));

    // Slot i of the bar: Core checks cooldown and resource and pays; a recipe with a motion then plays it as a basic swing or a
    // heavy, landing its hits on time (SkillCast); one without (a buff) resolves at once.
    public void UseSkill(int slot)
    {
        if (!Alive || Loadout == null || slot < 0 || slot >= Skills.Slots.Length) return;
        bool free = (Current == Action.Idle || ((Current is Action.Swing or Action.Heavy) && resolved)) && !Blocking && !Resting && !StandingUp;
        if (!free || Statuses.Stunned) return;
        if (!Sheath.Ready) { Note?.Invoke("Desenfunda primero"); return; }
        if (!Sheath.MayAttack(InTown, Karma)) { Note?.Invoke("En la ciudad no se ataca"); return; }
        var r = Skills.Slots[slot];
        string name = DisplayText.Skill(r);
        if (!Skills.Unlocked(slot, Stats.Level))
        {
            int level = Skills.SlotLevel(slot);
            Note?.Invoke(!Skills.Unchosen(slot) ? $"Desbloqueas {name} en el nivel {level}"
                : Stats.Level >= level ? "Elige tu habilidad en el gremio: Tab, pestaña Habilidades" : $"En el nivel {level} eliges una habilidad");
            return;
        }
        if (SkillRules.NeedsFocus(r))
        {
            if (!Loadout.IsMagic) { Note?.Invoke($"{name}: hace falta un foco mágico"); return; }
        }
        else if (SkillRules.Shoots(r))
        {
            if (!Loadout.IsRanged || Loadout.IsMagic) { Note?.Invoke($"{name}: hace falta un arco o una ballesta"); return; }
        }
        else if (r.Shape != SkillShape.Self && Loadout.IsRanged)
        {
            Note?.Invoke($"{name}: hace falta un arma cuerpo a cuerpo");
            return;
        }
        ArenaEnemy target = r.Has(SkillEffectKind.Homing) ? MarkFor(r) : null;
        if (r.Sum(SkillEffectKind.Homing) > 0 && !target) { Note?.Invoke($"{name}: sin objetivo a la vista"); return; }
        double now = Time.timeAsDouble;
        float costFactor = SkillCostFactorFor(r);
        float cooldownFactor = SkillCooldownFactorFor(r);
        float cost = r.Cost * costFactor;
        float hp = Health;
        kiAtCast = Ki.Current; // Puño Cargado reads the ki held when the cast starts, before the skill pays its own ki
        float lifeCostFactor = Passives.SkillLifeCostFactor(r);
        float lifeCost = SkillRules.LifeCost(r, MaxHealth, lifeCostFactor);
        switch (Skills.Use(slot, SkillVigor, now, ref hp, MaxHealth, Mana, Stats.Level, cooldownFactor, Passives.SkillCooldownReduction(r), costFactor, Ki, lifeCostFactor))
        {
            case SkillRefusal.Locked: return; // told above
            case SkillRefusal.Cooldown: Note?.Invoke($"{name}: lista en {Skills.CooldownLeft(slot, now):0.0} s"); return;
            case SkillRefusal.Vigor: Note?.Invoke($"{name}: sin vigor (pide {cost:0.#})"); return;
            case SkillRefusal.Mana: Note?.Invoke($"{name}: sin maná (pide {cost:0.#})"); return;
            case SkillRefusal.Ki: Note?.Invoke($"{name}: sin ki (pide {cost:0.#})"); return;
            case SkillRefusal.Health: Note?.Invoke($"{name}: poca vida (pide {r.LifeShare * lifeCostFactor * 100f:0.#} % vida)"); return;
        }
        Health = hp;
        string resourceName = r.Resource == SkillResource.Ki ? "ki" : SkillRules.IsMagic(r) ? "maná" : "vigor";
        string lifeNote = lifeCost > 0f ? $", vida −{lifeCost:0.#}" : "";
        Note?.Invoke($"{name}: {resourceName} −{cost:0.#}{lifeNote}");
        Passives.Fought(now);
        CombatAlert.RecordCombat(now);
        MarkCombatNoise();
        Sprinting = false;
        var use = Passives.BeginSkill(r, Rng);
        if (use.Overcharged)
        {
            Note?.Invoke("¡sobrecarga!");
            arena.Fx.Parry(Rig.TipWorld(0));
        }
        float dash = r.Sum(SkillEffectKind.SelfDash);
        if (dash != 0) arena.Fx.SpeedLines(transform.position, dash < 0 ? -Forward : Forward, Mathf.Abs(dash));
        if (r.Motion == SkillMotion.None)
        {
            Rig.PlayGesture(r);
            if (r.InvulnerableDash && dash != 0)
            {
                SkillFx(r, transform.position);
                Blocking = false;
                dodgeDir = dash < 0 ? -Forward : Forward;
                Reset(Action.Dodge);
                skillDodgeDistance = Mathf.Abs(dash) + Passives.DodgeReachBonus; // Salto Largo
                pendingDashRecipe = r;
                TryCounterstep(now);
                Moved?.Invoke(PlayerMove.Dash);
                arena.Fx.Whoosh(0.6f);
                return;
            }
            if (dash != 0 || r.Has(SkillEffectKind.Riposte))
            {
                if (Current != Action.Idle) Reset(Action.Idle);
                if (dash != 0) StartDash(dash, CombatRules.DodgeTime(Loadout, Passives.HeavyPenaltyFactor, FeltKg));
            }
            ResolveSkill(r, use);
            return;
        }

        bool heavy = SkillRules.IsHeavy(r);
        Reset(heavy ? Action.Heavy : Action.Swing);
        ComboStep = 0;
        if (heavy) releasedArc = HeavyArc.Overhead;
        float swing = (heavy ? CombatRules.HeavyTime(Loadout, SpeedFactor) : CombatRules.SwingTime(Loadout, SpeedFactor)) / Statuses.AttackSpeedFactor;
        float prepFactor = CombatRules.SkillPrepFactor(Loadout, r, Passives.SkillPrepFactorFor(r));
        Cast = new SkillCast(r, swing, heavy ? CombatTuning.HeavyHitAt : CombatTuning.LightHitAt, prepFactor);
        castSlot = slot;
        castUse = use;
        mark = target;
        StartDash(dash, Cast.FirstHit); // the dash covers the wind-up and ends as the blow lands
        LastHand = 0;
        Swung?.Invoke(0, heavy);
        Moved?.Invoke(heavy ? PlayerMove.Heavy : Loadout.IsRanged ? PlayerMove.Shot : PlayerMove.Basic);
        if (r.Shape == SkillShape.Melee && !r.Has(SkillEffectKind.BlinkBehind)) AimAssist(CombatRules.Light(Loadout, 0).Reach);
        arena.Fx.Whoosh(heavy ? 0.7f : 0.9f);
    }

    void StartDash(float dash, float duration)
    {
        dashLeft = Mathf.Abs(dash) + Passives.DodgeReachBonus; // Salto Largo
        dashSign = dash < 0 ? -1 : 1;
        dashSpeed = dashLeft / Mathf.Max(1e-3f, duration);
    }

    void AdvanceSkill(float dt)
    {
        var c = Cast;
        var use = castUse;
        int due = c.Advance(dt);
        Progress = c.Progress;
        for (int i = 0; i < due && Cast == c; i++) ResolveSkill(c.Recipe, use);
        if (Cast != c) return; // a hit's reaction ended it
        resolved = c.Landed >= c.Hits;
        if (c.Done) { Reset(Action.Idle); ComboStep = 0; }
    }

    // One hit of a recipe: buffs on self; a shot (Shot) or an area on the floor (Ground), its hits on their own clock if it
    // has an Interval (Ráfaga's arrows, Dardos Mágicos, the downpour's pulses); otherwise the blow on what the shape reaches.
    void ResolveSkill(SkillRecipe r, SkillUse use)
    {
        if (r.Shape == SkillShape.Ally)
        {
            var ally = AllyFor(r);
            SkillFx(r, ally ? ally.transform.position : transform.position);
            ApplyAllySkill(ally, r, SkillHeal(r, use));
            return;
        }
        if (r.Shape == SkillShape.Ground && (r.Has(SkillEffectKind.Heal) || r.Has(SkillEffectKind.Cleanse)))
        {
            var at = GroundPoint(r.Range * Passives.SkillRangeFactor);
            arena.Fx.AreaBurst(at + Vector3.up * 0.05f, r.Radius);
            SkillFx(r, at);
            HealArea(r, at, use);
            return;
        }
        // A blink shows its strike where it lands; a zone on the floor shows each pulse (TickPulses).
        if (!r.Has(SkillEffectKind.BlinkBehind) && !(r.Shape == SkillShape.Ground && r.Interval > 0))
            SkillFx(r, r.Shape == SkillShape.Ground ? GroundPoint(r.Range * Passives.SkillRangeFactor) : transform.position);
        ApplyRecipeGrants(r);
        if (r.Shape == SkillShape.Self && SkillRules.Shields(r)) RaiseBarrier(null, r, use);
        foreach (var e in r.Effects)
        {
            if (e.Kind == SkillEffectKind.Stealth && e.Value > 0)
            {
                float seconds = e.Value + Passives.StealthBonus;
                StealthLeft = Mathf.Max(StealthLeft, seconds);
                Note?.Invoke($"sigilo {seconds:0.#} s");
            }
            else if (e.Kind == SkillEffectKind.Riposte && e.Value > 0)
            {
                riposteRecipe = r;
                riposteUse = use;
                riposteLeft = e.Value;
                Blocking = true;
                blockStart = Time.time;
                guardSeen = 0;
                parryReady = false;
            }
        }
        if (r.Shape == SkillShape.Self) { if (SkillRules.IsDisplacement(r)) Passives.Repositioned(Time.timeAsDouble); return; }
        if (r.Has(SkillEffectKind.BlinkBehind))
        {
            if (mark && mark.Alive)
            {
                arena.Fx.BlinkPuff(transform.position);
                BlinkBehind(mark);
                arena.Fx.BlinkPuff(transform.position);
                SkillFx(r, mark.transform.position);
                int hits = SkillHit(mark, r, SkillBlow(r, use), 0, transform.position, false);
                if (hits > 0)
                {
                    Hits += hits;
                    GainSkillMana(use, hits);
                    kick = 1.2f;
                    arena.Fx.HitStop(CombatTuning.HitStopLight);
                }
            }
            return;
        }
        if (r.Shape == SkillShape.Shot)
        {
            if (r.Interval > 0) { pulses.Add((new SkillPulse(r, use.TakeExtraProjectile()), r, default, mark, use)); return; } // each projectile aimed as it leaves
            int extra = Cast == null || Cast.Landed >= Cast.Hits ? use.TakeExtraProjectile() : 0;
            FireSkillShot(r, mark, use, extra);
            if (SkillRules.IsDisplacement(r)) Passives.Repositioned(Time.timeAsDouble); // any displacement skill arms Pie Atento after its own projectile
            return;
        }
        if (r.Has(SkillEffectKind.Provoke)) ProvokeEnemies(r);
        if (r.Shape == SkillShape.Ground)
        {
            var at = GroundPoint(r.Range * Passives.SkillRangeFactor);
            if (r.Interval > 0)
            {
                float zoneFactor = Passives.ZoneDurationFactor(r);
                int extraHits = SkillRules.ZoneExtraHits(r, zoneFactor);
                if (r.Element == Element.Dark)
                    arena.Fx.GroundPool(at, r.Radius, Mathf.Max(SkillRules.ZoneDuration(r, zoneFactor), (r.Hits + extraHits) * r.Interval), CombatFx.DarkTint);
                pulses.Add((new SkillPulse(r, extraHits), r, at, mark, use));
            }
            else { arena.Fx.AreaBurst(at + Vector3.up * 0.05f, r.Radius); HitShape(r, at, use); }
        }
        else if (r.Has(SkillEffectKind.Damage) || r.Has(SkillEffectKind.Push) || r.Has(SkillEffectKind.ForcedPush)
            || r.Has(SkillEffectKind.Inflict) || r.Has(SkillEffectKind.InflictElement)
            || r.Has(SkillEffectKind.Silence) || r.Has(SkillEffectKind.Stun) || r.Has(SkillEffectKind.Slow))
            HitShape(r, r.Shape is SkillShape.Area or SkillShape.Line ? transform.position : cam.position, use);
        if (SkillRules.IsDisplacement(r)) Passives.Repositioned(Time.timeAsDouble);
    }

    // This hit's effect (CombatFx.SkillStrike), the same call a third-person caster makes. target: where a Ground skill lands
    // or the ally an Ally skill touches.
    void SkillFx(SkillRecipe r, Vector3 target)
    {
        float reach = r.Shape == SkillShape.Melee ? CombatRules.Light(Loadout, 0).Reach : r.Range * Passives.SkillRangeFactor; // a leap's Range is its jump, not its cut
        arena.Fx.SkillStrike(r, Cast != null && Cast.Recipe == r ? Cast.Landed - 1 : 0, transform.position, Forward, reach, target);
    }

    void ApplyRecipeGrants(SkillRecipe r)
    {
        foreach (var e in r.Effects)
        {
            if (e.Kind != SkillEffectKind.Grant) continue;
            float baseSeconds = e.Value > 0 ? e.Value : BuffSet.DefaultDuration(e.Buff);
            float seconds = baseSeconds
                + (e.Buff == Buff.Guard ? Passives.CommandSeconds : 0)
                + (e.Buff == Buff.Bless ? Passives.BlessBonus : 0)
                + Passives.AttackSpeedBuffBonus(e.Buff);
            Grant(e.Buff, seconds);
            Note?.Invoke($"{DisplayText.Of(e.Buff)} {seconds:0.#} s");
        }
    }

    void ProvokeEnemies(SkillRecipe r)
    {
        float rangeFactor = Passives.SkillRangeFactor;
        float fxRadius = r.Shape == SkillShape.Ground ? r.Radius : r.Range * rangeFactor;
        arena.Fx.AreaBurst(arena.OnGround(transform.position, 0.05f), fxRadius);
        float baseSeconds = r.Sum(SkillEffectKind.Provoke);
        if (baseSeconds <= 0) baseSeconds = SkillTuning.ProvokeSeconds;
        float bonusSeconds = Passives.CommandSeconds;
        int provoked = 0;
        foreach (var e in arena.Enemies)
        {
            if (!e || !e.Alive || e.Ally || e.Dormant || (e.Spec.IsPrey && !e.IsHostilePrey)) continue;
            var d = e.transform.position - transform.position;
            d.y = 0;
            if (!SkillRules.Reaches(r, 0, d.magnitude - e.Radius, 0, rangeFactor)) continue;
            if (!arena.HasClearLine(transform.position, e.transform.position)) continue; // a wall stops the challenge
            if (e.Provoke(this, baseSeconds, bonusSeconds)) provoked++;
        }
        string name = DisplayText.Skill(r);
        Note?.Invoke(provoked == 0 ? $"{name}: ninguno a la vista"
            : provoked == 1 ? $"{name}: 1 enemigo te ataca"
            : $"{name}: {provoked} enemigos te atacan");
    }

    // Moves the player behind target using existing movement collision; stops at the nearest free point if blocked.
    void BlinkBehind(ArenaEnemy target)
    {
        var (bx, bz) = SkillRules.BehindSpot(target.transform.position.x, target.transform.position.z, target.Facing.x, target.Facing.z, target.Radius);
        var dest = arena.OnGround(bx, bz, BodyHalfHeight);
        if (body.enabled) body.Move(dest - transform.position);
        else transform.position = dest;
        if (!arena.Inside(transform.position, Radius))
        {
            var clamped = arena.Clamp(transform.position, Radius);
            clamped.y = arena.GroundY(clamped) + BodyHalfHeight;
            MoveToGround(clamped);
        }
        var toTarget = target.transform.position - transform.position;
        toTarget.y = 0;
        var fallback = toTarget.sqrMagnitude > 1e-6f ? -toTarget.normalized : Forward;
        foreach (var e in arena.Enemies)
        {
            if (!e || !e.Alive || e.Ally) continue;
            var d = transform.position - e.transform.position;
            d.y = 0;
            float min = Radius + e.Radius;
            if (d.sqrMagnitude < min * min)
            {
                var dir = d.sqrMagnitude > 1e-6f ? d.normalized : fallback;
                var shift = dir * (min - d.magnitude);
                if (body.enabled) body.Move(shift);
                else transform.position += shift;
            }
        }
        if (!arena.Inside(transform.position, Radius))
        {
            var clamped = arena.Clamp(transform.position, Radius);
            clamped.y = arena.GroundY(clamped) + BodyHalfHeight;
            MoveToGround(clamped);
        }
        else SnapToGround();
        var look = target.transform.position - transform.position;
        look.y = 0;
        if (look.sqrMagnitude > 1e-6f) yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
        Apply();
    }

    // One hit's blow: Core builds it from BasePower × the recipe's % (with Pure or weapon element), then stats and passives.
    Blow SkillBlow(SkillRecipe r, SkillUse use = null, bool suppressCrit = false) => WithStats(SkillRules.Blow(Loadout, r, AmmoFactor), suppressCrit: suppressCrit)
        .Times(SkillRules.AlwaysOnSkillFactor(r, Passives)
            * Passives.SkillKiDamageFactor(kiAtCast)
            * (use?.OverchargeFactor ?? 1)
            * (use != null ? use.TakeShieldEdge(Time.timeAsDouble) : Passives.ConsumeShieldEdge(Time.timeAsDouble)));

    // A skill's projectiles from the crosshair, fanned (SkillRules.FanAngles): each stops at the first enemy it meets, which
    // takes the recipe's hit; an enemy in front of several arrows takes each of them.
    void FireSkillShot(SkillRecipe r, ArenaEnemy target, SkillUse use, int extra = 0)
    {
        var blow = SkillBlow(r, use);
        if (!Loadout.IsMagic) blow = blow.Times(Passives.AlertShot(Time.timeAsDouble));
        float pushPower = r.Sum(SkillEffectKind.Push);
        var origin = ShotOrigin();
        bool arrow = !Loadout.IsMagic;
        float range = r.Range * Passives.SkillRangeFactor;
        foreach (float angle in SkillRules.FanAngles(r, extra))
            Projectile.FireSkill(arena, origin, Quaternion.AngleAxis(angle, Vector3.up) * cam.forward, blow, range,
                (e, from) =>
                {
                    var b = arrow ? blow.Times(Passives.RangeFactor(Vector3.Distance(origin, e.Center))) : blow; // Distancia Justa
                    int landed = SkillHit(e, r, b, pushPower, from, true);
                    Hits += landed;
                    GainSkillMana(use, landed);
                },
                r.Has(SkillEffectKind.Homing) ? target : null, arrow, r.Thrown);
        arena.Fx.Whoosh(1.4f);
    }

    // The living enemy a homing skill marks: the one closest to the crosshair within its range (SkillRules.Mark).
    ArenaEnemy MarkFor(SkillRecipe r)
    {
        bool leaps = r.Has(SkillEffectKind.BlinkBehind); // it goes there: the way has to be open, not just in sight
        var alive = arena.Enemies.FindAll(e => e && e.Alive && !e.Ally
            && (leaps ? arena.HasClearLine(transform.position, e.transform.position) : arena.HasClearSight(transform.position, e.transform.position)));
        var candidates = alive.ConvertAll(e =>
        {
            var d = e.transform.position - cam.position;
            d.y = 0;
            return (d.magnitude - e.Radius, Vector3.Angle(cam.forward, e.Center - cam.position));
        }).ToArray();
        int i = SkillRules.Mark(r, candidates, Passives.SkillRangeFactor);
        return i < 0 ? null : alive[i];
    }

    // One hit's heal scaled with Wisdom potency, crits and Manos Tibias, mirroring SkillBlow.
    float SkillHeal(SkillRecipe r, SkillUse use = null) => HealScaled(SkillRules.HitHeal(SkillRules.BasePower(Loadout, AmmoFactor), r), use);

    float HealScaled(float baseHeal, SkillUse use)
    {
        if (baseHeal <= 0f) return 0f;
        bool crit = StatRules.RollCrit(Stats, Rng, false, Sheet.Total(HiddenStat.CritChance) + Bonuses.Crit);
        if (crit) Note?.Invoke("¡crítico!");
        return SkillRules.AlwaysOnHeal(baseHeal, Stats, Passives, crit, Sheet.Total(HiddenStat.CritMultiplier))
            * Sheet.HealingDoneFactor * (use?.OverchargeFactor ?? 1f);
    }

    // The barrier a recipe raises on an ally (null: on the player): Barrera de Mago's share of max mana, Barrera Protectora's
    // share of healing power (scaled like a heal: Wisdom, crit, Manos Tibias).
    void RaiseBarrier(ArenaEnemy ally, SkillRecipe r, SkillUse use)
    {
        float healPower = r.Has(SkillEffectKind.Barrier) ? HealScaled(SkillRules.BasePower(Loadout, AmmoFactor), use) : 0f;
        float points = SkillRules.BarrierPoints(r, Mana.Max, healPower);
        string skillName = DisplayText.Skill(r);
        bool up = ally ? ally.Shield(points, r.Duration, "Jefe") : Shield(points, r.Duration);
        if (!up)
        {
            // Nothing happened, so nothing is paid (unless the skill did something else besides).
            int slot = System.Array.IndexOf(Skills.Slots, r);
            if (slot >= 0 && !SkillRules.Heals(r) && !SkillRules.Cleanses(r)) RefundSkill(slot);
            Note?.Invoke($"{skillName}: ya hay una barrera más fuerte");
            return;
        }
        if (ally) arena.Floating(ally, Loc.T($"barrera {points:0}", $"barrier {points:0}"), CombatFx.PureTint);
        Note?.Invoke(ally ? $"{skillName}: barrera de {points:0} en {ally.Name}, {r.Duration:0} s" : $"{skillName}: barrera de {points:0}, {r.Duration:0} s");
    }

    // Living companion chosen by SkillRules.PickAlly, or null when the player themself is the target.
    ArenaEnemy AllyFor(SkillRecipe r)
    {
        var allies = arena.Enemies.FindAll(e => e && e.Alive && e.Ally);
        if (allies.Count == 0) return null;
        float range = (r.Range > 0 ? r.Range : SkillTuning.AllyTargetRange) * Passives.SkillRangeFactor;
        var candidates = allies.ConvertAll(e =>
        {
            var d = e.transform.position - cam.position;
            d.y = 0;
            float dist = Mathf.Max(0f, d.magnitude - e.Radius);
            float angle = Vector3.Angle(cam.forward, e.Center - cam.position);
            float lifeShare = e.MaxHealth > 0f ? e.Health / e.MaxHealth : 0f;
            bool clearLine = arena.HasClearLine(transform.position, e.transform.position);
            return (e.Alive, dist, angle, lifeShare, clearLine);
        }).ToArray();
        int i = SkillRules.PickAlly(candidates, range);
        return i < 0 ? null : allies[i];
    }

    // Heals, cleanses and buffs every living ally (including the player) inside a Ground circle around at.
    void HealArea(SkillRecipe r, Vector3 at, SkillUse use)
    {
        float heal = SkillHeal(r, use);
        foreach (var e in arena.Enemies)
        {
            if (!e || !e.Alive || !e.Ally) continue;
            var d = e.transform.position - at;
            d.y = 0;
            if (d.magnitude - e.Radius <= r.Radius) ApplyAllySkill(e, r, heal);
        }
        var dp = transform.position - at;
        dp.y = 0;
        if (dp.magnitude - Radius <= r.Radius) ApplyAllySkill(null, r, heal);
    }

    void ApplyAllySkill(ArenaEnemy ally, SkillRecipe r, float healAmount)
    {
        string skillName = DisplayText.Skill(r);
        Vector3 fxPos = ally ? ally.transform.position : arena.OnGround(transform.position);
        if (r.Shape != SkillShape.Ground) arena.Fx.AreaBurst(fxPos + Vector3.up * 0.1f, 0.9f);
        if (r.Has(SkillEffectKind.Heal))
        {
            float hp = ally ? ally.Health : Health;
            float maxHp = ally ? ally.MaxHealth : MaxHealth;
            float amount = healAmount * Passives.TriageFactor(hp, maxHp);
            float gained = ally ? ally.Heal(amount) : Heal(amount);
            arena.Healed(ally, gained);
            Note?.Invoke(ally ? $"{skillName}: {ally.Name} +{gained:0.#} vida" : $"{skillName}: +{gained:0.#} vida");
        }
        if (SkillRules.Shields(r)) RaiseBarrier(ally, r, null);
        if (r.Has(SkillEffectKind.Cleanse))
        {
            Status? removed = ally ? ally.Cleanse() : Statuses.Cleanse();
            if (removed is Status st)
            {
                string tag = $"−{DisplayText.Of(st)}";
                if (ally) arena.Floating(ally, tag, new Color(0.65f, 0.92f, 1f));
                else arena.Floating(transform.position + Forward * 1.2f + Vector3.up * 0.55f, tag, new Color(0.65f, 0.92f, 1f));
                Note?.Invoke(ally ? $"{skillName}: limpia {DisplayText.Of(st)} en {ally.Name}" : $"{skillName}: limpia {DisplayText.Of(st)}");
            }
        }
        foreach (var e in r.Effects)
        {
            if (e.Kind != SkillEffectKind.Grant) continue;
            float baseSeconds = e.Value > 0 ? e.Value : BuffSet.DefaultDuration(e.Buff);
            float seconds = baseSeconds
                + (e.Buff == Buff.Guard ? Passives.CommandSeconds : 0)
                + (e.Buff == Buff.Bless ? Passives.BlessBonus : 0)
                + Passives.AttackSpeedBuffBonus(e.Buff);
            if (ally)
            {
                if (e.Buff == Buff.Bless) ally.Bless(seconds);
                else ally.Buffs.Apply(e.Buff, seconds);
                arena.Floating(ally, DisplayText.Of(e.Buff), new Color(0.65f, 0.92f, 1f));
                Note?.Invoke($"{skillName}: {DisplayText.Of(e.Buff)} {seconds:0} s en {ally.Name}");
            }
            else
            {
                Grant(e.Buff, seconds);
                arena.Floating(transform.position + Forward * 1.2f + Vector3.up * 0.55f, DisplayText.Of(e.Buff), new Color(0.65f, 0.92f, 1f));
                Note?.Invoke($"{skillName}: {DisplayText.Of(e.Buff)} {seconds:0} s");
            }
        }
    }

    // Where the crosshair's ray meets the ground (terrain height when relief is active, else y = 0), at most max metres away on the flat.
    Vector3 GroundPoint(float max)
    {
        var at = AimedGround(max);
        if (!arena || arena.HasClearSight(transform.position, at)) return at;
        for (float share = 0.9f; share > 0.05f; share -= 0.1f) // it lands on this side of the wall
        {
            var nearer = Vector3.Lerp(transform.position, at, share);
            if (arena.HasClearSight(transform.position, nearer)) return arena.OnGround(nearer);
        }
        return arena.OnGround(transform.position);
    }

    Vector3 AimedGround(float max)
    {
        var f = cam.forward;
        float flat = new Vector2(f.x, f.z).magnitude;
        if (arena && arena.Cave != null && arena.Cave.Relief)
        {
            if (flat < 1e-4f) return arena.OnGround(cam.position);
            var horiz = Forward;
            float slope = f.y / flat;
            float prevD = 0f;
            float startX = cam.position.x, startY = cam.position.y, startZ = cam.position.z;
            for (float d = GroundRayStep; ; d += GroundRayStep)
            {
                float curD = Mathf.Min(d, max);
                float px = startX + horiz.x * curD;
                float pz = startZ + horiz.z * curD;
                float rayY = startY + slope * curD;
                if (rayY <= arena.GroundY(px, pz))
                {
                    float lo = prevD, hi = curD;
                    for (int step = 0; step < GroundRayRefineSteps; step++)
                    {
                        float mid = (lo + hi) * 0.5f;
                        float mx = startX + horiz.x * mid;
                        float mz = startZ + horiz.z * mid;
                        if (startY + slope * mid <= arena.GroundY(mx, mz)) hi = mid;
                        else lo = mid;
                    }
                    float hit = (lo + hi) * 0.5f;
                    return arena.OnGround(startX + horiz.x * hit, startZ + horiz.z * hit);
                }
                if (curD >= max) break;
                prevD = curD;
            }
            return arena.OnGround(startX + horiz.x * max, startZ + horiz.z * max);
        }
        float along = f.y < -1e-3f ? cam.position.y / -f.y * flat : max;
        var p = cam.position + Forward * Mathf.Min(max, along);
        p.y = 0;
        return p;
    }

    void TickPulses(float dt)
    {
        for (int i = pulses.Count - 1; i >= 0; i--)
        {
            var (pulse, r, at, target, use) = pulses[i];
            for (int due = pulse.Advance(dt); due > 0 && Loadout != null; due--)
            {
                if (r.Shape == SkillShape.Shot) { FireSkillShot(r, target, use); continue; }
                if (r.Element != Element.Dark) arena.Fx.AreaBurst(at + Vector3.up * 0.05f, r.Radius);
                arena.Fx.SkillStrike(r, pulse.Landed - 1, transform.position, Forward, r.Radius, at);
                HitShape(r, at, use);
            }
            if (pulse.Done) pulses.RemoveAt(i);
        }
    }

    // The blow on what the shape reaches from origin (an Area's, Line's or Ground's centre, else the eye), with its shove
    // (the shield bash's weight contest).
    void HitShape(SkillRecipe r, Vector3 origin, SkillUse use)
    {
        var basic = CombatRules.Light(Loadout, 0);
        var blow = SkillBlow(r, use);
        float pushPower = r.Sum(SkillEffectKind.Push);
        if (r.Shape == SkillShape.Line && r.Resource == SkillResource.Ki)
            arena.Fx.FistRay(origin, Forward, r.Range * Passives.SkillRangeFactor, r.Radius);
        else if (r.Shape == SkillShape.Area && r.Has(SkillEffectKind.Slow))
            arena.Fx.Dust(arena.OnGround(origin), 12);
        int hits = 0;
        ArenaEnemy nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (var e in arena.Enemies.ToArray()) // a kill may spawn more (a slime splits)
        {
            if (!e || !e.Alive || e.Ally || !arena.HasClearSight(origin, e.transform.position)) continue; // no skill goes through a wall
            var d = e.transform.position - origin;
            d.y = 0;
            if (r.Shape == SkillShape.Line)
            {
                if (!SkillRules.ReachesLine(r, d.x, d.z, Forward.x, Forward.z, e.Radius, Passives.SkillRangeFactor)) continue;
                hits += SkillHit(e, r, blow, pushPower, transform.position, false);
                continue;
            }
            float distance = d.magnitude - e.Radius;
            if (!SkillRules.Reaches(r, basic.Reach, distance, Vector3.Angle(Forward, d), Passives.SkillRangeFactor)) continue;
            if (r.Shape != SkillShape.Melee) { hits += SkillHit(e, r, blow, pushPower, transform.position, false); continue; }
            if (distance < nearestDistance) { nearest = e; nearestDistance = distance; }
        }
        if (nearest) hits += SkillHit(nearest, r, blow, pushPower, transform.position, false);
        if (hits == 0) return;
        Hits += hits;
        GainSkillMana(use, hits);
        kick = blow.Heavy ? 2.5f : 1.2f;
        arena.Fx.HitStop(blow.Heavy ? CombatTuning.HitStopHeavy : CombatTuning.HitStopLight);
    }

    void GainSkillMana(SkillUse use, int hits)
    {
        if (use == null || hits <= 0) return;
        float mana = use.RecordHits(hits);
        if (mana <= 0) return;
        Mana.Gain(mana);
        Note?.Invoke($"Economía Arcana: +{mana:0} maná");
    }

    // from: where the blow comes from (the player, or behind a skill's arrow); projectile: a shot (a chief's shield stops it).
    int SkillHit(ArenaEnemy e, SkillRecipe r, Blow blow, float pushPower, Vector3 from, bool projectile)
    {
        float backBonus = r.Sum(SkillEffectKind.BackBonus);
        bool backApplied = false;
        bool behind = false;
        bool wasHidden = Hidden;
        if (backBonus > 0)
        {
            var toAttacker = from - e.transform.position;
            toAttacker.y = 0;
            behind = Vector3.Angle(e.Facing, toAttacker) > CombatTuning.BehindAngle;
            bool behindOrHidden = behind || wasHidden;
            float factor = SkillRules.BackFactor(r.Sum(SkillEffectKind.Damage), backBonus, behindOrHidden);
            if (factor > 1f)
            {
                blow = blow.Times(factor);
                backApplied = true;
            }
        }
        bool hit;
        bool moved = false;
        float forcedPush = r.Sum(SkillEffectKind.ForcedPush);
        inPlayerBlow = true;
        killedInBlow = false;
        try
        {
            if (forcedPush > 0)
            {
                var knock = CombatRules.ForcedKnock(forcedPush, e.Spec.Weight);
                LastShove = knock.Result;
                moved = knock.Result != ShoveResult.Held;
                hit = e.Shoved(blow, knock, from, withWeapon: true);
            }
            else if (pushPower > 0)
            {
                float ratio = CombatRules.ShoveRatio(CombatRules.Push(StatRules.Push(Stats), Loadout.SwungWeight, pushPower), e.Spec.Weight, CombatTuning.EnemyConstitution, e.Exhausted);
                var knock = CombatRules.KnockOf(ratio, HeavyArc.Thrust, e.Spec.Weight);
                LastShove = knock.Result;
                moved = knock.Result != ShoveResult.Held;
                hit = e.Shoved(blow, knock, from, withWeapon: true);
            }
            else hit = e.TakeBlow(blow, from, projectile, arc: releasedArc);
            if (!hit) return 0; // dodged, parried, shield-blocked or not its fight
            if (backApplied) Note?.Invoke(behind ? "por la espalda" : "desde el sigilo");
            EndStealth();
            CombatAlert.RecordCombat(Time.timeAsDouble);
            float kiGain = r.Sum(SkillEffectKind.GainKi);
            if (kiGain > 0f) GainKi(kiGain, Time.timeAsDouble);
            float drainPercent = r.Sum(SkillEffectKind.Drain);
            if (drainPercent > 0f && e.LastDamageTaken > 0f)
            {
                float healed = Heal(SkillRules.DrainHeal(e.LastDamageTaken, drainPercent, Passives.DrainHealFactor));
                if (healed > 0f)
                {
                    arena.Healed(null, healed);
                    Note?.Invoke($"{DisplayText.Skill(r)}: +{healed:0.#} vida");
                }
            }
        }
        finally { inPlayerBlow = false; }
        if (killedInBlow) { killedInBlow = false; TryVanish(); }
        if (e.Alive)
        {
            if (SkillRules.Silences(r) && e.Silence()) Note?.Invoke($"{e.Name}: silenciado");
            foreach (var x in r.Effects)
                if (x.Kind == SkillEffectKind.Inflict)
                {
                    if (x.Status == Status.Curse)
                        e.Statuses.Apply(Status.Curse, buffs: e.Buffs,
                            seconds: CombatTuning.CurseTime + Passives.CurseDurationBonus,
                            curseStrengthBonus: Passives.CurseStrengthBonus);
                    else
                        e.Statuses.Apply(x.Status, buffs: e.Buffs);
                }
                else if (x.Kind == SkillEffectKind.InflictElement && SkillRules.StatusOf(blow.Element) is Status st) e.Statuses.Apply(st, buffs: e.Buffs);
                else if (x.Kind == SkillEffectKind.Stun && (pushPower <= 0 || moved)) e.Stunned(x.Value + Passives.StunBonus);
                else if (x.Kind == SkillEffectKind.Slow && x.Value > 0) e.Slowed(x.Value);
        }
        return 1;
    }

    // A magic focus's basic attack needs no stamina; melee swings and physical shots (bow, crossbow) need Vigor.CanAct.
    bool CanSwing => Loadout.IsMagic || Vigor.CanAct;

    // Melee only: a slight turn towards the nearest enemy in front when a blow starts.
    void AimAssist(float reach)
    {
        if (Loadout.IsRanged) return;
        var target = arena.NearestInCone(cam.position, Forward, reach + 2, CombatTuning.AimAssistAngle);
        if (!target) return;
        var d = target.transform.position - transform.position;
        float want = Mathf.DeltaAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
        assistLeft = Mathf.Clamp(want, -CombatTuning.AimAssistMaxTurn, CombatTuning.AimAssistMaxTurn);
    }

    // ---------- Defence ----------

    void Guard(Mouse mouse)
    {
        bool riposting = riposteLeft > 0;
        bool want = (mouse.rightButton.isPressed && Loadout.CanGuard) || riposting; // a bow or crossbow raises no guard
        Aiming = mouse.rightButton.isPressed && !Loadout.CanGuard && !Loadout.Draws
            && (Current is Action.Idle or Action.Swing || (Loadout.IsMagic && Current is Action.Charge or Action.Heavy)); // crossbow and magic aim on right-click
        bool free = Current == Action.Idle || (Current == Action.Swing && resolved) || Current == Action.Charge;
        if (want && !Blocking && free)
        {
            if (Current == Action.Charge) Moved?.Invoke(PlayerMove.Feint); // the charge cancelled by the guard: a feint
            if (Current != Action.Idle) Reset(Action.Idle);
            Blocking = true;
            blockStart = Time.time;
            guardSeen = 0;
            parryReady = !riposting && Time.time - lastParryOpen >= CombatTuning.ParryRecovery;
            if (parryReady) lastParryOpen = Time.time;
        }
        else if (!want && Blocking) Blocking = false;
        if (Blocking && Current != Action.Idle) Blocking = false;
    }

    void Dodge(Vector2 input, double now)
    {
        bool free = Current == Action.Idle || Current == Action.Charge || ((Current == Action.Swing || Current == Action.Heavy) && resolved);
        if (!free || !Vigor.CanAct) return;
        float cost = CombatRules.DodgeVigor(Loadout, FeltKg) * StatRules.Quickness(Stats) * Passives.DodgeVigorFactor;
        Passives.Dodged(Buffs);
        Sheet.SyncBuffs(Buffs); // Reflejos writes Celeridad straight into Buffs
        Passives.Repositioned(now);
        Sprinting = false;
        Vigor.Spend(cost, now);
        Blocking = false;
        var local = input.sqrMagnitude > 0 ? new Vector3(input.x, 0, input.y).normalized : Vector3.back;
        dodgeDir = Quaternion.Euler(0, yaw, 0) * local;
        if (Current == Action.Charge) Moved?.Invoke(PlayerMove.Feint); // the charge cancelled by the step: a feint
        Reset(Action.Dodge);
        TryCounterstep(now);
        Moved?.Invoke(PlayerMove.Dash);
        arena.Fx.Whoosh(0.6f);
        Note?.Invoke($"esquiva: resistencia −{cost:0}");
    }

    // Contrapaso: grants ki when dodging while a hostile targeting the player is in the last CounterstepWindow s of its wind-up.
    void TryCounterstep(double now)
    {
        if (Passives.CounterstepKi(0f) <= 0f || !arena) return;
        foreach (var e in arena.Enemies)
        {
            if (!e || !e.Alive || e.Ally || e.Dueling || (e.Spec.IsPrey && !e.IsHostilePrey) || e.Foe != null) continue;
            if (e.State != EnemyState.Windup || e.Attack == null || e.Attack.Damage <= 0f) continue;
            var d = transform.position - e.transform.position;
            d.y = 0;
            float threatRange = Mathf.Max(e.Attack.Reach, e.Attack.Radius) + e.Radius + Radius;
            if (d.magnitude > threatRange) continue;
            float ki = Passives.CounterstepKi(e.TimeToStrike);
            if (ki > 0f)
            {
                GainKi(ki, now);
                Note?.Invoke($"Contrapaso: +{ki * Passives.KiGainFactor:0.#} ki");
                return;
            }
        }
    }

    // Shift held while moving: run, if there is vigor to start and nothing else is going on. It drains vigor as it goes, so none
    // comes back meanwhile (each Vigor.Spend holds the regeneration back), and stops when vigor runs out.
    void Sprint(bool want, float dt, double now)
    {
        bool can = want && Current == Action.Idle && !Blocking && Vigor.CanAct;
        if (want && !can && !Sprinting && !Vigor.CanAct && Current == Action.Idle) Note?.Invoke("sin resistencia para correr");
        Sprinting = can;
        if (Sprinting) Vigor.Spend(CombatRules.SprintVigor(FeltKg) * dt, now);
    }

    float FeltKg => StatRules.FeltKg(Stats, Loadout.Weight);
    float BodyKg => CombatRules.BodyKg(ArenaBootstrap.BossLook);
    public float RunFactor => CombatRules.RunFactor(CombatTuning.PlayerBodyKg + FeltKg, StatRules.RunDexterity(Stats), Passives.RunLossFactor);
    public float GearSpeed => CombatRules.GearSpeed(FeltKg);

    // Flat distance to the nearest living party companion, or PositiveInfinity when alone.
    float NearestAllyDistance()
    {
        if (!arena) return float.PositiveInfinity;
        float best = float.PositiveInfinity;
        foreach (var e in arena.Enemies)
        {
            if (!e || !e.Alive || !e.Ally || e.Dueling) continue;
            var d = e.transform.position - transform.position;
            d.y = 0;
            float dist = d.magnitude;
            if (dist < best) best = dist;
        }
        return best;
    }

    // An enemy's blow reaches the player. Null: it went through a dodge. The attacker hears back what happened.
    // element: a spell's (EnemySpec.ElementOf; None: mana).
    public DefenceResult? ReceiveAttack(ArenaEnemy from, EnemyAttack a, float damage, bool projectile, Vector3 origin, Element element = Element.None)
    {
        if (!Alive || (arena.Spectate && arena.ActiveOuting != null)) return null;
        if (Invulnerable) { Note?.Invoke($"esquivado: {a.Id}"); return null; }
        // Defence from the StatSheet (docs/borradores/estadisticas_y_danio.md section 4.6): DEF MAG and the resistance to its
        // element for a spell, DEF for a weapon's blow.
        damage *= 1f - Sheet.Reduction(a.Spell);
        if (a.Spell) damage *= CombatRules.ResistFactor(Sheet.Resistance(element));
        Passives.Fought(Time.timeAsDouble);
        Ki.RecordCombat(Time.timeAsDouble);
        CombatAlert.RecordCombat(Time.timeAsDouble);
        MarkCombatNoise();
        var d = origin - transform.position;
        d.y = 0;
        bool inFront = Vector3.Angle(Forward, d) < 75;
        // A heavy from a side is met only by a guard turned to it (CombatRules.GuardSide): the view's angle off the line to the attacker.
        var attackerAt = from ? from.Center : origin;
        var toCentre = attackerAt - cam.position;
        float yawOffset = Mathf.DeltaAngle(Mathf.Atan2(toCentre.x, toCentre.z) * Mathf.Rad2Deg, yaw);
        float pitchOffset = -pitch - Mathf.Atan2(toCentre.y, new Vector2(toCentre.x, toCentre.z).magnitude) * Mathf.Rad2Deg;
        bool facesBlow = !a.Heavy || CombatRules.GuardMeets(a.Arc, CombatRules.GuardSide(yawOffset, pitchOffset));
        float weightRatio = from ? from.Spec.WeaponWeight / Loadout.ParryWeight : 1;
        bool riposting = riposteLeft > 0;
        var guard = (Loadout.Guard.reduction, Loadout.Guard.vigorPerDamage * StatRules.BlockVigorFactor(Stats));
        var result = CombatRules.Defend(damage, a.Unblockable, a.GuardCrush, a.Heavy, projectile,
            Blocking || riposting, inFront || riposting, Time.time - blockStart, parryReady && !riposting,
            guard, Vigor, Time.timeAsDouble, out float taken, weightRatio, facesBlow || riposting,
            costFactor: riposting ? 0f : Passives.BlockVigorFactor,
            blockReductionBonus: Passives.BlockReductionBonus);
        // Piel Curtida while swinging (a skill plays as a Swing or a Heavy), and Espalda con Espalda with a living ally near.
        // Guardia (sheet) plus Piel Curtida and Espalda con Espalda (conditional passives) add their reductions; floor ×0.25 (D1).
        taken *= Sheet.DamageTakenFactor(Passives.DamageTakenFactor(Attacking, NearestAllyDistance()) - 1f);
        // Sin Retroceso: a light hit that lands mid-charge leaves the charge going, and hurts more.
        bool heldCharge = result == DefenceResult.Hit && Current == Action.Charge && Passives.HoldsCharge(a.Heavy);
        if (heldCharge) taken *= Passives.SteadfastFactor;
        LastDefence = result;
        LastTaken = taken;
        switch (result)
        {
            case DefenceResult.Parried:
                GainKi(CombatTuning.KiPerParry + Passives.ParryKiBonus, Time.timeAsDouble);
                Combo.Register(StyleEvent.Parry);
                AddShake(0.22f);
                arena.Fx.Parry(Rig.TipWorld(Loadout.HasShield ? 1 : 0));
                arena.Fx.ParryShockwave(Rig.TipWorld(Loadout.HasShield ? 1 : 0));
                arena.Fx.HitStop(CombatTuning.HitStopParry);
                Note?.Invoke($"¡parry! {a.Id} · contraataque listo");
                counterUntil = Time.time + CombatTuning.CounterWindow;
                if (from && !projectile) from.Parried();
                return result;
            case DefenceResult.Blocked:
                Passives.Blocked(Time.timeAsDouble);
                arena.Fx.Block(Rig.TipWorld(Loadout.HasShield ? 1 : 0));
                Rig.Jolt(0.03f);
                Push(-d.normalized * 0.15f);
                Note?.Invoke($"bloqueo: {damage:0} → {taken:0} · resistencia {Vigor.Current:0}" + (facesBlow ? "" : $" · guardia mal orientada (venía {DisplayText.Incoming(a.Arc)})"));
                break;
            case DefenceResult.GuardBroken:
                arena.Fx.Block(Rig.TipWorld(Loadout.HasShield ? 1 : 0));
                Stagger(CombatTuning.PlayerStaggerTime);
                Note?.Invoke($"¡guardia rota! {damage:0} → {taken:0}");
                break;
            default:
                if (a.Inflicts is Status s) Afflict(s);
                if (a.Slow > 0f) Afflict(Status.Slow, a.Slow);
                if (from && from.Spec.OnHit is Status e) Afflict(e);
                if (from && EliteAffixRules.StatusHit(from.Affixes) is Status affix) Afflict(affix);
                if (a.BleedFromBehind && !inFront) Afflict(Status.Bleed);
                // While casting a skill or charging a focus spell, only a silencing attack cuts it (unless Mente Fría holds).
                // Otherwise a hit cuts a basic swing or an unheld charge; a released heavy goes through.
                bool casting = (Cast != null && Cast.Landed == 0) || (Current == Action.Charge && Loadout.IsMagic);
                if (casting)
                {
                    if (a.Interrupts && !Passives.HoldsCast(Rng))
                    {
                        if (Cast != null) Note?.Invoke($"{DisplayText.Skill(Cast.Recipe)}: silenciado");
                        Stagger(CombatTuning.PlayerFlinchTime, refund: false);
                    }
                }
                else if (Current == Action.Swing || (Current == Action.Charge && !heldCharge))
                {
                    Stagger(CombatTuning.PlayerFlinchTime);
                }
                Note?.Invoke($"golpe {a.Id}: −{taken:0}");
                break;
        }
        if (arena) arena.CancelCaveMining(requireRelease: true, reason: "Minado interrumpido");
        bool doRiposte = riposting && result == DefenceResult.Blocked;
        var activeRiposte = riposteRecipe;
        var activeRiposteUse = riposteUse;
        if (doRiposte)
        {
            ClearRiposte();
            var mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.isPressed || !Loadout.CanGuard) Blocking = false;
        }
        if (result != DefenceResult.Blocked || taken > 0)
        {
            Passives.TookHit(Time.timeAsDouble);
            ForceFastStandUp();
        }
        if (CombatRules.Shoves(a) && result != DefenceResult.Blocked && from && !(Current is Action.Airborne or Action.Down)) KnockedBy(from, a, d);
        float healthBefore = Health;
        if (taken > 0) Damage(taken, from);
        float lost = healthBefore - Health; // what a barrier took feeds nobody
        if (lost > 0 && from && EliteAffixRules.Has(from.Affixes, EliteAffix.Vampiric)) from.Regenerate(lost * EliteAffixTuning.VampiricHealShare);
        if (doRiposte && activeRiposte != null)
        {
            Note?.Invoke($"{DisplayText.Skill(activeRiposte)}: ¡contraataque!");
            arena.Fx.HitStop(CombatTuning.HitStopHeavy);
            if (Alive && from && from.Alive)
            {
                int landed = SkillHit(from, activeRiposte, SkillBlow(activeRiposte, activeRiposteUse), 0, transform.position, false);
                Hits += landed;
                GainSkillMana(activeRiposteUse, landed);
            }
        }
        return result;
    }

    // An enemy's heavy or knockback blow that was not blocked: the weight contest against the player's body and gear
    // (CombatRules.KnockOnPlayer). Held, a flinch, sent back, or thrown through the air and knocked down.
    void KnockedBy(ArenaEnemy from, EnemyAttack a, Vector3 toAttacker)
    {
        bool casting = (Cast != null && Cast.Landed == 0) || (Current == Action.Charge && Loadout.IsMagic);
        var k = a.ForcedPush > 0f
            ? CombatRules.ForcedKnock(a.ForcedPush, CombatRules.PlayerKg(Loadout, BodyKg))
            : CombatRules.KnockOnPlayer(from.Spec, a, Loadout, StatRules.Poise(Stats),
                Passives.PoiseFactor * Bonuses.Poise * DungeonModifierRules.PlayerPoiseMultiplier(arena.OutingPlan?.Modifiers), BodyKg);
        var away = -toAttacker;
        away.y = 0;
        away = away.sqrMagnitude > 1e-6f ? away.normalized : -Forward;
        if (k.Flies)
        {
            Reset(Action.Airborne);
            Blocking = false;
            flight = k;
            flightDir = away;
            flightAlong = 0;
            knockSource = ScarRules.SourceFor(from?.Spec, a);
        }
        else if (k.Distance > 0)
        {
            Push(away * k.Distance);
            if (casting && Current != Action.Stagger && Current != Action.Dead) Reset(Action.Idle); // moved against its will: the cast is cut, refunded
        }
        else if (k.Result == ShoveResult.Stagger && !casting && Current != Action.Stagger && Current != Action.Dead) Stagger(CombatTuning.PlayerFlinchTime);
        if (k.Result != ShoveResult.Held) Note?.Invoke($"{a.Id} de {from.Name}: {DisplayText.Of(k.Result)}");
    }

    void KnockedDown()
    {
        Reset(Action.Down);
        staggerLength = flight.GetUp * StatRules.Quickness(Stats);
        shake = Mathf.Max(shake, 0.3f);
        arena.Fx.Dust(arena.OnGround(transform.position), 8);
        TryInflictScar();
    }

    void TryInflictScar()
    {
        var look = ArenaBootstrap.BossLook;
        if (look == null) return;
        string desc = ScarRules.TryInflict(Rng, knockSource, look, out var scar);
        if (desc == null) return;
        ArenaBootstrap.PendingBossScars.Add(scar);
        if (Body && Body.Figure && Body.Figure.Human) Body.Figure.Human.RefreshMarks(look);
        Note?.Invoke($"Te quedó {desc}");
    }

    // 0 standing .. 1 lying, through the get-up time: down at once, up again over its end.
    float DownAmount
    {
        get
        {
            if (Current != Action.Down) return 0;
            float t = ActionTime / Mathf.Max(staggerLength, 1e-4f);
            return Mathf.Min(Mathf.SmoothStep(0, 1, t / DownDropShare), 1 - Mathf.SmoothStep(0, 1, (t - (1 - GetUpShare)) / GetUpShare));
        }
    }

    // An enemy's parry caught a heavy blow: open for a moment.
    public void GetParried()
    {
        Stagger(CombatTuning.PlayerStaggerTime);
        arena.Fx.Parry(Rig.TipWorld(0));
        Note?.Invoke("¡te hicieron parry!");
    }

    void Stagger(float seconds, bool refund = true)
    {
        Reset(Action.Stagger, refund);
        staggerLength = seconds;
        Blocking = false;
    }

    public void StruckForTest(ArenaEnemy from, float amount) => Damage(amount, from);

    void Damage(float amount, ArenaEnemy from, bool overTime = false)
    {
        if (arena.Spectate && arena.ActiveOuting != null) return;
        if (Barrier.Active)
        {
            float through = Barrier.Absorb(amount, out bool broke);
            Note?.Invoke(broke ? $"¡barrera rota! pasan {through:0.#}" : $"barrera: absorbe {amount:0.#} · quedan {Barrier.Points:0}");
            amount = through;
            if (amount <= 0f) return;
        }
        if (from && !overTime)
        {
            var setBonus = ArmourSetBonus;
            amount *= WeaponPassives.DamageTakenFactor * setBonus.DamageTakenFactor;
            if (setBonus.ThornsDamage > 0f && from.Alive)
                from.Hurt(setBonus.ThornsDamage, Loc.T("espinas", "thorns"));
            if (amount >= 16f) Combo.ResetOnHeavyHit();
        }
        if (!GodMode) Health = Mathf.Max(0, Health - amount);
        shake = Mathf.Max(shake, Mathf.Clamp(amount / 25f, 0.15f, 0.6f));
        if (from) { Rig.Jolt(0.04f); arena.Fx.Hurt(); arena.DropDragged(); arena.OnPlayerStruck(); } // a blow breaks the grip; poison and burns do not
        arena.Hurt(amount, showNumber: !overTime);
        if (overTime) dotUnshown += amount;
        float heal = Alive ? Passives.SecondWind(Health, MaxHealth, Time.timeAsDouble) : 0; // never lifts the dead
        if (heal > 0)
        {
            Health = Mathf.Min(MaxHealth, Health + heal);
            SkillVigor.Gain(PassiveTuning.SecondWindVigor);
            Note?.Invoke($"Segundo Aliento: +{heal:0} vida, +{PassiveTuning.SecondWindVigor:0} vigor");
        }
        if (Health <= 0 && Current != Action.Dead)
        {
            Reset(Action.Dead);
            Blocking = false;
            arena.PlayerDied();
        }
    }

    void Push(Vector3 by)
    {
        if (!body.enabled) return;
        var before = transform.position;
        body.Move(by);
        if (arena.Cave != null)
        {
            var clamped = arena.Clamp(transform.position, Radius, before);
            clamped.y = arena.GroundY(clamped) + BodyHalfHeight;
            if ((clamped - transform.position).sqrMagnitude > 1e-8f) MoveToGround(clamped);
        }
    }

    void SnapToGround()
    {
        if (!arena || arena.Cave == null) return;
        float targetY = arena.GroundY(transform.position) + BodyHalfHeight;
        if (Mathf.Abs(transform.position.y - targetY) > 1e-5f)
            MoveToGround(new Vector3(transform.position.x, targetY, transform.position.z));
    }

    void MoveToGround(Vector3 p)
    {
        if (body && body.enabled)
        {
            body.Move(p - transform.position);
            if ((p - transform.position).sqrMagnitude <= 1e-6f) return;
        }
        TeleportFlat(p);
    }

    void TeleportFlat(Vector3 p)
    {
        body.enabled = false;
        transform.position = p;
        body.enabled = true;
    }

    // Runs after CrowdSystem (-500) and before FirstPersonBody (100) so horizontal crowd nudges never leave the player off the slope.
    void LateUpdate()
    {
        if (arena && arena.Cave != null && arena.Cave.Relief)
            SnapToGround();
    }

    // ---------- Body ----------

    void Walk(Vector2 input, float dt)
    {
        var before = transform.position;
        float water = arena.WaterFactorAt(transform.position);
        bool cave = arena.Cave != null;
        if (Current == Action.Dodge)
        {
            float t = Progress;
            float dur = CombatRules.DodgeTime(Loadout, Passives.HeavyPenaltyFactor, FeltKg);
            float speed = skillDodgeDistance > 0f
                ? skillDodgeDistance / dur * 1.5f * (1 - t * t) * water
                : (CombatRules.DodgeDistance(Loadout, Passives.LightDodgeBonus, FeltKg) + Passives.DodgeReachBonus) * Passives.IronHabitMove(Loadout.WeightClass == WeightClass.Heavy) * StatRules.Agility(Stats) / dur * 1.6f * (1 - t * t) * water; // fast out, easing in
            if (cave) body.Move(dodgeDir * speed * dt);
            else body.SimpleMove(dodgeDir * speed);
            DodgeShift = Quaternion.Inverse(Quaternion.Euler(0, yaw, 0)) * -dodgeDir * (0.05f * Mathf.Sin(t * Mathf.PI)) + Vector3.down * 0.06f * Mathf.Sin(t * Mathf.PI);
        }
        else
        {
            float baseFactor = Current switch
            {
                Action.Charge => 0.5f * (Loadout.Draws ? Passives.SureStepFactor : 1), Action.Swing => 0.45f, Action.Heavy => 0.25f, Action.Stagger => 0.1f, _ => 1f,
            };
            float factor = Blocking ? 0.5f
                : Cast is { Preparing: true } ? Passives.PrepMoveFactor(SkillRules.IsMagic(Cast.Recipe) ? Passives.OpenChannelFactor : baseFactor)
                : baseFactor;
            if (LoadsBolt && Magazine.Reloading) factor = Mathf.Min(factor, AmmoTuning.ReloadWalkFactor); // loading the crossbow
            var dir = Quaternion.Euler(0, yaw, 0) * new Vector3(input.x, 0, input.y).normalized;
            // Impulso: the best of the enemies whose back the run points at.
            float momentum = 1;
            if (Sprinting)
                foreach (var e in arena.Enemies)
                {
                    if (!e || !e.Alive || e.Ally) continue;
                    var to = e.transform.position - transform.position;
                    to.y = 0;
                    momentum = Mathf.Max(momentum, Passives.MomentumFactor(true, to.magnitude, Vector3.Angle(dir, to), Vector3.Angle(e.Facing, -to)));
                }
            var velocity = dir * Speed * GearSpeed * factor * (Sprinting ? RunFactor * momentum : 1) * (Sneaking ? SenseTuning.SneakSpeedFactor : 1f) * Statuses.SpeedFactor * Sheet.MoveSpeedFactor * Passives.SpeedFactor(Health, MaxHealth) * Passives.IronHabitMove(Loadout.WeightClass == WeightClass.Heavy) * water * (arena.Dragged ? OutingTuning.DragSpeedFactor : 1f) * (arena.CarryingCargo ? ErrandSiteTuning.CargoSpeedFactor : 1f);
            if (UsingConsumable || (WalkToggled && !Sprinting)) velocity = Vector3.ClampMagnitude(velocity, GaitTuning.WalkSpeed); // slowing effects still slow it
            if (Body) Body.Figure.Pace = Sprinting ? Gait.Run : WalkToggled ? Gait.Walk : Gait.Trot;
            if (cave) body.Move(velocity * dt);
            else body.SimpleMove(velocity);
            DodgeShift = Vector3.zero;
            // A skill's self dash through the wind-up: ahead (Embestida), stopping once a foe is in reach, or back (Repliegue).
            if (dashLeft > 0)
            {
                if (dashSign > 0 && arena.NearestInCone(cam.position, Forward, CombatRules.Light(Loadout, 0).Reach * SkillTuning.DashStopShare, SkillTuning.MeleeHalfAngle)) dashLeft = 0;
                float dash = Mathf.Min(dashLeft, dashSpeed * dt);
                dashLeft -= dash;
                if (dash > 0) body.Move(Forward * (dash * dashSign));
            }
        }
        // Nobody walks through an enemy: pushed back out of their bodies (except during an invulnerable skill dash like Paso Fugaz).
        // Companions do not block: they step out of the way themselves (ArenaEnemy.Separate), and where they cannot, the player must not be trapped.
        if (!(Current == Action.Dodge && skillDodgeDistance > 0f))
        {
            foreach (var e in arena.Enemies)
            {
                if (!e || !e.Alive || e.Ally) continue;
                var d = transform.position - e.transform.position;
                d.y = 0;
                float min = Radius + e.Radius;
                if (d.sqrMagnitude < min * min && d.sqrMagnitude > 1e-6f) body.Move(d.normalized * (min - d.magnitude));
            }
        }
        if (cave)
        {
            var clamped = arena.Clamp(transform.position, Radius, before);
            clamped.y = arena.GroundY(clamped) + BodyHalfHeight;
            if ((clamped - transform.position).sqrMagnitude > 1e-8f) MoveToGround(clamped);
        }
        var step = transform.position - before;
        step.y = 0;
        HorizontalSpeed = dt > 0 ? step.magnitude / dt : 0;
    }

    void Settle(float dt)
    {
        // Fallen: the view sinks to the floor.
        pitch = Mathf.MoveTowards(pitch, -20, dt * 60);
        cam.localPosition = Vector3.MoveTowards(cam.localPosition, new Vector3(0, -0.6f, 0), dt * 1.5f);
        cam.localRotation = Quaternion.Euler(pitch, 0, 25);
        if (arena.Cave == null) body.SimpleMove(Vector3.zero);
    }

    void Apply()
    {
        if (Current == Action.Dead) return;
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        // Thrown: the eyes ride the arc and tip up a little; knocked down: low, looking slightly up, a slight roll.
        float lift = Current == Action.Airborne ? CombatRules.FlightAt(flight, ActionTime).up : 0;
        float air = Current == Action.Airborne && flight.Airtime > 0 ? Mathf.Sin(Mathf.Clamp01(ActionTime / flight.Airtime) * Mathf.PI) : 0;
        float down = DownAmount;
        float sneakDrop = Sneaking ? CaveTuningGame.SneakCameraDrop : 0f;
        float sitDrop = SitEyeDrop * SitWeight;
        cam.localPosition = new Vector3(0, eyeHeight - 0.9f + lift - DownEyeDrop * down - sneakDrop - sitDrop, 0) + DodgeShift * 0.5f + viewBob.Offset;
        float roll = Current == Action.Dodge ? -Vector3.Dot(dodgeDir, Quaternion.Euler(0, yaw, 0) * Vector3.right) * 7 * Mathf.Sin(Progress * Mathf.PI) : DownRoll * down;
        var jitter = shake > 0 ? new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * shake * 2.5f : Vector3.zero;
        cam.localRotation = Quaternion.Euler(pitch - kick + jitter.y - AirPitch * air - DownPitch * down, jitter.x, roll);
    }
}
