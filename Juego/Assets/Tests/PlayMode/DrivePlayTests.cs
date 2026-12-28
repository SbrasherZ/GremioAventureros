using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Goals and moods on screen: the card's rows, and a goal met told in the log and only once.
public class DrivePlayTests : GuildSceneFixture
{
    [UnityTest, Timeout(120000)]
    public IEnumerator TheCardTellsTheGoalAndTheMoodAndAMetGoalIsLogged()
    {
        var guild = Game.Guild;
        var npc = Npcs().First(n => n.Data.ViewerId == null && n.Visible);
        var a = npc.Data;
        Assert.AreNotEqual(GoalKind.None, a.Drive.Goal, "the first dawn gives everyone a goal");
        a.Drive.Goal = GoalKind.Revenge;
        a.Drive.About = "la Cueva de Goteo";
        a.Drive.Cause = MoodCause.NearDeath;
        a.Drive.MoodAbout = "la Cueva de Goteo";
        a.Drive.MoodUntil = guild.GameDays + 1;
        a.Potions = 1;
        StringAssert.Contains("casi muere en la Cueva de Goteo", DisplayText.MoodText(guild, a));
        Assert.AreEqual("revancha en la Cueva de Goteo", DisplayText.GoalText(guild, a));

        PutBossAt(npc.transform.position + new Vector3(0f, 0f, -1.5f));
        typeof(GuildBootstrap).GetField("inspectedNpc", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Game, npc);
        for (int i = 0; i < 5; i++) yield return null;
        if (!Application.isBatchMode) // IMGUI is not drawn in batch mode, and the end of a frame never comes
        {
            yield return new WaitForEndOfFrame();
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Application.dataPath, "..", "Logs", "npc_ficha_meta.png"), shot.EncodeToPNG());
            Object.Destroy(shot);
        }

        guild.DriveEvents.Add(new DriveEvent { Who = a, Goal = GoalKind.Revenge, About = "la Cueva de Goteo", Met = true });
        for (float end = Time.time + 5f; Time.time < end;) yield return null;
        Assert.AreEqual(1, Log.Count(l => l.Contains("tuvo su revancha en la Cueva de Goteo")));
        Assert.IsEmpty(guild.DriveEvents);
    }
}
