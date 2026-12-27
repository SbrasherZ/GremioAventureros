using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Loads the sample scene with both bootstraps, gives the test a keyboard and mouse of its own,
// and offers the Boss's moves through the real Input System.
// Unhandled errors/exceptions fail the test (LogAssert default; never set ignoreFailingMessages here).
public abstract class GuildSceneFixture
{
    protected GuildBootstrap Game;
    protected Territory Territory;
    protected CharacterController Boss;
    protected readonly List<string> Log = new List<string>();
    protected Keyboard Keys;
    protected Mouse Pointer;
    InputSettings savedSettings, testSettings;
    // One slow frame at timeScale 20 would otherwise jump 6.7 game seconds (the default 0.333 s cap), past any tolerance,
    // and then owe hundreds of physics steps: cap a frame at 1 game second at that speed.
    const float MaxTestFrameSeconds = 0.05f;
    float savedMaxDelta;

    [UnitySetUp]
    public IEnumerator LoadGuild()
    {
        // Seeds the guild's System.Random (GuildBootstrap.Seed, read when each boot creates the guild) and Unity's, for walks and
        // mission durations. Frame times still vary from run to run, so long runs drift, but no longer from the seeds.
        Random.InitState(20261117);
        GuildBootstrap.Seed = 20261117;
        GuildBootstrap.NpcsArriveVerified = true; // the walk to the vocation crystal has its own test (ClassCrystalFlowTests)
        GuildBootstrap.SkipTutorialForTest = true; // existing PlayMode tests boot or verify class without the advisor dialogue blocking them
        GuildBootstrap.FurnishedStartForTest = FurnishedStart; // a new hall is bare since 0.2.6: what needs a counter starts with one

        savedMaxDelta = Time.maximumDeltaTime;
        Time.maximumDeltaTime = MaxTestFrameSeconds;

        // In batch mode there is no focused Game view: let device input reach the player loop anyway.
        savedSettings = InputSystem.settings;
        testSettings = Object.Instantiate(savedSettings);
        testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testSettings;
        Keys = InputSystem.AddDevice<Keyboard>();
        Pointer = InputSystem.AddDevice<Mouse>();
        Keys.MakeCurrent();
        Pointer.MakeCurrent();

        ArenaBootstrap.ClearHandover(); // nothing an arena test left for the guild to collect
        Saves = new MemorySaveRepository(); // every test starts from a fresh guild and never touches the player's save
        GuildBootstrap.Repository = Saves;
        yield return BootScene();
    }

    protected virtual bool FurnishedStart => true;
    protected MemorySaveRepository Saves;

    // Also used to reboot mid-test, as reopening the game would.
    protected IEnumerator BootScene()
    {
        yield return SceneSwitch.LoadAfterDestroys("SampleScene");
        // The [RuntimeInitializeOnLoadMethod] boots run once per Play session, in the runner's first scene,
        // which this load destroys; call the same Boot methods again.
        Game = Boot<GuildBootstrap>();
        Territory = Boot<Territory>();
        yield return null; // Start
        yield return null; // first Territory.Check
        Log.Clear(); // NUnit reuses the fixture instance for every test in the class
        Game.Logged += line => { Log.Add(line); Debug.Log("[Guild] " + line); };
        Boss = GameObject.Find("Jefe").GetComponent<CharacterController>();
    }

    // The guild booted in the runner's first scene starts before any test code runs: keep it off the player's save too.
    // Only during a test run (the runner's object is there); a normal Play in the editor is untouched.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void KeepTheRunnerSceneOffTheRealSave()
    {
        if (GameObject.Find("Code-based tests runner")) GuildBootstrap.Repository = new MemorySaveRepository();
    }

    [UnityTearDown]
    public IEnumerator Restore()
    {
        Time.timeScale = 1;
        Time.maximumDeltaTime = savedMaxDelta;
        ArenaBootstrap.ClearHandover(); // this guild's Boss must not reach the next arena test
        GuildBootstrap.Seed = null;
        GuildBootstrap.NpcsArriveVerified = false;
        GuildBootstrap.SkipTutorialForTest = false;
        GuildBootstrap.FurnishedStartForTest = false;
        InputSystem.RemoveDevice(Keys);
        InputSystem.RemoveDevice(Pointer);
        InputSystem.settings = savedSettings;
        Object.Destroy(testSettings);
        yield return null;
    }

    static T Boot<T>() where T : MonoBehaviour
    {
        var existing = Object.FindAnyObjectByType<T>();
        if (existing) return existing;
        typeof(T).GetMethod("Boot", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        return Object.FindAnyObjectByType<T>();
    }

    protected static AdventurerNpc[] Npcs() => Object.FindObjectsByType<AdventurerNpc>();

    protected void PutBossAt(Vector3 position)
    {
        Boss.enabled = false; // a CharacterController overwrites a plain transform move
        Boss.transform.position = position;
        if (position == AtCounter) Boss.transform.rotation = Quaternion.identity;
        Boss.enabled = true;
    }

    // Both inside the counter's 3 m reach. AtCounter faces the counter from the front side so E enters counter mode.
    protected static Vector3 AtCounter => new Vector3(GuildHall.Counter.x, 1.1f, GuildHall.Counter.z - 1.1f);
    protected static Vector3 InFrontOfCounter => new Vector3(GuildHall.Counter.x, 1.1f, GuildHall.Counter.z - 1.5f);
    protected static Vector3 CounterCenter => GuildHall.Counter;

    protected void KeyDown(Key key) => InputSystem.QueueStateEvent(Keys, new KeyboardState(key));
    protected void KeyDown(params Key[] keys) => InputSystem.QueueStateEvent(Keys, new KeyboardState(keys));
    protected void KeysUp() => InputSystem.QueueStateEvent(Keys, new KeyboardState());

    // Pressed during the next frame's Update, released the frame after.
    protected IEnumerator Press(Key key)
    {
        KeyDown(key);
        yield return null;
        KeysUp();
        yield return null;
    }

    protected IEnumerator Click()
    {
        InputSystem.QueueStateEvent(Pointer, new MouseState().WithButton(MouseButton.Left));
        yield return null;
        InputSystem.QueueStateEvent(Pointer, new MouseState());
        yield return null;
    }

    // One notch of the mouse wheel per call: negative is towards the user (next in the build list).
    protected IEnumerator Scroll(float y)
    {
        InputSystem.QueueStateEvent(Pointer, new MouseState { scroll = new Vector2(0, y) });
        yield return null;
        yield return null;
    }

    // Every vertex of every part of a generated piece, to tell two variants apart.
    protected static string Fingerprint(GameObject piece) => string.Join("|", piece.GetComponentsInChildren<MeshFilter>()
        .Select(f => $"{f.sharedMesh.vertexCount}:{f.sharedMesh.vertices.Sum(v => (double)v.x * 1.3 + v.y * 2.1 + v.z * 3.7):F5}"));

    // Mouse movement in pixels; the game turns it into degrees (x0.1).
    protected IEnumerator Look(Vector2 delta)
    {
        InputSystem.QueueStateEvent(Pointer, new MouseState { delta = delta });
        yield return null;
        yield return null;
    }
}
