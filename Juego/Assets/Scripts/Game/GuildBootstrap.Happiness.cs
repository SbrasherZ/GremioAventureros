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
    float nextHappinessCheck;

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
        discontentSaid.RemoveWhere(a => !Guild.IsDiscontent(a) || !guild.Adventurers.Contains(a));
        loyalStaySaid.RemoveWhere(a => a.Happiness > 0 || !guild.Adventurers.Contains(a));
        foreach (var npc in IdleNpcsInHall())
        {
            var a = npc.Data;
            if (npc.PlayerAvatar || a == null || !Guild.IsDiscontent(a) || discontentSaid.Contains(a)) continue;
            discontentSaid.Add(a);
            ShowBubble(npc, a.Happiness <= 0 ? LoyalStayLine : $"Ando {DiscontentWord(a)} con este gremio...", DiscontentBubbleSeconds);
            Log($"{a.ShownName} anda {DiscontentWord(a)} (felicidad {a.Happiness})", LogTab.Social, actor: a);
            TellViewer(a, $"anda {DiscontentWord(a)} con el gremio (felicidad {a.Happiness})");
        }
    }

    // At dawn: a Loyal one who hit 0 stays and says it, once per spell.
    void HandleLoyalStays(IReadOnlyList<Adventurer> stayed)
    {
        if (stayed == null) return;
        var npcs = FindObjectsByType<AdventurerNpc>();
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
