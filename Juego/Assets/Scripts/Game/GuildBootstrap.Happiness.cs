using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Adventurer happiness on screen (rules in Core/Guild.Happiness.cs): the card's row, one grumble when someone drops to
// Guild.DiscontentHappiness, and the Loyal one at 0 who stays and says so.
public partial class GuildBootstrap
{
    const float HappinessCheckSeconds = 2f;
    const float DiscontentBubbleSeconds = 5f;
    const string LoyalStayLine = "No me voy, pero esto no es vida.";

    // Who already grumbled during this low spell (not saved: after loading they may say it once more).
    readonly HashSet<Adventurer> discontentSaid = new HashSet<Adventurer>();
    readonly HashSet<Adventurer> loyalStaySaid = new HashSet<Adventurer>();
    float nextHappinessCheck, nextDriveTalk;
    const float DriveTalkMin = 20f, DriveTalkMax = 45f; // s between two idle remarks about a goal or a mood

    static string DiscontentWord(Adventurer a) => DisplayText.Gendered(a, "descontento", "descontenta");

    static string HappinessText(Adventurer a) =>
        Guild.IsDiscontent(a) ? $"{a.Happiness} · {DiscontentWord(a)}" : a.Happiness.ToString();

    static UiTheme.Tone HappinessTone(Adventurer a) =>
        Guild.IsDiscontent(a) ? UiTheme.Tone.Risk : a.Happiness >= Guild.StartHappiness ? UiTheme.Tone.Good : UiTheme.Tone.Plain;

    // Once per spell, while they stand in the hall where the bubble can be seen.
    void TickHappiness()
    {
        if (guild == null || Time.time < nextHappinessCheck) return;
        nextHappinessCheck = Time.time + HappinessCheckSeconds;
        TellDriveEvents();
        TalkOfDrives();
        discontentSaid.RemoveWhere(a => !Guild.IsDiscontent(a) || !guild.Adventurers.Contains(a));
        loyalStaySaid.RemoveWhere(a => a.Happiness > 0 || !guild.Adventurers.Contains(a));
        foreach (var npc in IdleNpcsInHall())
        {
            var a = npc.Data;
            if (npc.PlayerAvatar || a == null || !Guild.IsDiscontent(a) || discontentSaid.Contains(a)) continue;
            discontentSaid.Add(a);
            ShowBubble(npc, a.Happiness <= 0 && !guild.WantsToLeave(a) ? LoyalStayLine : $"Ando {DiscontentWord(a)} con este gremio...", DiscontentBubbleSeconds);
            Log($"{a.ShownName} anda {DiscontentWord(a)} (felicidad {a.Happiness})", LogTab.Social, actor: a);
            TellViewer(a, $"anda {DiscontentWord(a)} con el gremio (felicidad {a.Happiness})");
        }
    }

    // Goals met or given up: a bubble if they are in sight, the log and their viewer.
    void TellDriveEvents()
    {
        if (guild.DriveEvents.Count == 0) return;
        var npcs = NpcsThisFrame();
        foreach (var e in guild.DriveEvents)
        {
            if (!guild.Adventurers.Contains(e.Who)) continue;
            string text = DisplayText.GoalEnd(guild, e);
            Log($"{e.Who.ShownName} {text}", LogTab.Social, actor: e.Who);
            TellViewer(e.Who, text);
            var npc = System.Array.Find(npcs, n => n && n.Data == e.Who);
            string line = narrator.Chatter(e.Who.Traits, (e.Met ? "met_" : "drop_") + e.Goal.ToString().ToLowerInvariant(), rng, guild.GoalSlots(e.Who, e.Goal, e.About));
            if (npc && npc.Visible && line != null) ShowBubble(npc, line, DiscontentBubbleSeconds);
        }
        guild.DriveEvents.Clear();
    }

    // Now and then somebody idle in the hall says how they are or what they are after.
    void TalkOfDrives()
    {
        if (Time.time < nextDriveTalk) return;
        nextDriveTalk = Time.time + Random.Range(DriveTalkMin, DriveTalkMax);
        var idle = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Where(IdleNpcsInHall(), n => n && !n.PlayerAvatar && n.Data != null));
        if (idle.Count == 0) return;
        var npc = idle[rng.Next(idle.Count)];
        var (moment, slots) = guild.MoodLine(npc.Data);
        if (moment == null || rng.Next(2) == 0) (moment, slots) = (guild.GoalMoment(npc.Data) ?? moment, guild.GoalMoment(npc.Data) != null ? guild.DriveSlots(npc.Data) : slots);
        if (moment != null) Say(npc, moment, 1, slots);
    }

    // At dawn: a Loyal one who hit 0 stays and says it, once per spell.
    void HandleLoyalStays(IReadOnlyList<Adventurer> stayed)
    {
        if (stayed == null) return;
        var npcs = NpcsThisFrame();
        foreach (var a in stayed)
        {
            if (a == null || !loyalStaySaid.Add(a)) continue;
            var npc = System.Array.Find(npcs, n => n && n.Data == a);
            if (npc && npc.Visible) ShowBubble(npc, LoyalStayLine, DiscontentBubbleSeconds);
            Log($"{a.ShownName} no es feliz, pero es leal: se queda", LogTab.Social, actor: a);
            TellViewer(a, "no es feliz, pero es leal: se queda en el gremio");
        }
    }
}
