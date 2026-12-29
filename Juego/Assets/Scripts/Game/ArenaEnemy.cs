using AdventurersGuild.Core;
using UnityEngine;

// Airborne: thrown by a launch (CombatRules.KnockOf); Down: knocked down, getting up.
public enum EnemyState { Spawning, Engage, Windup, Strike, Recover, Flinch, Stagger, Block, ParryStance, Dodge, Flee, Dead, Airborne, Down }

// One enemy in the arena: its numbers come from its EnemySpec (Core), its looks from an EnemyBody, and this decides what it does.
// Approach, circle while another attacks (two attack tokens for the whole arena), wind up with a clear telegraph, strike, recover.
// How it answers what the player does is decided in Core (EnemyMind: Pericia, memory, reads) and executed here: a raised guard,
// a sidestep or a step back, a parry against heavies, a strike. Goblins punish a heavy that missed; wolves flank and lunge;
// cowards flee and call another; the chief blows his horn at half health.
// Moved by code on the floor plane: no physics, no colliders, kept inside the arena and apart from each other.
public sealed class ArenaEnemy : MonoBehaviour
{
    public const float CorpseTime = 2.5f;
    const float SpawnTime = 0.6f, GlintBefore = 0.25f, WarnBefore = 0.48f, BlockTime = 0.9f, ParryStanceTime = 0.45f, DodgeTime = 0.3f, KnockDecay = 25;
    const float DodgeDistance = 1.7f;   // a sidestep or a step back
    const float MinDashClipTravel = 0.3f; // m: a skill dash shorter than this (already at the foe) plays no dash clip
    const float ChargeParryHold = 1.6f; // a parry readied against a charge waits this long at most for the release
    // The hit flash: a lit pale coat, so the body keeps its shading. A glow past 1 (it was 2.2) bloomed it into a flat white
    // cutout that, a wolf lunging head-on, read as a white figure in T-pose (playtest 2026-12-09).
    const float HitFlashGlow = 0.35f, HitFlashSeconds = 0.07f;
    const float ChargeOvershoot = 1;    // metres the chief's shield charge runs past where the player stood
    // How far the body leans back from a blow, in degrees at the peak (visual only; EnemyBody.Recoil).
    const float RecoilLight = 8, RecoilHeavy = 16, RecoilDeflected = 0.5f, RecoilParried = 14;
    const float RecoilHeld = 6, RecoilPushed = 20, RecoilLaunched = 32; // a shove, by the weight contest's result
    // Out of breath (Tiredness): shown under this share of its vigor, full at zero or spent; it then moves at this share of its pace.
    const float TiredPoseFrom = 0.4f, TiredMoveFactor = 0.6f;
    const float RestRing = 3.5f, VeteranRestRing = 5.5f; // metres past its preferred range it keeps while resting
    const float WindupMargin = 0.2f;                     // metres short of StepReach where a moving wind-up stops
    const float WindupMoveFactor = 0.6f;                 // share of its pace an ordinary enemy keeps while winding up (a duelist keeps all)
    const float LostLookTurnSpeed = 120f;                // degrees per second an enemy scans while on guard at lastSeenPlayerPos
    // Resting is sitting on the floor next to the group (author rule): a companion within this many metres of the resting player sits.
    public const float RestGatherRadius = 3f;
    static readonly Color LostFloatingColor = new Color(1f, 0.9f, 0.55f);

    public EnemySpec Spec { get; private set; }
    public float Health { get; private set; }
    public float MaxHealth { get; private set; }
    public EnemyState State { get; private set; }
    public float StateTime { get; private set; }
    public float StateLength => stateLength;
    // A human gets up like a person, which takes longer than the goblins' scramble.
    float DownSeconds(float getUp) => Spec.Duelist != null ? Mathf.Max(getUp, CombatTuning.HumanDownSeconds) : getUp;
    public EnemyAttack Attack { get; private set; }
    public int Step { get; private set; }
    public bool Passive; // never attacks, guards, parries or dodges (tests, screenshots)
    public bool Alive => State != EnemyState.Dead;
    public bool Downed => State is EnemyState.Airborne or EnemyState.Down; // open, and no other blow moves it
    public float Radius { get; private set; }
    public float Height { get; private set; }
    public Vector3 Center => transform.position + Vector3.up * Height * 0.5f;
    public Vector3 Facing => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
    public float TimeToStrike => State == EnemyState.Windup ? stateLength - StateTime : -1;
    public bool HasToken { get; private set; }
    public string Name { get; set; }
    public bool Ally { get; private set; } // companion on the player's side, set at spawn
    public bool Hunter; // wild wolf patrolling forest/meadow outings and hunting prey
    public bool Dormant { get; private set; }
    public PassiveAttitudeKind DormantAttitude { get; private set; }
    Vector3 passivePatrolTarget;
    bool hasPassivePatrolTarget;
    float passiveTimer;
    bool passiveEatingDown;
    public int ChamberId { get; set; } = -1;
    public Awareness CurrentAwareness => alertness.Awareness;
    public float AlertLevel => alertness.Level;
    public Vector3 HomePosition { get; private set; }
    public bool AlertedByPlayer { get; private set; }
    // Whose the last wound was: the fall, the wall, the bleed or the poison that finishes it counts as theirs.
    bool? woundedByPlayer;
    bool woundedByWeapon; // the player's, not a bare shove of the shield
    public bool FelledByCompanion => woundedByPlayer == false;
    void WoundedBy(bool player, bool weapon)
    {
        woundedByPlayer = player;
        woundedByWeapon = weapon;
    }
    public float CritMultiplier => Spec.Duelist != null ? StatRules.CritMultiplier(Spec.Duelist.Stats, Spec.Duelist.Caster) : StatTuning.CritMultBase;
    // Current enemy target: the other fighter in a duel, the targeted hostile for a companion, or the targeted companion
    // for a hostile (null when targeting the player). Dueling is set only by the V and B duels.
    public ArenaEnemy Foe;
    public bool Dueling;
    bool IgnorePlayer => !Ally && !Dueling && arena.Spectate && arena.ActiveOuting != null;
    bool FoeAlive => Foe ? Foe.Alive : !(Dueling || Ally || IgnorePlayer || lostPlayer || givenUp) && arena.Player && arena.Player.Alive;
    Vector3 FoePosition => Foe ? Foe.transform.position : (Dueling || Ally || IgnorePlayer) ? transform.position + Facing : lostPlayer || givenUp ? lastSeenPlayerPos : arena.Player.transform.position;
    float FoeRadius => Foe ? Foe.Radius : ArenaPlayer.Radius;
    bool NeedsToken => !Ally && (Dueling || Foe == null);
    public EnemyBody Body => body;
    public EnemyMind Mind { get; private set; }
    // Vigor is stamina in code (shown as "resistencia"); SkillVigor is spent by Vigor-resource skills (shown as "vigor").
    public Vigor Vigor { get; private set; }
    public Vigor SkillVigor { get; private set; }
    public Vigor Mana { get; private set; }
    public Ki Ki { get; private set; }
    public VigorMood Mood => Mind.Mood;
    public bool Exhausted => Vigor.Current < Vigor.Max * CombatTuning.ExhaustedShare; // stands less firm against a shove
    // 0..1, how out of breath it looks (EnemyBody poses) and how much it slows down.
    public float Tiredness => Mood == VigorMood.Spent ? 1 : Mathf.Clamp01(1 - Vigor.Current / Vigor.Max / TiredPoseFrom);

    public readonly StatusSet Statuses = new StatusSet();
    public readonly BuffSet Buffs = new BuffSet();
    public readonly Barrier Barrier = new Barrier(); // takes all incoming damage first (ThroughBarrier)
    public int SkillsUsed { get; private set; }
    public float LastDamageTaken { get; private set; }
    public bool Seated { get; private set; } // a companion sitting beside the resting player
    bool risingSlow; // stood up at normal pace while the player still rises: a later double-tap W speeds it up
    float bleedOwed; // DoT damage accumulated, shown in whole points
    float castLifePaid; // life paid on step 0 of a life-cost cast, refunded if interrupted before release
    float reactionReadyAt;
    float defenceShredUntil, defenceShredShare;
    float nextHeavyBonusUntil, nextHeavyBonusShare;
    public readonly BossPhaseState BossPhase = new BossPhaseState();
    public EliteAffix[] Affixes => Spec?.EffectiveAffixes ?? System.Array.Empty<EliteAffix>();
    float regenTimer;

    ArenaBootstrap arena;
    EnemyBody body;
    Poise poise;
    EnemyAttack[] combo;
    int comboIndex = -1;
    double[] comboReadyAt;
    Transform marker, allyRing;
    CombatStar glint;
    public CombatStar Star => glint;
    bool warned; // this blow has shown its star
    MeshRenderer[] renderers;
    Material[] originals;
    Material flashMaterial;
    float stateLength, yaw, cooldownUntil, strafe = 1, strafeSwitchAt, flashUntil, pendingAt, skillCheckAt, retargetAt;
    double stunImmuneUntil = double.NegativeInfinity;
    object provokedBy;
    double provokeUntil = double.NegativeInfinity, bossProvokeImmuneUntil = double.NegativeInfinity;
    bool targetPicked;
    EnemyResponse pending;
    Habit pendingRead;
    bool hitDone, fled, called, riposte, dashDone;
    Vector3 knock, lungeFrom, lungeTo, dodgeVelocity, landing, flightFrom, flightDir;
    Knock flight;
    System.Random rng;
    public System.Random Rng { get => rng; set => rng = value; } // test hook for seeded passive rolls
    PassiveCombat passives;
    SkillUse skillUse;
    public bool IsHostilePrey => Spec != null && Spec.IsPrey && (preyFighting || (Spec.FightsWhenHurt && Health < MaxHealth));
    public bool IsGrazingHeadDown { get; private set; }

    readonly Alertness alertness = new Alertness();
    float homeYaw, scanTime, lastCombatNoiseAt = float.NegativeInfinity, horizontalSpeed;
    Vector3 investigatePos, lastSeenPlayerPos;
    bool returningHome, perceivedPlayerThisFrame, lastStimulusFromPlayer;
    bool lostPlayer, stealthLossNotified;
    // Gave up the chase (PursuitRules): searches its last sight of the player, then walks home and waits there awake.
    bool givenUp;
    float stealthStateHoldUntil;
    const float StealthStateHoldSeconds = 1.2f;
    float lastSawPlayerAt, searchUntil, nextSightCheckAt, holdOnUntil;
    Vector3 lastSightPos;
    float lostSearchYaw, lostScanTime;
    enum HunterMode { Patrol, Chase, Eat, Home }
    bool preyFighting, hasGrazeTarget, hunterRestingAtDen;
    Vector3 grazeTarget, fleeThreatPos;
    float grazeTimer, grazeMoveTime, preyWolfScanTimer;
    HunterMode hunterMode;
    ArenaEnemy hunterTarget;
    Vector3 hunterPatrolTarget, hunterCarcassPos;
    bool hasHunterPatrolTarget;
    float hunterPauseTimer, hunterPatrolMoveTime, hunterSightTimer, hunterChaseTimer, hunterEatTimer;
    ArenaEnemy healTarget;
    bool healTargetIsPlayer;
    Vector3 healGroundPoint;
    readonly double[] healerReadyAt = new double[SkillCatalog.Healer.Length];
    readonly double[] knightReadyAt = new double[SkillCatalog.Knight.Length];
    readonly double[] thiefReadyAt = new double[SkillCatalog.Thief.Length];
    readonly System.Collections.Generic.List<HealerAlly> healerAllyScratch = new System.Collections.Generic.List<HealerAlly>();
    readonly System.Collections.Generic.List<ArenaEnemy> healerRefScratch = new System.Collections.Generic.List<ArenaEnemy>();
    readonly System.Collections.Generic.List<KnightEnemy> knightEnemyScratch = new System.Collections.Generic.List<KnightEnemy>();
    static readonly Color HealMarkerColor = new Color(0.35f, 0.95f, 0.45f);
    bool IsCompanionHealer => Ally && !Dueling && Spec.Duelist is { Skilled: true, Class: AdventurerClass.Healer };
    bool IsCompanionKnight => KnightRules.Applies(Ally, Dueling, Spec.Duelist);
    bool IsCompanionThief => ThiefRules.Applies(Ally, Dueling, Spec.Duelist);
    static bool IsSupportAttack(EnemyAttack a) => a?.Recipe is { } r && (r.Shape == SkillShape.Ally || SkillRules.Heals(r) || SkillRules.Cleanses(r));

    public static ArenaEnemy Spawn(ArenaBootstrap arena, EnemySpec spec, Vector3 at, float yaw, bool ally = false)
    {
        var go = new GameObject(DisplayText.EnemyName(spec));
        go.transform.position = arena ? arena.OnGround(at) : new Vector3(at.x, 0, at.z);
        var e = go.AddComponent<ArenaEnemy>();
        e.arena = arena;
        e.Spec = spec;
        e.Ally = ally;
        e.Name = go.name;
        e.yaw = yaw;
        e.rng = new System.Random(spec.Seed);
        if (spec.PassiveBuild is { } build) e.passives = new PassiveCombat(build);
        e.MaxHealth = e.Health = ally ? spec.MaxHealth : spec.MaxHealthFor(arena != null ? arena.ActiveKingdom : KingdomId.None)
            * DungeonModifierRules.EnemyHealthMultiplier(arena ? arena.OutingPlan?.Modifiers : null);
        if (spec.OpeningBarrier > 0) e.Barrier.Raise(spec.OpeningBarrier, float.PositiveInfinity, e.Name);
        e.poise = new Poise(spec.PoiseMax);
        e.Vigor = new Vigor(spec.MaxVigor);
        e.SkillVigor = new Vigor(CombatTuning.SkillVigorMax) { Regen = CombatTuning.SkillVigorRegen, Delay = CombatTuning.SkillVigorRegenDelay };
        e.Mana = new Vigor(spec.MaxMana) { Regen = spec.ManaRegen };
        e.Ki = new Ki(spec.MaxKi);
        e.comboReadyAt = new double[spec.Combos.Length];
        for (int i = 0; i < e.comboReadyAt.Length; i++) e.comboReadyAt[i] = double.NegativeInfinity;
        e.body = EnemyBody.Create(go.transform, spec);
        e.Radius = e.body.Radius;
        e.Height = e.body.Height;
        // Floor space: none while dead, in the air or pouncing on someone (a slime lands on you).
        CrowdMember.Add(go, e.Radius).Presence = () => e.Alive && e.State != EnemyState.Airborne
            && !(e.State == EnemyState.Strike && e.Attack != null && e.Attack.Id == "hop");
        e.marker = CombatFx.Marker(go.transform);
        e.glint = CombatStar.Create(go.transform);
        if (ally)
        {
            var ring = CombatFx.Marker(go.transform);
            CombatFx.Tint(ring, new Color(0.25f, 0.55f, 1f));
            ring.localPosition = new Vector3(0, 0.02f, 0);
            ring.localScale = Vector3.one * (e.Radius * 1.6f);
            ring.gameObject.SetActive(true);
            e.allyRing = ring;
        }
        e.renderers = e.body.GetComponentsInChildren<MeshRenderer>();
        e.originals = new Material[e.renderers.Length];
        for (int i = 0; i < e.renderers.Length; i++) e.originals[i] = e.renderers[i].sharedMaterial;
        e.flashMaterial = ProceduralMesh.MaterialFor(Color.white, 0, new Color(HitFlashGlow, HitFlashGlow, HitFlashGlow), false);
        e.Mind = new EnemyMind(spec, e.rng);
        e.HomePosition = go.transform.position;
        e.homeYaw = yaw;
        e.lastSeenPlayerPos = arena.Player ? arena.OnGround(arena.Player.transform.position) : e.HomePosition;
        e.ResetPursuit(); // the chase starts now: with no sight of the player it goes where it was called, instead of giving up at once
        e.alertness.OnHurt();
        e.cooldownUntil = Time.time + 0.6f + (float)e.rng.NextDouble() * 1.2f; // staggered first attacks
        e.strafe = e.rng.Next(2) == 0 ? -1 : 1;
        e.Enter(EnemyState.Spawning, SpawnTime);
        e.Pose(0);
        if (spec.Weapon == GoblinWeapon.Focus && spec.Skills is { Length: > 0 })
        {
            string skills = string.Join(", ", System.Array.ConvertAll(spec.Skills, DisplayText.Skill));
            string line = spec.Passives is { Length: > 0 }
                ? $"{e.Name}: {skills} · pasivas: {string.Join(", ", System.Array.ConvertAll(spec.Passives, DisplayText.Of))}"
                : $"{e.Name}: {skills}";
            arena.Note(line);
        }
        return e;
    }

    void Enter(EnemyState s, float length)
    {
        if ((State is EnemyState.Windup or EnemyState.Strike) && !(s is EnemyState.Strike or EnemyState.Recover)) HideTelegraph();
        if (State == EnemyState.Airborne && s != EnemyState.Airborne) body.transform.localPosition = Vector3.zero; // back on the floor
        State = s;
        StateTime = 0;
        stateLength = length;
    }

    void Update()
    {
        if (!arena) return;
        float dt = Time.deltaTime;
        StateTime += dt;
        if (flashUntil > 0 && Time.time >= flashUntil) Flash(false);
        if (State == EnemyState.Dead)
        {
            Pose(dt);
            if (!Ally && !(Spec != null && Spec.LeavesCarcass && arena.InForestOuting) && StateTime > CorpseTime) Destroy(gameObject);
            return;
        }

        var player = arena.Player;
        var pos = transform.position;
        var prevPos = pos;
        if (Dormant) UpdateSenses(player, dt);
        else if (!Ally && !Dueling)
        {
            if (player && player.Alive && !IgnorePlayer)
            {
                if (!player.HiddenFrom(FlatDistance(pos, player.transform.position)))
                {
                    lastSeenPlayerPos = arena.OnGround(player.transform.position);
                    if (!player.Hidden) stealthLossNotified = false;
                }
            }
            else
            {
                lostPlayer = false;
                stealthLossNotified = false;
            }
        }
        UpdateTarget();
        var toPlayer = FoePosition - pos;
        toPlayer.y = 0;
        float distance = toPlayer.magnitude;
        if (Spec.Species == Species.Wolf) Mind.SetPackmates(Packmates());
        if (Ally) TickRestSit(player, dt);
        double now = Time.timeAsDouble;
        float restPool = RestRules.PoolFactor(Seated);
        bool engaged = !Dormant && State is EnemyState.Engage or EnemyState.Windup or EnemyState.Strike or EnemyState.Recover or EnemyState.Dodge or EnemyState.Flee;
        bool inCombat = engaged && (!Ally || FoeAlive || State != EnemyState.Engage);
        Vigor.Tick(dt, now, State == EnemyState.Block, restPool);
        SkillVigor.Tick(dt, now, false, (inCombat ? 1f : CombatTuning.SkillVigorIdleFactor) * restPool);
        if (Spec.Duelist is { Skilled: true, Caster: true })
            Mana.Regen = StatRules.ManaRegen(Spec.Duelist.Stats, inCombat);
        Mana.Tick(dt, now, false, restPool);
        Ki.Tick(dt, now);
        Buffs.Tick(dt);
        Barrier.Tick(dt);
        if (Alive && Health < MaxHealth && EliteAffixRules.Has(Affixes, EliteAffix.Regenerating))
        {
            regenTimer += dt;
            if (regenTimer >= 1f)
            {
                regenTimer -= 1f;
                Health = Mathf.Min(MaxHealth, Health + MaxHealth * EliteAffixTuning.RegenHealthSharePerSecond * Statuses.HealReceivedFactor);
            }
        }
        // Bleed hurts while moving or attacking; Burn and Poison tick every frame.
        bleedOwed += Statuses.Tick(dt, engaged);
        if (bleedOwed >= 1 || (bleedOwed > 0 && !Statuses.Any))
        {
            float owed = bleedOwed;
            bleedOwed = 0;
            string dotLabel = Statuses.Has(Status.Poison) && !Statuses.Has(Status.Bleed) ? Loc.T("veneno", "poison")
                : Statuses.Has(Status.Burn) && !Statuses.Has(Status.Bleed) ? Loc.T("quemadura", "burn")
                : Loc.T("sangrado", "bleed");
            Hurt(owed, dotLabel);
            if (!Alive) return;
        }
        Mind.Pace(Vigor.Current, Vigor.Max, Spec.OpenerVigor, Buffs.Has(Buff.Might));
        if (Statuses.Stunned && State == EnemyState.Windup)
        {
            RefundCast();
            Interrupt();
            Enter(EnemyState.Flinch, CombatTuning.FlinchTime);
        }
        if (RunTarget.HasValue) pending = EnemyResponse.None;
        if (!Dormant && pending != EnemyResponse.None && Time.time >= pendingAt)
        {
            var r = pending;
            pending = EnemyResponse.None;
            if (State == EnemyState.Engage && !Passive && Mood != VigorMood.Spent && FoeAlive) Respond(r, player, toPlayer, distance);
        }
        // Kept at range (the chief): a shield charge. Core times it; the clock runs whatever it is doing.
        if (!Dormant && !RunTarget.HasValue && Mind.WantsCharge(Time.timeAsDouble, distance, State == EnemyState.Engage && !Passive && FoeAlive && Mood == VigorMood.Fight && Afford(EnemyCatalog.ShieldCharge)) && HasClearLineToFoe())
            StartCharge();

        switch (State)
        {
            case EnemyState.Spawning:
                transform.localScale = Vector3.one * Mathf.SmoothStep(0.2f, 1, StateTime / SpawnTime);
                if (StateTime >= stateLength) { transform.localScale = Vector3.one; Enter(EnemyState.Engage, 0); }
                break;
            case EnemyState.Engage:
                if (RunTarget.HasValue)
                {
                    ReleaseToken();
                    RunToTarget(dt);
                }
                else if (Dormant)
                {
                    ReleaseToken();
                    UpdateDormantBehaviour(dt);
                }
                else if (Spec.IsPrey && !IsHostilePrey)
                {
                    ReleaseToken();
                    StartPreyFlee(PreyThreatPos(player, fleeThreatPos));
                }
                else
                {
                    Engage(player, toPlayer, distance, dt);
                }
                break;
            case EnemyState.Windup: Windup(player, toPlayer, dt); break;
            case EnemyState.Strike: Strike(player, toPlayer, distance, dt); break;
            case EnemyState.Recover:
                if (StateTime >= stateLength) NextStep();
                break;
            case EnemyState.Block:
            case EnemyState.ParryStance:
                Turn(toPlayer, 400, dt);
                if (StateTime >= stateLength)
                {
                    bool countered = riposte && StartAttack(0.5f, true, damageOnly: true);
                    riposte = false;
                    if (!countered) Enter(EnemyState.Engage, 0);
                }
                break;
            case EnemyState.Dodge:
                transform.position += dodgeVelocity * dt;
                if (StateTime >= stateLength) Enter(EnemyState.Engage, 0);
                break;
            case EnemyState.Flee:
            {
                if (Spec.IsPrey && !IsHostilePrey)
                {
                    var threatPos = PreyThreatPos(player, fleeThreatPos);
                    if (StateTime >= stateLength || FlatDistance(pos, threatPos) >= WildlifeGameTuning.WildSafeDistance)
                    {
                        int cid = arena.Cave != null ? arena.Cave.ChamberAt(arena.Cave.WorldToCell(pos.x, pos.z).X, arena.Cave.WorldToCell(pos.x, pos.z).Z) : ChamberId;
                        Enter(EnemyState.Engage, 0f);
                        SetDormant(cid);
                        break;
                    }
                    var fleeDir = ComputePreyFleeDir(pos, threatPos);
                    Move(fleeDir, Spec.MoveSpeed * Buffs.SpeedFactor * Statuses.SpeedFactor * arena.WaterFactorAt(pos), dt);
                    Turn(fleeDir, WildlifeGameTuning.WildFleeTurnSpeed, dt);
                    break;
                }
                var away = -toPlayer.normalized;
                if (!arena.Inside(pos + away * 2, Radius))
                {
                    var sideDir = Quaternion.Euler(0, 90 * strafe, 0) * away;
                    away = arena.Inside(pos + sideDir * 2, Radius) ? sideDir : -sideDir;
                }
                Move(away, Spec.MoveSpeed * Buffs.SpeedFactor * Statuses.SpeedFactor * 1.2f * arena.WaterFactorAt(pos), dt);
                Turn(away, 500, dt);
                if (StateTime >= stateLength) Enter(EnemyState.Engage, 0);
                break;
            }
            case EnemyState.Airborne: Fly(); break;
            default: // Flinch, Stagger, Down
                if (StateTime >= stateLength) Enter(EnemyState.Engage, 0);
                break;
        }

        // Shoved back by a blow; kept apart from the others and from the player; inside the walls, on the floor.
        transform.position += knock * dt;
        knock = Vector3.MoveTowards(knock, Vector3.zero, dt * KnockDecay);
        Separate(player);
        var p = transform.position;
        p = arena.Clamp(p, Radius, prevPos);
        p = CrowdMember.Slide(prevPos, p, Radius); // furniture and props
        p.y = arena.GroundY(p);
        transform.position = p;
        var moved = p - prevPos;
        moved.y = 0;
        horizontalSpeed = dt > 0f ? moved.magnitude / dt : 0f;
        Pose(dt);
    }

    // Runs after CrowdSystem (-500) so horizontal crowd separation keeps every unit on the terrain slope.
    void LateUpdate()
    {
        if (!arena || arena.Cave == null || !arena.Cave.Relief) return;
        var p = transform.position;
        float gy = arena.GroundY(p);
        if (Mathf.Abs(p.y - gy) > 1e-5f)
            transform.position = new Vector3(p.x, gy, p.z);
    }

    // Stands a seated companion when the player rises (at the player's pace) or at once, fast, when combat comes;
    // a seated companion heals at the player's resting rate.
    void TickRestSit(ArenaPlayer player, float dt)
    {
        bool combat = FoeAlive || State != EnemyState.Engage;
        if (Seated && (!player || !player.Resting || combat))
            Rise(!player || player.Resting || combat || player.LastStandUpFast);
        else if (risingSlow && (!player || !player.StandingUp || player.LastStandUpFast))
        {
            if (player && player.StandingUp) body.Stand(true);
            risingSlow = false;
        }
        if (Seated) Heal(RestRules.HealthRegenPerSecond(MaxHealth, false, true) * dt);
    }

    void Rise(bool fast)
    {
        Seated = false;
        risingSlow = !fast;
        body.Stand(fast);
    }

    // The follow step for an idle companion: true when it sat (or stays seated) beside the resting player.
    bool SitBesideResting(ArenaPlayer player, float followDist)
    {
        if (Seated) return true;
        if (!player.Resting || followDist > RestGatherRadius) return false;
        Seated = true;
        risingSlow = false;
        body.Sit();
        return true;
    }

    // In a fight, not on a stroll with nobody to fight: what decides a class's fighting stance.
    public bool Fighting => !Dormant && !RunTarget.HasValue && (!Ally || FoeAlive || State != EnemyState.Engage);

    void Pose(float dt) => body.Pose(this, State, StateTime / Mathf.Max(stateLength, 1e-4f), dt, transform.position + Facing * 4);

    // Resets a living companion between waves or Clear(): full pools, no statuses/buffs, placed beside the player.
    public void Restore(Vector3 at, float facing)
    {
        Interrupt();
        ReleaseToken();
        if (Seated || risingSlow) { Seated = risingSlow = false; body.Stand(true); } // fell while sitting
        Health = MaxHealth;
        Vigor.Refill();
        SkillVigor.Refill();
        Mana.Refill();
        Ki.Reset();
        Statuses.Clear();
        Buffs.Clear();
        Barrier.Clear();
        bleedOwed = 0;
        castLifePaid = 0f;
        LastDamageTaken = 0f;
        knock = Vector3.zero;
        pending = EnemyResponse.None;
        fled = called = riposte = dashDone = hitDone = false;
        Foe = null;
        targetPicked = false;
        retargetAt = 0;
        lostPlayer = false;
        stealthLossNotified = false;
        lostScanTime = 0f;
        ResetPursuit();
        stunImmuneUntil = double.NegativeInfinity;
        provokedBy = null;
        provokeUntil = double.NegativeInfinity;
        bossProvokeImmuneUntil = double.NegativeInfinity;
        if (comboReadyAt != null)
            for (int i = 0; i < comboReadyAt.Length; i++) comboReadyAt[i] = double.NegativeInfinity;
        Mind = new EnemyMind(Spec, rng);
        body.transform.localPosition = Vector3.zero;
        body.Glow(null);
        transform.localScale = Vector3.one;
        transform.position = arena.OnGround(at);
        yaw = facing;
        cooldownUntil = Time.time + 0.6f + (float)rng.NextDouble() * 1.2f;
        if (allyRing) allyRing.gameObject.SetActive(true);
        Enter(EnemyState.Engage, 0);
        Pose(0);
    }

    // Moves a living companion to a new room's start without restoring health, vigor, mana or cooldowns.
    public void PlaceAt(Vector3 at, float facing)
    {
        Interrupt();
        ReleaseToken();
        knock = Vector3.zero;
        pending = EnemyResponse.None;
        Foe = null;
        targetPicked = false;
        retargetAt = 0;
        lostPlayer = false;
        stealthLossNotified = false;
        lostScanTime = 0f;
        ResetPursuit();
        stunImmuneUntil = double.NegativeInfinity;
        provokedBy = null;
        provokeUntil = double.NegativeInfinity;
        bossProvokeImmuneUntil = double.NegativeInfinity;
        body.transform.localPosition = Vector3.zero;
        body.Glow(null);
        transform.localScale = Vector3.one;
        transform.position = arena.OnGround(at);
        yaw = facing;
        if (Dormant)
        {
            HomePosition = transform.position;
            homeYaw = facing;
            scanTime = 0f;
            returningHome = false;
        }
        if (allyRing) allyRing.gameObject.SetActive(true);
        Enter(EnemyState.Engage, 0);
        Pose(0);
    }

    // Rests a living companion at a Safe room's campfire: full health, stamina, vigor and mana.
    public void RestHeal()
    {
        Health = MaxHealth;
        Vigor.Refill();
        SkillVigor.Refill();
        Mana.Refill();
        Ki.Reset();
        Statuses.Clear();
    }

    // Moves an unconscious companion being dragged; it stays down.
    public void DragTo(Vector3 at) => transform.position = arena ? arena.OnGround(at) : new Vector3(at.x, 0, at.z);

    // Revives a fallen companion at a campfire with a share of its max health.
    public void Revive(float healthShare, Vector3 at, float facing)
    {
        gameObject.SetActive(true);
        Restore(at, facing);
        Health = MaxHealth * Mathf.Clamp01(healthShare);
    }

    // Restores up to amount health on a living ally companion or duelist (obeying Curse/Poison healing cuts), capped at MaxHealth; returns health actually restored.
    public float Heal(float amount)
    {
        if (!Alive || (!Ally && !Dueling) || amount <= 0f) return 0f;
        float before = Health;
        Health = SkillRules.Heal(Health, MaxHealth, amount, Statuses);
        return Health - before;
    }

    // Raises a barrier over this living unit (Barrera Protectora on a companion, a caster's own); false if a stronger one stands.
    public bool Shield(float points, float seconds, string owner = null) => Alive && Barrier.Raise(points, seconds, owner);

    // A barrier takes any damage first (Core/Barrier); returns what reaches health.
    float ThroughBarrier(float damage)
    {
        if (!Barrier.Active || damage <= 0) return damage;
        float through = Barrier.Absorb(damage, out bool broke);
        arena.Floating(this, broke ? Loc.T("¡barrera rota!", "barrier broken!") : Loc.T($"barrera −{damage - through:0.#}", $"barrier −{damage - through:0.#}"), CombatFx.PureTint);
        return through;
    }

    // Removes the longest-remaining negative status from a living companion; returns which was removed, or null.
    public Status? Cleanse()
    {
        if (!Alive || !Ally) return null;
        return Statuses.Cleanse();
    }

    // Grants Blessing to a living companion, halving incoming status durations.
    public void Bless(float seconds = SkillTuning.BuffTime)
    {
        if (!Alive || !Ally || seconds <= 0f) return;
        Buffs.Apply(Buff.Bless, seconds);
    }

    // Applies a negative status to this unit, shortened by any active Blessing.
    public void Afflict(Status s, float durationFactor = 1f) => Statuses.Apply(s, durationFactor, Buffs);

    // Kills this enemy through its normal death path (for test hooks).
    public void KillForTest()
    {
        if (!Alive) return;
        if (State is EnemyState.Spawning or EnemyState.Dodge) Enter(EnemyState.Engage, 0);
        TakeBlow(new Blow(MaxHealth * 100f + 9999f, DamageKind.Blunt, Element.None, 0, 10f, false, 0),
            transform.position - Facing, false);
        if (Alive) Die();
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // Errand scripting: while set, the enemy breaks off the fight and runs here (a camp's horn runner, a wounded beast);
    // it clears on arrival. Blows still stagger it on the way.
    public Vector3? RunTarget { get; private set; }

    public void RunTo(Vector3 at)
    {
        if (!Alive) return;
        Interrupt();
        ReleaseToken();
        if (State is EnemyState.Windup or EnemyState.Strike or EnemyState.Recover or EnemyState.Block or EnemyState.ParryStance) Enter(EnemyState.Engage, 0);
        RunTarget = at;
    }

    public void StopRun() => RunTarget = null;

    // A siege's invader with no defender near looks where it goes: the gate, the breach, a house.
    public Vector3? SiegeHeading;
    public bool OnItsFeet => State is not (EnemyState.Spawning or EnemyState.Flinch or EnemyState.Stagger or EnemyState.Airborne or EnemyState.Down or EnemyState.Dead) && !Statuses.Stunned;

    void RunToTarget(float dt)
    {
        var target = RunTarget.Value;
        var to = target - transform.position;
        to.y = 0;
        float dist = to.magnitude;
        if (dist <= ErrandSiteTuning.RunArriveRadius) { RunTarget = null; return; }
        // Always the cell path (straight only in the goal cell): a thin clear line let the body snag on a trunk's corner for good.
        var dir = FlowOrDirectPointDir(to, dist, target, false);
        Turn(dir, 500, dt);
        Move(dir, MoveSpeed * ErrandSiteTuning.RunSpeedFactor, dt);
    }

    public void SetHealthForTest(float health) => Health = Mathf.Clamp(health, 1f, MaxHealth);

    // An errand beast licking its wounds at a lair (Heal is for companions and duelists only).
    public void Regenerate(float amount)
    {
        if (Alive && amount > 0f) Health = Mathf.Min(MaxHealth, Health + amount * Statuses.HealReceivedFactor);
    }

    public void SetDormant(int chamberId)
    {
        Dormant = true;
        ChamberId = chamberId;
        HomePosition = transform.position;
        homeYaw = yaw;
        scanTime = 0f;
        returningHome = false;
        AlertedByPlayer = false;
        lastStimulusFromPlayer = false;
        perceivedPlayerThisFrame = false;
        hasGrazeTarget = false;
        grazeMoveTime = 0f;
        bool isPrey = Spec != null && Spec.IsPrey;
        IsGrazingHeadDown = isPrey;
        grazeTimer = isPrey ? 0.5f + (float)rng.NextDouble() * (WildlifeGameTuning.WildGrazePauseMax - 0.5f) : 0f;
        preyWolfScanTimer = 0f;
        ResetHunterState();
        hasPassivePatrolTarget = false;
        passiveTimer = 0f;
        if (!isPrey && !Hunter && Spec != null)
        {
            DormantAttitude = PassiveAttitudeRules.Pick(Spec.Species, Spec.Bandit, Spec.Species == Species.HobgoblinChief, FindNearbyDormantMate() != null, rng);
            passiveEatingDown = DormantAttitude == PassiveAttitudeKind.Eat;
            if (DormantAttitude == PassiveAttitudeKind.Eat || DormantAttitude == PassiveAttitudeKind.Sleep)
                IsGrazingHeadDown = true;
            passiveTimer = DormantAttitude == PassiveAttitudeKind.Eat
                ? PassiveAttitudeTuning.EatHeadDownMin + (float)rng.NextDouble() * (PassiveAttitudeTuning.EatHeadDownMax - PassiveAttitudeTuning.EatHeadDownMin)
                : PassiveAttitudeTuning.PatrolPauseMin + (float)rng.NextDouble() * (PassiveAttitudeTuning.PatrolPauseMax - PassiveAttitudeTuning.PatrolPauseMin);
        }
        else
        {
            DormantAttitude = PassiveAttitudeKind.Idle;
            passiveEatingDown = false;
        }
        alertness.Reset();
    }

    public void Wake(bool propagate = true, Vector3? intruderPos = null)
    {
        if (!Dormant) return;
        Dormant = false;
        returningHome = false;
        lostPlayer = false;
        stealthLossNotified = false;
        lostScanTime = 0f;
        ResetPursuit();
        IsGrazingHeadDown = false;
        hasGrazeTarget = false;
        hasPassivePatrolTarget = false;
        DormantAttitude = PassiveAttitudeKind.Idle;
        ResetHunterState();
        Vector3 at = intruderPos ?? (arena.Player ? arena.Player.transform.position : transform.position + Facing);
        lastSeenPlayerPos = lastSightPos = arena.OnGround(at);
        alertness.OnHurt();
        cooldownUntil = Time.time + 0.3f + (float)rng.NextDouble() * 0.6f;
        if (Spec.IsPrey)
        {
            if (!IsHostilePrey)
                StartPreyFlee(intruderPos ?? (arena.Player ? arena.Player.transform.position : transform.position - Facing));
            return;
        }
        if (propagate)
            arena.CallOthers(this, at);
    }

    public void ReceiveAlarm(Vector3 intruderPos, bool immediateAlert, bool fromPlayer = false)
    {
        if (!Alive || Ally || !Dormant || (Spec.IsPrey && !preyFighting)) return;
        if (immediateAlert)
        {
            AlertedByPlayer = AlertedByPlayer || fromPlayer;
            Wake(propagate: false, intruderPos: intruderPos);
            return;
        }
        alertness.HearAlarm(intruderPos.x, intruderPos.z, immediateAlert: false);
        investigatePos = intruderPos;
        returningHome = false;
    }

    public MoveNoise AllyNoise
    {
        get
        {
            if (!Alive) return MoveNoise.Still;
            if (State is EnemyState.Windup or EnemyState.Strike || Time.time - lastCombatNoiseAt <= SenseTuning.FightingNoiseWindow)
                return MoveNoise.Fighting;
            if (State == EnemyState.Dodge) return MoveNoise.Running;
            if (horizontalSpeed <= 0.05f) return MoveNoise.Still;
            if (arena.Player && arena.Player.Sneaking) return MoveNoise.Sneaking;
            return MoveNoise.Walking;
        }
    }

    public Awareness PerceptionOfPlayer
    {
        get
        {
            if (!Alive || Ally || Dueling || IgnorePlayer || (Spec.IsPrey && !IsHostilePrey)) return Awareness.Calm;
            if (Dormant)
            {
                if (CurrentAwareness == Awareness.Suspicious && (perceivedPlayerThisFrame || lastStimulusFromPlayer))
                    return Awareness.Suspicious;
                return Awareness.Calm;
            }
            if (lostPlayer || givenUp) return Awareness.Suspicious;
            if (arena.Player && arena.Player.HiddenFrom(FlatDistance(transform.position, arena.Player.transform.position)))
                return Awareness.Calm;
            if (!AlertedByPlayer)
                return Foe == null && arena.Player && arena.Player.Alive && HasClearSightToFoe() ? Awareness.Alert : Awareness.Calm;
            if (arena.Cave == null || Foe == null) return Awareness.Alert;
            return arena.Player && arena.Player.Alive && arena.HasClearSight(transform.position, arena.Player.transform.position)
                ? Awareness.Alert
                : Awareness.Calm;
        }
    }

    void UpdateSenses(ArenaPlayer player, float dt)
    {
        if (arena.Cave == null)
        {
            if (ShouldWake(player)) Wake();
            return;
        }

        var profile = SenseCatalog.Of(Spec.Species);
        float sightRange = SenseRules.EffectiveSightRange(profile, Mind.Pericia) * DungeonModifierRules.EnemySightMultiplier(arena.OutingPlan?.Modifiers);
        float hearingScale = SenseRules.EffectiveHearing(profile, Mind.Pericia);
        float bestSight = 0f, bestSound = 0f, bestRate = 0f;
        Vector3 bestPos = investigatePos;
        bool bestIsPlayer = false;
        float playerRate = 0f;

        void Sample(Vector3 targetPos, bool targetSneaking, MoveNoise targetNoise, bool isPlayer, bool targetTorchLit)
        {
            var toTarget = targetPos - transform.position;
            toTarget.y = 0;
            float dist = toTarget.magnitude;
            float baseNoise = targetNoise == MoveNoise.Still ? 0f : NoiseRules.Radius(targetNoise);
            float maxSound = baseNoise * hearingScale;
            if (dist > sightRange && dist >= maxSound) return;

            float sight = 0f;
            if (sightRange > 0f && dist <= sightRange)
            {
                float angle = dist > 1e-4f ? Vector3.Angle(Facing, toTarget) : 0f;
                if (angle <= profile.SightHalfAngle && arena.CanSpot(transform.position, targetPos))
                {
                    float light = arena.SightLightFactorAt(targetPos, targetTorchLit);
                    sight = SenseRules.SightStimulus(profile, Mind.Pericia, dist, angle, true, targetSneaking, light);
                }
            }

            float sound = 0f;
            if (maxSound > 0f && dist < maxSound)
            {
                bool clearLine = arena.HasClearSight(transform.position, targetPos);
                sound = SenseRules.SoundStimulus(profile, Mind.Pericia, baseNoise, dist, clearLine);
            }
            if (CurrentAwareness == Awareness.Calm && DormantAttitude != PassiveAttitudeKind.Idle)
            {
                sight *= PassiveAttitudeRules.SightFactor(DormantAttitude);
                sound *= PassiveAttitudeRules.HearingFactor(DormantAttitude);
            }
            float rate = sight * SenseTuning.SightGain + sound * SenseTuning.SoundGain;
            if (isPlayer) playerRate = rate;
            if (rate > bestRate)
            {
                bestRate = rate;
                bestSight = sight;
                bestSound = sound;
                bestPos = targetPos;
                bestIsPlayer = isPlayer;
            }
        }

        if (player && player.Alive && !IgnorePlayer && !player.HiddenFrom(FlatDistance(transform.position, player.transform.position)))
            Sample(player.transform.position, player.Sneaking, player.Noise, isPlayer: true, targetTorchLit: arena.PlayerTorchLit);

        for (int i = 0; i < arena.Enemies.Count; i++)
        {
            var e = arena.Enemies[i];
            if (!e || !e.Alive || !e.Ally) continue;
            bool allySneaking = player && player.Sneaking;
            Sample(e.transform.position, allySneaking, e.AllyNoise, isPlayer: false, targetTorchLit: arena.CompanionTorchLit(e));
        }

        perceivedPlayerThisFrame = playerRate > 0f;
        var prev = alertness.Awareness;
        var now = alertness.Tick(dt, bestSight, bestSound);
        if (bestRate > 0f)
        {
            investigatePos = bestPos;
            lastStimulusFromPlayer = bestIsPlayer;
            returningHome = false;
        }

        if (now == Awareness.Alert)
        {
            AlertedByPlayer = lastStimulusFromPlayer || perceivedPlayerThisFrame;
            Wake(propagate: true, intruderPos: bestRate > 0f ? bestPos : investigatePos);
            return;
        }
        if (now == Awareness.Suspicious)
        {
            returningHome = false;
            return;
        }
        lastStimulusFromPlayer = false;
        if (!Spec.IsPrey && (prev == Awareness.Suspicious || (!Hunter && FlatDistance(transform.position, HomePosition) > CaveTuningGame.HomeArrivalRadius)))
            returningHome = true;
    }

    void UpdateDormantBehaviour(float dt)
    {
        if (Spec.IsPrey)
        {
            if (CurrentAwareness == Awareness.Suspicious)
            {
                IsGrazingHeadDown = false;
                hasGrazeTarget = false;
                var look = investigatePos - transform.position;
                look.y = 0f;
                Turn(look, CaveTuningGame.DormantInvestigateTurnSpeed, dt);
            }
            else
            {
                UpdatePreyGraze(dt);
            }
            return;
        }
        if (CurrentAwareness == Awareness.Suspicious)
        {
            if (Hunter)
            {
                IsGrazingHeadDown = false;
                ResetHunterState();
            }
            var toTarget = investigatePos - transform.position;
            toTarget.y = 0;
            float dist = toTarget.magnitude;
            bool clearLine = arena.HasClearLine(transform.position, investigatePos);
            var moveDir = FlowOrDirectPointDir(toTarget, dist, investigatePos, clearLine);
            Turn(clearLine && dist > 0.05f ? toTarget : moveDir, CaveTuningGame.DormantInvestigateTurnSpeed, dt);
            if (dist > CaveTuningGame.InvestigateStopRadius) Move(moveDir, MoveSpeed * SenseTuning.SuspiciousSpeed, dt);
            return;
        }

        if (returningHome)
        {
            var toHome = HomePosition - transform.position;
            toHome.y = 0;
            float dist = toHome.magnitude;
            if (dist <= CaveTuningGame.HomeArrivalRadius)
            {
                transform.position = arena.OnGround(HomePosition);
                returningHome = false;
            }
            else
            {
                if (Hunter)
                {
                    IsGrazingHeadDown = false;
                    ResetHunterState();
                }
                bool clearLine = arena.HasClearLine(transform.position, HomePosition);
                var moveDir = FlowOrDirectPointDir(toHome, dist, HomePosition, clearLine);
                Turn(moveDir, CaveTuningGame.DormantInvestigateTurnSpeed, dt);
                Move(moveDir, MoveSpeed * SenseTuning.SuspiciousSpeed, dt);
                return;
            }
        }

        if (Hunter)
        {
            UpdateHunter(dt);
            return;
        }

        if (UpdatePassiveAttitude(dt)) return;

        var profile = SenseCatalog.Of(Spec.Species);
        if (profile.ScanArc > 0f && profile.ScanPeriod > 0f)
        {
            scanTime += dt;
            float wantYaw = homeYaw + SenseRules.ScanOffset(profile, scanTime);
            yaw = Mathf.MoveTowardsAngle(yaw, wantYaw, 120f * dt);
        }
        else
        {
            yaw = Mathf.MoveTowardsAngle(yaw, homeYaw, 120f * dt);
        }
    }

    ArenaEnemy FindNearbyDormantMate()
    {
        if (arena == null || Spec == null) return null;
        float maxSq = PassiveAttitudeTuning.ChatterMaxRange * PassiveAttitudeTuning.ChatterMaxRange;
        ArenaEnemy best = null;
        float bestSq = maxSq;
        foreach (var other in arena.Enemies)
        {
            if (other == null || other == this || !other.Alive || other.Ally || !other.Dormant) continue;
            if (other.Spec == null || other.Spec.Species != Spec.Species || other.Spec.Bandit != Spec.Bandit) continue;
            var d = other.transform.position - transform.position;
            d.y = 0f;
            float sq = d.sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; best = other; }
        }
        return best;
    }

    bool UpdatePassiveAttitude(float dt)
    {
        switch (DormantAttitude)
        {
            case PassiveAttitudeKind.Sleep:
                IsGrazingHeadDown = true;
                return true;

            case PassiveAttitudeKind.Eat:
                passiveTimer -= dt;
                if (passiveTimer <= 0f)
                {
                    passiveEatingDown = !passiveEatingDown;
                    IsGrazingHeadDown = passiveEatingDown;
                    passiveTimer = passiveEatingDown
                        ? PassiveAttitudeTuning.EatHeadDownMin + (float)rng.NextDouble() * (PassiveAttitudeTuning.EatHeadDownMax - PassiveAttitudeTuning.EatHeadDownMin)
                        : PassiveAttitudeTuning.EatLookUpMin + (float)rng.NextDouble() * (PassiveAttitudeTuning.EatLookUpMax - PassiveAttitudeTuning.EatLookUpMin);
                }
                if (!passiveEatingDown)
                {
                    scanTime += dt;
                    var p = SenseCatalog.Of(Spec.Species);
                    if (p.ScanArc > 0f && p.ScanPeriod > 0f)
                        yaw = Mathf.MoveTowardsAngle(yaw, homeYaw + SenseRules.ScanOffset(p, scanTime), 90f * dt);
                }
                return true;

            case PassiveAttitudeKind.Chatter:
                IsGrazingHeadDown = false;
                var mate = FindNearbyDormantMate();
                if (mate != null)
                {
                    var toMate = mate.transform.position - transform.position;
                    toMate.y = 0f;
                    if (toMate.sqrMagnitude > 0.01f) Turn(toMate, 120f, dt);
                    return true;
                }
                return false;

            case PassiveAttitudeKind.Patrol:
                IsGrazingHeadDown = false;
                if (!hasPassivePatrolTarget)
                {
                    passiveTimer -= dt;
                    if (passiveTimer <= 0f)
                    {
                        float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                        float rad = PassiveAttitudeTuning.PatrolRadiusMin + (float)rng.NextDouble() * (PassiveAttitudeTuning.PatrolRadiusMax - PassiveAttitudeTuning.PatrolRadiusMin);
                        var candidate = arena.OnGround(HomePosition + new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad));
                        if (arena.HasClearLine(transform.position, candidate))
                        {
                            passivePatrolTarget = candidate;
                            hasPassivePatrolTarget = true;
                        }
                        else
                        {
                            passiveTimer = 1.0f;
                        }
                    }
                    else
                    {
                        scanTime += dt;
                        var p = SenseCatalog.Of(Spec.Species);
                        if (p.ScanArc > 0f && p.ScanPeriod > 0f)
                            yaw = Mathf.MoveTowardsAngle(yaw, homeYaw + SenseRules.ScanOffset(p, scanTime), 90f * dt);
                    }
                }
                else
                {
                    var toPt = passivePatrolTarget - transform.position;
                    toPt.y = 0f;
                    float dist = toPt.magnitude;
                    if (dist <= PassiveAttitudeTuning.PatrolArrivalRadius)
                    {
                        hasPassivePatrolTarget = false;
                        passiveTimer = PassiveAttitudeTuning.PatrolPauseMin + (float)rng.NextDouble() * (PassiveAttitudeTuning.PatrolPauseMax - PassiveAttitudeTuning.PatrolPauseMin);
                    }
                    else
                    {
                        var dir = toPt / dist;
                        Turn(dir, 140f, dt);
                        Move(dir, MoveSpeed * PassiveAttitudeTuning.PatrolSpeedFactor, dt);
                    }
                }
                return true;

            default:
                return false;
        }
    }

    public void ForceHunterChaseForTest(ArenaEnemy prey)
    {
        Hunter = true;
        if (!Dormant) SetDormant(-1);
        ResetHunterState();
        hunterMode = HunterMode.Chase;
        hunterTarget = prey;
        IsGrazingHeadDown = false;
    }

    public bool IsHunterEatingForTest => Hunter && Dormant && hunterMode == HunterMode.Eat;

    public void ForceHunterEatDoneForTest()
    {
        if (Hunter && hunterMode == HunterMode.Eat)
            hunterEatTimer = 0f;
    }

    void ResetHunterState()
    {
        hunterMode = HunterMode.Patrol;
        hunterRestingAtDen = false;
        hunterTarget = null;
        hasHunterPatrolTarget = false;
        hunterPauseTimer = 0f;
        hunterPatrolMoveTime = 0f;
        hunterSightTimer = 0f;
        hunterChaseTimer = 0f;
        hunterEatTimer = 0f;
    }

    void GiveUpHunterChase()
    {
        hunterMode = HunterMode.Patrol;
        hunterTarget = null;
        hasHunterPatrolTarget = false;
        hunterPauseTimer = 0f;
        IsGrazingHeadDown = false;
    }

    void UpdateHunter(float dt)
    {
        var pos = transform.position;
        switch (hunterMode)
        {
            case HunterMode.Patrol:
            {
                IsGrazingHeadDown = false;
                hunterSightTimer -= dt;
                if (hunterSightTimer <= 0f)
                {
                    hunterSightTimer = WildlifeGameTuning.HunterSightInterval;
                    var prey = NearestPreyInSight(pos);
                    if (prey)
                    {
                        hunterMode = HunterMode.Chase;
                        hunterTarget = prey;
                        hunterChaseTimer = 0f;
                        hasHunterPatrolTarget = false;
                        return;
                    }
                }
                UpdateHunterPatrol(pos, dt);
                break;
            }
            case HunterMode.Chase:
            {
                IsGrazingHeadDown = false;
                hunterChaseTimer += dt;
                if (!hunterTarget || !hunterTarget.Alive || !hunterTarget.gameObject.activeInHierarchy
                    || hunterChaseTimer >= WildlifeGameTuning.HunterChaseSeconds)
                {
                    GiveUpHunterChase();
                    return;
                }
                var toPrey = hunterTarget.transform.position - pos;
                toPrey.y = 0f;
                float dist = toPrey.magnitude;
                if (dist > WildlifeGameTuning.HunterLoseRange)
                {
                    GiveUpHunterChase();
                    return;
                }
                if (dist <= Radius + hunterTarget.Radius + WildlifeGameTuning.HunterKillReach)
                {
                    hunterCarcassPos = hunterTarget.transform.position;
                    hunterTarget.PredatorKill(this);
                    hunterMode = HunterMode.Eat;
                    hunterEatTimer = WildlifeGameTuning.HunterEatSecondsMin
                        + (float)rng.NextDouble() * (WildlifeGameTuning.HunterEatSecondsMax - WildlifeGameTuning.HunterEatSecondsMin);
                    IsGrazingHeadDown = true;
                    return;
                }
                bool clearLine = arena.HasClearLine(pos, hunterTarget.transform.position);
                var moveDir = FlowOrDirectPointDir(toPrey, dist, hunterTarget.transform.position, clearLine);
                Turn(clearLine ? toPrey : moveDir, WildlifeGameTuning.HunterChaseTurnSpeed, dt);
                Move(moveDir, MoveSpeed * WildlifeGameTuning.HunterChaseSpeedFactor, dt);
                break;
            }
            case HunterMode.Eat:
            {
                Vector3 carcassPos = hunterTarget ? hunterTarget.transform.position : hunterCarcassPos;
                var toCarcass = carcassPos - pos;
                toCarcass.y = 0f;
                float dist = toCarcass.magnitude;
                Turn(toCarcass, WildlifeGameTuning.HunterPatrolTurnSpeed, dt);
                if (dist > WildlifeGameTuning.HunterEatRange)
                {
                    IsGrazingHeadDown = false;
                    bool clearLine = arena.HasClearLine(pos, carcassPos);
                    var moveDir = FlowOrDirectPointDir(toCarcass, dist, carcassPos, clearLine);
                    Move(moveDir, MoveSpeed * WildlifeGameTuning.HunterPatrolSpeedFactor, dt);
                }
                else
                {
                    IsGrazingHeadDown = true;
                }
                hunterEatTimer -= dt;
                if (hunterEatTimer <= 0f)
                {
                    IsGrazingHeadDown = false;
                    hunterTarget = null;
                    hasHunterPatrolTarget = false;
                    hunterPauseTimer = 0f;
                    hunterRestingAtDen = false;
                    if (arena && arena.DenWorldPos is Vector3 denPos)
                    {
                        HomePosition = denPos;
                        homeYaw = yaw;
                        hunterMode = HunterMode.Home;
                    }
                    else
                    {
                        HomePosition = transform.position;
                        homeYaw = yaw;
                        hunterMode = HunterMode.Patrol;
                    }
                }
                break;
            }
            case HunterMode.Home:
            {
                IsGrazingHeadDown = false;
                if (hunterRestingAtDen)
                {
                    hunterPauseTimer -= dt;
                    if (hunterPauseTimer <= 0f)
                    {
                        hunterRestingAtDen = false;
                        hunterMode = HunterMode.Patrol;
                        hasHunterPatrolTarget = false;
                        hunterPauseTimer = 0f;
                    }
                    break;
                }
                var toHome = HomePosition - pos;
                toHome.y = 0f;
                float dist = toHome.magnitude;
                if (dist <= WildlifeGameTuning.HunterPatrolArriveRadius)
                {
                    transform.position = arena.OnGround(HomePosition);
                    hunterRestingAtDen = true;
                    hunterPauseTimer = WildlifeGameTuning.HunterDenPauseMin
                        + (float)rng.NextDouble() * (WildlifeGameTuning.HunterDenPauseMax - WildlifeGameTuning.HunterDenPauseMin);
                    break;
                }
                bool clearLine = arena.HasClearLine(pos, HomePosition);
                var moveDir = FlowOrDirectPointDir(toHome, dist, HomePosition, clearLine);
                Turn(clearLine ? toHome : moveDir, WildlifeGameTuning.HunterPatrolTurnSpeed, dt);
                Move(moveDir, MoveSpeed * WildlifeGameTuning.HunterPatrolSpeedFactor, dt);
                break;
            }
        }
    }

    void UpdateHunterPatrol(Vector3 pos, float dt)
    {
        if (hasHunterPatrolTarget)
        {
            var toTarget = hunterPatrolTarget - pos;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            hunterPatrolMoveTime += dt;
            if (dist <= WildlifeGameTuning.HunterPatrolArriveRadius
                || hunterPatrolMoveTime >= WildlifeGameTuning.HunterPatrolMoveTimeout)
            {
                hasHunterPatrolTarget = false;
                hunterPauseTimer = WildlifeGameTuning.HunterPauseMin
                    + (float)rng.NextDouble() * (WildlifeGameTuning.HunterPauseMax - WildlifeGameTuning.HunterPauseMin);
                return;
            }
            bool clearLine = arena.HasClearLine(pos, hunterPatrolTarget);
            var moveDir = FlowOrDirectPointDir(toTarget, dist, hunterPatrolTarget, clearLine);
            Turn(clearLine ? toTarget : moveDir, WildlifeGameTuning.HunterPatrolTurnSpeed, dt);
            Move(moveDir, MoveSpeed * WildlifeGameTuning.HunterPatrolSpeedFactor, dt);
            return;
        }

        hunterPauseTimer -= dt;
        if (hunterPauseTimer > 0f) return;

        for (int attempt = 0; attempt < 12; attempt++)
        {
            bool requireClear = attempt < 6;
            float minDist = requireClear ? WildlifeGameTuning.HunterPatrolMinDistance : WildlifeGameTuning.HunterPatrolFallbackMinDistance;
            float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
            float dist = minDist + (float)rng.NextDouble() * Mathf.Max(1f, WildlifeGameTuning.HunterPatrolRadius - minDist);
            var cand = HomePosition + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            if (!arena.Inside(cand, Radius)) continue;
            if (requireClear && !arena.HasClearLine(pos, cand)) continue;
            hunterPatrolTarget = arena.OnGround(cand);
            hasHunterPatrolTarget = true;
            hunterPatrolMoveTime = 0f;
            return;
        }
        hunterPauseTimer = 0.5f;
    }

    ArenaEnemy NearestPreyInSight(Vector3 pos)
    {
        ArenaEnemy best = null;
        float bestDist = float.PositiveInfinity;
        for (int i = 0; i < arena.Enemies.Count; i++)
        {
            var e = arena.Enemies[i];
            if (!e || e == this || !e.Alive || !e.gameObject.activeInHierarchy) continue;
            if (e.Spec == null || !e.Spec.IsPrey || e.Spec.FightsWhenHurt) continue;
            float d = FlatDistance(pos, e.transform.position);
            if (d <= WildlifeGameTuning.HunterSightRange && d < bestDist && arena.HasClearSight(pos, e.transform.position))
            {
                bestDist = d;
                best = e;
            }
        }
        return best;
    }

    ArenaEnemy NearestHunterWolfInSight(Vector3 pos, float range)
    {
        ArenaEnemy best = null;
        float bestDist = float.PositiveInfinity;
        for (int i = 0; i < arena.Enemies.Count; i++)
        {
            var e = arena.Enemies[i];
            if (!e || !e.Alive || !e.Hunter || !e.gameObject.activeInHierarchy) continue;
            float d = FlatDistance(pos, e.transform.position);
            if (d <= range && d < bestDist && arena.HasClearSight(pos, e.transform.position))
            {
                bestDist = d;
                best = e;
            }
        }
        return best;
    }

    void StartPreyFlee(Vector3 threatPos)
    {
        IsGrazingHeadDown = false;
        hasGrazeTarget = false;
        fleeThreatPos = arena.OnGround(threatPos);
        Enter(EnemyState.Flee, WildlifeGameTuning.WildFleeSeconds);
    }

    Vector3 PreyThreatPos(ArenaPlayer player, Vector3 fallback)
    {
        Vector3 best = fallback;
        float bestDist = float.PositiveInfinity;
        if (player && player.Alive)
        {
            best = player.transform.position;
            bestDist = FlatDistance(transform.position, best);
        }
        bool fleesHunters = Spec != null && !Spec.FightsWhenHurt;
        for (int i = 0; i < arena.Enemies.Count; i++)
        {
            var e = arena.Enemies[i];
            if (!e || !e.Alive || !e.gameObject.activeInHierarchy) continue;
            if (!e.Ally && !(fleesHunters && e.Hunter)) continue;
            float d = FlatDistance(transform.position, e.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = e.transform.position;
            }
        }
        return best;
    }

    void UpdatePreyGraze(float dt)
    {
        var pos = transform.position;
        if (!Spec.FightsWhenHurt)
        {
            preyWolfScanTimer -= dt;
            if (preyWolfScanTimer <= 0f)
            {
                preyWolfScanTimer = WildlifeGameTuning.PreyWolfScanInterval;
                var threat = NearestHunterWolfInSight(pos, WildlifeGameTuning.PreyFleeFromWolfRange);
                if (threat)
                {
                    StartPreyFlee(threat.transform.position);
                    return;
                }
            }
        }
        if (hasGrazeTarget)
        {
            IsGrazingHeadDown = false;
            var toTarget = grazeTarget - pos;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;
            grazeMoveTime += dt;
            if (dist <= WildlifeGameTuning.WildGrazeArriveRadius
                || grazeMoveTime >= WildlifeGameTuning.WildGrazeMoveTimeout
                || !arena.Inside(pos + toTarget.normalized * 0.5f, Radius))
            {
                hasGrazeTarget = false;
                grazeTimer = WildlifeGameTuning.WildGrazePauseMin
                    + (float)rng.NextDouble() * (WildlifeGameTuning.WildGrazePauseMax - WildlifeGameTuning.WildGrazePauseMin);
                IsGrazingHeadDown = true;
                return;
            }
            bool clearLine = arena.HasClearLine(pos, grazeTarget);
            var moveDir = FlowOrDirectPointDir(toTarget, dist, grazeTarget, clearLine);
            Turn(clearLine ? toTarget : moveDir, WildlifeGameTuning.WildGrazeTurnSpeed, dt);
            Move(moveDir, Spec.MoveSpeed * WildlifeGameTuning.WildGrazeSpeedFactor * arena.WaterFactorAt(pos), dt);
            return;
        }

        IsGrazingHeadDown = true;
        grazeTimer -= dt;
        if (grazeTimer > 0f) return;

        for (int attempt = 0; attempt < 5; attempt++)
        {
            float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
            float dist = 0.8f + (float)rng.NextDouble() * Mathf.Max(0.4f, WildlifeGameTuning.WildGrazeRadius - 0.8f);
            var cand = HomePosition + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            if (arena.Inside(cand, Radius) && arena.HasClearLine(pos, cand))
            {
                grazeTarget = arena.OnGround(cand);
                hasGrazeTarget = true;
                grazeMoveTime = 0f;
                IsGrazingHeadDown = false;
                return;
            }
        }
        grazeTimer = 0.8f;
    }

    Vector3 ComputePreyFleeDir(Vector3 pos, Vector3 threatPos)
    {
        var away = pos - threatPos;
        away.y = 0f;
        away = away.sqrMagnitude > 1e-4f ? away.normalized : Facing;

        Vector3? goal = null;
        if (Spec.Species == Species.Rabbit && arena.ForestMap != null && arena.Cave != null)
            goal = BestRabbitGrassGoal(pos, threatPos, away);

        if (goal == null && arena.HasClearLine(pos, pos + away * WildlifeGameTuning.WildClearLookDistance)
            && arena.Inside(pos + away * WildlifeGameTuning.WildFleeStepAhead, Radius))
        {
            return away;
        }

        if (goal != null)
        {
            var toGoal = goal.Value - pos;
            toGoal.y = 0f;
            float goalDist = toGoal.magnitude;
            if (goalDist > 0.25f)
            {
                bool clear = arena.HasClearLine(pos, goal.Value);
                if (clear && arena.Inside(pos + toGoal.normalized * WildlifeGameTuning.WildFleeStepAhead, Radius))
                    return toGoal.normalized;
                var flowed = FlowOrDirectPointDir(toGoal, goalDist, goal.Value, clear);
                if (arena.Inside(pos + flowed * WildlifeGameTuning.WildFleeStepAhead, Radius))
                    return flowed;
            }
        }

        if (arena.Cave != null)
        {
            var pointGoal = arena.OnGround(pos + away * WildlifeGameTuning.WildFleePointDistance);
            var flow = arena.FlowTowardPoint(this, pointGoal);
            if (flow != null)
            {
                var (cx, cz) = arena.Cave.WorldToCell(pos.x, pos.z);
                var next = flow.Next(cx, cz);
                if (next != (cx, cz))
                {
                    var (wx, wz) = arena.Cave.CellToWorld(next.X, next.Z);
                    var dir = new Vector3(wx - pos.x, 0f, wz - pos.z);
                    if (dir.sqrMagnitude > 1e-4f) return dir.normalized;
                }
            }
        }

        for (int step = 0; step <= 4; step++)
        {
            float deg = step * WildlifeGameTuning.WildClearSteerStepDeg;
            for (int side = 0; side < (step == 0 ? 1 : 2); side++)
            {
                float signed = (side == 0 ? 1f : -1f) * strafe * deg;
                var dir = Quaternion.Euler(0f, signed, 0f) * away;
                if (arena.Inside(pos + dir * WildlifeGameTuning.WildFleeStepAhead, Radius))
                    return dir;
            }
        }
        return away;
    }

    Vector3? BestRabbitGrassGoal(Vector3 pos, Vector3 threatPos, Vector3 away)
    {
        var map = arena.ForestMap;
        var nav = arena.Cave;
        float searchR = WildlifeGameTuning.WildRabbitGrassSearchRadius;
        var (pcx, pcz) = nav.WorldToCell(pos.x, pos.z);
        int cellR = Mathf.CeilToInt(searchR / nav.CellSize);
        int minX = Mathf.Max(0, pcx - cellR), maxX = Mathf.Min(nav.Width - 1, pcx + cellR);
        int minZ = Mathf.Max(0, pcz - cellR), maxZ = Mathf.Min(nav.Height - 1, pcz + cellR);

        Vector3? bestPos = null;
        float bestScore = float.NegativeInfinity;
        float curThreatDist = FlatDistance(pos, threatPos);
        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                if (map.At(x, z) != ForestGround.TallGrass || !nav.Walkable(x, z)) continue;
                var (wx, wz) = nav.CellToWorld(x, z);
                var cand = new Vector3(wx, pos.y, wz);
                float moveDist = FlatDistance(pos, cand);
                if (moveDist < 1.2f || moveDist > searchR) continue;
                float threatDist = FlatDistance(cand, threatPos);
                if (threatDist < curThreatDist - 0.5f) continue;
                float align = Vector3.Dot((cand - pos).normalized, away);
                if (align < -0.1f) continue;
                float score = threatDist + align * WildlifeGameTuning.WildRabbitGrassScoreBonus - moveDist * 0.35f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestPos = cand;
                }
            }
        }
        return bestPos;
    }

    Vector3 FlowOrDirectPointDir(Vector3 toTarget, float distance, Vector3 worldPos, bool clearLine)
    {
        if (!clearLine && arena.Cave != null)
        {
            var flow = arena.FlowTowardPoint(this, worldPos);
            if (flow != null)
            {
                var (cx, cz) = arena.Cave.WorldToCell(transform.position.x, transform.position.z);
                var next = flow.Next(cx, cz);
                if (next != (cx, cz))
                {
                    var (wx, wz) = arena.Cave.CellToWorld(next.X, next.Z);
                    var step = new Vector3(wx - transform.position.x, 0, wz - transform.position.z);
                    if (step.sqrMagnitude > 1e-6f) return step.normalized;
                }
            }
        }
        return distance > 0.01f ? toTarget / distance : Facing;
    }

    bool ShouldWake(ArenaPlayer player)
    {
        if (player && player.Alive && !player.HiddenFrom(FlatDistance(transform.position, player.transform.position))
            && WithinWakeSight(player.transform.position)) return true;
        for (int i = 0; i < arena.Enemies.Count; i++)
        {
            var e = arena.Enemies[i];
            if (e && e.Alive && e.Ally && WithinWakeSight(e.transform.position)) return true;
        }
        return false;
    }

    bool WithinWakeSight(Vector3 targetPos) =>
        FlatDistance(transform.position, targetPos) <= CaveTuningGame.WakeRange && arena.CanSpot(transform.position, targetPos);

    public void OnStealthEnded()
    {
        if (Ally || Dueling) return;
        retargetAt = 0;
        stealthLossNotified = false;
    }

    void LosePlayer()
    {
        ReleaseToken();
        retargetAt = 0;
        if (!stealthLossNotified)
        {
            stealthLossNotified = true;
            arena.Floating(this, Loc.T("? te perdió", "? lost you"), LostFloatingColor);
        }
    }

    void ResetPursuit()
    {
        givenUp = false;
        lastSawPlayerAt = Time.time;
        nextSightCheckAt = 0f;
        holdOnUntil = 0f;
        lastSightPos = lastSeenPlayerPos;
    }

    // A guardian at its post, awake: it joins the fight when it sees the player close by, like one that came home from a chase.
    public void StandGuard()
    {
        givenUp = true;
        searchUntil = 0f;
        HomePosition = transform.position;
        homeYaw = yaw;
    }

    // True while it has given up the chase. It holds on while it sees the player or fights a companion.
    bool UpdatePursuit(bool playerAlive, bool playerHidden)
    {
        var pos = transform.position;
        if (givenUp)
        {
            if (Time.time < stealthStateHoldUntil || !playerAlive || playerHidden || !WithinWakeSight(arena.Player.transform.position)) return true;
            givenUp = false; // seen again: back to the fight
            lostPlayer = false;
            retargetAt = 0;
            lastSawPlayerAt = Time.time;
            return false;
        }
        if ((Foe && Foe.Alive) || Time.time < holdOnUntil) lastSawPlayerAt = Time.time;
        else if (playerAlive && !playerHidden && Time.time >= nextSightCheckAt)
        {
            nextSightCheckAt = Time.time + PursuitTuning.SightCheckSeconds;
            var p = arena.Player.transform.position;
            if (arena.CanSpot(pos, p)) { lastSawPlayerAt = Time.time; lastSightPos = arena.OnGround(p); }
        }
        float unseen = Time.time - lastSawPlayerAt, fromHome = FlatDistance(pos, HomePosition);
        if (Time.time < holdOnUntil) return false;
        if (!PursuitRules.GivesUp(unseen, fromHome, false) || !PursuitRules.GivesUp(unseen, fromHome, InPack())) return false;
        givenUp = true;
        lostPlayer = false;
        stealthStateHoldUntil = Time.time + StealthStateHoldSeconds;
        ReleaseToken();
        retargetAt = 0;
        searchUntil = fromHome > PursuitTuning.LeashDistance ? 0f : Time.time + PursuitTuning.SearchSeconds; // too far: straight home
        lostSearchYaw = yaw;
        lostScanTime = 0f;
        arena.Floating(this, Loc.T("? se rinde", "? gives up"), LostFloatingColor);
        return true;
    }

    // A mate of its kind close by, awake and hostile: a pack holds on longer.
    bool InPack()
    {
        foreach (var e in arena.Enemies)
            if (e && e != this && e.Alive && !e.Ally && !e.Dormant && e.Spec.Species == Spec.Species
                && FlatDistance(transform.position, e.transform.position) <= PursuitTuning.PackRadius)
                return true;
        return false;
    }

    // The hostile the player struck last, for a few seconds: the companions' focus (decision 2026-12-08).
    static ArenaEnemy playerFocus;
    static float playerFocusAt;
    ArenaEnemy allySeenFocus;
    static ArenaEnemy PlayerFocus => playerFocus && playerFocus.Alive && Time.time - playerFocusAt <= AllyTuning.PlayerFocusSeconds ? playerFocus : null;

    // Whom this hostile goes for, as a companion sees it: AllyTargetRules ranks it.
    int AllyTierOf(ArenaEnemy e, ArenaEnemy focus)
    {
        var player = arena.Player;
        bool playerUp = player && player.Alive;
        bool nearPlayer = playerUp && FlatDistance(player.transform.position, e.transform.position) <= AllyTuning.EngageRadius;
        bool attacksMe = e.Foe == this;
        bool attacksMate = e.Foe != null && e.Foe != this && e.Foe.Ally && e.Foe.Alive;
        bool attacksPlayer = e.Foe == null && nearPlayer && !e.IgnorePlayer && !e.lostPlayer && !e.givenUp && !e.Passive;
        return AllyTargetRules.Tier(IsCompanionKnight, attacksMe, attacksMate, attacksPlayer, e == focus, nearPlayer);
    }

    // Companions: AllyTargetRules (defend themselves and each other, the player's target, else what is near the player).
    // Hostiles track the nearest of the player and living companions, and give up a long chase (PursuitRules).
    void UpdateTarget()
    {
        if (Dormant) { Foe = null; lostPlayer = false; givenUp = false; return; }
        if (Dueling || State is EnemyState.Windup or EnemyState.Strike) return;
        if (Ally)
        {
            var focus = PlayerFocus;
            bool needPick = !Foe || !Foe.Alive || Foe.Dormant || focus != allySeenFocus; // the player's new target: at once
            if (!needPick && Time.time < retargetAt) return;
            retargetAt = Time.time + AllyTuning.RetargetSeconds;
            allySeenFocus = focus;
            ArenaEnemy best = null;
            int bestTier = AllyTargetRules.None, foeTier = AllyTargetRules.None;
            float bestDist = float.MaxValue;
            foreach (var e in arena.Enemies)
            {
                if (!e || !e.Alive || e.Ally || e.Dueling || e.Dormant || (e.Spec.IsPrey && !e.IsHostilePrey)) continue;
                int tier = AllyTierOf(e, focus);
                if (e == Foe) foeTier = tier;
                if (tier == AllyTargetRules.None) continue;
                float d = FlatDistance(transform.position, e.transform.position);
                if (tier < bestTier || (tier == bestTier && d < bestDist)) { bestTier = tier; bestDist = d; best = e; }
            }
            // Keep the current foe unless something ranks higher, or the same and clearly nearer.
            if (Foe && Foe.Alive && !Foe.Dormant && foeTier != AllyTargetRules.None
                && (bestTier > foeTier || (bestTier == foeTier && bestDist >= FlatDistance(transform.position, Foe.transform.position) - AllyTuning.RetargetMargin)))
                return;
            Foe = best;
            return;
        }
        bool playerAlive = !IgnorePlayer && arena.Player && arena.Player.Alive;
        float playerDist = playerAlive ? FlatDistance(transform.position, arena.Player.transform.position) : float.MaxValue;
        bool playerHidden = playerAlive && arena.Player.HiddenFrom(playerDist);
        if (provokedBy != null)
        {
            if (Time.timeAsDouble < provokeUntil && ProvokerAlive())
            {
                if (provokedBy is ArenaPlayer p)
                {
                    if (SkillRules.ProvokeHolds(true, p.StealthLeft, playerDist))
                    {
                        Foe = null;
                        lostPlayer = false;
                        targetPicked = true;
                        return;
                    }
                    // Player provoker is hidden beyond near range: ignore provoke while hidden.
                }
                else if (provokedBy is ArenaEnemy comp)
                {
                    if (Foe != comp)
                    {
                        Foe = comp;
                        ReleaseToken();
                    }
                    lostPlayer = false;
                    targetPicked = true;
                    return;
                }
            }
            else
            {
                provokedBy = null;
                provokeUntil = double.NegativeInfinity;
                retargetAt = 0;
            }
        }
        if (!IgnorePlayer && !(Spec.IsPrey && !IsHostilePrey) && UpdatePursuit(playerAlive, playerHidden))
        {
            Foe = null;
            targetPicked = false;
            return;
        }
        ArenaEnemy nearestAlly = null;
        float nearestAllyDist = float.MaxValue;
        foreach (var e in arena.Enemies)
        {
            if (!e || !e.Alive || !e.Ally) continue;
            float d = FlatDistance(transform.position, e.transform.position);
            if (d < nearestAllyDist) { nearestAllyDist = d; nearestAlly = e; }
        }
        if (nearestAlly == null)
        {
            if (playerHidden)
            {
                if (Foe == null && !lostPlayer) LosePlayer();
                else if (Foe != null) { ReleaseToken(); retargetAt = 0; }
                if (!lostPlayer)
                {
                    lostSearchYaw = yaw;
                    lostScanTime = 0f;
                }
                Foe = null;
                if (!lostPlayer) stealthStateHoldUntil = Time.time + StealthStateHoldSeconds;
                lostPlayer = true;
                targetPicked = false;
                return;
            }
            if (lostPlayer && Time.time >= stealthStateHoldUntil)
            {
                lostPlayer = false;
                retargetAt = 0;
            }
            Foe = null;
            targetPicked = false;
            if (IgnorePlayer) ReleaseToken();
            return;
        }

        if (Foe == null && !lostPlayer && playerHidden)
        {
            LosePlayer();
            stealthStateHoldUntil = Time.time + StealthStateHoldSeconds;
        }
        if (lostPlayer && !playerHidden && Time.time >= stealthStateHoldUntil)
        {
            lostPlayer = false;
            retargetAt = 0;
        }
        if (playerHidden) lostPlayer = false;

        bool playerVisible = playerAlive && !playerHidden;
        bool currentDead = Foe ? !Foe.Alive : !playerVisible;
        if (playerVisible && arena.Player.Hidden && Foe != null && Foe.Alive && playerDist < FlatDistance(transform.position, Foe.transform.position))
        {
            Foe = null;
            ReleaseToken();
            targetPicked = true;
            retargetAt = Time.time + AllyTuning.RetargetSeconds;
            return;
        }
        if (targetPicked && !currentDead && Time.time < retargetAt) return;
        retargetAt = Time.time + AllyTuning.RetargetSeconds;

        float effectivePlayerDist = playerVisible ? playerDist : float.MaxValue;
        bool pickAlly = nearestAllyDist < effectivePlayerDist;
        ArenaEnemy bestTarget = pickAlly ? nearestAlly : null;
        float bestTargetDist = pickAlly ? nearestAllyDist : effectivePlayerDist;

        if (!targetPicked || currentDead)
        {
            targetPicked = true;
            if (Foe != bestTarget)
            {
                Foe = bestTarget;
                if (Foe != null) ReleaseToken();
            }
            return;
        }
        float currentDist = Foe ? FlatDistance(transform.position, Foe.transform.position) : effectivePlayerDist;
        if (bestTarget != Foe && bestTargetDist < currentDist - AllyTuning.RetargetMargin)
        {
            Foe = bestTarget;
            if (Foe != null) ReleaseToken();
        }
    }

    bool ProvokerAlive() => provokedBy switch
    {
        ArenaPlayer p => !IgnorePlayer && p && p.Alive,
        ArenaEnemy c => c && c.Alive && c.Ally,
        _ => false,
    };

    bool IsProvokedBy(ArenaEnemy by) => ReferenceEquals(provokedBy, by) && Time.timeAsDouble < provokeUntil;

    // ---------- Moving and choosing ----------

    float MoveSpeed => Spec.MoveSpeed * Buffs.SpeedFactor * Statuses.SpeedFactor * Mathf.Lerp(1, TiredMoveFactor, Tiredness) * arena.WaterFactorAt(transform.position)
        * (Spec.IsBoss ? BossPhase.SpeedFactor : 1f)
        * (EliteAffixRules.Has(Affixes, EliteAffix.Frenzied) ? EliteAffixTuning.FrenziedSpeedFactor : 1f);

    bool HasClearLineToFoe() => arena.HasClearLine(transform.position, FoePosition);
    bool HasClearSightToFoe() => arena.HasClearSight(transform.position, FoePosition);

    Vector3 FlowOrDirectDir(Vector3 toTarget, float distance, ArenaEnemy flowTarget, bool clearLine, out bool hasFlowStep)
    {
        hasFlowStep = false;
        if (!clearLine && arena.Cave != null)
        {
            var flow = arena.FlowToward(flowTarget);
            if (flow != null)
            {
                var (cx, cz) = arena.Cave.WorldToCell(transform.position.x, transform.position.z);
                var next = flow.Next(cx, cz);
                if (next != (cx, cz))
                {
                    var (wx, wz) = arena.Cave.CellToWorld(next.X, next.Z);
                    var step = new Vector3(wx - transform.position.x, 0, wz - transform.position.z);
                    if (step.sqrMagnitude > 1e-6f)
                    {
                        hasFlowStep = true;
                        return step.normalized;
                    }
                }
            }
        }
        return distance > 0.01f ? toTarget / distance : Facing;
    }

    (Vector3 dir, Vector3 side) MovementBasis(Vector3 toPlayer, float distance, bool clearLine = true)
    {
        var dir = FlowOrDirectDir(toPlayer, distance, Foe, clearLine, out _);
        if (Time.time >= strafeSwitchAt) { strafe = rng.Next(3) == 0 ? -strafe : strafe; strafeSwitchAt = Time.time + 1.5f + (float)rng.NextDouble() * 2; }
        return (dir, Quaternion.Euler(0, 90 * strafe, 0) * dir);
    }

    const float CompanionSprintDistance = 5.5f;     // m behind the player before a companion sprints to keep up
    const float CompanionCatchUpDistance = 10f;     // m behind the player where a gentle catch-up boost kicks in
    const float CompanionCatchUpBoost = 1.15f;      // extra speed factor when far behind the player
    const float RangedEscapeDistance = 3.5f;        // m at which a rushed archer/caster/healer quick-steps away
    const float PursuitSprintDistance = 6.5f;       // m at which Instinctive+ fighters sprint to close distance
    const float PursuitSprintFactor = 1.25f;        // speed multiplier when sprinting to close distance
    const float FlankMateRadius = 2.6f;             // m around the target where an existing melee mate triggers flanking

    float CompanionFollowSpeed(ArenaPlayer player, float followDist)
    {
        if (player.Sneaking) return MoveSpeed * SenseTuning.SneakSpeedFactor;
        if (player.Sprinting || followDist > CompanionSprintDistance)
        {
            float sprint = MoveSpeed * CombatTuning.RunFactorAtBody;
            if (followDist > CompanionCatchUpDistance) sprint *= CompanionCatchUpBoost;
            return sprint;
        }
        return MoveSpeed;
    }

    bool HasFrontMate(Vector3 targetPos, Vector3 dir)
    {
        for (int i = 0; i < arena.Enemies.Count; i++)
        {
            var m = arena.Enemies[i];
            if (!m || m == this || !m.Alive || m.Ally != Ally || m.Spec.Shoots) continue;
            var toTarget = targetPos - m.transform.position;
            toTarget.y = 0;
            if (toTarget.sqrMagnitude > FlankMateRadius * FlankMateRadius) continue;
            if (Vector3.Dot(toTarget.normalized, dir) > 0.35f) return true;
        }
        return false;
    }

    void MoveShooter(Vector3 dir, Vector3 side, float distance, float speed, float dt)
    {
        // Archers and casters keep their distance, quick-step when rushed (Trained+ or Ally), and slide along walls when cornered.
        bool cornered = distance < 6 && !arena.Inside(transform.position - dir * 1.5f, Radius);
        if (distance < RangedEscapeDistance && Spec.CanDodge && (Ally || Mind.Band >= PericiaBand.Trained)
            && Vigor.Current >= CombatTuning.EnemyDodgeVigor)
        {
            QuickStep(cornered ? side : -dir);
            return;
        }
        if (distance < 6) Move(cornered ? side : -dir, speed, dt);
        else if (distance > 14) Move(dir, speed, dt);
        else Move(side, speed * 0.45f, dt);
    }

    void Engage(ArenaPlayer player, Vector3 toPlayer, float distance, float dt)
    {
        if (IsCompanionHealer)
        {
            EngageHealer(player, dt);
            return;
        }
        if (Ally && !FoeAlive)
        {
            ReleaseToken();
            if (Passive || Statuses.Stunned || !player || !player.Alive) return;
            var toFollow = player.transform.position - transform.position;
            toFollow.y = 0;
            float followDist = toFollow.magnitude;
            bool clearPlayer = arena.HasClearLine(transform.position, player.transform.position);
            var followDir = FlowOrDirectDir(toFollow, followDist, null, clearPlayer, out bool hasFlowStep);
            // Safety net: teleport next to the player only when farther than CompanionRescueDistance with no flow path.
            if (!clearPlayer && arena.Cave != null && !hasFlowStep && followDist > CaveTuningGame.CompanionRescueDistance)
            {
                var rescue = arena.Clamp(player.transform.position - player.Forward * 1.2f, Radius);
                PlaceAt(rescue, player.Yaw);
                return;
            }
            if (SitBesideResting(player, followDist)) return;
            Turn(followDir, 360, dt);
            float followSpeed = CompanionFollowSpeed(player, followDist);
            if (followDist > (player.Resting ? RestGatherRadius : AllyTuning.FollowDistance)) Move(followDir, followSpeed, dt);
            return;
        }
        if (!Ally && !Dueling && (lostPlayer || givenUp))
        {
            ReleaseToken();
            if (Passive || Statuses.Stunned) return;
            var goal = !givenUp ? lastSeenPlayerPos : Time.time < searchUntil ? lastSightPos : HomePosition;
            var toLast = goal - transform.position;
            toLast.y = 0;
            float dist = toLast.magnitude;
            if (dist > CaveTuningGame.InvestigateStopRadius)
            {
                bool clear = arena.HasClearLine(transform.position, goal);
                var moveDir = FlowOrDirectPointDir(toLast, dist, goal, clear);
                Turn(clear && dist > 0.05f ? toLast : moveDir, CaveTuningGame.DormantInvestigateTurnSpeed, dt);
                Move(moveDir, MoveSpeed * SenseTuning.SuspiciousSpeed, dt);
                lostSearchYaw = yaw;
                lostScanTime = 0f;
            }
            else
            {
                var profile = SenseCatalog.Of(Spec.Species);
                if (profile.ScanArc > 0f && profile.ScanPeriod > 0f)
                {
                    lostScanTime += dt;
                    float wantYaw = lostSearchYaw + SenseRules.ScanOffset(profile, lostScanTime);
                    yaw = Mathf.MoveTowardsAngle(yaw, wantYaw, LostLookTurnSpeed * dt);
                }
            }
            return;
        }
        bool clearLine = HasClearLineToFoe();
        bool clearSight = HasClearSightToFoe();
        var (dir, side) = MovementBasis(toPlayer, distance, clearLine);
        Turn(SiegeHeading is Vector3 ahead && !Spec.Shoots ? ahead : clearSight ? toPlayer : dir, 360, dt); // a shooter aims while it advances
        if (!FoeAlive || Passive || Statuses.Stunned) { ReleaseToken(); return; }
        float speed = MoveSpeed;

        // When obstacles block engagement (sight for shooters, walkable path for melee), follow the flow path.
        bool canEngage = Spec.Shoots ? clearSight : clearLine;
        if (!canEngage)
        {
            ReleaseToken();
            if (Mood != VigorMood.Spent) Move(dir, Mood == VigorMood.Rest ? speed * 0.7f : speed, dt);
            return;
        }

        // Out of breath (EnemyMind.Pace): spent, it stands gasping; resting, it keeps out of reach, circling, until it recovers.
        if (Mood != VigorMood.Fight)
        {
            ReleaseToken();
            if (Mood == VigorMood.Rest)
            {
                float keep = Spec.PreferredRange + (Mind.Band >= PericiaBand.Veteran ? VeteranRestRing : RestRing);
                Move((distance < keep ? -dir : Vector3.zero) + side * 0.5f, speed * 0.7f, dt);
            }
            return;
        }
        bool ready = Time.time >= cooldownUntil;
        if (NeedsToken)
        {
            if (ready && !HasToken) HasToken = arena.TakeToken(this);
        }
        else if (HasToken) ReleaseToken();
        bool attack = NeedsToken ? HasToken : ready;

        // A heavy that missed leaves the player open: a goblin close by strikes at once, token or not.
        if (Spec.Species == Species.Goblin && !Dueling && !Ally && !Foe && !Spec.Shoots && player.Whiffed && player.InHeavyRecovery && distance < Spec.PreferredRange + 1.2f
            && StartAttack(0.6f, true))
        {
            arena.Note($"{Name} castiga el pesado fallido");
            return;
        }

        if (Spec.Species == Species.Wolf)
        {
            // Wolves keep to the flanks and behind; with the token they lunge from there, or snap when already close.
            Vector3 targetPos = Foe ? Foe.transform.position : player.transform.position;
            Vector3 targetForward = Foe ? Foe.Facing : player.Forward;
            var flank = targetPos + Quaternion.Euler(0, 115 * strafe, 0) * targetForward * 4.2f;
            var toFlank = flank - transform.position;
            toFlank.y = 0;
            if (attack && distance < 1.8f) { StartCombo(1, 1, false); return; }
            if (attack && distance > 2.4f && distance < 4.8f && Vector3.Angle(targetForward, -toPlayer) > 50) { StartCombo(0, 1, false); return; }
            if (attack && distance >= 4.8f) Move(dir, speed, dt);
            else if (toFlank.magnitude > 0.5f) Move(toFlank.normalized, speed * (attack ? 1 : 0.7f), dt);
            return;
        }

        if (Spec.Shoots)
        {
            MoveShooter(dir, side, distance, speed, dt);
            bool cornered = distance < 6 && !arena.Inside(transform.position - dir * 1.5f, Radius);
            if (attack)
            {
                if (distance >= 4 || cornered) StartAttack(1, false);
                else if (Spec.Duelist is { Skilled: true } && distance <= DuelTuning.FallBackWithin
                    && TryApproachSkill(distance, backDashOnly: true, allowClose: Spec.Weapon == GoblinWeapon.Focus)) return;
            }
            return;
        }

        if (IsCompanionThief)
        {
            EngageThief(dir, side, distance, speed, attack, dt);
            return;
        }
        if (IsCompanionKnight && attack && TryKnightSkill(player, distance)) return;

        float attackRange = Mathf.Min(Spec.PreferredRange, FirstReach()) + Radius * 0.5f;
        if (attack)
        {
            if (distance > attackRange)
            {
                if (!IsCompanionKnight && Spec.Duelist is { Skilled: true } && (TryForwardDashSkill(distance) || TryApproachSkill(distance, backDashOnly: false))) return;
                // A duelist may close the last metres with a quick step, straight in or in and around (EnemyMind.StepIn).
                // Not into a blow already coming: it waits out the foe's wind-up and strike.
                bool foeSwinging = Foe && Foe.State is EnemyState.Windup or EnemyState.Strike;
                var step = foeSwinging ? Approach.None : Mind.StepIn(Time.timeAsDouble, distance - attackRange, Vigor.Current >= CombatTuning.EnemyDodgeVigor);
                if (step != Approach.None) { QuickStep(step == Approach.In ? dir : (dir + side).normalized); return; }
                Vector3 targetPos = Foe ? Foe.transform.position : player.transform.position;
                bool flank = (Ally || Mind.Band >= PericiaBand.Trained) && HasFrontMate(targetPos, dir);
                float chaseSpeed = speed;
                if (distance > PursuitSprintDistance && (Ally || Mind.Band >= PericiaBand.Instinctive) && Vigor.Current > Vigor.Max * 0.35f)
                    chaseSpeed *= PursuitSprintFactor;
                Move((dir + side * (flank ? 0.58f : 0.15f)).normalized, chaseSpeed, dt);
            }
            else StartAttack(1, false);
        }
        else
        {
            // Waiting its turn: staggered concentric ring a couple of metres out, circling with Pericia-scaled urgency.
            float ring = Spec.PreferredRange + 2.2f + (strafe > 0 ? 0.35f : -0.25f);
            var radial = distance > ring + 0.4f ? dir : distance < ring - 0.4f ? -dir : Vector3.zero;
            float orbitFactor = (Ally || Mind.Band >= PericiaBand.Instinctive) ? 0.72f : 0.55f;
            Move((radial + side * 0.8f).normalized, speed * orbitFactor, dt);
        }
    }

    // A skill this companion does not know is never ready, so the rules are told no level (Duelist.Skills decided).
    void FillSkillReadyAt(SkillRecipe[] catalog, double[] readyAt)
    {
        var known = Spec.Duelist.Skills;
        for (int s = 0; s < readyAt.Length; s++)
            readyAt[s] = System.Array.IndexOf(known, catalog[s]) >= 0 ? double.NegativeInfinity : double.PositiveInfinity;
        var combos = Spec.Combos;
        for (int i = 0; i < combos.Length; i++)
        {
            var r = combos[i][0].Recipe;
            if (r == null) continue;
            int slot = System.Array.IndexOf(catalog, r);
            if (slot >= 0 && comboReadyAt != null && i < comboReadyAt.Length)
                readyAt[slot] = comboReadyAt[i];
        }
    }

    int FindRecipeCombo(SkillRecipe recipe)
    {
        if (recipe == null) return -1;
        var combos = Spec.Combos;
        for (int i = 0; i < combos.Length; i++)
            if (combos[i][0].Recipe == recipe) return i;
        return -1;
    }

    // Companion Knight AI: decides among challenge, iron_stance, iron_stomp and shield_slam via Core's KnightRules.Decide.
    bool TryKnightSkill(ArenaPlayer player, float foeDistance)
    {
        var enemies = knightEnemyScratch;
        enemies.Clear();
        bool playerTargetable = player && player.Alive;
        for (int i = 0; i < arena.Enemies.Count; i++)
        {
            var e = arena.Enemies[i];
            if (!e || !e.Alive || e.Ally || e.Dueling || e.Dormant || (e.Spec.IsPrey && !e.IsHostilePrey)) continue;
            float dist = Mathf.Max(0f, FlatDistance(transform.position, e.transform.position) - e.Radius);
            bool clear = arena.HasClearLine(transform.position, e.transform.position);
            bool targetingOtherAlly = e.Foe != null
                ? (e.Foe != this && e.Foe.Ally && e.Foe.Alive)
                : (playerTargetable && !e.IgnorePlayer && !e.lostPlayer && !e.givenUp);
            bool provokedByMe = e.IsProvokedBy(this);
            bool attacking = e.State is EnemyState.Windup or EnemyState.Strike && e.Attack != null;
            float incomingDamage = attacking ? e.Attack.Damage * e.Spec.DamageFactor : 0f;
            enemies.Add(new KnightEnemy(true, dist, clear, targetingOtherAlly, provokedByMe, attacking, incomingDamage));
        }

        FillSkillReadyAt(SkillCatalog.Knight, knightReadyAt);
        var situation = new KnightSituation(SkillVigor.Current, int.MaxValue, Time.timeAsDouble, knightReadyAt,
            enemies, foeDistance, foeClearLine: true, hasGuard: Buffs.Has(Buff.Guard));
        var decision = KnightRules.Decide(in situation);
        if (!decision.HasAction) return false;

        int comboIdx = FindRecipeCombo(decision.Recipe);
        return comboIdx >= 0 && StartCombo(comboIdx, 1, false);
    }

    // Companion Thief AI: flanks to BehindSpot when the foe targets someone else, fights normally when targeted, and chooses skills via Core's ThiefRules.Decide.
    void EngageThief(Vector3 dir, Vector3 side, float distance, float speed, bool attack, float dt)
    {
        float attackRange = Mathf.Min(Spec.PreferredRange, FirstReach()) + Radius * 0.5f;
        bool foeTargetingThief = Foe != null && Foe.Foe == this;
        bool behindFoe = Foe != null && SkillRules.IsBehind(
            Foe.transform.position.x, Foe.transform.position.z, Foe.Facing.x, Foe.Facing.z,
            transform.position.x, transform.position.z);

        if (!foeTargetingThief && Foe != null)
        {
            var (bx, bz) = ThiefRules.MoveTarget(
                Foe.transform.position.x, Foe.transform.position.z, Foe.Facing.x, Foe.Facing.z,
                Foe.Radius, foeTargetingThief: false);
            var behindSpot = arena.OnGround(bx, bz);
            bool spotInside = arena.Inside(behindSpot, Radius);
            var flankGoal = spotInside ? behindSpot : arena.Clamp(behindSpot, Radius, Foe.transform.position);
            var toFlank = flankGoal - transform.position;
            toFlank.y = 0f;
            float flankDist = toFlank.magnitude;
            bool needFlank = !behindFoe && spotInside && flankDist > ThiefTuning.FlankArriveDistance;

            if (attack)
            {
                if (distance > attackRange)
                {
                    if (!needFlank || distance > EnemyCatalog.DuelBladeReach)
                    {
                        if (TryThiefSkill(distance, foeTargetingThief: false, behindFoe: behindFoe)) return;
                    }
                    if (needFlank) MoveTowardFlank(toFlank, flankDist, dir, side, distance, behindFoe, speed, dt);
                    else Move(dir + side * 0.15f, speed, dt);
                    return;
                }
                if (needFlank)
                {
                    MoveTowardFlank(toFlank, flankDist, dir, side, distance, behindFoe, speed, dt);
                    return;
                }
                if (TryThiefSkill(distance, foeTargetingThief: false, behindFoe: behindFoe)) return;
                StartAttack(1, false);
                return;
            }

            if (flankDist > ThiefTuning.FlankArriveDistance)
                MoveTowardFlank(toFlank, flankDist, dir, side, distance, behindFoe, speed * ThiefTuning.FlankCooldownSpeedFactor, dt);
            return;
        }

        if (attack)
        {
            if (distance > attackRange)
            {
                if (TryThiefSkill(distance, foeTargetingThief: true, behindFoe: behindFoe)) return;
                bool foeSwinging = Foe && Foe.State is EnemyState.Windup or EnemyState.Strike;
                var step = foeSwinging ? Approach.None : Mind.StepIn(Time.timeAsDouble, distance - attackRange, Vigor.Current >= CombatTuning.EnemyDodgeVigor);
                if (step != Approach.None) { QuickStep(step == Approach.In ? dir : (dir + side).normalized); return; }
                Move(dir + side * 0.15f, speed, dt);
            }
            else
            {
                if (TryThiefSkill(distance, foeTargetingThief: true, behindFoe: behindFoe)) return;
                StartAttack(1, false);
            }
        }
        else
        {
            float ring = Spec.PreferredRange + 2.2f;
            var radial = distance > ring + 0.4f ? dir : distance < ring - 0.4f ? -dir : Vector3.zero;
            Move((radial + side * 0.8f).normalized, speed * 0.55f, dt);
        }
    }

    void MoveTowardFlank(Vector3 toFlank, float flankDist, Vector3 dir, Vector3 side, float foeDist, bool behindFoe, float speed, float dt)
    {
        if (flankDist <= 1e-4f) return;
        var moveDir = toFlank / flankDist;
        if (!behindFoe && Foe != null && foeDist < Foe.Radius + Radius + ThiefTuning.FlankOrbitMargin && Vector3.Dot(moveDir, dir) > 0.35f)
            moveDir = (moveDir + side * ThiefTuning.FlankOrbitSideWeight).normalized;
        Move(moveDir, speed, dt);
    }

    bool TryThiefSkill(float foeDistance, bool foeTargetingThief, bool behindFoe)
    {
        FillSkillReadyAt(SkillCatalog.Thief, thiefReadyAt);
        var situation = new ThiefSituation(SkillVigor.Current, int.MaxValue, Time.timeAsDouble, thiefReadyAt,
            foeAlive: FoeAlive, foeDistance: foeDistance, foeClearLine: true,
            foeTargetingThief: foeTargetingThief, behindFoe: behindFoe, hidden: false);
        var decision = ThiefRules.Decide(in situation);
        if (!decision.HasAction) return false;

        int comboIdx = FindRecipeCombo(decision.Recipe);
        return comboIdx >= 0 && StartCombo(comboIdx, 1, false);
    }

    // Moves the companion behind target using SkillRules.BehindSpot and arena.Inside/Clamp (matching ArenaPlayer.BlinkBehind).
    void BlinkBehindFoe(ArenaEnemy target)
    {
        var (bx, bz) = SkillRules.BehindSpot(target.transform.position.x, target.transform.position.z, target.Facing.x, target.Facing.z, target.Radius);
        var dest = arena.OnGround(bx, bz);
        if (!arena.Inside(dest, Radius))
            dest = arena.Clamp(dest, Radius, target.transform.position);
        var toTarget = target.transform.position - dest;
        toTarget.y = 0f;
        var fallback = toTarget.sqrMagnitude > 1e-6f ? -toTarget.normalized : Facing;
        foreach (var e in arena.Enemies)
        {
            if (!e || e == this || !e.Alive) continue;
            var d = dest - e.transform.position;
            d.y = 0f;
            float min = Radius + e.Radius;
            if (d.sqrMagnitude < min * min)
            {
                var pushDir = d.sqrMagnitude > 1e-6f ? d.normalized : fallback;
                dest += pushDir * (min - d.magnitude);
            }
        }
        if (!arena.Inside(dest, Radius))
            dest = arena.Clamp(dest, Radius, target.transform.position);
        transform.position = arena.OnGround(dest);
        var look = target.transform.position - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 1e-6f) yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
    }

    // Companion Healer AI: decides among its 5 skills via Core's HealerRules.Decide and stays safely behind the fighters.
    void EngageHealer(ArenaPlayer player, float dt)
    {
        ReleaseToken();
        if (Passive || Statuses.Stunned || Seated) return; // seated: no heals until it rises (TickRestSit)

        ArenaEnemy closestEnemy = null, clearEnemy = null, focus = PlayerFocus;
        float closestDist = float.PositiveInfinity, clearDist = float.PositiveInfinity;
        for (int i = 0; i < arena.Enemies.Count; i++)
        {
            var e = arena.Enemies[i];
            if (!e || !e.Alive || e.Ally || e.Dueling || e.Dormant || (e.Spec.IsPrey && !e.IsHostilePrey)) continue;
            if (AllyTierOf(e, focus) == AllyTargetRules.None) continue; // no part of this fight: like the others, it follows the player
            float d = FlatDistance(transform.position, e.transform.position);
            if (d < closestDist) { closestDist = d; closestEnemy = e; }
            if (d < clearDist && arena.HasClearSight(transform.position, e.transform.position))
            {
                clearDist = d;
                clearEnemy = e;
            }
        }

        if (Time.time >= cooldownUntil
            && (TryHealerAction(player, clearEnemy, clearEnemy ? clearDist : closestDist, clearEnemy != null)
                || TryHealerBasic(clearEnemy, clearDist)))
            return;

        if (!closestEnemy)
        {
            if (!player || !player.Alive) return;
            var toFollow = player.transform.position - transform.position;
            toFollow.y = 0;
            float followDist = toFollow.magnitude;
            bool clearPlayer = arena.HasClearLine(transform.position, player.transform.position);
            var followDir = FlowOrDirectDir(toFollow, followDist, null, clearPlayer, out bool hasFlowStep);
            if (!clearPlayer && arena.Cave != null && !hasFlowStep && followDist > CaveTuningGame.CompanionRescueDistance)
            {
                var rescue = arena.Clamp(player.transform.position - player.Forward * 1.2f, Radius);
                PlaceAt(rescue, player.Yaw);
                return;
            }
            if (SitBesideResting(player, followDist)) return;
            Turn(followDir, 360, dt);
            float followSpeed = CompanionFollowSpeed(player, followDist);
            if (followDist > (player.Resting ? RestGatherRadius : AllyTuning.FollowDistance)) Move(followDir, followSpeed, dt);
            return;
        }

        var toEnemy = closestEnemy.transform.position - transform.position;
        toEnemy.y = 0;
        float dist = toEnemy.magnitude;
        var toEnemyDir = dist > 1e-4f ? toEnemy / dist : Facing;
        float speed = MoveSpeed;

        // Back away if an enemy closes within RetreatRange, quick-stepping when rushed and sliding along walls when cornered.
        if (dist < HealerTuning.RetreatRange)
        {
            Turn(toEnemy, 360, dt);
            var away = -toEnemyDir;
            if (!arena.Inside(transform.position + away * 1.5f, Radius))
            {
                var sideDir = Quaternion.Euler(0, 90 * strafe, 0) * away;
                away = arena.Inside(transform.position + sideDir * 1.5f, Radius) ? sideDir : -sideDir;
            }
            if (dist < RangedEscapeDistance && Spec.CanDodge && Vigor.Current >= CombatTuning.EnemyDodgeVigor)
            {
                QuickStep(away);
                return;
            }
            Move(away, speed, dt);
            return;
        }

        // Stay behind the fighters at PreferredRange (around 8 m from the nearest enemy) and follow the group.
        Vector3 anchorSum = Vector3.zero;
        int anchorCount = 0;
        if (player && player.Alive)
        {
            anchorSum += new Vector3(player.transform.position.x, 0, player.transform.position.z);
            anchorCount++;
        }
        for (int i = 0; i < arena.Enemies.Count; i++)
        {
            var e = arena.Enemies[i];
            if (!e || e == this || !e.Alive || !e.Ally) continue;
            if (e.Spec.Duelist is { Class: AdventurerClass.Healer }) continue;
            anchorSum += new Vector3(e.transform.position.x, 0, e.transform.position.z);
            anchorCount++;
        }
        var anchor = anchorCount > 0 ? anchorSum / anchorCount : transform.position;
        var enemyFlat = new Vector3(closestEnemy.transform.position.x, 0, closestEnemy.transform.position.z);
        var behindDir = anchor - enemyFlat;
        behindDir.y = 0;
        float anchorDist = behindDir.magnitude;
        behindDir = anchorDist > 1e-3f ? behindDir / anchorDist : -toEnemyDir;
        float wantFromEnemy = anchorCount > 0
            ? Mathf.Max(HealerTuning.PreferredRange, anchorDist + HealerTuning.BehindOffset)
            : HealerTuning.PreferredRange;
        var desired = arena.Clamp(enemyFlat + behindDir * wantFromEnemy, Radius, anchor);
        var toDesired = desired - transform.position;
        toDesired.y = 0;
        float desiredDist = toDesired.magnitude;
        if (desiredDist > HealerTuning.PositionTolerance)
        {
            bool clearDesired = arena.HasClearLine(transform.position, desired);
            var moveDir = FlowOrDirectPointDir(toDesired, desiredDist, desired, clearDesired);
            Turn(clearEnemy ? clearEnemy.transform.position - transform.position : moveDir, 360, dt);
            Move(moveDir, speed, dt);
        }
        else
        {
            Turn(clearEnemy ? clearEnemy.transform.position - transform.position : toEnemy, 360, dt);
        }
    }

    bool TryHealerAction(ArenaPlayer player, ArenaEnemy clearEnemy, float enemyDist, bool enemyClear)
    {
        var allyList = healerAllyScratch;
        var allyRefs = healerRefScratch; // null entry = arena.Player
        allyList.Clear();
        allyRefs.Clear();
        if (player && player.Alive)
        {
            float d = FlatDistance(transform.position, player.transform.position);
            bool clear = arena.HasClearSight(transform.position, player.transform.position);
            float share = player.MaxHealth > 0f ? player.Health / player.MaxHealth : 0f;
            allyList.Add(new HealerAlly(true, share, d, clear, player.Statuses.Any, player.Barrier.Active,
                player.transform.position.x, player.transform.position.z));
            allyRefs.Add(null);
        }
        for (int i = 0; i < arena.Enemies.Count; i++)
        {
            var e = arena.Enemies[i];
            if (!e || !e.Alive || !e.Ally) continue;
            bool self = e == this;
            float d = self ? 0f : FlatDistance(transform.position, e.transform.position);
            bool clear = self || arena.HasClearSight(transform.position, e.transform.position);
            float share = e.MaxHealth > 0f ? e.Health / e.MaxHealth : 0f;
            allyList.Add(new HealerAlly(true, share, d, clear, e.Statuses.Any, e.Barrier.Active,
                e.transform.position.x, e.transform.position.z));
            allyRefs.Add(e);
        }

        FillSkillReadyAt(SkillCatalog.Healer, healerReadyAt);
        var combos = Spec.Combos;
        var situation = new HealerSituation(Mana.Current, int.MaxValue, Time.timeAsDouble, healerReadyAt,
            allyList, enemyDist, enemyClear, transform.position.x, transform.position.z);
        var decision = HealerRules.Decide(in situation);
        if (!decision.HasAction) return false;

        int comboIdx = -1;
        for (int i = 0; i < combos.Length; i++)
            if (combos[i][0].Recipe == decision.Recipe) { comboIdx = i; break; }
        if (comboIdx < 0) return false;

        if (decision.Kind == HealerActionKind.AllySkill)
        {
            var target = allyRefs[decision.AllyIndex];
            healTarget = target;
            healTargetIsPlayer = target == null;
        }
        else if (decision.Kind == HealerActionKind.GroundSkill)
        {
            healTarget = null;
            healTargetIsPlayer = false;
            healGroundPoint = arena.OnGround(decision.GroundX, decision.GroundZ);
        }
        else
        {
            healTarget = null;
            healTargetIsPlayer = false;
            if (clearEnemy) Foe = clearEnemy;
        }

        if (!StartCombo(comboIdx, 1, false))
        {
            healTarget = null;
            healTargetIsPlayer = false;
            return false;
        }
        return true;
    }

    bool TryHealerBasic(ArenaEnemy clearEnemy, float clearDist)
    {
        if (!clearEnemy || !clearEnemy.Alive) return false;
        var combos = Spec.Combos;
        if (combos.Length < 2 || combos[0][0].Recipe != null || combos[1][0].Recipe != null) return false;
        bool preferCharged = rng.Next(2) == 1;
        int idx = HealerRules.DecideFallbackCombo(Mana.Current, clearDist, true,
            StepReach(combos[0][0]), StepReach(combos[1][0]), combos[1][0].Mana, preferCharged);
        if (idx < 0) return false;

        healTarget = null;
        healTargetIsPlayer = false;
        Foe = clearEnemy;
        if (StartCombo(idx, 1, false)) return true;
        return idx != 0 && StartCombo(0, 1, false);
    }

    bool ShouldCancelSupportCast(ArenaPlayer player)
    {
        if (Attack?.Recipe is not { Shape: SkillShape.Ally } r) return false;
        bool alive = healTargetIsPlayer ? (player && player.Alive) : (healTarget && healTarget.Alive);
        if (!alive) return true;
        bool hasStatus = healTargetIsPlayer ? player.Statuses.Any : healTarget.Statuses.Any;
        if (SkillRules.Heals(r))
        {
            float hp = healTargetIsPlayer ? player.Health : healTarget.Health;
            float maxHp = healTargetIsPlayer ? player.MaxHealth : healTarget.MaxHealth;
            float share = maxHp > 0f ? hp / maxHp : 1f;
            bool stillNeedsCleanse = SkillRules.Cleanses(r) && hasStatus;
            if (share >= HealerTuning.CancelHealLifeShare && !stillNeedsCleanse) return true;
        }
        else if (SkillRules.Cleanses(r))
        {
            bool blessed = healTargetIsPlayer ? player.Buffs.Has(Buff.Bless) : healTarget.Buffs.Has(Buff.Bless);
            if (!hasStatus && blessed) return true;
        }
        return false;
    }

    Vector3 SupportTargetDirection(ArenaPlayer player)
    {
        Vector3 dest = Attack.Recipe is { Shape: SkillShape.Ground } ? landing
            : healTargetIsPlayer && player ? player.transform.position
            : healTarget ? healTarget.transform.position
            : transform.position + Facing;
        var dir = dest - transform.position;
        dir.y = 0;
        return dir.sqrMagnitude > 1e-4f ? dir : Facing;
    }

    void ResolveSupportSkill(ArenaPlayer player, SkillRecipe r)
    {
        float healAmount = 0f;
        if (SkillRules.Heals(r))
        {
            float power = Spec.Duelist != null ? DuelRules.SkillPower(Spec.Duelist.Class) : DuelTuning.HealerSkillPower;
            float baseHeal = SkillRules.HitHeal(power, r);
            if (baseHeal > 0f && Spec.Duelist?.Stats is { } stats)
            {
                bool crit = StatRules.RollCrit(stats, rng);
                healAmount = baseHeal * StatRules.HealFactor(stats, crit);
            }
            else healAmount = baseHeal * Spec.DamageFactor;
        }
        supportBarrier = 0f;
        if (SkillRules.Shields(r))
        {
            // Healing power as a 100 % heal of this caster, without a crit.
            float power = Spec.Duelist != null ? DuelRules.SkillPower(Spec.Duelist.Class) : DuelTuning.HealerSkillPower;
            supportBarrier = SkillRules.BarrierPoints(r, Mana.Max, power * (Spec.Duelist?.Stats is { } s ? StatRules.HealFactor(s) : Spec.DamageFactor));
        }

        if (r.Shape == SkillShape.Ground)
        {
            arena.Fx.AreaBurst(arena.OnGround(landing, 0.05f), r.Radius);
            for (int i = 0; i < arena.Enemies.Count; i++)
            {
                var e = arena.Enemies[i];
                if (!e || !e.Alive || !e.Ally) continue;
                if (FlatDistance(e.transform.position, landing) - e.Radius <= r.Radius)
                    ApplySupportToAlly(e, null, r, healAmount);
            }
            if (player && player.Alive && FlatDistance(player.transform.position, landing) - ArenaPlayer.Radius <= r.Radius)
                ApplySupportToAlly(null, player, r, healAmount);
            return;
        }

        if (healTargetIsPlayer)
        {
            if (player && player.Alive) ApplySupportToAlly(null, player, r, healAmount);
        }
        else if (healTarget && healTarget.Alive)
        {
            ApplySupportToAlly(healTarget, null, r, healAmount);
        }
    }

    float supportBarrier; // points of the barrier the support skill being resolved raises (ResolveSupportSkill)

    void ApplySupportToAlly(ArenaEnemy ally, ArenaPlayer player, SkillRecipe r, float healAmount)
    {
        string skillName = DisplayText.Skill(r);
        Vector3 fxPos = ally ? ally.transform.position : arena.OnGround(player.transform.position);
        if (r.Shape != SkillShape.Ground) arena.Fx.AreaBurst(fxPos + Vector3.up * 0.1f, 0.9f);
        if (SkillRules.Heals(r))
        {
            float gained = ally ? ally.Heal(healAmount) : player.Heal(healAmount);
            arena.Healed(ally, gained);
            arena.Note(ally ? $"{Name} ({skillName}): {ally.Name} +{gained:0.#} vida" : $"{Name} ({skillName}): +{gained:0.#} vida");
        }
        if (supportBarrier > 0f && (ally ? ally.Shield(supportBarrier, r.Duration, Name) : player.Shield(supportBarrier, r.Duration, Name)))
        {
            if (ally) arena.Floating(ally, Loc.T($"barrera {supportBarrier:0}", $"barrier {supportBarrier:0}"), CombatFx.PureTint);
            arena.Note(ally ? $"{Name} ({skillName}): barrera de {supportBarrier:0} en {ally.Name}" : $"{Name} ({skillName}): barrera de {supportBarrier:0}, {r.Duration:0} s");
        }
        if (SkillRules.Cleanses(r))
        {
            Status? removed = ally ? ally.Cleanse() : player.Cleanse();
            if (removed is Status st)
            {
                string tag = $"−{DisplayText.Of(st)}";
                if (ally) arena.Floating(ally, tag, new Color(0.65f, 0.92f, 1f));
                else arena.Floating(player.transform.position + player.Forward * 1.2f + Vector3.up * 0.55f, tag, new Color(0.65f, 0.92f, 1f));
                arena.Note(ally ? $"{Name} ({skillName}): limpia {DisplayText.Of(st)} en {ally.Name}" : $"{Name} ({skillName}): limpia {DisplayText.Of(st)}");
            }
        }
        foreach (var e in r.Effects)
        {
            if (e.Kind != SkillEffectKind.Grant) continue;
            if (ally)
            {
                if (e.Buff == Buff.Bless) ally.Bless();
                else ally.Buffs.Apply(e.Buff);
                arena.Floating(ally, DisplayText.Of(e.Buff), new Color(0.65f, 0.92f, 1f));
                arena.Note($"{Name} ({skillName}): {DisplayText.Of(e.Buff)} {SkillTuning.BuffTime:0} s en {ally.Name}");
            }
            else
            {
                if (e.Buff == Buff.Bless) player.Bless();
                else player.Grant(e.Buff);
                arena.Floating(player.transform.position + player.Forward * 1.2f + Vector3.up * 0.55f, DisplayText.Of(e.Buff), new Color(0.65f, 0.92f, 1f));
                arena.Note($"{Name} ({skillName}): {DisplayText.Of(e.Buff)} {SkillTuning.BuffTime:0} s");
            }
        }
    }

    float FirstReach()
    {
        var combos = Spec.Combos;
        float r = float.MaxValue;
        foreach (var c in combos) if (c[0].Reach > 0) r = Mathf.Min(r, c[0].Reach);
        return r == float.MaxValue ? 1.5f : r * 0.85f;
    }

    void Move(Vector3 dir, float speed, float dt)
    {
        if (dir.sqrMagnitude < 1e-6f) return;
        transform.position += dir.normalized * speed * dt;
    }

    void Turn(Vector3 toward, float degreesPerSecond, float dt)
    {
        if (toward.sqrMagnitude < 1e-6f) return;
        float want = Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg;
        yaw = Mathf.MoveTowardsAngle(yaw, want, degreesPerSecond * dt);
    }

    const float YieldMargin = 0.15f; // metres beyond touching at which a companion notices the player pressing
    const float YieldSpeed = 3f;     // metres per second it steps out of the way

    void Separate(ArenaPlayer player)
    {
        foreach (var o in arena.Enemies)
        {
            if (o == this || !o.Alive) continue;
            var d = transform.position - o.transform.position;
            d.y = 0;
            float min = Radius + o.Radius;
            if (d.sqrMagnitude < min * min)
                transform.position += (d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.right) * (min - d.magnitude) * 0.5f;
        }
        if (State == EnemyState.Strike && Attack != null && Attack.Id == "hop") return; // a slime lands on you
        var p = transform.position - player.transform.position;
        p.y = 0;
        float keep = Radius + ArenaPlayer.Radius;
        // A companion the player presses against gives way: to a free side when there is one, else ahead of the player.
        // The player is never blocked by it (ArenaPlayer), so at a dead end they overlap rather than wedge.
        float near = keep + YieldMargin;
        if (Ally && p.sqrMagnitude < near * near && p.sqrMagnitude > 1e-6f)
        {
            var away = p.normalized;
            var side = new Vector3(-away.z, 0, away.x);
            var step = arena.Inside(transform.position + side * keep, Radius) ? side : arena.Inside(transform.position - side * keep, Radius) ? -side : away;
            transform.position += step * (YieldSpeed * Time.deltaTime);
        }
        if (p.sqrMagnitude < keep * keep && p.sqrMagnitude > 1e-6f) transform.position += p.normalized * (keep - p.magnitude);
    }

    // Wolves of its kind close by, for the live pack Pericia.
    int Packmates()
    {
        int n = 0;
        foreach (var o in arena.Enemies)
            if (o && o != this && o.Alive && !o.Ally && o.Spec.Species == Species.Wolf && FlatDistance(o.transform.position, transform.position) <= EnemyAiTuning.PackRadius) n++;
        return n;
    }

    // The arena tells every enemy what the player visibly did; Core decides the answer, this carries it out after its reaction delay.
    public void See(PlayerMove move)
    {
        if (!Dueling && !Ally && !Foe && !IgnorePlayer && !lostPlayer && !givenUp
            && !(arena.Player && arena.Player.HiddenFrom(FlatDistance(transform.position, arena.Player.transform.position))))
            See(move, arena.Player.transform.position, arena.Player.Forward); // duelists, companions and companion-focused hostiles watch their own foe
    }

    // What a mover at from, facing forward, visibly did (the player, or a duelist's foe).
    public void See(PlayerMove move, Vector3 from, Vector3 forward)
    {
        if (!Alive || Passive || Dormant || State == EnemyState.Spawning) return;
        var toPlayer = from - transform.position;
        toPlayer.y = 0;
        if (Vector3.Angle(Facing, toPlayer) > EnemyAiTuning.SightAngle) return; // only what it sees
        bool inReach = toPlayer.magnitude <= EnemyAiTuning.ReactRange && Vector3.Angle(forward, -toPlayer) <= 45; // coming at its face
        var r = Mind.See(move, Time.timeAsDouble, inReach);

        // A parry readied against the charge: the release starts the real window. A bitten feint leaves it standing there,
        // its answer spent (cooldown included) on a blow that never comes: open to a basic.
        if (State == EnemyState.ParryStance && move is PlayerMove.Heavy or PlayerMove.Feint) stateLength = Mathf.Min(stateLength, StateTime + ParryStanceTime);
        if (r.Read == Habit.Feint && !r.Correct) arena.Note($"{Name} mordió la finta");
        if (r.Response == EnemyResponse.None) return;
        pending = r.Response;
        pendingRead = r.Read;
        pendingAt = Time.time + r.Delay;
    }

    void Respond(EnemyResponse r, ArenaPlayer player, Vector3 toPlayer, float distance)
    {
        var away = toPlayer.sqrMagnitude > 1e-6f ? toPlayer.normalized : Facing;
        switch (r)
        {
            case EnemyResponse.Guard:
                Enter(EnemyState.Block, BlockTime);
                if (Foe) Foe.See(PlayerMove.Guard, transform.position, Facing); // its foe reads a turtle as the player's
                break;
            case EnemyResponse.Sidestep:
            case EnemyResponse.StepBack:
                if (Vigor.Current < CombatTuning.EnemyDodgeVigor) return;
                QuickStep(r == EnemyResponse.StepBack ? -away : Quaternion.Euler(0, rng.Next(2) == 0 ? 90 : -90, 0) * away);
                break;
            case EnemyResponse.Parry:
                Enter(EnemyState.ParryStance, (Dueling || Foe != null || player.Current == ArenaPlayer.Action.Charge) ? ChargeParryHold : ParryStanceTime);
                glint.Warn(body.WeaponPoint, CombatStar.ParryBlue, CombatStar.BigSize * 0.7f, stateLength);
                break;
            case EnemyResponse.Strike:
                if (!HasClearLineToFoe() || distance > Spec.PreferredRange + 1.2f || Spec.Shoots || Mood != VigorMood.Fight) return;
                int crush = pendingRead == Habit.Turtle ? System.Array.FindIndex(Spec.Combos, c => c[0].GuardCrush && c[0].Damage > 0) : -1;
                StartCombo(crush >= 0 ? crush : NextCombo(damageOnly: true), 0.6f, true);
                break;
        }
    }

    // ---------- Attacking ----------

    bool StartAttack(float windupFactor, bool free, bool damageOnly = false) => StartCombo(NextCombo(damageOnly), windupFactor, free);

    // A skilled duelist picks an eligible skill with SkillChance, else falls back to its basic choices;
    // an unskilled duelist chooses basics/heavy (EnemyMind.ChooseCombo); a shaman prefers skills and charged bolt.
    int NextCombo(bool damageOnly = false)
    {
        if (Spec.Duelist is { Skilled: true })
        {
            if (IsCompanionKnight || IsCompanionThief)
                return Mind.ChooseCombo(Spec.Combos, BasicComboCount());
            float distance = FoeDistance();
            int skill = ChooseSkilledCombo(distance, backDashOnly: false, damageOnly: damageOnly);
            if (skill >= 0) return skill;
            if (Spec.Weapon == GoblinWeapon.Focus) return FocusFallback(distance, BasicComboCount());
            return Mind.ChooseCombo(Spec.Combos, BasicComboCount());
        }
        if (Dueling) return Mind.ChooseCombo(Spec.Combos);
        if (Spec.Weapon != GoblinWeapon.Focus) return rng.Next(Spec.Combos.Length);
        return FocusFallback(FoeDistance(), Spec.Combos.Length);
    }

    int BasicComboCount()
    {
        int n = 0;
        foreach (var c in Spec.Combos) { if (c[0].Recipe != null) break; n++; }
        return n;
    }

    int FocusFallback(float distance, int limit)
    {
        var preferred = new System.Collections.Generic.List<int>(limit);
        for (int i = 1; i < limit; i++)
            if (ComboReady(i, distance)) preferred.Add(i);
        if (preferred.Count > 0) return preferred[rng.Next(preferred.Count)];
        return ComboReady(0, distance) ? 0 : -1;
    }

    int ChooseSkilledCombo(float distance, bool backDashOnly, bool allowClose = false, bool damageOnly = false)
    {
        var eligible = new System.Collections.Generic.List<int>();
        for (int i = 0; i < Spec.Combos.Length; i++)
        {
            var step = Spec.Combos[i][0];
            if (step.Recipe == null) continue;
            if (damageOnly && step.Damage <= 0) continue;
            if (backDashOnly && step.Dash >= 0 && !(allowClose && step.Recipe.Shape is SkillShape.Melee or SkillShape.Cone or SkillShape.Area)) continue;
            if (ComboReady(i, distance)) eligible.Add(i);
        }
        if (eligible.Count == 0 || rng.NextDouble() >= DuelTuning.SkillChance) return -1;
        return eligible[rng.Next(eligible.Count)];
    }

    bool TryForwardDashSkill(float distance)
    {
        for (int i = 0; i < Spec.Combos.Length; i++)
        {
            var step = Spec.Combos[i][0];
            if (step.Recipe != null && step.Dash > 0 && ComboReady(i, distance) && StartCombo(i, 1, false)) return true;
        }
        return false;
    }

    bool TryApproachSkill(float distance, bool backDashOnly, bool allowClose = false)
    {
        if (Time.time < skillCheckAt) return false;
        skillCheckAt = Time.time + (float)DuelTuning.StepInCheckSeconds;
        int skill = ChooseSkilledCombo(distance, backDashOnly, allowClose);
        return skill >= 0 && StartCombo(skill, 1, false);
    }

    float FoeDistance()
    {
        var d = FoePosition - transform.position;
        d.y = 0;
        return d.magnitude;
    }

    float RangeFactorFor(EnemyAttack a) => a != null && a.Recipe != null && passives != null ? passives.SkillRangeFactor : 1;
    float StepReach(EnemyAttack a) => a == null ? 0 : a.Reach * RangeFactorFor(a);
    float PrepFactorFor(EnemyAttack a) => a != null && a.Recipe != null && passives != null ? passives.SkillPrepFactor : 1;

    bool ComboReady(int i, float distance)
    {
        var step = Spec.Combos[i][0];
        if (!Afford(step) || (comboReadyAt != null && Time.timeAsDouble < comboReadyAt[i])) return false;
        float lifeShare = MaxHealth > 0f ? Health / MaxHealth : 0f;
        return step.Recipe != null ? DuelRules.SkillEligible(step, distance, Buffs, RangeFactorFor(step), lifeShare, Barrier.Active) : distance <= step.Reach;
    }

    // A sidestep, a step back or a duelist's step in: DodgeDistance along dir, for its vigor; its foe sees it.
    void QuickStep(Vector3 dir)
    {
        // It knows where the wall is: a step that would end against it turns along it instead.
        if (!arena.Inside(transform.position + dir * DodgeDistance, Radius))
        {
            var along = Quaternion.Euler(0, 90, 0) * dir;
            if (!arena.Inside(transform.position + along * DodgeDistance, Radius)) along = -along;
            if (arena.Inside(transform.position + along * DodgeDistance, Radius)) dir = along;
        }
        Vigor.Spend(CombatTuning.EnemyDodgeVigor, Time.timeAsDouble);
        dodgeVelocity = dir * (DodgeDistance / DodgeTime);
        Enter(EnemyState.Dodge, DodgeTime);
        body.Dash(dir, DodgeTime);
        if (Foe) Foe.See(PlayerMove.Dash, transform.position, Facing);
    }

    bool Afford(EnemyAttack a)
    {
        if (Vigor.Current < CombatRules.EnemyVigorCost(a) || SkillVigor.Current < a.VigorCost || Mana.Current < a.Mana || Ki.Current < a.KiCost) return false;
        if (a.LifeShare > 0f)
        {
            float lifeCost = MaxHealth * a.LifeShare;
            if (Health <= lifeCost) return false;
            if (Ally && Health / Mathf.Max(1e-4f, MaxHealth) <= DuelTuning.WarlockBloodPriceMinLifeShare) return false;
        }
        return true;
    }

    void StartCharge()
    {
        combo = new[] { EnemyCatalog.ShieldCharge };
        comboIndex = -1;
        Step = 0;
        if (NeedsToken && !HasToken) HasToken = arena.TakeToken(this, true);
        arena.Note($"{Name} carga con el escudo");
        BeginStep(1);
    }

    bool Rushes => Attack.Id is "lunge" or "tusk_charge" || Attack == EnemyCatalog.ShieldCharge; // a strike that carries the body forward
    bool IsGroundCast => Attack != null && Attack.Recipe is { Shape: SkillShape.Ground };
    bool TracksFoe => Attack != null && (Attack.Id == "hop" || (IsGroundCast && !IsSupportAttack(Attack)));
    bool NonDamagingSkill => Attack != null && (Attack.Grants != null || Attack.Provoke > 0 || IsSupportAttack(Attack) || SkillRules.Shields(Attack.Recipe)) && Attack.Damage <= 0;
    // Nobody stops to strike: a melee wind-up keeps closing on its target. Casts, shots, rushes, the slime's hop and marked
    // ground slams stay rooted.
    bool MovesInWindup => Attack != null && Attack.Id != "hop" && !Rushes && !(Attack.Radius > 0 && Attack.Recipe == null) && !Attack.Ranged && Attack.Dash == 0 && Attack.Mana <= 0
        && !NonDamagingSkill
        && Attack.Recipe is not { Shape: SkillShape.Shot or SkillShape.Ground or SkillShape.Line or SkillShape.Self };

    // Its shield is down: winding up, striking or recovering (the charge keeps it up until the run ends), flinching or staggered.
    bool Open => State is EnemyState.Flinch or EnemyState.Stagger or EnemyState.Recover || Downed
        || ((State is EnemyState.Windup or EnemyState.Strike) && Attack != EnemyCatalog.ShieldCharge);

    // False when it has no combo, not enough vigor/mana, or on cooldown (or out of reach for a caster's chosen spell).
    bool StartCombo(int index, float windupFactor, bool free)
    {
        var combos = Spec.Combos;
        if (combos.Length == 0 || index < 0) return false;
        index = Mathf.Clamp(index, 0, combos.Length - 1);
        var chosen = combos[index];
        if (!Afford(chosen[0])) return false;
        if (comboReadyAt != null && Time.timeAsDouble < comboReadyAt[index]) return false;
        if (!free && Spec.Weapon == GoblinWeapon.Focus && !IsSupportAttack(chosen[0]) && FoeDistance() > StepReach(chosen[0])) return false;
        combo = chosen;
        comboIndex = index;
        Step = 0;
        skillUse = null;
        if (chosen[0].Recipe is SkillRecipe recipe)
        {
            if (passives != null)
            {
                skillUse = passives.BeginSkill(recipe, rng);
                if (skillUse.Overcharged) arena.Floating(this, Loc.T("¡sobrecarga!", "overcharge!"), new Color(1f, 0.85f, 0.3f));
                if (skillUse.ExtraProjectiles > 0) combo = ExtendShots(chosen, recipe, skillUse.TakeExtraProjectile());
            }
            arena.Note($"{Name} usa {DisplayText.Skill(recipe)}");
        }
        if (comboReadyAt != null && chosen[0].Cooldown > 0) comboReadyAt[index] = Time.timeAsDouble + chosen[0].Cooldown;
        if (free && NeedsToken && !HasToken) HasToken = arena.TakeToken(this, true);
        BeginStep(windupFactor);
        return true;
    }

    static EnemyAttack[] ExtendShots(EnemyAttack[] chosen, SkillRecipe recipe, int extra)
    {
        var extended = new EnemyAttack[chosen.Length + extra];
        System.Array.Copy(chosen, extended, chosen.Length);
        var last = chosen[chosen.Length - 1];
        extended[chosen.Length - 1] = CloneStep(last, recovery: ShamanTuning.StepRecovery);
        for (int i = 0; i < extra; i++)
            extended[chosen.Length + i] = CloneStep(last, windup: recipe.Interval,
                recovery: i == extra - 1 ? ShamanTuning.CastRecovery : ShamanTuning.StepRecovery,
                mana: 0, vigorCost: 0, cooldown: 0, dash: 0);
        return extended;
    }

    static EnemyAttack CloneStep(EnemyAttack s, float? windup = null, float? recovery = null, float? mana = null, float? vigorCost = null, float? cooldown = null, float? dash = null) =>
        new EnemyAttack
        {
            Id = s.Id, Recipe = s.Recipe,
            Windup = windup ?? s.Windup, Active = s.Active, Recovery = recovery ?? s.Recovery,
            Damage = s.Damage, Reach = s.Reach, Radius = s.Radius,
            Heavy = s.Heavy, Unblockable = s.Unblockable, Ranged = s.Ranged, GuardCrush = s.GuardCrush, Knockback = s.Knockback,
            Body = s.Body, Spell = s.Spell, Arc = s.Arc, Inflicts = s.Inflicts, BleedFromBehind = s.BleedFromBehind, Interrupts = s.Interrupts,
            Mana = mana ?? s.Mana, VigorCost = vigorCost ?? s.VigorCost, KiCost = s.KiCost, KiGain = s.KiGain, Cooldown = cooldown ?? s.Cooldown,
            Power = s.Power, ForcedPush = s.ForcedPush, Dash = dash ?? s.Dash, Grants = s.Grants, Arrows = s.Arrows, Angle = s.Angle, Stun = s.Stun, Slow = s.Slow, Provoke = s.Provoke, BackBonus = s.BackBonus, Drain = s.Drain, LifeShare = s.LifeShare,
        };

    void BeginStep(float windupFactor)
    {
        Attack = combo[Step];
        if (Ally && Attack.Damage > 0) lastCombatNoiseAt = Time.time;
        float cost = CombatRules.EnemyVigorCost(Attack);
        if (cost > 0) Vigor.Spend(cost, Time.timeAsDouble); // a free shot or recipe skill does not hold back stamina regeneration
        if (Attack.VigorCost > 0) SkillVigor.Spend(Attack.VigorCost, Time.timeAsDouble);
        if (Attack.Mana > 0) Mana.Spend(Attack.Mana, Time.timeAsDouble);
        if (Attack.KiCost > 0) Ki.Spend(Attack.KiCost, Time.timeAsDouble);
        else if (Spec.UsesKi && Attack.Recipe is { Resource: SkillResource.Ki }) Ki.RecordCombat(Time.timeAsDouble);
        if (Step == 0)
        {
            castLifePaid = 0f;
            if (Attack.LifeShare > 0f)
            {
                float lifeCost = MaxHealth * Attack.LifeShare;
                if (Health > lifeCost)
                {
                    Health -= lifeCost;
                    castLifePaid = lifeCost;
                }
            }
        }
        float windup = Mathf.Max(0.15f, (Attack.Windup * Spec.WindupFactor + Spec.WindupShift) * PrepFactorFor(Attack) / Buffs.AttackSpeedFactor / Statuses.AttackSpeedFactor) * windupFactor;
        Enter(EnemyState.Windup, windup);
        body.Cast(Attack, windup, Attack.Active + RecoveryTime);
        // Self-buffs and non-damaging provokes are not strikes at the foe; a shot is seen as it leaves (Strike), not on the draw.
        // Enemy heavies are committed swings (never feinted), so send PlayerMove.Heavy so allies and duelists of all Pericia bands react.
        if (Foe && !Attack.Ranged && !NonDamagingSkill) Foe.See(Attack.Heavy ? PlayerMove.Heavy : PlayerMove.Basic, transform.position, Facing);
        hitDone = false;
        dashDone = false;
        warned = false;
        var toFoe = FoePosition - transform.position;
        toFoe.y = 0;
        var toFoeDir = toFoe.sqrMagnitude > 1e-4f ? toFoe.normalized : Facing;
        if (Attack.Dash != 0)
        {
            lungeFrom = transform.position;
            float dist = Attack.Dash > 0 ? Mathf.Min(Attack.Dash, Mathf.Max(0, toFoe.magnitude - StepReach(Attack))) : -Attack.Dash;
            lungeTo = arena.Clamp(transform.position + (Attack.Dash > 0 ? toFoeDir : -toFoeDir) * dist, Radius, transform.position);
            var travel = lungeTo - lungeFrom;
            travel.y = 0;
            if (travel.sqrMagnitude > MinDashClipTravel * MinDashClipTravel) body.Dash(travel, windup); // MoveAlong covers it over the wind-up
            if (Attack.Recipe != null) arena.Fx.SpeedLines(lungeFrom, travel, travel.magnitude);
        }
        bool supportGround = IsSupportAttack(Attack) && IsGroundCast;
        if (supportGround && Step == 0) landing = healGroundPoint;
        if (TracksFoe && Step == 0)
        {
            float d = Mathf.Min(toFoe.magnitude, StepReach(Attack));
            landing = arena.OnGround(transform.position + toFoeDir * d);
        }
        bool area = Attack.Radius > 0;
        // A plain heavy gets no marker: the player learns it from the wind-up. A guard-crushing one keeps its orange ring.
        if (area || Attack.GuardCrush || Attack.Unblockable)
        {
            var c = IsSupportAttack(Attack) ? HealMarkerColor : Attack.Unblockable ? CombatFx.RedWarn : Attack.GuardCrush ? CombatFx.HeavyWarn : CombatFx.Warn;
            CombatFx.Tint(marker, c);
            marker.gameObject.SetActive(true);
            marker.localScale = Vector3.one * (area ? Attack.Radius : 1.1f) / transform.localScale.x;
            PlaceMarker(TracksFoe || supportGround ? landing : AreaCentre());
        }
        if (Attack.Unblockable) body.Glow(CombatFx.RedWarn);
    }

    void MoveAlong(Vector3 to, float t, bool easeOut = false)
    {
        var p = Vector3.Lerp(lungeFrom, to, easeOut ? 1 - (1 - t) * (1 - t) : t);
        transform.position = arena.OnGround(p);
    }

    void Windup(ArenaPlayer player, Vector3 toPlayer, float dt)
    {
        if (Attack != null && Attack.Ranged && !Ally && !Dueling && !Foe && player
            && player.HiddenFrom(FlatDistance(transform.position, player.transform.position)))
        {
            RefundCast();
            Interrupt();
            Enter(EnemyState.Engage, 0);
            return;
        }
        bool supportCast = IsSupportAttack(Attack);
        if (supportCast && ShouldCancelSupportCast(player))
        {
            RefundCast();
            Interrupt();
            Enter(EnemyState.Engage, 0);
            return;
        }
        float left = stateLength - StateTime;
        // Turning slows down while winding up: a step to the side can beat a slow blow.
        Turn(supportCast ? SupportTargetDirection(player) : toPlayer, Spec.IsBoss ? 120 : Spec.Species == Species.Wolf ? 250 : 220, dt);
        if (Attack is { Cast: true } && Attack.Dash == 0 && !Passive && !Statuses.Stunned && FoeAlive && passives != null)
        {
            float open = passives.OpenChannelFactor;
            if (open > 0)
            {
                float distance = toPlayer.magnitude;
                var (dir, side) = MovementBasis(toPlayer, distance);
                if (Spec.Shoots) MoveShooter(dir, side, distance, MoveSpeed * open, dt);
            }
        }
        if (Attack.Dash != 0 && !dashDone)
        {
            if (Attack.Dash > 0 && toPlayer.magnitude <= StepReach(Attack)) dashDone = true;
            else MoveAlong(lungeTo, Mathf.Clamp01(StateTime / stateLength));
        }
        if (MovesInWindup && FoeAlive && dt > 0)
        {
            float distance = toPlayer.magnitude;
            float stop = Mathf.Max(Radius + FoeRadius, StepReach(Attack) - WindupMargin);
            if (distance > stop)
            {
                var moveDir = FlowOrDirectDir(toPlayer, distance, Foe, HasClearLineToFoe(), out _);
                Move(moveDir, Mathf.Min(MoveSpeed * (Spec.Duelist != null ? 1 : WindupMoveFactor), (distance - stop) / dt), dt);
            }
        }
        if (TracksFoe)
        {
            // Step 0 tracks the foe until the last moment, then locks; later steps (feather_downpour) keep that locked spot.
            if (Step == 0 && left > GlintBefore)
            {
                float d = Mathf.Min(toPlayer.magnitude, StepReach(Attack));
                landing = arena.OnGround(transform.position + (toPlayer.sqrMagnitude > 1e-4f ? toPlayer.normalized : Facing) * d);
            }
            PlaceMarker(landing);
        }
        else if (marker.gameObject.activeSelf) PlaceMarker(supportCast && IsGroundCast ? landing : AreaCentre());
        if (!warned) WarnOfBlow(Rushes || Attack.Id == "hop" ? left + Attack.Active : left, supportCast);
        if (StateTime >= stateLength) BeginStrike(player);
    }

    float BlowDamage()
    {
        float d = Attack.Damage * Spec.DamageFactor * Buffs.DamageFactor * Statuses.DamageFactor;
        if (Spec.IsBoss) d *= BossPhase.DamageFactor;
        if (EliteAffixRules.Has(Affixes, EliteAffix.Frenzied)) d *= EliteAffixTuning.FrenziedDamageFactor;
        if (!Ally) d *= DungeonModifierRules.EnemyDamageMultiplier(arena.OutingPlan?.Modifiers);
        if (passives != null && Attack.Cast) d *= passives.ConcentrationFactor(Time.timeAsDouble);
        if (skillUse != null && Attack.Recipe != null) d *= skillUse.OverchargeFactor;
        return d;
    }

    void BeginStrike(ArenaPlayer player)
    {
        Enter(EnemyState.Strike, Attack.Active);
        if (Step == 0) castLifePaid = 0f;
        if (Step == 0 && Attack.Recipe != null) SkillsUsed++;
        if (IsSupportAttack(Attack))
        {
            hitDone = true;
            SkillFx(player);
            ResolveSupportSkill(player, Attack.Recipe);
            arena.Fx.Whoosh(1f);
            return;
        }
        if (Attack.Recipe != null && !Attack.Recipe.Has(SkillEffectKind.BlinkBehind)) SkillFx(player); // a blink shows its strike where it lands
        lungeFrom = transform.position;
        float rush = Attack.Reach;
        if (Attack == EnemyCatalog.ShieldCharge)
        {
            // To where the target stands now and a little past, at a steady pace: a shorter run ends sooner.
            var d = FoePosition - transform.position;
            d.y = 0;
            rush = Mathf.Min(Attack.Reach, d.magnitude + ChargeOvershoot);
            stateLength = Attack.Active * rush / Attack.Reach;
        }
        lungeTo = Attack.Id == "hop" ? landing : Rushes ? transform.position + Facing * rush : transform.position;
        float damage = BlowDamage();
        if (Attack.Grants != null)
        {
            foreach (var b in Attack.Grants)
            {
                Buffs.Apply(b);
                arena.Floating(this, DisplayText.Of(b), new Color(0.55f, 0.85f, 1f));
            }
        }
        // Its own barrier (Barrera de Mago): the share of its max mana.
        if (Attack.Recipe is { Shape: SkillShape.Self } own && SkillRules.Shields(own)
            && Shield(SkillRules.BarrierPoints(own, Mana.Max, 0f), own.Duration, Name))
            arena.Floating(this, DisplayText.Skill(own), CombatFx.PureTint);
        if (Foe && Attack.Heavy) Foe.See(PlayerMove.Heavy, transform.position, Facing);
        if (Attack.Ranged)
        {
            bool playerHidden = !Ally && !Dueling && !Foe && player
                && player.HiddenFrom(FlatDistance(transform.position, player.transform.position));
            if (!FoeAlive || playerHidden)
            {
                Finish();
                return;
            }
            if (Foe) Foe.See(PlayerMove.Shot, transform.position, Facing);
            var from = body.WeaponPoint.position;
            var target = FoePosition + Vector3.up * (Foe ? Foe.Height * 0.5f : 0.45f);
            if (Attack.Arrows > 1)
            {
                foreach (float angle in SkillRules.FanAngles(Attack.Arrows, Attack.Angle))
                    Projectile.Fire(arena, this, Attack, damage, from, from + Quaternion.AngleAxis(angle, Vector3.up) * (target - from));
            }
            else Projectile.Fire(arena, this, Attack, damage, from, target);
            hitDone = true;
            arena.Fx.Whoosh(1.5f);
        }
        else if (Attack.Id != "hop" && !Rushes)
        {
            hitDone = true;
            if (IsGroundCast)
            {
                if (Attack.Recipe?.Element == Element.Dark)
                {
                    if (Step == 0) arena.Fx.GroundPool(landing, Attack.Radius, Attack.Recipe.Hits * Attack.Recipe.Interval, CombatFx.DarkTint);
                }
                else arena.Fx.AreaBurst(landing + Vector3.up * 0.05f, Attack.Radius);
            }
            if (Attack.Recipe is { Shape: SkillShape.Line, Resource: SkillResource.Ki } kiLine)
                arena.Fx.FistRay(transform.position, Facing, StepReach(Attack), kiLine.Radius);
            else if (Attack.Recipe is { Shape: SkillShape.Area } && Attack.Slow > 0f)
                arena.Fx.Dust(transform.position, 12);
            if (Attack.Provoke > 0) ProvokeArea();
            if (Attack.Recipe != null && Attack.Recipe.Has(SkillEffectKind.BlinkBehind) && Foe && Foe.Alive)
            {
                arena.Fx.BlinkPuff(transform.position);
                BlinkBehindFoe(Foe);
                arena.Fx.BlinkPuff(transform.position);
                SkillFx(player);
            }
            arena.Fx.Whoosh(Attack.Heavy ? 0.7f : 1f);
            if (!NonDamagingSkill) Land(player, damage); // last: a parry may interrupt it
        }
    }

    // This step's effect (CombatFx.SkillStrike), the same call the player's skills make.
    void SkillFx(ArenaPlayer player)
    {
        var r = Attack.Recipe;
        var target = r.Shape == SkillShape.Ally
            ? (healTargetIsPlayer && player ? player.transform.position : healTarget ? healTarget.transform.position : transform.position)
            : IsGroundCast ? landing : FoePosition;
        arena.Fx.SkillStrike(r, Step, transform.position, Facing, StepReach(Attack), target);
    }

    void ProvokeArea()
    {
        arena.Fx.AreaBurst(transform.position + Vector3.up * 0.05f, Attack.Radius);
        if (!Ally || Dueling) return;
        foreach (var e in arena.Enemies)
        {
            if (!e || !e.Alive || e.Ally || e.Dormant || (e.Spec.IsPrey && !e.IsHostilePrey)) continue;
            if (FlatDistance(transform.position, e.transform.position) - e.Radius <= Attack.Radius
                && arena.HasClearSight(transform.position, e.transform.position)) // a wall stops the challenge
                e.Provoke(this, Attack.Provoke, passives?.CommandSeconds ?? 0f);
        }
    }

    void Strike(ArenaPlayer player, Vector3 toPlayer, float distance, float dt)
    {
        float t = Mathf.Clamp01(StateTime / stateLength);
        if (Attack.Id == "hop" || Rushes)
        {
            MoveAlong(lungeTo, t, Attack.Id == "lunge");
            if (Rushes && !hitDone && distance < Radius + FoeRadius + 0.45f)
            {
                hitDone = true;
                Land(player, BlowDamage());
                if (State != EnemyState.Strike) return; // parried
            }
        }
        if (StateTime < stateLength) return;
        if (Attack.Id == "hop")
        {
            arena.Fx.Dust(transform.position, 8);
            Land(player, BlowDamage());
            if (State != EnemyState.Strike) return;
        }
        HideTelegraph();
        body.Glow(null);
        Enter(EnemyState.Recover, RecoveryTime);
    }

    float RecoveryTime => Attack.Recovery / Statuses.AttackSpeedFactor; // chilled: slower to strike and slower to be ready again

    Vector3 AreaCentre() => Attack.Recipe is { Shape: SkillShape.Area } ? transform.position
        : Attack.Radius > 0 && Attack.Id != "hop"
        ? transform.position + Facing * Mathf.Max(0, StepReach(Attack) - Attack.Radius)
        : transform.position + Facing * Mathf.Min(StepReach(Attack), 1.2f);

    void PlaceMarker(Vector3 at) => marker.position = arena.OnGround(at, 0.03f);

    void RecordKiFromHit()
    {
        if (!Spec.UsesKi) return;
        float gain = Attack.Recipe != null
            ? Attack.KiGain
            : (Attack.Heavy ? CombatTuning.KiPerHeavy : CombatTuning.KiPerBasic);
        if (gain > 0f) Ki.Gain(gain, Time.timeAsDouble);
    }

    bool AttackReaches(Vector3 targetPos, float targetRadius)
    {
        targetPos.y = 0;
        if (Attack.Recipe is { Shape: SkillShape.Line } line)
        {
            var d = targetPos - transform.position;
            return SkillRules.ReachesLine(line, d.x, d.z, Facing.x, Facing.z, targetRadius, RangeFactorFor(Attack));
        }
        if (Attack.Radius > 0)
        {
            var centre = Attack.Id == "hop" || Attack.Recipe is { Shape: SkillShape.Area } ? transform.position : IsGroundCast ? landing : AreaCentre();
            centre.y = 0;
            return Vector3.Distance(centre, targetPos) <= Attack.Radius + targetRadius;
        }
        var diff = targetPos - transform.position;
        diff.y = 0;
        float halfAngle = Attack.Recipe is { Shape: SkillShape.Cone } cone ? cone.Angle * 0.5f : 50;
        return diff.magnitude <= StepReach(Attack) + targetRadius && (diff.magnitude < Radius + 0.6f || Vector3.Angle(Facing, diff) < halfAngle);
    }

    // Whether the blow reaches the player: a line along Facing, an area around its centre, or a cone ahead within reach.
    void Land(ArenaPlayer player, float damage)
    {
        if (Attack.Damage <= 0 && !Attack.Knockback && Attack.ForcedPush <= 0 && Attack.Inflicts == null && Attack.Stun <= 0 && Attack.Slow <= 0 && !Attack.Interrupts) return;
        // Companion multi-target skills (Line, Area, Cone, Ground) hit every living hostile in their shape.
        if (Ally && !Dueling && Attack.Recipe is { Shape: SkillShape.Line or SkillShape.Area or SkillShape.Cone or SkillShape.Ground })
        {
            float push = Attack.Knockback ? CombatRules.EnemyPush(Spec, Attack) : 0f;
            foreach (var e in arena.Enemies.ToArray())
            {
                if (!e || !e.Alive || e.Ally || e.Dueling || e.Dormant || (e.Spec.IsPrey && !e.IsHostilePrey)) continue;
                if (!AttackReaches(e.transform.position, e.Radius)) continue;
                if (e.TakeBlow(BlowOf(Attack, damage, CritMultiplier, Spec.ElementOf(Attack)), transform.position, false, push: push, by: this, stun: Attack.Stun, forcedPush: Attack.ForcedPush, slow: Attack.Slow))
                {
                    RecordKiFromHit();
                    ApplySkillHitExtras(e);
                }
            }
            return;
        }
        if (!AttackReaches(FoePosition, FoeRadius)) return;
        if (Dueling || Ally || Foe)
        {
            if (Foe && (Dueling || Foe.Ally != Ally))
            {
                if (IsCompanionThief && Attack.Recipe != null && Attack.BackBonus > 0f)
                {
                    bool behind = SkillRules.IsBehind(
                        Foe.transform.position.x, Foe.transform.position.z, Foe.Facing.x, Foe.Facing.z,
                        transform.position.x, transform.position.z);
                    float boosted = ThiefRules.HitDamage(Attack, damage, behind);
                    if (boosted > damage)
                    {
                        damage = boosted;
                        arena.Note($"{Name}: por la espalda");
                    }
                }
                if (Foe.TakeBlow(BlowOf(Attack, damage, CritMultiplier, Spec.ElementOf(Attack)), transform.position, false, push: Attack.Knockback ? CombatRules.EnemyPush(Spec, Attack) : 0, by: this, stun: Attack.Stun, forcedPush: Attack.ForcedPush, slow: Attack.Slow))
                {
                    RecordKiFromHit();
                    ApplySkillHitExtras(Foe);
                }
            }
            return;
        }
        if (IgnorePlayer) return;
        var result = player.ReceiveAttack(this, Attack, damage, false, transform.position, Spec.ElementOf(Attack));
        if (result == DefenceResult.Hit) arena.Fx.Impact(player.transform.position + Vector3.up * 0.5f, -Facing, Attack.Heavy, false, Spec.Element);
    }

    void ApplySkillHitExtras(ArenaEnemy target)
    {
        if (Attack == null) return;
        if (Attack.Drain > 0f && Alive && target.LastDamageTaken > 0f)
        {
            float healed = Heal(SkillRules.DrainHeal(target.LastDamageTaken, Attack.Drain));
            if (healed > 0f) arena.Healed(this, healed);
        }
        if (Attack.Inflicts is Status st && target.Alive) target.Afflict(st);
    }

    // A duelist's or companion's blow as its foe takes it: a spell is magic damage of its element (EnemySpec.ElementOf; None:
    // mana), anything else a weapon's blow.
    public static Blow BlowOf(EnemyAttack a, float damage, float critMultiplier = StatTuning.CritMultBase, Element element = Element.None) =>
        new Blow(damage, a.Spell ? DamageKind.Magic : DamageKind.Slash, a.Spell ? element : Element.None, 0, a.Reach, a.Heavy, 0, critMultiplier: critMultiplier);

    void NextStep()
    {
        // The chain goes on while it has the breath for the next step and no reason to stop (a resting mind ends it early,
        // unless the next step belongs to a recipe already paid in full on step 0).
        if (combo != null && Step + 1 < combo.Length && State != EnemyState.Dead && FoeAlive
            && (combo[Step + 1].Recipe != null || Mood == VigorMood.Fight) && Afford(combo[Step + 1]))
        {
            Step++;
            BeginStep(1);
            return;
        }
        Finish();
    }

    void Finish()
    {
        combo = null;
        comboIndex = -1;
        Attack = null;
        skillUse = null;
        castLifePaid = 0f;
        healTarget = null;
        healTargetIsPlayer = false;
        ReleaseToken();
        cooldownUntil = Time.time + Spec.Data.AttackCooldown * Spec.CooldownFactor * (0.8f + 0.5f * (float)rng.NextDouble())
            * ((Dueling || Ally) && Spec.Shoots ? DuelTuning.ShooterCooldownFactor : 1);
        Enter(EnemyState.Engage, 0);
    }

    void ReleaseToken()
    {
        if (HasToken) arena.ReleaseToken(this);
        HasToken = false;
    }

    void HideTelegraph()
    {
        marker.gameObject.SetActive(false);
        glint.Hide();
        body.Glow(null);
    }

    // Only what a guard can parry warns in gold, only what goes through it in red, each with its sound for the player it is
    // aimed at; every other blow gives a small pale glint (they all flashed the same yellow: the author never landed a parry).
    void WarnOfBlow(float toHit, bool supportCast)
    {
        bool damages = !supportCast && !NonDamagingSkill;
        bool parry = damages && Attack.Heavy && !Attack.Unblockable && !Attack.Ranged && !Attack.Cast, dodge = damages && Attack.Unblockable;
        bool big = parry || dodge;
        if (toHit > (big ? WarnBefore : GlintBefore)) return;
        warned = true;
        // Where the guard has to look, as the player sees it (CombatRules.GuardSide: a blow from its right is met looking left).
        var side = !parry ? default : Attack.Arc switch
        {
            HeavyArc.Right => Vector2.left, HeavyArc.Left => Vector2.right, HeavyArc.Overhead => Vector2.up, _ => default(Vector2),
        };
        glint.Warn(body.WeaponPoint, supportCast ? HealMarkerColor : parry ? CombatStar.ParryGold : dodge ? CombatStar.DodgeRed : CombatStar.Pale,
            big ? CombatStar.BigSize : CombatStar.SmallSize, big ? toHit - CombatStar.PressBefore : toHit * 0.5f, side);
        if (big && !Ally && !Dueling && !Foe && arena.Player && arena.Player.Alive) arena.Fx.WarnBlow(parry);
    }

    // ---------- Taking blows ----------

    bool IsOutsideSightCone(Vector3 from)
    {
        var toAttacker = from - transform.position;
        toAttacker.y = 0;
        if (toAttacker.sqrMagnitude <= 1e-6f) return false;
        return Vector3.Angle(Facing, toAttacker) > SenseCatalog.Of(Spec.Species).SightHalfAngle;
    }

    Blow ApplyAmbush(Blow b, Vector3 from, ArenaEnemy by)
    {
        if (Ally || Dueling || (by != null && !by.Ally)) return b;
        if (CurrentAwareness == Awareness.Alert || !IsOutsideSightCone(from)) return b;
        // Weak points do not exist yet: a weak-point multiplier would apply here.
        if (!b.Crit && by == null) arena.Note("¡crítico!");
        b = b.ForceCrit();
        arena.Floating(this, Loc.T("¡por la espalda!", "from behind!"), new Color(1f, 0.85f, 0.25f));
        arena.Note($"{Name}: ¡por la espalda!");
        return b;
    }

    void WakeAfterHit(Vector3 from, ArenaEnemy by)
    {
        if (by == null) AlertedByPlayer = true;
        if (Dormant) Wake(propagate: true, intruderPos: from);
    }

    // A blow of the player reaches it. from: where the attacker stood (or where an arrow came from). push > 0: a heavy melee
    // blow's shove (CombatRules.HeavyPush), thrown along arc; sideways: the swing's direction for a Left or Right arc.
    // pierce: a piercing heavy or charged shot (CombatRules.Pierces): no shove at all, a light bleed.
    public bool TakeBlow(Blow b, Vector3 from, bool projectile, float push = 0, HeavyArc arc = HeavyArc.Thrust, Vector3 sideways = default, bool pierce = false, ArenaEnemy by = null, float stun = 0, float forcedPush = 0, float slow = 0)
    {
        LastDamageTaken = 0f;
        if (!Alive || State == EnemyState.Spawning) return false;
        if (Dueling && (by == null || by != Foe)) return false; // a duelist is touched only by its foe: the player watches
        if (Ally && (by == null || by.Ally)) return false;       // companions cannot be hurt by the player or each other
        if (by == null && !Dueling) { playerFocus = this; playerFocusAt = Time.time; } // the companions' focus
        if (!Dueling) { givenUp = false; holdOnUntil = Time.time + PursuitTuning.FightBackSeconds; } // a blow: it fights back
        if (State == EnemyState.Dodge || (State == EnemyState.Windup && Attack?.Recipe is { InvulnerableDash: true })) { arena.Floating(this, Loc.T("esquiva", "dodges"), Color.white); return false; }
        var toAttacker = from - transform.position;
        toAttacker.y = 0;
        bool behind = Vector3.Angle(Facing, toAttacker) > CombatTuning.BehindAngle;
        // A resting or spent chief lets its shield arm drop: shots then land as usual.
        if (CombatRules.ShieldStopsShot(Spec, projectile, Vector3.Angle(Facing, toAttacker), Open || Mood != VigorMood.Fight)
            // A duel's knight has to get the shield there in time, by its Pericia: it is not the chief's wall.
            && (Spec.Duelist == null || rng.NextDouble() < Mathf.Lerp(DuelTuning.ShieldShotChanceMin, DuelTuning.ShieldShotChanceMax, (Spec.Duelist.Pericia - 1) / 99f)))
        {
            WakeAfterHit(from, by);
            if (CombatRules.ShieldTakesShot(b, Vigor, Time.timeAsDouble) == DefenceResult.GuardBroken)
            {
                // The shot that empties it: the shield arm gives way, as the player's guard does at zero vigor.
                RefundCast();
                Interrupt();
                body.Recoil(-toAttacker, RecoilHeavy);
                Enter(EnemyState.Stagger, CombatTuning.StaggerTime);
                arena.Floating(this, Loc.T("¡guardia rota!", "guard broken!"), new Color(1f, 0.85f, 0.3f));
                return false;
            }
            // Stopped by the shield: nothing gets through, the guard holds, no stagger.
            arena.Fx.Deflect(Center + toAttacker.normalized * Radius * 0.8f, toAttacker.normalized);
            arena.Floating(this, Loc.T("bloqueado", "blocked"), new Color(0.75f, 0.75f, 0.8f));
            body.Recoil(-toAttacker, RecoilLight * RecoilDeflected);
            return false;
        }
        // Only heavies are parried, by anyone, and only from the side it expects: the player's weapon's own arc, so a heavy
        // flicked to another side gets through (no reading of the flick: CombatRules.GuardMeets).
        if (State == EnemyState.ParryStance && b.Heavy && !projectile && !behind && (by || CombatRules.GuardMeets(arc, CombatRules.HeavyArcFor(arena.Player.Loadout, null))))
        {
            WakeAfterHit(from, by);
            if (Spec.UsesKi) Ki.Gain(CombatTuning.KiPerParry, Time.timeAsDouble);
            glint.Hide();
            if (by) by.Parried(); else arena.Player.GetParried();
            arena.Floating(this, "¡parry!", new Color(0.6f, 0.85f, 1f));
            arena.Note(by ? $"{Name} hizo parry a {by.Name}" : $"{Name} hizo parry a tu pesado");
            riposte = true;
            stateLength = StateTime + 0.15f;
            return false;
        }
        bool staggered = State == EnemyState.Stagger || Downed;
        b = ApplyAmbush(b, from, by);
        if (by == null) b = PlayerBlow(b, staggered, behind);
        bool guarding = State == EnemyState.Block && !behind;
        var wound = CombatRules.DamageTo(Spec, b, behind, staggered, guarding, Vigor, Time.timeAsDouble,
            by == null ? arena.Player.Passives.GuardBreakFactor : 1);
        if (Buffs.DamageTakenFactor != 1 || Barrier.Active)
            wound = new Wound(ThroughBarrier(wound.Damage * Buffs.DamageTakenFactor), wound.Deflected, wound.GuardBroken);
        LastDamageTaken = wound.Damage;
        Health -= wound.Damage;
        if (wound.Damage > 0)
        {
            WoundedBy(player: by == null, weapon: by == null);
            passives?.TookHit(Time.timeAsDouble);
            if (Spec.UsesKi) Ki.RecordCombat(Time.timeAsDouble);
            if (Ally) lastCombatNoiseAt = Time.time;
            if (Seated) Rise(fast: true);
        }
        arena.Struck(this, b, wound, behind);
        if (by == null && wound.Damage > 0) PlayerHitEffects(b, wound, pierce);
        Flash(true);
        var hitPoint = Center + toAttacker.normalized * Radius * 0.8f;
        if (wound.Deflected) arena.Fx.Deflect(hitPoint, toAttacker.normalized);
        else arena.Fx.Impact(hitPoint, -toAttacker.normalized + Vector3.up * 0.3f, b.Heavy, Spec.Species == Species.Slime, b.Element != Element.None ? b.Element : Spec.Element);

        if (Health <= 0)
        {
            if (by == null && (Spec.IsBoss || Spec.Elite != EliteKind.None))
            {
                arena.Fx.HitStop(0.14f);
                arena.Player.AddShake(0.32f);
            }
            Die();
            return true;
        }
        if (Spec.IsPrey && Spec.FightsWhenHurt)
        {
            preyFighting = true;
            if (by == null) AlertedByPlayer = true;
        }
        WakeAfterHit(from, by);
        if (pierce) Statuses.Apply(Status.Bleed, CombatTuning.LightBleedShare, Buffs);
        body.Recoil(-toAttacker, (b.Heavy ? RecoilHeavy : RecoilLight) * (wound.Deflected ? RecoilDeflected : 1));

        // In the air or on the floor it is open but nothing more moves it: the fall is its reaction.
        bool moved = false;
        if (!Downed)
        {
            bool thrown = false;
            bool titanNudge = false;
            if (forcedPush > 0)
            {
                var k = CombatRules.ForcedKnock(forcedPush, Spec.Weight);
                arena.Note($"{Name} {DisplayText.Of(k.Result)} · empuje forzado {k.Distance:0.0} m");
                knock = Vector3.zero;
                moved = k.Result != ShoveResult.Held;
                titanNudge = k.Result == ShoveResult.Held;
                thrown = Play(k, -toAttacker.normalized);
                if (!Alive) return true;
            }
            else if (push > 0)
            {
                // A heavy melee blow: the weight contest decides how far it goes (Held: it does not budge).
                float ratio = CombatRules.ShoveRatio(push, Spec.Weight, CombatTuning.EnemyConstitution, Exhausted);
                var k = CombatRules.KnockOf(ratio, arc, Spec.Weight);
                arena.Note($"{Name} {DisplayText.Of(k.Result)} · empuje/aplomo {ratio:0.00}");
                knock = Vector3.zero;
                moved = k.Result != ShoveResult.Held;
                thrown = Play(k, arc is HeavyArc.Left or HeavyArc.Right && sideways.sqrMagnitude > 1e-6f ? sideways : -toAttacker.normalized);
                if (!Alive) return true;
            }
            else
            {
                float shove = pierce ? 0 : (b.Heavy ? CombatTuning.KnockbackHeavy : CombatTuning.KnockbackLight) / Spec.Size * (Spec.IsBoss ? 0.3f : 1) * (wound.Deflected ? 0.4f : 1);
                knock = -toAttacker.normalized * shove * 8;
            }

            bool casting = State == EnemyState.Windup && Attack is { Cast: true };
            if (thrown || titanNudge) { } // already off its feet, or a titan nudged without stagger
            else if (wound.GuardBroken)
            {
                RefundCast();
                Interrupt();
                Enter(EnemyState.Stagger, CombatTuning.StaggerTime);
                arena.Floating(this, Loc.T("¡guardia rota!", "guard broken!"), new Color(1f, 0.85f, 0.3f));
            }
            else if (poise.Hit(b.Poise * (wound.Deflected ? 0.5f : 1), Time.timeAsDouble))
            {
                // Broken poise is a short flinch, not a stun: it cuts even an armoured wind-up, but never a cast (an ordinary
                // hit does not) nor a real stagger already running. Stuns come from a broken guard, a parry or a stun effect.
                if (!casting && State != EnemyState.Stagger)
                {
                    Interrupt();
                    Enter(EnemyState.Flinch, CombatTuning.FlinchTime);
                }
            }
            // An ordinary hit that breaks nothing only jolts the body (Recoil above): it does not cut what the foe is doing.
            // Every landed blow used to flinch it, so a quick dagger kept anyone stunned (author, 2026-12-07).
            else if (IsHostilePrey && State == EnemyState.Flee)
            {
                Enter(EnemyState.Engage, 0f);
            }
        }
        if (stun > 0 && (push <= 0 || moved)) Stunned(stun);
        if (slow > 0 && Alive) Slowed(slow);

        if (Spec.Flees && !fled && !Downed && Health < MaxHealth * 0.4f)
        {
            fled = true;
            RefundCast();
            Interrupt();
            Enter(EnemyState.Flee, 3.5f);
            arena.Fx.Horn();
            arena.Note($"{Name} huye y pide ayuda");
            arena.Reinforce(this, 1);
        }
        if (Spec.IsBoss && Alive && MaxHealth > 0f && BossPhase.Update(Health / MaxHealth, Spec.Element) is BossPhase enteredPhase)
        {
            arena.Fx.ElementalReactionBurst(Center, ElementalReactionKind.Overload, BossPhaseTuning.TransitionRoarRadius);
            arena.Fx.Horn();
            arena.Fx.HitStop(0.1f);
            arena.Player.AddShake(0.35f);
            string phaseSub = BossPhaseState.Subtitle(enteredPhase, Loc.IsEnglish);
            arena.Floating(this, phaseSub, new Color(1f, 0.35f, 0.25f));
            arena.Note($"{Name}: {phaseSub}");
        }
        if (Spec.IsBoss && !called && Health < MaxHealth * 0.5f)
        {
            called = true;
            arena.Fx.Horn();
            arena.Note($"{Name} toca el cuerno: llegan refuerzos");
            arena.Reinforce(this, 2);
        }
        return true;
    }

    // The player's blow with all he carries: Punto Vital on distracted foes, Oportunista/Primer Golpe, Ventaja from behind,
    // Style combo crit bonus, the weapon's temper and passives, and Permafrost/Superconduct elemental follow-ups.
    Blow PlayerBlow(Blow b, bool staggered, bool behind)
    {
        var player = arena.Player;
        var wp = player.WeaponPassives;
        float extraCrit = StatRules.CritChance(player.Stats, player.ExtraCrit); // what the blow already rolled
        if (!b.Crit && player.Passives.RollVitalPoint(extraCrit, Foe != null || lostPlayer || givenUp, player.Rng))
        {
            arena.Note("¡crítico!");
            b = b.ForceCrit();
        }
        float dmgMult = wp.DamageFactor;
        Element effectiveElement = b.Element;
        if (player.Loadout?.Main != null)
        {
            dmgMult *= WeaponHistoryRules.TemperDamageFactor(player.Loadout.Main)
                * WeaponHistoryRules.SoulboundDamageFactor(player.Loadout.Main);
            if (effectiveElement == Element.None && player.Loadout.Main.History?.EnchantmentElement is Element ench && ench != Element.None)
                effectiveElement = ench;
        }
        if (Spec.IsBoss || Spec.Elite != EliteKind.None) dmgMult *= wp.VsEliteBossFactor;
        if (EliteAffixRules.Has(Affixes, EliteAffix.Ironhide)) dmgMult *= EliteAffixTuning.IronhideDamageTakenFactor;
        if (ArenaBootstrap.BossGuild != null)
        {
            var bg = ArenaBootstrap.BossGuild;
            dmgMult *= 1f + bg.Bestiary.DamageBonusFor(Spec.Species);
            dmgMult *= arena.Bonuses.Damage;
        }
        if (nextHeavyBonusUntil > Time.time && b.Heavy)
        {
            dmgMult *= 1f + nextHeavyBonusShare;
            nextHeavyBonusUntil = 0f;
            nextHeavyBonusShare = 0f;
        }
        if (defenceShredUntil > Time.time && b.Kind != DamageKind.Magic)
            dmgMult *= 1f + defenceShredShare;
        return b.Times(dmgMult
            * player.Passives.TargetFactor(this, staggered || Statuses.Stunned)
            * player.Passives.BehindDamageFactor(behind)
            * player.Passives.AfflictedTargetFactor(Statuses));
    }

    // What the player's blow does besides its damage: the weapon's life and vigor on hit, and an elemental reaction.
    void PlayerHitEffects(Blow b, Wound wound, bool pierce)
    {
        var wp = arena.Player.WeaponPassives;
        if (wp.LifestealShare > 0f)
        {
            float stolen = arena.Player.Heal(wound.Damage * wp.LifestealShare);
            if (stolen >= 1f) arena.Note($"Sed de sangre: +{stolen:0.#} vida");
        }
        if (wp.VigorOnHit > 0f) arena.Player.Vigor.Gain(wp.VigorOnHit);
        if (Time.time >= reactionReadyAt)
        {
            var rx = ElementalReactionRules.Resolve(
                b.Element != Element.None ? b.Element : (arena.Player?.Loadout?.Main?.History?.EnchantmentElement ?? Element.None),
                pierce ? Status.Bleed : null, Statuses, wound.Damage);
            if (rx.IsReaction)
            {
                reactionReadyAt = Time.time + ElementalReactionTuning.TargetCooldownSeconds;
                if (rx.ConsumedStatus is Status consumed) Statuses.Remove(consumed);
                if (rx.BonusDamage > 0f)
                {
                    Health -= rx.BonusDamage;
                    LastDamageTaken += rx.BonusDamage;
                }
                if (rx.LifestealShare > 0f && rx.BonusDamage > 0f)
                    arena.Player.Heal(rx.BonusDamage * rx.LifestealShare);
                if (rx.DefenceShredSeconds > 0f)
                {
                    defenceShredUntil = Time.time + rx.DefenceShredSeconds;
                    defenceShredShare = rx.DefenceShredShare;
                }
                if (rx.SlowSeconds > 0f) Slowed(rx.SlowSeconds);
                if (rx.NextHeavyBonusShare > 0f)
                {
                    nextHeavyBonusUntil = Time.time + 6f;
                    nextHeavyBonusShare = rx.NextHeavyBonusShare;
                }
                if (rx.PoiseBreak > 0f && poise.Hit(rx.PoiseBreak, Time.timeAsDouble) && !Downed)
                {
                    Interrupt();
                    Enter(EnemyState.Stagger, CombatTuning.StaggerTime * 0.7f);
                }
                if (rx.AoERadius > 0f && rx.AoEDamage > 0f)
                {
                    float rSq = rx.AoERadius * rx.AoERadius;
                    foreach (var other in arena.Enemies.ToArray()) // a kill may spawn more (a slime splits)
                    {
                        if (!other || other == this || !other.Alive || other.Ally || other.Dueling) continue;
                        if ((other.transform.position - transform.position).sqrMagnitude <= rSq && arena.HasClearSight(transform.position, other.transform.position))
                            other.Hurt(rx.AoEDamage, ElementalReactionRules.Callout(rx.Kind, Loc.IsEnglish), byWeapon: true);
                    }
                }
                arena.Fx.ElementalReactionBurst(Center, rx.Kind, rx.AoERadius);
                arena.Floating(this, ElementalReactionRules.Callout(rx.Kind, Loc.IsEnglish), CombatFx.ReactionColor(rx.Kind));
                arena.Note($"{ElementalReactionRules.Callout(rx.Kind, Loc.IsEnglish)} (+{rx.BonusDamage:0.#})");
                arena.Player.Combo.Register(StyleEvent.Reaction);
                arena.Player.AddShake(0.24f);
            }
        }
    }

    // Practice kills teach the weapon nothing.
    void RecordWeaponKill()
    {
        if (arena.PracticeArena || arena.Player?.Loadout?.Main == null) return;
        WeaponHistoryRules.RecordKill(arena.Player.Loadout.Main, Spec.IsBoss, ArenaBootstrap.BossGuild?.PlayerLook?.Name, arena.ActiveOuting?.Mission?.Name);
    }

    // A shove: its weak blow, then what the weight contest gave (CombatRules.KnockOf). Held: it does not budge.
    // withWeapon: a skill that pushes, which hits with the weapon like any other; the shield bash does not.
    public bool Shoved(Blow b, Knock k, Vector3 from, bool withWeapon)
    {
        LastDamageTaken = 0f;
        if (Dueling || Ally || !Alive || State == EnemyState.Spawning || State == EnemyState.Dodge) return false;
        var away = transform.position - from;
        away.y = 0;
        away = away.sqrMagnitude > 1e-6f ? away.normalized : -Facing;
        bool open = State == EnemyState.Stagger || Downed;
        bool behind = Vector3.Angle(Facing, -away) > CombatTuning.BehindAngle; // as TakeBlow: the front armour does not cover its back
        playerFocus = this; // the companions' focus, as with any other blow
        playerFocusAt = Time.time;
        b = ApplyAmbush(b, from, by: null);
        if (withWeapon) b = PlayerBlow(b, open, behind);
        else
            b = b.Times(arena.Player.Passives.TargetFactor(this, open || Statuses.Stunned)
                * arena.Player.Passives.AfflictedTargetFactor(Statuses)); // only the player shoves
        var wound = CombatRules.DamageTo(Spec, b, behind, open, false);
        if (Buffs.DamageTakenFactor != 1 || Barrier.Active)
            wound = new Wound(ThroughBarrier(wound.Damage * Buffs.DamageTakenFactor), wound.Deflected, wound.GuardBroken);
        LastDamageTaken = wound.Damage;
        Health -= wound.Damage;
        if (wound.Damage > 0)
        {
            WoundedBy(player: true, weapon: withWeapon);
            passives?.TookHit(Time.timeAsDouble);
        }
        arena.Struck(this, b, wound, behind);
        if (withWeapon && wound.Damage > 0) PlayerHitEffects(b, wound, pierce: false);
        Flash(true);
        arena.Fx.Impact(Center - away * Radius * 0.8f, away + Vector3.up * 0.3f, false, Spec.Species == Species.Slime, Spec.Element);
        if (Health <= 0)
        {
            Die();
            return true;
        }
        if (Spec.IsPrey && Spec.FightsWhenHurt)
        {
            preyFighting = true;
            AlertedByPlayer = true;
        }
        WakeAfterHit(from, by: null);
        if (!Downed) Play(k, away);
        if (IsHostilePrey && State == EnemyState.Flee) Enter(EnemyState.Engage, 0f);
        return true;
    }

    // Plays what Core decided (CombatRules.KnockOf / ForcedKnock) along dir. True when it took the body off its feet (thrown or slammed down).
    bool Play(Knock k, Vector3 dir)
    {
        if (k.Result == ShoveResult.Held)
        {
            // Titan forced-push nudge: tiny slide back with NO shove or stagger animation.
            if (k.Distance > 0f)
            {
                knock = dir * Mathf.Sqrt(2 * KnockDecay * k.Distance);
                return false;
            }
            arena.Floating(this, DisplayText.Of(k.Result), new Color(1f, 0.85f, 0.3f));
            body.Recoil(dir, RecoilHeld);
            return false;
        }
        arena.Floating(this, k.Down && !k.Flies ? Loc.T("¡al suelo!", "knocked down!") : DisplayText.Of(k.Result), new Color(1f, 0.85f, 0.3f));
        body.Recoil(dir, k.Result == ShoveResult.Launched ? RecoilLaunched : k.Result == ShoveResult.Pushed ? RecoilPushed : RecoilHeld);
        RefundCast();
        Interrupt();
        knock = Vector3.zero;
        if (k.Flies)
        {
            flight = k;
            flightFrom = transform.position;
            flightDir = dir;
            Enter(EnemyState.Airborne, k.Airtime);
            return true;
        }
        if (k.Down)
        {
            // Slammed into the floor where it stands.
            arena.Fx.Dust(transform.position, 10);
            Hurt(k.SlamDamage, Loc.T("contra el suelo", "against the ground"));
            if (Alive) Enter(EnemyState.Down, DownSeconds(k.GetUp));
            return true;
        }
        knock = dir * Mathf.Sqrt(2 * KnockDecay * k.Distance); // starts at the speed that, slowing at KnockDecay, covers the distance
        Enter(EnemyState.Stagger, CombatTuning.ShoveStaggerTime);
        return false;
    }

    // A launch in flight: along the arc Core gave, lifted off the floor (the body only: the root stays on the floor plane).
    // A wall on the way stops it and hurts by the speed it had left; either way it lands knocked down.
    void Fly()
    {
        var (along, up) = CombatRules.FlightAt(flight, StateTime);
        var p = arena.OnGround(flightFrom + flightDir * along);
        if (!arena.Inside(p, Radius))
        {
            transform.position = arena.OnGround(arena.Clamp(p, Radius, transform.position));
            body.Recoil(-flightDir, RecoilLaunched);
            arena.Fx.Dust(transform.position, 10);
            Hurt(CombatRules.ImpactDamage(CombatRules.FlightSpeed(flight, StateTime)), Loc.T("contra el muro", "against the wall"));
            if (Alive) Enter(EnemyState.Down, DownSeconds(flight.GetUp));
            return;
        }
        transform.position = p;
        body.transform.localPosition = Vector3.up * up;
        if (StateTime >= stateLength)
        {
            arena.Fx.Dust(transform.position, 8);
            Enter(EnemyState.Down, DownSeconds(flight.GetUp));
        }
    }

    // Damage that is no blow of the player's (a wall, the floor).
    public void Hurt(float damage, string what, bool byWeapon = false)
    {
        damage = ThroughBarrier(damage * Buffs.DamageTakenFactor);
        if (damage <= 0) return;
        if (byWeapon) WoundedBy(player: true, weapon: true);
        Health -= damage;
        passives?.TookHit(Time.timeAsDouble);
        Flash(true);
        arena.Floating(this, $"-{damage:0.#} {what}", new Color(1f, 0.6f, 0.2f));
        arena.Note($"{Name}: {what} −{damage:0.#} · {Mathf.Max(0, Health):0}/{MaxHealth:0}");
        if (Health <= 0) { Die(); return; }
        if (Spec.IsPrey && Spec.FightsWhenHurt) preyFighting = true;
        if (Dormant) Wake(propagate: true, intruderPos: arena.Player ? arena.Player.transform.position : transform.position);
        if (IsHostilePrey && State == EnemyState.Flee) Enter(EnemyState.Engage, 0f);
    }

    // Tests and screenshots: start combo i now, token or not (a Passive enemy still carries it through).
    public void ForceAttack(int combo = 0)
    {
        if (!Alive) return;
        if (State == EnemyState.Spawning) transform.localScale = Vector3.one;
        StartCombo(combo, 1, true);
    }

    // The player's parry: open for longer than a plain stagger.
    public void Parried()
    {
        RefundCast();
        Interrupt();
        body.Recoil(-Facing, RecoilParried);
        Enter(EnemyState.Stagger, CombatTuning.ParriedStaggerTime);
        arena.Floating(this, "¡parry!", new Color(0.6f, 0.85f, 1f));
    }

    // Stuns the enemy for seconds unless it is still resisting control after a previous stun.
    public bool Stunned(float seconds)
    {
        if (!Alive || seconds <= 0 || State == EnemyState.Spawning) return false;
        double now = Time.timeAsDouble;
        if (now < stunImmuneUntil)
        {
            arena.Floating(this, Loc.T("resiste", "resists"), new Color(0.55f, 0.85f, 1f));
            return false;
        }
        stunImmuneUntil = now + seconds + SkillTuning.StunResist;
        if (!Downed)
        {
            RefundCast();
            Interrupt();
            float length = State == EnemyState.Stagger ? Mathf.Max(stateLength - StateTime, seconds) : seconds;
            Enter(EnemyState.Stagger, length);
            arena.Floating(this, Loc.T("aturdido", "stunned"), new Color(1f, 0.85f, 0.3f));
        }
        return true;
    }

    // Applies physical Slow (Ralentización) for seconds, shortened by any active Blessing.
    public void Slowed(float seconds)
    {
        if (!Alive || seconds <= 0f || State == EnemyState.Spawning) return;
        Statuses.Apply(Status.Slow, buffs: Buffs, seconds: seconds);
        arena.Floating(this, Loc.T("ralentizado", "slowed"), new Color(0.85f, 0.72f, 0.30f));
    }

    // Forces this hostile enemy to target by (the player or a living companion) for seconds (+ bonusSeconds from Voz de Mando); bosses take a shorter duration and resist while immune.
    public bool Provoke(object by, float seconds, float bonusSeconds = 0f)
    {
        if (!Alive || Ally || Dormant || State == EnemyState.Spawning || Dueling || (Spec.IsPrey && !IsHostilePrey) || seconds <= 0 || by is not (ArenaPlayer or ArenaEnemy)) return false;
        if (by is ArenaPlayer p && !SkillRules.ProvokeHolds(true, p.StealthLeft, FlatDistance(transform.position, p.transform.position)))
            return false;
        double now = Time.timeAsDouble;
        float duration = Spec.IsBoss
            ? SkillRules.ProvokeSeconds(true, now, bossProvokeImmuneUntil, bonusSeconds)
            : seconds + bonusSeconds;
        if (duration <= 0)
        {
            arena.Floating(this, Loc.T("resiste", "resists"), new Color(0.55f, 0.85f, 1f));
            return false;
        }
        provokedBy = by;
        provokeUntil = now + duration;
        if (Spec.IsBoss) bossProvokeImmuneUntil = now + duration + SkillTuning.BossProvokeImmunity;
        arena.Floating(this, Loc.T("provocado", "taunted"), new Color(1f, 0.6f, 0.2f));
        return true;
    }

    // Refunds mana/vigor/ki/life and combo cooldown when a cast wind-up is abandoned (stagger, shove, parry or shock; never on death or silence).
    void RefundCast()
    {
        if (State != EnemyState.Windup || Step != 0 || Attack is not { Cast: true }) return;
        if (Attack.Mana > 0) Mana.Gain(Attack.Mana);
        if (Attack.VigorCost > 0) SkillVigor.Gain(Attack.VigorCost);
        if (Attack.KiCost > 0) Ki.Gain(Attack.KiCost);
        if (castLifePaid > 0f)
        {
            Health = Mathf.Min(MaxHealth, Health + castLifePaid);
            castLifePaid = 0f;
        }
        if (comboReadyAt != null && comboIndex >= 0 && comboIndex < comboReadyAt.Length)
            comboReadyAt[comboIndex] = double.NegativeInfinity;
    }

    // Silences a cast in progress: cancels the wind-up with loss (mana stays spent, combo cooldown stays).
    public bool Silence()
    {
        if (!Alive || State != EnemyState.Windup || Attack is not { Cast: true }) return false;
        if (passives != null && passives.HoldsCast(rng))
        {
            arena.Floating(this, Loc.T("resiste", "resists"), new Color(0.55f, 0.85f, 1f));
            return false;
        }
        Interrupt();
        Enter(EnemyState.Flinch, CombatTuning.FlinchTime);
        return true;
    }

    void Interrupt()
    {
        HideTelegraph();
        skillUse = null;
        castLifePaid = 0f;
        healTarget = null;
        healTargetIsPlayer = false;
        if (combo != null)
        {
            combo = null;
            comboIndex = -1;
            Attack = null;
            ReleaseToken();
            cooldownUntil = Time.time + 0.8f;
        }
    }

    public void PredatorKill(ArenaEnemy predator)
    {
        if (!Alive || Spec == null || !Spec.IsPrey) return;
        Die(predator);
    }

    void Die(ArenaEnemy predator = null)
    {
        Health = 0;
        Dormant = false;
        if (woundedByWeapon && predator == null) RecordWeaponKill();
        if (!Ally && predator == null && EliteAffixRules.Has(Affixes, EliteAffix.Vengeful) && arena && arena.Player && arena.Player.Alive)
        {
            float r = EliteAffixTuning.VengefulBlastRadius;
            arena.Fx.ElementalReactionBurst(Center, ElementalReactionKind.ToxicIgnition, r);
            if ((arena.Player.transform.position - transform.position).sqrMagnitude <= r * r)
                arena.Player.StruckForTest(this, EliteAffixTuning.VengefulBlastDamage);
            arena.Note($"{Name}: ¡estallido vengativo!");
        }
        Interrupt();
        ReleaseToken();
        if (allyRing) allyRing.gameObject.SetActive(false);
        Enter(EnemyState.Dead, CorpseTime);
        arena.Killed(this, predator);
    }

    void Flash(bool on)
    {
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i]) renderers[i].sharedMaterial = on ? flashMaterial : originals[i];
        flashUntil = on ? Time.time + HitFlashSeconds : 0;
    }

    void OnDestroy()
    {
        if (arena && HasToken) arena.ReleaseToken(this);
    }
}
