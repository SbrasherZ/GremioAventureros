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
    public enum State { Idle, ToCounter, Waiting, ToDoor, OnMission, Returning, ToHome, Home }
    public State Current => state; // read-only, for the PlayMode tests
    public enum Order { None, Mission, Party }

    const float Speed = 2.5f;
    // In front of the south door (gap at z=-10) and a few metres into the square: they leave and come back through it.
    static readonly Vector3 Door = new Vector3(0, 1, -9), Outside = new Vector3(0, 1, -16);
    static readonly Vector3 Counter = new Vector3(0, 1, 7.5f); // what they turn to while waiting in line

    public Adventurer Data;
    public Mission Mission;
    public List<AdventurerNpc> Party; // companions on the current dungeon, including this one; null if going solo
    public Order Pending; // what its viewer asked for, until it reaches the counter
    public bool IsViewer => Data.ViewerId != null; // commanded from the chat: never goes to the counter on its own
    public float RestBoost = 1; // one-off factor on the next rest: some traits sulk after the Boss rejects their party
    public bool Visible => figure.Visible; // false while away on a mission or asleep at home
    public bool InTown { get; private set; } // out of the hall on the way to, at, or back from its home
    public Vector3 BubbleAnchor => figure.TagTop; // where its speech bubble sits
    GuildBootstrap guild;
    AdventurerFigure figure;
    State state;
    Vector3 target;
    float wait;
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
        figure.Sync(Data); // rank plate and weapons in hand follow ascensions and loot
        bool inLine = state == State.Waiting && transform.position == target;
        figure.Tick(Time.deltaTime, inLine ? new Vector3(transform.position.x * 0.6f, 1, Counter.z) : (Vector3?)null, inLine);
    }

    void Step()
    {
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
}
