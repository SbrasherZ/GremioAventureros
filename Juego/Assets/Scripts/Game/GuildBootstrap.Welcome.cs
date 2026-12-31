using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using State = AdventurerNpc.State;

// A party walks back into the hall: those near turn to look, one or two say something to them by what they are to each other,
// and the one spoken to answers. Who and what is in Core/Welcome.cs; the lines, in Narrativa.json (moments welcome_*).
public partial class GuildBootstrap
{
    const float WelcomeNearMetres = 6.5f, WelcomeLookSeconds = 4f, WelcomeLineGapSeconds = 1.7f, WelcomeBubbleSeconds = 3.6f;
    const float WelcomeWaitSeconds = 90f;  // the walk from the gate; later than that it is no longer a return
    const float WelcomeCheckSeconds = 0.4f;
    const int WelcomeHeads = 6;

    sealed class HomeComing { public List<Adventurer> Party; public WelcomeOutcome Outcome; public float Until; }

    readonly List<HomeComing> homeComings = new List<HomeComing>();
    readonly Queue<(AdventurerNpc npc, string line, string gesture, float at)> welcomeLines = new Queue<(AdventurerNpc, string, string, float)>();
    readonly List<(AdventurerNpc npc, AdventurerNpc to, float until)> welcomeLooks = new List<(AdventurerNpc, AdventurerNpc, float)>();
    float nextWelcomeCheck;

    void ExpectHome(MissionReport r)
    {
        var party = r.Party.Where(a => !r.Outcome.Dead.Contains(a)).ToList();
        if (r.Mission.Personal || party.Count < r.Party.Count) return; // somebody did not come back: nobody cheers
        homeComings.Add(new HomeComing { Party = party, Outcome = Welcome.OutcomeOf(guild, r), Until = Time.time + WelcomeWaitSeconds });
    }

    void TickWelcome()
    {
        for (int i = welcomeLooks.Count - 1; i >= 0; i--)
        {
            var (npc, to, until) = welcomeLooks[i];
            bool over = !npc || !to || Time.time >= until || handshake != null || npc.Current is not (State.Idle or State.Chatting);
            if (npc && (over || handshake == null)) npc.LookAtForHandshake(over ? (Vector3?)null : to.transform.position);
            if (over) welcomeLooks.RemoveAt(i);
        }
        while (welcomeLines.Count > 0 && Time.time >= welcomeLines.Peek().at)
        {
            var (npc, line, gesture, _) = welcomeLines.Dequeue();
            if (!npc) continue;
            ShowBubble(npc, line, WelcomeBubbleSeconds);
            npc.Figure?.PlayFaceGesture(System.Array.FindIndex(FaceMoods.Gestures, g => g.Id == gesture));
        }
        if (homeComings.Count == 0 || welcomeLines.Count > 0 || Time.time < nextWelcomeCheck) return;
        nextWelcomeCheck = Time.time + WelcomeCheckSeconds;
        homeComings.RemoveAll(h => Time.time > h.Until);
        foreach (var h in homeComings)
        {
            var first = System.Array.Find(NpcsThisFrame(), n => n && n.Visible && h.Party.Contains(n.Data) && n.Current != State.OnMission);
            if (!first) continue;
            var near = IdleNpcsInHall().Where(n => !n.PlayerAvatar && !h.Party.Contains(n.Data) && Planar(n.transform.position - first.transform.position) <= WelcomeNearMetres)
                .OrderBy(n => Planar(n.transform.position - first.transform.position)).ToList();
            if (near.Count == 0) continue;
            GreetHome(h, first, near);
            homeComings.Remove(h);
            return;
        }
    }

    static float Planar(Vector3 d) => new Vector2(d.x, d.z).magnitude;

    void GreetHome(HomeComing h, AdventurerNpc first, List<AdventurerNpc> near)
    {
        AdventurerNpc Of(Adventurer a) => System.Array.Find(NpcsThisFrame(), n => n && n.Data == a);
        float at = Time.time;
        foreach (var said in Welcome.React(guild, h.Party, h.Outcome, near.ConvertAll(n => n.Data), rng))
        {
            var npc = Of(said.Who);
            string line = narrator.Chatter(said.Who.Traits, said.Moment, rng, new Dictionary<string, string> { ["B"] = said.To.ShownName });
            if (!npc || line == null) continue;
            welcomeLines.Enqueue((npc, line, said.Gesture, at));
            at += WelcomeLineGapSeconds;
        }
        if (welcomeLines.Count == 0) return;
        foreach (var n in near.Take(WelcomeHeads)) welcomeLooks.Add((n, first, at + WelcomeLookSeconds - WelcomeLineGapSeconds));
    }
}
