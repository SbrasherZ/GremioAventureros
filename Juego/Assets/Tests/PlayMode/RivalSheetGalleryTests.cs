using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Lets three weeks of the rival guild go by through the game's own day loop, then grabs the kingdom sheet on the contracts
// board, the board with the rival's papers on top and the king's messenger's letter, into Logs/screenshots/rival.
// IMGUI only reaches the screen in a windowed editor: in batch mode the test is ignored.
public class RivalSheetGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "rival"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    const int DaysToLive = 21;

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureKingdomSheetAndMessenger()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA");
#endif
        var advance = typeof(GuildBootstrap).GetMethod("AdvanceDay", Any);
        for (int d = 0; d < DaysToLive; d++)
        {
            advance.Invoke(Game, new object[] { (float)Guild.DaySeconds, null });
            yield return null;
        }
        var g = Game.Guild;
        Assert.IsNotNull(g.Rival);
        Assert.IsNotEmpty(g.Rival.Deeds);
        Debug.Log($"[QA] rival {g.Rival.Name}, {g.Rival.BossName}, {g.Rival.Temper}, rango {g.Rival.Rank} ({g.Rival.Reputation}); nuestro {g.Rank} ({g.Reputation})");
        if (!g.Board.Any(m => m.Stake == RivalStake.CrownSpecial))
        {
            // shortcut: the seed may leave no special paper on the board today; post one the way the Crown does for the shot.
            var m = g.Dungeon(g.MaxDungeonRank, 1.1, "La Cripta de Valdeluz");
            m.Stake = RivalStake.CrownSpecial; m.PostedDay = g.Day; m.Reward *= 2;
            g.Board.Add(m);
            g.RivalInbox.Add(new RivalNews { Kind = RivalNewsKind.CrownSpecialOffered, Mission = m.Name, Rank = m.Rank });
        }

        PutBossAt(new Vector3(GuildHall.MissionBoardSpot.x, 1.1f, GuildHall.MissionBoardSpot.z - 2f));
        typeof(GuildBootstrap).GetMethod("OpenContractsMenu", Any).Invoke(Game, null);
        Set("showKingdomSheet", true);
        yield return Shot("hoja_del_reino");
        Set("showKingdomSheet", false);
        yield return Shot("tablon_con_contrato_especial");
        typeof(GuildBootstrap).GetMethod("CloseContractsMenu", Any).Invoke(Game, null);

        // The 3D board up close: the papers' ink has to read in the hall's light, and the Crown's paper says so.
        typeof(GuildBootstrap).GetMethod("RefreshBoards", Any).Invoke(Game, null);
        var board = GuildHall.HallBoard;
        var bounds = new Bounds(board.transform.position, Vector3.zero);
        foreach (var r in board.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
        Vector3 toReader = -board.GetComponentInChildren<NoticeSlot>().transform.forward; // the ink sits on the slot's -z side
        toReader.y = 0f;
        var eye = GameObject.Find("Jefe").GetComponentInChildren<Camera>();
        var cam = new GameObject("QA board camera").AddComponent<Camera>();
        cam.CopyFrom(eye);
        cam.depth = eye.depth + 10f;
        cam.fieldOfView = 50f;
        Vector3 from = bounds.center + toReader.normalized * 2.3f;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(bounds.center - from));
        yield return Shot("tablon_3d");
        // The Crown's paper is the first row (stakes sort first), so the first slot: close up, to read "De la Corona".
        var crown = board.GetComponentInChildren<NoticeSlot>().transform.position;
        from = crown + toReader.normalized * 0.8f;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(crown - from));
        yield return Shot("tablon_corona");
        Object.Destroy(cam.gameObject);

        // The letters the days left queued: the latest one, the Crown's special contract, at once.
        var queue = (System.Collections.IEnumerable)Field("messengerLetters").GetValue(Game);
        Field("currentLetterLeft").SetValue(Game, 0f);
        int queued = queue.Cast<object>().Count();
        for (int i = 0; i < queued - 1; i++) typeof(GuildBootstrap).GetField("messengerLetters", Any).FieldType.GetMethod("Dequeue").Invoke(queue, null);
        yield return Shot("mensajero");
    }

    IEnumerator Shot(string name)
    {
        for (int i = 0; i < 3; i++) yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Debug.Log($"[QA] rival {name} {tex.width}x{tex.height}");
        Object.Destroy(tex);
    }

    static FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, Any);
    void Set(string field, object value) => Field(field).SetValue(Game, value);
}
