using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;

// Stand-ins for the few engine and Game members that the rule tests and the text files touch, so they compile without
// Unity. Keep it this small: a test that needs the engine itself goes under UNITY_5_3_OR_NEWER or in NeedsUnity.
namespace UnityEngine
{
    static class Application
    {
        public static readonly string dataPath = AssetsBeside();

        static string AssetsBeside([CallerFilePath] string thisFile = null) =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile), "..", "..", "Juego", "Assets"));
    }

    class TextAsset
    {
        public string name, text;
    }

    static class Resources
    {
        public static T[] LoadAll<T>(string folder) where T : TextAsset, new() =>
            Directory.GetFiles(Path.Combine(Application.dataPath, "Resources", folder), "*.json").OrderBy(f => f, StringComparer.Ordinal)
                .Select(f => new T { name = Path.GetFileNameWithoutExtension(f), text = File.ReadAllText(f) }).ToArray();
    }

    static class Debug
    {
        public static void Log(object message) => NUnit.Framework.TestContext.Progress.WriteLine(message);
    }

    static class Time
    {
        public static float unscaledTime => 0f;
        public static float realtimeSinceStartup => 0f;
    }

    static class Mathf
    {
        public const float PI = MathF.PI;
        public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
        public static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
        public static float Sin(float value) => MathF.Sin(value);
    }

    // Public because GearText returns it.
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1f, 1f, 1f);
        public static Color Lerp(Color x, Color y, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
        }
    }
}

public enum GameLanguage { Spanish, English }

static class GameSettings
{
    public static GameLanguage? LanguageOverrideForTest;
    public static bool IsEnglish => LanguageOverrideForTest == GameLanguage.English;
}

public static class AdventurerNpc
{
    public enum State { Idle, ToCounter, Waiting, ToDoor, OnMission, Returning, ToHome, Home, Escorting, Chatting, Strolling, AskingPlot, Gathering, ToBoard }
}

static class WeaponModel
{
    public static readonly UnityEngine.Color[] RarityColor = new UnityEngine.Color[6];
}

static class ArenaBootstrap
{
    public static AdventurersGuild.Core.ErrandLibrary GetErrandLibrary() => null;
}

// Garment names live next to their models in Game; a test that asks for one has to run in Unity.
static class GarmentStyles
{
    public static string Name(AdventurersGuild.Core.GearSlot slot, int style) => throw new NotSupportedException();
    public static string PatternName(AdventurersGuild.Core.GearSlot slot, int style) => throw new NotSupportedException();
}

static class StockingGear
{
    public static string Name(int style) => throw new NotSupportedException();
}

static class GloveGear
{
    public static string Name(int style) => throw new NotSupportedException();
}

// Unity runs the tests from the Juego folder, and some of them open files relative to it.
[NUnit.Framework.SetUpFixture]
public class RunFromTheProjectFolder
{
    [NUnit.Framework.OneTimeSetUp]
    public void GoToJuego() => Directory.SetCurrentDirectory(Path.GetDirectoryName(UnityEngine.Application.dataPath));
}
