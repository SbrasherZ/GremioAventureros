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
public sealed class ArenaPlayer : MonoBehaviour
{
    public const float Speed = 4.4f, Sensitivity = 0.1f, Radius = 0.4f, EyeHeight = 1.62f;
    // Airborne: thrown by an enemy's blow (CombatRules.KnockOnPlayer); Down: knocked down, getting up. No input in either.
    public enum Action { Idle, Swing, Charge, Heavy, Dodge, Stagger, Dead, Airborne, Down }
    // The view when thrown or knocked down: kept gentle (the body moves, the camera only tilts a little, never spins).
    const float AirPitch = 6, DownEyeDrop = 0.9f, DownPitch = 10, DownRoll = 8; // metres, degrees
    const float DownDropShare = 0.1f, GetUpShare = 0.35f; // of the get-up time: falling to the floor, rising again
    const float Fov = 70, DrawFov = 62, FovEase = 40; // degrees; drawing a bow narrows the view, eased at FovEase degrees a second

    ArenaBootstrap arena;
    CharacterController body;
    Transform cam;
    public Camera View { get; private set; }
    public FirstPersonRig Rig { get; private set; }
    public Loadout Loadout { get; private set; }
    public Magazine Magazine { get; private set; } // the bolts of a repeating crossbow; null for everything else
    public StatBlock Stats { get; private set; } = StatBlock.Reference();
    public Vigor Vigor { get; private set; }
    public Vigor Mana { get; private set; } // spent only with a magic focus in the main hand
    public readonly StatusSet Statuses = new StatusSet();
    public readonly BuffSet Buffs = new BuffSet();
    // Keys 1-5 (ArenaPlayer.UseSkill): a class's recipes (Core/Skills.cs), the Warrior's until the arena sets another
    // (UseSkillSet). Unlock levels are not enforced in the arena.
    public SkillBar Skills { get; private set; } = new SkillBar(SkillCatalog.Warrior);
    public void UseSkillSet(SkillRecipe[] set) { if (Skills.Slots != set) Skills = new SkillBar(set); }
    // Passive ranks (Core/Passives.cs), bought in the build panel; each modifier is read where its rule is.
    public readonly PassiveCombat Passives = new PassiveCombat(new PassiveBuild());
    public SkillCast Cast { get; private set; } // the skill being performed; its motion is shown as a Swing or a Heavy
    int castSlot = -1;
    SkillUse castUse; // per-use passive state for Cast (Sobrecarga, Proyectil Extra, Economía Arcana)
    float dashLeft, dashSpeed, dashSign = 1; // a skill's self dash: metres left, speed, +1 ahead or -1 back
    ArenaEnemy mark; // a homing skill's target, taken at cast
    // Areas still landing their hits on their own clock (a recipe with an Interval): where, which recipe, any mark and the cast's passive state.
    readonly System.Collections.Generic.List<(SkillPulse pulse, SkillRecipe recipe, Vector3 at, ArenaEnemy mark, SkillUse use)> pulses = new();
    public float Health { get; private set; }
    public float MaxHealth => StatRules.MaxHealth(Stats);
    public bool GodMode;       // hits land and are shown but take no health (the scripted bot)
    public bool InputEnabled = true;
    public bool Sprinting { get; private set; }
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
    // Critical hits: Core's rule with the randomness injected; a fixed seed so a test run repeats.
    public System.Random Rng = new System.Random(CritSeed);
    const int CritSeed = 20261117;

    public Action Current { get; private set; }
    public float ActionTime { get; private set; } // seconds in the current action
    float actionLength;
    public float Progress { get; private set; }   // 0..1 through a swing, a heavy or a dodge
    public int ComboStep { get; private set; }
    public int ChargeLevel { get; private set; }
    public float ChargeProgress { get; private set; }
    // A bow's draw (Loadout.Draws, a Charge): 0..1 through CombatRules.DrawTime; at 1 it is drawn and a left click looses.
    public float DrawProgress { get; private set; }
    public bool Drawn => Current == Action.Charge && Loadout.Draws && DrawProgress >= 1;
    public int LastHand { get; private set; } = -1;
    public bool Blocking { get; private set; }
    public float BlockWeight { get; private set; } // 0..1, eased, for the arms
    public float ParryFlick => parryReady && Blocking ? Mathf.Clamp01(1 - (Time.time - blockStart) / CombatTuning.ParryWindow) : 0;
    public bool Whiffed { get; private set; }      // the heavy in recovery missed: goblins punish it
    public bool InHeavyRecovery => Current == Action.Heavy && Progress > CombatTuning.HeavyHitAt;
    public bool Attacking => Current is Action.Swing or Action.Heavy;
    public bool Invulnerable => Current == Action.Dodge && ActionTime < StatRules.DodgeInvulnerable(Stats);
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
    float pressTime, comboUntil = -1, blockStart, lastParryOpen = -10, shake, kick, assistLeft, staggerLength, lastMove, counterUntil = -1, bashReadyAt;
    int guardSeen; // "guard" moves already shown for the guard held now
    float yaw, pitch;
    Vector3 dodgeDir, flightDir;
    Knock flight;
    float flightAlong;

    public static ArenaPlayer Create(ArenaBootstrap arena, Vector3 at, float yaw)
    {
        var go = new GameObject("Jugador");
        go.transform.position = at + Vector3.up * 0.9f;
        var p = go.AddComponent<ArenaPlayer>();
        p.arena = arena;
        p.yaw = yaw;
        p.body = go.AddComponent<CharacterController>();
        p.body.height = 1.8f;
        p.body.radius = Radius;
        var cam = new GameObject("Camara", typeof(Camera), typeof(AudioListener));
        p.cam = cam.transform;
        p.cam.SetParent(go.transform, false);
        p.cam.localPosition = new Vector3(0, EyeHeight - 0.9f, 0);
        p.View = cam.GetComponent<Camera>();
        p.View.nearClipPlane = 0.03f;
        p.View.fieldOfView = Fov;
        p.Rig = FirstPersonRig.Create(p.cam, p);
        p.SetStats(p.Stats);
        return p;
    }

    public void Equip(Loadout l)
    {
        Loadout = l;
        Magazine = l.MainProfile.Magazine > 0 ? new Magazine(l.MainProfile.Magazine, l.MainProfile.Reload) : null;
        Rig.Equip(l);
        Reset(Action.Idle);
        ComboStep = 0;
    }

    // A new build: health, vigor and mana from it, all full.
    public void SetStats(StatBlock stats)
    {
        Stats = stats;
        Vigor = new Vigor(StatRules.MaxVigor(stats)) { Regen = StatRules.VigorRegen(stats) };
        Mana = new Vigor(StatRules.MaxMana(stats)) { Regen = StatRules.ManaRegen(stats) };
        Health = MaxHealth;
    }

    // A status, shortened by the stats' resistance.
    public void Afflict(Status s) => Statuses.Apply(s, (1 - StatRules.StatusResist(Stats, s)) * Passives.StatusFactor);

    // Attack speed from Dexterity, for physical attacks only (a spell keeps the focus's pace).
    // Celeridad speeds every attack; Carcaj Ligero a bow's or crossbow's.
    float SpeedFactor => (Loadout.IsMagic ? 1 : StatRules.AttackSpeedFactor(Stats)) * Buffs.SpeedFactor * QuiverFactor;
    float QuiverFactor => Loadout.IsRanged && !Loadout.IsMagic ? Passives.QuiverFactor : 1;
    // The draw has its own Dexterity weight and no MaxAttackSpeed cap: only DrawFloor stops it.
    public float DrawSpeed => Loadout.Speed * StatRules.DrawSpeedFactor(Stats) * Buffs.SpeedFactor * Statuses.SpeedFactor * QuiverFactor;

    // The blow with this build's potency, Fortaleza, Concentración and, if it crits, the critical multiplier.
    Blow WithStats(Blow b, bool forceCrit = false)
    {
        bool crit = StatRules.RollCrit(Stats, Rng, forceCrit);
        var weapon = b.Hand == 1 ? Loadout.Off : Loadout.Main;
        float critMult = StatRules.CritMultiplier(Stats, weapon.Traits.Damage == DamageKind.Magic);
        if (crit) Note?.Invoke("¡crítico!");
        return b.Times(StatRules.DamageFactor(Stats, weapon, crit) * Buffs.DamageFactor * Passives.ConcentrationFactor(Time.timeAsDouble))
            .WithCrit(crit, critMult);
    }

    // Back to full, at a spot, for a new wave.
    public void Restore(Vector3 at, float facing)
    {
        Health = MaxHealth;
        Vigor.Refill();
        Mana.Refill();
        Magazine?.Refill();
        Statuses.Clear();
        Buffs.Clear();
        Skills.Reset();
        pulses.Clear();
        Passives.Reset();
        Sneaking = false;
        lastCombatNoiseAt = float.NegativeInfinity;
        Reset(Action.Idle, false);
        Teleport(at);
        yaw = facing;
        pitch = 0;
    }

    public void Teleport(Vector3 at)
    {
        body.enabled = false; // a CharacterController overwrites a plain transform move
        transform.position = at + Vector3.up * 0.9f;
        body.enabled = true;
    }

    // Moves to a new room's start without touching health, vigor, mana, statuses, buffs or cooldowns.
    public void PlaceAt(Vector3 at, float facing)
    {
        Blocking = false;
        held = false;
        Sprinting = false;
        Sneaking = false;
        Reset(Action.Idle, false);
        Teleport(at);
        yaw = facing;
        pitch = 0;
        Apply();
    }

    // Rests at a Safe room's campfire: full health, vigor and mana.
    public void Rest()
    {
        Health = MaxHealth;
        Vigor.Refill();
        Mana.Refill();
        Magazine?.Refill();
        Statuses.Clear();
    }

    // Aim helper for the bot and the tests: turn at once to look at a point.
    public void LookAt(Vector3 point)
    {
        var d = point - cam.position;
        yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -80, 80);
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
        Blocking = blocking;
        BlockWeight = blocking ? 1 : 0;
        blockStart = Time.time - 1;
        Rig.Animate(0);
    }

    void Reset(Action a, bool refund = true)
    {
        if (refund && a != Action.Dead && Cast != null && Cast.Landed == 0 && castSlot >= 0)
        {
            Skills.Refund(castSlot, Vigor, Mana);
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
        DrawProgress = 0;
        overdraw = false;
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
        Vigor.Tick(dt, now, Blocking, Passives.RegenFactor(now));
        Mana.Tick(dt, now, false, Loadout?.RecoveryFactor ?? 1);
        Buffs.Tick(dt);
        TickPulses(dt);
        if (Magazine != null && Magazine.Tick(dt)) Note?.Invoke($"cargador lleno: {Magazine.Loaded} virotes");

        // Statuses: burns and poison hurt; a shock stuns for an instant.
        float dot = Statuses.Tick(dt, HorizontalSpeed > 0.5f || Attacking);
        if (dot > 0) Damage(dot, null);
        if (Current == Action.Dead) { Settle(dt); return; }

        ActionTime += dt;
        if (Statuses.Stunned && ((Cast != null && Cast.Landed == 0) || Current == Action.Charge)) Reset(Action.Idle);
        bool stunned = Statuses.Stunned || Current is Action.Stagger or Action.Airborne or Action.Down;
        if ((Current is Action.Stagger or Action.Down) && ActionTime >= staggerLength) Reset(Action.Idle);

        bool canRead = InputEnabled && keyboard != null && mouse != null && !stunned;
        bool wantSneak = !stunned && (arena.PlayerSneakingForTest || (canRead && keyboard.leftCtrlKey.isPressed));
        Vector2 move = Vector2.zero;
        if (canRead)
        {
            Look(mouse);
            move = new Vector2((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0), (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
            Attack(mouse, now);
            Guard(mouse);
            if (keyboard.spaceKey.wasPressedThisFrame) Dodge(move, now);
            Sneaking = wantSneak && Current != Action.Dodge;
            if (Sneaking) Sprinting = false;
            Sprint(!Sneaking && keyboard.shiftKey.isPressed && move.sqrMagnitude > 0, dt, now);
        }
        else
        {
            TurnRate = PitchRate = 0;
            if (Blocking) { Blocking = false; }
            held = false;
            Sprinting = false;
            Sneaking = wantSneak && Current != Action.Dodge;
        }
        Advance(dt, now, mouse);
        View.fieldOfView = Mathf.MoveTowards(View.fieldOfView, Current == Action.Charge && Loadout.Draws ? DrawFov : Fov, FovEase * dt);
        if (Blocking && Time.time - blockStart >= (guardSeen + 1) * EnemyAiTuning.SustainedGuardSeconds) { guardSeen++; Moved?.Invoke(PlayerMove.Guard); }
        Walk(move, dt);
        Apply();
        BlockWeight = Mathf.MoveTowards(BlockWeight, Blocking ? 1 : 0, dt / 0.09f);
    }

    void Look(Mouse mouse)
    {
        Vector2 turn = mouse.delta.ReadValue() * (Sensitivity * GameSettings.MouseSensitivity);
        TurnRate = turn.x / Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
        PitchRate = turn.y / Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
        yaw += turn.x;
        pitch = Mathf.Clamp(pitch - turn.y, -80, 80);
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
            else if (Current == Action.Idle && !Blocking) StartSwing(Time.time <= comboUntil ? ComboStep : 0, now);
            else if ((Current == Action.Swing && resolved) || (Current == Action.Heavy && resolved)) buffered = true;
        }
        if (button.wasReleasedThisFrame)
        {
            held = false;
            if (Current == Action.Charge) Release(now);
        }
        // A magazine fires as long as the button is held, and never charges.
        if (Magazine != null)
        {
            bool firing = held && button.isPressed;
            if (firing && Current == Action.Idle && !Blocking && Magazine.Ready) StartSwing(Time.time <= comboUntil ? ComboStep : 0, now);
            else if (Current == Action.Swing) buffered = firing;
            return;
        }
        // Held past the threshold before the blow lands: it becomes a charge.
        if (held && button.isPressed && Current == Action.Swing && Cast == null && !resolved && Time.time - pressTime >= CombatTuning.HoldThreshold)
        {
            Reset(Action.Charge);
            ActionTime = Time.time - pressTime - CombatTuning.HoldThreshold;
            Moved?.Invoke(PlayerMove.ChargeStart);
        }
    }

    // A bow or single-shot crossbow: the right button held draws (a Charge, DrawProgress filling); drawn, the left button's
    // release looses: a plain arrow if held under the charge threshold, else the charged shot of the level it over-drew to.
    // Let go of the right button without loosing: the draw is dropped (a feint). One arrow per draw.
    void Draw(Mouse mouse, double now)
    {
        bool aim = mouse.rightButton.isPressed;
        var left = mouse.leftButton;
        if (!aim) arrowSpent = false;
        if (left.wasPressedThisFrame && !aim) Note?.Invoke("tensa primero (clic derecho)");
        if (Current == Action.Charge && !aim) { Moved?.Invoke(PlayerMove.Feint); Reset(Action.Idle); return; }
        if (Current == Action.Idle && aim && !arrowSpent) { Reset(Action.Charge); Moved?.Invoke(PlayerMove.ChargeStart); }
        if (Current != Action.Charge) return;
        if (left.wasPressedThisFrame && DrawProgress >= 1) { overdraw = true; pressTime = Time.time; }
        if (overdraw && !left.isPressed) Loose(now);
    }

    // The draw was the wind-up: the arrow leaves at once, harder for the slow pace (CombatTuning.DrawnShotDamage).
    void Loose(double now)
    {
        arrowSpent = true;
        bool charged = ChargeLevel > 0;
        if (charged) Release(now);
        else StartSwing(0, now);
        Progress = charged ? CombatTuning.HeavyHitAt : CombatTuning.LightHitAt;
        pendingBlow = pendingBlow.Times(CombatTuning.DrawnShotDamage);
    }

    void StartSwing(int step, double now)
    {
        if (!CanSwing) { Note?.Invoke("sin vigor"); return; }
        if (Magazine != null)
        {
            if (!Magazine.Fire()) return; // reloading: the click is lost
            if (Magazine.Reloading) Note?.Invoke($"cargador vacío: recargando ({Magazine.ReloadTime:0.0} s)");
        }
        if (!Loadout.IsRanged) Vigor.Spend(CombatRules.LightVigorCost(Loadout), now); // a spend of 0 would still hold back the regen
        Passives.Fought(now);
        MarkCombatNoise();
        Reset(Action.Swing);
        ComboStep = step % CombatTuning.ComboLength;
        actionLength = CombatRules.SwingTime(Loadout, SpeedFactor) / Statuses.SpeedFactor;
        pendingBlow = Countered(WithStats(CombatRules.Light(Loadout, ComboStep)));
        LastHand = pendingBlow.Hand;
        buffered = false;
        Swung?.Invoke(pendingBlow.Hand, false);
        Moved?.Invoke(Loadout.IsRanged ? PlayerMove.Shot : PlayerMove.Basic);
        AimAssist(pendingBlow.Reach);
        arena.Fx.Whoosh(0.9f + 0.1f * ComboStep);
    }

    void Release(double now)
    {
        bool magic = Loadout.IsMagic;
        if (magic ? !Mana.CanAct : !CanSwing) { Reset(Action.Idle); Note?.Invoke(magic ? "sin maná para el hechizo cargado" : "sin vigor para el pesado"); return; }
        int level = Mathf.Max(1, ChargeLevel);
        float cost = magic ? CombatRules.HeavyManaCost(Loadout, level) : CombatRules.HeavyVigorCost(Loadout, level);
        if (cost > 0) (magic ? Mana : Vigor).Spend(cost, now);
        Passives.Fought(now);
        MarkCombatNoise();
        releasedArc = CombatRules.HeavyArcFor(Loadout, flick.Chosen);
        bool flicked = flick.Chosen != null && releasedArc == flick.Chosen;
        Reset(Action.Heavy);
        actionLength = CombatRules.HeavyTime(Loadout, SpeedFactor) / Statuses.SpeedFactor;
        pendingBlow = Countered(WithStats(CombatRules.Heavy(Loadout, level)).Times(Passives.ChargedHeavyFactor));
        ChargeLevel = level;
        LastHand = pendingBlow.Hand;
        buffered = false;
        Whiffed = false;
        Swung?.Invoke(pendingBlow.Hand, true);
        Moved?.Invoke(PlayerMove.Heavy);
        AimAssist(pendingBlow.Reach);
        Note?.Invoke($"pesado nivel {level}: {(magic ? "maná" : "vigor")} −{cost:0}" + (flicked ? $" · {DisplayText.Of(releasedArc)}" : ""));
        arena.Fx.Whoosh(0.7f);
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
                float speed = CombatRules.AttackSpeed(Loadout, SpeedFactor) * Statuses.SpeedFactor * Passives.QuickHandFactor;
                float heldFor = overdraw ? Time.time - pressTime : 0;
                ChargeLevel = CombatRules.ChargeLevel(heldFor, speed);
                ChargeProgress = CombatRules.ChargeProgress(heldFor, speed);
                break;
            }
            case Action.Charge:
            {
                float speed = CombatRules.AttackSpeed(Loadout, SpeedFactor) * Statuses.SpeedFactor * (Loadout.IsMagic ? Passives.SpellChargeFactor : 1);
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
                Progress = Mathf.Min(1, ActionTime / CombatRules.DodgeTime(Loadout));
                if (Progress >= 1) Reset(Action.Idle);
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
                    clamped.y = 0.9f;
                    TeleportFlat(clamped);
                }
                if (hitWall)
                {
                    float hurt = CombatRules.ImpactDamage(CombatRules.FlightSpeed(flight, ActionTime));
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
        if (Loadout.IsRanged)
        {
            if (!Loadout.IsMagic) b = b.Times(Passives.AlertShot(Time.timeAsDouble)); // Pie Atento: an arrow or bolt takes it
            Projectile.Fire(arena, ShotOrigin(), cam.forward, b, Loadout.MainProfile.Family is WeaponFamily.Bow or WeaponFamily.Crossbow or WeaponFamily.RepeatingCrossbow,
                b.Heavy && CombatRules.Pierces(Loadout));
            arena.Fx.Whoosh(1.4f);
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
        ArenaEnemy nearest = null, behind = null;
        float nearestDistance = float.MaxValue, behindDistance = float.MaxValue;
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
            e.TakeBlow(b, transform.position, false, push, swing, sideways);
            hits++;
        }
        if (nearest != null) { nearest.TakeBlow(b, transform.position, false, pierce: pierce); hits++; }
        if (pierce && behind != null) { behind.TakeBlow(CombatRules.Pierced(b), transform.position, false, pierce: true); hits++; }
        if (hits > 0)
        {
            Hits += hits;
            kick = b.Heavy ? 2.5f : 1.2f;
            arena.Fx.HitStop(b.Heavy ? CombatTuning.HitStopHeavy : CombatTuning.HitStopLight);
        }
        return hits;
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
        if (Time.time < bashReadyAt || !Vigor.CanAct) return;
        bashReadyAt = Time.time + CombatTuning.ShieldBashCooldown;
        Vigor.Spend(CombatTuning.ShieldBashVigor, now);
        Passives.Fought(now);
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
        target.Shoved(WithStats(CombatRules.ShieldBash(Loadout)), knock, transform.position);
        if (result == ShoveResult.Held) Push(-Forward * CombatTuning.ShoveRecoil);
        Hits++;
        Note?.Invoke($"golpe de escudo: {target.Name} {DisplayText.Of(result)}" + (result == ShoveResult.Held ? " · retrocedes" : ""));
    }

    // ---------- Skills (recipes: Core/Skills.cs) ----------

    // Slot i of the bar: Core checks cooldown and resource and pays; a recipe with a motion then plays it as a basic swing or a
    // heavy, landing its hits on time (SkillCast); one without (a buff) resolves at once.
    public void UseSkill(int slot)
    {
        if (!Alive || Loadout == null || slot < 0 || slot >= Skills.Slots.Length) return;
        bool free = (Current == Action.Idle || ((Current is Action.Swing or Action.Heavy) && resolved)) && !Blocking;
        if (!free || Statuses.Stunned) return;
        var r = Skills.Slots[slot];
        string name = DisplayText.Skill(r);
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
        switch (Skills.Use(slot, Vigor, now, Mana))
        {
            case SkillRefusal.Cooldown: Note?.Invoke($"{name}: lista en {Skills.CooldownLeft(slot, now):0.0} s"); return;
            case SkillRefusal.Vigor: Note?.Invoke($"{name}: sin vigor (pide {r.Cost:0})"); return;
            case SkillRefusal.Mana: Note?.Invoke($"{name}: sin maná (pide {r.Cost:0})"); return;
        }
        Note?.Invoke($"{name}: {(SkillRules.IsMagic(r) ? "maná" : "vigor")} −{r.Cost:0}");
        Passives.Fought(now);
        MarkCombatNoise();
        Sprinting = false;
        var use = Passives.BeginSkill(r, Rng);
        if (use.Overcharged)
        {
            Note?.Invoke("¡sobrecarga!");
            arena.Fx.Parry(Rig.TipWorld(0));
        }
        if (r.Motion == SkillMotion.None) { ResolveSkill(r, use); return; }

        bool heavy = SkillRules.IsHeavy(r);
        Reset(heavy ? Action.Heavy : Action.Swing);
        ComboStep = 0;
        if (heavy) releasedArc = HeavyArc.Overhead;
        float swing = (heavy ? CombatRules.HeavyTime(Loadout, SpeedFactor) : CombatRules.SwingTime(Loadout, SpeedFactor)) / Statuses.SpeedFactor;
        Cast = new SkillCast(r, swing, heavy ? CombatTuning.HeavyHitAt : CombatTuning.LightHitAt, Passives.SkillPrepFactor);
        castSlot = slot;
        castUse = use;
        mark = target;
        float dash = r.Sum(SkillEffectKind.SelfDash);
        dashLeft = Mathf.Abs(dash);
        dashSign = dash < 0 ? -1 : 1;
        dashSpeed = dashLeft / Cast.FirstHit; // the dash covers the wind-up and ends as the blow lands
        LastHand = 0;
        Swung?.Invoke(0, heavy);
        Moved?.Invoke(heavy ? PlayerMove.Heavy : Loadout.IsRanged ? PlayerMove.Shot : PlayerMove.Basic);
        if (r.Shape == SkillShape.Melee) AimAssist(CombatRules.Light(Loadout, 0).Reach);
        arena.Fx.Whoosh(heavy ? 0.7f : 0.9f);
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
        foreach (var e in r.Effects)
            if (e.Kind == SkillEffectKind.Grant) { Buffs.Apply(e.Buff); Note?.Invoke($"{DisplayText.Of(e.Buff)} {SkillTuning.BuffTime:0} s"); }
        if (r.Shape == SkillShape.Self) { if (SkillRules.IsDisplacement(r)) Passives.Repositioned(Time.timeAsDouble); return; }
        if (r.Shape == SkillShape.Shot)
        {
            if (r.Interval > 0) { pulses.Add((new SkillPulse(r, use.TakeExtraProjectile()), r, default, mark, use)); return; } // each projectile aimed as it leaves
            int extra = Cast == null || Cast.Landed >= Cast.Hits ? use.TakeExtraProjectile() : 0;
            FireSkillShot(r, mark, use, extra);
            if (SkillRules.IsDisplacement(r)) Passives.Repositioned(Time.timeAsDouble); // any displacement skill arms Pie Atento after its own projectile
            return;
        }
        if (r.Shape == SkillShape.Ground)
        {
            var at = GroundPoint(r.Range * Passives.SkillRangeFactor);
            if (r.Interval > 0) pulses.Add((new SkillPulse(r), r, at, mark, use));
            else { arena.Fx.AreaBurst(at + Vector3.up * 0.05f, r.Radius); HitShape(r, at, use); }
        }
        else HitShape(r, r.Shape is SkillShape.Area or SkillShape.Line ? transform.position : cam.position, use);
        if (SkillRules.IsDisplacement(r)) Passives.Repositioned(Time.timeAsDouble);
    }

    // One hit's blow: Core builds it from BasePower × the recipe's % (with Pure or weapon element), then stats and passives.
    Blow SkillBlow(SkillRecipe r, SkillUse use = null) => WithStats(SkillRules.Blow(Loadout, r))
        .Times((SkillRules.IsHeavy(r) ? Passives.HeavySkillFactor : 1) * (use?.OverchargeFactor ?? 1));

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
                r.Has(SkillEffectKind.Homing) ? target : null, arrow);
        arena.Fx.Whoosh(1.4f);
    }

    // The living enemy a homing skill marks: the one closest to the crosshair within its range (SkillRules.Mark).
    ArenaEnemy MarkFor(SkillRecipe r)
    {
        var alive = arena.Enemies.FindAll(e => e && e.Alive && !e.Ally);
        var candidates = alive.ConvertAll(e =>
        {
            var d = e.transform.position - cam.position;
            d.y = 0;
            return (d.magnitude - e.Radius, Vector3.Angle(cam.forward, e.Center - cam.position));
        }).ToArray();
        int i = SkillRules.Mark(r, candidates, Passives.SkillRangeFactor);
        return i < 0 ? null : alive[i];
    }

    // Where the crosshair's ray meets the floor (y = 0), at most max metres away on the flat; looking level or up: max ahead.
    Vector3 GroundPoint(float max)
    {
        var f = cam.forward;
        float flat = new Vector2(f.x, f.z).magnitude;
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
                arena.Fx.AreaBurst(at + Vector3.up * 0.05f, r.Radius);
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
        int hits = 0;
        ArenaEnemy nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (var e in arena.Enemies.ToArray()) // a kill may spawn more (a slime splits)
        {
            if (!e || !e.Alive || e.Ally) continue;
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
        bool hit;
        if (pushPower > 0)
        {
            float ratio = CombatRules.ShoveRatio(CombatRules.Push(StatRules.Push(Stats), Loadout.SwungWeight, pushPower), e.Spec.Weight, CombatTuning.EnemyConstitution, e.Exhausted);
            var knock = CombatRules.KnockOf(ratio, HeavyArc.Thrust, e.Spec.Weight);
            LastShove = knock.Result;
            hit = e.Shoved(blow, knock, from);
        }
        else hit = e.TakeBlow(blow, from, projectile, arc: releasedArc);
        if (!hit) return 0; // dodged, parried, shield-blocked or not its fight
        if (e.Alive)
        {
            if (SkillRules.Silences(r) && e.Silence()) Note?.Invoke($"{e.Name}: silenciado");
            foreach (var x in r.Effects)
                if (x.Kind == SkillEffectKind.Inflict) e.Statuses.Apply(x.Status);
                else if (x.Kind == SkillEffectKind.InflictElement && SkillRules.StatusOf(blow.Element) is Status st) e.Statuses.Apply(st);
        }
        return 1;
    }

    // A shot or a focus's basic attack needs no vigor.
    bool CanSwing => Loadout.IsRanged || Vigor.CanAct;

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
        bool want = mouse.rightButton.isPressed && Loadout.CanGuard; // a bow or crossbow raises no guard
        bool free = Current == Action.Idle || (Current == Action.Swing && resolved) || Current == Action.Charge;
        if (want && !Blocking && free)
        {
            if (Current == Action.Charge) Moved?.Invoke(PlayerMove.Feint); // the charge cancelled by the guard: a feint
            if (Current != Action.Idle) Reset(Action.Idle);
            Blocking = true;
            blockStart = Time.time;
            guardSeen = 0;
            parryReady = Time.time - lastParryOpen >= CombatTuning.ParryRecovery;
            if (parryReady) lastParryOpen = Time.time;
        }
        else if (!want && Blocking) Blocking = false;
        if (Blocking && Current != Action.Idle) Blocking = false;
    }

    void Dodge(Vector2 input, double now)
    {
        bool free = Current == Action.Idle || Current == Action.Charge || ((Current == Action.Swing || Current == Action.Heavy) && resolved);
        if (!free || !Vigor.CanAct) return;
        float cost = CombatRules.DodgeVigor(Loadout) * StatRules.Quickness(Stats) * Passives.DodgeVigorFactor;
        Passives.Dodged();
        Passives.Repositioned(now);
        Sprinting = false;
        Vigor.Spend(cost, now);
        Blocking = false;
        var local = input.sqrMagnitude > 0 ? new Vector3(input.x, 0, input.y).normalized : Vector3.back;
        dodgeDir = Quaternion.Euler(0, yaw, 0) * local;
        if (Current == Action.Charge) Moved?.Invoke(PlayerMove.Feint); // the charge cancelled by the step: a feint
        Reset(Action.Dodge);
        Moved?.Invoke(PlayerMove.Dash);
        arena.Fx.Whoosh(0.6f);
        Note?.Invoke($"esquiva: vigor −{cost:0}");
    }

    // Shift held while moving: run, if there is vigor to start and nothing else is going on. It drains vigor as it goes, so none
    // comes back meanwhile (each Vigor.Spend holds the regeneration back), and stops when vigor runs out.
    void Sprint(bool want, float dt, double now)
    {
        bool can = want && Current == Action.Idle && !Blocking && Vigor.CanAct;
        if (want && !can && !Sprinting && !Vigor.CanAct && Current == Action.Idle) Note?.Invoke("sin vigor para correr");
        Sprinting = can;
        if (Sprinting) Vigor.Spend(CombatTuning.SprintVigorPerSecond * dt, now);
    }

    public float RunFactor => CombatRules.RunFactor(CombatRules.PlayerKg(Loadout), StatRules.RunDexterity(Stats), Passives.RunLossFactor);

    // An enemy's blow reaches the player. Null: it went through a dodge. The attacker hears back what happened.
    public DefenceResult? ReceiveAttack(ArenaEnemy from, EnemyAttack a, float damage, bool projectile, Vector3 origin)
    {
        if (!Alive || (arena.Spectate && arena.ActiveOuting != null)) return null;
        if (Invulnerable) { Note?.Invoke($"esquivado: {a.Id}"); return null; }
        Passives.Fought(Time.timeAsDouble);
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
        var guard = (Loadout.Guard.reduction, Loadout.Guard.vigorPerDamage * StatRules.BlockVigorFactor(Stats));
        var result = CombatRules.Defend(damage, a.Unblockable, a.GuardCrush, a.Heavy, projectile, Blocking, inFront, Time.time - blockStart, parryReady,
            guard, Vigor, Time.timeAsDouble, out float taken, weightRatio, facesBlow);
        // Piel Curtida while swinging (a skill plays as a Swing or a Heavy). No allies in the arena yet: Espalda con Espalda's
        // hook is the distance to the nearest one, infinite until there are allies.
        taken *= Passives.DamageTakenFactor(Attacking, float.PositiveInfinity);
        // Sin Retroceso: a light hit that lands mid-charge leaves the charge going, and hurts more.
        bool heldCharge = result == DefenceResult.Hit && Current == Action.Charge && Passives.HoldsCharge(a.Heavy);
        if (heldCharge) taken *= Passives.SteadfastFactor;
        LastDefence = result;
        LastTaken = taken;
        switch (result)
        {
            case DefenceResult.Parried:
                arena.Fx.Parry(Rig.TipWorld(Loadout.HasShield ? 1 : 0));
                arena.Fx.HitStop(CombatTuning.HitStopParry);
                Note?.Invoke($"¡parry! {a.Id} · contraataque listo");
                counterUntil = Time.time + CombatTuning.CounterWindow;
                if (from && !projectile) from.Parried();
                return result;
            case DefenceResult.Blocked:
                arena.Fx.Block(Rig.TipWorld(Loadout.HasShield ? 1 : 0));
                Rig.Jolt(0.03f);
                Push(-d.normalized * 0.15f);
                Note?.Invoke($"bloqueo: {damage:0} → {taken:0} · vigor {Vigor.Current:0}" + (facesBlow ? "" : $" · guardia mal orientada (venía {DisplayText.Incoming(a.Arc)})"));
                break;
            case DefenceResult.GuardBroken:
                arena.Fx.Block(Rig.TipWorld(Loadout.HasShield ? 1 : 0));
                Stagger(CombatTuning.PlayerStaggerTime);
                Note?.Invoke($"¡guardia rota! {damage:0} → {taken:0}");
                break;
            default:
                if (a.Inflicts is Status s) Afflict(s);
                if (from && from.Spec.OnHit is Status e) Afflict(e);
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
        if (result != DefenceResult.Blocked || taken > 0) Passives.TookHit(Time.timeAsDouble);
        if (CombatRules.Shoves(a) && result != DefenceResult.Blocked && from && !(Current is Action.Airborne or Action.Down)) KnockedBy(from, a, d);
        if (taken > 0) Damage(taken, from);
        return result;
    }

    // An enemy's heavy or knockback blow that was not blocked: the weight contest against the player's body and gear
    // (CombatRules.KnockOnPlayer). Held, a flinch, sent back, or thrown through the air and knocked down.
    void KnockedBy(ArenaEnemy from, EnemyAttack a, Vector3 toAttacker)
    {
        bool casting = (Cast != null && Cast.Landed == 0) || (Current == Action.Charge && Loadout.IsMagic);
        var k = CombatRules.KnockOnPlayer(from.Spec, a, Loadout, StatRules.Poise(Stats));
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
        arena.Fx.Dust(transform.position + Vector3.down * 0.9f, 8);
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

    void Damage(float amount, ArenaEnemy from)
    {
        if (arena.Spectate && arena.ActiveOuting != null) return;
        if (!GodMode) Health = Mathf.Max(0, Health - amount);
        shake = Mathf.Max(shake, Mathf.Clamp(amount / 25f, 0.15f, 0.6f));
        if (from) { Rig.Jolt(0.04f); arena.Fx.Hurt(); }
        arena.Hurt(amount);
        float heal = Passives.SecondWind(Health, MaxHealth, Time.timeAsDouble);
        if (heal > 0)
        {
            Health = Mathf.Min(MaxHealth, Health + heal);
            Vigor.Gain(PassiveTuning.SecondWindVigor);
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
            clamped.y = 0.9f;
            if ((clamped - transform.position).sqrMagnitude > 1e-8f) TeleportFlat(clamped);
        }
    }

    void TeleportFlat(Vector3 p)
    {
        body.enabled = false;
        transform.position = p;
        body.enabled = true;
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
            float speed = CombatRules.DodgeDistance(Loadout) * StatRules.Agility(Stats) / CombatRules.DodgeTime(Loadout) * 1.6f * (1 - t * t) * water; // fast out, easing in
            if (cave) body.Move(dodgeDir * speed * dt);
            else body.SimpleMove(dodgeDir * speed);
            DodgeShift = Quaternion.Inverse(Quaternion.Euler(0, yaw, 0)) * -dodgeDir * (0.05f * Mathf.Sin(t * Mathf.PI)) + Vector3.down * 0.06f * Mathf.Sin(t * Mathf.PI);
        }
        else
        {
            float factor = Blocking ? 0.5f
                : Cast is { Preparing: true } && SkillRules.IsMagic(Cast.Recipe) ? Passives.OpenChannelFactor
                : Current switch
                {
                    Action.Charge => 0.5f * (Loadout.Draws ? Passives.SureStepFactor : 1), Action.Swing => 0.45f, Action.Heavy => 0.25f, Action.Stagger => 0.1f, _ => 1f,
                };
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
            var velocity = dir * Speed * factor * (Sprinting ? RunFactor * momentum : 1) * (Sneaking ? SenseTuning.SneakSpeedFactor : 1f) * Statuses.SpeedFactor * Buffs.SpeedFactor * Passives.SpeedFactor(Health, MaxHealth) * water;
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
        // Nobody walks through an enemy: pushed back out of their bodies. Companions do not block: they step out of
        // the way themselves (ArenaEnemy.Separate), and where they cannot, the player must not be trapped.
        foreach (var e in arena.Enemies)
        {
            if (!e || !e.Alive || e.Ally) continue;
            var d = transform.position - e.transform.position;
            d.y = 0;
            float min = Radius + e.Radius;
            if (d.sqrMagnitude < min * min && d.sqrMagnitude > 1e-6f) body.Move(d.normalized * (min - d.magnitude));
        }
        if (cave)
        {
            // shortcut: the cave is walked flat at y = 0; upgrade when slopes are built.
            var clamped = arena.Clamp(transform.position, Radius, before);
            clamped.y = 0.9f;
            if ((clamped - transform.position).sqrMagnitude > 1e-8f) TeleportFlat(clamped);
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
        cam.localPosition = new Vector3(0, EyeHeight - 0.9f + lift - DownEyeDrop * down - sneakDrop, 0) + DodgeShift * 0.5f;
        float roll = Current == Action.Dodge ? -Vector3.Dot(dodgeDir, Quaternion.Euler(0, yaw, 0) * Vector3.right) * 7 * Mathf.Sin(Progress * Mathf.PI) : DownRoll * down;
        var jitter = shake > 0 ? new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * shake * 2.5f : Vector3.zero;
        cam.localRotation = Quaternion.Euler(pitch - kick + jitter.y - AirPitch * air - DownPitch * down, jitter.x, roll);
    }
}
