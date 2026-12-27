using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The hall with and without its look (HallLook) at the three graphics levels, by day and by night, and what each frame costs.
// Pictures go to docs/galeria/estilo/salon_*.jpg; the times to the log as "[QA] salon".
public partial class DemoShotGalleryTests
{
    const int SettleFrames = 4, TimedFrames = 25;

    [UnityTest, Explicit, Timeout(900000)]
    public IEnumerator CaptureTheHallLook()
    {
        var ints = PresetIntKeys.Select(k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k) : (int?)null).ToArray();
        var floats = PresetFloatKeys.Select(k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetFloat(k) : (float?)null).ToArray();
        try
        {
            yield return StageTheCounter();
            PutBossAt(new Vector3(GuildHall.BossCounterSpotX - CounterSideStep, 1.1f, GuildHall.Counter.z + CounterBackStep));
            var eye = EyeCamera();
            yield return new WaitForSeconds(0.5f);
            var from = eye.transform.position;
            float fov = eye.fieldOfView;
            void Queue() => PlaceCamera(from, new Vector3(GuildHall.BossCounterSpotX + 0.6f, from.y - 0.35f, GuildHall.WaitingSpot(2).z), fov);
            Queue();
            foreach (var r in Boss.GetComponentsInChildren<Renderer>()) r.enabled = false; // the camera stands in his head
            yield return new WaitForSeconds(6f); // the motes spread
            foreach (var level in new[] { GraphicsLevel.Low, GraphicsLevel.Medium, GraphicsLevel.High })
            {
                GameSettings.PlayerGraphicsForTest = true; // stays on: the lamps' shadows follow the level only then
                GameSettings.ApplyPreset(level);
                GraphicsApplier.SetGuildCamera(shotCam);
                target.Release();
                target.antiAliasing = GameSettings.MsaaSamples;
                target.Create();
                yield return new WaitForSeconds(1f);
                Time.timeScale = 0f;
                for (int i = 0; i < 10; i++) yield return null;
                Queue();
                Save($"salon_{level}_ahora", StyleFolder);
                var key = Object.FindAnyObjectByType<HallLook>().GetComponentsInChildren<Light>().First(l => l.type == LightType.Spot);
                var shadows = key.shadows;
                List<double> with = new List<double>(), without = new List<double>(), unshadowed = new List<double>();
                for (int round = 0; round < 5; round++) // in turns, so whatever else the PC does weighs on all three
                {
                    TimeFrames(with);
                    key.shadows = LightShadows.None;
                    TimeFrames(unshadowed);
                    key.shadows = shadows;
                    var undo = PlainHall();
                    TimeFrames(without);
                    if (round == 4) Save($"salon_{level}_antes", StyleFolder);
                    undo();
                    yield return null;
                }
                double Middle(List<double> t) { t.Sort(); return t[t.Count / 2]; }
                Debug.Log($"[QA] salon {level}: {Middle(without):F2} ms before, {Middle(with):F2} ms now, {Middle(unshadowed):F2} ms now without the key's shadows; median of {with.Count}, {Width}x{Height}, {SystemInfo.graphicsDeviceName}");
                if (level == GraphicsLevel.High)
                {
                    PlaceCamera(new Vector3(-7f, 1.7f, -2.5f), new Vector3(2f, 1f, 9f), 65f);
                    for (int i = 0; i < 3; i++) yield return null;
                    Save("salon_desde_la_puerta", StyleFolder);
                    PlaceCamera(new Vector3(-14f, 3f, -20f), new Vector3(0f, 2.5f, 0f), 60f);
                    for (int i = 0; i < 3; i++) yield return null;
                    Save("salon_afuera", StyleFolder);
                }
                Time.timeScale = 1f;
            }
            Game.Guild.DayTime = Guild.TimeAt(22);
            Queue();
            yield return new WaitForSeconds(1.5f);
            Save("salon_noche", StyleFolder);
            PlaceCamera(new Vector3(-14f, 3f, -20f), new Vector3(0f, 2.5f, 0f), 60f);
            yield return null;
            Save("salon_noche_afuera", StyleFolder);
        }
        finally
        {
            Time.timeScale = 1f;
            GameSettings.PlayerGraphicsForTest = false;
            for (int i = 0; i < ints.Length; i++)
                if (ints[i].HasValue) PlayerPrefs.SetInt(PresetIntKeys[i], ints[i].Value); else PlayerPrefs.DeleteKey(PresetIntKeys[i]);
            for (int i = 0; i < floats.Length; i++)
                if (floats[i].HasValue) PlayerPrefs.SetFloat(PresetFloatKeys[i], floats[i].Value); else PlayerPrefs.DeleteKey(PresetFloatKeys[i]);
            PlayerPrefs.Save();
        }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // The player in a chair at a table and in the Boss's, by the game's own way of sitting: the back behind, the table in front.
    [UnityTest, Explicit, Timeout(300000)]
    public IEnumerator CaptureTheSeats()
    {
        const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Instance;
        yield return null; // the fixture's own furnished guild
        problems.Clear();
        GameSettings.FigureDetailForTest = true;
        WithPlayerGraphics(GraphicsApplier.ApplyAll);
        Game.Guild.PlayerLook = new CharacterLook { Name = "Kriss", Values = new Dictionary<string, int>() };
        typeof(GuildBootstrap).GetMethod("SpawnPlayerBody", Any).Invoke(Game, null);
        var begin = typeof(GuildBootstrap).GetMethod("BeginSeat", Any);
        var phase = typeof(GuildBootstrap).GetField("seatPhase", Any);
        var table = Furniture.Create(FurnitureType.TableSet, 0, FurnitureStyle.FromSeed(7)); // seed 0: chairs, not benches
        table.transform.position = new Vector3(0f, 0f, 3f);
        HallLook.Paint(table);
        var chair = table.GetComponentInChildren<Seat>();
        foreach (var (name, seat) in new[] { ("sillas_mesa", chair), ("sillas_jefe", GuildHall.BossSeat) })
        {
            var p = seat.transform;
            var side = p.position + p.right * 1.2f;
            PutBossAt(new Vector3(side.x, 1.1f, side.z));
            yield return null;
            begin.Invoke(Game, new object[] { seat });
            float until = Time.time + 12f;
            while (phase.GetValue(Game).ToString() != "Seated" && Time.time < until) yield return null;
            Assert.AreEqual("Seated", phase.GetValue(Game).ToString(), name);
            yield return new WaitForSeconds(1f);
            PlaceCamera(p.position - p.right * 2.4f + p.forward * 0.5f + Vector3.up * 0.6f, p.position + p.forward * 0.35f, 60f);
            for (int i = 0; i < 3; i++) yield return null;
            Save(name, StyleFolder);
            typeof(GuildBootstrap).GetMethod("EndSeat", Any).Invoke(Game, null);
        }
        PlaceCamera(new Vector3(-7f, 1.7f, -2.5f), new Vector3(2f, 1f, 9f), 60f);
        for (int i = 0; i < 3; i++) yield return null;
        Save("salon_desde_la_puerta", StyleFolder);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // Milliseconds of each frame of the shot, processor and graphics card together: the read back waits for the card.
    void TimeFrames(List<double> times)
    {
        var pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        for (int i = 0; i < SettleFrames + TimedFrames; i++)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            shotCam.Render();
            RenderTexture.active = target;
            pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            if (i >= SettleFrames) times.Add(clock.Elapsed.TotalMilliseconds);
        }
        RenderTexture.active = null;
        Object.Destroy(pixel);
    }

    // The hall as it was: its first materials and no lamps of its own. Returns how to put the look back.
    static System.Action PlainHall()
    {
        var painted = (Dictionary<Material, Material>)typeof(HallLook).GetField("Painted", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        var first = painted.Where(p => p.Key && p.Value).ToDictionary(p => p.Value, p => p.Key);
        var changed = new List<(Renderer r, Material[] mats)>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>())
        {
            var mats = r.sharedMaterials;
            if (!mats.Any(m => m && first.ContainsKey(m))) continue;
            changed.Add((r, mats));
            r.sharedMaterials = mats.Select(m => m && first.TryGetValue(m, out var f) ? f : m).ToArray();
        }
        var lamps = Object.FindAnyObjectByType<HallLook>().GetComponentsInChildren<Light>().Where(l => l.name.EndsWith("del salón") || l.name == "Luz de habitación").ToList();
        lamps.ForEach(l => l.enabled = false);
        return () =>
        {
            foreach (var (r, mats) in changed) if (r) r.sharedMaterials = mats;
            lamps.ForEach(l => l.enabled = true);
        };
    }
}
