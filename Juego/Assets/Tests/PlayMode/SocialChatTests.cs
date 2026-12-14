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
            n.Data.Wheat = NeedsTuning.WheatPerBread;
        }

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
}
