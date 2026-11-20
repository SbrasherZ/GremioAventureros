using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Stopwatch = System.Diagnostics.Stopwatch;

public class PopulationTests : GuildSceneFixture
{
    [UnityTest, Timeout(300000)]
    public IEnumerator PopulationGrowsTo100AndLogsFrameTimeOver300Frames()
    {
        Game.Guild.Day = 20;
        Assert.AreEqual(Guild.MaxPopulation, Game.Guild.Capacity);
        yield return null; // AdvanceDay triggers SummonUpToCapacity
        Assert.AreEqual(Guild.MaxPopulation, Npcs().Length);

        yield return new WaitForSeconds(3f);

        const int Frames = 300;
        var sw = Stopwatch.StartNew();
        double totalMs = 0;
        double worstMs = 0;
        for (int i = 0; i < Frames; i++)
        {
            double frameStart = sw.Elapsed.TotalMilliseconds;
            yield return null;
            double frameMs = sw.Elapsed.TotalMilliseconds - frameStart;
            totalMs += frameMs;
            if (frameMs > worstMs) worstMs = frameMs;
        }
        double avgMs = totalMs / Frames;
        int renderers = Object.FindObjectsByType<Renderer>().Length;
        Debug.Log($"[QA] population 100: avg {avgMs:0.0} ms, worst {worstMs:0.0} ms, renderers {renderers}");

        int figureRenderers = 0, full = 0, simple = 0, hidden = 0;
        foreach (var npc in Npcs())
        {
            var fig = npc.GetComponent<AdventurerFigure>();
            foreach (var r in fig.GetComponentsInChildren<Renderer>(false))
                if (r.enabled) figureRenderers++;
            if (!fig.Visible) hidden++;
            else if (fig.SimpleLod) simple++;
            else full++;
        }
        // All 100 were just summoned around the Boss in the hall: up close they are drawn in full on purpose, so this is logged only.
        Debug.Log($"[QA] population 100 renderers enabled: {figureRenderers} (full {full}, simple {simple}, hidden {hidden})");

        // Half of them 100 m away (past half the town): within a check or two they turn into the one-mesh stand-in.
        var cam = (Camera.main ? Camera.main : Object.FindAnyObjectByType<Camera>()).transform.position; // as AdventurerNpc finds it
        var moved = Npcs().Where((n, i) => i % 2 == 0).ToList();
        foreach (var n in moved) n.transform.position = new Vector3(cam.x + 100f, n.transform.position.y, cam.z);
        yield return new WaitForSeconds(1.2f);
        int notSimple = moved.Count(n => { var f = n.GetComponent<AdventurerFigure>(); return f.Visible && !f.SimpleLod; });
        int movedRenderers = moved.Sum(n => n.GetComponentsInChildren<Renderer>(false).Count(r => r.enabled));
        Debug.Log($"[QA] population 100: {moved.Count} moved 100 m away draw {movedRenderers} renderers, {notSimple} still in full");
        Assert.AreEqual(0, notSimple, "NPCs 100 m away must use the stand-in");
        Assert.LessOrEqual(movedRenderers, moved.Count, "one renderer each at mid distance");

        Assert.AreEqual(Guild.MaxPopulation, Npcs().Length);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator DrawCost100()
    {
        Game.Guild.Day = 20;
        Assert.AreEqual(Guild.MaxPopulation, Game.Guild.Capacity);
        yield return null; // AdvanceDay triggers SummonUpToCapacity
        Assert.AreEqual(Guild.MaxPopulation, Npcs().Length);
        yield return new WaitForSeconds(3f);

        var bossCam = Boss.GetComponentInChildren<Camera>();
        Assert.IsNotNull(bossCam, "Boss camera missing");
        var prevTarget = bossCam.targetTexture;
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        try
        {
            yield return MeasureDrawCost(bossCam, rt, "Reception", AtCounter, Quaternion.LookRotation(Vector3.back));
            yield return MeasureDrawCost(bossCam, rt, "Town square", GuildHall.EntranceOutside + new Vector3(0f, 0.1f, -4f), Quaternion.LookRotation(Vector3.back));
        }
        finally
        {
            bossCam.targetTexture = prevTarget;
            rt.Release();
            Object.Destroy(rt);
        }
    }

    IEnumerator MeasureDrawCost(Camera bossCam, RenderTexture rt, string place, Vector3 bossPos, Quaternion bossRot)
    {
        PutBossAt(bossPos);
        Boss.transform.rotation = bossRot;
        bossCam.transform.localRotation = Quaternion.identity;
        yield return new WaitForSeconds(0.6f); // let distance LODs update for this Boss position

        const int Frames = 120;
        bossCam.targetTexture = rt;
        var sw = Stopwatch.StartNew();
        double totalMs = 0;
        double worstMs = 0;
        int visibleRenderers = 0;
        for (int i = 0; i < Frames; i++)
        {
            double frameStart = sw.Elapsed.TotalMilliseconds;
            bossCam.Render();
            double frameMs = sw.Elapsed.TotalMilliseconds - frameStart;
            totalMs += frameMs;
            if (frameMs > worstMs) worstMs = frameMs;
            if (i == Frames - 1)
                visibleRenderers = Object.FindObjectsByType<Renderer>().Count(r => r.isVisible);
            yield return null;
        }
        double avgMs = totalMs / Frames;
        Debug.Log($"[QA] draw cost ({place}): avg {avgMs:0.0} ms, worst {worstMs:0.0} ms, visible renderers {visibleRenderers}");
    }
}
