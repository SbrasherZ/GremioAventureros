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
        // A Boss with a first-person body: F7 also hid it, and without one that never shows.
        Game.Guild.PlayerLook = new CharacterLook { Name = "Prueba", Female = true, Values = new System.Collections.Generic.Dictionary<string, int> { { "chest", 35 }, { "height", 50 } } };
        typeof(GuildBootstrap).GetMethod("SpawnPlayerBody", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Game, null);
        PutBossAt(new Vector3(0f, 1.1f, -4f));
        yield return null;
        yield return null;
        var firstPerson = Object.FindAnyObjectByType<FirstPersonBody>();
        Assert.IsTrue(firstPerson && firstPerson.Active, "the Boss has no body to toggle");
        bool body = FirstPersonBody.BodyOn;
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

    // The office draws L, M, I and O on four buttons of its guild page: each letter does what its button does.
    [UnityTest, Timeout(60000)]
    public IEnumerator TheLettersOfTheOfficeButtonsWork()
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        var tab = typeof(GuildBootstrap).GetField("bossTab", Hidden);
        var open = typeof(GuildBootstrap).GetMethod("OpenBossMenu", Hidden, null, System.Type.EmptyTypes, null);
        PutBossAt(new Vector3(0f, 1.1f, -4f));
        yield return null;
        foreach (var (key, shown) in new[] { (Key.L, "showReports"), (Key.M, "showWall"), (Key.I, "showTown"), (Key.O, "showOuting") })
        {
            tab.SetValue(Game, System.Enum.Parse(tab.FieldType, "Guild"));
            open.Invoke(Game, null);
            yield return null;
            yield return Press(key);
            Assert.IsFalse(Game.BossMenuShown, $"{key} left the office open");
            Assert.IsTrue(Flag(shown), $"{key} did not open {shown}");
        }
        yield return Press(Key.Escape);
    }

    // The plaque frees the mouse for its two buttons, and closing it gives the mouse back to the camera.
    [UnityTest, Timeout(60000)]
    public IEnumerator ThePlaqueGivesTheMouseBack()
    {
        PutBossAt(new Vector3(0f, 1.1f, -4f));
        yield return null;
        yield return Press(Key.F8);
        Assert.IsTrue(Flag("showAdventurerCard"));
        Assert.IsTrue(Flag("sheetCursorFreed"));
        yield return Press(Key.F8);
        yield return null;
        Assert.IsFalse(Flag("sheetCursorFreed"));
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

    // Panels live in their own classes, not as more state inside the hall.
    [Test]
    public void EveryPanelIsItsOwnClassOutsideTheHall()
    {
        var panels = (System.Collections.IDictionary)typeof(GuildBootstrap).GetProperty("Panels", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Game);
        var types = new System.Collections.Generic.HashSet<System.Type>();
        foreach (Panel p in System.Enum.GetValues(typeof(Panel)))
        {
            if (p == Panel.None) continue;
            Assert.IsInstanceOf<GuildPanel>(panels[p], p.ToString());
            Assert.IsNull(panels[p].GetType().DeclaringType, $"{p} is nested in another class");
            Assert.IsTrue(types.Add(panels[p].GetType()), $"{p} shares its class");
        }
    }

    // What the board row announces against the outing the hall really builds from that contract.
    [Test]
    public void TheBoardAnnouncesTheModifiersOfTheOutingItStarts()
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
        var party = new[] { new Adventurer("Ana") };
        var rng = new System.Random(4);
        int withModifiers = 0;
        for (int i = 0; i < 200; i++)
        {
            var m = Game.Guild.Dungeon((Rank)(i % 5), Mission.MinDifficulty + rng.NextDouble() * 0.5, "Mazmorra " + i % 3);
            m.PostedDay = 1 + i % 9;
            var announced = (System.Collections.Generic.List<DungeonModifier>)typeof(GuildBootstrap).GetMethod("AnnouncedModifiers", Any).Invoke(null, new object[] { m });
            var outing = (Outing)typeof(GuildBootstrap).GetMethod("BuildGuildOuting", Any).Invoke(Game, new object[] { m, party });
            CollectionAssert.AreEqual(DungeonDirector.Plan(m, PartyProfile.Of(party), outing.Seed).Modifiers, announced, $"contract {i}");
            if (announced.Count > 0) withModifiers++;
        }
        Assert.Greater(withModifiers, 20, "nothing was compared");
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
