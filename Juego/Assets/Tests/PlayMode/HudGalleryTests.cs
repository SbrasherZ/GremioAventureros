using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// The HUD of the author's choice in the real game (docs/borradores/hud, style 6), for review by eye: docs/galeria/hud. IMGUI is
// only drawn in a windowed editor. The haggling's screens come from StoreroomPlayTests.
public static class HudShots
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "hud"));

    public static void Size(int w, int h)
    {
#if UNITY_EDITOR
        UnityEditor.ShaderUtil.allowAsyncCompilation = false; // no cyan stand-ins in the pictures
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
    }

    public static IEnumerator Take(string name)
    {
        for (int i = 0; i < 4; i++) yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        Directory.CreateDirectory(Folder);
        File.WriteAllBytes(Path.Combine(Folder, name + ".jpg"), tex.EncodeToJPG(90));
        Object.Destroy(tex);
    }
}

public class HudGalleryTests : GuildSceneFixture
{
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureTheGuild()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        HudShots.Size(1600, 900);
        var g = Game.Guild;
        g.Copper = 5230;
        g.PlayerGear.AddResource("pan", 4);
        g.PlayerGear.AddResource("pocion", 3);
        Set("banner", null);
        yield return new WaitForSecondsRealtime(3f);

        // Two requests at the counter with nobody but the Boss to answer them.
        var people = Object.FindObjectsByType<AdventurerNpc>().Where(n => n.Data != null && !n.PlayerAvatar).Take(4).ToList();
        AddRequest(people.Skip(1).ToList(), 0.6f, g.Board.First());
        AddRequest(people.Take(1).ToList(), 0.15f, g.Board.First());
        for (int i = 0; i < 8; i++) yield return null; // their pictures
        yield return HudShots.Take("gremio_1_sala");
        g.Copper += 300;
        g.BossHunger = 18; g.BossThirst = 24;
        yield return HudShots.Take("gremio_2_hambre_y_dinero");
        HudShots.Size(1366, 768);
        yield return HudShots.Take("gremio_3_portatil");
        HudShots.Size(1600, 900);

        HudKit.ShowLevelUp(12, 13);
        for (float t = Time.unscaledTime + 1.2f; Time.unscaledTime < t;) yield return null;
        yield return HudShots.Take("gremio_4_nivel");
        Call("SetBuildMode", true);
        for (float t = Time.unscaledTime + 4f; Time.unscaledTime < t;) yield return null;
        yield return HudShots.Take("gremio_5_construir");
        Call("SetBuildMode", false);

        Set("returnTitle", "¡CONTRATO CUMPLIDO! · [E] Limpiar el campamento goblin");
        List("returnGoalLines", "Objetivos cumplidos: 1/1", "Goblins vencidos: 8/8");
        List("returnHaulLines", "Sobrante: 34c", "A tu mochila: 6 colmillos de goblin, 2 telas");
        List("returnCompanionLines", "Jefe: +48 exp", $"{people[0].Data.ShownName}: volvió con heridas leves · +1p 20c · +36 exp", $"{people[1].Data.ShownName}: volvió inconsciente · +1p 20c · +18 exp");
        typeof(GuildBootstrap).GetProperty("ReturnSummaryOpen", Any).GetSetMethod(true).Invoke(Game, new object[] { true });
        yield return HudShots.Take("gremio_6_regreso");
    }

    void AddRequest(List<AdventurerNpc> party, float left, Mission mission)
    {
        var type = typeof(GuildBootstrap).GetNestedType("CounterRequest", Any);
        var r = System.Activator.CreateInstance(type, true);
        void F(string n, object v) => type.GetField(n, Any).SetValue(r, v);
        var state = type.GetField("State", Any).FieldType;
        F("State", System.Enum.Parse(state, "HeldForBoss"));
        F("Mission", mission);
        F("Risk", (0.6, 0.3, 0.02));
        F("PatienceCap", 100f);
        F("QueueWait", 100f * (1f - left));
        F("AwayWait", (float)Guild.AwayPatienceSeconds * (1f - left));
        ((List<AdventurerNpc>)type.GetField("Party", Any).GetValue(r)).AddRange(party);
        ((IList)typeof(GuildBootstrap).GetField("counterRequests", Any).GetValue(Game)).Add(r);
    }

    void List(string field, params string[] lines)
    {
        var l = (List<string>)typeof(GuildBootstrap).GetField(field, Any).GetValue(Game);
        l.Clear();
        l.AddRange(lines);
    }

    void Set(string field, object value) => typeof(GuildBootstrap).GetField(field, Any).SetValue(Game, value);

    void Call(string method, params object[] args) =>
        typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == args.Length).Invoke(Game, args);
}

public class HudCombatGalleryTests : ArenaFixture
{
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureTheFight()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        HudShots.Size(1600, 900);
        ArenaBootstrap.BossLook = new CharacterLook { Name = "Brandon", Values = new Dictionary<string, int> { { "height", 50 } } };
        var gear = new BossGear();
        gear.AddResource("pocion", 3);
        gear.AddResource("pan", 2);
        gear.QuickBar.Assign(0, "pan");
        ArenaBootstrap.BossGear = gear;
        try
        {
            Arena.SpawnParty(DuelRules.RollParty(new System.Random(5)), new[] { "Tobias", "Elena", "Bruno" });
            var elite = Goblin(GoblinWeapon.Spear);
            elite.Elite = EliteKind.Armoured;
            var a = SpawnInFront(elite, 5f);
            var b = SpawnInFront(Goblin(GoblinWeapon.Club), 6f);
            b.transform.position += Player.transform.right * 2.4f;
            for (int i = 0; i < 12; i++) yield return null; // faces taken
            Arena.Party[0].SetHealthForTest(Arena.Party[0].MaxHealth * 0.35f);
            b.SetHealthForTest(b.MaxHealth * 0.6f);
            yield return HudShots.Take("combate_1");
            HudShots.Size(1366, 768);
            yield return HudShots.Take("combate_2_portatil");
            HudShots.Size(1600, 900);
            foreach (var e in new[] { a, b }) if (e) Object.Destroy(e.gameObject);
            var boss = SpawnInFront(EnemyGenerator.Chief(3), 5f);
            yield return Wait(0.6f);
            yield return HudShots.Take("combate_3_jefe");
        }
        finally
        {
            ArenaBootstrap.BossLook = null;
            ArenaBootstrap.BossGear = null;
        }
    }
}
