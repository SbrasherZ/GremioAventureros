using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Opens each panel of the readability pass (request notes, the adventurer card, the Boss office tabs, the action prompt,
// the inventory's attributes page and the options) and grabs the screen at 1920x1080 and 1280x720 into
// Logs/screenshots/interfaz/legible_*.png. IMGUI only reaches the screen in a windowed editor: ignored in batch mode.
public class ReadabilityGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "interfaz"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    const int BossTabCount = 4; // Aventureros, Caja, Gremio, Pueblo (Parcelas is a map and was not part of the pass)
    const int StatsInventoryPage = 1, OptionsPausePage = 3;

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureReadablePanels()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
        Time.timeScale = 20;
        yield return new WaitForSeconds(90); // NPCs spread out, parties form, the first requests reach the counter
        Time.timeScale = 1;
        foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            string p = $"legible_{w}_";

            // The Boss office, tab by tab, with an adventurer picked so the card shows on the first one.
            Call("OpenBossMenu");
            Set("selectedBossAdventurer", Game.Guild.Adventurers.FirstOrDefault());
            for (int tab = 0; tab < BossTabCount; tab++)
            {
                SetEnum("bossTab", tab);
                yield return Shot(p + $"oficina_{tab}");
            }
            SetEnum("bossTab", 0);
            Shut();

            // The action prompt at the Boss's chair and at the counter (keys first, the locked actions apart).
            PutBossAt(GuildHall.BossChairSpot + Vector3.up * 0.2f);
            yield return Shot(p + "accion_sillon");
            PutBossAt(AtCounter);
            yield return Shot(p + "accion_mostrador");

            // The three request notes; each needs its request waiting at the counter.
            if (Game.PartyClosed)
            { Call("OpenPartyNote"); yield return Shot(p + "nota_grupo"); Call("ClosePartyNote"); }
            else Debug.Log("[QA] legible: no party waiting");
            if (Get("ActivePlotRequest") != null)
            { Call("OpenPlotNote"); yield return Shot(p + "nota_parcela"); Call("ClosePlotNote"); }
            else Debug.Log("[QA] legible: no plot request");
            if (Get("ArrivedTradeRequest") != null)
            { Call("OpenTradeNote"); yield return Shot(p + "nota_venta"); Call("CloseTradeNote"); }
            else Debug.Log("[QA] legible: no trade request");

            // The counter bar: the same party request inline, the queue and the windows at work.
            Call("EnterCounterMode");
            yield return new WaitForSeconds(1f);
            yield return Shot(p + "mostrador");
            Game.CloseCounterModeImmediate();

            // The adventurer card in the world.
            var npc = Npcs().Where(n => n.Visible && n.Data != null).OrderBy(n => Vector3.Distance(n.transform.position, Boss.transform.position)).FirstOrDefault();
            if (npc)
            {
                Vector3 d = Boss.transform.position - npc.transform.position; d.y = 0;
                PutBossAt(npc.transform.position + d.normalized * 1.5f + Vector3.up * 0.2f);
                Set("inspectedNpc", npc);
                yield return Shot(p + "estado_npc");
                Shut();
            }

            Call("OpenInventoryMenu"); SetEnum("inventoryPage", StatsInventoryPage);
            yield return Shot(p + "inventario_atributos");
            Call("CloseInventoryMenu");

            Call("OpenPauseMenu"); SetEnum("pausePage", OptionsPausePage);
            yield return Shot(p + "opciones");
            Shut();
        }
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA");
#endif
    }

    IEnumerator Shot(string name)
    {
        yield return null;
        yield return null; // notes size themselves from the previous repaint
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Debug.Log($"[QA] interfaz {name} {tex.width}x{tex.height}");
        Object.Destroy(tex);
    }

    void Shut()
    {
        foreach (var f in new[] { "showBossMenu", "showReports", "showWall", "showTown", "showLog" })
            Set(f, false);
        Set("inspectedNpc", null);
        Call("ClosePauseMenu");
    }

    object Get(string property)
    {
        var p = typeof(GuildBootstrap).GetProperty(property, Any);
        if (p == null) { Debug.LogWarning($"[QA] legible: no property {property}"); return null; }
        return p.GetValue(Game);
    }

    void Set(string field, object value)
    {
        var f = typeof(GuildBootstrap).GetField(field, Any);
        if (f == null) { Debug.LogWarning($"[QA] legible: no field {field}"); return; }
        f.SetValue(Game, value);
    }

    void SetEnum(string field, int value)
    {
        var f = typeof(GuildBootstrap).GetField(field, Any);
        f.SetValue(Game, System.Enum.ToObject(f.FieldType, value));
    }

    void Call(string method, params object[] args)
    {
        var m = typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == args.Length);
        m.Invoke(Game, args);
    }
}
