using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Routine of an adventurer NPC: rests in Reception, goes to the counter, leaves on the mission, comes back; at its own
// bedtime walks out to its tent or house and comes back when it wakes. Walks inside the building always route through doors
// using GuildHall.Route (BFS on the room/door graph).
// Walking goes through Core's Walker (StepTo): around furniture and other characters, never overlapping anyone (CrowdMember).
public partial class AdventurerNpc : MonoBehaviour
{
    public enum State { Idle, ToCounter, Waiting, ToDoor, OnMission, Returning, ToHome, Home, Escorting, Chatting, Strolling, AskingPlot, Gathering, ToBoard }
    public State Current => state; // read-only, for the PlayMode tests
    public bool AtPlotSpot => state == State.AskingPlot && route.Count == 0 && At(target);
    // The player's own adventurer in adventurer mode: no body of its own, it stands where the player stands and the player walks
    // the routes (the square, the queue); the guild's rules treat it like any other member of a group or a queue.
    public bool PlayerAvatar { get; private set; }
    public const float AvatarSquareArriveMetres = 3.5f; // within this of the square's centre counts as standing in the ring
    public const float AvatarQueueArriveMetres = 1.3f;  // within this of its queue spot counts as standing in the line
    bool NearAvatar(Vector3 p, float metres) => FlatDistance(transform.position, p) <= metres;

    public bool AtPartySquare => state == State.Waiting && change == Change.None
        && (PlayerAvatar ? (partyWaitMode == PartyWaitMode.InSquare || partyWaitMode == PartyWaitMode.ToSquare) && NearAvatar(partySquareCenter, AvatarSquareArriveMetres)
            : partyWaitMode == PartyWaitMode.InSquare && route.Count == 0 && At(target));
    public bool AtCounterSpot => state == State.Waiting
        && (PlayerAvatar ? (partyWaitMode == PartyWaitMode.ToCounter || partyWaitMode == PartyWaitMode.AtCounter) && NearAvatar(CounterDestination, AvatarQueueArriveMetres)
            : partyWaitMode == PartyWaitMode.AtCounter && route.Count == 0 && At(target));

    public Vector3 CounterDestination
    {
        get
        {
            if (route.Count == 0) return target;
            Vector3 last = target;
            foreach (var p in route) last = p;
            return last;
        }
    }

    public void SetCounterSpot(Vector3 spot)
    {
        if (state == State.Waiting && (partyWaitMode == PartyWaitMode.ToCounter || partyWaitMode == PartyWaitMode.AtCounter)
            && FlatDistance(CounterDestination, spot) < 0.01f)
            return;
        Wait(spot);
    }
    public int StrollPlotId => state == State.Strolling ? strollActivePlotId : -1;
    public Vector3? GatherCenter => state == State.Gathering && gatherGroup != null ? gatherGroup.Center : (Vector3?)null; // read-only, for the PlayMode tests
    // Going to the well to fill its canteens or to a campfire to bake bread: walks like a gathering of one, not counted as one.
    public bool OnWellTrip => state == State.Gathering && gatherGroup != null && gatherGroup.Venue == GatherVenue.Well;
    public bool OnCampfireTrip => state == State.Gathering && gatherGroup != null && gatherGroup.Venue == GatherVenue.Campfire;
    public bool OnAlchemyTrip => state == State.Gathering && gatherGroup != null && gatherGroup.Venue == GatherVenue.Alchemy;
    public enum Order { None, Mission, Party }

    public const float EscortDistance = 2.5f;
    public const float EscortCatchUpDistance = 8f;
    public const float GatherChance = 0.15f;
    const float ViewerSquareChance = 0.3f; // a viewer's adventurer, each time its hall rest ends
    public const float TrainChance = 0.15f;
    public const float FairTendChance = 0.5f;
    public const float PrayChance = 0.1f;
    public const int GatherFromHour = 7, GatherToHour = 20;
    public const int FairFromHour = 8, FairToHour = 18;
    public const int PrayFromHour = 7, PrayToHour = 20;
    public const int GatherMaxSize = 5, GatherMaxGroups = 4, TrainMaxSize = 2;
    public const float GatherSpotSpacing = 4f, GatherRingRadius = 1.1f;
    public const float GatherLineMin = 4f, GatherLineMax = 8f;
    public const float GatherStayMin = 30f, GatherStayMax = 90f;
    public const float FairStayMin = 60f, FairStayMax = 120f;
    public const float PrayStayMin = 30f, PrayStayMax = 60f;
    public const float GatherParkChance = 0.5f, GatherParkRadius = 3f;
    public const float GatherWalkTimeout = 60f; // s from the hall door to its spot in the gathering: a spot taken or out of reach ends it
    public const int GatherParkTries = 12;
    public const float WellStandEast = 1.5f, WellStandJitter = 0.6f; // where it stands to fill: east of the well, shifted in z
    public const float CampfireStandRadius = 1.35f; // where a cook stands around a campfire while baking
    public static float? GatherChanceOverride; // test hook
    public static float? TrainChanceOverride; // test hook
    public static float? FairTendChanceOverride; // test hook
    public static float? PrayChanceOverride; // test hook

    // They walk by default and trot to a far destination (GaitRules.Npc); they run only fleeing on a mission (the arena's Flee).
    // shortcut: guild NPCs carry no stat sheet yet, so their trot is the base speed; their own once they get one.
    const float Speed = GaitTuning.WalkSpeed;
    const float TrotSpeed = GaitTuning.StandardSpeed;
    const float StrollMaxSeconds = 150f; // past this a stroll stops pausing and trots the rest of its way
    const float StrollChance = 0.25f; // 0.35 before: with missions of hours the hall emptied (author, 2026-11-19)
    const int StrollStopsMin = 2, StrollStopsMax = 3;
    const float StrollPauseMin = 5f, StrollPauseMax = 15f;
    // Full figure up to 80 m, the one-mesh stand-in beyond, hidden past the open town edge.
    // 25 and 60 before: the author found the stand-in too ugly that close.
    static readonly float FarHideMetres = (float)System.Math.Ceiling(
        TownTuning.OpenTownBaseRadius * (1.0 + TownTuning.Wobble3AmplitudeMax + TownTuning.Wobble5AmplitudeMax));
    public const float DefaultMidLodMetres = 80f; // by how small a figure looks on screen, not by the town size (task 68 had tied it to half the town)
    // Beyond this the worn pieces use their far meshes and their Cloth stops (AdventurerFigure.SetDistant). With the hysteresis
    // and a runner between two checks nobody nearer than ~6 m shows them.
    public const float DetailMetres = 12f;
    const float LodHysteresisMetres = 2f, FarCheckInterval = 0.5f;
    const float GateExitBeyond = 2.5f; // past the gate arch (half-depth 1.2 m) while inside Territory.IsInsideTownBounds (+3 m)
    const float EscortRunSpeed = 15f;    // catch-up sprint beyond EscortCatchUpDistance; within it they keep the Boss's pace
    const float EscortSideOffset = 0.8f; // half-spacing for side-by-side escorts behind the Boss
    const float EscortStopEpsilon = 0.08f;
    const float EscortRadius = 0.32f;    // body radius for the escort's spot beside the Boss
    const float ChatMeetDistance = 1.2f, ChatSideDistance = 0.9f, ChatCheckInterval = 1f;
    const float ChatWeightNormal = 1f, ChatWeightFriend = 2f, ChatWeightRival = 0.5f;
    const float CoupleChatCooldown = 45f;
    const float ChatWalkTimeout = 15f;   // s the pair may take to stand at their spots (shoved or blocked): then the chat is off
    const float GreetDistance = 3f, GreetCooldown = 60f, GreetCheckInterval = 0.5f;
    const float WalkTogetherChance = 0.5f, WalkTogetherOffset = 0.8f;
    const float RecruitEntranceHalfWidth = 1.2f;
    const float GateDirectSouthOffset = 1.5f; // south of the hall front so plaza/road NPCs head straight for the gate
    const float BoardReadMin = 3f, BoardReadMax = 6f;   // s it stands reading the board before it picks
    const float BoardWalkTimeoutSeconds = 60f; // safety fallback so an unreachable board spot never stalls an NPC

    public Adventurer Data;
    public Mission Mission;
    public List<AdventurerNpc> Party; // companions on the current dungeon, including this one; null if going solo
    public Order Pending; // what its viewer asked for, until it reaches the counter
    public string PendingRequestMessage; // optional !pedido message, shown once when the Boss attends the request
    public bool IsViewer => Data.ViewerId != null; // commanded from the chat: never goes to the counter on its own
    public float RestBoost = 1; // one-off factor on the next rest: some traits sulk after the Boss rejects their party
    public float AngryUntil; // Time.time until which an angry NPC stays away from the mission board; transient (not saved)
    public bool IsAngryResting => !IsViewer && Time.time < AngryUntil;
    public bool Visible => shown; // false while away on a mission or asleep at home
    public bool InTown { get; private set; } // out of the hall on the road, at, or on the way to/from home or the gate
    public bool HasPartyTag => figure != null && figure.InParty;
    public Vector3 BubbleAnchor => figure.TagTop; // where its speech bubble sits
    GuildBootstrap guild;
    AdventurerFigure figure;
    State state;
    Vector3 target;
    float wait;
    int escortSlot;
    Gait escortPace; // the pace the figure shows while escorting; elsewhere the figure reads it from the speed
    CrowdMember crowd;
    readonly Walker walker = new Walker();
    Vector3? besideSpot; // the destination it counts as reached from beside it, because someone else stands on it
    readonly Queue<Vector3> route = new Queue<Vector3>();   // waypoints still to walk after target
    readonly Stack<Vector3> trail = new Stack<Vector3>();   // waypoints passed on the way home, walked back in reverse
    readonly Queue<Vector3> idleRoute = new Queue<Vector3>(); // walks newly summoned NPCs from ClassRoom into Reception while Idle
    Vector3 idleTarget;
    bool hasIdleWalk;
    const float CrystalArriveMetres = 0.15f;
    struct StrollWaypoint { public Vector3 Pos; public int PlotId; public int PauseStop; }
    readonly Queue<StrollWaypoint> strollRoute = new Queue<StrollWaypoint>();
    readonly List<GuildBootstrap.StrollStop> strollStops = new List<GuildBootstrap.StrollStop>();
    int strollActivePlotId = -1;
    int strollPauseStop = -1;
    float strollPause;
    Vector3? strollFaceTarget;
    bool strollBought, justStrolled, justGathered, headingToEntrance;
    enum GatherVenue { Plaza, Park, Training, Fair, Temple, Well, Campfire, Alchemy }
    sealed class GatherGroup
    {
        public Vector3 Center;
        public Vector3 FaceTarget;
        public GatherVenue Venue;
        public bool SparResolved;
        public float BaseAngle;
        public readonly List<AdventurerNpc> Members = new List<AdventurerNpc>();
        public float LineTimer;
        public AdventurerNpc LastSpeaker, LastListener;
        public Conversation Conv;
        public Dictionary<string, string> ConvData;
        public int Turn;
    }
    static readonly List<GatherGroup> gatherGroups = new List<GatherGroup>();
    static Vector3? activePartySquareCenter;
    enum PartyWaitMode { None, ToSquare, InSquare, Recruiting, ToCounter, AtCounter }
    PartyWaitMode partyWaitMode;
    Vector3 partySquareCenter;
    float partySquareBaseAngle;
    AdventurerNpc recruitTarget;
    int recruitDestNode = GuildPlan.Outside;
    int recruitDestPlotId = -1;
    int lastRecruitPlotId = -1;
    int forcedSleepDay = -1;
    const float CalledUpWait = 2f; // seconds in the hall before somebody woken for the night dungeon reads the board
    float holdLeft;
    public bool Held => holdLeft > 0f;
    [System.NonSerialized] public bool CameBackWell; // from the mission just resolved: what they say on the way in
    float boardWalkTimer, boardReadLeft;
    public MissionReason Why;      // what decided its last pick at the board, and the contract it is about
    public Mission WhyMission;
    GatherGroup gatherGroup;
    readonly Queue<Vector3> gatherRoute = new Queue<Vector3>();
    float gatherStayLeft;
    bool gatherWalkingOut, gatherArrived;
    float cookTimer;
    int cookBaked;
    CraftRecipe activeBrewRecipe;
    AdventurerNpc chatPartner;
    bool chatLeader;
    ChatTone chatTone;
    float chatTimeLeft, chatLineTimer, nextChatCheck, nextCoupleChat, nextGreetTime, nextGreetCheck;
    float chatWalkTime, gatherWalkTime; // s spent getting to the chat spot / the gathering spot
    int chatTurn;
    Conversation chatConv;
    Dictionary<string, string> chatConvData;
    bool shown = true, hiddenFar, simpleLod, leaving;
    float nextFarCheck;
    Camera viewCam;

    public void Init(GuildBootstrap guild, Adventurer data)
    {
        this.guild = guild;
        Data = data;
        wait = Random.Range(2f, 8f);
        crowd = CrowdMember.Add(gameObject);
        crowd.Presence = () => shown && !PlayerAvatar;
        CreateFigure();
        figure.FaceNow(SaveFormat.StableHash(data.Name) % 360); // no draw from Random: the tests' walks stay as they were
        nextFarCheck = Time.unscaledTime + ((SaveFormat.StableHash(data.Name) & 0x7fffffff) % 500) * 0.001f;
        if (!GuildHall.IsInReception(transform.position, -0.35f))
            BeginIdleWalkToReception();
    }

    bool toCrystal; // walking to the vocation crystal (Data.ClassPending)

    // Reincarnated without a class: walk to the vocation crystal, verify there, then on into the hall.
    void StepToCrystal()
    {
        Vector3 spot = GuildBootstrap.CrystalStandSpot(SaveFormat.StableHash(Data.Name));
        if (FlatDistance(transform.position, spot) < CrystalArriveMetres || At(spot)) // there, or beside whoever stands on it
        {
            guild.VerifyAtCrystal(this);
            BeginIdleWalkToReception();
        }
        else if (!toCrystal)
        {
            SetIdleWalk(spot);
            toCrystal = true;
        }
    }

    readonly GearItem[] dressed = new GearItem[GearTuning.SlotCount]; // the armour the figure was built with

    const float FigureEase = 0.12f; // s: the walker goes from standing to full speed in a frame; what is seen does not

    readonly GearItem[] dressedCivil = new GearItem[GearTuning.CivilSlotCount];
    bool dressedInArmour, onOuting;
    static int lastChangeFrame = -1; // a change of clothes is costly: a party leaving together changes one by one

    // In the guild and the town people wear civil clothes (author, 2026-12-28); the armour goes on once a mission or an outing
    // with the Boss is accepted (AdventurerNpc.Dressing.cs), and comes off once back inside.
    bool InArmour()
    {
        if (change != Change.None) return piecesOn > 0 || Data.ShowsArmourAtHome;
        if (state is not (State.Waiting or State.ToDoor or State.OnMission or State.Escorting)) readied = false;
        if (readied || state == State.Escorting || (Mission != null && state is State.ToDoor or State.OnMission)) onOuting = true;
        else if (state != State.Returning) onOuting = false;
        return onOuting || Data.ShowsArmourAtHome;
    }

    void CreateFigure()
    {
        dressedInArmour = InArmour();
        figure = AdventurerFigure.Create(transform, Data, dressedInArmour);
        figure.EaseSeconds = FigureEase;
        Data.Armour.CopyTo(dressed, 0);
        Data.Civil.CopyTo(dressedCivil, 0);
    }

    bool HasArmourModel(GearItem piece) =>
        AdventurerFigure.ModelOf(piece, Data.Gender == Gender.Female, Data.Class) != AdventurerFigure.ArmourModel.None;

    // A piece bought or found, or the armour put on or off: redrawn at once when it has a model.
    void SyncArmour()
    {
        bool armoured = InArmour(), changed = armoured != dressedInArmour;
        int pieces = change == Change.None || Data.ShowsArmourAtHome ? DressOrder.Length : piecesOn;
        changed |= armoured && pieces != dressedPieces;
        bool redraw = changed && System.Array.Exists(Data.Armour, HasArmourModel);
        for (int i = 0; i < dressedCivil.Length; i++)
            if (dressedCivil[i] != Data.Civil[i]) changed = redraw = true;
        for (int i = 0; i < dressed.Length; i++)
        {
            if (dressed[i] == Data.Armour[i]) continue;
            changed = true;
            redraw |= (armoured || dressedInArmour) && (HasArmourModel(Data.Armour[i]) || HasArmourModel(dressed[i]));
        }
        if (!changed) return;
        if (redraw)
        {
            if (lastChangeFrame == Time.frameCount) return; // next frame
            lastChangeFrame = Time.frameCount;
            figure.Redress(Data, armoured, pieces < DressOrder.Length ? ArmourSoFar(pieces) : null);
        }
        else figure.SyncArmourWeight(Data, armoured);
        dressedInArmour = armoured;
        dressedPieces = pieces;
        Data.Armour.CopyTo(dressed, 0);
        Data.Civil.CopyTo(dressedCivil, 0);
    }

    // A viewer's !estilo: the figure again, from the adventurer's new look seed.
    public void Restyle() => RebuildFigure();

    void RebuildFigure()
    {
        Destroy(figure);
        foreach (Transform child in transform) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        CreateFigure();
        figure.FaceNow(transform.eulerAngles.y);
        SetShown(shown);
    }

    void BeginIdleWalkToReception()
    {
        idleRoute.Clear();
        toCrystal = false;
        var dest = GuildHall.RandomReceptionSpot();
        foreach (var p in GuildHall.Route(transform.position, dest)) idleRoute.Enqueue(p);
        idleRoute.Enqueue(dest);
        idleTarget = idleRoute.Dequeue();
        hasIdleWalk = true;
    }

    void ClearIdleWalk()
    {
        idleRoute.Clear();
        toCrystal = false;
        hasIdleWalk = false;
    }

    void ClearStroll()
    {
        strollRoute.Clear();
        strollStops.Clear();
        strollActivePlotId = -1;
        strollPauseStop = -1;
        strollPause = 0f;
        strollFaceTarget = null;
        strollBought = false;
    }

    public static void ClearGatherings()
    {
        gatherGroups.Clear();
        activePartySquareCenter = null;
    }

    public static void SetActivePartySquareCenter(Vector3? center) => activePartySquareCenter = center;

    public static Vector3 PickPartySquareSpot()
    {
        if (TryPickSquareSpot(out Vector3 center, checkSpacing: true)) return center;
        if (TryPickSquareSpot(out center, checkSpacing: false)) return center;
        return new Vector3(GuildHall.EntranceCenter.x + 3.5f, 1f, Furniture.PlazaCenterZ(GuildHall.EntranceCenter));
    }

    public void LeaveGathering(bool finishCook = true)
    {
        bool wasCampfire = gatherGroup != null && gatherGroup.Venue == GatherVenue.Campfire;
        bool wasAlchemy = gatherGroup != null && gatherGroup.Venue == GatherVenue.Alchemy;
        if (gatherGroup != null)
        {
            gatherGroup.Members.Remove(this);
            if (gatherGroup.LastSpeaker == this) gatherGroup.LastSpeaker = null;
            if (gatherGroup.LastListener == this) gatherGroup.LastListener = null;
            if (gatherGroup.Members.Count == 0) gatherGroups.Remove(gatherGroup);
            gatherGroup = null;
        }
        if (wasCampfire)
        {
            int baked = cookBaked;
            cookBaked = 0;
            cookTimer = 0f;
            if (finishCook && guild != null && Data != null)
                guild.FinishNpcCooking(Data, baked);
        }
        if (wasAlchemy)
        {
            int brewed = cookBaked;
            cookBaked = 0;
            cookTimer = 0f;
            activeBrewRecipe = null;
            if (finishCook && guild != null && Data != null)
                guild.FinishNpcAlchemy(Data, brewed);
        }
        gatherRoute.Clear();
        gatherWalkingOut = false;
        gatherArrived = false;
        gatherStayLeft = 0f;
    }

    // duration counts from reaching the gate (or the door when there is no gate); a party shares the same one to come back together.
    public string LastMissionName { get; private set; }
    public bool Leaving => leaving; // for good, not on a mission
    public float RemainingMissionSeconds => !leaving && (state == State.ToDoor || state == State.OnMission) ? Mathf.Max(0f, wait) : 0f;

    void ClearRecruitAndHold()
    {
        StopChange();
        recruitTarget = null;
        recruitDestNode = GuildPlan.Outside;
        recruitDestPlotId = -1;
        lastRecruitPlotId = -1;
        holdLeft = 0f;
    }

    public void Depart(Mission mission, float duration, List<AdventurerNpc> party = null)
    {
        bool cutShort = ChangingClothes;
        PendingRequestMessage = null;
        LastMissionName = mission?.Name ?? LastMissionName;
        partyWaitMode = PartyWaitMode.None;
        ClearRecruitAndHold();
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        justStrolled = false;
        justGathered = false;
        Mission = mission;
        Party = party;
        leaving = false;
        wait = duration;
        WalkOutToGate();
        if (cutShort) readied = true; // the group or the Boss leaves now: the rest of it goes on along the way
        else ChangeFirst(WalkOutToGate);
    }

    // Restores an adventurer already away on a mission after loading a save, matching one that left by the gate.
    public void ResumeAway(Mission mission, float remainingSeconds, List<AdventurerNpc> party = null)
    {
        PendingRequestMessage = null;
        LastMissionName = mission?.Name ?? LastMissionName;
        partyWaitMode = PartyWaitMode.None;
        ClearRecruitAndHold();
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        justStrolled = false;
        justGathered = false;
        Mission = mission;
        Party = party;
        leaving = false;
        route.Clear();
        trail.Clear();
        wait = Mathf.Max(0f, remainingSeconds);
        SetShown(false);
        InTown = false;
        state = State.OnMission;
        transform.position = guild != null && guild.HasGate ? GateExitPoint() : GuildHall.EntranceOutside;
    }

    // Walks out through the hall and gate, then destroys itself on arrival.
    public void LeaveGuild()
    {
        PendingRequestMessage = null;
        partyWaitMode = PartyWaitMode.None;
        ClearRecruitAndHold();
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        justStrolled = false;
        justGathered = false;
        Mission = null;
        Party = null;
        leaving = true;
        WalkOutToGate();
    }

    // Members already waiting in the square south of the hall go straight to the gate instead of walking back to the door first.
    void WalkOutToGate()
    {
        if (InTown && GuildHall.NodeAt(transform.position) == GuildPlan.Outside && transform.position.z <= GuildHall.EntranceCenter.z - GateDirectSouthOffset)
        {
            GoTo(State.ToDoor, guild != null && guild.HasGate ? GateExitPoint() : GuildHall.EntranceOutside);
            AlongTheStreets();
            return;
        }
        WalkThroughDoors(State.ToDoor, GuildHall.EntranceOutside);
        if (guild != null && guild.HasGate) route.Enqueue(GateExitPoint());
        AlongTheStreets();
    }

    Vector3? handshakeFace;

    public AdventurerFigure Figure => figure;

    // While shaking hands with the player: whom to face (null: done).
    public void LookAtForHandshake(Vector3? at) => handshakeFace = at;

    // One step closer to a point, up to reach of it: false once there.
    public bool StepToward(Vector3 point, float reach, float step)
    {
        Vector3 to = point - transform.position;
        to.y = 0;
        float left = to.magnitude - reach;
        if (left <= 0) return false;
        transform.position += to.normalized * Mathf.Min(step, left);
        return true;
    }

    // Pauses the NPC's movement and routine steps for the given duration (e.g. while replying to a recruiter).
    public void HoldFor(float seconds)
    {
        if (seconds > holdLeft) holdLeft = seconds;
    }

    // Stops any free routine (strolling, gathering, chatting, walking to the board/counter) and holds the NPC idle
    // while waiting for the rest of a Boss-invited outing party.
    public void HoldForInvite(float seconds)
    {
        PendingRequestMessage = null;
        partyWaitMode = PartyWaitMode.None;
        ClearRecruitAndHold();
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        justStrolled = false;
        justGathered = false;
        route.Clear();
        trail.Clear();
        state = State.Idle;
        target = transform.position;
        if (seconds > holdLeft) holdLeft = seconds;
    }

    // Walks to a recruitment candidate wherever they are (GuildHall.Route inside, EntranceOutside to go out or in),
    // keeping the NPC in State.Waiting with PartyWaitMode.Recruiting and re-targeting while moving. Pass null to stop.
    public void ApproachForRecruit(AdventurerNpc other)
    {
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        justStrolled = false;
        justGathered = false;
        holdLeft = 0f;
        state = State.Waiting;
        partyWaitMode = PartyWaitMode.Recruiting;
        if (other == null)
        {
            if (recruitTarget == null && route.Count == 0 && target == transform.position) return;
            recruitTarget = null;
            recruitDestNode = GuildPlan.Outside;
            recruitDestPlotId = -1;
            route.Clear();
            trail.Clear();
            target = transform.position;
            return;
        }
        recruitTarget = other;
        Vector3 dest = other.transform.position;
        int destNode = GuildHall.NodeAt(dest);
        BuildRecruitRoute(dest, destNode, TargetRecruitPlotId(other, dest, destNode));
    }

    // Walks to the stone square in front of the guild and waits in a ring while the party recruits.
    public void WaitAtSquare(Vector3 center, float baseAngle)
    {
        int plotId = state == State.Strolling ? strollActivePlotId : lastRecruitPlotId;
        ClearRecruitAndHold();
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        justStrolled = false;
        justGathered = false;
        partySquareCenter = center;
        partySquareBaseAngle = baseAngle;
        route.Clear();
        trail.Clear();
        state = State.Waiting;
        if (InTown)
        {
            if (plotId >= 0 && guild != null)
            {
                partyWaitMode = PartyWaitMode.ToSquare;
                QueueReturnFromStreet(plotId, null);
                target = route.Dequeue();
                return;
            }
            partyWaitMode = PartyWaitMode.InSquare;
            target = PartyRingSlot();
            return;
        }
        partyWaitMode = PartyWaitMode.ToSquare;
        foreach (var p in GuildHall.Route(transform.position, GuildHall.EntranceOutside))
            route.Enqueue(p);
        route.Enqueue(GuildHall.EntranceOutside);
        target = route.Dequeue();
    }

    // Walks to its spot south of the counter and waits there for the party to depart or disband.
    public void Wait(Vector3 spot)
    {
        ClearRecruitAndHold();
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        justStrolled = false;
        justGathered = false;
        partyWaitMode = PartyWaitMode.ToCounter;
        if (InTown)
        {
            route.Clear();
            trail.Clear();
            route.Enqueue(GuildHall.EntranceOutside);
            foreach (var p in GuildHall.Route(GuildHall.EntranceOutside, spot))
                route.Enqueue(p);
            route.Enqueue(spot);
            state = State.Waiting;
            target = route.Dequeue();
            return;
        }
        WalkThroughDoors(State.Waiting, spot);
    }

    Vector3? askLook; // what it faces while asking; null: the mission counter

    // Walks to a spot and waits there to ask the Boss for a plot (beside the mission counter), or to buy or sell (a trade
    // request, at the shop counter).
    public void AskForPlot(Vector3 spot, Vector3? look = null)
    {
        askLook = look;
        PendingRequestMessage = null;
        partyWaitMode = PartyWaitMode.None;
        ClearRecruitAndHold();
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        justGathered = false;
        WalkThroughDoors(State.AskingPlot, spot);
    }

    public void SendToBed()
    {
        forcedSleepDay = guild != null && guild.Guild != null && !guild.SleepTime(this) ? guild.Guild.Day : -1;
        GoHome();
    }

    // Badly hurt and brought home: already in bed, not walking there.
    public void LieInBed()
    {
        if (guild == null || state is not (State.Idle or State.Returning)) return;
        ClearIdleWalk();
        route.Clear();
        trail.Clear();
        var way = guild.HomeRoute(Data);
        for (int i = 0; i < way.Count - 1; i++) trail.Push(way[i]); // walked back once they get up
        transform.position = target = way[way.Count - 1];
        InTown = true;
        headingToEntrance = false;
        state = State.Home;
        SetShown(false);
        wait = Random.Range(0f, 6f);
    }

    bool AsleepNow => (guild != null && (guild.SleepTime(this) || guild.Guild?.KeepsToBed(Data) == true))
        || (forcedSleepDay >= 0 && guild?.Guild != null && guild.Guild.Day == forcedSleepDay);

    // From wherever it is: walks to the mission board to read and pick a contract before heading to the square or counter.
    public void GoToBoard()
    {
        if (!GuildHall.HallBoard || !GuildHall.HasCounterPlaced)
        {
            Rest();
            return;
        }
        boardWalkTimer = 0f;
        boardReadLeft = Random.Range(BoardReadMin, BoardReadMax);
        Vector3 dest = guild != null ? guild.NextBoardSpot(this) : GuildHall.MissionBoardSpot;
        WalkToHallTarget(State.ToBoard, dest);
    }

    // From wherever it is: from home it first walks back the way it came, then through doors to the queue.
    public void GoToCounter()
    {
        if (!GuildHall.HasCounterPlaced)
        {
            Rest();
            return;
        }
        Vector3 dest = guild != null ? guild.NextCounterQueueSpot(this) : GuildHall.WaitingSpot(0);
        WalkToHallTarget(State.ToCounter, dest);
    }

    void WalkToHallTarget(State next, Vector3 dest)
    {
        partyWaitMode = PartyWaitMode.None;
        ClearRecruitAndHold();
        CancelChat();
        ClearIdleWalk();
        justStrolled = false;
        justGathered = false;
        if ((state == State.Strolling || state == State.Gathering) && InTown && guild != null)
        {
            int plotId = state == State.Strolling ? strollActivePlotId : -1;
            ClearStroll();
            LeaveGathering();
            var suffix = GuildHall.Route(GuildHall.EntranceOutside, dest);
            suffix.Add(dest);
            QueueReturnFromStreet(plotId, suffix);
            state = next;
            target = route.Dequeue();
            return;
        }
        ClearStroll();
        LeaveGathering();
        Walk(next, dest);
    }

    public void Command(Order order)
    {
        Pending = order;
        PendingRequestMessage = null;
        GoToBoard();
    }

    public void Rest()
    {
        PendingRequestMessage = null;
        partyWaitMode = PartyWaitMode.None;
        ClearRecruitAndHold();
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        if (PlayerAvatar)
        {
            route.Clear();
            trail.Clear();
            state = State.Idle;
            return;
        }
        if (InTown)
        {
            GoTo(State.Returning, GuildHall.EntranceOutside);
            route.Enqueue(GuildHall.EntranceCenter);
            AlongTheStreets();
            return;
        }
        WalkThroughDoors(State.Returning, GuildHall.RandomReceptionSpot());
    }

    public void MarkAngryRest()
    {
        if (IsViewer) return;
        AngryUntil = Mathf.Max(AngryUntil, Time.time + (float)Guild.AngryRestSeconds);
    }

    public void Return()
    {
        PendingRequestMessage = null;
        partyWaitMode = PartyWaitMode.None;
        ClearRecruitAndHold();
        if (Guild.IsAngryAtBoss(Data)) MarkAngryRest();
        guild?.SayBack(this);
        CameBackWell = false;
        CancelChat();
        ClearStroll();
        LeaveGathering();
        justStrolled = false;
        justGathered = false;
        if (guild != null && guild.HasGate)
        {
            ReturnToGuildFromGate(GateExitPoint());
            return;
        }
        ClearIdleWalk();
        transform.position = GuildHall.EntranceOutside;
        SetShown(true);
        GoTo(State.Returning, GuildHall.EntranceCenter); // then Rest, once inside
    }

    public void StartEscort(int slot)
    {
        PendingRequestMessage = null;
        partyWaitMode = PartyWaitMode.None;
        ClearRecruitAndHold();
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        justStrolled = false;
        justGathered = false;
        escortSlot = slot;
        route.Clear();
        trail.Clear();
        if (state == State.Home) SetShown(true);
        state = State.Escorting;
        target = transform.position;
        ChangeFirst(null);
    }

    public void StopEscort()
    {
        if (state != State.Escorting) return;
        StopChange();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        if (GuildHall.IsInBuilding(transform.position))
        {
            InTown = false;
            Rest();
            return;
        }
        route.Clear();
        if (transform.position.z < GuildHall.EntranceOutside.z)
        {
            GoTo(State.Returning, GuildHall.EntranceOutside);
            route.Enqueue(GuildHall.EntranceCenter);
        }
        else
        {
            GoTo(State.Returning, GuildHall.EntranceCenter);
        }
        AlongTheStreets();
    }

    public void ReturnToGuildFromGate(Vector3 startPos)
    {
        PendingRequestMessage = null;
        partyWaitMode = PartyWaitMode.None;
        ClearRecruitAndHold();
        if (Guild.IsAngryAtBoss(Data)) MarkAngryRest();
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        justStrolled = false;
        justGathered = false;
        InTown = true;
        transform.position = startPos;
        SetShown(true);
        figure.FaceNow(0f);
        route.Clear();
        trail.Clear();
        GoTo(State.Returning, GuildHall.EntranceOutside);
        route.Enqueue(GuildHall.EntranceCenter);
    }

    Vector3 GateExitPoint() => new Vector3(guild.GateDoorwayCentre.x, 1f, guild.GateDoorwayCentre.z - GateExitBeyond);

    public static float EstimateRoundTripSeconds(Vector3 from, Vector3 gateDoorwayCentre, bool hasGate)
    {
        float outDist = FlatDistance(from, GuildHall.EntranceOutside);
        float backDist = FlatDistance(GuildHall.EntranceOutside, GuildHall.EntranceCenter);
        if (hasGate)
        {
            var gateExit = new Vector3(gateDoorwayCentre.x, 1f, gateDoorwayCentre.z - GateExitBeyond);
            outDist += FlatDistance(GuildHall.EntranceOutside, gateExit);
            backDist += FlatDistance(gateExit, GuildHall.EntranceOutside);
        }
        return WalkSeconds(outDist) + WalkSeconds(backDist);
    }

    static float WalkSeconds(float distance) =>
        distance > GaitTuning.FarMetres ? (distance - GaitTuning.FarMetres) / TrotSpeed + GaitTuning.FarMetres / Speed : distance / Speed;

    float SpeedFor(Vector3 first, Queue<Vector3> rest) => PaceSpeed(RemainingDistance(first, rest));

    const float PartyBriskStopMetres = 3f; // m from destination where a party member drops from trot to walk

    float PaceSpeed(float remainingMetres)
    {
        bool brisk = state == State.ToDoor || (state == State.Waiting && (partyWaitMode is PartyWaitMode.ToSquare or PartyWaitMode.ToCounter or PartyWaitMode.Recruiting));
        if (brisk && remainingMetres > PartyBriskStopMetres) return GearTrot;
        return GaitRules.Speed(GaitRules.Npc(remainingMetres), GearTrot, 1f);
    }

    // Its own trot: the standard one slowed by the kg of its gear (CombatRules.GearSpeed), as the Boss's in the arena; the walk
    // stays the same for all. The escort keeps the Boss's pace instead, so the party moves together.
    float GearTrot => TrotSpeed * CombatRules.GearSpeed(
        Data?.MainHand != null && Adventurer.CanHold(Data.MainHand, Data.OffHand)
            ? new Loadout(Data.MainHand, Data.OffHand, armourKg: WornArmour.Kg(Data.Armour)).Weight : 0f);

    float RemainingDistance(Vector3 first, Queue<Vector3> rest)
    {
        float total = FlatDistance(transform.position, first);
        Vector3 prev = first;
        foreach (var p in rest)
        {
            total += FlatDistance(prev, p);
            prev = p;
        }
        return total;
    }

    void GoTo(State next, Vector3 to) { state = next; target = to; route.Clear(); }

    void WalkThroughDoors(State next, Vector3 to)
    {
        route.Clear();
        foreach (var p in GuildHall.Route(transform.position, to)) route.Enqueue(p);
        route.Enqueue(to);
        state = next;
        target = route.Dequeue();
    }

    // Through the waypoints passed on the way home (none if it never left the hall), then through doors to the destination.
    void Walk(State next, Vector3 to)
    {
        if (state == State.Home) SetShown(true);
        route.Clear();
        Vector3 pivot = transform.position;
        while (trail.Count > 0)
        {
            pivot = trail.Pop();
            route.Enqueue(pivot);
        }
        foreach (var p in GuildHall.Route(pivot, to)) route.Enqueue(p);
        route.Enqueue(to);
        state = next;
        target = route.Dequeue();
    }

    void QueueReturnFromStreet(int plotId, List<Vector3> afterEntrance)
    {
        route.Clear();
        trail.Clear();
        foreach (var p in guild.StrollReturnToEntrance(transform.position, plotId))
            route.Enqueue(p);
        if (afterEntrance == null) return;
        for (int i = 0; i < afterEntrance.Count; i++)
        {
            if (i == 0 && route.Count > 0 && FlatDistance(afterEntrance[i], GuildHall.EntranceOutside) < 0.05f) continue;
            route.Enqueue(afterEntrance[i]);
        }
    }

    void GoHome()
    {
        PendingRequestMessage = null;
        int plotId = state == State.Strolling ? strollActivePlotId : lastRecruitPlotId;
        partyWaitMode = PartyWaitMode.None;
        ClearRecruitAndHold();
        CancelChat();
        ClearIdleWalk();
        LeaveGathering();
        justStrolled = false;
        justGathered = false;
        ClearStroll();
        if (InTown && guild != null)
        {
            headingToEntrance = true;
            QueueReturnFromStreet(plotId, guild.HomeRoute(Data));
            state = State.ToHome;
            target = route.Dequeue();
            return;
        }
        headingToEntrance = false;
        route.Clear();
        trail.Clear();
        foreach (var p in GuildHall.Route(transform.position, GuildHall.EntranceOutside)) route.Enqueue(p);
        foreach (var p in guild.HomeRoute(Data)) route.Enqueue(p);
        state = State.ToHome;
        target = route.Dequeue();
    }

    void SetShown(bool visible)
    {
        shown = visible;
        if (!shown)
        {
            figure.Show(false);
            return;
        }
        UpdateDistance(force: true);
    }

    void UpdateDistance(bool force = false)
    {
        if (!shown || PlayerAvatar) return;
        if (!force && Time.unscaledTime < nextFarCheck) return;
        nextFarCheck = Time.unscaledTime + FarCheckInterval;
        if (!viewCam || !viewCam.isActiveAndEnabled)
        {
            viewCam = GraphicsApplier.GuildCamera ? GraphicsApplier.GuildCamera : GraphicsApplier.ActiveCamera; // never the tutorial portrait's camera
            if (!viewCam) viewCam = FindAnyObjectByType<Camera>();
        }
        if (!viewCam)
        {
            simpleLod = false;
            hiddenFar = false;
            figure.SetLod(false);
            figure.SetDistant(false);
            if (!figure.Visible) figure.Show(true);
            return;
        }
        float sqr = (transform.position - viewCam.transform.position).sqrMagnitude;
        float fullDist = GameSettings.EffectiveFigureDistance;
        float farBase = Mathf.Max(FarHideMetres, fullDist + LodHysteresisMetres);
        float farLimit = hiddenFar ? farBase - LodHysteresisMetres : farBase;
        float midLimit = simpleLod ? fullDist - LodHysteresisMetres : fullDist;
        hiddenFar = sqr > farLimit * farLimit;
        simpleLod = sqr > midLimit * midLimit;
        float detail = GameSettings.EffectiveFigureDetailDistance - (figure.Distant ? LodHysteresisMetres : 0f);
        figure.SetDistant(sqr > detail * detail);
        figure.SetLod(simpleLod);
        if (figure.Visible != !hiddenFar) figure.Show(!hiddenFar);
    }

    public static void RefreshAllDistances()
    {
        var npcs = FindObjectsByType<AdventurerNpc>();
        for (int i = 0; i < npcs.Length; i++)
            npcs[i].UpdateDistance(force: true);
    }

    // Makes this NPC the player's stand-in: invisible, glued to the player, with its state only changed by the guild's rules.
    public void MakeAvatar()
    {
        PlayerAvatar = true;
        figure.Show(false);
    }

    void StepAvatar()
    {
        transform.position = guild.PlayerPosition;
        InTown = false;
        // Whatever the rules ask it to walk to (Rest, the board, home) is the player's own walking: it simply stands free.
        if (state is not (State.Waiting or State.ToDoor or State.OnMission))
        {
            state = State.Idle;
            partyWaitMode = PartyWaitMode.None;
            route.Clear();
            hasIdleWalk = false;
        }
    }

    void Update()
    {
        if (GuildBootstrap.Paused || (guild != null && (guild.MainMenuOpen || guild.CreatorOpen))) return;
        if (timedPropLeft > 0f)
        {
            timedPropLeft -= Time.deltaTime;
            if (timedPropLeft <= 0f) ClearTradeProp();
        }
        if (PlayerAvatar) { StepAvatar(); return; }
        crowd.Body.Moving = false;
        Step();
        if (!crowd.Body.Moving) // standing: whoever is on its own spot holds it against those passing by
        {
            crowd.Body.Ghost = false;
            crowd.Body.Rank = At(target) ? HoldRank() : CrowdTuning.IdleRank;
        }
        UpdateDistance();
        figure.SetInParty(state == State.Escorting);
        SyncArmour();
        figure.Sync(Data); // rank plate and weapons in hand follow ascensions and loot
        bool inLine = ((state == State.Waiting && partyWaitMode == PartyWaitMode.AtCounter) || state == State.AskingPlot) && At(target);
        Vector3? face = BossTalkFace != null ? BossTalkFace : handshakeFace != null ? handshakeFace : inLine ? (state == State.AskingPlot && askLook != null ? askLook
                : GuildHall.CounterAcross(transform.position))
            : state == State.ToBoard && At(target) ? new Vector3(GuildHall.MissionBoardSpot.x, 1f, GuildHall.MissionBoardSpot.z)
            : state == State.Escorting ? EscortFacingTarget()
            : state == State.Chatting && chatPartner != null ? chatPartner.transform.position
            : state == State.Strolling && strollPause > 0f ? strollFaceTarget
            : state == State.Gathering && gatherGroup != null && !gatherWalkingOut && At(target)
                ? (HasFixedSpot(gatherGroup.Venue) ? gatherGroup.FaceTarget : gatherGroup.Center)
            : state == State.Waiting && partyWaitMode == PartyWaitMode.InSquare && At(target) ? partySquareCenter
            : state == State.Waiting && partyWaitMode == PartyWaitMode.Recruiting && recruitTarget != null && At(target) ? recruitTarget.transform.position
            : (Vector3?)null;
        figure.Pace = state == State.Escorting && change == Change.None ? escortPace : null;
        ReachForPiece();
        figure.Tick(Time.deltaTime, face, inLine);
        figure.HoldDressing();
    }

    void OnDestroy()
    {
        ClearTradeProp();
        CancelChat();
        LeaveGathering(finishCook: false);
    }

    // Set every frame by the Boss while this one's card is open (E): it stops where it is and faces him, like Skyrim.
    public Vector3? BossTalkFace;

    void Step()
    {
        if (BossTalkFace != null) return;
        if (holdLeft > 0f)
        {
            holdLeft -= Time.deltaTime;
            if (holdLeft > 0f) return;
            holdLeft = 0f;
        }
        if (change != Change.None) { StepChange(); return; }
        TryGreet();
        if (state == State.Chatting)
        {
            StepChatting();
            return;
        }
        if (state == State.Escorting)
        {
            StepEscorting();
            return;
        }
        if (state == State.Strolling)
        {
            StepStrolling();
            return;
        }
        if (state == State.Gathering)
        {
            StepGathering();
            return;
        }
        if (state == State.Home)
        {
            // Up when its sleep is over, a moment later, and back to the hall.
            if (AsleepNow) return;
            forcedSleepDay = -1;
            wait -= Time.deltaTime;
            if (wait <= 0) Walk(State.Returning, GuildHall.EntrancePoint);
            return;
        }
        if (state == State.ToHome && !AsleepNow)
        {
            forcedSleepDay = -1;
            if (headingToEntrance)
            {
                var toHall = new Queue<Vector3>();
                if (FlatDistance(target, GuildHall.EntranceOutside) >= 0.05f)
                {
                    foreach (var p in route)
                    {
                        toHall.Enqueue(p);
                        if (FlatDistance(p, GuildHall.EntranceOutside) < 0.05f) break;
                    }
                }
                toHall.Enqueue(GuildHall.EntranceCenter);
                route.Clear();
                foreach (var p in toHall) route.Enqueue(p);
                trail.Clear();
                headingToEntrance = false;
                state = State.Returning;
                return;
            }
            Walk(State.Returning, GuildHall.EntrancePoint);
            return;
        } // its sleep ended on the way
        if (state == State.Idle || state == State.OnMission)
        {
            if (state == State.Idle && Data.ClassPending) StepToCrystal();
            if (state == State.Idle && hasIdleWalk)
            {
                if (StepTo(idleTarget, SpeedFor(idleTarget, idleRoute), idleRoute.Count == 0))
                {
                    if (idleRoute.Count > 0) idleTarget = idleRoute.Dequeue();
                    else ClearIdleWalk();
                }
                if (hasIdleWalk) return;
            }
            if (state == State.Idle && Data.ClassPending) return; // the walk just ended: bed or an outing must not claim it before it verifies
            // Keep adventurers assigned to a Boss-prepared outing waiting in the hall until departure or cancellation.
            if (state == State.Idle && guild.IsPreparedForOuting(Data)) return;
            // Bedtime: idle in the hall, it goes home to sleep (never a viewer's adventurer).
            if (state == State.Idle && !hasIdleWalk && guild.GoesToBed(this)) { GoHome(); return; }
            bool calledUp = guild != null && guild.IsCalledUp(this);
            if (calledUp && state == State.Idle) wait = Mathf.Min(wait, CalledUpWait);
            if (state == State.Idle && !IsViewer && !hasIdleWalk && !calledUp && Time.time >= nextChatCheck)
            {
                nextChatCheck = Time.time + ChatCheckInterval;
                if (TryStartBreadPurchase()) return;
                if (TryStartPotionPurchase()) return;
                if (TryStartChat()) return;
            }
            wait -= Time.deltaTime;
            if (wait > 0) return;
            if (state == State.Idle)
            {
                if (TryStartWellTrip()) return;
                if (Data.Bread < NeedsTuning.BuyBelow && Data.Copper >= NeedsTuning.BreadPrice)
                {
                    if (TryStartBreadPurchase()) return;
                    if (Data.Hunger < NeedsTuning.EatBelow && Data.Bread <= 0)
                        guild?.TryBuyBreadForNpc(Data);
                }
                if (TryStartPotionPurchase()) return;
                if (TryStartCookTrip()) return;
                if (TryStartAlchemistTrip()) return;
                if (IsViewer)
                {
                    // Waits for its viewer's next command in the hall or chatting on the square, where the stream sees it; never further.
                    if (CanGatherNow() && Random.value < ViewerSquareChance && TryStartGathering(squareOnly: true)) return;
                    ResetIdleWait();
                    return;
                }
                bool canOutingIdle = !calledUp && !justStrolled && !justGathered && guild != null && !IsViewer
                    && !guild.IsPreparedForOuting(Data) && !guild.GoesToBed(this);
                float fairChance = FairTendChanceOverride ?? FairTendChance;
                if (canOutingIdle && CanTendFairNow()
                    && (fairChance >= 1f || Random.value < fairChance) && TryStartFair())
                    return;
                float prayChance = PrayChanceOverride ?? PrayChance;
                if (canOutingIdle && CanPrayNow()
                    && (prayChance >= 1f || Random.value < prayChance) && TryStartTemple())
                    return;
                float trainChance = TrainChanceOverride ?? TrainChance * (Guild.Wants(Data, GoalKind.Ascend) ? (float)DriveTuning.TrainingFactor : 1f);
                if (canOutingIdle && CanTrainNow()
                    && (trainChance >= 1f || Random.value < trainChance) && TryStartTraining())
                    return;
                float gatherChance = GatherChanceOverride ?? GatherChance;
                if (canOutingIdle && CanGatherNow()
                    && (gatherChance >= 1f || Random.value < gatherChance) && TryStartGathering())
                    return;
                if (canOutingIdle && Random.value < StrollChance && TryStartStroll())
                    return;
                justStrolled = false;
                justGathered = false;
                if (!calledUp && guild?.Guild?.MoodOf(Data) == Mood.Sad && Random.value < DriveTuning.SadStayChance) // not today
                {
                    ResetIdleWait();
                    return;
                }
                if (IsAngryResting || (guild != null && guild.InAnyParty(this))) // a group member waits for its group, not another job
                {
                    ResetIdleWait();
                    return;
                }
                GoToBoard();
            }
            else
            {
                guild.ReturnFromMission(this); // with a party, it also brings the others back
                if (this && gameObject.activeSelf) Return();
            }
            return;
        }

        if (state == State.ToBoard)
        {
            if (!GuildHall.HallBoard || !GuildHall.HasCounterPlaced)
            {
                boardWalkTimer = 0f;
                route.Clear();
                trail.Clear();
                Rest();
                return;
            }
            boardWalkTimer += Time.deltaTime;
            if (boardWalkTimer >= BoardWalkTimeoutSeconds)
            {
                boardWalkTimer = 0f;
                route.Clear();
                trail.Clear();
                state = State.Waiting;
                guild.RequestMission(this);
                return;
            }
        }
        // Waiting also walks: goes to the square ring while recruiting, approaches candidates, or goes to its queue spot south of the counter.
        if (state == State.Waiting && partyWaitMode == PartyWaitMode.InSquare)
            target = PartyRingSlot();
        else if (state == State.Waiting && partyWaitMode == PartyWaitMode.Recruiting)
            UpdateRecruitTarget();
        if (!StepTo(target, SpeedFor(target, route), route.Count == 0)) return;
        if (FlatDistance(target, GuildHall.EntranceCenter) < 0.05f)
            InTown = state == State.ToHome
                || (state == State.ToDoor && guild != null && guild.HasGate)
                || (state == State.Waiting && partyWaitMode == PartyWaitMode.ToSquare)
                || (state == State.Waiting && partyWaitMode == PartyWaitMode.Recruiting
                    && route.Count > 0 && GuildHall.NodeAt(route.Peek()) == GuildPlan.Outside); // out on the road or way home; back in otherwise
        if (route.Count > 0)
        {
            if (state == State.ToHome)
            {
                if (headingToEntrance)
                {
                    if (FlatDistance(target, GuildHall.EntranceOutside) < 0.05f)
                    {
                        headingToEntrance = false;
                        trail.Clear();
                        trail.Push(target);
                    }
                }
                else
                {
                    trail.Push(target);
                }
            }
            target = route.Dequeue();
            return;
        }

        switch (state)
        {
            case State.Waiting:
                if (partyWaitMode == PartyWaitMode.ToSquare)
                {
                    partyWaitMode = PartyWaitMode.InSquare;
                    target = PartyRingSlot();
                }
                else if (partyWaitMode == PartyWaitMode.ToCounter)
                {
                    partyWaitMode = PartyWaitMode.AtCounter;
                }
                break;
            case State.ToBoard:
                if ((boardReadLeft -= Time.deltaTime) > 0f) break; // reading
                boardWalkTimer = 0f;
                state = State.Waiting;
                guild.RequestMission(this); // picks and reserves a paper, then goes to square or counter queue
                break;
            case State.ToCounter:
                state = State.Waiting;
                guild.RequestMission(this); // decides: Depart, Rest or Wait with the party
                break;
            case State.ToDoor:
                if (leaving)
                {
                    gameObject.SetActive(false);
                    Destroy(gameObject);
                    break;
                }
                SetShown(false);
                InTown = false;
                state = State.OnMission; // the wait was already set by Depart
                break;
            case State.Returning:
                if (FlatDistance(target, GuildHall.EntranceCenter) < 0.05f) { Rest(); break; } // back inside: now to a Reception spot
                state = State.Idle;
                ResetIdleWait();
                break;
            case State.ToHome:
                state = State.Home; // inside the tent or the house: asleep until morning
                SetShown(false);
                wait = Random.Range(0f, 6f);
                break;
        }
    }

    static int TargetRecruitPlotId(AdventurerNpc target, Vector3 dest, int destNode) =>
        target != null && destNode == GuildPlan.Outside && dest.z > GuildHall.EntranceOutside.z ? target.StrollPlotId : -1;

    void UpdateRecruitTarget()
    {
        if (recruitTarget == null) return;
        if (!recruitTarget || !recruitTarget.Visible)
        {
            recruitTarget = null;
            recruitDestNode = GuildPlan.Outside;
            recruitDestPlotId = -1;
            route.Clear();
            target = transform.position;
            return;
        }
        Vector3 dest = recruitTarget.transform.position;
        int destNode = GuildHall.NodeAt(dest);
        int plotId = TargetRecruitPlotId(recruitTarget, dest, destNode);
        if (plotId >= 0)
        {
            if (plotId != recruitDestPlotId)
            {
                BuildRecruitRoute(dest, destNode, plotId);
                return;
            }
            if (route.Count == 0)
                target = dest;
            return;
        }
        // Outdoors the recruiter stays in front of the hall: never beside or behind it (straight walks there cross walls).
        if (destNode == GuildPlan.Outside) dest.z = Mathf.Min(dest.z, GuildHall.EntranceOutside.z);
        if (destNode != recruitDestNode || recruitDestPlotId >= 0)
        {
            BuildRecruitRoute(dest, destNode);
            return;
        }
        if (route.Count == 0)
            target = dest;
    }

    void BuildRecruitRoute(Vector3 dest, int destNode, int plotId = -1)
    {
        recruitDestNode = destNode;
        recruitDestPlotId = plotId;
        Vector3 pos = transform.position;
        int selfNode = GuildHall.NodeAt(pos);
        if (plotId >= 0) lastRecruitPlotId = plotId;
        else if (selfNode != GuildPlan.Outside || pos.z <= GuildHall.EntranceOutside.z) lastRecruitPlotId = -1;
        route.Clear();
        trail.Clear();
        if (plotId >= 0)
        {
            if (selfNode != GuildPlan.Outside)
            {
                foreach (var p in GuildHall.Route(pos, GuildHall.EntranceOutside)) route.Enqueue(p);
            }
            if (guild != null)
            {
                foreach (var p in guild.RouteToPlotFront(plotId)) route.Enqueue(p);
            }
            route.Enqueue(dest);
            target = route.Dequeue();
            return;
        }
        bool inEntranceCorridor = Mathf.Abs(pos.x - GuildHall.EntranceCenter.x) <= RecruitEntranceHalfWidth
            && pos.z > GuildHall.EntranceOutside.z && pos.z <= GuildHall.EntranceCenter.z;
        bool destBeyondEntrance = dest.z < GuildHall.EntranceOutside.z
            || Mathf.Abs(dest.x - GuildHall.EntranceCenter.x) > RecruitEntranceHalfWidth;

        if (selfNode != GuildPlan.Outside && destNode != GuildPlan.Outside)
        {
            foreach (var p in GuildHall.Route(pos, dest)) route.Enqueue(p);
        }
        else if (selfNode != GuildPlan.Outside)
        {
            foreach (var p in GuildHall.Route(pos, GuildHall.EntranceOutside)) route.Enqueue(p);
            if (destBeyondEntrance) route.Enqueue(GuildHall.EntranceOutside);
        }
        else if (destNode != GuildPlan.Outside)
        {
            if (!inEntranceCorridor) route.Enqueue(GuildHall.EntranceOutside);
            foreach (var p in GuildHall.Route(GuildHall.EntranceOutside, dest)) route.Enqueue(p);
        }
        else
        {
            if (inEntranceCorridor && destBeyondEntrance) route.Enqueue(GuildHall.EntranceOutside);
        }
        route.Enqueue(dest);
        target = route.Dequeue();
    }

    bool TryStartStroll()
    {
        if (guild == null) return false;
        int count = Random.Range(StrollStopsMin, StrollStopsMax + 1);
        var stops = guild.PickStrollStops(Data, count);
        if (stops == null || stops.Count == 0) return false;

        BeginStroll(stops, 0f);
        TryBringStrollCompanion(stops);
        return true;
    }

    void TryBringStrollCompanion(List<GuildBootstrap.StrollStop> stops)
    {
        var g = guild?.Guild;
        if (g == null) return;
        Adventurer partnerData = g.PartnerOf(Data);
        AdventurerNpc companion = null;
        int bestFriendAff = Guild.FriendAffinity - 1;
        foreach (var other in guild.NpcsThisFrame())
        {
            if (other == this || other.state != State.Idle || other.hasIdleWalk || other.IsViewer) continue;
            if (guild.IsPreparedForOuting(other.Data) || guild.SaidYesToTheBoss(other) || guild.GoesToBed(other)) continue;
            if (!GuildHall.IsInReception(other.transform.position)) continue;
            if (partnerData != null && other.Data == partnerData) { companion = other; break; }
            int aff = g.Affinity(Data, other.Data);
            if (aff >= Guild.FriendAffinity && aff > bestFriendAff)
            {
                bestFriendAff = aff;
                companion = other;
            }
        }
        if (companion != null && Random.value < WalkTogetherChance)
            companion.BeginStroll(stops, WalkTogetherOffset);
    }

    void BeginStroll(List<GuildBootstrap.StrollStop> stops, float sideOffset)
    {
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        route.Clear();
        trail.Clear();

        strollStops.AddRange(stops);
        foreach (var p in GuildHall.Route(transform.position, GuildHall.EntranceOutside))
            strollRoute.Enqueue(new StrollWaypoint { Pos = p, PlotId = -1, PauseStop = -1 });
        strollRoute.Enqueue(new StrollWaypoint { Pos = GuildHall.EntranceOutside, PlotId = -1, PauseStop = -1 });

        var townPoints = new List<StrollWaypoint>();
        for (int k = 0; k < stops.Count; k++)
        {
            double fromAngle = k == 0 ? TownTuning.MainAvenueAngle : stops[k - 1].PlazaAngle;
            if (k > 0 && stops[k - 1].PlotId >= 0)
            {
                foreach (var p in guild.PlotStreetToPlaza(stops[k - 1].PlotId))
                    townPoints.Add(new StrollWaypoint { Pos = p, PlotId = stops[k - 1].PlotId, PauseStop = -1 });
            }
            var arc = guild.PlazaArcPoints(fromAngle, stops[k].PlazaAngle);
            for (int i = 0; i < arc.Count; i++)
            {
                if (i == 0 && k > 0 && stops[k - 1].PlotId >= 0 && (stops[k].PlotId >= 0 || arc.Count > 1)) continue;
                int pause = stops[k].PlotId < 0 && i == arc.Count - 1 ? k : -1;
                townPoints.Add(new StrollWaypoint { Pos = arc[i], PlotId = -1, PauseStop = pause });
            }
            if (stops[k].PlotId >= 0)
            {
                var into = guild.PlotStreetFromPlaza(stops[k].PlotId);
                for (int i = 0; i < into.Count; i++)
                {
                    int pause = i == into.Count - 1 ? k : -1;
                    townPoints.Add(new StrollWaypoint { Pos = into[i], PlotId = stops[k].PlotId, PauseStop = pause });
                }
            }
        }

        var last = stops[stops.Count - 1];
        if (last.PlotId >= 0)
        {
            foreach (var p in guild.PlotStreetToPlaza(last.PlotId))
                townPoints.Add(new StrollWaypoint { Pos = p, PlotId = last.PlotId, PauseStop = -1 });
        }
        var backArc = guild.PlazaArcPoints(last.PlazaAngle, TownTuning.MainAvenueAngle);
        for (int i = 0; i < backArc.Count; i++)
        {
            if (i == 0 && last.PlotId >= 0) continue;
            townPoints.Add(new StrollWaypoint { Pos = backArc[i], PlotId = -1, PauseStop = -1 });
        }

        for (int i = 0; i < townPoints.Count; i++)
        {
            var wp = townPoints[i];
            if (sideOffset != 0f)
            {
                Vector3 prev = i > 0 ? townPoints[i - 1].Pos : GuildHall.EntranceOutside;
                Vector3 next = i + 1 < townPoints.Count ? townPoints[i + 1].Pos : GuildHall.EntranceOutside;
                Vector3 dir = wp.Pos - prev;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f)
                {
                    dir = next - wp.Pos;
                    dir.y = 0f;
                }
                if (dir.sqrMagnitude >= 0.0001f)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, dir.normalized);
                    wp.Pos += side * sideOffset;
                }
            }
            strollRoute.Enqueue(wp);
        }
        strollRoute.Enqueue(new StrollWaypoint { Pos = GuildHall.EntranceOutside, PlotId = -1, PauseStop = -1 });

        strollStartedAt = Time.time;
        state = State.Strolling;
        AdvanceStrollTarget();
    }

    // For test reports: where a strolling NPC is and what is left of its walk.
    public string MoveDebug => $"at {transform.position} to {target}, stroll legs left {strollRoute.Count}, pause {strollPause:0.0}s, stroll stepped {Time.time - lastStrollStep:0}s ago, stroll started {Time.time - strollStartedAt:0}s ago, state {state}";
    float lastStrollStep, strollStartedAt;

    bool AdvanceStrollTarget()
    {
        if (strollRoute.Count == 0) return false;
        var wp = strollRoute.Dequeue();
        target = wp.Pos;
        strollActivePlotId = wp.PlotId;
        strollPauseStop = wp.PauseStop;
        return true;
    }

    float RemainingStrollLegDistance()
    {
        float total = FlatDistance(transform.position, target);
        if (strollPauseStop >= 0) return total;
        Vector3 prev = target;
        foreach (var wp in strollRoute)
        {
            total += FlatDistance(prev, wp.Pos);
            if (wp.PauseStop >= 0) break;
            prev = wp.Pos;
        }
        return total;
    }

    void FinishStroll()
    {
        ClearStroll();
        justStrolled = true;
        GoTo(State.Returning, GuildHall.EntranceCenter);
    }

    void StepStrolling()
    {
        lastStrollStep = Time.time;
        if (guild != null && guild.GoesToBed(this)) { GoHome(); return; }
        if (strollPause > 0f)
        {
            strollPause -= Time.deltaTime;
            if (strollPause > 0f) return;
            strollFaceTarget = null;
            if (!AdvanceStrollTarget()) { FinishStroll(); return; }
        }
        bool late = Time.time - strollStartedAt > StrollMaxSeconds; // a long stroll in a big town: skip the remaining stops and hurry back
        float speed = late ? GearTrot : PaceSpeed(RemainingStrollLegDistance());
        if (!StepTo(target, speed, strollPauseStop >= 0 || strollRoute.Count == 0)) return;
        if (FlatDistance(target, GuildHall.EntranceCenter) < 0.05f) InTown = true;
        if (strollPauseStop >= 0 && late) strollPauseStop = -1;
        if (strollPauseStop >= 0)
        {
            var stop = strollStops[strollPauseStop];
            strollPause = Random.Range(StrollPauseMin, StrollPauseMax);
            strollFaceTarget = stop.FaceTarget;
            strollPauseStop = -1;
            guild?.SayStroll(this);
            if (stop.IsShop && !strollBought && guild != null)
            {
                strollBought = true;
                guild.BuyAtShops(Data);
            }
            return;
        }
        if (!AdvanceStrollTarget()) FinishStroll();
    }

    bool IsRainOrStorm()
    {
        var g = guild?.Guild;
        if (g == null) return false;
        return g.Weather == Weather.Rain || g.Weather == Weather.Storm;
    }

    bool CanGatherNow()
    {
        var g = guild?.Guild;
        if (g == null) return false;
        double hour = g.Hour;
        return hour >= GatherFromHour && hour < GatherToHour && !IsRainOrStorm();
    }

    bool CanTrainNow()
    {
        var g = guild?.Guild;
        if (g == null) return false;
        return CanGatherNow() && g.FinishedSiteCount(GuildSiteKind.TrainingGround) > 0 && g.CanTrainToday(Data);
    }

    bool CanTendFairNow()
    {
        var g = guild?.Guild;
        if (g == null) return false;
        double hour = g.Hour;
        return hour >= FairFromHour && hour < FairToHour && !IsRainOrStorm()
            && g.FinishedSiteCount(GuildSiteKind.Fair) > 0 && g.RentsStallToday(Data);
    }

    bool CanPrayNow()
    {
        var g = guild?.Guild;
        if (g == null || Data == null) return false;
        double hour = g.Hour;
        return hour >= PrayFromHour && hour < PrayToHour && !IsRainOrStorm()
            && !Data.Blessed && Data.Copper >= Guild.TempleOffering
            && g.FinishedSiteCount(GuildSiteKind.Temple) > 0;
    }

    static void PruneGatherGroups()
    {
        for (int i = gatherGroups.Count - 1; i >= 0; i--)
        {
            var group = gatherGroups[i];
            group.Members.RemoveAll(m => !m || m.state != State.Gathering);
            if (group.Members.Count == 0) gatherGroups.RemoveAt(i);
        }
    }

    // Thirsty with no full canteen, or holding a newly bought empty canteen: walks to the well to fill what it carries.
    bool TryStartWellTrip()
    {
        var g = guild?.Guild;
        if (g == null) return false;
        bool thirstyNeed = Data.Thirst < NeedsTuning.DrinkBelow && Data.Water <= 0;
        if (thirstyNeed) guild.BuyCanteen(Data);
        bool fillSpare = !thirstyNeed && Data.EmptyCanteens > 0 && !IsViewer && !guild.IsPreparedForOuting(Data) && !guild.GoesToBed(this);
        if (!g.NeedsWellTrip(Data) && !fillSpare) return false;
        Vector3 well = Furniture.WellSpot(GuildHall.EntranceCenter);
        var group = new GatherGroup
        {
            Center = new Vector3(well.x + WellStandEast, 1f, well.z + Random.Range(-WellStandJitter, WellStandJitter)),
            FaceTarget = new Vector3(well.x, 1f, well.z),
            Venue = GatherVenue.Well,
        };
        gatherGroups.Add(group);
        BeginGathering(group);
        return true;
    }

    // Cook NPC below CookStockBread: buys wheat if needed, then walks to the nearer campfire to bake bread.
    bool TryStartCookTrip()
    {
        var g = guild?.Guild;
        if (g == null || Data == null || guild.IsPreparedForOuting(Data) || guild.GoesToBed(this)) return false;
        if (Data.MainJobLevel(MainJob.Cook) <= 0 || Data.Bread >= NeedsTuning.CookStockBread) return false;
        if (Data.Wheat < NeedsTuning.WheatPerBread) guild.TryBuyWheatForNpc(Data);
        if (Data.Wheat < NeedsTuning.WheatPerBread) return false;
        Vector3 fire = guild.NearestCampfireSpot(transform.position);
        float angle = Random.Range(0f, Mathf.PI * 2f);
        var group = new GatherGroup
        {
            Center = new Vector3(fire.x + Mathf.Cos(angle) * CampfireStandRadius, 1f, fire.z + Mathf.Sin(angle) * CampfireStandRadius),
            FaceTarget = new Vector3(fire.x, 1f, fire.z),
            Venue = GatherVenue.Campfire,
        };
        cookTimer = 0f;
        cookBaked = 0;
        gatherGroups.Add(group);
        BeginGathering(group);
        return true;
    }

    // Alchemist NPC needing potions/stock buys reagents from guild stock and walks to the nearest Alchemy Table to brew.
    bool TryStartAlchemistTrip()
    {
        var g = guild?.Guild;
        if (g == null || Data == null || guild.IsPreparedForOuting(Data) || guild.GoesToBed(this)) return false;
        if (Data.MainJobLevel(MainJob.Alchemist) <= 0) return false;
        var recipe = g.PickNpcBrewRecipe(Data);
        if (recipe == null && (Data.Potions < Guild.AlchemistStockPotions || Data.Antidotes < 2))
        {
            guild.TryBuyReagentsForNpc(Data);
            recipe = g.PickNpcBrewRecipe(Data);
        }
        if (recipe == null) return false;
        Vector3 bench = guild.NearestAlchemySpot(transform.position, out Vector3 front);
        float zOff = ((AdventurersGuild.Core.SaveFormat.StableHash(Data.Name) & 7) - 3.5f) * 0.07f;
        var group = new GatherGroup
        {
            Center = front != Vector3.zero ? new Vector3(bench.x, 1f, bench.z) + front : new Vector3(bench.x + 1.15f, 1f, bench.z + zOff),
            FaceTarget = new Vector3(bench.x, 1f, bench.z),
            Venue = GatherVenue.Alchemy,
        };
        cookTimer = 0f;
        cookBaked = 0;
        activeBrewRecipe = recipe;
        gatherGroups.Add(group);
        BeginGathering(group);
        return true;
    }

    bool TryStartTemple()
    {
        var g = guild?.Guild;
        if (g == null || Data == null || Data.Blessed || Data.Copper < Guild.TempleOffering
            || g.FinishedSiteCount(GuildSiteKind.Temple) <= 0)
            return false;
        PruneGatherGroups();

        var spots = guild != null ? guild.TemplePraySpotsWithFacing() : null;
        if (spots == null || spots.Count == 0) return false;

        var free = new List<(Vector3 spot, Vector3 facing)>(spots.Count);
        for (int i = 0; i < spots.Count; i++)
        {
            bool taken = false;
            for (int j = 0; j < gatherGroups.Count; j++)
            {
                var group = gatherGroups[j];
                if (group.Venue == GatherVenue.Temple && FlatDistance(group.Center, spots[i].spot) < 0.25f)
                {
                    taken = true;
                    break;
                }
            }
            if (!taken) free.Add(spots[i]);
        }
        var pool = free.Count > 0 ? free : spots;
        var pick = pool[Random.Range(0, pool.Count)];
        var chosen = new GatherGroup
        {
            Center = pick.spot,
            FaceTarget = pick.spot + pick.facing * 2f,
            Venue = GatherVenue.Temple,
            BaseAngle = 0f,
            LineTimer = 0f,
        };
        gatherGroups.Add(chosen);
        BeginGathering(chosen, PrayStayMin, PrayStayMax);
        return true;
    }

    bool TryStartFair()
    {
        var g = guild?.Guild;
        if (g == null || !g.RentsStallToday(Data)) return false;
        PruneGatherGroups();

        var stalls = guild != null ? guild.FairStallSpotsWithFacing() : null;
        if (stalls == null || stalls.Count == 0) return false;

        var free = new List<(Vector3 spot, Vector3 facing)>(stalls.Count);
        for (int i = 0; i < stalls.Count; i++)
        {
            bool taken = false;
            for (int j = 0; j < gatherGroups.Count; j++)
            {
                var group = gatherGroups[j];
                if (group.Venue == GatherVenue.Fair && FlatDistance(group.Center, stalls[i].spot) < 0.25f)
                {
                    taken = true;
                    break;
                }
            }
            if (!taken) free.Add(stalls[i]);
        }
        if (free.Count == 0) return false;

        var pick = free[Random.Range(0, free.Count)];
        var chosen = new GatherGroup
        {
            Center = pick.spot,
            FaceTarget = pick.spot + pick.facing * 2f,
            Venue = GatherVenue.Fair,
            BaseAngle = 0f,
            LineTimer = 0f,
        };
        gatherGroups.Add(chosen);
        BeginGathering(chosen, FairStayMin, FairStayMax);
        return true;
    }

    bool TryStartTraining()
    {
        var g = guild?.Guild;
        if (g == null || !g.CanTrainToday(Data)) return false;
        PruneGatherGroups();

        GatherGroup rivalGroup = null, openGroup = null;
        foreach (var group in gatherGroups)
        {
            if (group.Venue != GatherVenue.Training || group.SparResolved || group.Members.Count != 1) continue;
            var other = group.Members[0];
            if (other != null && other.Data != null && g.Affinity(Data, other.Data) <= Guild.RivalAffinity)
            {
                rivalGroup = group;
                break;
            }
            if (openGroup == null) openGroup = group;
        }

        GatherGroup chosen = rivalGroup ?? openGroup;
        if (chosen == null)
        {
            var trainingCenters = guild != null ? guild.FinishedSiteCenters(GuildSiteKind.TrainingGround) : null;
            if (trainingCenters == null || trainingCenters.Count == 0 || !TryPickParkSpot(trainingCenters, out Vector3 center))
                return false;
            chosen = new GatherGroup
            {
                Center = center,
                Venue = GatherVenue.Training,
                BaseAngle = Random.Range(0f, Mathf.PI * 2f),
                LineTimer = Random.Range(GatherLineMin, GatherLineMax),
            };
            gatherGroups.Add(chosen);
        }

        BeginGathering(chosen);
        return true;
    }

    bool TryStartGathering(bool squareOnly = false)
    {
        var g = guild?.Guild;
        if (g == null) return false;
        PruneGatherGroups();

        Adventurer partner = g.PartnerOf(Data);
        GatherGroup partnerGroup = null, friendGroup = null, openGroup = null;
        int nonTrainingGroups = 0;
        bool anyParkGroup = false;
        foreach (var group in gatherGroups)
        {
            if (group.Venue == GatherVenue.Training || HasFixedSpot(group.Venue)) continue;
            nonTrainingGroups++;
            if (group.Venue == GatherVenue.Park) anyParkGroup = true;
            if (squareOnly && group.Venue == GatherVenue.Park) continue;
            if (group.Members.Count >= GatherMaxSize) continue;
            bool hasRival = false, hasPartner = false, hasFriend = false;
            foreach (var member in group.Members)
            {
                if (g.Affinity(Data, member.Data) <= Guild.RivalAffinity)
                {
                    hasRival = true;
                    break;
                }
                if (partner != null && member.Data == partner) hasPartner = true;
                else if (g.Affinity(Data, member.Data) >= Guild.FriendAffinity) hasFriend = true;
            }
            if (hasRival) continue;
            if (hasPartner && partnerGroup == null) partnerGroup = group;
            else if (hasFriend && friendGroup == null) friendGroup = group;
            else if (openGroup == null) openGroup = group;
        }

        GatherGroup chosen = partnerGroup ?? friendGroup ?? openGroup;
        if (chosen == null)
        {
            int maxGroups = GatherMaxGroups + Guild.ParkGatherGroups * g.FinishedSiteCount(GuildSiteKind.Park);
            if (nonTrainingGroups >= maxGroups) return false;
            var parkCenters = guild != null ? guild.FinishedParkCenters() : null;
            bool hasParks = !squareOnly && parkCenters != null && parkCenters.Count > 0;
            bool tryParkFirst = hasParks && (Random.value < GatherParkChance || (nonTrainingGroups > 0 && !anyParkGroup));
            Vector3 center;
            bool inPark = false;
            if (tryParkFirst && TryPickParkSpot(parkCenters, out center))
                inPark = true;
            else if (!TryPickSquareSpot(out center))
            {
                if (!tryParkFirst && hasParks && TryPickParkSpot(parkCenters, out center))
                    inPark = true;
                else
                    return false;
            }
            chosen = new GatherGroup
            {
                Center = center,
                Venue = inPark ? GatherVenue.Park : GatherVenue.Plaza,
                BaseAngle = Random.Range(0f, Mathf.PI * 2f),
                LineTimer = Random.Range(GatherLineMin, GatherLineMax),
            };
            gatherGroups.Add(chosen);
        }

        BeginGathering(chosen);
        return true;
    }

    bool GatheringIndoors => gatherGroup != null && GuildHall.NodeAt(gatherGroup.Center) != GuildPlan.Outside;

    void BeginGathering(GatherGroup group, float stayMin = GatherStayMin, float stayMax = GatherStayMax)
    {
        CancelChat();
        ClearIdleWalk();
        ClearStroll();
        LeaveGathering();
        route.Clear();
        trail.Clear();

        gatherGroup = group;
        group.Members.Add(this);
        gatherStayLeft = Random.Range(stayMin, stayMax);
        gatherArrived = false;
        gatherWalkTime = 0f;
        gatherRoute.Clear();
        state = State.Gathering;
        if (GatheringIndoors) // a table bought for the hall: from room to room, never through the street
        {
            InTown = false;
            gatherWalkingOut = true;
            foreach (var p in GuildHall.Route(transform.position, group.Center)) gatherRoute.Enqueue(p);
            gatherRoute.Enqueue(group.Center);
            target = gatherRoute.Dequeue();
            return;
        }
        if (transform.position.z <= GuildHall.EntranceOutside.z)
        {
            InTown = true;
            gatherWalkingOut = false;
            target = GatherSlotFor(group, this);
            return;
        }
        gatherWalkingOut = true;
        foreach (var p in GuildHall.Route(transform.position, GuildHall.EntranceOutside))
            gatherRoute.Enqueue(p);
        gatherRoute.Enqueue(GuildHall.EntranceOutside);
        target = gatherRoute.Dequeue();
    }

    void FinishGathering()
    {
        LeaveGathering();
        justGathered = true;
        if (InTown)
        {
            GoTo(State.Returning, GuildHall.EntranceOutside);
            route.Enqueue(GuildHall.EntranceCenter);
        }
        else
        {
            // Still inside the hall when interrupted: route back to Reception through interior doors.
            Rest();
        }
    }

    void StepGathering()
    {
        if (gatherGroup == null) { FinishGathering(); return; }
        if (guild != null && guild.GoesToBed(this)) { GoHome(); return; }
        if (IsRainOrStorm() && gatherGroup.Venue != GatherVenue.Well && gatherGroup.Venue != GatherVenue.Campfire && gatherGroup.Venue != GatherVenue.Alchemy) { FinishGathering(); return; } // thirst and crafting do not wait

        if (gatherWalkingOut)
        {
            // Called while already past the door: its route does not cross the entrance.
            bool indoors = GatheringIndoors;
            if (!indoors && !InTown && GuildHall.NodeAt(transform.position) == GuildPlan.Outside && transform.position.z < GuildHall.EntranceCenter.z) InTown = true;
            // How far it still is counts to the gathering itself, not just to the door: a far one is trotted to from the start.
            float speed = PaceSpeed(RemainingDistance(target, gatherRoute) + (indoors ? 0f : FlatDistance(GuildHall.EntranceOutside, gatherGroup.Center)));
            if (!StepTo(target, speed, false)) return;
            if (!indoors && FlatDistance(target, GuildHall.EntranceCenter) < 0.05f) InTown = true;
            if (gatherRoute.Count > 0)
            {
                target = gatherRoute.Dequeue();
                return;
            }
            gatherWalkingOut = false;
            target = GatherSlotFor(gatherGroup, this);
            return;
        }

        target = GatherSlotFor(gatherGroup, this);
        if (StepTo(target, PaceSpeed(FlatDistance(transform.position, target)))) gatherArrived = true; // trots there while far
        if (!gatherArrived)
        {
            gatherWalkTime += Time.deltaTime;
            if (gatherWalkTime > GatherWalkTimeout) FinishGathering();
            return;
        }
        if (gatherGroup.Venue == GatherVenue.Well)
        {
            guild.FillCanteensAtWell(Data);
            FinishGathering();
            return;
        }
        if (gatherGroup.Venue == GatherVenue.Campfire)
        {
            var g = guild?.Guild;
            if (g == null || Data.Bread >= NeedsTuning.CookStockBread || Data.Wheat < NeedsTuning.WheatPerBread)
            {
                FinishGathering();
                return;
            }
            cookTimer += Time.deltaTime;
            while (cookTimer >= (float)NeedsTuning.CookSeconds && Data.Bread < NeedsTuning.CookStockBread && g.Cook(Data))
            {
                cookTimer -= (float)NeedsTuning.CookSeconds;
                cookBaked++;
                ShowTradeProp(ConsumableKind.Food, 2.2f);
                figure?.Gesture();
                if (cookBaked == 1 || Data.Bread >= NeedsTuning.CookStockBread)
                    guild?.ShowNpcTradeBubble(this, "¡Pan recién horneado!");
            }
            if (Data.Bread >= NeedsTuning.CookStockBread || Data.Wheat < NeedsTuning.WheatPerBread)
                FinishGathering();
            return;
        }
        if (gatherGroup.Venue == GatherVenue.Alchemy)
        {
            var g = guild?.Guild;
            activeBrewRecipe ??= g?.PickNpcBrewRecipe(Data);
            if (g == null || activeBrewRecipe == null || !Guild.NpcHasPotionInputs(Data, activeBrewRecipe))
            {
                FinishGathering();
                return;
            }
            cookTimer += Time.deltaTime;
            while (cookTimer >= (float)Guild.BrewSeconds && activeBrewRecipe != null && g.NpcBrewPotion(Data, activeBrewRecipe))
            {
                cookTimer -= (float)Guild.BrewSeconds;
                cookBaked++;
                var kind = activeBrewRecipe.ProductId == Guild.AntidoteId ? ConsumableKind.Antidote
                    : activeBrewRecipe.ProductId == Guild.ManaPotionId ? ConsumableKind.ManaPotion
                    : activeBrewRecipe.ProductId == Guild.VigorPotionId ? ConsumableKind.VigorPotion
                    : ConsumableKind.HealthPotion;
                ShowTradeProp(kind, 2.2f);
                figure?.Gesture();
                guild?.ShowNpcTradeBubble(this, "¡Poción lista!");
                activeBrewRecipe = g.PickNpcBrewRecipe(Data);
            }
            if (activeBrewRecipe == null)
                FinishGathering();
            return;
        }

        // First arrived member advances the group's speech timer so it ticks once per group per frame.
        AdventurerNpc driver = null;
        int arrivedCount = 0;
        for (int i = 0; i < gatherGroup.Members.Count; i++)
        {
            var m = gatherGroup.Members[i];
            if (m != null && m.state == State.Gathering && m.gatherArrived)
            {
                if (driver == null) driver = m;
                arrivedCount++;
            }
        }
        if (driver == this && arrivedCount >= 2 && gatherGroup.Venue != GatherVenue.Training && gatherGroup.Venue != GatherVenue.Fair && gatherGroup.Venue != GatherVenue.Temple)
        {
            gatherGroup.LineTimer -= Time.deltaTime;
            if (gatherGroup.LineTimer <= 0f)
            {
                gatherGroup.LineTimer = Random.Range(GatherLineMin, GatherLineMax);
                SpeakInGathering(gatherGroup);
            }
        }

        gatherStayLeft -= Time.deltaTime;
        if (gatherStayLeft <= 0f)
        {
            if (gatherArrived && guild?.Guild != null)
            {
                if (gatherGroup.Venue == GatherVenue.Park)
                {
                    var others = new List<Adventurer>(gatherGroup.Members.Count);
                    for (int i = 0; i < gatherGroup.Members.Count; i++)
                    {
                        var m = gatherGroup.Members[i];
                        if (m != null && m != this && m.state == State.Gathering && m.gatherArrived && m.Data != null)
                            others.Add(m.Data);
                    }
                    guild.Guild.ApplyParkGathering(Data, others);
                }
                else if (gatherGroup.Venue == GatherVenue.Training && !gatherGroup.SparResolved)
                {
                    AdventurerNpc other = null;
                    for (int i = 0; i < gatherGroup.Members.Count; i++)
                    {
                        var m = gatherGroup.Members[i];
                        if (m != null && m != this && m.state == State.Gathering && m.gatherArrived && m.Data != null)
                        {
                            other = m;
                            break;
                        }
                    }
                    if (other != null && guild.Guild.Affinity(Data, other.Data) <= Guild.RivalAffinity)
                    {
                        var sparRng = new System.Random(Random.Range(int.MinValue, int.MaxValue));
                        var winner = guild.Guild.ResolveSpar(Data, other.Data, sparRng);
                        gatherGroup.SparResolved = true;
                        guild.SaySparVictory(winner == Data ? this : other);
                    }
                    else
                    {
                        guild.Guild.ApplyTraining(Data);
                    }
                }
                else if (gatherGroup.Venue == GatherVenue.Temple)
                {
                    guild.Guild.Pray(Data);
                }
            }
            FinishGathering();
        }
    }

    static Vector3 RingSlot(Vector3 center, float baseAngle, int index, int count)
    {
        count = Mathf.Max(1, count);
        index = Mathf.Max(0, index);
        float angle = baseAngle + (Mathf.PI * 2f * index) / count;
        return new Vector3(
            center.x + Mathf.Cos(angle) * GatherRingRadius,
            1f,
            center.z + Mathf.Sin(angle) * GatherRingRadius);
    }

    Vector3 PartyRingSlot()
    {
        int index = 0, count = 1;
        if (guild != null && guild.TryGetPartySlot(this, out int i, out int c))
        {
            index = i;
            count = c;
        }
        return RingSlot(partySquareCenter, partySquareBaseAngle, index, count);
    }

    // One person on its own spot, facing FaceTarget (a stall, the altar, the well, a campfire); the other venues are rings.
    static bool HasFixedSpot(GatherVenue venue) => venue is GatherVenue.Fair or GatherVenue.Temple or GatherVenue.Well or GatherVenue.Campfire or GatherVenue.Alchemy;

    static Vector3 GatherSlotFor(GatherGroup group, AdventurerNpc member) =>
        HasFixedSpot(group.Venue)
            ? group.Center
            : RingSlot(group.Center, group.BaseAngle, group.Members.IndexOf(member), group.Members.Count);

    void SpeakInGathering(GatherGroup group)
    {
        if (guild == null || group == null) return;
        var arrived = new List<AdventurerNpc>(group.Members.Count);
        for (int i = 0; i < group.Members.Count; i++)
        {
            var m = group.Members[i];
            if (m != null && m.state == State.Gathering && m.gatherArrived) arrived.Add(m);
        }
        if (arrived.Count < 2) return;

        // Mid-exchange the previous listener answers the previous speaker; otherwise a new pair starts a new exchange.
        bool continuing = group.Conv != null && group.Turn < group.Conv.lineas.Length
            && arrived.Contains(group.LastSpeaker) && arrived.Contains(group.LastListener);
        AdventurerNpc speaker, listener;
        if (continuing) { speaker = group.LastListener; listener = group.LastSpeaker; }
        else
        {
            int speakerIdx = Random.Range(0, arrived.Count);
            if (arrived[speakerIdx] == group.LastSpeaker)
                speakerIdx = (speakerIdx + Random.Range(1, arrived.Count)) % arrived.Count;
            speaker = arrived[speakerIdx];
            listener = arrived[(speakerIdx + Random.Range(1, arrived.Count)) % arrived.Count];
            ChatTone tone = guild.RollChatTone(speaker.Data, listener.Data);
            guild.RecordGatheringChat(speaker, listener, tone);
            group.Conv = guild.PickConversation(speaker.Data, listener.Data, tone, out group.ConvData);
            group.Turn = 0;
            if (group.Conv == null) { guild.SaySmallTalk(speaker, tone, listener.Data.ShownName); group.LastSpeaker = speaker; return; }
        }
        group.LastSpeaker = speaker;
        group.LastListener = listener;
        guild.SayConversationTurn(speaker, group.Conv, group.Turn++, listener, group.ConvData);
    }

    // shortcut: the square's size and its benches and lamps are copied from Furniture.Square by hand; if that layout changes,
    // update these numbers (or have Furniture.Square expose its obstacles, as it does the well and the campfire).
    static bool TryPickSquareSpot(out Vector3 center, bool checkSpacing = true)
    {
        Vector3 door = GuildHall.EntranceCenter;
        float doorX = door.x, doorZ = door.z;
        float plazaCenterZ = Furniture.PlazaCenterZ(door);
        float plazaNorthZ = plazaCenterZ + 5.0f;
        float plazaSouthZ = plazaCenterZ - 5.0f;
        float roadHalf = GuildBootstrap.MainRoadWidth * 0.5f;

        const float EdgeMargin = GatherRingRadius + 0.3f;
        float minX = -9.0f + EdgeMargin;
        float maxX = 9.0f - EdgeMargin;
        float minZ = plazaSouthZ + EdgeMargin;
        float maxZ = plazaNorthZ - EdgeMargin;

        var candidates = new List<Vector3>();
        for (float x = minX; x <= maxX + 0.01f; x += 0.5f)
        {
            for (float z = minZ; z <= maxZ + 0.01f; z += 0.5f)
            {
                var p = new Vector3(x, 1f, z);
                if (!IsSquareSpotFree(p, plazaCenterZ, plazaNorthZ, plazaSouthZ, doorX, roadHalf)) continue;
                bool farEnough = true;
                if (checkSpacing)
                {
                    for (int i = 0; i < gatherGroups.Count; i++)
                    {
                        if (gatherGroups[i].Venue != GatherVenue.Well && gatherGroups[i].Venue != GatherVenue.Campfire && gatherGroups[i].Venue != GatherVenue.Alchemy && FlatDistance(p, gatherGroups[i].Center) < GatherSpotSpacing)
                        {
                            farEnough = false;
                            break;
                        }
                    }
                    if (farEnough && activePartySquareCenter is Vector3 partyCenter && FlatDistance(p, partyCenter) < GatherSpotSpacing)
                        farEnough = false;
                }
                if (farEnough) candidates.Add(p);
            }
        }
        if (candidates.Count == 0)
        {
            center = Vector3.zero;
            return false;
        }
        center = candidates[Random.Range(0, candidates.Count)];
        return true;
    }

    static bool TryPickParkSpot(List<Vector3> parkCenters, out Vector3 center)
    {
        if (parkCenters != null && parkCenters.Count > 0)
        {
            for (int attempt = 0; attempt < GatherParkTries; attempt++)
            {
                Vector3 park = parkCenters[Random.Range(0, parkCenters.Count)];
                Vector2 offset = Random.insideUnitCircle * GatherParkRadius;
                var p = new Vector3(park.x + offset.x, 1f, park.z + offset.y);
                bool farEnough = true;
                for (int i = 0; i < gatherGroups.Count; i++)
                {
                    if (FlatDistance(p, gatherGroups[i].Center) < GatherSpotSpacing)
                    {
                        farEnough = false;
                        break;
                    }
                }
                if (farEnough && activePartySquareCenter is Vector3 partyCenter && FlatDistance(p, partyCenter) < GatherSpotSpacing)
                    farEnough = false;
                if (farEnough)
                {
                    center = p;
                    return true;
                }
            }
        }
        center = Vector3.zero;
        return false;
    }

    static bool IsSquareSpotFree(Vector3 p, float plazaCenterZ, float plazaNorthZ, float plazaSouthZ, float doorX, float roadHalf)
    {
        Vector2 pt = new Vector2(p.x, p.z);
        if (DistancePointToSegment2D(pt, new Vector2(doorX, plazaNorthZ), new Vector2(0f, plazaSouthZ)) < 1.7f + GatherRingRadius + 0.1f)
            return false;
        Vector3 well = Furniture.WellSpot(GuildHall.EntranceCenter), fire = Furniture.PlazaCampfireSpot(GuildHall.EntranceCenter), alchemy = Furniture.PlazaAlchemySpot(GuildHall.EntranceCenter);
        if (Vector2.Distance(pt, new Vector2(well.x, well.z)) < 2.6f) return false;
        if (Vector2.Distance(pt, new Vector2(fire.x, fire.z)) < 2.2f) return false;
        if (Vector2.Distance(pt, new Vector2(alchemy.x, alchemy.z)) < 2.2f) return false;
        if (Vector2.Distance(pt, new Vector2(-5.5f, plazaCenterZ + 2.9f)) < 2.2f) return false;
        if (Vector2.Distance(pt, new Vector2(-3.2f, plazaCenterZ - 2.4f)) < 2.2f) return false;
        if (Vector2.Distance(pt, new Vector2(5.6f, plazaCenterZ - 0.4f)) < 2.2f) return false;
        if (Vector2.Distance(pt, new Vector2(7.3f, plazaCenterZ + 0.8f)) < 1.8f) return false;
        if (Vector2.Distance(pt, new Vector2(7.6f, plazaCenterZ - 0.4f)) < 1.8f) return false;
        if (Vector2.Distance(pt, new Vector2(-9.2f, plazaCenterZ + 0.2f)) < 1.8f) return false;
        if (Vector2.Distance(pt, new Vector2(9.2f, plazaCenterZ + 0.2f)) < 1.8f) return false;
        if (Vector2.Distance(pt, new Vector2(-8.6f, plazaCenterZ - 4.4f)) < 1.8f) return false;
        if (Vector2.Distance(pt, new Vector2(8.6f, plazaCenterZ - 4.4f)) < 1.8f) return false;
        if (Vector2.Distance(pt, new Vector2(-(roadHalf + 0.45f), plazaCenterZ - 5.4f)) < 1.8f) return false;
        return true;
    }

    static float DistancePointToSegment2D(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 1e-6f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + ab * t);
    }

    bool IsWalkOrIdleState() => shown && (state == State.Idle || state == State.ToBoard || state == State.ToCounter || state == State.ToDoor
        || state == State.Returning || state == State.ToHome || state == State.Escorting || state == State.Strolling);

    void TryGreet()
    {
        if (guild == null || guild.Guild == null || !IsWalkOrIdleState()) return;
        if (Time.time < nextGreetTime || Time.time < nextGreetCheck) return;
        nextGreetCheck = Time.time + GreetCheckInterval;
        Adventurer partner = guild.Guild.PartnerOf(Data);
        foreach (var other in guild.NpcsThisFrame())
        {
            if (other == this || !other.IsWalkOrIdleState()) continue;
            if (Time.time < other.nextGreetTime) continue;
            if (partner != other.Data && guild.Guild.Affinity(Data, other.Data) < Guild.FriendAffinity) continue;
            if (FlatDistance(transform.position, other.transform.position) > GreetDistance) continue;
            nextGreetTime = Time.time + GreetCooldown;
            other.nextGreetTime = Time.time + GreetCooldown;
            guild.Greet(this, other.Data.ShownName);
            return;
        }
    }

    bool CanChatBase() =>
        state == State.Idle && !hasIdleWalk && !IsViewer && guild != null
        && !guild.IsPreparedForOuting(Data) && !guild.GoesToBed(this)
        && GuildHall.IsInReception(transform.position);

    bool TryStartChat()
    {
        if (!CanChatBase()) return false;
        var g = guild.Guild;
        Adventurer partnerData = g?.PartnerOf(Data);
        bool needSocial = Data.Social < NeedsTuning.ChatBelow + (g?.MoodOf(Data) == Mood.Happy ? DriveTuning.HappyChatMargin : 0);
        if (!needSocial && (partnerData == null || Time.time < nextCoupleChat)) return false;

        float maxDist = (float)NeedsTuning.ChatRadius;
        var candidates = new List<(AdventurerNpc npc, float weight)>();
        float totalWeight = 0f;
        foreach (var other in guild.NpcsThisFrame())
        {
            if (other == this || !other.CanChatBase()) continue;
            bool isPartner = partnerData != null && other.Data == partnerData;
            if (needSocial)
            {
                bool otherEligible = other.Data.Social < NeedsTuning.ChatBelow
                    || (isPartner && Time.time >= nextCoupleChat && Time.time >= other.nextCoupleChat);
                if (!otherEligible) continue;
            }
            else if (!isPartner || Time.time < other.nextCoupleChat)
                continue;
            if (FlatDistance(transform.position, other.transform.position) > maxDist) continue;
            float weight = ChatWeightNormal;
            if (g != null)
            {
                int aff = g.Affinity(Data, other.Data);
                if (isPartner || aff >= Guild.FriendAffinity) weight = ChatWeightFriend;
                else if (aff <= Guild.RivalAffinity) weight = ChatWeightRival;
            }
            candidates.Add((other, weight));
            totalWeight += weight;
        }
        if (candidates.Count == 0) return false;
        AdventurerNpc chosen = candidates[candidates.Count - 1].npc;
        if (candidates.Count > 1)
        {
            float roll = Random.Range(0f, totalWeight);
            float acc = 0f;
            foreach (var c in candidates)
            {
                acc += c.weight;
                if (roll <= acc) { chosen = c.npc; break; }
            }
        }
        StartChatPair(chosen);
        return true;
    }

    void StartChatPair(AdventurerNpc partner)
    {
        Vector3 fwd = figure != null ? figure.Facing : Vector3.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 spot = GuildHall.ClampReceptionSpot(transform.position + fwd * ChatMeetDistance);
        if (FlatDistance(transform.position, spot) < 0.8f)
        {
            Vector3 toOther = partner.transform.position - transform.position;
            toOther.y = 0f;
            Vector3 altDir = toOther.sqrMagnitude > 0.001f ? toOther.normalized : -fwd;
            spot = GuildHall.ClampReceptionSpot(transform.position + altDir * ChatMeetDistance);
        }

        ChatTone tone = guild.RollChatTone(Data, partner.Data);
        BeginChatMember(partner, leader: true, transform.position, guild.RollChatDuration(), tone);
        chatConv = guild.PickConversation(Data, partner.Data, tone, out chatConvData);
        partner.BeginChatMember(this, leader: false, spot, 0f, tone);
        guild.LogSocialChatStart(Data, partner.Data);
    }

    void BeginChatMember(AdventurerNpc partner, bool leader, Vector3 dest, float duration, ChatTone tone)
    {
        ClearIdleWalk();
        route.Clear();
        trail.Clear();
        state = State.Chatting;
        chatPartner = partner;
        chatLeader = leader;
        chatTone = tone;
        target = dest;
        chatTimeLeft = duration;
        chatLineTimer = 0f;
        chatTurn = 0;
        chatWalkTime = 0f;
    }

    GameObject handTradeProp;
    float timedPropLeft;
    bool handTradeActive;
    ConsumableKind handTradeKind;
    public bool HasHandTradeProp => handTradeProp != null;
    public bool InHandTrade => state == State.Chatting && handTradeActive;

    public void ShowTradeProp(ConsumableKind kind, float autoClearSeconds = 0f)
    {
        ClearTradeProp();
        var anchor = figure != null ? figure.HandAnchor(1) : null;
        if (anchor == null) return;
        handTradeProp = Furniture.BuildConsumableProp(kind, "ObjetoIntercambio");
        var t = handTradeProp.transform;
        t.SetParent(anchor, false);
        t.localPosition = new Vector3(0f, -0.05f, 0.045f);
        t.localRotation = Quaternion.identity;
        t.localScale = Vector3.one;
        timedPropLeft = autoClearSeconds;
    }

    public void ClearTradeProp()
    {
        timedPropLeft = 0f;
        if (handTradeProp != null)
        {
            handTradeProp.SetActive(false);
            Destroy(handTradeProp);
            handTradeProp = null;
        }
    }

    bool TryStartBreadPurchase()
    {
        if (guild?.Guild == null || Data == null || InTown || guild.IsPreparedForOuting(Data) || guild.GoesToBed(this)) return false;
        if (Data.Bread >= NeedsTuning.BuyBelow || Data.Copper < NeedsTuning.BreadPrice) return false;
        AdventurerNpc bestCook = null;
        float bestSq = float.MaxValue;
        foreach (var other in guild.NpcsThisFrame())
        {
            if (other == null || other == this || !other.CanChatBase() || other.Data == null) continue;
            if (other.Data.MainJobLevel(MainJob.Cook) <= 0 || other.Data.Bread <= NeedsTuning.CookKeepBread) continue;
            float sq = (other.transform.position - transform.position).sqrMagnitude;
            if (sq < bestSq) { bestSq = sq; bestCook = other; }
        }
        if (bestCook == null) return false;
        StartHandTradePair(bestCook, ConsumableKind.Food);
        return true;
    }

    bool TryStartPotionPurchase()
    {
        var g = guild?.Guild;
        if (g == null || Data == null || InTown || guild.IsPreparedForOuting(Data) || guild.GoesToBed(this)) return false;
        bool needHealth = Data.Potions < Guild.CarryPotions;
        bool needAntidote = Data.Rank > Rank.F && Data.Antidotes < 1;
        if (!needHealth && !needAntidote) return false;
        var healthRes = g.Story?.FindResource(Guild.PotionId);
        var antidoteRes = g.Story?.FindResource(Guild.AntidoteId);
        int healthPrice = healthRes != null ? Guild.ShopSellPrice(healthRes) : int.MaxValue;
        int antidotePrice = antidoteRes != null ? Guild.ShopSellPrice(antidoteRes) : int.MaxValue;
        bool canAffordHealth = needHealth && Data.Copper >= healthPrice;
        bool canAffordAntidote = needAntidote && Data.Copper >= antidotePrice;
        if (!canAffordHealth && !canAffordAntidote) return false;

        AdventurerNpc bestAlchemist = null;
        float bestSq = float.MaxValue;
        ConsumableKind kind = ConsumableKind.HealthPotion;
        foreach (var other in guild.NpcsThisFrame())
        {
            if (other == null || other == this || !other.CanChatBase() || other.Data == null) continue;
            if (other.Data.MainJobLevel(MainJob.Alchemist) <= 0) continue;
            bool sellsHealth = canAffordHealth && other.Data.Potions > Guild.AlchemistKeepPotions;
            bool sellsAntidote = canAffordAntidote && other.Data.Antidotes > 1;
            if (!sellsHealth && !sellsAntidote) continue;
            float sq = (other.transform.position - transform.position).sqrMagnitude;
            if (sq < bestSq)
            {
                bestSq = sq;
                bestAlchemist = other;
                kind = sellsHealth ? ConsumableKind.HealthPotion : ConsumableKind.Antidote;
            }
        }
        if (bestAlchemist == null) return false;
        StartHandTradePair(bestAlchemist, kind);
        return true;
    }

    internal void StartHandTradePair(AdventurerNpc seller, ConsumableKind kind)
    {
        Vector3 fwd = seller.figure != null ? seller.figure.Facing : Vector3.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 buyerSpot = GuildHall.ClampReceptionSpot(seller.transform.position + fwd * ChatMeetDistance);
        if (FlatDistance(seller.transform.position, buyerSpot) < 0.7f)
        {
            Vector3 toBuyer = transform.position - seller.transform.position;
            toBuyer.y = 0f;
            Vector3 altDir = toBuyer.sqrMagnitude > 0.001f ? toBuyer.normalized : -fwd;
            buyerSpot = GuildHall.ClampReceptionSpot(seller.transform.position + altDir * ChatMeetDistance);
        }
        BeginChatMember(seller, leader: true, buyerSpot, 2.8f, default);
        seller.BeginChatMember(this, leader: false, seller.transform.position, 0f, default);
        handTradeActive = true;
        handTradeKind = kind;
        seller.handTradeActive = true;
        seller.handTradeKind = kind;
    }

    void StepHandTrade()
    {
        chatTimeLeft -= Time.deltaTime;
        if (chatTurn == 0)
        {
            chatTurn = 1;
            chatLineTimer = 1.3f;
            chatPartner.ShowTradeProp(handTradeKind);
            chatPartner.figure?.Gesture();
            figure?.Gesture();
            if (handTradeKind == ConsumableKind.Food)
            {
                guild?.ShowNpcTradeBubble(this, "¿Me vendes pan recién hecho?");
                guild?.ShowNpcTradeBubble(chatPartner, $"¡Pan caliente! ({Currency.Format(NeedsTuning.BreadPrice)})");
            }
            else
            {
                guild?.ShowNpcTradeBubble(this, "¿Tienes pociones listas?");
                guild?.ShowNpcTradeBubble(chatPartner, "¡Recién destiladas!");
            }
            return;
        }
        chatLineTimer -= Time.deltaTime;
        if (chatTurn == 1 && chatLineTimer <= 0f)
        {
            chatTurn = 2;
            chatPartner.ClearTradeProp();
            bool sold = handTradeKind == ConsumableKind.Food
                ? guild != null && guild.CompleteNpcBreadHandTrade(this, chatPartner)
                : guild != null && guild.CompleteNpcPotionHandTrade(this, chatPartner);
            if (sold)
            {
                ShowTradeProp(handTradeKind);
                figure?.UseItem();
                chatPartner.figure?.Gesture();
            }
            else chatTimeLeft = 0f;
        }
        if (chatTimeLeft <= 0f)
        {
            var partner = chatPartner;
            ReleaseFromChat(this);
            if (partner != null) ReleaseFromChat(partner);
        }
    }

    void StepChatting()
    {
        if (chatPartner == null || chatPartner.state != State.Chatting || chatPartner.chatPartner != this)
        {
            CancelChat();
            return;
        }
        if (guild != null && guild.GoesToBed(this))
        {
            GoHome();
            return;
        }
        bool placed = StepTo(target, Speed) && chatPartner.At(chatPartner.target);
        if (!placed)
        {
            // The leader times it: a partner that never reaches its spot would hold both of them here for good.
            if (chatLeader && (chatWalkTime += Time.deltaTime) > ChatWalkTimeout) CancelChat();
            return;
        }
        if (!chatLeader) return;
        if (handTradeActive)
        {
            StepHandTrade();
            return;
        }

        chatTimeLeft -= Time.deltaTime;
        chatLineTimer -= Time.deltaTime;
        if (chatLineTimer <= 0f)
        {
            var speaker = (chatTurn & 1) == 0 ? this : chatPartner;
            var listener = speaker == this ? chatPartner : this;
            if (chatConv == null) guild?.SaySmallTalk(speaker, chatTone, listener.Data.ShownName);
            else if (chatTurn < chatConv.lineas.Length) guild?.SayConversationTurn(speaker, chatConv, chatTurn, listener, chatConvData);
            else chatTimeLeft = 0f; // the exchange is over: end the chat instead of repeating
            chatTurn++;
            chatLineTimer = (float)NeedsTuning.ChatLineSeconds;
        }
        if (chatTimeLeft <= 0f) FinishChat();
    }

    void FinishChat()
    {
        var partner = chatPartner;
        ChatTone tone = chatTone;
        Data.Social = System.Math.Min(NeedsTuning.Full, Data.Social + NeedsTuning.ChatRestores);
        partner.Data.Social = System.Math.Min(NeedsTuning.Full, partner.Data.Social + NeedsTuning.ChatRestores);

        bool together = guild != null && guild.RollChatLeaveTogether();
        guild?.CompleteSocialChat(this, partner, tone, together);

        nextCoupleChat = Time.time + CoupleChatCooldown;
        partner.nextCoupleChat = Time.time + CoupleChatCooldown;

        ReleaseFromChat(this);
        ReleaseFromChat(partner);

        if (together)
        {
            Vector3 spot = GuildHall.RandomReceptionSpot();
            Vector3 beside = GuildHall.ClampReceptionSpot(spot + new Vector3(ChatSideDistance, 0f, 0f));
            if (FlatDistance(spot, beside) < 0.5f)
                beside = GuildHall.ClampReceptionSpot(spot - new Vector3(ChatSideDistance, 0f, 0f));
            SetIdleWalk(spot);
            partner.SetIdleWalk(beside);
        }
    }

    public void CancelChat()
    {
        if (state != State.Chatting && chatPartner == null) return;
        var partner = chatPartner;
        ReleaseFromChat(this, resetWait: false);
        if (partner != null && partner.chatPartner == this)
            ReleaseFromChat(partner);
    }

    static void ReleaseFromChat(AdventurerNpc npc, bool resetWait = true)
    {
        if (npc.handTradeActive) npc.ClearTradeProp();
        npc.handTradeActive = false;
        npc.chatPartner = null;
        npc.chatLeader = false;
        npc.chatTimeLeft = 0f;
        npc.chatLineTimer = 0f;
        npc.chatTurn = 0;
        if (npc.state == State.Chatting)
        {
            npc.state = State.Idle;
            if (resetWait) npc.ResetIdleWait();
            npc.nextChatCheck = Time.time + ChatCheckInterval;
        }
    }

    void SetIdleWalk(Vector3 dest)
    {
        ClearIdleWalk();
        foreach (var p in GuildHall.Route(transform.position, dest)) idleRoute.Enqueue(p);
        idleRoute.Enqueue(dest);
        idleTarget = idleRoute.Dequeue();
        hasIdleWalk = true;
    }

    // Seconds idle in the hall after coming back, before the next turn at the counter (traits and home scale it). 3-9 before the
    // walk to the gate (task 14) kept them out longer: the hall stood empty, so they linger more now.
    const float HallRestMin = 8f, HallRestMax = 20f;

    void ResetIdleWait()
    {
        float factor = guild?.Guild != null ? (float)(guild.Guild.RestFactor(Data) * guild.Guild.HomeRestFactor(Data)) : 1f;
        wait = Random.Range(HallRestMin, HallRestMax) * factor * RestBoost;
        RestBoost = 1;
    }

    void StepEscorting()
    {
        if (guild == null) return;
        Vector3 pos = transform.position;
        Vector3 bossPos = guild.BossPosition;
        bossPos.y = 1f;
        Vector3 fwd = guild.BossForward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd);

        Vector3 idealSpot = bossPos - fwd * EscortDistance + right * ((escortSlot == 0 ? -1f : 1f) * EscortSideOffset);
        idealSpot.y = 1f;

        int npcNode = GuildHall.NodeAt(pos);
        int bossNode = GuildHall.NodeAt(bossPos);

        Vector3 navTarget;
        if (npcNode != GuildPlan.Outside && bossNode != GuildPlan.Outside)
        {
            if (npcNode == bossNode)
            {
                navTarget = ResolveIndoorEscortTarget(GuildHall.RoomAt(pos), bossPos, idealSpot, fwd, right);
            }
            else
            {
                var doors = GuildHall.Route(pos, bossPos);
                navTarget = doors.Count > 0 ? PushThroughDoorTarget(pos, doors[0], doors.Count > 1 ? doors[1] : bossPos) : bossPos;
            }
        }
        else if (npcNode != GuildPlan.Outside && bossNode == GuildPlan.Outside)
        {
            var doors = GuildHall.Route(pos, GuildHall.EntranceOutside);
            var ent = GuildHall.EntranceCenter;
            if (doors.Count > 1)
                navTarget = PushThroughDoorTarget(pos, doors[0], doors[1]);
            else if (Mathf.Abs(pos.x - ent.x) <= 1.15f && pos.z <= ent.z + 1.4f)
                navTarget = new Vector3(ent.x, 1f, ent.z - 1.3f);
            else
                navTarget = ent;
        }
        else if (npcNode == GuildPlan.Outside && bossNode != GuildPlan.Outside)
        {
            var b = GuildHall.PlanBounds;
            var ent = GuildHall.EntranceCenter;
            var threshold = new Vector3(ent.x, 1f, ent.z - 1.4f);
            if (pos.z > ent.z - 0.9f && (pos.x < b.xMin - 0.1f || pos.x > b.xMax + 0.1f || pos.z > b.yMax + 0.1f))
            {
                float sideX = Mathf.Abs(pos.x - (b.xMin - 1.5f)) < Mathf.Abs(pos.x - (b.xMax + 1.5f)) ? b.xMin - 1.5f : b.xMax + 1.5f;
                navTarget = pos.z > b.yMax + 0.3f && pos.x >= b.xMin - 0.8f && pos.x <= b.xMax + 0.8f
                    ? new Vector3(sideX, 1f, pos.z)
                    : new Vector3(sideX, 1f, threshold.z);
            }
            else if (pos.z < ent.z - 0.35f && (Mathf.Abs(pos.x - ent.x) > 1.15f || pos.z < ent.z - 1.6f))
            {
                navTarget = threshold;
            }
            else
            {
                navTarget = new Vector3(ent.x, 1f, ent.z + 0.8f);
            }
        }
        else
        {
            navTarget = idealSpot;
        }

        float distToBoss = FlatDistance(pos, bossPos);
        // shortcut: a sprint to catch up when the Boss is far ahead (a teleport, a door); running is otherwise for fleeing only.
        escortPace = distToBoss > EscortCatchUpDistance ? Gait.Run : guild.BossGait;
        float speed = distToBoss > EscortCatchUpDistance ? EscortRunSpeed
            : GaitRules.Speed(escortPace, TrotSpeed, CombatRules.RunFactor(CombatTuning.PlayerBodyKg));
        // Between rooms it shoves past whoever stands in a doorway: the Boss does not wait.
        if (FlatDistance(pos, navTarget) > EscortStopEpsilon) StepTo(navTarget, speed, true, npcNode != bossNode);
    }

    // Close to a door, aim past it; standing exactly on its centre, head for what comes after it (else the target is where we are).
    static Vector3 PushThroughDoorTarget(Vector3 pos, Vector3 doorCenter, Vector3 beyond)
    {
        Vector3 d = doorCenter - pos;
        d.y = 0f;
        float dist = d.magnitude;
        if (dist > 0.85f) return doorCenter;
        if (dist < 0.001f)
        {
            d = beyond - doorCenter;
            d.y = 0f;
            dist = d.magnitude;
            if (dist < 0.001f) return doorCenter;
        }
        return doorCenter + (d / dist) * 0.7f;
    }

    Vector3 EscortFacingTarget()
    {
        if (guild == null) return transform.position + Vector3.forward;
        Vector3 fwd = guild.BossForward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        return transform.position + fwd.normalized * 2f;
    }

    // Walks towards a point through the crowd and around objects. True once there, or beside it when someone else stands on it.
    // final is false for a point of passage; shove pushes aside even those standing in the way.
    bool StepTo(Vector3 to, float speed, bool final = true, bool shove = false)
    {
        var body = crowd.Body;
        var p = transform.position;
        if (guild && guild.HallDoorHolds(p, to)) return false; // waits for the guild's door to open
        body.X = p.x;
        body.Z = p.z;
        bool there = walker.Step(body, to.x, to.z, final, shove ? CrowdTuning.ShoveRank : HoldRank(), speed, Time.deltaTime,
            CrowdMember.Bodies, CrowdMember.Free);
        bool exact = there && body.X == to.x && body.Z == to.z;
        p = exact ? to : new Vector3(body.X, Mathf.MoveTowards(p.y, to.y, speed * Time.deltaTime), body.Z);
        transform.position = p;
        besideSpot = there && final && !exact ? to : (Vector3?)null;
        return there;
    }

    bool At(Vector3 spot) => transform.position == spot
        || (besideSpot == spot && FlatDistance(transform.position, spot) <= CrowdTuning.SettleRadius + 0.05f);

    // A place in a line or in front of the board is its own: nobody keeps it from them by standing there.
    int HoldRank() => state is State.ToBoard or State.ToCounter or State.AskingPlot
        || (state == State.Waiting && partyWaitMode is PartyWaitMode.ToCounter or PartyWaitMode.AtCounter)
        ? CrowdTuning.SpotRank : CrowdTuning.IdleRank;

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static Vector3 ClampInsideRoom(Vector3 p, Room room)
    {
        if (room == null) return p;
        var inner = GuildHall.InnerRect(room.Rect);
        return new Vector3(
            Mathf.Clamp(p.x, inner.xMin + EscortRadius, inner.xMax - EscortRadius),
            1f,
            Mathf.Clamp(p.z, inner.yMin + EscortRadius, inner.yMax - EscortRadius));
    }

    Vector3 ResolveIndoorEscortTarget(Room room, Vector3 bossPos, Vector3 idealSpot, Vector3 fwd, Vector3 right)
    {
        Vector3 candidate = ClampInsideRoom(idealSpot, room);
        if (!BlockedIndoors(candidate)) return candidate;

        float side = escortSlot == 0 ? -1f : 1f;
        Vector3[] fallbacks =
        {
            ClampInsideRoom(Vector3.Lerp(bossPos, idealSpot, 0.65f), room),
            ClampInsideRoom(Vector3.Lerp(bossPos, idealSpot, 0.35f), room),
            ClampInsideRoom(bossPos + right * (side * 1.15f), room),
            ClampInsideRoom(bossPos - right * (side * 1.15f), room),
            ClampInsideRoom(bossPos + fwd * 1.15f, room),
        };
        for (int i = 0; i < fallbacks.Length; i++)
            if (!BlockedIndoors(fallbacks[i])) return fallbacks[i];
        return ClampInsideRoom(bossPos, room);
    }

    static bool BlockedIndoors(Vector3 at) => !CrowdMember.Free(at.x, at.z, EscortRadius);
}
