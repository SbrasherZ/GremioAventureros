using System.Reflection;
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
        StringAssert.Contains($"una parcela en el barrio del borde cuesta {Currency.Format(Guild.DefaultPlotPrice)} y tienes {Currency.Format(Guild.StarterCopper)}", LastReplyTo("Ana"));
        ana.Data.Copper = 60000;
        int noblePrice = guild.PriceFor(TownTuning.NoblePriceFactor);
        yield return Say("Ana", "!parcela");
        StringAssert.Contains($"compraste la parcela 1 (barrio noble) por {Currency.Format(noblePrice)}", LastReplyTo("Ana"));
        var home = guild.HomeOf(ana.Data);
        Assert.AreEqual((0, HomeStage.Plot), (home.Plot, home.Stage), "the first plot from the centre");
        Assert.AreEqual(noblePrice, guild.TownIncomeToday, "the price goes to the till");
        Assert.AreEqual(60000 - noblePrice, ana.Data.Copper);
        yield return Say("Ana", "!invocar");
        StringAssert.Contains("parcela 1 (barrio noble", LastReplyTo("Ana"));
        StringAssert.Contains("sin construir", LastReplyTo("Ana"));
        ana.Data.Pack[Guild.WoodId] = Guild.FoundationWood;
        ana.Data.Pack[Guild.StoneId] = Guild.FoundationStone;
        yield return Say("Ana", "!parcela");
        StringAssert.Contains($"pagaste {Currency.Format(guild.WorkerFee(TownTuning.NoblePriceFactor))} a los obreros por los cimientos", LastReplyTo("Ana"));
        yield return Say("Ana", "!casa");
        StringAssert.Contains("la obra de los cimientos sigue", LastReplyTo("Ana"));
        Assert.IsTrue(Territory.Plots[0].Occupied, "the sold plot shows as taken");
        var house = Game.Houses[home].house;
        Assert.AreEqual(Territory.Plots[0].Center, house.transform.position, "the house stands on its plot");

        // A stage takes a third of a game day (the three make the cottage in one day): still building just before, done after.
        void SetGameDays(double days) { guild.Day = (int)Math.Floor(days); guild.DayTime = (days - Math.Floor(days)) * Guild.DaySeconds; }
        SetGameDays(home.BuildStartDay + Guild.StageBuildDays - 0.01);
        yield return null;
        Assert.AreEqual((HomeStage.Plot, true), (home.Stage, home.Building), "not finished before a third of a day");
        SetGameDays(home.BuildStartDay + Guild.StageBuildDays + 0.001);
        yield return Until(() => home.Stage == HomeStage.Foundation, 10, "the foundation finished after a third of a game day");
        Assert.IsTrue(Log.Any(l => l.StartsWith("Obra terminada: los cimientos de Ana")), "the log tells it");
        yield return Until(() => Game.Houses.TryGetValue(home, out var h) && h.stage == HomeStage.Foundation, 10, "the foundation in the scene");
        StringAssert.Contains("tu obra terminó: los cimientos", string.Join("\n", chat.Replies));

        // Bedtime of one of the guild's own NPCs: idle in the hall, it walks home to its tent and goes in. A viewer's adventurer
        // never goes home on its own: at every hour Ana waits in the hall for her viewer.
        // One idle in the hall if there is one: one already out walks to the gate and back before it can go to bed.
        var sleeper = Npcs().Where(n => !n.IsViewer).OrderBy(n => n.Current == State.Idle ? 0 : 1).First();
        guild.DayTime = Guild.TimeAt(Guild.BedHour(sleeper.Data) + 0.2);
        yield return Until(() => sleeper.Current == State.Home, 420, $"{sleeper.name} asleep in its tent");
        Assert.IsFalse(sleeper.Visible, "inside the tent");
        var pitch = GuildBootstrap.Pitch(sleeper.Data.Tent.Value);
        Assert.Less(Vector2.Distance(new Vector2(sleeper.transform.position.x, sleeper.transform.position.z), new Vector2(pitch.x, pitch.z)), 2f, "at its own tent");
        // Rich as she is, she could ask for a weapon at the shop, which is fine but not what this looks at (StoreroomPlayTests).
        typeof(GuildBootstrap).GetField("nextWishAt", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(Game, float.MaxValue);
        yield return Until(() => ana.Current == State.Idle, 120, "Ana back from any request at the shop");
        for (int hour = 0; hour < 24; hour++)
        {
            guild.DayTime = Guild.TimeAt(hour);
            yield return null;
            yield return null;
            Assert.IsTrue(ana.Current == State.Idle && ana.Visible && !ana.InTown, $"Ana left the hall at {hour}:00 ({ana.Current})");
        }
        yield return Say("Ana", "!mision");
        // In the small Reception she can reach the board within the chat cooldown, so the mission reply may already follow.
        Assert.IsTrue(chat.Replies.Any(r => r.StartsWith("@Ana ") && r.Contains("va al tablón")), "no reply sending Ana to the board");
        yield return Until(() => ana.Current != State.ToBoard, 90, "Ana at the board");


        // The Boss's plot price is changed from the office and saved.
        Time.timeScale = 1;
        PutBossAt(new Vector3(3.0f, 1.1f, -2.5f));
        Game.ChangePlotPrice(+1);
        Game.ChangePlotPrice(+1);
        Game.ChangePlotPrice(-1);
        Assert.AreEqual(Guild.DefaultPlotPrice + Guild.PlotPriceStep, guild.PlotPrice);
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

    [UnityTest, Timeout(120000)]
    public IEnumerator BossInBuildModeAndViewerWithEstiloChangeAHouseStyle()
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var guild = Game.Guild;
        Time.timeScale = TimeScale;
        yield return Say("Ana", "!invocar guerrero");
        var ana = Npcs().Single(n => n.Data.ViewerId == "ana");

        yield return Say("Ana", "!fachada");
        StringAssert.Contains("primero compra una parcela con !parcela", LastReplyTo("Ana"));

        ana.Data.Copper = 60000;
        yield return Say("Ana", "!parcela");
        var home = guild.HomeOf(ana.Data);
        Assert.IsNotNull(home);
        home.Stage = HomeStage.Cottage;
        home.Building = false;
        Game.RefreshTown();
        yield return null;

        int seedAfterBuild = home.Seed;
        var houseBeforeStyle = Game.Houses[home].house;
        yield return Say("Ana", "!fachada");
        StringAssert.Contains($"cambiaste el estilo de tu casa en la parcela {home.Plot + 1}", LastReplyTo("Ana"));
        Assert.AreNotEqual(seedAfterBuild, home.Seed, "!fachada must give the home a new seed");
        var houseAfterStyle = Game.Houses[home].house;
        Assert.IsNotNull(houseAfterStyle);
        Assert.AreNotSame(houseBeforeStyle, houseAfterStyle, "RefreshTown must rebuild the house when its seed changes");
        Assert.AreEqual(unchecked(home.Seed * 4 + (home.DoorTurn & 3)), Game.Houses[home].seed, "the design and the side its door faces");

        Time.timeScale = 1;
        var plot = Territory.PlotByPlanId(home.Plot);
        PutBossAt(plot.Center + plot.FacingDirection * 12f + Vector3.up * 1.1f);
        Boss.transform.rotation = Quaternion.LookRotation(-plot.FacingDirection);
        yield return null;
        yield return Press(Key.B);

        int seedBeforeBoss = home.Seed;
        var houseBeforeBoss = Game.Houses[home].house;
        yield return Press(Key.F);
        Assert.AreNotEqual(seedBeforeBoss, home.Seed, "F in build mode looking at a home must give a new seed");
        var houseAfterBoss = Game.Houses[home].house;
        Assert.IsNotNull(houseAfterBoss);
        Assert.AreNotSame(houseBeforeBoss, houseAfterBoss, "F in build mode must rebuild the house object");
        Assert.AreEqual(unchecked(home.Seed * 4 + (home.DoorTurn & 3)), Game.Houses[home].seed, "the design and the side its door faces");
        Assert.IsTrue(Log.Any(l => l.Contains("El Jefe cambió el estilo de la casa de Ana")), "the log records the restyle");
        yield return Press(Key.B);
    }

    // An NPC with a finished cottage walks the streets to its door at its bedtime, and its tent is gone.
    [UnityTest, Timeout(300000)]
    public IEnumerator AnNpcWithACottageSleepsInItAndHasNoTent()
    {
        var save = new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = 500, Day = 1, DayTime = Guild.TimeAt(Guild.BedHour(new Adventurer("Vecino 0")) + 0.1),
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
        Assert.Less(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(plot.x, plot.z)), Furniture.PlotHalfDepth + 1.5f, "at the door of the house on plot 3");
        Assert.Less(guild.HomeRestFactor(owner.Data), 1, "a cottage rests better than a tent");
        Time.timeScale = 1;
    }

    // A guild NPC with the money asks the Boss for a free plot at the counter, and the Boss sells it from the plot note.
    [UnityTest, Timeout(120000)]
    public IEnumerator AnNpcWithTheMoneyAsksForAPlotAndTheBossSellsIt()
    {
        const int Savings = 500000; // far above any plot at the default price, whatever the district and the buyer's thrift
        var save = new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = 500, Day = 1, DayTime = Guild.TimeAt(Guild.BedHour(new Adventurer("Vecino 0")) + 11), // awake: sleep lasts at most about 10.5 h
            Adventurers = Enumerable.Range(0, 8).Select(i => new AdventurerData { Name = $"Vecino {i}", Class = (AdventurerClass)i, Level = 1, Copper = i == 0 ? Savings : 0 }).ToList(),
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        var guild = Game.Guild;
        var buyer = guild.Adventurers.Single(a => a.Name == "Vecino 0");
        var buyerNpc = Npcs().Single(n => n.Data == buyer);
        int till = save.Copper;
        PutBossAt(AtCounter);
        Time.timeScale = TimeScale;
        yield return Until(() => Game.PlotAsker == buyerNpc && buyerNpc.Current == State.AskingPlot, 60, "Vecino 0 to ask for a plot");
        Time.timeScale = 1;
        yield return Press(Key.E);
        Assert.IsTrue(Game.PlotNoteShown, "E at the counter opens the plot note");
        yield return Press(Key.E);
        Assert.IsFalse(Game.PlotNoteShown, "E on the note sells the plot and closes the note");
        Assert.IsNotNull(guild.HomeOf(buyer), "Vecino 0 owns the plot");
        int paid = Savings - buyer.Copper;
        Assert.Greater(paid, 0, "the plot cost the buyer");
        Assert.GreaterOrEqual(guild.Copper - till, paid, "the till got what the buyer paid"); // the till may also earn meanwhile
        Assert.IsNull(Game.PlotAsker);
        Assert.IsTrue(guild.Adventurers.Where(a => a != buyer).All(a => guild.HomeOf(a) == null), "nobody without the money bought one");
    }

    // While the Boss reads the note, the one who asks does not lose patience and leave.
    [UnityTest, Timeout(120000)]
    public IEnumerator TheAskerDoesNotTireWhileTheBossReadsThePlotNote()
    {
        var save = new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = 500, Day = 1, DayTime = Guild.TimeAt(Guild.BedHour(new Adventurer("Vecino 0")) + 11),
            Adventurers = Enumerable.Range(0, 8).Select(i => new AdventurerData { Name = $"Vecino {i}", Class = (AdventurerClass)i, Level = 1, Copper = i == 0 ? 500000 : 0 }).ToList(),
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        var buyerNpc = Npcs().Single(n => n.Data.Name == "Vecino 0");
        PutBossAt(AtCounter);
        Time.timeScale = TimeScale;
        yield return Until(() => Game.PlotAsker == buyerNpc && buyerNpc.Current == State.AskingPlot, 60, "Vecino 0 to ask for a plot");
        Time.timeScale = 1;
        yield return Press(Key.E);
        Assert.IsTrue(Game.PlotNoteShown);
        var request = typeof(GuildBootstrap).GetProperty("ActivePlotRequest", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(Game);
        request.GetType().GetField("QueueWait").SetValue(request, 100000f - 0.001f); // about to tire
        request.GetType().GetField("PatienceCap").SetValue(request, 100000f);
        for (int i = 0; i < 20; i++) yield return null;
        Assert.IsTrue(Game.PlotNoteShown, "the note closed by itself");
        Assert.AreEqual(buyerNpc, Game.PlotAsker);
    }

    // Cancelling a plot request buys nothing and puts the asker on cooldown.
    [UnityTest, Timeout(120000)]
    public IEnumerator ACancelledPlotRequestBuysNothingAndWaitsTwoDays()
    {
        const int Savings = 500000;
        var save = new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = 500, Day = 1, DayTime = Guild.TimeAt(Guild.BedHour(new Adventurer("Vecino 0")) + 11), // awake: sleep lasts at most about 10.5 h
            Adventurers = Enumerable.Range(0, 8).Select(i => new AdventurerData { Name = $"Vecino {i}", Class = (AdventurerClass)i, Level = 1, Copper = i == 0 ? Savings : 0 }).ToList(),
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        var guild = Game.Guild;
        var buyer = guild.Adventurers.Single(a => a.Name == "Vecino 0");
        var buyerNpc = Npcs().Single(n => n.Data == buyer);
        PutBossAt(AtCounter);
        Time.timeScale = TimeScale;
        yield return Until(() => Game.PlotAsker == buyerNpc && buyerNpc.Current == State.AskingPlot, 60, "Vecino 0 to ask for a plot");
        Time.timeScale = 1;
        yield return Press(Key.E);
        Assert.IsTrue(Game.PlotNoteShown, "E at the counter opens the plot note");
        yield return Press(Key.Q);
        Assert.IsFalse(Game.PlotNoteShown, "Q on the note closes the note");
        Assert.IsNull(Game.PlotAsker);
        Assert.IsNull(guild.HomeOf(buyer), "cancelled plot request buys no home");
        Assert.AreEqual(Savings, buyer.Copper, "buyer copper unchanged");
        Time.timeScale = TimeScale;
        float waitEnd = Time.time + (float)Guild.HourSeconds;
        while (Time.time < waitEnd)
        {
            Assert.IsNull(Game.PlotAsker, "cancelled asker stays on cooldown for at least an hour");
            yield return null;
        }
        Time.timeScale = 1;
        Assert.IsNull(guild.HomeOf(buyer), "still no home after an hour");
    }

    // With no receptionist, an NPC with wood in its pack asks to sell at the shop counter: E opens the note and E buys it;
    // on the next one R goes on to the shop counter's window, and Q turns it down.
    [UnityTest, Timeout(180000)]
    public IEnumerator AnNpcAsksToSellAtTheCounterAndTheBossAcceptsWithEOrRejectsWithQ()
    {
        var save = new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = 500, Day = 1, DayTime = Guild.TimeAt(Guild.BedHour(new Adventurer("Vecino 0")) + 11), // awake: sleep lasts at most about 10.5 h
            // Fed, a canteen each and no money: nobody has anything to buy, and only Vecino 0 has something to sell.
            Adventurers = Enumerable.Range(0, 8).Select(i => new AdventurerData
            {
                Name = $"Vecino {i}", Class = (AdventurerClass)i, Level = 1, Water = 1, Hunger = NeedsTuning.Full, Thirst = NeedsTuning.Full,
                Pack = i == 0 ? new List<StockData> { new StockData { Id = Guild.WoodId, Units = 5 } } : null,
            }).ToList(),
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        var guild = Game.Guild;
        var seller = guild.Adventurers.Single(a => a.Name == "Vecino 0");
        var sellerNpc = Npcs().Single(n => n.Data == seller);
        var counter = Game.ShopCounterPiece;
        Assert.IsNotNull(counter, "every guild has its shop counter placed");
        void AssertInFrontOfTheCounter(AdventurerNpc npc)
        {
            var d = npc.transform.position - counter.TransformPoint(Vector3.back * (CounterCenter.z - GuildHall.QueueCenter.z));
            Assert.Less(new Vector2(d.x, d.z).magnitude, 0.5f, "the asker stands in front of the shop counter");
        }

        PutBossAt(counter.TransformPoint(new Vector3(0f, 1.1f, 1.1f))); // behind the shop counter
        Boss.transform.rotation = Quaternion.LookRotation(-counter.forward); // E opens it only for who looks at it (2026-12-09)
        Time.timeScale = TimeScale;
        yield return Until(() =>
        {
            foreach (var a in guild.Adventurers) if (!a.Name.StartsWith("Vecino")) a.Copper = 0; // whoever is summoned meanwhile would ask for a canteen first
            return Game.TradeAsker == sellerNpc && sellerNpc.AtPlotSpot;
        }, 120, "Vecino 0 to ask to sell");
        Time.timeScale = 1;
        AssertInFrontOfTheCounter(sellerNpc);
        yield return Press(Key.E);
        Assert.IsTrue(Game.TradeNoteShown, "E at the shop counter opens the trade note");
        var offer = Game.PendingTradeOffer;
        Assert.IsNotNull(offer, "opening the note answers nothing yet");
        Assert.IsTrue(offer.Selling);
        int units = offer.Items.Sum(i => i.units), stock = guild.StockUnits, till = guild.Copper, copper = seller.Copper;
        Assert.Greater(units, 0);
        yield return Press(Key.E);
        Assert.IsFalse(Game.TradeNoteShown, "an answered note closes");
        Assert.AreEqual(stock + units, guild.StockUnits, "the offered units reach the stock");
        Assert.AreEqual(copper + offer.Price, seller.Copper, "the seller gets the offered price");
        Assert.AreEqual(till - offer.Price, guild.Copper, "the till pays it");
        Assert.AreNotEqual(sellerNpc, Game.TradeAsker, "an answered asker leaves");
        Assert.IsTrue(Log.Any(l => l.Contains("El Jefe le compró ")));

        foreach (var a in guild.Adventurers.Where(a => a != seller)) a.Pack[Guild.WoodId] = 5;
        Time.timeScale = TimeScale;
        yield return Until(() => Game.TradeAsker && Game.TradeAsker.AtPlotSpot, 120, "another one to ask to sell");
        Time.timeScale = 1;
        var second = Game.TradeAsker;
        Assert.IsNotNull(second);
        AssertInFrontOfTheCounter(second);
        yield return Press(Key.E);
        yield return Press(Key.R);
        Assert.IsFalse(Game.TradeNoteShown, "R closes the note");
        Assert.IsTrue(Game.ShowcaseMenuShown, "R opens the shop counter");
        yield return Press(Key.Escape);
        yield return Press(Key.E);
        Assert.IsTrue(Game.TradeNoteShown);
        var data = second.Data;
        var before = (guild.StockUnits, guild.Copper, data.Copper, Guild.PackCount(data, Guild.WoodId));
        yield return Press(Key.Q);
        Assert.AreEqual(before, (guild.StockUnits, guild.Copper, data.Copper, Guild.PackCount(data, Guild.WoodId)), "Q changes nothing");
        Assert.AreNotEqual(second, Game.TradeAsker, "a rejected asker leaves");
        Assert.IsTrue(Log.Any(l => l.Contains("El Jefe rechazó la venta de")));
    }

    // The Boss lists wolf pelts for sale at the Shop Counter; the guild's adventurers buy them from Stock over time
    // within their daily demand while the shop is open; C sells the rest of the stock; listings survive a reboot.
    [UnityTest, Timeout(300000)]
    public IEnumerator TheBossListsAResourceAndAdventurersBuyItFromTheCounterOverTime()
    {
        var guild = Game.Guild;
        guild.Copper = 2000;
        guild.Stock["piel_lobo"] = 60;
        guild.Stock["gel_slime"] = 5;

        Assert.IsTrue(guild.ListResource("piel_lobo"));
        Assert.AreEqual(ResourceUse.Shop, guild.UseOf("piel_lobo"));
        Assert.AreEqual(ResourceUse.Crown, guild.UseOf("gel_slime"));
        Assert.AreEqual((20, 40), (guild.OnShelf("piel_lobo"), guild.Stock["piel_lobo"]), "a slot takes twenty; the rest stays in the storeroom");

        // Time passes: the NPCs buy supplies after their missions while the guild shop is open.
        Assert.IsTrue(guild.HireReceptionist(0, new System.Random(1)));
        guild.Policy = ReceptionPolicy.Trusting; // a request she holds for the Boss blocks the counter line for minutes
        PutBossAt(GuildHall.EntranceOutside + new Vector3(0, 1.1f, -10f)); // out on the square: near the counter she leaves it to him
        Time.timeScale = TimeScale;
        yield return Until(() =>
        {
            Assert.IsTrue(guild.Adventurers.TrueForAll(a => a.SuppliesToday <= Guild.SuppliesPerDay), "someone bought more than the daily demand");
            int have = guild.Stock.TryGetValue("piel_lobo", out int u) ? u : 0;
            return have + guild.OnShelf("piel_lobo") <= 60 - 4;
        }, 900, "the adventurers to buy listed supplies from the counter");
        Time.timeScale = 0;
        yield return null;
        yield return null;
        Assert.Greater(guild.ShopIncomeToday, 0);
        Assert.IsTrue(Log.Any(l => l.Contains("compran en el mostrador")), "the sales are told in the log");
        Debug.Log("[QA] shop: " + string.Join(" | ", Log.Where(l => l.Contains("compran en el mostrador")).Take(6)));

        // C at the counter: the Crown buys the rest of the stock, but not what is listed at the counter.
        PutBossAt(AtCounter);
        int kept = guild.Stock.TryGetValue("piel_lobo", out int n) ? n : 0;
        yield return Press(Key.C);
        Assert.IsTrue(guild.Stock.Keys.All(id => guild.UseOf(id) == ResourceUse.Shop), "C left something meant for the Crown: " + string.Join(",", guild.Stock.Keys));
        Assert.AreEqual(kept, guild.Stock.TryGetValue("piel_lobo", out n) ? n : 0, "C sold what is listed at the counter");

        var saved = (guild.BuyShare, guild.ListingPrice("piel_lobo"), guild.UseOf("piel_lobo"), guild.StockUnits);
        Game.Save();
        yield return BootScene();
        var back = Game.Guild;
        Assert.AreEqual(saved, (back.BuyShare, back.ListingPrice("piel_lobo"), back.UseOf("piel_lobo"), back.StockUnits));
        Time.timeScale = 1;
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator NoPlotLiesOnGuildLandAndEnoughSpotsRemainForMaxInhabitants()
    {
        yield return null;
        Assert.GreaterOrEqual(Territory.SpotCount, 2 * Territory.MaxInhabitants,
            "enough plot spots remain outside the reserved guild land for 2 x MaxInhabitants");

        foreach (var spot in Territory.Spots)
        {
            Assert.IsFalse(Territory.IsGuildLand(spot), $"plot spot {spot} lies on guild land");
            var lot = Rect.MinMaxRect(
                spot.x - Territory.LotHalf, spot.z - Territory.LotHalf,
                spot.x + Territory.LotHalf, spot.z + Territory.LotHalf);
            Assert.IsFalse(Territory.GuildLand.Overlaps(lot), $"plot lot {lot} touches guild land at {spot}");
        }

        foreach (var plot in Territory.Plots)
        {
            Assert.IsFalse(Territory.IsGuildLand(plot.Center), $"plot {plot.Index} center lies on guild land");
            var lot = Rect.MinMaxRect(
                plot.Center.x - Territory.LotHalf, plot.Center.z - Territory.LotHalf,
                plot.Center.x + Territory.LotHalf, plot.Center.z + Territory.LotHalf);
            Assert.IsFalse(Territory.GuildLand.Overlaps(lot), $"plot {plot.Index} lot touches guild land");
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator SceneBootsWithOpenPlanPlotsNotOnGuildLandOrRoadAndSignsMatchFreeStatus()
    {
        yield return null;
        var plan = Territory.Plan;
        Assert.IsNotNull(plan);
        Assert.AreEqual(Game.HallSeed, plan.Seed, "town plan seed must match the guild seed");
        Assert.AreEqual(TownTuning.OpenBandsAtStart, Territory.OpenBands);
        Assert.AreEqual(plan.PlotCountInOpenBands(TownTuning.OpenBandsAtStart), Territory.Plots.Count);

        foreach (var plot in Territory.Plots)
        {
            Assert.IsFalse(Territory.IsGuildLand(plot.Center), $"plot {plot.PlanId} center on guild land");
            Assert.IsFalse(plan.IsStreet(plot.Center.x, plot.Center.z), $"plot {plot.PlanId} center on road");
            Assert.AreEqual(plot.PlanId, plan.PlotAt(plot.Center.x, plot.Center.z)?.Id, $"plot {plot.PlanId} lookup mismatch");
            Assert.IsNotNull(Territory.SaleSignFor(plot.PlanId), $"free plot {plot.PlanId} missing sale sign");
        }

        // Buying a plot removes its sale sign while leaving other free signs intact, and moving near a free sign shows its text.
        var buyer = Game.Guild.Adventurers[0];
        buyer.Copper = 100000;
        var soldPlot = Territory.Plots[0];
        Assert.IsTrue(Game.Guild.BuyPlot(buyer, soldPlot.PlanId, 11, soldPlot.PriceFactor));
        Game.RefreshTown();
        yield return null;

        Assert.IsTrue(soldPlot.Occupied);
        Assert.IsNull(Territory.SaleSignFor(soldPlot.PlanId), "sold plot must have no sale sign");

        var freePlot = Territory.Plots[1];
        var freeSign = Territory.SaleSignFor(freePlot.PlanId);
        Assert.IsNotNull(freeSign, "free plot must keep its sale sign");
        PutBossAt(freeSign.transform.position + new Vector3(0f, 1.1f, 0f) + freePlot.FacingDirection * 3f);
        yield return null;
        var labels = freeSign.GetComponentsInChildren<TextMesh>();
        Assert.GreaterOrEqual(labels.Length, 3, "nearby sign must render EN VENTA, its use and price text");
        StringAssert.Contains("EN VENTA", labels[0].text);
        StringAssert.Contains("parcela para casa", labels[1].text);
        StringAssert.Contains(Currency.Format(Game.Guild.PriceFor(freePlot.PriceFactor)), labels[2].text);
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator HousesStandInsideTheirPlotCornersAndFaceTheStreet()
    {
        var plan = TownPlan.Generate(17);
        var stages = (HomeStage[])Enum.GetValues(typeof(HomeStage));
        var homes = new List<HomeData>();
        int owner = 0;
        for (int band = 0; band < 3; band++)
        {
            var bandPlots = plan.Plots.Where(p => p.Band == band).Take(stages.Length).ToList();
            Assert.AreEqual(stages.Length, bandPlots.Count, $"expected {stages.Length} plots in band {band}");
            for (int i = 0; i < stages.Length; i++)
                homes.Add(new HomeData { Owner = owner++, Plot = bandPlots[i].Id, Stage = stages[i], Seed = 101 + 37 * owner });
        }

        var save = new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done,
            Copper = 500,
            HallSeed = 17,
            Adventurers = Enumerable.Range(0, homes.Count).Select(i => new AdventurerData { Name = $"Casa{i}", Class = (AdventurerClass)(i % 8), Level = 1 }).ToList(),
            Homes = homes,
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();

        // Since BootScene maps saved plot indices in default sale order, resolve against the loaded guild's actual plot ids.
        foreach (var home in Game.Guild.Homes)
        {
            var plot = Territory.PlotByPlanId(home.Plot);
            Assert.IsNotNull(plot);
            var house = Game.Houses[home].house;
            Assert.IsNotNull(house);

            Vector3 houseFront = -house.transform.forward;
            houseFront.y = 0f;
            float dot = Vector3.Dot(houseFront.normalized, plot.FacingDirection.normalized);
            Assert.Greater(dot, 0.9f, $"house on plot {plot.PlanId} ({plot.District}, {home.Stage}) facing dot={dot:F3}");

            var L = Furniture.Layout(home.Seed, home.Stage, plot.District);
            foreach (var r in L.FootprintRects())
            {
                foreach (float lx in new[] { r.minX, r.maxX })
                    foreach (float lz in new[] { r.minZ, r.maxZ })
                    {
                        Vector3 world = house.transform.TransformPoint(new Vector3(lx, 0f, lz));
                        Assert.IsTrue(PointInQuad(new Vector2(world.x, world.z), plot.Corners),
                            $"house corner {world} ({plot.District}, {home.Stage}) outside plot {plot.PlanId} corners");
                    }
            }
        }
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator SleeperWalksHomeOnStreetsAndNeverCrossesOtherPlots()
    {
        var save = new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done,
            Copper = 500,
            HallSeed = 20261117,
            Day = 1,
            DayTime = Guild.TimeAt(Guild.BedHour(new Adventurer("Caminante 0")) + 0.1),
            Adventurers = Enumerable.Range(0, 8).Select(i => new AdventurerData { Name = $"Caminante {i}", Class = (AdventurerClass)(i % 8), Level = 1 }).ToList(),
            Homes = new List<HomeData> { new HomeData { Owner = 0, Plot = 25, Stage = HomeStage.Cottage, Seed = 77 } },
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();

        var sleeper = Npcs().Single(n => n.Data.Name == "Caminante 0");
        var home = Game.Guild.HomeOf(sleeper.Data);
        var plan = Territory.Plan;
        Assert.IsNotNull(home);

        bool sawStreet = false;
        Time.timeScale = TimeScale;
        float deadline = Time.time + 150f;
        while (sleeper.Current != State.Home)
        {
            Assert.Less(Time.time, deadline, "sleeper timed out walking home");
            if (sleeper.Current == State.ToHome && sleeper.InTown)
            {
                Vector3 p = sleeper.transform.position;
                Assert.IsFalse(GuildHall.IsInBuilding(p, -0.15f), $"sleeper walked through building at {p}");
                var hitPlot = plan.PlotAt(p.x, p.z);
                Assert.IsTrue(hitPlot == null || hitPlot.Id == home.Plot,
                    $"sleeper crossed foreign plot {hitPlot?.Id} instead of {home.Plot} at {p}");

                bool onPlaza = new Vector2(p.x, p.z).magnitude <= TownTuning.PlazaRadius + 0.5f;
                bool onStreet = plan.IsStreet(p.x, p.z);
                bool inOwnPlot = hitPlot != null && hitPlot.Id == home.Plot;
                if (onStreet && !onPlaza) sawStreet = true;
                Assert.IsTrue(onPlaza || onStreet || inOwnPlot, $"sleeper left roads and own plot at {p}");
            }
            yield return null;
        }
        Time.timeScale = 1;
        Assert.IsTrue(sawStreet, "sleeper should have walked along town streets");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator TakingPlotsOpensNextBandAndNewPlotsAppear()
    {
        yield return null;
        var plan = Territory.Plan;
        int openBefore = Territory.OpenBands;
        int countBefore = Territory.Plots.Count;
        Assert.AreEqual(TownTuning.OpenBandsAtStart, openBefore);

        int needOwned = countBefore - TownTuning.OpenNextBandWhenFreeBelow + 1;
        for (int i = 0; i < needOwned; i++)
        {
            var dummy = new Adventurer($"Buyer {i}") { Copper = 100000 };
            Game.Guild.Adventurers.Add(dummy);
            Game.Guild.BuyPlot(dummy, Territory.Plots[i].PlanId, i + 1, Territory.Plots[i].PriceFactor);
        }

        yield return new WaitForSeconds(1.5f);
        Assert.AreEqual(TownTuning.MaxBands, Territory.OpenBands, "band 4 should open once free plots drop below threshold");
        Assert.AreEqual(plan.Plots.Count, Territory.Plots.Count);
        Assert.Greater(Territory.Plots.Count, countBefore, "new plots must appear when the next band opens");

        var newPlot = Territory.Plots.Last();
        Assert.AreEqual(TownTuning.MaxBands - 1, newPlot.Band);
        Assert.IsNotNull(Territory.SaleSignFor(newPlot.PlanId), "newly opened band plots must have sale signs");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator TerrainIsFlatUnderPlotsAvenuesAndGateAndGateSitsAtWallRadius()
    {
        yield return null;
        var plan = Territory.Plan;
        var terrenoCollider = GameObject.Find("Terreno").GetComponent<MeshCollider>();
        Assert.IsNotNull(terrenoCollider);

        float SampleY(float x, float z)
        {
            var ray = new Ray(new Vector3(x, 50f, z), Vector3.down);
            Assert.IsTrue(terrenoCollider.Raycast(ray, out var hit, 100f), $"terrain raycast missed at ({x}, {z})");
            return hit.point.y;
        }

        // Gate stands on the main avenue at TownPlan.WallRadius(270).
        float expectedGateDist = (float)plan.WallRadius(TownTuning.MainAvenueAngle);
        Assert.AreEqual(0f, Game.GateDoorwayCentre.x, 0.05f);
        Assert.AreEqual(-expectedGateDist, Game.GateDoorwayCentre.z, 0.05f, "gate must sit at WallRadius(270)");
        Assert.AreEqual((float)plan.MainAvenue.Width, GuildBootstrap.MainRoadWidth, 0.05f);
        Assert.AreEqual(0f, SampleY(Game.GateDoorwayCentre.x, Game.GateDoorwayCentre.z), 0.001f);

        foreach (var plot in Territory.Plots)
            Assert.AreEqual(0f, SampleY(plot.Center.x, plot.Center.z), 0.001f, $"plot {plot.PlanId} not flat");

        foreach (var av in plan.Avenues)
        {
            double rad = av.AngleDegrees * Math.PI / 180.0;
            double maxR = plan.WallRadius(av.AngleDegrees);
            for (double r = TownTuning.PlazaRadius; r <= maxR; r += 10.0)
            {
                float x = (float)(r * Math.Cos(rad));
                float z = (float)(r * Math.Sin(rad));
                Assert.AreEqual(0f, SampleY(x, z), 0.001f, $"avenue {av.AngleDegrees:F1} at r={r:F0} not flat");
            }
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator BossCanWalkFromSquareToGateWithoutBeingStoppedByBoundary()
    {
        yield return null;
        PutBossAt(new Vector3(0f, 1.1f, -25f));
        Boss.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        yield return null;

        float gateZ = Game.GateDoorwayCentre.z;
        for (int step = 0; step < 900 && Boss.transform.position.z > gateZ + 1.5f; step++)
            Boss.Move(Vector3.back * 0.4f);

        Assert.LessOrEqual(Boss.transform.position.z, gateZ + 2.5f,
            $"Boss was stopped at z={Boss.transform.position.z:F1} before reaching gate at z={gateZ:F1}");

        // Boundary still stops the Boss outside the open bands away from the main avenue corridor.
        PutBossAt(new Vector3(Territory.BoundaryRadius - 5f, 1.1f, 0f));
        yield return null;
        for (int step = 0; step < 60; step++)
            Boss.Move(Vector3.right * 0.5f);
        Assert.LessOrEqual(Boss.transform.position.x, Territory.BoundaryRadius + 3f,
            "boundary must still stop the Boss outside the open bands");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator PressingENearAFreePlotSaleSignDoesNothing()
    {
        yield return null;
        var guild = Game.Guild;
        var plot = Territory.Plots[0];
        var sign = Territory.SaleSignFor(plot.PlanId);
        Assert.IsNotNull(sign, "free plot must have a sale sign");
        Assert.IsFalse(guild.IsBusiness(plot.PlanId), "free plot starts as a house plot");

        PutBossAt(sign.transform.position + new Vector3(0f, 1.1f, 0f) + plot.FacingDirection * 1.5f);
        yield return null;

        yield return Press(Key.E);
        Assert.IsFalse(guild.IsBusiness(plot.PlanId), "E near a free plot's sale sign must not change plot use");
        Assert.IsFalse(Game.BossMenuShown, "E near a free plot's sale sign must not open the Boss menu");
        Assert.IsNotNull(Territory.SaleSignFor(plot.PlanId), "free plot sale sign model must remain");
    }

    void FaceSeat(Seat seat)
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        var stand = seat.transform.position - seat.transform.forward * 0.85f;
        PutBossAt(new Vector3(stand.x, 1.1f, stand.z));
        var to = seat.transform.position - Boss.transform.position;
        to.y = 0f;
        Boss.transform.rotation = Quaternion.LookRotation(to);
        typeof(GuildBootstrap).GetField("pitch", Private).SetValue(Game, 35f);
        ((Transform)typeof(GuildBootstrap).GetField("cam", Private).GetValue(Game)).localEulerAngles = new Vector3(35f, 0f, 0f);
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator BossCanSelectAFreePlotOnTheOfficeTownMapAndToggleItsUse()
    {
        yield return null;
        var guild = Game.Guild;
        var plot = Territory.Plots[0];
        Assert.IsFalse(guild.IsBusiness(plot.PlanId), "free plot starts as a house plot");
        Assert.AreEqual(-1, Game.SelectedMapPlot, "no plot is selected on the map initially");

        // The office opens from the chair, and sitting takes a body.
        guild.PlayerLook = new CharacterLook { Name = "Kriss", Values = new Dictionary<string, int>() };
        typeof(GuildBootstrap).GetMethod("SpawnPlayerBody", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Game, null);
        FaceSeat(GuildHall.BossSeat);
        yield return null;
        yield return Press(Key.E);
        Assert.IsFalse(Game.BossMenuShown, "the first E sits him down");
        yield return Until(() => Game.BossSeated, 10, "the Boss sitting in his chair");
        yield return Press(Key.E);
        Assert.IsTrue(Game.BossMenuShown, "E sitting in the Boss's chair must open the Boss office menu");
        Game.OpenBossPlotsTab();
        Assert.IsTrue(Game.BossPlotsTabShown, "the Parcelas tab must be active");

        Game.SelectMapPlot(plot.PlanId);
        Assert.AreEqual(plot.PlanId, Game.SelectedMapPlot, "SelectMapPlot must select the plot");

        Game.ToggleSelectedMapPlotUse();
        Assert.IsTrue(guild.IsBusiness(plot.PlanId), "toggling use from the Parcelas panel must switch the plot to shop");

        Game.ToggleSelectedMapPlotUse();
        Assert.IsFalse(guild.IsBusiness(plot.PlanId), "toggling use again must switch the plot back to house");

        Game.SelectMapPlot(-1);
        Assert.AreEqual(-1, Game.SelectedMapPlot, "SelectMapPlot(-1) must clear the selection");

        yield return Press(Key.Escape);
        Assert.IsFalse(Game.BossMenuShown, "Escape must close the Boss office menu");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator BossCanSelectAGuildSiteOnTheOfficeTownMapBuildAndDemolish()
    {
        yield return null;
        var guild = Game.Guild;
        guild.Copper = Guild.ParkCopper * 2;
        guild.Stock[Guild.WoodId] = Guild.ParkWood * 2;
        guild.Stock[Guild.StoneId] = Guild.ParkStone * 2;
        Assert.AreEqual(-1, Game.SelectedMapSite, "no site is selected on the map initially");

        Game.OpenBossPlotsTab();
        Assert.IsTrue(Game.BossPlotsTabShown, "the Parcelas tab must be active");

        Game.SelectMapSite(0);
        Assert.AreEqual(0, Game.SelectedMapSite, "SelectMapSite(0) must select site 0");

        Assert.IsTrue(Game.BuildOnSelectedSite(GuildSiteKind.Park), "BuildOnSelectedSite(Park) must succeed with copper and stock for a Park");
        Assert.IsTrue(guild.Sites.ContainsKey(0) && guild.Sites[0].Building, "guild.Sites[0].Building must be true after starting the site");
        Assert.AreEqual(Guild.ParkCopper, guild.Copper, "copper must go down by the Park cost");
        Assert.AreEqual(Guild.ParkWood, guild.Stock[Guild.WoodId], "wood stock must go down by the Park cost");
        Assert.AreEqual(Guild.ParkStone, guild.Stock[Guild.StoneId], "stone stock must go down by the Park cost");

        Assert.IsFalse(Game.BuildOnSelectedSite(GuildSiteKind.Park), "a second build on the same site must fail");

        Assert.IsTrue(Game.DemolishSelectedSite(), "DemolishSelectedSite must return true");
        Assert.IsFalse(guild.Sites.ContainsKey(0), "the site must be gone after DemolishSelectedSite");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator BossCanBuildOnAFreePlotFromTheOfficeTownMapToSellItBuilt()
    {
        yield return null;
        var guild = Game.Guild;
        var plot = Territory.Plots[0];
        var planPlot = Territory.Plan.Plot(plot.PlanId);
        var (woodCost, stoneCost, workersCost, _) = guild.GuildBuildCost(planPlot);
        guild.Copper = workersCost * 2;
        guild.Stock[Guild.WoodId] = woodCost * 2;
        guild.Stock[Guild.StoneId] = stoneCost * 2;

        Game.OpenBossPlotsTab();
        Assert.IsTrue(Game.BossPlotsTabShown, "the Parcelas tab must be active");

        Game.SelectMapPlot(plot.PlanId);
        Assert.AreEqual(plot.PlanId, Game.SelectedMapPlot, "SelectMapPlot must select the free plot");

        Assert.IsTrue(Game.BuildOnSelectedPlot(), "BuildOnSelectedPlot must succeed with enough copper, wood and stone");
        var home = guild.Homes.SingleOrDefault(h => h.Plot == plot.PlanId);
        Assert.IsNotNull(home, "guild must have a Home on the plot");
        Assert.IsTrue(home.GuildBuilt, "the home must be marked GuildBuilt");
        Assert.IsTrue(home.Building, "the home must be Building");
        Assert.IsNull(home.Owner, "a guild build in progress has no owner");
        Assert.AreEqual(workersCost, guild.Copper, "copper must go down by the worker fee of GuildBuildCost");
        Assert.AreEqual(woodCost, guild.Stock[Guild.WoodId], "wood stock must go down by GuildBuildCost");
        Assert.AreEqual(stoneCost, guild.Stock[Guild.StoneId], "stone stock must go down by GuildBuildCost");

        Assert.IsFalse(Game.BuildOnSelectedPlot(), "a second BuildOnSelectedPlot on the same plot must fail");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator HomeUnderConstructionShowsTwoWorkersUntilBuildEnds()
    {
        var save = new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done,
            Copper = 500,
            Day = 1,
            Adventurers = Enumerable.Range(0, 8).Select(i => new AdventurerData { Name = $"Vecino {i}", Class = (AdventurerClass)i, Level = 1 }).ToList(),
            Homes = new List<HomeData> { new HomeData { Owner = 0, Plot = 0, Stage = HomeStage.Foundation, Building = true, BuildStartDay = 1, Seed = 5 } },
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();

        yield return Until(() => Game.VisibleWorkers > 0, 10, "the workers on the plot"); // the plots are laid out a moment after loading
        Assert.AreEqual(2, Game.VisibleWorkers, "a home at Foundation with Building true must load with 2 workers");
        var home = Game.Guild.Homes.Single();
        home.Building = false;
        Game.RefreshTown();
        yield return null;
        Assert.AreEqual(0, Game.VisibleWorkers, "workers must be removed after Building becomes false and RefreshTown runs");
    }

    // A cook baking at a campfire (or anyone at the well) is in the Gathering state too, but is not in a social gathering.
    static bool Socialising(AdventurerNpc n) => n.Current == State.Gathering && !n.OnWellTrip && !n.OnCampfireTrip;

    [UnityTest, Timeout(120000)]
    public IEnumerator GuildNpcsGatherOnTheSquareInClearAfternoonWeatherAndLeaveOnTime()
    {
        var guild = Game.Guild;
        guild.Day = 1;
        guild.DayTime = Guild.TimeAt(15);
        guild.WeatherToday = new WeatherDay { Cover = 0, Front = false };
        Assert.AreEqual(Weather.Clear, guild.Weather);

        float plazaCenterZ = -19.2f + (GuildHall.EntranceCenter.z + 10f);
        float plazaNorthZ = plazaCenterZ + 5.0f;
        float plazaSouthZ = plazaCenterZ - 5.0f;

        AdventurerNpc[] gatherers = null;
        try
        {
            AdventurerNpc.GatherChanceOverride = 1f;
            Time.timeScale = TimeScale;

            yield return Until(() =>
            {
                if (Game.GatheringCount < 2) return false;
                var current = Npcs().Where(Socialising).ToArray();
                return current.All(n => n.GatherCenter is Vector3 c
                    && Vector2.Distance(new Vector2(n.transform.position.x, n.transform.position.z), new Vector2(c.x, c.z)) <= 3f);
            }, 60f, "at least 2 NPCs gathering within 3 m of their group centre");

            gatherers = Npcs().Where(Socialising).ToArray();
            Assert.GreaterOrEqual(gatherers.Length, 2, "expected at least 2 gathering NPCs");
            Assert.AreEqual(gatherers.Length, Game.GatheringCount);

            var groupCounts = new Dictionary<Vector3, int>();
            foreach (var npc in gatherers)
            {
                Assert.IsTrue(npc.GatherCenter.HasValue, $"{npc.name} missing GatherCenter");
                Vector3 c = npc.GatherCenter.Value;
                Assert.GreaterOrEqual(c.x, -9f, $"group centre {c} west of square");
                Assert.LessOrEqual(c.x, 9f, $"group centre {c} east of square");
                Assert.GreaterOrEqual(c.z, plazaSouthZ, $"group centre {c} south of square");
                Assert.LessOrEqual(c.z, plazaNorthZ, $"group centre {c} north of square");
                float dist = Vector2.Distance(new Vector2(npc.transform.position.x, npc.transform.position.z), new Vector2(c.x, c.z));
                Assert.LessOrEqual(dist, 3f, $"{npc.name} too far from group centre {c} ({dist:F2} m)");
                groupCounts[c] = (groupCounts.TryGetValue(c, out int n) ? n : 0) + 1;
            }
            Assert.LessOrEqual(groupCounts.Count, AdventurerNpc.GatherMaxGroups, "too many gathering groups");
            foreach (var kv in groupCounts)
                Assert.LessOrEqual(kv.Value, AdventurerNpc.GatherMaxSize, $"group at {kv.Key} exceeded max size");

            AdventurerNpc.GatherChanceOverride = null;
            yield return Until(() => gatherers.All(n => !n || !Socialising(n)),
                AdventurerNpc.GatherStayMax + 30f, "gathering NPCs to leave within GatherStayMax plus walk");
        }
        finally
        {
            AdventurerNpc.GatherChanceOverride = null;
            Time.timeScale = 1;
        }
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator FinishedParkHostsGatheringGroupsNearItsCenter()
    {
        var guild = Game.Guild;
        guild.Day = 1;
        guild.DayTime = Guild.TimeAt(15);
        guild.WeatherToday = new WeatherDay { Cover = 0, Front = false };
        Assert.AreEqual(Weather.Clear, guild.Weather);

        guild.SetSiteCount(Territory.Plan);
        guild.Sites[0] = new GuildSiteState { SiteId = 0, Kind = GuildSiteKind.Park, Building = false };
        Game.UpdateGuildSites();

        var parkCenters = Game.FinishedParkCenters();
        Assert.AreEqual(1, parkCenters.Count, "expected one finished park centre");
        Vector3 parkCenter = parkCenters[0];

        AdventurerNpc[] gatherers = null;
        try
        {
            AdventurerNpc.GatherChanceOverride = 1f;
            Time.timeScale = TimeScale;

            yield return Until(() =>
            {
                if (Game.GatheringCount < 2) return false;
                var current = Npcs().Where(Socialising).ToArray();
                return current.Any(n => n.GatherCenter is Vector3 c
                    && Vector2.Distance(new Vector2(c.x, c.z), new Vector2(parkCenter.x, parkCenter.z)) <= 6f
                    && Vector2.Distance(new Vector2(n.transform.position.x, n.transform.position.z), new Vector2(c.x, c.z)) <= 3f);
            }, 60f, "at least one gathering group within 6 m of the park centre");

            gatherers = Npcs().Where(Socialising).ToArray();
            Assert.GreaterOrEqual(gatherers.Length, 2, "expected at least 2 gathering NPCs");
            Assert.IsTrue(gatherers.Any(n => n.GatherCenter is Vector3 c
                && Vector2.Distance(new Vector2(c.x, c.z), new Vector2(parkCenter.x, parkCenter.z)) <= 6f),
                $"expected at least one gathering centre within 6 m of park centre {parkCenter}");

            AdventurerNpc.GatherChanceOverride = null;
            yield return Until(() => gatherers.All(n => !n || !Socialising(n)),
                AdventurerNpc.GatherStayMax + 30f, "gathering NPCs to leave within GatherStayMax plus walk");
        }
        finally
        {
            AdventurerNpc.GatherChanceOverride = null;
            Time.timeScale = 1;
        }
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator FinishedTrainingGroundHostsTrainingGroupsNearItsCenter()
    {
        var guild = Game.Guild;
        guild.Day = 1;
        guild.DayTime = Guild.TimeAt(15);
        guild.WeatherToday = new WeatherDay { Cover = 0, Front = false };
        Assert.AreEqual(Weather.Clear, guild.Weather);

        guild.SetSiteCount(Territory.Plan);
        guild.Sites[0] = new GuildSiteState { SiteId = 0, Kind = GuildSiteKind.TrainingGround, Building = false };
        Game.UpdateGuildSites();

        var trainingCenters = Game.FinishedSiteCenters(GuildSiteKind.TrainingGround);
        Assert.AreEqual(1, trainingCenters.Count, "expected one finished training ground centre");
        Vector3 trainingCenter = trainingCenters[0];

        try
        {
            AdventurerNpc.TrainChanceOverride = 1f;
            Time.timeScale = TimeScale;

            yield return Until(() =>
            {
                var current = Npcs().Where(n => n.Current == State.Gathering).ToArray();
                return current.Any(n => n.GatherCenter is Vector3 c
                    && Vector2.Distance(new Vector2(c.x, c.z), new Vector2(trainingCenter.x, trainingCenter.z)) <= 6f
                    && Vector2.Distance(new Vector2(n.transform.position.x, n.transform.position.z), new Vector2(c.x, c.z)) <= 3f);
            }, 60f, "at least one training group within 6 m of the training ground centre");

            var trainers = Npcs().Where(n => n.Current == State.Gathering).ToArray();
            Assert.IsTrue(trainers.Any(n => n.GatherCenter is Vector3 c
                && Vector2.Distance(new Vector2(c.x, c.z), new Vector2(trainingCenter.x, trainingCenter.z)) <= 6f),
                $"expected at least one training group centre within 6 m of training ground centre {trainingCenter}");
        }
        finally
        {
            AdventurerNpc.TrainChanceOverride = null;
            AdventurerNpc.GatherChanceOverride = null;
            Time.timeScale = 1;
        }
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator FinishedFairHostsRentingNpcAtAStallSpot()
    {
        var guild = Game.Guild;
        guild.Day = 1;
        guild.DayTime = Guild.TimeAt(12);
        guild.WeatherToday = new WeatherDay { Cover = 0, Front = false };
        Assert.AreEqual(Weather.Clear, guild.Weather);

        guild.SetSiteCount(Territory.Plan);
        guild.Sites[0] = new GuildSiteState { SiteId = 0, Kind = GuildSiteKind.Fair, Building = false };
        Game.UpdateGuildSites();

        var stallSpots = Game.FairStallSpots();
        Assert.AreEqual(Guild.FairStallsAt(1), stallSpots.Count, "expected one finished fair with 4 stall spots");

        var vendor = Npcs().First(n => !n.IsViewer && guild.ShopOf(n.Data) == null && !guild.SleepTime(n.Data) && (Guild.BedHour(n.Data) - 12 + 24) % 24 >= 2);
        var pelt = guild.Story.FindResource("piel_lobo");
        Assert.IsNotNull(pelt);
        guild.SetUse(pelt.Id, ResourceUse.NotBought);
        vendor.Data.Bread = NeedsTuning.CookStockBread; // a cook with nothing to bake goes to its stall
        vendor.Data.Wheat = NeedsTuning.WheatPerBread; // and has no wheat to ask the Boss for at the counter
        vendor.Data.Pack[pelt.Id] = Guild.PackCapacity + 10;
        guild.SellPack(vendor.Data);
        Assert.IsTrue(guild.RentsStallToday(vendor.Data), "SellPack with excess must make the NPC a fair renter today");

        try
        {
            AdventurerNpc.FairTendChanceOverride = 1f;
            Time.timeScale = TimeScale;

            yield return Until(() =>
                vendor.Current == State.Gathering
                && stallSpots.Any(s => Vector3.Distance(vendor.transform.position, s) <= 1.5f),
                60f, "the renting NPC to reach a fair stall spot");

            Assert.IsTrue(stallSpots.Any(s => Vector3.Distance(vendor.transform.position, s) <= 1.5f),
                $"expected {vendor.name} at {vendor.transform.position} to be within 1.5 m of a fair stall spot");
        }
        finally
        {
            AdventurerNpc.FairTendChanceOverride = null;
            AdventurerNpc.TrainChanceOverride = null;
            AdventurerNpc.GatherChanceOverride = null;
            Time.timeScale = 1;
        }
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator FinishedTempleHostsPrayingNpcWhoPaysOfferingAndBecomesBlessed()
    {
        var guild = Game.Guild;
        guild.Day = 1;
        guild.DayTime = Guild.TimeAt(12);
        guild.WeatherToday = new WeatherDay { Cover = 0, Front = false };
        Assert.AreEqual(Weather.Clear, guild.Weather);

        guild.SetSiteCount(Territory.Plan);
        guild.Sites[0] = new GuildSiteState { SiteId = 0, Kind = GuildSiteKind.Temple, Building = false };
        Game.UpdateGuildSites();

        var praySpots = Game.TemplePraySpots();
        Assert.Greater(praySpots.Count, 0, "expected at least one finished temple pray spot");
        foreach (var spot in praySpots)
            Assert.IsFalse(Physics.CheckSphere(spot, 0.3f, ~0, QueryTriggerInteraction.Ignore), $"pray spot {spot} overlaps solid collider");

        var pilgrim = Npcs().First(n => !n.IsViewer && !guild.SleepTime(n.Data) && (Guild.BedHour(n.Data) - 12 + 24) % 24 >= 2);
        foreach (var npc in Npcs())
        {
            npc.Data.Blessed = false;
            npc.Data.Copper = npc == pilgrim ? Guild.TempleOffering * 4 : 0;
        }
        pilgrim.Data.Bread = NeedsTuning.CookStockBread; // a cook would buy wheat (and pay the till) instead of praying
        pilgrim.Data.Wheat = NeedsTuning.WheatPerBread; // or go to the counter to ask the Boss for it
        int copperBefore = guild.Copper;

        try
        {
            AdventurerNpc.PrayChanceOverride = 1f;
            Time.timeScale = TimeScale;

            yield return Until(() => guild.Adventurers.Any(a => a.Blessed),
                AdventurerNpc.PrayStayMax + 60f, "some NPC to finish praying and become Blessed");

            int blessings = guild.Adventurers.Count(a => a.Blessed);
            Assert.GreaterOrEqual(blessings, 1, "expected at least one Blessed adventurer");
            Assert.AreEqual(copperBefore + blessings * Guild.TempleOffering, guild.Copper,
                "guild Copper must rise by TempleOffering per blessing");
        }
        finally
        {
            AdventurerNpc.PrayChanceOverride = null;
            AdventurerNpc.FairTendChanceOverride = null;
            AdventurerNpc.TrainChanceOverride = null;
            AdventurerNpc.GatherChanceOverride = null;
            Time.timeScale = 1;
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator NearCottageRebuildsHollowOpensDoorWithEAndReturnsToSolidWhenFar()
    {
        var save = new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done,
            Copper = 500,
            Day = 1,
            Adventurers = Enumerable.Range(0, 8).Select(i => new AdventurerData { Name = $"Vecino {i}", Class = (AdventurerClass)i, Level = 1 }).ToList(),
            Homes = new List<HomeData> { new HomeData { Owner = -1, ForSale = true, Plot = 0, Stage = HomeStage.Cottage, Seed = 5 } },
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        Time.timeScale = 1f;

        var home = Game.Guild.Homes.Single();
        var plot = Territory.PlotByPlanId(home.Plot);
        Assert.IsNotNull(plot);

        PutBossAt(plot.Center + plot.FacingDirection * 10f + Vector3.up * 1.1f);
        yield return Until(() => Game.IsHouseOpen(home), 5f, "cottage to open when Boss is 10 m in front");
        yield return null; // the solid house it replaces is destroyed at the end of that frame

        var house = Game.Houses[home].house;
        var L = Furniture.Layout(home.Seed, home.Stage, plot.District);
        Vector3 insideMid = house.transform.TransformPoint(new Vector3(L.X, L.Plinth + L.Storey * 0.5f, L.Z));
        Assert.IsFalse(Physics.CheckSphere(insideMid, 0.3f, ~0, QueryTriggerInteraction.Ignore),
            "ground storey of open cottage must be hollow inside");

        Vector3 frontWall = house.transform.TransformPoint(new Vector3(L.X - L.W * 0.5f + 0.15f, L.Plinth + 0.45f, L.Front + Furniture.WallThickness * 0.5f));
        Assert.IsTrue(Physics.CheckSphere(frontWall, 0.3f, ~0, QueryTriggerInteraction.Ignore),
            "front wall away from the door must have a collider");

        PutBossAt(house.transform.TransformPoint(L.DoorStep) + Vector3.up * 1.1f);
        yield return null;
        yield return Press(Key.E);
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(Game.IsDoorOpen(home), "pressing E at DoorStep must open the door");

        PutBossAt(plot.Center + plot.FacingDirection * 60f + Vector3.up * 1.1f);
        yield return Until(() => !Game.IsHouseOpen(home), 5f, "cottage to return to solid at 60 m");
        Assert.IsFalse(Game.IsDoorOpen(home), "door must close when house stops being open");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator KnockOnFriendOpensAndOnAbsentStaysClosed()
    {
        var save = new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done,
            Copper = 500,
            Day = 1,
            Adventurers = Enumerable.Range(0, 8).Select(i => new AdventurerData { Name = $"Vecino {i}", Class = (AdventurerClass)i, Level = 1 }).ToList(),
            Homes = new List<HomeData> { new HomeData { Owner = 0, Plot = 0, Stage = HomeStage.Cottage, Seed = 5 } },
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        Time.timeScale = 1f;

        var home = Game.Guild.Homes.Single();
        var owner = home.Owner;
        var ownerNpc = Npcs().Single(n => n.Data == owner);
        var plot = Territory.PlotByPlanId(home.Plot);
        Assert.IsNotNull(plot);

        var house = Game.Houses[home].house;
        var L = Furniture.Layout(home.Seed, home.Stage, plot.District);
        Vector3 doorStepWorld = house.transform.TransformPoint(L.DoorStep);

        PutBossAt(doorStepWorld + Vector3.up * 1.1f);
        yield return Until(() => Game.IsHouseOpen(home), 5f, "cottage to open near Boss");

        // Ensure owner NPC is far away in the hall.
        ownerNpc.transform.position = Vector3.zero;
        yield return null;
        yield return Press(Key.E);
        Assert.IsTrue(Game.KnockPending, "knock must be pending right after pressing E");
        yield return new WaitForSeconds(2.5f);
        Assert.IsFalse(Game.KnockPending);
        Assert.IsFalse(Game.IsDoorOpen(home), "door must stay closed when owner is absent");
        Assert.AreEqual(GuildBootstrap.KnockNobodyLine, Game.LastKnockAnswer);

        // Give the owner 3 memories with the Boss (Affection, weight 5), move owner next to door step, advance day.
        owner.Memories.Add(MemoryKind.OutingWithBoss, Memory.BossId, "Cueva", 1, Feeling.Affection, 5);
        owner.Memories.Add(MemoryKind.GoodSale, Memory.BossId, null, 1, Feeling.Affection, 5);
        owner.Memories.Add(MemoryKind.Purchase, Memory.BossId, null, 1, Feeling.Affection, 5);
        Game.Guild.Day = 2;
        house = Game.Houses[home].house;
        doorStepWorld = house.transform.TransformPoint(L.DoorStep);
        ownerNpc.transform.position = doorStepWorld + plot.FacingDirection * 1.5f;
        PutBossAt(doorStepWorld + Vector3.up * 1.1f);
        yield return null;
        yield return Press(Key.E);
        Assert.IsTrue(Game.KnockPending);
        yield return new WaitForSeconds(2.5f);
        Assert.IsTrue(Game.IsDoorOpen(home), "friend must open the door");
        Assert.AreEqual(GuildBootstrap.KnockWelcomeLine, Game.LastKnockAnswer);
        Assert.IsTrue(owner.Memories.Entries.Any(m => m.Kind == MemoryKind.BossVisit && m.Other == Memory.BossId && m.Feeling == Feeling.Affection),
            "owner must remember the BossVisit");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator TownTreesGrowOnlyInFreePlotsWithTheCrownInside()
    {
        var save = new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done,
            Copper = 500,
            HallSeed = 20261117,
            Adventurers = Enumerable.Range(0, 8).Select(i => new AdventurerData { Name = $"Vecino {i}", Class = (AdventurerClass)i, Level = 1 }).ToList(),
            Homes = new List<HomeData>
            {
                new HomeData { Owner = 0, Plot = 0, Stage = HomeStage.Cottage, Seed = 5 },
                new HomeData { Owner = 1, Plot = 5, Stage = HomeStage.House, Seed = 17 },
            },
        };
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        yield return Until(() => Territory.IsTownDressed, 30f, "town to finish dressing");

        Assert.IsTrue(Greenery.Ready, "greenery scans must be ready");
        Assert.IsNotNull(Territory.TownGreenery, "town greenery field must exist");
        Assert.IsTrue(Territory.TownGreenery.NoShadows, "town greenery must not cast shadows");
        Assert.Greater(Territory.TownTrees.Count, 0, "dressed town must have free-plot trees");

        void AssertTownTreesValid()
        {
            var plan = Territory.Plan;
            foreach (var tree in Territory.TownTrees)
            {
                var p2 = new Vector2(tree.Position.x, tree.Position.z);
                var plot = Territory.PlotAt(tree.Position);
                Assert.IsNotNull(plot, $"town tree at {tree.Position} must lie inside a plot");
                Assert.IsFalse(plot.Occupied, $"town tree at {tree.Position} must not lie inside occupied plot {plot.PlanId}");
                Assert.IsFalse(plan.IsStreet(p2.x, p2.y), $"town tree at {tree.Position} must not lie on a street");
                Assert.GreaterOrEqual(p2.magnitude, (float)TownTuning.PlazaRadius + tree.CrownRadius + Territory.CrownClear - 0.01f,
                    $"town tree at {tree.Position} must clear plaza plus crown");
                for (int i = 0; i < 4; i++)
                {
                    Vector2 a = new Vector2(plot.Corners[i].x, plot.Corners[i].z);
                    Vector2 b = new Vector2(plot.Corners[(i + 1) & 3].x, plot.Corners[(i + 1) & 3].z);
                    float edgeDist = DistanceToSegment(p2, a, b);
                    Assert.GreaterOrEqual(edgeDist, tree.CrownRadius - 0.01f,
                        $"town tree at {tree.Position} (crown {tree.CrownRadius:F2}) edge {i} distance {edgeDist:F2} m outside plot {plot.PlanId}");
                }
            }

            var treeInstances = new List<(int kind, Vector3 position)>();
            Territory.TownGreenery.CopyInstances(GreeneryClass.Tree, treeInstances);
            Assert.AreEqual(Territory.TownTrees.Count, treeInstances.Count, "TownTrees must match Tree instances in town greenery");
            foreach (var (kind, pos) in treeInstances)
            {
                Assert.AreEqual(GreeneryRole.Broadleaf, Greenery.Kinds[kind].Role, "town trees must be Broadleaf only");
                var instPlot = Territory.PlotAt(pos);
                Assert.IsNotNull(instPlot, $"Tree instance at {pos} must be inside a plot");
                Assert.IsFalse(instPlot.Occupied, $"Tree instance at {pos} must not be in occupied plot {instPlot.PlanId}");
                Assert.IsFalse(plan.IsStreet(pos.x, pos.z), $"Tree instance at {pos} must not be on a street");
            }
        }

        AssertTownTreesValid();

        // Buying a free plot rebuilds the town greenery and removes all trees inside the sold plot.
        var freePlot = Territory.Plots.FirstOrDefault(p => !p.Occupied
            && Territory.TownTrees.Any(t => Territory.PlotAt(t.Position)?.PlanId == p.PlanId))
            ?? Territory.Plots.First(p => !p.Occupied);
        var buyer = Game.Guild.Adventurers.First(a => Game.Guild.HomeOf(a) == null);
        buyer.Copper = 500000;
        Assert.IsTrue(Game.Guild.BuyPlot(buyer, freePlot.PlanId, 42, freePlot.PriceFactor));
        Game.RefreshTown();
        yield return Until(() => Territory.IsTownDressed, 30f, "town to re-dress after plot purchase");
        Assert.IsTrue(freePlot.Occupied);
        Assert.IsFalse(Territory.TownTrees.Any(t => Territory.PlotAt(t.Position)?.PlanId == freePlot.PlanId),
            $"bought plot {freePlot.PlanId} must have no trees after rebuild");
        AssertTownTreesValid();
    }

    static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        float t = lenSq > 1e-8f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
        return Vector2.Distance(p, a + ab * t);
    }

    static bool PointInQuad(Vector2 p, Vector3[] corners)
    {
        bool pos = false, neg = false;
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = new Vector2(corners[i].x, corners[i].z);
            Vector2 b = new Vector2(corners[(i + 1) & 3].x, corners[(i + 1) & 3].z);
            float cross = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            if (cross > 1e-4f) pos = true;
            else if (cross < -1e-4f) neg = true;
            if (pos && neg) return false;
        }
        return true;
    }
}
