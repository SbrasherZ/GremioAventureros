using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using State = AdventurerNpc.State;

// The town in play: a viewer buys a plot and builds with !parcela, everyone sleeps at home and a command wakes them, an NPC
// goes in by its house's door, and the Boss sets the plot price from the I panel.
public class TownPlayTests : GuildSceneFixture
{
    const float TimeScale = 20f, Cooldown = 3.5f;
    SimulatedChat chat;

    string LastReplyTo(string name) => chat.Replies.LastOrDefault(r => r.StartsWith($"@{name} ")) ?? "";

    IEnumerator Until(Func<bool> done, float timeout, string what)
    {
        float end = Time.time + timeout;
        while (!done())
        {
            Assert.Less(Time.time, end, $"timed out waiting for {what}");
            yield return null;
        }
    }

    // Sends a chat line and waits out the per-viewer cooldown.
    IEnumerator Say(string user, string text)
    {
        chat.Send(user, text);
        float end = Time.time + Cooldown;
        yield return Until(() => Time.time >= end, Cooldown + 1, "the cooldown");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator AViewerBuysAPlotBuildsOvernightSleepsAtHomeAndACommandWakesThem()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        Time.timeScale = TimeScale;
        yield return Say("Ana", "!invocar guerrero");
        var ana = Npcs().Single(n => n.Data.ViewerId == "ana");
        Assert.IsNotNull(Game.TentOf(ana.Data), "every adventurer has a tent");

        yield return Say("Ana", "!parcela");
        StringAssert.Contains($"una parcela cuesta {Currency.Format(Guild.DefaultPlotPrice)} y tienes 0c", LastReplyTo("Ana"));
        ana.Data.Copper = 5000;
        yield return Say("Ana", "!parcela");
        StringAssert.Contains($"compraste la parcela 1 por {Currency.Format(Guild.DefaultPlotPrice)}", LastReplyTo("Ana"));
        var home = guild.HomeOf(ana.Data);
        Assert.AreEqual((0, HomeStage.Plot), (home.Plot, home.Stage), "the first plot from the centre");
        Assert.AreEqual(Guild.DefaultPlotPrice, guild.TownIncomeToday, "the price goes to the till");
        Assert.AreEqual(5000 - Guild.DefaultPlotPrice, ana.Data.Copper);
        yield return Say("Ana", "!invocar");
        StringAssert.Contains("parcela 1: sin construir", LastReplyTo("Ana"));
        yield return Say("Ana", "!parcela");
        StringAssert.Contains($"pagaste {Currency.Format(Guild.CostOf(HomeStage.Foundation))} por los cimientos", LastReplyTo("Ana"));
        yield return Say("Ana", "!casa");
        StringAssert.Contains("la obra de los cimientos sigue", LastReplyTo("Ana"));
        Assert.IsTrue(Territory.Plots[0].Occupied, "the sold plot shows as taken");
        var house = Game.Houses[home].house;
        Assert.AreEqual(Territory.Plots[0].Center, house.transform.position, "the house stands on its plot");

        // Night: idle in the hall, she walks home to her tent (her house has no roof yet) and goes in.
        guild.DayTime = Guild.DaySeconds * 0.81;
        yield return Until(() => ana.Current == State.Home, 90, "Ana asleep in her tent");
        Assert.IsFalse(ana.Visible, "inside the tent");
        var pitch = GuildBootstrap.Pitch(ana.Data.Tent.Value);
        Assert.Less(Vector2.Distance(new Vector2(ana.transform.position.x, ana.transform.position.z), new Vector2(pitch.x, pitch.z)), 2f, "at her own tent");
        yield return Say("Ana", "!mision");
        StringAssert.Contains("va al mostrador", LastReplyTo("Ana"));
        Assert.IsTrue(ana.Visible && ana.Current == State.ToCounter, "a command wakes her up and sends her to the counter");
        yield return Until(() => ana.Current != State.ToCounter, 90, "Ana at the counter");

        // Dawn: the builders finish the foundation overnight.
        guild.DayTime = Guild.DaySeconds - 0.5;
        yield return Until(() => home.Stage == HomeStage.Foundation, 10, "the foundation finished at dawn");
        Assert.IsTrue(Log.Any(l => l.StartsWith("Obra terminada al amanecer: los cimientos de Ana")), "the dawn tells it");
        yield return Until(() => Game.Houses.TryGetValue(home, out var h) && h.stage == HomeStage.Foundation, 10, "the foundation in the scene");
        StringAssert.Contains("tu obra terminó: los cimientos", string.Join("\n", chat.Replies));

        // The Boss's plot price: I opens the town panel, U raises, Y lowers; it is saved.
        Time.timeScale = 1;
        PutBossAt(new Vector3(-6, 1.1f, -6));
        yield return Press(Key.I);
        foreach (var key in new[] { Key.U, Key.U, Key.Y }) yield return Press(key);
        Assert.AreEqual(Guild.DefaultPlotPrice + Guild.PlotPriceStep, guild.PlotPrice);
        yield return Press(Key.I);
        yield return Press(Key.U);
        Assert.AreEqual(Guild.DefaultPlotPrice + Guild.PlotPriceStep, guild.PlotPrice, "the keys work only with the panel open");
        Time.timeScale = 0;
        yield return null;
        Game.Save();
        yield return BootScene();
        Time.timeScale = TimeScale;
        Assert.AreEqual(Guild.DefaultPlotPrice + Guild.PlotPriceStep, Game.Guild.PlotPrice);
        var back = Game.Guild.Homes.Single();
        Assert.AreEqual(("ana", 0, HomeStage.Foundation), (back.Owner.ViewerId, back.Plot, back.Stage));
        yield return Until(() => Game.Houses.ContainsKey(back), 10, "the house back in the scene");
        Time.timeScale = 1;
    }

    // An NPC with a finished cottage walks the streets to its door at night, and its tent is gone.
    [UnityTest, Timeout(300000)]
    public IEnumerator AnNpcWithACottageSleepsInItAndHasNoTent()
    {
        var save = new SaveData
        {
            Version = SaveFormat.Version, Copper = 500, Day = 1, DayTime = Guild.DaySeconds * 0.79,
            Adventurers = Enumerable.Range(0, 8).Select(i => new AdventurerData { Name = $"Vecino {i}", Class = (AdventurerClass)i, Level = 1 }).ToList(),
            Homes = new List<HomeData> { new HomeData { Owner = 0, Plot = 2, Stage = HomeStage.Cottage, Seed = 5 }, new HomeData { Owner = 1, Plot = 0, Stage = HomeStage.Frame, Seed = 6 } },
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        var guild = Game.Guild;
        var owner = Npcs().Single(n => n.Data.Name == "Vecino 0");
        Assert.IsNull(Game.TentOf(owner.Data), "a cottage owner sleeps at home: no tent");
        Assert.IsNotNull(Game.TentOf(guild.Adventurers[1]), "a frame has no roof: still a tent");
        Time.timeScale = TimeScale;
        yield return Until(() => owner.Current == State.Home, 120, "the cottage owner asleep at home");
        var plot = Territory.Plots[2].Center;
        var p = owner.transform.position;
        Assert.Less(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(plot.x, plot.z)), 5f, "at the door of the house on plot 3");
        Assert.Less(guild.HomeRestFactor(owner.Data), 1, "a cottage rests better than a tent");
        Time.timeScale = 1;
    }
}
