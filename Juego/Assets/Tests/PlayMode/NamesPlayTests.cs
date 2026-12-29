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

// Names in the world: nothing over a stranger's head, the handshake, the alias and then the real name; the creator's three names and
// the office's list. Screens at 1080p and 720p go to docs/galeria/nombres (windowed editor only: IMGUI is not drawn in batch mode).
public class NamesPlayTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "nombres"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    static string TagOver(AdventurerNpc npc)
    {
        var tag = npc.GetComponentInChildren<NameTag>(true);
        return tag ? tag.GetComponentInChildren<TextMesh>(true).text : null;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator AStrangerShowsNothingUntilTheHandshake()
    {
        Boot();
        yield return BootScene();
        var npc = Npcs().First(n => n.Data.Name == "Mira");
        var viewer = Npcs().First(n => n.Data.Name == "xX_Nico_Xx");
        yield return null;
        Assert.IsNotEmpty(npc.Data.Alias);
        Assert.IsNull(TagOver(npc), "nothing over a stranger");
        StringAssert.Contains("xX_Nico_Xx", TagOver(viewer), "a viewer always shows the chat name");
        Assert.AreEqual(Handshake.Done, Game.ShakeHandsWith(npc));
        yield return null;
        yield return null;
        StringAssert.Contains(SpanishText.Polish(npc.Data.Alias), TagOver(npc));
        StringAssert.DoesNotContain("Mira", TagOver(npc));
        Assert.AreEqual(Guild.HandshakeRelationGain, npc.Data.BossRelation);
        Assert.IsTrue(SaveFormat.Read(Saves.Json).Adventurers.First(a => a.Name == "Mira").Met, "saved");
        npc.Data.BossRelation = Guild.RealNameBossRelation;
        Call("HearRealName", npc);
        yield return null;
        yield return null;
        StringAssert.Contains(npc.Data.RealName, TagOver(npc));
        var rude = Npcs().First(n => n.Data.Name == "Bram");
        rude.Data.BossRelation = Guild.HandshakeRefuseRelation;
        Assert.AreEqual(Handshake.Refused, Game.ShakeHandsWith(rude));
        yield return null;
        Assert.IsNull(TagOver(rude));
        Assert.IsFalse(Log.Any(l => l.Contains("Mira") && !l.Contains("nombre real")), string.Join("\n", Log));
    }

    // Shaking a second hand while the first gesture runs lets the first one go.
    [UnityTest, Timeout(300000)]
    public IEnumerator ASecondHandshakeFreesTheFirst()
    {
        Boot();
        yield return BootScene();
        AdventurerNpc first = Npcs().First(n => n.Data.Name == "Mira"), second = Npcs().First(n => n.Data.Name == "Bram");
        object Face(AdventurerNpc npc) => typeof(AdventurerNpc).GetField("handshakeFace", Any).GetValue(npc);
        Assert.AreEqual(Handshake.Done, Game.ShakeHandsWith(first));
        yield return null;
        Assert.IsNotNull(Face(first), "it faces the player meanwhile");
        Assert.AreEqual(Handshake.Done, Game.ShakeHandsWith(second));
        yield return null;
        Assert.IsNull(Face(first), "let go");
        Assert.IsNull(typeof(AdventurerFigure).GetField("handAt", Any).GetValue(first.Figure), "and so its hand");
        Assert.IsNotNull(Face(second));
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureNamesAndTheHandshake()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Boot();
        yield return BootScene();
        var npc = Npcs().First(n => n.Data.Name == "Mira");
        var look = new CharacterLook { Name = "Lena", Surname = "Torvado", Alias = "Garra Gris", Female = true };
        Game.Guild.PlayerLook = look;
        Call("SpawnPlayerBody");
        foreach (var other in Npcs()) if (other != npc) other.HoldFor(600);
        npc.HoldForInvite(600);
        npc.transform.position = new Vector3(0, npc.transform.position.y, 1.5f);
        Face(npc, 0.75f);
        yield return null;
        yield return Screens("1_desconocida", npc);
        Set("inspectedNpc", npc);
        yield return Screens("2_ficha_estrechar_la_mano", npc);
        Set("inspectedNpc", null);
        Assert.AreEqual(Handshake.Done, Game.ShakeHandsWith(npc));
        yield return new WaitForSeconds(3.5f);
        yield return Gesture("3_apreton", npc, null);
        yield return Gesture("3_apreton_de_costado", npc, npc.transform.right);
        yield return new WaitForSeconds(1f);
        yield return Screens("4_apodo", npc);
        npc.Data.BossRelation = Guild.RealNameBossRelation;
        Call("HearRealName", npc);
        yield return Screens("5_nombre_real", npc);
        Set("inspectedNpc", npc);
        yield return Screens("5_ficha_nombre_real", npc);
        Set("inspectedNpc", null);
        Call("OpenBossMenu");
        yield return Screens("7_sillon", null);
        Set("showBossMenu", false);
        Call("OpenCreator", false);
        yield return new WaitForSecondsRealtime(1f);
        yield return Screens("6_creador_vacio", null);
        Call("RollDraftName");
        Call("RollDraftSurname");
        Call("RollDraftAlias");
        yield return Screens("6_creador", null);
    }

    void Boot()
    {
        AdventurerData One(string name, Gender gender, AdventurerClass c, string viewer = null) => new AdventurerData
        {
            Name = name, Gender = gender, Class = c, Level = 1, Water = 1, ViewerId = viewer, Hunger = NeedsTuning.Full, Thirst = NeedsTuning.Full, Social = NeedsTuning.Full,
        };
        Saves.Json = SaveFormat.Write(new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = 1500, Day = 2, DayTime = Guild.TimeAt(10),
            Adventurers = new List<AdventurerData>
            {
                One("Mira", Gender.Female, AdventurerClass.Sorcerer), One("Bram", Gender.Male, AdventurerClass.Knight), One("xX_Nico_Xx", Gender.Male, AdventurerClass.Thief, "42"),
            },
        });
    }

    // The player one step in front of them, looking at their face.
    void Face(AdventurerNpc npc, float distance, float pitch = 8f)
    {
        var player = (CharacterController)Get("player");
        var cam = (Transform)Get("cam");
        player.enabled = false;
        Vector3 at = npc.transform.position + Vector3.back * distance;
        player.transform.position = new Vector3(at.x, player.transform.position.y, at.z);
        player.transform.rotation = Quaternion.LookRotation(Vector3.forward);
        player.enabled = true;
        cam.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    IEnumerator Gesture(string name, AdventurerNpc npc, Vector3? side)
    {
        Camera shot = null;
        if (side is Vector3 s)
        {
            Set("thirdPerson", true);
            ((FirstPersonBody)Get("playerBody")).SetActive(false);
            shot = new GameObject("Camara de costado").AddComponent<Camera>();
            shot.depth = 100;
            Vector3 middle = npc.transform.position + Vector3.back * 0.45f;
            shot.transform.position = middle + s * 2.1f + Vector3.up * 0.35f;
            shot.transform.LookAt(middle + Vector3.up * 0.1f);
        }
        foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
        {
            Resolution(w, h);
            for (int i = 0; i < 5; i++) yield return null;
            Face(npc, 0.75f);
            var routine = (IEnumerator)typeof(GuildBootstrap).GetMethod("HandshakeGesture", Any).Invoke(Game, new object[] { npc });
            Game.StartCoroutine(routine);
            yield return new WaitForSeconds(0.8f);
            yield return Shoot($"{name}_{h}");
            yield return new WaitForSeconds(1.2f);
        }
        if (shot)
        {
            Object.Destroy(shot.gameObject);
            Set("thirdPerson", false);
            ((FirstPersonBody)Get("playerBody")).SetActive(true);
            Call("RestoreEyeCamera");
        }
    }

    IEnumerator Screens(string name, AdventurerNpc npc)
    {
        foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
        {
            Resolution(w, h);
            for (int i = 0; i < 8; i++) yield return null;
            if (npc) Face(npc, name.StartsWith("4") || name.StartsWith("5_n") || name.StartsWith("1") ? 1.9f : 1.2f);
            yield return null;
            yield return Shoot($"{name}_{h}");
        }
    }

    static IEnumerator Shoot(string file)
    {
        Directory.CreateDirectory(Folder);
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, file + ".png"), tex.EncodeToPNG());
        Object.Destroy(tex);
    }

    static void Resolution(int w, int h)
    {
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
    }

    object Get(string field) => typeof(GuildBootstrap).GetField(field, Any).GetValue(Game);
    void Set(string field, object value) => typeof(GuildBootstrap).GetField(field, Any).SetValue(Game, value);

    void Call(string method, params object[] args) =>
        typeof(GuildBootstrap).GetMethods(Any).First(x => x.Name == method && x.GetParameters().Length == args.Length).Invoke(Game, args);
}
