using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// Rumours in the hall: now and then the adventurers near the Boss go over a fresh guild fact, one bubble after another.
// The rules (facts, timing, speakers, lines) are in Core/Rumours.cs; the lines in Narrativa.json (moments rumour_*).
public partial class GuildBootstrap
{
    const float RumourNearMetres = 8f;     // who can take part: idle adventurers this close to the Boss
    const float RumourLineGapSeconds = 3f;  // between two lines of a round
    const float RumourTailSeconds = 3.5f;   // every bubble of the round stays until the last line has been up this long

    float nextRumour;
    AdventurerNpc lastRumourTeller;
    readonly Queue<(AdventurerNpc npc, string line)> rumourRound = new Queue<(AdventurerNpc, string)>();
    float nextRumourLine;

    void TickRumours()
    {
        if (guild == null || !player) return;
        if (rumourRound.Count > 0)
        {
            if (Time.time < nextRumourLine) return;
            var (npc, line) = rumourRound.Dequeue();
            if (npc) ShowBubble(npc, line, rumourRound.Count * RumourLineGapSeconds + RumourTailSeconds); // read as one round
            nextRumourLine = Time.time + RumourLineGapSeconds;
            return;
        }
        if (nextRumour == 0f) nextRumour = Time.time + (float)Rumours.NextGap(rng);
        if (Time.time < nextRumour) return;
        nextRumour = Time.time + (float)Rumours.NextGap(rng);
        TellRumourNow();
    }

    /// <summary>Starts a rumour round now if someone is near and there is a fresh fact; false otherwise (also for the tests).</summary>
    public bool TellRumourNow()
    {
        if (guild == null || !player) return false;
        Vector3 boss = player.transform.position;
        var near = IdleNpcsInHall().Where(n => !n.PlayerAvatar && (n.transform.position - boss).sqrMagnitude <= RumourNearMetres * RumourNearMetres).ToList();
        if (near.Count == 0) return false;
        var fact = guild.News.Pick(guild.Day);
        if (fact == null) return false;
        if (fact.Slots.TryGetValue("A", out string about)) near.RemoveAll(n => n.Data.ShownName == about); // nobody tells their own news as another's
        var speakers = Rumours.PickSpeakers(near, lastRumourTeller, rng);
        if (speakers.Count == 0) return false;
        var lines = Rumours.Round(narrator, fact, speakers.ConvertAll(s => (IList<string>)s.Data.Traits), rng);
        if (lines.Count == 0) return false;
        rumourRound.Clear();
        for (int i = 0; i < lines.Count; i++) rumourRound.Enqueue((speakers[i], lines[i]));
        lastRumourTeller = speakers[0];
        nextRumourLine = 0f;
        return true;
    }
}
