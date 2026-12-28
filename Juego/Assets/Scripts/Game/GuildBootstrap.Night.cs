using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The night watch: a night dungeon has to be closed before dawn. She tells the hall when it opens, and while too few of those
// who are up could go, sleepers are called until Guild.NightWatchParty can.
public partial class GuildBootstrap
{
    const float NightWatchEvery = 2f; // seconds between two looks at who is up
    readonly HashSet<Adventurer> calledUp = new HashSet<Adventurer>();
    int nightToldDay = -1;
    float nextNightWatch;

    public IReadOnlyCollection<Adventurer> CalledUp => calledUp;
    public bool IsCalledUp(AdventurerNpc npc) => calledUp.Contains(npc.Data); // it goes straight to the board

    void UpdateNightWatch()
    {
        if (Time.time < nextNightWatch) return;
        nextNightWatch = Time.time + NightWatchEvery;
        bool forming = guild.IsNight && party.Count > 0 && Guild.IsNightDuty(partyMission);
        var open = guild.IsNight ? guild.Board.Find(m => Guild.IsNightDuty(m) && guild.Available(m)) : null;
        if (open == null && !forming)
        {
            calledUp.Clear(); // taken, or dawn: whoever is left goes back to bed
            return;
        }
        if (open != null && nightToldDay != guild.Day)
        {
            nightToldDay = guild.Day;
            Log(guild.ReceptionistHired
                ? $"La recepcionista avisa: hay que cerrar «{open.Name}» antes del amanecer"
                : $"Cae la noche: hay que cerrar «{open.Name}» antes del amanecer");
        }

        var mission = open ?? partyMission;
        bool Able(AdventurerNpc n) => !n.IsViewer && !guild.IsInjured(n.Data) && guild.CanAccept(n.Data, mission);
        bool InBed(AdventurerNpc n) => n.Current is AdventurerNpc.State.Home or AdventurerNpc.State.ToHome;
        int up = 0;
        var asleep = new List<AdventurerNpc>();
        foreach (var n in NpcsThisFrame())
        {
            if (!n || !Able(n)) continue;
            if (calledUp.Contains(n.Data) || party.Contains(n)) up++;
            else if (InBed(n)) { if (guild.SleepTime(n.Data)) asleep.Add(n); } // not whoever the Boss sent to bed
            else if (n.Current != AdventurerNpc.State.OnMission && !InAnyParty(n)) up++;
        }
        // Those who have slept the most first.
        foreach (var n in asleep.OrderByDescending(n => (guild.Hour - Guild.BedHour(n.Data) + 24) % 24))
        {
            if (up >= Guild.NightWatchParty) break;
            calledUp.Add(n.Data);
            up++;
            Log($"{n.Data.ShownName} se levanta: hace falta gente para «{mission.Name}»", actor: n.Data);
        }
    }
}
