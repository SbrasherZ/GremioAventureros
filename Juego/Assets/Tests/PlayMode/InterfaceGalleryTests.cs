using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Opens every guild panel and grabs the screen at 1920x1080 and 1280x720 into Logs/screenshots/interfaz.
// IMGUI only reaches the screen in a windowed editor: in batch mode the test is ignored (run Unity without -batchmode).
public class InterfaceGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "interfaz"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureEveryPanel()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
        Time.timeScale = 20;
        yield return new WaitForSeconds(90); // NPCs spread out, some logs and deeds appear
        Time.timeScale = 1;
        foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            string p = $"{w}_";
            PutBossAt(AtCounter);
            yield return Shot(p + "01_hud_mostrador");
            Set("showReports", true); yield return Shot(p + "02_L_informes"); Shut();
            Set("showWall", true); yield return Shot(p + "03_M_muro"); Shut();
            Set("showTown", true); yield return Shot(p + "04_I_pueblo"); Shut();
            Call("SetBuildMode", true); yield return Shot(p + "05_B_construir"); Shut();
            Call("OpenOutingPanel"); yield return Shot(p + "06_O_salida"); Shut();
            foreach (var tab in new[] { 0, 1, 2 })
            {
                Set("showLog", true); SetEnum("devTab", tab);
                yield return Shot(p + $"07_F3_dev_{tab}"); Shut();
            }
            Set("chatOpen", true); yield return Shot(p + "08_F2_chat"); Shut();
            Set("confirmingNewGame", true); yield return Shot(p + "09_N_partida_nueva"); Shut();
            foreach (var page in new[] { 0, 1, 2, 3, 4 })
            {
                Call("OpenPauseMenu"); SetEnum("pausePage", page);
                yield return Shot(p + $"10_pausa_{page}"); Shut();
            }
            Call("OpenBossMenu"); yield return Shot(p + "11_menu_jefe"); SetEnum("bossTab", 3); yield return Shot(p + "11b_oficina_pueblo"); SetEnum("bossTab", 0); Shut();
            Call("OpenStorageMenu"); yield return Shot(p + "12_almacen"); Shut();
            Call("OpenDestinationMap"); yield return Shot(p + "13_mapa_destinos"); Shut();

            var npc = Npcs().FirstOrDefault(n => n.Visible && n.Data != null);
            if (npc) { Set("inspectedNpc", npc); yield return Shot(p + "14_ficha_npc"); Shut(); }

            var shop = Game.Guild.Homes.FirstOrDefault(x => x.IsShop);
            if (shop != null) { Set("openShop", shop); yield return Shot(p + "15_tienda"); Shut(); }
            else Debug.Log("[QA] interfaz: no shop yet");

            Set("openCaseIndex", 0); yield return Shot(p + "17_vitrina"); Shut();

            // The bottom "E: …" hint at the gate and at the Boss's chair.
            PutBossAt(new Vector3(GuildHall.EntranceCenter.x, 1.1f, GuildHall.EntranceCenter.z - 1.5f));
            yield return Shot(p + "18_hint_entrada");
        }
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "QA");
#endif
    }

    // Panels that close themselves when the Boss is out of reach.
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureNearbyPanels()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
        Time.timeScale = 20;
        yield return new WaitForSeconds(90);
        Time.timeScale = 1;
        foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            string p = $"{w}_";
            PutBossAt(AtCounter);
            yield return null;
            if (Game.PartyClosed)
            { Call("OpenPartyNote"); yield return Shot(p + "20_nota_grupo"); Call("ClosePartyNote"); }
            else Debug.Log("[QA] interfaz: no party waiting");

            var npc = Npcs().Where(n => n.Visible && n.Data != null).OrderBy(n => Vector3.Distance(n.transform.position, Boss.transform.position)).FirstOrDefault();
            if (npc)
            {
                Vector3 d = Boss.transform.position - npc.transform.position; d.y = 0;
                PutBossAt(npc.transform.position + d.normalized * 1.5f + Vector3.up * 0.2f);
                Set("inspectedNpc", npc);
                yield return Shot(p + "21_ficha_npc"); Shut();
            }
        }
    }

    IEnumerator Shot(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Debug.Log($"[QA] interfaz {name} {tex.width}x{tex.height}");
        Object.Destroy(tex);
    }

    void Shut()
    {
        foreach (var f in new[] { "showReports", "showWall", "showTown", "showLog", "showOuting", "showBossMenu", "showStorageMenu", "showShowcaseMenu", "chatOpen", "confirmingNewGame" })
            Set(f, false);
        Set("inspectedNpc", null);
        Set("openShop", null);
        Set("openCaseIndex", -1);
        Call("SetBuildMode", false);
        Call("ClosePauseMenu");
        var map = typeof(GuildBootstrap).GetProperty("MapOpen", Any);
        map?.GetSetMethod(true)?.Invoke(Game, new object[] { false });
    }

    void Set(string field, object value)
    {
        var f = typeof(GuildBootstrap).GetField(field, Any);
        if (f == null) { Debug.LogWarning($"[QA] interfaz: no field {field}"); return; }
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

// The combat HUD (the same OnGUI draws the arena and the dungeon outing), with a boss and a goblin in front.
public class CombatInterfaceGalleryTests : ArenaFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "interfaz"));

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureCombatHud()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        Directory.CreateDirectory(Folder);
        var boss = SpawnInFront(AdventurersGuild.Core.EnemyGenerator.Chief(3), 4.2f);
        yield return Ready(boss);
        var help = SpawnInFront(Goblin(AdventurersGuild.Core.GoblinWeapon.Spear), 5.5f);
        help.transform.position += Player.transform.right * 2.2f;
        yield return Wait(0.8f);
        foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            yield return Shot($"{w}_30_combate");
            yield return Press(UnityEngine.InputSystem.Key.Tab);
            yield return Shot($"{w}_31_combate_numeros");
            yield return Press(UnityEngine.InputSystem.Key.Tab);
        }
    }

    IEnumerator Shot(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Object.Destroy(tex);
    }
}

// The character creator's 3D preview, through its own camera (IMGUI is not drawn in batch mode): body, face, and a woman.
public class CreatorPreviewGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "interfaz"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [UnityTest]
    public IEnumerator PreviewShowsTheBodyAndZoomsToTheFace()
    {
        Directory.CreateDirectory(Folder);
        typeof(GuildBootstrap).GetMethod("OpenCreator", Any).Invoke(Game, new object[] { false });
        yield return new WaitForSecondsRealtime(0.5f);
        var cam = (Camera)Field("creatorCam").GetValue(Game);
        Assert.IsNotNull(cam, "the creator builds its preview camera");
        Assert.IsNotNull(Field("creatorBody").GetValue(Game), "the creator shows a body");
        Grab(cam, "creador_cuerpo");

        var branch = Field("creatorBranch");
        branch.SetValue(Game, System.Enum.ToObject(branch.FieldType, 1));
        yield return new WaitForSecondsRealtime(1f);
        Grab(cam, "creador_cara");

        // Peinado: two accessories and the longest back, picked in the draft, show on the preview body.
        var draft = (AdventurersGuild.Core.CharacterLook)Field("draftLook").GetValue(Game);
        draft.Set("hair_style", 5); // lacio_largo
        draft.Set("hair_accessory", CreatorIndex("horquilla"));
        draft.Set("hair_accessory_2", CreatorIndex("vincha_gato"));
        draft.Set("hair_back", 100);
        yield return new WaitForSecondsRealtime(1f);
        var previewBody = (HumanBody)Field("creatorBody").GetValue(Game);
        CollectionAssert.AreEquivalent(new[] { "horquilla", "vincha_gato" }, previewBody.Accessories, "the creator shows both accessories");
        Assert.AreEqual(HumanBody.MaxHairLength, BackScale(previewBody), 0.01f, "the back length bar at 100 grows the back chains");
        Grab(cam, "creador_adornos");

        branch.SetValue(Game, System.Enum.ToObject(branch.FieldType, 0));
        ((AdventurersGuild.Core.CharacterLook)Field("draftLook").GetValue(Game)).Female = true;
        yield return new WaitForSecondsRealtime(1f);
        Assert.IsTrue(((HumanBody)Field("creatorBody").GetValue(Game)).Female, "switching to Mujer swaps the body");
        Grab(cam, "creador_mujer");

        typeof(GuildBootstrap).GetMethod("ReturnFromCreator", Any).Invoke(Game, null);
        yield return null;
        Assert.IsTrue(GameObject.Find("CreadorEscenario") == null, "leaving the creator removes its stage");
    }

    // A free hair colour (what the creator's colour picker writes) paints the preview hair; windowed runs also grab the
    // whole screen with the picker open (Logs/screenshots/interfaz/creador_pelo_libre.png).
    [UnityTest]
    public IEnumerator FreeHairColourReachesThePreview()
    {
        Directory.CreateDirectory(Folder);
        typeof(GuildBootstrap).GetMethod("OpenCreator", Any).Invoke(Game, new object[] { false });
        yield return new WaitForSecondsRealtime(0.5f);
        var draft = (AdventurersGuild.Core.CharacterLook)Field("draftLook").GetValue(Game);
        draft.Set("hair_color", AdventurersGuild.Core.ColorCode.FreeValue(0x3FA7D6));
        var branch = Field("creatorBranch");
        branch.SetValue(Game, System.Enum.ToObject(branch.FieldType, 1));
        Field("creatorSubBranch").SetValue(Game, "Peinado");
        yield return new WaitForSecondsRealtime(1f);
        var tint = (Color)typeof(HumanBody).GetField("hairTint", Any).GetValue(Field("creatorBody").GetValue(Game));
        Assert.AreEqual("#3FA7D6", AdventurersGuild.Core.ColorCode.ToHex(AdventurersGuild.Core.ColorCode.Pack(tint.r, tint.g, tint.b)));
        if (!Application.isBatchMode)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Folder, "creador_pelo_libre.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
        typeof(GuildBootstrap).GetMethod("ReturnFromCreator", Any).Invoke(Game, null);
        yield return null;
    }

    // «Dos colores»: switched on, the preview hair gets its own mesh copy whose strands run 0 (root) to 1 (tip) in uv 3,
    // and Mechas marks some whole strands; windowed runs grab creador_pelo_dos_colores.png (red tips into black, long hair).
    [UnityTest]
    public IEnumerator TwoToneHairMarksTheStrands()
    {
        Directory.CreateDirectory(Folder);
        typeof(GuildBootstrap).GetMethod("OpenCreator", Any).Invoke(Game, new object[] { false });
        yield return new WaitForSecondsRealtime(0.5f);
        var draft = (AdventurersGuild.Core.CharacterLook)Field("draftLook").GetValue(Game);
        draft.Set("hair_style", 5); // lacio_largo
        draft.Set("hair_color", AdventurersGuild.Core.ColorCode.FreeValue(0xC0182C));
        draft.Set("hair_two_tone", 1);
        draft.Set("hair_tone_style", (int)AdventurersGuild.Core.HairToneStyle.Tips);
        var branch = Field("creatorBranch");
        branch.SetValue(Game, System.Enum.ToObject(branch.FieldType, 1));
        Field("creatorSubBranch").SetValue(Game, "Peinado");
        yield return new WaitForSecondsRealtime(1f);

        var hair = ((HumanBody)Field("creatorBody").GetValue(Game)).HairRenderer;
        Assert.AreEqual(1f, hair.sharedMaterial.GetFloat("_HairToneOn"), "the hair material switches the second colour on");
        StringAssert.EndsWith("(dos colores)", hair.sharedMesh.name, "the body tints its own copy of the hair mesh, not the asset");
        var uvs = new System.Collections.Generic.List<Vector4>();
        hair.sharedMesh.GetUVs(3, uvs);
        Assert.AreEqual(hair.sharedMesh.vertexCount, uvs.Count);
        Assert.Greater(uvs.Max(u => u.y), 0.99f, "strand tips reach 1");
        Assert.Less(uvs.Min(u => u.y), 0.05f, "strand roots start near 0");
        Assert.IsTrue(uvs.All(u => u.z == 1f), "Puntas marks every strand");
        if (!Application.isBatchMode)
        {
            yield return new WaitForSecondsRealtime(4f); // let the editor finish compiling the toon shader variants
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Folder, "creador_pelo_dos_colores.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        draft.Set("hair_tone_style", (int)AdventurersGuild.Core.HairToneStyle.Streaks);
        yield return null;
        yield return null;
        hair.sharedMesh.GetUVs(3, uvs);
        int marked = uvs.Count(u => u.z == 1f);
        Assert.That(marked, Is.GreaterThan(0).And.LessThan(uvs.Count), "Mechas marks some strands, not all");

        draft.Set("hair_two_tone", 0);
        yield return null;
        yield return null;
        Assert.AreEqual(0f, hair.sharedMaterial.GetFloat("_HairToneOn"), "switching it off goes back to one colour");
        typeof(GuildBootstrap).GetMethod("ReturnFromCreator", Any).Invoke(Game, null);
        yield return null;
    }

    // Maturity 0 / 50 / 100 through the same call the creator's bar makes; body and face shots for each,
    // to compare with docs/galeria/personajes/controles_madurez.png (woman) and controles_madurez_m.png (man).
    // Also the eye type buttons and the zone caps.
    [UnityTest]
    public IEnumerator MaturityBarMovesTheBarsAndTheBodyWoman() => MaturityScenario(true);

    [UnityTest]
    public IEnumerator MaturityBarMovesTheBarsAndTheBodyMan() => MaturityScenario(false);

    IEnumerator MaturityScenario(bool female)
    {
        string tag = female ? "" : "_m";
        Directory.CreateDirectory(Folder);
        typeof(GuildBootstrap).GetMethod("OpenCreator", Any).Invoke(Game, new object[] { false });
        var draft = (AdventurersGuild.Core.CharacterLook)Field("draftLook").GetValue(Game);
        draft.Female = female;
        yield return new WaitForSecondsRealtime(0.5f);
        var cam = (Camera)Field("creatorCam").GetValue(Game);
        var body = (HumanBody)Field("creatorBody").GetValue(Game);
        Assert.AreEqual(female, body.Female);
        Assert.AreEqual(0, body.MissingBlendShapeCount, "every key the creator drives exists on the model");
        var branch = Field("creatorBranch");

        foreach (int m in new[] { 0, 50, 100 })
        {
            AdventurersGuild.Core.CreatorPresets.MoveMaturity(draft, m, female);
            foreach (int view in new[] { 0, 1 })
            {
                branch.SetValue(Game, System.Enum.ToObject(branch.FieldType, view));
                yield return new WaitForSecondsRealtime(view == 1 ? 1f : 0.4f);
                Grab(cam, $"creador_madurez{tag}_{m}_{(view == 0 ? "cuerpo" : "cara")}");
            }
            if (female)
            {
                Assert.AreEqual(50 + 50 * m / 100, draft.Get("hips"), 1, $"maturity {m}: hips bar sits between 50 and its preset");
                Assert.AreEqual(m == 0 ? 0f : m == 100 ? 100f : 50f, BlendWeight(body, "Hips_Wide"), 1f, $"maturity {m}: Hips_Wide follows the bar");
            }
            else
            {
                Assert.AreEqual(50 + 22 * m / 100, draft.Get("jaw_angle"), 1, $"maturity {m}: jaw angle bar");
                Assert.AreEqual(44f * m / 100f, BlendWeight(body, "Jaw_Angle"), 1f, $"maturity {m}: Jaw_Angle follows the bar");
            }
        }

        AdventurersGuild.Core.CreatorPresets.ApplyEyeType(draft, 3); // rasgado
        Assert.AreEqual(80, draft.Get("eye_length"));
        draft.Set("eyelid", 100); draft.Set("eye_height", 0); draft.Set("eye_size", 100); draft.Set("eye_length", 100);
        yield return new WaitForSecondsRealtime(0.5f);
        branch.SetValue(Game, System.Enum.ToObject(branch.FieldType, 1));
        yield return new WaitForSecondsRealtime(1f);
        Assert.Less(BlendWeight(body, "Eyelid_Heavy") + BlendWeight(body, "Eyes_Flat"), 200f, "zone cap pulls the lid and flat eye back");
        Assert.Less(BlendWeight(body, "Eyes_Big"), 100f, "zone cap pulls the eye size back");
        Assert.Less(body.BlinkScale, 1f, "a heavy lid leaves less for the game's blink");
        Grab(cam, $"creador_ojos_extremos{tag}");

        typeof(GuildBootstrap).GetMethod("ReturnFromCreator", Any).Invoke(Game, null);
        yield return null;
    }

    static float BlendWeight(HumanBody body, string key)
    {
        var mesh = body.SkinRenderer.sharedMesh;
        int i = mesh.GetBlendShapeIndex(key);
        Assert.GreaterOrEqual(i, 0, key);
        return body.SkinRenderer.GetBlendShapeWeight(i);
    }

    [UnityTest]
    public IEnumerator CreatedCharacterIsSeenInThirdPerson()
    {
        Directory.CreateDirectory(Folder);
        var look = new AdventurersGuild.Core.CharacterLook { Name = "Prueba", Female = true, Values = new System.Collections.Generic.Dictionary<string, int>() };
        look.Set("height", 20);
        look.Set("hair_color", 7);
        look.Set("hair_style", 5); // lacio_largo
        look.Set("hair_back", 100);
        look.Set("hair_accessory", CreatorIndex("horquilla"));
        look.Set("hair_accessory_2", CreatorIndex("vincha_gato"));
        Game.Guild.PlayerLook = look;
        typeof(GuildBootstrap).GetMethod("SpawnPlayerBody", Any).Invoke(Game, null);
        var figure = (AdventurerFigure)Field("playerFigure").GetValue(Game);
        Assert.IsNotNull(figure, "a made character gets a body");
        var playerBody = figure.GetComponentInChildren<HumanBody>(true);
        CollectionAssert.AreEquivalent(new[] { "horquilla", "vincha_gato" }, playerBody.Accessories, "the player wears the creator's accessories");
        Assert.AreEqual(HumanBody.MaxHairLength, BackScale(playerBody), 0.01f, "the player's back hair keeps the creator's length");
        Assert.IsFalse(figure.Visible, "first person hides it");
        Field("thirdPerson").SetValue(Game, true);
        figure.Show(true);
        yield return new WaitForSecondsRealtime(0.5f);
        typeof(GuildBootstrap).GetMethod("LateUpdate", Any).Invoke(Game, null); // a coroutine resumes after Update put the camera back at the eye
        var cam = ((Transform)Field("cam").GetValue(Game)).GetComponent<Camera>();
        Assert.Greater(Vector3.Distance(cam.transform.position, figure.transform.position), 0.5f, "third person puts the camera off the body");
        Grab(cam, "jugador_tercera_persona");

        Game.Guild.PlayerLook = null;
        typeof(GuildBootstrap).GetMethod("SpawnPlayerBody", Any).Invoke(Game, null);
        Assert.IsNull(Field("playerFigure").GetValue(Game) as AdventurerFigure, "no character, no body");
    }

    static FieldInfo Field(string name) => typeof(GuildBootstrap).GetField(name, Any);

    static int CreatorIndex(string id)
    {
        var all = HeadAccessories.All;
        for (int i = 0; i < all.Count; i++)
            if (all[i].Id == id) return i + 1;
        Assert.Fail($"no accessory '{id}'");
        return 0;
    }

    // Scale of the first back chain root of the body's hair (1 at 50, MaxHairLength at 100).
    static float BackScale(HumanBody body)
    {
        var spring = body.HairRenderer.GetComponent<HairSpring>();
        foreach (var t in body.Bone("Head").GetComponentsInChildren<Transform>())
            if (t.name.StartsWith("HairJoint") && !t.parent.name.StartsWith("HairJoint") && spring.ZoneOf(t) == HairZone.Back)
                return t.localScale.x;
        Assert.Fail("no back chain");
        return 0f;
    }

    static void Grab(Camera cam, string name)
    {
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), tex.EncodeToPNG());
        Object.Destroy(tex);
        rt.Release();
    }
}
