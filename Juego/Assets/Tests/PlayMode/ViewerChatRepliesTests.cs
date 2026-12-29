using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// What a viewer reads when something is not possible yet, and what the game's pause does to their commands.
public class ViewerChatRepliesTests : GuildSceneFixture
{
    SimulatedChat chat;
    string LastReplyTo(string name) => chat.Replies.LastOrDefault(r => r.StartsWith($"@{name} ")) ?? "";

    [TearDown]
    public void Resume() => Time.timeScale = 1f;

    IEnumerator Viewer(string name)
    {
        chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        chat.Send(name, "!invocar guerrero");
        yield return new WaitForSecondsRealtime(0.5f);
        Assert.IsTrue(Npcs().Any(n => n.Data.ViewerId == name.ToLowerInvariant()), "the viewer was not summoned");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator AContractAskedBeforeTheCrystalIsAnsweredInsteadOfLost()
    {
        yield return Viewer("Ana");
        var ana = Npcs().First(n => n.Data.ViewerId == "ana");
        ana.Data.ClassPending = true;
        yield return new WaitForSecondsRealtime(3.5f);
        chat.Send("Ana", "!mision");
        yield return new WaitForSecondsRealtime(0.5f);
        StringAssert.Contains("Cristal", LastReplyTo("Ana"));
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator ViewersAreStillAnsweredWhileTheGameIsPaused()
    {
        yield return Viewer("Ana");
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(3.5f);
        int before = chat.Replies.Count;
        chat.Send("Ana", "!bolsa");
        yield return new WaitForSecondsRealtime(3.5f);
        chat.Send("Ana", "!bolsa");
        yield return new WaitForSecondsRealtime(0.5f);
        Assert.AreEqual(before + 2, chat.Replies.Count, "one answer to each command");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator AViewerWhoRenamesTheirAccountIsAnsweredByTheNewName()
    {
        yield return Viewer("Ana");
        yield return new WaitForSecondsRealtime(3.5f);
        chat.Send("ANA", "!bolsa"); // the simulated chat takes the id from the name, in lower case: the same viewer, written another way
        yield return new WaitForSecondsRealtime(0.5f);
        Assert.AreEqual("ANA", Npcs().First(n => n.Data.ViewerId == "ana").Data.ChatName);
        StringAssert.StartsWith("@ANA ", chat.Replies.Last());
    }
}
