using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using State = AdventurerNpc.State;

// One hour of game time as a stream would play it: viewers keep sending commands and the Boss serves the counter.
// Nobody may get stuck and nothing may throw. The camera draws nothing, to spare the video card.
public class OneHourTests : GuildSceneFixture
{
    const float TimeScale = 20f, SimulatedSeconds = 60f * 60f;
    const float MaxSecondsInOneState = 280f; // as GuildSimulationTests
    const float SecondsBetweenCommands = 15f;
    const int MinApprovals = 20, MaxProblems = 40;

    [UnityTest, Timeout(900000)]
    public IEnumerator OneHourWithViewersAndNobodyGetsStuck()
    {
        var chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        var viewers = new[] { "Ana", "Bruno", "Ceci", "Dani", "Eli", "Fede" };
        var commands = new[] { "!mision", "!grupo", "!globo hola gremio" };
        foreach (var camera in Object.FindObjectsByType<Camera>()) camera.cullingMask = 0;
        foreach (var name in viewers) chat.Send(name, "!invocar");

        var problems = new List<string>();
        var reported = new HashSet<(AdventurerNpc, State)>();
        var last = new Dictionary<AdventurerNpc, (State state, float since)>();
        var longest = new Dictionary<State, float>();
        PutBossAt(AtCounter);
        Time.timeScale = TimeScale;
        float start = Time.time, end = start + SimulatedSeconds, nextCommands = start + SecondsBetweenCommands;
        float realStart = Time.realtimeSinceStartup;
        int round = 0, frames = 0;
        bool held = false;
        while (Time.time < end)
        {
            yield return null;
            frames++;
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed || Game.PlotAsker)
            {
                if (!Game.InCounterMode) PutBossAt(AtCounter);
                KeyDown(Key.E);
                held = true;
            }

            if (Time.time >= nextCommands)
            {
                nextCommands += SecondsBetweenCommands;
                for (int i = 0; i < viewers.Length; i++) chat.Send(viewers[i], commands[(round + i) % commands.Length]);
                // A viewer whose adventurer died or left summons another.
                foreach (var name in viewers.Where(v => guild.Adventurers.All(a => a.ViewerId != v.ToLowerInvariant())))
                    chat.Send(name, "!invocar");
                round++;
            }

            foreach (var npc in Npcs())
            {
                var state = npc.Current;
                if (!last.TryGetValue(npc, out var previous) || previous.state != state
                    || (state is State.Home or State.ToHome && Game.SleepTime(npc)) || (npc.IsViewer && state == State.Idle))
                {
                    last[npc] = (state, Time.time);
                    continue;
                }
                float spent = Time.time - previous.since;
                if (!longest.TryGetValue(state, out var most) || spent > most) longest[state] = spent;
                float limit = state == State.OnMission
                    ? (float)(AdventurersGuild.Core.Guild.AscensionMaxHours * AdventurersGuild.Core.Guild.HourSeconds) : MaxSecondsInOneState;
                if (spent > limit && problems.Count < MaxProblems && reported.Add((npc, state)))
                    problems.Add($"t={Time.time - start:0}s {npc.name} stuck in {state} for {spent:0}s ({npc.MoveDebug})");
            }
        }
        Time.timeScale = 1;

        int approvals = Log.Count(l => l.StartsWith("Aprobado:") || Regex.IsMatch(l, @"^Recepcionista \([^)]*\): aprueba"));
        var withoutResult = viewers.Where(v => !chat.Replies.Any(r => r.StartsWith($"@{v} ")
            && Regex.IsMatch(r, "«[^»]+»: (Exito|Fracaso|Derrota|Parcial)|murió en"))).ToList();
        Debug.Log($"[QA] one hour: {frames} frames in {Time.realtimeSinceStartup - realStart:0}s real, day {guild.Day}, approvals {approvals}, "
            + $"viewers without any result: {string.Join(", ", withoutResult)}; longest: {string.Join(" ", longest.Select(p => $"{p.Key}={p.Value:0}s"))}");
        if (approvals < MinApprovals) problems.Add($"only {approvals} requests approved in an hour");
        if (withoutResult.Count > 0) problems.Add($"viewers who never got a mission result: {string.Join(", ", withoutResult)}");
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }
}
