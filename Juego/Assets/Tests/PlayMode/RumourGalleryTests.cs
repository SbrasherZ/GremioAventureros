using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// A rumour round in the hall: three adventurers in front of the Boss go over the rival taking a Crown contract, each by
// their trait. Grabs the shot into Logs/screenshots/rumores. IMGUI only reaches the screen in a windowed editor.
public class RumourGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "rumores"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    const int Speakers = 3, Tries = 60;
    static readonly string[] GenericReplies = { "Se nos escapó.", "La Corona no espera a nadie.", "Había que tomarlo a tiempo." }; // rumour_rivalcrown_reply without a trait

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureARumourRound()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA");
#endif
        List<AdventurerNpc> Idle() => Npcs().Where(n => n && !n.IsViewer && !n.PlayerAvatar && n.Current == AdventurerNpc.State.Idle).ToList();
        Time.timeScale = 10f;
        float until = Time.realtimeSinceStartup + 120f;
        while (Idle().Count < Speakers && Time.realtimeSinceStartup < until) yield return null;
        Time.timeScale = 1f;
        var cast = Idle().Take(Speakers).ToList();
        Assert.AreEqual(Speakers, cast.Count, "expected three idle adventurers in the hall");

        // The author's example: a braggart, a doomsayer and a loyal one, in an arc in front of the Boss.
        string[][] traits = { new[] { "braggart" }, new[] { "doomsayer" }, new[] { "loyal" } };
        var boss = new Vector3(GuildHall.Counter.x, 1.1f, GuildHall.Counter.z - 1.5f);
        PutBossAt(boss);
        Boss.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // back to the counter, looking into the hall
        for (int i = 0; i < Speakers; i++)
        {
            cast[i].Data.Traits = traits[i].ToList();
            var at = new Vector3(boss.x + (i - 1) * 1.6f, cast[i].transform.position.y, boss.z - 4.5f - (i == 1 ? 0.6f : 0f));
            cast[i].transform.position = at;
            cast[i].HoldFor(60f);
            cast[i].LookAtForHandshake(new Vector3(boss.x, at.y, boss.z));
        }
        typeof(GuildBootstrap).GetField("pitch", Any).SetValue(Game, 8f); // a little down, whole bodies in view
        yield return new WaitForSeconds(1.5f); // the figures turn to the Boss
        // Everyone else idle steps away, so the round is among the three.
        foreach (var n in Idle().Except(cast)) n.transform.position = new Vector3(boss.x + 30f, 0f, boss.z);

        var g = Game.Guild;
        string rival = g.Rival?.Name ?? "Los Halcones de Ceniza";
        g.News.Facts.Clear();
        var fact = g.News.Add(g.Day, NewsKind.RivalCrown, ("R", GuildNews.LowerArticle(rival)), ("M", "La Cripta de Valdeluz"));

        var round = (IEnumerable)typeof(GuildBootstrap).GetField("rumourRound", Any).GetValue(Game);
        bool full = false;
        for (int t = 0; t < Tries && !full; t++)
        {
            fact.Told = 0;
            Assert.IsTrue(Game.TellRumourNow(), "a round should start with three people near the Boss and a fresh fact");
            var said = round.Cast<object>().Select(x => (string)x.GetType().GetField("Item2").GetValue(x)).ToList();
            full = said.Count == Speakers && !said.Skip(1).Any(GenericReplies.Contains); // the shot shows answers by trait
            typeof(GuildBootstrap).GetField("lastRumourTeller", Any).SetValue(Game, null);
        }
        Assert.IsTrue(full, "no round with all three in a reasonable number of tries");

        // Say the whole round at once and stop time, so the shot shows every bubble of it.
        var tick = typeof(GuildBootstrap).GetMethod("TickRumours", Any);
        var next = typeof(GuildBootstrap).GetField("nextRumourLine", Any);
        while (round.Cast<object>().Any()) { next.SetValue(Game, 0f); tick.Invoke(Game, null); }
        foreach (var n in cast) Debug.Log($"[QA] rumor {n.Data.ShownName} ({string.Join(",", n.Data.Traits)}): {Game.BubbleTextOf(n)}");
        Assert.IsTrue(cast.All(n => Game.BubbleTextOf(n) != null), "each of the three should have a bubble");
        Time.timeScale = 0f;
        yield return Shot("ronda_rival_contrato");
    }

    IEnumerator Shot(string name)
    {
        for (int i = 0; i < 3; i++) yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Debug.Log($"[QA] rumor {name} {tex.width}x{tex.height}");
        Object.Destroy(tex);
    }
}
