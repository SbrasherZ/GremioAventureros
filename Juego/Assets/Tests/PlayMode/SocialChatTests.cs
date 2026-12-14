using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using State = AdventurerNpc.State;

public class SocialChatTests : GuildSceneFixture
{
    [UnityTest, Timeout(60000)]
    public IEnumerator TwoIdleGuildNpcsWithZeroSocialChatAndRestoreSocial()
    {
        Game.Save();
        yield return BootScene();

        var npcs = Npcs();
        var pair = npcs.Where(n => !n.IsViewer && n.Current == State.Idle && !Game.SleepTime(n)).Take(2).ToArray();
        Assert.AreEqual(2, pair.Length, "expected two awake idle guild NPCs");

        foreach (var n in npcs)
            n.Data.Social = NeedsTuning.Full;

        var a = pair[0];
        var b = pair[1];
        a.transform.position = GuildHall.ClampReceptionSpot(GuildHall.QueueCenter + new Vector3(-0.7f, 0f, -2f));
        b.transform.position = GuildHall.ClampReceptionSpot(GuildHall.QueueCenter + new Vector3(0.7f, 0f, -2f));
        a.Data.Social = 0;
        b.Data.Social = 0;
        a.Data.Wheat = b.Data.Wheat = NeedsTuning.WheatPerBread; // a cook without wheat would leave the chat to ask for it at the counter

        bool aEntered = false, bEntered = false;
        Time.timeScale = 4f;
        float deadline = Time.realtimeSinceStartup + 30f;
        while (Time.realtimeSinceStartup < deadline)
        {
            aEntered |= a.Current == State.Chatting;
            bEntered |= b.Current == State.Chatting;
            if (aEntered && bEntered && a.Current != State.Chatting && b.Current != State.Chatting
                && a.Data.Social > NeedsTuning.ChatBelow && b.Data.Social > NeedsTuning.ChatBelow)
                break;
            yield return null;
        }
        Time.timeScale = 1f;

        Assert.IsTrue(aEntered && bEntered, $"both NPCs should enter State.Chatting (a={aEntered}, b={bEntered})");
        Assert.AreNotEqual(State.Chatting, a.Current, "first NPC should leave State.Chatting");
        Assert.AreNotEqual(State.Chatting, b.Current, "second NPC should leave State.Chatting");
        Assert.Greater(a.Data.Social, NeedsTuning.ChatBelow, "first NPC social should rise above ChatBelow");
        Assert.Greater(b.Data.Social, NeedsTuning.ChatBelow, "second NPC social should rise above ChatBelow");
        Assert.IsTrue(Log.Any(l => l.Contains("charla con")), "social chat start should be logged");
        Assert.IsTrue(Log.Any(l => l.Contains("se separan") || l.Contains("se van juntos")), "social chat end should be logged");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator HungryNpcWalksToCookShowsPhysicalBreadPropBubblesAndSalesLog()
    {
        Game.Save();
        yield return BootScene();

        var npcs = Npcs();
        var pair = npcs.Where(n => !n.IsViewer && n.Current == State.Idle && !Game.SleepTime(n)).Take(2).ToArray();
        Assert.AreEqual(2, pair.Length);

        foreach (var n in npcs)
        {
            n.Data.Social = NeedsTuning.Full;
            n.Data.Hunger = NeedsTuning.Full;
            n.Data.Thirst = NeedsTuning.Full;
            n.Data.Bread = NeedsTuning.CarryBread;
            n.Data.Wheat = 0;
            n.Data.Potions = Guild.CarryPotions;
        }
        Game.Guild.Board.Clear();

        var cook = pair[0];
        var buyer = pair[1];
        cook.Data.SetMainJobLevel(MainJob.Cook, 1);
        cook.Data.Bread = NeedsTuning.CookKeepBread + 2;
        buyer.Data.SetMainJobLevel(MainJob.Cook, 0);
        buyer.Data.Bread = 0;
        buyer.Data.Copper = NeedsTuning.BreadPrice * 3;
        cook.transform.position = GuildHall.ClampReceptionSpot(GuildHall.QueueCenter + new Vector3(-0.8f, 0f, -2f));
        buyer.transform.position = GuildHall.ClampReceptionSpot(GuildHall.QueueCenter + new Vector3(0.8f, 0f, -2f));

        bool sawHandTrade = false, sawPhysicalBreadProp = false;
        Time.timeScale = 4f;
        float deadline = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < deadline)
        {
            sawHandTrade |= buyer.InHandTrade || cook.InHandTrade;
            sawPhysicalBreadProp |= buyer.HasHandTradeProp || cook.HasHandTradeProp;
            if (buyer.Data.Bread >= 2 && !buyer.InHandTrade && !cook.InHandTrade) break;
            yield return null;
        }
        Time.timeScale = 1f;

        Assert.IsTrue(sawHandTrade, "buyer and cook should engage in a physical face-to-face hand trade");
        Assert.IsTrue(sawPhysicalBreadProp, "a 3D bread loaf prop should be visibly held in hand during the sale");
        Assert.GreaterOrEqual(buyer.Data.Bread, 2, "buyer received bread loaves");
        Assert.IsTrue(Log.Any(l => l.Contains("compró") && l.Contains("pan")), string.Join("\n", Log));
    }

    [UnityTest, Timeout(90000)]
    public IEnumerator AlchemistBrewsAtAlchemyTableAndSellsPotionHandToHandWithFlaskProp()
    {
        Game.Save();
        yield return BootScene();

        Assert.IsNotNull(Game.PlazaAlchemyTable, "Plaza should spawn the 3D Alchemy Table station");

        var npcs = Npcs();
        var pair = npcs.Where(n => !n.IsViewer && n.Current == State.Idle && !Game.SleepTime(n)).Take(2).ToArray();
        Assert.AreEqual(2, pair.Length);

        foreach (var n in npcs)
        {
            n.Data.Social = NeedsTuning.Full;
            n.Data.Hunger = NeedsTuning.Full;
            n.Data.Thirst = NeedsTuning.Full;
            n.Data.Bread = NeedsTuning.CarryBread;
            n.Data.Wheat = 0;
            n.Data.Potions = Guild.CarryPotions;
        }
        Game.Guild.Board.Clear();

        var alchemist = pair[0];
        var buyer = pair[1];
        alchemist.Data.SetMainJobLevel(MainJob.Cook, 0);
        alchemist.Data.SetMainJobLevel(MainJob.Alchemist, 1);
        alchemist.Data.Potions = Guild.AlchemistKeepPotions + 1; // 3 potions; brews one more from pack reagents to have 2 spare
        alchemist.Data.Pack["hierbas"] = 2;
        alchemist.Data.Pack["gel_slime"] = 1;
        buyer.Data.SetMainJobLevel(MainJob.Alchemist, 0);
        buyer.Data.Copper = 2000;
        // Keep buyer standing idle in Reception while alchemist walks out, brews at the plaza table, and returns.
        buyer.BossTalkFace = buyer.transform.position + Vector3.forward;

        Vector3 tablePos = Game.PlazaAlchemyTable.transform.position;
        alchemist.transform.position = tablePos + new Vector3(1.5f, 0f, 0f);

        bool sawBrewTrip = false, sawBrewProp = false;
        Time.timeScale = 4f;
        float brewDeadline = Time.realtimeSinceStartup + 25f;
        while (Time.realtimeSinceStartup < brewDeadline)
        {
            sawBrewTrip |= alchemist.OnAlchemyTrip;
            sawBrewProp |= alchemist.HasHandTradeProp;
            if (alchemist.Data.Potions >= Guild.AlchemistKeepPotions + 2) break;
            yield return null;
        }
        Assert.GreaterOrEqual(alchemist.Data.Potions, Guild.AlchemistKeepPotions + 2, "alchemist should brew a potion at the alchemy table");
        Assert.IsTrue(sawBrewTrip, "alchemist should walk to the alchemy table (OnAlchemyTrip)");
        Assert.IsTrue(sawBrewProp, "alchemist should display a 3D flask prop while brewing");

        // Wait for alchemist to return inside the hall (Idle) before starting peer hand trade.
        float returnDeadline = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < returnDeadline && alchemist.Current != State.Idle)
            yield return null;
        Assert.AreEqual(State.Idle, alchemist.Current, "alchemist should return to Idle in the hall after brewing");

        buyer.BossTalkFace = null;
        buyer.Data.Social = NeedsTuning.Full;
        buyer.Data.Hunger = NeedsTuning.Full;
        buyer.Data.Thirst = NeedsTuning.Full;
        buyer.Data.Potions = 0;
        buyer.Data.Bread = NeedsTuning.CarryBread;
        buyer.Data.Copper = 2000;
        alchemist.Data.Social = NeedsTuning.Full;
        alchemist.transform.position = GuildHall.ClampReceptionSpot(GuildHall.QueueCenter + new Vector3(-0.8f, 0f, -2f));
        buyer.transform.position = GuildHall.ClampReceptionSpot(GuildHall.QueueCenter + new Vector3(0.8f, 0f, -2f));

        bool sawHandTrade = false, sawFlaskProp = false;
        float tradeDeadline = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < tradeDeadline)
        {
            sawHandTrade |= buyer.InHandTrade || alchemist.InHandTrade;
            sawFlaskProp |= buyer.HasHandTradeProp || alchemist.HasHandTradeProp;
            if (buyer.Data.Potions >= Guild.CarryPotions && !buyer.InHandTrade && !alchemist.InHandTrade) break;
            yield return null;
        }
        Time.timeScale = 1f;

        Assert.IsTrue(sawHandTrade, "buyer and alchemist should engage in a physical face-to-face potion trade");
        Assert.IsTrue(sawFlaskProp, "a 3D corked flask prop should be visibly held in hand during potion sale");
        Assert.AreEqual(Guild.CarryPotions, buyer.Data.Potions, "buyer received both spare healing potions");
        Assert.IsTrue(Log.Any(l => l.Contains("compró") && l.Contains("poción menor")), string.Join("\n", Log));
    }
}
