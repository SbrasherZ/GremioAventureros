using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Base loot in the forest and meadow outings (ForestLoot): it is spawned, loose finds are picked up, crates broken and
// chests opened with the same call the E prompt uses, and the gallery shot Logs/botin.png.
public class BotinOutingTests
{
    ArenaBootstrap Arena;
    Keyboard Keys;
    Mouse Pointer;
    InputSettings savedSettings, testSettings;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Time.timeScale = 1f;
        ArenaBootstrap.OutingUsesCave = true;
        ArenaBootstrap.CaveFullyLitForTest = false;
        ArenaBootstrap.ResetForestTestZonesForTest();
        UnityEngine.Random.InitState(20261206);
        Outing.Current = null;
        Outing.PendingReturn = null;
        savedSettings = InputSystem.settings;
        testSettings = Object.Instantiate(savedSettings);
        testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testSettings;
        Keys = InputSystem.AddDevice<Keyboard>();
        Pointer = InputSystem.AddDevice<Mouse>();
        Keys.MakeCurrent();
        Pointer.MakeCurrent();
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        ArenaBootstrap.OutingUsesCave = true;
        ArenaBootstrap.CaveFullyLitForTest = false;
        ArenaBootstrap.ResetForestTestZonesForTest();
        RenderSettings.fog = false;
        Outing.Current = null;
        Outing.PendingReturn = null;
        Time.timeScale = 1f;
        if (Arena) Object.Destroy(Arena.gameObject);
        foreach (var screen in Object.FindObjectsByType<LoadingScreen>())
            Object.Destroy(screen.gameObject);
        InputSystem.RemoveDevice(Keys);
        InputSystem.RemoveDevice(Pointer);
        InputSystem.settings = savedSettings;
        Object.Destroy(testSettings);
        yield return null;
    }

    static NarrativeData Story() => NarrativeData.Parse(Resources.Load<TextAsset>("Narrativa").text);

    // A test forest outing whose map holds an apple, a crate or barrel and a chest (a meadow: any loose find),
    // found by spreading the loot in Core first.
    static Outing FindOuting(bool meadow, int start)
    {
        var story = Story();
        var lib = ArenaBootstrap.GetErrandLibrary();
        for (int seed = start; seed < start + 40; seed++)
        {
            var outing = meadow ? ArenaBootstrap.BuildMeadowTestOuting(seed, new List<ErrandZone>())
                : ArenaBootstrap.BuildForestTestOuting(seed, new List<ErrandZone>());
            var e = outing.Errand;
            var def = lib.FindMap(e.Zone?.MapId ?? e.MapId);
            int terrain = e.Zone != null ? e.Zone.Seed : e.Seed;
            var map = meadow ? MeadowGenerator.Generate(def?.Provides, terrain) : ForestGenerator.Generate(def?.Provides, terrain);
            var loot = ForestLoot.Place(map, e.Rank, outing.Seed, story);
            if (meadow && loot.Exists(n => n.Kind == LootNodeKind.Ground && n.Contents.Count > 0)) return outing;
            if (loot.Exists(n => n.Kind == LootNodeKind.Chest)
                && loot.Exists(n => n.Kind == LootNodeKind.Crate || n.Kind == LootNodeKind.Barrel)
                && loot.Exists(n => n.Kind == LootNodeKind.Ground && n.Contents.Count > 0 && n.Contents[0].ItemId == ForestLootTuning.AppleId))
                return outing;
        }
        Assert.Fail($"no {(meadow ? "meadow" : "forest")} outing with an apple, a crate and a chest from seed {start}");
        return null;
    }

    IEnumerator Boot(Outing outing)
    {
        var previous = Arena;
        Outing.Current = outing;
        Outing.PendingReturn = null;
        ArenaBootstrap.LoadOutingForTest(outing.Errand.Title);
        yield return null;
        float until = Time.unscaledTime + 15f;
        while (true)
        {
            var current = Object.FindAnyObjectByType<ArenaBootstrap>();
            if (current && current != previous && current.InForestOuting && current.Player && current.ForestRootForTest)
            {
                Arena = current;
                break;
            }
            if (Time.unscaledTime > until) Assert.Fail($"timed out waiting for the outing (seed {outing.Seed}) to boot");
            yield return null;
        }
        yield return null;
        Arena.Player.GodMode = true;
        Arena.Fx.HitStopEnabled = false;
        Arena.StayInArenaOnReturnForTest = true;
    }

    int Find(System.Func<LootNode, bool> match)
    {
        var loot = Arena.ForestRun.Loot;
        for (int i = 0; i < loot.Count; i++) if (!loot[i].Opened && match(loot[i])) return i;
        return -1;
    }

    [UnityTest]
    public IEnumerator Forest_LootSpawns_ItemPickedUp_CrateBroken_ChestOpened()
    {
        yield return Boot(FindOuting(meadow: false, start: 5100));
        var run = Arena.ForestRun;
        Assert.Greater(run.Loot.Count, 0, "the forest must hold loot");
        for (int i = 0; i < run.Loot.Count; i++) Assert.IsTrue(Arena.ForestLootObjectForTest(i), $"loot {i} has a model");

        // A loose find.
        int item = Find(n => n.Kind == LootNodeKind.Ground && n.Contents.Count > 0);
        Assert.GreaterOrEqual(item, 0);
        var node = run.Loot[item];
        var (id, units) = node.Contents[0];
        StringAssert.StartsWith("E: recoger ", Arena.ForestLootPromptForTest(item));
        int before = run.GatheredUnits().TryGetValue(id, out int had) ? had : 0;
        Assert.IsTrue(Arena.OpenForestLootForTest(item));
        Assert.AreEqual(before + units, run.GatheredUnits()[id], "the find joins the gathered items");
        Assert.AreEqual($"Recogido: {Arena.FormatLootContents(node)}", Arena.Notes.Last());
        StringAssert.StartsWith("+", Arena.FormatLootContents(node));
        yield return null;
        Assert.IsFalse(Arena.ForestLootObjectForTest(item), "the find is gone from the ground");
        Assert.IsFalse(Arena.OpenForestLootForTest(item), "a find is taken once");

        // A crate or barrel.
        int crate = Find(n => n.Kind == LootNodeKind.Crate || n.Kind == LootNodeKind.Barrel);
        Assert.GreaterOrEqual(crate, 0);
        StringAssert.StartsWith("E: romper ", Arena.ForestLootPromptForTest(crate));
        int copperBefore = run.LootCopper;
        Assert.IsTrue(Arena.OpenForestLootForTest(crate));
        Assert.AreEqual(copperBefore + run.Loot[crate].Copper, run.LootCopper, "the crate's copper goes to the loot purse");
        StringAssert.EndsWith(Arena.FormatLootContents(run.Loot[crate]), Arena.Notes.Last());
        yield return null;
        Assert.AreEqual("Astillas", Arena.ForestLootObjectForTest(crate).name, "the crate breaks into splinters");
        Assert.IsEmpty(Arena.ForestLootObjectForTest(crate).GetComponentsInChildren<Collider>(), "splinters do not block");

        // A chest.
        int chest = Find(n => n.Kind == LootNodeKind.Chest);
        Assert.GreaterOrEqual(chest, 0);
        Assert.AreEqual("E: abrir el cofre", Arena.ForestLootPromptForTest(chest));
        Assert.IsTrue(Arena.OpenForestLootForTest(chest));
        StringAssert.StartsWith("Cofre: ", Arena.Notes.Last());
        StringAssert.Contains("de cobre", Arena.Notes.Last(), "a chest always holds copper");
        var lid = Arena.ForestLootObjectForTest(chest).transform.Find(ForestLootVisuals.LidName);
        Assert.IsTrue(lid, "the chest has a lid");
        Assert.Greater(Quaternion.Angle(lid.localRotation, Quaternion.identity), 45f, "the lid is open");

        var outcome = Arena.ReturnFromForestForTest();
        Assert.IsNotNull(outcome);
        StringAssert.StartsWith("Botín: ", Arena.ForestLootSummaryForTest);
    }

    [UnityTest]
    public IEnumerator Meadow_LootSpawnsAndAFindIsPickedUp()
    {
        yield return Boot(FindOuting(meadow: true, start: 6200));
        Assert.IsTrue(Arena.InMeadowOuting);
        var run = Arena.ForestRun;
        // The wolves' stash (2 or 3 finds) comes on top of the ground loot.
        Assert.That(run.Loot.Count(n => n.Kind == LootNodeKind.Ground) - WolfDens.StashLoot(Arena.ForestMap).Count, Is.InRange(ForestLootTuning.GroundMin, ForestLootTuning.GroundMax));
        int item = Find(n => n.Kind == LootNodeKind.Ground && n.Contents.Count > 0);
        Assert.GreaterOrEqual(item, 0);
        var (id, units) = run.Loot[item].Contents[0];
        Assert.IsTrue(Arena.OpenForestLootForTest(item));
        Assert.GreaterOrEqual(run.GatheredUnits()[id], units);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Gallery_Botin()
    {
        yield return Boot(FindOuting(meadow: false, start: 5100));
        var run = Arena.ForestRun;
        int apple = Find(n => n.Kind == LootNodeKind.Ground && n.Contents.Count > 0 && n.Contents[0].ItemId == ForestLootTuning.AppleId);
        int crate = Find(n => n.Kind == LootNodeKind.Crate || n.Kind == LootNodeKind.Barrel);
        int chest = Find(n => n.Kind == LootNodeKind.Chest);
        Assert.IsTrue(apple >= 0 && crate >= 0 && chest >= 0);

        var a = run.Loot[apple];
        var tree = Arena.ForestMap.Props.First(p => p.Kind == ForestPropKind.Tree && Mathf.Abs(p.X - a.X) <= 1 && Mathf.Abs(p.Z - a.Z) <= 1);
        var applePos = Arena.ForestLootObjectForTest(apple).transform.position;
        var (tx, tz) = Arena.Cave.CellToWorld(tree.X, tree.Z);
        var away = new Vector3(applePos.x - tx, 0f, applePos.z - tz);
        if (away.sqrMagnitude < 1e-4f) away = Vector3.forward;
        away.Normalize();
        var side = Vector3.Cross(Vector3.up, away);

        // For the shot only: the crate and the chest are brought beside the apple so the three fit one frame.
        Arena.ForestLootObjectForTest(crate).transform.position = Arena.OnGround(applePos + side * 1.3f + away * 0.6f);
        Arena.ForestLootObjectForTest(chest).transform.position = Arena.OnGround(applePos - side * 1.4f + away * 0.9f);
        Arena.Player.transform.position = Arena.OnGround(applePos + away * 12f);
        yield return null;

        var from = Arena.OnGround(applePos + away * 3.4f) + Vector3.up * 1.5f;
        Capture("botin", from, applePos + away * 0.6f + Vector3.up * 0.25f, 50f);
        string shot = Path.Combine(Application.dataPath, "..", "Logs", "botin.png");
        Assert.IsTrue(File.Exists(shot) && new FileInfo(shot).Length > 0, "botin.png must be saved to Juego/Logs");
    }

    static void Capture(string name, Vector3 from, Vector3 look, float fov)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = 600f;
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(look - from));
        foreach (var field in Object.FindObjectsByType<GreeneryField>(FindObjectsSortMode.None)) field.Draw(cam);
        const int w = 1280, h = 800;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }
        var image = new Texture2D(w, h, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        string dirPath = Path.Combine(Application.dataPath, "..", "Logs");
        Directory.CreateDirectory(dirPath);
        File.WriteAllBytes(Path.Combine(dirPath, name + ".png"), image.EncodeToPNG());
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(image);
        Object.Destroy(cam.gameObject);
    }
}
