using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Verifies start menu world hiding, full simulation freeze while main menu or character creator is open,
// and that confirming the creator always starts a fresh day-1 morning guild.
public class MainMenuCreatorFlowTests : GuildSceneFixture
{
    const float FreezeWaitRealtimeSeconds = 0.5f;
    const int FreezeCheckFrames = 5;
    const float AdvanceTimeScale = 20f;
    const float AdvanceGameSeconds = 4f;
    const double FreshDayTimeTolerance = 0.5;
    const double FreshHourTolerance = 0.1;

    [UnityTest, Timeout(60000)]
    public IEnumerator CreatorFreezesSimulationClockNpcsAndChat()
    {
        var chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;

        Game.OpenCreator(fromPause: false);
        Assert.IsTrue(Game.CreatorOpen, "character creator must be open");
        Assert.IsTrue(GuildBootstrap.Paused, "simulation must be paused while creator is open");
        Assert.AreEqual(0f, Time.timeScale, "timeScale must be 0 while creator is open");

        var guild = Game.Guild;
        int startDay = guild.Day;
        double startDayTime = guild.DayTime;
        int startAdventurerCount = guild.Adventurers.Count;
        var startPositions = new Dictionary<AdventurerNpc, Vector3>();
        var startStates = new Dictionary<AdventurerNpc, AdventurerNpc.State>();
        foreach (var npc in Npcs())
        {
            startPositions[npc] = npc.transform.position;
            startStates[npc] = npc.Current;
        }
        Assert.Greater(startPositions.Count, 0, "expected spawned NPCs in the scene");

        // Feed a chat command while frozen to verify UpdateChat does not run behind the creator.
        chat.Send("Pepe", "!invocar guerrero");

        yield return new WaitForSecondsRealtime(FreezeWaitRealtimeSeconds);
        for (int i = 0; i < FreezeCheckFrames; i++)
            yield return null;

        Assert.AreEqual(0f, Time.timeScale, "timeScale must remain 0 while creator is open");
        Assert.AreEqual(startDay, guild.Day, "guild.Day must not advance while creator is open");
        Assert.AreEqual(startDayTime, guild.DayTime, "guild.DayTime must not advance while creator is open");
        Assert.AreEqual(startAdventurerCount, guild.Adventurers.Count, "no viewer may be summoned while creator is open");
        foreach (var pair in startPositions)
        {
            Assert.IsTrue(pair.Key, "NPC must still exist while creator is open");
            Assert.AreEqual(pair.Value, pair.Key.transform.position, $"NPC {pair.Key.name} moved while creator was open");
            Assert.AreEqual(startStates[pair.Key], pair.Key.Current, $"NPC {pair.Key.name} changed state while creator was open");
        }
    }

    // Closing the window halfway through the first character used to leave a guild nobody founded in the slot.
    [UnityTest, Timeout(60000)]
    public IEnumerator ClosingTheGameInTheFirstCreatorSavesNothing()
    {
        Saves.Json = null;
        Game.OpenCreator(fromPause: false);
        yield return null;
        Game.Save(); // what quitting calls
        Assert.IsNull(Saves.Json, "a guild nobody founded was saved");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator ConfirmCreateCharacterAlwaysStartsFreshDayOneMorningGuild()
    {
        // Age the boot guild and add a recognizable pre-creation log entry.
        Time.timeScale = AdvanceTimeScale;
        yield return new WaitForSeconds(AdvanceGameSeconds);
        Time.timeScale = 1f;
        Assert.Greater(Game.Guild.DayTime, 0.5, "boot guild should have advanced before opening the creator");

        Mission preMission = Game.Guild.Board.FirstOrDefault(m => m != null && !m.IsAscension);
        if (preMission != null)
            Assert.IsTrue(Game.TearContractFromBoard(preMission), "pre-creation contract tear should log a sentinel line");

        Game.OpenCreator(fromPause: false);
        Log.Clear();
        Game.ConfirmCreateCharacterForTest("Aria");
        yield return null;

        Assert.IsFalse(Game.CreatorOpen, "creator must close after confirming");
        Assert.IsFalse(Game.MainMenuOpen, "main menu must be closed after confirming");
        Assert.IsFalse(GuildBootstrap.Paused, "game must unpause after confirming");
        Assert.Greater(Time.timeScale, 0f, "timeScale must be restored after confirming");
        Assert.AreEqual("Aria", Game.Guild.PlayerLook?.Name, "created look must be applied to the fresh guild");
        Assert.AreEqual(1, Game.Guild.Day, "fresh guild must start on day 1");
        Assert.AreEqual(0.0, Game.Guild.DayTime, FreshDayTimeTolerance, "fresh guild must start at the beginning of the day");
        Assert.AreEqual(Guild.DawnHour, Game.Guild.Hour, FreshHourTolerance, "fresh guild hour must start at DawnHour");
        Assert.IsTrue(Log.Contains("Partida nueva"), "fresh guild must log Partida nueva on creation");
        Assert.IsFalse(Game.LogLinesForTest.Any(l => l.Contains("El Jefe rompe el contrato")),
            "no log lines from before creation may survive into the fresh guild");
    }

    [UnityTest, Timeout(60000)]
    public IEnumerator MainMenuHidesGuildCameraAndRestoresOnResume()
    {
        var camObj = GameObject.Find("Camara");
        Assert.IsNotNull(camObj, "guild camera object must exist");
        var guildCam = camObj.GetComponent<Camera>();
        Assert.IsNotNull(guildCam, "guild camera component must exist");

        Game.OpenMainMenuForTest();
        Assert.IsTrue(Game.MainMenuOpen, "main menu must be open");
        Assert.AreEqual(0, guildCam.cullingMask, "guild camera must hide world layers while main menu is open");
        Assert.AreEqual(CameraClearFlags.SolidColor, guildCam.clearFlags, "guild camera must clear to solid color while main menu is open");

        Game.OpenCreator(fromPause: false);
        Game.ConfirmCreateCharacterForTest("Aria");
        yield return null;

        Assert.IsFalse(Game.MainMenuOpen, "main menu must be closed");
        Assert.AreNotEqual(0, guildCam.cullingMask, "guild camera cullingMask must be restored when leaving the main menu");
    }
}
