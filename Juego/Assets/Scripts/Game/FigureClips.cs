using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// Plays baked Humanoid idle-stance, floor-sitting, forward walk/run, dash and fall clips on a HumanBody via the Playables API
/// and reports a blend Weight (0..1) so AdventurerFigure can blend them with its procedural pose.
/// </summary>
public sealed class FigureClips
{
    public enum ClipState
    {
        None,
        IdleIn,
        IdleLoop,
        IdleOut,
        SitDown,
        SitLoop,
        StandUp,
    }

    public enum DashKind { Warrior, Roll, Leap, Caster }
    public enum DashDirection { Forward, Back, Left, Right }

    public const float StillDelay = 0.6f;
    public const float BlendTime = 0.25f;
    public const float OutSpeed = 1.6f;
    // shortcut: the normal clip sped up, a dedicated clip if it reads badly.
    public const float StandUpFastSpeed = 2.5f;
    public const float CrossFade = 0.15f;

    // Locomotion: 360-degree orientation-warped locomotion using the three UAL forward paces (Core Gait: walk, trot, run).
    // Forward/diagonal/sideways plays forward with the hips turned toward travel (up to MaxForwardStrideYaw); backward plays
    // the same pace clips in reverse with the hips turned toward -travel (up to MaxBackStrideYaw). Upper body counter-rotates.
    public const float MinMoveSpeed = 0.2f;        // m/s on the floor
    public const float ForwardOnly = 0.7f;         // dot of move direction and facing (kept for tests/compat)
    public const float ForwardKeep = 0.5f;         // kept for tests/compat
    public const float MaxForwardStrideYaw = 55f;  // deg: max anatomical lower-body yaw toward travel without twisting shoulders
    public const float MaxBackStrideYaw = 48f;     // deg: max lower-body yaw toward -travel in the backward hemisphere
    public const float BackwardEnterAngle = 100f;  // deg from facing to switch into reversed backward stride
    public const float BackwardExitAngle = 85f;    // deg from facing to return to forward stride (hysteresis)
    public const float StrideYawSpeed = 540f;      // deg/s: smooth lower-body yaw transition between directions
    // shortcut: the 30-frame walk cycle covers 0.9 m (heeled steps); 1.4 once the walks are re-baked at walking speed (Bitácora 47).
    public const float WalkClipSpeed = 0.9f;
    public const float TrotClipSpeed = GaitTuning.StandardSpeed; // m/s the Trot takes are to be baked at (Bitácora 47)
    public const float PaceRateSpread = 0.25f;     // trot and run follow the character's speed within ±25 % of their take's own
    public const float MaxRunRate = 1.5f;          // the run follows further up: no capture reaches the game's 7.7 m/s (slid 2 m/s at 1.25)
    public const float RunTakeMinSpeed = 5f;       // m/s: a run take baked slower than this is one of the old trot-speed ones
    // Captured locomotion for every body (Quaternius' Universal Animation Library, CC0; Editor/UalAnimationImport): the hand-keyed
    // walk and runs read badly (crossed legs, heel steps). The old takes stay as the fallback when the file is missing.
    // The first holds the locomotion and the death; every file is searched for a take (clip names are unique across them).
    static readonly string[] CapturedFiles = { "Animaciones/UAL1_Standard_RM", "Animaciones/UAL2_Standard_RM" };
    // Per pace, men's then women's take (walk, trot, run).
    static readonly string[] GaitTakes = { "UAL_Walk_Loop", "UAL_Walk_Formal_Loop", "UAL_Jog_Fwd_Loop", "UAL_Jog_Fwd_Loop", "UAL_Sprint_Loop", "UAL_Sprint_Loop" };
    public const float RunClipSpeedMale = 3.9f;    // m/s at playback rate 1, the base run (no class style)
    public const float RunClipSpeedFemale = 3.5f;
    // Each class style was baked at its own speed (kit-animaciones §10b, male / female, m/s); timing every style by the base
    // run's speed made the planted foot skate up to 3 m/s at 7 m/s.
    static readonly Dictionary<string, (float male, float female)> RunStyleSpeeds = new Dictionary<string, (float, float)>(StringComparer.Ordinal)
    {
        ["Pesado"] = (3.1f, 2.8f), ["Ladron"] = (3.7f, 3.3f), ["Luchador"] = (4.5f, 4.0f), ["Arquero"] = (4.0f, 3.6f), ["Lanzador"] = (3.3f, 3.0f),
    };
    public static float RunClipSpeed(string runStyle, bool female) =>
        runStyle != null && RunStyleSpeeds.TryGetValue(runStyle, out var s) ? (female ? s.female : s.male) : female ? RunClipSpeedFemale : RunClipSpeedMale;
    // shortcut: a take standing in for another pace (the walk at 0.9 m/s, the run takes as the trot, the old slow run takes) keeps
    // this wider range and the feet slide a little beyond it; takes baked at their pace get PaceRateSpread.
    public const float MinPlaybackRate = 0.6f;
    public const float MaxPlaybackRate = 1.8f;
    public const string WalkNeutral = "Walk", WalkFeminine = "WalkFem", ArmsBow = "Bow", ArmsHeavy = "Heavy";

    // Falls: the same library's death take, scrubbed by how far down the figure is; a knockdown plays only its drop. Getting
    // up is a take of its own (Mixamo "Getting Up From Back", Terceros/LEEME.md; turned at import to start lying the same way).
    public const string CapturedDeath = "UAL_Death01";
    const string GetUpPath = "Animaciones/MX_GetUpBack";
    static readonly string[] StepPaths = { "Animaciones/MX_WalkBack", "Animaciones/MX_StrafeLeft", "Animaciones/MX_StrafeRight" };
    public const float FallBlendShare = 0.12f;
    public const float KnockFrom = 0.55f, KnockTo = 1.7f;  // s of the death take a knockdown plays: knees giving way to flat
    public const float RiseFrom = 2.35f, RiseTo = 6f;      // s of the get-up take: from stirring to standing on guard
    public const float RiseBlendShare = 0.15f;             // of the rise: lying, from the death pose into the get-up's
    public const float RiseOutShare = 0.12f;               // of the rise: standing, back to the figure's own pose
    // Where the two takes put the body (avatar units, +z the way the figure faced), measured on both bodies: the knockdown's
    // fall is carried forward and the get-up back, so they join lying and the figure stands up on its own spot.
    static readonly Vector3 KnockShift = new Vector3(0.14f, 0f, 0.6f), RiseShift = new Vector3(0.15f, 0f, -0.455f);

    // Dashes: the clip is played over the game's dash duration; the game moves the character, the clip's travel is root motion.
    public const float MinDashRate = 0.6f;
    public const float MaxDashRate = 2.0f;
    public const float DashBlendIn = 0.05f;   // s: a dash takes the body at once

    // Take suffixes (AN_humano_<m|f>_<take>) by kind, in DashDirection order.
    static readonly string[][] DashTakes =
    {
        new[] { "DashFwd", "DashBack", "DashSideL", "DashSideR" },
        new[] { "DashRoll", "DashRollBack", "DashRollSideL", "DashRollSideR" },
        new[] { "DashLeap", "DashSpinBack", "DashLeapSideL", "DashLeapSideR" },
        new[] { "DashStepFwd", "DashStepBack", "DashStepSideL", "DashStepSideR" },
    };
    public static string DashTake(DashKind kind, DashDirection dir) => DashTakes[(int)kind][(int)dir];

    // Front, back, left or right of the facing; a diagonal takes the larger axis (a tie reads as front or back).
    public static DashDirection DirectionOf(Vector3 worldDir, Vector3 facing)
    {
        float forward = worldDir.x * facing.x + worldDir.z * facing.z;
        float right = worldDir.x * facing.z - worldDir.z * facing.x;
        if (Mathf.Abs(right) > Mathf.Abs(forward)) return right > 0f ? DashDirection.Right : DashDirection.Left;
        return forward >= 0f ? DashDirection.Forward : DashDirection.Back;
    }

    // Stances with clips; the names live in Core so the personality pick and the clips share one list.
    public static readonly string[] MaleStances = IdleStances.Male;
    public static readonly string[] FemaleStances = IdleStances.Female;

    const string AnimPathPrefix = "Animaciones/AN_humano_";
    const string AnimFolder = "Animaciones/";
    const float InterruptInMinWeight = 0.15f;

    static readonly string[] NonSyncBoneNames =
    {
        "Chest", "UpperChest", "Neck", "LeftToes", "RightToes",
        "RightThumbProximal", "RightThumbIntermediate", "RightThumbDistal",
        "RightIndexProximal", "RightIndexIntermediate", "RightIndexDistal",
        "RightMiddleProximal", "RightMiddleIntermediate", "RightMiddleDistal",
        "RightRingProximal", "RightRingIntermediate", "RightRingDistal",
        "RightLittleProximal", "RightLittleIntermediate", "RightLittleDistal",
        "LeftThumbProximal", "LeftThumbIntermediate", "LeftThumbDistal",
        "LeftIndexProximal", "LeftIndexIntermediate", "LeftIndexDistal",
        "LeftMiddleProximal", "LeftMiddleIntermediate", "LeftMiddleDistal",
        "LeftRingProximal", "LeftRingIntermediate", "LeftRingDistal",
        "LeftLittleProximal", "LeftLittleIntermediate", "LeftLittleDistal",
    };

    static readonly Dictionary<string, AnimationClip[]> ClipCache = new Dictionary<string, AnimationClip[]>(StringComparer.Ordinal);

    readonly HumanBody human;
    readonly Animator animator;
    readonly Transform hipsBone;
    readonly List<(Transform bone, Quaternion localRotation, bool isFinger)> restBones = new List<(Transform, Quaternion, bool)>();
    readonly PlayableGraph graph;
    readonly AnimationPlayableOutput output;
    readonly AnimationMixerPlayable mixer;      // idle and sitting slots
    readonly AnimationMixerPlayable locoMixer;  // 0 walk, 1 trot, 2 run (Gait order), 3 the steps back and sideways
    readonly AnimationMixerPlayable stepMixer;  // 0 back, 1 left, 2 right
    readonly AnimationClip[] stepClips = new AnimationClip[3];
    readonly AnimationClipPlayable[] stepPlayables = new AnimationClipPlayable[3];
    readonly float[] stepSpeeds = new float[3]; // m/s each take covers at rate 1
    readonly float[] stepWeights = { 1f, 0f, 0f };
    float stepShare; // the share of the locomotion that steps back or sideways
    readonly AnimationMixerPlayable topMixer;   // 0 idle/sitting, 1 locomotion, 2 dash, 3 fall, 4 getting up, 5 an action's own legs
    readonly AnimationLayerMixerPlayable layerMixer; // 0 the body; masked over it: 1 the arms overlay, 2 the fighting stance, 3 a cast, 4 an action
    AnimationClipPlayable walkPlayable, trotPlayable, runPlayable, armsPlayable;
    AnimationClip walkClip, trotClip, runClip, armsClip;
    bool trotStandIn, captured;
    float walkClipSpeed = WalkClipSpeed, trotClipSpeed = TrotClipSpeed, runClipSpeed; // m/s each take covers at rate 1
    readonly float[] paceWeights = { 1f, 0f, 0f }; // walk, trot, run
    float stateWeight, locoWeight, locoPhase, walkInTrot;
    readonly Transform leftFootBone, rightFootBone;
    float prevLeftY, prevRightY, minLeftY = float.MaxValue, minRightY = float.MaxValue, stepCooldown;
    bool leftArmed, rightArmed, leftDescending, rightDescending, footBonesActive;
    public int LocomotionStepCount { get; private set; }
    public float StrideYaw { get; private set; }       // deg: lower-body yaw toward travel (or -travel when moving backward)
    public bool MovingBackward { get; private set; }   // true when the pace clips play in reverse for backward locomotion
    AnimationClipPlayable dashPlayable;
    AnimationClip dashClip;
    float dashWeight, dashLeft;
    AnimationClipPlayable fallPlayable, risePlayable;
    readonly AnimationClip fallClip, riseClip;
    float fallWeight, riseShare;
    readonly AnimationClipPlayable[] slots = new AnimationClipPlayable[2];

    Vector3 restHipsLocalPos;
    bool restCaptured;

    string stance;
    string sitStyle;
    bool chairSit; // sitting on a chair (the captured chair takes) instead of the floor
    AnimationClip activeClip;
    float activeSpeed = 1f;
    int activeSlot;
    float crossfadeTimer = CrossFade;
    float stillTimer;
    bool isStill;
    bool clipFinished;
    float targetWeight;

    public ClipState State { get; private set; }
    public float Weight => Mathf.Max(Mathf.Max(Mathf.Max(living ? Mathf.SmoothStep(0f, 1f, stateWeight) : stateWeight, locoWeight), Mathf.Max(dashWeight, castWeight)), Mathf.Max(fallWeight, actWeight));
    // A fighting stance gives way to arms posed by code (a side heavy's wind-up), as the walk does.
    public float WeightOverWalk => Mathf.Max(Mathf.Max(living ? 0f : stateWeight, dashWeight), Mathf.Max(castWeight, Mathf.Max(fallWeight, actWeight)));
    public float FallLength => fallClip != null ? fallClip.length : 0f; // s of the fall take; 0: no take
    public bool Falling => fallPlayable.IsValid();
    public float FallWeight => fallWeight;
    public Vector3 FallOffset { get; private set; } // how far the body is moved from its spot, avatar units in its facing
    public bool Dashing => dashPlayable.IsValid() && dashLeft > 0f;
    public float LocomotionWeight => locoWeight * (1f - fallWeight);
    public float WalkRate { get; private set; } = 1f;
    public float TrotRate { get; private set; } = 1f;
    public float RunRate { get; private set; } = 1f;
    public Gait Pace { get; private set; }
    public string WalkGait { get; private set; }
    public string RunGait { get; private set; }
    public string ArmsGait { get; private set; }
    (float state, float loco, float dash) mixShare;
    // How much of the clip mix is walking, running or dashing (the clips whose feet go to the floor), 0..1, whatever the clips'
    // weight against the procedural pose. Standing idles count; sitting puts other body parts on the floor.
    public float GaitShare => Weight > 0f ? mixShare.loco + mixShare.dash + actShare + (Standing ? mixShare.state : 0f) : 0f;
    bool Standing => State == ClipState.IdleIn || State == ClipState.IdleLoop || State == ClipState.IdleOut;
    public string WalkClipName => walkClip != null ? walkClip.name : null;
    public string RunClipName => runClip != null ? runClip.name : null;
    public string TrotClipName => trotClip != null ? trotClip.name : null;
    public float RunShare => 1f - paceWeights[0]; // the share of the locomotion off the walk take (trot and run)
    public float LocoPhase => locoPhase;
    public float PaceShare(Gait pace) => paceWeights[(int)pace];
    public void StartPhase(float phase) => locoPhase = Mathf.Repeat(phase, 1f); // people do not march in step
    public string Stance => stance;

    // What the menu offers: Normal (no clip, the procedural idle) first, then the clip stances.
    public static string[] StancesFor(bool female) => IdleStances.StancesFor(female);
    public string SitStyle => sitStyle;

    public FigureClips(HumanBody human)
    {
        this.human = human;
        hipsBone = human.Bone("Hips");
        if (hipsBone != null) restHipsLocalPos = hipsBone.localPosition;

        animator = human.GetComponent<Animator>();
        if (animator == null) animator = human.gameObject.AddComponent<Animator>();
        if (animator.avatar == null) animator.avatar = LoadAvatar(human.ModelPath);
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        leftFootBone = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.LeftFoot) : human.Bone("LeftFoot");
        rightFootBone = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightFoot) : human.Bone("RightFoot");

        graph = PlayableGraph.Create("FigureClips");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        mixer = AnimationMixerPlayable.Create(graph, 2);
        locoMixer = AnimationMixerPlayable.Create(graph, 4);
        stepMixer = AnimationMixerPlayable.Create(graph, 3);
        graph.Connect(stepMixer, 0, locoMixer, 3);
        topMixer = AnimationMixerPlayable.Create(graph, 6);
        graph.Connect(mixer, 0, topMixer, 0);
        graph.Connect(locoMixer, 0, topMixer, 1);
        topMixer.SetInputWeight(0, 1f);
        layerMixer = AnimationLayerMixerPlayable.Create(graph, 5);
        graph.Connect(topMixer, 0, layerMixer, 0);
        layerMixer.SetInputWeight(0, 1f);
        layerMixer.SetLayerMaskFromAvatarMask(1, ArmsMask);
        output = AnimationPlayableOutput.Create(graph, "Animation", animator);
        output.SetSourcePlayable(layerMixer);
        output.SetWeight(0f);

        stance = StancesFor(human.Female)[0];
        sitStyle = IdleStances.SitsFor(human.Female)[0];
        SetGait(human.Female ? WalkFeminine : WalkNeutral, null, null);
        fallClip = CapturedTake(CapturedDeath);
        var rises = LoadClips(GetUpPath);
        riseClip = rises.Length > 0 ? rises[0] : null;
        for (int i = 0; i < StepPaths.Length; i++)
        {
            var found = LoadClips(StepPaths[i]);
            if (found.Length == 0) continue;
            stepClips[i] = found[0];
            stepSpeeds[i] = Mathf.Max(found[0].averageSpeed.magnitude, MinMoveSpeed);
            stepPlayables[i] = Reconnect(stepMixer, i, stepPlayables[i], stepClips[i]);
            stepPlayables[i].SetApplyFootIK(true);
        }
    }

    bool HasSteps => stepClips[0] != null && stepClips[1] != null && stepClips[2] != null;

    public void SetStance(string name)
    {
        if (string.IsNullOrEmpty(name) || string.Equals(stance, name, StringComparison.Ordinal)) return;
        stance = name;
        if (State == ClipState.IdleIn || State == ClipState.IdleLoop)
        {
            if (TryGetIdleClips(stance, out _, out var loopClip, out _))
            {
                State = ClipState.IdleLoop;
                PlayClip(loopClip, 1f, crossfade: true);
            }
            else BeginIdleOut(); // Normal: fade back to the procedural idle
        }
    }

    // Unscaled time for previews where Time.timeScale is 0 (the character creator).
    public void SetUnscaledTime(bool unscaled)
    {
        if (graph.IsValid())
            graph.SetTimeUpdateMode(unscaled ? DirectorUpdateMode.UnscaledGameTime : DirectorUpdateMode.GameTime);
    }

    // Overrides how long standing still waits before entering an idle stance clip (0 in the character creator preview).
    public void SetStillDelay(float seconds) => stillDelay = Mathf.Max(0f, seconds);

    // Stops any active clip immediately and restores non-synced bones to their rest snapshot (e.g. creator still pose).
    public void ResetToRest()
    {
        if (!graph.IsValid()) return;
        ReturnToNone();
        locoWeight = 0f;
        StrideYaw = 0f;
        MovingBackward = false;
        dashWeight = 0f;
        if (dashPlayable.IsValid())
        {
            graph.Disconnect(topMixer, 2);
            dashPlayable.Destroy();
            dashPlayable = default;
            dashClip = null;
        }
        ClearCast();
        ClearAct();
        ClearFall();
        stillTimer = 0f;
        isStill = false;
        ApplyMix();
    }

    // How far down the figure is: 0 standing, 1 lying. knockdown: it will get up again (rise 0..1) where it stood; a death
    // plays the whole take. Takes effect at once, also with time frozen.
    public void SetFall(float down, bool knockdown = false, float rise = 0f)
    {
        if (fallClip == null || !graph.IsValid()) return;
        if (riseClip == null) { down *= 1f - rise; rise = 0f; } // no get-up take: the fall rewound
        if (down <= 0f || rise >= 1f)
        {
            if (!Falling) return;
            ClearFall();
            ApplyMix();
            return;
        }
        if (!Falling)
        {
            EnsureGraphActive();
            ClearCast();
            ClearAct();
            fallPlayable = CreateClipPlayable(fallClip, 0f, 0.0); // its time follows `down`
            graph.Connect(fallPlayable, 0, topMixer, 3);
            if (riseClip != null)
            {
                risePlayable = CreateClipPlayable(riseClip, 0f, RiseFrom);
                graph.Connect(risePlayable, 0, topMixer, 4);
            }
        }
        down = Mathf.Clamp01(down);
        fallPlayable.SetTime(knockdown ? Mathf.Lerp(KnockFrom, KnockTo, down) : down * fallClip.length);
        if (risePlayable.IsValid()) risePlayable.SetTime(Mathf.Lerp(RiseFrom, RiseTo, rise));
        riseShare = Mathf.SmoothStep(0f, 1f, rise / RiseBlendShare);
        fallWeight = Mathf.SmoothStep(0f, 1f, down / FallBlendShare)
            * (1f - Mathf.SmoothStep(0f, 1f, (rise - (1f - RiseOutShare)) / RiseOutShare));
        FallOffset = knockdown
            ? Vector3.Lerp(KnockShift * Mathf.SmoothStep(0f, 1f, down), RiseShift, riseShare) * fallWeight
            : Vector3.zero;
        ApplyMix();
    }

    void ClearFall()
    {
        fallWeight = riseShare = 0f;
        FallOffset = Vector3.zero;
        if (risePlayable.IsValid())
        {
            graph.Disconnect(topMixer, 4);
            risePlayable.Destroy();
            risePlayable = default;
        }
        if (!fallPlayable.IsValid()) return;
        graph.Disconnect(topMixer, 3);
        fallPlayable.Destroy();
        fallPlayable = default;
    }

    public void Still(bool still)
    {
        isStill = still;
        if (still || Casting || Acting || InFightingStance) return; // a gesture covers only the trunk and arms: the stance under it stays until it ends

        stillTimer = 0f;
        if (State == ClipState.IdleIn || State == ClipState.IdleLoop)
            BeginIdleOut();
    }

    /// <summary>
    /// Chooses the locomotion clips: walk (Walk or WalkFem), trot and run style (null for the base) and arms overlay (null, Bow or
    /// Heavy). Missing takes stand in: the men's walk is the women's (Humanoid retargets it), the trot is the run.
    /// </summary>
    public void SetGait(string walk, string runStyle, string arms)
    {
        if (string.IsNullOrEmpty(walk)) walk = human.Female ? WalkFeminine : WalkNeutral;
        if (walk == WalkGait && runStyle == RunGait && arms == ArmsGait) return;
        WalkGait = walk;
        RunGait = runStyle;
        ArmsGait = arms;
        string sex = human.Female ? "f" : "m";
        string style = string.IsNullOrEmpty(runStyle) ? "" : "_" + runStyle;
        int who = human.Female ? 1 : 0;
        walkClip = CapturedTake(GaitTakes[walk == WalkFeminine ? 1 : 0]);
        trotClip = CapturedTake(GaitTakes[2 + who]);
        runClip = CapturedTake(GaitTakes[4 + who]);
        captured = walkClip != null && trotClip != null && runClip != null;
        if (captured)
        {
            trotStandIn = false;
            walkClipSpeed = CapturedSpeed(walkClip);
            trotClipSpeed = CapturedSpeed(trotClip);
            runClipSpeed = CapturedSpeed(runClip);
        }
        else
        {
            walkClip = LoadTake($"AN_humano_{sex}_{walk}") ?? LoadTake($"AN_humano_f_{walk}");
            runClip = LoadTake($"AN_humano_{sex}_Run{style}");
            trotClip = LoadTake($"AN_humano_{sex}_Trot{style}");
            trotStandIn = trotClip == null;
            if (trotStandIn) trotClip = runClip;
            walkClipSpeed = WalkClipSpeed;
            runClipSpeed = RunClipSpeed(runStyle, human.Female);
            trotClipSpeed = trotStandIn ? runClipSpeed : TrotClipSpeed;
        }
        armsClip = string.IsNullOrEmpty(arms) ? null : LoadTake($"AN_humano_{sex}_RunArms_{arms}");
        walkPlayable = Reconnect(locoMixer, 0, walkPlayable, walkClip);
        trotPlayable = Reconnect(locoMixer, 1, trotPlayable, trotClip);
        runPlayable = Reconnect(locoMixer, 2, runPlayable, runClip);
        // The take's own footfalls, not the legs' angles on other proportions: without it planted feet slid up to twice as fast.
        if (walkPlayable.IsValid()) walkPlayable.SetApplyFootIK(true);
        if (trotPlayable.IsValid()) trotPlayable.SetApplyFootIK(true);
        if (runPlayable.IsValid()) runPlayable.SetApplyFootIK(true);
        armsPlayable = Reconnect(layerMixer, 1, armsPlayable, armsClip);
    }

    /// <summary>
    /// Feeds the floor speed (m/s), forwardness (move direction dot facing), sideness (dot with the body's right) and pace
    /// each frame. Plays the three UAL pace takes for all 360 degrees: forward/diagonal/sideways play forward with StrideYaw
    /// turning the lower body toward travel; backward plays the same pace takes in reverse with StrideYaw aligned to -travel.
    /// Sitting fades locomotion out over BlendTime. A change of pace crossfades its takes over BlendTime.
    /// </summary>
    public void Move(float speed, float forwardness, Gait pace, float dt, float sideness = 0f)
    {
        if (dt <= 0f) return;
        bool sitting = State == ClipState.SitDown || State == ClipState.SitLoop || State == ClipState.StandUp;
        bool moving = !sitting && speed > MinMoveSpeed && walkClip != null && runClip != null;
        float blend = BlendTime > 0f ? dt / BlendTime : 1f;

        if (moving)
        {
            float moveAngle = Mathf.Atan2(sideness, forwardness) * Mathf.Rad2Deg;
            float absAngle = Mathf.Abs(moveAngle);
            if (locoWeight <= 0f)
            {
                EnsureGraphActive();
                for (int i = 0; i < paceWeights.Length; i++) paceWeights[i] = i == (int)pace ? 1f : 0f; // from standing: the pace at once
                MovingBackward = absAngle > 95f;
            }
            else
            {
                MovingBackward = MovingBackward ? absAngle > BackwardExitAngle : absAngle > BackwardEnterAngle;
            }

            float targetStrideYaw;
            if (!MovingBackward)
            {
                targetStrideYaw = Mathf.Clamp(moveAngle, -MaxForwardStrideYaw, MaxForwardStrideYaw);
            }
            else
            {
                float backAngle = moveAngle > 0f ? moveAngle - 180f : moveAngle + 180f;
                targetStrideYaw = Mathf.Clamp(backAngle, -MaxBackStrideYaw, MaxBackStrideYaw);
            }

            StrideYaw = locoWeight <= 0f
                ? targetStrideYaw
                : TurnStride(targetStrideYaw, dt);

            Pace = pace;
            // Slower than the trot take follows: part of the walk comes in and shortens the stride (a fight's 3 m/s slid).
            walkInTrot = captured && pace == Gait.Trot ? 1f - Mathf.InverseLerp(GaitTuning.WalkReadsUpTo, trotClipSpeed * (1f - PaceRateSpread), speed) : 0f;
            // The captured walk is baked at a walk: sped past +25 % (1.4 m/s on a 0.95 m/s take) it read as a march.
            WalkRate = Rate(speed, walkClipSpeed, !captured);
            TrotRate = Rate(speed, trotClipSpeed, trotStandIn);
            RunRate = captured ? Mathf.Clamp(speed / runClipSpeed, 1f - PaceRateSpread, MaxRunRate) : Rate(speed, runClipSpeed, runClipSpeed < RunTakeMinSpeed);
        }
        else
        {
            StrideYaw = TurnStride(0f, dt);
        }

        locoWeight = Mathf.MoveTowards(locoWeight, moving ? 1f : 0f, blend);
        if (locoWeight <= 0f || walkClip == null || runClip == null)
        {
            if (locoWeight <= 0f) { StrideYaw = 0f; MovingBackward = false; }
            return;
        }
        stepShare = 0f;

        float sum = 0f;
        for (int i = 0; i < paceWeights.Length; i++)
        {
            float share = i == (int)Pace ? 1f - walkInTrot : i == (int)Gait.Walk ? walkInTrot : 0f;
            // Fighting, a change of pace settles softly: at a fixed rate the thighs stopped short as it ended.
            sum += paceWeights[i] = living ? Mathf.Lerp(paceWeights[i], share, 1f - Mathf.Exp(-dt / BeatSeconds)) : Mathf.MoveTowards(paceWeights[i], share, blend);
        }
        for (int i = 0; i < paceWeights.Length; i++) paceWeights[i] /= sum;

        // One normalized phase for every locomotion clip, advanced at the blended cycle rate: the feet of the paces land
        // together, so a crossfade never scissors the legs. Moving backward reverses the phase so planted feet travel backward.
        float cyclesPerSecond = paceWeights[0] * WalkRate / walkClip.length + paceWeights[1] * TrotRate / trotClip.length
            + paceWeights[2] * RunRate / runClip.length;
        if (walkInTrot > 0f && speed > 0f) // the mixed stride is as long as its parts' share: the beat that covers the speed
            cyclesPerSecond = speed / (paceWeights[0] * walkClipSpeed * walkClip.length + paceWeights[1] * trotClipSpeed * trotClip.length
                + paceWeights[2] * runClipSpeed * runClip.length);
        // In a fighting stance the beat follows the speed over a moment: a chase starting tripled it in one frame.
        beat = living && locoWeight > 0.2f ? Mathf.Lerp(beat, cyclesPerSecond, 1f - Mathf.Exp(-dt / BeatSeconds)) : cyclesPerSecond;
        cyclesPerSecond = beat;
        float prevPhase = locoPhase;
        float dirSign = MovingBackward ? -1f : 1f;
        locoPhase = Mathf.Repeat(locoPhase + dirSign * cyclesPerSecond * dt, 1f);
        UpdateLocomotionFootsteps(speed, dt, prevPhase);
        walkPlayable.SetTime(locoPhase * walkClip.length);
        trotPlayable.SetTime(locoPhase * trotClip.length);
        runPlayable.SetTime(locoPhase * runClip.length);
        if (armsPlayable.IsValid()) armsPlayable.SetTime(locoPhase * armsClip.length);
        for (int i = 0; i < paceWeights.Length; i++) locoMixer.SetInputWeight(i, paceWeights[i]);
        locoMixer.SetInputWeight(3, 0f);
    }

    const float BeatSeconds = 0.12f, StanceTurnSeconds = 0.11f;
    float beat, strideTurn;

    // Fighting, the hips start and end their turn softly; elsewhere at StrideYawSpeed.
    float TurnStride(float target, float dt) => living
        ? Mathf.SmoothDamp(StrideYaw, target, ref strideTurn, StanceTurnSeconds, StrideYawSpeed, dt)
        : Mathf.MoveTowards(StrideYaw, target, StrideYawSpeed * dt);

    void UpdateLocomotionFootsteps(float speed, float dt, float prevPhase)
    {
        if (stepCooldown > 0f) stepCooldown = Mathf.Max(0f, stepCooldown - dt);
        if (locoWeight <= 0.25f || speed <= MinMoveSpeed)
        {
            leftArmed = rightArmed = leftDescending = rightDescending = false;
            minLeftY = minRightY = float.MaxValue;
            return;
        }

        if (leftFootBone != null && rightFootBone != null && human != null && stepShare < 0.3f)
        {
            float rootY = human.transform.position.y;
            SampleFootPlant(leftFootBone.position.y - rootY, ref prevLeftY, ref minLeftY, ref leftArmed, ref leftDescending);
            SampleFootPlant(rightFootBone.position.y - rootY, ref prevRightY, ref minRightY, ref rightArmed, ref rightDescending);
        }

        if (!footBonesActive && Mathf.FloorToInt(locoPhase * 2f) != Mathf.FloorToInt(prevPhase * 2f) && stepCooldown <= 0f)
        {
            LocomotionStepCount++;
            stepCooldown = 0.14f;
        }
    }

    void SampleFootPlant(float y, ref float prevY, ref float minY, ref bool armed, ref bool descending)
    {
        if (minY > 100f)
        {
            minY = prevY = y;
            return;
        }
        minY = Mathf.Lerp(minY, Mathf.Min(minY, y), 0.12f);
        if (y > minY + 0.04f) armed = true;
        if (y < prevY - 0.001f) descending = true;
        if (armed && descending && y >= prevY + 0.001f)
        {
            armed = false;
            descending = false;
            minY = y;
            footBonesActive = true;
            if (stepCooldown <= 0f)
            {
                LocomotionStepCount++;
                stepCooldown = 0.14f;
            }
        }
        prevY = y;
    }

    // Playback rate of a take baked at clipSpeed: one baked at its pace follows the speed within ±PaceRateSpread.
    static float Rate(float speed, float clipSpeed, bool standIn) => standIn
        ? Mathf.Clamp(speed / clipSpeed, MinPlaybackRate, MaxPlaybackRate)
        : Mathf.Clamp(speed / clipSpeed, 1f - PaceRateSpread, 1f + PaceRateSpread);

    /// <summary>
    /// Plays the dash clip of this kind and direction from its start over duration seconds (the game's dash), over idle and
    /// locomotion; then hands the body back to them over BlendTime.
    /// </summary>
    public void Dash(DashKind kind, DashDirection dir, float duration)
    {
        if (duration <= 0f) return;
        var clip = LoadTake($"AN_humano_{(human.Female ? "f" : "m")}_{DashTake(kind, dir)}");
        if (clip == null) return;
        EnsureGraphActive();
        if (dashPlayable.IsValid())
        {
            graph.Disconnect(topMixer, 2);
            dashPlayable.Destroy();
        }
        dashClip = clip;
        dashLeft = duration;
        dashPlayable = CreateClipPlayable(clip, Mathf.Clamp(clip.length / duration, MinDashRate, MaxDashRate), 0.0);
        graph.Connect(dashPlayable, 0, topMixer, 2);
    }

    void StepDash(float dt)
    {
        if (!dashPlayable.IsValid()) return;
        dashLeft -= dt;
        if (dashPlayable.GetTime() >= dashClip.length)
        {
            dashPlayable.SetSpeed(0.0); // hold the ready stance it ends in
            dashPlayable.SetTime(dashClip.length);
        }
        bool on = Dashing;
        dashWeight = Mathf.MoveTowards(dashWeight, on ? 1f : 0f, dt / (on ? DashBlendIn : BlendTime));
        if (on || dashWeight > 0f) return;
        graph.Disconnect(topMixer, 2);
        dashPlayable.Destroy();
        dashPlayable = default;
        dashClip = null;
    }

    // ---------- Caster combat stance and gestures (HABILIDADES.md, kit-animaciones §10h) ----------

    public const string CombatCasterStance = "CombateCaster";   // takes live in AN_humano_<m|f>_Combate_Caster, not in an Idle_ file
    public const float CombatStillDelay = 0.15f;                // s standing still before a fighter takes its combat stance
    public const float CastBlendIn = 0.08f;                     // s a gesture takes to cover the trunk and arms
    public enum CastTake { Flick, Palm, Heavy, Down }

    // Frames at 30 fps of each take's markers (herramientas/blender/animacion_gestos.py GESTURES): the hand has arrived (wound),
    // the effect lands (hit), the follow-through ends, and the length of the take.
    static readonly (int wound, int hit, int follow, int n)[] CastMarks = { (4, 7, 10, 16), (6, 10, 14, 24), (12, 16, 21, 32), (7, 12, 18, 28) };
    const float CastFps = 30f;
    const float CastStrikeTime = 0.12f;    // s of the wind-up the hand takes to snap from wound to the effect
    const float CastWindReach = 0.3f;      // s the hand takes to arrive at the wound pose; a longer wind-up holds it there

    string restStance;
    float stillDelay = StillDelay;
    AnimationClipPlayable castPlayable;
    AnimationClip castClip;
    CastTake castTake;
    float castTime, castWindup, castAfter, castWeight;

    public bool Casting => castPlayable.IsValid();

    // Enter or leave the caster's combat stance: the idle stance becomes the stance take, taken after a short stillness.
    public void SetCombatStance(bool on)
    {
        if (on == (stance == CombatCasterStance)) return;
        if (on)
        {
            restStance = stance;
            stillDelay = CombatStillDelay;
            SetStance(CombatCasterStance);
        }
        else
        {
            stillDelay = StillDelay;
            SetStance(restStance ?? IdleStances.Normal);
        }
    }

    // ---------- Fighting stance: the whole body standing, trunk and arms over the walk (animacion_combate.py) ----------

    public const string WarriorStance = "CombateGuerrero", ThiefStance = "CombateLadron", ThiefOneStance = "CombateLadronUna", // One: a single dagger, the left hand open
        KnightStance = "CombateCaballero", BrawlerStance = "CombateLuchador", ArcherStance = "CombateTirador",
        MageStance = "CombateHechicero", WarlockStance = "CombateBrujo", HealerStance = "CombateSanador";
    // How each one walks: body metres the hips ride lower at a walk and at a trot, and the turn and forward pitch (deg) its
    // hips have standing, which the walk's have not and the trunk makes up.
    static readonly Dictionary<string, (float walk, float trot, float turn, float pitch)> FightingGaits = new Dictionary<string, (float, float, float, float)>(StringComparer.Ordinal)
    {
        [WarriorStance] = (0.085f, 0.06f, 20f, 0f),
        [ThiefStance] = (0.09f, 0.065f, 32f, 4f),
        [ThiefOneStance] = (0.09f, 0.065f, 32f, 4f),
        [KnightStance] = (0.095f, 0.07f, 24f, 0f),
        [BrawlerStance] = (0.075f, 0.055f, 22f, 2f),
        [ArcherStance] = (0.06f, 0.05f, -30f, 0f), // the bow side ahead: turned the other way
        [MageStance] = (0.06f, 0.05f, 26f, 0f),
        [WarlockStance] = (0.08f, 0.06f, -18f, 4f),
        [HealerStance] = (0.06f, 0.055f, 10f, 0f),
    };
    public (float walk, float trot, float turn, float pitch) FightingGait { get; private set; } // the last stance's, for its way out
    const float GuardInSeconds = 0.35f;       // s the trunk and arms take to come into the stance: at BlendTime they stopped short
    public const float GuardReturn = 0.35f;   // s a blow takes to settle back into the stance
    AnimationClipPlayable guardPlayable;      // the stance's loop again, over whatever the legs do
    float guardWeight, guardShare, guardWalk;
    bool living;                              // the state playing is a fighting stance's (its exit included)

    // Badly hurt (AdventurerFigure.Distress), how each one takes it: how much faster it moves, how hard its chest heaves (deg) and
    // how much its hands shake (deg). A warrior heaves; a thief gets jumpy.
    static readonly Dictionary<string, (float haste, float heave, float shake)> FightingDistress = new Dictionary<string, (float, float, float)>(StringComparer.Ordinal)
    {
        [WarriorStance] = (0.30f, 4.5f, 0.9f),
        [ThiefStance] = (0.55f, 2.6f, 1.7f),
        [ThiefOneStance] = (0.55f, 2.6f, 1.7f),
        [KnightStance] = (0.22f, 4.8f, 0.7f),
        [BrawlerStance] = (0.35f, 4.0f, 1.0f),
        [ArcherStance] = (0.45f, 3.0f, 1.5f),
        [MageStance] = (0.40f, 3.2f, 1.8f),
        [WarlockStance] = (0.55f, 3.4f, 2.0f),
        [HealerStance] = (0.45f, 3.4f, 1.6f),
    };
    public (float haste, float heave, float shake) DistressStyle { get; private set; }
    public float Distress;                    // 0..1

    public bool InFightingStance => stance != null && FightingGaits.ContainsKey(stance);
    public float GuardWalk => guardWalk;      // 0..1: how much the figure is walking in its stance
    public float GuardShare => guardShare * (1f - actWeight);

    // Enters or leaves a class's fighting stance; false when this body has no takes for it (the caller poses the arms).
    public bool SetFightingStance(bool on, string name)
    {
        if (on == (stance == name)) return on;
        if (on)
        {
            if (!TryGetIdleClips(name, out var inClip, out var loop, out _)) return false;
            FightingGait = FightingGaits[name];
            DistressStyle = FightingDistress[name];
            restStance = stance;
            stillDelay = 0f;
            stance = name;
            if (guardPlayable.IsValid()) { graph.Disconnect(layerMixer, 2); guardPlayable.Destroy(); }
            guardPlayable = CreateClipPlayable(loop, 0f, 0.0);
            graph.Connect(guardPlayable, 0, layerMixer, 2);
            layerMixer.SetLayerMaskFromAvatarMask(2, UpperBodyMask);
            if (State is not (ClipState.IdleIn or ClipState.IdleLoop or ClipState.IdleOut)) return true;
            living = true;     // from an idle, or back before the exit was over
            State = ClipState.IdleIn;
            targetWeight = 1f;
            PlayClip(inClip, 1f, crossfade: true);
            return true;
        }
        if (State is ClipState.IdleIn or ClipState.IdleLoop) BeginIdleOut();
        stance = restStance ?? IdleStances.Normal;
        stillDelay = StillDelay;
        return false;
    }

    void StepGuard(float dt)
    {
        if (!guardPlayable.IsValid()) return;
        bool looping = living && State == ClipState.IdleLoop && slots[activeSlot].IsValid();
        if (looping)
        {
            slots[activeSlot].SetSpeed(1f + DistressStyle.haste * Distress);
            guardPlayable.SetTime(slots[activeSlot].GetTime()); // one breath for both
        }
        bool on = InFightingStance && (looping || locoWeight > 0f);
        guardWeight = Mathf.MoveTowards(guardWeight, on ? 1f : 0f, dt / (on ? GuardInSeconds : BlendTime));
    }

    /// <summary>
    /// A skill's gesture over the trunk and arms: from the ready pose, the hand holds wound while the wind-up lasts (windup
    /// seconds, the effect lands at its end) and the follow-through and settle last `after` seconds.
    /// </summary>
    public void Cast(CastTake take, float windup, float after)
    {
        if (windup <= 0f) return;
        var clip = LoadCombatTake(Enum.GetName(typeof(CastTake), take));
        if (clip == null) return;
        EnsureGraphActive();
        HoldCastBase();
        ClearCast();
        castClip = clip;
        castTake = take;
        castTime = 0f;
        castWindup = windup;
        castAfter = Mathf.Max(0.05f, after);
        castPlayable = CreateClipPlayable(clip, 0f, 0.0);   // its time is set each step from the game's clock
        graph.Connect(castPlayable, 0, layerMixer, 3);
        layerMixer.SetLayerMaskFromAvatarMask(3, UpperBodyMask);
    }

    // Clip seconds at game time t of a cast: rest → wound (held through a long wind-up) → the effect at the end of the
    // wind-up → follow-through → the settle spread over the rest.
    float CastClipTime(float t)
    {
        var m = CastMarks[(int)castTake];
        float wound = (m.wound - 1) / CastFps, hit = (m.hit - 1) / CastFps, follow = (m.follow - 1) / CastFps, end = (m.n - 1) / CastFps;
        float strike = Mathf.Min(CastStrikeTime, castWindup * 0.5f);
        float woundAt = castWindup - strike;
        float reach = Mathf.Min(woundAt, CastWindReach);
        if (t < woundAt) return reach > 0f ? wound * Mathf.SmoothStep(0f, 1f, t / reach) : wound;
        if (t < castWindup) return Mathf.Lerp(wound, hit, (t - woundAt) / strike);
        float u = (t - castWindup) / castAfter;
        return u < 0.25f ? Mathf.Lerp(hit, follow, u / 0.25f) : Mathf.Lerp(follow, end, (u - 0.25f) / 0.75f);
    }

    // Nothing under a gesture (never started, fading out, or a walk that stopped): the stance's loop, or the legs take the
    // bind pose and the body sinks to its hips.
    void HoldCastBase()
    {
        bool bare = locoWeight <= 0f && dashWeight <= 0f && (stateWeight <= 0f || State == ClipState.IdleOut);
        if (!bare || !TryGetIdleClips(stance, out _, out var loop, out _)) return;
        State = ClipState.IdleLoop;
        targetWeight = 1f;
        stateWeight = 1f;
        PlayClip(loop, 1f, crossfade: false);
    }

    void StepCast(float dt)
    {
        if (!castPlayable.IsValid()) return;
        HoldCastBase();
        castTime += dt;
        bool on = castTime < castWindup + castAfter;
        if (on) castPlayable.SetTime(CastClipTime(castTime));
        castWeight = Mathf.MoveTowards(castWeight, on ? 1f : 0f, dt / (on ? CastBlendIn : BlendTime));
        if (!on && castWeight <= 0f) ClearCast();
    }

    void ClearCast()
    {
        if (!castPlayable.IsValid()) return;
        graph.Disconnect(layerMixer, 3);
        castPlayable.Destroy();
        castPlayable = default;
        castClip = null;
        castWeight = 0f;
    }

    AnimationClip LoadCombatTake(string take)
    {
        string sex = human.Female ? "f" : "m";
        string suffix = $"Cast_{take}";
        foreach (var c in LoadClips($"{AnimFolder}AN_humano_{sex}_Combate_Caster"))
            if (c != null && c.name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return c;
        return null;
    }

    // ---------- Captured attacks, reactions and gestures (Quaternius' library, both files; Terceros/LEEME.md) ----------

    public enum ActionTake
    {
        SlashA, SlashB, SlashSpin, Chop, Smash, Lunge, Hook, Cross, Jab, Throw, Pounce, ShieldBash, ShieldCharge,
        Block, HitChest, HitHead, GuardBreak, Consume, HeavyRight, DaggerRight, DaggerLeft, DaggerBack,
    }

    // Each action's take and its marks, in frames at 30 fps: where it starts, wound (the weapon cocked, the pose a long wind-up
    // holds), the contact frame (where the game lands the hit) and where it ends. Measured on the library's own skeleton
    // (hand speed against the pelvis), not yet looked at on our bodies.
    static readonly (string take, int start, int wound, int hit, int end)[] ActionMarks =
    {
        ("UAL_Sword_Regular_A", 0, 5, 8, 13),       // SlashA: a rising cut with a step in; ends lunged, where B starts
        ("UAL_Sword_Regular_B", 0, 5, 8, 16),       // SlashB: the cut back across; ends where C starts
        ("UAL_Sword_Regular_C", 0, 17, 20, 60),     // SlashSpin: a full turn into a wide cut, back to standing
        ("UAL_Sword_Attack", 0, 10, 13, 46),        // Chop: raised over the head and brought down
        ("UAL_Sword_Heavy_Combo", 60, 75, 78, 110), // Smash: the combo's last blow, a leap with the weapon high
        ("UAL_Sword_Dash", 0, 7, 10, 47),           // Lunge: a low dash and a cut through
        ("UAL_Melee_Hook", 0, 4, 8, 14),            // Hook: a dipping right hook
        ("UAL_Punch_Cross", 0, 5, 7, 30),           // Cross: right straight
        ("UAL_Punch_Jab", 0, 4, 6, 26),             // Jab: left straight
        ("UAL_OverhandThrow", 0, 8, 12, 40),        // Throw
        ("UAL_Zombie_Scratch", 0, 15, 18, 54),      // Pounce: both hands up and raked down
        ("UAL_Shield_OneShot", 0, 0, 3, 25),        // ShieldBash: the left arm punched out
        ("UAL_Shield_Dash", 0, 4, 14, 33),          // ShieldCharge: crouched behind the left arm, then up
        ("UAL_Sword_Block", 0, 5, 6, 37),           // Block: braced low; held at `wound`
        ("UAL_Hit_Chest", 0, 2, 3, 10),             // HitChest
        ("UAL_Hit_Head", 0, 2, 3, 13),              // HitHead
        ("UAL_Idle_Shield_Break", 0, 2, 4, 32),     // GuardBreak: thrown back off its guard
        ("UAL_Consume", 0, 13, 29, 40),             // Consume: the left hand to the mouth (a drink or a bite), there from wound to hit
        ("AN_humano_m_TajoPesado", 1, 20, 25, 55),  // HeavyRight: keyed by hand (animacion_tajo.py), cocked high on the right, a step and a cut across
        ("AN_humano_m_DagaDerecha", 2, 7, 10, 23),   // DaggerRight, DaggerLeft: a thief's cuts with reversed daggers (animacion_dagas.py)
        ("AN_humano_m_DagaIzquierda", 2, 7, 10, 23),
        ("AN_humano_m_DagaReves", 2, 7, 10, 23),    // DaggerBack: with one dagger, the cut back across
    };
    const float ActionFps = 30f;
    public const float ActBlendIn = 0.08f;     // s an action takes to cover the body
    public const float MinRecover = 0.15f;     // s: the quickest a recovery is played, so a chain's next blow starts from its end pose
    public const float Hold = float.PositiveInfinity; // a wind-up that never ends: the wound pose held until StopAct

    AnimationClipPlayable actPlayable, actBasePlayable; // the same take twice: over trunk and arms, and as the legs when nothing walks
    ActionTake actTake;
    float actTime, actWindup, actAfter, actWeight, actShare;
    bool actOn;

    public bool Acting => actOn && actPlayable.IsValid();
    public ActionTake Action => actTake;
    public static string ActionClipName(ActionTake take) => ActionMarks[(int)take].take;
    // Seconds from an action's start to its contact, and from there to its end, at the speed it was captured.
    public static (float windup, float after) ActionLength(ActionTake take)
    {
        var m = ActionMarks[(int)take];
        return ((m.hit - m.start) / ActionFps, (m.end - m.hit) / ActionFps);
    }

    /// <summary>
    /// A captured attack, reaction or gesture: the take is timed so its contact frame falls `windup` seconds from now (a long
    /// wind-up holds the wound pose) and its recovery lasts `after`. Over trunk and arms while the figure walks on clips, the
    /// whole body otherwise. False when the take is missing: the caller keeps its procedural pose.
    /// </summary>
    public bool Act(ActionTake take, float windup, float after)
    {
        var clip = CapturedTake(ActionMarks[(int)take].take);
        if (clip == null || windup <= 0f || Falling || !graph.IsValid()) return false;
        EnsureGraphActive();
        float weight = actWeight;
        ClearAct();
        actWeight = weight; // a chain's next blow takes over at once
        actTake = take;
        actTime = 0f;
        actWindup = windup;
        actAfter = Mathf.Max(after, MinRecover);
        actOn = true;
        double at = ActionClipTime(take, windup, actAfter, 0f);
        actPlayable = CreateClipPlayable(clip, 0f, at);   // their time is set each step from the game's clock
        actBasePlayable = CreateClipPlayable(clip, 0f, at);
        graph.Connect(actPlayable, 0, layerMixer, 4);
        layerMixer.SetLayerMaskFromAvatarMask(4, UpperBodyMask);
        graph.Connect(actBasePlayable, 0, topMixer, 5);
        return true;
    }

    // The take at the speed it was captured (a flinch, a drink).
    public bool Play(ActionTake take)
    {
        var (windup, after) = ActionLength(take);
        return Act(take, windup, after);
    }

    // Applies the mix now, outside the frame's own evaluation (a statue is posed and baked within one call).
    public void EvaluateNow() { if (graph.IsValid()) graph.Evaluate(0f); }

    // Lets go of the action (a held guard, a blow cut short): it fades back to whatever is under it.
    public void StopAct() => actOn = false;

    // Clip seconds at game time t: start, wound (held through a long wind-up), the contact at the end of the wind-up, then
    // the recovery, no slower than captured, and its last pose until `after` is over.
    public static float ActionClipTime(ActionTake take, float windup, float after, float t)
    {
        var m = ActionMarks[(int)take];
        float start = m.start / ActionFps, wound = m.wound / ActionFps, hit = m.hit / ActionFps, end = m.end / ActionFps;
        float strike = Mathf.Min(hit - wound, windup * 0.5f);
        float woundAt = windup - strike;
        float reach = Mathf.Min(woundAt, wound - start);
        if (t < woundAt) return reach > 0f ? Mathf.Lerp(start, wound, t / reach) : wound;
        if (t < windup) return Mathf.Lerp(wound, hit, (t - woundAt) / strike);
        return Mathf.Lerp(hit, end, (t - windup) / Mathf.Min(end - hit, Mathf.Max(after, MinRecover)));
    }

    void StepAct(float dt)
    {
        if (!actPlayable.IsValid()) return;
        actTime += dt;
        actOn &= actTime < actWindup + actAfter;
        if (actOn)
        {
            double at = ActionClipTime(actTake, actWindup, actAfter, actTime);
            actPlayable.SetTime(at);
            actBasePlayable.SetTime(at);
        }
        actWeight = Mathf.MoveTowards(actWeight, actOn ? 1f : 0f, dt / (actOn ? ActBlendIn : living ? GuardReturn : BlendTime));
        if (!actOn && actWeight <= 0f) ClearAct();
    }

    void ClearAct()
    {
        actOn = false;
        actWeight = actShare = 0f;
        if (!actPlayable.IsValid()) return;
        graph.Disconnect(layerMixer, 4);
        actPlayable.Destroy();
        actPlayable = default;
        graph.Disconnect(topMixer, 5);
        actBasePlayable.Destroy();
        actBasePlayable = default;
    }

    // How the floor sit is held (IdleStances.SitsFor); takes effect on the next Sit.
    public void SetSitStyle(string name) => sitStyle = IdleStances.ValidSit(name, human.Female);

    // Captured chair takes (Quaternius, both sexes): getting on, seated and getting off; their travel is baked in the pose. The
    // body is placed by Seat.BodyPose.
    const string ChairSitDown = "UAL_Sitting_Enter", ChairSitIdle = "UAL_Sitting_Idle_Loop", ChairStandUp = "UAL_Sitting_Exit";

    // chair: on a chair (Seat) instead of the floor; for this sit until standing up ends.
    public void Sit(bool chair = false)
    {
        chairSit = chair;
        if (!TryGetSittingClips(out var sitDown, out _, out _))
        {
            chairSit = false; // no chair takes: the floor's, rather than not sitting at all
            if (!chair || !TryGetSittingClips(out sitDown, out _, out _)) return;
        }
        EnsureGraphActive();
        State = ClipState.SitDown;
        targetWeight = 1f;
        PlayClip(sitDown, 1f, crossfade: stateWeight > 0f);
    }

    // 0..1 through the take now playing (1 with none): a sitter lifted onto a high seat rises with it.
    public float StateProgress => activeClip != null && slots[activeSlot].IsValid() ? Mathf.Clamp01((float)(slots[activeSlot].GetTime() / activeClip.length)) : 1f;

    public void Stand(bool fast)
    {
        if (State == ClipState.None) return;
        float speed = fast ? StandUpFastSpeed : 1f;
        if (State == ClipState.StandUp)
        {
            activeSpeed = speed;
            if (slots[activeSlot].IsValid()) slots[activeSlot].SetSpeed(speed);
            return;
        }
        if (State == ClipState.SitDown || State == ClipState.SitLoop)
        {
            if (!TryGetSittingClips(out _, out _, out var standUp)) return;
            EnsureGraphActive();
            State = ClipState.StandUp;
            targetWeight = 1f;
            PlayClip(standUp, speed, crossfade: stateWeight > 0f);
            return;
        }
        if (State == ClipState.IdleIn || State == ClipState.IdleLoop)
            BeginIdleOut();
    }

    /// <summary>
    /// Advances clip timers, state transitions, crossfades, and blend weight by dt seconds.
    /// </summary>
    public void Step(float dt)
    {
        if (dt <= 0f) return;

        if (State == ClipState.None)
        {
            if (isStill || InFightingStance)
            {
                stillTimer += dt;
                if (stillTimer >= stillDelay && TryGetIdleClips(stance, out var inClip, out _, out _))
                {
                    stillTimer = 0f;
                    EnsureGraphActive();
                    State = ClipState.IdleIn;
                    targetWeight = 1f;
                    living = InFightingStance;
                    PlayClip(inClip, 1f, crossfade: false);
                }
            }
            else
            {
                stillTimer = 0f;
            }
        }
        else
        {
            AdvanceCrossfade(dt);
            AdvanceClipState();
        }
        StepGuard(dt);
        StepDash(dt);
        StepCast(dt);
        StepAct(dt);

        if (State != ClipState.None || stateWeight > 0f)
        {
            float step = BlendTime > 0f ? dt / BlendTime : 1f;
            stateWeight = Mathf.MoveTowards(stateWeight, targetWeight, step);
            if (State == ClipState.None || (clipFinished && targetWeight <= 0f && stateWeight <= 0f && IsFinishingState()))
                ReturnToNone();
        }
        ApplyMix();
    }

    // Shares the clip pose between idle/sitting and locomotion, and stops the graph once neither is left.
    void ApplyMix()
    {
        if (Weight <= 0f)
        {
            if (State == ClipState.None && (graph.IsPlaying() || restCaptured))
            {
                output.SetWeight(0f);
                if (graph.IsPlaying()) graph.Stop();
                RestoreRestSnapshot();
            }
            return;
        }
        // The dash overrides: it takes its weight from the others, or the whole clip pose when nothing else plays. A fall
        // overrides them all the same way.
        // An action brings its own legs: they take the stance's place as it comes in, and give way to the walk.
        // In a fighting stance the legs go stance → walk → stance: it stays under both, and the shares ease in and out.
        float loco = living ? Mathf.SmoothStep(0f, 1f, locoWeight) : locoWeight, blow = living ? Mathf.SmoothStep(0f, 1f, actWeight) : actWeight;
        float legs = living && stance is ThiefStance or ThiefOneStance && actTake is not (ActionTake.DaggerRight or ActionTake.DaggerLeft or ActionTake.DaggerBack) ? 0f : blow; // a captured take would stand a thief up straight
        float act = legs * (1f - Mathf.Clamp01(loco)), state = stateWeight * (1f - legs) * (living ? 1f - loco : 1f);
        float others = state + loco + act;
        float dashShare = others > 0f ? dashWeight : dashWeight > 0f ? 1f : 0f;
        float locoShare = others > 0f ? (1f - dashShare) * loco / others : 0f;
        float actBase = others > 0f ? (1f - dashShare) * act / others : 0f;
        float stateShare = others > 0f ? 1f - dashShare - locoShare - actBase : 0f;
        float fallShare = others + dashWeight > 0f ? fallWeight : fallWeight > 0f ? 1f : 0f;
        float rest = 1f - fallShare;
        mixShare = (stateShare * rest, locoShare * rest, dashShare * rest);
        actShare = actBase * rest;
        topMixer.SetInputWeight(0, mixShare.state);
        topMixer.SetInputWeight(1, mixShare.loco);
        topMixer.SetInputWeight(2, mixShare.dash);
        topMixer.SetInputWeight(3, fallShare * (1f - riseShare));
        topMixer.SetInputWeight(4, fallShare * riseShare);
        topMixer.SetInputWeight(5, actShare);
        layerMixer.SetInputWeight(1, armsPlayable.IsValid() ? mixShare.loco * RunShare * (1f - stepShare) : 0f);
        guardShare = Mathf.SmoothStep(0f, 1f, guardWeight) * (1f - dashShare) * rest;
        guardWalk = guardShare * loco;
        if (guardPlayable.IsValid()) layerMixer.SetInputWeight(2, guardShare);
        layerMixer.SetInputWeight(3, castWeight);
        layerMixer.SetInputWeight(4, blow);
        output.SetWeight(1f);
        if (!graph.IsPlaying()) graph.Play();
    }

    /// <summary>
    /// Refreshes the rest snapshot of non-SyncBones transforms (e.g. after re-equipping weapons).
    /// </summary>
    public void RefreshRestSnapshot()
    {
        if (!restCaptured) return;
        if (Weight <= 0f) { CaptureRestSnapshot(); return; }
        for (int i = 0; i < restBones.Count; i++)
        {
            var entry = restBones[i];
            if (entry.isFinger && entry.bone != null)
                restBones[i] = (entry.bone, entry.bone.localRotation, true);
        }
    }

    // The trunk bones the figure does not pose (NonSyncBoneNames' first): the graph would set them whole at any weight, a jump
    // coming in and out, and swing them under a guard.
    const int TrunkBones = 3;
    public void EaseTrunk(float w)
    {
        if (!restCaptured || w >= 1f) return;
        for (int i = 0; i < TrunkBones; i++)
        {
            var bone = human.Bone(NonSyncBoneNames[i]);
            if (bone == null) continue;
            foreach (var entry in restBones)
                if (entry.bone == bone) bone.localRotation = Quaternion.Slerp(entry.localRotation, bone.localRotation, w);
        }
    }

    public Vector3 RestHipsLocalPosition => restHipsLocalPos;

    public void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }

    bool IsFinishingState() => State == ClipState.IdleOut || State == ClipState.StandUp;

    void BeginIdleOut()
    {
        if (State == ClipState.IdleIn && stateWeight < InterruptInMinWeight)
        {
            State = ClipState.IdleOut;
            FreezeActiveSlot();
            targetWeight = 0f;
            return;
        }

        if (!TryGetIdleClips(stance, out var inClip, out _, out var outClip))
        {
            State = ClipState.IdleOut;
            FreezeActiveSlot();
            targetWeight = 0f;
            return;
        }

        double startTime = 0.0;
        if (State == ClipState.IdleIn && inClip != null && inClip.length > 0f && slots[activeSlot].IsValid())
        {
            float progress = Mathf.Clamp01((float)slots[activeSlot].GetTime() / inClip.length);
            startTime = (1f - progress) * outClip.length;
        }

        EnsureGraphActive();
        State = ClipState.IdleOut;
        targetWeight = 1f;
        PlayClip(outClip, OutSpeed, crossfade: stateWeight > 0f, startTime: startTime);
    }

    void AdvanceCrossfade(float dt)
    {
        if (crossfadeTimer >= CrossFade) return;
        crossfadeTimer = Mathf.Min(CrossFade, crossfadeTimer + dt);
        float t = CrossFade > 0f ? crossfadeTimer / CrossFade : 1f;
        int prev = 1 - activeSlot;
        mixer.SetInputWeight(activeSlot, t);
        mixer.SetInputWeight(prev, 1f - t);
        if (crossfadeTimer >= CrossFade) DisconnectSlot(prev);
    }

    void AdvanceClipState()
    {
        if (activeClip == null || !slots[activeSlot].IsValid()) return;
        double time = slots[activeSlot].GetTime();
        float length = activeClip.length;

        switch (State)
        {
            case ClipState.IdleIn:
                if (time >= length && TryGetIdleClips(stance, out _, out var loopClip, out _))
                {
                    FreezeActiveSlot();
                    State = ClipState.IdleLoop;
                    PlayClip(loopClip, 1f, crossfade: true);
                }
                break;

            case ClipState.SitDown:
                if (time >= length && TryGetSittingClips(out _, out var sitIdle, out _))
                {
                    FreezeActiveSlot();
                    State = ClipState.SitLoop;
                    PlayClip(sitIdle, 1f, crossfade: true);
                }
                break;

            case ClipState.IdleOut:
            case ClipState.StandUp:
                float remaining = activeSpeed > 0f ? (float)Math.Max(0.0, length - time) / activeSpeed : 0f;
                if (remaining <= stateWeight * BlendTime) targetWeight = 0f;
                if (time >= length)
                {
                    FreezeActiveSlot();
                    targetWeight = 0f;
                }
                break;
        }
    }

    void EnsureGraphActive()
    {
        if (Weight <= 0f && !restCaptured) CaptureRestSnapshot();
        output.SetWeight(1f);
        if (!graph.IsPlaying()) graph.Play();
    }

    void ReturnToNone()
    {
        State = ClipState.None;
        living = false;
        chairSit = false;
        stateWeight = 0f;
        targetWeight = 0f;
        activeClip = null;
        clipFinished = false;
        crossfadeTimer = CrossFade;
        DisconnectSlot(0);
        DisconnectSlot(1);
    }

    AnimationClipPlayable Reconnect(Playable parent, int port, AnimationClipPlayable old, AnimationClip clip)
    {
        if (old.IsValid())
        {
            graph.Disconnect(parent, port);
            old.Destroy();
        }
        if (clip == null) return default;
        var playable = CreateClipPlayable(clip, 0f, locoPhase * clip.length); // time driven by Move
        graph.Connect(playable, 0, parent, port);
        return playable;
    }

    void PlayClip(AnimationClip clip, float speed, bool crossfade, double startTime = 0.0)
    {
        if (clip == null) return;
        activeClip = clip;
        activeSpeed = speed;
        clipFinished = false;

        if (!crossfade)
        {
            DisconnectSlot(0);
            DisconnectSlot(1);
            activeSlot = 0;
            slots[0] = CreateClipPlayable(clip, speed, startTime);
            graph.Connect(slots[0], 0, mixer, 0);
            mixer.SetInputWeight(0, 1f);
            mixer.SetInputWeight(1, 0f);
            crossfadeTimer = CrossFade;
            return;
        }

        int prev = activeSlot;
        activeSlot = 1 - activeSlot;
        DisconnectSlot(activeSlot);
        slots[activeSlot] = CreateClipPlayable(clip, speed, startTime);
        graph.Connect(slots[activeSlot], 0, mixer, activeSlot);

        if (slots[prev].IsValid())
        {
            crossfadeTimer = 0f;
            mixer.SetInputWeight(prev, 1f);
            mixer.SetInputWeight(activeSlot, 0f);
        }
        else
        {
            crossfadeTimer = CrossFade;
            mixer.SetInputWeight(activeSlot, 1f);
            mixer.SetInputWeight(prev, 0f);
        }
    }

    AnimationClipPlayable CreateClipPlayable(AnimationClip clip, float speed, double startTime)
    {
        var playable = AnimationClipPlayable.Create(graph, clip);
        playable.SetSpeed(speed);
        playable.SetTime(startTime);
        playable.SetApplyFootIK(false);
        return playable;
    }

    void FreezeActiveSlot()
    {
        clipFinished = true;
        if (activeClip == null || !slots[activeSlot].IsValid()) return;
        slots[activeSlot].SetSpeed(0.0);
        slots[activeSlot].SetTime(activeClip.length);
    }

    void DisconnectSlot(int slot)
    {
        if (!slots[slot].IsValid()) return;
        graph.Disconnect(mixer, slot);
        slots[slot].Destroy();
        slots[slot] = default;
    }

    const int FirstFingerBoneIndex = 5;

    void CaptureRestSnapshot()
    {
        if (hipsBone != null) restHipsLocalPos = hipsBone.localPosition;
        restBones.Clear();
        for (int i = 0; i < NonSyncBoneNames.Length; i++)
        {
            var bone = human.Bone(NonSyncBoneNames[i]);
            if (bone != null) restBones.Add((bone, bone.localRotation, i >= FirstFingerBoneIndex));
        }
        restCaptured = true;
    }

    void RestoreRestSnapshot()
    {
        if (!restCaptured) return;
        if (hipsBone != null) hipsBone.localPosition = restHipsLocalPos;
        for (int i = 0; i < restBones.Count; i++)
        {
            var (bone, rot, _) = restBones[i];
            if (bone != null) bone.localRotation = rot;
        }
        restCaptured = false;
    }

    bool TryGetIdleClips(string stanceName, out AnimationClip inClip, out AnimationClip loopClip, out AnimationClip outClip)
    {
        inClip = null;
        loopClip = null;
        outClip = null;
        if (string.IsNullOrEmpty(stanceName) || stanceName == IdleStances.Normal) return false;

        string sex = human.Female ? "f" : "m";
        var clips = LoadClips(stanceName == CombatCasterStance ? $"{AnimPathPrefix}{sex}_Combate_Caster" : FightingGaits.ContainsKey(stanceName) ? $"{AnimPathPrefix}{sex}_{stanceName.Insert(7, "_")}" : $"{AnimPathPrefix}{sex}_Idle_{stanceName}");
        string loopSuffix = $"Idle_{stanceName}";
        for (int i = 0; i < clips.Length; i++)
        {
            var c = clips[i];
            if (c == null) continue;
            if (c.name.EndsWith("_In", StringComparison.OrdinalIgnoreCase)) inClip = c;
            else if (c.name.EndsWith("_Out", StringComparison.OrdinalIgnoreCase)) outClip = c;
            else if (c.name.EndsWith(loopSuffix, StringComparison.OrdinalIgnoreCase)) loopClip = c;
        }
        return inClip != null && loopClip != null && outClip != null;
    }

    bool TryGetSittingClips(out AnimationClip sitDown, out AnimationClip sitIdle, out AnimationClip standUp)
    {
        sitDown = null;
        sitIdle = null;
        standUp = null;
        if (chairSit)
        {
            sitDown = CapturedTake(ChairSitDown);
            sitIdle = CapturedTake(ChairSitIdle);
            standUp = CapturedTake(ChairStandUp);
            return sitDown != null && sitIdle != null && standUp != null;
        }

        string sex = human.Female ? "f" : "m";
        bool plain = sitStyle == IdleStances.SitsFor(human.Female)[0];
        var clips = LoadClips($"{AnimPathPrefix}{sex}_Sentarse{(plain ? "" : "_" + sitStyle)}");
        for (int i = 0; i < clips.Length; i++)
        {
            var c = clips[i];
            if (c == null) continue;
            if (c.name.EndsWith("SitDown", StringComparison.OrdinalIgnoreCase)) sitDown = c;
            else if (c.name.EndsWith("SitIdle", StringComparison.OrdinalIgnoreCase)) sitIdle = c;
            else if (c.name.EndsWith("StandUp", StringComparison.OrdinalIgnoreCase)) standUp = c;
        }
        return sitDown != null && sitIdle != null && standUp != null;
    }

    static AnimationClip CapturedTake(string name)
    {
        foreach (string file in CapturedFiles)
            foreach (var c in LoadClips(file))
                if (c != null && c.name == name) return c;
        return LoadTake(name); // a take in a file of its own
    }

    // Floor speed of a captured take on this figure: its root motion (normalized by the Humanoid scale) at this body's size.
    float CapturedSpeed(AnimationClip clip) =>
        Mathf.Max(0.1f, new Vector2(clip.averageSpeed.x, clip.averageSpeed.z).magnitude * animator.humanScale * human.transform.lossyScale.x);

    static AnimationClip LoadTake(string file)
    {
        var clips = LoadClips(AnimFolder + file);
        for (int i = 0; i < clips.Length; i++)
            if (clips[i] != null && clips[i].name.EndsWith(file, StringComparison.OrdinalIgnoreCase)) return clips[i];
        return null;
    }

    static AvatarMask armsMask, upperBodyMask;

    // Trunk, head, arms and fingers: a skill's gesture over whatever the legs are doing.
    static AvatarMask UpperBodyMask
    {
        get
        {
            if (upperBodyMask != null) return upperBodyMask;
            upperBodyMask = new AvatarMask();
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                upperBodyMask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head
                    || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                    || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers);
            return upperBodyMask;
        }
    }

    // Arms and fingers only: the weapon grip over the run's class style.
    static AvatarMask ArmsMask
    {
        get
        {
            if (armsMask != null) return armsMask;
            armsMask = new AvatarMask();
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                armsMask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                    || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers);
            return armsMask;
        }
    }

    static AnimationClip[] LoadClips(string resourcePath)
    {
        if (ClipCache.TryGetValue(resourcePath, out var cached)) return cached;
        var loaded = Resources.LoadAll<AnimationClip>(resourcePath) ?? Array.Empty<AnimationClip>();
        ClipCache[resourcePath] = loaded;
        return loaded;
    }

    static Avatar LoadAvatar(string path)
    {
        var avatar = Resources.Load<Avatar>(path);
        if (avatar != null) return avatar;
        var avatars = Resources.LoadAll<Avatar>(path);
        return avatars != null && avatars.Length > 0 ? avatars[0] : null;
    }
}
