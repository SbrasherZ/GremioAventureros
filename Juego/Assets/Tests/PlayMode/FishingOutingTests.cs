using System.Collections;
using System.Collections.Generic;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

// Rivers (RiverWater, Agua.shader) and fishing on an errand outing.
public class FishingOutingTests
{
    ArenaBootstrap Arena;
    Keyboard Keys;
    InputSettings savedSettings, testSettings;
    readonly List<Key> held = new List<Key>();

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        savedSettings = InputSystem.settings;
        testSettings = Object.Instantiate(savedSettings);
        testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = testSettings;
        Keys = InputSystem.AddDevice<Keyboard>();
        Keys.MakeCurrent();
        held.Clear();
        Time.timeScale = 1f;
        ArenaBootstrap.OutingUsesCave = true;
        ArenaBootstrap.CaveFullyLitForTest = false;
        ArenaBootstrap.ResetForestTestZonesForTest();
        Random.InitState(20261207);
        Outing.Current = null;
        Outing.PendingReturn = null;
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        ArenaBootstrap.ResetForestTestZonesForTest();
        RenderSettings.fog = false;
        Outing.Current = null;
        Outing.PendingReturn = null;
        Time.timeScale = 1f;
        if (Arena) Object.Destroy(Arena.gameObject);
        foreach (var screen in Object.FindObjectsByType<LoadingScreen>())
            Object.Destroy(screen.gameObject);
        InputSystem.RemoveDevice(Keys);
        InputSystem.settings = savedSettings;
        Object.Destroy(testSettings);
        yield return null;
    }

    void KeyDown(Key k) { if (!held.Contains(k)) held.Add(k); InputSystem.QueueStateEvent(Keys, new KeyboardState(held.ToArray())); }
    void KeyUp(Key k) { held.Remove(k); InputSystem.QueueStateEvent(Keys, new KeyboardState(held.ToArray())); }

    // Stands on the fish's bank facing its water, as a player would to cast at it.
    int StandAtFish()
    {
        int pickup = Arena.NearestFishPickupForTest();
        Assert.GreaterOrEqual(pickup, 0, "a fish swims under the water");
        var pos = Arena.ForestRun.Pickups[pickup].Position;
        var (wx, wz) = Arena.Cave.CellToWorld(pos.X, pos.Z);
        var bank = new Vector3(wx, 0f, wz);
        var fish = Arena.FishPositionForTest(pickup);
        var dir = new Vector3(fish.x - wx, 0f, fish.z - wz);
        Arena.Player.PlaceAt(bank, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
        return pickup;
    }

    // The whole catch with the keyboard: a short cast at the fish, strike when it goes under, then reel while it rests
    // and let go while it pulls (or when the line gets tight).
    IEnumerator CatchWithKeys(int pickup, float timeoutSeconds)
    {
        yield return null;
        Assert.IsTrue(Arena.FacingWaterForTest(), "the player faces the water from the fish's bank");
        KeyDown(Key.E);
        yield return null;
        yield return null;
        KeyUp(Key.E);
        float until = Time.time + timeoutSeconds;
        while (Arena.FishingStateForTest != "Biting")
        {
            Assert.AreNotEqual("None", Arena.FishingStateForTest, "the cast is still out while waiting for a bite");
            Assert.Less(Time.time, until, "a fish bites within the time");
            yield return null;
        }
        KeyDown(Key.E);
        yield return null;
        while (Arena.FishingStateForTest == "Fighting" || Arena.FishingStateForTest == "Biting")
        {
            Assert.Less(Time.time, until + 60f, "the fight ends");
            bool reel = !Arena.FishPullingForTest && Arena.FishTensionForTest < 0.75f || Arena.FishTensionForTest < 0.2f;
            if (reel && !held.Contains(Key.E)) KeyDown(Key.E);
            else if (!reel && held.Contains(Key.E)) KeyUp(Key.E);
            yield return null;
        }
        if (held.Contains(Key.E)) KeyUp(Key.E);
        yield return null;
    }

    // Fish swim hidden under the water, a picked-up press does nothing to them, and the rod catches one.
    [UnityTest]
    public IEnumerator FishAreCaughtWithTheRod()
    {
        yield return BootTemplateOuting("carpa_dorada", 1);
        Assert.Greater(Arena.FishSwimmerCountForTest, 0, "the carp swims in the river");
        Assert.Greater(Arena.WormSpotCountForTest, 0, "wet earth with worms on the banks");
        int pickup = StandAtFish();
        var fish = Arena.FishPositionForTest(pickup);
        Assert.Less(fish.y, RiverWater.SurfaceY(Arena.ForestMap, fish.x, fish.z) - 0.1f, "the fish swims under the surface");
        Time.timeScale = 2f;
        yield return CatchWithKeys(pickup, 40f);
        Time.timeScale = 1f;
        Assert.IsTrue(Arena.ForestRun.Pickups[pickup].Taken, "the carp was caught and counts for the errand");
        Assert.AreEqual(0, Arena.FishSwimmerCountForTest, "the caught carp left the water");
    }

    IEnumerator BootTemplateOuting(string templateId, int seed, bool night = false)
    {
        var previous = Arena;
        var lib = ArenaBootstrap.GetErrandLibrary();
        var zones = new List<ErrandZone>();
        var rank = lib.FindTemplate(templateId).Ranks[0];
        var errand = lib.Generate(templateId, rank, seed, zones);
        Assert.IsNotNull(errand, $"template {templateId} must generate a rank {rank} errand");
        if (night) errand.Night = true;
        var mission = new Mission(errand.Title, errand.Rank, false, errand.Reward, 1.0) { Night = errand.Night };
        var outing = new Outing(mission, new Adventurer[0], seed) { Errand = errand, IsTest = true };
        Outing.Current = outing;
        Outing.PendingReturn = null;
        ArenaBootstrap.LoadOutingForTest(errand.Title);
        yield return null;
        float until = Time.unscaledTime + 20f;
        while (true)
        {
            var current = Object.FindAnyObjectByType<ArenaBootstrap>();
            if (current && current != previous && current.InForestOuting && current.Player && current.ForestRootForTest)
            {
                Arena = current;
                break;
            }
            if (Time.unscaledTime > until) Assert.Fail($"timed out waiting for outing {templateId} (seed {seed}) to boot");
            yield return null;
        }
        yield return null;
        Arena.Player.GodMode = true;
        Arena.StayInArenaOnReturnForTest = true;
    }

    // The river bed is carved: deep in the channel, a wade at a ford; walkers sink into the ford with it.
    [UnityTest]
    public IEnumerator RiverBedIsCarvedAndFordIsWadeable()
    {
        yield return BootTemplateOuting("carpa_dorada", 1);
        var map = Arena.ForestMap;
        var nav = map.Nav;
        float deepest = 0f, fordDrop = -1f, highestRiver = -9f;
        for (int z = 0; z < nav.Height; z++)
            for (int x = 0; x < nav.Width; x++)
            {
                var (wx, wz) = nav.CellToWorld(x, z);
                var g = map.At(x, z);
                if (g == ForestGround.Deep)
                {
                    deepest = Mathf.Max(deepest, RiverWater.DepthAt(map, wx, wz));
                    highestRiver = Mathf.Max(highestRiver, RiverWater.SurfaceY(map, wx, wz) - (nav.Relief ? Relief.GroundHeight(nav, wx, wz) : 0f));
                }
                if (g == ForestGround.Shallow && fordDrop < 0f && map.At(x, z - 1) == ForestGround.Shallow && map.At(x, z + 1) == ForestGround.Shallow)
                {
                    float relief = nav.Relief ? Relief.GroundHeight(nav, wx, wz) : 0f;
                    fordDrop = relief - Arena.GroundY(wx, wz);
                }
            }
        Assert.Greater(deepest, 1.2f, "the river's channel is deep");
        Assert.Greater(fordDrop, 0.15f, "a walker wades into a ford");
        Assert.Less(fordDrop, 0.5f, "a ford stays shallow enough to cross");
        Assert.Less(highestRiver, -0.2f, "a river runs a hand below its banks");
        // The river is heard by its distance to the nearest water (GameAudio): zero on the water, the cap far from it.
        var fish = Arena.ForestRun.Pickups[0].Position;
        var (fx, fz) = nav.CellToWorld(fish.X, fish.Z);
        Assert.Less(RiverWater.NearestWaterMetres(map, fx, fz, 20f), 2.5f, "a fish spot is by the water");
        var entrance = Arena.Player.transform.position;
        Assert.Greater(RiverWater.NearestWaterMetres(map, entrance.x + 500f, entrance.z, 20f), 19.9f, "off the map there is no water");
    }

    // Pictures of the river for the author: a bank, the ford and the river from above.
    [UnityTest]
    public IEnumerator Gallery_River()
    {
        yield return BootTemplateOuting("carpa_dorada", 1);
        yield return new WaitForSeconds(1.5f);
        var map = Arena.ForestMap;
        var nav = map.Nav;
        // A bank cell beside the deepest water near a fish spot, looking across the river.
        Vector3? bank = null, ford = null;
        Vector3 bankLook = Vector3.zero;
        foreach (var pk in Arena.ForestRun.Pickups)
        {
            var (wx, wz) = nav.CellToWorld(pk.Position.X, pk.Position.Z);
            for (int d = 0; d < 4 && !bank.HasValue; d++)
            {
                int dx = d == 0 ? 1 : d == 1 ? -1 : 0, dz = d == 2 ? 1 : d == 3 ? -1 : 0;
                if (map.At(pk.Position.X + dx, pk.Position.Z + dz) != ForestGround.Deep) continue;
                bank = new Vector3(wx - dx * 1.5f, 0f, wz - dz * 1.5f);
                bankLook = new Vector3(wx + dx * 4f, 0f, wz + dz * 4f);
            }
            if (bank.HasValue) break;
        }
        for (int z = 0; z < nav.Height && !ford.HasValue; z++)
            for (int x = 0; x < nav.Width && !ford.HasValue; x++)
                if (map.At(x, z) == ForestGround.Shallow && map.At(x - 2, z) == ForestGround.Deep) // a ford across the river
                {
                    var (wx, wz) = nav.CellToWorld(x, z);
                    ford = new Vector3(wx, 0f, wz);
                }
        Assert.IsTrue(bank.HasValue, "a fish spot beside deep water");
        var b = bank.Value;
        Shoot("pesca_agua_orilla", Arena.OnGround(b, 1.6f), Arena.OnGround(bankLook, -0.3f));
        Shoot("pesca_agua_arriba", Arena.OnGround(b, 6f) + (b - bankLook).normalized * 1f, Arena.OnGround(bankLook, 0f));
        if (ford.HasValue)
        {
            var f = ford.Value;
            Shoot("pesca_agua_vado", Arena.OnGround(f + new Vector3(-7f, 0f, -5f), 1.7f), Arena.OnGround(f, 0f));
        }
        yield return null;
    }

    // The meadow brook uses the same water on hilly ground: a picture to check it sits in its bed.
    [UnityTest]
    public IEnumerator Gallery_MeadowStream()
    {
        int seed = 1;
        while (seed < 250 && ArenaBootstrap.BuildMeadowTestOuting(seed, new List<ErrandZone>())?.Errand is Errand e && (e.Night || e.MapId != "pradera_arroyo")) seed++;
        ArenaBootstrap.StartMeadowTestOuting(seed);
        yield return null;
        float until = Time.unscaledTime + 10f;
        ArenaBootstrap current;
        while (!(current = Object.FindAnyObjectByType<ArenaBootstrap>()) || current == Arena || !current.InMeadowOuting || !current.Player)
        {
            if (Time.unscaledTime > until) Assert.Fail("meadow outing did not boot");
            yield return null;
        }
        Arena = current;
        yield return new WaitForSeconds(1.5f);
        var map = Arena.ForestMap;
        var nav = map.Nav;
        Vector3? brook = null;
        for (int z = 0; z < nav.Height && !brook.HasValue; z++)
            for (int x = nav.Width / 2; x < nav.Width && !brook.HasValue; x++)
                if (map.At(x, z) == ForestGround.Shallow)
                {
                    var (wx, wz) = nav.CellToWorld(x, z);
                    brook = new Vector3(wx, 0f, wz);
                }
        Assert.IsTrue(brook.HasValue, "the meadow has a brook");
        var w = brook.Value;
        Shoot("pesca_arroyo_pradera", Arena.OnGround(w + new Vector3(-5f, 0f, -5f), 1.7f), Arena.OnGround(w, 0f));
        Assert.Less(RiverWater.SurfaceY(map, w.x, w.z), Arena.OnGround(w + new Vector3(0f, 0f, 3f), 0f).y + 0.05f, "brook surface below the nearby bank");
        yield return null;
    }

    // Pictures for the author: a river fish under the water, the rod waiting with its float, the bite, wet earth.
    [UnityTest]
    public IEnumerator Gallery_Fishing()
    {
        yield return BootTemplateOuting("peces_rio", 3);
        yield return new WaitForSeconds(1f);
        int pickup = StandAtFish();
        yield return null;
        var eye = Arena.Player.View.transform;
        var fish = Arena.FishPositionForTest(pickup);
        Shoot("pesca_pez_bajo_agua", eye.position, fish);
        Shoot("pesca_pez_cerca", Vector3.Lerp(eye.position, fish, 0.6f) + Vector3.up * 0.6f, fish);
        KeyDown(Key.E);
        yield return null;
        yield return null;
        KeyUp(Key.E);
        float until = Time.time + 30f;
        while (Arena.FishingStateForTest != "Waiting" && Time.time < until) yield return null;
        yield return new WaitForSeconds(0.5f);
        Shoot("pesca_cana_espera", eye.position, eye.position + eye.forward * 3f + Vector3.down * 1.3f);
        while (Arena.FishingStateForTest != "Biting" && Time.time < until) yield return null;
        Shoot("pesca_pica", eye.position, eye.position + eye.forward * 3f + Vector3.down * 1.3f);
        var worms = Object.FindAnyObjectByType<ArenaBootstrap>().ForestRootForTest.transform.Find("TierraHumeda");
        if (worms) Shoot("pesca_tierra_humeda", worms.position + new Vector3(1.2f, 1.3f, -1.2f), worms.position);
        Assert.AreNotEqual("None", Arena.FishingStateForTest, "still fishing for the pictures");
    }

    // Slime puddle nests (charcos_limos) next to the new water: pictures to check they still read as slime, not river.
    [UnityTest]
    public IEnumerator Gallery_SlimePuddles()
    {
        yield return BootTemplateOuting("charcos_limos", 2);
        yield return new WaitForSeconds(1f);
        var run = Arena.ForestRun;
        int shots = 0;
        for (int i = 0; i < run.Sites.Count && shots < 2; i++)
        {
            if (run.Sites[i].Kind != ErrandGoalKind.Nest) continue;
            var (wx, wz) = Arena.Cave.CellToWorld(run.Sites[i].Position.X, run.Sites[i].Position.Z);
            var at = Arena.OnGround(new Vector3(wx, 0f, wz));
            Shoot($"pesca_charco_limo_{++shots}", at + new Vector3(-3.5f, 2.2f, -3.5f), at);
        }
        Assert.Greater(shots, 0, "slime puddles to photograph");
    }

    // The same at night: the water must still read as water, the float must still be seen.
    [UnityTest]
    public IEnumerator Gallery_FishingNight()
    {
        yield return BootTemplateOuting("peces_rio", 3, night: true);
        Assert.IsTrue(Arena.ForestIsNight, "a night outing");
        yield return new WaitForSeconds(1f);
        StandAtFish();
        yield return null;
        var eye = Arena.Player.View.transform;
        KeyDown(Key.E);
        yield return null;
        yield return null;
        KeyUp(Key.E);
        float until = Time.time + 30f;
        while (Arena.FishingStateForTest != "Waiting" && Time.time < until) yield return null;
        yield return new WaitForSeconds(0.5f);
        Shoot("pesca_noche_espera", eye.position, eye.position + eye.forward * 3f + Vector3.down * 1.3f);
        Shoot("pesca_noche_rio", eye.position + Vector3.up * 0.3f, eye.position + eye.forward * 8f + Vector3.down * 1f);
        Assert.AreNotEqual("None", Arena.FishingStateForTest, "still fishing for the pictures");
    }

    static void Shoot(string name, Vector3 from, Vector3 look)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = 60f;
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
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath, "..", "Logs", name + ".png"), image.EncodeToPNG());
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(image);
        Object.Destroy(cam.gameObject);
    }
}
