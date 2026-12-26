using System.Collections;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Panel = GuildBootstrap.Panel;

// The F-key panels: one at a time, the player stands still under them, Esc closes them instead of opening the pause, and no key
// does two things.
public class PanelsTests : GuildSceneFixture
{
    static readonly (Key key, Panel panel)[] PanelKeys =
    {
        (Key.F1, Panel.Help), (Key.F3, Panel.Licenses), (Key.F5, Panel.Trades), (Key.F7, Panel.Auction),
        (Key.F9, Panel.Forge), (Key.F10, Panel.Titles), (Key.F11, Panel.World),
    };

    bool Flag(string name) => (bool)typeof(GuildBootstrap).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Game);

    [UnityTest, Timeout(120000)]
    public IEnumerator EachKeyOpensOnlyItsPanelAndEscClosesItWithoutPausing()
    {
        bool body = FirstPersonBody.BodyOn;
        PutBossAt(new Vector3(0f, 1.1f, -4f));
        yield return null;
        foreach (var (key, panel) in PanelKeys)
        {
            yield return Press(key);
            Assert.AreEqual(panel, Game.OpenedPanel, $"{key}");
            Assert.IsFalse(Flag("showLog"), $"{key} also opened the log");
            Assert.AreEqual(body, FirstPersonBody.BodyOn, $"{key} also toggled the body");

            var at = Boss.transform.position;
            var facing = Boss.transform.rotation;
            KeyDown(Key.W);
            InputSystem.QueueStateEvent(Pointer, new MouseState { delta = new Vector2(300, 0) });
            for (int i = 0; i < 10; i++) yield return null;
            KeysUp();
            yield return null;
            Assert.Less(Vector2.Distance(new Vector2(at.x, at.z), new Vector2(Boss.transform.position.x, Boss.transform.position.z)), 0.01f, $"walked under {panel}");
            Assert.Less(Quaternion.Angle(facing, Boss.transform.rotation), 0.1f, $"turned under {panel}");

            yield return Press(Key.Escape);
            Assert.AreEqual(Panel.None, Game.OpenedPanel, $"Esc on {panel}");
            Assert.IsFalse(Flag("showPause"), $"Esc on {panel} also opened the pause");
        }
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator PanelsSwitchCloseByTheirKeyAndNeverCoverAnotherMenu()
    {
        yield return Press(Key.F5);
        yield return Press(Key.F9);
        Assert.AreEqual(Panel.Forge, Game.OpenedPanel, "another panel's key switches to it");
        yield return Press(Key.F9);
        Assert.AreEqual(Panel.None, Game.OpenedPanel);

        yield return Press(Key.Escape);
        Assert.IsTrue(Flag("showPause"));
        yield return Press(Key.F3);
        Assert.AreEqual(Panel.None, Game.OpenedPanel, "opened over the pause");
        yield return Press(Key.Escape);

        yield return Press(Key.G);
        Assert.IsTrue(Flag("showLog"));
        yield return Press(Key.F7);
        Assert.AreEqual(Panel.None, Game.OpenedPanel, "opened over the log");
        yield return Press(Key.G);
        Assert.IsFalse(Flag("showLog"));
    }
}
