using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Adventurer happiness on screen: the card of a discontent one and the Boss chair list sorted by happiness, into
// Logs/screenshots/felicidad. IMGUI only reaches the screen in a windowed editor: in batch mode the test is ignored.
public class HappinessGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "felicidad"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureTheCardAndTheChairList()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA");
#endif
        Time.timeScale = 10;
        yield return new WaitForSeconds(20); // NPCs spread out of the door
        Time.timeScale = 0; // the dawn grumble and drift stay out of the shot
        var all = Npcs().Where(n => n.Data != null && !n.PlayerAvatar).ToList();
        Assert.IsNotEmpty(all);
        int[] moods = { 14, 72, 45, 60, 33, 88, 51 };
        for (int i = 0; i < all.Count; i++) all[i].Data.Happiness = moods[i % moods.Length];
        PutBossAt(AtCounter);
        var npc = all.Where(n => n.Visible).OrderBy(n => Vector3.Distance(n.transform.position, Boss.transform.position)).FirstOrDefault() ?? all[0];
        npc.Data.Happiness = 14;

        // The card closes when the Boss is out of reach: stand next to them, as InterfaceGalleryTests does.
        Vector3 d = Boss.transform.position - npc.transform.position; d.y = 0;
        PutBossAt(npc.transform.position + d.normalized * 1.5f + Vector3.up * 0.2f);
        Set("inspectedNpc", npc);
        yield return Shot("ficha_descontento");
        Set("inspectedNpc", null);
        PutBossAt(AtCounter);

        Call("OpenBossMenu");
        SetEnum("bossTab", 0);
        SetEnum("bossAdventurerSort", 2); // BossAdventurerSort.Happiness
        Set("selectedBossAdventurer", npc.Data);
        yield return Shot("sillon_aventureros");
        Set("showBossMenu", false);
        Time.timeScale = 1;
    }

    // The decorations' ambience: the guild tab of the Boss chair and the outdoor tab of the build menu.
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureTheAmbience()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA");
#endif
        for (int i = 0; i < 10; i++) yield return null;
        PutBossAt(AtCounter);
        Game.Guild.Ambience = 38; // the approved example: fountain, statue, 4 lamps, 2 planters and a hearth
        Call("OpenBossMenu");
        SetEnum("bossTab", 2); // Gremio
        yield return Shot("ambiente_sillon_gremio");
        Set("showBossMenu", false);

        Call("SetBuildMode", true);
        var catalog = (System.Array)typeof(GuildBootstrap).GetField("Catalog", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        int fountain = -1;
        for (int i = 0; i < catalog.Length && fountain < 0; i++)
        {
            var row = catalog.GetValue(i);
            if (row.GetType().GetField("Item1").GetValue(row).ToString() == "Fountain") fountain = i;
        }
        Assert.GreaterOrEqual(fountain, 0);
        Call("Select", fountain);
        for (int i = 0; i < 60; i++) yield return null; // the card pictures are drawn one per frame
        yield return Shot("ambiente_menu_afuera");
        Call("SetBuildTab", 1); // Adentro
        for (int i = 0; i < 10; i++) yield return null;
        yield return Shot("menu_construccion_adentro");
        Call("SetBuildMode", false);
    }

    IEnumerator Shot(string name)
    {
        for (int i = 0; i < 3; i++) yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Debug.Log($"[QA] felicidad {name} {tex.width}x{tex.height}");
        Object.Destroy(tex);
    }

    void Set(string field, object value)
    {
        var f = typeof(GuildBootstrap).GetField(field, Any);
        Assert.IsNotNull(f, field);
        f.SetValue(Game, value);
    }

    void SetEnum(string field, int value)
    {
        var f = typeof(GuildBootstrap).GetField(field, Any);
        Assert.IsNotNull(f, field);
        f.SetValue(Game, System.Enum.ToObject(f.FieldType, value));
    }

    void Call(string method, params object[] args)
    {
        var m = typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == args.Length);
        var ps = m.GetParameters();
        for (int i = 0; i < args.Length; i++)
            if (ps[i].ParameterType.IsEnum && args[i] is int n) args[i] = System.Enum.ToObject(ps[i].ParameterType, n);
        m.Invoke(Game, args);
    }
}
