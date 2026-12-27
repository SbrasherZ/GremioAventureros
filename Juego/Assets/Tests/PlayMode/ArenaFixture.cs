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

// Loads the combat arena's scene and boots it, gives the test its own keyboard and mouse, and drives the player through the real
// Input System. The arena starts a wave on boot; the fixture clears the floor so each test spawns what it needs.
// Hit-stop is off (it changes the time scale) unless a test turns it on. Unhandled errors fail the test (LogAssert default).
public abstract class ArenaFixture
{
    protected ArenaBootstrap Arena;
    protected ArenaPlayer Player;
    protected Keyboard Keys;
    protected Mouse Pointer;
    InputSettings savedSettings, testSettings;
    readonly HashSet<Key> held = new HashSet<Key>();
    bool left, right;

    [UnitySetUp]
    public IEnumerator LoadArena()
    {
        Random.InitState(20261117);
        savedSettings = InputSystem.settings;
        testSettings = Object.Instantiate(savedSettings);
        testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testSettings;
        Keys = InputSystem.AddDevice<Keyboard>();
        Pointer = InputSystem.AddDevice<Mouse>();
        Keys.MakeCurrent();
        Pointer.MakeCurrent();
        held.Clear();
        left = right = false;

        yield return SceneSwitch.LoadAfterDestroys(ArenaBootstrap.SceneName);
        Arena = Object.FindAnyObjectByType<ArenaBootstrap>();
        if (!Arena)
        {
            // [RuntimeInitializeOnLoadMethod] ran in the runner's first scene, not here: boot it as SceneSwitch would.
            typeof(ArenaBootstrap).GetMethod("Boot", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            Arena = Object.FindAnyObjectByType<ArenaBootstrap>();
        }
        yield return null; // Start
        yield return null;
        Player = Arena.Player;
        Player.Sheath.DrawNow(); // these fixtures test the fight with the weapon in hand; the sheath has its own (SheathGalleryTests)
        Arena.Fx.HitStopEnabled = false;
        Arena.Clear();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator Restore()
    {
        Time.timeScale = 1;
        InputSystem.RemoveDevice(Keys);
        InputSystem.RemoveDevice(Pointer);
        InputSystem.settings = savedSettings;
        Object.Destroy(testSettings);
        yield return null;
    }

    // ---------- Input ----------

    void SendMouse()
    {
        var state = new MouseState();
        if (left) state = state.WithButton(MouseButton.Left);
        if (right) state = state.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(Pointer, state);
    }

    protected void LeftButton(bool down) { left = down; SendMouse(); }
    protected void RightButton(bool down) { right = down; SendMouse(); }

    protected void KeyDown(Key k) { held.Add(k); InputSystem.QueueStateEvent(Keys, new KeyboardState(new List<Key>(held).ToArray())); }
    protected void KeyUp(Key k) { held.Remove(k); InputSystem.QueueStateEvent(Keys, new KeyboardState(new List<Key>(held).ToArray())); }

    // Pressed during the next frame, released the frame after.
    protected IEnumerator Click()
    {
        LeftButton(true);
        yield return null;
        LeftButton(false);
        yield return null;
    }

    protected IEnumerator Press(Key k)
    {
        KeyDown(k);
        yield return null;
        KeyUp(k);
        yield return null;
    }

    // Holds the left button for this many seconds of game time, then lets go.
    protected IEnumerator Hold(float seconds)
    {
        LeftButton(true);
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
        LeftButton(false);
        yield return null;
    }

    protected IEnumerator WaitUntil(System.Func<bool> condition, float seconds, string what)
    {
        float until = Time.time + seconds;
        while (!condition())
        {
            if (Time.time > until) Assert.Fail($"timed out waiting for: {what}");
            yield return null;
        }
    }

    protected IEnumerator Wait(float seconds)
    {
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
    }

    // ---------- The floor ----------

    // An enemy right in front of the player, at distance metres, already standing (not rising), facing the player.
    // Turn the view to where an enemy's heavy comes from (CombatRules.GuardSide), as a player reading its wind-up would: up for
    // an overhead, right for a blow from its left (it arrives on the player's right), left for one from its right.
    protected void FaceHeavy(ArenaEnemy e, HeavyArc side)
    {
        const float Turn = 30, Up = 0.8f; // degrees; metres up per metre away
        var eye = Player.View.transform.position;
        var d = e.Center - eye;
        var flat = new Vector3(d.x, 0, d.z).magnitude;
        Player.LookAt(side switch
        {
            HeavyArc.Overhead => e.Center + Vector3.up * flat * Up,
            HeavyArc.Left => eye + Quaternion.AngleAxis(Turn, Vector3.up) * d,
            HeavyArc.Right => eye + Quaternion.AngleAxis(-Turn, Vector3.up) * d,
            _ => e.Center,
        });
    }

    protected ArenaEnemy SpawnInFront(EnemySpec spec, float distance, bool passive = true)
    {
        var at = Player.transform.position + Player.Forward * distance;
        at.y = 0;
        var e = Arena.Spawn(spec, at);
        e.Passive = passive;
        return e;
    }

    protected IEnumerator Ready(ArenaEnemy e)
    {
        yield return WaitUntil(() => e.State != EnemyState.Spawning, 2, "the enemy finished spawning");
        Player.LookAt(e.Center);
    }

    protected static EnemySpec Goblin(GoblinWeapon w, EnemyTrait t = EnemyTrait.None, Element el = Element.None) =>
        new EnemySpec { Species = Species.Goblin, Weapon = w, Trait = t, Element = el, Seed = 11 };
}
