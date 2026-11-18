using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class OutingArenaTests
{
    ArenaBootstrap Arena;
    ArenaPlayer Player;
    Keyboard Keys;
    Mouse Pointer;
    InputSettings savedSettings, testSettings;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Random.InitState(20261118);
        Outing.Current = null;
        Outing.PendingReturn = null;
        savedSettings = InputSystem.settings;
        testSettings = Object.Instantiate(savedSettings);
        testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testSettings;
        Keys = InputSystem.AddDevice<Keyboard>();
        Pointer = InputSystem.AddDevice<Mouse>();
        Keys.MakeCurrent();
        Pointer.MakeCurrent();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Outing.Current = null;
        Outing.PendingReturn = null;
        Time.timeScale = 1;
        if (Arena) Object.Destroy(Arena.gameObject);
        InputSystem.RemoveDevice(Keys);
        InputSystem.RemoveDevice(Pointer);
        InputSystem.settings = savedSettings;
        Object.Destroy(testSettings);
        yield return null;
    }

    IEnumerator BootWithOuting(Outing outing)
    {
        Outing.Current = outing;
        yield return SceneManager.LoadSceneAsync(ArenaBootstrap.SceneName);
        Arena = Object.FindAnyObjectByType<ArenaBootstrap>();
        if (!Arena)
        {
            typeof(ArenaBootstrap).GetMethod("Boot", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            Arena = Object.FindAnyObjectByType<ArenaBootstrap>();
        }
        yield return null; // Start
        yield return null;
        Player = Arena.Player;
        Arena.Fx.HitStopEnabled = false;
    }

    IEnumerator Press(Key k)
    {
        InputSystem.QueueStateEvent(Keys, new KeyboardState(k));
        yield return null;
        InputSystem.QueueStateEvent(Keys, new KeyboardState());
        yield return null;
    }

    IEnumerator WaitUntilUnscaled(System.Func<bool> condition, float seconds, string what)
    {
        float until = Time.unscaledTime + seconds;
        while (!condition())
        {
            if (Time.unscaledTime > until) Assert.Fail($"timed out waiting for: {what}");
            yield return null;
        }
    }

    static Outing SampleOuting()
    {
        var aldric = new Adventurer("Aldric", Rank.F) { Class = AdventurerClass.Warrior, Level = 5 };
        var kaede = new Adventurer("Kaede", Rank.F) { Class = AdventurerClass.Sorcerer, Level = 5 };
        var mission = new Mission("Limpiar mazmorra de rango F", Rank.F, true, 400);
        return new Outing(mission, new[] { aldric, kaede }, 42);
    }

    [UnityTest]
    public IEnumerator OutingRunsThreeWavesWithTwoCompanionsAndEndsWonAfterBossWave()
    {
        var outing = SampleOuting();
        yield return BootWithOuting(outing);

        Assert.AreSame(outing, Arena.ActiveOuting);
        Assert.AreEqual(3, Arena.OutingWaveCount);
        Assert.AreEqual(0, Arena.OutingWaveIndex);
        Assert.AreEqual(2, Arena.Party.Length);
        Assert.AreEqual("Aldric", Arena.Party[0].Name);
        Assert.AreEqual("Kaede", Arena.Party[1].Name);

        // Free-practice keys that start waves, duels or toggle the party are ignored during an outing.
        yield return Press(Key.F1);
        yield return Press(Key.V);
        yield return Press(Key.P);
        Assert.IsNull(Arena.Duelists);
        Assert.AreEqual(2, Arena.Party.Length);
        Assert.AreEqual(0, Arena.OutingWaveIndex);

        Player.GodMode = true;
        for (int w = 0; w < 3; w++)
        {
            int waveIndex = w;
            yield return WaitUntilUnscaled(() => Arena.OutingWaveIndex == waveIndex && Arena.Enemies.Exists(e => e && !e.Ally && e.Alive), 10, $"wave {w + 1} hostiles appear");
            if (w == 2) Assert.AreEqual(WaveKind.Boss, Arena.Wave);

            float waveTimeout = Time.unscaledTime + 15;
            while (Arena.Enemies.Exists(e => e && !e.Ally && e.Alive))
            {
                if (Time.unscaledTime > waveTimeout) Assert.Fail($"timed out clearing wave {w + 1}");
                foreach (var e in Arena.Enemies.ToArray())
                {
                    if (!e || e.Ally || !e.Alive || e.State is EnemyState.Spawning or EnemyState.Dodge) continue;
                    e.TakeBlow(new Blow(99999, DamageKind.Blunt, Element.None, 0, 2, false, 0), e.transform.position - e.Facing, false);
                }
                yield return null;
            }
            if (w < 2)
                yield return WaitUntilUnscaled(() => Arena.WaveCleared, 5, $"wave {w + 1} cleared");
        }

        yield return WaitUntilUnscaled(() => Arena.OutingWon, 5, "outing ends won after the boss wave");
        Assert.IsTrue(Arena.OutingWon);
        Assert.IsFalse(Arena.OutingLost);
        Assert.AreEqual(2, Arena.OutingWaveIndex);
        Assert.AreEqual(3, Arena.OutingWaveCount);
    }

    [UnityTest]
    public IEnumerator OutingEndsLostWhenPlayerDies()
    {
        yield return BootWithOuting(SampleOuting());

        var lethal = new EnemyAttack { Id = "test_lethal", Damage = 99999, Unblockable = true };
        Player.ReceiveAttack(null, lethal, lethal.Damage, false, Player.transform.position + Player.Forward);

        yield return WaitUntilUnscaled(() => Arena.OutingLost, 5, "outing ends lost when player dies");
        Assert.IsTrue(Arena.OutingLost);
        Assert.IsFalse(Arena.OutingWon);
        Assert.AreEqual(1, Arena.Deaths);
    }
}
