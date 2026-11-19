using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Routine of an adventurer NPC: rests, goes to the counter, leaves on the mission, comes back; at its own bedtime (the guild
// never closes: each sleeps at its own hours) walks out to its tent or house and comes back when it wakes. Its body is an
// AdventurerFigure on the same object, which animates from how the NPC moves.
// shortcut: walks in straight lines between waypoints and passes through furniture; use NavMesh once the guild has real art
// and obstacles. Outdoors it keeps to the square and the streets between plots (GuildBootstrap.HomeRoute).
public class AdventurerNpc : MonoBehaviour
{
    public enum State { Idle, ToCounter, Waiting, ToDoor, OnMission, Returning, ToHome, Home, Escorting }
    public State Current => state; // read-only, for the PlayMode tests
    public enum Order { None, Mission, Party }

    public const float EscortDistance = 2.5f;
    public const float EscortCatchUpDistance = 8f;

    const float Speed = 2.5f;
    const float EscortPaceSpeed = 5f;    // matches the Boss's walking speed
    const float EscortRunSpeed = 15f;    // catch-up sprint beyond EscortCatchUpDistance
    const float EscortSideOffset = 0.8f; // half-spacing for side-by-side escorts behind the Boss
    const float EscortStopEpsilon = 0.08f;
    const float EscortRadius = 0.32f;    // body radius for indoor obstacle steering
    const float EscortLookAhead = 0.45f;
    // In front of the south door (gap at z=-10) and a few metres into the square: they leave and come back through it.
    static readonly Vector3 Door = new Vector3(0, 1, -9), DoorThreshold = new Vector3(0, 1, -11.3f), Outside = new Vector3(0, 1, -16);
    static readonly Vector3 Counter = new Vector3(0, 1, 7.5f); // what they turn to while waiting in line
    static readonly float[] SteerAngles = { 25f, 50f, 75f, 105f, 135f };

    public Adventurer Data;
    public Mission Mission;
    public List<AdventurerNpc> Party; // companions on the current dungeon, including this one; null if going solo
    public Order Pending; // what its viewer asked for, until it reaches the counter
    public bool IsViewer => Data.ViewerId != null; // commanded from the chat: never goes to the counter on its own
    public float RestBoost = 1; // one-off factor on the next rest: some traits sulk after the Boss rejects their party
    public bool Visible => figure.Visible; // false while away on a mission or asleep at home
    public bool InTown { get; private set; } // out of the hall on the way to, at, or back from its home
    public bool HasPartyTag => figure != null && figure.InParty;
    public Vector3 BubbleAnchor => figure.TagTop; // where its speech bubble sits
    GuildBootstrap guild;
    AdventurerFigure figure;
    State state;
    Vector3 target;
    float wait;
    int escortSlot;
    int turnBias;
    readonly Queue<Vector3> route = new Queue<Vector3>();   // waypoints still to walk after target
    readonly Stack<Vector3> trail = new Stack<Vector3>();   // waypoints passed on the way home, walked back in reverse

    public void Init(GuildBootstrap guild, Adventurer data)
    {
        this.guild = guild;
        Data = data;
        wait = Random.Range(2f, 8f);
        figure = AdventurerFigure.Create(transform, data);
        figure.FaceNow(SaveFormat.StableHash(data.Name) % 360); // no draw from Random: the tests' walks stay as they were
    }

    // duration counts from crossing the door; a party shares the same one to come back together.
    public void Depart(Mission mission, float duration, List<AdventurerNpc> party = null)
    {
        Mission = mission;
        Party = party;
        wait = duration;
        GoTo(State.ToDoor, Door);
    }

    // Walks to its spot next to the counter and waits there for the party to depart or disband.
    public void Wait(Vector3 spot) => GoTo(State.Waiting, spot);

    // From wherever it is: from home it first walks back the way it came.
    public void GoToCounter() => Walk(State.ToCounter, new Vector3(Random.Range(-2f, 2f), 1, 5.5f));

    public void Command(Order order)
    {
        Pending = order;
        GoToCounter();
    }

    public void Rest()
    {
        Vector2 spot = Random.insideUnitCircle * 4f;
        GoTo(State.Returning, new Vector3(spot.x, 1, spot.y - 4));
    }

    public void Return()
    {
        figure.Show(true);
        transform.position = Outside;
        GoTo(State.Returning, Door); // then Rest, once inside
    }

    public void StartEscort(int slot)
    {
        escortSlot = slot;
        turnBias = 0;
        route.Clear();
        trail.Clear();
        if (state == State.Home) figure.Show(true);
        state = State.Escorting;
        target = transform.position;
    }

    public void StopEscort()
    {
        if (state != State.Escorting) return;
        turnBias = 0;
        if (IsInsideHallBounds(transform.position))
        {
            Rest();
            return;
        }
        route.Clear();
        if (transform.position.z < Outside.z)
        {
            GoTo(State.Returning, Outside);
            route.Enqueue(Door);
        }
        else
        {
            GoTo(State.Returning, Door);
        }
    }

    public void ReturnToGuildFromGate(Vector3 startPos)
    {
        figure.Show(true);
        transform.position = startPos;
        figure.FaceNow(0f);
        route.Clear();
        trail.Clear();
        GoTo(State.Returning, Outside);
        route.Enqueue(Door);
    }

    void GoTo(State next, Vector3 to) { state = next; target = to; route.Clear(); }

    // Through the waypoints passed on the way home (none if it never left the hall), then to the destination.
    void Walk(State next, Vector3 to)
    {
        if (state == State.Home) figure.Show(true);
        route.Clear();
        while (trail.Count > 0) route.Enqueue(trail.Pop());
        route.Enqueue(to);
        state = next;
        target = route.Dequeue();
    }

    void GoHome()
    {
        route.Clear();
        trail.Clear();
        foreach (var p in guild.HomeRoute(Data)) route.Enqueue(p);
        state = State.ToHome;
        target = route.Dequeue();
    }

    void Update()
    {
        Step();
        figure.SetInParty(state == State.Escorting);
        figure.Sync(Data); // rank plate and weapons in hand follow ascensions and loot
        bool inLine = state == State.Waiting && transform.position == target;
        Vector3? face = inLine ? new Vector3(transform.position.x * 0.6f, 1, Counter.z)
            : state == State.Escorting ? EscortFacingTarget()
            : (Vector3?)null;
        figure.Tick(Time.deltaTime, face, inLine);
    }

    void Step()
    {
        if (state == State.Escorting)
        {
            StepEscorting();
            return;
        }
        if (state == State.Home)
        {
            // Up when its sleep is over, a moment later, and back to the hall.
            if (guild.SleepTime(this)) return;
            wait -= Time.deltaTime;
            if (wait <= 0) Walk(State.Returning, Door);
            return;
        }
        if (state == State.ToHome && !guild.SleepTime(this)) { Walk(State.Returning, Door); return; } // its sleep ended on the way
        if (state == State.Idle || state == State.OnMission)
        {
            // Keep adventurers assigned to a Boss-prepared outing waiting in the hall until departure or cancellation.
            if (state == State.Idle && guild.IsPreparedForOuting(Data)) return;
            // Bedtime: idle in the hall, it goes home to sleep (never a viewer's adventurer).
            if (state == State.Idle && guild.GoesToBed(this)) { GoHome(); return; }
            if (state == State.Idle && IsViewer) return; // waits in the hall for its viewer's next command
            wait -= Time.deltaTime;
            if (wait > 0) return;
            if (state == State.Idle) GoToCounter();
            else
            {
                guild.ReturnFromMission(this); // with a party, it also brings the others back
                Return();
            }
            return;
        }

        // Waiting also walks: goes to its spot next to the counter and stays there.
        transform.position = Vector3.MoveTowards(transform.position, target, Speed * Time.deltaTime);
        if (transform.position != target) return;
        if (target == Door) InTown = state == State.ToHome; // out of the hall on the way home; back in otherwise
        if (route.Count > 0)
        {
            if (state == State.ToHome) trail.Push(target);
            target = route.Dequeue();
            return;
        }

        switch (state)
        {
            case State.ToCounter:
                state = State.Waiting;
                guild.RequestMission(this); // decides: Depart, Rest or Wait with the party
                break;
            case State.ToDoor:
                if (target == Door) { target = Outside; break; } // through the door, then out into the square
                figure.Show(false);
                state = State.OnMission; // the wait was already set by Depart
                break;
            case State.Returning:
                if (target == Door) { Rest(); break; } // back inside: now to a resting spot
                state = State.Idle;
                // Traits: the lazy rest longer; a better home: shorter.
                wait = Random.Range(3f, 9f) * (float)(guild.Guild.RestFactor(Data) * guild.Guild.HomeRestFactor(Data)) * RestBoost;
                RestBoost = 1;
                break;
            case State.ToHome:
                state = State.Home; // inside the tent or the house: asleep until morning
                figure.Show(false);
                wait = Random.Range(0f, 6f);
                break;
        }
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

        bool npcIndoors = IsInsideHallBounds(pos);
        bool bossIndoors = IsInsideHallBounds(bossPos);

        Vector3 navTarget;
        bool useIndoorSteering;
        if (npcIndoors && !bossIndoors)
        {
            useIndoorSteering = true;
            navTarget = Mathf.Abs(pos.x) <= 1.15f && pos.z <= -8.6f ? DoorThreshold : Door;
        }
        else if (!npcIndoors && bossIndoors)
        {
            if (pos.z > -11.0f && Mathf.Abs(pos.x) > 1.3f)
            {
                useIndoorSteering = false;
                if (pos.z > GuildHall.Inner + 0.3f && Mathf.Abs(pos.x) <= GuildHall.Inner + 0.8f)
                    navTarget = new Vector3(pos.x >= 0f ? 11.5f : -11.5f, 1f, pos.z);
                else
                    navTarget = new Vector3(pos.x >= 0f ? 11.5f : -11.5f, 1f, DoorThreshold.z);
            }
            else if (pos.z < -10.4f && (Mathf.Abs(pos.x) > 1.15f || pos.z < -11.6f))
            {
                useIndoorSteering = false;
                navTarget = DoorThreshold;
            }
            else
            {
                useIndoorSteering = false;
                navTarget = Door;
            }
        }
        else if (npcIndoors)
        {
            useIndoorSteering = true;
            navTarget = ResolveIndoorEscortTarget(bossPos, idealSpot, fwd, right);
        }
        else
        {
            useIndoorSteering = false;
            navTarget = idealSpot;
        }

        float distToBoss = FlatDistance(pos, bossPos);
        float speed = distToBoss > EscortCatchUpDistance ? EscortRunSpeed : EscortPaceSpeed;
        float maxStep = speed * Time.deltaTime;
        if (maxStep <= 0f) return;

        if (useIndoorSteering)
            MoveWithIndoorSteering(navTarget, maxStep);
        else if (FlatDistance(pos, navTarget) > EscortStopEpsilon)
            transform.position = Vector3.MoveTowards(pos, navTarget, maxStep);
    }

    Vector3 EscortFacingTarget()
    {
        if (guild == null) return transform.position + Vector3.forward;
        Vector3 fwd = guild.BossForward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        return transform.position + fwd.normalized * 2f;
    }

    static bool IsInsideHallBounds(Vector3 p) =>
        Mathf.Abs(p.x) <= GuildHall.Inner + 0.15f && p.z >= -9.85f && p.z <= GuildHall.Inner + 0.15f;

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static Vector3 ClampInsideHall(Vector3 p)
    {
        float limit = GuildHall.Inner - EscortRadius;
        return new Vector3(Mathf.Clamp(p.x, -limit, limit), 1f, Mathf.Clamp(p.z, -limit, limit));
    }

    Vector3 ResolveIndoorEscortTarget(Vector3 bossPos, Vector3 idealSpot, Vector3 fwd, Vector3 right)
    {
        Vector3 candidate = ClampInsideHall(idealSpot);
        if (!BlockedIndoors(candidate)) return candidate;

        float side = escortSlot == 0 ? -1f : 1f;
        Vector3[] fallbacks =
        {
            ClampInsideHall(Vector3.Lerp(bossPos, idealSpot, 0.65f)),
            ClampInsideHall(Vector3.Lerp(bossPos, idealSpot, 0.35f)),
            ClampInsideHall(bossPos + right * (side * 1.15f)),
            ClampInsideHall(bossPos - right * (side * 1.15f)),
            ClampInsideHall(bossPos + fwd * 1.15f),
        };
        for (int i = 0; i < fallbacks.Length; i++)
            if (!BlockedIndoors(fallbacks[i])) return fallbacks[i];
        return ClampInsideHall(bossPos);
    }

    void MoveWithIndoorSteering(Vector3 navTarget, float maxStep)
    {
        Vector3 pos = DepenetrateIndoors(transform.position, maxStep);
        Vector3 toTarget = navTarget - pos;
        toTarget.y = 0f;
        float dist = toTarget.magnitude;
        if (dist <= EscortStopEpsilon)
        {
            transform.position = pos;
            return;
        }

        float step = Mathf.Min(maxStep, dist);
        Vector3 desiredDir = toTarget / dist;
        float probe = Mathf.Max(step, EscortLookAhead);
        if (!BlockedIndoors(pos + desiredDir * step) && !BlockedIndoors(pos + desiredDir * probe))
        {
            transform.position = pos + desiredDir * step;
            turnBias = 0;
            return;
        }

        int bias = turnBias != 0 ? turnBias : (escortSlot == 0 ? -1 : 1);
        for (int pass = 0; pass < 2; pass++)
        {
            bool checkLookAhead = pass == 0;
            for (int i = 0; i < SteerAngles.Length; i++)
            {
                for (int s = 0; s < 2; s++)
                {
                    int sign = s == 0 ? bias : -bias;
                    Vector3 dir = Quaternion.Euler(0f, sign * SteerAngles[i], 0f) * desiredDir;
                    Vector3 next = pos + dir * step;
                    if (BlockedIndoors(next)) continue;
                    if (checkLookAhead && BlockedIndoors(pos + dir * probe)) continue;
                    transform.position = next;
                    turnBias = sign;
                    return;
                }
            }
        }
        transform.position = pos;
    }

    static bool IsIgnoredObstacle(Collider c) =>
        c == null || c.isTrigger || c is not BoxCollider || c.GetComponent<CharacterController>() != null
        || c.bounds.max.y <= 0.12f || c.bounds.min.y >= 1.85f;

    static bool BlockedIndoors(Vector3 at)
    {
        Vector3 low = new Vector3(at.x, 0.45f, at.z);
        Vector3 high = new Vector3(at.x, 1.55f, at.z);
        var hits = Physics.OverlapCapsule(low, high, EscortRadius, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
            if (!IsIgnoredObstacle(hits[i])) return true;
        return false;
    }

    static Vector3 DepenetrateIndoors(Vector3 pos, float maxPush)
    {
        Vector3 low = new Vector3(pos.x, 0.45f, pos.z);
        Vector3 high = new Vector3(pos.x, 1.55f, pos.z);
        var hits = Physics.OverlapCapsule(low, high, EscortRadius, ~0, QueryTriggerInteraction.Ignore);
        Vector3 push = Vector3.zero;
        for (int i = 0; i < hits.Length; i++)
        {
            var c = hits[i];
            if (IsIgnoredObstacle(c)) continue;
            Vector3 closest = c.ClosestPoint(pos);
            Vector3 away = pos - closest;
            away.y = 0f;
            float d = away.magnitude;
            if (d > 0.0001f && d < EscortRadius)
                push += (away / d) * (EscortRadius - d);
            else if (d <= 0.0001f)
            {
                Vector3 fromCenter = pos - c.bounds.center;
                fromCenter.y = 0f;
                push += (fromCenter.sqrMagnitude > 0.0001f ? fromCenter.normalized : Vector3.forward) * EscortRadius;
            }
        }
        if (push.sqrMagnitude > 0f)
            pos += Vector3.ClampMagnitude(push, Mathf.Max(maxPush, EscortRadius));
        return pos;
    }
}
