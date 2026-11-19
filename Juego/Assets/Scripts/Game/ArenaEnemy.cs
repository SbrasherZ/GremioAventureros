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
    const float SpawnTime = 0.6f, CorpseTime = 2.5f, GlintBefore = 0.25f, BlockTime = 0.9f, ParryStanceTime = 0.45f, DodgeTime = 0.3f, KnockDecay = 25;
    const float DodgeDistance = 1.7f;   // a sidestep or a step back
    const float ChargeParryHold = 1.6f; // a parry readied against a charge waits this long at most for the release
    const float ChargeOvershoot = 1;    // metres the chief's shield charge runs past where the player stood
    // How far the body leans back from a blow, in degrees at the peak (visual only; EnemyBody.Recoil).
    const float RecoilLight = 8, RecoilHeavy = 16, RecoilDeflected = 0.5f, RecoilParried = 14;
    const float RecoilHeld = 6, RecoilPushed = 20, RecoilLaunched = 32; // a shove, by the weight contest's result
    // Out of breath (Tiredness): shown under this share of its vigor, full at zero or spent; it then moves at this share of its pace.
    const float TiredPoseFrom = 0.4f, TiredMoveFactor = 0.6f;
    const float RestRing = 3.5f, VeteranRestRing = 5.5f; // metres past its preferred range it keeps while resting
    const float WindupMargin = 0.2f;                     // metres short of StepReach where a moving wind-up stops
    const float WindupMoveFactor = 0.6f;                 // share of its pace an ordinary enemy keeps while winding up (a duelist keeps all)

    public EnemySpec Spec { get; private set; }
    public float Health { get; private set; }
    public float MaxHealth { get; private set; }
    public EnemyState State { get; private set; }
    public float StateTime { get; private set; }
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
    public bool Dormant { get; private set; }
    public int ChamberId { get; set; } = -1;
    public Awareness CurrentAwareness => alertness.Awareness;
    public float AlertLevel => alertness.Level;
    public Vector3 HomePosition { get; private set; }
    public bool AlertedByPlayer { get; private set; }
    public float CritMultiplier => Spec.Duelist != null ? StatRules.CritMultiplier(Spec.Duelist.Stats, Spec.Duelist.Caster) : StatTuning.CritMultBase;
    // Current enemy target: the other fighter in a duel, the targeted hostile for a companion, or the targeted companion
    // for a hostile (null when targeting the player). Dueling is set only by the V and B duels.
    public ArenaEnemy Foe;
    public bool Dueling;
    bool IgnorePlayer => !Ally && !Dueling && arena.Spectate && arena.ActiveOuting != null;
    bool FoeAlive => Foe ? Foe.Alive : !(Dueling || Ally || IgnorePlayer) && arena.Player.Alive;
    Vector3 FoePosition => Foe ? Foe.transform.position : (Dueling || Ally || IgnorePlayer) ? transform.position + Facing : arena.Player.transform.position;
    float FoeRadius => Foe ? Foe.Radius : ArenaPlayer.Radius;
    bool NeedsToken => !Ally && (Dueling || Foe == null);
    public EnemyBody Body => body;
    public EnemyMind Mind { get; private set; }
    public Vigor Vigor { get; private set; }
    public Vigor Mana { get; private set; }
    public VigorMood Mood => Mind.Mood;
    public bool Exhausted => Vigor.Current < Vigor.Max * CombatTuning.ExhaustedShare; // stands less firm against a shove
    // 0..1, how out of breath it looks (EnemyBody poses) and how much it slows down.
    public float Tiredness => Mood == VigorMood.Spent ? 1 : Mathf.Clamp01(1 - Vigor.Current / Vigor.Max / TiredPoseFrom);

    public readonly StatusSet Statuses = new StatusSet(); // only a pierce's bleed reaches enemies for now
    public readonly BuffSet Buffs = new BuffSet();
    public int SkillsUsed { get; private set; }
    float bleedOwed; // a bleed's damage, shown in whole points

    ArenaBootstrap arena;
    EnemyBody body;
    Poise poise;
    EnemyAttack[] combo;
    int comboIndex = -1;
    double[] comboReadyAt;
    Transform marker, glint, allyRing;
    MeshRenderer[] renderers;
    Material[] originals;
    Material flashMaterial;
    float stateLength, yaw, cooldownUntil, strafe = 1, strafeSwitchAt, flashUntil, pendingAt, skillCheckAt, retargetAt;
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
    readonly Alertness alertness = new Alertness();
    float homeYaw, scanTime, lastCombatNoiseAt = float.NegativeInfinity, horizontalSpeed;
    Vector3 investigatePos;
    bool returningHome, perceivedPlayerThisFrame, lastStimulusFromPlayer;

    public static ArenaEnemy Spawn(ArenaBootstrap arena, EnemySpec spec, Vector3 at, float yaw, bool ally = false)
    {
        var go = new GameObject(DisplayText.EnemyName(spec));
        go.transform.position = new Vector3(at.x, 0, at.z);
        var e = go.AddComponent<ArenaEnemy>();
        e.arena = arena;
        e.Spec = spec;
        e.Ally = ally;
        e.Name = go.name;
        e.yaw = yaw;
        e.rng = new System.Random(spec.Seed);
        if (spec.PassiveBuild is { } build) e.passives = new PassiveCombat(build);
        e.MaxHealth = e.Health = spec.MaxHealth;
        e.poise = new Poise(spec.PoiseMax);
        e.Vigor = new Vigor(spec.MaxVigor);
        e.Mana = new Vigor(spec.MaxMana) { Regen = spec.ManaRegen };
        e.comboReadyAt = new double[spec.Combos.Length];
        for (int i = 0; i < e.comboReadyAt.Length; i++) e.comboReadyAt[i] = double.NegativeInfinity;
        e.body = EnemyBody.Create(go.transform, spec);
        e.Radius = e.body.Radius;
        e.Height = e.body.Height;
        e.marker = CombatFx.Marker(go.transform);
        e.glint = CombatFx.Glint(go.transform, CombatFx.Warn);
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
        e.flashMaterial = ProceduralMesh.MaterialFor(Color.white, 0, new Color(2.2f, 2.2f, 2.2f), false);
        e.Mind = new EnemyMind(spec, e.rng);
        e.HomePosition = new Vector3(at.x, 0, at.z);
        e.homeYaw = yaw;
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
            if (!Ally && StateTime > CorpseTime) Destroy(gameObject);
            return;
        }

        var player = arena.Player;
        var pos = transform.position;
        var prevPos = pos;
        if (Dormant) UpdateSenses(player, dt);
        UpdateTarget();
        var toPlayer = FoePosition - pos;
        toPlayer.y = 0;
        float distance = toPlayer.magnitude;
        if (Spec.Species == Species.Wolf) Mind.SetPackmates(Packmates());
        Vigor.Tick(dt, Time.timeAsDouble, State == EnemyState.Block);
        Mana.Tick(dt, Time.timeAsDouble, false);
        Buffs.Tick(dt);
        // A bleed hurts while it moves or attacks.
        bleedOwed += Statuses.Tick(dt, !Dormant && State is EnemyState.Engage or EnemyState.Windup or EnemyState.Strike or EnemyState.Recover or EnemyState.Dodge or EnemyState.Flee);
        if (bleedOwed >= 1 || (bleedOwed > 0 && !Statuses.Any)) { float owed = bleedOwed; bleedOwed = 0; Hurt(owed, "sangrado"); if (!Alive) return; }
        Mind.Pace(Vigor.Current, Vigor.Max, Spec.OpenerVigor, Buffs.Has(Buff.Might));
        if (Statuses.Stunned && State == EnemyState.Windup)
        {
            RefundCast();
            Interrupt();
            Enter(EnemyState.Flinch, CombatTuning.FlinchTime);
        }
        if (!Dormant && pending != EnemyResponse.None && Time.time >= pendingAt)
        {
            var r = pending;
            pending = EnemyResponse.None;
            if (State == EnemyState.Engage && !Passive && Mood != VigorMood.Spent) Respond(r, player, toPlayer, distance);
        }
        // Kept at range (the chief): a shield charge. Core times it; the clock runs whatever it is doing.
        if (!Dormant && Mind.WantsCharge(Time.timeAsDouble, distance, State == EnemyState.Engage && !Passive && FoeAlive && Mood == VigorMood.Fight && Afford(EnemyCatalog.ShieldCharge)) && HasClearLineToFoe())
            StartCharge();

        switch (State)
        {
            case EnemyState.Spawning:
                transform.localScale = Vector3.one * Mathf.SmoothStep(0.2f, 1, StateTime / SpawnTime);
                if (StateTime >= stateLength) { transform.localScale = Vector3.one; Enter(EnemyState.Engage, 0); }
                break;
            case EnemyState.Engage:
                if (Dormant)
                {
                    ReleaseToken();
                    UpdateDormantBehaviour(dt);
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
                var away = -toPlayer.normalized;
                if (!arena.Inside(pos + away * 2, Radius))
                {
                    var sideDir = Quaternion.Euler(0, 90 * strafe, 0) * away;
                    away = arena.Inside(pos + sideDir * 2, Radius) ? sideDir : -sideDir;
                }
                Move(away, Spec.MoveSpeed * Buffs.SpeedFactor * 1.2f * arena.WaterFactorAt(pos), dt);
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
        p.y = 0;
        transform.position = p;
        var moved = p - prevPos;
        moved.y = 0;
        horizontalSpeed = dt > 0f ? moved.magnitude / dt : 0f;
        Pose(dt);
    }

    void Pose(float dt) => body.Pose(this, State, StateTime / Mathf.Max(stateLength, 1e-4f), dt, transform.position + Facing * 4);

    // Resets a living companion between waves or Clear(): full pools, no statuses/buffs, placed beside the player.
    public void Restore(Vector3 at, float facing)
    {
        Interrupt();
        ReleaseToken();
        Health = MaxHealth;
        Vigor.Refill();
        Mana.Refill();
        Statuses.Clear();
        Buffs.Clear();
        bleedOwed = 0;
        knock = Vector3.zero;
        pending = EnemyResponse.None;
        fled = called = riposte = dashDone = hitDone = false;
        Foe = null;
        targetPicked = false;
        retargetAt = 0;
        if (comboReadyAt != null)
            for (int i = 0; i < comboReadyAt.Length; i++) comboReadyAt[i] = double.NegativeInfinity;
        Mind = new EnemyMind(Spec, rng);
        body.transform.localPosition = Vector3.zero;
        body.Glow(null);
        transform.localScale = Vector3.one;
        transform.position = new Vector3(at.x, 0, at.z);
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
        body.transform.localPosition = Vector3.zero;
        body.Glow(null);
        transform.localScale = Vector3.one;
        transform.position = new Vector3(at.x, 0, at.z);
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

    // Rests a living companion at a Safe room's campfire: full health, vigor and mana.
    public void RestHeal()
    {
        Health = MaxHealth;
        Vigor.Refill();
        Mana.Refill();
        Statuses.Clear();
    }

    // Revives a fallen companion at a Safe room's campfire with a share of its max health.
    public void Revive(float healthShare, Vector3 at, float facing)
    {
        gameObject.SetActive(true);
        Restore(at, facing);
        Health = MaxHealth * Mathf.Clamp01(healthShare);
    }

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
        alertness.Reset();
    }

    public void Wake(bool propagate = true, Vector3? intruderPos = null)
    {
        if (!Dormant) return;
        Dormant = false;
        returningHome = false;
        alertness.OnHurt();
        cooldownUntil = Time.time + 0.3f + (float)rng.NextDouble() * 0.6f;
        if (propagate)
        {
            Vector3 at = intruderPos ?? (arena.Player ? arena.Player.transform.position : transform.position + Facing);
            arena.CallOthers(this, at);
        }
    }

    public void ReceiveAlarm(Vector3 intruderPos, bool immediateAlert, bool fromPlayer = false)
    {
        if (!Alive || Ally || !Dormant) return;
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
            if (!Alive || Ally || Dueling || IgnorePlayer) return Awareness.Calm;
            if (Dormant)
            {
                if (CurrentAwareness == Awareness.Suspicious && (perceivedPlayerThisFrame || lastStimulusFromPlayer))
                    return Awareness.Suspicious;
                return Awareness.Calm;
            }
            if (!AlertedByPlayer)
                return Foe == null && arena.Player && arena.Player.Alive && HasClearLineToFoe() ? Awareness.Alert : Awareness.Calm;
            if (arena.Cave == null || Foe == null) return Awareness.Alert;
            return arena.Player && arena.Player.Alive && arena.HasClearLine(transform.position, arena.Player.transform.position)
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
        float bestSight = 0f, bestSound = 0f, bestRate = 0f;
        Vector3 bestPos = investigatePos;
        bool bestIsPlayer = false;
        float playerRate = 0f;

        void Sample(Vector3 targetPos, bool targetSneaking, MoveNoise targetNoise, bool isPlayer, bool targetTorchLit)
        {
            var toTarget = targetPos - transform.position;
            toTarget.y = 0;
            float dist = toTarget.magnitude;
            float angle = dist > 1e-4f ? Vector3.Angle(Facing, toTarget) : 0f;
            bool clearLine = arena.HasClearLine(transform.position, targetPos);
            float light = arena.SightLightFactorAt(targetPos, targetTorchLit);
            float sight = SenseRules.SightStimulus(profile, Mind.Pericia, dist, angle, clearLine, targetSneaking, light);
            float sound = SenseRules.SoundStimulus(profile, Mind.Pericia, NoiseRules.Radius(targetNoise), dist, clearLine);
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

        if (player && player.Alive && !IgnorePlayer)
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
        if (prev == Awareness.Suspicious || FlatDistance(transform.position, HomePosition) > CaveTuningGame.HomeArrivalRadius)
            returningHome = true;
    }

    void UpdateDormantBehaviour(float dt)
    {
        if (CurrentAwareness == Awareness.Suspicious)
        {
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
                transform.position = new Vector3(HomePosition.x, 0, HomePosition.z);
                returningHome = false;
            }
            else
            {
                bool clearLine = arena.HasClearLine(transform.position, HomePosition);
                var moveDir = FlowOrDirectPointDir(toHome, dist, HomePosition, clearLine);
                Turn(moveDir, CaveTuningGame.DormantInvestigateTurnSpeed, dt);
                Move(moveDir, MoveSpeed * SenseTuning.SuspiciousSpeed, dt);
                return;
            }
        }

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
        if (player && player.Alive && WithinWakeSight(player.transform.position)) return true;
        for (int i = 0; i < arena.Enemies.Count; i++)
        {
            var e = arena.Enemies[i];
            if (e && e.Alive && e.Ally && WithinWakeSight(e.transform.position)) return true;
        }
        return false;
    }

    bool WithinWakeSight(Vector3 targetPos) =>
        FlatDistance(transform.position, targetPos) <= CaveTuningGame.WakeRange && arena.HasClearLine(transform.position, targetPos);

    // Outside V/B duels, companions track the nearest living hostile and hostiles track the nearest of the player and living companions.
    void UpdateTarget()
    {
        if (Dormant) { Foe = null; return; }
        if (Dueling || State is EnemyState.Windup or EnemyState.Strike) return;
        if (Ally)
        {
            bool needPick = !Foe || !Foe.Alive || Foe.Dormant;
            if (!needPick && Time.time < retargetAt) return;
            retargetAt = Time.time + AllyTuning.RetargetSeconds;
            ArenaEnemy best = null;
            float bestDist = float.MaxValue;
            foreach (var e in arena.Enemies)
            {
                if (!e || !e.Alive || e.Ally || e.Dueling || e.Dormant) continue;
                float d = FlatDistance(transform.position, e.transform.position);
                if (d < bestDist) { bestDist = d; best = e; }
            }
            if (needPick) { Foe = best; return; }
            if (best && best != Foe && bestDist < FlatDistance(transform.position, Foe.transform.position) - AllyTuning.RetargetMargin)
                Foe = best;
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
            Foe = null;
            targetPicked = false;
            if (IgnorePlayer) ReleaseToken();
            return;
        }
        bool playerAlive = !IgnorePlayer && arena.Player && arena.Player.Alive;
        bool currentDead = Foe ? !Foe.Alive : !playerAlive;
        if (targetPicked && !currentDead && Time.time < retargetAt) return;
        retargetAt = Time.time + AllyTuning.RetargetSeconds;

        float playerDist = playerAlive ? FlatDistance(transform.position, arena.Player.transform.position) : float.MaxValue;
        bool pickAlly = nearestAllyDist < playerDist;
        ArenaEnemy bestTarget = pickAlly ? nearestAlly : null;
        float bestTargetDist = pickAlly ? nearestAllyDist : playerDist;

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
        float currentDist = Foe ? FlatDistance(transform.position, Foe.transform.position) : playerDist;
        if (bestTarget != Foe && bestTargetDist < currentDist - AllyTuning.RetargetMargin)
        {
            Foe = bestTarget;
            if (Foe != null) ReleaseToken();
        }
    }

    // ---------- Moving and choosing ----------

    float MoveSpeed => Spec.MoveSpeed * Buffs.SpeedFactor * Mathf.Lerp(1, TiredMoveFactor, Tiredness) * arena.WaterFactorAt(transform.position);

    bool HasClearLineToFoe() => arena.HasClearLine(transform.position, FoePosition);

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

    void MoveShooter(Vector3 dir, Vector3 side, float distance, float speed, float dt)
    {
        // Archers keep their distance, back off when rushed, and shoot with the token.
        // Backed against a wall it can't retreat: it slides along the wall and shoots point-blank instead of freezing.
        bool cornered = distance < 6 && !arena.Inside(transform.position - dir * 1.5f, Radius);
        if (distance < 6) Move(cornered ? side : -dir, speed, dt);
        else if (distance > 14) Move(dir, speed, dt);
        else Move(side, speed * 0.4f, dt);
    }

    void Engage(ArenaPlayer player, Vector3 toPlayer, float distance, float dt)
    {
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
            Turn(followDir, 360, dt);
            float followSpeed = MoveSpeed * (player.Sneaking ? SenseTuning.SneakSpeedFactor : 1f);
            if (followDist > AllyTuning.FollowDistance) Move(followDir, followSpeed, dt);
            return;
        }
        bool clearLine = HasClearLineToFoe();
        var (dir, side) = MovementBasis(toPlayer, distance, clearLine);
        Turn(clearLine ? toPlayer : dir, 360, dt);
        if (!FoeAlive || Passive || Statuses.Stunned) { ReleaseToken(); return; }
        float speed = MoveSpeed;

        // When rock blocks the line of sight, never attack or shoot through rock: only move along the flow path.
        if (!clearLine)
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

        float attackRange = Mathf.Min(Spec.PreferredRange, FirstReach()) + Radius * 0.5f;
        if (attack)
        {
            if (distance > attackRange)
            {
                if (Spec.Duelist is { Skilled: true } && (TryForwardDashSkill(distance) || TryApproachSkill(distance, backDashOnly: false))) return;
                // A duelist may close the last metres with a quick step, straight in or in and around (EnemyMind.StepIn).
                // Not into a blow already coming: it waits out the foe's wind-up and strike.
                bool foeSwinging = Foe && Foe.State is EnemyState.Windup or EnemyState.Strike;
                var step = foeSwinging ? Approach.None : Mind.StepIn(Time.timeAsDouble, distance - attackRange, Vigor.Current >= CombatTuning.EnemyDodgeVigor);
                if (step != Approach.None) { QuickStep(step == Approach.In ? dir : (dir + side).normalized); return; }
                Move(dir + side * 0.15f, speed, dt);
            }
            else StartAttack(1, false);
        }
        else
        {
            // Waiting its turn: a ring a couple of metres out, circling.
            float ring = Spec.PreferredRange + 2.2f;
            var radial = distance > ring + 0.4f ? dir : distance < ring - 0.4f ? -dir : Vector3.zero;
            Move((radial + side * 0.8f).normalized, speed * 0.55f, dt);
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
            if (o && o != this && o.Alive && !o.Ally && o.Spec.Species == Species.Wolf && (o.transform.position - transform.position).sqrMagnitude <= EnemyAiTuning.PackRadius * EnemyAiTuning.PackRadius) n++;
        return n;
    }

    // The arena tells every enemy what the player visibly did; Core decides the answer, this carries it out after its reaction delay.
    public void See(PlayerMove move)
    {
        if (!Dueling && !Ally && !Foe && !IgnorePlayer) See(move, arena.Player.transform.position, arena.Player.Forward); // duelists, companions and companion-focused hostiles watch their own foe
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
                ShowGlint(new Color(0.6f, 0.85f, 1f));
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
        return step.Recipe != null ? DuelRules.SkillEligible(step, distance, Buffs, RangeFactorFor(step)) : distance <= step.Reach;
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
        if (Foe) Foe.See(PlayerMove.Dash, transform.position, Facing);
    }

    bool Afford(EnemyAttack a) => Vigor.Current >= CombatRules.EnemyVigorCost(a) && Mana.Current >= a.Mana;

    void StartCharge()
    {
        combo = new[] { EnemyCatalog.ShieldCharge };
        comboIndex = -1;
        Step = 0;
        if (NeedsToken && !HasToken) HasToken = arena.TakeToken(this, true);
        arena.Note($"{Name} carga con el escudo");
        BeginStep(1);
    }

    bool Rushes => Attack.Id == "lunge" || Attack == EnemyCatalog.ShieldCharge; // a strike that carries the body forward
    bool IsGroundCast => Attack != null && Attack.Recipe is { Shape: SkillShape.Ground };
    bool TracksFoe => Attack != null && (Attack.Id == "hop" || IsGroundCast);
    // Nobody stops to strike: a melee wind-up keeps closing on its target. Casts, shots, rushes, the slime's hop and marked
    // ground slams stay rooted.
    bool MovesInWindup => Attack != null && Attack.Id != "hop" && !Rushes && !(Attack.Radius > 0 && Attack.Recipe == null) && !Attack.Ranged && Attack.Dash == 0 && Attack.Mana <= 0
        && !(Attack.Grants != null && Attack.Damage <= 0)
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
        if (!free && Spec.Weapon == GoblinWeapon.Focus && FoeDistance() > StepReach(chosen[0])) return false;
        combo = chosen;
        comboIndex = index;
        Step = 0;
        skillUse = null;
        if (chosen[0].Recipe is SkillRecipe recipe)
        {
            if (passives != null)
            {
                skillUse = passives.BeginSkill(recipe, rng);
                if (skillUse.Overcharged) arena.Floating(this, "¡sobrecarga!", new Color(1f, 0.85f, 0.3f));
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
            Body = s.Body, Arc = s.Arc, Inflicts = s.Inflicts, BleedFromBehind = s.BleedFromBehind, Interrupts = s.Interrupts,
            Mana = mana ?? s.Mana, VigorCost = vigorCost ?? s.VigorCost, Cooldown = cooldown ?? s.Cooldown,
            Power = s.Power, Dash = dash ?? s.Dash, Grants = s.Grants, Arrows = s.Arrows, Angle = s.Angle,
        };

    void BeginStep(float windupFactor)
    {
        Attack = combo[Step];
        if (Ally && Attack.Damage > 0) lastCombatNoiseAt = Time.time;
        float cost = CombatRules.EnemyVigorCost(Attack);
        if (cost > 0) Vigor.Spend(cost, Time.timeAsDouble); // a free shot does not hold back the regeneration
        if (Attack.Mana > 0) Mana.Spend(Attack.Mana, Time.timeAsDouble);
        float windup = Mathf.Max(0.15f, (Attack.Windup * Spec.WindupFactor + Spec.WindupShift) * PrepFactorFor(Attack) / Buffs.SpeedFactor) * windupFactor;
        Enter(EnemyState.Windup, windup);
        // Self-buffs are not strikes at the foe; a shot is seen as it leaves (Strike), not on the draw.
        bool selfOnly = Attack.Grants != null && Attack.Damage <= 0;
        if (Foe && !Attack.Ranged && !selfOnly) Foe.See(Attack.Heavy ? PlayerMove.ChargeStart : PlayerMove.Basic, transform.position, Facing);
        hitDone = false;
        dashDone = false;
        var toFoe = FoePosition - transform.position;
        toFoe.y = 0;
        var toFoeDir = toFoe.sqrMagnitude > 1e-4f ? toFoe.normalized : Facing;
        if (Attack.Dash != 0)
        {
            lungeFrom = transform.position;
            float dist = Attack.Dash > 0 ? Mathf.Min(Attack.Dash, Mathf.Max(0, toFoe.magnitude - StepReach(Attack))) : -Attack.Dash;
            lungeTo = arena.Clamp(transform.position + (Attack.Dash > 0 ? toFoeDir : -toFoeDir) * dist, Radius, transform.position);
        }
        if (TracksFoe && Step == 0)
        {
            float d = Mathf.Min(toFoe.magnitude, StepReach(Attack));
            landing = transform.position + toFoeDir * d;
        }
        bool area = Attack.Radius > 0;
        // A plain heavy gets no marker: the player learns it from the wind-up. A guard-crushing one keeps its orange ring.
        if (area || Attack.GuardCrush || Attack.Unblockable)
        {
            var c = Attack.Unblockable ? CombatFx.RedWarn : Attack.GuardCrush ? CombatFx.HeavyWarn : CombatFx.Warn;
            CombatFx.Tint(marker, c);
            marker.gameObject.SetActive(true);
            marker.localScale = Vector3.one * (area ? Attack.Radius : 1.1f) / transform.localScale.x;
            PlaceMarker(TracksFoe ? landing : AreaCentre());
        }
        if (Attack.Unblockable) body.Glow(CombatFx.RedWarn);
    }

    void MoveAlong(Vector3 to, float t, bool easeOut = false)
    {
        var p = Vector3.Lerp(lungeFrom, to, easeOut ? 1 - (1 - t) * (1 - t) : t);
        transform.position = new Vector3(p.x, 0, p.z);
    }

    void Windup(ArenaPlayer player, Vector3 toPlayer, float dt)
    {
        float left = stateLength - StateTime;
        // Turning slows down while winding up: a step to the side can beat a slow blow.
        Turn(toPlayer, Spec.IsBoss ? 120 : Spec.Species == Species.Wolf ? 250 : 220, dt);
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
                landing = transform.position + (toPlayer.sqrMagnitude > 1e-4f ? toPlayer.normalized : Facing) * d;
            }
            PlaceMarker(landing);
        }
        else if (marker.gameObject.activeSelf) PlaceMarker(AreaCentre());
        if (left <= GlintBefore && !glint.gameObject.activeSelf) ShowGlint(Attack.Unblockable ? CombatFx.RedWarn : Attack.GuardCrush ? CombatFx.HeavyWarn : CombatFx.Warn);
        if (glint.gameObject.activeSelf)
        {
            glint.position = body.WeaponPoint.position;
            glint.localScale = Vector3.one * (0.08f + 0.18f * Mathf.Sin(Mathf.Clamp01(1 - left / GlintBefore) * Mathf.PI)) / transform.localScale.x;
        }
        if (StateTime >= stateLength) BeginStrike(player);
    }

    float BlowDamage()
    {
        float d = Attack.Damage * Spec.DamageFactor * Buffs.DamageFactor;
        if (passives != null && Attack.Cast) d *= passives.ConcentrationFactor(Time.timeAsDouble);
        if (skillUse != null && Attack.Recipe != null) d *= skillUse.OverchargeFactor;
        return d;
    }

    void BeginStrike(ArenaPlayer player)
    {
        glint.gameObject.SetActive(false);
        Enter(EnemyState.Strike, Attack.Active);
        if (Step == 0 && Attack.Recipe != null) SkillsUsed++;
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
        if (Foe && Attack.Heavy) Foe.See(PlayerMove.Heavy, transform.position, Facing);
        if (Attack.Ranged)
        {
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
            if (IsGroundCast) arena.Fx.AreaBurst(landing + Vector3.up * 0.05f, Attack.Radius);
            arena.Fx.Whoosh(Attack.Heavy ? 0.7f : 1f);
            if (Attack.Grants == null || Attack.Damage > 0) Land(player, damage); // last: a parry may interrupt it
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
        Enter(EnemyState.Recover, Attack.Recovery);
    }

    Vector3 AreaCentre() => Attack.Recipe is { Shape: SkillShape.Area } ? transform.position
        : Attack.Radius > 0 && Attack.Id != "hop"
        ? transform.position + Facing * Mathf.Max(0, StepReach(Attack) - Attack.Radius)
        : transform.position + Facing * Mathf.Min(StepReach(Attack), 1.2f);

    void PlaceMarker(Vector3 at) => marker.position = new Vector3(at.x, 0.03f, at.z);

    // Whether the blow reaches the player: a line along Facing, an area around its centre, or a cone ahead within reach.
    void Land(ArenaPlayer player, float damage)
    {
        var target = FoePosition;
        target.y = 0;
        bool hits;
        if (Attack.Recipe is { Shape: SkillShape.Line } line)
        {
            var d = target - transform.position;
            hits = SkillRules.ReachesLine(line, d.x, d.z, Facing.x, Facing.z, FoeRadius, RangeFactorFor(Attack));
        }
        else if (Attack.Radius > 0)
        {
            var centre = Attack.Id == "hop" || Attack.Recipe is { Shape: SkillShape.Area } ? transform.position : IsGroundCast ? landing : AreaCentre();
            centre.y = 0;
            hits = Vector3.Distance(centre, target) <= Attack.Radius + FoeRadius;
        }
        else
        {
            var d = target - transform.position;
            float halfAngle = Attack.Recipe is { Shape: SkillShape.Cone } cone ? cone.Angle * 0.5f : 50;
            hits = d.magnitude <= StepReach(Attack) + FoeRadius && (d.magnitude < Radius + 0.6f || Vector3.Angle(Facing, d) < halfAngle);
        }
        if (!hits) return;
        if (Dueling || Ally || Foe)
        {
            if (Foe && (Dueling || Foe.Ally != Ally))
                Foe.TakeBlow(BlowOf(Attack, damage, CritMultiplier), transform.position, false, push: Attack.Knockback ? CombatRules.EnemyPush(Spec, Attack) : 0, by: this);
            return;
        }
        if (IgnorePlayer) return;
        var result = player.ReceiveAttack(this, Attack, damage, false, transform.position);
        if (result == DefenceResult.Hit) arena.Fx.Impact(player.transform.position + Vector3.up * 0.5f, -Facing, Attack.Heavy, false, Spec.Element);
    }

    // A duelist's blow as its foe takes it (no element: duelists carry none).
    public static Blow BlowOf(EnemyAttack a, float damage, float critMultiplier = StatTuning.CritMultBase) =>
        new Blow(damage, DamageKind.Slash, Element.None, 0, a.Reach, a.Heavy, 0, critMultiplier: critMultiplier);

    void NextStep()
    {
        // The chain goes on while it has the breath for the next step and no reason to stop (a resting mind ends it early,
        // unless the next step belongs to a recipe already paid in full on step 0).
        if (combo != null && Step + 1 < combo.Length && State != EnemyState.Dead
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
        glint.gameObject.SetActive(false);
        body.Glow(null);
    }

    void ShowGlint(Color c)
    {
        glint.GetComponent<MeshRenderer>().sharedMaterial = ProceduralMesh.MaterialFor(c, 0, c * 4, false);
        glint.position = body.WeaponPoint.position;
        glint.localScale = Vector3.one * 0.12f;
        glint.gameObject.SetActive(true);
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
        arena.Floating(this, "¡por la espalda!", new Color(1f, 0.85f, 0.25f));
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
    public bool TakeBlow(Blow b, Vector3 from, bool projectile, float push = 0, HeavyArc arc = HeavyArc.Thrust, Vector3 sideways = default, bool pierce = false, ArenaEnemy by = null)
    {
        if (!Alive || State == EnemyState.Spawning) return false;
        if (Dueling && (by == null || by != Foe)) return false; // a duelist is touched only by its foe: the player watches
        if (Ally && (by == null || by.Ally)) return false;       // companions cannot be hurt by the player or each other
        if (State == EnemyState.Dodge) { arena.Floating(this, "esquiva", Color.white); return false; }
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
                arena.Floating(this, "¡guardia rota!", new Color(1f, 0.85f, 0.3f));
                return false;
            }
            // Stopped by the shield: nothing gets through, the guard holds, no stagger.
            arena.Fx.Deflect(Center + toAttacker.normalized * Radius * 0.8f, toAttacker.normalized);
            arena.Floating(this, "bloqueado", new Color(0.75f, 0.75f, 0.8f));
            body.Recoil(-toAttacker, RecoilLight * RecoilDeflected);
            return false;
        }
        // Only heavies are parried, by anyone, and only from the side it expects: the player's weapon's own arc, so a heavy
        // flicked to another side gets through (no reading of the flick: CombatRules.GuardMeets).
        if (State == EnemyState.ParryStance && b.Heavy && !projectile && !behind && (by || CombatRules.GuardMeets(arc, CombatRules.HeavyArcFor(arena.Player.Loadout, null))))
        {
            WakeAfterHit(from, by);
            glint.gameObject.SetActive(false);
            if (by) by.Parried(); else arena.Player.GetParried();
            arena.Floating(this, "¡parry!", new Color(0.6f, 0.85f, 1f));
            arena.Note(by ? $"{Name} hizo parry a {by.Name}" : $"{Name} hizo parry a tu pesado");
            riposte = true;
            stateLength = StateTime + 0.15f;
            return false;
        }
        bool staggered = State == EnemyState.Stagger || Downed;
        b = ApplyAmbush(b, from, by);
        // The player's blow (no attacker given): Oportunista on an open foe, Primer Golpe on a new one.
        if (by == null) b = b.Times(arena.Player.Passives.TargetFactor(this, staggered || Statuses.Stunned));
        bool guarding = State == EnemyState.Block && !behind;
        var wound = CombatRules.DamageTo(Spec, b, behind, staggered, guarding, Vigor, Time.timeAsDouble,
            by == null ? arena.Player.Passives.GuardBreakFactor : 1);
        Health -= wound.Damage;
        if (wound.Damage > 0)
        {
            passives?.TookHit(Time.timeAsDouble);
            if (Ally) lastCombatNoiseAt = Time.time;
        }
        arena.Struck(this, b, wound, behind);
        Flash(true);
        var hitPoint = Center + toAttacker.normalized * Radius * 0.8f;
        if (wound.Deflected) arena.Fx.Deflect(hitPoint, toAttacker.normalized);
        else arena.Fx.Impact(hitPoint, -toAttacker.normalized + Vector3.up * 0.3f, b.Heavy, Spec.Species == Species.Slime, Spec.Element);

        if (Health <= 0) { Die(); return true; }
        WakeAfterHit(from, by);
        if (pierce) Statuses.Apply(Status.Bleed, CombatTuning.LightBleedShare);
        body.Recoil(-toAttacker, (b.Heavy ? RecoilHeavy : RecoilLight) * (wound.Deflected ? RecoilDeflected : 1));

        // In the air or on the floor it is open but nothing more moves it: the fall is its reaction.
        if (!Downed)
        {
            bool thrown = false;
            if (push > 0)
            {
                // A heavy melee blow: the weight contest decides how far it goes (Held: it does not budge).
                float ratio = CombatRules.ShoveRatio(push, Spec.Weight, CombatTuning.EnemyConstitution, Exhausted);
                var k = CombatRules.KnockOf(ratio, arc, Spec.Weight);
                arena.Note($"{Name} {DisplayText.Of(k.Result)} · empuje/aplomo {ratio:0.00}");
                knock = Vector3.zero;
                thrown = Play(k, arc is HeavyArc.Left or HeavyArc.Right && sideways.sqrMagnitude > 1e-6f ? sideways : -toAttacker.normalized);
                if (!Alive) return true;
            }
            else
            {
                float shove = pierce ? 0 : (b.Heavy ? CombatTuning.KnockbackHeavy : CombatTuning.KnockbackLight) / Spec.Size * (Spec.IsBoss ? 0.3f : 1) * (wound.Deflected ? 0.4f : 1);
                knock = -toAttacker.normalized * shove * 8;
            }

            bool casting = State == EnemyState.Windup && Attack is { Cast: true };
            bool interruptible = !casting && (!(State is EnemyState.Windup or EnemyState.Strike) || !(Spec.Armoured || Spec.Has(EnemyTrait.Brutish)));
            if (thrown) { } // already off its feet
            else if (wound.GuardBroken)
            {
                RefundCast();
                Interrupt();
                Enter(EnemyState.Stagger, CombatTuning.StaggerTime);
                arena.Floating(this, "¡guardia rota!", new Color(1f, 0.85f, 0.3f));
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
            else if (!wound.Deflected && interruptible && State != EnemyState.Stagger)
            {
                Interrupt();
                Enter(EnemyState.Flinch, CombatTuning.FlinchTime);
            }
        }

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
        if (Spec.IsBoss && !called && Health < MaxHealth * 0.5f)
        {
            called = true;
            arena.Fx.Horn();
            arena.Note($"{Name} toca el cuerno: llegan refuerzos");
            arena.Reinforce(this, 2);
        }
        return true;
    }

    // A shove (the player's shield bash): its weak blow, then what the weight contest gave (CombatRules.KnockOf). Held: it does not budge.
    public bool Shoved(Blow b, Knock k, Vector3 from)
    {
        if (Dueling || Ally || !Alive || State == EnemyState.Spawning || State == EnemyState.Dodge) return false;
        var away = transform.position - from;
        away.y = 0;
        away = away.sqrMagnitude > 1e-6f ? away.normalized : -Facing;
        bool open = State == EnemyState.Stagger || Downed;
        b = ApplyAmbush(b, from, by: null);
        b = b.Times(arena.Player.Passives.TargetFactor(this, open || Statuses.Stunned)); // only the player shoves
        var wound = CombatRules.DamageTo(Spec, b, false, open, false);
        Health -= wound.Damage;
        if (wound.Damage > 0) passives?.TookHit(Time.timeAsDouble);
        arena.Struck(this, b, wound, false);
        Flash(true);
        arena.Fx.Impact(Center - away * Radius * 0.8f, away + Vector3.up * 0.3f, false, Spec.Species == Species.Slime, Spec.Element);
        if (Health <= 0) { Die(); return true; }
        WakeAfterHit(from, by: null);
        if (!Downed) Play(k, away);
        return true;
    }

    // Plays what Core decided (CombatRules.KnockOf) along dir. True when it took the body off its feet (thrown or slammed down).
    bool Play(Knock k, Vector3 dir)
    {
        arena.Floating(this, k.Down && !k.Flies ? "¡al suelo!" : DisplayText.Of(k.Result), new Color(1f, 0.85f, 0.3f));
        body.Recoil(dir, k.Result == ShoveResult.Launched ? RecoilLaunched : k.Result == ShoveResult.Pushed ? RecoilPushed : RecoilHeld);
        if (k.Result == ShoveResult.Held) return false;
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
            Hurt(k.SlamDamage, "contra el suelo");
            if (Alive) Enter(EnemyState.Down, k.GetUp);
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
        var p = flightFrom + flightDir * along;
        if (!arena.Inside(p, Radius))
        {
            transform.position = arena.Clamp(p, Radius, transform.position);
            body.Recoil(-flightDir, RecoilLaunched);
            arena.Fx.Dust(transform.position, 10);
            Hurt(CombatRules.ImpactDamage(CombatRules.FlightSpeed(flight, StateTime)), "contra el muro");
            if (Alive) Enter(EnemyState.Down, flight.GetUp);
            return;
        }
        transform.position = p;
        body.transform.localPosition = Vector3.up * up;
        if (StateTime >= stateLength)
        {
            arena.Fx.Dust(transform.position, 8);
            Enter(EnemyState.Down, flight.GetUp);
        }
    }

    // Damage that is no blow of the player's (a wall, the floor).
    void Hurt(float damage, string what)
    {
        if (damage <= 0) return;
        Health -= damage;
        passives?.TookHit(Time.timeAsDouble);
        Flash(true);
        arena.Floating(this, $"-{damage:0.#} {what}", new Color(1f, 0.6f, 0.2f));
        arena.Note($"{Name}: {what} −{damage:0.#} · {Mathf.Max(0, Health):0}/{MaxHealth:0}");
        if (Health <= 0) { Die(); return; }
        if (Dormant) Wake(propagate: true, intruderPos: arena.Player ? arena.Player.transform.position : transform.position);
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

    // Refunds mana/vigor and combo cooldown when a cast wind-up is abandoned (stagger, shove, parry or shock; never on death or silence).
    void RefundCast()
    {
        if (State != EnemyState.Windup || Step != 0 || Attack is not { Cast: true }) return;
        if (Attack.Mana > 0) Mana.Gain(Attack.Mana);
        if (Attack.VigorCost > 0) Vigor.Gain(Attack.VigorCost);
        if (comboReadyAt != null && comboIndex >= 0 && comboIndex < comboReadyAt.Length)
            comboReadyAt[comboIndex] = double.NegativeInfinity;
    }

    // Silences a cast in progress: cancels the wind-up with loss (mana stays spent, combo cooldown stays).
    public bool Silence()
    {
        if (!Alive || State != EnemyState.Windup || Attack is not { Cast: true }) return false;
        if (passives != null && passives.HoldsCast(rng))
        {
            arena.Floating(this, "resiste", new Color(0.55f, 0.85f, 1f));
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
        if (combo != null)
        {
            combo = null;
            comboIndex = -1;
            Attack = null;
            ReleaseToken();
            cooldownUntil = Time.time + 0.8f;
        }
    }

    void Die()
    {
        Health = 0;
        Dormant = false;
        Interrupt();
        ReleaseToken();
        if (allyRing) allyRing.gameObject.SetActive(false);
        Enter(EnemyState.Dead, CorpseTime);
        arena.Killed(this);
    }

    void Flash(bool on)
    {
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i]) renderers[i].sharedMaterial = on ? flashMaterial : originals[i];
        flashUntil = on ? Time.time + 0.07f : 0;
    }

    void OnDestroy()
    {
        if (arena && HasToken) arena.ReleaseToken(this);
    }
}
