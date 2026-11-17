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

        // Bedtime of one of the guild's own NPCs: idle in the hall, it walks home to its tent and goes in. A viewer's adventurer
        // never goes home on its own: at every hour Ana waits in the hall for her viewer.
        var sleeper = Npcs().First(n => !n.IsViewer);
        guild.DayTime = Guild.TimeAt(Guild.BedHour(sleeper.Data) + 0.2);
        yield return Until(() => sleeper.Current == State.Home, 90, $"{sleeper.name} asleep in its tent");
        Assert.IsFalse(sleeper.Visible, "inside the tent");
        var pitch = GuildBootstrap.Pitch(sleeper.Data.Tent.Value);
        Assert.Less(Vector2.Distance(new Vector2(sleeper.transform.position.x, sleeper.transform.position.z), new Vector2(pitch.x, pitch.z)), 2f, "at its own tent");
        for (int hour = 0; hour < 24; hour++)
        {
            guild.DayTime = Guild.TimeAt(hour);
            yield return null;
            yield return null;
            Assert.IsTrue(ana.Current == State.Idle && ana.Visible && !ana.InTown, $"Ana left the hall at {hour}:00 ({ana.Current})");
        }
        yield return Say("Ana", "!mision");
        StringAssert.Contains("va al mostrador", LastReplyTo("Ana"));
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

    // An NPC with a finished cottage walks the streets to its door at its bedtime, and its tent is gone.
    [UnityTest, Timeout(300000)]
    public IEnumerator AnNpcWithACottageSleepsInItAndHasNoTent()
    {
        var save = new SaveData
        {
            Version = SaveFormat.Version, Copper = 500, Day = 1, DayTime = Guild.TimeAt(Guild.BedHour(new Adventurer("Vecino 0")) + 0.1),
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

    // The Boss builds a display case, sets the buying price and the markup and puts wolf pelts on sale from the I panel; the
    // guild's adventurers buy them over time within the case's capacity and their daily demand; C sells the rest of the stock;
    // all of it survives a reboot.
    [UnityTest, Timeout(300000)]
    public IEnumerator TheBossOpensADisplayCaseAndTheAdventurersBuyFromItOverTime()
    {
        var guild = Game.Guild;
        guild.Copper = 2000;
        guild.Stock["piel_lobo"] = 60;
        guild.Stock["gel_slime"] = 5;
        PutBossAt(new Vector3(-4, 1.1f, -6));
        yield return Look(new Vector2(0, -450));
        yield return Press(Key.B);
        yield return Scroll(120); // one notch back from the first entry: the last one, the display case
        yield return Click();
        yield return Press(Key.B);
        Assert.AreEqual(1, guild.BuiltCount(Building.DisplayCase), "the click did not build a display case");
        Assert.AreEqual(2000 - Guild.Cost(Building.DisplayCase), guild.Copper);
        Assert.AreEqual(0, guild.ShopUnits, "nothing is marked for the shop yet");

        // The I panel: rows are the buying price, the markup, then the resources in the data's order (gel, then pelts).
        yield return Press(Key.I);
        yield return Press(Key.RightArrow);
        Assert.AreEqual(Guild.DefaultBuyShare + Guild.BuyShareStep, guild.BuyShare);
        yield return Press(Key.DownArrow);
        yield return Press(Key.LeftArrow);
        Assert.AreEqual(Guild.DefaultShopMarkup - Guild.ShopMarkupStep, guild.ShopMarkup);
        yield return Press(Key.DownArrow);
        yield return Press(Key.DownArrow);
        yield return Press(Key.RightArrow);
        Assert.AreEqual(ResourceUse.Shop, guild.UseOf("piel_lobo"));
        Assert.AreEqual(ResourceUse.Crown, guild.UseOf("gel_slime"));
        Assert.AreEqual((Guild.CaseCapacity, 60 - Guild.CaseCapacity), (guild.Shop["piel_lobo"], guild.Stock["piel_lobo"]), "the case filled at once");
        yield return null;
        string full = Fingerprint(GameObject.Find(DisplayText.Of(Building.DisplayCase)));

        // Time passes: the NPCs buy supplies after their missions, never more than the case holds or their daily demand.
        Time.timeScale = TimeScale;
        int least = guild.ShopUnits;
        yield return Until(() =>
        {
            Assert.LessOrEqual(guild.ShopUnits, guild.ShopCapacity, "more on display than the cases hold");
            Assert.IsTrue(guild.Adventurers.TrueForAll(a => a.SuppliesToday <= Guild.SuppliesPerDay), "someone bought more than the daily demand");
            least = Mathf.Min(least, guild.ShopUnits);
            return guild.ShopUnits <= Guild.CaseCapacity - 4;
        }, 300, "the adventurers to buy from the case");
        Time.timeScale = 0;
        yield return null;
        yield return null;
        Assert.Greater(guild.ShopIncomeToday, 0);
        Assert.IsTrue(Log.Any(l => l.Contains("compran en la vitrina")), "the sales are told in the log");
        Assert.AreNotEqual(full, Fingerprint(GameObject.Find(DisplayText.Of(Building.DisplayCase))), "the case shows fewer goods as they sell");
        Debug.Log("[QA] shop: " + string.Join(" | ", Log.Where(l => l.Contains("compran en la vitrina")).Take(6)));

        // C at the counter: the Crown buys the rest of the stock, but not what is kept for the case.
        PutBossAt(AtCounter);
        int kept = guild.Stock.TryGetValue("piel_lobo", out int n) ? n : 0;
        yield return Press(Key.C);
        Assert.IsTrue(guild.Stock.Keys.All(id => guild.UseOf(id) == ResourceUse.Shop), "C left something meant for the Crown: " + string.Join(",", guild.Stock.Keys));
        Assert.AreEqual(kept, guild.Stock.TryGetValue("piel_lobo", out n) ? n : 0, "C sold what is kept for the case");

        var saved = (guild.BuyShare, guild.ShopMarkup, guild.UseOf("piel_lobo"), guild.ShopUnits, guild.StockUnits);
        Game.Save();
        yield return BootScene();
        var back = Game.Guild;
        Assert.AreEqual(saved, (back.BuyShare, back.ShopMarkup, back.UseOf("piel_lobo"), back.ShopUnits, back.StockUnits));
        yield return null;
        Assert.IsNotNull(GameObject.Find(DisplayText.Of(Building.DisplayCase)), "the case is back in the hall");
        Time.timeScale = 1;
    }
}
