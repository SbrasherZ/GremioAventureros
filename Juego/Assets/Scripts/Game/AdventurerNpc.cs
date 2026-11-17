using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Routine of an adventurer NPC: rests, goes to the counter, leaves on the mission, comes back.
// shortcut: walks in a straight line and passes through furniture; use NavMesh once the guild has real art and obstacles.
public class AdventurerNpc : MonoBehaviour
{
    public enum State { Idle, ToCounter, Waiting, ToDoor, OnMission, Returning }
    public State Current => state; // read-only, for the PlayMode tests
    public enum Order { None, Mission, Party }

    const float Speed = 2.5f;
    // In front of the south door (gap at z=-10) and a few metres into the square: they leave and come back through it.
    static readonly Vector3 Door = new Vector3(0, 1, -9), Outside = new Vector3(0, 1, -16);

    public Adventurer Data;
    public Mission Mission;
    public List<AdventurerNpc> Party; // companions on the current dungeon, including this one; null if going solo
    public Order Pending; // what its viewer asked for, until it reaches the counter
    public bool IsViewer => Data.ViewerId != null; // commanded from the chat: never goes to the counter on its own
    public float RestBoost = 1; // one-off factor on the next rest: some traits sulk after the Boss rejects their party
    GuildBootstrap guild;
    State state;
    Vector3 target;
    float wait;

    public void Init(GuildBootstrap guild, Adventurer data)
    {
        this.guild = guild;
        Data = data;
        wait = Random.Range(2f, 8f);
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

    public void GoToCounter() => GoTo(State.ToCounter, new Vector3(Random.Range(-2f, 2f), 1, 5.5f));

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
        GetComponent<Renderer>().enabled = true;
        transform.position = Outside;
        GoTo(State.Returning, Door); // then Rest, once inside
    }

    void GoTo(State next, Vector3 to) { state = next; target = to; }

    void Update()
    {
        if (state == State.Idle || state == State.OnMission)
        {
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

        switch (state)
        {
            case State.ToCounter:
                state = State.Waiting;
                guild.RequestMission(this); // decides: Depart, Rest or Wait with the party
                break;
            case State.ToDoor:
                if (target == Door) { target = Outside; break; } // through the door, then out into the square
                GetComponent<Renderer>().enabled = false;
                state = State.OnMission; // the wait was already set by Depart
                break;
            case State.Returning:
                if (target == Door) { Rest(); break; } // back inside: now to a resting spot
                state = State.Idle;
                wait = Random.Range(3f, 9f) * (float)guild.Guild.RestFactor(Data) * RestBoost; // traits: the lazy rest longer
                RestBoost = 1;
                break;
        }
    }
}
