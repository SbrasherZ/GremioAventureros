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
    // The arena's duel: the other fighter, its only target, in place of the player (who then only watches).
    public ArenaEnemy Foe;
    public bool Dueling => !ReferenceEquals(Foe, null); // still true once the fallen foe's body is gone: never back to the player
    bool FoeAlive => Dueling ? Foe && Foe.Alive : arena.Player.Alive;
    Vector3 FoePosition => Foe ? Foe.transform.position : Dueling ? transform.position + Facing : arena.Player.transform.position;
    float FoeRadius => Foe ? Foe.Radius : ArenaPlayer.Radius;
    public EnemyBody Body => body;
    public EnemyMind Mind { get; private set; }
    public Vigor Vigor { get; private set; }
    public Vigor Mana { get; private set; }
    public VigorMood Mood => Mind.Mood;
    public bool Exhausted => Vigor.Current < Vigor.Max * CombatTuning.ExhaustedShare; // stands less firm against a shove
    // 0..1, how out of breath it looks (EnemyBody poses) and how much it slows down.
    public float Tiredness => Mood == VigorMood.Spent ? 1 : Mathf.Clamp01(1 - Vigor.Current / Vigor.Max / TiredPoseFrom);

    public readonly StatusSet Statuses = new StatusSet(); // only a pierce's bleed reaches enemies for now
    float bleedOwed; // a bleed's damage, shown in whole points

    ArenaBootstrap arena;
    EnemyBody body;
    Poise poise;
    EnemyAttack[] combo;
    int comboIndex = -1;
    double[] comboReadyAt;
    Transform marker, glint;
    MeshRenderer[] renderers;
    Material[] originals;
    Material flashMaterial;
    float stateLength, yaw, cooldownUntil, strafe = 1, strafeSwitchAt, flashUntil, pendingAt;
    EnemyResponse pending;
    Habit pendingRead;
    bool hitDone, fled, called, riposte;
    Vector3 knock, lungeFrom, lungeTo, dodgeVelocity, landing, flightFrom, flightDir;
    Knock flight;
    System.Random rng;

    public static ArenaEnemy Spawn(ArenaBootstrap arena, EnemySpec spec, Vector3 at, float yaw)
    {
        var go = new GameObject(DisplayText.EnemyName(spec));
        go.transform.position = new Vector3(at.x, 0, at.z);
        var e = go.AddComponent<ArenaEnemy>();
        e.arena = arena;
        e.Spec = spec;
        e.Name = go.name;
        e.yaw = yaw;
        e.rng = new System.Random(spec.Seed);
        e.MaxHealth = e.Health = spec.MaxHealth;
        e.poise = new Poise(spec.PoiseMax);
        e.Vigor = new Vigor(spec.MaxVigor);
        e.Mana = new Vigor(spec.MaxMana) { Regen = ShamanTuning.ManaRegen };
        e.comboReadyAt = new double[spec.Combos.Length];
        for (int i = 0; i < e.comboReadyAt.Length; i++) e.comboReadyAt[i] = double.NegativeInfinity;
        e.body = EnemyBody.Create(go.transform, spec);
        e.Radius = e.body.Radius;
        e.Height = e.body.Height;
        e.marker = CombatFx.Marker(go.transform);
        e.glint = CombatFx.Glint(go.transform, CombatFx.Warn);
        e.renderers = e.body.GetComponentsInChildren<MeshRenderer>();
        e.originals = new Material[e.renderers.Length];
        for (int i = 0; i < e.renderers.Length; i++) e.originals[i] = e.renderers[i].sharedMaterial;
        e.flashMaterial = ProceduralMesh.MaterialFor(Color.white, 0, new Color(2.2f, 2.2f, 2.2f), false);
        e.Mind = new EnemyMind(spec, e.rng);
        e.cooldownUntil = Time.time + 0.6f + (float)e.rng.NextDouble() * 1.2f; // staggered first attacks
        e.strafe = e.rng.Next(2) == 0 ? -1 : 1;
        e.Enter(EnemyState.Spawning, SpawnTime);
        e.Pose(0);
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
        float dt = Time.deltaTime;
        StateTime += dt;
        if (flashUntil > 0 && Time.time >= flashUntil) Flash(false);
        if (State == EnemyState.Dead)
        {
            Pose(dt);
            if (StateTime > CorpseTime) Destroy(gameObject);
            return;
        }

        var player = arena.Player;
        var pos = transform.position;
        var toPlayer = FoePosition - pos;
        toPlayer.y = 0;
        float distance = toPlayer.magnitude;
        if (Spec.Species == Species.Wolf) Mind.SetPackmates(Packmates());
        Vigor.Tick(dt, Time.timeAsDouble, State == EnemyState.Block);
        Mana.Tick(dt, Time.timeAsDouble, false);
        // A bleed hurts while it moves or attacks.
        bleedOwed += Statuses.Tick(dt, State is EnemyState.Engage or EnemyState.Windup or EnemyState.Strike or EnemyState.Recover or EnemyState.Dodge or EnemyState.Flee);
        if (bleedOwed >= 1 || (bleedOwed > 0 && !Statuses.Any)) { float owed = bleedOwed; bleedOwed = 0; Hurt(owed, "sangrado"); if (!Alive) return; }
        Mind.Pace(Vigor.Current, Vigor.Max, Spec.OpenerVigor);
        if (Statuses.Stunned && State == EnemyState.Windup)
        {
            RefundCast();
            Interrupt();
            Enter(EnemyState.Flinch, CombatTuning.FlinchTime);
        }
        if (pending != EnemyResponse.None && Time.time >= pendingAt)
        {
            var r = pending;
            pending = EnemyResponse.None;
            if (State == EnemyState.Engage && !Passive && Mood != VigorMood.Spent) Respond(r, player, toPlayer, distance);
        }
        // Kept at range (the chief): a shield charge. Core times it; the clock runs whatever it is doing.
        if (Mind.WantsCharge(Time.timeAsDouble, distance, State == EnemyState.Engage && !Passive && FoeAlive && Mood == VigorMood.Fight && Afford(EnemyCatalog.ShieldCharge)))
            StartCharge();

        switch (State)
        {
            case EnemyState.Spawning:
                transform.localScale = Vector3.one * Mathf.SmoothStep(0.2f, 1, StateTime / SpawnTime);
                if (StateTime >= stateLength) { transform.localScale = Vector3.one; Enter(EnemyState.Engage, 0); }
                break;
            case EnemyState.Engage: Engage(player, toPlayer, distance, dt); break;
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
                    bool countered = riposte && StartAttack(0.5f, true);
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
                if (!arena.Inside(pos + away * 2, Radius)) away = Quaternion.Euler(0, 90 * strafe, 0) * away;
                Move(away, Spec.MoveSpeed * 1.2f, dt);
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
        p = arena.Clamp(p, Radius);
        p.y = 0;
        transform.position = p;
        Pose(dt);
    }

    void Pose(float dt) => body.Pose(this, State, StateTime / Mathf.Max(stateLength, 1e-4f), dt, transform.position + Facing * 4);

    // ---------- Moving and choosing ----------

    void Engage(ArenaPlayer player, Vector3 toPlayer, float distance, float dt)
    {
        Turn(toPlayer, 360, dt);
        if (!FoeAlive || Passive || Statuses.Stunned) return;
        var dir = distance > 0.01f ? toPlayer / distance : Facing;
        if (Time.time >= strafeSwitchAt) { strafe = rng.Next(3) == 0 ? -strafe : strafe; strafeSwitchAt = Time.time + 1.5f + (float)rng.NextDouble() * 2; }
        var side = Quaternion.Euler(0, 90 * strafe, 0) * dir;
        float speed = Spec.MoveSpeed * Mathf.Lerp(1, TiredMoveFactor, Tiredness);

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
        if (ready && !HasToken) HasToken = arena.TakeToken(this);

        // A heavy that missed leaves the player open: a goblin close by strikes at once, token or not.
        if (Spec.Species == Species.Goblin && !Dueling && !Spec.Shoots && player.Whiffed && player.InHeavyRecovery && distance < Spec.PreferredRange + 1.2f
            && StartAttack(0.6f, true))
        {
            arena.Note($"{Name} castiga el pesado fallido");
            return;
        }

        if (Spec.Species == Species.Wolf)
        {
            // Wolves keep to the flanks and behind; with the token they lunge from there, or snap when already close.
            var flank = player.transform.position + Quaternion.Euler(0, 115 * strafe, 0) * player.Forward * 4.2f;
            var toFlank = flank - transform.position;
            toFlank.y = 0;
            if (HasToken && distance < 1.8f) { StartCombo(1, 1, false); return; }
            if (HasToken && distance > 2.4f && distance < 4.8f && Vector3.Angle(player.Forward, -toPlayer) > 50) { StartCombo(0, 1, false); return; }
            if (HasToken && distance >= 4.8f) Move(dir, speed, dt);
            else if (toFlank.magnitude > 0.5f) Move(toFlank.normalized, speed * (HasToken ? 1 : 0.7f), dt);
            return;
        }

        if (Spec.Shoots)
        {
            // Archers keep their distance, back off when rushed, and shoot with the token.
            // Backed against a wall it can't retreat: it slides along the wall and shoots point-blank instead of freezing.
            bool cornered = distance < 6 && !arena.Inside(transform.position - dir * 1.5f, Radius);
            if (distance < 6) Move(cornered ? side : -dir, speed, dt);
            else if (distance > 14) Move(dir, speed, dt);
            else Move(side, speed * 0.4f, dt);
            if (HasToken && (distance >= 4 || cornered)) StartAttack(1, false);
            return;
        }

        float attackRange = Mathf.Min(Spec.PreferredRange, FirstReach()) + Radius * 0.5f;
        if (HasToken)
        {
            if (distance > attackRange)
            {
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
        foreach (var c in combos) r = Mathf.Min(r, c[0].Reach);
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
        if (p.sqrMagnitude < keep * keep && p.sqrMagnitude > 1e-6f) transform.position += p.normalized * (keep - p.magnitude);
    }

    // Wolves of its kind close by, for the live pack Pericia.
    int Packmates()
    {
        int n = 0;
        foreach (var o in arena.Enemies)
            if (o && o != this && o.Alive && o.Spec.Species == Species.Wolf && (o.transform.position - transform.position).sqrMagnitude <= EnemyAiTuning.PackRadius * EnemyAiTuning.PackRadius) n++;
        return n;
    }

    // The arena tells every enemy what the player visibly did; Core decides the answer, this carries it out after its reaction delay.
    public void See(PlayerMove move)
    {
        if (!Dueling) See(move, arena.Player.transform.position, arena.Player.Forward); // a duelist watches only its foe
    }

    // What a mover at from, facing forward, visibly did (the player, or a duelist's foe).
    public void See(PlayerMove move, Vector3 from, Vector3 forward)
    {
        if (!Alive || Passive || State == EnemyState.Spawning) return;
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
                Enter(EnemyState.ParryStance, (Dueling || player.Current == ArenaPlayer.Action.Charge) ? ChargeParryHold : ParryStanceTime);
                ShowGlint(new Color(0.6f, 0.85f, 1f));
                break;
            case EnemyResponse.Strike:
                if (distance > Spec.PreferredRange + 1.2f || Spec.Shoots || Mood != VigorMood.Fight) return;
                int crush = pendingRead == Habit.Turtle ? System.Array.FindIndex(Spec.Combos, c => c[0].GuardCrush) : -1;
                StartCombo(crush >= 0 ? crush : NextCombo(), 0.6f, true);
                break;
        }
    }

    // ---------- Attacking ----------

    bool StartAttack(float windupFactor, bool free) => StartCombo(NextCombo(), windupFactor, free);

    // A duelist chooses (mostly basics, EnemyMind.ChooseCombo); a shaman prefers its skills and charged bolt over the free bolt;
    // any other enemy of the arena draws one at random.
    int NextCombo()
    {
        if (Dueling) return Mind.ChooseCombo(Spec.Combos);
        if (Spec.Weapon != GoblinWeapon.Focus) return rng.Next(Spec.Combos.Length);
        float distance = FoeDistance();
        var preferred = new System.Collections.Generic.List<int>(Spec.Combos.Length);
        for (int i = 1; i < Spec.Combos.Length; i++)
            if (ComboReady(i, distance)) preferred.Add(i);
        if (preferred.Count > 0) return preferred[rng.Next(preferred.Count)];
        return ComboReady(0, distance) ? 0 : -1;
    }

    float FoeDistance()
    {
        var d = FoePosition - transform.position;
        d.y = 0;
        return d.magnitude;
    }

    bool ComboReady(int i, float distance)
    {
        var step = Spec.Combos[i][0];
        return Afford(step) && (comboReadyAt == null || Time.timeAsDouble >= comboReadyAt[i]) && distance <= step.Reach;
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
        if (!HasToken) HasToken = arena.TakeToken(this, true);
        arena.Note($"{Name} carga con el escudo");
        BeginStep(1);
    }

    bool Rushes => Attack.Id == "lunge" || Attack == EnemyCatalog.ShieldCharge; // a strike that carries the body forward
    bool IsGroundCast => Attack != null && Attack.Recipe is { Shape: SkillShape.Ground };
    bool TracksFoe => Attack != null && (Attack.Id == "hop" || IsGroundCast);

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
        if (!free && Spec.Weapon == GoblinWeapon.Focus && FoeDistance() > chosen[0].Reach) return false;
        combo = chosen;
        comboIndex = index;
        Step = 0;
        if (comboReadyAt != null && chosen[0].Cooldown > 0) comboReadyAt[index] = Time.timeAsDouble + chosen[0].Cooldown;
        if (free && !HasToken) HasToken = arena.TakeToken(this, true);
        BeginStep(windupFactor);
        return true;
    }

    void BeginStep(float windupFactor)
    {
        Attack = combo[Step];
        float cost = CombatRules.EnemyVigorCost(Attack);
        if (cost > 0) Vigor.Spend(cost, Time.timeAsDouble); // a free shot does not hold back the regeneration
        if (Attack.Mana > 0) Mana.Spend(Attack.Mana, Time.timeAsDouble);
        float windup = Mathf.Max(0.15f, Attack.Windup * Spec.WindupFactor + Spec.WindupShift) * windupFactor;
        Enter(EnemyState.Windup, windup);
        // Its foe in a duel reads the wind-up as it reads the player's: a heavy is a charge, its release comes at the strike.
        // A shot is seen as it is loosed (Strike), so a sidestep answers the arrow in flight and not the draw.
        if (Foe && !Attack.Ranged) Foe.See(Attack.Heavy ? PlayerMove.ChargeStart : PlayerMove.Basic, transform.position, Facing);
        hitDone = false;
        bool area = Attack.Radius > 0;
        // A plain heavy gets no marker: the player learns it from the wind-up. A guard-crushing one keeps its orange ring.
        if (area || Attack.GuardCrush || Attack.Unblockable)
        {
            var c = Attack.Unblockable ? CombatFx.RedWarn : Attack.GuardCrush ? CombatFx.HeavyWarn : CombatFx.Warn;
            CombatFx.Tint(marker, c);
            marker.gameObject.SetActive(true);
            marker.localScale = Vector3.one * (area ? Attack.Radius : 1.1f) / transform.localScale.x;
        }
        if (Attack.Unblockable) body.Glow(CombatFx.RedWarn);
    }

    void Windup(ArenaPlayer player, Vector3 toPlayer, float dt)
    {
        float left = stateLength - StateTime;
        // Turning slows down while winding up: a step to the side can beat a slow blow.
        Turn(toPlayer, Spec.IsBoss ? 120 : Spec.Species == Species.Wolf ? 250 : 220, dt);
        if (TracksFoe)
        {
            // The slime's landing spot or a ground cast's target follows the foe until the last moment, then locks.
            if (left > GlintBefore)
            {
                float d = Mathf.Min(toPlayer.magnitude, Attack.Reach);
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

    void BeginStrike(ArenaPlayer player)
    {
        glint.gameObject.SetActive(false);
        Enter(EnemyState.Strike, Attack.Active);
        lungeFrom = transform.position;
        float rush = Attack.Reach;
        if (Attack == EnemyCatalog.ShieldCharge)
        {
            // To where the player stands now and a little past, at a steady pace: a shorter run ends sooner.
            var d = player.transform.position - transform.position;
            d.y = 0;
            rush = Mathf.Min(Attack.Reach, d.magnitude + ChargeOvershoot);
            stateLength = Attack.Active * rush / Attack.Reach;
        }
        lungeTo = Attack.Id == "hop" ? landing : Rushes ? transform.position + Facing * rush : transform.position;
        float damage = Attack.Damage * Spec.DamageFactor;
        if (Foe && Attack.Heavy) Foe.See(PlayerMove.Heavy, transform.position, Facing);
        if (Attack.Ranged)
        {
            if (Foe) Foe.See(PlayerMove.Shot, transform.position, Facing);
            Projectile.Fire(arena, this, Attack, damage, body.WeaponPoint.position, FoePosition + Vector3.up * (Foe ? Foe.Height * 0.5f : 0.45f));
            hitDone = true;
            arena.Fx.Whoosh(1.5f);
        }
        else if (Attack.Id != "hop" && !Rushes)
        {
            hitDone = true;
            if (IsGroundCast) arena.Fx.AreaBurst(landing + Vector3.up * 0.05f, Attack.Radius);
            arena.Fx.Whoosh(Attack.Heavy ? 0.7f : 1f);
            Land(player, damage); // last: a parry may interrupt it
        }
    }

    void Strike(ArenaPlayer player, Vector3 toPlayer, float distance, float dt)
    {
        float t = Mathf.Clamp01(StateTime / stateLength);
        if (Attack.Id == "hop" || Rushes)
        {
            var p = Vector3.Lerp(lungeFrom, lungeTo, Attack.Id == "lunge" ? 1 - (1 - t) * (1 - t) : t);
            transform.position = new Vector3(p.x, 0, p.z);
            if (Rushes && !hitDone && distance < Radius + ArenaPlayer.Radius + 0.45f)
            {
                hitDone = true;
                Land(player, Attack.Damage * Spec.DamageFactor);
                if (State != EnemyState.Strike) return; // parried
            }
        }
        if (StateTime < stateLength) return;
        if (Attack.Id == "hop")
        {
            arena.Fx.Dust(transform.position, 8);
            Land(player, Attack.Damage * Spec.DamageFactor);
            if (State != EnemyState.Strike) return;
        }
        HideTelegraph();
        body.Glow(null);
        Enter(EnemyState.Recover, Attack.Recovery);
    }

    Vector3 AreaCentre() => Attack.Radius > 0 && Attack.Id != "hop"
        ? transform.position + Facing * Mathf.Max(0, Attack.Reach - Attack.Radius)
        : transform.position + Facing * Mathf.Min(Attack.Reach, 1.2f);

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
            hits = SkillRules.ReachesLine(line, d.x, d.z, Facing.x, Facing.z, FoeRadius);
        }
        else if (Attack.Radius > 0)
        {
            var centre = Attack.Id == "hop" ? transform.position : IsGroundCast ? landing : AreaCentre();
            centre.y = 0;
            hits = Vector3.Distance(centre, target) <= Attack.Radius + FoeRadius;
        }
        else
        {
            var d = target - transform.position;
            hits = d.magnitude <= Attack.Reach + FoeRadius && (d.magnitude < Radius + 0.6f || Vector3.Angle(Facing, d) < 50);
        }
        if (!hits) return;
        if (Dueling) { if (Foe) Foe.TakeBlow(BlowOf(Attack, damage), transform.position, false, by: this); return; }
        var result = player.ReceiveAttack(this, Attack, damage, false, transform.position);
        if (result == DefenceResult.Hit) arena.Fx.Impact(player.transform.position + Vector3.up * 0.5f, -Facing, Attack.Heavy, false, Spec.Element);
    }

    // A duelist's blow as its foe takes it (no element: duelists carry none).
    public static Blow BlowOf(EnemyAttack a, float damage) => new Blow(damage, DamageKind.Slash, Element.None, 0, a.Reach, a.Heavy, 0);

    void NextStep()
    {
        // The chain goes on while it has the breath for the next step and no reason to stop (a resting mind ends it early).
        if (combo != null && Step + 1 < combo.Length && State != EnemyState.Dead && Mood == VigorMood.Fight && Afford(combo[Step + 1]))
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
        ReleaseToken();
        cooldownUntil = Time.time + Spec.Data.AttackCooldown * Spec.CooldownFactor * (0.8f + 0.5f * (float)rng.NextDouble())
            * (Dueling && Spec.Shoots ? DuelTuning.ShooterCooldownFactor : 1);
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

    // A blow of the player reaches it. from: where the attacker stood (or where an arrow came from). push > 0: a heavy melee
    // blow's shove (CombatRules.HeavyPush), thrown along arc; sideways: the swing's direction for a Left or Right arc.
    // pierce: a piercing heavy or charged shot (CombatRules.Pierces): no shove at all, a light bleed.
    public bool TakeBlow(Blow b, Vector3 from, bool projectile, float push = 0, HeavyArc arc = HeavyArc.Thrust, Vector3 sideways = default, bool pierce = false, ArenaEnemy by = null)
    {
        if (!Alive || State == EnemyState.Spawning) return false;
        if (Dueling && by == null) return false; // a duelist is touched only by its foe: the player watches
        if (State == EnemyState.Dodge) { arena.Floating(this, "esquiva", Color.white); return false; }
        var toAttacker = from - transform.position;
        toAttacker.y = 0;
        bool behind = Vector3.Angle(Facing, toAttacker) > CombatTuning.BehindAngle;
        // A resting or spent chief lets its shield arm drop: shots then land as usual.
        if (CombatRules.ShieldStopsShot(Spec, projectile, Vector3.Angle(Facing, toAttacker), Open || Mood != VigorMood.Fight)
            // A duel's knight has to get the shield there in time, by its Pericia: it is not the chief's wall.
            && (!Dueling || rng.NextDouble() < Mathf.Lerp(DuelTuning.ShieldShotChanceMin, DuelTuning.ShieldShotChanceMax, (Spec.Duelist.Pericia - 1) / 99f)))
        {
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
            glint.gameObject.SetActive(false);
            if (by) by.Parried(); else arena.Player.GetParried();
            arena.Floating(this, "¡parry!", new Color(0.6f, 0.85f, 1f));
            arena.Note(by ? $"{Name} hizo parry a {by.Name}" : $"{Name} hizo parry a tu pesado");
            riposte = true;
            stateLength = StateTime + 0.15f;
            return false;
        }
        bool staggered = State == EnemyState.Stagger || Downed;
        // The player's blow (no attacker given): Oportunista on an open foe, Primer Golpe on a new one.
        if (by == null) b = b.Times(arena.Player.Passives.TargetFactor(this, staggered || Statuses.Stunned));
        bool guarding = State == EnemyState.Block && !behind;
        var wound = CombatRules.DamageTo(Spec, b, behind, staggered, guarding, Vigor, Time.timeAsDouble,
            by == null ? arena.Player.Passives.GuardBreakFactor : 1);
        Health -= wound.Damage;
        arena.Struck(this, b, wound, behind);
        Flash(true);
        var hitPoint = Center + toAttacker.normalized * Radius * 0.8f;
        if (wound.Deflected) arena.Fx.Deflect(hitPoint, toAttacker.normalized);
        else arena.Fx.Impact(hitPoint, -toAttacker.normalized + Vector3.up * 0.3f, b.Heavy, Spec.Species == Species.Slime, Spec.Element);

        if (Health <= 0) { Die(); return true; }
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
            else if (wound.GuardBroken || poise.Hit(b.Poise * (wound.Deflected ? 0.5f : 1), Time.timeAsDouble))
            {
                RefundCast();
                Interrupt();
                Enter(EnemyState.Stagger, CombatTuning.StaggerTime);
                arena.Floating(this, wound.GuardBroken ? "¡guardia rota!" : "¡aturdido!", new Color(1f, 0.85f, 0.3f));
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
        if (Dueling || !Alive || State == EnemyState.Spawning || State == EnemyState.Dodge) return false;
        var away = transform.position - from;
        away.y = 0;
        away = away.sqrMagnitude > 1e-6f ? away.normalized : -Facing;
        bool open = State == EnemyState.Stagger || Downed;
        b = b.Times(arena.Player.Passives.TargetFactor(this, open || Statuses.Stunned)); // only the player shoves
        var wound = CombatRules.DamageTo(Spec, b, false, open, false);
        Health -= wound.Damage;
        arena.Struck(this, b, wound, false);
        Flash(true);
        arena.Fx.Impact(Center - away * Radius * 0.8f, away + Vector3.up * 0.3f, false, Spec.Species == Species.Slime, Spec.Element);
        if (Health <= 0) { Die(); return true; }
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
            transform.position = arena.Clamp(p, Radius);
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
        Flash(true);
        arena.Floating(this, $"-{damage:0.#} {what}", new Color(1f, 0.6f, 0.2f));
        arena.Note($"{Name}: {what} −{damage:0.#} · {Mathf.Max(0, Health):0}/{MaxHealth:0}");
        if (Health <= 0) Die();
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

    // Refunds mana and combo cooldown when a cast wind-up is abandoned (stagger, shove, parry or shock; never on death or silence).
    void RefundCast()
    {
        if (State != EnemyState.Windup || Step != 0 || Attack is not { Cast: true }) return;
        if (Attack.Mana > 0) Mana.Gain(Attack.Mana);
        if (comboReadyAt != null && comboIndex >= 0 && comboIndex < comboReadyAt.Length)
            comboReadyAt[comboIndex] = double.NegativeInfinity;
    }

    // Silences a cast in progress: cancels the wind-up with loss (mana stays spent, combo cooldown stays).
    public bool Silence()
    {
        if (!Alive || State != EnemyState.Windup || Attack is not { Cast: true }) return false;
        Interrupt();
        Enter(EnemyState.Flinch, CombatTuning.FlinchTime);
        return true;
    }

    void Interrupt()
    {
        HideTelegraph();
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
        Interrupt();
        ReleaseToken();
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
