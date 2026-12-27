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
    public IEnumerator AFailedTemperIsSavedSoAReloadDoesNotUndoIt()
    {
        yield return null;
        var guild = Game.Guild;
        var sword = WeaponGenerator.Generate(WeaponFamily.Sword, 8);
        var item = GearItem.OfWeapon(sword);
        Assert.IsTrue(guild.PlayerGear.TryAddToBackpack(item));
        Assert.IsTrue(guild.PlayerGear.Equip(System.Array.IndexOf(guild.PlayerGear.Backpack, item)));
        Assert.AreSame(sword, guild.PlayerGear.MainHand.Weapon);
        var forge = new ForgePanel(Game);
        EnchantResult result;
        int tries = 0, before;
        do // +4 to +5 fails more than half of the time
        {
            WeaponHistoryRules.Ensure(sword).TemperLevel = 4;
            before = guild.PlayerCopper = 100000;
            Game.Save();
            result = forge.Temper(sword);
        } while (result != EnchantResult.FailedSafe && ++tries < 100);
        Assert.AreEqual(EnchantResult.FailedSafe, result);

        var loaded = SaveFormat.Restore(SaveFormat.Read(Saves.Json));
        Assert.AreEqual(before - EnchantRules.TemperCost(4), loaded.PlayerCopper, "the coins came back");
        Assert.AreEqual(3, loaded.PlayerGear.MainHand.Weapon.History.TemperLevel, "the level came back");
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
