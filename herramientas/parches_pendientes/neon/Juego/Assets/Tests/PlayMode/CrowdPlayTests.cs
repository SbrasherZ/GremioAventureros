using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Stopwatch = System.Diagnostics.Stopwatch;

// WaitForEndOfFrame is not invoked in Unity batchmode; a LateUpdate running after CrowdSystem (-500)
// observes the same post-separation positions in both editor and batchmode.
[DefaultExecutionOrder(1000)]
public sealed class CrowdFrameProbe : MonoBehaviour
{
    public System.Action OnLateUpdate;
    void LateUpdate() => OnLateUpdate?.Invoke();
}

// Nobody stands inside anybody else: measured at the end of every frame of a running guild, with screenshots.
public class CrowdPlayTests : GuildSceneFixture
{
    const float MinGap = 0.48f;     // two bodies of 0.28 m radius, with a few centimetres of give
    const float LongOverlap = 2.5f; // seconds: walking through for a moment to get free (1.2 s) is not standing inside someone
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "crowd"));
    CrowdFrameProbe probe;

    CrowdFrameProbe Probe() => probe ? probe : probe = new GameObject("CrowdProbe").AddComponent<CrowdFrameProbe>();

    [TearDown]
    public void ClearProbe()
    {
        if (probe) Object.Destroy(probe.gameObject);
        probe = null;
    }

    IEnumerator AfterLateUpdate(System.Action action)
    {
        bool done = false;
        var p = Probe();
        p.OnLateUpdate = () =>
        {
            p.OnLateUpdate = null;
            action();
            done = true;
        };
        while (!done) yield return null;
    }

    sealed class Overlaps
    {
        public readonly Dictionary<(Object, Object), float> Since = new Dictionary<(Object, Object), float>();
        public int Frames, BadFrames;
        public float Longest, Closest = 10f;
        public string Culprit = "";

        public void Sample(Vector3 boss)
        {
            var all = Npcs().Where(n => n.Visible && !n.PlayerAvatar).ToList();
            var now = new Dictionary<(Object, Object), float>();
            for (int i = 0; i < all.Count; i++)
                for (int j = i; j < all.Count; j++)
                {
                    var a = all[i].transform.position;
                    var b = j == i ? boss : all[j].transform.position; // j == i stands for the Boss
                    float d = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
                    Closest = Mathf.Min(Closest, d);
                    if (d >= MinGap) continue;
                    var key = ((Object)all[i], (Object)all[j]);
                    float since = Since.TryGetValue(key, out var s) ? s : Time.time;
                    now[key] = since;
                    if (Time.time - since <= Longest) continue;
                    Longest = Time.time - since;
                    Culprit = $"{all[i].name} ({all[i].Current}) and {(j == i ? "the Boss" : $"{all[j].name} ({all[j].Current})")} at {a}";
                }
            Since.Clear();
            foreach (var p in now) Since[p.Key] = p.Value;
            Frames++;
            if (now.Count > 0) BadFrames++;
        }
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator AdventurersNeverStayInsideEachOtherOrTheBoss()
    {
        var seen = new Overlaps();
        PutBossAt(InFrontOfCounter);
        Time.timeScale = 5;
        yield return new WaitForSeconds(5f); // those summoned on top of each other have parted
        float end = Time.time + 400f, shot = Time.time + 40f;
        int shots = 0;
        var p = Probe();
        p.OnLateUpdate = () =>
        {
            seen.Sample(Boss.transform.position);
            if (shots < 3 && Time.time >= shot)
            {
                shots++;
                shot += 110f;
                Shoot($"gremio_{shots}");
            }
        };
        while (Time.time < end) yield return null;
        p.OnLateUpdate = null;
        Time.timeScale = 1;
        Debug.Log($"[QA] crowd: {seen.BadFrames} of {seen.Frames} frames with someone inside someone; longest {seen.Longest:0.0} s; closest {seen.Closest:0.00} m; {seen.Culprit}");
        Assert.Less(seen.Longest, LongOverlap, seen.Culprit);
        Assert.Less(seen.BadFrames, Mathf.Max(1, seen.Frames / 50), "frames with an overlap");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator TenSentToOnePointDoNotMerge()
    {
        var point = new Vector3(GuildHall.QueueCenter.x - 1f, 1f, GuildHall.QueueCenter.z - 1.5f);
        foreach (var npc in Npcs())
        {
            npc.HoldFor(30f);
            npc.transform.position = point;
        }
        PutBossAt(point + new Vector3(0f, 0.1f, -3f));
        yield return new WaitForSeconds(1.5f);
        var seen = new Overlaps();
        yield return AfterLateUpdate(() =>
        {
            Shoot("mismo_punto");
            seen.Sample(Boss.transform.position);
        });
        Assert.AreEqual(0, seen.BadFrames, $"closest {seen.Closest:0.00} m: {seen.Culprit}");
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator TheBossCannotWalkThroughAnAdventurer()
    {
        var npc = Npcs()[0];
        npc.HoldFor(60f);
        var at = new Vector3(GuildHall.QueueCenter.x, 1f, GuildHall.QueueCenter.z - 2f);
        npc.transform.position = at;
        PutBossAt(at + new Vector3(0f, 0.1f, -2f));
        Boss.transform.rotation = Quaternion.identity;
        yield return null;
        float closest = 10f;
        KeyDown(UnityEngine.InputSystem.Key.W);
        var p = Probe();
        p.OnLateUpdate = () =>
        {
            var a = npc.transform.position;
            var b = Boss.transform.position;
            closest = Mathf.Min(closest, Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)));
        };
        for (float until = Time.time + 2f; Time.time < until;) yield return null;
        p.OnLateUpdate = null;
        KeysUp();
        Debug.Log($"[QA] crowd: the Boss walking into {npc.name} got {closest:0.00} m close");
        Assert.GreaterOrEqual(closest, MinGap);
    }

    [UnityTest, Timeout(600000)]
    public IEnumerator AHundredWalkingKeepsFrameTimeLow()
    {
        Game.Guild.Day = 20;
        yield return null;
        yield return new WaitForSeconds(3f);
        int ordered = 0;
        foreach (var npc in Npcs()) if (ordered++ % 2 == 0) npc.GoToCounter();
        const int Frames = 400;
        var watch = Stopwatch.StartNew();
        double worst = 0, total = 0;
        for (int i = 0; i < Frames; i++)
        {
            double start = watch.Elapsed.TotalMilliseconds;
            yield return null;
            double ms = watch.Elapsed.TotalMilliseconds - start;
            total += ms;
            worst = System.Math.Max(worst, ms);
        }
        Debug.Log($"[QA] crowd: 100 walking, avg {total / Frames:0.0} ms, worst {worst:0.0} ms over {Frames} frames");
        // In the editor, unfocused: 67 ms before characters had floor space, 64 ms with it (2026-11-27). Catches a big regression.
        Assert.Less(total / Frames, 100.0, "average frame with 100 adventurers walking");
    }

    // From a corner of the hall, under the trusses, looking at the counter and its lines.
    void Shoot(string name)
    {
        var inner = GuildHall.InnerRect(GuildHall.CurrentPlan.Reception.Rect);
        var go = new GameObject("Foto");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 70f;
        cam.nearClipPlane = 0.05f;
        go.transform.position = new Vector3(inner.xMin + 0.4f, 3.6f, inner.yMin + 0.4f);
        go.transform.LookAt(new Vector3(Mathf.Lerp(inner.center.x, GuildHall.Counter.x, 0.5f), 0.6f, Mathf.Lerp(inner.center.y, GuildHall.QueueCenter.z, 0.4f)));
        var target = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = target;
        cam.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = target;
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        image.Apply();
        RenderTexture.active = previous;
        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        Directory.CreateDirectory(Folder);
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());
        Object.Destroy(image);
        Object.Destroy(go);
    }
}
